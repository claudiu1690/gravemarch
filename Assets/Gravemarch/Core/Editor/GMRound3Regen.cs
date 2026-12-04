using System;
using System.IO;
using System.Linq;
using Gravemarch.WorldEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.CoreEditor
{
    public static class GMRound3Regen
    {
        public static void Run()
        {
            MarchFieldCapture.InEditorScenes(() =>
            {
                Save("Battle_Scorchmoor", scene =>
                {
                    var field = scene.GetRootGameObjects().Single(root => root.GetComponent<BattleMarkers>());
                    var profile = HeathBuilder.ApplyScorchmoorLighting(field.transform);
                    AssetDatabase.SaveAssetIfDirty(profile);
                });
                Save("Battle_CinderSeat", _ => R35FieldSeat.ApplyFurnaceHaze());
            });
            Debug.Log("[Round3Regen] Complete");
        }

        static void Save(string name, Action<Scene> apply)
        {
            Debug.Log("[Round3Regen] Apply lighting to " + name);
            var scene = EditorSceneManager.OpenScene(WorldKit.SceneDir + name + ".unity");
            apply(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + scene.path);
            Debug.Log("[Round3Regen] Saved " + name);
        }
    }
}
