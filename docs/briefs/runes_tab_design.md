# The RUNES tab: design (Fable, 2026-11-30)

**Design only. Nothing is built. Codex builds it after the owner's OK on a render.**

It follows the owner's decisions in `fixed_gear_runes_plan.md` and reuses the frame, keys and wireframe style of
`step8a_review_proposals.md` section 3. No other games were researched for this page.

**Placeholders.** Bonus names (Deep Chill, Shatter), point totals and the marks on the bars are placeholders. The
game fills in its real Domain bonuses, thresholds and cap. This page adds no new Domain rules.

---

## 1. Ten seconds in this tab

1. You open RUNES. Your greatsword lies across the top of the page, glowing in the colours of its two runes.
2. You point at a stone in the pouch. **The blade changes to that colour straight away, before you commit**, and
   the right side shows in plain words what you would gain or lose.
3. You click the stone, then a socket. The stone drops in, the glow runs up the blade, the number ticks up.
4. You close the tab. The Knight on the map carries the new glow.

What makes it feel good:
- **The preview is the toy.** Pointing at stones recolours the blade live, so trying all ten looks costs nothing.
- **The socket moment has weight:** stone on metal, a short flash, the colour running along the steel.
- **One sentence tells you what changed.** "You gain Shatter" beats a table of numbers.
- **Nothing to manage.** Twelve fixed places in the pouch, two sockets, no sorting, no filters, no costs.

---

## 2. The layout

### What is on the page
- **Left, top: YOUR GREATSWORD.** The real sword model of the current look, drawn large and lying flat, hilt on
  the left, on the textured backing. It shows the same glow the battle shows. Under the blade sit two large
  sockets, each joined to the blade by a thin bronze line: **HILT SOCKET** and **TIP SOCKET**. Under each socket:
  the rune's name and what it gives. One button: **SWAP THE TWO**.
- **Left, bottom: RUNE POUCH.** One row of twelve fixed places: four groups (Frost, Hex, Blood, Bone), three
  stones each (Lesser, Greater, Grand, small to large). A count sits under each stone you own.
- **Right: DOMAIN POINTS.** Four short rows (icon, name, points, bar), then one line saying what the sword adds,
  then the detail of **one** Domain: what you have now and the next bonus, in plain words.
- **One hint line** under the pouch says what to do next. It is the only instruction text on the page.

### Wireframe at 1920×1080 (opened from the campaign map)

Frame 1800×984, left column 1050, gap 30, right column 660, body text 27 px: the same as the other tabs.

```
+--------------------------------------------------------------------------------------------+
| RUNES             Knight · Level 6                                                         |
|============================================================================================|
| +---------------------------------------------------+  +--------------------------------+  |
| | YOUR GREATSWORD                                   |  | DOMAIN POINTS                  |  |
| |                                                   |  | (i) Frost  5 [#####|----|----] |  |
| |  o=[+]=<:::::::: glacier blue ~ violet ::::::::>  |  | (i) Hex    2 [##---|----|----] |  |
| |              |                        |           |  | (i) Blood  0 [-----|----|----] |  |
| |          ( stone )                ( stone )       |  | (i) Bone   3 [###--|----|----] |  |
| |         HILT SOCKET              TIP SOCKET       |  | Your sword adds:               |  |
| |      Greater Frost Rune        Lesser Hex Rune    |  |   2 Frost, 1 Hex               |  |
| |        2 Frost points            1 Hex point      |  |--------------------------------|  |
| |                 [ SWAP THE TWO ]                  |  | FROST                 5 points |  |
| +---------------------------------------------------+  | You have now                   |  |
| +---------------------------------------------------+  |   Deep Chill                   |  |
| | RUNE POUCH                                        |  |   (one plain line)             |  |
| |   FROST         HEX          BLOOD        BONE    |  | Next                           |  |
| | (o)(O)(@)    (o)(O)(@)    (o)(O)(@)    (o)(O)(@)  |  |   Shatter                      |  |
| |  2  1  ·      1  ·  ·      ·  ·  ·      3  1  ·   |  |   (one plain line)             |  |
| +---------------------------------------------------+  |   1 more Frost point           |  |
| | Pick a rune, then pick a socket.                  |  +--------------------------------+  |
|============================================================================================|
|  [ BACK ]                                                                                  |
+--------------------------------------------------------------------------------------------+
```

The same page while a stone is held (a Grand Frost Rune, pointer over the hilt socket):

```
| +---------------------------------------------------+  +--------------------------------+  |
| | YOUR GREATSWORD                          Preview  |  | DOMAIN POINTS                  |  |
| |                                                   |  | (i) Frost  5 > 6 [######|---|-]|  |
| |  o=[+]=<:::::::: glacier blue ~ violet ::::::::>  |  | (i) Hex    2 [##---|----|----] |  |
| |              |                        |           |  | (i) Blood  0 [-----|----|----] |  |
| |        (( stone ))                ( stone )       |  | (i) Bone   3 [###--|----|----] |  |
| |         HILT SOCKET              TIP SOCKET       |  | Your sword would add:          |  |
| |       Grand Frost Rune         Lesser Hex Rune    |  |   3 Frost, 1 Hex               |  |
| |   replaces Greater Frost Rune    1 Hex point      |  |--------------------------------|  |
| |                 [ SWAP THE TWO ]                  |  | FROST                 6 points |  |
| +---------------------------------------------------+  | You gain                       |  |
| ...                                                    |   Shatter                      |  |
| +---------------------------------------------------+  |   (one plain line)             |  |
| | Grand Frost Rune held. Pick a socket.             |  | You keep                       |  |
|                                                        |   Deep Chill                   |  |
```

### Sizes at 1920×1080
| Part | Size |
|---|---|
| Sword band | 1050 × 380. The blade is about 900 long. |
| Socket | 120 across, on the owned round socket or slot frame |
| Pouch band | 1050 × 230. Four groups of 250, three 96 px places each |
| Hint line | 1050 × 44, one line |
| Right panel | 660 wide. Four rows of 44, the "sword adds" line, then the detail box |

### The sword and the glow
- **One rune:** the whole blade takes its colour.
- **Two runes of one Domain:** one colour, stronger.
- **Two Domains:** the hilt socket colours the half near the guard, the tip socket colours the half near the
  point, and they blend in the middle. In battle the swing trail uses the hilt colour as its core and the tip
  colour as its edge. This is why SWAP THE TWO exists: the same two stones give two looks. (Question 1.)
- **Grade sets the strength, never the colour.** Lesser: a thin light along the edge. Greater: the whole blade lit.
  Grand: lit, with slow motes drifting off it (frost mist, violet smoke, embers, bone dust).
- **No runes:** bare steel, no glow. Each socket shows its empty frame and the words "Empty socket".
- **Colours:** Frost glacier blue. Hex violet, never pink. Blood dark wine with an ember edge, never the elite red.
  Bone ivory. The preview uses the battle materials, so what you see here is what you get.
- Under the heading, one quiet line names the look: "Dark knight's greatsword". No progress counter.

### The rune pouch
- **Twelve fixed places.** A stone always sits in the same spot, so there is no sorting, filter or scrolling.
- **Stacks:** the count sits under every stone you own ("1", "2", "3"). An empty place shows no number.
- **A place you own nothing in** shows the dark carved recess of the textured plate, with the stone's outline cut
  into it. Not a grey copy of the stone, and not a flat fill.
- **A socketed stone leaves the pouch.** The count drops by one.
- **Empty pouch** (before the first Lord): the twelve recesses and one line in the hint row:
  "No runes yet. Lords and treasure chests carry them."
- **New stones** shimmer softly until you point at them once.

### The Domain points panel
- **Four rows, always.** Points are the hero's total from every source, as on the DOMAINS tab. The bar and its
  marks are the same widget as DOMAINS.
- **"Your sword adds: 2 Frost, 1 Hex"** shows the runes' share. With no runes: "Your sword adds nothing yet."
- **The detail box shows one Domain:** the one under the pointer (a stone, a socket or a row). With nothing
  pointed at, it shows the hilt rune's Domain. With no runes: "Point at a rune to see what it gives."
  - **You have now:** each earned bonus by name with one plain line.
  - **Next:** the next bonus by name, one plain line, and "1 more Frost point".
  - All earned: "Every Frost bonus is yours."
  - At the cap: "Frost is full. More Frost points add nothing."
- **While previewing,** the headings change to **You gain / You lose / You keep**, the changed row reads "5 > 6",
  and the added part of the bar pulses in the Domain colour. A loss is marked with the word "lose" and a down
  arrow in pale bone. Never red.
- The full text of all bonuses stays on the DOMAINS tab. This panel never lists all four Domains in detail.

### At 1280×720
- Frame 1200×656, columns 700 / 20 / 440, body text 18 px, never smaller.
- Sword band 700 × 250, blade about 600 long, sockets 72.
- Pouch band 700 × 150: four groups of 165, places 48 px with 6 px gaps (156 of 165). Counts at 18 px.
- Hint line 36. Total 436 plus gaps: it fits the body with no scrolling.
- Longest names fit under a socket in one line at 18 px ("Greater Blood Rune", "replaces Greater Frost Rune").
  They are centred under their socket in a 330-wide box and may wrap to two lines, never clip.
- Right panel: rows 30 high. The longest fixed lines ("Frost is full. More Frost points add nothing.") wrap to
  two lines at 440. The detail box scrolls inside itself if three earned bonuses and a long line do not fit.
- Nothing pushes the footer off the screen.
- **Before any build:** a side-by-side render at both sizes on the real sprites, with two runes socketed, one
  held, and the empty state, for the owner's OK.

---

## 3. Every interaction

Changing runes is free, instant and saved at once. There is no confirm box and no cost.

| Action | Mouse | Keyboard | Controller |
|---|---|---|---|
| Move | point | arrows or W A S D | D-pad or left stick |
| Preview a stone | point at it | focus it | focus it |
| Pick up a stone | click it | Enter or Space | A |
| Put it in a socket | click the socket, or drag it there | move to the socket, Enter | move to the socket, A |
| Quick socket | right-click or double-click the stone | F | hold A |
| Take a rune out | right-click the socket, or drag it to the pouch | Backspace or Delete | X |
| Swap the two sockets | click SWAP THE TWO | X | Y |
| Let go of a held stone | click empty backing | Esc | B |
| Close | BACK | Esc or G | B or Start |

- **Select.** Picking up a stone lifts it with a bronze edge, both sockets start a slow pulse, and the hint
  line reads "Grand Frost Rune held. Pick a socket." With keyboard or controller, focus jumps to the hilt socket.
  Left and right move between the sockets.
- **Socket.** Placing a held stone in an empty socket sets it. See section 6 for the moment.
- **Swap.** Placing a held stone in a full socket sets it and sends the old rune back to the pouch. The preview
  already said "replaces Greater Frost Rune" under the socket, so nothing is a surprise.
- **Unsocket.** The rune returns to its place in the pouch. The glow drains out of that half of the blade.
- **Swap the two.** The runes trade sockets. Points do not change, only the look. The button is dim bronze, not
  grey, when fewer than two runes are socketed, and its hover says "Needs a rune in both sockets."
- **Quick socket.** The stone goes to the first empty socket (hilt first). **When both sockets are full, quick
  socket never guesses:** the stone is picked up, both sockets pulse, and the hint line reads "Both sockets are
  full. Pick the one to replace."
- **Esc and B.** With a stone held, the first press lets it go and the second closes the tab.
- **Closing with a stone held** puts it back. Nothing is ever lost.
- **Dragging** is optional comfort. Click-then-click does everything.

### Hint line (one line, changes with the state)
| State | Text |
|---|---|
| Runes in the pouch, nothing held | Pick a rune, then pick a socket. |
| A stone held | (Rune name) held. Pick a socket. |
| A stone held, both sockets full | Both sockets are full. Pick the one to replace. |
| Empty pouch, empty sockets | No runes yet. Lords and treasure chests carry them. |
| Opened from the pause screen | You can change runes on the campaign map. |

### Hover text
One small card on the owned tooltip plate, beside the pointer. The right panel carries the consequences, so the
card stays short.
- **A stone in the pouch:** see section 4.
- **An empty place in the pouch:** "Grand Blood Rune. You have none. Lords and treasure chests carry runes."
- **A full socket:** the rune's card, with the last line "Right-click to take it out."
- **An empty socket:** "Empty socket. Pick a rune from the pouch to fill it."
- **A Domain row:** no card. The detail box below already shows it.

---

## 4. Each rune's look and tooltip

### The stones
A rune is a cut stone with its Domain mark carved in the face. **Colour and mark together** name the Domain, so
it reads without colour. **Size and setting** name the grade.

| Domain | Stone | Carved mark | Glow words on the card |
|---|---|---|---|
| Frost | glacier blue, clouded like ice | the game's Frost Domain icon | glacier blue |
| Hex | deep violet, smoky, never pink | the Hex Domain icon | violet |
| Blood | dark wine, almost black at the rim, an ember-orange spark inside | the Blood Domain icon | dark wine |
| Bone | ivory, matt, hairline cracks | the Bone Domain icon | ivory |

| Grade | Shape | Points |
|---|---|---|
| Lesser | a small rough chip, no setting | 1 |
| Greater | a cut stone in a plain bronze ring | 2 |
| Grand | a large faceted stone in a bronze claw setting, with a slow inner light | 3 |

**Art source.** I have not checked which stone or gem sprites the owned Synty INTERFACE Dark Fantasy packs hold.
Codex picks in this order and reports the choice with a render:
1. An owned gem, stone or rune sprite from the INTERFACE packs, tinted per Domain, with the game's existing
   Domain icon as the carved mark.
2. If no owned sprite fits: twelve generated icons in the style of the game's existing icons.
3. Never a drawn stand-in, a flat coloured circle or a grey placeholder.
Sockets, plates, the tooltip card and the buttons are the owned textured components already used by the tabs.

### Names
"Lesser Frost Rune", "Greater Hex Rune", "Grand Bone Rune": grade, Domain, "Rune".

**Name clash:** "rune" is also an older card kind (`CardKind.Rune`), and the SKILLS hover panel has a "Runes"
line. One of the two must be renamed before this ships (risk 4 in the plan). This page assumes the stones keep
the word.

### The card on a stone
```
GREATER FROST RUNE
Gives 2 Frost points.
Glows glacier blue.
You have 1.
Click to pick it up.
```
- A Lesser rune reads "Gives 1 Frost point."
- On the pause screen the last line is left out.
- The card never names a bonus. What the points unlock is on the right panel, for the hero's real totals.

---

## 5. Where it opens, what stays visible, how it closes

### From the campaign map
- **G** opens it, as it opened the Inventory. The map's Inventory button becomes **RUNES** on the same button art.
- The button carries a small bronze mark while an unseen rune waits in the pouch. Bronze, never red.
- The page sits in the shared oak-and-bronze frame, with the textured backing the Inventory had. The title is
  "RUNES". There is no tab row on the map, and the footer has one button: **BACK**.
- The dimmed map stays visible behind the frame.
- On close, the Knight on the map carries the new glow.

### From the pause screen
- The fourth tab: SKILLS / STATS / DOMAINS / **RUNES**. Key **4**, or Q / E, or LB / RB, as in section 3 of the
  proposals. The header and the Resume / Options / Quit footer do not change.
- **Look only.** Runes are changed out of battle (owner's rule). The sword, sockets, pouch and Domain panel are
  shown and can be pointed at to read them, but nothing can be picked up, SWAP THE TWO is not drawn, and the
  hint line reads "You can change runes on the campaign map."
- Pointing at a pouch stone still previews its glow and its gain or loss, so the player can plan the next change.
- The dimmed battle and the inert skill belt stay visible, as on the other tabs.

### Closing (the highlight rule)
The rule from the proposals holds here: **looking is not choosing, and nothing looked at survives the menu.** On
every way out (Esc, BACK, Resume, B, G, a tab change, opening Options):
- a held stone goes back to the pouch;
- the preview glow is removed, and the blade shows only the socketed runes;
- the focus edge, the socket pulse, the "new" shimmer state under the pointer and the tooltip are cleared;
- menu focus is dropped, and the press that closed the menu does not reach the battle or the map.

Test: on the pause screen, point at a Blood stone so the blade previews wine, leave the mouse still, press Esc.
On the first frame of battle the Knight's sword shows its real glow and nothing on the belt is lit. Repeat with a
controller and with a tab change.

---

## 6. Feedback

Restrained and heavy, in the serious tone. No screen shake, no confetti, no big text.

### The socket moment (about 0.6 s in all)
1. **Drop.** The stone slides the last few pixels into the socket and seats. Sound: stone set into metal, a short
   hard clack.
2. **Flash.** A small ring of the Domain colour opens from the socket and fades in 0.15 s. It stays inside the
   sword band.
3. **Run.** The colour runs along the blade from the socket's end over 0.4 s: hilt to middle for the hilt socket,
   middle to tip for the tip socket. A second sound sits under it, one per Domain, from owned audio:
   - Frost: a thin glassy ring.
   - Hex: a low breathy whisper.
   - Blood: one deep thud, like a heartbeat.
   - Bone: a dry hollow knock.
4. **Count.** The Domain's number ticks up and the new part of its bar fills in the Domain colour.
5. **If a bonus is earned,** its line in the detail box gets a short bronze glint and moves from "Next" to "You
   have now", with one deeper bell note. This is the only extra beat, and it plays only when something real changed.

- **Unsocket:** a soft scrape, the colour drains back toward the socket in 0.3 s, and the number ticks down. If a
  bonus is lost, its line fades to "Next" without a sound of failure.
- **Swap the two:** the two colours cross over along the blade in 0.4 s, with one soft metallic slide.
- **Preview (pointing at a stone):** the glow fades to the previewed look in 0.15 s with no sound, and the word
  "Preview" sits at the top right of the sword band. Sound is kept for real changes.

### Finding a rune
- **From a Lord (first win on a tier).** On the victory screen, after the Lord falls, the stone rises on the
  reward plate in its Domain colour with the same Domain sound as the socket moment, played slower. The card:
  ```
  GRAND FROST RUNE
  Gives 3 Frost points.
  It is in your rune pouch.
  ```
  One button: **CONTINUE**. If this win also re-forges the look, the rune is shown first and the new look second,
  each on its own beat.
- **From a treasure chest.** No pause. The stone pops out of the chest and flies to the hero, and one short line
  shows on the owned notice plate for 3 seconds: "Found: Lesser Bone Rune". It is listed again on the results
  screen after the battle.
- **Back on the map.** The RUNES button carries its bronze mark, and the new stone shimmers in the pouch until it
  is pointed at once.

---

## 7. Questions for the owner

1. **Should the order of the two runes change the look?**
   - A. Yes: the hilt rune colours the lower blade, the tip rune the upper blade, and SWAP THE TWO flips them.
     Twelve mixed looks from the same stones. (my pick)
   - B. No: two Domains always blend the same way. Six mixed looks, and no swap button.

2. **What happens to spare runes?** Only two fit in the sword, so a third Lesser Frost Rune has no use.
   - A. Nothing: they stack in the pouch. Simplest. (my pick for the first build)
   - B. Three of one rune can be joined into the next grade, with one JOIN button. Every find stays useful, but it
     is one more rule and one more control.

3. **What does the left side show?**
   - A. The greatsword alone, large, lying flat. The blade is the whole canvas for the glow. (my pick)
   - B. The Knight holding the sword, so the current armour look is seen here too. The blade is smaller and the
     glow harder to read.

## Owner answers (2026-11-30)
1. Rune order changes the look (hilt half / tip half, Swap button): yes.
2. Spare runes: they stack, for now.
3. Left side: the sword alone.
