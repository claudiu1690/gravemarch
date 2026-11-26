# GRAVEMARCH: UI Spec (proof of concept)

_Written 2026-11-16 by the creative director for the engineer. Read `CREATIVE_BRIEF.md` first for
the palette tokens (Ink, Iron, Bone, Ash, Brass, Blood, Resolve, Domain colours), the type styles
(Display, H1 to H4, Label, Body, Body small, Number large, Number, Micro) and the motion rules. This
file uses those names and does not repeat their values._

Screens covered: in-run HUD, level-up card choice, Title, Hero select, Pause, Options, Province
result. Not in the POC: the realm map.

---

## 1. How this differs from Synty's examples

The owner's instruction: use Synty's sprites as raw material, but the HUD and menus must not look
like Synty's examples.

**What I could and could not look at.** The `Samples/Sprites/*ExampleScreenshot*` files in both
packs turned out to be background plates only (the 3D scene, with no interface drawn on them), so I
could not see a finished Synty screen. The sample scenes (in each pack's `Samples/Scenes/` folder) were not opened
because Unity must stay closed. The list below is therefore built from three kinds of evidence, and
each line says which:

- **[seen]** I looked at the sprite itself or the background plate.
- **[listed]** it follows from the prefab, scene, font or material names in the catalogues.
- Before phase 2 is called done, the engineer or owner should open two sample scenes
  (`InterfaceDarkFantasyHUD/Samples/Scenes/10_Demo_DarkFantasy_HUD_ARPG_01.unity` and
  `InterfaceDarkFantasyMenus/Samples/Scenes/04_Demo_DarkFantasyMenus_Screen_MainMenu_01.unity`) next
  to our screens and check the list still holds.

| # | Synty's convention | Evidence | What Gravemarch does instead |
|---|---|---|---|
| 1 | Spectral green light and fog, a huge moon, green glow behind the interface | [seen] all six background plates; [listed] `FX_DarkFantasy_Background_Glowing_01`, `FX_DarkFantasy_HUD_Glow_01` | Cold grey-blue dawn, no moon, no glow behind any interface element. Interface sits on flat Ink |
| 2 | Bevelled grey steel frames with a red under-edge and green-tinted bevels | [seen] nearly every `Frame_*` and `Bar_*` sprite | Every Synty frame is drawn through one two-tone "iron ramp" (2.3), which removes the red and green. Panels themselves are flat Ink with 1 px hairlines, drawn by our own code |
| 3 | A frame around everything: boxes inside boxes, a container behind the action bar | [seen] `Box_Hotbar_01..04`, `Frame_Box_Large_*`; [listed] `HUD_DarkFantasy_Container_01..08` | No containers. HUD elements float on the game; menus are text columns on a scrim. A Synty frame appears in exactly three places: the skill slot, the ultimate ring, and the crest on evolution and keystone cards |
| 4 | Health and mana as glass orbs or flasks flanking a centred bar | [seen] `Frame_Orb_*`, `Flask_*`; [listed] `HUD_DarkFantasy_ARPGBar_01..07`, `HUD_DarkFantasy_Flask_*` | One thin horizontal health bar the width of the skill bar, directly above it. No orbs, no glass, no liquid |
| 5 | Horns, spikes, skulls, bones, demon faces, eyes and tentacles as corner and edge ornaments | [seen] `Greeble_Skull_*`, `Greeble_Horns_*`, `Greeble_DemonSkull_*`, `Greeble_Eyeballs_*`, `Greeble_Tentacle_*`, slider handles with eyes | No greebles at all. The only ornaments are thin rules (`Bar_09`, `Line_Horizontal_01/02`, `Frame_Bracket_01`) and two tracery crests on special cards |
| 6 | Blackletter display type (Pirata One) with gradient fills, soft shadows and coloured underlays | [listed] `InterfaceDarkFantasyMenus/Fonts/Pirata One/PirataOne-Regular-Gradient.mat`, `InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold-Underlay-Red.mat`; [seen] `Font_Gradient_01/02` | Cinzel capitals and Barlow Condensed, flat colour, one small ink shadow |
| 7 | Red as the house accent (under-edges, gems, the notification jewel) | [seen] `Greeble_Gem_*_Red`, `PushNotification_01`, the frame under-edges | Brass is the one accent and means "yours". Red means danger only |
| 8 | Parchment panels and scroll bars | [seen] `Box_Large_Parchment_*`, `Bar_Scroll_01/02`, `Bar_Parchment_01` | No parchment. Ink panels |
| 9 | Buttons as framed plates; a "start" plate; crests and hanging banners for choices such as difficulty | [listed] `Button_DarkFantasyMenus_Basic_01..10`, `Button_DarkFantasyMenus_Start_01`, `Crest_DarkFantasyMenus_Banner_01..05`, `Crest_DarkFantasyMenus_Difficulty_*`; [seen] `Flag_01..06`, `Shield_01..07` | Buttons are plain text in a left-aligned list with a pennant marker. Hero select is a roster list plus a detail column, not crests or banners |
| 10 | Symmetry: centred logo, centred menu, mirrored left/right frame halves | [seen] the many `_Left` / `_Right` sprite pairs; [listed] title and main-menu scenes | Asymmetry: text on the left third, the hero and the battlefield on the right |
| 11 | Compass strip, minimap box, event log, weapon wheel | [listed] `HUD_DarkFantasy_Compass_01..06`, `HUD_DarkFantasy_Minimap_Box_*`, `HUD_DarkFantasy_EventLog_01`, weapon-wheel scenes | None of these. One arena needs no map; orientation comes from the gate and the light |
| 12 | Level shown as a badge on the action bar; XP as a log | [listed] `HUD_DarkFantasy_PlayerLevel_01..05`, `HUD_DarkFantasy_XPLog_01` | XP is a brass line across the top edge of the screen with the level beside it, because this game levels up every few seconds |
| 13 | Glows, fire sheets, sparks and beams on the interface | [seen] `FX/` folders in both packs (`FireSheet_01`, `Glow_01..07`, `Beams_01`) | No interface effects. Two idle loops only (brief, section 6) |
| 14 | Occult signs as decoration (pentagrams, demonic glyphs) | [seen] `Greeble_Pentagram_*`, `General_DemonicGlyphs`, `Sigil_Box_Medium_03` | Not used. The game is about conquest; the marks are military (pennant, rule, pip) |

What we do take from Synty: the flat white icon sets (status, stats, map, menu), which tint cleanly
and carry no house style beyond their drawing; three frames; five thin rules; the vignette and
gradient utility sprites.

---

## 2. Foundations

### 2.1 Canvas and safe area

- Reference 1920 x 1080. `CanvasScaler`: Scale With Screen Size, match 0.5 (as `RuneTest.BuildUi`
  already does).
- Safe margins: 48 px left and right, 36 px top, 40 px bottom. Nothing but the XP line and the
  low-health vignette touches the screen edge.
- Menu text column starts at x = 160 from the left edge.
- Wider than 16:9: corner groups stay anchored to their corners; centre groups stay centred. Narrower
  than 16:9 (16:10): nothing in this spec is wider than 1500 px, so it fits.
- Positions below are `anchoredPosition` in reference pixels, y up, relative to the named anchor:
  TL (0,1), TC (0.5,1), TR (1,1), C (0.5,0.5), ML (0,0.5), MR (1,0.5), BL (0,0), BC (0.5,0), BR (1,0).

### 2.2 Sprites: paths and aliases

All paths are relative to `Assets/Synty/`. The spec refers to sprites by the alias in the first
column. Sizes are the source pixel sizes I measured from the extracted files.

| Alias | Path | Source px | Note |
|---|---|---|---|
| SLOT_FRAME | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Frame_Hotbar_08.png` | 512 x 512 | Square with cut corners. Iron ramp |
| SLOT_BACK | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Frame_Hotbar_08_Background.png` | 512 x 512 | White; tint |
| ULT_RING | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Ring_Small_08_Variant_01.png` | 512 x 512 | Plain ring. Iron ramp |
| ULT_BACK | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Ring_Small_08_Background.png` | 512 x 512 | White; tint |
| RULE_PLAIN | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Bar_09.png` | 512 x 64 | Plain bevelled rule. Iron ramp |
| RULE_POINT | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Bar_08.png` | 512 x 64 | Rule with pointed ends. Iron ramp |
| CREST_EVO | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_15.png` | 1024 x 512 | Low crest. Iron ramp, brass |
| CREST_KEY | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_14.png` | 1024 x 256 | Flat crest. Iron ramp, brass |
| LINE_HUD | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Line_01_Clean.png` | 512 x 64 | White hairline with diamond ends |
| OBJ_ON | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Objective_Active_01_Clean.png` | 256 x 256 | Solid diamond |
| OBJ_OFF | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Objective_Inactive_01_Clean.png` | 256 x 256 | Hollow diamond |
| CHEVRON | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Arrow_Small_02_Clean.png` | 128 x 128 | Points right; rotate as needed |
| VIGNETTE | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Vignette_Background_01.png` | 2048 x 2048 | White edges, clear centre |
| FADE_H | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Gradient_Horizontal_01.png` | 256 x 256 | Solid left, clear right |
| LOCK_RING | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Ring_SelectedEnemy_01_Clean.png` | 512 x 512 | Optional lock-on marker |
| MENU_RULE_A | `InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Line_Horizontal_01.png` | 512 x 128 | White rule with one hook |
| MENU_RULE_B | `InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Line_Horizontal_02.png` | 512 x 64 | White rule, diamond ends |
| BRACKET_TOP | `InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bracket_01_Top.png` | 1024 x 128 | Thin corner bracket. Iron ramp |
| BRACKET_BOT | `InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bracket_01_Bottom.png` | 1024 x 128 | Iron ramp |
| MENU_FADE | `InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Gradient_Horizontal_Solid_01.png` | 256 x 256 | Left-column scrim. Flip in X if its solid side is on the right |
| MENU_VIGNETTE | `InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Background_Vignette_01.png` | 1024 x 1024 | Edge darkening on menu scenes |
| EMBLEM | `InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Sigil_Ring_Medium_04.png` | 1024 x 1024 | Plain double ring; result screen only |

Icons (all 256 x 256, white on clear; use the `_Clean` file, never `_Stroke` or `_Underlay`):

| Alias | Path |
|---|---|
| IC_BONE | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Dead_01_Clean.png` |
| IC_FROST | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Cold_01_Clean.png` |
| IC_HEX | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Cursed_02_Clean.png` |
| IC_ASH | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Burninating_01_Clean.png` |
| IC_BLOOD | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Bleeding_01_Clean.png` |
| IC_IRON | `InterfaceDarkFantasyHUD/Sprites/Icons_Stats/ICON_DarkFantasy_Stat_Strength_02_Clean.png` |
| IC_STORM | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Shocked_01_Clean.png` |
| IC_STRIKE | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Attack_01_Clean.png` |
| IC_PROJECTILE | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_SpeedUp_01_Clean.png` |
| IC_ZONE | `InterfaceDarkFantasyHUD/Sprites/Icons_Stats/ICON_DarkFantasy_Stat_Accuracy_01_Clean.png` |
| IC_WARD | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Defense_01_Clean.png` |
| IC_SUMMON | `InterfaceDarkFantasyMenus/Sprites/Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Hand_01_Clean.png` |
| IC_LEVELUP | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Up_01_Clean.png` |
| IC_EVOLVE | `InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Critical_02_Clean.png` |
| IC_KEYSTONE | `InterfaceDarkFantasyMenus/Sprites/Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Key_01_Clean.png` |
| IC_KILLS | `InterfaceDarkFantasyHUD/Sprites/Icons_Map/ICON_DarkFantasy_Map_Skull_01_Clean.png` |
| IC_PENNANT | `InterfaceDarkFantasyHUD/Sprites/Icons_Map/ICON_DarkFantasy_Map_Flag_01_Clean.png` |
| IC_LOCK | `InterfaceDarkFantasyMenus/Sprites/Icons_Menu/ICON_DarkFantasyMenus_Menu_Lock_Closed_01_Clean.png` |
| IC_MOUSE_L | `InterfaceCore/Sprites/Icons_Input/MouseKeyboard/ICON_Input_PC_Mouse_Left_Clean.png` |
| IC_MOUSE_R | `InterfaceCore/Sprites/Icons_Input/MouseKeyboard/ICON_Input_PC_Mouse_Right_Clean.png` |

What the icons show (so a wrong file is noticed): IC_BONE a skull; IC_FROST a snowflake; IC_HEX an
eye in a lozenge; IC_ASH a flame; IC_BLOOD a single drop; IC_IRON a fist; IC_STORM a lightning
bolt; IC_STRIKE one sword; IC_PROJECTILE three chevrons; IC_ZONE concentric rings; IC_WARD a solid
shield; IC_SUMMON a skeletal hand; IC_LEVELUP an up arrow; IC_EVOLVE an eight-point star;
IC_KEYSTONE an ornate key; IC_KILLS a skull; IC_PENNANT a small flag on a pole; IC_LOCK a closed
padlock. I did not get a clean look at the two mouse icons: check them, and if they are not a plain
mouse outline with one button filled, use text key caps "LMB" / "RMB" instead.

From the project itself (not Synty): the skill icons `Assets/Game/Icons/skill_arc.png`,
`skill_step.png`, `skill_lance.png`, `skill_sky.png`, `skill_mael.png`, `skill_brand.png`,
`skill_ult.png`, `skill_basic.png` and `flask.png` (game-icons.net, CC BY 3.0, already credited).
Rune glyphs, pips, key caps, bars and panels are drawn by `UIShapes` / `UIKit`.

### 2.3 Palette treatment: the iron ramp

The Synty frames carry red and green in their bevels. Tinting with `Image.color` cannot remove
that. Phase 2 needs one small UI shader, `UI/GravemarchIron`:

```
lum    = dot(tex.rgb, (0.299, 0.587, 0.114))
ramp   = lerp(IronDark #2B3138, IronLight #AEB6BE, smoothstep(0.15, 0.85, lum))
out.rgb = ramp * vertexColor.rgb        // Image.color; white = plain iron
out.a   = tex.a * vertexColor.a
```

- One shared material, `GM_UI_Iron`, so all framed images batch together.
- "Iron ramp" in a table below means: draw with `GM_UI_Iron`. "Iron ramp, brass" means the same
  material with `Image.color` = Brass, which turns the whole frame brass.
- White sprites (icons, `_Background`, `_Clean`, lines, gradients) use the default UI material and
  are tinted with `Image.color` as usual.
- If the owner prefers no custom shader: generate grey copies of the nine ramped sprites once in an
  editor script into `Assets/Game/UI/SyntyMono/` and tint those. Same result, more files.

### 2.4 Slicing

I could not read the sprite borders (they are in the `.meta` files inside the packages). So this
spec **never stretches a bevelled Synty frame**. Frames are drawn at their source aspect ratio with
`Image.Type.Simple` and `preserveAspect = true`. Anything that must stretch (bars, panels, card
bodies, chips) is a flat rectangle from `UIShapes.White` with a 1 px hairline from `UI.Border`.
Rules and lines are scaled uniformly to a width; their height follows.

### 2.5 Shared components

**Key cap.** Our own: rectangle 28 x 20 (44 x 20 for "SHIFT", "SPACE", "ENTER", "ESC", "TAB"), fill
Ink raised, 1 px border Iron, text Micro, Bone. Mouse buttons: IC_MOUSE_L / IC_MOUSE_R at 20 x 20,
Bone. Gamepad: the matching sprite from `InterfaceCore/Sprites/Icons_Input/Xbox/` at 22 x 22 (pick
the file names in phase 2; I did not catalogue them).

**Domain mark.** A 28 px disc (`UIShapes.Poly(32)`), fill Ink at 85%, with the Domain icon at 20 px
tinted the Domain colour. Small size: 22 px disc, 16 px icon. The mark is always followed by the
Domain's name in words the first time it appears on a screen.

**Form mark.** The Form icon at 20 px, Bone. No disc. Always followed by the Form's name on cards.

**Rank pips.** Nine pips in a row. Ordinary pip 10 x 14; pips 3, 6 and 9 are 10 x 20 (they are the
Dominion thresholds) and are followed by a 6 px gap instead of 4 px. Total width 134. Empty: Iron
at 60%. Filled: the Domain colour. Newly gained (on cards and for 1.5 s on the HUD): Brass bright.

**Rune socket.** A 10 x 10 diamond (`UIShapes.Poly(4)`). Empty: outline only, Iron. Filled: solid
Bone. Filled by a rune that adds a Domain (Kindled): that Domain's colour. Three per skill, 6 px
apart.

**Chip.** Height 36, fill Ink raised, 1 px border Iron at 60%, 10 px inner padding: a mark, 8 px,
then text in Body small, Bone.

**Menu list item.** Text in H3, Bone, left-aligned, row pitch 56 px. Selected: text Brass, IC_PENNANT
at 22 px Brass 36 px to the left of the text, and a 2 px Brass hairline under the text that draws
from the left (120 ms). Disabled: Dim, no marker. No box, no plate.

**Hint bar.** Bottom-left of every menu, BL (160, 56): key caps with Label text, 28 px apart, for
example `[ENTER] SELECT   [ESC] BACK`.

---

## 3. In-run HUD

Overview at 1920 x 1080 (not to scale):

```
+==XP line (brass, 6 px, full width)================================================+
| LEVEL 12                                                                          |
| [o] BLOOD  |||:||.:... 5  Open Veins     COLD HARROW  2:14  [skull] 318            |
| [o] STORM  ||.:...:... 2             --------<>--------                            |
| [key] BLOODPRICE                       <> HOLD THE FIELD  1:16 left                |
|                                          [==== objective ====]                     |
|                                                                                    |
|                                    CORVIN, THE ASHEN ABBOT                         |
|                                 [########## elite bar ......]         (TAB: build  |
|                                                                        sheet here) |
|                                                                                    |
|                                      (the fight)                                   |
|                                                                                    |
|                 512 / 650 [############ health ......] [flask] 3                   |
|                           [====== resolve =========]   <> <>                       |
|                        RMB  SHIFT  Q    E    R    F           V                    |
|                       [##] [##] [##] [##] [##] [##]        ( ult )                 |
|                        ...  ...  ...  ...  ...  ...                                |
+------------------------------------------------------------------------------------+
```

### 3.1 XP and level (top edge)

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| XP track | Stretch across the top, height 6, y = 0 | Flat, Ink at 70% |
| XP fill | Same rect, fills left to right | Flat, Brass. On level-up the line flashes Brass bright for 120 ms then empties |
| Level | TL (48, -14), pivot (0,1), box 160 x 26 | "LEVEL" in Label, Ash, then the number in Number, Bone, 8 px apart |

### 3.2 Domain ranks (top-left)

One row per Domain that has rank 1 or more, in the order they were first gained. In the prototype:
Blood and Storm.

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Backing | TL (24, -52), pivot (0,1), 540 x (rows x 34 + 20) | FADE_H stretched, tint Ink at 55%. Solid on the left, gone by the right edge |
| Row n | TL (48, -64 - 34 x n), pivot (0,1), height 28 | |
| Domain mark | x = 0 in the row | Domain mark, 28 px |
| Domain name | x = 38, box 70 x 28 | Label, Bone ("BLOOD") |
| Rank pips | x = 112 | Rank pips (2.5) |
| Rank number | x = 258, box 22 x 28 | Number, Bone |
| Dominion name | x = 288, box 230 x 28 | Body small, Ash. The highest Dominion unlocked ("Open Veins"); empty below rank 3 |
| Keystone row (if any) | Next row down | IC_KEYSTONE 20 px Brass at x = 4, then the keystone's name in Label, Brass, at x = 38 |

When a rank crosses 3, 6 or 9: the row's backing flashes to Ink raised for 240 ms and the event
banner (3.8) shows the Dominion.

### 3.3 Province, timer, kills, objective (top-centre)

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Timer | TC (0, -16), pivot (0.5,1), box 160 x 46 | Number large, Bone, centred, "2:14". Counts up in Hold; see MAP_SPEC 8 for each objective |
| Province name | TC (-96, -30), pivot (1,1), box 360 x 24 | Label, Ash, right-aligned, "COLD HARROW" |
| Kill icon | TC (96, -30), pivot (0,1), 22 x 22 | IC_KILLS, Ash |
| Kill count | TC (124, -28), pivot (0,1), box 120 x 26 | Number, Bone, left-aligned |
| Divider | TC (0, -64), pivot (0.5,0.5), 360 x 45 | LINE_HUD, tint Iron at 70% |
| Objective icon | TC (-(text width / 2) - 16, -86), 16 x 16 | OBJ_ON, Brass |
| Objective text | TC (0, -86), pivot (0.5,0.5), box 600 x 26 | Label, Bone: the objective in words, then the remaining amount in Number. Examples: "HOLD THE FIELD  1:16", "BREAK THE GATE  62%", "KILL THE CAPTAIN" |
| Objective bar | TC (0, -106), pivot (0.5,0.5), 320 x 4 | Flat. Track Iron dark at 80%; fill Brass. Hidden for "Kill the captain" (the captain's own bar is the progress) |

### 3.4 Elite and boss bar (top-centre, below the objective)

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Name | TC (0, -140), pivot (0.5,1), box 900 x 28 | H4, Bone, centred |
| Rule under the name (boss and captain only) | TC (0, -172), 300 x 38 | RULE_POINT, iron ramp |
| Bar | TC (0, -184), pivot (0.5,1): boss and captain 720 x 10; elite 520 x 8 | Flat. Track Ink at 80% with a 1 px Iron border; fill Blood; a ghost in Blood ghost catches up over 0.5 s; a 2 px Ink notch at 50% |
| Poise line | 4 px under the bar, same width, 3 px high | Flat, Bone at 70% |

Only one such bar at a time (the most recent elite, or the captain or gate when the objective has
one). The gate in the Break the Gate objective uses this bar with the name "THE LICH GATE".

### 3.5 Health, resource, flask, dodge (bottom-centre)

The whole bottom block is 602 px wide and centred, so the eye moves a short way from the hero.

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Health bar | BC (0, 176), pivot (0.5,0), 602 x 14 | Flat. Track Ink at 80%, 1 px Iron border; fill Blood; ghost Blood ghost, 0.5 s catch-up. Under 30%: fill switches to `#D9483B` |
| Health number | BC (-313, 183), pivot (1,0.5), box 160 x 26 | Number, Bone, right-aligned, "512 / 650" |
| Resource bar | BC (0, 166), pivot (0.5,0), 602 x 4 | Flat. Track Ink at 80%; fill Resolve; 1 px Ink ticks at 25%, 50%, 75% |
| Flask icon | BC (327, 183), 26 x 26 | `Assets/Game/Icons/flask.png`, Bone; Dim when empty |
| Flask count | BC (346, 183), pivot (0,0.5), box 40 x 26 | Number, Bone |
| Dodge pips | BC (317, 168) and (331, 168), 8 x 8 | Diamonds. Ready: Bone. Recharging: Iron, with a Bone fill growing bottom to top |
| Low-health vignette | Stretch, full screen, behind all HUD | VIGNETTE, tint Blood deep, alpha 0 above 30% health, 55% below it (240 ms fade) |

### 3.6 Skill bar: six slots, rune sockets, ultimate (bottom-centre)

Slot order, left to right, as in Karrowfell: RMB, Shift, Q, E, R, F, then the ultimate set apart.

Geometry: slot 72 x 72, pitch 82 (gap 10). Slot centres at x = -265, -183, -101, -19, 63, 145,
y = 98. Ultimate centre at (255, 108), diameter 92.

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Base rule | BC (0, 30), pivot (0.5,0.5), 640 x 80 | RULE_PLAIN, iron ramp, alpha 80%. The line the slots stand on |
| Slot back | BC (slot x, 98), 72 x 72 | SLOT_BACK, tint Ink at 85% |
| Skill icon | Same centre, 52 x 52 | The skill's icon, Bone |
| Domain strip | Slot centre + (0, -31), 44 x 3 | Flat, the skill's Domain colour. Two strips side by side (22 x 3 each) if a rune made the skill count for two Domains |
| Skill level | Slot centre + (26, -24), pivot (1,0), box 20 x 16 | Micro, Bone: "3". Hidden at level 1 |
| Slot frame | Same centre, 80 x 80 | SLOT_FRAME, iron ramp. Evolved skill: iron ramp, brass, permanently |
| Key cap | BC (slot x, 148) | Key cap (2.5). If the skill carries the Triggered rune (it casts on dodge and cannot be cast by hand), the key cap is replaced by the word "AUTO" in Micro, Ash |
| Rune sockets | BC (slot x - 16, 46), (slot x, 46), (slot x + 16, 46) | Rune socket (2.5), filled left to right |
| Ultimate back | BC (255, 108), 92 x 92 | ULT_BACK, tint Ink at 85% |
| Ultimate icon | Same centre, 56 x 56 | `skill_ult.png`, Bone; Dim until charged |
| Ultimate ring (base) | Same centre, 104 x 104 | ULT_RING, iron ramp, alpha 60% |
| Ultimate ring (charge) | Same rect | ULT_RING again, iron ramp, brass, `Image.Type.Filled`, Radial 360, origin top, clockwise, fill = charge. At 100% it breathes (brief, section 6) |
| Ultimate key cap | BC (255, 46) | Key cap, "V" |

Slot states:

| State | Look |
|---|---|
| Ready | As above |
| On cooldown | Icon at 35% alpha; a radial sweep over the slot (SLOT_BACK as a Filled Radial 360 image, tint Ink at 75%, clockwise from the top, shrinking); seconds left centred in Number, Bone (one decimal under 3 s) |
| Just became ready | Slot frame `Image.color` goes to Bone for 120 ms |
| Cannot afford | Icon tint Dim; a 44 x 3 strip in Blood replaces the Domain strip for as long as the key is held |
| Buff running (Stormbrand) | A second SLOT_FRAME, iron ramp, brass, Filled Radial 360, draining clockwise over the buff |
| Not yet learned | SLOT_BACK at 50%, SLOT_FRAME at 35%, no icon, three empty sockets at 50%, key cap Dim |

The ultimate has no rune sockets in the prototype (runes apply to the six skills in `RuneTest`), so
its key cap sits where sockets would be. If the real game gives the ultimate sockets, they go at
BC (239, 46), (255, 46), (271, 46) and the key cap moves to BC (255, 172).

### 3.7 Build sheet (hold TAB; hidden otherwise)

The prototype prints the whole build in the top-right corner all the time. With a horde on screen
that is clutter, and the skill bar already shows levels and sockets. So the list becomes a sheet
that shows while TAB is held, and it is reused on the Pause and Result screens.

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Panel | TR (-48, -56), pivot (1,1), 420 x (64 x skills + 24) | Flat Ink at 88%, 1 px Iron border at 60% |
| Row n | 64 px pitch, 16 px inner padding | |
| Skill icon | Left, 40 x 40 in SLOT_FRAME at 46 x 46 | As the bar |
| Name and level | x = 64, top line | Label, Bone: "RIVING ARC" then "LEVEL 3" in Label, Ash. Evolved: the evolved name in Brass |
| Runes | x = 64, second line | Body small, Ash: rune names separated by commas ("Echo, Sundering"); "No runes" in Dim if none |
| Domain mark | Right edge, 22 px | Small Domain mark |

### 3.8 Event banner (top-centre)

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Band | TC (0, -250), pivot (0.5,0.5), 900 x 76 | `UIShapes.Gradient`, Ink at 60% in the middle, clear at both ends |
| Line 1 | Centred in the band, upper | Label, Ash: the kind of event ("DOMINION GAINED", "AN ELITE RISES", "THE GATE IS BROKEN") |
| Line 2 | Centred, lower | H3, Bone: the name ("OPEN VEINS", "CORVIN, THE ASHEN ABBOT"). For a Dominion add a third line in Body small: its effect in plain words |

Hold 1.8 s. One at a time.

### 3.9 World-space elements

- **Enemy health bars:** none on ordinary skeletons (three hundred bars would bury the field).
  Elites and the captain: 90 x 6 above the head, Blood fill, shown always. Non-elite enemies with
  more than one hit of health: 60 x 4, shown for 2 s after damage, at most 12 at once.
- **Off-screen pointers:** CHEVRON at 20 x 20 on the screen edge, rotated toward the target. Blood
  for an elite or captain off screen; Brass for the objective (the gate, the banner zone).
- **Lock-on marker:** keep Karrowfell's. Optional upgrade: LOCK_RING at 44 px, Bone at 70%, facing
  the camera at the target's chest.
- **Spawn tells:** not UI; see MAP_SPEC 7.

### 3.10 Damage numbers

Font Barlow Condensed Bold throughout, 1 px ink shadow, no outline glow.

| Kind | Size | Colour | Behaviour |
|---|---|---|---|
| Ordinary hit | 22 | Bone at 85% | Rises 40 px in 0.6 s, fades over the last 0.25 s; starts with a random x offset of up to 18 px |
| Critical hit | 30 | Brass bright | Same, plus one 120 ms scale step 1.0 to 1.08 to 1.0. No exclamation mark |
| Status tick (bleed, shock, burn) | 18 | The Domain colour at 85% | Rises 28 px in 0.5 s |
| Kill by a single hit above 25% of the hero's highest hit so far | 30 | Bone | As critical |
| Damage to the hero | 26 | Blood, at the hero's chest | Rises 30 px in 0.5 s |
| Heal | 22 | `#9DC6A0` | Rises 30 px |

Horde rules (the reason the feature survives 300 enemies):

1. Hits on the same enemy within 0.15 s merge into one number.
2. At most 40 numbers alive. When full, a new ordinary number replaces the oldest ordinary number;
   criticals and big kills are never dropped for ordinary ones.
3. Above 120 enemies hit in one second, ordinary numbers stop and one **tally** shows instead at
   BC (0, 230): "x 86" in Number large, Bone, with "ENEMIES HIT" in Label, Ash, under it, held 0.8 s.
   This is the "you are the army" moment and it is deliberately the only large number in the HUD.
4. Values of 10,000 and above are written "12.4k".
5. The existing Damage Numbers option turns all of it off except the tally.

---

## 4. Level-up card choice

### 4.1 What was wrong, and the fix

The owner's playtest: "didn't understand the different colours and the sign between skills, and
didn't know the names of the skills".

| Problem in the prototype card | Fix |
|---|---|
| The border colour was the only clue to Domain or card kind (red, blue, gold), with no key | The border is always neutral Iron. The kind is written in words at the top. The Domain is an icon plus its name |
| "NEW SKILL · BLOOD · STRIKE", "ECHO -> RIVING ARC", "RIVING ARC II -> III": the dot and the arrow carried meaning | No bare signs. Every relation is a word: "Rune for Riving Arc", "Level 3 of 5", "Blood Domain", "Strike Form" |
| Skill names with no picture | Every card shows the skill's icon in the same slot frame as on the skill bar, with its key cap, so the card points at a place on the HUD |
| Long descriptions in small centred text | One plain effect line, at most 110 characters, left-aligned, Body 24 |
| Nothing explained Domain ranks | The card footer says what the pick does to the rank, with the pips, and names the Dominion when one unlocks. A one-line legend sits under the cards |

### 4.2 Panel layout

The game is paused behind the panel (as now).

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Scrim | Stretch | Flat Ink at 72% |
| Header | C (0, 372), box 1200 x 50 | H2, Bone: "LEVEL 7" |
| Sub-header | C (0, 332), box 1200 x 28 | Body small, Ash: "Choose one." If more are queued: "Choose one. 2 more to pick after this." |
| Card 1, 2, 3 | C (-480, 10), C (0, 10), C (480, 10); each 440 x 580 | 4.3 |
| Legend | C (0, -318), box 1400 x 32 | 4.5 |
| Hint | C (0, -362), box 1000 x 24 | Key caps and Label, Ash: `[1] [2] [3] PICK   [A][D] MOVE   [ENTER] CONFIRM`, or click |

With two cards, they sit at x = -240 and 240. With one, at 0.

### 4.3 Card anatomy (440 x 580; y measured down from the card's top edge)

```
+--------------------------------------------+
|######## Domain strip (6 px) ###############|  0-6
| [glyph] NEW SKILL                      [1] |  6-54    kind ribbon
|                                            |
|                 +--------+                 |
|                 | skill  |                 |  54-230  icon stage
|                 |  icon  |                 |
|                 +--------+                 |
|                    RMB                     |
|              RIVING ARC                    |  230-282 name
|          Goes on your RMB slot             |  282-310 sub-name
|  [o Blood Domain]  [/ Strike Form]         |  318-354 chips
|  ---------------<>---------------          |  366     divider
|  A wide cleave. Enemies it hits            |  378-470 effect line
|  bleed.                                    |
|............................................|
|  [o] ||.:...:...   Blood rank becomes 2    |  480-560 footer
|      Next Dominion at rank 3               |
+--------------------------------------------+
```

| Part | Rect in the card | Sprite / style |
|---|---|---|
| Body | 0-580, full width | Flat Ink at 97%, 1 px Iron border |
| Domain strip | y 0-6, full width | Flat, the Domain colour. Keystone: Iron. Two Domains: split in half |
| Kind ribbon | y 6-54 | Flat Ink raised. Evolution and Keystone: flat Brass deep |
| Kind glyph | x 24, centred in the ribbon, 24 x 24 | See 4.4. Ash; Brass bright on Evolution and Keystone |
| Kind label | x 58, centred in the ribbon | Label, Bone |
| Key cap | Right, 24 px from the edge, centred in the ribbon | Key cap "1", "2" or "3" |
| Crest (Evolution and Keystone only) | Centred on the card's top edge, half above it: Evolution 220 x 110, Keystone 240 x 60 | CREST_EVO or CREST_KEY, iron ramp, brass |
| Icon stage | y 54-230 | See 4.4 for what each kind draws |
| Name | y 230-282, 32 px side padding | H3, Bone, centred, one line; shrink to 24 if too wide. Evolution: Brass |
| Sub-name | y 282-310 | Body small, Ash, centred |
| Chips | y 318-354, centred as a pair, 12 px apart | Chip with Domain mark (small) + "Blood Domain"; chip with Form mark + "Strike Form". Keystone: one chip, IC_KEYSTONE + "Keystone: at most 2 per run" |
| Divider | y 366, centred, 280 x 35 | MENU_RULE_B, tint Iron at 60% |
| Effect line | y 378-470, 32 px side padding | Body, Bone, left-aligned, wraps to at most 3 lines |
| Footer | y 480-560, full width | Flat Ink raised |
| Footer line 1 | y 492, x 32 | Small Domain mark, rank pips (2.5) with the new pip in Brass bright, then Body small, Bone: "Blood rank becomes 2" |
| Footer line 2 | y 526, x 32 | Body small. If the pick crosses 3, 6 or 9: Brass, "Unlocks Dominion: Open Veins". Otherwise Ash, "Next Dominion at rank 3". Rank already 9: omitted |

Selection and hover: the card rises 8 px (120 ms), its border becomes 3 px Brass, and its key cap
border becomes Brass. Unselected cards stay at full brightness (dimming them makes comparison
harder). The middle card is not pre-selected: nothing is selected until the player moves or hovers,
and ENTER does nothing until then. Number keys and clicks always work.

### 4.4 The five card kinds

| Kind | Ribbon label | Kind glyph | Icon stage | Name | Sub-name | Footer |
|---|---|---|---|---|---|---|
| New skill | NEW SKILL | IC_STRIKE (or the skill's own Form icon) | Skill icon 88 px in SLOT_FRAME at 120 px, centred at y 132; under it at y 208 the key cap of the slot it will take | The skill's name | "Goes on your RMB slot" (with the real key) | Rank line for its Domain |
| Skill level | SKILL LEVEL UP | IC_LEVELUP | Same icon and frame; under it at y 208 five 14 px diamonds 8 px apart: filled Bone up to the current level, the new one Brass bright, the rest Iron outline | The skill's name | "Level 3 of 5" | Rank line only if the rank changes (in `RuneTest` a level does not change rank, so: "No change to Domain ranks", Ash) |
| Rune | RUNE | A 20 px diamond (`UIShapes.Poly(4)`) | Left: a 72 px diamond, Bone fill at 15% with a 2 px Bone outline, centred at (150, 132). Right: the target skill's icon 64 px in SLOT_FRAME at 88 px, centred at (290, 132), with its three sockets under it at y 190 (existing runes filled, the new one Brass bright). Between them at (220, 132): CHEVRON 18 px, Iron | The rune's name | "Rune for Riving Arc. Socket 2 of 3." | Rank line if the rune adds a Domain (Kindled); otherwise "Runes change how a skill works, not its level", Ash |
| Evolution | EVOLUTION | IC_EVOLVE | Skill icon 96 px in SLOT_FRAME (iron ramp, brass) at 132 px | The evolved name | "Evolves Riving Arc" | Line 1: "Earned by level 5 and Blood rank 6", Ash. Line 2 empty |
| Keystone | KEYSTONE | IC_KEYSTONE | IC_KEYSTONE at 96 px, Brass, centred at y 132 | The keystone's name | "Changes the rules for the whole run" | Line 1: "You can hold 2 keystones. This is your first.", Ash |

Effect-line copy for the prototype's content. These rewrite the strings in `RuneTest.cs` to one
plain sentence or two short ones. They describe what the code already does; they add no mechanics.
Where a rune's effect differs per skill, the card builds the line for the skill it is offered on.

| Card | Effect line |
|---|---|
| Riving Arc (new or level) | A wide cleave. Enemies it hits bleed. |
| Stormstep | Dash 8 m through enemies as lightning. |
| Thunder Lance | Throw a lance of lightning that passes through enemies and shocks them. |
| Skybreaker | Leap and slam the ground in a 5 m circle. Enemies it hits bleed. |
| Maelstrom | A storm that pulls enemies in and shreds them for 4 seconds. |
| Stormbrand | Charge your blade for 8 seconds. Every hit jumps lightning to nearby enemies. |
| Echo | The strike hits again 0.4 seconds later for 60% damage. |
| Sundering | The strike tears a burning crack in the ground for 3 seconds. |
| Fork | Each enemy the lance kills throws three half-strength lances outward. |
| Volley | Two more lances fly out at an angle, each for 60% damage. |
| Lingering (on Skybreaker) | A second slam follows 0.6 seconds later for 70% damage. |
| Lingering (on Maelstrom) | The storm lasts 60% longer. |
| Gravity (on Skybreaker) | The slam drags enemies into its circle. |
| Gravity (on Maelstrom) | The storm is 40% wider and pulls twice as hard. |
| Retaliation | While the blade is charged, every hit you take bursts lightning around you. |
| Overflow | When the charge ends, six lightning strikes fall around you. |
| Kindled (on a Blood skill) | This skill also shocks, and now counts as a Storm skill too. |
| Kindled (on a Storm skill) | This skill also makes enemies bleed, and now counts as a Blood skill too. |
| Triggered | This skill casts itself every time you dodge, for free. You can no longer cast it by hand. |
| Hungering | Each kill with this skill takes 1.5 seconds off its cooldown and gives 6 Tempest. |
| Detonate | Enemies this skill kills explode, hitting everything within 3 m. |
| Bloodprice | Skills have no cooldown. Each cast costs 3% of your life and heals 6% of the damage it deals. |
| Crimson Wheel, Stormspear (evolutions) | Use the existing `evoDesc`, cut to 110 characters, with any "->" or "·" replaced by words |

The Bloodprice line states the numbers recorded in the hub after tuning (3% cost, 6% heal). Check
them against the code when wiring this up.

### 4.5 The legend

One line under the cards, Body small, Ash, three entries 48 px apart, each starting with its mark:

1. One small Domain mark per Domain in the run, each followed by its name ("Blood", "Storm"), then:
   "Domains. Each skill of a Domain adds 1 rank; ranks 3 and 6 unlock a Dominion."
2. A filled rune socket, then: "Rune. Changes how one skill works. 3 per skill."
3. IC_EVOLVE at 16 px, then: "Evolution. A skill at level 5 with Domain rank 6."

The legend shows on every level-up in the POC. Options gets a "Card legend: On / Off" row so the
owner can judge the screen without it. (The prototype's Dominions are at ranks 3 and 6; change the
sentence if rank 9 goes in.)

### 4.6 What the card needs from the code (for phase 2; no code is changed in phase 1)

`RuneTest.Card` today carries `kind, title, tag, desc, note, dom`. The new card needs, per card:
the kind; the skill it concerns (for the icon, key and slot); the rune id if any; the Domain and
Form; the effect line; the rank before and after for each Domain it touches; the Dominion name if a
threshold is crossed; and for runes the socket index. `tag` and the "->" titles go away.

---

## 5. Menus

### 5.1 Shared menu frame

- Background: a live or frozen 3D view (each screen says which).
- MENU_VIGNETTE stretched full screen, tint Ink at 60%, on screens with a live scene.
- Left column scrim: MENU_FADE stretched to 820 x 1080 at the left edge, tint Ink at 88%, solid on
  the left and clear on the right, so the text column is readable over any scene.
- All menu text starts at x = 160. Titles in H1. Lists use the menu list item (2.5).
- Hint bar at the bottom-left (2.5).
- Navigation: W/S or arrows or the mouse; ENTER or click selects; ESC goes back. Gamepad: stick or
  d-pad, A, B.

### 5.2 Title

Background: the battlefield, live. The camera stands at the south gate of Cold Harrow looking north
(MAP_SPEC 10 gives the shot). The Knight-Marshal stands on the right third of the frame, three
quarters from behind, with the banner planted beside him; the gate is a silhouette in the fog.
Slow frost in the air. The camera drifts 0.4 m sideways over 20 s. Depth of field on.

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Title | ML (160, 210), pivot (0,0.5), box 1100 x 130 | Display, Bone: "GRAVEMARCH" |
| Rule | ML (160, 132), pivot (0,0.5), 560 x 140 | MENU_RULE_A, tint Iron |
| Line | ML (160, 96), pivot (0,0.5), box 900 x 26 | Label with tracking +20%, Ash: "CONQUER A KINGDOM ONE PROVINCE AT A TIME" (the hub's hook line) |
| Menu | ML (160, -10) downward, 56 px pitch | MARCH (default; opens Hero select), OPTIONS, CREDITS, QUIT |
| Build tag | BR (-48, 40), pivot (1,0) | Body small, Dim: "Proof of concept build" |

Enter: the title fades in over 240 ms, then the menu items, 60 ms apart. No logo animation.

Credits (a plain scrolling text screen in the same frame) must list Synty Studios for the POLYGON,
Sidekick, Animation and Interface packs, plus everything Karrowfell's credits already list that is
still in the build (game-icons.net authors under CC BY 3.0, fonts, audio).

### 5.3 Hero select

Background: live. The same battlefield, camera closer, with the selected hero standing at screen
centre-right on the south road, lit from behind by the dawn band and from the front by a tallow
torch.

```
+-----------------------------------------------------------------------------------+
|  CHOOSE A HERO                                                                    |
|                                                                                   |
|  > [icon] KNIGHT-MARSHAL                               ___________________        |
|           Iron Domain, Strike Form                    |  KNIGHT-MARSHAL            |
|    [lock] GRAVECALLER                (hero            |  OPEN FROM THE START       |
|           Locked                      model)          |  [Iron Domain][Strike Form]|
|    [lock] CINDER APOSTATE                             |  RULE                      |
|           Locked                                      |  Every third Strike repeats|
|    [lock] WINTER HUNTRESS                             |  STARTS WITH  [##] [##]    |
|           Locked                                      |___________________         |
|                                                          BEGIN THE MARCH           |
|  [ENTER] SELECT  [ESC] BACK                                                        |
+-----------------------------------------------------------------------------------+
```

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Title | TL (160, -96), pivot (0,1) | H1, Bone: "CHOOSE A HERO" |
| Roster row n (n = 0..3) | ML (160, 190 - 104 x n), pivot (0,0.5), 520 x 88 | Under the cursor: flat Ink raised at 80% behind the row |
| Row tile | x = 0, 72 x 72 | Open hero: SLOT_BACK (Ink 85%), the hero's first skill icon 48 px Bone, SLOT_FRAME 80 px iron ramp. Locked: SLOT_BACK at 50%, IC_LOCK 36 px Dim, SLOT_FRAME at 35% |
| Row name | x = 96, upper | H3. Open: Bone (Brass when selected). Locked: Dim (Ash when selected) |
| Row line | x = 96, lower | Body small, Ash. Open: "Iron Domain, Strike Form". Locked: "Locked" |
| Pennant | 36 px left of the tile | IC_PENNANT, Brass, on the selected row |
| Detail top bracket | MR (-160, 250), pivot (1,0.5), 560 x 70 | BRACKET_TOP, iron ramp |
| Detail name | MR (-160, 196), pivot (1,0.5), box 560 x 50, left-aligned inside | H2, Bone |
| Detail status | 34 px below | Label. Open: Brass, "OPEN FROM THE START". Locked: Ash, "LOCKED" |
| Detail chips | 50 px below | Chips: Domain mark + "Iron Domain"; Form mark + "Strike Form". A hero with two Domains gets two Domain chips |
| "RULE" head | 56 px below | Label, Ash. Open heroes only |
| Rule text | 30 px below, box 560 x 60 | Body, Bone |
| "STARTS WITH" head | 70 px below | Label, Ash. Open heroes only |
| Starting skills | 44 px below | 56 px slots (SLOT_BACK, icon, SLOT_FRAME), 10 px apart, each with its name in Body small under it |
| "HOW TO UNLOCK" head (locked only, replaces RULE and STARTS WITH) | 56 px below the chips | Label, Ash |
| Unlock line (locked only) | 30 px below | Body, Bone |
| Detail bottom bracket | MR (-160, -150), 560 x 70 | BRACKET_BOT, iron ramp |
| Primary action | MR (-160, -210), pivot (1,0.5) | Menu list item, right-aligned. Open: "BEGIN THE MARCH". Locked: "LOCKED" in Dim, not selectable |
| Objective stepper (POC only) | MR (-160, -262), pivot (1,0.5), box 420 x 30 | Label, Ash: "OBJECTIVE", then a stepper (5.5): "Hold the Field" / "Break the Gate". It lets the owner try both battle types (MAP_SPEC 8); it is a test control, not part of the final screen |

The detail column has its own scrim: FADE_H flipped in X, stretched to 760 x 1080 at the right
edge, tint Ink at 80%.

Hero data for the POC (from concepts v3, 2.3):

| Hero | State | Chips | Rule line shown | Unlock line shown |
|---|---|---|---|---|
| Knight-Marshal | Open, playable | Blood Domain, Storm Domain (what the POC build starts with; the design's Iron tag returns when an Iron skill exists) | (hidden: the rule is not implemented in the POC) | (none) |
| Gravecaller | Locked | Bone Domain, Summon Form | (hidden while locked) | "Annex your first Pale Court region." |
| Cinder Apostate | Locked | Ash Domain, Blood Domain | (hidden while locked) | "Annex your first Cinder Host region." |
| Winter Huntress | Locked | Frost Domain, Projectile Form | (hidden while locked) | "Complete her challenge." |

Notes for the engineer and owner:

- "STARTS WITH" must show what the POC build really starts with. In `RuneTest` that is Riving Arc
  and Stormstep, which are Blood and Storm skills, while the design tags the Knight-Marshal as Iron.
  Until an Iron skill exists the screen will say "Iron Domain" above two non-Iron skills. Either
  accept that for the POC or show the chips as "Blood Domain, Storm Domain" for now. The owner's call
  (question 4 in the README).
- "Every third Strike repeats" should only be shown if the POC implements it. If it does not, the
  RULE block is left out, not faked.
- Rules for locked heroes are hidden on purpose: the Gravecaller's rule in v3 depends on the raised
  dead, which the owner dropped, and the Bone Domain is an open question in the hub.
- The Winter Huntress's challenge has no name in the design yet, hence the vague line.
- Locked heroes on the battlefield: a still silhouette (the model drawn in flat `#14181D` with no
  lighting). Presets chosen 2026-11-16 from the line-up render `docs/shots/preview/sorcerers.png`:
  - Gravecaller: `SidekickCharacters/Characters/FantasySorcerers/FantasySorcerers_05/FantasySorcerers_05.prefab`
    (tall pointed hood, long robe, spectral hands behind the shoulders: the clearest "caller of the
    dead" outline).
  - Cinder Apostate: `SidekickCharacters/Characters/FantasySorcerers/FantasySorcerers_06/FantasySorcerers_06.prefab`
    (pointed cowl, heavy belted robe, a book at the hip: a lapsed priest).
  - Winter Huntress: `SidekickCharacters/Characters/FantasySorcerers/FantasySorcerers_03/FantasySorcerers_03.prefab`
    (hooded and masked, cross-belts, a crook: the nearest thing to a ranger in the packs we own).
  These are stand-ins for a silhouette only. In colour they are too bright and too playful for this
  game (green hands, orange robes, owls), so they must stay as flat silhouettes until real hero
  builds exist. If the silhouettes read poorly, show no model for locked heroes; the roster and
  detail column already carry the screen.
- The Knight-Marshal is `SidekickCharacters/Characters/FantasyKnights/FantasyKnights_03/FantasyKnights_03.prefab`
  (crowned great helm, closed face, tabard): the only knight preset that reads as a commander
  rather than a brawler. The captain in the Break the Gate objective is
  `SidekickCharacters/Characters/FantasySkeletons/FantasySkeletons_02/FantasySkeletons_02.prefab`
  (the sun-halo crown gives him a silhouette the horde does not have).

### 5.4 Pause

Background: the game frozen where it stopped, under a flat Ink scrim at 72%. No blur needed.

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Title | TL (160, -96), pivot (0,1) | H1, Bone: "PAUSED" |
| Province line | TL (160, -166), pivot (0,1) | Label, Ash: "COLD HARROW", then the objective, then the time, 24 px apart |
| Menu | ML (160, 120) downward | RESUME (default), OPTIONS, RESTART THE PROVINCE, QUIT TO TITLE |
| Controls head | ML (160, -150), pivot (0,0.5) | Label, Ash: "CONTROLS" |
| Controls list | ML (160, -184) downward, two columns 260 px apart, 30 px pitch | Key cap, then Body small, Bone. Twelve entries: Move, Camera, Attack, six skills by name, Ultimate, Dodge, Flask, Lock on, Build sheet (TAB) |
| Build | MR (-160, 40), pivot (1,0.5), width 520 | "YOUR BUILD" in Label, Ash; then the Domain rank rows (3.2, without the backing); then the build sheet (3.7) |

RESTART THE PROVINCE and QUIT TO TITLE ask once in place: the item's text changes to "PRESS AGAIN
TO CONFIRM" in Blood for 3 s. No pop-up.

### 5.5 Options

Simple, as asked. Same frame; background is whatever was behind (title scene or frozen game with
the scrim).

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Title | TL (160, -96) | H1, Bone: "OPTIONS" |
| Group head | x = 160 | Label, Ash, 28 px above its first row |
| Row | x = 160, 44 px pitch, width 900 | Under the cursor: flat Ink raised at 80%, and the row label turns Brass |
| Row label | x = 160 | Body, Bone |
| Row value | x = 760, box 300 x 30 | Slider or stepper, below |
| Back | Last item | Menu list item: "BACK" |

Slider (volumes, sensitivity, shake): a 240 x 4 flat track (Iron dark), a Bone fill, a 14 px Bone
diamond as the handle (Brass on the selected row), and the value as a percentage in Number, 16 px to
the right. Left/right change it by one step.

Stepper (on/off, display mode, resolution, quality): the value in Body, Bone, centred in a 220 px
box, with CHEVRON at 16 px on each side (the left one mirrored), Iron, Brass on the selected row.

Rows (Karrowfell's list minus the Toll row, plus the card legend):

- SOUND: Master volume, Music volume, Effects volume
- CAMERA: Sensitivity, Invert Y, Camera shake
- DISPLAY: Display mode, Resolution, VSync, Quality
- GAME: Damage numbers, Reduce motion, Card legend

### 5.6 Province result

Shown when the objective is met ("won") or the hero dies ("fell"). Background: the game frozen;
when the hero fell, the picture is desaturated to grey over 1 s first (Karrowfell's `GreyOut`).
Flat Ink scrim at 86%.

```
+-----------------------------------------------------------------------------------+
|  PROVINCE TAKEN                                                                   |
|  COLD HARROW IS YOURS                                                             |
|  Knight-Marshal, Hold the Field                                                   |
|  -------------<>                                                                  |
|  TIME                 3:30    DAMAGE BY SKILL                 YOUR BUILD          |
|  LEVEL REACHED          14    [#] RIVING ARC   [=======] 41%  [o] BLOOD |||:||.. 5|
|  ENEMIES SLAIN         612    [#] SKYBREAKER   [=====  ] 27%  [o] STORM ||.:.... 2|
|  ELITES SLAIN            2    [#] MAELSTROM    [===    ] 16%  [key] BLOODPRICE    |
|  HIGHEST HIT         1,840    [#] THUNDER L.   [==     ] 9%   [#] RIVING ARC  L5  |
|  TOTAL DAMAGE      212,400    ...                                 Echo, Sundering |
|  DAMAGE TAKEN          930                                    [#] SKYBREAKER  L3  |
|  FLASKS USED             1                                        Lingering       |
|                                                                                   |
|  > MARCH AGAIN     CHANGE HERO     QUIT TO TITLE                                  |
+-----------------------------------------------------------------------------------+
```

| Element | Anchor, pos, size | Sprite / style |
|---|---|---|
| Kind line | TL (160, -84), pivot (0,1) | Label. Won: Brass, "PROVINCE TAKEN". Fell: Ash, "THE MARCH ENDS HERE" |
| Title | TL (160, -112), pivot (0,1), box 1400 x 70 | H1. Won: Brass, "COLD HARROW IS YOURS". Fell: Bone, "YOU FELL AT COLD HARROW" |
| Sub-line | TL (160, -186), pivot (0,1) | Body small, Ash: hero name, then the objective name |
| Rule | TL (160, -226), pivot (0,0.5), 420 x 52 | MENU_RULE_B, tint Iron |
| Stats column | TL (160, -270) downward, 40 px pitch, width 400 | Label in Label, Ash, left; value in Number, Bone, right-aligned at x = 560. Eight rows: Time, Level reached, Enemies slain, Elites slain, Highest hit, Total damage, Damage taken, Flasks used |
| Damage column head | TL (680, -270), pivot (0,1) | Label, Ash: "DAMAGE BY SKILL" |
| Damage row n | TL (680, -310 - 44 x n), width 520 | Skill icon 32 px in SLOT_FRAME at 38 px; name in Label, Bone, at x = 50 (box 170); a flat bar 220 x 8 at x = 230 (track Iron dark; fill Bone, the top row's fill Brass); the share as a percentage in Number at x = 520, right-aligned. Up to seven rows (six skills and the ultimate), largest first; rows under 1% are left out |
| Build column | TR (-160, -270), pivot (1,1), width 440 | "YOUR BUILD" in Label, Ash; Domain rank rows (3.2, no backing); keystone row; then the build sheet rows (3.7) without the panel |
| Emblem (won only) | MR (-380, -40), 620 x 620, behind the build column | EMBLEM, tint Bone at 5% alpha. Static |
| Actions | BL (160, 120), in one row, 300 px apart | Menu list items. Won: MARCH AGAIN (default), CHANGE HERO, QUIT TO TITLE. Fell: the same; the default is MARCH AGAIN |

Entry: the scrim fades in 240 ms; the title 180 ms later; then the three columns together. Numbers
appear at their final value (no count-up). A build of more than six skills with runes can be taller
than the column: the build column then scrolls with the mouse wheel or right stick, with no visible
scroll bar, only a 24 px fade at its bottom edge.

Only statistics the game already tracks should appear. If "Elites slain", "Damage taken" or
"Flasks used" are not tracked in the POC, drop the row rather than show a zero.

Not shown in the POC, although the design has it: "+1 rank in this province's Domain while you hold
it". That belongs to the realm map; putting it here now would promise a system the POC does not have.

---

## 6. Build order and acceptance

Suggested order for phase 2: the iron ramp material and the shared components (2.3, 2.5); the HUD
bottom block (3.5, 3.6); the HUD top (3.1 to 3.4); the level-up cards (4); Title and Hero select;
Pause, Options, Result; damage numbers last.

The UI is done when:

1. With the owner's own first run, they can say what each of three cards will do without asking.
2. No red or green from Synty's bevels is visible anywhere.
3. A screenshot of our Title and of our HUD, set beside Synty's main-menu and ARPG sample scenes,
   would not be mistaken for them: different layout, type, colour and amount of ornament.
4. At 300 enemies the HUD covers no more of the fight than the diagram in section 3 shows, and the
   damage numbers stay under their cap.
5. Every Domain colour on screen has its icon, and its name is in words somewhere on the same screen.
6. Nothing in the interface moves for more than 300 ms except the two idle states.
