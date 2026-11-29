using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// The march across one region, kept in memory only (POC): which provinces are held, the hero's look,
    /// the build and the gear. Province data comes from World's ConquestMap / ProvinceAnchor when the map scene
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
            // round 19 (gear): the loot rolled with the map and saved, so a reload or a retry cannot reroll it. chestSlot -1 = no
            // Warden's chest. chestKey / endKeys = "itemId:rarity". endKind: vault, champion, lord, boss or "".
            public int chestSlot = -1; public string chestKey = "", endKind = ""; public List<string> endKeys = new();
            public int skulls;
            public string army, eventName;
            [System.NonSerialized] public int packSeed, fieldDepth;
            public List<string> risksTaken = new();
            public bool chestClaimed, endClaimed, lootRolled;
            public Province Clone() { var c = (Province)MemberwiseClone(); c.risksTaken = new List<string>(risksTaken); c.endKeys = new List<string>(endKeys); return c; }   // round 28: quick play
        }

        public readonly List<string> sigils = new();   // collected Lord's Sigils (by Domain id: "bone", "frost", ...)
        public string carried = "";                     // the one carried into battle
        public int mapSeed = System.Guid.NewGuid().GetHashCode();
        public readonly List<string> loot = new();      // round 13: loot kept between battles and maps (names; placeholders)

        public HeroLook look = new();
        public Build build = Build.KnightMarshal();
        public readonly List<Province> provinces = new();
        public readonly List<Library.Gear> armoury = new();     // gear won and worn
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

        [System.Serializable] class SaveData
        {
            public int version; public string hero; public Carry carry; public HeroLook look; public int taken; public bool regionTaken; public string lastProvince;
            public List<string> held = new(), armoury = new();
            public List<string> sigils = new(), rolls = new(); public string carried = ""; public int mapSeed = 12345;
            public List<string> loot = new();
            public List<string> battleDomains = new();   // round 27: the last "Domains for this battle" choice
            public int[] earnedDomains; // r37 domains: thresholds earned this conquest, including worn gear.
            public bool unlockAll;                        // round 28 (debug panel): every province can be attacked
            public List<string> skulls = new(), encounterOverrides = new();
            public List<string> provincePlans;
            public bool legacyRoads;
            public string pendingDefeat;
            public List<string> defeatGains;
            public List<string> lootRolls = new();   // round 19: "id|chestSlot|chestKey|endKind|end1;end2;end3|chestClaimed|endClaimed"
        }
        List<string> pendingPlans;
        bool legacyRoads;
        List<string> pendingLoot;
        List<string> pendingRolls;
        HashSet<string> pendingHeld;

        public static string SavePathOverride;   // round 28: the debug panel's test run writes its own file, never the owner's
#if GM_SANDBOX
        public static string SavePath => Path.Combine(SandboxArena.SaveFolder, "gravemarch_save.json");
#else
        public static string SavePath => SavePathOverride ?? System.IO.Path.Combine(Application.persistentDataPath, "gravemarch_save.json");
#endif
        public static bool HasSave => System.IO.File.Exists(SavePath);

        static void WriteCheckpoint(string path, string json, int? previousVersion = null)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            if (!File.Exists(path)) { File.Move(temp, path); return; }

            // ReplaceFile preserves the exact previous bytes when publishing the new checkpoint.
            // A later save (including after restoring an older backup) must leave that first copy alone.
            string backup = path + ".before_step8";
            if (File.Exists(backup) || (previousVersion ?? JsonUtility.FromJson<SaveData>(File.ReadAllText(path)).version) is not (1 or 2))
                backup = null;
            File.Replace(temp, path, backup);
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

        // r37 domains: a gear swap can unlock a bonus in a paused battle. Update the saved thresholds
        // without checkpointing this battle's unfinished card picks or province.
        internal void SaveEarnedDomains()
        {
            if (!build.bonusesChanged || !HasSave) return;
            try
            {
                var checkpoint = ReadCheckpoint(File.ReadAllText(SavePath));
                int previousVersion = checkpoint.version;
                Upgrade(checkpoint);
                checkpoint.earnedDomains = build.earned;
                WriteCheckpoint(SavePath, JsonUtility.ToJson(checkpoint, true), previousVersion);
                build.bonusesChanged = false;
            }
            catch (System.Exception ex) { Debug.LogWarning("[Campaign] could not save Domain bonuses: " + ex.Message); }
        }

        /// Round 28 (debug panel): the save as text, so quick play can put the campaign back exactly as it was.
        public string ToJson()
        {
            {
                var d = new SaveData { version = 3, hero = HeroKit.Current.id, carry = battleEntry ?? Carry.Capture(build), look = look, taken = taken, regionTaken = regionTaken, lastProvince = lastProvince };
                d.held = provinces.Count > 0 ? provinces.Where(p => p.held).Select(p => p.id).ToList() : (pendingHeld?.ToList() ?? new List<string>());
                d.armoury = armoury.Select(g => g.id).ToList();
                d.sigils = sigils.ToList(); d.carried = carried; d.mapSeed = mapSeed; d.loot = loot.ToList(); d.battleDomains = battleDomains.ToList();
                d.rolls = provinces.Count > 0 ? provinces.Select(p => $"{p.id}|{p.kind}|{p.pointsA}|{p.pointsB}|{p.amountA}|{p.amountB}").ToList() : (pendingRolls ?? new List<string>());
                d.lootRolls = provinces.Count > 0 ? provinces.Where(p => p.lootRolled).Select(p => $"{p.id}|{p.chestSlot}|{p.chestKey}|{p.endKind}|{string.Join(";", p.endKeys)}|{(p.chestClaimed ? 1 : 0)}|{(p.endClaimed ? 1 : 0)}").ToList() : (pendingLoot ?? new List<string>());
                d.earnedDomains = build.earned; // r37 domains: preserve bonuses across gear changes and reloads.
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
            if (d == null || d.version < 1 || d.version > 3) throw new InvalidDataException("Unsupported conquest version");
            if (d.version < 3) d.hero = "knight";
            if (d.hero != HeroKit.Current.id || d.version == 3 && d.carry == null)
                throw new InvalidDataException("Invalid conquest hero or carry");
            return d;
        }

        static void Upgrade(SaveData d)
        {
            if (d.version == 3) return;
            if (d.version == 1)
            {
                // Version 1 only recorded the last province's temporary build.
                d.carry = new Carry { level = 1, attack = new Carry.Ability { id = "cleave", level = 1 } };
            }
            else
            {
                static int Track(int[] up, int index) => up != null && index < up.Length ? up[index] : 0;
                var c = d.carry ??= new Carry { level = 1 };
                if (c.attack?.id != "cleave") c.attack = c.skills?.FirstOrDefault(s => s?.id == "cleave");
                var attack = c.attack ??= new Carry.Ability { id = "cleave", level = 1 };
                attack.up = new[] { Track(attack.up, SkillTracks.Dmg), Track(attack.up, SkillTracks.Area), 0, 0, attack.mastery ? 1 : 0 };
                attack.mastery = true;
                foreach (var skill in c.skills ?? System.Array.Empty<Carry.Ability>())
                {
                    string target = skill?.id switch {
                        "lance" => "rimesweep", "hoarfrost" => "shatterblow", "witchmark" => "markingthrust",
                        "spikes" => "gravequake", "shards" => "bonebreaker", _ => null
                    };
                    if (target == null) continue;
                    var up = new int[5];
                    up[SkillTracks.Dmg] = Track(skill.up, SkillTracks.Dmg);
                    foreach (var track in SkillTracks.Defs[target].tracks)
                        if (track.index != SkillTracks.Dmg)
                            up[track.index] = Mathf.Clamp(Track(skill.up, track.index), 0, track.cap);
                    Debug.Log($"[Campaign] migrated {skill.id} -> {target}");
                    skill.id = target;
                    skill.up = up;
                    skill.capstone = skill.evolved = false;
                }
            }
            d.legacyRoads |= d.provincePlans == null && d.rolls?.Count > 0;
            d.version = 3;
        }

        public static Campaign Load() => HasSave ? ReadCampaign(null, SavePath) : null;
        public static Campaign FromJson(string json) => ReadCampaign(json, null);

        static Campaign ReadCampaign(string json, string path)
        {
            try
            {
                var d = ReadCheckpoint(path != null ? File.ReadAllText(path) : json);
                int previousVersion = d.version;
                Upgrade(d);
                var c = new Campaign { look = d.look ?? new HeroLook(), taken = d.taken, regionTaken = d.regionTaken, lastProvince = d.lastProvince, unlockAll = d.unlockAll };
                d.carry.Restore(c.build);
                // r37 domains: old saves derive their thresholds on the first real map sync.
                if (d.earnedDomains != null)
                    foreach (var domain in BuildData.Domains)
                        if ((int)domain < d.earnedDomains.Length)
                            c.build.earned[(int)domain] = Mathf.Clamp(d.earnedDomains[(int)domain] / 3 * 3, 0, 9);
                c.pendingHeld = new HashSet<string>(d.held ?? new List<string>());
                c.pendingDefeat = c.lastLoss = d.pendingDefeat;
                if (d.defeatGains != null) c.skullGains.AddRange(d.defeatGains);
                foreach (var id in d.armoury ?? new List<string>()) { var g = Library.I ? Library.I.gear.Find(x => x.id == id) : null; if (g != null) c.armoury.Add(g); }
                if (d.sigils != null) c.sigils.AddRange(d.sigils);
                c.carried = d.carried ?? ""; c.mapSeed = d.mapSeed; c.pendingRolls = d.rolls;
                // r37 domains: keep an old explicit battle selection usable after retiring Iron and Ash.
                if (d.battleDomains != null) foreach (var name in d.battleDomains)
                {
                    string current = name switch { "Iron" => "Frost", "Ash" => "Blood", _ => name };
                    if (!c.battleDomains.Contains(current)) c.battleDomains.Add(current);
                }
                if (d.loot != null) c.loot.AddRange(d.loot);
                c.pendingPlans = d.provincePlans;
                c.legacyRoads = d.legacyRoads || d.provincePlans == null && d.rolls?.Count > 0;
                c.pendingLoot = d.lootRolls;
                c.pendingSkulls = d.skulls;
                foreach (var entry in d.encounterOverrides ?? new List<string>()) c.encounterOverrides[entry.Split('|')[0]] = entry;
                // round 19: the round-13 placeholder loot and the old armoury become Worn pieces once (brief section 8, migration)
                Gear.Migrate((d.loot?.Count ?? 0) + (d.armoury?.Count ?? 0));
                c.loot.Clear(); c.armoury.Clear();
                if (path != null && previousVersion < 3)
                {
                    try { WriteCheckpoint(path, JsonUtility.ToJson(d, true), previousVersion); }
                    catch (System.Exception e) { Debug.LogWarning("[Campaign] upgrade write pending: " + e.Message); }
                }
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
            riskLines = BattlePlan.CanChoose(n, p) && !p.held ? BattlePlan.Risks.Select(r => $"{BattlePlan.Description(r)} Pays +{BattlePlan.IronPerRisk * 100:0}% Grave-iron from this battle.").ToList() : new List<string>(),
            risksTaken = n >= 6 ? p.risksTaken.ToList() : new List<string>(),
            isStronghold = p.stronghold, mapPosition = p.mapPos, battle = p.battle,
            kind = p.kind, pointsA = p.pointsA, pointsB = p.pointsB, amountA = p.amountA, amountB = p.amountB, lordName = p.lordName, depth = Depth(p),
            loot = LootLines(p), lootChest = p.chestSlot >= 0 && !p.chestClaimed, lootEnd = p.endClaimed ? "" : p.endKind, danger = Mathf.RoundToInt(Mathf.Max(Depth(p) - 1, 0.75f * provinces.Count(q => q.held && !q.start))) + 1,   // round 13; round 17: threat follows provinces taken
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

        // ---------------------------------------------------------------- round 19: loot per province (brief r19_gear, section 2)

        void LoadLoot()
        {
            var saved = new Dictionary<string, string[]>();
            if (pendingLoot != null) { foreach (var r in pendingLoot) { var f = r.Split('|'); if (f.Length == 7) saved[f[0]] = f; } pendingLoot = null; }
            foreach (var p in provinces)
            {
                if (saved.TryGetValue(p.id, out var f))
                {
                    int.TryParse(f[1], out p.chestSlot); p.chestKey = f[2]; p.endKind = f[3];
                    p.endKeys = f[4].Length > 0 ? f[4].Split(';').ToList() : new List<string>();
                    p.chestClaimed = f[5] == "1"; p.endClaimed = f[6] == "1"; p.lootRolled = true;
                }
            }
        }

        void RollLoot()
        {
            foreach (var p in provinces)
            {
                string want = p.kind switch { "Treasure" => "vault", "Elite" => "champion", "Lord" => "lord", "Boss" => "boss", _ => "" };
                if (p.lootRolled && !p.endClaimed && want.Length > 0 && p.endKind != want) p.lootRolled = false;
                if (p.lootRolled || p.kind == "Home" || p.start) continue;
                var rng = new System.Random(mapSeed ^ Hash(p.id) ^ 0x5eed);
                // about half the Wardens carry a chest of one slot
                if (rng.NextDouble() < 0.5) { p.chestSlot = rng.Next(6); p.chestKey = Gear.Key(Gear.Roll(rng, (GearSlot)p.chestSlot, Gear.RollRarity(rng, false))); }
                p.endKind = p.kind switch { "Treasure" => "vault", "Elite" => "champion", "Lord" => "lord", "Boss" => "boss", _ => "" };
                p.endKeys.Clear();
                if (p.endKind == "vault")
                {
                    var slots = Enumerable.Range(0, 6).OrderBy(_ => rng.Next()).Take(3).ToList();
                    foreach (var sl in slots) p.endKeys.Add(Gear.Key(Gear.Roll(rng, (GearSlot)sl, Gear.RollRarity(rng, false))));
                }
                else if (p.endKind == "champion") p.endKeys.Add(Gear.Key(Gear.Roll(rng, null, Gear.RollRarity(rng, true), false, PointDomain(p.domain))));
                else if (p.endKind == "lord") p.endKeys.Add(Gear.Key(Gear.Roll(rng, null, Gear.RollRarity(rng, false))));
                else if (p.endKind == "boss")
                {
                    int br = Gear.BossRarity(Gear.LootTier);
                    var slots = Enumerable.Range(0, 6).OrderBy(_ => rng.Next()).Take(3).ToList();
                    foreach (var sl in slots) p.endKeys.Add(Gear.Key(Gear.Roll(rng, (GearSlot)sl, br)));
                }
                p.lootRolled = true;
            }
        }

        /// The first vault pays the first piece. It offers armour, a weapon or gloves.
        public void FixFirstLoot(Province p)
        {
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
            string id = p.endKind switch
            {
                "lord" => PointDomain(p.pointsA) switch { Domain.Bone => "crown_pale_warden", Domain.Hex => "oathbreaker", Domain.Frost when p.id == "brandholt" => "ironoath_bulwark", Domain.Frost => "winters_last_breath", Domain.Blood => "reeves_spurs", _ => "" },
                "champion" => p.faction != null && p.faction.Contains("Cinder") ? "margraves_gauntlets" : PointDomain(p.domain) == Domain.Hex ? "black_verdict_signet" : "champions_greatblade",
                "boss" => new[] { "marrow_reliquary", "colossus_heart" }.Concat(GearTable.Items.Where(i => i.relic).Select(i => i.id)).FirstOrDefault(r => !Gear.OwnsItem(r)) ?? "",
                _ => "",
            };
            return id.Length > 0 && !Gear.RelicTaken(id) ? id : "";
        }

        List<string> LootLines(Province p)
        {
            var l = new List<string>();
            if (p.chestSlot >= 0 && !p.chestClaimed && !(taken == 0 && Attackable(p) && p.kind == "Treasure" && Gear.LedgerEmpty)) l.Add($"Warden's chest: {(GearSlot)p.chestSlot}");
            if (!p.endClaimed && p.endKind.Length > 0)
            {
                string relic = RelicFor(p); string rn = relic.Length > 0 ? GearTable.Get(relic).name : "";
                l.Add(p.endKind switch
                {
                    "vault" => "Vault: choose 1 of 3",
                    "champion" => rn.Length > 0 ? $"Champion: {rn}" : $"Champion: a {PointDomain(p.domain)} piece and Grave-iron",
                    "lord" => rn.Length > 0 ? $"Lord: {rn}" : "Lord: one piece",
                    "boss" => "The boss: choose 1 of 3" + (rn.Length > 0 ? $", and {rn}" : ""),
                    _ => "",
                });
            }
            return l;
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
            foreach (var p in provinces.Where(x => x.held && !x.start))
            {
                d[p.pointsA] = (d.TryGetValue(p.pointsA, out var a) ? a : 0) + p.amountA;
                if (p.amountB > 0) d[p.pointsB] = (d.TryGetValue(p.pointsB, out var b) ? b : 0) + p.amountB;
            }
            // round 19: gear's Domain points are real points (stats, the card pool, the opening hand); at most +8 from all gear
            foreach (var kv in Gear.DomainPoints()) d[kv.Key] = (d.TryGetValue(kv.Key, out var g) ? g : 0) + kv.Value;
            if (observe) build.ObservePoints(d); // r37 domains: hypothetical gear previews never earn thresholds.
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
