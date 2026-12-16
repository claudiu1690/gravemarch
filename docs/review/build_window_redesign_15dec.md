> [owner, 15 Dec] Chosen: **A2** (stacked Path cards) and **B2** (name plates). Dressed with unused Synty sprites: Frame_Box_Medium_16 cards + Greeble_Tracery_09 crest, Ring_Medium_01 sockets + Sigil_Ring_Medium_04 halo, Frame_Bar_Medium_06 plates + Ring_Small_09, Greeble_Tracery_13 divider crest. A1/B1 only via -uiPaths A1 / -uiPouch B1 in debug builds.

# Your Build window: Skills detail pane + Runes page (Fable, 15 Dec)

Design brief only. No code in this round. Answers the owner's 15 Dec notes:

1. Skills page, right pane: "looks un-formatted, kinda bad. Keep the colours."
2. Runes page: "the rune pouch is extremely bad"; "ON YOUR BLADE even if I have a staff"; "EMPTY SOCKET EMPTY SOCKET doesn't sound good."

Not in scope: window edge fill, Back button (fixed separately), Stats and Domains tabs (accepted; they are the style reference), the left list of the Skills tab, the weapon picture strip, rune rules.

## 0. What stays the same

- Shell from `ui_redesign_fable_14dec.md` section 2: window 1360x880 at screen (280,100); list pane 760x672; detail pane 496x672 at screen (1108,228), 16 px padding, text width 464.
- Theme "Original". Tokens used below (from `GMUITheme.Original` / `GMMenuStyle`):

| Token | Value | Used for |
|---|---|---|
| Body (`Parchment`) | `#F1E3C2` | names, values, body text |
| Muted | `#BDB7AA` | secondary text, dimmed states |
| Accent (`Bronze`) | `#B98C58` | section labels, filled pips |
| Selection (`Gold`) | `#F2C25A` | chosen Path, rune names, pane titles |
| Frame (`IronTrim`) | `#75797F` | frames and rings |
| Window (`Iron`) | `#191B1E` | card fill tint |
| Inset (`InsetIron`) | `#111316` | detail pane fill, tray fill |
| Recess | `#2A2C31` | socket wells |
| Rule | `#72706A` at 75% | thin rules |
| Positive | `#8FD6A6` | a value raised by bonuses |
| Domain inks | Frost `#8FD7FF`, Hex `#B18DF7`, Blood `#DA8DA3`, Bone `#F2E6C4` | Domain icon and Domain word |

- Font roles: **heading** = Pirata One (`heading: true`), **body** = Markazi Text SemiBold. Sizes: pane title 30, row name 20, body 18, small 16 (minimum), section label 16 caps in Accent with a rule to the pane edge (the existing `Section()` helper).
- Owned sprites only, all already loaded by the project:

| Use | Sprite |
|---|---|
| Card / tray frame | `SPR_DarkFantasyMenus_Frame_Box_Small_01` (tint Frame; Selection when chosen) |
| Card / tray fill | `SPR_DarkFantasyMenus_Frame_Box_Medium_02_Background` + the `SPR_Grain` layer (never a flat fill) |
| Chosen-card glow | `SPR_DarkFantasyMenus_Gradient_Vertical_01`, Selection at 22% alpha |
| Chosen mark | `SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01`, 16 px, Selection |
| Thin rules | `SPR_DarkFantasyMenus_Line_Horizontal_01` (35% alpha inside cards), `Line_Horizontal_02` (under headers) |
| Hover / target brackets | `SPR_DarkFantasyMenus_Frame_Bracket_01_Top` / `_Bottom` (as today) |
| Level pips | `RuneTabArt.pip` (as in the skill list) |
| Socket ring and well | `RuneTabArt.socket` + `RuneTabArt.recess` (the octagon ring already on screen) |
| Rune stones, ghost stone | `RuneTabArt.stones[]` cut-gem silhouettes, tinted with the rune ink (ghost: Muted at 25% alpha) |
| Rune glow | `SPR_DarkFantasyMenus_FX_Glow_01` (as today) |

---

## A. Skills tab: the right pane

**Why it reads un-formatted today:** every block is plain text stacked at the left edge. The two Path entries have no container, the description and the Path text share one size and colour, the "Not chosen yet" row floats, and the pane ends half empty.

**The fix in one sentence:** a framed header, a two-column stat table in the accepted Stats-tab style, and the two Paths as two framed cards pinned to the bottom of the pane.

### A.1 Layout (pane-local px; pane origin = screen 1108,228)

| Block | x | y | w | h | Content |
|---|---|---|---|---|---|
| Icon well | 16 | 16 | 80 | 80 | `recess` (Recess tint) + `socket` ring (Frame tint); skill icon 64x64 centred at (24,24). Icon tint: Body, or the Domain colour for a Domain skill (as today). |
| Name | 112 | 14 | 368 | 40 | Heading font 30, Body colour. One row. Auto-size down to 22, then ellipsis. |
| Kind row | 112 | 58 | 150 | 24 | Domain icon 22x22 (Domain ink) + kind text at +28, body 16, Body. No icon for Weapon / plain Skill. |
| Level pips | right edge at 480 | 64 | up to 216 | 12 | 12x12, step 18, right-aligned. Filled = Accent, empty = Muted at 45%. No numbers. Same data as the list row (`upgradeCount` / `upgradeSlots`). Weapon: none. |
| Header rule | 16 | 108 | 464 | 2 | `Line_Horizontal_02`, Rule token |
| Description | 16 | 120 | 464 | 52 to 104 | Body 18, row height 26, 2 to 4 rows. If a text needs more than 4 rows, auto-size to 16; if it still does not fit, report the skill to the lead (the text gets shortened, never clipped). |
| "STATS" label | 16 | description bottom + 16 | 464 | 24 | Existing section label |
| Stat table | 16 | label + 28 | 464 | 68 | 2 columns x 2 rows. Column A x 16, column B x 256, each 224 wide, 16 gap. Row 34 px: name left (18, Body), value right (18). `Line_Horizontal_01` under each row at 35%. Same look as OFFENSE / SURVIVAL on the Stats tab. |
| "PATH" label | 16 | **396 (fixed)** | 464 | 24 | Section label; status text right-aligned on the same row (16): see A.3 |
| Path cards | 16 | **428 (fixed)** | 464 | 228 | Variant A1 or A2 below |

The Path block is pinned to the bottom, so the two cards sit in the same place for every skill and the pane never ends half empty. Worst case above it: description 4 rows ends at 224, STATS label 240, table ends 336. 60 px clear before the PATH label.

**Stat table content**

| Entry | Column A (top, bottom) | Column B (top, bottom) |
|---|---|---|
| Knight weapon | Damage, Attack speed | Foes per swing, Reach |
| Sorcerer weapon | Damage, Attack speed | Projectile damage, Extra projectiles |
| Skill | Damage, Cooldown | Range, then one more row only if the skill has another stat row (first unused row from `SkillTracks.Rows`); else the cell stays blank |

- Values are the ones the game applies now (same source as today: `SkillTracks.Rows(owned, Hero.I)`, `GMSkillStats.HeroStats()`).
- One current value per stat. Never "22 â†’ 26", never a next-rank value. A value raised by bonuses is drawn in Positive, as on the Stats tab, if the row data can tell; otherwise Body.
- "Kills to Cast" keeps today's wording under Cooldown: "12 kills". A missing stat shows "â€”".

### A.2 Path cards: two variants for the owner to pick

**A1. Side by side (recommended).** Two cards 226x228 at x 16 and x 254 (gap 12), y 428.

| Inside a card | x | y | w | h | Style |
|---|---|---|---|---|---|
| Chosen mark | 12 | 16 | 16 | 16 | Diamond, Selection. Only on the chosen card. |
| Path name | 12 (34 when chosen) | 10 | 202 (180) | 52 | Body font 20, up to 2 rows |
| Rule | 12 | 66 | 202 | 1 | `Line_Horizontal_01`, 35% |
| Path text | 12 | 74 | 202 | 132 | Body 16, row height 22, up to 6 rows. 16 is the minimum size, so a text over 6 rows is reported to the lead and shortened, never shrunk or clipped |

**A2. Stacked.** Two cards 464x108 at y 428 and y 548 (gap 12). Name at (12 or 34, 8) 440x28, size 20, one row. Text at (12, 38) 440x66, size 16, up to 3 rows.

Taste call: A1 reads as "one or the other" at a glance and fills the pane like a designed block; A2 gives longer rows that are quicker to read. Both hold the longest Path text in the design doc (95 characters).

**Card art (both variants):** fill sprite tinted Window + grain; frame `Frame_Box_Small_01`.

| State | Frame | Name | Text | Extra |
|---|---|---|---|---|
| Not chosen yet (both cards) | Frame | Body | Body | none |
| Chosen card | Selection | Selection | Body | diamond + vertical gradient glow at 22% |
| The other card | Frame | Muted | Muted | whole card at 45% alpha |

The cards are not buttons: no hover state, no click, no brackets. The Path is still picked in play.

### A.3 States

| State | Header | Description | Stats | PATH row status (right-aligned) | Cards |
|---|---|---|---|---|---|
| Weapon, Knight | "Greatsword" / "Weapon", no pips | the weapon's text | Knight weapon set | see below | weapon Paths |
| Weapon, Sorcerer | "Staff" / "Weapon", no pips | **new text needed, see A.4** | Sorcerer weapon set | see below | Staff Bolt Paths |
| Skill, Path not chosen | name, "Frost skill", pips | `skill.effect` | skill set | "Not chosen yet" (16, Muted) | both normal |
| Skill, Path chosen | same | same | same | the Path's name (16, Selection) | chosen lit, other dimmed |
| Skill with no Paths | same | same | same | PATH label and cards are not drawn | none |
| Empty skill slot | Not selectable, as today. Hover and focus skip it; the pane keeps the last selection. The weapon is selected when the tab opens, so the pane is never blank. |

List-row text stays: "Path not chosen", or the Path's name.

### A.4 Player strings (Skills pane)

| Where | String |
|---|---|
| Kind row | "Weapon" Â· "Skill" Â· "Frost skill" Â· "Hex skill" Â· "Blood skill" Â· "Bone skill" |
| Section labels | "STATS" Â· "PATH" |
| Stat names | "Damage" Â· "Attack speed" Â· "Foes per swing" Â· "Reach" Â· "Projectile damage" Â· "Extra projectiles" Â· "Range" Â· "Cooldown" |
| PATH status | "Not chosen yet" Â· or the chosen Path's name |
| Knight weapon text (existing) | "Greatsword. Two hands. Slow, wide swings. Strikes 5 foes and throws them back." |
| Sorcerer weapon text (**new**; `Weapons.Staff` has no text today, so the Sorcerer's pane shows a blank description) | "Staff. Casts homing Staff Bolts: one, then two, then three. The third cast bursts." |
| Empty list rows (existing) | "Empty" Â· first one only: "Your next level-up can fill this." |

Path names and Path texts come from the skill data unchanged (for example "Marshal's Cleave" / "Every third swing cleaves all around you and throws foes back."). The builder scans every Path text and skill text of both heroes for the banned words (checklist) and for hero-wrong words: no "sword", "swing" or "blade" in a Sorcerer text, no "bolt" in a Knight text.

### A.5 Patterns followed

| Choice | Pattern |
|---|---|
| Order: icon and name, kind and Domain, pips, text, stats, upgrade choice | Diablo IV skill tooltip order (name, rank, tags, stat rows, effect text) |
| Two Paths as two separate cards, chosen lit, other dimmed | Diablo IV skill upgrade nodes: mutually exclusive, each with its own short text |
| Description always on the pane | Halls of Torment shows the ability text on its trait screen |
| Short two-column stat table | Brotato's split stat panel; our own accepted Stats tab |
| Shown value = applied value, one value only | Last Epoch made tooltip values match applied values |

---

## B. Runes tab

**Why it reads badly today:** four framed Domain boxes are drawn for a pouch that holds nothing, so the page shows more empty containers than content. "Empty socket" is printed four times (twice under the weapon, twice in the right pane). The right pane says "blade" to a hero holding a staff.

**The fix in one sentence:** the socket carries its own name and a "what to do" row, the pouch is one tray that shows only the runes you have (and is a single sentence when you have none), and every title is built from the hero's weapon.

Facts this design relies on (from `RuneBook`): 8 runes exist, 2 per Domain; 2 sockets; a socketed rune is not shown in the pouch. So the pouch never holds more than 8 stones.

### B.1 Left pane layout (window-local px, as in `BuildEmbedded`; screen = +280, +100)

| Block | x | y | w | h | Content |
|---|---|---|---|---|---|
| Weapon label + look name | 36 | 128 | 760 | 28 | "YOUR GREATSWORD" / "YOUR STAFF" (16, Accent) + look name at x 224 (18, Body). Unchanged. |
| Weapon picture strip | 36 | 162 | 760 | 150 | Unchanged |
| Socket block 1 / 2 | 36 / 428 | 324 | 368 | 164 | Was 144 high. Ring 64x64 centred on the same spots as today. |
| Â· socket name | +4 | +70 | 360 | 22 | 16 caps, Accent, centred: the socket's place on the weapon |
| Â· row 1 | +4 | +92 | 360 | 28 | 20, centred, auto-size min 16 |
| Â· row 2 | +4 | +120 | 360 | 44 | 16, centred, up to 2 rows |
| Rule | 36 | 500 | 760 | 2 | |
| "RUNE POUCH" label | 36 | 516 | 760 | 24 | Section label with rule; right-aligned count on the same row (16, Muted) |
| Pouch tray | 36 | 548 | 760 | 116 (B1) / 136 (B2) | See B.3. Not drawn when the pouch is empty. |
| Notice row | 36 | 768 | 760 | 24 | 16, Muted. See B.5. |

**Socket names** (they match the socket objects on the models): Knight "HILT" and "TIP"; Sorcerer "SHAFT" and "HEAD". Left/right order stays as the code has it per weapon.

**Socket states**

| State | Ring | Row 1 | Row 2 |
|---|---|---|---|
| Open, no runes owned | well + ghost stone (`stones[0]`, Muted at 25%), no glow | none | "Lords and elite battles carry runes." (Muted) |
| Open, runes in the pouch, on the map | well + ghost stone; Selection brackets on hover | none | "Pick a rune from the pouch." (Muted) |
| Open, runes in the pouch, in battle | well + ghost stone | none | "Set a rune here on the map." (Muted) |
| Filled | stone in its Domain ink + glow | rune short name, Body ("Still Winter") | the existing short effect sentence (`SocketEffect`), Body |
| A rune is held over it (map only, existing) | as today | occupant's name or blank | "Fits here" Â· "Swap: Still Winter back to the pouch" |

The words "Empty socket" are removed everywhere. An open socket is shown by the ghost stone, not by a label.

### B.2 Right pane (pane-local px)

| Block | x | y | w | h | Content |
|---|---|---|---|---|---|
| Title | 16 | 16 | 464 | 40 | Heading font 30, Selection. Text from the hero's weapon, see B.5. |
| Socket block 1 | 16 | 70 | 464 | min 104 | Ring 72x72 at x 16. Text column at x 102, w 378. |
| Â· socket name | 102 | +0 | 378 | 22 | 16 caps, Accent: "HILT" |
| Â· rune name | 102 | +22 | 378 | 40 | Body font 30, auto-size min 22, Selection (as today). Open socket: "No rune set" at 20, Muted, with the ghost stone in the ring. |
| Â· Domain row | 102 | +62 | 378 | 24 | Domain icon 20 + Domain word (16, Domain ink). Filled only. |
| Â· effect | 102 | +86 | 378 | measured | 18, Body: the full rune text (`rune.Line`, already per hero). Filled only. |
| Socket block 2 | 16 | block 1 bottom + 14 | 464 | min 104 | same |
| Sorcerer note | 16 | block 2 bottom + 14 | 464 | 24 | Sorcerer only, at least one rune set. 16, Muted. |
| Kept note | 16 | 628 | 464 | 24 | Pinned to the bottom. 16, Muted. |

Tallest case (two runes with 4-row texts): block 1 ends about 258, block 2 about 446, note 484. Clear of the kept note at 628.

Hovering a pouch rune (existing behaviour, new title): the two socket blocks are replaced by that rune's block (stone 72, name, Domain row, full text), and the title becomes "IN YOUR POUCH". Holding a rune keeps "IN YOUR HAND" and the "COMES OUT" caption as today.

### B.3 The pouch: two variants for the owner to pick

Both show **owned, unsocketed runes only**, in Domain order (Frost, Hex, Blood, Bone), packed from the left. No per-Domain boxes, no placeholders for runes not yet found. Tray art: `style.Inset` (fill sprite tinted Inset + grain, `Frame_Box_Small_01` frame).

**B1. Stone strip (recommended).** Tray 760x116. Up to 8 slots of 92x100 starting at x 12, y 8.
Slot: stone 56x56 centred at the top (ring + well + stone in Domain ink, as the tiles today); below it the rune's short name, 16, Body, centred, w 88, up to 2 rows ("Black Draught" wraps to two). Domain icon 16 px (Domain ink) on the stone's lower-right corner. Hover: Selection brackets and scale 1.12 (existing).

**B2. Name plates.** Tray 760x136, no outer frame needed: 4 columns x 2 rows of plates 184x64, gap 8. Plate: stone 48x48 at (8,8); short name at (64,8) w 112, 18, Body, one row, auto-size min 16; Domain word at (64,36), 16, Domain ink. Plate art = card art from A.2. Hover: Selection frame.

Taste call: B1 looks like a pouch of stones and stays small; B2 is more readable (bigger names, the Domain spelled out) but is a second grid of boxes on a page that was just criticised for boxes.

**Pouch states**

| State | Count text (right of "RUNE POUCH") | Tray |
|---|---|---|
| 0 runes owned | none | Not drawn. One sentence at (36, 556), 18, Muted: "No runes yet. Lords and elite battles carry them." |
| A few owned, some in the pouch | "3 of 8 found" | stones packed left |
| Owned, but every owned rune is set | "2 of 8 found" | Not drawn. One sentence: "Every rune you have is set." |
| Both sockets filled, spares in the pouch | "5 of 8 found" | stones packed left |
| All 8 | "8 of 8 found" | 6 stones |

"Found" counts every rune owned, set or not. While a rune from a socket is held (map only), the existing "Back to the pouch." text and brackets appear on the label row and around the tray; if the tray is not drawn, the brackets wrap the sentence row (760x56) so there is still a place to drop it.

### B.4 Full-page states to render

| # | Hero | Runes | Expect |
|---|---|---|---|
| 1 | Knight | 0 owned | "YOUR GREATSWORD", two ghost sockets HILT / TIP with "Lords and elite battles carry runes.", pouch sentence, right pane "ON YOUR GREATSWORD" with two "No rune set" blocks, kept note |
| 2 | Sorcerer | 0 owned | same with "YOUR STAFF", SHAFT / HEAD, "ON YOUR STAFF"; no Sorcerer note |
| 3 | Knight | 3 owned, 1 set, in battle | one filled socket, one open with "Set a rune here on the map.", pouch with 2 stones, "3 of 8 found", notice "You can change runes on the map." |
| 4 | Sorcerer | 3 owned, 1 set, on the map | open socket says "Pick a rune from the pouch.", notice "Pick a rune, then pick a socket.", Sorcerer note shown |
| 5 | Knight | both sockets filled, 3 in the pouch | two filled blocks left and right, no ghost anywhere |
| 6 | Sorcerer | 2 owned, both set | pouch sentence "Every rune you have is set.", "2 of 8 found" |
| 7 | either | hovering a pouch rune | right pane "IN YOUR POUCH" + that rune |

### B.5 Player strings (Runes tab)

| Where | Knight | Sorcerer |
|---|---|---|
| Weapon label | "YOUR GREATSWORD" | "YOUR STAFF" |
| Socket names | "HILT" Â· "TIP" | "SHAFT" Â· "HEAD" |
| Right pane title | "ON YOUR GREATSWORD" | "ON YOUR STAFF" |
| Right pane title, pouch rune hovered | "IN YOUR POUCH" | same |
| Right pane title, rune held (existing) | "IN YOUR HAND" | same |
| Caption on the socket a held rune replaces (existing) | "COMES OUT" | same |
| Open socket, right pane | "No rune set" | same |
| Open socket row, nothing owned | "Lords and elite battles carry runes." | same |
| Open socket row, on the map | "Pick a rune from the pouch." | same |
| Open socket row, in battle | "Set a rune here on the map." | same |
| Held rune over a socket (existing) | "Fits here" Â· "Swap: {rune} back to the pouch" | same |
| Pouch label | "RUNE POUCH" | same |
| Pouch count | "{n} of 8 found" | same |
| Pouch, nothing owned (existing) | "No runes yet. Lords and elite battles carry them." | same |
| Pouch, all set | "Every rune you have is set." | same |
| Pouch drop target (existing) | "Back to the pouch." | same |
| Notice, on the map with runes | "Pick a rune, then pick a socket." | same |
| Notice, in battle with runes (existing) | "You can change runes on the map." | same |
| Sorcerer note | (not shown) | "Your Staff Bolts take the colour of the rune in your staff." |
| Kept note | "Runes stay with you when you fall. A new game clears them." | same |

Rune names, short effect sentences and full rune texts are the existing data (`RuneBook`, `SocketEffect`), unchanged. The title must be built from the hero's weapon type, not from a constant: the `OnBlade` constant goes.

### B.6 Patterns followed

| Choice | Pattern |
|---|---|
| Open socket = a dark well with a ghost stone, no "empty" label | Diablo IV draws an empty socket as a dark circle on the item, no text |
| The socket carries the instruction ("Pick a rune from the pouch.") | V Rising: the socket is the place you act (Edit Socket â†’ fitting jewels â†’ Equip) |
| Sockets named for the weapon, title from the weapon | Path of Exile 2 keeps sockets beside the thing they change, and renamed its socket term to fit the item |
| One collection of what you own, Domain shown on each stone, "n of 8 found" | Diablo IV Codex: a filtered collection, not an empty box per category |
| The pouch grows as you win runes; nothing drawn for what you lack | Last Epoch's idol space grows with progress |

---

## C. Mockups for the owner

Rendered from the player build with the real sprites (no drawn stand-ins), 1920x1080, to `docs/review/build_window_mocks_15dec/`; deleted after the owner's review.

| File | Shows |
|---|---|
| `skills_A1_knight.png`, `skills_A2_knight.png` | Weapon selected, Path not chosen |
| `skills_A1_knight_chosen.png`, `skills_A2_knight_chosen.png` | A Frost skill with pips, Path chosen |
| `skills_A1_sorcerer.png` | Staff selected |
| `runes_state1.png` | 0 owned, Knight (B1 and B2 look the same here: no tray is drawn) |
| `runes_B1_state3.png`, `runes_B2_state3.png` | a few owned, Knight |
| `runes_B1_state5.png`, `runes_B2_state5.png` | both sockets filled |
| `runes_B1_state4_sorcerer.png` | Sorcerer, staff wording |

## D. Builder checklist

1. 1920x1080, Knight and Sorcerer both rendered for every state in A.3 and B.4.
2. No text overflow, clipping or overlap: run the layout audit on every state; test the longest strings: "Rune of the Black Draught", the Marrow Crown and Open Wound rune texts (Sorcerer version), the longest Path text of each hero, a skill with 12 pips.
3. Text search of every string on both pages, both heroes: no "Empty socket", no "blade" in any title, no "pays", no "Fork", no "line" / "lines", no "at rank", no "â†’" between two values, no key caps or key hints.
4. Sorcerer pages contain no "sword", "swing", "greatsword" or "blade"; Knight pages contain no "staff" or "bolt" (rune texts included).
5. Sorcerer weapon selected: the description is not blank.
6. Colours: only the tokens in section 0. No new colour literals. No flat fills: every card, plate and tray is a sprite fill + grain + frame.
7. Only the sprites in section 0. No new art, no generated shapes.
8. Path cards have no hover, click or bracket state. The Path cannot be changed from this window.
9. Chosen Path: chosen card lit and marked, the other at 45%; PATH row shows the Path's name. Not chosen: both normal, "Not chosen yet".
10. Runes with 0 owned: no pouch frame, no Domain boxes, exactly one sentence; two ghost sockets; nothing says "empty".
11. Pouch never shows a rune that is set, never shows a rune that is not owned; "n of 8 found" equals owned runes.
12. In battle the page is look-only (no brackets on hover, notice shown); on the map pick-then-place still works, including dropping a rune back when the tray is not drawn.
13. Stats and Domains tabs pixel-identical before and after.
14. Play it like the owner: open the window in a battle and on the map with each hero, tab through all four tabs, close with Esc.

## E. Open points for the lead

1. **Staff weapon text is new** (A.4). It restates the 12 Dec rule (one, two, three bolts; third cast bursts). Confirm before it ships.
2. **"Not chosen yet"** is kept. If the game has one fixed moment where a Path is offered, a clearer status would name it; I did not find that moment stated for certain, so I did not write it.
3. **Sorcerer note** says the bolts take the colour of "the rune in your staff". With two runes set, the code decides which socket colours the bolt; if it is always one socket, name it ("â€¦the rune in the head of your staff").
4. **Kept note** uses "A new game clears them." Match the exact menu wording if the button text differs.
5. Socket names HILT / TIP / SHAFT / HEAD are new on screen (the design doc mentions "SHAFT SOCKET"). If the owner dislikes naming them, the fallback is no name row at all: ghost stone + the instruction row only.

