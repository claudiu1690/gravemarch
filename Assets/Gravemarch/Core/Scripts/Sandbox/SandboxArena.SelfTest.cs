#if GM_SANDBOX
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        static void CapturePng(List<(string path, DateTime previousWrite)> captures, string path)
        {
            captures.Add((path, File.GetLastWriteTimeUtc(path)));
            ScreenCapture.CaptureScreenshot(path);
        }

        static void CheckCaptures(List<(string path, DateTime previousWrite)> captures)
        {
            // A previous run can leave the same filenames. Wait for this run's
            // writes to change and close, including the last frame before quit.
            for (int i = captures.Count - 1; i >= 0; i--)
            {
                var (path, previousWrite) = captures[i];
                if (File.GetLastWriteTimeUtc(path) == previousWrite) continue;
                try
                {
                    using var png = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
                    if (png.Length > 0) captures.RemoveAt(i);
                }
                catch (IOException) { /* Screenshot writer still owns the file. */ }
            }
        }

        sealed class SelfTest
        {
            const int PhaseSeconds = 60, ShotInterval = 5, CaptainSecond = 20;
            readonly SandboxArena arena;
            readonly string shotFolder = Path.Combine(SaveFolder, "selftest");
            readonly StringBuilder summary = new("Knight sandbox self-test (game seconds)\n");
            readonly Dictionary<string, Sample> samples = new();
            readonly List<(string path, DateTime previousWrite)> captures = new();
            int phase = -1, nextShot = ShotInterval;
            string weapon, captainStatus;
            float started, captureDeadline;
            float? captainShotAt;
            bool captainCaptured, failed, done;

            internal SelfTest(SandboxArena arena) => this.arena = arena;

            sealed class Sample
            {
                internal int casts;
                internal float last, maxGap;
                internal double totalGap;
                internal readonly SortedDictionary<string, int> skips = new(StringComparer.Ordinal);

                internal void Record(float now, string reason)
                {
                    if (reason != null)
                    {
                        skips.TryGetValue(reason, out int count);
                        skips[reason] = count + 1;
                        return;
                    }
                    if (casts > 0)
                    {
                        float gap = now - last;
                        totalGap += gap;
                        maxGap = Mathf.Max(maxGap, gap);
                    }
                    last = now;
                    casts++;
                }
            }

            internal void Record(string id, string reason)
            {
                float now = Time.time;
                if (now - started <= PhaseSeconds && samples.TryGetValue(id, out var sample))
                    sample.Record(now, reason);
            }

            internal void Tick()
            {
                if (done) return;
                try
                {
                    // CaptureScreenshot reads the rendered frame. Leave the outgoing
                    // weapon equipped through its last shot, even if a gesture at
                    // the end of the 60 s sample puts its screenshot just beyond it.
                    bool awaitingCaptain = captainShotAt.HasValue && !captainCaptured;
                    if (phase < weapons.Length && (phase < 0 || nextShot > PhaseSeconds && !awaitingCaptain))
                    {
                        if (phase >= 0) EndPhase();
                        if (++phase < weapons.Length) BeginPhase();
                        else captureDeadline = Time.realtimeSinceStartup + 10f;
                    }
                    if (phase == weapons.Length) FinishWhenSaved();
                    else TickPhase();
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    summary.AppendLine("Self-test stopped: " + error.Message);
                    WriteSummaryAndQuit(1);
                }
            }

            void BeginPhase()
            {
                if (phase == 0) Directory.CreateDirectory(shotFolder);
                string id = weapons[phase];
                GM.I.EquipSandboxWeapon(id);
                if (Weapons.Current != WeaponType.Greatsword || !Hero.I || Hero.I.body?.WeaponOf != "sword_G")
                    throw new InvalidOperationException("Self-test could not equip " + id);
                weapon = GearTable.Get(id).weaponType.ToString().ToLowerInvariant();
                foreach (var row in arena.rows)
                    if (row.id != "weapon") samples.Add(row.id, new Sample());
                started = Time.time;
                nextShot = ShotInterval;
                captainStatus = null;
                captainShotAt = null;
                captainCaptured = false;
                arena.Respawn();
            }

            void TickPhase()
            {
                float now = Time.time;
                float elapsed = now - started;
                if (captainStatus == null && elapsed >= CaptainSecond)
                {
                    arena.SpawnCaptain();
                    captainStatus = arena.status;
                }
                // The arena has just ticked the captain. A living captain playing
                // the summon clip distinguishes the gesture from a posthumous call.
                if (!captainShotAt.HasValue && arena.battle.SandboxCaptainSummoning)
                    captainShotAt = now + 1f;
                if (!captainCaptured && now >= captainShotAt)
                {
                    Capture("captain");
                    captainCaptured = true;
                }
                if (nextShot <= PhaseSeconds && elapsed >= nextShot)
                {
                    Capture(nextShot.ToString(CultureInfo.InvariantCulture));
                    nextShot += ShotInterval;
                }
            }

            void Capture(string suffix)
            {
                string path = Path.Combine(shotFolder, weapon + "_" + suffix + ".png");
                CapturePng(captures, path);
            }

            void EndPhase()
            {
                summary.AppendLine().AppendLine(weapon);
                if (!captainCaptured)
                {
                    failed = true;
                    summary.AppendLine("Missing captain screenshot. " + captainStatus + ". No summon gesture observed.");
                }
                summary.AppendLine("skill\tcasts\tmean_gap_s\tmax_gap_s\tcooldown\tskip counts");
                foreach (var row in arena.rows)
                {
                    if (!samples.TryGetValue(row.id, out var sample)) continue;
                    string gaps = sample.casts < 2 ? "n/a\tn/a" : FormattableString.Invariant(
                        $"{sample.totalGap / (sample.casts - 1):F3}\t{sample.maxGap:F3}");
                    string cooldown = row.id switch
                    {
                        "cleave" => $"{SkillTracks.CleaveEvery(row.skill)} swings",
                        "harvest" => $"{SkillTracks.HarvestNeed(row.skill)} kills",
                        _ => FormattableString.Invariant($"{SkillTracks.Every(row.skill):0.###} s")
                    };
                    summary.Append($"{row.name}\t{sample.casts}\t{gaps}\t{cooldown}");
                    if (sample.skips.Count == 0) summary.Append("\tnone");
                    foreach (var skip in sample.skips) summary.Append($"\t{skip.Key}={skip.Value}");
                    summary.AppendLine();
                }
                samples.Clear();
            }

            void FinishWhenSaved()
            {
                CheckCaptures(captures);
                if (captures.Count > 0 && Time.realtimeSinceStartup < captureDeadline) return;
                foreach (var capture in captures)
                    summary.AppendLine("Screenshot not saved: " + Path.GetFileName(capture.path));
                WriteSummaryAndQuit(failed || captures.Count > 0 ? 1 : 0);
            }

            void WriteSummaryAndQuit(int exitCode)
            {
                done = true;
                try { File.WriteAllText(Path.Combine(SaveFolder, "selftest_summary.txt"), summary.ToString()); }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    Debug.LogException(error);
                    exitCode = 1;
                }
                Application.Quit(exitCode);
            }
        }
    }
}
#endif
