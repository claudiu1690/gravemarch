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
        internal float CampGrowth => rounds ? 1f : Mathf.InverseLerp(120f, 180f, time);
        /// The altar's "Pact of the Due": enemies hit 15% harder for the rest of the battle (new spawns and the lord too).
        public float PactDmg = 1f;
        public bool WardenFallen => wardenDone && (warden == null || !warden.Alive);

        /// Battle.Begin hook (holds only; marches get their places in round 22, option C).
        void BeginPlaces()
        {
            PactDmg = 1f; shrinesOpened = 0; GameState.EndRarityStep = 0; GameState.ChoiceKind = "";
            // Begin starts at 0:00. Sample the same province/tier curves the director uses, once per Hold.
            openingCamp = (HpMul(), DmgMul());
            float startTime = time;
            try
            {
                time = duration * 0.7f;
                lateCamp = (HpMul(), DmgMul());
            }
            finally { time = startTime; }
            places = FieldPlaces.Create(this);
            reaping = ActsOn ? new Reaping(this) : null;
        }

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

        /// Battle.OnEnemyKilled hook: XP for a counted kill (Act III x2) and the Reaping's tally.
        int KillXp(Enemy e)
        {
            reaping?.OnKill();
            if (arena || regent) return e.noXp ? 0 : Mathf.Max(0, e.xpWorth);   // round 27: the Regent's court on its budget   // round 26: the Arena's fixed budget; the raised give none
            if (march) return e.noXp ? 0 : MarchAward(e.xpWorth >= 0 ? e.xpWorth : e.kind.xp);   // round 23: the road's fixed budget; pursuers and the raised give none
            return places ? places.KillXp(e) : e.kind.xp;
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

        long entryXp, fixedXpBudget;
        int depthRemainder;
        internal int HoldKillXp { get; private set; }
        internal int DepthBonusXp { get; private set; }
        void SetEntryXpBudget()
        {
            int level = Build?.level ?? 1;
            entryXp = BuildData.CumXp(level) + (Build?.xp ?? 0);
            int target = (int)System.Math.Min(int.MaxValue, (long)level + BuildData.BattlePicks(taken));
            fixedXpBudget = BuildData.CumXp(target) - BuildData.CumXp(level);
            if (target == int.MaxValue) fixedXpBudget = System.Math.Max(0L, fixedXpBudget - (Build?.xp ?? 0));
        }

        // Accumulate fifths. Even a 1-XP soldier earns the full depth premium over five kills.
        int HoldDepthXp(int gain)
        {
            HoldKillXp += gain;
            if (OldThreat) return gain;
            depthRemainder += gain * Mathf.Max(0, depth - 1);
            int bonus = depthRemainder / 5;
            depthRemainder %= 5;
            DepthBonusXp += bonus;
            return gain + bonus;
        }

        double RemainingBudget(double progress)
        {
            long earned = BuildData.CumXp(Build.level) + Build.xp - entryXp;
            return System.Math.Max(0d, fixedXpBudget * progress - earned);
        }

        /// XP from a place (urns, the Reliquary): through the same level loop as kills.
        public void GiveXp(int xp)
        {
            var build = Build; if (build == null || over || xp <= 0) return;
            long remaining = (long)build.xp + xp;
            while (build.level < int.MaxValue && remaining >= BuildData.XpToNext(build.level))
            {
                remaining -= BuildData.XpToNext(build.level);
                build.level++; pendingLevels++; ArmLevelUp();
            }
            build.xp = build.level == int.MaxValue ? 0 : (int)remaining;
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
                var e = horde.Spawn(kElite, p, Look(p), true, HpMul(), DmgMul());
                if (e && places) places.guardSerials.Add(e.serial);
            }
        }
    }
}
