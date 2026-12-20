using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.FX;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        internal static string IsolatedSaveFolder { get; private set; }
        static readonly bool RuneWeaponProof = Environment.GetCommandLineArgs().Contains("-runeweaponshots");
        bool marchReview;
        readonly HashSet<string> runeWeaponShots = new();
        int runeSocketsShown, namedShots;
        Battle namedShotBattle, stormFlashShotBattle;

        IEnumerator CaptureMarchRunes()
        {
            int sockets = 0;
            for (int i = 0; i < RuneBook.SocketCount; i++)
                if (RuneBook.Socketed(i) != null) sockets++;
            if (sockets <= runeSocketsShown) yield break;

            var pause = GMUIRoot.Instance.pause;
            GM.I.MarchMapView.OpenRunes();
            yield return new WaitForSecondsRealtime(.6f);
            if (!pause.RoadOpen) throw new InvalidOperationException("The march RUNES page did not open.");
            Shot($"43_runes_socketed_{sockets}");
            yield return new WaitForEndOfFrame();
            yield return null;
            runeSocketsShown = sockets;
            pause.Resume();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (pause.RoadOpen && Time.realtimeSinceStartup < deadline) yield return null;
            if (pause.RoadOpen) throw new InvalidOperationException("The RUNES page did not return to the march.");
        }

        IEnumerator SubmitMarchReward(GMRewardScreen reward, HashSet<int> pages)
        {
            int page = reward.PageNumber;
            // UI redesign (2026-12-09): capture the spoils after all six counters settle.
            yield return new WaitForSecondsRealtime(page == 1 ? 1.2f : .8f);
            if (!CurrentPage()) yield break;
            if (reward.IsNamedReward && pages.Add(page))
            {
                Shot($"40_reward_p{page}_line{MarchRun.Current.Line}");
                yield return new WaitForEndOfFrame();
                yield return null;
            }
            if (!CurrentPage()) yield break;
            if (page == 2 && RuneBook.Socketed(0) != null && RuneBook.Socketed(1) != null)
                reward.Back();
            else
                reward.SubmitFocused();

            bool CurrentPage() => reward && reward.isActiveAndEnabled && reward.PageNumber == page;
        }

        IEnumerator MarchBattleCapture(Battle battle, Hero hero)
        {
            if (!marchReview || !battle || !hero || hero.Dead) return null;
            if (namedShotBattle != battle)
            {
                namedShotBattle = battle;
                namedShots = 0;
            }
            var foe = battle.Named;
            if (foe && namedShots < 2)
            {
                float entered = battle.MarchNamedKind != null ? battle.MarchNamedEnteredAt : battle.lordSpawnAt;
                int offset = namedShots == 0 ? 10 : 30;
                if (battle.time >= entered + offset)
                {
                    namedShots++;
                    return CaptureNamedFoe(battle, foe, entered, offset);
                }
            }
            if (battle.time < 4f || Time.realtimeSinceStartup - lastShotAt < .35f ||
                hero.state != Hero.State.Free) return null;
            return RuneWeaponCapture(hero);
        }

        IEnumerator RuneWeaponCapture(Hero hero)
        {
            if (!hero || !hero.body || !hero.body.Held) return null;
            var first = RuneBook.Socketed(0);
            var second = RuneBook.Socketed(1);
            int blood = RuneWeaponRig.BloodCount(first, second);
            bool hex = first?.Domain == Domain.Hex || second?.Domain == Domain.Hex;
            bool staff = hero.body.StaffAnchor;
            string shot = staff ? (blood > 0 ? "42_bloodfire_staff" : null) : blood switch
            {
                2 => "42_bloodfire_weapon_two",
                1 when hex => "42_mixed_weapon",
                1 when first == null || second == null => "42_bloodfire_weapon_one",
                0 when hex && (first == null || first.Domain == Domain.Hex) &&
                    (second == null || second.Domain == Domain.Hex) => "42_hex_weapon",
                _ => null
            };
            if (shot == null || runeWeaponShots.Contains(shot)) return null;
            bool visible = blood > 0 ? HasWeaponFire(hero) : GMFxWeaponHook.HasRuneGlow;
            return visible ? CaptureRuneWeapon(hero, shot, first, second) : null;
        }

        static bool HasWeaponFire(Hero hero) => hero.body.StaffAnchor ?
            hero.body.Held.TryGetComponent<RuneBladeGlow>(out var fire) && fire.Burning : GMFxWeaponHook.HasRuneFire;

        IEnumerator ProveRuneWeapon()
        {
            // Enter the battle through the march, then let the idle pose and fire settle before capturing.
            yield return new WaitForSecondsRealtime(1.2f);
            var hero = Hero.I;
            if (RuneWeaponCapture(hero) is not IEnumerator capture)
                throw new InvalidOperationException("The selected rune weapon effect did not become visible.");
            yield return capture;
            if (runeWeaponShots.Count != 1)
                throw new InvalidOperationException("The rune weapon capture did not complete.");
            for (int i = 0; i < RuneBook.SocketCount; i++)
                if (RuneBook.Socketed(i) is DomainRune rune && rune.Domain == Domain.Blood && !RuneBook.Place(rune.Id, -1))
                    throw new InvalidOperationException("Could not remove the test Blood rune.");
            yield return new WaitForEndOfFrame();
            if (HasWeaponFire(hero)) throw new InvalidOperationException("Blood fire remained after removing the runes.");
            Note("Rune weapon proof passed. No fire lease remains with Blood unsocketed.");
        }

        IEnumerator CaptureNamedFoe(Battle battle, Enemy foe, float entered, int offset)
        {
            int serial = foe.serial;
            yield return new WaitForEndOfFrame();
            if (!foe || !foe.Alive || foe.serial != serial || Battle.I != battle) yield break;
            string kind = foe.kind.behaviour == "lord" ? "lord" : "elite";
            string name = Regex.Replace(foe.kind.name.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
            lastShotAt = Time.realtimeSinceStartup;
            shotFramesLeft = 2;
            using var capture = new CaptureTargets(this);
            capture.MarchFoe(foe);
            capture.Write(capture.close, $"41_{kind}_{name}_{offset}s_line{MarchRun.Current.Line}");
            Note($"{foe.kind.name} capture at +{battle.time - entered:F2}s with {Horde.I.Alive} alive");
        }

        IEnumerator CaptureRuneWeapon(Hero hero, string name, DomainRune first, DomainRune second)
        {
            yield return new WaitForEndOfFrame();
            if (!hero || hero.Dead || GameState.Flow != FlowState.Battle ||
                RuneBook.Socketed(0) != first || RuneBook.Socketed(1) != second) yield break;
            lastShotAt = Time.realtimeSinceStartup;
            shotFramesLeft = 2;
            using var capture = new CaptureTargets(this);
            capture.Game(capture.frame);
            capture.MarchWeapon(hero);
            capture.Write(capture.frame, name);
            capture.Write(capture.close, name + "_close");
            runeWeaponShots.Add(name);
            Note($"{name} equipped {first?.Id ?? "empty"}/{second?.Id ?? "empty"} on line {MarchRun.Current.Line}");
        }

        internal void CaptureStormFlash(Battle battle)
        {
            if (!marchReview || !battle || stormFlashShotBattle == battle || GameState.Flow != FlowState.Battle) return;
            stormFlashShotBattle = battle;
            Shot($"44_storm_lightning_line{MarchRun.Current.Line}");
        }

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
                string destination = WithSeparator(folder);
                string owner = Application.persistentDataPath;
                string profile = Environment.GetEnvironmentVariable("USERPROFILE");
                // Restricted Windows sessions can return an empty persistentDataPath.
                string localLow = string.IsNullOrEmpty(profile) ? null : Path.Combine(profile, "AppData", "LocalLow");
                if (string.IsNullOrEmpty(owner) && string.IsNullOrEmpty(localLow))
                    throw new IOException("Cannot verify that -savedir is outside the player save directory.");
                if (Within(owner) || Within(localLow))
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

                bool Within(string root) => !string.IsNullOrEmpty(root) &&
                    destination.StartsWith(WithSeparator(root), StringComparison.OrdinalIgnoreCase);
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
        IEnumerator RunWithReport(IEnumerator run, bool quitOnFailure = true)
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
                        if (quitOnFailure) FinishPlayerTest();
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
            marchReview = true;
            Hero.AutoAim = true;
            var args = Environment.GetCommandLineArgs();
            int step = 1;
            if (args.Contains("-autotestStep") &&
                (!int.TryParse(Arg("-autotestStep"), out step) || step < 1 || step > MarchRun.Steps))
                throw new ArgumentException($"-autotestStep must be between 1 and {MarchRun.Steps}.");
            if (ReviewFlags.PaceField != null && (ReviewFlags.PaceLine ?? step) is < 2 or > 4)
                throw new ArgumentException("-pacefield requires -paceline 2, 3 or 4, or a jump to one of those lines.");

            yield return WaitFlow(FlowState.MarchRoute, 90f);
            RequireFlow(FlowState.MarchRoute);
            yield return new WaitForSecondsRealtime(.55f);
            Shot("03_map");
            yield return new WaitForEndOfFrame();
            Note("March deal: " + MarchDeal.Describe(MarchRun.Deal));
            Note($"March entry: tier {gm.campaign.Tier}, Lord wins {gm.campaign.LordWins}, sockets " +
                $"{RuneBook.Socketed(0)?.Id ?? "empty"}/{RuneBook.Socketed(1)?.Id ?? "empty"}, " +
                $"setup {Setups.Describe(Setups.Current)}");   // A2: -setup <id>
            for (int played = 0; played < battles; played++)
            {
                int next = played == 0 ? step - 1 : MarchRun.Stage + 1;
                if (next >= MarchRun.Steps) break;
                yield return CaptureMarchRunes();
                if (played == 0 && step > 1) gm.JumpToAutotestStep(next);
                else yield return PickTerritory(next);

                yield return WaitFlow(FlowState.Battle, 90f);
                RequireFlow(FlowState.Battle);
                Note($"March step {next + 1}: {MarchRun.Current.Name} ({MarchRun.Current.Scene})");
                if (RuneWeaponProof)
                {
                    yield return ProveRuneWeapon();
                    yield break;
                }
                if (played == 0 && !ReviewFlags.ColdStart && ReviewFlags.PaceField == null)
                {
                    if (!SorcererProof && HallHero == 0 && (!RosterShots || StartKnightLookIndex.HasValue)) yield return CaptureArmour();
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

                yield return FightAndReturnToMarch($"March step {next + 1}");
                var result = gm.LastResult;
                if (result == null) throw new InvalidOperationException("March battle did not produce a result.");
                if (SorcererProof) sorcererBattles++;
                battleStats.Add($"March battle {played + 1}, step {next + 1}: {(result.won ? "WON" : "LOST")} {result.provinceName}, {result.time:0.0} s, level {result.level}, kills {result.kills}, cards {MarchRun.Picks}");
                // A win pays all level picks. The optional banked WavePick is a bonus.
                int owed = (Battle.I ? Battle.I.PendingLevelPicks : 0) + (result.won ? 0 : MarchRun.BankedPicks);
                Debug.Log($"[Picks] after battle {played + 1}: levels gained {Battle.LevelsGained}, card offers {GM.PicksOffered}, cards taken {MarchRun.Picks}, owed {owed}");
                battleMs.Clear();
                yield return new WaitForSecondsRealtime(.55f);
                Shot($"08_result_{played + 1}");
                yield return new WaitForEndOfFrame();
                if (!result.won || GameState.Flow == FlowState.MarchResult) break;
            }
        }

        IEnumerator FightAndReturnToMarch(string label)
        {
            yield return Fight();
            FlushAimSecond();
            var gm = GM.I;
            float deadline = Time.realtimeSinceStartup + 90f;
            var rewardPages = new HashSet<int>();
            while (GameState.Flow == FlowState.MarchTravel && Time.realtimeSinceStartup < deadline)
            {
                if (gm.MarchMapView && gm.MarchMapView.TakenVisible)
                    yield return SubmitMarchReward(gm.MarchMapView.RewardScreen, rewardPages);
                yield return null;
            }
            if (gm.LoadingScene || GameState.Flow is not (FlowState.MarchRoute or FlowState.MarchResult))
                throw new InvalidOperationException($"{label} ended in {GameState.Flow}.");
        }

        /// Picks a territory of the next line on the map, as a player would: points at it (its socket lights), takes the
        /// map screenshot the proof asks for (-mapshots: lines 1, 3 and 8), then clicks. Prefers a territory with
        /// the other faction from the last battle so a full run crosses both. -marchpick can fix one slot or a full route.
        IEnumerator PickTerritory(int next)
        {
            var map = GM.I.MarchMapView;
            int count = MarchRun.Choices(next);
            string requestedPick = Arg("-marchpick");
            if (requestedPick?.Contains(',') == true)
            {
                var route = requestedPick.Split(',');
                if (route.Length != MarchRun.Steps || route.Any(pick => !int.TryParse(pick, out int index) || index is < 0 or > 2))
                    throw new ArgumentException($"-marchpick requires {MarchRun.Steps} comma-separated slots from 0 to 2 for a route.");
                requestedPick = route[next];
            }
            int slot = int.TryParse(requestedPick, out int forced) ? Mathf.Clamp(forced, 0, count - 1) : rng.Next(count);
            if (count > 1 && next > 0 && !Environment.GetCommandLineArgs().Contains("-marchpick"))
            {
                var last = MarchRun.Current;
                for (int i = 0; i < count; i++)
                    if (MarchRun.Offered(next, (slot + i) % count) &&
                        MarchRun.NodeAt(next, (slot + i) % count).Faction != last.Faction) { slot = (slot + i) % count; break; }
            }
            if (GM.ForcedEliteSlot(next) is int elite) slot = elite;
            if (ReviewFlags.PaceLine == next + 1 && ReviewFlags.PaceField is string requested)
                slot = GM.I.SelectPaceField(next, slot, requested);
            // review R3 (2026-12-09): preserve slot IDs when a region has spent its arenas.
            int available = MarchRun.AvailableSlot(next, slot);
            if (available != slot) Note($"Line {next + 1}: slot {slot} has no unused arena. Picking slot {available}.");
            slot = available;
            int offered = Enumerable.Range(0, count).Count(i => MarchRun.Offered(next, i));
            if (map.ChoiceCount != offered) throw new InvalidOperationException($"Line {next + 1}: the map shows {map.ChoiceCount} sockets, the line offers {offered} territories.");
            var node = MarchRun.NodeAt(next, slot);
            var named = node.Lord ?? node.Captain;
            Note($"Line {next + 1}: picking {slot + 1} of {count}, {node.Name} ({node.Field}, {node.Domain}, {node.Enemy}{(named != null ? ", " + named : "")}) on {node.Scene}");
            map.Hover(slot);
            yield return new WaitForSecondsRealtime(.4f);
            if (Environment.GetCommandLineArgs().Contains("-mapshots") && (next == 0 || next == 2 || next == 7))
            {
                Shot($"20_map_line{next + 1}");
                yield return new WaitForEndOfFrame();
                yield return null;
            }
            map.Pick(slot);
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
            bool proof = AutoPilot.Requested() && AutoPilot.I;
#if GM_DEBUG && !GM_SANDBOX
            proof |= StormProof.Active;
#endif
            if (!proof || loading || GameState.Flow != FlowState.MarchRoute || MarchRun.Stage != -1)
                throw new InvalidOperationException("A march step jump requires a fresh autotest route.");
            // -marchside 1 takes the second node of the jumped-to step (Scorchmoor, Cinder Seat).
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-marchside");
            int side = at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int wanted) ? Mathf.Clamp(wanted, 0, MarchRun.Choices(index) - 1) : 0;
            for (int i = 0; i < index; i++)
            {
                PrepareMarchLine(i);
                int earlier = ReviewFlags.PaceLine == i + 1 && ReviewFlags.PaceField is string paced
                    ? SelectPaceField(i, 0, paced) : MarchRun.AvailableSlot(i, 0);
                MarchRun.Path.Add(earlier);
            }
            PrepareMarchLine(index);
            if (ForcedEliteSlot(index) is int elite) side = elite;
            if ((ReviewFlags.PaceLine == null || ReviewFlags.PaceLine == index + 1) && ReviewFlags.PaceField is string requested)
                side = SelectPaceField(index, side, requested);
            MarchRun.Path.Add(MarchRun.AvailableSlot(index, side));
            campaign.march.cleared = index;
            campaign.RestoreMarchRoad();
            SetFlow(FlowState.MarchTravel);
            EnterMarchBattle(campaign.provinces[index]);
        }

        internal int SelectPaceField(int index, int preferred, string requested)
        {
            if (index is < 1 or > 3) throw new ArgumentException("-pacefield requires -autotestStep 2, 3 or 4.");
            var option = MarchDeal.PaceBattlefield(requested);
            if (option.Scene == null) throw new ArgumentException($"Unknown pace field '{requested}'.");
            int choices = MarchRun.Choices(index);
            for (int offset = 0; offset < choices; offset++)
            {
                int slot = (preferred + offset) % choices;
                var t = campaign.march.deal[MarchLand.Index(index + 1, slot)];
                if (t.closed || t.name != option.Name || t.scene != option.Scene.Substring("Battle_".Length) ||
                    MarchDeal.ForcedElite(index + 1) && !t.elite) continue;
                Debug.Log($"[MarchPace] selected {option.Scene} at line {index + 1}, slot {slot}.");
                return slot;
            }
            throw new ArgumentException($"{option.Scene} has no eligible territory on line {index + 1}.");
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
