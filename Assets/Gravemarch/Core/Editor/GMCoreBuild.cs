using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Gravemarch.CoreEditor
{
    /// Builds everything Core needs from the Synty packs (2026-11-17), with no Karrowfell assets:
    /// continuous attack clips (strike + ReturnToIdle joined), hit frames and landing times measured on the rig,
    /// enemy model prefabs with URP Lit materials and a measured facing fix, the hero's Sidekick part lists and
    /// colour cells, gear from the Fantasy Knights presets, FX and icon tables, the Boot and stand-in scenes.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuild.Generate   (or .Player to also build the exe)
    public static partial class GMCoreBuild
    {
        public const string Root = "Assets/Gravemarch/Core/";
        const string Gen = Root + "Generated/";
        const string SK = "Assets/Synty/SidekickCharacters/Characters/";
        const string PARTS = "Assets/Synty/SidekickCharacters/Resources/Meshes/";
        const string SWD = "Assets/Synty/AnimationSwordCombat/Animations/Sidekick/";
        const string BL = "Assets/Synty/AnimationBaseLocomotion/Animations/Sidekick/Masculine/";
        const string DF = "Assets/Synty/PolygonDarkFortress/Prefabs/";
        const string PFX = "Assets/Synty/PolygonParticleFX/Prefabs/";
        const string HUD = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/";
        static readonly StringBuilder report = new();

        [MenuItem("Gravemarch/Core/Generate")]
        public static void Generate()
        {
            report.Clear();
            foreach (var d in new[] { "Anim", "Prefabs", "Materials", "Textures" }) Directory.CreateDirectory(Gen + d);
            Directory.CreateDirectory(Root + "Resources");
            Directory.CreateDirectory(Root + "Scenes");
            AssetDatabase.Refresh();

            var lib = AssetDatabase.LoadAssetAtPath<Library>(Root + "Resources/GMCoreLibrary.asset");
            if (!lib) { lib = ScriptableObject.CreateInstance<Library>(); AssetDatabase.CreateAsset(lib, Root + "Resources/GMCoreLibrary.asset"); }

            var probeModel = (GameObject)Object.Instantiate(Load(SK + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab"));
            try
            {
                Clips(lib, probeModel);
                HeroAssets(lib);
                Models(lib);
                FxAndIcons(lib);
            }
            finally { Object.DestroyImmediate(probeModel); }
            lib.sceneNames = Directory.Exists("Assets/Gravemarch/World/Scenes")
                ? Directory.GetFiles("Assets/Gravemarch/World/Scenes", "*.unity", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension).ToList() : new List<string>();
            report.AppendLine("world scenes: " + string.Join(", ", lib.sceneNames));
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            // round 36 (lead): Models() puts the round 35 Colossus back under "PaleRegent"; the Regent lane's knight-king
            // (World/Editor/R36Regent.cs) re-measures it, stores it as "PaleRegentColossus" and puts the knight under "PaleRegent"
            global::R36Regent.Build();
            R36GripSeats(lib);
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
            RulesR37GiftIcons.Bind();
            report.AppendLine("PaleRegent: R36Regent knight-king (Colossus kept as PaleRegentColossus)");
            Scenes();
            File.WriteAllText("docs/core_generate.txt", report.ToString());
            Debug.Log("[GMCoreBuild] generated\n" + report);
        }

        /// Boot + stand-in scenes (picks up the UI root prefab) and the Windows player, without regenerating assets.
        public static void ScenesAndPlayer()
        {
            report.Clear();
            var lib = AssetDatabase.LoadAssetAtPath<Library>(Root + "Resources/GMCoreLibrary.asset");
            lib.sceneNames = Directory.GetFiles("Assets/Gravemarch/World/Scenes", "*.unity", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension).ToList();
            EditorUtility.SetDirty(lib); AssetDatabase.SaveAssets();
            Scenes();
            Debug.Log("[GMCoreBuild] scenes " + report);
            BuildExe();
        }

        public static void Player()
        {
            Generate();
            BuildExe();
        }

        [MenuItem("Gravemarch/Core/Build Windows Player")]
        public static void BuildExe() => BuildExe(false);

        /// Round 8: a development player (Build/Dev/) so the autotest can record per-marker times of slow frames.
        public static void PlayerDev() { Generate(); BuildExe(true); }

        /// Round 14: the owner plays Build/ while Core tests: build into Builds/ instead (never overwrites Build/).
        public static void PlayerR14Before() { Generate(); BuildExe(false, "Builds/Player_r14_before/Gravemarch.exe"); }
        public static void PlayerR14() { Generate(); BuildExe(false, "Builds/Player_r14/Gravemarch.exe"); }
        public static void PlayerR17Test() { Generate(); BuildExe(false, "Builds/Player_r17/Gravemarch.exe"); }   // round 17: never Build/
        public static void PlayerR18Quick() { BuildExe(false, "Builds/Player_r18/Gravemarch.exe"); }   // round 18: code-only rebuild
        // round 20 (weapon types): the gear looks are rebuilt too (sword_G, the non-relic greatsword)
        /// Round 21 final (lead): every library regenerated (Core C's GMFieldPlaces, the gear looks, the core library with
        /// VFX's Sigil keys), the UI prefab checked, then the test player in Builds/Player_r21. Build/ only via Player().
        public static void PlayerR21Final()
        {
            GMR21C.Prepare();
            GMGearLooksBuild.Generate();
            Generate();
            GMR20.TypeCheck();
            GMUIPrefabCheck.Run();
            BuildExe(false, "Builds/Player_r21/Gravemarch.exe");
        }
        /// Round 22 final (lead): everything regenerated (Core C's places, the gear looks, the core library with VFX's keys),
        /// the type check, the UI prefab check, then the test player in Builds/Player_r22. Build/ only via Player().
        public static void PlayerR23Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); BuildExe(false, "Builds/Player_r23_corea/Gravemarch.exe"); }   // round 23: never Build/
        /// Round 23 final (lead's GO): every library regenerated (VFX's pursuit prefabs reach the core library), the checks,
        /// then Build/ (BuildExe mirrors Build/ into Build_previous/ first and refuses while Gravemarch.exe runs from either).
        public static void PlayerR23Final() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        /// Round 24 final (lead's GO): Core C's prepare, Core B's item renders, the gear looks, every library (VFX's new
        /// FX_Sigil_* prefabs), the checks, then Build/ (mirrored into Build_previous/ first; refused while the game runs).
        public static void PlayerR24Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        /// Round 25 final (lead's GO): as round 24's final, into Build/ (round 24 is mirrored into Build_previous/ first).
        public static void PlayerR25Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        /// Round 26 final (lead's GO): as round 25's final, into Build/ (round 25 is mirrored into Build_previous/ first).
        public static void PlayerR26Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        /// Round 27 final (lead's GO): as round 26's final, into Build/ (round 26 is mirrored into Build_previous/ first).
        public static void PlayerR27Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        /// Round 28 final (lead's GO): as round 27's final with GM_DEBUG on (the debug panel), into Build/ (r27 mirrored into Build_previous/ first).
        public static void PlayerR28Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        /// Round 29 final (lead's GO): as round 28's final (GM_DEBUG on, VFX's portal in), into Build/ (r28 mirrored into Build_previous/ first).
        public static void PlayerR29Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        /// Round 30 final (lead's GO): as round 29's final (GM_DEBUG on), with all lanes' round 30 code, into Build/ (r29 mirrored into Build_previous/ first).
        public static void PlayerR30Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        public static void PlayerR28Debug() { BuildExe(false, "Builds/Player_r28_debug/Gravemarch.exe"); }   // round 28: the debug panel's test player, never Build/
        /// Round 31 final (lead's GO): as round 30's final (GM_DEBUG on), with all lanes' round 31 work, into Build/ (r30 mirrored into Build_previous/ first).
        public static void PlayerR31Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        /// Round 32 final (lead's GO): as round 31's final (GM_DEBUG on), with all lanes' round 32 work, into Build/ (r31 mirrored into Build_previous/ first).
        public static void PlayerR33Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }   // round 33: only after the lead's go
        /// Round 34 final (lead's GO): as round 33's final (GM_DEBUG on) with the GMAudio audit first, into Build/ (KeepPrevious mirrors r33's Build/ into Build_previous/ first).
        public static void PlayerR34Final() { Gravemarch.Core.Editor.GMAudioAudit.Check(); GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }   // round 34: only after the lead's go
        public static void PlayerR37CarryTest()
        {
            GMCoreBuildR36.Prepare();
            BuildExe(false, "Builds/Player_r37_carry_test/Gravemarch.exe");
        }
        /// Round 37 carry lane: the lane's end-of-lane proof player (GM_DEBUG on, as the finals). Never Build/.
        public static void PlayerR37Carry()
        {
            GMCoreBuildR36.Prepare();
            GMUIPrefabCheck.Run();
            BuildExe(false, "Builds/Player_r37_carry/Gravemarch.exe");
        }

        /// Round 34 (Core A): the combined test player (Codex Sound + Codex Fixes) with the sound bank audit first. Never Build/.
        public static void PlayerR34Test() { Gravemarch.Core.Editor.GMAudioAudit.Check(); GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r34_test/Gravemarch.exe"); }
        public static void PlayerR36Anim()
        {
            // anim lane test player: the audio lane's in-progress files must not block it (the final build keeps the hard audit)
            try { Gravemarch.Core.Editor.GMAudioAudit.Check(); } catch (System.Exception ex) { Debug.LogWarning("[PlayerR36Anim] audio audit (not this lane): " + ex.Message); }
            var scenes = SceneList().Select(Path.GetFileNameWithoutExtension).ToHashSet();
            foreach (string scene in new[] { "Battle_ColdHarrow", "Battle_GallowsHeath", "Battle_VesperAbbey", "Battle_Blackfen",
                "Battle_Cinderwick", "Battle_Rimewatch", "Battle_KeepTerrace", "Battle_PaleKeep", "Battle_RedwaterFord",
                "Battle_CinderSeat", "Title_WightGate", "Conquest_Harrowmark_Wide" })
                if (!scenes.Contains(scene)) throw new System.Exception("Missing player scene " + scene);
            GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck();
            PlayerR36AnimQuick();
        }
        public static void PlayerR36AnimQuick() => BuildExe(false, "Builds/Player_r36_anim/Gravemarch.exe");

        public static void PlayerR34Quick() { BuildExe(false, "Builds/Player_r34_test/Gravemarch.exe"); }
        public static void PlayerR33Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r33_corea/Gravemarch.exe"); }   // round 33: never Build/
        public static void PlayerR33Quick() { BuildExe(false, "Builds/Player_r33_corea/Gravemarch.exe"); }
        public static void PlayerR32Final() { GMR21C.Prepare(); GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); GMUIPrefabCheck.Run(); BuildExe(false, "Build/Gravemarch.exe"); }
        public static void PlayerR32Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r32_corea/Gravemarch.exe"); }   // round 32: never Build/
        public static void PlayerR32Quick() { BuildExe(false, "Builds/Player_r32_corea/Gravemarch.exe"); }
        public static void PlayerR31Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r31_corea/Gravemarch.exe"); }   // round 31: never Build/
        public static void PlayerR31Quick() { BuildExe(false, "Builds/Player_r31_corea/Gravemarch.exe"); }
        public static void PlayerR30Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r30_corea/Gravemarch.exe"); }   // round 30: never Build/
        public static void PlayerR30Quick() { BuildExe(false, "Builds/Player_r30_corea/Gravemarch.exe"); }
        public static void PlayerR29Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r29_corea/Gravemarch.exe"); }   // round 29: never Build/
        public static void PlayerR29Quick() { BuildExe(false, "Builds/Player_r29_corea/Gravemarch.exe"); }
        public static void PlayerR27Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r27_corea/Gravemarch.exe"); }   // round 27: never Build/
        public static void PlayerR27Quick() { BuildExe(false, "Builds/Player_r27_corea/Gravemarch.exe"); }
        public static void PlayerR26Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r26_corea/Gravemarch.exe"); }   // round 26: never Build/
        public static void PlayerR26Quick() { BuildExe(false, "Builds/Player_r26_corea/Gravemarch.exe"); }
        public static void PlayerR25Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r25_corea/Gravemarch.exe"); }   // round 25: never Build/
        public static void PlayerR25Quick() { BuildExe(false, "Builds/Player_r25_corea/Gravemarch.exe"); }
        public static void PlayerR24Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r24_corea/Gravemarch.exe"); }   // round 24: never Build/
        public static void PlayerR24Quick() { BuildExe(false, "Builds/Player_r24_corea/Gravemarch.exe"); }
        public static void PlayerR23Quick() { BuildExe(false, "Builds/Player_r23_corea/Gravemarch.exe"); }
        public static void PlayerR22Final()
        {
            GMR21C.Prepare();
            GMGearLooksBuild.Generate();
            Generate();
            GMR20.TypeCheck();
            GMUIPrefabCheck.Run();
            BuildExe(false, "Builds/Player_r22/Gravemarch.exe");
        }
        public static void PlayerR22Test() { GMR21C.Prepare(); GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r22/Gravemarch.exe"); }   // round 22: never Build/
        public static void PlayerR22Quick() { BuildExe(false, "Builds/Player_r22/Gravemarch.exe"); }
        public static void PlayerR21Test() { GMGearLooksBuild.Generate(); Generate(); GMR20.TypeCheck(); BuildExe(false, "Builds/Player_r21/Gravemarch.exe"); }   // round 21: never Build/
        public static void PlayerR21Quick() { BuildExe(false, "Builds/Player_r21/Gravemarch.exe"); }
        public static void PlayerR21bTest() { GMGearLooksBuild.Generate(); Generate(); BuildExe(false, "Builds/Player_r21b/Gravemarch.exe"); }   // round 21, Core B's tests: never Build/
        public static void PlayerR31CoreBTest() { GMR31CoreB.FadeMaterial(); GMGearLooksBuild.Generate(); Generate(); BuildExe(false, "Builds/Player_r31_coreb/Gravemarch.exe"); }   // round 31, Core B: the camera (notes 9, 14), never Build/
        public static void PlayerR31CoreBQuick() { BuildExe(false, "Builds/Player_r31_coreb/Gravemarch.exe"); }
        public static void PlayerR24CoreBTest() { GMItemRenders.All(); GMGearLooksBuild.Generate(); Generate(); BuildExe(false, "Builds/Player_r24_coreb/Gravemarch.exe"); }   // round 24, Core B: item renders, never Build/
        public static void PlayerR24CoreBQuick() { BuildExe(false, "Builds/Player_r24_coreb/Gravemarch.exe"); }
        public static void PlayerR25CoreBTest() { GMGearLooksBuild.Generate(); Generate(); BuildExe(false, "Builds/Player_r25_coreb/Gravemarch.exe"); }   // round 25, Core B: never Build/
        public static void PlayerR25CoreBQuick() { BuildExe(false, "Builds/Player_r25_coreb/Gravemarch.exe"); }
        public static void PlayerR26CoreBTest() { GMGearLooksBuild.Generate(); Generate(); BuildExe(false, "Builds/Player_r26_coreb/Gravemarch.exe"); }   // round 26, Core B: never Build/
        public static void PlayerR26CoreBQuick() { BuildExe(false, "Builds/Player_r26_coreb/Gravemarch.exe"); }
        public static void PlayerR23CoreBTest() { GMGearLooksBuild.Generate(); Generate(); BuildExe(false, "Builds/Player_r23_coreb/Gravemarch.exe"); }   // round 23, Core B: never Build/
        public static void PlayerR23CoreBQuick() { BuildExe(false, "Builds/Player_r23_coreb/Gravemarch.exe"); }
        public static void PlayerR21bQuick() { BuildExe(false, "Builds/Player_r21b/Gravemarch.exe"); }
        public static void PlayerR20Test() { GMGearLooksBuild.Generate(); Generate(); BuildExe(false, "Builds/Player_r20/Gravemarch.exe"); }   // round 20: never Build/
        public static void PlayerR20Quick() { BuildExe(false, "Builds/Player_r20/Gravemarch.exe"); }
        public static void PlayerR19Test() { Generate(); BuildExe(false, "Builds/Player_r19/Gravemarch.exe"); }   // round 19: never Build/
        public static void PlayerR19Quick() { BuildExe(false, "Builds/Player_r19/Gravemarch.exe"); }
        public static void PlayerR18Test() { Generate(); BuildExe(false, "Builds/Player_r18/Gravemarch.exe"); }   // round 18: never Build/
        public static void PlayerR16Test() { Generate(); BuildExe(false, "Builds/Player_r16/Gravemarch.exe"); }   // (lead)
        public static void PlayerR15Test() { Generate(); BuildExe(false, "Builds/Player_r15/Gravemarch.exe"); }
        public static void PlayerR14Dev() { Generate(); BuildExe(true, "Builds/Player_r14_dev/Gravemarch.exe"); }

        static void BuildExe(bool dev) => BuildExe(dev, null);

        internal static void EnsurePlayersStopped()
        {
            string root = Path.GetFullPath("."), cur = Path.Combine(root, "Build"), prev = Path.Combine(root, "Build_previous");
            foreach (var pr in System.Diagnostics.Process.GetProcessesByName("Gravemarch"))
            {
                string exe = ""; try { exe = pr.MainModule?.FileName ?? ""; } catch { exe = "(unknown path)"; }
                if (exe == "(unknown path)" || exe.StartsWith(cur + Path.DirectorySeparatorChar, System.StringComparison.OrdinalIgnoreCase) || exe.StartsWith(prev + Path.DirectorySeparatorChar, System.StringComparison.OrdinalIgnoreCase))
                    throw new System.Exception($"[GMCoreBuild] Gravemarch.exe is running ({exe}): Build/ and Build_previous/ left untouched");
            }
        }

        /// Round 22: mirror Build/ into Build_previous/ (robocopy /MIR, without Unity's backup folder and Dev/). Throws, and so
        /// writes nothing, if Gravemarch.exe is running from Build/ or Build_previous/. Returns the note for the build log line.
        static string KeepPrevious()
        {
            EnsurePlayersStopped();
            string cur = Path.GetFullPath("Build"), prev = Path.GetFullPath("Build_previous");
            if (!Directory.Exists(cur)) return "; no Build/ to keep";
            var psi = new System.Diagnostics.ProcessStartInfo("robocopy", $"\"{cur}\" \"{prev}\" /MIR /XD Gravemarch_BackUpThisFolder_ButDontShipItWithYourGame Dev /NFL /NDL /NJH /NJS /NP")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            var p = System.Diagnostics.Process.Start(psi); p.StandardOutput.ReadToEnd(); p.WaitForExit();
            if (p.ExitCode >= 8) throw new System.Exception($"[GMCoreBuild] robocopy Build -> Build_previous failed (exit {p.ExitCode}): Build/ left untouched");
            string note = $"; previous Build/ kept in Build_previous/ (mirrored {System.DateTime.Now:yyyy-MM-dd HH:mm}, robocopy exit {p.ExitCode})";
            Debug.Log("[GMCoreBuild]" + note);
            return note;
        }

        internal static void BuildExe(bool dev, string path, bool debugPanel = true, bool keepPrevious = true)
        {
            GMSandboxBuild.CheckClips();
            if (!keepPrevious) EnsurePlayersStopped();
            var scenes = SceneList();
            PlayerSettings.enableFrameTimingStats = true;   // CPU/GPU frame timings for the autotest's slow-frame report
            EditorBuildSettings.scenes = scenes.Select(s => new EditorBuildSettingsScene(s, true)).ToArray();
            path ??= dev ? "Build/Dev/Gravemarch.exe" : "Build/Gravemarch.exe";
            // round 22 (owner: "keep also the previous build, so we have 2 builds at all times"): before a player is written
            // into Build/, the current Build/ is mirrored into Build_previous/. Never while the game runs from either.
            string kept = "";
            if (keepPrevious && !dev && path.Replace('\\', '/').StartsWith("Build/")) kept = KeepPrevious();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var opts = new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = BuildTarget.StandaloneWindows64, options = dev ? BuildOptions.Development : BuildOptions.None };
            // round 28 (lead): the debug panel (F10) is compiled in with GM_DEBUG, on for Build/ and the test players for now;
            // a release build will drop it (-nodebugpanel on the Unity command line leaves it out)
            if (debugPanel && !System.Environment.GetCommandLineArgs().Contains("-nodebugpanel")) opts.extraScriptingDefines = new[] { "GM_DEBUG" };
            var r = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[GMCoreBuild] player {r.summary.result}, {r.summary.totalSize / 1048576f:0.0} MB, {r.summary.totalErrors} errors, into {path}{kept}, scenes: {string.Join(", ", scenes)}");
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static string[] SceneList()
        {
            var list = new List<string> { Root + "Scenes/Boot.unity" };
            if (Directory.Exists("Assets/Gravemarch/World/Scenes"))
                list.AddRange(Directory.GetFiles("Assets/Gravemarch/World/Scenes", "*.unity", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')));
            list.Add(Root + "Scenes/GM_StandIn_Battle.unity");
            list.Add(Root + "Scenes/GM_StandIn_Map.unity");
            return list.Where(File.Exists).ToArray();
        }

        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);
        /// Round 20 (the full-clip fix): Synty's Sword Combat files hold the full take plus WindUp / Hit / FollowThrough
        /// sub-clips, and the first clip in the file is often one of those pieces (h_a2 was a 0.13 s piece of a 0.67 s
        /// swing). Take the clip named like the file, else the longest. -oldclips (editor arg) keeps the first clip.
        public static AnimationClip FbxClip(string path)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToList();
            if (System.Environment.GetCommandLineArgs().Contains("-oldclips")) return all.FirstOrDefault();
            string file = Path.GetFileNameWithoutExtension(path);
            return all.FirstOrDefault(c => c.name == file) ?? all.FirstOrDefault(c => file.EndsWith(c.name) || c.name.EndsWith(file)) ?? all.OrderByDescending(c => c.length).FirstOrDefault();
        }

        // ================================================================== clips

        static void Clips(Library lib, GameObject probe)
        {
            lib.clips.Clear();
            var a = probe.GetComponentInChildren<Animator>();
            a.runtimeAnimatorController = null; a.applyRootMotion = false;
            string LC = SWD + "Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01", HC = SWD + "Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01";

            // hero
            Joined(lib, a, "h_a1", LC + "A_Neut.fbx", LC + "A_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "h_a2", LC + "B_Neut.fbx", LC + "B_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "h_a3", LC + "C_Neut.fbx", LC + "C_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "h_heavy", HC + "A_Neut.fbx", HC + "A_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "h_cleave", HC + "A_Neut.fbx", HC + "A_ReturnToIdle_Neut.fbx");
            // Synty Sword Combat has no spin: Red Harvest uses the wide backhand (LightCombo01B) with a ring of FX
            Joined(lib, a, "h_spin", LC + "B_Neut.fbx", LC + "B_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "h_thrust", SWD + "Attack/LightFencing01/A_MOD_SWD_Attack_LightFencing01_Neut.fbx", SWD + "Attack/LightFencing01/A_MOD_SWD_Attack_LightFencing01_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "h_stab", LC + "C_Neut.fbx", LC + "C_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "h_ward", SWD + "Block/A_MOD_SWD_Block_Enter_Neut.fbx", SWD + "Block/A_MOD_SWD_Block_Exit_Neut.fbx");
            Single(lib, a, "h_dodge", SWD + "Dodge/A_MOD_SWD_Dodge_F_Neut.fbx", false);
            Single(lib, a, "h_death", SWD + "Death/A_MOD_SWD_Death_B_Neut.fbx", false, landing: true);
            Single(lib, a, "h_idle", SWD + "Idle/Base/A_MOD_SWD_Idle_Base_Neut.fbx", true);
            Single(lib, a, "h_idle_plain", BL + "Idles/A_MOD_BL_Idle_Standing_Masc.fbx", true);
            Loco(lib, "h_walk", BL + "Locomotion/Walk/A_MOD_BL_Walk_F_Masc.fbx", BL + "Locomotion/Walk/A_MOD_BL_Walk_F_RM_Masc.fbx", 1.5f);
            Loco(lib, "h_run", BL + "Locomotion/Run/A_MOD_BL_Run_F_Masc.fbx", BL + "Locomotion/Run/A_MOD_BL_Run_F_RM_Masc.fbx", 3.8f);

            // enemies (humanoid clips retarget onto Sidekick skeletons and POLYGON Big Rig alike)
            Joined(lib, a, "e_attack", LC + "A_Neut.fbx", LC + "A_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "e_heavy", HC + "A_Neut.fbx", HC + "A_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "e_slam", HC + "C_Neut.fbx", HC + "C_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "e_cast", SWD + "Attack/LightFencing01/A_MOD_SWD_Attack_LightFencing01_Neut.fbx", SWD + "Attack/LightFencing01/A_MOD_SWD_Attack_LightFencing01_ReturnToIdle_Neut.fbx");
            Single(lib, a, "e_hit", SWD + "Hit/HitReact/A_MOD_SWD_Hit_F_React_Neut.fbx", false);
            Single(lib, a, "e_stagger", SWD + "Hit/HitStagger/A_MOD_SWD_Hit_F_Stagger_Neut.fbx", false);   // round 20: the mace's stop
            Single(lib, a, "e_death_b", SWD + "Death/A_MOD_SWD_Death_B_Neut.fbx", false, landing: true);
            Single(lib, a, "e_death_f", SWD + "Death/A_MOD_SWD_Death_F_Neut.fbx", false, landing: true);
            Single(lib, a, "e_rise", SWD + "Hit/KnockDown/A_MOD_SWD_KnockDown_Exit_Neut.fbx", false);
            Single(lib, a, "e_idle", SWD + "Idle/Base/A_MOD_SWD_Idle_Base_Neut.fbx", true);
            Loco(lib, "e_walk", BL + "Locomotion/Walk/A_MOD_BL_Walk_F_Masc.fbx", BL + "Locomotion/Walk/A_MOD_BL_Walk_F_RM_Masc.fbx", 1.5f);
            Loco(lib, "e_run", BL + "Locomotion/Run/A_MOD_BL_Run_F_Masc.fbx", BL + "Locomotion/Run/A_MOD_BL_Run_F_RM_Masc.fbx", 3.8f);

            // round 5 (owner: the Synty walk/run "looks too funny"): Kevin Iglesias Human Mega Animations on the hero.
            // The Synty h_* clips stay as the "before" set (-legacyanim) for comparison clips.
            const string KI = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
            Single(lib, a, "k_idle", KI + "Combat/1H/HumanM@CombatIdle1H01.fbx", true);
            Loco(lib, "k_walk", KI + "Movement/Walk/HumanM@Walk01_Forward.fbx", KI + "Movement/Walk/RootMotion/HumanM@Walk01_Forward [RM].fbx", 1.5f);
            foreach (var (k, n) in new[] { ("F", "Forward"), ("FR", "ForwardRight"), ("R", "Right"), ("BR", "BackwardRight"), ("B", "Backward"), ("BL", "BackwardLeft"), ("L", "Left"), ("FL", "ForwardLeft") })
                Loco(lib, "k_run_" + k, KI + $"Movement/Run/HumanM@Run01_{n}.fbx", KI + $"Movement/Run/RootMotion/HumanM@Run01_{n} [RM].fbx", 3.6f);
            Single(lib, a, "k_roll", KI + "Movement/HumanM@Roll01.fbx", false);
            var rollRm = FbxClip(KI + "Movement/HumanM@Roll01 [RM].fbx");
            if (rollRm) report.AppendLine($"clip k_roll root-motion distance {rollRm.averageSpeed.magnitude * rollRm.length:0.00} m over {rollRm.length:0.00} s");
            for (int i = 1; i <= 5; i++) Attack(lib, a, $"k_atk{i}", KI + $"Combat/1H/HumanM@Attack1H0{i}_R.fbx");
            Attack(lib, a, "k_atk2h", KI + "Combat/2H/HumanM@Attack2H01.fbx");

            // round 20 (owner 2026-11-20, after VFX's preview takes: "It's perfect ... just implement them as I saw there"):
            // the moves are the preview's picks (docs/shots/round20/vfx/timing.txt). Owned clips only, no AI animation.
            // Sword: Synty LightCombo01A / B / C full takes (h_a1..3 above) and HeavyStab01 (the thrust). Axe: Kevin
            // Attack1H01 sweep, 1H02 backhand, 1H05 chop (k_atk1, 2, 5), Kevin 2H02 the hew. Mace: Kevin 1H03 cross,
            // 1H02 backhand, 1H05 smash (k_atk3, 2, 5), Kevin 2H04 the slam. Greatsword: Synty HeavyCombo01A / B full
            // takes, HeavyFlourish01 (the turn), Kevin 2H04 (the heavy).
            Joined(lib, a, "w_sword_thrust", SWD + "Attack/HeavyStab01/A_MOD_SWD_Attack_HeavyStab01_Neut.fbx", SWD + "Attack/HeavyStab01/A_MOD_SWD_Attack_HeavyStab01_ReturnToIdle_Neut.fbx");
            Attack(lib, a, "w_axe_hew", KI + "Combat/2H/HumanM@Attack2H02.fbx");
            Attack(lib, a, "w_mace_slam", KI + "Combat/2H/HumanM@Attack2H04.fbx");
            Joined(lib, a, "w_gs_a", HC + "A_Neut.fbx", HC + "A_ReturnToIdle_Neut.fbx");
            // round 21: Synty HeavyCombo01B measures as a stab on the hit frame; the sweep back is Kevin 2H03 (wide, to the left)
            Attack(lib, a, "w_gs_b", KI + "Combat/2H/HumanM@Attack2H03.fbx");
            Joined(lib, a, "w_gs_turn", SWD + "Attack/HeavyFlourish01/A_MOD_SWD_Attack_HeavyFlourish01_Neut.fbx", SWD + "Attack/HeavyFlourish01/A_MOD_SWD_Attack_HeavyFlourish01_ReturnToIdle_Neut.fbx");
            Attack(lib, a, "w_gs_heavy", KI + "Combat/2H/HumanM@Attack2H04.fbx");
            foreach (var wk in new[] { "h_a1", "h_a2", "h_a3", "w_sword_thrust", "w_gs_a", "w_gs_b", "w_gs_turn" })
            {
                var ce = lib.clips.Find(c => c.key == wk);
                if (ce != null && ce.clip) report.AppendLine($"  {wk} shape: {SwingShape(a, ce.clip, ce.hit)}");
            }

            // round 17 (owner: skeleton archers): Synty's bow animations for the Sidekick rig (owned; no AI animation):
            // bow-down idle, the draw (looses at its end), the shot and reload
            const string BOWA = "Assets/Synty/AnimationBowCombat/Animations/Sidekick/Neutral/Standing/";
            Single(lib, a, "b_idle", BOWA + "Idle/A_MOD_BOW_Stand_Idle_BowDown_Neut.fbx", true);
            Single(lib, a, "b_shoot", BOWA + "Shoot/A_MOD_BOW_Stand_Shoot_Reload_Neut.fbx", false);
            {
                var dc = FbxClip(BOWA + "Aim/A_MOD_BOW_Stand_Aiming_ToDrawn_Neut.fbx");
                if (dc) { lib.clips.Add(new Library.ClipEntry { key = "b_draw", clip = dc, hit = dc.length * 0.95f }); report.AppendLine($"clip b_draw: {dc.length:0.000}s, looses at {dc.length * 0.95f:0.000}s"); }
                else report.AppendLine("MISSING clip b_draw");
            }

            // round 6 (owner: "add kevin spellcasting animations"): Strike skills are Kevin two-handed sword attacks
            // (2H02 overhead chop for the cleave and the ultimate, 2H03 spinning sweep for Red Harvest, 2H01 low driving
            // thrust for Grave Spikes; 2H04 leaps and was left out). Other skills cast with the LEFT hand (_L clips), so the
            // sword never leaves the right hand; their cast frame is the left hand's fastest moment.
            Attack(lib, a, "k_st_cleave", KI + "Combat/2H/HumanM@Attack2H02.fbx");
            Attack(lib, a, "k_st_harvest", KI + "Combat/2H/HumanM@Attack2H03.fbx");
            Attack(lib, a, "k_st_spikes", KI + "Combat/2H/HumanM@Attack2H01.fbx");
            const string SPC = KI + "Combat/Spellcasting/";
            Cast(lib, a, "k_c_direct", SPC + "MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_L.fbx");
            Cast(lib, a, "k_c_call", SPC + "MagicAttacks/Call/HumanM@MagicAttackCall1H01_L.fbx");
            Cast(lib, a, "k_c_ground", SPC + "MagicAttacks/Ground/HumanM@MagicAttackGround01_L.fbx");
            Cast(lib, a, "k_c_ward", SPC + "HumanM@CastingBlock01_L - Hit.fbx", 0.14f);   // a held palm-out pose: the fade-in is the motion
            // round 9: the Lord of Cold Harrow (two-handed Kevin attacks) and the Lord's Sigil cast (omnidirectional burst)
            Single(lib, a, "l_idle", KI + "Combat/2H/HumanM@CombatIdle2H01.fbx", true);
            Attack(lib, a, "l_cleave", KI + "Combat/2H/HumanM@Attack2H02.fbx");
            Attack(lib, a, "l_sweep", KI + "Combat/2H/HumanM@Attack2H03.fbx");
            Attack(lib, a, "l_leap", KI + "Combat/2H/HumanM@Attack2H04.fbx");
            Cast(lib, a, "l_cast", SPC + "MagicAttacks/Ground/HumanM@MagicAttackGround01_L.fbx");
            Cast(lib, a, "k_c_omni", SPC + "MagicAttacks/Omnidirectional/HumanM@MagicAttackOmni01.fbx");
            // run variant c: Sprint01 (longer stride, 5.7 m/s authored) for the forward arc
            foreach (var (k, n) in new[] { ("F", "Forward"), ("FR", "ForwardRight"), ("FL", "ForwardLeft") })
                Loco(lib, "k_sprint_" + k, KI + $"Movement/Sprint/HumanM@Sprint01_{n}.fbx", KI + $"Movement/Sprint/RootMotion/HumanM@Sprint01_{n} [RM].fbx", 5.6f);
            // Step 8. Measured contact frames are starting points for the lane renders.
            Joined(lib, a, "t_shatter", SWD + "Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01C_Neut.fbx", SWD + "Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01C_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "t_leap", SWD + "Attack/LightLeaping01/A_MOD_SWD_Attack_LightLeaping01_Neut.fbx", SWD + "Attack/LightLeaping01/A_MOD_SWD_Attack_LightLeaping01_ReturnToIdle_Neut.fbx");
            Joined(lib, a, "t_flurry_gs", SWD + "Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01B_Neut.fbx", SWD + "Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01B_ReturnToIdle_Neut.fbx");
            Attack(lib, a, "t_kick", KI + "Combat/Unarmed/HumanM@AttackKick01_R.fbx", HumanBodyBones.RightFoot);
            Attack(lib, a, "t_barge", KI + "Combat/Shield/HumanM@AttackShield01.fbx", HumanBodyBones.LeftUpperArm);
            Attack(lib, a, "k_c_bolt", SPC + "MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_R.fbx");
            Cast(lib, a, "k_c_ray_load", SPC + "MagicAttacks/Directional/HumanM@MagicAttackDirect2H01 - Load.fbx");
            Cast(lib, a, "k_c_ray_cast", SPC + "MagicAttacks/Directional/HumanM@MagicAttackDirect2H01 - Cast.fbx");
            Single(lib, a, "s_idle_cast", SPC + "HumanM@CastingIdle01.fbx", true);
            Single(lib, a, "s_idle_pole", KI + "Combat/Polearm/HumanM@CombatIdlePolearm01.fbx", true);
            Attack(lib, a, "t_stomp", KI + "Combat/Unarmed/HumanM@AttackKick02_R.fbx", HumanBodyBones.RightFoot);
            Joined(lib, a, "t_stomp_hop", BL + "InAir/A_MOD_BL_Jump_Idle_Masc.fbx", BL + "InAir/A_MOD_BL_Land_IdleHard_Masc.fbx");
            Attack(lib, a, "t_pommel", SWD + "Block/A_MOD_SWD_Parry_F_PommelStrike_Neut.fbx");
            Attack(lib, a, "t_punch", KI + "Combat/Unarmed/HumanM@AttackPunch01_L.fbx", HumanBodyBones.LeftHand);
            Single(lib, a, "t_cry", KI + "Social/Emotions/HumanM@Angry01.fbx", false);
            Single(lib, a, "t_cry_b", KI + "Social/Emotions/HumanM@Cheer01.fbx", false);
            Joined(lib, a, "t_cry_c", SWD + "Idle/Menacing/A_MOD_SWD_Idle_Menacing01_Enter_Neut.fbx", SWD + "Idle/Menacing/A_MOD_SWD_Idle_Menacing01_Exit_Neut.fbx");
            Attack(lib, a, "t_shove", SWD + "Block/A_MOD_SWD_Parry_F_CounterShove_Neut.fbx");
            RegisterR36(lib, a, true);
        }

        /// Strike + its ReturnToIdle as one clip: the second clip's keys are shifted by the first clip's length,
        /// so an attack is one continuous motion that ends in the idle stance (no held pose, no hard cut).
        static void Joined(Library lib, Animator a, string key, string strikePath, string returnPath, bool persist = true)
        {
            var s = FbxClip(strikePath); var r = FbxClip(returnPath);
            if (!r) report.AppendLine($"MISSING clip {returnPath}");
            if (!s) { report.AppendLine($"MISSING clip {strikePath}"); return; }
            // Synty's strike clips stop at the wind-up / mid-swing and the ReturnToIdle starts at the follow-through:
            // measure the hand's jump between them and open a gap so the swing itself is interpolated, not snapped.
            float len = s.length;
            float jump = r ? HandJump(a, s, r) : 0f;
            float gap = r ? Mathf.Clamp(jump / 7f, 0.05f, 0.16f) : 0f;
            var clip = new AnimationClip { name = key, frameRate = s.frameRate };
            var bindings = AnimationUtility.GetCurveBindings(s);
            var outB = new List<EditorCurveBinding>(); var outC = new List<AnimationCurve>();
            foreach (var b in bindings)
            {
                var c1 = AnimationUtility.GetEditorCurve(s, b);
                var keys = c1.keys.ToList();
                var c2 = r ? AnimationUtility.GetEditorCurve(r, b) : null;
                if (c2 != null && c2.keys.Length > 0)
                {
                    var last = keys[keys.Count - 1]; var first = c2.keys[0];
                    float slope = (first.value - last.value) / gap;
                    last.outTangent = slope; keys[keys.Count - 1] = last;
                    for (int i = 0; i < c2.keys.Length; i++)
                    {
                        var nk = c2.keys[i]; nk.time += len + gap;
                        if (i == 0) nk.inTangent = slope;
                        keys.Add(nk);
                    }
                }
                outB.Add(b); outC.Add(new AnimationCurve(keys.ToArray()));
            }
            AnimationUtility.SetEditorCurves(clip, outB.ToArray(), outC.ToArray());
            var st = AnimationUtility.GetAnimationClipSettings(s);
            st.loopTime = false; st.stopTime = clip.length;
            AnimationUtility.SetAnimationClipSettings(clip, st);
            string path = Gen + "Anim/" + key + ".anim";
            if (persist) { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(clip, path); }
            float hit = HandPeak(a, clip, 0f, len + gap + 0.08f);
            var (sw, isStab) = Travel(a, clip, hit);
            lib.clips.Add(new Library.ClipEntry { key = key, clip = clip, hit = hit, strikeEnd = len + gap, slashRoll = SwingRoll(a, clip, hit), sideways = sw, stab = isStab });
            report.AppendLine($"clip {key}: strike {len:0.000}s + gap {gap:0.000}s (hand jump {jump:0.00} m) + return {(r ? r.length : 0):0.000}s = {clip.length:0.000}s, hit frame {hit:0.000}s, human {clip.humanMotion}, curves {outB.Count}");
        }

        static float HandJump(Animator a, AnimationClip s, AnimationClip r)
        {
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            var g = PlayableGraph.Create("jump"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a);
            var p1 = AnimationClipPlayable.Create(g, s); o.SetSourcePlayable(p1); p1.SetTime(s.length); g.Evaluate(0); var e = hand.position;
            var p2 = AnimationClipPlayable.Create(g, r); o.SetSourcePlayable(p2); p2.SetTime(0); g.Evaluate(0); var b = hand.position;
            g.Destroy();
            return (e - b).magnitude;
        }

        /// A complete attack clip (wind-up, swing, recovery): its hit frame is the peak hand speed, and the swing's roll at
        /// that frame orients the slash effect.
        static void Attack(Library lib, Animator a, string key, string path, HumanBodyBones contact = HumanBodyBones.RightHand)
        {
            var c = FbxClip(path);
            if (!c) { report.AppendLine($"MISSING clip {path}"); return; }
            float hit = HandPeak(a, c, 0.05f, c.length * 0.8f, contact);
            float roll = SwingRoll(a, c, hit);
            var (sw, isStab) = Travel(a, c, hit);
            lib.clips.Add(new Library.ClipEntry { key = key, clip = c, hit = hit, slashRoll = roll, sideways = sw, stab = isStab });
            report.AppendLine($"clip {key}: {c.length:0.000}s, hit frame {hit:0.000}s, swing roll {roll:0}°, {SwingShape(a, c, hit)} <- {Path.GetFileNameWithoutExtension(path)}");
        }

        /// Round 15 (owner: "2nd sword swing the animation is a stab but the effect is a slash"): how the sword hand travels
        /// from 0.18 s before the hit frame to 0.08 s after, in the character's space. A slash sweeps sideways or down; a
        /// stab travels forward.
        static string SwingShape(Animator a, AnimationClip clip, float t)
        {
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            var g = PlayableGraph.Create("shape"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity, first = Vector3.zero, last = Vector3.zero;
            for (int i = 0; i <= 13; i++)
            {
                float tt = Mathf.Clamp(t - 0.18f + i * 0.02f, 0, clip.length);
                p.SetTime(tt); g.Evaluate(0);
                var lp = a.transform.InverseTransformPoint(hand.position);
                min = Vector3.Min(min, lp); max = Vector3.Max(max, lp);
                if (i == 0) first = lp; last = lp;
            }
            g.Destroy();
            var d = last - first; var r = max - min;
            string kind = Mathf.Abs(d.z) > 1.3f * Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) && r.x < 0.45f ? "STAB" : "slash";
            return $"{kind}: hand travel sideways {d.x:+0.00;-0.00} m, up {d.y:+0.00;-0.00} m, forward {d.z:+0.00;-0.00} m (range x {r.x:0.00} y {r.y:0.00} z {r.z:0.00})";
        }

        /// Round 21 (owner: "the champions / elite / warden have the weapons backwards"): a hafted weapon (axe, mace, hammer,
        /// cleaver, staff) gripped on its handle with the head out of the fist. The long axis is found from the mesh (not
        /// assumed to be Y); the head is the widest slice along it; the fist sits `frac` of the way from the butt to the
        /// head, at the centre of the handle's cross-section there.
        /// Round 33 (Core A, owner: "the warden has a weapon but it's attached to the back of his hand" and "some of the sword are
        /// orientate with the part the cut sideways"). Enemies only (the hero's seats are unchanged). On a rig with finger bones
        /// this is Grip. On a rig with none (the Wardens, the Lords, the Regent, the champion, most Cinder bodies) round 21's
        /// forearm grip put the fist 7 cm past the wrist on the bone's axis (inside or on the back of a big hand) and turned the
        /// edge square to the forearm (sideways in the swing). Now the fist is the middle of the hand's own skinned vertices (the
        /// hand bone and its unmapped children: claws, fingers), and the edge runs with the forearm, as the knuckles of a closed
        /// fist do (the blade still leaves the fist forward and up).
        public static string LastEnemyGrip = "";
        public static void EnemyGrip(Animator a, out Vector3 pos, out Quaternion rot)
        {
            Grip(a, out pos, out rot);
            if (!GripFallback) { LastEnemyGrip = "finger grip"; return; }
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand); var fore = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
            if (!hand || !fore) { LastEnemyGrip = "no hand"; return; }
            Vector3 arm = (hand.position - fore.position).normalized;
            Vector3 sum = Vector3.zero; int n = 0; float reach = 0f;
            foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones = smr.bones; if (bones == null || !smr.sharedMesh) continue;
                var mine = new bool[bones.Length]; bool any = false;
                for (int i = 0; i < bones.Length; i++) if (bones[i] && (bones[i] == hand || bones[i].IsChildOf(hand))) mine[i] = any = true;
                if (!any) continue;
                var bw = smr.sharedMesh.boneWeights; if (bw == null || bw.Length == 0) continue;
                var baked = new Mesh(); smr.BakeMesh(baked, true); var vs = baked.vertices;
                var toWorld = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                for (int v = 0; v < vs.Length && v < bw.Length; v++)
                {
                    var w = bw[v]; int dom = w.boneIndex0; float dw = w.weight0;
                    if (w.weight1 > dw) { dom = w.boneIndex1; dw = w.weight1; }
                    if (w.weight2 > dw) { dom = w.boneIndex2; dw = w.weight2; }
                    if (w.weight3 > dw) { dom = w.boneIndex3; }
                    if (dom < 0 || dom >= mine.Length || !mine[dom]) continue;
                    var p = toWorld.MultiplyPoint3x4(vs[v]); sum += p; n++; reach = Mathf.Max(reach, Vector3.Dot(p - hand.position, arm));
                }
                Object.DestroyImmediate(baked);
            }
            Vector3 grip = n >= 12 ? sum / n : hand.position + arm * 0.07f;
            Vector3 blade = Vector3.ProjectOnPlane(a.transform.forward + Vector3.up * 0.3f, arm).normalized;   // out of the fist, forward (as round 21)
            Vector3 edge = Vector3.ProjectOnPlane(arm, blade).normalized;                                     // the edge leads with the knuckles
            pos = hand.InverseTransformPoint(grip);
            rot = Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(edge, blade);
            LastEnemyGrip = n >= 12 ? $"hand-mesh grip ({n} vertices, fist {Vector3.Dot(grip - hand.position, arm):0.00} m past the wrist of {reach:0.00}), edge along the forearm" : "forearm grip (no hand vertices), edge along the forearm";
        }

        /// Round 33: the turn about the blade axis (+Y of the grip frame) that puts a weapon's cutting direction on +Z (the
        /// edge leading). `dir` is that direction in grip space (after the blade-up turn). Small or vertical: no turn.
        static Quaternion EdgeTurn(Vector3 dir)
        {
            var d = new Vector3(dir.x, 0f, dir.z); if (d.sqrMagnitude < 1e-6f) return Quaternion.identity;
            return Quaternion.Euler(0f, Vector3.SignedAngle(d.normalized, Vector3.forward, Vector3.up), 0f);
        }

        /// Round 33 diagnostics: the slice widths SeatHaftedLong measures (GMR33Grips.Weapons).
        public static void HaftProbe(GameObject weapon, System.Text.StringBuilder sb)
        {
            var verts = new List<Vector3>();
            foreach (var mf in weapon.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var m = weapon.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) verts.Add(m.MultiplyPoint3x4(v));
            }
            Vector3 mn = verts.Aggregate(Vector3.positiveInfinity, Vector3.Min), mx = verts.Aggregate(Vector3.negativeInfinity, Vector3.Max);
            sb.AppendLine($"   probe (all meshes): {verts.Count} verts, min {mn:F2} max {mx:F2}");
            const int Bins = 12;
            for (int b = 0; b < Bins; b++)
            {
                float y0 = mn.y + (mx.y - mn.y) * b / Bins, y1 = mn.y + (mx.y - mn.y) * (b + 1) / Bins;
                var s = verts.Where(v => v.y >= y0 && v.y <= y1).ToList(); if (s.Count == 0) continue;
                sb.AppendLine($"     y {y0,6:0.00}..{y1,6:0.00}: n {s.Count,4} x {s.Min(v => v.x),6:0.00}..{s.Max(v => v.x),6:0.00}  z {s.Min(v => v.z),6:0.00}..{s.Max(v => v.z),6:0.00}");
            }
        }

        public static void SeatHaftedLong(Animator a, GameObject weapon, float frac, out Vector3 pos, out Quaternion rot, out string info)
        {
            EnemyGrip(a, out var gp, out var gr);
            pos = gp; rot = gr; info = "no mesh";
            var verts = new List<Vector3>();
            foreach (var mf in weapon.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var m = weapon.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) verts.Add(m.MultiplyPoint3x4(v));
            }
            if (verts.Count == 0) return;
            Vector3 mn = verts.Aggregate(Vector3.positiveInfinity, Vector3.Min), mx = verts.Aggregate(Vector3.negativeInfinity, Vector3.Max), sz = mx - mn;
            Vector3 L = sz.x >= sz.y && sz.x >= sz.z ? Vector3.right : sz.y >= sz.z ? Vector3.up : Vector3.forward;
            float t0 = Vector3.Dot(mn, L), t1 = Vector3.Dot(mx, L);
            Vector3 mid3 = (mn + mx) * 0.5f;
            const int Bins = 48; var width = new float[Bins];
            // round 33: a slice's width is its own extent across the long axis (was: its farthest point from the box's middle,
            // which on an off-centre blade, the Cinder Warden's cleaver, made the handle's butt the "head": he held it by the blade)
            Vector3 B1 = L == Vector3.right ? Vector3.up : Vector3.right, B2 = L == Vector3.forward ? Vector3.up : Vector3.forward;
            var lo1 = Enumerable.Repeat(float.MaxValue, Bins).ToArray(); var hi1 = Enumerable.Repeat(float.MinValue, Bins).ToArray();
            var lo2 = Enumerable.Repeat(float.MaxValue, Bins).ToArray(); var hi2 = Enumerable.Repeat(float.MinValue, Bins).ToArray();
            foreach (var v in verts)
            {
                float t = Vector3.Dot(v, L); int b = Mathf.Clamp((int)((t - t0) / (t1 - t0) * Bins), 0, Bins - 1);
                float a1 = Vector3.Dot(v, B1), a2 = Vector3.Dot(v, B2);
                lo1[b] = Mathf.Min(lo1[b], a1); hi1[b] = Mathf.Max(hi1[b], a1); lo2[b] = Mathf.Min(lo2[b], a2); hi2[b] = Mathf.Max(hi2[b], a2);
            }
            for (int b = 0; b < Bins; b++) width[b] = hi1[b] >= lo1[b] ? Mathf.Max(hi1[b] - lo1[b], hi2[b] - lo2[b]) : 0f;
            // round 33: the head's end is the half that is wider on average (the widest single slice of a cleaver's long blade
            // sat just under the middle and the butt was taken for the head); the head slice is the widest in that half
            float lowAvg = 0f, highAvg = 0f; for (int b = 0; b < Bins; b++) { if (b < Bins / 2) lowAvg += width[b]; else highAvg += width[b]; }
            bool headHigh = highAvg >= lowAvg;
            // Synty props are pivoted at the hand: when one end is clearly farther from the pivot, the head is that end
            // (the cleaver: 0.16 m below the pivot, 0.68 m above; its half-widths were too close to call)
            float dLow = Mathf.Abs(t0), dHigh = Mathf.Abs(t1); string headBy = "wider half";
            if (dHigh > 1.6f * dLow) { headHigh = true; headBy = "far end from the pivot"; } else if (dLow > 1.6f * dHigh) { headHigh = false; headBy = "far end from the pivot"; }
            int head = headHigh ? Bins / 2 : 0; for (int b = headHigh ? Bins / 2 : 0; b < (headHigh ? Bins : Bins / 2); b++) if (width[b] > width[head]) head = b;
            float headT = t0 + (head + 0.5f) / Bins * (t1 - t0);
            Vector3 dir = headHigh ? L : -L;                       // from the butt toward the head
            float butt = headHigh ? t0 : t1;
            float gripT = Mathf.Lerp(butt, headT, frac);
            // the handle's centre at the grip: the mean of the vertices in that slice
            Vector3 c = Vector3.zero; int n = 0; float band = Mathf.Abs(t1 - t0) * 0.04f;
            foreach (var v in verts) if (Mathf.Abs(Vector3.Dot(v, L) - gripT) <= band) { c += v; n++; }
            Vector3 gripLocal = n > 0 ? c / n : L * gripT + (mid3 - L * Vector3.Dot(mid3, L));
            // weapon space -> grip space: the head direction becomes the sword's blade direction (+Y of Grip's frame)
            var q0 = Quaternion.FromToRotation(dir, Vector3.up);
            // round 33: the head's cutting side leads. In the head's slices: the head's centre off the haft (an axe or a cleaver:
            // its blade side), else its wider cross axis; a round head (mace, staff) keeps its turn
            Vector3 hc = Vector3.zero; int hn = 0; var hp = new List<Vector3>(); float hband = Mathf.Abs(t1 - t0) * 0.12f;
            foreach (var v in verts) { float t = Vector3.Dot(v, L); if (Mathf.Abs(t - headT) <= hband) { var perp = (v - mid3) - L * Vector3.Dot(v - mid3, L); hp.Add(perp); } }
            // the haft's line through the grip slice (its centre), so the head's offset is measured from the haft, not the box
            Vector3 haft = gripLocal - L * Vector3.Dot(gripLocal, L) - (mid3 - L * Vector3.Dot(mid3, L));
            foreach (var p in hp) { hc += p - haft; hn++; }
            Quaternion turn = Quaternion.identity; string edgeInfo = "round head: no turn";
            if (hn > 0)
            {
                hc /= hn;
                Vector3 A1 = L == Vector3.right ? Vector3.up : Vector3.right, A2 = L == Vector3.forward ? Vector3.up : Vector3.forward;
                float e1 = hp.Max(p => Vector3.Dot(p, A1)) - hp.Min(p => Vector3.Dot(p, A1)), e2 = hp.Max(p => Vector3.Dot(p, A2)) - hp.Min(p => Vector3.Dot(p, A2));
                Vector3 cut = Vector3.zero;
                if (hc.magnitude > 0.18f * Mathf.Max(e1, e2)) { cut = hc; edgeInfo = $"head off the haft by {hc.magnitude:0.00} m: that side leads"; }
                else if (Mathf.Max(e1, e2) > 1.2f * Mathf.Min(e1, e2)) { cut = e1 >= e2 ? A1 : A2; edgeInfo = $"head {Mathf.Max(e1, e2):0.00} x {Mathf.Min(e1, e2):0.00} m: the wide side leads"; }
                if (cut != Vector3.zero) turn = EdgeTurn(q0 * cut);
            }
            rot = gr * turn * q0;
            pos = gp - rot * gripLocal;
            info = $"{(GripFallback ? LastEnemyGrip + ", " : "")}hafted grip along {(L == Vector3.right ? "X" : L == Vector3.up ? "Y" : "Z")}, length {Mathf.Abs(t1 - t0):0.00} m, head {(headHigh ? "+" : "-")} ({headBy}), fist at {frac:P0} from the butt; {edgeInfo} (turned {Quaternion.Angle(Quaternion.identity, turn):0} deg)";
        }

        /// Round 21: the same measure as SwingShape, as numbers: sideways travel (+ right) and whether it is a stab.
        static (float sideways, bool stab) Travel(Animator a, AnimationClip clip, float t)
        {
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            var g = PlayableGraph.Create("travel"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity, first = Vector3.zero, last = Vector3.zero;
            for (int i = 0; i <= 13; i++)
            {
                float tt = Mathf.Clamp(t - 0.18f + i * 0.02f, 0, clip.length);
                p.SetTime(tt); g.Evaluate(0);
                var lp = a.transform.InverseTransformPoint(hand.position);
                min = Vector3.Min(min, lp); max = Vector3.Max(max, lp);
                if (i == 0) first = lp; last = lp;
            }
            g.Destroy();
            var d = last - first; var r = max - min;
            bool stab = Mathf.Abs(d.z) > 1.3f * Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) && r.x < 0.45f;
            return (d.x, stab);
        }

        /// The direction the sword hand travels at time t, as a roll angle in the plane facing the character's front
        /// (0 = left to right, 90 = upward, -90 = downward chop).
        static float SwingRoll(Animator a, AnimationClip clip, float t)
        {
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            var g = PlayableGraph.Create("roll"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            p.SetTime(Mathf.Max(0, t - 0.03f)); g.Evaluate(0); var p0 = hand.position;
            p.SetTime(Mathf.Min(clip.length, t + 0.03f)); g.Evaluate(0); var p1 = hand.position;
            g.Destroy();
            var v = a.transform.InverseTransformDirection(p1 - p0);
            return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        }

        /// A spell cast with the off hand: its cast frame is the LEFT hand's peak speed (or a fixed time for held poses).
        static void Cast(Library lib, Animator a, string key, string path, float fixedHit = -1f)
        {
            var c = FbxClip(path);
            if (!c) { report.AppendLine($"MISSING clip {path}"); return; }
            float hit = fixedHit > 0 ? fixedHit : HandPeak(a, c, 0.05f, c.length * 0.8f, HumanBodyBones.LeftHand);
            lib.clips.Add(new Library.ClipEntry { key = key, clip = c, hit = hit });
            report.AppendLine($"clip {key}: {c.length:0.000}s loop {c.isLooping}, cast frame {hit:0.000}s (left hand) <- {Path.GetFileNameWithoutExtension(path)}");
        }

        static void Single(Library lib, Animator a, string key, string path, bool loop, bool landing = false, bool persist = true)
        {
            var s = FbxClip(path);
            if (!s) { report.AppendLine($"MISSING clip {path}"); return; }
            AnimationClip clip = s;
            if (s.isLooping != loop)
            {
                clip = Object.Instantiate(s); clip.name = key;
                var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = loop; AnimationUtility.SetAnimationClipSettings(clip, st);
                if (persist) { string p = Gen + "Anim/" + key + ".anim"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(clip, p); }
            }
            float hit = landing ? Landing(a, clip) : -1f;
            lib.clips.Add(new Library.ClipEntry { key = key, clip = clip, hit = hit });
            report.AppendLine($"clip {key}: {clip.length:0.000}s loop {clip.isLooping}{(landing ? $", lands at {hit:0.000}s" : "")}");
        }

        static void Loco(Library lib, string key, string inPlace, string rootMotion, float fallback, bool persist = true)
        {
            var c = FbxClip(inPlace); var rm = FbxClip(rootMotion);
            if (!c) { report.AppendLine($"MISSING clip {inPlace}"); return; }
            float sp = rm ? rm.averageSpeed.magnitude : 0f;
            if (sp < 0.3f) sp = fallback;
            AnimationClip clip = c;
            if (!c.isLooping)
            {
                clip = Object.Instantiate(c); clip.name = key;
                var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, st);
                if (persist) { string p = Gen + "Anim/" + key + ".anim"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(clip, p); }
            }
            lib.clips.Add(new Library.ClipEntry { key = key, clip = clip, naturalSpeed = sp });
            report.AppendLine($"clip {key}: {clip.length:0.000}s natural speed {sp:0.00} m/s (root-motion twin {(rm ? rm.name : "none")})");
        }

        /// The time of the fastest right-hand movement in [from, to]: where the blow lands.
        static float HandPeak(Animator a, AnimationClip clip, float from, float to, HumanBodyBones bone = HumanBodyBones.RightHand)
        {
            var hand = a.GetBoneTransform(bone);
            var g = PlayableGraph.Create("hp"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            float step = 1f / 60f, best = 0, bestT = Mathf.Min(to, clip.length) * 0.8f;
            p.SetTime(from); g.Evaluate(0); Vector3 prev = hand.position;
            for (float t = from + step; t <= Mathf.Min(to, clip.length); t += step)
            {
                p.SetTime(t); g.Evaluate(0);
                float v = (hand.position - prev).magnitude / step; prev = hand.position;
                if (v > best) { best = v; bestT = t; }
            }
            g.Destroy();
            return bestT;
        }

        /// The time the hips stop falling in a death clip: when the body is on the ground.
        static float Landing(Animator a, AnimationClip clip)
        {
            var hips = a.GetBoneTransform(HumanBodyBones.Hips);
            var g = PlayableGraph.Create("land"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip); o.SetSourcePlayable(p);
            var ys = new List<(float t, float y)>();
            for (float t = 0; t <= clip.length + 1e-4f; t += 1f / 60f) { p.SetTime(t); g.Evaluate(0); ys.Add((t, hips.position.y)); }
            g.Destroy();
            float min = ys.Min(x => x.y);
            return ys.First(x => x.y <= min + 0.03f).t;
        }

        // ================================================================== hero

        static void HeroAssets(Library lib)
        {
            // the skeleton: a Sidekick preset with its combined mesh removed
            var src = Load(SK + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab");
            var rig = (GameObject)Object.Instantiate(src);
            rig.name = "GM_HeroRig";
            foreach (var smr in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr.gameObject == rig ? (Object)smr : smr.gameObject);
            var an = rig.GetComponentInChildren<Animator>(true);
            an.runtimeAnimatorController = null; an.applyRootMotion = false;
            string rigPath = Gen + "Prefabs/GM_HeroRig.prefab";
            lib.heroSkeleton = PrefabUtility.SaveAsPrefabAsset(rig, rigPath);
            var bonesAll = rig.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
            report.AppendLine($"hero rig: {bonesAll.Count} transforms, avatar {(an.avatar ? an.avatar.name : "none")}, prop_r {bonesAll.Contains("prop_r")}, root '{rig.transform.GetChild(0).name}'");
            Object.DestroyImmediate(rig);

            // material template: URP Lit, emission on for the hit flash
            lib.heroMaterial = LitMat("hero_template", null, Color.black, false);

            // part lists (Sidekick human species)
            var parts = Directory.GetFiles(PARTS + "Species/Humans", "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToList();
            List<GameObject> ByCode(string code) => parts.Where(p => HeroBody.Code(Path.GetFileName(p)) == code).Select(Load).Where(g => g).ToList();
            lib.baseParts.Clear();
            foreach (var code in new[] { "TORS", "AUPL", "AUPR", "ALWL", "ALWR", "HNDL", "HNDR", "HIPS", "LEGL", "LEGR", "FOTL", "FOTR", "TONG" })
            {
                var g = ByCode(code).FirstOrDefault();
                if (g) lib.baseParts.Add(new Library.Part { key = code, fbx = g });
            }
            lib.heads = ByCode("HEAD"); lib.hairs = ByCode("HAIR"); lib.beards = ByCode("FCHR");
            lib.browsL = ByCode("EBRL"); lib.browsR = ByCode("EBRR"); lib.noses = ByCode("NOSE");
            lib.earsL = ByCode("EARL"); lib.earsR = ByCode("EARR"); lib.eyesL = ByCode("EYEL"); lib.eyesR = ByCode("EYER"); lib.teeth = ByCode("TETH");
            report.AppendLine($"hero parts: base {lib.baseParts.Count}, heads {lib.heads.Count}, hairs {lib.hairs.Count}, beards {lib.beards.Count}, brows {lib.browsL.Count}, noses {lib.noses.Count}, ears {lib.earsL.Count}");

            // the colour map and which cells are skin and hair
            lib.humanColorMap = ReadableCopy(AssetDatabase.LoadAssetAtPath<Texture2D>(SK + "HumanSpecies/HumanSpecies_01/Textures/T_HumanSpecies_01ColorMap.png"), "hero_human_colormap");
            var px = lib.humanColorMap.GetPixels();
            Vector2Int Dominant(GameObject g) => Cells(g).OrderByDescending(k => k.Value).First().Key;
            var head = lib.heads.FirstOrDefault();
            var skinRefCell = head ? Dominant(head) : new Vector2Int(0, 0);
            Color skinRef = px[skinRefCell.y * 32 + skinRefCell.x];
            var bodyCells = new HashSet<Vector2Int>();
            foreach (var g in lib.baseParts.Select(p => p.fbx).Concat(lib.heads).Concat(lib.noses).Concat(lib.earsL)) foreach (var c in Cells(g).Keys) bodyCells.Add(c);
            lib.skinCells = new List<Vector2Int> { skinRefCell };
            foreach (var c in bodyCells) if (c != skinRefCell && ColDist(px[c.y * 32 + c.x], skinRef) < 0.16f) lib.skinCells.Add(c);
            var hairSet = new HashSet<Vector2Int>();
            foreach (var g in lib.hairs.Concat(lib.beards).Concat(lib.browsL)) foreach (var c in Cells(g).Keys) if (!lib.skinCells.Contains(c)) hairSet.Add(c);
            lib.hairCells = hairSet.ToList();
            report.AppendLine($"colour cells: skin ref {skinRefCell} #{ColorUtility.ToHtmlStringRGB(skinRef)}, skin {lib.skinCells.Count} [{string.Join(" ", lib.skinCells)}], hair {lib.hairCells.Count} [{string.Join(" ", lib.hairCells.Select(c => c + "#" + ColorUtility.ToHtmlStringRGB(px[c.y * 32 + c.x])))}]");

            Clothes(lib);

            // gear from the Fantasy Knights presets
            lib.gear.Clear();
            AddGear(lib, 1, "Squire's", new[] { "Kettle Helm", "Mail Shirt", "Vambraces", "Greaves" });
            AddGear(lib, 4, "Harrow", new[] { "Barbute", "Brigandine", "Gauntlets", "Cuisses" });

            // weapons
            lib.sword = Load(HeroSwordPath) ?? HeroSword();
            if (lib.sword) FixWeaponMaterials(lib.sword);
            lib.enemySword = Load(DF + "Weapons/SM_Wep_Sword_02.prefab");
            var probe = (GameObject)Object.Instantiate(Load(SK + "HumanSpecies/HumanSpecies_01/HumanSpecies_01.prefab"));
            var pa = probe.GetComponentInChildren<Animator>();
            SeatSword(pa, lib.sword, out lib.swordGripPos, out var gq, out var sinfo); lib.swordGripEuler = gq.eulerAngles;
            report.AppendLine("hero sword " + HeroSwordPath + ": " + sinfo);
            Object.DestroyImmediate(probe);
            report.AppendLine($"sword grip (in the right-hand bone): pos {lib.swordGripPos} euler {lib.swordGripEuler}");
            report.AppendLine($"sword {(lib.sword ? AssetDatabase.GetAssetPath(lib.sword) : "MISSING")}, enemy sword {(lib.enemySword ? lib.enemySword.name : "MISSING")}");
        }

        /// The plain starting sword: the mesh of Synty's Sword Combat sample sword (the one its clips are authored with),
        /// re-materialed in URP Lit steel (its own material uses the built-in Standard shader).
        static GameObject HeroSword()
        {
            var src = Load("Assets/Synty/AnimationSwordCombat/Samples/Prefabs/Wep_Sword_01.prefab");
            if (!src) return Load(DF + "Weapons/SM_Wep_Sword_02.prefab");
            var go = (GameObject)Object.Instantiate(src);
            go.name = "GM_HeroSword";
            var steel = LitMat("hero_sword_steel", null, Color.black, false, 0.6f);
            steel.SetColor("_BaseColor", new Color(0.62f, 0.6f, 0.58f)); steel.SetFloat("_Metallic", 0.75f); EditorUtility.SetDirty(steel);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var arr = r.sharedMaterials; for (int i = 0; i < arr.Length; i++) arr[i] = steel; r.sharedMaterials = arr; }
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Gen + "Prefabs/GM_HeroSword.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------ plain clothes (owner, 2026-11-17)

        /// The plainest cloth pieces in the bought Sidekick packs, chosen from docs/shots/core_preview/clothes_candidates.png.
        /// The hero's plain starting sword (owner 2026-11-17: needs a visible grip and guard; not a king's blade).
        public static string HeroSwordPath = "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_03.prefab";   // plain straight steel blade, small guard, leather grip (grip_swords.png #12)

        public static string ClothPack = "FantasySorcerers";
        /// Chosen from clothes_candidates.png and clothes_legs.png (2026-11-17): the Sorcerers' laced shirt and sleeves (06),
        /// the Knights' cloth breeches (hips 05, no armour), the Sorcerers' plain lower legs (06) and shoes (01).
        /// Every cloth cell is recoloured to plain muted cloth, so none of it reads as a Synty outfit.
        public static readonly string[] ClothParts =
        {
            "SK_FANT_SORC_06_10TORS_HU01", "SK_FANT_SORC_06_11AUPL_HU01", "SK_FANT_SORC_06_12AUPR_HU01", "SK_FANT_SORC_06_13ALWL_HU01", "SK_FANT_SORC_06_14ALWR_HU01",
            "SK_FANT_KNGT_05_17HIPS_HU01", "SK_FANT_SORC_06_18LEGL_HU01", "SK_FANT_SORC_06_19LEGR_HU01", "SK_FANT_SORC_01_20FOTL_HU01", "SK_FANT_SORC_01_21FOTR_HU01",
        };
        static readonly Color Tunic = new(0.46f, 0.30f, 0.22f), Trousers = new(0.27f, 0.21f, 0.16f), Leather = new(0.20f, 0.13f, 0.09f);

        static void Clothes(Library lib)
        {
            lib.clothes.Clear();
            if (ClothParts.Length == 0) { report.AppendLine("clothes: none chosen"); return; }
            var src = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SK}{ClothPack}/{ClothPack}_01/Textures/T_{ClothPack}_01ColorMap.png");
            var tex = ReadableCopy(src, "hero_clothes_colormap");
            var px = tex.GetPixels();
            var lines = new List<string>();
            foreach (var n in ClothParts)
            {
                string folder = n.Contains("_SORC_") ? "FantasySorcerers" : n.Contains("_KNGT_") ? "FantasyKnights" : "FantasySkeletons";
                var fbx = Load($"{PARTS}Outfits/{folder}/{n}.fbx");
                if (!fbx) { report.AppendLine("MISSING cloth " + n); continue; }
                string code = HeroBody.Code(n);
                lib.clothes.Add(new Library.Part { key = code, fbx = fbx });
                Color want = code is "TORS" or "AUPL" or "AUPR" or "ALWL" or "ALWR" ? Tunic : code is "HIPS" or "LEGL" or "LEGR" ? Trousers : Leather;
                var cells = Cells(fbx).Where(k => !lib.skinCells.Contains(k.Key)).OrderByDescending(k => k.Value).ToList();
                if (cells.Count == 0) continue;
                var dom = cells[0].Key; float domLum = Mathf.Max(0.05f, px[dom.y * 32 + dom.x].grayscale);
                foreach (var c in cells)
                {
                    int i = c.Key.y * 32 + c.Key.x;
                    float k = Mathf.Clamp(px[i].grayscale / domLum, 0.55f, 1.5f);
                    px[i] = new Color(want.r * k, want.g * k, want.b * k, 1f);
                }
                lines.Add($"{n} ({code}): {cells.Count} cells -> {ColorUtility.ToHtmlStringRGB(want)}");
            }
            tex.SetPixels(px); tex.Apply(false);
            EditorUtility.SetDirty(tex);
            lib.clothColorMap = tex;
            report.AppendLine("clothes: " + string.Join("; ", lines));
        }

        static void AddGear(Library lib, int knight, string prefix, string[] names)
        {
            string skPath = $"{SK}FantasyKnights/FantasyKnights_0{knight}/FantasyKnights_0{knight}.sk";
            if (!File.Exists(skPath)) { report.AppendLine("MISSING " + skPath); return; }
            var partNames = File.ReadAllLines(skPath).Where(l => l.Trim().StartsWith("- Name: SK_")).Select(l => l.Trim().Substring(8).Trim()).ToList();
            var tex = ReadableCopy(AssetDatabase.LoadAssetAtPath<Texture2D>($"{SK}FantasyKnights/FantasyKnights_0{knight}/Textures/T_FantasyKnights_0{knight}ColorMap.png"), $"gear_knight{knight}_colormap");
            var slots = new (HeroBody.Slot slot, string[] codes)[]
            {
                (HeroBody.Slot.Helm, new[] { "AHED" }),
                (HeroBody.Slot.Chest, new[] { "TORS", "ASHL", "ASHR", "ABAC" }),
                (HeroBody.Slot.Arms, new[] { "AUPL", "AUPR", "ALWL", "ALWR", "HNDL", "HNDR", "AEBL", "AEBR" }),
                (HeroBody.Slot.Legs, new[] { "HIPS", "LEGL", "LEGR", "FOTL", "FOTR", "AKNL", "AKNR", "AHPF", "AHPB", "AHPL", "AHPR" }),
            };
            for (int i = 0; i < slots.Length; i++)
            {
                var g = new Library.Gear { id = $"knight{knight}_{slots[i].slot.ToString().ToLowerInvariant()}", name = prefix + " " + names[i], slot = slots[i].slot, colorMap = tex };
                foreach (var n in partNames)
                {
                    if (!n.Contains("_KNGT_") && !n.Contains("_FANT_")) continue;
                    if (!slots[i].codes.Contains(HeroBody.Code(n))) continue;
                    var fbx = Load(PARTS + "Outfits/FantasyKnights/" + n + ".fbx");
                    if (fbx) g.parts.Add(fbx);
                }
                if (g.parts.Count > 0) lib.gear.Add(g);
                report.AppendLine($"gear {g.id} '{g.name}': {string.Join(", ", g.parts.Select(p => p.name))}");
            }
        }

        static Dictionary<Vector2Int, int> Cells(GameObject fbx)
        {
            var hist = new Dictionary<Vector2Int, int>();
            var smr = fbx ? fbx.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (!smr || !smr.sharedMesh) return hist;
            var m = smr.sharedMesh; var uv = m.uv; var tris = m.triangles;
            for (int i = 0; i < tris.Length; i += 3)
            {
                var c = (uv[tris[i]] + uv[tris[i + 1]] + uv[tris[i + 2]]) / 3f;
                var cell = new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(c.x * 32), 0, 31), Mathf.Clamp(Mathf.FloorToInt(c.y * 32), 0, 31));
                hist[cell] = hist.TryGetValue(cell, out var n) ? n + 1 : 1;
            }
            return hist;
        }

        static float ColDist(Color a, Color b) => Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b));

        /// A readable, point-filtered copy of a texture saved as an asset (works on non-readable imports).
        public static Texture2D ReadableCopy(Texture2D src, string name)
        {
            if (!src) { report.AppendLine("MISSING texture for " + name); return null; }
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); t.Apply(false, false);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            string path = Gen + "Textures/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(t, path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ================================================================== materials

        static readonly Dictionary<string, Material> matCache = new();

        public static Material LitMat(string name, Texture tex, Color emission, bool transparent, float smooth = 0.2f)
        {
            string path = Gen + "Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool fresh = !m;
            if (fresh) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = name;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (transparent)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// The colour texture a Synty material uses, read from its saved slots (works when its shader is missing).
        /// Round 30: an emissive map as white-on-black (the brightest channel), so a tint colour sets the glow's hue (the Dark
        /// Fortress map holds red runes that stayed red under a violet tint). Written once into Generated/Textures.
        static Texture GreyEmissive(string src, string dst)
        {
            var have = AssetDatabase.LoadAssetAtPath<Texture>(dst); if (have) return have;
            var t = AssetDatabase.LoadAssetAtPath<Texture>(src); if (!t) return null;
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
            var r = new Texture2D(t.width, t.height, TextureFormat.RGB24, false); r.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); r.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = r.GetPixels(); for (int i = 0; i < px.Length; i++) { float v = Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b)); px[i] = new Color(v, v, v); }
            r.SetPixels(px); r.Apply();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dst));
            System.IO.File.WriteAllBytes(dst, r.EncodeToPNG()); Object.DestroyImmediate(r);
            AssetDatabase.ImportAsset(dst);
            return AssetDatabase.LoadAssetAtPath<Texture>(dst);
        }

        public static Texture SourceTexture(Material src)
        {
            if (!src) return null;
            var saved = new Dictionary<string, Texture>();
            var tenvs = new SerializedObject(src).FindProperty("m_SavedProperties.m_TexEnvs");
            for (int k = 0; tenvs != null && k < tenvs.arraySize; k++)
            {
                var e = tenvs.GetArrayElementAtIndex(k);
                var t = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                if (t) saved[e.FindPropertyRelative("first").stringValue] = t;
            }
            foreach (var prop in new[] { "_ColorMap", "_Albedo_Map", "_BaseMap", "_MainTex", "_Albedo", "_Texture" })
                if (saved.TryGetValue(prop, out var t2)) return t2;
            return saved.Values.FirstOrDefault();
        }

        static void FixWeaponMaterials(GameObject weaponPrefab)
        {
            foreach (var r in weaponPrefab.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    report.AppendLine($"  weapon material {m?.name} shader {m?.shader?.name} supported {m?.shader?.isSupported}");
        }

        // ================================================================== enemy models

        static void Models(Library lib)
        {
            lib.models.Clear();
            var walk = lib.clips.Find(c => c.key == "e_walk")?.clip;
            var list = new List<(string key, string path, bool sword)>();
            for (int i = 1; i <= 5; i++) list.Add(($"SkeletonSpecies_0{i}", $"{SK}SkeletonSpecies/SkeletonSpecies_0{i}/SkeletonSpecies_0{i}.prefab", true));
            for (int i = 2; i <= 5; i++) list.Add(($"FantasySkeletons_0{i}", $"{SK}FantasySkeletons/FantasySkeletons_0{i}/FantasySkeletons_0{i}.prefab", true));
            list.Add(("Necromancer", DF + "Characters/SM_Chr_Necromancer_01.prefab", false));
            list.Add(("Wraith", DF + "Characters/SM_Chr_Wraith_01.prefab", false));
            list.Add(("Colossus", DF + "Characters/SM_Chr_Colossus_01.prefab", false));
            list.Add(("Behemoth", DF + "Characters/SM_Chr_Behemoth_01.prefab", false));
            // round 9: the Lord of Cold Harrow: Dungeon Realms' undead knight (bone-and-brass plate, skull crest), a great sword
            list.Add(("Lord", "Assets/Synty/PolygonDungeonRealms/Prefabs/Characters/Chr_Undead_Knight_01.prefab", false));
            // round 12: two more lords on the same kit: the antler-crowned dark lord (Hex, Iron), the horned ancient warrior (Blood, Ash)
            list.Add(("LordHex", "Assets/Synty/PolygonDarkFantasy/Prefabs/Characters/SM_Chr_DarkLord_Male_01.prefab", false));
            list.Add(("LordBlood", "Assets/Synty/PolygonFantasyRivals/Prefabs/Characters/SM_Chr_AncientWarrior_01.prefab", false));
            // round 17 (owner): the skeleton archer: a Sidekick skeleton; BuildModel seats Synty's recurve bow on its left hand
            list.Add(("SkeletonArcher", $"{SK}FantasySkeletons/FantasySkeletons_03/FantasySkeletons_03.prefab", false));
            // round 15: World's Cinder Host demons (World/Enemies, humanoid avatars, recoloured): unarmed, on the same enemy clips
            foreach (var ch in new[] { "CH_Thrall_A", "CH_Thrall_B", "CH_Gargoyle", "CH_Fiend", "CH_Witch", "CH_Captain", "CH_Tyrant" })
                list.Add((ch, $"Assets/Gravemarch/World/Enemies/{ch}.prefab", false));
            // round 21 (owner: "all the melee enemy types in undead have the same sword.. let's not do that"): each Pale Court
            // body its own owned Synty weapon, none of them a hero gear look. Plain skeletons: Dungeon Realms' short sword
            // (Sword_Small_01); armoured skeletons: its arming sword (Sword_Medium_02). (Runners carry a knife; captain, Warden and champion below.)
            // (first try: Dark Fantasy Sword_01 and Dark Fortress Sword_01 read as greatswords in a skeleton's hand: 1.5 m blades)
            var plainSword = Load("Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_01.prefab");
            var armouredSword = Load("Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_02.prefab");
            foreach (var (key, path, sword) in list)
            {
                var lordSword = Load("Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_01.prefab");
                var own = key.StartsWith("SkeletonSpecies") ? plainSword : key.StartsWith("FantasySkeletons") ? armouredSword : null;
                var m = BuildModel(key, path, key.StartsWith("Lord") ? lordSword : sword ? (own ? own : lib.enemySword) : null, walk);
                if (m != null) lib.models.Add(m);
            }
            // round 18 (brief r18_enemies B, D): runners, the Wardens, and dressed specials, all owned Synty bodies and props
            foreach (var d in Dressed)
            {
                weaponScaleNext = d.weaponScale;
                var m = BuildModel(d.key, d.body, d.weapon != null ? Load(d.weapon) : null, walk, d.extras);
                weaponScaleNext = 1f;
                if (m != null) lib.models.Add(m);
            }
        }

        // ================================================================== round 18: dressed specials

        /// A prop seated on a bone: placed in the model's root space (T-pose, facing +Z) relative to the bone, then parented
        /// to it, so pivots of packs from other rigs do not matter. pos is metres from the bone, euler in root space.
        public struct Extra { public string path; public HumanBodyBones bone; public Vector3 pos, euler; public float scale; }
        static Extra X(string path, HumanBodyBones bone, Vector3 pos, Vector3 euler, float scale) => new Extra { path = path, bone = bone, pos = pos, euler = euler, scale = scale };
        class Dress { public string key, body, weapon; public Extra[] extras; public float weaponScale = 1f; }
        const string DFa = "Assets/Synty/PolygonDarkFantasy/Prefabs/", DRm = "Assets/Synty/PolygonDungeonRealms/Prefabs/", CHe = "Assets/Gravemarch/World/Enemies/";
        static readonly Dress[] Dressed =
        {
            // Pale Court
            // round 21: the runner carries a long knife; the captain a war axe (was DF Axe_02, the hero's Headsman's Axe look)
            // round 30 (owner: "make the sword that the pale boss is having more epic"): the Pale Regent, the Colossus body with
            // Dark Fortress's winged-guard greatsword (blue-violet edged, skull at the cross; no hero gear look), held two-handed
            new Dress { key = "PaleRegent", body = DF + "Characters/SM_Chr_Colossus_01.prefab", weapon = DF + "Weapons/SM_Wep_Sword_01.prefab", weaponScale = 1.15f },
            new Dress { key = "PaleRunner", body = DFa + "Characters/SM_Chr_Skeleton_Flesh_01.prefab", weapon = DRm + "Weapons/SM_Wep_Knife_Large_01.prefab" },
            new Dress { key = "BoneCaptain", body = SK + "FantasySkeletons/FantasySkeletons_02/FantasySkeletons_02.prefab", weapon = DRm + "Weapons/SM_Wep_Axe_Small_02.prefab",   // (round 18: the brief's halberd sat sideways on the one-hand grip)
               
                extras = new[] { X(DFa + "Props/SM_Prop_Flag_Dark_Damaged_01.prefab", HumanBodyBones.Chest, new Vector3(0.05f, -0.45f, -0.22f), new Vector3(0, 180, 0), 0.2f) } },
            new Dress { key = "NecromancerStaff", body = DF + "Characters/SM_Chr_Necromancer_01.prefab", weapon = DF + "Weapons/SM_Wep_Staff_02.prefab", weaponScale = 0.5f },   // (the brief's staff sat sideways and oversized: left out; scale and marker carry it)
            new Dress { key = "PaleWarden", body = DF + "Characters/SM_Chr_Knight_01.prefab", weapon = DRm + "Weapons/SM_Wep_Mace_Large_02.prefab" },   // round 21: was DF Mace_02, the hero's Ossuary Mace look   // the knight's own closed helm (Helmet_08)
            new Dress { key = "PaleChampion", body = DFa + "Characters/SM_Chr_Skeleton_HeavyArmor_01.prefab", weapon = DRm + "Weapons/SM_Wep_Axe_Large_03.prefab",
                extras = new[] { X(DFa + "Props/SM_Prop_Flag_Dark_01.prefab", HumanBodyBones.Chest, new Vector3(-0.2f, -0.5f, -0.24f), new Vector3(0, 180, -8), 0.18f),
                                 X(DFa + "Props/SM_Prop_Flag_Dark_01.prefab", HumanBodyBones.Chest, new Vector3(0.2f, -0.5f, -0.24f), new Vector3(0, 180, 8), 0.18f) } },
            // Cinder Host
            new Dress { key = "EmberCaptain", body = CHe + "CH_Captain.prefab", weapon = DRm + "Weapons/SM_Wep_Mace_Large_01.prefab",
                extras = new[] { X(DFa + "Props/SM_Prop_Flag_Witch_Damaged_01.prefab", HumanBodyBones.Chest, new Vector3(0.05f, -0.45f, -0.25f), new Vector3(0, 180, 0), 0.2f) } },
            new Dress { key = "AshWitch", body = CHe + "CH_Witch.prefab", weapon = DFa + "Weapons/SM_Wep_Staff_01.prefab", weaponScale = 0.5f,   // (staff left out, as the necromancer's)
               
                extras = new[] { X(DFa + "Characters/Attachments/SM_Chr_Attach_Witch_Crown_01.prefab", HumanBodyBones.Head, Vector3.zero, Vector3.zero, -1f) } },
            new Dress { key = "CinderWarden", body = CHe + "CH_Gargoyle.prefab", weapon = DFa + "Weapons/SM_Wep_Cleaver_01.prefab" },   // (the scythe sat sideways: a cleaver)
            new Dress { key = "CinderTyrant", body = CHe + "CH_Tyrant.prefab", weapon = DRm + "Weapons/SM_Wep_Axe_Large_05.prefab",
                extras = new[] { X(DF + "Characters/Chr_Attach/SM_Chr_Attach_Crown_03.prefab", HumanBodyBones.Head, Vector3.zero, Vector3.zero, -1f) } },
            new Dress { key = "CH_Runner", body = CHe + "CH_Runner.prefab" },
            // Round 35. R35Looks builds the clothed sources and the hafted weapon aliases.
            new Dress { key = "GraveGuard", body = CHe + "GraveGuard.prefab", weapon = CHe + "R35_Mace_Guard.prefab", weaponScale = 0.92f },
            new Dress { key = "TombBearer", body = CHe + "TombBearer.prefab", weapon = CHe + "R35_Hammer_Tomb.prefab", weaponScale = 0.82f },
            new Dress { key = "CH_Golem", body = CHe + "CH_Golem.prefab" },
            new Dress { key = "CinderLegionary", body = CHe + "CinderLegionary.prefab", weapon = R35Looks.LegionaryWeapon, weaponScale = 0.88f },
            new Dress { key = "SkeletonArcherRanger", body = CHe + "SkeletonArcherRanger.prefab" },
            new Dress { key = "CinderHurler", body = CHe + "CinderHurler.prefab" },
        };

        static void SeatExtras(Animator a, Transform root, Extra[] extras, string key)
        {
            if (extras == null) return;
            foreach (var x in extras)
            {
                var src = Load(x.path); var bone = a.GetBoneTransform(x.bone);
                if (!src || !bone) { report.AppendLine($"model {key}: extra MISSING {x.path} on {x.bone}"); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                if (x.scale < 0f)
                {
                    // an attachment authored for this rig (Synty Chr_Attach on a Synty body): straight on the bone
                    go.transform.SetParent(bone, false); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                }
                else
                {
                    go.transform.SetParent(root, false);
                    go.transform.position = bone.position + root.rotation * x.pos;
                    go.transform.rotation = root.rotation * Quaternion.Euler(x.euler);
                    go.transform.localScale = Vector3.one * x.scale;
                    go.transform.SetParent(bone, true);
                }
                go.name = "GM_Extra_" + src.name;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var arr = r.sharedMaterials;
                    for (int k = 0; k < arr.Length; k++) { var t = SourceTexture(arr[k]); arr[k] = LitMat("enemy_extra" + (t ? "_" + t.name : ""), t, Color.black, false, 0.25f); }
                    r.sharedMaterials = arr; r.shadowCastingMode = ShadowCastingMode.Off;
                }
                report.AppendLine($"model {key}: extra {src.name} on {x.bone}");
            }
        }

        /// Round 31 (owner note 2): Synty's character prefabs carry static attachments (the Colossus' SM_Chr_Attach_Helmet_04
        /// on the head bone) as plain MeshRenderers. BuildModel only re-materialed skinned meshes, so the helmet kept Synty's
        /// character material (wrong colours on URP, no self-light, no hit flash, no fade). Each is turned into a one-bone
        /// skinned mesh on its parent bone, so it is part of the body set everywhere (normal, tell, flash, frost, fade).
        public static readonly List<string> SkinnedAttachments = new();
        static void SkinAttachments(GameObject model, string key)
        {
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true).ToList())
            {
                var mf = mr.GetComponent<MeshFilter>(); var bone = mr.transform.parent;
                if (!mf || !mf.sharedMesh || !bone) continue;
                var go = mr.gameObject; var mats = mr.sharedMaterials; var src = mf.sharedMesh;
                var mesh = Object.Instantiate(src); mesh.name = "attach_" + key + "_" + go.name;
                var bw = new BoneWeight[mesh.vertexCount]; for (int i = 0; i < bw.Length; i++) { bw[i].boneIndex0 = 0; bw[i].weight0 = 1f; }
                mesh.boneWeights = bw;
                Matrix4x4 toBone = bone.worldToLocalMatrix * go.transform.localToWorldMatrix;
                mesh.bindposes = new[] { toBone };
                string dir = Gen + "Meshes"; if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Gen.TrimEnd('/'), "Meshes");
                string mp = dir + "/" + mesh.name + ".asset";
                var old = AssetDatabase.LoadAssetAtPath<Mesh>(mp); if (old) AssetDatabase.DeleteAsset(mp);
                AssetDatabase.CreateAsset(mesh, mp);
                Object.DestroyImmediate(mr); Object.DestroyImmediate(mf);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh; smr.bones = new[] { bone }; smr.rootBone = bone; smr.sharedMaterials = mats;
                var b = mesh.bounds; var lb = new Bounds(toBone.MultiplyPoint3x4(b.center), Vector3.zero);
                for (int c = 0; c < 8; c++) lb.Encapsulate(toBone.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1))));
                lb.Expand(0.1f); smr.localBounds = lb;
                SkinnedAttachments.Add($"{key}: {go.name} on {bone.name}");
                report.AppendLine($"model {key}: attachment {go.name} skinned to {bone.name}");
            }
        }

        static float weaponScaleNext = 1f;   // round 18: staffs as short sceptres (the one-hand grip holds them like a sword)
        static Library.Model BuildModel(string key, string path, GameObject weapon, AnimationClip walk, Extra[] extras = null)
        {
            var src = Load(path);
            if (!src) { report.AppendLine("MISSING model " + path); return null; }
            var root = new GameObject("GM_" + key);
            var model = (GameObject)Object.Instantiate(src, root.transform);
            model.name = "model";
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            var a = model.GetComponentInChildren<Animator>(true);
            if (!a) a = model.AddComponent<Animator>();
            a.enabled = true;
            a.runtimeAnimatorController = null; a.applyRootMotion = false;
            if (!a.avatar || !a.avatar.isHuman)
            {
                var smr0 = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                string fbx = smr0 && smr0.sharedMesh ? AssetDatabase.GetAssetPath(smr0.sharedMesh) : null;
                var av = fbx != null ? AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault(x => x.isHuman) : null;
                if (av) a.avatar = av;
            }
            if (!a.avatar || !a.avatar.isHuman) { report.AppendLine($"model {key}: NO HUMANOID AVATAR"); Object.DestroyImmediate(root); return null; }

            // materials: one URP Lit set per model (normal, tell glow, hit flash, fade)
            // Synty prefabs can hold switched-off alternates (the Colossus prefab carries the Behemoth mesh): drop them
            foreach (var r in model.GetComponentsInChildren<Renderer>(true).ToList())
                if (r && (!r.enabled || !r.gameObject.activeInHierarchy)) Object.DestroyImmediate(r.gameObject);
            SkinAttachments(model, key);   // round 31: helmets and other bone-attached meshes join the body's material set
            var rends = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToList();
            var texes = rends.SelectMany(r => r.sharedMaterials).Where(x => x).Select(SourceTexture).Where(t => t).Distinct().ToList();
            if (texes.Count == 0) texes.Add(null);
            var mm = new Library.Model { key = key };
            for (int ti = 0; ti < texes.Count; ti++)
            {
                string sfx = ti == 0 ? "" : "_" + ti;
                // round 30 (lead/VFX: the Regent read mint green under the grave braziers): a faint ivory self-light on his body so he
                // reads as a pale bone-and-steel king on the Pale Keep, whatever coloured light falls on him
                // round 31 (owner note 2: "an odd glow on his body but not on his head"): the flat 0.05 self-light sat on the body
                // only (the helmet kept its Synty material) and lifted the body's colours as a grey film. Now the helmet is part
                // of the body set, and the self-light is the texture's own colour (emission map = the base map, x0.07), so
                // every part reads as one material and keeps its colours under the green braziers.
                var nm = LitMat($"enemy_{key}{sfx}", texes[ti], key == "PaleRegent" ? new Color(0.07f, 0.07f, 0.07f) : Color.black, false);
                nm.SetTexture("_EmissionMap", key == "PaleRegent" ? texes[ti] : null); EditorUtility.SetDirty(nm);
                mm.normals.Add(nm);
                mm.tells.Add(LitMat($"enemy_{key}{sfx}_tell", texes[ti], new Color(1.6f, 0.38f, 0.06f), false));
                // round 6: the hit flash is a short, low, cold blue-white (the old 0.75/0.72/0.68 read yellow under torchlight)
                // round 18 (owner: "skeletons flashing or untextured"): the round-6 flash added a flat cold colour that, under the
                // dark battle light, drowned the texture and showed as a bare white body on every hit. Now the emission is the
                // body's own texture tinted cold: the body brightens for 0.06 s and keeps every detail.
                var fl = LitMat($"enemy_{key}{sfx}_flash", texes[ti], new Color(0.62f, 0.72f, 0.95f), false);
                fl.SetTexture("_EmissionMap", texes[ti]); EditorUtility.SetDirty(fl);
                mm.flashes.Add(fl);
                // frozen or chilled: an ice-blue frosted body
                var fm = LitMat($"enemy_{key}{sfx}_frost", texes[ti], new Color(0.16f, 0.42f, 0.72f), false, 0.4f);
                fm.SetColor("_BaseColor", new Color(0.82f, 0.94f, 1f)); EditorUtility.SetDirty(fm);
                mm.frosts.Add(fm);
                mm.fades.Add(LitMat($"enemy_{key}{sfx}_fade", texes[ti], Color.black, true));
            }
            mm.normal = mm.normals[0]; mm.tell = mm.tells[0]; mm.flash = mm.flashes[0]; mm.fade = mm.fades[0]; mm.frost = mm.frosts[0];
            mm.smrSet = new int[rends.Count];
            for (int i = 0; i < rends.Count; i++)
            {
                var r = rends[i];
                var t0 = r.sharedMaterials.Where(x => x).Select(SourceTexture).FirstOrDefault(t => t);
                int set = Mathf.Max(0, texes.IndexOf(t0));
                mm.smrSet[i] = set;
                var arr = r.sharedMaterials; for (int k = 0; k < arr.Length; k++) arr[k] = mm.normals[set]; r.sharedMaterials = arr;
                r.shadowCastingMode = ShadowCastingMode.On;
            }

            // facing: play the walk clip, measure where the toes point in the root's space, and turn the model so it is +Z
            float yaw = MeasureYaw(a, root.transform, walk);
            model.transform.localRotation = Quaternion.Euler(0, -yaw, 0);
            float after = MeasureYaw(a, root.transform, walk);

            // weapon in the right hand (the Sidekick prop bone when there is one)
            if (weapon)
            {
                var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
                var w = (GameObject)PrefabUtility.InstantiatePrefab(weapon);
                w.transform.SetParent(hand, false);
                // round 21 (owner: "the champions / elite / warden have the weapons backwards"): SeatSword grips beside the
                // widest slice, which on an axe, mace or cleaver is the head, so the haft pointed forward out of the fist. Hafted
                // weapons are seated as the hero's are (GMGearLooksBuild.SeatHafted: grip near the butt, head out).
                string wn = weapon.name;
                bool staff = wn.Contains("_Staff");
                bool hafted = staff || new[] { "Axe", "Mace", "Hammer", "Cleaver", "Club", "PickAxe" }.Any(h => wn.Contains("_" + h));
                Vector3 gp; Quaternion gr; string sinfo = "sword grip";
                // round 21: measured on the mesh along its LONG axis (some packs model along Z or X, where the hero's
                // SeatHafted, which assumes Y, put the fist at the head: the Warden's mace was held by its spiked ball)
                if (hafted) SeatHaftedLong(a, weapon, staff ? 0.4f : 0.22f, out gp, out gr, out sinfo);
                else SeatEnemySword(a, weapon, out gp, out gr, out sinfo);
                report.AppendLine($"  {key} weapon {wn}: {sinfo}");
                w.transform.localPosition = gp; w.transform.localRotation = gr;
                if (weaponScaleNext != 1f)
                {
                    // scale about the fist centre (Grip's point), not the prefab pivot, so the hand keeps the same spot on the shaft
                    EnemyGrip(a, out var fist, out _);   // round 33: the same fist the seat used
                    w.transform.localScale *= weaponScaleNext;
                    w.transform.localPosition = gp + (1f - weaponScaleNext) * (fist - gp);
                }
                // round 6: the wind-up glows on the weapon only: one shared Lit material with emission on, driven per
                // enemy by a property block (Enemy.TellGlow)
                w.name = "GM_Weapon";
                foreach (var wr in w.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var arr = wr.sharedMaterials;
                    for (int k = 0; k < arr.Length; k++) { var t = SourceTexture(arr[k]); arr[k] = LitMat("enemy_weapon" + (t ? "_" + t.name : ""), t, Color.black, false, 0.35f); }
                    wr.sharedMaterials = arr;
                }
                foreach (var c in w.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                if (key == "PaleRegent")
                {
                    // round 30: the Dark Fortress blade's own glow (its emissive map: the edges and the skull), in Hex blue-violet;
                    // its own material so no other enemy's weapon lights up
                    var emap = GreyEmissive("Assets/Synty/PolygonDarkFortress/Textures/Emissive/PolygonDarkFortress_Emissive_01_A.png", Gen + "Textures/regent_blade_emissive.png");
                    foreach (var wr in w.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var arr = wr.sharedMaterials;
                        for (int k = 0; k < arr.Length; k++)
                        {
                            // the blue-violet edged variant (Textures/PolygonDarkFortress_Texture_01_B; the prefab's Alts/ copy of the
                            // same name is red-edged and read pink under the violet flame)
                            var vtex = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Synty/PolygonDarkFortress/Textures/PolygonDarkFortress_Texture_01_B.png");
                            var rm = LitMat("enemy_weapon_regent", vtex ? vtex : arr[k].GetTexture("_BaseMap"), new Color(0.42f, 0.3f, 1f) * 2.2f, false, 0.45f);
                            if (emap) rm.SetTexture("_EmissionMap", emap);
                            arr[k] = rm;
                        }
                        wr.sharedMaterials = arr;
                    }
                    report.AppendLine($"  {key}: blade glow {(emap ? "Emissive_01_A, blue-violet" : "NO EMISSIVE MAP")}");
                }
            }
            if (key.StartsWith("SkeletonArcher"))
            {
                var bowSrc = Load("Assets/Synty/AnimationBowCombat/Prefabs/Bows/Recurve/Wep_RecurveBow_01.prefab");
                Transform holder = null;
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name.ToLowerInvariant() == "prop_l") { holder = t; break; }
                string seat = holder ? "prop_l" : "LeftHand";
                if (!holder) holder = a.GetBoneTransform(HumanBodyBones.LeftHand);
                if (bowSrc && holder)
                {
                    var bw = (GameObject)PrefabUtility.InstantiatePrefab(bowSrc);
                    bw.transform.SetParent(holder, false); bw.name = "GM_Bow";
                    foreach (var c in bw.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    // round 17: the bow pack's materials use the built-in Standard shader (magenta under URP): URP Lit copies
                    foreach (var r in bw.GetComponentsInChildren<Renderer>(true))
                    {
                        var arr = r.sharedMaterials;
                        for (int k = 0; k < arr.Length; k++) { var t = SourceTexture(arr[k]); arr[k] = LitMat("enemy_bow" + (t ? "_" + t.name : ""), t, Color.black, false, 0.35f); }
                        r.sharedMaterials = arr;
                    }
                    report.AppendLine($"model {key}: bow seated on {seat}");
                }
                else report.AppendLine($"model {key}: NO BOW ({(bowSrc ? "no hand" : "bow prefab missing")})");
            }
            SeatExtras(a, root.transform, extras, key);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            // round 16: measure the posed geometry (baked skinned meshes), not renderer bounds: World's merged demons carry
            // wide skinned-mesh bounds (Thrall_A read 2.90 m, Gargoyle 3.63 m), which would oversize their curse marks
            var b = new Bounds(root.transform.position, Vector3.zero); float boundsY = 0f;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                boundsY = Mathf.Max(boundsY, r.bounds.max.y - root.transform.position.y);
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh)
                {
                    var baked = new Mesh(); smr.BakeMesh(baked, true);
                    foreach (var v in baked.vertices) b.Encapsulate(smr.transform.TransformPoint(v));
                    Object.DestroyImmediate(baked);
                }
                else b.Encapsulate(r.bounds);
            }
            string avName = a.avatar.name;
            string outPath = Gen + "Prefabs/GM_" + key + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, outPath);
            Object.DestroyImmediate(root);
            report.AppendLine($"model {key}: textures {texes.Count} ({string.Join(",", texes.Select(t => t.name))}), facing fix {yaw:0}° (after fix {after:0}°), height {b.size.y:0.00} m (renderer bounds {boundsY:0.00} m), avatar {avName}");
            mm.prefab = prefab; mm.height = b.size.y; mm.yawFix = -yaw;
            return mm;
        }

        /// Where a one-handed sword sits in the right-hand bone: grip at the middle of the fist, blade (+Y of a Synty
        /// weapon) along the knuckle line from the little finger to the index finger, flat side (+Z) along the fingers.
        public static void Grip(Animator a, out Vector3 pos, out Quaternion rot)
        {
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            var idx = a.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var lit = a.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (!lit) lit = a.GetBoneTransform(HumanBodyBones.RightRingProximal);
            var mid = a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            if (!mid) mid = idx;
            GripFallback = !hand || !idx || !lit;
            if (GripFallback) { GripFromArm(a, out pos, out rot); return; }
            Vector3 blade = (idx.position - lit.position).normalized;
            Vector3 fingers = mid.position - hand.position;
            Vector3 flat = Vector3.ProjectOnPlane(fingers, blade).normalized;
            // the closed fingers wrap a grip that sits just off the palm (palm normal of a right hand: fingers x knuckle line)
            Vector3 palm = Vector3.Cross(flat, blade).normalized;
            Vector3 grip = Vector3.Lerp(hand.position, mid.position, 0.7f) + palm * 0.025f;
            pos = hand.InverseTransformPoint(grip);
            rot = Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(flat, blade);
        }

        public static bool GripFallback;   // round 21: the last Grip had no finger bones and used the forearm
        /// Round 21: a rig with no finger bones mapped (some Polygon bodies): the fist is taken 0.07 m past the wrist along
        /// the forearm, the blade leaves it pointing forward of the body and up, square to the forearm (a held weapon pose).
        static void GripFromArm(Animator a, out Vector3 pos, out Quaternion rot)
        {
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand); var fore = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
            if (!hand || !fore) { pos = Vector3.zero; rot = Quaternion.identity; return; }
            Vector3 arm = (hand.position - fore.position).normalized;
            Vector3 fwd = a.transform.forward;
            Vector3 blade = Vector3.ProjectOnPlane(fwd + Vector3.up * 0.3f, arm).normalized;   // out of the thumb side, forward
            Vector3 flat = Vector3.Cross(blade, arm).normalized;
            Vector3 grip = hand.position + arm * 0.07f;
            pos = hand.InverseTransformPoint(grip);
            rot = Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(flat, blade);
        }

        /// Seats a Synty sword in the right fist: the grip (between the cross-guard, found as the widest slice of the mesh
        /// along its long axis, and the pommel end) is centred in the palm, the blade leaves the fist on the index side
        /// along the knuckle line, the edges face along the fingers. Returns the weapon's local pose in the hand bone.
        public static void SeatSword(Animator a, GameObject weapon, out Vector3 pos, out Quaternion rot, out string info)
        {
            Grip(a, out var gp, out var gr);
            pos = gp; rot = gr; info = "no mesh";
            var mf = weapon ? weapon.GetComponentInChildren<MeshFilter>(true) : null;
            if (!mf || !mf.sharedMesh) return;
            var mesh = mf.sharedMesh; var v = mesh.vertices;
            var m = weapon.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
            float y0 = v.Min(p => p.y), y1 = v.Max(p => p.y);
            const int Bins = 48;
            var width = new float[Bins];
            foreach (var p in v) { int b = Mathf.Clamp((int)((p.y - y0) / (y1 - y0) * Bins), 0, Bins - 1); width[b] = Mathf.Max(width[b], Mathf.Abs(p.x), Mathf.Abs(p.z)); }
            int guard = 0; for (int b = 1; b < Bins; b++) if (width[b] > width[guard]) guard = b;
            float guardY = y0 + (guard + 0.5f) / Bins * (y1 - y0);
            bool bladeUp = (y1 - guardY) > (guardY - y0);
            float endY = bladeUp ? y0 : y1;
            float gripY = Mathf.Lerp(guardY, endY, 0.45f);
            // the grip point sits at the palm: the hand's grip pose with the weapon turned so its blade side faces the index finger
            var flip = bladeUp ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f);
            rot = gr * flip;
            pos = gp - rot * new Vector3(0f, gripY, 0f);
            info = $"length {y1 - y0:0.00} m, guard at {guardY:0.00} (width {width[guard]:0.00}), blade {(bladeUp ? "+Y" : "-Y")}, grip at {gripY:0.00}";
        }

        /// Round 22 (owner: "skeletons have the weapons backwards in their hands"): SeatSword takes the widest slice as the
        /// cross-guard. Dungeon Realms' Sword_Small_01 is a falchion whose widest slice is near the TIP, so the "guard" was the
        /// tip and the skeletons held the blade by its point. Here the blade runs to the end farther from the prop's pivot
        /// (Synty pivots props at the hand); the guard is the widest slice in the half nearer the pivot.
        /// Enemies only: the hero's gear seats are unchanged.
        public static void SeatEnemySword(Animator a, GameObject weapon, out Vector3 pos, out Quaternion rot, out string info)
        {
            EnemyGrip(a, out var gp, out var gr);
            pos = gp; rot = gr; info = "no mesh";
            var verts = new List<Vector3>();
            foreach (var mf in weapon.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var mm = weapon.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) verts.Add(mm.MultiplyPoint3x4(v));
            }
            if (verts.Count == 0) return;
            float y0 = verts.Min(q => q.y), y1 = verts.Max(q => q.y);
            const int Bins = 48; var width = new float[Bins];
            foreach (var q in verts) { int b = Mathf.Clamp((int)((q.y - y0) / (y1 - y0) * Bins), 0, Bins - 1); width[b] = Mathf.Max(width[b], Mathf.Abs(q.x), Mathf.Abs(q.z)); }
            // Synty props have their pivot at the hand: the blade runs to the end FARTHER from the pivot (a first try that
            // compared the widths of the two ends flipped the arming sword, the knife and the Lords' sword: their guards
            // are the widest part)
            bool bladeUp = Mathf.Abs(y1) > Mathf.Abs(y0);
            float low = -y0, high = y1; int k = 1;
            int from = bladeUp ? 0 : Bins / 2, to = bladeUp ? Bins / 2 : Bins;
            int guard = from; for (int b = from; b < to; b++) if (width[b] > width[guard]) guard = b;
            float guardY = y0 + (guard + 0.5f) / Bins * (y1 - y0);
            float endY = bladeUp ? y0 : y1;
            float gripY = Mathf.Lerp(guardY, endY, 0.45f);
            var flip = bladeUp ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f);
            // round 33 (owner: "some of the sword are orientate with the part the cut sideways"): the blade's wide side (its
            // edges) leads. Measured on the blade past the guard: whichever of X and Z the blade is wider in is turned onto +Z
            float bx0 = float.MaxValue, bx1 = float.MinValue, bz0 = float.MaxValue, bz1 = float.MinValue;
            foreach (var q in verts)
            {
                bool onBlade = bladeUp ? q.y > guardY + 0.05f * (y1 - y0) : q.y < guardY - 0.05f * (y1 - y0);
                if (!onBlade) continue;
                bx0 = Mathf.Min(bx0, q.x); bx1 = Mathf.Max(bx1, q.x); bz0 = Mathf.Min(bz0, q.z); bz1 = Mathf.Max(bz1, q.z);
            }
            float wx = bx1 - bx0, wz = bz1 - bz0; var turn = Quaternion.identity; string edgeInfo = $"blade {wx:0.00} (X) x {wz:0.00} (Z) m";
            if (wx > 0f && wz > 0f && wx > 1.2f * wz) { turn = Quaternion.Euler(0f, 90f, 0f); edgeInfo += ": wide in X, turned 90 deg so the edges lead"; }
            else edgeInfo += ": edges on Z already";
            rot = gr * turn * flip;
            pos = gp - rot * new Vector3(0f, gripY, 0f);
            SeatSword(a, weapon, out _, out _, out var old);
            info = $"{(GripFallback ? LastEnemyGrip + ", " : "")}sword grip: blade {(bladeUp ? "+Y" : "-Y")} (pivot to the ends {low:0.00} / {high:0.00} m), guard at {guardY:0.00}, grip at {gripY:0.00}; {edgeInfo}; old seat: {old}";
        }

        /// Yaw (degrees, root space) of the direction the character faces while walking: average of foot->toes,
        /// cross-checked by the hips (left->right x up). 0 = already +Z.
        public static float MeasureYaw(Animator a, Transform root, AnimationClip walk)
        {
            var g = PlayableGraph.Create("yaw"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, walk); o.SetSourcePlayable(p);
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                p.SetTime(walk.length * i / 6f); g.Evaluate(0);
                Transform lf = a.GetBoneTransform(HumanBodyBones.LeftFoot), lt = a.GetBoneTransform(HumanBodyBones.LeftToes);
                Transform rf = a.GetBoneTransform(HumanBodyBones.RightFoot), rt = a.GetBoneTransform(HumanBodyBones.RightToes);
                Transform lu = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg), ru = a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                if (lf && lt && rf && rt) sum += (lt.position - lf.position) + (rt.position - rf.position);
                if (lu && ru) sum += Vector3.Cross(ru.position - lu.position, Vector3.up).normalized * 0.1f;
            }
            g.Destroy();
            var d = root.InverseTransformDirection(sum); d.y = 0;
            if (d.sqrMagnitude < 1e-6f) return 0;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            // snap to the nearest 90 degrees: Synty rigs face one of the four axes
            return Mathf.Round(yaw / 90f) * 90f;
        }

        // ================================================================== FX and icons

        static void FxAndIcons(Library lib)
        {
            lib.fx.Clear();
            void F(string key, string path)
            {
                var g = Load(path);
                if (!g) { report.AppendLine($"MISSING fx {key} <- {path}"); return; }
                lib.fx.Add(new Library.Named { key = key, prefab = g });
            }
            F("slash", PFX + "FX_Slash_01.prefab");
            F("slash_big", PFX + "FX_Slash_Large_01.prefab");
            F("crack", PFX + "FX_GroundCrack_Blast_01.prefab");
            F("burst", PFX + "FX_MagicBlast_01.prefab");
            F("burst_blood", PFX + "FX_Explosion_Body_Bloody_01.prefab");
            F("frost_hit", PFX + "FX_ShardIce_Explosion_01.prefab");
            F("curse_hit", PFX + "FX_ShardMagic_Explosion_01.prefab");
            F("nova_frost", PFX + "FX_ShardIce_Explosion_01.prefab");
            F("missile_frost", PFX + "FX_Sparkles_Trail_01.prefab");
            F("missile_hex", PFX + "FX_MagicBug_Trails_01.prefab");
            F("missile_enemy", PFX + "FX_Trail_Fire_01.prefab");
            F("zone_frost", PFX + "FX_Healing_Cirle_02.prefab");
            F("blizzard", PFX + "FX_Blizzard_Snow_01.prefab");
            F("zone_hex", PFX + "FX_Ritual_Circle_01.prefab");
            F("fissure", PFX + "FX_Fire_Small_01.prefab");
            // was Dark Fortress FX_Spirit_Lines_01: 6 m ribbons that live 20 s and washed across the camera (owner, round 3)
            F("rise", PFX + "FX_Dust_Small_01.prefab");
            // round 18 (brief A): spawn-tell placeholders; VFX's FX/Sigil/FX_Sigil_spawn_grave / _spawn_rift replace them when they land
            F("spawn_grave", PFX + "FX_Impact_Dirt_01.prefab");
            F("spawn_rift", PFX + "FX_Fire_Small_02.prefab");
            F("summon_tell", DF + "FX/FX_SpiritFire_01.prefab");
            F("bolt_tell", PFX + "FX_Sparkle_Orbit_01.prefab");
            F("slam_tell", PFX + "FX_Ritual_Circle_01.prefab");
            F("slam", PFX + "FX_GroundCrack_Blast_01.prefab");
            F("heal", PFX + "FX_Heal_01.prefab");
            F("levelup", PFX + "FX_LevelUp_01.prefab");
            F("ward_iron", PFX + "FX_Hexagon_01.prefab");
            F("ward_blood", PFX + "FX_Healing_Cirle_01.prefab");
            F("spark", PFX + "FX_Impact_Metal_01.prefab");
            F("dash", PFX + "FX_Trail_Dust_01.prefab");
            F("elite_death", PFX + "FX_MagicBlast_02.prefab");
            F("bone_burst", PFX + "FX_ShardRock_Explosion_01.prefab");
            // round 5: Hovl Sword Slashes PRO and All In 1 Vfx Toolkit (bought packs), pooled and tinted per Domain
            const string HV = "Assets/Hovl Studio/Sword slash VFX/Prefabs/", AI = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/";
            F("k_slash", HV + "Sword Slash 10.prefab");
            F("k_slash_fin", HV + "Sword Slash 7.prefab");
            F("k_wave", HV + "Slash wave.prefab");
            F("k_spikes", HV + "Spikes attack.prefab");
            F("k_hit", AI + "Red Impact.prefab");
            F("k_ice_hit", AI + "Ice Impact.prefab");
            F("k_ice_proj", AI + "Ice Projectile.prefab");
            F("k_hex_orb", AI + "Dark Magic Orb.prefab");
            F("k_hex_hit", AI + "Purple Impact.prefab");
            F("k_area_hex", AI + "Purple Area.prefab");
            F("k_area_red", AI + "Red Area.prefab");
            F("k_aura_gold", AI + "Holy Aura.prefab");
            F("k_aura_evil", AI + "Evil Aura.prefab");
            F("bone_hit", PFX + "FX_ShardRock_Explosion_01.prefab");
            F("missile_bone", PFX + "FX_Sparkles_Trail_01.prefab");
            F("chest", DF + "Props/SM_Prop_Chest_01.prefab");
            // round 17: the skeleton archer's arrow (Synty Bow Combat), turned so its long axis points along +Z (the flight)
            {
                var src = Load("Assets/Synty/AnimationBowCombat/Prefabs/Arrows/Wep_Arrow_Medieval_01.prefab");
                if (src)
                {
                    var go = new GameObject("GM_Arrow");
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(src); inst.transform.SetParent(go.transform, false);
                    foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))   // built-in Standard -> URP Lit (see the bow)
                    {
                        var arr = r.sharedMaterials;
                        for (int k = 0; k < arr.Length; k++) { var t = SourceTexture(arr[k]); arr[k] = LitMat("fx_arrow" + (t ? "_" + t.name : ""), t, Color.black, false, 0.35f); }
                        r.sharedMaterials = arr;
                    }
                    var bb = new Bounds(Vector3.zero, Vector3.zero); bool first = true;
                    foreach (var r in inst.GetComponentsInChildren<Renderer>()) { if (first) { bb = r.bounds; first = false; } else bb.Encapsulate(r.bounds); }
                    Vector3 sz = bb.size; Vector3 c0 = bb.center;
                    // the arrowhead sits at the far end from the fletching: assume the mesh's longest axis, tip at the end
                    // farther from the pivot (the nock is usually at the pivot)
                    Quaternion q = Quaternion.identity;
                    if (sz.y >= sz.x && sz.y >= sz.z) q = Quaternion.FromToRotation(c0.y >= 0 ? Vector3.up : Vector3.down, Vector3.forward);
                    else if (sz.x >= sz.z) q = Quaternion.FromToRotation(c0.x >= 0 ? Vector3.right : Vector3.left, Vector3.forward);
                    else q = c0.z >= 0 ? Quaternion.identity : Quaternion.Euler(0, 180f, 0);
                    inst.transform.localRotation = q;
                    inst.transform.localPosition = -(q * c0);   // centred on the flight point
                    string ap = Gen + "Prefabs/GM_Arrow.prefab";
                    var pf = PrefabUtility.SaveAsPrefabAsset(go, ap); Object.DestroyImmediate(go);
                    lib.fx.Add(new Library.Named { key = "arrow", prefab = pf });
                    report.AppendLine($"fx arrow: size {sz}, centre {c0}, turned {q.eulerAngles}");
                }
                else report.AppendLine("MISSING fx arrow");
            }   // round 12: the Treasure province's vault chest (placeholder)
            GeneratedFx(lib);
            // round 7: the Sigil spell set (owner: "yes sigil works"), FX_Sigil_<key>.prefab replaces the key it names
            const string SG = "Assets/Gravemarch/FX/Sigil/";
            int sig = 0;
            if (Directory.Exists(SG))
                foreach (var sp in Directory.GetFiles(SG, "FX_Sigil_*.prefab").Select(p => p.Replace(Path.DirectorySeparatorChar, '/')).OrderBy(p => p))
                {
                    string key = Path.GetFileNameWithoutExtension(sp).Substring("FX_Sigil_".Length);
                    var g = Load(sp); if (!g) continue;
                    lib.fx.RemoveAll(n => n.key == key);
                    lib.fx.Add(new Library.Named { key = key, prefab = g }); sig++;
                }
            lib.frostSkin = AssetDatabase.LoadAssetAtPath<Material>("Assets/Gravemarch/FX/Materials/FrostSkin_Sigil.mat");
            report.AppendLine($"fx: {sig} Sigil effects registered; FrostSkin overlay {(lib.frostSkin ? lib.frostSkin.shader.name : "MISSING")}");
            foreach (var n in lib.fx)
            {
                var ps = n.prefab.GetComponentsInChildren<ParticleSystemRenderer>(true);
                var bad = ps.Where(r => r.sharedMaterial && !r.sharedMaterial.shader.isSupported).Select(r => r.sharedMaterial.name).Distinct().ToList();
                if (bad.Count > 0) report.AppendLine($"fx {n.key}: UNSUPPORTED shaders on {string.Join(",", bad)}");
            }

            lib.icons.Clear();
            void I(string key, string file)
            {
                var s = AssetDatabase.LoadAllAssetsAtPath(HUD + file).OfType<Sprite>().FirstOrDefault();
                if (!s) { report.AppendLine($"MISSING icon {key} <- {file}"); return; }
                lib.icons.Add(new Library.IconRef { key = key, sprite = s });
            }
            I("attack", "Icons_Status/ICON_DarkFantasy_Status_Attack_02_Stroke.png");
            I("speed", "Icons_Stats/ICON_DarkFantasy_Stat_Speed_01_Stroke.png");
            I("flask", "Icons_Inventory/ICON_DarkFantasy_Inventory_Potions_01_Stroke.png");
            I("fortify", "Icons_Status/ICON_DarkFantasy_Status_FortifiedDefense_01_Stroke.png");
            I("ice", "Icons_Elements/ICON_DarkFantasy_Element_Ice_01_Stroke.png");
            I("cold", "Icons_Status/ICON_DarkFantasy_Status_Cold_01_Stroke.png");
            I("curse", "Icons_Status/ICON_DarkFantasy_Status_Cursed_01_Stroke.png");
            I("curse3", "Icons_Status/ICON_DarkFantasy_Status_Cursed_03_Stroke.png");
            I("bleed", "Icons_Status/ICON_DarkFantasy_Status_Bleeding_01_Stroke.png");
            I("vampiric", "Icons_Status/ICON_DarkFantasy_Status_Vampiric_01_Stroke.png");
            I("rune", "Icons_Stats/ICON_DarkFantasy_Stat_Magic_02_Stroke.png");
            I("evolve", "Icons_Status/ICON_DarkFantasy_Status_DamageUp_04_Stroke.png");
            I("keystone", "Icons_Stats/ICON_DarkFantasy_Stat_Mind_01_Stroke.png");
            I("ultimate", "Icons_Status/ICON_DarkFantasy_Status_FortifiedAttack_01_Stroke.png");
            I("bones", "Icons_Status/ICON_DarkFantasy_Status_BrokenBones_01_Stroke.png");
            WardAssets(lib);
            I("dead", "Icons_Status/ICON_DarkFantasy_Status_Dead_01_Stroke.png");
        }

        // ================================================================== round 6: generated FX

        /// k_frost_field (Hoarfrost: ice crystals, frost film and ring laid on the ground, low mist, rising motes),
        /// k_slash_blood (Red Harvest: the Synty arc alpha-blended in deep crimson, with a faint additive edge) and
        /// e_tell_glint (the red glint at an enemy's striking hand during its wind-up).
        static void GeneratedFx(Library lib)
        {
            if (!AssetDatabase.IsValidFolder(Gen + "FX")) AssetDatabase.CreateFolder(Gen.TrimEnd('/'), "FX");
            string dir = Gen + "FX/";
            var dot = SaveTex(dir + "fx_soft_dot.asset", SoftDot(64));
            var film = SaveTex(dir + "fx_frost_film.asset", FrostTex(256, false));
            var ringT = SaveTex(dir + "fx_frost_ring.asset", FrostTex(256, true));
            var mFilm = ParticleMat("fx_frost_film", "Legacy Shaders/Particles/Alpha Blended", film, new Color(0.36f, 0.52f, 0.64f, 0.78f));
            var mRing = ParticleMat("fx_frost_ring", "Legacy Shaders/Particles/Additive", ringT, new Color(0.2f, 0.42f, 0.68f, 0.6f));
            var mMist = ParticleMat("fx_frost_mist", "Legacy Shaders/Particles/Alpha Blended", dot, new Color(0.5f, 0.5f, 0.5f, 0.5f));
            var mAdd = ParticleMat("fx_soft_add", "Legacy Shaders/Particles/Additive", dot, new Color(0.5f, 0.5f, 0.5f, 0.5f));
            var ice = LitMat("fx_ice_crystal", null, new Color(0.14f, 0.42f, 0.75f), false, 0.6f);
            ice.SetColor("_BaseColor", new Color(0.62f, 0.85f, 1f)); EditorUtility.SetDirty(ice);
            var disc = SaveMesh(dir + "fx_disc.asset", Disc(4f, 7, 36));

            // --- frost field (scaled radius/4 by ZoneFx)
            var root = new GameObject("k_frost_field");
            MeshChild(root, "film", disc, mFilm); MeshChild(root, "ring", disc, mRing);
            var meshes = new[] { 1, 2, 3, 4, 5 }.Select(i => Load($"Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_0{i}.prefab"))
                .Where(g => g).Select(g => g.GetComponentInChildren<MeshFilter>()).Where(f => f && f.sharedMesh).Select(f => f.sharedMesh).ToList();
            var rnd = new System.Random(11);
            int nC = meshes.Count > 0 ? 16 : 0;
            for (int i = 0; i < nC; i++)
            {
                var mesh = meshes[i % meshes.Count];
                bool outer = i < 11;
                float ang = outer ? i / 11f * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.3f : (float)rnd.NextDouble() * Mathf.PI * 2f;
                float rad = outer ? 2.9f + (float)rnd.NextDouble() * 0.7f : 0.8f + (float)rnd.NextDouble() * 1.4f;
                float h = outer ? 0.8f + (float)rnd.NextDouble() * 0.5f : 0.45f + (float)rnd.NextDouble() * 0.3f;   // first clips: too small to read
                float s = h / Mathf.Max(0.05f, mesh.bounds.size.y);
                var go = new GameObject("crystal_" + s.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
                go.transform.SetParent(root.transform, false);
                var p = new Vector3(Mathf.Sin(ang) * rad, 0, Mathf.Cos(ang) * rad);
                go.transform.localPosition = p;
                go.transform.localRotation = Quaternion.AngleAxis(12f + (float)rnd.NextDouble() * 22f, Vector3.Cross(Vector3.up, p.normalized)) * Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                go.transform.localScale = Vector3.one * s;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = ice; mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            var mist = PS(root, "mist", mMist, new Vector3(0, 0.25f, 0));
            {
                var m = mist.main; m.duration = 2f; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                m.startColor = new Color(0.72f, 0.88f, 1f, 0.24f); m.maxParticles = 36;
                var em = mist.emission; em.rateOverTime = 12f;
                var sh = mist.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 3.3f; sh.rotation = new Vector3(-90f, 0, 0);
                var col = mist.colorOverLifetime; col.enabled = true; col.color = Fade(0.25f, 0.7f);
                mist.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }
            var motes = PS(root, "motes", mAdd, new Vector3(0, 0.1f, 0));
            {
                var m = motes.main; m.duration = 2f; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f); m.startSpeed = 0f;
                m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f); m.startColor = new Color(0.7f, 0.9f, 1f, 1f); m.maxParticles = 40;
                var em = motes.emission; em.rateOverTime = 16f;
                var sh = motes.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 3.6f; sh.rotation = new Vector3(-90f, 0, 0);
                var vol = motes.velocityOverLifetime; vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
                vol.x = new ParticleSystem.MinMaxCurve(0f, 0f); vol.y = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); vol.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                var col = motes.colorOverLifetime; col.enabled = true; col.color = Fade(0.2f, 0.6f);
            }
            var fieldPrefab = PrefabUtility.SaveAsPrefabAsset(root, Gen + "Prefabs/FX_k_frost_field.prefab");
            Object.DestroyImmediate(root);
            lib.fx.Add(new Library.Named { key = "k_frost_field", prefab = fieldPrefab });
            report.AppendLine($"fx k_frost_field: {nC} crystals (Dungeon Realms crystal meshes {meshes.Count}), film + ring disc, mist, motes");

            // --- blood crescent
            var src = Load(PFX + "FX_Slash_Large_01.prefab");
            if (src)
            {
                var go = (GameObject)Object.Instantiate(src); go.name = "k_slash_blood";
                var prs = go.GetComponentsInChildren<ParticleSystemRenderer>(true);
                Texture tex = prs.Length > 0 && prs[0].sharedMaterial ? prs[0].sharedMaterial.GetTexture("_MainTex") : null;
                var body = ParticleMat("fx_blood_slash", "Legacy Shaders/Particles/Alpha Blended", tex, new Color(0.5f, 0.5f, 0.5f, 0.66f));
                var glow = ParticleMat("fx_blood_slash_glow", "Legacy Shaders/Particles/Additive", tex, new Color(0.3f, 0.3f, 0.3f, 0.3f));
                foreach (var r in prs) r.sharedMaterial = body;
                foreach (var r in prs)
                {
                    var c = Object.Instantiate(r.gameObject, go.transform);
                    c.name = r.name + "_glow";
                    if (r.gameObject == go) { c.transform.localPosition = Vector3.zero; c.transform.localRotation = Quaternion.identity; c.transform.localScale = Vector3.one; }
                    foreach (var t in c.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(t.gameObject);
                    var cr = c.GetComponent<ParticleSystemRenderer>(); if (cr) cr.sharedMaterial = glow;
                }
                var bp = PrefabUtility.SaveAsPrefabAsset(go, Gen + "Prefabs/FX_k_slash_blood.prefab");
                Object.DestroyImmediate(go);
                lib.fx.Add(new Library.Named { key = "k_slash_blood", prefab = bp });
                report.AppendLine($"fx k_slash_blood: {prs.Length} systems, texture {(tex ? tex.name : "none")}");
            }

            // --- enemy wind-up glint
            var gl = new GameObject("e_tell_glint");
            var g1 = PS(gl, "glow", mAdd, Vector3.zero);
            {
                var m = g1.main; m.duration = 1f; m.loop = true; m.startLifetime = 0.16f; m.startSpeed = 0f; m.startSize = 0.38f;
                m.startColor = new Color(1f, 0.06f, 0.03f, 0.9f); m.maxParticles = 16; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = g1.emission; em.rateOverTime = 50f; var sh = g1.shape; sh.enabled = false;
                var col = g1.colorOverLifetime; col.enabled = true; col.color = Fade(0.1f, 0.5f);
            }
            var g2 = PS(gl, "core", mAdd, Vector3.zero);
            {
                var m = g2.main; m.duration = 1f; m.loop = true; m.startLifetime = 0.1f; m.startSpeed = 0f; m.startSize = 0.14f;
                m.startColor = new Color(1f, 0.45f, 0.35f, 1f); m.maxParticles = 10; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = g2.emission; em.rateOverTime = 40f; var sh = g2.shape; sh.enabled = false;
            }
            var glp = PrefabUtility.SaveAsPrefabAsset(gl, Gen + "Prefabs/FX_e_tell_glint.prefab");
            Object.DestroyImmediate(gl);
            lib.fx.Add(new Library.Named { key = "e_tell_glint", prefab = glp });
        }

        static ParticleSystem PS(GameObject parent, string name, Material mat, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent.transform, false); go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        static ParticleSystem.MinMaxGradient Fade(float inT, float outT)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inT), new GradientAlphaKey(1f, outT), new GradientAlphaKey(0f, 1f) });
            return new ParticleSystem.MinMaxGradient(g);
        }

        static void MeshChild(GameObject parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static Material ParticleMat(string name, string shader, Texture tex, Color tint)
        {
            string path = Gen + "Materials/" + name + ".mat";
            var sh = Shader.Find(shader);
            if (!sh) { report.AppendLine("MISSING shader " + shader); return null; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh; m.SetTexture("_MainTex", tex); m.SetColor("_TintColor", tint); EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D SaveTex(string path, Texture2D t)
        {
            t.wrapMode = TextureWrapMode.Clamp; t.Apply(true);
            var old = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (old) { EditorUtility.CopySerialized(t, old); EditorUtility.SetDirty(old); Object.DestroyImmediate(t); return old; }
            AssetDatabase.CreateAsset(t, path); return t;
        }

        static Mesh SaveMesh(string path, Mesh m)
        {
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old) { EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); Object.DestroyImmediate(m); return old; }
            AssetDatabase.CreateAsset(m, path); return m;
        }

        static Texture2D SoftDot(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);
                px[y * n + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels(px); return t;
        }

        /// Frost on the ground, stylised: feathered spokes with side branches over a thin film, and a crisp rim
        /// (ringOnly: just the rim, for the additive glow layer).
        static Texture2D FrostTex(int n, bool ringOnly)
        {
            var a = new float[n * n];
            void Plot(float u, float v, float val, float w)
            {
                float cx = u * n, cy = v * n; int r = Mathf.CeilToInt(w + 1);
                for (int y = (int)cy - r; y <= (int)cy + r; y++) for (int x = (int)cx - r; x <= (int)cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= n || y >= n) continue;
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float k = Mathf.Clamp01(1f - d / w) * val;
                    if (k > a[y * n + x]) a[y * n + x] = k;
                }
            }
            void Seg(float r0x, float r0y, float dirA, float len, float val, float w)
            {
                int steps = Mathf.CeilToInt(len * n * 2f);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Plot(0.5f + r0x + Mathf.Cos(dirA) * len * t, 0.5f + r0y + Mathf.Sin(dirA) * len * t, val * (1f - 0.5f * t), w);
                }
            }
            var rnd = new System.Random(5);
            if (!ringOnly)
            {
                for (int s = 0; s < 34; s++)
                {
                    float ang = s / 34f * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.15f;
                    float r0 = 0.06f + (float)rnd.NextDouble() * 0.12f, r1 = 0.36f + (float)rnd.NextDouble() * 0.09f;
                    Seg(Mathf.Cos(ang) * r0, Mathf.Sin(ang) * r0, ang, r1 - r0, 0.62f, 1.3f);
                    int br = 3 + rnd.Next(4);
                    for (int b = 0; b < br; b++)
                    {
                        float rb = Mathf.Lerp(r0, r1, (float)rnd.NextDouble());
                        float side = (rnd.Next(2) == 0 ? -1f : 1f) * (0.5f + (float)rnd.NextDouble() * 0.4f);
                        Seg(Mathf.Cos(ang) * rb, Mathf.Sin(ang) * rb, ang + side, 0.03f + (float)rnd.NextDouble() * 0.05f, 0.45f, 1.0f);
                    }
                }
            }
            var t2 = new Texture2D(n, n, TextureFormat.RGBA32, true);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 0.5f;
                float ring = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 0.9f, r)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.93f, 0.985f, r)));
                float al;
                if (ringOnly) al = ring;
                else
                {
                    float filmA = 0.2f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.95f, r)));
                    float speck = (float)rnd.NextDouble() < 0.04f && r < 0.9f ? 0.3f : 0f;
                    al = Mathf.Max(Mathf.Max(filmA, a[y * n + x]), Mathf.Max(speck, ring * 0.85f));
                    if (r > 1f) al = 0f;
                }
                px[y * n + x] = new Color(1, 1, 1, al);
            }
            t2.SetPixels(px); return t2;
        }

        /// A flat polar disc (y = 0) of radius r: rings x segs quads, UVs across the disc, white vertex colours.
        static Mesh Disc(float radius, int rings, int segs)
        {
            var v = new List<Vector3> { Vector3.zero }; var uv = new List<Vector2> { new(0.5f, 0.5f) };
            for (int i = 1; i <= rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    float rr = radius * i / rings, an = j / (float)segs * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Cos(an) * rr, 0, Mathf.Sin(an) * rr);
                    v.Add(p); uv.Add(new Vector2(p.x / (2f * radius) + 0.5f, p.z / (2f * radius) + 0.5f));
                }
            var tri = new List<int>();
            for (int j = 0; j < segs; j++) { tri.Add(0); tri.Add(1 + (j + 1) % segs); tri.Add(1 + j); }
            for (int i = 1; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a0 = 1 + (i - 1) * segs + j, a1 = 1 + (i - 1) * segs + (j + 1) % segs, b0 = a0 + segs, b1 = a1 + segs;
                    tri.Add(a0); tri.Add(a1); tri.Add(b1); tri.Add(a0); tri.Add(b1); tri.Add(b0);
                }
            var m = new Mesh { name = "fx_disc" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.SetColors(Enumerable.Repeat(Color.white, v.Count).ToList());
            m.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            m.RecalculateBounds();
            return m;
        }

        /// Round 24: four rune marks (a stave with one to three straight branches), white strokes on clear, 128 px.
        static List<Texture2D> WardRunes()
        {
            var outList = new List<Texture2D>();
            string dirPath = Gen + "Textures/";
            Directory.CreateDirectory(dirPath);
            // strokes in 0..1 space: (x0, y0, x1, y1); every rune has the stave x = 0.5
            var runes = new[]
            {
                new[] { (0.5f, 0.1f, 0.5f, 0.9f), (0.5f, 0.9f, 0.75f, 0.68f), (0.5f, 0.66f, 0.75f, 0.44f) },
                new[] { (0.5f, 0.1f, 0.5f, 0.9f), (0.5f, 0.55f, 0.27f, 0.78f), (0.5f, 0.55f, 0.73f, 0.32f) },
                new[] { (0.5f, 0.1f, 0.5f, 0.9f), (0.28f, 0.62f, 0.72f, 0.38f) },
                new[] { (0.5f, 0.1f, 0.5f, 0.9f), (0.5f, 0.82f, 0.72f, 0.64f), (0.72f, 0.64f, 0.5f, 0.46f), (0.5f, 0.3f, 0.3f, 0.16f) },
            };
            const int N = 128; const float half = 2.2f / N;   // stroke half-width in uv
            for (int k = 0; k < runes.Length; k++)
            {
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = (x + 0.5f) / N, v = (y + 0.5f) / N, d = 9f;
                        foreach (var (x0, y0, x1, y1) in runes[k])
                        {
                            Vector2 a = new(x0, y0), b = new(x1, y1), pp = new(u, v), ab = b - a;
                            float t = Mathf.Clamp01(Vector2.Dot(pp - a, ab) / ab.sqrMagnitude);
                            d = Mathf.Min(d, (pp - (a + ab * t)).magnitude);
                        }
                        float al = Mathf.Clamp01(1f - (d - half) / (1.5f / N));
                        px[y * N + x] = new Color32(255, 255, 255, (byte)(al * 255));
                    }
                tex.SetPixels32(px); tex.Apply();
                string path = dirPath + $"ward_rune_{k}.png";
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti) { ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
                var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (t2) outList.Add(t2); else report.AppendLine("MISSING rune " + path);
            }
            return outList;
        }

        static void WardAssets(Library lib)
        {
            Material Mat(string name, string shader, Texture tex, Color tint)
            {
                string path = Gen + "Materials/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                var sh = Shader.Find(shader);
                if (!sh) { report.AppendLine("MISSING shader " + shader); return null; }
                if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
                m.shader = sh; m.SetTexture("_MainTex", tex); m.SetColor("_TintColor", tint); EditorUtility.SetDirty(m);
                return m;
            }
            lib.wardCurtain = Mat("ward_curtain", "Legacy Shaders/Particles/Additive", null, new Color(0.55f, 0.25f, 1f, 0.55f));
            lib.wardGlyphs.Clear();
            // round 24 (owner: "in march, there are icons above mobs that doesn't have anything to do with the mobs"): the
            // Synty HUD pictograms (eye, witch hat, pentagram, wand) read as HUD icons over the ambush. Now plain carved rune
            // marks drawn here in code: thin strokes, no recognisable object.
            foreach (var t in WardRunes()) lib.wardGlyphs.Add(t);
            lib.wardGlyph = Mat("ward_glyph", "Legacy Shaders/Particles/Alpha Blended", lib.wardGlyphs.Count > 0 ? lib.wardGlyphs[0] : null, new Color(0.62f, 0.28f, 1f, 1f));
            report.AppendLine($"ward: curtain {(lib.wardCurtain ? "ok" : "missing")}, glyphs {lib.wardGlyphs.Count}");
        }

        // ================================================================== scenes

        static void Scenes()
        {
            // Boot: GM plus the UI root (if the UI agent's prefab exists)
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var gm = new GameObject("GM");
            gm.AddComponent<GM>();
            var ui = Load("Assets/Gravemarch/UI/GMUIRoot.prefab");
            if (ui) PrefabUtility.InstantiatePrefab(ui);
            report.AppendLine($"boot scene: UI root {(ui ? "placed" : "not found (fallback IMGUI)")}");
            EditorSceneManager.SaveScene(boot, Root + "Scenes/Boot.unity");

            // stand-in battle: ground disc, warm-cold light, markers in a ring
            var bs = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "Ground"; ground.transform.localScale = new Vector3(80, 0.1f, 80); ground.transform.position = new Vector3(0, -0.1f, 0);
            ground.GetComponent<Renderer>().sharedMaterial = ColourMat("standin_ground", new Color(0.24f, 0.17f, 0.12f));
            var markers = new GameObject("Markers");
            var bm = markers.AddComponent<BattleMarkers>();
            bm.provinceId = "cold_harrow"; bm.provinceName = "Cold Harrow"; bm.centre = Vector3.zero; bm.radius = 33f;
            bm.heroStart = Marker(markers.transform, "HeroStart", new Vector3(0, 0, -18), 0);
            bm.captainSpot = Marker(markers.transform, "CaptainSpot", new Vector3(0, 0, 22), 180);
            bm.gate = Marker(markers.transform, "Gate", new Vector3(0, 0, 32), 180);
            var edges = new List<Transform>(); var graves = new List<Transform>();
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2; var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 32f; edges.Add(Marker(markers.transform, $"Spawn_Edge_{i + 1:00}", p, a * Mathf.Rad2Deg + 180)); }
            for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2 + 0.3f; var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 15f; graves.Add(Marker(markers.transform, $"Spawn_Grave_{i + 1:00}", p, 0)); }
            bm.edgeSpawns = edges.ToArray(); bm.graveSpawns = graves.ToArray();
            EditorSceneManager.SaveScene(bs, Root + "Scenes/GM_StandIn_Battle.unity");

            // stand-in map: just ground and light (Campaign uses its built-in region when there are no anchors)
            var ms = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();
            var g2 = GameObject.CreatePrimitive(PrimitiveType.Plane); g2.name = "Ground"; g2.transform.localScale = new Vector3(10, 1, 10);
            g2.GetComponent<Renderer>().sharedMaterial = ColourMat("standin_map", new Color(0.2f, 0.24f, 0.16f));
            EditorSceneManager.SaveScene(ms, Root + "Scenes/GM_StandIn_Map.unity");

            EditorBuildSettings.scenes = SceneList().Select(s => new EditorBuildSettingsScene(s, true)).ToArray();
        }

        static Transform Marker(Transform parent, string name, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = pos; t.rotation = Quaternion.Euler(0, yaw, 0); return t;
        }

        static void Light()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = new Color(1f, 0.82f, 0.62f); sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38, -35, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.35f, 0.38f, 0.55f); RenderSettings.ambientEquatorColor = new Color(0.3f, 0.22f, 0.2f); RenderSettings.ambientGroundColor = new Color(0.12f, 0.08f, 0.06f);
        }

        static Material ColourMat(string name, Color c)
        {
            var m = LitMat(name, null, Color.black, false, 0.1f);
            m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m);
            return m;
        }
    }
}
