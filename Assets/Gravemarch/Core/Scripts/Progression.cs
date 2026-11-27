using UnityEngine;

namespace Gravemarch.Core
{
    public static class Progression
    {
        public const bool CarriedLevels = true;   // r37 Core A (lead): on now that carry is merged; the Regent uses RegentNightHpCarried
        static readonly int[] picks = { 12, 8, 7, 6, 6, 5, 5, 5, 4, 4, 4, 4, 4, 4, 3, 3, 3, 3, 3, 3 };
        static readonly int[] levels = { 1, 13, 21, 28, 34, 40, 45, 50, 55, 59, 63, 67, 71, 75, 79, 82, 85, 88, 91, 94 };
        public static int Picks(int held) => picks[Mathf.Clamp(held, 0, picks.Length - 1)];
        public static int ExpectedLevel(int held) => levels[Mathf.Clamp(held, 0, levels.Length - 1)];
        public static int XpFor(int start, int count)
        {
            int total = 0;
            for (int i = 0; i < count; i++) total += BuildData.XpToNext(start + i);
            return total;
        }

        public const int SkullCap = 2, SkullEliteCount = 2, CaptainWave = 9, EliteWave = 18;
        public const float SkullCaptainAt = 120f, SkullElitesAt = 315f;
        public static float LordHealth(int held) => 14850f * (1f + .085f * (ExpectedLevel(held) - 1));
        public static float LordBlows(int held) => 1f + .034f * (ExpectedLevel(held) - 1);
        public static float MarchHealth(int held) => 1f + .10f * (ExpectedLevel(held) - 1);
        public static float MarchBlows(int held) => 1f + .025f * (ExpectedLevel(held) - 1);
        public static float ArenaHealth(int held, float waveProgress) => (1f + .065f * (ExpectedLevel(held) - 1)) * (1f + waveProgress);
        public static float ArenaBlows(int held, float waveProgress) => (1.4f + .045f * (ExpectedLevel(held) - 1)) * (1f + .5f * waveProgress);
        public static float ArenaBodies(int held) => 1f + .0025f * (ExpectedLevel(held) - 1);
        public static float TierHp(int tier) => tier switch { 2 => 1.6f, 3 => 2.4f, 4 => 3.4f, _ => 1f };
        public static float TierDamage(int tier) => tier switch { 2 => 1.3f, 3 => 1.7f, 4 => 2.2f, _ => 1f };
        public static int ArenaPicksDue(int held, int wave, int waves) => Picks(held) * wave / waves;
    }
}
