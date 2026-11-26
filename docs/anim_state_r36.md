# Anim lane state, round 36: each enemy type moves its own way (2026-11-26)

Owner note 11b. Design: `docs/briefs/r36_enemy_animations.md` (Fable), built as written by Codex (gpt-6.2-astra, session
`01a216da-b818-7a33-9e3e-8a9aeb62355a`), dispatched and tested by Claude. Test player `Builds/Player_r36_anim`; saves only
under `Builds/testsave_r36_anim/`; `Build/` and `Build_previous/` not touched. Runner `docs/shots/round36/anim/run_anim.ps1`.

## What changed
- **26 enemy types** have their own idle / walk / run / attacks / hit / death set (`Core/Scripts/R36AnimSet.cs`: roster,
  clip keys, gait rates, "does not run", glide, react-only-on-stagger, parry-as-hit, the captains' and the Tyrant's one
  `Angry` shout, the Ranger's kneel, the Risen Soldier's hit/death by side). The clip set follows the **kind**, so a
  pooled body reused by another kind swaps its clips without a new graph (`Anim.ChangeEnemySet`).
- Clips registered in `GMCoreBuild.Clips()` (keys `r36_*`, 87 owned FBX paths, all resolved). Packs: Synty Base
  Locomotion, Sword Combat, Bow Combat, Idles; Kevin Iglesias Human Animations. No AI animation.
- **Tells never shorter**: each new attack keeps the old impact time (wind-up time-scaled). Editor check
  `R36AnimCheck.Run` -> `docs/anim_r36_clips.txt`: 72 attack rows, **0 shorter** than today. No hp/damage/range/tell/
  cooldown/speed changes.
- The Regent: the table's walk (no run, up to 1.3x) and the rune cast; sweep and leap unchanged; death and dais idle
  left as today (the ending holds his death frame; the dais lives in `BattleRegent.cs`).
- **Switches**: `-animold` = every enemy on today's clips (A/B and fallback for the owner); `-animfb <kindId,...>` =
  that kind's fallback picks. **No fallback is in use**: every primary pick resolved and looked right in the preview.
  Fallbacks registered: Tomb-bearer plain walk / CombatDeath04, Thrall upright walk, Golem punch, Behemoth/Golem/Tyrant
  CombatDeath04 for the held knockdown, Ranger standing shot, Ember Runner ordinary recovery.
- `GMCoreBuild.Generate()` now ends with `R36Regent.Build()` (lead's order: the Regent lane's crowned knight stays under
  "PaleRegent"; Generate's Models() had put the Colossus back). `PlayerR36Anim` / `PlayerR36AnimQuick` build the lane
  player; the audio audit is soft only in `PlayerR36Anim` (another lane's in-progress WAV), the final build keeps it hard.

## Files
`Core/Scripts/Enemy.cs`, `Horde.cs` (animation parts), `Anim.cs` (additive: per-kind gait rates, rebinding a pooled graph,
exact pose sampling for the preview), `Library.cs` (additive: grip-audit data), `Core/Editor/GMCoreBuild.cs`; new
`Core/Scripts/R36AnimSet.cs`, `R36AnimPreview.cs`, `R36AnimGrip.cs`, `R36AnimFraming.cs`, `Core/Editor/R36AnimCheck.cs`,
`docs/shots/round36/anim/mk_strips.py`, `mk_wave.ps1`, `run_anim.ps1`, `build_retry.ps1`. Backups:
scratchpad `anim-r36-backup/` (before) and `anim-r36-backup2/` (after pass 1). Not touched: BattleRegent, Hero*,
Abilities*, BattleArena, AutoPilot*, RegentEnding*, scenes.

## Proof (player build, shots I looked at)
- **Preview strips**: `-animpreview` (player-only) poses every type on its real body, scale, weapon and extras on Cold
  Harrow. Pass 3: 603 frames, 0 errors. Owner cards (idle, walk, run, attacks, hit, death middle/held, extras), one per
  type: **`docs/shots/round36/anim/sheets3/card_<kind>.jpg`**, strips `strip_<kind>.png`, contact sheet `all_kinds.jpg`.
- **Weapons in the grip**: per-frame fist-to-handle-segment check in `preview3_frames/preview_log.txt`: 596 of 603
  frames within 5 cm; 7 at 5-8 cm (Champion run x3, Tyrant idle/run x4), and in those frames the weapon is visibly in
  the hand.
- **Smoke** (seed 1, vsync, 0 exceptions each): Cold Harrow Hold **won** 6:06; Keep Terrace Arena **won** 7:43 (463 s); Cinder
  Seat Arena **won** 13:36 (816 s); The Pale Keep **won**, crowned knight, 3/3 banners, the Regent fell at 291 s.
  (`smoke_*/report.txt`).
- **Frame rate** (Cold Harrow, `-hordefill 300 -quitat 200`, uncapped, same exe with and without `-animold`):
  | Player | new avg / 100+ alive | old (-animold) avg / 100+ alive |
  |---|---|---|
  | pass-1 player | 110 / 98, 107 / 94 | 113 / 98, 111 / 100 |
  | final player | 107 / 96 (a second run read 76 / 68 while other lanes were busy; a rerun was cancelled so Core A could test) | 103 / 99, 98 / 93 |
  Round 35 test player, same run, today: 105 / 90, 102 / 91. **No regression beyond 10%** (about -3% on the pass-1 A/B,
  within noise on the final one). Other lanes were building and running players during these runs, so single runs vary.

## Review passes (images attached to the resumed Codex thread)
1. Pass 1 (contact sheet + 2 grids): the grip measurement compared the wrong points (constant per kind); preview faced
   Cold Harrow's teal glare; owner cards needed. Fixed.
2. Pass 2 (cards + grid): framing shrank and braziers hid the death frames; grip check still flagged two-hand/haft
   weapons held in both fists. Fixed: occlusion sight-line test, 70% body height, handle-segment grip measure.

## Not done / open
- **Old-vs-new wave clip** (`-animpreviewwave`, `mk_wave.ps1`): the harness throws "Battle ended before the wave
  capture" on both Cold Harrow and Cinderwick (harness bug, not gameplay). No clip; round 37 if wanted.
- The preview camera ended up higher than Fable's "low camera" (about 40 deg down); bodies are large and unblocked.
- Motion-only reads (the Wraith's bob, the Behemoth ignoring small hits, the Ember Runner's hop) need the owner to see
  them moving; stills cannot show them.
- Library asset now carries small hand-mesh data per model for the grip audit (runtime proof only).
