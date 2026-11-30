# Menu style guide and the pause screen (Fable, 2026-11-30)

**Design only. Nothing is built. Codex builds it.** No other games were researched for this page.

The owner's call: the RUNES tab is the look. Every menu moves to it. The pause tabs stop being a separate strip
on a different backing, and RUNES stops being a different component from the other three tabs.

**What this is based on.** The built RUNES code (`GMRunesScreen*.cs`, `RuneTabArt.asset`), `runes_tab_design.md`,
`step8a_review_proposals.md` section 3, `screens.tsv`, `layout_audit_before.txt`, and the 1920x1080 captures of
title, options and hero creation. **Not seen:** the RUNES render (the PNG is gone), any pause-tab, map, card or
result capture (the audit run stopped with "Fixture has insufficient skills or held provinces"), and any 1280x720
capture. Sections 2 and 3 must be checked against those captures when they arrive.

**Placeholders.** Skill names, bonus names, stat values and point totals inside the wireframes only show the
layout. The game fills in its real ones. This page adds no rules to the game.

**Units.** All sizes are layout units on a 1920x1080 canvas. The whole window scales by
`min(height / 1080, width / 1920)`, as `GMRunesScreen.Reflow` does, so 1280x720 is every number times 0.667.

---

## 1. The menu style guide

### 1.1 The idea in four lines
- **Cold near-black iron, not brown oak.** Backgrounds are dark, calm and textured at native scale.
- **Grey iron trim on every edge.** Gold appears only where the player is pointing or what is selected.
- **Content carries the colour:** Domain inks, rune stones, skill icons, the lit sword. The frame never competes.
- **No red and no magenta anywhere in a menu,** except on the name or mark of an elite, captain, boss or Lord.

### 1.2 Sprites (exact, from `RuneTabArt.asset`)

| Role | Sprite | Tint (RGB) | Slice multiplier |
|---|---|---|---|
| Window backing | `SPR_DarkFantasyMenus_Box_Large_Parchment_01` | Iron 25, 27, 30 | 2 |
| Window frame | `SPR_DarkFantasyMenus_Frame_Box_Large_04` | IronTrim 117, 121, 127 | 8 |
| Panel backing (inset) | `SPR_DarkFantasyMenus_Frame_Box_Medium_02_Background` | InsetIron 17, 19, 22 | 8 |
| Panel frame | `SPR_DarkFantasyMenus_Frame_Box_Medium_02` | IronTrim | 8 |
| Bar plate (title plates, buttons, tabs, row edges): backing | `..._Frame_Box_Medium_02_Background` | Iron | 18 |
| Bar plate: frame | `..._Frame_Box_Medium_02` | IronTrim (titles), PlateTrim 149, 144, 140 (buttons) | 18 |
| Grain over backing | the Build Sheet's `SPR_Grain` image, tiled, at twice its pixels-per-unit | 48, 51, 56, alpha 62 | inset 18 (window), 10 (panel) |
| Rule line | `SPR_DarkFantasyMenus_Line_Horizontal_02` (rotated for vertical) | 114, 112, 106, alpha 190 | height 6 |
| Round socket: recess | `SPR_DarkFantasy_Ring_Small_12_Background` | 42, 44, 49 | - |
| Round socket: ring | `SPR_DarkFantasy_Ring_Small_12_Variant_01` | IronTrim (61, 63, 70 when nothing is owned) | - |
| Round focus ring | `SPR_DarkFantasyMenus_Frame_Ring_07` | Gold | - |
| Pip (levels, list marks) | `SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01` | Gold when filled, 61, 63, 70 when empty | - |
| Shade behind a window | `SPR_DarkFantasyMenus_Menu_Gradient_Vignette_01`, full screen | 8, 10, 14, alpha 239 | - |

Painted rail depths at these multipliers (the art has clear margins): **window 20, panel 12, bar plate 5.** Text
padding is measured from the painted rail, not from the rectangle.

Note for Codex: the request named `SPR_DarkFantasyMenus_Box_01` as the iron. The built RUNES page does not use it;
its iron is the parchment box tinted near-black, as in the table. Use the table. `Box_01` stays only where a
screen needs a plain row inset smaller than a panel (see 1.7).

**Retired from menus:** the oak tint (72, 45, 26), `Frame_Bar_Large_05` buttons and tabs, `Frame_Box_Large_05` /
`_06`, the crest rail and shield (`Shield_01`, the red bar), `Frame_Arch_Large_01`, `Menu_Item_02`, the "Basic"
buttons, the red slider and toggle fills, and the `GlowPatches` warm grain. One helper builds every window, panel,
title plate and button, so no screen carries its own copy (RUNES included).

### 1.3 Window, panel, inset
- **Window** = shade, backing, grain, frame. Three sizes only:
  - **Large 1800 x 984:** pause, RUNES, hero creation.
  - **Medium 1100 x 760:** options, credits, results, defeat report.
  - **Small 760 x 380:** dialogs. It grows in height for a third line, never in width.
- **Panel** = a section inside a window: panel backing, grain, panel frame. Panels never nest more than once (a
  panel may hold one detail panel, as DOMAIN POINTS holds its detail box).
- **Outer margin** 54 from the window edge to the first panel. **Column gap** 20. **Stacked panel gap** 8.
- **Large window columns:** left 1018 (x 54 to 1072), right 654 (x 1092 to 1746). The right column is always the
  "what am I pointing at" panel.
- **Header band** y 16 to 92. **Tab rail** y 93 to 151 (pause only; other windows put one rule line at y 93).
  **Body** y 156 to 888 (112 to 888 with no tab rail). **Footer rule** y 897. **Footer buttons** y 904, height 58.

### 1.4 Title plates and section headers
- **Window title plate:** bar plate, IronTrim, at x 54, y 16, height 76, width = text + 2 x 40. Text centred,
  Pirata One, 37, capitals ("PAUSED", "RUNES", "OPTIONS").
- **Panel title plate:** bar plate, IronTrim, at x 25, y 11 inside its panel, height 69, width = text + 2 x 40.
  Pirata One, 30, capitals, centred. Content starts at y 76 or lower.
- **Section caption** (inside a panel, no plate): capitals, Markazi, 24, Bronze, with a rule line running from the
  end of the word to the panel's right padding. Used for "BODY", "FACE AND HAIR", "ATTACK", "You have now".
- A title plate never sits on the window frame or overlaps a rail. It is always fully inside its parent.

### 1.5 Buttons
One button: the bar plate, height 58, label Markazi 24 in capitals, centred, with 26 side inset. Width = the
longest label in its group + 2 x 40, and all buttons in one group share it (222 for RESUME / OPTIONS, 270 for
QUIT TO TITLE, 204 for BACK).

| State | Frame tint | Backing | Label |
|---|---|---|---|
| Normal | PlateTrim 149, 144, 140 | Iron | Parchment |
| Hover or focus | a second copy of the frame in Gold on top | Iron | Parchment |
| Pressed | Bronze 185, 140, 88 | InsetIron | Parchment, moved down 2 |
| Disabled | 86, 85, 86 | InsetIron | Muted at 60% alpha |
| Selected (a held choice, a tab, a toggle half) | Gold, stays on | Iron | Parchment |

- **Main button** (BEGIN THE MARCH, CONTINUE, ATTACK): the same plate at height 72 with the Gold frame always on
  and label 27. Never a red plate.
- A disabled button always has a hover line saying why ("Needs a rune in both sockets.").
- Hover and focus look the same, so mouse, keyboard and controller share one cue.

### 1.6 Tabs (part of the frame)
The owned packs have no tab sprite, and loose buttons above a panel are what the owner rejected. So the tabs live
**inside a crossbar of the window itself**:

- **The tab rail** is one bar plate (InsetIron backing, IronTrim frame) running the full inner width, x 54 to
  1746, y 93 to 151. It replaces the header rule line, so it reads as the frame's own crossbar. The body panels
  start 5 below it.
- **Cells** sit in the rail from the left: a key cap, four cells of 260, a key cap. Thin vertical rule lines
  divide the cells. Labels are Pirata One 30 in capitals, the same as panel title plates.
- **Not selected:** no plate, label in Muted.
- **Hover or focus:** a bar plate in IronTrim appears in the cell, label Parchment.
- **Selected:** the cell is a bar plate with the Gold frame (the same plate as a panel title), label Parchment.
  Because it is the same plate as the titles below it, the open tab looks like the title of the page.
- **Key caps** at each end: a 58 x 58 bar plate, PlateTrim, with "Q" and "E" in Markazi 24. With a controller they
  read "LB" and "RB".
- The rail is never used for anything but tabs. A window with no tabs has the rule line instead.

### 1.7 Lists and rows
- **Row height 74** when the row has its own edge (text 32 high + 2 x (16 padding + 5 rail)), as the DOMAIN POINTS
  rows. **Row height 60** when rows share one panel and have no edge of their own (options, hero creation).
- A row is: icon (31, or a 64 socket for a main item), label, then the value right-aligned to the panel padding.
- **Hover or focus:** a bar-plate frame at IronTrim 65% alpha over the row (built: `GMRunesScreen.Domains`).
  **Selected:** the same frame in Gold.
- Rows are divided by spacing, not by lines. A rule line appears only between groups.
- **Bars** (Domain points): rail 11 high tinted 51, 51, 57; fill in the Domain ink; notches 8 x 19 in IronTrim.
- **Long lists scroll inside their own panel** with a `RectMask2D`, padded 34 x 29 from the panel edge. The window
  never scrolls and the footer never moves.
- **Tiles** (skills, bonuses): a panel with a round socket for the icon. Empty = the recess with the 61, 63, 70
  ring and the word for it in Muted ("Empty slot").

### 1.8 Tooltips
- A panel (panel backing + grain + panel frame), at most 592 wide, text padded 34 x 27. Title line in capitals
  (Domain ink when it names a Domain thing, else Parchment), then body lines at 24.
- At most five short lines. The last line is the action ("Click to pick it up."), left out when nothing can be done.
- It sits beside the pointer, at least 16 inside the window, and never covers the thing it describes.
- **In a large window the right column is the tooltip.** Floating cards are for the map, the battle HUD and the
  small RUNES card only.
- No oak tint and no Domain-tinted tooltip backing: the Domain shows in the title ink and the icon.

### 1.9 Sliders, toggles, dropdowns (options)
The owned settings-row prefabs stay for their behaviour, re-skinned:
- **Option row:** height 60, no plate behind the label. Label left in Parchment 27, control in a 420-wide column on
  the right, value text right of the control in a 120-wide box.
- **Slider:** rail = the pack's slider rail tinted 51, 51, 57; fill tinted Bronze; handle = the diamond pip at 36,
  PlateTrim, Gold on hover, focus and drag. **The value ("80%") is a label to the right of the rail, not on the
  handle.** Step arrows are the pack's arrow sprites in PlateTrim, Gold on hover.
- **Toggle:** two half-buttons side by side in one 420 x 58 group, "ON" and "OFF". The chosen half is a bar plate
  with the Gold frame, the other half is text only in Muted. No red fill and no centre ornament.
- **Dropdown** (none exists yet; for resolution or language later): closed = a button with the value and the
  pack's down arrow at its right end. Open = a panel under it, rows of 60, hover frame as 1.7, a Gold pip beside
  the current value. It opens upward if it would leave the window.
- **Picker** (hero creation, Sigil cycle): two arrow buttons (58 x 58 bar plates with the pack's arrow sprite) and
  the value as plain text between them, with no plate behind the value.
- **Text input** (hero name): a 74-high bar plate, InsetIron backing, PlateTrim frame, Gold frame while typing,
  text Parchment 27 with 16 padding inside the rail.

### 1.10 Dialogs
- Small window (760 x 380) centred on a full-screen shade. Title plate at the top, one or two lines of body text
  centred at 27, then two buttons centred with a 20 gap.
- **The safe choice is on the left and holds focus.** Esc and B choose it.
- The button says what it does ("QUIT TO TITLE", "KEEP PLAYING"), never "Yes" or "OK" alone.
- One dialog at a time. A dialog never opens over another dialog.

### 1.11 Text

Two fonts in menus: **Pirata One** for window titles, panel titles and tabs only. **Markazi** for everything else.
LT Museum leaves the menus (it stays wherever the battle HUD uses it for numbers).

| Style | Font | 1080p | 720p | Colour |
|---|---|---|---|---|
| Window title | Pirata One, capitals | 37 | 25 | Parchment |
| Panel title, tab | Pirata One, capitals | 30 | 20 | Parchment (Muted for an unselected tab) |
| Body | Markazi | 27 | 18 | Parchment |
| Row label | Markazi | 27 | 18 | Muted |
| Value | Markazi | 27 | 18 | Parchment |
| Caption, button, tooltip body, count | Markazi | 24 | 16 | Bronze (captions), Parchment (the rest) |

- **Nothing is smaller than 24 units (16 px at 720p).** Set the auto-size floor to 24, not 16. Text that does not
  fit wraps or its box grows. The built RUNES tooltip is 23: raise it to 24.
- Every label box is sized for its longest real string plus 16 padding on each side inside the painted rail.
- Capitals are for titles, tabs, buttons and captions. Sentences are in sentence case.

| Colour | RGB | Use |
|---|---|---|
| Parchment | 241, 227, 194 | titles, body, values |
| Muted | 189, 183, 170 | row labels, hints, "Empty slot", unselected tabs |
| Bronze | 185, 140, 88 | captions, pressed frame |
| Gold | 242, 194, 90 | hover, focus, selected, "Preview", "Mastered", earned bonus names |
| Positive | 143, 214, 166 (soft green) | a number that is better than its base |
| Negative | 229, 218, 192 (pale bone) | a number that is worse, **always with the pack's down arrow and a word** ("lose", "less") |
| IronTrim / PlateTrim | 117, 121, 127 / 149, 144, 140 | frames |

Negative is never red. A loss is told by the arrow and the word, so it also reads without colour.

**Rim and highlight.** The only light on the frame is the Gold copy of a frame on hover or selection, and the
round Gold ring on sockets. No outer glows on panels. Lit content (the sword, a stone's sheen, a skill icon) is
the brightest thing in its panel. A "new" item shimmers softly until pointed at once, as the runes do.

**Domain inks** (text, icon tint and bar fill on iron, from `GMRunesScreen.DomainInk`):

| Domain | RGB | Never |
|---|---|---|
| Frost | 143, 215, 255 | - |
| Hex | 177, 141, 247 | pink or magenta |
| Blood | 218, 141, 163 | the elite red |
| Bone | 242, 230, 196 | - |

A Domain is always shown by **ink and icon together.** Menus use these inks, not `GMUIStyle.DomainColor`, so the
same Domain is the same colour on every menu. If Ash and Iron still appear on a menu, Codex reports where; they
have no ink in this table.

### 1.12 Spacing
- Base step 8. Text padding 16 from the painted rail on every side (the audit's rule). Icon to label gap 14.
- Title plate to first content row: 7 or more. Between a group caption and its first row: 8.
- Nothing touches or overlaps a frame, a rail or a neighbour. Two labels on one line keep 16 between them.
- One instruction line per window at most (the hint line). Everything else is a label on its control.

---

## 2. The pause screen

One Large window with four tabs: **SKILLS / STATS / DOMAINS / RUNES.** One frame, one header, one tab rail, one
footer, built once. Each tab only fills the body (y 156 to 888). RUNES is the existing RUNES content placed in
that body: its own frame, header, tabs and footer copy in `GMRunesScreen.BuildLayout` goes away.

### 2.1 What never changes between tabs
- **Shade:** the dimmed battle behind the window. The skill belt stays visible and does nothing while paused.
- **Header:** the "PAUSED" title plate, then one Muted line at x 294: hero name, province, battle time, level
  ("Aldren · Cold Harrow · 3:42 · Level 6").
- **Tab rail:** as 1.6.
- **Footer:** RESUME (x 54, 222 wide) and OPTIONS (x 291, 222 wide) on the left. **QUIT TO TITLE alone on the
  right** (x 1476, 270 wide), away from Resume. Between them, one centred Muted line at 24:
  "Esc: resume     Q / E: change tab".
- **Left column** is the list. **Right column** is the detail of what is pointed at or focused. No floating
  tooltips on SKILLS, STATS or DOMAINS.

### 2.2 Keys and navigation

| Action | Mouse | Keyboard | Controller |
|---|---|---|---|
| Pause (opens SKILLS) | - | Esc | Start |
| Resume, from any tab | RESUME | Esc | B or Start |
| Previous / next tab | click the tab | Q / E | LB / RB |
| Straight to a tab | click | 1 2 3 4 | - |
| Move inside a tab | point | arrows or W A S D | D-pad or left stick |
| Read a thing | point at it | focus it | focus it |
| Scroll the right panel | wheel over it | Page Up / Page Down | right stick |
| Footer | click | Down from the bottom row, then Left / Right | the same |

- On opening a tab, focus sits on its first item, so the right panel is never blank when something exists.
- The tab rail is not in the arrow-key path. Q / E and LB / RB own it.
- While paused these keys belong to the menu only. The press that closes the menu never reaches the battle.
- **OPTIONS** opens the Options window (section 3) over the pause window. BACK returns to the tab the player left.
- **QUIT TO TITLE** opens a dialog (1.10): title "QUIT TO TITLE", buttons **KEEP PLAYING** (left, focused) and
  **QUIT TO TITLE**. Codex writes the one body line from what the save code really does with the battle in
  progress, in plain words, and reports the line. Today there is no confirmation at all (owner question 2).

### 2.3 The highlight clears on resume
**Looking is not choosing, and nothing looked at survives the menu.** On every way out of a tab (Esc, RESUME, B,
Start, a tab change, opening Options, the quit dialog) the game:
- clears the focused and hovered item and its Gold frame or ring;
- clears the highlight on all six belt sockets in the battle HUD;
- removes the RUNES preview glow, so the blade shows only the socketed runes;
- hides the RUNES tooltip card and empties the hover state of the right panel;
- drops menu focus in the EventSystem.

Test, with mouse, with keyboard and with a controller: pause, point at a skill, leave the pointer still, resume.
On the first frame of battle no belt socket is lit or enlarged. Repeat from each tab, after a tab change, and
after Options and back. On RUNES: point at a Blood stone, resume, and the Knight's sword shows its real glow.

### 2.4 SKILLS

```
+--------------------------------------------------------------------------------------------+
| [ PAUSED ]   Aldren · Cold Harrow · 3:42 · Level 6                                         |
| [Q][ SKILLS ]|  STATS  | DOMAINS |  RUNES  |[E]---------------------------------------------|
| +---------------------------------------------------+  +--------------------------------+  |
| | (O) GREATSWORD                                    |  | [ GRAVE QUAKE ]         Bone   |  |
| |     Swings every 1.2 s · Hits 2 foes              |  |                                |  |
| +---------------------------------------------------+  | Slams the ground. Hurts and    |  |
| +------------------------+ +------------------------+  | staggers every foe around you. |  |
| | (O) Rime Sweep         | | (O) Grave Quake        |  |                                |  |
| |     <> <> ..           | |     <> .. ..           |  | WHEN IT FIRES ---------------- |  |
| |     Swings every 3.5 s | |     Slams every 3.5 s  |  | When 4 foes are close          |  |
| +------------------------+ +------------------------+  |                                |  |
| +------------------------+ +------------------------+  | NUMBERS ---------------------- |  |
| | (O) Bonebreaker        | | (O) Red Harvest        |  | Damage                     48  |  |
| |     <> .. ..           | |     <> <> <>  Mastered |  | Reach                   3.5 m  |  |
| |     Kicks every 2.2 s  | |     Fires after 12 kills| | Level                 1 of 3   |  |
| +------------------------+ +------------------------+  |                                |  |
| +------------------------+ +------------------------+  | MASTERY ---------------------- |  |
| | ( ) Empty slot         | | ( ) Empty slot         |  | Aftershock: a second, wider    |  |
| +------------------------+ +------------------------+  | quake.                         |  |
|--------------------------------------------------------------------------------------------|
| [ RESUME ] [ OPTIONS ]        Esc: resume     Q / E: change tab         [ QUIT TO TITLE ]  |
+--------------------------------------------------------------------------------------------+
```

- **Left, top: the weapon row,** one panel 1018 x 112. A 80 socket with the greatsword icon, "GREATSWORD" in
  Parchment 27, and one Muted line with its real attack facts. The sword is fixed, so the row has no change control.
- **Left, below: six belt tiles,** two columns of 505 with an 8 gap, three rows of 196 with 8 gaps (112 + 8 + 604
  = 724 of the 732 body). Tile order matches the belt, left to right, top to bottom. Each tile: a 96 socket with
  the skill icon, the name in Parchment 27, a row of level pips (Gold filled, dark empty), and one Muted line
  saying how it fires ("Swings every 3.5 s", "Fires after 12 kills"). "Mastered" in Gold sits at the right of the
  pip row when earned. The skill's Domain shows as its ink on the socket ring.
- **Right: the detail** of the focused tile. A panel title plate with the skill name, the Domain name in its ink
  at the top right, then one or two plain sentences, then captions: WHEN IT FIRES, NUMBERS (label left in Muted,
  value right in Parchment), MASTERY. "Level 1 of 3" is a plain fact, not a teaser: the panel says what the skill
  does now, and under MASTERY what mastery gives. It never prints "at rank 3 you get".
- The old "Runes" line in the skill detail is gone: "rune" now means the sword stones only.
- **Hover:** Gold frame on the tile; the right panel shows it. Pointing at the weapon row shows the sword's detail.
- **Nothing pointed at:** the right panel shows the first skill, or the greatsword when there are no skills.
- **Empty states:** an empty slot is a tile at the same size with the dark recess and "Empty slot" in Muted, and
  its detail reads "Empty slot. Choose a skill when you level up." With no skills at all, six such tiles and the
  greatsword's detail on the right.
- **720p:** tiles 337 x 131, sockets 64, the Muted line 18 px. The longest fire line ("Fires when 4 foes are
  close") wraps to two lines inside the tile rather than shrinking. Long detail text scrolls inside the right panel.

### 2.5 STATS

```
+--------------------------------------------------------------------------------------------+
| [ PAUSED ]   Aldren · Cold Harrow · 3:42 · Level 6                                         |
| [Q]| SKILLS |[ STATS ]| DOMAINS |  RUNES  |[E]----------------------------------------------|
| +------------------------+ +------------------------+  +--------------------------------+  |
| | [ ATTACK ]             | | [ SURVIVAL ]           |  | [ DAMAGE ]              +35%   |  |
| | Damage            +35% | | Life               140 |  |                                |  |
| | Attack speed      +10% | | Flasks               2 |  | How much harder every hit      |  |
| | Critical hit chance 10%| | Damage taken       -8% |  | lands.                         |  |
| | Area              +15% | | Life steal          2% |  |                                |  |
| | Foes per swing       2 | |                        |  | WHERE IT COMES FROM ---------- |  |
| | Reach            2.2 m | |                        |  | Level 6                  +10%  |  |
| +------------------------+ +------------------------+  | Heavy Hand               +10%  |  |
| +---------------------------------------------------+  | Blood Domain             +15%  |  |
| | [ BONUSES ]                                     ^ |  |                                |  |
| | (o) Heavy Hand            (o) Thick Hide          |  |                                |  |
| | (o) Keystone name         (o) Shrine gift: Fury   |  |                                |  |
| |                               Until the battle  v |  |                                |  |
| +---------------------------------------------------+  +--------------------------------+  |
|--------------------------------------------------------------------------------------------|
| [ RESUME ] [ OPTIONS ]        Esc: resume     Q / E: change tab         [ QUIT TO TITLE ]  |
+--------------------------------------------------------------------------------------------+
```

- **Left, top: two panels,** ATTACK and SURVIVAL, each 505 x 428. Rows of 56 with no edge of their own: label left
  in Muted, value right in Parchment. Rows are the game's real stats. Rows the Knight cannot have (projectiles)
  are not drawn.
- **Value colour:** Parchment at its base value, Positive when better than base, Negative with the down arrow when
  worse. "Better" follows the stat: less Damage taken is better.
- **Left, bottom: BONUSES,** one panel 1018 x 296, two columns of entries: a 48 socket with the icon and the name.
  It holds passives, the keystone and shrine gifts. A shrine gift carries "Until the battle ends" in Muted under
  its name. This panel scrolls inside itself when the list is long.
- **Right: the detail** of the focused row or bonus. For a stat: the name plate, the value, one plain sentence,
  then WHERE IT COMES FROM as label-and-value rows (level, passive, keystone, Domain bonus, shrine gift). There
  are no items now, so no gear line. For a bonus: its name, one or two plain sentences, and how long it lasts.
- **Nothing pointed at:** the first ATTACK row.
- **Empty states:** a stat with nothing added shows "Nothing adds to this yet." under the caption. BONUSES with
  nothing in it shows one Muted line: "No bonuses yet. Level-up cards and shrines give them."
- **720p:** rows 37, text 18 px. Both stat panels fit without scrolling. BONUSES shows two rows of entries and
  scrolls for more. The longest stat label ("Critical hit chance") and its value keep 16 between them at 337 wide;
  if a longer real label appears it wraps to two lines and the row grows.

### 2.6 DOMAINS

```
+--------------------------------------------------------------------------------------------+
| [ PAUSED ]   Aldren · Cold Harrow · 3:42 · Level 6                                         |
| [Q]| SKILLS |  STATS  |[ DOMAINS ]|  RUNES  |[E]--------------------------------------------|
| +---------------------------------------------------+  +--------------------------------+  |
| | (O) FROST    5 points      [#####|-----|-----]    |  | [ FROST ]             5 points |  |
| |     Earned: Deep Chill     Next: Shatter, 1 more  |  |                                |  |
| +---------------------------------------------------+  | YOU HAVE NOW ----------------- |  |
| +---------------------------------------------------+  | Deep Chill                     |  |
| | (O) HEX      2 points      [##---|-----|-----]    |  |   (its full effect)            |  |
| |     Next: (name), 1 more point                    |  |                                |  |
| +---------------------------------------------------+  | NEXT ------------------------- |  |
| +---------------------------------------------------+  | Shatter      1 more Frost point |  |
| | (O) BLOOD    0 points      [-----|-----|-----]    |  |   (its full effect)            |  |
| |     Next: (name), 3 more points                   |  |                                |  |
| +---------------------------------------------------+  | LATER ------------------------ |  |
| +---------------------------------------------------+  | Long Winter                    |  |
| | (O) BONE     3 points      [###--|-----|-----]    |  |   (its full effect)            |  |
| |     Earned: (name)         Next: (name), 3 more   |  |                                |  |
| +---------------------------------------------------+  | POINTS COME FROM ------------- |  |
|                                                        | Your sword              2      |  |
|                                                        | (each other real source)  3    |  |
|                                                        +--------------------------------+  |
|--------------------------------------------------------------------------------------------|
| [ RESUME ] [ OPTIONS ]        Esc: resume     Q / E: change tab         [ QUIT TO TITLE ]  |
+--------------------------------------------------------------------------------------------+
```

- **Left: four panels,** always in the order Frost, Hex, Blood, Bone, each 1018 x 177 with 8 gaps (732 in all).
  Line 1: a 80 socket with the Domain icon in its ink, the name in its ink (Pirata One 30), "5 points" in
  Parchment, then the bar (the same `GMDomainCounter` widget as RUNES, 380 wide here). Line 2 in Markazi 24:
  "Earned:" with the earned bonus names in Gold, and "Next:" with the next name and "1 more point" in Muted.
- **Right: the detail** of the focused Domain, the same content and words as the RUNES detail box: YOU HAVE NOW,
  NEXT, and here also LATER (the bonuses after the next one, by name and effect, with no point numbers on them)
  and POINTS COME FROM (one row per real source with its points, read from the same data as the campaign map's
  Domain sources). It scrolls inside itself.
- Fixed lines, as on RUNES: "Every Frost bonus is yours." and "Frost is full. More Frost points add nothing."
- Looking never awards anything. The old "Domain bonuses" pop-up (`GMDomainLedger` on pause) is removed: this tab
  is that sheet.
- **Nothing pointed at:** the Domain with the most points; on a tie, the first in the order.
- **Empty states:** a Domain with 0 points keeps its row, with an empty bar and "Next: (name), 3 more points". Its
  detail shows NEXT and LATER, and under POINTS COME FROM: "Nothing gives Blood points yet."
- **720p:** panels 679 x 118, bar 253 wide. Line 2 wraps to two lines when both "Earned" and "Next" are long;
  the panel height allows it (two 16 px lines under a 53 px socket). The detail scrolls.

### 2.7 RUNES (read-only)

```
+--------------------------------------------------------------------------------------------+
| [ PAUSED ]   Aldren · Cold Harrow · 3:42 · Level 6                                         |
| [Q]| SKILLS |  STATS  | DOMAINS |[ RUNES ]|[E]----------------------------------------------|
| +---------------------------------------------------+  +--------------------------------+  |
| | [ YOUR GREATSWORD ]  Dark knight's greatsword     |  | [ DOMAIN POINTS ]              |  |
| |                                                   |  | (i) Frost  5 [#####|----|----] |  |
| |  o=[+]=<:::::::: glacier blue ~ violet ::::::::>  |  | (i) Hex    2 [##---|----|----] |  |
| |              |                        |           |  | (i) Blood  0 [-----|----|----] |  |
| |          ( stone )                ( stone )       |  | (i) Bone   3 [###--|----|----] |  |
| |         HILT SOCKET              TIP SOCKET       |  | Your sword adds:               |  |
| |      Greater Frost Rune        Lesser Hex Rune    |  |   2 Frost, 1 Hex               |  |
| |        2 Frost points            1 Hex point      |  | +----------------------------+ |  |
| +---------------------------------------------------+  | | FROST            5 points  | |  |
| +---------------------------------------------------+  | | You have now               | |  |
| | [ RUNE POUCH ]                                    |  | |   Deep Chill               | |  |
| |   FROST         HEX          BLOOD        BONE    |  | | Next                       | |  |
| | (o)(O)(@)    (o)(O)(@)    (o)(O)(@)    (o)(O)(@)  |  | |   Shatter                  | |  |
| |  2  1          1                        3  1      |  | |   1 more Frost point       | |  |
| +---------------------------------------------------+  | +----------------------------+ |  |
| You can change runes on        +-------------------+   +--------------------------------+  |
| the campaign map.              | (rune card)       |                                       |
|--------------------------------------------------------------------------------------------|
| [ RESUME ] [ OPTIONS ]        Esc: resume     Q / E: change tab         [ QUIT TO TITLE ]  |
+--------------------------------------------------------------------------------------------+
```

- **The content is the built RUNES page, unchanged in place and size:** sword panel y 156 to 558, pouch panel
  y 566 to 776, hint line and rune card y 779 to 894, DOMAIN POINTS panel on the right. Only its host changes.
- **Read-only:** nothing can be picked up, dragged, socketed or removed. SWAP THE TWO is not drawn. The hint line
  reads "You can change runes on the campaign map."
- **Pointing still works:** a pouch stone previews its glow on the blade with the word "Preview", and the right
  panel shows You gain / You lose / You keep, so the player can plan the next change. The rune card leaves out
  its action line.
- **Empty states:** no runes socketed = bare steel and "Empty socket" under each. Empty pouch = the twelve dark
  recesses and the hint line "No runes yet. Lords and treasure chests carry them." The right panel then reads
  "Your sword adds nothing yet." and "Point at a rune to see what it gives."
- **Two changes to the built page:** QUIT TO TITLE moves to the right end of the footer (it sits at x 528 today),
  and the rune card text goes from 23 to 24.
- **720p:** as built (the page scales as one piece). Check that socket captions and the two-line hint keep their
  padding at 18 px and 16 px text.
- **From the campaign map (G)** the same content sits in the same Large window with the "RUNES" title plate, the
  rule line in place of the tab rail, the body starting at y 112, and one footer button, BACK.

### 2.8 Render before build
Side-by-side renders of all four tabs at 1920x1080 and 1280x720 on the real sprites, each in three states (full,
one item pointed at, empty), for the owner's OK. Then player-build captures of the same, checked against the
audit (16 padding, no overlaps), before it ships.

---

## 3. Rules for restyling the other screens

Apply in this order on every screen. **Layout and content stay unless a rule or the audit says otherwise.**

1. **Swap the surfaces.** Every backing becomes the iron window or panel stack of 1.2. Every frame becomes
   `Frame_Box_Large_04` (windows, cards) or `Frame_Box_Medium_02` (panels, plates, buttons) in IronTrim. Remove
   oak tints, parchment-brown, crest rails, shields, red bars, arches and warm glow patches.
2. **One title plate per window, one per panel.** No floating blackletter headings on the scene. A heading that
   was loose text becomes a title plate inside its window.
3. **Buttons, sliders, toggles, pickers, inputs** become the controls of 1.5 and 1.9. Every control has a label.
4. **Remove red and magenta.** Fills, plates and text in red or magenta go to Gold, Bronze or IronTrim. Keep red
   only on the name, mark or health bar of an elite, captain, boss or Lord. Keep magenta only on the enemy enrage.
5. **Fonts and sizes** per 1.11. Replace LT Museum in menus with Markazi. Nothing under 24 units.
6. **Fit.** Size every text box for its longest real string with 16 padding inside the painted rail. Wrap or grow,
   never shrink below the floor, never clip. Then run the layout audit at both sizes: zero violations.
7. **Words.** Plain words, what you get now, no rank-number teasers, no instruction text beyond one hint line.
8. **Check in the player** at 1920x1080 and 1280x720 with captures, per screen, before calling it done.

### Per screen
- **Title.** The menu becomes one iron panel (about 520 x 560) at the left with four buttons stacked, 420 x 72,
  20 apart: NEW GAME, OPTIONS, CREDITS, QUIT (and CONTINUE first when a save exists, as the main button). The
  crest and red bar go. The logo stays as it is in gold blackletter; give its box room so it stops overflowing
  (audit #10, #11). All eleven title violations are labels larger than their boxes: fixed by rule 6.
- **Options.** Medium window, title plate "OPTIONS", one panel of option rows per 1.9, BACK in the footer at the
  left. The same window opens from the title and from pause. The 19 violations are the header box, the row labels
  sitting on small plates, the value on the slider handle and the toggle labels: the 1.9 controls remove all of
  them (no plate behind row labels, value beside the rail, toggle halves sized for their text).
- **Credits.** Medium window, title plate "CREDITS", one scrolling panel, BACK.
- **Hero creation (24 violations in the current capture).** Rebuild it as one Large window; do not patch the
  boxes. What the audit found: the loose "Create Your Hero" heading overflows its box (2); all nine row labels
  overflow 210 x 40 boxes (9); the two section headings overflow 350 x 45 (4); the three slider values overflow
  90 x 40 (3); the five picker values and the name text break the 16 inset of their small plates (6). The new
  layout:
  - Title plate "CREATE YOUR HERO" in the header. Rule line at y 93. Body y 112 to 888.
  - **Left panel, "LOOK"** (1018 wide): caption BODY, then three slider rows (Masculine, Heavy, Muscular);
    caption FACE AND HAIR, then five picker rows (Head, Hair, Beard, Skin tone, Hair colour). Rows of 64. Each
    row: label box 300 x 64 in Muted 27; control column 420; value box 140 x 64 right-aligned ("100%", "1 of 10").
    Picker values are plain text between the two arrow buttons, with no plate, so there is no small inset to
    break. Skin tone and Hair colour show their swatch as a 48 round socket filled with the colour, right of the
    value. 8 rows x 64 + 2 captions x 48 + the 76 title area = 684 of 776.
  - **Right panel, "YOUR KNIGHT"** (654 wide): the live preview on the inset iron, lit from the side so the hero
    is the brightest thing on the screen, with a soft floor glow. No gold arch. Under it the name input (1.9),
    labelled "Name", and one Muted line. The current line talks about gear, which no longer exists; Codex
    replaces it with one true plain line about the starting look, or removes it, and reports the text.
  - **Footer:** BACK and RANDOMISE at the left, **BEGIN THE MARCH** as the main button at the right (Gold frame,
    not the red plate).
  - The red slider fills go to Bronze. The scene stays visible behind the shade.
  - The "loading preview" label sits centred in the preview area in Muted 27.
- **Campaign map panels.** The hero summary, Domain strip, map key and Domain drawer become panels on iron with
  title plates. They float on the map with no shade. Domain chips use the inks of 1.11. The map key and drawer
  keep their content; rows follow 1.7.
- **Province banners and markers.** The small plates become bar plates (IronTrim, Gold when selected). Text 24.
  Red stays only on elite, Lord and Pale Keep marks.
- **Province cards.** The card is a window-style frame (`Frame_Box_Large_04` on iron) with a title plate for the
  province name, panels for its sections, the risk toggles as 1.9 toggles, Previous / Next as arrow buttons with
  "Page 1 of 3" between them, and the action (ATTACK and its variants) as the main button with the Gold frame,
  replacing the borrowed Attack art. A Lord's or elite's name may be red; nothing else on the card is.
- **Tooltips everywhere** (map, belt, cards): the 1.8 panel. The oak-tinted panel and Domain-tinted rims go.
- **Level-up cards and the other pickers** (shrine gift, altar pact, arena wager). Each card is an iron panel with
  the panel frame, a round socket for the icon at the top, the name in Parchment, a kind caption in Bronze, the
  effect in body text, and a bar plate at the bottom for the Domain name in its ink. Hover or focus = the Gold
  frame and a lift of 8; the others stay still. The legendary frame (`Frame_Box_Large_06`) is replaced by the same
  card with the Gold frame always on. No card body is filled with a Domain colour (owner question 1). Tag colours
  that are red or orange-red today (PACT, KEYSTONE in `GMUIStyle.TagColor`) move to Bronze or Gold. The card says
  what the pick gives now. The window title plate ("LEVEL UP", "SHRINE GIFT") sits above the cards on its own.
- **Sigil choice.** A dialog (1.10), widened to fit two Sigils side by side as panels, with TAKE and KEEP labelled
  with the Sigil names.
- **Result screens.** Medium window. Title plate "VICTORY" or "DEFEAT" (both Parchment on iron; the stamp and crest
  go). One panel of result rows (label Muted, value Parchment), the rune finds as a row of sockets with names, and
  CONTINUE as the main button. Defeat is told by the word and a darker shade, not by red. The Lord rune reward
  and the Defeat Report use the same window and buttons.
- **Rune pickup notice.** A bar plate at the HUD's notice position: stone icon, "Found: Lesser Bone Rune", 24.
- **Battle HUD plates.** Only the plates change, not the readouts: the goal plate, the progress frame, the boss
  bar frame, the banner plate and timed notices take the iron backing with IronTrim frames and Parchment text.
  The boss bar fill stays red (it is a boss). The belt, flask and cooldown art are not part of this pass. HUD
  plates stay small and never gain a shade.
- **Loading and Regent ending screens** are not restyled in this pass.

---

## 4. Questions for the owner

1. **Level-up cards: how much Domain colour?**
   - A. Iron cards like every other panel. The Domain shows in the icon ring, the name bar and its ink. Calm, and
     the same look as the menus. (my pick)
   - B. Keep a dark Domain-tinted card body, so four cards read as four colours at a glance. Louder, and the one
     screen that would not match.

2. **QUIT TO TITLE: ask first?** Today one click quits.
   - A. A small dialog with KEEP PLAYING and QUIT TO TITLE. (my pick)
   - B. No dialog; the button's place alone on the right is the only guard.

3. **Title screen: the scene behind the menu.** The menu panel goes to iron either way.
   - A. Keep the bright green-and-blue graveyard scene as it is. The title is the one loud screen. (my pick)
   - B. Darken it with the same shade as the other menus, so the title matches the calm look and the logo and
     menu stand out more.

## Owner answers (2026-11-30)
1. Level-up cards: keep a dark Domain-tinted card body (option B).
2. Quit to title: a small KEEP PLAYING / QUIT TO TITLE dialog (option A).
3. Title screen: keep the bright graveyard scene (option A).
