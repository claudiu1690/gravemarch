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
        static int harvestKills, circleLevel, shardCasts; static float seepAt;
        // A2 (D1): Marshal's Cleave counts the hero's one swing count (Hero.WeaponSwings, counted in Hero.Resolve before
        // OnSwing). The tests that prime a cleave still write it here.
        static int swings { get => Hero.WeaponSwings; set => Hero.WeaponSwings = value; }
        static ZoneFx circle; static float circlePulseAt, circleRenewAt;
        public static int bulwarkCharges; static float bulwarkAt; static GameObject bulwarkFx;
        public static float aegisFill; static GameObject aegisFx; static string bulwarkKey = "";

        public static void Reset()
        {
            next.Clear(); span.Clear(); swings = 0; shardCasts = 0; seepAt = 0f; harvestKills = 0; circle = null; circleLevel = 0;
            bulwarkCharges = 0; bulwarkAt = 0; bulwarkFx = null; aegisFill = 0; aegisFx = null; bulwarkKey = "";
            Forks.RaiseBattleStarted();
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
                if (Techniques.Owns(id) || Spells.Owns(id))
                {
                    if (skill.cd > 0f) { skill.cd = Mathf.Max(0f, skill.cd - seconds); changed++; }
                    continue;
                }
                if (On && next.TryGetValue(id, out var due) && due > Time.time)
                { next[id] = Mathf.Max(Time.time, due - seconds); changed++; }
                if (!On && skill.cd > 0f) { skill.cd = Mathf.Max(0f, skill.cd - seconds); changed++; }
                if (On && id == "bulwark" && bulwarkAt > Time.time)
                { bulwarkAt = Mathf.Max(Time.time, bulwarkAt - seconds); changed++; }
                if (On && id == "gravecircle" && CirclePulses(skill) && circlePulseAt > Time.time)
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
                case "cleave": { if (!SkillTracks.HasCleave(s) && !Forks.B(s)) return 0f; int every = SkillTracks.CleaveEvery(s); return 1f - (swings % every) / (float)every; }
                case "harvest": { int need = SkillTracks.HarvestNeed(s); return 1f - Mathf.Clamp01(harvestKills / (float)need); }
                case "aegis": { var h = Hero.I; return h ? 1f - Mathf.Clamp01(aegisFill / AegisCap(h, s)) : 0f; }
                case "bulwark":
                {
                    int max = SkillTracks.BulwarkCharges(s);
                    if (bulwarkCharges >= max) return 0f;
                    return Mathf.Clamp01((bulwarkAt - now) / SkillTracks.Every(s));
                }
                case "gravecircle": return CirclePulses(s) ? Mathf.Clamp01((circlePulseAt - now) / CirclePulseEvery(s)) : 0f;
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
            Forks.RaiseTicked(h, dt);
            float extraCooldown = dt * (Forks.CooldownRate - 1f);
            if (extraCooldown != 0f)
            {
                foreach (var skill in b.skills)
                    if (next.TryGetValue(skill.def.id, out float due)) next[skill.def.id] = due - extraCooldown;
                if (bulwarkAt > 0f) bulwarkAt -= extraCooldown;
                if (circlePulseAt > 0f) circlePulseAt -= extraCooldown;
            }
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
                else ok = Hero.DensestCluster(p, Hero.ZoneAimReach, out c, h.RegentForAutoAim) >= 1;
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

            TickCircle(h, b);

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

            TickBulwark(h, p);
            TickAegis(h, p);
            h.UpdateKnightCleaveWindup();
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

        /// A blow is about to land on the hero: the Bulwark charge soaks it whole, then the Aegis shield soaks what it holds.
        public static float OnHit(Hero h, float dmg, Vector3? attackerAt = null)
        {
            if (!On || dmg <= 0) return dmg;
            dmg = Techniques.OnHit(h, dmg * Forks.DamageTaken);
            return WardHit(h, dmg, attackerAt);
        }

        public static void OnRoll(Hero h, Vector3 dir)
        {
            Forks.RaiseRolled(h, dir);
            if (SorcererCombat.IsSorcerer && SorcererCombat.Active)
            {
                SorcererCombat.Active.CastSpell(Battle.Build.Owned("spikes"),roll:true);
                return;
            }
            var s = S("spikes");
            if (On && s != null) { Fired("spikes", Power(s, h) * 0.7f); GMAudio.Play("spikes", pressed: true); SpikeLine(h, s, h.transform.position, dir, true); }
        }

        public static void OnKill(Enemy e)
        {
            var h = Hero.I;
            if (!On || !h || h.Dead) return;
            Techniques.OnKill(e);
            if (e) Forks.RaiseKilled(e);
            HarvestKill(h, e);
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
                case "cleave": swings = SkillTracks.CleaveEvery(s); OnSwing(h, p, aim); break;   // A2: OnSwing no longer counts
                case "harvest": harvestKills = SkillTracks.HarvestNeed(s) - 1; OnKill(null); break;
                case "aegis": AegisBurst(h, s, AegisCap(h, s), shake: true); break;
                case "bulwark": bulwarkCharges = 1; OnHit(h, 1f); break;
                case "spikes": SpikeLine(h, s, p, aim, false); break;
                case "hoarfrost": new ZoneFx(p, SkillTracks.Radius(s), SkillTracks.FrostLasts(s), Power(s, h), s, "hoarfrost", BuildData.DomainColour(Domain.Frost), null); break;
                case "gravecircle":
                    circle?.EndSilent();
                    circle = null;
                    circlePulseAt = Time.time;
                    TickCircle(h, Battle.Build);
                    break;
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
            "spikes" => lv == 5 ? "Two rows in a V." : "Longer, wider rows, more often.",
            "shards" => $"{lv} shards in a fan.",
            _ => LaneOwns(id) ? "" : "Stronger.",
        };
    }
}
