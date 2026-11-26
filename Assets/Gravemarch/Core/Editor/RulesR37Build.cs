using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class RulesR37Build
    {
        public static void SaveChecks()
        {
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
                var home = map.provinces.Single(p => p.start);
                if (home.neighbours.Select(map.Find).Any(p => p.kind != "Treasure" || p.battle == "Arena"))
                    throw new InvalidOperationException("Unsafe Home frontier on seed " + seed);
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
