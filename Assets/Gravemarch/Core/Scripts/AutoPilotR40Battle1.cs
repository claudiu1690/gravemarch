using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Gravemarch.Core
{
#if !B1_BASELINE
    public partial class AutoPilot
    {
        readonly string fieldProof = Arg("-b1proof");
        readonly List<Vector3> botRoute = new();
        Enemy botQuarry;
        int botLife, botStep;
        float repath;
        Battle.FieldPack filmPack;
        bool failedField;
        int filmPulls;

        internal void DriveField(Hero h, Battle b)
        {
            if (b.purge) { DrivePurge(h, b); return; }
            if (b.over || b.time >= b.duration || GameState.Flow != FlowState.Battle) return;
            if (fieldProof == null && (Arg("-openingproof") != null || Arg("-openingbot") == "stand" || plan == "idle")) return;
#if GM_DEBUG
            if (PassiveForLoss) return;
#endif
            var it = h.intent;
            it.Clear(); Hero.Manual = false;
            if (h.Hp < h.HpMax * .45f && h.Flasks > 0) it.flask = true;
            if (fieldProof == "stand" || fieldProof == "captain" && b.time < 120.1f ||
                fieldProof != null && fieldProof != "forward" && b.OpeningAge <= 5.1f) return;
            if (fieldProof == "forward") { it.move = it.aim = GM.I.rig.Forward; return; }
            if (fieldProof == "pair" && filmPack == null)
                filmPack = b.field.Where(g => g.Living == 2 && !g.captain)
                    .OrderBy(g => OpeningFlat(g.home - h.transform.position).sqrMagnitude).FirstOrDefault();
            Vector3 pos = h.transform.position;
            if (!botQuarry || botQuarry.serial != botLife || !botQuarry.Alive || botQuarry.returningHome ||
                !botQuarry.pack.alert && b.FieldChasing > 0)
            {
                botQuarry = null;
                float best = float.PositiveInfinity;
                foreach (var g in b.field)
                {
                    if (g.returning || fieldProof == "pair" && g != filmPack ||
                        fieldProof == "captain" && !g.captain) continue;
                    foreach (var e in g.members)
                    {
                        if (!e || !e.Alive || e.pack != g || e.state == Enemy.State.Rising) continue;
                        float d = b.nav.PathDist(e.Pos) + (g.alert ? 0f : 150f);
                        if (d < best) { best = d; botQuarry = e; }
                    }
                }
                if (!botQuarry) return;
                botLife = botQuarry.serial; repath = -1;
            }
            var dest = botQuarry.Pos;
            if (fieldProof == "captain")
            {
                var direction = dest - pos;
                GM.I.rig.yaw = Mathf.MoveTowardsAngle(GM.I.rig.yaw, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 90f * Time.deltaTime);
            }
            var heading = OpeningFlat(dest - pos);
            it.aim = heading.normalized;
            if (heading.sqrMagnitude < 1.75f * 1.75f) return;
            if (!b.FieldClear(pos, dest))
            {
                if (Time.time >= repath || botStep >= botRoute.Count)
                { b.FieldRoute(pos, dest, botRoute); repath = Time.time + 1f; botStep = 0; }
                while (botStep < botRoute.Count && OpeningFlat(botRoute[botStep] - pos).sqrMagnitude < .38f) botStep++;
                if (botStep < botRoute.Count) heading = OpeningFlat(botRoute[botStep] - pos);
            }
            it.move = heading.normalized;
        }

        void OnEnable()
        {
            if (purgeProof != null) StartCoroutine(PurgeProof());
            if (fieldProof != null) StartCoroutine(FieldPictures());
        }

        void LogField(FormattableString line) => Debug.Log("[B1] " + FormattableString.Invariant(line));
        void FieldCheck(bool test, string message)
        {
            if (!test) { failedField = true; Debug.LogError("[B1] FAIL " + message); }
        }

        IEnumerator FieldPictures()
        {
            var eof = new WaitForEndOfFrame();
            bool film = fieldProof == "pair" || ArgInt("-b1film", 0) == 1;
            if (film) Directory.CreateDirectory(Path.Combine(dir, "frames"));
            Time.captureFramerate = 30;
            Battle b = null; int shot = 0, frame = 0, corner = 0;
            var times = new[] { 5, 15, 30 };
            bool ninety = false, captainShot = false, captainPost = false;
            Vector3 heading = default;
            while (true)
            {
                yield return eof;
                if (!Battle.I || !Hero.I || GameState.Flow != FlowState.Battle) continue;
                if (!b)
                {
                    b = Battle.I; heading = GM.I.rig.Forward;
                    FieldCheck(b.PackRules != null && b.field.Count == 12 && b.PlacedTotal == 20, "opening roster");
                    FieldCheck(Screen.width == StillW && Screen.height == StillH, "1920x1080 capture required");
                    FieldCheck(b.field.Count(g => g.patrol) == 6 && b.field.Count(g => g.captain && g.Living == 3) == 1,
                        "six patrols and one guarded Captain required");
                    foreach (var g in b.field)
                        foreach (var e in g.members)
                        {
                            float leg = OpeningFlat(e.patrolEnd - e.wanderHome).magnitude;
                            FieldCheck(g.patrol ? leg >= 5.999f && leg <= 10.001f && b.FieldClear(e.wanderHome, e.patrolEnd) :
                                leg < .01f, "invalid field patrol or guard post");
                        }
                    if (failedField) break;
                    foreach (var a in b.field)
                        foreach (var c in b.field)
                            if (a.id < c.id) FieldCheck(OpeningFlat(a.home - c.home).magnitude >= 9, "overlapping homes");
                }
                float age = b.OpeningAge;
                if (corner <= (fieldProof == "forward" ? 10 : 0) && age >= corner)
                    LogPatrolFootprint(b, Hero.I, heading, corner++);
                if (film && frame < (fieldProof == "pair" ? 450 : 600))
                {
                    SaveFieldFrame(Path.Combine("frames", $"frame_{frame:D4}.jpg"), true);
                    frame++;
                }
                if (fieldProof != "forward" && shot < times.Length && age >= times[shot] && (shot == 0 || fieldProof == "stand"))
                {
                    int t = times[shot++];
                    SaveFieldFrame($"field_{t:D2}.png", false);
                    if (t == 5)
                    {
                        FieldCheck(OpeningFlat(Hero.I.transform.position - b.heroStart).magnitude < .15f && b.WakeAge < 0, "standing start");
                        CheckFieldView(b, heading);
                        if (Arg("-startskills") != null) CheckQuietSkills(b);
                    }
                }
                if (!ninety && b.time >= 90f && fieldProof == "run")
                { ninety = true; SaveFieldFrame("hunt_090.png", false); }
                if (!captainShot && b.time >= 120 && fieldProof == "captain")
                { captainShot = true; SaveFieldFrame("herald_120.png", false); }
                if (fieldProof == "run" && ninety) { if (failedField) Application.Quit(1); yield break; }
                if (fieldProof == "pair" && frame == 450)
                {
                    FieldCheck(filmPack != null && filmPack.Living == 0 && b.PlacedDead == 2 && filmPulls == 1, "only the filmed pair may join and die");
                    break;
                }
                if (fieldProof == "entry" && (b.LargestPull > 0 || age >= 45f))
                {
                    FieldCheck(b.LargestPull > 0 && b.LargestPull <= 2 && (b.WakeCause == "sight" || b.WakeCause == "hit"),
                        "approach should wake one nearby solo or pair");
                    break;
                }
                if (fieldProof == "stand" && age >=  (OpeningForceAt ?? 30f) + 1f)
                {
                    FieldCheck(b.WakeCause == (OpeningForceAt.HasValue ? "forced" : "timer") &&
                        Mathf.Abs(b.WakeAge - (OpeningForceAt ?? 30f)) < .2f && b.FieldIdle == 20 && b.FieldChasing == 0, "quiet clock wake");
                    break;
                }
                if (fieldProof == "forward" && age >= 10f) { FieldCheck(OpeningFlat(Hero.I.transform.position - b.heroStart).magnitude > 1, "forward movement"); break; }
                if (captainShot)
                {
                    var post = b.field.Find(g => g.captain);
                    var captain = post?.members.Find(e => e && e.pack == post && e.Alive && e.kind.captain);
                    if (captain)
                    {
                        var cam = GM.I.cam;
                        var body = StillSubject.Measure(captain.transform, "captain", "post", captain.anim.CurrentName);
                        var chest = cam.WorldToViewportPoint(body.chest);
                        if (chest.z > 0 && chest.x > .08f && chest.x < .92f && chest.y > .08f && chest.y < .90f &&
                            body.ClearRay(cam.transform.position, body.chest))
                        {
                            if (!captainPost)
                            {
                                captainPost = true; SaveFieldFrame("captain_post.png", false);
                                LogField($"captainView clock={b.time:F2} pack={post.id} state={captain.state} home={post.home:F2}");
                            }
                            if (post.alert) { SaveFieldFrame("captain_contact.png", false); break; }
                        }
                    }
                }
                if (fieldProof == "captain" && b.time > 165f) { FieldCheck(false, "captain unreachable"); break; }
            }
            foreach (var error in errors) FieldCheck(false, error);
            LogField($"{(failedField ? "FAIL" : "PASS")} {fieldProof} frames={frame}");
            Application.Quit(failedField ? 1 : 0);
        }

        internal void FieldPulled(Battle.FieldPack g)
        {
            if (purgeProof == "film") filmedPulls++;
            if (fieldProof != "pair") return;
            filmPulls++;
            FieldCheck(g == filmPack && g.Living == 2, "an unrelated pack entered the pair film");
        }

        void SaveFieldFrame(string file, bool jpg)
        {
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(dir, file), jpg ? texture.EncodeToJPG(90) : texture.EncodeToPNG()); }
            finally { Destroy(texture); }
        }

        void CheckFieldView(Battle b, Vector3 heading)
        {
            var cam = GM.I.cam;
            var original = cam.targetTexture; var previous = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(StillW, StillH, 24, RenderTextureFormat.ARGB32);
            var beauty = new Texture2D(StillW, StillH, TextureFormat.RGBA32, false);
            var without = new Texture2D(StillW, StillH, TextureFormat.RGBA32, false);
            int bodies = 0; var groups = new HashSet<int>();
            bool left = false, right = false, front = false;
            try
            {
                cam.targetTexture = rt;
                ReadStill(cam, beauty, new RectInt(0, 0, StillW, StillH));
                foreach (var g in b.field)
                foreach (var e in g.members)
                {
                    var d = OpeningFlat(e.Pos - b.heroStart);
                    float bearing = Vector3.SignedAngle(heading, d, Vector3.up);
                    var chest = cam.WorldToViewportPoint(e.Pos + Vector3.up * 1.25f);
                    bool seen = false;
                    if (chest.z > 0 && chest.x > 0 && chest.x < 1 && chest.y > 0 && chest.y < 1)
                    {
                        var body = StillSubject.Measure(e.transform, e.serial.ToString(), "waiting", e.anim.CurrentName);
                        Vector2 lo = Vector2.one, hi = Vector2.zero;
                        foreach (var c in body.corners)
                        {
                            Vector2 v = cam.WorldToViewportPoint(c);
                            lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v);
                        }
                        var box = Rect.MinMaxRect(Mathf.Clamp01(lo.x), Mathf.Clamp01(lo.y), Mathf.Clamp01(hi.x), Mathf.Clamp01(hi.y));
                        seen = box.width > .004f && box.height > .03f && body.ClearRay(cam.transform.position, body.chest) &&
                            VisiblePixels(cam, body, box, beauty, without, .03f, out _);
                    }
                    if (seen) { groups.Add(g.id); bodies++; left |= bearing < -10; right |= bearing > 10; front |= Mathf.Abs(bearing) <= 40; }
                    LogField($"viewBody id={e.serial} pack={g.id} bearing={bearing:F1} visible={seen}");
                }
            }
            finally
            {
                cam.targetTexture = original; RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt); Destroy(beauty); Destroy(without);
            }
            LogField($"view age=5 groups={groups.Count} bodies={bodies} left={left} right={right} front={front} corner={b.startCorner}");
            FieldCheck(groups.Count >= 3 && left && right && front && GM.I.rig.Zoom01 > .999f, "five-second field composition");
        }

        void CheckQuietSkills(Battle b)
        {
            FieldCheck(Battle.Build.Owned("spikes") != null, "Grave Spikes must be carried in the skill proof");
            int picked = 0;
            foreach (var pack in b.field)
            foreach (var body in pack.members)
            {
                // Sample inside each unalerted body's acquisition radius, without moving the hero.
                var p = body.Pos + Vector3.right * .25f;
                if (Hero.DensestDirection(p, 1f, out _) > 0 || Hero.DensestCluster(p, 1f, out _) > 0 ||
                    Hero.PriorityTarget(p, 1f) || Horde.I.Nearest(p, 1f) || Horde.I.CountNear(p, 1f, true) > 0) picked++;
            }
            LogField($"quietSkills tested={b.FieldIdle} picked={picked}");
            FieldCheck(picked == 0 && b.FieldIdle == 20, "automatic skill picked an unalerted target");
        }

        void LogPatrolFootprint(Battle b, Hero h, Vector3 heading, int second)
        {
            var cam = GM.I.cam;
            var rig = GM.I.rig;
            var pos = h.transform.position;
            var right = Vector3.Cross(Vector3.up, heading);
            var focus = pos + Vector3.up - rig.Forward * 1.2f;
            var plane = new Plane(Vector3.up, pos);
            LogField($"camera t={second} age={b.OpeningAge:F3} eye={cam.transform.position:F2} hero={pos:F2} zoom={rig.Zoom01:F2} pitch={rig.LastPitch:F2} yaw={rig.yaw:F2} vfov={cam.fieldOfView:F2} focusDistance={Vector3.Distance(cam.transform.position, focus):F2} size={cam.pixelWidth}x{cam.pixelHeight}");
            foreach (var corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
            {
                var ray = cam.ViewportPointToRay(corner);
                if (!plane.Raycast(ray, out float distance)) { FieldCheck(false, "corner above horizon"); continue; }
                var p = ray.GetPoint(distance);
                var ground = Physics.RaycastAll(ray, 180f, Horde.GroundMask, QueryTriggerInteraction.Ignore)
                    .OrderBy(hit => hit.distance).FirstOrDefault(hit => hit.normal.y > .45f && b.nav.IsWalk(hit.point) &&
                        Mathf.Abs(b.nav.Height(hit.point, hit.point.y) - hit.point.y) < .8f);
                var rel = p - b.heroStart;
                string terrain = ground.collider ? ground.point.ToString("F2") : "outside walk surface";
                LogField($"footprint t={second} uv={corner:F0} planeWorld={p:F2} startRight={Vector3.Dot(rel, right):F2} startForward={Vector3.Dot(rel, heading):F2} walkGround={terrain}");
            }
        }
    }
#endif

    // This observer also compiles on its own against the shipped R39 player. Its native game
    // assemblies, scene data and inputs are identical when collecting the baseline.
    [DefaultExecutionOrder(10000)]
    public sealed class B1Readout : MonoBehaviour
    {
        static readonly BindingFlags fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo lifeId = typeof(Enemy).GetField("serial", fields);
        static readonly FieldInfo openingGroupId = typeof(Enemy).GetField("openingGroup", fields);
        static readonly FieldInfo currentMove = typeof(Hero).GetField("curMove", fields);
        static readonly FieldInfo shareField = typeof(Battle).GetField("share", fields);
        static string Flag(string name)
        {
            var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
        static readonly string moves = Flag("-b1moves");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            if (Flag("-b1measure") != "1") return;
            var go = new GameObject("B1 encounter measurements");
            DontDestroyOnLoad(go); go.AddComponent<B1Readout>();
        }
        sealed class Life
        {
            internal int id, group;
            internal bool fought;
            internal readonly List<string> strikes = new();
        }
        readonly Dictionary<int, Life> lives = new();
        readonly Dictionary<int, int> activated = new(), groupAlive = new(), fighting = new();
        readonly Dictionary<string, float> previousShare = new();
        readonly List<float> gaps = new();
        int maxChase, maxPackChase, maxJoined, maxAlive, sample, frameGroup = -1;
        static readonly int[] times = { 30, 60, 120 };
        float nearestNew = float.PositiveInfinity, lastDeath = -1;
        bool hadFight, measured;
        int trialKills;
        Battle battle;
        public static void SupplyMove(Hero h)
        {
            if (moves == null || !Battle.I || !h || Battle.Build == null || Battle.Build.level != 1) return;
            Enemy target = null; float best = float.PositiveInfinity;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || e.state == Enemy.State.Rising) continue;
                var delta = e.Pos - h.transform.position; delta.y = 0;
                if (delta.sqrMagnitude < best) { target = e; best = delta.sqrMagnitude; }
            }
            if (!target) return;
            var dir = target.Pos - h.transform.position; dir.y = 0;
            Hero.Manual = true;
            bool isolated = moves == "light2" || moves == "finisher";
            bool aimingBlow = !isolated || h.state == Hero.State.Attack && (currentMove.GetValue(h) as WeaponMove)?.name == moves;
            h.intent.aim = aimingBlow ? dir.normalized : -dir.normalized;
            // Start the combo outside sword range. In a single-move trial turn the
            // preparatory swings away and land the requested move through normal player input.
            h.intent.attack = best <= 36f && moves != "heavy";
            h.intent.heavy = best <= 6.25f && moves == "heavy";
            h.intent.move = best > 4f ? dir.normalized : Vector3.zero;
        }
        static void Log(FormattableString line) => Debug.Log("[B1] " + FormattableString.Invariant(line));
        void OnEnable() { Time.captureFramerate = 30; GameEvents.DamageNumber += Damage; }
        void OnDisable() { GameEvents.DamageNumber -= Damage; Battle.Finished -= Result; }
        void LateUpdate()
        {
            var b = Battle.I;
            if (!b || !Hero.I || GameState.Flow != FlowState.Battle || b.over) return;
            if (!battle)
            {
                battle = b; Battle.Finished += Result;
                Log($"observe battle={b.taken+1} scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} entry={b.entryLevel} seed={Flag("-seed")}");
            }
            if (battle != b || measured) return;
            if (moves != null && Battle.Build.level > 1)
            {
                measured = true; Hero.Manual = false;
                Log($"moveTrial requested={moves} soldierKills={trialKills}");
                Application.Quit(trialKills > 0 ? 0 : 1); return;
            }
            SupplyMove(Hero.I);
            groupAlive.Clear(); fighting.Clear();
            int alive = 0, chase = 0, waiting = 0, born = 0;
            bool started = false;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive) continue;
                int id = (int)lifeId.GetValue(e);
                if (!lives.TryGetValue(id, out var life))
                {
                    int home = (int)openingGroupId.GetValue(e);
                    if (born++ == 0) frameGroup--;
                    life = new Life { id = id, group = home >= 0 ? home : frameGroup };
                    lives.Add(id, life);
                    float range = Vector2.Distance(new Vector2(e.Pos.x, e.Pos.z), new Vector2(Hero.I.transform.position.x, Hero.I.transform.position.z));
                    if (b.time > 0 || hadFight) nearestNew = Mathf.Min(nearestNew, range);
                    Log($"observedPlace id={id} group={life.group} clock={b.time:F2} distance={range:F2} state={e.state}");
                }
                alive++; groupAlive.TryGetValue(life.group, out int n); groupAlive[life.group] = n + 1;
                if (e.state == Enemy.State.Wander) { waiting++; continue; }
                if (e.state == Enemy.State.Rising) continue;
                chase++; fighting.TryGetValue(life.group, out n); fighting[life.group] = ++n;
                maxPackChase = Math.Max(maxPackChase, n);
                if (life.fought) continue;
                life.fought = true;
                activated.TryGetValue(life.group, out n); activated[life.group] = ++n;
                maxJoined = Math.Max(maxJoined, n); started = true;
            }
            if (hadFight && chase == 0 && lastDeath < 0 && lives.Values.Any(v => v.fought && !groupAlive.ContainsKey(v.group))) lastDeath = b.time;
            if (started && lastDeath >= 0)
            {
                float gap = b.time - lastDeath; lastDeath = -1; gaps.Add(gap);
#if B1_BASELINE
                Log($"gap {gap:F3}");
#endif
            }
            hadFight = chase > 0;
            maxAlive = Math.Max(maxAlive, alive); maxChase = Math.Max(maxChase, chase);
            if (sample < times.Length && b.time >= times[sample])
            {
#if !B1_BASELINE
                if (b.PackRules != null) { waiting = b.FieldIdle; chase = b.FieldChasing; }
#endif
                Log($"sample t={times[sample++]} actual={b.time:F2} waiting={waiting} chasing={chase} alive={alive}");
            }
        }

        void Damage(Vector3 position, float amount, bool crit)
        {
            var b = Battle.I;
            if (!b || !Hero.I || b.over || Battle.Build == null || Battle.Build.level != 1 || amount <= 0) return;
            string source = null;
            var share = (Dictionary<string,float>)shareField.GetValue(b);
            foreach (var entry in share)
            {
                previousShare.TryGetValue(entry.Key, out var old);
                if (entry.Value > old) source = entry.Key;
                previousShare[entry.Key] = entry.Value;
            }
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || e.kind.id != "skeleton") continue;
                // Enemy.Hurt raises this synchronous event just after subtracting HP, before Die.
                var at = e.Pos + Vector3.up * (1.9f * e.Radius / e.kind.radius);
                if ((at - position).sqrMagnitude > .0025f) continue;
                int id = (int)lifeId.GetValue(e);
                if (!lives.TryGetValue(id, out var life)) return;
                string move = Skills.WeaponBlow ? (Skills.SwingMove ?? "sword") : (source ?? "unattributed");
                move = move.Replace(' ', '_');
                life.strikes.Add(move);
                Log($"hit level=1 id={id} move={move} crit={crit} damage={amount:F2} maxHp={e.maxHp:F2} hp={e.hp:F2} repeatHits={Mathf.CeilToInt(e.maxHp / amount)}");
                if (e.hp <= 0)
                {
                    trialKills++;
                    Log($"killhits level=1 id={id} hits={life.strikes.Count} moves={string.Join("+", life.strikes)}");
                }
                return;
            }
        }

        void Result(RunResult r)
        {
            if (!battle || measured) return;
            measured = true;
            int actualPull = maxJoined;
#if !B1_BASELINE
            if (battle.PackRules != null)
            {
                actualPull = battle.LargestPull;
                Log($"gaps count={battle.FieldGapCount} min={battle.ShortestGap:F3} mean={battle.GapSum / Math.Max(1,battle.FieldGapCount):F3} max={battle.LongestGap:F3}");
            }
#endif
            Log($"result battle={battle.taken+1} samples={sample} alivePeak={Math.Max(maxAlive,battle.peakAlive)} chasingPeak={maxChase} packChasingPeak={maxPackChase} largestPull={actualPull} nearestLater={nearestNew:F2} kills={r.kills} levels={r.level-battle.entryLevel} win={r.won}");
#if B1_BASELINE
            if (gaps.Count > 0) Log($"gaps count={gaps.Count} min={gaps.Min():F3} mean={gaps.Average():F3} max={gaps.Max():F3}");
#endif
            if (moves != null) Hero.Manual = false;
        }
    }
}
