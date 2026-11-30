#if GM_SANDBOX
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        sealed class HordeTest
        {
            const int Duration = 120, WindowSeconds = 30;
            readonly SandboxArena arena;
            readonly string folder = Path.Combine(SaveFolder, "hordetest");
            readonly List<(string path, DateTime previousWrite)> captures = new();
            readonly Window[] windows = new Window[(Duration + WindowSeconds - 1) / WindowSeconds];
            readonly StringBuilder report = new();
            Vector3 startPosition;
            Quaternion startRotation;
            float started, nextSample, captureDeadline;
            int weaponIndex, nextShot;
            string weapon;
            float playSpeed, captainAt;
            bool running, done, failed, capExceeded, idleFoe, excessSummoners;
            bool flurryBeforeCaptain, bonebreakerBeforeCaptain;

            sealed class Counts
            {
                internal int casts;
                internal readonly SortedDictionary<string, int> skips = new(StringComparer.Ordinal);
            }

            sealed class Window
            {
                internal int samples, kills, targetSum, aliveSum;
                internal int targetMin = int.MaxValue, aliveMin = int.MaxValue;
                internal readonly Dictionary<string, Counts> skills = new();
            }

            internal HordeTest(SandboxArena arena) => this.arena = arena;

            internal void Begin()
            {
                try
                {
                    Directory.CreateDirectory(folder);
                    startPosition = Hero.I.transform.position;
                    startRotation = Hero.I.transform.rotation;
                    playSpeed = Time.timeScale;
                    BeginWeapon();
                }
                catch (Exception e) { Fail(e); }
            }

            void BeginWeapon()
            {
                string id = weapons[weaponIndex];
                GM.I.EquipSandboxWeapon(id);
                if (Weapons.Current != WeaponType.Greatsword || !Hero.I || Hero.I.body?.WeaponOf != "sword_G")
                    throw new InvalidOperationException("Could not equip " + id);
                weapon = GearTable.Get(id).weaponType.ToString().ToLowerInvariant();
                captainAt = Duration >= Battle.SandboxCaptainSecond ? Battle.SandboxCaptainSecond :
                    weaponIndex == weapons.Length - 1 ? 90f : float.PositiveInfinity;
                if (weaponIndex > 0)
                {
                    var controller = Hero.I.GetComponent<CharacterController>();
                    controller.enabled = false;
                    Hero.I.transform.SetPositionAndRotation(startPosition, startRotation);
                    controller.enabled = true;
                    arena.battle.nav?.TickFlow(startPosition);
                }
                arena.battle.StartSandboxHorde(captainAt);
                Hero.I.ResetForBattle(Battle.Build.level);
                foreach (var skill in Battle.Build.skills) skill.cd = 0f;
                foreach (var row in arena.rows)
                {
                    row.casts = 0;
                }
                for (int i = 0; i < windows.Length; i++)
                {
                    windows[i] = new Window();
                    foreach (var row in arena.rows) windows[i].skills.Add(row.id, new Counts());
                }
                captures.Clear();
                capExceeded = idleFoe = excessSummoners = false;
                flurryBeforeCaptain = bonebreakerBeforeCaptain = false;
                started = Time.time;
                nextSample = nextShot = 0;
                running = true;
            }

            Window CurrentWindow()
            {
                float elapsed = Time.time - started;
                return running && elapsed < Duration ? windows[(int)(elapsed / WindowSeconds)] : null;
            }

            internal void Kill()
            {
                var w = CurrentWindow();
                if (w != null) w.kills++;
            }

            internal void Record(string id, string reason)
            {
                var w = CurrentWindow();
                if (w == null) return;
                var counts = w.skills[id];
                if (reason == null)
                {
                    counts.casts++;
                    if (!arena.battle.SandboxPeakArrived)
                    {
                        if (id == "rendingflurry") flurryBeforeCaptain = true;
                        if (id == "bonebreaker") bonebreakerBeforeCaptain = true;
                    }
                }
                else
                {
                    counts.skips.TryGetValue(reason, out int count);
                    counts.skips[reason] = count + 1;
                }
            }

            internal void Tick()
            {
                if (done) return;
                try
                {
                    float elapsed = Time.time - started;
                    if (running)
                    {
                        while (nextSample < Duration && elapsed >= nextSample)
                        {
                            Sample(windows[(int)(nextSample / WindowSeconds)]);
                            nextSample += .5f;
                        }
                        if (nextShot <= Duration && elapsed >= nextShot)
                        {
                            CapturePng(captures, Path.Combine(folder, $"{weapon}_h_{nextShot}.png"));
                            nextShot += 15;
                        }
                        if (elapsed < Duration || nextShot <= Duration) return;
                        running = false;
                        Time.timeScale = 0f;
                        captureDeadline = Time.realtimeSinceStartup + 10f;
                        return;
                    }
                    CheckCaptures(captures);
                    if (captures.Count > 0 && Time.realtimeSinceStartup < captureDeadline) return;
                    FinishWeapon();
                    if (++weaponIndex == weapons.Length) WriteAndQuit(report.ToString(), failed ? 1 : 0);
                    else
                    {
                        Time.timeScale = playSpeed;
                        BeginWeapon();
                    }
                }
                catch (Exception e) { Fail(e); }
            }

            void Sample(Window w)
            {
                int alive = arena.battle.SandboxLiving, target = arena.battle.SandboxMinimum;
                w.samples++;
                w.aliveSum += alive;
                w.targetSum += target;
                w.aliveMin = Mathf.Min(w.aliveMin, alive);
                w.targetMin = Mathf.Min(w.targetMin, target);
                capExceeded |= alive > 80;
                int summoners = 0;
                foreach (var e in Enemy.All)
                {
                    if (!e || !e.Alive) continue;
                    idleFoe |= e.WaitingTarget;
                    if (e.kind == EnemyKind.Necromancer) summoners++;
                }
                excessSummoners |= summoners > 2;
            }

            void FinishWeapon()
            {
                var b = arena.battle;
                if (weaponIndex > 0) report.AppendLine();
                report.AppendLine($"Knight horde test | {weapon} | auto | invincible");
                report.AppendLine("Living foes and director minimum sampled every 0.5 game seconds. The minimum goes to zero when the captain dies.");
                report.AppendLine($"Captain arrived: {b.SandboxPeakArrived}. Summoning casts that raised skeletons: {b.SandboxRaises}.");
                if (b.SandboxHordeBroken) report.AppendLine(FormattableString.Invariant($"Horde broken at {b.SandboxElapsed:F1} s."));
                int totalKills = 0;
                for (int i = 0; i < windows.Length; i++)
                {
                    var w = windows[i];
                    int start = i * WindowSeconds, end = Mathf.Min(Duration, start + WindowSeconds);
                    report.AppendLine().AppendLine(FormattableString.Invariant(
                        $"{start}–{end} s | target min/mean {w.targetMin}/{(double)w.targetSum / w.samples:F1} | alive min/mean {w.aliveMin}/{(double)w.aliveSum / w.samples:F1} | kills {w.kills}"));
                    totalKills += w.kills;
                    foreach (var row in arena.rows)
                    {
                        var counts = w.skills[row.id];
                        report.Append($"{row.name}\tcasts {counts.casts}\tskips");
                        if (counts.skips.Count == 0) report.Append(" none");
                        foreach (var skip in counts.skips) report.Append($"\t{skip.Key}={skip.Value}");
                        report.AppendLine();
                    }
                }
                foreach (var capture in captures) report.AppendLine("Missing screenshot: " + Path.GetFileName(capture.path));
                if (idleFoe) report.AppendLine("Observed a dormant foe.");
                if (excessSummoners) report.AppendLine("Observed more than two living summoners.");
                if (capExceeded) report.AppendLine("Observed more than 80 living foes.");
                if (!flurryBeforeCaptain) report.AppendLine("Rending Flurry never fired against the pre-captain horde.");
                if (!bonebreakerBeforeCaptain) report.AppendLine("Bonebreaker never fired against the pre-captain horde.");
                bool ok = !idleFoe && !excessSummoners && !capExceeded && captures.Count == 0 &&
                    b.SandboxPeakArrived == (captainAt <= Duration) && b.SandboxRaises > 0 &&
                    totalKills > 0 && flurryBeforeCaptain && bonebreakerBeforeCaptain;
                report.AppendLine(ok ? "PASS" : "FAIL");
                failed |= !ok;
            }

            void Fail(Exception error)
            {
                Debug.LogException(error);
                report.AppendLine("Horde test stopped: " + error.Message);
                WriteAndQuit(report.ToString(), 1);
            }

            void WriteAndQuit(string report, int code)
            {
                done = true;
                running = false;
                try { File.WriteAllText(Path.Combine(SaveFolder, "hordetest_summary.txt"), report); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogException(e);
                    code = 1;
                }
                Application.Quit(code);
            }
        }
    }
}
#endif
