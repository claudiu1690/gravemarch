# Round 19 brief: weapon types (the weapon you hold is seen and felt)

Design brief only (Fable, 2026-11-20). Nothing here is built. Opus agents implement it after the owner picks the
open choices in section 8.

- **Why:** the owner watched the start-cut clip and saw no difference between the two swords: "i have no clue and
  still the player will not care. we need some weapon type animations for each weapon type."
- **Goal:** a weapon's type is its visible power. A new weapon changes how the hero stands, how he swings, the
  shape of the effect and what happens to the foes. Numbers stay on the card; the difference is on the screen.
- **Read for this brief:** `docs/briefs/r19_gear.md`, `docs/core_state_r19.md`, `docs/gear_parts_survey.md`,
  `docs/vfx_state_r17.md`, `docs/vfx_state_r18.md`, `docs/core_state_r15.md`, `docs/core_state_r17.md`,
  `GearTable.cs`, `Hero.cs` (`Resolve`), `Stats.cs`, and the folder lists of the owned animation packs.
- **`docs/weapon_anim_survey.md` had not landed when this was written.** Clip names below come from the folder
  lists only (nobody has looked at the motion yet). Section 6 has a table for the survey to fill.
- **Inference** marks my own reasoning. Every number in sections 1 and 3 is a starting number for the autotest,
  not a measured result. Measured numbers are quoted from `core_state_r19.md` and say so.
- No AI animation anywhere. Where owned clips do not cover a type, section 7 lists what to buy.

---

## 0. The short version

- **Four types now, one later:** sword (one hand), axe, mace, greatsword (two hands). Spear is designed here but
  built last, because no item and no seated model exist for it. Sword and shield is not in this round: there is
  no off-hand slot.
- **Each type owns one shape** that nobody else uses:

| Type | Shape on screen | What happens to foes | One-line fantasy |
|---|---|---|---|
| Sword | A thin, fast crescent; the heavy is a straight thrust | Critical hits | The duellist: quick and exact |
| Axe | A wide, ragged sweep that throws dark blood | They Bleed | The butcher: wide cuts that keep killing |
| Mace | No arc. A drop, then a ring on the ground | They stagger; the ground blow hits all around | The breaker: every blow stops them |
| Greatsword | A huge, slow half-ring; Cleave is a full turn | They are thrown back | The executioner: one swing clears the ground |
| Spear (later) | A long straight line | The first foe takes more | The line-holder: kills before they arrive |

- **The start cut stays in its numbers but stops being hidden.** The foe limit becomes a trait of the sword and
  is drawn: the sword's arc is narrowed to what it really hits. Crowd power now comes from changing type, which
  is the thing the player can see.
- **The first other weapon comes in battle 1, mid-fight:** the Warden's chest at 3:00 holds an axe. The hero
  picks it up, the stance changes and the next swing is a wide red sweep, in the same crowd he was just fighting
  with the sword. That is the before and after the clip could not show.

---

## 1. The types

How to read the tables:
- **Swing time** is against today's sword (x1.0 = today's light swing; bigger is slower).
- **Damage** is against today's sword blow (light 1.0, finisher 1.6, heavy 2.4 in `Hero.Resolve`).
- **Foes** is light / finisher / heavy. Item lines ("Foes per swing +1") add to all three, as built.
- **Hit-stop and shake today (from `Hero.cs`):** 0.035 s on a light blow, 0.06 s on a heavy, shake only on the
  heavy. Hit-stop fires once per swing that connects, never per foe. That rule stays for every type.
- Today's arcs: 130 degrees light, 180 finisher, 170 heavy; reach 2.3 / 2.6 / 2.9 m after the cut.

### 1.1 Sword (one hand): the start weapon

- **Fantasy:** a trained soldier's sidearm. Quick, exact, never off balance. It kills what is in front of it
  and nothing more.
- **Moveset:**
  - Combo: cut from the right, cut from the left, then a rising finisher. These are the three swings the hero
    has today (`k_atk4`, `k_atk3`, `k_atk2`), played a little faster.
  - Heavy: **a lunge and thrust** in a straight line, 3.4 m long and 0.9 m wide. It replaces today's big swing
    for this type. Kevin's `Attack1H01` was measured as a stab in round 15 (hand moves 1.86 m forward) and was
    dropped from the combo for that reason; here it is the right clip. The `sword_thrust` effect from round 15
    is built and unused.
  - Cleave (the card skill, every 3rd swing): **the flat sweep it is today.** For the sword, Cleave is the
    answer to its one weakness, so the card matters most on this type.
- **Numbers:**

| | Swing time | Damage | Reach | Arc | Foes |
|---|---|---|---|---|---|
| Light | x0.9 | 1.0 | 2.3 m | 100 degrees | 2 |
| Finisher | x0.9 | 1.6 | 2.6 m | 150 degrees | 3 |
| Heavy (thrust) | x1.0 | 2.4, and x1.5 more on the first foe | 3.4 m line | 0.9 m wide | 4 |

- **On-hit identity: critical hits.** The sword has +10% critical hit chance of its own. A critical hit shows:
  a second thin bright line across the foe and a short spark, plus the existing hit number style. The hero keeps
  full run speed while swinging (the other types slow him a little).
- **Effect shape:** a thin crescent, short-lived (about 0.25 s), drawn at the true 100 degrees. The thrust is a
  straight streak. Nothing on the ground.
- **Hit-stop and shake:** 0.03 s light, 0.05 s on the thrust. No shake on lights; the thrust gives the small
  shake the heavy has today. A critical hit adds 0.02 s.
- **Sound, later:** a short bright "shing" on the swing, a wet tick on the hit, a ring on a critical hit. High
  and quick. The thrust is one long scrape and a thud.

### 1.2 Axe

- **Fantasy:** a headsman's tool. It does not fence. It goes through the front rank and leaves them dying.
- **Moveset:**
  - Combo: a wide level sweep, a wide backhand sweep, then an overhead chop.
  - Heavy: **a two-step hew**: a long wind-up, then a chop straight down in front. Few foes, very high damage,
    and a blood burst on a kill.
  - Cleave becomes **the reaping sweep**: the widest cut in the game from one hand (200 degrees), and every foe
    it strikes Bleeds twice as hard.
- **Numbers:**

| | Swing time | Damage | Reach | Arc | Foes |
|---|---|---|---|---|---|
| Light | x1.15 | 1.15 | 2.4 m | 150 degrees | 4 |
| Finisher (chop) | x1.15 | 1.9 | 2.6 m | 90 degrees | 3 |
| Heavy (hew) | x1.3 | 3.0 | 2.8 m | 70 degrees | 3 |

- **On-hit identity: Bleed.** Every foe an axe strikes Bleeds for 15% of the hit over 3 s (`Enemy.ApplyBleed`
  exists; Margrave's Gauntlets already use it). Foes that die from Bleed drop where they stand a second after the
  hero has moved on, which reads as "the axe keeps killing".
- **Effect shape:** a wide, thick sweep with a ragged trailing edge, lower and flatter than the sword's. On a
  hit it throws a fan of dark blood along the swing direction. Bleeding foes drip a dark trail (small, ground
  level). The chop is a short vertical wedge with a blood burst.
- **Hit-stop and shake:** 0.045 s light, 0.07 s on the chop and the hew. A small shake on the finisher, a
  medium one on the hew.
- **Sound, later:** a low "whoosh" with weight, a chopping thunk like an axe into green wood, a wet spatter.

### 1.3 Mace (and warhammer looks)

- **Fantasy:** the weapon for things in armour. Nothing is cut. Things are stopped, broken and thrown down.
- **Moveset:**
  - Combo: a short cross blow, a backhand blow, then an **overhead smash into the ground**.
  - Heavy: **a two-handed overhead slam.** A bigger ring, and foes in it are knocked down for a moment.
  - Cleave becomes **the quake**: no sweep at all. The mace hits the ground and a ring runs out 3.2 m round
    the hero. Cleave's Shockwave mastery adds a second ring.
- **Numbers:**

| | Swing time | Damage | Reach | Arc | Foes |
|---|---|---|---|---|---|
| Light | x1.25 | 1.3 | 2.2 m | 80 degrees | 2 |
| Finisher (smash) | x1.25 | 2.0 on the blow | 2.4 m | 80 degrees | 2, then the ring |
| Heavy (slam) | x1.4 | 2.6 on the blow | 2.6 m | 80 degrees | 3, then the ring |

  - **The ring:** centred where the mace lands, radius 1.6 m (finisher) or 2.2 m (heavy), 40% of the blow to
    every foe in it, no limit. The Area stat makes it wider. This is the one sword stat Area touches.
- **On-hit identity: stagger.** Every foe a mace strikes directly stops for 0.4 s (cannot move or attack).
  Captains, elites, Wardens and lords do not stop; they take 15% more from the blow instead, so the mace is
  still the right tool for armour. Core must add the stop; no stagger exists on enemies today.
- **Effect shape:** **no crescent.** A short drop streak above the head, then on the ground: a dust ring that
  runs outward, a dark crack mark (the ground crack from the bone spikes is the model), a few stones. The light
  blows give a blunt burst at the foe, round, not a line. From above this is the only type that draws a circle.
- **Hit-stop and shake:** the longest. 0.05 s light, 0.09 s on the smash and the slam. A medium shake on the
  smash, the strongest shake on the slam. No shake on lights, or the camera never rests.
- **Sound, later:** almost no swing sound. A dull iron clang with a bone crack on the blow, a deep ground thud
  with gravel on the ring.

### 1.4 Greatsword (two hands)

- **Fantasy:** the champion's blade. Slow enough to be a decision, and when it lands the ground in front of the
  hero is empty.
- **Stance:** both hands on the grip, blade over the shoulder or low to the side. It is the only type whose
  standing and running silhouette differs from the others, so it reads before the first swing.
- **Moveset:**
  - Combo: a full sweep from the right, a full sweep back, then a **turn of the whole body** that cuts all the
    way round.
  - Heavy: a wind-up over the shoulder and one great diagonal cut, with a step forward.
  - Cleave becomes **the great turn**: 360 degrees at 3.8 m. Its capstone (every 2nd swing) makes the greatsword
    a turning storm, which is the "overpowered" end of this type.
- **Numbers:**

| | Swing time | Damage | Reach | Arc | Foes |
|---|---|---|---|---|---|
| Light | x1.5 | 1.7 | 3.1 m | 200 degrees | 5 |
| Finisher (turn) | x1.6 | 2.4 | 3.3 m | 360 degrees | 7 |
| Heavy | x1.8 | 3.6 | 3.6 m | 220 degrees | 8 |

- **On-hit identity: thrown back.** Every foe struck is pushed 1.2 m (horde enemies), so each swing opens a
  visible gap in the crowd. The price: the hero runs at 80% speed while swinging and the wind-up can be
  punished. Reach is the widest in the game.
- **Effect shape:** a broad, thick half-ring that lingers (about 0.5 s), with a dark after-smear behind the
  bright edge. The turn draws a full ring at chest height. The heavy adds a low dust wave along the cut.
- **Hit-stop and shake:** 0.05 s light, 0.07 s on the turn, 0.10 s on the heavy. A small shake on every swing
  that hits three or more, a strong one on the heavy.
- **Sound, later:** a long, low rush of air, then one heavy "chunk" for the whole swing rather than a tick per
  foe. The turn ends on a scrape of the blade.

### 1.5 Spear (designed, built last)

- **Fantasy:** the line-holder. It kills in a lane, before the crowd arrives.
- **Moveset:** thrust, thrust, then a sideways sweep of the shaft (wide, low damage, pushes back). Heavy: a
  running lunge that goes through a line of foes. Cleave becomes **the long sweep** (a half circle at 4.2 m).
- **Numbers:** swing time x1.0; damage 1.1; a line 3.8 m long and 0.8 m wide; 3 foes (heavy 5); the first foe
  in the line takes 25% more.
- **Effect shape:** a straight thin streak. Hovl's Prick prefabs are the candidates.
- **Why last:** none of the 40 items is a spear; round 18 found that spears and halberds sit sideways on the
  sword grip; and it needs its own two-hand seat. Kevin's four Polearm attacks and Polearm idle are owned, so no
  purchase blocks it.

### 1.6 What is not in this round

- **Sword and shield.** Shields seat on the forearm (the gear survey) and Kevin has two shield attacks and a
  block. But there is no off-hand slot in the six, and two attack clips are not a moveset. It is a good later
  type (block as its on-hit identity), after an animation purchase.
- **A two-handed warhammer.** The owned 2H clips are four sword swings. A maul on those would look like a
  greatsword. It needs its own clips (section 7).

### 1.7 The balance rule behind the numbers

Inference, for the autotest to hold the types to:
- **One foe (a lord, a Warden):** every type within 10% of the sword's damage per second. The sword leads by
  critical hits and by landing on-hit effects most often.
- **A crowd:** greatsword first, then axe, then mace, then sword, at the same rarity. The gap between first and
  last should be about 1.6x, not 3x.
- **Staying alive:** mace first (stagger), greatsword second (the push), sword third (speed), axe last.
- A quick check of the starting numbers on one foe (damage over swing time, light swings): sword 1.11 plus
  about 5% from its critical chance; axe 1.0 plus 15% Bleed; mace 1.04; greatsword 1.13. These are close enough
  to start from.

---

## 2. Build choices

### How a type meets the Domains (inference from `Stats.cs`: Blood = attack speed and life steal, Hex =
critical hits, Frost = Area and freeze, Bone = projectiles, Iron = damage taken)

| | Blood | Hex | Frost | Bone | Iron |
|---|---|---|---|---|---|
| Sword | **Best.** More swings means more life steal and more on-hit effects | **Best.** Its own critical chance stacks with Hex points | Fair | Weak link | Fair |
| Axe | **Best.** Bleed plus life steal; Margrave's Gauntlets stack a second Bleed | Good with critical damage (Headsman's Axe) | Good: Rimecleaver | Weak link | Fair |
| Mace | Fair | Weak link | **Best.** Area widens the ring; staggered foes stand in Hoarfrost | Good: ring kills feed Marrow Reliquary shards | **Best.** Stagger plus less damage taken |
| Greatsword | Attack speed covers its slowness | One huge critical hit | **Best.** Freeze the crowd, then one swing at +35% (Winter's Last Breath) | Weak link | **Best.** Ironoath Bulwark charges one great swing |

### Example builds

**Sword**
- **The Duellist (Hex).** Sword, Hexwright's Band, Black Verdict Signet, Witch-Hunter's Hood. Critical chance
  climbs fast (10% base + 10% sword + Hex points + gear). Each critical hit Curses (the Signet). Witchmark jumps
  one more. Kills lords fastest; needs Cleave or Grave Circle for crowds.
- **The Leech (Blood).** Sanguine Falchion (attack speed and life steal), Butcher's Gloves, Tithe-Collector's
  Circlet. The fastest swings in the game, each one healing. Stands in the crowd and outlasts it. Red Harvest
  fills fast from kills.
- **The Oathbreaker.** Oathbreaker, with the Sigil. After the Sigil, the next swings hit every foe in reach for
  double damage. On the type with the smallest foe limit, that is the largest jump any relic gives, and it is
  seen: the thin crescent turns into a full wide arc for those swings.

**Axe**
- **The Headsman (Hex).** Headsman's Axe, Hexwright's Band, Hexbinder Wraps. Few, heavy blows with very high
  critical damage; the hew on a critical hit is the biggest single blow a one-hand weapon has.
- **The Red Butcher (Blood).** Any axe, Margrave's Gauntlets (the finisher Bleeds again), Leech-Knight's
  Cuirass, Red Harvest. The crowd bleeds out behind the hero while he heals from it. The "overpowered" axe
  build: watch it in balance.
- **The Rimecleaver (Frost).** Rimecleaver, Rimewatch Helm, Hoarfrost Locket. Wide sweeps over chilled foes;
  Hoarfrost holds them in the arc.

**Mace**
- **The Ossuary (Bone).** Ossuary Mace, Marrow Reliquary, Gravedigger's Gauntlets. The ring kills many weak
  foes at once, each kill can throw a shard, and the mace's projectile damage line feeds the shards.
- **The Quake (Frost).** A mace, Rimewatch Hauberk, Frostbitten Grips, Rimestriders: Area on every piece. The
  ring grows until the smash is a small Sigil. Staggered foes stay in Hoarfrost and freeze.
- **The Wall (Iron).** A mace, Gallowgate Plate, Colossus Heart, Bulwark. The front rank is always stopped, so
  little reaches the hero. Slow to kill, very hard to kill. The safe build for a hard tier.

**Greatsword**
- **The Champion (Iron).** Champion's Greatblade (the heavy hits every foe in reach), Ironoath Bulwark (a hard
  blow taken charges the next swing), Gallowgate Greathelm. Take a hit, answer with one swing that empties the
  screen in front.
- **The Long Winter's edge (Frost).** A greatsword, Winter's Last Breath, Rimewatch Helm. Roll through the
  pack to chill it, turn, and cut frozen foes at +35%. The roll becomes the wind-up.
- **The Marshal (Blood and Iron).** A greatsword, Marshal's Vambraces (attack speed and longer Cleave),
  Butcher's Gloves. Attack speed removes the weakness; Cleave's capstone makes every 2nd swing the great turn.

### The chase by hour, for weapons only (the gear brief's table still holds)
| Hour | What the player has and wants |
|---|---|
| 1 | The start sword, then an axe at 3:00 of battle 1. A mace offered by battle 4. The Champion's Greatblade from the Pale champion: the first two-handed weapon and the first time the hero stands differently |
| 10 | One favourite type at Lordly with its gold-edged arc. A second type in the stash for another Domain pair. Oathbreaker from the Hex lord |
| 50 | An Ancient weapon whose trail burns in its Domain colour. Every type owned at Lordly, so the weapon is chosen for the province: mace against armoured champions, greatsword for horde provinces |
| 100 | Ancient of all seven weapons; an off-meta clear (a sword-only top tier) |

---

## 3. The start, and what happens to the start cut

### What the bare hero has
- The plain short sword (`sword_A`), with the sword moveset of 1.1: thin quick cuts, the thrust as the heavy,
  critical hits that show. It already has a character (fast and exact). It is modest because it only ever kills
  what is right in front.

### The first other weapon: battle 1, 3:00, mid-fight
- **Change to the fixed first battle:** the Warden's chest holds **Headsman's Axe, Worn**, not the helm. The
  result screen offers helm, armour or gloves (choose one).
- The weapon slot is empty on a new save, so the built rule applies: the piece goes onto the hero at once. The
  stance changes, the next swing is a wide sweep with blood, and foes bleed. Act 2's bigger crowd arrives right
  then, so the new weapon is needed as it lands.
- Add to the pickup notice a second line for a first weapon of a new type: "Axe. Wide cuts. Foes it strikes
  Bleed." (2.5 s, the existing notice).
- **Then:** the first Treasure vault on map 1 always includes a mace (Ossuary Mace) among its three. The Pale
  champion's relic is the Champion's Greatblade (already so in `GearTable`). So all four types are seen inside
  map 1, in the order one hand, one hand, one hand, two hands.
- If the Warden is still standing at 6:00, the chest piece is paid at the win (built in round 19); the axe then
  arrives on the result screen and is on the hero in battle 2.

### The start cut: keep the numbers, stop hiding them
What was measured (`core_state_r19.md`, Cold Harrow, seed 1): the old sword hit 2.33 foes per swing; the cut
sword hits 1.61. The cut did its job on power (the first 3-kill swing moved from 0:05 to 1:12). The owner could
not see it, because both swords draw the same 130-degree arc and only a counter differs.

Three options:

| | What it means | For | Against |
|---|---|---|---|
| Keep as built | Limit 2, arc drawn 130 degrees | No work | The owner's note stands: invisible, nobody cares |
| Remove the limit | Back to round 18 | Simple | Map 1 holds all the fun again (the owner's earlier note) |
| **Make it the sword's trait (recommended)** | The limit stays at 2 / 3 / 4 for the sword, and the sword's arc is drawn and resolved at 100 degrees, so the effect shows what is hit. Other types get their own limits and shapes | The power curve the owner approved is untouched; the difference is now a shape | The sword must still feel good alone for 3 minutes |

Why keep a limit at all (inference):
- It is what makes the types differ in a dense crowd. Without it, five arcs of slightly different width all
  kill everything in reach, and the owner's note returns one level up.
- Item lines "Foes per swing +1" are built, budgeted (2 points) and on five of the seven weapons. They keep
  working, and now each +1 also widens the drawn arc by 12 degrees, so a better sword visibly cuts wider.
- Three relics are written around it (Oathbreaker, Champion's Greatblade). They keep their meaning.

What changes from the approved cut:
- The sword's light arc: 130 to 100 degrees (finisher 180 to 150). Its swing time: x0.9. Net sword output
  should stay near the measured 1.6 foes per swing times a slightly faster swing; the autotest confirms.
- "Foes per swing" on the Build Sheet stays, with the type's numbers.
- The guaranteed crowd-skill offer up to level 5 (round 19) stays. The sword hero still needs it.
- `-oldstart` stays as the comparison flag; add `-oldweapons` (every weapon uses the sword moveset, today's
  behaviour).

**The owner's test for this:** one clip, same battle, same seed, the same 12 seconds before and after 3:00:
sword, then axe. If the owner cannot tell without being told, the brief has failed and the shapes get louder.

---

## 4. Readability in a crowd of 100

The game camera is high and far (the war-table view: pitch 50, about 19 m). At that size a sword and an axe
model differ by a few pixels. So the type is carried by four things, in this order:

1. **The effect's shape on the ground plane.** One shape per type and no sharing:
   - sword: thin crescent, 100 degrees, gone in a quarter second;
   - axe: wide ragged sweep with a dark red fan;
   - mace: a ring on the ground, no crescent at all;
   - greatsword: a thick half-ring that lingers, or a full ring;
   - spear: a straight line.
   A still frame in black and white must still tell the five apart.
2. **The rhythm.** Sword: tick-tick-tick. Axe: sweep, sweep, chop. Mace: thud, thud, slam with the camera.
   Greatsword: a long breath, then one great cut. Swing time differs by up to 1.7x between sword and
   greatsword, which the eye reads even with effects off.
3. **What the crowd does.** Sword: two foes fall. Axe: a row keeps dying after the hero has turned. Mace: the
   front rank stops and a ring of them falls. Greatsword: a hole opens in the crowd.
4. **The hero's silhouette.** The greatsword changes the standing and running pose. Axe and mace heads are
   scaled up about 15% so the head reads from 19 m (test; Synty props are chunky already). The hafted grip from
   the gear survey (`SeatHafted`) keeps the head forward.

Rules for the FX lane:
- **Draw the true hit shape.** Arc angle and reach of the effect equal the resolve numbers, always, including
  gear's reach and foe lines. If it is drawn, it hits.
- Swing arcs sit at chest height above the crowd (today 1.05 m); the mace's ring and the cracks sit on the
  ground under it. The two layers never fight.
- **Budget per swing:** one arc or ring, at most 6 hit marks (the nearest foes), no light, no shadow, shared
  materials, pooled. The greatsword swinging every 2nd swing with Cleave is the worst case; measure it at 110
  alive as in round 17.
- Rarity may change colour, edge and trail. It may never change the shape.
- Keep the round 5b lesson: the owner called the first arcs "a bit over the top". Opacity and brightness stay
  at today's level for the sword; the bigger types get size and time, not more glow.
- Hero effects stay in the steel and ember family; the enemy ranks keep bone white, violet and red copper for
  their weapon trims (round 18). An Ancient Hex trail is the one clash (violet against elite violet): make the
  Hex trail the dark violet-black of the Hex cloth, not the elites' bright violet.

**The proof shot:** a 2 x 2 sheet (later 5 across) from the game camera, 100 foes, each type mid-swing, no
captions, plus the same sheet in black and white. The owner names the types from the sheet.

---

## 5. Mapping to the 40 items

### The seven weapons (`GearTable.cs`)

| Item | Type | Look family (as built) | Notes |
|---|---|---|---|
| (bare hero) | Sword | `sword_A` short sword | |
| Marshal's Longsword (Iron) | Sword | `sword_B` arming sword, 1.06 m | Its foe and reach lines make it the "wide" sword |
| Sanguine Falchion (Blood) | Sword | `sword_C` black longsword, 1.54 m | The fast sword. The model is long for a falchion; it works in one hand in the swing check |
| Oathbreaker (relic, Hex lord) | Sword | `sword_R`, 1.51 m | Kept one-handed on purpose: its signature is strongest on the type with the smallest limit |
| Headsman's Axe (Hex) | Axe | `axe_B` bearded | The fixed first weapon |
| Rimecleaver (Frost) | Axe | `cleaver_A` | A cleaver swings as an axe |
| Ossuary Mace (Bone) | Mace | `mace_B` flanged | The only mace: see the open choice below |
| Champion's Greatblade (relic, Pale champion) | Greatsword | `sword_D` ember-veined, 1.41 m | The only greatsword. Its icon id in the table is "hammer": the UI lane should give it a sword icon. Scale the model to about 1.6 m so two hands read |

- **Counts: sword 3, axe 2, mace 1, greatsword 1, spear 0.** That is thin for mace and greatsword, and the
  greatsword exists only as a relic. Section 8 asks the owner whether to add weapons.
- **Item lines keep working as written.** "Foes per swing" and "Reach" add to the type's base. No item needs a
  new line. The relic signatures already fit: the Champion's Greatblade's heavy has no limit (8 becomes all);
  Oathbreaker removes the sword's limit for a few swings.
- **Other gear that touches swings:** Margrave's Gauntlets (the finisher Bleeds) works on every type and stacks
  with the axe's own Bleed. Marshal's Vambraces (Cleave reach) applies to each type's Cleave form.
- **The card's type line** (plain text, under the name, on every weapon):
  - "Sword. Fast cuts. Strikes 2 foes. More critical hits."
  - "Axe. Wide cuts. Strikes 4 foes. They Bleed."
  - "Mace. Heavy blows. Foes stop when struck. The third blow hits all around."
  - "Greatsword. Two hands. Slow, wide swings. Strikes 5 foes and throws them back."
  The number in the line is the live one (with the item's own foe line added).

### What rarity does to the effect

Rarity changes the colour and edge of the swing, never its shape. It follows the rarity language of the cards
and of the hero's gear finishes (the gear survey, section 5).

| Rarity | The swing | On a hit | The weapon in hand (as built) |
|---|---|---|---|
| Worn | Dull grey, thin, half as opaque as today. Almost just moved air | A small grey puff or a dark fleck | No change (weapon atlases are not recoloured) |
| Tempered | Clean bright steel with a crisp leading edge: today's steel arc | A short white spark | No change |
| Lordly | Steel with a thin ember-gold leading edge | Spark plus two or three embers | No change |
| Ancient | The trail's body takes the item's Domain colour, darkened; the leading edge stays pale. A short trail follows the blade itself between swings | A Domain-coloured mark: frost splinters, dark blood, violet-black smoke, bone chips, steel-blue sparks | The glowing edge trim in the Domain colour (built) |

- **A change to today:** the finisher and the heavy are drawn in gold now (`SlashGold`). Gold becomes the mark
  of Lordly only. Big swings get size, thickness and time instead.
- Domain colours are the cloth colours already agreed: Frost icy blue, Blood dark madder, Hex violet-black,
  Bone ivory, Iron steel blue. Muted. Round 15 found Hovl's Sword Slash 7 keeps its own magenta whatever the
  tint and reads candy: any prefab that ignores tint is out.
- The mace's ring follows the same table: grey dust; clean dust with a pale shock line; an ember line; a
  Domain-coloured line with Domain marks.
- **Inference:** weapons do not change in the hand below Ancient, so on weapons the swing colour is the only
  rarity signal in battle. That makes this table worth building even at Worn.

---

## 6. Build plan for Opus

Owned material found in the folders (to be confirmed by `docs/weapon_anim_survey.md`):
- **Kevin Iglesias Human Animations:** `Attack1H01` to `05` (left and right hand), `Attack2H01` to `04`,
  `CombatIdle2H01`, `CombatEnter2H01`, `Parry2H01`, `AttackPolearm01` to `04`, `CombatIdlePolearm01`,
  `AttackShield01` and `02`, `BlockShield01`, `AttackDW01` and `02`, `ThrowSpear01` and `02`. Also a `Work`
  folder (Chopping, and more) whose overhead strikes may serve the axe chop and the mace smash.
- **Synty Animation Sword Combat:** `LightCombo01A/B/C`, `HeavyCombo01A/B/C`, `HeavyFlourish01`, `HeavyStab01`,
  `LightFencing01`, `LightLeaping01`, each with and without root motion; blocks, parries, dodges, hit reactions.
- **Hovl Sword slash VFX:** Sword Slash 1 to 17, Prick 1 to 5, Slash wave, Sword Slash mirror, Combos 1 to 9.
  In use today: Sword Slash 10 (`k_slash`), `k_wave` for Cleave. Plus All In 1 Vfx Toolkit and the lane's own
  shaders (the bone spikes' ground crack, `Gravemarch/FX/Trim`).

### The table the survey must fill (first guesses, not checked against the motion)

| Type | Move | First-guess clip | Fallback | Needs |
|---|---|---|---|---|
| Sword | Combo 1, 2, 3 | Kevin `Attack1H04`, `03`, `02` (today's) | Synty `LightCombo01A/B/C` if cleaner | Speed x1.1 |
| Sword | Heavy thrust | Kevin `Attack1H01` (measured: a stab) | Synty `HeavyStab01` or `LightFencing01` | The `sword_thrust` effect |
| Axe | Sweep, backhand | Synty `HeavyCombo01A`, `01B` if they are wide level swings | Kevin 1H clips slowed, with a longer wind-up | Hafted grip check |
| Axe | Chop (finisher), hew (heavy) | Kevin `Attack1H05` (today's heavy) or a `Work/Chopping` clip | Synty `HeavyCombo01C` | Must end pointing down |
| Mace | Cross blow, backhand | Kevin 1H clips not used by the sword | Shared with the axe at another speed | |
| Mace | Smash, slam | A `Work` overhead clip, or Synty `LightLeaping01` for the slam | Kevin `Attack1H05` | Hit frame = the ground contact |
| Greatsword | Sweep, sweep, turn | Kevin `Attack2H01`, `02`, `03` | Synty `HeavyCombo01A/B/C` if those are two-handed | A turn clip is the likely gap |
| Greatsword | Heavy | Kevin `Attack2H04` | Synty `HeavyFlourish01` | |
| Greatsword | Stance | Kevin `CombatIdle2H01`, upper body over the run | | Left-hand grip (below) |
| Spear | Thrusts, sweep, lunge | Kevin `AttackPolearm01` to `04` | | A two-hand seat |

For each clip the survey should give: the hand's path on the hit frame (as round 15's `SwingShape` did: forward,
sideways, down), the hit time, whether it works on the upper-body layer while running (round 15's rule: the hero
is never rooted), and the lowest point of each weapon family in it (as `swing_check.txt` did).

**The honest risk:** axe, mace and sword all draw from the same handful of one-hand clips. With owned clips
alone they will differ in rhythm, effect and crowd reaction more than in body motion. If the owner looks at the
phase 2 clip and says the bodies look the same, the fix is the purchase in section 7, not more tuning.

### Phases

**Phase 0. Map the survey (half a day; Core and Looks).**
- Fill the table above from `docs/weapon_anim_survey.md`. Mark each row "owned and good", "owned, weak" or
  "missing". Send the "weak" and "missing" rows to the owner with section 7.

**Phase 1. Types as data, and the sword (Core).**
- `enum WeaponType { Sword, Axe, Mace, Greatsword, Spear }` and one data table per type: combo clips, heavy
  clip, Cleave form, swing times, damage, reach, arc or line or ring, foe limits, hit-stop, shake, move speed
  while swinging, effect keys, the on-hit rule.
- `GearTable`: each weapon item names its type. `Stats.FoesPerSwing` and `SwingReach` read the type.
  `Hero.Resolve` reads the table instead of the constants. `Skills.Arc` gains the line and ring shapes if it
  lacks them.
- The sword's new numbers and the thrust heavy. Flags: `-oldweapons`, and `-weapon <type>` to force a type.
- Contract (additive): `GearView.weaponType` and `typeLine`; the notice's second line.
- Autotest lines per battle: type, swings, foes per swing, damage per second on the Warden, kills per minute.
- **Done when:** the bare sword plays the new moveset, `-oldweapons` restores today, autotest clean.

**Phase 2. Axe and mace, effects, the first clip (Core, FX).**
- Axe and mace movesets from the owned one-hand clips. Bleed on axe hits. The stagger on enemies (new) and the
  ring for the mace.
- FX: the four shapes of section 4 at the Tempered finish only: thin crescent, ragged sweep with blood fan,
  drop and ground ring, plus the hit marks. One new shake level if the slam needs it.
- Weapon swap in battle (the Warden's chest): moveset, stance and effects change on pickup.
- **Owner check:** (a) the proof sheet of section 4; (b) the clip of section 3 (sword, then axe, at 3:00).
  Stop here for a yes before phase 3.

**Phase 3. Greatsword (Looks, Core, FX).**
- A two-hand seat for `sword_D` scaled to about 1.6 m; the left hand held on the grip (a two-bone IK on the
  left arm to a grip point on the weapon; no new clips). The 2H stance over the run on the upper-body layer.
- Kevin's 2H clips as the moveset; the push on hit; 80% move speed while swinging.
- FX: the thick half-ring, the full ring for the turn, the dust wave.
- Repeat the swing checks of the gear survey (ground, legs, torso) for the two-hand pose.
- **Owner check:** a clip of the Pale champion falling and the first greatsword battle.

**Phase 4. Rarity finishes, Cleave forms, text (FX, Core, UI).**
- The four finishes of section 5 on all shapes; the Ancient blade trail; gold removed from big swings.
- Cleave reads the type: sweep, reaping sweep, quake, great turn. The Cleave card shows one line for the worn
  type ("With an axe: a wider cut, and foes Bleed twice as hard").
- UI: the type line on weapon cards, in the Armoury and on the Spoils cards; a type word on the ledger.

**Phase 5. The start and the balance pass (Core).**
- The fixed first battle: axe in the Warden's chest; helm, armour or gloves at the end; a mace in the first
  vault.
- Autotest, three seeds each, tier 1 and tier 2: each type at Worn and at Tempered. Targets: the rule in 1.7;
  bare sword still inside the round 19 result (won, lowest health 25 to 50% on the hard seed); no type wins
  Cold Harrow with more than 90% health at Worn.
- Frame time at 110 alive with the greatsword and Cleave's capstone.

**Phase 6, optional. Spear.** A two-hand polearm seat, Kevin's Polearm clips, the line shape, and two spear
items if the owner adds weapons.

**Sound** is not in these phases. The notes in section 1 are for the audio pass.

---

## 7. Needs purchase (never AI animation)

Decide after phase 0, when the survey says which rows are weak. What each type ideally has, and what is likely
missing from owned packs:

| Type | Ideal clips | Likely owned | Likely gap to buy |
|---|---|---|---|
| Sword | 3 light cuts, 1 thrust, 1 lunge; all usable on the upper body while running | All (Kevin 1H, Synty Sword Combat) | Nothing |
| Axe | 2 wide level sweeps with the body turning into them, 1 overhead chop, 1 two-step hew with a long wind-up; an idle with the axe head low | Partly (shared 1H clips, maybe a chopping clip) | **A one-hand axe set**: sweeps and overhead chops made for a head-heavy weapon |
| Mace | 2 short cross blows, 1 overhead smash that ends on the ground, 1 two-handed slam with a recovery; a hit reaction for staggered enemies | Partly (shared 1H clips, maybe a work clip) | **A one-hand mace or hammer set** with ground-contact smashes. Often sold together with axes |
| Greatsword | 2 wide sweeps, **1 full 360 turn**, 1 overhead or diagonal heavy with a step, a 2H idle, 2H run and walk, a 2H roll exit | 4 attacks and an idle (Kevin 2H) | **A greatsword set** with a spin and 2H locomotion, if the upper-body stance over the run looks wrong |
| Spear | 2 thrusts, 1 shaft sweep, 1 running lunge, idle, run | 4 attacks and an idle (Kevin Polearm) | Probably nothing for a first version |
| Two-handed warhammer (not planned) | 2 swings, 1 overhead slam, 1 spin, idle, run | None | A 2H hammer or great-axe set |
| Sword and shield (not planned) | 3 cuts with the shield arm held, a shield bash, block and block-hit, shield idle and run | 2 attacks and a block (Kevin Shield) | A sword and shield set |

- **Priority if only one thing is bought:** the one-hand axe and mace set. Those two types share clips with the
  sword today, and they are the two the owner named.
- What to check on any store page before buying: Humanoid rig (retargets to the Sidekick hero), in-place
  versions (the hero is moved by code), mocap or hand-keyed (not AI), clip list includes the exact moves above.
- Also needed from enemies for the mace: a short stagger reaction. Synty Sword Combat has `Hit_*_Stagger`
  clips for humanoids; horde enemies can use a freeze of their walk plus a small push instead (no clip).
- No pack is named here because none has been checked. Naming and pricing them is a small research task for
  after phase 0, and the purchase is the owner's yes.

---

## 8. Open choices for the owner

**1. How many types in this round?**
- A. Four: sword, axe, mace, greatsword. Spear later.
- B. Three one-hand types only; the greatsword after an animation purchase.
- C. Five now, with the spear.
- **Recommendation: A.** The greatsword is the type that changes the hero's whole stance, and its clips are
  owned.

**2. The start cut.**
- A. Keep the numbers; make the limit the sword's trait and draw the arc at its true width (section 3).
- B. Remove the limit; every type differs only by shape and speed.
- **Recommendation: A.**

**3. The first new weapon.**
- A. Battle 1, the Warden's chest at 3:00: an axe, on the hero at once, mid-fight.
- B. Battle 1's result screen: choose one of axe, mace, sword.
- C. Leave it to the loot rolls.
- **Recommendation: A.** It is the only option where the player feels the before and the after in one fight.

**4. More weapons than the seven?** Mace and greatsword have one item each, and the greatsword is relic-only.
- A. Keep 40 items. Fewer choices for those two types.
- B. Add two: a second mace (a warhammer look, `mace_C` or `mace_D`) and a non-relic greatsword. The ledger
  becomes 42.
- C. Add four, with two spears, when the spear is built: 44.
- **Recommendation: B now, C if the spear is built.** A type with one item is not a type the player can chase.

**5. Oathbreaker: one hand or two?**
- A. One hand (a sword). Its signature is the biggest change on the smallest foe limit.
- B. Two hands. The lord's blade looks grander, and the greatsword gets a second item.
- **Recommendation: A, and B only if choice 4 is A.**

**6. Buy the axe and mace animation set before phase 2, or try owned clips first?**
- **Recommendation: try owned clips first.** Phase 2's clip costs about a day and shows whether rhythm, effect
  and crowd reaction are enough. If the bodies still look alike, buy then.

---

## 9. What this changes in approved or built work

- `r19_gear.md` section 5 said weapons are "one-hand swords, axes, maces and cleavers only". The greatsword
  adds a two-hand seat.
- The fixed first battle changes (helm in the chest becomes an axe; the helm moves to the result screen).
- The sword's light arc narrows from 130 to 100 degrees; gold no longer marks the finisher and heavy.
- Enemies gain a stagger. Area gains one sword use (the mace's ring).
- Nothing changes in: rarities, budgets, item lines, drop odds, tiers, the stash, tempering, the six slots.
