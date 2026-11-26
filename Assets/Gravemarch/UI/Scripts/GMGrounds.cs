using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI (round 31, docs/briefs/r31_rounds_spec.md section 5): "The Rounds" in a Hold.
/// - the one-line message (3 s) when a ground lights, the opening line, the ignored and failed lines, word for word;
/// - "Lit ground: +25% XP" beside the XP bar while GameState.NearLitGround;
/// - the data for the edge markers (GMPlaceMarkers draws them) and the end screen's "Grounds 6 / 7".
/// Core A's contract is read by name, so the UI builds before and after it lands:
///   GameState.Grounds (a list; each item has kind, pos, metres, main, state), GroundsDone, GroundsTotal, NearLitGround,
///   GameEvents.GroundLit (Action&lt;string kind, string text&gt;). When Core sends a text, it is shown as sent; an empty
///   text falls back to the spec's line for that kind (Lines below).
public class GMGrounds : MonoBehaviour
{
    public RectTransform linePlate; public TMP_Text lineLabel;
    public GameObject litXp; public TMP_Text litXpLabel;
    public float lineSeconds = 3f;
    public static GMGrounds Instance;
    public static string LastLine = "";

    public struct Ground { public string kind, state; public Vector3 pos; public float metres; public bool main; }

    public float openingDelay = 4.2f;
    float lineUntil = -1f, battleStart = -1f; bool openingShown; FlowState lastFlow = (FlowState)(-1);

    // ---------------------------------------------------------------- the spec's words (section 5)
    public const string OpeningLord = "Hold the field until the Lord comes. Fight at the lit ground.";
    public const string OpeningOther = "Hold the field for six minutes. Fight at the lit ground.";
    public const string CardHold = "Hold: fight at the lit ground. Finish it and the next one lights.";
    public const string LitXp = "Lit ground: +25% XP";

    /// The line for a kind, by the spec. Kinds (agree with Core A): shrine1, captain, reliquary, warden, altar, shrine2,
    /// shrine_extra, gate (5:30), gate_open; captain_ignored, warden_ignored, elites_ignored; shrine_failed.
    public static string Line(string kind)
    {
        bool lord = LordProvince;
        switch ((kind ?? "").ToLowerInvariant())
        {
            case "shrine": case "shrine1": return "A shrine is lit. Kill " + (GameState.ProvinceDepth >= 3 ? 30 : 25) + " inside its ring for a gift.";
            case "captain": return "The captain holds his post. Kill him.";
            case "reliquary": return "The Reliquary is guarded. Kill the elite to open the chest.";
            case "warden": return "The Warden holds the middle of the field. Kill him.";
            case "altar": return "The altar is awake. Stand by it to choose a pact, or leave it.";   // round 33: "by" (the altar is solid)
            case "shrine2": return "The last shrine is lit. Its guards stand on it.";
            case "shrine_extra": case "shrine3": return "One more shrine is lit.";
            case "gate": return lord ? "The gate opens soon. Meet the Lord there." : "The gate opens soon.";
            case "gate_open": return lord ? "The gate is open. The Lord is coming." : "The gate is open. The last of them come through.";
            case "captain_ignored": return "The captain comes for you.";
            case "warden_ignored": return "The Warden comes for you.";
            case "elites_ignored": return "The elites come for you.";
            case "shrine_failed": return "The shrine went dark. Try again.";
            case "opening": return lord ? OpeningLord : OpeningOther;
            default: return "";
        }
    }

    /// The marker's word for a kind: "Shrine", "Captain", "Reliquary", "Warden", "Altar", "The gate".
    public static string Word(string kind)
    {
        var k = (kind ?? "").ToLowerInvariant();
        if (k.StartsWith("shrine")) return "Shrine";
        switch (k) { case "captain": return "Captain"; case "reliquary": return "Reliquary"; case "warden": return "Warden"; case "altar": return "Altar"; case "gate": return "The gate"; }
        return k.Length > 0 ? char.ToUpperInvariant(k[0]) + k.Substring(1) : "";
    }
    public static string MarkerText(Ground g) => Word(g.kind) + ", " + Mathf.RoundToInt(g.metres) + " m";

    static bool LordProvince
    {
        get
        {
            var ps = GameState.Provinces; if (ps == null) return false;
            foreach (var p in ps) if (p != null && p.id == GameState.SelectedProvinceId) return p.kind == "Lord";
            return false;
        }
    }

    // ---------------------------------------------------------------- contract reads (by name)
    static readonly Dictionary<string, FieldInfo> cache = new();
    static FieldInfo F(Type t, string n) { string k = t.Name + "." + n; if (!cache.TryGetValue(k, out var f)) cache[k] = f = t.GetField(n, BindingFlags.Public | BindingFlags.Static); return f; }
    static T Get<T>(string n, T fb) { var v = F(typeof(GameState), n)?.GetValue(null); if (v == null) return fb; try { return (T)Convert.ChangeType(v, typeof(T)); } catch { return fb; } }
    public static bool ContractPresent => F(typeof(GameState), "Grounds") != null;
    /// The card shows the Rounds line once Core A's Grounds are in the game (or under the -uirounds test).
    public static bool RoundsBuilt => ContractPresent || Array.IndexOf(Environment.GetCommandLineArgs(), "-uirounds") >= 0;
    public static int Done => TestDone >= 0 ? TestDone : Get("GroundsDone", 0);
    public static int Total => TestTotal >= 0 ? TestTotal : Get("GroundsTotal", 0);
    public static bool NearLit => TestNear || Get("NearLitGround", false);
    public static bool TestNear; public static int TestDone = -1, TestTotal = -1;
    /// Test only (-uirounds without Core's data): grounds to draw.
    public static List<Ground> TestGrounds;

    static readonly List<Ground> buf = new();
    /// The lit grounds now (state not "done" / "dark" / "unlit"). Rounds are on when GroundsTotal > 0.
    public static List<Ground> Lit()
    {
        buf.Clear();
        if (TestGrounds != null) { foreach (var g in TestGrounds) buf.Add(g); return buf; }
        if (!(F(typeof(GameState), "Grounds")?.GetValue(null) is IEnumerable e)) return buf;
        foreach (var o in e)
        {
            if (o == null) continue;
            var t = o.GetType();
            object M(string n) { var fi = t.GetField(n); if (fi != null) return fi.GetValue(o); var pi = t.GetProperty(n); return pi?.GetValue(o); }
            var g = new Ground
            {
                kind = M("kind") as string ?? "", state = M("state") as string ?? "lit",
                pos = M("pos") is Vector3 v ? v : Vector3.zero,
                metres = M("metres") is float m ? m : M("metres") is int mi ? mi : 0f,
                main = M("main") is bool b && b,
            };
            var st = g.state.ToLowerInvariant();
            if (st == "done" || st == "dark" || st == "unlit" || st == "off") continue;
            buf.Add(g);
        }
        return buf;
    }
    public static bool RoundsOn => TestGrounds != null || Total > 0;

    // ---------------------------------------------------------------- the line
    // Round 32: the hook is static and registered once (GMUIRoot.Init calls Hook), so a ground that lights at 0:00, while the
    // battle HUD is still switching on, is not lost; the line is kept and shown as soon as the HUD is up.
    static bool hooked;
    static string pending = "", pendingKind; static float pendingUntil = -1f;
    public static void Hook()
    {
        if (hooked) return;
        var f = F(typeof(GameEvents), "GroundLit");
        if (f == null || f.FieldType != typeof(Action<string, string>)) return;
        hooked = true;
        Action<string, string> a = OnGroundLitStatic;
        f.SetValue(null, Delegate.Combine(f.GetValue(null) as Delegate, a));
    }
    void OnEnable() { Instance = this; Hook(); if (linePlate) linePlate.anchoredPosition = new Vector2(linePlate.anchoredPosition.x, GMBannerView.LineY); }   // round 33: under the raised banner

    static void OnGroundLitStatic(string kind, string text)
    {
        // Core's opening banner already carries the spec's opening line: not shown twice
        if (kind == "opening" && string.IsNullOrEmpty(text)) { LastLine = "(opening: Core's banner)"; return; }
        SayStatic(string.IsNullOrEmpty(text) ? Line(kind) : text, kind);
    }
    static void SayStatic(string text, string kind = null)
    {
        if (string.IsNullOrEmpty(text)) return;
        LastLine = text; pending = text; pendingKind = kind; pendingUntil = Time.unscaledTime + (Instance ? Instance.lineSeconds : 3f);
    }
    public void OnGroundLit(string kind, string text) { OnGroundLitStatic(kind, text); }
    public void Say(string text) { SayStatic(text); }

    void Update()
    {
        var flow = GameState.Flow;
        if (flow != lastFlow)
        {
            // a new battle: the opening line once Rounds are on in a Hold (Core may also send it as GroundLit "opening")
            if (flow == FlowState.Battle && lastFlow != FlowState.LevelUp && lastFlow != FlowState.Paused) { openingShown = false; lineUntil = -1f; }
            lastFlow = flow;
        }
        bool battle = flow == FlowState.Battle || flow == FlowState.LevelUp || flow == FlowState.Paused;
        // the opening line comes after Core's opening banner (about 4 s), so the two never sit together
        if (flow == FlowState.Battle && battleStart < 0f) battleStart = Time.unscaledTime;
        if (!battle) battleStart = -1f;
        if (battle && !openingShown && GameState.BattleKind == "Hold" && TestTotal >= 0 && battleStart >= 0f && Time.unscaledTime - battleStart > openingDelay)
        { openingShown = true; Say(Line("opening")); }
        // a line from before the HUD was up keeps its 3 s from when it is first seen
        if (pendingUntil > 0f && battle)
        {
            if (lineLabel)
            {
                lineLabel.text = pending;
                if (Application.isPlaying) Gravemarch.Core.GMAudio.GroundShown(pendingKind);
            }
            lineUntil = Time.unscaledTime + lineSeconds;
            pendingUntil = -1f;
        }
        bool show = battle && Time.unscaledTime < lineUntil;
        if (linePlate && linePlate.gameObject.activeSelf != show) linePlate.gameObject.SetActive(show);
        bool xp = battle && NearLit;
        if (litXp && litXp.activeSelf != xp) litXp.SetActive(xp);
        if (litXpLabel) litXpLabel.text = LitXp;
    }
}
