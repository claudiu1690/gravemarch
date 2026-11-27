Phase 2. Core A built `Builds\Player_r38_combat_before` (GMCombatR38.PlayerBefore OK) and ran your three runners with
`-Tag before`. Results under `E:\Projects\Gravemarch_lanes\carry\docs\shots\round38\combat\before\`. You can open the
PNGs.

Note on git (owner, 2026-11-27): only two branches exist, `main` and `round37`; this copy is now on `round37`. No new
branches anywhere. You still do not touch git.

## Note 2 (finisher\20261127_094446_60d09efd)
Captured light1 k_atk3 frames 641-662 and finisher k_atk5 frames 748-771 (hit 762), plus `swing_frames.log` (828 KB).
Core A's look: from about finisher_01_019 to _022 (the ring and dust at contact) the hero's shirt, arms and face read as
one flat saturated orange with the texture detail and the beard gone; in _012/_013 the same shirt shows its leather
detail. Read `swing_frames.log` for those frames (materials, shader keywords, emission, property blocks, BodyLight,
HeroBody.Flash, the ring/dust FX and any light added at the hero) and find the exact cause. Fix it so the finisher looks
like light swing 1 on the hero's body. Do not remove the finisher's ring or impact; fix what corrupts the body.

## Note 6 (loss_emberford\20261127_094518_e2d1d415)
The runner threw "The bot did not win the first province: redwater". But that was itself a REAL loss: the bot died in
battle 1 (Redwater Gate March, 311.8 s, lowest life 0.000, 4 flasks). Log lines:
`[Rules] loss: entry level 1, peak level 12, restored level 1 XP 0` and
`[Rules] lost redwater Blood, own skulls 0; borders brandholt Frost held=False 0->0, cinderwick Frost held=False 0->0, emberford Blood held=False 0->1, gallowgate Bone held=True 0->0`.
So rollback and the skull rule fire. The run stopped before any map capture. Make the runner robust (if battle 1 is
lost, treat it as the loss under test and capture the map; also run a case where the loss qualifies and one where
nothing qualifies), then do the UI work from the brief: the result panel after a loss (level back to N, each skulled
province and what the skull means, or the plain "no province" line, a labelled close button), skull badges that stay
visible at normal map zoom with a hover tip. Also report why the owner saw only "an extremely brief red highlight":
the 0.60 s flash, the 2.6 s animation, the camera reset and first-province selection after return.

## Note 8 (edges\20261127_095052_874abed5, 40 frames verified)
`edge_walking_back.png` shows exactly the owner's complaint: walking back from the start, the road and earth end in a
straight hard edge against an empty sky and a flat blue horizon band, with almost no dressing. `edge_rear_max.png`
shows the bare earth behind the start. Extend ground and dressing as in the brief (behind the start a believable siege
camp rear / approach road and broken land, and outward on both sides; a skyline that closes the view: rock ridges,
treeline, distant camp, so the ground never meets the sky in a straight line from any standable point).

Then build the after evidence: update `GMCombatR38.Player`, keep the runners, add after checks. Update
`docs/combat_state_r38.md` with the causes and fixes. Stop and report what Core A must run.
