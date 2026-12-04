using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// The march across one region, kept in memory only (POC): which provinces are held, the hero's look,
    /// the build and the unlocked Knight appearance. Province data comes from World's ConquestMap / ProvinceAnchor when the map scene
    /// has them, otherwise from a built-in stand-in region.
    public partial class Campaign
    {
        public class Province
        {
            public string id, name, faction = "Pale Court", site = "Muster", battleScene, battle = "Hold";
            public bool forcedMarch;   // autotest only: a March battle on Cold Harrow before World's march scene exists
            public Domain domain; public bool held, stronghold, start; public string[] neighbours = new string[0];
            public Vector3 mapPos;
            // round 12 (step 3): the province's kind and its rolled Domain-point reward, shown on the map before attacking
            public string kind = "Treasure", lordName = "";
            public Domain pointsA, pointsB; public int amountA, amountB; public bool rolled, bFromAnchor;
            // A Warden chest is rolled once per province. The retired proof tools still
            // reference chestKey and endKeys, which are absent from the checkpoint.
            public int chestSlot = -1; public string chestKey = "", endKind = ""; public List<string> endKeys = new();
            public int skulls;
            public string army, eventName;
            [System.NonSerialized] public int packSeed, fieldDepth;
            public List<string> risksTaken = new();
            public bool chestClaimed, endClaimed, lootRolled;
            public bool reliquaryClaimed;
            public Province Clone() { var c = (Province)MemberwiseClone(); c.risksTaken = new List<string>(risksTaken); c.endKeys = new List<string>(endKeys); return c; }   // round 28: quick play
        }

        public readonly List<string> sigils = new();   // collected Lord's Sigils (by Domain id: "bone", "frost", ...)
        public string carried = "";                     // the one carried into battle
        public int mapSeed = System.Guid.NewGuid().GetHashCode();

        public HeroLook look = new();
        public int KnightLookIndex { get; private set; }
        int lordWins;
#if GM_SANDBOX
        internal void KeepSandboxLooks(Campaign previous)
        {
            if (previous == null) return;
            lordWins=previous.lordWins;
            KnightLookIndex=previous.KnightLookIndex;
        }
#endif

        internal void SetAutotestKnightLook(int index)
        {
            lordWins = KnightLooks.WinsForIndex(index);
            KnightLookIndex = index;
        }

        internal bool RecordLordWin()
        {
            lordWins++;
            int unlocked = KnightLooks.UnlockedIndex(lordWins);
            if (unlocked <= KnightLookIndex) return false;
            KnightLookIndex = unlocked;
            return true;
        }
        public Build build = Build.KnightMarshal();
        public readonly List<Province> provinces = new();
        public int taken;                                       // provinces taken this march
        // Harrowmark, round 35 option A. The last column is the same province's round-34 scene
        // when its new field has not been packaged yet. Home and the Regent use their existing paths.
        static readonly (string id, string mode, string scene, string fallback)[] Fields35 =
        {
            ("cold_harrow",    "Hold",  "Battle_ColdHarrow",   null),
            ("blackfen",       "March", "Battle_Blackfen",     null),
            ("mirewake",       "Hold",  "Battle_ColdHarrow",   null),
            ("graven_hollow",  "Hold",  "Battle_VesperAbbey",  null),
            ("rimewatch",      "Arena", "Battle_KeepTerrace",  null),
            ("hollowfane",     "Hold",  "Battle_GallowsHeath", null),
            ("hoarfell",       "March", "Battle_Rimewatch",    null),
            ("marrowgate",     "March", "Battle_Blackfen",     null),
            ("pale_causeway",  "Arena", "Battle_KeepTerrace",  null),
            ("redwater",       "March", "Battle_RedwaterGate", "Battle_Rimewatch"),
            ("cinderwick",     "March", "Battle_Cinderwick",   null),
            ("emberford",      "Hold",  "Battle_Cinderwick",   null),
            ("brandholt",      "Hold",  "Battle_GallowsHeath", null),
            ("scorchmoor",     "Hold",  "Battle_GallowsHeath", null),
            ("vesper_abbey",   "Hold",  "Battle_VesperAbbey",  null),
            ("ironmaw",        "Hold",  "Battle_VesperAbbey",  null),
            ("sanguine_stair", "March", "Battle_RedwaterGate", "Battle_Cinderwick"),
            ("cinder_seat",    "Arena", "Battle_CinderSeat",   "Battle_KeepTerrace"),
        };
        public static bool OldBattles => System.Environment.GetCommandLineArgs().Contains("-oldbattles");
        /// Round 26 (the Arena, spec sections 3 and 4): Harrowmark's three Arenas, kind Elite: Rimewatch (depth 3 of 5, Pale),
        /// the Cinder Seat (depth 4, Cinder) and the Pale Causeway (next to the Pale Keep, the boss). No Elite borders the boss
        /// on World's map, so the Pale Causeway (Lord) and Hollowfane (Elite) swap kinds: still 5 Lord, 6 Elite, 7 Treasure.
        public static readonly string[] Arenas26 = { "rimewatch", "cinder_seat", "pale_causeway" };
        public static readonly (string id, string kind)[] KindSwap26 = { ("pale_causeway", "Elite"), ("hollowfane", "Lord") };
        public const string ArenaScene = "Battle_KeepTerrace", ArenaStandIn = "Battle_ColdHarrow";
        public static bool OldArena => System.Environment.GetCommandLineArgs().Contains("-noarena");
        public bool regionTaken;
        public string lastProvince;


        // ---------------------------------------------------------------- save (JSON in persistentDataPath)

        public const int SaveVersion = 5;
        const string PreMarchSuffix = ".old_before_march";
        internal const string OldSaveSuffix = ".old_before_fixed_gear";

        [System.Serializable] class SaveHeader { public int version; }

        [System.Serializable] partial class SaveData
        {
            public int version; public string hero; public Carry carry; public HeroLook look; public int taken; public bool regionTaken; public string lastProvince;
            public int lordWins, knightLookIndex;
            public bool isMarch;
            public MarchRun.Checkpoint march;
            public List<string> held = new(), claimedChests = new(), claimedReliquaries = new();
            public List<string> sigils = new(), rolls = new(); public string carried = ""; public int mapSeed = 12345;
            public List<string> battleDomains = new();   // round 27: the last "Domains for this battle" choice
            public int[] earnedDomains; // r37 domains: thresholds earned this conquest, including socketed runes.
            public bool unlockAll;                        // round 28 (debug panel): every province can be attacked
            public List<string> skulls = new(), encounterOverrides = new();
            public List<string> provincePlans;
            public bool legacyRoads;
            public string pendingDefeat;
            public List<string> defeatGains;
        }
        List<string> pendingPlans;
        bool legacyRoads;
        List<string> pendingChests, pendingReliquaries;
        List<string> pendingRolls;
        HashSet<string> pendingHeld;

        public static string SavePathOverride;   // round 28: the debug panel's test run writes its own file, never the owner's
#if GM_SANDBOX
        public static string SavePath => Path.Combine(SandboxArena.SaveFolder, "gravemarch_save.json");
#else
        public static string SavePath => SavePathOverride ?? System.IO.Path.Combine(Application.persistentDataPath, "gravemarch_save.json");
#endif
        public static bool HasSave => Load()?.CanContinue == true;
        internal bool CanContinue => march != null ? !march.finished : GM.I && GM.I.AuditConquest;

        internal static bool IsCurrentCheckpoint(string path)
        {
            try { return File.Exists(path) && CheckpointVersion(path) == SaveVersion; }
            catch (System.Exception e) { Debug.LogWarning("[Campaign] save check failed: " + e.Message); return false; }
        }

        static int CheckpointVersion(string path) =>
            JsonUtility.FromJson<SaveHeader>(File.ReadAllText(path))?.version ?? 0;

        internal static bool ArchiveOldSaves()
        {
            bool archivedCampaign = false;
            try
            {
                string path = SavePath;
                string receipt = RegentEndingReceipt.FilePath;
                bool oldCampaign = File.Exists(path) && CheckpointVersion(path) < SaveVersion;
                // Also archive pre-v4 endings whose conquest checkpoint is missing.
                if (oldCampaign || File.Exists(receipt) && CheckpointVersion(receipt) < SaveVersion)
                {
                    ArchiveOldFile(receipt + ".tmp", PreMarchSuffix);
                    ArchiveOldFile(receipt, PreMarchSuffix);
                }
                if (oldCampaign)
                {
                    ArchiveOldFile(path + ".tmp", PreMarchSuffix);
                    ArchiveOldFile(path, PreMarchSuffix);
                    archivedCampaign = true;
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Campaign] old save archive failed: " + e.Message); }
            try { ArchiveOldFile(Gear.SavePath); }
            catch (System.Exception e) { Debug.LogWarning("[Campaign] old gear archive failed: " + e.Message); }
            return archivedCampaign;
        }

        static void ArchiveOldFile(string path, string suffix = OldSaveSuffix)
        {
            if (!File.Exists(path)) return;
            string archived = path + suffix;
            for (int copy = 2; File.Exists(archived); copy++)
                archived = $"{path}.{copy}{suffix}";
            File.Move(path, archived);
        }

        internal static void WriteCheckpoint(string path, string json)
        {
            bool replacing = File.Exists(path);
            if (replacing && !IsCurrentCheckpoint(path))
                throw new IOException("The existing save must be archived before this checkpoint can be written.");

            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            if (replacing) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public void Save()
        {
            try
            {
                WriteCheckpoint(SavePath, ToJson());
                build.bonusesChanged = false;
            }
            catch (System.Exception e) { Debug.LogWarning("[Campaign] save failed: " + e.Message); }
        }

        // A rune socket change can earn a Domain bonus while paused. Update the saved thresholds
        // without checkpointing this battle's unfinished card picks or province.
        internal void SaveEarnedDomains()
        {
            if (!build.bonusesChanged || !HasSave) return;
            try
            {
                var checkpoint = ReadCheckpoint(File.ReadAllText(SavePath));
                checkpoint.earnedDomains = build.earned;
                WriteCheckpoint(SavePath, JsonUtility.ToJson(checkpoint, true));
                build.bonusesChanged = false;
            }
            catch (System.Exception ex) { Debug.LogWarning("[Campaign] could not save Domain bonuses: " + ex.Message); }
        }

        /// Round 28 (debug panel): the save as text, so quick play can put the campaign back exactly as it was.
        public string ToJson()
        {
            {
                var d = new SaveData { version = SaveVersion, isMarch = march != null, march = march, lordWins = lordWins, knightLookIndex = KnightLookIndex, hero = HeroKit.Current.id, carry = battleEntry ?? Carry.Capture(build), look = look, taken = taken, regionTaken = regionTaken, lastProvince = lastProvince };
                d.held = provinces.Count > 0 ? provinces.Where(p => p.held).Select(p => p.id).ToList() : (pendingHeld?.ToList() ?? new List<string>());
                d.sigils = sigils.ToList(); d.carried = carried; d.mapSeed = mapSeed; d.battleDomains = battleDomains.ToList();
                d.rolls = provinces.Count > 0 ? provinces.Select(p => $"{p.id}|{p.kind}|{p.pointsA}|{p.pointsB}|{p.amountA}|{p.amountB}").ToList() : (pendingRolls ?? new List<string>());
                d.claimedChests = provinces.Count > 0 ? provinces.Where(p => p.chestClaimed).Select(p => p.id).ToList() : pendingChests;
                d.claimedReliquaries = provinces.Count > 0 ? provinces.Where(p => p.reliquaryClaimed).Select(p => p.id).ToList() : pendingReliquaries;
                WriteRunes(d);
                d.earnedDomains = build.earned; // r37 domains: preserve bonuses across rune changes and reloads.
                d.skulls = provinces.Count == 0 ? pendingSkulls ?? new List<string>() : provinces.Where(p => p.skulls > 0).Select(p => $"{p.id}|{p.skulls}").ToList();
                d.provincePlans = provinces.Count == 0 ? pendingPlans : provinces.Select(p =>
                    string.Join("|", p.id, p.army, p.eventName, string.Join(";", p.risksTaken))).ToList();
                d.legacyRoads = legacyRoads;
                d.encounterOverrides = encounterOverrides.Values.ToList();
                d.pendingDefeat = pendingDefeat;
                if (!string.IsNullOrEmpty(pendingDefeat)) d.defeatGains = skullGains.ToList();
                d.unlockAll = unlockAll;
                return JsonUtility.ToJson(d, true);
            }
        }

        static SaveData ReadCheckpoint(string json)
        {
            var d = JsonUtility.FromJson<SaveData>(json);
            if (d == null || d.version != SaveVersion)
                throw new InvalidDataException("Unsupported checkpoint version");
            if (d.hero != HeroKit.Current.id || d.carry == null)
                throw new InvalidDataException("Invalid checkpoint hero or carry");
            // JsonUtility serializes null inline classes as default instances.
            if (!d.isMarch) d.march = null;
            else if (d.march?.Valid() != true)
                throw new InvalidDataException("Invalid march state");
            return d;
        }

        public static Campaign Load() => IsCurrentCheckpoint(SavePath) ? ReadCampaign(null, SavePath) : null;
        internal static string TitleSaveSummary()
        {
            var saved = Load();
            if (saved == null || string.IsNullOrWhiteSpace(saved.look?.name)) return "";
            if (saved.march == null) return $"{saved.look.name} · {saved.pendingHeld.Count} held";
            var state = saved.march;
            return state.InBattle
                ? $"{saved.look.name} · Retry step {state.path.Count} of {MarchRun.Route.Length}"
                : $"{saved.look.name} · Step {state.cleared + 1} of {MarchRun.Route.Length}";
        }
        public static Campaign FromJson(string json) => ReadCampaign(json, null);

        static Campaign ReadCampaign(string json, string path)
        {
            try
            {
                var d = ReadCheckpoint(path != null ? File.ReadAllText(path) : json);
                var c = new Campaign { look = d.look ?? new HeroLook(), taken = d.taken, regionTaken = d.regionTaken, lastProvince = d.lastProvince, unlockAll = d.unlockAll };
                c.lordWins = Mathf.Max(0, d.lordWins);
                c.KnightLookIndex = Mathf.Clamp(d.knightLookIndex, 0, KnightLooks.LastIndex);
                d.carry.Restore(c.build);
                c.ReadRunes(d);
                c.march = d.march;
                if (c.march != null) c.RestoreMarchRoad();
                // r37 domains: old saves derive their thresholds on the first real map sync.
                if (d.earnedDomains != null)
                    foreach (var domain in BuildData.Domains)
                        if ((int)domain < d.earnedDomains.Length)
                            c.build.earned[(int)domain] = Mathf.Clamp(d.earnedDomains[(int)domain] / 3 * 3, 0, 9);
                c.pendingHeld = new HashSet<string>(d.held ?? new List<string>());
                c.pendingDefeat = c.lastLoss = d.pendingDefeat;
                if (d.defeatGains != null) c.skullGains.AddRange(d.defeatGains);
                if (d.sigils != null) c.sigils.AddRange(d.sigils);
                c.carried = d.carried ?? ""; c.mapSeed = d.mapSeed; c.pendingRolls = d.rolls;
                // r37 domains: keep an old explicit battle selection usable after retiring Iron and Ash.
                if (d.battleDomains != null) foreach (var name in d.battleDomains)
                {
                    string current = name switch { "Iron" => "Frost", "Ash" => "Blood", _ => name };
                    if (!c.battleDomains.Contains(current)) c.battleDomains.Add(current);
                }
                c.pendingPlans = d.provincePlans;
                c.legacyRoads = d.legacyRoads || d.provincePlans == null && d.rolls?.Count > 0;
                c.pendingChests = d.claimedChests;
                c.pendingReliquaries = d.claimedReliquaries;
                c.pendingSkulls = d.skulls;
                foreach (var entry in d.encounterOverrides ?? new List<string>()) c.encounterOverrides[entry.Split('|')[0]] = entry;
                return c;
            }
            catch (System.Exception e) { Debug.LogWarning("[Campaign] load failed: " + e.Message); return null; }
        }

        public Province Find(string id) => provinces.Find(p => p.id == id);

        /// Round 28 (debug panel, "Unlock all provinces"): every province not held can be attacked.
        public bool unlockAll;
        public bool Attackable(Province p)
        {
            if (p == null || p.held || regionTaken) return false;
            if (unlockAll && !p.start) return true;
            foreach (var n in p.neighbours) { var q = Find(n); if (q != null && q.held) return true; }
            return false;
        }

        /// Read World's anchors (first time) or apply our ownership to them (later visits).
        public void SyncFromMap(ConquestMap map)
        {
            var anchors = map ? map.provinces.Where(a => a).ToList() : Object.FindObjectsByType<ProvinceAnchor>(FindObjectsSortMode.None).ToList();
            if (anchors.Count == 0)
            {
                if (provinces.Count == 0)
                {
                    StandIn();
                    ExtendSmallMap();
                    foreach (var p in provinces) ApplyKindOverrides(p);
                }
                if (pendingHeld != null) { foreach (var p in provinces) p.held = p.start || pendingHeld.Contains(p.id); pendingHeld = null; }
                RollAll();
                ApplyFields();
                FinishMapRules();
                return;
            }
            // r37 domains: normalize existing scene anchors in memory, including editor renders without Awake.
            foreach (var anchor in anchors) ConquestMap.UpdateDomains(anchor);
            bool hasApproach = !legacyRoads && !OldBattles && anchors.Count == 8 && Find("mirewake") != null;
            if (provinces.Count != anchors.Count + (hasApproach ? 1 : 0) ||
                anchors.Any(a => Find(a.id) == null))
            {
                pendingHeld ??= new HashSet<string>(provinces.Where(p => p.held).Select(p => p.id)); // r37 domains: replacing stand-in anchors.
                provinces.Clear();
                foreach (var a in anchors)
                    provinces.Add(new Province
                    {
                        id = a.id, name = a.displayName, domain = a.domain, faction = a.faction, site = a.SiteName, battleScene = a.battleScene,
                        battle = string.IsNullOrEmpty(a.battle) ? "Hold" : a.battle,
                        neighbours = a.neighbours ?? new string[0], stronghold = a.isStronghold, start = a.isStart, held = a.isStart, mapPos = a.transform.position,
                    });
            }
            ExtendSmallMap();
            if (pendingHeld != null) { foreach (var p in provinces) p.held = p.start || pendingHeld.Contains(p.id); pendingHeld = null; }
            foreach (var a in anchors) ReadKind(a);

            RollAll();
            foreach (var a in anchors) { var p = Find(a.id); if (p != null) { a.SetOwner(p.held); p.mapPos = a.transform.position; if (!p.forcedMarch) { p.battle = string.IsNullOrEmpty(a.battle) ? "Hold" : a.battle; p.battleScene = a.battleScene; } } }
            ApplyFields();
            FinishMapRules();
            // GM resolves the Regent scene at attack time, including its round-27 fallback.
            bool regent = !System.Environment.GetCommandLineArgs().Contains("-oldregent");
            string SceneFor(Province p) => p.stronghold && regent
                ? (Application.CanStreamedLevelBeLoaded("Battle_PaleKeep") ? "Battle_PaleKeep" : ArenaScene)
                : p.battleScene;
            Debug.Log("[Campaign] fields: " + string.Join(", ", provinces.OrderBy(p => p.id).Select(p =>
                $"{p.id} -> {(p.start ? "Home" : p.stronghold ? "Boss" : p.battle)}/{SceneFor(p)}")));
            var clashes = new HashSet<string>();
            foreach (var p in provinces)
                foreach (var id in p.neighbours)
                {
                    var q = Find(id);
                    if (q == null || SceneFor(p) != SceneFor(q)) continue;
                    string pair = string.CompareOrdinal(p.id, id) < 0 ? p.id + "/" + id : id + "/" + p.id;
                    clashes.Add(pair + " on " + SceneFor(p));
                }
            if (clashes.Count > 0) Debug.LogWarning("[Campaign] neighbouring provinces share a scene: " + string.Join(", ", clashes.OrderBy(s => s)));
        }

        void ApplyFields(System.Func<string, bool> canLoad = null)
        {
            if (!OldBattles)
            {
                canLoad ??= Application.CanStreamedLevelBeLoaded;
                bool noArena = OldArena;
                foreach (var (id, mode, scene, fallback) in Fields35)
                {
                    var p = Find(id);
                    if (p == null || p.start || p.stronghold || p.forcedMarch || (noArena && mode == "Arena")) continue;
                    p.battle = mode;
                    p.battleScene = fallback != null && !canLoad(scene) ? fallback : scene;
                }
            }
        }

        /// A stand-in region when no map scene is loaded: World's Harrowmark table.
        void StandIn()
        {
            void Add(string id, string name, Domain d, string site, bool start, bool sh, params string[] n) =>
                provinces.Add(new Province { id = id, name = name, domain = d, site = site, start = start, held = start, stronghold = sh, neighbours = n, battleScene = "Battle_ColdHarrow", mapPos = new Vector3(provinces.Count * 6f - 15f, 0, (provinces.Count % 2) * 5f) });
            // the same region as World's maps (World/README.md section 5), used only when no map scene is loaded
            Add("gallowgate", "Gallowgate", Domain.Bone, "Muster", true, false, "cold_harrow", "blackfen");
            Add("cold_harrow", "Cold Harrow", Domain.Bone, "Crypt", false, false, "gallowgate", "blackfen", "redwater", "cinderwick");
            Add("blackfen", "Blackfen", Domain.Hex, "Shrine", false, false, "gallowgate", "cold_harrow", "rimewatch");
            Add("redwater", "Redwater Gate", Domain.Blood, "Muster", false, false, "cold_harrow", "cinderwick", "rimewatch", "vesper_abbey");
            Add("cinderwick", "Cinderwick", Domain.Blood, "Forge", false, false, "cold_harrow", "redwater", "vesper_abbey");
            Add("rimewatch", "Rimewatch", Domain.Frost, "Armoury", false, false, "blackfen", "redwater", "pale_keep");
            Add("vesper_abbey", "Vesper Abbey", Domain.Hex, "Shrine", false, false, "redwater", "cinderwick", "pale_keep");
            Add("pale_keep", "The Pale Keep", Domain.Bone, "Keep", false, true, "rimewatch", "vesper_abbey");
            // The eight-anchor fallback has six encounters. Preserve its three Lords and two
            // treasures while giving the one Elite the packaged Arena field at Rimewatch.
            foreach (var p in provinces.Where(p => !p.start && !p.stronghold))
            {
                p.kind = p.id switch { "rimewatch" => "Elite", "cinderwick" or "vesper_abbey" => "Treasure", _ => "Lord" };
                anchorKind.Add(p.id);
            }
        }

        public List<ProvinceView> Views()
        {
            int n = ProgressionDebug.Held(provinces.Count(p => p.held && !p.start)) + 1;
            return provinces.Select(p => new ProvinceView
        {
            id = p.id, name = p.name, domain = p.domain, faction = p.faction, site = p.site, held = p.held, attackable = Attackable(p),
            army = n >= 3 && !p.start ? p.army : "", armyLine = n >= 3 && !p.start ? BattlePlan.MapLine(p.army, p) : "",
            eventName = n >= 3 ? p.eventName : "", eventLine = n >= 3 ? BattlePlan.MapLine(p.eventName, p) : "",
            risks = BattlePlan.CanChoose(n, p) && !p.held ? BattlePlan.Risks.ToList() : new List<string>(),
            riskLines = BattlePlan.CanChoose(n, p) && !p.held ? BattlePlan.Risks.Select(BattlePlan.Description).ToList() : new List<string>(),
            risksTaken = n >= 6 ? p.risksTaken.ToList() : new List<string>(),
            isStronghold = p.stronghold, mapPosition = p.mapPos, battle = p.battle,
            kind = p.kind, pointsA = p.pointsA, pointsB = p.pointsB, lordName = p.lordName, depth = Depth(p),
            loot = RewardLines(p), lootChest = p.chestSlot >= 0 && !p.chestClaimed && !p.held, lootEnd = p.held ? "" : p.endKind, danger = Mathf.RoundToInt(Mathf.Max(Depth(p) - 1, 0.75f * provinces.Count(q => q.held && !q.start))) + 1,   // round 13; round 17: threat follows provinces taken
            }).ToList();
        }

        // The eight-site fallback originally contains six fights, including three Lords and an Arena.
        // Insert the existing Mirewake Hold on the Blackfen road so all four special encounters fit.
        void ExtendSmallMap()
        {
            if (legacyRoads || OldBattles || provinces.Count != 8 || Find("mirewake") != null) return;
            var near = Find("blackfen"); var far = Find("rimewatch");
            if (near == null || far == null || !near.neighbours.Contains(far.id)) return;
            var pass = new Province { id = "mirewake", name = "Mirewake", domain = Domain.Hex, site = "Crypt",
                kind = "Treasure", battle = "Hold", battleScene = "Battle_ColdHarrow", neighbours = new[] { near.id, far.id },
                mapPos = (near.mapPos + far.mapPos) * .5f };
            near.neighbours = near.neighbours.Select(n => n == far.id ? pass.id : n).ToArray();
            far.neighbours = far.neighbours.Select(n => n == near.id ? pass.id : n).ToArray();
            provinces.Add(pass); anchorKind.Add(pass.id);
        }

        // The wide map has no natural sixth layer. Close four shortcut roads at generation,
        // then move shallow encounters to legal destinations in ResolveHomeEncounters.
        void RollApproaches()
        {
            if (legacyRoads || OldBattles) return;
            void Cut(string a, string b)
            {
                var left = Find(a); var right = Find(b);
                if (left == null || right == null) return;
                left.neighbours = left.neighbours.Where(n => n != b).ToArray();
                right.neighbours = right.neighbours.Where(n => n != a).ToArray();
            }
            if (Find("cinder_seat") != null)
            {
                Cut("gallowgate", "redwater"); Cut("cold_harrow", "emberford");
                Cut("graven_hollow", "hollowfane"); Cut("marrowgate", "rimewatch");
            }
            else if (provinces.Count == 9 && Find("mirewake") != null)
            {
                string[] road = { "gallowgate", "cold_harrow", "blackfen", "mirewake", "rimewatch", "redwater", "cinderwick", "vesper_abbey" };
                foreach (var p in provinces.Where(q => !q.stronghold))
                    foreach (var id in p.neighbours.ToArray())
                        if (Find(id)?.stronghold != true && Mathf.Abs(System.Array.IndexOf(road, p.id) - System.Array.IndexOf(road, id)) != 1)
                            Cut(p.id, id);
            }
        }

        void RollProvincePlans()
        {
            foreach (var p in provinces)
            {
                p.packSeed = mapSeed ^ Hash(p.id);
                p.fieldDepth = Depth(p);
            }
            if (provinces.All(p => p.army != null)) return;
            var rng = new System.Random(mapSeed ^ 0x394a);
            var shuffled = provinces.OrderBy(p => p.id, System.StringComparer.Ordinal).OrderBy(_ => rng.Next()).ToList();
            foreach (var p in shuffled) p.army = BattlePlan.Muster;
            var free = shuffled.Where(p => !BattlePlan.FixedMuster(p)).ToList();
            var armies = new[] { BattlePlan.Guard, BattlePlan.Flood, BattlePlan.Rangers };
            for (int i = 0; i < 12; i++)
            {
                string army = armies[i % armies.Length];
                var p = free.FirstOrDefault(q => army != BattlePlan.Guard || Depth(q) >= 4);
                if (p == null) continue;
                p.army = army; free.Remove(p);
            }
            foreach (var p in shuffled)
            {
                var pool = p.battle == "Hold" ? BattlePlan.Events : new[] { BattlePlan.RunnerPacks, BattlePlan.CaptainsGuard };
                if (p.army == BattlePlan.Flood) pool = p.battle == "Hold" ? new[] { BattlePlan.SecondSurge, BattlePlan.RestlessShrine } : new[] { BattlePlan.SecondSurge };
                p.eventName = p.start || p.stronghold ? "" : pool[rng.Next(pool.Length)];
            }
            foreach (string row in pendingPlans ?? Enumerable.Empty<string>())
            {
                var f = row.Split('|');
                if (f.Length != 4 || Find(f[0]) is not Province p) continue;
                p.army = f[1]; p.eventName = f[2];
                p.risksTaken = BattlePlan.Risks.Intersect(f[3].Split(';')).ToList();
            }
            pendingPlans = null;
        }

        // ---------------------------------------------------------------- round 12: kinds, points, Sigils

        /// World's anchor may carry kind / a second Domain / amounts (step 3); read whatever fields exist, by name.
        void ReadKind(ProvinceAnchor a)
        {
            var p = Find(a.id); if (p == null) return;
            string F(params string[] names)
            {
                foreach (var n in names)
                {
                    var f = a.GetType().GetField(n);
                    if (f != null) { var v = f.GetValue(a); if (v != null && v.ToString().Length > 0) return v.ToString(); }
                }
                return null;
            }
            if (p.endClaimed) return;
            var k = F("kind", "provinceKind");
            if (k != null && k != "None") { p.kind = k; anchorKind.Add(p.id); }
            ApplyKindOverrides(p);
            var db = F("domainB", "secondDomain", "pointsB", "domain2");
            if (db != null && System.Enum.TryParse<Domain>(db, out var d2)) { if (!p.rolled) p.pointsB = d2; p.bFromAnchor = true; }   // r37 Core A: domains keeps saved rolls
            var ln = F("lordName"); if (ln != null) p.lordName = ln;
        }

        void ApplyKindOverrides(Province p)
        {
            if (!OldBattles && !OldArena)
            {
                foreach (var (sid, sk) in KindSwap26) if (sid == p.id) { p.kind = sk; anchorKind.Add(p.id); }   // round 26
                if (Arenas26.Contains(p.id)) { p.kind = "Elite"; anchorKind.Add(p.id); }   // an Arena is always an Elite (its Champion)
            }
        }

        static int Hash(string s) => ProvinceDomains.Hash(s);
        static Domain PointDomain(Domain d) => d == Domain.Ash ? Domain.Blood : d;   // Ash has no skills or stat yet: it pays Blood

        /// Kinds (placeholder until World's anchors carry them) and the rolled rewards: 2 points of the province's Domain
        /// and 0 or 1 of a second (Lords 2+1, the Boss 3+2, Home 0). Rolled once per map, saved.
        void RollAll()
        {
            var saved = new Dictionary<string, string[]>();
            if (pendingRolls != null) { foreach (var r in pendingRolls) { var f = r.Split('|'); if (f.Length == 6) saved[f[0]] = f; } pendingRolls = null; }
            string[] kinds = { "Lord", "Treasure", "Elite" };
            int idx = 0;
            foreach (var p in provinces.OrderBy(x => x.id == "cold_harrow" ? "" : x.id))
            {
                if (saved.TryGetValue(p.id, out var f))
                {
                    p.kind = f[1]; System.Enum.TryParse(f[2], out p.pointsA); System.Enum.TryParse(f[3], out p.pointsB);
                    // r37 domains: preserve the old roll amounts, ownership and loot. Home pays zero.
                    (p.pointsA, p.pointsB) = ProvinceDomains.Migrate(p.id, p.pointsA, p.pointsB);
                    int.TryParse(f[4], out p.amountA); int.TryParse(f[5], out p.amountB); p.rolled = true;
                }
                if (p.rolled)
                {
                    if (p.start) p.amountA = p.amountB = 0;
                    if (string.IsNullOrEmpty(p.lordName) && (p.kind == "Boss" || p.kind == "Lord"))
                        p.lordName = p.stronghold ? "The Pale Regent" : LordName(p, new System.Random(mapSeed ^ Hash(p.id)));
                    continue;
                }
                if (p.start) p.kind = "Home";
                else if (p.stronghold) p.kind = "Boss";
                else if (p.kind == "Treasure" && !anchorKind.Contains(p.id)) p.kind = p.id == "cold_harrow" ? "Lord" : kinds[idx++ % kinds.Length];
                var rng = new System.Random(mapSeed ^ Hash(p.id));
                (p.pointsA, p.pointsB, p.amountA, p.amountB) = ProvinceDomains.Roll(
                    p.id, p.domain, p.pointsB, p.bFromAnchor, p.kind, rng); // r37 domains
                if ((p.kind == "Lord" || p.kind == "Boss") && string.IsNullOrEmpty(p.lordName)) p.lordName = p.kind == "Boss" ? "The Pale Regent" : LordName(p, rng);
                p.rolled = true;
            }
        }
        readonly HashSet<string> anchorKind = new();

        // ---------------------------------------------------------------- rune rewards by province

        void LoadLoot()
        {
            if (pendingChests == null && pendingReliquaries == null) return;
            foreach (var p in provinces)
            {
                p.chestClaimed = pendingChests?.Contains(p.id) == true;
                p.reliquaryClaimed = pendingReliquaries?.Contains(p.id) == true;
                p.endClaimed = p.held;
            }
            pendingChests = pendingReliquaries = null;
        }

        void RollLoot()
        {
            foreach (var p in provinces)
            {
                p.endKind = p.kind switch { "Treasure" => "vault", "Elite" => "champion", "Lord" => "lord", "Boss" => "boss", _ => "" };
                if (p.lootRolled || p.kind == "Home" || p.start) continue;
                var rng = new System.Random(mapSeed ^ Hash(p.id) ^ 0x5eed);
                if (rng.NextDouble() < .5) p.chestSlot = 0; // Presence only. The chest holds a rune.
                p.lootRolled = true;
            }
        }

        public void FixFirstLoot(Province p)
        {
            if (!Gear.ItemsEnabled) return;
            if (p == null) return;
            var rng = new System.Random(mapSeed ^ 0x1f1f);
            p.chestSlot = -1; p.chestKey = "";
            p.endKind = "vault"; p.endClaimed = false; p.endKeys.Clear();
            foreach (var sl in new[] { GearSlot.Armour, GearSlot.Weapon, GearSlot.Gloves }) p.endKeys.Add(Gear.Key(Gear.Roll(rng, sl, 0)));
            p.lootRolled = true;
        }

        /// The relic a lord / champion / the map's boss gives the first time on this tier ("" when taken or none).
        public static string RelicFor(Province p)
        {
            if (!Gear.ItemsEnabled) return "";
            string id = p.endKind switch
            {
                "lord" => PointDomain(p.pointsA) switch { Domain.Bone => "crown_pale_warden", Domain.Hex => "oathbreaker", Domain.Frost when p.id == "brandholt" => "ironoath_bulwark", Domain.Frost => "winters_last_breath", Domain.Blood => "reeves_spurs", _ => "" },
                "champion" => p.faction != null && p.faction.Contains("Cinder") ? "margraves_gauntlets" : PointDomain(p.domain) == Domain.Hex ? "black_verdict_signet" : "champions_greatblade",
                "boss" => new[] { "marrow_reliquary", "colossus_heart" }.Concat(GearTable.Items.Where(i => i.relic).Select(i => i.id)).FirstOrDefault(r => !Gear.OwnsItem(r)) ?? "",
                _ => "",
            };
            return id.Length > 0 && !Gear.RelicTaken(id) ? id : "";
        }

        static List<string> RewardLines(Province p)
        {
            var rewards = new List<string>();
            if (p.held || p.start) return rewards;
            if (p.chestSlot >= 0 && !p.chestClaimed) rewards.Add("Warden's chest: Rune");
            string ending = p.endKind switch
            {
                "vault" => "Vault chest: Rune",
                "champion" => "Champion's chest: Rune",
                "lord" => "Lord's reward: Rune",
                "boss" => "Regent's chest: Rune",
                _ => ""
            };
            if (ending.Length > 0) rewards.Add(ending);
            return rewards;
        }

        /// Round 12: a name for each province's lord, by its Domain (two per Domain; no two lords on a map share one).
        string LordName(Province p, System.Random rng)
        {
            string[] names = p.pointsA switch
            {
                Domain.Bone => new[] { "Vael Marrowcrown", "Osric the Ossuary King" },
                Domain.Frost when p.id == "brandholt" => new[] { "Kord Ironoath", "Hadrin the Iron Warden" }, // r37 domains: Brandholt now pays Frost.
                Domain.Frost => new[] { "Hrimgar the Pale Warden", "Isolde Rimeheart" },
                Domain.Hex => new[] { "Ysolde of the Black Verdict", "Malachar Gravecant" },
                Domain.Blood => new[] { "Brand the Reeve", "Sanguis the Tithe-Taker" },
                _ => new[] { "The Ember Lord", "Cinder Margrave" },
            };
            int s = rng.Next(names.Length);
            for (int i = 0; i < names.Length; i++) { var n = names[(s + i) % names.Length]; if (provinces.All(q => q.lordName != n)) return n; }
            return names[s] + " of " + p.name;
        }

        /// Your stats on this map: the Domain points of every province you hold (Home contributes zero).
        public Dictionary<Domain, int> DomainPoints(bool observe = true)
        {
            var d = new Dictionary<Domain, int>();
            foreach (var domain in BuildData.Domains)
            {
                int points = Runes.Points(domain);
                if (marchPoints.TryGetValue(domain, out int paid)) points += paid;
                if (points > 0) d[domain] = points;
            }
            if (observe) build.ObservePoints(d);
            return d;
        }

        public Dictionary<Domain, int> Ranks() => build.RankTable();

        // ---------------------------------------------------------------- round 13: province depth

        /// Steps from Home over the map's borders (Home 0, its neighbours 1, ... the boss). Borders count both ways.
        public int Depth(Province target)
        {
            if (target == null) return 1;
            var adj = new Dictionary<string, HashSet<string>>();
            void Link(string a, string b) { if (!adj.TryGetValue(a, out var s)) adj[a] = s = new HashSet<string>(); s.Add(b); }
            foreach (var p in provinces) foreach (var n in p.neighbours) { Link(p.id, n); Link(n, p.id); }
            var dist = new Dictionary<string, int>(); var q = new Queue<string>();
            foreach (var p in provinces.Where(x => x.start)) { dist[p.id] = 0; q.Enqueue(p.id); }
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (Find(c)?.stronghold == true || !adj.TryGetValue(c, out var ns)) continue;
                foreach (var n in ns) if (!dist.ContainsKey(n)) { dist[n] = dist[c] + 1; q.Enqueue(n); }
            }
            return dist.TryGetValue(target.id, out var d) ? d : 1;
        }

        /// Round 27 (bring three Domains): the last choice (Domain names), and the filter the chosen three put on the battle's card pool.
        public readonly List<string> battleDomains = new();
    }
}
