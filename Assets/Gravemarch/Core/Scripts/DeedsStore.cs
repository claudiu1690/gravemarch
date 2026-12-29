// Owner: stream A (Deeds + Setups, round A1, 18 Dec). The Deeds save: its own small file, gravemarch_deeds.json,
// beside the campaign save (so -savedir, the autotest save folder, the hall sandbox and editor tests all move it too).
// Both heroes in one file: done ids, unread ids (for the pips), the Captains met, the last setup per hero and a small
// tracker for the march in progress (flasks drunk, Paths finished, sockets used), so the campaign checkpoint and its
// SaveVersion never change. Nothing here is ever reset: START ANEW and a new march keep every Deed.
// The sandbox exe holds a mock set in memory and never writes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class DeedsStore
    {
        public const string FileName = "gravemarch_deeds.json";
        const int FileVersion = 1;
        internal const string UnreadableSuffix = ".unreadable";

        [Serializable]
        sealed class MarchTracker
        {
            public bool open;
            /// The march was already running when this tracker began (a save from before Deeds): the whole-march Feats
            /// (no flask, empty sockets) cannot be proven for it.
            public bool partial;
            /// Test or mock Lord wins (the hall's mock wins, -lordwins): the Lord-win rows are not written from them.
            public bool testWins;
            public bool socketsUsed;
            public int seed, flasks, paths;
            public List<string> deeds = new();
        }

        [Serializable]
        sealed class HeroEntry
        {
            public string hero = "";
            public string lastSetup = "";
            public MarchTracker march = new();
            // C4 (optional; an older file loads them empty): the Loadouts the player wears his own look on, and how many
            // Loadout looks he has seen on the Loadout screen.
            public List<string> ownLook = new();
            public int looksSeen;
        }

        [Serializable]
        sealed class FileData
        {
            public int version = FileVersion;
            public List<string> done = new();
            public List<string> unread = new();
            public List<string> captains = new();
            public List<HeroEntry> heroes = new();
        }

        /// Editor tests and tools: write this file instead (never the owner's).
        public static string PathOverride;

        public static string FilePath
        {
            get
            {
                if (!string.IsNullOrEmpty(PathOverride)) return PathOverride;
                string folder = Path.GetDirectoryName(Campaign.SavePath);
                return string.IsNullOrEmpty(folder) ? FileName : Path.Combine(folder, FileName);
            }
        }

        /// The sandbox exe (and -deedsmock in a debug player): a fixed mock set in memory, never written.
        public static bool Mock
        {
            get
            {
#if GM_SANDBOX
                return true;
#elif GM_DEBUG || UNITY_EDITOR
                return mockRequested ??= Array.Exists(Environment.GetCommandLineArgs(),
                    a => string.Equals(a, "-deedsmock", StringComparison.OrdinalIgnoreCase));
#else
                return false;
#endif
            }
        }
#if !GM_SANDBOX && (GM_DEBUG || UNITY_EDITOR)
        static bool? mockRequested;
        static MockLevel? mockLevel;

        /// C6: which mock set a debug player holds: "-deedsmock" (mid: the sandbox's), "-deedsmock all" (every Deed
        /// done) or "-deedsmock none" (no Deed done, a first launch). A test may switch it (null: back to the file).
        internal static void UseMock(MockLevel? level)
        {
            mockRequested = level != null;
            mockLevel = level;
            Unload();
        }

        static MockLevel RequestedLevel
        {
            get
            {
                if (mockLevel.HasValue) return mockLevel.Value;
                var args = Environment.GetCommandLineArgs();
                int i = Array.FindIndex(args, a => string.Equals(a, "-deedsmock", StringComparison.OrdinalIgnoreCase));
                string word = i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
                var asked = string.Equals(word, "all", StringComparison.OrdinalIgnoreCase) ? MockLevel.All
                    : string.Equals(word, "none", StringComparison.OrdinalIgnoreCase) ? MockLevel.None : MockLevel.Mid;
                mockLevel = asked;
                return asked;
            }
        }
#else
        static MockLevel RequestedLevel => MockLevel.Mid;
#endif

        /// The mock sets (C6): Mid is the sandbox's (the Knight 4 of 7 open), All every Deed done, None nothing done.
        internal enum MockLevel { Mid, All, None }

        /// A test run (autotest, clip capture) writes only when its save folder was moved off the owner's.
        static bool CanWrite
        {
            get
            {
                if (Mock) return false;
                if (!string.IsNullOrEmpty(PathOverride)) return true;
                bool testRun = AutoPilot.Requested() || ClipCapture.Requested();
                return !testRun || !string.IsNullOrEmpty(Campaign.SavePathOverride);
            }
        }

        static FileData data;
        static string loadedFrom;
        static readonly HashSet<string> doneSet = new(StringComparer.Ordinal);
        static readonly HashSet<string> unreadSet = new(StringComparer.Ordinal);

        /// A Deed was done just now (not raised for rows filled in from an old save). Screens queue their plate on it.
        public static event Action<DeedDef> Earned;

        // ---------------------------------------------------------------- reading

        public static bool IsDone(string id) { Ensure(); return id != null && doneSet.Contains(id); }
        public static bool IsUnread(string id) { Ensure(); return id != null && unreadSet.Contains(id); }
        public static int DoneCount { get { Ensure(); return doneSet.Count(id => DeedsCatalogue.Find(id) != null); } }
        public static int UnreadCount { get { Ensure(); return unreadSet.Count(id => DeedsCatalogue.Find(id) != null); } }
        public static IReadOnlyList<string> Done { get { Ensure(); return data.done.AsReadOnly(); } }
        public static IReadOnlyList<string> Unread { get { Ensure(); return data.unread.AsReadOnly(); } }
        public static IReadOnlyList<string> CaptainsDefeated { get { Ensure(); return data.captains.AsReadOnly(); } }

        /// Deeds done in the hero's march in progress (or the one that just ended), in order.
        public static IReadOnlyList<string> MarchDeeds(string hero) { Ensure(); return Entry(hero).march.deeds.AsReadOnly(); }
        public static int MarchPaths(string hero) { Ensure(); return Entry(hero).march.paths; }
        public static int MarchFlasks(string hero) { Ensure(); return Entry(hero).march.flasks; }

        /// The setup the hero last began a march with ("" = never chosen). Round A2/A6 read and write it.
        public static string LastSetup(string hero) { Ensure(); return Entry(hero).lastSetup ?? ""; }
        public static void SetLastSetup(string hero, string setupId)
        {
            Ensure();
            var entry = Entry(hero);
            if (entry.lastSetup == (setupId ?? "")) return;
            entry.lastSetup = setupId ?? "";
            Write();
        }

        /// C4: true when the player chose his own Lord look for this Loadout instead of the Loadout's armour.
        public static bool WearsOwnLook(string hero, string setupId)
        {
            Ensure();
            return !string.IsNullOrEmpty(setupId) && Entry(hero).ownLook.Contains(setupId);
        }

        /// C4: wear his own look (true) or the Loadout's armour (false) for this Loadout; saved like every Deeds change.
        public static void SetOwnLook(string hero, string setupId, bool own)
        {
            Ensure();
            if (string.IsNullOrEmpty(setupId)) return;
            var list = Entry(hero).ownLook;
            if (own == list.Contains(setupId)) return;
            if (own) list.Add(setupId);
            else list.RemoveAll(id => id == setupId);
            Write();
        }

        /// C4: how many Loadout looks the hero has seen on the Loadout screen.
        public static int LooksSeen(string hero) { Ensure(); return Entry(hero).looksSeen; }

        public static void MarkLooksSeen(string hero, int count)
        {
            Ensure();
            var entry = Entry(hero);
            count = Math.Max(0, count);
            if (entry.looksSeen == count) return;
            entry.looksSeen = count;
            Write();
        }

        public static void MarkRead(string id)
        {
            Ensure();
            if (id == null || !unreadSet.Remove(id)) return;
            data.unread.Remove(id);
            Write();
        }

        public static void MarkAllRead()
        {
            Ensure();
            if (unreadSet.Count == 0) return;
            unreadSet.Clear();
            data.unread.Clear();
            Write();
        }

        // ---------------------------------------------------------------- writing

        /// Marks a Deed done (at once on disk). Returns true only the first time. quiet: filled in from an old save, so
        /// no plate is raised for it.
        public static bool Record(string id, bool quiet = false)
        {
            Ensure();
            var deed = DeedsCatalogue.Find(id);
            if (deed == null) { Debug.LogWarning("[Deeds] unknown id " + id); return false; }
            if (!doneSet.Add(id)) return false;
            data.done.Add(id);
            if (unreadSet.Add(id)) data.unread.Add(id);
            string hero = GM.I && GM.I.campaign != null ? GM.I.campaign.HeroId : HeroKit.Current.id;
            var march = Entry(hero).march;
            if (!quiet && march.open) march.deeds.Add(id);
            Write();
            Debug.Log($"[Deeds] done {id} \"{deed.Sentence}\"{(quiet ? " (from the save)" : "")} total={DoneCount}/{DeedsCatalogue.Count}");
            if (!quiet) Earned?.Invoke(deed);
            return true;
        }

        /// Adds a Captain to the ones met; true when it is new.
        internal static bool AddCaptain(string name)
        {
            Ensure();
            if (string.IsNullOrEmpty(name) || data.captains.Contains(name)) return false;
            data.captains.Add(name);
            Write();
            return true;
        }

        // ---------------------------------------------------------------- the march in progress

        internal static void BeginMarch(string hero, int seed, bool testWins)
        {
            Ensure();
            Entry(hero).march = new MarchTracker { open = true, seed = seed, testWins = testWins };
            Write();
        }

        /// Continue: keep the tracker of the same march; a march from before Deeds gets a partial one.
        internal static void ResumeMarch(string hero, int seed)
        {
            Ensure();
            var entry = Entry(hero);
            if (entry.march.open && entry.march.seed == seed) return;
            entry.march = new MarchTracker { open = true, partial = true, seed = seed };
            Write();
        }

        internal static void EndMarch(string hero)
        {
            Ensure();
            var march = Entry(hero).march;
            if (!march.open) return;
            march.open = false;
            Write();
        }

        internal static bool MarchOpen(string hero) { Ensure(); return Entry(hero).march.open; }
        internal static bool MarchPartial(string hero) { Ensure(); return Entry(hero).march.partial; }
        internal static bool MarchTestWins(string hero) { Ensure(); return Entry(hero).march.testWins; }
        internal static bool MarchSocketsUsed(string hero) { Ensure(); return Entry(hero).march.socketsUsed; }

        internal static void MarchFlask(string hero)
        {
            Ensure();
            var march = Entry(hero).march;
            if (!march.open) return;
            march.flasks++;
            Write();
        }

        internal static int MarchPathFinished(string hero)
        {
            Ensure();
            var march = Entry(hero).march;
            if (!march.open) return 0;
            march.paths++;
            Write();
            return march.paths;
        }

        internal static void MarchSockets(string hero)
        {
            Ensure();
            var march = Entry(hero).march;
            if (!march.open || march.socketsUsed) return;
            march.socketsUsed = true;
            Write();
        }

        // ---------------------------------------------------------------- file

        /// Drops what is in memory; the next read loads the file again (tests, a changed save folder).
        public static void Unload()
        {
            data = null;
            loadedFrom = null;
            doneSet.Clear();
            unreadSet.Clear();
        }

        static void Ensure()
        {
            string path = Mock ? "<mock>" : FilePath;
            if (data != null && loadedFrom == path) return;
            Unload();
            loadedFrom = path;
            data = Mock ? MockSet() : Read(path);
            data.done ??= new List<string>();
            data.unread ??= new List<string>();
            data.captains ??= new List<string>();
            data.heroes ??= new List<HeroEntry>();
            // Ids that no longer exist stay in the file (a later Path rename must not lose them) but never count.
            data.done = data.done.Where(id => !string.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).ToList();
            data.unread = data.unread.Where(id => !string.IsNullOrEmpty(id) && data.done.Contains(id)).Distinct(StringComparer.Ordinal).ToList();
            doneSet.UnionWith(data.done);
            unreadSet.UnionWith(data.unread);
            foreach (var entry in data.heroes)
            {
                entry.march ??= new MarchTracker();
                entry.march.deeds ??= new List<string>();
                entry.ownLook ??= new List<string>();
            }
        }

        static bool Readable(string path)
        {
            try { return JsonUtility.FromJson<FileData>(File.ReadAllText(path)) != null; }
            catch (Exception) { return false; }
        }

        static FileData Read(string path)
        {
            if (CanWrite) SaveFiles.Recover(path, Readable);
            try
            {
                if (!File.Exists(path)) return new FileData();
                var read = JsonUtility.FromJson<FileData>(File.ReadAllText(path));
                if (read == null) throw new InvalidDataException("empty Deeds file");
                return read;
            }
            catch (Exception e)
            {
                // Keep the unreadable file beside the new one; never overwrite what the player earned.
                Debug.LogWarning("[Deeds] could not read " + path + ": " + e.Message);
                try
                {
                    if (File.Exists(path))
                    {
                        string aside = path + UnreadableSuffix;
                        for (int copy = 2; File.Exists(aside); copy++) aside = $"{path}.{copy}{UnreadableSuffix}";
                        File.Move(path, aside);
                    }
                }
                catch (Exception moveError) { Debug.LogWarning("[Deeds] could not set the unreadable file aside: " + moveError.Message); }
                return new FileData();
            }
        }

        static void Write()
        {
            if (!CanWrite || data == null || loadedFrom == null || loadedFrom != FilePath) return;
            try
            {
                string path = loadedFrom;
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                data.version = FileVersion;
                SaveFiles.Write(path, JsonUtility.ToJson(data, true));
            }
            catch (Exception e) { Debug.LogWarning("[Deeds] save failed: " + e.Message); }
        }

        static HeroEntry Entry(string hero)
        {
            hero = hero == DeedsCatalogue.Sorcerer ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
            var entry = data.heroes.Find(h => h.hero == hero);
            if (entry != null) return entry;
            entry = new HeroEntry { hero = hero };
            data.heroes.Add(entry);
            return entry;
        }

        /// The sandbox's mock progress: the Knight's Frost banner full, a first Hex Path, some Lords, Domains and Feats,
        /// a Sorcerer Path or two, and a few unread rows for the pips.
        static FileData MockSet()
        {
            var mock = new FileData();
            void Add(string id, bool unread = false)
            {
                if (DeedsCatalogue.Find(id) == null || mock.done.Contains(id)) return;
                mock.done.Add(id);
                if (unread) mock.unread.Add(id);
            }
            var level = RequestedLevel;
            if (level != MockLevel.Mid)
            {
                if (level == MockLevel.All)
                {
                    foreach (var deed in DeedsCatalogue.All) Add(deed.Id);
                    mock.captains.AddRange(DeedsCatalogue.Captains);
                }
                mock.heroes.Add(new HeroEntry { hero = DeedsCatalogue.Knight });
                mock.heroes.Add(new HeroEntry { hero = DeedsCatalogue.Sorcerer });
                return mock;
            }
            foreach (var path in DeedsCatalogue.Banner(DeedsCatalogue.Knight, Domain.Frost)) Add(path.Id);
            var hex = DeedsCatalogue.Banner(DeedsCatalogue.Knight, Domain.Hex).FirstOrDefault();
            if (hex != null) Add(hex.Id, true);
            var attack = DeedsCatalogue.Banner(DeedsCatalogue.Knight, Domain.Iron, noDomain: true).FirstOrDefault();
            if (attack != null) Add(attack.Id);
            foreach (var path in DeedsCatalogue.Banner(DeedsCatalogue.Sorcerer, Domain.Blood).Take(2)) Add(path.Id);
            foreach (var lord in DeedsCatalogue.OfKind(DeedKind.Lord).Take(3)) Add(lord.Id);
            Add(DeedsCatalogue.LordWinsId(DeedsCatalogue.Knight, 1));
            Add(DeedsCatalogue.DomainId(Domain.Frost, 3));
            Add(DeedsCatalogue.DomainId(Domain.Frost, 6));
            Add(DeedsCatalogue.DomainId(Domain.Hex, 3), true);
            Add(DeedsCatalogue.FeatRegent(DeedsCatalogue.Knight));
            Add(DeedsCatalogue.FeatNoFlask, true);
            mock.captains.AddRange(DeedsCatalogue.Captains.Take(3));
            mock.heroes.Add(new HeroEntry { hero = DeedsCatalogue.Knight });
            mock.heroes.Add(new HeroEntry { hero = DeedsCatalogue.Sorcerer });
            return mock;
        }
    }
}
