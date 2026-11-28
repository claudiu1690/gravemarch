using System;
using System.Collections;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;

public sealed partial class GMMapShots
{
    bool Before40 => Has("-r40before");

    static void Check40(bool pass, string reason)
    {
        if (!pass) throw new InvalidOperationException("R40 " + reason);
    }

    IEnumerator Round40()
    {
        string fixture = GMMapUi.Argument("-mapr40case");
        var map = GM.I.campaign;
        Check40(map.mapSeed == 10 && !GMMapFake.Requested, "expected the seed 10 campaign and real map publisher");
        yield return ResetMap();
        if (fixture == "loss") yield return Loss40();
        else if (fixture == "cards") yield return Cards40();
        else
        {
            bool later = fixture == "vault";
            Check40(later || fixture == "early" || fixture == "alternate", "unknown case " + fixture);
            yield return InputAt("tag/cold_harrow", click: true);
            ExitPointer();
            ui.Sync();
            var p = ui.Selected;
            Check40(p?.id == "cold_harrow" && p.attackable && map.taken == (later ? 4 : 0), "unexpected card or battle");
            Check40(ui.hits.ContainsKey("card-levels") == Before40, "unexpected level row on the card");
            var card = (RectTransform)ui.PanelLayer.Find("Province card");
            bool estimate = card.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text?.Contains("picks here") == true);
            Check40(estimate == Before40 && ui.hits["level"].tip().title == "Level " + GameState.Level, "card estimate or hero level");
            Log($"R40 state {fixture} | battle={map.taken + 1} province={p.id} seed={map.mapSeed} vault={p.lootEnd} domains={GameState.BattleDomainPool.Count}");
            if (fixture == "alternate")
            {
                var caption = ui.hits["ledger"].GetComponentsInChildren<TMP_Text>();
                Check40(caption.Any(t => t.text.Contains("(Tab)")) == Before40, "ledger shortcut");
                if (!Before40) FitPage40();
                yield return Capture("alternate_card", card);
            }
            else
            {
                // Compare the site of the deleted row. If pagination splits the loot block and
                // battle heading, the vault and Domains captures below show those pages in full.
                yield return Page40(Before40 ? "card-levels" : "card-battle");
                if (!Before40) { CheckCardGap40(); FitPage40(); }
                yield return Capture(later ? "battle_5_details" : "battle_1");
                if (later)
                {
                    Check40(p.lootEnd == "vault" && GameState.BattleDomainPool.Count == 4, "expected vault and all four Domain choices");
                    var vault = ui.hits.First(h => h.Key.StartsWith("card-loot/") &&
                        h.Value.tip().body.IndexOf("vault", StringComparison.OrdinalIgnoreCase) >= 0);
                    yield return Page40(vault.Key);
                    yield return Capture("battle_5_vault");
                    yield return Page40("toggle/" + GameState.BattleDomainPool[0]);
                    Check40(GameState.BattleDomainPool.All(d => ui.hits["toggle/" + d].isActiveAndEnabled), "hidden Domain choice");
                    if (!Before40) FitPage40();
                    yield return Capture("battle_5_domains");
                }
                else
                {
                    yield return ResetMap();
                    yield return Tip40("level", "footer");
                    yield return ResetMap();
                    yield return Tip40("level", "controller_footer", controller: true);
                }
            }
        }
        Log($"R40 PASS {(Before40 ? "before" : "after")} {fixture} {GMMapUi.Option} {Screen.width}x{Screen.height}");
    }

    IEnumerator Page40(string id)
    {
        // Resolve the target again after each click. A page turn rebuilds the controls.
        while (!ui.hits[id].isActiveAndEnabled && ui.hits.TryGetValue("battle/Previous", out var prev) && prev.IsInteractable())
        {
            yield return InputAt(prev.id, click: true);
            ExitPointer(); ui.Sync();
        }
        yield return ShowRow(id);
        ExitPointer();
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        ui.RemoveTip();
        Canvas.ForceUpdateCanvases();
    }

    void CheckCardGap40()
    {
        var rows = ui.pageRows.Where(r => r.viewport.name == "Battle details").Select(r => r.row).ToList();
        int i = rows.FindIndex(row => row.name == "The fight");
        Check40(i > 0, "missing battle heading");
        var heading = rows[i];
        if (rows[i - 1].gameObject.activeSelf)
        {
            float gap = ui.MapRect(heading).yMin - ui.MapRect(rows[i - 1]).yMax;
            Check40(gap >= 0 && gap <= 4, $"battle heading gap {gap:F1}");
        }
        else Check40(Mathf.Abs(ui.MapRect(heading).yMin - ui.MapRect(ui.pageRows.First(r => r.row == heading).viewport).yMin) < 1,
            "empty row before the first heading on the page");
    }

    IEnumerator Loss40()
    {
        var map = GM.I.campaign;
        var lost = map.Find("cold_harrow");
        var marked = map.Find("graven_hollow");
        Check40(lost != null && map.Attackable(lost) && marked != null && marked.skulls == 0, "unexpected loss fixture");
        var screen = GetComponent<GMUIRoot>().map;
        for (int n = 1; n <= 2; n++)
        {
            yield return ResetMap();
            Log(map.LoseProvince(lost));
            Check40(map.skullGains.Contains(marked.id) && marked.skulls == n, "loss did not reinforce its neighbour");
            Log($"R40 state loss | seed={map.mapSeed} lost={lost.id} marked={marked.id} skulls={marked.skulls}");
            GameState.Provinces = map.Views();
            GM.I.PublishMap();
            screen.Refresh();
            Check40(screen.DefeatClose && screen.DefeatMessage.text.Contains(marked.name), "missing staged loss report");
            yield return new WaitForSecondsRealtime(2.8f);
            if (n == 2)
            {
#if GM_DEBUG
                Check40(screen.DefeatClearOfHud(), "defeat report overlaps map HUD");
#endif
                yield return Capture("loss_report", screen.DefeatMessage.rectTransform);
            }
            screen.DefeatClose.onClick.Invoke();
            yield return ResetMap();
            if (MapPan.I) MapPan.I.CentreOn(marked.mapPos);
            yield return null;
            Check40(ui.hits.Keys.Count(k => k.StartsWith("skull/" + marked.id + "/")) == n, "wrong number of skull tokens");
            yield return Tip40("skull/" + marked.id + "/" + (n - 1), n == 1 ? "one_skull" : "two_skulls");
            if (n == 2) yield return Tip40("tag/" + marked.id, "loss_tag");
            yield return InputAt("tag/" + marked.id, click: true);
            ExitPointer(); ui.Sync();
            yield return Page40("card-skulls");
            if (!Before40)
            {
                CheckSkullCard40(marked, n);
                FitPage40();
            }
            yield return Capture(n == 1 ? "one_loss_card" : "loss_card");
            if (n == 2)
            {
                yield return InputAt("key", click: true);
                ExitPointer(); ui.Sync();
                yield return Tip40("key/Loss skull", "selected_loss_key");
            }
        }
        yield return ResetMap();
        yield return InputAt("key", click: true);
        ExitPointer(); ui.Sync();
        yield return Tip40("key/Loss skull", "loss_key");
        if (!Before40) yield return CheckOtherSkullCards40(marked.battle);
    }

    // The photographed province gets its skulls from two campaign losses. Exercise the
    // other battle types on their own real province cards in the same isolated player.
    IEnumerator CheckOtherSkullCards40(string photographedBattle)
    {
        yield return ResetMap();
        var map = GM.I.campaign;
        foreach (string battle in new[] { "March", "Arena", "Hold" })
        {
            if (battle == photographedBattle) continue;
            var site = map.provinces.FirstOrDefault(p => !p.held && p.battle == battle);
            Check40(site != null, "no " + battle + " province in the loss fixture");
            int original = site.skulls;
            try
            {
                for (int n = 1; n <= 2; n++)
                {
                    site.skulls = n;
                    GameState.Provinces = map.Views();
                    GameRequests.SelectProvince(site.id);
                    ui.Sync();
                    yield return Page40("card-skulls");
                    CheckSkullCard40(site, n);
                }
            }
            finally
            {
                site.skulls = original;
                GameState.Provinces = map.Views();
                ui.Sync();
            }
        }
    }

    // Independent expectations for BattleRules and BattleArena. Read the timing constants
    // from Core, so the test checks the map formatter against the applicable battle rule.
    static (string captain, string elites) SkullTimes40(string battle)
    {
        string captain = "at " + GMUIStyle.Clock(Progression.SkullCaptainAt);
        string elites = "at " + GMUIStyle.Clock(Progression.SkullElitesAt);
        return battle switch
        {
            "Hold" => (captain, elites),
            "March" => (captain + " or when the first gate opens, whichever comes first", elites),
            "Arena" => ($"in wave {Progression.CaptainWave}", $"in wave {Progression.EliteWave}"),
            _ => throw new InvalidOperationException("Unexpected loss fixture battle: " + battle)
        };
    }

    static string ExpectedSkullRow40(Campaign.Province site, int n)
    {
        var (captainAt, elitesAt) = SkullTimes40(site.battle);
        string captain = site.faction?.Contains("Cinder") == true ? EnemyKind.CinderCaptain.name : EnemyKind.Captain.name;
        return (n == 1 ? "Loss skull: " : "2 loss skulls: ") + $"one more {captain} {captainAt}" +
            (n == 1 ? "." : $" and {Progression.SkullEliteCount} more elites {elitesAt}.");
    }

    void CheckSkullCard40(Campaign.Province site, int n)
    {
        Check40(ui.Selected?.id == site.id && ui.Selected.battle == site.battle && site.skulls == n, "wrong skull card or count");
        var row = (RectTransform)ui.hits["card-skulls"].transform;
        var label = row.GetComponentInChildren<TMP_Text>();
        string expected = ExpectedSkullRow40(site, n);
        Check40(label && label.text == expected, $"{site.name} ({site.battle}) expected [{expected}], rendered [{label?.text}]");
        label.ForceMeshUpdate();
        var info = label.textInfo;
        bool finalPeriod = info.characterInfo.Take(info.characterCount)
            .Any(c => c.index == expected.Length - 1 && c.character == '.' && c.isVisible);
        Fit40($"card-skulls {site.battle} skulls={n} lines={info.lineCount}", finalPeriod && InFrame40(label, row));
    }

    IEnumerator Tip40(string id, string file, bool controller = false)
    {
        yield return InputAt(id, controller: controller);
        var expected = ui.hits[id].tip();
        yield return Until(() => ui.TipPanel && ui.TipPanel.GetComponentsInChildren<TMP_Text>().Any(t => t.text == expected.body), id + " hover");
        var labels = ui.TipPanel.GetComponentsInChildren<TMP_Text>();
        var title = labels.First(t => t.text == expected.title);
        title.ForceMeshUpdate();
        bool skull = id.StartsWith("skull/");
        Check40(!ui.MapRect(ui.TipPanel).Overlaps(ui.MapRect((RectTransform)ui.hits[id].transform)) &&
            ui.hits[id].isActiveAndEnabled, "tooltip covers " + id);
        if (skull || id == "key/Loss skull")
        {
            Check40(title.textInfo.lineCount == 1 && !MissingText(title), "skull title clipped or wrapped");
            Log($"R40 title {file} | lines={title.textInfo.lineCount} width={title.preferredWidth:F1}/{title.rectTransform.rect.width:F1} text={title.text}");
            if (!Before40) Check40(title.text == "Reinforced after your loss", "unexpected skull title");
        }
        if (!Before40 && (skull || file == "loss_tag" || file == "selected_loss_key"))
        {
            var marked = GM.I.campaign.Find("graven_hollow");
            bool two = marked.skulls == 2;
            var (captainAt, elitesAt) = SkullTimes40(marked.battle);
            foreach (var fragment in new[] { "Cold Harrow", two ? "two skulls" : "one skull",
                $"Bone Captain joins the next battle {captainAt}.", "Take this province" })
                Check40(expected.body.Contains(fragment), "missing " + fragment + " on " + id);
            Check40(expected.body.Contains("two more elites", StringComparison.OrdinalIgnoreCase) == two &&
                expected.body.Contains(elitesAt) == two, "incorrect elite reinforcement");
        }
        Check40(labels.Any(t => t.text == (controller ? "Close" : "Esc  Close")), "missing Close hint");
        Check40(labels.Any(t => t.text == (controller ? "LB / RB  Domains" : "Next group")) == Before40, "navigation hint");
        var action = labels.First(t => t.text == (id.StartsWith("risk/") ? "Toggle" : ui.hits[id].action == null ? "Pin" : "Open"));
        if (!Before40)
        {
            Check40(!labels.Any(MissingText), "clipped tooltip text on " + id);
            var close = labels.First(t => t.text == (controller ? "Close" : "Esc  Close"));
            float gap = ui.MapRect(close.rectTransform).xMin - ui.MapRect(action.rectTransform).xMax - (controller ? 28 : 0);
            Check40(gap > 0 && gap <= 13, $"unexpected gap between footer controls on {id}: {gap:F1}");
        }
        yield return Capture(file, ui.TipPanel);
        ExitPointer();
    }
}
