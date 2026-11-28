using System;
using System.Collections;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GMMapShots
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("R39 " + message);
    }

    IEnumerator Round39()
    {
        string phase = GMMapUi.Argument("-mapr39case");
        bool real = phase == "save" || phase == "reload";
        int battle = phase switch { "early" => 1, "second" => 2, "muster" => 3, "fifth" => 5,
            "risks" or "save" or "reload" => 6, _ => throw new ArgumentException("Unknown -mapr39case " + phase) };
        Require(GMMapUi.Option == MapUiOption.B && GM.I.campaign.taken + 1 == battle, "wrong map or battle");
        Require(GMMapFake.Requested == !real, "fixture flag does not match proof phase " + phase);
        yield return null; // Give the fixture (or Plan) its first published map frame.
        ui.Sync();
        string id = phase == "muster" ? "blackfen" : "cold_harrow";
        Require(ui.Selected?.id == id && ui.Selected.attackable, "expected Continue to open " + id);
        // Remove any pointer focus inherited from the title. Reopen the very same province.
        ui.ResetView();
        yield return InputAt("tag/" + id, click: true);
        ExitPointer(); ui.Sync();
        Require(ui.Selected?.id == id, "selecting the tag did not reopen the card");
        Log($"R39 {phase}: battle {battle}, {id}, {Screen.width}x{Screen.height}, {(real ? "Plan" : "fixture")}");
        if (real)
        {
            Require(GameRequests.ChooseRisks != null, "Plan has no ChooseRisks handler");
            if (phase == "save")
            {
                CheckRiskStates(false, false);
                yield return RiskClick("No Shrine");
                CheckRiskStates(true, false);
                GM.I.campaign.Save();
                Require(File.Exists(Campaign.SavePath), "campaign save missing");
            }
            else CheckRiskStates(true, false); // Fresh process. No ChooseRisks call before this check.
            yield return Capture(phase == "save" ? "choice_saved" : "choice_reloaded");
        }
        else if (battle <= 2)
        {
            Require(!ui.hits.ContainsKey("card-army") && !ui.hits.ContainsKey("card-event") &&
                !ui.hits.Keys.Any(k => k.StartsWith("army-mark/") || k.StartsWith("risk/")) &&
                !ui.PanelLayer.Find("Province card/Risks"), "early rows or tag marks present");
            yield return Capture("battle_" + battle);
        }
        else
        {
            yield return ShowRow("card-army");
            if (phase == "muster")
            {
                CheckCaption("card-army", "Army: The Muster. The usual dead: soldiers, runners, a captain.");
                Require(!ui.hits.ContainsKey("card-event") && !ui.hits.ContainsKey("army-mark/" + id) &&
                    !ui.PanelLayer.Find("Province card/Risks"), "Muster has an unexpected event, mark or risks");
                yield return Capture("muster");
                yield return Hover("card-army", "The usual dead: soldiers, runners, a captain.", "muster_hover");
            }
            else
            {
                CheckCaption("card-army", "Army: The Guard. Grave Behemoths under two Bone Captains.");
                if (battle == 5)
                {
                    Require(!ui.PanelLayer.Find("Province card/Risks"), "risks offered before battle 6");
                    yield return Capture("battle_5");
                }
                else
                {
                    yield return Hover("card-army", "Grave Behemoths under two Bone Captains.", "army_hover");
                    yield return ShowRow("card-event");
                    CheckCaption("card-event", "Event: Second Surge. The dead surge twice.");
                    yield return Hover("card-event", "The dead surge twice.", "event_hover");
                    var mark = ui.hits["army-mark/" + id];
                    Require(mark.isActiveAndEnabled, "selected army mark hidden");
                    yield return Capture("army_mark");
                    yield return Hover(mark.id, "Grave Behemoths under two Bone Captains.", "army_mark_hover");
                    CheckRiskStates(false, false);
                    yield return Capture("risks_off");
                    yield return Hover("risk/No Shrine", "No shrine wakes here. Each risk you take adds +50% Grave-iron from this battle.", "no_shrine_hover");
                    yield return RiskClick("No Shrine"); CheckRiskStates(true, false);
                    yield return Capture("no_shrine_on");
                    yield return Hover("risk/Two Captains", "Two more captains rise. Each risk you take adds +50% Grave-iron from this battle.", "two_captains_hover");
                    yield return RiskClick("Two Captains"); CheckRiskStates(true, true);
                    yield return Capture("risks_on");
                    yield return RiskClick("No Shrine"); CheckRiskStates(false, true);
                    yield return RiskClick("Two Captains"); CheckRiskStates(false, false);
                }
            }
        }
        Log("R39 PASS " + phase);
    }

    void CheckCaption(string id, string text)
    {
        Require(ui.hits.TryGetValue(id, out var hit) && hit.isActiveAndEnabled &&
            hit.GetComponentsInChildren<TMP_Text>().Any(t => t.text == text), "missing visible " + text);
    }

    IEnumerator ShowRow(string id)
    {
        Require(ui.hits.TryGetValue(id, out var hit), "missing " + id);
        while (!hit.isActiveAndEnabled)
        {
            Require(ui.hits.TryGetValue("battle/Next", out var next) && next.IsInteractable(), "cannot page to " + id);
            yield return InputAt(next.id, click: true);
            ExitPointer(); ui.Sync();
            hit = ui.hits[id];
        }
    }

    IEnumerator Hover(string id, string body, string file)
    {
        yield return InputAt(id);
        yield return Until(() => ui.TipPanel && ui.TipPanel.GetComponentsInChildren<TMP_Text>().Any(t => t.text == body),
            "rendered hover for " + id);
        Require(ui.hits[id].isActiveAndEnabled, "tooltip hid its target " + id);
        Require(!ui.MapRect(ui.TipPanel).Overlaps(ui.MapRect((RectTransform)ui.hits[id].transform)), "tooltip covers " + id);
        yield return Capture(file);
        ExitPointer();
    }

    IEnumerator RiskClick(string name)
    {
        yield return InputAt("risk/" + name, click: true);
        ExitPointer(); yield return null; ui.Sync();
    }

    // Run on the capture frame. Attack's mirrored frame sprites extend above the
    // button and its hit face. All four transformed corners count, including spikes.
    void CheckRiskArtClearance(string shot)
    {
        var risks = ui.PanelLayer.Find("Province card/Risks");
        if (!risks || !risks.gameObject.activeInHierarchy) return;
        var map = GetComponent<GMUIRoot>().map;
        var canvas = ui.surface.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        Rect ScreenRect(RectTransform rt)
        {
            rt.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]), max = min;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector2 pixel = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
                min = Vector2.Min(min, pixel);
                max = Vector2.Max(max, pixel);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        var sprites = map.attack.GetComponentsInChildren<Image>()
            .Where(im => im.isActiveAndEnabled && im.overrideSprite && im.color.a > 0).ToArray();
        Require(sprites.Length > 0, "missing Attack art");
        float artTop = sprites.Max(im => ScreenRect(im.rectTransform).yMax);
        var labels = risks.GetComponentsInChildren<TMP_Text>();
        Require(labels.Length >= 1 + ui.Selected.risks.Count * 2, "risk captions missing");
        int textGap = Mathf.FloorToInt(labels.Min(t => ScreenRect(t.rectTransform).yMin) - artTop);
        Require(textGap > 0, $"{shot}: risk text has no clear pixel above Attack art ({textGap}px)");
        var chips = risks.GetComponentsInChildren<Toggle>();
        Require(chips.Length == ui.Selected.risks.Count, "risk controls missing");
        int chipGap = Mathf.FloorToInt(chips.Min(t => ScreenRect((RectTransform)t.transform).yMin) - artTop);
        Require(chipGap > 0, $"{shot}: risk chip has no clear pixel above Attack art ({chipGap}px)");
        foreach (var chip in chips)
        {
            var frame = chip.targetGraphic.GetComponent<Outline>();
            Require(frame && frame.isActiveAndEnabled && !frame.useGraphicAlpha && frame.effectColor.a > 0 &&
                chip.targetGraphic is Image plate && plate.overrideSprite == map.domainChipPlates[0].overrideSprite,
                "missing Domain chip frame");
            foreach (var text in chip.GetComponentsInChildren<TMP_Text>())
            {
                float size = ui.surface.InverseTransformVector(text.transform.TransformVector(Vector3.up * text.fontSize)).magnitude;
                Require(size + .01f >= map.domainChipLabels[0].fontSizeMax * .5f, "risk type smaller than Domain type");
            }
        }
        Log($"R39 CLEAR {shot} | {labels.Length} text rects, {sprites.Length} Attack sprites, text gap {textGap}px, chip gap {chipGap}px");
    }

    void CheckRiskStates(bool shrine, bool captains)
    {
        ui.Sync();
        var p = ui.Selected;
        Require((p.risksTaken?.Count ?? 0) == (shrine ? 1 : 0) + (captains ? 1 : 0), "wrong number chosen");
        Check("No Shrine", shrine);
        Check("Two Captains", captains);
        void Check(string name, bool on)
        {
            string key = "risk/" + name;
            CheckCaption(key, name + " · +50% Grave-iron");
            CheckCaption(key, on ? "On" : "Off");
            var toggle = ui.hits[key].GetComponentInChildren<Toggle>();
            Require(toggle && toggle.isOn == on && toggle.graphic.gameObject.activeInHierarchy == on,
                "Domain check mark differs for " + name);
            Require((p.risksTaken?.Contains(name) == true) == on, "contract differs for " + name);
            var box = ui.MapRect((RectTransform)ui.hits[key].transform);
            var attack = ui.MapRect((RectTransform)ui.hits["attack"].transform);
            Require(box.yMax <= attack.yMin && box.yMin >= 0 && attack.yMax <= ui.surface.rect.height, "risk or Attack outside footer");
        }
    }
}
