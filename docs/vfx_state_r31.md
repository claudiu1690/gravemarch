# VFX state, round 31: The Rounds (the lit ground, the gold altar, the gate)

Spec: `docs/briefs/r31_rounds_spec.md`, section 6. The proof is from `Builds/Player_r31_vfx` (`-fxshot ground`) on Cold Harrow (`-clipprovince cold_harrow`) and Gallows Heath (`-clipprovince blackfen`), both Pale. I checked every still listed below.

## Colour

- **Pale gold:**
  - edge (0.42, 0.30, 0.10)
  - body (1.0, 0.85, 0.45)
  - pale (1.0, 0.92, 0.66) for the column
  - core (1.0, 0.97, 0.86)
- **On the ground:** the ring reads as a near-white gold line with a faint gold haze inside.
- **On Gallows Heath:** the ring and column sit clearly whiter than the amber ground and sunset (the spec's rule: go whiter, not brighter).
- **Never red or magenta:** the enraged magenta is clearly different in the same shot. The altar has no red left in it.

## API (Core A), `Gravemarch.FX.GMFxGround` (`FX/Runtime/GMFxGround.cs`)

| Call | What it shows |
|---|---|
| `Ground g = Light(Vector3 centre, float radius = 6f, bool main = true)` | A pale-gold ring on the ground at that radius (6 m; 9 m for the captain, Warden and Reliquary). It draws itself round in 0.7 s and has 24 ticks inside the line, a faint haze and rising motes. If `main`, it also gets a soft 12 m column that rises out of the ground in 0.6 s. |
| `SetMain(g, bool)` | Adds the column, or sinks it (`ground_column_out`). Call this when the oldest unfinished ground changes. |
| `Done(g)` | `ground_done`: the column sinks into the ground in 0.6 s (`DoneTime`), with a gold flash and motes at its foot. The ring flares and fades in 0.8 s. |
| `Fade(g)` | Goes dark quietly: the ring fades and the column sinks, with no flash. Use it for the 5:45 cut-off and a failed shrine (call `Light` again when it relights). |
| `Ground gate = GateLit(Vector3 gateCentre, Vector3 facingIntoField, float width = 4f, bool main = true)` | `gate_lit`: gold light on both gateposts (at ±width/2), with a gold pool at their feet. If `main`, the column stands 2 m inside the gate. End it with `Done` or `Fade`. |
| `GateOpen(gateCentre, facingIntoField, width = 4f)` | `gate_open`: warm dust along the gate line, dust falling from the top and gold glints, for 2 s. Fire and forget. |

- **Handles:** a null or finished handle is ignored, and `g.main` says whether the ground has the column.
- **Recycling:** FxPool recycles the oldest live effect when it hits its budget of 220, so a held ring could be taken. A runner (`[GMFxGround]`) checks every 0.5 s and plays the ring back. It drops every handle when `Battle.I` is gone.
- **Cost:** no lights, no scripts on the effects. Particles alive per ground: ring 2 + 8 motes, column 3 + 6 motes, so 19 at most.

**Keys (Sigil prefabs, built by `FX/Editor/GMFxGroundBuild.cs`, hooked into `GMFxBuild.Sigil()`):** `ground_lit`, `ground_lit_column`, `ground_done`, `ground_column_out`, `ground_ring_out`, `gate_lit`, `gate_lit_out`, `gate_open`.

**Assets:** our own generated masks (`T_GroundRing`, `T_GroundColumn`, `T_Radial`), and All In 1 VFX Toolkit `Smoke17` for the dust.

## The altar (spec: its red light and ring become pale gold)

- `altar_wake`, `altar_awake` and `altar_pact` (`GMFxPlaces.Altar`) are now the lit ground's pale gold instead of crimson. Their materials are `Place_AltarGold_*`; the old `Place_Crimson_*` materials are unused.
- The pact smoke is now neutral. The Pact of the Due keeps its warmer ember-gold.
- **For Core:**
  - FieldPlaces' red point light and red LineRenderer (`FieldPlaces.cs` lines 444–448) only run when `altar_awake` is missing, so they no longer show. They are still red in code if that fallback ever runs.
  - The altar is also lit ground #5, so Core A should call `Light(altar.pos, 6f, main)` as well.

## Proof stills (`docs/shots/round31/vfx/`)

Per field (`coldharrow` and `gallowsheath`), `high` is the war-table zoom and `third` is third person:

- `r31_<field>_pale_<view>_2_lit`: the main ground lit (ring and column), with a newer 9 m ground (ring only) beside it.
- `_3_done_0.4`: `ground_done` part-way, the column sunk into its foot and the ring fading. The next ground's column is rising.
- `_4_next_main`: the column has moved to the other ground.
- `r31_<field>_pale_5_three_colours_<view>`: the gold ground with enraged (magenta) skeletons inside it and the captain beside them.
- `_6_altar_<view>` and `_7_altar_pact_third`: the altar prop, awake in gold inside a lit ground, then the gold pact flare.
- `<view>_8_gate_lit`, `_9_gate_open_0.5` and `_9_gate_open_1.2`: the gate lit, then opening.
- **All frames and logs:** `raw_cold_harrow/` and `raw_blackfen/`.

## Open

1. **The captain's red is not in the three-colour shot.** I called the staged captain's `TellGlow(1)`, but no red glow showed in either field, so the shot shows gold and magenta only. The red captain beside the ground needs Core A's real-battle shot (captain at his post) to prove the third colour.
2. **The column from the high view.** The war-table camera looks almost straight down, so the 12 m column shows as a short gold streak above the ground, not a tall column. In third person it is seen from across the field. Grounds 25–45 m away are off-screen in the high view, so the edge markers do that work there. If the lead wants a column readable from the high view, the next step is a camera-facing glow at the column's foot or a taller, wider streak. Tell me.
3. **Stand-ins:**
   - The gate pieces are not in the build yet. The gate is shot as two posts 4.5 m apart, 11 m ahead (6 m in the high view). Re-shoot on Core C's real gates.
   - FieldPlaces does not run in a clip run, so the harness stands the altar prop up itself (Dark Fortress `SM_Prop_Altar_01` at ×1.1, as FieldPlaces does).
4. **Not shot:**
   - Vesper Abbey and a Cinder field (the spec's VFX line asks for all three fields, Pale and Cinder). Run `-clipprovince ironmaw` (Gallows Heath, Cinder) and a Vesper Abbey province with the same player.
   - Lighting at real minute 1 in a live battle. That needs Core A's calls in place.
5. **The UI's altar marker** is still red-pink (`FF6A5A`, `GMPlaceMarkers.cs` line 185). That is UI's file.

## Files

- `FX/Runtime/GMFxGround.cs` (new)
- `FX/Editor/GMFxGroundBuild.cs` (new)
- `FX/Editor/GMFxPlaces.cs` (altar recoloured)
- `FX/Editor/GMFxBuild.cs` (hook)
- `FX/Editor/GMFxPlayerBuild.cs`: `PlayerR31Vfx`, and `R31Prefabs`, which builds the prefabs without a player
- `FX/Runtime/GMFxSheet.cs` (`-fxshot ground`)
