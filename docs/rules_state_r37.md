# Gravemarch round 37 ? Rules lane

Working copy `E:\Projects\Gravemarch_lanes\rules`, branch `lane/rules`, starting revision `8c5539558a28`. The changes are in the working tree. This session cannot create `.git/index.lock`, so there is no lane commit. The supplied lane-local `Tools/RunUnity.ps1` is excluded from the change set.

## Evidence and outstanding work

Unity's bundled C# compiler accepted the editor runtime, editor tooling and Windows player scripts with zero errors. The warning counts were 96, 112 and 96 respectively, matching the starting revision. The managed checks executed the compiled game code against anchors and edges read from the real Harrowmark scene and passed with zero exceptions. The run used the project's cached Bee response files. [Managed proof](shots/round37/rules/managed/checks.txt)

Unity exited with code 198 before running the build method. The licensing client reported an unavailable access token and no matching headless editor entitlement. On the later retry there were other Unity editors running, and Windows denied the wrapper's process command-line query. No rules-lane player or screenshots were produced. Editor JSON round trips, visible bot outcomes, HUD layout, map animation, Quick Play return and the Regent ending still need a licensed run. The exception count above covers only the managed proof. [Unity build log](r37_rules_build.log)

| Check executed | Result |
|---|---|
| Real map, seeds 1, 37 and 12345 | Home borders Cold Harrow (Treasure, Hold) and Redwater (Treasure, March) on each seed. Each map kept 5 Lords, 6 Elites, 7 Treasures, 3 Arenas, Home and the boss. |
| Stand-in map, seed 37 | Home borders Blackfen (Treasure, March) and Cold Harrow (Treasure, Hold). Totals are 3 Lords, 1 Elite, 2 Treasures and 1 Arena, plus Home and the boss. An old unsafe Arena was also repaired in the real-map fixture. A paid ending was preserved. |
| Repeated Cold Harrow defeat | Graven Hollow shared Bone and went from 0 to 1 to 2 skulls, then stayed at 2. Blackfen (Hex), Emberford (Blood) and held Gallowgate (Iron) stayed at zero. Capture cleared the skulls. Domains here describe this checkout. |
| Build rollback | Entered at level 34 with 93 XP, lost at level 40 with 8 XP, restored level 34 with 93 XP. The check also mutated and restored tracks, runes, mastery and passives. A win retained the working build. |
| Shrine and first vault | Across 100 seeds each battle dealt two distinct three-gift hands and no third hand. The first vault had an empty Warden chest slot. Seed 37 offered Bonewarden's Mail, Rimecleaver and Frostbitten Grips. |
| Progression | The 20 budgets total 96 picks. The current XP curve requires 8,400 XP for five levels starting at level 40. Arena and March read the curve at runtime. |
| Lord stats on Night | At 3 held, expected level 28, HP 48,931 and base blow 95.90. At 10 held, expected level 63, HP 93,110 and base blow 155.40. Duel times and outcomes are unmeasured. |
| Regent baseline at 5 and 14 held | Night 72,000 HP and 67.20 per base blow, Storm 115,200 and 87.36, Eclipse 172,800 and 114.24. These are values from the compiled stat functions. |

**Regent calibration remains open.** `RegentNightHpCarried` currently aliases `RegentNightHp` (72,000), providing a starting target for the level-79 bot. Final-phase DPS, the resulting 100 ? DPS health, elapsed time at levels 79 and 34, and the 45?60 second target remain unmeasured. The final-phase log divides damage to the Regent by simulated battle seconds since the last banner. A defeat reports remaining HP and elapsed time, or the banner count if the bot fell earlier. Use the reference run to set the carried constant, rebuild, repeat the reference and early runs against that same number, then check Storm. Core A enables the calibrated branch with `Progression.CarriedLevels`. Debug level or held arguments already select it.

## Gameplay and integration

- **Shrines.** A won circle queues the existing three-card picker. Each offer carries the duration in its text. The eight effects are attack speed ?1.25, damage ?1.25, cooldown ?0.75, area reach ?4/3, an extra flask charge and refill, incoming damage ?0.80, five percentage points of life steal subject to the existing cap, and movement ?1.15. Two owned glyphs fit at the health bar with hover labels. The battle owns the gift collection, clears it on result and logs the stat change on pickup and expiration. Hold and Rounds use their existing challenges. March binds authored `Shrine_A` and `Shrine_B` markers where present. The current road scenes supplied no matching markers in the scene text inspected. The altar keeps its pacts. The Warden already granted a build pick and flask alongside eligible gear. Carry owns that pick.
- **Defeat and skulls.** GM snapshots before the battle reset and deals into a detached build. During a battle the save uses the entry build. Settlement restores the entry build on defeat, keeps the build on victory and preserves the independent gear ledger. Quick Play uses a disposable campaign. Skull eligibility follows actual borders in either direction, the current province Domain and current ownership from battle one. Each eligible neighbour gains one up to two. The lost province keeps its count. A faction captain joins Hold or a Lord's Hold at 120 seconds, or March at the first wall opening or 120 seconds. Two skulls add two faction elites at 315 seconds. Arena uses waves 9 and 18. Map markers and the province panel show the count. The loss flash and staggered drops last at most 2.6 seconds and a click skips them.
- **Map and gear.** After field, Arena and saved overrides, breadth-first search moves an unsafe encounter to the nearest eligible Treasure outside Home's frontier. Province ID breaks equal-distance ties. The swap moves the encounter and its field, preserves the Domain attached to each province and skips paid endings. The save adds sparse `skulls` and `encounterOverrides` lists. Missing skull data defaults to zero. The first vault offers armour, weapon and gloves. A fresh first battle also suppresses a Reliquary's gear so it cannot pay ahead of the vault. The Reliquary still grants its XP.
- **Combat tuning.** `Progression` owns both 20-entry tables, Lord and Arena strength curves, tier factors, skull schedule and cap. Lords scale from expected entry level at held count. Arena distributes the budget through 20 waves and banks its picks for breaks, including the final break. March weights the road, three ambushes and site guards, with final settlement for skipped enemies and fractional XP. Both sum `BuildData.XpToNext` for the requested levels and account for XP already earned. Regent blows use the DK-4 base and the selected tier. The court keeps its time ramp. The bearer sequence, duels and damage cap use the existing encounter flow. Player-loop difficulty, especially the under-levelled Arena and early Regent, is open.

## Files and ownership

Paths below are relative to this checkout. Each new Unity script includes its importer `.meta`.

| Location | Files and edits |
|---|---|
| `Assets/Gravemarch/Core/Scripts`, new | `Progression.cs`, `ProgressionDebug.cs`, `CampaignRules.cs`, `ShrineGifts.cs`, `BattleRules.cs` |
| Same directory, shared merge points | `GM.cs` ? build lifecycle, gear, Quick Play and debug entry. `Build.cs` ? copy mutable build state. `Stats.cs`, `SkillTracks.cs` ? apply temporary gifts. `Campaign.cs` ? save/load, map repair order, stand-in encounters and loot. `AutoPilot.cs` ? reuse pick scoring, capture gift/vault/map proofs. `BattleRegent.cs` ? tier constants and final-phase measurement, with a single Night baseline for Quick. |
| Same directory, encounter code | `Battle.cs`, `BattlePlaces.cs`, `FieldPlaces.cs`, `BattleRounds.cs`, `BattleArena.cs`, `BattleMarch.cs` |
| `Assets/Gravemarch/UI/Scripts` | New `GMRuleMarkers.cs` draws gift and skull overlays. `GMProvinceTag.cs` and `GMBattleHud.cs` invoke it. Shared `GMMapScreen.cs` adds one province-panel call. `GMCard.cs`, `GMLevelUpScreen.cs`, `GMResultScreen.cs` and `GMGrounds.cs` update text and gift rendering. |
| Build and proof | `Assets/Gravemarch/Core/Editor/RulesR37Build.cs`, `Tools/ProveRulesR37.ps1`, `Tools/VerifyRulesR37.py`, `Tools/RulesR37Checks.cs` |

`Core/Contracts/GameContract.cs` has zero changes. `ConquestMap.cs` has zero changes. Existing owned sprites are resolved at runtime. The integration uses no new baked assets. `Gravemarch.CoreEditor.RulesR37Build.Player` reproduces the executable and `Gravemarch.CoreEditor.RulesR37Build.SaveChecks` exercises Unity's save serializer.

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
| `Hold` | First Cold Harrow win. Compare `37_shrine_cards.png` and `37_shrine_hud.png` with apply/expiration lines in `player.log`. Inspect `37_vault_choices.png`, the first-vault chest slot, the three gear offers and the selected piece. |
| `Loss`, `Skull1`, `Skull2` | Cold Harrow loss at 70 seconds. Inspect the rollback and neighbour delta in `player.log` and `09_map_after_1.png`. The Graven Hollow cases exercise one and two skulls, with forced endings at 125 and 320 seconds. |
| `SaveChecks` | Editor checks JSON round trips and a legacy save missing the skull field. The standalone managed check above covers the three map seeds and kind totals. |
| `Lord3`, `Lord10` | Graven Hollow at levels 28 and 63. Read starting HP, blow damage, hero level, duel duration and result. |
| `Arena`, `March` | Rimewatch and Redwater at level 40, 5 held. Compare the entry/exit levels, table budget, seconds and result. The expected finish on a win is level 45. |
| `Regent79`, `Regent34`, `Storm79`, `Storm34` | Pale Keep on Night and Storm at levels 79 / 34 and held counts 14 / 5. Inspect the tier, HP, blow, last-banner DPS and outcome in `player.log` and the encounter timeline in `report.txt`. |

`-startlevel N` deals up to N?1 starting picks with the normal bot scoring from level one. `-heldcount N` sets tuning and simulates an autotest conquest from seeded province gear unless explicit gear overrides are present. This approximates equipment and leaves Sigil history unsimulated. Quick Play keeps the user's actual gear. `-startskulls 0|1|2` and `-loseat <battle-seconds>` are test-only. These four arguments are gated to autotest or Quick Play. `-enemytier 2` is the existing Storm override.

The round and progression briefs, Fable's Regent brief in the main project's read-only docs, and Claude's read-only Gravemarch hub and progression-curve reference informed this implementation.
