using UnityEditor;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    public static partial class GMFxSpawn
    {
        /// 2026-12-05 owner review (combat lane): rebuilds only the Cinder Host's rift tells (spawn_rift, spawn_rift_fast) with
        /// the fire licks rising from the crack. Same prefab paths and GUIDs, so Core's library keeps its references.
        public static void ReviewRift()
        {
            foreach (var f in new[] { "Textures", "Meshes", "Materials", "Sigil" }) Folder(f);
            Prepare();
            Rift("spawn_rift", 0.8f); Rift("spawn_rift_fast", 0.6f);
            AssetDatabase.SaveAssets();
        }
    }
}
