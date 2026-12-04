using System.Collections.Generic;

namespace Gravemarch.Core
{
    public sealed class BattlePlan
    {
        public const string RunnerPacks = "Runner Packs", CaptainsGuard = "Captain's Guard";
        public const float Act2 = 180f, Act3 = 315f, LordEntrance = 2.2f;

        public sealed class Beat
        {
            public float at;
            public int count;
            public bool complete;
        }

        public string Event { get; private set; }
        public readonly List<Beat> beats = new();
        public static BattlePlan Current { get; internal set; } = For(1, null);

        internal static bool IsArenaEvent(string name) => name is RunnerPacks or CaptainsGuard;

        internal static string Description(string name, bool host) => name switch
        {
            RunnerPacks => host ? "Packs of Ember Runners." : "Packs of Grave Runners.",
            CaptainsGuard => "The captain brings his guard.",
            _ => ""
        };

        public static BattlePlan For(int n, Campaign.Province province)
        {
            var plan = new BattlePlan
            {
                Event = n >= 3 && province != null && !province.start && !province.stronghold && IsArenaEvent(province.eventName)
                    ? province.eventName : ""
            };
            if (plan.Event == RunnerPacks)
                foreach (float time in new[] { 90f, 180f, 270f }) plan.beats.Add(new Beat { at = time, count = 10 });
            return plan;
        }
    }
}
