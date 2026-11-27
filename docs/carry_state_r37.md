# Gravemarch round 37 · Carry lane

## Pass 3 · Second review and pacing spread

All five pass-2 player phases passed at `4f78af1`. This review covered the changes from `8c55395` through that commit, the working sources, the five reports, the two battle-2 screenshots and the adjacent lanes' integration paths. Pass 3 is ready for dispatcher build and playtesting on `lane/carry`.

### Pacing

Vesper Abbey earned **14,345 kill XP after depth and 630 from the Reliquary**. Hollowfane earned 8,153 kill XP at the same depth. Hollowfane reduces its crowd target and clears the field at 360 s for a Lord duel. Vesper kept spawning through the Champion fight and collected the shared 3× late-kill reward. The blood pact and urns contributed zero. The recorded sources settle the XP difference. The exact split between crowd, enemy mix and the stronger build needs per-act counters, now included in the proof. [Source breakdown and five-battle replay](carry_r37/calibration.md)

Normal Holds pay full XP until the entry build earns its scheduled number of levels, then 35% on further kill and place XP. Split awards preserve their fractions within the fight. Whole-level pacts deliver the promised two levels and count toward the target. The measured wins replay at **8 / 8 / 7 / 6 / 7 picks**, ending at level 37 with 1,015 XP. The opener keeps its ordinary XP rate while Domains addresses the first crowd-skill opportunity. The fixed-format allocators and legacy comparison bypass the Hold adjustment.

### Second review

| Player path | Finding and disposition |
|---|---|
| Battle-2 HUD and Continue | The shot matches the Emberford entry report. Level 9 has 266/320 XP (83.1%), 448/448 life, Bulwark and five empty belt sockets. The lock is the Lord's Sigil. The golden ward is consistent with carried Bulwark. Continue now publishes the restored level, partial XP and slots before the map appears. The opening province banner still crosses the objective panel's right edge. Shared HUD layout owns that spacing. [HUD](shots/r37_carry/battle_2_hud.png) · [Fresh report](carry_r37/runs/aa9486441b6c46cb91fed1de757a153b/fresh.txt) |
| Battle-2 picker | All three choices are visible and legal at level 10. Quickstep now shows the actual recharge-time change from −15% to −30%. Hoarfrost describes its damage and Chill, with the destination belt slot under its name. Second Wind grants one flask charge. The passive legend explains victory retention. Quick Hands now reports cooldown reduction, and Vigour's displayed total includes compounding (two stacks give about +25%). [Picker](shots/r37_carry/battle_2_picker.png) |
| Six skills plus attack | The weapon was absent from the pause sheet. Core now supplies a visible **Weapon attack** stat row with the carried or evolved name. Its hover includes level, upgrades, Mastery, Capstone and runes as applicable. The six belt tiles still map one-to-one to the six slotted skills. Pausing refreshes the data before the sheet opens. Reused views refresh changed icons, stat rows, runes and keystones. The slots phase checks the actual visible row and tile order and takes a screenshot. The Domains-owned sheet currently has room for eleven passive medals, or ten plus a keystone. Longer carried passive lists need presentation there. |
| Eligibility | Both offer generators and the early crowd guarantee check free slots, ownership and the pool. Taking a stale new-skill offer checks again. Owned abilities retain upgrades outside their current Domains. Quick Hands previously considered an unmastered Grave Circle to have a cooldown although its pulse unlocks at Mastery. That otherwise fruitless offer now waits for an affected skill. |
| Life and picker settlement | Battle entry initializes life from level, gear and Vigour and starts with full charges. Only an earned or explicitly granted level runs the level-up effect and health increment. The native proof now checks starting life and the increment after a carried level. A picker publishes its current level immediately. A Hold ending waits for an open picker, and the level-up gate respects an open Sigil choice. Arena break picks, March completion and the Regent's banked choices still lead through winning settlement. |
| Saves, loss and disposable builds | The v2 transaction covers the attack, ordered slots, partial XP and cards on win, defeat, abandon and mid-fight save. A loss now publishes the rolled-back level before the result opens. The attempted level remains on the result record. The proof checks both values synchronously. The dispatcher's exact rollback check and two-retry limit remain in place. Quick-play and clip builds stay isolated. The v1 fixture retains its campaign with fresh carry. [Loss](carry_r37/runs/aa9486441b6c46cb91fed1de757a153b/loss.txt) · [Slots and quit](carry_r37/runs/aa9486441b6c46cb91fed1de757a153b/slots.txt) · [Legacy](carry_r37/runs/aa9486441b6c46cb91fed1de757a153b/legacy.txt) |

### Merge notes

- **Domains.** The sibling checkout inspected for this review assigns Home zero points, including on migration. The requested first-battle crowd skill depends on the forthcoming positive Home grant. Verify a fresh Home and a migrated Home when integrating it. Keep Domains' shared-skill metadata for Cleave and Bulwark and neutral Whetstone/Plate definitions alongside Carry's slot and ownership checks. Preserve the retired hand on the map, the three-Domain selection and the Build Sheet's dedicated points column.
- **Domain checkpoints.** Merge `earnedDomains` and its threshold-only checkpoint update into the v2 save data. A threshold earned by equipping gear must survive gear changes under the Domains rule. Its mid-fight write must preserve the saved entry carry. Check this with a mid-fight equip, a defeat and a process reload.
- **Rules.** Keep the shrine gift and its battle-local state, including expiry on defeat. Carry still uses the pre-merge shrine card in this checkout. The defeat verdict can now read the restored `GameState.Level` immediately. An enemy marked `xpWorth = 0` used to get its species' XP in a Hold. Hold kills now respect explicit worth and `noXp` before act, ground or depth multiplication, including when field places are disabled. The proof records both the raw chest award and the credited amount.
- **Fixed budgets.** Rules' `entryXp` is partial XP. Carry's private `entryTotalXp` is cumulative XP. Use one schedule, `BuildData.BattlePicks`, when integrating Rules' wave caps, March weights/site top-up and combat tuning. Budget exactly once from the actual entry and verify the intended entry remainder on payout. Keep the Regent's timed court allocation and final queued picker. Carry's 3,100-weight March and Rules' site top-up are alternative payout calculations for the same encounter.

### Files and verification

| Directory | Pass-3 files |
|---|---|
| `Assets/Gravemarch/Core/Scripts` | `AutoPilotR37.cs`, `Battle.cs`, `BattlePlaces.cs`, `Build.cs`, `BuildData.cs`, `FieldPlaces.cs`, `GM.cs`, `SkillTracks.cs`, `Stats.cs` |
| UI and proof driver | `Assets/Gravemarch/UI/Scripts/GMUIStyle.cs`, `Tools/TestR37Carry.ps1` |
| Records | `docs/carry_r37/calibration.md`, `docs/carry_state_r37.md` |

The independent Roslyn builds of the player, editor runtime and editor methods passed with zero errors. Warning counts were 96 / 96 / 112, matching pass 2. The PowerShell driver parsed successfully. The managed probe passed 26 checks in normal mode and 17 in `-oldthreat` mode. They exercised the exact replay, fractional awards, threshold crossings, pacts, fixed-format exemptions, zero-worth kills, high-level arithmetic, card pools and save/rollback. The managed probe substitutes JSON serialization and native object-presence checks, skips card rendering and suppresses level-up FX/health callbacks. Standalone Mono also reports an unresolved native `Application.isPlaying` call. Logs are under `Library/CarryR37Checks/pass3/`.

**Dispatcher rerun.** From this lane run `Tools/RunUnityLane.ps1 -Method Gravemarch.CoreEditor.GMCoreBuild.PlayerR37CarryTest -Log docs/carry_r37/unity_pass3.log`, then `Tools/TestR37Carry.ps1`. Compare all five wins' reported raw sources, credited XP and picks. Inspect the battle-2 HUD/picker and the new `six_slots_build_sheet.png`. Exercise an overlapping-wave Arena, March site clear and Regent win with banked picks. After merging, repeat the opening, a shrine gift and defeat, a zero-XP skull elite, a mid-battle Domain threshold save and the fixed-format clears. Native pass-3 results and screenshots are pending.

## Pass 2 · Review and recalibration

The dispatcher built pass 1 at `85695ef` and reported PASS for fresh, Continue, loss, six slots and v1 migration. Pass 2 is in the carry lane working tree for the dispatcher to build and commit. The pass-1 handoff below is an archival record. Its pending native proof and original curve describe that earlier handoff.

### Pacing

Twelve picks now cost 2,790 XP. Battle 2 budgets 6,800 XP for eight picks. Battles 3–5 budget 8,400 each for seven, six and six. The provisional later bands keep the same XP per fight and divide it across five, four and three picks. The measured Iron-only opening buys ten on this curve. Both the requested 2,800 midpoint and the roughly 3,600 crowd-skill opening buy twelve. The full measurements, per-level thresholds, cumulative totals and two carry-forward replays are in [calibration](carry_r37/calibration.md).

### Carry and save review

| Path | Finding and change |
|---|---|
| Fresh, Continue, defeat and process exit during a fight | The checkpoint deep-copies the entry build before combat or test grants. `ToJson()` selects that checkpoint during the attempt, including chest saves. Without another save, the previous map save already holds entry carry. Pass 1’s loss and slots processes saved after forced level, attack and passive gains and reloaded the entry fingerprint. Defeat restores that fingerprint in memory too. Continue boots on the map. [Loss report](carry_r37/runs/0e16ad5350cb47fcae258042eec42087/loss.txt) · [Slots report](carry_r37/runs/0e16ad5350cb47fcae258042eec42087/slots.txt) |
| Victory and chest settlement | Victory used to release the checkpoint before paying an uncollected chest. The chest callback can save, leaving a crash window with the new build and the old province ownership. Settlement now keeps the checkpoint through loot payout, marks the province held, commits the winning build and saves both together. A delayed death callback also checks its own battle before issuing a result. |
| Pause to map or title, quick play | Abandonment stops the departing battle and restores entry. An abandoned Arena now clears the remaining Thin Hands draws and healing penalty. Quick play’s title button also restores the campaign and gear persistence flags. Its old path left subsequent ordinary conquests unable to save. Quick-play starting levels use the normal HP/card grant, including Vigour, before the fixed XP budget is calculated. Temporary gear stays isolated even under the proof driver’s persistence override. |
| ClipCapture and legacy casting | The clip driver starts a disposable hero. The evolved Cleave, individual ability, full-build, flask and card-audit setups now use the weapon attack field. The full-build clip fills six actual slots. Scripted Cleave demonstrations swing the weapon, and the legacy cast mode uses the attack’s runes on the combo. Clip completion cannot commit the staged build. |
| Arena and March victories | Both route through `Win → End(true)` and settle pending picks before the campaign commit. Arena now subtracts XP still on living enemies or queued on the stairs when waves overlap. March carries integer weight remainders and pays the full entry budget at precisely 3,100 weight. Ordinary Hold, Arena, March and court weights keep their original encounter rules. |
| Regent victory and ending | The real Regent death calls `End(true)` directly with battle updates disabled. That frame now stops immediately after the director returns, so the ordinary picker cannot overwrite a final queued picker. The fall and skip window start after the last choice if there were banked picks. The impact bell and kill timestamp remain tied to the blow. The map win and build are saved before the ending receipt and camera sequence. Continue restores the completed map, and confirming a new hero creates a fresh build. |
| Older and partial saves | v1 keeps its campaign and gets a fresh build. A recognized v1/v2 file missing the hero appearance uses the default appearance. Missing carry fields default independently. A known Cleave entry in an old slot list can restore the weapon when the dedicated field is missing or has an unknown ID. Unknown, duplicate and null skills consume no slots. The first six valid non-weapon skills retain their order. Missing ability level is derived from the available tracks. [v1 report](carry_r37/runs/0e16ad5350cb47fcae258042eec42087/legacy.txt) |
| High levels and `-oldthreat` | Whole-level thresholds, XP addition and budget differences now use 64-bit intermediates. The legacy 50 × level step saturates at the largest representable per-level cost. Both modes stop incrementing at the maximum integer level with zero partial XP. Legacy Hold kills receive their historical XP. The first 160 steps, late steps where the previous 32-bit calculation wrapped, and the terminal levels were exercised in both modes. |

### Text and the four screenshots

- **Fresh map and Continue map.** Level 1 with 1/20 held and level 22 with 3/20 held agree with the pass-1 reports. Neither map shows the retired skill picker. Both the prefab and its builder now say “SKILLS” and “Win a battle to keep the levels, skills and stat cards you gained” in the dormant block. Its runtime caption matches. The editor preview publishes zero options, and its screenshot description and Domain-test log no longer describe a selection.
- **Battle 2 HUD.** Level 10, 460/460 life, Bulwark in one socket and five empty sockets match the entry report. The locked central control is the Lord’s Sigil. The opening province banner slightly overlaps the objective panel’s right border at 1600 × 900. That spacing belongs to the HUD layout.
- **Battle 2 picker.** Level 11 is the first earned level after entry at 10. The PASSIVE legend now reads “makes you stronger for the rest of this conquest”. A first Quickstep shows “15% faster” without a leading comparison arrow. Quickstep and Second Wind use the existing speed and potion symbols instead of the two crossed-sword copies in the shot. The legend explains where a Domain is named on applicable cards. The third card was captured during its entrance. The proof now waits for the full reveal and a capture frame before choosing.
- **Other wording.** The legacy keystone footer says “rest of this conquest”. Source, inspector and editor comments about the retired map choice or universal level-1 entry were corrected. A rescan of C#, prefabs and scenes found the proof failure message “opening hand published” and the accurate battle-duration comment for Pact of the Due. No scene needed a text edit.
- **Domains integration.** The maps still show the grey Ash row with “no effect yet” and an Iron-only Home. Those are visible in the supplied lane build. Recheck the merged Domain labels, Home points and first crowd offer with the Domains lane.

### Files changed in pass 2

Paths below start at `Assets/Gravemarch/` unless qualified. The Domain lane’s `GMMapScreen.cs` overlap is caption and comment text. The shared contract edit is comments only.

| Area | Files |
|---|---|
| XP, eligibility views and stats | Core/Scripts/BuildData.cs, Build.cs, Stats.cs, SkillTracks.cs, Abilities.cs |
| Carry and campaign flow | Core/Scripts/Carry.cs, Campaign.cs, GM.cs, Gear.cs |
| Battle settlement and budgets | Core/Scripts/Battle.cs, BattlePlaces.cs, BattleArena.cs, BattleMarch.cs, BattleRegent.cs, RegentEnding.cs, RegentEndingFlow.cs |
| Test and clip setup | Core/Scripts/AutoPilot.cs, AutoPilotR37.cs, ClipCapture.cs<br>Core/Editor/GMCoreBuild.cs<br>repository `Tools/TestR37Carry.ps1` |
| Player text and card display | UI/Scripts/GMUIStyle.cs, GMMapScreen.cs, GMLevelUpScreen.cs, GMSkillStats.cs<br>UI/Editor/GMUIBuilderBattle.cs<br>UI/GMUIRoot.prefab |
| Preview, diagnostics and legacy comments | UI/Editor/GMUIFake.cs, GMUIHarness.cs<br>UI/Scripts/GMHandOption.cs, GMUITestShots.cs<br>Audio/GMAudioButton.cs<br>Core/Contracts/GameContract.cs |
| Records | `docs/carry_r37/calibration.md` and `docs/carry_state_r37.md` |

### Verification and dispatcher rerun

- Unity 6000.6.5f1’s Roslyn compiler passed the final player, editor-runtime and editor-method sources using the dispatcher’s response files. The three checks produced 0 errors and 96 / 96 / 112 warnings. The PowerShell test driver passed its syntax check. Local compiler logs are under `Library/CarryR37Checks/pass2/`.
- The independent managed probe passed in normal and `-oldthreat` modes. It checked cumulative and fractional thresholds, all 20 entry budgets, weighted March payouts, high-level overflow, sparse/unknown/overfull carry, snapshot rollback, committed reload, v1 migration and 512 full-slot hands per mode. The normal-mode probe also exercised the two five-battle XP replays. This probe substitutes Newtonsoft for native JSON, omits card rendering and suppresses native level-up effects/HP callbacks while exercising the XP loop. Its logs are in `Library/CarryR37Checks/pass2/managed/`.
- Dispatcher commands from the lane root are `Tools/RunUnityLane.ps1 -Method Gravemarch.CoreEditor.GMCoreBuild.PlayerR37CarryTest -Log docs/carry_r37/unity_pass2.log` followed by `Tools/TestR37Carry.ps1`. The same five processes now cover two fresh wins, three Continue wins, a forced defeat, six-slot/quit/quick-play isolation and v1 migration. Compare the reported picks and earnings, check the four refreshed PNGs, and repeat the opening after the Domains and Rules merges. The pacing targets are observations to compare, so a PASS alone establishes carry correctness.
- The five-process bot prioritizes Holds. On the dispatcher, also smoke-test an Arena with overlapping waves, a March clear and a real Regent ending with a banked pick. Check the verdict and full-build clips if running capture regressions. The pass-2 player and those scene paths still need native verification.

## Pass 1 handoff

The changes are in the working tree of `E:\Projects\Gravemarch_lanes\carry`, on `lane/carry`, based on `8c5539558a28`. The final player, editor-runtime and editor-method C# sources passed independent compilation with the Unity 6000.6.5f1 compiler. The native player proof is outstanding. Git staging failed when the sandbox denied creation of `.git/index.lock`. The lead's modified owner review is outside this change set. A portable patch at `E:\Projects\Gravemarch_lanes\carry\docs\carry_r37\integration.patch` includes the source, test driver, records and this state document. It applies to the lane's starting revision.

## What the player carries

A new conquest starts at level 1 with zero XP, the Knight-Marshal's weapon attack, six available slots and zero stat cards. Previously `KnightMarshal()` put Cleave in the same list as the six hotbar skills. The battle reset cleared it, then the opening hand normally supplied it again on a fresh Iron Home. Cleave now lives at `build.attack`; `build.skills` contains only slot-using abilities. The sword still swings with zero equipped skills and `Abilities.OnSwing` cleaves on every third normal attack, every second with Relentless. No new character or attack track content was added. Battle 1 timing and difficulty still need a native playthrough.

The map publishes zero opening-hand options, picks and size. Its existing `RefreshHand` hides the block when the option count is zero. A new skill needs a positive held-or-equipped Domain point and, if shown, membership in the battle's selected Domains. Bulwark is the shared exception. An owned skill, including the attack, keeps its upgrade, Mastery, Capstone and Evolution eligibility when gear or selected Domains change. The six-slot cap applies when rolling and when accepting a new skill. The round-19 guarantee uses the same eligibility check. In this copy Home gives only Iron, so it can offer Bulwark and attack upgrades but none of the four named crowd skills. Holding Bone, for example, immediately enables Grave Spikes. The managed check found it in all 80 eligible early hands.

The level, partial XP, ordered skills, attack, five track counts, displayed ability level, mastery, capstone, evolution, rune IDs, keystones and stat-card counts are conquest data. Cooldowns, strike count and last skill reset on entry. Battle-local queues, shrines, passive ability timers, flasks and current HP initialize for each encounter. Starting max HP uses `(320 + 12 × (level - 1) + gear life) × 1.12^Vigour`. Second Wind contributes to starting flask capacity. Starting a new hero after the Regent creates a fresh campaign. The completed map can still display its winning build.

## Settlement and compatibility

`Campaign.BeginBattleCarry()`, `CommitBattleCarry()` and `RevertBattleCarry()` use the same deep representation as the JSON save. A mid-battle campaign save, including one caused by chest pickup, writes entry carry alongside the current map, gear-claim and Sigil fields. A win releases the checkpoint. A loss, paused return to map, quit to title or quick-play exit restores or discards the attempt. GM rolls back before publishing or saving the result. The result's own level records how far the attempt got. The Rules lane can show the retained level from `campaign.build.level`.

**Save version 2.** Loading a version-1 save retains map ownership, rolls, Sigils, gear migration, the hero and other campaign data. Its temporary battle build lacks the upgrade tracks and passive counts needed for reconstruction, so the carry starts fresh. The next save writes v2. Saves replace the previous JSON after the full new JSON reaches a sibling temporary file.

## Pace

Normal Hold level costs are 45 times level at levels 1–12, then 550 at levels 13–20, 700 at 21–27, 930 at 28–39, 1,280 at 40–54, 1,820 at 55–78 and 2,640 thereafter. Hold kills earn a 20% premium per depth beyond 1, with fractional XP retained across kills. The reference schedule buys 12, 8, 7, 6, 6, five each for battles 6–8, four each for battles 9–14 and three each for battles 15–20. The two historical plain depth-1 totals of 3,614 and 3,814 both buy 12 picks. The later bands have no fresh round-37 player measurements. See the depth-1 through depth-4 observations, uncertainty, absolute thresholds and off-target example in [calibration](carry_r37/calibration.md).

Arena and Regent budget against entry XP, levels already earned and the scheduled picks for the number of provinces held. March uses its original per-body weights against an entry-relative pool. The field's ordinary kills are paid on death. Zero-XP sources retain zero. The managed checks paid the whole target for all 20 entry budgets and found March within one XP for a reference clear. Actual clears vary with bodies skipped or fled. A full clear of the current 20-province Wide map has only 19 wins because one province is Home. The 20-battle design totals 96 picks, the first 19 targets total 93.

## Files and shared edits

Paths in this table start at `Assets/Gravemarch/` unless shown otherwise.

| File | Changes |
|---|---|
| Core/Scripts/Carry.cs and .meta | Added the three Campaign transaction methods and the save/snapshot representation. Deep copies all card arrays and resolves saved IDs through BuildData. |
| Core/Scripts/Build.cs | Moved Cleave out of the slot list, kept transient-only resets, added instance passive counts, guarded both offer generators and stale new-skill acceptance, restricted the early crowd injection and removed the evolution replacement footer. Bulwark cards show no Domain. Marrow/Splinters are hidden for this character. Quick Hands, Biting Cold and Fragile Dead require a skill they affect. Refreshes reused slot icons when the skill changes. |
| Core/Scripts/BuildData.cs | Added the banded XP curve, cumulative/fractional thresholds and pick schedule. The legacy threat curve keeps its 50 × level costs. |
| Core/Scripts/Stats.cs and Hero.cs | Read active-build passive counts and publish their views. Show carried level, life and flasks on the map. Apply Vigour and Second Wind when spawning and Vigour when changing gear life. |
| **Core/Scripts/Campaign.cs** | Made Campaign partial, added v2 carry to SaveData, serialized the checkpoint during a battle, replaced old flat build load/save, made save replacement atomic and removed opening-hand persistence/helpers. The three-Domain selection remains saved. No province or Lord tables changed. |
| **Core/Scripts/GM.cs** | Removed the hand callback and both hand publications. The map publishes the empty hand and passive views. Domain choices and live gear changes use positive points. StartBattle begins the checkpoint before hero initialization. Result processing commits/reverts before payout/save. Paused abandonment and title quit stop the departing battle and revert. Title clears the active build pointer. Quick-play level grants start at the carried level. |
| **Core/Scripts/Battle.cs** | Initializes fixed budgets in Begin. Ordinary Hold kill XP passes through depth scaling and the shared GiveXp loop. Level HP gains match carried Vigour. Winning settles pending pickers before the result. Removed the Warden chest's extra build pick and its banner wording on both chest branches. Its gear/flask flow remains in place for Rules integration. |
| **Core/Scripts/BattlePlaces.cs** | Added the entry budget, remaining-budget calculation, fifth-XP accumulator and Hold counters. Routes existing March awards through March scaling. Place awards and GiveLevels still use the shared curve. |
| **Core/Scripts/BattleArena.cs** | Removed the local cumulative formula, kept the old relative wave weights, and assigned the final rounding unit to the last planned spawn. |
| **Core/Scripts/BattleMarch.cs** | Added the paid-weight conversion using 3,100 old XP per normal bot clear. Wall/road/guardian weights and spawn tables are unchanged. |
| **Core/Scripts/BattleRegent.cs** | Court budget uses the entry-relative target and retains the living-body debit. Regent victory allows pending picks to settle. |
| **Core/Scripts/AutoPilot.cs** | Removed hand selection and hand-size reporting. Attack grants under the existing start-max flag include Cleave. Dispatches the debug proof flag to its partial file. |
| Core/Scripts/AutoPilotR37.cs and .meta | Added the isolated multi-process proof phases, actual card logs, full build comparisons, forced defeat and six-slot injection in debug players. |
| Core/Editor/GMCoreBuild.cs and GMCoreBuildR36.cs | Added PlayerR37CarryTest and exposed the existing round-36 preparation internally. Uses GMR21C, gear looks, Core library, Regent restoration, ending setup, audio audit and TypeCheck, then builds only into Builds/Player_r37_carry_test. |
| UI/Editor/GMUIBuilderBattle.cs and UI/GMUIRoot.prefab | Changed the same visible hint in builder and serialized prefab to “Choose which Domains can offer new skills and stat cards.” No prefab layout edits. |
| Tools/TestR37Carry.ps1 | Launches the four-battle normal run and separate failure, slot and migration probes. Checks restricted player paths, process exits, reports and fresh 1600×900 PNG dimensions. |
| docs/carry_r37/ and this file | Calibration, v1 fixture, managed verification results and lane handoff. |

## Proof and open work

- Managed report: `E:\Projects\Gravemarch_lanes\carry\docs\carry_r37\managed_checks.md`. The tests exercised the production carry, XP, card-pool and settlement code using the copied player settings. The offline test copy skipped rendering card views and substituted Newtonsoft for native JsonUtility. Normal and old-threat checks passed. In each mode 512 full-slot hands offered no new skill. All four out-of-Domain progression types appeared in the normal pool.
- The independent compiler logs are in `E:\Projects\Gravemarch_lanes\carry\docs\carry_r37\`. The baseline and final player sources compiled with the copied player settings (`compiler_baseline.log` and `compiler_player.log`). Both editor assemblies also compiled before the failed Unity package refresh. After the refresh, the original editor response file referenced missing package assemblies (`compiler_editor_runtime.log`). The final editor checks kept the editor defines, used surviving player references where available and omitted unavailable editor-only references. They passed with 96 runtime and 112 editor-method warnings (`compiler_editor_runtime_postrefresh.log` and `compiler_editor_methods_postrefresh.log`). Logs are local and ignored by git.
- Baseline editor log: `E:\Projects\Gravemarch_lanes\carry\docs\carry_r37\unity_baseline.log`. Unity reported zero matching entitlements and exit 198. Build log: `E:\Projects\Gravemarch_lanes\carry\docs\carry_r37\unity_player.log`. The build retry exited 1 before its build method ran. Unity repeatedly timed out contacting the licensing client, logged unknown entitlements for the packages and registered zero packages. Existing AllIn1 demo code then failed to resolve UI, TextMeshPro and Input System types. Package manifests were left intact.
- Expected executable: `E:\Projects\Gravemarch_lanes\carry\Builds\Player_r37_carry_test\Gravemarch.exe`. Requested screenshot directory: `E:\Projects\Gravemarch_lanes\carry\docs\shots\r37_carry\`. No native round-37 player run or PNG has been verified.
- Player command sequence: run `Tools/RunUnityLane.ps1 -Method Gravemarch.CoreEditor.GMCoreBuild.PlayerR37CarryTest -Log docs/carry_r37/unity_player.log`, then `Tools/TestR37Carry.ps1`. Each process gets windowed 1600×900, seed 1 and a lane-local `-savedir`. The script selects `-autotest <shot directory> -carrytest fresh -battles 2`, exits the process, and selects `-carrytest continue -battles 2` in a new process. Continue calls the title button's request and compares all saved carry fields before battle 3. Reports go to `E:\Projects\Gravemarch_lanes\carry\docs\carry_r37\runs\<run-id>\`.
- The unexecuted player probes include separate `loss` and `slots` phases with test-only grants. The slot probe fills six slots and rolls 256 hands in the player. Both phases compare an on-disk mid-battle save and the post-defeat build with the entry snapshot. The `legacy` phase presses Continue on the v1 fixture in a separate savedir. The ordinary bot disables autosaves, so the proof driver explicitly calls Campaign.Save between fights.
- Rules integration: this copy still awards the pre-round-37 shrine build card. The report separates levels gained from all cards chosen. The Rules lane's battle-only shrine gift must replace that extra source. The normal picker is three cards. The existing optional Arena Thin Hands wager explicitly reduces three draws to two. Rules also owns the final Arena/March tuning.
- Domains integration: the current Iron-only Home limits fresh-skill options; verify the opening after the new Home points merge. The Build Sheet can read `build.attack` independently of the six slotted skills. This lane did not change GameContract, ConquestMap or GMMapScreen.

## Dispatcher: final player proof (2026-11-27)

Codex's sandbox cannot start Unity (licensing) or write `.git`, so the dispatcher ran every Unity build, player run and
commit outside the sandbox. A loss-retry was added to `AutoPilotR37.cs` by the dispatcher (a lost proof battle checks
the carry reverted exactly to the entry build, returns to the map and fights again, at most twice).

- Final lane player: `E:\Projects\Gravemarch_lanes\carry\Builds\Player_r37_carry\Gravemarch.exe`
  (`GMCoreBuild.PlayerR37Carry`, GM_DEBUG on as the finals; never `Build/`).
- Final proof run (all five phases PASS, on that player):
  `E:\Projects\Gravemarch_lanes\carry\docs\carry_r37\runs\a33efa8a78154c9cbeda5459638b0c6d\`
  (`Tools\TestR37Carry.ps1 -Player Builds\Player_r37_carry\Gravemarch.exe`).
- Shots: `E:\Projects\Gravemarch_lanes\carry\docs\shots\r37_carry\` (`map_no_hand.png`, `battle_2_hud.png`,
  `battle_2_picker.png`, `continue_map.png`, `six_slots_build_sheet.png`).

| Battle | Province, depth | Level | Picks / target | XP earned |
|---|---|---|---|---|
| 1 | cold_harrow, 1 | 1 -> 10 | 9 / 12 | 1,857 (sword only: Home is Iron-only before the Domains merge) |
| 2 | emberford, 2 | 10 -> 18 | 8 / 8 | 5,953 |
| 3 | graven_hollow, 2 | 18 -> 25 | 7 / 7 | 7,294 |
| 4 | hollowfane, 3 | 25 -> 31 | 6 / 6 | 7,509 |
| 5 | vesper_abbey, 3 | 31 -> 38 | 7 / 6 | 10,169 (4,071 XP damped above target) |

Earlier runs for comparison: pass 1 `runs\0e16ad53...` (9/12/11/9), pass 2 `runs\aa948644...` (8/9/7/6/11, the bot lost
battle 1 twice before winning). One seed, one bot: battles 6-20 are extrapolated, not measured.

Seen in the shots, not fixed: the battle HUD's health bar reads "0 / 0" behind the paused Build Sheet at 0:00 in the
slots phase (the Build Sheet's Life row shows 941/941), likely the shot taken before the first HUD publish.
