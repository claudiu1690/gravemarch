#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI round 17c: the Build Sheet check set (docs/briefs/r17_build_sheet.md section 6), layout B, on both grounds.
///   Tools/RunUnity.ps1 -Method GMUIHarness17c.BuildAndShoot
/// Output docs/shots/round17c/ (b_ = Marshal's Ledger, the owner's pick; the a_ shots are from before the pick). Skill names and numbers are the round 17 harness
/// data; sentences, passives, keystone text and hero stats are PLACEHOLDER test data (Core does not expose them yet).
public static class GMUIHarness17c
{
    const string Out = "docs/shots/round17c";
    static Camera cam;
    static GMUIRoot root;
    static Image stage;
    static StringBuilder notes;

    public static void BuildAndShoot() { GMUIBuilder.Build(); Shoot(); }

    public static void Shoot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Out);
        notes = new StringBuilder("Gravemarch UI round 17c: Build Sheet (fake GameState). PLACEHOLDER test data: skill sentences except Grave Spikes and Hoarfrost Field, all passives, the keystone text, the Mastery fields and every hero stat. Stage picture: World's render, not live gameplay.\n\n");
        cam = GMUIShots.MakeCamera(Color.black);
        var sc = GMUIShots.MakeCanvas(cam); sc.sortingOrder = 0; sc.planeDistance = 20;
        stage = new GameObject("Stage_Plate", typeof(RectTransform)).AddComponent<Image>();
        stage.transform.SetParent(sc.transform, false);
        stage.rectTransform.anchorMin = stage.rectTransform.anchorMax = stage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        stage.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        var s = GMUIBuilder.WorldPlate("battle_04_gameplay_chapel.png");
        stage.sprite = s; stage.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / s.rect.height;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath));
        root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5; root.canvas.sortingOrder = 100;
        root.Init();
        GMUIFake.Fill();

        // layout B, "Marshal's Ledger" (the owner's pick); the oak ground unless said otherwise
        string ln = "Marshal's Ledger";
        Early(); Shot("b_early", ln + ": the start of a battle, 2 skills, Iron 1, no passives, no runes");
        Mid(); Shot("b_mid", ln + ": 5 skills and one empty slot, Iron 3 / Bone 2 / Hex 2, 3 passives, Cleave with the rune Echo");
        Full(); Shot("b_full", ln + ": 6 skills, Grave Circle with its Mastery (Legendary tile), five Domains, 9 passives, keystone Bloodprice, glow peak");
        var sheet = root.pause.sheet;
        Shot("b_hover", ln + ": the pointer on Grave Circle: tooltip beside the tile, its War Belt socket lit", () => sheet.tilesB[4].HarnessHover());
        Unhover(sheet.tilesB[4]);
        Shot("b_hover_passive", ln + ": the pointer on a passive medallion", () => sheet.passivesB[0].tip.Show());
        Shot("b_hover_stat", ln + ": the pointer on the Damage row", () => sheet.statsB[1].tip.Show());
        root.skillTip.Hide();
        // the Options and Credits overlays opened from the oak Paused menu (are they still purple?)
        Full();
        GameState.Flow = FlowState.Paused; root.Apply(FlowState.Paused); root.OpenOptions();
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/overlay_options_from_oak_pause.png");
        notes.AppendLine("overlay_options_from_oak_pause.png  Options opened from the oak Paused menu (the Options panel is still the round 16 purple)");
        root.CloseOverlays();
        Zoom();
        Timing();
        File.WriteAllText(Out + "/README.txt", notes.ToString());
        Debug.Log("[GMUI] round 17c harness done");
    }

    static void Unhover(GMSkillTile t) { t.SetHover(false); GMBuildSheet.LightSocket(t.Skill.id, false); root.skillTip.Hide(); }

    static void Shot(string name, string note, System.Action after = null)
    {
        GameState.Flow = FlowState.Paused; root.Apply(FlowState.Paused);
        root.battle.Refresh();
        root.pause.Refresh();
        for (int i = 0; i < 2; i++) Canvas.ForceUpdateCanvases();
        root.pause.sheet.Animate(0.6f);
        after?.Invoke();
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note);
    }

    /// One Common and the Legendary tile at 200% (rendered, not cropped).
    static void Zoom()
    {
        Full(); GameState.Flow = FlowState.Paused; root.Apply(FlowState.Paused); root.battle.Refresh(); root.pause.Refresh();
        var sheet = root.pause.sheet;
        var holder = GMUIKit.Node("Zoom", root.pause.transform); holder.Stretch(); holder.localScale = Vector3.one * 2f;
        var bg = GMUIKit.Img("Back", holder, null, new Color(0.055f, 0.03f, 0.016f, 1f)); bg.rectTransform.Stretch(-2000, -2000, -2000, -2000);
        for (int i = 0; i < 2; i++)
        {
            var src = sheet.tilesB[i == 0 ? 0 : 4];
            var clone = Object.Instantiate(src.gameObject, holder);
            var t = clone.GetComponent<GMSkillTile>();
            var rt = (RectTransform)clone.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, i == 0 ? 250 : -250); rt.sizeDelta = new Vector2(865, 290);
            t.Set(src.Skill, GMSkillTile.SmallB); t.Animate(0.6f);
        }
        root.pause.sheet.gameObject.SetActive(false); root.battle.gameObject.SetActive(false);
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/zoom_tile.png");
        root.battle.gameObject.SetActive(true);
        notes.AppendLine("zoom_tile.png  A Common tile (Marshal's Cleave) and the Legendary tile (Grave Circle) at 200%");
        Object.DestroyImmediate(holder.gameObject);
        root.pause.sheet.gameObject.SetActive(true);
    }

    static void Timing()
    {
        Full(); GameState.Flow = FlowState.Paused; root.Apply(FlowState.Paused); root.pause.Refresh();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        root.pause.Refresh(); Canvas.ForceUpdateCanvases();
        double open = sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        for (int f = 0; f < 300; f++) { root.pause.sheet.Animate(f / 60f); Canvas.ForceUpdateCanvases(); }
        string line = "Timing (editor, batch mode, CPU): full build, Refresh + first canvas build " + open.ToString("0.00") + " ms; each frame after (Legendary glow + canvas rebuild) " + (sw.Elapsed.TotalMilliseconds / 300.0).ToString("0.000") + " ms";
        notes.AppendLine(line); Debug.Log("[GMUI] " + line);
    }

    // ------------------------------------------------------------------ data

    static SkillView S(string id, string name, Domain d, Form f, int level, string effect, params GMStatLine[] rows)
    {
        var s = new SkillView { id = id, name = name, domain = d, form = f, level = level, effect = effect };
        GMSkillStats.Fake(s, rows);
        return s;
    }

    static SkillView Cleave() { return S("cleave", "Marshal’s Cleave", Domain.Iron, Form.Strike, 3, "A wide swing in front of you; every third swing cleaves.", new GMStatLine("Damage", "65"), new GMStatLine("How often", "Every 3rd swing"), new GMStatLine("Reach", "4 m")); }
    static SkillView Spikes() { return S("spikes", "Grave Spikes", Domain.Bone, Form.Strike, 1, "Bone spikes erupt in a line at the thickest crowd, and on every roll. Foes hit turn Brittle.", new GMStatLine("Damage", "21"), new GMStatLine("Spikes", "4"), new GMStatLine("How often", "Every 5 s")); }
    static SkillView Lance() { return S("lance", "Rime Lance", Domain.Frost, Form.Projectile, 2, "A lance of ice flies at the nearest foe and passes through the ones behind it.", new GMStatLine("How often", "Every 2.25 s"), new GMStatLine("Pierces", "3"), new GMStatLine("Lances", "1")); }
    static SkillView Hoar() { return S("hoarfrost", "Hoarfrost Field", Domain.Frost, Form.Zone, 1, "Frost settles on the thickest crowd, hurting and Chilling.", new GMStatLine("Damage", "11 each second"), new GMStatLine("Radius", "4 m"), new GMStatLine("How often", "Every 6 s")); }
    static SkillView Aegis() { return S("aegis", "Crimson Aegis", Domain.Blood, Form.Ward, 1, "A shield of blood soaks up damage, then bursts.", new GMStatLine("Shield", "20% of your life")); }
    static SkillView Circle()
    {
        var s = S("circle", "Grave Circle", Domain.Hex, Form.Zone, 4, "A ring of grave-light around you hurts every foe inside it.", new GMStatLine("Pulse damage", "20"), new GMStatLine("Radius", "4.5 m"), new GMStatLine("Pulse", "Every 5 s"));
        GMSkillStats.FakeField(s, "mastery", "Grave Pulse");
        GMSkillStats.FakeField(s, "masteryEffect", "Every 5 s the circle bursts outward and staggers everything it reaches.");
        s.runes.Add("Hungering"); s.runes.Add("Lingering");
        return s;
    }

    static GMSkillStats.Item P(string name, string line, Domain d, bool neutral = false) { return new GMSkillStats.Item { name = name, line = line, domain = d, neutral = neutral }; }

    static void Points(params (Domain, int)[] pts)
    {
        GameState.DomainPoints = new Dictionary<Domain, int> { { Domain.Bone, 0 }, { Domain.Frost, 0 }, { Domain.Hex, 0 }, { Domain.Ash, 0 }, { Domain.Blood, 0 }, { Domain.Iron, 0 } };
        foreach (var p in pts) GameState.DomainPoints[p.Item1] = p.Item2;
    }

    static GMHeroStat H(string label, string now, string source, bool hasDomain, Domain d, bool atBase = false, bool changed = false)
    { return new GMHeroStat { label = label, now = now, source = source, hasDomain = hasDomain, domain = d, atBase = atBase, changed = changed }; }

    static void Early()
    {
        GameState.Skills = new List<SkillView> { Cleave(), Spikes() };
        Points((Domain.Iron, 1));
        GameState.DomainStats = new Dictionary<Domain, string> { { Domain.Iron, "+4% damage, take 4% less damage" } };
        GMSkillStats.FakePassiveItems = () => new List<GMSkillStats.Item>();
        GMSkillStats.FakeKeystoneItems = () => new List<GMSkillStats.Item>();
        GMSkillStats.FakeHeroStats = () => new List<GMHeroStat>
        {
            H("Life", "1100 / 1100", "Your base life.", false, Domain.Iron, true),
            H("Damage", "+4%", "From 1 Iron point.", true, Domain.Iron),
            H("Damage taken", "4% less", "From 1 Iron point.", true, Domain.Iron),
            H("Attack speed", "+0%", "", true, Domain.Blood, true),
            H("Critical hit chance", "0%", "", true, Domain.Hex, true),
            H("Life steal", "0%", "", true, Domain.Blood, true),
            H("Area", "+0%", "", true, Domain.Frost, true),
            H("Projectile damage", "+0%", "", true, Domain.Bone, true),
            H("Extra projectiles", "0", "", true, Domain.Bone, true),
            H("Flasks", "3 of 3", "", false, Domain.Iron, true),
        };
    }

    static void Mid()
    {
        var cl = Cleave(); cl.runes.Add("Echo");
        GameState.Skills = new List<SkillView> { cl, Spikes(), Lance(), Hoar(), Aegis() };
        Points((Domain.Iron, 3), (Domain.Bone, 2), (Domain.Hex, 2));
        GameState.DomainStats = new Dictionary<Domain, string> { { Domain.Iron, "+12% damage, take 12% less damage" }, { Domain.Bone, "+1 projectile, pierce 1 more foe" }, { Domain.Hex, "+6% critical hit chance" } };
        GMSkillStats.FakePassiveItems = () => new List<GMSkillStats.Item> { P("Whetstone", "All damage +20%", Domain.Iron), P("Vigour", "Maximum life +12%", Domain.Iron, true), P("Quickstep", "The roll comes back 15% faster", Domain.Iron, true) };
        GMSkillStats.FakeKeystoneItems = () => new List<GMSkillStats.Item>();
        GMSkillStats.FakeHeroStats = () => Stats(false);
    }

    static void Full()
    {
        var cl = Cleave(); cl.runes.Add("Echo");
        GameState.Skills = new List<SkillView> { cl, Spikes(), Lance(), Hoar(), Circle(), Aegis() };
        Points((Domain.Iron, 3), (Domain.Bone, 2), (Domain.Hex, 2), (Domain.Frost, 1), (Domain.Blood, 2));
        GameState.DomainStats = new Dictionary<Domain, string> { { Domain.Iron, "+12% damage, take 12% less damage" }, { Domain.Bone, "+1 projectile, pierce 1 more foe" }, { Domain.Hex, "+6% critical hit chance" }, { Domain.Frost, "+5% area, slows 4% more" }, { Domain.Blood, "+4% life steal, +6% attack speed" } };
        GMSkillStats.FakePassiveItems = () => new List<GMSkillStats.Item>
        {
            P("Whetstone", "All damage +20%", Domain.Iron), P("Vigour", "Maximum life +12%", Domain.Iron, true), P("Quickstep", "The roll comes back 15% faster", Domain.Iron, true),
            P("Tempered Plate", "Damage taken −6%", Domain.Iron), P("Keen Eye", "Critical hit chance +5%", Domain.Hex), P("Leech", "Life steal +1%", Domain.Blood),
            P("Marrow", "Projectile damage +10%", Domain.Bone), P("Long Winter’s Reach", "Area of all skills +8%", Domain.Frost), P("Fleet", "Move speed +6%", Domain.Iron, true),
        };
        GMSkillStats.FakeKeystoneItems = () => new List<GMSkillStats.Item> { P("Bloodprice", "Skills cost 3% of your health and heal 6% of the damage they deal.", Domain.Blood) };
        GMSkillStats.FakeHeroStats = () => Stats(true);
    }

    static List<GMHeroStat> Stats(bool full)
    {
        return new List<GMHeroStat>
        {
            H("Life", "742 / 1100", "From your base life and Vigour.", false, Domain.Iron, false, true),
            H("Damage", full ? "+32%" : "+32%", "From 3 Iron points and Whetstone.", true, Domain.Iron, false, true),
            H("Damage taken", full ? "18% less" : "12% less", full ? "From 3 Iron points and Tempered Plate." : "From 3 Iron points.", true, Domain.Iron),
            H("Attack speed", full ? "+6%" : "+0%", full ? "From 2 Blood points." : "", true, Domain.Blood, !full),
            H("Critical hit chance", full ? "11%" : "6%", full ? "From 2 Hex points and Keen Eye." : "From 2 Hex points.", true, Domain.Hex, false, full),
            H("Life steal", full ? "5% of damage dealt" : "0%", full ? "From 2 Blood points and Leech." : "", true, Domain.Blood, !full),
            H("Area", full ? "+13%" : "+0%", full ? "From 1 Frost point and Long Winter’s Reach." : "", true, Domain.Frost, !full),
            H("Projectile damage", full ? "+18%" : "+8%", full ? "From 2 Bone points and Marrow." : "From 2 Bone points.", true, Domain.Bone),
            H("Extra projectiles", "+1", "From 2 Bone points.", true, Domain.Bone),
            H("Flasks", "2 of 3", "", false, Domain.Iron),
        };
    }
}
#endif
