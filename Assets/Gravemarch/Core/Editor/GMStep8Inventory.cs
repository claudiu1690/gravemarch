using System;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMStep8Inventory
    {
        public static void Rebuild()
        {
            RequireInventory();
            GMUIBuilder.Build();
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath).GetComponent<GMUIRoot>();
            var a = root.armoury;
            bool tiles = a.tiles.Length == 12 && a.tiles.All(t => t && ((RectTransform)t.transform).rect.size == Vector2.one * 176 &&
                t.frames.All(s => s) && t.mediumFrame && t.smallBack.sprite && t.glow.sprite && t.crown.sprite && t.domainMark);
            bool sockets = a.sockets.Length == 6 && a.sockets.All(t => t && ((RectTransform)t.transform).rect.size == Vector2.one * 132);
            if (!tiles || !sockets || !a.compareTip || !a.itemTip || !a.itemTip.frame.sprite || !a.itemTip.hudCandidate ||
                a.compareTip.Rect.rect.width != 590 || a.filters.Length != 7 || !a.salvage.fill || !a.root)
                throw new InvalidOperationException("Incomplete serialized Inventory bindings");
            Debug.Log("[InventoryBuild] PASS tiles=12 sockets=6 filters=7 tips=2 widths=176/132/590");
        }

        public static void Player()
        {
            RequireInventory();
            const string core = "Assets/Gravemarch/Core/Scenes/";
            // Keep the authored night map available to the isolated lighting check.
            // Build settings and the normal release's scene list belong to Core.
            var scenes = new[] { core + "Boot.unity" }.Concat(Directory.GetFiles("Assets/Gravemarch/World/Scenes",
                    "*.unity", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal))
                .Concat(new[] { core + "GM_StandIn_Battle.unity", core + "GM_StandIn_Map.unity",
                    "Assets/Gravemarch/World/Archive/Conquest_Harrowmark_C.unity" }).ToArray();
            const string path = "Builds/Player_step8_inventory/Gravemarch.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, target = BuildTarget.StandaloneWindows64,
                locationPathName = path, extraScriptingDefines = new[] { "GM_DEBUG" }, options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                throw new InvalidOperationException("Inventory player build " + report.summary.result);
            Debug.Log("[InventoryBuild] PASS player=" + path + " errors=0");
        }

        static void RequireInventory()
        {
            if (!Gear.ItemsEnabled)
                throw new InvalidOperationException("The Inventory proof requires a revision with Inventory enabled.");
        }
    }
}
