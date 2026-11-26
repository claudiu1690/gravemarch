using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 23: the enrage colour sheet and the pursuit / slash proofs, IN THE PLAYER. Run the player with
    ///   -clips <tmp> -clipprovince <id> -fxsheet <outdir> [-fxshot enrage|pursuit|slash] [-weapon <type>]
    /// Core's ClipCapture walks the game into the battle (title, hero, map); this component then takes over (stops ClipCapture),
    /// stages enemies and effects round the hero and takes screenshots with the game's own camera at the war-table zoom and
    /// in third person. The conquest map is captured on the way (map.png), for the colour tile next to the Pale Court line.
    public class GMFxSheet : MonoBehaviour
    {
        static string Arg(string n) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            if (Arg("-fxsheet") == null) return;
            var go = new GameObject("[GMFxSheet]"); DontDestroyOnLoad(go); go.AddComponent<GMFxSheet>();
        }

        string dir; string shot;

        IEnumerator Start()
        {
            dir = Path.GetFullPath(Arg("-fxsheet")); Directory.CreateDirectory(dir);
            shot = Arg("-fxshot") ?? "enrage";
            float end = Time.realtimeSinceStartup + 90f;
            while (GameState.Flow != FlowState.ConquestMap && Time.realtimeSinceStartup < end) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "map.png"));
            while (GameState.Flow != FlowState.Battle && Time.realtimeSinceStartup < end) yield return null;
            yield return new WaitForSecondsRealtime(1.2f);
            // take over from ClipCapture
            foreach (var cc in FindObjectsByType<ClipCapture>(FindObjectsSortMode.None)) { cc.StopAllCoroutines(); Destroy(cc); }
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            if (shot != "regentduel")   // round 30b: the duel shot keeps the battle live (the real Regent, his director, his spells)
            {
                Battle.Quiet = true;
                foreach (var e in Enemy.All.ToList()) if (e && e.Alive) e.gameObject.SetActive(false);
            }
            yield return null;
            if (shot == "enrage") yield return Enrage();
            else if (shot == "pursuit") yield return Pursuit();
            else if (shot == "slash") yield return Slash();
            else if (shot == "followers") yield return Followers();
            else if (shot == "arena") yield return Arena();
            else if (shot == "regent") yield return Regent();
            else if (shot == "portal") yield return Portal();
            else if (shot == "regent30") yield return Regent30();
            else if (shot == "regentduel") yield return RegentDuel();
            else if (shot == "ground") yield return Ground();   // round 31: the lit ground, the gold altar, the gate
            File.WriteAllText(Path.Combine(dir, "done.txt"), "ok " + shot);
            Application.Quit();
        }

        Hero H => Hero.I;
        Vector3 fwd, side, hp;
        readonly List<(Enemy e, Vector3 p, Vector3 face)> pinned = new();

        void Stage()
        {
            var h = H; h.autopilot = true; Hero.Manual = true; h.intent.Clear();   // Core A r23: true, as ClipCapture does (with false, Hero.ReadPlayer cleared the scripted swings every frame, so no slash fired)
            hp = Battle.I.heroStart;
            fwd = Battle.I.centre - hp; fwd.y = 0; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            side = Vector3.Cross(Vector3.up, fwd);
            var cc = h.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            h.transform.SetPositionAndRotation(hp, Quaternion.LookRotation(fwd)); if (cc) cc.enabled = true;
        }

        Enemy Put(EnemyKind k, Vector3 p, string tag = null)
        {
            var e = Horde.I.Spawn(k, p, Quaternion.LookRotation(hp - p), false, 50f, 0f);
            if (!e) return null;
            e.cooldownUntil = float.MaxValue; e.specialAt = e.special2At = float.MaxValue;
            pinned.Add((e, e.Pos, hp - p));
            return e;
        }

        void LateUpdate()
        {
            foreach (var (e, p, f) in pinned) if (e && e.Alive) { e.transform.position = p; var ff = f; ff.y = 0; if (ff.sqrMagnitude > 0.01f) e.transform.rotation = Quaternion.LookRotation(ff); }
        }

        void Clear()
        {
            foreach (var (e, _, _) in pinned) if (e) { GMFxPursuit.Unmark(e); e.gameObject.SetActive(false); }
            pinned.Clear(); FxPool.StopAll();
        }

        IEnumerator Views(string name, System.Action beforeEach = null, float settle = 0.6f)
        {
            var rig = CameraRig.I;
            foreach (var (view, zoom) in new[] { ("high", 1f), ("third", 0f) })
            {
                if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); rig.SnapBehindTarget(); }
                beforeEach?.Invoke();
                yield return new WaitForSeconds(settle);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{name}_{view}.png"));
                yield return null; yield return null;
            }
        }

        static readonly (string name, Color c)[] Candidates = { ("A_teal", GMFxPursuit.Teal), ("B_magenta", GMFxPursuit.Magenta), ("C_sulphur", GMFxPursuit.Sulphur) };
        static EnemyKind Armoured => EnemyKind.Skeleton.With("skeleton", "Risen Soldier", new[] { "FantasySkeletons_04", "FantasySkeletons_03" }, 1f);

        // ------------------------------------------------------------------ the sheet: three colours, each beside the taken colours

        IEnumerator Enrage()
        {
            Stage();
            foreach (var (name, col) in Candidates)
            {
                // left to right, 4 to 7 m ahead: a grave tell, an enraged armoured skeleton, the red captain winding up, an enraged
                // Thrall, a rift; behind them a Frost field (left) and a Grave Circle (Hex, right)
                Vector3 At(float x, float z) => hp + side * x + fwd * z;
                var sk = Put(Armoured, At(-1.6f, 4.6f)); var th = Put(EnemyKind.CinderThrall, At(1.6f, 4.6f)); var cap = Put(EnemyKind.Captain, At(0f, 6.2f));
                GMFxPursuit.Enrage(sk, col); GMFxPursuit.Enrage(th, col);
                var sk2 = Put(Armoured, At(-3.2f, 7.5f)); GMFxPursuit.Mark(sk2, col);     // a pursuer before 6:00 (the faint wisp only)
                var th2 = Put(EnemyKind.CinderThrall, At(3.2f, 7.5f)); GMFxPursuit.Mark(th2, col);
                FxPool.Play("zone_frost", At(-4.2f, 4f), Quaternion.identity, 0.6f, 30f);
                FxPool.Play("zone_hex", At(4.2f, 4f), Quaternion.identity, 0.6f, 30f);
                yield return Views(name, () =>
                {
                    FxPool.Play("spawn_grave", At(-3.6f, 2.4f), Quaternion.Euler(0, 30, 0), 1f, 2.4f);
                    FxPool.Play("spawn_rift", At(3.6f, 2.4f), Quaternion.LookRotation(-fwd), 1f, 2.4f);
                    cap.TellGlow(1f);
                }, 0.62f);
                cap.TellGlow(-1f);
                Clear();
                yield return new WaitForSeconds(0.3f);
            }
        }

        // ------------------------------------------------------------------ pursuit: faint wisps (1:00), then enraged beside a red captain

        IEnumerator Pursuit()
        {
            Stage();
            bool cinder = Battle.I && Battle.I.faction != null && Battle.I.faction.Contains("Cinder");
            var horde = cinder ? EnemyKind.CinderThrall : EnemyKind.Skeleton;
            var capK = cinder ? EnemyKind.CinderCaptain : EnemyKind.Captain;
            Vector3 At(float x, float z) => hp + side * x + fwd * z;
            var list = new List<Enemy>();
            for (int i = 0; i < 9; i++) { var e = Put(horde, At(-3f + (i % 5) * 1.5f, 3.2f + (i / 5) * 1.6f + (i % 2) * 0.4f)); if (e) { GMFxPursuit.Mark(e); list.Add(e); } }
            yield return Views("pursuit_1min");
            foreach (var e in list) GMFxPursuit.Enrage(e);
            var cap = Put(capK, At(0.2f, 5.6f));
            yield return Views("pursuit_enraged_captain", () => cap.TellGlow(1f));
            Clear();
        }

        // ------------------------------------------------------------------ round 24: followers in a mixed crowd (note 4)

        IEnumerator Followers()
        {
            Stage();
            bool cinder = Battle.I && Battle.I.faction != null && Battle.I.faction.Contains("Cinder");
            var horde = cinder ? EnemyKind.CinderThrall : EnemyKind.Skeleton;
            var rnd = new System.Random(24); float R() => (float)rnd.NextDouble();
            Vector3 At(float x, float z) => hp + side * x + fwd * z;
            var log = new List<string>();
            for (int i = 0; i < 36; i++)
            {
                float x = -6f + R() * 12f, z = 1.5f + R() * 9f;
                var e = Put(horde, At(x, z)); if (!e) continue;
                bool follower = i % 3 == 0;   // one in three: followers, mixed through the road enemies
                if (follower) GMFxPursuit.Mark(e);
                log.Add($"{(follower ? "FOLLOWER" : "road")} at x {x:0.0} z {z:0.0}");
            }
            File.WriteAllLines(Path.Combine(dir, "followers_layout.txt"), log);
            yield return Views("followers_" + (cinder ? "cinder" : "pale"));
            // the same crowd at 6:00 (enraged), for the "weaker than enraged" comparison
            GMFxPursuit.EnrageAll();
            yield return Views("followers_enraged_" + (cinder ? "cinder" : "pale"));
            Clear();
        }

        // ------------------------------------------------------------------ round 26: the Arena's wave cue and the Wager marks

        IEnumerator Arena()
        {
            Stage();
            // four "stairs" 11 m out round the hero (the Keep Terrace is not built yet), each cue facing into the field
            var tops = new List<Vector3>();
            foreach (float a in new[] { 0f, 90f, 180f, 270f }) tops.Add(hp + Quaternion.Euler(0, a, 0) * fwd * 11f);
            // the marks as UI would place them: a row under the top-left HUD, one per active curse (here all five)
            var cv = new GameObject("[WagerMarksTest]").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50;
            for (int i = 0; i < GMFxArena.Ids.Length; i++)
            {
                var img = new GameObject("mark_" + GMFxArena.Ids[i]).AddComponent<UnityEngine.UI.Image>(); img.transform.SetParent(cv.transform, false);
                img.sprite = GMFxArena.Mark(GMFxArena.Ids[i]);
                var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(44, 44); rt.anchoredPosition = new Vector2(24 + i * 52, -24);
            }
            var rig = CameraRig.I;
            foreach (var (view, zoom) in new[] { ("high", 1f), ("third", 0f) })
            {
                if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); rig.SnapBehindTarget(); }
                yield return new WaitForSeconds(0.5f);
                foreach (var t in tops) GMFxArena.WaveCue(t, hp - t);
                int n = 0;
                for (float tt = 0f; tt < 1.8f; tt += 0.15f) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"arena_{view}_{n++:00}.png")); yield return new WaitForSeconds(0.15f); }
            }
            Destroy(cv.gameObject);
            Clear();
        }

        // ------------------------------------------------------------------ round 27: the Pale Regent's court

        IEnumerator Regent()
        {
            Stage();
            Vector3 At(float x, float z) => hp + side * x + fwd * z;
            var bearer = Put(EnemyKind.Captain, At(-3f, 5f)); var bearer2 = Put(EnemyKind.Captain, At(3f, 5f));
            var regent = Put(EnemyKind.Colossus, At(0f, 9f));
            var w1 = GMFxRegent.Ward(bearer); var w2 = GMFxRegent.Ward(bearer2); var wr = GMFxRegent.Ward(regent, true);
            var rig = CameraRig.I;
            foreach (var (view, zoom) in new[] { ("high", 1f), ("third", 0f) })
            {
                if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); rig.SnapBehindTarget(); }
                yield return new WaitForSeconds(0.8f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"regent_{view}_1_warded.png")); yield return null; yield return null;
                if (view == "high") { GMFxRegent.Unward(w1, bearer.Pos); w1 = null; } else { GMFxRegent.Unward(w2, bearer2.Pos); w2 = null; }
                for (int k = 0; k < 6; k++) { yield return new WaitForSeconds(0.1f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"regent_{view}_2_unward_{k}.png")); }
                yield return new WaitForSeconds(0.4f);
                GMFxRegent.Sweep(regent);
                for (int k = 0; k < 5; k++) { yield return new WaitForSeconds(0.08f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"regent_{view}_3_sweep_{k}.png")); }
                yield return new WaitForSeconds(0.5f);
                GMFxRegent.Lunge(regent, hp - regent.Pos);
                for (int k = 0; k < 5; k++) { yield return new WaitForSeconds(0.08f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"regent_{view}_4_lunge_{k}.png")); }
                yield return new WaitForSeconds(0.5f);
                GMFxRegent.Runes(hp + fwd * 2f);
                for (int k = 0; k < 10; k++) { yield return new WaitForSeconds(0.17f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"regent_{view}_5_runes_{k}.png")); }
                yield return new WaitForSeconds(0.6f);
            }
            if (wr) FxPool.Stop(wr, 0f);
            Clear();
        }

        // ------------------------------------------------------------------ round 30b: the real Regent's swings on the Pale Keep

        /// Run with -clipprovince pale_keep. Not staged: the battle's own Regent is called down for a duel (Battle's duel fields,
        /// set by reflection: owed now, and kept from ending), the hero fights on autopilot and is kept alive; every Sweep and
        /// Lunge the Regent makes is captured at its hit frame and 0.07 / 0.14 s after, first in third person, then from high.
        IEnumerator RegentDuel()
        {
            var b = Battle.I; var bt = typeof(Battle); const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var fReg = bt.GetField("regentE", F); var fOwed = bt.GetField("duelsOwed", F); var fStart = bt.GetField("duelStartAt", F); var fEnd = bt.GetField("duelEndAt", F); var fNext = bt.GetField("nextBearerAt", F);
            // ClipCapture runs the battle Quiet (no director), so the Regent was never set up: un-quiet it and begin him
            Battle.Quiet = false;
            if (fReg?.GetValue(b) == null) bt.GetMethod("BeginRegent", F)?.Invoke(b, null);
            Enemy regent = null;
            for (float w = 0f; w < 20f && !regent; w += 0.25f) { b = Battle.I; regent = b ? fReg?.GetValue(b) as Enemy : null; if (!regent) yield return new WaitForSeconds(0.25f); }
            Debug.Log($"[GMFxSheet] regentduel: regent {(regent ? regent.name : "NONE")} fields {fOwed != null} {fStart != null} {fEnd != null}");
            if (!regent || fOwed == null || fStart == null || fEnd == null) { Clear(); yield break; }
            fNext?.SetValue(b, -1f);
            fOwed.SetValue(b, 1); fStart.SetValue(b, b.time);
            var h = H; h.autopilot = true;
            string view = "third"; int n = 0, perView = 0; var pending = new List<(float at, string name)>();
            void OnSwing(string what)
            {
                if (perView >= 8) return; perView++;
                string name = $"duel_{view}_{n++:00}_{what}";
                pending.Add((Time.time, name + "_a")); pending.Add((Time.time + 0.07f, name + "_b")); pending.Add((Time.time + 0.14f, name + "_c"));
            }
            GMFxRegent.Swung += OnSwing;
            int spikes = 0;
            void OnCast(string what)
            {
                if (what != "spikes" || spikes >= 2) return; spikes++;
                string name = $"duel_{view}_spikes{spikes}";
                pending.Add((Time.time + 0.6f, name + "_tell")); pending.Add((Time.time + 1.25f, name + "_up"));
            }
            GMFxRegent.Cast += OnCast;
            var rig = CameraRig.I;
            float t0 = Time.time;
            foreach (var (v, zoom, secs) in new[] { ("third", 0f, 30f), ("high", 1f, 30f) })
            {
                view = v; perView = 0; spikes = 0;
                if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); }
                float until = Time.time + secs;
                while (Time.time < until && perView < 8)
                {
                    if (h) h.Hp = h.HpMax;
                    if ((float)fEnd.GetValue(b) >= 0f) fEnd.SetValue(b, b.time + 20f);   // the duel never runs out during the shot
                    for (int i = pending.Count - 1; i >= 0; i--) if (Time.time >= pending[i].at) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, pending[i].name + ".png")); pending.RemoveAt(i); }
                    yield return null;
                }
                yield return new WaitForSeconds(0.3f);
            }
            GMFxRegent.Swung -= OnSwing; GMFxRegent.Cast -= OnCast;
            Debug.Log($"[GMFxSheet] regentduel: {n} swings captured in {Time.time - t0:0} s");
        }

        // ------------------------------------------------------------------ round 30: the Regent's Hex and Bone sword and spells

        void Snap(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"));

        IEnumerator Regent30()
        {
            Stage();
            Vector3 At(float x, float z) => hp + side * x + fwd * z;
            // the Regent as Core A dresses him (BattleRegent): the Colossus body x1.6 with the greatsword (GM_Weapon)
            var kReg = EnemyKind.Colossus.With("regent", "The Pale Regent", EnemyKind.Colossus.models, EnemyKind.Colossus.scale * 1.6f);
            kReg.models = new[] { "PaleRegent" }; kReg.fallback = new[] { "Colossus" };
            var regent = Put(kReg, At(2.2f, 5.5f));
            yield return new WaitForSeconds(0.5f);
            Transform sword = regent ? regent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon") : null;
            Debug.Log("[GMFxSheet] regent30 sword: " + (sword ? sword.name : "NONE") + " hand " + (regent ? regent.strikeHand : null));
            var blade = sword ? GMFxRegent.SwordFlame(sword, regent.strikeHand, false) : null;
            var rig = CameraRig.I;
            if (rig) { rig.enabled = true; rig.SetZoom(0f, true); rig.SnapBehindTarget(); }
            yield return new WaitForSeconds(1.2f);
            Snap("r30_sword_dim_third");
            GMFxRegent.SwordBright(blade, true);
            yield return new WaitForSeconds(1.0f);
            Snap("r30_sword_bright_third");
            GMFxRegent.Sweep(regent);
            for (int k = 0; k < 4; k++) { yield return new WaitForSeconds(0.08f); Snap($"r30_sweep_third_{k}"); }
            yield return new WaitForSeconds(0.6f);
            // the spells, at both zooms, the Regent further back
            pinned.Clear(); if (regent) { regent.transform.position = At(0f, 9f); pinned.Add((regent, regent.Pos, hp - regent.Pos)); }
            foreach (var (view, zoom) in new[] { ("high", 1f), ("third", 0f) })
            {
                if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); rig.SnapBehindTarget(); }
                yield return new WaitForSeconds(0.6f);
                Snap($"r30_{view}_0_bright");
                // Grave Spikes line toward the hero (offset so the line runs past him, as a dodged one would)
                GMFxRegent.SpikeLine(regent.Pos, hp + side * 1.6f);
                foreach (float t in new[] { 0.5f, 0.95f, 1.1f, 1.35f }) { yield return WaitTo(t); Snap($"r30_{view}_1_spikes_{t:0.00}"); }
                yield return new WaitForSeconds(1.2f);
                // Marrow volley: 0.6 s wind-up, then a fan of 7 shards
                Vector3 aim = hp - regent.Pos; aim.y = 0;
                GMFxRegent.MarrowTell(regent, aim, regent.strikeHand);
                yield return WaitTo(0.4f); Snap($"r30_{view}_2_marrow_tell");
                yield return WaitTo(0.6f);
                var shards = new List<(GameObject g, Vector3 d)>();
                Vector3 o = regent.Pos + Vector3.up * 1.6f + aim.normalized * 0.8f;
                for (int i = 0; i < 7; i++) { var d = Quaternion.Euler(0, -25f + i * 50f / 6f, 0) * aim.normalized; shards.Add((FxPool.Play(GMFxRegent.MarrowShardKey, o, Quaternion.LookRotation(d), 1f, 2f), d)); }
                float t0 = Time.time; bool shot = false;
                while (Time.time - t0 < 0.6f)
                {
                    foreach (var (g, d) in shards) if (g) g.transform.position += d * 14f * Time.deltaTime;
                    if (!shot && Time.time - t0 > 0.22f) { shot = true; Snap($"r30_{view}_3_marrow_shards"); }
                    yield return null;
                }
                foreach (var (g, _) in shards) if (g) FxPool.Stop(g, 0f);
                yield return new WaitForSeconds(0.5f);
                // Witchmark: the slow bolt, the hit, Hexed over the hero
                var bolt = GMFxRegent.Witchbolt(o, aim);
                t0 = Time.time; shot = false;
                while (bolt && Vector3.Distance(bolt.transform.position, hp + Vector3.up * 1.2f) > 0.6f && Time.time - t0 < 3f)
                {
                    bolt.transform.position = Vector3.MoveTowards(bolt.transform.position, hp + Vector3.up * 1.2f, 4.5f * Time.deltaTime);
                    if (!shot && Time.time - t0 > 0.55f) { shot = true; Snap($"r30_{view}_4_witchbolt"); }
                    yield return null;
                }
                if (bolt) FxPool.Stop(bolt, 0f);
                GMFxRegent.WitchboltHit(hp + Vector3.up * 1.2f);
                var hex = GMFxRegent.Hexed(H.transform, 5f);
                yield return new WaitForSeconds(0.7f); Snap($"r30_{view}_5_hexed");
                yield return new WaitForSeconds(0.3f);
                // Grave Circle under the hero: tell, strike, zone
                GMFxRegent.GraveCircle(hp);
                foreach (float t in new[] { 0.5f, 1.1f, 1.35f, 2.6f }) { yield return WaitTo(t); Snap($"r30_{view}_6_circle_{t:0.00}"); }
                GMFxRegent.Unhex(hex);
                yield return new WaitForSeconds(3f);
                // the rune ring round himself, now violet
                GMFxRegent.Runes(regent.Pos);
                foreach (float t in new[] { 0.8f, 1.3f }) { yield return WaitTo(t); Snap($"r30_{view}_7_runes_{t:0.00}"); }
                yield return new WaitForSeconds(1.5f);
                // his lunge, violet
                GMFxRegent.Lunge(regent, hp - regent.Pos);
                for (int k = 0; k < 3; k++) { yield return new WaitForSeconds(0.08f); Snap($"r30_{view}_8_lunge_{k}"); }
                yield return new WaitForSeconds(1f);
            }
            Clear();
        }

        // waits until t seconds after the last call to Mark (set by the first WaitTo after a spell)
        float markT = -1f;
        IEnumerator WaitTo(float t)
        {
            if (markT < 0f || t <= lastT) markT = Time.time;
            lastT = t;
            while (Time.time - markT < t) yield return null;
        }
        float lastT = 999f;

        // ------------------------------------------------------------------ round 29: the demon portal (stand-in stair top 9 m ahead)

        IEnumerator Portal()
        {
            Stage();
            Vector3 at = hp + fwd * 6.5f, outDir = -fwd;   // the demons come out toward the hero
            var rig = CameraRig.I;
            foreach (var (view, zoom) in new[] { ("high", 1f), ("third", 0f) })
            {
                if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); rig.SnapBehindTarget(); }
                yield return new WaitForSeconds(0.6f);
                // eight Cinder Thralls waiting just behind the ring; from 1 s they walk out through it, 0.22 s apart, 1.7 m/s
                var walkers = new List<(Enemy e, float t0, float x)>();
                for (int i = 0; i < 8; i++)
                {
                    float x = ((i % 3) - 1) * 0.75f;
                    var e = Horde.I.Spawn(EnemyKind.CinderThrall, at - outDir * 0.9f + side * x, Quaternion.LookRotation(outDir), false, 50f, 0f);
                    if (e) { e.cooldownUntil = float.MaxValue; e.specialAt = e.special2At = float.MaxValue; walkers.Add((e, i * 0.22f, x)); }
                }
                float t0 = Time.time; GMFxPortal.Open(at, outDir, 2f);
                int n = 0; float next = 0f;
                while (Time.time - t0 < 3.9f)
                {
                    float t = Time.time - t0;
                    foreach (var (e, d, x) in walkers) if (e)
                    {
                        float k = Mathf.Max(0f, t - GMFxPortal.OpenTime - d);
                        e.transform.SetPositionAndRotation(at - outDir * 0.9f + side * x + outDir * (k * 1.7f), Quaternion.LookRotation(outDir));
                    }
                    if (t >= next) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"portal_{view}_{n++:00}_{t:0.00}s.png")); next += 0.15f; }
                    yield return null;
                }
                foreach (var (e, _, _) in walkers) if (e) e.gameObject.SetActive(false);
                FxPool.StopAll();
                yield return new WaitForSeconds(0.3f);
            }
            Clear();
        }


        // ------------------------------------------------------------------ round 31: the lit ground (pale gold), done, altar, gate

        IEnumerator Ground()
        {
            Stage();
            Vector3 At(float x, float z) => hp + side * x + fwd * z;
            string field = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Replace("Battle_", "").ToLowerInvariant();
            bool cinder = Battle.I && Battle.I.faction != null && Battle.I.faction.Contains("Cinder");
            string tag = field + (cinder ? "_cinder" : "_pale");
            var log = new List<string> { $"scene {field}, faction {(Battle.I ? Battle.I.faction : "?")}, hero {hp:F1}, fwd {fwd:F2}" };
            var rig = CameraRig.I;
            void Zoom(float z) { if (rig) { rig.enabled = true; rig.SetZoom(z, true); rig.SnapBehindTarget(); } }
            Vector3 OnGround(Vector3 p) { if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore)) p.y = hit.point.y; return p; }

            // 1. the main lit ground (shrine, 6 m), 13 m ahead, and a newer small lit ground (captain's post, 9 m, ring only) off to the side
            var c1 = OnGround(At(0f, 9f)); var c2 = OnGround(At(-13f, 20f));
            foreach (var (view, zoom) in new[] { ("high", 1f), ("third", 0f) })
            {
                Zoom(zoom); yield return new WaitForSeconds(0.5f);
                if (view == "high") { c1 = OnGround(At(0f, 5f)); c2 = OnGround(At(-9f, 13f)); } else { c1 = OnGround(At(0f, 9f)); c2 = OnGround(At(-13f, 20f)); }
                var g1 = GMFxGround.Light(c1, 6f, true); var g2 = GMFxGround.Light(c2, 9f, false);
                yield return new WaitForSeconds(0.3f); Snap($"r31_{tag}_{view}_1_lighting");
                yield return new WaitForSeconds(1.4f); Snap($"r31_{tag}_{view}_2_lit");
                // the column moves to the other ground (the first is done): ground_done on one, the column rises on the other
                GMFxGround.Done(g1); GMFxGround.SetMain(g2, true);
                yield return new WaitForSeconds(0.2f); Snap($"r31_{tag}_{view}_3_done_0.2");
                yield return new WaitForSeconds(0.2f); Snap($"r31_{tag}_{view}_3_done_0.4");
                yield return new WaitForSeconds(1.2f); Snap($"r31_{tag}_{view}_4_next_main");
                GMFxGround.Fade(g2);
                yield return new WaitForSeconds(1.2f);
                FxPool.StopAll();
            }

            // 2. three colours in one shot: the lit ground, a red captain winding up, an enraged enemy (magenta)
            var horde = cinder ? EnemyKind.CinderThrall : EnemyKind.Skeleton; var capK = cinder ? EnemyKind.CinderCaptain : EnemyKind.Captain;
            var c3 = OnGround(At(0f, 9f));
            var cap = Put(capK, At(-2.6f, 6.5f)); var en = Put(horde, At(2.4f, 6f)); var en2 = Put(horde, At(3.4f, 7.2f));
            if (en) GMFxPursuit.Enrage(en, GMFxPursuit.Magenta); if (en2) GMFxPursuit.Enrage(en2, GMFxPursuit.Magenta);
            var g3 = GMFxGround.Light(c3, 6f, true);
            yield return Views($"r31_{tag}_5_three_colours", () => { if (cap) cap.TellGlow(1f); }, 1.4f);
            if (cap) cap.TellGlow(-1f);
            GMFxGround.Fade(g3); Clear(); yield return new WaitForSeconds(1f);

            // 3. the altar, awake and gold, as a lit ground (FieldPlaces' own altar prop if this field has one)
            var fp = FieldPlaces.I; Vector3 altarAt = fp != null && fp.altar != null ? fp.altar.pos : OnGround(At(4f, 9f));
            log.Add($"altar {(fp != null && fp.altar != null ? "FieldPlaces " + altarAt.ToString("F1") : "stand-in " + altarAt.ToString("F1"))}");
            {
                var h = H; var cc = h.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
                var toAlt = altarAt - hp; toAlt.y = 0; var stand = OnGround(altarAt - toAlt.normalized * 9f);
                h.transform.SetPositionAndRotation(stand, Quaternion.LookRotation(toAlt.normalized)); if (cc) cc.enabled = true;
                GameObject prop = null;   // no FieldPlaces in a clip run: stand the altar prop up as FieldPlaces does (scale 1.1)
                if ((fp == null || fp.altar == null) && FieldPlacesLib.I && FieldPlacesLib.I.altar) { prop = Instantiate(FieldPlacesLib.I.altar, altarAt, Quaternion.LookRotation(-toAlt.normalized)); prop.transform.localScale *= 1.1f; }
                log.Add("altar prop " + (prop ? "placed" : "none"));
                FxPool.Play("altar_wake", altarAt, Quaternion.identity, 1f, 2.5f);
                var aw = FxPool.Play("altar_awake", altarAt, Quaternion.identity, 1f, 60f);
                var ga = GMFxGround.Light(altarAt, 6f, true);
                yield return Views($"r31_{tag}_6_altar", null, 1.2f);
                FxPool.Play("altar_pact", altarAt, Quaternion.identity, 1f, 2f); if (aw) FxPool.Stop(aw, 0f); GMFxGround.Done(ga);
                yield return new WaitForSeconds(0.45f); Snap($"r31_{tag}_7_altar_pact_third");
                yield return new WaitForSeconds(1.5f);
                if (cc) cc.enabled = false; h.transform.SetPositionAndRotation(hp, Quaternion.LookRotation(fwd)); if (cc) cc.enabled = true;
                if (prop) Destroy(prop);
                FxPool.StopAll(); yield return new WaitForSeconds(0.5f);
            }

            // 4. the gate (stand-in: no gate pieces yet), 11 m ahead, 4.5 m wide, facing the hero: lit, then opening
            var gc = OnGround(At(0f, 11f));
            foreach (var (view, zoom) in new[] { ("high", 1f), ("third", 0f) })
            {
                Zoom(zoom); yield return new WaitForSeconds(0.5f);
                gc = OnGround(At(0f, view == "high" ? 6f : 11f));
                var gg = GMFxGround.GateLit(gc, -fwd, 4.5f, true);
                yield return new WaitForSeconds(1.4f); Snap($"r31_{tag}_{view}_8_gate_lit");
                GMFxGround.GateOpen(gc, -fwd, 4.5f);
                yield return new WaitForSeconds(0.5f); Snap($"r31_{tag}_{view}_9_gate_open_0.5");
                yield return new WaitForSeconds(0.7f); Snap($"r31_{tag}_{view}_9_gate_open_1.2");
                GMFxGround.Done(gg); yield return new WaitForSeconds(1.5f); FxPool.StopAll();
            }
            File.WriteAllLines(Path.Combine(dir, $"r31_{tag}_log.txt"), log);
            Clear();
        }
        // ------------------------------------------------------------------ slashes: the combo in third person and at the war-table zoom

        IEnumerator Slash()
        {
            Stage();
            Vector3 At(float x, float z) => hp + side * x + fwd * z;
            for (int i = 0; i < 5; i++) Put(EnemyKind.Skeleton, At(-1.6f + i * 0.8f, 2.0f + (i % 2) * 0.5f));
            var rig = CameraRig.I;
            foreach (var (view, zoom) in new[] { ("third", 0f), ("high", 1f) })
            {
                if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); rig.SnapBehindTarget(); }
                yield return new WaitForSeconds(0.4f);
                // four swings: light, light, finisher, heavy; a burst of frames round each hit
                int n = 0;
                for (int s = 0; s < 4; s++)
                {
                    var h = H; h.intent.Clear(); h.intent.aim = fwd;
                    if (s < 3) h.intent.attack = true; else h.intent.heavy = true;
                    yield return null; h.intent.attack = h.intent.heavy = false;
                    for (int f = 0; f < 32; f++) { if (f % 2 == 0) ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"slash_{view}_{n++:00}.png")); yield return new WaitForSeconds(1f / 30f); }
                    yield return new WaitForSeconds(0.15f);
                }
            }
            Clear();
        }
    }
}
