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
            public bool placed;
            public Vector3 where;
            public bool HasHerald => kind is "captain" or "shrine" or "warden" or "surge" or "elites" or "lord";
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
        public static BattlePlan Current { get; internal set; } = For(1, null);
        public PackSettings Packs { get; private set; }
        // (Core A, round 40 Purge seam; docs/briefs/r40_purge_build.md sections 1-2) filled by the Plan lane for a Purge, 0 = not a Purge plan yet:
        // Roll = bodies that belong to the field before the captain; Standing = how many stand at once; PackMin/PackMax = pack sizes;
        // PackSpacing = metres between homes; Calls / CallSize = the captain's summons; KillsToWin = the roll plus calls (XP progress).
        public int Roll, Standing, PackMin, PackMax, Calls, CallSize, KillsToWin;
        public float PackSpacing;
        public bool TwoSides => Number == 1 && Packs == null;
        public bool Camp => Packs == null && Number >= 4 && Army != Flood;
        public bool Altar => Number >= 5;
        public bool GuardChoice => Packs == null && Number >= 3 && Army != Flood;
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
            string line = Description(name);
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

        public int TargetAlive(float t)
        {
            float share = t < 30f ? Mathf.Lerp(.16f, .2f, t / 30f) :
                t < 90f ? Mathf.Lerp(.2f, .4f, (t - 30f) / 60f) :
                t < 200f ? Mathf.Lerp(.4f, .7f, (t - 90f) / 110f) :
                Mathf.Lerp(.7f, 1f, (t - 200f) / 100f);
            return Mathf.RoundToInt(Peak * share);
        }

        public EnemyKind HordeKind(Battle b)
        {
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
