#if GM_SANDBOX
// Owner: stream B (Deeds + Setups, lead check 18 Dec). Headless stills of the setups' main-attack colours, for the lead's
// check where the showroom's auto-play drowned the main attack in skill FX:
//   GM_SANDBOX.exe -sandboxsetups -showroomshots -savedir <folder inside the project>
// For each hero (the Knight first, then the arena loads the Sorcerer and goes on) and each non-rule setup (plain start,
// Frost, Hex, Blood, Bone): a small held pack of foes in front of the hero, MAIN ATTACK ONLY (no skills, no Sigil, no
// auto-cast), the hero faces the pack, the game's battle camera (zoom 1, the high war-table camera, snapped behind the
// hero).
// The sandbox boots on the Sorcerer (Paths sandbox); the capture then loads the Knight's training field first (as a plain
// -sandbox... run does), so one run captures both. -showroomknight says the same explicitly; -showroomsorc or
// -hero sorcerer captures the Sorcerer only.
// Stills are rendered at 1920x1080 from the battle camera (no HUD) to <savedir>/showroomshots/:
//   <hero>_<setup>_swing.png / _bolt.png   the sword mid-swing (0.1 s before the hit) / the Staff Bolt in flight (halfway
//                                          between release and hit)
//   <hero>_<setup>_hit.png                 two frames after the first foe is hurt (hit FX)
//   <hero>_hex_stroke.png                  a forced crit, SecondStrokeDelay + 0.05 s later: the second stroke
//   <hero>_bone_bones-ring.png             the four circling bones at rest
//   <hero>_bone_bone-break-a/-b.png        one bone breaking: the dart (0.07 s) and the burst (0.2 s)
//   <hero>_<setup>_look[-wings|-shoulder].png   the setup's own look forced on (as the '.' key does), mid-swing
// Then index.txt and quit (code 0; 1 if a step threw). Time runs at a fixed 60 frames a second while it captures.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        internal const string ShowroomShotsFlag = "-showroomshots";
        /// The Knight first (the default; this flag says it explicitly) / the Sorcerer only.
        internal const string ShowroomKnightFlag = "-showroomknight", ShowroomSorcererOnlyFlag = "-showroomsorc";
        static readonly MethodInfo startKnightSandbox =
            typeof(GM).GetMethod("StartSandbox", BindingFlags.Instance | BindingFlags.NonPublic);
        const int ShotWidth = 1920, ShotHeight = 1080, ShotRing = 16;

        // Kept across the scene load from the Knight's arena to the Sorcerer's.
        static bool shotsKnightDone, shotsKnightTried, shotsFailed;
        static readonly StringBuilder shotsIndex = new();

        bool shotsRunning, shotsWantSwing;
        float shotsReleasedAt = -1f;
        Vector3 shotsHome, shotsAim;
        Quaternion shotsFacing;
        string shotsFolder;
        RenderTexture[] shotsFrames;
        float[] shotsFrameTimes;
        int shotsNext, shotsFilled;
        Texture2D shotsPixels;
        readonly WaitForEndOfFrame shotsEndOfFrame = new();

        internal bool ShowroomShotsRunning => shotsRunning;

        static bool ShotsRequested(string[] args) =>
            Array.Exists(args, a => string.Equals(a, ShowroomShotsFlag, StringComparison.OrdinalIgnoreCase));

        /// Begin (after StartSetupShowroom): starts the capture when -showroomshots is on the command line.
        bool StartShowroomShots(string[] args)
        {
            if (!setupShowroom || !ShotsRequested(args)) return false;
            shotsRunning = true;
            Auto = false;
            overlayShown = false;
            Application.runInBackground = true;
            StartCoroutine(RunShowroomShots());
            return true;
        }

        /// Hero.ReadPlayer (through DriveAnimTest): the hero stands, faces the pack and swings once when asked.
        bool DriveShowroomShots(Hero hero)
        {
            if (!shotsRunning) return false;
            hero.hasAimPoint = false;
            hero.faceAim = true;
            var intent = hero.intent;
            intent.move = Vector3.zero;
            intent.aim = shotsAim.sqrMagnitude > .01f ? shotsAim : hero.transform.forward;
            intent.attack = false;
            if (!IsSorcerer && shotsWantSwing && hero.state == Hero.State.Free)
            {
                intent.attack = true;
                shotsWantSwing = false;
            }
            return true;
        }

        /// OnSpellReleased: the Staff Bolt left the staff.
        void NoteShotsRelease(string id)
        {
            if (shotsRunning && id == "bolt") shotsReleasedAt = Time.time;
        }

        /// SandboxArena.Update while capturing: keep the shown setup in play and the look in step, nothing else.
        void TickShowroomShots(Hero hero)
        {
            if (SetupFx.Showroom != null && Setups.ThisBattle != SetupFx.Showroom) Setups.SetBattleSetupForSandbox(SetupFx.Showroom);
            if (hero) KeepSetupLook(hero);
        }

        /// The Sorcerer only: -showroomsorc, or -hero sorcerer (unless -showroomknight is given too).
        static bool ShotsSorcererOnly()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.Exists(args, a => string.Equals(a, ShowroomKnightFlag, StringComparison.OrdinalIgnoreCase))) return false;
            if (Array.Exists(args, a => string.Equals(a, ShowroomSorcererOnlyFlag, StringComparison.OrdinalIgnoreCase))) return true;
            int hero = Array.FindIndex(args, a => string.Equals(a, "-hero", StringComparison.OrdinalIgnoreCase));
            return hero >= 0 && hero + 1 < args.Length && string.Equals(args[hero + 1], "sorcerer", StringComparison.OrdinalIgnoreCase);
        }

        IEnumerator RunShowroomShots()
        {
            // The sandbox boots on the Sorcerer: load the Knight's training field first (GM.StartSandbox, the path every
            // -sandbox... flag takes); the Knight's arena starts the capture again and loads the Sorcerer when done.
            if (IsSorcerer && !shotsKnightDone && !shotsKnightTried && !ShotsSorcererOnly())
            {
                shotsKnightTried = true;
                yield return null;
                yield return null;
                if (startKnightSandbox != null && GM.I)
                {
                    Debug.Log("[ShowroomShots] loading the Knight's training field first");
                    startKnightSandbox.Invoke(GM.I, null);
                    yield break;
                }
                ShotsNote("NOTE could not load the Knight's training field (GM.StartSandbox not found): Sorcerer only.");
            }
            // The steps' nested IEnumerators run here (not as Unity sub-coroutines), so any throw in them ends the run cleanly.
            var run = new Stack<IEnumerator>();
            run.Push(ShotsSteps());
            bool failed = false;
            try
            {
                while (run.Count > 0)
                {
                    object step;
                    bool done;
                    try
                    {
                        done = !run.Peek().MoveNext();
                        step = done ? null : run.Peek().Current;
                    }
                    catch (Exception error)
                    {
                        Debug.LogException(error);
                        ShotsNote("ERROR " + (IsSorcerer ? "sorcerer" : "knight") + ": " + error.Message);
                        failed = true;
                        break;
                    }
                    if (done) { (run.Pop() as IDisposable)?.Dispose(); continue; }
                    if (step is IEnumerator nested) { run.Push(nested); continue; }
                    yield return step;
                }
            }
            finally
            {
                while (run.Count > 0) (run.Pop() as IDisposable)?.Dispose();
                ReleaseShotsTargets();
            }
            shotsFailed |= failed;
            shotsRunning = false;
            if (!IsSorcerer && !failed && GM.I)
            {
                // The Knight is done: the arena loads the Sorcerer (as the hero picker does); its Begin goes on from here.
                shotsKnightDone = true;
                Time.captureFramerate = 0;
                GM.I.LoadSorcererSlot("sorcerer", true);
                yield break;
            }
            if (IsSorcerer && !shotsKnightDone)
                ShotsNote("NOTE Sorcerer only (-showroomsorc / -hero sorcerer, or the Knight could not load): no Knight stills.");
            WriteShotsIndex();
            Time.captureFramerate = 0;
            Application.Quit(shotsFailed ? 1 : 0);
        }

        IEnumerator ShotsSteps()
        {
            Time.captureFramerate = 60;
            Hero.ClipInvulnerable = true;
            float wait = Time.time + 5f;
            while ((!Hero.I || !Hero.I.body || !CameraRig.I || !CameraRig.I.cam) && Time.time < wait) yield return null;
            var hero = Hero.I;
            if (!hero || !hero.body || !CameraRig.I || !CameraRig.I.cam)
                throw new InvalidOperationException("Showroom shots need the hero and the battle camera.");
            if (showroomSetups == null || showroomSetups.Length == 0)
                throw new InvalidOperationException("Showroom shots found no setups for " + HeroKit.Current.id + ".");
            hero.autopilot = false;   // the hero reads its intent from DriveShowroomShots (Hero.ReadPlayer)

            shotsFolder = Path.Combine(SaveFolder, "showroomshots");
            Directory.CreateDirectory(shotsFolder);
            if (shotsIndex.Length == 0)
            {
                shotsIndex.AppendLine("Gravemarch setup showroom stills (-showroomshots), " +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                shotsIndex.AppendLine($"{ShotWidth}x{ShotHeight} from the battle camera (zoom 1, behind the hero), no HUD; main attack only, " +
                    "a held pack of 6 foes in front (Sorcerer: 4 m further out). Hex stroke stills force a crit on the pack.");
                shotsIndex.AppendLine();
            }
            AllocateShotsTargets();
            shotsHome = hero.transform.position;
            shotsFacing = hero.transform.rotation;
            string heroName = IsSorcerer ? "sorcerer" : "knight";

            // The main attack as a fresh build has it: base Path.
            var attack = Battle.Build?.attack;
            if (attack != null && Forks.Side(attack) != ForkSide.None)
            {
                Forks.TakeSide(attack, ForkSide.None);
                attack.Relevel();
            }
            ShotsNote($"[{heroName}] main attack: {attack?.def.name ?? "?"} (base Path)");

            for (int i = 0; i < showroomSetups.Length; i++)
            {
                SetupLooks.ForceWorn = false;
                SetupLooks.BoneReaderVariant = SetupLooks.BoneWings;
                ShowSetup(i);
                var setup = SetupFx.Showroom;
                string prefix = heroName + "_" + SetupTag(setup);
                ShotsNote($"[{heroName}] setup {setup.Name}{(setup.HasDomain ? " (" + setup.Domain + ")" : " (plain start)")}");
                yield return ShotsFrames(.3f);   // the own armour back on (TickShowroomShots)

                // (a) mid-swing / bolt in flight, (b) the hit
                yield return ShotsStage(hero);
                yield return ShotsAttack(hero, prefix, IsSorcerer ? "bolt" : "swing", "hit", false);

                // (c) Hex: a forced crit and its second stroke
                if (setup.HasDomain && setup.Domain == Domain.Hex)
                {
                    yield return ShotsStage(hero);
                    yield return ShotsAttack(hero, prefix, IsSorcerer ? "crit-bolt" : "crit-swing", "crit-hit", true);
                }

                // (d) Bone: the ring at rest, one bone breaking
                if (setup.HasDomain && setup.Domain == Domain.Bone)
                {
                    yield return ShotsStage(hero);
                    yield return ShotsBones(hero, prefix);
                }

                // The setup's own look, forced on, in combat
                if (setup.HasDomain)
                {
                    string[] variants = setup.Id == Setups.BoneReader
                        ? new[] { SetupLooks.BoneWings, SetupLooks.BoneShoulder } : new string[] { null };
                    foreach (string variant in variants)
                    {
                        if (variant != null) SetupLooks.BoneReaderVariant = variant;
                        SetupLooks.ForceWorn = true;
                        string want = LookKey(setup);
                        float until = Time.time + 3f;
                        while (Time.time < until && (!hero.body || hero.body.WornSetupLook != want)) yield return null;
                        string moment = variant == null ? "look" : "look-" + variant;
                        if (!hero.body || hero.body.WornSetupLook != want)
                        {
                            ShotsNote($"MISSING {prefix}_{moment}.png: the look {want} did not dress (setup looks missing from this build?)");
                            continue;
                        }
                        yield return ShotsStage(hero);
                        yield return ShotsAttack(hero, prefix, moment, null, false);
                    }
                    SetupLooks.ForceWorn = false;
                    SetupLooks.BoneReaderVariant = SetupLooks.BoneWings;
                }
            }
            battle.ClearSandboxFoes();
            BonePlatesView.ClearAll();
        }

        static string SetupTag(SetupDef setup) =>
            setup == null || !setup.HasDomain ? "plain" : setup.Domain.ToString().ToLowerInvariant();

        /// Hero home, facing as at the start, camera snapped behind at zoom 1, a fresh held pack in front.
        IEnumerator ShotsStage(Hero hero)
        {
            battle.ClearSandboxFoes();
            Missile.Clear();
            FxPool.StopAll();
            shotsWantSwing = false;
            float free = Time.time + 3f;
            while (hero.state != Hero.State.Free && Time.time < free) yield return null;
            hero.ResetFxTestPosition(shotsHome, shotsFacing);
            var rig = CameraRig.I;
            rig.SetZoom(1f, instant: true);
            rig.SnapBehindTarget();
            yield return ShotsFrames(.2f);
            battle.SpawnSandboxFxFoes("showroomshots", crowd: false, held: true, distant: IsSorcerer);
            var pack = Pack();
            var centre = Vector3.zero;
            foreach (var foe in pack) centre += foe.Pos;
            shotsAim = pack.Count > 0 ? Vector3.ProjectOnPlane(centre / pack.Count - hero.transform.position, Vector3.up) : hero.transform.forward;
            shotsAim = shotsAim.sqrMagnitude > .01f ? shotsAim.normalized : hero.transform.forward;
            float ready = Time.time + 3f;
            while (Time.time < ready && Pack().Any(foe => foe.InTell)) yield return null;
            // The camera settles on the hero (it eases in the high camera).
            yield return ShotsFrames(.6f);
        }

        static List<Enemy> Pack() => Enemy.All.Where(foe => foe && foe.Alive).ToList();

        /// One main attack: records the battle camera every frame until the first foe is hurt, then writes the in-flight
        /// still (from the record), the hit still (two frames on) and, with crit, the second stroke still.
        IEnumerator ShotsAttack(Hero hero, string prefix, string flightName, string hitName, bool crit)
        {
            var pack = Pack();
            var hp = pack.Select(foe => foe.hp).ToArray();
            var attack = Battle.Build.attack;
            if (crit)
                foreach (var foe in pack) Forks.CritMark(foe, "showroomshots", 4f, attack.def.id);
            int strokesBefore = Setups.Strokes;
            shotsNext = shotsFilled = 0;
            shotsReleasedAt = -1f;
            float pressedAt = Time.time, deadline = Time.time + 4f;

            if (IsSorcerer)
            {
                float free = Time.time + 3f;
                while ((Caster.state != Hero.State.Free || attack.cd > 0f) && Time.time < free) yield return null;
                if (!CastSpell(attack)) throw new InvalidOperationException("The Staff Bolt would not cast.");
            }
            else shotsWantSwing = true;

            float hitAt = -1f;
            var cam = CameraRig.I.cam;
            while (Time.time < deadline)
            {
                yield return shotsEndOfFrame;
                RecordShotsFrame(cam);
                if (Hurt(pack, hp)) { hitAt = Time.time; break; }
            }
            shotsWantSwing = false;

            if (hitAt < 0f)
            {
                ShotsNote($"NO HIT {prefix}: the {(IsSorcerer ? "bolt" : "swing")} hurt no foe in 4 s; {prefix}_{flightName}.png is the last frame");
                WriteShotsFrame(Latest(), $"{prefix}_{flightName}.png", "last frame, no hit");
                yield break;
            }

            // (a) In flight: the sword 0.1 s before the hit; the bolt halfway between release and hit.
            float flightAt = IsSorcerer && shotsReleasedAt >= pressedAt ? (shotsReleasedAt + hitAt) * .5f : hitAt - .1f;
            string flightWhat = IsSorcerer ? "the Staff Bolt in flight" : "mid-swing, 0.1 s before the hit";
            if (flightName.StartsWith("look", StringComparison.Ordinal))
                flightWhat = "the setup's own look worn (forced), " + flightWhat;
            WriteShotsFrame(FrameAt(flightAt), $"{prefix}_{flightName}.png", flightWhat);

            // (b) The hit: two frames on, so the hit FX have begun.
            if (hitName != null)
            {
                yield return null;
                yield return shotsEndOfFrame;
                WriteShotsLive(cam, $"{prefix}_{hitName}.png", "the hit, 2 frames after the first foe was hurt");
            }

            // (c) The second stroke, SecondStrokeDelay after the crit.
            if (crit)
            {
                while (Time.time < hitAt + Setups.SecondStrokeDelay + .05f) yield return null;
                yield return shotsEndOfFrame;
                bool called = Setups.Strokes > strokesBefore;
                WriteShotsLive(cam, $"{prefix}_stroke.png",
                    $"the second stroke, {Setups.SecondStrokeDelay + .05f:0.00} s after the forced crit (stroke called: {(called ? "yes" : "NO")})");
            }
            yield return ShotsFrames(.5f);
        }

        static bool Hurt(List<Enemy> pack, float[] hp)
        {
            for (int i = 0; i < pack.Count; i++)
                if (!pack[i] || !pack[i].Alive || pack[i].hp < hp[i]) return true;
            return false;
        }

        /// The four bones grown (rules counted when the Bone setup is in play), at rest, then one breaks from the pack's side.
        IEnumerator ShotsBones(Hero hero, string prefix)
        {
            var cam = CameraRig.I.cam;
            for (int i = 0; i < BonePlatesView.Max && BonePlatesView.Held(hero) < BonePlatesView.Max; i++)
            {
                GrowShowroomBone(hero);
                yield return ShotsFrames(.5f);
            }
            if (BonePlatesView.Held(hero) < BonePlatesView.Max)
                SetupFx.BoneGrown(hero, BonePlatesView.Max);   // the rules held back: show the full ring anyway (looks only)
            yield return ShotsFrames(1.2f);
            yield return shotsEndOfFrame;
            WriteShotsLive(cam, $"{prefix}_bones-ring.png", $"the circling bones at rest ({BonePlatesView.Held(hero)} held)");

            int before = BonePlatesView.Held(hero);
            for (int tries = 0; tries < 8 && BonePlatesView.Held(hero) >= before; tries++)
            {
                BreakShowroomBone(hero);
                if (BonePlatesView.Held(hero) >= before) yield return ShotsFrames(.3f);
            }
            if (BonePlatesView.Held(hero) >= before)
                SetupFx.BoneBroken(hero, before - 1, ShowroomBlowFrom(hero));   // the rules held back: break one (looks only)
            float brokeAt = Time.time;
            while (Time.time < brokeAt + .07f) yield return null;
            yield return shotsEndOfFrame;
            WriteShotsLive(cam, $"{prefix}_bone-break-a.png", "a bone breaking: the dart toward the blow (0.07 s)");
            while (Time.time < brokeAt + .2f) yield return null;
            yield return shotsEndOfFrame;
            WriteShotsLive(cam, $"{prefix}_bone-break-b.png", "a bone breaking: the bone_chips burst (0.2 s)");
            yield return ShotsFrames(.8f);
        }

        IEnumerator ShotsFrames(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        // ---------------------------------------------------------------- the frames

        void AllocateShotsTargets()
        {
            ReleaseShotsTargets();
            shotsFrames = new RenderTexture[ShotRing];
            shotsFrameTimes = new float[ShotRing];
            for (int i = 0; i < ShotRing; i++)
                shotsFrames[i] = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32) { name = "Showroom shot " + i };
            shotsPixels = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGBA32, false);
            shotsNext = shotsFilled = 0;
        }

        void ReleaseShotsTargets()
        {
            if (shotsFrames != null)
                foreach (var frame in shotsFrames)
                    if (frame) { frame.Release(); Destroy(frame); }
            shotsFrames = null;
            if (shotsPixels) Destroy(shotsPixels);
            shotsPixels = null;
        }

        static void RenderShot(Camera cam, RenderTexture target)
        {
            cam.aspect = (float)target.width / target.height;
            try { CameraCapture.RenderTo(cam, target); }
            finally { cam.ResetAspect(); }
        }

        void RecordShotsFrame(Camera cam)
        {
            RenderShot(cam, shotsFrames[shotsNext]);
            shotsFrameTimes[shotsNext] = Time.time;
            shotsNext = (shotsNext + 1) % ShotRing;
            shotsFilled = Mathf.Min(shotsFilled + 1, ShotRing);
        }

        int Latest() => (shotsNext - 1 + ShotRing) % ShotRing;

        /// The recorded frame nearest the time (the oldest one kept when the time is older than the record).
        int FrameAt(float time)
        {
            int best = Latest();
            float gap = float.MaxValue;
            for (int k = 0; k < shotsFilled; k++)
            {
                int i = (shotsNext - 1 - k + ShotRing * 2) % ShotRing;
                float d = Mathf.Abs(shotsFrameTimes[i] - time);
                if (d < gap) { gap = d; best = i; }
            }
            return best;
        }

        void WriteShotsFrame(int index, string file, string what)
        {
            if (shotsFilled == 0) { ShotsNote("MISSING " + file + ": nothing recorded"); return; }
            WriteShotsTarget(shotsFrames[index], file, what);
        }

        /// Renders the battle camera now (call at the end of a frame) into a free ring slot and writes it.
        void WriteShotsLive(Camera cam, string file, string what)
        {
            var target = shotsFrames[shotsNext];
            RenderShot(cam, target);
            WriteShotsTarget(target, file, what);
        }

        void WriteShotsTarget(RenderTexture target, string file, string what)
        {
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target;
                shotsPixels.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
            }
            finally { RenderTexture.active = previous; }
            File.WriteAllBytes(Path.Combine(shotsFolder, file), shotsPixels.EncodeToPNG());
            ShotsNote(file + "\t" + what);
            Debug.Log("[ShowroomShots] " + file + " - " + what);
        }

        static void ShotsNote(string line) => shotsIndex.AppendLine(line);

        static void WriteShotsIndex()
        {
            try
            {
                string folder = Path.Combine(SaveFolder, "showroomshots");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "index.txt"), shotsIndex.ToString());
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogException(error);
                shotsFailed = true;
            }
        }
    }
}
#endif
