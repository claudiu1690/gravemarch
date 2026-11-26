# Core B state, round 22: gear changes during a battle (owner: "why can't I change gear during battle? I should be able to do that")

Status: **done, verified in the test player** (`Builds/Player_r21b`); Core A does the final build. Lanes as round 21 (Gear, GearTable, Relics, Camera, the chest / loot parts of Battle); small marked
wiring in GM.cs and one method in Hero.cs (Core A's file, additive, see below).

## The rule now
Gear requests (Equip, TakeOff, Salvage, Temper, ToStash) work whenever no fight frame is running: the map, the result
screen, and **the pause menu in battle**. Not while a level-up card is up. `GameState.GearLocked` follows the flow
(false when paused in battle). Core renders `HeroPreviewRT` in the pause menu too while `GameState.ArmouryOpen`.

## For UI
- `GameState.GearLocked` is false in the battle pause menu now: make the pause Armoury fully usable when it is false.
- `GameState.ArmouryOpen` / `GearHover` / `HeroStatsIf` work in the pause menu as on the map.

## For Core A (Hero.cs)
- Added `Hero.GearSwapped()` (after `ResetGearLive`): applies life / flasks / rolls from gear, clamps them to the new
  maximum, resets the combo (and ends a swing in progress) and clears `stanceOf`, so `ApplyStance` re-seats the stance,
  grip and held length next frame. GM calls it after a mid-battle gear change. Nothing else in Hero.cs changed.

## What happens on a mid-battle change (GM.GearInBattle)
Gear sums (damage, speed, crit, foes, reach ...) are live; `Stats.Points` is recomputed (Domain points from gear);
`Build.AllowedDomains` is recomputed, so the card pool follows from the next level-up (cards already picked stay);
`DressBody` (all slots, weapon included); `Hero.GearSwapped`; the new weapon type's effects are prewarmed;
`GameState.HeroStats` refreshed.

## Player evidence (`docs/shots/round22/coreb/`)
Test `-gearswap <dir>` (`Core/Scripts/GearSwapTest.cs`, nothing without the flag): at 0:30 of battle 1, **while the hero is
mid-swing**, it pauses through `GameRequests.Pause`, equips Executioner's Greatsword (Lordly) and Gallowgate Greathelm
(Lordly) through `GameRequests.Equip` (the pause Armoury's requests), resumes, and records. Cold Harrow, seed 1, zoom 0.35,
errors 0 (`swap3/gearswap/gearswap_report.txt`):
| | Before (paused mid-swing) | After resume |
|---|---|---|
| Weapon / type | Soldier's Sword / Sword | Executioner's Greatsword / Greatsword (look `sword_G`) |
| Helm | none | Gallowgate Greathelm (on the body) |
| Light swing: foes, reach | 2, 2.3 m | 5, 3.1 m |
| Life | 332 / 332 | 364 / 364 |
| Damage | x1.08 | x1.18 |
| Domain points | Iron 2 | Iron 3 (the helm's point) |
| Hero state | Attack (mid-combo) | Free on the paused frame (combo reset), then greatsword swings: 9 in the next 6 s |
`GameState.GearLocked` was false while paused. Pictures: `gearswap_look_before_left_after_right.png` (the hero before /
after, the two-handed greatsword and helm), `gearswap_clip_sheet.png` and `clip_gearswap_greatsword_r22.mp4` (6 s after
resume: the greatsword's wide sweeps), `gearswap_sheet.png` (before, paused, after equip, resumed).

## Seen, for UI
On the paused frame right after the Equip requests, the pause menu's Build Sheet still showed the old rows (Sword, 2 foes,
2.3 m) and empty worn sockets: please refresh it on `GameEvents.GearChanged` (Core also refreshes `GameState.HeroStats`).
