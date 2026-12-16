# Gravemarch UI redesign: palettes + Your Build layout (Fable, 14 Dec)

**[owner, 14 Dec] Chosen: palette A, Ink & Gold.** Fix asked with it: the window background must not overflow the frame.
**[owner, 14 Dec, later] Changed: keep the original grey background, keep every other change** (new layout, frame inset, Stats fixes). Shipped theme = "Original" (the pre-14-Dec colours); A/B/C stay as debug-only themes.

Answers the owner's 14 Dec notes: keep frames, corner ornaments and gold; lose the grey; Your Build is blocky and too big; Stats tab has no 3D character, shows the level, life red reaches the edge, flasks are not white. The main-menu sword bar with particles and the level-up card art do not change.

**Why it reads grey today (from the code):** `GMMenuStyle` tints every fill with `Iron (25,27,30)` / `InsetIron (17,19,22)`, every frame with `IronTrim (117,121,127)` and the grain with `(48,51,56)`. All neutral greys. The sprites are white and tintable, so the fix is tints, not new art.

## 1. Three palette directions

Same in all three: frame sprites (`SPR_DarkFantasyMenus_Frame_Box_Medium_02`, `SPR_DarkFantasy_Frame_Box_Medium_23_Variant_01`), corner tracery (`SPR_DarkFantasy_Greeble_Tracery_05_*`), crest shield, gold flourish (`Greeble_Tracery_15`), `Line_Horizontal_01/02`, fonts. Only tints change.

| Token | A. Ink & Gold | B. Night Blue & Bronze | C. Blood & Bone |
|---|---|---|---|
| Mood | Candle-lit reliquary: warm black, bright gold | Moonlit graveyard, matches the title scene | Oxblood leather and old bone |
| Screen shade (72% alpha) | `#0E0B10` | `#070C14` | `#120808` |
| Window fill tint | `#1D151B` | `#131C2B` | `#2A1012` |
| Inset / row fill tint | `#140E13` | `#0C131F` | `#1B0A0C` |
| Grain tint (30% alpha) | `#5A3F2A` | `#2C4568` | `#6A2A26` |
| Frame / metal tint | `#B79A62` aged brass | `#9A7B4C` dark bronze | `#A89C88` bone-steel |
| Heading | `#E9C46A` | `#D4A860` | `#D8CBB0` |
| Gold accent (rules, section labels) | `#C9A24A` | `#B08A4A` | `#B8913F` |
| Body text | `#EDE1C8` | `#DDD6C4` | `#E6DAC2` |
| Muted text | `#9C8C76` | `#8493A6` | `#A08878` |
| Positive / Negative | `#7FD69A` / `#E2604F` | `#6FD0B0` / `#E0685A` | `#9CCB7A` / `#F0A040` |
| Selection glow | `#F2B040` | `#3FB8A8` (the sword bar's teal) | `#D8443A` |
| Flask full / spent glass | `#B3261E` / `#2A1716` | `#B3261E` / `#161E2A` | `#C22A20` / `#241010` |

Negative is amber in C so it never merges with the red panels.

**Textured fill (never flat), three layers in every palette:**
1. Existing backing sprite (`Art.oak` for the window, `SPR_DarkFantasyMenus_Frame_Box_Medium_02_Background` for insets) tinted with the fill tint.
2. Existing `SPR_Grain` layer, retinted with the palette grain tint. Today it is grey `(48,51,56,62)`.
3. `SPR_DarkFantasyMenus_Background_Vignette_01` at 35% alpha for dark edges, and `SPR_DarkFantasyMenus_Gradient_Vertical_01` in the grain tint at 25% alpha behind the header band (top 120 px).

Optional extra texture to try: `SPR_DarkFantasyMenus_Box_Large_Parchment_01/02` and `SPR_HUD_DarkFantasy_Box_Medium_Parchment_Gradient_01` (white, tintable). Not confirmed: Codex checks whether their alpha gives visible tooth when tinted dark.

**Domain colours** keep the `GMMenuStyle` values on all three: Frost `#8FD7FF`, Hex `#B18DF7`, Blood `#DA8DA3`, Bone `#F2E6C4`. Two guards: on C, Blood text always carries its drop icon and sits on the inset fill `#1B0A0C`; on A and C, Bone text always carries its skull icon so it is not mistaken for body text. Domain banners keep their own coloured cloth.

## 2. Your Build: one layout, four tabs

Overlay on the dimmed battle (shade 72% alpha, was 94%). Window is 71% of screen width, was 92%.

**Shell (all tabs), px at 1920x1080, origin top-left**

| Region | x | y | w | h | Notes |
|---|---|---|---|---|---|
| Window | 280 | 100 | 1360 | 880 | Outer frame + 4 corner traceries + crest shield centred on the top edge. The only boxed frame on screen. |
| Title "YOUR BUILD" | 316 | 116 | 400 | 44 | Heading font 34, heading colour, no plate behind it |
| Hero line (right-aligned) | 1204 | 122 | 400 | 32 | "Knight-Marshal · Level 7", body 22, level in gold. On every tab. |
| Tab strip | 316 | 168 | 744 | 44 | 4 tabs, 180x44, gap 8. Heading font 22. Labels: Skills, Stats, Domains, Runes. Selected: heading colour + 3 px selection-glow underline. Others: muted, no plate. |
| Rule | 316 | 214 | 1288 | 2 | `Line_Horizontal_02`, gold accent |
| List pane | 316 | 228 | 760 | 672 | No frame |
| Vertical rule | 1091 | 228 | 2 | 672 | Gold accent, 40% alpha |
| Detail pane | 1108 | 228 | 496 | 672 | Inset fill + thin frame (`SPR_DarkFantasyMenus_Frame_Box_Small_01`) |
| Footer rule | 316 | 908 | 1288 | 2 | |
| "Back to the road" | 316 | 920 | 280 | 48 | Existing button art, new tint |

Type scale: heading 30, tab 22, row name 20, body 18, small 16 (minimum), section label 16 caps in gold accent with a rule to the pane edge. Rows are separated by `Line_Horizontal_01` at 35% alpha; no boxed rows. Selected or hovered row: `Gradient_Horizontal_01` in selection glow at 22% alpha plus a 3 px glow bar on the left edge.

**Skills tab (list pane)**

| Block | y | h | Content |
|---|---|---|---|
| Label "WEAPON" | 228 | 24 | |
| Weapon row | 252 | 88 | |
| Label "SKILLS" | 348 | 24 | |
| 6 skill rows | 372 | 6 x 84 = 504 | ends at 876 |

Row: icon 56x56 at x+12; name (20) at x+84; under it (16, muted) the Path name, or "Path not chosen"; level pips 12x12, gap 6, right-aligned at x+700 (filled gold, empty muted, no numbers); Domain icon 28x28 at x+720. Empty row: dim 56 px ring + "Empty" (muted). Only the first empty row adds "Your next level-up can fill this." Names truncate with an ellipsis at 560 px.

Detail pane, 16 px padding, text width 464: icon 72x72 + name (30) + kind line (16, muted) in the top 88 px; description (18, max 4 lines = 104 px); "STATS" label; three 34 px rows, label left and value right: Damage, Range, Cooldown (weapon keeps Damage, Attack speed, Foes per swing, Reach); "PATH" label; two stacked entries, 464x96 each: Path name (20) + text (16, max 3 lines). The chosen Path has a gold diamond (`Sigil_Diamond_Medium_01`, 16 px); the other is muted. Before the choice both are normal with the line "Not chosen yet".

**Stats tab (list pane).** No 3D character, no portrait panel.

| Block | y | h | Content |
|---|---|---|---|
| Hero heading | 228 | 56 | "Knight-Marshal" heading 30 + "Level 7" gold 22 on the same baseline |
| Life | 296 | 50 | Label "Life" left, "212 / 320" right (18); bar 760x22 below |
| Flasks | 356 | 48 | Label "Flasks" left, "2 of 3" right; flasks 40x40, step 44, from x+120 |
| Rule | 414 | 2 | |
| OFFENSE column | 428 | 232 | x 316, w 368: label 28 + 6 rows x 34 (Damage, Attack speed, Critical hit chance, Area, Foes per swing, Reach) |
| SURVIVAL column | 428 | 232 | x 708, w 368: label 28 + rows (Damage taken, Life steal) |
| BONUSES | 676 | 198 | label 28 + two columns x 5 rows x 34; scrolls past 10 |

- **Life bar:** square-ended frame; the fill rect equals the frame's inner rect (0 px gap at left, right, top and bottom), so at full life red touches the frame on both ends. Fill `#B3261E`, empty part is the inset fill. Do not clone the pointed HUD bar.
- **Flasks:** glass layer tinted flask-full (charge) or flask-spent (used); the body layer tinted with the palette metal. Never Parchment or white on either layer (today the body is tinted Parchment, which is the white look).
- **Values:** right-aligned 18; a value raised by bonuses shows in Positive, worsened in Negative, base in body colour.
- **Detail pane:** stat name (30) left and value (30) right; what it does (18, max 3 lines); "WHERE IT COMES FROM" label; 34 px rows, source left and amount right, up to 8. Damage is selected when nothing is hovered, so the pane is never empty. The Domains summary block leaves this pane (it has its own tab).

**Domains tab.** The four cloth banners stay (the owner's colour, not grey), narrower: 178x640 each, gap 16, at x 316 / 510 / 704 / 898, y 244. Inside: icon ring 96, Domain name (heading 26), points (30), three perk rows of 56 px (name 16, "3 more points" 16 muted). Selected banner: 2 px selection-glow outline. Detail pane: Domain name (30) + "4 points" right; labels NEXT, LATER, BATTLE SPOILS with 34 px rows, text 18.

**Runes tab (list pane)**

| Block | y | h | Content |
|---|---|---|---|
| "YOUR GREATSWORD" + weapon name | 228 | 28 | label 16 gold, name 18 |
| Weapon picture strip | 262 | 150 | 760 wide, inset fill + grain, no brown box |
| 2 sockets | 424 | 64 | 64x64, centres at x 506 and 886 |
| Socket text | 496 | 72 | two blocks 368 wide: rune name (20) + effect (16, 2 lines), or "Empty socket" muted |
| Rule | 580 | 2 | |
| "RUNE POUCH" | 592 | 28 | |
| 4 columns | 628 | 198 | 178 wide, gap 16; labels FROST / HEX / BLOOD / BONE (16, Domain colour + icon); runes 48x48, 3 per row, 3 rows |
| Empty line | 868 | 24 | "No runes yet. Lords and elite battles carry them." (16, muted) |

Detail pane "ON YOUR BLADE": hovered rune (icon 72, name 30, Domain, effect 18); otherwise the two socketed runes as 96 px rows.

## 3. Mock plan for Codex

1. **One theme table.** Add a `GMUITheme` (one struct, three static instances A/B/C) holding every token in section 1. `GMMenuStyle`'s colour constants (`Iron`, `InsetIron`, `IronTrim`, `PlateTrim`, `Parchment`, `Muted`, `Bronze`, `Gold`, `Positive`, `Negative`, `Empty`, `Recess`, `Track`, `Disabled`), its hard-coded shade `(8,10,14,239)`, grain `(48,51,56,62)` and button backing `(28,35,43)`, plus `GMUIStyle.Gold/Parchment/Dim/Green/Red` and `GMMenuDressingArt.FlaskPipRed`, all read from `GMUITheme.Current`. No colour literals left in the Your Build code. Switch with a launch argument `-uiTheme A|B|C`; the chosen one becomes the default by changing one line.
2. **Build the section 2 layout** in `GMPauseScreen` / `GMPauseScreen.Pages` / `GMRunesScreen.Domains`. All four tabs, so the chosen palette ships without rework.
3. **Render 6 PNGs** at 1920x1080 from the player build over a dimmed battle: Stats and Skills tabs in A, B and C, to `docs/review/ui_mocks_14dec/` as `stats_A.png` … `skills_C.png`, plus one contact sheet. Sample data: Knight-Marshal, Level 7, Life 212 / 320, flasks 2 of 3, 4 skills + 2 empty rows (one Path chosen, one not), 5 bonuses, Domain points Frost 4, Hex 1, Blood 0, Bone 2.
4. **Self-check before showing:** no text overflow or clipped words; no key caps; no "pays", "Fork" or "Line" in any string; life fill touches both frame ends at 320 / 320; no white pixels on flasks; every Domain name readable on each palette.
5. **Must not change:** the main-menu NEW GAME bar (sword, teal glow, particles), verified by a pixel compare of that region in all three themes; the title logo; level-up card art and card colours; Domain banner cloth; frame, tracery and crest sprites.
