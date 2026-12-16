using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    // Build callbacks also cover code-only builds that reuse an existing Core library.
    public sealed class RulesR37SkullIcons : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) => Bind();

        [InitializeOnEnterPlayMode]
        static void BeforePlay(EnterPlayModeOptions options) => Bind();

        public static void Bind()
        {
            var lib = AssetDatabase.LoadAssetAtPath<Library>("Assets/Gravemarch/Core/Resources/GMCoreLibrary.asset");
            if (!lib) throw new BuildFailedException("The Gravemarch Core library is missing.");
            const string root = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/";
            var icons = new (string key, string file)[]
            {
                ("rules.socket", "DarkFantasy/SPR_DarkFantasy_Ring_Small_12_Background"),
                ("rules.rim", "DarkFantasy/SPR_DarkFantasy_Ring_Small_12_Variant_01"),
            };
            foreach (var (key, file) in icons)
            {
                var sprite = AssetDatabase.LoadAllAssetsAtPath(root + file + ".png").OfType<Sprite>().FirstOrDefault();
                if (!sprite) throw new BuildFailedException("Missing owned rules sprite " + file);
                var found = lib.icons.Find(i => i.key == key);
                if (found != null && found.sprite == sprite) continue;
                if (found == null) lib.icons.Add(new Library.IconRef { key = key, sprite = sprite });
                else found.sprite = sprite;
                lib.InvalidateIconCache();
                EditorUtility.SetDirty(lib);
            }
            AssetDatabase.SaveAssetIfDirty(lib);
        }
    }

    public static class RulesR37Build
    {
        public static void SaveChecks()
        {
            RulesR37SkullIcons.Bind();
            var ring = Library.Fx("rank_ring_elite");
            var ringFace = ring ? ring.transform.Find("ring") : null;
            var line = ringFace ? ringFace.GetComponent<ParticleSystemRenderer>() : null;
            if (!EnemyKind.Necromancer.elite || !EnemyKind.CinderWitch.elite || !line || !line.sharedMaterial)
                throw new InvalidOperationException("Missing faction elite or rank ring.");
            // Difficulty polish (2026-12-09): tier 2 (Storm) health follows MarchWaves.StormHealth instead of the old fixed 1.6
            float[] legacy = { 72000f, 72000f * Progression.TierHp(2), 172800f }, carried = { 1900000f, 1900000f * Progression.TierHp(2), 4560000f };
            for (int tier = 1; tier <= 3; tier++)
                if (!Mathf.Approximately(Battle.RegentHealth(tier, false), legacy[tier - 1]) ||
                    !Mathf.Approximately(Battle.RegentHealth(tier, true), carried[tier - 1]))
                    throw new InvalidOperationException("Unexpected Regent health for tier " + tier);
            Debug.Log("[Rules] Regent tiers and faction elite ring passed");
            var root = Path.GetDirectoryName(Application.dataPath);
            string temp = Path.Combine(root, "Builds", "testsave_r37_rules_editor");
            Directory.CreateDirectory(temp);
            Gear.SavePathOverride = Path.Combine(temp, "gravemarch_gear.json");
            Campaign.SavePathOverride = Path.Combine(temp, "gravemarch_save.json");
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Conquest_Harrowmark_Wide.unity");
            var world = UnityEngine.Object.FindAnyObjectByType<ConquestMap>();
            if (!world) throw new InvalidOperationException("Conquest map missing");
            foreach (int seed in new[] { 1, 37, 12345 })
            {
                var map = new Campaign { mapSeed = seed };
                map.SyncFromMap(world);
                // Arena only (3 Dec): every conquest battle is an Arena now, so the old "safe Home frontier"
                // rule (no Arena next to Home) no longer applies.
                var lost = map.Find("cold_harrow");
                Debug.Log(map.LoseProvince(lost));
                var expected = map.skullGains.ToArray();
                string json = map.ToJson();
                var restored = Campaign.FromJson(json);
                restored.SyncFromMap(world);
                if (restored.provinces.Any(p => p.skulls != (expected.Contains(p.id) ? 1 : 0)))
                    throw new InvalidOperationException("Skull save did not round trip");
                string oldJson = Regex.Replace(json, @"\s*""skulls""\s*:\s*\[[^\]]*\],", "");
                var old = Campaign.FromJson(oldJson);
                old.SyncFromMap(world);
                if (old.provinces.Any(p => p.skulls != 0)) throw new InvalidOperationException("Legacy save gained skulls");
            }
            Debug.Log("[Rules] JSON round trips and legacy saves passed on all three map seeds");
        }

        public static void Player() => GMCoreBuild.BuildExe(false, "Builds/Player_r37_rules/Gravemarch.exe");
    }
}
