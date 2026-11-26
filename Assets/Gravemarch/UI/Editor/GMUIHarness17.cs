#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI round 17 shots (bars, level-up header, card background options, numbers, pause, hover).
///   Tools/RunUnity.ps1 -Method GMUIHarness17.BuildAndShoot   (rebuild GMUIRoot.prefab, then shoot)
///   Tools/RunUnity.ps1 -Method GMUIHarness17.Shoot
/// Output: docs/shots/round17/ (full 1920x1080 frames; the zoomed crops are cut from them afterwards).
/// Card names come from the round 17 brief; their numbers are the brief's examples or placeholder test data, not live values.
public static class GMUIHarness17
{
    const string Out = "docs/shots/round17";
    static Camera cam;
    static GMUIRoot root;
    static Image stage;
    static StringBuilder notes;

    public static void BuildAndShoot() { GMUIBuilder.Build(); Shoot(); }

    public static void Shoot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Out);
        notes = new StringBuilder("Gravemarch UI round 17 shots (fake GameState; stage pictures are World's renders, not live gameplay)\n\n");
        cam = GMUIShots.MakeCamera(Color.black);
        var stageCanvas = GMUIShots.MakeCanvas(cam);
        stageCanvas.name = "Harness_Stage"; stageCanvas.sortingOrder = 0; stageCanvas.planeDistance = 20;
        stage = new GameObject("Stage_Plate", typeof(RectTransform)).AddComponent<Image>();
        stage.transform.SetParent(stageCanvas.transform, false);
        stage.rectTransform.anchorMin = stage.rectTransform.anchorMax = stage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        stage.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5; root.canvas.sortingOrder = 100;
        root.Init();
        GMUIFake.Fill();
        RealSkills();

        Bars();
        Header();
        CardOptions();
        PauseAndHover();

        File.WriteAllText(Out + "/README.txt", notes.ToString());
        Debug.Log("[GMUI] round 17 harness done");
    }

    // ------------------------------------------------------------------ note 4: bars at 3%, 50% and full

    static void Bars()
    {
        Stage("battle_04_gameplay_chapel.png");
        float[] fills = { 0.03f, 0.5f, 1f };
        string[] names = { "003", "050", "100" };
        for (int i = 0; i < fills.Length; i++)
        {
            float f = fills[i];
            GameState.Hp = GameState.HpMax * f; GameState.Xp01 = f; GameState.Objective01 = f;
            GameState.BossName = "The Lord of Cold Harrow"; GameState.Boss01 = f;
            Shot("bars_after_" + names[i], FlowState.Battle, "Every HUD bar at " + Mathf.RoundToInt(f * 100) + "%: health, experience, objective, boss");
        }
        GameState.BossName = null; GameState.Boss01 = -1f; GameState.Hp = 742; GameState.Xp01 = 0.58f; GameState.Objective01 = 0.62f;

        GameState.Flow = FlowState.Result; root.Apply(FlowState.Result);
        root.result.Show(GMUIFake.Result(true));
        Shot("bars_after_result", FlowState.Result, "Result screen: the damage-by-skill bar, framed, segments clipped to the frame", () => root.result.Evaluate(6.3f));

        Stage(null);
        root.OpenOptions();
        Shot("bars_after_options_low", FlowState.Title, "Options: volume slider near empty", () => { root.options.volume.value = 0.03f; });
        Shot("bars_after_options_full", FlowState.Title, "Options: volume slider full", () => { root.options.volume.value = 1f; });
        root.CloseOverlays();
    }

    // ------------------------------------------------------------------ note 11: the level-up header

    static void Header()
    {
        Stage("battle_04_gameplay_chapel.png");
        var cards = Cards3();
        foreach (int level in new[] { 2, 9, 14, 100 })
        {
            GameState.Level = level;
            GameState.Flow = FlowState.LevelUp; root.Apply(FlowState.LevelUp);
            root.levelUp.Show(cards);
            root.levelUp.debugCross.SetActive(true);
            Shot("header_level_" + level, FlowState.LevelUp, "Level-up header at level " + level + " with a debug cross on the diamond's centre", () => { root.levelUp.Evaluate(5f); root.levelUp.SetLevel(level); });
        }
        root.levelUp.debugCross.SetActive(false);
        GameState.Level = 14;
    }

    // ------------------------------------------------------------------ section A: two card background options

    static void CardOptions()
    {
        Stage("battle_04_gameplay_chapel.png");
        for (int opt = 0; opt <= 2; opt++)
        {
            GMCard.BackgroundOption = opt;
            GameState.Flow = FlowState.LevelUp; root.Apply(FlowState.LevelUp);
            root.levelUp.Show(Cards3());
            Shot(opt == 0 ? "cards_before_round16_look" : "cards_option" + opt, FlowState.LevelUp,
                opt == 0 ? "Level-up with the round 16 card look and the round 17 layout (for comparison)" :
                "Option " + opt + (opt == 1 ? " (Domain cloth, type emblem)" : " (kind is the background)") + ": Iron Strike upgrade, Frost Projectile new skill, Hex Zone mastery",
                () => root.levelUp.Evaluate(5f));
            if (opt > 0) Sheet(opt);
        }
        GMCard.BackgroundOption = 0;
    }

    /// Six cards in two rows, so every Domain colour and every kind is on one sheet.
    static void Sheet(int opt)
    {
        Stage(null);
        GameState.Flow = FlowState.LevelUp; root.Apply(FlowState.LevelUp);
        root.levelUp.Show(Cards3());
        var lu = root.levelUp;
        var sheet = GMUIKit.Node("Sheet", lu.transform);
        sheet.Stretch(); sheet.localScale = Vector3.one * 0.75f;
        var six = Cards6();
        var made = new List<GameObject>();
        for (int i = 0; i < 6; i++)
        {
            var clone = Object.Instantiate(lu.cards[0].gameObject, sheet);
            clone.name = "Sheet_Card_" + i; clone.SetActive(true);
            var card = clone.GetComponent<GMCard>();
            card.Set(six[i], i);
            card.RT().At(0.5f, 0.5f, ((i % 3) - 1) * 1180f + 260f, i < 3 ? 690f : -690f, 1000, 1240);
            card.ResetHome(); card.SetAnim(5f);
            if (card.keyLabel) card.keyLabel.transform.parent.gameObject.SetActive(false);
            made.Add(clone);
        }
        foreach (var c in lu.cards) c.gameObject.SetActive(false);
        var head = lu.transform.Find("Header"); var leg = lu.transform.Find("Legend");
        head.gameObject.SetActive(false); leg.gameObject.SetActive(false);
        root.battle.gameObject.SetActive(false);
        var capt = GMUIKit.Txt("Sheet_Caption", lu.transform, opt == 1 ? "OPTION 1\n<size=70%>Domain cloth,\ntype emblem</size>" : "OPTION 2\n<size=70%>Kind is the\nbackground</size>",
            GMUIKit.FLabel, 84, GMUIStyle.Gold, TMPro.TextAlignmentOptions.TopLeft);
        capt.rectTransform.At(0f, 1f, 0f, 1f, 70, -80, 700, 600);
        var key = GMUIKit.Txt("Sheet_Key", lu.transform,
            "Top row\nIron Strike upgrade\nFrost Projectile new skill\nHex Zone mastery\n\nBottom row\nBlood Ward upgrade\nBone Strike new skill\nA passive with no Domain",
            GMUIKit.FBody, 46, GMUIStyle.Parchment, TMPro.TextAlignmentOptions.TopLeft);
        key.rectTransform.At(0f, 1f, 0f, 1f, 70, -560, 640, 1300);
        Capture("cards_option" + opt + "_sheet", "Option " + opt + ", six cards: every Domain colour and every kind (names from the brief; numbers are the brief's examples or placeholders)");
        foreach (var m in made) Object.DestroyImmediate(m);
        Object.DestroyImmediate(sheet.gameObject); Object.DestroyImmediate(capt.gameObject); Object.DestroyImmediate(key.gameObject);
        head.gameObject.SetActive(true); leg.gameObject.SetActive(true);
        root.battle.gameObject.SetActive(true);
        Stage("battle_04_gameplay_chapel.png");
    }

    // ------------------------------------------------------------------ section C: pause list and War Belt hover

    static void PauseAndHover()
    {
        Stage("battle_04_gameplay_chapel.png");
        GMSkillStats.FakePassives = () => new List<string> { "All damage +20%", "Maximum life +12%", "The roll comes back 15% faster" };
        GMPauseScreen.Keystones = () => new List<string> { "Bloodprice" };
        Shot("pause_your_skills", FlowState.Paused, "Pause: Domain points, YOUR SKILLS with their numbers and runes, YOUR PASSIVES");
        var hud = root.battle;
        if (GMSkillTip.Instance != null)
        {
            Shot("hover_paused", FlowState.Paused, "Paused, the mouse on a War Belt socket: the skill's numbers above it", () => GMSkillTip.Instance.Show(hud.slots[1].Current, hud.slots[1].RT()));
            GMSkillTip.Instance.Hide();
            GMCard.BackgroundOption = 1;
            GameState.Flow = FlowState.LevelUp; root.Apply(FlowState.LevelUp);
            root.levelUp.Show(Cards3());
            Shot("hover_levelup", FlowState.LevelUp, "Level-up (option 1 cards), the mouse on a War Belt socket under the cards", () => { root.levelUp.Evaluate(5f); GMSkillTip.Instance.Show(hud.slots[3].Current, hud.slots[3].RT()); });
            GMSkillTip.Instance.Hide();
            GMCard.BackgroundOption = 0;
            Shot("hover_battle_none", FlowState.Battle, "In battle the sockets are not lifted and no hover panel shows (the mouse aims)");
        }
    }

    // ------------------------------------------------------------------ data

    /// The skills the brief names, with its example numbers where it gives them (placeholders otherwise).
    static void RealSkills()
    {
        GameState.Skills = new List<SkillView>
        {
            S("cleave", "Marshal’s Cleave", Domain.Iron, Form.Strike, 3, 0f, new GMStatLine("Damage", "65"), new GMStatLine("How often", "Every 3rd swing"), new GMStatLine("Reach", "4 m")),
            S("spikes", "Grave Spikes", Domain.Bone, Form.Zone, 1, 0.4f, new GMStatLine("Damage", "21"), new GMStatLine("Spikes", "4"), new GMStatLine("How often", "Every 5 s")),
            S("lance", "Rime Lance", Domain.Frost, Form.Projectile, 2, 0.2f, new GMStatLine("How often", "Every 2.25 s"), new GMStatLine("Pierces", "3"), new GMStatLine("Lances", "1")),
            S("hoarfrost", "Hoarfrost Field", Domain.Frost, Form.Zone, 1, 0.7f, new GMStatLine("Damage", "11 each second"), new GMStatLine("Radius", "4 m"), new GMStatLine("How often", "Every 6 s, lasts 4 s")),
            S("circle", "Grave Circle", Domain.Hex, Form.Zone, 4, 0f, new GMStatLine("Pulse damage", "20"), new GMStatLine("Radius", "4.5 m"), new GMStatLine("Pulse", "Every 5 s")),
            S("aegis", "Crimson Aegis", Domain.Blood, Form.Ward, 1, 0.5f, new GMStatLine("Shield", "20% of your life")),
        };
        GameState.Skills[0].runes.Add("Echo");
        GameState.Skills[4].runes.Add("Hungering"); GameState.Skills[4].runes.Add("Lingering");
    }

    static SkillView S(string id, string name, Domain d, Form f, int level, float cd, params GMStatLine[] rows)
    {
        var s = new SkillView { id = id, name = name, domain = d, form = f, level = level, cooldown01 = cd };
        GMSkillStats.Fake(s, rows);
        return s;
    }

    static CardView C(string tag, string title, string sub, string sentence, Domain d, Form f, bool neutral, params GMStatLine[] rows)
    {
        var c = new CardView { kind = tag == "NEW SKILL" ? CardKind.NewSkill : tag == "RUNE" ? CardKind.Rune : tag == "EVOLUTION" ? CardKind.Evolution : CardKind.SkillLevel, title = title, subtitle = sub, effect = sentence, domain = d, form = f };
        GMSkillStats.FakeTag(c, tag, neutral);
        GMSkillStats.Fake(c, rows);
        return c;
    }

    static CardView Cleave() { return C("UPGRADE", "Marshal’s Cleave", "More damage", "", Domain.Iron, Form.Strike, false, new GMStatLine("Damage", "52", "65")); }
    static CardView Lance() { return C("NEW SKILL", "Rime Lance", "New skill", "A lance of ice flies at the nearest foe and passes through the ones behind it.", Domain.Frost, Form.Projectile, false, new GMStatLine("How often", "Every 2.5 s"), new GMStatLine("Pierces", "3"), new GMStatLine("Lances", "1")); }
    static CardView Circle() { return C("MASTERY", "Grave Circle", "Grave Pulse", "Every 5 s the circle bursts outward and staggers everything it reaches.", Domain.Hex, Form.Zone, false, new GMStatLine("Pulse damage", "20"), new GMStatLine("Radius", "4.5 m"), new GMStatLine("How often", "Every 5 s")); }

    static List<CardView> Cards3() { return new List<CardView> { Cleave(), Lance(), Circle() }; }

    static List<CardView> Cards6()
    {
        return new List<CardView>
        {
            Cleave(), Lance(), Circle(),
            C("UPGRADE", "Crimson Aegis", "Stronger shield", "", Domain.Blood, Form.Ward, false, new GMStatLine("Shield (of your life)", "20%", "25%")),
            C("NEW SKILL", "Grave Spikes", "New skill", "Bone spikes erupt in a line at the thickest crowd, and on every roll. Foes hit turn Brittle.", Domain.Bone, Form.Strike, false, new GMStatLine("Damage", "21"), new GMStatLine("Spikes", "4"), new GMStatLine("How often", "Every 5 s")),
            C("PASSIVE", "Vigour", "Tougher", "", Domain.Iron, Form.Ward, true, new GMStatLine("Maximum life", "+12%", "+24%")),
        };
    }

    // ------------------------------------------------------------------ plumbing (as GMUIHarness)

    static void Stage(string sprite)
    {
        var s = sprite != null ? GMUIBuilder.WorldPlate(sprite) : null;
        stage.gameObject.SetActive(s != null);
        if (s == null) return;
        stage.sprite = s;
        stage.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / s.rect.height;
    }

    static void Shot(string name, FlowState flow, string note, System.Action after = null)
    {
        GameState.Flow = flow;
        root.Apply(flow);
        if (root.battle.gameObject.activeInHierarchy) root.battle.Refresh();
        if (root.pause.gameObject.activeInHierarchy) root.pause.Refresh();
        if (root.options.gameObject.activeInHierarchy) root.options.Load();
        for (int pass = 0; pass < 3; pass++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var lg in root.GetComponentsInChildren<LayoutGroup>(false)) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)lg.transform);
        }
        after?.Invoke();
        Canvas.ForceUpdateCanvases();
        Capture(name, note);
    }

    static void Capture(string name, string note)
    {
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note);
    }
}
#endif
