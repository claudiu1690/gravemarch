# UI state, round 28: three main-menu designs (mock-ups)

Brief: docs/briefs/r28_menu_designs.md (Fable's designs 1 to 3 and the render briefs).
Lead: the menu itself is the point. No part of today's oak box, crest rail or centre-right title remains in any still: all controls, titles and plates are new.

## The stills (1920 x 1080), docs/shots/round28/menu/
| File | Design | Hover shown |
|---|---|---|
| menu_1_muster.png | 1, The Muster: Continue card, two oak planks, Credits · Quit links, the hero, the Armoury plate | New Game (bright gold, slid 12 px right, gold cap and frame) |
| menu_1_muster_nosave.png | 1 without a save: the "NEW GAME / Begin at Gallowgate." card; the New Game plank and the Armoury plate hidden | none |
| menu_2_wartable.png | 2, The War Table: cloth title on the far rim, the land as Continue with a parchment tag and cord to the front-line banner, five brass plaques on the near rim | Armoury (shining plaque, its candle flared, an iron marker beside it) |
| menu_3_headstone.png | 3, The Headstone: carved title, gold rule with a crest, the stone band, the centred list | Continue (bright gold, a blade mark each side) |
| menu_sheet.png | all four side by side (also the half-size check) | |
| check_blurred.png | 1, 2 and 3 blurred, to check they still differ | |

## Real data
Read only, from the game's own save (`%LOCALAPPDATA%Low/Gravemarch/Gravemarch/gravemarch_save.json` and `gravemarch_gear.json`):
- **Land:** Harrowmark (the only land in the game so far).
- **Sky:** Night. The only tier there is; it is not stored in the save.
- **Provinces:** 5 of 20 held (Gallowgate, Cold Harrow, Redwater Ford, Graven Hollow, Hollowfane).
- **Level:** 13.
- **Sigil:** Bone Storm (carried "bone"; the brief's example "Winter's Breath" was not used).
- **Hero:** worn gear is the Executioner's Greatsword (Rare), Leech Knight's Cuirass, Crown of the Pale Warden, Frostbitten Grips (Ancient), Hexwalkers, Black Verdict Signet.
  - The Armoury plate shows the first four in their rarity frames, using the game's own item renders.
  - The hero is the save's body in the save's gear (Core B's Hero helper, unchanged).
- **War table:** the banners stand on the five held provinces. The tag's cord runs to Hollowfane, the held province nearest the Keep.

## Scenes and cameras
Core B's round-27 builders are reused unchanged (Core/Editor/GMR27Menu.cs: Gate, Table, Terrace). My script then changes the camera and lights in the same session. Core B's round-27 output files are backed up and put back untouched.

1. **Gate:**
   - The hero is turned to face us, three-quarter left, at screen x 1380 with his feet at about y 960.
   - Camera 1.4 m high, 5 m in front of him, FOV 35.
   - Warm fire on his right side, a cold moon rim. The Keep is on the horizon at x 880.
2. **War table:**
   - Camera tilted down 50°, FOV 40, 1.36 m above the table, the land inside x 360 to 1560.
   - The round-27 sword and gauntlet are removed (the plaques take the near rim).
   - Depth of field is off so the land reads. Core B's candle lights are softened, because their pools bloomed into blobs.
   - The candle flames are scaled to table size.
3. **Terrace:**
   - Camera 0.6 m high (by the brief) on the centre line facing the moon, FOV 45. The sword's hilt is at (960, 930).
   - The moon is moved to top centre behind the title.

## Checks
- **Readable at half size:** menu_sheet.png is every still at half size. All words read; the smallest are the war-table plaques and tag, and the headstone's save line.
- **Nothing grey:** low-saturation mid-tone pixels are 0.7 to 2.3% of each still. Plates are dark oak, iron or brass, with grain; text is parchment or gold.
- **Different menus when blurred:** check_blurred.png shows three layouts: a left card and column with the hero right; the centre land with a row of plaques at the bottom; a centred title over a centred list.

## Notes
- **New Game confirm (design 1), text only, not rendered:** "Start a new game? Your current campaign will be replaced." with "Start" and "Back".
- **Assets:** Synty Interface Dark Fantasy Menus/HUD pieces (frames, arrows, glows, gradients, icons), the game's fonts (Pirata One title, LT Museum labels) and the game's own card grain texture. Colours are the brief's palette. No red or magenta on any control.
- **Sky chip icon:** a star (Synty map star), because the kit has no moon icon.
- **Design 1 blade marks and design 2 marker:** made from Synty's small arrow sprite (no blade sprite in the kit).
- **Not done (mock-ups only, as the brief allows):** motion, working buttons, the walk-through and no-cut transitions.
- **The hero is Core B's baked idle pose.** He holds the greatsword low in the right hand; the pose was not changed.

## Files (UI)
- **New:**
  - Editor/GMR28Menu.cs (scenes, cameras, compositing, sheet)
  - Editor/GMUIBuilderR28.cs (the three menus)
- **Changed:** Editor/GMMenuOverlay.cs (Render made internal for reuse).
- **Run:** `Tools/RunUnity.ps1 -Method GMR28Menu.All` (or Muster / WarTable / Headstone / Sheet).
