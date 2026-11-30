using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gravemarch.Core
{
    public static partial class RuneBook
    {
        // Reward tiers are one-based, as in the conquest difficulty settings.
        static readonly RuneGrade[] LordGrades = { RuneGrade.Lesser, RuneGrade.Greater, RuneGrade.Greater, RuneGrade.Grand };
        // Lesser / Greater / Grand weights by tier.
        static readonly (int lesser, int greater, int grand)[] ChestWeights =
        {
            (90, 10, 0), (60, 35, 5), (30, 55, 15), (10, 55, 35),
        };

        static partial void GrantFromLordImpl(string lordId, int tier)
        {
            var campaign = Current;
            if (campaign == null || string.IsNullOrWhiteSpace(lordId)) return;
            lordId = lordId.Trim();
            var province = campaign.provinces.Find(p => string.Equals(p.id, lordId, StringComparison.OrdinalIgnoreCase)) ??
                campaign.provinces.Find(p => string.Equals(p.lordName, lordId, StringComparison.OrdinalIgnoreCase));
            int rewardTier = Mathf.Clamp(tier, 1, LordGrades.Length);
            if (!campaign.Runes.ClaimLord(province?.id ?? lordId, rewardTier)) return;
            var domain = province?.domain;
            int index = domain.HasValue ? Array.IndexOf(RuneDomains, domain.Value) : -1;
            Award(campaign, index >= 0 ? index : Random.Range(0, RuneDomains.Length), LordGrades[rewardTier - 1], true);
        }

        static partial void GrantFromChestImpl(int tier, Vector3 at)
        {
            var campaign = Current;
            if (campaign == null) return;
            var (lesser, greater, grand) = ChestWeights[Mathf.Clamp(tier, 1, ChestWeights.Length) - 1];
            int roll = Random.Range(0, lesser + greater + grand);
            var grade = roll < lesser ? RuneGrade.Lesser : roll < lesser + greater ? RuneGrade.Greater : RuneGrade.Grand;
            Award(campaign, Random.Range(0, RuneDomains.Length), grade, false, at);
        }

        static DomainRune Award(Campaign campaign, int domainIndex, RuneGrade grade, bool? lord = null, Vector3 at = default)
        {
            var rune = Stones[domainIndex * PointsByGrade.Length + (int)grade];
            campaign.Runes.Grant(rune);
            Changed?.Invoke();
            if (lord.HasValue)
            {
#if !GM_SANDBOX
                if (GM.I.CanSaveRuneAwards) campaign.SaveRuneSockets();
#endif
                Found?.Invoke(rune, lord.Value, at);
            }
            return rune;
        }

#if GM_SANDBOX
        internal static DomainRune GrantSandboxRune() =>
            Award(Current, Random.Range(0, RuneDomains.Length), (RuneGrade)Random.Range(0, PointsByGrade.Length));

        internal static DomainRune GrantSandboxRune(Domain domain, RuneGrade grade) =>
            Award(Current, Array.IndexOf(RuneDomains, domain), grade);
#endif
    }
}
