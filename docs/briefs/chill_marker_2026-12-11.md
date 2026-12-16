# Chill marker: new design brief (2026-12-11)

Creative brief for the coder. Design only: nothing in `Assets/` was changed to write this.

Owner note this answers: every Chilled foe shows a thin glowing cyan double ring under its feet; with the Rune of the
Still Winter the whole crowd gets it and the screen fills with plain circles. Replace it.

Path shorthand: `A1` = `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets`, `GFX` = `Assets/Gravemarch/FX`,
`Core` = `Assets/Gravemarch/Core/Scripts`.

## 1. What exists now (from the files)

**The double ring is not a Chill marker. It is the Frozen marker.** Chill itself has no visual at all today.

| Thing | Where | What it is |
|---|---|---|
| The two rings | Prefab `GFX/Sigil/FX_Sigil_frozen_crust.prefab`, library key `frozen_crust` in `Core/Resources/GMCoreLibrary.asset` | Layer `bind_waist`: flat ring at 1.0 m height, 1.15 m wide, turning 24 deg/s, material `GFX/Materials/Sigil_Frost_Ring_Medium_02_15.mat`. Layer `bind_feet`: ground decal ring, 1.5 m wide, turning -16 deg/s, material `GFX/Materials/Sigil_Frost_Ring_Medium_02_Ground_15.mat`. Both are the thin line-art mask `Ring_Medium_02`. From the gameplay camera the waist ring and the feet ring read as one double ring on the floor. |
| Who builds it | `GFX/Editor/GMFxBuild.cs`, `Sigil()`, lines 485-493 (comment: "frozen enemy: bound in two rime rings") | Change the builder, not only the prefab, or the next FX build brings the rings back. |
| Who plays it | `Core/Enemy.cs:885` `ApplyChill`, line 899: `FxPool.Play("frozen_crust", ..., BodyScale, 30f, follow)` when the stack reaches the freeze number | Held on the foe; stopped in `Enemy.TickHeld` (line 655) the moment Frozen ends, with no end effect. |
| Same system as the curse ring | `Enemy.mark` (curse, `curse_mark`) and `Enemy.crust` (ice) are the two "held" marks, same code path | The magenta curse ring is `GFX/Step8/FX_Sigil_Step8_curse_mark_original.prefab`. **Not touched by this brief.** |
| Freeze moment, more rings | Same place, lines 897-898: `frost_hit` (`GFX/Sigil/FX_Sigil_frost_hit.prefab`: a `Ring_Large_03` stamp + a cross + 6 spokes) and `frozen_snap` (`GFX/Sigil/FX_Sigil_frozen_snap.prefab`: a `Ring_Large_03` stamp at chest height) | Two more ring flashes per foe, every time it freezes. |
| Frost on the body | `Enemy.SetMat(.., frost)` + `Enemy.FrostAmount` (line 597), driven from `Core/Horde.cs:524-525`. Material `GFX/Materials/FrostSkin_Sigil.mat`, shader `GFX/Shaders/GMFxFrostSkin.shader` (our own shader, drawn as an extra copy of the foe's mesh; the Synty material underneath is untouched) | **Only while Frozen.** Fades in over 0.12 s. It is the "subtle" strength: 16% cold wash, light crust on up-facing faces, soft rim. So today the rings carry the Frozen read and the skin is a whisper. |

**Scaling today**

- With the Chill stack: **nothing.** Stacks 1 to 3 change only walking speed (`Horde.cs:588`: 13% slower per stack, floor 40%).
  The player cannot see a stack, or how near a foe is to Frozen.
- Frozen at 4 stacks (`DomainRules.FreezeStacks`), or 3 with Frost Dominion 3 (`DeepChill`). The stack resets to 0 on freeze.
  Chill lasts 3 s (+ Biting Cold) and is refreshed by each new stack.
- Frozen lasts 1.8 s (elite and captain 1.0 s, boss 0.6 s). Rings are a fixed size x `BodyScale` (1 for common foes; model
  height / 1.9 for captains, elites, bosses).
- Captains, elites, Wardens and Lords are often held one stack short of Frozen (`Techniques.ChillBelowFreeze`).

**Why Still Winter floods the screen:** it adds 1 Chill per second to every foe in 5 m. Each foe freezes about every
4 s for 1.8 s, so at any moment roughly a third to a half of the crowd wears the two rings, and each freeze adds two ring
stamps. 100 foes = 40+ double rings plus flashes.

## 2. How proven ARPGs show it (from play memory, not re-checked today)

- **Path of Exile:** a Chilled monster is tinted pale blue-white on its body; a Frozen one turns into a solid ice-coloured
  statue and stops moving. Ground is used only for areas (chilled ground patches).
- **Diablo IV:** Chill builds up as frost on the monster's model; at full it is encased and stops. No floor marker per monster.
- **Last Epoch:** Chilled is a cold tint on the body; Frozen is an ice-covered, motionless model.
- **Grim Dawn:** frozen monsters go icy white-blue and stop animating; slowed ones carry only a light frost.

All four put the status **on the body** and keep the **ground for areas**. That is exactly the split the owner asked for:
body = "this foe is Chilled", ground = "I am standing in Still Winter". None of them uses a ring per monster.

## 3. The concept: "Hoarfrost"

**One line:** cold shows on the foe itself. Each Chill stack lays more white-blue rime on its head and shoulders and lets it
spread down the body; at Frozen the whole body goes to ice, the foe stops, and jagged ice locks its feet. Nothing is drawn
on the ground for Chill. No rings anywhere.

**Why rime from the top, not frost creeping up the legs:** the camera looks down. In a crowd of 100 the legs are hidden
behind other foes; heads and shoulders are always visible. The owner's "rime on the foe that grows with stacks" idea is the
one that reads here. Frost up the legs was weighed and dropped for that reason. It also needs no new art and no new shader:
the existing FrostSkin shader already crusts up-facing surfaces first and spreads down as its threshold drops.

**Why it cannot be confused with Still Winter:** Still Winter is blue clear ice, flat on the floor, never on a foe
(`_BodyClip = 1`). Hoarfrost is white rime, only on foes, never on the floor.

### 3.1 Layer A: rime on the body (Chill stages)

Asset: `GFX/Materials/FrostSkin_Sigil.mat` + `GFX/Shaders/GMFxFrostSkin.shader`, as they are. All values go through the
property block `Enemy.FrostAmount` already sets. Show the overlay when `chill > 0 && Time.time < chillUntil`, not only when
Frozen (`Horde.cs:524`).

The stage is chosen by **how many stacks are missing to Frozen**, so it reads the same with the 3-stack Dominion rule.

| State | `_TopAt` (lower = more body covered) | Crust opacity | Cold wash | Rim | What the owner sees |
|---|---|---|---|---|---|
| 3 stacks short (Chill 1 of 4) | 1.05 | 0.70 | 0.04 | 0.15 | flecks of rime on the crown and shoulder tops |
| 2 short | 0.90 | 0.75 | 0.08 | 0.28 | head, shoulders and upper arms white |
| 1 short (next Chill freezes) | 0.75 | 0.80 | 0.12 | 0.40 | rime down to the chest and thighs, a cold edge light |
| Frozen | 0.45 | 0.90 | 0.26 | 0.65, `_RimAt` 0.55 | nearly the whole body is ice |

- `_Amount` stays 1 for the Chill stages (so `_TopAt` is the real threshold). Colours for every stage: crust `#E4F3FF`,
  crust shade `#9CC6EB`, wash `#C2E6FF`, rim `#C2EBFF`. Icy white-blue, hue 200 to 212. Never past 215: no violet.
- Not emissive, no bloom. It is frost, not a glow. This is the main fix for "glowing cyan".
- Stage change: blend the four numbers over 0.25 s. Chill running out: blend to zero over 0.4 s, then hide the overlay.
- Freeze: keep today's 0.12 s snap, from the foe's current stage to the Frozen row. Thaw: blend back over 0.3 s to whatever
  stage its stack now has (Still Winter keeps stacking during the freeze), not a one-frame pop.
- Chill stages cover **body renderers only** (`rends`), not weapons and props (`props`): the red weapon wind-up glow stays
  clean and the cost halves. Frozen covers everything, as today.
- Big foes (captain, elite, boss): same table. They sit at "1 short" for long spells; that is correct and useful.

### 3.2 Layer B: Frozen, without rings

Frozen stays distinct in three ways: the body is nearly all ice (row 4), the foe stops moving (already so), and its feet
are locked in ice.

| Piece | Asset | Build | Replaces |
|---|---|---|---|
| `ice_footing` (held) | Mesh `Assets/Hovl Studio/HSFiles/Models/IceSpikes2.fbx`, material `Assets/Synty/PolygonParticleFX/Materials/FX_Ice_02.mat` as shipped (Synty shader kept). Neither is used by any Gravemarch effect (checked by guid) | One mesh particle at the feet, about 0.9 m across and 0.45 m tall x `BodyScale`, random yaw, no spin. Grows 0 to 100% in 0.10 s with a small overshoot; on thaw sinks and shrinks in 0.2 s. It must stay below the knee. | both ring layers of `frozen_crust` |
| `freeze_chips` (one-shot) | Mesh `Assets/Hovl Studio/HSFiles/Models/HOVLCrystalPiese.fbx` (unused), same material | 5 chips, 0.08 to 0.14 m, thrown out from chest height at 1.5 to 3 m/s, gravity 5, life 0.5 s, tumble | the ring stamp of `frozen_snap` |
| Freeze flash | the skin itself | rim opacity 1.0 for the 0.12 s snap, then settle to 0.65 | the `frost_hit` call inside `ApplyChill` (drop that call only; `frost_hit` stays for Shatter and skills) |

I have not opened `IceSpikes2.fbx` or `FX_Ice_02.mat` in the editor. If the mesh is a long row of spikes rather than a
cluster, use `A1/Meshes/Crystal.mesh` (also unused), 5 copies leaning outward on a 0.3 m radius. If `FX_Ice_02` is not
white-blue, pick the look in the sandbox before building; do not edit the Synty material.

### 3.3 Layer C (optional, audition): cold breath on big foes

Only captains, elites and bosses, only at "1 short". Texture `A1/Textures/Shapes/Smoke11.png` (2 x 2 sheet of soft textured
puffs, unused), alpha-blended sprite, tint `#DCEFFF`, opacity 0.25. One puff every 0.9 s at head height, 0.25 m growing to
0.5 m, rising 0.3 m/s, life 0.7 s. Never on common foes: 150 puffing heads is noise. Cut it if it is not noticed.

### 3.4 Rules

- No ground layer for Chill. No rings, arcs, arrows, chevrons or icons over heads.
- The curse mark is untouched. A foe both Cursed and Chilled shows the magenta ring on the floor and rime on the body; the
  two never share a place.
- Still Winter's `bite` flower (0.72 s, cap 8 per pulse) stays as it is: it says "the rune just pulsed", the rime says
  "this foe is Chilled".
- Code touch points: `Horde.cs:524-525` (when the overlay shows, which stage), `Enemy.FrostAmount` (stage values and
  blending), `Enemy.ApplyChill` lines 897-899, `Enemy.TickHeld`, `GMFxBuild.Sigil()` 485-493 (rebuild `frozen_snap` and
  `frozen_crust` without `SM(RingL3)` / `SM(RingM2)`), pool warm-up in `Core/GM.cs:947`.
- The old ring materials stay on disk; other effects may use the same masks.

### 3.5 Cost at 150 Chilled foes

- The overlay is one extra skinned draw per body renderer (common foes have one), so about +150 draws. This is no more
  than 150 Frozen foes cost today, minus their weapons.
- Set the property block only when the stage changes or while blending. Today it is written every frame for every Frozen
  foe (`Horde.cs:525`); do not extend that to 150 Chilled foes.
- `ice_footing`: one opaque mesh per Frozen foe; raise the `frozen_crust` warm-up from 24 to 64. `freeze_chips`: at most
  12 new bursts per frame; the rest freeze silently.
- Measure with a 150-foe Still Winter soak before and after. If the frame cost rises by more than 1 ms, stop drawing the
  first stage (flecks) and keep the other two.

## 4. Fallback: "Rime underfoot"

Use only if the body rime cannot be read at the gameplay camera on small or dark foes in the audition. Layers B and C stay.
Layer A is replaced by one small textured frost patch that walks with the foe.

| Item | Value |
|---|---|
| Texture | `A1/Textures/Shapes/Splash12.png` (unused): a 2 x 2 sheet of broken, crumbly, irregular patches. Nothing round, nothing symmetric |
| Materials | `Chill_Crust_1..4` in `GFX/Redesign/Materials/`, shader `Gravemarch/FX/Ground` with `_BodyClip = 1`, one sheet cell each (tiling 0.5, 0.5 + offset). Colours edge `#8FB8D8`, mid `#D4E8F6`, core `#FFFFFF`. Not emissive |
| Mesh | `GFX/Meshes/M_DecalCube.asset` |
| Size by stage | 0.5 m, 0.7 m, 0.9 m x `BodyScale` (3 short, 2 short, 1 short); grows over 0.25 s on each stack |
| Look | opacity 0.55, random cell and random yaw per foe, **no spin, no pulse** |
| Frozen | patch hidden; the ice footing stands there instead |
| End | erode out over 0.4 s |

How it differs from Still Winter: white, opaque and crumbly against blue, clear and smooth; it sits under one foe and moves
with it. Its risk is the reason it is the fallback: 100 patches under a crowd can become "a bunch of blobs", and it adds 150
decals.

## 5. Sandbox audition: what the owner should see

Gameplay camera, Still Winter equipped, opening straight on this test.

1. **One foe, Chill added one stack at a time.** Rime flecks on its head and shoulders, then head and arms white, then
   white down to the chest. Each step is plainly more than the last. No ring, no glow, nothing on the floor.
2. **Fourth stack.** The body snaps to ice, a few chips fly, jagged ice grips its feet, it stops dead. After 1.8 s the ice
   at its feet sinks and the body goes back to light rime.
3. **Stand in 100+ foes with Still Winter.** The crowd whitens from the top, wave after wave freezes. The floor shows only
   the blue pond. No circles anywhere. Every foe's shape and weapon stay readable.
4. **Chilled next to Frozen next to clean foe**, side by side: three clearly different states at a glance.
5. **Cursed and Chilled foe:** magenta ring on the floor, rime on the body, both readable.
6. **Two fields:** a dark field and the snow field (Rimewatch). On snow the rime must still show on the foe; if it washes
   out, darken the crust shade before raising opacity.
7. **Elite held one stack short:** heavy rime and (if Layer C is in) slow breath, never frozen.

Checks the builder does before showing it: player-build screenshots at the gameplay camera with and without Still Winter,
full-res close-ups of one foe at each of the four states, the red weapon wind-up glow on a Chilled elite, and the 150-foe
soak numbers from 3.5.
