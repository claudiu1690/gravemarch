# Owner review, 2 December: Domains tab, cards, march map, sword (Fable, 2026-12-02)

**Design only. Nothing is built. Codex builds from this.** No web research was done; the genre references are
from memory and marked where I am not sure.

**Looked at:** the eleven 1920x1080 captures in `Logs/cards2_save/ui_audit/` (pause_domain_ledger, level_up,
level_up_tiers, shrine_gift, march_road, march_continue_road, march_lord_fork, march_keep, march_far_zoom,
march_opening_glide, march_runes_filled); `review_dec1_design.md`, `levelup_cards_design.md`,
`march_road_design.md`, `march_map_design.md`; `GMPauseScreen.Pages.cs`, `GMRunesScreen.Domains.cs` and
`.Sword.cs`, `GMCard.MenusB.cs`, `GMPickCardArt.cs` and its asset, `GMUIBuilderCards.cs`, `GMMarchMap.cs`,
`MarchRun.cs`; the textures `GM_CardGrain.png`, `SPR_DarkFantasyMenus_Box_01.png` and their import settings.
**Not seen:** any 1280x720 capture, the Domain sigil sprites, the sword meshes, the fog effects in the VFX
library. Things chosen by name only are marked **(by name)**: Codex checks each by eye and reports any that looks
wrong instead of using it.

**Units** are layout units on the 1920x1080 canvas; everything scales x .667 at 1280x720 and the smallest text
stays caption 24. **Colours** are `GMMenuStyle`'s: Domain inks Frost `#8FD7FF`, Hex `#B18DF7`, Blood `#DA8DA3`,
Bone `#F2E6C4`; Gold `#F2C25A`, Brass, Parchment, Muted, Recess, IronTrim. No red and no magenta anywhere in A, B
or D; in C red stays on Lords and the Keep only. All motion runs on unscaled time.

---

## A. Domains tab: four standing columns

**What's wrong:** four 88-high rows, 604 wide, in a pane 1018 x 732. Three quarters of the pane is empty iron,
and the only colour is four small badges.

**Fix:** the four Domains become four tall coloured columns that fill the pane. Each column is a climb: points
rise from the foot, and the three bonuses are stones set at 3, 6 and 9 on the way up. The right-hand detail pane
stays as it is.

```
 left pane 1018 x 732                                          detail pane (unchanged)
 [ DOMAIN POINTS ]   5 points · 2 bonuses earned
 +-----------+ +-----------+ +-----------+ +-----------+
 |   (*)     | |   (@)     | |   (o)     | |   (#)     |      (*) badge 120, glow behind
 |   FROST   | |    HEX    | |   BLOOD   | |   BONE    |
 |     0     | |     0     | |     3     | |     2     |      total, display 68
 |           | |           | |           | |           |
 | O Shatter | | O Last    | | O ...     | | O ...     |      9 points
 | |         | | |  Rite   | | |         | | |         |
 | O ...     | | O Conta-  | | O ...     | | O ...     |      6 points
 | |         | | |  gion   | | |         | | |         |
 | O Deep    | | O Marked  | | @ Red     | | O Brittle |      3 points; @ = stone set, name Gold
 | | Chill   | | |  Flesh  | | # Thirst  | | # Bones   |      # = rail filled in the Domain ink
 | |         | | | 3 more  | | #         | | # 1 more  |
 +-----------+ +-----------+ +-----------+ +-----------+
```

### A.1 Layout (x, y inside the left pane, which is 1018 x 732 at 54, 156 of the window)
- Title plate `DOMAIN POINTS` stays at 25, 11, 286 x 69. New caption at 330, 30, 400 x 32, Muted:
  `5 points · 2 bonuses earned` (`No points yet` at zero).
- **Four columns, 236 x 624**, at x 16, 266, 516, 766 (gap 14), y 92 to 716. Order Frost, Hex, Blood, Bone.

Inside one column (x, y from its top-left corner):

| y | Size | What |
|---|---|---|
| 0 | 236 x 624 | Body: `style.Plate` in InsetIron. Over it a colour wash: `SPR_DarkFantasyMenus_Gradient_Horizontal_01` **(by name)** turned upright, Domain ink, strongest at the foot and gone by 60% of the height. Over that the Domain's sigil (the card watermark sprites, `GMCard.sigils`), 200 x 200 centred at y 330, ink at 8% |
| 0 | 236 x 624 | Frame: the panel trim (`Frame_Box_Medium_02`), tinted halfway between IronTrim and the Domain ink |
| 18 | 120 | Badge, centred: `Art.recess`, the Domain icon at 72, the `Art.socket` ring in ink. Behind it `Piece.Glow` 260 x 260 in ink, additive |
| 146 | 236 x 44 | Domain name, display face 37, ink, centred |
| 190 | 236 x 76 | Total, display face 68, bold, ink, centred |
| 312 to 588 | 12 wide at x 34 | The rail, upright (`Art.line` on Track). 0 points is y 588, 9 points is y 312 (30.7 per point). Fill in the Domain ink from the foot up |
| 468, 376, 284 | 56 | Three sockets centred on the rail (x 12 to 68) at 3, 6 and 9 points: `Art.recess` + `Art.socket` ring |
| beside each socket | 150 x 84 at x 78 | Bonus name, caption 24, up to two lines. Under the **next** bonus only, one Muted line: `1 more point` / `3 more points` |

### A.2 States
| State | Look |
|---|---|
| **0 points** | Never grey: badge and frame in ink at 45%, wash 10%, no glow. Total `0` in Muted. Rail empty. Sockets Recess with an IronTrim ring and the Domain's rune stone as an imprint at 25%. Names Muted |
| **Some points, no bonus** | Total in ink. Rail filled to the points. Wash 22%. Glow breathes 14% to 22% over 2.4 s. The next bonus's name in Parchment with its `n more` line |
| **Bonus earned** | Its socket holds the Domain's rune stone (`sprites.Stone` with `sprites.sheen`, as on the Runes screen), ring Gold, name Gold. A soft ink bar (the same gradient, 18%) lies behind that name. Wash 30%. An earned bonus stays lit if points later fall (the game's rule); the rail still shows the live points |
| **All three earned** | Frame Gold; `Piece.Crown` (132 x 66, Gold) on the column's top edge; wash 40% |
| **Selected or pointed at** | A second Gold frame, additive, and the column rises 6. The detail pane shows that Domain, as today. Default selection: the Domain with the most points |

### A.3 Motion
- **On opening the tab (0.45 s):** rails fill from the foot and totals count up, columns 0.06 s apart. A stone
  flashes once (the socket flash of the Runes screen) as the fill passes it.
- **Idle:** in a column with at least one point, about 8 small motes in the Domain ink drift inside the column
  (the card mote presets of `levelup_cards_design.md` 3.2: Frost falls, Hex sways up, Blood rises, Bone drifts).
  Each earned stone gets one sheen pass every 6 s, never two at the same instant. A column at 0 has no motion.
- Text never moves, pulses or dims. Nothing bounces.

### A.4 Input and the rest
- Left / Right (and Up / Down) move between columns; a click selects. Same four entries as today.
- The detail pane gains one touch of colour: each bonus named in it gets that Domain's stone, 40, at the left of
  its name row (lit if earned, the 25% imprint if not).
- The Runes screen and the Stats tab keep the row form (`GMDomainPointRow`) built last night.
- **Check at 1280x720:** the longest bonus name fits in two lines at 150 wide without shrinking below 24.

**Reference:** Teamfight Tactics' trait tracker (each trait an emblem in its own colour with its breakpoints
lit as they are reached). Dead Cells' three coloured stat scrolls on the HUD (the build is read as three
coloured totals; from memory). Hades' Mirror of Night (each talent a lit row with its ranks filling; from
memory). All make the build's colours the picture, with the text beside it.

---

## B. Cards: sharp leather, and a little more light

### B.1 Why they look pixelated (found in the files)
- The card body sprite is **`SPR_DarkFantasyMenus_Box_01.png`** (Synty Menus, 1024 x 1024, bilinear, mip maps
  on, sliced with a 400 border at multiplier 6, tinted by `LeatherTint`). It is a flat white shape with no
  texture in it. It is not the problem.
- The "leather" is the layer drawn over it: **`Assets/Gravemarch/UI/Art/Cards/GM_CardGrain.png`**, 512 x 512,
  imported bilinear, no mip maps, uncompressed, drawn tiled through `GM_CardGrain_Multiply.mat`. The import is
  fine. **The blocks are painted into the image.** `GMUIBuilderCards.Grain(512)` builds it from value noise on
  square grids of 8, 16, 32 and 64 pixels (the 8-pixel grid weighs most) plus a hard dark line every 4th pixel,
  then pushes the contrast up. On the card one texel is about one screen pixel, so the player sees 8-pixel
  squares on a 4-pixel grid. A bigger import size or a different filter would not change that.
- The body tints are also near-grey (Frost 54, 74, 88; Hex 71, 58, 86; Blood 88, 53, 61; Bone 85, 76, 62;
  none 72, 66, 59), which is most of "bland".

### B.2 The fix for the texture
- **New texture, AI-made (a texture, not a character: allowed):** `GM_CardLeather.png`, 1024 x 1024, seamless,
  greyscale. Brief for the generation: old tooled leather seen flat-on, fine pores 2 to 4 pixels across, a few
  soft creases and scuffs, even lighting, no stitching, no letters, no border, no visible repeat; values
  between 45% and 100% with a mean near 72%. Greyscale so the Domain tints still colour it. The lead shows the
  owner the tool, prompt, count and cost before generating.
- **Import:** Sprite, sRGB, wrap Repeat, **Bilinear, mip maps on (trilinear)**, compression None, max size 1024.
- **Use:** `GMPickCardArt.grain` points to it. Draw it over the 352 x 492 leather field at **2 texels per unit**
  (a 704 x 984 window of the texture, no tiling inside one card), each card in an offer starting from a
  different corner of the texture so three cards are not identical. Keep the multiply material and the
  scratches layer (`GM_CardWear`).
- The battle HUD's goal plate also uses `GM_CardGrain` and a test checks for it: leave that one alone.
- **New tints** (richer, still dark): Frost 38, 78, 110; Hex 74, 48, 112; Blood 104, 38, 62 (wine, not the elite
  red); Bone 104, 86, 54; no Domain 86, 66, 44.
- **Pass mark:** on a 400% crop of a 1920x1080 capture no square block larger than 2 pixels can be seen, and at
  1280x720 the leather does not shimmer when the card lifts.
- If the owner does not want an AI texture: rebuild the noise at 1024 with grids of 2, 4, 8 and 16 texels and no
  grid lines. Sharp, but it will read as fine sand, not leather.

### B.3 "A bit more flashy", by tier
The window stays calm iron. The light is on the card's edge, its sigil and its metal, and it is thin and slow.

| | Common | Rare | Legendary |
|---|---|---|---|
| Frame | IronTrim | Brass | Gold |
| **Edge light** (new) | the 3-wide Domain rail at 90% (today 28%), with a soft 10-wide glow outside it (`GM_CardGlow.png`, additive, ink at 25%) | glow at 40% | rail and glow in Gold, 55% |
| **Sheen** | one sweep on landing and on focus, as today | plus a slow Brass band every 5 s (0.6 s pass, 14%), on the frame and kind plate only (`sheenMask`) | a Gold band every 3 s across the whole face at 20%. The band is multiplied by the leather texture, so the creases catch the light instead of a flat bar crossing |
| **Rune glow** (new) | the Domain sigil, 280 x 280, centred behind the icon socket: 10% in ink, with an additive copy breathing 0 to 22% over 2.8 s | same | same, in Gold |
| Motes | 8 idle, 24 on focus | 12 idle | 16 idle, Gold |
| Name | Parchment | Parchment | Gold |

- **Lit middle:** a soft pool of the Domain ink (lightened 30%), 360 across, centred on the icon, at 28%, under
  the edge shade. The card's middle is its brightest part; its corners its darkest.
- **Edge light breathes** by 8% over 3 s, each card out of step with its neighbours.
- **On focus:** the sigil flares to 45% and settles in 0.25 s; the edge glow doubles; today's lift and Gold
  frame stay.
- A card with no Domain (gift, plain passive) has no sigil: its pool and edge light are Ember.
- The small sigil at the card's top-right corner (today 96, 7.5%) is removed; the large one replaces it.
- **Limits:** nothing loops faster than 2.8 s; no band covers text for longer than 0.6 s; text never moves; no
  white pixel except in the choice burst; no red, no magenta. Legendary is Gold and Brass only.

**Reference:** Hades' boon choice (each boon panel is soaked in its god's colour with the god's sigil glowing
on it; from memory). Slay the Spire's card rewards (rarity is read from the frame and banner colour, no rarity
word). Hearthstone's golden cards (the rare version is the same card with a moving foil sheen).

**First:** one still for the owner, old and new side by side, of level_up_tiers (Common, Rare, Legendary) and
shrine_gift; then a 5 s clip of the idle motion. Then check 1280x720.

---

## C. The march map: three ideas

**What the game's rules are (`MarchRun.Route`):** 9 steps. Steps 1, 8 and 9 are fixed. Steps 2 to 7 each offer
the same two fields whichever field you took before, and the whole table is known from the start. So the honest
picture is **a road that splits in two and comes together again six times**, not a trunk.

**What's wrong today:** rule 1.1b of last night's design draws the road ahead as one dotted line with one node
per step, so it reads as a straight road with one fork on it.

### C.0 Fixed in every idea: the Pale Keep in frame
**Why it is wrong today (from the code):** step 8's anchor (.38, .745) is almost level with the gate (.50, .76),
so the last leg runs sideways. The Keep view uses a fixed zoom of 2.85 with the Keep node rested at (490, 520):
at that zoom step 8 falls about 470 to the left, off the screen, and the castle stands above the top edge.

- **The road climbs to the gate from the south.** Re-space the centre line (u, v): (.30,.14) (.37,.21) (.44,.29)
  (.50,.36) (.50,.43) (.45,.51) (.44,.58) (.49,.65), then the gate. Rule: step 8 lies within .03 u of the gate
  and at least .10 v south of it. Codex reads the gate's real position, nudges anchors by up to .02 to clear the
  river and walls, and reports the final list.
- **The Keep view is fitted, not a fixed zoom.** Use the largest zoom, no larger than the near zoom, at which all
  of these hold with the Keep node at (700, 500): the castle's whole roofline is below y 190 (under the header);
  step 8's node is fully on screen, right of YOUR BUILD and above y 900; the leg from step 8 to the Keep is
  wholly visible and touches no screen edge.
- The Keep's card hangs from its node as today (the node on the card's top-left corner): card at x 734 to 1174,
  y 500 to 932. The castle is above it, the road comes up on its left.
- The same framing is used for the Keep step, the result view at the Keep, and the start of the first-look
  glide. Delete `KeepZoom`, `KeepRestX`, `KeepRestY`.
- **Pass mark:** in the march_keep capture at both sizes the whole castle, the Keep node, step 8's node and the
  road between them are visible.

Also kept in every idea: the cards sealed to their nodes (the owner's choice of 1 December), the header with its
nine pips, the three line kinds (taken: solid gold; open: pale dashes; ahead: thin dots), YOUR BUILD.

### C.1 Idea 1 (recommended): the braided road
**Pitch.** Draw what is true: every fork, all the way to the Keep. Each step ahead shows its two fields side by
side, and between one step and the next the two roads meet at a crossroads and part again. The road becomes a
braid of six loops ending in the Lord at the gate, so it can never be read as a straight line. Each field ahead
shows the colour of the Domain it pays, so the player can plan: "Frost now, and Frost again two steps on."

```
                [ castle ]
                   (K)                 9  the Pale Keep
                    |
                   (L)                 8  one Lord at the gate
                   / \
                (h)   (b)              7  h = Hex mark, b = Bone mark
                   \ /
                    x                  crossroads
                   / \
                (L)   (L)              6  two Lords, red rings
                   \ /
                    x
                   / \
                (f)   (b)              5
                   \ /
                    x
     +--------+    / \    +--------+
     | card 1 |-(1)   (2)-| card 2 |   4  the open step, spread wide for its cards
     +--------+    \ /    +--------+
                    x  pale dashes
                   /
        (o) . . (flag)                 3  taken (gold flag); (o) the Lord you passed up, dim
```

- **How the fork reads at each step.** Step 1: one node, and above it the first split is already drawn. Steps 2
  to 7: the open pair spreads to 550 apart with a card sealed to each (as today); the current node's dashes run
  to the crossroads and on to both. Above them the braid continues, so the next choice is in view while this one
  is made. Step 8: the two roads from step 7 meet at the single Lord. Step 9: one road to the gate.
- **Positions.** The two nodes of a step ahead sit 95 either side of the centre line at the near zoom (190
  apart; steps 170 apart, so each loop is about square). The crossroads is on the centre line halfway between
  two steps: a 14 pip (`Piece.Pip`, IronTrim). Only the open step spreads to 550: its nodes glide out in 0.3 s
  as their cards fade in. All other hide positions are fixed.
- **A field ahead:** socket 56 (`Ring_Small_12_Variant_01` + background), holding the mark of what it pays: the
  Domain icon in the Domain ink for points, the Domain's rune stone for a rune. A Lord ahead: 64, the red spiked
  ring, a 20 Domain pip on its lower edge. One line `A Lord waits here` centred under each Lord pair, not one
  per node. No other labels ahead.
- **Pointing at a field ahead** shows the far-zoom chip (300 x 84): name and reward line. It cannot be picked.
  Step 8's Lord depends on the road taken at step 7: until then its chip reads `The gate's Lord depends on
  your road.`
- **Behind you:** the taken road is solid gold through its crossroads. The field passed up stays, at 35%, with
  its dotted links at 18%. (This reverses last night's rule that it disappears: here it is the proof that there
  was a choice.)
- **What the player sees of the future:** everything. Both fields of every step, what kind they are and which
  Domain they pay; names and exact rewards on pointing. No fog. The table is fixed, so nothing is spoiled.
- **Far zoom:** the whole braid from Cold Harrow to the castle on one screen.
- **Reference:** Slay the Spire's map (the whole act's web is shown from the first room, each node an icon of
  its kind, the boss at the top). Inscryption's map (a paper map of branching icon nodes; from memory).
- **March structure:** unchanged. No rules, saves or balance touched.
- **Cost:** about one Codex round in `GMMarchMap.cs` only. No new art.

### C.2 Idea 2: the lantern
**Pitch.** Show only what the army can see. Ahead of the open fork the hide lies in dark blue fog; the only
lines ahead are the two branches, so the picture is one large fork and nothing else. Far off, the Pale Keep
burns red above the fog as the goal.

```
      ~ ~ ~ ~ ~ fog ~ ~ ~ ~ [ castle, lit red ] ~ ~ ~
      ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~
               '  '            '  '        two short stubs past each option, fading out
                \/              \/
     +--------+-(1)            (2)-+--------+
     | card 1 |    \          /    | card 2 |
     +--------+     \        /     +--------+
                     \      /
                      (flag)   you
                        |
              (o) . . .(o)     gold road; the field passed up, dim
```

- **How the fork reads at each step:** the fork is the only thing lit ahead of the flag. Two short dotted stubs
  leave each option and fade into the fog, so the player knows another choice follows. At step 8 and 9 there is
  one branch and no stubs.
- **What the player sees of the future:** the next two fields only. The header pips still tell how many steps
  remain and where the Lords are. The Keep is always visible.
- **Fog:** the hide beyond the open step darkened by an upright gradient in deep blue-violet (26, 22, 48 at 70%,
  never grey), with one slow drifting mist effect from the owned VFX library **(by name: Codex picks one from
  the index and reports it)**. It rolls back one step in 0.6 s after each battle.
- **Reference:** Hades' chamber doors (only the next reward is known). Darkest Dungeon's dungeon map (rooms
  ahead are unknown until scouted; from memory). FTL (a beacon's content is unknown until you jump; from memory).
- **March structure:** unchanged.
- **Cost:** about half a round. No new art.
- **Weak points:** most of the hide is dark, the march's length is not felt, and the player cannot plan Domains
  ahead although the game knows the whole table.

### C.3 Idea 3: the web (needs a different march)
**Pitch.** A real branching map: three roads north, and each field leads to only one or two of the next. Taking
the west road now closes the east road for a while; roads merge again at each Lord. The choice is a route, not
just the next reward.

```
                   (K)
                    |
                   (L)                 8
                 /  |  \
              (a)  (b)  (c)            7
               | \  |  / |
              (L)    +   (L)           6  roads merge at the Lords
               | \     / |
              (d)  (e)  (f)            5
               | X  |    |
              (g)  (h)  (i)            4
                \   |   /
                 (L) (L)               3
                  | X |
                 (j) (k)               2
                   \ /
                   (1)
```

- **How the fork reads at each step:** every node shows its one or two ways out; the open choices are the nodes
  linked to where you stand.
- **What the player sees of the future:** the whole web, as in Idea 1.
- **Reference:** Slay the Spire's map exactly; Across the Obelisk's act maps (from memory).
- **March structure: this changes it, plainly.** Today every step offers the same two fields whatever came
  before. A web needs about 20 fields instead of 15 (new names and rewards; the six battle scenes are reused as
  today), a route table that is a graph, a new save format for the path, the step-8 Lord rule rewritten, and a
  balance pass so every route can still reach its Domain bonuses. To keep the rule "a choice after every
  battle", every node needs two ways out.
- **Cost:** two to three rounds including the balance work. Not for this test build.

### C.4 Recommendation
**Idea 1.** It is the only one that shows the rule as it is, it adds colour to the hide (Domain marks all the
way up the road), it gives the player something to plan, and it changes no rules. Idea 2 is cheaper and
cleaner but hides a table the game already knows. Idea 3 is the better game in the long run, and Idea 1's
drawing code is the base for it if the owner wants it later.

**First:** editor renders for the owner at both sizes of step 1, the step 4 fork, the far zoom and the Keep
step, before a player build.

---

## D. The greatsword on the Runes screen

**What's wrong:** the bay shows a live render of the Knight's own sword. It is a Synty low-poly model: few
flat faces, a six-sided guard, a stepped grip. At 900 wide every face shows. Last night's lighting fix made it
darker, not smoother. No lighting can fix it: the faces are the model.

| Option | What | Cost | Verdict |
|---|---|---|---|
| **D1. Painted sword (recommended)** | An AI-made 2D illustration per sword look (four looks today: Worn soldier, Knight, Dark knight, Grave champion). A texture, not a character or animation: allowed | 4 images + about half a day | Best look; the usual answer in the genre |
| D2. The same model, smoothed | Preview copy only: smooth the normals (60 degree angle), turn the blade flat to the camera (roll 0, today -32 shows the bevels), a steel gradient along the blade, 4x anti-aliasing on the render | a few hours, owned only | Better, but the outline stays chunky |
| D3. Buy a detailed sword model | I cannot name a pack I have checked without store research, which this brief rules out | unknown | Not advised: a detailed sword in the bay would not match the low-poly sword in the Knight's hands |

**D1 in detail**
- **Source:** a clean flat render of each owned sword (3600 x 560, neutral light) is the guide image, so the
  painting keeps that sword's outline and proportions.
- **Brief for the generation:** a dark-fantasy greatsword lying level, pommel left, point right; worn dark
  steel with a bright edge line and one soft highlight along the fuller; wrapped leather grip; aged metal guard;
  lit from the upper left; painted, serious, not cartoon; transparent background; no hand, no text, no glow, no
  Domain colour. Output 1800 x 280 with alpha. The lead shows the owner the tool, prompt, count and cost first.
- **Import:** Sprite, Bilinear, no mip maps, compression None. Drawn 900 x 140 at 31, 14 in the bay, in place of
  the render.
- **Rune glows:** the hilt and tip glows become two additive glow sprites (`GM_CardGlow` / `Piece.Glow`) in the
  rune's Domain colour, masked by the sword's own shape, at the hilt and tip points stored per painting. Empty
  sockets: no glow.
- **Motion:** the slow streak along the blade every 8 s stays, masked by the sword's shape. Nothing else moves.
- **Kept:** the bay, its shadow layer, the socket lines, sockets and captions. The 3D stage, its camera and
  lights are switched off on this screen.
- **Pass mark:** in the capture the blade has no flat faces or stair-steps, and its faces are darker than the
  bay's bronze frame.

**Reference:** Path of Exile's item sockets (the weapon is a painted picture with its sockets laid over it).
Diablo II's inventory (every weapon is a painted 2D picture, gems set into it). Hades' weapon aspects screen (a
painted weapon portrait; from memory).

---

## Both sizes
Captures to check at 1280x720: a Domain column's two-line bonus name; a Legendary card's edge light (not a blur
at 267 wide); the braid's 56 nodes ahead (37 real pixels) with their Domain marks still readable; the Keep step.

## Questions for the owner
1. **The map:** Idea 1, the braided road with every fork shown to the Keep (my pick); Idea 2, the lantern (only
   the next fork, fog beyond); or Idea 3, the web (a new march structure, later).
2. **Domains tab:** four tall coloured columns that fill the page (my pick), or keep the rows and only make them
   wider and brighter.
3. **Card leather:** an AI-made leather texture (my pick), or sharper computer noise with no AI art.
4. **The sword:** a painted AI illustration per sword look (my pick), or keep the 3D sword and smooth it.

## The owner's answers (2026-12-02)
1. Map: **Idea 2, the lantern** (fog ahead, only the next fork lit, the Keep burning red as the goal). The Keep
   framing fix (C.0) applies.
2. Domains tab: **four tall columns** (A).
3. Card leather: **AI-made leather texture** (B.2). The lead generates it after the owner approves the exact
   generation; until then Codex wires the slot and keeps the current grain as the fallback.
4. Sword: **smooth the 3D sword**, owned assets only (D fallback): smooth normals, blade flat to the camera,
   anti-aliasing. No AI sword.
