# VFX state, round 24 (owner review fixes: notes 2, 4, 7, 8)

Brief: `docs/briefs/r24_review_fixes.md`. Status: all four built and **checked in my lane's player build**
`Builds/Player_r24_vfx` (this time the build went through). Shots: `docs/shots/round24/vfx/`, taken by `GMFxSheet` in that
player (Cold Harrow for Pale, Cinderwick for Cinder; scripted swings with Core A's autopilot fix in GMFxSheet kept).
Core A has not yet sent measured hit frames, paths or impact frames, so the fixes below **measure the held weapon
themselves every frame** in the player; nothing in Core changes.

## Note 2: greatsword arcs follow the real swing (`FX/Runtime/GMFxBlade.cs`)
- The fixed half-ring is gone for the greatsword. A small driver samples the held weapon (HeroBody's own `sword` object:
  hilt = the end nearest the hand bone, head = the far end of its mesh bounds) every frame. On Core's hit frame, the swing is
  drawn as a ribbon along the path the blade actually took over the last 0.30 s, kept growing for 0.12 s after and faded
  over 0.35 s; the band covers the blade from 30% to the tip; the path is smoothed (Catmull-Rom). Same Swing shader and
  finish colours as round 20; the old arc only plays if the weapon cannot be sampled.
- So every greatsword step (sweep, sweep back, turn, heavy) draws its own real arc at its own hit frame, whatever the clip or
  speed Core A settles on after note 1.
- Proof: `greatsword_path_trail.png` (three steps, two frames each: the ribbon ends at the blade), clips
  `clip_greatsword_third.mp4`, `clip_greatsword_high.mp4`, frames `slash3_greatsword/`.
- Bug found and fixed on the way: the first player run sampled the wrong object (the hand's first mesh child) and put the
  mace head at its pommel.

## Note 4: followers readable from 0:30 (`FX/Runtime/GMFxPursuit.cs`, `FX/Editor/GMFxPursuitBuild.cs`)
- Before 6:00 a follower now carries: a crisp magenta ring at its feet (1.3 m, turning slowly), the ground pool at 65% (was
  30%), and a soft magenta body rim (a third of the enraged rim's strength). No weapon glow (that stays the 6:00 sign), no red.
- Enraged (6:00) is unchanged: brighter ring, full rim, weapon glow, rising motes.
- Proof: `followers_sheet.png`: war-table view, a crowd of 36 where one in three is a follower (layout in
  `followers_*/followers_layout.txt`); left = before 6:00, right = enraged; top Pale (Cold Harrow), bottom Cinder
  (Cinderwick). Every follower has its ring; road enemies have none. Third-person frames beside them.

## Note 7: no drop before the mace
- `mace_blow` lost its drop and weight streaks; nothing appears before the impact.

## Note 8: the crack only at the downswing's ground contact, at the head (`GMFxBlade.WatchMaceImpact`)
- Cross and backhand blows (no ground contact): a blunt burst at the blow's height (`mace_blunt`), no ground effect.
- Smash and slam (the ring blows): from Core's hit frame the driver tracks the mace head (looking back 0.3 s, waiting up to
  0.5 s); the ground blow (crater, crack, dust ring, stones at the true ring radius) plays at the head's lowest point of the
  downswing, at the head's position, the moment it starts back up, if the head came within 0.65 m of the ground (mesh tip;
  the head's face is lower). If it never does: only the shock ring at Core's ring centre, no crack, crater or stones
  (`mace_shock`). Player log (`-fxbladelog`): "mace ground blow: head lowest 0.31 m above the ground at (0.33, 0, -28.51)".
- **For Core A:** `GMFxBlade.MaceImpact (point, radius)` fires at that moment; move the stronger hit-stop/shake there if you
  want them on the visible ground blow (today Core's freeze is 0.07 s after the hit frame).
- Proof: `mace_ground_blow_sequence.png` (16 frames: wind-up, no effect; the ring appears as the head lands beside the hero),
  `clip_mace_third.mp4`, `clip_mace_high.mp4`, frames `slash3_mace/`. In my take only one ring blow reached the ground per
  view; I did not see the other ring move in the scripted four-swing sequence, so check the slam in Core A's clip.

## Re-check against Core A's measured frames (Core A's message; `docs/core_r24_paths_*.csv`)
- Rebuilt `Builds/Player_r24_vfx` with Core A's new hit timing (mace smash and slam hit events moved to the head's lowest point)
  and re-shot (`slash4_mace/`, `slash4_greatsword/`). Log: "mace ground blow: head lowest 0.29 m above the ground at
  (0.25, 0, -28.41)", hero at (0, 0, -30): +0.25 right, +1.59 forward, which is Core A's slam ground point (+0.15, +0.14,
  +1.58). The watcher looks back 0.3 s, so a hit event at the lowest point plays the blow one frame later at that point.
- Light blows: Core measured their lowest head points at 0.42-0.84 m; they never use the watcher (blunt burst only), so no
  crack from them whatever their height.
- Greatsword heavy: the tip lands 0.08 s after the hit event; the ribbon keeps growing 0.12 s after the hit, so the chop's
  landing is inside it.
- Not seen: the smash (finisher) in my scripted take: no ground-blow or no-blow line for it, so the third press did not reach
  the finisher in GMFxSheet's four presses. Core A's own clip should show it.

## Unchanged, re-checked
Sword and axe: `clip_sword_third|high.mp4`, `clip_axe_third|high.mp4` (round-23 arcs at the blade). Holds untouched.

## Files
New: `FX/Runtime/GMFxBlade.cs`. Changed: `FX/Runtime/GMFxSwing.cs` (MaceGround, MaceShock, greatsword path, mace light
blows), `FX/Runtime/GMFxWeaponHook.cs` (ring blows through GMFxBlade; driver started at boot), `FX/Runtime/GMFxPursuit.cs`,
`FX/Runtime/GMFxSheet.cs` (followers shot), `FX/Editor/GMFxWeapons.cs` (mace_blow, mace_shock, mace_blunt),
`FX/Editor/GMFxPursuitBuild.cs` (ring), `FX/Editor/GMFxPlayerBuild.cs` (PlayerR24Vfx). Core's library picks up `mace_shock`
and `mace_blunt` on its next Generate (my lane build registered them itself).
