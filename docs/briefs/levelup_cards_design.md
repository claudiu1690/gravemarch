# Level-up cards: the moment, the size, the spectacle (Fable, 2026-12-01)

**Design only. Nothing is built. Codex builds it.** No other games were researched for this page.

This page replaces section 4.9 of `menu_dressing.md` for the level-up picker (and the shrine gift, altar pact and
arena wager, which use the same card). The iron style, fonts, colours and inks of `menu_style_and_pause.md` stay.

**The owner's review:** the cards are bland; the moment needs excitement; the window should be a little smaller,
not full screen; all cards the same size; the HUD belt drew over the picker (fixed separately).

**What I looked at.** `menu_dressing.md`, `menu_style_and_pause.md`, the capture `level_up_1920x1080.png`, the
sprite sheet `title_plates_and_banners_1`, the sprite `index.tsv`, and the VFX sheets `aura-buff_1`,
`fire-ember_1`, `fire-ember_3`, `shockwave-ring_1`, `trail-ribbon_2`, `lightning-energy_1` with the VFX
`index.tsv`. **Not seen:** the frost, hex, blood and bone VFX sheets, the `SPR_FX_DarkFantasy_Sigil_*` sprites,
the sound bank, any 1280x720 capture. Things chosen by file name only are marked **(by name)**: Codex checks each
by eye and reports any that looks wrong instead of using it.

**What the capture shows is wrong**
- The window is 1790 x 840, nearly the whole screen, and reaches down to the belt.
- Each card is a tall empty box: a small icon, four lines of text, then 250 units of nothing.
- Nothing moves. The window appears, and the three cards look the same whatever they give.
- Upgrade, passive and new skill differ only by one small caption word.

**Units** are layout units on a 1920x1080 canvas. **All timings use unscaled time** (the battle is frozen).

---

## 1. The moment, second by second

### 1.1 Full reveal (about 0.75 s to the first possible pick, 1.1 s with a Legendary card)

| Time | Battle | Picker | Sound |
|---|---|---|---|
| 0.00 | The level bar fills. Time ramps from 1 to 0 over 0.25 s (ease out), then stays frozen. | - | Cue 1 and 2 |
| 0.00 | On the Knight, in the world: one thin pale-gold ground ring (`FX_Sigil_ground_ring_out`) and a rising spray of small orange sparks (`FX_Fire_Embers_Large_01`, Synty PolygonDarkFantasy). Both play on unscaled time. | - | |
| 0.10 | A shade fades in over the battle to alpha 0.60 in 0.20 s (lighter than the menu shade: the frozen horde should still be seen around the window). | - | |
| 0.25 | Frozen. | The window fades in and settles from 0.94 to 1.00 scale in 0.15 s. No bounce. The title plate reads LEVEL UP, with "Level 22" beside it. | |
| 0.32 | | The rule under the header draws outward from its centre pip in 0.20 s. | |
| 0.40 | | Card 1 rises 40 and fades in, 0.18 s. Cards 2 and 3 follow 0.08 s apart. As each lands, one light sweep crosses it (3.3). | Cue 3, once per card |
| 0.74 | | The last card has landed. **Input opens at 0.75.** Focus sits on card 1 (keyboard and controller); the mouse shows no focus until it moves. | |
| 0.85 | | **Only if a Rare or Legendary card is in the offer:** that card was dealt face-down (1.3). It now turns over in 0.25 s. Input opens when it is face-up, at 1.10. | Cue 4 or 5 |

### 1.2 Idle, while the player reads
- The cards stand still. Text never moves, pulses or dims.
- A few small motes drift along each card's edges in its Domain ink (3.2). About 8 alive per card.
- The soft pool behind each icon breathes between alpha 0.14 and 0.22 over 2.4 s.
- Nothing else. A player can stand here for a minute and nothing on screen nags.

### 1.3 The face-down card (Rare and Legendary only)
- The game already carries a tier per card (`CardView.rarity`: 0 Common, 1 Rare, 2 Legendary, set from the kind;
  found in `r17_cards_v2.md`). Codex confirms it is still live. If it is not, tier 2 = Mastery, Evolution and
  Keystone cards, tier 1 = none, and Codex reports it.
- A tier 1 or 2 card arrives **face-down**: the same card body in Iron, the window frame, and `GMCrest` at 96 in
  its middle, with the Brass rule under the crest. Tier 2 has the Gold frame even face-down, so the player knows
  before it turns.
- The turn: the card's width goes to 0 in 0.11 s, swaps to its face, and returns in 0.14 s. At the swap, one
  flash (3.5, at half size) and the tier's sound.
- If two cards are face-down they turn 0.12 s apart, Legendary last.
- No rarity word is printed. The frame, the turn and the sound say it.

### 1.4 Hover and focus (mouse hover and keyboard focus look the same)
- The card lifts 12 and grows to 1.04 in 0.10 s. Gold frame. The brackets of `GMSelectMark` above and below.
- One light sweep crosses it. Its motes triple in number. Its icon grows to 1.08 and settles back in 0.25 s.
- The other cards do nothing: they do not shrink or darken.
- **The belt answers.** If the card upgrades a skill the player already has, that skill's belt socket (visible
  under the window) gets its Gold focus ring while the card is focused. A new skill lights the first empty
  socket. This highlight is cleared on every way out, as pause rule 2.3 says.
- Sound: cue 6, at most once per 80 ms.

### 1.5 The choice (0.45 s in full, 0.30 s in quick)
| Time | What happens |
|---|---|
| 0.00 | Click, Enter, A, or the card's number. Input closes. Cue 7 with the Domain's layer. |
| 0.00 | The chosen card: its frame flashes Parchment-white for 0.08 s, the burst of 3.5 plays, the card grows to 1.08. |
| 0.00 | The other cards sink 30 and fade out in 0.15 s. |
| 0.15 | The chosen card folds into its icon (the body fades, the icon stays) in 0.12 s. |
| 0.27 | The icon flies down in a shallow curve to the belt in 0.18 s, leaving four fading copies behind it. A skill or its upgrade goes to that skill's socket. A passive or a weapon upgrade goes to the weapon hub in the middle of the belt. |
| 0.45 | It lands: the socket's Gold ring pulses once (1.0 to 1.4, fading, 0.20 s). For an upgrade the new pip fills. |

### 1.6 Back to battle (0.35 s)
- The window and shade fade out in 0.15 s.
- Time ramps from 0 to 1 over 0.35 s (ease in), so the horde does not snap back onto the Knight.
- On the Knight: one burst of sparks (`FX_Fire_Embers_Large_01`, tinted to the chosen card's Domain ink, Ember
  for no Domain). No ring here. Cue 8.
- No new rule is added (no knock-back, no free hit). If the game already gives a moment of safety after a
  level-up, it stays as it is; Codex reports what exists.

### 1.7 More than one level at once
The window stays open. After the choice lands (0.45 s), the next three cards are dealt into the same window in
quick mode. The header reads "Level 23 · 1 more to choose". Time returns only after the last choice.

### 1.8 Staying fast over 30 level-ups
- **Full reveal** plays for the first 3 level-ups of a battle, and for any offer holding a Rare or Legendary card.
- **Quick reveal** plays for every other offer: time ramp 0.12 s, window 0.10 s, all cards rise together in
  0.12 s with one shared deal sound, no world ring. **Input opens at 0.30 s.** The choice takes 0.30 s (no fold;
  the icon flies straight from the card). The return takes 0.25 s.
- **Any key or click during a reveal finishes it at once** (cards in place, face-up). That press never picks a
  card: input opens 0.15 s after the skip.
- **Never before 0.30 s.** A player mashing a key in the fight must not pick a card by accident.
- Cost over a battle: 30 level-ups in quick mode is about 26 s of animation in all, under a second each time.
- The options screen gets one row, "Card reveal": FULL / QUICK. QUICK makes every reveal quick, face-down turns
  included (the tier still shows by frame and sound).

---

## 2. Size and layout

### 2.1 The window
- **1400 x 720**, centred across, at x 260 to 1660, **y 120 to 840.** It was 1790 x 840.
- The belt (top at about y 870) and the life bar are fully clear below it, so nothing overlaps even before the
  draw-order fix. Codex still applies that fix: the picker and its shade draw above the whole battle HUD, and the
  belt is re-drawn above the shade (it is part of the moment, 1.4 and 1.5).
- Window stack as the style guide. Corners at 72. Crown (`Tracery_15`, 180 x 90) on the top edge. No foot: the
  belt is under it.
- A battle is visible on all four sides of the window: 260 left and right, 120 above, 240 below.

```
 (frozen battle, shade 0.60)
        260                                                              1660
   y120  +----------------------------[crown]------------------------------+
         | [* LEVEL UP ]  Level 22                                         |
   y220  | ---------------------------- <> ------------------------------- |
   y236  |   +----------------+   +----------------+   +----------------+  |
         |   | [  UPGRADE   ] |   | [  PASSIVE   ] |   | [ NEW SKILL  ] |  |
         |   |                |   |                |   |   \ banner /   |  |
         |   |      (O)       |   |      (o)       |   |     ( O )      |  |
         |   |     <><>..     |   |                |   |                |  |
         |   | Weapon Attack  |   |    Fervour     |   |  Grave Quake   |  |
         |   |  One more foe  |   | Faster attacks |   | Slams the ground|  |
         |   | ----- <> ----- |   | ----- <> ----- |   | ----- <> ----- |  |
         |   | Each swing hits|   | Attack speed   |   | Hurts and       |  |
         |   | one more foe.  |   |          +6%   |   | staggers foes.  |  |
         |   |                |   |  [ o BLOOD ]   |   |  [ o BONE  ]    |  |
         |   | [hand CHOOSE 1]|   | [hand CHOOSE 2]|   | [hand CHOOSE 3] |  |
   y776  |   +----------------+   +----------------+   +----------------+  |
         |        1 / 2 / 3: choose      Arrows: move      Enter: take     |
   y840  +-----------------------------------------------------------------+
            ( belt sockets, flask, life bar: clear below the window )
```
(y values on the left are screen positions; the rest of this section measures from the window's top edge.)

- **Inside the window:** title plate at y 16 to 92 (star icon, as dressing 1.10). The plain rule with a centre
  pip at y 100. Cards at y 116 to 656. The hint line at y 672, Muted 24, centred.
- **Cards: 400 x 540 each, always, whatever they say.** Three cards with a 36 gap = 1272, centred, so 64 each
  side. The first card's left edge is at x 64, then 500, then 936.
- **Two cards:** the same 400 x 540, centred as a pair. **Four cards** (if any offer has four): 316 x 540 with a
  24 gap; the icon, text sizes and heights do not change, only the widths. Codex reports whether four can happen.
- **Reroll, banish, skip:** none is in the specs I was given. If one exists, it is one normal button (58 high) at
  the left of the hint line's row, with the refresh icon, and the hint moves right. Codex reports what exists.

### 2.2 Inside one card (y from the card's top edge, x centred on a 400 width)

| Band | y | Content |
|---|---|---|
| Kind plate | 10 to 54 | a bar plate 220 x 44 with the kind word, Markazi 24 capitals (section 4) |
| Icon | 66 to 194 | the round socket, centred at y 130, up to 128 across, with its pool behind it |
| Pips | 200 to 216 | upgrade cards only: the skill's level pips, 14 each, 8 apart |
| Name | 224 to 262 | Markazi 32, Parchment, centred. The one text larger than the guide's 27; nothing else is |
| Summary | 266 to 296 | Markazi 24, Muted, one line |
| Brass rule | 296 to 320 | the Brass rule with its Gold pip, 320 wide in all |
| Effect | 322 to 420 | either one sentence (up to three lines of 24, 336 wide) or up to two stat rows of 44. Centred up and down in this band, so a short card is balanced, not top-heavy |
| Domain chip | 426 to 462 | bar plate 240 x 36, Domain icon 22 and name in ink. A card with no Domain has no chip; its effect band then runs to y 462 |
| CHOOSE | 468 to 526 | button 280 x 58 with the hand icon, "CHOOSE (1)" |
| Foot | 526 to 540 | 14 clear |

- Text padding is 32 from the card's painted rail on each side (text box 336 wide).
- **Fit rule:** Codex lists the longest real name, summary and effect in the game and checks them in this card.
  A name that does not fit on one line wraps to two and the summary line is dropped for that card. An effect
  that needs more than three lines is reported to me for a shorter sentence; it is never shrunk below 24 and
  the card never grows.
- **Why it no longer looks empty at one size:** the icon is twice as large, the name is larger, the effect band
  is short and centred, and the card is 540 high instead of 690.

### 2.3 At 1280x720
Everything is 0.667: window 933 x 480, cards 267 x 360, name 21 px, body 16 px, icon socket 85. Check there:
"CHOOSE (3)" with its hand icon inside 187; the Domain chip's longest name; a three-line effect at 16 px in a
224-wide box. Mote size has a floor of 2 px. Lift is 8, not 12.

---

## 3. What makes it spectacular, without cartoon

The rule: **the window is calm iron; the light and movement belong to the cards, and they are small, sharp and
short.** The owner called faint effects "barely visible" and big ones "low res", so nothing here is a large soft
sprite stretched over a card. Every effect is either a thin bright line, a small sharp spark, or a short flash.

### 3.1 The frame and the body, by tier

| Tier | Frame | Extra |
|---|---|---|
| Common | `Frame_Box_Large_04` in IronTrim | a thin inner line of the Domain ink, alpha 0.55, 3 wide, just inside the painted rail |
| Rare | the same frame in Brass | the inner line at alpha 0.80; arrives face-down; a panel cap on its top edge |
| Legendary | the same frame in Gold, always on | the inner line in Gold; arrives face-down; a small crown (`Tracery_15`, 132 x 66, Gold) on its top edge; a light sweep every 4 s while idle; motes in Gold |

- The body keeps the owner's dark Domain tint. Add the guide's grain over it, and the edge shade
  `SPR_HUD_DarkFantasy_Vignette_Box_Large_01` **(by name)** at 0, 0, 0 alpha 0.45, so the middle of the card
  (icon and name) is its brightest part.
- Focus adds a second Gold copy of the frame on any tier, as every button does.
- No red at any tier. Legendary is Gold and Brass only. Blood is its wine-pink ink, never the elite red.

### 3.2 Motes on the card edges (the "ember edge")

One small particle effect per card, built once with five presets. It uses the spark texture and material of the
owned Synty prefab **`FX_Fire_Embers_Large_01`** (`Assets/Synty/PolygonDarkFantasy/Prefabs/FX/`; spark size
0.03 m, colour #C6791A in the index), and for Bone the dust of **`FX_Dust_Embers_Large_01`** (same pack family,
#A78F38) **(by name)**.

| Card | Colour | Movement |
|---|---|---|
| No Domain (weapon) | Ember 226, 128, 52 | sparks rise from the bottom edge, fast, short-lived |
| Frost | 143, 215, 255 | motes fall slowly from the top edge, like fine snow |
| Hex | 177, 141, 247 | motes rise slowly and sway side to side |
| Blood | 218, 141, 163 | motes rise straight, slowly, and fade early |
| Bone | 242, 230, 196 | dust falls from the top edge and drifts sideways |

- Size on screen 3 to 6 px at 1080p, drawn sharp (no soft blobs). 8 alive when idle, 24 on focus, 40 in the
  choice burst. They live in a band 28 wide along the card's edges and never cross the text box.
- The owned prefabs are world particles. Codex chooses how to draw them over the UI (a particle system on a
  camera-space canvas, or the same texture in a UI particle), and reports which. The pass mark is the look, not
  the method.
- If a Domain has a better small-mote prefab on the frost, hex, blood or bone VFX sheets (which I did not see),
  Codex may propose it with a capture. Nothing with a particle larger than 0.1 m in the index is allowed.

### 3.3 The light sweep
- A band 110 wide, tilted 20 degrees, crossing the card left to right in 0.35 s. It is
  `SPR_DarkFantasyMenus_Gradient_Horizontal_01` **(by name)**, additive, Parchment at alpha 0.16, clipped to the
  card. It brightens the frame and the icon as it passes and is gone.
- When: once as a card lands, once when it gains focus, once when a face-down card turns, every 4 s on a
  Legendary. Never on two cards at the same instant in idle.

### 3.4 Icon motion
- **Pool:** `FX_Glow_01`, 240 x 240 behind the socket, Domain ink (Ember for none), breathing 0.14 to 0.22.
- **On landing:** the icon grows from 0.80 to 1.00 in 0.15 s, 0.05 s after its card lands.
- **On focus:** 1.08 and back in 0.25 s, once.
- **New skill only:** a rune circle `SPR_FX_DarkFantasy_Sigil_Ring_Large_01` **(by name)**, 190 across, behind
  the socket, in Domain ink at alpha 0.22, turning 6 degrees per second. It is a faint drawn circle, not a
  glowing ring; if it reads as a "ring effect" in the capture, drop it and keep the banner of section 4.
- The icon itself is never tinted, blurred or spun.

### 3.5 The chosen card's burst
All inside 0.25 s, all in the card's Domain ink:
1. Frame flash: the frame goes Parchment-white for 0.08 s, then Gold.
2. Flash: `FX_Glow_01`, additive, from the card's size to 1.6 x, alpha 0.55 to 0 in 0.25 s. This is the only
   moment a pixel on the picker may reach full white.
3. 40 motes thrown outward from the card's four edges, slowing and fading over 0.5 s.
4. A sweep, at double speed.
- No screen shake, no shockwave ring, no full-screen flash.
- A Legendary pick adds a second, wider flash in Gold at 2.2 x, alpha 0.35, and the Knight's return burst
  (1.6) uses twice the sparks.

### 3.6 Sound (describe-to-pick; all from the owned bank, Codex lists the files chosen)

| Cue | When | What to look for |
|---|---|---|
| 1 | level up | one low church-bell or iron-bell toll with a long tail (about 1.2 s). Dark, not a chime, not a fanfare |
| 2 | time stops | a short reversed swell or indrawn-breath whoosh, 0.25 s, under the bell |
| 3 | each card lands | a heavy, dry hit: a thick book or stone slab set down. Three in a row, each a semitone higher. In quick mode, one |
| 4 | Rare turns | a short blade ring ("shing"), clean, about 0.4 s |
| 5 | Legendary turns | a low brass or horn stab with one deep drum under it, about 0.8 s. The loudest thing in the picker |
| 6 | hover or focus | a small iron tick or latch. Quiet |
| 7 | choice | a hammer on an anvil, or a sword driven home, plus one Domain layer: Frost an ice crack; Hex a breathy whisper; Blood a low heartbeat thud; Bone a dry rattle; none a spark hiss |
| 8 | back to battle | a rising whoosh that ends as the battle sound opens again |

- While the picker is open the battle sound is held low and muffled (about 12 dB down, low-pass), and the music
  plays on. On cue 8 the muffle opens over 0.35 s.
- In quick mode cues 1 and 2 play at half length, and cue 5 always plays in full.

### 3.7 Limits (so it stays serious)
- Nothing bounces, wobbles or overshoots by more than 8%. No confetti, stars, coins or rainbow.
- No magenta. No red. The dressing page's check holds: no pixel redder than Ember.
- No effect covers text for longer than a sweep (0.35 s).
- With every effect running, the picker costs the frame rate nothing the player can see; Codex measures it.

---

## 4. Three kinds of card that read at a glance

The difference is carried by **one shape each**, in the same place on every card, not by more text.

| | NEW SKILL | UPGRADE | PASSIVE |
|---|---|---|---|
| Kind plate | Gold frame, word in Gold | PlateTrim frame, word in Bronze | no plate: the word in Muted with a pip each side |
| The one shape | **a hanging banner** behind the icon | **the level pips** under the icon | **the number**, large |
| Icon socket | 128, with the rune circle (3.4) | 112 | 88 |
| Effect band | one sentence saying what the skill does and when it fires | the stat row or sentence for what this level adds | the stat label in Muted 24 above the value in Markazi 37, Positive green, centred |

- **Banner (new skill):** `SPR_DarkFantasyMenus_Flag_02` (the swallow-tailed cloth; seen on the sheet, it is plain
  pale cloth and tints cleanly), 230 wide x 300 high, hung from the kind plate, its top at card y 40, behind
  the socket and the name's upper edge. Tint: the Domain ink darkened to 35% brightness, alpha 0.90. So a new
  skill card has a coloured cloth hanging in it and no other card does.
- **Pips (upgrade):** the skill's pips as on the pause SKILLS tile: Gold filled, dark empty. The pip this card
  gives pulses Gold (alpha 0.5 to 1.0 over 1.2 s). It shows what the player gets now. No level number is
  printed, and nothing says what a later level gives.
- **Number (passive):** "+6%" at 37 is the hero of the card, since a passive is a number. A passive with no
  number uses the sentence form.
- **Mastery, Evolution, Keystone** cards are Legendary (3.1). Their kind plate has the Gold frame and their word
  in Gold. They use the new-skill layout without the banner (the crown on the card is their shape).
- **Shrine gift, altar pact, arena wager** use the same three layouts by what the card gives. A pact's cost line
  sits in the effect band in Negative bone with the down arrow and a word, as the style guide says, never red.
- Squint test on the capture: with the text blurred, a banner, a row of pips or a big number tells the three
  apart.

---

## 5. Build and check order
1. Build the card once (`GMPickCard`) with the three layouts and three tiers, and the mote effect with its five
   presets. The four pickers share it.
2. **One still first** for the owner's OK, on the real sprites at 1920x1080: one offer with an upgrade, a
   passive and a new skill, old and new side by side; and one with a Legendary card face-up.
3. Then the motion. Capture two clips from the player build: a full reveal with a Legendary turn and a choice,
   and a quick reveal and choice.
4. Checks in the player build at 1920x1080 and 1280x720:
   - all cards in an offer are exactly the same size, with every real card of the game cycled through;
   - layout audit: zero violations, no text within 16 of an ornament;
   - the belt and life bar are fully visible below the window and nothing of the HUD draws over the picker;
   - input cannot pick before 0.30 s; a skip press never picks;
   - timings measured: full 0.75 s (1.10 s with a turn) and quick 0.30 s to input;
   - a battle with 30 level-ups: no leftover motes, no belt socket left lit, time scale back to exactly 1;
   - mouse, keyboard and controller each pick every card position.
5. Report every **(by name)** asset with a yes or no, the sound files chosen for cues 1 to 8, and the answers to
   the "Codex reports" lines (tier field, four cards, reroll, safety after level-up).

---

## 6. Questions for the owner

1. **How often does the full reveal play?**
   - A. Full for the first 3 level-ups of a battle and for any Rare or Legendary card; quick (0.3 s) for the
     rest. An options row can force quick. (my pick)
   - B. Full every time (about 0.75 s before you can pick, 30 times a battle).

2. **Rare and Legendary cards arrive face-down and turn over?**
   - A. Yes. A quarter-second of "what is it?" on the best cards only. (my pick)
   - B. No. Every card arrives face-up; the tier shows only by its frame, sparks and sound.

3. **The level-up mark on the Knight in the battle.** You rejected rings on every skill; this would be one ring,
   only at a level-up.
   - A. One thin pale-gold ground ring and rising sparks. (my pick)
   - B. Sparks only, no ring.

## Owner answers (2026-12-01)
- The moment:
  1. Time freeze and bell: NO.
  2. Cards dealt one by one with the light sweep: yes.
  3. Rare and Legendary face-down turn: NO.
  4. Input lock and quick mode: no (input is open at once).
  5. The chosen card bursts and its icon flies to the belt: yes.
- Fable's questions:
  1. No reveal delay at all.
  2. Rare and Legendary arrive face up.
  3. Sparks only on the Knight (no ground ring).
- **New:** "the problem is also with the design of the cards... with this new UI the cards changed a lot.. they are
  not appealing at all". Redesign the card face itself.

## Carried into the card job (lead)
- "AUTO-AIM ON" on the battle HUD wraps onto two lines since the menu dressing. Fix it (fit on one line at
  1920x1080 and 1280x720).

## Lead, starting the build (2026-12-01)
No owner answer yet on: gold frame on every tier, no on-card CHOOSE. Built with Fable's picks (gold on every card; no CHOOSE; click or 1/2/3); easy to change.

## Owner answers, card face (2026-12-01, later)
1. Frame colour differs by rarity, NOT gold on every card: use section 3.1 (Common IronTrim, Rare Brass, Legendary Gold). Focus/hover may still add the Gold copy (3.1).
2. Drop the on-card CHOOSE button: click the card or press 1/2/3.
