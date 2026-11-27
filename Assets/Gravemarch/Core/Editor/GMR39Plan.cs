using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMR39Plan
    {
        public static void Player() => GMCoreBuild.BuildExe(false, "Builds/Player_r39_plan/Gravemarch.exe");

        static void Require(bool check, string info)
        {
            if (!check) throw new InvalidOperationException("[Plan] " + info);
        }

        // Follow the actual attack rule with one held predecessor. A conquered Keep ends the conquest.
        static Dictionary<string, int> Earliest(Campaign c)
        {
            var home = c.provinces.Single(p => p.start);
            var distance = new Dictionary<string, int> { [home.id] = 0 };
            var queue = new Queue<Campaign.Province>(); queue.Enqueue(home);
            foreach (var p in c.provinces) p.held = false;
            while (queue.Count > 0)
            {
                var from = queue.Dequeue();
                if (from.stronghold) continue;
                from.held = true;
                foreach (var p in c.provinces.Where(c.Attackable))
                {
                    if (distance.ContainsKey(p.id)) continue;
                    distance.Add(p.id, distance[from.id] + 1);
                    queue.Enqueue(p);
                }
                from.held = false;
            }
            home.held = true;
            Require(distance.Count == c.provinces.Count, "Unreachable province");
            return distance;
        }

        static string Plans(Campaign c) => string.Join(" | ", c.provinces.OrderBy(p => p.id, StringComparer.Ordinal)
            .Select(p => $"{p.id}={p.army}/{p.eventName}/{string.Join(",", p.risksTaken)}"));

        public static void MapProof()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-savedir");
            Require(i >= 0 && i + 1 < args.Length, "Run through Tools/RunUnity.ps1 with an isolated SaveDir");
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..")) + Path.DirectorySeparatorChar;
            string saves = Path.GetFullPath(args[i + 1]);
            Require(saves.StartsWith(root, StringComparison.OrdinalIgnoreCase), "Save folder outside copy");
            Directory.CreateDirectory(saves);
            Gear.SavePathOverride = Path.Combine(saves, "plan_map_gear.json");
            string scene = "Assets/Gravemarch/World/Scenes/Conquest_Harrowmark_Wide.unity";
            EditorSceneManager.OpenScene(scene);
            var map = UnityEngine.Object.FindAnyObjectByType<ConquestMap>();
            Require(map && map.provinces.Length == 20, "Expected 20 authored anchors");
            var table = new List<string>();
            for (int seed = 1; seed <= 20; seed++)
            {
                Campaign.SavePathOverride = Path.Combine(saves, $"plan_map_{seed}.json");
                var c = new Campaign { mapSeed = seed }; c.SyncFromMap(map);
                var depths = Earliest(c);
                var sites = c.provinces.Where(p => p.kind == "Lord" || p.battle == "Arena").OrderBy(p => p.id, StringComparer.Ordinal).ToList();
                Require(sites.Count(p => p.kind == "Lord") == 5 && sites.Count(p => p.battle == "Arena") == 3, "Encounter lost");
                foreach (var p in sites)
                    Require(depths[p.id] >= (p.battle == "Arena" ? 6 : 4) && p.army == BattlePlan.Muster, "Early or non-Muster " + p.id);
                if (seed == 1) table.Add("seed\t" + string.Join("\t", sites.Select(p => p.id + " " + (p.kind == "Lord" ? "Lord" : "Arena"))));
                table.Add(seed + "\t" + string.Join("\t", sites.Select(p => depths[p.id])));
                var openings = c.provinces.Where(p => !p.start && !p.stronghold).OrderBy(p => depths[p.id]).Take(5).ToArray();
                for (int held = 0; held <= openings.Length; held++)
                {
                    foreach (var v in c.Views())
                    {
                        var site = c.Find(v.id);
                        if (held < 2) Require(v.army == "" && v.eventName == "", "Early army or event");
                        else if (!site.start && !site.stronghold)
                            Require(v.army == site.army && v.eventName == site.eventName && v.armyLine.Length > 0 && v.eventLine.Length > 0, "Missing map lines");
                        bool offered = held >= 5 && site.battle == "Hold" && !site.start && !site.stronghold && !site.held;
                        Require(v.risks.Count == (offered ? 2 : 0) && v.risks.Count == v.riskLines.Count && v.risksTaken.Count == 0, "Risk eligibility");
                    }
                    if (held < openings.Length) openings[held].held = true;
                }
                foreach (var p in openings) p.held = false;
                var sample = c.provinces.First(p => p.kind == "Lord");
                sample.risksTaken.AddRange(BattlePlan.Risks);
                var before = Plans(c); c.Save();
                var loaded = Campaign.Load(); Require(loaded != null, "Conquest did not load");
                loaded.SyncFromMap(map);
                Require(before == Plans(loaded), "Roll or risk changed after load");
                var after = Earliest(loaded);
                Require(depths.All(d => after[d.Key] == d.Value), "Roads changed on reload");
                if (seed == 1) { Debug.Log("[Plan] before save " + before); Debug.Log("[Plan] after load " + Plans(loaded)); }
                Debug.Log("[Plan] map " + seed + " " + string.Join(" ", sites.Select(p => $"{p.id}={depths[p.id]}")));
            }
            File.WriteAllLines(Path.Combine(saves, "earliest.tsv"), table);
            Debug.Log("[Plan] PASS 20 map rolls and disk reloads");
        }
    }
}
