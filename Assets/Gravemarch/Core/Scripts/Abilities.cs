using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 11 (roadmap step 2): the ten skills as always-on abilities, after Fable's table
    /// (docs/design/fable_stats_and_abilities.md, section 2). Five levels each; no Relics, no runes. They fire on their own,
    /// aimed by auto-aim (or the cursor when auto-aim is off). Nothing automatic stops the hero's legs: the cleave is the
    /// combo's finisher swing, Red Harvest a spin on the move, Lance / Hoarfrost / Witchmark an off-hand flick (at most one
    /// every 1.5 s), the rest have no animation. -castskills restores the round-10 cast skills.
    public static partial class Abilities
    {
        public static bool On = true;

        static readonly Dictionary<string, float> next = new(), span = new();
        static int swings, harvestKills, circleLevel, shardCasts; static float seepAt;
        static ZoneFx circle; static float circlePulseAt, circleRenewAt;
        public static int bulwarkCharges; static float bulwarkAt; static GameObject bulwarkFx;
        public static float aegisFill; static GameObject aegisFx; static string aegisKey = "", bulwarkKey = "";

        public static void Reset()
        {
            next.Clear(); span.Clear(); swings = 0; shardCasts = 0; seepAt = 0f; harvestKills = 0; circle = null; circleLevel = 0;
            bulwarkCharges = 0; bulwarkAt = 0; bulwarkFx = null; aegisFill = 0; aegisFx = null; aegisKey = bulwarkKey = "";
        }

        internal static bool LaneOwns(string id) => Techniques.Owns(id) || Spells.Owns(id);
        static OwnedSkill S(string id)
        {
            if (LaneOwns(id)) return null;
            var skill = Battle.Build?.Owned(id);
            if (skill == null || id == HeroKit.Current.attackId) return skill;
            return HeroKit.CanDeal(skill.def) ? skill : null;
        }
        static void Fired(string id, float? hitDamage = null)
        {
            var build = Battle.Build;
            var skill = build?.Owned(id);
            if (skill != null)
            {
                build.lastSkillId = id;
                build.lastSkillDamage = hitDamage ?? Power(skill, Hero.I) *
                    (skill.def.form == Form.Projectile ? Stats.ProjectileDamage : 1f);
            }
            GameEvents.SkillFired?.Invoke(id);
        }

        // Techniques use remaining seconds. Always-on ability timers use absolute timestamps.
        internal static int ShortenCooldowns(Build build, float seconds)
        {
            int changed = 0;
            foreach (var skill in build.skills)
            {
                string id = skill.def.id;
                if (Techniques.Owns(id))
                {
                    if (skill.cd > 0f) { skill.cd = Mathf.Max(0f, skill.cd - seconds); changed++; }
                    continue;
                }
                if (Spells.Owns(id)) continue;
                if (On && next.TryGetValue(id, out var due) && due > Time.time)
                { next[id] = Mathf.Max(Time.time, due - seconds); changed++; }
                if (!On && skill.cd > 0f) { skill.cd = Mathf.Max(0f, skill.cd - seconds); changed++; }
                if (On && id == "bulwark" && bulwarkAt > Time.time)
                { bulwarkAt = Mathf.Max(Time.time, bulwarkAt - seconds); changed++; }
                if (On && id == "gravecircle" && skill.mastery && circlePulseAt > Time.time)
                { circlePulseAt = Mathf.Max(Time.time, circlePulseAt - seconds); changed++; }
            }
            return changed;
        }

        static float Power(OwnedSkill s, Hero h) => SkillTracks.Power(s, h);   // round 17: one source for the hit and the card
        static float Faster(float baseSec, int level, float k = 0.9f) => baseSec * Mathf.Pow(k, level - 1);
        static bool Due(string id, float interval)
        {
            if (!next.TryGetValue(id, out var t)) { next[id] = Time.time + interval * 0.5f; span[id] = interval * 0.5f; return false; }
            if (Time.time < t) return false;
            next[id] = Time.time + interval; span[id] = interval; return true;
        }

        // ------------------------------------------------------------------ targeting (auto-aim, or the cursor)

        static Enemy Lord => Battle.I && Battle.I.duelPhase == 2 && Battle.I.lord && Battle.I.lord.Alive ? Battle.I.lord : null;

        static bool ProjectileTarget(Hero h, string id, out Vector3 at, out Enemy regent)
        {
            Vector3 p = h.transform.position;
            const float reach = Hero.ProjectileAimReach;
            regent = h.RegentInRange(p, reach);
            var target = regent ?? Lord;
            if (!target && !h.AutoAimOn && h.hasAimPoint)
            {
                at = h.aimPoint;
                return Horde.I && Horde.I.Nearest(p, reach);
            }
            target ??= Hero.PriorityTarget(p, reach, h.RegentForAutoAim) ?? Horde.I.Nearest(p, reach, h.RegentForAutoAim);
            at = target ? target.Pos : p;
            if (AutoPilot.I && h.AutoAimOn) AutoPilot.I.AimChoice(target, reach, id);
            return target && Flat(at - p).sqrMagnitude <= reach * reach;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        /// Round 15 (owner: "the UI doesn't show cooldowns anymore"): how far each always-on ability is from firing again,
        /// 1 = just fired, 0 = ready, by its own rule (timer, swings, kills, recharge, fill).
        public static float Cooldown01(OwnedSkill s)
        {
            if (!On || s == null) return 0f;
            if (LaneOwns(s.def.id)) return s.cd <= 0 ? 0f : Mathf.Clamp01(s.cd / Mathf.Max(0.01f, s.lastCdTotal));   // step 8: lanes run their own OwnedSkill.cd
            float now = Time.time;
            switch (s.def.id)
            {
                case "cleave": { if (!SkillTracks.HasCleave(s)) return 0f; int every = SkillTracks.CleaveEvery(s); return 1f - (swings % every) / (float)every; }
                case "harvest": { int need = SkillTracks.HarvestNeed(s); return 1f - Mathf.Clamp01(harvestKills / (float)need); }
                case "aegis": { var h = Hero.I; return h ? 1f - Mathf.Clamp01(aegisFill / AegisCap(h, s)) : 0f; }
                case "bulwark":
                {
                    int max = SkillTracks.BulwarkCharges(s);
                    if (bulwarkCharges >= max) return 0f;
                    return Mathf.Clamp01((bulwarkAt - now) / SkillTracks.Every(s));
                }
                case "gravecircle": return s.mastery ? Mathf.Clamp01((circlePulseAt - now) / SkillTracks.Every(s)) : 0f;
                default:
                    return next.TryGetValue(s.def.id, out var t) && span.TryGetValue(s.def.id, out var sp) && sp > 0f ? Mathf.Clamp01((t - now) / sp) : 0f;
            }
        }
        static Vector3 Dir(Vector3 from, Vector3 to, Vector3 fallback) { var d = Flat(to - from); return d.sqrMagnitude > 0.01f ? d.normalized : fallback; }

        // ------------------------------------------------------------------ the frame

        public static void Tick(Hero h, float dt)
        {
            var b = Battle.Build;
            if (!On || b == null || !h || h.Dead || !Horde.I || !Battle.I || Battle.I.over) return;
            Vector3 p = h.transform.position, fwd = h.transform.forward;

            var lance = S("lance");
            if (lance != null && Due("lance", SkillTracks.Every(lance)) && ProjectileTarget(h, "lance", out var lt, out var lanceRegent))
            {
                Vector3 d = Dir(p, lt, fwd);
                int n = SkillTracks.LanceCount(lance);
                for (int i = 0; i < n; i++) Missile.Fire(lance, p + Vector3.up * 1.25f + d * 0.6f, Quaternion.Euler(0, (i - (n - 1) * 0.5f) * 8f, 0) * d, Power(lance, h), false, SkillTracks.LancePierce(lance), lanceRegent);
                h.Flick("lance_cast"); Fired("lance");
            }

            var frost = S("hoarfrost");
            if (frost != null && Due("hoarfrost", SkillTracks.Every(frost)))
            {
                Vector3 c; bool ok;
                var regent = h.RegentInRange(p, Hero.ZoneAimReach);
                if (regent) { c = regent.Pos; ok = true; }
                else if (Lord) { c = Lord.Pos; ok = Flat(c - p).magnitude < 12f; }
                else if (!h.AutoAimOn && h.hasAimPoint) { c = h.aimPoint; ok = true; }
                else ok = Hero.DensestCluster(p, Hero.ZoneAimReach, out c, h.RegentForAutoAim) >= 3;
                if (AutoPilot.I && h.AutoAimOn) AutoPilot.I.AimChoice(regent, Hero.ZoneAimReach, "hoarfrost");
                if (ok)
                {
                    c.y = Horde.GroundY(c, p.y);
                    float r = SkillTracks.Radius(frost), life = SkillTracks.FrostLasts(frost);
                    new ZoneFx(c, r, life, Power(frost, h), frost, "hoarfrost", BuildData.DomainColour(Domain.Frost), null);
                    h.Flick("frost_cast"); Fired("hoarfrost");
                }
                else next["hoarfrost"] = Time.time + 0.5f;   // nothing worth freezing yet: look again soon
            }

            var mark = S("witchmark");
            if (mark != null && Due("witchmark", SkillTracks.Every(mark)) && ProjectileTarget(h, "witchmark", out var wt, out var markRegent))
            {
                for (int i = 0; i <= Stats.ExtraProjectiles; i++)
                    Missile.Fire(mark, p + Vector3.up * 1.25f + Dir(p, wt, fwd) * 0.6f, Quaternion.Euler(0, i * 14f - Stats.ExtraProjectiles * 7f, 0) * Dir(p, wt, fwd), Power(mark, h), false, preferredRegent: markRegent);
                if (mark.mastery)
                {
                    // round 17, Second Mark: a second bolt at another foe
                    var near = new List<Enemy>(); Horde.I.Query(p, 18f, near);
                    var other = near.Where(e => e.Alive && e != h.RegentForAutoAim && Flat(e.Pos - wt).sqrMagnitude > 4f).OrderBy(e => (e.Pos - p).sqrMagnitude).FirstOrDefault();
                    if (other) Missile.Fire(mark, p + Vector3.up * 1.25f + Dir(p, other.Pos, fwd) * 0.6f, Dir(p, other.Pos, fwd), Power(mark, h), false);
                }
                h.Flick("hex_cast"); Fired("witchmark");
            }

            var gc = S("gravecircle");
            if (gc != null)
            {
                float r = SkillTracks.Radius(gc);
                bool pulseDue = gc.mastery && Time.time >= circlePulseAt;
                if (circle == null || circle.Done || circleLevel != gc.level || Time.time >= circleRenewAt)
                {
                    if (circle != null && circleLevel != gc.level) circle.EndSilent();   // round 15: the next tier replaces it at once
                    else circle?.EndNow();
                    // A coincident mastery pulse announces this activation through SkillFired.
                    if (circle != null && circleLevel == gc.level && Time.time >= circleRenewAt) GMAudio.Play("gravecircle.renew", p);
                    if (!pulseDue && (circle == null || circleLevel != gc.level)) GMAudio.Play("gravecircle");
                    b.lastSkillId = "gravecircle"; b.lastSkillDamage = Power(gc, h);
                    circle = new ZoneFx(p, r, 1e6f, Power(gc, h), gc, "gravecircle", BuildData.DomainColour(Domain.Hex), h.transform);
                    circleLevel = gc.level; circleRenewAt = Time.time + 25f;   // the held Sigil ring lives 30 s
                }
                if (pulseDue)   // round 17: Grave Pulse is the Mastery (was level 4)
                {
                    circlePulseAt = Time.time + SkillTracks.Every(gc); Fired("gravecircle", Power(gc, h) * 2f);
                    FxPool.Play("burst_hex", p + Vector3.up * 0.4f, Quaternion.identity, r / 1.5f, 1.5f);
                    Skills.Area(p, r + 1.5f, Power(gc, h) * 2f, p, gc, stagger: true, knock: 1.5f, curse: 6f);
                }
            }

            var spikes = S("spikes");
            if (spikes != null && Due("spikes", SkillTracks.Every(spikes)))
            {
                Vector3 d;
                float reach = 1.8f + (SkillTracks.Spikes(spikes) - 1) * 2f + SkillTracks.Radius(spikes) * Stats.Area;
                var target = h.RegentInRange(p, reach) ?? Lord;
                if (target) d = Dir(p, target.Pos, fwd);
                else if (!h.AutoAimOn && h.hasAimPoint) d = Dir(p, h.aimPoint, fwd);
                else if (Hero.DensestDirection(p, 7f, out d, h.RegentForAutoAim) == 0) { next["spikes"] = Time.time + 0.5f; d = Vector3.zero; }
                if (AutoPilot.I && h.AutoAimOn) AutoPilot.I.AimChoice(target, reach, "spikes");
                if (d != Vector3.zero) { Fired("spikes", Power(spikes, h) * 0.7f); SpikeLine(h, spikes, p, d, false); }
            }

            var shards = S("shards");
            if (shards != null && Due("shards", SkillTracks.Every(shards)))
            {
                var regent = h.RegentInRange(p, Hero.ProjectileAimReach);
                var t = regent ?? Lord ?? Horde.I.Nearest(p, 12f, h.RegentForAutoAim);
                if (AutoPilot.I && h.AutoAimOn) AutoPilot.I.AimChoice(t, Hero.ProjectileAimReach, "shards");
                if (t)
                {
                    Vector3 d = Dir(p, t.Pos, fwd);
                    int n = SkillTracks.ShardCount(shards);
                    Fired("shards");
                    shardCasts++;
                    if (shards.mastery && shardCasts % 3 == 0)
                        for (int i = 0; i < 8; i++) Missile.Fire(shards, p + Vector3.up * 1.1f, Quaternion.Euler(0, i * 45f, 0) * d, Power(shards, h), false, preferredRegent: regent);   // Bone Storm
                    else
                        for (int i = 0; i < n; i++)
                            Missile.Fire(shards, p + Vector3.up * 1.1f, Quaternion.Euler(0, (i - (n - 1) * 0.5f) * 12f, 0) * d, Power(shards, h), false, preferredRegent: regent);
                }
                else next["shards"] = Time.time + 0.25f;
            }

            var bul = S("bulwark");
            if (bul != null)
            {
                int max = SkillTracks.BulwarkCharges(bul);
                if (bulwarkCharges < max && Time.time >= bulwarkAt) { bulwarkCharges++; bulwarkAt = Time.time + SkillTracks.Every(bul); }
                // round 15 (VFX): the ward shows its charges: ward_iron_t2 holds two
                string wk = bulwarkCharges >= 2 && Library.Fx("ward_iron_t2") ? "ward_iron_t2" : "ward_iron";
                if (bulwarkFx && bulwarkCharges > 0 && wk != bulwarkKey) { FxPool.Stop(bulwarkFx, 0f); bulwarkFx = null; }
                if (bulwarkCharges > 0 && !bulwarkFx) { bulwarkFx = FxPool.Play(wk, p + Vector3.up * 0.1f, Quaternion.identity, 1f, 30f, default, h.transform); bulwarkKey = wk; }
                if (bulwarkCharges == 0 && bulwarkFx) { FxPool.Stop(bulwarkFx, 0f); bulwarkFx = null; }
            }

            var aeg = S("aegis");
            if (aeg != null)
            {
                bool show = aegisFill > AegisCap(h, aeg) * 0.1f;
                string ak = FxPool.FxKey("ward_blood", aeg.level, aeg.evolved);   // round 15 tiers; swap when the level crosses one
                if (aegisFx && ak != aegisKey) { FxPool.Stop(aegisFx, 0f); aegisFx = null; }
                if (show && !aegisFx) { aegisFx = FxPool.Play(ak, p + Vector3.up * 0.1f, Quaternion.identity, 1f, 30f, default, h.transform); aegisKey = ak; }
                if (!show && aegisFx) { FxPool.Stop(aegisFx, 0f); aegisFx = null; }
                if (aeg.mastery && aegisFill > 0f && Time.time >= seepAt)
                {
                    seepAt = Time.time + 1f;   // round 17, Seeping Shield
                    Skills.Area(p, 3f, 0f, p, aeg, bleed: Power(aeg, h) * 0.3f);
                }
            }
#if GM_SANDBOX
            h.UpdateKnightCleaveWindup();
#endif
            Techniques.Tick(h, dt);
            Spells.Tick(h, dt);
        }

        static void SpikeLine(Hero h, OwnedSkill s, Vector3 p, Vector3 d, bool roll)
        {
            int points = SkillTracks.Spikes(s);
            float r = SkillTracks.Radius(s), power = Power(s, h) * 0.7f;
            var dirs = s.mastery && !roll ? new[] { Quaternion.Euler(0, -18f, 0) * d, Quaternion.Euler(0, 18f, 0) * d } : new[] { d };
            foreach (var dd in dirs)
                for (int i = 0; i < points; i++)
                {
                    float dist = (roll ? -1.0f : 1.8f) + i * 2.0f; var dir = dd; int k = i;
                    Battle.After(0.06f * k, () =>
                    {
                        Vector3 c = p + dir * dist; c.y = Horde.GroundY(c, p.y);
                        // round 21 (card audit): the burst is drawn at the spike's true radius (1 at the base 1.7 m)
                        FxPool.Play(FxPool.FxKey("bone_burst", s.level, s.evolved), c, Quaternion.LookRotation(dir), r * Stats.Area / 1.7f, 1.4f);
                        Skills.Area(c, r, power, p, s, stagger: true, knock: 1.2f);
                        // round 17 (VFX): bone chips on the foes hit, at their feet + 1 m, facing away from the spike (a few at most)
                        if (Library.Fx("bone_chips") && Horde.I)
                        {
                            var hit = new List<Enemy>(); Horde.I.Query(c, r * Stats.Area, hit);
                            int shown = 0;
                            foreach (var e in hit) { if (!e || shown >= 3) break; shown++; Vector3 away = Flat(e.Pos - c); FxPool.Play("bone_chips", e.Pos + Vector3.up * 1f, Quaternion.LookRotation(away.sqrMagnitude > 0.01f ? away : dir), 1f, 0.8f); }
                        }
                    });
                }
        }

        // ------------------------------------------------------------------ hooks from the hero and the battle

#if GM_SANDBOX
        internal static bool SandboxCleaveNext
        {
            get
            {
                var skill = S("cleave");
                return On && Hero.I && Hero.I.state == Hero.State.Attack && !HeroKit.Current.ranged &&
                    Battle.Build?.attack.def.id == "cleave" && SkillTracks.HasCleave(skill) &&
                    (swings + 1) % SkillTracks.CleaveEvery(skill) == 0;
            }
        }
#endif

        /// The sword swing that lands now: true if it is a Marshal's Cleave (every 3rd swing, every 2nd at level 5).
        public static bool OnSwing(Hero h, Vector3 o, Vector3 aim)
        {
            var s = S("cleave");
            if (HeroKit.Current.ranged || Battle.Build?.attack.def.id != "cleave" || !SkillTracks.HasCleave(s)) return false;
            swings++;
            if (swings % SkillTracks.CleaveEvery(s) != 0)
            {
                SandboxCastTrace.Skip("cleave", "Building swing count");
                return false;
            }
            if (!On) { Skills.Cast(h, s, o, aim); return true; } // the legacy cast uses the weapon attack's runes
            Fired("cleave");
            float power = Power(s, h);
            SkillTracks.CleaveForm(s, out float radius, out float arcDeg, out float knock, out var t);   // round 22: one source with the card
            // round 20 (brief r19_weapon_types): Cleave takes the type's form. Sword: the flat sweep it was. Axe: the
            // reaping sweep, 200 degrees, Bleed twice as hard. Mace: the quake, a ring 3.2 m round the hero. Greatsword:
            // the great turn, 360 degrees at 3.8 m.
            float fxReach = radius * Stats.Area;
#if GM_SANDBOX
            using var impact = FxPool.SuppressKnightImpact();
            h.ShowKnightCleaveFx(o, aim, fxReach, arcDeg);
#else
            if (t == WeaponType.Mace) KnightEffects.GroundCracks(o, fxReach, KnightEffects.Bone);
            else h.ShowCleaveTrail(t == WeaponType.Greatsword ? "swing_greatsword" : t == WeaponType.Axe ? "swing_axe" : "swing_sword", o, aim, fxReach, arcDeg);
#endif
#if !GM_SANDBOX
            Techniques.ShakeContact(o);
#endif
#if GM_SANDBOX
            var cleaveVisualFoes = new HashSet<Enemy>();
            SandboxArena.Current?.RecordAbilityFx("cleave", h);
#endif
            if (t == WeaponType.Mace)
            {
                Skills.Area(o, radius, power, o, s, stagger: true, knock: SkillTracks.CleaveKnock(s));
            }
            else
            {
                // the axe's reaping sweep Bleeds twice as hard as an axe blow: 30% of the hit over 3 s
                Skills.Arc(o, aim, radius, arcDeg, power, s, stagger: true, knock: knock, bleed: t == WeaponType.Axe ? power * 0.30f : 0f);
#if GM_SANDBOX
                KnightFx.Hits(KnightFx.Cleave, Skills.Struck, o, aim, alreadyShown: cleaveVisualFoes);
#endif
            }
            if (s.evolved)
            {
                for (int i = 0; i < 3; i++)
                {
                    float d = 2.5f + i * 3.4f; int k = i;
                    Battle.After(0.12f * i, () =>
                    {
                        Vector3 c = o + aim * d;
                        GMAudio.Play("verdict.wave", c);
#if GM_SANDBOX
                        KnightCleaveWave(s, c, o, aim, 2.4f, power * 0.8f, 2.2f, cleaveVisualFoes);
#else
                        KnightEffects.GroundCracks(c, 2.4f * Stats.Area, KnightEffects.Bone);
                        Skills.Area(c, 2.4f, power * 0.8f, o, s, stagger: true, knock: 2.2f);
#endif
                    });
                }
            }
            else if (SkillTracks.HasShockwave(s) && t == WeaponType.Mace)   // round 20: the quake's Shockwave is a second, wider ring
            {
                Battle.After(0.25f, () =>
                {
                    Vector3 c = h ? h.transform.position : o;
#if GM_SANDBOX
                    KnightCleaveWave(s, c, c, aim, radius * 1.5f, power * 0.6f, 1.8f, cleaveVisualFoes);
#else
                    KnightEffects.GroundCracks(c, radius * 1.5f * Stats.Area, KnightEffects.Bone);
                    Skills.Area(c, radius * 1.5f, power * 0.6f, c, s, stagger: true, knock: 1.8f);
#endif
                });
            }
            else if (SkillTracks.HasShockwave(s))
            {
                Battle.After(0.1f, () =>
                {
                    Vector3 c = o + aim * 3.2f;
#if GM_SANDBOX
                    KnightCleaveWave(s, c, o, aim, 2.2f, power * 0.6f, 1.8f, cleaveVisualFoes);
#else
                    KnightEffects.GroundCracks(c, 2.2f * Stats.Area, KnightEffects.Bone);
                    Skills.Area(c, 2.2f, power * 0.6f, o, s, stagger: true, knock: 1.8f);
#endif
                });
            }
            return true;
        }

#if GM_SANDBOX
        static void KnightCleaveWave(OwnedSkill skill, Vector3 centre, Vector3 from, Vector3 aim,
            float radius, float power, float knock, HashSet<Enemy> visualFoes)
        {
            using var impact = FxPool.SuppressKnightImpact();
            float reach = radius * Stats.Area;
            KnightFx.CleaveGround(centre, aim, reach);
            var victims = new List<Enemy>();
            if (Horde.I) Horde.I.Query(centre, reach, victims);
            Skills.Area(centre, radius, power, from, skill, stagger: true, knock: knock);
            KnightFx.Hits(KnightFx.Cleave, victims, from, aim, alreadyShown: visualFoes);
        }
#endif

        /// A blow is about to land on the hero: the Bulwark charge soaks it whole, then the Aegis shield soaks what it holds.
        public static float OnHit(Hero h, float dmg)
        {
            if (!On || dmg <= 0) return dmg;
            dmg = Techniques.OnHit(h, dmg);
            dmg = Spells.OnHit(h, dmg);
            var bul = S("bulwark");
            if (bul != null && bulwarkCharges > 0)
            {
                bulwarkCharges--; Fired("bulwark", Power(bul, h) * 1.2f);
                int max = SkillTracks.BulwarkCharges(bul);
                if (bulwarkCharges < max && bulwarkAt < Time.time) bulwarkAt = Time.time + SkillTracks.Every(bul);
                Vector3 p = h.transform.position;
                float r = SkillTracks.Radius(bul);
                FxPool.Play("ward_iron_end", p + Vector3.up * 0.1f, Quaternion.identity, 1f, 2f);
                FxPool.Play("burst_iron", p + Vector3.up * 0.5f, Quaternion.identity, r / 1.5f, 1.5f);
                Skills.Area(p, r, Power(bul, h) * 1.2f, p, bul, stagger: true, knock: 2f);
                CameraRig.Shake(1, p, 30f);
                return 0f;
            }
            var aeg = S("aegis");
            if (aeg != null && aegisFill > 0)
            {
                float soak = Mathf.Min(aegisFill, dmg); aegisFill -= soak; dmg -= soak;
            }
            return dmg;
        }

        static float AegisCap(Hero h, OwnedSkill s) => h.HpMax * SkillTracks.AegisShare(s);

        /// Healing past full life fills the Crimson Aegis; full, it bursts.
        public static void OnOverheal(Hero h, float extra)
        {
            var s = S("aegis");
            if (!On || s == null || extra <= 0) return;
            if (aegisBursting) return;   // round 15: the burst's own life steal must not refill and burst again (stack overflow)
            if (aegisFill <= 0f) GMAudio.Play("aegis.fill", h.transform.position);
            aegisFill += extra;
            float cap = AegisCap(h, s);
            if (aegisFill < cap) return;
            aegisFill = 0f; aegisBursting = true;
            try { Fired("aegis", cap * 0.8f + Power(s, h)); AegisBurst(h, s, cap); } finally { aegisBursting = false; }
        }
        static bool aegisBursting;

        static void AegisBurst(Hero h, OwnedSkill s, float cap)
        {
            Vector3 p = h.transform.position;
            float r = SkillTracks.Radius(s);
            FxPool.Play("burst_blood", p + Vector3.up * 0.8f, Quaternion.identity, 1f, 1.5f);
            Skills.Area(p, r, cap * 0.8f + Power(s, h), p, s, knock: 1.2f, bleed: Power(s, h) * 0.6f);
        }

        public static void OnRoll(Hero h, Vector3 dir)
        {
            var s = S("spikes");
            if (On && s != null) { Fired("spikes", Power(s, h) * 0.7f); GMAudio.Play("spikes", pressed: true); SpikeLine(h, s, h.transform.position, dir, true); }
        }

        /// Red Harvest counts kills: a healing spin after every 12 (down to 6 at level 5).
        public static void OnKill(Enemy e)
        {
            var h = Hero.I;
            if (!On || !h || h.Dead) return;
            Techniques.OnKill(e);
            Spells.OnKill(e);
            var s = S("harvest");
            if (s == null) return;
#if GM_SANDBOX
            // TestFire supplies a null victim to trigger the same spin for the F8 audition.
            if (e && !SandboxArena.Auto) return;
#endif
            harvestKills++;
            int need = SkillTracks.HarvestNeed(s);
            if (harvestKills < need)
            {
                SandboxCastTrace.Skip("harvest", "Building kill count");
                return;
            }
            harvestKills = 0; Fired("harvest");
            Vector3 p = h.transform.position, aim = h.transform.forward;
            float hr = SkillTracks.Radius(s);
            if (s.mastery && Horde.I)
            {
                // round 17, Blood Tide: foes within 7 m are dragged in before the spin lands
                var pull = new List<Enemy>(); Horde.I.Query(p, 7f, pull);
                foreach (var f in pull) { if (!f || !f.Alive || f.kind.boss) continue; Vector3 dd = Flat(p - f.Pos); float m = dd.magnitude; if (m > 1.6f) f.transform.position += dd / m * (m - 1.6f); }
            }
            float power = Power(s, h);
#if GM_SANDBOX
            using var impact = FxPool.SuppressKnightImpact();
#endif
            int n = Skills.Arc(p, aim, hr, 360f, power, s, stagger: false, knock: 1.0f, bleed: power * 0.35f);
            h.Heal(h.HpMax * Mathf.Min(0.12f, SkillTracks.HarvestHeal(s) * n));
#if GM_SANDBOX
            h.KnightHarvestSpin();
            KnightFx.HarvestSpin(h, p, aim);
            if (h.TryKnightBlade(out _, out var tip) && Flat(tip - p).sqrMagnitude > .04f)
                aim = Flat(tip - p).normalized;
            KnightFx.Hits(KnightFx.Harvest, Skills.Struck, p, aim);
#else
            h.BodySpin(0.35f);
            h.ShowHarvestTrail(hr * Stats.Area);
            if (n > 0) KnightEffects.Flash(FxPool.FxKey("harvest", s.level, s.evolved),
                "spokes", p + Vector3.up * 1.05f, .22f, blood: true);
            Techniques.ShakeContact(p);
#endif
#if GM_SANDBOX
            SandboxArena.Current?.RecordAbilityFx("harvest", h);
#endif
        }

        /// Witchmark: a Cursed foe's Curse jumps to 1, then 2 (level 3), then 3 (level 5) neighbours when it dies.
        public static int CurseJumps(int fallback)
        {
            var s = S("witchmark");
            if (!On || s == null) return fallback;
            return SkillTracks.CurseJumps(s);
        }

        /// Round 21 (owner: "verify if the skills really reflect what's on the cards"): fire one skill now, through the same
        /// code the battle uses (clip runs only: -clipset cardaudit). The skill must be in Battle.Build.
        public static void TestFire(Hero h, OwnedSkill s, Vector3 aim)
        {
            Vector3 p = h.transform.position;
            if (s == null || LaneOwns(s.def.id)) return;
            bool was = On; On = true;
            try {
            switch (s.def.id)
            {
                case "cleave": swings = SkillTracks.CleaveEvery(s) - 1; OnSwing(h, p, aim); break;
                case "harvest": harvestKills = SkillTracks.HarvestNeed(s) - 1; OnKill(null); break;
                case "aegis": AegisBurst(h, s, AegisCap(h, s)); break;
                case "bulwark": bulwarkCharges = 1; OnHit(h, 1f); break;
                case "spikes": SpikeLine(h, s, p, aim, false); break;
                case "hoarfrost": new ZoneFx(p, SkillTracks.Radius(s), SkillTracks.FrostLasts(s), Power(s, h), s, "hoarfrost", BuildData.DomainColour(Domain.Frost), null); break;
                case "gravecircle": new ZoneFx(p, SkillTracks.Radius(s), 3f, Power(s, h), s, "gravecircle", BuildData.DomainColour(Domain.Hex), null); break;
            }
            } finally { On = was; }
        }

        /// One plain sentence for a level card: what the next level adds.
        public static string LevelLine(string id, int lv) => id switch
        {
            "cleave" => lv == 3 ? "The cleave sends a shockwave ahead." : lv == 5 ? "Every 2nd swing cleaves." : "The cleave is wider and hits harder.",
            "bulwark" => lv == 4 ? "Holds 2 charges." : "Recharges faster; a bigger burst.",
            "lance" => lv == 3 ? "Two lances at once." : "Fires faster and pierces further.",
            "hoarfrost" => "The frost is larger, lasts longer and comes sooner.",
            "witchmark" => lv == 3 ? "The Curse jumps to 2 foes." : lv == 5 ? "The Curse jumps to 3 foes." : "Faster bolts, stronger Curse.",
            "gravecircle" => lv == 4 ? "The circle pulses outward every 5 s." : "The circle is wider and stronger.",
            "harvest" => "The spin comes after fewer kills, wider, healing more.",
            "aegis" => "A bigger shield and a wider burst.",
            "spikes" => lv == 5 ? "Two lines in a V." : "Longer, wider lines, more often.",
            "shards" => $"{lv} shards in a fan.",
            _ => LaneOwns(id) ? "" : "Stronger.",
        };
    }
}
