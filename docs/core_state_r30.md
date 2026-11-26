# Core A state, round 30: the Pale Keep made readable, the Regent armed (2026-11-24)

Brief: `docs/briefs/r30_round.md`, sections 1–3. Test player: `Builds/Player_r30_corea` (`GMCoreBuild.PlayerR30Test` /
`PlayerR30Quick`). **`Build/` is not touched** (still r29, 14:30) until the lead says go.
Shots: `docs/shots/round30/corea/`. The final proof is `run5/` (sword and Regent), with timing from `run3/`. 0 exceptions
in every log.

## 1. Banner-bearers, one at a time (`BattleRegent.cs`)
- **The fight:**
  - No bearers in the yard at the start; no wards on them; no bells.
  - Bearer 1 comes up a stair at **0:30** with his 4 armoured guards, walks to the hero and fights.
  - He is a Bone Captain body ×1.2 with the banner on his back and 1.5× a captain's health. He is named "Banner-bearer".
  - When he dies: "THE REGENT COMES DOWN", then the duel as before (3 s later, 30 s, at most 20% of the Regent's health).
  - When the Regent is back on the dais, the **next bearer comes 10 s later**. The bearers use the stairs in turn.
  - After the third: "THE PALE REGENT STANDS ALONE", the final fight.
- **GameState** (the contract approved with UI, additive in `GameContract.cs`):
  - `BearerAlive`.
  - `BearerPos`, updated every frame.
  - `NextBearerIn`, > 0 only while the next bearer is on his way.
  - `RegentBanners` / `RegentBannersBroken`, as before.
  - The bearer's bar: `BossName` "Banner-bearer" / `Boss01`.
  - `Hexed` / `HexedLeft`.
- **Texts:**
  - Objective: "KILL THE BANNER-BEARER", then "SLAY THE PALE REGENT".
  - Opening line: "The Pale Regent holds the Keep. Kill his three banner-bearers, then kill him."
  - "BREAK THE THREE BANNERS" and "BREAK THE NEXT BANNER" are gone. A new banner, "A BANNER-BEARER COMES", shows when
    one arrives.
- **Timing**, tuned from the first runs (4:24 / 5:02 were too short):
  - The Regent now has **5.2 Lords of health** (was 2.4), so the final fight carries the battle.
  - The court's XP now reaches level 13 at **3:10** (`CourtXpUntil` 190 s, was 315 s), so the hero is level 12–13 as the
    third bearer falls.

| Run (seed) | Bearers came | Banners fell | Final fight | Total | Level at banner 3 / end |
|---|---|---|---|---|---|
| run3 s1 | 0:30 / 1:30 / 2:30 | 0:47 / 1:47 / 2:48 | 2:46 | **5:36** | 12 / 13 |
| run3 s2 | 0:30 / 1:34 / 2:36 | 0:51 / 1:53 / 2:50 | 3:37 | **6:30** | 12 / 13 |
| run5 s1 (after the material fixes) | 0:30 / 1:30 / 2:30 | 0:47 / 1:47 / 2:41 | 3:03 | **5:46** | 11 / 13 |

There are only two duels, after banners 1 and 2. I read "the end of the third duel" as the third bearer's fight; level
13 arrives just after it.

## 2. The Regent's sword
- **Pick:** Dark Fortress `SM_Wep_Sword_01`, 1.47 m (×1.15 on his 1.6 body, about 2.7 m in the world).
  - It has a winged cross-guard, a skull at the cross and a blue-violet edge (texture `Texture_01_B`).
  - It is not a hero gear look.
  - All 27 owned long swords were compared: `sword_candidates.png` / `.txt`. The texture variants: `sword_textures.png`.
- New model `PaleRegent` (the Colossus body plus the sword) on **Kevin Iglesias' two-handed clips** (the Lord's set):
  - idle `l_idle`, walk `k_walk`;
  - his swing `l_sweep`;
  - his lunge `l_leap` (was `e_heavy`);
  - the rune-ring cast `l_cast` (was `e_cast`).
- **Grip:**
  - The right hand holds the sword; the left hand is laid on the grip by `TwoHandGrip`, as the hero's greatsword.
  - The left hand lets go while he casts (the rune ring and his spells).
  - Grip error measured in the player: idle 0–2 cm, sweep 0–35 cm (one side reaches, the other is 35 cm short at the
    swing's 85%), lunge 22 cm.
  - In the shots both fists read on the hilt.
- **Colour** (lead and VFX: the blade read pink or red under the violet flame):
  - It was VFX's red rank trim for bosses (`GMFxDrive.AddWeaponTrim`). It is now **off for the Regent**.
  - The blade has its own material (`enemy_weapon_regent`): the blue-violet texture, plus the pack's emissive map turned
    to greyscale (`Generated/Textures/regent_blade_emissive.png`) and tinted blue-violet.
  - His wind-up glow is blue-violet, not red, and the red hand glint is off for him.
  - The rendered prefab is `sword_built.png`.
- VFX's flame: `GMFxRegent.SwordFlame(sword, right hand)` at spawn. It is dim while he sits warded and bright
  (`SwordBright`) in the duels and the final fight.
- **Body:** a faint ivory self-light (0.05) on his body material so the green braziers don't turn him mint. An earlier
  0.16 washed him out; see run4.
- Proof (third person, on the Pale Keep, `run5/sword_sheet.png`; files in `run5/sword/`):
  - Idle: `30_sword_idle_a/b`.
  - Full body: `30_regent_full_body`.
  - Mid-sweep: `30_sword_mid_sweep_a/b`.
  - Mid-lunge: `30_sword_mid_lunge_a/b`.
  - Mid-cast: `30_sword_mid_cast`.
  - The duel and the final fight with the flaming sword: `run5/regent_s1/12_regent_duel_1`, `30_final_1..3`.

## 3. Bone and Hex spells
All are cast through VFX's `GMFxRegent` calls, with damage applied by Core.

| Spell | When | Rule | Damage |
|---|---|---|---|
| Grave Spikes line | every 9 s: from the dais, in duels, in the final fight | 12 m × 1.4 m line toward the hero, damage at 1.0 s. From the dais (hero out of reach) it starts 9 m short of the hero and runs through him | 7 |
| Marrow volley | every 7 s: duels and final | 0.6 s wind-up at his left hand, then 7 shards over a 50° fan, 10 m, 16 m/s | 2.5 a shard |
| Witchmark | every 12 s from the dais, every 10 s in the final fight | a slow violet bolt (7 m/s) that turns toward the hero at 0.9 rad/s; a hit Hexes him for 5 s | 3 + Hexed |
| Grave Circle | every 12 s: duels and final | 5 m under the hero, 1.2 s tell, then 4 s of ticks every 0.5 s inside | 0.8 a tick |
| Rune ring | as before | VFX recoloured it violet | as before |

- **Hexed:** the hero takes 20% more damage for 5 s (`Hero.HexedUntil`; VFX's mark over him; UI shows "Hexed: you take
  20% more damage.").
- All values × the difficulty tier's damage, so the same at Night.
- **The target:** a level-13 hero (464 health) who dodges nothing in the final fight loses about **154 a minute = 33%**:

| Source | Per minute |
|---|---|
| Spikes (6.7 × 7) | 47 |
| Marrow (8.6 volleys × about 2 shards × 2.5) | 43 |
| Witchmark (6 × 3) | 18 |
| Circle (5 × 8 ticks × 0.8) | 32 |
| Subtotal | 140 |
| Hexed about half the time | ×1.1 |

- The autopilot dodges: measured spell damage in its final fights was 61–97 a minute (13–22% of its health).
- In run3 s1, spells did 349 of the 600 total damage.
- Spells cast per battle, run3 s1: spikes 36, witchmark 24, marrow 30, circle 17.
- The waiting part is never empty: from the dais he casts the spike line and the Witchmark at the hero.

## Proof shots (`run5/regent_sheet.png`, files in `run5/regent_s1/`)
- `30_regent_0020_timer`: 0:20, no bearer yet, "Banner-bearer coming: 0:09" under the objective, "Banners: 0 of 3".
- `30_bearer_1`: bearer 1 fighting, his "Banner-bearer" bar. The off-screen marker is UI's; he is on screen here.
- `12_regent_duel_1`: a duel.
- `30_final_1..3`: the final fight with the violet circle, spikes and the flaming sword.
- `30_hexed`: the Hexed mark over the hero and the status line.

## Files changed (Core A)
- `BattleRegent.cs`: bearers, spells, timing, sword.
- `Battle.cs`: resets.
- `GM.cs`: objective text.
- `Hero.cs`: Hexed.
- `Skills.cs`: `Missile.EnemyShot`.
- `Horde.cs`: the PaleRegent anim set, the grip, the 2H cast/lunge, no rank trim on him.
- `Enemy.cs`: his violet tell, no glint.
- `TwoHandGrip.cs`: `Hold`.
- `AutoPilot.cs`: r30 shots and log.
- `ClipCapture.cs`: `-clipset regentsword`.
- `Editor/GMCoreBuild.cs`: the PaleRegent dress, his blade and body materials, PlayerR30Test/Quick.
- `Editor/GMR30Sword.cs` (new): candidate, texture and built renders.
- Contract: `Contracts/GameContract.cs`, additive fields only, agreed with UI through the lead.
- VFX's files were called, not edited.

## Not done / notes
- VFX's spike line (now unlit ivory) on the Pale Keep: `run7/sword/30b_spike_line.png` reads ivory. The red-brown spikes
  in some final shots are the hero's own Grave Spikes skill.
- The bearer's off-screen marker (green arrow) shows in `30_bearer_1` at the right edge.

## Round 30b: the swings drawn on the real blade (VFX's GMFxBossBlade)
- **The Regent:** `GMFxRegent.Sweep(e, sword)` at his swing's hit frame and `Lunge(e, dir, sword)` as the lunge starts,
  with his `GM_Weapon` (`Enemy.WeaponT`, the transform `SwordFlame` follows).
- **The Lords:**
  - `GMFxBossBlade.Follow(sword, right hand)` once when he spawns.
  - `GMFxBossBlade.Slash(sword, edge, mid, core)` at the hit frame of `l_cleave` and `l_sweep`, in steel and ivory:
    edge (0.22, 0.24, 0.28), mid (0.85, 0.82, 0.72, the hero's steel slash), core (1, 0.97, 0.9).
  - The two raised Hovl `k_slash` plays are gone. When the blade has no path yet, nothing is drawn.
  - In the test, 1 Lord slash of 1 was drawn on the blade.
- Proof on the Pale Keep, third person (`run6/arc_sheet.png`, files in `run7/sword/`):
  - `30b_regent_sweep_arc`: the Regent just after his sweep, the violet ribbon along the blade's path.
  - `30b_lord_swing_arc_a/b`: the Lord just after his cleave, from both sides, the ivory arc on his blade.
  - `30b_spike_line`: the ivory spike line.
- Timing after these changes: run6 s1 won in 5:52 at level 13 (0 exceptions).

## Final build (lead's GO, 2026-11-24)
- Before the build: no other Unity process held the project, and no Gravemarch.exe was running from Build/ or
  Build_previous/.
- Built with `GMCoreBuild.PlayerR30Final` (new): r29's final steps, GM_DEBUG on, all lanes' round 30 code (UI's card fit
  and Pale Keep HUD, VFX's GMFxRegent, GMFxRegentHex and GMFxBossBlade). Log `docs/core_r30_final_build.log`: Succeeded,
  1938.1 MB, 0 errors.
- Build/ (r29) was mirrored into Build_previous/ first (robocopy exit 1).
- **Build/**: Assembly-CSharp 2026-11-24 16:02:37.
- **Build_previous/**: r29, 14:30:57.
- **Smoke test from `Build/Gravemarch.exe`** (autotest, which never writes a save; `docs/shots/round30/corea/final_build/`).
  **0 exceptions** in all three logs.

| Run | Result | Time | Level | Notes |
|---|---|---|---|---|
| The Pale Regent | won | 5:34 | 13 | Final fight 2:53 |
| Graven Hollow, a Hold with a Lord | won | 6:48 | 17 | The Lord rose at 6:02 and fell after 43 s. Duel shots `hold_lord_graven/10_duel*.png` |
| Cold Harrow (Treasure) with UI's `-uicards` at 1920x1080 | won | 6:06 | 15 | The map cards for every type, `cards/`. The open card (Cold Harrow) has its Attack button on screen; the tallest cards (the Pale Keep, Lord) fit with their button visible |

The map cards at a glance: `final_build/cards_sheet.png`.
