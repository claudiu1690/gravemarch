using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravemarch.Core.Editor
{
    public static class GMAudioR37Quick
    {
        public static void Player()
        {
            CheckOwnerPlayer();
            GMAudioAudit.Check();
            CheckMenu();
            CheckOwnerPlayer();
            Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_r37_quick/Gravemarch.exe");
        }

        internal static void CheckOwnerPlayer()
        {
            foreach (var process in System.Diagnostics.Process.GetProcessesByName("Gravemarch"))
            using (process)
            {
                string path = process.MainModule?.FileName;
                if (string.IsNullOrEmpty(path) ||
                    path.StartsWith(@"E:\Projects\Gravemarch\Build\", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith(@"E:\Projects\Gravemarch\Build_previous\", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Owner player running or executable path unavailable.");
            }
        }

        public static void CheckMenu()
        {
            var root = PrefabUtility.LoadPrefabContents("Assets/Gravemarch/UI/GMUIRoot.prefab");
            var calls = new List<string>();
            var rows = new List<string> { "Control | click | pointer enter | input" };
            GMAudio.EditorCueRequested += calls.Add;
            try
            {
                // The prefab includes inactive screens and tag/card instances which are rebound at runtime.
                GMAudioButton.Bind(root.transform);
                var pointer = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    var selectable = t.GetComponent<Selectable>();
                    var hold = t.GetComponent<GMHoldButton>();
                    var tile = t.GetComponent<GMItemTile>();
                    var feedback = t.GetComponent<GMAudioHover>();
                    string path = AnimationUtility.CalculateTransformPath(t, root.transform);
                    if (!feedback)
                    {
                        if (selectable is Button || selectable is Toggle || selectable is Slider || hold || tile)
                            throw new InvalidOperationException("Unbound control " + path);
                        continue;
                    }
                    // Exercise the available state of each control on this disposable prefab copy.
                    if (selectable) selectable.interactable = true;
                    if (hold) hold.interactable = true;
                    calls.Clear();
                    feedback.OnPointerEnter(pointer);
                    feedback.OnPointerEnter(pointer);
                    Verify(calls, "hover", path);
                    feedback.OnPointerExit(pointer);
                    calls.Clear();
                    string activation = "hover only";
                    if (feedback is GMAudioButton button)
                    {
                        button.OnPointerClick(pointer);
                        Verify(calls, "click", path);
                        calls.Clear();
                        button.OnSubmit(pointer);
                        Verify(calls, "click", path);
                        activation = "pointer / submit";
                    }
                    else if (hold)
                    {
                        hold.seconds = -1f;
                        hold.OnPointerDown(pointer);
                        typeof(GMHoldButton).GetMethod("Update", System.Reflection.BindingFlags.Instance |
                            System.Reflection.BindingFlags.NonPublic).Invoke(hold, null);
                        Verify(calls, "click", path);
                        activation = "hold completion";
                    }
                    rows.Add($"{path} | {(calls.Count > 0 ? calls[0] : "-")} | hover | {activation}");
                }
                rows.Sort(1, rows.Count - 1, StringComparer.Ordinal);
                var dir = "docs/shots/round37/quick/sound";
                Directory.CreateDirectory(dir);
                File.WriteAllLines(Path.Combine(dir, "menu_controls.txt"), rows);
                Debug.Log($"R37 menu audio OK | {rows.Count - 1} controls");
            }
            finally
            {
                GMAudio.EditorCueRequested -= calls.Add;
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void Verify(List<string> calls, string expected, string path)
        {
            if (calls.Count != 1 || calls[0] != expected)
                throw new InvalidOperationException($"{path} expected one {expected}, got [{string.Join(", ", calls)}]");
        }
    }
}
