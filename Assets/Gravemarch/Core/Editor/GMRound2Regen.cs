using System;
using Gravemarch.WorldEditor;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMRound2Regen
    {
        public static void Run()
        {
            Step("GMSceneryPackRebind.Run", GMSceneryPackRebind.Run);
            Step("AssetDatabase.SaveAssets", AssetDatabase.SaveAssets);
            Step("AssetDatabase.Refresh", () => AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport));
            Debug.Log("[Round2Regen] Complete");
        }

        static void Step(string name, Action run)
        {
            Debug.Log("[Round2Regen] " + name);
            run();
        }
    }
}
