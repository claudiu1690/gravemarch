# Menu dressing: giving the iron menus character (Fable, 2026-12-01)

**Design only. Nothing is built. Codex builds it.** No other games were researched for this page.

This page adds to `menu_style_and_pause.md`. Every size, panel, font and colour in that guide stays. The iron
windows are right; they are bare. This page says what to hang on them.

**The owner's verdict on the built iron menus:** no icons, no skull, nothing on the main menu; every menu bland;
on RUNES the sword cannot be seen because it is nearly the colour of its panel.

**What I looked at.** The 1920x1080 captures of title, hero creation, pause SKILLS and RUNES, options, quit
dialog, Sigil choice, level-up, victory, Regent result, two Regent captions, the conquest map and the Hoarfell
province card. The sprite sheets for skulls and emblems (all 4), corners and greebles (all 4), dividers, title
plates and banners (page 1), buttons and tabs (page 1), and icon pages 1, 2, 4 and 10. `old_decoration.tsv`.
**Not seen:** pause STATS and DOMAINS, credits, defeat, the pickers (shrine, pact, wager), any 1280x720 capture,
the gradient and glow sprites, and the other 39 icon pages. Sprites I chose by file name without seeing them
are marked **(by name)**: Codex checks each by eye and reports any that looks wrong instead of using it.

**Units** are the style guide's: layout units on a 1920x1080 canvas.

**What went wrong, in one line each**
- The restyle removed the crest, the brackets, the arrows, the brass rule and the warm gradient, and put nothing
  back. Every screen is now rectangles and text.
- No button, tab or stat has an icon, so nothing can be recognised without reading.
- The only warm colour is a thin Gold frame on one button. Everything else is one cold grey.
- The sword and the hero are grey objects on a near-black grey panel with no light on them.

---

## 1. The dressing kit

### 1.1 Four new colours

| Name | RGB | Use |
|---|---|---|
| Ember | 226, 128, 52 | the glow behind a selected item, the spotlight on the sword and hero. Never text, never a frame |
| Brass | 196, 154, 92 | ornate dividers, crest metal, corner ornaments on the title |
| Cloth | 62, 44, 28 (deep umber) | the crest shield fill, the sword's display cloth, the banner behind the hero (owner question 1) |
| Bone | 222, 212, 190 | skull ornaments |

Ember is orange, not red, and it is never used on an enemy name or bar. If any Ember use reads as red in a
capture, lower its red channel until it does not.

**Tinting Synty's painted sprites.** Many greebles are painted with red undersides (arrows, shields, brackets).
A tint multiplies, so red stays reddish. For every painted sprite in this kit Codex uses a greyscale UI material
(or a desaturated copy of the sprite in `Assets/Gravemarch/UI/Art/`), then tints. The check: no pixel of a
dressed menu is redder than Ember unless it belongs to an elite, captain, boss or Lord.

### 1.2 The crest: the March Standard, back in iron

I picked the March Standard over a skull crest. It is the game's own mark (the march, the flag), it was on the
old title and pause, and its parts are neutral steel. Skulls come back as smaller ornaments (1.4).

Built from the same four sprites as before, as one prefab `GMCrest`, drawn in this order inside a square box:

| Layer | Sprite | Size in a 200 box | Tint |
|---|---|---|---|
| 1. Glow | `SPR_DarkFantasyMenus_FX_Glow_01` | 300 x 300, centred | Ember, alpha 0.20 |
| 2. Swords | `SPR_DarkFantasy_Greeble_Swords_Crossed_01` | 200 x 200 | greyscale, then 205, 200, 190 |
| 3. Shield fill | `SPR_DarkFantasyMenus_Shield_01_Background` | 128 x 128 | Cloth |
| 4. Shield rim | `SPR_DarkFantasyMenus_Shield_01` | 128 x 128 | greyscale, then Brass |
| 5. Flag | `ICON_DarkFantasy_Map_Flag_01_Clean` | 56 x 56, centred on the shield, 4 above centre | Gold |

- The old crimson fill is gone. The swords' red pommel stones go grey with the greyscale material.
- **Three sizes only:** 200 (title), 132 (Large windows), 96 (Medium windows and result screens).
- **Placement on a window:** centred on the top edge of the window frame, 40% of its height above the edge and
  60% below. It is the one thing allowed to break the frame line.
- The crest's box is a keep-out area: no text box may come within 16 of it. On pause, the header line
  ("Aldren · Vesper Abbey · 0:15 · Level 21") is limited to x 294 to 800, so it never reaches the crest at
  x 894 to 1026.
- **When there is no room above** (the window's top edge is less than 48 from the screen edge, as on level-up):
  no crest. Use the crown of 1.3 instead.
- **Defeat variant:** layer 5 is `ICON_DarkFantasyMenus_Skull_02_Clean` at 60 x 60 in Bone, and the glow layer
  is off. No red.
- The crest is never a button and never sits on the old red rail. The rail stays retired.

### 1.3 Corner and edge ornaments on window frames

The frame's small corner spikes stay. Added on top:

| Role | Sprite | Size | Tint | Where |
|---|---|---|---|---|
| Corner | `SPR_DarkFantasy_Greeble_Tracery_05_TopLeft`, `_TopRight`, `_BottomLeft`, `_BottomRight` | 88 x 88 (Large), 72 (Medium), 56 (Small) | IronTrim, alpha 0.95 | each window corner, the ornament's centre on the frame's corner point, so it points **outward** |
| Crown | `SPR_DarkFantasy_Greeble_Tracery_15` | 240 x 120 (Large), 180 x 90 (Medium), 132 x 66 (Small) | greyscale, then IronTrim | top edge, centred, 60% above the edge. Only on windows with no crest |
| Foot | `SPR_DarkFantasy_Greeble_Tracery_04_Bottom` | 168 x 84 (Large), 128 x 64 (Medium) | IronTrim | bottom edge, centred, 70% below the edge |
| Panel cap | `SPR_DarkFantasy_Greeble_Spikes_07_Horizontal` | 96 x 24 | IronTrim | top edge of a **main** panel only, centred, half above. At most two per window |

Rules:
- Ornaments belong to the frame. They may cover the frame's painted rail (20 deep on a window) and the empty
  space outside the window. They never cover a panel, a plate or text, and never come within 16 of text.
- Windows get corners. Panels do not get corners. Tiles, rows, buttons and tooltips get nothing.
- One crown or one crest per window, never both. One foot per window.
- If the window's edge is less than 30 from the screen edge on a side, the ornaments on that side are left off
  rather than clipped.
- Floating map panels (hero plate, DOMAINS, province card) use the Small sizes.

### 1.4 Skulls

Two skull sprites, both neutral bone-grey with no red:

| Role | Sprite | Size | Tint |
|---|---|---|---|
| Skull cluster (title panel foot, defeat window foot) | `SPR_DarkFantasy_Greeble_Skull_Cluster_01` | 176 x 88 | Bone |
| Single skull (empty states, credits head) | `SPR_DarkFantasy_Greeble_Skull_04` | 72 x 72 | Bone, alpha 0.85 |

- At most one skull ornament per screen. It replaces the foot ornament where it is used.
- Empty states get the single skull at 72, alpha 0.35, above the Muted line ("No bonuses yet...", an empty rune
  pouch). It turns a blank panel into a deliberate one.
- Not used: the red-eyed, horned and demon skulls (`Greeble_DemonSkull_*`, `Greeble_Skull_06`, `_09`, `_11`,
  `_12`). They are red and they read as monsters, which is reserved.

### 1.5 Ornate dividers

Only two line sprites are worth using. The plain one stays for small breaks; the ornate one returns.

| Divider | Build | Size | Tint | Use |
|---|---|---|---|---|
| **Brass rule** | two `SPR_DarkFantasyMenus_Line_Horizontal_01`, the right one as drawn and the left one mirrored, their plain ends meeting under one `SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01` pip | each half up to 380 x 48 (keep the 4:1 shape, never stretch one axis), pip 22 x 22 | lines Brass alpha 0.90, pip Gold | once per window: under the header (windows with no tab rail), under the title logo, between a card's summary and its numbers |
| Plain rule | `SPR_DarkFantasyMenus_Line_Horizontal_02` (as now) | height 6 | 114, 112, 106, alpha 190 | footer rule, group breaks |
| Caption rule | the plain rule, with a 12 x 12 Gold-tinted diamond pip at its **left** end, 10 after the caption word | height 6 | as now | every section caption (BODY, NUMBERS, RISKS, RUNES FOUND) |

- The window's header rule at y 93 becomes the Brass rule on options, credits, hero creation, results, dialogs,
  level-up and RUNES-from-the-map. Pause keeps its tab rail and has no Brass rule.
- Never two Brass rules in view in one window.

### 1.6 Icons on buttons

Every button with a word gets an icon. Flat white icons, the `_Clean` variant, tinted.

- **Size:** 30 on a 58 button, 36 on a 72 main button.
- **Footer and dialog buttons:** icon and label are one centred group with a 12 gap. The button's width rule
  becomes: longest label + icon + 12 + 2 x 40.
- **List buttons** (title menu, any vertical menu): icon in a fixed column, its centre 52 from the plate's left
  edge; label left-aligned starting 88 from the left edge. The labels line up down the list.
- **Tint:** Bronze when idle, Gold on hover, focus and selected, Muted at 60% alpha when disabled.
- The icon never replaces the label. Every control still has its word.

| Action | Label examples | Sprite |
|---|---|---|
| Continue a save | CONTINUE | `ICON_DarkFantasy_Map_Flag_01_Clean` |
| New game | NEW GAME | `ICON_DarkFantasyMenus_Sword_01_Clean` (the skull-hilt sword) |
| Options | OPTIONS | `ICON_DarkFantasyMenus_Menu_Settings_01_Clean` |
| Credits | CREDITS | `ICON_DarkFantasy_Map_Message_02_Clean` (scroll) |
| Quit | QUIT, QUIT TO TITLE | `ICON_DarkFantasyMenus_Menu_Quit_01_Clean` |
| Back to the fight | RESUME, KEEP PLAYING | `ICON_DarkFantasyMenus_Sword_03_Clean` |
| Back | BACK | `SPR_DarkFantasyMenus_Button_Arrow_05_Left` (greyscale; the picker arrow already in use) |
| Previous / Next | PREVIOUS, NEXT | `SPR_DarkFantasyMenus_Button_Arrow_05_Left` / `_Right`, on the outer side of the word |
| Pick a card | CHOOSE (1), TAKE ... | `ICON_DarkFantasyMenus_Hand_01_Clean` |
| Keep what you have | KEEP ... | `ICON_DarkFantasy_Map_Lock_01_Clean` |
| March | BEGIN THE MARCH, MARCH ON, CONTINUE TO MAP, CONTINUE | `ICON_DarkFantasy_Map_Flag_01_Clean` |
| Attack | ATTACK and its variants | `SPR_DarkFantasyMenus_Icon_Swords_01` (the map's crossed swords) |
| Randomise, swap | RANDOMISE, SWAP THE TWO | `ICON_DarkFantasyMenus_Menu_Refresh_01_Clean` |
| Runes | RUNES (G) | `ICON_DarkFantasyMenus_Sigil_04_Clean` |
| Map key, a report | MAP KEY (K), the defeat report | `ICON_DarkFantasy_Map_Message_01_Clean` |

Any button not in this table takes the icon of the nearest action here. Codex lists what it matched.

### 1.7 Icons on the pause tabs

Icon 30, left of the label with a 12 gap, the pair centred in the 260 cell. Muted when the tab is not selected,
Gold when it is.

| Tab | Sprite |
|---|---|
| SKILLS | `ICON_DarkFantasyMenus_Spell_02_Clean` |
| STATS | `ICON_DarkFantasyMenus_Menu_Settings_02_Clean` (the list of rows) |
| DOMAINS | `ICON_DarkFantasyMenus_Sigil_02_Clean` |
| RUNES | `ICON_DarkFantasyMenus_Sigil_04_Clean` (the same mark as the map's RUNES button) |

The unused right half of the tab rail (x 1265 to 1746 today, an empty black bar) holds the header line's battle
facts no longer; it gets one Brass-tinted `SPR_DarkFantasyMenus_Line_Horizontal_01` at 300 x 36, alpha 0.45,
right-aligned 24 from the "E" key cap side's far end, as a quiet filler. Nothing else goes there.

### 1.8 Selection markers

The old brackets and arrows, in Gold. One prefab `GMSelectMark`, used on vertical menus and card rows.

| Part | Sprite | Size | Tint | Place |
|---|---|---|---|---|
| Top bracket | `SPR_DarkFantasyMenus_Frame_Bracket_01_Top` | plate width x 0.75, height 14 | Gold, alpha 0.90 | 6 above the plate, hooked end at the left |
| Bottom bracket | `SPR_DarkFantasyMenus_Frame_Bracket_01_Bottom` | the same, mirrored so its hook is at the right | Gold, alpha 0.90 | 6 below the plate |
| Left arrow | `SPR_DarkFantasyMenus_Button_Arrow_11_Left` | 40 x 20 | greyscale, then Gold | 8 outside the plate's left edge, pointing at it |
| Right arrow | `SPR_DarkFantasyMenus_Button_Arrow_11_Right` | 40 x 20 | greyscale, then Gold | 8 outside the right edge |

- **Where:** the title menu, and the focused card on level-up and the other pickers (brackets only, at card
  width). Not on footer buttons, rows, tabs or toggles: those keep the Gold frame alone, or the screen gets busy.
- It moves with focus in 0.10 s (slide, no bounce). Mouse hover and keyboard focus show the same mark.
- Button gap on a vertical menu is at least 26, so the brackets of the selected button never touch a neighbour.

### 1.9 The warm glow behind the selected item

Inside the selected plate, under the label, above the backing:

| Layer | Sprite | Tint | Notes |
|---|---|---|---|
| Wash | `SPR_DarkFantasyMenus_Gradient_Horizontal_01` (by name; the old title used it) | Ember, alpha 0.22 | fills the plate inside the painted rail; brightest at the left, where the icon is. Flip it if the sprite runs the other way |
| Bloom | `SPR_DarkFantasyMenus_FX_Glow_01`, additive | Ember, alpha 0.10 | 1.4 x plate width, 2.2 x plate height, centred, clipped to the plate |

- **Where:** the selected title menu entry, the selected pause tab, every main button (always on, at half
  these alphas), the chosen toggle half, a hovered tile or row (wash only, alpha 0.12).
- The label must stay at 7:1 contrast or better on the wash. Parchment on Ember at 0.22 over Iron does.
- No glow outside a plate. The guide's "no outer glows on panels" stays.

### 1.10 Ember and brass accents

- **Brass:** the Brass rule, the crest rim, the pips at caption rules, slider fills (already Bronze). That is all.
- **Ember:** the selection wash and bloom, the crest glow, the spotlights of section 3. That is all.
- **Icon wells.** Where an icon stands for a whole panel or window (the title-plate icon below, a result stat,
  an option row), it sits in the guide's round socket (`Ring_Small_12_Background` + `Ring_Small_12_Variant_01`)
  at 44, ring in IronTrim, icon at 26 in Bronze.
- **Window title-plate icon.** Each window title plate gets one 34 icon in Brass left of the title, 14 gap,
  and the plate grows by 48. PAUSED: `ICON_DarkFantasyMenus_Sword_03_Clean`. OPTIONS: the gear. CREDITS: the
  scroll. CREATE YOUR HERO: `SPR_DarkFantasyMenus_Icon_Helmet_01`. LEVEL UP: `ICON_DarkFantasy_Map_Star_01_Clean`.
  VICTORY: `ICON_DarkFantasyMenus_Menu_Trophy_01_Clean`. DEFEAT: `ICON_DarkFantasyMenus_Skull_02_Clean` in Bone.
  QUIT TO TITLE: the quit icon. CHOOSE YOUR SIGIL: `ICON_DarkFantasyMenus_Sigil_01_Clean`.
  Panel title plates stay text only.

### 1.11 How much is too much

Per window, at most: one crest or crown, four corners, one foot or skull, one Brass rule, two panel caps, one
selection mark. Count them in the capture. If a screen needs more than that to feel alive, the problem is the
layout, and Codex reports it instead of adding more.

---

## 2. The title screen

The owner keeps the bright graveyard scene. The menu has to sit on it without looking pasted on, and it needs
its crest, its icons, its skull and its selection marks back.

```
+------------------------------------------------------------------------------------------+
| (dark falls off from the left edge)                                                      |
|            /\                                                                            |
|        --[CREST]--                         G r a v e m a r c h      (gold blackletter)   |
|   +-----[ 200 ]-------+                                                                  |
|   |                   |              <--------------<>-------------->   (Brass rule)     |
|   |  <-----<>----->   |                                                                  |
|   | _______________   |                                                                  |
|  >| [flag] CONTINUE  |<     selected: Gold frame, Ember wash, brackets, arrows            |
|   | ---------------   |                                                                  |
|   | [sword] NEW GAME  |                                                                  |
|   | [gear]  OPTIONS   |                                                                  |
|   | [scroll] CREDITS  |                    (the Wight Gate scene, bright, untouched)     |
|   | [quit]  QUIT      |                                                                  |
|   +----(skulls)-------+                                                                  |
|   Enter: choose   Up / Down: move                                                        |
+------------------------------------------------------------------------------------------+
```

### 2.1 How it sits on the bright scene
- **Left shade:** `SPR_DarkFantasyMenus_Gradient_Horizontal_01` (by name) stretched over x 0 to 820, full
  height, tint 8, 10, 14, alpha 0.78 at the left edge falling to 0 at x 820. The menu stands in this shadow; the
  gate, the green light and the sky on the right stay as bright as they are now.
- **Screen vignette:** `SPR_DarkFantasyMenus_Background_Vignette_01`, full screen, tint 8, 10, 14, alpha 0.45
  (it was on the old title).
- **Panel drop shadow:** a copy of the panel backing, tint 0, 0, 0, alpha 0.55, offset 0 right and 10 down,
  grown by 12 on each side, under the panel.
- Nothing else darkens the scene. No full-screen shade.

### 2.2 The menu panel
- One iron panel (window backing, grain, `Frame_Box_Large_04` frame in IronTrim, as the guide's window stack),
  **520 wide,** left edge at x 110. Its top edge is at y 262.
- **Height** follows the buttons: 5 buttons = 652 (y 262 to 914), 4 buttons = 554 (y 262 to 816).
- **Corners:** Tracery_05 at 72, tinted **Brass** here (the title is the one screen where the corners are brass).
- **Crest:** `GMCrest` at 200, centred on the top edge at x 370, 40% above. It reaches up to y 182.
- **Inside, top to bottom** (y measured from the panel's top edge):
  - y 132: a short Brass rule, 340 wide in all, centred.
  - y 166: the first button. Buttons are **400 x 72**, centred (x 170 to 570), **26 apart**.
  - After the last button: 48 of space to the bottom edge.
- **Foot:** the skull cluster, 176 x 88, centred on the bottom edge, 50% below it.

### 2.3 The menu list
- Order: CONTINUE (only when a save exists), NEW GAME, OPTIONS, CREDITS, QUIT.
- Each button is the guide's bar plate at height 72: icon 36 in the fixed column, label left-aligned at 88,
  Markazi 27, capitals.
- **Idle:** PlateTrim frame, backing Iron at alpha 0.92, icon Bronze, label Parchment.
- **Selected** (focus opens on CONTINUE, or NEW GAME with no save): Gold frame, the wash and bloom of 1.9, icon
  Gold, and `GMSelectMark`: brackets 300 wide above and below, arrows in the 60 gutters each side of the plate
  (the gutter is 60 wide, minus the 20 frame rail: the 40-wide arrow fits with nothing to spare, so check it in
  the capture and narrow the buttons to 392 if it touches).
- CONTINUE carries one Muted line at 24 under its label only if the save code already has a true line to show
  (hero name and provinces held). Codex reports what it can show. If nothing, the button has no second line.
- **QUIT** opens the quit dialog as now.
- **Hint line:** "Enter: choose     Up / Down: move" in Muted 24, left-aligned at x 110, 26 below the skull
  cluster. It sits in the left shade, so it needs no plate. With a controller it reads "A: choose".

### 2.4 The logo area
- The gold blackletter wordmark stays as it is. Its box is x 700 to 1840, y 110 to 330, centred at x 1270, so
  it stops overflowing (the guide's audit note).
- **Behind it:** `SPR_DarkFantasyMenus_FX_Glow_01` stretched to 1300 x 420, centred on the wordmark, tint
  8, 10, 14, alpha 0.50. A soft dark pool, so the gold holds against the bright sky and the green beam.
- **Under it:** the Brass rule at y 356, 760 wide in all, centred at x 1270, with the Gold pip. This replaces
  the hairline that is there now.
- No tagline, no version text, no extra art: I have none that is true. If Codex finds a real version string in
  the build, it goes bottom right in Muted 24, 24 from the edges.
- "F10: Debug" stays in development builds only and is not part of the design.

### 2.5 Checks
- At 1280x720 everything is 0.667 of these numbers. The crest is 133, the buttons 267 x 48, the label 18 px.
- The audit's 16 inset holds: the label box ends 16 before the plate's right rail for the longest label.
- Squint test on the capture: the eye lands on the crest and the selected entry first, then the logo.

---

## 3. The RUNES sword and the hero preview

### 3.1 What is wrong now
The greatsword is a grey render, about 150 bright, with dark green-grey edges, on InsetIron (17, 19, 22) inside
an Iron panel, and it is small (about 710 x 110). There is no light on it and no edge to it. The hero is dark
grey armour on a near-black box with one pale floor disc.

### 3.2 The display bay (shared by both)
One prefab, `GMDisplayBay`: a lit cloth inset that a prized object lies on. Layers, back to front:

| Layer | Sprite | Tint | Notes |
|---|---|---|---|
| 1. Cloth | `SPR_DarkFantasyMenus_Frame_Box_Medium_02_Background` | Cloth | the bay's whole rectangle |
| 2. Weave | the guide's grain image, tiled | 120, 90, 60, alpha 0.20 | so it reads as cloth, not paint |
| 3. Spotlight | `SPR_DarkFantasyMenus_FX_Glow_01`, additive | Ember mixed to 255, 190, 120, alpha 0.30 | an ellipse behind the object; sizes below |
| 4. Edge shade | `SPR_HUD_DarkFantasy_Vignette_Box_Large_01` (by name) | 0, 0, 0, alpha 0.70 | darkens the bay's edges so the middle is the bright part |
| 5. Bay frame | `SPR_DarkFantasyMenus_Frame_Box_Medium_02` | Brass | the one Brass frame on the screen: it says "this is the treasure" |
| 6. The object | the sword or hero render | see below | |

### 3.3 The sword on RUNES
- **Bay:** inside the YOUR GREATSWORD panel, x 28 to 990, y 84 to 252 (panel units; 962 x 168). The title plate
  and "Dark knight's greatsword" stay above it. The sockets, their captions and names stay below it, and the
  two thin lines from blade to socket stay.
- **Sword size:** 880 wide (about 136 high), centred in the bay. It is 710 wide now.
- **Spotlight:** 980 x 300, centred on the blade.
- **Relight the render.** Re-render or re-grade the sword image so the flat of the blade averages 185 to 205
  bright, with a hard highlight line along the upper edge at 235 or more, and the lower bevel at 110 to 130.
  Warm key light from the upper left; no green in the steel. The guard and grip may stay darker, with a Brass
  tint on the guard.
- **Rim outline:** behind the sword, a silhouette copy of the same sprite (white, tinted Parchment, alpha 0.55),
  offset in eight directions by 2 units, so a 2-unit pale edge runs all the way round. On top of that, a second
  silhouette copy 6 units larger, additive, Ember alpha 0.18, as a soft halo.
- **Drop shadow:** a silhouette copy, 0, 0, 0, alpha 0.60, offset 6 down and 3 right, blurred if the sprite
  pipeline allows, else at alpha 0.45.
- **The rune glows** are drawn over the relit steel, as now, and are additive. With a Brass frame, umber cloth
  and a warm spotlight, all four Domain glows (glacier blue, violet, dark wine, bone) stay readable. The Bone
  glow is the closest to the spotlight colour: check it first.
- **Pass mark, measured on the 1920x1080 capture:** blade flat average brightness at least 3 x the cloth's
  average under it; the full outline of the sword, pommel to tip, visible at 50% zoom; with both sockets empty
  the sword is still the brightest thing in its panel.
- The same bay and sword are used on RUNES from the campaign map and in the pause SKILLS weapon row's detail if
  it ever shows the sword render.

### 3.4 The hero preview in hero creation
- **Bay:** the existing preview rectangle in YOUR KNIGHT (about 574 x 520), built as `GMDisplayBay`.
- **Banner behind the hero:** `SPR_DarkFantasy_Greeble_Banner_01` (the grey heraldic banner), 300 wide x 470
  high, top edge 14 below the bay's top, centred, tint Cloth lightened to 96, 68, 42, alpha 0.90. On it, at its
  upper third, `ICON_DarkFantasy_Map_Flag_01_Clean` at 72 in Brass, alpha 0.70. The hero stands in front of it.
- **Spotlight:** 520 x 620, centred on the hero's chest.
- **Floor:** the existing disc stays, tinted 255, 200, 140, alpha 0.35, with a 0, 0, 0 alpha 0.5 contact shadow
  under the feet.
- **Lighting in the preview scene:** a warm key from the front right (255, 226, 190) bright enough that the
  armour's lit faces reach 150 to 170; a cool rim light from the back left (150, 190, 255) that draws a thin
  bright edge down the hood, shoulder and sword; fill at a quarter of the key. The face must be clearly
  readable, since five of the eight controls change it.
- **Pass mark:** lit armour faces at least 3 x the banner's brightness behind them; the whole silhouette,
  sword tip included, separable from the bay at 50% zoom; skin tone and hair colour changes are obvious.
- The "loading preview" label sits on the banner, Muted 27, as the guide says.

---

## 4. Per screen: the dressing to add

Layout and words do not change unless a line below says so.

### 4.1 Pause (all four tabs)
- Crest at 132 on the top edge. Corners at 88. Foot ornament on the bottom edge.
- PAUSED title plate gets its icon (1.10). Tabs get icons (1.7). The selected tab gets the wash (1.9).
- Footer: RESUME (sword), OPTIONS (gear), QUIT TO TITLE (quit) with icons. RESUME is the main action here: give
  it the Gold frame and the half-strength wash.
- One panel cap on the right-hand detail panel.
- **SKILLS:** the weapon row gets the wash at 0.10 always (it is the hero's one weapon) and a Brass ring on its
  socket. Caption rules get their pips. A hovered tile gets the wash; the focused tile keeps its Gold frame.
  The Domain icon and name in the detail panel's top right sit in an icon well.
- **STATS:** ATTACK and SURVIVAL captions get an icon well each: `SPR_DarkFantasyMenus_Icon_Swords_01` and
  `ICON_DarkFantasy_Status_Defense_01_Clean` (by name). Each stat row gets a 26 icon in Bronze left of its
  label, from the `ICON_DarkFantasy_Stat_*` and `ICON_DarkFantasy_Status_*` sets (by name: Codex proposes one
  per real stat and lists them; a stat with no fitting icon gets the Gold-less diamond pip instead). BONUSES
  empty state gets the single skull.
- **DOMAINS:** each Domain panel gets the wash in its **own ink** at alpha 0.10, from the left, behind the
  socket (the one place the wash is not Ember). An earned bonus name gets a Gold pip before it.
- **RUNES:** section 3. The pouch's FROST / HEX / BLOOD / BONE captions each get their Domain icon at 24 before
  the word, in ink. Empty pouch: the single skull.

### 4.2 Options
- Crown (no crest: it opens over pause, which already shows one). Corners at 72. Foot.
- Title-plate icon. Brass rule under the header.
- Each row gets an icon well left of its label: Master volume `ICON_DarkFantasyMenus_Menu_Sound_On_01_Clean`
  (`_Sound_Off_` at 0%), Fullscreen `ICON_DarkFantasyMenus_Menu_Display_01_Clean`, Vertical sync
  `ICON_DarkFantasyMenus_Menu_Display_02_Clean`, Damage numbers `ICON_DarkFantasy_Map_Target_01_Clean`. The label
  box moves right by 58 and keeps its width.
- The chosen toggle half gets the wash. BACK gets its arrow.
- The panel is two-thirds empty below four rows. Shrink the Medium window's height to fit its rows plus 40, as
  dialogs do, instead of filling the space with ornament.

### 4.3 Credits
- Crown, corners, foot. Title-plate icon. Brass rule.
- The single skull at 72 in Bone, centred, at the top of the scrolling panel, above the first credit. Between
  credit groups, a caption rule with pip. BACK with its arrow.

### 4.4 Hero creation
- Crest at 132. Corners at 88. Foot. Title-plate icon (helmet). Brass rule under the header.
- BODY and FACE AND HAIR caption rules get pips. A focused row gets the wash at 0.12.
- The preview: section 3.4. A panel cap on YOUR KNIGHT.
- Footer: BACK (arrow), RANDOMISE (refresh), BEGIN THE MARCH (flag) with the wash always on.
- "Name" gets an icon well with `ICON_DarkFantasy_Map_Message_01_Clean`.

### 4.5 Map hero plate
It is a name and two numbers now.
- A crest at 96 at the plate's left, inside it (not on an edge: the plate floats at the screen corner). The plate
  grows to 400 x 124. The name plate and the two facts move right of the crest.
- "Level 21" gets `ICON_DarkFantasy_Map_Star_01_Clean` at 24 in Bronze; "Provinces 6 / 20" gets
  `ICON_DarkFantasy_Map_Flag_01_Clean` at 24 in Gold (the old plate did this).
- Under the facts, a province bar: the guide's bar (rail 11 high, fill Gold, 20 notches or one per province held
  if 20 notches crowd it), the width of the facts line.
- Small corners (56) on the two outer corners only. If the hero has a Sigil, its icon sits in a 44 well at the
  plate's right end; Codex reports whether the map can read it.

### 4.6 Domain column
- A crown at 132 x 66 on the DOMAINS title plate's panel top. Small corners on the column's four corners.
- Each Domain's name line gets its Domain icon at 24, in ink, before the name, and the centre medallion takes
  the wash in its ink at alpha 0.12 behind the number.
- The three numbers per Domain (9, 6, 3 around the current points) are unlabelled. That is a plain-words
  problem, not a dressing one: Codex reports what they are, and the tooltip must already say it. If they are the
  three bonus thresholds, an earned one gets a Gold ring and a Gold pip under it; an unearned one stays dark.
- Between Domains, the plain rule becomes a caption-style rule with a centred pip.
- RUNES (G) and MAP KEY (K) get their icons (1.6). The loose diamond on the RUNES button's corner is removed
  unless it means "new rune", in which case it becomes a Gold pip with the guide's "new" shimmer.

### 4.7 Province tags on the map (the cards that look empty under the name)
Today a tag is a kind icon, the name, a pair of swords, and then a second line that holds one small diamond.
- **Rule: a tag is as tall as its content.** Two forms only:
  - **Compact (one line, 50 high):** kind icon, name, and the crossed swords if it can be attacked. Used for
    every province that has nothing true to show on a second line (held provinces, plain ones).
  - **Full (two lines, 88 high):** line 1 as above. Line 2 is a row of small facts, each an icon with a number
    or pips, left to right, 14 apart:
    - danger as filled Gold pips out of five (`Sigil_Diamond_Medium_01` at 14), with the word "Danger" only on
      the card, not the tag;
    - the reward: a rune stone (the pouch's stone sprite at 26, in the Domain's ink) for a rune, or
      `ICON_DarkFantasy_Map_Treasure_01_Clean` for a chest;
    - the Domain the province feeds: its icon at 22 in ink;
    - a Lord: `SPR_DarkFantasyMenus_Icon_Helmet_01` at 24. A Lord's helmet may be red; nothing else is.
- Only facts the map already knows are shown. Codex lists which of these four it can fill for each province
  kind. A full tag with fewer than two facts falls back to compact, so no tag ever shows an empty line.
- The lone diamond at the tag's bottom right goes, unless it is the reward mark, in which case it becomes the
  rune stone above.
- A selected tag gets the Gold frame and the wash. The tag for the province under attack keeps its red mark.
- Each fact has a hover line in the province tooltip ("Danger 5 of 5", "Rune from the Lord").

### 4.8 Province card (the right-hand window)
- Small corners (56). A crown at 132 on the top edge. Brass rule under the name plate.
- **Header:** the province's kind icon in a 64 well left of the name; "Open to attack" under it gets the
  crossed swords at 24 before it.
- **Facts panel:** each row gets a 26 icon before its label: mode and Lord (helmet), Danger (the five pips
  move next to the word and are Gold when filled), "Enemy: the dead" (`ICON_DarkFantasy_Map_Skull_01_Clean` in
  Bone), the Lord's name (helmet, red allowed).
- **REWARDS:** each reward is a row with a 44 well: the rune stone in ink for a rune, the chest for treasure,
  the Domain icon for Domain points. The facts panel is half empty on page 1: let REWARDS take the freed space
  as a row of wells with names beside them rather than one line of text.
- **RISKS:** caption rule with pip; the chosen toggle half gets the wash.
- **Paging:** PREVIOUS and NEXT get the Arrow_05 pair; the two odd marks on those buttons today go.
- **ATTACK:** main button, crossed swords icon, wash always on, and brackets above and below at card width
  minus 80.

### 4.9 Level-up cards and the other pickers
The owner chose a dark Domain-tinted card body. That stays.
- Window: crown on the top edge (no room for a crest). Corners at 88. Title-plate icon (star). Brass rule.
- **Each card:**
  - a panel cap on its top edge;
  - a soft pool behind the icon socket: `FX_Glow_01`, 220 x 220, in the card's Domain ink (Ember for a card with
    no Domain), alpha 0.16;
  - the kind caption (UPGRADE, PASSIVE) with a 12 pip each side;
  - the divider under the summary becomes the Brass rule at card width minus 80 (this is the one Brass rule per
    card; the window's own rule under the header then becomes the plain rule, so only the cards carry brass);
  - the stat row ("Attack speed +6%") gets a 26 stat icon before its label (by name, as on STATS);
  - CHOOSE gets the hand icon.
- **Empty space.** A card with one line of effect is 60% empty. Cards shrink to fit the tallest card's real
  content plus 32, and the row of cards is centred in the window, instead of stretching every card to the full
  body height. If the owner prefers full-height cards, the empty area takes `SPR_DarkFantasyMenus_Sigil_Ring_Large_08`
  at 260, alpha 0.06, in the Domain ink, as a watermark behind the text. Shrinking is my pick.
- **Focused card:** Gold frame, lift of 8 (as the guide says), the wash across its lower third at 0.14, and
  brackets above and below.
- Shrine gift, altar pact and arena wager use the same card. Their window title plates get
  `ICON_DarkFantasyMenus_Spell_03_Clean`, `ICON_DarkFantasyMenus_Sigil_03_Clean` and
  `SPR_DarkFantasyMenus_Icon_Swords_01` (not seen on those screens: Codex checks they fit the words).

### 4.10 Result screens
- **Victory:** crest at 96 on the top edge, with its glow. Corners at 72. Foot. Trophy on the title plate. Brass
  rule under the header.
- The four facts (TIME, KILLS, ELITES SLAIN, LEVEL REACHED) each get a 44 icon well above the label:
  `ICON_DarkFantasy_Status_Time_01_Clean` (by name), `ICON_DarkFantasy_Map_Skull_01_Clean`,
  `ICON_DarkFantasy_Map_Monster_01_Clean`, `ICON_DarkFantasy_Map_Star_01_Clean`. Values go to Pirata One 37.
- The blank middle of the panel (about 250 units) closes up: the Medium window shrinks to its content. If a
  DAMAGE BY SKILL block exists (the Regent result shows one), it goes there as rows with each skill's icon in a
  26 socket and a Bronze bar.
- RUNES FOUND: caption rule with pip; each stone in a 56 socket with a pool of its ink behind it (alpha 0.18)
  and the "new" shimmer.
- CONTINUE TO MAP: main button, flag icon, wash on. QUIT TO TITLE: quit icon.
- **Defeat:** the defeat crest (skull, no glow), the skull cluster as the foot, the skull on the title plate,
  a darker shade as the guide says. No red, no Ember wash except on the main button.
- **Lord rune reward and Defeat Report:** the same dressing as their parent window. The Lord's rune sits in a
  96 socket on a small `GMDisplayBay` (300 x 160), since it is the prize.
- **Regent result ("THE PALE KEEP HAS FALLEN"):** victory dressing with the crest at 132 and Tracery_15 behind
  it as wings (300 x 150, IronTrim), the one screen that gets both, because it is the end of the campaign.

### 4.11 Dialogs
- Small corners (56). A small crown (132 x 66). Brass rule under the title plate. Title-plate icon.
- Both buttons get icons. The safe button (left, focused) has the Gold frame and the wash.
- No crest, no skull, no foot: dialogs stay quick.
- **Sigil choice:** each Sigil's icon grows to a 72 socket with a pool of its ink behind it (alpha 0.18). KEEP
  gets the lock icon, TAKE the hand. A panel cap on each of the two panels.

### 4.12 Regent screens
- **Caption plates** ("THE PALE REGENT FALLS", "THE PALE KEEP HAS FALLEN"): today a plain bar. Add
  `SPR_DarkFantasy_Greeble_Tracery_15` (180 x 90, IronTrim) on its top edge, half above, and a Brass rule
  directly under the plate, plate width x 0.8. A soft dark pool behind the plate (`FX_Glow_01`, 8, 10, 14,
  alpha 0.45, 1.4 x plate width) so it holds on the bright map. Nothing else: these are story beats.
- **Regent quit dialog and Regent result:** as 4.11 and 4.10.
- The Regent's own name and boss bar keep their red. Loading screens are not in this pass.

### 4.13 Tooltips and the battle HUD
- Tooltips get nothing but a pip before the title line. They must stay quick to read.
- The battle HUD is not in this pass.

---

## 5. Build and check order
1. Build `GMCrest`, `GMSelectMark`, `GMDisplayBay`, the Brass rule and the icon-button variant as shared
   prefabs or helper calls, next to the helper that builds windows. No screen carries its own copy.
2. Render **three stills first** for the owner's OK, on the real sprites at 1920x1080: the title, pause RUNES,
   and level-up. Old and new side by side. Then the rest.
3. Per screen, in the player build at 1920x1080 and 1280x720: run the layout audit (zero violations, 16 inset,
   no text within 16 of an ornament), count the ornaments against 1.11, and check the red rule of 1.1.
4. Report every **(by name)** sprite with a yes or no, and every button matched to "nearest action".

---

## 6. Questions for the owner

1. **The cloth colour** (the crest's shield, the cloth under the sword, the banner behind the hero).
   - A. Deep umber brown with brass trim. Warm, and it cannot be mistaken for the elite red. (my pick)
   - B. Wine-dark. Richer and closer to the old crimson crest, but it sits near the Blood Domain's colour and
     near the reserved red.

2. **Level-up cards with little text.**
   - A. Cards shrink to fit their content, so there is no empty lower half. (my pick)
   - B. Cards stay full height, with a faint ring watermark filling the empty part.

## Owner answers (2026-12-01)
1. Cloth: deep umber brown with brass trim (A).
2. Short level-up cards shrink to fit (A).
Owner: "Yes, Fable's picks".

## Owner review of the dressed build (2026-12-01, 14:38 Build)
- "loading text is not centered in its box."
- "level up cards are too bland.. we need something more spectacular.. ask fable about this. we need bring excitement
  to the player when cards are presented. also we don't need them to be full screen. a little smaller will be
  perfect."
- "also cards need to have the same size." (This reverses the earlier "shrink to fit" pick.)
- "also the current cards component is overlapping the skills circles, the skills are OVER the cards component"
  (the battle HUD's skill belt renders above the level-up panel).
