using UnityEngine;

namespace Gravemarch.Core
{
    public partial class GM
    {
        internal HeroBody RuneMapBody => preview ? preview.body : null;
        internal Camera RuneMapCamera => preview ? preview.cam : null;
        internal int RuneRewardTier => battle ? battle.tier + 1 : attacking != null ? campaign.Depth(attacking) : 1;
    }

    public partial class HeroBody
    {
        internal string RuneSwordName
        {
            get
            {
#if GM_SANDBOX || UNITY_EDITOR
                if (StaffName != null) return StaffName + "'s staff";
#endif
                return knightLook?.name is string name ? name + " greatsword" : null;
            }
        }
    }
}
