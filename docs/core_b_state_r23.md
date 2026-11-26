# Core B state, round 23: the mouse turns the camera at every zoom

Brief: `docs/briefs/r23_round1.md` (Core B). Status: **done, proven in the player** `Builds/Player_r23_coreb`
(`GMCoreBuild.PlayerR23CoreBTest` / `Quick`). Never `Build/` (Core A builds).

## The owner's fix
"When fully zoomed out the mouse turns the camera the same way as in third person." Now:
- The mouse turns (and tilts) the camera at **every** zoom, fully zoomed out included; the cursor is locked at every zoom
  and the hero aims as in third person (camera forward, or auto-aim). Before: from half zoom up the cursor was free and
  aimed the hero, and the camera held its heading.
- Q / E still turn it from half zoom up (unchanged, round 21).
- No jumps between zoom steps: one heading and one tilt run through the whole range (the mouse's tilt away from the
  default 14 degrees carries into the war-table pitch, kept between 25 and 80 degrees), and the cursor no longer switches
  between locked and free at half zoom.
- `-oldmouse` keeps round 22 exactly, for comparison.

## Shared code touched (tell-the-owner rule)
- **Core A:** one line in `GM.cs` (cursor lock: `CameraRig.I.CursorAims` instead of `IsHigh`) and one line in `Hero.cs`
  (aim at the cursor only when `cam.CursorAims`). `CursorAims` is false unless `-oldmouse`. Please re-check auto-aim and
  manual aiming in your own runs.
- **VFX / UI:** nothing changed for you. `CameraOccluders` still fades walls from 30% zoom.

## Evidence (player, Cold Harrow, seed 1, errors 0; `docs/shots/round23/coreb/`)
- **Fully zoomed out, fighting, the mouse moving left-right** (the `-camsweep` test input, 40 degrees each way):
  `clip_full_mouse_r23.mp4`, `full_mouse_sheet.png`. The view turns round the hero; the hero stays put on screen. Measured
  without the clip running (`full_mouse_noclip.txt`): hero jerk mean 1.0 px, 0 frames over 30 px, hero off centre sd 21 px.
- **Fully zoomed out, Q / E** (`-camturn`: hold E, taps of Q, hold Q): `clip_full_qe_r23.mp4`, `full_qe_sheet.png`.
- **Every zoom step** (`-camzoomramp`: the zoom walks 0 -> 1 -> 0 every 20 s while the mouse moves): `clip_ramp_new_r23.mp4`.
  The hero on screen: mean 1.6 px, 2 frames over 30 px in 48 s (`ramp_new.txt`). The camera-jerk maxima in the logs
  are single frames (once per run, also without the mouse) or frames saved while the clip was recording, not a pop.
  Round 22's camera on the same ramp (`ramp_old.txt`, mouse ignored above half zoom): 0 frames over 30 px.
- Test flags (nothing happens without them): `-camzoom`, `-camsweep`, `-camturn`, `-camzoomramp`, `-camlog`, `-camclip`,
  `-oldmouse`.
