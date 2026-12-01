using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 21 (Core C): Battle's side of the places on the field (FieldPlaces) and the last minute (Reaping). The hooks in
    /// Battle.cs are one line each and marked "round 21 (Core C)"; docs/core_c_state_r21.md lists them.
    public partial class Battle
    {
        public FieldPlaces places;
        public Reaping reaping;
        int shrinesOpened;
        (float hp, float damage) openingCamp, lateCamp;
        internal bool PurgeField => !march && !arena && !regent && !stronghold && BattlePlan.Current.IsPurge;
        internal float CampGrowth => PurgeField ? Mathf.Clamp01(kills / (BattlePlan.Current.Roll * BattlePlan.SecondActShare))
            : rounds ? 1f : Mathf.InverseLerp(120f, 180f, time);
        /// The altar's "Pact of the Due": enemies hit 15% harder for the rest of the battle (new spawns and the lord too).
        public float PactDmg = 1f;
        public bool WardenFallen => wardenDone && (warden == null || !warden.Alive);

        /// Battle.Begin hook (holds only; marches get their places in round 22, option C).
        void BeginPlaces()
        {
            PactDmg = 1f; shrinesOpened = 0; GameState.EndRarityStep = 0; GameState.ChoiceKind = "";
            if (PurgeField)
            {
                openingCamp = PurgePlaceMultipliers(0f);
                lateCamp = PurgePlaceMultipliers(.7f);
            }
            else
            {
                openingCamp = (HpMul(), DmgMul());
                float startTime = time;
                try
                {
                    time = duration * 0.7f;
                    lateCamp = (HpMul(), DmgMul());
                }
                finally { time = startTime; }
            }
            places = FieldPlaces.Create(this);
            reaping = Gear.ItemsEnabled && ActsOn ? new Reaping(this) : null;
        }

        (float hp, float damage) PurgePlaceMultipliers(float progress) =>
            (ThreatHealth(DK, progress) * TierHp, ThreatDamage(DK, progress) * TierDmg * PactDmg * (openField ? OpenFieldDamage : 1f));

        /// Battle.Update hook (every frame while the battle runs).
        void PlacesTick(float dt)
        {
            if (places) places.Tick(dt);
            reaping?.Tick();
        }

        /// Battle.End hook: the places' lines and pieces go on the result.
        void PlacesResult(RunResult r)
        {
            if (places) places.Results(r);
            reaping?.Results(r);
        }

        /// XP for a counted kill, including the field's Act III multiplier, and the Reaping's tally.
        int KillXp(Enemy e)
        {
            reaping?.OnKill();
            if (arena || regent) return e.noXp ? 0 : Mathf.Max(0, e.xpWorth);   // round 27: the Regent's court on its budget   // round 26: the Arena's fixed budget; the raised give none
            int baseXp = e.noXp ? 0 : e.xpWorth >= 0 ? e.xpWorth : e.kind.xp;
            if (march) return MarchAward(baseXp);
            return places ? places.KillXp(e, baseXp) : baseXp;
        }

        /// OpenShrine hook: the n-th shrine of the battle wakes at its fixed spot.
        bool FixedShrine(out Vector3 p)
        {
            p = centre;
            if (!places || places.shrines.Count == 0) return false;
            p = places.shrines[Mathf.Min(shrinesOpened++, places.shrines.Count - 1)].pos;
            return true;
        }

        /// Horde.Think hook: the Reliquary's camp stands still until woken.
        public bool PlaceDormant(Enemy e, float distToHero) => places && places.Dormant(e, distToHero);

        /// ActsDirectorFrame hook: camp bodies are reserved out of the crowd cap while the camp stands (brief: "the 9 camp
        /// bodies are reserved out of the 110 cap"), so they neither fill the horde's target nor push it over the cap.
        int CampReserved => places ? places.CampAlive : 0;

        long entryTotalXp, fixedXpBudget;
        int depthRemainder;
        long purgeXpRemainder;
        int holdTargetLevel, surplusRemainder;
        long holdTargetXp;
        internal long HoldXpWithheld { get; private set; }
        internal int HoldKillXp { get; private set; }
        internal int DepthBonusXp { get; private set; }
        void SetEntryXpBudget()
        {
            int level = Build?.level ?? 1;
            entryTotalXp = BuildData.CumXp(level) + (Build?.xp ?? 0);
            int target = (int)System.Math.Min(int.MaxValue, (long)level + (MarchRun.Active && arena ? WaveCount : BuildData.BattlePicks(taken)));
            holdTargetLevel = !OldThreat && !march && !arena && !regent ? target : 0;
            holdTargetXp = BuildData.CumXp(target);
            fixedXpBudget = holdTargetXp - BuildData.CumXp(level);
            if (target == int.MaxValue) fixedXpBudget = System.Math.Max(0L, fixedXpBudget - (Build?.xp ?? 0));
            surplusRemainder = depthRemainder = HoldKillXp = DepthBonusXp = 0;
            HoldXpWithheld = purgeXpRemainder = 0;
        }

        // Accumulate fifths. Even a 1-XP soldier earns the full depth premium over five kills.
        int HoldDepthXp(int gain)
        {
            if (OldThreat) { HoldKillXp += gain; return gain; }
            if (PurgeField && gain > 0)
            {
                // Scale the value of a kill to the entry budget and today's full ledger.
                // Carry fractional XP between kills. Places, rank and Act bonuses retain
                // their relative value, and zero-XP bodies still pay nothing.
                long unit = (long)BattlePlan.Current.KillsToWin * PackRules.soldierXp;
                long scaled = purgeXpRemainder + (long)gain * fixedXpBudget;
                gain = (int)System.Math.Min(int.MaxValue, scaled / unit);
                purgeXpRemainder = scaled % unit;
            }
            depthRemainder += gain * Mathf.Max(0, depth - 1);
            int bonus = depthRemainder / 5;
            depthRemainder %= 5;
            if (PurgeField)
            {
                // Count place rewards against the same earned share of the budget.
                double progress = System.Math.Min(1d, (double)kills / BattlePlan.Current.KillsToWin);
                int room = (int)System.Math.Min(int.MaxValue, RemainingBudget(progress));
                gain = Mathf.Min(gain, room);
                bonus = Mathf.Min(bonus, room - gain);
            }
            HoldKillXp += gain;
            DepthBonusXp += bonus;
            return gain + bonus;
        }

        double RemainingBudget(double progress)
        {
            long earned = BuildData.CumXp(Build.level) + Build.xp - entryTotalXp;
            return System.Math.Max(0d, fixedXpBudget * progress - earned);
        }

        // Pay a Hold's target picks at full rate, then bank seven twentieths of every excess XP.
        // Reading the live level here also counts whole levels granted by a pact toward the target.
        int PaceHoldXp(Build build, int xp)
        {
            long room = build.level >= holdTargetLevel ? 0 : holdTargetXp - BuildData.CumXp(build.level) - build.xp;
            if (xp <= room) return xp;
            int full = (int)System.Math.Max(0L, room);
            long surplus = 7L * (xp - full) + surplusRemainder;
            surplusRemainder = (int)(surplus % 20);
            int paid = full + (int)(surplus / 20);
            HoldXpWithheld += xp - paid;
            return paid;
        }

        /// Kill and place awards share the level loop. Return the amount credited for pickup text.
        public int GiveXp(int xp)
        {
            var build = Build; if (build == null || over || xp <= 0 || build.level == int.MaxValue) return 0;
            if (holdTargetLevel > 0) xp = PaceHoldXp(build, xp);
            long remaining = (long)build.xp + xp;
            while (build.level < int.MaxValue && remaining >= BuildData.XpToNext(build.level))
            {
                remaining -= BuildData.XpToNext(build.level);
                build.level++; pendingLevels++; ArmLevelUp();
            }
            build.xp = build.level == int.MaxValue ? 0 : (int)remaining;
            return build.level == int.MaxValue ? xp - (int)remaining : xp;
        }

        /// The blood pact's "Gain 2 levels": whole levels (the XP toward the next is kept). Returns the XP they were worth.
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

        // At the start the elite has the Act I captain's health budget and the guards have ordinary health.
        // At 3:00 the old per-kind health bonuses and the late Act II damage multiplier apply in full.
        internal void CampStats(EnemyKind kind, float lateHpBonus, float growth, out float maxHp, out float damage)
        {
            float openingHp = kind == kElite ? kCaptain.hp : kind.hp;
            maxHp = Mathf.Lerp(openingHp * openingCamp.hp, kind.hp * (lateCamp.hp * lateHpBonus), growth);
            damage = Mathf.Lerp(openingCamp.damage, lateCamp.damage, growth) * PactDmg;
        }

        /// A camp body stands at its post without a rise animation.
        public Enemy SpawnPlaceFoe(EnemyKind k, Vector3 p, Quaternion rot, float hpX)
        {
            if (k == null || !horde) return null;
            CampStats(k, hpX, CampGrowth, out float maxHp, out float damage);
            return horde.Spawn(k, p, rot, false, maxHp / k.hp, damage);
        }

        /// The lord's guard (Reaping): n elites rise near the hero, as Act III's do.
        public void CallGuard(int n)
        {
            Vector3 hp0 = Hero.I ? Hero.I.transform.position : centre;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = RingPoint(hp0, out var rp) ? rp : captainSpot;
                Horde.NextTell = 0.8f;
                var stats = PurgeField ? PurgePlaceMultipliers(1f) : (HpMul(), DmgMul());
                var e = horde.Spawn(kElite, p, Look(p), true, stats.Item1, stats.Item2);
                if (e && places) places.guardSerials.Add(e.serial);
                if (e && PurgeField) BattlePlan.Current.KillsToWin++;
            }
        }
    }
}
