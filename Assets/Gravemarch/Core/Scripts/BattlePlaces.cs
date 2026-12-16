using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        long entryTotalXp, fixedXpBudget;
        XpShards marchXp;

        void SetEntryXpBudget()
        {
            int level = Build?.level ?? 1;
            // XP from kills (2026-12-09)
            if (MarchRun.Active)
            {
                var node = MarchRun.Current;
                var (factor, namedWorth) = MarchWaves.Experience(node.Line, node.Elite, lordDuel);
                var field = new GameObject("XP Shards");
                field.transform.SetParent(transform, false);
                marchXp = field.AddComponent<XpShards>();
                marchXp.Begin(this, node.Line, level, factor, namedWorth);
                return;
            }

            entryTotalXp = BuildData.CumXp(level) + (Build?.xp ?? 0);
            int target = (int)System.Math.Min(int.MaxValue, (long)level + BuildData.BattlePicks(taken));
            fixedXpBudget = BuildData.CumXp(target) - BuildData.CumXp(level);
            if (target == int.MaxValue) fixedXpBudget = System.Math.Max(0L, fixedXpBudget - (Build?.xp ?? 0));
        }

        double RemainingBudget(double progress)
        {
            long earned = BuildData.CumXp(Build.level) + Build.xp - entryTotalXp;
            return System.Math.Max(0d, fixedXpBudget * progress - earned);
        }

        /// Return the XP credited after applying level picks.
        public int GiveXp(int xp) => over ? 0 : ApplyXp(xp);

        int ApplyXp(int xp)
        {
            var build = Build; if (build == null || xp <= 0 || build.level == int.MaxValue) return 0;
            long remaining = (long)build.xp + xp;
            while (build.level < int.MaxValue && remaining >= BuildData.XpToNext(build.level))
            {
                remaining -= BuildData.XpToNext(build.level);
                build.level++; pendingLevels++; ArmLevelUp();
            }
            build.xp = build.level == int.MaxValue ? 0 : (int)remaining;
            return build.level == int.MaxValue ? xp - (int)remaining : xp;
        }

        internal void TickMarchXp(Hero hero)
        {
            if (!marchXp || hero.Dead) return;
            bool victory = over && !resultSent;
            if (!marchXp.KeepVictory && (resultSent || !victory && GameState.Flow != FlowState.Battle)) return;
            float dt = marchXp.KeepVictory ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f) return;
            int pickedUp = marchXp.Tick(hero, dt, victory, out bool arrived);
            if (arrived) GMAudio.Play("pickup");
            CollectMarchXp(pickedUp, victory);
        }

        void CollectMarchXp(int amount, bool victory)
        {
            if (amount <= 0) return;
            marchXp.Credit(victory ? ApplyXp(amount) : GiveXp(amount));
        }

        bool SettleMarchVictoryXp(Hero hero)
        {
            if (!marchXp || marchXp.KeepVictory) return false;
            // Credit the whole field on launch, as at the Keep. The shards still fly in.
            int amount = marchXp.SettleKeepVictory(hero);
            CollectMarchXp(amount, victory: true);
            return amount > 0;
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
