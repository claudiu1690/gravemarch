# The march map: four concepts (Fable, 2026-12-04)

**Design only. Nothing is built and I rendered nothing.** The reference games are described from memory; look
each one up before judging. Prefab and sprite names are real names from `Assets/Synty`, checked by file name
only: I did not open or measure the pieces.

The owner's note (4 Dec): the march road "looks crowded and too big as in zoomed in"; it "needs to feel like a
road to the Pale Keep but shouldn't be an actual road"; "you should have choices as to where you can go next";
"the zone itself on the map needs to match the battlefield in terms of biome, color".

## 1. Why today's map fails (from `GMMarchMap.cs` and `MarchHide.jpg`)

| Complaint | What causes it today |
|---|---|
| Too zoomed in | The view rests at 1.65 times the far zoom, so only about two steps fit. You must drag or use the wheel to see where you are going. |
| Crowded | Two cards of 440 x 432 hang on the map, plus the header with nine pips, YOUR BUILD, two buttons, fog, dashes and labels. The cards alone cover a fifth of the screen. |
| A literal road | A drawn line with dashes and dots runs up the hide. |
| Zones don't match | The hide is the old conquest map: flat leather patches in dull green, slate and maroon, coloured by the old province Domains. None of it looks like the field you then fight on. |

## 2. Two things found while reading (they affect every concept)

1. **Fifteen place names share six fields.** `MarchRun.Route` loads only Cold Harrow, Keep Terrace, Gallows
   Heath, Scorchmoor, The Cinder Seat and the Pale Keep. "Rimewatch" is fought on Keep Terrace, "Blackfen" on
   Gallows Heath, "Graven Hollow" on Cold Harrow. So **no frozen field and no fen are on the march today.**
   The snowy Rimewatch, Blackfen, Vesper Abbey, Cinderwick and both Redwater scenes are the old road-battle
   scenes; they are not arenas.
   **Rule for every concept: a zone looks like the scene that loads, never like its name.** Otherwise the map
   promises snow and delivers a stone terrace. Fixing the names (or building more arenas) is the owner's call;
   see question 2.
2. **There are no optional side battles in the code.** Every step is fixed or a choice of two that joins again.
   "Side" below means the left and right option of a fork. All four concepts leave room for a third option per
   step if run variety (plan step 9) adds one; none of them needs it.

## 3. Rules kept in all four concepts

| Rule | How |
|---|---|
| The lantern (decision 99) | Places you have taken are lit. The next choice is lit brightest. Everything beyond is dark. The Pale Keep is always lit. |
| No road line | Nothing is drawn as a road. Direction comes from light, from the Keep, and from the trail of places you took. |
| Choices | Two per step at steps 2 to 7, one at 1, 8 and 9, exactly as `MarchRun` works. No rule changes. Works with a shuffled road: a zone's look is picked by its field, wherever the shuffle puts it. |
| One small plate per option | Replaces the 440 x 432 card. About 300 x 150, textured (`GMMenuStyle.Panel`, Synty frame). Details below. |
| Colour | Red only on Lord and Pale Keep marks. No magenta. No purple light. The dark between zones is deep night blue, never grey. |
| No arrows, no flat rings | Marks are the Synty sockets and icons already in the game. |
| Death and win panel, RUNES (G), SKILLS AND STATS (Tab) | Unchanged from `march_map_design.md`. |

**The plate (same words in every concept):**
```
GALLOWS HEATH                      THE CINDER SEAT              (red frame trim: a Lord)
Enemy    Pale Court                Enemy    Cinder Host
If you win   +3 Blood              Lord     Sanguis the Tithe-Taker
Twist    Two captains              If you win   a Greater Blood rune
```
- The Lord line only on Lord steps. The Twist line only when the fork has a modifier (plan step 9); it is one
  plain line, with an owned map icon beside it (`Icons_Map`: Monster for an elite pack, Lightning for a field
  hazard, Lock for no shrine; check the sprites when building).
- Pointing at an option shows what changes in YOUR BUILD in one line under the plate ("Blood goes from 2 to 5").
  The YOUR BUILD panel itself becomes a button, not a box that is always open.

## 4. What each field looks like (the source for every zone)

From the builders (`BattleBuilder`, `TerraceBuilder`, `HeathBuilder`, `R35FieldSeat`, `R36Hall`, `MarchBuilder`)
and `MarchFields.jpg`.

| Field | On the march | Biome and ground | Light and far colour | Landmark | Owned pieces for a small version |
|---|---|---|---|---|---|
| Cold Harrow | yes | Walled graveyard: moss green, wet earth, slate | Lavender moon, wight-green glow, deep blue `#122C54` | The Wight Gate, green fire | `PolygonDarkFantasy/Prefabs/Building/SM_Bld_Gates_Cemetary_01`, `PNB_Swamp_Marshland/Prefabs/Props/SM_Prop_Tombstone_01`-`04`, `SM_Env_Tree_Dead_*` |
| Keep Terrace | yes | Stone terrace high in the keep, jade moss paving | Cold moon, gold torches, deep blue `#122C54` | Keep towers and banners | `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Wall_L_01`-`03`, `SM_Bld_Battlements_01`, `Props/SM_Prop_Banner_*`, `SM_Prop_Brazier_02` |
| Gallows Heath | yes | Open moor after sunset: rust-gold grass, heather | Amber haze `#A0663E`, indigo above | The gallows tree | `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gallows_01`, `SM_Prop_Gibbet_01`, `PolygonDungeonRealms/Prefabs/Environments/SM_Env_Tree_Dead_Windswept_01` |
| Scorchmoor | yes | Burnt moor at night: char-dark soil, thin lava lines | Copper haze `#66482E`, ember light | Two giant bone hands | `PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Bone_Hand_L_01`, `_R_01`, `SM_Env_Lava_Line_01`, `SM_Env_Hell_Obelisk_01`-`05`, `PolygonParticleFX/Prefabs/FX_Embers_01` |
| The Cinder Seat | yes | Basalt forge court ringed by a slag channel | Ember orange on black, gold pools | The turning wheel and throne | `PolygonDungeonRealms/Prefabs/Environments/SM_Env_Dwarf_Lava_Wheel_01`, `SM_Env_Dwarf_Lava_Duct_01`, `FX/FX_Lava_Bubbles_01`, `PolygonDarkFantasy/Prefabs/Environment/SM_Env_Basalt_01`-`05` |
| The Pale Keep | yes | Roofless throne hall, plum flagstones | Moon through the rose window, candle gold, wight-green beam | The castle and its beam | The castle already on the map scene (`SM_Bld_Wall_L_Gate_02`, walls, towers), `WorldKit.Wightlight` |
| Blackfen | no (road scene) | Fen causeway, teal water | Blue-green `#24595A`, lantern gold | The Drowned Shrine | `PNB_Swamp_Marshland/Prefabs/SM_Env_Tree_Swamp_01`-`04`, `SM_Env_Tree_Mangrove_01`, `SM_Bld_Shack_Swamp_01`, `Props/SM_Prop_Swamp_Lantern_01` |
| Rimewatch | no (road scene) | Snow pass, blue-lilac snow | Ice blue `#446C95`, brazier gold | The watch-tower | Tower from Dark Fortress walls, `PolygonParticleFX/Prefabs/FX_Blizzard_Snow_01`. **We own no snow ground or ice models; the snow is our own painted ground.** |
| Vesper Abbey | no (road scene) | Dusk heath, pale gold pilgrim road | Last sun gold, violet sky `#40245A` | The abbey front, lit window | `PolygonDarkFantasy/Prefabs/Building/SM_Bld_Wall_Window_Huge_01`, tombstones |
| Cinderwick | no (road scene) | Burning forge town, soot cobbles | Copper smoke `#3C1614`, fires | The Great Forge | Dark Fantasy house shells as placed by `MarchBuilder`, `FX_Fire_*` |
| Redwater Ford | no (road scene) | Shingle river, drowned bridge | Moonlit water, lanterns | The broken bridge | `PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Bridge_L_Broken_01` |
| Redwater Gate | no (road scene) | Siege camp, trampled earth, limestone | Orange camp fires, indigo standards | Twin gate towers, fallen drawbridge | `PolygonDungeonRealms/Prefabs/Buildings/SM_Bld_Camp_Tent_01`-`06`, `PolygonDarkFortress/Prefabs/Props/SM_Prop_Ballista_01` |

Only the first six need zone art now. The other six are listed so a zone exists the day one of them becomes an arena.

---

## 5. Concept A: The far land

**Pitch.** The whole march on one screen, seen from high and far: each battlefield is a small lit piece of its
own land standing in the dark, and the Pale Keep stands at the far end under its green beam.

**Reference.** *Into the Breach*, the island select screen (main reference). Also the campaign map of
*Total War: Warhammer*, where the battle map matches the ground your army stands on.

| Borrowed | Changed |
|---|---|
| Into the Breach: a few separate land pieces, each plainly its own biome (grass, sand, ice, acid), seen from far away with empty water between them. You read the biome before you read any text. | Ours stand in dark night haze, not sea. They are laid out in rows toward the Keep, not free to pick in any order. Only the next two can be picked. |
| Total War: what you see on the map is what you fight on. | No armies moving about, no provinces, no borders. |

**What you see.**
- Camera fixed, high (about 60 degrees down) and far back. No drag, no wheel, no "my position" button: there is
  nothing off screen.
- Fifteen pieces at most in nine rows: 1, 2, 2, 2, 2, 2, 2, 1, then the Keep. Rows drift left and right a
  little so it reads as land, not a grid. Near pieces about 210 px wide, far ones about 110 px.
- Each piece is a rough-edged slab of that field's own ground with its landmark standing on it and one light of
  its own colour: a gold moor with a gallows tree, a black slab cut by glowing lava lines with two bone hands.
- Lit at any moment: the pieces you took (a trail), the two you can pick (brightest, with plates), and the Keep.
  All other pieces are dark shapes. The piece you passed up goes dark too.
- **The road without a road:** the trail of lit pieces behind you, your banner on the last one, and the beam
  ahead. No line is drawn.
- The Keep: the castle that is already on the map scene, at the top centre, three times the height of any other
  piece, with the green beam (`WorldKit.Wightlight`) reaching the top of the screen. Its mark is red.
- The header with nine pips goes: the land itself shows the count. One small line stays at the top:
  "Step 6 of 9".

**How the choice works.**
- The two lit pieces are the choice. Click the piece or its plate, or press 1 or 2. Pointing lifts the piece's
  light and turns its plate trim gold.
- A plate sits under each lit piece, never on top of the land. Two plates on screen, nothing else open.
- A Lord step: the piece carries a red standard (`PolygonDungeonRealms/Prefabs/Props/SM_Prop_Banner_*` with the
  red Lord mark as a screen sprite above it) and the plate has red trim.
- A Twist: an icon chip on the plate's corner and the Twist line.
- Fixed steps (1, 8, 9): one lit piece, one plate.

**How zones match.** Each piece is built from the table in section 4: the field's own ground material, its
landmark pieces scaled down, its key light colour, one small effect (embers, mist, green fire). The piece and
the battle share materials, so the colours cannot drift apart.

**Owned art.**
- Land pieces: the Synty pieces in section 4, scaled down with their own materials (the map scene already does
  this: `ConquestBuilder.Mini`). Ground: each field's existing ground material on a new rough-edged slab mesh
  made by the builder.
- Dark between pieces: `PolygonParticleFX/Prefabs/FX_Fog_Small_01` (already used for the lantern mist),
  `PNB_Core/Prefabs/SM_Env_Fog_Ring_01`.
- Banner: `PolygonDarkFortress/Prefabs/Props/SM_Prop_Flag_01`. Plates and marks: the sprites the map uses now
  (`SPR_DarkFantasy_Ring_Small_12_Variant_01`, `SPR_DarkFantasyMenus_Frame_Ring_03` and `_07`,
  `Icon_Helmet_01`, `Icon_Swords_01`, `Frame_Box_Medium_02`).
- **Nothing to draw or buy.** The slab mesh is generated, like the fields' own ground.

**How it plays.**
- Minute 1: one green graveyard piece glows at the bottom with your banner on it. Above it two pieces light up:
  blue-grey stone with towers on the left, gold moor with a gallows on the right. Far above, small, the Keep
  and its beam. Everything between is dark shapes. You see how far it is and that there is always a fork.
- End of run: eight lit pieces wind up the screen behind your banner, each a different colour: the run's
  history at a glance. One dark stretch is left, then the gate. On a win the Keep's beam goes out.
  On a death the piece where you fell keeps the red skull token.

**Build size: medium.** Six zone pieces, a new map scene in place of the hide (the miniature code exists), the
view fixed and the pan and zoom code removed, plates in place of cards. Twelve pieces if every scene gets one.

**Risks.**
- Low-poly pieces seen small can look like toys. Keep them dark, lit from one side, in haze. Check one still
  before anything else.
- Fifteen pieces could crowd again. Dark pieces must be real silhouettes: no marks, no labels, no glow.
- The far rows are small at 1280 x 720. The plates carry the text; the land carries only colour and shape.
- An earlier relief table (map A, archived) lost to the hide in November. This is not that table: separate
  pieces in the dark, no frame, no candles, no borders.

---

## 6. Concept B: The horizon

**Pitch.** No map. You stand with your camp and look across the land: two places lie ahead, left and right,
each lit in its own colours, and the Pale Keep stands on the skyline, larger after every battle.

**Reference.** *Journey* (the mountain is in view from the first minute and grows until you reach it) and
*Elden Ring* (the Erdtree on every skyline), for the goal. *Hades*, the two chamber doors, for the choice.

| Borrowed | Changed |
|---|---|
| Journey: the goal is always in the picture and its size is your progress bar. | Ours is a still view between battles, not a walk. |
| Hades: the choice is made in the world, between two things you can see, each showing what it gives. | Places, not doors; and you see where the whole thing ends. |

**What you see.**
- Camera low, about 8 m up on a rise, a normal lens, looking north. The frame holds three layers and nothing
  else: near (your camp, small, bottom centre), middle (the two places), far (the Keep).
- The two places are the left and right thirds of the picture, in the middle distance: a real slice of each
  field with its landmark against its own sky glow.
- Between and behind them the land is dark. No later forks are shown.
- The Keep is the centre of the skyline with its green beam. About 60 px tall at step 1, 420 px at step 8.
  At step 9 it fills the frame with the gate open.
- **The road without a road:** you never see one. The Keep grows, the sky turns from dusk to deep night to the
  green storm over the Keep, and the camp moves forward.
- A thin row of nine small marks at the top shows steps done and where the Lords are.

**How the choice works.**
- Left place or right place. Click the place or its plate, or press 1 or 2. Pointing brightens it and dims
  the other.
- A plate stands under each place. A Lord step: a red standard and a red-lit brazier in front of that place,
  red plate trim. A Twist: the line and icon on the plate.
- Fixed steps: one place, centred under the Keep. Step 8 is the gate's Lord right in front of the wall.
- Picking: a 0.4 s push toward the chosen place, then the fade to battle.

**How zones match.** Best of the four: each place is a view of the field's own pieces under the field's own
light, at a size where the landmark is unmistakable. Gallows Heath is a gold dusk with the tree; the Cinder
Seat is a black court with the wheel turning over lava.

**Owned art.**
- Each place: a landmark group taken from that field's builder (section 4 pieces at full size), seen from one
  side only.
- Camp: `PolygonDungeonRealms/Prefabs/Buildings/SM_Bld_Camp_Tent_01`-`06`,
  `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Campfire_Setup_01`, `PolygonDarkFortress/Prefabs/Props/SM_Prop_Flag_01`.
- Skyline: `PolygonDarkFortress/Prefabs/Environment/SM_Env_MountainRange_01` (already ringing the map scene),
  the map scene's castle, `WorldKit.Wightlight`, the `WorldSky` night sky.
- Haze: `FX_Fog_Small_01`, `PolygonParticleFX/Prefabs/FX_Fog_Big_01`.
- **Nothing to draw or buy.** No characters are needed; the camp is tents and a fire.

**How it plays.**
- Minute 1: a small camp fire, a green-lit graveyard gate ahead, and a tiny pale tower with a green thread of
  light on the far skyline. One place, one plate, MARCH.
- Step 2: the same view, the Keep a little nearer; stone towers in cold blue on the left, the gold moor on
  the right.
- End of run: the Keep's wall fills half the sky, the beam is overhead, the sky is green-black. One place:
  the gate.

**Build size: large.** Six place kits, a camp, a skyline that scales by step, three sky states, and a new
scene and view. A cheaper form (each place a rendered still of the real field, set into the haze) is medium
but may look pasted in.

**Risks.**
- You cannot see the journey behind you or plan ahead. That fits the lantern, but the row of nine marks then
  does all the work.
- Left and right places can look like two postcards unless the ground between them is dressed.
- Largest art job of the four for a screen seen for ten seconds at a time.

---

## 7. Concept C: The marshal's strip

**Pitch.** The whole march as one calm strip across the screen, left to right: nine small round windows, each
showing its battlefield, with the Pale Keep as the big window at the right end.

**Reference.** *FTL: Faster Than Light*, the sector map.

| Borrowed | Changed |
|---|---|
| A left-to-right strip of small colour-coded marks, the exit at the far right, thin lines only from where you are to where you can go next. The whole trip fits one screen with space to spare. | Each mark is a picture of the field, not a coloured dot. Marks beyond the next step are dark (the lantern). Always two choices, not a tree. |

**What you see.**
- Flat, no camera. The strip sits in the middle third of the screen: nine columns about 190 px apart.
- A window is a round crop of that field's render in a Synty ring. Taken: 84 px, gold ring. The two options:
  150 px, one above and one below the centre line, with plates beside them. Ahead: 64 px, dark glass with only
  a swords or helm mark. The Keep: 200 px, always lit, red ring.
- Behind the strip the whole screen is a soft, darkened view of the field you last fought on. Pointing at an
  option fades that half of the screen to the option's field. So the screen's colour is where you are, and
  the choice is a choice between two colours.
- **The road without a road:** left is behind, right is ahead, the Keep is the last thing on the right. The
  only lines are two thin ones from your window to the two options (decision 100).

**How the choice works.** The two large windows. Click a window or its plate, or press 1 or 2. Lord: red spiked
ring (`Frame_Ring_03`) and red trim. Twist: the plate line and icon. Fixed steps: one large window on the line.

**How zones match.** Each window and the backdrop are renders of the real scene (`MarchFieldCapture` already
makes them for the cards; `MarchFields.jpg` holds six). A new field gets its window by running the capture.

**Owned art.** The renders above. Rings and marks as today. Plates as in section 3. Fog over the columns
ahead: `FX_Fog_Small_01`. **Nothing to draw or buy.**

**How it plays.**
- Minute 1: one lit window on the left (green graveyard), two large ones beside it, six dark ones, the Keep
  bright at the right edge. The backdrop is the graveyard.
- End of run: a row of eight gold-ringed pictures in eight different colours, the Keep's window next. The
  backdrop is the last Lord's field.

**Build size: small.** A new layout in `GMMarchMap.cs`; the hide scene, pan and zoom go; no new art.

**Risks.**
- It is a chart. It can read as a progress bar with pictures rather than a place.
- Round crops at 84 px show colour well but not landmarks.
- The least exciting screenshot of the four.

---

## 8. Concept D: The two gates

**Pitch.** No map at all: two tall pictures of the two battlefields side by side, and between them, far off,
the Pale Keep.

**Reference.** *Monster Train*, the track choice after each battle (left branch or right branch, each side
listing what you get, both joining again at the next fight). That is exactly how our march is built.

| Borrowed | Changed |
|---|---|
| The screen is the fork: left side, right side, pick one, they meet again. Nothing else competes. | Each side is a large picture of the field you will fight on, not a row of icons. The goal is in view between them. |

**What you see.**
- Two framed pictures, about 760 x 760 each, left and right: wide renders of the two fields.
- Between them a column about 240 px wide: night sky, the Keep small in the distance with its beam, growing
  each step as in concept B, and nine small marks climbing toward it.
- **The road without a road:** the column in the middle. You always look through the gap at the Keep.

**How the choice works.** Click a picture or press 1 or 2. The plate sits on the lower edge of each picture.
Lord: red trim and the Lord's name large. Twist: plate line and icon. Fixed steps: one picture, centred.

**How zones match.** The picture is the battlefield.

**Owned art.** Field renders (`MarchFieldCapture`), `SPR_DarkFantasyMenus_Frame_Box_Large_*` frames, the map
scene's castle rendered once for the column. **Nothing to draw or buy.**

**How it plays.**
- Minute 1: one picture (Cold Harrow), the Keep a speck above it.
- End of run: one picture of the gate's Lord, the Keep filling the column.

**Build size: small.**

**Risks.**
- It answers "choices" and "match the battlefield" and "not crowded", but it is not a map. There is no land
  and no sense of where places lie.
- Six fields mean the same pictures come round often; on a map that reads as "that kind of land again", on
  full-screen pictures it reads as repetition.

---

## 9. Side by side

| | A. The far land | B. The horizon | C. The marshal's strip | D. The two gates |
|---|---|---|---|---|
| Look it up | Into the Breach island select | Journey's mountain; Hades doors | FTL sector map | Monster Train track choice |
| Fixes "too zoomed in" | Whole march, fixed far view | Wide landscape | Whole march, flat | No map |
| Fixes "crowded" | Two plates, dark between | Two places, one skyline | Two plates, small windows | Two pictures |
| Road, but not a road | Lit trail and the beam | The Keep grows | Left to right | The gap to the Keep |
| Zone matches field | Small 3D piece, same materials | Real pieces, full size | Render in a window | Full render |
| See the whole journey | Yes | No | Yes | Only as nine marks |
| Build | Medium | Large | Small | Small |
| Main risk | Toy look | Cost | Reads as a chart | Not a map |

## 10. My pick

**Concept A, the far land.** It is the only one that answers all four of the owner's sentences with the map
itself: far and calm, a journey you can see end to end, a choice of two lit places, and each place plainly its
own land. It also keeps what was already decided (the lantern, the Keep as the goal, a choice after every
battle) and it is ready for the shuffled road and for tiers (a storm or eclipse over the whole land).

**Second: B**, if the owner wants mood over overview and accepts the cost. **Fallback: C**, if A's first still
looks like toys; C needs no new scene and can ship in one round.

**First step, before any build:** one still of concept A at the step 6 fork (section 11), beside today's map
at the same step. If the owner says yes to the still, build. If he says no, the same day's work shows him C.

## 11. One mockup per concept (for a builder to render as a still)

All four show **the same moment: the step 6 fork, a Lord step.** Taken so far: Cold Harrow, Keep Terrace,
Cold Harrow, Scorchmoor, Keep Terrace. Options: left **Hollowfane** on the Gallows Heath field (Lord: Hrimgar
the Pale Warden), right **The Cinder Seat** (Lord: Sanguis the Tithe-Taker). 1920 x 1080.

**A. The far land.** Dark night-blue ground haze fills the frame. From the bottom centre a loose line of five
small lit land pieces climbs to mid-screen: green graveyard, blue stone terrace with towers, green graveyard,
black slab with lava lines and two bone hands, blue terrace again; a small flag stands on the last. Just above
it, two brighter and slightly larger pieces side by side with a wide gap: left a gold moor with a gallows tree
in amber haze, right a black court with glowing channels and a wheel. A red standard on each. Under each a
300 x 150 iron plate with the words from section 3. Above them four dark silhouettes, hardly visible. At the
top centre the castle, tall, cold, with a thin green beam to the top edge. Top left, small: "Step 6 of 9".
No other panels.

**B. The horizon.** Eye-level night landscape. Bottom centre: three small tents, a fire, a flag. Left third,
middle distance: a low gold hill with the gallows tree against an amber band of sky, a red standard and
brazier in front. Right third: black rock with orange channels and the big wheel, ember glow on smoke above,
a red standard in front. Between them dark rolling ground. Centre skyline: the Keep, about 300 px tall, with
the green beam; the sky deep indigo turning green-black near the Keep. A plate under each place. Nine small
marks along the top, five gold.

**C. The marshal's strip.** Backdrop: a darkened, soft view of Keep Terrace (blue stone) over the whole
screen. Across the middle, left to right: five 84 px gold-ringed round pictures (green, blue, green,
ember-black, blue); then two 150 px windows, one above and one below the line, gold moor above and lava court
below, each in a red spiked ring with a plate to its right; two thin pale lines run to them from the fifth
picture; then two 64 px dark windows (swords, red helm); then at the right edge a 200 px window of the castle
in a red ring.

**D. The two gates.** Two 760 x 760 iron-framed pictures: left Gallows Heath at dusk, right the Cinder Seat.
Each has a red-trimmed plate across its lower edge with the Lord's name large. Between them a 240 px column
of night sky: the Keep about 260 px tall with its beam, and nine small marks rising toward it, five gold.

## 12. Questions for the owner

1. **Which concept?** A, the far land (my pick); B, the horizon; C, the strip; D, the two gates.
2. **Names and fields.** Fifteen names, six fields. Either (a) the map shows the real field under every name
   (my pick for now: honest and free), (b) the march uses only the six real names, or (c) more arenas get built
   so that Rimewatch is snow and Blackfen is fen (the right answer later, a field at a time).
3. **How dark is "dark" ahead?** Fully dark shapes (my pick, the lantern as decided), or let each far zone's
   colour glow faintly so you can see "fire ahead, then stone".
4. **Lines.** None at all in A, B and D (my pick: light does the job); decision 100's two thin dotted lines
   from you to the next places can be kept if the owner misses them.
