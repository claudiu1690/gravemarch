using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        internal static string IsolatedSaveFolder { get; private set; }

        internal static bool OpenIsolatedSaveFolder()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                int index = Array.FindIndex(args, a => string.Equals(a, "-savedir", StringComparison.OrdinalIgnoreCase));
                if (index < 0 || index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]) ||
                    args[index + 1].StartsWith("-", StringComparison.Ordinal))
                    throw new ArgumentException("Supply -savedir <test directory> with -autotest.");

                string folder = Path.GetFullPath(args[index + 1]);
                string owner = WithSeparator(Application.persistentDataPath);
                string destination = WithSeparator(folder);
                if (destination.StartsWith(owner, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("-savedir must be outside the player save directory.");
#if GM_SANDBOX
                if (destination.StartsWith(WithSeparator(SandboxArena.DefaultSaveFolder), StringComparison.OrdinalIgnoreCase))
                    throw new IOException("-savedir must be outside the sandbox save directory.");
#endif
                for (var entry = new DirectoryInfo(folder); entry != null; entry = entry.Parent)
                    if (entry.Exists && (entry.Attributes & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("Pass the physical path to -savedir instead of a linked directory.");

                const string campaignFile = "gravemarch_save.json", gearFile = "gravemarch_gear.json";
                foreach (string name in new[] { campaignFile, gearFile, Path.ChangeExtension(campaignFile, "regent-ending.json"),
                    Path.ChangeExtension(campaignFile, "knight.json"), Path.ChangeExtension(campaignFile, "sorcerer.json") })
                {
                    RejectLinkedSave(Path.Combine(folder, name));
                    RejectLinkedSave(Path.Combine(folder, name + ".tmp"));
                }
                Directory.CreateDirectory(folder);
                IsolatedSaveFolder = folder;
                Campaign.SavePathOverride = Path.Combine(folder, campaignFile);
                Gear.SavePathOverride = Path.Combine(folder, gearFile);
                Debug.Log("[AutoPilot] test save folder " + folder);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[AutoPilot] " + ex.Message);
                return false;
            }

            static string WithSeparator(string path) =>
                Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            static void RejectLinkedSave(string path)
            {
                try
                {
                    if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("-savedir contains a linked save file: " + Path.GetFileName(path));
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
        }

        // Unity otherwise stops a failing nested coroutine without writing the report or quitting the player.
        IEnumerator RunWithReport(IEnumerator run)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(run);
            try
            {
                while (stack.Count > 0)
                {
                    object instruction;
                    try
                    {
                        var current = stack.Peek();
                        if (!current.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                        instruction = current.Current;
                        if (instruction is IEnumerator nested) { stack.Push(nested); continue; }
                    }
                    catch (Exception ex)
                    {
                        while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
                        Debug.LogException(ex);
                        FinishPlayerTest();
                        yield break;
                    }
                    yield return instruction;
                }
            }
            finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
        }

        void FinishPlayerTest()
        {
            try { Report(); }
            catch (Exception ex) { Debug.LogException(ex); }
            finally { Application.Quit(errors.Count == 0 ? 0 : 2); }
        }

        static void RequireFlow(FlowState expected)
        {
            if (GameState.Flow != expected || GM.I.LoadingScene)
                throw new InvalidOperationException($"Expected {expected}, reached {GameState.Flow}.");
        }

        IEnumerator PlayPlayerMarch()
        {
            var gm = GM.I;
            Hero.AutoAim = true;
            int step = 1;
            if (Environment.GetCommandLineArgs().Contains("-autotestStep") &&
                (!int.TryParse(Arg("-autotestStep"), out step) || step < 1 || step > MarchRun.Route.Length))
                throw new ArgumentException($"-autotestStep must be between 1 and {MarchRun.Route.Length}.");

            yield return WaitFlow(FlowState.MarchRoute, 90f);
            RequireFlow(FlowState.MarchRoute);
            yield return new WaitForSecondsRealtime(.55f);
            Shot("03_map");
            yield return new WaitForEndOfFrame();
            for (int played = 0; played < battles; played++)
            {
                int next = played == 0 ? step - 1 : MarchRun.Stage + 1;
                if (next >= MarchRun.Route.Length) break;
                if (played == 0 && step > 1) gm.JumpToAutotestStep(next);
                else gm.ChooseMarchNode(0);

                yield return WaitFlow(FlowState.Battle, 90f);
                RequireFlow(FlowState.Battle);
                Note($"March step {next + 1}: {MarchRun.Current.Name} ({MarchRun.Current.Scene})");
                if (played == 0)
                {
                    if (!SorcererProof && (!RosterShots || StartKnightLookIndex.HasValue)) yield return CaptureArmour();
                    if (fxShots.Count > 0) yield return CaptureKnightEffects();
                    if (RosterShots)
                    {
                        yield return CaptureRoster();
                        yield break;
                    }
                    if (fxShots.Count > 0)
                    {
                        gm.RestartAutotestBattle();
                        yield return WaitFlow(FlowState.Battle, 90f);
                        RequireFlow(FlowState.Battle);
                    }
                }

                yield return Fight();
                FlushAimSecond();
                float deadline = Time.realtimeSinceStartup + 90f;
                while (GameState.Flow == FlowState.MarchTravel && Time.realtimeSinceStartup < deadline) yield return null;
                if (GameState.Flow != FlowState.MarchRoute && GameState.Flow != FlowState.MarchResult)
                    throw new InvalidOperationException($"March step {next + 1} ended in {GameState.Flow}.");
                var result = gm.LastResult;
                if (result == null) throw new InvalidOperationException("March battle did not produce a result.");
                if (SorcererProof) sorcererBattles++;
                battleStats.Add($"March battle {played + 1}, step {next + 1}: {(result.won ? "WON" : "LOST")} {result.provinceName}, {result.time:0.0} s, level {result.level}, kills {result.kills}, cards {MarchRun.Picks}");
                battleMs.Clear();
                yield return new WaitForSecondsRealtime(.55f);
                Shot($"08_result_{played + 1}");
                yield return new WaitForEndOfFrame();
                if (!result.won || GameState.Flow == FlowState.MarchResult) break;
            }
        }

        static void FollowMarchAim(Hero hero)
        {
            var rig = GM.I.rig;
            Vector3 aim = hero.intent.aim;
            if (rig && aim.sqrMagnitude > .01f)
            {
                float heading = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                rig.yaw = rig.highYaw = Mathf.MoveTowardsAngle(rig.yaw, heading, 240f * Time.deltaTime);
            }
        }
    }

    public partial class GM
    {
        internal void JumpToAutotestStep(int index)
        {
            if (!AutoPilot.Requested() || !AutoPilot.I || loading || GameState.Flow != FlowState.MarchRoute || MarchRun.Stage != -1)
                throw new InvalidOperationException("A march step jump requires a fresh autotest route.");
            // -marchside 1 takes the second node of the jumped-to step (Scorchmoor, Cinder Seat).
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-marchside");
            int side = at >= 0 && at + 1 < args.Length && args[at + 1] == "1" && MarchRun.Route[index].Length > 1 ? 1 : 0;
            for (int i = 0; i < index; i++) MarchRun.Path.Add(0);
            MarchRun.Path.Add(side);
            campaign.march.cleared = index;
            campaign.march.hp = float.MaxValue; // StartBattle clamps carried health to the hero's maximum.
            campaign.RestoreMarchRoad();
            SetFlow(FlowState.MarchTravel);
            EnterMarchBattle(campaign.provinces[index]);
        }

        internal void RestartAutotestBattle()
        {
            if (!AutoPilot.Requested() || !AutoPilot.I || loading || GameState.Flow != FlowState.Battle || !MarchRun.Active)
                throw new InvalidOperationException("A capture restart requires an autotest march battle.");
            AbandonBattleCarry();
            MarchRun.Attach(campaign.march);
            SetFlow(FlowState.MarchTravel);
            EnterMarchBattle(attacking);
        }
    }
}
