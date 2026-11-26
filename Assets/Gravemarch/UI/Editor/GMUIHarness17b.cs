#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI round 17b: cards v2 checks (docs/briefs/r17_cards_v2.md section 5), both frame variants.
///   Tools/RunUnity.ps1 -Method GMUIHarness17b.BuildAndShoot
/// Output: docs/shots/round17b/ (a_ = variant A, b_ = variant B). Names from the brief; numbers are its examples or
/// placeholders; a few sentences are placeholder text (marked in README.txt).
public static class GMUIHarness17b
{
    const string Out = "docs/shots/round17b";
    static Camera cam;
    static GMUIRoot root;
    static Image stage;
    static StringBuilder notes;

    public static void BuildAndShoot() { GMUIBuilder.Build(); Shoot(); }

    public static void Shoot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Out); Directory.CreateDirectory(Out + "/clip");
        notes = new StringBuilder("Gravemarch UI round 17b: cards v2 (fake GameState; stage picture is World's render, not live gameplay).\nPlaceholder sentences: Red Harvest (new skill). Numbers: the brief's examples or placeholders.\n\n");
        cam = GMUIShots.MakeCamera(Color.black);
        var stageCanvas = GMUIShots.MakeCanvas(cam);
        stageCanvas.sortingOrder = 0; stageCanvas.planeDistance = 20;
        stage = new GameObject("Stage_Plate", typeof(RectTransform)).AddComponent<Image>();
        stage.transform.SetParent(stageCanvas.transform, false);
        stage.rectTransform.anchorMin = stage.rectTransform.anchorMax = stage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        stage.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath));
        root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5; root.canvas.sortingOrder = 100;
        root.Init();
        GMUIFake.Fill();

        for (int v = 0; v < 1; v++)   // variant A only (the owner's pick; variant B removed)
        {
            string p = "a_";
            string vn = "Variant A (frame grows with rarity)";
            Stage("battle_04_gameplay_chapel.png");
            LevelUp(Tiers());
            Capture(p + "levelup_tiers", vn + ": Common, Rare, Legendary at the glow's peak", 0.6f, 0.8f);
            Capture(p + "levelup_tiers_low", vn + ": the same at the glow's lowest point", 1.8f, 2.4f);
            Sheet(p + "domains_sheet", vn + ": a Common card in every Domain, and the no-Domain passive", Commons());
            Sheet(p + "legendary_sheet", vn + ": one Legendary per Domain (ember gold on every colour, Bone included)", Legendaries());
            if (v == 0)
            {
                Zoom("zoom_texture", "One Common card at 170% (grain, wear, watermark, stat panel)", Tiers()[0]);
                Zoom("zoom_legendary", "The Legendary at 170%, glow peak", Tiers()[2]);
                // the pulse: 24 frames over one 2.4 s glow cycle (sheen passes in the first 0.6 s)
                Stage("battle_04_gameplay_chapel.png");
                LevelUp(Tiers());
                for (int f = 0; f < 24; f++)
                {
                    float t = f * 0.1f;
                    foreach (var c in root.levelUp.cards) if (c.gameObject.activeSelf) c.Animate(t);
                    Canvas.ForceUpdateCanvases();
                    GMUIShots.Capture(cam, Out + "/clip/frame_" + f.ToString("00") + ".png");
                }
                notes.AppendLine("clip/frame_00..23.png  Variant A level-up, one 2.4 s glow cycle at 0.1 s steps (cut into legendary_pulse.gif)");
                Timing();
            }
        }
        File.WriteAllText(Out + "/README.txt", notes.ToString());
        Debug.Log("[GMUI] round 17b harness done");
    }

    static void LevelUp(List<CardView> cards)
    {
        GameState.Flow = FlowState.LevelUp; root.Apply(FlowState.LevelUp);
        root.battle.Refresh();
        root.levelUp.Show(cards);
        root.levelUp.Evaluate(5f);
    }

    static void Capture(string name, string note, float tLegendary, float tRare)
    {
        foreach (var c in root.levelUp.cards) if (c.gameObject.activeSelf) c.Animate(c.Rarity == 1 ? tRare : tLegendary);
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note);
    }

    static void Sheet(string name, string note, List<CardView> cards)
    {
        Stage(null);
        LevelUp(Tiers());
        var lu = root.levelUp;
        root.battle.gameObject.SetActive(false);
        var sheet = GMUIKit.Node("Sheet", lu.transform); sheet.Stretch(); sheet.localScale = Vector3.one * 0.72f;
        var made = new List<GameObject>();
        for (int i = 0; i < cards.Count; i++)
        {
            var clone = Object.Instantiate(lu.cards[0].gameObject, sheet);
            clone.SetActive(true);
            var card = clone.GetComponent<GMCard>();
            card.Set(cards[i], i);
            int col = i % 3, row = i / 3;
            int inRow = Mathf.Min(3, cards.Count - row * 3);
            card.RT().At(0.5f, 0.5f, (col - (inRow - 1) * 0.5f) * 1250f, row == 0 ? 720f : -720f, 1000, 1240);
            card.ResetHome(); card.SetAnim(5f); card.Animate(0.6f);
            if (card.keyLabel) card.keyLabel.transform.parent.gameObject.SetActive(false);
            made.Add(clone);
        }
        foreach (var c in lu.cards) c.gameObject.SetActive(false);
        var head = lu.transform.Find("Header"); var leg = lu.transform.Find("Legend");
        head.gameObject.SetActive(false); leg.gameObject.SetActive(false);
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note);
        foreach (var m in made) Object.DestroyImmediate(m);
        Object.DestroyImmediate(sheet.gameObject);
        head.gameObject.SetActive(true); leg.gameObject.SetActive(true);
        root.battle.gameObject.SetActive(true);
    }

    static void Zoom(string name, string note, CardView c)
    {
        Stage("battle_04_gameplay_chapel.png");
        LevelUp(Tiers());
        var lu = root.levelUp;
        root.battle.gameObject.SetActive(false);
        var holder = GMUIKit.Node("Zoom", lu.transform); holder.Stretch(); holder.localScale = Vector3.one * 1.7f;
        var clone = Object.Instantiate(lu.cards[0].gameObject, holder); clone.SetActive(true);
        var card = clone.GetComponent<GMCard>(); card.Set(c, 0);
        card.RT().At(0.5f, 0.5f, 0, 0, 1000, 1240); card.ResetHome(); card.SetAnim(5f); card.Animate(0.6f);
        foreach (var k in lu.cards) k.gameObject.SetActive(false);
        lu.transform.Find("Header").gameObject.SetActive(false); lu.transform.Find("Legend").gameObject.SetActive(false);
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note + " (rendered at 170%, not a crop)");
        Object.DestroyImmediate(holder.gameObject);
        lu.transform.Find("Header").gameObject.SetActive(true); lu.transform.Find("Legend").gameObject.SetActive(true);
        root.battle.gameObject.SetActive(true);
    }

    /// Editor-side cost of the living cards: three Legendaries animated and their canvases rebuilt, 300 times.
    static void Timing()
    {
        LevelUp(new List<CardView> { Leg(Domain.Hex), Leg(Domain.Blood), Leg(Domain.Bone) });
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int f = 0; f < 300; f++)
        {
            foreach (var c in root.levelUp.cards) c.Animate(f / 60f);
            Canvas.ForceUpdateCanvases();
        }
        sw.Stop();
        string line = "Timing (editor, batch mode, CPU): three Legendaries, Animate + canvas rebuild = " + (sw.Elapsed.TotalMilliseconds / 300.0).ToString("0.000") + " ms per frame";
        notes.AppendLine(line);
        Debug.Log("[GMUI] " + line);
    }

    // ------------------------------------------------------------------ data

    static CardView C(string tag, int rarity, string title, string sub, string sentence, Domain d, Form f, bool neutral, params GMStatLine[] rows)
    {
        var c = new CardView { kind = tag == "NEW SKILL" ? CardKind.NewSkill : tag == "RUNE" ? CardKind.Rune : CardKind.SkillLevel, title = title, subtitle = sub, effect = sentence, domain = d, form = f };
        GMSkillStats.FakeTag(c, tag, neutral);
        GMSkillStats.FakeRarity(c, rarity);
        GMSkillStats.Fake(c, rows);
        return c;
    }

    static CardView Circle() { return C("MASTERY", 2, "Grave Circle", "Grave Pulse", "Every 5 s the circle bursts outward and staggers everything it reaches.", Domain.Hex, Form.Zone, false, new GMStatLine("Pulse damage", "20"), new GMStatLine("Radius", "4.5 m"), new GMStatLine("How often", "Every 5 s")); }

    static List<CardView> Tiers()
    {
        return new List<CardView>
        {
            C("UPGRADE", 0, "Marshal’s Cleave", "More damage", "", Domain.Iron, Form.Strike, false, new GMStatLine("Damage", "52", "65")),
            C("UPGRADE", 1, "Grave Spikes", "One more", "", Domain.Bone, Form.Strike, false, new GMStatLine("Spikes", "4", "5"), new GMStatLine("Line", "8 m", "10 m")),
            Circle(),
        };
    }

    static List<CardView> Commons()
    {
        return new List<CardView>
        {
            C("UPGRADE", 0, "Marshal’s Cleave", "More damage", "", Domain.Iron, Form.Strike, false, new GMStatLine("Damage", "52", "65")),
            C("NEW SKILL", 0, "Rime Lance", "New skill", "A lance of ice flies at the nearest foe and passes through the ones behind it.", Domain.Frost, Form.Projectile, false, new GMStatLine("How often", "Every 2.5 s"), new GMStatLine("Pierces", "3"), new GMStatLine("Lances", "1")),
            C("UPGRADE", 0, "Witchmark", "Faster", "", Domain.Hex, Form.Projectile, false, new GMStatLine("How often", "Every 3 s", "Every 2.7 s")),
            C("NEW SKILL", 0, "Red Harvest", "New skill", "Every 12 kills you spin, cutting everything near you and healing for each foe hit.", Domain.Blood, Form.Strike, false, new GMStatLine("Radius", "3.5 m"), new GMStatLine("Heals", "1.2% per foe hit")),
            C("UPGRADE", 0, "Marrow Shards", "Faster", "", Domain.Bone, Form.Projectile, false, new GMStatLine("How often", "Every 1 s", "Every 0.9 s")),
            C("PASSIVE", 0, "Vigour", "Tougher", "", Domain.Iron, Form.Ward, true, new GMStatLine("Maximum life", "+12%", "+24%")),
        };
    }

    static CardView Leg(Domain d)
    {
        switch (d)
        {
            case Domain.Iron: return C("MASTERY", 2, "Marshal’s Cleave", "Shockwave", "The cleave sends a shockwave ahead for 60% of its damage.", d, Form.Strike, false, new GMStatLine("Shockwave reach", "3.2 m"));
            case Domain.Frost: return C("MASTERY", 2, "Rime Lance", "Twin Lance", "Two lances fly at once.", d, Form.Projectile, false, new GMStatLine("Lances", "1", "2"));
            case Domain.Blood: return C("MASTERY", 2, "Red Harvest", "Blood Tide", "Foes near you are dragged in before the spin lands.", d, Form.Strike, false, new GMStatLine("Pull", "7 m"));
            case Domain.Bone: return C("MASTERY", 2, "Grave Spikes", "Forked Grave", "The spikes erupt in two lines, in a V.", d, Form.Strike, false, new GMStatLine("Lines", "1", "2"));
            default: return Circle();
        }
    }

    static List<CardView> Legendaries() { return new List<CardView> { Leg(Domain.Iron), Leg(Domain.Frost), Leg(Domain.Hex), Leg(Domain.Blood), Leg(Domain.Bone) }; }

    static void Stage(string sprite)
    {
        var s = sprite != null ? GMUIBuilder.WorldPlate(sprite) : null;
        stage.gameObject.SetActive(s != null);
        if (s == null) return;
        stage.sprite = s;
        stage.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / s.rect.height;
    }
}
#endif
