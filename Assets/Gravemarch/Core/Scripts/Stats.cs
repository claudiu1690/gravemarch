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
            (HeroKit.Current.life + 12f * (level - 1)) * Mathf.Pow(1.12f, Pass("vigour"));
        public static int StartingFlasks => Setups.FlaskCharges(3 + Pass("secondwind"));   // A8: none under the Penitent

        public static void ApplyPassive(string id)
        {
            var h = Hero.I;
            if (id == "vigour" && h) { float add = h.HpMax * 0.12f; h.HpMax += add; h.Heal(add); }
            if (id == "secondwind" && h && !Setups.PenitentOn) { h.FlasksMax++; h.RefillFlask(1); }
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
            int lv = CurrentBuild?.level ?? 1;
            // round 22 (UI: the map's Armoury showed "-"): without a hero, the values a battle would start with
            Add("Damage", Mathf.RoundToInt(h ? h.BaseDamage : 20f * (1f + DamagePerLevel * (lv - 1)) * Damage).ToString(), "", Damage > 1f || lv > 1,
                lv > 1 ? $"Level {lv}: {Sg(DamagePerLevel * (lv - 1))}" : "", HeroKit.Current.ranged ? "" : "Knight-Marshal: +8%", Pa("whetstone", "Whetstone", 0.10f));
            Add("Damage taken", P(DamageTaken), "", DamageTaken < 1f, HeroKit.Current.ranged ? "" : "Knight-Marshal: 8% less", Pa("plate", "Tempered Plate", -0.06f),
                Setups.BoneSource(Setups.Current));   // A4: the Bone setup named, no number
            Add("Attack speed", P(AttackSpeed), "Blood", AttackSpeed > 1f, Pts(Domain.Blood, BloodSpeed), Pa("fervour", "Fervour", 0.06f));
            Add("Critical hit chance", P(0.1f + Crit), "Hex", Crit > 0f, "Base 10%", Pts(Domain.Hex, HexCrit), Pa("keeneye", "Keen Eye", 0.05f));
            Add("Life steal", P(LifeSteal), "Blood", LifeSteal > 0f, Pts(Domain.Blood, BloodHeal), Pa("leech", "Leech", 0.01f));
            Add("Area", P(Area), "Frost", Area > 1f, Pts(Domain.Frost, FrostArea), Pa("reach", "Long Winter's Reach", 0.08f));
            Add("Projectile damage", P(ProjectileDamage), "Bone", ProjectileDamage > 1f, Pts(Domain.Bone, BoneDamage), Pa("marrow", "Marrow", 0.10f));
            Add("Extra projectiles", "+" + ExtraProjectiles, "Bone", ExtraProjectiles > 0,
                Pt(Domain.Bone) >= ProjectileInterval ? $"Bone {Pt(Domain.Bone)} points: +{Pt(Domain.Bone) / ProjectileInterval}" : "", Pass("splinters") > 0 ? $"Splinters x{Pass("splinters")}: +{Pass("splinters")}" : "");
            Add("Life", h ? $"{Mathf.RoundToInt(h.Hp)} / {Mathf.RoundToInt(h.HpMax)}" : Mathf.RoundToInt(StartingLife(lv)).ToString(), "", h ? h.HpMax > HeroKit.Current.life + 0.5f : StartingLife(lv) > HeroKit.Current.life + 0.5f,
                lv > 1 ? $"Level {lv}: +{12L * (lv - 1)}" : "", Pass("vigour") > 0 ? $"Vigour x{Pass("vigour")}" : "",
                RuleLine(Setups.Penitent));   // A8: "The Penitent: No flask. Each kill heals you a little."
            // A8: the Penitent has no flask, so no Flasks row (the pause STATS page then shows no flask line either)
            if (!Setups.PenitentOn)
                Add("Flasks", h ? $"{h.Flasks} / {h.FlasksMax}" : StartingFlasks.ToString(), "", h ? h.FlasksMax > 3 : StartingFlasks > 3, Pass("secondwind") > 0 ? $"Second Wind x{Pass("secondwind")}: +{Pass("secondwind")}" : "");
            // The sheet renders these rows independently of the six belt tiles.
            var build = CurrentBuild;
            if (build != null)
            {
                var attack = build.attack;
                var track = SkillTracks.Get(attack);
                var side = Forks.PickedSide(attack);
                string effect = (attack.evolved && attack.def.evolution != null ? BuildData.Evolution(attack.def.evolution)?.line : null) ?? attack.def.line;
                // A3: a Domain setup's sentence, named ("Rimebound: Your sword hits Chill foes."); hidden rules never shown
                var setup = Setups.Current;
                string setupLine = Setups.Sentence(setup) is string sentence ? $"{setup.Name}: {sentence}" : RuleLine(Setups.LoneHand);   // A8
                Add("Weapon attack", build.Name(attack), "", attack.level > 1 || attack.evolved || setupLine != "",
                    effect, side?.line ?? "",
                    attack.mastery ? track?.masteryLine : "", attack.capstone ? track?.capstoneLine : "",
                    string.Join(", ", attack.runes.Select(rune => rune.name)), setupLine);
                // A3: the Blood setup's own row ("Weapon life steal: Red Marshal 5%"); its limit stays off screen
                if (Setups.WeaponStealRow(setup, out string steal, out string stealSource))
                    Add("Weapon life steal", steal, "Blood", true, stealSource);
            }
            // round 19: the sword's reach and foes per swing, and the source of each Domain's points
            if (HeroKit.Current.ranged)
            {
                Add("Weapon", Weapons.Staff.name, "", false);
            }
            else if (Hero.UseTypes)
            {
                // round 20: the fixed weapon's type
                var k = Weapons.Kind;
                Add("Weapon", k.name, "", false, k.line, "");
                Add("Reach", $"{Weapons.Reach(k.combo[0]):0.0} m", "", false, $"Base {k.combo[0].reach:0.0} m");
            }
            else
            {
                Add("Reach", $"{SwingReach(false, false):0.0} m", "", false, $"Base {(OldStart ? 2.6f : 2.3f):0.0} m");
            }
            foreach (var d in BuildData.Domains)
            {
                if (Pt(d) <= 0) continue;
                Add($"{d} points", Pt(d).ToString(), d.ToString(), true);
            }
            return r;
        }
        /// A8: a rule setup's sentence, named, when it is the march's setup ("" otherwise). Only the player text, no number.
        static string RuleLine(string id) =>
            Setups.RulesSetup is SetupDef s && s.Id == id && Setups.RuleSentence(s) is string rule ? $"{s.Name}: {rule}" : "";
        public static float CritDamage => 1.5f + 0.25f * Pass("cruelmark");
        public static float BrittleBonus => 0.05f * Pass("fragile");
        public static float MoveSpeed => (1f + 0.06f * Pass("fleet")) * Forks.MoveSpeed;

        // ---------------------------------------------------------------- round 19: gear and the start cut (brief r19_gear, section 4)
        /// -oldstart: the round-18 sword (no foe limit, reach 2.6 / 2.9 / 3.2 m, +10% damage per level, today's crowd, Cleave 3.6 m).
        public static bool OldStart => oldStart;
        // A8: read once (it was read from the command line on every call; the setups now ask on every hit and frame)
        static readonly bool oldStart = System.Environment.GetCommandLineArgs().Any(a => a == "-oldstart");
        /// Foes one swing hits at full damage: 2, the finisher 3, the heavy 4 (the rest take Skills.SwingFalloff). Hidden: never on screen.
        public static int FoesPerSwing(bool finisher, bool heavy) => OldStart ? 0 : heavy ? 4 : finisher ? 3 : 2;
        public static float SwingReach(bool finisher, bool heavy) => OldStart ? (heavy ? 3.2f : finisher ? 2.9f : 2.6f) : heavy ? 2.9f : finisher ? 2.6f : 2.3f;
        public static float DamagePerLevel => Battle.OldThreat ? 0.06f : OldStart ? 0.10f :
            HeroKit.Current == HeroKit.Knight && !HeroKit.OldKnight ? 0.085f : 0.07f;
        /// Crown of the Pale Warden: the damage bonus window after a captain, elite or Warden dies.
        public static float CrownUntil;
        public static float RollRecharge => Mathf.Max(0.3f, 1f - 0.15f * Pass("quickstep"));
        public static float ChillLonger => Pass("bitingcold");
        public static int Pt(Domain d) => Points != null && Points.TryGetValue(d, out var v) ? v : 0;

        // round 17: plus the passives (Whetstone, Tempered Plate, Long Winter's Reach, Biting Cold, Keen Eye, Leech, Fervour,
        // Splinters, Marrow), added on top of the Domain points
        // The old Home roll paid two points at 4% apiece. (r37 rules: shrine gifts multiply on top)
        public const float MarshalBaseBonus = 0.08f;
        static float HeroBaseBonus => HeroKit.Current.ranged ? 0f : MarshalBaseBonus;

        // Knight lane tuning. These apply only to the weapon attack.
        public const float WeaponDamagePerCard = .12f, SwingSpeedPerCard = .08f;
        // 17 Dec (owner): Reach and +1 Target cards replaced by Heavier Finisher (track Area) and Pressing On (track Count)
        public const float FinisherPerCard = .25f, PressingOnPerCard = .15f;
        static int WeaponCards(int track)
        {
            var attack = CurrentBuild?.attack;
            return !HeroKit.OldKnight && attack?.def.id == "cleave" ? attack.up[track] : 0;
        }
        public static float SwingDamage => 1f + WeaponDamagePerCard * WeaponCards(SkillTracks.Dmg);
        /// Heavier Finisher: the third swing of the combo hits harder.
        public static float FinisherDamage => 1f + FinisherPerCard * WeaponCards(SkillTracks.Area);
        /// Pressing On: after a swing that kills, the next swing runs this much faster.
        public static float PressingOnSpeed => 1f + PressingOnPerCard * WeaponCards(SkillTracks.Count);
        public static float Damage => (1f + HeroBaseBonus + 0.10f * Pass("whetstone"));
        /// The floor under damage taken (hidden, never on screen): points, passives and the Bone setup's bones all stop here.
        public const float TakenFloor = 0.4f;
        static float BaseTaken => 1f - HeroBaseBonus - 0.06f * Pass("plate");
        /// A4: the Bone setup's bones held cut it too, inside the floor (Setups.BoneCut).
        public static float DamageTaken => TakenFor(BaseTaken, Setups.BoneCut);
        /// Damage taken without the bones (the bones' ledger: what they took off).
        public static float DamageTakenBare => TakenFor(BaseTaken, 0f);
        /// Damage taken from its base (Knight bonus, Tempered Plate) and the bones' cut, floored. Public: the editor tests.
        public static float TakenFor(float baseTaken, float boneCut) => Mathf.Max(TakenFloor, baseTaken - boneCut);
        public static float Area => (1f + FrostArea * Pt(Domain.Frost) + 0.08f * Pass("reach"));
        public static float Slow => 1f + FrostSlow * Pt(Domain.Frost) + 0.10f * Pass("bitingcold");
        public static float Crit => HexCrit * Pt(Domain.Hex) + 0.05f * Pass("keeneye");
        public static float CurseDamage => HexCurse * Pt(Domain.Hex);
        public static float LifeSteal => BloodHeal * Pt(Domain.Blood) + 0.01f * Pass("leech") + Techniques.CrySteal;   // step 8: War Cry
        public static float AttackSpeed => (1f + BloodSpeed * Pt(Domain.Blood) + 0.06f * Pass("fervour")) * (1f + SwingSpeedPerCard * WeaponCards(SkillTracks.Speed)) * Techniques.CrySpeed * Forks.AttackSpeed;   // step 8: War Cry
        public static int ExtraProjectiles => Pt(Domain.Bone) / ProjectileInterval + Pass("splinters");
        public static float ProjectileDamage => 1f + BoneDamage * Pt(Domain.Bone) + 0.10f * Pass("marrow");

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
