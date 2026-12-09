using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Gravemarch.Core
{
    /// Round 31 (Core A) autotest checks, called once a frame from the battle loop (R31Tick).
    ///   -sigilpress N    the hero reads the real Sigil keys while the autopilot plays; N presses of R (and right mouse) are
    ///                    queued into a test keyboard / mouse inside the game (never the OS, never another window); logged
    ///   -sigilcd S       the Sigil's cooldown for the test (28 s in play)
    ///   -carrysigil id   start carrying that Sigil (bone, frost, hex, blood, iron), to open "Choose your Sigil" on a Lord kill
    ///   -sigilchoice take|keep   how the autopilot answers the choice (take by default)
    ///   -archertest      two archer-heavy waves round the hero, the archers' ground checked every second, high views
    /// The Pale Keep always logs the living court every 5 s and shoots three moments that were quiet in round 30.
    public partial class AutoPilot
    {
        static bool HasArg(string a) => Environment.GetCommandLineArgs().Contains(a);
        readonly List<string> r31 = new();
        bool r31Init, r31Regent; float r31WriteAt;
        // the Sigil key
        int pressWant, pressesSent; float nextPressAt = -1f; int releaseFrames; Keyboard testKb; Mouse testMouse; bool pressMouse;
        // the Sigil choice
        float choiceSeenAt = -1f; bool choiceShot, choiceDone;
        // the court
        bool q1, q2, q3; float q2At = -1f, q3At = -1f;
        // archers
        int archerWaves; float archerNextAt = 15f, archerCheckAt; int archerOffMax, archerOffSamples, archerSamples; float archerOffMaxDist;
        readonly List<Enemy> testArchers = new();
        // march end

        void R31Tick(Battle bt, Hero hero, int alive)
        {
            if (!bt || !hero) return;
            if (!r31Init) R31Init(bt);
            R34Tick(bt, hero);   // round 34: -campass
            SigilPressTick(bt, hero);
            SigilChoiceTick(bt);
            if (bt.regent) CourtTick(bt);
            if (HasArg("-archertest")) ArcherTick(bt, hero);
            if (Time.realtimeSinceStartup >= r31WriteAt) { r31WriteAt = Time.realtimeSinceStartup + 10f; R31Write(bt); }
        }

        void R31Init(Battle bt)
        {
            r31Init = true; r31Regent = bt.regent;
            int.TryParse(Arg("-sigilpress") ?? "0", out pressWant);
            if (float.TryParse(Arg("-sigilcd") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var cd)) Hero.SigilCooldownOverride = cd;
            if (pressWant > 0)
            {
                Hero.SigilInputTest = true;
                Application.runInBackground = true;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                testKb = InputSystem.AddDevice<Keyboard>("R31TestKeyboard");
                testMouse = InputSystem.AddDevice<Mouse>("R31TestMouse");
                testKb.MakeCurrent();
                nextPressAt = 8f;
                r31.Add($"Sigil key test: {pressWant} presses (R on a test keyboard, every fifth on the right button of a test mouse), cooldown {(Hero.SigilCooldownOverride > 0 ? Hero.SigilCooldownOverride : Hero.SigilCooldown):0.#} s, carried {Hero.CarriedSigil}, owned {Hero.LordSigilOwned}");
            }
            r31.Add($"battle: {bt.provinceName}, kind {GameState.BattleKind}, regent {bt.regent}");
        }

        // ---------------------------------------------------------------- the Sigil key (note 7)
        void SigilPressTick(Battle bt, Hero hero)
        {
            if (pressWant <= 0 || testKb == null) return;
            if (releaseFrames > 0 && --releaseFrames == 0)
            {
                QueueSigilKey(testKb, false);
                InputSystem.QueueStateEvent(testMouse, new MouseState());
            }
            if (pressesSent >= pressWant || bt.time < nextPressAt || releaseFrames > 0 || GameState.Flow != FlowState.Battle) return;
            pressesSent++;
            pressMouse = pressesSent % 5 == 0;
            if (pressMouse) { testMouse.MakeCurrent(); InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Right)); }
            else QueueSigilKey(testKb, true);
            releaseFrames = 3;
            // random gaps: some presses land on cooldown, most land mid-swing (the autopilot swings without stop)
            nextPressAt = bt.time + UnityEngine.Random.Range(0.7f, 3.2f);
            if (pressesSent == 1 || pressesSent == pressWant / 2) Shot($"31_sigil_press_{pressesSent:00}");
        }

        // VFX redesign (2026-12-09)
        static void QueueSigilKey(Keyboard keyboard, bool down)
        {
            if (down) keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, down ? new KeyboardState(Hero.Manual ? Key.T : Key.R) : new KeyboardState());
        }

        // ---------------------------------------------------------------- "Choose your Sigil" (note 17)
        void SigilChoiceTick(Battle bt)
        {
            if (!GameState.SigilChoiceOpen) { choiceSeenAt = -1f; return; }
            if (choiceDone) return;
            if (choiceSeenAt < 0f)
            {
                choiceSeenAt = Time.realtimeSinceStartup;
                r31.Add($"Sigil choice open: offer {GameState.SigilOfferId} \"{GameState.SigilOfferName}\" ({GameState.SigilOfferLine}), carried {GameState.SigilCurrentId} \"{GameState.SigilCurrentName}\" ({GameState.SigilCurrentLine}); timeScale {Time.timeScale}, input locked {GameInput.Locked}, flow {GameState.Flow}");
            }
            float t = Time.realtimeSinceStartup - choiceSeenAt;
            if (!choiceShot && t >= 1.2f) { choiceShot = true; Shot("31_sigil_choice_open"); r31.Add($"after {t:0.0} s real time: battle time {bt.time:0.00} (paused: {Time.timeScale == 0f})"); }
            if (t >= 3f)
            {
                choiceDone = true;
                bool take = (Arg("-sigilchoice") ?? "take") != "keep";
                GameRequests.ResolveSigilChoice?.Invoke(take);
                r31.Add($"autopilot pressed {(take ? "Take" : "Keep")}: open {GameState.SigilChoiceOpen}, carried now {Hero.CarriedSigil}, timeScale {Time.timeScale}");
                StartCoroutine(ShotLater("31_sigil_choice_after", 1.0f));
            }
        }
        IEnumerator ShotLater(string name, float s) { yield return new WaitForSecondsRealtime(s); Shot(name); }

        // ---------------------------------------------------------------- the Pale Keep court (notes 3/4)
        void CourtTick(Battle bt)
        {
            if (!q1 && bt.time >= 20f) { q1 = true; Shot("31_quiet_1_at_0020"); r31.Add($"quiet moment 1 (0:20, before bearer 1): {CourtNow(bt)}"); }
            if (q2At < 0f && !q2 && GameState.NextBearerIn > 0f && bt.time > 40f) q2At = bt.time + 4f;
            if (q2At > 0f && bt.time >= q2At) { q2At = -1f; q2 = true; Shot("31_quiet_2_bearer_coming"); r31.Add($"quiet moment 2 (next bearer in {GameState.NextBearerIn:0.0} s): {CourtNow(bt)}"); }
            if (q3At < 0f && !q3 && GameState.ObjectiveText == "SLAY THE PALE REGENT" && GameState.RegentBannersBroken < 3) q3At = bt.time + 12f;
            if (q3At > 0f && bt.time >= q3At) { q3At = -1f; q3 = true; Shot("31_quiet_3_duel"); r31.Add($"quiet moment 3 (12 s into duel 1): {CourtNow(bt)}"); }
        }
        static string CourtNow(Battle bt)
        {
            var h = Hero.I; if (!h) return "-";
            int all = 0, near = 0; foreach (var e in Enemy.All) { if (!e || !e.Alive || e.kind.behaviour == "regent") continue; all++; Vector3 d = e.Pos - h.transform.position; d.y = 0; if (d.magnitude < Battle.CourtNearR) near++; }
            return $"{all} court alive, {near} within {Battle.CourtNearR:0} m of the hero, level {Battle.Build?.level ?? 0}";
        }

        // ---------------------------------------------------------------- archers (note 8)
        void ArcherTick(Battle bt, Hero hero)
        {
            var nav = NavGrid.I; Vector3 hp = hero.transform.position;
            if (archerWaves < 2 && bt.time >= archerNextAt)
            {
                archerWaves++; archerNextAt = bt.time + 35f;
                int n = 0;
                for (int i = 0; i < 20; i++)
                {
                    Vector3 p;
                    if (i < 12) { float a = i / 12f * Mathf.PI * 2f; p = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * UnityEngine.Random.Range(8f, 13f); }
                    else if (nav == null || !nav.RandomReached(hp, 18f, 30f, out p)) { float a = UnityEngine.Random.value * Mathf.PI * 2f; p = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 22f; }
                    if (nav != null && nav.Snap(p, 4f, out var sp)) p = sp; p.y = Horde.GroundY(p, hp.y);
                    var e = Horde.I.Spawn(bt.kArcher, p, Quaternion.LookRotation(Flat(hp - p)), false, 3f, 0.6f);
                    if (e) { testArchers.Add(e); n++; }
                }
                r31.Add($"archer wave {archerWaves} at {bt.time:0} s: {n} {bt.kArcher.name}s round the hero (12 at 8-13 m, 8 at 18-30 m), x3 health");
                StartCoroutine(HighShotAt(hp, 42f, $"31_archers_wave{archerWaves}_high_a", 6f));
                StartCoroutine(HighShotAt(hp, 42f, $"31_archers_wave{archerWaves}_high_b", 14f));
            }
            if (bt.time >= archerCheckAt && testArchers.Count > 0)
            {
                archerCheckAt = bt.time + 1f;
                int off = 0;
                foreach (var e in Enemy.All)
                {
                    if (!e || !e.Alive || e.kind.behaviour != "archer" || e.state == Enemy.State.Rising) continue;
                    archerSamples++;
                    if (nav != null && !nav.IsWalk(e.Pos))
                    {
                        off++; archerOffSamples++;
                        if (nav.Snap(e.Pos, 30f, out var on)) archerOffMaxDist = Mathf.Max(archerOffMaxDist, Flat2(on - e.Pos).magnitude);
                    }
                }
                archerOffMax = Mathf.Max(archerOffMax, off);
            }
        }

        // ---------------------------------------------------------------- the March's end (note 16)
        /// A high view straight down-ish over `c` (the HUD off for that frame), `after` seconds from now.
        IEnumerator HighShotAt(Vector3 c, float height, string name, float after)
        {
            yield return new WaitForSeconds(after);
            var rig = CameraRig.I; var cam = GM.I ? GM.I.cam : Camera.main; if (!cam) yield break;
            while (Time.realtimeSinceStartup - lastShotAt < 0.2f) yield return null;
            var keepPos = cam.transform.localPosition; var keepRot = cam.transform.localRotation; float keepFov = cam.fieldOfView;
            bool rigOn = rig && rig.enabled; if (rig) rig.enabled = false;
            Vector3 cp = c + Vector3.back * height * 0.35f + Vector3.up * height;
            cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(c - cp)); cam.fieldOfView = 60f;
            var hud = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(cv => cv.enabled).ToList();
            foreach (var cv in hud) cv.enabled = false;
            yield return null;
            Shot(name);
            yield return new WaitForEndOfFrame(); yield return null;
            foreach (var cv in hud) if (cv) cv.enabled = true;
            cam.fieldOfView = keepFov; cam.transform.localPosition = keepPos; cam.transform.localRotation = keepRot;
            if (rig) rig.enabled = rigOn;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward; }
        static Vector3 Flat2(Vector3 v) { v.y = 0; return v; }

        // ---------------------------------------------------------------- round 32: The Rounds' proof shots
        void R31Write(Battle bt)
        {
            var o = new List<string>(r31);
            o.Add($"BOSSES: metres moved by hits or bodies {Enemy.ImmovablePushed:0.00}");
            if (archerSamples > 0) o.Add($"ARCHERS: samples {archerSamples} (archer-seconds), off the walk grid {archerOffSamples}, most off at once {archerOffMax}, farthest off {archerOffMaxDist:0.0} m; kites cornered (stood and shot) {Horde.KiteCornered} frames, walked back in {Horde.KiteBackIn} frames");
            o.AddRange(Battle.SigilLog.Select(l => "SIGIL: " + l));
            try { File.WriteAllLines(Path.Combine(dir, "r31.txt"), o); } catch { }
        }
    }
}
