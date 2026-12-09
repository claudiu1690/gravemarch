# The march as a territory map (Fable, 2026-12-04)

**Design only. Nothing is built and I rendered nothing.** Replaces concept A of `march_map_concepts.md`
(rejected 4 Dec: "i want a regular map with territories... like our conquest map but not really.. because we
are going towards the pale keep"). The field table (section 4 of that doc) and the plate still apply.
Prefab names are real names from `Assets/Synty` and `ConquestBuilder.cs`, checked by name only. Screen
positions are targets for a builder, not measured.

**The idea in one line.** The Harrowmark is one long neck of land cut into 20 bordered territories in nine
lines; you start at its foot, the Pale Keep stands at its head, and each battle you won moves your border one
line closer to it.

---

## 1. The old conquest map: what we keep, what changes

**What it looked like** (`ConquestBuilder.cs`, map W "the wide war-hide"; shot `docs/ui_audit/.../conquest_map_1920x1080.png`):
a dark leather hide on a candle-lit war table, 20 provinces in five rows, borders burnt in ink with gold dashes,
a river down the middle between the two enemy factions, small Synty miniatures on each province, the castle at
the top. Camera fixed high (72 degrees down), the whole board on screen.

**Why it went.**

| Cause | Source |
|---|---|
| The game became one run of 9 battles with a build you carry. A 20-province land taken in any order does not fit a 25 to 35 minute run. | Decision 97 (1 Dec) gives no reason in words; this is my reading of decisions 97, 105 and plan step 9. |
| It was crowded: 20 name tags, 20 glowing rings, dashed links, a Domains column, all on the map at once. | The shot above. |
| Its colours said who owned a province, not what the land was: washes by Domain and faction, held land in red and orange with glowing red borders. Red must mean Lords only. | `HideColor`, the shot. |
| Under the tags the hide itself is dull: slate, grey-green and maroon at low strength over brown. | `MarchHide.jpg`. Fails "never grey". |

| Keep | How |
|---|---|
| The builder | `ConquestBuilder` gets one more variant (call it M, the march land) beside W. It already paints a board from a list of province positions, warps the borders and reads neighbours from the painted borders ("data = picture"). |
| The scene and table | `Conquest_Harrowmark_Wide.unity` is left as it is. Variant M builds its own scene with the same table, candles, daggers, lights and castle. |
| The hide look | Leather, burnt ink borders with gold dashes, miniatures standing on it. This is the "regular map" the owner asked for. |
| The miniatures | `Mini()` and the landmark kits (graves, gate and tower, seat, keep, camp). Synty prefabs with their own materials (decision 101). |
| The territory mesh | One draped mesh per province with a border band already exists (`Territories`). It becomes the gold border of your land and carries the field's colour. |
| The runtime | `ConquestMap`, `ProvinceAnchor` (id, neighbours, battle scene, kind, Lord name). The map is the live scene again, not the flat `MarchHide.jpg`, because looks change each run. |
| Attack a neighbour | You can only attack a territory that borders land you hold. Same rule, see section 2. |
| From the march | `MarchRun` (9 steps, Lords, rewards, save), the plate, RUNES (G), SKILLS AND STATS (Tab), the death and win panel, the lantern (decision 99). |

| Change | From | To |
|---|---|---|
| Shape | A square land, any order | A long neck of land, one direction |
| Order | Any bordering province | Only the next line toward the Keep |
| Colour | Domain and faction washes | The field you will fight on (section 3) |
| Your land | Red and orange wash, red borders | The field's own colour at full strength, a gold border. No red. |
| On the map | 20 tags, 20 rings, links, Domains column | No tags, no rings, no lines. Two or three plates, off the land. |
| View | Drag and wheel (`MapPan`), today 1.65 times zoomed in | Fixed. Nothing to drag. |

---

## 2. The land

### Layout (drawn with the Keep at the top; on screen it is turned, see section 4)

```
                      [ THE PALE KEEP ]                 line 9   castle, green beam, always lit
                  ____/               \____
                 |  WEST GATE  | EAST GATE  |           line 8   LORD   (the gates)
               __|_____________|____________|__
              |   7 west  |  7 mid   |  7 east  |       line 7
              |___________|__________|__________|
                 |   6 WEST    |   6 EAST   |           line 6   LORD   (the land narrows)
               __|_____________|____________|__
              |   5 west  |  5 mid   |  5 east  |       line 5
              |___________|__________|__________|
              |   4 west  |  4 mid   |  4 east  |       line 4
              |___________|__________|__________|
  mountains      |   3 WEST    |   3 EAST   |    sea    line 3   LORD   (the land narrows)
               __|_____________|____________|__
              |   2 west  |  2 mid   |  2 east  |       line 2
              |___________|__________|__________|
              |          1  (one wide land)     |       line 1   first battle
              |_________________________________|
                        [ GALLOWGATE ]                  your camp, yours from the start
```

Borders are warped like the old map's, never straight. The sketch only shows who touches whom.

| Line | Territories | What it is |
|---|---|---|
| Camp | Gallowgate | Yours. No battle. |
| 1 | 1 | The first battle. No choice, as today. |
| 2 | 3 | Battle |
| 3 | 2 | **Lord** |
| 4 | 3 | Battle |
| 5 | 3 | Battle |
| 6 | 2 | **Lord** |
| 7 | 3 | Battle |
| 8 | 2 | **Lord**: the two gates (Osric, Malachar; both are in the code today) |
| 9 | 1 | The Pale Keep |

- **20 territories and the camp**, the same count as the old map. A run is 9 battles, one per line.
- **Lords hold the narrows.** The land pinches to two territories at lines 3, 6 and 8 (plan step 9). You can
  see from the shape where the Lords are. Six Lords are needed and six exist.
- **Choices per step: 1, 3, 2, 3, 3, 2, 3, 2, 1.** Today: 1, 2, 2, 2, 2, 2, 2, 1, 1. This needs four more
  entries in `MarchRun.Route` (a third option on lines 2, 4, 5, 7) and the gate becomes a real choice.

### The rule: break the line

> You attack a territory that borders your land. When you win, the enemy gives up that whole line: all of it
> becomes your land. You never go back.

So at every step you choose among all 2 or 3 territories of the next line. This is how `MarchRun` works already
(either option leads to every option of the next step).

**Why not "only the territories touching the one I took"?** It cannot give a choice at every step. Between two
lines, borders cannot cross, so a line of 3 and a line of 3 share at most 5 borders: someone is left with one
way forward. On a land that narrows it is worse. (> [!note] Inference: my own counting, not from a source.)
With "break the line" your land stays one piece and every step is a real choice.

### What each territory shows

| State | Look |
|---|---|
| Your land, fought | Field colour at full strength, landmark, your standard on it, inside the gold border |
| Your land, given up without a fight | Field colour a little darker, landmark, no standard. Pointing at it names it and what it would have paid. |
| The next line (your choices) | Brightest. Colour and landmark have just come up. A numbered socket (1, 2, 3). Lord: a red standard. |
| Beyond (not scouted) | Bare warm leather with its inked borders. No colour, no landmark, thin mist. **Not black.** |
| Lord lines not yet reached | Bare leather, but the red standards already stand there |
| The Pale Keep | Always lit: the castle and the green beam |

- **The lantern (decision 99) becomes scouting.** Colour is what you know. The land is a full map from minute 1
  (every border is drawn), but a line only gets its colours when it is next.
- **The road that is not a road:** the gold border of your land. It crosses the land from mountains to sea and
  climbs one line per battle. No road, no dotted lines (decision 100 is not needed: the choices touch your
  border), no arrows.

---

## 3. A territory looks like its field

The run is shuffled (plan step 9), so no territory has a fixed look. **The shuffle deals a field to each
territory; the map then dresses the territory from this table.** Name, colour, landmark and light all follow
the field, never the position.

| Field | Hide colour (guide; sample the field's real ground) | Landmark kit | Light | Names it may carry (as in `MarchRun` today) |
|---|---|---|---|---|
| Cold Harrow | Moss green `#2E5E2E`, wet earth | Graves kit (exists): `SM_Bld_Gates_Cemetary_01`, tomb stones, dead trees | Wight green | Cold Harrow, Mirewake, Graven Hollow, Marrowgate |
| Keep Terrace | Deep blue stone `#24406A`, jade moss. Blue, not grey. | Gate and tower kit (exists): Dark Fortress walls, `SM_Bld_Battlements_01`, banners | Torch gold | Keep Terrace, Rimewatch, The Pale Causeway |
| Gallows Heath | Rust gold `#A0663E`, heather | New small kit: `SM_Prop_Gallows_01`, `SM_Prop_Gibbet_01`, `SM_Env_Tree_Dead_Windswept_01` | Amber | Gallows Heath, Brandholt, Blackfen, Hollowfane |
| Scorchmoor | Burnt umber `#3A1E14`, thin orange lava lines | New small kit: `SM_Env_Hell_Bone_Hand_L_01`, `_R_01`, `SM_Env_Lava_Line_01` | Ember | Scorchmoor, Ironmaw |
| The Cinder Seat | Basalt with an orange slag ring | Seat kit (exists), `SM_Env_Dwarf_Lava_Wheel_01` | Ember, gold pools | The Cinder Seat |
| The Pale Keep | Plum `#332F58` | The castle (exists), `WorldKit.Wightlight` | Wight green beam | The Pale Keep |

How it is done:
- The board is baked once: leather, borders, sea, mountains. No colour.
- Each territory has its draped mesh. At the start of a run the map gives it the field's ground material, places
  the field's kit (six small prefabs saved by the builder) and one light. Both stay hidden until scouted.
- Shuffle rules to add for the map's sake: no two territories in one line share a field; demon fields
  (Scorchmoor, Cinder Seat) go on the sea side when the other rules allow, so the land reads "the dead inland,
  fire by the sea", like the old map's two halves.
- Still open from the concepts doc: Rimewatch and Blackfen are names that promise snow and fen but load a stone
  terrace and a moor. The map will show the truth (blue stone, gold moor).

---

## 4. Camera

| | Today | New |
|---|---|---|
| View | About two steps on screen, drag and wheel to see the rest | The whole land, camp to Keep, always |
| Camera | UI picture, rests at 1.65 times the far zoom | The old conquest camera (40 degree lens, 72 degrees down), fixed |
| Input | Drag, wheel, MY POSITION | None. Those go. |
| A territory on screen | A 440 x 432 card each | About 185 x 160 px of land |
| Panels on the map | Two cards, header, pips, YOUR BUILD, buttons | None on the land |

- **The land lies across the screen from bottom left to top right.** The camp is at about (250, 950), the Keep at
  about (1650, 150). That gives each line about 180 px, so territories stay as chunky as the old provinces
  (a straight bottom-to-top land would squeeze nine lines into strips 90 px tall).
- The land covers a little over half the screen. Top left is mountains, bottom right is sea (inked dark teal,
  as the old lakes): both are empty on purpose, and the words live there.
- Top left: "Line 6 of 9" and the two buttons. Bottom right: the plates. Nothing else.

---

## 5. What you see before you pick

One plate per choice, 300 x 150, textured (`GMMenuStyle.Panel`, Synty frame), in a row on the sea at the
bottom right, in the same order as the territories (inland to sea). Each plate and its territory carry the
same number in a Synty ring socket. Pointing at either lifts both. Click either, or press 1, 2 or 3.

```
1  HOLLOWFANE                          2  THE CINDER SEAT
Enemy        The dead                  Enemy        Demons
Lord         Hrimgar the Pale Warden   Lord         Sanguis the Tithe-Taker
If you win   a Greater Frost rune      If you win   a Greater Blood rune
                                       Twist        No shrine
```

| Line | When | Note |
|---|---|---|
| Place | Always | The plate's left edge is a strip of the field's ground colour, so plate and territory match at a glance |
| Enemy | Always | Plain words; use the faction name the game prints today |
| Lord | Lord lines | The plate gets red trim |
| If you win | Always | Domain points or a rune, as `MarchRun` pays today |
| Twist | Only when the fork has one (plan step 9) | One plain line and one `Icons_Map` icon |

Pointing also shows one line under the plate: "Frost goes from 2 to 5".

---

## 6. Games to look up

| Game | Search for | What matches | What does not |
|---|---|---|---|
| **The Lord of the Rings: The Battle for Middle-earth** (2004) | "BFME 1 campaign map" | A land of bordered provinces. After each battle the bordering provinces light up and you choose where to fight next. Each province shows the bonus it gives. The campaign ends at a fixed last battle. This is the closest match to "a conquest map that is going somewhere". | Bright painted map, over 30 provinces, armies walk on it. I did not check how strictly it pushes you forward. |
| **Warhammer 40,000: Dawn of War: Dark Crusade** (2006) | "Dark Crusade campaign map Kronus" | 25 bordered provinces, attack a neighbour, each province is one battlefield and shows its reward, faction strongholds are the big fights (our Lords). | You take them in any order. It is our old conquest map, not the journey. |

Checked and not used: Darkest Dungeon 2, Across the Obelisk and King Arthur: Knight's Tale are dots joined by
roads, not territories. Total War and Age of Wonders have the territories but no direction. Banner Saga is a
caravan on a painted map with no choice of land.

Sources (checked 2026-12-04):
[BFME, Wikipedia](https://wikipedia.com/wiki/Battle_for_Middle-earth),
[BFME, GameSpot walkthrough](https://gamespot.com/articles/the-lord-of-the-rings-the-battle-for-middle-earth-walkthrough/1100-6115835/),
[Dark Crusade, Wikipedia](https://en.wikipedia.org/wiki/Warhammer_40,000:_Dawn_of_War_%E2%80%93_Dark_Crusade),
[Dark Crusade map image](https://dow.fandom.com/wiki/File:Dc_metamap.jpg).

---

## 7. Art, size, risks

**Owned art only. Nothing to draw or buy.**

| Need | From |
|---|---|
| Hide, borders, sea, table, candles, daggers | `ConquestBuilder` as it is |
| Landmark kits | `PolygonDarkFantasy`, `PolygonDarkFortress`, `PolygonDungeonRealms`, `PNB_Swamp_Marshland` (table in section 3). Four of six kits exist. |
| Mountains | `PolygonDarkFortress/Prefabs/Environment/SM_Env_MountainRange_01` |
| Mist on unscouted land | `PolygonParticleFX/Prefabs/FX_Fog_Small_01` |
| Standards | `PolygonDarkFortress/Prefabs/Props/SM_Prop_Flag_01` (yours), `PolygonDungeonRealms/Prefabs/Props/SM_Prop_Banner_*` (Lords, red) |
| Plates, sockets, icons | `InterfaceDarkFantasyMenus` frames and rings, `InterfaceDarkFantasyHUD/Sprites/Icons_Map` |

**Build size: medium**, in three parts.

| Part | Work | Size |
|---|---|---|
| 1. The still | Variant M in the builder: 21 positions, pinches, sea and mountains, field colours painted in by hand for one moment (section 8) | Small |
| 2. The map | Field dressing at run start, two new kits, scouting states, the gold border, fixed camera, plate dock. `GMMarchMap`'s pan, zoom, cards and header go. | Medium |
| 3. The rules | Four more route entries, the gate as a choice, the two shuffle rules, save check | Small |

**Risks.**

| Risk | Answer |
|---|---|
| Random fields side by side look like a quilt | One leather shows through every wash; the "fire by the sea" rule; judge it on the still |
| Bare leather ahead reads brown and dull | Warm umber with gold ink, never grey; if it is dull, let a faint field colour show ahead (question 2) |
| Plates sit away from their territories | Number sockets, the colour strip, pointing lifts both. If the owner wants plates on the land, two fit, three do not. |
| "Break the line" is a new idea to explain | One line on the first map screen: "Win, and the whole line is yours." |
| Miniatures look like toys | They did not on the old hide; same scale, same light |
| Three options from five fields repeat more | Real fix is more arenas (Blackfen, Rimewatch scenes exist as old road scenes) |
| 1280 x 720 | A territory is about 123 x 107 px. Plates carry the words; test one shot. |

---

## 8. Mockup: line 6, a Lord fork, 1920 x 1080

Build variant M of the conquest scene, set this state by hand, render one still from the fixed camera.
Positions within 40 px are fine.

**The moment.** Fought so far: Cold Harrow, Keep Terrace, Mirewake (Lord Ysolde), Scorchmoor, Rimewatch.
Choices: 1 Hollowfane (Gallows Heath field, Hrimgar), 2 The Cinder Seat (Sanguis).

| Line | Inland | Middle | Sea side |
|---|---|---|---|
| 1 | | Cold Harrow field, **fought** | |
| 2 | Gallows Heath field | Keep Terrace field, **fought** | Scorchmoor field |
| 3 | Cold Harrow field, **fought** | | Gallows Heath field |
| 4 | Gallows Heath field | Cold Harrow field | Scorchmoor field, **fought** |
| 5 | Cold Harrow field | Keep Terrace field, **fought** | Gallows Heath field |
| 6 | **Choice 1**: Gallows Heath field | | **Choice 2**: Cinder Seat field |
| 7 | bare | bare | bare |
| 8 | bare, red standard | | bare, red standard |
| 9 | | The Pale Keep | |

**The picture.**
- A dark war table. On it the leather hide, filling the frame. A neck of land runs from the bottom left corner
  to the top right, about 560 px across where it is three wide and 380 px at the three narrows. Above and left
  of it: dark violet-blue mountains. Below and right: dark teal inked sea. Candle glow at the table corners.
- Camp at (250, 950): four small tents, a fire, a dark flag.
- Lines 1 to 5: twelve territories in full colour (moss green, deep blue, rust gold, burnt umber with orange
  lines), each with its small landmark and one small light. Five of them carry a dark standard. One gold
  border runs round all twelve; its top edge, across the land near (1105, 460), is the brightest thing on
  the map after the two choices.
- Line 6, around (1136, 335) and (1230, 499): two territories brighter than the rest. Inland: gold moor, gallows
  tree, amber light, a red standard, socket "1". Sea side: basalt with an orange ring and a wheel, ember light,
  a red standard, socket "2".
- Lines 7 and 8: bare warm leather, inked borders, thin mist. Two red standards on line 8.
- Keep at (1650, 150): the castle, about 200 px tall, cold stone, the green beam to the top edge.
- Top left (40, 40): "Line 6 of 9", small. Under it RUNES (G) and SKILLS AND STATS (Tab).
- Bottom right: two plates, 300 x 150, at (1260, 890) and (1580, 890), red trim, words as in section 5.
- Nothing else. No tags on the land, no rings, no lines, no arrows. Red only on the four standards, the two
  plate trims and the Keep's mark.

**Beside it:** today's march map at the same step, for the owner to compare.

---

## 9. How it plays

- **Minute 1.** The whole Harrowmark on the table: bare leather cut by inked borders, sea on one side, mountains
  on the other. Bottom left, your camp. Next to it one wide green graveyard has its colour. Far up at the top
  right the Keep and its beam; three pairs of red standards mark the narrows between you and it. One plate.
  You know the distance, the shape and where the Lords are before the first battle.
- **Line 2.** A gold border now closes the first land. Three territories ahead take colour: a moor, a blue
  terrace, a burnt field. Three plates. Pick one.
- **End of run.** Eight lines of coloured land lie behind a gold border that has climbed the whole neck; your
  standards show the way you took, the lands you passed are there to see. One bare step is left: the Keep.
  On a win the beam goes out and the border closes round the castle. On a death the red skull token stays on
  the territory where you fell.

---

## 10. Questions for the owner

1. **Break the line** (win one territory, the whole line is yours; always 2 or 3 choices; my pick) or only the
   territories touching the one you took (truer to the old map, but some steps would have one way forward)?
2. **Land ahead:** bare leather until it is next (my pick, the lantern) or a faint colour so you can plan?
3. **Three choices** on lines 2, 4, 5, 7 (my pick; four new route entries) or two everywhere as today (a
   thinner land, 16 territories)?
4. **Diagonal land** (my pick: chunky territories, room for the plates) or straight up the screen (thin strips)?

---

## Owner direction (2026-12-04, after mockup round 2)

- Round 2 (one painted map, the 12 battlefield biomes blended into regions) is the direction he liked better. Territories must blend into each other and read as one complete map, matched to our biomes and battle maps.
- **Each field belongs to one faction.** "Same field, other faction" is not variety.
- **The map's regions follow the Domains:**
  - **Frost:** a frozen-ish region with the undead.
  - **Hex:** demons.
  - **Bone:** the graveyard (today's Cold Harrow look).
  - **Blood:** demons (owner, 4 Dec).
  - **Iron removed (later the same day):** the keep lands (Keep Terrace, Rimewatch, Pale Causeway) fold into Frost. The undead hold Frost and Bone, the demons Hex and Blood. No Ash for Early Access. See iron_domain_removal.md.
- Today's route disagrees with this. The demon nodes are Blood (Scorchmoor, The Cinder Seat) and Bone (Ironmaw); Hex nodes are undead fields (Mirewake, Blackfen, Marrowgate). The Domain per region needs re-dealing when the map is built.
- Asset note: we own no snow ground or ice models, only snow particles; Rimewatch's snow is our own painted ground. A Frost region needs a plan for that.
- Open: is a full game of 9-step runs enough content? Research on comparable Early Access launches is running (dev wiki page "Horde Roguelite Content Benchmarks").
