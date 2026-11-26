using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 35 (Opus Core A): integrate the five Codex lanes, cap the scenery textures, build the test player.
    /// Run each through Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuildR35.<name>
    public static class GMCoreBuildR35
    {
        const string SceneryTex = "Assets/Gravemarch/World/Generated/R35Scenery";
        static readonly string[] Battles = { "Battle_ColdHarrow", "Battle_GallowsHeath", "Battle_VesperAbbey", "Battle_Blackfen", "Battle_Cinderwick",
            "Battle_Rimewatch", "Battle_KeepTerrace", "Battle_PaleKeep", "Battle_RedwaterFord", "Battle_CinderSeat" };

        /// RegentEndingSetup (idempotent), R35Looks.Apply (regenerates the library), the GMAudio audit, the texture caps, the build-list check.
        public static void Integrate()
        {
            Gravemarch.Editor.RegentEndingSetup.Install();
            R35Looks.Apply();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            CapSceneryTextures();
            CheckScenes();
        }

        /// Texture size (brief c): R35Scenery's painted grounds and atlases were imported at up to 4096 (the gate flame sheet 8192 source)
        /// with high-quality compression. Cap at 2048 (flames 1024), normal compression; the source PNGs are left as they are.
        public static void CapSceneryTextures()
        {
            var sb = new StringBuilder();
            long before = 0, after = 0;
            var paths = Directory.GetFiles(SceneryTex, "*.png").Select(p => p.Replace('\\', '/')).ToArray();
            foreach (var p in paths) before += Footprint(p);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in paths)
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                    if (!ti) continue;
                    int cap = Path.GetFileName(p).Contains("Flame") ? 1024 : 2048;
                    bool changed = false;
                    if (ti.maxTextureSize > cap) { ti.maxTextureSize = cap; changed = true; }
                    if (ti.textureCompression != TextureImporterCompression.Compressed) { ti.textureCompression = TextureImporterCompression.Compressed; changed = true; }
                    foreach (var platform in new[] { "Standalone" })
                    {
                        var s = ti.GetPlatformTextureSettings(platform);
                        if (s.overridden && s.maxTextureSize > cap) { s.maxTextureSize = cap; ti.SetPlatformTextureSettings(s); changed = true; }
                    }
                    if (changed) { ti.SaveAndReimport(); sb.AppendLine($"  {Path.GetFileName(p)} -> max {cap}, Compressed"); }
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
            foreach (var p in paths) after += Footprint(p);
            Debug.Log($"[GMCoreBuildR35] scenery textures: {paths.Length} PNGs, GPU footprint {before / 1048576f:0.0} MB -> {after / 1048576f:0.0} MB\n{sb}");
        }

        static long Footprint(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return t ? UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t) : 0;
        }

        static void CheckScenes()
        {
            var names = Directory.GetFiles("Assets/Gravemarch/World/Scenes", "*.unity").Select(Path.GetFileNameWithoutExtension).ToList();
            var missing = Battles.Append("Title_WightGate").Append("Conquest_Harrowmark_Wide").Where(n => !names.Contains(n)).ToList();
            Debug.Log($"[GMCoreBuildR35] scenes in the build list ({names.Count}): {string.Join(", ", names)}; missing: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}");
            if (missing.Count > 0) throw new System.Exception("[GMCoreBuildR35] missing scenes: " + string.Join(", ", missing));
        }

        /// The round 35 proof player (GM_DEBUG), never Build/.
        public static void PlayerR35Test()
        {
            Gravemarch.Core.Editor.GMAudioAudit.Check(); CheckScenes();
            GMR21C.Prepare(); GMGearLooksBuild.Generate(); GMCoreBuild.Generate(); GMR20.TypeCheck();
            GMCoreBuild.BuildExe(false, "Builds/Player_r35_test/Gravemarch.exe");
        }
        /// Fix a: rebuild Redwater Ford (teal shards, umber water), then the proof player.
        public static void FordAndPlayer() { R35FieldFord.Build(); PlayerR35Test(); }
        /// Scripts-only rebuild of the proof player.
        public static void PlayerR35Quick() { GMCoreBuild.BuildExe(false, "Builds/Player_r35_test/Gravemarch.exe"); }

        /// Round 35 final (only after the lead's go): as round 34's final (GM_DEBUG on, audit first), into Build/ (KeepPrevious mirrors Build/ first).
        public static void PlayerR35Final()
        {
            Gravemarch.Core.Editor.GMAudioAudit.Check(); CheckScenes();
            GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); GMCoreBuild.Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }
    }
}
