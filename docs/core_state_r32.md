# Core A state, round 32: The Rounds, Gallows Heath tuning, levels (2026-11-25)

Brief: `docs/briefs/r32_round.md` (Core A, items 1-3); spec `docs/briefs/r31_rounds_spec.md`. Test player:
`Builds/Player_r32_corea` (`GMCoreBuild.PlayerR32Test` / `PlayerR32Quick`). **`Build/` and `Build_previous/` are not
touched** (round 31 final, 2026-11-24 19:16 / r30 16:02). Shots and logs: `docs/shots/round32/corea/run2..run6/`, one
folder per run; runner `docs/shots/round32/corea/run_r32.sh` (one run at a time, its own folder and `-savedir`). Each run's
timeline is in `<run>/r31.txt` under "ROUNDS:". 0 exceptions in every log from run4 on (run2's Vesper run hit one
"collection was modified" in RoundsTick when the extra shrine was added mid-loop: fixed, the lists are copied).

## 1. The Rounds (`Core/Scripts/BattleRounds.cs`, new)
On every Hold that has World's 8 `placeSlots` (Cold Harrow, Gallows Heath, Vesper Abbey); `-norounds` gives round 31's Hold.
Marches, Arenas and the Pale Keep are unchanged.

- **Order and slots (spec 2):** seeded by province + scene. Shrine 1: of the slots 25 m+ from the start, the two farthest,
  the seed picks. Captain, Reliquary: the two farthest free slots 20 m+ from the previous ground (else the farthest), the
  seed picks. The Warden on `placeMiddle`. The altar on the free slot farthest from `middle`. Shrine 2 and the extra
  shrine as the captain. Vesper Abbey's slots are 14 m apart: the 20 m rule falls back to the farthest, as asked.
  The shrine, Reliquary and altar spots go to FieldPlaces through a one-line hook (`FieldPlaces.PlanHook`, called between
  its plan and its props / camp) so its own props and the Reliquary camp stand on the slots.
- **Lighting (spec 1):** the first waiting ground lights 2 s after any ground is done; each lights by its latest time
  (shrine 1 0:00, captain 1:00, Reliquary 2:00, Warden 3:00, shrine 2 4:30); the altar when the Warden falls; the extra
  shrine only if shrine 2 is done before 5:00. **Tuned:** the Reliquary lights no earlier than 1:30 (its camp stands from
  0:00 at late-Act-II strength; lit at 1:02 it killed a level-3 hero). The main ground is the oldest unfinished lit one.
- **Done:** shrine = its kills (25, 30 at depth 3+) inside 6 m within 45 s from the hero's first step in (Battle's own
  shrine counter, HUD and free pick); failed = dark 10 s, then lit again; captain = he dies; Reliquary = its chest opens;
  Warden = he dies (his chest as before); altar = a pact taken, or the hero leaves it after the pacts were offered (2 s on it).
  Unfinished shrines, the Reliquary and the altar go dark at 5:45.
- **Standing guards (spec 3):** the captain with 6 plain guards on his slot, the Warden on `middle` with his round-18 guard
  (6 at threat step 0, 8 above; the spec's 12 not taken), the late elites (1, 2 from depth 2) on shrine 2's ring. Spawned
  when their ground lights, facing the hero, reserved out of the crowd target while they stand. They wake at 9 m or when one
  is hurt; ignored 45 s (the elites: until 5:15) they walk to the hero ("captain_ignored" etc.). The Warden's x0.6 crowd rule
  starts when he wakes. They replace the clock's 1:00 captain, 1:45 / 4:30 shrines, 3:00 Warden and 5:15 elites (also
  dropped from the event bar); the archers, the surge, the Reaping and the second captain stay on the clock.
- **+25% XP** for kills within 12 m of the main ground (paid as a carried fraction: kills pay 1-3 XP each).
- **The gate (spec 4):** at 5:30 the gate farther from the hero lights (`GMFxGround.GateLit`), opens at 5:50 (5:45 with no
  Lord: `HoldGate.Open`, `GMFxGround.GateOpen`). Lord provinces: the duel ring sits just inside the gate and the Lord walks in
  through it at 6:00 (the hero is carried to the ring as before). Lordless: from 5:45 to 6:00 the horde comes through the
  open gate.
- **UI data (contract of round 31, unchanged names):** `GameState.Grounds` (lit / done / dark grounds and the gate: kind, pos,
  metres, main, state), `GroundsDone`, `GroundsTotal` (6, 7 with the extra shrine), `NearLitGround`, and
  `GameEvents.GroundLit(kind, "")` for shrine1, captain, reliquary, warden, altar, shrine2, shrine_extra, gate, gate_open,
  captain_ignored, warden_ignored, elites_ignored, shrine_failed, opening. The opening banner is the spec's line. The end
  screen line "Grounds N / M" is in `RunResult.fieldLines`. `GameState.HasObjectivePoint` / `ObjectivePoint` = the main ground.
- **Looks:** VFX's `GMFxGround.Light` (6 m shrines and altar, 9 m captain, Warden, Reliquary), `SetMain`, `Done`, `Fade`.
- **Autotest:** the rounds bot follows the main ground (the ground's own foe once there; the Reliquary from level 6 or 2:30,
  like round 21's explore bot); `-roundsbot stand` keeps to the start.

## Proof runs (player `Builds/Player_r32_corea`, seed 1 unless noted, windowed 1600x900, vsync)
Each run's own folder holds the timeline (`r31.txt`, "ROUNDS:": every ground lit / woken / done with times and the hero's
distance and level), `report.txt`, and the shots `32_lit_<ground>.png` (third person toward it) and `_high.png` (high view)
for every ground, `32_gate_lit*`, `32_gate_open*` and, on Lord provinces, `32_lord_through_gate*`.
Contact sheets: `run4/rounds_coldharrow_sheet(_high).png`, `run4/rounds_blackfen_sheet(_high).png`,
`run4/rounds_hollowfane_sheet(_high).png`, `run4/rounds_vesper_graven_sheet(_high).png`, `run4/gates_sheet.png` (Cold
Harrow's Wight Gate open with the last surge coming through; the Lord of Hollowfane at the open gate, third person and high).

### Item 3: levels at 6:00, following the grounds vs standing at the start (run4; Gallows Heath from run6)
| Field (province, depth) | Rounds bot: result, grounds, level at 6:00, walked | Stand-still bot: result, level at 6:00 |
|---|---|---|
| Cold Harrow (Cold Harrow, 1, Treasure) | won, **7 / 7**, **16**, 1568 m | won, **13** (captain and Warden walked in at 45 s) |
| Vesper Abbey (Graven Hollow, 2, Lord) | won, **7 / 7**, **17**, 1523 m; the Lord walked in through gate A, fell in 42 s | won, **16** |
| Gallows Heath (Blackfen, 2, Elite) | won, 6 / 6 and 7 / 7, **16** (run4, run6) | lost at 6:12 (run6, level 12; run4: lost 3:42, level 6) |
| Gallows Heath (Hollowfane, 3, Lord) | seed 1: won, 7 / 7 and 6 / 7, **17** (run4, run7); seeds 2, 3: **lost** at 3:18-4:19, level 6-8 | seed 1: won, **14**; seed 2: lost 2:58 |

- Following the grounds: 16-17 at 6:00 on every field won (the brief's 15-18); standing: 12-14, except Vesper Abbey
  (**16, flagged**): its Hold is a 30 m circle round the start, so standing there is close to every ground anyway and the
  ignored captain and Warden walk in at once.
- Every ground lit, woke and finished in order in the rounds-bot runs (timelines above); 7 / 7 when shrine 2 was done
  before 5:00. The first run1 numbers the lead saw (grounds 3-4 of 6, shrines 0-1) came from the bot: it only
  followed `GameState.ObjectivePoint` (cleared by the shrine code) and pulled weakly. It now asks Battle for the main
  ground (`RoundsMain`) and the ground's own foe, and walks firmly when far.

## 2. Gallows Heath Holds too hard
- **Why:** the heath is open ground with no cover and flat sight lines: the horde reaches the hero from every side and
  the Warden (a necromancer), the Reliquary's necromancer and the archers shoot him from range without a break. In the
  first runs bolts were the biggest source on Blackfen (round 31 final: bolts 647 of 1121); with The Rounds pulling the
  hero across the field, melee (skeletons, brutes) became the biggest on Hollowfane. My round-31 kiting rule also let a
  cornered Warden / necromancer shoot sooner (archers only now).
- **Tune (only on `Battle_GallowsHeath`, `-noopentune` for the before):** crowd target x0.75, enemy damage x0.85, archers,
  wraiths, necromancers and the Warden shoot 1.35x less often; the Reliquary lights no earlier than 1:30 (all fields).
- Before / after (rounds bot, seed 1):

| Field | Before (run1, no tune) | 0.85 crowd (run2) | After (run6 / run7) |
|---|---|---|---|
| Blackfen | won, level 17, 4 / 6 grounds; damage 766, bolts 248 | won 7 / 7, level 18, damage 1367 | won 6 / 6, level 17, damage 1351 |
| Hollowfane | **lost 3:22**, level 8, damage 1486 (skeletons 836, bolts 197) | lost 3:03, level 7, damage 1421 | **won**, level 17, 6-7 / 7 grounds (run4, run7) |

- **Not solved:** Hollowfane seeds 2 and 3 still lose (3:18-4:19, level 6-8). Seed 2 also loses standing still (2:58) and
  with `-norounds` (5:48, level 11): its build (Grave Spikes, Bone/Iron) is weak at depth 3, and The Rounds' running makes
  it die sooner. Next steps if the lead wants every seed winnable at depth 3 on the heath: crowd x0.65 there, or the
  Warden's guard 6 at depth 3, or Gallows Heath Holds placed no deeper than depth 2 on the map. Not changed without a call.
- "XP from places 0" on Gallows in run1 was right: the Reliquary was left shut in those runs (it pays 630 when opened; in
  run4 / run6 it opened and paid 630).


## Not done / notes
- The Reliquary's camp still stands from 0:00 (FieldPlaces spawns it at battle start) and its edge arrow comes from
  FieldPlaces' `GameState.Places`; UI should draw Rounds markers from `GameState.Grounds` and hide the Reliquary's Places
  marker until it lights.
- Core C's file touched: `FieldPlaces.cs` (the `PlanHook` line and its field, marked "round 32 (Core A)").
- The Warden keeps 6/8 guards, not the spec's 12; the captain gets the spec's 6.

## Lead's Hollowfane call (2026-11-25): depth 3+ on the heath, crowd x0.65 and the Warden's guard at 6
Applied (`OpenFieldCrowdDeep` 0.65; the Warden's guard 6 when `openField && depth >= 3`); Gallows Heath Holds stay at depth 3.
Rerun on Hollowfane following the grounds, one at a time (`run8/rounds_hollowfane_s1..s3/`, 0 exceptions):

| Seed | Result | Level at 6:00 | Grounds | Lowest health | Damage taken | The build it drew |
|---|---|---|---|---|---|---|
| 1 | **won**, the Lord through the gate (fell in 43 s) | **16** | 7 / 7 | **24 %** (not trivial) | 1346, 11 flasks | Hoarfrost Field 35 %, Grave Spikes 22 %, Rime Lance 15 % |
| 2 | lost at 5:22 | (8 at 5:00) | 2 / 6 | 7 % | 1364 | Grave Spikes 51 %, Marshal's Cleave 23 %, Sword 16 %, Bulwark 7 % |
| 3 | lost at 3:21 | (6 at 3:00) | 2 / 6 | 11 % | 994 | Grave Spikes 49 %, Sword 22 %, Marrow Shards 16 %, Bulwark 9 % |

All three start with the same hand (Grave Spikes) and pool (Bone / Iron / Frost). Seed 1's cards gave it Hoarfrost Field,
a crowd-clearing area skill; seeds 2 and 3 never drew one and level slowly (6 at 3:00 against 9-11 on the winning runs).
Seed 2 also loses standing still (2:58) and with `-norounds` (5:48). **They lose on their weak depth-3 builds; stopped
there, as the lead asked: no further tuning.** Seed 2 lasted 5:22 (was 3:18-4:19), seed 3 is unchanged.

## UI's two fixes (lead, 2026-11-25)
1. **No unlit gap.** The next ground in order that may light now lights 2 s after one is done (a Reliquary held by its
   1:30 floor is skipped: the Warden, then shrine 2... light instead; the Reliquary lights at 1:30 if nothing is lit, else
   2 s after the next ground is done, or at 2:00). Extra shrines now repeat (each done before 5:00 lights another, on the
   free slot farthest from the last), and after 5:00, once nothing is lit, the gate lights 2 s after the last ground (it
   still opens at 5:50 / 5:45). Proof: `run10/gapfix_vesper_graven`, `run10/gapfix_coldharrow` and the final build's three
   Holds below: a ground is lit at every moment from 0:00 to the gate (the old 1:05-1:30 gap now has the Warden lit; e.g.
   `final_build/hold_coldharrow/04_battle_086s.png` at 1:26). The end line counts the extras ("Grounds 8 / 8").
2. **No double texts.** With The Rounds on, FieldPlaces' "THE RELIQUARY'S GUARD" and "THE ALTAR WAKES" banners and Battle's
   "THE SHRINE FADES" are not shown (UI's reliquary / altar / shrine_failed lines say it; `FieldPlaces.RoundsQuiet`, one
   flag and two `if`s in Core C's FieldPlaces.cs). The big banners with new information stay (THE WARDEN FALLS and its
   chest, THE RELIQUARY OPENS +630 XP, THE SHRINE IS YOURS / A free pick, THE PACT IS MADE).

## Final build (lead's GO, 2026-11-25)
- Before: no Gravemarch.exe running, no Unity batch process. Build/ (r31, Assembly-CSharp 2026-11-24 19:16:28) mirrored
  into Build_previous/ (robocopy exit 1 = copied).
- Built with `GMCoreBuild.PlayerR32Final` (new; GM_DEBUG on; all lanes' round 32 code, UI's files included). Log
  `docs/core_r32_final_build.log`: Succeeded, 1952.3 MB, 0 errors.
- **Build/**: Assembly-CSharp **2026-11-25 12:58:44**. **Build_previous/**: r31, **2026-11-24 19:16:28**.
- Smoke test from `Build/Gravemarch.exe`, one run at a time (`docs/shots/round32/corea/final_build/`, script
  `run_final.sh`, saves in `Builds/testsave_corea/final32_*`): **0 exceptions** in all five logs.

| Run | Result | Notes |
|---|---|---|
| Cold Harrow Hold (Treasure) | won, level 16 at 6:00 | Grounds 8 / 8; the gate lit at 5:01 and opened 5:45 |
| Gallows Heath Hold (Blackfen) | won, level 16 at 6:00 | Grounds 6 / 6 |
| Vesper Abbey Hold, Lord kill (Graven Hollow) | won, level 17 at 6:00 | Grounds 7 / 7; the Lord walked in through gate B and fell in 43 s |
| March, Redwater Ford | won 3:15, level 12 | |
| The Pale Regent | won 4:55, level 13 | |
