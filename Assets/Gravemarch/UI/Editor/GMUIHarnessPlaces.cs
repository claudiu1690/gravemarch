#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI round 21: Core C's places on the field (docs/core_c_state_r21.md section 3), shot with placeholder data:
/// place positions, counts and texts are test values. Stage: World's render, not live gameplay.
///   Tools/RunUnity.ps1 -Method GMUIHarnessPlaces.BuildAndShoot
public static class GMUIHarnessPlaces
{
    const string Out = "docs/shots/round21/ui";
    static Camera cam; static GMUIRoot root; static StringBuilder notes = new StringBuilder();

    public static void BuildAndShoot() { GMUIBuilder.Build(); Shoot(); }

    public static void Shoot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Out);
        cam = GMUIShots.MakeCamera(Color.black);
        cam.orthographic = false; cam.fieldOfView = 50f; cam.transform.position = new Vector3(0, 14f, -14f); cam.transform.rotation = Quaternion.Euler(45f, 0, 0);
        var sc = GMUIShots.MakeCanvas(cam); sc.sortingOrder = 0; sc.planeDistance = 20;
        var stage = new GameObject("Stage_Plate", typeof(RectTransform)).AddComponent<Image>();
        stage.transform.SetParent(sc.transform, false);
        stage.rectTransform.anchorMin = stage.rectTransform.anchorMax = stage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var fit = stage.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        var s = GMUIBuilder.WorldPlate("battle_00_top_down_clean.png"); stage.sprite = s; fit.aspectRatio = s.rect.width / s.rect.height;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath));
        root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 0.5f; root.canvas.sortingOrder = 100;
        root.Init();
        GMUIFake.Fill();
        GameState.ProvinceName = "Cold Harrow"; GameState.ObjectiveText = "HOLD THE FIELD"; GameState.BattleKind = "Hold";
        var pm = root.placeMarkers; pm.camOverride = cam; pm.harnessTime = 0f;
        GameState.HasObjectivePoint = false;

        // Act II: the Reliquary off to the right, the altar behind, a dark shrine up left, an urn near
        GameState.RunTime = 200f; GameState.ObjectiveTimeLeft = 160f; GameState.Objective01 = 200f / 360f;
        GameState.Places = new List<PlaceView>
        {
            new PlaceView { id = 1, kind = "reliquary", state = "guarded", label = "Reliquary", pos = new Vector3(48, 0, 6), edge = true, metres = 48 },
            new PlaceView { id = 2, kind = "altar", state = "dormant", label = "Altar", pos = new Vector3(-6, 0, -40), edge = true, metres = 40 },
            new PlaceView { id = 3, kind = "shrine", state = "dark", label = "Shrine", pos = new Vector3(-50, 0, 40), edge = true, metres = 64 },
            new PlaceView { id = 4, kind = "urn", state = "intact", label = "Urn", pos = new Vector3(5, 0, 4), edge = true, metres = 7 },
            new PlaceView { id = 5, kind = "urn", state = "intact", label = "Urn", pos = new Vector3(-30, 0, 2), edge = false, metres = 30 },
        };
        pm.Spawn("urn", new Vector3(-4, 0, -1), "+40 XP"); pm.Spawn("urn", new Vector3(2, 0, 2), "+1 flask");
        pm.harnessTime = 0.5f;
        Shot("places_edge_arrows", FlowState.Battle, "Act II: edge markers for the Reliquary (right), the altar (behind), a dark shrine (up left, dimmed) and a near urn on screen; two urn lines floating");

        // standing on the awake altar
        GameState.Places[1].state = "awake"; GameState.Places[1].pos = new Vector3(0, 0, -2); GameState.Places[1].metres = 1;
        GameState.AltarStanding = true; GameState.Altar01 = 0.6f;
        pm.Spawn("reliquary", new Vector3(8, 0, 4), "+2 Grave-iron"); pm.harnessTime = 0.9f;
        Shot("places_altar_ring", FlowState.Battle, "Standing on the awake altar: the ring at 60% over it; a Reliquary line floating");
        GameState.AltarStanding = false;

        // the Reaping, with the second shrine still open
        GameState.RunTime = 312f; GameState.ObjectiveTimeLeft = 48f; GameState.Objective01 = 312f / 360f;
        GameState.ReapingActive = true; GameState.ReapingKills = 412; GameState.ReapingIron = 6; GameState.ReapingTimeLeft = 48f;
        GameState.ShrineActive = true; GameState.ShrineKills = 21; GameState.ShrineNeed = 25; GameState.ShrineTimeLeft = 3f;
        GameState.Places = new List<PlaceView>();
        Shot("places_reaping", FlowState.Battle, "5:12: the Reaping tally under the objective (here under a shrine line that is about to close)");
        GameState.ShrineActive = false;
        Shot("places_reaping_alone", FlowState.Battle, "The Reaping tally alone");
        GameState.ReapingActive = false;

        // the altar's pacts and the guard call on the card screen
        // Core C's cards as FieldPlaces.OfferPacts builds them (a vault province: the Due names the vault)
        var cards = new List<CardView>
        {
            new CardView { kind = CardKind.Boon, title = "Pact of Blood", subtitle = "Altar pact", effect = "Lose 30% of your health now. Gain 2 levels.", footer = "", domain = Domain.Blood, rarity = 1 },
            new CardView { kind = CardKind.Boon, title = "Pact of the Due", subtitle = "Altar pact", effect = "Enemies hit 15% harder this battle. The vault\u2019s pieces are one rarity higher.", footer = "", domain = Domain.Hex, rarity = 1 },
            new CardView { kind = CardKind.Boon, title = "Walk Away", subtitle = "Leave the altar", effect = "Take no pact. The altar stays awake.", footer = "", domain = Domain.Iron, noDomain = true, rarity = 0 },
        };
        GameState.ChoiceKind = "altar";
        GameState.Flow = FlowState.LevelUp; root.Apply(FlowState.LevelUp); root.levelUp.Show(cards);
        Shot("places_altar_choice_v2", FlowState.LevelUp, "The altar's pacts on the card screen: the plate says The Altar and what a pact is", () => root.levelUp.Evaluate(5f));
        GameState.ChoiceKind = "guard";
        // Core C's guard call as Reaping.cs builds it (a lord province)
        var guard = new List<CardView>
        {
            new CardView { kind = CardKind.Boon, title = "Call the Lord\u2019s Guard", subtitle = "A harder last minute", effect = "Two more elites now. The lord drops one rarity higher.", footer = "", domain = Domain.Iron, noDomain = true, rarity = 2 },
            new CardView { kind = CardKind.Boon, title = "Let Them Sleep", subtitle = "Fight on as you are", effect = "No more elites. The reward stays as it is.", footer = "", domain = Domain.Iron, noDomain = true, rarity = 0 },
        };
        root.levelUp.Show(guard);
        Shot("places_guard_choice_v2", FlowState.LevelUp, "The lord's guard call on the card screen", () => root.levelUp.Evaluate(5f));
        GameState.ChoiceKind = "";

        // the end screen with the field lines
        var r = GMUIFake.Result(true);
        r.fieldLines = new List<string> { "Urns 7 / 12", "Shrines 2 / 2", "Reliquary opened", "Pact: Lose 30% of your health now. Gain 2 levels.", "The Reaping: 312 kills, +5 Grave-iron" };
        GameState.Flow = FlowState.Result; root.Apply(FlowState.Result); root.result.Show(r);
        Shot("places_result_field_lines", FlowState.Result, "The end screen: the field's lines between the damage bar and the buttons", () => root.result.Evaluate(6.3f));

        File.AppendAllText(Out + "/README.txt", "\n" + notes);
        Debug.Log("[GMUI] places harness done");
    }

    static void Shot(string name, FlowState flow, string note, System.Action after = null)
    {
        GameState.Flow = flow; root.Apply(flow);
        if (root.battle.gameObject.activeInHierarchy) { root.battle.Refresh(); root.objectiveMarker.Refresh(); }
        for (int i = 0; i < 2; i++) Canvas.ForceUpdateCanvases();
        after?.Invoke();
        if (root.placeMarkers.isActiveAndEnabled) root.placeMarkers.Tick();
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note);
    }
}
#endif
