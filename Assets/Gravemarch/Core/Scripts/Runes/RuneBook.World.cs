using UnityEngine;

namespace Gravemarch.Core
{
    public partial class GM
    {
        internal HeroBody RuneMapBody => preview ? preview.body : null;
        internal Camera RuneMapCamera => preview ? preview.cam : null;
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
