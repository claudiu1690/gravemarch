using UnityEngine;

namespace Gravemarch.Core
{
    // Player references to the owned Synty sprites. The source GUIDs are in Resources/RuneTabArt.asset.
    public sealed class RuneTabArt : ScriptableObject
    {
        public Sprite oak, grain, vignette, frame, plate, plateBack, button, buttonBack;
        public Sprite socket, recess, bronzeRing, claw, line, pip, sheen;
        public Sprite[] stones;
        public AudioClip seat, scrape, slide, bell;
        public AudioClip[] domains;
        public GameObject weaponFire;

        static RuneTabArt shared;
        internal Sprite Stone(int index) => stones != null && index >= 0 && index < stones.Length ? stones[index] : null;
        // The cut-gem silhouettes take the rune inks, including dark wine.
        internal Sprite RuneStone(Domain domain) => Stone(domain switch
        {
            Domain.Frost => 0,
            Domain.Hex => 1,
            Domain.Blood or Domain.Bone => 3,
            _ => -1
        });
        internal AudioClip DomainSound(int index) => domains != null && index >= 0 && index < domains.Length ? domains[index] : null;

        internal static RuneTabArt Load()
        {
            if (!shared)
            {
                shared = Resources.Load<RuneTabArt>("RuneTabArt");
                if (!shared)
                {
                    shared = CreateInstance<RuneTabArt>();
                    shared.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            return shared;
        }
    }
}
