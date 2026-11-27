using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class GMDomainProof
{
    public const string Map = "Assets/Gravemarch/World/Scenes/Conquest_Harrowmark_Wide.unity";
    public const string Output = "docs/shots/r37_domains/pass3";

    static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }

    static string LiveKind(string id, string authored)
    {
        if (Campaign.OldBattles || Campaign.OldArena) return authored;
        if (Campaign.Arenas26.Contains(id)) return "Elite";
        foreach (var pair in Campaign.KindSwap26) if (pair.id == id) return pair.kind;
        return authored;
    }

    // Also callable from a managed test runner. Read the serialized anchors in the shipped map.
    public static string WriteReports()
    {
        var anchors = Regex.Split(File.ReadAllText(Map), @"(?m)^--- !u!")
            .Where(chunk => chunk.Contains("Assembly-CSharp::ProvinceAnchor")).Select(chunk =>
            {
                string Field(string key) => Regex.Match(chunk, @"(?m)^  " + key + @": ([^\r\n]*)").Groups[1].Value;
                var id = Field("id");
                return (id, kind: LiveKind(id, Field("kind")), main: (Domain)int.Parse(Field("domain")),
                    second: int.TryParse(Field("pointsB"), out var second) ? (Domain)second : default, fixedSecond: Field("pointsB").Length > 0);
            }).OrderBy(a => a.id).ToArray();
        Require(anchors.Length == 20 && anchors.Count(a => a.kind == "Boss") == 1, "Expected the 20 live Harrowmark anchors.");
        var minima = BuildData.Domains.ToDictionary(d => d, d => int.MaxValue);
        var maxima = BuildData.Domains.ToDictionary(d => d, d => 0);
        var minimumSeed = BuildData.Domains.ToDictionary(d => d, d => 0);
        var dump = new StringBuilder("Harrowmark • seed 37 • main and second payouts\n");
        for (int seed = 0; seed < 200; seed++)
        {
            var totals = BuildData.Domains.ToDictionary(d => d, d => 0);
            foreach (var p in anchors)
            {
                var r = ProvinceDomains.Roll(p.id, p.main, p.second, p.fixedSecond, p.kind,
                    new System.Random(seed ^ ProvinceDomains.Hash(p.id)));
                Require(totals.ContainsKey(r.main) && totals.ContainsKey(r.second) && r.main != r.second, p.id);
                totals[r.main] += r.a; totals[r.second] += r.b;
                if (seed == 37) dump.AppendLine($"{p.id,-17} {p.kind,-9} +{r.a} {r.main,-6} +{r.b} {r.second}");
            }
            foreach (var d in BuildData.Domains)
            {
                if (totals[d] < minima[d]) { minima[d] = totals[d]; minimumSeed[d] = seed; }
                maxima[d] = Math.Max(maxima[d], totals[d]);
            }
        }
        dump.AppendLine("\nGear affixes • Worn / Tempered / Lordly / Ancient");
        var gear = BuildData.Domains.ToDictionary(d => d, d => new int[4]);
        foreach (var item in GearTable.Items)
        {
            Require(item.noDomain || gear.ContainsKey(item.domain), item.id);
            foreach (var line in item.lines.Where(l => l.stat.StartsWith("domain:")))
            {
                var d = (Domain)Enum.Parse(typeof(Domain), line.stat.Substring(7));
                Require(gear.ContainsKey(d), item.id + " " + line.stat);
                for (int i = 0; i < 4; i++) gear[d][i] += (int)line.v[i];
                dump.AppendLine($"{item.id,-24} {d,-6} {string.Join(" / ", line.v)}");
            }
        }
        foreach (var d in BuildData.Domains) dump.AppendLine($"All {d} affixes: {string.Join(" / ", gear[d])}");
        dump.AppendLine("Worn gear contributes at most 8 points across all slots.");
        var table = new StringBuilder($"Real map: {Map}\nSeeds 0..199 inclusive. All 20 provinces including Home and Regent. Gear excluded.\n");
        table.AppendLine("Domain    Minimum   First minimum seed   Maximum");
        foreach (var d in BuildData.Domains) table.AppendLine($"{d,-9} {minima[d],6} {minimumSeed[d],20} {maxima[d],9}");
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output, "no_iron.txt"), dump.ToString());
        File.WriteAllText(Path.Combine(Output, "reach_count.txt"), table.ToString());
        Require(minima.Values.All(n => n >= 9), "A Domain fell below nine.");
        return table.ToString();
    }

    public static void Count() => Debug.Log(WriteReports());

    static Campaign LoadScene(out ConquestMap map)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-savedir");
        Require(i >= 0 && i + 1 < args.Length, "Run through Tools/RunUnity.ps1 with a local savedir.");
        // Unity may recreate Temp after the wrapper prepares the test directory.
        Directory.CreateDirectory(args[i + 1]);
        Gear.SavePathOverride = Path.Combine(args[i + 1], "gravemarch_gear.json");
        Campaign.SavePathOverride = Path.Combine(args[i + 1], "gravemarch_save.json");
        EditorSceneManager.OpenScene(Map);
        map = Object.FindAnyObjectByType<ConquestMap>();
        var c = new Campaign { mapSeed = 37 };
        c.SyncFromMap(map);
        return c;
    }

    public static void Verify()
    {
        Count();
        var c = LoadScene(out var map);
        var home = c.provinces.Single(p => p.start);
        Require(home.amountA + home.amountB == 0, "Home paid points.");
        var build = c.build;
        Require(Gear.DomainPoints().Count == 0, "Verify with bare gear.");
        var oldPool = Build.AllowedDomains;
        try
        {
            Build.AllowedDomains = Array.Empty<Domain>();
            Stats.Points = c.DomainPoints();
            var found = new HashSet<string>();
            for (int seed = 0; seed < 256; seed++)
            {
                foreach (var offer in build.RollOffers(new System.Random(seed)))
                {
                    if (offer.skill?.noDomain == true) found.Add(offer.skill.id);
                    if (offer.passive != null) found.Add(offer.passive.id);
                }
            }
            foreach (var id in new[] { "bulwark", "cleave", "whetstone", "plate" })
                Require(found.Contains(id), "Card unavailable at zero points: " + id);
        }
        finally { Build.AllowedDomains = oldPool; }

        foreach (var bonus in BuildData.Dominions)
        {
            var test = new Campaign();
            var province = new Campaign.Province { held = true, pointsA = bonus.domain, amountA = bonus.rank - 1 };
            test.provinces.Add(province);
            test.DomainPoints();
            Require(!test.build.Dominion(bonus.domain, bonus.rank), bonus.name + " below threshold");
            province.amountA++; test.DomainPoints();
            Require(test.build.Dominion(bonus.domain, bonus.rank), bonus.name);
            province.amountA = 0; test.DomainPoints();
            var restored = Campaign.FromJson(test.ToJson());
            Require(restored.build.Dominion(bonus.domain, bonus.rank), bonus.name + " after save/reload");
        }
        // Exercise the real comparison, equip and take-off paths with a local campaign save.
        var gearCampaign = new Campaign();
        var helm = Gear.FromKey("rimewatch_helm:3", "Domain proof");
        Gear.Add(helm, false);
        Gear.StatsIf(helm.uid, () =>
        {
            gearCampaign.DomainPoints(observe: false);
            return new List<StatRow>();
        });
        Require(!gearCampaign.build.Dominion(Domain.Frost, 3), "Preview unlocked Deep Chill.");
        Require(Gear.Equip(helm.uid) && gearCampaign.DomainPoints()[Domain.Frost] == 3, "Worn Frost helm");
        Require(Gear.TakeOff(GearSlot.Helm) && !gearCampaign.DomainPoints().ContainsKey(Domain.Frost), "Removed helm");
        string previousPath = Campaign.SavePathOverride;
        try
        {
            Campaign.SavePathOverride = Path.Combine(Path.GetDirectoryName(previousPath),
                "domain_proof_" + Guid.NewGuid().ToString("N") + ".json");
            gearCampaign.Save();
            Require(Campaign.Load()?.build.Dominion(Domain.Frost, 3) == true, "Lost gear milestone after disk reload.");
        }
        finally { Campaign.SavePathOverride = previousPath; }
        foreach (var p in c.provinces) p.held = true;
        var points = c.DomainPoints();
        Require(points.Keys.All(d => BuildData.Domains.Contains(d)), "Retired Domain in held points.");
        Require(BuildData.Domains.All(d => points[d] >= 9 && build.Dominion(d, 9)), "Live map below nine.");
        Require(!new Campaign().build.Dominion(Domain.Frost, 3), "New conquest inherited bonuses.");
        c.battleDomains.AddRange(new[] { "set", "Iron", "Ash" });
        var legacy = c.ToJson().Replace("brandholt|Lord|Frost|Blood", "brandholt|Lord|Iron|Blood")
                               .Replace("gallowgate|Home|Bone|Frost|0|0", "gallowgate|Home|Iron|Iron|2|0");
        legacy = Regex.Replace(legacy, @"""earnedDomains""\s*:\s*\[[^\]]*\]\s*,", "");
        Require(!legacy.Contains("earnedDomains") && legacy.Contains("brandholt|Lord|Iron|Blood"), "Legacy fixture");
        var loaded = Campaign.FromJson(legacy);
        loaded.SyncFromMap(map);
        Require(loaded.battleDomains.SequenceEqual(new[] { "set", "Frost", "Blood" }), "Legacy battle choices");
        Require(loaded.Find("brandholt").held && loaded.Find("brandholt").pointsA == Domain.Frost
            && loaded.Find("gallowgate").amountA == 0 && !loaded.DomainPoints().ContainsKey(Domain.Iron), "Legacy payouts");
        foreach (var rank in new[] {3, 6, 9}) Require(!build.Dominion(Domain.Iron, rank), "Parked Iron fired.");
        Debug.Log("[Domain proof] Passed all twelve thresholds, four zero-point cards, gear preview/equip/removal, disk reload, legacy rolls and live map.");
    }

    public static void Review()
    {
        Verify();
        Shoot();
        Shoot720();
    }

    public static void Shoot() => ShootAt(1920, 1080);
    public static void Shoot720() => ShootAt(1280, 720);

    static void ShootAt(int width, int height)
    {
        var campaign = LoadScene(out var map);
        var cam = map.conquestCamera;
        Require(cam, "Missing conquest camera.");
        cam.tag = "MainCamera"; cam.enabled = true;
        var rt = new RenderTexture(width, height, 24); rt.Create(); cam.targetTexture = rt;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GMUIBuilder.PrefabPath));
        var root = go.GetComponent<GMUIRoot>();
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = cam; root.canvas.planeDistance = 5;
        var scaler = root.canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = height / GMUIShots.RefH; root.canvas.scaleFactor = scaler.scaleFactor;
        root.Init(); Directory.CreateDirectory(Output);
        void Capture(string name)
        {
            if (width == 1920) { GMUIShots.Capture(cam, $"{Output}/{name}.png"); return; }
            Canvas.ForceUpdateCanvases(); cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply();
                File.WriteAllBytes($"{Output}/{name}_720.png", tex.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; Object.DestroyImmediate(tex); }
        }
        int mostUnlocks = 0;
        for (int band = 0; band < 4;)
        {
            GameState.DomainPoints = campaign.DomainPoints();
            GameState.Provinces = campaign.Views();
            var open = GameState.Provinces.Where(p => p.attackable).ToList();
            int UnlockCount(ProvinceView p) => BuildData.Dominions.Count(b => !GMDomainLedger.On(b.domain, b.rank)
                && GMDomainLedger.Points(b.domain) + (p.pointsA == b.domain ? p.amountA : 0)
                + (p.pointsB == b.domain ? p.amountB : 0) >= b.rank);
            var chosen = open.OrderByDescending(UnlockCount).FirstOrDefault();
            GameState.SelectedProvinceId = chosen?.id;
            Stats.Points = GameState.DomainPoints; GameState.Level = campaign.build.level;
            campaign.build.FillViews(GameState.Skills); GameState.HeroStats = Stats.HeroRows(null);
            GameState.Flow = FlowState.ConquestMap; root.Apply(GameState.Flow); root.map.Refresh();
            int unlocks = chosen != null ? UnlockCount(chosen) : 0;
            if (unlocks > mostUnlocks)
            {
                var forecast = root.map.provincePanel.transform.Find("BonusPreview").GetComponent<TMPro.TMP_Text>();
                Require(forecast.text.Contains("Taking it switches on") && Regex.Matches(forecast.text, "<color=").Count == unlocks,
                    "Missing labelled province forecast.");
                Capture("province_tooltip"); mostUnlocks = unlocks;
            }
            int frost = GMDomainLedger.Points(Domain.Frost);
            if (Math.Min(3, frost / 3) == band)
            {
                string state = new[] { "0-2", "3-5", "6-8", "9-plus" }[band];
                foreach (var badge in root.map.points.Where(r => r.transform.parent.gameObject.activeInHierarchy))
                    CheckCounter((RectTransform)badge.transform.parent, badge.domain, badge.nameLabel, badge.givesLabel, false);
                Capture("map_" + state);
                if (band == 2)
                    CaptureLedger(root.map.pointsColumn, "map_bonuses", Capture);

                GameState.Flow = FlowState.Paused; root.Apply(GameState.Flow); root.pause.Refresh();
                var sheet = root.pause.sheet;
                // r37 carry (Core A merge): the Marshal's Cleave is the weapon attack, a stat row on the sheet, not a slotted tile.
                Require(!sheet.tilesB.Any(t => t.gameObject.activeInHierarchy && t.Skill?.id == "cleave"), "Marshal attack shown in a skill slot.");
                // (the Weapon attack row itself is checked in the player by the carry lane's slots phase)
                for (int i = 0; i < BuildData.Domains.Length; i++)
                {
                    var m = sheet.medalsB[i];
                    CheckCounter(m.rt, BuildData.Domains[i], m.name, m.rt.Find("Bonus names").GetComponent<TMPro.TMP_Text>(), true);
                }
                CheckSheetLayout(sheet, scaler.scaleFactor);
                Capture("sheet_" + state);
                CaptureLedger(sheet.rootB, "bonuses_" + state, Capture);
                band++;
                if (band == 4) break;
            }
            var next = open.OrderByDescending(p => p.pointsA == Domain.Frost ? p.amountA : p.pointsB == Domain.Frost ? p.amountB : 0)
                           .ThenBy(p => p.id).First();
            campaign.Find(next.id).held = true; map.Find(next.id).SetOwner(true);
        }
        CaptureFullSheet(root.pause.sheet, scaler.scaleFactor,
            () => Capture(width == 1920 ? "sheet_full_1080" : "sheet_full"));
        cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
        Require(mostUnlocks > 0, "No threshold-crossing preview captured.");
    }

    // The last conquered state supplies the points. Use the normal skill and passive paths for the crowded sheet.
    static void CaptureFullSheet(GMBuildSheet sheet, float scale, Action capture)
    {
        var full = Build.KnightMarshal();
        foreach (string id in new[] { "bulwark", "lance", "hoarfrost", "spikes", "shards", "witchmark" })   // r37 carry: six slotted skills; Cleave is the weapon attack
            full.skills.Add(new OwnedSkill { def = BuildData.Skill(id) });   // r37 carry: Apply now checks held points and the battle's Domains
        var previousBuild = Battle.Build;
        var previousSkills = GameState.Skills;
        var previousRows = GameState.HeroStats;
        var previousPassives = GameState.Passives;
        var previousViews = GameState.PassiveViews;
        var previousKeys = GameState.Keystones;
        int previousLevel = GameState.Level;
        try
        {
            full.passives.Clear();   // r37 carry: passive counts live on the build
            foreach (string id in new[] { "whetstone", "plate", "reach", "marrow" }) full.passives[id] = full.PassiveCount(id) + 1;
            Battle.Build = full; Stats.PublishPassives();
            GameState.Level = full.level = full.skills.Count + full.passives.Count;
            GameState.Skills = new List<SkillView>();
            full.FillViews(GameState.Skills);
            for (int i = 0; i < full.skills.Count; i++) GameState.Skills[i].stats = SkillTracks.Rows(full.skills[i], null);
            GameState.HeroStats = Stats.HeroRows(null);
            sheet.hud.Refresh();
            sheet.Refresh();
            Require(sheet.tilesB.Count(t => t.gameObject.activeInHierarchy) == 6
                && sheet.passivesB.Count(p => p.rt.gameObject.activeInHierarchy) == 4, "Full sheet is missing held cards.");
            CheckSheetLayout(sheet, scale);
            capture();
        }
        finally
        {
            GameState.Passives = previousPassives; GameState.PassiveViews = previousViews; GameState.Keystones = previousKeys;
            Battle.Build = previousBuild;
            GameState.Level = previousLevel; GameState.Skills = previousSkills; GameState.HeroStats = previousRows;
            sheet.hud.Refresh();
            sheet.Refresh();
        }
    }

    static void CheckSheetLayout(GMBuildSheet sheet, float scale)
    {
        Canvas.ForceUpdateCanvases();
        var layout = (RectTransform)sheet.rootB.transform;
        Rect Bounds(Transform child, bool includeTextHeight = false)
        {
            var rt = (RectTransform)child;
            Rect rect = rt.rect;
            if (includeTextHeight)
            {
                var text = rt.GetComponent<TMPro.TMP_Text>();
                text.ForceMeshUpdate();
                var glyphs = text.bounds;
                rect.yMin = Mathf.Min(rect.yMin, glyphs.min.y);
                rect.yMax = Mathf.Max(rect.yMax, glyphs.max.y);
            }
            Vector2 min = layout.InverseTransformPoint(rt.TransformPoint(rect.min));
            Vector2 max = layout.InverseTransformPoint(rt.TransformPoint(rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        Rect column = Bounds(layout.Find("StatsPanel"));
        Rect heading = Bounds(layout.Find("Title_YOURDOMAINPOINTS"));
        Rect rule = Bounds(layout.Find("Bar_YOUR DOMAIN POINTS"));
        Rect button = Bounds(layout.Find("Domain bonuses/SPR_Frame"));
        float gearBottom = sheet.gearSockets.Min(s => Bounds(s.slotLabel.transform).yMin);
        Require(gearBottom > Mathf.Max(heading.yMax, rule.yMax, button.yMax)
            && rule.xMax < heading.xMin && heading.xMax < button.xMin && button.xMax <= column.xMax + .1f,
            "Domain heading or button crosses the gear labels, section rule or column edge.");
        foreach (var tile in sheet.tilesB.Where(t => t.gameObject.activeInHierarchy))
            Require(column.xMax < Bounds(tile.frame.transform).xMin, "Skills extend into the Domain column.");
        foreach (var passive in sheet.passivesB.Where(m => m.rt.gameObject.activeInHierarchy))
            Require(column.xMax < Bounds(passive.rt).xMin, "Passives extend into the Domain column.");
        float ceiling = Mathf.Min(heading.yMin, button.yMin);
        float minRowGap = float.PositiveInfinity;
        Rect names = default;
        var rows = sheet.medalsB.Where(m => m.rt.gameObject.activeInHierarchy).ToArray();
        Require(rows.Length == BuildData.Domains.Length, "Missing Domain row on the Build Sheet.");
        foreach (var medal in rows)
        {
            Rect title = Bounds(medal.name.transform, true);
            Rect icon = Bounds(medal.ring.transform);
            Rect rail = Bounds(medal.rt.Find("Point scale"));
            float rowTop = Mathf.Max(title.yMax, icon.yMax);
            float firstLineBottom = Mathf.Min(title.yMin, icon.yMin, rail.yMin);
            for (int rank = 3; rank <= 9; rank += 3)
            {
                Rect tick = Bounds(medal.rt.Find("Threshold " + rank), true);
                Rect notch = Bounds(medal.rt.Find("Notch " + rank));
                Require((tick.yMin - Mathf.Max(rail.yMax, notch.yMax)) * scale >= 1f && tick.xMax < column.xMax,
                    $"{medal.name.text} threshold {rank} touches its bar or crosses the column edge.");
                rowTop = Mathf.Max(rowTop, tick.yMax);
                firstLineBottom = Mathf.Min(firstLineBottom, notch.yMin);
            }
            Require(rowTop < ceiling, "Domain row touches the preceding content: " + medal.name.text);
            if (names.height > 0) minRowGap = Mathf.Min(minRowGap, (ceiling - rowTop) * scale);
            names = Bounds(medal.rt.Find("Bonus names"), true);
            Require(names.yMax < firstLineBottom && names.xMax <= column.xMax,
                "Bonus names touch the first line or cross the column edge: " + medal.name.text);
            ceiling = names.yMin;
        }
        Require(minRowGap >= 4f, $"Domain rows have only {minRowGap:F1} px between them.");
        // Past the lower-left ornament, the frame sprite's inner lip reaches 60 units into the sheet.
        Require(names.xMin >= layout.rect.xMin + 144f, "Bone names enter the lower-left ornament.");
        float clearance = (ceiling - (layout.rect.yMin + 60f)) * scale;
        Require(clearance >= 10f, $"Bone row clears the inner frame by only {clearance:F1} px.");
        Debug.Log($"[Domain proof] Sheet frame clearance {clearance:F1} px; {sheet.tilesB.Count(t => t.gameObject.activeInHierarchy)} skills. Minimum Domain row gap {minRowGap:F1} px.");
    }

    static void CheckCounter(RectTransform row, Domain domain, TMPro.TMP_Text title, TMPro.TMP_Text names, bool sheet)
    {
        int points = GMDomainLedger.Points(domain);
        Require(title.text == $"{domain} {points}", "Missing counter total for " + domain);
        var fill = (RectTransform)row.Find("Point scale/Current points");
        Require(Mathf.Approximately(fill.anchorMax.x, Mathf.Clamp01(points / 9f)), "Incorrect fill for " + domain);
        if (domain == Domain.Blood)
            Require(title.color == GMUIStyle.DomainColor(domain) && fill.GetComponent<Image>().color == title.color,
                "Blood title or bar lost its Domain colour.");
        names.ForceMeshUpdate();
        Require(names.fontSize >= 42 && names.textInfo.lineCount <= (sheet ? 1 : 2)
            && names.textBounds.size.x <= names.rectTransform.rect.width + 1,
            "Bonus names exceed the space for " + domain + " at " + points);
        bool firstOff = true;
        foreach (var bonus in BuildData.Dominions.Where(b => b.domain == domain))
        {
            bool on = GMDomainLedger.On(domain, bonus.rank);
            var mark = row.Find("Notch " + bonus.rank + "/Mark").GetComponent<Image>();
            Require((mark.color.maxColorComponent > .5f) == on, "Incorrect notch for " + bonus.name);
            if (sheet || on) Require(names.text.Contains(bonus.name), "Missing " + bonus.name);
            if (firstOff && !on)
            {
                if (sheet || bonus.rank == 3)
                    Require(names.text.Contains(bonus.name + " at " + bonus.rank), "Missing next threshold for " + domain);
                firstOff = false;
            }
        }
    }

    static void CaptureLedger(GameObject section, string filename, Action<string> capture)
    {
        var button = section.GetComponentsInChildren<Button>().Single(b => b.name == "Domain bonuses");
        button.onClick.Invoke();
        var ledger = GMDomainLedger.Current;
        Require(ledger && ledger.GetComponentInChildren<GMCloth>(), "Missing oak ground in the open ledger.");
        foreach (var bonus in BuildData.Dominions)
        {
            var cell = ledger.transform.Find($"Ledger/{bonus.domain}/{bonus.name}");
            bool on = GMDomainLedger.On(bonus.domain, bonus.rank);
            var state = cell.Find("State").GetComponent<TMPro.TMP_Text>();
            Require(state.text == (on ? $"On · {bonus.rank} points" : $"At {bonus.rank} {bonus.domain} points")
                && (cell.Find("Lit marker") != null) == on && (cell.Find("Lit edge") != null) == on,
                "Incorrect ledger state for " + bonus.name);
            if (on && bonus.domain == Domain.Blood)
                Require(state.color == GMUIStyle.DomainColor(Domain.Blood), "Blood On label lost its Domain colour.");
            if (!on)
            {
                float alpha = cell.Find("Name").GetComponent<TMPro.TMP_Text>().color.a;
                Require(alpha >= .4f && alpha <= .5f && Mathf.Approximately(alpha, cell.Find("Effect").GetComponent<TMPro.TMP_Text>().color.a)
                    && state.color.a >= .8f, "Incorrect pending bonus contrast for " + bonus.name);
            }
        }
        capture(filename);
        var close = ledger.transform.Find("Ledger/Close").GetComponent<Button>();
        Require(close.transform.Find("SPR_Frame").GetComponent<Image>().sprite, "Missing Close button frame.");
        close.onClick.Invoke();
        Require(!GMDomainLedger.Current, "Close left the ledger open.");
    }

    // The existing autopilot starts at Boot. In the editor Application.Quit does not terminate play mode.
    public static void Bot()
    {
        SessionState.SetBool("GMDomains37Bot", true);
        SessionState.SetString("GMDomains37Start", DateTime.UtcNow.Ticks.ToString());
        EditorSceneManager.OpenScene("Assets/Gravemarch/Core/Scenes/Boot.unity");
        ResumeBot();
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void ResumeBot()
    {
        EditorApplication.update -= PollBot;
        if (SessionState.GetBool("GMDomains37Bot", false)) EditorApplication.update += PollBot;
    }

    static void PollBot()
    {
        var start = new DateTime(long.Parse(SessionState.GetString("GMDomains37Start", "0")), DateTimeKind.Utc);
        var report = Path.Combine(Output, "bot", "report.txt");
        bool finished = File.Exists(report) && File.GetLastWriteTimeUtc(report) >= start;
        if (!finished && DateTime.UtcNow - start < TimeSpan.FromMinutes(55)) return;
        EditorApplication.update -= PollBot;
        SessionState.EraseBool("GMDomains37Bot");
        bool ok = finished && File.ReadAllText(report).Contains("battle 2") && !File.ReadAllText(report).Contains("TIMEOUT waiting");
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
