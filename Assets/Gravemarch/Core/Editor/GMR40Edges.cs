using System;
using System.IO;
using System.Linq;
using Gravemarch.WorldEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.CoreEditor
{
    public static class GMR40Edges
    {
        // A second survey can start from fields already dressed by a previous After run.
        // Remove only our generated roots before Core A packages the new baseline.
        public static void ClearForBaseline()
        {
            if (!Application.isBatchMode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("ClearForBaseline requires a clean batch editor.");
            foreach (var field in R40Edges.Fields)
            {
                var scene = EditorSceneManager.OpenScene(R40Edges.ScenePath(field), OpenSceneMode.Single);
                var root = scene.GetRootGameObjects().SingleOrDefault(o => o.name == R40Edges.Root);
                if (!root) continue;
                UnityEngine.Object.DestroyImmediate(root);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
                Debug.Log("[Edges] cleared previous edge " + field);
            }
        }

        // Also usable after another preparation has already generated the Gate and the edges.
        public static void Player()
        {
            foreach (var field in R40Edges.Fields)
            {
                var scene = EditorSceneManager.OpenScene(R40Edges.ScenePath(field), OpenSceneMode.Single);
                R40Edges.Validate(scene);
            }
            GMCoreBuild.BuildExe(false, "Builds/Player_r40_edges/Gravemarch.exe");
            Debug.Log("[Edges] proof player built");
        }
    }
}
