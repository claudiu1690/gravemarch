# Round 37: a new battlefield in place of Redwater Ford (Fable, 2026-11-26)

_For the owner's pick, from text alone. Design only: nothing is built and I rendered nothing. Sizes are start values.
Part names are real ones from `Assets/Synty`; I did not measure the pieces. "Battle" means one fight; "campaign" means
the conquest map._

## What we are replacing

- Redwater Ford is used by **two provinces**, both Cinder Host (the demons), both Blood, both a **March** (you fight
  your way up a road to the Host's captain):
  - **Redwater Ford**: next to Cold Harrow, a vault province. Usually the player's second or third battle.
  - **The Sanguine Stair**: far up the map, a Lord's province.
- The Ford scene stays in the project, unused. Nothing is deleted.

## Why the Ford failed, and what every option below does instead

1. **The whole floor was water.** From the high camera you look straight down at the floor, so the hardest thing to
   draw filled the screen. **Now: no water anywhere. Solid ground, painted like Cold Harrow's: slabs, cobbles, mud, ash.**
2. **The landmark stood off-screen.** The bridge ran beside the road, outside what the high camera shows.
   **Now: the landmark crosses the road. You walk through it.**
3. **The decoration was loose scatter:** rocks, reeds, wrecks. **Now: big built things in rows** (walls, engines,
   tents, stakes, pillars), the kind of dressing you said was "ok" on the Cinder Seat.

**The same in all three:** the March rules and road size do not change (230 m road, 11 m wide, two wider pockets, a last
stand at the end). Nothing tall stands close to the road, so the camera never hides the fight. Red only on elites,
captains and Lords. Lit ground is pale gold. Never grey.

---

## Option A: Redwater Gate (the breach)  — **my pick**

**One line:** you march up the old paved road, through the Host's siege camp, and in through the gate they smashed, to
the yard of our lost border fort.

**The story of the road (south to north):**
1. **Our lines (first 40 m).** Our crimson standards and orange fires behind you. A paved road of worn slabs. Rows of
   sharpened stakes on both sides, all pointing the way you walk.
2. **The siege camp (40 to 110 m).** The Host's tents in rows. Then the first wide pocket, **the engine yard**: a
   catapult, a ballista, a cannon with its stacked shot, scaffolds, a crane. Demons come out from between the tents.
3. **The breach (110 to 170 m).** The fort's wall crosses your road from edge to edge. The gate is gone: a gap 24 m
   wide, wall rubble fanned out low on both sides, the two gate towers still standing left and right. **The drawbridge
   lies flat and you walk over its planks**, across a dry ditch full of spikes. Second pocket: the gate court just inside.
4. **The yard (last 60 m).** Flagstones, burning stores, the Host's banner on the keep steps. Their captain makes his
   stand there.

**From the high camera:** pale slabs under your feet with gold pools of light at each brazier. Stake rows give the
ground a strong diagonal rhythm. Tent corners, wheels and engine frames stand at the edges of the screen. At the breach
the picture changes completely: plank boards underfoot, broken wall ends pushing in from both sides, rubble, the spiked
ditch. You always know where on the road you are.

**From the close camera:** from the first step the fort's wall is a dark violet line across the whole skyline, ember
light in its windows, and the breach glows in the middle of it: your goal, straight ahead. The engines stand black
against the sky on the way.

**Landmark:** the broken gate with the fallen drawbridge. Seen from the start, walked through at the two-thirds mark.

**Ground:** road slabs (as on Cold Harrow's causeway), trampled mud with wheel ruts and straw on the sides, ash and
scorch near the wall, flagstones in the yard. Four clear ground types along one road.

**Light colours:** lavender moon, indigo sky. Our fires orange behind us. The Host's fires a deeper ember with a rose
edge. Fort windows ember. Far fog deep teal. No red light anywhere; the Host's cloth is charred black with an ember mark.

**How it plays:** a walk that keeps changing: open road, crowded camp, a tight moment in the breach (still 24 m wide),
then an open yard for the last stand. Ambushes come from tents, from the ditch and over the rubble.

**Owned parts:** Dark Fortress `SM_Bld_Wall_L_Damaged_01` to `_08`, `SM_Bld_Wall_L_Rubble_01`, `SM_Bld_Wall_L_Gate_01`,
`SM_Bld_Corner_Tower_01` to `_03`, `SM_Bld_Battlements_Damaged_01` to `_03`, `SM_Bld_Drawbridge_01`,
`SM_Bld_Drawbridge_Chains_01`, `SM_Veh_Catapult_01`, `SM_Veh_Cannon_01`, `SM_Veh_Arrow_Launcher_01`,
`SM_Prop_Ballista_01`, `SM_Prop_Cannonball_01`, `SM_Prop_Boiling_Oil_01`, `SM_Prop_Scaffolding_01` to `_08`,
`SM_Prop_Crane_01`, `SM_Prop_Tent_01` to `_03`, `SM_Prop_Barricade_01/02`, `SM_Prop_Corpse_Spike_01` to `_03`,
`SM_Prop_Head_Spike_01/02`, `SM_Prop_Banner_01` to `_05`, `SM_Env_Rubble_Pile_01` to `_03`, `SM_Env_Rubble_Brick_01` to
`_04`, `SM_Env_Thorns_01` to `_07`; Dark Fantasy `SM_Prop_Pyre_Stake_01/02`, `SM_Prop_Barricade_01` to `_04`,
`SM_Prop_Flag_Dark_01` to `_03` (ours); Dungeon Realms `SM_Bld_Camp_Tent_01` to `_06`, `SM_Prop_Hell_Brazier_01/02`.

**Risks:**
- A wall across the road is what the camera dislikes. Rule: the gap has no arch over it, and the towers stand at least
  14 m from the middle of the road.
- It must not look like Cinderwick's burning street. It won't if it stays military: open ground, stone and timber, no
  house fronts.
- The Sanguine Stair would use the same field under a name that does not fit it (as the Ford did).

**Cost:** the smallest of the three. One road on the March builder we already have, no new technique, no special
shader. The Ford's five passes went on water; this has none.

**Name:** the province would be called **Redwater Gate** (suggestion; one line of text on the map).

---

## Option B: The Sanguine Stair (the chained gate)

**One line:** you march up the demons' own processional way, between giant bone hands and chained obelisks, to the
great ring they came into the world through.

**The story of the road:**
1. **The foot (first 40 m).** Our fires behind. The slabs turn from warm brown stone to black basalt with thin
   ember-lit cracks.
2. **The way of hands (40 to 110 m).** Two skeletal hands, each taller than a house, rise from the ground left and
   right of the road, fingers curled toward it. First pocket between them: a ritual circle cut in the floor.
3. **The obelisks (110 to 170 m).** Black obelisks in pairs, chained to each other across the sky, rocks hanging on the
   chains. A giant skull half-buried in the hillside. Second pocket: a ring of spikes and braziers.
4. **The ring (last 60 m).** A round paved court under the great chained ring. The captain stands in front of it.

**From the high camera:** black paving with fine glowing cracks, a kerb of iron spikes down both sides, fence and
braziers in a strict rhythm, huge finger bones reaching into the edge of the screen, chain anchors bolted to the floor.
Much darker ground than A, with brighter small lights.

**From the close camera:** the ring stands against the sky at the end of the road from the first step. Hands, obelisks
and chains layer in front of it. This is the most "end of the world" picture of the three.

**Landmark:** the chained ring; the two hands on the way.

**Ground:** black basalt slabs, ember cracks (kept dim), ash drifts, a carved circle at each pocket.

**Light colours:** lavender moon, ember-orange cracks and braziers, a cold violet glow inside the ring (the Regent's
violet, since he is their king). Deep teal fog. The kit's own red glow is repainted ember: red stays reserved.

**How it plays:** the straightest and most formal road; pressure comes from the sides between the obelisks. "Stair" is
told by the land: it climbs in rock steps on your left and falls away on your right. **The road itself stays flat**, as
every March road does today.

**Owned parts:** Dungeon Realms `SM_Env_Hell_Ring_01/02`, `SM_Env_Hell_Ring_Chains_01/02`, `SM_Env_Hell_Bone_Hand_L_01`,
`SM_Env_Hell_Bone_Hand_R_01`, `SM_Env_Hell_Bone_Skull_01`, `SM_Env_Skull_Huge_01`, `SM_Env_Hell_Obelisk_01` to `_05`,
`SM_Env_Hell_Pillar_01` to `_04`, `SM_Env_Hell_Chains_01` to `_06`, `SM_Env_Hell_Floating_Rock_Chain_01` to `_04`,
`SM_Env_Hell_Spikes_01` to `_06`, `SM_Env_Hell_Ground_01` to `_03`, `SM_Env_Hell_Circle_01`, `SM_Prop_Hell_Fence_01` to
`_05`, `SM_Prop_Hell_Brazier_01/02`, `SM_Prop_Hell_Spike_Skull_01` to `_03`, `SM_Prop_Hell_Symbol_01` to `_05`,
`SM_Env_Lava_Line_01`, `SM_Env_Rock_Stairs_01` to `_04`, `FX_Hell_Rocks_Floating_01`, `FX_Hell_Brazier_Fire_01`,
`FX_Dust_Embers_Large_01`; Dark Fantasy `SM_Env_Cliff_Basalt_01` to `_04`.

**Risks:**
- The kit's glow is probably red. It has to be repainted ember and checked against an elite's red mark.
- Giant skulls and hands can tip into cartoon. Few, far back, dark, no glowing eyes.
- It feels like a late-game place. As the player's second battle it gives the big picture away too early.
- I have not measured the hand or the ring. If they are small they need scaling up, which can look coarse.

**Cost:** medium. Same road builder, but the repaint and the size check add a pass.

**Name:** fits The Sanguine Stair as it is. For Redwater it would need a name like **Redwater Ascent** (suggestion).

---

## Option C: Giant's Rest (the fallen colossus)

**One line:** you march the length of a toppled stone giant, from his broken feet to his head, where the Host has made
camp in his open hand.

**The story of the road:**
1. **The feet (first 40 m).** Our fires. Two broken stone shins lie across the land like fallen towers; the road passes
   between them.
2. **The quarry (40 to 110 m).** The Host is cutting him up for forge stone: scaffolds on his thigh, ore carts on
   rails, cranes. First pocket: the cart yard.
3. **The chest (110 to 170 m).** His torso is a hill on your left. One arm lies along the road; you walk beside
   fingers thicker than a man. Second pocket: the open palm, lit by braziers.
4. **The head (last 60 m).** The head lies on its side at the end of the road, fires burning in the eye sockets. The
   captain stands under its jaw.

**From the high camera:** a dirt and broken-slab road; carved stone plates as big as rooms lying at the edges; rails,
carts and scaffold feet; then stone fingers across the side of the screen.

**From the close camera:** a body the size of a hill along the whole left skyline, and a lit stone face ahead. Nothing
else in the game looks like it.

**Landmark:** the head with fire in its eyes; the hand.

**Ground:** packed earth, stone chips, fallen carved slabs, rail beds.

**Light colours:** lavender moon on pale stone (warm sand-coloured, not grey), ember fires, teal fog.

**Owned parts:** Dungeon Realms `SM_Env_GiantGolem_Head_01`, `SM_Env_GiantGolem_Chest_01`,
`SM_Env_GiantGolem_Arm_L_Upper_01`, `_Arm_L_Lower_01`, `_Arm_R_Upper_01`, `_Arm_R_Lower_01`, `_Leg_L_Upper_01`,
`_Leg_L_Lower_01`, `_Leg_R_Upper_01`, `_Leg_R_Lower_01`, `SM_Prop_Dwarf_Crane_01`, `SM_Prop_Dwarf_Cart_01`,
`SM_Prop_Dwarf_Cart_Rail_01`, `SM_Env_Rubble_Slab_01` to `_05`, `SM_Env_Ore_Pile_01`; Dwarf Dungeon map
`SM_Env_Mine_Track_Straight_01`; Dark Fortress `SM_Prop_Scaffolding_01` to `_08`, `SM_Prop_Tent_01` to `_03`.

**Risks (the highest of the three):**
- **I do not know how big the giant's pieces are.** If they were made for a 6 m golem, blowing them up to hill size
  will show flat facets and stretched paint. One test render must settle this before anything else is built.
- You called the old Regent "a golem" and disliked it. A stone giant may hit the same nerve.
- From the high camera a giant is only "big stone at the edge". The idea lives mostly in the close camera.

**Cost:** medium to high, because of the unknown above.

**Name:** **Giant's Rest** for Redwater (suggestion). Does not fit The Sanguine Stair.

---

## My pick: A, Redwater Gate

- It fixes all three things that sank the Ford with the least risk: solid painted ground, a landmark you walk through,
  dense built dressing from the pack that has the most pieces for it (Dark Fortress).
- It is the right size of picture for an early battle: a lost fort and a siege, not yet the demons' own world.
- It reads from **both** cameras. B and C are stronger in the close camera than in the high one.
- It is the cheapest and has no unknowns.

**After that, if you want it:** B is the natural own field for The Sanguine Stair (the name finally fits, and a Lord's
province deserves the bigger picture). Until then the Stair uses Redwater Gate, as it used the Ford.

## For you to answer

1. A, B or C?
2. If A: is the new name **Redwater Gate** fine, or keep "Redwater Ford" on the map?
3. The Sanguine Stair: share the new field for now (my pick), or build B for it as well?

## For whoever builds it (not for the owner)

- New scene on the March contract of `docs/fields_state_r35.md` (9 `Route_*`, 17 ambush, 4 edge and 3 grave spawns,
  `Site`, `CaptainSpot`, both `RoadEnd_*`, flat ground box at y = 0). In `Campaign.Fields35` the `redwater` and
  `sanguine_stair` rows point to it; keep a fallback scene as today. Update the two `DebugPanel` rows.
- Sky, lights, fog and weather in one swappable block (tiers).
- Camera rule as on Keep Terrace: nothing above 0.5 m inside the road and shelves except at the marked pockets' edges;
  tall pieces 14 m or more from the road's middle; no span over the road.
- Proof in the player build, checked by the lane: four high-camera stills along the road, two close-camera stills, one
  elite's red mark against the ground and fires, the March bot win.
