using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        public int entryLevel = 1, entryXp, skulls;
        bool extraCaptain;
        int extraElites, forcedLossAt = -1;

        void SkullReinforcements()
        {
            if (skulls == 0 || arena || regentWon || duelPhase != 0 || !Hero.I) return;
            if (!extraCaptain && (time >= Progression.SkullCaptainAt))
                extraCaptain = SkullSpawn(kCaptain);
            if (skulls < 2 || time < Progression.SkullElitesAt) return;
            while (extraElites < Progression.SkullEliteCount && SkullSpawn(kElite)) extraElites++;
        }

        bool SkullSpawn(EnemyKind kind)
        {
            var origin = Hero.I.transform.position;
            Vector3 p = RingPoint(origin, out var spawn) ? spawn : captainSpot;
            float hp = HpMulR(time);
            float damage = DmgMulR(time);
            var e = horde.Spawn(kind, p, Look(p), true, hp, damage);
            if (!e) return false;
            e.xpWorth = 0;
            Debug.Log($"[Rules] {provinceName} skulls {skulls}: extra {kind.name} spawned at {time:F1}s, rank {e.Rank}");
            return true;
        }
    }
}
