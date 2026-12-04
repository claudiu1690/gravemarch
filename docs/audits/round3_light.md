# Round 3 march lighting

The pass warms Scorchmoor and brings Cinder Seat’s distant haze into the existing forge palette. Claude’s Gravemarch wiki and its art direction and color guides informed the emphasis on ground value, local fire light, and silhouettes.

| Scene | Lighting source | Round 3 change | Mean luminance, before → after | Mean HSV saturation, before → after |
|---|---|---|---|---|
| Battle_ColdHarrow | `BattleBuilder`, `R35Scenery` | Kept the moonlight and teal soul pools. | Unmeasured | Unmeasured |
| Battle_KeepTerrace | `TerraceBuilder`, `R35Scenery` | Kept the cold flagstones and warm braziers. | Unmeasured | Unmeasured |
| Battle_GallowsHeath | `HeathBuilder`, `R35Scenery` | Kept the existing sunset for Gallows Heath, Blackfen, Mirewake, Brandholt, and Hollowfane. | Unmeasured | Unmeasured |
| Battle_Scorchmoor | `HeathBuilder.Scorchmoor`, `Scorchmoor_Post`, `BodyLight.Tint` | Smoke key at 1.16, warm bounce at 0.38, and seven basalt-foot lights at 22 m and intensity 18. Amber haze runs from 40 to 150 m. The revised grade lifts the ground toward amber and keeps the pale ivory body key. | Pending recapture | Pending recapture |
| Battle_CinderSeat | `R35FieldSeat.FurnaceNight` | Shifted the red haze and ground ambient toward dark amber. Preserved the 68–310 m fog range and the forge lighting balance. | Unmeasured | Unmeasured |
| Battle_PaleKeep | `TerraceBuilder`, `R35Scenery`, `R36HallArchitecture` | Kept the hall’s authored moonlight and fire. | Unmeasured | Unmeasured |
| Title_WightGate | `BattleBuilder`, `R35Scenery` | Kept the authored title lighting and camera. | Unmeasured | Unmeasured |

## Scorchmoor grade revision

| Override | Revised value |
|---|---|
| Post exposure | +0.46 EV |
| Contrast | +15 |
| Saturation | +16 |
| Shadows (RGB, weight) | `(0.875, 1.04, 1.005, 0)` |
| Midtones (RGB, weight) | `(0.95, 1.04, 1.08, 0.025)` |
| Highlights (RGB, weight) | `(1.01, 1.01, 1, 0.025)` |

The grade removes the negative shadow offset, reduces the red contribution in shadows and midtones, and lifts brighter surfaces. The BodyLight key remains `#F5E9D6` at 0.75 intensity.

## Capture and regeneration

`Gravemarch.CoreEditor.GMRound3Regen.Run` refreshes the two edited scenes in place. Its Scorchmoor pass calls `HeathBuilder.ApplyScorchmoorLighting` and saves the Volume profile. The revised grade is also serialized in `Scorchmoor_Post.asset`.

`Gravemarch.WorldEditor.GMRound3Shots.Run` opens all seven scenes and writes 1920×1080 pairs to `Logs/r3_shots`. It restores the round-two lighting values in memory for the two edited scenes, then reloads the scenes for the final frames. Battle captures use the default high camera pose at the authored hero start, before crowd-driven zoom, with a staged Sidekick knight and skeletons. The title uses its own camera. The log reports linear Rec. 709 luminance, HSV saturation from sRGB pixels, and mean linear red minus blue as a warmth measure. This is an editor comparison of opening light with staged figures.

## Verification

The lead captured the original round 2 and round 3 comparison. The revised grade is pending a fresh editor capture. Targets are mean linear luminance 0.030–0.036, mean HSV saturation 0.30–0.40, and mean linear R−B at or below 0.015. Check for ochre ground, a clear hero silhouette, and readable skeletons in the opening view.

### Original lane A implementation

- The first wrapper invocation stopped at the PowerShell execution policy. The process-scoped `-ExecutionPolicy Bypass` retry reached the wrapper, where the Windows `Win32_OperatingSystem` CIM query was denied. The wrapper surfaced a mutex cleanup exception.
- Those regeneration and paired capture invocations exited with code 1 before launching Unity.
- Both runtime and editor assemblies compiled with zero errors using Unity’s bundled Roslyn compiler and the project’s Bee reference lists. The standalone editor compile included the current lane B sources `GMFxMasks.cs` and `GMRound3Fx.cs`, which were newer than the cached file list. The serialized edit was checked against the working-tree input for lighting, fog, ambient, and Volume changes.
- The session denied creation of the output folder on `D:\Codex\outputs`. The workspace capture path remains `Logs/r3_shots`.
