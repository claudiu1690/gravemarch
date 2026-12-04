using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMSandboxBuild
    {
        internal const string ProductSuffix = " Knight Sandbox";

        [MenuItem("Gravemarch/Core/Check Knight Technique Clips")]
        public static void CheckClips() => CheckClips(true);

        static void CheckClips(bool includeSorcerer)
        {
            var library = AssetDatabase.LoadAssetAtPath<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
            if (!library) throw new BuildFailedException("Cannot check Knight technique clips: GMCoreLibrary is missing.");
            // Read the serialized entries, including changes made by Generate in this editor session.
            AnimationClip Resolve(string key) => library.clips.FindLast(entry => entry.key == key)?.clip;
            var errors = new List<string>();
            const WeaponType weapon = WeaponType.Greatsword;
            foreach (var row in Techniques.SandboxClips)
            {
                if (!Techniques.Owns(row.id)) continue;
                string key = row.MissingClip(weapon, Resolve, out var take);
                if (key != null)
                {
                    errors.Add($"{row.id}: missing clip {key}");
                    continue;
                }
                CheckContact(row.id, take.key, take.from, take.hit);
                float previous = take.hit;
                foreach (float hit in take.more)
                {
                    CheckContact(row.id, take.key, previous, hit);
                    previous = hit;
                }
            }

            foreach (var key in new[] { "l_idle", "k_sprint_F", "k_roll" })
                if (!Resolve(key)) errors.Add($"Greatsword: missing clip {key}");
            var greatsword = Weapons.Greatsword;
            foreach (var move in new[] { greatsword.combo[0], greatsword.combo[1], greatsword.combo[2], greatsword.heavy })
            {
                var entry = library.clips.FindLast(clip => clip.key == move.clip);
                CheckContact(move.name, move.clip, move.start, move.hitAt > 0f ? move.hitAt : entry?.hit ?? 0f);
            }

            if (includeSorcerer)
            {
                if (!Resolve("s_idle_cast")) errors.Add("Sorcerer: missing staff idle s_idle_cast");
                foreach (var key in new[] { "k_c_bolt", "k_c_direct", "s_c_spread", "s_c_push", "k_c_call",
                    "k_c_ground", "s_c_call_down", "k_c_ray_load", "k_c_ray_cast", "k_c_omni", "s_c_staff_strike", "s_c_throw", "s_c_ray_in", "s_c_ray_a", "s_c_ray_b", "s_c_ray_c", "s_c_ray_out" })
                {
                    var cast = library.clips.FindLast(entry => entry.key == key);
                    CheckContact("Sorcerer", key, 0f, cast?.hit ?? 0f);
                }
            }

            void CheckContact(string move, string key, float start, float hit)
            {
                var clip = Resolve(key);
                if (!clip) errors.Add($"{move}: missing clip {key}");
                else if (!(start >= 0f && hit > start && hit < clip.length))
                    errors.Add($"{move}: {key} has invalid start/contact {start}/{hit} s ({clip.length} s clip)");
            }
            if (errors.Count > 0)
                throw new BuildFailedException("Invalid sandbox clips in GMCoreLibrary:\n" + string.Join("\n", errors));
        }

        [MenuItem("Gravemarch/Sandbox/Build Blackfen Looks Port")]
        public static void LooksPort()
        {
            CheckClips(false);
            const string path = "Builds/Sandbox_LooksPort/Gravemarch.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string original = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = original + " Blackfen Looks Port";
                SidekickBuildResources.Stage();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = new[] { KnightLooksBuild.Boot }.Concat(new[] { "Battle_Blackfen", "Battle_Rimewatch", "Battle_Cinderwick", "Battle_PaleKeep", "Battle_ColdHarrow", "Battle_KeepTerrace", "Battle_VesperAbbey", "Battle_GallowsHeath", "Battle_RedwaterFord", "Battle_RedwaterGate", "Battle_CinderSeat", "Battle_Scorchmoor" }.Select(n => "Assets/Gravemarch/World/Scenes/" + n + ".unity")).ToArray(),
                    locationPathName = path, target = BuildTarget.StandaloneWindows64,
                    extraScriptingDefines = new[] { "GM_LOOKS_PORT" }
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Blackfen Looks Port build " + report.summary.result);
            }
            finally
            {
                PlayerSettings.productName = original;
                SidekickBuildResources.Restore();
            }
        }

        [MenuItem("Gravemarch/Core/Build Knight and Sorcerer Sandbox")]
        public static void Player()
        {
            GMCoreBuild.RegisterSorcererCasts();
            const string path = "Builds/Sandbox/Gravemarch.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/Gravemarch/Core/Scenes/Boot.unity",
                    "Assets/Gravemarch/World/Scenes/Conquest_Harrowmark_Wide.unity",
                    "Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity",
                    "Assets/Gravemarch/World/Scenes/Battle_GallowsHeath.unity",
                    "Assets/Gravemarch/World/Scenes/Battle_KeepTerrace.unity",
                    "Assets/Gravemarch/World/Scenes/Battle_PaleKeep.unity",
                    "Assets/Gravemarch/World/Scenes/Battle_CinderSeat.unity",
                    "Assets/Gravemarch/World/Scenes/Battle_Scorchmoor.unity"
                },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { "GM_DEBUG", "GM_SANDBOX" }
            };
            // extraScriptingDefines lasts for this build only, even on exceptions.
            // A separate product also isolates Unity-managed PlayerPrefs and Player.log.
            string originalProduct = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = originalProduct + ProductSuffix;
                var report = BuildPipeline.BuildPlayer(options);
                Debug.Log($"[Sandbox] {path}: {report.summary.result}, {report.summary.totalErrors} errors.");
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Knight sandbox build " + report.summary.result);
                File.Copy("Tools/Play Sorcerer Sandbox.bat", Path.Combine(Path.GetDirectoryName(path), "Play Sorcerer Sandbox.bat"), true);
            }
            finally { PlayerSettings.productName = originalProduct; }
        }
    }
}
