namespace Gravemarch.Core
{
    public partial class Battle
    {
        long entryTotalXp, fixedXpBudget;
        void SetEntryXpBudget()
        {
            int level = Build?.level ?? 1;
            entryTotalXp = BuildData.CumXp(level) + (Build?.xp ?? 0);
            int target = (int)System.Math.Min(int.MaxValue, (long)level + (MarchRun.Active && arena ? WaveCount : BuildData.BattlePicks(taken)));
            fixedXpBudget = BuildData.CumXp(target) - BuildData.CumXp(level);
            if (target == int.MaxValue) fixedXpBudget = System.Math.Max(0L, fixedXpBudget - (Build?.xp ?? 0));
        }

        double RemainingBudget(double progress)
        {
            long earned = BuildData.CumXp(Build.level) + Build.xp - entryTotalXp;
            return System.Math.Max(0d, fixedXpBudget * progress - earned);
        }

        /// Return the XP credited after applying level picks.
        public int GiveXp(int xp)
        {
            var build = Build; if (build == null || over || xp <= 0 || build.level == int.MaxValue) return 0;
            long remaining = (long)build.xp + xp;
            while (build.level < int.MaxValue && remaining >= BuildData.XpToNext(build.level))
            {
                remaining -= BuildData.XpToNext(build.level);
                build.level++; pendingLevels++; ArmLevelUp();
            }
            build.xp = build.level == int.MaxValue ? 0 : (int)remaining;
            return build.level == int.MaxValue ? xp - (int)remaining : xp;
        }

        /// Grant whole levels while preserving the XP already earned toward the next pick.
        public int GiveLevels(int n)
        {
            var build = Build; if (build == null || over) return 0;
            long worth = 0;
            for (int i = 0; i < n && build.level < int.MaxValue; i++)
            {
                worth += BuildData.XpToNext(build.level);
                build.level++; pendingLevels++; ArmLevelUp();
            }
            if (build.level == int.MaxValue) build.xp = 0;
            return (int)System.Math.Min(int.MaxValue, worth);
        }

    }
}
