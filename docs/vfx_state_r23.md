# VFX state, round 23 (step 5, round 1)

Brief: `docs/briefs/r23_round1.md` (VFX, Order step 1), spec `docs/briefs/r23_step5_spec.md` sections 0 and 2.
Status: the enrage sheet, the pursuit look and the slash-height fix are built and compile. **The player proof is not done** (the lead: it will be done against Core A's r23 player, which wires Mark / EnrageAll / Enrage / Unmark):
building `Builds/Player_r23_vfx` was refused twice by this session's permission check ("destructive or unwanted
action"), so I stopped there and did not work round it. Everything runs in any player that contains this code (Core A's r23
build will): see "Player proof: how" below. The sheet the owner picks from is an EDITOR render for now.

## 1. Enrage colour sheet (owner picks)
- `docs/shots/round23/vfx/enrage_sheet_editor.png`: rows A spectral teal (0.05, 1.0, 0.72), B witchfire magenta (1.0, 0.15,
  0.62), C sulphur yellow (1.0, 0.92, 0.15), HDR 2.5; columns Cold Harrow at night (war-table, third person) and Vesper Abbey
  (war-table, third person). In each: an enraged armoured skeleton (left) and an enraged Thrall (right) with weapon glow, body
  rim and ground wisp; behind, the Bone Captain winding up (red); two pursuers before 6:00 (faint wisp only); a grave tell
  (left front), a rift (right front), a Frost field and a Grave Circle (Hex) at the sides. Full frames:
  `docs/shots/round23/vfx/editor/enrage_<candidate>_<night|abbey>_<high|third>.png`.
- `enrage_vs_pale_line_swatch.png`: each candidate beside the conquest map's Pale Court line (#58E0A0).
- Not in the sheet: the Storm sky (it does not exist yet; spec section 5). The captain's red weapon glow does not show in the
  editor render (the tell emission needs the game's material setup); the player sheet shows it.
- My read: teal is closest to the grave green at night (Cold Harrow's green lighting) and to the map's Pale line; magenta is
  the most distinct from everything on the field; sulphur reads well but sits next to the torch-gold abbey light and the rift.
- **Owner's pick (2026-11-22): B, witchfire magenta (1.0, 0.15, 0.62).** `GMFxPursuit.EnrageColour` now defaults to it; the
  wisps, weapon glow and body rim all take it at run time (the prefabs are neutral and tinted by property block). Pursuit
  prefabs rebuilt (`docs/fx_r23_prefabs2.log`); Core's next library build registers them.

## 2. Pursuit look (`FX/Runtime/GMFxPursuit.cs`, prefabs `pursuit_wisp`, `pursuit_wisp_enraged`)
Core A calls (Horde / Battle, its files):
```csharp
Gravemarch.FX.GMFxPursuit.Mark(e);        // when a pursuer spawns: a faint ground wisp in EnrageColour at 30%
Gravemarch.FX.GMFxPursuit.EnrageAll();    // at 6:00 (and Enrage(e) for every pursuer spawned after it)
Gravemarch.FX.GMFxPursuit.Unmark(e);      // on death or despawn (optional: the driver drops dead or pooled ones itself)
```
- Enraged: the weapon glows (the Trim fresnel overlay, steady, slow pulse) and a cold rim lights the body (fresnel overlay on
  the body renderers), plus a stronger wisp with rising motes. It is a cold steady colour, never the red wind-up glint, so it
  reads apart from a red captain.
- The overlays are extra material slots. `Enemy.SetMat` replaces body materials on flash, tell and frost; a small driver
  re-applies the rim every 6 frames. **For Core A (optional, cleaner):** append `GMFxPursuit.Materials(colour).rim` in
  `SetMat` like the FrostSkin slot.
- Cost: wisp 2 systems / up to 3 particles; enraged 3 systems / up to 10; overlay = one extra draw of the mesh. At the cap of
  60 enraged pursuers: about 180 systems and 60 extra body draws: **to measure in Core A's autotest**.
- New prefabs reach Core's library on its next `Generate` (it registers every FX_Sigil_* prefab); prewarm `pursuit_wisp` 36,
  `pursuit_wisp_enraged` 60 on March battles.

## 3. Slash height (owner: "in close third person the slash effects sit too high"; `FX/Runtime/GMFxSwing.cs`)
- Cause: round 22's lean toward the camera turns the arc about its centre at chest height, so the part in front of the hero
  rose by up to reach x sin(38) (1.9 m for the greatsword) in third person.
- Now the arc sits at the blade's real height on the hit frame (the held weapon's bounds centre, clamped 0.45-1.35 m; the
  old fixed 1.05 / 0.9 m only without a hero), and the lean no longer lifts its front: the arc is lowered by the band's
  radius x sin(lean) x how much the camera looks along the aim. Lean reduced to 30 degrees at pitch 14 (was 38). At the
  war-table pitch the lean is 0, so the high view only gains the blade height. The thrust is also seated at the blade.
- `GMFxWeaponHook` passes `SwingCall.hero` through (one argument; Core unchanged).

## Player proof: how (when a player with this code exists)
`GMFxSheet` (FX/Runtime) runs in any player: `Gravemarch.exe -clips <tmp> -clipprovince <id> -fxsheet <outdir> -fxshot
enrage|pursuit|slash [-weapon sword|axe|mace|greatsword]`. Core's ClipCapture walks into the battle, then the sheet takes over,
stages the scene with real enemies (Horde), real effects (FxPool) and the game camera at the war-table zoom and in third person,
saves PNGs (plus `map.png`, the conquest map) and quits. Pale: `-clipprovince cold_harrow`; Cinder: `cinderwick`.
`FX/Editor/GMFxPlayerBuild.PlayerR23Vfx` would build `Builds/Player_r23_vfx` (blocked, see above).

## Files
New: `FX/Runtime/GMFxPursuit.cs`, `FX/Runtime/GMFxSheet.cs`, `FX/Editor/GMFxPursuitBuild.cs`, `FX/Editor/GMFxR23Preview.cs`,
`FX/Editor/GMFxPlayerBuild.cs`. Changed: `FX/Runtime/GMFxSwing.cs`, `FX/Runtime/GMFxWeaponHook.cs`, `FX/Editor/GMFxBuild.cs`.
