# Three main-menu designs (Fable, 2026-11-24)

Three different menus, not three backgrounds. Each changes the layout, the buttons, what the menu shows, the title
and the motion. All sizes are for 1920 x 1080. **My pick: design 1.**

Shared palette (hex): oak #2B1D12, oak edge #6B4A2A, iron #2A2F3A, brass #B8893A, gold #E8B84A, bright gold
#FFD772, parchment #E9DFC6, dim parchment #A99F8A, grave green #8FC46A, night blue #1B2350. No red and no magenta
on any menu control. "Title font" is the game's blackletter; "button font" is the game's bold text font. Panels are
always textured (wood grain, hammered iron, worn stone), never a flat tone. Example save in the text below:
Harrowmark, Night, 14 of 20 provinces; the renders use a real save.

---

## Design 1: The Muster (pick)

**Idea.** Your hero and your campaign are the menu: one big Continue card says where you stand, and the hero
stands beside it in the gear you have won. Feeling: "this is my war, pick it up again".

**Layout**
```
[Title 96,64  560x130]
[CONTINUE CARD 96,270  640x330]                         [HERO, full body, 800 px tall,
[New Game 96,624  640x68]                                centred x 1380, feet y 960]
[Options  96,704  640x68]
[Credits · Quit  96,1000, small text links]             [Armoury plate 1180,972  400x64]
```

**What it shows**
- **Continue card** (the whole card is the button): small heading "CONTINUE"; the land in large type,
  "Harrowmark"; a chip with the sky, "Night"; a gold bar with "14 of 20 provinces held"; a line "Carrying: Winter's
  Breath" with the Sigil's icon; a gold arrow at the right edge.
- **Without a save** the card becomes a card of the same size: heading "NEW GAME", line "Begin at Gallowgate.";
  the New Game button below it is hidden.
- **Hero:** the save's character in the save's gear, three-quarter view, idle. Under him the plate "Armoury" with
  "Level 12" and four gear icons in their rarity frames. The plate opens the Armoury.
- Buttons, exact words: Continue, New Game, Options, Armoury, Credits, Quit.

**Style.** Card: hammered iron #2A2F3A with a thin brass frame and rivets (Synty fantasy UI frame); text
parchment; the bar gold on oak. Buttons: wide oak planks #2B1D12 with a brass cap at the left end, text
left-aligned in the button font, 34 px. **Hover:** the brass cap and frame turn bright gold, the text turns bright
gold, the button slides 12 px right. **Pressed:** it sinks 3 px and darkens. Credits and Quit: dim parchment text,
gold on hover.

**Title.** Gold blackletter, top left, about half today's size, with a thin brass rule under it. It no longer
fights the hero for the middle of the screen.

**Motion.** On open: the scene is there; the title fades in (0.4 s), the card slides in from the left (0.3 s), the
buttons follow 60 ms apart, the hero steps into the firelight. Hover on the card: the provinces bar glints and the
hero looks up. **Continue:** the hero turns and walks through the gate, the screen follows him into the campaign
screen. **New Game:** a confirm box "Start a new game?" with "Start" and "Back" (the lead supplies the true line
about what is lost and what stays).

**Background.** Round 27's A, the gate at Gallowgate, changed so the hero faces us at the right; the Pale Keep
sits on the horizon between card and hero.

**Cost: medium.** Exists: the scene, the hero with gear, the Armoury, the save data. To make: the card, the plate,
the plank buttons, the walk-through transition.

---

## Design 2: The War Table

**Idea.** There is no menu panel. The menu is the conquest table itself: the land is Continue, and the other
buttons are brass plaques nailed to the table's rim. Feeling: a commander returning to the table.

**Layout**
```
[Title: a cloth banner laid across the far rim, 560,36  800x150]
[THE LAND on the table, 360,200  1200x660: held provinces carry your banners]
        [Parchment tag 1200,360  440x150, a cord runs to your front-line banner]
[Rim plaques, y 930, each 300x80, 36 apart, from x 144:]
[New Game] [Armoury] [Options] [Credits] [Quit]
```

**What it shows**
- **Continue is the land.** A parchment tag tied to your front-line banner reads: "Continue" / "Harrowmark, Night"
  / "14 of 20 provinces held". Clicking the land or the tag continues. Held provinces show your banners; the Pale
  Keep glows grave green.
- **Without a save** the table is dark except Gallowgate, with a tag "New Game" / "Begin at Gallowgate."; the New
  Game plaque is hidden.
- Plaques, exact words: New Game, Armoury, Options, Credits, Quit.

**Style.** Plaques: brass #B8893A, engraved dark letters in the button font, 30 px, two nails each, lit by the
nearest candle. **Hover:** the candle flares, the plaque shines bright gold, a small iron marker slides onto the
rim beside it. **Selected:** the plaque presses into the wood. Tag: parchment #E9DFC6 with oak-brown ink in the
title font for "Continue".

**Title.** "Gravemarch" in gold thread on a dark blue cloth banner lying across the far rim, slightly folded, lit
by a candle.

**Motion.** On open: the hall is dark; six candles light one after another from near to far (0.8 s) and the land
appears with them. Hover on the land: your banners ripple and the held provinces brighten. **Continue:** the
camera drops toward the table and becomes the campaign screen with no cut. **New Game:** your banners are swept
off the table and one is planted at Gallowgate.

**Background.** Round 27's B, the war table, with the camera raised to a three-quarter view so the whole land is
readable.

**Cost: medium to large.** Exists: the table and the campaign screen. To make: world-space plaques, the tag, the
cloth title, the candle opening, the no-cut drop. Risk: text on objects is harder to read than text on a panel.

---

## Design 3: The Headstone

**Idea.** One centred column, no panel and no frame: the title, a line, and a short list, like an inscription.
Feeling: grave, calm, sure of itself.

**Layout**
```
                 [Title, centred, 410,120  1100x230]
                 [thin gold rule with a small crest, 660,372  600x24]
                 [Continue            centred, y 450, 60 px]
                 [Harrowmark, Night · 14 of 20 provinces held   y 520, 26 px]
                 [New Game   y 610]  [Armoury  y 674]  [Options  y 738]
                 [Credits    y 802]  [Quit     y 866]       (all 36 px, centred)
```
Behind the column: a soft vertical band of worn-stone texture, x 560 to 1360, fading to nothing at both sides.

**What it shows**
- Exact words: Continue, New Game, Armoury, Options, Credits, Quit. Under Continue one line from the save:
  "Harrowmark, Night · 14 of 20 provinces held". Without a save, Continue and its line are absent and New Game
  takes the large size with the line "Begin at Gallowgate."
- Nothing else: no hero, no card.

**Style.** Text only, in the button font; parchment at rest, dim parchment for Credits and Quit. **Hover or
selected:** the word turns bright gold and two small gold blade marks slide in from left and right to flank it.
**Pressed:** a brief white-gold flash on the word.

**Title.** Large and centred, in the title font, but bone-white stone with a gold inner edge instead of today's
solid gold, as if carved and gilded. The moon sits behind it.

**Motion.** On open: black; the moon rises behind the title (1 s); the rule draws from the centre outward; the
words appear one by one, 80 ms apart. **Continue:** the grave motes rush upward, the screen goes to moonlit white,
then the campaign screen. **New Game:** the same, after the confirm box.

**Background.** Round 27's C, Keep Terrace, made symmetric: the sword planted dead centre at the bottom of the
screen under the list, graves left and right, the moon top centre.

**Cost: small.** Exists: the scene, the fonts. To make: the stone band, the blade marks, the title material, the
opening.

---

## Render briefs (one still each, 1920 x 1080, in `docs/shots/round28/menu/`)

All three: load a real save and print its real land, sky, provinces and Sigil. Use the game's fonts and Synty
fantasy UI pieces. The menu is a mock-up; nothing has to work. Show one control in its hover state. No part of
today's oak box, crest rail or centre-right title may remain.

**`menu_1_muster.png`.** Scene: the Gallowgate gate at night; the hero at x 1380 facing three-quarter left, warm
fire on his right side, cold moon rim, the Pale Keep with grave-green light on the horizon at about x 900. Camera
1.4 m high, 5 m in front of the hero, field of view 35. Build the title, card, two plank buttons, two text links
and the Armoury plate at the positions above. Hover state: New Game (bright gold, slid 12 px right). Second still
`menu_1_muster_nosave.png` with the "NEW GAME" card.

**`menu_2_wartable.png`.** Scene: the conquest table in the dark hall, six candles lit. Camera 1.6 m above the
near rim, tilted down 50 degrees, field of view 40, the whole land inside x 360 to 1560. Your banners on the
save's held provinces. Build the cloth title on the far rim, the parchment tag with its cord, and five brass
plaques on the near rim as objects in the scene. Hover state: the Armoury plaque, with its candle flared.

**`menu_3_headstone.png`.** Scene: Keep Terrace, camera 0.6 m high on the centre line facing the moon, field of
view 45; the sword planted at x 960, its hilt at about y 930; graves balanced left and right. Build the carved
title, the gold rule, the stone band and the centred list. Hover state: Continue, in bright gold with the two
blade marks.

**Check before sending:** every word readable at half size; nothing grey or washed out; each still looks like a
different menu from the other two when the backgrounds are blurred.

## Notes
- The Armoury button is new on the menu; the screen exists.
- What New Game erases is not in my brief, so the confirm text is left for the lead.
- Files opened: the menu brief and today's title screenshot.

## Owner decision (2026-11-24)
"no. keep the one we have for now": today's menu stays. Nothing here is built; kept on file for later.
