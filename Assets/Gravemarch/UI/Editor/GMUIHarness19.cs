#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI round 19: gear screens (docs/briefs/r19_gear.md). Fake GameState: the brief's twelve example items with
/// its numbers; the other 28 ledger entries are PLACEHOLDER names ("Frost Gloves"); grave-iron, loot lines and hero stats
/// are placeholder test data. Icons are Synty stand-ins by slot.
///   Tools/RunUnity.ps1 -Method GMUIHarness19.BuildAndShoot
public static class GMUIHarness19
{
    static string Out = "docs/shots/round19/ui";
    static bool r21;

    /// Round 21: the same screens with the owner's fixes (renders, type lines, no arch, no fade, compare on hover), plus
    /// the Spoils hover compare and the edge arrows, into docs/shots/round21/ui/.
    public static void BuildAndShoot21() { GMUIBuilder.Build(); Out = "docs/shots/round21/ui"; r21 = true; Shoot(); }
    static Camera cam;
    static GMUIRoot root;
    static Image stage;
    static StringBuilder notes;
    static List<GMGearItem> worn, stash;
    static int iron = 42;

    public static void BuildAndShoot() { GMUIBuilder.Build(); Shoot(); }

    public static void Shoot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Out);
        notes = new StringBuilder("Gravemarch UI round 19, gear. Fake data: the brief's 12 example items and numbers; the other 28 ledger entries are placeholder names; grave-iron, loot lines and stats are placeholders. Icons: Synty stand-ins by slot. Stage: World's renders, not gameplay.\n\n");
        cam = GMUIShots.MakeCamera(Color.black);
        var sc = GMUIShots.MakeCanvas(cam); sc.sortingOrder = 0; sc.planeDistance = 20;
        stage = new GameObject("Stage_Plate", typeof(RectTransform)).AddComponent<Image>();
        stage.transform.SetParent(sc.transform, false);
        stage.rectTransform.anchorMin = stage.rectTransform.anchorMax = stage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        stage.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath));
        root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5; root.canvas.sortingOrder = 100;
        root.Init();
        GMUIFake.Fill();
        Data();
        string heroFile = "docs/shots/core2/02_preview_default.png";
        if (File.Exists(heroFile))
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false); tex.LoadImage(File.ReadAllBytes(heroFile));
            var rt = new RenderTexture(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(tex, rt);
            GameState.HeroPreviewRT = rt;
        }

        // ---- the Armoury from the map
        Stage("wide_02_full_mid_5held_1selected.png");
        GameState.Flow = FlowState.ConquestMap; root.Apply(FlowState.ConquestMap);
        root.OpenArmoury(false);
        var a = root.armoury;
        Shot("armoury_compare", FlowState.ConquestMap, "The Armoury: Headsman's Axe (Lordly, new) selected in the stash beside the worn Marshal's Longsword; every line compared", () => a.HarnessSelectStash(0));
        if (r21)
        {
            File.Copy(Out + "/armoury_compare.png", Out + "/armoury_compare_centered2.png", true);
            var m = CardViews("Armoury card", a.selectedCard, a.wornCard);
            m.AddRange(TileViews("Stash tile", a.tiles)); m.AddRange(TileViews("Socket", a.sockets));
            MeasureCentring("armoury_compare_centered2.png", m);
        }
        Shot("armoury_hover_new_slot", FlowState.ConquestMap, "The pointer on Gravedigger's Gauntlets: nothing is worn as gloves, so every line is new", () => { a.HarnessSelectStash(-1); a.HarnessHover(2); });
        Shot("armoury_relic_ancient", FlowState.ConquestMap, "Marrow Reliquary (Ancient relic): crown, crimson fire, the boxed relic line", () => { a.HarnessHover(-1); a.HarnessSelectStash(5); });
        Shot("armoury_temper_preview", FlowState.ConquestMap, "The worn Rimewatch Helm (Tempered) chosen, Temper pressed once: the result card first, the cost on the button", () => { a.HarnessSelectWorn(2); a.HarnessTemperPreview(); });
        Shot("armoury_ledger", FlowState.ConquestMap, "The ledger: 40 items x 4 rarities; never found = dark shape with its source line", () => a.HarnessLedger(true));
        Shot("armoury_drop_odds", FlowState.ConquestMap, "Drop odds by tier (the brief's table)", () => { a.HarnessLedger(false); a.HarnessSelectStash(1); a.HarnessOdds(true); });
        a.HarnessOdds(false);
        root.CloseOverlays();

        // ---- the map: loot marks on the tags and in the province panel
        GameState.SelectedProvinceId = "brandholt";
        Shot("map_loot", FlowState.ConquestMap, "The map: chest marks on provinces that hold gear; the panel lists Brandholt's loot; the Armoury button (G)");
        GameState.SelectedProvinceId = "redwater";
        Shot("map_loot_vault", FlowState.ConquestMap, "Redwater Ford: a Warden's chest and a vault");

        // ---- the pickup notice in battle
        Stage("battle_04_gameplay_chapel.png");
        GameState.Flow = FlowState.Battle; root.Apply(FlowState.Battle);
        root.pickupNotice.Show(Item("rimewatch", 1));
        Shot("pickup_notice", FlowState.Battle, "Mid-battle: the Warden's chest piece picked up; the notice top right (2.5 s, no pause)", () => root.pickupNotice.Evaluate(0.8f));
        if (r21)
        {
            // edge arrows: the shot camera stands in for the battle camera (tagged MainCamera); the points are off screen
            cam.tag = "MainCamera"; cam.transform.position = Vector3.zero; cam.transform.rotation = Quaternion.identity;
            var rm = GMRankMarkers.Ensure(root.canvas);
            rm.SendMessage("Awake", SendMessageOptions.DontRequireReceiver);
            GameState.RankMarkers.Clear();
            GameState.RankMarkers.Add(new GameState.RankMarker { id = 1, rank = 3, head = new Vector3(40f, 2f, 10f) });    // the Warden, right
            GameState.RankMarkers.Add(new GameState.RankMarker { id = 2, rank = 2, head = new Vector3(-40f, 18f, 10f) });  // an elite, up left
            GameState.RankMarkers.Add(new GameState.RankMarker { id = 3, rank = 4, head = new Vector3(-6f, -40f, 10f) });  // a lord, below
            GameState.ShrineActive = true; GameState.ShrineKills = 9; GameState.ShrineNeed = 25; GameState.ShrineTimeLeft = 38f;
            GameState.HasObjectivePoint = true; GameState.ObjectivePoint = new Vector3(30f, 25f, 10f);                     // the shrine, up right
            var late = typeof(GMRankMarkers).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Shot("edge_arrows", FlowState.Battle, "Off-screen targets: the shrine (its marker at the edge with an arrow), the Warden, an elite and a lord (rank markers clamped to the edge with arrows)", () =>
            {
                for (int k = 0; k < 15; k++) late.Invoke(rm, null);   // fade them in
                root.objectiveMarker.Refresh();
            });
            GameState.RankMarkers.Clear(); GameState.ShrineActive = false; GameState.HasObjectivePoint = false;
            rm.gameObject.SetActive(false); cam.tag = "Untagged";
        }

        // ---- the Build Sheet gear strip (pause)
        GMSkillStats.FakeHeroStats = () => new List<GMHeroStat>
        {
            new GMHeroStat { label = "Life", now = "742 / 1100" }, new GMHeroStat { label = "Damage", now = "+21%", hasDomain = true, domain = Domain.Iron },
            new GMHeroStat { label = "Damage taken", now = "12% less", hasDomain = true, domain = Domain.Iron }, new GMHeroStat { label = "Attack speed", now = "+0%", hasDomain = true, domain = Domain.Blood, atBase = true },
            new GMHeroStat { label = "Critical hit chance", now = "10%", hasDomain = true, domain = Domain.Hex }, new GMHeroStat { label = "Foes per swing", now = "3" },
            new GMHeroStat { label = "Area", now = "+13%", hasDomain = true, domain = Domain.Frost }, new GMHeroStat { label = "Projectile damage", now = "+8%", hasDomain = true, domain = Domain.Bone },
            new GMHeroStat { label = "Move speed", now = "+4%" }, new GMHeroStat { label = "Flasks", now = "2 of 3" },
        };
        Shot("build_sheet_gear", FlowState.Paused, "Pause: the Build Sheet with the Worn gear strip under the stats");
        Shot("build_sheet_gear_hover", FlowState.Paused, "The pointer on the helm socket: the piece in plain lines", () => root.pause.sheet.gearSockets[2].onEnter(root.pause.sheet.gearSockets[2]));
        root.skillTip.Hide();
        root.OpenArmoury(true);
        Shot("armoury_from_pause_readonly", FlowState.Paused, "The Armoury from the pause menu: read-only, gear changes only between battles", () => root.armoury.HarnessSelectStash(0));
        root.CloseOverlays();

        // ---- Spoils on the result screen
        GameState.Flow = FlowState.Result; root.Apply(FlowState.Result);
        root.result.Show(GMUIFake.Result(true)); root.result.Evaluate(6.3f);
        var found = r21 ? new List<GMGearItem> { Item("maul", 1, true, true), Item("headsman", 2, true), Item("crown", 3, true) }
                        : new List<GMGearItem> { Item("gravedigger", 1, true, true), Item("headsman", 2, true), Item("crown", 3, true) };
        root.spoils.Show(found, false);
        Shot("spoils_turning", FlowState.Result, "Spoils: three pieces, the second turning over (0.4 s each)", () => root.spoils.Evaluate(0.95f));
        Shot("spoils_revealed", FlowState.Result, "Spoils: all turned; Tempered, Lordly and Ancient frames; Equip or To the stash on each; Better and New marks", () => root.spoils.Evaluate(3f));
        if (r21) { File.Copy(Out + "/spoils_revealed.png", Out + "/spoils_revealed_centered2.png", true); MeasureCentring("spoils_revealed_centered2.png", CardViews("Spoils card", root.spoils.cards)); }
        if (r21)
        {
            Shot("spoils_hover_compare", FlowState.Result, "The pointer on the Gallowgate Maul: every line against the worn Marshal's Longsword (old -> new), and which piece it is compared with", () => { root.spoils.Evaluate(3f); root.spoils.Hover(0, true); });
            root.spoils.Hover(0, false);
        }
        var vault = r21 ? new List<GMGearItem> { Item("greatsword", 1), Item("oathbreaker", 2, true), Item("maul", 0) } : new List<GMGearItem> { Item("leech", 1), Item("fenwalker", 2, true), Item("winter", 1, true) };
        root.spoils.Show(vault, true);
        Shot("spoils_vault_choose", FlowState.Result, "A vault: three face up, Choose one to keep", () => root.spoils.Evaluate(1.2f));
        if (r21)
        {
            Shot("spoils_vault_kept", FlowState.Result, "The vault after Keep this: the other two say Left in the vault, nothing is faded", () => { root.spoils.Evaluate(1.2f); root.spoils.keepButtons[1].onClick.Invoke(); });
            Shot("spoils_vault_hover", FlowState.Result, "A vault piece under the pointer: compared with the worn weapon", () => { root.spoils.Show(vault, true); root.spoils.Evaluate(1.2f); root.spoils.Hover(0, true); });
            File.Copy(Out + "/spoils_vault_hover.png", Out + "/spoils_vault_hover_centered2.png", true);
            MeasureCentring("spoils_vault_hover_centered2.png", CardViews("Vault card", root.spoils.cards));
            // a full stash: no fade, a plain label
            var big = new List<GMGearItem>(stash); while (big.Count < 12) big.Add(Item("rimewatch", 0));
            GMGear.FakeStash = () => big;
            root.spoils.Show(new List<GMGearItem> { Item("greatsword", 2, true) }, false);
            Shot("spoils_stash_full", FlowState.Result, "A full stash: To the stash is off, the line says what to do; the card is not faded", () => root.spoils.Evaluate(3f));
            GMGear.FakeStash = () => stash;
        }

        // ---- the four rarities of one item, side by side
        Stage(null);
        GameState.Flow = FlowState.Result; root.Apply(FlowState.Result);
        root.spoils.Show(new List<GMGearItem> { Item("rimewatch", 0), Item("rimewatch", 1), Item("rimewatch", 2), Item("rimewatch", 3) }, false);
        Shot("item_rarities", FlowState.Result, "Rimewatch Helm in the four rarities: Worn (plate), Tempered (star corners), Lordly (studded hooks, ember gold), Ancient (crown, crimson fire)", () => root.spoils.Evaluate(5f));
        root.spoils.gameObject.SetActive(false);

        File.WriteAllText(Out + "/README.txt", notes.ToString());
        Debug.Log("[GMUI] round 19 harness done");
    }

    // ------------------------------------------------------------------ fake data

    struct Def { public string id, name, sig, source, coreId, wtype; public int slot; public bool hasDomain, relic; public Domain domain; public (string label, string[] v)[] lines; public string[] sigv; }
    static readonly Dictionary<string, string> CoreIds = new Dictionary<string, string>
    {
        { "longsword", "marshals_longsword" }, { "headsman", "headsmans_axe" }, { "rimewatch", "rimewatch_helm" }, { "gallowgate", "gallowgate_plate" },
        { "leech", "leech_knights_cuirass" }, { "gravedigger", "gravediggers_gauntlets" }, { "fenwalker", "fenwalker_boots" }, { "crown", "crown_pale_warden" },
        { "oathbreaker", "oathbreaker" }, { "winter", "winters_last_breath" }, { "maul", "gallowgate_maul" }, { "greatsword", "executioners_greatsword" },
    };
    static readonly Dictionary<string, (string type, string line)> Types = new Dictionary<string, (string, string)>
    {
        { "longsword", ("Sword", "Sword. Fast cuts. Strikes 2 foes. More critical hits.") }, { "oathbreaker", ("Sword", "Sword. Fast cuts. Strikes 2 foes. More critical hits.") },
        { "headsman", ("Axe", "Axe. Wide cuts. Strikes 4 foes. They Bleed.") },
        { "maul", ("Mace", "Mace. Heavy blows. Foes stop when struck. The third blow hits all around.") },
        { "greatsword", ("Greatsword", "Greatsword. Two hands. Slow, wide swings. Strikes 5 foes and throws them back.") },
    };
    static readonly Dictionary<string, Def> defs = new Dictionary<string, Def>();

    static (string, string[]) L(string label, string w, string t, string l, string a) { return (label, new[] { w, t, l, a }); }

    static void D(string id, string name, int slot, Domain? d, params (string, string[])[] lines)
    {
        defs[id] = new Def { id = id, name = name, slot = slot, hasDomain = d.HasValue, domain = d ?? Domain.Iron, lines = lines, sig = "", source = "" };
    }

    static void R(string id, string name, int slot, Domain? d, string source, string sig, string[] sigv, params (string, string[])[] lines)
    {
        defs[id] = new Def { id = id, name = name, slot = slot, hasDomain = d.HasValue, domain = d ?? Domain.Iron, lines = lines, sig = sig, sigv = sigv, relic = true, source = source };
    }

    static List<GMStatLine> LinesAt(Def def, int r)
    {
        var l = new List<GMStatLine>();
        foreach (var x in def.lines) if (x.v[r].Length > 0) l.Add(new GMStatLine(x.label, x.v[r]));
        return l;
    }

    static GMGearItem Item(string id, int rarity, bool isNew = false, bool better = false)
    {
        var d = defs[id];
        var g = new GMGearItem { id = id + ":" + rarity, itemId = r21 && CoreIds.TryGetValue(id, out var cid) ? cid : "", name = d.name, slot = d.slot, rarity = rarity, hasDomain = d.hasDomain, domain = d.domain, relic = d.relic, source = d.source, isNew = isNew, better = better };
        g.lines = LinesAt(d, rarity);
        if (rarity < 3) g.temperLines = LinesAt(d, rarity + 1);
        if (d.relic) g.signature = string.Format(d.sig, d.sigv[rarity]);
        if (r21 && Types.TryGetValue(id, out var ty)) { g.weaponType = ty.type; g.typeLine = ty.line; }
        return g;
    }

    static void Data()
    {
        D("longsword", "Marshal’s Longsword", 0, Domain.Iron, L("Damage", "+6%", "+6%", "+9%", "+12%"), L("Foes per swing", "", "+1", "+1", "+2"), L("Reach", "", "", "+0.2 m", "+0.2 m"));
        D("headsman", "Headsman’s Axe", 0, Domain.Hex, L("Critical hit damage", "+16%", "+24%", "+32%", "+40%"), L("Damage", "", "+3%", "", ""), L("Foes per swing", "", "", "+1", "+1"), L("Critical hit chance", "", "", "", "+4%"));
        D("rimewatch", "Rimewatch Helm", 2, Domain.Frost, L("Area", "+8%", "+4%", "+4%", "+8%"), L("Frost points", "", "+2", "+2", "+3"), L("Hoarfrost lasts", "", "", "1 s longer", "2 s longer"));
        D("gallowgate", "Gallowgate Plate", 1, Domain.Iron, L("Damage taken", "6% less", "6% less", "6% less", "6% less"), L("Life", "", "+32", "", "+32"), L("Iron points", "", "", "+1", "+2"), L("Bulwark’s ward returns", "", "", "15% faster", "15% faster"));
        D("leech", "Leech-Knight’s Cuirass", 1, Domain.Blood, L("Life", "+32", "+32", "+32", "+48"), L("Life steal", "", "+2%", "", ""), L("Blood points", "", "", "+1", "+2"), L("Crimson Aegis shield", "", "", "20% bigger", "30% bigger"));
        D("gravedigger", "Gravedigger’s Gauntlets", 3, Domain.Bone, L("Projectile damage", "+8%", "+10%", "+10%", "+12%"), L("Bone points", "", "+1", "+1", "+2"), L("Grave Spikes", "", "", "+1 spike", "+2 spikes"));
        D("fenwalker", "Fenwalker Boots", 4, null, L("Move speed", "+4%", "+4%", "+6%", "+8%"), L("Flasks fill", "", "12% faster", "", "12% faster"), L("Roll charges", "", "", "+1", "+1"));
        D("hexwright", "Hexwright’s Band", 5, Domain.Hex, L("Critical hit chance", "+4%", "+4%", "+4%", "+4%"), L("Critical hit damage", "", "+16%", "+16%", "+16%"), L("Witchmark jumps to", "", "", "1 more foe", "1 more foe"), L("Hex points", "", "", "", "+2"));
        D("maul", "Gallowgate Maul", 0, Domain.Iron, L("Damage", "+6%", "+6%", "+9%", "+9%"), L("Damage taken", "", "3% less", "3% less", "6% less"), L("Iron points", "", "+1", "+1", "+1"));
        D("greatsword", "Executioner\u2019s Greatsword", 0, Domain.Blood, L("Damage", "+6%", "+6%", "+6%", "+9%"), L("Attack speed", "", "+3%", "+6%", "+6%"), L("Life steal", "", "", "+1%", "+1%"));
        R("crown", "Crown of the Pale Warden", 2, null, "Falls from the Hollow Warden, lord of Graven Hollow", "When a captain, elite or Warden dies, you deal {0} more damage for 10 s.", new[] { "20%", "25%", "30%", "40%" }, L("Life", "+32", "+32", "+48", "+64"), L("Damage taken", "", "6% less", "9% less", "12% less"));
        R("oathbreaker", "Oathbreaker", 0, null, "Falls from the dark lord", "After you cast your Sigil, your next {0} swings hit every foe in reach for double damage.", new[] { "5", "6", "8", "10" }, L("Damage", "+6%", "+9%", "+12%", "+15%"), L("Reach", "", "+0.2 m", "+0.2 m", "+0.4 m"));
        R("reliquary", "Marrow Reliquary", 5, Domain.Bone, "Falls from the map boss", "Each foe you kill has a {0} chance to burst into a bone shard that flies at the nearest foe for 60% of your damage.", new[] { "6%", "8%", "10%", "14%" }, L("Projectile damage", "+8%", "+8%", "+12%", "+12%"), L("Bone points", "", "+1", "+1", "+2"));
        R("winter", "Winter’s Last Breath", 4, Domain.Frost, "Falls from the frost lord", "Your roll leaves frost for 3 s that Chills foes; frozen foes take {0} more damage from everything.", new[] { "15%", "20%", "25%", "35%" }, L("Move speed", "+4%", "+4%", "+4%", "+6%"), L("Frost points", "", "+1", "+2", "+2"));

        worn = new List<GMGearItem> { Item("longsword", 1), Item("gallowgate", 0), Item("rimewatch", 1), null, Item("fenwalker", 0), Item("hexwright", 0) };
        stash = new List<GMGearItem> { Item("headsman", 2, true), Item("leech", 1), Item("gravedigger", 0, true, true), Item("crown", 2), Item("winter", 1), Item("reliquary", 3, true), Item("rimewatch", 0) };
        GMGear.FakeWorn = () => worn;
        GMGear.FakeStash = () => stash;
        GMGear.FakeGraveIron = () => iron;
        GMGear.FakeStatsPreview = () => new List<GMStatLine> { new GMStatLine("Life", "742 / 1100"), new GMStatLine("Damage", "+21%", "+18%"), new GMStatLine("Critical hit chance", "10%", "10%"), new GMStatLine("Critical hit damage", "150%", "182%"), new GMStatLine("Foes per swing", "3", "3"), new GMStatLine("Reach", "2.3 m", "2.3 m") };
        GMGear.FakeRequest = (op, arg) => Debug.Log("[GMUI] request " + op + " " + arg);
        GMSkillStats.FakeHeroStats = () => new List<GMHeroStat> { new GMHeroStat { label = "Life", now = "742 / 1100" }, new GMHeroStat { label = "Damage", now = "+21%" }, new GMHeroStat { label = "Damage taken", now = "12% less" }, new GMHeroStat { label = "Critical hit chance", now = "10%" }, new GMHeroStat { label = "Critical hit damage", now = "150%" }, new GMHeroStat { label = "Foes per swing", now = "3" }, new GMHeroStat { label = "Reach", now = "2.3 m" }, new GMHeroStat { label = "Area", now = "+13%" }, new GMHeroStat { label = "Move speed", now = "+4%" }, new GMHeroStat { label = "Flasks", now = "2 of 3" } };

        // the ledger: the 12 known items, then placeholder names for the other 28 (6 slots x 5 Domains + 10 relics in all)
        var ledger = new List<GMLedgerEntry>();
        var owned = new Dictionary<string, bool[]>
        {
            { "longsword", new[] { true, true, false, false } }, { "headsman", new[] { false, false, true, false } }, { "rimewatch", new[] { true, true, false, false } },
            { "gallowgate", new[] { true, false, false, false } }, { "leech", new[] { false, true, false, false } }, { "gravedigger", new[] { true, false, false, false } },
            { "fenwalker", new[] { true, false, false, false } }, { "hexwright", new[] { true, false, false, false } }, { "crown", new[] { true, true, true, false } },
            { "winter", new[] { false, true, false, false } }, { "reliquary", new[] { false, false, false, true } }, { "oathbreaker", new[] { false, false, false, false } },
        };
        foreach (var d in defs.Values)
            ledger.Add(new GMLedgerEntry { id = d.id, name = d.name, slot = d.slot, hasDomain = d.hasDomain, domain = d.domain, relic = d.relic, source = d.source, owned = owned.TryGetValue(d.id, out var ow) ? ow : new bool[4] });
        Domain[] doms = { Domain.Iron, Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };
        for (int sl = 0; sl < 6 && ledger.Count < 34; sl++)
            foreach (var dm in doms)
            {
                if (ledger.Count >= 34) break;
                if (ledger.Exists(e => e.slot == sl && e.hasDomain && e.domain == dm && !e.relic)) continue;
                ledger.Add(new GMLedgerEntry { id = "ph_" + sl + dm, name = GMUIStyle.DomainName(dm) + " " + GMGear.SlotName(sl), slot = sl, hasDomain = true, domain = dm, owned = new[] { (sl + (int)dm) % 3 == 0, false, false, false } });
            }
        string[] lords = { "Marrowgate", "The Pale Causeway", "The Sanguine Stair", "Brandholt", "Cinderwick", "The Pale Keep" };
        for (int i = 0; ledger.Count < 40; i++)
            ledger.Add(new GMLedgerEntry { id = "relic_" + i, name = "Unknown relic", slot = i % 6, relic = true, source = "Falls from the lord of " + lords[i % lords.Length] });
        GMGear.FakeLedger = () => ledger;

        // loot lines on the map
        foreach (var p in GameState.Provinces)
        {
            switch (p.id)
            {
                case "brandholt": GMGear.FakeLoot(p, "Warden’s chest: Helm", "Lord: Crown of the Pale Warden"); break;
                case "redwater": GMGear.FakeLoot(p, "Warden’s chest: Gloves", "Vault: choose 1 of 3"); break;
                case "cinderwick": GMGear.FakeLoot(p, "Warden’s chest: Boots", "Champion: one Iron piece"); break;
                case "blackfen": GMGear.FakeLoot(p, "Champion: one Hex piece"); break;
                case "rimewatch": GMGear.FakeLoot(p, "Warden’s chest: Weapon"); break;
            }
        }
    }

    static readonly System.Text.StringBuilder centring = new System.Text.StringBuilder();

    /// Round 21: renders the screen with and without the item pictures. The pixels that differ are the item; their
    /// bounding box's centre is compared with the centre of the panel it sits in (the picture's parent area, in screen px).
    static void MeasureCentring(string shot, List<(string label, Image img, RectTransform panel)> items)
    {
        var a = Grab();
        foreach (var it in items) it.img.enabled = false;
        var b = Grab();
        foreach (var it in items) it.img.enabled = true;
        int W = a.width, H = a.height;
        var pa = a.GetPixels32(); var pb = b.GetPixels32();
        centring.AppendLine(shot + ":");
        foreach (var it in items)
        {
            var corners = new Vector3[4]; it.panel.GetWorldCorners(corners);
            Vector2 lo = cam.WorldToScreenPoint(corners[0]), hi = cam.WorldToScreenPoint(corners[2]);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(lo.x)), y0 = Mathf.Max(0, Mathf.FloorToInt(lo.y)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(hi.x)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(hi.y));
            int bx0 = W, by0 = H, bx1 = -1, by1 = -1;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = pa[y * W + x]; var q = pb[y * W + x];
                    if (Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b) > 30) { if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; if (y > by1) by1 = y; }
                }
            if (bx1 < 0) { centring.AppendLine("  " + it.label + ": no item pixels found"); continue; }
            float pcx = (lo.x + hi.x) * 0.5f, pcy = (lo.y + hi.y) * 0.5f, icx = (bx0 + bx1) * 0.5f, icy = (by0 + by1) * 0.5f;
            float dx = icx - pcx, dy = icy - pcy;
            bool ok = Mathf.Abs(dx) <= 3f && Mathf.Abs(dy) <= 3f;
            centring.AppendLine(string.Format("  {0,-34} panel x {1:0}-{2:0}, y {3:0}-{4:0}; item x {5}-{6}, y {7}-{8}; offset x {9:+0.0;-0.0;0}, y {10:+0.0;-0.0;0} px; fills {11:0}% x {12:0}%  {13}",
                it.label, lo.x, hi.x, H - hi.y, H - lo.y, bx0, bx1, H - 1 - by1, H - 1 - by0, dx, -dy, 100f * (bx1 - bx0 + 1) / (hi.x - lo.x), 100f * (by1 - by0 + 1) / (hi.y - lo.y), ok ? "OK" : "OFF"));
        }
        Object.DestroyImmediate(a); Object.DestroyImmediate(b);
        File.WriteAllText(Out + "/centring_check.txt", "Item centring, measured on the rendered frames (1920x1080; y down). Item = pixels that change when the picture is hidden. Target: offset within 3 px.\n\n" + centring);
    }

    static Texture2D Grab()
    {
        Canvas.ForceUpdateCanvases(); cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = cam.targetTexture;
        var t = new Texture2D(cam.targetTexture.width, cam.targetTexture.height, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); t.Apply();
        RenderTexture.active = prev;
        return t;
    }

    static List<(string, Image, RectTransform)> CardViews(string what, params GMItemCard[] cards)
    {
        var l = new List<(string, Image, RectTransform)>();
        foreach (var c in cards) if (c && c.gameObject.activeInHierarchy && c.view && c.view.enabled) l.Add((what + ": " + c.Item.name, c.view, (RectTransform)c.view.transform));
        return l;
    }

    static List<(string, Image, RectTransform)> TileViews(string what, GMItemTile[] tiles)
    {
        var l = new List<(string, Image, RectTransform)>();
        foreach (var t in tiles) if (t && t.gameObject.activeInHierarchy && t.Item != null && t.icon && t.icon.enabled) l.Add((what + ": " + t.Item.name, t.icon, (RectTransform)t.transform));
        return l;
    }

    static void Stage(string sprite)
    {
        var s = sprite != null ? GMUIBuilder.WorldPlate(sprite) : null;
        stage.gameObject.SetActive(s != null);
        if (s == null) return;
        stage.sprite = s; stage.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / s.rect.height;
    }

    static void Shot(string name, FlowState flow, string note, System.Action after = null)
    {
        GameState.Flow = flow;
        root.Apply(flow);
        if (root.battle.gameObject.activeInHierarchy) root.battle.Refresh();
        if (root.map.gameObject.activeInHierarchy) root.map.Refresh();
        if (root.pause.gameObject.activeInHierarchy) root.pause.Refresh();
        if (root.objectiveMarker) root.objectiveMarker.Refresh();
        if (root.armoury.gameObject.activeInHierarchy) root.armoury.Refresh();
        for (int pass = 0; pass < 3; pass++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var lg in root.GetComponentsInChildren<LayoutGroup>(false)) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)lg.transform);
        }
        if (root.map.gameObject.activeInHierarchy) root.map.Refresh();
        after?.Invoke();
        Canvas.ForceUpdateCanvases();
        GMUIShots.Capture(cam, Out + "/" + name + ".png");
        notes.AppendLine(name + ".png  " + note);
    }
}
#endif
