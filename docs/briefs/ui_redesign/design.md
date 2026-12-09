# UI redesign: march map, hover card, battle spoils, rune taken, passive cards (2026-12-09)

_Design only. No game code, scene, prefab or asset was changed. Everything here is a mockup for the owner to judge._

Owner notes answered: 1 (march map layout), 3 (hover design), 2 (spoils popup), 7 (rune taken), 8 (passive cards).
Research used: `docs/briefs/ui_research_march_map.md` and `docs/briefs/ui_research_results_runes_cards.md`.

## Files

| File | What it shows |
|---|---|
| `map_a.png` / `map_a.html` | March map, **option A**: details live on the node; hover card open on an elite battle |
| `map_b.png` / `map_b.html` | March map, **option B**: one docked list in the sea; the focused battle opens inside it |
| `spoils.png` / `spoils.html` | Battle spoils, shown on the march map after the battle |
| `rune.png` / `rune.html` | Rune taken: socket choice |
| `card_passive.png` / `card_passive.html` | New passive card between the two real active cards (real capture behind it), with today's card as a small reference |
| `card_passive_states.png` / `.html` | Passive card: normal, hover/focus, a second passive |
| `_build/` | The generator: `lib.py` (sprite and 9-slice helpers), one script per screen, `render.sh` (headless Edge), `used.txt` (every PNG referenced) |

To rebuild: `python _build/map.py` (or `spoils.py`, `rune.py`, `card.py`), then `_build/render.sh map_a map_b spoils rune card_passive card_passive_states`.

## How the mockups are made

- Every plate, frame, button, socket and icon is one of the owned Synty PNGs, loaded by `file:///` path. Frames are 9-sliced
  with CSS `border-image`, using the sprite borders from the `.meta` files, as the game does.
- The pack's `_Background` sprites are white shapes that the game tints. The mockups tint them the same way (the sprite is the
  mask, the fill is the tint multiplied with the game's own `GM_CardLeather.png` grain). No panel is a flat fill.
- Fonts are the game's: Pirata One (titles, place names) and LT Museum Bold (everything else), loaded from the Synty font folders.
- Three things are shown as crops of real captures, because they are live renders or kept as they are: the domain flag
  (`40_reward_p1_line3.png`), the greatsword (`40_reward_p2_line3.png`), today's passive card (`levelup_card_03.png`).
- The map behind the map, spoils and rune mockups is `Logs/fields_map/demon_fields_full.png`, a clean capture of the land with no
  UI. `03_map.png` has the old UI baked in. The dressing on the land is slightly older than today's build; the node positions in
  the mockups are sample positions, not the real ones.
- The screen dim behind the spoils and rune windows is a plain dark scrim plus the pack vignette. It is not a panel.
- Sample numbers and names (412 kills, Mirewake, and so on) are placeholders. The strings follow the code's wording.

### Shared parts (all five pieces)

| Part | Sprites | Notes |
|---|---|---|
| Window | `SPR_DarkFantasyMenus_Frame_Box_Large_04` + `_Background` tinted dark slate | Same window the game uses today |
| Map plate / row / tile | `SPR_DarkFantasy_Frame_Box_Medium_05_Variant_01` (or `_02`) frame, `SPR_DarkFantasy_Frame_Box_Medium_23_Background` tinted | Plain iron, no red in the frame |
| Inner plate, title plate | `SPR_DarkFantasy_Frame_Box_Medium_23_Variant_01` + `_Background` tinted | Thin iron line |
| **Button** | `SPR_DarkFantasyMenus_Frame_Bar_Large_17` + `_Background` | New. See "Buttons" below |
| Key cap | `ICON_Input_PC_Button_Clean` tinted parchment, dark letter; `ICON_Input_PC_Enter_Clean`, `Arrow_Left/Right_Clean`, `Mouse_Left_Clean` | |
| Rune / spoil socket | `SPR_DarkFantasy_Ring_Small_12_Variant_01` + `_Background` | The game's rune socket |
| Node socket | `SPR_DarkFantasy_Frame_Diamond_04` (battle), `SPR_DarkFantasy_Frame_Diamond_Small_01` (elite, Lord, Keep: red), `SPR_DarkFantasy_Frame_Diamond_01_Background` tinted | |
| Rules and captions | `SPR_DarkFantasyMenus_Line_Horizontal_02`, `SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01` | |
| Focus glow | `SPR_DarkFantasyMenus_FX_Glow_01` tinted gold | |
| Domain icons | Frost `Status_Cold_01`, Hex `Status_Cursed_01`, Blood `Status_Bleeding_01`, Bone `Status_BrokenBones_01` (the ones `GMMapArt` already holds), tinted with `GMMenuStyle.DomainInk` | |

**Buttons.** Today's button plate is `Frame_Bar_Large_05`, drawn so thin that it reads as a text line. The mockups use
`Frame_Bar_Large_17` (an iron bar with pointed ends, no red in it), at 44 to 62 px high, with a key cap inside it.
States: normal = iron frame, dark slate fill, parchment text. Hover/focus = gold frame tint, warm fill, gold glow behind, the
key cap shown. Disabled = frame at 55% brightness, grey text, no key cap. Pressed = fill one step darker, 2 px down, for 0.08 s.

**Colour rules applied.** Red appears only on: the elite and Lord node sockets, the ELITE BATTLE tag, the Captain row icon, the
Lord and Keep pips in the header, the fallen Lord glyph, and the "Elites slain" icon. Purple appears only as the Hex domain ink
(the Hex spoil badge and the Hex rune). Gold = spoils and focus. Green = lines you won. No pink. The mockups avoid a Blood
example because `DomainInk(Blood)` is a rose colour (218, 141, 163); see open choices.

**Words.** "Spoils", "Win", "Carries", "Path" only. No "pays", "gives", "Fork". No rank numbers, no "at rank" teasers.

---

## 1. March map layout (note 1)

**Problem.** The choice plates sit in a row along the bottom right (up to 1222 px wide). The land runs from bottom left to top
right, so the row covers the lower lines and their points. The plates are also forms of key/value text, far from the territory
they describe.

**References.** Slay the Spire, Hades doors, Inscryption, Darkest Dungeon II: the node carries the meaning and there is no card
row on the map (research patterns 1, 2, 3). Slay the Spire and Monster Train: the goal and the bosses are visible from the first
screen (pattern 7). Vampire Survivors stage select and Total War: one list with a detail area, docked where the map is not
(pattern 3, second half). Option A follows the first group, option B the second.

### Shared by A and B

| Element | Position and size | Sprites | Content |
|---|---|---|---|
| March plate | 40, 34, 420 × 92 | Medium_05 plate | "Line 4 of 9" (28 px), "THE MARCH" (18 px, bronze), and nine pips at y 98, 43 px apart |
| Pips | 18 to 26 px | `Frame_Diamond_01_Background` tinted + `Frame_Diamond_04` | Green = won, gold with glow = this line, grey = ahead, **red = a Lord line or the Keep** (larger pip for the Keep) |
| Runes button | 44, 138, 180 × 48 | Button, key cap G | "Runes" |
| Skills button | 230, 138, 230 × 48 | Button, key cap Tab | "Skills and stats" |
| Prompt plate | 558, 34, 804 × 68 (506 wide for the plain prompt) | Medium_05 plate | The three existing prompts. A red skull or helm glyph on the left when the line holds an elite or a Lord |
| Won marks | 44 px | Diamond, green fill, `Map_Flag_01` | Lines you won on |
| Passed marks | 34 px | Diamond, grey fill | Territories passed by |
| You are here | 54 px + plate 156 × 38 below | Diamond, green fill and glow | "You are here". Hides if a card would cover it (as today) |
| **Choice node** | 68 px socket (76 px focused) | Diamond; icon inside: `Status_Attack_02` battle, `Map_Skull_01` elite, `Icon_Helmet_01` Lord, `Map_Home_01` Keep | Red socket for elite, Lord, Keep. Warm glow on every choice, gold glow on the focused one |
| Key number | 28 px, bottom left of the socket | Key cap | 1 / 2 / 3 (not on screen today) |
| Spoil badge | 38 px, bottom right of the socket | Rune socket + Domain icon in Domain ink | Which Domain the spoils belong to |
| Key hints | A: 1466, 1010, 428 × 46 in the sea | Small plate, key caps | "1 2 3 Choose · ← → Look · Enter March" |

Nothing is anchored to the bottom row. The top-left plate and buttons sit over the mountains, where the land has no points.

### Option A: details on the node (`map_a.png`)

- Each choice has a **name tag** under its socket (Pirata One 25 px, small plate, about 30 + 15 px per letter wide, 36 high). The
  tag of an elite or Lord has a dark red fill.
- Hover or focus opens **one** card beside the node (see piece 3). No other panel exists.
- With a controller or keyboard, the focused node's card is always open.
- The land stays fully visible; the cost is that the full details of only one option are on screen at a time. The name, kind,
  key number and spoil Domain of all options are always visible on the nodes.

### Option B: one docked list in the sea (`map_b.png`)

- Nodes carry no name tag. One list sits in the bottom-right sea: 520 px wide, right edge at 1892, bottom at 1066.
  **Safe box: x ≥ 1320, y ≥ 620.** The land never reaches that box, so no point can be covered. The list grows upward; with
  three options and one open it is 454 px tall (top at 612).
- One row per option, 54 px: key cap, kind socket, name (Pirata One 30 px), then the spoil (Domain icon + "+2 Frost") or the red
  ELITE BATTLE tag.
- The focused row opens downward and shows the same THREAT and SPOILS block as the hover card, plus "Blackfen field" and the
  "Enter: March here" prompt. Only one row is open at a time.
- Hovering a node on the land focuses its row; hovering a row lights its node. No floating card is used in B.
- B keeps a comparison list on screen (closer to today's plates), at the cost of a permanent panel.

**Focus order (A and B).** Options left to right by screen position: ← / → or D-pad move, 1 / 2 / 3 jump, Enter / A marches.
G / Y opens Runes, Tab / Start opens Skills and stats. Default focus: the first option. Up from the options reaches the two
buttons (Runes, then Skills and stats); Down returns to the last focused option.

**States.** Node normal: warm glow, slow pulse as today. Node focus: 76 px, gold glow (gold frame tint on battle nodes; elite and
Lord sockets stay red). Other nodes while one is focused: glow drops to half; their territories are not dimmed. Pick: the
existing 0.24 s flare. Buttons: see "Buttons".

---

## 3. Hover card on a point (note 3)

**Problem.** Today's card is a second form of key/value rows plus one sentence. It has no icon, no grouping, and nothing says
"this is the danger" or "this is what you win". It also repeats three rows of the plate.

**References.** Diablo IV sigils and Across the Obelisk corruptions: split the harm from the gain (pattern 4). Darkest Dungeon II
roads, Vampire Survivors stage stats, Brotato items: icon first, short signed lines (pattern 5). Hades: a small mark for a
harder room (pattern 2).

**Layout (470 px wide, height by content: about 360 px for a battle, 440 px for an elite with a rune).**

| Block | Size | Sprites | Text |
|---|---|---|---|
| Card plate | 470 wide | Medium_05 plate, dark fill | |
| Head | 96 px | 62 px kind socket (red for elite / Lord / Keep) | Name, Pirata One 36 px, gold. Under it `Map_Flag_01` + "Blackfen field" (18 px, muted). Right: red ELITE BATTLE tag 150 × 28 (`Frame_Bar_Small_01` tinted) |
| THREAT | caption + 38 px rows | Caption rule in dull red for elite / Lord, bronze otherwise | Row 1 (elite / Lord only): red `Map_Skull_01` + "Captain Corvin Blackbriar", or helm + "Lord Vael Marrowcrown". Row 2: faction icon (`Map_Monster_01` Cinder Host, `Status_Dead_01` Pale Court) + "Held by Cinder Host". Row 3: `Status_Attack_02` + the battle line ("4 waves. Ends when the Captain falls.") |
| SPOILS | caption + rows | Gold caption rule | Points: Domain icon in Domain ink + "+2 Frost" (26 px, gold). Lord: "+3 Bone · Bone Storm". Rune: 44 px rune socket with the rune's icon + rune name (22 px, gold) + its effect sentence under it (18 px, up to two lines), or "You already carry this rune." Keep: "The Storm opens" / "The march is won" |
| Foot | 44 px | Key cap + mouse icon | "2 / click: March here" |

Text sizes: rows 22 px parchment, captions 17 px, sub-lines 18 px. The longest row, "4 waves. Ends when the Captain falls.",
is 345 px in a 400 px column.

**Placement rule.** The card opens beside the node with a 40 px gap, on the side that covers **no** choice socket, no key
number and no spoil badge; try right, left, above, below in that order, and keep 16 px from the screen edges. In the mockup
node 2's card opens right because nodes 1 and 3 are to its left. A short gold tick (`Indicator_Line_Horizontal_01`) joins the
node and the card. No arrows.

**States.** Opens 0.12 s after hover (fade + 8 px slide), closes at once. Focus by controller opens it with no delay.

Everything in research table A.5 is kept: name, field, held by, kind and tag, Lord / Captain, battle line, spoils lines, rune
sentence and the "already carry" lines, key number, past marks, "You are here", hover brightening, pick flare, the result panel
(untouched).

---

## 2. Battle spoils (note 2)

**Problem.** The popup appears the instant the last foe dies, over the battlefield. The page shows the Domain gain three times
(flag, gains panel, bonus ladder) and nothing about the battle.

**References.** Darkest Dungeon and Deep Rock Galactic: the summary comes after you leave, in the hub (pattern C1). Vampire
Survivors and Risk of Rain 2: lead with kills, damage dealt, damage taken, time. Vampire Survivors, Halls of Torment, Hades II:
damage by source, top one highlighted. Vampire Survivors: one DONE button, unlocks only when something unlocked.

### Flow (decided)

1. **In the field, last kill:** the banner "THE FIELD IS YOURS" with the place name under it (the banner the game already shows
   outside a march), held about 2 s, no menu, the hero still controllable. Elite: "<NAME> IS FALLEN" / "His rune is yours." and
   the rune flight, as today. Lord: rune flight, "THE LORD IS FALLEN" / "Take his Sigil.", the orb flight, then the same 2 s.
2. Fade out, load the march map.
3. **On the march map:** the taken field's node turns green (won mark), then the spoils window opens over the map 0.4 s later.
   The map stays visible round it (30% dim).

### Layout (`spoils.png`): window 1620 × 808 at 150, 130

| Element | Position (window-relative) and size | Sprites | Content |
|---|---|---|---|
| Title plate | 44, 34, 700 × 68 | Title plate; glyph 38 px | "FIELD TAKEN · <place>" (flag glyph, gold), "ELITE BATTLE WON · <place>" (skull, red), "<LORD> IS FALLEN" (monster glyph, red). Pirata One 42 px |
| Place line | 770, 34 | | "Marrowgate · Line 3 of 9" (22 px, muted) |
| Screen name | right, 34 | | "BATTLE SPOILS" (20 px, bronze, spaced) |
| **Domain flag** | 56, 140, 232 × 556 | `GMDomainBanner` as it is today | Unchanged: cloth, sigil head, "6 points", nine pips with the fill animation |
| THE BATTLE | 330, 146, 560 wide | Caption | |
| Six stat tiles | 2 × 3 grid, each 274 × 96, 12 px gaps, from 330, 184 | Inner plate; 60 px socket with icon | Kills (`Map_Skull_01`), Battle time (`Status_Time_01`), Damage dealt (`Status_Attack_02`), Damage taken (`Status_Defense_01`), Elites slain (`Map_Monster_01`, red), Flasks used (`Map_Potions_01`). Value 38 px, label 19 px muted |
| TOP DAMAGE | 330, 514; plate 560 × 150 | Inner plate; bars from `Frame_Bar_Small_01_Background` tinted | Top three sources: name, bar, share. The first is gold. Bars are scaled to the top source |
| SPOILS | 930, 146, 640 wide | Caption (gold) | One plate per thing won, each with a 60 px socket icon, a gold head line and one or two lines |
| Row: points | 112 px | Domain icon | "+3 Bone"; the two stat rows with before → after ("Projectile damage 12% → 24%") |
| Row: unlocked | 112 px, only when a bonus was earned | `Menu_Lock_Open_01` | "Unlocked · Ossuary", its line, "It lasts for the rest of this march." |
| Row: sigil | 88 px, Lords only | `Sigil_04` | "Sigil taken · Bone Storm" + its line |
| Row: rune | 118 px, only when a rune was won | The rune's icon | "Rune taken · <name>" + its line. Button "Choose a socket" 212 × 44 opens piece 7 |
| Next bonus | one line under the rows | | "Next Bone bonus: Charnel Crown · 3 more Bone points" (replaces the whole ladder) |
| Cards waiting | bottom left, only when > 0 | `Menu_Notification_01` | "Cards waiting: 1" |
| **Continue** | bottom right, 330 × 62 | Button, focus state, key cap Enter | "Continue" while a rune, sigil choice, new look or cards wait; "Back to the map" when nothing does |

**Kept from today.** First-points line ("Bone skills can now appear on your cards: …") and the "None of your skills … yet" hint
go under the points row as a third line. "You already carry his rune." replaces the rune row's button. **Sigil choice** (already
carrying another sigil): the sigil row grows to 150 px, its head reads "CHOOSE YOUR SIGIL", and it holds two buttons side by
side, "Take Bone Storm" and "Keep Red Tide", 280 × 48 each; Continue is disabled until one is picked. The New look page is
untouched and still follows.

**Stats and where they come from.** Kills `RunResult.kills`; time `RunResult.time`; damage taken `RunResult.damageTaken`; elites
slain `RunResult.elitesSlain`; flasks used `RunResult.flasksUsed`; top damage `RunResult.damageShare` (top three of the six
kept). **Damage dealt needs one new field** on `RunResult` (the total is already summed in `Battle.End()`; research A4). Numbers
over 9,999 shorten to "186k".

**States.** Tiles count up over 0.6 s, one after another (0.08 s apart), after the flag's fill animation starts. Spoils rows
fade in top to bottom. Any key skips the counting. Continue has focus from the start but ignores input for the first 0.5 s, so
a held attack key cannot close the window.

**Focus order.** Continue (default) → Up: "Choose a socket" (or the two sigil buttons, left then right) → Down: Continue. Stat
tiles and plain rows are not focusable. Enter / A = Continue. Esc / B does nothing while a sigil choice is open, otherwise it
is Continue.

---

## 7. Rune taken (note 7)

**Problem.** A full-screen page (1800 wide) with a 1692 × 315 weapon bay, the question at the bottom, and three equal 540 × 64
text lines as buttons. The sockets on the weapon cannot be clicked, the swap is only explained after focus, and "pouch" looks
like a third socket.

**References.** Path of Exile and Diablo IV: the socket is the target (C3-1). Diablo IV imprint preview and Hades replacement
boons: say what is replaced on the choice itself (C3-2, C3-3). Slay the Spire 2 potions: decide on a small reward panel, with
"later" as the lesser action (C3-5).

### Layout (`rune.png`): window 1120 × 718 at 400, 176 (today: about 1800 × 960)

| Element | Position (window-relative) and size | Sprites | Content |
|---|---|---|---|
| Title plate | 40, 30, 360 × 62 | Title plate, `Sigil_02` glyph | "RUNE TAKEN" |
| Source | 420, 30 | | "from Vael Marrowcrown" |
| New rune | socket 112 px at 104, 176 | Rune socket, rune icon in Domain ink | Name 30 px gold; effect sentence 22 px, up to two lines |
| Caption | 44, 250 | Caption | "CHOOSE A SOCKET ON YOUR GREATSWORD" ("STAFF" for the Sorcerer) |
| Weapon | 596 × 96, centred at y 284 | The live `RewardWeaponStage` render, 40% of today's size | Two short ticks (`Indicator_Line_Vertical_01`) drop from the hilt and the tip to their tiles; the focused one is gold |
| **Socket tile × 2** | 500 × 180 at 48, 392 and at 572, 392 | Medium_05 `_Variant_02` plate; 96 px rune socket; button 186 × 44 | Label "HILT SOCKET" / "TIP SOCKET" ("HEAD" / "SHAFT"). **Empty:** "Empty", "Free socket.", button "Set here". **Full:** the rune's icon in the socket, its name, `Menu_Refresh_01` + "It goes back to the pouch.", button "Swap" |
| Pouch button | 48, bottom − 92, 330 × 52 | Button, key cap Esc | "Keep it in the pouch" |
| Pouch note | beside it | | "You can socket it later on the map, under Runes." |
| Key hints | bottom right | Key caps | "← → Move · Enter Set" |

The whole tile is the click target; the button inside it is what says "this can be pressed".

**States.** Tile normal: iron frame, slate fill, normal button. Tile hover/focus: gold frame, warm fill, gold glow, gold socket
ring, its button in focus state with the Enter key cap, its tick gold, and the matching socket on the weapon lights in the
rune's ink (the existing preview glow). Hovering a full tile also shows the old rune's effect sentence in place of "It goes
back to the pouch." after 0.4 s, so the player can compare. Pick: the existing 0.6 s seat glow, then the window closes back to
the spoils window. Pouch button: normal / focus as any button.

**Focus order.** Default: the first empty socket; if both are full, the hilt tile (the player must choose; nothing is swapped by
default). ← / → between the tiles, Down to "Keep it in the pouch", Up back to the last tile. Enter / A sets or swaps.
Esc / B = keep it in the pouch.

---

## 8. Passive cards (note 8)

**Problem.** A common passive is the only card whose kind tag has no plate: the word PASSIVE is muted grey text with two pips. Its
icon is the smallest (88 px), its body is a grey label and a number on bare leather, the stat is written twice ("+5% Cooldown
Reduction" under the name and again below), and the diagonal sheen crosses the text.

**References.** Slay the Spire: a Power card has a frame of equal weight to an Attack, never less; type by shape, rarity by
colour (C4-1, C4-2). Brotato and Hades: one large signed stat line with exact numbers (C4-4).

### Layout (`card_passive.png`, `card_passive_states.png`): same card size as today, 364 × 506

| Element | Position (card-relative) and size | Sprites | Content |
|---|---|---|---|
| Body | full card | `Box_01` + `GM_CardLeather`, `Vignette_Box_Large_01` | As the other cards. Rarity still tints the frame (iron, brass, gold) |
| Frame | full card | `Frame_Box_Large_04` | As the other cards |
| **Kind plate** | centred on the top edge, 216 × 42 | Title plate, dimmed frame | "PASSIVE", 21 px, **parchment** (not muted). Same plate as UPGRADE and NEW SKILL |
| Emblem | 210 px behind the icon, 14% | `SPR_FX_DarkFantasy_Sigil_Ring_Large_01` in the mockup | In the build: the Passive emblem the card already has (`GMCard.emblems[5]`) |
| Icon socket | **112 px**, centre y 128 | `Frame_Diamond_04` + background | The passive's icon. Same size as an upgrade |
| Name | y 206, 31 px | | "Quick Hands", parchment |
| Rule | y 258 | `Line_Horizontal_02` | |
| **Stat plate** | 34, 290, 296 × 150 | Medium_05 plate, near-black fill | Value "+5%" 56 px in the game's Positive green; label "Cooldown Reduction" 23 px **parchment**. The stat is written once |
| Foot | bottom − 56 | | "Always on", 18 px muted (optional, see open choices) |

A passive with more than one stat row, or a sentence, uses the same plate: the sentence at 22 px parchment, centred, up to four
lines; two stat rows as two signed lines ("+10% Area", "+5% Damage") at 28 px.

**States.** Normal as above. Hover/focus: gold frame tint and glow, as the other cards. The sheen sweep stays on the leather
but is drawn **under** the stat plate and the kind plate, so it never crosses text. Rare and legendary passives keep their
brass or gold frame; the plates do not change.

**Focus order.** Unchanged: 1 / 2 / 3, arrows, Enter.

---

## Open taste choices for the owner

1. **Map A or B.** A keeps the land clear and puts details on the node. B keeps a list of all options in the sea corner.
2. **Lord pips in the header.** The red pips say where the Lords and the Keep are before you get there. Keep them, or show plain
   progress only?
3. **Button art.** The mockups switch buttons from `Frame_Bar_Large_05` to `Frame_Bar_Large_17`. If approved, it should replace
   the button plate everywhere, not only on these screens.
4. **"Next Bone bonus" line** on the spoils window: one line names the next bonus and the points still needed. Drop it if it
   reads as a teaser.
5. **"Always on"** at the foot of a passive card: new wording, not in the game today. Keep, change or remove.
6. **Blood ink.** `DomainInk(Blood)` is a rose colour, which sits close to the "no pink" rule once it is used on icons and
   badges. A deeper blood red would then share red with threats. The mockups show Frost, Hex and Bone only.
7. **Spoils window opening.** It opens by itself when the map loads (as mocked), or waits for a click on the field just taken.
8. **Both sockets full.** The player must pick a socket or the pouch (as mocked); nothing is swapped by default.

## Art we do not own

Nothing needed. Every element maps to a sprite in InterfaceDarkFantasyMenus, InterfaceDarkFantasyHUD or InterfaceCore, or to the
game's own card leather. The only non-sprite parts are the three live renders named above.

---

## Owner decisions (2026-12-09) — these override anything above

- March map: **option A** (name tag under each node, one hover/focus card beside the node). Option B is dropped.
- **Never the word "Line" in player text.** The top-left plate reads **"Battle 4 of 9"** (with the nine pips). Same everywhere else the player sees "Line N of 9" (spoils header, Lord/elite banners, tooltips, run summary): use "Battle N of 9".
- Map header reads only **"Choose your next battle"**. No "- one is an elite battle" or any other suffix.
- Defaults the owner did not object to: thicker button sprite (Frame_Bar_Large_17) replaces the thin button plate everywhere; drop the "Next Bone bonus" line from spoils; keep "Always on" on passive cards; the spoils window opens by itself when the march map loads after a won battle, after a ~2 s "THE FIELD IS YOURS" beat in the field.
- Spoils/rune mockups: the sword render in the real game is the textured preview with rune fire/glow, not the flat crop in the mockup.
