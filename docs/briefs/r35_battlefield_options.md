# Round 35: battlefield options (Fable, 2026-11-25): for the owner's pick

_Design only. Every size and count is a **start value to tune**. Costs are my estimates, not measured. Hold rules are not
touched (step 6). "Battle" below means one fight on one battlefield; "campaign" means the conquest map._

## Where we stand (read from the code, not from a play)

- 18 provinces are fought for, plus Gallowgate (home) and the Pale Keep (boss).
- `Campaign.cs` sets **9 Holds, 6 Marches, 3 Arenas** today, not "every province a Hold" as the round brief says.
  **Lead: please confirm in the build which is true**; the tables below assume the code.
- 8 battle scenes exist: Cold Harrow, Gallows Heath, Vesper Abbey (the circle), the Blackfen, Cinderwick and Rimewatch
  roads, Keep Terrace (Arena), the Pale Keep (boss).

**What is wrong today**
1. **The Cinder Host has almost no ground of its own.** 9 of the 18 provinces are demon land, and only the Cinderwick
   street looks like it. Brandholt (a demon Lord) is fought in the Pale Court's graveyard under the green Wight Gate; the
   Cinder Seat's Arena is the Pale Court's terrace.
2. **Names don't match places.** Redwater Ford, every player's first March and usually their second battle, is a snow
   pass. Blackfen is fought on a moor while Mirewake gets the Blackfen road.
3. Cinderwick and Scorchmoor are neighbours and share one scene.

**In every option: Redwater Ford gets built this round.** It fixes the most-seen mismatch in the game.

---

## The new battlefields

### 1. Redwater Ford (March road; in all three options)
- **One line:** you wade a wide red river at night, under the broken spans of the old bridge, to the Host's camp on
  the far bank.
- **What the player sees:** our landing fires behind; the road drops to the water; a river about 70 m wide, ankle-deep
  on the ford, wine-dark and lit from below by blood crystals on both banks; the old bridge beside the ford, three spans
  standing and two fallen; a gravel bar in mid-river with a wrecked wagon; on the far bank a stake line, tents, a
  catapult and the Host's fires.
- **Size:** a 230 m road on the March skeleton that the other four roads use (11 m road, walkable shelf each side, two
  pockets, a last stand at the end), so March pacing holds without new rules. The two pockets are bigger than today's
  (start: the gravel bar radius 16 m, the far bank 15 m; today's are 10 to 13 m). The demons come up out of the shallows
  on both sides.
- **Landmarks:** the Drowned Bridge (seen from the first step, the picture people will remember); the gravel bar; the
  stake line; the camp's fire column over the site.
- **Owned kit:** Dark Fortress `SM_Bld_Bridge_L_01`, `_Broken_01`, pillars and railings; Dungeon Realms
  `SM_Bld_Ruin_Bridge_*`, `SM_Env_Crystals_Cluster_Large_*`, `SM_Prop_Crystal_*`, `SM_Bld_Camp_Tent_*`; Dark Fantasy
  `SM_Prop_Pyre_Stake_*`, `SM_Veh_Wagon_01`, `SM_Env_Cliff_Basalt_*`; Dark Fortress `SM_Veh_Catapult_01`; the water
  plane and reeds the fen already uses.
- **Colour:** deep wine water, ember-orange Host fires, indigo sky, our orange behind. **Check:** the red marks on
  elites and captains must still read over red water. If they don't, the water goes darker and the site's light moves
  from crimson to ember-rose. One still settles it.

### 2. The Cinder Seat (Arena; option A)
- **One line:** the Host's forge-court, an open yard ringed by running slag, with the Tyrant's seat above it.
- **What the player sees:** a black stone court under an indigo sky, bright orange channels of molten slag running
  round its edge and under four short bridges (the four ways the waves come in), smelters and a great wheel turning
  beyond the edge, a dark throne on the north side. Nothing taller than a knee inside the court, so the camera never
  hides the fight.
- **Size:** 60 m across (Keep Terrace is 45 m): room to run, never a pit. Open on all sides, no walls.
- **Landmarks:** the slag ring, the wheel, the throne, four fire-lit bridges.
- **Owned kit:** Dungeon Realms `SM_Env_Lava_Plane_01`, `SM_Env_Lava_Flow_01`, `SM_Env_Dwarf_Lava_Duct_*`,
  `SM_Env_Dwarf_Lava_Wheel_01`, `SM_Env_Dwarf_Forge_Smelter_*`, `SM_Prop_Hell_Fountain_01`, `FX_Lava_Bubbles_01`,
  `FX_Lava_Steam_*`, `FX_Hell_Brazier_Fire_01`; Dark Fortress `SM_Prop_Throne_01`, `SM_Veh_Fire_Siphon_01`.
- **Rules:** none new. It reads the same markers as Keep Terrace (four entries, graves become fire scars), so the
  Arena code runs as it is.

### 3. The Ironmaw Cut (March road; option C)
- **One line:** a March down the floor of an open mine, between rock walls hung with cranes and scaffolds, to the
  smelter at its end.
- **What the player sees:** a canyon road with mine rails and tipped carts, gold ore glinting in the walls, lanterns on
  scaffolds, demons dropping in from side galleries, and the smelter's glow at the far end.
- **Size:** a 225 m road on the same March skeleton; pockets at the crane yard and the cart turntable.
- **Owned kit:** Dungeon Realms `SM_Env_Rock_Cliff_*`, `SM_Prop_Dwarf_Crane_01`, `SM_Prop_Dwarf_Cart_*`,
  `SM_Env_Dwarf_Forge_*`; Dwarf Dungeon map `SM_Env_Mine_Track_*`, `SM_Env_Gold_Ore_Small_*`; Dark Fortress
  `SM_Prop_Scaffolding_*`.
- **Risk of its own:** canyon walls close to the road are what the camera hates. They must stand back and stay low near
  the road, which costs some of the canyon feeling.

---

## Option A: the Host gets its own ground  **(my pick)**

**Idea:** two new demon battlefields, so each faction fights on land that looks like its own. Same mix as today.
**Built this round:** Redwater Ford (March) and The Cinder Seat (Arena).
**Mix:** 9 Hold, 6 March, 3 Arena (unchanged). No neighbours share a scene.

| Region | Province | Today | Option A |
|---|---|---|---|
| Pale, near | Cold Harrow | Hold, Cold Harrow | same (the fixed first battle) |
| | Blackfen | Hold, Gallows Heath | **March, Blackfen road** (its own place) |
| | Mirewake | March, Blackfen road | **Hold, Cold Harrow** (its marsh side) |
| | Graven Hollow (Lord) | Hold, Vesper Abbey | same |
| Pale, far | Rimewatch | Arena, Keep Terrace | same |
| | Hollowfane (Lord) | Hold, Gallows Heath | same |
| | Hoarfell | March, Rimewatch road | same |
| | Marrowgate (Lord) | March, Blackfen road | same |
| | The Pale Causeway | Arena, Keep Terrace | same |
| Cinder, near | Redwater Ford | March, Rimewatch road | **March, Redwater Ford (new)** |
| | Cinderwick | Hold, Cinderwick street | **March, Cinderwick street** |
| | Emberford | Hold, Blackfen road | **Hold, Cinderwick street** |
| | Brandholt (Lord) | Hold, Cold Harrow | **Hold, Gallows Heath** |
| Cinder, far | Scorchmoor | March, Cinderwick street | **Hold, Gallows Heath** (a moor at last) |
| | Vesper Abbey | Hold, Vesper Abbey | same |
| | Ironmaw | Hold, Gallows Heath | **Hold, Vesper Abbey** |
| | The Sanguine Stair (Lord) | March, Cinderwick street | **March, Redwater Ford (new)** |
| | The Cinder Seat | Arena, Keep Terrace | **Arena, The Cinder Seat (new)** |
| | The Pale Keep (boss) | The Pale Keep | same |

After it: no demon battle under the Wight Gate or in the snow, no Pale Court battle in the fire. The heath and the abbey
are the two shared, neutral fields. From Gallowgate the first three battles can show three different places.

- **Cost:** this round. The Ford is the smaller job (a fifth road on a builder that already makes four). The Seat is the
  larger; if the Ford's first stills need a second pass, the Seat slips to round 36 and the Cinder Seat stays on Keep
  Terrace until then.
- **Risk:** medium. Red water against red enemy marks (one still decides); molten slag is the brightest thing we have
  put on screen, so bloom must be held down or the court washes out; a 60 m Arena with the same waves may feel thinner
  than the 45 m terrace (wave size is a tunable, not a redesign).
- **Why this one:** it fixes what a new player sees in the first hour, gives the trailer two new pictures (red river,
  slag court), and adds no new rules.

## Option B: one new field and twenty looks (cheapest)

**Idea:** build only Redwater Ford; make the other 17 battles look like their own province by swapping a **look
profile** (sky, the three lights, fog, fire colour, banner cloth) on the layouts we have. Brandholt keeps Cold Harrow's
layout, but with ember fire in the gate, crimson cloth and a copper moon.
**Built this round:** Redwater Ford, plus a look profile per faction and Domain.
**Mix:** 9 / 6 / 3 (unchanged).

| Province | Option B |
|---|---|
| Redwater Ford | March, Redwater Ford (new) |
| Scorchmoor | March, Redwater Ford (new): ends the clash with Cinderwick |
| The other 16 | as today, each with its faction's and Domain's look |

- **Cost:** this round, the lightest of the three. The profiles are not wasted either way: Storm and Eclipse need
  swappable looks in step 6 (`r34_tier_design.md`).
- **Risk:** low to build, high to land. A recoloured Cold Harrow is still Cold Harrow's layout; players and you will
  know it. The Wight Gate is green fire by design and reads wrong in ember.

## Option C: more roads, fewer Holds

**Idea:** Holds are the unsettled mode until the Hold talk in step 6, so lean on Marches meanwhile. Two new demon roads.
**Built this round:** Redwater Ford and The Ironmaw Cut (both March).
**Mix:** 5 Hold, 10 March, 3 Arena.

| Province | Option C (where it differs from option A) |
|---|---|
| Hollowfane (Lord) | March, Rimewatch road |
| Emberford | March, The Ironmaw Cut (new) |
| Ironmaw | March, The Ironmaw Cut (new) |
| Scorchmoor | March, Redwater Ford (new) |
| The Sanguine Stair (Lord) | March, Cinderwick street |
| The Cinder Seat | Arena, Keep Terrace (as today) |
| Holds left | Cold Harrow, Mirewake, Graven Hollow, Brandholt, Vesper Abbey |

- **Cost:** this round for both roads (two variants of one builder: the cheapest pair to build).
- **Risk:** medium to high. All six roads share one skeleton (same length, two pockets, a last stand), so ten Marches
  may feel like one battle in six coats. It also decides the Hold question by avoiding it, before the talk you asked
  for. The Cinder Seat stays on the Pale Court's terrace.

---

## My pick: A

A now; B's look profiles come anyway with the tiers in step 6; C's road can follow later if Marches prove to be the
mode you like best. If you want less risk this round: **A with the Ford first**, the Seat only once the Ford's stills
pass.

**For whoever builds it**
- Each new field keeps its sky, lights, fog and weather in one swappable block, so a tier is a profile change.
- Lit ground must still read pale gold on both new fields (slag glare and red water are the two hardest backdrops).
- Camera rule as on Keep Terrace: nothing tall inside the fight area; tall pieces stand back from the edge.
- Stills from the player build before the owner sees it, at the low and the high camera.

## Open for the owner
1. A, B or C?
2. If A: both fields this round, or the Ford first?
3. Blackfen becomes a March in A and C, so the first three battles can be one Hold and two Marches (today: two Holds
   and a March). Fine?
