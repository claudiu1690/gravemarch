using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// The march across one region, kept in memory only (POC): which provinces are held, the hero's look,
    /// the build and the gear. Province data comes from World's ConquestMap / ProvinceAnchor when the map scene
    /// has them, otherwise from a built-in stand-in region.
    public class Campaign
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
            public bool chestClaimed, endClaimed, lootRolled;
            public Province Clone() { var c = (Province)MemberwiseClone(); c.endKeys = new List<string>(endKeys); return c; }   // round 28: quick play
        }

        public readonly List<string> sigils = new();   // collected Lord's Sigils (by Domain id: "bone", "frost", ...)
        public string carried = "";                     // the one carried into battle
        public int mapSeed = 12345;
        public readonly List<string> hand = new();      // round 13: the opening hand (ability ids), each starts at level 1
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

        [System.Serializable] class SkillSave { public string id; public int level; public List<string> runes = new(); public bool evolved; }
        [System.Serializable] class SaveData
        {
            public int version = 1; public HeroLook look; public int level, xp, taken, strikeCount; public bool regionTaken; public string lastProvince;
            public List<SkillSave> skills = new(); public List<string> keystones = new(), held = new(), armoury = new();
            public List<string> sigils = new(), rolls = new(); public string carried = ""; public int mapSeed = 12345;
            public List<string> hand = new(), loot = new();
            public List<string> battleDomains = new();   // round 27: the last "Domains for this battle" choice
            public int[] earnedDomains; // r37 domains: thresholds earned this conquest, including worn gear.
            public bool unlockAll;                        // round 28 (debug panel): every province can be attacked
            public List<string> lootRolls = new();   // round 19: "id|chestSlot|chestKey|endKind|end1;end2;end3|chestClaimed|endClaimed"
        }
        List<string> pendingLoot;
        List<string> pendingRolls;
        HashSet<string> pendingHeld;

        public static string SavePathOverride;   // round 28: the debug panel's test run writes its own file, never the owner's
        public static string SavePath => SavePathOverride ?? System.IO.Path.Combine(Application.persistentDataPath, "gravemarch_save.json");
        public static bool HasSave => System.IO.File.Exists(SavePath);

        public void Save()
        {
            try { System.IO.File.WriteAllText(SavePath, ToJson()); build.bonusesChanged = false; }
            catch (System.Exception e) { Debug.LogWarning("[Campaign] save failed: " + e.Message); }
        }

        // r37 domains: a gear swap can unlock a bonus in a paused battle. Update the saved thresholds
        // without checkpointing this battle's unfinished card picks or province.
        internal void SaveEarnedDomains()
        {
            if (!build.bonusesChanged || !HasSave) return;
            try
            {
                var checkpoint = JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(SavePath));
                if (checkpoint == null) return;
                checkpoint.earnedDomains = build.earned;
                string temp = SavePath + ".domain-" + System.Guid.NewGuid().ToString("N");
                System.IO.File.WriteAllText(temp, JsonUtility.ToJson(checkpoint, true));
                System.IO.File.Replace(temp, SavePath, null);
                build.bonusesChanged = false;
            }
            catch (System.Exception ex) { Debug.LogWarning("[Campaign] could not save Domain bonuses: " + ex.Message); }
        }

        /// Round 28 (debug panel): the save as text, so quick play can put the campaign back exactly as it was.
        public string ToJson()
        {
            {
                var d = new SaveData { look = look, level = build.level, xp = build.xp, taken = taken, strikeCount = build.strikeCount, regionTaken = regionTaken, lastProvince = lastProvince };
                foreach (var s in build.skills) d.skills.Add(new SkillSave { id = s.def.id, level = s.level, evolved = s.evolved, runes = s.runes.Select(r => r.id).ToList() });
                d.keystones = build.keystones.Select(k => k.id).ToList();
                d.held = provinces.Count > 0 ? provinces.Where(p => p.held).Select(p => p.id).ToList() : (pendingHeld?.ToList() ?? new List<string>());
                d.armoury = armoury.Select(g => g.id).ToList();
                d.sigils = sigils.ToList(); d.carried = carried; d.mapSeed = mapSeed; d.hand = hand.ToList(); d.loot = loot.ToList(); d.battleDomains = battleDomains.ToList();
                d.rolls = provinces.Count > 0 ? provinces.Select(p => $"{p.id}|{p.kind}|{p.pointsA}|{p.pointsB}|{p.amountA}|{p.amountB}").ToList() : (pendingRolls ?? new List<string>());
                d.lootRolls = provinces.Count > 0 ? provinces.Where(p => p.lootRolled).Select(p => $"{p.id}|{p.chestSlot}|{p.chestKey}|{p.endKind}|{string.Join(";", p.endKeys)}|{(p.chestClaimed ? 1 : 0)}|{(p.endClaimed ? 1 : 0)}").ToList() : (pendingLoot ?? new List<string>());
                d.earnedDomains = build.earned; // r37 domains: preserve bonuses across gear changes and reloads.
                d.unlockAll = unlockAll;
                return JsonUtility.ToJson(d, true);
            }
        }

        public static Campaign Load() => HasSave ? FromJson(System.IO.File.ReadAllText(SavePath)) : null;

        public static Campaign FromJson(string json)
        {
            try
            {
                var d = JsonUtility.FromJson<SaveData>(json);
                if (d == null || d.look == null) return null;
                var c = new Campaign { look = d.look, taken = d.taken, regionTaken = d.regionTaken, lastProvince = d.lastProvince, unlockAll = d.unlockAll };
                // r37 domains: old saves derive their thresholds on the first real map sync.
                if (d.earnedDomains != null)
                    foreach (var domain in BuildData.Domains)
                        if ((int)domain < d.earnedDomains.Length)
                            c.build.earned[(int)domain] = Mathf.Clamp(d.earnedDomains[(int)domain] / 3 * 3, 0, 9);
                c.build.skills.Clear();
                foreach (var s in d.skills)
                {
                    var def = BuildData.Skill(s.id); if (def == null) continue;
                    var o = new OwnedSkill { def = def, level = Mathf.Clamp(s.level, 1, 5), evolved = s.evolved };
                    foreach (var r in s.runes) { var rd = BuildData.Rune(r); if (rd != null) o.runes.Add(rd); }
                    c.build.skills.Add(o);
                }
                if (c.build.skills.Count == 0) c.build.skills.Add(new OwnedSkill { def = BuildData.Skill("cleave") });
                foreach (var k in d.keystones) { var kd = BuildData.Keystone(k); if (kd != null) c.build.keystones.Add(kd); }
                c.build.level = Mathf.Max(1, d.level); c.build.xp = d.xp; c.build.strikeCount = d.strikeCount;
                c.pendingHeld = new HashSet<string>(d.held);
                foreach (var id in d.armoury) { var g = Library.I ? Library.I.gear.Find(x => x.id == id) : null; if (g != null) c.armoury.Add(g); }
                if (d.sigils != null) c.sigils.AddRange(d.sigils);
                c.carried = d.carried ?? ""; c.mapSeed = d.mapSeed; c.pendingRolls = d.rolls;
                if (d.hand != null) c.hand.AddRange(d.hand);
                // r37 domains: keep an old explicit battle selection usable after retiring Iron and Ash.
                if (d.battleDomains != null) foreach (var name in d.battleDomains)
                {
                    string current = name switch { "Iron" => "Frost", "Ash" => "Blood", _ => name };
                    if (!c.battleDomains.Contains(current)) c.battleDomains.Add(current);
                }
                if (d.loot != null) c.loot.AddRange(d.loot);
                c.pendingLoot = d.lootRolls;
                // round 19: the round-13 placeholder loot and the old armoury become Worn pieces once (brief section 8, migration)
                Gear.Migrate((d.loot?.Count ?? 0) + (d.armoury?.Count ?? 0));
                c.loot.Clear(); c.armoury.Clear();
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
                if (provinces.Count == 0) StandIn();
                if (pendingHeld != null) { foreach (var p in provinces) p.held = p.start || pendingHeld.Contains(p.id); pendingHeld = null; }
                RollAll();
            Debug.Log("[Campaign] kinds: " + string.Join(", ", provinces.Select(x => x.id + "=" + x.kind + (x.endKind.Length > 0 ? "/" + x.endKind : ""))) + "; Lord " + provinces.Count(x => x.kind == "Lord") + ", Elite " + provinces.Count(x => x.kind == "Elite") + ", Treasure " + provinces.Count(x => x.kind == "Treasure"));
                return;
            }
            // r37 domains: normalize existing scene anchors in memory, including editor renders without Awake.
            foreach (var anchor in anchors) ConquestMap.UpdateDomains(anchor);
            if (provinces.Count != anchors.Count || provinces.Any(p => anchors.All(a => a.id != p.id)))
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
            if (pendingHeld != null) { foreach (var p in provinces) p.held = p.start || pendingHeld.Contains(p.id); pendingHeld = null; }
            foreach (var a in anchors) ReadKind(a);
            // round 26: a province whose loot was rolled for another kind (the stand-in table before the map's anchors, or the
            // Arena's kind swap) rolls its ending again, unless it was already paid (the Arena's Champion paid a vault before)
            foreach (var p in provinces)
            {
                string want = p.kind switch { "Treasure" => "vault", "Elite" => "champion", "Lord" => "lord", "Boss" => "boss", _ => "" };
                if (p.lootRolled && !p.endClaimed && want.Length > 0 && p.endKind != want) p.lootRolled = false;
            }
            RollAll();
            Debug.Log("[Campaign] kinds: " + string.Join(", ", provinces.Select(x => x.id + "=" + x.kind + (x.endKind.Length > 0 ? "/" + x.endKind : ""))) + "; Lord " + provinces.Count(x => x.kind == "Lord") + ", Elite " + provinces.Count(x => x.kind == "Elite") + ", Treasure " + provinces.Count(x => x.kind == "Treasure"));
            foreach (var a in anchors) { var p = Find(a.id); if (p != null) { a.SetOwner(p.held); p.mapPos = a.transform.position; if (!p.forcedMarch) { p.battle = string.IsNullOrEmpty(a.battle) ? "Hold" : a.battle; p.battleScene = a.battleScene; } } }
            if (!OldBattles)
            {
                bool noArena = OldArena;
                foreach (var (id, mode, scene, fallback) in Fields35)
                {
                    var p = Find(id);
                    if (p == null || p.start || p.stronghold || p.forcedMarch || (noArena && mode == "Arena")) continue;
                    p.battle = mode;
                    p.battleScene = fallback != null && !Application.CanStreamedLevelBeLoaded(scene) ? fallback : scene;
                }
            }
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
        }

        public List<ProvinceView> Views() => provinces.Select(p => new ProvinceView
        {
            id = p.id, name = p.name, domain = p.domain, faction = p.faction, site = p.site, held = p.held, attackable = Attackable(p),
            isStronghold = p.stronghold, mapPosition = p.mapPos, battle = p.battle,
            kind = p.kind, pointsA = p.pointsA, pointsB = p.pointsB, amountA = p.amountA, amountB = p.amountB, lordName = p.lordName, depth = Depth(p),
            loot = LootLines(p), lootChest = p.chestSlot >= 0 && !p.chestClaimed, lootEnd = p.endClaimed ? "" : p.endKind, danger = Mathf.RoundToInt(Mathf.Max(Depth(p) - 1, 0.75f * provinces.Count(q => q.held && !q.start))) + 1,   // round 13; round 17: threat follows provinces taken
        }).ToList();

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
            var k = F("kind", "provinceKind");
            if (k != null && k != "None") { p.kind = k; anchorKind.Add(p.id); }
            if (!OldBattles && !OldArena)
            {
                foreach (var (sid, sk) in KindSwap26) if (sid == p.id) { p.kind = sk; anchorKind.Add(p.id); }   // round 26
                if (Arenas26.Contains(p.id)) { p.kind = "Elite"; anchorKind.Add(p.id); }   // an Arena is always an Elite (its Champion)
            }
            var db = F("domainB", "secondDomain", "pointsB", "domain2");
            if (db != null && System.Enum.TryParse<Domain>(db, out var d2)) { if (!p.rolled) p.pointsB = d2; p.bFromAnchor = true; }
            var ln = F("lordName"); if (ln != null) p.lordName = ln;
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
            RollLoot();
        }
        readonly HashSet<string> anchorKind = new();

        // ---------------------------------------------------------------- round 19: loot per province (brief r19_gear, section 2)

        void RollLoot()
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
                // round 26: an ending rolled for another kind (the Arenas' kind swap, a saved map) is rolled again unless paid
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

        /// Round 19 (brief section 2): the first battle of a new save is fixed: the Warden's chest holds a helm, the ending
        /// offers armour, a weapon or gloves (choose one).
        public void FixFirstLoot(Province p)
        {
            if (p == null) return;
            var rng = new System.Random(mapSeed ^ 0x1f1f);
            p.chestSlot = (int)GearSlot.Helm; p.chestKey = Gear.Key(Gear.Roll(rng, GearSlot.Helm, 0)); p.chestClaimed = false;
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
            if (p.chestSlot >= 0 && !p.chestClaimed) l.Add($"Warden's chest: {(GearSlot)p.chestSlot}");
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

        // ---------------------------------------------------------------- round 13: depth and the opening hand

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
                if (!adj.TryGetValue(c, out var ns)) continue;
                foreach (var n in ns) if (!dist.ContainsKey(n)) { dist[n] = dist[c] + 1; q.Enqueue(n); }
            }
            return dist.TryGetValue(target.id, out var d) ? d : 1;
        }

        /// Fable's opening hand: 1 ability at map start, 2 once 5 provinces are held, 3 once 10 are (Home counts).
        public int HandSize() { int h = provinces.Count(p => p.held); return h >= 10 ? 3 : h >= 5 ? 2 : 1; }

        /// Abilities from the Domains you have points in.
        public List<SkillDef> HandOptions()
        {
            // r37 domains: shared/Marshal skills are eligible even at Home.
            var pts = DomainPoints();
            return BuildData.Skills.Where(s => s.noDomain || pts.TryGetValue(s.domain, out var v) && v > 0 && (HandFilter == null || System.Array.IndexOf(HandFilter, s.domain) >= 0)).ToList();
        }
        /// Round 27 (bring three Domains): the last choice (Domain names), and the filter the chosen three put on the hand.
        public readonly List<string> battleDomains = new();
        public Domain[] HandFilter;

        /// Keeps the hand valid: only options, no repeats, at most HandSize, filled up with the first options.
        public void NormaliseHand()
        {
            var opts = HandOptions().Select(s => s.id).ToList(); int n = HandSize();
            var keep = hand.Where(opts.Contains).Distinct().Take(n).ToList();
            foreach (var id in opts) { if (keep.Count >= n) break; if (!keep.Contains(id)) keep.Add(id); }
            hand.Clear(); hand.AddRange(keep);
        }
    }
}
