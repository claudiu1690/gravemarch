#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI round 17: the HUD in the three-act battles (event pips, shrine prompt and marker, Act banner, Warden bar).
///   Tools/RunUnity.ps1 -Method GMUIHarnessActs.BuildAndShoot
/// Output: docs/shots/round17/hud_acts_*.png. Event times are Core's timeline (docs/core_state_r17.md); the rest is fake data.
public static class GMUIHarnessActs
{
    const string Out = "docs/shots/round17";
    static Camera cam;
    static GMUIRoot root;
    static Image stage;
    static StringBuilder notes = new StringBuilder();

    public static void BuildAndShoot() { GMUIBuilder.Build(); Shoot(); }

    public static void Shoot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Out);
        cam = GMUIShots.MakeCamera(Color.black);
        var stageCanvas = GMUIShots.MakeCanvas(cam); stageCanvas.sortingOrder = 0; stageCanvas.planeDistance = 20;
        stage = new GameObject("Stage_Plate", typeof(RectTransform)).AddComponent<Image>();
        stage.transform.SetParent(stageCanvas.transform, false);
        stage.rectTransform.anchorMin = stage.rectTransform.anchorMax = stage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        stage.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        var s = GMUIBuilder.WorldPlate("battle_04_gameplay_chapel.png");
        stage.sprite = s; stage.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / s.rect.height;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath));
        root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5; root.canvas.sortingOrder = 100;
        root.Init();
        GMUIFake.Fill();
        GameState.BattleKind = "Hold"; GameState.ObjectiveText = "HOLD THE FIELD"; GameState.HasObjectivePoint = false;

        // battle 1 of a map: no archers
        Events(false); At(75f); GameState.ActIndex = 1;
        Shot("hud_acts_battle1_pips", "Battle 1 at 1:15: pips for the captain (passed), shrine, Warden, surge, second shrine, elites and the end; the next one named under its pip. No archers.");
        At(150f);
        Shot("hud_acts_battle1_pips_later", "Battle 1 at 2:30: three pips passed and dimmed, the Warden next");
        // battle 2: archer packs at 2:30, 4:30, 5:15
        Events(true); At(75f);
        Shot("hud_acts_battle2_pips", "Battle 2 at 1:15: the same with archer pips at 2:30, 4:30 and 5:15");

        // Act II starts: banner and the Warden's bar
        At(181f); GameState.ActIndex = 2; GameState.BossName = "The Warden"; GameState.Boss01 = 0.92f;
        root.Apply(FlowState.Battle); root.banner.ShowNow("ACT II", "The Warden comes");
        Shot("hud_acts_act2_banner_warden", "3:01, Act II: the banner and the Warden's bar (the existing boss bar)");
        root.banner.Hide(); GameState.BossName = null; GameState.Boss01 = -1f;

        // Act II, the second shrine is open: prompt under the objective and the marker
        At(283f); GameState.ShrineActive = true; GameState.ShrineKills = 17; GameState.ShrineNeed = 25; GameState.ShrineTimeLeft = 32f;
        GameState.HasObjectivePoint = true; GameState.ObjectivePoint = new Vector3(3200, -400, 0);
        Shot("hud_acts_act2_shrine", "4:43, Act II, shrine open: \"Shrine: 17 / 25 kills\" with its time left; the shrine is off screen to the right (edge marker)", () => root.objectiveMarker.Refresh());
        GameState.ObjectivePoint = new Vector3(520, 120, 0);
        Shot("hud_acts_act2_shrine_onscreen", "The same with the shrine on screen: the marker over it says SHRINE", () => root.objectiveMarker.Refresh());
        GameState.ShrineActive = false; GameState.HasObjectivePoint = false;

        File.AppendAllText(Out + "/README.txt", "\n" + notes.ToString());
        Debug.Log("[GMUI] acts harness done");
    }

    static void Events(bool archers)
    {
        var list = new List<(float, string)> { (60, "Captain"), (105, "Shrine"), (180, "Warden"), (240, "Surge"), (270, "Shrine"), (315, "Elites"), (360, "Ending") };
        if (archers) { list.Add((150, "Archers")); list.Add((270, "Archers")); list.Add((315, "Archers")); }
        list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
        GameState.EventTimes = new List<float>(); GameState.EventNames = new List<string>();
        foreach (var e in list) { GameState.EventTimes.Add(e.Item1); GameState.EventNames.Add(e.Item2); }
    }

    static void At(float t) { GameState.RunTime = t; GameState.ObjectiveTimeLeft = 360f - t; GameState.Objective01 = t / 360f; }

    static void Shot(string name, string note, System.Action after = null)
    {
        GameState.Flow = FlowState.Battle; root.Apply(FlowState.Battle);
        root.battle.Refresh(); root.objectiveMarker.Refresh();
        Canvas.ForceUpdateCanvases();
        after?.Invoke();
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note);
    }
}
#endif
