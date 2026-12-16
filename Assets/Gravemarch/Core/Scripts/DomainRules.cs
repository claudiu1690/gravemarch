using UnityEngine;

namespace Gravemarch.Core
{
    public static class DomainRules
    {
        public const int DeepChill = 3, FreezeStacks = 4, ShatterChill = 2, NovaChill = 4;
        public const float ShatterRadius = 3, NovaSeconds = 8, NovaRadius = 5, NovaDamage = .6f;
        public const int ContagionExtra = 1;
        public const float MarkedDamage = .25f, ContagionRadius = 6, ContagionSeconds = 8, RiteRadius = 3;
        public const float BleedHeal = .04f, CooldownCut = .4f, BurstRadius = 3;
        public const int BurstBleed = 3, BrittleDuration = 2, SpikeKills = 15;
        public const float BrittleBase = 1.2f, BrittleExtra = .1f, ShardRange = 10, SpikeRadius = 5, SpikeDamage = 1.5f;

        static string Percent(float value) => Mathf.RoundToInt(100f * value) + "%";
        static string Word(int n) => n switch { 1 => "one", 2 => "two", 3 => "three", 4 => "four", _ => n.ToString() };
        public static void WeaponHit(Enemy foe, float hitDamage)
        {
            var build = Battle.Build;
            if (!foe || !foe.Alive || build == null) return;
            if (build.Dominion(Domain.Frost, 3))
            {
                foe.ApplyChill(1);
                build.LogBonus(Domain.Frost, 3, "weapon hit");
            }
            if (build.Dominion(Domain.Hex, 3))
            {
                foe.ApplyCurse(2f);
                build.LogBonus(Domain.Hex, 3, "weapon hit");
            }
            if (build.Dominion(Domain.Blood, 3))
            {
                foe.ApplyBleed(hitDamage * .2f, 2f);
                build.LogBonus(Domain.Blood, 3, "weapon hit");
            }
            if (build.Dominion(Domain.Bone, 3))
            {
                foe.ApplyBrittle(2f);
                build.LogBonus(Domain.Bone, 3, "weapon hit");
            }
        }

        public static float DamageMultiplier(bool brittle, bool cursed, bool boneBonus, bool hexBonus,
            float brittleStat, float curseStat)
        {
            float mult = 1f;
            if (brittle) mult += BrittleBase - 1f + (boneBonus ? BrittleExtra : 0f) + brittleStat;
            if (cursed) mult += .2f + (hexBonus ? MarkedDamage : 0f) + curseStat;
            return mult;
        }

        static string WeaponSentence(string heroId, string status, bool makes)
        {
            if (heroId == "sorcerer")
                return makes ? $"Your Staff Bolts make the foes they hit {status}." : $"Your Staff Bolts {status} the foes they hit.";
            string hits = heroId == "knight" ? "Your sword hits" : "Your weapon hits";
            return makes ? $"{hits} make foes {status}." : $"{hits} {status} foes.";
        }

        public static string Effect(Domain d, int rank, string heroId = null) => (d, rank) switch
        {
            (Domain.Frost, 3) => $"{WeaponSentence(heroId, "Chill", false)} Foes freeze at {Word(DeepChill)} Chill stacks instead of {Word(FreezeStacks)}.",
            (Domain.Frost, 6) => $"Frozen foes shatter when they die. Foes within {ShatterRadius} m take {ShatterChill} Chill stacks.",
            (Domain.Frost, 9) => $"Every {NovaSeconds} s a freezing nova breaks out around you: {NovaRadius} m wide, {Percent(NovaDamage)} of your damage, {NovaChill} Chill stacks.",
            (Domain.Hex, 3) => $"{WeaponSentence(heroId, "Curse", false)} Cursed foes take {Percent(MarkedDamage)} more damage, on top of the Curse.",
            (Domain.Hex, 6) => $"When a Cursed foe dies its Curse passes to {Word(ContagionExtra)} more foe within {ContagionRadius} m, for {ContagionSeconds} s.",
            (Domain.Hex, 9) => $"A Cursed foe that dies bursts, {RiteRadius} m wide, dealing your last skill's damage.",
            (Domain.Blood, 3) => $"{WeaponSentence(heroId, "Bleed", true)} Bleeding heals you for {Percent(BleedHeal)} of the damage it deals.",
            (Domain.Blood, 6) => $"Killing a Bleeding foe takes {CooldownCut:0.0} s off every cooldown.",
            (Domain.Blood, 9) => $"Bleeding foes burst when they die. Foes within {BurstRadius} m start to Bleed, {Word(BurstBleed)} times as hard.",
            (Domain.Bone, 3) => $"{WeaponSentence(heroId, "Brittle", true)} Brittle lasts {(BrittleDuration == 2 ? "twice" : BrittleDuration + " times")} as long and foes take {Percent(BrittleBase - 1 + BrittleExtra)} more damage instead of {Percent(BrittleBase - 1)}.",
            (Domain.Bone, 6) => $"A Brittle foe that dies fires a bone shard at the nearest foe within {ShardRange} m.",
            (Domain.Bone, 9) => $"Every {SpikeKills}th kill, grave spikes burst around you: {SpikeRadius} m wide, {Percent(SpikeDamage)} of your damage. Foes are staggered and thrown back.",
            _ => ""
        };
    }
}
