# Gravemarch round 37 rules lane

Working copy `E:\Projects\Gravemarch_lanes\rules`, branch `lane/rules`, starting revision `8c5539558a28`. The dispatcher committed the initial implementation as `00cb4b0`, passed Unity SaveChecks with zero errors, built `Builds/Player_r37_rules` and ran the Hold and Loss proofs. The dispatcher owns Unity, builds, player runs and Git. Review-pass changes below are pending dispatcher validation and commit.

## Evidence and outstanding work

Unity's bundled C# compiler accepted the editor runtime, editor tooling and Windows player scripts with zero errors. The warning counts were 96, 112 and 96 respectively, matching the starting revision. The managed checks executed the compiled game code against anchors and edges read from the real Harrowmark scene and passed with zero exceptions. The run used the project's cached Bee response files. [Managed proof](shots/round37/rules/managed/checks.txt)

## Review pass 1

The dispatcher built the seed-1 player from `00cb4b0`. Cold Harrow won in 365.6 seconds, from level 1 to 13. Faster steps raised movement from 1.00 to 1.15 and One more flask raised capacity from 3 to 4. Both returned to their original values at battle end. The chest slot was -1 and the vault offered Leech-Knight's Cuirass, Rimecleaver and Frostbitten Grips. The 70-second loss restored level 13 and gave exactly Graven Hollow one skull. Its peak was also 13. Both player reports recorded zero errors. The four supplied captures show the gift screen, old HUD icons, Graven Hollow's marker and panel, and the vault. [Hold report](shots/round37/rules/Hold/report.txt) and [Loss report](shots/round37/rules/Loss/report.txt).

| Gift | Owned Synty Dark Fantasy glyph |
|---|---|
| Faster swings | Crossed swords, `Status_Attack_02_Stroke` (existing `attack` key) |
| More damage | Clenched fist, `Stat_Strength_02_Stroke` |
| Quicker skills | Hourglass, `Status_Time_01_Stroke` |
| Wider reach | Circular burst, `Status_Critical_01_Stroke` |
| One more flask | Heart-marked potion bottle, `Inventory_Potions_01_Stroke` |
| Protection | Shield, `Status_Defense_01_Stroke` |
| Life steal | Fangs enclosing a small drop, `Status_Vampiric_01_Stroke` and `Status_Bleeding_01_Stroke` (existing `vampiric` and `bleed` keys). The combined silhouette distinguishes it from the Blood Domain. |
| Faster steps | Running figure, `Stat_Speed_01_Stroke` |

All eight glyphs use the pack's `ICON_DarkFantasy_` prefix. The cards and HUD share the glyphs. The bronze-framed gift row anchors just above the health bar's left edge. Hover gives the name, effect and duration. The pause Build Sheet lists held gift names below the province and level. Only shrine hands use the gift legend. A skull occupies its own dark framed slot within the province plate. Two skulls occupy two slots. The two-skull panel line reads "Skulls: 2 (one more captain, elites at 5:15)".

**March history.** The lane's saved source snapshot of `8c5539558a28` shows that `Battle.Begin` returned through `BeginMarch` before `BeginPlaces` and `RoundsPrepare`. `Battle.Update` routed true March to `MarchDirector`, which never opened or ticked a shrine. The two timed shrine calls belonged to the Hold director. Its fixed or seeded `FieldPlaces` placement could run on road *terrain* used for a Hold. This pass removes the additional March marker hook and preserves those Hold and Rounds paths.

**Voluntary exit.** Leaving a live battle from pause returns the entry build, retains earned gear and adds zero skulls. This covers the return-to-map request and the existing Quit to Title button. A hero whose death is already in progress resolves as an ordinary defeat. Quick Play restores its original campaign, build, gear, pending spoils and map selection. Its return suppresses that map visit's save. The proof exercises a win and a loss with actual isolated save and gear files, compares their bytes and modification times, and then exercises a voluntary campaign exit.

**Files changed in this pass**

| Directory | Files |
|---|---|
| `Assets/Gravemarch/Core/Scripts` | `ShrineGifts.cs`, `Battle.cs`, `BattleMarch.cs`, `GM.cs`, `Gear.cs`, `AutoPilot.cs`, `Library.cs` |
| `Assets/Gravemarch/Core/Camera` | `MapPan.cs` |
| `Assets/Gravemarch/Core/Editor` | `RulesR37Build.cs` |
| `Assets/Gravemarch/UI/Scripts` | `GMRuleMarkers.cs`, `GMCard.cs`, `GMSkillStats.cs`, `GMUIStyle.cs`, `GMBattleHud.cs`, `GMPauseScreen.cs` |
| Proof and handoff | `Tools/ProveRulesR37.ps1`, `docs/rules_state_r37.md` |

**Dispatcher reruns:** run `SaveChecks`, then `Build`. Run `Hold`, `Hold1080`, `Loss`, `QuickPlay` and `March` against the rebuilt executable. Finish the current player runs before replacing the executable. `Gravemarch.CoreEditor.RulesR37GiftIcons.Bind` binds the owned sprites to the existing resource library, runs on build or entering Play Mode, and is called by `SaveChecks`. The checked-in script reproduces the bindings. Roslyn's in-memory static checks reported zero errors for runtime, editor tooling and Windows player scripts. The proof runner parsed successfully and the loss comparison was checked with sample log values. The new captures, rollback comparison in a player, Quick Play isolation and March regression await dispatcher results.


| Check executed | Result |
|---|---|
| Real map, seeds 1, 37 and 12345 | Home borders Cold Harrow (Treasure, Hold) and Redwater (Treasure, March) on each seed. Each map kept 5 Lords, 6 Elites, 7 Treasures, 3 Arenas, Home and the boss. |
| Stand-in map, seed 37 | Home borders Blackfen (Treasure, March) and Cold Harrow (Treasure, Hold). Totals are 3 Lords, 1 Elite, 2 Treasures and 1 Arena, plus Home and the boss. An old unsafe Arena was also repaired in the real-map fixture. A paid ending was preserved. |
| Repeated Cold Harrow defeat | Graven Hollow shared Bone and went from 0 to 1 to 2 skulls, then stayed at 2. Blackfen (Hex), Emberford (Blood) and held Gallowgate (Iron) stayed at zero. Capture cleared the skulls. Domains here describe this checkout. |
| Build rollback | Entered at level 34 with 93 XP, lost at level 40 with 8 XP, restored level 34 with 93 XP. The check also mutated and restored tracks, runes, mastery and passives. A win retained the working build. |
| Shrine and first vault | Across 100 seeds each battle dealt two distinct three-gift hands and no third hand. The first vault had an empty Warden chest slot. Seed 37 offered Bonewarden's Mail, Rimecleaver and Frostbitten Grips. |
| Progression | The 20 budgets total 96 picks. The current XP curve requires 8,400 XP for five levels starting at level 40. Arena and March read the curve at runtime. |
| Lord stats on Night | At 3 held, expected level 28, HP 48,931 and base blow 95.90. At 10 held, expected level 63, HP 93,110 and base blow 155.40. The dispatcher is running the duel proofs. |
| Regent baseline at 5 and 14 held | Night 72,000 HP and 67.20 per base blow, Storm 115,200 and 87.36, Eclipse 172,800 and 114.24. These are values from the compiled stat functions. |

**Regent calibration remains open.** `RegentNightHpCarried` currently aliases `RegentNightHp` (72,000), providing a starting target for the level-79 bot. Final-phase DPS, the resulting 100 x DPS health, elapsed time at levels 79 and 34, and the 45-60 second target remain unmeasured. The final-phase log divides damage to the Regent by simulated battle seconds since the last banner. A defeat reports remaining HP and elapsed time, or the banner count if the bot fell earlier. Use the reference run to set the carried constant, rebuild, repeat the reference and early runs against that same number, then check Storm. Core A enables the calibrated branch with `Progression.CarriedLevels`. Debug level or held arguments already select it.

## Gameplay and integration

- **Shrines.** A won circle queues the existing three-card picker. Each offer carries the duration in its text. The eight effects are attack speed x1.25, damage x1.25, cooldown x0.75, area reach x4/3, an extra flask charge and refill, incoming damage x0.80, five percentage points of life steal subject to the existing cap, and movement x1.15. Two owned glyphs fit at the health bar with hover labels. The battle owns the gift collection, clears it on result and logs the stat change on pickup and expiration. Hold and Rounds use their existing challenges. True March has no shrine encounter. A road scene played as a Hold uses normal Hold shrine placement. The altar keeps its pacts. The Warden already granted a build pick and flask alongside eligible gear. Carry owns that pick.
- **Defeat and skulls.** GM snapshots before the battle reset and deals into a detached build. During a battle the save uses the entry build. Settlement restores the entry build on defeat, keeps the build on victory and preserves the independent gear ledger. Quick Play uses a disposable campaign. Skull eligibility follows actual borders in either direction, the current province Domain and current ownership from battle one. Each eligible neighbour gains one up to two. The lost province keeps its count. A faction captain joins Hold or a Lord's Hold at 120 seconds, or March at the first wall opening or 120 seconds. Two skulls add two faction elites at 315 seconds. Arena uses waves 9 and 18. Map markers and the province panel show the count. The loss flash and staggered drops last at most 2.6 seconds and a click skips them.
- **Map and gear.** After field, Arena and saved overrides, breadth-first search moves an unsafe encounter to the nearest eligible Treasure outside Home's frontier. Province ID breaks equal-distance ties. The swap moves the encounter and its field, preserves the Domain attached to each province and skips paid endings. The save adds sparse `skulls` and `encounterOverrides` lists. Missing skull data defaults to zero. The first vault offers armour, weapon and gloves. A fresh first battle also suppresses a Reliquary's gear so it cannot pay ahead of the vault. The Reliquary still grants its XP.
- **Combat tuning.** `Progression` owns both 20-entry tables, Lord and Arena strength curves, tier factors, skull schedule and cap. Lords scale from expected entry level at held count. Arena distributes the budget through 20 waves and banks its picks for breaks, including the final break. March weights the road, three ambushes and site guards, with final settlement for skipped enemies and fractional XP. Both sum `BuildData.XpToNext` for the requested levels and account for XP already earned. Regent blows use the DK-4 base and the selected tier. The court keeps its time ramp. The bearer sequence, duels and damage cap use the existing encounter flow. Player-loop difficulty, especially the under-levelled Arena and early Regent, is open.

## Files and ownership

Paths below are relative to this checkout. Each new Unity script includes its importer `.meta`.

| Location | Files and edits |
|---|---|
| `Assets/Gravemarch/Core/Scripts`, new | `Progression.cs`, `ProgressionDebug.cs`, `CampaignRules.cs`, `ShrineGifts.cs`, `BattleRules.cs` |
| Same directory, shared merge points | `GM.cs` - build lifecycle, gear, Quick Play and debug entry. `Build.cs` - copy mutable build state. `Stats.cs`, `SkillTracks.cs` - apply temporary gifts. `Campaign.cs` - save/load, map repair order, stand-in encounters and loot. `AutoPilot.cs` - reuse pick scoring, capture gift/vault/map proofs. `BattleRegent.cs` - tier constants and final-phase measurement, with a single Night baseline for Quick. |
| Same directory, encounter code | `Battle.cs`, `BattlePlaces.cs`, `FieldPlaces.cs`, `BattleRounds.cs`, `BattleArena.cs`, `BattleMarch.cs` |
| `Assets/Gravemarch/UI/Scripts` | New `GMRuleMarkers.cs` draws gift and skull overlays. `GMProvinceTag.cs` and `GMBattleHud.cs` invoke it. Shared `GMMapScreen.cs` adds one province-panel call. `GMCard.cs`, `GMLevelUpScreen.cs`, `GMResultScreen.cs` and `GMGrounds.cs` update text and gift rendering. |
| Build and proof | `Assets/Gravemarch/Core/Editor/RulesR37Build.cs`, `Tools/ProveRulesR37.ps1`, `Tools/VerifyRulesR37.py`, `Tools/RulesR37Checks.cs` |

`Core/Contracts/GameContract.cs` has zero changes. `ConquestMap.cs` has zero changes. Existing owned sprites are bound to the Core library by the editor and resolved through Library.Icon in the player. `Gravemarch.CoreEditor.RulesR37Build.Player` reproduces the executable and `Gravemarch.CoreEditor.RulesR37Build.SaveChecks` exercises Unity's save serializer.

## Reproduce

```powershell
$lane = 'E:\Projects\Gravemarch_lanes\rules'
$proof = Join-Path $lane 'Tools\ProveRulesR37.ps1'
python -X utf8 (Join-Path $lane 'Tools\VerifyRulesR37.py')
powershell.exe -NoProfile -ExecutionPolicy Bypass -File $proof -Case Build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File $proof -Case SaveChecks
```

Run each player case with the same PowerShell command, substituting its name for `Build`. The wrapper checks the protected main player paths, runs a visible seed-1 bot and passes a lane-local save directory per case. The executable target is `Builds\Player_r37_rules\Gravemarch.exe`. Logs and shots go under `docs\shots\round37\rules\<Case>\`. Any player files named below are expected outputs.

| Case | What to inspect |
|---|---|
| `Hold`, `Hold1080` | Cold Harrow at 1600x900 and 1920x1080. Inspect `37_shrine_cards.png`, `37_shrine_hud.png` and `37_shrine_pause.png` for legibility, placement, the legend and held gift names. Inspect `37_vault_choices.png` for the first vault. |
| `Loss`, `Skull1`, `Skull2` | Loss enters at level 1 and ends at 200 seconds. The wrapper requires peak > entry and restored == entry. On default zoom inspect `37_loss_seq_1.png` at 0.3 s, `37_loss_seq_2.png` at 1.2 s and `37_loss_seq_3.png` at 2.8 s. `37_loss_map.png` centres the camera on Cold Harrow and selects the changed neighbour for its panel. The Graven Hollow cases exercise 1 and 2 skulls, ending at 125 and 320 seconds. |
| `QuickPlay` | Run the debug panel's Quick Play entry point from the map. The wrapper requires campaign, gear and file checks after both outcomes and a voluntary campaign exit with zero skulls. |
| `SaveChecks` | Editor checks JSON round trips and a legacy save missing the skull field. The standalone managed check above covers the three map seeds and kind totals. |
| `Lord3`, `Lord10` | Graven Hollow at levels 28 and 63. Read starting HP, blow damage, hero level, duel duration and result. |
| `Arena`, `March` | Rimewatch and Redwater at level 40, 5 held. Compare the entry/exit levels, table budget, seconds and result. The expected finish on a win is level 45. |
| `Regent79`, `Regent34`, `Storm79`, `Storm34` | Pale Keep on Night and Storm at levels 79 / 34 and held counts 14 / 5. Inspect the tier, HP, blow, last-banner DPS and outcome in `player.log` and the encounter timeline in `report.txt`. |

`-startlevel N` deals up to N-1 starting picks with the normal bot scoring from level one. `-heldcount N` sets tuning and simulates an autotest conquest from seeded province gear unless explicit gear overrides are present. This approximates equipment and leaves Sigil history unsimulated. Quick Play keeps the user's actual gear. `-startskulls 0|1|2` and `-loseat <battle-seconds>` are test-only. These four arguments are gated to autotest or Quick Play. `-enemytier 2` is the existing Storm override.

The round and progression briefs, Fable's Regent brief in the main project's read-only docs, and Claude's read-only Gravemarch hub and progression-curve reference informed this implementation.
