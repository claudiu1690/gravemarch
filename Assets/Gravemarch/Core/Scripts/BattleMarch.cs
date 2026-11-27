using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// MARCH battles. Round 23 (step 5, round 1; docs/briefs/r23_step5_spec.md section 2, "The Pursuit"): the hero fights
    /// up the road to the province's site. Three rune walls close the road at 55 / 110 / 165 m of a 220 m road (scaled to
    /// the scene's route); each is a 40-strong ambush and opens when 34 of them are dead. At the site: a captain and a
    /// necromancer (Cinder: Ember Captain and Ash Witch); on a Lord province the Lord comes instead of the captain and the
    /// duel is fought at the site; on a Treasure province the vault opens behind the guards.
    /// Road enemies and site guards pay the current battle's pick budget. Enemy strength grows with distance.
    /// From 0:30 the Pursuit spawns bodies from the province's faction
    /// 28 m behind the hero, gives nothing, and runs at 0.9 of his pace; at 6:00 it enrages.
    public partial class Battle
    {
        public bool march;
        public Vector3[] route = new Vector3[0];
        public Vector3 site;
        public Vector3[] ambush = new Vector3[0];
        public string siteLabel = "SITE";
        /// Round 25 (clips): build the road and its walls in a quiet clip battle (no horde), and each wall's two ends: a
        /// point 1.2 m short of the wall, 0.7 m in from the curtain's end, the road's heading there, and the half-span.
        public void ClipMarch() { if (march && !wallBlock[0]) BeginMarch(); foreach (var e in Enemy.All.ToArray()) if (e && e.Alive && horde) horde.Despawn(e); }
        public bool WallEnd(int w, int side, out Vector3 at, out Vector3 fwd, out float half)
        {
            at = fwd = Vector3.zero; half = 0f;
            var go = w >= 0 && w < 3 ? wallBlock[w] : null; if (!go) return false;
            var bc = go.GetComponent<BoxCollider>(); half = bc.size.x * 0.5f;
            fwd = go.transform.forward; Vector3 right = go.transform.right;
            // at the measured free edge, stepping in while that spot is on top of a side collider (Cinderwick wall 3's rail
            // slants into the wall's line, and the first test stood the hero on its top)
            float baseY = go.transform.position.y - 2f;
            for (int k = 0; k < 60; k++)
            {
                at = go.transform.position - fwd * 1.2f + right * side * (half - WallOverlap - 0.4f - k * 0.25f);
                at.y = Horde.GroundY(at, baseY);
                if (Mathf.Abs(at.y - baseY) < 1f) break;
            }
            return true;
        }
        public Transform WallTransform(int w) => w >= 0 && w < 3 && wallBlock[w] ? wallBlock[w].transform : null;
        public Transform CurtainTransform(int w) => w >= 0 && w < 3 && wallCurtain[w] ? wallCurtain[w].transform : null;
        /// Round 25: each wall's measured free width either side of the road's line (autotest and clips).
        public readonly (float left, float right)[] WallSpans = new (float, float)[3];
        const float FreeMax = 30f, WallOverlap = 2f;
        /// Round 25: how far the hero can walk from p along dir before something stops him: a step up of more than 0.5 m
        /// (a rail's top, a ledge) or a collider where his body would be. 0.25 m steps, at most FreeMax.
        static float FreeTo(Vector3 p, Vector3 dir, Vector3 along)
        {
            // first pass (round 25 test): one line stopped at small props and ledges the hero could walk round, so two
            // wall ends still let him past. Now the end is where the way is shut on the wall's line AND on lines 1.5 m
            // before and after it (a rail or a cliff shuts all three; a lone rock does not).
            return Mathf.Max(FirstShut(p, dir), Mathf.Max(FirstShut(p + along * 1.5f, dir), FirstShut(p - along * 1.5f, dir)));
        }
        static float FirstShut(Vector3 b0, Vector3 dir)
        {
            float prev = Horde.GroundY(b0, b0.y);
            for (float x = 0.25f; x < FreeMax; x += 0.25f)
            {
                Vector3 q = b0 + dir * x;
                float gy = Horde.GroundY(q, prev);
                if (gy - prev > 0.5f) return x - 0.25f;
                if (Physics.CheckCapsule(new Vector3(q.x, gy + 0.65f, q.z), new Vector3(q.x, gy + 1.6f, q.z), 0.3f, Horde.GroundMask, QueryTriggerInteraction.Ignore)) return x - 0.25f;
                prev = gy;
            }
            return FreeMax;
        }

        // ---- the road
        float[] cum = new float[0];
        float routeLen, furthest, heroS;
        public const float RoadDesign = 220f;
        static readonly float[] WallAt = { 55f, 110f, 165f };   // metres on the 220 m design road
        const int WallFoes = 40, WallOpensAt = 34;
        readonly float[] wallS = new float[3];
        readonly int[] wallState = new int[3];                   // 0 closed, 1 ambush under way, 2 open
        readonly List<Enemy>[] wallFoes = { new(), new(), new() };
        readonly int[] wallSpawned = new int[3]; readonly float[] wallPulseAt = new float[3];
        readonly GameObject[] wallBlock = new GameObject[3];
        readonly WardCurtain[] wallCurtain = new WardCurtain[3];
        int activeWall = -1;
        readonly int[] rangedSpawned = new int[3];
        readonly int[] wallDeadSeen = new int[3]; readonly float[] wallLastDeath = new float[3];

        // Road, wall and site weights divide the XP needed on the current level curve.
        public const int XpWallBody = 14, XpRoadBody = 10, XpGuard = 60;
        float marchXpCarry;
        int marchBudget;
        // Relative weights from the authored road, three ambushes and the two site guards.
        const int MarchWeight = 4 * RoadPerStretch * XpRoadBody + 3 * WallOpensAt * XpWallBody + 2 * XpGuard;
        int MarchXpLeft() => Mathf.Max(0, Progression.XpFor(Build.level,
            entryLevel + Progression.Picks(taken) - Build.level) - Build.xp);

        int MarchXp(int weight)
        {
            marchXpCarry += Mathf.Max(0, weight) * marchBudget / (float)MarchWeight;
            int payout = Mathf.FloorToInt(marchXpCarry);
            marchXpCarry -= payout;
            return Mathf.Min(payout, MarchXpLeft());
        }

        const int RoadPerStretch = 46;                           // Four stretches share the road's part of the budget.
        readonly int[] roadSpawned = new int[4];
        float roadSpawnAcc, cullAt;

        // ---- the site
        bool climax; float climaxAt, climaxBurstAt;
        readonly List<Enemy> guardians = new();
        bool siteEnding;                                         // the guards are down: the province's own ending runs at the site

        // ---- the Pursuit
        public const float PursuitStart = 30f, EnrageAt = 360f;
        // round 25 (owner: "the purple units that don't give xp, come before i could break the next wall. it's too soon";
        // lead: start after the first wall falls, about 40 m back, a normal pace is not caught before the next wall, one who
        // stands still is): the Pursuit wakes when wall 1 opens (or at PursuitLatest if it still stands), 40 m behind the
        // hero, and follows a front that walks up the road at FrontPace. Pursuers ahead of the front walk at its pace; they
        // run at the hero (0.9 of his run) only once the front is within FrontReach of him. Enraged (6:00) they all run.
        public const float PursuitLatest = 90f, PursuitBack = 40f, FrontPace = 1.0f, FrontReach = 12f, FrontLag = 70f;
        public float pursuitWake = -1f, frontS; float gapMin = 999f;
        public static float PursuitFirstContact, PursuitWokeAt;   // autotest: when a pursuer first reached the hero, and when it woke
        public static readonly float[] WallOpenedAt = new float[3], WallFrontGap = new float[3];   // + the closest the front came to the hero before each wall fell
        readonly List<Enemy> pursuers = new();
        public bool PursuitEnraged;
        float pursuitDmg = 1f, pursuitSpawnAt; int pursuitSteps; bool warned5;
        public static System.Action<Enemy> PursuerSpawned;      // VFX: the faint ground wisp in EnrageColour on a new pursuer
        public static System.Action PursuitEnrage;               // VFX: the full glow on every pursuer from now on (Enemy.enraged)
        public static int PursuerKills, PursuerXp, RaisedXp, RoadXp;   // autotest: pursuers killed, and the XP split (pursuers and the raised must pay 0)

        public bool InPocket => activeWall >= 0;
        public Vector3 PocketCentre => activeWall >= 0 ? PointAt(wallS[activeWall], out _) : site;
        public float MarchProgress01 => routeLen > 0.01f ? Mathf.Clamp01(furthest / routeLen) : 0f;
        public bool InClimax => climax;
        public int WallsOpen => wallState.Count(w => w == 2);
        public float RoadLength => routeLen;
        public int PursuersAlive => pursuers.Count(e => e && e.Alive);

        float marchEntryLife, marchLowestLife;

        void LogMarchResult(RunResult result)
        {
            var hero = Hero.I;
            if (hero && hero.HpMax > 0f) marchLowestLife = Mathf.Min(marchLowestLife, hero.Hp / hero.HpMax);
            float fraction = marchEntryLife > 0f ? result.damageTaken / marchEntryLife : 0f;
            Debug.Log($"[Rules] March pressure: damage {result.damageTaken:F1}, entry life {marchEntryLife:F1}, " +
                $"damage/entry {fraction:F3}, lowest life {marchLowestLife:F3}, " +
                $"flasks {result.flasksUsed}, first pursuer contact {PursuitFirstContact:F1}s");
        }

        void BeginMarch()
        {
            marchEntryLife = Hero.I ? Hero.I.HpMax : 0f;
            marchLowestLife = 1f;
            var pts = route.ToList();
            if (pts.Count == 0) pts.Add(heroStart);
            if ((pts[pts.Count - 1] - site).sqrMagnitude > 4f) pts.Add(site);
            route = pts.ToArray();
            cum = new float[route.Length];
            for (int i = 1; i < route.Length; i++) cum[i] = cum[i - 1] + Flat(route[i] - route[i - 1]).magnitude;
            routeLen = cum[cum.Length - 1];
            Vector3 c = route.Aggregate(Vector3.zero, (a, p) => a + p) / route.Length;
            horde.centre = c;
            horde.radius = route.Max(p => Flat(p - c).magnitude) + 30f;
            marchBudget = Mathf.Max(0, Progression.XpFor(entryLevel, Progression.Picks(taken)) - entryXp);
            Debug.Log($"[Rules] March held {taken}, entry {entryLevel}+{entryXp} XP, budget {marchBudget} for {Progression.Picks(taken)} picks, health x{Progression.MarchHealth(taken):F3}, blows x{Progression.MarchBlows(taken):F3}");
            furthest = 0; heroS = 0; climax = false; siteEnding = false; guardians.Clear(); activeWall = -1;
            PursuitEnraged = false; pursuitDmg = 1f; pursuitSpawnAt = 0f; pursuitSteps = 0; warned5 = false; pursuers.Clear(); PursuerKills = PursuerXp = RaisedXp = RoadXp = 0;
            pursuitWake = -1f; gapMin = 999f; PursuitFirstContact = -1f; PursuitWokeAt = -1f; for (int i = 0; i < 3; i++) { WallOpenedAt[i] = -1f; WallFrontGap[i] = -1f; }
            for (int i = 0; i < 4; i++) roadSpawned[i] = 0;
            float k = routeLen / RoadDesign;   // the walls keep their share of the road on a shorter or longer scene
            for (int w = 0; w < 3; w++)
            {
                wallS[w] = WallAt[w] * k; wallState[w] = 0; wallFoes[w].Clear(); wallSpawned[w] = 0;
                var p = PointAt(wallS[w], out var t);
                // round 25 (owner: "that purple barricade is not wide enough.. i can go on the edge and it feels like an
                // invisible wall"): the block was 48 m wide and the curtain 36 m. Both now span the same measured gap: from
                // where the hero is stopped on the left (a rail, a cliff, a prop) to where he is stopped on the right, plus
                // WallOverlap into each side, so the curtain shows exactly what blocks him.
                Vector3 right = Vector3.Cross(Vector3.up, t).normalized;
                float l = FreeTo(p, -right, t), r = FreeTo(p, right, t);
                Vector3 mid = p + right * ((r - l) * 0.5f); mid.y = Horde.GroundY(mid, p.y);
                // 2 m into each side (the first test with 0.5 m let the hero slip round two ends where the rail is low):
                // the curtain runs into the rail or the slope, so what stops him is always the curtain he sees
                float span = l + r + 2f * WallOverlap;
                WallSpans[w] = (l, r);
                Debug.Log($"[March] wall {w + 1}: free {l:0.0} m left and {r:0.0} m right of the road's line{(l >= FreeMax || r >= FreeMax ? " (OPEN SIDE: no rail found)" : "")}; curtain and block {span:0.0} m");
                var go = new GameObject("RuneWall_" + (w + 1)) { layer = 2 };   // only the hero meets it (Ignore Raycast)
                go.transform.SetPositionAndRotation(mid + Vector3.up * 2f, Quaternion.LookRotation(t));
                // round 25: 16 m tall (4 m below the road's line to 12 m above): where the ground climbs at a wall's end the
                // hero walked over a 4 m block (Cinderwick wall 3); the curtain now stands on the ground there too
                var bcol = go.AddComponent<BoxCollider>(); bcol.size = new Vector3(span, 16f, 0.8f); bcol.center = new Vector3(0f, 2f, 0f);
                wallBlock[w] = go;
                wallCurtain[w] = WardCurtain.Create(mid, Quaternion.LookRotation(t), span, 4.5f);
            }
            GameState.MarchWalls01 = wallS.Select(s => routeLen > 0 ? s / routeLen : 0f).ToArray();
            GameState.MarchWallsOpen = new bool[3];
            GameState.PursuitEnraged = false;
            GameState.ObjectiveText = "MARCH TO THE " + siteLabel;
            GameEvents.Banner?.Invoke(provinceName.ToUpperInvariant(), "Fight up the road to the " + siteLabel.ToLowerInvariant() + ".");
            Debug.Log($"[Battle] march: road {routeLen:0} m, walls at {string.Join(" / ", wallS.Select(s => s.ToString("0")))} m, end {endKind}, faction {faction}");
            for (int i = 0; i < 8; i++) RoadSpawn(true);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        /// Distance along the route of the point closest to p.
        float Project(Vector3 p)
        {
            float best = 0, bd = float.MaxValue;
            for (int i = 0; i < route.Length - 1; i++)
            {
                Vector3 a = route[i], b = route[i + 1], ab = Flat(b - a);
                float len = ab.magnitude; if (len < 0.01f) continue;
                float t = Mathf.Clamp01(Vector3.Dot(Flat(p - a), ab) / (len * len));
                float d = Flat(p - (a + ab * t)).sqrMagnitude;
                if (d < bd) { bd = d; best = cum[i] + t * len; }
            }
            return best;
        }

        Vector3 PointAt(float s, out Vector3 tangent)
        {
            s = Mathf.Clamp(s, 0, routeLen);
            for (int i = 0; i < route.Length - 1; i++)
                if (s <= cum[i + 1] || i == route.Length - 2)
                {
                    float len = Mathf.Max(0.01f, cum[i + 1] - cum[i]);
                    tangent = Flat(route[i + 1] - route[i]).normalized;
                    return Vector3.Lerp(route[i], route[i + 1], Mathf.Clamp01((s - cum[i]) / len));
                }
            tangent = Vector3.forward; return route.Length > 0 ? route[0] : heroStart;
        }

        Vector3 Beside(float s, float sideMin, float sideMax)
        {
            var p = PointAt(s, out var t);
            Vector3 side = Vector3.Cross(Vector3.up, t) * (Random.value < 0.5f ? -1f : 1f);
            p += side * Random.Range(sideMin, sideMax);
            if (nav != null && nav.Snap(p, 6f, out var sp)) p = sp;
            p.y = Horde.GroundY(p, heroStart.y);
            return p;
        }

        // ---- strength by distance (spec: "enemies ahead get stronger with distance, not time")
        float RoadHp(float s) => Progression.MarchHealth(taken) * (1.0f + 0.3f * DK) * (1f + 0.9f * Mathf.Clamp01(s / Mathf.Max(1f, routeLen))) * TierHp;
        float RoadDmg(float s) => Progression.MarchBlows(taken) * (1.7f + 0.25f * DK) * (1f + 0.4f * Mathf.Clamp01(s / Mathf.Max(1f, routeLen))) * (DK < 0.5f ? 0.82f : 1f) * TierDmg * PactDmg;

        Enemy SpawnAhead(EnemyKind k, Vector3 p, bool rise, float s, int xp)
        {
            var e = horde.Spawn(k, p, Look(p), rise, RoadHp(s), RoadDmg(s));
            if (e) e.xpWorth = xp;
            return e;
        }

        int Stretch(float s) { for (int w = 0; w < 3; w++) if (s < wallS[w]) return w; return 3; }

        /// A road enemy ahead of the hero, in the stretch he is on, from that stretch's fixed pool.
        void RoadSpawn(bool start = false)
        {
            int st = Stretch(furthest);
            if (roadSpawned[st] >= RoadPerStretch) return;
            float stop = st < 3 ? wallS[st] - 3f : routeLen - 8f;
            float s = start ? Random.Range(10f, 30f) : furthest + Random.Range(14f, 34f);
            if (s > stop) s = Mathf.Max(furthest + 6f, stop - Random.Range(0f, 8f));
            roadSpawned[st]++;
            var options = ambush.Where(a => { float q = Project(a); return q > furthest + 8f && q < stop && Stretch(q) == st; }).ToArray();
            Vector3 p;
            if (options.Length > 0 && Random.value < 0.6f) { var a = options[Random.Range(0, options.Length)]; var j = Random.insideUnitCircle * 1.5f; p = a + new Vector3(j.x, 0, j.y); s = Project(p); }
            else p = Beside(s, 2f, 9f);
            SpawnAhead(HordeKind(), p, Random.value < 0.4f, s, XpRoadBody);
        }

        void MarchDirector(float dt)
        {
            var hero = Hero.I;
            if (hero && hero.HpMax > 0f) marchLowestLife = Mathf.Min(marchLowestLife, hero.Hp / hero.HpMax);
            Vector3 hp = hero ? hero.transform.position : heroStart;
            heroS = Project(hp);
            float limit = float.MaxValue;
            for (int w = 0; w < 3; w++) if (wallState[w] < 2) { limit = wallS[w]; break; }
            if (heroS > furthest + 0.5f) furthest = Mathf.Min(heroS, limit + 1f);

            PursuitTick();
            if (siteEnding) { SiteEndingTick(); return; }
            if (climax) { ClimaxTick(); return; }

            // the walls: the ambush wakes when the hero comes within 14 m of the next closed wall
            for (int w = 0; w < 3; w++)
            {
                if (wallState[w] == 0 && furthest >= wallS[w] - 14f && (w == 0 || wallState[w - 1] == 2)) StartWall(w);
                if (wallState[w] == 1) WallTick(w);
            }

            // the road ahead (a fixed pool per stretch), never more than the crowd allows
            if (activeWall < 0)
            {
                float target = Mathf.Min(14f + 14f * MarchProgress01, crowdCap * 0.5f);
                int ahead = Enemy.All.Count(e => e.Alive && !e.pursuer && !e.noXp);
                if (ahead < target)
                {
                    roadSpawnAcc += (time < 10f ? 2f : 3.5f) * dt;
                    while (roadSpawnAcc >= 1f) { roadSpawnAcc -= 1f; RoadSpawn(); }
                }
            }
            if (WallsOpen == 3 && (Flat(hp - site).magnitude < 14f || heroS > routeLen - 10f)) StartClimax();

            // the dead of the road left far behind drop out (pursuers are kept: they are the Pursuit)
            if (time >= cullAt)
            {
                cullAt = time + 1f;
                foreach (var e in Enemy.All.ToArray())
                    if (e.Alive && !e.pursuer && !(e.kind.elite || e.kind.captain || e.kind.boss) && Project(e.Pos) < furthest - 45f) horde.Despawn(e);
            }

            GameState.HasObjectivePoint = true;
            if (activeWall >= 0)
            {
                // round 24 (note 3): the wall's place on the road, never an enemy (the marker rode on the nearest ambusher)
                GameState.ObjectivePoint = PointAt(wallS[activeWall], out _);
            }
            else
            {
                int next = route.Length - 1;
                for (int i = 1; i < route.Length; i++) if (cum[i] > furthest + 3f) { next = i; break; }
                GameState.ObjectivePoint = route[next];
            }
        }

        // ------------------------------------------------------------------ the rune walls

        void StartWall(int w)
        {
            wallState[w] = 1; activeWall = w; wallPulseAt[w] = time; wallSpawned[w] = 0; wallFoes[w].Clear(); wallDeadSeen[w] = 0; wallLastDeath[w] = time; rangedSpawned[w] = 0;
            GameState.ObjectiveText = "BREAK THE AMBUSH";
            GameEvents.Banner?.Invoke("AMBUSH", Host ? "The demons bar the road. Break them to march on." : "The dead bar the road. Break them to march on.");
        }

        void WallTick(int w)
        {
            // 40 in four pulses of 10, 5 s apart, on the hero's side of the wall
            if (wallSpawned[w] < WallFoes && time >= wallPulseAt[w])
            {
                wallPulseAt[w] = time + 5f;
                var c = PointAt(wallS[w] - 6f, out _);
                var near = ambush.Where(a => Flat(a - c).sqrMagnitude < 24f * 24f && Project(a) < wallS[w]).ToArray();
                for (int i = 0; i < 10 && wallSpawned[w] < WallFoes; i++)
                {
                    var j = Random.insideUnitCircle * 2f;
                    Vector3 p = near.Length > 0 ? near[Random.Range(0, near.Length)] + new Vector3(j.x, 0, j.y) : Beside(wallS[w] - Random.Range(1f, 12f), 2f, 10f);
                    // ranged bodies: none at the first wall, 2 at the second, 4 at the third (a deep Cinder March killed a
                    // level-6 bot at wall 1 with six Hurlers' bolts)
                    int ranged = w * 2, perPulse = Mathf.CeilToInt(ranged / 4f);
                    var kind = kArcher != null && i < perPulse && rangedSpawned[w] < ranged ? kArcher : HordeKind();
                    if (kind == kArcher) rangedSpawned[w]++;
                    var e = SpawnAhead(kind, p, Random.value < 0.5f, wallS[w], XpWallBody);
                    wallSpawned[w]++;
                    if (e) wallFoes[w].Add(e);
                }
            }
            // a body that failed to spawn counts as fallen (the ambush is 40 on paper)
            int alive = wallFoes[w].Count(e => e && e.Alive);
            int dead = wallSpawned[w] - alive;
            if (dead != wallDeadSeen[w]) { wallDeadSeen[w] = dead; wallLastDeath[w] = time; }
            // stragglers that stay away (a Hurler kiting, a body stuck off the road) slip away after 15 s without a kill
            if (wallSpawned[w] >= WallFoes && time - wallLastDeath[w] > 15f && Hero.I)
                foreach (var e in wallFoes[w]) if (e && e.Alive && Flat(e.Pos - Hero.I.transform.position).magnitude > 18f) { FxPool.Play("horde_recede", e.Pos, Quaternion.identity, 1f, 0.8f); horde.Despawn(e); }
            if (wallSpawned[w] >= WallFoes && dead >= WallOpensAt) OpenWall(w);
        }

        /// Round 31 test (-marchend): open the three walls, carry the hero 14 m short of the site and start the site's guards.
        public void DebugMarchEnd()
        {
            if (!march || climax || siteEnding) return;
            for (int w = 0; w < 3; w++) if (wallState[w] != 2) OpenWall(w);
            foreach (var e in Enemy.All.ToArray()) if (e && e.Alive) horde.Despawn(e);
            Vector3 toRoad = route.Length > 1 ? Flat(route[route.Length - 2] - site).normalized : Vector3.back;
            Vector3 hp = site + toRoad * 14f; if (nav != null && nav.Snap(hp, 6f, out var sp)) hp = sp; hp.y = Horde.GroundY(hp, site.y + 2f);
            var h = Hero.I; if (h) { var cc = h.GetComponent<CharacterController>(); if (cc) cc.enabled = false; h.transform.position = hp; if (cc) cc.enabled = true; }
            furthest = heroS = routeLen;
            StartClimax();
        }

        void OpenWall(int w)
        {
            wallState[w] = 2; activeWall = -1; WallOpenedAt[w] = time; WallFrontGap[w] = pursuitWake >= 0f ? gapMin : -1f; gapMin = 999f;
            if (wallBlock[w]) Destroy(wallBlock[w]);
            if (wallCurtain[w]) wallCurtain[w].Open();
            GameState.MarchWallsOpen = wallState.Select(x => x == 2).ToArray();
            GameState.ObjectiveText = "MARCH TO THE " + siteLabel;
            GameEvents.Banner?.Invoke(w < 2 ? "THE ROAD IS OPEN" : "THE LAST WALL FALLS", w < 2 ? "March on." : "The " + siteLabel.ToLowerInvariant() + " lies ahead.");
        }

        // ------------------------------------------------------------------ the Pursuit

        void PursuitTick()
        {
            pursuers.RemoveAll(e => !e || !e.Alive || !e.pursuer);
            if (climax || siteEnding || !Hero.I) return;
            if (pursuitWake < 0f)
            {
                if (wallState[0] != 2 && time < PursuitLatest && time < EnrageAt) return;
                pursuitWake = time; PursuitWokeAt = time; frontS = heroS - PursuitBack;
            }
            // the front: FrontPace up the road, never more than FrontLag behind the hero; enraged it runs at the hero
            frontS += (PursuitEnraged ? Hero.I.RunSpeed * 0.9f : FrontPace) * UnityEngine.Time.deltaTime;
            frontS = Mathf.Clamp(frontS, heroS - FrontLag, heroS);
            if (!PursuitEnraged) gapMin = Mathf.Min(gapMin, heroS - frontS);
            bool caught = heroS - frontS <= FrontReach || PursuitEnraged;
            // the warnings (spec: 5:00 small, 6:00 big)
            if (!warned5 && time >= EnrageAt - 60f) { warned5 = true; GameEvents.Banner?.Invoke("", Host ? "The demons are gathering behind you." : "The dead are gathering behind you."); }
            if (!PursuitEnraged && time >= EnrageAt)
            {
                PursuitEnraged = true; GameState.PursuitEnraged = true; pursuitDmg = 1.5f;
                GameEvents.Banner?.Invoke(Host ? "THE DEMONS CLOSE IN!" : "THE DEAD CLOSE IN!", "");
                foreach (var e in pursuers) Enrage(e);
                Gravemarch.FX.GMFxPursuit.EnrageAll();   // VFX: the full glow (weapon and body rim) on every pursuer
                PursuitEnrage?.Invoke();
            }
            // from 8:00 the enraged Pursuit hits x1.25 harder every 30 s
            if (PursuitEnraged && time >= 480f)
            {
                int steps = 1 + Mathf.FloorToInt((time - 480f) / 30f);
                if (steps != pursuitSteps) { pursuitSteps = steps; pursuitDmg = 1.5f * Mathf.Pow(1.25f, steps); foreach (var e in pursuers) e.dmgMult = PursuerDmg(); }
            }
            float pace = Hero.I.RunSpeed * (PursuitEnraged ? 1.15f : 0.9f);
            Vector3 hpos = Hero.I.transform.position;
            foreach (var e in pursuers)
            {
                float es = Project(e.Pos);
                e.speedAbs = caught || es < frontS - 2f ? pace : FrontPace;   // behind the front: catch it up; at it: walk with it
                if (PursuitFirstContact < 0f && (e.Pos - hpos).sqrMagnitude < 2.5f * 2.5f) PursuitFirstContact = time;
            }
            // a pursuer left far behind (the hero outran it) comes back in at the front
            foreach (var e in pursuers.ToArray()) if (Project(e.Pos) < Mathf.Min(frontS, heroS - PursuitBack) - 30f) { Gravemarch.FX.GMFxPursuit.Unmark(e); horde.Despawn(e); pursuers.Remove(e); }
            int want = PursuitTarget(PursuitStart + (time - pursuitWake), time), n = 0;
            // (first test: a bot that stood still killed 5,600 pursuers in 11 minutes and never died: they came in a stream of
            // fresh bodies, three a frame. Now three a second at most, and the enraged ones get tougher with the damage step)
            if (time < pursuitSpawnAt) n = 99;
            else pursuitSpawnAt = time + (PursuitEnraged ? 0.5f : 1f);
            while (pursuers.Count < want && n++ < 3 && horde.Alive < crowdCap)
            {
                Vector3 p;
                float at = Mathf.Min(frontS, heroS - 28f);   // at the front, and always off screen (28 m+ behind the hero)
                if (at >= 0f) p = Beside(at, 0.5f, 6f);
                else { var a = PointAt(0f, out var tg); p = a - tg * (-at) + Vector3.Cross(Vector3.up, tg) * Random.Range(-5f, 5f); if (nav != null && nav.Snap(p, 8f, out var sp)) p = sp; p.y = Horde.GroundY(p, heroStart.y); }
                var e = horde.Spawn(HordeKind(), p, Look(p), false, PursuerHp(), RoadDmg(0f));
                if (!e) break;
                e.pursuer = true; e.noXp = true; e.speedAbs = pace; e.dmgMult = PursuerDmg();
                Gravemarch.FX.GMFxPursuit.Mark(e);                 // VFX: the faint ground wisp in EnrageColour
                if (PursuitEnraged) { e.enraged = true; Gravemarch.FX.GMFxPursuit.Enrage(e); }
                pursuers.Add(e);
                PursuerSpawned?.Invoke(e);
            }
        }

        float PursuerDmg() => RoadDmg(0f) * pursuitDmg;
        /// The spec sets the Pursuit's numbers, pace and damage, not its health. Tuning (round 23 test: a bot standing still at
        /// level 5 killed every pursuer within a second and lived past 11 minutes): health grows with the clock, x1 at 0:30 to
        /// x4 at 6:00, and the enraged ones take the damage step too (x1.5, then x1.25 every 30 s from 8:00).
        float PursuerHp() => RoadHp(heroS) * (1f + Mathf.Max(0f, time - PursuitStart) / 110f) * (PursuitEnraged ? pursuitDmg : 1f);
        void Enrage(Enemy e) { e.enraged = true; e.dmgMult = PursuerDmg(); }

        /// Spec: 4 alive at the start, +3 every 30 s, at most 36; enraged from 6:00, +6 every 30 s, at most 60. Round 25: t is
        /// the Pursuit's own clock (0:30 at its wake), clock the battle's (the enrage stays at 6:00).
        public static int PursuitTarget(float t, float clock)
        {
            if (t < PursuitStart) return 0;
            int calm = Mathf.Min(36, 4 + 3 * Mathf.FloorToInt((Mathf.Max(PursuitStart, Mathf.Min(t, PursuitStart + EnrageAt - 0.01f)) - PursuitStart) / 30f));
            if (clock < EnrageAt) return calm;
            return Mathf.Min(60, calm + 6 * (1 + Mathf.FloorToInt((clock - EnrageAt) / 30f)));
        }

        // ------------------------------------------------------------------ the site

        void StartClimax()
        {
            climax = true; climaxAt = time; climaxBurstAt = time + 2f;
            guardians.Clear();
            foreach (var e in pursuers.ToArray()) if (e && e.Alive) { FxPool.Play("horde_recede", e.Pos, Quaternion.identity, 1f, 0.8f); Gravemarch.FX.GMFxPursuit.Unmark(e); horde.Despawn(e); }   // the Pursuit ends at the site
            pursuers.Clear();
            Vector3 back = site + (route.Length > 1 ? Flat(site - route[route.Length - 2]).normalized : Vector3.forward) * 5f;
            // round 31 (owner note 16: "the elite demon at the end of the march was stuck in textures"): the guards were placed
            // 5 m past the road's end (and 2 m to the side) with no check, which on some roads is inside the end scenery. Now
            // each takes the nearest spot on open walk grid, clear of props, toward the road.
            Vector3 toRoad = route.Length > 1 ? Flat(route[route.Length - 2] - site).normalized : Vector3.back;
            back = OpenSpot(back, toRoad, "elite");
            bool lordProvince = endKind == "Lord" && lordDuel;
            // a Lord province: the Lord comes instead of the captain (the duel at the site); the necromancer guards first
            if (!lordProvince)
            {
                var g1 = horde.Spawn(kCaptain, OpenSpot(site + new Vector3(2f, 0, 0), toRoad, "captain"), Look(site), true, RoadHp(routeLen) * 1.6f, RoadDmg(routeLen));
                if (g1) { g1.xpWorth = XpGuard; guardians.Add(g1); }
            }
            var g2 = horde.Spawn(kElite, back, Look(back), true, RoadHp(routeLen), RoadDmg(routeLen));   // (x1.3 was too much on a kiting Ash Witch: a bot died chasing her for 3 minutes)
            if (g2) { g2.xpWorth = XpGuard; guardians.Add(g2); }
            GameState.ObjectiveText = "BREAK THE GUARDIANS OF THE " + siteLabel;
            GameEvents.Banner?.Invoke("THE " + siteLabel + " IS GUARDED", lordProvince ? "Break its guard, then face its Lord." : "Break its guardians to take " + provinceName + ".");
        }

        /// Round 31: the nearest point to `want` (up to 12 m) on the walk grid with 2 m of walkable ground all round and no
        /// solid-looking prop (any renderer 0.6-30 m, colliders or not) within 1.2 m of the body; ties go toward the road.
        public static readonly List<string> SpotLog = new();   // autotest
        Vector3 OpenSpot(Vector3 want, Vector3 toRoad, string who)
        {
            var props = new List<Bounds>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.forceRenderingOff || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                int L = r.gameObject.layer; if (L == 2 || L == 5 || L == 8 || L == 9) continue;
                var b = r.bounds; float m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (b.size.y < 0.6f || m > 30f || b.SqrDistance(want) > 20f * 20f) continue;
                if (r.GetComponentInParent<Enemy>() || r.GetComponentInParent<Hero>()) continue;
                string n = r.name; if (n.Contains("Grass") || n.Contains("Flower") || n.Contains("Fern") || n.Contains("Decal")) continue;
                props.Add(b);
            }
            bool Open(Vector3 p)
            {
                if (nav != null)
                {
                    if (!nav.IsWalk(p)) return false;
                    for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; if (!nav.IsWalk(p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 2f)) return false; }
                }
                float gy = Horde.GroundY(p, p.y);
                var body = new Bounds(new Vector3(p.x, gy + 1.1f, p.z), new Vector3(2.4f, 1.6f, 2.4f));
                foreach (var b in props) if (b.Intersects(body) && b.min.y < gy + 1.6f) return false;
                return true;
            }
            Vector3 best = want; float bestScore = float.MinValue; bool found = false;
            for (int ring = 0; ring <= 24 && !found; ring++)
            {
                float rad = ring * 0.5f; int steps = ring == 0 ? 1 : 16;
                for (int k = 0; k < steps; k++)
                {
                    float a = k * Mathf.PI * 2f / steps;
                    Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), p = want + d * rad;
                    if (!Open(p)) continue;
                    float score = Vector3.Dot(d, toRoad);
                    if (score > bestScore) { bestScore = score; best = p; found = true; }
                }
            }
            if (!found && nav != null && nav.Snap(want, 12f, out var sp)) best = sp;
            best.y = Horde.GroundY(best, want.y);
            SpotLog.Add($"{provinceName} {who}: wanted ({want.x:0.0}, {want.z:0.0}) {(Open(want) ? "open" : "BLOCKED")}, placed ({best.x:0.0}, {best.z:0.0}) {(best - want).magnitude:0.0} m away, {(found ? "open" : "no open spot within 12 m: snapped")}");
            return best;
        }

        void ClimaxTick()
        {
            // the guards raise the dead round the site; the raised give no XP
            if (time >= climaxBurstAt && time - climaxAt < 42f)
            {
                climaxBurstAt = time + 6f;
                var gr = graves.Where(g => Flat(g - site).sqrMagnitude < 20f * 20f).ToArray();
                RaiseNoXp(gr.Length > 0 ? gr[Random.Range(0, gr.Length)] : site, 5, gr.Length > 0 ? 2.5f : 6f);
            }
            var alive = guardians.FirstOrDefault(g => g && g.Alive);
            GameState.HasObjectivePoint = true;
            GameState.ObjectivePoint = alive ? alive.Pos : site;
            if (!alive && time - climaxAt >= 3f)
            {
                // The last guard settles the share carried by skipped or despawned road foes.
                GiveXp(MarchXpLeft());
                if (pendingLevels > 0 || GameState.Flow == FlowState.LevelUp) return;
                siteEnding = true;
                centre = site;   // the Lord's duel ring and the vault take the open ground at the site
                if (!(endKind == "Treasure" || (endKind == "Lord" && lordDuel))) { Crumble(); After2(2.5f, Win); }
            }
        }

        void SiteEndingTick()
        {
            if (endKind == "Treasure") TreasureDirector();
            else if (endKind == "Lord" && lordDuel) DuelDirector();
            if (!(endKind == "Lord" && lordDuel && duelPhase >= 2)) GameState.HasObjectivePoint = false;
        }

        void RaiseNoXp(Vector3 at, int n, float r)
        {
            n = Mathf.Min(n, Mathf.Max(0, crowdCap - horde.Alive));
            for (int i = 0; i < n; i++)
            {
                float a = (i / (float)n) * Mathf.PI * 2 + Random.value;
                Vector3 p = at + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                if (nav != null && !nav.Snap(p, 2f, out p)) continue;
                Horde.NextTell = 0.8f;
                var e = horde.Spawn(kHorde, p, Look(p), true, RoadHp(routeLen), RoadDmg(routeLen));
                if (e) e.noXp = true;
            }
        }

        float MarchObjective01() => climax || siteEnding ? 1f : MarchProgress01;
    }
}
