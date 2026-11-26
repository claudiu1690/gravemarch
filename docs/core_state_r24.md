# Core A state, round 24 (owner review of round 23)

Brief: `docs/briefs/r24_review_fixes.md`. Test player: `Builds/Player_r24_corea` (built 2026-11-23 through
`GMCoreBuild.PlayerR24Test` / `PlayerR24Quick`; `Build/` not touched). Shots and clips: `docs/shots/round24/corea/`.
Status: **done; final round 24 build in `Build/`** (2026-11-23 13:48, lead's GO). Round 23's build kept in `Build_previous/`.

## Note 1: "2h sword animations are very jerky" (Core A)

### How it was measured
A new clip set in the player, `-clipset flow` (ClipCapture.Flow), plays the move as in the game. The sequence is
idle, then a run to four standing dummies, then the auto-attack combo standing, then the combo while strafing left
and right, then a run back out, then idle. A heavy press follows. It is recorded in the high view (zoom 1) and in
close third person (zoom 0).

A per-frame log, `MotionLog.cs` (order 1000, after the animator and after the two-hand grip), records in the hero's
space:
- both hands and the left elbow;
- the weapon's tip (the mesh corner farthest from the fist);
- the clip, its time, its speed and the blend weights.

Other options:
- `-clipfps 120 -noframes` measures at 120 fps without PNGs.
- `-gsold` plays round 23's greatsword timing in the same player, for the A/B.

### The cause (measured, `flow_before/`, round 23 timing)
The sword plays Kevin 1H clips from frame 0, with at most a 1.4x speed change at the hit. The greatsword is
different in three ways:
1. **Light1 and the finisher start mid-motion and play at 1.8x.** They are Synty full takes (HeavyCombo01A,
   HeavyFlourish01) with long wind-ups. To land the hit on time, the code cut the wind-up and started part-way into
   it (clip 0.43 s and 0.55 s) at the 1.8x cap.
2. **Every swing changed speed in one frame at the hit.** The speed dropped from 1.8x to 0.7-0.77x on the hit frame,
   a 2.3-2.5x step. The swing hit fast, then nearly froze.
3. **The next step cut in 0.06 s after the hit, with a 0.07 s cross-fade.** The follow-through was still moving at
   full speed, so the 1.6 m blade jumped up to 1.2-1.4 m in one frame into the next clip's start pose. Light2 is a
   different rig's clip (Kevin 2H03), so its start pose is far from where light1 ends.

The two-hand grip was not the cause. The left hand and elbow showed no spikes apart from the swings themselves.

### The fix (greatsword only; sword, axe and mace timing unchanged)
`WeaponMove` has new optional fields: `start`, `pre`, `post`, `ease`, `follow` and `chainFade`. They are set for the
greatsword through `Weapons.Even` and used by `Hero.StartAttack` and `Hero.Acting`:

| Step | Clip | Start | Speed to hit | After hit | Ease | Follow-through before next | Fade |
|---|---|---|---|---|---|---|---|
| light1 | w_gs_a | 0.62 s | 1.25 | 1.0 | 0.18 s | 0.22 s | 0.16 s |
| light2 | w_gs_b (Kevin 2H03) | 0 | 0.62 | 0.62 | none | 0.16 s | 0.16 s |
| finisher | w_gs_turn | 0.90 s | 1.30 | 1.0 | 0.18 s | 0.22 s | 0.16 s |
| heavy | w_gs_heavy (Kevin 2H04) | 0 | 0.75 | 0.9 | 0.18 s | 0.20 s | 0.16 s |

The time from the press to the hit stays about the same (0.42 / 0.52 / 0.44 / 0.65 s). The combo now cycles about
1.3x slower, because the follow-through plays out. **Light and finisher damage is ×1.3**, so the greatsword's damage
per second stays as in round 23. This is a balance call for the lead.

### Result (`final_flow_gs_old` vs `final_flow_gs_new`, same player, 30 fps)

| Measure (blade tip) | Round 23 timing | Round 24 |
|---|---|---|
| Swing frames where the tip jumps more than 1.0 m | 19% (100 of 521) | 12% (66 of 537) |
| … more than 1.5 m | 43 | 28 |
| Speed change at a clip switch (mean / p90) | 35 / 68 m/s | 26 / 44 m/s |
| Speed step on the hit frame | 22 frames, p90 69 m/s | none (eased) |

One outlier remains: a 118 m/s pop when light2 cuts in during the strafe. The sword measured in the same player:
16% of frames over 1.0 m, switch p90 46.

The in-battle autotest motion line (hand acceleration p95, as the eye sees it, moving):
- greatsword March: 990 m/s²;
- axe Hold: 1887 m/s²;
- sword Hold: 2417 m/s²;
- mace March: 1511 m/s².

**The greatsword is now the smoothest of the four.**

Clips (mp4 plus frames), high view and close third person, plus the heavy:
- after: `final_flow_gs_new/flow_greatsword_{high,third,heavy}.mp4`;
- round 23 timing: `final_flow_gs_old/` (same player, `-gsold`);
- round 22's own player: `combo_gs_Build_previous/` (`-clipset combo -weapon greatsword`).

Round 22 and round 23 have the same greatsword timing code. The other weapons are unchanged:
`final_flow_{sword,axe,mace}/`.

## Notes 2 and 8: measured paths for VFX (sent to the VFX lane)
- `docs/core_r24_paths_greatsword.csv` and `docs/core_r24_paths_mace.csv`: per frame at 120 fps, from the press to
  hit + 0.35 s, in the hero's space. Columns: right hand, left hand, weapon tip. Every combo step is included,
  standing and moving, plus the heavy, with the hit frame marked.
- **The mace smash's hit frame was on the upswing.** The library's hit for Kevin 1H05 (fastest hand) is clip 0.333 s,
  where the head is 2.2 m up and rising. The downswing reaches its lowest at 0.250 s. `WeaponMove.hitAt` now puts
  the mace finisher's blow at 0.250 s, and the mace slam's at 0.515 s (it was 0.487, with the head still about 1 m
  up). Measured after the change, the hit and the lowest head point are the same frame for both.
- Mace light1 (lowest head point 0.76-0.84 m) and light2 (0.42-0.59 m) never reach the ground, so they get no crack.
- VFX confirmed in its own build: the slam's crack fires at the head's lowest point and light blows get none.
- **The smash in my clip** (`final_flow_mace/smash_zoom.png`, frames 48-51 of `flow_mace_third`): the crack ring and
  dust appear on the frame the mace comes down at the hero's front, not on the upswing.

## Note 3: icons above mobs in a March (with UI; lead's decision)
Found in round 23's shots, both from Core A's code:
1. **The objective marker rode on an enemy.** During an ambush, `GameState.ObjectivePoint` was the nearest ambusher,
   so UI's "SITE" diamond sat on top of it. Now it is the wall's place on the road (`BattleMarch`). UI also hides the
   pointer during an ambush.
2. **The ward curtain's pictograms.** These were the eye, witch hat, pentagram and wand from the Synty HUD icon set,
   hung at 1.3-2.2 m in front of the crowd. They are replaced by four plain carved rune marks drawn in code
   (`GMCoreBuild.WardRunes`: a stave with straight branches, white strokes tinted the curtain's violet). They are
   set low along the curtain's foot (0.42 m, 0.6 m tall, 9 per wall) with a softer pulse. The rune curtain itself
   is kept.

Proof (player, ambush at wall 1, Pale and Cinder, high view and close third person):
- `march/{pale,cinder}_{high,third}/07m_ward_*.png`;
- sheet `ward_sheet.png`.

In close third person the strokes show only as faint marks at the curtain's foot, and no marker floats over the
crowd. In the high view the curtain is mostly off screen at the moment of the shot.

`-autozoom 0` (new) runs an autotest in close third person.

Seen but not changed: in a Hex build, the Witchmark skill puts an eye-in-a-circle sigil on the ground under cursed
foes (`march/pale_high/07m_ward_1.png`). It says something true about those foes; flagged for the lead.

## Regression (player `Builds/Player_r24_corea`, seed 1, 0 exceptions in every log)

| Run | Result | Time | Level | fps avg / 1% low |
|---|---|---|---|---|
| Mirewake March, sword, high | won | 2:04 | 13 | 60 / 60 |
| Mirewake March, sword, close third | won | 2:04 | 12 | 54 / 54 |
| Redwater March, sword, high | won | 2:48 | 12 | 60 / 60 |
| Redwater March, sword, close third | won | 2:37 | 12 | 60 / 54 |
| Mirewake March, greatsword | won | 2:41 | 13 | 60 / 54 |
| Redwater March, mace | won | 3:04 | 13 | 60 / 60 |
| Cold Harrow Hold, sword | won | 6:06 | 13 | 60 / 54 |
| Cold Harrow Hold, axe | won | 6:06 | 13 | 60 / 60 |

Pursuers paid 0 XP in every March.

## Files changed (Core A)
- Scripts:
  - Weapons.cs: even-swing fields, greatsword timing, `hitAt` for the mace smash and slam.
  - Hero.cs: StartAttack / Acting use them.
  - Anim.cs: read-only weights.
  - MotionLog.cs: new.
  - ClipCapture.cs: `-clipset flow`, `-clipfps`, `-noframes`.
  - AutoPilot.cs: `-autozoom`.
  - BattleMarch.cs: ambush objective point.
  - WardCurtain.cs: rune marks.
- Editor:
  - GMCoreBuild.cs: `WardRunes`, `PlayerR24Test` / `Quick`, and `PlayerR23Final`, kept.
- New textures: `Core/Generated/Textures/ward_rune_0..3.png`.

## Final build (lead's GO, 2026-11-23)

`GMCoreBuild.PlayerR24Final` (new) runs these steps, then builds `Build/Gravemarch.exe`:
- GMR21C.Prepare;
- Core B's `GMItemRenders.All` (140 renders, 0 problems);
- the gear looks;
- `Generate`, which registers VFX's new FX_Sigil_* prefabs, `mace_blow` / `mace_shock` / `mace_blunt` included, and
  draws the ward runes;
- GMR20.TypeCheck;
- GMUIPrefabCheck.

BuildExe mirrored `Build/` (round 23) into `Build_previous/` first (robocopy exit 1 = copied). No Gravemarch.exe was
running from either folder. Log `docs/core_r24_final_build.log`: Succeeded, 1770.1 MB, 0 errors.

| Folder | Assembly-CSharp.dll | What |
|---|---|---|
| `Build/` | 2026-11-23 13:48 | round 24: all lanes' r24 code |
| `Build_previous/` | 2026-11-22 23:03 | round 23 |

### Smoke test from `Build/Gravemarch.exe` itself (seed 1, `docs/shots/round24/corea/final_build/`)
0 exceptions in all 7 logs.

| Run | Province | Result | Time | Level | fps avg / 1% low | XP from pursuers |
|---|---|---|---|---|---|---|
| march_pale_sword (UI shots) | Mirewake, Pale Treasure | won | 2:04 | 13 | 60 / 60 | 0 |
| march_cinder_sword (UI shots) | Redwater Ford, Cinder Treasure | won | 2:14 | 12 | 60 / 60 | 0 |
| march_greatsword | Hoarfell, Pale Treasure | won | 2:20 | 13 | 60 / 60 | 0 |
| march_mace | Scorchmoor, Cinder Treasure | won | 3:29 | 13 | 60 / 60 | 0 |
| stall_cinder (`-marchstall`, UI shots) | Redwater Ford | died at 6:25, past the enrage | 6:25 | 7 | 60 / 60 | 0 (804 killed) |
| hold_sword | Cold Harrow | won | 6:06 | 13 | 60 / 60 | (Hold) |
| armoury (`-armouryshots`) | pause Armoury | 12 pieces shown, then the test ends | | | | |

The armoury run reports "HOLD LOST, time 0" because the shot test quits the battle once its pictures are taken.

Seen in the shots:
- The road bar, and no SITE pointer during an ambush: `ui_pale/road_*`, `ui_cinder/road_*`, `*/07m_ward_*`.
- Faction texts, e.g. "THE DEMONS FALL BACK": `ui_cinder/banner_other_*`.
- At 6:00, "THE DEMONS CLOSE IN!" over magenta pursuers with VFX's pink rings: `ui_stall/banner_600_big_4.png`; the
  5:00 small banner is `ui_stall/banner_500_small_2.png`.
- The greatsword and mace in real Marches: `march_greatsword/`, `march_mace/`; overview `sheet1.png`.
- The pause Armoury: hoods, helms and chests shown alone, no body (`armoury/armoury_00..11_*.png`, `armoury_grid.png`,
  overview `armoury_sheet.png`).
- Hex builds still show the Witchmark eye sigil under cursed foes (flagged above, not changed).
