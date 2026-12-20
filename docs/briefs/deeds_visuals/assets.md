# Deeds and Setups: owned UI art, used and unused (Fable, 2026-12-18)

Design only. Nothing was changed in the project.

## What we own

| Pack | Folder | PNGs |
|---|---|---|
| Synty INTERFACE Dark Fantasy Menus | `Assets/Synty/InterfaceDarkFantasyMenus/Sprites` (short: **M**) | 676 |
| Synty INTERFACE Dark Fantasy HUD | `Assets/Synty/InterfaceDarkFantasyHUD/Sprites` (short: **H**) | 1,671 |
| Synty INTERFACE Core (key caps, social) | `Assets/Synty/InterfaceCore/Sprites` | 662 |
| Our own UI art | `Assets/Gravemarch/UI/Art` (card leather, grain, wear, rim, logo) | 18 |
| Fonts | `M/../Fonts/LT Museum/LTMuseum-Bold.ttf` (body), `H/../Fonts/Pirata One/PirataOne-Regular.ttf` (titles) | |

No other UI or icon pack is in the project. Hovl Studio and AllIn1 are effects and shaders. `UI/Resources/GearIcons`
are the old AI gear icons (items were cut on 30 Nov).

Contact sheets of every sprite already exist: `docs/ui_audit/sprite_sheets/*.png` with `index.tsv`.

## How "used" was measured

Every sprite's GUID was searched in all scenes, prefabs, `.asset` and `.mat` files under `Assets/Gravemarch`,
`Assets/Resources` and `Assets/Settings`, and every `SPR_` / `ICON_` name was searched in the C# code.
**297 of 3,009 sprites are referenced.** The full list is `used_sprites.txt` in this folder.
Limit: a sprite that sits in an art asset but is no longer drawn still counts as used. So "unused" below is safe;
"used" may overstate.

## Used today (so the new screens stay in the family)

| Family | Sprites | Where |
|---|---|---|
| Window | `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Box_Large_04` + `_Background` (also 01, 03, 05 to 10, 13, 14) | Every menu window |
| Plates | `H/DarkFantasy/SPR_DarkFantasy_Frame_Box_Medium_05_Variant_01..03`, `Frame_Box_Medium_23_Variant_01` + `_Background`, `M/.../Frame_Box_Medium_02` | Rows, tiles, title plates |
| Buttons | `M/.../Frame_Bar_Large_17` + `_Background` (also 05, 14; `Frame_Bar_Medium_06, 10, 12`) | All buttons |
| Sockets | `H/.../Ring_Small_12_Variant_01..03` + `_Background`, `Frame_Diamond_01/04/05`, `M/.../Frame_Diamond_02`, `Frame_Pentagon_01`, `Frame_Ring_03/07` | Rune sockets, map nodes, skill badges |
| Cloth | `M/.../Flag_01..06`, `H/.../Greeble_Banner_01`, `_03` | Domain banner, title |
| Crests | `M/.../Shield_01`, `_02`, `H/.../Greeble_Swords_Crossed_01`, `Greeble_Shield_01/04`, `Greeble_Skull_04/08`, `M/.../Greeble_DemonSkull_09/17` | Header crests |
| Trim | `H/.../Greeble_Tracery_04/05/09/13/15`, `M/.../Greeble_Curlicue_05/09/10/21/22`, `Frame_Bracket_01/02`, `M/General/Line_Horizontal_01/02`, `Sigil_Diamond_Medium_01..03` | Corners, rules, pips |
| Glow | `M/FX/FX_Glow_01`, `FX_Glow_Dot_01`, `FX_Gem_Sheen_01`, `H/HUD/SPR_FX_DarkFantasy_Sigil_Ring_Large_01/05` | Focus, gems |
| Parchment | `M/General/Box_Large_Parchment_01`, `Box_Small_Parchment_02_Variant_01`, `H/HUD/Box_Small_Parchment_01` | Small backings |
| Icons | 104 icons: Domain icons `Status_Cold_01`, `Status_Cursed_01`, `Status_Bleeding_01`, `Status_BrokenBones_01`; skill icons (see below); `Menu_Lock_Closed_01`, `Menu_Trophy_01`, `Map_Flag_01`, `Map_Skull_01`, `Icon_Helmet_01`, `Sigil_01..04` | Everywhere |

Skill icons (code: `BuildData.cs` icon key, `GMCoreBuild.cs` line 1688; all in `H/Icons_Status`, `H/Icons_Elements`):
Weapon Attack `Status_Attack_02`, Bulwark `Status_FortifiedDefense_01`, Rime Sweep and Rime Stomp `Status_Cold_01`,
Shatterblow `Element_Ice_01`, Marking Thrust and Dooming Blow `Status_Cursed_01`, Headsman's Leap and Grave Circle
`Status_Cursed_03`, Red Harvest and Rending Flurry `Status_Bleeding_01`, War Cry and Crimson Aegis `Status_Vampiric_01`,
Bonebreaker `Status_BrokenBones_01`, Grave Quake `Status_Dead_01`. The game draws the `_Stroke` file; mockups tint `_Clean`.

## Strong unused sprites (I opened each one)

Size = file size; "box" = the opaque part; border = the 9-slice border in the `.meta` as left / bottom / right / top.
"No border" sprites are drawn whole, never stretched.

### Seals and their mounts

| Sprite | Size, box, border | Looks like | Use |
|---|---|---|---|
| `M/Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sigil_06_Clean.png` | 256, box 132×220 | A ring that drips, white, tint-ready | **The seal mark.** One glyph for Deeds everywhere |
| `M/Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sigil_05_Clean.png` | 256, box 190×217 | A three-point star mark | Spare mark for Feats |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Ring_01.png` + `_Background` | 1024, box 982×885 | Dark iron ring, four spikes | Round seal mount (direction C, big detail seal) |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Ring_04.png` + `_Background` | 1024, box 992×976 | Iron ring with red-lit fangs | Mount for a Lord seal |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Diamond_04.png` + `_Background` | 1024, box 870×982 | Plain iron diamond, heavy bevel | Diamond seal mount (direction B) |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Shield_05.png` + `_Background` | 1024, box 678×977 | Thin thorned shield outline | Setup crest |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Shield_03`, `_04`, `_06`, `_07` | 1024 | Four more crest shapes | Spares |
| `H/DarkFantasy/SPR_DarkFantasy_Ring_Medium_02..06` + `_Background` | 1024 | Steel hooks, bone, plain rings | Spare rims (04 and 05 are bone) |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Gem_07_Red.png` | 256, box 239 | Round cut gem in a metal rim | Looks like a wax seal, **but it is painted red and cannot be tinted** by a UI Image. Not used |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_PushNotification_01.png` | 256 | Red octagon badge in stone | A "new" badge, **red**. Not used: red means threat in our colour rule |

### Cloth

| Sprite | Size, box, border | Looks like | Use |
|---|---|---|---|
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Banner_02.png` | 1024, box 972×1004, 0/700/0/100 | Grey ragged war banner, tint-ready | Domain banner head; setup banner (direction B); tome bookmarks (C) |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Banner_04.png` | 512×1024, 230/500/230/300 | Two long ribbon tails | Ribbon under a crest |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Banner_05.png` | 1024×512, 80/0/720/0 | A torn pennant lying sideways | Battle plate (direction B) |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Banner_06.png` | 1024×512 | Three small pennants | Row of marks under a title |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Cloth_01.png` | 1024×256 | Thin drape | Spare |

### Parchment and scroll

| Sprite | Size, box, border | Looks like | Use |
|---|---|---|---|
| `M/General/SPR_DarkFantasyMenus_Box_Large_Parchment_02.png` | 512×1024, 200/450/200/450 | Torn sheet that fades out downward, white mask | Tome page; charter |
| `H/HUD/SPR_HUD_DarkFantasy_Box_Medium_Parchment_01.png` | 256, 100/100/100/100 | Torn square sheet, white mask | Page, row backing (tinted dark) |
| `H/HUD/SPR_HUD_DarkFantasy_Bar_Parchment_01.png` | 512×64, 300/20/80/40 | Torn strip, white mask | **Row backing** instead of a framed box |
| `H/HUD/SPR_HUD_DarkFantasy_Background_EventLog_01.png` | 512×128, 180/0/260/0 | Ragged bar with a cut end, white mask | **Battle plate backing** (it was made for a log line) |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Bar_Scroll_01.png` | 1024×256, 524/0/490/0 | Painted parchment scroll, curled ends | Name scroll on the tome page; battle plate (C) |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Greeble_ScrollEnds_01.png` | 1024×512, 497/0/479/0 | The curled ends only | Ends for a tinted strip |
| `H/Icons_Resources/ICON_SM_Prop_Scroll_01_DarkFantasy.png` | 1024 | A rolled scroll with a red wax seal (painted) | The DEEDS emblem in the header and on the title button |
| `H/Icons_Resources/ICON_SM_Prop_Book_02_Open_01_DarkFantasy.png` (also Book 01, 03, 04, open and shut) | 1024 | An open grimoire (painted) | Spare emblem. Brighter than our menus; use small or not at all |

### Frames, bars, niches

| Sprite | Size, box, border | Looks like | Use |
|---|---|---|---|
| `H/DarkFantasy/SPR_DarkFantasy_Frame_Arch_Large_01.png` + `_Background` | 1024, box 836×999 | A gothic window with a name plate under it | Setup niche (direction C). Never stretch |
| `H/DarkFantasy/SPR_DarkFantasy_Frame_Arch_Medium_02_Variant_01`, `_02` | 512 | Stone arch on two columns | Spare niche |
| `H/DarkFantasy/SPR_DarkFantasy_Frame_Box_Large_08.png` | 1024, 250 all round | Thin iron frame, studs in the corners | Tile frame (no own background: use `Frame_Box_Medium_23_Background`) |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bar_Medium_11.png` + `_Background` | 1024×256, 540/0/440/0 | Plain iron bar, riveted | Tabs |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bar_Medium_07.png` + `_Background` | 1024×256, 510/120/480/120 | Plain iron bar, square | Picker segments |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bar_Large_16.png` + `_Background` | 1024×512, 452/0/449/0 | Iron plate with two small red studs | "NEW SETUP" title plate |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bar_Small_01.png` + `_Background` | 512×128, 50/0/50/0 | Hair-thin bar | Count bar |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Bar_Vertical_01.png` | 128×512, 0/250/0/250 | Thin thorned rod | Tome spine, column divider |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Stonework_01.png` | 1024×128 | Flat iron rail with rivets | The rail the banners hang from |

### Dressing

| Sprite | Size, box | Looks like | Use |
|---|---|---|---|
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_12.png` | 1024×512, box 938×372 | Three-point iron crown, red inner line | Crown over the detail seal |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_14.png` | 1024×256, box 906×241 | Low bat-wing bar | Under a title |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_08.png` | 1024×512, box 996×313 | Bone-white cradle | Under the big seal |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Greeble_Chain_01_Left.png`, `_Right` | 1024×512 | Hanging chain ends | Across a locked banner or niche |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Statue_04_Left.png`, `_Right` | 512×1024, box 293×983 | Stone knight leaning on a sword | Flanks of the setup window (C) |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Statue_01.png`, `_03_Left/Right` | 1024 | Hooded angel; hooded monk | For the Sorcerer's window |
| `M/DarkFantasyMenus/SPR_DarkFantasyMenus_Greeble_Candles_01.png` | 512, box 392×496 | Three melted candles (painted, warm) | Tome page corner (C) |
| `H/DarkFantasy/SPR_DarkFantasy_Greeble_Pattern_01_Left.png`, `_02`, `_03` | 1024×512 | Thorn lattice panel | Faint fill behind a locked row |
| `H/HUD/SPR_FX_DarkFantasy_Sigil_Ring_Large_02.png`, `_04` | 1024 | Thin white magic rings | Slow ring behind a lit seal |
| `H/FX/SPR_FX_DarkFantasy_Beams_01.png` | 1024 | Soft light beams | Behind a newly opened setup |
| `M/FX/SPR_DarkFantasyMenus_FX_Glow_04.png` | 1024 | Wide soft glow | Under the new-setup half page |
| `M/Icons_Menu/ICON_DarkFantasyMenus_Menu_Lock_Open_01_Clean.png` | 256 | Open padlock | "Newly opened" mark |

## What the pack does not have

- **No wax seal that can be tinted, no laurel, no ribbon rosette, no tick mark.** The seal is therefore built from a
  mount + a tinted background + the `Sigil_06` mark + the gem sheen. That is tint-ready for all four Domains.
- No tintable grey gem. All `Greeble_Gem_*` are painted red.
- Nothing needs buying.
