#if GM_DEBUG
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
        string carryReport, carryShots;
        int proofBattle;
        bool pickerShot;

        static string Fingerprint(Build b) => JsonUtility.ToJson(Carry.Capture(b));
        void CarryLine(string message) => File.AppendAllText(carryReport, message + Environment.NewLine);
        void CarryShot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(carryShots, name + ".png"));

        // Fight() uses the ordinary bot, card chooser and result flow. Only the failure/slot probes grant progress.
        IEnumerator RunCarryProof()
        {
            var phase = Arg("-carrytest");
            if (phase != "fresh" && phase != "continue" && phase != "loss" && phase != "slots" && phase != "legacy")
            {
                Debug.LogError("Unknown carry proof phase."); Application.Quit(2); yield break;
            }
            var lane = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
            var saveDir = Arg("-savedir");
            if (string.IsNullOrEmpty(saveDir) || string.IsNullOrEmpty(Campaign.SavePathOverride) ||
                !Path.GetFullPath(Campaign.SavePathOverride).StartsWith(lane + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError("Carry proof needs an isolated -savedir inside the lane.");
                Application.Quit(2); yield break;
            }
            carryShots = Path.Combine(lane, "docs", "shots", "r37_carry");
            Directory.CreateDirectory(carryShots);
            carryReport = Path.Combine(saveDir, "..", phase + ".txt");
            CarryLine($"Phase {phase}, seed {Seed}, display {Screen.width}x{Screen.height}, save {Campaign.SavePath}");
            if (Screen.width != 1600 || Screen.height != 900) { FailCarry("display size"); yield break; }
            Gear.ForcePersist = true; Gear.Unload(); Gear.EnsureLoaded();
            yield return WaitFlow(FlowState.Title, 120);
            if (GameState.Flow != FlowState.Title) { FailCarry("title timeout"); yield break; }
            if (phase == "fresh")
            {
                GameRequests.StartNewGame();
                yield return WaitFlow(FlowState.CreateHero);
                GameRequests.ConfirmHero(GameState.HeroDraft);
            }
            else GameRequests.ContinueGame();
            yield return WaitFlow(FlowState.ConquestMap, 90);
            if (GameState.Flow != FlowState.ConquestMap) { FailCarry("map timeout"); yield break; }
            yield return new WaitForSecondsRealtime(0.5f);
            var campaign = GM.I.campaign;
            var b = campaign.build;
            var checkpoint = Path.Combine(saveDir, "expected_carry.json");
            if (GameState.HandSize != 0 || GameState.HandOptions.Count != 0) { FailCarry("opening hand published"); yield break; }
            if (phase == "legacy")
            {
                var held = campaign.provinces.Any(p => p.id == "cold_harrow" && p.held);
                CarryLine($"Legacy Continue: held Cold Harrow {held}; {Fingerprint(b)}");
                if (!held || campaign.taken != 1 || campaign.look.name != "Legacy Marshal" || b.level != 1 ||
                    b.xp != 0 || b.skills.Count != 0 || b.passives.Count != 0 || b.attack.Upgrades != 0)
                { FailCarry("legacy migration"); yield break; }
                campaign.Save();
                FinishCarry(); yield break;
            }
            if (phase != "fresh")
            {
                if (!File.Exists(checkpoint) || File.ReadAllText(checkpoint) != Fingerprint(b))
                { FailCarry("Continue carry differs from the previous process"); yield break; }
                CarryLine($"Continue matched all fields at battle {campaign.taken + 1}: {Fingerprint(b)}");
                if (phase == "continue") CarryShot("continue_map");
            }
            else
            {
                if (b.level != 1 || b.xp != 0 || b.skills.Count != 0 || b.passives.Count != 0)
                { FailCarry("fresh conquest"); yield break; }
                CarryShot("map_no_hand");
            }

            // Give the map screenshot its complete frame before AttackProvince starts a scene load.
            yield return new WaitForSecondsRealtime(0.5f);
            for (int fight = 0; fight < battles; fight++)
            {
                proofBattle = campaign.taken + 1;
                var target = campaign.provinces.Where(p => campaign.Attackable(p) && !p.stronghold)
                    .OrderBy(p => p.battle == "Hold" ? 0 : 1).ThenBy(campaign.Depth)
                    .ThenBy(p => p.id == "cold_harrow" ? "" : p.id, StringComparer.Ordinal).FirstOrDefault();
                if (target == null) { FailCarry("no neighbouring province"); yield break; }
                string entry = Fingerprint(b);
                int levelIn = b.level;
                float xpIn = BuildData.CumXp(b.level) + b.xp;
                GameRequests.SelectProvince(target.id);
                GameRequests.AttackProvince(target.id);
                yield return WaitFlow(FlowState.Battle, 120);
                if (GameState.Flow != FlowState.Battle || entry != Fingerprint(b))
                { FailCarry("battle entry changed the carry"); yield break; }
                CarryLine($"Battle {proofBattle} {target.id} {target.battle}, depth {Battle.I.depth}, slots in {b.skills.Count}/6, HP {Hero.I.HpMax}, entry {entry}");
                if (phase == "loss" || phase == "slots")
                {
                    if (phase == "slots")
                    {
                        foreach (var skill in BuildData.Skills.Where(s => b.Owned(s.id) == null).Take(Build.MaxSlots - b.skills.Count))
                            b.skills.Add(new OwnedSkill { def = skill });
                        var rng = new System.Random(37);
                        for (int i = 0; i < 256; i++)
                            if (b.RollOffers(rng).Any(o => o.kind == CardKind.NewSkill || (o.view.footer ?? "").StartsWith("Replaces")))
                            { FailCarry("new skill or replacement at six slots"); yield break; }
                        CarryLine($"TEST AID: filled {b.skills.Count} slots plus attack. 256 real hands contained zero new skills or replacements.");
                    }
                    Battle.I.GiveLevels(1);
                    b.Apply(new Offer { kind = CardKind.SkillLevel, skill = b.attack.def, track = SkillTracks.Dmg });
                    b.Apply(new Offer { kind = CardKind.Passive, passive = SkillTracks.Passives.First(p => p.id == "fleet") });
                    CarryLine("TEST AID: forced level, attack upgrade and stat card before defeat: " + Fingerprint(b));
                    campaign.Save();
                    var midBattleSave = Campaign.Load();
                    if (midBattleSave == null || Fingerprint(midBattleSave.build) != entry) { FailCarry("mid-battle save leaked cards"); yield break; }
                    Battle.I.DebugFinish(false);
                    if (GM.I.LastResult?.won != false || Fingerprint(b) != entry) { FailCarry("loss rollback"); yield break; }
                    CarryLine("Loss restored entry exactly: " + Fingerprint(b));
                    FinishCarry(); yield break;
                }

                if (proofBattle == 2)
                {
                    yield return new WaitForSecondsRealtime(0.4f);
                    if (GameState.Flow == FlowState.Battle) CarryShot("battle_2_hud");
                }
                int logStart = cardLog.Count;
                GameEvents.LevelUpOffered += CarryPicker;
                yield return Fight();
                GameEvents.LevelUpOffered -= CarryPicker;
                if (GameState.Flow != FlowState.Result || GM.I.LastResult?.won != true)
                {
                    var result = GM.I.LastResult;
                    CarryLine($"Ending flow {GameState.Flow}; result level {result?.level}, kills {result?.kills}, seconds {result?.time}; retained {Fingerprint(b)}");
                    FailCarry("bot did not win " + target.id); yield break;
                }
                string victory = Fingerprint(b);
                var cards = cardLog.Skip(logStart).Where(s => System.Text.RegularExpressions.Regex.IsMatch(s, @"^L\d+: ")).ToList();
                CarryLine($"Level {levelIn} -> {b.level}; level picks {b.level - levelIn} / target {BuildData.BattlePicks(proofBattle - 1)}; actual build cards chosen {cards.Count} (includes pre-Rules shrine cards); earned XP {BuildData.CumXp(b.level) + b.xp - xpIn}; Hold kills before depth {Battle.I.HoldKillXp}, depth bonus {Battle.I.DepthBonusXp}; slots out {b.skills.Count}/6; exit {Fingerprint(b)}");
                foreach (var line in cards) CarryLine(line);
                if (GameState.SpoilsChoice.Count > 0) GameRequests.ChooseSpoil(0);
                GameRequests.ReturnToMap();
                yield return WaitFlow(FlowState.ConquestMap, 90);
                if (GameState.Flow != FlowState.ConquestMap) { FailCarry("return to map"); yield break; }
                if (campaign.taken != proofBattle || Fingerprint(campaign.build) != victory)
                { FailCarry("returning to the map changed the committed victory"); yield break; }
                GM.I.AutoEquip();
                campaign.Save(); // the ordinary bot suppresses automatic campaign saves
                File.WriteAllText(checkpoint, Fingerprint(b));
            }
            yield return new WaitForSecondsRealtime(0.75f);
            FinishCarry();
        }

        void CarryPicker(List<CardView> cards)
        {
            if (pickerShot || proofBattle != 2 || !string.IsNullOrEmpty(GameState.ChoiceKind)) return;
            pickerShot = true;
            StartCoroutine(CapturePicker());
        }

        IEnumerator CapturePicker()
        {
            yield return new WaitForSecondsRealtime(0.25f);
            if (GameState.Flow == FlowState.LevelUp) CarryShot("battle_2_picker");
        }

        void FailCarry(string message) { CarryLine("FAIL " + message); Application.Quit(1); }
        void FinishCarry()
        {
            foreach (var error in errors) CarryLine(error);
            if (errors.Count > 0) FailCarry("player errors");
            else { CarryLine("PASS"); Application.Quit(0); }
        }
    }
}
#endif
