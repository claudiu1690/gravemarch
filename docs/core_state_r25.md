# Core A state, round 25 (owner review of round 24)

Test player: `Builds/Player_r25_corea` (`GMCoreBuild.PlayerR25Test` / `PlayerR25Quick`; `Build/` not touched).
Shots and logs: `docs/shots/round25/corea/`. Status: **done; final round 25 build in `Build/`** (2026-11-23 16:15, lead's GO). Round 24's build kept in `Build_previous/`.

## Note 1: "that purple barricade is not wide enough.. i can go on the edge and it feels like an invisible wall"

### Cause
Every rune wall was an invisible block 48 m wide behind a curtain 36 m wide, whatever the road's real width. At each
end the hero met about 6 m of block with no curtain in front of it.

### Fix (`BattleMarch.BeginMarch`, `WardCurtain`)
1. **The gap is measured at every wall.** From the road's line, the code walks out left and right in 0.25 m steps to
   find where the hero is stopped: a step up of more than 0.5 m, or a collider where his body would be.
   - It does this on the wall's own line and on lines 1.5 m before and after it, and takes the farthest of the three.
     A lone rock on the line does not count; a rail or a bank does.
   - The first try used only the wall's own line. It stopped at things the hero could walk round, and two ends let
     him past.
2. **The curtain and the block now span the same width:** the measured gap plus 2 m into each side.
   - With only 0.5 m into each side, the hero slipped round two ends where the rail is low.
   - The block is 16 m tall, from 4 m below the road to 12 m above it.
3. **The curtain stands on the visible ground, column by column.** It ignores the scenes' invisible `B_` colliders
   (rails, caps, gap walls, prop capsules).
   - The first try stood its ends on top of an invisible rail and lifted them out of sight.
   - A clamped second try buried the end in a bank.

Measured gaps: 22.8–36.0 m. Each wall's curtain and block (gap + 4 m): Blackfen 37.8 / 38.5 / 40.0 m, Rimewatch 40.3 / 38.0 /
26.8 m, Cinderwick 37.0 / 38.0 / 39.8 m. Each wall's numbers are in the logs as `[March] wall N: free ... m left and ... m right`.

### Proof
New clip set `-clipset wallends -clipprovince <province>`. At both ends of each wall, the hero is placed at the
measured free edge, 1.2 m short of the wall. He runs at the wall for 0.8 s, then slants outward for 0.7 s. This is
recorded in close third person and in the high view. The log `wallends.txt` gives where he stopped against the wall
plane and the curtain's span, and what he stands on.

| Road (province) | Wall ends checked | Held by the curtain | Passed the wall | Stopped outside the curtain |
|---|---|---|---|---|
| Blackfen (Mirewake) | 3 walls × 2 ends × 2 views | 12 | 0 | 0 |
| Rimewatch (Redwater Ford) | 12 | 12 | 0 | 0 |
| Cinderwick (Scorchmoor) | 12 | 12 | 0 | 0 |

- Every stop is 0.83–0.87 m short of the wall's plane, between 1.9 and 3.0 m inside the curtain's end, standing on the
  scene's ground.
- Shots are `wallends_final/<province>_wall<N>_<left|right>_<third|high>.png`.
- Sheets per road: `sheet_mirewake.png`, `sheet_redwater.png`, `sheet_scorchmoor.png`.

**Note for the lead:** beyond a curtain's end, the road is bounded along its whole length by World's invisible rails
(`B_Rail`). At a wall the curtain now runs 2 m into that rail, so the first thing the hero meets there is the curtain.
Away from the walls, the road's edge is still World's invisible rail, as it was before round 23.

## Note 2: "the purple units that don't give xp, come before i could break the next wall . it's too soon"

### Rules now (`BattleMarch.PursuitTick`)
- **Wake:** when wall 1 falls. If wall 1 still stands at 1:30, the Pursuit wakes then (a player who never breaks it is
  still chased).
- **Spawn:** 40 m behind the hero, always off screen (at least 28 m behind).
- **The front:** the Pursuit follows a front that walks up the road at 1.0 m/s from 40 m behind the hero. It is never
  more than 70 m behind him.
  - Pursuers behind the front run to catch it up. Pursuers at the front walk with it.
  - They run at the hero (0.9 of his run) only once the front is within 12 m of him.
- **What this means for a player:** after wall 1 falls they have about 83 s to break wall 2 (55 m on, plus 40 m back,
  minus 12 m) before the front reaches them. They have about 138 s from wall 1 to wall 3.
- **Unchanged:** enrage at 6:00. Everyone then runs (pace 1.15), with damage ×1.5, then ×1.25 every 30 s from 8:00.
  Counts are 4 at the wake, +3 every 30 s (cap 36), and +6 every 30 s enraged (cap 60). Pursuers give no XP and no
  loot.

### Measured (player `Builds/Player_r25_corea`, seed 1)
See the table in "Final measurement" below. With the bot at normal play, the pursuers never reached the hero on any
road. The closest the front came before each wall fell was 25–40 m (it needs 12 m to catch him). The stall run is
caught about 30 s after its 1:30 wake, dies after the 6:00 enrage, and gets 0 XP from pursuers.

A slower bot (`-marchslow N`: it holds where it stands for N s after each wall falls) is not a fair test. While
holding, the bot turns back to fight whatever it sees, so it walks into the Pursuit. Its results are in
`pursuit_slow/` but are not used.

## Note 3 (Core B: the lord-duel camera)
Core A's duel code moves no camera. It sets `CameraRig.Duel` / `DuelFoe` (Battle.cs ~934), `BossArena` (~604), and
clears them (~1130). The lead was told, for Core B.

## Files changed (Core A)
- Scripts:
  - BattleMarch.cs: wall span, the Pursuit's wake / front / pace, clip and autotest hooks.
  - WardCurtain.cs: ground-standing columns.
  - ClipCapture.cs: `-clipset wallends`.
  - AutoPilot.cs: wall and Pursuit timings in the MARCH line; `-marchslow`.
- Editor:
  - GMCoreBuild.cs: `PlayerR25Test` / `PlayerR25Quick`.

## Final measurement (`final_r25/`, player `Builds/Player_r25_corea`, seed 1, 0 exceptions in all 8 logs)

"Front's closest" is how near the Pursuit's front came to the hero before each wall fell. It catches him at 12 m.

| Run | Walls fell at | Front's closest before wall 2 / wall 3 | Pursuers first reached the hero | Result | XP from pursuers | fps avg / 1% low |
|---|---|---|---|---|---|---|
| Mirewake (Blackfen), sword | 0:28 / 0:58 / 1:26 | 40 / 38 m | never | won 1:58, L13 | 0 | 60 / 60 |
| Hoarfell (Rimewatch), sword | 0:30 / 1:01 / 1:31 | 40 / 37 m | never | won 2:04, L13 | 0 | 60 / 60 |
| Redwater Ford (Rimewatch), sword | 0:29 / 1:02 / 1:35 | 40 / 15 m | never | won 2:39, L12 | 0 | 60 / 60 |
| Redwater Ford, second run | 0:30 / 1:02 / 1:36 | 40 / 35 m | never | won 2:58, L13 | 0 | 60 / 60 |
| Scorchmoor (Cinderwick), mace | 0:29 / 1:00 / 1:36 | 40 / 23 m | never | won 3:18, L12 | 0 | 60 / 60 |
| Marrowgate (Blackfen, Lord), greatsword | 0:28 / 1:01 / 1:28 | 40 / 40 m | never | won 3:08, L13 | 0 | 60 / 60 |
| Redwater Ford, `-marchstall` | none (stands at wall 1) | — | 1:57 (woke at 1:30) | died 6:57, L7 | **0** (633 killed) | 60 / 60 |
| Cold Harrow, Hold | — | — | — | won 6:06, L14 | — | 60 / 60 |

- The bot breaks a wall every 30–35 s. The Pursuit would need about 83 s after wall 1 to reach a player waiting at
  wall 2, so a normal player has roughly twice the bot's time per wall before anything catches him.
- One Redwater run let the front come within 15 m before wall 3 fell. The bot had run back down the road after road
  enemies.
- In round 24 the Pursuit started at 0:30, 28 m behind the hero, and reached the bot during the wall-1 ambush.
- The stall run still dies once the Pursuit enrages and pays 0 XP. It died at 6:57 (round 24: 6:25–6:40).

The earlier run (`pursuit2/`) had one Redwater loss: the bot died at the site at 4:47 to the Ash Witch's bolts.
That run overlapped other test players. In this final set both Redwater runs won (2:39 and 2:58).

## Final build (lead's GO, 2026-11-23)

`GMCoreBuild.PlayerR25Final` (new) runs the same steps as round 24's final, then builds `Build/Gravemarch.exe`:
- GMR21C.Prepare;
- Core B's item renders (140, 0 problems);
- the gear looks;
- `Generate`;
- GMR20.TypeCheck;
- GMUIPrefabCheck.

It includes Core B's duel camera in CameraRig.cs. BuildExe mirrored `Build/` (round 24) into `Build_previous/` first
(robocopy exit 1 = copied). No Gravemarch.exe was running from either folder. Log `docs/core_r25_final_build.log`:
Succeeded, 1770.1 MB, 0 errors.

| Folder | Assembly-CSharp.dll | What |
|---|---|---|
| `Build/` | 2026-11-23 16:15 | round 25 |
| `Build_previous/` | 2026-11-23 13:48 | round 24 |

### Smoke test from `Build/Gravemarch.exe` itself (seed 1, `docs/shots/round25/corea/final_build/`)
0 exceptions in all 4 logs.

| Run | Result | Time | Level | fps avg / 1% low | Notes |
|---|---|---|---|---|---|
| Mirewake, Pale March | won at the site | 2:01 | 13 | 60 / 60 | walls fell at 0:26 / 0:58 / 1:26; Pursuit woke at 0:26, never reached the hero; front's closest 40 / 39 m |
| Marrowgate, Lord duel, fully zoomed out, mouse turning (`-camzoom 1 -camsweep -camclipduel`) | won; duel won in 56 s | 3:01 | 13 | 56 / 15 | camera log: in the duel the mouse asked 2781° and the camera turned 2781° (100%) |
| Cold Harrow, Hold | won | 6:06 | 15 | 60 / 54 | |
| Mirewake, wall ends (`-clipset wallends`) | 12 of 12 held by the curtain | | | | |

- The duel run's 1% low of 15 fps comes from the test itself: `-camclip` saves 300 full-screen PNGs during the duel.
  The plain March and the Hold hold 60.
- Wall-end proof: wall 2, both ends, close third person and high view (`wall2_ends_sheet.png`). The hero stops
  0.86 m short of the wall, 16.95 / 17.10 m from its middle; the curtain's half-span is 19.25 m. All 12 checks are in
  `wallends/wallends.txt`, with shots in `wallends/`.
- Duel shot, fully zoomed out while the mouse turns: `duel_zoomed_out_turning.png`. The 300-frame clip is in
  `duel_clip/`.
