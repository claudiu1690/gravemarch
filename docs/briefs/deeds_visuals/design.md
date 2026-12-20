# Deeds and Setups: three visual directions (Fable, 2026-12-18)

Design only. No code, scene or asset was changed. Opus builds the nine mockups from this file.
Follows `deeds_setups_detail_2026-12-17.md` (section 3). Asset list: `assets.md`. Used-sprite list: `used_sprites.txt`.

Sprite names: **M:** = `SPR_DarkFantasyMenus_…`, **H:** = `SPR_DarkFantasy_…`, **HH:** = `SPR_HUD_DarkFantasy_…`,
**FX:** = `SPR_FX_DarkFantasy_…`, **I:** = `ICON_…_Clean`. Full paths are in `assets.md`. All positions are x, y, w, h in px
on a 1920 × 1080 screen.

## 1. References (searched 17 and 18 Dec 2026)

Limit: the search tool reads text, not screenshots. Layout facts marked **(memory)** are my recollection, not a source.
Before the build, Opus should open the three Interface In Game pages below in a browser and check them by eye.

| Game, screen | Source | What it does | What we take |
|---|---|---|---|
| Hades, Fated List | [fextralife](https://hades.wiki.fextralife.com/Quests), [gameranx](https://gameranx.com/features/id/498820/article/hades-2-complete-guide-to-the-fated-list-minor-prophecies/) | Each entry: title, requirement, reward as icon + amount. One scroll list **(memory)**. | The reward sits on the row. One sentence per Deed. |
| Hades, Mirror / Keepsakes | [interfaceingame](https://interfaceingame.com/games/hades/) (screens: mirror-of-night, keepsakes, pact-of-punishment) | Dark list on the left, one big detail on the right **(memory)**. | List + large detail panel (direction A). |
| Hades II, Arcana | [shacknews](https://www.shacknews.com/article/139815/hades-2-arcana-cards-list-how-to-unlock) | 25 cards in a grid; a locked card prints its cost on itself. | A setup is a card or banner, and a locked one says how to open it (B, C). |
| Vampire Survivors, Unlocks / Collection | [Unlocks](https://vampire.survivors.wiki/w/Unlocks), [Collection](https://vampire.survivors.wiki/w/Collection) | Every unlock gives a thing. Collection slots are coloured by kind even when unknown. | Every seal carries its Domain colour, lit or not. |
| Halls of Torment, quests | [steamah](https://steamah.com/halls-of-torment-comprehensive-guide-to-100-all-achievements/) | Quests in named sections, each with a reward field. | Sections with their own counts (our four tabs). |
| Brotato, character select | [wiki](https://brotato.wiki.spellsandguns.com/Characters) | A grid of picks; each locked one has one plain sentence. | One plain lock sentence per setup. |
| Death Must Die, Signs | [primagames](https://primagames.com/tips/all-death-must-die-achievements-and-how-to-unlock-them) | A per-hero feat opens a per-hero start option. | Same idea as ours; confirms the pairing of Deed and setup. |
| Diablo IV, Codex | [powerpyx](https://www.powerpyx.com/diablo-4-all-codex-of-power-aspect-locations/) | A "newly acquired" filter; a border colour for state. | "New" is a state on the entry, not only a popup. |
| Darkest Dungeon, goals | [wiki](https://darkestdungeon.wiki.gg/wiki/Activity_Log) | Standing goals sit beside this run's log. | The result block shows this march next to the next goal. |
| Toast placement | [IGDA GASIG](https://igda-gasig.org/?p=1419) | Avoid bottom middle and bottom corners; use the top. | Battle plate top right. Our top left holds the objective. |

Not found: any source on paged versus scrolling achievement lists. Slay the Spire, Inscryption, Blasphemous, Grim Dawn and
Path of Exile gave nothing I could verify, so they are not used.

## 2. The three directions

| | A. **The Iron Ledger** | B. **The Standards** | C. **The Tome** |
|---|---|---|---|
| Idea | The Your Build book, grown. A dense ledger of iron rows and sockets. | A hall of war banners. One cloth banner per Domain; the Domain's setup hangs at its foot. | An open book of dark vellum. Deeds are written lines; the right page is one big sealed Deed. |
| Deeds page | Tabs down the left. 15 skill rows. Detail panel right. | Tabs across the top. Five banner columns: No Domain, Frost, Hex, Blood, Bone. | Cloth bookmarks on top. Left page = 15 lines. Right page = seal, name scroll, reward. |
| Setup picker | List left, detail right (as in the design doc). | Five hanging banners side by side; locked ones tattered and chained. | Five gothic niches between two stone knights. |
| Why it looks good | Nothing new to learn. Tightest. Reads like the rest of the menus. | Colour does the sorting. The reason for a setup (finish a Path in that Domain) is on screen with no words. | The richest. One Deed is shown very large. Feels like a kept record. |
| New owned art | Torn strip rows, event-log plate, `Sigil_06` seal | `Greeble_Banner_02/05`, `Flag_01/05` cloth, chains, iron rail, diamond mounts | Torn pages, painted scroll, ring mounts, arch niches, statues, candles |
| Risk | The plainest of the three. | Path names are tight in a 264 px column. | Vellum is new to our menus; arches were disliked once, on tiny pictures. Here the picture fills the arch. |
| Draws on | Hades list + detail | Hades II cards, Vampire Survivors colour by kind | Darkest Dungeon record, Brotato select |

My pick: **B** for the Deeds page and the picker. It is the only one that shows why a setup opens.

## 3. Shared rules for all nine mockups

**Sample state (the same in every mockup).** Knight-Marshal. 23 of 90 done; the Sorcerer has none.
Tabs: PATHS 9 of 30 · LORDS 5 of 11 · DOMAINS 6 of 12 · FEATS 3 of 9. Numbers are samples.

| Skill (Domain) | Path 1 | Path 2 |
|---|---|---|
| Weapon Attack (none) | Marshal's Cleave **done** | Sundering Blow |
| Bulwark (none) | Second Ward **done** | Breaking Ward **done** |
| Rime Sweep (Frost) | Rime Wake **done** | Winter Edge **done, in focus** |
| Shatterblow (Frost) | Cold Snap **done** | Avalanche |
| Rime Stomp (Frost) | Deep Freeze | Frost Road **done** |
| Marking Thrust (Hex) | Deep Mark | Black Lane |
| Headsman's Leap (Hex) | Final Stroke | Long Leap |
| Dooming Blow (Hex) | Spreading Doom | Death Sentence |
| Grave Circle (Hex) | Grave Pulse | Planted Circle |
| Red Harvest (Blood) | Blood Tide | Flying Blades |
| Rending Flurry (Blood) | Deep Cuts | Reaping Flurry |
| War Cry (Blood) | Bloodlust | Commanding Roar |
| Crimson Aegis (Blood) | Seeping Shield | Blood Debt |
| Bonebreaker (Bone) | Scatter | Bone Spray **done** |
| Grave Quake (Bone) | Aftershock **done** | Bone Garden |

Setups: Oathsworn open · Rimebound open, last used, **in focus** · Headsman locked · Red Marshal locked ·
Gravebreaker **newly opened**. The PATHS tab has no locked rows by design (only Storm feats lock), so the locked row is
shown on the pieces sheet.

**Colours.** From `GMUITheme` (Original theme) and `lib.py`.

| Token | Hex | Token | Hex |
|---|---|---|---|
| Window fill | `#262b2e` (lib) | Parchment text | `#F1E3C2` |
| Plate fill | `#141a20` | Muted text | `#BDB7AA` |
| Row fill, odd / even | `#1b2026` / `#20262d` | Gold | `#F2C25A` |
| Recess (empty socket) | `#111316` | Bronze (captions) | `#B98C58` |
| Selected fill | `#4A3513` | Positive ("Done") | `#8FD6A6` |
| Vellum page (C) | `#25221e`, `#2a2621` | Scroll ink (C) | `#2a1d12` |

| Domain | Ink (`GMUITheme`) | Dark fill (lit seal, niche) | Cloth (B) | Icon |
|---|---|---|---|---|
| Frost | `#8FD7FF` | `#1d3340` | `#3d6d86` | `I:DarkFantasy_Status_Cold_01` |
| Hex | `#B18DF7` | `#2a2147` | `#54408a` | `I:DarkFantasy_Status_Cursed_01` |
| Blood | `#DA8DA3` | `#3d1a24` | `#7a2a3c` | `I:DarkFantasy_Status_Bleeding_01` |
| Bone | `#F2E6C4` | `#3b372b` | `#5e563f` | `I:DarkFantasy_Status_BrokenBones_01` |
| None / Lords / Feats | `#F2C25A` | `#3a2c12` | `#50545a` | `I:DarkFantasy_Status_Attack_02` |

**Type.** Titles: Pirata One, upper case. Everything else: LT Museum Bold. Sizes used: 24, 26, 28, 30 (Museum);
28 to 64 (Pirata). Nothing under 24. No text shrinks, wraps past its box or ends in "…". Width guide: Museum 24 ≈ 12.5 px
a letter; Pirata ≈ 0.42 × size a letter.

**Shared parts.**

| Part | Build | States |
|---|---|---|
| **Seal** (size s) | Mount + mount `_Background` tinted + mark `I:DarkFantasyMenus_Sigil_06` at 0.5 s + `M:FX_Gem_Sheen_01` at 30%. Mounts: A `H:Ring_Small_12_Variant_01` (lib `socket`), B `M:Frame_Diamond_04`, C `M:Frame_Ring_01`. | **Lit:** background = Domain dark fill, mark = Domain ink, `M:FX_Glow_01` in ink at 30%, 1.6 s. **Empty:** background `#111316`, no mark, mount at 55% brightness, a 6 px dot of Domain ink at 40% in the centre (colour by kind). **Locked:** as empty, with `I:DarkFantasyMenus_Menu_Lock_Closed_01` muted at 0.45 s. |
| Skill badge (size s) | lib `socket(cx, cy, s, icon, Domain ink)` | Locked setup: icon at 35%. |
| Window | lib `window()` (`M:Frame_Box_Large_04`) over lib `dim(.62)` | |
| Plate | lib `panel()` (`H:Frame_Box_Medium_05_Variant_01`, fill `#141a20`) | Focus: `GOLDF` frame, fill `#4A3513`, `M:FX_Glow_01` gold 42% |
| Button | lib `button()` (`M:Frame_Bar_Large_17`) | normal, focus, disabled. No key caps. |
| Header (Deeds pages) | Emblem `H:` `ICON_SM_Prop_Scroll_01_DarkFantasy` 72 px · "DEEDS" Pirata 52 · "23 of 90" Museum 30 gold · count bar `M:Frame_Bar_Small_01` 320 × 16, fill 26% gold · caption "SHOW DEEDS FOR" 24 bronze · three segments 232 × 52 (`M:Frame_Bar_Medium_07`, border 510/120/480/120): **Knight-Marshal** selected, Sorcerer, Both | Segment selected = focus look without the glow |
| Detail text (focus Winter Edge) | Name "WINTER EDGE" · tag "Frost · Rime Sweep" in Frost ink · caption "THE DEED" · "Finish Winter Edge on Rime Sweep." · muted: "The sweep sends a crescent of ice flying ahead through foes, hurting and Chilling them." · caption "OPENED" (gold) · badge + "Setup: Rimebound" (gold) + "You begin with Rime Sweep in hand." · "Done" in Positive | Not done: no "Done"; caption reads "OPENS". |
| Setup text (focus Rimebound) | "RIMEBOUND" · tag "Frost" · caption "YOU BEGIN WITH" · badge + "Rime Sweep" + "When a foe is close, you sweep low and Chill everything you hit." · gold: "Frost cards from the first battle." · caption "WHAT IT OPENS UP" · "A Frost build from card one, before any Frost land." · button "Begin the march" | Locked focus: no button; lock 40 px + "Finish any Hex Path with the Knight-Marshal." |

Backdrops: Deeds pages and pickers sit on `docs/ui_audit/sprite_sheets/after/uiaudit_final/hero_creation_1920x1080.png`
under `dim(.62)`. That capture is from 1 Dec; use a newer Hall capture if one exists.

## 4. Direction A: The Iron Ledger

### `deeds_a` (window 80, 60, 1760 × 960)

| Element | x, y, w, h | Sprites | Content |
|---|---|---|---|
| Header | emblem centre 152, 116 · title 200, 84, 220, 64 · count 430, 84, 200, 64 · bar 640, 108, 320, 16 · caption 1084, 66, 400, 28 · segments at y 98, x 1084 / 1324 / 1564 | shared | shared |
| Rule | 116, 160, 1688 | `M:Line_Horizontal_02` bronze | |
| Tabs × 4 | 116, 184 / 280 / 376 / 472, 280 × 84 | Plate | Icon 40 at x+44 · label Pirata 32 at x+78, w 110 · count Museum 24, right-aligned, x+170, w 96. PATHS (`I:DarkFantasy_Status_DamageUp_04`) selected, LORDS (`M:Icon_Helmet_01`), DOMAINS (`I:DarkFantasyMenus_Sigil_02`), FEATS (`I:DarkFantasyMenus_Menu_Trophy_01`) |
| Next setup | 116, 580, 280 × 300 | Plate | Caption "NEXT SETUP" at 136, 596 · badge 64 at 168, 668 (Hex, `Status_Cursed_01`) · "Headsman" Pirata 36 at 212, 644, 170, 48 · "Finish any Hex Path with the Knight-Marshal." 24 at 136, 716, 244, 96 (three rows of text) |
| Back | 116, 936, 280 × 52 | Button | "Back" |
| Column captions | 488, 184 and 760, 184, h 28 | | "SKILL" · "ITS TWO PATHS", 24 bronze |
| Rows × 15 | x 420, w 880, h 42, first y 218, step 47 | `HH:Bar_Parchment_01` 9-sliced (border 300/20/80/40, scale 0.5), tinted odd / even | Order as the sample table. Domain pip `M:Sigil_Diamond_Medium_01` 14 px in Domain ink at x 432 · badge 38 at 470 · skill name 26 at 500, w 250 · seal 34 at 780, Path name 24 at 804, w 230 · seal 34 at 1050, Path name 24 at 1074, w 222. Done name = parchment; not done = muted |
| Focus cell | 1026, row y − 3, 270 × 48 on the Rime Sweep row (y 312) | `M:Frame_Bar_Large_17` with `GOLDF` + glow | |
| Detail | 1324, 184, 480 × 746 | Plate, `Variant_02` frame | `FX:Sigil_Ring_Large_02` 220 px, Frost 25%, centre 1564, 300 · seal 150 same centre · name Pirata 46 at 1344, 388, 440, 56 centred · tag 24 at y 446 · rule 1354, 490, 420 · "THE DEED" at 1354, 506 · sentence 26 at 1354, 538, 420, 68 · muted 24 at 1354, 612, 420, 96 · "OPENED" at 1354, 722 · badge 56 at 1386, 790 · "Setup: Rimebound" 28 at 1424, 754, 360, 36 · 24 at 1424, 792, 360, 64 · "Done" 28 at 1354, 878 |

### `setup_a` (window 260, 130, 1400 × 820)

| Element | x, y, w, h | Sprites | Content |
|---|---|---|---|
| Title plate | 296, 154, 520 × 64 | lib `titleplate` | "CHOOSE YOUR SETUP" Pirata 44 |
| Hero | 1224, 154, 400, 64, right | | "Knight-Marshal" 28 muted |
| Caption | 300, 248, 440 | lib `caption` | "SETUPS" |
| List plates × 5 | x 300, w 440, h 96, y 284 / 390 / 496 / 602 / 708 | Plate | Badge 68 at x+56 · name Pirata 36 at x+100, y+8, 240, 46 · what you hold, 24 muted, at x+100, y+52 · state 24 at x+290, y+52, 134, right. Rows: Oathsworn / "Weapon Attack only" · **Rimebound** / "Rime Sweep" / "Last used" (focus) · Headsman / "Marking Thrust" / lock 36 at x+404 · Red Marshal / "Rending Flurry" / lock · Gravebreaker / "Bonebreaker" / "New" gold + `M:FX_Glow_Dot_01` gold 20 px + glow at 30% |
| Detail | 772, 248, 852 × 566 | Plate | "RIMEBOUND" Pirata 64 at 808, 264 · tag at 1440, 280 · "YOU BEGIN WITH" at 808, 356, 780 · badge 120 at 880, 462 · "Rime Sweep" Pirata 40 at 960, 396 · sentence 26 at 960, 450, 620, 72 · Domain icon 40 at 880, 566 + gold 26 at 960, 544 · "WHAT IT OPENS UP" at 808, 620 · 26 at 808, 654, 780, 40 · button 1232, 728, 360 × 64, focus |
| Back | 300, 846, 220 × 52 | Button | "Back" |

## 5. Direction B: The Standards

### `deeds_b` (window 40, 50, 1840 × 980)

| Element | x, y, w, h | Sprites | Content |
|---|---|---|---|
| Header | emblem 112, 110 · title 160, 78 · count 390, 78 · bar 600, 102, 300, 16 · caption 1124, 60 · segments y 92, x 1124 / 1364 / 1604 | shared | shared |
| Tabs × 4 | y 158, h 52, w 300, x 76 / 384 / 692 / 1000 | `M:Frame_Bar_Medium_11` + `_Background` (border 540/0/440/0) | Label Pirata 30 + count 24 on one row. PATHS selected (gold) |
| Rail | 76, 222, 1360 × 18 | `H:Greeble_Stonework_01` | |
| Columns × 5 | x 76 / 350 / 624 / 898 / 1172, w 264 | | No Domain · Frost · Hex · Blood · Bone |
| Banner head | column x, 232, 264 × 180 | `H:Greeble_Banner_02` drawn whole, tinted with the Domain cloth colour × leather grain | Domain icon 48 in ink at y 268 · name Pirata 34 at y 292 ("NO DOMAIN", "FROST", …) · count 24 at y 330 ("3 of 4", "4 of 6", "0 of 8", "0 of 8", "2 of 4") |
| Skill block | column x, w 264, h 104, first y 424, step 110 | `HH:Box_Medium_Parchment_01` 9-sliced (100 all round, scale 0.2), tinted `#1b2026` | Badge 36 at x+26, y+22 · skill name 24 at x+52, y+4, 206, 36 · seal 30 at x+28, y+56 and y+86 · Path names 24 at x+50, y+40 and y+70, w 208 |
| Setup card | column x, from 12 px under the last block to y 934 | Plate, `H:Frame_Box_Medium_23_Variant_01` frame | **Hex, Blood (66 high, y 868):** lock 34 + name Pirata 30 + "Locked" 24. **Frost (174 high, y 760):** caption "SETUP" · badge 56 · "Rimebound" Pirata 34 · "Open" in Positive · "Begins with Rime Sweep" 24. **Bone, No Domain (284 high, y 650):** the same + a sentence 24: Gravebreaker "New" gold with glow, "Begins with Bonebreaker", "3 Bone points: Brittle Bones from the first blow."; Oathsworn "Open", "Weapon Attack only", "All six skill slots are your choice." |
| Focus cell | around Winter Edge in the Frost column | `M:Frame_Bar_Large_17` `GOLDF` + glow, 256 × 36 | |
| Detail | 1456, 222, 388 × 712 | Plate | Seal 130 (diamond) centre 1650, 318 with ring FX · name Pirata 44 at 1476, 396, 348 · tag y 450 · rule y 490 · "THE DEED" 504 · sentence 24 at 1476, 536, 348, 64 · muted 24 at 1476, 606, 348, 120 · "OPENED" 740 · badge 48 at 1500, 800 · "Setup: Rimebound" 26 at 1532, 772 · 24 at 1532, 806, 292, 64 · "Done" 28 at 1476, 886 |
| Back | 76, 946, 220 × 48 | Button | "Back" |

If "Marshal's Cleave" or "Headsman's Leap" does not fit at 24, widen the columns to 272 and narrow the detail to 348.
Do not shrink the type.

### `setup_b` (window 140, 90, 1640 × 900)

| Element | x, y, w, h | Sprites | Content |
|---|---|---|---|
| Title | 176, 116, 1568, 64, centred | | "CHOOSE YOUR SETUP" Pirata 52 · "Knight-Marshal" 26 muted at y 176 · caption "SETUPS" at 176, 214 |
| Rail | 176, 246, 1568 × 18 | `H:Greeble_Stonework_01` | |
| Banners × 5 | y 256, 250 × 440, x 275 / 555 / 835 / 1115 / 1395 | Open: `M:Flag_01` tinted with the Domain cloth colour × leather. Locked: `M:Flag_05` tinted `#2b2e33` | Badge 120 at y 360 · name Pirata 40 at y 440 · skill name 24 at y 492 · state 24 at y 530 |
| Focus (Rimebound) | 545, 256, 270 × 470 | + `M:FX_Glow_01` gold 45% behind, `GOLDF` on the badge ring | "Last used" |
| Locked (Headsman, Red Marshal) | | `M:Greeble_Chain_01_Left` and `_Right`, 180 wide each, crossing at y 330 to 430 | Skill icon at 35% · lock 72 over it · name muted · "Locked" |
| New (Gravebreaker) | | `FX:Beams_01` 300 px gold 35% + glow | `I:DarkFantasyMenus_Menu_Lock_Open_01` 30 + "New" gold |
| Detail strip | 176, 742, 1568 × 206 | Plate | **Left:** "RIMEBOUND" Pirata 52 at 204, 752 · tag at 204, 816 · opens-up sentence 24 at 204, 852, 370, 90. **Divider:** `M:Bar_Vertical_01` at x 590, y 760 to 930. **Middle:** "YOU BEGIN WITH" at 620, 756 · badge 84 at 668, 846 · "Rime Sweep" Pirata 36 at 724, 790 · sentence 24 at 724, 834, 590, 64 · gold 24 at 724, 898. **Right:** button 1364, 790, 352 × 64 focus · "Back" 1364, 872, 200 × 48 |

## 6. Direction C: The Tome

### `deeds_c` (window 80, 60, 1760 × 960)

| Element | x, y, w, h | Sprites | Content |
|---|---|---|---|
| Header | as `deeds_a` | shared | shared |
| Bookmarks × 4 | y 150, 210 × 84 (selected 210 × 96), x 136 / 356 / 576 / 796 | `H:Greeble_Banner_02` drawn whole; selected `#6b4a1c`, others `#2a3038`, × leather | Label Pirata 28 + count 24 in the top 56 px |
| Left page | 116, 216, 904 × 714 | `HH:Box_Medium_Parchment_01` 9-sliced, tint `#25221e` × leather; `HH:Vignette_Box_Large_01` black 35% on top | |
| Spine | 1016, 216, 24 × 714 | `M:Bar_Vertical_01` (border 0/250/0/250) | |
| Right page | 1040, 216, 764 × 714 | as left, tint `#2a2621` | |
| Lines × 15 | first y 240, h 40, step 44 | No row plate. `M:Line_Horizontal_02` bronze at 30% after lines 2, 5, 9 and 13 | Domain icon 24 at x 140 · badge 36 at 184 · skill name 26 at 212, w 250 · seal 34 (round) at 492, name 24 at 516, w 230 · seal at 762, name at 786, w 224 |
| Focus cell | 744, y − 2, 270 × 44 | `HH:Bar_Parchment_01` tinted `#4A3513` + gold glow | |
| Big seal | centre 1422, 372 | `M:FX_Glow_04` Frost 30%, 420 px · `FX:Sigil_Ring_Large_04` 320 px Frost 22% · `M:Frame_Ring_01` 230 px + `_Background` Frost dark fill · mark 120 px | |
| Name scroll | 1182, 484, 480 × 84 | `M:Bar_Scroll_01` (painted, border 524/0/490/0) | "WINTER EDGE" Pirata 44, ink `#2a1d12`, no shadow |
| Page text | centred on 1422 | | Tag 24 at y 578 · Deed sentence **30** at 1090, 622, 664, 44 · muted 24 at 1110, 670, 624, 64 · rule 1150, 746, 544 gold · badge 60 at 1122, 836 · "Setup: Rimebound" Pirata 36 gold at 1164, 800 · 24 at 1164, 846, 490, 64: "You begin with Rime Sweep in hand. Frost cards from the first battle." · "Done" 28 at 1650, 236 |
| Candles | 1690, 790, 100 × 126 | `M:Greeble_Candles_01` | |
| Back | 116, 940, 220 × 48 | Button | "Back" |

### `setup_c` (window 140, 90, 1640 × 900)

| Element | x, y, w, h | Sprites | Content |
|---|---|---|---|
| Title | as `setup_b` | | |
| Statues | 180, 318, 90 × 302 and 1650, 318, 90 × 302 | `H:Greeble_Statue_04_Left`, `_Right` at 80% brightness | |
| Niches × 5 | bottoms at y 620. 240 × 287 at x 282 / 870 / 1134 / 1398; focus 300 × 358 at x 546 | `H:Frame_Arch_Large_01` drawn whole + `_Background` tinted with the Domain dark fill (locked `#15171a`) | Skill icon in Domain ink at **half the niche width** (120, focus 150), straight on the fill, no socket. Name in the frame's own name plate: Pirata 30 (focus 38) |
| State | y 628, h 32, under each niche | | "Last used" · "Locked" · "New" gold |
| Locked | | Chains as in B; lock 56 at the lower right of the icon | Icon at 35% |
| New | | `FX:Beams_01` + glow | |
| Detail | 176, 690, 1568 × 258 | `HH:Box_Medium_Parchment_01` tint `#25221e` × leather | **Left:** "RIMEBOUND" Pirata 56 at 210, 704 · tag 210, 776 · opens-up 24 at 210, 814, 380, 90. **Middle:** caption 630, 708 · badge 96 at 684, 812 · "Rime Sweep" Pirata 38 at 748, 748 · sentence 24 at 748, 798, 580, 64 · gold 24 at 748, 866. **Right:** button 1364, 760, 352 × 64 · "Back" 1364, 846, 200 × 48 |

The arch opening is about 9% to 91% across and 6% to 64% down; its name plate is about 71% to 95% down. Measure the
`_Background` alpha before placing.

## 7. Small pieces: `pieces_a`, `pieces_b`, `pieces_c`

One sheet of 3840 × 2160: four true-size 1920 × 1080 quarters. Sample: the battle where Aftershock is finished.

**Quarter 1, battle plate.** Backdrop `…/uiaudit_final/battle_march_1920x1080.png` (or a newer clean battle capture), not
dimmed. Plate box 1456, 36, 440 × 84. It is larger than the 380 × 64 in the design doc because no text may be under 24.
Seal 60 lit in Bone ink · "DEED DONE" Museum 24 gold, 2 px letter spacing, at +84, +6 · "Aftershock" Pirata 34 at +84, +38.
Slides in from the right 0.25 s, holds 3 s, fades 0.4 s.

| | Backing |
|---|---|
| A | `HH:Background_EventLog_01` 9-sliced (180/0/260/0), tint `#141a20` at 92% × leather; `M:Line_Horizontal_02` gold under it |
| B | `H:Greeble_Banner_05` (80/0/720/0) 460 × 84 from x 1460 to the screen edge, tint Bone cloth `#5e563f` × leather |
| C | `M:Bar_Scroll_01` 1440, 32, 470 × 92; text in ink `#2a1d12`, no shadow; round seal 64 over the left curl |

**Quarter 2, reward page "DEEDS DONE".** Backdrop `docs/briefs/ui_redesign/map_a.png` (the old clean map capture
`Logs/fields_map/demon_fields_full.png` is gone; use a newer march-map capture if one exists) + `dim(.45)`; window 150, 130,
1620 × 808 (the spoils window).

| Element | x, y, w, h | Content |
|---|---|---|
| Title plate | 194, 164, 520 × 68 | Seal mark + "DEEDS DONE" Pirata 42 · beside it "Marrowgate · Battle 6 of 14" 24 muted |
| Rows (1 to 3: 750 × 176, step 190; 4 to 6: 750 × 92, step 100) | from 194, 268 | Seal 110 (compact 68) · sentence 26 · under it 24: "Setup: Gravebreaker" gold, or "Seal" muted. Sample: "Finish Aftershock on Grave Quake." · "Earn Brittle Bones." · "Defeat Vael Marrowcrown." |
| New setup half | 976, 268, 750 × 560 | "NEW SETUP" 26 gold · "GRAVEBREAKER" · Bonebreaker icon in Bone ink, glow + `FX:Beams_01` · "You begin with Bonebreaker in hand. 3 Bone points: Brittle Bones from the first blow." 26 · "Choose it when you start a march." 24 muted |
| Continue | 1396, 846, 330 × 56 | Button, focus |

New setup half per direction. **A:** plate; title bar `M:Frame_Bar_Large_16`; badge 180 at 1351, 400; name Pirata 64 centred
at y 500; sentence at 1056, 584, 590, 104; last sentence at y 700. **B:** `M:Flag_01` in Bone cloth, 300 × 540 at 1001, 276,
badge 150 on it; text column x 1326, w 380: caption y 300, name Pirata 56 at y 340, sentence at y 440, last at y 640.
**C:** niche 330 × 394 at 1001, 300 with the icon at 165 px; the same text column.

**Quarter 3, result block "DEEDS THIS MARCH".** Sits inside the real result window (take its header from
`GMResultScreen`). Block 1280 × 380 at 320, 360.

| Element | Block-relative | Content |
|---|---|---|
| Caption | 0, 0, 1280 | "DEEDS THIS MARCH" gold |
| Rows, two columns | x 0 and 648, w 632, h 64, y 40 / 112 / 184 | Seal 48 at +32 · sentence 24 at +68, w 556. Sample: "Finish Aftershock on Grave Quake." · "Finish Bone Spray on Bonebreaker." · "Finish Frost Road on Rime Stomp." · "Earn Brittle Bones." · "Defeat Vael Marrowcrown." · "Defeat Hrimgar the Pale Warden." |
| New setups | 0, 268 | Caption "NEW SETUPS" · badge 56 · "Gravebreaker" Pirata 36 · "Begins with Bonebreaker" 24 |
| Next setup | 648, 268 | Caption "NEXT SETUP" · badge 56 (Hex, icon at 35%, lock) · "Headsman" Pirata 36 · "Finish any Hex Path." 24 |

Dress: A torn-strip rows; B the two setup entries are `H:Greeble_Banner_05` pennants 300 × 72 in their cloth colour;
C one vellum sheet under the whole block and round seals.

**Quarter 4, states.** (1) Three rows in the direction's row style, 880 wide: **Done** "Defeat the Pale Regent as the
Knight-Marshal." + "Done"; **Not done** "Defeat 5 Lords as the Knight-Marshal." + "Look: Dark Knight"; **Locked**
"Defeat the Pale Regent in the Storm." muted + "Defeat the Pale Regent to open the Storm." over `H:Greeble_Pattern_01_Left`
at 12%. (2) The seal at 34, 60 and 150 px: four Domains, gold, empty, locked. (3) The title button "DEEDS" with its lit pip
(`M:FX_Glow_Dot_01` gold 18 px + `M:Sigil_Diamond_Medium_01`). (4) The battle plate at double size.

## 8. How Opus builds it

1. Copy `ui_redesign/_build/lib.py` and `render.sh` to `deeds_visuals/_build/`. Set `OUT` and `D` to `deeds_visuals`.
   Give `render.sh` an optional size (3840, 2160 for the pieces; `page()` then needs a width and height argument).
2. Reuse as they are: `window`, `panel`, `plate`, `titleplate`, `button`, `caption`, `rule`, `socket`, `icon`, `img`, `nine`,
   `text`, `dim`, `crop`, `INK`, `DICON`, `GOLDF`, `DIMF`. `border()` already reads the `.meta`. Pass the full `SPR_…` name
   when a Menus and a HUD sprite share a short name (`Frame_Diamond_04`, `Frame_Box_Large_…`).
3. Add four helpers: `seal(cx, cy, s, domain, state, mount)`, `cloth(name, x, y, w, h, colour)` (tinted mask × leather),
   `sheet(x, y, w, h, tint)` (torn page), `rows(direction)` with the sample table above as one data list.
4. Scripts: `deeds.py`, `setup.py`, `pieces.py`, each taking `a`, `b` or `c`. Output: `deeds_a.html/png`,
   `deeds_b`, `deeds_c`, `setup_a`, `setup_b`, `setup_c`, `pieces_a`, `pieces_b`, `pieces_c`, and `_build/used.txt`.
5. Before showing anything, open every PNG at full size and check: no text outside its box or over another; nothing
   under 24 px; no flat fill (every surface is a tinted pack mask × `GM_CardLeather`); no key caps; none of the words
   "pays", "Fork", "line"; no rank numbers; seals read at 30 px. A debug flag that outlines every text box helps.
6. Painted sprites (`Bar_Scroll_01`, `Candles_01`, statues, the scroll emblem) are drawn as they are, never tinted.
   Everything else is tint-ready, so the build needs no new shader.

## 9. Questions for the owner

1. Which direction, or a mix (for example B's Deeds page with A's picker)?
2. C puts cream scroll and vellum in our dark menus. Keep, or dark only?
3. The seal mark is the dripping ring (`Sigil_06`). Lord Sigils use `Sigil_01` to `04`. Fine, or a different mark?
4. Blood cloth in B is a deep wine `#7a2a3c`, not the rose Domain ink. OK?
