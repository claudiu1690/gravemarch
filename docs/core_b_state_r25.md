# Core B state, round 25: the camera in the lord duel (owner's note 3)

Owner: "during lord battle in that arena.. the camera is not free.... looks like something keeps it form moving free".
Status: **done, proven in the player** `Builds/Player_r25_coreb` (`GMCoreBuild.PlayerR25CoreBTest` / `Quick`).
Never `Build/`. Shots and logs are in `docs/shots/round25/coreb/`.

## What held it
- **Not the mouse.** Measured in the duel, the camera made 100% of the turn the mouse asked for (`turn:` lines in the
  logs). No lock-on was active, and Core A's duel code moves no camera; it only sets `CameraRig.Duel` / `DuelFoe`
  (confirmed by Core A).
- **The duel framing**, fully zoomed out and in the upper zooms. While `Duel` was on, the war-table view had its own
  pose:
  - closer and lower: 13.5 m at 44 degrees, instead of 16-22 m at 50 degrees;
  - a look point 2 m ahead of the hero and pulled up to 3 m toward the lord, every frame.
- So the picture slid on its own toward wherever the lord was, and the hero swung across the screen while the player
  turned. Hero's off-centre spread: 101-106 px in the duel, against about 20 px outside it.
- **Close third person:** the duel framing does not reach it. It measured the same in round 24 and round 25 (spread
  29 px, the mouse turns it fully). If the owner still feels held there, it would be something else (the hero's ring,
  the lord pushing).
- **The Warden's `BossArena`:** it only sets the third-person distance (6.8 m) and the crowd pull-back. No yaw, no look
  point; nothing to free.

## Fix (CameraRig.HighPose)
- The duel uses the normal camera: the hero is the pivot, 50 degrees, the mouse and Q/E turn it as anywhere else.
- It sits at the far war-table distance (22 m) so more of the duel ring fits. Off screen, the lord keeps UI's edge
  arrow.
- `-oldduelcam` keeps round 24 for the comparison.

## Evidence (Graven Hollow lord, Hold; the hold cut to 8 s; seed 1; errors 0 in all 15 runs)
Mouse turning (`-camsweep`), duel only:

| | Hero off-centre spread | Hero movement on screen per frame | Turn made |
|---|---|---|---|
| Fully zoomed out, round 24 | 106 px | 3.59 px | 95% |
| Fully zoomed out, round 25 | **20 px** | **1.16 px** | 100% |
| Close third person, round 24 | 29 px | 1.64 px | 92% |
| Close third person, round 25 | 28 px | 1.75 px | 97% |

- Not turning at all (`_still`), fully zoomed out: hero screen movement 3.04 px a frame in round 24 against 1.08 px in
  round 25. This is the "moves on its own" part.
- Clips (round 24 left, round 25 right, 10 s of the duel with the mouse moving):
  - `clip_duel_z1_r24_left_r25_right.mp4` (fully zoomed out);
  - `clip_duel_z0_r24_left_r25_right.mp4` (close third person);
  - sheet `duel_z1_r24_top_r25_bottom.png`.
- Q/E in the duel: `clip_duel_qe_r25.mp4`.
- **Marrowgate March, the lord duel at the site** (round 25; the clip starts 2 s into the duel):
  - `clip_march_duel_z1_r25.mp4` and `clip_march_duel_z0_r25.mp4`;
  - turn made 100% at both zooms, hero spread 24 px.
- Measurement flags: `-camclipduel` (the clip starts in the duel), plus `turn:` and `in the duel` lines in `-camlog`.
