# Sorcerer sandbox build (Codex): lane copy `E:\Projects\Gravemarch_lanes\inventory`, branch round37

You are coding the Sorcerer into the owner's **sandbox** build. The design is final and owner-approved:
`docs/briefs/sorcerer_design.md`. Read the whole file first, including section 7 "Owner answers (2026-12-01)", which
overrides anything earlier in it. Build exactly what it specifies: the clips, prefab paths, child keep/disable lists,
tints, scales and timings. Where the design and the code disagree, follow the design and note the disagreement in
your report. Don't redesign anything. If a prefab or clip the design names is missing, use the design's named
runner-up and report it.

Model: the Knight sandbox. Read `Assets/Gravemarch/Core/Scripts/Sandbox/SandboxArena*.cs`, `KnightFx.cs`,
`HeroKit.cs`, `HeroStaff.cs`, `Spells.cs`, `HeroTechniques.cs`, `Runes/*`, `Core/Editor/GMSandboxBuild.cs`,
`Core/Scripts/Editor/KnightLooksBuild.cs`, `Core/Editor/GMGearLooksBuild.cs`, `UI/Scripts/GMHeroSelectScreen.cs` (a stub)
and the `GMMenuStyle` iron kit. Also read `docs/briefs/knight_skill_vfx_design.md`, the approved Knight build that
`KnightFx` implements. Mirror its structure for a new `SorcererFx`.

## What to build, in this order (all behind `GM_SANDBOX` unless it is shared game code the design changes)
1. **Spell kit and effects (section 1).** Staff Bolt plus the 12 spells: the 7 already coded (re-skin them to the
   design's effect kits and cast clips) and the 4 NEW ones (Glacier Heart, Witchfall, Bloodstones, Charnel Skull).
   The Staff Bolt takes rune colour as section 7 and "The bolt's rune colour" table say. The Withering Glyph uses the
   drawn rune `FX_Step8_glyph_set_alternate` exactly as section 7 says. Register any new cast clips (`s_c_*`/`k_c_*`
   keys) the way the Knight's technique clips are registered and checked (`GMSandboxBuild.CheckClips` model). If the
   generated anim for a new key needs baking, add it to the existing generator; don't hand-make `.anim` files.
   No prefab used by the Knight's kits may appear in a Sorcerer kit (the design's duplicate table is the list).
2. **Sorcerer sandbox mode.** The sandbox today is Knight-only (`SandboxArena`, rows keyed to number keys). Add a
   Sorcerer mode the owner can pick at sandbox start, with a labelled switch between Knight and Sorcerer. In Sorcerer
   mode, list the 13 Sorcerer skills with keys, each castable on demand against the sandbox horde, and add a toggle
   that has them all auto-cast. Every on-screen label is plain text naming what the control does.
3. **Staff and the four looks (section 2), and runes on the staff (section 3).** Hedge sorcerer (start, plain wood
   staff), Grave scholar (1 Lord win), Witch-warden (3), Gravecaller (5, horned staff), from the owned Sidekick
   Fantasy Sorcerers parts the design names. Recolour any red staff gem as the design says. HEAD SOCKET and SHAFT
   SOCKET rune visuals. In the sandbox: a labelled look picker and a labelled rune picker for each socket, so the
   owner can see every look and rune combination, including the bolt's colour change.
4. **Hero-pick screen (section 4)** in `GMHeroSelectScreen` with the GMMenuStyle iron kit. Each card shows the hero,
   their weapon, their attack, their campaign and the two socketed runes as small icons, with no look name. Keep the
   existing textured plates, frames and buttons: no flat fills, no text overflow at 1920x1080 and 1280x720. The
   sandbox needs a labelled way to open this screen.
5. **Self-test flags,** following the existing pattern: `-sandboxsorctest` casts every Sorcerer skill and logs
   `[SorcFx] <skill> layers=<n> missing=<n>`. `-sandboxsorclooktest` shows each look and rune combination and
   captures 1920x1080 PNGs to `docs\shots\sorc\` inside this copy (use the existing CameraCapture partial). Captures
   are: each of the 13 skills mid-effect, the bolt with no rune, one rune and two runes, the 4 looks, and the
   hero-pick screen at both resolutions.

## Limits
- Don't touch the March runtime (`Core/Scripts/March/*`) or the conquest map, and leave the Knight's look and effects
  as they are.
- Build stays `GMSandboxBuild.Player` into `Builds/Sandbox`. You cannot run Unity (your sandbox blocks
  `Tools/RunUnity.ps1`). Write code that compiles; the lead compiles, builds and runs it and will send you errors.
  Be careful with Unity 6 APIs and `#if GM_SANDBOX` guards. Make sure the non-sandbox build still compiles.
- Write `docs/sorc_commands.md` with the exact methods, flags and keys. Then report: files changed, what is
  done or stubbed, the clips you registered, and every deviation from the design.

## Standing rules
- Unity 6000.6.5f1 URP. Unity only through `Tools/RunUnity.ps1` (the lead does that).
- Never build or launch while `Gravemarch.exe` runs from `E:\Projects\Gravemarch\Build\` or `Build_previous\`.
- Test runs use `-savedir` inside this copy, never the owner's LocalLow save. Never send keys or clicks to other
  windows.
- No junctions or symlinks; nothing written outside this copy. No paths built with
  `Application.dataPath + "../../.."`.
- Delete nothing you didn't create. Don't touch `E:\Projects\Gravemarch` (main). No git commits, branches, stashes
  or resets.
- Use owned assets only. Serious tone, never cartoon and never grey or washed out; flashy but not blown out. Red only
  for elites, captains, bosses and Lords (the design's dark wine for Blood is approved); magenta only for the enrage.
  No ground arrows or chevrons, and no generic rings. Plain in-game text with every control labelled.
