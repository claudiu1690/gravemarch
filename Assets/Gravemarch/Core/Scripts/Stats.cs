using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 12 (roadmap step 3): Domain points are the hero's stats. Each province held on this map pays its points;
    /// the battle reads them here. Starting numbers from the lead's table, to be tuned:
    /// The Knight-Marshal has base damage and protection. Frost +4% area and slow, Hex +3% crit and +4% curse damage, Blood +2% life steal and
    /// +3% attack speed, Bone +1 projectile per 3 points and +4% projectile damage.
    public static class Stats
    {
        public static Dictionary<Domain, int> Points = new();
        static Build CurrentBuild => GM.I?.campaign?.build ?? Battle.Build;
        public static int Pass(string id) => CurrentBuild?.PassiveCount(id) ?? 0;
        public static float StartingLife(int level) =>
            (HeroKit.Current.life + 12f * (level - 1) + Gear.Sum("life")) * Mathf.Pow(1.12f, Pass("vigour"));
        public static int StartingFlasks => 3 + Gear.SumI("flask") + Pass("secondwind");

        public static void ApplyPassive(string id)
        {
            var h = Hero.I;
            if (id == "vigour" && h) { float add = h.HpMax * 0.12f; h.HpMax += add; h.Heal(add); }
            if (id == "secondwind" && h) { h.FlasksMax++; h.RefillFlask(1); }
            PublishPassives();
        }

        public static void PublishPassives()
        {
            var lines = new List<string>(); var views = new List<PassiveView>();
            foreach (var p in SkillTracks.Passives)
            {
                int n = Pass(p.id); if (n <= 0) continue;
                lines.Add(SkillTracks.PassiveLine(p.id, n));
                views.Add(new PassiveView { id = p.id, name = p.name, line = SkillTracks.PassiveLine(p.id, n), domain = p.domain ?? Domain.Iron, noDomain = !p.domain.HasValue, icon = SkillTracks.PassiveIcon(p.id), count = n });
            }
            GameState.Passives = lines; GameState.PassiveViews = views;
        }

        /// Round 17 (build sheet, layout B): the hero's stats as ready-made rows.
        public static List<StatRow> HeroRows(Hero h)
        {
            string P(float f) => Mathf.RoundToInt(f * 100f) + "%";
            string Sg(float f) => (f >= 0 ? "+" : "") + Mathf.RoundToInt(f * 100f) + "%";
            var r = new List<StatRow>();
            void Add(string l, string v, string dom, bool changed, params string[] parts)
            {
                var src = string.Join("; ", System.Linq.Enumerable.Where(parts, x => !string.IsNullOrEmpty(x)));
                r.Add(new StatRow { label = l, now = v, next = "", domain = dom, changed = changed, atBase = !changed, source = src.Length > 0 ? src : "Your base value." });
            }
            string Pts(Domain d, float per) => Pt(d) > 0 ? $"{d} {Pt(d)} points: {Sg(per * Pt(d))}" : "";
            string Pa(string id, string name, float per) => Pass(id) > 0 ? $"{name} x{Pass(id)}: {Sg(per * Pass(id))}" : "";
            // round 19: each worn piece that gives the stat ("Rimewatch Helm: +8%")
            string Gr(string stat) => string.Join("; ", Gear.WornPieces.Where(p => GearTable.Get(p.id).Value(stat, p.rarity) != 0)
                .Select(p => $"{GearTable.Get(p.id).name}: {Gear.Value(stat, GearTable.Get(p.id).Value(stat, p.rarity))}"));
            int lv = CurrentBuild?.level ?? 1;
            // round 22 (UI: the map's Armoury showed "-"): without a hero, the values a battle would start with
            Add("Damage", Mathf.RoundToInt(h ? h.BaseDamage : 20f * (1f + DamagePerLevel * (lv - 1)) * Damage).ToString(), "", Damage > 1f || lv > 1,
                lv > 1 ? $"Level {lv}: {Sg(DamagePerLevel * (lv - 1))}" : "", HeroKit.Current.ranged ? "" : "Knight-Marshal: +8%", Pa("whetstone", "Whetstone", 0.10f), Gr("damage"));
            Add("Damage taken", P(DamageTaken), "", DamageTaken < 1f, HeroKit.Current.ranged ? "" : "Knight-Marshal: 8% less", Pa("plate", "Tempered Plate", -0.06f), Gr("taken"));
            Add("Attack speed", P(AttackSpeed), "Blood", AttackSpeed > 1f, Pts(Domain.Blood, BloodSpeed), Pa("fervour", "Fervour", 0.06f), Gr("aspeed"));
            Add("Critical hit chance", P(0.1f + Crit), "Hex", Crit > 0f, "Base 10%", Pts(Domain.Hex, HexCrit), Pa("keeneye", "Keen Eye", 0.05f), Gr("crit"));
            Add("Life steal", P(LifeSteal), "Blood", LifeSteal > 0f, Pts(Domain.Blood, BloodHeal), Pa("leech", "Leech", 0.01f), Gr("steal"));
            Add("Area", P(Area), "Frost", Area > 1f, Pts(Domain.Frost, FrostArea), Pa("reach", "Long Winter's Reach", 0.08f), Gr("area"));
            Add("Projectile damage", P(ProjectileDamage), "Bone", ProjectileDamage > 1f, Pts(Domain.Bone, BoneDamage), Pa("marrow", "Marrow", 0.10f), Gr("proj"));
            Add("Extra projectiles", "+" + ExtraProjectiles, "Bone", ExtraProjectiles > 0,
                Pt(Domain.Bone) >= ProjectileInterval ? $"Bone {Pt(Domain.Bone)} points: +{Pt(Domain.Bone) / ProjectileInterval}" : "", Pass("splinters") > 0 ? $"Splinters x{Pass("splinters")}: +{Pass("splinters")}" : "");
            Add("Life", h ? $"{Mathf.RoundToInt(h.Hp)} / {Mathf.RoundToInt(h.HpMax)}" : Mathf.RoundToInt(StartingLife(lv)).ToString(), "", h ? h.HpMax > HeroKit.Current.life + 0.5f : StartingLife(lv) > HeroKit.Current.life + 0.5f,
                lv > 1 ? $"Level {lv}: +{12L * (lv - 1)}" : "", Pass("vigour") > 0 ? $"Vigour x{Pass("vigour")}" : "", Gr("life"));
            Add("Flasks", h ? $"{h.Flasks} / {h.FlasksMax}" : StartingFlasks.ToString(), "", h ? h.FlasksMax > 3 : StartingFlasks > 3, Pass("secondwind") > 0 ? $"Second Wind x{Pass("secondwind")}: +{Pass("secondwind")}" : "", Gr("flask"));
            // The sheet renders these rows independently of the six belt tiles.
            var build = CurrentBuild;
            if (build != null)
            {
                var attack = build.attack;
                var track = SkillTracks.Get(attack);
                string effect = attack.evolved ? BuildData.Evolution(attack.def.evolution).line : attack.def.line;
                Add("Weapon attack", build.Name(attack), "", attack.level > 1 || attack.evolved,
                    $"Level {attack.level} · Upgrades {attack.Upgrades}. {effect}",
                    attack.mastery ? track?.masteryLine : "", attack.capstone ? track?.capstoneLine : "",
                    attack.def.id == "cleave" && !HeroKit.OldKnight && SkillTracks.HasShockwave(attack) ? "Each cleave sends a shockwave ahead." : "",
                    string.Join(", ", attack.runes.Select(rune => rune.name)));
            }
            // round 19: the sword's reach and foes per swing, and every Domain's points split into provinces and gear
            if (HeroKit.Current.ranged)
            {
                Add("Weapon", Weapons.Staff.name, "", false);
            }
            else if (Hero.UseTypes)
            {
                // round 20: the worn weapon's type
                var k = Weapons.Kind;
                Add("Weapon", k.name, "", false, k.line, "");
                Add("Foes per swing", OldStart ? "no limit" : $"{Weapons.Foes(k.combo[0])} (finisher {Weapons.Foes(k.combo[2])}, heavy {Weapons.Foes(k.heavy)})", "", Gear.SumI("foes") > 0, OldStart ? "" : $"Base {k.combo[0].foes}", Gr("foes"));
                Add("Reach", $"{Weapons.Reach(k.combo[0]):0.0} m", "", Gear.Sum("reach") > 0, $"Base {k.combo[0].reach:0.0} m", Gr("reach"));
            }
            else
            {
                Add("Foes per swing", OldStart ? "no limit" : $"{FoesPerSwing(false, false)} (finisher {FoesPerSwing(true, false)}, heavy {FoesPerSwing(false, true)})", "", Gear.SumI("foes") > 0, OldStart ? "" : "Base 2", Gr("foes"));
                Add("Reach", $"{SwingReach(false, false):0.0} m", "", Gear.Sum("reach") > 0, $"Base {(OldStart ? 2.6f : 2.3f):0.0} m", Gr("reach"));
            }
            var gp = Gear.DomainPoints();
            foreach (var d in BuildData.Domains)
            {
                int g = gp.TryGetValue(d, out var gv) ? gv : 0; if (Pt(d) <= 0) continue;
                Add($"{d} points", g > 0 ? $"{Pt(d)} (provinces {Pt(d) - g}, gear {g})" : Pt(d).ToString(), d.ToString(), true, Gr("domain:" + d));
            }
            return r;
        }
        public static float CritDamage => 1.5f + 0.25f * Pass("cruelmark") + Gear.Pct("critdmg");
        public static float BrittleBonus => 0.05f * Pass("fragile");
        public static float MoveSpeed => (1f + 0.06f * Pass("fleet") + Gear.Pct("move")) * ShrineGifts.Multiplier(Gift.Speed, 1.15f);

        // ---------------------------------------------------------------- round 19: gear and the start cut (brief r19_gear, section 4)
        /// -oldstart: the round-18 sword (no foe limit, reach 2.6 / 2.9 / 3.2 m, +10% damage per level, today's crowd, Cleave 3.6 m).
        public static bool OldStart => System.Environment.GetCommandLineArgs().Any(a => a == "-oldstart");
        /// Foes one swing can hit: 2, the finisher 3, the heavy 4, plus weapons ("Foes per swing"). 0 = no limit.
        public static int FoesPerSwing(bool finisher, bool heavy) => OldStart ? 0 : (heavy ? 4 : finisher ? 3 : 2) + Gear.SumI("foes") + ExtraSwingFoes;
        public static float SwingReach(bool finisher, bool heavy) => (OldStart ? (heavy ? 3.2f : finisher ? 2.9f : 2.6f) : (heavy ? 2.9f : finisher ? 2.6f : 2.3f)) + Gear.Sum("reach") + ExtraSwingReach;
        public static float DamagePerLevel => Battle.OldThreat ? 0.06f : OldStart ? 0.10f :
            HeroKit.Current == HeroKit.Knight && !HeroKit.OldKnight ? 0.085f : 0.07f;
        /// Crown of the Pale Warden: the damage bonus window after a captain, elite or Warden dies.
        public static float CrownUntil;
        static float CrownBonus => UnityEngine.Time.time < CrownUntil ? Gear.Sig("crown_pale_warden") * 0.01f : 0f;
        public static float RollRecharge => Mathf.Max(0.3f, 1f - 0.15f * Pass("quickstep"));
        public static float ChillLonger => Pass("bitingcold");
        public static int Pt(Domain d) => Points != null && Points.TryGetValue(d, out var v) ? v : 0;

        // round 17: plus the passives (Whetstone, Tempered Plate, Long Winter's Reach, Biting Cold, Keen Eye, Leech, Fervour,
        // Splinters, Marrow), added on top of the Domain points
        // round 19: plus the worn gear's lines (Gear.Pct: percent lines summed over the six slots); Points include gear points
        // The old Home roll paid two points at 4% apiece. (r37 rules: shrine gifts multiply on top)
        public const float MarshalBaseBonus = 0.08f;
        static float HeroBaseBonus => HeroKit.Current.ranged ? 0f : MarshalBaseBonus;

        // Knight lane tuning. These apply only to the weapon attack.
        public const float WeaponDamagePerCard = .12f, SwingSpeedPerCard = .08f;
        public const float SwingReachPerCard = .2f, CleaveReachPerCard = .4f, SwingArcPerCard = 12f;
        public const int SwingFoesPerCard = 1;
        static int WeaponCards(int track)
        {
            var attack = CurrentBuild?.attack;
            return !HeroKit.OldKnight && attack?.def.id == "cleave" ? attack.up[track] : 0;
        }
        public static float SwingDamage => 1f + WeaponDamagePerCard * WeaponCards(SkillTracks.Dmg);
        public static float ExtraSwingReach => SwingReachPerCard * WeaponCards(SkillTracks.Area);
        public static int ExtraSwingFoes => SwingFoesPerCard * WeaponCards(SkillTracks.Count);
        public static float ExtraSwingArc => SwingArcPerCard * WeaponCards(SkillTracks.Count);
        public static float Damage => (1f + HeroBaseBonus + 0.10f * Pass("whetstone") + Gear.Pct("damage") + CrownBonus) * ShrineGifts.Multiplier(Gift.Damage, 1.25f);
        public static float DamageTaken => (Mathf.Max(0.4f, 1f - HeroBaseBonus - 0.06f * Pass("plate") - Gear.Pct("taken"))) * ShrineGifts.Multiplier(Gift.Protection, .8f);
        public static float Area => (1f + FrostArea * Pt(Domain.Frost) + 0.08f * Pass("reach") + Gear.Pct("area")) * ShrineGifts.Multiplier(Gift.Area, 4f / 3f);
        public static float Slow => 1f + FrostSlow * Pt(Domain.Frost) + 0.10f * Pass("bitingcold");
        public static float Crit => HexCrit * Pt(Domain.Hex) + 0.05f * Pass("keeneye") + Gear.Pct("crit");
        public static float CurseDamage => HexCurse * Pt(Domain.Hex);
        public static float LifeSteal => BloodHeal * Pt(Domain.Blood) + 0.01f * Pass("leech") + Gear.Pct("steal") + (ShrineGifts.Has(Gift.Leech) ? .05f : 0f) + Techniques.CrySteal;   // step 8: War Cry
        public static float AttackSpeed => (1f + BloodSpeed * Pt(Domain.Blood) + 0.06f * Pass("fervour") + Gear.Pct("aspeed")) * ShrineGifts.Multiplier(Gift.Swings, 1.25f) * (1f + SwingSpeedPerCard * WeaponCards(SkillTracks.Speed)) * Techniques.CrySpeed;   // step 8: War Cry
        public static int ExtraProjectiles => Pt(Domain.Bone) / ProjectileInterval + Pass("splinters") + Gear.SumI("projcount");
        public static float ProjectileDamage => 1f + BoneDamage * Pt(Domain.Bone) + 0.10f * Pass("marrow") + Gear.Pct("proj");

        public const int ProjectileInterval = 3;
        const float FrostArea = .04f, FrostSlow = .04f, HexCrit = .03f, HexCurse = .04f,
            BloodHeal = .02f, BloodSpeed = .03f, BoneDamage = .04f;
        static string Percent(float scale) => Mathf.RoundToInt(scale * 100f) + "%";

        public static string Describe(Domain d, int pts) => pts <= 0 ? "" : d switch
        {
            Domain.Frost => $"+{Percent(FrostArea * pts)} area, slows {Percent(FrostSlow * pts)} stronger",
            Domain.Hex => $"+{Percent(HexCrit * pts)} critical hit chance, +{Percent(HexCurse * pts)} damage to Cursed foes",
            Domain.Blood => $"heal {Percent(BloodHeal * pts)} of the damage you deal, +{Percent(BloodSpeed * pts)} attack speed",
            Domain.Bone => $"+{Percent(BoneDamage * pts)} projectile damage" + ProjectileLine(pts / ProjectileInterval),
            _ => "no effect yet"
        };

        static string ProjectileLine(int extra) => extra <= 0 ? "" : $", +{extra} projectile" + (extra == 1 ? "" : "s");

        public static string Each(Domain d) => Describe(d, 1) +
            (d == Domain.Bone ? $". Every {ProjectileInterval} points: +1 projectile" : "");

        public static string Line()
        {
            var parts = new List<string>();
            foreach (var kv in Points) if (kv.Value > 0) parts.Add($"{kv.Key} {kv.Value}");
            return parts.Count > 0 ? string.Join(", ", parts) : "none";
        }
    }
}
