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

        internal int championIron;
        bool riskIronSettled;

        internal void PayRiskIron(RunResult result)
        {
            if (riskIronSettled) return;
            riskIronSettled = true;
            int earned = result.reapIron + championIron;
            int extra = BattlePlan.Current.BonusIron(earned);
            int before = Gear.GraveIron;
            if (extra > 0)
            {
                Gear.AddGraveIron(extra);
                result.fieldLines.Add($"Risks: +{extra} Grave-iron");
            }
            AutoPilot.I?.PlanIron(earned, before, Gear.GraveIron);
        }

        int guardedGiftsPending;

        internal void ClaimGuardedShrine(Vector3 pos)
        {
            FxPool.Play("lord_sigil_take", pos + Vector3.up * .6f, Quaternion.identity, 1f, 2f);
            if (gifts.Held.Count + guardedGiftsPending < 2)
            {
                guardedGiftsPending++;
                GameEvents.Banner?.Invoke("THE SHRINE IS YOURS", "Choose a gift");
            }
            else
            {
                if (Hero.I) Hero.I.RefillFlask(Hero.I.FlasksMax);
                GameEvents.Banner?.Invoke("THE SHRINE IS YOURS", "Your flasks are full");
            }
        }

        bool OpenPendingGift()
        {
            if ((!giftPending && guardedGiftsPending == 0) || !Hero.I || Hero.I.Dead || over || GameState.SigilChoiceOpen) return false;
            if (guardedGiftsPending > 0) guardedGiftsPending--;
            else giftPending = false;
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
