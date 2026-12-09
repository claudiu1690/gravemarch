using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    static class GMPathsAuditionBuild
    {
        const string Plan = "docs/briefs/knight_paths_fx_plan.md";
        const string Asset = "Assets/Gravemarch/Core/Scripts/Sandbox/PathsAudition.asset";

        internal static PathsAudition Generate()
        {
            var candidates = Table(4, @"^\d+[a-z]+$").Select(cells => new PathsAudition.Row
            {
                id = cells[0], key = cells[1].Trim('`'), moment = cells[2],
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(cells[3].Trim('`')),
                layersKept = cells[4], scale = cells[5], tint = cells[6]
            }).ToArray();
            var bindings = KnightFxBuild.Kits.ToDictionary(entry => entry.key, entry => entry.path + ".prefab");
            var library = AssetDatabase.LoadAssetAtPath<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
            var comparisons = new List<PathsAudition.Row>();
            foreach (var note in Table(1, @"^\d+$"))
            {
                var keys = Regex.Matches(note[3], @"`([\w.]+)`");
                if (keys.Count == 0) throw new BuildFailedException($"No faulted FX keys for note {note[0]} in {Plan}.");
                string skill = keys[0].Groups[1].Value.Split('.')[0];
                for (int i = 0; i < keys.Count; i++)
                {
                    string key = keys[i].Groups[1].Value;
                    if (key.StartsWith(".", StringComparison.Ordinal)) key = skill + key;
                    GameObject prefab;
                    if (bindings.TryGetValue(key, out string path))
                    {
                        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        if (prefab) prefab = KnightFxBuild.SelectBoundPrefab(key, prefab);
                    }
                    else prefab = library ? library.fx.FindLast(entry => entry.key == key)?.prefab : null;

                    comparisons.Add(new PathsAudition.Row
                    {
                        id = note[0] + "cur" + (i == 0 ? "" : (i + 1).ToString()), key = key,
                        moment = candidates.FirstOrDefault(row => row.key == key)?.moment ?? ComparisonMoment(key),
                        prefab = prefab, layersKept = "all", scale = "1", tint = "none"
                    });
                }
            }

            var asset = AssetDatabase.LoadAssetAtPath<PathsAudition>(Asset);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<PathsAudition>();
                AssetDatabase.CreateAsset(asset, Asset);
            }
            asset.rows = candidates.Concat(comparisons).ToArray();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        static IEnumerable<string[]> Table(int section, string idPattern)
        {
            var rows = File.ReadLines(Plan)
                .SkipWhile(line => !line.StartsWith($"## {section}. ", StringComparison.Ordinal)).Skip(1)
                .TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal))
                .Select(line => line.Trim()).Where(line => line.StartsWith("|", StringComparison.Ordinal))
                .Select(line => Regex.Split(line.Trim('|'), @"(?<!\\)\|")
                    .Select(cell => cell.Trim().Replace(@"\|", "|")).ToArray())
                .Where(cells => Regex.IsMatch(cells[0], idPattern)).ToArray();
            int columns = section == 4 ? 7 : 4;
            if (rows.Length == 0 || rows.Any(row => row.Length != columns) ||
                rows.Select(row => row[0]).Distinct().Count() != rows.Length)
                throw new BuildFailedException($"Invalid audition table in section {section} of {Plan}.");
            return rows;
        }

        static string ComparisonMoment(string key) => key switch
        {
            "doomingblow.a.mark" or "doomingblow.b.mark" or "doomingblow.spread" => "mark on foe",
            "gravecircle.b.columns" or "gravequake.primary" or "headsmansleap.b.dust" or "markingthrust.b.soot" => "ground",
            _ => key
        };
    }
}
