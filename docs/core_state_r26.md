# Core A state, round 26 (step 5, round 2): the Arena, "The Gauntlet"

Brief: `docs/briefs/r26_arena.md` (Core A). Design: spec `r23_step5_spec.md` sections 3 and 4.
Test player: `Builds/Player_r26_corea` (`GMCoreBuild.PlayerR26Test` / `PlayerR26Quick`; `Build/` not touched).
Status: **done; final round 26 build in `Build/`** (2026-11-23 21:24, lead's GO). Round 25's build kept in `Build_previous/`.

## Where the Arenas are (Campaign.Arenas26)

| Province | Kind | Faction | Depth from Gallowgate | Why |
|---|---|---|---|---|
| Rimewatch | Elite | Pale Court | 3 of 5 | about a third / halfway in |
| The Cinder Seat | Elite | Cinder | 4 | about two thirds in |
| The Pale Causeway | Elite (was Lord) | Pale Court | 4, borders the Pale Keep (boss) | next to the boss |

- No Elite province borders the boss on World's map. Pale Causeway (Lord) and Hollowfane (Elite) therefore swap kinds
  (`Campaign.KindSwap26`). The totals stay 5 Lord, 6 Elite, 7 Treasure.
- Depth 2 (every province next to Cold Harrow and Redwater Ford) stays Holds. The first three battles from
  Gallowgate are still two Holds and a March.
- All three play on `Battle_KeepTerrace` (Core C). Until that scene was in the build they fell back to Cold Harrow's
  field with stand-in stairs.
- `-noarena` keeps round 25's map.

## Rules (Scripts/BattleArena.cs, partial Battle)

### Waves
- No clock. 20 waves from the spec's table, coming up the four stairs: World's `stairSpawns` ([0] far, [1] right,
  [2] hero side, [3] left) and `archerSpots`.
- A wave ends when nothing is left alive on the field. Then comes the break:
  - the Wager, after waves 5, 10 and 15;
  - the banked cards, one picker after another;
  - 5 s, which start after the last pick.
- If the field is not clear 45 s after a wave started, the next wave comes without a break and the cards stay banked.
  A due Wager is still offered first; the UI lane found it skipped, and this is fixed.
- Waves 16, 17 and 18 start 2 s apart.
- Wave 20: the faction's Champion (Pale) or the Tyrant (Cinder), plus 30 mixed. Killing it and the 30 wins the Arena.

### Cards and XP
- No card during a wave: `LevelUpGate` holds in an Arena until the break.
- XP comes from a fixed budget per wave, shared by weight: elites ×6, the Champion ×10, heavies ×1.6. The dead a
  Necromancer raises again give none.
- The budget gives one level per wave for waves 1–5 (level 6 after wave 5), then two levels every three waves:
  level 16 after wave 20. Each wave pays its whole budget.

### Wagers
- After waves 5, 10 and 15 the player is offered two curses from the spec table plus "No wager"; at most three can be
  taken.
- The picker goes through UI's path: `ChoiceKind = "wager"`, LevelUpOffered, ChooseCard. The texts are the spec's,
  word for word.
- What each curse does:
  - +20% enemy speed;
  - ×1.25 enemy damage;
  - healing ×0.5 (`Hero.HealMul`);
  - one more elite each wave (a captain);
  - the next three level-up pickers show two cards.
- What the wagers pay when the Champion falls:
  - one rarity step per "rarity" curse on the Champion's piece and on the extra pieces;
  - one more piece per "piece" curse;
  - rarity is capped at Ancient (`GM.PayEnding`).
- Dying in the Arena pays nothing, so the wagered loot is lost.

### Reward
The province's Domain points and the Champion's piece (the Elite ending, as today), plus the wager loot.

### Contract (additive)
- `BattleKind = "Arena"`, `ArenaWave`, `ArenaWaves` (20), `ArenaBreak`, `ArenaBreakLeft`, `ArenaQueuedPicks` (pickers
  after the one on screen), `ArenaWagers` (the curse texts).
- ObjectiveText reads "CLEAR THE WAVE" / "SLAY THE CHAMPION" / "NEXT WAVE".
- BossName and Boss01 cover the Warden (wave 15) and the Champion or Tyrant.

### VFX
`GMFxArena.WaveCue(stairTop, intoTerrace)` fires once per stair a wave uses; `arena_wave_cue` ×4 is prewarmed. There
is also a hook, `Battle.ArenaWaveStarted`.

### Test flags
- `-autotestProvince rimewatch | cinder_seat | pale_causeway`
- `-wagers N`: the bot takes the first curse at the first N Wagers.
- `-arenadie W`: the hero is struck down in wave W (test only).

## Stand-ins (the spec's kind has no body of its own; told to the lead)

| Spec | Pale stand-in | Cinder stand-in |
|---|---|---|
| armoured | "Armoured Soldier": the armoured skeleton body (FantasySkeletons_02), 3× health | Cinder Fiend (the brute body) |
| Brute (waves 5, 14, the "test" Brute) | Grave Behemoth body ×1.35 size, 7× health, captain rank | the faction's brute ×1.35, 7× health, captain rank |
| Behemoth (wave 8) | Grave Behemoth ×1.6 size, 8× health, captain rank | a pack of 5 Cinder Fiends |
| Wraiths (wave 6) | Grave Wraith | Gargoyle (the brute body) |
| One elite alone (wave 19) | Bone Captain | Ember Captain |
| Runners | Grave Runner | Ember Runner (if a body is missing, the horde kind stands in) |

## Tuning and fixes made while testing
- **The Arena's enemy strength.** Health is ×(1 + 0.15 DK)(1 + 1.0 t) and damage ×(1.7 + 0.15 DK)(1 + 0.5 t), where
  DK is the province's threat step and t the wave's progress from 0 to 1. With the Hold's ×(1 + 0.3 DK) the Cinder Seat
  (threat step 3) was lost at wave 15. The Arena starts at level 1 whatever the depth.
- **Bodies that leave the terrace.** One that stays off the terrace for 6 s (down a stair, below the edge) flees and
  leaves the field. Hurlers backing away from the hero went down the stairs, and their waves ran on the timer.
- **XP.** Each wave's budget is now "what is still owed for the table's level after this wave", so a lost body or a
  rounding never leaves the hero a level short.
- **The Wager on the timer.** It is offered even when the next wave comes on the 45 s timer (UI lane's finding).
- **Endings and kinds** (Campaign).
  - A province whose ending was rolled for another kind rolls it again unless it was already paid. Before this, the
    Arenas paid a vault.
  - Note: this also corrects any Elite or Lord province whose loot was rolled under the stand-in table's kind.
- **The first battle of a new save.** Its fixed loot (helm chest + vault) no longer applies to an Arena. This only
  matters in tests, which start at the Arena.
- **Wave 20.** Ending it no longer repeats.

## Results (player `Builds/Player_r26_corea`, Keep Terrace, seed 1, `docs/shots/round26/corea/final_tests/`)
0 exceptions in every log.

| Run | Result | Time | Level at wave 5 / 10 / 15 / 20 | fps avg / 1% low | Wagers | Paid |
|---|---|---|---|---|---|---|
| Rimewatch (Pale) | won, Champion slain | 5:33 | 5 / 9 / 12 / 15 | 60 / 60 | none | Champion's Greatblade, Worn |
| The Cinder Seat (Cinder) | won, Tyrant slain | 8:43 | 6 / 9 / — / 16 | 60 / 60 | none | Margrave's Gauntlets, Worn |
| Rimewatch, `-wagers 3` | won | 5:32 | 5 / 9 / 12 / 15 | 60 / 55 | Swift Foes, Thin Hands, Heavy Blows | Champion's Greatblade, **Tempered** (+1), plus 2 more pieces (Gravedigger's Gauntlets Tempered, Headsman's Axe Lordly) |
| Rimewatch, `-wagers 1 -arenadie 7` | lost in wave 7 | 1:54 | 5 / — | 60 / 60 | Swift Foes | nothing: "the wagered loot is lost (1 piece)" |
| Mirewake (March, unchanged) | won | 1:59 | — | 60 / 54 | — | as round 25 |
| Cold Harrow (Hold, unchanged) | won | 6:06 | — | 60 / 54 | — | as round 25 |

- Waves take 6–30 s; wave 19, the lone captain, takes 0.6 s.
- In the Cinder Arena, waves 14 and 15 ran on the 45 s timer and the Tyrant took 86 s.
- The levels match the spec's "15 or 16 at wave 20". The early waves run one level behind the table: level 5 after
  wave 5, against a target of 6.
- Full per-wave logs (start, clear, level, cards banked, fled) are in each `report.txt`, lines starting "arena".

Shots in the player (high view): waves 1, 5, 10, 15 and 20 for both factions,
`final_tests/arena_{pale,cinder}/11_arena_wave_NN.png`. Sheet of waves 1, 10 and 20, Pale over Cinder:
`arena_waves_sheet.png`. The HUD reads "Wave 10 of 20" (UI). The Champion and the Tyrant carry their boss bars.

## Final build (lead's GO, 2026-11-23)

`GMCoreBuild.PlayerR26Final` (new) runs the same steps as round 25's final, then builds `Build/Gravemarch.exe`:
- GMR21C.Prepare;
- Core B's item renders (140, 0 problems);
- the gear looks;
- `Generate`;
- GMR20.TypeCheck;
- GMUIPrefabCheck.

It includes all lanes' round 26 code in the project: UI's Arena HUD and pickers, VFX's wave cue and curse marks, Core B's
`-camspin`, and Core C's `Battle_KeepTerrace` (TerraceBuilder) and its markers. BuildExe mirrored `Build/` (round 25)
into `Build_previous/` first (robocopy exit 1 = copied). No Gravemarch.exe was running from either folder. Log
`docs/core_r26_final_build.log`: Succeeded, 1804.2 MB, 0 errors.

| Folder | Assembly-CSharp.dll | What |
|---|---|---|
| `Build/` | 2026-11-23 21:24 | round 26 |
| `Build_previous/` | 2026-11-23 16:15 | round 25 |

### Smoke test from `Build/Gravemarch.exe` itself (seed 1, `docs/shots/round26/corea/final_build/`)
0 exceptions in all 3 logs.

| Run | Result | Time | Level | fps avg / 1% low | Paid |
|---|---|---|---|---|---|
| Rimewatch Arena, `-wagers 1` | won, Champion slain at wave 20 | 5:31 | 15 | 60 / 54 | Champion's Greatblade, Worn + Gravedigger's Gauntlets, Worn (the Swift Foes wager's extra piece) |
| Mirewake March | won | 2:00 | 13 | 60 / 54 | as round 25 |
| Cold Harrow Hold | won | 6:06 | 13 | 60 / 54 | as round 25 |

Shots (UI's `-uiarena` shots in the same player, `ui_arena/`; overview `final_sheet.png`):
- The Wager picker: `arena_wager_after_wave05.png`, `_wave10`, `_wave15`.
- A break with cards queued: `arena_break_w18_L15_2_more_cards.png` ("2 more cards") and `arena_break_w18_L15_1_more_card.png`.
- The HUD: wave 1, wave 10, and wave 20 with "SLAY THE CHAMPION", "Wave 20 of 20" and the Champion's bar
  (`arena_hud_wave20.png`); the wager mark at wave 6.
- The map card of each Arena: `map_card_arena_rimewatch.png` ("Arena · Elite", "Arena: 20 waves, no clock. Cards are
  dealt between waves."), `map_card_arena_cinder_seat.png`, `map_card_arena_pale_causeway.png`.

### For the owner (lead's call)
- The early levels run one level behind the table: level 5 after wave 5 against the spec's 6. Levels 15–16 at wave 20
  are as specified. Left as is for now.
- The Pale Causeway (was Lord) and Hollowfane (was Elite) swapped kinds, so that an Arena borders the boss.
