# Core B state, round 27

Brief: `docs/briefs/r27_round3.md` (Core B) and spec `r27_round3_spec.md` section 5.

## 1. The three main-menu renders (sent to the lead)
- **Files:** `docs/shots/round27/coreb/menu/` holds 1920 x 1080 stills, each with UI's button overlay (`*_with_menu.png`)
  and without it (`*.png`).
- **How they're made:** editor renders of scratch copies, never saved, from owned art only. Script:
  `Core/Editor/GMR27Menu.cs` (`All`, or `Gate` / `Table` / `Terrace` / `Composite`).
- **A, the gate at Gallowgate:** a scratch scene with the title scene's sky and post-processing.
  - The hero, in the player's own gear from the saves (read only), seen from behind: camera 4.5 m back, 0.8 m left,
    1.1 m up, tilted up 4 degrees, FOV 38.
  - Fire bowls on both sides of the road; two gibbets; the road falling away past the brow; dark hills; the river.
  - The Pale Keep on the horizon left of centre, with a grave-green light at its top.
- **B, the war table:** the conquest map shrunk to a 4 m table in a dark Dungeon Realms hall.
  - Six small candles on the table's side edges; a cold spot from the window onto the Keep.
  - A gauntlet (the Sidekick knight hand) and a drawn sword on the near right.
  - Camera 0.35 m above the table at the Gallowgate end, FOV 30, depth of field focused on the river.
- **C, Keep Terrace:** the built terrace.
  - A steel longsword planted left of centre, with green-lit graves round it and fire bowls on both sides (the right one
    set back, so the title sits on dark sky).
  - The moon low over the far parapet; a skeleton rising from a grave in the left foreground, in the game's own rise
    clip.
  - Camera 0.5 m high, 3 m from the sword, FOV 45.
- **Not done:** the 5 s clips (stills only). A transparent light beam rendered as an opaque plank in this pipeline, so
  the window shaft in B is the cold spot light alone.

## 2. The Regent's crown
None of the five owned crown props fits the Colossus at 1.6 size: Dark Fortress Crown 01/02/03, the Dark Fantasy witch
crown, the Dungeon Realms undead-knight crown. On the head bone they float beside or behind the head, 0.45-1.03 m off
its centre (`docs/shots/round27/coreb/crown/crown_check.txt`, `crown_sheet.png`). No crown was made.
**Lead's call: no crown**; the horned helm already reads as a ruler's.

## 3. The boss terrace camera (Battle_PaleKeep)
- **Result:** 360-degree check (`-camspin`: a full turn every 8 s at zoom 0, 0.25, 0.5, 0.75 and 1), autopilot fighting
  55 s, in Core C's `Builds/Player_r27_corec`. **0 of 800 checks had a visible piece between camera and hero.** The
  occluders faded one shadow proxy (38 checks), as designed. No camera change needed.
- **Files:** `docs/shots/round27/coreb/spin_palekeep.txt`, clip frames in `spin_palekeep/clip/`.
- **Limit:** the hero went where the autopilot took him; Core C's fixed-spot sweep covers the edges.

## Notes
- For a few minutes `GMR27Menu.cs` did not compile (a rename in progress) and blocked Core A's and UI's builds; fixed,
  and all later edits were whole and compiled.
