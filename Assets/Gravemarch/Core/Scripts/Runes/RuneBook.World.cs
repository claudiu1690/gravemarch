using UnityEngine;

namespace Gravemarch.Core
{
    public partial class GM
    {
        // The create-hero preview is gone (step 11): the retired conquest map has no hero body of its own.
        internal HeroBody RuneMapBody => null;
        internal Camera RuneMapCamera => null;
    }

    public partial class HeroBody
    {
        internal string RuneSwordName
        {
            get
            {
                if (StaffName != null) return StaffName + "'s staff";
                return knightLook?.name is string name ? name + " greatsword" : null;
            }
        }
    }
}
