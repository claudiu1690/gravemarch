# The march road: design (Fable, 2026-12-01)

**Design only. Replaces §1 and the node layout of `march_map_design.md`; its cards, timing, death panel, sprites,
colours and fonts stay.** Mockup: `docs/mockups/march_road.html` (step 4 fork; drag and wheel work; the hide is a
flat stand-in). Names for steps 4–8 are examples. Nothing is rendered in Unity yet.

## 1. The road: 9 steps, one trunk
| Step | Kind | Choice | Example names |
|---|---|---|---|
| 1 | Battle | fixed | Cold Harrow |
| 2 | Battle | 1 of 2 | Keep Terrace / Gallows Heath |
| 3 | **Lord** | 1 of 2 | Ysolde / Brand |
| 4 | Battle | 1 of 2 | Blackfen / Cinderwick |
| 5 | Battle | 1 of 2 | Sallow Ford / Ashmere |
| 6 | **Lord** | 1 of 2 | two Lords from the route table |
| 7 | Battle | 1 of 2 | Hangman's Rise / Wight Gate |
| 8 | **Lord** | fixed | the Regent's last Lord |
| 9 | **Pale Keep** | fixed | The Pale Keep |

- **A fork is a lens.** At a 1-of-2 step the road opens into two nodes and closes at a join point halfway to the
  next step; either option leads to both options of the next step. The lens is drawn in every state (ahead, open,
  taken), so the road reads the same from start to finish.
- **Hide anchors** (u, v; 0,0 = south-west corner): (.44,.06) (.41,.17) (.38,.28) (.34,.39) (.36,.50) (.40,.61)
  (.44,.72) (.47,.83) (.48,.94). The road keeps to the river's west bank. Lens nodes sit ±.036 u from the anchor.
  Codex may nudge a node by .02 to clear a border line.
- **Consistency rule:** a node's hide position never changes. No screen-space positions; no shifting the road for
  a single card (today's `keepView` offset goes).

## 2. The view: the 3D war-hide, closer, panned
The hide, not a new parchment strip: it is owned, built, lit and coloured; a strip would be new flat art.
- **Zoom 1.0** = today's framing (hide about 1650 px wide): the whole road fits between the cards. **Zoom 2.0**
  (default): steps about 205 px apart, four or five in view.
- Nodes, roads and labels are screen sprites projected from their hide point every frame.
- Hide tint up from .6 to **.8**; the oak wash down from 38% to 20%. No grey.
- **On open:** the camera starts on the node just taken and eases 0.5 s until the open step sits at (960, 560).
  Input is live from the first frame; a drag or a pick cancels the ease.
- **Drag:** left mouse on the hide, 1:1 (the point under the cursor stays under it), starts after 6 px, no
  inertia. The screen centre is clamped to the road's bounds plus 120 px, so the road cannot leave the screen.
- **Wheel:** zoom 1.0–2.0, .2 a notch, toward the cursor, 0.12 s ease. **Space** or the button
  **MY POSITION (SPACE)** (780, 994, 360 × 64) recentres. Keys 1 / 2 pick from any view.
- **Progress**, in the heading plate (560, 22, 800 × 150): title; 9 pips (`Sigil_Diamond_Medium_01`, 36 px, 64
  apart): gold = taken, parchment with glow = choosing now, 35% = ahead, red = Lord, the last 48 px red; then
  "Step 4 of 9 · 2 battles to the next Lord". Clicking a pip pans there.

## 3. Nodes along the whole road
| State | Size | Look | Label |
|---|---|---|---|
| Taken | 92 | gold socket, gold flag | name, gold |
| Current | 92 | taken + gold glow 200 | name + "You stand here" |
| Not chosen | 48 | bare recess, 35% | none |
| Fork option | 108 | iron socket, swords, pale glow; gold when pointed at | name + reward |
| Lord option | 104 | spiked ring, red helm, red glow | Lord's name + reward |
| Ahead, battle | 64 | dark recess, dim swords | none |
| Ahead, Lord | 72 | dark ring, dim red helm | "A Lord waits here" |
| Pale Keep | 136 | largest ring, castle, red, always lit | "THE PALE KEEP" |

Roads: taken, solid gold 6 px on a 12 px dark underlay, 14 px gold glow at 25%; the two open roads, pale dashes
16 / 11; ahead, 4 px dots at 45%; not chosen, dots at 18%. No arrowheads. Nodes scale from 60% at zoom 1.0 to
100% at 2.0; below zoom 1.4 only the current node, the open options and the Keep keep labels.

## 4. The fork cards
Fixed to the screen at 40, 160 and 1420, 160 (460 × 684); they never move with the map. The bronze line runs from
the card's inner edge to its node and follows it; it hides when the node leaves the road window (x 520–1400,
y 180–1060). A fixed step (8, 9) shows one card in the right slot, so the road stays in view.

## 5. Both sizes
The canvas scales as one piece: sizes above are at 1920 × 1080 and × .667 at 1280 × 720 (option node 72, card
307 × 456, caption 16 px real: the floor). Drag stays 1:1 in real pixels; zoom limits are the same.

**First:** editor renders of step 4 at zoom 2.0 and 1.0 beside the mockup, then a drag test in the player build.
