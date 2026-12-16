using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class LordSigilTest
    {
#if GM_SANDBOX
        internal static readonly bool Requested = false;
#else
        internal static readonly bool Requested = Array.Exists(Environment.GetCommandLineArgs(),
            arg => arg.Equals("-lordsigiltest", StringComparison.OrdinalIgnoreCase));
#endif
        internal static string DirectoryPath { get; private set; }
        static Domain domain;

        internal static bool Configure()
        {
            try
            {
                string value = GMMapUi.Argument("-lordsigiltest");
                domain = (value?.ToLowerInvariant() ?? "bone") switch
                {
                    "bone" => Domain.Bone,
                    "frost" => Domain.Frost,
                    "hex" => Domain.Hex,
                    "blood" => Domain.Blood,
                    "iron" => Domain.Iron,
                    _ => throw new ArgumentException("Expected bone, frost, hex, blood or iron.")
                };
                if (ReviewFlags.LordDuel)
                    throw new ArgumentException("The named-wave test is incompatible with -lordduel.");
                string folder = GMMapUi.Argument("-lordsigildir");
                if (string.IsNullOrWhiteSpace(folder))
                    throw new ArgumentException("Supply -lordsigildir <screenshot directory>.");
                DirectoryPath = Directory.CreateDirectory(Path.GetFullPath(folder)).FullName;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[LordSigilTest] " + ex.Message);
                return false;
            }
        }

        internal static void SetFirstOpponent(MarchRun.Checkpoint run)
        {
            var field = MarchRun.TerritoryAt(run, 0, 0);
            field.domain = domain;
            field.cinder = domain is Domain.Hex or Domain.Blood;
            field.lord = domain switch
            {
                Domain.Frost => "Hrimgar the Pale Warden",
                Domain.Hex => "Ysolde of the Black Verdict",
                Domain.Blood => "Brand the Reeve",
                Domain.Iron => "Kord Ironoath",
                _ => "Vael Marrowcrown"
            };
            field.runeId = RuneBook.ForLord(field.lord)?.Id;
        }

    }

    public partial class Battle
    {
        float sigilTestStart = -1f, lastSigil = -1f, lastSpecial = -1f, smallestGap = float.PositiveInfinity;
        int sigilCasts, sigilSpecials, pendingSigilShots;
        bool sigilTestFinished;

        void TickLordSigilTest()
        {
            var hero = Hero.I;
            if (wave == 0)
            {
                hero.autopilot = true;
                hero.intent.Clear();
                PrepareMarchRoster();
                StartWave(WaveCount);
                var spot = hero.transform.position + hero.transform.forward * 3f;
                if (nav != null && nav.Snap(spot, 2f, out var snapped)) spot = snapped;
                spot.y = Horde.GroundY(spot, hero.transform.position.y);
                var foe = SpawnMarchEnemy(MarchNamedKind, spot, Look(spot), true);
                if (!foe)
                {
                    Debug.LogError("[LordSigilTest] Failed to spawn the Lord.");
                    Application.Quit(2);
                    return;
                }
                EnterNamedMarchFoe(foe);
                RecordMarchSpawn(foe, MarchRole.Named);
            }

            var offset = hero.transform.position - lord.Pos;
            offset.y = 0f;
            if (offset.sqrMagnitude > 16f)
            {
                var target = lord.Pos + offset.normalized * 3f;
                target.y = Horde.GroundY(target, lord.Pos.y);
                hero.transform.position = target;
            }
            if (sigilTestStart < 0f && lord.state != Enemy.State.Rising) sigilTestStart = Time.time;
            if (sigilTestStart < 0f || Time.time - sigilTestStart < 50f || sigilTestFinished) return;
            sigilTestFinished = true;
            StartCoroutine(FinishSigilTest());
        }

        IEnumerator FinishSigilTest()
        {
            while (pendingSigilShots > 0) yield return null;
            float gap = float.IsPositiveInfinity(smallestGap) ? -1f : smallestGap;
            Debug.Log(FormattableString.Invariant($"[LordSigilTest] done casts={sigilCasts} specials={sigilSpecials} min_gap_s={gap:F3}"));
            Application.Quit();
        }

        internal void SigilTestTell()
        {
            if (!sigilTestFinished) StartCoroutine(CaptureSigilFrame(Time.time));
        }

        internal void SigilTestRelease()
        {
            if (sigilTestFinished) return;
            lastSigil = Time.time;
            sigilCasts++;
            if (lastSpecial >= 0f) smallestGap = Mathf.Min(smallestGap, lastSigil - lastSpecial);
            StartCoroutine(CaptureSigilFrame(lastSigil + .4f));
            StartCoroutine(CaptureSigilFrame(lastSigil + 1f));
        }

        internal void SigilTestSpecial()
        {
            if (sigilTestFinished) return;
            lastSpecial = Time.time;
            sigilSpecials++;
            if (lastSigil >= 0f) smallestGap = Mathf.Min(smallestGap, lastSpecial - lastSigil);
        }

        IEnumerator CaptureSigilFrame(float at)
        {
            pendingSigilShots++;
            while (Time.time < at) yield return null;
            yield return new WaitForEndOfFrame();
            string t = (at - sigilTestStart).ToString("F3", CultureInfo.InvariantCulture);
            Texture2D frame = null;
            try
            {
                frame = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(LordSigilTest.DirectoryPath, $"lordsigil_{t}.png"), frame.EncodeToPNG());
            }
            catch (Exception ex)
            {
                Debug.LogError("[LordSigilTest] Screenshot failed: " + ex.Message);
                Application.Quit(2);
            }
            finally
            {
                if (frame) Destroy(frame);
                pendingSigilShots--;
            }
        }
    }
}
