using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed class BattlePlan
    {
        public const string Muster = "The Muster", Flood = "The Flood", Rangers = "The Rangers", Guard = "The Guard";
        public const string SecondSurge = "Second Surge", RunnerPacks = "Runner Packs", CaptainsGuard = "Captain's Guard", RestlessShrine = "Restless Shrine";
        public const string NoShrine = "No Shrine", TwoCaptains = "Two Captains";
        public const float IronPerRisk = .5f;
        public const float HeraldLead = 4f, Act2 = 180f, Act3 = 315f, LordEntrance = 2.2f;
        public static readonly string[] Events = { SecondSurge, RunnerPacks, CaptainsGuard, RestlessShrine };
        public static readonly string[] Risks = { NoShrine, TwoCaptains };

        public sealed class Beat
        {
            public string kind, source;
            public float at, heraldAt = -1f;
            public int count;
            public bool complete;
            // (Core A, round 40 Purge seam) in a Purge: share = the part of the roll that must be dead for this beat (0.75 = the captain);
            // placed = it stands on the field from the start (extra captains, the Warden, elites, guarded shrines). Plan lane fills them.
            public float share = -1f;
            public bool placed, onCaptainArrival, afterClear;
            // count is the number of named bodies in this group, guards their escort.
            // For shrines count is one site. Core registers each enrolled guard's spawn serial here.
            public int guards;
            public string station;
            public HashSet<int> shrineGuards;
            public Vector3 where;
            public bool HasHerald => at < 0f ? !placed && (kind == "captain" || kind == "lord") : kind is "captain" or "shrine" or "warden" or "surge" or "elites" or "lord";
            public string Name => char.ToUpperInvariant(kind[0]) + kind.Substring(1);
        }

        public int Number { get; private set; }
        public int Peak { get; private set; }
        public string Army { get; private set; }
        public string Event { get; private set; }
        public int RiskCount { get; private set; }
        public readonly List<Beat> beats = new();
        public sealed class PackSettings
        {
            public int homes = 12, initialBodies = 20, cap = 28, refillBelow = 14, soldierXp = 18;
            public float spacing = 9f, sight = 8f, frontSight = 10f, coneCos = .8660254f;
            public float minLeg = 6f, maxLeg = 10f, walkSpeed = .6f;
            public float leash = 20f, loseSight = 6f, refillEvery = 10f, refillDistance = 25f;
        }
        static readonly Dictionary<int, PackSettings> packFields = new() { { 1, new PackSettings() } };
        public PackSettings Packs { get; private set; }
        // Roll and Standing count pre-arrival bodies. KillsToWin also includes incoming
        // captains, their escort, summons and the Lord when the province has a duel.
        public int Roll, Standing, PackMin, PackMax, Calls, CallSize, KillsToWin;
        public float PackSpacing;
        public bool IsPurge => Roll > 0;
        public int OpeningGroupBodies { get; private set; }
        public const float CaptainShare = .75f, SecondActShare = .4f;
        public const int ShrineGuardCount = 8;
        // Whole-roll pack quotas, ordered from the start outwards. Named groups draw from this
        // roll too. Neither a shrine's eight guards nor a second-line body is an extra kill.
        public int[] PackSizes = Array.Empty<int>(), CallSizes = Array.Empty<int>();
        const int PurgeCallCount = 14;
        public static readonly float[] CallHealthShares = Enumerable.Range(1, PurgeCallCount - 1)
            .Select(i => (PurgeCallCount - i) / (float)PurgeCallCount).ToArray();
        public static BattlePlan Current { get; internal set; } = For(1, null);
        public const float FirstCallDistance = 15f, CallRadius = 4f;
        public enum Member { Soldier, Runner, Heavy, Ranger, Wraith }
        public Member[][] PackMembers = Array.Empty<Member[]>();
        public int RangersEvery, RangersPerPack, WraithEvery;
        public float RunnerShare, HeavyShare;
        public bool TwoSides => !IsPurge && Number == 1 && Packs == null;
        public bool Camp => (IsPurge || Packs == null) && Number >= 4 && Army != Flood;
        public bool Altar => Number >= 5;
        public bool GuardChoice => IsPurge || Packs == null && Number >= 3 && Army != Flood;
        public static bool CanChoose(int n, Campaign.Province p) =>
            n >= 6 && p != null && !p.start && !p.stronghold && p.battle == "Hold";
        public static bool FixedMuster(Campaign.Province p) => p.start || p.stronghold || p.kind == "Lord" || p.battle == "Arena";

        public static string Description(string name) => name switch
        {
            Muster => "The usual dead: soldiers, runners, a captain.",
            Flood => "A flood of Risen Soldiers. Nothing else.",
            Rangers => "Few bodies. Many Grave Rangers.",
            Guard => "Grave Behemoths under two Bone Captains.",
            SecondSurge => "The dead surge twice.",
            RunnerPacks => "Packs of Grave Runners.",
            CaptainsGuard => "The captain brings his guard.",
            RestlessShrine => "A third shrine wakes.",
            NoShrine => "No shrine wakes here.",
            TwoCaptains => "Two more captains rise.",
            _ => ""
        };

        public static string MapLine(string name, Campaign.Province p)
        {
            string line = name == SecondSurge && p.battle == "Hold" && !p.stronghold && !Battle.OldThreat
                ? "The captain calls twice as many." : Description(name);
            if (p.faction?.Contains("Cinder") == true)
                line = line.Replace("Risen Soldiers", "Cinder Thralls").Replace("Grave Rangers", "Cinder Hurlers")
                    .Replace("Grave Runners", "Ember Runners").Replace("Bone Captains", "Ember Captains")
                    .Replace("Grave Behemoths", "Cinder Brutes").Replace("usual dead", "usual demons");
            return line;
        }

        public static BattlePlan For(int n, Campaign.Province province, int? skulls = null, float duration = 360f,
            bool? lord = null, float wardenAt = 180f)
        {
            var plan = new BattlePlan { Number = Mathf.Max(1, n) };
            plan.Army = n < 3 || province == null || FixedMuster(province) ? Muster : province.army ?? Muster;
            plan.Event = n < 3 || province == null || province.start || province.stronghold ? "" : province.eventName ?? "";
            var risks = CanChoose(n, province) ? Risks.Where(province.risksTaken.Contains).ToArray() : Array.Empty<string>();
            plan.RiskCount = risks.Length;
            int peak = n switch { 1 => 50, 2 => 70, 3 => 85, _ when n <= 6 => 100, _ => 110 };
            float scale = plan.Army switch { Flood => 1.2f, Rangers => .65f, Guard => .75f, _ => 1f };
            plan.Peak = Mathf.Min(110, Mathf.RoundToInt(peak * scale));
            void Add(string kind, float at, int count = 1, string source = "table") =>
                plan.beats.Add(new Beat { kind = kind, at = at, count = count, source = source });

            bool hold = province == null || province.battle == "Hold" && !province.stronghold;
            if (hold && !Battle.OldThreat)
            {
                plan.BuildPurge(province, skulls ?? province?.skulls ?? 0, lord ?? province?.kind == "Lord", risks, scale);
                return plan;
            }
            if (hold && packFields.TryGetValue(n, out var settings))
            {
                plan.Packs = settings;
                plan.Peak = settings.cap;
            }
            bool flood = plan.Army == Flood;
            if (hold)
            {
                if (plan.Packs != null) Add("captain", 120f);
                else if (!flood)
                {
                    Add("captain", 60f);
                    if (plan.Army == Guard || n >= 5) Add("captain", plan.Army == Guard ? 180f : 210f);
                    if (n >= 10 && plan.Army != Guard) Add("captain", 270f);
                    if (n >= 15 && plan.Army != Guard) Add("captain", 315f);
                    if (n >= 2) Add("warden", wardenAt);
                    if (n >= 3) Add("elites", Act3, 2);
                }
                if (!risks.Contains(NoShrine))
                {
                    Add("shrine", 105f);
                    if (n >= 3) Add("shrine", 270f);
                    if (plan.Event == RestlessShrine) Add("shrine", 195f, source: RestlessShrine);
                }
                if (plan.Packs == null) Add("surge", 240f);
                if (plan.Packs == null && (flood || plan.Event == SecondSurge)) Add("surge", 150f, source: flood ? Flood : SecondSurge);
                if (plan.Packs == null && risks.Contains(TwoCaptains))
                {
                    Add("captain", 120f, source: TwoCaptains);
                    Add("captain", 240f, source: TwoCaptains);
                }
                int skullCount = skulls ?? province?.skulls ?? 0;
                if (plan.Packs == null && skullCount >= 1) Add("captain", Progression.SkullCaptainAt, source: "skull");
                if (plan.Packs == null && skullCount >= 2) Add("elites", Progression.SkullElitesAt, Progression.SkullEliteCount, "skull");
                if (lord ?? province?.kind == "Lord") Add("lord", duration + LordEntrance);
                Add("reaping", Reaping.From);
                if (!(lord ?? province?.kind == "Lord")) Add("ending", duration);
            }
            if (!hold && province?.battle == "March" && flood)
            {
                Add("surge", 150f, source: SecondSurge);
                Add("surge", 240f, source: Flood);
            }
            if (!hold && province?.battle == "March" && plan.Army == Guard)
            {
                Add("captain", 60f, source: Guard);
                Add("captain", 180f, source: Guard);
            }
            if (plan.Packs == null && !flood && n >= 3 && (hold || province?.battle == "March"))
            {
                if (hold || plan.Army == Rangers) Add("rangers", 150f, 4);
                if (plan.Army == Rangers) { Add("rangers", 45f, 4); Add("rangers", 255f, 4); }
                if (hold && n >= 10) Add("wraiths", 270f, 4);
                if (plan.Army == Guard) Add("heavy", 270f);
            }
            if (plan.Packs == null && plan.Event == RunnerPacks)
                foreach (float t in new[] { 90f, 180f, 270f }) Add("runners", t, 10, RunnerPacks);
            plan.beats.Sort((a, b) => a.at != b.at ? a.at.CompareTo(b.at) : string.CompareOrdinal(a.source, b.source));
            return plan;
        }

        void BuildPurge(Campaign.Province province, int skulls, bool lord, string[] risks, float armyScale)
        {
            bool narrow = province?.battleScene is "Battle_VesperAbbey" or "Battle_Cinderwick";
            // Keep fewer homes occupied at once. The rest of the fixed roll is found
            // on subsequent circuits, including repeated visits to the narrow roads.
            var (roll, roadRoll, wide, road, spacing, size) = Number switch
            {
                1 => (144, 156, 44, 18, 18, 14),
                2 => (184, 192, 56, 22, 18, 16),
                3 => (220, 224, 64, 26, 19, 18),
                _ => (276, 264, 72, 32, 19, 20)
            };
            Roll = Mathf.RoundToInt((narrow ? roadRoll : roll) * armyScale * (lord ? .8f : 1f));
            Standing = Mathf.Min(Roll, narrow ? road : wide);
            PackSpacing = narrow ? (Number < 3 ? 12 : 13) : spacing;
            Peak = 110;
            // Numbers of packs by increasing size. The plain first roll has 69 homes:
            // 12 singles, 42 pairs, 12 trios and three fours.
            var counts = Number switch
            {
                1 => new[] { 12, 42, 12, 3 }, 2 => new[] { 50, 28 },
                3 => new[] { 44, 28, 12 }, _ => new[] { 32, 22, 10, 5 }
            };
            PackMin = Number == 1 ? 1 : Number <= 3 ? 2 : 3;
            bool flood = Army == Flood;
            if (flood) { PackMin = 5; counts = new[] { 1, 1, 1, 1 }; }
            PackMax = PackMin + counts.Length - 1;
            PackSizes = ResizePacks(counts.SelectMany((count, i) => Enumerable.Repeat(PackMin + i, count)).ToArray(), Roll);
            Packs = new PackSettings { initialBodies = Standing, homes = PackSizes.Length, cap = Peak,
                refillBelow = Standing, spacing = PackSpacing, refillDistance = 22f, refillEvery = 2f };
            RangersEvery = Army == Rangers ? 1 : !flood && Number >= 3 ? 3 : 0;
            RangersPerPack = Army == Rangers ? 2 : RangersEvery > 0 ? 1 : 0;
            WraithEvery = !flood && Number >= 10 ? 5 : 0;
            HeavyShare = Army == Guard ? .30f : flood || Number < 4 ? 0f : Number >= 15 ? .24f : .12f;
            RunnerShare = flood || Number == 1 ? 0f : .25f;
            PackMembers = MakePackMembers(new System.Random((province?.packSeed ?? 0) ^ Number));

            Beat Add(string kind, int count = 1, int guards = 0, string source = "table",
                bool placed = true, float share = -1f, bool arrival = false, bool clear = false)
            {
                var beat = new Beat { kind = kind, count = count, guards = guards, source = source, at = -1f,
                    placed = placed, share = share, onCaptainArrival = arrival, afterClear = clear };
                if (placed) beat.station = kind switch { "warden" => "placeMiddle", "elites" => "farThird",
                    "shrine" or "captain" => "placeSlot", _ => "packHome" };
                else if (kind is "captain" or "lord") beat.station = "gate";
                if (kind == "shrine") beat.shrineGuards = new HashSet<int>();
                beats.Add(beat);
                return beat;
            }

            if (!risks.Contains(NoShrine))
            {
                Add("shrine", guards: ShrineGuardCount);
                if (Number >= 3) Add("shrine", guards: ShrineGuardCount);
                if (Event == RestlessShrine) Add("shrine", guards: ShrineGuardCount, source: RestlessShrine);
            }
            if (!flood)
            {
                if (Number >= 2) Add("warden", guards: province?.battleScene == "Battle_GallowsHeath" && province.fieldDepth >= 3 ? 6 : 8);
                if (Number >= 3)
                {
                    int eliteSize = Number >= 15 ? 4 : Number >= 7 ? 3 : 2;
                    Add("elites", eliteSize);
                    Add("elites", eliteSize);
                }
                for (int tier = 5; tier <= 15 && Number >= tier; tier += 5) Add("captain", guards: 4);
                if (Army == Guard) Add("heavy", source: Guard);
            }
            if (skulls >= 1) Add("captain", guards: 4, source: "skull");
            if (skulls >= 2) Add("elites", Progression.SkullEliteCount, source: "skull");
            if (risks.Contains(TwoCaptains))
                for (int i = 0; i < 2; i++) Add("captain", guards: 4, source: TwoCaptains);
            if (Event == RunnerPacks)
                for (int i = 0; i < 3; i++) Add("runners", 10, source: RunnerPacks);

            OpeningGroupBodies = (Camp ? 9 : 0) + beats.Sum(b => b.guards + (b.kind == "shrine" ? 0 : b.count));
            Add("act2", placed: false, share: SecondActShare);
            var captain = Add("captain", Army == Guard ? 2 : 1, Event == CaptainsGuard ? 8 : 2,
                placed: false, share: CaptainShare);
            Add("act3", placed: false, arrival: true);
            Add("reaping", placed: false, arrival: true);
            Add(lord ? "lord" : "ending", placed: false, clear: true);
            Calls = 1 + CallHealthShares.Length;
            CallSize = size;
            CallSizes = Enumerable.Repeat(size, Calls).ToArray();
            if (Event == SecondSurge) { CallSizes[0] *= 2; CallSizes[2] *= 2; }
            KillsToWin = Roll + captain.count + captain.guards + CallSizes.Sum() + (lord ? 1 : 0);
        }

        // Enrolled guards and named posts spend roll bodies before ordinary homes.
        internal int[] ResizePacks(int[] template, int bodies)
        {
            if (bodies <= 0) return Array.Empty<int>();
            if (bodies < PackMin) return new[] { bodies };
            if (template.Sum() == bodies) return template;
            int minHomes = Mathf.CeilToInt(bodies / (float)PackMax);
            if (minHomes > bodies / PackMin)
                return new[] { bodies - PackMin * (minHomes - 1) }.Concat(Enumerable.Repeat(PackMin, minHomes - 1)).ToArray();
            int packCount = Mathf.Clamp(Mathf.RoundToInt(bodies / (float)template.Average()), minHomes, bodies / PackMin);
            var sizes = new int[packCount];
            for (int i = 0; i < sizes.Length; i++) sizes[i] = template[i * template.Length / packCount];
            int difference = bodies - sizes.Sum();
            for (int i = 0; difference != 0; i = (i + 1) % sizes.Length)
            {
                int step = Math.Sign(difference);
                int size = sizes[i] + step;
                if (size < PackMin || size > PackMax) continue;
                sizes[i] = size;
                difference -= step;
            }
            Array.Sort(sizes);
            return sizes;
        }

        Member[][] MakePackMembers(System.Random rng)
        {
            var packs = PackSizes.Select(size => new Member[size]).ToArray();
            var free = new List<(int pack, int member)>(Roll);
            for (int i = 0; i < packs.Length; i++)
            {
                var pack = packs[i];
                int next = 0;
                if (RangersEvery != 0 && (i + 1) % RangersEvery == 0)
                    while (next < RangersPerPack) pack[next++] = Member.Ranger;
                if (WraithEvery != 0 && (i + 1) % WraithEvery == 0) pack[next++] = Member.Wraith;
                while (next < pack.Length) free.Add((i, next++));
            }
            // Reserve the named ranged slots first. Heavy and runner shares apply to
            // the whole roll, including those slots. Shuffle only the eligible members.
            int heavy = Mathf.RoundToInt(Roll * HeavyShare);
            int runners = Mathf.RoundToInt(Roll * RunnerShare);
            for (int i = 0; i < Math.Min(free.Count, heavy + runners); i++)
            {
                int j = rng.Next(i, free.Count);
                (free[i], free[j]) = (free[j], free[i]);
                var slot = free[i];
                packs[slot.pack][slot.member] = i < heavy ? Member.Heavy : Member.Runner;
            }
            return packs;
        }

        EnemyKind OrdinaryMember(Battle b, float sample)
        {
            if (sample < HeavyShare && b.kHeavy != null) return b.kHeavy;
            if (sample < HeavyShare + RunnerShare && b.kRunner != null) return b.kRunner;
            return b.kHorde;
        }

        public int TargetAlive(float t)
        {
            if (IsPurge) return 0;
            float share = t < 30f ? Mathf.Lerp(.16f, .2f, t / 30f) :
                t < 90f ? Mathf.Lerp(.2f, .4f, (t - 30f) / 60f) :
                t < 200f ? Mathf.Lerp(.4f, .7f, (t - 90f) / 110f) :
                Mathf.Lerp(.7f, 1f, (t - 200f) / 100f);
            return Mathf.RoundToInt(Peak * share);
        }

        public EnemyKind HordeKind(Battle b)
        {
            if (IsPurge) return OrdinaryMember(b, UnityEngine.Random.value);
            if (Number == 1 || Army == Flood) return b.kHorde;
            float heavy = Army == Guard && b.time >= 60f ? .30f : Number >= 4 && b.time >= 150f ? (Number >= 15 ? .24f : .12f) : 0f;
            float runner = Mathf.InverseLerp(110f, 180f, b.time) * .25f;
            float roll = UnityEngine.Random.value;
            if (roll < heavy) return b.kHeavy;
            return b.kRunner != null && roll < heavy + runner ? b.kRunner : b.kHorde;
        }

        // Grave-iron is indivisible. Round a half up once for the entire battle.
        public int BonusIron(int earned) => Mathf.FloorToInt(earned * RiskCount * IronPerRisk + .5f);

        internal void FilterPlaces(FieldPlaces p)
        {
            if (!Camp) { p.all.Remove(p.reliquary); p.reliquary = null; }
            if (!Altar) { p.all.Remove(p.altar); p.altar = null; }
            int count = beats.Count(b => b.kind == "shrine");
            while (p.shrines.Count > count)
            {
                var last = p.shrines[p.shrines.Count - 1];
                p.all.Remove(last); p.shrines.Remove(last);
            }
        }
    }
}
