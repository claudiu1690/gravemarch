#if GM_DEBUG && !GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gravemarch.Core
{
    /// -stormproof <output> -savedir <empty subdirectory of output>
    internal sealed class StormProof : MonoBehaviour
    {
        const string Locked = "Defeat the Pale Regent to open the Storm.";
        const string Opened = "The Storm has opened.";
        static readonly string[] Steps = { "Night and locked Storm", "Keep win and disk reload",
            "Select Storm", "Storm map and battle 1", "Clean exit" };

        internal static bool Active { get; private set; }
        StreamWriter report;
        string output, difficulty;
        int step;
        double deadline;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            if (Application.isEditor || !args.Contains("-stormproof")) return;
            try
            {
                string output = Path.GetFullPath(RegentEnding.Arg("-stormproof"));
                string save = Path.GetFullPath(RegentEnding.Arg("-savedir"));
                string parent = output.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                Require(save.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .StartsWith(parent, StringComparison.OrdinalIgnoreCase), "Put -savedir in a subdirectory of -stormproof.");
                Require(!AutoPilot.Requested() && args.Count(a => a.Equals("-savedir", StringComparison.OrdinalIgnoreCase)) == 1,
                    "Run -stormproof by itself with one -savedir.");
                Require(AutoPilot.OpenIsolatedSaveFolder(), "Use a physical save directory outside LocalLow.");
                Require(!Directory.EnumerateFileSystemEntries(save).Any(), "Use an empty -savedir.");

                var report = new StreamWriter(File.Open(Path.Combine(output, "storm_report.txt"), FileMode.CreateNew)) { AutoFlush = true };
                var go = new GameObject("Storm proof");
                DontDestroyOnLoad(go);
                var proof = go.AddComponent<StormProof>();
                proof.output = output;
                proof.report = report;
                Active = true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[StormProof] " + ex.Message);
                Environment.Exit(2); // Stop before Boot can access any save.
            }
        }

        IEnumerator Start()
        {
            deadline = Time.realtimeSinceStartupAsDouble + 150;
            Application.logMessageReceived += ReadDifficulty;
            using var run = Run();
            while (Active)
            {
                object instruction;
                try
                {
                    if (!run.MoveNext()) break;
                    instruction = run.Current;
                }
                catch (Exception ex)
                {
                    Finish(ex.Message);
                    yield break;
                }
                yield return instruction;
            }
            if (Active) Finish(null);
        }

        void Update()
        {
            if (Active && deadline > 0 && Time.realtimeSinceStartupAsDouble > deadline)
                Finish("Timed out in " + GameState.Flow);
        }

        IEnumerator<object> Run()
        {
            yield return new WaitUntil(() => Ready(FlowState.Title));
            GameRequests.StartNewGame();
            yield return new WaitUntil(() => Ready(FlowState.ChooseHero) && GM.I.HeroPicker && GM.I.HeroPicker.Ready);
            foreach (var wait in OpenKnightLoadout()) yield return wait;
            yield return new WaitForEndOfFrame();
            var knight = KnightCard();
            Require(!Button(knight, "Storm").IsInteractable(), "Storm was selectable on a fresh save.");
            VisibleTextPart(knight, Locked);
            Shot("01_storm_locked");
            Press(Button(knight, "MARCH"));
            yield return new WaitUntil(() => Ready(FlowState.MarchRoute));
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            var night = GM.I.campaign;
            Require(night.Tier == 1 && !night.StormOpen && Gear.EnemyTier == 1 && !MarchWaves.Storm, "The new campaign was not locked Night.");
            CheckMap("THE MARCH");
            Shot("02_night_map");
            Pass("Storm was locked in hero select and the Night map showed THE MARCH.");

            GM.I.JumpToAutotestStep(MarchRun.Steps - 1);
            yield return new WaitUntil(() => Ready(FlowState.Battle) && Battle.I && Battle.I.EndingTestTarget);
            Require(MarchRun.Current.Keep && !night.StormOpen, "The test did not reach the locked Night Keep.");
            var regent = Battle.I.EndingTestTarget.GetComponent<Enemy>();
            // The real hit path rejects damage during the Regent's spawn tell.
            yield return new WaitUntil(() => regent && regent.Alive && !regent.InTell && regent.state != Enemy.State.Rising);
            Require(Battle.I.EndingTestStrike(), "The finishing blow did not reach the Pale Regent.");
            while (!Ready(FlowState.MarchResult))
            {
                if (GameState.Flow == FlowState.LevelUp) GameRequests.ChooseCard(0);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            Require(GM.I.LastResult is { won: true } result && result.fieldLines.Contains(Opened) && night.StormOpen,
                "The Keep win did not open Storm and add the result line.");
            VisibleText(GM.I.MarchPage, Opened);
            Shot("03_keep_victory");
            var reloaded = Campaign.Load();
            Require(reloaded != null && reloaded.StormOpen && reloaded.Tier == 1 &&
                reloaded.march.finished && reloaded.march.cleared == MarchRun.Steps,
                "Reloading the campaign from disk lost the Keep win or Storm unlock.");
            Pass("The Regent's death opened Storm, the result showed the unlock, and the finished Night campaign reloaded with Storm open.");

            Press(Button(GM.I.MarchPage, "Main menu"));
            yield return new WaitUntil(() => Ready(FlowState.Title));
            GameRequests.StartNewGame();
            yield return new WaitUntil(() => Ready(FlowState.ChooseHero) && GM.I.HeroPicker && GM.I.HeroPicker.Ready);
            foreach (var wait in OpenKnightLoadout()) yield return wait;
            yield return new WaitForEndOfFrame();
            knight = KnightCard();
            var storm = Button(knight, "Storm");
            Require(storm.IsInteractable(), "The Loadout screen still locked Storm after the Keep win.");
            VisibleTextPart(knight, "Storm: tougher foes. Elite battles give Domain points.");
            Shot("04_storm_unlocked");
            Press(storm);
            yield return null;
            yield return new WaitForEndOfFrame();
            knight = KnightCard(); // the screen rebuilds on a difficulty pick
            VisibleTextPart(knight, "Tougher foes. More elite battles. A captain in every last wave.");
            Shot("05_storm_selected");
            Press(Button(knight, "MARCH"));
            yield return new WaitUntil(() => Ready(FlowState.MarchRoute));
            Require(GM.I.campaign.Tier == 2 && GM.I.campaign.StormOpen && Gear.Tier == 2 && Gear.EnemyTier == 2 && MarchWaves.Storm,
                "The selected campaign did not start as unlocked Storm with tier-2 gear and waves.");
            Pass("The real Storm button selected tier 2. Campaign, gear, enemies and waves all use Storm.");

            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            CheckMap("STORM");
            Shot("06_storm_map");
            GM.I.MarchMapView.Pick(MarchRun.AvailableSlot(0, 0));
            yield return new WaitUntil(() => Ready(FlowState.Battle) && Battle.I && Battle.I.MarchWaveResults.Count > 0);
            var battle = Battle.I;
            float start = battle.time;
            yield return new WaitUntil(() => !battle || GameState.Flow != FlowState.Battle || battle.time - start >= 5f);
            yield return new WaitForEndOfFrame();
            Require(battle && Ready(FlowState.Battle) && Hero.I && !Hero.I.Dead && MarchRun.Current.Line == 1,
                "Storm battle 1 did not remain playable for five seconds.");
            var tuning = MarchWaves.Current;
            int density = Mathf.RoundToInt(tuning.waves[0].density * MarchWaves.StormDensity);
            var wave = battle.MarchWaveResults[0];
            string expected = FormattableString.Invariant($"[Difficulty] line=1 hpMul={tuning.health * MarchWaves.StormHealth:F2} dmgMul={tuning.damage * MarchWaves.StormDamage:F2} density={density}");
            Require(difficulty == expected && wave.densityTarget == density && wave.spawns > 0,
                $"Expected {expected} and live spawns, got {difficulty ?? "no Difficulty log"}, density {wave.densityTarget}, spawns {wave.spawns}.");
            var heading = GMUIRoot.Instance.battle.provinceLabel;
            Require(heading.text.EndsWith(" · Storm", StringComparison.Ordinal), "The battle HUD did not show Storm.");
            CheckFit(heading, singleLine: true);
            Shot("07_storm_battle1");
            Pass(FormattableString.Invariant($"{difficulty}, {wave.spawns} enemies spawned, {battle.time - start:F1} s played. Map and HUD showed Storm."));
        }

        static bool Ready(FlowState flow) => GM.I && !GM.I.LoadingScene && GameState.Flow == flow;

        // C6: the hall opens on step 1 (hero select); DIFFICULTY and MARCH live on step 2, the Knight-Marshal's Loadout
        // screen. Opens it from step 1 and waits for its input to go live.
        static IEnumerable<object> OpenKnightLoadout()
        {
            yield return new WaitUntil(() => GMHeroStep.Current && GMHeroStep.Current.Ready);
            GM.I.HeroPicker.Choose(0);
            GM.I.HeroPicker.OpenLoadout(0);
            yield return new WaitUntil(() => GMLoadoutScreen.Current && GMLoadoutScreen.Current.Ready);
        }

        // Step 2 for the Knight-Marshal: the band with DIFFICULTY (Night, Storm and its sentence) and MARCH.
        static Transform KnightCard()
        {
            var screen = GMLoadoutScreen.Current;
            Require(screen && screen.HeroIndex == 0, "The Knight-Marshal's Loadout screen was not open.");
            return screen.ScreenRoot;
        }

        // A label that holds the words (the step 2 sentences keep their last two words together with a no-break space).
        static TMP_Text VisibleTextPart(Transform root, string expected) => root.GetComponentsInChildren<TMP_Text>()
            .First(t => t.isActiveAndEnabled && t.text.Replace('\u00A0', ' ').Contains(expected));

        static GMMenuButton Button(Transform root, string name) => root.GetComponentsInChildren<GMMenuButton>()
            .Single(button => button.name == name);

        static void Press(GMMenuButton button)
        {
            Require(button.IsInteractable(), button.name + " was not interactable.");
            button.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
        }

        static void CheckMap(string expected)
        {
            var header = GM.I.MarchPage.GetComponentsInChildren<RectTransform>().Single(t => t.name == "March progress");
            CheckFit(VisibleText(header, expected), singleLine: true);
            Require(!header.GetComponentsInChildren<TMP_Text>().Any(t => t.text == (expected == "STORM" ? "THE MARCH" : "STORM")),
                "The map header had both difficulty labels.");
        }

        static TMP_Text VisibleText(Transform root, string expected) => root.GetComponentsInChildren<TMP_Text>()
            .Single(t => t.isActiveAndEnabled && t.text == expected);

        static void CheckFit(TMP_Text label, bool singleLine)
        {
            label.ForceMeshUpdate();
            Require(!label.isTextOverflowing && !label.isTextTruncated && (!singleLine || label.textInfo.lineCount == 1),
                "Text overflowed: " + label.text);
        }

        void ReadDifficulty(string message, string stack, LogType type)
        {
            if (message.StartsWith("[Difficulty] line=1 ", StringComparison.Ordinal)) difficulty = message;
        }

        void Shot(string name)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            Require(frame && frame.width > 0 && frame.height > 0, "Could not capture " + name);
            try
            {
                using var png = File.Open(Path.Combine(output, name + ".png"), FileMode.CreateNew);
                byte[] bytes = frame.EncodeToPNG();
                png.Write(bytes, 0, bytes.Length);
                report.WriteLine($"  {name}.png ({frame.width}x{frame.height})");
            }
            finally { Destroy(frame); }
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        void Pass(string detail) => Write("PASS", detail);

        void Write(string status, string detail)
        {
            string line = $"{status} {step + 1}. {Steps[step]} — {detail}";
            step++;
            report.WriteLine(line);
            Debug.Log("[StormProof] " + line);
        }

        void Finish(string error)
        {
            Active = false;
            Application.logMessageReceived -= ReadDifficulty;
            try
            {
                if (error != null)
                {
                    Write("FAIL", error);
                    while (step < Steps.Length - 1) Write("FAIL", "Blocked by the earlier failure.");
                }
                Pass(error == null ? "Quitting with exit code 0." : "Quitting with exit code 2.");
                report.Dispose();
            }
            finally { Application.Quit(error == null ? 0 : 2); }
        }
    }
}
#endif
