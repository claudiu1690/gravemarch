using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        internal static readonly float? OpeningForceAt = Requested() &&
            float.TryParse(Arg("-wakeat"), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) &&
            seconds >= 0 && !float.IsInfinity(seconds) ? seconds : (float?)null;

        readonly string openingProof = Arg("-openingproof");
        readonly bool standOpening = Arg("-openingbot") == "stand" || OpeningForceAt.HasValue;
        bool openingInitialized, drivingOpening, previousManual, openingDone;
        bool campaignOpening => openingProof == "picks" || openingProof == "finish";
        bool roadProof => openingProof == "march" || openingProof == "marchhit" || openingProof == "marchforced";
        bool filmOpening => openingProof == "sight" || openingProof == "timer";
        Battle observed;
        Enemy firstBody;
        float firstAt = -1, chainEnd = -1, holdEndedAt = -1;
        int chainLinks;
        readonly Dictionary<int, (float at, string cause)> roadGroups = new();
        int alarmLinks, leftovers, starts, chases, startleEvents, maxOthers, maxDamage, maxPursuers, filmFrames;
        float maxMovement, maxClock;
        double proofDeadline;
        readonly HashSet<string> proofShots = new();
        readonly HashSet<string> attemptedShots = new();
        Enemy[] alarmActors;
        float previousAlarmShot;
        bool protectingKeep, previousProtection;
        readonly HashSet<int> noticedBodies = new();
        readonly HashSet<string> failures = new();
        readonly List<string> evidence = new();

        static Vector3 OpeningFlat(Vector3 d) { d.y = 0; return d; }

        void OpeningLateUpdate()
        {
            if (!openingInitialized)
            {
                openingInitialized = true;
                if (openingProof != null)
                {
                    proofDeadline = Time.realtimeSinceStartupAsDouble + (campaignOpening ? 1500 : 900);
                    GameEvents.Startled += CountOpeningEvent;
                    GameEvents.Banner += OpeningBanner;
                    Time.captureFramerate = 30;
                    if (!campaignOpening)
                    {
                        StopAllCoroutines();
                        StartCoroutine(OpenProofField());
                        if (filmOpening) StartCoroutine(FilmOpening());
                    }
                }
            }
            if (openingDone) return;
            if (openingProof != null && Time.realtimeSinceStartupAsDouble > proofDeadline)
            { CheckOpening(false, "proof timeout"); FinishOpeningProof(); return; }
            var b = Battle.I;
            var h = Hero.I;
            bool battle = b && h && GameState.Flow == FlowState.Battle;
            if (battle && b.WaitingForOpening)
            {
                if (!drivingOpening) { previousManual = Hero.Manual; drivingOpening = true; }
                h.autopilot = true;
                Hero.Manual = true;
                h.intent.Clear();
                bool seek = !standOpening && (openingProof == null || campaignOpening ||
                    ((openingProof == "sight" || openingProof == "march") && b.OpeningAge >= 6));
                if (seek) SeekWanderer(b, h);
            }
            else if (drivingOpening)
            {
                drivingOpening = false;
                Hero.Manual = previousManual;
                if (h) h.intent.Clear();
            }
            if (openingProof == null) return;
            if (!campaignOpening && GameState.Flow == FlowState.LevelUp) { Pick(); return; }
            if (!battle) return;
            if (!observed)
            {
                observed = b;
                Battle.Finished += OpeningResult;
                if (openingProof == "keep")
                {
                    previousProtection = Hero.ClipInvulnerable;
                    protectingKeep = Hero.ClipInvulnerable = true;
                    RecordOpening("Keep observer protected through first bearer; encounter runs on its normal clock");
                }
                CheckOpening(!b.arena, "expected a Hold, March or Keep");
                if (!campaignOpening)
                {
                    CheckOpening(SceneManager.GetActiveScene().name == ExpectedOpeningField(), "requested scene loaded");
                    CheckOpening(b.regent == (openingProof == "keep") && b.march == roadProof, "requested battle mode");
                }
                if (!b.regent) CheckOpeningPlacement(b);
            }
            if (b.regent) { ObserveKeep(b); return; }
            if (b.WaitingForOpening)
            {
                maxClock = Mathf.Max(maxClock, b.time);
                maxDamage = Mathf.Max(maxDamage, h.damageTaken);
                maxMovement = Mathf.Max(maxMovement, OpeningFlat(h.transform.position - b.heroStart).magnitude);
                maxOthers = Mathf.Max(maxOthers, Enemy.All.Count(e => e && e.Alive && e.state != Enemy.State.Wander));
                maxPursuers = Mathf.Max(maxPursuers, b.PursuersAlive);
                CheckOpening(!GameState.BattleWoke, "BattleWoke stayed false before wake");
                QuietOpeningShots(b);
                if ((openingProof == "hit" || openingProof == "marchhit") && b.OpeningAge >= 6)
                {
                    var target = b.march ? NearestOpening(h) : ArrangeAlarmChain(b);
                    if (target) target.Hurt(1, h.transform.position, false, 0, false, "opening proof");
                    else { CheckOpening(false, "no legal hit target"); FinishOpeningProof(); }
                }
                return;
            }
            CheckOpening(GameState.BattleWoke, "BattleWoke true after wake");
            if (campaignOpening) return;
            float after = b.OpeningAge - b.WakeAge;
            if (filmOpening) { h.autopilot = true; Drive(h); }
            if (openingProof == "march")
            {
                h.autopilot = true;
                Hero.Manual = true;
                h.intent.Clear();
                if (after > 1 && roadGroups.Count < 2) SeekWanderer(b, h);
            }
            AwakeOpeningShots(b, after);
            bool completedRoad = openingProof != "march" || starts == 8 && after > roadGroups.Values.Max(g => g.at) - firstAt + .55f;
            if (filmOpening ? filmFrames >= 1200 : completedRoad && after >= (b.march ? 4f : 5.2f))
            {
                CheckOpeningOutcome(b);
                FinishOpeningProof();
            }
        }

        static Enemy NearestOpening(Hero h)
        {
            Enemy nearest = null;
            float best = float.PositiveInfinity;
            foreach (var e in Enemy.All)
            {
                if (!e || e.state != Enemy.State.Wander) continue;
                float d = OpeningFlat(e.Pos - h.transform.position).sqrMagnitude;
                if (d < best) { nearest = e; best = d; }
            }
            return nearest;
        }

        static void SeekWanderer(Battle b, Hero h)
        {
            var target = NearestOpening(h);
            if (!target) return;
            var start = h.transform.position;
            var p = target.Pos;
            if (b.nav != null && !b.nav.Clear(start, p))
            {
                b.nav.TickFlow(start);
                for (int n = 0; n < 100 && b.nav.Flow(p, out var heading); n++)
                {
                    p += heading;
                    if (b.nav.Clear(start, p)) break;
                }
            }
            h.intent.move = h.intent.aim = OpeningFlat(p - start).normalized;
        }

        string ExpectedOpeningField() => Arg("-openingfield") ?? (openingProof == "keep" ? "Battle_PaleKeep" :
            roadProof ? "Battle_Cinderwick" : "Battle_ColdHarrow");

        IEnumerator OpenProofField()
        {
            while (!GM.I || !GM.I.QuickReady) yield return null;
            if (filmOpening || roadProof || openingProof == "hit" || openingProof == "keep")
                GM.I.rig.SetZoom(0f, true); // real third-person rig; SetZoom does not write the player's preference
            string province = openingProof == "keep" ? "pale_keep" : "cold_harrow";
            string mode = openingProof == "keep" ? "Boss" : roadProof ? "March" : "Hold";
            if (filmOpening) Directory.CreateDirectory(Path.Combine(dir, "film"));
            GM.I.QuickPlay(province, ExpectedOpeningField(), mode, Arg("-openingfaction"), ArgInt("-startcorner", -1), 0, Seed, 1);
        }

        void CheckOpeningPlacement(Battle b)
        {
            var all = Enemy.All.Where(e => e && e.Alive).ToArray();
            var bodies = all.Where(e => e.state == Enemy.State.Wander).ToArray();
            int perGroup = b.march ? 4 : 3;
            CheckOpening(bodies.Length == 2 * perGroup && all.Length == bodies.Length, "initial live roster");
            if (bodies.Length == 0) return;
            var distances = bodies.Select(e => OpeningFlat(e.Pos - b.heroStart).magnitude).ToArray();
            var a = OpeningFlat(b.OpeningHomes[0] - b.heroStart);
            var c = OpeningFlat(b.OpeningHomes[1] - b.heroStart);
            float gap = (a - c).magnitude;
            var side = Hero.I.transform.right;
            bool split = Vector3.Dot(a, side) * Vector3.Dot(c, side) < 0;
            int group0 = bodies.Count(e => e.openingGroup == 0), group1 = bodies.Count(e => e.openingGroup == 1);
            CheckOpening(group0 == perGroup && group1 == perGroup, "opening group counts");
            CheckOpening(bodies.All(e => (b.nav == null || b.nav.IsWalk(e.Pos)) && (b.march || e.kind.id == b.kHorde.id)), "walkable faction bodies");
            if (!b.march) CheckOpening(distances.Min() >= 25 && distances.Max() <= 35 && gap >= 20 && split, "Hold distances and flanks");
            RecordOpening($"placement scene {SceneManager.GetActiveScene().name} seed {Seed} wanderers {bodies.Length} other {all.Length - bodies.Length} groups {group0}/{group1} range {distances.Min():F2}-{distances.Max():F2} homes {a.magnitude:F2}/{c.magnitude:F2} separation {gap:F2} split {split} kind {bodies[0].kind.id}");
        }

        // A three-body chain fits inside the normal six-metre home radius. The isolated hit proof
        // fixes the three positions for one pause so the third body can only hear the second.
        Enemy ArrangeAlarmChain(Battle b)
        {
            var trio = Enemy.All.Where(e => e && e.state == Enemy.State.Wander && e.openingGroup == 0).ToArray();
            if (trio.Length != 3 || b.nav == null) return null;
            var centre = b.OpeningHomes[0];
            for (int degrees = 0; degrees < 180; degrees += 5)
            {
                var span = Quaternion.Euler(0, degrees, 0) * Vector3.right * 5.7f;
                var p = new[] { centre - span, centre, centre + span };
                if (p.Any(v => !b.nav.IsWalk(v) || !b.nav.Clear(centre, v))) continue;
                for (int i = 0; i < trio.Length; i++)
                {
                    p[i].y = b.nav.Height(p[i], centre.y);
                    trio[i].transform.position = p[i]; trio[i].groundY = p[i].y;
                    trio[i].pauseUntil = b.OpeningAge + 2;
                    trio[i].anim.Move(0);
                }
                RecordOpening("hit fixture link distances 5.70, 5.70 m, endpoints 11.40 m");
                alarmActors = trio;
                return trio[0];
            }
            return null;
        }

        internal void OpeningNoticed(Enemy e, string cause, float age)
        {
            if (openingProof == null) return;
            starts++;
            CheckOpening(noticedBodies.Add(e.serial), "one startle per body");
            if (firstAt < 0)
            {
                firstAt = age; firstBody = e;
                if (Battle.I.WakeCause == "hit" || Battle.I.WakeCause == "sight")
                    CheckOpening(Battle.I.time == 0 && GameState.BattleWoke, "first startle at battle clock zero");
            }
            var toward = OpeningFlat(Hero.I.transform.position - e.Pos);
            bool left = Vector3.Dot(e.startleFacing * Vector3.right, toward) < 0;
            string expected = Battle.LookPrefix + (left ? "L_Scared_Masc" : "R_Scared_Masc");
            CheckOpening(e.anim.CurrentName == expected && Mathf.Abs(e.clipFrom - (left ? 4 : 2) / 30f) < .001f, "approved side and start frame");
            if (cause == "sight") CheckOpening(Battle.I.march ? toward.magnitude <= 14.001f : Battle.OpeningSees(toward, e.startleFacing * Vector3.forward), "notice distance and cone");
            if (Battle.I.march && !roadGroups.ContainsKey(e.openingGroup)) roadGroups[e.openingGroup] = (age, cause);
            if (cause == "alarm")
            {
                alarmLinks++;
                if (openingProof == "hit" && e.openingGroup == 0) { chainLinks++; chainEnd = age; }
                float delay = age - e.alarmSent;
                CheckOpening(delay >= .499f && delay <= .55f && e.alarmRange <= 10f, "alarm within 10 m after half a second");
                RecordOpening($"alarm {e.alarmSource}->{e.serial} sent {e.alarmSent:F3} received {age:F3} delay {delay:F3} range {e.alarmRange:F2} m");
            }
            if (cause == "leftover")
            {
                leftovers++;
                float delay = age - Battle.I.WakeAge;
                CheckOpening(delay >= 1.499f && delay <= 3.05f, "leftover delay");
                RecordOpening($"leftover {e.serial} after wake {delay:F3}");
            }
        }

        internal void OpeningChased(Enemy e, float elapsed)
        {
            if (openingProof == null) return;
            chases++;
            CheckOpening(Mathf.Abs(elapsed - .5f) <= .051f && Mathf.Abs(e.anim.Time - e.clipFrom - .5f) < .002f, "startle duration and final clip frame");
        }

        void CountOpeningEvent(Vector3 _) => startleEvents++;

        void OpeningBanner(string title, string subtitle)
        {
            if (openingProof != "finish" || title != "THE FIELD IS YOURS" || !observed) return;
            holdEndedAt = observed.OpeningAge - observed.WakeAge;
            RecordOpening($"Hold won at wake + {holdEndedAt:F3}, battle clock {observed.time:F3}");
        }

        void OpeningResult(RunResult result)
        {
            if (!observed || openingDone) return;
            if (!campaignOpening)
            {
                CheckOpening(false, $"battle ended before {openingProof} observation at {result.time:F3}s, won {result.won}");
                FinishOpeningProof();
                return;
            }
            int picks = result.level - observed.entryLevel;
            RecordOpening($"battle 1 won {result.won} picks {picks} entry {observed.entryLevel} final {result.level} table {Progression.Picks(0)} result clock {result.time:F3}");
            CheckOpening(result.won && observed.taken == 0 && !observed.march && !observed.arena && observed.WakeCause == "sight", "battle one Hold victory by seeking");
            if (openingProof == "finish") CheckOpening(Mathf.Abs(holdEndedAt - 360f) <= 1 && Mathf.Abs(result.time - 360f) <= 1, "Hold ends at wake plus 360 seconds");
            if (openingProof == "picks") CheckOpening(Progression.Picks(0) == 12 && Mathf.Abs(picks - 12) <= 1, "battle one 12 plus or minus one picks");
            CheckOpeningOutcome(observed);
            FinishOpeningProof();
        }

        void ObserveKeep(Battle b)
        {
            int bearers = Enemy.All.Count(e => e && e.Alive && e.kind.id == "oathbearer");
            if (b.time >= 5 && !attemptedShots.Contains("keep_005"))
            {
                StillOpening("keep_005", new[] { b.Regent }, hero: true);
                RecordOpening($"Pale Keep {b.time:F3}s bearers {bearers} banners {GameState.RegentBanners}");
                CheckOpening(bearers == 0 && GameState.RegentBanners == 3 && GameState.BattleWoke && !b.WaitingForOpening, "Keep opening at five seconds");
            }
            const float expectedBearerAt = 30f;
            if (b.time < expectedBearerAt) { CheckOpening(bearers == 0, "no premature bearer"); return; }
            RecordOpening($"Pale Keep {b.time:F3}s bearers {bearers} broken {b.bannersBroken}");
            CheckOpening(b.time <= expectedBearerAt + .05f && bearers == 1 && GameState.BearerAlive && b.bannersBroken == 0 && starts == 0 && proofShots.Contains("keep_005"), "original first bearer at 30 seconds");
            FinishOpeningProof();
        }

        void CheckOpeningOutcome(Battle b)
        {
            string cause = openingProof switch { "hit" or "marchhit" => "hit", "timer" or "numbers" => "timer", "forced" or "marchforced" => "forced", _ => "sight" };
            CheckOpening(b.WakeCause == cause, "expected wake by " + cause);
            CheckOpening(maxClock == 0 && maxDamage == 0 && maxOthers == 0, "quiet clock, damage and other bodies");
            RecordOpening($"prewake max clock {maxClock:F3} other enemies {maxOthers} hero damage {maxDamage} travel {maxMovement:F2} pursuers {maxPursuers}");
            if (cause == "timer" || cause == "forced")
                CheckOpening(maxMovement < .15f && Mathf.Abs(b.WakeAge - (OpeningForceAt ?? 30)) <= .2f, "standing wake time");
            else CheckOpening(Mathf.Abs(firstAt - b.WakeAge) <= .05f && (cause != "sight" || b.march || firstAt < 30), "first startle woke battle");
            if (b.march)
            {
                RecordOpening($"March first startle {firstAt:F3} pursuit wake {Battle.PursuitWokeAt:F3} alive before {maxPursuers} now {b.PursuersAlive}");
                CheckOpening(maxPursuers == 0 && b.PursuersAlive > 0 && Mathf.Abs(b.pursuitWake - firstAt) <= .2f && starts >= 4, "first group and pursuit timing");
                foreach (var group in roadGroups) RecordOpening($"road group {group.Key} first notice by {group.Value.cause} at {group.Value.at:F3}");
                CheckOpening(alarmLinks == 3 * roadGroups.Count, "three measured half-second alarm links per triggered road group");
                if (openingProof == "march") CheckOpening(starts == 8 && roadGroups.Count == 2 && roadGroups.Values.All(g => g.cause == "sight"), "both groups woke independently on approach");
                if (openingProof == "marchhit" || openingProof == "marchforced") CheckOpening(starts == 4 && roadGroups.Count == 1 && roadGroups.Values.First().cause == cause, "only the triggered group woke");
            }
            else
            {
                CheckOpening(b.FirstGraveAge >= b.WakeAge && b.FirstGraveAge - b.WakeAge <= 1, "first grave within one second");
                CheckOpening(starts == 6, "all six wanderers startled");
            }
            CheckOpening(chases > 0 && startleEvents == starts, "chases and Startled event per body");
            if (openingProof == "hit") CheckOpening(chainLinks == 2 && Mathf.Abs(chainEnd - firstAt - 1) <= .1f && leftovers > 0 && chases == 6, "two alarm hops and remaining group");
            RecordOpening($"wake {b.WakeCause} {b.WakeAge:F3} startles {starts} events {startleEvents} chases {chases} alarm links {alarmLinks} leftovers {leftovers} first grave {b.FirstGraveAge:F3}");
            if (filmOpening) CheckOpening(filmFrames == 1200, "40 seconds at 30 fps");
            string[] required = openingProof switch {
                "sight" => new[] { "field_005", "wander_pause", "startle", "field_wake_plus_5" },
                "hit" => new[] { "alarm_0", "alarm_1", "alarm_2" },
                "march" => new[] { "march_idle", "march_waking" }, _ => Array.Empty<string>() };
            foreach (var shot in required) CheckOpening(proofShots.Contains(shot), "shot " + shot);
        }

        static Enemy[] OpeningGroup(int group) => Enemy.All.Where(e => e && e.Alive && e.openingGroup == group).OrderBy(e => e.serial).ToArray();

        void QuietOpeningShots(Battle b)
        {
            if (openingProof == "sight")
            {
                if (!attemptedShots.Contains("wander_pause"))
                {
                    var e = Enemy.All.FirstOrDefault(x => x && x.state == Enemy.State.Wander && x.pauseUntil > b.OpeningAge &&
                        x.anim.CurrentName.StartsWith(Battle.LookPrefix, StringComparison.Ordinal) && x.anim.Length > 0 &&
                        x.anim.Time >= .4f * x.anim.Length && x.anim.Time <= .65f * x.anim.Length);
                    if (e)
                    {
                        RecordOpening($"pause {e.serial} clip {e.anim.CurrentName} phase {e.anim.Time / e.anim.Length:F3}");
                        StillOpening("wander_pause", new[] { e });
                    }
                }
                if (b.OpeningAge >= 5 && !attemptedShots.Contains("field_005"))
                {
                    var actors = OpeningGroup(0).Concat(OpeningGroup(1)).ToArray();
                    CheckOpening(actors.Length == 6 && actors.All(e => e.state == Enemy.State.Wander), "both trios wandering at five seconds");
                    StillOpening("field_005", actors, hero: true);
                }
            }
            if (openingProof == "march" && b.OpeningAge >= 2 && !attemptedShots.Contains("march_idle"))
            {
                var group = OpeningGroup(0);
                CheckOpening(group.Length == 4 && group.All(e => e.state == Enemy.State.Wander && e.anim.CurrentName.StartsWith(Battle.LookPrefix, StringComparison.Ordinal)), "idle March looks");
                StillOpening("march_idle", group);
            }
        }

        void AwakeOpeningShots(Battle b, float after)
        {
            if (openingProof == "sight" && firstBody && after >= .2f && !attemptedShots.Contains("startle"))
            {
                var towardHero = OpeningFlat(Hero.I.transform.position - firstBody.Pos);
                float angle = Vector3.Angle(OpeningFlat(firstBody.transform.forward), towardHero);
                CheckOpening(firstBody.state == Enemy.State.Startle && angle < 5f, "startle pose faces hero");
                RecordOpening($"startle facing error {angle:F2} degrees");
                StillOpening("startle", new[] { firstBody });
            }
            if (openingProof == "sight" && after >= 5 && !attemptedShots.Contains("field_wake_plus_5"))
            {
                var nearest = Enemy.All.Where(e => e && e.Alive && !e.hidden && !e.inTell && e.state != Enemy.State.Rising)
                    .OrderBy(e => Mathf.Abs(OpeningFlat(e.Pos - Hero.I.transform.position).magnitude - 3f)).FirstOrDefault();
                StillOpening("field_wake_plus_5", new[] { nearest }, hero: true);
            }
            if (openingProof == "march" && after >= .20f && !attemptedShots.Contains("march_waking") && firstBody)
            {
                var group = OpeningGroup(firstBody.openingGroup);
                CheckOpening(group.Length == 4 && group.Count(e => e.state == Enemy.State.Startle) == 1 &&
                    group.Count(e => e.state == Enemy.State.Wander) == 3, "March first startle before neighbours receive alarm");
                StillOpening("march_waking", group);
            }
            if (openingProof != "hit") return;
            for (int i = 0; i < 3; i++)
            {
                string label = "alarm_" + i;
                if (attemptedShots.Contains(label) || after < i * .5f + .19f) continue;
                CheckOpening(i == 0 || Mathf.Abs((b.OpeningAge - previousAlarmShot) - .5f) < .035f, "alarm stills half a second apart");
                previousAlarmShot = b.OpeningAge;
                CheckOpening(alarmActors != null && alarmActors.Length == 3 && alarmActors[i].state == Enemy.State.Startle &&
                    alarmActors.Take(i).All(e => e.state == Enemy.State.Chase) &&
                    alarmActors.Skip(i + 1).All(e => e.state == Enemy.State.Wander), "visible relay states at " + label);
                StillOpening(label, alarmActors);
            }
        }

        // Sample the posed skins once. Importer bounds can include an entire animation or
        // an invisible fallback rig and would overstate the on-screen height of a soldier.
        sealed class StillSubject
        {
            public Transform root;
            public string id, state, clip;
            public SkinnedMeshRenderer[] skins;
            public Bounds body;
            public Vector3 head, chest;
            public Vector3[] corners = new Vector3[8];

            public static StillSubject Measure(Transform root, string id, string state, string clip)
            {
                var subject = new StillSubject { root = root, id = id, state = state, clip = clip };
                subject.skins = root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled &&
                    !r.forceRenderingOff && r.sharedMesh && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).ToArray();
                var mesh = new Mesh();
                var vertices = new List<Vector3>();
                bool haveBounds = false;
                try
                {
                    foreach (var skin in subject.skins)
                    {
                        skin.BakeMesh(mesh, false);
                        mesh.GetVertices(vertices);
                        var matrix = skin.localToWorldMatrix;
                        foreach (var v in vertices)
                        {
                            var p = matrix.MultiplyPoint3x4(v);
                            if (haveBounds) subject.body.Encapsulate(p);
                            else { subject.body = new Bounds(p, Vector3.zero); haveBounds = true; }
                        }
                    }
                }
                finally { Destroy(mesh); }
                if (!haveBounds || subject.body.size.y <= .1f) throw new InvalidOperationException(id + " has no visible posed body");
                var bounds = subject.body;
                for (int i = 0; i < 8; i++) subject.corners[i] = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                // The fitted Regent can have a second visual rig, so select landmarks inside the active skin.
                foreach (var animator in root.GetComponentsInChildren<Animator>())
                {
                    if (!animator.isHuman) continue;
                    var head = animator.GetBoneTransform(HumanBodyBones.Head);
                    var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest)
                        ?? animator.GetBoneTransform(HumanBodyBones.Spine);
                    if (!head || !chest || !bounds.Contains(chest.position) || !bounds.Contains(head.position)) continue;
                    subject.head = head.position + Vector3.up * (bounds.size.y * .035f);
                    subject.chest = chest.position;
                    return subject;
                }
                // A non-humanoid body still has to show actual pixels at both of these anatomical heights.
                subject.head = bounds.center + Vector3.up * (bounds.size.y * .38f);
                subject.chest = bounds.center + Vector3.up * (bounds.size.y * .17f);
                return subject;
            }

            public bool Project(Camera cam, out Rect rect)
            {
                Vector2 low = Vector2.one, high = Vector2.zero;
                foreach (var p in corners)
                {
                    Vector3 v = cam.WorldToViewportPoint(p);
                    if (v.z <= cam.nearClipPlane || v.x < .1f || v.x > .9f || v.y < .1f || v.y > .9f)
                    { rect = default; return false; }
                    low = Vector2.Min(low, v); high = Vector2.Max(high, v);
                }
                rect = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
                return true;
            }

            public bool ClearRay(Vector3 eye, Vector3 target)
            {
                var line = target - eye;
                foreach (var hit in Physics.RaycastAll(eye, line.normalized, line.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.transform.IsChildOf(root)) continue;
                    // The field's invisible B_* movement boundaries have no rendered surface.
                    if (hit.collider.name.StartsWith("B_", StringComparison.Ordinal))
                    {
                        var r = hit.collider.GetComponent<Renderer>();
                        if (!r || !r.enabled) continue;
                    }
                    return false;
                }
                return true;
            }
        }

        readonly struct StillView
        {
            public readonly Vector3 position;
            public readonly Quaternion rotation;
            public readonly float score;
            public StillView(Vector3 p, Quaternion r, float score) { position = p; rotation = r; this.score = score; }
        }

        readonly Dictionary<string, StillView> sequenceView = new();

        // For a fixed pitch and yaw the frustum gives four linear inequalities per corner.
        // Solve for the closest framing distance, then retreat and rise along the same pitch.
        // Lateral alternatives let a real gate or tree block one approach without losing the shot.
        static List<StillView> StillViews(Camera cam, StillSubject[] actors, float minHeight, float yaw, bool portrait)
        {
            var views = new List<StillView>();
            Vector3 centre = Vector3.zero;
            float baseY = 0;
            foreach (var actor in actors) { centre += actor.body.center; baseY += actor.body.min.y; }
            centre /= actors.Length;
            baseY = baseY / actors.Length + cam.transform.position.y - Hero.I.transform.position.y;
            float pitch = Mathf.DeltaAngle(0, cam.transform.eulerAngles.x);
            float v = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), h = v * cam.aspect;
            const float fit = .73f; // slightly inside the required middle 80%
            for (int i = 0; i < 72; i++)
            {
                float turn = ((i + 1) / 2) * 5f * (i % 2 == 1 ? -1 : 1);
                Quaternion rot = Quaternion.Euler(pitch, yaw + turn, 0);
                Vector3 forward = rot * Vector3.forward, right = rot * Vector3.right, up = rot * Vector3.up;
                float xl = float.NegativeInfinity, yl = xl, xr = float.PositiveInfinity, yr = xr, near = 0;
                foreach (var actor in actors)
                foreach (var corner in actor.corners)
                {
                    var d = corner - centre;
                    float z = Vector3.Dot(forward, d), x = Vector3.Dot(right, d), y = Vector3.Dot(up, d);
                    xl = Mathf.Max(xl, x - fit * h * z); xr = Mathf.Min(xr, x + fit * h * z);
                    yl = Mathf.Max(yl, y - fit * v * z); yr = Mathf.Min(yr, y + fit * v * z);
                    near = Mathf.Max(near, cam.nearClipPlane + .2f - z);
                }
                Vector3 pivot = centre + right * ((xl + xr) * .5f) + up * ((yl + yr) * .5f);
                float tight = Mathf.Max(near, Mathf.Max((xl - xr) / (2 * fit * h), (yl - yr) / (2 * fit * v)));
                float eyeDistance = -forward.y > .01f ? (baseY - pivot.y) / -forward.y : Vector3.Distance(cam.transform.position, Hero.I.transform.position);
                float start = Mathf.Max(tight, Mathf.Clamp(eyeDistance, 1f, 12f));
                for (float distance = start; distance <= 110; distance += Mathf.Max(.65f, distance * .105f))
                {
                    float smallest = float.PositiveInfinity;
                    foreach (var a in actors)
                    {
                        float depth = Mathf.Max(.1f, distance + Vector3.Dot(forward, a.body.center - pivot));
                        smallest = Mathf.Min(smallest, a.body.size.y / (2 * v * depth));
                    }
                    if (smallest < minHeight * .87f) break;
                    var p = pivot - forward * distance;
                    float fill = portrait ? .42f : .26f;
                    float score = Mathf.Min(smallest, fill) / fill - Mathf.Abs(turn) / (portrait ? 440f : 1600f);
                    float shift = Mathf.Max(.2f, distance * h * .8f - (xl - xr) * .5f);
                    float headroom = Mathf.Max(0, distance * v * .78f - (yl - yr) * .5f);
                    for (int side = -1; side <= 1; side++)
                    for (int lift = 0; lift <= 1; lift++)
                        views.Add(new StillView(p + right * (side * shift * .55f) + up * (lift * headroom * .55f),
                            rot, score - .035f * Mathf.Abs(side) - .04f * lift - distance * .0004f));
                }
            }
            views.Sort((a, b) => b.score.CompareTo(a.score));
            return views;
        }

        const int StillW = 1920, StillH = 1080;

        static void ReadStill(Camera cam, Texture2D pixels, RectInt area)
        {
            cam.Render();
            RenderTexture.active = cam.targetTexture;
            pixels.ReadPixels(new Rect(area.x, area.y, area.width, area.height), area.x, area.y, false);
        }

        // Some art has no physics collider. Compare the actual beauty frame with the same
        // camera render with just this body withheld. Other actors, walls and trees stay in both.
        static bool VisiblePixels(Camera cam, StillSubject actor, Rect box, Texture2D beauty, Texture2D without,
            float minimum, out float visibleHeight)
        {
            var modes = actor.skins.Select(s => s.shadowCastingMode).ToArray();
            int y0 = Mathf.FloorToInt(box.yMin * StillH), y1 = Mathf.CeilToInt(box.yMax * StillH);
            int x0 = Mathf.FloorToInt(box.xMin * StillW), x1 = Mathf.CeilToInt(box.xMax * StillW);
            try
            {
                for (int i = 0; i < modes.Length; i++)
                {
                    if (modes[i] == UnityEngine.Rendering.ShadowCastingMode.Off) actor.skins[i].forceRenderingOff = true;
                    else actor.skins[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
                ReadStill(cam, without, new RectInt(x0, y0, x1 - x0, y1 - y0));
            }
            finally
            {
                for (int i = 0; i < modes.Length; i++)
                { actor.skins[i].shadowCastingMode = modes[i]; actor.skins[i].forceRenderingOff = false; }
            }
            var on = beauty.GetRawTextureData<Color32>();
            var off = without.GetRawTextureData<Color32>();
            Vector2 head = cam.WorldToViewportPoint(actor.head), chest = cam.WorldToViewportPoint(actor.chest);
            Vector2 scale = new Vector2(StillW, StillH);
            head = Vector2.Scale(head, scale); chest = Vector2.Scale(chest, scale);
            float headRadius = Mathf.Max(3, box.height * StillH * .065f);
            float chestRadius = Mathf.Max(4, box.height * StillH * .09f);
            int low = StillH, high = -1, headPixels = 0, chestPixels = 0, total = 0;
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int at = y * StillW + x;
                var a = on[at]; var b = off[at];
                if (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) < 18) continue;
                low = Mathf.Min(low, y); high = Mathf.Max(high, y); total++;
                var pixel = new Vector2(x + .5f, y + .5f);
                if ((pixel - head).sqrMagnitude <= headRadius * headRadius) headPixels++;
                if ((pixel - chest).sqrMagnitude <= chestRadius * chestRadius) chestPixels++;
            }
            visibleHeight = Mathf.Max(0, high - low + 1) / (float)StillH;
            return visibleHeight >= minimum && total >= minimum * StillH &&
                headPixels >= Mathf.Max(3f, headRadius * headRadius * .22f) &&
                chestPixels >= Mathf.Max(4f, chestRadius * chestRadius * .22f);
        }

        void StillOpening(string label, Enemy[] enemies, bool hero = false)
        {
            if (!attemptedShots.Add(label)) return;
            var cam = GM.I.cam;
            var frame = cam.transform;
            var localPos = frame.localPosition; var localRot = frame.localRotation;
            var target = cam.targetTexture; var active = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(StillW, StillH, 24, RenderTextureFormat.ARGB32);
            var beauty = new Texture2D(StillW, StillH, TextureFormat.RGBA32, false);
            var without = new Texture2D(StillW, StillH, TextureFormat.RGBA32, false);
            try
            {
                if (!GM.I.rig || GM.I.rig.IsHigh) throw new InvalidOperationException("expected the low third-person battle camera");
                if (enemies == null || enemies.Length == 0 || enemies.Any(e => !e || !e.Alive))
                    throw new InvalidOperationException("required subject missing");
                var actors = enemies.Select(e => StillSubject.Measure(e.transform, e.serial.ToString(), e.state.ToString(), e.anim.CurrentName)).ToList();
                if (hero) actors.Add(StillSubject.Measure(Hero.I.transform, "hero", Hero.I.state.ToString(), "-"));
                RecordOpening(FormattableString.Invariant($"reference {label} battle eye {frame.position:F3} height {frame.position.y - Hero.I.transform.position.y:F2} pitch {frame.eulerAngles.x:F2} FOV {cam.fieldOfView:F2}"));
                bool portrait = label == "startle" || label == "wander_pause";
                float minimum = portrait ? .06f : .03f;
                string sequence = label.StartsWith("alarm_", StringComparison.Ordinal) ? "alarm" :
                    label.StartsWith("march_", StringComparison.Ordinal) ? "march" : label;
                float yaw = frame.eulerAngles.y;
                if (portrait) yaw = enemies[0].transform.eulerAngles.y + 160f; // face and shoulders in three-quarter view
                if (sequence == "alarm")
                    yaw = Quaternion.LookRotation(OpeningFlat(enemies[2].Pos - enemies[0].Pos)).eulerAngles.y + 90f;
                if (sequenceView.TryGetValue(sequence, out var previous)) yaw = previous.rotation.eulerAngles.y;
                cam.targetTexture = rt;
                var views = StillViews(cam, actors.ToArray(), minimum, yaw, portrait);
                // For comparison shots preserve the previous accepted composition if it still passes.
                if (sequenceView.ContainsKey(sequence))
                    views.Insert(0, new StillView(previous.position, Quaternion.Euler(frame.eulerAngles.x, yaw, 0), 0));
                else if (hero && label != "field_005") views.Insert(0, new StillView(frame.position, frame.rotation, 0));
                var boxes = new Rect[actors.Count];
                var heights = new float[actors.Count];
                int inFrame = 0, clear = 0;
                Physics.SyncTransforms();
                foreach (var view in views)
                {
                    if (Time.realtimeSinceStartupAsDouble >= proofDeadline)
                        throw new TimeoutException($"camera search timed out with {inFrame} framed poses and {clear} unobstructed poses");
                    frame.SetPositionAndRotation(view.position, view.rotation);
                    bool fits = true;
                    for (int i = 0; i < actors.Count && fits; i++)
                        fits = actors[i].Project(cam, out boxes[i]) && boxes[i].height >= minimum;
                    if (!fits) continue;
                    inFrame++;
                    if (actors.Any(a => !a.ClearRay(frame.position, a.head) || !a.ClearRay(frame.position, a.chest))) continue;
                    clear++;
                    ReadStill(cam, beauty, new RectInt(0, 0, StillW, StillH));
                    bool visible = true;
                    for (int i = 0; i < actors.Count && visible; i++)
                        visible = VisiblePixels(cam, actors[i], boxes[i], beauty, without, minimum, out heights[i]);
                    if (!visible) continue;
                    for (int i = 0; i < actors.Count; i++)
                    {
                        var a = actors[i]; var box = boxes[i];
                        RecordOpening(FormattableString.Invariant($"visible {label} {a.id} {a.state} box {box.xMin:F5} {box.yMin:F5} {box.xMax:F5} {box.yMax:F5} visibleHeight {heights[i]:F5} head clear chest clear clip {a.clip}"));
                    }
                    File.WriteAllBytes(Path.Combine(dir, label + ".png"), beauty.EncodeToPNG());
                    sequenceView[sequence] = view;
                    proofShots.Add(label);
                    float t = observed.regent ? observed.time : observed.OpeningAge;
                    RecordOpening(FormattableString.Invariant($"shot {label} age {t:F3} 1920x1080 subjects {actors.Count} eye {frame.position:F3} yaw {frame.eulerAngles.y:F2} pitch {frame.eulerAngles.x:F2} FOV {cam.fieldOfView:F2} framed {inFrame} rayClear {clear}"));
                    return;
                }
                throw new InvalidOperationException($"no verified view among {views.Count} poses; {inFrame} fit the frame, {clear} cleared both rays for every subject; last eye {frame.position:F3} rotation {frame.eulerAngles:F2}");
            }
            catch (Exception ex) { CheckOpening(false, $"still {label}: {ex.Message}"); }
            finally
            {
                frame.SetLocalPositionAndRotation(localPos, localRot);
                cam.targetTexture = target; RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt); Destroy(beauty); Destroy(without);
            }
        }

        IEnumerator FilmOpening()
        {
            var eof = new WaitForEndOfFrame();
            double previous = double.NegativeInfinity;
            while (filmFrames < 1200)
            {
                yield return eof;
                if (!Battle.I || !Hero.I || GameState.Flow != FlowState.Battle || Time.timeScale <= 0 || Time.timeAsDouble <= previous) continue;
                previous = Time.timeAsDouble;
                if (filmFrames == 0)
                {
                    RecordOpening($"film first battle frame {Battle.I.OpeningAge:F3}");
                    CheckOpening(Battle.I.OpeningAge < .1f, "film starts at battle entry");
                }
                var frame = ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    if (frame.width != 1920 || frame.height != 1080)
                    { CheckOpening(false, $"film resolution {frame.width}x{frame.height}"); FinishOpeningProof(); yield break; }
                    File.WriteAllBytes(Path.Combine(dir, "film", $"frame_{filmFrames:D5}.jpg"), frame.EncodeToJPG(88));
                }
                finally { Destroy(frame); }
                filmFrames++;
            }
            RecordOpening($"film {filmFrames} frames 30 fps 1920x1080 last battle age {Battle.I.OpeningAge:F3}");
            CheckOpening(Mathf.Abs(Battle.I.OpeningAge - 40f) < .2f, "film covers first 40 battle seconds");
        }

        void RecordOpening(string line) { evidence.Add(line); Debug.Log("[OpeningProof] " + line); }
        void CheckOpening(bool ok, string check)
        {
            if (!ok && failures.Add(check)) RecordOpening("FAIL " + check);
        }

        void OnDisable()
        {
            RestoreKeepObserver();
            GameEvents.Startled -= CountOpeningEvent;
            GameEvents.Banner -= OpeningBanner;
            Battle.Finished -= OpeningResult;
            if (drivingOpening) Hero.Manual = previousManual;
        }

        void FinishOpeningProof()
        {
            if (openingDone) return;
            openingDone = true;
            RestoreKeepObserver();
            foreach (string message in errors) CheckOpening(false, message);
            RecordOpening($"{(failures.Count == 0 ? "PASS" : "FAIL")} {openingProof} seed {Seed}");
            File.WriteAllLines(Path.Combine(dir, "opening-proof.txt"), evidence);
            if (!campaignOpening || failures.Count != 0) Application.Quit(failures.Count == 0 ? 0 : 1);
        }

        void RestoreKeepObserver()
        {
            if (!protectingKeep) return;
            Hero.ClipInvulnerable = previousProtection;
            protectingKeep = false;
        }
    }
}
