# Core A state, round 22

Owner review of the round 21 build (lead, 2026-11-21). Every fix is checked in the PLAYER (Builds/Player_r22) with shots
or clips of the real situation. Status: **done. Build/ = round 22 (2026-11-21 19:30); Build_previous/ = round 21 (15:02).**

## Standing rule: two builds at all times (owner, 2026-11-21)

"From now on keep also the previous build, so we have 2 builds at all times." `GMCoreBuild.BuildExe` now calls
`KeepPrevious()` before any non-dev player is written into `Build/`: it refuses (throws, writes nothing) if a
Gravemarch.exe is running from `Build/` or `Build_previous/`, then mirrors `Build/` into `Build_previous/`
(`robocopy Build Build_previous /MIR /XD Gravemarch_BackUpThisFolder_ButDontShipItWithYourGame Dev`), and only then
builds. The build log line says where the player went and when the previous one was kept, e.g.
`[GMCoreBuild] player Succeeded, ... into Build/Gravemarch.exe; previous Build/ kept in Build_previous/ (mirrored ...)`.
Test builds (Builds/...) never touch either. The lead seeded Build_previous/ with the round 21 build (15:02).

## 11. "when I get hit I get red.. was this in the last build?" (answer only, nothing changed)

- **What:** the hero's hit flash, `HeroBody.Flash()`, called from `Hero.TakeHit` on every blow that gets through. For
  0.09 s it sets `_EmissionColor` = (0.9, 0.08, 0.04) on every skinned renderer of the hero (body, clothes and worn gear,
  all made from `Library.heroMaterial`, which has emission on). It is not a HUD vignette and not a VFX.
- **Since when:** the code is in every player build on disk, the oldest being `Builds/Player_r14` (2026-11-19), checked
  in each build's Assembly-CSharp.dll; no doc records it being added, so it is older than round 14.
- **In the round 20 build: yes.** `Builds/Player_r20`, Marrowgate tier 4 with no gear (so the hero is hit), frames
  recorded in the player: the hero turns solid bright red on the frame of a blow
  (`docs/shots/round22/red/r20_hit_before_and_on.png`, left the frame before, right the hit frame). A pixel scan of 600
  recorded frames found the red hero only on hit frames.
- Options for the owner (not done): keep it; make it a short dim tint (for example 30% of today's strength, the way the
  enemies' round-18 flash keeps the texture); or remove it.

## 4. "skeletons have the weapons backwards in their hands"

**Seen in the player first** (`Builds/Player_r22` before the fix, new `-clipset grips`: every melee body of both factions,
three at a time, close and low, running then swinging; `docs/shots/round22/grips/`): the five plain skeletons held their
sword by the point (`grips/grips_pale_0_attack/f_0022.png`). Everything else held its weapon the right way.

**Cause (mine, round 21):** I gave the plain skeletons Dungeon Realms' `SM_Wep_Sword_Small_01`, a falchion whose blade is
widest near its TIP. `SeatSword` finds the cross-guard as the widest slice of the mesh, so it took the tip for the guard
and put the hilt outward. (The forearm grip for finger-less rigs was not the cause: the skeletons have finger bones.)

**Fix:** enemies now use `SeatEnemySword`: the blade runs to the end farther from the prop's pivot (Synty pivots props at
the hand), and the guard is the widest slice in the half nearer the pivot. A first try (the end that is wider on average)
flipped the arming sword, the knife and the Lords' sword, whose guards are their widest part; the pivot rule gets all
of them right. The build report lists every seat (`docs/core_generate.txt`: "sword grip: blade +Y (pivot to the ends ...)").
Only Sword_Small_01 changed side. The hero's gear seats are unchanged.

**Proof in the player** (`docs/shots/round22/grips4/`, after the fix; folders `grips_<faction>_<group>_walk` and `_attack`):
| Group | Bodies |
|---|---|
| pale 0 | plain skeletons 01-03 (Sword_Small_01) |
| pale 1 | plain skeletons 04-05, armoured skeleton 03 (Sword_Medium_02) |
| pale 2 | armoured skeletons 04-05, Grave Runner (knife) |
| pale 3 | Grave Behemoth, Skeleton Archer, Grave Wraith (no melee weapon) |
| pale 4 | Bone Captain (axe), Necromancer (staff), the Warden (mace) |
| pale 5, 6 | the Champion (great axe), the three Lords (great swords) |
| cinder 0-3 | Thralls, Ember Runner, Gargoyle, Fiend, Hurler, Ember Captain (mace), Ash Witch (staff), Cinder Warden (cleaver), the Tyrant (great axe) |
Sheets: `grips_pale_sheet.png`, `grips_cinder_sheet.png` (each row a group: running, then three moments of the swing).

## 5. "what happened to the slash VFX??"

(The VFX lane also found and fixed its own part: the arcs were flat and seen edge-on from the camera; FX-only change.)

**Cause:** round 21 made the start sword a real item (Core B's Soldier's Sword) at rarity **Worn**. VFX draws rarity as
colour, and Worn is a dull grey at 65% opacity; on the dark ground of a night battle it all but vanishes. Before, the
start sword had no item (rarity -1), drawn as clean Tempered steel. The other suspects are cleared: no move is a stab
(type check), `SwingCall.dir` only picks the arc's side, the library holds every swing key (117 Sigil effects incl.
`swing_sword`, `swing_axe`, `swing_greatsword`, `mace_blow`, `mace_ring`), and the hook installs in the player (the arcs
draw in the clips below).
**Fix:** `Weapons.Rarity` treats the Soldier's Sword as the plain start sword (-1, clean steel), as before round 21.
Worn weapons found later still draw Worn; the VFX lane has been told the Worn finish is too faint on dark ground.

**Proof in the player** (`docs/shots/round22/slash/`, `-clipset combo`, game camera):
- `clip_start_sword_r21_left_r22_right.mp4` and `sheet_slash_start_r21_before.png` / `sheet_slash_start.png`: the start
  sword in the round 21 build (faint grey threads) and now (bright steel crescents).
- `clip_slash_axe_game.mp4`, `clip_slash_mace_game.mp4`, `clip_slash_greatsword_game.mp4` and their `sheet_slash_*.png`:
  the axe's wide sweeps, the mace's blows, stagger rings and ground ring with dust, the greatsword's big half-rings.

## 10. "remove glowing eyes of captains because they are not aligning well"

Captains' eye glints removed (`Horde.EyesOff`: BoneCaptain and its fallback body). Each other Pale special checked in a
player close-up (`grips3`): the **Necromancer's** glints sit in its mask's eye holes (`eyes_pale4_crop.png`): kept. The
**Lords'** glints float above the helmet's own red eyes (`grips3/grips_pale_5_walk/f_0018.png`), the **Champion's** sit on
the edge of its helm (`eyes_champion_crop.png`), and the **Warden's** head is too tall for the close camera to confirm:
all removed. So only the Necromancer keeps eye glints. (The Cinder Host had none since round 18.)
After, in the player: `docs/shots/round22/eyes_after_pair.png` (left: captain without glints, the Necromancer with them
in its mask, the Warden without; right: the Champion and two Lords without, the Lords' own red eyes only).

## UI's asks (docs/ui_state_r22.md)

- **The Armoury's live hero in the battle pause:** already in `GM.ArmouryPreview` (round 22, made while the pause is open
  in a battle; its stage is 4 km off and lit on its own; the camera is off while fighting).
- **YOUR STATS showed "-" on the map** for Damage, Life and Flasks: `Stats.HeroRows(null)` now gives the values a battle
  would start with (damage 20 x level and Iron / gear multipliers; life 320 + 12 a level + gear life; flasks 3 + gear).
- **Marshal's Cleave tile after a weapon swap:** the Cleave's form per type is one function, `SkillTracks.CleaveForm`, read
  by both the hit (`Abilities.OnSwing`) and the card rows: greatsword "Reach +0.6 m, Arc 360°, Throws x1.3", axe "Arc
  200°+, Bleed 30% over 3 s", mace "Quake ring" instead of reach and arc.
- **A passive not yet taken showed "+0 -> 15% faster":** the "now" value is empty for a first pick, so the card reads like a
  new skill's rows ("15% faster").
- **The pause's health bar kept the old maximum:** `Hero.GearSwapped` publishes life, flasks and rolls at once (Update does
  not run while the game is paused).

## Status

Items 4, 5, 10 fixed and shown in the player; item 11 answered (nothing changed). UI's asks done in code (compiled into
Builds/Player_r22). **Ready for the final build** on the lead's word: `GMCoreBuild.PlayerR21Final`-style regenerate, the
usual tests on Builds/Player_r22, then `GMCoreBuild.Player`, which now mirrors Build/ into Build_previous/ first.

## Final build (lead's GO, 2026-11-21)

`GMCoreBuild.PlayerR22Final` regenerated everything in one editor run (Core C's places, gear looks, the core library with
VFX's keys, type check 0 FAIL, UI prefab check 1786 fields / 122 optional empties), then Builds/Player_r22 (0 errors).
The hero's red hit flash and the shrine countdown are unchanged, as asked.

| Run (Builds/Player_r22, seed 1) | Result | Errors / exceptions | fps avg / 1% low | Peak alive | GPU at 100+ alive avg / max |
|---|---|---|---|---|---|
| 4 provinces, normal bot | 4 / 4 won (Cold Harrow L13, Graven Hollow L17, Blackfen L19, Redwater Ford L20) | 0 / 0 | 60 / 55 | 111 | 7.7-10.8 / up to 73.7 ms |
| 4 provinces, explore bot | 4 / 4 won (L16, L18, L21, L21) | 0 / 0 | 60 / 55 | 114 | 7.1-10.5 / up to 70.9 ms |
| Sword, Cold Harrow | won L14; 723 swings, 1.35 foes a swing | 0 / 0 | 60 / 60 | 104 | 11.2 / 15.0 |
| Axe | won L13; 513 swings, 1.51 | 0 / 0 | 60 / 60 | 104 | 10.0 / 14.8 |
| Mace | won L13; 453 swings, 1.26 | 0 / 0 | 60 / 60 | 104 | 10.5 / 14.3 |
| Greatsword | won L13; 364 swings, 2.67 | 0 / 0 | 60 / 60 | 104 | 10.0 / 14.5 |
| fps: Marrowgate tier 3, greatsword + Cleave L5 (first run) | won L20 | 0 / 0 | 59 / 59 | 114 | 9.1 / 37.4 |
| fps, rerun alone | won L21 | 0 / 0 | **59 / 60** | 101+ | 9.2 / 33.2 |

**fps, honestly:** during the 4-province runs and the first fps run another game was running on this machine ("A Knight of
No Account", D:\Codex\outputs\..., started 18:48; not ours, left alone). The rerun after it closed: average 59, 1% low
60, 49 frames over 25 ms with 100+ alive (round 21: 60 / 60, 23). In those frames the game's own work is small (main thread
5-8 ms, GPU 5-12 ms) while the frame took 33-50 ms: waits outside the game's frame, the same signature as rounds 18-21,
but more of them today. GPU at 100+ alive averages 9.2 ms. Not a Core regression that I can find; worth one rerun on a quiet
machine.

**A bug found by the evidence run and fixed before the build:** the map's Armoury showed YOUR STATS from before an equip
(GameState.HeroStats was only set in battle). `GM.MapHeroStats()` now sets them from the worn gear and the map's Domain
points in `PublishMap` and in GM's GearChanged handler, which runs before UI's own refresh. Player proof:
`docs/shots/round22/evidence/armoury_stats_before_after_equip.png` (damage 22 -> 23, attack speed 106%, area 112%, life
steal 1% after the greatsword and helm go on).

### Player evidence for the owner (`docs/shots/round22/evidence/`)
- **Level-up at level 10+:** `ui2/levelup_15_L12.png` (level 12; the passives read "5% faster" and "+10%", no "+0"),
  `ui2/levelup_10_L9.png`, `ui2/levelup_choice_guard_L10.png`.
- **The Armoury with a greatsword:** `ui3/armoury_3_greatsword_on.png`, `ui3/armoury_3b_greatsword_1s_later.png` (the hero
  in the two-hand guard holding the 1.6 m blade, idle moving between the two frames), `ui3/battle_greatsword_in_hand.png`.
- **Skeleton close-up:** `skeleton_closeup_attack.png`, `skeleton_closeup_walk.png`; every body: `grips_pale_sheet.png`,
  `grips_cinder_sheet.png`, frames in `grips/`.
- **Sword slash close-up:** `sword_slash_closeup.png`, clips `clip_sword_slash_game.mp4`, `clip_sword_slash_side.mp4`
  (the start sword, clean steel crescents).
- **Mid-battle gear swap:** `clip_gearswap.mp4` and `gearswap/` (Core B's `-gearswap`: paused mid-swing at 0:30, the
  Executioner's Greatsword and Gallowgate Greathelm equipped from the pause Armoury, resumed; `gearswap_report.txt`: sword ->
  greatsword, 2 -> 5 foes, reach 2.3 -> 3.1 m, life 320 -> 352, Iron 2 -> 3).

### Build folders
`Build/`: round 22, level0 and resources.assets 2026-11-21 19:30 (`docs/core_r22_final_build.log`: "player Succeeded,
0 errors, into Build/Gravemarch.exe; previous Build/ kept in Build_previous/ (mirrored 2026-11-21 19:30, robocopy exit 0)").
`Build_previous/`: round 21, 2026-11-21 15:02 (Unity's backup folder and Dev/ not copied).
