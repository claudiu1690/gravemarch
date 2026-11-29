using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// One piece of gear as the UI shows it (round 19, gear brief docs/briefs/r19_gear.md section 8: GearView).
public class GMGearItem
{
    /// id = the piece's uid (Core's requests name pieces by GearView.uid); itemId = the item (renders, ledger).
    public string id = "", itemId = "", name = "", source = "", signature = "";
    public string weaponType = "", typeLine = "", firstLine = "";
    public bool firstOfType;
    public int slot;                 // 0 Weapon, 1 Armour, 2 Helm, 3 Gloves, 4 Boots, 5 Trinket
    public int rarity;               // Core ordinals 0..3; ordinal 4 is the display-only Set sample
    public Domain domain; public bool hasDomain;
    public Sprite icon;
    public List<GMStatLine> lines = new List<GMStatLine>();
    public List<GMStatLine> temperLines;   // the lines one rarity up (for the Temper preview), when Core sends them
    public bool starter, isNew, better, relic, canTemper = true;
    public int salvage = -1, temperCost = -1;
}

/// One of the 40 items in the Armoury ledger: which rarities were ever owned, and where a missing relic comes from.
public class GMLedgerEntry
{
    public string id = "", name = "", source = "";
    public int slot; public Domain domain; public bool hasDomain, relic;
    public bool[] owned = new bool[4];
    public Sprite icon;
}

/// Gravemarch UI (round 19): reads gear from Core's contract by name (GameState.GearWorn, GearStash, GraveIron, Ledger,
/// ProvinceView.loot; GameRequests.Equip, TakeOff, Salvage, Temper, ChooseSpoil; GameEvents.GearFound, SpoilsOffered),
/// so the UI builds before the contract lands. The screenshot harness fills the Fake* hooks.
public static class GMGear
{
    public static readonly string[] SlotNames = { "Weapon", "Armour", "Helm", "Gloves", "Boots", "Trinket" };
    public static readonly string[] RarityNames = { "Common", "Rare", "Epic", "Ancient", "Set" };
    public static readonly int[] SalvageValue = { 1, 3, 9, 27 };     // brief section 2
    public static readonly int[] TemperCost = { 5, 15, 45, 0 };
    public const int StashSize = 12;

    /// Slot icons (Synty stand-ins until the owner approves item icons). Set by the builder.
    public static Sprite[] SlotIcons = new Sprite[6];

    public static Func<List<GMGearItem>> FakeWorn, FakeStash;
    public static Func<List<GMLedgerEntry>> FakeLedger;
    public static Func<int> FakeGraveIron;
    public static Func<List<GMStatLine>> FakeStatsPreview;
    /// The harness answers the requests itself (Equip, TakeOff, Salvage, Temper, ChooseSpoil).
    public static Action<string, object> FakeRequest;
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, List<string>> fakeLoot = new System.Runtime.CompilerServices.ConditionalWeakTable<object, List<string>>();

    public static string SlotName(int s) { return SlotNames[Mathf.Clamp(s, 0, 5)]; }
    public static string RarityName(int r) { return RarityNames[Mathf.Clamp(r, 0, RarityNames.Length - 1)]; }
    /// Name and displayed rarity for a pickup or comparison caption.
    public static string FullName(GMGearItem g) { return g.name + ", " + RarityName(g.rarity); }

    /// Shared by item names, frames and rarity glows.
    public static Color RarityColor(int r)
    {
        switch (r)
        {
            case 1: return new Color32(0x5C, 0x8A, 0xFF, 255);
            case 2: return new Color32(0xD0, 0x70, 0xF5, 255);
            case 3: return new Color32(0xF2, 0xB0, 0x40, 255);
            case 4: return new Color32(0x7B, 0xD6, 0x50, 255);
            default: return new Color32(0xFF, 0xF6, 0xE4, 255);
        }
    }

    public static int FrameShape(int rarity) => rarity >= 3 ? 2 : rarity == 2 ? 1 : 0;

    public static int CompareStash(GMGearItem a, GMGearItem b)
    {
        int rank = b.rarity.CompareTo(a.rarity);
        if (rank != 0) return rank;
        int slot = a.slot.CompareTo(b.slot);
        if (slot != 0) return slot;
        int name = StringComparer.OrdinalIgnoreCase.Compare(a.name, b.name);
        return name != 0 ? name : StringComparer.Ordinal.Compare(a.id, b.id);
    }

    public static Sprite Icon(GMGearItem g) { return g != null && g.icon != null ? g.icon : SlotIcons[Mathf.Clamp(g != null ? g.slot : 0, 0, 5)]; }

    static readonly Dictionary<string, Sprite> renders = new Dictionary<string, Sprite>();

    /// Round 21 (owner: "we need to see the actual item"): the still render of the item's model at its rarity
    /// (Resources/GearRenders, made by GMItemRenders), or null (trinkets have no model).
    public static Sprite Render(GMGearItem g, int rarity = -1)
    {
        if (g == null || string.IsNullOrEmpty(g.itemId)) return null;
        string key = g.itemId + "_" + Mathf.Clamp(rarity >= 0 ? rarity : g.rarity, 0, 3);
        if (!renders.TryGetValue(key, out var s)) { s = Resources.Load<Sprite>("GearRenders/" + key); renders[key] = s; }
        return s;
    }

    /// What kind of thing it is, in words: "Axe, one-handed", "Greatsword, two-handed", "Helm".
    public static string TypeWords(GMGearItem g)
    {
        if (g.slot != 0 || string.IsNullOrEmpty(g.weaponType)) return SlotName(g.slot);
        return g.weaponType switch { "Greatsword" => "Greatsword, two-handed", "Sword" or "Axe" or "Mace" => g.weaponType + ", one-handed", _ => g.weaponType };
    }

    /// Core's typeLine without its leading type word ("Axe. Wide cuts. ..." -> "Wide cuts. ...").
    public static string TypeDetail(GMGearItem g)
    {
        string t = g.typeLine ?? "";
        if (g.weaponType.Length > 0 && t.StartsWith(g.weaponType + ".")) t = t.Substring(g.weaponType.Length + 1).Trim();
        return t;
    }

    // ---- reading

    public static List<GMGearItem> Worn()
    {
        var l = FakeWorn != null ? FakeWorn() : Items(StaticList("GearWorn"));
        var bySlot = new List<GMGearItem>(new GMGearItem[6]);
        foreach (var g in l) if (g != null) bySlot[Mathf.Clamp(g.slot, 0, 5)] = g;
        return bySlot;
    }

    public static List<GMGearItem> Stash() { return FakeStash != null ? FakeStash() : Items(StaticList("GearStash")); }

    public static int GraveIron()
    {
        if (FakeGraveIron != null) return FakeGraveIron();
        var f = typeof(GameState).GetField("GraveIron", BindingFlags.Public | BindingFlags.Static);
        var v = f != null ? f.GetValue(null) : null;
        return v != null ? Convert.ToInt32(v) : 0;
    }

    /// GameState.HeroStatsIf (asked of Core): the hero's stat rows if the selected piece were worn ("now -> next").
    public static List<GMStatLine> StatsPreview()
    {
        if (FakeStatsPreview != null) return FakeStatsPreview();
        var raw = StaticList("HeroStatsIf");
        var l = new List<GMStatLine>();
        if (raw == null) return l;
        foreach (var o in raw) if (o != null) l.Add(new GMStatLine(Text(Member(o, "label")), Text(Member(o, "now")), Text(Member(o, "next"))));
        return l;
    }

    public static List<GMLedgerEntry> Ledger()
    {
        if (FakeLedger != null) return FakeLedger();
        var l = new List<GMLedgerEntry>();
        var raw = StaticList("Ledger");
        if (raw == null) return l;
        foreach (var o in raw)
        {
            if (o == null) continue;
            var e = new GMLedgerEntry { id = Text(Member(o, "id")), name = Text(Member(o, "name")), source = Text(Member(o, "source")), slot = Int(Member(o, "slot")), icon = Member(o, "icon") as Sprite };
            var d = Member(o, "domain"); if (d is Domain dd) { e.domain = dd; e.hasDomain = true; }
            var rel = Member(o, "relic"); e.relic = rel is bool rb && rb;
            if (Member(o, "owned") is IList ow) for (int i = 0; i < 4 && i < ow.Count; i++) e.owned[i] = ow[i] is bool ob && ob;
            l.Add(e);
        }
        return l;
    }

    /// ProvinceView.loot: the lines for the map ("Warden's chest: Helm", "Vault: choose 1 of 3").
    public static List<string> Loot(ProvinceView p)
    {
        if (p == null) return new List<string>();
        if (fakeLoot.TryGetValue(p, out var f)) return f;
        var l = new List<string>();
        if (Member(p, "loot") is IEnumerable e) foreach (var o in e) if (o != null) l.Add(o.ToString());
        return l;
    }

    public static void FakeLoot(ProvinceView p, params string[] lines) { fakeLoot.Remove(p); fakeLoot.Add(p, new List<string>(lines)); }

    public static List<GMGearItem> Items(IEnumerable raw)
    {
        var l = new List<GMGearItem>();
        if (raw == null) return l;
        foreach (var o in raw) { var g = Item(o); if (g != null) l.Add(g); }
        return l;
    }

    /// A GearView (or a GMGearItem) as the UI's item.
    public static GMGearItem Item(object o)
    {
        if (o == null) return null;
        if (o is GMGearItem gi) return gi;
        // Core's empty worn slots are views with uid ""
        var uidM = Member(o, "uid");
        if (uidM != null && Text(uidM).Length == 0) return null;
        var g = new GMGearItem
        {
            id = uidM != null ? Text(uidM) : Text(Member(o, "id")), itemId = Text(Member(o, "id")),
            name = Text(Member(o, "name")), signature = Text(Member(o, "signature")), source = Text(Member(o, "source")),
            weaponType = Text(Member(o, "weaponType")), typeLine = Text(Member(o, "typeLine")), firstLine = Text(Member(o, "firstLine")),
            firstOfType = Member(o, "firstOfType") is bool ft && ft,
            slot = Int(Member(o, "slot")), rarity = Int(Member(o, "rarity")), icon = Member(o, "icon") as Sprite,
        };
        var d = Member(o, "domain"); if (d is Domain dd) { g.domain = dd; g.hasDomain = true; }
        var nd = Member(o, "noDomain"); if (nd is bool nb && nb) g.hasDomain = false;
        g.starter = Member(o, "starter") is bool starter && starter;
        g.isNew = Member(o, "isNew") is bool n1 && n1;
        g.better = Member(o, "better") is bool b1 && b1;
        g.relic = Member(o, "relic") is bool r1 && r1 || g.signature.Length > 0;
        var ct = Member(o, "canTemper"); if (ct is bool cb) g.canTemper = cb;
        var sv = Member(o, "salvage"); if (sv != null) g.salvage = Int(sv);
        var tc = Member(o, "temperCost"); if (tc != null) g.temperCost = Int(tc);
        g.lines = Rows(Member(o, "lines"));
        var tl = Member(o, "temperLines"); if (tl != null) g.temperLines = Rows(tl);
        return g;
    }

    static List<GMStatLine> Rows(object raw)
    {
        var l = new List<GMStatLine>();
        if (raw is IEnumerable e) foreach (var r in e) if (r != null) l.Add(r is GMStatLine s ? s : new GMStatLine(Text(Member(r, "label")), Text(Member(r, "now")), Text(Member(r, "next"))));
        return l;
    }

    public static int Salvage(GMGearItem g) { return g.salvage >= 0 ? g.salvage : SalvageValue[Mathf.Clamp(g.rarity, 0, 3)]; }
    public static int Temper(GMGearItem g) { return g.temperCost >= 0 ? g.temperCost : TemperCost[Mathf.Clamp(g.rarity, 0, 3)]; }

    // ---- requests and events

    /// Calls GameRequests.<name> (Action of string, an enum, or an int), or the harness.
    public static void Request(string name, object arg)
    {
        if (FakeRequest != null) { FakeRequest(name, arg); return; }
        var f = typeof(GameRequests).GetField(name, BindingFlags.Public | BindingFlags.Static);
        if (f == null) { Debug.LogWarning("[GMUI] GameRequests." + name + " is not in the contract yet"); return; }
        var del = f.GetValue(null) as Delegate;
        if (del == null) return;
        var pars = del.Method.GetParameters();
        if (pars.Length == 0) { del.DynamicInvoke(); return; }
        var t = pars.Length > 0 ? f.FieldType.GetGenericArguments()[0] : typeof(string);
        object a = arg;
        if (t.IsEnum) a = Enum.ToObject(t, Convert.ToInt32(arg));
        else if (t == typeof(int)) a = Convert.ToInt32(arg);
        else if (t == typeof(string)) a = arg?.ToString();
        del.DynamicInvoke(a);
    }

    /// The UI handlers the events are routed to (set by GMUIRoot): a found piece (mid-battle or not), spoils offered.
    public static Action<object, bool> OnFound, OnSpoils;

    /// Subscribes to GameEvents.GearFound / SpoilsOffered (an Action with one or two parameters, whatever their types)
    /// without a compile-time dependency on the contract: a generic adapter is made for the event's own parameter type.
    /// Returns the delegate to unsubscribe with, or null when the event does not exist yet.
    public static Delegate Hook(string eventName)
    {
        var f = typeof(GameEvents).GetField(eventName, BindingFlags.Public | BindingFlags.Static);
        if (f == null || !typeof(Delegate).IsAssignableFrom(f.FieldType)) return null;
        var ps = f.FieldType.GetMethod("Invoke").GetParameters();
        string adapter = eventName == "SpoilsOffered" ? (ps.Length > 1 ? "Spoils2" : "Spoils1") : (ps.Length > 1 ? "Found2" : "Found1");
        if (ps.Length == 0 || ps.Length > 2 || (ps.Length == 2 && ps[1].ParameterType != typeof(bool))) return null;
        var m = typeof(GMGear).GetMethod(adapter, BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(ps[0].ParameterType);
        var del = Delegate.CreateDelegate(f.FieldType, m);
        f.SetValue(null, Delegate.Combine(f.GetValue(null) as Delegate, del));
        return del;
    }

    static void Found1<T>(T v) { OnFound?.Invoke(v, true); }
    static void Found2<T>(T v, bool mid) { OnFound?.Invoke(v, mid); }
    static void Spoils1<T>(T v) { OnSpoils?.Invoke(v, false); }
    static void Spoils2<T>(T v, bool chooseOne) { OnSpoils?.Invoke(v, chooseOne); }

    public static void Unhook(string eventName, Delegate del)
    {
        if (del == null) return;
        var f = typeof(GameEvents).GetField(eventName, BindingFlags.Public | BindingFlags.Static);
        if (f != null) f.SetValue(null, Delegate.Remove(f.GetValue(null) as Delegate, del));
    }

    // ---- reflection helpers

    static IEnumerable StaticList(string name)
    {
        var f = typeof(GameState).GetField(name, BindingFlags.Public | BindingFlags.Static);
        if (f != null) return f.GetValue(null) as IEnumerable;
        var p = typeof(GameState).GetProperty(name, BindingFlags.Public | BindingFlags.Static);
        return p != null ? p.GetValue(null) as IEnumerable : null;
    }

    static object Member(object o, string name)
    {
        var t = o.GetType();
        var f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (f != null) return f.GetValue(o);
        var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        return p != null ? p.GetValue(o) : null;
    }

    static string Text(object v)
    {
        if (v == null) return "";
        if (v is float fl) return fl.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        return v.ToString();
    }

    static int Int(object v)
    {
        if (v == null) return 0;
        if (v is Enum) return Convert.ToInt32(v);
        try { return Convert.ToInt32(v); } catch { return 0; }
    }
}
