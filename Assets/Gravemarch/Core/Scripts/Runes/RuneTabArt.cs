using UnityEngine;

namespace Gravemarch.Core
{
    // Player references to the owned Synty sprites. The source GUIDs are in Resources/RuneTabArt.asset.
    public sealed class RuneTabArt : ScriptableObject
    {
        public Sprite oak, grain, vignette, frame, plate, plateBack, button, buttonBack;
        public Sprite socket, recess, bronzeRing, claw, line, pip, sheen;
        public Sprite[] stones;
        public Shader stoneShader;
        public AudioClip seat, scrape, slide, bell;
        public AudioClip[] domains;

        static RuneTabArt fallback;
        Material stoneMaterial;
        internal Material StoneMaterial => stoneMaterial ? stoneMaterial : stoneShader ?
            stoneMaterial = new Material(stoneShader) { hideFlags = HideFlags.HideAndDontSave } : null;

        internal Sprite Stone(int index) => stones != null && index >= 0 && index < stones.Length ? stones[index] : null;
        internal AudioClip DomainSound(int index) => domains != null && index >= 0 && index < domains.Length ? domains[index] : null;

        internal static RuneTabArt Load()
        {
            var art = Resources.Load<RuneTabArt>("RuneTabArt");
            if (art) return art;
            if (!fallback)
            {
                fallback = CreateInstance<RuneTabArt>();
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }
            return fallback;
        }
    }
}
