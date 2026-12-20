// Owner: stream A (Deeds + Setups, round A1, 18 Dec). Every Deed of the game, built from the game's own data:
// Path rows from ForkData (Forks.Defs) and BuildData's skills, Lord rows from RuneBook's Lords, Lord-win rows from
// KnightLooks' milestones, Domain rows from BuildData.Dominions and Captains from MarchDeal. Nothing here is a typed
// list of names, and the total is counted, never written down.
// Ids are stable strings (later Steam achievements map to them): never rename one once it has shipped.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Gravemarch.Core
{
    public enum DeedKind { Path, Lord, LordWins, Domain, Feat }

    public sealed class DeedDef
    {
        public string Id;
        public DeedKind Kind;
        /// "knight" or "sorcerer" for a Deed done with that hero only; "" when either hero counts.
        public string Hero = "";
        /// The row's one sentence (words already on screen; no hidden combat rule).
        public string Sentence;

        // Path rows
        public string SkillId, SkillName, PathName;
        public ForkSide Side;
        /// The Domain banner a Path row sits on. NoDomain: the hero's Domain-free skills (Weapon Attack, Staff Bolt, Bulwark).
        public Domain Domain;
        public bool NoDomain;

        // Domain rows: 3, 6 or 9. Lord-win rows: the look index the row opens (1 .. KnightLooks.LastIndex).
        public int Rank;
        // Lord-win rows: Lord wins needed with that hero (KnightLooks.WinsForIndex).
        public int Wins;
        // Lord rows
        public string Lord, RuneId;

        /// Feats only: the rule setup this Deed opens ("penitent", "lonehand"); null otherwise.
        /// A Path row opens its hero's Domain setup when it is the first done on its banner (worked out, not stored).
        public string OpensSetup;
        /// Lord-win rows: the look index they open (the looks they open today); -1 otherwise.
        public int OpensLook = -1;
        /// Rows that wait for the Storm (the Storm feats). The lock sentence says why, in words used today.
        public bool StormLocked;
        public string LockSentence;
    }

    public static class DeedsCatalogue
    {
        public const string Knight = "knight", Sorcerer = "sorcerer";
        public static readonly string[] Heroes = { Knight, Sorcerer };

        // Rule setups the Feats open (ids shared with Setups.cs, round A2).
        public const string PenitentSetup = "penitent", LoneHandSetup = "lonehand";

        // Feat ids
        public const string FeatRunes = "feat.runes", FeatCaptains = "feat.captains", FeatThreePaths = "feat.threepaths",
            FeatTwoNines = "feat.twonines", FeatNoSockets = "feat.nosockets", FeatNoFlask = "feat.noflask",
            FeatBothAttackPaths = "feat.bothattackpaths";
        public static string FeatRegent(string hero) => "feat.regent." + hero;
        public static string FeatStorm(string hero) => "feat.storm." + hero;

        public static string PathId(string hero, string skillId, ForkSide side) =>
            $"path.{hero}.{skillId}.{(side == ForkSide.A ? "a" : "b")}";
        public static string LordId(string runeId) => "lord." + runeId.ToLowerInvariant();
        public static string LordWinsId(string hero, int lookIndex) => $"lordwins.{hero}.{lookIndex}";
        public static string DomainId(Domain domain, int rank) => $"domain.{domain.ToString().ToLowerInvariant()}.{rank}";

        static List<DeedDef> all;
        static Dictionary<string, DeedDef> byId;

        public static IReadOnlyList<DeedDef> All { get { Ensure(); return all; } }
        public static int Count => All.Count;
        public static DeedDef Find(string id)
        {
            Ensure();
            return id != null && byId.TryGetValue(id, out var deed) ? deed : null;
        }

        public static IEnumerable<DeedDef> OfKind(DeedKind kind) => All.Where(d => d.Kind == kind);
        public static IEnumerable<DeedDef> PathsFor(string hero) => All.Where(d => d.Kind == DeedKind.Path && d.Hero == hero);

        /// One Domain banner of one hero: its Path rows (noDomain = the Domain-free skills' rows).
        public static IEnumerable<DeedDef> Banner(string hero, Domain domain, bool noDomain = false) =>
            PathsFor(hero).Where(d => d.NoDomain == noDomain && (noDomain || d.Domain == domain));

        /// Rows a hero filter shows ("Knight-Marshal" / "Sorcerer"): that hero's rows plus the rows either hero counts.
        public static IEnumerable<DeedDef> For(string hero) => All.Where(d => d.Hero == "" || d.Hero == hero);

        public static string HeroName(string hero) => hero == Sorcerer ? HeroKit.Sorcerer.name : HeroKit.Knight.name;
        public static string AttackId(string hero) => hero == Sorcerer ? HeroKit.Sorcerer.attackId : HeroKit.Knight.attackId;

        /// The main attack's player name: the hero's weapon ("Greatsword", "Staff Bolt"), as the setup picker says it. The skill
        /// list's own name ("Weapon Attack") stays the damage ledger's key and is never shown on the Deeds screens.
        public static string WeaponName(string hero) => hero == Sorcerer ? "Staff Bolt" : "Greatsword";

        /// A skill's player name on the Deeds and setup screens: the weapon's name for either hero's main attack.
        public static string SkillTitle(string skillId)
        {
            if (skillId == HeroKit.Knight.attackId) return WeaponName(Knight);
            if (skillId == HeroKit.Sorcerer.attackId) return WeaponName(Sorcerer);
            return BuildData.Skill(skillId)?.name ?? "";
        }

        /// Captains named by the march deal (MarchDeal), in deal order.
        public static IReadOnlyList<string> Captains => MarchDeal.CaptainNames;

        static void Ensure()
        {
            if (all != null) return;
            var list = new List<DeedDef>();
            foreach (string hero in Heroes) AddPaths(list, hero);
            AddLords(list);
            foreach (string hero in Heroes) AddLordWins(list, hero);
            AddDomains(list);
            AddFeats(list);
            var ids = new Dictionary<string, DeedDef>(StringComparer.Ordinal);
            foreach (var deed in list)
            {
                if (ids.ContainsKey(deed.Id)) throw new InvalidOperationException("Two Deeds share the id " + deed.Id);
                ids.Add(deed.Id, deed);
            }
            byId = ids;
            all = list;
        }

        static void AddPaths(List<DeedDef> list, string hero)
        {
            string attack = AttackId(hero);
            foreach (var fork in Forks.Defs)
            {
                // Straight from the skill list: BuildData.Skill() swaps in the legacy Knight's cleave under -oldknight.
                var skill = BuildData.Skills.Find(s => s.id == fork.skill);
                if (skill == null || (skill.hero != "" && skill.hero != hero)) continue;
                foreach (var side in new[] { ForkSide.A, ForkSide.B })
                {
                    var path = side == ForkSide.A ? fork.a : fork.b;
                    if (path == null || path.cards == null || path.cards.Length == 0 || string.IsNullOrEmpty(path.name)) continue;
                    // The main attack's row names the Path's final card when it has one ("Finish Earthshaker.").
                    bool mainAttack = skill.id == attack;
                    string named = mainAttack && path.last != null ? path.last.name : path.name;
                    list.Add(new DeedDef
                    {
                        Id = PathId(hero, skill.id, side), Kind = DeedKind.Path, Hero = hero,
                        SkillId = skill.id, SkillName = mainAttack ? WeaponName(hero) : skill.name, PathName = path.name, Side = side,
                        Domain = skill.domain, NoDomain = skill.noDomain,
                        Sentence = mainAttack ? $"Finish {named}." : $"Finish {path.name} on {skill.name}.",
                    });
                }
            }
        }

        static void AddLords(List<DeedDef> list)
        {
            foreach (var rune in RuneBook.All)
            {
                if (string.IsNullOrEmpty(rune.Lord)) continue;
                list.Add(new DeedDef
                {
                    Id = LordId(rune.Id), Kind = DeedKind.Lord, Lord = rune.Lord, RuneId = rune.Id, Domain = rune.Domain,
                    Sentence = $"Defeat {rune.Lord}.",
                });
            }
        }

        static void AddLordWins(List<DeedDef> list, string hero)
        {
            for (int index = 1; index <= KnightLooks.LastIndex; index++)
            {
                int wins = KnightLooks.WinsForIndex(index);
                list.Add(new DeedDef
                {
                    Id = LordWinsId(hero, index), Kind = DeedKind.LordWins, Hero = hero, Rank = index, Wins = wins,
                    OpensLook = index,
                    Sentence = wins == 1 ? $"Defeat a Lord as the {HeroName(hero)}."
                        : $"Defeat {wins} Lords as the {HeroName(hero)}.",
                });
            }
        }

        static void AddDomains(List<DeedDef> list)
        {
            foreach (var bonus in BuildData.Dominions)
            {
                if (bonus == null || string.IsNullOrEmpty(bonus.name)) continue;
                list.Add(new DeedDef
                {
                    Id = DomainId(bonus.domain, bonus.rank), Kind = DeedKind.Domain, Domain = bonus.domain, Rank = bonus.rank,
                    Sentence = $"Earn {bonus.name}.",
                });
            }
        }

        static void AddFeats(List<DeedDef> list)
        {
            foreach (string hero in Heroes)
                list.Add(Feat(FeatRegent(hero), $"Defeat the Pale Regent as the {HeroName(hero)}.", hero));
            foreach (string hero in Heroes)
            {
                var storm = Feat(FeatStorm(hero), $"Defeat the Pale Regent in the Storm as the {HeroName(hero)}.", hero);
                storm.StormLocked = true;
                storm.LockSentence = "Defeat the Pale Regent to open the Storm.";
                list.Add(storm);
            }
            list.Add(Feat(FeatRunes, $"Own all {Number(RuneBook.All.Count)} runes."));
            list.Add(Feat(FeatCaptains, $"Defeat all {Number(Captains.Count)} Captains."));
            list.Add(Feat(FeatThreePaths, "Finish three Paths in one march."));
            list.Add(Feat(FeatTwoNines, "Reach 9 points in two Domains in one march."));
            list.Add(Feat(FeatNoSockets, "Win a march with both rune sockets empty."));
            var noFlask = Feat(FeatNoFlask, "Win a march without drinking a flask.");
            noFlask.OpensSetup = PenitentSetup;
            list.Add(noFlask);
            var bothPaths = Feat(FeatBothAttackPaths, "Finish both Paths of your main attack.");
            bothPaths.OpensSetup = LoneHandSetup;
            list.Add(bothPaths);
        }

        static DeedDef Feat(string id, string sentence, string hero = "") =>
            new DeedDef { Id = id, Kind = DeedKind.Feat, Hero = hero, Sentence = sentence };

        static string Number(int n) => n switch
        {
            2 => "two", 3 => "three", 4 => "four", 5 => "five", 6 => "six", 7 => "seven", 8 => "eight", 9 => "nine",
            10 => "ten", 11 => "eleven", 12 => "twelve", _ => n.ToString()
        };

        /// True when the hero has finished every Path on this banner (the setup's own look then opens, round B3).
        public static bool BannerFull(string hero, Domain domain, Func<string, bool> done) =>
            Banner(hero, domain).All(d => done(d.Id)) && Banner(hero, domain).Any();

        /// True when the hero has finished at least one Path on this banner (that hero's Domain setup is open, round A2).
        public static bool BannerStarted(string hero, Domain domain, Func<string, bool> done) =>
            Banner(hero, domain).Any(d => done(d.Id));
    }
}
