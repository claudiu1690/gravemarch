# Core A state, round 21: combat and animation

Lane (lead, 2026-11-21): Hero.cs, Anim, Enemy.cs, enemy dressing, SkillTracks / Skills, the final player build.
Core B owns Gear.cs, GearTable.cs, Core/Camera/*, the chest part of Battle.cs (`docs/core_b_state_r21.md`).
Test builds: `Builds/Player_r21`. Status: **done. Build/ rebuilt 2026-11-21 14:52** (all lanes in, final tests clean, no Gravemarch.exe running).

## For Core B (requests; I do not touch your files)

**Owner note 4: "the default weapon needs to be an actual weapon even if no stats on it".** Please add to GearTable:
- id `soldiers_sword`, name **"Worn Soldier's Sword"**, slot Weapon, no Domain (`noDomain`), **no stat lines**,
  `weaponType = WeaponType.Sword`, look **`sword_A`** (Dungeon Realms `SM_Wep_Sword_Small_03`: this is exactly the
  plain start sword `Library.sword` the hero holds today, already seated in GMGearLooks), icon `GearIcons/sword`.
- Gear: worn in the weapon slot on a fresh save (and on an old save whose weapon slot is empty), shown in the Armoury.
  Never in the loot pools or the ledger's drop sources; salvage 0 (or not salvageable), cannot be tempered (no lines).
- Hero side needs nothing: `Weapons.Current` reads the worn item's type (Sword), and `GM.DressBody` applies look `sword_A`,
  which is the same prefab as `HeroBody.ResetWeapon()`.

## For the VFX lane

- `SwingCall.dir` (new): the way the blade really travels on the hit frame, measured from the clip at build time
  (`ClipEntry.sideways`): -1 to the hero's left, +1 to his right, 0 for a thrust. I changed **one line** in
  `FX/Runtime/GMFxWeaponHook.cs` so the arc uses it: `int dir = c.dir != 0 ? c.dir : (old rule)`. Nothing else in
  your files changed.
- A clip measured as a stab now always arrives as `shape = Line` (the thrust), whatever the move's table shape.

## For UI (docs/ui_state_r21.md asks)

The Armoury hero (`HeroPreview`): `GM.DressBody` now also sets the worn type's hold (`SetHeld(1.6, true)` for a
greatsword, the two-hand grip; 0 for the others) and its combat idle (Kevin `CombatIdle2H01` for the greatsword,
`CombatIdle1H01` for the one-hand types) on any body that is not the battle hero (`Anim.SetStance` now also swaps the
idle of the simple graph the preview uses). GM subscribes to `GameEvents.GearChanged` and re-dresses the preview after
every change (equip, take off, temper, salvage, stash, pickup), as well as after its own requests.

## Owner notes and work

### Note 2: "i die at 27 hp or 35 or something, not at 0"

**Cause:** the HUD reads `GameState.Hp`, which `Hero.Publish()` writes at the end of the hero's Update. Two gaps:
(1) enemy blows land after the hero's Update (Horde runs later in the frame), so a blow's life loss reached the HUD only
next frame; (2) once dead, `Hero.Update` returned before `Publish()`, so the killing blow never reached the HUD at all:
it froze on the life before that blow (27, 35...). Death itself was always at life <= 0 (no threshold, no rounding).
**Fix:** `TakeHit` writes `GameState.Hp` at once; `Die()` and the dead branch of Update publish (the HUD shows 0).
**Proof:** every hit is logged (time, source, damage, life before -> after, what the HUD showed); on death the last
eight go to the Player log and the autotest report. `docs/shots/round21/death/report.txt` (Marrowgate, tier 4, no
gear, seed 1, a deliberate loss):

```
45.11s bolt: 113.8 damage, life 126.5 -> 12.7 of 332 (HUD showed 126.5 before the blow)
46.58s arrow: 45.9 damage, life 12.7 -> -33.2 of 332 (HUD showed 12.7 before the blow)
```
Before the fix the HUD would have stayed at 12.7 ("I die at 12 hp"): the arrow that killed did 45.9.

### Note 3: do the cards match the hits? (`-clipset cardaudit`, `docs/shots/round21/card_audit.txt`)

Each area skill fired through the battle's own code at upgrade 0 and at the cap of its area track, on still dummies
every 0.25 m along three lines (ahead, side, behind); measured the farthest dummy damaged (a body counts when its
edge, about 0.45 m, is inside), how far the struck were thrown, and the drawn effect's size on the ground
(renderer bounds: particles and projector boxes overshoot the paint, so only the ratio between the two levels is
meaningful). Stats.Area 1.00.

| Skill, track | Card says | Hit reach measured, ahead / side / behind | Throw measured | Drawn size ratio (cap / base) | Verdict |
|---|---|---|---|---|---|
| Marshal's Cleave, "Longer reach" 0 -> 3 | 3.2 m, 178° -> 4.4 m, 226° | 3.50 / 3.50 / 0 -> 4.50 / 4.50 / 0 | 1.84 m | 1.38 (card 1.375) | reach and arc match; **"Throws 2.2 m" was the knock number, not metres: the real throw is 1.84 m. Fixed: the card now shows metres (1.9 / 4.0 / 6.8 m for Throws further 0 / 1 / 2)** |
| Hoarfrost Field, "Wider" 0 -> 3 | 4 -> 5.2 m | 4.00 all round -> 5.25 all round | - | 1.30 (1.30) | match |
| Grave Circle, "Wider" 0 -> 3 | 3 -> 4.08 m | 3.25 -> 4.0-4.5 | - | 1.35 (1.36) | match |
| Red Harvest, "Wider" 0 -> 3 | 3.5 -> 4.55 m | 3.75 -> 4.5-4.75 | 0.42 | 1.31 (1.30) | match |
| Crimson Aegis, "Wider" 0 -> 3 | 4 -> 5.2 m | 4.00 -> 5.25 | 0.56 | 1.29 (1.30) | match |
| Bulwark, "Wider" 0 -> 3 | 3.5 -> 4.55 m | 3.75 -> 4.5-4.75 | 1.49 | 1.30 (1.30) | match |
| Grave Spikes, "Wider" 0 -> 3 | spike radius 1.7 -> 2.15 m | side 1.50 -> 2.50 (line ahead 7 m both) | 1.0 | **1.00** | **the hit widened, the drawn burst did not** (`bone_burst` is a Sigil prefab, which FxPool forces to scale 1). **Fixed:** added to FxPool's KeepScale and drawn at radius / 1.7 (1.0 at the base, so level 0 looks as before) |

Tracks that are not sizes (damage, how often, count, lasts, pierces, jumps, healing, shield) were checked in the code:
every one is read from the same `SkillTracks` function that the card row prints (`Abilities` and `Skills` call
`SkillTracks.Every / FrostLasts / Spikes / ShardCount / LancePierce / CurseJumps / HarvestNeed / HarvestHeal /
AegisShare / BulwarkCharges`), so the card and the hit cannot differ.

### Notes 5 and 6: Pale Court weapons, and the specials' weapons "backwards"

**Cause of "backwards":** every special body (the Warden's knight, the champion, the necromancer, the Lords, all the
Cinder specials) is a Polygon rig with **no finger bones mapped**. `GMCoreBuild.Grip` builds the fist from the index and
little-finger bones; without them it returned the hand bone's origin and identity rotation, so the prop hung at the
wrist in its own modelling pose (the Warden held its mace by the spiked ball). The skeletons are Sidekick rigs (fingers),
which is why they were right. **Fix:** a forearm grip for rigs without fingers (fist 0.07 m past the wrist, weapon out of
the thumb side, square to the forearm), and hafted weapons (axe, mace, hammer, cleaver, staff) seated on their handle by
a new `SeatHaftedLong` that finds the long axis from the mesh and puts the fist 22% from the butt (40% on staffs), head
out. Build report (`docs/core_generate.txt`): every special now says "NO FINGER BONES (forearm grip), hafted grip along
Y, head +/-".

**Each Pale Court melee body its own weapon** (owned Synty props, none of them a hero gear look):

| Body | Before | Now |
|---|---|---|
| Plain skeletons (SkeletonSpecies 01-05) | Dark Fantasy Sword_02 (also the hero's Sanguine Falchion look) | Dungeon Realms **Sword_Small_01**, a short sword |
| Armoured skeletons (FantasySkeletons 03-05) | the same Sword_02 | Dungeon Realms **Sword_Medium_02**, an arming sword |
| Grave Runner (flesh skeleton) | none | Dungeon Realms **Knife_Large_01** |
| Bone Captain | Dark Fantasy Axe_02 (the hero's Headsman's Axe look) | Dungeon Realms **Axe_Small_02** (war axe) |
| The Warden | Dark Fantasy Mace_02 (the hero's Ossuary Mace look) | Dungeon Realms **Mace_Large_02** |
| The Champion | Dungeon Realms Axe_Large_03 | unchanged, now gripped right |

(A first try with Dark Fantasy Sword_01 / Dark Fortress Sword_01 put 1.5 m greatswords in the skeletons' hands; replaced.)
Proof: `docs/shots/round21/kinds_pale_close_final.png` (the final line-up), `docs/shots/round21/grips_pale_before_left_after_right.png` (close line-up of every Pale Court kind, before /
after), `kinds_pale_close_after.png`, `kinds_cinder_close_after.png` (`-clipset kinds -kindszoom`, new close camera).

### Note 7: gaits in step

Bodies made together started their walk and run at time 0 and played them at the same rate, so a pack spawned together
stepped together. Now each body starts its gait at a random phase and keeps its own cadence (x0.94 to x1.06)
(`Anim.Init`). The autotest reports how spread the run cycles are at 60 s (`gait at 60 s: R`).

### Note 1: "a stab with a slash effect ... very jerky ... while moving extremely jerky"

**Cause of the stab/slash mismatch:** round 20 switched the sword to Synty's LightCombo01 A / B / C (the owner's pick from
the VFX preview). Measured on their hit frames, A and C are stabs (the hand travels 1.07 m forward, little sideways),
but the move table said "arc", and VFX's hook drew every light 1 as a cut to the left and everything else as a cut to the
right, whatever the blade did. The axe's light 1 (Kevin 1H01) was a stab too, and the greatsword's sweep back (Synty
HeavyCombo01B).

**Fixes:**
- Every clip's blade travel is measured at build time (`ClipEntry.sideways`, `ClipEntry.stab`). A stab always resolves and
  draws as a thrust (a line), and the arc's direction is the way the blade really goes (`SwingCall.dir`, used by VFX's
  hook). `docs/shots/round21/type_check.txt` lists every move: "cut to the left / right" or "STAB".
- The sword is back on round 19's Kevin cuts (1H04 to the right, 1H03 to the right, 1H02 the big diagonal to the left;
  the heavy is the 1H01 stab, drawn as the thrust). The axe's sweep is Kevin 1H04; the greatsword's sweep back is Kevin 2H03.
  Now no light or finisher is a stab.
- The instant turn to the aim at the start of every swing (the whole body snapped round, and with it the run blend of
  the legs) is now a fast turn (18 rad/s) before the hit frame; `-aimturn 0` restores the snap.

**The card audit after the fixes** (`docs/shots/round21/card_audit.txt`; the first run is `card_audit_before.txt`): the
cleave card now says "Throws 1.9 m" (measured 1.81 m); Grave Spikes' drawn size grows with "Wider" (the measure takes
the whole line's bounds, 10.6 -> 11.4 m; each burst is now drawn at the spike's radius). Every other row as before.

**Motion measure** (autotest line `battle N motion`, the sword hand's acceleration while a swing plays, in the body's
space and as the eye sees it with the body's own turns): `docs/shots/round21/chain/ab_motion.txt` and `types_final/`.

| Run (Cold Harrow, seed 1) | As seen: accel p50 / p95 / p99 (m/s2) | In the body's space p50 / p95 |
|---|---|---|
| Round 20 sword (`-r20moves`: Synty light combo, the owner's "jerky") | 351 / 1925 / 3352 | 336 / 1524 |
| Round 21 sword, instant aim snap | 585 / 2304 / 3602 | 539 / 2035 |
| Round 21 sword, aim turn 18 rad/s (shipped) | 561 / 2144 / 3403 | 539 / 2004 |
| Round 19 sword (`-oldweapons`) | - | 487 / 1954 |
| Round 21 axe / mace / greatsword | 411 / 1857, 357 / 1699, 253 / 1298 | 393 / 1733, 342 / 1559, 241 / 1220 |

Honest reading: this measure does not reproduce the owner's "jerky". The Kevin cuts are quicker swings (higher hand
acceleration) than the Synty takes, yet they are the round-19 sword the owner played without that complaint. What the
measure does show: the smooth aim turn removes about 7% of the p95 seen by the eye (the body no longer snaps round at the
start of each swing), and the cross-fade between chained swings is not the source (A/B of the fade 0.07 / 0.15 / 0.22 s and
the chain window 0.06 / 0.12 / 0.18 s, `chain/ab_sword.txt`: jumps 38% / 38% / 34%, and they cost 12-16% of the swings;
not shipped). **The owner should judge the clips**; if the sword still feels jerky, the next suspects are the per-hit
hit-stop at 3.5 swings a second and the speed change at the hit frame (1.8x before, 1.28x after).

**Clips** (`docs/shots/round21/clips/`, the player build, `-clipset combo` = standing on three dummies, `-clipset
moveattack` = running through a crowd with auto-attack; game camera and side camera; the side camera of the moving
clips is often inside the abbey walls):
- `clip_sword_combo_r20_left_r21_right.mp4`: round 20's Synty sword (stabs drawn as cuts) beside round 21's cuts.
- `clip_<type>_combo_after_game.mp4`, `_side.mp4` and `clip_<type>_move_attack_game.mp4`, `_side.mp4` for sword, axe,
  mace, greatsword (16 clips).

**Per-type autotests on the final test build** (`docs/shots/round21/types_final/`, Cold Harrow, seed 1):

| Type | Result | Swings | Foes / swing | Warden dps (lived) | Damage taken | Gait spread R at 60 s (random about 0.19) |
|---|---|---|---|---|---|---|
| Sword | won | 718 | 1.39 | 29 (27 s) | 45 | 0.26 |
| Axe | won | 524 | 1.53 | 16 (38 s) | 227 | 0.08 |
| Mace | won | 475 | 1.33 | 11 (58 s) | 312 | 0.13 |
| Greatsword | won | 384 | 2.75 | 28 (27 s) | 43 | 0.28 |

0 exceptions in every log. fps 60.

## Files changed (Core A)

Core/Scripts: Hero.cs (hit log and HUD publish, stance and preview, shape follows the clip, `SwingCall.dir`, aim turn,
motion measure, chain hooks), Weapons.cs (sword / axe moves, `SwingCall.dir`, `-r20moves`), Skills.cs (unchanged this
round), Enemy.cs (counters), Anim.cs (gait phase and cadence, `SetStance` for the simple graph, `GaitPhase`),
Abilities.cs (`TestFire`, spike burst size), SkillTracks.cs (`ThrowMetres`, the cleave card), FxPool.cs (`bone_burst`
keeps its scale, `LiveFrom`), GM.cs (`DressBody` stance for the preview, `GearChanged`), Library.cs (`ClipEntry.sideways`,
`stab`), ClipCapture.cs (`-clipset cardaudit`, `-kindszoom`), AutoPilot.cs (death log, motion and gait lines).
Core/Editor: GMCoreBuild.cs (`Travel`, `SeatHaftedLong`, `GripFromArm`, enemy weapons, `w_gs_b`, PlayerR21Test/Quick),
GMR20.cs (type check to round21). FX/Runtime/GMFxWeaponHook.cs: one line (`c.dir`), see "For the VFX lane".

## Final build (lead: every lane reported, 2026-11-21)

`GMCoreBuild.PlayerR21Final` regenerated everything in one editor run: Core C's `GMR21C.Prepare` (GMFieldPlaces), the gear
looks, `GMCoreBuild.Generate` (the core library, with every `FX/Sigil/FX_Sigil_*` prefab: VFX's loot and place keys
included), the type check (0 FAIL), `GMUIPrefabCheck.Run` on the latest GMUIRoot prefab (1785 fields, 122 empty, the UI
lane's optional ones; `docs/ui_prefab_check.txt`), then the test player in Builds/Player_r21 (0 build errors).
Tests: `docs/shots/round21/final/` (the type battles ran two at a time; the 4-province runs side by side; fps alone).

| Run | Result | Errors / exceptions | fps avg / 1% low | Peak alive | GPU at 100+ alive avg / max | Notes |
|---|---|---|---|---|---|---|
| 4 provinces, normal bot (seed 1) | **4 / 4 won** (Cold Harrow L14, Graven Hollow L15, Blackfen L18, Redwater Ford L19) | 0 / 0 | 60 / 60 | 115 | 10.1-11.8 / 13.8-15.1 ms | Graven Hollow was hard: 3,066 damage taken, 21 flasks (refills) |
| 4 provinces, explore bot (`-field explore`) | **4 / 4 won** (L17, L19, L21, L22) | 0 / 0 | 60 / 60 | 114 | 9.7-11.7 / 14.8-19.7 ms | a mace dropped and was worn in battle 4 (both bots) |
| Sword, Cold Harrow | won, L14 | 0 / 0 | 60 / 54 (two players running) | 104 | 8.6 / 14.1 | 687 swings, 1.35 foes a swing, 87 damage taken |
| Axe | won, L14 | 0 / 0 | 60 / 54 | 104 | 9.4 / 14.7 | 586 swings, 1.53, 272 taken |
| Mace | won, L14 | 0 / 0 | 60 / 54 | 104 | 8.1 / 29.0 | 480 swings, 1.37, 115 taken |
| Greatsword | won, L14 | 0 / 0 | 60 / 54 | 104 | 9.0 / 13.5 | 381 swings, 2.69, 151 taken |
| fps: Marrowgate, tier 3 from the start, greatsword + Cleave L5, alone | won, L20 | 0 / 0 | **60 / 60** | 112 | 10.2 / 14.8 | 23 frames over 25 ms at 100+ alive (single missed vsyncs, as in rounds 18-20) |

Build/ rebuilt with `GMCoreBuild.Player` at **2026-11-21 14:52** (`docs/core_r21_final_build.log`: Succeeded, 0 errors),
after checking that no Gravemarch.exe was running.
