# Rune of the Still Winter: new effect brief (2026-12-11)

Creative brief for the coder. Design only: nothing in `Assets/` was changed to write this.

Owner note this answers: "rune of the still winter.. the vfx for this is really bad. i think this was not redone."

Rune (unchanged, `Core/Scripts/Runes/RuneBook.cs:33`, numbers in `RuneHooks.cs:12`): stand still 0.5 s, then the area grows
from 2.5 m to 5 m over 2 s and stays while the hero stands. Foes inside gain 1 Chill every 1 s (first pulse at the start).
Moving ends it at once.

Path shorthand: `A1` = `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets`, `GFX` = `Assets/Gravemarch/FX`.

## 1. What is wrong today (from the files)

The owner is right: it was never redone. `RuneCatalogue.asset` entry `stillwinter` points at
`GFX/Brushwork/FX_Brushwork_frozen_crust.prefab` (layers `rime` + `spikes`), drawn by `RuneEffects.StillWinter`.

| Fault | Where | Why it reads badly |
|---|---|---|
| Borrowed art from a rejected style | `FX_Brushwork_frozen_crust` is the ice crust of a **frozen enemy**, from the Brushwork direction the owner turned down on 2026-11-18 (`GFX/README.md`: kept "only as the rejected comparisons") | Cartoon white puffs with a blue ink outline and paint spikes. Wrong style, and it says "frozen foe", not "the ground is freezing". |
| Five fixed spokes | `frostAngles = 12, 78, 157, 239, 308`; one copy of the prefab per spoke | A five-armed star, the same every time. Most of the 5 m area is empty, so the size of the rune cannot be read. |
| Stretched, not grown | Each copy is scaled `0.34 x 0.18 x (0.54 x length)` and re-scaled every frame; each copy emits one burst of 7 puffs + 4 spikes and nothing after | The sprites are smeared along the spoke. Nothing is born at the front, so nothing creeps: the same blobs just get longer. |
| No end | `StopWinter` calls `RuneLease.Stop`, which recycles at once | The frost pops off in one frame when the hero steps. |
| No foe feedback | `foe.ApplyChill(1)` only shows an effect when a foe reaches the freeze threshold | The player cannot see the one-per-second Chill. |

(The two candidates shot on 2026-12-08, `Logs/sheets/20261208_153049/rune_effects/still_winter.a_*` and `.b_*`, were a Sigil
ring with a triangle and a thin ring with the same cartoon puffs. Neither is reused here.)

## 2. The concept: "The Stilled Pond"

**One line:** while the hero stands, the ground under them freezes over like a pond: a sheet of clear blue ice creeps out in
uneven tongues, frost ferns grow along its edge, and ice dust hangs motionless in the air. Step, and it is gone.

**Why it is different from every other Frost effect:** it is the only one where **nothing moves**. Winter's Breath is a white
fog front blown out in 0.3 s over a cracked white floor; Rime Wake is a white band left behind a blade with breath rising;
Hoarfrost Field is a drawn Sigil zone with falling snow; Rime Stomp throws tongues; Shatterblow raises solid ice. Those are
white, fast and thrown. This one is **blue, slow and flat**: clear ice, not snow, and the motes hang instead of falling.

No ring, no spokes, no lines. The edge of the area is the uneven edge of the ice. Everything on the ground is painted with
`Gravemarch/FX/Ground` (shader `GFX/Shaders/GMFxGround.shader`) with `_BodyClip = 1`, so it is drawn on the floor only and never
over a foe.

**Fallback, "Hoarfrost Garden":** if the ice sheet reads as a puddle or a blob in the audition, drop the sheet and let the frost
ferns alone carry the area (section 4). Same motion, same foe tick, same end.

## 3. Build (primary)

One looping prefab, `GFX/Redesign/Resources/VfxRedesign/still_winter.prefab`, placed at the hero's feet on the ground, scale 1,
no tint. Repoint the `stillwinter` catalogue entry to it (scale 1,1,1, `visibleLayers` empty, pigment Authored). It needs one
small driver that takes the radius `RuneHooks.Tick` already computes each frame, plus a `Release()` that plays the end and
then recycles. Give each activation one random yaw for the whole prefab so it never looks the same twice.

New materials, made the same way as `Breath_Rime` (`GroundMaterial(...)` / `Sprite(...)` in `Core/Editor/VfxRedesignBake.cs`),
saved in `GFX/Redesign/Materials/`. None of these textures is used by another Gravemarch effect (checked by guid).

| Material | Texture | Colours (edge / mid / core) | Soft, noise |
|---|---|---|---|
| `Still_Ice_A` | `A1/Textures/Shapes/Splash1.png` (rippled, uneven slab) | `#1E4F7E` / `#4E9AD6` / `#D6EEFB` | 0.45, 0.35 |
| `Still_Ice_B` | `A1/Textures/Shapes/Splash2.png` | same | same |
| `Still_Fern_1`, `_2`, `_3` | `A1/Textures/Shapes/Splash14.png`, `Splash16.png`, `Splash19.png` (soft branching clusters) | `#74BFF4` / `#BFDDF0` / `#F4FBFF` | 0.55, 0.30 |
| `Still_Flower` | `A1/Textures/Shapes/SnowFlake2.png` (crystal cluster seen from above) | `#2E6FA8` / `#9CCFF0` / `#FFFFFF` | 0.20, 0 |
| `Still_Mote` | `A1/Textures/Shapes/Flare1.png` (thin four-point glint), additive sprite | tint `#EAF6FF` | n/a |

Decal mesh for all ground layers: `GFX/Meshes/M_DecalCube.asset`, box height 1.6 m (as `Decal(...)` does). "Erode" below means
the particle colour's red channel, which this shader reads as the erosion threshold (1 = whole, 0 = gone).

`R` = the rune's current radius from code (2.5 to 5 m).

### 3.1 Layers

| Layer | Asset | Size, look | Start (0.5 s of standing) | Spread (2 s) | Hold | Stop (hero moves) |
|---|---|---|---|---|---|---|
| `sheet_a` | `Still_Ice_A` | square side `2.4 x R`, yaw 0, opacity 0.50 | erode 0 to 1 and alpha 0 to 0.50 over 0.25 s, at R = 2.5 | side follows `R` every frame | static: no spin, no scroll, no pulse of its own | erode 1 to 0 over 0.45 s (thin tongues go first), then recycle |
| `sheet_b` | `Still_Ice_B` | side `2.4 x 0.92 R`, yaw 130, opacity 0.45 | same, 0.05 s later | same | same | same |
| `sheet_c` | `Still_Ice_A` | side `2.4 x 0.85 R`, yaw 245, opacity 0.40 | same, 0.10 s later | same | same | same |
| `ferns` | `Still_Fern_1..3`, one per seat | 26 seats rolled once per activation: distance 2.2 to 4.9 m (even over the area), any angle, size 0.7 to 1.2 m, random yaw. 6 of the seats sit inside 2.5 m | the seats inside 2.5 m are born | a seat is born when `R` passes its distance: size 40% to 100% and alpha 0 to 0.8 over 0.35 s. This is the creep | stay as they are | all fade and shrink to 60% over 0.3 s |
| `motes` | `Still_Mote` billboards | 0.05 to 0.09 m, at random points inside `R`, height 0.3 to 1.5 m, **speed 0, gravity 0**, world space. Each lives 1.6 to 2.4 s (fade in 0.3 s, out 0.5 s) | 8 per second | rate rises with the area to 18 per second at 5 m | 18 per second, never more than 40 alive | emission off; the living ones get gravity 1.5 and fade within 0.4 s (the stillness breaks, the dust drops) |

The three sheets overlap into one lobed shape. Check the outline once against the true radius: no tongue further than
`R + 0.3 m`, no bay deeper than 1 m. If it fails, change the `2.4` factor, not the textures.

### 3.2 Chill tick (every 1 s, only when at least one foe is inside)

| Piece | Asset | What happens | Trigger |
|---|---|---|---|
| Sheet swell | the three `sheet_*` layers | alpha x1.25 over 0.15 s, back over 0.45 s. No size change | each pulse in `RuneHooks.Tick`, right after `ApplyChill` |
| `bite` (per foe) | `Still_Flower` on a decal cube, one-shot prefab `still_winter_bite` | a frost flower freezes onto the ground under the foe's feet: 0.8 m x the foe's body scale, random yaw; size 50% to 100% in 0.12 s, hold 0.25 s, erode out over 0.35 s (life 0.72 s). Stays where it was born | each foe chilled by the pulse. **Cap 8 per pulse**, picked at random; skip foes that are already Frozen (they wear the ice crust) |

Nothing is drawn on or above the foe by this rune. The existing Chill and Freeze looks (`frost_hit`, `frozen_snap`,
`frozen_crust`, FrostSkin) are untouched.

### 3.3 Rules

- The start has no flash and no sound burst: the rune fires many times in a battle. The sheet simply freezes in.
- If the hero steps before 0.5 s, nothing is shown. If the hero stops again while the old one is still melting, a new one
  starts; the two may overlap for under half a second.
- Draw cost at full size: 3 + 26 decals, up to 40 motes, up to 8 bites.
- Remove from `RuneEffects.cs`: `frostAngles`, `frostLengths`, the five leases and the per-frame re-scale. `StopWinter` must
  call the new release (0.45 s end), not `RuneLease.Stop`.

## 4. Fallback: "Hoarfrost Garden"

Use only if the sheet fails the audition. Same prefab, same driver.

| Change | Value |
|---|---|
| `sheet_a/b/c` | removed |
| `ferns` | 60 seats instead of 26, distance 0.6 to 4.9 m, size 0.8 to 1.5 m, alpha 0.7, so they overlap into a broken white-blue carpet (about 60% cover). Same birth rule: a seat is born when `R` passes it. Edge colour of the three fern materials darkened to `#2E6FA8` so it holds on snow |
| `flowers` (new) | 10 seats of `Still_Flower`, 0.5 to 0.8 m, distance 2.5 to 4.8 m, born 0.2 s after `R` passes them (grow 0.15 s). Fade with the ferns |
| Tick swell | the ferns' alpha x1.25 instead of the sheets' |
| `motes`, `bite`, stop | unchanged |

## 5. Sandbox audition: what the owner should see

The sandbox opens straight on this rune (rune test, `Core/Scripts/Sandbox/SandboxArena.RuneTest.cs`), gameplay camera.

1. **Stand still, no foes.** After half a second blue ice freezes in under the hero, about 2.5 m out, then creeps to 5 m over
   two seconds in uneven tongues while small frost ferns appear one after another along the advancing edge. It reads as ice
   on the ground, not paint, not a disc, not a puddle.
2. **Keep standing.** Nothing moves except a few pinpoint glints hanging in the air. No spin, no pulsing, no ring.
3. **Step.** The ice eats away from its thin edges inward and is gone in under half a second; the glints drop. No pop.
4. **Stand in 100+ foes.** The ice is visible between the foes and never drawn on them. Once a second the ice brightens
   briefly and a few crystal flowers flash under foes' feet, then melt. Every foe stays readable.
5. **Stutter-step for 60 s** (stop, step, stop). The effect comes and goes softly and never flashes.
6. **Side by side** with Winter's Breath, Rime Wake (Rime Sweep), Hoarfrost Field and a frozen foe's crust: this one is the
   blue, still one. If it looks like any of them, it has failed.
7. **Two fields:** a dark field and a snow field (Rimewatch). The blue sheet must hold on white ground; if it washes out
   there, raise the mid colour's saturation before raising opacity.

Checks the builder does before showing it: player-build screenshots at the gameplay camera with and without skeletons, a
close-up of the ice edge (no stretched or blurred texels at 5 m), and the outline check from 3.1.
