using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 19 (brief r19_gear): the hero's gear. Owned pieces, the six worn slots, the stash of 12, Grave-iron, the ledger and
    /// the relics taken per tier. Saved in its own file (gravemarch_gear.json), apart from the map's campaign save: gear outlives
    /// a map, a new game and a lost battle. Autotests and clip runs never read or write that file (they start bare unless a
    /// -gear / -gearset flag dresses them), so the owner's gear is safe from test runs.
    public static class Gear
    {
        [Serializable] public class Piece { public string uid, id, source = ""; public int rarity; public bool isNew = true; }
        [Serializable] class SaveData
        {
            public int version = 1, graveIron, uidNext = 1, tierCleared;
            public List<Piece> pieces = new();
            public string[] worn = new string[6];
            public List<string> stash = new(), waiting = new(), ledger = new(), relicsTaken = new();
        }

        // Legacy item code is kept for serialized references and old proof tools.
        public static readonly bool ItemsEnabled = false;
        public const int StashMax = 12;
        static readonly Dictionary<string, Piece> owned = new();
        static readonly string[] worn = new string[6];
        static readonly List<string> stash = new(), waiting = new();
        static readonly HashSet<string> ledger = new(), relicsTaken = new();
        public static int GraveIron { get; private set; }
        static int uidNext = 1;
        public static int TierCleared;        // the highest difficulty tier whose map boss fell (0 = none yet)
        static bool loaded;

        public static string SavePathOverride;   // editor tests only: never the owner's file
#if GM_SANDBOX
        public static string SavePath => System.IO.Path.Combine(SandboxArena.SaveFolder, "gravemarch_gear.json");
#else
        public static string SavePath => SavePathOverride ?? System.IO.Path.Combine(Application.persistentDataPath, "gravemarch_gear.json");
#endif
        public static bool ForcePersist;          // editor tests only
        public static void Unload() { loaded = false; }
        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1]; return null; }
        static bool Flag(string f) => Environment.GetCommandLineArgs().Any(a => a == f);
        /// Test runs (autotest, clips) keep gear in memory only.
        public static bool Persist => ItemsEnabled && !NoPersist && (ForcePersist || (!AutoPilot.Requested() && !ClipCapture.Requested() && Application.isPlaying));
        public static bool NoPersist;   // round 28: quick play from the debug panel never writes the gear file
        /// The difficulty tier (roadmap step 5 not built yet): -geartier N, else 1.
        static readonly string GearTierOverride = Arg("-geartier");
        public static int Tier => int.TryParse(GearTierOverride, out var t) ? Mathf.Clamp(t, 1, 4) : GM.I ? GM.I.campaign?.Tier ?? 1 : 1;
        /// Round 27 (spec r23 section 1): the tier split. Enemy tier sets enemy health and damage; loot tier sets the rarity
        /// odds. Night = 1 and 1 (Storm 2 / 2, Eclipse 3 / 3; loot tier 4 only for Wagers and the Eclipse boss).
        /// -enemytier N / -loottier N override each for tests; both follow -geartier otherwise.
        public static int EnemyTier => ReviewFlags.EnemyTier is int t ? Mathf.Clamp(t, 1, 4) : Tier;
        public static int LootTier => int.TryParse(Arg("-loottier") ?? "", out var t) ? Mathf.Clamp(t, 1, 4) : Tier;

        // ---------------------------------------------------------------- load / save

        public static void EnsureLoaded()
        {
            if (!ItemsEnabled || loaded) return; loaded = true;
            SaveData data = null;
            if (Persist && System.IO.File.Exists(SavePath))
            {
                try
                {
                    data = JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(SavePath));
                }
                catch (Exception e) { Debug.LogWarning("[Gear] load failed: " + e.Message); }
            }
            ReadState(data ?? new SaveData());
            ApplyTestFlags();
            EnsureStarter();
            Recompute();
        }

        static void ReadState(SaveData data)
        {
            owned.Clear(); stash.Clear(); waiting.Clear(); ledger.Clear(); relicsTaken.Clear();
            Array.Clear(worn, 0, worn.Length);
            foreach (var piece in data.pieces)
                if (piece != null && GearTable.Get(piece.id) != null) owned[piece.uid] = piece;
            for (int i = 0; data.worn != null && i < Mathf.Min(worn.Length, data.worn.Length); i++)
                if (data.worn[i] != null && owned.ContainsKey(data.worn[i])) worn[i] = data.worn[i];
            stash.AddRange(data.stash.Where(owned.ContainsKey)); waiting.AddRange(data.waiting.Where(owned.ContainsKey));
            ledger.UnionWith(data.ledger); relicsTaken.UnionWith(data.relicsTaken);
            GraveIron = data.graveIron; uidNext = Mathf.Max(data.uidNext, owned.Count + 1); TierCleared = data.tierCleared;
        }

        static SaveData State() => new SaveData { graveIron = GraveIron, uidNext = uidNext, tierCleared = TierCleared,
            pieces = owned.Values.ToList(), worn = (string[])worn.Clone(), stash = stash.ToList(), waiting = waiting.ToList(),
            ledger = ledger.ToList(), relicsTaken = relicsTaken.ToList() };

        internal static string Snapshot() { EnsureLoaded(); return JsonUtility.ToJson(State()); }
        internal static void RestoreSnapshot(string snapshot)
        {
            if (!ItemsEnabled) return;
            ReadState(JsonUtility.FromJson<SaveData>(snapshot));
            Recompute(); Publish();
        }

        public static void Save()
        {
            if (!Persist) return;
            try
            {
                System.IO.File.WriteAllText(SavePath, JsonUtility.ToJson(State(), true));
            }
            catch (Exception e) { Debug.LogWarning("[Gear] save failed: " + e.Message); }
        }

        /// -nogear: bare. -gear id:rarity,id:rarity: wears those. -gearset bare|worn|tempered|lordly|ancient: a standard set.
        static void ApplyTestFlags()
        {
            if (Flag("-nogear")) { for (int i = 0; i < 6; i++) worn[i] = null; }
            var set = Arg("-gearset");
            if (set != null && set != "bare")
            {
                int r = set switch { "tempered" => 1, "lordly" => 2, "ancient" => 3, _ => 0 };
                foreach (var id in new[] { "marshals_longsword", "gallowgate_plate", "rimewatch_helm", "gravediggers_gauntlets", "fenwalker_boots", "hexwrights_band" })
                    Wear(NewPiece(id, r, "test set"));
            }
            var g = Arg("-gear");
            if (g != null)
                foreach (var part in g.Split(','))
                {
                    var f = part.Split(':'); if (GearTable.Get(f[0]) == null) { Debug.LogWarning("[Gear] -gear: no item " + f[0]); continue; }
                    Wear(NewPiece(f[0], f.Length > 1 && int.TryParse(f[1], out var rr) ? Mathf.Clamp(rr, 0, 3) : 0, "test"));
                }
            void Wear(Piece p) { var d = GearTable.Get(p.id); worn[(int)d.slot] = p.uid; }
        }

        /// Round 19 migration: a campaign save that held the round-13 placeholder loot or the old armoury list grants one Worn
        /// piece per old entry, up to six, once, when no gear file exists yet.
        public static void Migrate(int oldEntries)
        {
            if (!ItemsEnabled) return;
            EnsureLoaded();
            if (oldEntries <= 0 || LootCount > 0 || !Persist || System.IO.File.Exists(SavePath)) return;
            var rng = new System.Random(4242);
            var slots = new List<GearSlot> { GearSlot.Weapon, GearSlot.Armour, GearSlot.Helm, GearSlot.Gloves, GearSlot.Boots, GearSlot.Trinket };
            for (int i = 0; i < Mathf.Min(6, oldEntries); i++) Add(Roll(rng, slots[i], 0, false), true, "kept from the old loot");
            Save();
        }

        // ---------------------------------------------------------------- pieces

        public static Piece NewPiece(string id, int rarity, string source)
        {
            EnsureLoaded();
            var p = new Piece { uid = "g" + (uidNext++), id = id, rarity = Mathf.Clamp(rarity, 0, 3), source = source ?? "" };
            p.isNew = !ledger.Any(l => l.StartsWith(id + ":"));
            if (ItemsEnabled) owned[p.uid] = p;
            return p;
        }
        /// A piece on offer (a vault's three, the boss's three): it has a uid but is not owned until taken with Add.
        public static Piece Offer(string key, string source)
        {
            EnsureLoaded();
            var f = key.Split(':'); if (f.Length < 2 || GearTable.Get(f[0]) == null) return null;
            int r = int.TryParse(f[1], out var rr) ? Mathf.Clamp(rr, 0, 3) : 0;
            return new Piece { uid = "g" + (uidNext++), id = f[0], rarity = r, source = source ?? "", isNew = !ledger.Any(l => l.StartsWith(f[0] + ":")) };
        }
        public static Piece Find(string uid) => uid != null && owned.TryGetValue(uid, out var p) ? p : null;
        public static Piece Worn(GearSlot s) => Find(worn[(int)s]);
        public static IEnumerable<Piece> WornPieces => worn.Where(u => u != null).Select(Find).Where(p => p != null);
        public static bool StashFull => stash.Count >= StashMax;
        public static bool LedgerEmpty { get { EnsureLoaded(); return ledger.Count == 0 && LootCount == 0; } }

        // ---------------------------------------------------------------- round 21: the Soldier's Sword (the start weapon)

        public static bool IsStarter(Piece p) => p != null && p.id == GearTable.StarterId;
        static bool IsStarterUid(string uid) => IsStarter(Find(uid));
        static int LootCount => owned.Values.Count(p => !IsStarter(p));
        /// A slot counts as empty for a found piece when nothing, or only the Soldier's Sword, is in it.
        static bool SlotFree(int s) => worn[s] == null || IsStarterUid(worn[s]);
        public static Piece StarterPiece => owned.Values.FirstOrDefault(IsStarter);

        /// The weapon slot is never empty: the Soldier's Sword (one per save, made when missing: a new save or an old one)
        /// goes back on whenever no other weapon is worn. It is never in the stash or the waiting list.
        static void EnsureStarter()
        {
            var s = StarterPiece;
            if (s == null) { s = new Piece { uid = "g" + (uidNext++), id = GearTable.StarterId, rarity = 0, source = "You set out with it", isNew = false }; owned[s.uid] = s; }
            foreach (var extra in owned.Values.Where(p => IsStarter(p) && p != s).ToList())
            {
                owned.Remove(extra.uid); stash.Remove(extra.uid); waiting.Remove(extra.uid);
                for (int i = 0; i < 6; i++) if (worn[i] == extra.uid) worn[i] = null;
            }
            stash.Remove(s.uid); waiting.Remove(s.uid);
            for (int i = 0; i < 6; i++) if (i != (int)GearSlot.Weapon && worn[i] == s.uid) worn[i] = null;
            int w = (int)GearSlot.Weapon;
            if (worn[w] == null || Find(worn[w]) == null) worn[w] = s.uid;
        }

        /// Round 21 fix (owner: "found Gallowgate Maul.. i can't equip it", "if i salvage it, it doesn't disappear"): the
        /// Armoury and Spoils send GearView.id (the item id, "gallowgate_maul") where the contract asked for the uid ("g12"),
        /// so Find returned null and Equip / Salvage / Temper / ToStash did nothing for every piece. Core now takes either.
        /// For an item id with several pieces it picks the one the button most likely means (the UI is asked to send uid).
        public static Piece Resolve(string key, string op)
        {
            EnsureLoaded();
            var p = Find(key); if (p != null || string.IsNullOrEmpty(key)) return p;
            var c = owned.Values.Where(x => x.id == key).ToList();
            if (c.Count <= 1) return c.FirstOrDefault();
            static int Num(Piece x) => int.TryParse(x.uid.TrimStart('g'), out var n) ? n : 0;
            bool W(Piece x) => worn.Contains(x.uid);
            return op switch
            {
                "equip" => c.Where(x => !W(x)).OrderByDescending(Num).FirstOrDefault() ?? c[0],              // the newest piece not worn (Spoils: the one just found)
                "tostash" => c.FirstOrDefault(W) ?? c[0],
                "temper" => c.FirstOrDefault(W) ?? c.OrderByDescending(x => x.rarity).First(),
                "salvage" => c.Where(x => !W(x)).OrderBy(x => x.rarity).ThenBy(Num).FirstOrDefault() ?? c[0],  // the weakest spare first, the worn one last
                _ => c[0],
            };
        }

        /// Takes a piece: onto the hero if its slot is empty (and allowed), else into the stash, else onto the waiting list.
        /// Returns "worn", "stash" or "waiting".
        public static string Add(Piece p, bool wearIfEmpty, string source = null)
        {
            if (!ItemsEnabled) return "";
            EnsureLoaded();
            if (p == null) return "";
            if (source != null) p.source = source;
            owned[p.uid] = p;
            ledger.Add(p.id + ":" + p.rarity);
            var d = GearTable.Get(p.id);
            string where;
            if (wearIfEmpty && SlotFree((int)d.slot)) { worn[(int)d.slot] = p.uid; where = "worn"; }   // round 21: over the Soldier's Sword too
            else if (!StashFull) { stash.Add(p.uid); where = "stash"; }
            else { waiting.Add(p.uid); where = "waiting"; }
            if (d.relic) relicsTaken.Add(Tier + ":" + d.id);
            Recompute(); Save(); Publish();
            return where;
        }

        public static bool Equip(string uid)
        {
            if (!ItemsEnabled) return false;
            EnsureLoaded();
            var p = Resolve(uid, "equip"); if (p == null) return false;
            uid = p.uid;
            var d = GearTable.Get(p.id); int s = (int)d.slot;
            if (worn[s] == uid) return true;
            waiting.Remove(uid); stash.Remove(uid);
            var old = worn[s]; worn[s] = uid;
            if (old != null && !IsStarterUid(old)) { if (!StashFull) stash.Add(old); else waiting.Add(old); }   // the Soldier's Sword is put aside, not stashed
            p.isNew = false;
            EnsureStarter(); Recompute(); Save(); Publish(); return true;
        }

        /// Takes the worn piece of a slot off into the stash (refused when the stash is full). Round 21: a weapon taken off
        /// leaves the Soldier's Sword in the hand; the Soldier's Sword itself does not come off.
        public static bool TakeOff(GearSlot slot)
        {
            if (!ItemsEnabled) return false;
            EnsureLoaded();
            var u = worn[(int)slot]; if (u == null || IsStarterUid(u) || StashFull) return false;
            worn[(int)slot] = null; stash.Add(u);
            EnsureStarter(); Recompute(); Save(); Publish(); return true;
        }

        public static int SalvageValue(int r) => r switch { 0 => 1, 1 => 3, 2 => 9, _ => 27 };
        public static int TemperCost(int r) => r switch { 0 => 5, 1 => 15, 2 => 45, _ => 0 };
        /// The best rarity tempering can reach: what the highest tier you play (or cleared) can drop in normal loot.
        public static int TemperCap => Mathf.Max(Tier, TierCleared + 1) switch { 1 => 1, 2 => 2, _ => 3 };

        /// Breaks a piece (stash, waiting list or worn) into Grave-iron. Round 21: it leaves every list; the Soldier's Sword
        /// cannot be salvaged, and a salvaged worn weapon leaves the Soldier's Sword in the hand.
        public static bool Salvage(string uid)
        {
            if (!ItemsEnabled) return false;
            EnsureLoaded();
            var p = Resolve(uid, "salvage"); if (p == null || IsStarter(p)) return false;
            uid = p.uid;
            for (int i = 0; i < 6; i++) if (worn[i] == uid) worn[i] = null;
            stash.Remove(uid); waiting.Remove(uid); owned.Remove(uid);
            GraveIron += SalvageValue(p.rarity);
            // a waiting piece moves up into the freed stash space
            while (!StashFull && waiting.Count > 0) { stash.Add(waiting[0]); waiting.RemoveAt(0); }
            EnsureStarter(); Recompute(); Save(); Publish(); return true;
        }

        public static bool Temper(string uid)
        {
            if (!ItemsEnabled) return false;
            EnsureLoaded();
            var p = Resolve(uid, "temper"); if (p == null || IsStarter(p)) return false;
            int cost = TemperCost(p.rarity);
            if (cost <= 0 || p.rarity + 1 > TemperCap || GraveIron < cost) return false;
            GraveIron -= cost; p.rarity++; ledger.Add(p.id + ":" + p.rarity);
            Recompute(); Save(); Publish(); return true;
        }

        public static void AddGraveIron(int n) { if (!ItemsEnabled) return; EnsureLoaded(); GraveIron += Mathf.Max(0, n); Save(); Publish(); }
        public static bool RelicTaken(string id) => relicsTaken.Contains(Tier + ":" + id);
        public static bool OwnsItem(string id) => owned.Values.Any(p => p.id == id);

        // ---------------------------------------------------------------- what worn gear gives

        static readonly Dictionary<string, float> sums = new();
        static readonly Dictionary<Domain, int> domainPts = new();
        public static float Sum(string stat) { if (!ItemsEnabled) return 0f; EnsureLoaded(); return sums.TryGetValue(stat, out var v) ? v : 0f; }
        public static int SumI(string stat) => Mathf.RoundToInt(Sum(stat));
        public static float Pct(string stat) => Sum(stat) * 0.01f;
        public const int DomainPointCap = 8;
        public static Dictionary<Domain, int> DomainPoints() { if (!ItemsEnabled) return new(); EnsureLoaded(); return new Dictionary<Domain, int>(domainPts); }
        /// A worn relic's rarity (-1 when not worn) and its signature value at that rarity.
        public static int Relic(string id) { if (!ItemsEnabled) return -1; EnsureLoaded(); foreach (var p in WornPieces) if (p.id == id) return p.rarity; return -1; }
        public static float Sig(string id) { int r = Relic(id); return r < 0 ? 0f : GearTable.Get(id).sig[r]; }

        public static void Recompute()
        {
            sums.Clear(); domainPts.Clear();
            int domainTotal = 0;
            foreach (var p in WornPieces)
            {
                var d = GearTable.Get(p.id); if (d == null) continue;
                foreach (var l in d.lines)
                {
                    float v = l.v[p.rarity]; if (v == 0) continue;
                    if (l.stat.StartsWith("domain:"))
                    {
                        if (!Enum.TryParse<Domain>(l.stat.Substring(7), out var dom) || !BuildData.Domains.Contains(dom)) continue;
                        int add = Mathf.Min(Mathf.RoundToInt(v), DomainPointCap - domainTotal); if (add <= 0) continue;   // all worn gear together: at most +8
                        domainPts[dom] = (domainPts.TryGetValue(dom, out var c) ? c : 0) + add; domainTotal += add;
                        continue;
                    }
                    sums[l.stat] = (sums.TryGetValue(l.stat, out var s) ? s : 0f) + v;
                }
            }
        }

        /// For the hero's looks (HeroBody, the gear-parts survey agent): the worn piece's look family and rarity per slot
        /// ("helm_Frost", 1), or ("", -1) for an empty slot. GameEvents.GearChanged fires after every change.
        public static (string look, int rarity, string id) WornLook(GearSlot s) { var p = Worn(s); return p == null ? ("", -1, "") : (GearTable.Get(p.id).look, p.rarity, p.id); }
        public static float BudgetWorn() => WornPieces.Sum(p => GearTable.Budget(GearTable.Get(p.id), p.rarity));
        public static string WornLine() => WornPieces.Any(p => !IsStarter(p)) ? string.Join(", ", WornPieces.Where(p => !IsStarter(p)).Select(p => $"{GearTable.Get(p.id).name} ({(Rarity)p.rarity})")) : "none";

        // ---------------------------------------------------------------- rolling loot (drop odds by tier)

        /// Normal drops (Warden's chest, vault, lord pieces) by tier; the champion's piece is one step up.
        public static readonly float[][] Odds =
        {
            new[] { 0.75f, 0.25f, 0f, 0f }, new[] { 0.35f, 0.50f, 0.15f, 0f }, new[] { 0.10f, 0.45f, 0.40f, 0.05f }, new[] { 0f, 0.30f, 0.50f, 0.20f },
        };
        public static readonly float[][] ChampionOdds =
        {
            new[] { 0.50f, 0.50f, 0f, 0f }, new[] { 0.10f, 0.55f, 0.35f, 0f }, new[] { 0f, 0.35f, 0.50f, 0.15f }, new[] { 0f, 0.15f, 0.55f, 0.30f },
        };
        public static int BossRarity(int tier) => tier switch { 1 => 1, 2 => 2, 3 => 2, _ => 3 };

        public static int RollRarity(System.Random rng, bool champion)
        {
            var o = (champion ? ChampionOdds : Odds)[Mathf.Clamp(LootTier, 1, 4) - 1];
            double x = rng.NextDouble(), acc = 0;
            for (int i = 0; i < 4; i++) { acc += o[i]; if (x < acc) return i; }
            return 0;
        }

        /// A new piece (not yet taken): a non-relic item of the slot (or any), and of the Domain when given.
        public static Piece Roll(System.Random rng, GearSlot? slot, int rarity, bool register = false, Domain? domain = null)
        {
            var pool = GearTable.Items.Where(i => !i.relic && (!slot.HasValue || i.slot == slot.Value) && (!domain.HasValue || (!i.noDomain && i.domain == domain.Value))).ToList();
            if (pool.Count == 0) pool = GearTable.Items.Where(i => !i.relic && (!slot.HasValue || i.slot == slot.Value)).ToList();
            var d = pool[rng.Next(pool.Count)];
            return register ? NewPiece(d.id, rarity, "") : new Piece { uid = "", id = d.id, rarity = rarity };
        }
        public static string Key(Piece p) => p.id + ":" + p.rarity;
        public static Piece FromKey(string key, string source)
        {
            var f = key.Split(':'); if (f.Length < 2 || GearTable.Get(f[0]) == null) return null;
            return NewPiece(f[0], int.TryParse(f[1], out var r) ? r : 0, source);
        }

        // ---------------------------------------------------------------- views

        static readonly Dictionary<string, Sprite> icons = new();
        public static Sprite Icon(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (icons.TryGetValue(path, out var sp)) return sp;
            var t = Resources.Load<Texture2D>(path);
            sp = t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f) : null;
            icons[path] = sp; return sp;
        }

        /// The Spoils "To the stash" button: a piece that went straight onto the hero comes off again (a stash piece stays).
        public static bool ToStash(string uid)
        {
            if (!ItemsEnabled) return false;
            EnsureLoaded();
            var p = Resolve(uid, "tostash"); if (p == null) return false;
            if (IsStarter(p)) return true;
            for (int i = 0; i < 6; i++) if (worn[i] == p.uid) return TakeOff((GearSlot)i);
            return true;
        }

        /// The hero's rows as if piece `uid` were worn: now = today, next = with it ("" when the row does not change).
        /// `rows` builds the rows from the current gear (GM passes Stats.HeroRows with the map's Domain points).
        public static List<StatRow> StatsIf(string uid, Func<List<StatRow>> rows)
        {
            EnsureLoaded();
            var p = Resolve(uid, "equip"); if (p != null) uid = p.uid; if (p == null || rows == null) return new List<StatRow>();
            var now = rows();
            int s = (int)GearTable.Get(p.id).slot; var old = worn[s];
            worn[s] = uid; Recompute();
            List<StatRow> next;
            try { next = rows(); } finally { worn[s] = old; Recompute(); }
            var outRows = new List<StatRow>();
            foreach (var r in now)
            {
                var n = next.Find(x => x.label == r.label);
                outRows.Add(new StatRow { label = r.label, now = r.now, next = n != null && n.now != r.now ? n.now : "", domain = r.domain, changed = n != null && n.now != r.now });
            }
            foreach (var n in next) if (!now.Exists(x => x.label == n.label)) outRows.Add(new StatRow { label = n.label, now = "", next = n.now, domain = n.domain, changed = true });
            return outRows;
        }

        static string N(float v) => v.ToString(Mathf.Abs(v - Mathf.Round(v)) < 0.001f ? "0" : "0.#", System.Globalization.CultureInfo.InvariantCulture);
        public static string Label(string stat) => stat switch
        {
            "damage" => "Damage", "taken" => "Damage taken", "aspeed" => "Attack speed", "crit" => "Critical hit chance", "critdmg" => "Critical hit damage",
            "area" => "Area", "proj" => "Projectile damage", "life" => "Life", "steal" => "Life steal", "move" => "Move speed", "reach" => "Reach of sword swings",
            "flaskfill" => "Flasks fill", "foes" => "Foes per swing", "flask" => "Flasks", "roll" => "Roll charges", "projcount" => "Projectiles for every skill",
            "skill:bulwark" => "Bulwark's ward returns", "skill:aegis" => "Crimson Aegis shield", "skill:harvest" => "Red Harvest heals", "skill:hoarfrost" => "Hoarfrost lasts",
            "skill:witchmark" => "Witchmark jumps to", "skill:spikes" => "Grave Spikes", "skill:shards" => "Marrow Shards", "skill:cleave" => "Marshal's Cleave reach",
            "skill:lance" => "Rime Lance pierces", "skill:gravecircle" => "Grave Circle", _ when stat.StartsWith("domain:") => stat.Substring(7) + " points", _ => stat,
        };
        public static string Value(string stat, float v) => stat switch
        {
            "damage" or "aspeed" or "crit" or "critdmg" or "area" or "proj" or "steal" or "move" => $"+{N(v)}%",
            "taken" => $"{N(v)}% less", "life" => $"+{N(v)}", "reach" => $"+{N(v)} m", "flaskfill" => $"{N(v)}% faster",
            "foes" or "flask" or "roll" or "projcount" => $"+{N(v)}",
            "skill:bulwark" => $"{N(v)}% faster", "skill:aegis" => $"{N(v)}% bigger", "skill:harvest" => $"{N(v)}% more", "skill:hoarfrost" => $"{N(v)} s longer",
            "skill:witchmark" => $"{N(v)} more foe" + (v > 1 ? "s" : ""), "skill:spikes" => $"+{N(v)} spike" + (v > 1 ? "s" : ""), "skill:shards" => $"+{N(v)} shard" + (v > 1 ? "s" : ""),
            "skill:cleave" => $"+{N(v)} m", "skill:lance" => $"{N(v)} more foe" + (v > 1 ? "s" : ""), "skill:gravecircle" => $"+{N(v)} m wider",
            _ when stat.StartsWith("domain:") => $"+{N(v)}", _ => N(v),
        };
        public static List<StatRow> Lines(ItemDef d, int r)
        {
            var rows = new List<StatRow>();
            foreach (var l in d.lines) if (l.v[r] != 0) rows.Add(new StatRow { label = Label(l.stat), now = Value(l.stat, l.v[r]), domain = l.stat.StartsWith("domain:") ? l.stat.Substring(7) : "" });
            return rows;
        }
        public static string SourceLine(ItemDef d)
        {
            if (!d.relic) return "Warden's chests, vaults, champions and lords";
            var f = d.source.Split(':');
            return f[0] switch
            {
                "lord" => $"Falls from a {f[1]} lord, the first time on each tier",
                "champion" => f[1] == "Hex" ? "Falls from a champion of a Hex province" : f[1] == "Cinder" ? "Falls from the Tyrant, a demon champion" : "Falls from a Pale Court champion",
                "boss" => "Falls from the map's boss",
                _ => "",
            };
        }
        public static GearView View(Piece p)
        {
            var d = GearTable.Get(p.id); var r = (Rarity)p.rarity;
            var v = new GearView
            {
                uid = p.uid, id = d.id, name = d.name, title = d.name + ", " + r, slot = d.slot, rarity = r, domain = d.domain, noDomain = d.noDomain, relic = d.relic,
                signature = d.relic ? string.Format(d.signature, N(d.sig[p.rarity])) : "", icon = Icon(d.icon), iconPath = d.icon, lines = Lines(d, p.rarity), source = p.source, isNew = p.isNew,
                worn = worn.Contains(p.uid), salvage = SalvageValue(p.rarity),
                temperCost = p.rarity < 3 && p.rarity + 1 <= TemperCap ? TemperCost(p.rarity) : 0,
            };
            if (v.temperCost > 0) v.temperLines = Lines(d, p.rarity + 1);
            v.canTemper = v.temperCost > 0 && GraveIron >= v.temperCost;
            v.firstLine = v.lines.Count > 0 ? $"{v.lines[0].label} {v.lines[0].now}" : v.signature;
            if (d.starter)   // round 21: the start weapon
            {
                v.starter = true; v.salvage = 0; v.temperCost = 0; v.canTemper = false; v.temperLines = new List<StatRow>(); v.isNew = false;
                v.firstLine = "A plain sword. It goes back in your hand whenever you take your weapon off.";
            }
            if (d.slot == GearSlot.Weapon)   // round 20: the weapon type
            {
                var k = Weapons.Of(d.weaponType);
                v.weaponType = k.name; v.typeLine = k.line;
                v.firstOfType = d.weaponType != WeaponType.Sword && !owned.Values.Any(o => o.uid != p.uid && GearTable.Get(o.id) is { } od && od.slot == GearSlot.Weapon && od.weaponType == d.weaponType);
            }
            var cur = Worn(d.slot);
            v.better = !v.worn && GearTable.Budget(d, p.rarity) > (cur != null ? GearTable.Budget(GearTable.Get(cur.id), cur.rarity) : 0f) + 0.01f;
            return v;
        }

        /// Every list the UI reads, refreshed after any change.
        public static void Publish()
        {
            if (!ItemsEnabled) return;
            EnsureLoaded();
            GameState.GearWorn = Enumerable.Range(0, 6).Select(i => Find(worn[i]) is Piece p ? View(p) : new GearView { slot = (GearSlot)i }).ToList();
            GameState.GearStash = stash.Select(Find).Where(p => p != null).Select(View).ToList();
            GameState.GearWaiting = waiting.Select(Find).Where(p => p != null).Select(View).ToList();
            GameState.StashMax = StashMax; GameState.GraveIron = GraveIron;
            GameState.GearDomainPoints = DomainPoints();
            GameState.Ledger = GearTable.Items.Select(d => new LedgerView
            {
                id = d.id, name = d.name, icon = Icon(d.icon), iconPath = d.icon, slot = d.slot, domain = d.domain, noDomain = d.noDomain, relic = d.relic, source = SourceLine(d),
                weaponType = d.slot == GearSlot.Weapon ? Weapons.Of(d.weaponType).name : "",
                owned = Enumerable.Range(0, 4).Select(r => ledger.Contains(d.id + ":" + r)).ToArray(),
            }).ToList();
            var o = Odds[LootTier - 1]; var c = ChampionOdds[LootTier - 1];
            GameState.DropOdds = new List<StatRow>();
            for (int i = 0; i < 4; i++) GameState.DropOdds.Add(new StatRow { label = ((Rarity)i).ToString(), now = Mathf.RoundToInt(o[i] * 100) + "%", next = Mathf.RoundToInt(c[i] * 100) + "%", source = "now = Warden's chests, vaults and lords; next = champions" });
            GameState.DropOdds.Add(new StatRow { label = "The map's boss", now = ((Rarity)BossRarity(LootTier)).ToString(), next = "", source = "choose 1 of 3, plus a relic you do not own" });
            GameState.GearCompare = Compare;
            GameEvents.GearChanged?.Invoke();
        }

        /// Rows "label: worn piece's value -> this piece's value" for the Armoury's "Worn now" comparison.
        static List<StatRow> Compare(string uid)
        {
            var p = Resolve(uid, "equip"); if (p == null) return new List<StatRow>();
            var d = GearTable.Get(p.id); var cur = Worn(d.slot); var cd = cur != null ? GearTable.Get(cur.id) : null;
            var stats = d.lines.Select(l => l.stat).Concat(cd != null ? cd.lines.Select(l => l.stat) : Enumerable.Empty<string>()).Distinct();
            var rows = new List<StatRow>();
            foreach (var s in stats)
            {
                float a = cd != null ? cd.Value(s, cur.rarity) : 0f, b = d.Value(s, p.rarity);
                if (a == 0 && b == 0) continue;
                rows.Add(new StatRow { label = Label(s), now = a != 0 ? Value(s, a) : "", next = b != 0 ? Value(s, b) : "", changed = a != b });
            }
            return rows;
        }
    }
}
