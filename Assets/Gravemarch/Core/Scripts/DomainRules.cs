using UnityEngine;

namespace Gravemarch.Core
{
    public static class DomainRules
    {
        public const int DeepChill = 3, FreezeStacks = 4, ShatterChill = 2, NovaChill = 4;
        public const float ShatterRadius = 3, NovaSeconds = 8, NovaRadius = 5, NovaDamage = .6f;
        public const int ContagionExtra = 1;
        public const float MarkedDamage = .15f, ContagionRadius = 6, ContagionSeconds = 8, RiteRadius = 3;
        public const float BleedHeal = .02f, CooldownCut = .4f, BurstRadius = 3;
        public const int BurstBleed = 3, BrittleDuration = 2, SpikeKills = 15;
        public const float BrittleBase = 1.2f, BrittleExtra = .1f, ShardRange = 10, SpikeRadius = 5, SpikeDamage = 1.5f;

        static string Percent(float value) => Mathf.RoundToInt(100f * value) + "%";
        static string Word(int n) => n switch { 1 => "one", 2 => "two", 3 => "three", 4 => "four", _ => n.ToString() };
        public static string Effect(Domain d, int rank) => (d, rank) switch
        {
            (Domain.Frost, 3) => $"Foes freeze at {Word(DeepChill)} Chill stacks instead of {Word(FreezeStacks)}.",
            (Domain.Frost, 6) => $"Frozen foes shatter when they die. Foes within {ShatterRadius} m take {ShatterChill} Chill stacks.",
            (Domain.Frost, 9) => $"Every {NovaSeconds} s a freezing nova breaks out around you: {NovaRadius} m wide, {Percent(NovaDamage)} of your damage, {NovaChill} Chill stacks.",
            (Domain.Hex, 3) => $"Cursed foes take {Percent(MarkedDamage)} more damage, on top of the Curse.",
            (Domain.Hex, 6) => $"When a Cursed foe dies its Curse passes to {Word(ContagionExtra)} more foe within {ContagionRadius} m, for {ContagionSeconds} s.",
            (Domain.Hex, 9) => $"A Cursed foe that dies bursts, {RiteRadius} m wide, dealing your last skill's damage.",
            (Domain.Blood, 3) => $"Bleeding heals you for {Percent(BleedHeal)} of the damage it deals.",
            (Domain.Blood, 6) => $"Killing a Bleeding foe takes {CooldownCut:0.0} s off every cooldown.",
            (Domain.Blood, 9) => $"Bleeding foes burst when they die. Foes within {BurstRadius} m start to Bleed, {Word(BurstBleed)} times as hard.",
            (Domain.Bone, 3) => $"Brittle lasts {(BrittleDuration == 2 ? "twice" : BrittleDuration + " times")} as long. Brittle foes take {Percent(BrittleBase - 1 + BrittleExtra)} more damage instead of {Percent(BrittleBase - 1)}.",
            (Domain.Bone, 6) => $"A Brittle foe that dies fires a bone shard at the nearest foe within {ShardRange} m.",
            (Domain.Bone, 9) => $"Every {SpikeKills}th kill, grave spikes burst around you: {SpikeRadius} m wide, {Percent(SpikeDamage)} of your damage. Foes are staggered and thrown back.",
            _ => ""
        };
    }
}
