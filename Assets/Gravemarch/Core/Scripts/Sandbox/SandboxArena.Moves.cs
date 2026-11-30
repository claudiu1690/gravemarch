#if GM_SANDBOX
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        const string AxeItem = "headsmans_axe";
        internal const string ThrustUnavailable = "Not with this weapon";
        bool thrustStandIn = true, moveTest;

        internal bool ThrustDisabled(string skill, WeaponType weapon) =>
            !thrustStandIn && skill == "markingthrust" && weapon is WeaponType.Axe or WeaponType.Mace;

        string ThrustToggleText => "N  Thrust on axe/mace: " + (thrustStandIn ? "stand-in" : "off");

        string MoveSkipText(Row row) => ThrustDisabled(row.id, Weapons.Current) ? ThrustUnavailable :
            row.lastSkip == ThrustUnavailable ? "—" : row.lastSkip;

        void HandleMoveKeys(Keyboard keyboard)
        {
            if (keyboard.digit4Key.wasPressedThisFrame) GM.I.EquipSandboxWeapon(AxeItem);
            if (keyboard.nKey.wasPressedThisFrame) thrustStandIn = !thrustStandIn;
        }

        void StartMoveTest()
        {
            moveTest = true;
            Application.runInBackground = true;
            Hero.I.autopilot = true;
            Hero.I.intent.Clear();
            StartCoroutine(RunMoveTest());
        }

        IEnumerator RunMoveTest()
        {
            var report = new StringBuilder("weapon\tskill\tclip\tcast_start_s\tcontact_time_s\tclip_contact_s\n");
            int originalRate = Time.captureFramerate;
            int exitCode = 0;
            Time.captureFramerate = 60;
            var trials = MoveTestFrames(report);
            try
            {
                while (true)
                {
                    object frame;
                    try
                    {
                        if (!trials.MoveNext()) break;
                        frame = trials.Current;
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                        report.AppendLine("# " + e.Message);
                        exitCode = 1;
                        break;
                    }
                    yield return frame;
                }
            }
            finally { Time.captureFramerate = originalRate; }

            try { File.WriteAllText(Path.Combine(SaveFolder, "movetest.txt"), report.ToString()); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogException(e);
                exitCode = 1;
            }
            Application.Quit(exitCode);
        }

        IEnumerator MoveTestFrames(StringBuilder report)
        {
            const int skillCount = 7;
            var items = new[] { weapons[0], AxeItem, weapons[2], weapons[1] };
            string folder = Path.Combine(SaveFolder, "movetest");
            Directory.CreateDirectory(folder);
            var hero = Hero.I;
            var character = hero.GetComponent<CharacterController>();
            var start = hero.transform.position;
            var facing = hero.transform.rotation;
            var endOfFrame = new WaitForEndOfFrame();
            int failures = 0;
            battle.ClearSandboxFoes();

            foreach (string item in items)
            {
                GM.I.EquipSandboxWeapon(item);
                var type = GearTable.Get(item).weaponType;
                if (Gear.Worn(GearSlot.Weapon)?.id != item || Weapons.Current != type)
                    throw new InvalidOperationException("Move test could not equip " + item);
                string weapon = type.ToString().ToLowerInvariant();
                for (int i = 0; i < skillCount; i++)
                {
                    var row = rows[i];
                    string name = weapon + "_" + row.id;
                    status = "Move test · " + row.name;
                    row.lastSkip = "—";
                    var deadline = Time.time + 8f;
                    while (hero.state != Hero.State.Free || Enemy.All.Count > 0)
                    {
                        if (Time.time >= deadline) throw new InvalidOperationException(name + ": arena did not clear");
                        yield return null;
                    }
                    character.enabled = false;
                    hero.transform.SetPositionAndRotation(start, facing);
                    character.enabled = true;
                    yield return new WaitForSeconds(.25f); // Refresh the nav flow after returning from Leap.
                    if (!battle.SpawnMoveTestFoes(hero.transform, row.id == "headsmansleap"))
                        throw new InvalidOperationException(name + ": could not place six foes in front of the Knight");
                    yield return null; // Let the horde add the new foes to its query grid.
                    hero.SandboxFire(row.skill);
                    yield return endOfFrame;

                    // A manual request starts on Hero.Update. At end of frame its animated pose is ready.
                    deadline = Time.time + 5f;
                    while (!hero.MoveTestCasting(row.skill) && hero.queuedTechnique == row.skill && Time.time < deadline)
                        yield return endOfFrame;
                    if (hero.queuedTechnique == row.skill)
                        throw new InvalidOperationException(name + ": cast request timed out");
                    if (hero.MoveTestCasting(row.skill))
                    {
                        string clip = hero.TechniqueClipKey;
                        float castStart = hero.MoveTestCastStart, contact = hero.MoveTestClipContact;
                        float windUpAt = Mathf.Lerp(hero.TechniqueClipTime, contact, .5f);
                        var take = hero.CurrentTake;
                        float lastContact = take.more.Length > 0 ? take.more[take.more.Length - 1] : contact;
                        float followAt = Mathf.Min(Library.AnimClip(clip).length - .06f, lastContact + .15f);
                        int frame = 1;
                        deadline = Time.time + 5f;
                        while (hero.MoveTestCasting(row.skill) && Time.time < deadline && frame <= 3)
                        {
                            float pose = hero.TechniqueClipTime;
                            bool landed = hero.PreviousTechniqueHit >= castStart;
                            bool ready = frame switch
                            {
                                1 => !landed && pose >= windUpAt,
                                2 => landed,
                                _ => pose >= followAt
                            };
                            if (ready) CaptureMoveFrame(Path.Combine(folder, $"{name}_{frame++}.png"));
                            yield return endOfFrame;
                        }

                        string landedAt = hero.PreviousTechniqueHit >= castStart ?
                            FormattableString.Invariant($"{hero.PreviousTechniqueHit:F4}") : "n/a";
                        report.AppendLine(FormattableString.Invariant(
                            $"{weapon}\t{row.id}\t{clip}\t{castStart:F4}\t{landedAt}\t{contact:F4}"));
                        if (frame != 4)
                        {
                            failures++;
                            report.AppendLine($"# {name}: captured {frame - 1}/3 frames, last skip {row.lastSkip}");
                        }
                    }
                    else
                    {
                        failures++;
                        report.AppendLine($"{weapon}\t{row.id}\tn/a\tn/a\tn/a\tn/a");
                        report.AppendLine($"# {name}: cast did not start, last skip {row.lastSkip}");
                    }

                    yield return new WaitForSeconds(1.2f); // Finish any delayed cuts before clearing the targets.
                    foreach (var foe in Enemy.All.ToArray()) Horde.I.Despawn(foe);
                }
            }
            if (failures > 0)
                throw new InvalidOperationException($"Move test failed {failures} of {items.Length * skillCount} trials");
        }

        static void CaptureMoveFrame(string path)
        {
            var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            if (!screenshot) throw new IOException("Could not capture " + path);
            try { File.WriteAllBytes(path, screenshot.EncodeToPNG()); }
            finally { Destroy(screenshot); }
        }
    }

    public partial class Hero
    {
        internal bool MoveTestCasting(OwnedSkill skill) => TechniqueCast && castSkill == skill;
        internal float MoveTestCastStart => atkStart;
        internal float MoveTestClipContact => curHitAt;
    }

    public partial class Battle
    {
        internal bool SpawnMoveTestFoes(Transform hero, bool leap)
        {
            var positions = new Vector3[6];
            for (int turn = 0; turn < 12; turn++)
            {
                var rotation = Quaternion.Euler(0f, turn * 30f, 0f) * hero.rotation;
                var forward = rotation * Vector3.forward;
                int i = 0;
                for (; i < positions.Length; i++)
                {
                    var offset = new Vector3((i % 3 - 1) * .8f, 0f, (leap ? 5f : 1.65f) + i / 3 * .8f);
                    var point = hero.position + rotation * offset;
                    if (!SandboxSpot(point, out var spot) || Flat(spot - point).sqrMagnitude > .16f ||
                        !nav.Clear(hero.position, spot)) break;
                    positions[i] = spot;
                }
                if (i != positions.Length) continue;
                hero.rotation = rotation;
                foreach (var point in positions)
                {
                    var foe = horde.Spawn(kHorde, point, Quaternion.LookRotation(-forward), false, HpMul(), DmgMul());
                    if (!foe) return false;
                    foe.held = true;
                }
                return true;
            }
            return false;
        }
    }
}
#endif
