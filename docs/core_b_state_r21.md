# Core B state, round 21 (gear fixes, the chest, the camera, the Soldier's Sword)

Owner: Core B (Opus). Lanes: Gear.cs, GearTable.cs, Relics.cs, Core/Camera/*, the Warden-chest and loot-payout parts of
Battle.cs (plus small, marked wiring in GM.cs). Status: **done; tested in Builds/Player_r21b** (the project did not compile
for a while at 12:00 because of Core C's FieldPlaces.cs in progress; not mine).

## For Core C (FieldPlaces' Reliquary) and anyone with a chest: one call

The owner's rule (round 21): a chest opens with an effect, the piece drops and flies to the hero on its own, the chest
fades. No walk-over. Use:

```csharp
// Battle.cs (Core B). Returns where the piece lands. `taken` runs exactly once, about 2.0 s later: grant the piece there.
Vector3 land = Battle.I.LootChest(chestPos, heroPos - chestPos, piece.rarity, domainOrNull, piece.id, () => TakePiece());
```
It plays VFX's `GMFxLoot.Loot` (chest, lid, item model of that item, beam, flight, pickup burst, dissolve gone by 3.75 s),
with a guard that calls `taken` anyway if the effect cannot (no model), and the old prop + Sigil orb when VFX's prefabs are
not in the library yet. FieldPlaces.OpenReliquary today plays `chest_open` itself and keeps a walk-over pickup + "Walk
over the piece to take it": please switch to the call above (do not also play `chest_open`: it IS the chest).

## For VFX
Wired as `docs/vfx_state_r21.md` says: the Warden's chest via `GMFxLoot.Loot` (rarity, Domain, item model: weapon
`GearLooks.Weapon(look).prefab`, gear `Find(look).parts[0]`, trinket null); a Warden with no piece: `GMFxLoot.Open` +
`Fade` at `FadeAt`; the vault (Treasure ending): `Open` lit in the best offer's rarity when the vault appears, `Fade` 0.4 s
after "THE VAULT IS YOURS" (gone before the win). Prewarm added in GM (`chest_open`, `chest_fade`, `loot_*`, 1 each).
Note: `GMFxLoot.Tick` only calls `onPickedUp` when `d.item` exists; with no model and no `loot_item_default` it never
fires. Core guards it; you may want to call it regardless.
My own effect-name list from earlier this morning is withdrawn (yours is used).

## For UI
- Confirmed your uid fix with the scripted Armoury session (all 42 items, twice; salvage from stash / worn / waiting).
  Core also accepts the item id now (`Gear.Resolve`), so an old path cannot silently fail again.
- `GearView.starter` (new, additive): true for the **Soldier's Sword** (the start weapon, worn when no other weapon is).
  It cannot be taken off, salvaged or tempered (Core refuses); please disable those three buttons when `starter`.
- The ledger has 42 entries; `GMArmoury.cells` holds 40, so the last two (Gallowgate Maul, Executioner's Greatsword) never
  show. (Tabs are hidden this round, so low priority.)

## For Core A
- `soldiers_sword` is in: name **"Soldier's Sword"** (not "Worn Soldier's Sword": the UI writes "<name>, <rarity>", so it
  would read "Worn Soldier's Sword, Worn"), look `sword_A` as asked, Sword type, no lines, no Domain. `GearTable.Get`
  finds it; it is NOT in `GearTable.Items` (so the 42-item loot pools, ledger and checks are unchanged).
- The weapon slot is never empty now: `Gear.Worn(GearSlot.Weapon)` returns the Soldier's Sword (rarity 0) where it used
  to return null, so `Weapons.Rarity` is 0 instead of -1 for the start sword (VFX draws both as steel).

## Status and evidence

### 1-2. Equip / take off / salvage (owner: "can't equip Gallowgate Maul", "can't re-equip", "salvage doesn't disappear")
- **Cause:** the round-19/20 UI sent `GearView.id` (the item, "gallowgate_maul") where Core's requests take the piece's
  uid ("g12"); `Gear.Find` returned null and every Equip / Salvage / Temper / ToStash from the Armoury and Spoils did
  nothing (TakeOff works by slot, which is why a weapon could come off but never go back on). The Maul itself was fine
  (type Mace, look `mace_D`). UI fixed its side this round; Core now also resolves an item id (`Gear.Resolve`: Equip the
  newest spare, Salvage the weakest spare never the worn one, Temper the worn one), so it cannot silently fail again.
- Salvage already removed the piece from stash / worn / waiting, added Grave-iron, saved and fired `GearChanged`; it
  just never ran. Checked now through the UI's own path.
- Check `Gravemarch.CoreEditor.GMR21.GearCheck` -> `docs/shots/round21/gear_check_r21.txt`: **29 of 29 pass**, incl.
  all 42 items equipped and taken off twice through `GMGear.Request`, salvage from stash / worn / waiting, a worn weapon
  salvaged leaves the Soldier's Sword, the save file, the event, a round-20 save with no weapon. Round 19's check re-run:
  15 of 15 (`docs/shots/round21/gear_check_r19_rerun.txt`).

### 5. The Soldier's Sword (start weapon as an item)
`GearTable.Starter` (`soldiers_sword`, "Soldier's Sword", sword, no lines, look `sword_A`), worn whenever the weapon slot
would be empty (new save, old save, after taking off or salvaging a weapon); a found weapon goes onto the hero over it
(as onto an empty slot); never stashed, salvaged, tempered or taken off; not in loot or the ledger. `GearView.starter`.

### 3. The chest
- Warden: `Battle.WardenChest` -> `Battle.LootChest` (VFX's `GMFxLoot.Loot`): opens, the piece (its own model, rarity
  colour) arcs out, lands, flies to the hero, taken at ~2.0 s (GM: pickup notice, worn if the slot was empty, dressed),
  then the free card pick; the chest dissolves by 3.75 s. Banner "His chest: gear, a free pick and a full flask"; the
  walk-over and "Walk over the piece" are gone. A Warden without a piece: open + fade. Vault (Treasure ending): VFX's
  chest opens lit in the best offer's rarity, fades 0.4 s after "THE VAULT IS YOURS" (gone before the win). The old
  `chest` prop is only a fallback if VFX's prefabs are missing from the library.
- Test player `Builds/Player_r21b` (`GMCoreBuild.PlayerR21bTest`), flags added: `-wardenat S`, `-endkind Treasure|None`.
  Clips in `docs/shots/round21/coreb/`: `clip_warden_chest_r21.mp4` (full crowd), `clip_warden_chest_quiet_r21.mp4`
  (`-crowd 6`), sheets `warden_chest_r21_sheet.png`, `warden_chest_quiet_closeup.png`; vault `clip_vault_chest_r21.mp4`,
  `vault_chest_r21_closeup.png`. Report lines: `[GM] Warden's chest: Gallowgate Greathelm, Worn -> worn`, errors 0.
### 4. The camera

**"Weird stuff between zooms when moving left-right" (fixed).** The round-9 rig computed two cameras (third person and
the war table) and blended their positions and rotations by the zoom. In between: (1) the third-person camera's wall
collision (snap-in, 26-degree lift) kept running and moved the blended camera by its share whenever it brushed a prop,
wall or slope; (2) the mouse turned only the third-person camera, so turning swung the view round a point off the hero
and the hero slid across the screen; (3) crossing half zoom snapped the heading (a sudden half turn). Now one camera:
pitch, distance, look point and field of view follow the zoom on one heading; collision runs on the real camera line and
fades out between 30% and 60% zoom (walls fade from 30%, as they did in the war-table view). `-oldcam` keeps the old rig.
Side effect: the war-table view keeps the heading you last turned to in third person (was: the battle's start heading).

Measured in the player (Cold Harrow, seed 1, autopilot, 60 s; `docs/shots/round21/coreb/cam_*.txt`). "Pops" = frames
where the hero jumps on screen by more than 12 px beyond the smooth motion (1080p):
| Zoom | Old: pops / >30 px / hero off-centre sd | New |
|---|---|---|
| 0.35, camera turned 40 deg, mouse moving left-right | 293 / 84 / **130 px** | 18 / 2 / **17 px** |
| 0.35, hero moving | 176 / 11 / 26 px | 14 / 2 / 19 px |
| 0.45 | 139 / 9 / 27 px | 46 / 1 / 18 px |
| 0.60 | 195 / 6 / 19 px | 4 / 0 / 20 px |
| 0 (third person) | 149 / 18 / 51 px | 79 / 1 / 20 px |
| 1 (war table, must not change) | 2 / 0 / 23 px | 5 / 3 / 21 px |
The autopilot's path differs run to run, so single numbers are noisy; the direction held in all three runs of the set. Clips (old left, new right, 10 s from 0:15):
`clip_camera_sweep_old_left_new_right.mp4` (zoom 0.35, turned, mouse moving), `clip_camera_z0_old_left_new_right.mp4`.

**What the camera collides with now** (`CameraRig.CamCast`): the wall boxes below, the terrain, walls and gates with their
own collider, and other visible geometry over 9 m. Not World's invisible blockers (`Blockers/B_South`, `B_Tree_7`,
`B_Stone_*` ...): they keep the hero in, they are not scenery, and the old camera snapped in on them (a big part of the
third-person jitter). Not set dressing up to 9 m: the occluders fade it, as before. Third person also got steadier
because the cast now starts at the hero's centre with a 0.3 m sphere.

**Cold Harrow's corner walls (fixed).** None of Cold Harrow's walls, battlements or gate pieces has a collider
(`docs/shots/round21/coldharrow_walls.txt`), so the camera never collided with them; and the cast started at the shoulder,
which in a corner is already inside a wall. Now `CameraOccluders.BuildCameraWalls` gives every wall-like piece without a
collider a camera-only box (layer 1, the hero and horde ignore it; only straight slabs, thin side at most 1.6 m, no cliffs
or ruins, whose boxes would be mostly air; 131 in Cold Harrow) and the cast starts at the hero's
centre. Editor check `GMR21.CornerShots` (`docs/shots/round21/corner_check.txt`, renders `corner_*_old_left_new_right.png`):
round 20 put the camera inside the north-east and north-west corner walls; round 21 keeps it in the field (2.0-2.4 m,
raised to 40 degrees); at the north gate it now looks out through the open arch (`corner_new_edge_N.png`; the old
camera snapped to 1.2 m on the gate's invisible blocker). In play (third person, 60 s): pops 256 -> 43, over 30 px 98 -> 0
(`corner_*_z0.txt`).

**"I can't move the camera when zoomed out completely. Is this as designed?"** Yes, as built in round 9 (owner: "high
camera default ... option to zoom in if they want to play 3rd person"). Fully zoomed out is the fixed war-table camera:
50 degrees down, 16 m away (22 m in a big crowd), always facing the same way; the mouse there aims the hero at the cursor
(the cursor is visible), so it cannot also turn the camera. Only the wheel changes it. The mouse turns the camera only
below half zoom, where the cursor is locked. Behaviour not changed; if wanted, options are: Q/E or a held middle mouse
button turning the war-table view, or turning it with the mouse when auto-aim is on (the cursor is not aiming then).

- **Follow-up (lead, after the clips):** the chest now comes `Battle.ChestDelay` = 1.0 s after the Warden falls (his death
  burst no longer covers the lid); level-up cards that would pop before the piece is taken are held (queued, not dropped:
  `LevelUpGate` waits on `cardHoldUntil`, cleared by `TakeChestPiece`, capped at about 4 s), then the free pick follows.
  Piece taken at about 3.0 s after the death, chest gone at about 4.75 s.
- **Clear spot (lead):** every chest (Warden, vault, and Core C's Reliquary through `Battle.LootChest`) stands at
  `Battle.ClearSpot(c)`: the nearest point within 4 m (rings of 0.5 m) that is walkable on the walk grid, has no collider
  and no prop over 0.6 m tall within 1.2 m, and has no prop's box on the camera's line to it; else the best-scoring spot.
  Logged as `[Battle] chest spot: ...`. Check (`chest_quiet3`, `vault2`, errors 0): Warden clear at 0.0 m, vault clear at
  0.0 m, the Reliquary found no fully clear spot and took the best one at 2.0 m; sheet `warden_chest_clearspot_sheet.png`.
- **Scale:** VFX added `scale` to `GMFxLoot.Loot` / `Open` (default: from the zoom). Core passes `Battle.ChestScale`
  (1.35 at zoom > 0.6, else 1) on all three chests.
- **(superseded) For VFX (size / brightness at high zoom):** proposed: an optional `float scale = 1f` on `GMFxLoot.Loot` and `Open`
  (chest, item and beam together). Core will pass `CameraRig.I.Zoom01 > 0.5f ? 1.35f : 1f` once it exists (one line in
  `Battle.LootChest` and the vault `Open`); the rim light is yours.
### Q / E turn the war-table camera (owner, 2026-11-21: "Yes, Q/E turns it")
- From half zoom up (where the mouse aims), Q turns the camera left round the hero and E right: held, 90 degrees a
  second, easing in and out over about 0.2 s; a tap turns at least 15 degrees. The heading stays when zooming in or out.
  Below half zoom nothing changes (the mouse turns the camera there).
- Only while the auto skills are on (`Abilities.On`, the game's default). The `-castskills` test keeps Q / E as skill
  keys, and then they do not turn the camera, so the two never conflict. Gamepad shoulder buttons do not turn it.
- Aiming stays right: the cursor's ground point and the move keys go through the camera as it is each frame.
- Code: `GameInput.CamTurn`, `CameraRig.QETurn`; test flag `-camturn` (a fixed Q / E pattern).
- **For UI:** if the HUD or the pause menu's controls list names keys, add "Q / E: turn the camera (zoomed out)".
  I did not find a key hint for the camera in Core.

- Seen (for VFX / lead): in the war-table view the chest is small and dark and the Warden's own death burst covers its
  first second; a normal level-up card can pop up mid-sequence (the sequence pauses with the game and resumes).

## Files (Core B, round 21)
- `Core/Scripts/Gear.cs`: `Resolve` (uid or item id), the Soldier's Sword rules (`EnsureStarter`, `IsStarter`,
  `StarterPiece`), Add over the Soldier's Sword, TakeOff / Salvage / Temper / ToStash rules, `GearView.starter`.
- `Core/Scripts/GearTable.cs`: `StarterId`, `Starter` (not in `Items`), `ItemDef.starter`.
- `Core/Contracts/GameContract.cs`: `GearView.starter` (additive).
- `Core/Scripts/Battle.cs` (chest part): `WardenChest`, `LootChest` (public, for Core C), `TakeChestPiece`, `ItemModel`,
  vault open / fade, `-wardenat`; `PickupTick` is now empty.
- `Core/Scripts/GM.cs` (marked lines): `ChestLooks` (rarity / Domain / model / vault light), the loot prewarm keys,
  `-endkind` test flag.
- `Core/Camera/CameraRig.cs`: `RigPose` (one camera), `-oldcam`, `CameraRig.Probe` (`-camzoom`, `-camyaw`, `-camsweep`,
  `-camlog`, `-camclip`). `Core/Camera/CameraOccluders.cs`: `BuildCameraWalls`, walls fade from 30% zoom.
- `Core/Editor/GMR21.cs`: `GearCheck`, `WallProbe`, `CornerShots`. `Core/Editor/GMCoreBuild.cs`: `PlayerR21bTest` / `Quick`.
- Tests: `docs/shots/round21/coreb/run_tests.sh`, `run_clips.sh`. No build into `Build/`.

## Build/ (lead's instruction, 2026-11-21)
`Build/` rebuilt **15:02** with `GMCoreBuild.Player` (Generate + build; `docs/coreb_r21_build_final.log`, 0 errors); no
Gravemarch.exe was running. It holds every lane's work as it stood at that moment. Q / E clip from the test player:
`docs/shots/round21/coreb/clip_qe_turn_r21.mp4` (zoomed out, fighting, the `-camturn` pattern), `qe_turn_sheet.png`.
