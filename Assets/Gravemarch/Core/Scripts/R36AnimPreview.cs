#if !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Gravemarch.Core
{
    // Player-only proof. AutoPilot opens the requested province. Once in battle this object owns
    // the camera and clock. Each exposure uses a fixed source time on the actual enemy graph.
    public sealed class R36AnimPreview : MonoBehaviour
    {
        static readonly WaitForEndOfFrame rendered = new();
        StreamWriter log;
        Camera cam;
        string dir;
        Vector3 ground, front, cameraBearing;
        R36AnimGrip grip;
        R36AnimFraming framing;
        int group, frames, errors;
        bool complete;
        HashSet<string> filter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (string.IsNullOrWhiteSpace(R36AnimSet.Argument("-animpreview"))) return;
            var go = new GameObject("R36 animation preview");
            DontDestroyOnLoad(go); go.AddComponent<R36AnimPreview>();
        }

        IEnumerator Start()
        {
            // Walk nested iterators here so an IO or sampling failure is logged and the
            // dispatcher gets an exit code instead of a player waiting forever.
            var stack = new Stack<IEnumerator>();
            stack.Push(Capture());
            while (stack.Count > 0)
            {
                object next = null;
                try
                {
                    var step = stack.Peek();
                    if (!step.MoveNext()) { stack.Pop(); continue; }
                    next = step.Current;
                    if (next is IEnumerator nested && !(next is CustomYieldInstruction)) { stack.Push(nested); continue; }
                }
                catch (Exception ex) { Debug.LogException(ex); log?.WriteLine("ERROR " + ex); errors++; break; }
                yield return next;
            }
            log?.WriteLine($"Finished {frames} frames, {errors} capture errors.");
            log?.Dispose(); complete = true; Application.Quit(errors == 0 ? 0 : 1);
        }

        void OnDestroy() { framing?.Dispose(); if (!complete) log?.Dispose(); }

        IEnumerator Capture()
        {
            dir = Path.GetFullPath(R36AnimSet.Argument("-animpreview"));
            Directory.CreateDirectory(dir);
            log = new StreamWriter(Path.Combine(dir, "preview_log.txt"), false) { AutoFlush = true };
            log.WriteLine("FRAME\tfile\tstate\tkey\tasset\tsource_seconds\tfallback\tgrip");
            var selected = R36AnimSet.Argument("-animpreviewkinds");
            if (!string.IsNullOrEmpty(selected)) filter = new HashSet<string>(selected.Split(','), StringComparer.OrdinalIgnoreCase);
            float deadline = Time.realtimeSinceStartup + 240f;
            while (GameState.Flow != FlowState.Battle || !Battle.I || !Hero.I || !Horde.I || !Camera.main && !(GM.I && GM.I.cam))
            {
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Battle, hero, horde or camera did not load.");
                yield return null;
            }
            yield return null; // allow Battle.Start and the spawn/prewarm work to complete
            var hero = Hero.I;
            cam = GM.I && GM.I.cam ? GM.I.cam : Camera.main;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-animpreviewwave") >= 0)
            {
                yield return Wave();
                yield break;
            }
            if (AutoPilot.I) { AutoPilot.I.StopAllCoroutines(); AutoPilot.I.enabled = false; }
            Battle.I.StopAllCoroutines(); Battle.I.enabled = false;
            Horde.I.enabled = false;
            if (CameraRig.I) CameraRig.I.enabled = false;
            Time.timeScale = 1;
            foreach (var e in Enemy.All) if (e) e.gameObject.SetActive(false);
            foreach (var canvas in FindObjectsByType<Canvas>()) canvas.enabled = false;
            ground = hero.transform.position;
            hero.gameObject.SetActive(false);
            ground = ClearSpot(ground);
            cam.orthographic = false; cam.fieldOfView = 38;
            log.WriteLine($"Battle {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}, old {R36AnimSet.Old}, ground {ground}.");
            yield return ChooseBackdrop();
            framing = new R36AnimFraming(cam);
            foreach (var kind in R36AnimRow.Roster())
            {
                string id = R36AnimRow.Find(kind).id;
                if (filter != null && !R36AnimSet.Selected(filter, kind, id)) continue;
                Directory.CreateDirectory(Path.Combine(dir, id)); group = 0;
                // The two brute silhouettes have different limbs. Include both in the same strip.
                int models = id == "cinder_brute" || id == "thrall" ? kind.models.Length : 1;
                for (int i = 0; i < models; i++)
                {
                    var fixedModel = kind.With(kind.id, kind.name, new[] { kind.models[i] }, kind.scale, kind.fallback);
                    var e = Horde.I.Spawn(fixedModel, ground, Quaternion.LookRotation(front), false, 1, 1);
                    if (!e) { log.WriteLine($"MISSING body {id} {kind.models[i]}"); errors++; continue; }
                    e.held = true;
                    log.WriteLine($"KIND\t{id}\t{kind.name}\t{e.model.key}\tscale {kind.scale}\told {e.moves.legacy}");
                    grip = new R36AnimGrip(e);
                    FrameCamera(e.Pos, Mathf.Max(.6f, e.model.height * e.scaleMul));
                    yield return null;
                    yield return Body(e);
                    grip = null;
                    // Return through the real pool, including Captain -> Banner-bearer and Lords.
                    Horde.I.Despawn(e);
                }
            }
            if (frames == 0) throw new InvalidOperationException("No requested kind produced a frame.");
        }

        // Capture the brief's real-wave A/B separately from the isolated stills. Keep the
        // normal director, collision, combat and autopilot running throughout the 20 seconds.
        IEnumerator Wave()
        {
            const int fps = 24, seconds = 20;
            const float at = 120f;
            const int seed = 36;
            UnityEngine.Random.InitState(seed);
            Hero.ClipInvulnerable = true;
            if (CameraRig.I) CameraRig.I.SetZoom(1f, true);
            float deadline = Time.realtimeSinceStartup + 600;
            while (Battle.I && Battle.I.time < at && GameState.Flow == FlowState.Battle)
            {
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Wave did not reach battle second 120.");
                yield return null;
            }
            if (!Battle.I || GameState.Flow != FlowState.Battle) throw new InvalidOperationException("Battle ended before the wave capture.");
            Time.timeScale = 1; Time.captureFramerate = fps;
            if (CameraRig.I) CameraRig.I.SetZoom(1f, true);
            string field = Battle.I.gameObject.scene.name;
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var name = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name;
                if (name.StartsWith("Battle_")) { field = name; break; }
            }
            log.WriteLine($"WAVE\t{field}\t{(R36AnimSet.Old ? "old" : "new")}\t{fps}\t{seconds}\tseed {seed}\tbattle {Battle.I.time:0.00}");
            for (int i = 0; i < seconds * fps; i++)
            {
                yield return rendered;
                if (!Battle.I || GameState.Flow != FlowState.Battle) throw new InvalidOperationException("Battle ended during wave capture.");
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                try { File.WriteAllBytes(Path.Combine(dir, $"wave_{i:0000}.jpg"), tex.EncodeToJPG(90)); }
                finally { Destroy(tex); }
                frames++;
                yield return null;
            }
            Time.captureFramerate = 0;
        }

        static Vector3 ClearSpot(Vector3 origin)
        {
            var nav = NavGrid.I;
            // Start on the hero's known walkable ground; prefer a flat patch with room on all sides.
            for (int ring = 0; ring < 4; ring++)
                for (int i = 0; i < 8; i++)
                {
                    var p = origin + Quaternion.Euler(0, 45 * i, 0) * Vector3.forward * (ring * 4);
                    if (nav != null && !nav.Snap(p, 2, out p)) continue;
                    p.y = Horde.GroundY(p, origin.y);
                    bool clear = true;
                    for (int j = 0; j < 8 && clear; j++)
                    {
                        Vector3 d = Quaternion.Euler(0, 45 * j, 0) * Vector3.forward;
                        var q = p + d * 4;
                        clear = (nav == null || nav.IsWalk(q)) && Mathf.Abs(Horde.GroundY(q, p.y) - p.y) < .35f &&
                            !Physics.SphereCast(p + Vector3.up, .3f, d, out _, 4, Horde.GroundMask, QueryTriggerInteraction.Ignore);
                    }
                    if (clear) return p;
                }
            return origin;
        }

        IEnumerator ChooseBackdrop()
        {
            float best = float.PositiveInfinity;
            Vector3 chosen = Vector3.zero;
            for (int i = 0; i < 8; i++)
            {
                cameraBearing = Quaternion.Euler(0, 45 * i, 0) * Vector3.forward;
                float score = 0;
                // Both a skeleton's and a boss's view must be clear. Score the actual rendered
                // background behind the silhouette, including emissive VFX missed by raycasts.
                foreach (float height in new[] { 1.75f, 3.5f })
                {
                    FrameCamera(ground, height);
                    var target = ground + Vector3.up * (.50f * height);
                    if (Physics.Linecast(target, cam.transform.position + cameraBearing * 1.2f,
                        Horde.GroundMask, QueryTriggerInteraction.Ignore)) score += 100;
                    yield return null;
                    yield return rendered;
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    try { score += BackdropScore(tex); }
                    finally { Destroy(tex); }
                }
                log.WriteLine($"BACKDROP\tyaw {i * 45}\tscore {score:F3}");
                if (score < best) { best = score; chosen = cameraBearing; }
            }
            cameraBearing = chosen;
            front = Quaternion.Euler(0, -34, 0) * cameraBearing;
            log.WriteLine($"STAGE\tcamera bearing {cameraBearing}\t3/4 front 34 degrees\tbackdrop score {best:F3}");
        }

        static float BackdropScore(Texture2D tex)
        {
            float cost = 0;
            for (int x = 0; x < 13; x++)
                for (int y = 0; y < 11; y++)
                {
                    var c = tex.GetPixelBilinear(.20f + .05f * x, .24f + .064f * y);
                    float light = .213f * c.r + .715f * c.g + .072f * c.b;
                    float teal = Mathf.Max(0, Mathf.Min(c.g, c.b) - c.r);
                    cost += Mathf.Abs(light - .24f) + 4 * teal + 5 * Mathf.Max(0, light - .58f);
                }
            return cost / 143;
        }

        void FrameCamera(Vector3 pos, float height, float aim = .50f)
        {
            float distance = height / (1.4f * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad));
            var look = pos + Vector3.up * (aim * height);
            var eye = pos + cameraBearing * distance + Vector3.up * (.64f * height);
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
        }

        void SaveExposure(Enemy e, bool death, string rel)
        {
            var original = e.Pos;
            string view = "";
            for (int spot = 0; spot <= 8; spot++)
            {
                if (spot > 0)
                {
                    var candidate = ground + Quaternion.Euler(0, (spot-1)*45, 0)*cameraBearing*(spot <= 4 ? 4 : 7);
                    var nav = NavGrid.I;
                    if (nav != null && !nav.Snap(candidate, 2, out candidate)) continue;
                    candidate.y = Horde.GroundY(candidate, ground.y);
                    if (Mathf.Abs(candidate.y-ground.y) > .5f) continue;
                    e.transform.position = candidate;
                }
                Physics.SyncTransforms();
                if (!framing.Frame(e, death, cameraBearing, out view)) continue;
                framing.Save(Path.Combine(dir,rel));
                if (spot > 0) ground = e.Pos;
                log.WriteLine($"VIEW\t{rel}\t{view}\tstage {e.Pos}");
                return;
            }
            e.transform.position = original;
            throw new InvalidOperationException($"{rel}: {view}");
        }

        IEnumerator Body(Enemy e)
        {
            var set = e.moves;
            foreach (var s in set.slots)
            {
                log.WriteLine($"SLOT\t{set.id}\t{s.state}\t{s.primary}\t{s.key}\t{s.note}");
                if (s.state == "rise") continue;
                if (s.state == "run" && set.noRun) { log.WriteLine($"{set.id}: does not run (fast gait {s.key})."); continue; }
                if (s.key == null) continue;
                if (s.state == "stand" && set.kneel == "b_draw" || s.state == "prepare" && set.id == "ranger" && set.kneel == "b_draw") continue;
                yield return Sequence(e, s);
            }
            if (set.id == "regent" && !set.legacy)
                for (int i = 1; i <= 6; i++)
                {
                    string candidate = $"r36_combat_death{i:00}";
                    if (!Library.AnimClip(candidate)) { log.WriteLine("MISSING preview death " + candidate); continue; }
                    yield return Sequence(e, new R36AnimSet.Slot { state = "death_candidate", primary = candidate, key = candidate, note = "preview only" });
                }
        }

        IEnumerator Sequence(Enemy e, R36AnimSet.Slot s)
        {
            var set = e.moves;
            int seq = ++group;
            int gait = s.state == "idle" ? 0 : s.state == "walk" ? 1 : s.state == "run" ? 2 : -1;
            var c = Library.Clip(s.key);
            if (c == null || !c.clip) { log.WriteLine("MISSING " + s.key); errors++; yield break; }
            bool death = s.state.StartsWith("death"), hit = s.state == "hit" || s.state == "stagger";
            bool attack = s.tell > 0;
            bool prepared = set.prep != null && (s.state == "kneel_draw" && s.key != "b_draw" || set.id == "hurler" && s.state == "attack");
            float contact = R36AnimSet.Contact(c);
            float prep = prepared ? s.tell * R36AnimSet.PreparationPart : 0;
            float offset = 0, rate = 1;
            if (attack) R36AnimSet.Windup(contact, s.tell - prep, out offset, out rate);
            if (gait >= 0)
            {
                float metres = gait == 0 ? 0 : gait == 1 ? Mathf.Min(e.kind.speed, set.walkNatural) : e.kind.speed;
                e.anim.Move(metres);
                log.WriteLine($"GAIT\t{set.id}\t{s.state}\t{s.key}\t{metres:0.00} m/s\t{e.anim.GaitPlaybackRate(gait):0.00}x\tcycle {c.clip.length / e.anim.GaitPlaybackRate(gait):0.000}s");
            }
            if (e.grip2) e.grip2.Hold(gait == 0 || attack && s.state != "cast");
            int count = attack || death || gait > 0 || s.state == "release" || s.state == "kneel_release" ? 3 : hit ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                var actual = c;
                float last = Mathf.Max(0, c.clip.length - .001f);
                float t = c.clip.length * (gait > 0 ? (.11f + i / 3f) : .37f);
                string label = s.state;
                if (death) { t = last * (i == 0 ? .03f : i == 1 ? .5f : 1); label += i == 0 ? " start" : i == 1 ? " middle" : " held"; }
                else if (hit) t = last * (i == 0 ? .20f : .65f);
                else if (attack)
                {
                    if (i == 0 && prepared) { actual = Library.Clip(set.prep); t = actual.clip.length * .72f; }
                    else t = i == 0 ? Mathf.Lerp(offset, contact, .57f) : i == 1 ? contact : Mathf.Lerp(contact, last, .55f);
                    label += i == 0 ? " wind-up" : i == 1 ? " contact" : " follow-through";
                }
                else if (count == 3 && gait < 0) t = last * (.08f + .42f * i);
                if (set.glide) e.GlidePose(gait == 1 ? .7f + i * Mathf.PI * 2 / 3 : 0);
                var played = e.anim.SampleEnemyPose(gait, actual.clip, Mathf.Clamp(t, 0, actual.clip.length - .0001f));
                if (played != actual.clip) throw new InvalidOperationException($"Expected {actual.key}, sampled {played?.name}");
                yield return null; // allow skinning, LateUpdate grips and camera culling at this exact pose
                yield return rendered;
                string rel = $"{set.id}/{seq:00}_{s.state}_{i + 1}.png";
                SaveExposure(e, death, rel);
                log.WriteLine($"FRAME\t{rel}\t{label}\t{actual.key}\t{played.name}\t{t.ToString("0.000", CultureInfo.InvariantCulture)}\t{s.note}\t{grip.Measure()}");
                frames++;
            }
        }

    }
}
#endif

