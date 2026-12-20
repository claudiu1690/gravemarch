// Owner: stream A (Deeds + Setups, round A4, 18 Dec). The Bone setups (Gravebreaker, Bone-Reader): bones circling the hero.
// One bone grows each time the heavy swing hits (the shared swing count's cleave swing: every 3rd, 2nd with Relentless /
// Quick Verdict) or the Sorcerer's heavy third cast hits; up to BoneMax. Each bone held cuts the damage the hero takes,
// inside Stats.DamageTaken, so its 40% floor holds. A blow that gets past the shields (Hero.TakeHit after Abilities.OnHit)
// breaks one bone, but only a blow from a foe or a projectile, and at most one every BoneBreakGap seconds; hazard ticks
// (FloorZone, PyreFire, the Regent's circle, Storm strikes, Lord lanes) pass hazard: true and never break one.
// The bones go at battle end and when the hero falls. No free Bone points. The B lane draws them (SetupFx.Bone*).
// Hidden rules (never on screen): the share per bone, the number held at most, the break gap, which blows break one.
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Setups
    {
        // Start values (P). The A9 sweep tunes these numbers only; no new rules.
        /// Bones held at most.
        public const int BoneMax = 4;
        /// Damage taken each bone held cuts (4 bones: 24% off before the 40% floor).
        public const float BoneCutEach = .06f;
        /// At most one bone breaks in this many seconds.
        public const float BoneBreakGap = .25f;

        public static bool BoneOn => Active(Domain.Bone);

        /// Bones circling the hero now (0 to BoneMax). The HUD pips read this.
        public static int Bones { get; private set; }

        /// The cut in damage taken from the bones held (0 unless this battle's setup is a Bone setup). Stats.DamageTaken.
        public static float BoneCut => BoneOn ? Bones * BoneCutEach : 0f;

        // The battle's bone ledger (the [Setups] ledger line, the sweep).
        public static int BonesGrown { get; private set; }
        public static int BonesBroken { get; private set; }
        /// Blows that hurt the hero while at least one bone was held.
        public static int BlowsThinned { get; private set; }
        /// Damage the bones took off those blows.
        public static float BonesSaved { get; private set; }
        /// Blows where the bones would have pushed damage taken under the 40% floor (the floor held them back).
        public static int FloorBlows { get; private set; }

        static float nextBreakAt, boneSince, boneClock, boneHeldSeconds;

        static void ResetBones()
        {
            Bones = BonesGrown = BonesBroken = BlowsThinned = FloorBlows = 0;
            BonesSaved = boneHeldSeconds = 0f;
            nextBreakAt = 0f;
            boneSince = boneClock = Time.time;
        }

        static void MarkBones(float now)
        {
            if (now > boneSince) boneHeldSeconds += Bones * (now - boneSince);
            boneSince = now;
        }

        /// Bones held on average since the battle began (time-weighted).
        static float BonesHeldAverage(float now)
        {
            MarkBones(now);
            float span = now - boneClock;
            return span > .01f ? boneHeldSeconds / span : Bones;
        }

        /// One bone joins the ring (Bone setup, below BoneMax). A second stroke never grows one. True when grown.
        static bool GrowBone(Hero hero)
        {
            if (!BoneOn || Skills.SecondStroke || Bones >= BoneMax || hero && hero.Dead) return false;
            MarkBones(Time.time);
            Bones++;
            BonesGrown++;
            if (hero) SetupFx.BoneGrown(hero, Bones);
            return true;
        }

        /// A blow got past the shields and hurt the hero (Hero.TakeHit, after Abilities.OnHit; dmg > 0). taken / bare: the
        /// damage-taken factor with and without the bones. foeBlow: from a foe or a projectile, never a hazard tick. The bones
        /// held thinned it (ledger); a foe's blow breaks one, at most one every BoneBreakGap seconds.
        internal static void HeroHurt(Hero hero, float dmg, float taken, float bare, bool foeBlow, Vector3 from)
        {
            if (!BoneOn || Bones <= 0 || dmg <= 0f) return;
            BlowsThinned++;
            if (taken > 0f && bare > taken) BonesSaved += dmg * (bare / taken - 1f);
            if (bare - Bones * BoneCutEach < Stats.TakenFloor - .0001f) FloorBlows++;
            if (BoneBreaks(foeBlow, Time.time)) BreakBone(hero, from, Time.time);
        }

        /// The break rule alone: a foe's blow or a projectile, and the gap since the last break has passed.
        static bool BoneBreaks(bool foeBlow, float now) => foeBlow && Bones > 0 && now >= nextBreakAt;

        static void BreakBone(Hero hero, Vector3 from, float now)
        {
            nextBreakAt = now + BoneBreakGap;
            MarkBones(now);
            Bones--;
            BonesBroken++;
            if (hero) SetupFx.BoneBroken(hero, Bones, from);
        }

        /// Battle end or the hero fell: the bones go.
        static void ClearBones(Hero hero)
        {
            MarkBones(Time.time);
            Bones = 0;
            if (hero) SetupFx.BonesCleared(hero);
        }

        /// The hero fell (Hero.Die): the bones go.
        internal static void HeroFell(Hero hero) => ClearBones(hero);

        /// STATS "Damage taken": the Bone setup named as a source, no number (the share per bone stays off screen).
        public static string BoneSource(SetupDef setup) =>
            setup != null && setup.HasDomain && setup.Domain == Domain.Bone ? $"{setup.Name}: the bones circling you" : "";

        // ---------------------------------------------------------------- A4 editor test hooks (public: the editor assembly)

        /// Editor test: the battle's heavy swing landed (Knight) or the heavy cast landed (Sorcerer), with no hero.
        public static void HeavyHitForTest(bool sorcererCast)
        {
            if (sorcererCast) HeavyCastHit(null, null);
            else HeavySwingHit(null, 1);
        }

        /// Editor test: a blow at time `now` that got through the shields. foeBlow false = a hazard tick or a debug cut.
        /// Returns true when it broke a bone.
        public static bool BlowForTest(float now, bool foeBlow)
        {
            if (!BoneOn || Bones <= 0) return false;
            BlowsThinned++;
            if (!BoneBreaks(foeBlow, now)) return false;
            BreakBone(null, Vector3.zero, now);
            return true;
        }
    }
}
