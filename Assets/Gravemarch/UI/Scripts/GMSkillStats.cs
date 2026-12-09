using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

/// One number row on a card, in the pause list or in a War Belt hover: "Damage  52 → 65".
/// now / next are ready-made text with their unit ("2.5 s", "4 m", "20% of your life"); next is empty when nothing changes.
public class GMStatLine
{
    public string label = "", now = "", next = "";
    public GMStatLine() { }
    public GMStatLine(string label, string now, string next = "") { this.label = label; this.now = now; this.next = next ?? ""; }
}

/// One row of the hero's stats (Build Sheet layout B): "Damage  +12%", where it comes from, the Domain that feeds it.
public class GMHeroStat
{
    public string label = "", now = "", source = "";
    public Domain domain; public bool hasDomain, changed, atBase;
}

/// Gravemarch UI (round 17): reads the numbers Core computes for skills and cards, without changing the contract.
/// Core is asked (docs/ui_state_r17.md) to add to CardView and SkillView:
///     public List&lt;StatRow&gt; stats;     // StatRow { string label; string now; string next; }  (next "" = no change)
/// and to CardView: public bool noDomain (a passive that belongs to no Domain); to GameState: public static List&lt;string&gt; Passives.
/// Until then the UI finds them by name (reflection), and the screenshot harness registers placeholder rows with Fake().
/// New card kinds are read by their enum NAME ("Mastery", "Passive"), so they work as soon as Core adds them.
public static class GMSkillStats
{
    static readonly ConditionalWeakTable<object, List<GMStatLine>> fakeRows = new ConditionalWeakTable<object, List<GMStatLine>>();
    static readonly ConditionalWeakTable<object, string> fakeTags = new ConditionalWeakTable<object, string>();
    static readonly ConditionalWeakTable<object, object> fakeNeutral = new ConditionalWeakTable<object, object>();
    /// Harness / stand-in for GameState.Passives.
    public static System.Func<List<string>> FakePassives;

    public static void Fake(object view, params GMStatLine[] rows)
    {
        if (view == null) return;
        fakeRows.Remove(view);
        fakeRows.Add(view, new List<GMStatLine>(rows));
    }

    public static void FakeTag(CardView c, string tag, bool neutral = false)
    {
        if (c == null) return;
        fakeTags.Remove(c); fakeTags.Add(c, tag);
        fakeNeutral.Remove(c); if (neutral) fakeNeutral.Add(c, true);
    }

    /// The stat rows of a SkillView or CardView (empty list when Core sends none).
    public static List<GMStatLine> For(object view)
    {
        var list = new List<GMStatLine>();
        if (view == null) return list;
        if (fakeRows.TryGetValue(view, out var f)) { list.AddRange(f); return list; }
        var raw = Member(view, "stats") as IEnumerable;
        if (raw == null) return list;
        foreach (var row in raw)
        {
            if (row == null) continue;
            string unit = Text(Member(row, "unit"));
            string now = Text(Member(row, "now") ?? Member(row, "value"));
            string next = Text(Member(row, "next"));
            if (unit.Length > 0) { if (now.Length > 0) now += Spacer(unit) + unit; if (next.Length > 0) next += Spacer(unit) + unit; }
            list.Add(new GMStatLine(Text(Member(row, "label")), now, next));
        }
        return list;
    }

    /// The card's tag: NEW SKILL, UPGRADE, MASTERY, MODIFIER, PASSIVE, EVOLUTION, KEYSTONE or BOON.
    public static string SideName(SkillView skill) => skill.forkSide == 1 ? skill.sideAName :
        skill.forkSide == 2 ? skill.sideBName : null;

    public static string SideLine(SkillView skill) => skill.forkSide == 1 ? skill.sideALine :
        skill.forkSide == 2 ? skill.sideBLine : null;

    public static string Tag(CardView c)
    {
        if (c == null) return "";
        if (fakeTags.TryGetValue(c, out var t)) return t == "RUNE" ? "MODIFIER" : t;
        if (GameState.ChoiceKind == "gift") return "GIFT";
        // round 26: the Arena's Wager offers two curses and "No wager" (Core sends them as Keystone cards; they are not)
        if (GameState.ChoiceKind == "wager") return (c.title ?? "").ToLowerInvariant().Contains("no wager") ? "REFUSE" : "CURSE";
        switch (c.kind.ToString())
        {
            case "NewSkill": return "NEW SKILL";
            case "SkillLevel": case "Upgrade": return "UPGRADE";
            case "Fork": return "PATH";
            case "Side": return c.rarity == 2 ? "LAST CARD" : "SIDE CARD";
            case "Mastery": case "Capstone": return "MASTERY";
            case "Rune": return "MODIFIER";
            case "Passive": return "PASSIVE";
            case "Evolution": return "EVOLUTION";
            case "Boon":
                // round 21: the altar's pacts and the guard call come as Boon cards
                if (GameState.ChoiceKind == "altar") return "PACT";
                if (GameState.ChoiceKind == "guard") return "CHOICE";
                return "BOON";
            default: return "KEYSTONE";
        }
    }

    static readonly ConditionalWeakTable<object, object> fakeRarity = new ConditionalWeakTable<object, object>();

    public static void FakeRarity(CardView c, int rarity) { if (c == null) return; fakeRarity.Remove(c); fakeRarity.Add(c, rarity); }

    /// 0 Common, 1 Rare, 2 Legendary. Core will send CardView.rarity; until then it comes from the kind
    /// (Mastery, Capstone, Evolution, Keystone = Legendary; Rune = Rare; the rest Common).
    public static int Rarity(CardView c)
    {
        if (c == null) return 0;
        if (fakeRarity.TryGetValue(c, out var r)) return (int)r;
        var v = Member(c, "rarity");
        if (v != null) { try { return Mathf.Clamp(System.Convert.ToInt32(v), 0, 2); } catch { } }
        string tag = Tag(c);
        if (tag == "MASTERY" || tag == "EVOLUTION" || tag == "KEYSTONE") return 2;
        return tag == "MODIFIER" ? 1 : 0;
    }

    /// A card that belongs to no Domain (a passive such as Vigour): umber card, no Domain line.
    public static bool Neutral(CardView c)
    {
        if (c == null) return false;
        if (fakeNeutral.TryGetValue(c, out _)) return true;
        var v = Member(c, "noDomain");
        return v is bool b && b;
    }

    public static List<string> Passives()
    {
        if (FakePassives != null) return FakePassives();
        var f = typeof(GameState).GetField("Passives", BindingFlags.Public | BindingFlags.Static);
        if (f != null && f.GetValue(null) is IEnumerable e) { var l = new List<string>(); foreach (var o in e) if (o != null) l.Add(o.ToString()); return l; }
        var p = typeof(GameState).GetProperty("Passives", BindingFlags.Public | BindingFlags.Static);
        if (p != null && p.GetValue(null) is IEnumerable e2) { var l = new List<string>(); foreach (var o in e2) if (o != null) l.Add(o.ToString()); return l; }
        return null;
    }

    /// "Damage 65, Every 3rd swing, Reach 4 m": the rows on one line (pause list).
    public static string OneLine(List<GMStatLine> rows)
    {
        var parts = new List<string>();
        // a value that is already words ("Every 3rd swing") reads without its label; numbers keep theirs ("Damage 65")
        foreach (var r in rows) parts.Add((r.now.Length > 0 && char.IsLetter(r.now[0]) ? r.now : r.label + " " + r.now).Trim());
        return string.Join(",   ", parts);
    }

    /// The value column: "65", or "52 → 65" with the old value in dim bone and the new one in green.
    public static string Value(GMStatLine r)
    {
        if (string.IsNullOrEmpty(r.next)) return r.now;
        if (string.IsNullOrEmpty(r.now)) return "<color=#58E0A0>" + r.next + "</color>";
        return "<color=#B9A88C>" + r.now + "</color>  →  <color=#58E0A0>" + r.next + "</color>";
    }

    // ---- round 17c (Build Sheet): more fields read by name, faked by the harness until Core adds them

    static readonly ConditionalWeakTable<object, Dictionary<string, object>> fakeFields = new ConditionalWeakTable<object, Dictionary<string, object>>();

    public static void FakeField(object view, string name, object value)
    {
        if (view == null) return;
        if (!fakeFields.TryGetValue(view, out var d)) { d = new Dictionary<string, object>(); fakeFields.Add(view, d); }
        d[name] = value;
    }

    /// A field or property of a view by name (harness value first).
    public static object Get(object view, string name)
    {
        if (view == null) return null;
        if (fakeFields.TryGetValue(view, out var d) && d.TryGetValue(name, out var v)) return v;
        return Member(view, name);
    }

    public static string Str(object view, string name) { return Text(Get(view, name)); }

    /// SkillView.mastery (Core: bool, its Mastery is taken; the harness may give the name as a string),
    /// SkillView.masteryName (the Mastery's name, asked of Core) and SkillView.masteryEffect (one sentence).
    public static bool HasMastery(SkillView s)
    {
        var v = Get(s, "mastery");
        if (v is bool b) return b;
        return v is string str && str.Length > 0;
    }
    public static string Mastery(SkillView s)
    {
        string n = Str(s, "masteryName");
        if (n.Length > 0) return n;
        var v = Get(s, "mastery");
        return v is string str ? str : "";
    }
    public static string MasteryEffect(SkillView s) { return Str(s, "masteryEffect"); }

    /// A passive or keystone as the sheet shows it.
    public class Item { public string name = "", line = ""; public Domain domain; public bool neutral = true; public Sprite icon; }

    public static System.Func<List<Item>> FakePassiveItems, FakeKeystoneItems;
    public static System.Func<List<GMHeroStat>> FakeHeroStats;

    /// GameState.Passives: views (name, line, domain, noDomain, icon) or plain strings (a line with no Domain).
    public static List<Item> PassiveItems()
    {
        if (FakePassiveItems != null) return FakePassiveItems();
        var views = StaticList("PassiveViews");
        if (views != null) { var it = Items(views); if (it.Count > 0) return it; }
        var raw = StaticList("Passives");
        if (raw == null) { var s = Passives(); if (s == null) return new List<Item>(); var l = new List<Item>(); foreach (var x in s) l.Add(new Item { line = x }); return l; }
        return Items(raw);
    }

    /// GameState.Keystones: views (name, line) or plain names; else GMPauseScreen.Keystones (names only).
    public static List<Item> KeystoneItems()
    {
        if (FakeKeystoneItems != null) return FakeKeystoneItems();
        var raw = StaticList("Keystones");
        if (raw != null) return Items(raw);
        var l = new List<Item>();
        var names = GMPauseScreen.Keystones != null ? GMPauseScreen.Keystones() : null;
        if (names != null) foreach (var n in names) l.Add(new Item { name = n });
        return l;
    }

    /// GameState.HeroStats (layout B): rows with label, now, source, domain, changed.
    public static List<GMHeroStat> HeroStats()
    {
        if (FakeHeroStats != null) return FakeHeroStats();
        var l = new List<GMHeroStat>();
        var raw = StaticList("HeroStats");
        if (raw == null) return l;
        foreach (var o in raw)
        {
            if (o == null) continue;
            var h = new GMHeroStat { label = Text(Member(o, "label")), now = Text(Member(o, "now") ?? Member(o, "value")), source = Text(Member(o, "source")) };
            var d = Member(o, "domain"); if (d is Domain dd) { h.domain = dd; h.hasDomain = true; } else h.hasDomain = DomainOf(h.label, out h.domain);
            var c = Member(o, "changed"); h.changed = c is bool cb && cb;
            var b = Member(o, "atBase"); h.atBase = b is bool bb && bb;
            l.Add(h);
        }
        return l;
    }

    /// The Domain that feeds a hero stat, from its label (Core's StatRow has no Domain).
    public static bool DomainOf(string label, out Domain d)
    {
        string l = (label ?? "").ToLowerInvariant(); d = Domain.Iron;
        if (l.StartsWith("damage")) return false; // r37 domains: the Marshal has base attack and defence.
        if (l.Contains("attack speed") || l.Contains("life steal")) { d = Domain.Blood; return true; }
        if (l.Contains("critical") || l.Contains("curse")) { d = Domain.Hex; return true; }
        if (l.Contains("area") || l.Contains("slow")) { d = Domain.Frost; return true; }
        if (l.Contains("projectile") || l.Contains("pierce")) { d = Domain.Bone; return true; }
        return false;
    }

    static List<Item> Items(IEnumerable raw)
    {
        var l = new List<Item>();
        foreach (var o in raw)
        {
            if (o == null) continue;
            if (o is string s) { l.Add(new Item { line = s, name = s }); continue; }
            var it = new Item { name = Text(Member(o, "name")), line = Text(Member(o, "line") ?? Member(o, "effect")), icon = Member(o, "icon") as Sprite };
            var d = Member(o, "domain"); if (d is Domain dd) { it.domain = dd; it.neutral = false; }
            var nd = Member(o, "noDomain"); if (nd is bool nb && nb) it.neutral = true;
            l.Add(it);
        }
        return l;
    }

    static IEnumerable StaticList(string name)
    {
        var f = typeof(GameState).GetField(name, BindingFlags.Public | BindingFlags.Static);
        if (f != null) return f.GetValue(null) as IEnumerable;
        var p = typeof(GameState).GetProperty(name, BindingFlags.Public | BindingFlags.Static);
        return p != null ? p.GetValue(null) as IEnumerable : null;
    }

    static string Spacer(string unit) { return unit.StartsWith("%") ? "" : " "; }

    static object Member(object o, string name)
    {
        var t = o.GetType();
        var f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (f != null) return f.GetValue(o);
        var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        return p != null ? p.GetValue(o) : null;
    }

    /// Numbers as the brief asks: whole numbers stay whole, otherwise up to 2 decimals with trailing zeros dropped.
    static string Text(object v)
    {
        if (v == null) return "";
        if (v is float f) return f.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        if (v is double d) return d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        return v.ToString();
    }
}
