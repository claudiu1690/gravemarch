using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// Gravemarch UI (round 22): player-side screenshots of the UI in the real game, alongside Core's autopilot (-autotest).
/// Only with -uishots <dir>. Never changes the game, except under -uiarmoury, where it puts two test pieces in the stash
/// (the autotest does not save gear) and holds the autopilot's first attack until the Armoury check is done.
///   Gravemarch.exe -autotest <dir> -battles 1 -uishots <dir>                level-ups 1, 5, 10, 15, the first altar and guard choice
///   Gravemarch.exe -autotest <dir> -battles 1 -uishots <dir> -uiarmoury    the Armoury's live hero, before and after equipping
/// Every level-up also logs the cards' positions to <dir>/ui_levelups.txt (the round 22 "cards sink each level" check).
public class GMUITestShots : MonoBehaviour
{
    string dir;
    readonly StringBuilder log = new StringBuilder();
    int levelUps; bool altarShot, guardShot;
    FlowState last = (FlowState)(-1);

    public static void Ensure(GMUIRoot root)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-uishots");
        if (i < 0 || root.GetComponent<GMUITestShots>()) return;
        var t = root.gameObject.AddComponent<GMUITestShots>();
        t.dir = i + 1 < a.Length ? a[i + 1] : "uishots";
        Directory.CreateDirectory(t.dir);
        if (a.Contains("-uiarmoury")) t.StartCoroutine(t.Armoury(root));
        if (a.Contains("-uiicons")) t.StartCoroutine(t.IconSurvey());
        if (a.Contains("-uicards")) t.StartCoroutine(t.CardSurvey());
        if (a.Contains("-uir30")) t.StartCoroutine(t.KeepHud());
        if (a.Contains("-uirounds")) t.StartCoroutine(t.Rounds());
        if (a.Contains("-uir31")) { t.StartCoroutine(t.DomainToggle()); GameEvents.LevelUpOffered += t.OnOffer27; }
        if (a.Contains("-uir31") || a.Contains("-uisigil")) GameEvents.Banner += t.OnBanner31;
        if (a.Contains("-uir27")) { t.StartCoroutine(t.DomainCards()); t.StartCoroutine(t.RegentHud()); GameEvents.Banner += t.OnBanner27; GameEvents.PlaceEvent += t.OnPlace27; GameEvents.LevelUpOffered += t.OnOffer27; }
        if (a.Contains("-uiarena")) { t.arena = true; t.StartCoroutine(t.ArenaCards()); t.StartCoroutine(t.ArenaHud()); }
        if (a.Contains("-uimarch")) { t.StartCoroutine(t.MarchCards(root)); t.StartCoroutine(t.MarchRoad()); GameEvents.Banner += t.OnBanner; }
    }

    void Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png")); Log("shot " + name); }
    void Log(string s) { log.AppendLine($"[{Time.realtimeSinceStartup:0.0}] {s}"); File.WriteAllText(Path.Combine(dir, "ui_levelups.txt"), log.ToString()); }

    void Update()
    {
        if (GameState.Flow == last) return;
        last = GameState.Flow;
        if (last == FlowState.LevelUp) StartCoroutine(LevelUp());
    }

    /// The cards have landed 0.6 s in; Core's autopilot picks at 0.7 s.
    IEnumerator LevelUp()
    {
        levelUps++;
        string kind = GameState.ChoiceKind ?? "";
        int n = levelUps;
        yield return new WaitForSecondsRealtime(0.62f);
        var lu = GMUIRoot.Instance ? GMUIRoot.Instance.levelUp : null;
        if (lu)
        {
            var ys = lu.cards.Where(c => c && c.gameObject.activeSelf).Select(c => { var rt = (RectTransform)c.transform; return $"x {rt.anchoredPosition.x:0} y {rt.anchoredPosition.y:0}"; });
            var screen = lu.cards.Where(c => c && c.gameObject.activeSelf).Select(c =>
            {
                var corners = new Vector3[4]; ((RectTransform)c.transform).GetWorldCorners(corners);
                return $"bottom {corners[0].y:0} px, top {corners[1].y:0} px";
            });
            Log($"card screen {n} (level {GameState.Level}, {(kind == "" ? "level-up" : kind)}): {string.Join("; ", ys)} | on screen {string.Join("; ", screen)} (screen {Screen.width}x{Screen.height})");
        }
        // round 26 (-uiarena): every Wager picker, and the banked pickers while more wait
        if (arena && kind == "wager") { Shot($"arena_wager_after_wave{GMArena.Wave:00}"); yield break; }
        if (arena && kind == "" && GMArena.IsArena && GMArena.QueuedPicks > 0 && queuedShots < 6) { queuedShots++; Shot($"arena_break_w{GMArena.Wave:00}_L{GameState.Level}_{GMArena.MoreCards(GMArena.QueuedPicks).Replace(' ', '_')}"); yield break; }
        if (arena && kind == "" && GMArena.IsArena && queuedShots < 6 && lastPickShots < 2) { lastPickShots++; Shot($"arena_break_w{GMArena.Wave:00}_L{GameState.Level}_last_card"); yield break; }
        if (kind == "altar" && !altarShot) { altarShot = true; Shot($"levelup_choice_altar_L{GameState.Level}"); }
        else if (kind == "guard" && !guardShot) { guardShot = true; Shot($"levelup_choice_guard_L{GameState.Level}"); }
        else if (kind == "" && (n == 1 || n == 5 || n == 10 || n == 15 || n == 20)) Shot($"levelup_{n:00}_L{GameState.Level}");
    }

    // ------------------------------------------------------------------ round 31 (-uir31): the Domain toggle and the Sigil choice

    /// On the province the autopilot attacks (it must show the row): 3 on (as it opens), a click on an off chip with three
    /// on (the "at most" line), then switch off until 1 and 0 are on, then switch on the first two of the pool and attack:
    /// the battle's offers are logged against the two (OnOffer27). Clicks go through GMMapScreen.ToggleDomain, the chips'
    /// own handler.
    IEnumerator DomainToggle()
    {
        while (GameState.Flow != FlowState.ConquestMap) yield return null;
        var attack = GameRequests.AttackProvince; string held = null;
        GameRequests.AttackProvince = id => held = id;
        float until = Time.realtimeSinceStartup + 30f;
        while (held == null && Time.realtimeSinceStartup < until) yield return null;
        var map = GMUIRoot.Instance ? GMUIRoot.Instance.GetComponentInChildren<GMMapScreen>(true) : null;
        if (held != null) { GameRequests.SelectProvince?.Invoke(held); yield return new WaitForSecondsRealtime(0.8f); }
        var pool = GameState.BattleDomainPool ?? new List<Domain>();
        string Chosen() => "[" + string.Join(", ", GameState.BattleDomains ?? new List<Domain>()) + "]";
        Log($"r31 toggle on {held}: pool [{string.Join(", ", pool)}] chosen {Chosen()}");
        if (map && pool.Count >= 4)
        {
            IEnumerator Click(Domain d) { int i = GameState.BattleDomainPool.IndexOf(d); map.ToggleDomain(i); yield return new WaitForSecondsRealtime(0.6f); Log($"click {d}: {GMMapScreen.LastDomainClick}; chosen {Chosen()}; attack '{map.attackLabel?.text}' interactable {map.attack?.interactable}; warn '{(map.domainWarn && map.domainWarn.gameObject.activeSelf ? map.domainWarn.text : "")}'"); }
            // 3 on as the card opens (switch on the first free ones if fewer)
            foreach (var d in pool.ToList()) if (GameState.BattleDomains.Count < 3 && !GameState.BattleDomains.Contains(d)) yield return Click(d);
            Shot("domains_3_on_" + held); yield return new WaitForSecondsRealtime(0.5f);
            var off = pool.First(d => !GameState.BattleDomains.Contains(d));
            yield return Click(off);
            Shot("domains_at_most_" + held); yield return new WaitForSecondsRealtime(0.5f);
            while (GameState.BattleDomains.Count > 1) yield return Click(GameState.BattleDomains[0]);
            Shot("domains_1_on_" + held); yield return new WaitForSecondsRealtime(0.5f);
            yield return Click(GameState.BattleDomains[0]);
            Shot("domains_0_on_" + held); yield return new WaitForSecondsRealtime(0.5f);
            // the battle's set: the first two of the pool
            yield return Click(pool[0]); yield return Click(pool[1]);
            Shot("domains_2_on_before_attack_" + held); yield return new WaitForSecondsRealtime(0.5f);
            Log($"attack with {Chosen()}; hand options [{string.Join(", ", (GameState.HandOptions ?? new List<SkillView>()).Select(o => o.name + " " + o.domain))}]");
        }
        else Log("r31: no Domain row on this province (pool under 4)");
        GameRequests.AttackProvince = attack;
        if (held != null) attack?.Invoke(held);
    }

    /// The Lord falls: with Core A's data, wait for its panel; without it, open the panel as a stand-in over the real
    /// kill (offer: the Lord's Sigil by the province's Domain; carried: another). Shoot it, then press Keep.
    void OnBanner31(string a, string b)
    {
        if (a == null || !a.Contains("THE LORD IS FALLEN")) return;
        Log($"r31 banner '{a}' / '{b}'");
        StartCoroutine(SigilPanel());
    }
    IEnumerator SigilPanel()
    {
        bool core = GMSigilChoice.CoreDataPresent;
        if (!core)
        {
            var dom = GameState.Provinces?.FirstOrDefault(p => p.id == GameState.SelectedProvinceId)?.pointsA ?? Domain.Frost;
            GMSigilChoice.TestOffer = Gravemarch.Core.Battle.SigilId(dom);
            GMSigilChoice.TestCurrent = !string.IsNullOrEmpty(GameState.CarriedSigilId) && GameState.CarriedSigilId != GMSigilChoice.TestOffer ? GameState.CarriedSigilId : GMSigilChoice.TestOffer == "bone" ? "frost" : "bone";
            GMSigilChoice.TestOpen = true;
            Log($"r31 Sigil panel: Core A's fields are not in; stand-in open (offer {GMSigilChoice.TestOffer}, carried {GMSigilChoice.TestCurrent})");
        }
        float until = Time.realtimeSinceStartup + 25f;
        while (!GMSigilChoice.IsOpen && Time.realtimeSinceStartup < until) yield return null;
        if (!GMSigilChoice.IsOpen) { Log("r31 Sigil panel did not open (no different Sigil carried?)"); yield break; }
        yield return new WaitForSecondsRealtime(0.6f);
        var sc = GMUIRoot.Instance ? GMUIRoot.Instance.sigilChoice : null;
        Log($"r31 Sigil panel: '{sc?.offerName?.text}' vs '{sc?.currentName?.text}'; buttons '{sc?.takeLabel?.text}' / '{sc?.keepLabel?.text}'; time scale {Time.timeScale}; flow {GameState.Flow}");
        Shot("sigil_choice_" + (core ? "core" : "standin"));
        yield return new WaitForSecondsRealtime(1.5f);
        if (sc && sc.keep) sc.keep.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.6f);
        Log($"r31 pressed Keep: {GMSigilChoice.LastResolve}; open {GMSigilChoice.IsOpen}; carried {GameState.CarriedSigilId}");
    }

    /// Round 31 (-uirounds): The Rounds' texts and markers in a Hold. With Core A's Grounds in the game, every GroundLit
    /// line is logged and shot as it comes, and the markers at 0:20, 1:30 and 3:00. Without them, a stand-in over the real
    /// battle: a main shrine 31 m behind the hero (at the edge) and a small captain marker ahead (on screen), every line once,
    /// "Lit ground: +25% XP", and "Grounds 6 / 7" on the end screen.
    IEnumerator Rounds()
    {
        while (GameState.Flow != FlowState.ConquestMap) yield return null;
        yield return new WaitForSecondsRealtime(1f);
        var sel = GameState.Provinces?.FirstOrDefault(p => p.id == GameState.SelectedProvinceId);
        Shot("rounds_card_" + (sel?.id ?? "none"));
        Log($"r31 rounds card: {(GMUIRoot.Instance?.map?.hintLabel?.text ?? "")}");
        // round 32: with Core's data, listen before the battle starts (shrine 1 and the opening fire at 0:00)
        if (GMGrounds.ContractPresent)
        {
            var f = typeof(GameEvents).GetField("GroundLit");
            var seen = new HashSet<string>();
            System.Action<string, string> on = (k, tx) => { Log($"GroundLit {k}: '{tx}' at {GameState.RunTime:0} s; shown '{GMGrounds.LastLine}'"); if (k != "opening" && seen.Add(k)) StartCoroutine(ShotLater("rounds_line_" + k)); else StartCoroutine(LogLater(k)); };
            if (f != null && f.FieldType == typeof(System.Action<string, string>)) f.SetValue(null, System.Delegate.Combine(f.GetValue(null) as System.Delegate, on));
            GameEvents.Banner += (t1, t2) => Log($"banner '{t1}' / '{t2}' at {GameState.RunTime:0.0} s");
        }
        while (GameState.Flow != FlowState.Battle) yield return null;
        if (!GMGrounds.ContractPresent) GMGrounds.TestTotal = 7;   // stand-in: Rounds on, so the opening line shows
        yield return new WaitForSecondsRealtime(GMGrounds.ContractPresent ? 1.5f : 5.4f);   // real: Core's opening banner is up; stand-in: after it
        Log($"r31 rounds: contract {(GMGrounds.ContractPresent ? "in" : "not in")}; opening '{GMGrounds.LastLine}'");
        Shot("rounds_opening_line");
        if (GMGrounds.ContractPresent)
        {
            // the opening banner (Core's), then the markers through the battle, the gate at 5:30 and open at 5:50
            Log($"rounds opening banner shot at {GameState.RunTime:0.0} s");
            foreach (var at in new[] { 20f, 65f, 90f, 150f, 180f, 240f, 280f, 335f, 352f })
            {
                while (GameState.Flow != FlowState.Result && GameState.Flow != FlowState.ConquestMap && GameState.RunTime < at) yield return null;
                if (GameState.Flow != FlowState.Battle) continue;
                var placeMarks = (GameState.Places ?? new List<PlaceView>()).Where(p => p != null && p.edge && p.kind != "urn").Select(p => p.kind + " " + p.state);
                Log($"rounds markers at {at:0} s: {string.Join("; ", GMGrounds.Lit().Select(g => GMGrounds.MarkerText(g) + (g.main ? " (main)" : "")))}; near {GMGrounds.NearLit}; {GMGrounds.Done}/{GMGrounds.Total}; places with edge (hidden under Rounds): [{string.Join(", ", placeMarks)}]");
                Shot($"rounds_markers_{at:000}s");
            }
        }
        else
        {
            float t0 = Time.realtimeSinceStartup;   // after the opening camera move (about 12 s of play)
            while (GameState.RunTime < 14f && Time.realtimeSinceStartup - t0 < 40f) yield return null;
            var h = Gravemarch.Core.Hero.I; var cam = Camera.main;
            if (h && cam)
            {
                var fwd = cam.transform.forward; fwd.y = 0; fwd.Normalize();
                var right = cam.transform.right; right.y = 0; right.Normalize();
                Vector3 hp = h.transform.position;
                Vector3 mainPos = hp - fwd * 26f + right * 16.5f, smallPos = hp + fwd * 9f - right * 6f;
                GMGrounds.TestGrounds = new List<GMGrounds.Ground>
                {
                    new GMGrounds.Ground { kind = "shrine", state = "lit", main = true, pos = mainPos, metres = Vector3.Distance(hp, mainPos) },
                    new GMGrounds.Ground { kind = "captain", state = "lit", main = false, pos = smallPos, metres = Vector3.Distance(hp, smallPos) },
                };
                GMGrounds.TestTotal = 7; GMGrounds.TestDone = 0;
                yield return new WaitForSecondsRealtime(1.0f);
                Log($"rounds stand-in markers: {string.Join("; ", GMGrounds.Lit().Select(g => GMGrounds.MarkerText(g) + (g.main ? " (main)" : "")))}");
                Shot("rounds_markers_main_edge_small_onscreen");
                yield return new WaitForSecondsRealtime(1.2f);
                // the main one on screen too
                var g0 = GMGrounds.TestGrounds[0]; g0.pos = hp + fwd * 14f + right * 4f; g0.metres = Vector3.Distance(hp, g0.pos); GMGrounds.TestGrounds[0] = g0;
                yield return new WaitForSecondsRealtime(1.0f);
                Shot("rounds_markers_main_onscreen"); yield return new WaitForSecondsRealtime(1.2f);
            }
            GMGrounds.TestNear = true; yield return new WaitForSecondsRealtime(1.0f); Shot("rounds_lit_ground_xp"); yield return new WaitForSecondsRealtime(1.2f);
            foreach (var k in new[] { "shrine1", "captain", "reliquary", "warden", "altar", "shrine2", "shrine_extra", "gate", "gate_open", "captain_ignored", "warden_ignored", "elites_ignored", "shrine_failed" })
            {
                GMGrounds.Instance?.OnGroundLit(k, "");
                yield return new WaitForSecondsRealtime(0.8f);
                Log($"rounds line {k}: '{GMGrounds.LastLine}'");
                Shot("rounds_line_" + k);
                yield return new WaitForSecondsRealtime(1.2f);
            }
            GMGrounds.TestGrounds = null; GMGrounds.TestNear = false; GMGrounds.TestDone = 6;
        }
        while (GameState.Flow != FlowState.Result) yield return null;
        yield return null;
        // the autotest leaves the result within about 2 s: jump the screen's reveal to its end (time 4 s) and shoot at once
        GMUIRoot.Instance?.result?.Evaluate(4f);
        yield return new WaitForEndOfFrame();
        Log($"rounds end screen: '{GMUIRoot.Instance?.result?.fieldLabel?.text}'");
        Shot("rounds_end_screen");
    }
    IEnumerator ShotLater(string n) { yield return new WaitForSecondsRealtime(0.7f); Log($"{n}: on screen '{(GMGrounds.Instance && GMGrounds.Instance.lineLabel && GMGrounds.Instance.linePlate && GMGrounds.Instance.linePlate.gameObject.activeInHierarchy ? GMGrounds.Instance.lineLabel.text : "(no line)")}'"); Shot(n); }
    IEnumerator LogLater(string k) { yield return new WaitForSecondsRealtime(0.7f); Log($"{k} again: on screen '{(GMGrounds.Instance && GMGrounds.Instance.lineLabel ? GMGrounds.Instance.lineLabel.text : "")}'"); }

    // ------------------------------------------------------------------ round 30 (-uicards): the province card fits

    /// At every conquest-map visit: select every province not held, measure the card and the Attack button on screen,
    /// and shoot the tallest card of each type (March, Hold, Arena, Lord, Treasure, the Pale Keep).
    IEnumerator CardSurvey()
    {
        int visit = 0;
        while (true)
        {
            while (GameState.Flow != FlowState.ConquestMap) yield return null;
            visit++;
            var attack = GameRequests.AttackProvince; string held = null;
            GameRequests.AttackProvince = id => held = id;
            yield return new WaitForSecondsRealtime(1.5f);
            var map = GMUIRoot.Instance ? GMUIRoot.Instance.GetComponentInChildren<GMMapScreen>(true) : null;
            string keep = GameState.SelectedProvinceId;
            var best = new Dictionary<string, (string id, float h)>();
            if (map)
                foreach (var p in GameState.Provinces.Where(q => !q.held).ToList())
                {
                    GameRequests.SelectProvince?.Invoke(p.id); yield return new WaitForSecondsRealtime(0.3f);
                    string type = p.battle == "Arena" ? "Arena" : p.kind == "Boss" ? "PaleKeep" : p.battle == "March" ? "March" : p.kind == "Lord" ? "Lord" : p.kind == "Treasure" ? "Treasure" : "Hold";
                    var (h, line) = CardLine(map);
                    Log($"visit {visit} {Screen.width}x{Screen.height} card {p.name} [{type}{(p.attackable ? ", open" : "")}]: {line}");
                    if (!best.TryGetValue(type, out var b) || h > b.h) best[type] = (p.id, h);
                }
            foreach (var kv in best)
            {
                GameRequests.SelectProvince?.Invoke(kv.Value.id); yield return new WaitForSecondsRealtime(0.5f);
                var (_, line) = CardLine(map);
                Log($"visit {visit} tallest {kv.Key}: {kv.Value.id} {line}");
                Shot($"card_{Screen.width}x{Screen.height}_v{visit}_{kv.Key}_{kv.Value.id}");
                yield return new WaitForSecondsRealtime(0.3f);
            }
            if (!string.IsNullOrEmpty(keep)) GameRequests.SelectProvince?.Invoke(keep);
            yield return new WaitForSecondsRealtime(0.4f);
            GameRequests.AttackProvince = attack;
            float until = Time.realtimeSinceStartup + 20f;
            while (held == null && Time.realtimeSinceStartup < until) yield return null;
            if (held != null) attack?.Invoke(held);
            while (GameState.Flow == FlowState.ConquestMap) yield return null;
        }
    }

    /// Round 30: the Pale Keep: 0:20 (no bearer, the timer), bearer 1 (bar and marker, on and off screen), a duel,
    /// the next-bearer timer, Hexed, the final fight. A line each second of what the HUD shows.
    IEnumerator KeepHud()
    {
        while (GameState.Flow != FlowState.Battle) yield return null;
        bool t20 = false, b1 = false, b1off = false, hex = false, duel = false, gap = false, fin = false; float nextLog = 0f;
        while (GameState.Flow == FlowState.Battle || GameState.Flow == FlowState.LevelUp || GameState.Flow == FlowState.Paused)
        {
            if (GameState.Flow == FlowState.Battle)
            {
                float t = GameState.RunTime;
                if (t >= nextLog)
                {
                    nextLog = t + 5f;
                    Log($"keep t {t:0} obj '{GameState.ObjectiveText}' banners {GMArena.RegentBannersBroken}/{GMArena.RegentBanners} next {GMArena.NextBearerIn:0.0} bearer {GMArena.BearerAlive} boss '{GameState.BossName}' {GameState.Boss01:0.00} hexed {GMArena.Hexed} {GMArena.HexedLeft:0.0}");
                }
                if (!t20 && t >= 20f) { t20 = true; Shot("keep_0m20_timer"); }
                if (GMArena.BearerAlive)
                {
                    var cam = Camera.main; var v = cam ? cam.WorldToViewportPoint(GMArena.BearerPos) : Vector3.zero;
                    bool vis = v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1;
                    if (!b1 && vis && GMArena.RegentBannersBroken == 0) { b1 = true; yield return new WaitForSecondsRealtime(0.3f); Shot($"keep_bearer1_onscreen_t{t:000}"); }
                    if (!b1off && !vis) { b1off = true; yield return new WaitForSecondsRealtime(0.3f); Shot($"keep_bearer_offscreen_marker_t{t:000}"); }
                }
                if (!duel && (GameState.BossName ?? "").Contains("Regent") && GameState.ObjectiveText == "SLAY THE PALE REGENT" && GMArena.RegentBannersBroken >= 1 && GMArena.RegentBannersBroken < 3) { duel = true; yield return new WaitForSecondsRealtime(1f); Shot($"keep_duel_t{GameState.RunTime:000}"); }
                if (!gap && GMArena.NextBearerIn > 2f && GMArena.RegentBannersBroken >= 1) { gap = true; Shot($"keep_next_bearer_timer_t{t:000}"); }
                if (!hex && GMArena.Hexed) { hex = true; yield return new WaitForSecondsRealtime(0.2f); Shot($"keep_hexed_t{GameState.RunTime:000}"); }
                if (!fin && GMArena.RegentBannersBroken >= 3) { fin = true; yield return new WaitForSecondsRealtime(4f); Shot($"keep_final_t{GameState.RunTime:000}"); }
            }
            yield return null;
        }
    }

    static (float, string) CardLine(GMMapScreen map)
    {
        var c = new Vector3[4];
        ((RectTransform)map.provincePanel.transform).GetWorldCorners(c);
        float top = c[1].y, bottom = c[0].y;
        string btn = "no button";
        if (map.attack) { var b = new Vector3[4]; ((RectTransform)map.attack.transform).GetWorldCorners(b); btn = $"Attack y {b[0].y:0}..{b[1].y:0} {(b[0].y >= 0 && b[1].y <= Screen.height ? "ON SCREEN" : "OFF SCREEN")}"; }
        return (top - bottom, $"card y {bottom:0}..{top:0} of {Screen.height} ({GMMapScreen.LastCardFit}); {btn}");
    }

    // ------------------------------------------------------------------ round 27 (-uir27): Domains row, the Pale Regent

    /// The province card with the Domain row (and one without), then one swap by clicking a chip, before the first attack.
    IEnumerator DomainCards()
    {
        while (GameState.Flow != FlowState.ConquestMap) yield return null;
        var attack = GameRequests.AttackProvince; string held = null;
        GameRequests.AttackProvince = id => held = id;
        yield return new WaitForSecondsRealtime(1.5f);
        string keep = GameState.SelectedProvinceId;
        bool with = false, without = false;
        foreach (var p in GameState.Provinces.Where(p => !p.held).ToList())
        {
            if (with && without) break;
            GameRequests.SelectProvince?.Invoke(p.id); yield return new WaitForSecondsRealtime(0.8f);
            bool row = GameState.BattleDomainPool != null && GameState.BattleDomainPool.Count >= 4;
            Log($"card {p.name}: pool [{string.Join(", ", GameState.BattleDomainPool ?? new List<Domain>())}] chosen [{string.Join(", ", GameState.BattleDomains ?? new List<Domain>())}]");
            if (row && !with) { with = true; Shot("map_domains_row_" + p.id); }
            else if (!row && !without && p.attackable) { without = true; Shot("map_no_domain_row_" + p.id); }
        }
        // a swap on the card the autopilot will attack: click the first chip not chosen (the oldest pick drops)
        var map = GMUIRoot.Instance ? GMUIRoot.Instance.GetComponentInChildren<GMMapScreen>(true) : null;
        // a swap on the first attackable province with the row (as a player would): click the first chip not chosen
        var rowProv = GameState.Provinces.FirstOrDefault(q => q.attackable && !q.held && q.id == (System.Environment.GetCommandLineArgs().SkipWhile(x => x != "-autotestProvince").Skip(1).FirstOrDefault() ?? ""));
        if (rowProv != null && System.Environment.GetCommandLineArgs().Contains("-uiswap"))
        {
            GameRequests.SelectProvince?.Invoke(rowProv.id); yield return new WaitForSecondsRealtime(0.8f);
            if (map && GameState.BattleDomainPool != null && GameState.BattleDomainPool.Count >= 4)
            {
                int free = GameState.BattleDomainPool.FindIndex(d => !GameState.BattleDomains.Contains(d));
                Shot("map_domains_before_swap_" + rowProv.id);
                yield return new WaitForSecondsRealtime(0.5f);   // the capture is written at the end of the frame: click after it
                if (free >= 0) { map.ToggleDomain(free); yield return new WaitForSecondsRealtime(0.8f); Log($"swap on {rowProv.name}: clicked {GameState.BattleDomainPool[free]}; chosen now [{string.Join(", ", GameState.BattleDomains)}]"); Shot("map_domains_after_swap_" + rowProv.id); }
            }
        }
        if (!string.IsNullOrEmpty(keep)) GameRequests.SelectProvince?.Invoke(keep);
        yield return new WaitForSecondsRealtime(0.8f);
        GameRequests.AttackProvince = attack;
        float until = Time.realtimeSinceStartup + 20f;
        while (held == null && Time.realtimeSinceStartup < until) yield return null;
        if (held != null) attack?.Invoke(held);
    }

    /// Every level-up's cards against the three Domains chosen for the battle.
    void OnOffer27(List<CardView> cards)
    {
        if (cards == null || GameState.BattleDomains == null || GameState.BattleDomains.Count == 0) return;
        var outside = cards.Where(c => c != null && !c.noDomain && !GameState.BattleDomains.Contains(c.domain)).Select(c => c.title + " (" + c.domain + ")").ToList();
        Log($"offer L{GameState.Level}: domains [{string.Join(", ", GameState.BattleDomains)}] cards [{string.Join(", ", cards.Where(c => c != null).Select(c => c.title + " " + (c.noDomain ? "-" : c.domain.ToString())))}]{(outside.Count > 0 ? " OUTSIDE: " + string.Join(", ", outside) : "")}");
    }

    int regentShots;
    IEnumerator RegentHud()
    {
        while (GameState.Flow != FlowState.Battle) yield return null;
        yield return new WaitForSecondsRealtime(2f);
        if (GMArena.RegentBanners <= 0 && !(GameState.BossName ?? "").Contains("Regent")) { Log("not a Regent battle"); yield break; }
        int lastBroken = -1; bool m1 = false;
        while (GameState.Flow == FlowState.Battle || GameState.Flow == FlowState.LevelUp || GameState.Flow == FlowState.Paused)
        {
            if (GameState.Flow == FlowState.Battle)
            {
                int b = GMArena.RegentBannersBroken;
                if (b != lastBroken) { Log($"banners broken {b} of {GMArena.RegentBanners} at {GameState.RunTime:0} s, level {GameState.Level}"); lastBroken = b; yield return new WaitForSecondsRealtime(1f); Shot($"regent_banners_{b}_of_{GMArena.RegentBanners}_t{GameState.RunTime:000}"); }
                if (!m1 && GameState.RunTime >= 60f) { m1 = true; Shot("regent_minute1"); }
            }
            yield return null;
        }
    }

    void OnBanner27(string a, string b)
    {
        string t = ((a ?? "") + " " + (b ?? "")).ToUpperInvariant();
        if (t.Contains("REGENT") && regentShots < 10) { regentShots++; StartCoroutine(BannerShot("regent_banner_" + new string((a ?? "").Where(char.IsLetter).Take(24).ToArray()).ToLowerInvariant())); }
    }

    bool wardedShot;
    IEnumerator WardedShot() { yield return new WaitForSecondsRealtime(0.35f); Shot("regent_warded"); }
    void OnPlace27(string kind, Vector3 pos, string text)
    {
        // after the opening banner (it sits over the dais, and the floating line is drawn under the HUD)
        if (kind == "warded" && !wardedShot && GameState.RunTime > 6f) { wardedShot = true; Log($"warded at {GameState.RunTime:0} s"); StartCoroutine(WardedShot()); }
    }

    // ------------------------------------------------------------------ round 26: Arena (-uiarena)

    bool arena; int queuedShots, lastPickShots;

    /// The province card of an Arena province, before the first attack (held meanwhile).
    IEnumerator ArenaCards()
    {
        while (GameState.Flow != FlowState.ConquestMap) yield return null;
        var attack = GameRequests.AttackProvince; string held = null;
        GameRequests.AttackProvince = id => held = id;
        yield return new WaitForSecondsRealtime(1.5f);
        string keep = GameState.SelectedProvinceId;
        Log("provinces: " + string.Join(", ", GameState.Provinces.Select(p => p.name + " " + p.battle + " " + p.kind + (p.attackable ? " open" : ""))));
        foreach (var p in GameState.Provinces.Where(p => p.battle == "Arena").Take(3))
        {
            GameRequests.SelectProvince?.Invoke(p.id); yield return new WaitForSecondsRealtime(1f);
            Shot("map_card_arena_" + p.id);
        }
        if (!string.IsNullOrEmpty(keep)) GameRequests.SelectProvince?.Invoke(keep);
        yield return new WaitForSecondsRealtime(0.5f);
        GameRequests.AttackProvince = attack;
        float until = Time.realtimeSinceStartup + 20f;
        while (held == null && Time.realtimeSinceStartup < until) yield return null;
        if (held != null) attack?.Invoke(held);
    }

    /// The Arena HUD: wave 1, the first break countdown, the first wager marks, wave 10 and wave 20.
    IEnumerator ArenaHud()
    {
        while (GameState.Flow != FlowState.Battle) yield return null;
        StartCoroutine(ArenaBannerShots());
        yield return new WaitForSecondsRealtime(3f);
        Log($"battle kind {GameState.BattleKind}");
        if (!GMArena.IsArena) yield break;
        Shot($"arena_hud_wave{GMArena.Wave:00}");
        bool breakShot = false, marks = false, w10 = false, w20 = false; int lastWave = GMArena.Wave;
        while (GameState.Flow == FlowState.Battle || GameState.Flow == FlowState.LevelUp || GameState.Flow == FlowState.Paused)
        {
            if (GameState.Flow == FlowState.Battle)
            {
                int w = GMArena.Wave;
                if (w != lastWave) { Log($"wave {w} at {GameState.RunTime:0} s, level {GameState.Level}"); lastWave = w; }
                if (!breakShot && GMArena.Break && GMArena.BreakLeft > 1f) { breakShot = true; Shot($"arena_hud_break_w{w:00}"); }
                if (!marks && GMArena.Wagers.Count > 0 && !GMArena.Break) { marks = true; yield return new WaitForSecondsRealtime(1.5f); Shot($"arena_hud_wager_marks_w{GMArena.Wave:00}"); }
                if (!w10 && w == 10 && !GMArena.Break) { w10 = true; yield return new WaitForSecondsRealtime(2f); Shot("arena_hud_wave10"); }
                if (!w20 && w == 20 && !GMArena.Break) { w20 = true; yield return new WaitForSecondsRealtime(2f); Shot("arena_hud_wave20"); }
            }
            yield return null;
        }
    }

    // round 36 (owner note 6): sample every frame, including during the other shots' real-time waits.
    IEnumerator ArenaBannerShots()
    {
        int firstBreak = -1;
        bool shot3 = false;
        while (GameState.Flow == FlowState.Battle || GameState.Flow == FlowState.LevelUp || GameState.Flow == FlowState.Paused)
        {
            int wave = GMArena.Wave;
            if (firstBreak >= 0 && wave != firstBreak) yield break;
            if (GameState.Flow == FlowState.Battle && GMArena.IsArena && wave > 0 && GMArena.Break)
            {
                firstBreak = wave;
                float left = GMArena.BreakLeft;
                if (left > 0.05f && left < 3.6f && !shot3) { shot3 = true; Shot($"arena_banner_3s_w{wave:00}"); }
                if (left > 0.05f && left < 1.4f) { Shot($"arena_banner_1s_w{wave:00}"); yield break; }
            }
            yield return null;
        }
    }

    // ------------------------------------------------------------------ round 23: March (-uimarch)

    /// The province panel for a March and a Hold, before the autopilot's first attack (held meanwhile).
    IEnumerator MarchCards(GMUIRoot root)
    {
        while (GameState.Flow != FlowState.ConquestMap) yield return null;
        var attack = GameRequests.AttackProvince; string held = null;
        GameRequests.AttackProvince = id => held = id;
        yield return new WaitForSecondsRealtime(1.5f);
        // until Core turns March on for this map, force one open province to March (test only)
        if (!GameState.Provinces.Any(p => p.battle == "March"))
        {
            var f = GameState.Provinces.FirstOrDefault(p => p.attackable && !p.held && p.kind != "Boss");
            if (f != null && Gravemarch.Core.GM.I) { Gravemarch.Core.GM.I.ForceMarch(f.id); Log("forced March on " + f.name); }
        }
        string keep = GameState.SelectedProvinceId;
        var march = GameState.Provinces.FirstOrDefault(p => p.battle == "March" && p.attackable && !p.held) ?? GameState.Provinces.FirstOrDefault(p => p.battle == "March");
        var hold = GameState.Provinces.FirstOrDefault(p => p.battle != "March" && p.attackable && !p.held) ?? GameState.Provinces.FirstOrDefault(p => p.battle != "March" && !p.held);
        Log("provinces: " + string.Join(", ", GameState.Provinces.Select(p => p.name + " " + p.battle + " " + p.kind + (p.attackable ? " open" : ""))));
        if (march != null) { GameRequests.SelectProvince?.Invoke(march.id); yield return new WaitForSecondsRealtime(1f); Shot("map_card_march_" + march.id); }
        if (hold != null) { GameRequests.SelectProvince?.Invoke(hold.id); yield return new WaitForSecondsRealtime(1f); Shot("map_card_hold_" + hold.id); }
        if (!string.IsNullOrEmpty(keep)) GameRequests.SelectProvince?.Invoke(keep);
        yield return new WaitForSecondsRealtime(0.5f);
        GameRequests.AttackProvince = attack;
        float until = Time.realtimeSinceStartup + 20f;
        while (held == null && Time.realtimeSinceStartup < until) yield return null;
        if (held != null) attack?.Invoke(held);
    }

    /// The road bar at the start, just after the first wall opens, and at the site.
    IEnumerator MarchRoad()
    {
        while (GameState.Flow != FlowState.Battle) yield return null;
        yield return new WaitForSecondsRealtime(3f);
        Log($"battle kind {GameState.BattleKind}");
        if (GameState.BattleKind != "March") yield break;
        Shot("road_1_start");
        bool wall = false, site = false;
        while (GameState.Flow == FlowState.Battle || GameState.Flow == FlowState.LevelUp || GameState.Flow == FlowState.Paused)
        {
            if (GameState.Flow == FlowState.Battle)
            {
                var open = typeof(GameState).GetField("MarchWallsOpen")?.GetValue(null) as System.Collections.IList;
                bool w0 = open != null && open.Count > 0 && open[0] is bool b && b;
                if (!wall && w0) { wall = true; yield return new WaitForSecondsRealtime(4f); Shot("road_2_after_wall1"); }
                if (!site && GameState.Objective01 >= 0.97f) { site = true; yield return new WaitForSecondsRealtime(1.5f); Shot("road_3_site"); }
            }
            yield return null;
        }
    }

    // round 24 (owner note 3): what floats over the field in a battle. Every 12 s: a shot, and a line naming each overlay on screen.
    IEnumerator IconSurvey()
    {
        int n = 0; float next = 6f; float start = -1f;
        while (true)
        {
            if (GameState.Flow == FlowState.Battle)
            {
                if (start < 0f) start = Time.unscaledTime;
                if (Time.unscaledTime - start >= next && n < 30)
                {
                    next += 12f; n++;
                    var sb = new System.Text.StringBuilder();
                    sb.Append($"icons {n:00} kind {GameState.BattleKind} t {GameState.RunTime:0}s road {GameState.Objective01:P0}: ");
                    var om = FindFirstObjectByType<GMObjectiveMarker>();
                    if (om && om.marker && GameState.HasObjectivePoint && om.group && om.group.alpha > 0.01f)
                    {
                        bool edge = om.arrow && om.arrow.gameObject.activeSelf;
                        sb.Append($"objective marker '{(om.captionLabel ? om.captionLabel.text : "?")}' ON FIELD at canvas {om.marker.anchoredPosition} {(edge ? "CLAMPED to safe-box edge (target off screen)" : "over its target")}; ");
                    }
                    else sb.Append(GameState.HasObjectivePoint ? "objective marker not on field" : "no objective point");
                    if (GMObjectiveMarker.SiteOffscreen) sb.Append(" (road-bar flag arrow showing the way)");
                    sb.Append("; ");
                    sb.Append($"rank markers {GameState.RankMarkers.Count}");
                    foreach (var r in GameState.RankMarkers) sb.Append($" [r{r.rank}]");
                    sb.Append($"; places {GameState.Places.Count}");
                    foreach (var p in GameState.Places) sb.Append($" [{p.kind}/{p.state}{(p.edge ? "/edge" : "")} '{p.label}']");
                    Log(sb.ToString());
                    Shot($"icons_{n:00}");
                }
            }
            yield return null;
        }
    }

    int bannerN;
    void OnBanner(string a, string b)
    {
        string t = ((a ?? "") + " " + (b ?? "")).ToLowerInvariant();
        if (t.Contains("gathering behind") || t.Contains("close in")) { StartCoroutine(BannerShot(t.Contains("close in") ? "banner_600_big" : "banner_500_small")); return; }
        // round 23 (lead): every other banner once, to check the readable face across all of them
        string key = string.IsNullOrEmpty(a) ? b : a;
        if (string.IsNullOrEmpty(key) || seenBanners.Count >= 10 || !seenBanners.Add(key)) return;
        var slug = new System.Text.StringBuilder();
        foreach (char c in key.ToLowerInvariant()) slug.Append(char.IsLetterOrDigit(c) ? c : '_');
        StartCoroutine(BannerShot("banner_other_" + slug.ToString().Trim('_')));
    }
    readonly System.Collections.Generic.HashSet<string> seenBanners = new System.Collections.Generic.HashSet<string>();

    IEnumerator BannerShot(string name) { yield return new WaitForSecondsRealtime(0.6f); Shot(name + "_" + (++bannerN)); }

    // ------------------------------------------------------------------ the Armoury check (-uiarmoury)

    IEnumerator Armoury(GMUIRoot root)
    {
        while (GameState.Flow != FlowState.ConquestMap) yield return null;
        // hold the autopilot's attack until the check is done
        var attack = GameRequests.AttackProvince; string held = null;
        GameRequests.AttackProvince = id => held = id;
        yield return new WaitForSecondsRealtime(1.5f);
        // two test pieces in the stash (the autotest never saves gear)
        string helm = Gravemarch.Core.Gear.Add(Gravemarch.Core.Gear.NewPiece("rimewatch_helm", 1, "ui test"), false, "ui test");
        string gs = Gravemarch.Core.Gear.Add(Gravemarch.Core.Gear.NewPiece("executioners_greatsword", 2, "ui test"), false, "ui test");
        GameEvents.GearChanged?.Invoke();
        Log($"test pieces: helm {helm}, greatsword {gs}; stash {GameState.GearStash.Count}");
        root.OpenArmoury(false);
        yield return new WaitForSecondsRealtime(2.5f);
        Shot("armoury_1_open");
        yield return new WaitForSecondsRealtime(1.2f);
        Shot("armoury_1b_open_1s_later");   // the idle moves between these two
        var h = GameState.GearStash.FirstOrDefault(v => v.id == "rimewatch_helm");
        if (h != null) { GameRequests.Equip?.Invoke(h.uid); Log("equip helm " + h.uid); }
        yield return new WaitForSecondsRealtime(2f);
        Shot("armoury_2_helm_on");
        var g = GameState.GearStash.FirstOrDefault(v => v.id == "executioners_greatsword");
        if (g != null) { GameRequests.Equip?.Invoke(g.uid); Log("equip greatsword " + g.uid); }
        yield return new WaitForSecondsRealtime(2.5f);
        Shot("armoury_3_greatsword_on");
        yield return new WaitForSecondsRealtime(1.2f);
        Shot("armoury_3b_greatsword_1s_later");
        Log("worn now: " + string.Join(", ", GameState.GearWorn.Where(v => v.uid != "").Select(v => v.title)));
        yield return new WaitForSecondsRealtime(0.5f);
        root.CloseOverlays();
        GameRequests.AttackProvince = attack;
        float until = Time.realtimeSinceStartup + 20f;
        while (held == null && Time.realtimeSinceStartup < until) yield return null;
        if (held != null) attack?.Invoke(held);
        // in battle: the hero should now hold the greatsword
        while (GameState.Flow != FlowState.Battle) yield return null;
        yield return new WaitForSecondsRealtime(6f);
        Shot("battle_greatsword_in_hand");
    }
}
