# Round 36: hero and enemies are too dark, options for the owner (Fable, 2026-11-26)

_For Opus Core A (renders) and the lead. Owner note 5: "the character and the enemies are very dark... almost not
visible... give me 2-4 screenshots". Design only. I read the shots, the rigs in `World/Editor/R35Scenery.cs` (lines
281-289) and `R35FieldKit.Night`, `LitMat` in `GMCoreBuild.cs` and the URP settings; I rendered nothing. All values are
start values. **Nothing ships until the owner picks from the sheet.**_

## Why bodies read dark (what I found)
1. **We look at their unlit side.** On every field the key light (the moon or sun, power 1.2 to 1.86) travels toward
   yaw 103 to 148: it comes from the north-west and lights north faces. The camera stands south and looks north, so it
   sees south faces. The only light on those is the "fill" at power **0.15 to 0.31** (0 on Gallows Heath) plus a dark
   indigo ambient. The round 35 fields are lower still: Ford moon 0.76, Seat 0.70.
   Visible in `docs/shots/round35/corea/high_ford/35_high_060s.png` and `final_build/march_redwater/07m_march_start.png`:
   the hero and demons are near-black shapes with a lit edge on the far side.
2. **Dark bodies on dark ground.** The Host's ramp starts at `#120A0C`; the hero wears dark leather. On Cinderwick's
   soot street, the Ford's umber bed and the Seat's basalt there is no value gap between body and floor.
3. **Body materials have no light of their own.** `LitMat`: URP Lit, emission black, smoothness 0.2, so no glint
   either. Only the Regent has a faint self-light (emission 0.07 of his own texture, round 30).
4. **The grade pushes darks down.** Contrast +16 to +22 on every field profile, SSAO at intensity 1.2 (`PC_Renderer`),
   a vignette, and exposure below zero on four fields (Ford -0.12, Seat -0.16, Heath -0.20, Cold Harrow -0.08).
5. **Bright things nearby.** Sigils, damage numbers, fire pools and bloom sit right beside bodies, so the eye adapts
   to them and the bodies drop further.

Scenery was approved field by field, so the fix should light **bodies only** where possible. That is easy here:
`PC_RPAsset` has light layers on (`m_SupportsLightLayers: 1`) and the renderer is Forward+.

## Shared setup for options A and B (bodies-only lighting)
- Name URP rendering layer 1 **`Bodies`**. At spawn, set `renderingLayerMask = Default | Bodies` on every renderer of
  the hero and of every enemy (`e.rends` and `e.props`, weapons included). Scenery stays `Default` only.
- Any light below has `renderingLayers = Bodies` only, **no shadows**, so the ground, walls and props do not change by
  one pixel.
- Switch for the renders: one static, e.g. `-bodylight a|b|c|ab` on the test player, so the same seed and second can
  be captured four times.

## Option A: a body light that follows the camera
_What it is: two directional lights, bodies only, turning with the camera so the side we see is always the lit side._

| Light | Direction (euler; `camYaw` = the camera's heading) | Colour | Power |
|---|---|---|---|
| **Body key** | pitch 38, yaw `camYaw - 28` (from behind the camera, over its left shoulder) | field tint, see table | **0.95** |
| **Body top** | pitch 78, yaw `camYaw + 180` (almost straight down, leaning toward the camera) | `#DCE6FF` | **0.55** |

- The key lights faces, chests and shields; the top light puts a bright cap on heads, shoulders and weapons, which is
  most of what the high camera (pitch 50) sees.
- Update the yaw every frame from the camera rig (smoothed, 0.15 s), so turning the mouse never puts bodies in shade.
- Field tints for the Body key (never white: the world rule is coloured light only):

| Field | Body key colour |
|---|---|
| Cold Harrow, Blackfen | `#CFE8E4` (pale sea-green) |
| Rimewatch, Pale Keep, Keep Terrace | `#D6E2FF` (pale moon blue) |
| Vesper Abbey | `#E6DCF2` (pale lilac) |
| Gallows Heath | `#FFE6BE` (pale sunset) |
| Cinderwick, Cinder Seat | `#FFDCC0` (pale ember) |
| Redwater Ford | `#E2E0F0` (pale moon) |

- **Looks like:** bodies about twice as bright on the camera side, clear planes on faces and armour, colour stays true.
  Bodies keep their real shadows from the moon on the ground.
- **Risk:** slightly "studio" look, bodies can seem pasted on if pushed. If so, drop the key to 0.75 before anything
  else.
- **Cost:** two extra unshadowed directionals: negligible.

## Option B: bodies carry their own light (self-light and edge glow)
_What it is: no new lights. Each body material glows faintly with its own colours and gets a thin bright edge._

- **Self-light:** on every hero and enemy body material set the emission map to its own base texture and the emission
  colour to **0.16** grey (`#292929`; hero 0.13). This is the Regent's round 30 trick at about twice his 0.07. Hue is
  kept because the glow is the body's own texture.
- **Edge glow (fresnel):** add a rim term to the body shader: `rim = pow(1 - saturate(dot(N, V)), 3.0) * 0.9`, colour
  by side: hero `#FFE2B0`, Pale Court `#BFEFD8`, Cinder Host `#FFB98A`. It needs a body shader of our own (a Shader
  Graph copy of URP Lit keeping `_BaseMap`, `_BaseColor`, `_EmissionColor`, `_EmissionMap` so hit flash, frost, the
  attack tell and the death fade keep working). Elites, captains, bosses and Lords keep their red marks; the rim is
  never red and never magenta.
- **Looks like:** every body has a readable silhouette line against dark ground from any side, and its dark parts
  never go to black. Strongest help on Cinderwick, the Ford and the Seat.
- **Risk:** the self-light flattens form if raised above about 0.2; the rim can look like a game "outline" and fights
  the tier glow planned for Storm/Eclipse (that plan wants the one rim value per enemy material). The enemy attack tell
  writes `_EmissionColor`; it must add to the floor, not replace it, or bodies blink dark when the tell ends.
- **Cost:** one new shader and a material rebuild (`GMCoreBuild.Generate`); no runtime cost to speak of.

## Option C: brighten the whole picture (changes the backgrounds too)
_What it is: the cheap one. No layers, no shader. Each field's post profile and the renderer are retuned._

| Setting | Now | Option C |
|---|---|---|
| Post exposure (each `R35_<Field>_Post.asset`; Ford and Seat profiles in `World/Generated/R35_RedwaterFord_*`, `R35_CinderSeat_*`) | -0.20 to +0.18 | **+0.35 EV on top of each field's value** |
| Contrast | +16 to +22 | **+8** |
| Shadows, Midtones, Highlights: shadows | (1, 1, 1, 0) | **(1.00, 1.02, 1.08, +0.10)**: lifted, slightly blue |
| SSAO intensity (`PC_Renderer`) | 1.2 | **0.6** |
| Fill directional (each field's third light) | 0.15 to 0.31 (0 on Heath) | **0.60**, same colour |
| Bloom threshold | as is | **+0.25** so the brighter ground does not start to glow |

- **Looks like:** everything about a third brighter and softer, bodies included.
- **Risk:** it undoes part of the approved night look (the Ford, Seat and Heath lose mood first); fire pools and pale
  gold ground get close to washing out; "never grey" is at risk because lifted shadows lose saturation. Bodies still
  have no separation from the ground, they are only both brighter.
- **Cost:** none.

## The fourth frame: A + B at reduced strength  **(my pick)**
- Option A with Body key **0.75** and Body top **0.45**, plus Option B's **self-light only** at **0.08** (no fresnel
  shader, so no new shader this round and no clash with the tier glow).
- Why: A fixes the real cause (we look at the unlit side) and keeps form; a small self-light stops the darkest
  textures (Host black, hero leather) from sinking where the body light is weakest. Backgrounds do not change at all,
  so nothing approved in round 35 is reopened.
- If the owner picks B's edge glow as well, it can be added later on top without redoing this.

## The renders (Opus Core A)
- **Same moment for every option:** same build, same seed, same second, the simulation paused, the option switched,
  one capture each. Five frames per view: **Now, A, B, C, A+B**.
- **Three battlefields**, chosen to cover the cases:
  1. **Cinderwick** (dark red demons on dark soot: the worst case), March, about 120 s.
  2. **Redwater Ford** (the darkest field), about 60 s. Use the round 35 scene; do not wait for the new water.
  3. **Cold Harrow** (pale skeletons, green light: the easiest case, to make sure nothing blows out), about 180 s.
  If time allows a fourth: **Pale Keep** with the Regent in frame.
- **Two cameras per field:** the high war-table view (zoom 1, pitch 50) and the low third-person view. The hero, at
  least 15 ordinary enemies and one red-marked elite or captain must be in frame.
- **Sheets:** one sheet per field and camera, the five frames side by side at full height, labelled only "Now / A / B /
  C / A+B" (the owner picks blind to my preference if the lead wishes). Output:
  `docs/shots/round36/light/<field>_<high|low>_sheet.png` plus the single frames.
- **Checks on every frame before it goes to the owner:**
  - the red mark on the elite still reads as the reddest thing on screen;
  - no body is brighter than the pale-gold lit ground beside it;
  - skeletons on Cold Harrow do not clip to white (no bone pixel above 92% value);
  - in A, B and A+B, a crop with bodies masked out is pixel-identical to "Now".
- Log the mean value of the hero's pixels and of five enemies per frame (as the R35 field reports did for whole
  frames), so "how much brighter" is a number: target for the pick is bodies at **1.6x to 2.0x** today's value.

## After the pick
- The chosen values go into one place (`RenderTuning` or a small `BodyLight` component on the camera rig), not into
  nine scenes.
- Hero preview and the character picker use their own light (`HeroPreview`, layer 8): leave them.
- The enemy-look screenshots for note 11a should be re-shot with the pick on, or the owner judges the looks in the dark.
