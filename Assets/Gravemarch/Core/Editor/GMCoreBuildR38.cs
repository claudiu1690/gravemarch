using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 38 (Opus Core A + the map UI lane): the review-fix proof player, the map UI review player and the fast build. Run
    /// through Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuildR38.<name>
    public static class GMCoreBuildR38
    {
        /// Round 36's full preparation (Core library, gear looks, Generate with the rules icon binder, the Regent, ending kit,
        /// audio audit, type check), the Redwater Gate field, the conquest map art (B2, GMMapArt.asset), the audio audit, the menu
        /// sound check, the UI prefab check and the rules save checks.
        static void Prepare()
        {
            GMCoreBuildR36.Prepare();
            Gravemarch.WorldEditor.R37Gate.Build();
            IncludeMapArt();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
            GMUIPrefabCheck.Run();
            RulesR37Build.SaveChecks();
        }

        /// Round 38 proof player (GM_DEBUG), never Build/.
        public static void PlayerR38() { Prepare(); GMCoreBuild.BuildExe(false, "Builds/Player_r38/Gravemarch.exe"); }

        /// Round 38 fast build (ONLY after the lead's go): the preparation and item renders, then Build/. BuildExe's KeepPrevious
        /// mirrors Build/ into Build_previous/ first and refuses while Gravemarch.exe runs from either folder.
        public static void PlayerR38Final()
        {
            Prepare();
            GMItemRenders.All();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }

        /// Map UI lane (round 38): the A/B/C review player.
        public static void PlayerR38MapUi()
        {
            GMCoreBuildR36.Prepare();
            IncludeMapArt();
            GMUIPrefabCheck.Run();
            GMCoreBuild.BuildExe(false, "Builds/Player_r38_mapui/Gravemarch.exe");
        }

        internal static void IncludeMapArt()
        {
            const string path = "Assets/Gravemarch/UI/Resources/GMMapArt.asset";
            var folders = AssetDatabase.GetSubFolders("Assets/Synty").Where(s => Path.GetFileName(s).StartsWith("Interface")).ToArray();
            var files = AssetDatabase.FindAssets("", folders).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".png") || p.EndsWith(".prefab")).ToLookup(p => Path.GetFileNameWithoutExtension(p));
            string[] prefabs = { GMMapArt.Break, GMMapArt.Crest, GMMapArt.Greeble, GMMapArt.Prompt,
                "HUD_DarkFantasy_Event_Tooltip_01", "Button_DarkFantasyMenus_Basic_03", "Button_DarkFantasyMenus_Icon_01",
                "Button_DarkFantasyMenus_Toggle_01", "Input_DarkFantasyMenus_Footer_01" };
            var names = new System.Collections.Generic.List<string> { GMMapArt.Bar, GMMapArt.Bar + "_Background",
                GMMapArt.Ring, GMMapArt.Ring + "_Background", GMMapArt.Seal, GMMapArt.Seal + "_Background", GMMapArt.Pip,
                GMMapArt.PlaqueBack, GMMapArt.Helm, GMMapArt.Swords,
                "ICON_Input_PC_Mouse_Left_Clean", "ICON_Input_PC_Tab_Clean", "ICON_Input_Xbox_Button_A_Clean", "ICON_Input_Xbox_Button_B_Clean" };
            for (int i = 1; i <= 15; i++)
            {
                string stem = GMMapArt.Men + $"Frame_Box_Large_{i:00}";
                foreach (var side in files.Contains(stem) ? new[] { "" } : new[] { "_Left", "_Right" })
                { names.Add(stem + side); names.Add(stem + side + "_Background"); }
            }
            for (int i = 1; i <= 3; i++) names.Add(GMMapArt.Hud + $"Frame_Box_Medium_05_Variant_{i:00}");
            for (int i = 1; i <= 6; i++) names.Add(GMMapArt.Men + $"Flag_{i:00}");
            foreach (string icon in new[] { "Skull", "Lock", "Home", "Treasure", "Flag" }) names.Add(GMMapArt.Mark + icon + "_01_Clean");
            foreach (string icon in new[] { "Cold", "Cursed", "Bleeding", "BrokenBones" }) names.Add("ICON_DarkFantasy_Status_" + icon + "_01_Clean");
            T Load<T>(string name) where T : UnityEngine.Object
            {
                var asset = files[name].Select(p => AssetDatabase.LoadAssetAtPath<T>(p)).FirstOrDefault(a => a);
                return asset ? asset : throw new InvalidOperationException("Missing conquest map art: " + name);
            }
            var asset = AssetDatabase.LoadAssetAtPath<GMMapArt>(path);
            if (!asset) { asset = ScriptableObject.CreateInstance<GMMapArt>(); AssetDatabase.CreateAsset(asset, path); }
            asset.pointerTexture = Load<Texture2D>(GMMapArt.Men + "Cursor_Pointer_01");
            asset.sprites = names.Select(Load<Sprite>).ToArray();
            asset.prefabs = prefabs.Select(Load<GameObject>).ToArray();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Map UI] Included {asset.sprites.Length} sprites and {asset.prefabs.Length} prefabs");
        }
    }
}
