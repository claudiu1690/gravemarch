#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI harness: fills GameState with fake data and renders every screen of GMUIRoot.prefab to
/// docs/shots/ui2/ at 1920x1080, through a camera (batch mode has no screen).
///   Tools/RunUnity.ps1 -Method GMUIHarness.BuildAndShoot   (rebuild the prefab, then shoot)
///   Tools/RunUnity.ps1 -Method GMUIHarness.Shoot           (shoot the prefab as it is)
/// The pictures behind the map and battle HUD are still renders of our own world (docs/shots/world), not live gameplay.
public static class GMUIHarness
{
    const string Out = "docs/shots/ui9";
    static Camera cam;
    static GMUIRoot root;
    static Image stage;
    static StringBuilder notes;

    public static void BuildAndShoot()
    {
        GMUIBuilder.Build();
        Shoot();
    }

    public static void Shoot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Out);
        foreach (var old in Directory.GetFiles(Out, "*.png")) if (!Path.GetFileName(old).StartsWith("before_")) File.Delete(old);
        notes = new StringBuilder("Gravemarch UI shots (fake GameState from GMUIFake; the pictures behind the map and battle HUD are still renders of our own world from docs/shots/world, not live gameplay)\n\n");
        cam = GMUIShots.MakeCamera(Color.black);

        var stageCanvas = GMUIShots.MakeCanvas(cam);
        stageCanvas.name = "Harness_Stage"; stageCanvas.sortingOrder = 0; stageCanvas.planeDistance = 20;
        stage = new GameObject("Stage_Plate", typeof(RectTransform)).AddComponent<Image>();
        stage.transform.SetParent(stageCanvas.transform, false);
        stage.rectTransform.anchorMin = stage.rectTransform.anchorMax = stage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var fit = stage.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath);
        if (asset == null) { Debug.LogError("[GMUI] no prefab at " + GMUIBuilder.PrefabPath); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5; root.canvas.sortingOrder = 100;
        // start from default options (earlier editor runs may have left test values in the editor PlayerPrefs)
        PlayerPrefs.DeleteKey("gm.volume"); PlayerPrefs.DeleteKey("gm.vsync"); PlayerPrefs.DeleteKey("gm.dmgnum");
        root.Init();
        GMUIFake.Fill();
        GMPauseScreen.Keystones = () => new List<string> { "Bloodprice" };

        // ---- Title colour options, Title, Options, Credits
        Stage(null);
        GameState.Flow = FlowState.Title; root.Apply(FlowState.Title);
        root.title.gameObject.SetActive(false);
        var options = GMUIBuilder.BuildLogoOptions(root.transform);
        foreach (var tr in options.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;
        Capture("00_logo_options", "Three colour options for the Gravemarch title; A (aged gold) is the one used");
        Object.DestroyImmediate(options);

        Shot("01_title", FlowState.Title, "Title: New Game, Options, Credits, Quit");
        GameState.HasSave = true; root.title.Refresh();
        Shot("01b_title_continue", FlowState.Title, "Title with a save: Continue above New Game");
        GameState.HasSave = false; root.title.Refresh();
        root.OpenOptions();
        Shot("02_options_from_title", FlowState.Title, "Options opened from the title");
        root.OpenCredits();
        Shot("03_credits", FlowState.Title, "Credits");
        root.CloseOverlays();

        // ---- Create Hero
        // flush the editor-only slider rebuild callbacks first: they would write the build-time slider values into the draft
        root.Apply(FlowState.CreateHero); Canvas.ForceUpdateCanvases(); GMUIFake.Fill();
        // the preview picture is Core's own hero-preview render from an earlier run, read from docs/shots/core2
        string heroFile = "docs/shots/core2/02_preview_default.png";
        if (File.Exists(heroFile))
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(heroFile));
            var rt = new RenderTexture(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            GameState.HeroPreviewRT = rt;
        }
        Shot("04_create_hero", FlowState.CreateHero, "Create Hero (the preview is Core's hero-preview render from docs/shots/core2, standing in for the live HeroPreviewRT)");
        GameState.HeroPreviewRT = null;

        // ---- Conquest map overlay
        Stage("wide_02_full_mid_5held_1selected.png");
        Shot("05_map_lord_two_sigils", FlowState.ConquestMap, "Map over World\u2019s wide still: a Lord province on the east side selected, panel on the right as always; one starting skill chosen from two, danger 2, two Sigils (arrows)");
        GameState.SelectedProvinceId = "cold_harrow";
        Shot("06_map_held_province", FlowState.ConquestMap, "Map: one of your own provinces selected");
        GameState.SelectedProvinceId = null;
        Shot("07_map_nothing_selected", FlowState.ConquestMap, "Map: nothing selected, all 20 tags visible");
        GameState.SelectedProvinceId = "rimewatch"; GameState.Sigils.RemoveAt(1); GameState.ProvinceDepth = 4;
        Shot("07b_map_elite_one_sigil", FlowState.ConquestMap, "Map: an Elite province on the west side selected, panel on the right; danger 4, one Sigil (no arrows)");
        GameState.SelectedProvinceId = "pale_keep";
        Shot("07c_map_boss_locked", FlowState.ConquestMap, "Map: the locked Boss province selected");
        GMUIFake.Fill();
        GameState.SelectedProvinceId = "redwater";

        // ---- Battle HUD: a march (road objective and the objective pointer), then holds
        Stage("battle_04_gameplay_chapel.png");
        GameState.ProvinceName = "Blackfen"; GameState.BattleKind = "March"; GameState.ObjectiveText = "MARCH TO THE HEX SHRINE"; GameState.Objective01 = 0.42f; GameState.ObjectiveTimeLeft = 0;
        GameState.HasObjectivePoint = true; GameState.ObjectivePoint = new Vector3(520, 330, 0);
        Shot("08a_battle_march_site_on_screen", FlowState.Battle, "March: road objective at 42 percent, the site marker on screen (harness: ObjectivePoint is in canvas units)", () => root.objectiveMarker.Refresh());
        GameState.ObjectivePoint = new Vector3(4000, -300, 0); GameState.Objective01 = 0.15f;
        Shot("08b_battle_march_pointer_right", FlowState.Battle, "March: site off screen to the right, edge pointer", () => root.objectiveMarker.Refresh());
        GameState.ObjectivePoint = new Vector3(-2500, -3000, 0); GameState.Objective01 = 0.8f;
        Shot("08c_battle_march_pointer_behind", FlowState.Battle, "March: site behind and to the left, pointer clamped above the skill bar", () => root.objectiveMarker.Refresh());
        GameState.ObjectivePoint = new Vector3(-1500, 3000, 0);
        Shot("08d_battle_march_pointer_up_left", FlowState.Battle, "March: site up and left, pointer clamped below the objective plate", () => root.objectiveMarker.Refresh());
        // ---- Ambush feedback over the fen, a dark scene and two bright stand-ins
        GameState.Objective01 = 0.55f; GameState.ObjectivePoint = new Vector3(600, 3000, 0);
        string[] scenes = { "fen", "dark", "snow", "fire" };
        for (int i = 0; i < scenes.Length; i++)
        {
            Stage("march_03_mid_road.png"); Wash(i == 1 ? new Color(0, 0, 0.04f, 0.72f) : i == 2 ? new Color(0.92f, 0.95f, 1f, 0.62f) : i == 3 ? new Color(1f, 0.5f, 0.12f, 0.55f) : Color.clear);
            GameState.ObjectiveText = "BREAK THE AMBUSH"; GameState.HasObjectivePoint = false;
            root.Apply(FlowState.Battle); root.banner.ShowNow("AMBUSH", "The dead bar the road. Break them to march on.");
            Shot("09m_ambush_" + scenes[i], FlowState.Battle, "Ambush starts (" + scenes[i] + (i > 1 ? ", a colour wash standing in for World's scene" : "") + "): crimson objective plate mid-pulse, crimson banner", () => { root.battle.SetPulse(0.2f, true); root.objectiveMarker.Refresh(); });
            GameState.ObjectiveText = "MARCH TO THE HEX SHRINE"; GameState.HasObjectivePoint = true;
            root.banner.ShowNow("THE ROAD IS OPEN", "March on.");
            Shot("09n_road_open_" + scenes[i], FlowState.Battle, "Ambush broken (" + scenes[i] + "): plate back to indigo with a gold flash, gold banner, pointer back", () => { root.battle.SetPulse(0.2f, false); root.objectiveMarker.Refresh(); });
            root.banner.Hide();
        }
        Wash(Color.clear);
        // the longest objective lines Core can send at a march site, plus damage numbers aimed at the HUD plates
        string[] longest = { "BREAK THE GUARDIANS OF THE FROST ARMOURY", "BREAK THE GUARDIANS OF THE GREAT FORGE", "BREAK THE GUARDIANS OF THE IRON SHRINE" };
        for (int i = 0; i < longest.Length; i++)
        {
            GameState.ObjectiveText = longest[i]; GameState.HasObjectivePoint = true; GameState.ObjectivePoint = new Vector3(300, 200, 0);
            root.Apply(FlowState.Battle); root.damageNumbers.Clear(); root.damageNumbers.show = true;
            root.damageNumbers.Spawn(new Vector3(-1500, 800, 0), 64, true); root.damageNumbers.Spawn(new Vector3(-900, 950, 0), 31, false);
            root.damageNumbers.Spawn(new Vector3(-200, -900, 0), 48, false); root.damageNumbers.Spawn(new Vector3(700, 300, 0), 22, false);
            root.damageNumbers.Tick(0.14f);
            Shot("09p_long_objective_" + i, FlowState.Battle, "Longest site objective (" + longest[i] + ") inside its plate; four damage numbers, two aimed at the top-left plates and one at the skill bar, pushed clear", () => root.objectiveMarker.Refresh());
        }
        root.damageNumbers.Clear();
        GMUIFake.Fill();

        // ---- New direction (round 9): auto-fire bar and the Lord's Sigil, over World's high top-down render
        Stage("battle_00_top_down_clean.png");
        GameState.ProvinceName = "Cold Harrow"; GameState.ObjectiveText = "HOLD THE FIELD"; GameState.BattleKind = "Hold";
        GameState.HasLordSigil = false; GameState.LordSigil01 = 0f; GameState.HasObjectivePoint = false;
        Shot("20_sigil_locked", FlowState.Battle, "High camera: auto-fire skill bar (no key labels), Lord's Sigil slot locked");
        GameState.ObjectiveText = "DEFEAT THE LORD OF COLD HARROW"; GameState.Objective01 = 0.1f; GameState.ObjectiveTimeLeft = 0;
        GameState.BossName = "The Lord of Cold Harrow"; GameState.Boss01 = 0.81f;
        root.Apply(FlowState.Battle); root.damageNumbers.Clear(); root.damageNumbers.show = true;
        root.damageNumbers.Spawn(new Vector3(60, 980, 0), 333, true); root.damageNumbers.Spawn(new Vector3(-500, 900, 0), 41, false); root.damageNumbers.Spawn(new Vector3(300, 100, 0), 57, false);
        root.damageNumbers.Tick(0.14f);
        Shot("21_lord_duel", FlowState.Battle, "The duel: boss bar at the top centre; two damage numbers aimed at the bar are pushed below it", () => root.objectiveMarker.Refresh());
        root.damageNumbers.Clear();
        GameState.BossName = null; GameState.Boss01 = -1f; GameState.ObjectiveText = "HOLD THE FIELD"; GameState.Objective01 = 0.6f;
        GameState.HasLordSigil = true; GameState.LordSigil01 = 1f;
        Shot("22_sigil_ready", FlowState.Battle, "Sigil owned and ready: bone sigil, gold ring, READY, key R / RMB");
        GameState.LordSigil01 = 0.35f;
        Shot("23_sigil_cooldown", FlowState.Battle, "Sigil on cooldown at 35 percent: dark sweep and a partly filled ring");
        Wash(new Color(0.92f, 0.95f, 1f, 0.6f)); GameState.LordSigil01 = 1f;
        GameState.BossName = "The Lord of Cold Harrow"; GameState.Boss01 = 0.4f;
        Shot("24_duel_bright_scene", FlowState.Battle, "Duel and ready Sigil over a bright wash (stand-in for a snow scene)", () => root.objectiveMarker.Refresh());
        Wash(Color.clear);
        GMUIFake.Fill(); GameState.HasLordSigil = true; GameState.LordSigil01 = 1f;

        Stage("battle_00_top_down_clean.png");
        GameState.ProvinceName = "Brandholt"; GameState.HasObjectivePoint = false;
        GameState.CarriedSigilId = "frost_verdict"; GameState.LordSigil01 = 0.4f; GameState.AutoAim = false; GameState.FlaskFill01 = 0.25f; GameState.Flasks = 1;
        Shot("25_hud_frost_sigil_autoaim_off", FlowState.Battle, "HUD: carried Frost Sigil on cooldown in the centre slot, auto-aim off (dimmed), flask a quarter refilled", () => root.objectiveMarker.Refresh());
        GMUIFake.Fill();
        Shot("26_hud_sigil_ready_autoaim_on", FlowState.Battle, "HUD: carried Bone Sigil ready, auto-aim on, flask 60 percent refilled, no ultimate dial", () => root.objectiveMarker.Refresh());

        // ---- Battle HUD
        Stage("battle_04_gameplay_chapel.png");
        root.objectiveMarker.Refresh();
        Shot("08_battle_hud", FlowState.Battle, "Battle HUD: flasks, six skills, ultimate ready, charges, objective, level on the experience line");

        GameState.BossName = "Abbot of the Pale Court"; GameState.Boss01 = 0.62f; GameState.Ultimate01 = 0.35f;
        GameState.Objective01 = 0.9f; GameState.ObjectiveTimeLeft = 14;
        root.Apply(FlowState.Battle);
        root.banner.ShowNow("An Elite Rises", "Abbot of the Pale Court");
        SpawnHorde();
        Shot("09_battle_elite_banner_numbers", FlowState.Battle, "Battle HUD with the elite bar, a banner and damage numbers from 90 simulated hits (merged and capped)");
        root.banner.Hide(); root.damageNumbers.Clear();

        GameState.Hp = 210; GameState.Flasks = 0; GameState.DodgeCharges = 0; GameState.Boss01 = -1f; GameState.Ultimate01 = 0.8f;
        foreach (var s in GameState.Skills) s.cooldown01 = s.id == "arc" ? 0f : 0.2f + 0.15f * GameState.Skills.IndexOf(s);
        Shot("10_battle_low_health_cooldowns", FlowState.Battle, "Battle HUD at low health with skills on cooldown and no charges left");
        GMUIFake.Fill();

        // ---- Level-up: the pop-up midway, then landed
        GameState.Flow = FlowState.LevelUp; root.Apply(FlowState.LevelUp);
        root.levelUp.Show(GMUIFake.Cards(0));
        Shot("11a_levelup_popup_midway", FlowState.LevelUp, "Level-up 0.30 s into the staggered pop-up (rise, scale, fade)", () => root.levelUp.Evaluate(0.30f));
        Shot("11b_levelup_popup_glint", FlowState.LevelUp, "Level-up 0.62 s in: first cards landed, the glint crossing the frames", () => root.levelUp.Evaluate(0.62f));
        Shot("11c_levelup_cards", FlowState.LevelUp, "Level-up landed: skill level, new skill, rune", () => root.levelUp.Evaluate(5f));
        root.levelUp.Show(GMUIFake.Cards(1));
        Shot("12_levelup_evolution_keystone", FlowState.LevelUp, "Level-up landed: evolution, keystone, rune", () => root.levelUp.Evaluate(5f));

        // ---- Pause, Options from pause
        Shot("13_pause", FlowState.Paused, "Pause with the build sheet");
        root.OpenOptions();
        Shot("14_options_from_pause", FlowState.Paused, "Options opened from pause");
        root.CloseOverlays();

        // ---- Province result: the reveal midway, then finished; then the defeat
        GameState.Flow = FlowState.Result; root.Apply(FlowState.Result);
        root.result.Show(GMUIFake.Result(true));
        Shot("15a_result_won_reveal", FlowState.Result, "Province taken, 0.50 s into the reveal (crest landed, stamp slamming in)", () => root.result.Evaluate(0.50f));
        Shot("15b_result_won_counting", FlowState.Result, "Province taken, 1.55 s in (reward shown, stats counting up, damage bar starting)", () => root.result.Evaluate(1.55f));
        Shot("15c_result_won", FlowState.Result, "Province taken, finished", () => root.result.Evaluate(6.3f));
        root.result.Show(GMUIFake.Result(true, "Blackfen", Domain.Hex, "March", "the Hex Shrine"));
        Shot("15d_result_won_march", FlowState.Result, "Province taken by a march: the line names the road and the site", () => root.result.Evaluate(6.3f));
        root.result.Show(GMUIFake.Result(false));
        Shot("16_result_lost", FlowState.Result, "Defeat in a hold, finished", () => root.result.Evaluate(6.3f));
        root.result.Show(GMUIFake.Result(true, "Blackfen", Domain.Hex, "March", ""));
        Shot("15e_result_won_march_no_site", FlowState.Result, "Province taken by a march when Core sends no site name (fallback wording)", () => root.result.Evaluate(6.3f));
        root.result.Show(GMUIFake.Result(false, "Blackfen", Domain.Hex, "March", "the Hex Shrine"));
        Shot("16b_result_lost_march", FlowState.Result, "Defeat on a march, finished", () => root.result.Evaluate(6.3f));

        // ---- War Belt in a crowd, then the alternative way of showing the automatic abilities
        Stage("stage_crowd_crop.png");
        GMUIFake.Fill(); GameState.ProvinceName = "Marrowgate"; GameState.Kills = 1904; GameState.RunTime = 247; GameState.Level = 9; GameState.Hp = 198; GameState.HpMax = 416;
        GameState.Skills.Add(new SkillView { id = "skulls", name = "Marrow Shards", domain = Domain.Bone, level = 1, cooldown01 = 0.5f });
        Shot("30_after_war_belt_crowd", FlowState.Battle, "AFTER: the War Belt over a crop of the real 100-alive frame (docs/shots/round15/deep_pale/06_crowd_100.png). Centre: Sigil, flask, roll with keys. Sides: automatic abilities as round sockets; the third one is shown mid-flash.", () => { root.objectiveMarker.Refresh(); root.battle.slots[2].SetFlash(0.08f); });
        root.gameObject.SetActive(false);
        GMUIBuilder.AltAbilityLanes = true;
        var alt = GMUIBuilder.BuildRoot();
        GMUIBuilder.AltAbilityLanes = false;
        var main = root; root = alt;
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5; root.canvas.sortingOrder = 100;
        Shot("31_alternative_charge_lanes", FlowState.Battle, "ALTERNATIVE (mock-up, not in the prefab): the automatic abilities as charge lanes, a bar per ability that fills until it fires.", () => { root.objectiveMarker.Refresh(); root.battle.slots[2].SetFlash(0.08f); });
        Object.DestroyImmediate(alt.gameObject);
        root = main; root.gameObject.SetActive(true);
        File.WriteAllText(Out + "/README.txt", notes.ToString());
        Debug.Log("[GMUI] harness done");
    }

    static void Stage(string sprite)
    {
        var s = sprite != null ? GMUIBuilder.WorldPlate(sprite) : null;
        stage.gameObject.SetActive(s != null);
        if (s == null) return;
        stage.sprite = s;
        stage.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / s.rect.height;
    }

    static Image wash;

    /// A flat colour over the stage picture: a stand-in for brighter or darker scenes until World's renders exist.
    static void Wash(Color c)
    {
        if (wash == null)
        {
            wash = new GameObject("Stage_Wash", typeof(RectTransform)).AddComponent<Image>();
            wash.transform.SetParent(stage.transform.parent, false);
            wash.rectTransform.anchorMin = Vector2.zero; wash.rectTransform.anchorMax = Vector2.one; wash.rectTransform.offsetMin = wash.rectTransform.offsetMax = Vector2.zero;
        }
        wash.color = c; wash.gameObject.SetActive(c.a > 0f);
    }

    static void SpawnHorde()
    {
        var dn = root.damageNumbers;
        dn.show = true;
        Random.InitState(7);
        // eight packs of enemies, each hit seven times within the merge window: seven hits become one number per pack
        for (int pack = 0; pack < 8; pack++)
        {
            var p = new Vector3(-1500 + pack * 420 + Random.Range(-60f, 60f), -100 + Random.Range(-380f, 380f), 0);
            for (int h = 0; h < 7; h++) dn.Spawn(p + new Vector3(Random.value, Random.value, 0), Random.Range(18f, 64f), pack == 3 && h == 2);
        }
        // thirty-four scattered single hits: more than the pool has room for, so the overflow is dropped
        for (int i = 0; i < 34; i++)
            dn.Spawn(new Vector3(Random.Range(-1700f, 1700f), Random.Range(-520f, 420f), 0), Random.Range(12f, 48f), i % 17 == 0);
        dn.Tick(0.14f);
    }

    static void Shot(string name, FlowState flow, string note, System.Action after = null)
    {
        GameState.Flow = flow;
        root.Apply(flow);
        if (root.battle.gameObject.activeInHierarchy) root.battle.Refresh();
        if (root.map.gameObject.activeInHierarchy) root.map.Refresh();
        if (root.createHero.gameObject.activeInHierarchy) root.createHero.Load();
        if (root.pause.gameObject.activeInHierarchy) root.pause.Refresh();
        if (root.options.gameObject.activeInHierarchy) root.options.Load();
        for (int pass = 0; pass < 3; pass++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var lg in root.GetComponentsInChildren<LayoutGroup>(false)) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)lg.transform);
        }
        if (root.map.gameObject.activeInHierarchy) root.map.Refresh();
        after?.Invoke();
        Capture(name, note);
    }

    static void Capture(string name, string note)
    {
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note);
    }
}
#endif
