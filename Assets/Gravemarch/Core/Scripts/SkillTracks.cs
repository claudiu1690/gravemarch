using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 17 (Fable's brief r17_cards_and_skills.md, sections C and D): named upgrade tracks per skill, a Mastery after
    /// 3 upgrades, a Capstone after 6, sixteen passives, and every number a card or the HUD shows computed here: the same
    /// functions Abilities uses to deal the hit (the single source). Upgrade steps add to the base value.
    public static class SkillTracks
    {
        public const int Dmg = 0, Area = 1, Speed = 2, Count = 3, Extra = 4;

        public class Track { public int index; public string sub, line; public int cap; public bool afterMastery, big; }
        public class Def
        {
            public Track[] tracks; public string mastery, masteryLine, capstone, capstoneLine;
        }

        static Track T(int i, string sub, int cap, bool afterMastery = false, string line = "", bool big = false) =>
            new Track { index = i, sub = sub, cap = cap, afterMastery = afterMastery, line = line, big = big };

        public static readonly Dictionary<string, Def> Defs = new()
        {
            ["cleave"] = new Def
            {
                tracks = new[]
                {
                    T(Dmg, "More damage", 4, line: "Your swings hit harder."),
                    T(Speed, "Faster swings", 3, line: "You swing faster."),
                    T(Area, "Longer reach", 3, line: "Your swings reach further."),
                    T(Count, "One more foe", 2, line: "Each swing hits one more foe."),
                    T(Extra, "Shockwave", 1, afterMastery: true, line: "Each cleave sends a shockwave ahead.", big: true)
                },
                mastery = "Marshal's Cleave", masteryLine = "Every third swing becomes a wide cleave that staggers and throws foes back.",
                capstone = "Relentless", capstoneLine = "Every second swing cleaves."
            },
            ["bulwark"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Area, "Wider", 3), T(Speed, "Faster", 3) },
                mastery = "Second Ward", masteryLine = "The ward holds two charges." },
            ["lance"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Speed, "Faster", 3), T(Count, "Pierces one more", 3) },
                mastery = "Twin Lance", masteryLine = "Two lances fly at once." },
            ["hoarfrost"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Area, "Wider", 3), T(Speed, "Faster", 3), T(Count, "Lasts longer", 3) },
                mastery = "Deep Frost", masteryLine = "The field Chills twice as hard: foes in it freeze within a second." },
            ["witchmark"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Speed, "Faster", 3), T(Count, "Jumps one more", 2) },
                mastery = "Second Mark", masteryLine = "Each cast also fires a bolt at a second foe." },
            ["gravecircle"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Area, "Wider", 3), T(Speed, "Faster pulse", 2, afterMastery: true) },
                mastery = "Grave Pulse", masteryLine = "Every 5 s the circle bursts outward and staggers everything it reaches." },
            ["harvest"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Area, "Wider", 3), T(Speed, "Fewer kills", 3), T(Count, "More healing", 2) },
                mastery = "Blood Tide", masteryLine = "Foes within 7 m are dragged to you before the spin lands." },
            ["aegis"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Area, "Wider", 3), T(Count, "Bigger shield", 3) },
                mastery = "Seeping Shield", masteryLine = "While the shield holds any blood, foes within 3 m Bleed each second." },
            ["spikes"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Area, "Wider", 3), T(Speed, "Faster", 3), T(Count, "One more", 3) },
                mastery = "Forked Grave", masteryLine = "The spikes erupt in two lines, a V." },
            ["shards"] = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Speed, "Faster", 3), T(Count, "One more", 4) },
                mastery = "Bone Storm", masteryLine = "Every 3rd cast is a full ring of 8 shards." },
        };

        static readonly Def weaponAttack = Defs["cleave"];
        static readonly Def oldCleave = new Def { tracks = new[] { T(Dmg, "More damage", 4), T(Area, "Longer reach", 3), T(Extra, "Throws further", 2) },
                mastery = "Shockwave", masteryLine = "Each cleave sends a shockwave 3.2 m ahead for 60% of its damage.",
                capstone = "Relentless", capstoneLine = "Every 2nd swing cleaves." };

        static SkillTracks()
        {
            foreach (var pair in Techniques.Tracks) Defs.Add(pair.Key, pair.Value);
            foreach (var pair in Spells.Tracks) Defs.Add(pair.Key, pair.Value);
        }

        internal static void SelectKnightTracks(bool legacy) => Defs["cleave"] = legacy ? oldCleave : weaponAttack;
        public static Def Get(OwnedSkill s) => s != null && Defs.TryGetValue(s.def.id, out var def) ? def : null;

        public static bool HasCleave(OwnedSkill s) => s?.def.id == "cleave" && (HeroKit.OldKnight || s.mastery);
        public static bool HasShockwave(OwnedSkill s) => HeroKit.OldKnight ? s.mastery : s.mastery && U(s, Extra) > 0;
        static int U(OwnedSkill s, int t) => s.up != null && t < s.up.Length ? s.up[t] : 0;
        static float QH => (1f - 0.05f * Stats.Pass("quickhands")) * ShrineGifts.Multiplier(Gift.Cooldowns, .75f);

        // ------------------------------------------------------------------ the numbers (Abilities reads these)

        public static float Power(OwnedSkill s, Hero h) => s.def.power * (1f + (s.def.id == "cleave" && !HeroKit.OldKnight ? Stats.WeaponDamagePerCard : 0.25f) * U(s, Dmg)) * Skills.Base(h);
        public static float Every(OwnedSkill s) => s.def.id switch
        {
            "lance" => 2.5f * (1f - 0.1f * U(s, Speed)) * QH,
            "hoarfrost" => 6f * (1f - 0.1f * U(s, Speed)) * QH,
            "witchmark" => 3f * (1f - 0.1f * U(s, Speed)) * QH,
            "spikes" => 5f * (1f - 0.1f * U(s, Speed)) * QH,
            "shards" => 1f * (1f - 0.1f * U(s, Speed)) * QH,
            "bulwark" => 8f * (1f - 0.12f * U(s, Speed)) * QH * (1f - Gear.Pct("skill:bulwark")),
            "gravecircle" => Mathf.Max(3f, 5f - U(s, Speed)) * QH,
            _ => Techniques.Every(s) ?? Spells.Every(s) ?? 0f,
        };
        public static float Radius(OwnedSkill s) => s.def.id switch
        {
            "cleave" => (Stats.OldStart ? 3.6f : 3.2f) + (HeroKit.OldKnight ? 0.4f : Stats.CleaveReachPerCard) * U(s, Area) + Gear.Sum("skill:cleave"),   // round 19: 3.2 m (the start cut), gear
            "bulwark" => 3.5f + 0.35f * U(s, Area),
            "hoarfrost" => 4f + 0.4f * U(s, Area),
            "gravecircle" => 3f + 0.36f * U(s, Area) + Gear.Sum("skill:gravecircle"),
            "harvest" => 3.5f + 0.35f * U(s, Area),
            "aegis" => 4f + 0.4f * U(s, Area),
            "spikes" => 1.7f + 0.15f * U(s, Area),
            _ => Techniques.Radius(s) ?? Spells.Radius(s) ?? 0f,
        };
        public static float CleaveArc(OwnedSkill s) => 178f + (HeroKit.OldKnight ? 16f * U(s, Area) : Stats.SwingArcPerCard * U(s, Count));
        public static float CleaveKnock(OwnedSkill s) => 2.2f + (HeroKit.OldKnight ? U(s, Extra) : 0);
        /// Round 22 (UI: "Marshal's Cleave keeps Reach 3.2 m after a weapon swap"): the Cleave's form for the weapon type
        /// held, used by Abilities.OnSwing (the hit) and Rows (the card). Sword: the flat sweep; axe: the reaping sweep (at
        /// least 200 degrees); mace: the quake, a ring round the hero; greatsword: the great turn (360 degrees, +0.6 m,
        /// throws x1.3).
        public static void CleaveForm(OwnedSkill s, out float radius, out float arc, out float knock, out WeaponType type)
        {
            type = Hero.UseTypes ? Weapons.Current : WeaponType.Sword;
            radius = Radius(s); arc = CleaveArc(s); knock = CleaveKnock(s);
            if (type == WeaponType.Axe) arc = Mathf.Max(arc, 200f);
            if (type == WeaponType.Mace) arc = 360f;
            if (type == WeaponType.Greatsword) { arc = 360f; radius += 0.6f; knock *= 1.3f; }
        }
        /// Round 21 (card audit): how far a knock-back really throws a horde foe, in metres. Enemy.Flinch starts it at
        /// knock / 0.18 m/s and Horde slows it by 40 m/s2, so it travels v^2 / 80 (measured: knock 2.2 -> 1.84 m).
        public static float ThrowMetres(float knock) { float v = knock / 0.18f; return v * v / 80f; }
        public static int CleaveEvery(OwnedSkill s) => s.capstone ? 2 : 3;
        public static int LanceCount(OwnedSkill s) => (s.mastery ? 2 : 1) + Stats.ExtraProjectiles;
        public static int LancePierce(OwnedSkill s) => 3 + U(s, Count) + Gear.SumI("skill:lance");
        public static float FrostLasts(OwnedSkill s) => 4f + 0.5f * U(s, Count) + Gear.Sum("skill:hoarfrost");
        public static int FrostChill(OwnedSkill s) => s.mastery ? 2 : 1;
        public static int CurseJumps(OwnedSkill s) => 1 + U(s, Count) + Gear.SumI("skill:witchmark");
        public static int HarvestNeed(OwnedSkill s) => 12 - 2 * U(s, Speed);
        public static float HarvestHeal(OwnedSkill s) => (0.012f + 0.003f * U(s, Count)) * (1f + Gear.Pct("skill:harvest"));
        public static float AegisShare(OwnedSkill s) => (0.2f + 0.05f * U(s, Count)) * (1f + Gear.Pct("skill:aegis"));
        public static int Spikes(OwnedSkill s) => 4 + U(s, Count) + Gear.SumI("skill:spikes");   // round 19: gear skill lines
        public static int ShardCount(OwnedSkill s) => 1 + U(s, Count) + Stats.ExtraProjectiles + Gear.SumI("skill:shards");
        public static int BulwarkCharges(OwnedSkill s) => s.mastery ? 2 : 1;

        // ------------------------------------------------------------------ stat rows (cards, the pause list, socket hover)

        static string N(float v) => v.ToString(v >= 100f ? "0" : "0.##", CultureInfo.InvariantCulture);
        static string Sec(float v) => N(v) + " s";
        static string M(float v) => N(v) + " m";
        static string D(float v) => Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture);
        static string Pct(float v) => N(v * 100f) + "%";

        /// All rows of what the skill does now, most important first. Damage is per hit; zones per second (they tick twice a second).
        public static List<StatRow> Rows(OwnedSkill s, Hero h)
        {
            var r = new List<StatRow>();
            void Add(string label, string now) => r.Add(new StatRow { label = label, now = now, next = "" });
            float p = Power(s, h), area = Stats.Area;
            switch (s.def.id)
            {
                case "cleave":
                {
                    if (!HeroKit.OldKnight)
                    {
                        Add("Swing damage", Pct(1f + Stats.WeaponDamagePerCard * U(s, Dmg)));
                        Add("Swing speed", Pct(1f + Stats.SwingSpeedPerCard * U(s, Speed)));
                        Add("Extra reach", M(Stats.SwingReachPerCard * U(s, Area)));
                        Add("Extra foes", (Stats.SwingFoesPerCard * U(s, Count)).ToString());
                        if (!HasCleave(s)) break;
                    }
                    CleaveForm(s, out float cr, out float ca, out float ck, out var ct);
                    Add("Damage", D(p)); Add("How often", $"Every {(CleaveEvery(s) == 2 ? "2nd" : "3rd")} swing");
                    if (ct == WeaponType.Mace) Add("Quake ring", M(cr * area));
                    else { Add("Reach", M(cr * area)); Add("Arc", N(ca) + "°"); }
                    Add("Throws", M(Mathf.Round(ThrowMetres(ck) * 10f) / 10f));   // round 21: real metres (was the knock number)
                    if (ct == WeaponType.Axe) Add("Bleed", "30% of the hit over 3 s");
                    if (HasShockwave(s)) Add("Shockwave", D(p * 0.6f));
                    break;
                }
                case "bulwark":
                    Add("Damage", D(p * 1.2f)); Add("How often", $"Recharges in {Sec(Every(s))}"); Add("Charges", BulwarkCharges(s).ToString());
                    Add("Radius", M(Radius(s) * area));
                    break;
                case "lance":
                    Add("Damage", D(p * Stats.ProjectileDamage)); Add("How often", $"Every {Sec(Every(s))}"); Add("Lances", LanceCount(s).ToString());
                    Add("Pierces", LancePierce(s).ToString());
                    break;
                case "hoarfrost":
                    Add("Damage", $"{D(p * 2f)} each second"); Add("How often", $"Every {Sec(Every(s))}"); Add("Radius", M(Radius(s) * area));
                    Add("Lasts", Sec(FrostLasts(s)));
                    break;
                case "witchmark":
                    Add("Damage", D(p * Stats.ProjectileDamage)); Add("How often", $"Every {Sec(Every(s))}"); Add("Curse jumps to", CurseJumps(s).ToString());
                    if (s.mastery) Add("Bolts", "2");
                    break;
                case "gravecircle":
                    Add("Damage", $"{D(p * 2f)} each second"); Add("Radius", M(Radius(s) * area));
                    if (s.mastery) { Add("Pulse damage", D(p * 2f)); Add("Pulse", $"Every {Sec(Every(s))}"); }
                    break;
                case "harvest":
                    Add("Damage", D(p)); Add("How often", $"Every {HarvestNeed(s)} kills"); Add("Radius", M(Radius(s) * area));
                    Add("Heal", $"{Pct(HarvestHeal(s))} per foe hit");
                    break;
                case "aegis":
                    Add("Damage", D(p)); Add("Shield", $"{Pct(AegisShare(s))} of your life"); Add("Radius", M(Radius(s) * area));
                    break;
                case "spikes":
                    Add("Damage", D(p * 0.7f)); Add("Spikes", Spikes(s).ToString()); Add("How often", $"Every {Sec(Every(s))}");
                    Add("Spike radius", M(Radius(s) * area)); if (s.mastery) Add("Lines", "2");
                    break;
                case "shards":
                    Add("Damage", D(p * Stats.ProjectileDamage)); Add("Shards", ShardCount(s).ToString()); Add("How often", $"Every {Sec(Every(s))}");
                    break;
                default: return Techniques.Rows(s, h) ?? Spells.Rows(s, h) ?? r;
            }
            return r;
        }

        /// The rows a choice changes, as old -> new.
        public static List<StatRow> Changed(OwnedSkill before, OwnedSkill after, Hero h)
        {
            var a = Rows(before, h); var b = Rows(after, h);
            var r = new List<StatRow>();
            foreach (var row in b)
            {
                var old = a.FirstOrDefault(x => x.label == row.label);
                if (old == null) r.Add(new StatRow { label = row.label, now = "", next = row.now });
                else if (old.now != row.now) r.Add(new StatRow { label = row.label, now = old.now, next = row.now });
            }
            return r;
        }

        public static OwnedSkill Clone(OwnedSkill s)
        {
            var c = new OwnedSkill { def = s.def, level = s.level, evolved = s.evolved, mastery = s.mastery, capstone = s.capstone };
            for (int i = 0; i < c.up.Length && s.up != null && i < s.up.Length; i++) c.up[i] = s.up[i];
            return c;
        }

        // ------------------------------------------------------------------ passives

        public class Passive { public string id, name, sub, line; public Domain? domain; public int times; public int rarity; }
        public static readonly List<Passive> Passives = new()
        {
            // r37 domains: both are general stat cards.
            new Passive { id = "whetstone", name = "Whetstone", sub = "More damage", domain = null, times = 5 },
            new Passive { id = "plate", name = "Tempered Plate", sub = "Tougher", domain = null, times = 5 },
            new Passive { id = "reach", name = "Long Winter's Reach", sub = "Wider", domain = Domain.Frost, times = 5 },
            new Passive { id = "bitingcold", name = "Biting Cold", sub = "Colder", domain = Domain.Frost, times = 3 },
            new Passive { id = "keeneye", name = "Keen Eye", sub = "More critical hits", domain = Domain.Hex, times = 5 },
            new Passive { id = "cruelmark", name = "Cruel Mark", sub = "Harder critical hits", domain = Domain.Hex, times = 4 },
            new Passive { id = "leech", name = "Leech", sub = "More life steal", domain = Domain.Blood, times = 5 },
            new Passive { id = "fervour", name = "Fervour", sub = "Faster attacks", domain = Domain.Blood, times = 5 },
            new Passive { id = "splinters", name = "Splinters", sub = "One more", domain = Domain.Bone, times = 2, rarity = 1 },
            new Passive { id = "marrow", name = "Marrow", sub = "Harder projectiles", domain = Domain.Bone, times = 5 },
            new Passive { id = "fragile", name = "Fragile Dead", sub = "Brittle bites deeper", domain = Domain.Bone, times = 3 },
            new Passive { id = "vigour", name = "Vigour", sub = "More life", domain = null, times = 5 },
            new Passive { id = "fleet", name = "Fleet", sub = "Faster", domain = null, times = 4 },
            new Passive { id = "quickhands", name = "Quick Hands", sub = "Skills come sooner", domain = null, times = 4 },
            new Passive { id = "secondwind", name = "Second Wind", sub = "One more flask", domain = null, times = 2, rarity = 1 },
            new Passive { id = "quickstep", name = "Quickstep", sub = "Roll again sooner", domain = null, times = 3 },
        };

        /// The passive's one row: what n picks give (label, value).
        public static (string label, string value) PassiveRow(string id, int n) => id switch
        {
            "whetstone" => ("All damage", $"+{n * 10}%"),
            "plate" => ("Damage taken", $"-{n * 6}%"),
            "reach" => ("Area of all skills", $"+{n * 8}%"),
            "bitingcold" => ("Chill", $"slows {n * 10}% more, lasts {n} s longer"),
            "keeneye" => ("Critical hit chance", $"+{n * 5}%"),
            "cruelmark" => ("Critical hit damage", $"+{n * 25}%"),
            "leech" => ("Life steal", $"+{n}%"),
            "fervour" => ("Attack speed", $"+{n * 6}%"),
            "splinters" => ("Projectiles", $"+{n} on every projectile skill"),
            "marrow" => ("Projectile damage", $"+{n * 10}%"),
            "fragile" => ("Brittle foes take", $"+{n * 5}% more"),
            "vigour" => ("Maximum life", $"+{Mathf.RoundToInt(100f * (Mathf.Pow(1.12f, n) - 1f))}%"),
            "fleet" => ("Move speed", $"+{n * 6}%"),
            "quickhands" => ("Skill cooldown", $"-{n * 5}%"),
            "secondwind" => ("Flask charges", $"+{n}"),
            "quickstep" => ("Roll recharge time", $"-{n * 15}%"),
            _ => ("", ""),
        };

        public static string PassiveIcon(string id) => id switch
        {
            "whetstone" => "attack", "plate" => "fortify", "reach" => "cold", "bitingcold" => "ice", "keeneye" => "curse", "cruelmark" => "curse3",
            "leech" => "vampiric", "fervour" => "bleed", "splinters" => "dead", "marrow" => "bones", "fragile" => "bones",
            "vigour" => "vampiric", "fleet" => "speed", "quickstep" => "speed", "secondwind" => "flask",
            _ => "attack",
        };

        public static string PassiveLine(string id, int n) { var (l, v) = PassiveRow(id, n); return n <= 0 ? "" : $"{l} {v}"; }
    }
}
