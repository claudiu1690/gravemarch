using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        public bool purge;
        BattlePlan.PackSettings purgePackRules;
        BattleMarkers purgeMarkers;
        readonly List<int> purgeSizes = new();
        readonly List<(BattlePlan.Beat beat, EnemyKind lead, int size, Vector3 preferred)> pendingPosts = new();
        readonly Queue<(Vector3 position, int number, int size)> pendingCalls = new();
        Vector3 purgeGate;
        float purgeOuterDistance, farthestHome;
        Vector3 rallyPoint;
        float rallyMoveUntil;
        bool rallyPending;
        internal float nearestCallBody = float.PositiveInfinity;
        Enemy purgeCaptain;
        readonly Enemy[] purgeGuardRank = new Enemy[6];
        internal int guardBlocks, liveCaptainCalls;
        BattlePlan.Beat arrivalBeat;
        float heraldLeft, refillLeft, lastPackDelay;
        int arrivalCount, callsQueued, initialStanding, heraldFrame;
        internal int killsAtArrival, levelsAtArrival, rollAtHerald;
        internal bool FixturePlan => fakePurge;
        bool fakePurge, captainSlain, purgeCleared;
        Random.State refillRandom;
        readonly HashSet<int> markedMarchGroups = new();
        internal bool lastMarch, entryRosterOk;
        internal int callsRaised, summoned, quietChasingPeak, gapsOverEight, offscreenWakes, badPlacements;
        internal float shareAge = -1, arrivalAge = -1, slainAge = -1, clearAge = -1;
        internal bool QuietPurge => shareAge < 0;
        internal int SecondLine => Mathf.Max(0, GameState.FieldRoll - PlacedTotal);
        internal int StandingTarget => Mathf.Min(BattlePlan.Current.Standing, crowdCap);
        internal bool PurgePerf => AutoPilot.I && AutoPilot.PurgeLoad;

        // A blank seam in a lane copy keeps the existing director until PLAN arrives.
        // The fixture supplies only the two rows the Core proof exercises.
        void ConfigurePurge()
        {
            var plan = BattlePlan.Current;
            purgeMarkers = FindAnyObjectByType<BattleMarkers>();
            if (plan.Roll == 0 && AutoPilot.Requested() && Environment.GetCommandLineArgs().Contains("-purgefake")
                && (plan.Number == 1 || plan.Number == 4))
            {
                fakePurge = true;
                bool first = plan.Number == 1;
                bool road = purgeMarkers && purgeMarkers.kind == "March";
                bool small = road || fieldRadius < 45f;
                plan.Roll = first ? 80 : 144;
                plan.Standing = small ? (first ? 24 : 36) : (first ? 80 : 104);
                plan.PackMin = first ? 1 : 3;
                plan.PackMax = first ? 3 : 6;
                plan.PackSpacing = small ? (first ? 12 : 13) : (first ? 13 : 17);
                plan.Calls = 5;
                plan.CallSize = first ? 8 : 12;
                plan.KillsToWin = plan.Roll + 1 + 2 + plan.Calls * plan.CallSize;
                foreach (var beat in plan.beats)
                {
                    if (beat.kind == "captain") beat.share = .75f;
                    if (beat.kind is "warden" or "elites" or "shrine") beat.placed = true;
                }
            }
            purge = plan.Roll > 0 && plan.Standing > 0 && plan.PackMin > 0 && plan.PackMax >= plan.PackMin && plan.PackSpacing > 0;
            if (!purge) return;
            purgePackRules = new BattlePlan.PackSettings { spacing = plan.PackSpacing, refillDistance = 22, refillEvery = 2 };
            GameState.FieldRoll = GameState.FieldLeft = plan.Roll;
            arrivalBeat = plan.beats.Find(b => b.kind == "captain" && !b.placed && b.share > 0);
            arrivalCount = Mathf.Max(1, plan.beats.Where(b => b.kind == "captain" && !b.placed && b.share > 0).Sum(b => b.count));
        }

        internal static bool FieldVisible(Vector3 foot)
        {
            var cam = GM.I ? GM.I.cam : null;
            if (!cam) return false;
            for (int i = 0; i < 2; i++)
            {
                var p = cam.WorldToViewportPoint(foot + Vector3.up * (i == 0 ? .15f : 1.6f));
                if (p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1) return true;
            }
            return false;
        }

        bool PurgeBodyFits(Vector3 p) => Flat(p - centre).sqrMagnitude <= fieldRadius * fieldRadius;

        bool PurgeHomeClear(Vector3 p)
        {
            if (!PurgeBodyFits(p)) return false;
            if (places)
                foreach (var place in places.all)
                    if (Flat(p - place.pos).sqrMagnitude < 36f) return false;
            return true;
        }

        Vector3 PurgeGround(Vector3 p, float heroClearance = 0f)
        {
            bool Clear(Vector3 point) => heroClearance <= 0f ||
                Flat(point - Hero.I.transform.position).sqrMagnitude >= heroClearance * heroClearance;
            if (nav.Snap(p, 2f, out var q) && nav.Reached(q) && PurgeBodyFits(q) && Clear(q)) return q;
            Vector3 closest = heroStart;
            float best = float.PositiveInfinity;
            foreach (var cell in fieldCells)
            {
                if (!Clear(cell)) continue;
                float d = Flat(cell - p).sqrMagnitude;
                if (d < best) { best = d; closest = cell; }
            }
            return closest;
        }

        void PlacePurge()
        {
            if (nav == null) { Debug.LogError("[Purge] missing walk grid"); return; }
            var plan = BattlePlan.Current;
            for (int i = 0; i < nav.w * nav.h; i++)
            {
                if (!nav.IsWalk(i)) continue;
                var p = nav.Centre(i);
                if (PurgeBodyFits(p) && nav.Reached(p)) fieldCells.Add(p);
            }
            if (fieldCells.Count == 0) { Debug.LogError("[Purge] no reachable field cells"); return; }
            farthestHome = fieldCells.Max(p => Flat(p - heroStart).magnitude);
            purgeOuterDistance = Mathf.Min(30f, .67f * farthestHome);
            int seed = AutoPilot.I && AutoPilot.Seed >= 0 ? AutoPilot.Seed : Random.Range(0, int.MaxValue);
            var saved = Random.state;
            Random.InitState(seed);
            try
            {
                GameState.ActIndex = act = 1;
                placesStarted = true;
                FieldPlaces.PlanHook += plan.FilterPlaces;
                try { BeginPlaces(); }
                finally { FieldPlaces.PlanHook -= plan.FilterPlaces; }
                if (reaping != null && !plan.GuardChoice) reaping.guardOffered = true;
                AdoptPlaceGuards();
                var marker = purgeMarkers;
                Transform gate = marker && marker.kind == "March" && marker.site ? marker.site :
                    marker && marker.gateA ? marker.gateA : marker && marker.holdGateA ? marker.holdGateA.transform :
                    marker ? marker.gate : null;
                purgeGate = PurgeGround(gate ? gate.position : captainSpot);
                foreach (var beat in plan.beats.Where(beat => beat.placed).OrderByDescending(beat => beat.kind == "warden"))
                    PlaceNamedBeat(beat);

                MakePurgeSizes(SecondLine - pendingPosts.Sum(post => post.size));
                int target = PurgePerf ? 104 : StandingTarget;
                for (int side = 0; side < 2 && purgeSizes.Count > 0; side++)
                {
                    int index = plan.Number == 1 && side == 1 ? purgeSizes.IndexOf(2) : 0;
                    if (index < 0) index = 0;
                    int size = purgeSizes[index];
                    if (PlacedTotal + size > target) break;
                    if (FindPackSite(size, side, true, false, false, 1, null, out var site) ||
                        FindPackSite(size, side, false, false, false, 1, null, out site))
                    {
                        PlaceOrdinary(site, size, false);
                        field[field.Count - 1].entryPack = true;
                        purgeSizes.RemoveAt(index);
                    }
                }
                PlacePendingPosts(false);
                var homes = PurgeLayout();
                foreach (var home in homes)
                {
                    if (PlacedTotal >= target || purgeSizes.Count == 0) break;
                    TryPurgePack(target - PlacedTotal, false, home);
                }
                if (PlacedTotal < target)
                {
                    // Exhaust the reachable cells around cover and the perimeter before
                    // putting any unplaced part of the opening roster into the second line.
                    foreach (var spare in fieldCells.OrderBy(_ => Random.value))
                    {
                        if (PlacedTotal >= target || purgeSizes.Count == 0) break;
                        if (!PurgeHomeClear(spare) || Flat(spare - heroStart).sqrMagnitude < 169f ||
                            field.Any(g => Flat(spare - g.home).sqrMagnitude < PackRules.spacing * PackRules.spacing)) continue;
                        TryPurgePack(target - PlacedTotal, false, spare);
                    }
                }
                if (PurgePerf) FillPerfField(target);
                refillRandom = Random.state;
                initialStanding = PlacedTotal;
                if (AutoPilot.I && !PurgePerf) AuditOpening(target);
                FieldLog($"start seed={seed} plan={(fakePurge ? "fixture" : "merged")} scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} battle={plan.Number} radius={fieldRadius:F1} cells={fieldCells.Count} roll={plan.Roll} target={target} standing={initialStanding} second={SecondLine} packs={field.Count} spacing={PackRules.spacing:F1} calls={plan.Calls} callSize={plan.CallSize} killsToWin={plan.KillsToWin}");
            }
            finally { Random.state = saved; }
            refillLeft = 2;
            PublishPurgeCount();
        }

        // Places owns its props, guard deaths and rewards. Admit every body it actually
        // created at entry into the finite roll, including future guarded-shrine bodies.
        void AdoptPlaceGuards()
        {
            FieldPack group = null;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || e.pack != null) continue;
                if (group == null || group.members.Count >= BattlePlan.Current.PackMax ||
                    Flat(e.Pos - group.home).sqrMagnitude > 64f)
                {
                    group = new FieldPack { id = ++packSerial, home = e.Pos, placeGuard = true };
                    field.Add(group);
                }
                e.pack = group; e.openingGroup = group.id;
                e.state = Enemy.State.Wander; e.wanderHome = e.wanderGoal = e.patrolEnd = e.Pos;
                PauseLook(e);
                group.members.Add(e);
                PlacedTotal++;
            }
        }

        void PlaceNamedBeat(BattlePlan.Beat beat)
        {
            if (beat.kind == "shrine" && places && beat.shrineGuards != null)
            {
                // FieldPlaces publishes the site and observes each enrolled serial's death.
                int squad = BattlePlan.Current.Number == 1 &&
                    Flat(beat.where - heroStart).magnitude < purgeOuterDistance + 8f ? 2 : BattlePlan.Current.PackMax;
                for (int left = beat.guards; left > 0; left -= squad)
                    pendingPosts.Add((beat, kHorde, Mathf.Min(squad, left), beat.where));
                return;
            }
            if (beat.kind is not ("captain" or "warden" or "elites" or "heavy" or "runners")) return;
            int groups = beat.kind is "runners" or "elites" ? 1 : Mathf.Max(1, beat.count);
            for (int g = 0; g < groups; g++)
            {
                var lead = beat.kind switch {
                    "captain" => kCaptain, "warden" => kWarden, "elites" => kElite,
                    "heavy" => ArenaBigBruteLook(Host, kHeavy), _ => kRunner ?? kHorde
                };
                int size = beat.kind is "runners" or "elites" ? Mathf.Max(1, beat.count) : 1 + beat.guards;
                size = Mathf.Min(size, SecondLine - pendingPosts.Sum(post => post.size));
                if (size <= 0) return;
                Vector3 preferred = captainSpot;
                if (beat.kind == "warden" && purgeMarkers && purgeMarkers.placeMiddle)
                    preferred = purgeMarkers.placeMiddle.position;
                else if (beat.kind != "elites" && purgeMarkers && purgeMarkers.placeSlots.Length > 0)
                {
                    var slots = purgeMarkers.placeSlots.Where(t => t && PurgeHomeClear(t.position) &&
                        Flat(t.position - heroStart).magnitude >= 13f &&
                        field.All(pack => Flat(pack.home - t.position).magnitude >= PackRules.spacing)).ToArray();
                    if (slots.Length > 0) preferred = slots[Random.Range(0, slots.Length)].position;
                }
                if (beat.kind == "elites")
                    preferred = fieldCells.OrderByDescending(p => Flat(p - heroStart).sqrMagnitude)
                        .Skip(Random.Range(0, Mathf.Max(1, fieldCells.Count / 3))).First();
                pendingPosts.Add((beat, lead, size, preferred));
            }
        }

        void PlacePendingPosts(bool refill)
        {
            for (int index = 0; index < pendingPosts.Count;)
            {
                var post = pendingPosts[index];
                if (post.size > StandingTarget - LiveBodies() ||
                    !FindPost(post.preferred, post.size, refill, out var home, out var members))
                { index++; continue; }
                var face = Quaternion.LookRotation(FlatV(heroStart - home));
                FieldPack squad = null;
                for (int i = 0; i < members.Length; i++)
                {
                    var p = members[i];
                    if (squad == null || squad.members.Count >= BattlePlan.Current.PackMax)
                    {
                        squad = new FieldPack { id = ++packSerial, home = home, namedPost = true,
                            captain = post.lead.captain || post.lead.warden };
                        field.Add(squad);
                    }
                    var kind = i == 0 || post.beat.kind is "runners" or "elites" ? post.lead : kHorde;
                    var e = horde.Spawn(kind, p, face, false, HpMul() * (kind.warden ? 2 : 1), DmgMul());
                    if (!e) throw new InvalidOperationException("Missing placed Purge enemy " + kind.name);
                    e.pack = squad; e.openingGroup = squad.id; e.state = Enemy.State.Wander;
                    e.wanderHome = e.patrolEnd = p;
                    squad.members.Add(e); PauseLook(e); PlacedTotal++;
                    if (post.beat.kind == "shrine") post.beat.shrineGuards.Add(e.serial);
                    if (kind == kHorde) e.xpWorth = PackRules.soldierXp;
                    if (kind.warden) { warden = e; wardenDone = true; }
                    if (refill) AuditSecondLine(e);
                    if (AutoPilot.I) FieldLog($"place id={e.serial} pack={squad.id} kind={kind.id} refill={refill} distance={Flat(p - Hero.I.transform.position).magnitude:F2} visible={OnScreen(GM.I.cam, p)} home={home:F2} leg=0");
                }
                pendingPosts.RemoveAt(index);
                if (post.beat.kind != "shrine") post.beat.where = home;
                post.beat.complete = !pendingPosts.Any(other => other.beat == post.beat);
                FieldLog($"post kind={post.beat.kind} bodies={post.size} home={home:F2} refill={refill}");
            }
        }

        bool FindPost(Vector3 preferred, int size, bool refill, out Vector3 home, out Vector3[] members)
        {
            members = new Vector3[size];
            home = default;
            float spacing2 = PackRules.spacing * PackRules.spacing;
            var cam = GM.I.cam;
            var hero = Hero.I.transform.position;
            // Test the authored slot first, then the nearest legal grid cells.
            foreach (var point in new[] { preferred }.Concat(fieldCells.OrderBy(p => Flat(p - preferred).sqrMagnitude)))
            {
                if (!nav.IsWalk(point) || !nav.Reached(point) || !PurgeHomeClear(point) ||
                    field.Any(g => g.Living > 0 && Flat(point - g.home).sqrMagnitude < spacing2)) continue;
                var face = FlatV(heroStart - point).normalized;
                var wing = Vector3.Cross(Vector3.up, face);
                bool fits = true;
                for (int i = 0; i < size && fits; i++)
                {
                    int row = (i + 1) / 2;
                    var p = point - face * row * .95f + wing * row * (i % 2 == 0 ? 1.1f : -1.1f);
                    fits = nav.IsWalk(p) && nav.Reached(p) && PurgeHomeClear(p) &&
                        Flat(p - hero).sqrMagnitude >= (refill ? 22f * 22f : 13f * 13f);
                    if (BattlePlan.Current.Number == 1 && size > 2 &&
                        Flat(p - heroStart).sqrMagnitude < purgeOuterDistance * purgeOuterDistance) fits = false;
                    p.y = nav.Height(p, point.y);
                    if (fits && refill) fits = cam && !OnScreen(cam, p) && !OnScreen(cam, p - cam.transform.right) &&
                        !OnScreen(cam, p + cam.transform.right);
                    members[i] = p;
                }
                if (fits) { home = point; return true; }
            }
            return false;
        }

        void MakePurgeSizes(int remaining)
        {
            var plan = BattlePlan.Current;
            if (plan.PackSizes.Length > 0)
            {
                purgeSizes.AddRange(plan.ResizePacks(plan.PackSizes, remaining));
                return;
            }
            if (plan.Number == 1 && plan.PackMin == 1 && plan.PackMax == 3)
            {
                int[] quota = { 0, 20, 18, 8 };
                foreach (var g in field)
                {
                    int size = g.Living;
                    if (size > 0 && size < quota.Length && quota[size] > 0) quota[size]--;
                }
                while (remaining > 0 && (quota[1] > 0 || quota[2] > 0))
                {
                    for (int size = 1; size <= 2; size++)
                    {
                        if (quota[size] == 0 || remaining == 0) continue;
                        int n = Mathf.Min(remaining, size);
                        purgeSizes.Add(n); remaining -= n; quota[size]--;
                    }
                }
                while (remaining > 0) { int size = Mathf.Min(3, remaining); purgeSizes.Add(size); remaining -= size; }
                return;
            }
            int ordinal = 0;
            while (remaining > 0)
            {
                // The Muster's later 3/3/4/6 cycle averages four bodies per home.
                int size = plan.PackMin == 3 && plan.PackMax == 6 ? ((ordinal % 4) switch { 2 => 4, 3 => 6, _ => 3 }) :
                    Random.Range(plan.PackMin, plan.PackMax + 1);
                if (remaining <= plan.PackMax) size = remaining;
                else if (remaining - size < plan.PackMin) size = Mathf.Max(plan.PackMin, remaining - plan.PackMin);
                purgeSizes.Add(size); remaining -= size; ordinal++;
            }
        }

        // Sample rotated triangular layouts on the walk grid. Choose the layout that
        // actually fits the most homes, then try spare grid cells around obstructions.
        List<Vector3> PurgeLayout()
        {
            var best = new List<Vector3>();
            float step = PackRules.spacing + .08f;
            int rows = Mathf.CeilToInt(fieldRadius * 1.4f / step) + 2;
            for (int trial = 0; trial < 64; trial++)
            {
                var homes = new List<Vector3>();
                var rot = Quaternion.Euler(0, Random.Range(0f, 60f), 0);
                var offset = new Vector3(Random.value * step, 0, Random.value * step * .8660254f);
                for (int i = -rows; i <= rows; i++)
                for (int j = -rows; j <= rows; j++)
                {
                    var p = centre + rot * (offset + new Vector3((j + .5f * (i & 1)) * step, 0, i * step * .8660254f));
                    if (!nav.IsWalk(p) || !nav.Reached(p) || !PurgeHomeClear(p) ||
                        Flat(p - heroStart).sqrMagnitude < 169f) continue;
                    if (field.Any(g => Flat(p - g.home).sqrMagnitude < PackRules.spacing * PackRules.spacing)) continue;
                    p.y = nav.Height(p, centre.y); homes.Add(p);
                }
                if (homes.Count > best.Count) best = homes;
            }
            // Give each home a seeded offset wherever the surrounding homes and walk
            // cells leave room. Dense patches keep the minimum authored separation.
            float gap2 = PackRules.spacing * PackRules.spacing;
            for (int i = 0; i < best.Count; i++)
            {
                var d = Random.insideUnitCircle * (step * .18f);
                var p = best[i] + new Vector3(d.x, 0, d.y);
                if (!nav.IsWalk(p) || !nav.Reached(p) || !PurgeHomeClear(p) || Flat(p - heroStart).sqrMagnitude < 169f ||
                    field.Any(g => Flat(g.home - p).sqrMagnitude < gap2)) continue;
                bool free = true;
                for (int j = 0; j < best.Count && free; j++)
                    if (i != j && Flat(p - best[j]).sqrMagnitude < gap2) free = false;
                if (free) { p.y = nav.Height(p, p.y); best[i] = p; }
            }
            // Spend the lower standing allowance across the whole field, including the far side.
            return best.OrderBy(_ => Random.value).ToList();
        }

        bool TryPurgePack(int room, bool refill, Vector3? home)
        {
            if (room <= 0 || purgeSizes.Count == 0) return false;
            int desired = home.HasValue ? SizeAtDistance(home.Value) : purgeSizes[0];
            var sizes = purgeSizes.Where(n => n <= room).Distinct()
                .OrderBy(n => room != n && room - n < BattlePlan.Current.PackMin)
                .ThenBy(n => Mathf.Abs(n - desired));
            foreach (int size in sizes.ToArray())
            {
                bool patrol = (packSerial & 1) == 0;
                if (!FindPackSite(size, -1, patrol, false, refill, 1, null, out var site, home) &&
                    (!patrol || !FindPackSite(size, -1, false, false, refill, 1, null, out site, home))) continue;
                PlaceOrdinary(site, size, refill);
                purgeSizes.Remove(size);
                return true;
            }
            return false;
        }

        int SizeAtDistance(Vector3 home)
        {
            var plan = BattlePlan.Current;
            return Mathf.RoundToInt(Mathf.Lerp(plan.PackMin, plan.PackMax,
                Mathf.InverseLerp(15f, farthestHome, Flat(home - heroStart).magnitude)));
        }

        void AuditOpening(int target)
        {
            int foreground = field.Count(g => g.entryPack);
            var ordinary = field.Where(g => !g.placeGuard && !g.namedPost).ToArray();
            int singles = ordinary.Count(g => g.Living == 1), pairs = ordinary.Count(g => g.Living == 2);
            int trios = ordinary.Count(g => g.Living == 3);
            int badHomes = 0;
            foreach (var g in ordinary)
            {
                if (!PurgeHomeClear(g.home) ||
                    field.Any(other => other != g && Flat(g.home - other.home).magnitude + .001f < PackRules.spacing)) badHomes++;
            }
            int quads = ordinary.Count(g => g.Living == 4);
            entryRosterOk = initialStanding == target && foreground == 2 && badHomes == 0;
            FieldLog($"opening target={target} standing={initialStanding} foreground={foreground} singles={singles} pairs={pairs} trios={trios} quads={quads} posts={field.Count - ordinary.Length} badHomes={badHomes} pass={entryRosterOk}");
        }

        void PlaceOrdinary((Vector3 home, Vector3 leg, Vector3 spread) site, int size, bool refill)
        {
            var plan = BattlePlan.Current;
            var roster = new EnemyKind[size];
            for (int i = 0; i < size; i++)
            {
                var kind = fakePurge ? FixtureMember(plan) : plan.HordeKind(this);
                if (plan.Army != BattlePlan.Flood)
                {
                    if (plan.Army == BattlePlan.Rangers && i < 2 || plan.Number >= 3 && (packSerial + 1) % 3 == 0 && i == 0)
                        kind = kArcher ?? kHorde;
                    if (plan.Number >= 10 && (packSerial + 1) % 5 == 0 && i == size - 1) kind = kArcher2 ?? kHorde;
                }
                roster[i] = kind ?? kHorde;
            }
            if (!SpawnPack(site, size, -1, site.leg != Vector3.zero, false, refill, roster))
                throw new InvalidOperationException("Incomplete Purge pack at " + site.home);
        }

        EnemyKind FixtureMember(BattlePlan plan)
        {
            if (plan.Number == 1) return kHorde;
            float roll = Random.value;
            if (roll < .12f) return kHeavy;
            return roll < .37f && kRunner != null ? kRunner : kHorde;
        }

        void AuditSecondLine(Enemy e)
        {
            bool visible = OnScreen(GM.I.cam, e.Pos);
            float d = Flat(e.Pos - Hero.I.transform.position).magnitude;
            if (visible || d < 22f) badPlacements++;
        }

        // A load test on a small field may exhaust legal spaced homes. Keep these
        // extra stationary actors exclusive to the explicit 104-standing proof.
        void FillPerfField(int target)
        {
            int before = PlacedTotal;
            var cells = fieldCells.Where(p => PurgeHomeClear(p) && Flat(p - heroStart).sqrMagnitude > 169f)
                .OrderBy(p => Random.value).ToList();
            foreach (var p in cells)
            {
                if (PlacedTotal >= target) break;
                if (Enemy.All.Any(e => e.Alive && Flat(e.Pos - p).sqrMagnitude < 2f)) continue;
                PlaceOrdinary((p, Vector3.zero, Vector3.right), 1, false);
            }
            FieldLog($"loadFixture extras={PlacedTotal - before} target={target} standing={PlacedTotal}");
        }

        internal Vector3 ScoutPoint(Vector3 from) =>
            fieldCells.OrderByDescending(p => Flat(p - from).sqrMagnitude).First();

        void PublishPurgeCount()
        {
            int living = LiveBodies();
            peakAlive = Mathf.Max(peakAlive, living);
            GameState.FieldLeft = SecondLine + living;
        }

        void PurgeTick(float dt)
        {
            if (purgeCleared || !horde || !Hero.I || nav == null) return;
            var plan = BattlePlan.Current;
            int live = LiveBodies();
            peakAlive = Mathf.Max(peakAlive, live);
            peakTarget = StandingTarget;
            if (PurgePerf) return;
            refillLeft -= dt;
            if (refillLeft <= 0 && SecondLine > 0 && pendingCalls.Count == 0)
            {
                refillLeft = 2f;
                // The next check may fill several newly vacant homes, up to the finite roll.
                var saved = Random.state;
                Random.state = refillRandom;
                try
                {
                    PlacePendingPosts(true);
                    while (TryPurgePack(StandingTarget - LiveBodies(), true, null)) { }
                }
                finally { refillRandom = Random.state; Random.state = saved; }
            }
            if (shareAge >= 0 && !GameState.CaptainCame && Time.frameCount != heraldFrame && (heraldLeft -= dt) <= 0)
                ArrivePurgeCaptain();
            if (GameState.CaptainCame) TickCaptainCalls();
            PublishPurgeCount();
            if (SecondLine > 0 && GameState.FieldLeft == SecondLine && AutoPilot.I)
                AutoPilot.I.ScoutPurge(this);
            if (!captainSlain) return;
            GameState.LastPacks.Clear();
            foreach (var group in field)
            {
                var e = group.members.Find(body => body && body.Alive && body.pack == group);
                if (e) GameState.LastPacks.Add(e.Pos);
            }
            markedMarchGroups.Clear();
            foreach (var e in Enemy.All)
                if (e && e.Alive && e.pack == null && markedMarchGroups.Add(e.purgeMarchGroup))
                    GameState.LastPacks.Add(e.Pos);
            if (GameState.FieldLeft > 0 && GameState.FieldLeft <= 8 && pendingCalls.Count == 0)
            {
                if (!lastMarch) WakeField("last");
                else if ((lastPackDelay -= dt) <= 0) SendLastPack("last");
            }
            if (GameState.FieldLeft != 0 || SecondLine != 0 || pendingPosts.Count != 0 || pendingCalls.Count != 0 || callsRaised < plan.Calls) return;
            if (PlacedDead != plan.Roll) Debug.LogWarning($"[Purge] clear with rollDead={PlacedDead} of roll={plan.Roll}");
            purgeCleared = true; clearAge = OpeningAge;
            FieldLog($"clear age={clearAge:F3} rollDead={PlacedDead} calls={callsRaised} summoned={summoned} left={GameState.FieldLeft} kills={kills}");
        }

        void PurgeRollDeath()
        {
            var plan = BattlePlan.Current;
            if (act == 1 && PlacedDead >= Mathf.CeilToInt(plan.Roll * .4f)) GameState.ActIndex = act = 2;
            if (shareAge < 0 && PlacedDead >= Mathf.CeilToInt(plan.Roll * (arrivalBeat?.share ?? .75f)))
            {
                rollAtHerald = PlacedDead;
                shareAge = OpeningAge; heraldFrame = Time.frameCount; heraldLeft = BattlePlan.HeraldLead;
                if (arrivalBeat != null) { arrivalBeat.heraldAt = time; arrivalBeat.where = purgeGate; }
                if (purgeMarkers && purgeMarkers.holdGateA && purgeMarkers.holdGateA.isActiveAndEnabled) purgeMarkers.holdGateA.Open();
                GameEvents.Herald?.Invoke("captain", purgeGate);
                FieldLog($"threshold age={shareAge:F3} rollDead={PlacedDead} roll={plan.Roll} gate={purgeGate:F2}");
            }
        }

        void ArrivePurgeCaptain()
        {
            var plan = BattlePlan.Current;
            int guards = fakePurge ? 2 : arrivalBeat?.guards ?? 2;
            if (LiveBodies() + guards + arrivalCount > crowdCap) return;
            for (int i = 0; i < arrivalCount; i++)
            {
                var p = PurgeGround(purgeGate + Vector3.right * (1.8f * i), 4f);
                var e = horde.Spawn(kCaptain, p, Look(p), false, HpMul(), DmgMul());
                if (!e) throw new InvalidOperationException("Missing Purge captain");
                e.hp = e.maxHp = (plan.Number == 1 ? 1400f : e.maxHp * 2.7f) * 4.5f;
                e.shoutPending = false;
                if (i == 0)
                {
                    purgeCaptain = e;
                    rallyPending = false;
                    e.walkUntil = float.PositiveInfinity;
                }
            }
            Vector3 forward = FlatV(Hero.I.transform.position - purgeGate).normalized;
            for (int i = 0; i < guards; i++)
            {
                int row = i / 2 + 1;
                var p = PurgeGround(purgeGate + row * (forward + Vector3.Cross(Vector3.up, forward) * (i % 2 == 0 ? 1 : -1)), 4f);
                var e = horde.Spawn(kHorde, p, Look(p), false, HpMul(), DmgMul());
                if (!e) throw new InvalidOperationException("Missing Purge captain guard");
                e.xpWorth = PackRules.soldierXp;
                EnlistPurgeGuard(e);
            }
            if (arrivalBeat != null) arrivalBeat.complete = true;
            GameState.CaptainCame = true; GameState.ActIndex = act = 3;
            arrivalAge = OpeningAge; killsAtArrival = kills;
            levelsAtArrival = (Build?.level ?? entryLevel) - entryLevel;
            PublishPurgeCount();
            FieldLog($"arrival age={arrivalAge:F3} captains={arrivalCount} guards={guards} hp={purgeCaptain.maxHp:F0} left={GameState.FieldLeft}");
        }

        internal void TickCaptainCalls()
        {
            if (!captainSlain && purgeCaptain && purgeCaptain.Alive)
            {
                float hp = Mathf.Clamp01(purgeCaptain.hp / purgeCaptain.maxHp);
                GameState.BossName = purgeCaptain.kind.name; GameState.Boss01 = hp;
                QueuePurgeCalls(purgeCaptain.Pos, hp, false);
            }
            RaisePurgeCalls();
        }

        void QueuePurgeCalls(Vector3 position, float hp, bool lethal)
        {
            var plan = BattlePlan.Current;
            float distance = Flat(position - Hero.I.transform.position).magnitude;
            bool inRange = distance <= BattlePlan.FirstCallDistance;
            while (PurgeCallDue(callsQueued, plan.Calls, hp, inRange, lethal))
            {
                int number = ++callsQueued;
                int size = plan.CallSizes.Length == plan.Calls ? plan.CallSizes[number - 1] : plan.CallSize;
                pendingCalls.Enqueue((position, number, size));
                FieldLog($"callDue number={number} hp={hp:F4} range={distance:F2} lethal={lethal}");
            }
        }

        internal static bool PurgeCallDue(int issued, int calls, float healthFraction, bool inRange, bool lethal) =>
            issued < calls && (lethal || (issued == 0 ? inRange : healthFraction <=
                (calls == BattlePlan.CallHealthShares.Length + 1 ? BattlePlan.CallHealthShares[issued - 1] :
                    (calls - issued) / (double)calls) + 1e-7));

        void RaisePurgeCalls()
        {
            while (pendingCalls.Count > 0)
            {
                var call = pendingCalls.Peek();
                if (LiveBodies() + call.size > crowdCap) return;
                int before = SecondLine + LiveBodies();
                Vector3 at = !captainSlain && purgeCaptain ? purgeCaptain.Pos : call.position;
                if (!Raise(at, call.size, BattlePlan.CallRadius, true)) return;
                if (!captainSlain && purgeCaptain)
                {
                    liveCaptainCalls++;
                    purgeCaptain.walkUntil = 0f;
                    purgeCaptain.PlayGesture(purgeCaptain.moves.spawn);
                    rallyPending = true;
                }
                pendingCalls.Dequeue(); callsRaised++; summoned += call.size;
                PublishPurgeCount();
                GameEvents.CaptainCall?.Invoke(at, call.size);
                FieldLog($"call number={call.number} age={OpeningAge:F3} size={call.size} before={before} after={GameState.FieldLeft} position={at:F2}");
            }
        }

        void EnlistPurgeGuard(Enemy e)
        {
            if (captainSlain || !purgeCaptain) return;
            for (int i = 0; i < purgeGuardRank.Length; i++)
            {
                var previous = purgeGuardRank[i];
                if (previous && previous.purgeGuardSlot == i + 1)
                {
                    if (previous.Alive && Flat(previous.Pos - purgeCaptain.Pos).sqrMagnitude <= 64f) continue;
                    previous.purgeGuardSlot = 0;
                }
                purgeGuardRank[i] = e;
                e.purgeGuardSlot = i + 1;
                return;
            }
        }

        // Two ranks of three stand between the nearest threat and their captain.
        // Horde still owns their attacks, reactions, collision and movement.
        internal bool FormGuardRank(Enemy guard, float slow, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (captainSlain || !purgeCaptain) return false;
            var at = purgeCaptain.Pos;
            var toHero = Flat(Hero.I.transform.position - at);
            if (toHero.sqrMagnitude < 9f) return false;
            int slot = guard.purgeGuardSlot - 1;
            var forward = toHero.normalized;
            float lateral = slot % 3 == 0 ? 0f : slot % 3 == 1 ? -1.4f : 1.4f;
            var post = at + forward * (slot < 3 ? 3.5f : 2f) + Vector3.Cross(Vector3.up, forward) * lateral;
            var toPost = Flat(post - guard.Pos);
            if (!PurgeBodyFits(post) || !nav.IsWalk(post) || !nav.Clear(guard.Pos, post)) return false;
            if (toPost.sqrMagnitude > .25f)
                velocity = Vector3.ClampMagnitude(toPost * 3f, guard.kind.speed * Horde.SpeedMul * slow);
            return true;
        }

        internal Enemy InterceptingGuard(Enemy target, Vector3 from)
        {
            if (captainSlain || target != purgeCaptain) return null;
            var guard = FindCoveringGuard(target, from);
            if (guard) guardBlocks++;
            return guard;
        }

        Enemy FindCoveringGuard(Enemy target, Vector3 from)
        {
            var attack = Flat(from - target.Pos);
            float range = attack.magnitude;
            if (range < .5f) return null;
            var direction = attack / range;
            Enemy first = null;
            float furthest = 0f;
            for (int i = 0; i < purgeGuardRank.Length; i++)
            {
                var g = purgeGuardRank[i];
                if (!g || !g.Alive || g.purgeGuardSlot != i + 1 || g.inTell || g.state == Enemy.State.Rising) continue;
                var offset = Flat(g.Pos - target.Pos);
                float along = Vector3.Dot(offset, direction);
                if (along <= furthest || along > range || offset.sqrMagnitude > 36f) continue;
                // A soldier in the path can take the blow within one weapon's reach.
                if ((offset - direction * along).sqrMagnitude > 1.5f * 1.5f || !nav.Clear(g.Pos, target.Pos)) continue;
                first = g;
                furthest = along;
            }
            return first;
        }

        // Find room to fall back behind the called wave. Try a shorter step on
        // roads and against the rim, where a full retreat can be obstructed.
        float RallySpeed => purgeCaptain.kind.speed * Horde.SpeedMul * 1.55f;

        void SetRallyPoint(Vector3 at)
        {
            var hero = Hero.I.transform.position;
            var away = FlatV(at - hero).normalized;
            float best = float.NegativeInfinity;
            rallyMoveUntil = 0f;
            for (int i = 0; i < 12; i++)
            {
                var direction = Quaternion.Euler(0, i * 30f, 0) * away;
                for (float distance = 14f; distance >= 7f; distance -= 7f)
                {
                    var p = at + direction * distance;
                    if (!PurgeBodyFits(p) || !nav.IsWalk(p) || !nav.Reached(p) || !FieldClear(at, p)) continue;
                    float score = Flat(p - hero).magnitude + 3f * Vector3.Dot(away, direction);
                    if (score > best)
                    {
                        best = score;
                        rallyPoint = p;
                        rallyMoveUntil = Time.time + distance / RallySpeed + 1f;
                    }
                    break;
                }
            }
        }

        internal bool HoldingPurgeSummon(Enemy e) => rallyPending && !captainSlain && e == purgeCaptain &&
            e.moves.spawn != null && e.anim.PlayingOrBlendingOut(Library.AnimClip(e.moves.spawn));

        internal bool RallyMove(Enemy e, float slow, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (captainSlain || e != purgeCaptain) return false;
            if (rallyPending)
            {
                rallyPending = false;
                SetRallyPoint(e.Pos);
            }
            if (Time.time < rallyMoveUntil)
            {
                var to = Flat(rallyPoint - e.Pos);
                if (to.sqrMagnitude >= 1f)
                {
                    velocity = to.normalized * (RallySpeed * slow);
                    return true;
                }
                rallyMoveUntil = 0f;
            }
            // Once the captain reaches cover, let the front rank meet the hero.
            // A flank, a melee approach or a broken rank returns him to combat.
            var hero = Hero.I.transform.position;
            var approach = Flat(hero - e.Pos);
            if (approach.sqrMagnitude < 36f || approach.sqrMagnitude > 256f ||
                !nav.Clear(e.Pos, hero) || !FindCoveringGuard(e, hero)) return false;
            velocity = approach.normalized * (e.kind.speed * Horde.SpeedMul * slow * .5f);
            return true;
        }

        void PurgeDeath(Enemy e)
        {
#if GM_SANDBOX
            SandboxHordeDeath(e);
#endif
            if (purgeCleared) return;
            PublishPurgeCount();
            if (e == warden)
            {
                warden = null;
                WardenChest(e.Pos, Flat(Hero.I.transform.position - e.Pos));
                Hero.I.RefillFlask(Hero.I.FlasksMax);
            }
            if (!captainSlain && e == purgeCaptain)
            {
                captainSlain = true; slainAge = OpeningAge;
                QueuePurgeCalls(e.Pos, 0f, true);
                GameState.BossName = null; GameState.Boss01 = -1;
                FieldLog($"captainDown age={slainAge:F3} life={slainAge - arrivalAge:F3} liveCalls={liveCaptainCalls} guardBlocks={guardBlocks}");
            }
        }

        void PurgeEnding()
        {
            if (lordDuel)
            {
                if (duelPhase == 0)
                {
                    var beat = BattlePlan.Current.beats.Find(b => b.kind == "lord");
                    if (beat == null)
                    {
                        beat = new BattlePlan.Beat { kind = "lord", source = "ending" };
                        BattlePlan.Current.beats.Add(beat);
                    }
                    beat.where = purgeGate; beat.heraldAt = time;
                    duelCentre = PurgeGround(purgeGate + FlatV(centre - purgeGate).normalized * (Hero.RingRadius - 1.5f));
                    GameEvents.Herald?.Invoke("lord", purgeGate);
                }
                DuelDirector();
            }
            else if (endKind == "Treasure") TreasureDirector();
            else Win();
        }
    }
}
