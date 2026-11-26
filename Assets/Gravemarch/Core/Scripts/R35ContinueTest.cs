#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 35 (Core A), test players only: the "quit mid-cinematic, then Continue" proof of the Regent ending.
    ///   -endingcontinue <dir> -savedir <test save>   presses Continue on the title (as the button does), waits for the map or
    ///   the pending result, logs the receipt / Keep / three choices, takes a shot, keeps the first piece (as the button does),
    ///   logs the gear file and the receipt again, then quits. Run it twice: the first run must offer the three pieces once,
    ///   the second none, with the kept piece in the gear file exactly once.
    internal sealed class R35ContinueTest : MonoBehaviour
    {
        string dir; readonly List<string> lines = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (Application.isEditor || !Environment.GetCommandLineArgs().Contains("-endingcontinue")) return;
            if (string.IsNullOrWhiteSpace(RegentEnding.Arg("-savedir"))) { Debug.LogError("[R35ContinueTest] needs -savedir"); Environment.Exit(2); }
            var go = new GameObject("R35 continue test"); DontDestroyOnLoad(go); go.AddComponent<R35ContinueTest>();
        }

        void L(string s) { lines.Add($"{Time.realtimeSinceStartup,7:0.00}  {s}"); Debug.Log("[R35ContinueTest] " + s); }

        IEnumerator Start()
        {
            dir = Path.GetFullPath(RegentEnding.Arg("-endingcontinue")); Directory.CreateDirectory(dir);
            double deadline = Time.realtimeSinceStartupAsDouble + 150;
            while (!GM.I || !GM.I.QuickReady || GameState.Flow != FlowState.Title) { if (Time.realtimeSinceStartupAsDouble > deadline) { Finish("timed out on the title"); yield break; } yield return null; }
            var before = RegentEndingReceipt.Read();
            L($"save {Campaign.SavePath}; receipt before: {(before == null ? "none" : $"pending {before.pending}, offers {before.offers?.Count ?? 0} [{string.Join(", ", before.offers?.Select(p => p.uid) ?? new string[0])}], paid {before.paid?.Count ?? 0}")}");
            yield return new WaitForSecondsRealtime(1f);
            GameRequests.ContinueGame();
            while (GameState.Flow != FlowState.Result && GameState.Flow != FlowState.ConquestMap) { if (Time.realtimeSinceStartupAsDouble > deadline) { Finish("timed out after Continue in " + GameState.Flow); yield break; } yield return null; }
            yield return new WaitForSecondsRealtime(2.5f);
            var boss = GM.I.campaign.provinces.FirstOrDefault(p => p.stronghold);
            var map = FindAnyObjectByType<ConquestMap>();
            L($"after Continue: flow {GameState.Flow}; Keep held (campaign) {boss?.held}, paid {boss?.endClaimed}; map Keep held {(map && map.Stronghold ? map.Stronghold.Held.ToString() : "-")}; choices offered {GameState.SpoilsChoice?.Count ?? 0} [{string.Join(", ", GameState.SpoilsChoice?.Select(v => v.uid) ?? new string[0])}]");
            Shot("cont_a_after_continue");
            yield return new WaitForSecondsRealtime(0.5f);
            if (GameState.SpoilsChoice != null && GameState.SpoilsChoice.Count > 0)
            {
                string uid = GameState.SpoilsChoice[0].uid;
                GameRequests.ChooseSpoil(0);
                yield return new WaitForSecondsRealtime(1.5f);
                L($"kept piece 0 ({uid}): in gear {Gear.Find(uid) != null}, times in the gear file {Count(uid)}; choices left {GameState.SpoilsChoice?.Count ?? 0}");
                Shot("cont_b_after_choice");
                yield return new WaitForSecondsRealtime(0.5f);
            }
            var after = RegentEndingReceipt.Read();
            L($"receipt after: {(after == null ? "none" : $"pending {after.pending}, offers {after.offers?.Count ?? 0}, paid [{string.Join(", ", after.paid ?? new List<string>())}]")}");
            if (after?.paid != null) foreach (var id in after.paid) L($"  paid {id}: in the gear file {Count(id)} time(s)");
            if (before?.offers != null) foreach (var p in before.offers) L($"  offer {p.uid}: in the gear file {Count(p.uid)} time(s)");
            Finish("done");
        }

        static int Count(string uid)
        {
            if (string.IsNullOrEmpty(uid) || !File.Exists(Gear.SavePath)) return 0;
            string s = File.ReadAllText(Gear.SavePath); int n = 0, i = 0;
            while ((i = s.IndexOf("\"" + uid + "\"", i, StringComparison.Ordinal)) >= 0) { n++; i++; }
            return n;
        }

        void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));

        void Finish(string why)
        {
            L(why);
            File.WriteAllLines(Path.Combine(dir, "continue_log.txt"), lines);
            StartCoroutine(Quit());
        }
        IEnumerator Quit() { yield return new WaitForSecondsRealtime(1f); Application.Quit(0); }
    }
}
#endif
