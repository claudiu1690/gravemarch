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

        Material stoneMaterial;
        internal Material StoneMaterial => stoneMaterial ? stoneMaterial :
            stoneMaterial = new Material(stoneShader) { hideFlags = HideFlags.HideAndDontSave };

        internal static RuneTabArt Load() => Resources.Load<RuneTabArt>("RuneTabArt");
    }
}
