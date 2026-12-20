using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Abilities
    {
        const float DrivenRadius = 1.5f, DrivenPower = .4f, DrivenStagger = .3f;
        const float EarthshakerDelay = .25f, EarthshakerReach = 1.5f;
        const float IronFootingDamage = .75f, IronFootingSeconds = 1.5f;
        const float WaveSpeed = 14f, WaveReach = 6f, LongWaveReach = 12f;
        const float WaveRadius = 2.2f, WaveFirstHit = 2.5f, WaveHitSpacing = 3f;
        const float WavePower = .6f, WaveKnock = 1.8f, WaveStagger = .5f;
        const float VerdictSpread = 20f, VerdictPower = .8f;

        internal static float ForkCleaveWaveReach() => Forks.Has("cleave.b.longreach") ? LongWaveReach : WaveReach;

        internal static bool SandboxCleaveNext
        {
            get
            {
                var skill = S("cleave");
                return On && Hero.I && Hero.I.state == Hero.State.Attack && !HeroKit.Current.ranged &&
                    Battle.Build?.attack.def.id == "cleave" && (Forks.A(skill) || HeroKit.OldKnight) &&
                    (swings + 1) % SkillTracks.CleaveEvery(skill) == 0;
            }
        }

        // Returning true replaces the ordinary weapon art. Sundering Blow adds its wave to that art.
        public static bool OnSwing(Hero h, Vector3 o, Vector3 aim)
        {
            var s = S("cleave");
            if (s == null || HeroKit.Current.ranged || Battle.Build?.attack.def.id != "cleave") return false;
            bool legacy = HeroKit.OldKnight, sundering = Forks.B(s) && !legacy;
            if (!legacy && !Forks.A(s) && !sundering) return false;
            // A2 (D1): the hero already counted this swing (Hero.WeaponSwings); the cleave fires on the same count the
            // setups' heavy swing reads.
            if (swings % SkillTracks.CleaveEvery(s) != 0)
            {
                SandboxCastTrace.Skip("cleave", "Building swing count");
                return false;
            }
            if (!On)
            {
                if (!legacy) return false;
                Skills.Cast(h, s, o, aim);
                return true;
            }
            Fired("cleave");
            float power = Power(s, h);
            int swing = Setups.CurrentSwing;   // A3: the cleave and its waves belong to this swing (one second stroke a swing)
            if (sundering)
            {
                h.AtWeaponContact(pose => SunderingCast(h, s, o, aim, power, pose, swing));
#if GM_SANDBOX
                SandboxArena.Current?.RecordAbilityFx("cleave", h);
#endif
                return false;
            }

            bool first = KnightFxFork.BeginLane2Cast(h, s, o);
            if (Forks.Has("cleave.a.ironfooting")) Forks.Guard("ironfooting", IronFootingDamage, IronFootingSeconds);
            SkillTracks.CleaveForm(s, out float radius, out float arc, out float knock, out var type);
            using var impact = FxPool.SuppressKnightImpact();
            h.ShowKnightCleaveFx(o, aim, radius * Stats.Area, arc);
            var visualFoes = new HashSet<Enemy>();
            var battle = Battle.I;
            Dictionary<Enemy, Vector3> before = null;
            if (Forks.Has("cleave.a.drivenback") && Horde.I)
            {
                var nearby = new List<Enemy>();
                Horde.I.Query(o, radius * Stats.Area, nearby);
                before = new Dictionary<Enemy, Vector3>(nearby.Count);
                foreach (var foe in nearby) before.Add(foe, foe.knock);
            }
            // A3 (D2): the cleave counts as "your sword" for a Domain setup (Frost, Blood, Hex)
            Setups.BeginBlow();
            Skills.WeaponSetup = true;
            try
            {
                if (type == WeaponType.Mace)
                    Skills.Area(o, radius, power, o, s, stagger: true, knock: knock);
                else
                {
                    Skills.Arc(o, aim, radius, arc, power, s, stagger: true, knock: knock,
                        bleed: type == WeaponType.Axe ? power * .30f : 0f);
                    KnightFx.Hits(KnightFx.Cleave, Skills.Struck, o, aim, alreadyShown: visualFoes);
                }
            }
            finally { Skills.WeaponSetup = false; }
            if (Setups.EndBlow())
                Setups.CallStroke(h, swing, new Setups.Stroke
                {
                    origin = o, aim = aim, circle = type == WeaponType.Mace, reach = radius, arc = arc, damage = power,
                    knock = Setups.StrokeKnock, skill = s,
                });
            if (before != null)
                foreach (var (foe, prior) in before)
                    if (foe.Alive && foe.state == Enemy.State.Flinch && foe.knock.sqrMagnitude > .01f && foe.knock != prior)
                        foe.StartCoroutine(DrivenBack(battle, h, s, foe, power));

            if (Forks.Has("cleave.a.last"))
                Battle.After(EarthshakerDelay, () =>
                {
                    if (!ForkCombatLane2.Live(battle, h, s)) return;
                    Vector3 centre = h.transform.position;
                    KnightFxFork.Earthshaker(centre, aim, radius * EarthshakerReach * Stats.Area, first);
                    KnightCleaveWave(h, s, centre, centre, aim, radius * EarthshakerReach, power * WavePower,
                        WaveKnock, true, 0f, visualFoes, swing: swing);
                });
            else if (legacy && Battle.Build.Name(s) != s.def.name)
            {
                // The old Knight keeps the three successive Verdict impacts.
                for (int i = 0; i < 3; i++)
                {
                    Vector3 centre = o + aim * (2.5f + i * 3.4f);
                    Battle.After(.12f * i, () =>
                    {
                        if (!ForkCombatLane2.Live(battle, h, s)) return;
                        GMAudio.Play("verdict.wave", centre);
                        KnightFx.CleaveGround(centre, aim, 2.4f * Stats.Area);
                        KnightCleaveWave(h, s, centre, o, aim, 2.4f, power * VerdictPower,
                            2.2f, true, 0f, visualFoes, swing: swing);
                    });
                }
            }
            else if (legacy && SkillTracks.HasShockwave(s))
                Battle.After(type == WeaponType.Mace ? EarthshakerDelay : .1f, () =>
                {
                    if (!ForkCombatLane2.Live(battle, h, s)) return;
                    bool mace = type == WeaponType.Mace;
                    Vector3 centre = mace ? h.transform.position : o + aim * 3.2f;
                    float reach = mace ? radius * EarthshakerReach : WaveRadius;
                    KnightFx.CleaveGround(centre, aim, reach * Stats.Area);
                    KnightCleaveWave(h, s, centre, mace ? centre : o, aim, reach, power * WavePower,
                        WaveKnock, true, 0f, visualFoes, swing: swing);
                });
#if GM_SANDBOX
            SandboxArena.Current?.RecordAbilityFx("cleave", h);
#endif
            return true;
        }

        static IEnumerator DrivenBack(Battle battle, Hero h, OwnedSkill skill, Enemy thrown, float power)
        {
            int life = thrown.serial;
            Vector3 start = thrown.Pos;
            while (thrown && thrown.Alive && thrown.serial == life && thrown.state == Enemy.State.Flinch &&
                   thrown.knock.sqrMagnitude > .01f && ForkCombatLane2.Live(battle, h, skill))
                yield return null;
            if (!thrown || !thrown.Alive || thrown.serial != life || !ForkCombatLane2.Live(battle, h, skill) ||
                Flat(thrown.Pos - start).sqrMagnitude <= .01f) yield break;
            var at = thrown.Pos;
            var hits = new List<Enemy>();
            Horde.I.Query(at, DrivenRadius, hits);
            ForkCombatLane2.AttributedHit(h, () =>
            {
                foreach (var foe in hits)
                    if (foe != thrown && Techniques.Targetable(foe))
                        Techniques.Lane2StaggerHit(foe, at, power * DrivenPower, skill, true, 0f, DrivenStagger);
            });
        }

        static void SunderingCast(Hero h, OwnedSkill s, Vector3 origin, Vector3 aim, float power, Hero.WeaponContact pose, int swing)
        {
            var battle = Battle.I;
            if (!ForkCombatLane2.Live(battle, h, s)) return;
            Vector3 start = pose.valid ? pose.head : origin + aim * .8f + Vector3.up;
            bool first = KnightFxFork.BeginLane2Cast(h, s, start);
            bool stagger = Forks.Has("cleave.b.breakingwave");
            bool verdict = Forks.Has("cleave.b.last");
            float reach = ForkCleaveWaveReach();
            int spread = verdict ? 1 : 0;
            var shown = new HashSet<Enemy>();
            var forward = Flat(h.transform.forward).normalized;
            var heroAt = h.transform.position;
            var visualStart = start + forward * Mathf.Max(0f, .95f - Vector3.Dot(start - heroAt, forward));
            for (int i = -spread; i <= spread; i++)
            {
                Vector3 dir = ForkCombatLane2.Turn(aim, i * VerdictSpread);
                var visualDirection = ForkCombatLane2.Turn(forward, i * VerdictSpread);
                KnightFxFork.SunderingWave(visualStart, visualDirection, reach, reach / WaveSpeed, first);
                for (float distance = WaveFirstHit; distance < reach; distance += WaveHitSpacing)
                {
                    Vector3 centre = start + dir * distance;
                    Battle.After(distance / WaveSpeed, () =>
                    {
                        if (!ForkCombatLane2.Live(battle, h, s)) return;
                        KnightCleaveWave(h, s, centre, start, dir, WaveRadius, power * WavePower * (verdict ? VerdictPower : 1f),
                            WaveKnock, stagger, WaveStagger, null, shown, first, swing);
                    });
                }
            }
        }

        static void KnightCleaveWave(Hero hero, OwnedSkill skill, Vector3 centre, Vector3 from, Vector3 aim,
            float radius, float power, float knock, bool stagger, float stop, HashSet<Enemy> visualFoes,
            HashSet<Enemy> sunderingShown = null, bool first = false, int swing = -1)
        {
            var victims = new List<Enemy>();
            Horde.I.Query(centre, radius * Stats.Area, victims);
            victims.RemoveAll(foe => !Techniques.Targetable(foe));
            // A3 (D2): the shockwave counts as "your sword" for a Domain setup. A crit in this ring calls the swing's one
            // second stroke (if the swing has not called it yet): the same ring, same place, 0.35 s later.
            Setups.BeginBlow();
            Skills.WeaponSetup = true;
            try
            {
                ForkCombatLane2.AttributedHit(hero, () =>
                {
                    foreach (var foe in victims)
                        if (foe.Alive) Techniques.Lane2StaggerHit(foe, from, power, skill, stagger, knock, stop);
                });
            }
            finally { Skills.WeaponSetup = false; }
            if (Setups.EndBlow())
                Setups.CallStroke(hero, swing, new Setups.Stroke
                {
                    origin = centre, aim = aim, circle = true, reach = radius, damage = power, knock = Setups.StrokeKnock, skill = skill,
                });
            if (visualFoes != null)
                KnightFx.Hits(KnightFx.Cleave, victims, from, aim, alreadyShown: visualFoes);
            if (sunderingShown != null)
                KnightFxFork.SunderingContacts(victims, aim, sunderingShown, first);
        }
    }
}
