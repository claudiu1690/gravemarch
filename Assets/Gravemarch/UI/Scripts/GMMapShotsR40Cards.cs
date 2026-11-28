using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GMMapShots
{
    IEnumerator Cards40()
    {
        var map = GM.I.campaign;
        var cold = map.Find("cold_harrow");
        Check40(map.taken == 5 && map.Attackable(cold) && cold.endKind == "vault", "battle six vault fixture");
        // Stage a legal saved chest roll beside the vault so both rewards can be inspected together.
        cold.chestSlot = (int)GearSlot.Helm;
        cold.chestKey = Gear.Key(Gear.Roll(new System.Random(40), GearSlot.Helm, 0));
        GameState.Provinces = map.Views();
        GM.I.PublishMap();
        yield return Open40(cold.id, tagHover: true);
        var p = ui.Selected;
        var bonus = GMMapWords.Unlocks(Domain.Hex, GMMapWords.Gain(p, Domain.Hex)).Single();
        Check40(GMMapWords.Points(Domain.Hex) == 1 && GMMapWords.Gain(p, Domain.Hex) == 2 &&
            bonus.name == "Marked Flesh", "expected Hex 1 to 3");
        yield return Page40("unlock/" + bonus.name);
        if (!Before40)
        {
            CheckCaption("unlock/" + bonus.name, "Unlocks " + bonus.name);
            Check40(ui.hits["unlock/" + bonus.name].tip().body == $"Win here and {bonus.name} turns on. {bonus.line}", "unlock effect hover");
            Check40(ui.hits["reward/Hex"].tip().body.Contains("Unlocks " + bonus.name + ": " + bonus.line), "point reward effect");
        }
        yield return Capture("domain_unlock");
        yield return Tip40("unlock/" + bonus.name, "unlock_hover");
        yield return Page40("reward/Hex");
        yield return Tip40("reward/Hex", "domain_points_hover");
        yield return Page40("card-loot/0");
        if (!Before40) CheckCaption("card-loot/0", "A helm, from the Warden's chest");
        yield return Tip40("card-loot/0", "chest_reward_hover");
        yield return Page40("card-loot/1");
        if (!Before40) CheckCaption("card-loot/1", "Pick 1 of 3 pieces of gear, from the vault");
        yield return Tip40("card-loot/1", "vault_reward_hover");
        Log($"R40 state unlock | {p.id} {p.lootEnd} chest={cold.chestKey} 1+2 Hex {bonus.name}");

        foreach (var item in new[] { ("champion", "Champion"), ("lord", "Lord"), ("boss", "Regent") })
        {
            var site = map.provinces.Where(q => !q.held && q.endKind == item.Item1)
                .OrderBy(q => q.id, StringComparer.Ordinal).First();
            yield return Open40(site.id);
            string relicId = Campaign.RelicFor(site);
            Check40(relicId.Length > 0 && (item.Item1 != "boss" || site.id == "pale_keep"), "named reward for " + item.Item1);
            string name = GearTable.Get(relicId).name;
            string row = ui.hits.Keys.First(k => k.StartsWith("card-loot/") &&
                (Before40 ? ui.hits[k].tip().body.Contains(name) : ui.hits[k].GetComponentInChildren<TMP_Text>(true).text.Contains(name)));
            yield return Page40(row);
            if (!Before40) CheckCaption(row, (item.Item1 == "boss" ? "Pick 1 of 3 pieces of gear, and " : "") + name + ", from the " + item.Item2);
            Log($"R40 state ending | {site.id} {site.endKind} {relicId}");
            yield return Capture(item.Item1);
        }

        var risk = map.Views().Where(q => q.attackable && q.risks.Count == 2 && !string.IsNullOrEmpty(q.eventName))
            .OrderBy(q => q.id != cold.id).ThenBy(q => q.id, StringComparer.Ordinal).First();
        yield return Open40(risk.id);
        foreach (string key in new[] { "card-army", "card-event" })
        {
            yield return Page40(key);
            if (!Before40) CheckCaption(key, key == "card-army" ? $"Army: {risk.army}. {risk.armyLine}" :
                $"Event: {risk.eventName}. {risk.eventLine}");
            yield return Capture(key == "card-army" ? "army" : "event");
        }
        if (!Before40) FitPage40();
        yield return RiskClick("No Shrine");
        yield return RiskClick("Two Captains");
        Check40(ui.Selected.risksTaken.Count == 2 && risk.risks.All(r => ui.hits["risk/" + r].GetComponentInChildren<Toggle>().isOn),
            "both risk toggles must be on");
        if (!Before40)
        {
            foreach (var r in risk.risks) CheckCaption("risk/" + r, r + " · +50% Grave-iron");
            CheckRiskArtClearance("risks_on");
            FitPage40();
        }
        Log($"R40 state risks | {risk.id} {risk.army} / {risk.eventName} / {string.Join(", ", ui.Selected.risksTaken)}");
        yield return Capture("risks_on");
        yield return Tip40("risk/No Shrine", "risk_hover");
        if (Before40) yield break;
        yield return FitChips40(cold.id);
        // Inspect all pages, including held sites and less common gear names on this map.
        foreach (var site in map.provinces.OrderBy(q => q.id, StringComparer.Ordinal))
        {
            GameRequests.SelectProvince(site.id);
            ui.Sync();
            yield return Page40("card-kind");
            int pages = 0;
            while (true)
            {
                FitPage40();
                pages++;
                if (!ui.hits.TryGetValue("battle/Next", out var next) || !next.IsInteractable()) break;
                yield return InputAt(next.id, click: true);
                ExitPointer(); ui.Sync();
                Check40(pages <= ui.pageRows.Count, "pagination loop at " + site.id);
            }
            Log($"R40 fit province {site.id} pages={pages}");
        }
        Log($"R40 fit complete provinces={map.provinces.Count} domains={BuildData.Domains.Length} states=2 lines={fitLines}");
    }

    IEnumerator Open40(string id, bool tagHover = false)
    {
        yield return ResetMap();
        if (MapPan.I) MapPan.I.CentreOn(GM.I.campaign.Find(id).mapPos);
        yield return null;
        if (tagHover)
        {
            if (!Before40) Check40(ui.hits["tag/" + id].tip().body.Contains("Unlocks Marked Flesh.") &&
                ui.hits["tag/" + id].tip().body.Contains("+2 Hex (Hex 1 -> 3)"), "province tag reward");
            yield return Tip40("tag/" + id, "tag_hover");
        }
        yield return InputAt("tag/" + id, click: true);
        ExitPointer(); ui.Sync();
        Check40(ui.Selected?.id == id, "card did not open for " + id);
    }

    int fitLines;
    void Fit40(string row, bool fits)
    {
        fitLines++;
        Debug.Log($"[MapFit] {ui.Selected.id} {row} fits={(fits ? "true" : "false")}");
        Check40(fits, "text does not fit " + ui.Selected.id + " / " + row);
    }

    static bool InFrame40(TMP_Text t, RectTransform frame)
    {
        var bounds = frame.rect;
        // Include the quad's material padding when testing visible glyphs against the plate.
        for (int i = 0; i < t.textInfo.characterCount; i++)
        {
            var c = t.textInfo.characterInfo[i];
            if (!c.isVisible) continue;
            var lo = frame.InverseTransformPoint(t.transform.TransformPoint(c.bottomLeft));
            var hi = frame.InverseTransformPoint(t.transform.TransformPoint(c.topRight));
            if (lo.x < bounds.xMin - .5f || hi.x > bounds.xMax + .5f || lo.y < bounds.yMin - .5f || hi.y > bounds.yMax + .5f) return false;
        }
        return !t.isTextTruncated && !t.isTextOverflowing && t.textInfo.characterCount > 0;
    }

    void FitPage40()
    {
        Canvas.ForceUpdateCanvases();
        var card = (RectTransform)ui.PanelLayer.Find("Province card");
        var rows = ui.pageRows.Where(r => r.row.IsChildOf(card) && r.row.gameObject.activeInHierarchy).ToArray();
        foreach (var entry in rows)
        {
            var view = ui.MapRect(entry.viewport);
            var rect = ui.MapRect(entry.row);
            Fit40(entry.row.name + " frame", rect.xMin >= view.xMin - .1f && rect.xMax <= view.xMax + .1f &&
                rect.yMin >= view.yMin - .1f && rect.yMax <= view.yMax + .1f);
        }
        var p = ui.Selected;
        Check40(ui.hits.ContainsKey("card-skulls") == (GMMapWords.Skulls(p) > 0), "empty or missing skull row");
        foreach (var t in card.GetComponentsInChildren<TMP_Text>().Where(t => t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.text)))
        {
            var row = rows.FirstOrDefault(r => t.transform.IsChildOf(r.row)).row;
            t.ForceMeshUpdate();
            string line = t.text.Replace("\n", " ");
            Check40(!new[] { "SWITCHES ON", "LOOT HERE", "IF YOU WIN", "SKULLS: NONE", "PICKS HERE" }
                .Any(s => line.Contains(s, StringComparison.OrdinalIgnoreCase)), "obsolete card copy: " + line);
            Fit40((row ? row.name + " / " : "") + line, InFrame40(t, card) && (!row || InFrame40(t, row)));
        }
        foreach (var item in ui.hits.Where(k => k.Key.StartsWith("risk/") && k.Value.isActiveAndEnabled))
        {
            var toggle = item.Value.GetComponentInChildren<Toggle>();
            var fields = toggle.GetComponentsInChildren<TMP_Text>();
            var name = fields.First(t => t.name != "State");
            var state = fields.Single(t => t.name == "State");
            var plate = toggle.targetGraphic.rectTransform;
            Fit40(item.Key + (toggle.isOn ? " on" : " off"), fields.All(t => InFrame40(t, plate) && t.textInfo.lineCount == 1) &&
                ui.MapRect(name.rectTransform).xMax <= ui.MapRect(state.rectTransform).xMin + .1f &&
                ui.MapRect(state.rectTransform).xMax <= ui.MapRect(toggle.graphic.rectTransform).xMin + .1f);
        }
        foreach (var item in ui.hits.Where(k => k.Value.isActiveAndEnabled &&
            (k.Key.StartsWith("reward/") || k.Key.StartsWith("unlock/") || k.Key.StartsWith("card-loot/"))))
        {
            var icon = item.Value.transform.Find("Icon")?.GetComponent<Image>();
            var labels = item.Value.GetComponentsInChildren<TMP_Text>();
            Fit40(item.Key + " icon and line", icon && icon.sprite && labels.Length > 0 && labels.All(t => t.textInfo.lineCount == 1));
        }
    }

    IEnumerator FitChips40(string id)
    {
        GameRequests.SelectProvince(id); ui.Sync();
        var pool = GameState.BattleDomainPool.ToArray();
        Check40(pool.Length == BuildData.Domains.Length && BuildData.Domains.All(pool.Contains), "incomplete Domain pool");
        var original = GameState.BattleDomains.ToList();
        var screen = GetComponent<GMUIRoot>().map;
        var seen = new HashSet<(Domain, bool)>();
        foreach (var active in pool)
        {
            GameRequests.ChooseBattleDomains(new List<Domain> { active });
            ui.Sync();
            yield return Page40("toggle/" + active);
            FitPage40();
            for (int i = 0; i < pool.Length; i++)
            {
                var chip = (RectTransform)screen.domainChips[i].transform;
                var label = screen.domainChipLabels[i];
                bool on = pool[i] == active;
                int cols = Screen.width < 1600 ? 2 : 3;
                var first = (RectTransform)screen.domainChips[0].transform;
                float expectedX = first.anchoredPosition.x + i % cols * (first.rect.width + 8);
                float expectedY = first.anchoredPosition.y - i / cols * screen.domainRowHeight;
                var slot = ui.MapRect(label.rectTransform);
                var plate = ui.MapRect(screen.domainChipPlates[i].rectTransform);
                var icon = ui.MapRect(screen.domainChipIcons[i].rectTransform);
                var tick = ui.MapRect(screen.domainChipTicks[i].rectTransform);
                bool fits = ui.hits["toggle/" + pool[i]].isActiveAndEnabled && screen.domainChipTicks[i].gameObject.activeSelf == on &&
                    Mathf.Abs(chip.anchoredPosition.x - expectedX) < .1f && Mathf.Abs(chip.anchoredPosition.y - expectedY) < .1f &&
                    label.text == pool[i].ToString() && label.enableAutoSizing &&
                    Mathf.Abs(label.fontSizeMin - .7f * label.fontSizeMax) < .1f && label.fontSize + .1f >= label.fontSizeMin &&
                    label.textInfo.lineCount == 1 && InFrame40(label, chip) && slot.xMin >= icon.xMax && slot.xMax <= tick.xMin &&
                    slot.xMin >= plate.xMin && slot.xMax <= plate.xMax;
                Fit40(pool[i] + (on ? " chip on" : " chip off"), fits);
                seen.Add((pool[i], on));
            }
        }
        Check40(seen.Count == 2 * pool.Length, "unmeasured Domain chip state");
        GameRequests.ChooseBattleDomains(new List<Domain>());
        ui.Sync();
        yield return Page40("toggle/" + pool[0]);
        FitPage40();
        GameRequests.ChooseBattleDomains(original); ui.Sync();
        if (original.Count == 3)
        {
            var fourth = pool.First(d => !original.Contains(d));
            yield return Page40("toggle/" + fourth);
            yield return InputAt("toggle/" + fourth, click: true);
            ExitPointer(); ui.Sync();
            Check40(screen.domainWarn.gameObject.activeInHierarchy, "missing fourth-Domain warning");
            FitPage40();
        }
    }
}
