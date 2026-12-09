using System;
using System.Collections.Generic;
using System.Linq;
using Field = MarchLand.Field;
using Region = MarchLand.Region;

namespace Gravemarch.Core
{
    /// Deals the route and resolves each line against the arenas fought on the chosen path.
    internal static class MarchDeal
    {
        const string GravenHollow = "Graven Hollow";

        // review R3 (2026-12-09): use one canonical place per arena in the regular deal.
        static readonly Dictionary<Field, string> Names = new()
        {
            [Field.Harrow] = "Cold Harrow",
            [Field.Fen] = "Blackfen",
            [Field.Vesper] = "Vesper Abbey",
            [Field.Gallows] = "Gallows Heath",
            [Field.Terrace] = "Keep Terrace",
            [Field.Rime] = "Rimewatch",
            [Field.Ford] = "Redwater Ford",
            [Field.Gate] = "Redwater Gate",
            [Field.Cinderwick] = "Cinderwick",
            [Field.Scorch] = "Scorchmoor",
            [Field.Cinder] = "The Cinder Seat",
            [Field.Ring] = "The Chained Ring",
            [Field.Thornwald] = "Thornwald",
            [Field.Ironmaw] = "Ironmaw",
        };

        // These authored variants retain their named scenery in previews and on saved routes.
        static readonly Dictionary<Field, string> NamedLooks = new()
        {
            [Field.Harrow] = GravenHollow,
            [Field.Cinderwick] = "Ashfall Forge",
            [Field.Ironmaw] = "The Weighing Yard",
        };

        // Lords by Domain, two each (Campaign.LordName's names).
        static readonly Dictionary<Domain, string[]> Lords = new()
        {
            [Domain.Bone] = new[] { "Vael Marrowcrown", "Osric the Ossuary King" },
            [Domain.Frost] = new[] { "Hrimgar the Pale Warden", "Isolde Rimeheart" },
            [Domain.Hex] = new[] { "Ysolde of the Black Verdict", "Malachar Gravecant" },
            [Domain.Blood] = new[] { "Brand the Reeve", "Sanguis the Tithe-Taker" },
        };

        static readonly Dictionary<Domain, string[]> Captains = new()
        {
            [Domain.Bone] = new[] { "Aldric Barrowhand", "Edda Charnelwatch" },
            [Domain.Frost] = new[] { "Halvard of the Rime Gate", "Sigrun Hoarhelm" },
            [Domain.Hex] = new[] { "Corvin Blackbriar", "Maelis Thornwife" },
            [Domain.Blood] = new[] { "Garron Redhand", "Ottar the Flenser" },
        };

        internal static bool ForcedElite(int line) => IsEliteLine(line) &&
            (ReviewFlags.Elite == "all" || ReviewFlags.Elite == line.ToString());
        static bool IsEliteLine(int line) => line is 2 or 4 or 5 or 7;

        static string Arena(Field f) => f switch
        {
            Field.Harrow => "ColdHarrow",
            Field.Gallows => "GallowsHeath",
            Field.Fen => "Blackfen",
            Field.Vesper => "VesperAbbey",
            Field.Ford => "RedwaterFord",
            Field.Gate => "RedwaterGate",
            Field.Terrace => "KeepTerrace",
            Field.Rime => "Rimewatch",
            Field.Scorch => "Scorchmoor",
            Field.Cinder => "CinderSeat",
            Field.Cinderwick => "Cinderwick",
            Field.Ring => "ChainedRing",
            Field.Thornwald => "Thornwald",
            Field.Ironmaw => "Ironmaw",
            _ => "PaleKeep",
        };

        internal static bool IsLordLine(int line) => line is 3 or 6 or 8;

        static bool IsCinder(Domain domain) => domain is Domain.Hex or Domain.Blood;

        static Domain DomainOf(Region r) => r switch
        {
            Region.Frost => Domain.Frost, Region.Hex => Domain.Hex, Region.Blood => Domain.Blood, _ => Domain.Bone
        };

        internal readonly struct BattleOption
        {
            internal readonly string Name, Scene;
            internal readonly Field Field;
            internal readonly Domain Domain;
            internal bool Keep => Field == MarchLand.Field.Keep;
            internal string Faction => IsCinder(Domain) ? "Cinder Host" : "Pale Court";

            internal BattleOption(string name, string scene, Field field, Domain domain)
            {
                Name = name; Scene = scene; Field = field; Domain = domain;
            }

            internal MarchRun.Node Preview(int line, int seed)
            {
                line = Keep ? MarchRun.Steps : Math.Max(1, Math.Min(line, MarchRun.Steps - 1));
                string lord = IsLordLine(line) ? Lords[Domain][new Random(seed).Next(Lords[Domain].Length)] : null;
                var territory = new MarchRun.Territory
                {
                    name = Name, scene = Scene.Substring("Battle_".Length), field = (int)Field,
                    domain = Domain, cinder = IsCinder(Domain), line = line, lord = lord,
                    points = Keep ? 0 : 3, runeId = RuneBook.ForLord(lord)?.Id,
                };
                if (!Keep && ForcedElite(line))
                    SetElite(territory, 0, new HashSet<string>(), new HashSet<string>());
                return new MarchRun.Node(territory);
            }
        }

        // review R3 (2026-12-09): only the chosen path spends arenas. Redeal collisions as the next line opens.
        internal static void PrepareLine(MarchRun.Checkpoint run, int line, int seed, int paceLine = 0, BattleOption pace = default)
        {
            int approach = MarchRun.Steps - 1;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int step = 0; step < line - 1 && step < run.path.Count; step++)
                used.Add(run.deal[MarchLand.Index(step + 1, run.path[step])].scene);

            var row = run.deal.GetRange(MarchLand.Index(line, 0), MarchLand.Count[line]);
            if (line == MarchRun.Steps) return;
            Field approachField = pace.Scene != null && pace.Field == Field.Harrow ? Field.Gallows : Field.Harrow;
            if (line < approach) used.Add(Arena(approachField));
            if (line < paceLine && pace.Scene != null) used.Add(Arena(pace.Field));

            var elite = row.Find(t => t.elite);
            var forced = line == paceLine && pace.Scene != null
                ? row.FirstOrDefault(t => t.domain == pace.Domain && t.scene == Arena(pace.Field)) ??
                  row.FirstOrDefault(t => t.domain == pace.Domain)
                : null;
            if (line == paceLine && pace.Scene != null && (forced == null || !used.Add(Arena(pace.Field))))
                throw new InvalidOperationException($"{pace.Name} has no unused eligible arena on march line {line}.");
            if (forced != null) Assign(forced, pace.Field, pace.Name);

            var rng = new Random(unchecked(seed * 397 ^ line));
            var fields = Names.Keys.OrderBy(_ => rng.Next()).ToArray();
            foreach (var t in row.OrderByDescending(t => t.elite))
            {
                if (t == forced) continue;
                bool gate = line == approach && t.slot == 0;
                var region = gate ? Region.Bone : MarchLand.Layout[line][t.slot];
                var pool = MarchLand.Pool(region);
                var preferred = gate ? approachField : (Field)t.field;
                var field = pool.Contains(preferred) && used.Add(Arena(preferred)) ? preferred :
                    fields.FirstOrDefault(f => pool.Contains(f) && used.Add(Arena(f)));
                // An older route may already have spent every Bone arena before the approach.
                if (gate && field == Field.None)
                    field = fields.FirstOrDefault(f => MarchLand.FrostPool.Contains(f) && used.Add(Arena(f)));

                t.closed = field == Field.None;
                if (t.closed) continue;
                string name = gate && field == Field.Harrow ? GravenHollow :
                    !gate && field != Field.Harrow && field == (Field)t.field &&
                    NamedLooks.TryGetValue(field, out string named) && t.name == named ? named : Names[field];
                Assign(t, field, name);
            }

            var target = forced != null && ForcedElite(line) ? forced : elite;
            if (target?.closed == true)
                target = row.FirstOrDefault(t => !t.closed && CaptainAvailable(t) >= 0) ?? row.FirstOrDefault(t => !t.closed);
            if (target != null && target != elite)
            {
                if (elite != null)
                {
                    elite.elite = false;
                    elite.captain = elite.runeId = null;
                    elite.points = 3;
                }
                int captain = CaptainAvailable(target);
                SetElite(target, Math.Max(0, captain),
                    new HashSet<string>(run.deal.Where(t => t.lord != null).Select(t => t.runeId)),
                    new HashSet<string>(run.deal.Where(t => t.elite).Select(t => t.runeId)));
            }

            int CaptainAvailable(MarchRun.Territory t) => Array.FindIndex(Captains[t.domain],
                name => !run.deal.Any(other => other != elite && other.captain == name));
        }

        static void Assign(MarchRun.Territory t, Field field, string name)
        {
            t.field = (int)field;
            t.scene = Arena(field);
            t.name = name;
            t.closed = false;
        }

        internal static readonly BattleOption[] Provinces = ProvinceOptions().ToArray();
        internal static readonly BattleOption[] Battlefields = Provinces.GroupBy(p => p.Scene).Select(g => g.First()).ToArray();
        internal static BattleOption Battlefield(string scene) => Array.Find(Battlefields, p => p.Scene == scene);
        internal static BattleOption PaceBattlefield(string requested) => Array.Find(Provinces, p =>
            string.Equals(p.Name, requested, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.Scene, requested, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.Scene.Substring("Battle_".Length), requested, StringComparison.OrdinalIgnoreCase));

        static IEnumerable<BattleOption> ProvinceOptions()
        {
            foreach (var region in new[] { Region.Bone, Region.Frost, Region.Hex, Region.Blood })
                foreach (var field in MarchLand.Pool(region))
                {
                    string scene = "Battle_" + Arena(field);
                    yield return new BattleOption(Names[field], scene, field, DomainOf(region));
                    if (NamedLooks.TryGetValue(field, out string name))
                        yield return new BattleOption(name, scene, field, DomainOf(region));
                }
            yield return new BattleOption("The Pale Keep", "Battle_PaleKeep", Field.Keep, Domain.Bone);
        }

        internal static List<MarchRun.Territory> Deal(Random rng)
        {
            var deal = new List<MarchRun.Territory>();
            var lordsLeft = Lords.ToDictionary(kv => kv.Key, kv => kv.Value.OrderBy(_ => rng.Next()).ToList());
            var previousScenes = new HashSet<string>();
            for (int line = 0; line <= MarchRun.Steps; line++)
            {
                var scenes = new HashSet<string>();
                for (int slot = 0; slot < MarchLand.Count[line]; slot++)
                {
                    // Preserve the coastal demon choice on the final Lord line.
                    bool keepApproach = line == MarchRun.Steps - 1 && slot == 0;
                    var region = keepApproach ? Region.Bone : MarchLand.Layout[line][slot];
                    var domain = DomainOf(region);
                    var t = new MarchRun.Territory { line = line, slot = slot, domain = domain, cinder = IsCinder(domain) };
                    Field field;
                    if (region == Region.Camp) { field = Field.Camp; t.name = "Gallowgate"; t.scene = "PaleKeep"; }
                    else if (region == Region.Keep) { field = Field.Keep; t.name = "The Pale Keep"; t.scene = "PaleKeep"; }
                    else
                    {
                        if (keepApproach)
                        {
                            field = Field.Harrow;
                            t.name = GravenHollow;
                        }
                        else
                        {
                            var pool = MarchLand.Pool(region).Where(f => f != Field.Harrow && !scenes.Contains(Arena(f)))
                                .OrderBy(f => previousScenes.Contains(Arena(f))).ThenBy(_ => rng.Next()).ToArray();
                            field = pool.FirstOrDefault();
                            t.closed = field == Field.None;
                            t.name = t.closed ? "" : Names[field];
                        }
                        t.scene = Arena(field);
                        t.points = 3;
                        if (IsLordLine(line))
                        {
                            var names = lordsLeft[t.domain];
                            t.lord = names[0];
                            names.RemoveAt(0);
                            t.runeId = RuneBook.ForLord(t.lord)?.Id;
                        }
                    }
                    t.field = (int)field;
                    if (!t.closed) scenes.Add(t.scene);
                    deal.Add(t);
                }
                previousScenes = scenes;
            }
            var lordRunes = new HashSet<string>(deal.Where(t => t.lord != null).Select(t => t.runeId));
            var eliteRunes = new HashSet<string>();
            var captainCount = Captains.Keys.ToDictionary(d => d, _ => 0);
            foreach (var pair in new[] { new[] { 2, 4 }, new[] { 5, 7 } })
            {
                var forced = pair.Where(ForcedElite).ToArray();
                if (Gear.EnemyTier >= 2 || forced.Length == 2)
                    foreach (int line in pair) PickElite(new[] { line });
                else PickElite(forced.Length == 0 ? pair : forced);
            }
            return deal;

            void PickElite(int[] lines)
            {
                var open = deal.Where(t => !t.closed && lines.Contains(t.line) && captainCount[t.domain] < Captains[t.domain].Length).ToArray();
                if (open.Length == 0) throw new InvalidOperationException($"No arena for the elite on line {string.Join("/", lines)}.");
                var pick = open[rng.Next(open.Length)];
                SetElite(pick, captainCount[pick.domain]++, lordRunes, eliteRunes);
            }
        }

        static void SetElite(MarchRun.Territory pick, int nameIndex, HashSet<string> lordRunes, HashSet<string> eliteRunes)
        {
            var rune = RuneBook.OfDomain(pick.domain).Where(r => !RuneBook.Owns(r.Id))
                .OrderBy(r => lordRunes.Contains(r.Id)).ThenBy(r => eliteRunes.Contains(r.Id)).FirstOrDefault();
            pick.elite = true;
            pick.captain = Captains[pick.domain][nameIndex];
            pick.runeId = rune?.Id;
            pick.points = rune == null ? 3 : 0;
            if (rune != null) eliteRunes.Add(rune.Id);
        }

        internal static string Describe(IEnumerable<MarchRun.Territory> deal) =>
            string.Join("; ", deal.Where(t => t.line > 0).Select(t =>
                $"L{t.line}.{t.slot} {t.name} ({(Field)t.field}, {t.domain}, {t.scene}" +
                $"{(t.closed ? ", no unused arena" : t.elite ? ", elite " + t.captain : t.lord == null ? "" : ", Lord " + t.lord)}" +
                $"{(t.runeId == null ? "" : ", rune " + t.runeId)}, +{t.points})"));
    }
}
