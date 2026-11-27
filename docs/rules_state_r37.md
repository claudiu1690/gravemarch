# Gravemarch round 37 rules lane

## Dispatcher final results (Claude, 2026-11-27)

Commits on `lane/rules`: `00cb4b0` (pass 1), `bc9897f` (review 1), `ce5b590` (review 2), `723300c` (carried Regent number), plus this doc.
Final player: `Builds/Player_r37_rules/Gravemarch.exe` (built from `723300c`). `Tools/RunUnity.ps1` is lane-local and not committed.

| Case (final or noted build) | Result |
|---|---|
| Hold (final) | Cold Harrow won 365.6 s, level 1 -> 15 (13 and 14 on earlier runs; table 12; the XP curve is Carry's). Two gifts applied and expired at battle end. Gift layout PASS at 1600x900 and 1920x1080, 0 exceptions. First vault: chest slot -1, 1 of 3 (cuirass, Rimecleaver, Frostbitten Grips). |
| Loss (final-1 build) | Lost at 200 s: entry 1, peak 6, restored 1. Graven Hollow (unheld, Bone) 0 -> 1; Blackfen (Hex), Emberford (Blood), Home: 0. Sequence shots `Loss/37_loss_seq_1..3.png`, `37_loss_map.png`. |
| QuickPlay (review-1 build) | Win, loss and voluntary exit restore campaign and gear; voluntary exit gives no skulls. |
| Skull1 / Skull2 | 1 skull: extra Bone Captain at 120 s. 2 skulls: captain at 120 s + two rank-2 elites (Necromancer of the Pale Court) at 315 s. Rollback 29 -> 28 and 66 -> 63. |
| Lord3 / Lord10 | 3 held: Lord 48,931 HP, blow 95.9, hero L34 at the duel, duel 25.0 s, won. 10 held: 93,110 HP, blow 155.4, hero L67, duel 23.0 s, won (final-1 build). |
| Arena (final-1 build) | Rimewatch, L40 / 5 held: won 327.2 s, level 40 -> 45 (table 5). |
| March (review-2 build) | Redwater, L40 / 5 held, enemies x4.9 HP / x1.975 blows: won 111.5 s, 40 -> 45 (table 5) but **0 damage, 0 flasks; the pursuit never reached the bot**. Pressure target NOT met (see open items). |
| Regent, ordinary | Night 72,000 (RegentBaseline, held 4) / Storm 115,200; blows 67.2 / 87.36. Unchanged by held count. |
| Regent, carried (final) | `RegentNightHpCarried` = **1,900,000**. Level 79 / 14 held: won, total 169.5 s, duels 20% / 20%, final fight **51.0 s** (target 45-60), DPS 22,215. How it was set: 100 x D with D measured over a 3.4 s window (1,070,000) was far too low; D over the whole final fight = 25,227 -> 2,520,000 gave a 66.3 s final fight; x 50 / 66.3 once -> 1,900,000. |
| Regent, weak hero | At 1,070,000: L34 / 5 held won after 378 s (final 223 s); Storm 1,712,000 L34 won after 540 s (final 393 s). At 1,900,000 (final): L34 / 5 held won after **586 s** (duels 6.0% / 5.1%, final fight 440 s, DPS 3,833): arriving early is a long, slow fight, as designed. |

Open items for the lead: March is still trivial for a bot with a level-40 card build (ranged skills clear the road before contact; scaling alone does not create pressure; pursuit speed/spawn timing would be the next lever, or this resolves once Carry's 6-slot limit lands). The level-79 build is simulated by `-startlevel` with today's card pools (no 6-slot limit), so every carried number (Lords, Arena, March, Regent 1.9M) must be re-measured after Carry merges. Pause-menu exit mid-battle restores the entry build without skulls.

Working copy `E:\Projects\Gravemarch_lanes\rules` on `lane/rules`. The dispatcher committed the initial implementation as `00cb4b0` and review pass 1 as `bc9897f`. Review pass 2 is in the working tree. The dispatcher owns Unity validation, builds, player runs and Git.

## Dispatcher evidence

The initial Unity SaveChecks passed with zero errors. The following results come from the dispatcher's visible seed-1 players. The two Hold screenshots at 900p and 1080p show the right glyphs and the overlap with skill pips. The loss screenshots show the drop and the settled skull on Graven Hollow. Each case has a `player.log` and `report.txt` under [the proof directory](shots/round37/rules/).

| Case | Observed result before the current edits |
|---|---|
| Hold and first vault | Initial Cold Harrow won in 365.6 s, level 1 → 13. Two gifts applied and expired. The Warden chest slot was −1. The vault offered Leech-Knight's Cuirass, Rimecleaver and Frostbitten Grips. On the review build both resolutions showed the gift legend and pause sheet. Their retained player logs show level 1 → 14 and `GMRuleMarkers.DrawGifts` exceptions (four at 900p and two in the retained 1080p log). Hold pick totals may vary on this pre-Carry build. |
| Loss | Cold Harrow at 200 s. Entry level 1, peak 6, restored 1. Only Graven Hollow, an unheld Bone neighbour, went 0 → 1. The Hex and Blood neighbours and held Home stayed at zero. |
| QuickPlay | Win and loss restored campaign and gear. The proof compared file contents and modification times. Voluntary exit restored level 1 from 3 and awarded zero skulls. |
| Skull1 | Graven Hollow, L28, 3 held. Extra Bone Captain at 120 s. Forced loss at 125 s, level 29 → 28. |
| Skull2 | Graven Hollow, L63, 10 held. Extra captain at 120 s, two Necromancers of the Pale Court at 315 s. Forced loss at 320 s, level 66 → 63. |
| Lord3 | 3 held, 48,931 HP and 95.9 damage per blow. Hero entered at L28 and duelled at L34. Won the duel in 25.0 s and the battle in 389.7 s, six picks. |
| Lord10 | 10 held, 93,110 HP and 155.4 per blow. Hero entered at L63 and duelled at L67. Won the duel in 22.9 s and the battle in 387.5 s, four picks. |
| Arena | Rimewatch, L40, 5 held. Won in 328.0 s at L45, five picks. |
| March | Redwater Ford, L40, 5 held. Won in 106.7 s at L45, five picks. Damage taken 0, flasks used 0, lowest life 100%. The pursuing host never reached the hero. Walls opened at 27, 55 and 84 s. |
| Home frontier | Real Harrowmark seeds 1, 37 and 12345 each gave Home two neighbours, Cold Harrow (Treasure/Hold) and Redwater (Treasure/March). Each kept 5 Lords, 6 Elites, 7 Treasures and 3 Arena modes plus Home and the boss. |

Earlier managed checks covered a legacy save, a paid ending, skulls capped at two then cleared on capture, rollback of skills, runes, mastery and passives, and two disjoint three-gift hands across 100 seeds. In the smaller stand-in, seed 37 kept 3 Lords, 1 Elite, 2 Treasures and 1 Arena. [Managed results](shots/round37/rules/managed/checks.txt)

## Regent measurement

These are the dispatcher’s runs **before** increasing carried HP. Duel shares are percentages of the Regent’s maximum HP reported at each duel end. Final damage is the measured HP lost from the last banner to death.

| Reference | Max HP / blow | Duel 1 / 2 | Final damage | Final seconds | Final DPS | Total seconds |
|---|---:|---:|---:|---:|---:|---:|
| Night, L79 / 14 held | 72,000 / 67.20 | 20% / 20% | 36,297 | 3.399 | 10,677.86 | 86.7 |
| Night, L34 / 5 held | 72,000 / 67.20 | 20% / 20% | 43,200 | 16.664 | 2,592.48 | 118.7 |
| Storm, L79 / 14 held | 115,200 / 87.36 | 20% / 20% | 61,995 | 5.067 | 12,236.24 | 90.2 |

Superseded: see "Dispatcher final results" (carried Night health is now **1,900,000**; Storm 3,040,000, Eclipse 4,560,000). A debug starting level, debug held count or `Progression.CarriedLevels` selects the carried values. Ordinary play with the flag false uses `RegentNightHp` of 72,000, then 115,200 and 172,800 on Storm and Eclipse. Blows use the DK-4 base through the fixed tier factors, giving 67.20, 87.36 and 114.24.

The new `[Rules] Regent result` line records outcome, total simulated battle seconds, banners, each duel's share, last-banner timestamp, final seconds, HP at the final opening, net HP damage, DPS and remaining HP. A partial duel reports its share on loss. An unreached duel says `unstarted`. Last banner `-1` and final seconds `0` mean the final phase never began. On a win the damage window closes on death, before the victory delay. A loss closes the window at battle end. `Battle.Update` sends the Keep through `RegentDirector` and returns before the Hold duration check. The bot has a 1,500-second **wall-clock** watchdog in `AutoPilot.Fight`. A timeout emits a partial summary and fails the wrapper. New L79 final duration (target 45–60 s), L34 survival and Storm times await the dispatcher.

## Review pass 2 changes

- **Gift HUD.** The failing player instruction at offset `0x00178` called `rootCanvas` on a detached TMP label's null `canvas`. Drawing now checks the label, canvas and components, hides gifts during teardown and clears hover. Slots align vertically with the health bar, immediately left of the full level label rectangle, growing leftwards. The socket and glyph are 122 and 104 design units. The proof logs both screen-space slot rectangles, the nearby HUD rectangles and any intersections once both gifts are held. The Hold wrappers require a PASS at their requested resolution and fail on an overlap, missing evidence or a player exception.
- **March.** Let `L = Progression.ExpectedLevel(held)`. Road HP gains the multiplier `1 + 0.10 × (L − 1)` and blows gain `1 + 0.025 × (L − 1)`. Both equal 1 on battle one. At five held they are **4.900× HP and 1.975× blows**. Common road functions apply the multipliers once to road groups, ambushes, site guards, the pursuit and March skull spawns. Distance, tier and pursuit enrage still use their existing factors. This pass changes enemy strength only. Longer-lived enemies at walls give the pursuing front time to close. The result logs total damage divided by entry max life, minimum life fraction, flask use and first contact (`-1` means never). The target is a win with five picks and about 20–50% of entry life taken, with a flask used or life coming close to the flask threshold. A damage-free run fails. The wrapper flags other departures from the pressure target for review.
- **Elite pack.** The ordinary 5:15 Hold event uses `kElite` via `Rise`. Two skulls also spawn two `kElite` at 315 s, with zero XP. `UseFaction` selects `EnemyKind.Necromancer` or `EnemyKind.CinderWitch`. Both set `elite = true` and resolve to rank 2 and `rank_ring_elite` in `Horde`. The elite ring keeps its existing violet colour: Codex's scarlet recolour of `GMFxRanks.cs` and the two `Rank_elite` materials was reverted by the dispatcher (not requested; a global look change belongs to the owner). The editor check only verifies the ring prefab exists. `Skull2` now requires two rank-2 spawn lines at 315 s.
- **Icon generation.** `GMCoreBuild.Generate` now calls the idempotent rules icon binder after the Core library has been regenerated and saved. The prebuild and Play Mode callbacks also cover code-only builds.

The following files changed in pass 2.

| Directory | Files |
|---|---|
| `Assets/Gravemarch/UI/Scripts` | `GMRuleMarkers.cs` |
| `Assets/Gravemarch/Core/Scripts` | `AutoPilot.cs`, `Battle.cs`, `BattleMarch.cs`, `BattleRegent.cs`, `BattleRules.cs`, `Progression.cs` |
| `Assets/Gravemarch/Core/Editor` | `GMCoreBuild.cs`, `RulesR37Build.cs` |
| Proof and handoff | `Tools/ProveRulesR37.ps1`, `docs/rules_state_r37.md` |

## Integration

1. Merge the rules sources (no FX files). For a full regeneration run `Gravemarch.CoreEditor.GMCoreBuild.Generate`. It calls `Gravemarch.CoreEditor.RulesR37GiftIcons.Bind` after rebuilding the library. Core A may rerun `Bind` independently on the generated resource. It resolves the owned Synty assets by path, updates six `gift.*` and two `rules.*` keys, and saves the library.
2. Run `Gravemarch.CoreEditor.RulesR37Build.SaveChecks`, then `Gravemarch.CoreEditor.RulesR37Build.Player`. The latter calls `GMCoreBuild.BuildExe(false, "Builds/Player_r37_rules/Gravemarch.exe")`. The wrapper below invokes these entry points through the lane's `RunUnity.ps1`.
3. After Carry's level/card save is integrated, enable `Progression.CarriedLevels` for normal carried conquests. Preserve the single `RegentNightHp` baseline used by Quick and the separate measured-hero constant. Rerun the two Night references with the integrated build.

| Shared file | Rules hunks to retain during merge |
|---|---|
| `GM.cs` | `StartBattle` snapshots the campaign build before battle initialization, sets effective held count, entry level/XP, skulls and first-vault suppression, and deals the debug build when requested. At settlement keep acquired gear, call `SettleBuild`, apply skulls only on a genuine conquest loss, and clear them on capture. Keep the Quick Play disposable campaign/gear restore and the voluntary map/title exit. Carry's persistent build must enter before the snapshot. |
| `Battle.cs` | Keep the forced-loss clock, skull reinforcement tick, shrine gift hand before queued levels, gift cleanup, first vault and held-count Lord duel functions. `End` keeps result logging and calls the Regent/March measurement methods before settlement. Merge Carry’s XP curve and pick delivery through the normal level gate. |
| `Campaign.cs` | Retain the sparse `skulls` and `encounterOverrides` save lists, old-save defaults, first-vault loot and final `FinishMapRules` calls on stand-in and real maps. Carry should serialize the entry build on a mid-battle save. Domains supplies the live province/Lord Domain tables. Rules moves encounters and fields independently of those payouts. |
| `AutoPilot.cs` | Keep the shared bot pick scorer, simulated start, Quick Play isolation checks, gift/vault and loss sequence captures. This pass adds the two-slot geometry proof and the Regent timeout summary. |
| `BattleRegent.cs` | Keep fixed tier HP/blows, ward/duel/last-banner bookkeeping, final DPS and total battle time. Quick's targeting change can merge separately. |
| `GMMapScreen.cs` | One additive call, `GMRuleMarkers.AddSkullLine(sel.id, currentLoot)`, in the province loot panel. Domains owns the panel layout. |
| `MapPan.cs` | `FrameProvinceForProof` frames the lost province for the settled autotest shot through the existing camera bounds. The three sequence shots use normal map zoom. |
| `Build.cs`, `Stats.cs`, `SkillTracks.cs` | Preserve the build copy and temporary stat hooks alongside Carry's card/slot fields and Domains' bonuses. Extend `CopyForBattle` for any newly mutable build collections. |
| `GMCoreBuild.cs`, `Library.cs`, `Gear.cs` | Retain the post-generation binder, icon-cache invalidation and isolated Quick Play gear persistence. |

Rules added zero fields or events to `Core/Contracts/GameContract.cs`. `ConquestMap.cs` has no rules hunks.

## Gameplay and existing proofs

Eligible unheld neighbours in the lost province's current Domain gain one skull up to two from the first battle. Capture clears the count. A captain joins at 120 s on Hold and Lord Hold, or at the first opened wall or 120 s on March. Two skulls add the 315 s elite pair. Arena uses waves 9 and 18. Map badges reserve one plate slot per skull. The skippable flash and drops finish within 2.6 s. Voluntary return from a live battle restores the entry build, keeps gear and awards zero skulls.

A won shrine offers three distinct gifts. Two shrines can deal two disjoint hands. The battle owns and expires the effects. Cards, HUD and pause sheet identify the gift and its duration. The Warden's existing card pick remains with Carry. The first new-save gear piece comes from the vault's three-way choice. The first battle suppresses Warden and Reliquary gear before that choice. The altar retains its pacts. Source at `8c5539558a28` routed true March through `BeginMarch` and `MarchDirector` before opening Hold/Rounds shrines. A road scene used as a Hold still receives the original shrine placement.

| Gift and effect | Owned Dark Fantasy glyph |
|---|---|
| Faster swings, +25% attack speed | `Status_Attack_02_Stroke`, crossed swords |
| More damage, +25% damage | `Stat_Strength_02_Stroke`, fist |
| Quicker skills, 25% shorter cooldown | `Status_Time_01_Stroke`, hourglass |
| Wider reach, one third more area reach | `Status_Critical_01_Stroke`, circular burst |
| One more flask, +1 capacity and refill | `Inventory_Potions_01_Stroke`, heart-marked potion |
| Protection, 20% less incoming damage | `Status_Defense_01_Stroke`, shield |
| Life steal, +5 percentage points up to the existing cap | `Status_Vampiric_01_Stroke` with `Status_Bleeding_01_Stroke`, fangs around a drop |
| Faster steps, +15% speed | `Stat_Speed_01_Stroke`, runner |

The map repairs unsafe Home neighbours after field overrides and saved rolls. It swaps the encounter with the nearest eligible Treasure outside the frontier, breaks ties by province ID and preserves paid endings. `Progression` holds both 20-battle tables (96 total picks). Lord HP and blows follow expected level for the held count. Arena distributes picks across 20 wave breaks. March budgets the road, three ambushes and site guards and settles remaining XP at the finish. Both read the sum of `BuildData.XpToNext` across the next `Picks(held)` levels, less entry XP. With the pre-Carry curve, five levels from L40 cost 8,400 XP.

Other rules sources from the two committed passes include `CampaignRules`, `ProgressionDebug`, `ShrineGifts`, `BattlePlaces`, `FieldPlaces`, `BattleRounds` and `BattleArena`. UI hooks include `GMBattleHud`, `GMProvinceTag`, `GMCard`, `GMLevelUpScreen`, `GMPauseScreen`, `GMUIStyle`, `GMSkillStats`, `GMGrounds` and `GMResultScreen`. The owned sprite references live in `Core/Resources/GMCoreLibrary.asset`.

## Dispatcher reruns

Run these cases in order against this pass. The wrapper launches visible windows, checks for protected main players, and puts each save under `Builds\testsave_r37_rules\<Case>`. An existing player must finish before rebuilding the executable.

~~~powershell
$proof = 'E:\Projects\Gravemarch_lanes\rules\Tools\ProveRulesR37.ps1'
foreach ($case in 'SaveChecks','Build','Hold','Hold1080','Skull2','March','RegentBaseline','Regent79','Regent34','Storm79','Storm34') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File $proof -Case $case
    if ($LASTEXITCODE -ne 0) { throw "$case failed" }
}
~~~

- `Hold` and `Hold1080` require the two-slot `gift layout PASS` line and fresh `37_shrine_cards.png`, `37_shrine_hud.png`, `37_shrine_pause.png` and `37_vault_choices.png`. Inspect the gap to the level label and skill pips at both resolutions.
- `Skull2` checks the timed pair. `March` records survival, five picks, pressure and first contact. `RegentBaseline` starts Night with both progression overrides omitted and forces a loss at 12 s to prove the original 72,000 HP. `Regent79` and `Regent34` compare Night at 14 and 5 held. `Storm79` and `Storm34` repeat that comparison with `-enemytier 2`.
- For the previous proofs use the same wrapper with `Loss`, `QuickPlay`, `Skull1`, `Lord3`, `Lord10` or `Arena`. The `Loss` directory contains `37_loss_seq_1.png`, `_2.png`, `_3.png` and the framed `37_loss_map.png`. The [managed checks](../Tools/VerifyRulesR37.py) exercise the real-map seeds and legacy migration.
- `-startlevel N` deals N−1 picks with normal bot scoring. `-heldcount N` supplies tuning and simulates seed-based provincial gear unless explicitly overridden. Historical Sigil choices are unsimulated. `-startskulls 0|1|2` and `-loseat <seconds>` set up reinforcement and loss proofs. These four options apply in autotest or Quick Play. `-giftpause`, `-lossseq` and `-quickproof` select player proof actions.

Local review found zero Roslyn errors in the edited runtime, editor and Windows player scripts and zero PowerShell parser errors. Reading the serialized HUD at 1600×900 put the two 50.8 px sockets at x=225.0 and 166.7, y=20.4 from the bottom. At 1920×1080 the 61 px sockets start at x=270 and 200, y=24.5. Both layouts cleared the 40 inspected health, level, flask, skill and pip rectangles. See the dispatcher's final results at the top of this file. The under-levelled Arena difficulty and integrated Carry build also remain unmeasured.
