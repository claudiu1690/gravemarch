# Three more demon fields and the enemy roster variations (Fable, 2026-12-05)

**Design only. Nothing is built and I rendered nothing.** No code, scene, asset or build was touched.

What I checked and what I did not:
- **Seen:** today's roster render (`Logs/roster/roster_sheet.png` and four bodies at full size), `roster.tsv`,
  `roster_inventory.md`.
- **Checked by name in the project:** every prefab, part and clip named below exists as a file under `Assets/Synty` or
  `Assets/Kevin Iglesias`. I did not measure any piece and did not see any unused model, Sidekick part or colourway
  rendered. Every pick that depends on a look I have not seen says "render first".
- **Read:** `MarchLand.cs`, `MarchDeal.cs`, `ArenaCinderwick.cs`, `ArenaBlackfen.cs`, `R35FieldSeat.cs`,
  `HeathBuilder.Scorchmoor.cs`, and the briefs `march_demon_fields.md`, `march_roster_plan.md`,
  `march_territory_map.md`, `r35_enemy_looks.md`, `r36_enemy_animations.md`, `iron_domain_removal.md`.

---

## 0. The short version

- **Fields.** Hex has one field for three lines in a row (2, 3, 4). Blood has two fields for four lines (5 to 8). So:
  **two new Hex fields and one new Blood field**, which gives 3 and 3.

| New field | Domain | March | The floor in one line |
|---|---|---|---|
| **The Chained Ring** | Hex | early (lines 2-4) | Three carved rings in the floor light in turn; the horde stops at a lit ring and then floods in |
| **Thornwald** | Hex | early (lines 2-4) | One lit ride through knee-high briar; everything in the briar is slow |
| **Ironmaw** | Blood | late (lines 5-8) | A fenced weighing yard in a quarry; the horde comes through four gaps |

- **Roster.** The Host becomes two armies inside one faction: **the Coven on Hex fields** (masked acolytes, hexers,
  stone gargoyles, hags) and **the Tithe on Blood fields** (bound thralls, legionaries, butchers, golems). The Pale
  Court splits the same way: **the graveyard levy on Bone** (rags and tools) and **the keep garrison on Frost**
  (helmets, shields, halberds).
- **Three things the render shows that I did not expect:**
  1. Half the Host is **grey** (Gargoyle, Cinder Warden, Slag Golem, Hurler, Thrall B). The owner's rule is "never grey".
  2. A **grunt is signal red** (Cinder Thrall A). Red is for Lords, elites, captains and bosses.
  3. **Lords are grunt-sized** (1.87 to 2.01 m; a Risen Soldier body is 2.01 m, a captain 2.9 m).

---

## A. Three new demon fields

### A.0 What all three keep (the arena contract)

- A flat floor of about 70 m with a rim wall, 4 stair spawns (N, E, S, W), 6 archer spots, 6 grave spawns, a hero
  start (south) and a captain spot (north). Same markers as `ArenaCinderwick`, on `R35FieldKit`.
- **Nothing in the fight area stands higher than a knee** (the Cinder Seat's camera rule). Every hazard below is
  flush with the floor or under 1 m. Tall pieces stand outside the rim and pass the builder's `CameraRule` check.
- **Camera C never sees the sky.** Landmarks must read in their lowest 6 to 10 m, from 70 to 115 m away. Nothing
  below relies on the sky or on things hanging high in it.
- **On a demon field the spawn mark is the Host's** (`spawn_rift`), never the grave crack.
- **Colour.** No red on the ground or in the lights. No purple anywhere: where other fields use the lavender moon
  key, these three use a blue-white one. Magenta is left to the enrage. Far fog is always a dark colour, never grey.
- **No signs or planks.** The floor rules are taught by light and props only.

How the six demon fields differ once these exist:

| Field | Domain | Place | Ground | Light | Floor |
|---|---|---|---|---|---|
| Cinderwick (have) | Hex | burnt town square | soot cobbles | orange house fire + green-gold witchfire | open |
| **The Chained Ring** | Hex | ritual ground, bare rock | indigo-black basalt | sulphur-gold only, **no orange** | timed rings |
| **Thornwald** | Hex | a wood at night | copper leaf-litter, black thorn | amber lanterns | one ride, slow briar |
| Scorchmoor (have) | Blood | burnt moor | char soil, lava seams | ember | open, three rises |
| The Cinder Seat (have) | Blood | forge court | cut basalt, slag race round it | ember, gold pools | open |
| **Ironmaw** | Blood | quarry | ochre-rust rock | brass lanterns, smelter glow behind | fenced yard, four gaps |

Code note for whoever builds them: `MarchLand.HexPool` becomes `{ Cinderwick, Ring, Thornwald }` and `BloodPool`
`{ Scorch, Cinder, Ironmaw }`. With three per pool the dealer's own rule ("not on two lines in a row while the
pool has another") means a player who goes demon on lines 2, 3 and 4 sees three different Hex fields.

---

### A.1 The Chained Ring (Hex)

**Hook.** The place the coven opened the way for the demons: the floor itself is the binding circle, and it still
breathes.

**Names for the dealer:** "The Chained Ring", "Wyrdmouth".

**What the floor does: three rings that light in turn.**
- Three concentric seams are carved in the floor at about 9, 17 and 25 m from the centre, each a band 1.5 m wide.
- One ring is lit at a time, from the outside in. Start values: 1.5 s of warning (the seam brightens, sparks rise),
  4 s lit, 6 s dark, then the next ring. One full round is about 35 s.
- **A lit ring burns whatever stands on it,** the hero and the demons alike. The hero loses a little per half
  second (start value 4% of full health); a roll crosses clean. Basic demons die in about 2 s on it. Brutes,
  captains and giants take a quarter of that. Lords take none.
- **The horde will not step onto a lit ring.** It bunches at the edge and comes through when the ring goes dark.
  Only the ones caught on the seam when it lights burn.

**Why it earns its place.**
- The Hex lines are the early march: 20 to 45 enemies and a hero with two to four skills. A pulse makes that crowd
  feel bigger than its numbers. There is a breath, then a flood, every few seconds, without one more enemy on
  screen.
- It teaches standing in the right place before the hero has the tools to ignore position. Stand inside the
  17 m ring and the next flood is announced by the floor.
- It pays builds differently. Bunched enemies at a ring's edge are the best target Witchmark's jumping curse,
  Hoarfrost and Grave Circle ever get. A sword-only build has to step out and meet them in the gaps.
- Hurlers stand outside the outer ring, so reaching them means crossing two or three seams on the clock.
- **The Lord duel** (a Hex Lord on line 3): only the inner ring runs. The duel wall is at 13.2 m, so the 9 m seam
  cuts the duel floor in two and both fighters have to respect it.
- Each wave is a little faster: wave 1 as above; by wave 4 the dark gap is 4 s and two rings overlap by 1 s.

**What Core needs.** One floor-zone component (a band between two radii, a timer, a damage tick for every body) and
one steering rule (a lit band counts as blocked). If the steering rule is costly, the fallback is that demons walk
in and burn, and a demon the ring kills pays half XP so that standing still is not a strategy.

**Look.**
- **Floor:** indigo-black basalt flags with umber joints (painted like Cinderwick's cobbles, not tiles). The three
  seams are cut channels with bone-white carved edges; flush rune carvings between them
  (`PolygonDungeonRealms/Prefabs/Runes/SM_Rune_Symbol_*`, 79 of them, laid flat). Six scorched rift scars are the
  grave spawns.
- **Witchfire:** sulphur gold, pushed to the yellow side (start from Cinderwick's `#B8C43C` / `#D8E05A` and move
  toward `#D8C040`). It must not read as the Pale Court's cold green. There is **no orange fire on this field**;
  it is the one cold demon field, and that is its identity beside the Cinder Seat.
- **Landmark, north:** the great ring standing on the rim (`SM_Env_Hell_Ring_01/02` with
  `SM_Env_Hell_Ring_Chains_01/02`), anchored to the ground by chains, sulphur fire inside it
  (`PolygonDarkFortress/Prefabs/FX/FX_SpiritFire_01`, as Cinderwick tints it). Its lower half is what camera C
  sees; build it so the lower half is the picture.
- **Rim wall:** `SM_Prop_Hell_Fence_01-05` between `SM_Env_Hell_Pillar_01-04` and `SM_Prop_Hell_Pillar_01-03`.
  Scorchmoor uses the obelisks, so this field uses the pillars.
- **Rim dressing:** `SM_Prop_Hell_Symbol_01-05` and `SM_Prop_Hell_Symbol_Frame_01`, `SM_Prop_Hell_Circle_01/02`,
  `SM_Prop_Hell_Spike_Skull_01-03`; from Dark Fantasy `SM_Prop_Demon_Ward_01`, `SM_Prop_Pyre_Stake_01_Demon_01`,
  `SM_Prop_Ritual_Circle_01`, `SM_Prop_Flag_Witch_01-03` and `_Damaged_01-04`; gargoyle statues on plinths
  (`SM_Prop_Gargoyle_Statue_01`, `_Alt_01`, `SM_Prop_Gargoyle_Base_01/02`), which matter for the roster (B.3).
- **Beyond the rim:** bare rock, `PolygonDungeonRealms/Prefabs/Environments/SM_Env_Rock_Cliff_01-03`,
  `SM_Env_Rock_Cliff_Arch_01/02`, `SM_Env_Rock_Peak_01/02`, thorns (`PolygonDarkFortress/.../SM_Env_Thorns_01-07`).
  Air: `FX_Hell_Rocks_Floating_01`, kept low.
- **Stairs:** four broken causeways, `SM_Env_Rock_Stairs_01-04` (Dungeon Realms).
- **Do not use:** `FX_Portal_01`, `FX_Portal_Round_01`, `FX_Poison_Purple_01` or anything else that ships violet.
- **Palette:** indigo-black stone `#141A26`, umber joints `#3A2A1C`, bone-white carving `#CFC6A8`, sulphur
  `#D8C040`, far fog deep teal-black `#0E1A1E`.

**Packs and folders.** `Assets/Synty/PolygonDungeonRealms/Prefabs/Environments` (Hell_*, Rock_*), `/Props`
(Hell_*), `/Runes`, `/FX`; `PolygonDarkFantasy/Prefabs/Props`; `PolygonDarkFortress/Prefabs/Environment`, `/FX`.
First use in the game of the Hell ring, pillars, fence and symbols.

**Enemies and Lord.** The Coven (B.3): Ash Thralls and Coven Acolytes; Ember Runners; Cinder Hurlers; Coven
Hexers; **Ring Sentinels** (gargoyles that stand as statues at the rim until the hero comes near). No brutes or
giants here before line 4. **Lord:** Ysolde of the Black Verdict or Malachar Gravecant when it falls on line 3.

**Risks.** It could read as "a dark round court with glowing lines", which is the Cinder Seat. The answers are
the colour (sulphur, no orange), no machinery, and rings that move. Check one still beside the Seat first.

---

### A.2 Thornwald (Hex)

**Hook.** The coven's wood: one lantern-lit ride through the thorns, and everything that leaves it wades.

**Names for the dealer:** "Thornwald", "Hagsbrake".

**What the floor does: a lit ride and slow briar.**
- A ride about 8 m wide runs from the south stair to the north in a long S. It opens into two glades: a southern
  one about 10 m across where the hero starts, and a northern one under the hag-tree where the captain stands.
- **The rest of the floor, about 60%, is knee-high briar.** In briar every body moves at about 0.6 speed, the hero
  included, and the hero's roll goes half as far. The briar does no damage; burning is the Ring's job.
- **Big bodies ignore it.** Brutes and giants trample through at full speed.
- North and south spawns come down the ride fast and in a column. East and west spawns wade in and arrive later,
  as a wide slow front. So every wave has a fast first beat and a slow second one, with no script.

**Why it earns its place.**
- It is the only field where **where you stand changes how fast you are**. On the ride you can outrun the crowd but
  the Ember Runners can reach you. In the briar the Runners are slow too, and so are you.
- It makes the brute matter early. On open fields a brute is a slow target. Here it is the only thing that
  crosses the thorns at full speed, so the player has to look for it.
- Hurlers and Hexers stand in the briar, where reaching them costs time. That is a real choice between the
  ranged enemy and the crowd, which the open fields do not ask.
- Slow, bunched enemies at the ride's mouths are zone targets. Frost's slow stacks on top (to be tuned: a floor of
  0.4 speed so nothing stops dead).

**What Core needs.** The same floor-zone component as the Ring, in its second mode (a painted mask, speed
multiplier, a size class that ignores it). No steering change: enemies walk straight at the hero as today.

**Look.**
- **Floor:** the ride is packed pale earth and trampled copper leaves, with pools of lantern light. The briar is
  black thorn over dark leaf-mould. The difference is light against dark, so it reads from camera C without a
  sign. Briar pieces, all kept under 0.8 m: `PolygonDarkFortress/.../SM_Env_Thorns_01-07`,
  `PolygonDungeonRealms/.../SM_Env_Bramble_01-03`, `PNB_Swamp_Marshland/Prefabs/SM_Env_Bush_Bramble_01/02`,
  `PolygonDarkFortress/.../SM_Env_Bush_Dead_01-04`, `PolygonDarkFantasy/.../SM_Env_Plant_Fern_01/02`.
- **Landmark, north:** the hag-tree, the biggest tree we own (`SM_Env_Tree_Big_01/02`, Dungeon Realms) hung with
  charms and skulls (`SM_Prop_Charm_Hanging_01-03`, `SM_Prop_Charm_01-03`,
  `PolygonDarkFortress/.../SM_Prop_Skull_Hanging_01`), a stone table under it (`SM_Prop_Altar_01`), two cauldrons
  with sulphur witchfire (`SM_Prop_Cauldron_01/02`).
- **Rim wall:** a low dry-stone and wattle line (`SM_Prop_Barricade_01-04`, Dark Fantasy) with the wood directly
  behind it.
- **Beyond the rim:** black trunks, close together: `PNB_Swamp_Marshland/Prefabs/SM_Env_Tree_Swamp_01-04`,
  `SM_Env_Tree_Mangrove_01-03`, `SM_Env_Swamp_Tree_Root_Preset_01/02`, `SM_Env_Background_Trees_01`;
  `PolygonDarkFantasy/.../SM_Env_Tree_Dead_01-04`. A hut at the north-east corner (`SM_Bld_Shack_Swamp_01`,
  `SM_Bld_Shack_Ruins_01`). Webs (`SM_Env_SpiderWeb_01-06`), witch flags, small mushrooms only
  (`PolygonMapsDwarfDungeon/Prefabs/SM_Env_Mushroom_Small_01-03`, `_Patch_01/02`; the giant ones are not used:
  they would look like a fairy tale).
- **Lights:** amber lanterns along the ride (`SM_Prop_Camp_Lantern_01`, Dungeon Realms; `SM_Prop_Lantern_01/02`,
  Dark Fantasy). Air: `FX_Fireflies_01`, `FX_Leaves_01`.
- **Stairs:** four hollow-ways through the roots, `PolygonDarkFantasy/.../SM_Env_Rock_Stairs_01/02`.
- **Palette:** thorn black `#14110E`, leaf copper `#8A4E24`, pale ride earth `#9A7C54`, lantern amber `#FFB45A`,
  sulphur in the cauldrons only, far fog dark amber-brown `#2A1A10`.

**Packs and folders.** `Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs` (trees, roots, brambles),
`PolygonDarkFortress/Prefabs/Environment` (thorns, dead bushes), `PolygonDungeonRealms/Prefabs/Environments` and
`/Props` (big tree, brambles, charms, lantern), `PolygonDarkFantasy/Prefabs/Props` and `/Environment`,
`PolygonMapsDwarfDungeon/Prefabs`. It is the game's first field with no stone, no ash and no snow.

**Enemies and Lord.** The Coven (B.3): Acolytes and Ash Thralls, Ember Runners (the ride is theirs), Hexers in the
briar, and from line 4 the **Thorn Hulk** as its brute and the **Briar Hag** as its elite caster. **Lord:** a Hex
Lord on line 3; the northern glade is the duel floor, which keeps the briar out of the duel.

**Risks.**
- **Too close to Gallows Heath** (rust and gold) or to Blackfen (dark, trees). Thornwald is enclosed, night-dark
  and dry, with no graves and no water. Check one still beside both.
- **Draw calls.** Briar is many small meshes: merge it per patch, as the builders already do for rubble.
- **"Slow" can feel bad.** If the first test reads as mud, raise briar speed to 0.7 and widen the ride to 10 m
  before touching anything else.

---

### A.3 Ironmaw (Blood)

**Hook.** The Tithe-Taker's quarry, where the Host is digging a giant out of the rock; you fight in the yard
where the tithe is counted.

**Names for the dealer:** "Ironmaw", "The Weighing Yard". ("Ironmaw" is today a second name for Scorchmoor in
`MarchDeal.Names`; it moves here. Scorchmoor needs a new second name; my suggestion is "Ashen Down".)

**What the floor does: a fenced yard with four gaps.**
- Four low iron fences, each an arc about 14 m long, stand on a circle 15 m from the centre, on the diagonals.
  They are under 1 m high: the camera sees over them and thrown cinders fly over them. Nothing walks or rolls
  through them.
- That leaves **four gaps of about 8 m**, facing the four stairs. Inside is the weighing yard (30 m across).
  Outside is a ring road between the fences and the rim.
- Two grave spawns are inside the yard and four are outside, behind the fences. The archer spots are behind the
  fences.
- The fences are open arcs, not a closed pen with doors: the crowd can always flow round a fence end, so there is
  no single door to stand in.

**Why it earns its place.**
- The Blood lines are the late march: 45 to 82 enemies, a hero at level 8 to 16 with zones and spins. **Sixty
  demons packed into an 8 m gap is the "overpowered" moment** the build has been growing toward, and no open
  field can stage it.
- It asks a different question from the other five demon fields: hold the yard (four known gaps, but Hurlers
  pelt you over the fences and two rifts open behind you) or take the ring road (room to run, but the fences
  hide what is coming round them).
- Big bodies change the fight here. A Fiend or the giant in a gap blocks its own side until it is through.
  That is the target-priority lesson of the late march, made physical.
- It needs **no new Core rule**: fences are blockers on the NavMesh, like every rim.

**Look.**
- **Floor:** a quarry bench of ochre-rust rock, cut flat, with cart ruts and chisel courses. The yard is paved
  with iron-strapped slabs so that "inside" and "outside" differ underfoot.
- **Fences:** `SM_Env_Dwarf_Balustrade_01-03` and their broken pieces (`SM_Env_Dwarf_Balustrade_0N_Broken_01/02`) (Dungeon Realms) in black iron with brass caps,
  scaled to stay under 1 m; fallback `PolygonDarkFortress/.../SM_Bld_Railing_Spikes_01`.
- **Landmark, north:** the giant in the quarry face. `SM_Env_GiantGolem_Head_01`, `_Chest_01`,
  `_Arm_L/R_Upper_01`, `_Arm_L/R_Lower_01`, `_Leg_*` (ten pieces, Dungeon Realms, never used) set half out of the
  cliff, held by `SM_Env_Hell_Chains_01-06`, wrapped in scaffolding (`SM_Prop_Scaffolding_01-08`, `SM_Prop_Scaffolding_0N_Damaged_01`,
  `_Planks`, Dark Fortress) with a crane (`SM_Prop_Crane_01`). A smelter glows behind it, so its outline is
  rim-lit in ember. It also explains the Slag Golem: that is what they cut loose.
- **Rim wall and beyond:** the quarry face itself. `SM_Env_Rock_Cliff_01-03`, `SM_Env_Rock_Cliff_Cut_01`,
  `SM_Env_Rock_Flat_01/02`, `SM_Env_Ore_Pile_01/02` (Dungeon Realms);
  `PolygonMapsDwarfDungeon/Prefabs/SM_Env_Cave_Wall_01/02`, `SM_Env_Cave_Wall_Curved_01/02`,
  `SM_Env_Mine_Track_Straight_01`, `_Curved_01/02`, `_Ending_Block_01`, `SM_Prop_Cart_01`,
  `SM_Env_Gold_Ore_Small_01-04` for glints.
- **The tithe:** cages and shackles round the rim (`SM_Prop_Cage_01-03`, `SM_Prop_Plinth_01_Cage_01`,
  `SM_Prop_Shackles_Wall_01`, `SM_Prop_Corpse_Prisoner_01-05`, Dark Fortress), tools
  (`SM_Prop_Forge_Pickaxe_01-03`, `SM_Prop_Forge_Spade_01/02`, `SM_Prop_Wheel_Barrow_01`), half-cut golem parts
  on sledges (`SM_Prop_Dwarf_Forge_Golem_Arm_01/02`, `_Chest_01`, `_Head_01`).
- **Lights:** brass lanterns and braziers (`PolygonDarkFortress/.../SM_Prop_Brazier_01-05`). **No lava on the
  floor**: Scorchmoor and the Seat have that.
- **Stairs:** four quarry ramps, `SM_Env_Rock_Stairs_01-04`.
- **Palette:** lit rock `#8A5A34`, shadow rock `#3A2418`, iron black `#16120E`, brass `#C89A3C`, lantern gold
  `#FFC46A`, ember behind the giant `#FF8A3A`, far fog rust-umber `#3C1E14`. No red, and no blood on the floor: a
  red ground would fight the elite red, as the first Gallows Heath did.

**Packs and folders.** `Assets/Synty/PolygonDungeonRealms/Prefabs/Environments` (GiantGolem_*, Rock_*, Hell_Chains,
Dwarf_Balustrade, Ore_Pile), `/Props`; `PolygonMapsDwarfDungeon/Prefabs`; `PolygonDarkFortress/Prefabs/Props`
(scaffolding, crane, cages, shackles, braziers).

**Enemies and Lord.** The Tithe (B.3): Bound Thralls with picks, Ash Thralls, Ember Runners, Cinder Hurlers,
Legionaries (the halberd and shield kinds hold the gaps), Slag Gargoyles, Cinder Fiends and the **Tithe
Butcher**, the Ember Captain, the Ash Witch; the giant here is the **Quarry Golem**. **Lord:** Sanguis the
Tithe-Taker (it is his yard) or Brand the Reeve, on line 6 or 8. The duel is fought in the yard; the fences are
inside the duel wall's 13.2 m only at their inner faces, so the duel floor stays clear.

**Risks.**
- **A jam.** If 80 bodies queue at four gaps the player waits. The test must measure idle time and enemies
  within 20 m, as on 1 Dec, not only wins. First fix: widen the gaps to 10 m.
- **Two "industry" fields in Blood** (the Seat and this). They differ in ground (cut basalt against raw ochre
  rock), light (ember against brass) and floor (open against fenced). Check one still beside the Seat.

### A.4 Build order

1. **Ironmaw**: the strongest landmark, and no new Core rule.
2. **Thornwald**: needs the floor-zone component (slow mode).
3. **The Chained Ring**: reuses that component (burn mode) and adds one steering rule.

One still from camera C with 20 enemies on it before each field is finished, beside its nearest neighbour.

---

## B. Enemy roster variations

### B.0 What the render says

**Flags against the colour rules (existing bodies):**

| Body | Problem | Fix in this brief |
|---|---|---|
| Risen Soldier, `FantasySkeletons_04` | **Purple armour** on a grunt. Purple is the Sorcerer's. | Re-colour in the Creator (P-fix 1) |
| Risen Soldier, `FantasySkeletons_05` | Dark purple cloth and wings | Same |
| Bone Captain and Banner-bearer | Plum to magenta cloth; close to the enrage colour | New colour preset on both; the red banner stays (captain) |
| Grave Behemoth and Tomb-bearer (`Mat_02_B`) | Maroon-pink skin patches, close to magenta | Try the A and C colourways |
| The Pale Regent | Blue-violet skirt, violet blade flame (the flame is a VFX) | Owner's call; he is a boss, but violet is the Sorcerer's |
| Ember Captain | A purple tip on the weapon (seen on the sheet only; low confidence) | Check at full size; swap the mace if so |
| **Cinder Thrall A** (`CH_Thrall_A_Red`) | **A signal-red grunt.** Red is for Lords, elites, captains, bosses. It is also the project's own material, not a shipped one. | H-fix 1 |
| Gargoyle, Cinder Warden, Slag Golem, Cinder Hurler, Thrall B | **Grey.** The Slag Golem is grey stone with green moss: it reads as a moss golem, not slag. | Colourways B, C, D (render sheet first, D.1) |

**The four levers, cheapest first:**

1. **Unused bodies.** About 20 enemy-capable Polygon characters are owned and unused. A new body is a new
   silhouette at no art cost.
2. **Colourways.** Every Polygon pack ships A/B/C (Fantasy Rivals A/B/C/D) as its own materials. Today nearly
   every enemy is on 01_A. Colourways are shipped materials, so the "never swap Synty materials" rule holds.
3. **Attachments and weapons.** About 80 attachments and 155 weapons; three wing meshes; hoods, masks, horns,
   helmets, shields, halberds.
4. **The Sidekick Character Creator.** It bakes a new combination to a prefab ("Export Character as FBX", with
   "Combine Character Meshes" on, so one renderer and one material). Fantasy Skeletons has 7 torsos, 9 head
   pieces, 7 back pieces, 5 shoulders and 5 knees; Knights has 13 head pieces and 15 back pieces; Sorcerers
   8 and 10. Today the game uses presets only.

**Rules for every variant:**
- **A variant with a twist gets its own name and a debut** under the ladder rule of `march_roster_plan.md`. A
  variant that only looks different shares its kind's name and its share, like the Risen Soldier's bodies today.
- **Variants never add to the count on screen.** They replace part of their kind's share on their Domain's fields.
- **No Tribunal bodies.** The Inquisitor, Plague Doctor, Priest and Hunters are kept for the Iron Tribunal (1.0).
- **No hero outfits.** Not `FantasyKnights_03`, not the Sorcerer's chosen outfit, not `SM_Wep_Sword_Small_03`.
- **Animations are owned ones only:** Synty locomotion, sword, bow and idles; Kevin Iglesias 1H, 2H, polearm
  (4 attacks), shield (2 attacks, a block), thrown (4), spellcasting (13), unarmed. Every body below is a Unity
  Humanoid by the round-36 survey; the unused ones need the same check before use. Wings and tails stay still.
- **The shipped shader and material stay** on every body. Colour comes from a shipped colourway or a Sidekick
  colour preset. Any colourway or preset that turns a rank-and-file body purple or red is rejected.
- **A note on the round-35 reserve.** `r35_enemy_looks.md` kept shields, spears, helmets, crowns and full plate
  back for the Storm and Eclipse tiers. The owner now plans to mark tiers with VFX, so I use shields, helmets and
  halberds here. Crowns, veils and full plate stay with captains and above.
- **Budget.** A horde pool of about 10 grunt bodies per faction, 4 to 6 of them in one battle. More prefabs means
  more batches; the Host already costs more GPU than the Court (827 shadow casters at 110 alive, hub, round 15).

### B.1 Fixes first

**P-fix 1. Five identical skeletons.** Five of the eight Risen Soldier bodies are the same bare skeleton, so about
62% of the crowd is one body.
- Keep **one** bare skeleton (`SkeletonSpecies_01`). Bare bone is the right baseline; it should be about a fifth of
  the crowd, not three fifths.
- Replace `SkeletonSpecies_02-05` with **four Creator bakes**, each a Skeleton Species base plus two or three
  Fantasy Skeletons parts, chosen so the **head line or the shoulder line** differs, not only the colour:
  P1 to P4 in the table below.
- Add `FantasySkeletons_01`, a shipped preset the game does not use.
- Add two unused plain skeletons from other packs for a different build of body: Dark Fantasy `SM_Chr_Skeleton_01`
  and Dungeon Realms `Chr_Skeleton_01` (render first; if the Dungeon Realms one reads as a demon, leave it out).
- Re-colour `FantasySkeletons_04` and `_05` with a Fantasy Skeletons colour preset that is not purple.
- Give the grunts different hands: `SM_Wep_Sickle_01`, `SM_Wep_Cleaver_01` (Dark Fantasy), `SM_Wep_Club_01` (Dark
  Fortress), `SM_Wep_Axe_Small_01-06`, `SM_Wep_Sword_Small_01/02` (Dungeon Realms), or nothing. All one-handed, so
  today's clips fit. No mace: the mace is the Grave Guard's tell.
- Height from 0.94 to 1.06 at random. `FantasySkeletons_04` is 2.01 m today, as tall as a Lord: bring it to 1.85 m.
- Result: 10 bodies, weighted by Domain (B.2), in place of 8 with 5 the same.

**P-fix 2. Banner-bearer and Bone Captain.** The Banner-bearer is the Bone Captain at 1.2 times. Give him his own
bake: `FantasySkeletons_01` parts with a different head piece and **no crown-halo**, no axe, and the standard
itself carried as a pole in both hands (`SM_Prop_Banner_01-06`, Dungeon Realms, on `SM_Prop_Flag_Pole_01`, Dark
Fantasy; Kevin's polearm idle and walk). Bring him down from 3.77 m to about 3.0 m. He reads as "the one carrying
the tall flag". The Bone Captain keeps the halo, the axe and the back banner.

**P-fix 3. Grave Behemoth and Tomb-bearer.** Same body, same pink-green skin. The headstone already separates
them in outline, so separate the rest: different colourways (one on A, one on C, after the render), and the
Behemoth stays bare-handed while the Tomb-bearer keeps hammer, chain and stone. If the two still read as one
animal in the crowd shot, the Behemoth moves to Dark Fortress `SM_Chr_Plague_Lord_01` (render first).

**H-fix 1. Cinder Thrall A is red.** Put the body back on a shipped material. If the shipped charred black
disappears on Scorchmoor's dark ground, that is the owner's call: a dark rust is the furthest it should go, and
it stays the one place the project uses its own material.

**H-fix 2. Cinder Hurler on Thrall A's body.** The Hurler gets a body of its own: a Dungeon Realms nomad
(`Chr_Nomad_Male_01-03`, `Chr_Nomad_Female_01/02`) with `SM_Chr_Attach_Hood_01-03` and `SM_Chr_Attach_Mask_01-04`,
bare hands, Kevin's thrown clips. Five bodies, three hoods, four masks. It reads as a small masked human at the
back with its arm up.

**H-fix 3. Cinder Legionary on Thrall B's body.** Keep the antlered demon (`SM_Chr_Demon_Male_01`) for the
Legionary and **take it out of the grunt pool**. The grunts become Ash Thralls, Bound Thralls and Acolytes (B.3).
Then antlers plus armour plus a weapon always means Legionary.

**H-fix 4. Cinder Warden on the Gargoyle's body.** First choice: Fantasy Rivals `SM_Chr_EvilGod_01`, unused and
kept back for this in round 35 (render first). Fallback: the Gargoyle with the larger wing mesh
(`SM_Chr_Attach_Wing_02` or `_03`), `SM_Chr_Attach_Collar_01` and wrist chains, in a different colourway from the
rank-and-file Gargoyle.

**H-fix 5. Ember Runner and Cinder Fiend on one body.** They already differ by size (1.42 m against 2.73 m) and by
wings. Finish the job: the Fiend is always **winged and armed** (`SM_Wep_Cleaver_01` or `SM_Wep_Club_01`), the
Runner always **bare and clawed**, on different colourways. The Gargoyle kind stops drawing the Fiend body (already
asked for in `march_roster_plan.md`). If the crowd shot still confuses them, the Runner moves to Fantasy Rivals
`SM_Chr_BR_MutantGuy_01` at a small scale (render first).

**H-fix 6. The Ash Witch renders black and cut out.** Her body uses `Spirit_Demon_01` (alpha clip, black base).
Two steps:
1. Check her in a player build beside Synty's own demo scene. If the pack's import to URP broke the material
   (`docs/audits/pack_urp_convert.md`), restore it to what Synty ships. That is a repair, not a swap.
2. If the shipped look is a see-through or glowing spirit, it is the wrong body for an elite who must read in a
   crowd and later carry tier VFX. Move the Ash Witch to Dark Fantasy `SM_Chr_Witch_Female_01` with
   `SM_Chr_Attach_Witch_Crown_01` and `SM_Chr_Attach_Witch_Hair_01`: a solid body with a crown line. Keep the
   Spirit Demon for later.

**Lords share bodies too.** Four Pale Lords use one body and each pair of Host Lords uses one. Each Lord gets a
head, a weapon and a colourway of their own (tables below). Red is allowed on Lords.

### B.2 The Pale Court (undead): Bone early, Frost late

**The idea.** Bone fields (lines 1 to 5) field **the graveyard levy**: bare bone, rags, farm tools. Frost fields
(lines 4 to 8) field **the keep garrison**: helmets, shields, halberds. The player sees the Court get better
equipped as the march climbs to the Keep.

| Today | New variant (role) | Visual recipe | Twist | Where |
|---|---|---|---|---|
| **Risen Soldier** (grunt) | **P1 Gravecloth levy** (grunt) | Bake: Skeleton Species base + Fantasy Skeletons hips and arm wraps (`SK_FANT_SKTN_0N_17HIPS`, `_13/14`) + face piece (`_23AFAC`). Sickle or bare hands. Bone colour preset. | None | Bone, from line 1 |
| | **P2 Capped levy** (grunt) | Bake: base + one head piece (`_22AHED`; a cap or hood, not a crown). Small axe. | None | Bone and Frost |
| | **P3 Ragged levy** (grunt) | Bake: base + torso rags (`_10TORS`) + one knee piece (`_33AKNL`). Cleaver or club. | None | Bone |
| | **P4 Yoked levy** (grunt) | Bake: base + one shoulder, left only (`_29ASHL`) + a back piece (`_24ABAC`). Small sword. | None | Frost |
| | **P5 `FantasySkeletons_01`** (grunt) | The unused shipped preset as it is. | None | Frost |
| | **P6 Old bones** (grunt) | Dark Fantasy `SM_Chr_Skeleton_01`; Dungeon Realms `Chr_Skeleton_01` if it passes. Different proportions from the Sidekick bodies. | None | Bone |
| **Grave Runner** (fast) | **P7 Starved dead** (fast) | Dark Fortress `SM_Chr_Corpse_01` or `SM_Chr_Undead_01` (render first), small scale, knife, the Runner's crouch clips. Flesh, not bone. | Health -20%, comes in fives | Bone, early |
| | **P8 Rime runner** (fast) | Today's `SM_Chr_Skeleton_Flesh_01` on colourway B or C. | Speed +10% | Frost, late |
| **Grave Ranger** (archer) | **P9 Kneeling ranger** (archer) | Bake: skeleton base + a hood-like head piece + a quiver-like back piece, recurve bow. Hood and cloak stay the archer's mark. | Kneels to shoot (Synty bow kneeling clips): longer range, slower shots | Frost (the walls), line 5+ |
| **Grave Guard** (armoured) | **P10 Shield guard** (armoured) | Today's `SM_Chr_Skeleton_LightArmor_01` + helmet + `SM_Wep_Shield_01-08` (Dungeon Realms) + `SM_Wep_Sword_Medium_0N`. | Blocks the first hit from the front (Kevin's shield block), then fights as a Guard. Comes as a line of 4. | Frost, line 5+ |
| | **P11 Halberd guard** (armoured) | Same body, Dark Fortress `SM_Chr_Attach_Helmet_0N`, `SM_Wep_Halberd_01/02` (Dark Fantasy). Kevin's polearm clips. | Reach 2.6 m, slower wind-up: hits from behind the front rank | Frost, line 6+ |
| **Grave Wraith** (ranged caster) | **P12 Hoar wraith** (ranged caster) | `SM_Chr_Wraith_01` on colourway B or C. | Its bolt slows the hero 20% for 1.5 s in place of the Wraith's extra damage | Frost, line 5+ |
| **Grave Behemoth** (brute) | **P13 Grave mauler** (brute) | Behemoth on the colourway the Tomb-bearer does not use + `SM_Wep_Club_01` (Dark Fortress). | Longer reach, slower swing | Frost, line 6+ |
| **Tomb-bearer** (giant) | **P14 Bell-bearer** (giant) | Behemoth + `SM_Prop_Bell_Large_01` (Dark Fantasy) on the back in place of the headstone. | Each slam tolls: Risen Soldiers within 10 m move 20% faster for 3 s | Bone; first choice for Vesper Abbey |
| | **P15 Coffin-bearer** (giant) | Behemoth + `SM_Prop_Coffin_01` (Dark Fortress) chained across the back. | On death the coffin opens: 4 Risen Soldiers rise (the Necromancer's raise, `e_rise`) | Bone, line 4+ |
| **Bone Captain** (captain) | **P16 Keep captain** (captain) | Bake: `FantasySkeletons_02` body with a different head piece and back piece; `SM_Wep_Halberd_01`. Red banner stays. | None; the halberd gives him the Guard's reach | Frost, line 6+ |
| **Necromancer** (elite caster) | **P17 Rime caller** (elite caster) | `SM_Chr_Necromancer_01` on colourway B or C + `SM_Wep_Staff_01-03` (Dark Fortress). | Raises 2 Grave Guards in place of 4 Soldiers | Frost, line 7+ |
| **Banner-bearer** | own body | See P-fix 2. | None | The Pale Keep |
| **Lord (Bone, Frost)**: four names, one body | **Vael Marrowcrown** | `Chr_Undead_Knight_01` + `SM_Chr_Attach_Undead_Knight_Crown_01` | Bone | Lord lines |
| | **Osric the Ossuary King** | + `SM_Chr_Attach_Undead_Knight_Skull_01` or `_AnimalSkull_01`, large mace | Bone | |
| | **Hrimgar the Pale Warden** | + `SM_Chr_Attach_Undead_Knight_Helmet_01`, colourway B or C | Frost | |
| | **Isolde Rimeheart** | + `SM_Chr_Attach_Undead_Knight_Head_01`, a different large sword, the third colourway | Frost | |

Grunt weights by Domain (start values): **Bone** bare 25, P1 20, P3 20, P6 15, P2 10, the rest 10. **Frost**
P2 20, P4 20, P5 15, `FantasySkeletons_03-05` 30, bare 15.

The Warden, the Champion and the Regent are untouched.

### B.3 The Cinder Host (demons): the Coven on Hex, the Tithe on Blood

**The idea.** Today a Hex battle and a Blood battle field the same demons. Split them by who leads:
- **The Coven (Hex fields, lines 2 to 4).** Witches and what they bound: masked human acolytes, hexers, stone
  gargoyles, a hag. Sulphur accents. The player meets the Host as a cult first.
- **The Tithe (Blood fields, lines 5 to 8).** The demons proper and their slaves: bound thralls, legionaries,
  fiends, butchers, golems. Ember and brass. The late march is where the big bodies are.

This follows the fields (Hex fields are witch places, Blood fields are burnt and worked ones). It answers the
hub's old finding that the Host is "enough but thin" on rank-and-file bodies and needs human cultists. It also
fixes the grey and red flags, because the new grunts are neither.

| Today | New variant (role) | Visual recipe | Twist | Where |
|---|---|---|---|---|
| **Cinder Thrall** (grunt) | **H1 Ash thrall** (grunt) | `SM_Gen_Chr_Charred_01` on a shipped material (H-fix 1) + `SM_Chr_Attach_Horns_01` (Dungeon Realms). Bare hands. | None | Both |
| | **H2 Coven acolyte** (grunt) | Bake: Sidekick Human base + Fantasy Sorcerers short robe (`SK_FANT_SORC_0N_10TORS`, `_17HIPS`), bare head with a face piece (`_23AFAC`), **no hood, no staff**. Sickle or `SM_Wep_Knife_Medium_01`. Ash, ochre or sulphur colour preset. Three bakes. | None | Hex |
| | **H3 Bound thrall** (grunt) | Dungeon Realms nomads (5 bodies) + `SM_Chr_Attach_Mask_01-04` or `SM_Chr_Attach_Headwrap_01-03`. `SM_Wep_PickAxe_Large_01`, `SM_Wep_Axe_Small_0N` or bare hands. | Health -20%, two more per group: more of them, weaker | Blood; picks at Ironmaw |
| **Ember Runner** (fast) | **H4 Ember runner** (fast) | Today's wingless `SM_Chr_Demon_01`, bare and clawed, on its own colourway (H-fix 5). | None | Both |
| | **H5 Pyre runner** (fast) | A nomad body, bare head, carrying `SM_Prop_Torch_01` (Dark Fantasy), the Runner's clips. | On death drops a small fire patch for 2 s | Hex late and Blood |
| **Cinder Hurler** (archer) | **H6 Cinder hurler** (archer) | Own body (H-fix 2): hooded, masked nomad, bare hands. | None | Both |
| | **H7 Coven hexer** (ranged caster) | Bake: Sidekick Human + Fantasy Sorcerers long robe, **hood** (`_22AHED`), `SM_Wep_Staff_01-06` (Dungeon Realms). Kevin's spellcasting clips. | A slower, heavier bolt than the Hurler's cinder. The Host's second ranged type, Hex only. | Hex, line 3+ |
| **Cinder Legionary** (armoured) | **H8 Legionary** (armoured) | `SM_Chr_Demon_Male_01`, his alone now (H-fix 3), shoulders, large axe, a colourway that is not grey. | None | Blood, line 5+ |
| | **H9 Shield legionary** (armoured) | Same + `SM_Wep_Shield_01-08` + `SM_Wep_Sword_Medium_0N`. | Blocks the first hit from the front. Line of 4. | Blood, line 6+ |
| | **H10 Halberd legionary** (armoured) | Same + `SM_Wep_Halberd_01/02`. Kevin's polearm clips. | Reach 2.6 m, slower wind-up. Holds Ironmaw's gaps. | Blood, line 7+ |
| | **H11 Reeve's man** (armoured) | Bake: Sidekick Human + Fantasy Knights armour (not outfit 03), closed helm (`SK_FANT_KNGT_0N_22AHED`), no cape. Large sword. | None | Brand the Reeve's court only |
| **Gargoyle** (flanker, in threes) | **H12 Ring sentinel** (flanker) | Today's `SM_Chr_Gargoyle_01` as shipped: stone. On Hex fields the grey is right, because it is a statue. Rim props `SM_Prop_Gargoyle_Statue_01` on plinths match it. | Stands still at its spawn until the hero is within 10 m or hits it, then attacks | Hex |
| | **H13 Slag gargoyle** (flanker) | Colourway B or C (dark, not grey) + the other wing mesh (`SM_Chr_Attach_Wing_02/03`). | None; it comes at once, in threes, as today | Blood |
| **Cinder Fiend** (brute) | **H14 Fiend** (brute) | `SM_Chr_Demon_01` winged and armed with `SM_Wep_Cleaver_01` or `SM_Wep_Club_01` (H-fix 5). | None | Blood |
| | **H15 Tithe butcher** (brute) | Fantasy Rivals `SM_Chr_BR_PigButcher_01` + `SM_Wep_PigButcher_01`. **Render first: a pig face may be comic.** Fallback `SM_Chr_BR_Troll_01` with `SM_Chr_Attach_Horns_01`. | Slower, health +25%; its hit knocks a wider arc | Blood, line 6+; Sanguis' court |
| | **H16 Thorn hulk** (brute) | Fantasy Rivals `SM_Chr_ForestGuardian_01` + `SM_Wep_ForestGuardian_01`. Render first. | Ignores briar (all brutes do); 20% faster than the Fiend | Thornwald only |
| **Slag Golem** (giant) | **H17 Slag golem** (giant) | `SM_Chr_BR_ElementalGolem_01` on the colourway nearest black rock with ember (Fantasy Rivals ships an Elemental emissive map). No moss green. | None | Blood |
| | **H18 Quarry golem** (giant) | Fantasy Rivals `SM_Chr_BR_FortGolem_01` + `SM_Wep_FortGolem_01`. Render first. | Slower, health +25%, a wider slam | Ironmaw |
| **Ember Captain** (captain) | **H19 Witch-knight** (captain) | Bake: Sidekick Human + Fantasy Knights dark armour, horned helm, cape (`_24ABAC`); `SM_Wep_Halberd_01`; a back banner from `SM_Prop_Flag_Witch_01-03`. Red trim allowed. | None | Hex, line 3+ |
| | **H20 Tithe reaver** (captain) | Fantasy Rivals `SM_Chr_BR_Slayer_01` + `SM_Wep_Slayer_01`, back banner. Render first. | None | Blood, line 7+ |
| **Ash Witch** (elite caster) | **H21 Ash witch** (elite caster) | Own solid body if step 1 of H-fix 6 fails: `SM_Chr_Witch_Female_01`, crown, staff. | As today: raises thralls (Ash thralls or Acolytes, by field) | Both |
| | **H22 Briar hag** (elite caster) | Fantasy Rivals `SM_Chr_ForestWitch_01` + `SM_Wep_ForestWitch_01`. Render first. | Raises 3 Acolytes in place of 4 thralls | Thornwald; Hex late |
| **Cinder Warden** | own body | H-fix 4. Still not used in the march. | None | Campaign and Arena |
| **Lord (Hex)**: two names, one body | **Ysolde of the Black Verdict** | `SM_Chr_DarkLord_Male_01` with `SM_Chr_Attach_DarkLord_Mask_01` and cape, scythe (`SM_Wep_Scythe_01`) | Hex | Line 3 |
| | **Malachar Gravecant** | Same body, no mask, `SM_Chr_Attach_Witch_Crown_01`, staff, another colourway | Hex | Line 3 |
| **Lord (Blood)**: two names, one body | **Brand the Reeve** | `SM_Chr_AncientWarrior_01` on colourway A, large sword; court of Reeve's men (H11) | Blood | Lines 6, 8 |
| | **Sanguis the Tithe-Taker** | Same body on colourway C or D, `SM_Wep_AncientWarrior_01`; court of Bound thralls and a Tithe butcher | Blood | Lines 6, 8 |

Rejected on purpose: `SM_Chr_Medusa_01` (very likely a snake body; we own no clips for one),
`SM_Chr_BR_MechanicalGolem_01` (machinery is the wrong tone), `SM_Chr_BR_BigOrk_01` and the dwarves (another
faction's look), `SM_Chr_DarkElf_01` and `SM_Chr_Mystic_01` until rendered (a purple risk).

**Who is on which demon field** (the ladder and shares of `march_roster_plan.md` still decide when):

| Field | Grunts | Fast | Ranged | Armoured | Flanker | Brute | Captain, caster, giant |
|---|---|---|---|---|---|---|---|
| Cinderwick (Hex) | H1, H2 | H4 | H6, H7 | none before Blood | H12 | none | H19, H21 |
| The Chained Ring (Hex) | H1, H2 | H4 | H6, H7 | none | H12 | none | H19, H21 |
| Thornwald (Hex) | H2, H1 | H4, H5 | H7, H6 | none | H12 | H16 | H19, H22 |
| Scorchmoor (Blood) | H1, H3 | H4, H5 | H6 | H8 | H13 | H14 | Ember Captain, H21, H17 |
| The Cinder Seat (Blood) | H1, H3 | H4 | H6 | H8, H9 | H13 | H14 | Ember Captain, H21, H17 |
| Ironmaw (Blood) | H3, H1 | H4, H5 | H6 | H8, H9, H10 | H13 | H14, H15 | H20, H21, H18 |

A note on the ladder: with the Legionary now Blood-only and the Hexer Hex-only, the Host ladder reads Ember
Runner 2, Cinder Hurler 2, Hexer 3, Ring Sentinel 4 on Hex; Legionary 5, Slag Gargoyle 5, Fiend 6, Ash Witch 7,
giant 7 on Blood. The debut rule itself does not change.

### B.4 Silhouette check

Every role must be told apart as a black shape at 14 to 18 m in a crowd, from camera C. One role owns one mark.

| Role | Height band | Its mark (nothing else may have it) | Pale Court | Cinder Host |
|---|---|---|---|---|
| Grunt | 1.6-1.9 m | Nothing above the head, nothing on the back, a short one-hand weapon or none | Bone, rags, a cap at most | Horned charred body, masked nomad, bare-headed short robe |
| Fast | 1.2-1.5 m | **Lowest shape in the crowd**, crouched, never walks | Hunched flesh-skeleton or corpse | Hunched clawed demon; nomad with a torch |
| Archer | 1.5-1.9 m | Stands still at the back; **hood**, and a bow or a raised arm | Hood, cloak, bow; some kneel | Hooded masked nomad, arm up |
| Ranged caster | 1.9 m | **A long robe to the ground and a staff line above the head**; glides or stands | Wraith: horned mask, robe | Hexer: hood, robe, staff |
| Armoured | 1.8-2.1 m | Upright and square; **shield, halberd or mace**; comes as a line | Helmet, breastplate | **Antlers** plus armour |
| Flanker | 2.5 m | **Wings**, lean body | none | Gargoyle |
| Brute | 2.0-2.8 m | **Twice a grunt's width**; bare hands or one fat weapon | Behemoth | Fiend (wings and wide), Butcher, Hulk |
| Giant | 2.9-3.3 m | **Something carried above its own head**, or wider than tall | Headstone, bell or coffin | Golem: a block with no neck |
| Captain | 2.9-3.0 m | **A back banner** and a halo or horned helm; the only red in the rank and file | Bone Captain | Ember Captain, Witch-knight, Reaver |
| Elite caster | 2.5-2.6 m | **A crown line** and a staff, twice a caster's height | Necromancer | Ash Witch, Briar Hag |
| Banner objective | 3.0 m | **A tall pole flag held in both hands**, no weapon | Banner-bearer | none |
| Lord | **2.0 m today** | Today only the rank ring | one body for four | one body for two, twice |

What fails today, and what this brief changes:
- **Grunts and Lords share a height.** A Lord is 1.87 to 2.01 m; a Legionary is 2.08 m and a captain 2.9 m. The
  duel camera hides this, but in the guard waves the Lord is the smallest important body on the field. Suggest
  2.4 to 2.6 m for Lords (scale 1.35 to 1.4; the round-35 rule asks for a line-up beside the hero above 1.4).
- **Wings mean two things** (Gargoyle and Fiend). After H-fix 5: wings plus lean is the Gargoyle, wings plus
  wide plus a weapon is the Fiend. Check this pair first in the black-shape sheet.
- **Robes.** The Acolyte is a robed grunt, so the rule is: a short robe, a bare head and no staff is a grunt; a
  hood is a ranged enemy; a hood and a staff is a caster. If the Acolyte and the Hexer blur in the sheet, the
  Acolyte loses the robe and keeps only the mask.
- **Masked nomads are both the Bound thrall and the Hurler.** The Hurler has a hood and bare hands and stands
  back; the Bound thrall has a headwrap or mask, a tool, and runs at you. If they blur, the Hurler takes a
  feathered shoulder (`SM_Chr_Attach_Feather_Shoulder_01`).
- **Banner-bearer at 3.77 m** is taller than the Tomb-bearer (3.30 m). After P-fix 2 he is 3.0 m and the pole
  carries the height.

The proof is the same as in round 35: one line-up per faction as black shapes from camera C, then the same
bodies in a crowd of 40.

---

## C. Difficulty tiers

The owner will mark higher tiers with VFX on enemy weapons and armour, so some variants must be left clean for
it. **Keep plain metal and no glow of their own:** the shield and halberd kinds (P10, P11, H9, H10), the Grave
Guard and Legionary, both captains and their new variants, the Reeve's men, the Fiend's cleaver and the Lords'
weapons. Those are the large flat surfaces a weapon or armour effect will sit on, and they are spread across
every role above the grunt, so a tier can be read at a glance. **Variants that carry their own light are the
ones to watch:** the Pyre runner's torch, the Slag golem's ember cracks, the Hexer's staff and the Ash Witch's
halo. Keep those small and warm, or the tier glow will have to fight them. The Ring's sulphur and Thornwald's
amber are floor and lantern light only; no enemy carries them. Grunts stay bare-handed or carry small tools,
so a tier that lights only weapons and armour leaves the crowd dark and the dangerous bodies lit. Every baked
body is one renderer with one material, so it can take one tint or rim value later (the round-35 rule).

---

## D. What to render next

Twelve images, in this order. The first two are sheets that decide many picks at once; the rest are single
bodies on the roster sheet's backdrop, each beside the body it replaces, plus the black shape.

| # | Render | Why first |
|---|---|---|
| 1 | **Colourway sheet:** Gargoyle, Slag Golem, Thrall B, Behemoth, Wraith and Necromancer on every shipped colourway (A/B/C, and D for Fantasy Rivals) | Decides the grey fixes, the pink Behemoth and every "colourway B or C" in the tables. Nobody has seen these. |
| 2 | **Unused-body line-up** beside the hero: Pig Butcher, Fort Golem, Forest Guardian, Forest Witch, Evil God, Slayer, Troll, Plague Lord, Corpse, Undead_01, Dark Fantasy Skeleton_01, Dungeon Realms Skeleton_01, the five nomads, Witch_Female | Every "render first" above is answered by this one image. |
| 3 | **The new Risen Soldier pool:** bare, P1, P2, P3, P4, `FantasySkeletons_01`, and `_04`/`_05` re-coloured, in a row and as a crowd of 30 | The owner's own find; the most-seen enemy in the game |
| 4 | **Coven acolyte** (H2), three bakes | The Host's new Hex grunt; proves the Creator on a human base |
| 5 | **Bound thrall** (H3) with pick and mask, and the **Cinder hurler** on its own body (H6), side by side | Two masked nomads that must not blur |
| 6 | **Shield guard** (P10) and **Halberd guard** (P11) in a line of four | The Frost garrison look; clean surfaces for tier VFX |
| 7 | **Legionary set** (H8, H9, H10) on a colourway that is not grey | The same, for the Tithe |
| 8 | **Ash witch** on the Witch_Female body beside today's black cut-out, in a player build | A visible bug on an elite |
| 9 | **Banner-bearer** with the pole standard beside the Bone Captain | The clearest shared-body fix |
| 10 | **Bell-bearer** and **Coffin-bearer** beside the Tomb-bearer | Three giants from one body, told apart by what they carry |
| 11 | **Tithe butcher** and **Quarry golem** at game scale beside the Fiend and the Slag Golem | Ironmaw's own enemies; the tone check on the pig |
| 12 | **The four Pale Lords' heads** on one body, at 2.4 m, beside a captain | Cheap, and it settles the Lord height question |

After these, one black-shape sheet per faction from camera C (B.4).

---

## Questions for the owner

1. **Coven on Hex, Tithe on Blood:** two armies inside the demon faction, with human acolytes and bound thralls
   as grunts. Yes, or should the Host stay all demons?
2. **Cinder Thrall A's red:** back to the shipped material (my pick), or keep a dark rust as the project's one
   exception?
3. **Lords at about 2.4 m** in place of 2.0 m?
4. **The round-35 reserve:** may shields, helmets and halberds be used now that tiers are marked by VFX?
5. **Field order:** Ironmaw first (my pick), or a Hex field first because Hex has only one field today?

## Owner answers (2026-12-05)

1. Coven on Hex, Tithe on Blood: **yes**.
2. Cinder Thrall A: **keep a dark rust** as the project's one exception.
3. Lords at about 2.4 m: **yes**.
4. Shields, helmets and halberds from the round-35 reserve: **use them now** (tiers are marked by VFX).
5. Field order: **Ironmaw first**.
Next: render all 12 mockups in section D.
