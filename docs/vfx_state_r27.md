# VFX state, round 27 (the Pale Regent and his court)

Brief: `docs/briefs/r27_round3.md` (VFX) and `r27_round3_spec.md` section 3. All in grave green (never red, never the
pursuit magenta). Status: built and **shown in my player build `Builds/Player_r27_vfx`**, staged by `GMFxSheet -fxshot
regent` in the Cold Harrow scene (as built today: green-lit graveyard) with Bone Captains as Oath-bearers and the Colossus
body as the Regent. Not wired by Core A yet.

## Effects (Sigil/ prefabs, `FX/Editor/GMFxRegentBuild.cs`; calls in `FX/Runtime/GMFxRegent.cs`)
| Key | What | Core A calls |
|---|---|---|
| `oath_ward` | under a warded Oath-bearer: a grave-green rune rim (1.3 m), turning runes, a faint band of runes standing round the body, rising motes; held | `var w = GMFxRegent.Ward(bearer);` |
| `regent_ward` | the same for the Regent on his dais (2.2 m) | `GMFxRegent.Ward(regent, true)` |
| `oath_unward` | the bell moment: a ring of light runs out 6 m, the ward breaks into green shards rising, a flash (1.4 s) | `GMFxRegent.Unward(w, bearer.Pos)` at 0:45, 2:30, 4:15 (and for the Regent after the third banner) |
| `regent_sweep` | his wide sweep: Hovl Sword Slash 10 at 2.4x, recoloured grave green (green copies of the pack's materials) | `GMFxRegent.Sweep(regent)` on the swing's hit frame |
| `regent_lunge` | his 8 m lunge: Hovl Prick 2 stretched 3x along +Z, green, plus a green lane on the ground 8 m long | `GMFxRegent.Lunge(regent, dirToHero)` as the lunge starts |
| `regent_runes` | the 6 m grave-rune ring: dark disc, the rim draws round (0.5 s), runes brighten for the 1.2 s tell; at 1.2 s the strike: a shock from the rim inward, cracks, green shards | `GMFxRegent.Runes(centre)`; damage `GMFxRegent.RunesStrikeAt` (1.2 s) later |

Prewarm on the boss battle: `oath_ward` 3, `regent_ward` 1, `oath_unward` 2, `regent_sweep` 2, `regent_lunge` 1,
`regent_runes` 2. No lights; shared materials.

## Proof (`docs/shots/round27/vfx/`)
- `regent_sheet_third.png` and `regent_sheet_high.png` (third person, war-table): warded bearers and Regent; the unward at
  two moments; the sweep; the lunge; the rune ring's tell, strike and cracks. Frames in `regent/`.
- Fixed on the way: the first player run showed the Hovl swings white and gold (the pack's materials carry their own colour;
  now green copies), and one pass made them magenta in the player (a material copy deleted while still used; fixed).

## Open
- The sweep is placed from the Regent's position and facing (chest height 1.8 m, 1.2 m ahead); in the stand-in it sits high
  and to his left, because Hovl's Sword Slash 10 is authored off-centre. Re-check on the real Regent with his swing clip;
  Core A can pass a roll, or I re-seat it once the clip and Keep Terrace dais exist.
- Not on Keep Terrace (the boss dressing was not there when I shot). The bell sound is not this lane's.

## Files
New: `FX/Editor/GMFxRegentBuild.cs`, `FX/Runtime/GMFxRegent.cs`, materials `Regent_*`, `Regent_Hovl_*`. Changed:
`FX/Runtime/GMFxSheet.cs` (regent shot), `FX/Editor/GMFxPlayerBuild.cs` (PlayerR27Vfx), `FX/Editor/GMFxBuild.cs`.
