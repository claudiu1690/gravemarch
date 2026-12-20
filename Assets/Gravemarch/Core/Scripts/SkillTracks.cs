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
                    T(Dmg, "+12% Damage", 4, line: "Every swing deals more damage."),
                    T(Speed, "+8% Attack Speed", 3, line: "You swing faster."),
                    // 17 Dec (owner): Reach and +1 Target replaced; same track indices so mid-march saves carry over
                    T(Area, "Heavier Finisher", 3, line: "The third swing of your combo hits harder."),
                    T(Count, "Pressing On", 2, line: "After a kill, your next swing comes sooner.")
                }
            },
            ["bulwark"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Area, "Radius", 3, line: "The burst reaches further."), T(Speed, "+12% Cooldown Reduction", 3) } },
            ["lance"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Speed, "+10% Cooldown Reduction", 3), T(Count, "+1 Pierce", 3) } },
            ["hoarfrost"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Area, "Radius", 3), T(Speed, "+10% Cooldown Reduction", 3), T(Count, "+0.5 s Duration", 3) } },
            ["witchmark"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Speed, "+10% Cooldown Reduction", 3), T(Count, "+1 Curse Jump", 2) } },
            ["gravecircle"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Area, "Radius", 3, line: "The ring grows wider.") } },
            ["harvest"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Area, "Radius", 3, line: "The spin reaches further."), T(Speed, "-2 Kills to Cast", 3, line: "Spin again after fewer kills."), T(Count, "+0.3% Heal per Hit", 2, line: "Each foe the spin hits heals you more.") } },
            ["aegis"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Area, "Radius", 3, line: "The burst reaches further."), T(Count, "+5% Shield", 3, line: "The shield holds more.") } },
            ["spikes"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Area, "Radius", 3), T(Speed, "+10% Cooldown Reduction", 3), T(Count, "+1 Spike", 3) } },
            ["shards"] = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Speed, "+10% Cooldown Reduction", 3), T(Count, "+1 Projectile", 4) } },
        };

        static readonly Def weaponAttack = Defs["cleave"];
        static readonly Def oldCleave = new Def { tracks = new[] { T(Dmg, "+25% Damage", 4), T(Area, "Reach", 3), T(Extra, "Knockback", 2) },
                mastery = "Shockwave", masteryLine = "Each cleave sends a shockwave 3.2 m ahead for 60% of its damage.",
                capstone = "Relentless", capstoneLine = "Every 2nd swing cleaves." };
        static readonly Dictionary<string, Def> oldKnightSpells = new()
        {
            ["hoarfrost"] = LegacySpell("hoarfrost", "Deep Frost", "The field Chills twice as hard: foes in it freeze within a second."),
            ["witchmark"] = LegacySpell("witchmark", "Second Mark", "Each cast also fires a bolt at a second foe."),
            ["spikes"] = LegacySpell("spikes", "Split Grave", "The spikes erupt in two rows forming a V.")
        };

        static Def LegacySpell(string id, string name, string line) =>
            new() { tracks = Defs[id].tracks, mastery = name, masteryLine = line };

        static SkillTracks()
        {
            foreach (var pair in Techniques.Tracks) Defs.Add(pair.Key, pair.Value);
            foreach (var pair in SorcererSkills.Tracks) Defs.Add(pair.Key, pair.Value);
        }

        internal static void SelectKnightTracks(bool legacy) => Defs["cleave"] = legacy ? oldCleave : weaponAttack;
        public static Def Get(OwnedSkill s)
        {
            if (s == null) return null;
            string id = s.def.id;
            if (HeroKit.OldKnight && oldKnightSpells.TryGetValue(id, out var legacy)) return legacy;
            return Defs.TryGetValue(id, out var def) ? def : null;
        }

        public static bool HasCleave(OwnedSkill s) => s?.def.id == "cleave" && (HeroKit.OldKnight || Forks.A(s));
        public static bool HasShockwave(OwnedSkill s) => HeroKit.OldKnight ? s?.mastery == true : Forks.B(s);
        static int U(OwnedSkill s, int t) => s.up != null && t < s.up.Length ? s.up[t] : 0;
        static float QH => (1f - 0.05f * Stats.Pass("quickhands"));

        // ------------------------------------------------------------------ the numbers (Abilities reads these)

        public static float Power(OwnedSkill s, Hero h) => s.def.power * (1f + (s.def.id == "cleave" && !HeroKit.OldKnight ? Stats.WeaponDamagePerCard : 0.25f) * U(s, Dmg)) * Skills.Base(h);
        public static float Every(OwnedSkill s) => s.def.id switch
        {
            "lance" => 2.5f * (1f - 0.1f * U(s, Speed)) * QH,
            "hoarfrost" => 6f * (1f - 0.1f * U(s, Speed)) * QH,
            "witchmark" => 2.5f * (1f - 0.1f * U(s, Speed)) * QH,   // 11 Dec design: 3 -> 2.5 s
            "spikes" => 5f * (1f - 0.1f * U(s, Speed)) * QH,
            "shards" => 1f * (1f - 0.1f * U(s, Speed)) * QH,
            "bulwark" => 8f * (1f - 0.12f * U(s, Speed)) * QH,
            "gravecircle" => Abilities.CirclePulseEvery(s),
            _ => Techniques.Every(s) ?? SorcererSkills.Every(s) ?? 0f,
        };
        public static float Radius(OwnedSkill s) => s.def.id switch
        {
            "cleave" => (Stats.OldStart ? 3.6f : 3.2f) + (HeroKit.OldKnight ? 0.4f * U(s, Area) : 0f),   // round 19: 3.2 m (the start cut)
            "bulwark" => 3.5f + 0.35f * U(s, Area),
            "hoarfrost" => 4f + 0.4f * U(s, Area),
            "gravecircle" => 3f + 0.36f * U(s, Area),
            "harvest" => 3.5f + 0.35f * U(s, Area),
            "aegis" => 4f + 0.4f * U(s, Area),
            "spikes" => 1.7f + 0.15f * U(s, Area),
            _ => Techniques.Radius(s) ?? SorcererSkills.Radius(s) ?? 0f,
        };
        public static float CleaveArc(OwnedSkill s) => 178f + (HeroKit.OldKnight ? 16f * U(s, Area) : 0f);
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
        public static int CleaveEvery(OwnedSkill s) => (HeroKit.OldKnight ? s?.capstone == true :
            s?.side.Contains(Forks.B(s) ? "cleave.b.quickverdict" : "cleave.a.relentless") == true) ? 2 : 3;
        public static int LanceCount(OwnedSkill s) => (HeroKit.OldKnight && s.mastery ? 2 : 1) + Stats.ExtraProjectiles;
        public static int LancePierce(OwnedSkill s) => 3 + U(s, Count);
        public static float FrostLasts(OwnedSkill s) => 4f + 0.5f * U(s, Count);
        public static int FrostChill(OwnedSkill s) => (HeroKit.OldKnight ? s.mastery : Forks.A(s)) ? 2 : 1;
        public static int CurseJumps(OwnedSkill s) => 1 + U(s, Count);
        public static int HarvestNeed(OwnedSkill s) => 12 - 2 * U(s, Speed);
        public static float HarvestHeal(OwnedSkill s) => (0.012f + 0.003f * U(s, Count));
        public static float AegisShare(OwnedSkill s) => (0.2f + 0.05f * U(s, Count));
        public static int Spikes(OwnedSkill s) => 4 + U(s, Count);
        public static int ShardCount(OwnedSkill s) => 1 + U(s, Count) + Stats.ExtraProjectiles;
        public static int BulwarkCharges(OwnedSkill s) => Abilities.WardChargeLimit(s);

        // ------------------------------------------------------------------ stat rows (cards, the pause list, socket hover)

        static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static string Sec(float v) => N(v) + " s";
        static string M(float v) => N(v) + " m";
        static string Pct(float v) => N(v * 100f) + "%";

        /// All rows of what the skill does now, most important first. Damage is per hit; zones per second (they tick twice a second).
        public static List<StatRow> Rows(OwnedSkill s, Hero h) => Shown(RowsExact(s, h));

        // 14 Dec (lead): the rows keep exact numbers so card percentages are right; what the player sees is rounded:
        // damage to whole numbers, other decimals to one place ("22.47" read badly on the cards).
        static readonly System.Text.RegularExpressions.Regex shownNumber = new(@"\d+\.\d+");
        internal static List<StatRow> Shown(List<StatRow> rows)
        {
            foreach (var row in rows)
            {
                bool damage = row.label != null && row.label.Contains("Damage") && !row.label.Contains("Reduction");
                string Round(string text) => string.IsNullOrEmpty(text) || text.EndsWith("%") && text.StartsWith("+") || text.StartsWith("−") ? text
                    : shownNumber.Replace(text, m => float.Parse(m.Value, CultureInfo.InvariantCulture)
                        .ToString(damage ? "0" : "0.#", CultureInfo.InvariantCulture));
                row.now = Round(row.now);
                row.next = Round(row.next);
            }
            return rows;
        }

        static List<StatRow> RowsExact(OwnedSkill s, Hero h)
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
                        var move = Hero.UseTypes ? Weapons.Kind.combo[0] : null;
                        Add("Damage", N(Skills.Base(h) * (move?.dmg ?? 1f) * (1f + Stats.WeaponDamagePerCard * U(s, Dmg))));
                        Add("Attack Speed", Pct(1f + Stats.SwingSpeedPerCard * U(s, Speed)));
                        var fin = Hero.UseTypes ? Weapons.Kind.combo[2] : null;
                        Add("Finisher Damage", N(Skills.Base(h) * (fin?.dmg ?? 1.6f) * (1f + Stats.WeaponDamagePerCard * U(s, Dmg)) * (1f + Stats.FinisherPerCard * U(s, Area))));
                        if (U(s, Count) > 0) Add("Attack Speed After a Kill", Pct(1f + Stats.PressingOnPerCard * U(s, Count)));
                        Add("Reach", M(move?.reach ?? (Stats.OldStart ? 2.6f : 2.3f)));
                        if (Forks.B(s))
                        {
                            Add("Shockwave", $"Every {CleaveEvery(s)} swings");
                            Add("Shockwave Damage", N(p * .6f * (s.side.Contains("cleave.b.last") ? .8f : 1f)));
                            Add("Shockwave Reach", M(s.side.Contains("cleave.b.longreach") ? 12f : 6f));
                        }
                        if (!HasCleave(s)) break;
                    }
                    CleaveForm(s, out float cr, out float ca, out float ck, out var ct);
                    Add("Cleave Damage", N(p)); Add("Cleave", $"Every {(CleaveEvery(s) == 2 ? "2nd" : "3rd")} swing");
                    if (ct == WeaponType.Mace) Add("Quake Radius", M(cr * area));
                    else { Add("Cleave Reach", M(cr * area)); Add("Arc", N(ca) + "°"); }
                    Add("Knockback", M(Mathf.Round(ThrowMetres(ck) * 10f) / 10f));   // round 21: real metres (was the knock number)
                    if (ct == WeaponType.Axe) Add("Bleed", "30% over 3 s");
                    if (HasShockwave(s)) Add("Shockwave Damage", N(p * 0.6f));
                    break;
                }
                case "bulwark":
                    Add("Damage", N(p * 1.2f)); Add("Cooldown", Sec(Every(s))); Add("Charges", BulwarkCharges(s).ToString());
                    Add("Radius", M(Abilities.WardBurstRadius(s) * area));
                    break;
                case "lance":
                    Add("Damage", N(p * Stats.ProjectileDamage)); Add("Cooldown", Sec(Every(s))); Add("Projectiles", LanceCount(s).ToString());
                    Add("Pierce", LancePierce(s).ToString());
                    break;
                case "hoarfrost":
                    Add("Damage", $"{N(p * 2f)} per second"); Add("Cooldown", Sec(Every(s))); Add("Radius", M(Radius(s) * area * (Forks.B(s) ? .75f : 1f)));
                    Add("Duration", s.side.Contains("hoarfrost.b.stay") ? "Until recast" : Sec(FrostLasts(s)));
                    break;
                case "witchmark":
                    Add("Damage", N(p * Stats.ProjectileDamage)); Add("Cooldown", Sec(Every(s))); Add("Curse Jumps", CurseJumps(s).ToString());
                    if (HeroKit.OldKnight ? s.mastery : Forks.A(s)) Add("Projectiles", (2 + Stats.ExtraProjectiles + (s.side.Contains("witchmark.a.third") ? 1 : 0)).ToString());
                    break;
                case "gravecircle":
                    Add("Damage", $"{N(p * (Forks.B(s) ? 4f : 2f))} per second"); Add("Radius", M(Radius(s) * area));
                    if (Abilities.CirclePulses(s)) { Add("Pulse Damage", N(p * 2f)); Add("Pulse Cooldown", Sec(Every(s))); }
                    break;
                case "harvest":
                    Add("Damage", N(p)); Add("Kills to Cast", HarvestNeed(s).ToString()); Add("Radius", M(Radius(s) * area));
                    Add("Heal per Hit", Pct(HarvestHeal(s)));
                    break;
                case "aegis":
                    Add("Damage", N(p)); Add("Shield", $"{Pct(Abilities.ShieldShare(s))} of Maximum Life"); Add("Radius", M(Radius(s) * area));
                    break;
                case "spikes":
                    Add("Damage", N(p * (Forks.B(s) ? .6f : .7f))); Add("Spikes", (Spikes(s) - (Forks.B(s) ? 1 : 0)).ToString()); Add("Cooldown", Sec(Every(s)));
                    Add("Spike Radius", M(Radius(s) * area));
                    if (HeroKit.OldKnight ? s.mastery : Forks.A(s)) Add("Spike Rows", s.side.Contains("spikes.a.third") ? "3" : "2");
                    if (Forks.B(s)) Add("Waves", s.side.Contains("spikes.b.fourth") ? "4" : "3");
                    break;
                case "shards":
                    Add("Damage", N(p * Stats.ProjectileDamage)); Add("Projectiles", ShardCount(s).ToString()); Add("Cooldown", Sec(Every(s)));
                    break;
                default: r = Techniques.Rows(s, h) ?? Spells.Rows(s, h) ?? r; break;
            }
            if (Spells.Owns(s.def.id) && Spells.CastRange(s) is float range)
                Add("Range", M(range));
            return r;
        }

        // Upgrades show deltas. A new skill introduces its core stats and one detail.
        internal static List<StatRow> CardRows(OwnedSkill before, OwnedSkill after, Hero hero)
        {
            var rows = RowsExact(after, hero);
            var card = new List<StatRow>();
            if (before != null)
            {
                var prior = RowsExact(before, hero);
                foreach (var row in rows)
                {
                    var old = prior.Find(p => p.label == row.label);
                    if (old?.now == row.now) continue;
                    // 17 Dec: a sword Damage card also raises the finisher; show only the Damage line
                    if (row.label == "Finisher Damage" && rows.Any(x => x.label == "Damage" && prior.Find(p => p.label == "Damage")?.now != x.now)) continue;
                    // Some paths first expose a count that was implicitly one before the choice.
                    string oldValue = old?.now ?? (row.label is "Projectiles" or "Spike Rows" or "Waves" ? "1" : row.label == "Attack Speed After a Kill" ? "100%" : "0");
                    if (after.def.id == "bolt")
                    {
                        row.label = row.label.Replace("Heavy Bolt", "Third Bolt");
                        if (Forks.B(after) && !Forks.B(before) && row.label is ("Projectiles" or "Damage per Bolt"))
                        {
                            row.label = row.label == "Projectiles" ? "Third Cast Projectiles" : "Third Bolt Damage";
                            oldValue = oldValue.Split('/').Last().Trim();
                            row.now = row.now.Split('/').Last().Trim();
                        }
                    }
                    string delta = CardDelta(row.label, oldValue, row.now);
                    if (delta != null) card.Add(new StatRow { label = row.label, now = "", next = delta });
                }
                return card;
            }
            void Select(params string[] labels)
            {
                var row = labels.Select(label => rows.Find(r => r.label == label)).FirstOrDefault(r => r != null);
                if (row != null) card.Add(row);
            }
            Select("Damage", "Damage per Bolt", "Cleave Damage");
            Select("Range", "Leap Reach", "Frost Road Length", "Radius", "Reach", "Width", "Spike Radius", "Cleave Reach", "Quake Radius");
            Select("Cooldown", "Casting Speed", "Kills to Cast", "Pulse Cooldown", "Attack Speed");
            var detail = rows.Where(r => !card.Contains(r)).OrderBy(r => r.label == "Arc").FirstOrDefault();
            if (detail != null) card.Add(detail);
            return Shown(card);
        }

        static readonly System.Text.RegularExpressions.Regex statNumber = new(@"[+-]?\d+(?:[.,]\d+)?");
        static string CardDelta(string label, string before, string after)
        {
            var a = statNumber.Match(before);
            var b = statNumber.Match(after);
            if (!a.Success || !b.Success) return null;
            decimal Number(string value) => decimal.Parse(value.Replace(',', '.'), CultureInfo.InvariantCulture);
            decimal old = Number(a.Value), change = Number(b.Value) - old;
            bool count = label is "Projectiles" or "Third Cast Projectiles" or "Bounces" or "Pierce" or "Quick Bolt Pierce" or "Split Bolt Pierce" or "Charges"
                or "Spikes" or "Glyphs" or "Stones" or "Curse Jumps" or "Targets" or "Targets per Cut" or "Frozen Targets"
                or "Cuts" or "Bonus Cuts" or "Spike Rows" or "Waves";
            if (change == 0 || !count && old == 0) return null;
            decimal amount = count ? change : decimal.Round(change * 100 / old, 0, System.MidpointRounding.AwayFromZero);
            return (amount < 0 ? "−" : "+") + System.Math.Abs(amount).ToString(CultureInfo.InvariantCulture) + (count ? "" : "%");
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

        public static OwnedSkill Clone(OwnedSkill s) => s.CopyForBattle();

        // ------------------------------------------------------------------ passives

        public class Passive { public string id, name, sub, line; public Domain? domain; public int times; public int rarity; }
        public static readonly List<Passive> Passives = new()
        {
            // r37 domains: both are general stat cards.
            new Passive { id = "whetstone", name = "Whetstone", sub = "+10% Damage", domain = null, times = 5 },
            new Passive { id = "plate", name = "Tempered Plate", sub = "+6% Damage Reduction", domain = null, times = 5 },
            new Passive { id = "reach", name = "Long Winter's Reach", sub = "+8% Area", domain = Domain.Frost, times = 5 },
            new Passive { id = "bitingcold", name = "Biting Cold", sub = "Stronger Chill", domain = Domain.Frost, times = 3 },
            new Passive { id = "keeneye", name = "Keen Eye", sub = "+5% Critical Chance", domain = Domain.Hex, times = 5 },
            new Passive { id = "cruelmark", name = "Cruel Mark", sub = "+25% Critical Damage", domain = Domain.Hex, times = 4 },
            new Passive { id = "leech", name = "Leech", sub = "+1% Life Steal", domain = Domain.Blood, times = 5 },
            new Passive { id = "fervour", name = "Fervour", sub = "+6% Attack Speed", domain = Domain.Blood, times = 5 },
            new Passive { id = "splinters", name = "Splinters", sub = "+1 Projectile", domain = Domain.Bone, times = 2, rarity = 1 },
            new Passive { id = "marrow", name = "Marrow", sub = "+10% Projectile Damage", domain = Domain.Bone, times = 5 },
            new Passive { id = "fragile", name = "Fragile Dead", sub = "+5% Damage to Brittle", domain = Domain.Bone, times = 3 },
            new Passive { id = "vigour", name = "Vigour", sub = "+12% Maximum Life", domain = null, times = 5 },
            new Passive { id = "fleet", name = "Fleet", sub = "+6% Movement Speed", domain = null, times = 4 },
            new Passive { id = "quickhands", name = "Quick Hands", sub = "+5% Cooldown Reduction", domain = null, times = 4 },
            new Passive { id = "secondwind", name = "Second Wind", sub = "+1 Flask Charge", domain = null, times = 2, rarity = 1 },
            new Passive { id = "quickstep", name = "Quickstep", sub = "-15% Roll Cooldown", domain = null, times = 3 },
        };

        /// The passive's one row: what n picks give (label, value).
        public static (string label, string value) PassiveRow(string id, int n) => id switch
        {
            "whetstone" => ("Damage", $"+{n * 10}%"),
            "plate" => ("Damage Reduction", $"+{n * 6}%"),
            "reach" => ("Area", $"+{n * 8}%"),
            "bitingcold" => ("Chill", $"+{n * 10}% Slow, +{n} s Duration"),
            "keeneye" => ("Critical Chance", $"+{n * 5}%"),
            "cruelmark" => ("Critical Damage", $"+{n * 25}%"),
            "leech" => ("Life Steal", $"+{n}%"),
            "fervour" => ("Attack Speed", $"+{n * 6}%"),
            "splinters" => ("Projectiles", $"+{n}"),
            "marrow" => ("Projectile Damage", $"+{n * 10}%"),
            "fragile" => ("Damage to Brittle", $"+{n * 5}%"),
            "vigour" => ("Maximum Life", $"+{Mathf.RoundToInt(100f * (Mathf.Pow(1.12f, n) - 1f))}%"),
            "fleet" => ("Movement Speed", $"+{n * 6}%"),
            "quickhands" => ("Cooldown Reduction", $"+{n * 5}%"),
            "secondwind" => ("Flask Charges", $"+{n}"),
            "quickstep" => ("Roll Cooldown", $"-{n * 15}%"),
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
