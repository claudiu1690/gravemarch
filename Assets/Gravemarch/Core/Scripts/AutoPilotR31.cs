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
    ///   -marchend        a March jumps to its site at 4 s (walls open), the guards' spots logged, high views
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
        bool marchJumped; float marchShotAt = -1f; Enemy marchElite; Vector3 marchEliteStart; float marchEliteCheckAt; int marchChecks;

        void R31Tick(Battle bt, Hero hero, int alive)
        {
            if (!bt || !hero) return;
            if (!r31Init) R31Init(bt);
            R34Tick(bt, hero);   // round 34: -campass
            SigilPressTick(bt, hero);
            SigilChoiceTick(bt);
            if (bt.regent) CourtTick(bt);
            if (HasArg("-archertest")) ArcherTick(bt, hero);
            if (bt.march && HasArg("-marchend")) MarchEndTick(bt, hero);
            if (bt.rounds) RoundsShots(bt, hero);   // round 32
            else if (!bt.march && !bt.regent && !bt.arena) R33Shots(bt, hero);   // round 33: the old Hold's proof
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
            r31.Add($"battle: {bt.provinceName}, kind {GameState.BattleKind}, regent {bt.regent}, march {bt.march}");
        }

        // ---------------------------------------------------------------- the Sigil key (note 7)
        void SigilPressTick(Battle bt, Hero hero)
        {
            if (pressWant <= 0 || testKb == null) return;
            if (releaseFrames > 0 && --releaseFrames == 0)
            {
                InputSystem.QueueStateEvent(testKb, new KeyboardState());
                InputSystem.QueueStateEvent(testMouse, new MouseState());
            }
            if (pressesSent >= pressWant || bt.time < nextPressAt || releaseFrames > 0 || GameState.Flow != FlowState.Battle) return;
            pressesSent++;
            pressMouse = pressesSent % 5 == 0;
            if (pressMouse) { testMouse.MakeCurrent(); InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Right)); }
            else { testKb.MakeCurrent(); InputSystem.QueueStateEvent(testKb, new KeyboardState(Key.R)); }
            releaseFrames = 3;
            // random gaps: some presses land on cooldown, most land mid-swing (the autopilot swings without stop)
            nextPressAt = bt.time + UnityEngine.Random.Range(0.7f, 3.2f);
            if (pressesSent == 1 || pressesSent == pressWant / 2) Shot($"31_sigil_press_{pressesSent:00}");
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
        void MarchEndTick(Battle bt, Hero hero)
        {
            if (!marchJumped && bt.time >= 4f)
            {
                marchJumped = true; bt.DebugMarchEnd();
                marchElite = Enemy.All.FirstOrDefault(e => e && e.Alive && e.kind.elite);
                if (marchElite) { marchEliteStart = marchElite.Pos; marchEliteCheckAt = bt.time + 2f; }
                foreach (var l in Battle.SpotLog) r31.Add("march end: " + l);
                r31.Add($"march end: the elite is {(marchElite ? marchElite.kind.name : "MISSING")} at ({marchEliteStart.x:0.0}, {marchEliteStart.z:0.0}), on the walk grid {(marchElite && NavGrid.I != null ? NavGrid.I.IsWalk(marchElite.Pos).ToString() : "-")}");
                StartCoroutine(HighShotAt(bt.site, 30f, "31_march_end_high", 1.2f));
                StartCoroutine(EliteCloseShot(bt, "31_march_end_elite", 2.0f));
            }
            if (marchElite && marchChecks < 5 && bt.time >= marchEliteCheckAt)
            {
                marchChecks++; marchEliteCheckAt = bt.time + 2f;
                var nav = NavGrid.I;
                r31.Add($"march end +{2 * marchChecks} s: the elite {(marchElite.Alive ? $"at ({marchElite.Pos.x:0.0}, {marchElite.Pos.z:0.0}), {Flat2(marchElite.Pos - marchEliteStart).magnitude:0.0} m from his spawn, {Flat2(marchElite.Pos - hero.transform.position).magnitude:0.0} m from the hero, on the grid {(nav != null ? nav.IsWalk(marchElite.Pos).ToString() : "-")}, state {marchElite.state}" : "dead")}");
            }
        }
        IEnumerator EliteCloseShot(Battle bt, string name, float after)
        {
            yield return new WaitForSeconds(after);
            var cam = GM.I ? GM.I.cam : Camera.main; var e = marchElite; if (!cam || !e || !e.Alive) yield break;
            var rig = CameraRig.I; var keepPos = cam.transform.localPosition; var keepRot = cam.transform.localRotation; float keepFov = cam.fieldOfView;
            bool rigOn = rig && rig.enabled; if (rig) rig.enabled = false;
            Vector3 toHero = Flat(Hero.I ? Hero.I.transform.position - e.Pos : Vector3.back);
            Vector3 cp = e.Pos + toHero * 8f + Vector3.up * 5f;
            cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(e.Pos + Vector3.up * 1.2f - cp)); cam.fieldOfView = 50f;
            yield return null; Shot(name); yield return new WaitForEndOfFrame(); yield return null;
            cam.fieldOfView = keepFov; cam.transform.localPosition = keepPos; cam.transform.localRotation = keepRot;
            if (rig) rig.enabled = rigOn;
        }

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
        readonly HashSet<string> roundsShot = new(); bool lordShot; float lordShotAt = -1f;
        void RoundsShots(Battle bt, Hero hero)
        {
            foreach (var g in bt.rgrounds)
            {
                if (g.litAt < 0f) continue;
                string k = g.kind;
                if (roundsShot.Add(k)) { StartCoroutine(HighShotAt(g.pos, 34f, $"32_lit_{k}_high", 1.5f)); StartCoroutine(GroundShot(g.pos, $"32_lit_{k}", 2.5f)); }
            }
            if (GameState.Grounds.Any(x => x.kind == "gate") && roundsShot.Add("gate"))
            {
                var gv = GameState.Grounds.First(x => x.kind == "gate");
                StartCoroutine(GroundShot(gv.pos, "32_gate_lit", 1.5f));
                StartCoroutine(HighShotAt(gv.pos, 30f, "32_gate_lit_high", 2.5f));
            }
            if (bt.time >= Battle.GateOpenSurgeAt && GameState.Grounds.Any(x => x.kind == "gate") && roundsShot.Add("gate_open"))
            {
                var gv = GameState.Grounds.First(x => x.kind == "gate");
                StartCoroutine(GroundShot(gv.pos, "32_gate_open", bt.lordDuel ? 7f : 3f));
                StartCoroutine(HighShotAt(gv.pos, 30f, "32_gate_open_high", bt.lordDuel ? 8f : 4f));
            }
            if (!lordShot && bt.duelPhase == 2)
            {
                lordShot = true;
                var lord = Enemy.All.FirstOrDefault(e => e && e.Alive && e.kind.behaviour == "lord");
                if (lord) { StartCoroutine(GroundShot(lord.Pos, "32_lord_through_gate", 1.2f)); StartCoroutine(HighShotAt(lord.Pos, 30f, "32_lord_through_gate_high", 2.0f)); }
            }
        }
        // ---------------------------------------------------------------- round 33: the old Hold's proof shots (The Rounds off)
        readonly List<string> r33 = new(); readonly HashSet<string> r33Shot = new(); bool r33Hooked;
        void R33Shots(Battle bt, Hero hero)
        {
            if (!r33Hooked)
            {
                r33Hooked = true;
                GameEvents.Banner += (a, b) =>
                {
                    var b0 = Battle.I; r33.Add($"{(b0 ? b0.time : 0f),6:0.0} s banner '{a}' / '{b}'");
                    string k = "banner_" + new string((string.IsNullOrEmpty(a) ? b ?? "" : a).Where(char.IsLetter).Take(20).ToArray()).ToLowerInvariant();
                    if (k != "banner_" && r33Shot.Add(k)) StartCoroutine(ShotLater("33_" + k, 0.6f));
                };
            }
            Vector3 hp = hero.transform.position;
            foreach (var (at, nm) in new[] { (30f, "0030"), (120f, "0200") })
                if (bt.time >= at && r33Shot.Add(nm)) { Shot($"33_{nm}_third"); StartCoroutine(HighShotAt(hp, 34f, $"33_{nm}_high", 0.4f)); r33.Add($"{bt.time,6:0.0} s shots {nm}: level {Battle.Build?.level ?? 1}"); }
            if (bt.duelPhase == 2 && r33Shot.Add("lord"))
            {
                var lord = Enemy.All.FirstOrDefault(e => e && e.Alive && e.kind.behaviour == "lord");
                if (lord) { StartCoroutine(GroundShot(lord.Pos, "33_lord_third", 1.2f)); StartCoroutine(HighShotAt(lord.Pos, 30f, "33_lord_high", 2.0f)); }
            }
            if (!bt.lordDuel && bt.time >= 350f && r33Shot.Add("end")) { Shot("33_end_third"); StartCoroutine(HighShotAt(hp, 34f, "33_end_high", 0.4f)); }
            // owner note 5: inside the shrine with bodies round the hero
            if (bt.shrineActive && Flat2(hp - bt.shrinePos).magnitude < 4f && r33Shot.Add("shrine" + bt.shrinePos.GetHashCode()))
            { StartCoroutine(CloseShot(() => Hero.I ? Hero.I.transform.position : hp, "33_shrine_inside_" + r33Shot.Count(s => s.StartsWith("shrine")), 1.2f, 5.5f, 3.2f)); r33.Add($"{bt.time,6:0.0} s in the shrine ({Flat2(bt.shrinePos - bt.heroStart).magnitude:0} m from the start)"); }
            // owner note 4: standing by the altar
            if (GameState.AltarStanding && r33Shot.Add("altar"))
            {
                var fp = FieldPlaces.I; Vector3 ap = fp && fp.altar != null ? fp.altar.pos : hp;
                StartCoroutine(CloseShot(() => Hero.I ? Hero.I.transform.position : hp, "33_altar_stand", 0.5f, 4.5f, 2.4f));
                StartCoroutine(GroundShot(ap, "33_altar_stand_wide", 1.0f));
                r33.Add($"{bt.time,6:0.0} s at the altar: hero {Flat2(hp - ap).magnitude:0.0} m from its centre");
            }
            // owner note 2: the Warden's weapon
            var wd = Enemy.All.FirstOrDefault(e => e && e.Alive && e.kind.warden);
            if (wd && r33Shot.Add("warden")) { var w0 = wd; StartCoroutine(CloseShot(() => w0 ? w0.Pos : hp, "33_warden_close", 4.0f, 4.5f, 2.0f, true)); StartCoroutine(CloseShot(() => w0 ? w0.Pos : hp, "33_warden_close2", 9.0f, 4.5f, 2.0f, true)); r33.Add($"{bt.time,6:0.0} s the Warden ({wd.model?.key})"); }
        }
        /// A close third-person view of `at` from `dist` m back (toward the game camera, or toward the hero), `up` m up.
        IEnumerator CloseShot(Func<Vector3> at, string name, float after, float dist, float up, bool fromHero = false)
        {
            yield return new WaitForSeconds(after);
            var cam = GM.I ? GM.I.cam : Camera.main; if (!cam) yield break;
            while (Time.realtimeSinceStartup - lastShotAt < 0.2f) yield return null;
            var rig = CameraRig.I; var keepPos = cam.transform.localPosition; var keepRot = cam.transform.localRotation; float keepFov = cam.fieldOfView;
            bool rigOn = rig && rig.enabled; if (rig) rig.enabled = false;
            Vector3 p = at(); Vector3 d = fromHero && Hero.I ? Flat(Hero.I.transform.position - p) : Flat(cam.transform.position - p);
            Vector3 cp = p + d * dist + Vector3.up * up;
            cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(p + Vector3.up * 1.1f - cp)); cam.fieldOfView = 50f;
            yield return null; Shot(name); yield return new WaitForEndOfFrame(); yield return null;
            cam.fieldOfView = keepFov; cam.transform.localPosition = keepPos; cam.transform.localRotation = keepRot;
            if (rig) rig.enabled = rigOn;
        }

        /// Third person toward a ground: the camera 7 m behind the hero, 4.5 m up, looking at the ground (HUD on).
        IEnumerator GroundShot(Vector3 at, string name, float after)
        {
            yield return new WaitForSeconds(after);
            var cam = GM.I ? GM.I.cam : Camera.main; var h = Hero.I; if (!cam || !h) yield break;
            while (Time.realtimeSinceStartup - lastShotAt < 0.2f) yield return null;
            var rig = CameraRig.I; var keepPos = cam.transform.localPosition; var keepRot = cam.transform.localRotation; float keepFov = cam.fieldOfView;
            bool rigOn = rig && rig.enabled; if (rig) rig.enabled = false;
            Vector3 hp = h.transform.position, d = Flat(at - hp);
            if ((at - hp).magnitude < 4f) d = Flat(h.transform.forward);
            Vector3 cp = hp - d * 7f + Vector3.up * 4.5f;
            cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(at + Vector3.up * 1f - cp)); cam.fieldOfView = 55f;
            yield return null; Shot(name); yield return new WaitForEndOfFrame(); yield return null;
            cam.fieldOfView = keepFov; cam.transform.localPosition = keepPos; cam.transform.localRotation = keepRot;
            if (rig) rig.enabled = rigOn;
        }

        void R31Write(Battle bt)
        {
            var o = new List<string>(r31);
            if (Battle.RoundsLog.Count > 0)
            {
                o.Add("ROUNDS:");
                o.AddRange(Battle.RoundsLog.Select(l => "  " + l));
                var fp = FieldPlaces.I;
                if (fp) o.Add($"  level at minutes 1-6: {string.Join(", ", Enumerable.Range(1, 6).Select(m => fp.levelAtMinute[m]))}; walked {fp.walked:0} m");
                if (bt) o.Add($"  grounds {GameState.GroundsDone} / {GameState.GroundsTotal}; +25% XP {bt.roundsBonusXp} on {bt.roundsBonusKills} kills; walked (Rounds) {bt.roundsWalked:0} m");
                if (Hero.DamageBy.Count > 0) o.Add("  damage taken by source: " + string.Join(", ", Hero.DamageBy.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value:0}")));
            }
            if (pressWant > 0)
            {
                o.Add($"SIGIL KEY: presses {Hero.SigilPresses}, when ready {Hero.SigilPressesReady}, Sigils cast {Hero.SigilCasts}, casts cut by a roll and fired at once {Hero.SigilRefunds}, slowest press-to-cast {Hero.SigilLatencyMax:0.000} s");
                o.AddRange(Hero.SigilPressLog.Select(l => "  " + l));
            }
            if (bt ? bt.regent : r31Regent)
            {
                o.Add($"COURT: fewest within {Battle.CourtNearR:0} m of the hero (from 0:10, 5 s samples) {Battle.CourtNearMin} at {Battle.CourtNearMinAt:0} s; trickle bodies {Battle.CourtTrickleTotal}");
                o.AddRange(Battle.CourtLog.Select(l => "  " + l));
                o.AddRange(Battle.RegentLog.Select(l => "  regent " + l));
            }
            if (Battle.RoundsLog.Count == 0 && bt && !bt.march && !bt.regent && !bt.arena)
            {
                // round 33: The Rounds is off; the old Hold's numbers
                var fp = FieldPlaces.I;
                o.Add($"HOLD (round 33, The Rounds off: {Battle.NoRounds}): {Battle.FieldR30Log}");
                if (fp) o.Add($"  level at minutes 1-6: {string.Join(", ", Enumerable.Range(1, 6).Select(m => fp.levelAtMinute[m]))}; walked {fp.walked:0} m");
                if (fp) o.Add($"  places from the start: shrines {string.Join(" / ", fp.shrines.Select(s => Flat2(s.pos - bt.heroStart).magnitude.ToString("0") + " m"))}{(FieldPlaces.ShrineMoves.Count > 0 ? "; moved: " + string.Join("; ", FieldPlaces.ShrineMoves) : "")}");
                o.Add($"  grounds data: total {GameState.GroundsTotal}, lit {GameState.Grounds?.Count ?? 0}, near lit {GameState.NearLitGround} (all 0 / false when off)");
                o.AddRange(r33.Select(l => "  " + l));
                if (Hero.DamageBy.Count > 0) o.Add("  damage taken by source: " + string.Join(", ", Hero.DamageBy.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value:0}")));
            }
            o.Add($"BOSSES: metres moved by hits or bodies {Enemy.ImmovablePushed:0.00}");
            if (archerSamples > 0) o.Add($"ARCHERS: samples {archerSamples} (archer-seconds), off the walk grid {archerOffSamples}, most off at once {archerOffMax}, farthest off {archerOffMaxDist:0.0} m; kites cornered (stood and shot) {Horde.KiteCornered} frames, walked back in {Horde.KiteBackIn} frames");
            o.AddRange(Battle.SigilLog.Select(l => "SIGIL: " + l));
            try { File.WriteAllLines(Path.Combine(dir, "r31.txt"), o); } catch { }
        }
    }
}
