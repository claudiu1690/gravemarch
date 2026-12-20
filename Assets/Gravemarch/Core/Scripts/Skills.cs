using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Skill effects, data-driven by Form so runes (written per Form) hook in at cast, hit, kill and expiry
    /// (concepts v3 §2.6 risk: "Form runes only work if the skill code is data-driven"). Visuals are Synty FX.
    public static class Skills
    {
        static readonly List<Enemy> hits = new();
        static readonly Queue<(Vector3 at, float power)> rites = new();
        static bool releasingRites;

        /// Round 7: the Sigil burst for a Domain (instead of tinting one burst).
        public static string BurstKey(Domain d) => d switch { Domain.Frost => "burst_frost", Domain.Hex => "burst_hex", Domain.Blood => "burst_blood", _ => "burst_iron" };

        static readonly Color BloodDeep = new(0.52f, 0.015f, 0.03f, 1f);
        static readonly Color ImpactTint = new(1f, 0.62f, 0.25f, 1f);   // ember-gold: the Knight-Marshal's steel

        public static float Base(Hero h) => h ? h.BaseDamage : 20f;

        /// Cast an owned skill from the hero (or from a corpse for Last Rite). aim is a flat unit vector.
        public static void Cast(Hero h, OwnedSkill s, Vector3 origin, Vector3 aim, float mul = 1f, bool repeat = false)
        {
            var b = Battle.Build; if (b == null || s == null || Abilities.LaneOwns(s.def.id)) return;
            if (h && !repeat) GMAudio.Play(s.def.id, origin, pressed: Hero.Manual && !h.autopilot);
            float power = s.def.power * b.LevelMult(s) * Base(h) * mul;
            if (!repeat && h)
            {
                b.lastSkillId = s.def.id;
                b.lastSkillDamage = power * (s.def.form == Form.Projectile ? Stats.ProjectileDamage : s.def.id == "spikes" ? 0.7f : 1f);
            }
            switch (s.def.form)
            {
                case Form.Strike: Strike(h, s, origin, aim, power, repeat); break;
                case Form.Projectile: Projectile(h, s, origin, aim, power, repeat); break;
                case Form.Zone: Zone(h, s, origin, aim, power, repeat); break;
                case Form.Ward: Ward(h, s, power); break;
            }
        }

        // ------------------------------------------------------------------ Strike

        static void Strike(Hero h, OwnedSkill s, Vector3 origin, Vector3 aim, float power, bool repeat)
        {
            if (s.Has("onslaught") && h && !repeat) h.Lunge(aim, 4f, 0.18f, power * 0.5f, s.def.name);
            bool kit = h && HeroKit.Current == HeroKit.Knight && KnightFx.IsOwned(s.def.id + ".primary");
            using var impacts = FxPool.SuppressKnightImpact(kit);
            if (s.def.id == "cleave")
            {
                if (kit) h.ShowKnightCleaveFx(origin,aim,4.2f * Stats.Area,150f);
                if (s.evolved)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float d = 2.5f + i * 3.4f; int k = i;
                        Battle.After(0.12f * i, () =>
                        {
                            Vector3 c = origin + aim * d;
                            GMAudio.Play("verdict.wave", c);
                            if (kit) KnightFx.CleaveGround(c,aim,2.4f * Stats.Area);
                            else FxPool.Play(!Hero.LegacyAnim && Library.Fx("crack_evo") ? "crack_evo" : "crack", c, Quaternion.LookRotation(aim), Hero.LegacyAnim ? 1.1f : 1.7f, 1.6f);   // round 15: Verdict's own crack
                            Area(c, 2.4f, power * 0.8f, origin, s, stagger: true, knock: 2.2f);
                        });
                    }
                    CameraRig.ShakeAttack(2, origin, 1f, aim, slam: true, skill: s.def.name, range: 30f);
                }
                if (!kit && Hero.LegacyAnim) FxPool.Play("slash_big", origin + Vector3.up * 1.1f + aim * 1.2f, Quaternion.LookRotation(aim) * Quaternion.Euler(0, 0, 80f), 1.3f, 1.2f, BuildData.DomainColour(Domain.Iron));
                else if (!kit) FxPool.Play("k_wave", origin + Vector3.up * 0.2f + aim * 1.0f, Quaternion.LookRotation(aim), 1.0f, 1.0f, BuildData.DomainColour(Domain.Iron));
                Arc(origin, aim, 4.2f, 150f, power, s, stagger: true, knock: 2.0f);
                if (kit) KnightFx.Hits(KnightFx.Cleave,Struck,origin,aim);
                CameraRig.ShakeAttack(1, origin, 1f, aim, skill: s.def.name, range: 30f);
            }
            else if (s.def.id == "spikes")
            {
                for (int i = 0; i < 4; i++)
                {
                    float d = 1.8f + i * 2.1f;
                    Battle.After(0.07f * i, () =>
                    {
                        Vector3 c = origin + aim * d; c.y = Horde.GroundY(c, origin.y);
                        FxPool.Play(FxPool.FxKey("bone_burst", s.level, s.evolved), c, Quaternion.LookRotation(aim), 0.9f, 1.4f);
                        Area(c, 1.7f, power * 0.7f, origin, s, stagger: true, knock: 1.2f);
                    });
                }
            }
            else if (s.def.id == "harvest")
            {
                // Hovl's Sword Slash 7 stays a dark screen-wide disc even at 0.75 (round-5 clips): the Synty arc, tinted crimson, reads better
                // round 6 (owner: "reads pinkish"): an alpha-blended copy of the arc (k_slash_blood) in deep blood crimson;
                // the additive original summed crimson with the warm ground into pink
                // round 15 (VFX): one Sigil harvest effect at the feet, tiered by level, radius / 4, no tint
                if (kit) KnightFx.HarvestSpin(h,origin,aim);
                else if (!Hero.LegacyAnim && Library.Fx("harvest")) FxPool.Play(FxPool.FxKey("harvest", s.level, s.evolved), origin, Quaternion.identity, 3.9f / 4f, 1.2f);
                else
                {
                    bool deep = !Hero.LegacyAnim && Library.Fx("k_slash_blood");
                    string arc = deep ? "k_slash_blood" : "slash_big";
                    Color col = deep ? BloodDeep : BuildData.DomainColour(Domain.Blood);
                    FxPool.Play(arc, origin + Vector3.up * 1.0f, Quaternion.LookRotation(aim), 1.4f, 1.0f, col);
                    FxPool.Play(arc, origin + Vector3.up * 1.0f, Quaternion.LookRotation(-aim), 1.4f, 1.0f, col);
                }
                int n = Arc(origin, aim, 3.9f, 360f, power, s, stagger: false, knock: 1.0f, bleed: power * 0.35f);
                if (kit) KnightFx.Hits(KnightFx.Harvest,Struck,origin,aim);
                if (h) h.Heal(h.HpMax * Mathf.Min(0.1f, 0.02f * n));
            }
            if (s.Has("sundering"))
                for (int i = 1; i <= 3; i++)
                    new ZoneFx(origin + aim * (1.4f * i), 1.3f, 2.5f, power * 0.25f, s, "fissure", BuildData.DomainColour(s.def.domain), null);
            if (!repeat && s.Has("echo"))
                Battle.After(0.4f, () => Strike(h, s, h ? h.transform.position : origin, aim, power * 0.6f, true));
        }

        /// Damage everything in a cone. Returns the number hit.
        /// Round 19: kills of the last Arc call (the autotest's "first swing that kills 3").
        public static int LastArcKills;
        static readonly List<Enemy> arcPick = new();
        // The Regent must already be inside the actual hit shape. Keep all other contacts in their original order.
        internal static void PreferContact(List<Enemy> contacts, Enemy preferred)
        {
            if (!preferred || contacts.Count < 2) return;
            int index = contacts.IndexOf(preferred);
            if (index <= 0) return;
            contacts.RemoveAt(index);
            contacts.Insert(0, preferred);
        }

        // 17 Dec (owner): the sword hits every foe in its shape; foes past the nearest `maxHits` take SwingFalloff damage.
        // A hidden rule: no card, stat line or tooltip mentions it.
        public const float SwingFalloff = .5f;
        static int fullHits;
        static void LimitSwingContacts(int maxHits)
        {
            if (WeaponBlow && Hero.I)
                PreferContact(arcPick, Hero.I.RegentInRange(Hero.I.transform.position, Hero.SwordAimReach));
            fullHits = maxHits;
        }

        /// maxHits: the nearest that many foes take full damage, the rest SwingFalloff; 0 = all full.
        public static int Arc(Vector3 origin, Vector3 aim, float range, float angle, float dmg, OwnedSkill s, bool stagger, float knock, float bleed = 0f, int chill = 0, float curse = 0f, int maxHits = 0, System.Action<Enemy> onDamage = null)
        {
            range *= Stats.Area;   // round 12: Frost points
            LastArcKills = 0;
            var horde = Horde.I; if (!horde) return 0;
            horde.Query(origin, range, hits);
            arcPick.Clear(); fullHits = 0;
            foreach (var e in hits)
            {
                Vector3 d = e.Pos - origin; d.y = 0;
                if (angle < 359f && d.sqrMagnitude > 0.36f && Vector3.Angle(aim, d) > angle * 0.5f) continue;
                arcPick.Add(e);
            }
            // nearest first (round 19: the limit; round 20: the VFX lane marks only the first 6 struck)
            if (arcPick.Count > 1) arcPick.Sort((a, b) => (a.Pos - origin).sqrMagnitude.CompareTo((b.Pos - origin).sqrMagnitude));
            LimitSwingContacts(maxHits);
            return Strike(arcPick, origin, aim, dmg, s, stagger, knock, bleed, chill, curse, onDamage);
        }

        static int Strike(List<Enemy> pick, Vector3 origin, Vector3 aim, float dmg, OwnedSkill s, bool stagger, float knock, float bleed, int chill, float curse, System.Action<Enemy> onDamage = null)
        {
            int n = 0, full = pick == arcPick ? fullHits : 0; fullHits = 0;
            Struck.Clear(); LastArcCrit = false;
            foreach (var e in pick.ToArray())
            {
                float d = n == 0 ? dmg * FirstFoe : full > 0 && n >= full ? dmg * SwingFalloff : dmg;
                float hp = e.hp;
                bool killed = HitOne(e, origin, d, s, stagger, knock, bleed, chill, curse, directContact: true);
                if (onDamage != null && e.hp < hp) onDamage(e);
                if (killed) LastArcKills++;
                Struck.Add(e);
                LastArcCrit |= LastCrit;
                bool drawn = false;
                if (s == null && SwingType.HasValue && WeaponFx.Hit != null && n < 8)
                {
                    Vector3 dir = e.Pos - origin; dir.y = 0;
                    drawn = WeaponFx.Hit(new HitCall
                    {
                        type = SwingType.Value, move = SwingMove, at = e.Pos + Vector3.up * 1.1f,
                        dir = dir.sqrMagnitude > .01f ? dir.normalized : aim, crit = LastCrit, killed = killed,
                        first = n == 0, rarity = Weapons.Rarity, domain = Weapons.Domain,
                        skeleton = e.kind == EnemyKind.SkeletonArcher ||
                            e.kind.id is "skeleton" or "armoured" or "captain" or "champion" or "oathbearer"
                    });
                }
                // sword hits: a small impact on the first two struck, so a crowd never whites out
                if (!drawn && s == null && n < 2 && !Hero.LegacyAnim) FxPool.Play("k_hit", e.Pos + Vector3.up * 1.1f, Quaternion.identity, 0.495f, 0.6f, ImpactTint);   // 5b: 0.55 to 0.495
                n++;
            }
            return n;
        }

        // round 20 (weapon types): the hero's swing sets these for the duration of one resolve (Hero.ResolveTyped)
        public static WeaponType? SwingType; public static string SwingMove;
        public static float ExtraCrit, WeaponBleed, StaggerSec, StaggerTaken, FirstFoe = 1f, FoeFreeze;
        /// Round 29: set while the hero's own weapon blow (light, chain or heavy swing, the mace's ring) is dealt: an ordinary
        /// hit for the flinch rules (Enemy.React), whatever its stagger flag.
        public static bool WeaponBlow;
        public static bool LastCrit, LastArcCrit;
        /// Deeds + Setups A3 (decision D2): set while Marshal's Cleave or its shockwaves deal their hits. They count as "your
        /// sword" for a Domain setup (Frost Chill, Blood heal, Hex second stroke), not for the flinch rules or Domain 3 (that
        /// is WeaponBlow, unchanged).
        public static bool WeaponSetup;
        /// Deeds + Setups A3: set while a Hex setup's second stroke deals its hits. Its crits never call another stroke and
        /// its damage reports as Setups.StrokeSource.
        public static bool SecondStroke;
        public static readonly List<Enemy> Struck = new();
        public static void ClearSwing() { SwingType = null; SwingMove = null; ExtraCrit = WeaponBleed = StaggerSec = StaggerTaken = FoeFreeze = 0f; FirstFoe = 1f; WeaponBlow = false; }

        /// A3: the swing statics, saved around a delayed second stroke and put back after it.
        public struct SwingState
        {
            internal WeaponType? type; internal string move;
            internal float extraCrit, bleed, staggerSec, staggerTaken, firstFoe, foeFreeze;
            internal bool blow;
        }
        public static SwingState SaveSwingState() => new()
        {
            type = SwingType, move = SwingMove, extraCrit = ExtraCrit, bleed = WeaponBleed, staggerSec = StaggerSec,
            staggerTaken = StaggerTaken, firstFoe = FirstFoe, foeFreeze = FoeFreeze, blow = WeaponBlow,
        };
        public static void RestoreSwingState(SwingState s)
        {
            SwingType = s.type; SwingMove = s.move; ExtraCrit = s.extraCrit; WeaponBleed = s.bleed; StaggerSec = s.staggerSec;
            StaggerTaken = s.staggerTaken; FirstFoe = s.firstFoe; FoeFreeze = s.foeFreeze; WeaponBlow = s.blow;
        }

        /// Round 20: the sword's thrust. A straight lane `length` long and `width` wide from the hero, the nearest first.
        public static int Line(Vector3 origin, Vector3 aim, float length, float width, float dmg, float knock, float bleed = 0f, int maxHits = 0)
        {
            length *= Stats.Area;
            LastArcKills = 0;
            var horde = Horde.I; if (!horde) return 0;
            horde.Query(origin + aim * length * 0.5f, length * 0.5f + width, hits);
            arcPick.Clear(); fullHits = 0;
            foreach (var e in hits)
            {
                Vector3 d = e.Pos - origin; d.y = 0;
                float along = Vector3.Dot(d, aim), side = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, aim)));
                if (along < -0.3f || along > length + e.kind.radius * e.scaleMul || side > width * 0.5f + e.kind.radius * e.scaleMul) continue;
                arcPick.Add(e);
            }
            arcPick.Sort((a, b) => Vector3.Dot(a.Pos - origin, aim).CompareTo(Vector3.Dot(b.Pos - origin, aim)));
            LimitSwingContacts(maxHits);
            return Strike(arcPick, origin, aim, dmg, null, true, knock, bleed, 0, 0f);
        }

        /// Round 20: the mace's ground ring. Every foe in the circle except those `skip` (already struck by the blow).
        public static int Ring(Vector3 c, float r, float dmg, Vector3 from, List<Enemy> skip, float staggerSec, float knock)
        {
            r *= Stats.Area;
            var horde = Horde.I; if (!horde) return 0;
            horde.Query(c, r, hits);
            int n = 0;
            float keep = StaggerSec; StaggerSec = staggerSec;
            hits.Sort((a, b) => (a.Pos - c).sqrMagnitude.CompareTo((b.Pos - c).sqrMagnitude));
            foreach (var e in hits.ToArray())
            {
                if (skip != null && skip.Contains(e)) continue;
                HitOne(e, c, dmg, null, false, knock, 0f, 0, 0f, directContact: true);
                n++;
            }
            StaggerSec = keep;
            return n;
        }

        public static int Area(Vector3 c, float r, float dmg, Vector3 from, OwnedSkill s, bool stagger = false, float knock = 0f, float bleed = 0f, int chill = 0, float curse = 0f, System.Action<Enemy> onKill = null)
        {
            r *= Stats.Area;
            var horde = Horde.I; if (!horde) return 0;
            horde.Query(c, r, hits);
            int n = 0;
            foreach (var e in hits.ToArray()) { if (HitOne(e, from, dmg, s, stagger, knock, bleed, chill, curse)) onKill?.Invoke(e); n++; }
            return n;
        }

        /// A8 (the Lone Hand's "main attack"): the sword's own blow (swings, the RMB heavy, the mace's ring), Marshal's Cleave and
        /// its shockwaves (WeaponSetup), and every Staff Bolt hit (the hero's attack skill: splits and the heavy burst too).
        static bool MainAttackHit(OwnedSkill s) =>
            WeaponSetup || (s == null ? WeaponBlow : s.def.id == "bolt" || s == Battle.Build?.attack);

        /// One hit with statuses. Returns true if it killed.
        public static bool HitOne(Enemy e, Vector3 from, float dmg, OwnedSkill s, bool stagger, float knock, float bleed, int chill, float curse, float tideTravel = 0, bool directContact = false)
        {
            if (!e.Alive) return false;
            string skillId = s?.def.id ?? (WeaponBlow ? Battle.Build?.attack.def.id : null);
            if (dmg > 0f) dmg *= Forks.HitMultiplier(e, skillId);
            if (dmg > 0f && Setups.LoneHandBattle && MainAttackHit(s)) dmg *= Setups.MainAttackMul;   // A8: the Lone Hand
            bool crit = Forks.ForcesCrit(e, skillId) || Random.value < 0.1f + Stats.Crit + (s == null ? ExtraCrit : 0f);   // round 12: Hex points; round 20: the sword's own +10%
            LastCrit = crit;
            if (crit && Gear.Relic("black_verdict_signet") >= 0) e.ApplyCurse(Gear.Sig("black_verdict_signet"));   // round 19: Black Verdict Signet
            if (Stats.LifeSteal > 0f && Hero.I && dmg > 0f) Hero.I.LifeSteal(dmg * Stats.LifeSteal, directContact);   // round 17: capped   // Blood points
            if (crit) dmg *= Stats.CritDamage;   // round 17: Cruel Mark
            if (curse > 0) e.ApplyCurse(curse);
            if (s != null && s.def.domain == Domain.Bone) e.ApplyBrittle(4f);
            // round 20: the mace's blow. Captains, elites, Wardens and lords do not stop; they take 15% more instead
            bool special = Enemy.OldFlinch ? e.kind.elite || e.kind.boss || e.kind.captain || e.kind.warden : e.Unflinching;   // round 29: brutes too
            if (s == null && StaggerSec > 0f && special) dmg *= 1f + StaggerTaken;
            if (s == null && WeaponBleed > 0f) bleed += dmg * WeaponBleed;   // round 20: the axe (15% of the hit over 3 s)
            if (bleed > 0) e.ApplyBleed(bleed / 3f, 3f);
            bool weaponHit = s?.def.id == "bolt" || (s == null && WeaponBlow && directContact);
            bool setupHit = weaponHit || WeaponSetup;   // A3: a Domain setup's "your sword" also covers the cleave and shockwaves
            float hpBefore = e.hp;
            string source = SecondStroke ? Setups.StrokeSource : s != null ? Battle.Build?.Name(s) : null;
            bool killed = dmg > 0 && e.Hurt(dmg, from, stagger, knock, crit, source, tideTravel, weaponHit);
            if (!killed && s == null && StaggerSec > 0f && !special) e.Stagger(StaggerSec);
            if (!CameraRig.ReduceMotion && !killed && s == null && FoeFreeze > 0f && e.anim) e.anim.HitStop(FoeFreeze);   // round 20: the mace's weight
            if (!killed && chill > 0) e.ApplyChill(chill);
            if (dmg > 0 && Battle.Build != null && Battle.Build.HasKeystone("bloodprice") && s != null && Hero.I) Hero.I.Heal(dmg * 0.06f, directContact);
            if (setupHit && (killed || e.hp < hpBefore)) Setups.WeaponHit(Hero.I, e, dmg, crit);   // A3: Frost, Blood, Hex
            return killed;
        }

        // ------------------------------------------------------------------ Projectile

        static void Projectile(Hero h, OwnedSkill s, Vector3 origin, Vector3 aim, float power, bool repeat)
        {
            var regent = h && !repeat ? h.RegentInRange(origin, Hero.ProjectileAimReach) : null;
            if (regent)
            {
                var to = regent.Pos - origin; to.y = 0f;
                if (to.sqrMagnitude > 0.0001f) aim = to.normalized;
            }
            Vector3 start = origin + Vector3.up * 1.25f + aim * 0.8f;
            if (s.def.id == "shards")
            {
                int n = s.Has("volley") ? 9 : 5;
                for (int i = 0; i < n; i++) Missile.Fire(s, start, Quaternion.Euler(0, Mathf.Lerp(-24f, 24f, i / (float)(n - 1)), 0) * aim, power * (s.Has("volley") ? 0.6f : 1f), true, preferredRegent: regent);
            }
            else if (s.Has("volley"))
                for (int i = -1; i <= 1; i++) Missile.Fire(s, start, Quaternion.Euler(0, i * 14f, 0) * aim, power * 0.6f, true, preferredRegent: regent);
            else Missile.Fire(s, start, aim, power, true, preferredRegent: regent);
        }

        // ------------------------------------------------------------------ Zone

        static void Zone(Hero h, OwnedSkill s, Vector3 origin, Vector3 aim, float power, bool repeat)
        {
            bool drift = s.Has("drifting");
            Vector3 c;
            if (drift || s.def.id == "gravecircle") c = origin;
            else
            {
                var lt = h ? h.LockTarget : null;
                if (h && !repeat) lt = h.RegentInRange(origin, Hero.ZoneAimReach) ?? lt;
                if (lt) c = lt.Pos;
                else if (h && h.hasAimPoint) { Vector3 d = h.aimPoint - origin; d.y = 0; c = origin + Vector3.ClampMagnitude(d, 12f); }   // round 9: at the cursor
                else c = origin + aim * 7f;
            }
            c.y = Horde.GroundY(c, origin.y);
            float r = s.def.id == "gravecircle" ? 4.5f : 4f, life = s.def.id == "gravecircle" ? 6f : 5f;
            new ZoneFx(c, r, life, power, s, s.def.id, BuildData.DomainColour(s.def.domain), drift && h ? h.transform : null);
        }

        // ------------------------------------------------------------------ Ward

        static void Ward(Hero h, OwnedSkill s, float power)
        {
            if (!h) return;
            float dur = s.def.id == "aegis" ? 6f : 5f;
            h.RaiseWard(s, dur, power);
            if (s.Has("rallying")) h.Rally();
        }

        // ------------------------------------------------------------------ dominion / keystone hooks

        public static void LastRite(Vector3 at)
        {
            var build = Battle.Build;
            if (build?.lastSkillId == null || build.lastSkillDamage <= 0f || !Horde.I) return;
            rites.Enqueue((at, build.lastSkillDamage));
            if (releasingRites) return;
            releasingRites = true;
            try
            {
                var nearby = new List<Enemy>();
                while (rites.Count > 0)
                {
                    var pulse = rites.Dequeue();
                    FxPool.Play("burst_hex", pulse.at + Vector3.up, 1f, 1.2f);
                    Horde.I.Query(pulse.at, DomainRules.RiteRadius * Stats.Area, nearby);
                    int n = 0;
                    foreach (var e in nearby)
                    {
                        if (!e.Alive) continue;
                        e.Hurt(pulse.power, pulse.at, false, 0f, false, "Last Rite");
                        n++;
                    }
                    build.LogBonus(Domain.Hex, 9, "burst hit", n);
                }
            }
            finally { rites.Clear(); releasingRites = false; }
        }
    }

    /// A ground zone (Hoarfrost Field, Grave Circle, Sundering fissures, Spreading copies). Ticks every 0.5 s.
    public class ZoneFx
    {
        public static readonly List<ZoneFx> Live = new();
        Vector3 c; readonly float r, power; float end;
        public bool Done;
        public void EndNow() { end = Mathf.Min(end, Time.time); }
        /// Round 15: a held zone replaced by its next tier: stop at once, no end flourish.
        public void EndSilent() { silent = true; end = Mathf.Min(end, Time.time); }
        bool silent; public string FxKeyUsed; float nextTick; readonly OwnedSkill s; readonly string kind; readonly Transform follow;
        readonly bool plantedArt;
        internal bool SilentEnd => silent;
        readonly GameObject fx; int spawned; readonly bool mini;
        // round 6 frost field (k_frost_field): crystals that grow and sink, a ground film and ring that fade
        Transform[] crystals; float[] crystalScale; Renderer[] films; Color[] filmTint; float born; bool closing;
        static MaterialPropertyBlock filmMpb;

        public ZoneFx(Vector3 centre, float radius, float life, float power, OwnedSkill skill, string kind, Color tint, Transform follow, bool mini = false, bool plantedArt = false)
        {
            c = centre; r = radius; this.power = power; s = skill; this.kind = kind; this.follow = follow; this.mini = mini;
            this.plantedArt = plantedArt;
            end = Time.time + life; nextTick = Time.time + 0.15f;
            string fxKey = kind == "hoarfrost" ? "zone_frost" : kind == "gravecircle" ? (Forks.B(skill) ? "zone_hex_t3" : "zone_hex") : kind == "fissure" ? "fissure" : "zone_frost";
            if (skill != null && (kind == "hoarfrost" || kind == "gravecircle" && !Forks.UsesForks(skill.def.id)))
                fxKey = FxPool.FxKey(fxKey, skill.level, skill.evolved);   // round 15 tiers for Mastery skills
            FxKeyUsed = plantedArt ? "gravecircle.b.rim" : fxKey;
            born = Time.time;
            // round 7: Sigil zones (zone_frost, zone_hex) paint themselves onto the ground (depth-projected): no fitting needed
            if (!plantedArt)
                fx = FxPool.Play(fxKey, c + Vector3.up * 0.02f, Quaternion.identity, radius / 4f, life + 1.5f, tint, follow);
            // the Synty blizzard billows into a screen-wide grey cloud near the camera (round-5 clips): legacy only
            if (kind == "hoarfrost" && Hero.LegacyAnim) FxPool.Play("blizzard", c, Quaternion.identity, radius / 4f, life + 0.5f, default, follow);
            Live.Add(this);
        }

        Vector3 Centre => follow ? follow.position : c; internal Vector3 At => Centre; internal float Radius => r;   // 2026-12-05 review proof (aura captures)

        void SetupField(bool conform)
        {
            var cl = new List<Transform>(); var fl = new List<Renderer>();
            foreach (Transform t in fx.transform)
            {
                if (t.name.StartsWith("crystal_")) cl.Add(t);
                else if (t.name == "film" || t.name == "ring") fl.Add(t.GetComponent<Renderer>());
            }
            crystals = cl.ToArray(); crystalScale = new float[crystals.Length];
            for (int i = 0; i < crystals.Length; i++)
            {
                float.TryParse(crystals[i].name.Substring(8), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out crystalScale[i]);
                crystals[i].localScale = Vector3.zero;
            }
            films = fl.ToArray(); filmTint = new Color[films.Length];
            for (int i = 0; i < films.Length; i++) filmTint[i] = films[i] && films[i].sharedMaterial ? films[i].sharedMaterial.GetColor("_TintColor") : Color.white;
            if (filmMpb == null) filmMpb = new MaterialPropertyBlock();
            // lay the film, ring and crystals on the ground (Cold Harrow is not flat): one runtime mesh per pooled copy
            Transform root = fx.transform; float s = Mathf.Max(0.01f, root.lossyScale.x); Vector3 o = root.position;
            Mesh mesh = null;
            foreach (var r in films)
            {
                var mf = r ? r.GetComponent<MeshFilter>() : null; if (!mf || !mf.sharedMesh) continue;
                if (mesh == null)
                {
                    mesh = mf.sharedMesh;
                    if (!mesh.name.EndsWith("#")) { mesh = Object.Instantiate(mesh); mesh.name += "#"; mesh.MarkDynamic(); }
                }
                mf.sharedMesh = mesh;
            }
            if (mesh != null)
            {
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    float y = 0.03f / s;
                    if (conform) { var w = o + new Vector3(v[i].x * s, 0, v[i].z * s); y = (Horde.GroundY(w, o.y) - o.y + 0.05f) / s; }
                    v[i].y = y;
                }
                mesh.vertices = v; mesh.RecalculateBounds();
            }
            foreach (var t in crystals)
            {
                var lp = t.localPosition;
                lp.y = conform ? (Horde.GroundY(o + new Vector3(lp.x * s, 0, lp.z * s), o.y) - o.y - 0.04f) / s : 0f;
                t.localPosition = lp;
            }
            AnimateField();
        }

        static float EaseOutBack(float x) { x = Mathf.Clamp01(x); float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2); }

        void AnimateField()
        {
            if (crystals == null || !fx) return;
            float age = Time.time - born;
            float shrink = closing ? 1f - Mathf.Clamp01((Time.time - end) / 0.5f) : 1f;
            for (int i = 0; i < crystals.Length; i++)
            {
                float g = EaseOutBack(age * 4f - i * 0.05f);
                if (crystals[i]) crystals[i].localScale = Vector3.one * crystalScale[i] * Mathf.Max(0f, g) * shrink;
            }
            float a = Mathf.Min(Mathf.Clamp01(age / 0.3f), shrink);
            for (int i = 0; i < films.Length; i++)
            {
                if (!films[i]) continue;
                var c = filmTint[i]; c.a *= a;
                filmMpb.SetColor("_TintColor", c);
                films[i].SetPropertyBlock(filmMpb);
            }
        }

        public static void TickAll()
        {
            for (int i = Live.Count - 1; i >= 0; i--) if (!Live[i].Tick()) { Live[i].Done = true; Live.RemoveAt(i); }
        }

        bool Tick()
        {
            if (crystals != null) AnimateField();
            if (closing)
            {
                if (Time.time < end + 0.55f) return true;
                foreach (var r in films) if (r) r.SetPropertyBlock(null);
                return false;
            }
            if (Time.time >= nextTick)
            {
                nextTick += 0.5f;
                Vector3 cc = Centre;
                bool frost = kind == "hoarfrost" || (s != null && s.def.domain == Domain.Frost);
                bool hex = kind == "gravecircle" || (s != null && s.def.domain == Domain.Hex);
                if (!Hero.LegacyAnim && (kind == "hoarfrost" || kind == "gravecircle"))
                {
                    bool fr = kind == "hoarfrost";
                    FxPool.Play(fr ? "zone_frost_tick" : "zone_hex_tick", cc + Vector3.up * 0.02f, Quaternion.identity, r / 4f, 1.5f);
                    if (fr) { var j = Random.insideUnitCircle * r * 0.7f; FxPool.Play("frost_hit", cc + new Vector3(j.x, 0.6f, j.y), Quaternion.identity, 1f, 1.2f); }
                }
                Skills.Area(cc, r, power, cc, s, chill: frost ? (s != null ? SkillTracks.FrostChill(s) : 1) : 0, curse: hex ? 4f : 0f,
                    onKill: e => { if (s != null && s.Has("spreading") && !mini && spawned < 3) { spawned++; new ZoneFx(e.Pos, 2f, 2.5f, power * 0.6f, s, kind, BuildData.DomainColour(s.def.domain), null, true); } });
            }
            if (Time.time >= end)
            {
                if (s != null && s.Has("collapse") && !mini && kind != "fissure")
                {
                    Vector3 cc = Centre;
                    var list = new List<Enemy>();
                    if (Horde.I) Horde.I.Query(cc, r + 1f, list);
                    foreach (var e in list) { Vector3 d = cc - e.Pos; d.y = 0; e.transform.position += Vector3.ClampMagnitude(d, 2f); }
                    FxPool.Play(Hero.LegacyAnim ? "burst" : Skills.BurstKey(s.def.domain), cc + Vector3.up * 0.3f, Quaternion.identity, r / 3f, 1.5f, BuildData.DomainColour(s.def.domain));
                    Skills.Area(cc, r, power * 3f, cc, s, stagger: true, knock: 1f);
                }
                if (silent) { FxPool.Stop(fx, 0f); return false; }
                if (plantedArt)
                {
                    var battle = Battle.I;
                    var centre = Centre;
                    Battle.After(KnightFxFork.StakeSink3, () =>
                    {
                        if (!battle || Battle.I != battle || battle.over) return;
                        var endFx = FxPool.Play("zone_hex_end", centre + Vector3.up * .02f, Quaternion.identity, r / 4f, 2f);
                        if (!endFx) return;
                        var mask = endFx.GetComponent<PathArtMaskLane3>() ?? endFx.AddComponent<PathArtMaskLane3>();
                        mask.Apply("dark");
                    });
                    return false;
                }
                if (!Hero.LegacyAnim && (kind == "hoarfrost" || kind == "gravecircle"))
                {
                    FxPool.Play(kind == "hoarfrost" ? "zone_frost_end" : "zone_hex_end", Centre + Vector3.up * 0.02f, Quaternion.identity, r / 4f, 2f);
                    FxPool.Stop(fx, 0f);
                    return false;
                }
                FxPool.Stop(fx, 0.8f);
                return false;
            }
            return true;
        }

        public static void Clear()
        {
            foreach (var zone in Live)
                if (zone.plantedArt) { zone.silent = true; zone.Done = true; }
            Live.Clear();
        }
    }

    /// Projectiles: the hero's skills and the necromancer's grave-bolt. Moved by hand, no physics.
    public class Missile
    {
        public static readonly List<Missile> Live = new();
        Vector3 pos, dir; float speed, travelled, range, power; int pierce; OwnedSkill s; bool forks, returning, homing, enemy, arrow;
        readonly HashSet<Enemy> struck = new();
        GameObject fx; bool back; Enemy preferredRegent;

        public static void Fire(OwnedSkill s, Vector3 from, Vector3 dir, float power, bool canFork, int pierceOverride = -1, Enemy preferredRegent = null)
        {
            bool lance = s.def.id == "lance", bone = s.def.id == "shards";
            var m = new Missile
            {
                pos = from, dir = dir.normalized, s = s, power = power * Stats.ProjectileDamage, speed = lance ? 28f : bone ? 24f : 20f, range = lance ? 22f : bone ? 12f : 24f,
                pierce = lance ? 3 : 1, forks = canFork && s.Has("fork"), returning = s.Has("returning"), homing = !lance && !bone,
            };
            m.preferredRegent = preferredRegent;
            if (bone && preferredRegent) m.range = Hero.ProjectileAimReach;
            if (pierceOverride > 0) m.pierce = pierceOverride;
            m.fx = FxPool.Play(lance ? FxPool.FxKey("missile_frost", s.level, s.evolved) : bone ? "missile_bone" : FxPool.FxKey("missile_hex", s.level, s.evolved), from, Quaternion.LookRotation(dir), lance ? 1.0f : 0.9f, 4f, BuildData.DomainColour(s.def.domain));
            Live.Add(m);
        }

        internal static void EnemyBolt(Vector3 from, Vector3 at, float dmg, int soundRank = 0, Battle.MarchTell? tell = null)
        {
            Vector3 d = at - from; d.y *= 0.3f;
            var m = new Missile { pos = from, dir = d.normalized, speed = 12f, range = 26f, power = dmg, enemy = true, enemySoundRank = soundRank, enemyTell = tell };
            m.fx = FxPool.Play("missile_enemy", from, Quaternion.LookRotation(m.dir), 1.0f, 4f, new Color(0.55f, 1f, 0.75f, 1f));
            Live.Add(m);
        }

        /// Round 17: the skeleton archer's arrow (Synty's medieval arrow prefab, 12 m/s like the grave-bolt).
        internal static void EnemyArrow(Vector3 from, Vector3 at, float dmg, int soundRank = 0, Battle.MarchTell? tell = null)
        {
            if (!Library.Fx("arrow")) { EnemyBolt(from, at, dmg, soundRank, tell); return; }
            Vector3 d = at - from; d.y *= 0.3f;
            var m = new Missile { pos = from, dir = d.normalized, speed = 12f, range = 26f, power = dmg, enemy = true, arrow = true, enemySoundRank = soundRank, enemyTell = tell };
            m.fx = FxPool.Play("arrow", from, Quaternion.LookRotation(m.dir), 1.0f, 4f);
            Live.Add(m);
        }

        /// Round 30: the Pale Regent's shots (the Marrow volley's shards, the Witchmark): an effect already playing (fx) or a
        /// pooled key, a hit key, a weak homing turn rate (radians a second, 0 = straight) and what happens on a hit.
        public static void EnemyShot(Vector3 from, Vector3 dir, float dmg, float speed, float range, GameObject fxObj, string fxKey, string hitKey, float homing, string tag, System.Action<Vector3> onHit = null)
        {
            dir.y = 0; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            var m = new Missile { pos = from, dir = dir, speed = speed, range = range, power = dmg, enemy = true, enemySoundRank = 5, enemyHome = homing, enemyHitKey = hitKey, enemyTag = tag, enemyOnHit = onHit };
            m.fx = fxObj ? fxObj : FxPool.Play(fxKey, from, Quaternion.LookRotation(dir), 1.0f, range / Mathf.Max(1f, speed) + 1f);
            Live.Add(m);
        }
        int enemySoundRank;
        Battle.MarchTell? enemyTell;
        float enemyHome; string enemyHitKey, enemyTag; System.Action<Vector3> enemyOnHit;

        public static void TickAll(float dt) { for (int i = Live.Count - 1; i >= 0; i--) if (!Live[i].Tick(dt)) Live.RemoveAt(i); }
        public static void Clear() { Live.Clear(); }

        static readonly List<Enemy> near = new();

        bool Tick(float dt)
        {
            if (homing && !enemy && Horde.I)
            {
                var t = preferredRegent && Battle.I && Battle.I.ExposedRegent == preferredRegent && !struck.Contains(preferredRegent)
                    ? preferredRegent : Horde.I.Nearest(pos + dir * 4f, 7f, Hero.I ? Hero.I.RegentForAutoAim : null);
                if (t && !struck.Contains(t)) { Vector3 want = (t.Pos + Vector3.up - pos).normalized; dir = Vector3.RotateTowards(dir, want, dt * 4f, 0f); }
            }
            if (back && Hero.I) dir = (Hero.I.transform.position + Vector3.up * 1.2f - pos).normalized;
            Vector3 step = dir * speed * dt;
            pos += step; travelled += step.magnitude;
            if (fx) fx.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));

            if (enemy)
            {
                var h = Hero.I;
                if (enemyHome > 0f && h && !h.Dead) { Vector3 want = h.transform.position + Vector3.up * 1.1f - pos; want.y = 0; if (want.sqrMagnitude > 0.01f) { var d2 = Vector3.RotateTowards(new Vector3(dir.x, 0, dir.z), want.normalized, dt * enemyHome, 0f); dir = d2.normalized; } }
                if (h && !h.Dead && (h.transform.position + Vector3.up - pos).sqrMagnitude < 0.8f)
                {
                    Hero.HitTag = enemyTag ?? (arrow ? "arrow" : "bolt");
                    if (Battle.I) Battle.I.ApplyMarchProjectileHit(h, power, enemySoundRank, enemyTell, pos - dir);
                    else h.TakeHit(power, null, enemySoundRank, pos - dir);
                    Hero.HitTag = null;
                    if (enemyHitKey != null) FxPool.Play(enemyHitKey, pos, Quaternion.identity, 0.8f, 1.2f);
                    End(); enemyOnHit?.Invoke(pos); return false;
                }
                if (travelled >= range) { End(); return false; }
                return true;
            }

            if (Horde.I)
            {
                Horde.I.Query(pos, 0.6f, near);
                if (preferredRegent && Battle.I && Battle.I.ExposedRegent == preferredRegent) Skills.PreferContact(near, preferredRegent);
                foreach (var e in near)
                {
                    if (struck.Contains(e)) continue;
                    if (preferredRegent && s.def.id == "shards" && travelled - step.magnitude >= 12f && e != preferredRegent) continue;
                    struck.Add(e);
                    bool lance = s.def.id == "lance", bone = s.def.id == "shards";
                    GMAudio.PlayNearest(lance ? "lance.hit" : bone ? "shards.hit" : "witchmark.hit", e.Pos);
                    FxPool.Play(lance ? "frost_hit" : bone ? "bone_hit" : "curse_hit", e.Pos + Vector3.up, Quaternion.identity, 0.6f, 1.2f, BuildData.DomainColour(s.def.domain));
                    bool killed = Skills.HitOne(e, pos - dir, power, s, false, 0.4f, 0f, lance ? 2 : 0, lance || bone ? 0f : 8f);
                    if (killed && forks)
                    {
                        forks = false;
                        for (int i = -1; i <= 1; i++) Fire(s, pos, Quaternion.Euler(0, i * 35f, 0) * dir, power * 0.7f, false);
                    }
                    pierce--;
                    if (pierce <= 0) { EndOfFlight(); return false; }
                }
            }
            if (back && Hero.I && (Hero.I.transform.position + Vector3.up * 1.2f - pos).sqrMagnitude < 1f) { End(); return false; }
            if (travelled >= range)
            {
                if (returning && !back) { back = true; travelled = 0; struck.Clear(); pierce = Mathf.Max(pierce, 2); return true; }
                EndOfFlight(); return false;
            }
            return true;
        }

        void EndOfFlight()
        {
            if (!enemy && s != null && s.def.id == "lance" && s.evolved)
            {
                GMAudio.Play("winterspear.nova", pos);
                FxPool.Play("nova_frost", pos, Quaternion.identity, 1.4f, 1.6f, BuildData.DomainColour(Domain.Frost));
                Skills.Area(pos, 4.5f, power * 0.8f, pos, s, chill: 4);
            }
            End();
        }

        void End() { FxPool.Stop(fx, enemy || Hero.LegacyAnim ? 0.3f : 0f); }   // Sigil missiles are held: stop at once
    }
}
