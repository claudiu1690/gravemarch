using System;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class GM
    {
        internal HeroBody RuneMapBody => preview ? preview.body : null;
        internal Camera RuneMapCamera => preview ? preview.cam : null;
        internal bool CanSaveRuneAwards => CanSaveCampaign;
        internal int RuneRewardTier => battle ? battle.tier + 1 : attacking != null ? campaign.Depth(attacking) : 1;

#if !GM_SANDBOX
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void HookRuneRewards()
        {
            GameEvents.RunEnded += RewardLordRune;
            GameEvents.GearFound += RewardWardenChestRune;
            GameEvents.PlaceEvent += RewardReliquaryRune;
        }

        static bool RuneCampaignActive => I && I.campaign != null && I.attacking != null &&
            !QuickPlayActive && !ClipCapture.Active;

        static void RewardLordRune(RunResult result)
        {
            if (!RuneCampaignActive || result == null || !result.won ||
                result.provinceName != I.attacking.name || I.attacking.endKind != "lord") return;
            RuneBook.GrantFromLord(I.attacking.id, I.RuneRewardTier);
        }

        static void RewardWardenChestRune(GearView piece, bool pickup)
        {
            if (!RuneCampaignActive || !pickup || piece == null || !(piece.source?.StartsWith("Warden's chest, ", StringComparison.Ordinal) ?? false))
                return;
            var chest = I.battle ? I.battle.PickupPos : Vector3.zero;
            RuneBook.GrantFromChest(I.RuneRewardTier, chest);
        }

        static void RewardReliquaryRune(string kind, Vector3 at, string line)
        {
            if (!RuneCampaignActive || GameState.Flow != FlowState.Battle || kind != "reliquary" || line == "The guard wakes") return;
            RuneBook.GrantFromChest(I.RuneRewardTier, at);
        }
#endif
    }

#if GM_SANDBOX
    public partial class HeroBody
    {
        internal string RuneSwordName => knightLook?.name is string name ? name + " greatsword" : null;
    }
#endif
}
