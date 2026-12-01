# Demon fields for the march (Fable, 2026-12-01)

**Design only: nothing is built and I rendered nothing.** Part names are real prefab names from `Assets/Synty`; I did
not measure the pieces. Steps are numbered 1–9 (code `Stage` 0–8). "Right" and "left" are the two options of a fork.

The problem: the Cinder Host (the demons) fights on the Pale Court's fields. Today step 2 right and step 7 right are
Host battles on Gallows Heath, step 3 right is a Host Lord on Gallows Heath, and when the Cinder Seat scene is not in
the build the Host falls back to Keep Terrace. Only the Cinder Seat is an open demon field.

## 1. Which steps are demon steps

| Step | Kind | Left | Right |
|---|---|---|---|
| 1 | Battle | Cold Harrow (Pale), fixed | |
| 2 | Battle | Keep Terrace (Pale) | **Scorchmoor (Host)** |
| 3 | Lord | Ysolde, Mirewake (Pale) | Brand the Reeve, Brandholt, on Gallows Heath (**now Pale Court**) |
| 4 | Battle | Blackfen (Pale) | **Cinderwick (Host)** |
| 5 | Battle | Rimewatch (Pale) | Graven Hollow (Pale) |
| 6 | Lord | Hrimgar, Hollowfane (Pale) | **Sanguis, the Cinder Seat (Host)** |
| 7 | Battle | Marrowgate (Pale) | **Ironmaw (Host)** |
| 8 | Lord | the last Lord (Pale), fixed | |
| 9 | Keep | The Pale Keep, fixed | |

- **Four demon options: 2, 4, 6, 7, always the right-hand road.** On the war-hide the right side of the road is the
  river side, and the Host holds the east bank. "Right is the demons' bank" is one thing to learn, once.
- **Brand the Reeve changes side.** He becomes a Pale Court Lord with a Pale guard. His body is already a human
  knight (`LordBlood`), a reeve is a hanging judge, and Gallows Heath is the hanging hill, so the heath finally fits
  its Lord. His Domain and reward do not change. This removes the only place where three demon steps could come in a
  row, which is what keeps the number of fields we need at three.
- **Step 5 stays Pale on both roads.** So the Host is never met more than twice in a row (6, then 7), and a run has
  at most four Host battles. A player can also avoid the Host completely; that is fine, it is their road.
- Today's step 7 right, "Scorchmoor", is renamed **Ironmaw**; the name Scorchmoor moves to step 2, where the burnt
  moor is.

## 2. The three ways to get a demon field

### (a) Open up Cinderwick: "Cinderwick Square"
- **Look:** the market square of the burning forge-town, widened to an open court about 60 m across. Soot cobbles
  with dim ember cracks, pale-gold pools of firelight. House shells stand in a ring behind a low rubble line, two in
  three alight. To the north the Great Forge: a furnace between two chimney stacks, its glare the landmark. Copper
  smoke-moon, indigo behind, far fog the existing `#3C1614`.
- **How:** not an edit of the March scene. A new open field on the Cinder Seat's field kit (`R35FieldKit`, same
  markers), dressed with the house shells, fires and forge that `MarchBuilder` already places for Cinderwick. The
  corridor scene stays as it is.
- **Cost: medium.** The layout and marker work is the Seat's again; the dressing exists.
- **Risk:** house shells are tall. They stand at least 14 m outside the fight area and nothing taller than a knee
  stands inside it (the Seat's camera rule). 95 fire systems in the street scene: the square takes far fewer.

### (b) Re-dress Gallows Heath: "Scorchmoor"
- **Look:** the same 70 × 70 m moor with its three low rises, after the Host burnt it. Night, not sunset.
  - Ground: char-dark plum soil (`#2C2532`) and mud brown, with islands of unburnt straw-gold grass and rust. Dim
    ember cracks on the rises only. The cart track stays. No heather.
  - Middle rise: the gallows tree is gone. In its place **two giant bone hands** (`SM_Env_Hell_Bone_Hand_L_01`,
    `_R_01`) reach out of the hill, scaled to the tree's height and footprint, with a carved circle between them
    (`SM_Env_Hell_Circle_01`). This is the landmark.
  - West rise: the gibbets become **black obelisks chained in pairs** (`SM_Env_Hell_Obelisk_01`–`05`,
    `SM_Env_Hell_Chains_01`–`06`).
  - East rise: the gallows become a ring of spikes and hell braziers (`SM_Env_Hell_Spikes_01`–`06`,
    `SM_Prop_Hell_Brazier_01/02`, `FX_Hell_Brazier_Fire_01`).
  - Edge: the dry-stone wall stays, broken in places, with basalt pushing through it (`SM_Env_Basalt_01`–`05`,
    `SM_Env_Hell_Rock_01`–`08`). The dead trees in the outer 8 m stay; a third of them burn (`FX_Fire_Small_*`).
  - Beyond the wall only: basalt cliffs (`SM_Env_Cliff_Basalt_01`–`04`), thin lines of lava (`SM_Env_Lava_Line_01`),
    chained floating rocks against the sky (`SM_Env_Hell_Floating_Rock_Chain_01`–`04`), the half-buried giant skull
    (`SM_Env_Hell_Bone_Skull_01`) on the northern skyline.
  - Air: `FX_Embers_01` drifting instead of the crows.
  - Light: lavender moon key as everywhere, a copper-ember horizon, indigo above, ember-plum fill turned up. Every
    point light is ember orange. Far fog copper-dark, never grey. Red stays reserved for elites, captains and Lords.
- **How:** a "scorched" switch in `HeathBuilder` that writes a second scene, `Battle_Scorchmoor.unity`. Same terrain,
  same markers, same blockers' positions (new shapes where a prop changed), so Core needs no new rules. Gallows
  Heath itself is untouched and stays Pale.
- **Cost: small**, medium if the ground painting needs a second pass.
- **Risk:** it could read as "the heath with a filter". It will not if the three rises change their props, the
  sky changes from sunset to night, and the bone hands are checked first in one still from the play camera. The Host
  is red and black, so the ground must stay dark and low in saturation with gold-lit pools; check that thralls
  read on it in that same still.

### (c) Build a new field: "The Chained Ring"
- **Look:** a round basalt court, 60 m across, black slabs with fine ember cracks. Obelisks in pairs round the edge,
  chained to each other across the sky with rocks hanging on the chains. On the north side the great chained ring
  the Host came through (`SM_Env_Hell_Ring_01/02`, `SM_Env_Hell_Ring_Chains_01/02`) with a cold violet glow inside
  it. Pillars (`SM_Env_Hell_Pillar_01`–`04`), `SM_Env_Hell_Ground_*` as the floor's rim, a kerb of spikes. The most
  "end of the world" picture we can make from owned parts.
- **How:** a new builder on the Seat's field kit.
- **Cost: large.** New layout, new ground, a landmark made of several big unmeasured pieces, a new light rig.
- **Risk:** it is close to the Cinder Seat in shape and colour (a dark round court with orange lines), so it buys
  less change per hour than (a) or (b).

## 3. My pick

1. **(b) Scorchmoor first.** Smallest cost, and it gives the hell kit (hands, obelisks, chains) its first use, so it
   is the most "demon" picture for the least work. It serves step 2, the player's first sight of the Host.
2. **(a) Cinderwick Square second.** A town on fire is a different picture from a burnt moor and from the forge
   court, and its dressing is already built. It serves step 4.
3. **(c) not now.** Hold it for after the march format is confirmed; it would become the fourth demon field.

## 4. How many, and which step uses which

**Three demon fields: the Cinder Seat (have), Scorchmoor (b), Cinderwick Square (a).** The only place two demon
steps touch is 6 then 7, so two fields would already satisfy "never the same demon field twice in a row"; three
means no demon field is seen twice within four steps.

| Step | Node | Field |
|---|---|---|
| 2 right | Scorchmoor | Scorchmoor |
| 4 right | Cinderwick | Cinderwick Square |
| 6 right | The Cinder Seat (Lord Sanguis) | The Cinder Seat |
| 7 right | Ironmaw | Cinderwick Square if the player did not fight there at step 4, otherwise Scorchmoor |

- The fork card's landmark line follows the field: "The bone hands", "The Great Forge", "Foundry court".
- **Until (a) is built:** step 4 right uses Scorchmoor and step 2 right becomes Pale (Gallows Heath), so the first
  build has demon steps 4, 6 and 7 on Scorchmoor, the Seat, Scorchmoor. No repeat in a row, and no demon on an
  undead field.
- **No Pale stand-in for a demon step, ever.** Today a build without the Cinder Seat scene sends the Host to Keep
  Terrace. The sandbox build must package every demon field; if one is missing, the node falls back to another demon
  field.

## 5. Small things that belong to "demon scenery"

- **The spawn warning.** The march marks every spawn with the grave crack (`spawn_grave`), so demons rise from
  graves. On a Host step the mark is the Host's own (`spawn_rift` exists in the library; check that it reads at
  1 s and is not an arrow or a ring of circles).
- **Per-scene colour tables.** `BodyLight.cs` and `BattleSky.cs` choose body light and sky tint by scene name. The
  new scenes need their own lines (start from the Cinder Seat's values).
- **Nothing written in the world.** No signs or planks naming the place. The landmark and the light say whose
  ground it is: ember orange and black stone are the Host's, green wightfire is the Court's. No wightfire, graves
  or Court banners on a demon field.
- **Colour check on each new field,** in a player build from the play camera: not grey, not washed out, thralls
  and the red elite marks both readable.

## 6. First steps for Codex

1. One still of Scorchmoor from the play camera with 20 thralls on it, beside the same view of Gallows Heath.
2. The route change in `MarchRun.Route` (§1 and the interim rule in §4), with Brand's node set to Pale Court.
3. Then Cinderwick Square, one still first.
