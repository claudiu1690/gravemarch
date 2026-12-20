using System;
using System.Collections.Generic;
#if GM_DEBUG
using System.IO;
#endif
using System.Linq;
using Field = MarchLand.Field;
using Region = MarchLand.Region;

namespace Gravemarch.Core
{
    /// Deals the road and resolves each battle against the fields already fought.
    internal static class MarchDeal
    {
        const string GravenHollow = "Graven Hollow";
        const int KeepApproach = MarchLand.Lines - 1;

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

        /// Deeds (A1, 18 Dec): every Captain the deal can name, for "Defeat all eight Captains".
        internal static readonly IReadOnlyList<string> CaptainNames =
            Array.AsReadOnly(Captains.Values.SelectMany(names => names).Distinct().ToArray());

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

            internal MarchRun.Node Preview(int battle, int seed)
            {
                int step = Keep ? MarchRun.Steps - 1 : Math.Clamp(battle - 1, 0, MarchRun.Steps - 2);
                int line = MarchRun.RowAt(step);
                string lord = IsLordLine(line) ? Lords[Domain][new Random(seed).Next(Lords[Domain].Length)] : null;
                var territory = new MarchRun.Territory
                {
                    name = Name, scene = Scene.Substring("Battle_".Length), field = (int)Field,
                    domain = Domain, cinder = IsCinder(Domain), line = line, lord = lord,
                    runeId = RuneBook.ForLord(lord)?.Id,
                };
                if (!Keep && ForcedElite(line))
                    SetElite(territory, 0, new HashSet<string>(), new HashSet<string>());
                return new MarchRun.Node(territory, step);
            }
        }

        static int FieldBit(Field field) => 1 << (int)field;
        static Region RegionAt(int row, int slot) =>
            row == KeepApproach && slot == 0 ? Region.Bone : MarchLand.Layout[row][slot];

        // Search the remaining visits using the baked territory regions. Only a chosen field is spent.
        sealed class Road
        {
            readonly int[][] pools = new int[MarchLand.Lines + 1][];
            readonly Dictionary<(int step, int used, int taken), bool> reachable = new();

            internal Road(int paceRow = 0, int paceSlot = -1, Field paceField = Field.None)
            {
                // The existing pace proof can ask to fight Cold Harrow early.
                Field approach = paceField == Field.Harrow ? Field.Gallows : Field.Harrow;
                for (int row = 1; row <= MarchLand.Lines; row++)
                {
                    pools[row] = new int[MarchLand.Count[row]];
                    for (int slot = 0; slot < pools[row].Length; slot++)
                    {
                        int pool = 0;
                        foreach (var field in MarchLand.Pool(RegionAt(row, slot))) pool |= FieldBit(field);
                        int unavailable = FieldBit(approach);
                        if (row <= paceRow) unavailable |= FieldBit(paceField);
                        pools[row][slot] = row == KeepApproach && slot == 0 ? FieldBit(approach) :
                            row == paceRow && slot == paceSlot ? FieldBit(paceField) : pool & ~unavailable;
                    }
                }
            }

            internal int Fields(int row, int slot) => pools[row][slot];

            internal bool After(int step, int used, int taken, int slot, int field)
            {
                int next = step + 1;
                if (next == MarchRun.Steps) return true;
                int nextTaken = MarchRun.RowAt(next) == MarchRun.RowAt(step) ? taken | (1 << slot) : 0;
                return CanFinish(next, used | field, nextTaken);
            }

            internal bool CanFinish(int step, int used, int taken)
            {
                var key = (step, used, taken);
                if (reachable.TryGetValue(key, out bool possible)) return possible;
                int row = MarchRun.RowAt(step);
                var sites = pools[row];
                // Preserve both Lord choices at the approach to the Keep.
                if (row == KeepApproach && sites.Any(pool => (pool & ~used) == 0))
                    return reachable[key] = false;
                for (int slot = 0; slot < sites.Length; slot++)
                {
                    if ((taken & (1 << slot)) != 0) continue;
                    for (int fields = sites[slot] & ~used; fields != 0; fields &= fields - 1)
                        if (After(step, used, taken, slot, fields & -fields))
                            return reachable[key] = true;
                }
                return reachable[key] = false;
            }
        }

        internal static void PrepareStep(MarchRun.Checkpoint run, int step, int seed, int paceRow = 0, BattleOption pace = default)
        {
            int row = MarchRun.RowAt(step);
            if (row == MarchLand.Lines) return;
            var sites = run.deal.GetRange(MarchLand.Index(row, 0), MarchLand.Count[row]);
            int used = 0, taken = 0;
            foreach (var visit in run.road)
            {
                used |= FieldBit((Field)MarchRun.TerritoryAt(run, visit).field);
                if (visit.row == row) taken |= 1 << visit.slot;
            }

            int paceSlot = -1;
            if (pace.Scene != null)
            {
                var paceSites = run.deal.GetRange(MarchLand.Index(paceRow, 0), MarchLand.Count[paceRow]);
                paceSlot = paceSites.FindIndex(t => t.domain == pace.Domain && t.field == (int)pace.Field);
                if (paceSlot < 0) paceSlot = paceSites.FindIndex(t => t.domain == pace.Domain);
                if (paceSlot < 0)
                    throw new InvalidOperationException($"{pace.Name} has no eligible territory on map row {paceRow}.");
            }
            var road = new Road(paceRow, paceSlot, pace.Field);
            if (!road.CanFinish(step, used, taken))
                throw new InvalidOperationException($"Battle {step + 1} of {MarchRun.Steps} has no complete road to the Keep.");

            var rng = new Random(unchecked(seed * 397 ^ step));
            var fields = Names.Keys.OrderBy(_ => rng.Next()).ToArray();
            int dealt = 0;
            foreach (var t in sites.OrderByDescending(t => t.elite))
            {
                if ((taken & (1 << t.slot)) != 0) continue;
                int available = road.Fields(row, t.slot) & ~(used | dealt);
                var field = fields.OrderByDescending(f => (int)f == t.field).FirstOrDefault(f =>
                    (available & FieldBit(f)) != 0 && road.After(step, used, taken, t.slot, FieldBit(f)));
                t.closed = field == Field.None;
                if (t.closed) continue;
                dealt |= FieldBit(field);
                string name = row == paceRow && t.slot == paceSlot ? pace.Name :
                    field == Field.Harrow ? GravenHollow : Names[field];
                Assign(t, field, name);
            }
            PrepareCaptains(run, step, sites, taken, row == paceRow ? paceSlot : -1);
        }

        static void PrepareCaptains(MarchRun.Checkpoint run, int step, List<MarchRun.Territory> sites, int taken, int paceSlot)
        {
            if (!sites.Any(t => t.elite)) return;
            bool Fought(MarchRun.Territory t) => (taken & (1 << t.slot)) != 0;
            int row = MarchRun.RowAt(step);
            var remaining = sites.Where(t => !Fought(t)).ToArray();
            var open = remaining.Where(t => !t.closed);
            var targets = new HashSet<MarchRun.Territory>();
            if (!sites.Any(t => t.elite && Fought(t)))
            {
                if (MarchRun.RowAt(step + 1) != row) targets.UnionWith(open);
                else
                {
                    var target = open.FirstOrDefault(t => t.slot == paceSlot && ForcedElite(row)) ??
                        open.FirstOrDefault(t => t.elite) ?? open.FirstOrDefault();
                    if (target != null) targets.Add(target);
                }
            }
            foreach (var t in remaining)
                if (t.elite && !targets.Contains(t))
                {
                    t.elite = false;
                    t.captain = t.runeId = null;
                }
            var lordRunes = new HashSet<string>(run.deal.Where(t => t.lord != null).Select(t => t.runeId));
            var eliteRunes = new HashSet<string>(run.deal.Where(t => t.elite).Select(t => t.runeId));
            var foughtCaptains = new HashSet<string>(run.road.Select(v => MarchRun.TerritoryAt(run, v).captain));
            foreach (var target in remaining.Where(t => targets.Contains(t)))
            {
                if (target.elite && !foughtCaptains.Contains(target.captain)) continue;
                int index = Array.FindIndex(Captains[target.domain], name => !foughtCaptains.Contains(name));
                SetElite(target, Math.Max(0, index), lordRunes, eliteRunes);
            }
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

        internal static List<MarchRun.Territory> Deal(Random rng, bool? storm = null, bool sorcerer = false)
        {
            if (!new Road().CanFinish(0, 0, 0))
                throw new InvalidOperationException("The territory map has no complete road to the Keep.");
            var deal = new List<MarchRun.Territory>();
            var lordsLeft = Lords.ToDictionary(kv => kv.Key, kv => kv.Value.OrderBy(_ => rng.Next()).ToList());
            var previousScenes = new HashSet<string>();
            for (int line = 0; line <= MarchLand.Lines; line++)
            {
                var scenes = new HashSet<string>();
                for (int slot = 0; slot < MarchLand.Count[line]; slot++)
                {
                    // Preserve the coastal demon choice on the final Lord line.
                    bool keepApproach = line == KeepApproach && slot == 0;
                    var region = RegionAt(line, slot);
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
                if ((storm ?? Gear.EnemyTier >= 2) || forced.Length == 2)
                    foreach (int line in pair) PickElite(new[] { line });
                else PickElite(forced.Length == 0 ? pair : forced);
            }
            foreach (int row in new[] { 2, 4 })
            {
                var domains = MarchSpoils.TagDomains(row, sorcerer).OrderBy(_ => rng.Next()).ToArray();
                for (int slot = 0; slot < domains.Length; slot++)
                    deal[MarchLand.Index(row, slot)].spoilSkillDomain = domains[slot];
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
            if (rune != null) eliteRunes.Add(rune.Id);
        }

#if GM_DEBUG
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void DealTestFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int flag = Array.FindIndex(args, arg => arg.Equals("-dealtest", StringComparison.OrdinalIgnoreCase));
            if (flag < 0) return;
            int save = Array.FindIndex(args, arg => arg.Equals("-savedir", StringComparison.OrdinalIgnoreCase));
            if (save < 0 || save + 1 >= args.Length || args[save + 1].StartsWith("-"))
            {
                UnityEngine.Debug.LogError("[March] Supply -savedir <directory> with -dealtest.");
                Environment.Exit(2);
                return;
            }

            try
            {
                string folder = Directory.CreateDirectory(args[save + 1]).FullName;
                bool passed;
                using (var report = File.CreateText(Path.Combine(folder, "dealtest.txt")))
                {
                    if (flag + 1 >= args.Length || !int.TryParse(args[flag + 1], out int count) || count < 1)
                    {
                        report.WriteLine("FAIL T1: Supply a positive seed count with -dealtest.");
                        passed = false;
                    }
                    else passed = RunDealTest(count, report);
                }
                Environment.Exit(passed ? 0 : 1);
            }
            catch (Exception error)
            {
                UnityEngine.Debug.LogError("[March] Deal test failed: " + error.Message);
                Environment.Exit(2);
            }
        }

        internal static bool RunDealTest(int count, TextWriter report)
        {
            bool passed = true;
            string hero = HeroKit.Current.id;
            try
            {
                foreach (bool storm in new[] { false, true })
                {
                    string mode = storm ? "Storm" : "Night";
                    int failures = 0;
                    for (int seed = 0; seed < count; seed++)
                        try { WalkDeal(seed, storm); }
                        catch (Exception error)
                        {
                            failures++;
                            report.WriteLine($"FAIL T1 {mode}, seed {seed}: {error.Message}");
                        }
                    passed &= failures == 0;
                    report.WriteLine($"{(failures == 0 ? "PASS" : "FAIL")} T1 {mode}: {count - failures}/{count} marches, 14 battles, no repeated fields or empty rows, 5 Lords, {(storm ? 4 : 2)} Captains. " +
                        "Opening skill choices and row 2/4 skill tags and offers checked for both heroes.");
                }
            }
            finally { HeroKit.Set(hero); }
            return passed;
        }

        static void WalkDeal(int seed, bool storm)
        {
            int[] expectedRows = { 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 8, 9 };
            var run = new MarchRun.Checkpoint { deal = Deal(new Random(seed), storm) };
            HeroKit.Set(HeroKit.Sorcerer.id);
            CheckSkillSpoils(new MarchRun.Checkpoint { deal = Deal(new Random(seed), storm, sorcerer: true) }, seed, true);
            HeroKit.Set(HeroKit.Knight.id);
            CheckSkillSpoils(run, seed, false);
            var picks = new Random(~seed);
            var fields = new HashSet<Field>();
            var lords = new HashSet<string>();
            var captainRows = new HashSet<int>();
            for (int step = 0; step < expectedRows.Length; step++)
            {
                PrepareStep(run, step, seed);
                var open = Enumerable.Range(0, MarchRun.Choices(step)).Where(slot => MarchRun.Offered(run, step, slot)).ToArray();
                int battle = step + 1;
                if (open.Length == 0)
                    throw new InvalidOperationException($"No territory offered at battle {battle}.");
                if ((battle is 4 or 10 or 13) && open.Length != 2)
                    throw new InvalidOperationException($"Battle {battle} should offer both Lords.");
                foreach (int slot in open)
                {
                    var offer = MarchRun.NodeAt(run, step, slot);
                    if (offer.Line != expectedRows[step] || fields.Contains(offer.Field))
                        throw new InvalidOperationException($"Battle {battle} offers the wrong row or a used field: {offer.Field}.");
                    if (battle == 13 && (slot == 0 ? offer.Field != Field.Harrow : offer.Domain != Domain.Blood))
                        throw new InvalidOperationException($"Unexpected Lord choice at battle {battle}.");
                }
                int chosen = open[picks.Next(open.Length)];
                var node = MarchRun.NodeAt(run, step, chosen);
                if (!fields.Add(node.Field) || node.Keep != (battle == 14))
                    throw new InvalidOperationException($"Unexpected field {node.Field} at battle {battle}.");
                if ((node.Field == Field.Harrow && battle != 13) ||
                    (node.Lord != null) != (battle is 4 or 5 or 10 or 11 or 13) ||
                    (node.Lord != null && !lords.Add(node.Lord)))
                    throw new InvalidOperationException($"Unexpected Lord or field at battle {battle}.");
                if (node.Elite && (!IsEliteLine(node.Line) || node.Captain == null || !captainRows.Add(node.Line)))
                    throw new InvalidOperationException($"Unexpected Captain at battle {battle}.");
                run.path.Add(chosen);
                run.cleared++;
                run.finished = node.Keep;
                if (!run.Valid())
                    throw new InvalidOperationException($"Invalid checkpoint after battle {battle}.");
            }
            if (!run.finished || run.road.Count != MarchRun.Steps || lords.Count != 5 || captainRows.Count != (storm ? 4 : 2) ||
                !captainRows.Any(row => row is 2 or 4) || !captainRows.Any(row => row is 5 or 7))
                throw new InvalidOperationException($"Ended with {lords.Count} Lords and {captainRows.Count} Captain rows.");
        }

        static void CheckSkillSpoils(MarchRun.Checkpoint run, int seed, bool sorcerer)
        {
            var hero = HeroKit.Current;
            foreach (int row in new[] { 2, 4 })
            {
                var domains = run.deal.Where(t => t.line == row).Select(t => t.spoilSkillDomain).ToArray();
                if (domains.Length != 3 || !new HashSet<Domain>(domains).SetEquals(MarchSpoils.TagDomains(row, sorcerer)))
                    throw new InvalidOperationException($"Row {row} has invalid skill tags for {hero.id}.");
            }
            if (!run.Valid())
                throw new InvalidOperationException($"Invalid new checkpoint for {hero.id}.");

            var build = Build.KnightMarshal();
            bool ValidSkill(SkillDef skill) => build.CanLearn(skill, fromSpoils: true) &&
                (!sorcerer || skill.id is "hoarfrost" or "glacierheart" or "witchmark" or "witchfall" or
                    "redtide" or "bloodstones" or "spikes" or "charnelskull");

            var first = MarchSpoils.SkillOffers(MarchRun.NodeAt(run, 0, 0), build, seed);
            if (first.Length != 3 || !first.Select(skill => skill.domain).SequenceEqual(MarchSpoils.OpeningSkillDomains) ||
                first.Any(skill => !ValidSkill(skill)))
                throw new InvalidOperationException($"Battle 1 has invalid skill offers for {hero.id}.");

            // Take one opening skill, then check every territory with an owned skill already in the build.
            build.LearnSkill(first[seed % first.Length], fromSpoils: true);
            foreach (var territory in run.deal.Where(t => t.line is 2 or 4))
            {
                var node = new MarchRun.Node(territory);
                var offer = MarchSpoils.SkillOffers(node, build, seed);
                if (MarchSpoils.For(node).SkillTag(build) != $"{node.SpoilSkillDomain} skill" ||
                    offer.Length is < 1 or > 3 || offer.Select(skill => skill.id).Distinct().Count() != offer.Length ||
                    offer.Any(skill => skill.domain != node.SpoilSkillDomain || !ValidSkill(skill)))
                    throw new InvalidOperationException($"Invalid {node.SpoilSkillDomain} skill offer for {hero.id} at row {node.Line}, slot {node.Slot}.");
            }

            foreach (var skill in BuildData.Skills)
                if (build.LearnSkill(skill, fromSpoils: true) && build.skills.Count == Build.MaxSlots) break;
            var tagged = MarchRun.NodeAt(run, 1, 0);
            if (MarchSpoils.For(tagged).SkillTag(build) != "No free slot" || MarchSpoils.SkillOffers(tagged, build, seed).Length != 0)
                throw new InvalidOperationException($"A full {hero.id} build still has a skill offer.");
        }
#endif

        // Domain points polish (2026-12-09)
        internal static string Describe(IEnumerable<MarchRun.Territory> deal) =>
            string.Join("; ", deal.Where(t => t.line > 0).Select(t =>
                $"L{t.line}.{t.slot} {t.name} ({(Field)t.field}, {t.domain}, {t.scene}" +
                $"{(t.closed ? ", no unused arena" : t.elite ? ", elite " + t.captain : t.lord == null ? "" : ", Lord " + t.lord)}" +
                $"{(t.runeId == null ? "" : ", rune " + t.runeId)}, +{MarchSpoils.For(new MarchRun.Node(t)).points})"));
    }
}
