# Core B state, round 26: the camera on Keep Terrace

Brief: `docs/briefs/r26_arena.md`, section "Core B". Status: **checked: nothing cuts between the camera and the hero.
No camera change was needed.**

## How it was checked (in the player)
- **Build:** Core C's `Builds/Player_r26_corec`, Keep Terrace v2, built from current source. My own
  `Builds/Player_r26_coreb` would not build at the time: Unity refused it because the script layout of other lanes'
  `BattleMarkers` / `GMBattleHud` differed between editor and player (work in progress).
- **New test flags:**
  - `-battlescene <scene>` in GM.cs: fight in a given scene (shared code, Core A's file, one marked line);
  - `-camspin` in CameraRig.Probe: the camera turns a full 360 degrees every 8 s at zoom 0, 0.25, 0.5, 0.75 and 1 in
    turn, and every fourth frame checks the line from the hero's chest to the camera against every visible mesh in the
    scene. It counts a piece as cutting if its box crosses that line and it is not already faded by the occluders.
- **The run:** Keep Terrace, seed 1, autopilot fighting (it runs across the terrace and onto the stairs), 55 s, all five
  zooms, 710 checks.

## Result
| Scene | Checks | With a visible piece between camera and hero | Pieces |
|---|---|---|---|
| **Keep Terrace v2** | 710 | **0** | none; the occluders had nothing to fade either |
| Cold Harrow (reference, same build and test) | 672 | 132 | wall windows, a ruined wall, tombs, a gallows, the cemetery gate, flags, a lamp (`spin_coldharrow.txt`) |

- The Cold Harrow row shows the check finds blocking pieces when there are some.
- The hero stays centred on Keep Terrace while the camera spins (off-centre spread 25 px).
- Clip: `docs/shots/round26/coreb/clip_keep_spin_r26.mp4` (10 s from 0:15, zooms 0.25 to 0.5 turning). Sheet:
  `keep_spin_sheet.png`. The keep's back wall fills the view when the camera faces it from low zooms; it stands
  beyond the hero, not between.
- **Limit:** the hero went where the autopilot took him. Core C's own `-terraceproof` sweep (21 spots, 3 zooms, 24
  turns) covers fixed spots at every edge; together the two cover the field.

## Told
Core C (no piece to report) and the lead.
