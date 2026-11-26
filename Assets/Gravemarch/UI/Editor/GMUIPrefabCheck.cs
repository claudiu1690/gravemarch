#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// Gravemarch UI: lists every UI component field in GMUIRoot.prefab that is left empty (null object reference or an
/// array holding nulls), so a build never ships with an unwired HUD part. Writes docs/ui_prefab_check.txt.
///   Tools/RunUnity.ps1 -Method GMUIPrefabCheck.Run   (or PlacesAndCheck: rebuild, shoot the places, then check)
public static class GMUIPrefabCheck
{
    public static void PlacesAndCheck() { GMUIHarnessPlaces.BuildAndShoot(); Run(); }

    public static void Run()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath);
        var lines = new List<string>();
        int fields = 0;
        foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) { lines.Add("MISSING SCRIPT"); continue; }
            var t = mb.GetType();
            if (!t.Name.StartsWith("GM")) continue;
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (f.IsNotSerialized) continue;
                var v = f.GetValue(mb);
                if (typeof(Object).IsAssignableFrom(f.FieldType))
                {
                    fields++;
                    if (!(v as Object)) lines.Add(Path(mb.transform) + "  " + t.Name + "." + f.Name + " is empty");
                }
                else if (f.FieldType.IsArray && typeof(Object).IsAssignableFrom(f.FieldType.GetElementType()) && v is System.Array arr)
                {
                    fields++;
                    int empty = 0; foreach (var o in arr) if (!(o as Object)) empty++;
                    if (empty > 0) lines.Add(Path(mb.transform) + "  " + t.Name + "." + f.Name + ": " + empty + " of " + arr.Length + " empty");
                }
            }
        }
        lines.Insert(0, "GMUIRoot.prefab: " + fields + " object fields checked, " + lines.Count + " empty (some are optional by design; see ui_state notes)");
        File.WriteAllLines("docs/ui_prefab_check.txt", lines);
        Debug.Log("[GMUI] prefab check: " + lines[0]);
    }

    /// Round 22: rebuild, then show the level-up 15 times the way the game does (the screen is re-enabled, which snaps the
    /// cards to the start of their pop-up, then Show) and log where the cards land each time.
    public static void BuildAndDrift()
    {
        GMUIBuilder.Build(); Run();
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath));
        var root = go.GetComponent<GMUIRoot>(); root.Init(); GMUIFake.Fill();
        var lu = root.levelUp; var lines = new List<string>();
        for (int k = 1; k <= 15; k++)
        {
            GameState.ChoiceKind = k == 6 ? "altar" : k == 11 ? "guard" : "";
            var cards = GMUIFake.Cards(0); if (k == 11) cards.RemoveAt(2);
            lu.Evaluate(0f);                 // what OnEnable does
            lu.Show(cards); lu.Evaluate(5f);   // landed
            lines.Add($"level-up {k,2} ({(GameState.ChoiceKind == "" ? "cards" : GameState.ChoiceKind)}): " + string.Join("; ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(lu.cards, c => c.gameObject.activeSelf), c => { var r = (RectTransform)c.transform; return $"x {r.anchoredPosition.x:0} y {r.anchoredPosition.y:0}"; })));
        }
        GameState.ChoiceKind = "";
        File.WriteAllLines("docs/ui_levelup_drift.txt", lines);
        Debug.Log("[GMUI] drift check written");
    }

    static string Path(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
#endif
