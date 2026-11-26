# VFX state, round 26 (the Arena)

Brief: `docs/briefs/r26_arena.md` ("VFX"). Status: both built and **shown in my player build `Builds/Player_r26_vfx`**
(built after Core A's Arena contract compiled). The Keep Terrace scene did not exist yet, so the cue was shot in Cold
Harrow with four stand-in "stairs" 11 m round the hero; re-shoot on Keep Terrace once Core C has it. Not wired by
Core A or UI yet.

## Wave-start cue: `arena_wave_cue` (FX/Editor/GMFxArenaBuild.cs; API FX/Runtime/GMFxArena.cs)
- On the top step of a stair, +Z into the terrace, 8 m wide. A line of cold light runs across the stair top from the middle
  out (0.25 s), a sheet of pale light rises along it and thins, a low wall of grey dust rolls up the steps and over the
  edge, motes rise; gone by 1.6 s. Cold ivory and steel, never red. About 22 particles, no lights.
- **Core A** (Battle/Arena, its file): at each wave start, once per stair the wave comes up:
  `Gravemarch.FX.GMFxArena.WaveCue(stairTop, intoTerraceDir);` (prewarm `arena_wave_cue` 4).
- Proof (third person, player): `docs/shots/round26/vfx/arena_cue_third_sequence.png` (six frames: line, sheet and dust
  rising, fading), `clip_arena_cue_third.mp4`, frames `arena_cold_harrow/arena_third_*.png`.
- Not proven yet: the high view. In my shot the four stand-in stairs at 11 m fell outside the war-table frame (it looks
  ahead of the hero), so `arena_high_*.png` shows only the marks. On Keep Terrace the stairs are at the terrace edge (about
  22 m out): check that shot with Core C's scene.

## Wager marks: `GMFxArena.Mark(curse)` (sprites in FX/Textures/Wager, list FX/Resources/GMFxWagerMarks.asset)
- One plain look for all five: a near-black disc, a thin cold-violet ring (the curse ring; not red, not the elites'
  bright violet), the curse's glyph in ivory. Glyphs are Synty Dark Fantasy HUD icons (owned): move faster = SpeedUp
  chevrons, hit harder = AttackUp sword, heal half = the cross, one more elite = the skull, two cards = the card book. 64 px.
- `Mark()` takes the id ("faster", "harder", "heal", "elite", "cards") or the curse's own text (same matching as UI's
  `GMBattleHud.WagerShort`).
- **UI** (`GMBattleHud.RefreshWagers`, its file): put an Image in each `wagerSlots[i]` and set
  `image.sprite = Gravemarch.FX.GMFxArena.Mark(w[i])` next to the label.
- Proof (player, a test row at the top left as UI might place it): `wager_marks_hud.png`, `arena_cue_sheet.png`.

## Files
New: `FX/Runtime/GMFxArena.cs`, `FX/Runtime/GMFxWagerMarks.cs`, `FX/Editor/GMFxArenaBuild.cs`, `FX/Textures/Wager/*.png`,
`FX/Resources/GMFxWagerMarks.asset`. Changed: `FX/Runtime/GMFxSheet.cs` (arena shot), `FX/Editor/GMFxPlayerBuild.cs`
(PlayerR26Vfx), `FX/Editor/GMFxBuild.cs`.
