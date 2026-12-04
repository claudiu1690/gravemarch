# Owner review, 1 December: map, runes, skills and stats (Fable, 2026-12-01)

**Design only. Nothing is built. Codex builds from this.** No web research was done for this page; the genre
references are from memory and marked where I am not sure.

**Looked at:** the nine 1920x1080 captures in `Logs/review_save/ui_audit/` (march_road, march_continue_road,
march_keep, march_result, march_runes, pause_runes, pause_domains, pause_skills, pause_stats) and
march_continue_road at 1280x720; `march_map_design.md`, `march_road_design.md`, `levelup_cards_design.md`;
`GMMarchMap.cs`, `GMRunesScreen.Layout.cs`, `.Domains.cs`, `.Sword.cs`, `GMMenuStyle.cs`, `MarchHide.jpg`.
**Not seen:** the Skills tab with no skills, the map's SKILLS AND STATS sheet (no capture of either; read from
code), the other 1280x720 captures, the sword's materials, the sprite index. Sprites chosen by name only are
marked **(by name)**: Codex checks each by eye and reports any that looks wrong instead of using it.

**Left out (Codex already has them):** SWAP THE TWO, sentence-case buttons, card edge fixes, new-enemy
announcements, the summoning bug.

**Units** are layout units on the 1920x1080 canvas. The canvas scales as one piece, x .667 at 1280x720; the
smallest text is caption 24 (16 real px at 720p), as today.

**Colours** (all from `GMMenuStyle`): Iron `#191B1E`, InsetIron `#111316`, IronTrim `#75797F`, Recess `#2A2C31`,
Parchment `#F1E3C2`, Muted `#BDB7AA`, Bronze `#B98C58`, Gold `#F2C25A`, Positive `#8FD6A6`; Domain inks Frost
`#8FD7FF`, Hex `#B18DF7`, Blood `#DA8DA3`, Bone `#F2E6C4`; Lord red `#FF6E5D` (Lords and the Keep only).

---

## 1. The march map

**What's wrong:** four kinds of line cross each other on a small strip of hide: the bronze ties from the side
cards to their nodes, a dotted two-way fork drawn at every future step, the dots running to the docked Pale Keep
badge, and the road dashes. The road also starts on the hide's bottom edge, and the Keep badge is pinned to the
screen corner (`PinKeep`, `KeepPin` 1490, 80) instead of standing at the castle.

### 1.1 Fixed in every option
**a. Three line kinds, nothing else.** Taken road: solid gold. The two open branches: pale dashes. The road
ahead: one thin dotted line. Remove the bronze ties (`site.tie`), the dots to not-chosen nodes, and any line that
ends on a screen-fixed plate.

**b. One trunk ahead.** A future step draws **one** node on its anchor and one dotted line, not two nodes and a
diamond. Only the step being chosen opens into two. After the choice the node not taken and its two branches
fade out in 0.4 s and are gone (today a bare recess and 18% dots stay).

**c. The road moves off the border.** New anchors (u, v; 0,0 = south-west corner of the hide):
(.30,.17) (.38,.26) (.45,.35) (.52,.44) (.50,.53) (.42,.62) (.40,.71) (.46,.80), then the Keep (d). Codex may
nudge an anchor by .02 to clear the river or a painted border. Today's road runs v .035 to .965, edge to edge.

**d. The Pale Keep is the castle.** Step 9's anchor is the gate of the castle model that already stands on the
hide (the `pale_keep` gatehouse; from the capture it is near u .50, v .93, **estimated**: Codex reads its real
position from the scene and reports it). The Keep node (136, red ring, castle mark) sits 40 below the gate so the
towers stay visible; "THE PALE KEEP / The Pale Regent" sits under the node. Delete `PinKeep` and `KeepPin`: the
Keep is never docked to the screen, on the road view or the result view. When the castle is off screen, the
header's last red pip is the only Keep marker.

**e. A bigger map.** The hide is drawn across the whole 1920 width (no side cards to fit between). Two zoom
stops replace 1.0 to 2.0; Codex measures the factors that give these results:
- **Near (default):** consecutive steps 170 apart on screen at the open step (about 2.7 on today's scale).
- **Far:** the whole road, start to castle, between y 190 and y 980 (about 1.5).
- **Pan limit:** the hide's bottom edge never rises above y 1040 and its side edges never enter the screen, so
  there is never bare table below the start. Step 1 therefore opens with its node near y 740, not on an edge.
- Hide tint stays .8, oak wash 20%, vignette as today. Wheel, drag, Space and pip clicks work as today.

**f. First look.** On a new march only: the view starts on the castle and glides down the road to step 1 in
1.6 s (ease in-out). Any key, click or wheel ends it at once. Later visits use today's 0.5 s ease.

**g. Result view.** Same road, same rules; the verdict panel stays where it is.

### 1.2 Option A (recommended): the card is sealed to its node
No side panels. Each open option carries its own card; the node is the card's seal, so there is no line at all
between them.

```
              [ header 560,22 800x150 ]
   +----------------+            +----------------+
   | picture        |      o     | picture        |      o  = next step, one node, dotted trunk
   | KEEP TERRACE   |      :     | GALLOWS HEATH  |
   | +3 Frost ...   |     / \    | Greater Blood..|
   | Pale Court ·4w |    /   \   | Pale Court ·4w |
   | [March ...]    |   /     \  | [March ...]    |
   +--------------(1)--'       '-(2)--------------+     (1)(2) = option nodes, 550 apart
                     \         /
                      \       /   pale dashes
                       ( flag )   COLD HARROW · You stand here
```

- **Open step position:** eases to (960, 600). Option nodes at x 685 and x 1235 (set the lens so they are 550
  apart at the near zoom), node size 108 (Lord 104).
- **Card:** 440 x 432, `style.Panel` on `Art.oak` tinted Iron, as today's cards; Gold frame when pointed at.
  Left option: card x 245 to 685, right option: x 1235 to 1675; both y = node y - 378 to node y + 54 (222 to 654
  at rest). The node's centre sits on the card's inner edge, 54 above its bottom, drawn above the card.
  A fixed step (1, 8, 9) has one node at x 960 and one card on its right, x 960 to 1400.
- **Card contents** (padding 28; the side nearest the node keeps 70 clear at the bottom 110):

  | y | h | What |
  |---|---|---|
  | 22 | 30 | caption 24: `BATTLE` Muted / `LORD BATTLE` / `FINAL BATTLE` Lord red; key badge 1 or 2 (pip 42, Bronze) at the right |
  | 56 | 150 | battlefield picture 384 x 150 (`MarchFields`, vignette 52%) |
  | 212 | 44 | name, display face 37, Parchment |
  | 258 | 6 | rule |
  | 270 | 44 | **the reward line** (point 6): Domain badge 40 + text, display 30, Domain ink |
  | 314 | 32 | caption 24 Muted: `Pale Court · 4 waves`. Lord card: Lord's name in Lord red, then the length on a second line (card and its top grow by 32) |
  | 352 | 64 | button 328 wide, on the outer side: `March to Keep Terrace` / `Fight Osric` / `Storm the Pale Keep` |

  Rows removed: Battlefield, Enemy, New enemy, Length as separate rows; the three-line reward box.
- **States:** rest (IronTrim frame, node Parchment, glow 28%); pointed at or keyboard focus (Gold frame, node
  rim Gold, glow 54%, its branch turns Gold, YOUR BUILD previews the gain: 6.3); chosen (the other card and its
  branch fade 0.2 s, as today). Lord and Keep nodes keep Lord red in every state.
- **Motion:** cards fade in 0.2 s with the branch draw (0.5 s); input is live from the first frame. Cards and
  nodes move together when the view moves; nothing is fixed to the screen except the header, YOUR BUILD and the
  buttons.
- **Pan and zoom with cards open:** at the near zoom, panning is limited so both cards stay fully on screen. On
  the way to the far zoom the cards shrink with the nodes; below 60% of the way they become chips (300 x 84:
  name, reward line) still sealed to their nodes. Keys 1 / 2 and node clicks pick from any view.
- **Node labels:** an open option has no separate label (its card names it). Current node: name + "You stand
  here" below it. Ahead: no label, except "A Lord waits here" under a Lord node.
- **Plates that stay:** header; MAIN MENU; YOUR BUILD 40, 828, 460 x 230 (6.3); the bottom buttons (5.1).
- **Why:** both rewards are readable at once without pointing, and nothing crosses the hide.

### 1.3 Option B: one docked panel, no lines
Road and trunk as 1.1. No cards on the map: each open node shows only its name and reward line beside it. One
detail panel at 1420, 160, 460 x 432 (contents as the card in 1.2) shows the option pointed at, option 1 by
default. The link is colour, not a line: the pointed node's rim and branch go Gold with the panel's frame. The
road is framed in x 60 to 1380 with the open step at (720, 600).
**Cost:** the two pictures and buttons are never side by side; comparing needs pointing.

### 1.4 Option C: two branches only
The hide becomes a backdrop at the far zoom, dimmed to 50%, showing the marched road in gold and the castle; no
panning. The choice is two cards centred on screen (560 x 560 at 380, 230 and 980, 230, contents as 1.2 with a
larger picture), each with a short gold branch drawn beneath it to its node.
**Cost:** the map stops being something you look around; the owner said he likes the map.

### 1.5 References
- **Slay the Spire, map screen:** a vertical road you scroll, the boss drawn at the top as the destination,
  nodes clicked directly with no detail panels or leader lines. I believe the map also scrolls down from the
  boss when an act opens (basis for 1.1f); not checked.
- **Monster Train, track choice after a battle:** only the next fork is shown, as two branches with their
  rewards on them (basis for 1.1b and Option C).
- **Hades, chamber doors:** the next step is chosen from doors that each show one reward symbol (Option C).

---

## 6. The battle card's reward text (belongs with the map card above)

**What's wrong:** three lines of bookkeeping ("+3 Bone points / Bone goes from 0 to 3. / Brittle Bones switches
on.") in a dark box; the prize reads like a ledger.

### 6.1 One line
| Case | Line on the card |
|---|---|
| Points, no bonus | `+3 Bone` |
| Points that switch a bonus on | `+3 Bone · unlocks Brittle Bones` |
| Rune that adds points now | `Greater Blood Rune · +2 Blood` |
| Rune that goes to the pouch | `Greater Blood Rune` |
| The Pale Keep | `Win the march` (Gold; no Domain badge, the `Map_Home` castle mark instead) |

Removed everywhere: "goes from 0 to 3", "switches on", "points" after the number, "Rune goes to your pouch."
The same line is used on the far-zoom chip and in "COLD HARROW TAKEN · +3 Bone".

### 6.2 Look
- No inset box. Domain badge 40 (the coloured octagon badge the Domains tab uses, ring and icon in Domain ink) at
  the row's left; text at x + 52, display face 30, Domain ink; the bonus name after the dot in Gold.
- If the line is wider than 384 it wraps once; the caption row below moves down 34. No auto-shrink below 26.
- **Motion:** when the card gets focus the badge pulses once (1.0 to 1.15 and back, 0.25 s) and one light sweep
  crosses the reward line (the sweep of `levelup_cards_design.md` 3.3). Nothing loops.

### 6.3 Where the detail went: YOUR BUILD
Plate 40, 828, 460 x 230. Rows: title (y 24); `Knight · Level 1 · 0 skills` (y 67); the four Domain totals with
the pointed option's gain in Gold, as today (y 110); new row (y 152, h 60, caption 24, wraps to two lines): the
bonus the pointed option unlocks, name in Gold and its own effect line in Parchment, for example
`Brittle Bones:` + the game's line for it. No unlock: the row is empty.

**Reference:** Hades' chamber doors show one reward symbol and nothing else; Brotato's shop writes an item's
effect as one short coloured line per stat. Both keep the prize to a glance.

---

## 2. Runes screen: Domain points

**What's wrong:** a 31 px icon, a word, and an 11 px grey rail per Domain; the thing the whole build is counted
in is the smallest thing on the screen.

**Fix.** Same panel (Domain points panel, 654 wide; rows inside x 25, 604 wide). Rows start at y 84, **88 high**
(today 74). Each row, left to right:

| x | Size | What |
|---|---|---|
| 12 | 64 | Domain badge: the octagon badge from the Domains tab (ring and icon in Domain ink) |
| 92 | 150 x 36, y 8 | Domain name, display face 28, Domain ink |
| 92 | 230 x 32, y 46 | caption 24: the name of the last bonus earned, Gold. None: `No bonus yet`, Muted |
| 250 | 70 x 60, y 14 | the total, display face 44, right-aligned; Domain ink, Muted at 0 |
| 336 | 236 x 12, y 38 | rail (`GMDomainCounter.IronBar` look, Track backing), fill in Domain ink to total / 9 |
| 415, 493, 572 | 40 | three bonus sockets centred on the rail at 3, 6 and 9 points: `Art.recess` + `Art.socket` ring |

- **Socket states:** not earned: Recess, ring IronTrim. Earned: that Domain's rune stone sprite
  (`sprites.Stone`, with the stone material and `sprites.sheen`) set in the socket, ring Gold. An earned bonus
  stays lit if points later drop (the game's rule).
- **Zero state:** the badge stays in its Domain ink at 45% alpha (never grey), total `0` in Muted, sockets dark.
- **Preview** (a rune held over a socket): today's change-paint on the rail stays; the total shows `3 > 6`; a
  socket that would light shows its stone at 50% with a Gold ring pulse. A loss keeps today's "lose" wording.
- **Motion on a real change:** total counts to the new number and the rail fills in 0.3 s; a socket that lights
  flashes once (the socket flash already used on the sword's sockets) and one sheen crosses the stone.
- Row focus edge and pointing behaviour as today (the detail plate below shows that Domain).
- **Below the rows:** `Your sword adds 3 Blood, 2 Bone.` on one line (y 440, h 40, Muted); `Your sword adds
  nothing yet.` when empty. Detail plate from y 484 to the panel's bottom - 28; it scrolls as today.
- Use the same row (without the preview) on the Domains tab's left list so the two screens match.

**Reference:** Teamfight Tactics' trait tracker: each trait is a coloured emblem with its breakpoints shown and
lit as you reach them. Diablo IV's skill tree unlocks each cluster at a points threshold shown on the node. Both
make the threshold the visual, not a thin bar.

---

## 3. Runes screen: the greatsword

**What's wrong:** the render is surrounded by eight Parchment "pale sword rim" copies at 55% and washed by the
Steel finish under a key light of 21, so it reads as a flat white cut-out, not a weapon.

**Fix** (bay stays 962 x 168 at 28, 84; sword render 900 x 140 at 31, 14):
- **Delete** the eight "Pale sword rim" layers.
- **Sword layer:** draw the render with the sword's own in-battle materials and colours (`Finish.Neutral`, not
  `Finish.Steel`), so the guard, grip and fuller keep their real tones.
- **Light:** key light from 21 down to about 8, warm (`#FFE4C1`, as today's colour), from upper left; fill about
  2; add one cool rim light from behind and below (`#8FA3B8`, about 6) so the blade's edge is a thin bright line
  and its faces stay dark steel.
- **Target, checked in a capture:** the blade's faces are darker than the bay's bronze frame; only the edge line
  and one specular streak reach Parchment brightness; the guard and grip are clearly a different tone from the
  blade.
- **Keep:** the shadow layer (black 45%) and the Ember halo (18%); the socket lines, sockets and captions.
- **Empty state** (no runes): the plain dark sword, no glow. **With runes:** today's hilt and tip glows in the
  rune's Domain colour; with the darker steel they no longer need the 3.5x lift, so Codex reduces `LiftGlow`
  until the glow is coloured, not white.
- **Motion:** one slow specular streak travels pommel to point every 8 s (0.9 s pass). Nothing else moves.
- If the real materials still look toy-like at this size, Codex reports it with a capture; no new art is drawn.

**Reference:** Hades' weapon choice in the courtyard shows each weapon as the lit 3D object itself; Diablo IV's
inventory shows weapons as shaded renders on a dark cell. Neither outlines a weapon in white.

---

## 4. Runes screen: the rune pouch

**What's wrong:** the twelve slots are four Domains x three grades (Lesser, Greater, Grand: 1, 2, 3 points), but
grade is only a slightly different stone size, and an empty slot is the same grey imprint whatever it is.

**Fix** (panel and columns as today: four groups 240 wide, slots 76 apart; slot top y 96, slot 56):

| | Lesser | Greater | Grand |
|---|---|---|---|
| Stone size in the slot | 34 | 42 | 50 |
| Setting | `socket` ring, IronTrim | `socket` ring, Bronze | `bronzeRing`, Gold, plus `sheen` |
| Label under the slot (y 152, h 28, caption 24, Domain ink) | `+1` | `+2` | `+3` |

- **Owned:** stone in full colour; a count badge at the slot's top-right corner (`Art.pip` 30, Bronze, the
  number in Parchment 24) replaces the bare number under the slot. One owned still shows `1`.
- **Not owned:** the stone imprint in **Domain ink at 25%** (not grey), ring at 45%, label Muted, no badge. So an
  empty pouch still shows four colours and three clearly different settings per colour.
- **Pointing at a slot:** Gold selection ring as today; the tooltip line becomes `GRAND BLOOD RUNE` then
  `+3 Blood · dark wine glow · 2 in pouch` (not owned: `None owned. Lords and treasure chests carry runes.`).
- **Empty pouch line** stays: `No runes yet. Lords and treasure chests carry them.`
- **Motion:** when a rune arrives in the pouch its slot flashes once and the badge counts up; none at rest.

**Reference:** Diablo II's gems: each quality grade has its own visibly larger, richer icon, so the grade reads
before any text. Path of Exile's stash shows a stack's count on the item's corner.

---

## 5. Skills and stats

**What's wrong:** on the map, SKILLS AND STATS opens a bare plate with two text columns (`GMMarchMap.OpenSheet`),
half empty with no skills. In the pause window, the Skills tab has nothing to show before the first skill, and
the Stats tab is three text lists with a half-empty panel beside them and four identical white bonus icons.

### 5.1 One build window everywhere
- Delete the map's text sheet. On the map, the two buttons become one, **Your build (Tab)** at 1420, 962,
  460 x 64; `G` still opens it on the Runes tab. It opens the same four-tab window as pause (Skills, Stats,
  Domains, Runes), with the header "YOUR BUILD", no Resume / Options / Quit, and one footer button
  **Back to the road** (Esc, Tab).

### 5.2 Skills tab
Layout as today (weapon row, six tiles 2 x 3, detail panel). Changes:
- **The weapon row is selectable** and is the default selection. Its detail panel: `GREATSWORD`, one sentence,
  then NUMBERS (Damage, Swing speed, Foes per swing, Reach) from the same stats the Stats tab shows. So with no
  skills the right panel is already full.
- **Empty tile** (all six are always drawn): the 88 octagon as `Art.recess` in Recess with the `Icon_Swords`
  mark at 20% Parchment, ring IronTrim at 60%; text `Empty` in Muted. The **first** empty tile only adds a second
  line, `Your next level-up can fill this.` Empty tiles are not selectable.
- **Filled tile:** as today, plus a 6-wide strip down its left edge in the skill's Domain ink, and the level pips
  in Gold as today. `Mastered` stays Gold.
- **No skills at all:** the six empty tiles, the weapon row selected, its detail on the right. No blank panels.

### 5.3 Stats tab
Left column is 1018 x 732 at 54, 156. New layout:

| Block | x, y, w x h | Contents |
|---|---|---|
| Hero bay | 54, 156, 330 x 732 | `style.DisplayBay` with the hero's live 3D figure (`Finish.Portrait`; the preview stage hero creation already uses, **by name**), standing, sword in hand; a title plate at its foot: `Aldren · Level 21` |
| Attack | 404, 156, 324 x 400 | title plate, six rows 54 high (as today's rows) |
| Survival | 748, 156, 324 x 400 | title plate; **Life** as a bar (the battle HUD's own life bar art, 276 x 22) with `560 / 560` over it; **Flasks** as flask icons from the HUD, full or empty, not `3 / 3`; then Damage taken, Life steal as rows |
| Bonuses | 404, 576, 668 x 312 | title plate; chips 318 x 60 in two columns, up to four rows, then it scrolls |
| Detail (right) | 1092, 156, 654 x 732 | as below |

- **Bonus chip:** the bonus icon in a 44 octagon ringed in its Domain ink (Bronze if it has no Domain); name in
  Parchment; `x2` in Muted when stacked; at the right, what it gives now in Positive (`+10% damage`), taken from
  the same source list the detail panel uses. Selectable: the detail panel then shows that bonus's line.
  **No bonuses:** one centred line, `No bonuses yet. Level-up cards add them.`
- **Row colours:** a value is Positive only when it is above its base; otherwise Parchment. The selected row
  keeps the Gold edge.
- **Detail panel:** stat name on a title plate; the value in display face 56 at the right; one sentence; `WHERE
  IT COMES FROM` rows as today; a base stat with no sources shows `Base value. Nothing adds to it yet.` Under a
  rule at y 500 of the panel: `DOMAINS`, four compact Domain rows (the row of section 2 at 56 high: badge 44,
  name, total, three sockets), so the bottom half is never empty and the build's four numbers are on this tab.
- Default selection: Damage. Motion: none beyond the usual focus edge.

**Reference:** Diablo IV's character screen puts the character's figure beside the stat list. Brotato's stat
panel gives every stat an icon and colours only the values that have changed. Vampire Survivors' pause screen
shows the build (weapons with their levels) and the stats together on one screen.

---

## 7. Both sizes
- Everything above is authored at 1920x1080 and scales x .667. Tightest cases to capture at 1280x720: the map
  card's reward line when it wraps (6.2); the Domain row's caption beside the total (section 2); the pouch
  labels under the slots (section 4); the Stats tab's 324-wide Attack rows ("Critical hit chance").
- **First:** editor renders at both sizes of the step 2 fork (Option A), the Keep step, the Runes screen empty
  and filled, and the Skills and Stats tabs with no skills, for the owner's OK before a player build.

## 8. Questions for the owner
1. **Which map?** A: cards sealed to their nodes, map across the whole screen (my pick). B: one docked panel
   that shows the option you point at. C: map as a backdrop, two cards in the middle.
2. **First look at a new march:** start on the Pale Keep and glide down the road to step 1 in 1.6 s, skippable
   (my pick), or open straight on step 1.
3. **Stats tab:** the hero's figure on the left, taking a third of the tab (my pick), or no figure and wider
   stat lists.

## 9. The owner's answers (2026-12-01)
1. Map: **Option A**, cards sealed to their nodes.
2. First look: **yes**, the 1.6 s skippable glide from the Pale Keep down to step 1 on a new march.
3. Stats tab: **with the hero figure** on the left.
