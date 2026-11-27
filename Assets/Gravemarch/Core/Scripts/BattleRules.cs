using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        public readonly ShrineGifts gifts = new();
        public int entryLevel = 1, entryXp, skulls;
        public bool firstVault;
        bool giftPending, extraCaptain;
        int extraElites, forcedLossAt = -1;

        bool OpenPendingGift()
        {
            if (!giftPending || !Hero.I || Hero.I.Dead || over || GameState.SigilChoiceOpen) return false;
            giftPending = false;
            gifts.Offer();
            return true;
        }

        void SkullReinforcements()
        {
            if (skulls == 0 || arena || regentWon || duelPhase != 0 || !Hero.I) return;
            if (!extraCaptain && (time >= Progression.SkullCaptainAt || march && WallsOpen >= 1))
                extraCaptain = SkullSpawn(kCaptain);
            if (skulls < 2 || time < Progression.SkullElitesAt) return;
            while (extraElites < Progression.SkullEliteCount && SkullSpawn(kElite)) extraElites++;
        }

        bool SkullSpawn(EnemyKind kind)
        {
            var origin = Hero.I.transform.position;
            Vector3 p;
            if (march)
            {
                p = PointAt(Mathf.Min(routeLen, heroS + 9f), out _);
                if (nav != null && nav.Snap(p, 4f, out var walk)) p = walk;
            }
            else if (!RingPoint(origin, out p)) p = captainSpot;
            float hp = regent ? HpMulR(time) : march ? RoadHp(heroS) : HpMul();
            float damage = regent ? DmgMulR(time) : march ? RoadDmg(heroS) : DmgMul();
            var e = horde.Spawn(kind, p, Look(p), true, hp, damage);
            if (!e) return false;
            e.xpWorth = 0;
            Debug.Log($"[Rules] {provinceName} skulls {skulls}: extra {kind.name} spawned at {time:F1}s, rank {e.Rank}");
            return true;
        }
    }
}
