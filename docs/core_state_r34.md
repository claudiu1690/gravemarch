# Core A state, round 34: build, proofs for Sound and Fixes (2026-11-25)

Brief: `docs/briefs/r34_round.md` (Opus Core A). Codex wrote both lanes without Unity; this is the first compile, build
and play. Test player: `Builds/Player_r34_test` (`GMCoreBuild.PlayerR34Test`: GMAudio audit, then the r33 test steps, GM_DEBUG;
`PlayerR34Quick` = scripts only). **`Build/` and `Build_previous/` not touched**; no Gravemarch.exe ran from either during
this work (checked before every build and run; the runner refuses to start while any Gravemarch.exe runs). Every run used
`-savedir` under `Builds/testsave_r34/`, one exe at a time, each stopped (all exited on their own). Runner:
`docs/shots/round34/opus/run_r34.ps1` (`<name> <w> <h> <args>`), batches `run_holds.ps1`, `run_cam*.ps1`, `run_rest.ps1`,
`run_last.ps1`, `run_sig.ps1`; contact sheets `sheet.py`. Note: the display now runs at **165 Hz** (round 33: 60 Hz), so
vsync'd fps and "hitch" counts (frames over 9.1 ms) are not comparable with round 33's numbers.

## Compile and build
- First full build with both Codex lanes as delivered: **0 errors** (`docs/core_r34_test_build.log`: `GMAudio check OK |
  68 cues | 118 imported WAVs | 5 mixer groups`; player Succeeded, 1972 MB). 540 warnings, none new in kind.
- Four script-only rebuilds after my edits below, all 0 errors (`docs/core_r34_quick_build{,2,3,4,5}.log`).
- Codex's `R34FixesBuild.Player` (into `Builds/Player_r34_fixes`) was not used; one combined player instead.

## Fixes proofs: the three Holds (seed 1, default autopilot, `docs/shots/round34/opus/hold_*`)
Codex's runner had the right province ids (`blackfen` = Gallows Heath field, `graven_hollow` = Vesper Abbey,
`cold_harrow`). I used my runner with the same arguments (Cold Harrow at 1920x1200 like the round 33 teal frame).

| Hold | Result | Level at 6:00 | Camp woke | Damage taken by kind | Exceptions |
|---|---|---|---|---|---|
| Blackfen (Gallows Heath, Elite) | **won**, champion fell, 6:27 | 15 | **3:27**, opened 4:12 | bolt 404, brute 254, elite slam 78, champion 70, arrow 67, champion slam 49, skeleton 23 (total 690) | 0 |
| Graven Hollow (Vesper Abbey, Lord) | **won**, the Lord fell, 6:54 | 16 | **0:38** (Act I strength), opened 1:32 | bolt 614, arrow 336, brute 317, skeleton 278, lord lane 119, runner 88, lord 64 (total 1142) | 0 |
| Cold Harrow (Treasure) | **won**, the vault, 6:06 | 13 | 5:30 | bolt 588, skeleton 223, brute 154, elite slam 131, captain 42 (total 693) | 0 |
| Cold Harrow again, after my camera fix | **won**, the vault | 15 | 2:40, opened 4:15 | bolt 600, skeleton 392, brute 148, elite slam 131 | 0 |

- Round 33 (same seed): Blackfen lost at 3:50 (camp woke 3:19), Graven Hollow lost at 2:39 (camp woke 1:34). Both win now.
- Codex's warning: Blackfen woke the camp at 3:27, after the ramp ends (full strength), and still won with the hero at
  32% lowest health; elite slams did 78 (round 33: 440). This seed's win does not prove the camp is safe after 3:00; it
  was not retuned.
- **Camp damage share: not measurable yet.** `Hero.DamageBy` pools bolts from every caster and slams from every elite;
  Codex's note stands (needs the attacker's camp serial carried to the hit). Bolts are still the largest source in all three.

## Camera (Fixes lane)
### What I found
- With Codex's occluder as delivered, the Cold Harrow statue moment was **still unplayable**: at 0:46 and 1:00 the screen
  was filled with bright teal flame shapes and the hero hidden (`hold_coldharrow/04_battle_046s.png`,
  `hold_coldharrow/33_banner_thecaptainrises.png`). The camera pass logged the cause: World's **Wightlight cards**
  (`Card_1/Card_2`, additive `World_Wightlight`, render queue 3000) were treated as occluders; their fade copy (URP Lit,
  alpha blended, the glow texture as albedo) drew them as solid lit teal flames across the lens. That is also what round
  33's all-teal frame was.
- **Fix (mine, `Core/Camera/CameraOccluders.cs`)**: renderers whose materials are all transparent (queue >= 3000) are no
  longer occluder candidates; a glow card the lens is inside or within 2 m of is not drawn until the lens leaves.
- After the fix, same seed, same moments: `coldharrow_0046_0100_before_after_glowfix.png` (top: Codex's code; bottom:
  fixed). 0:46 and 1:00: the field and the hero clear, the big statue faded at the left.
  (`hold_coldharrow_glowfix/04_battle_046s.png`, `.../33_banner_thecaptainrises.png`).

### Dedicated camera pass (`-campass`, new in `AutoPilotR34.cs`)
At 0:03 the bot stops, the hero is made untouchable and walked (1.5 m/s, small teleports) away from each big
statue / tower / gate / gallows / tall piece, so the real game camera (rig, collision, occluder) passes through it, once
in third person and once high. Every frame logs the piece's opacity, whether it is drawn and the lens's distance to its
box (`campass.txt`); a "pop" = an opacity jump of 35%+ in one frame. Shots `34_cam_<n>_<piece>_<third|high>_<a|b|c>.png`
(a: piece between camera and hero, b: lens at the piece, c: through), sheets `sheet_<n>_<piece>.png`.

| Field | Pieces passed | Set-piece pops | Verdict |
|---|---|---|---|
| Cold Harrow (`campass_coldharrow/`, after fix) | north Wall Gate (18.8 x 15 m), cemetery gate, gallows, 3 x big statue | **0** | statues: 45% fade, hero visible through, lens contact fades to 0 smoothly. Gate/gallows: see below |
| Gallows Heath (`campass_gallows/`) | GallowsTree (11 m), 2 x gallows (6 m), 2 x cemetery gate | **0** | tree and gallows fade cleanly, no teal, no pop |
| Vesper Abbey (`campass_vesper/`) | statue (people), tent, 2 x dead tree, 2 x banner | **0** | all clean (the Abbey's big SM_Prop_Statue_02s were not found as live renderers; the bot route shots are clean) |

- **Popping that remains (small dressing, by design since round 31):** pieces under the set-piece size (Cold Harrow's
  cemetery gate 4.9 m, its gallows 4.3 m, Gallows Heath's cemetery gates 3.2 m) are switched off whole when between camera
  and hero and come back in one frame when clear (logged pops 0 -> 100% at 1.15 m from the lens, both views). Visible as a
  gate vanishing / reappearing. Not changed.
- **Open:** high camera over Cold Harrow's north Wall Gate (`campass_coldharrow/sheet_1_SMBldWallLGate02.png`, high a/b):
  the wall fades to 0 correctly, but the camera then hangs over the Wight Gate where green-teal flame effects fill the
  view (not mesh renderers, not occluders; likely the gate's fire particles). Only when the hero stands right at the north
  gate with the high camera.
- **Open:** in tight corners the rig still ends up behind a solid wall with the hero hidden by a faded plant
  (`hold_coldharrow_glowfix/04_battle_086s.png`, 1:26). Collision/occluder tuning, not the statue bug.
- Bot-route shots checked for every Hold (`hold_*/sheet_battle.png`): no teal frames after the fix.

## Sound (Sound lane)
Logs: `docs/shots/round34/opus/<run>/sound/battle_*.log` (per battle) and `session.log` (whole run, new).

| Run | Result | Peak voices / 24 | Notes |
|---|---|---|---|
| Horde, Cold Harrow, **301 alive** (`sound_horde300`, `-hordefill 300 -lordsigil -sounddebug`, hero untouchable) | won | 18 | 9350 deaths folded into crowd cues; death.bone 414 (peak 4), death.many 327 (peak 4) |
| March, Redwater Ford (`sound_march_redwater`) | lost 5:08 (bot stuck at 39%, see below) | 16 | demon deaths, flesh hits, hurt 59 |
| March rerun (`march_redwater_rerun`) | won 3:07 | - | |
| The Pale Regent (`sound_regent`) | won | 16 | bell 3, standard.falls 3, sweepTell 30 / sweep 17, lunge 11, slam 5, runes 19, burst 10 |
| Emberford (demons, `-lordsigil`) | won | 20 | highest peak |
| Cinderwick (`-carrysigil frost -startskills aegis`) | won | 18 | aegis, sigil.frost, amb.cinder |
| Cold Harrow with `-carrysigil hex / blood / iron` | won x3 | 16-18 | each Sigil release |
| + the 3 Hold runs and 4 camera passes | | 13-19 | |

- **0 exceptions** in all 22 player runs. Peak voices never above 20 of the 24-source pool.
- **Every cue fired at least once across the runs except `click`**: the autopilot drives the menus by requests, never
  presses a UI button, so `click` is unproven in a log (`hover` fired 44 times). `amb.map` / `amb.mapDrone` fire on the map
  (session logs).
- **Firing often:** `pickup` (XP / Grave-iron): 7896 plays and 21293 refused requests over all runs; about 2-3 plays a
  second all battle (Cold Harrow 739 in 6:06, horde 1160). Capped (peak 2 voices) so not noise in the log, but the most
  frequent cue by far; worth the owner's ear. Next: `step.*` ~1.7/s, `swing` ~1.3/s, `death.bone` / `hit.bone` capped at 4.
- **fps:** A/B on the same 300-horde run with the sound manager off (`-nosound`, new): with sound fps average 92, 1% low
  28, main thread median 8.9 ms (12 typical frames); without sound 96 / 33, main 9.4 ms. **No measurable cost** (the
  difference is run-to-run noise; at 300 alive the game is CPU-bound either way, GPU 5.5 ms). Normal Holds peak at 90-110
  alive.
- **Log location fix (mine):** the sound log file is now written only with `-soundlog <dir>`, `-autotest <dir>` or
  `-savedir <dir>`; a normal player run writes nothing (Codex's fallback wrote to `%LOCALAPPDATA%/Gravemarch/SoundLogs`)
  and logs nothing to Player.log. Verified by code; not run as a normal player (that would use the owner's LocalLow save).

## March stall (not round 34)
`sound_march_redwater` lost: the bot stuck against a cooking-pot prop after the first wall (road 39% from 1:00 to 5:08).
The rerun with the same build and seed won at 3:07, and the **round 33 test player on today's machine also lost**
(`march_redwater_r33player`, stalled at 75%). Bot path flakiness, not a round-34 change.

## Edits I made (all noted)
- `Audio/GMAudio.Events.cs` (Sound lane): `LogRoot()` returns null on normal runs (no file, no Player.log table);
  `-soundlog <dir>`; `WriteSessionLog()` (whole-run totals to `session.log`, test runs only).
- `Audio/GMAudio.cs` (Sound lane): session counters per cue; `-nosound` turns the manager off (frame-time A/B only).
- `Core/Camera/CameraOccluders.cs` (Fixes lane): transparent glow renderers are not occluders; `GlowAtLens` hides a glow
  card the lens is inside / within 2 m of.
- `Core/Scripts/AutoPilotR34.cs` (new): `-campass`, `-hordefill N`. `AutoPilot.cs`: the bot stands still during the pass.
  `AutoPilotR31.cs`: calls `R34Tick`.
- `Core/Editor/GMCoreBuild.cs`: `PlayerR34Test`, `PlayerR34Quick`.

## Open issues
1. Camp damage share needs attacker attribution (Codex's note); Blackfen's post-3:00 wake won this seed but is untested
   across seeds.
2. Small dressing (gates 3-5 m, small gallows) still pops off/on in one frame (round 31 rule).
3. High camera at Cold Harrow's north gate sees the gate's teal flame effects up close.
4. Tight corners: camera behind a wall, hero hidden (Cold Harrow 1:26).
5. `click` cue not proven in a log; `pickup` very frequent.
6. The display is now 165 Hz: future fps comparisons need `-fpscap 60` or the same refresh rate.

## Final build (lead's GO, 2026-11-25)
- Before: no Gravemarch.exe running (tasklist), no Unity on this project. Build/ held r33 (Assembly-CSharp 16:48:18).
- `GMCoreBuild.PlayerR34Final` (new; as `PlayerR33Final`, GM_DEBUG on, plus the GMAudio audit first). Its `KeepPrevious`
  mirrored Build/ into Build_previous/ (robocopy /MIR, exit 1 = copied) before writing. Log `docs/core_r34_final_build.log`:
  `GMAudio check OK | 68 cues | 118 imported WAVs | 5 mixer groups`; player Succeeded, 1970.5 MB, 0 errors.
- **Build/**: Assembly-CSharp **2026-11-25 20:42:31**. **Build_previous/**: r33, **16:48:18**.
- Smoke from `Build/Gravemarch.exe`, one run at a time, seed 1, 1600x900, saves in `Builds/testsave_r34final/<run>`
  (`docs/shots/round34/final_build/run_final.ps1`). Sound logs in `<run>/sound/` (the `-autotest` folder takes precedence
  over `-savedir`). Sheet: `final_sheet.png` (mid-battle 2:06 + result screen per run; the result screens are covered by the
  vault / reward picker, as in round 33).

| Run | Result | Level | Camp woke | Peak voices | Exceptions / sound errors |
|---|---|---|---|---|---|
| Cold Harrow Hold | won (the vault) | 13 at 6:00 | 5:53 | 17/24 | 0 / 0 |
| Gallows Heath Hold (Blackfen) | won (champion), 6:49 | 13 at 6:00, final 15 | 6:30 | 18/24 | 0 / 0 |
| Vesper Abbey Hold, Graven Hollow (Lord) | won, the Lord fell, 6:51 | 16 at 6:00 | 1:30 | 17/24 | 0 / 0 |
| Emberford Hold | won (the vault) | 17 at 6:00 | 2:19 | 19/24 | 0 / 0 |
| March, Redwater Ford | won at 2:57 | 12 | - | 15/24 | 0 / 0 |
| The Pale Regent | won, the Regent fell at 4:48 | 13 | - | 17/24 | 0 / 0 |

(Round 33's final lost Gallows Heath and Graven Hollow on the same seed.) All test exes exited; none running.

- **Normal launch writes no sound log (code check):** `GMAudio.LogRoot()` returns a folder only for `-soundlog <dir>`,
  `-autotest <dir>` or `-savedir <dir>`, else null; `CloseBattle` returns before `Debug.Log` and the file write when it is
  null, and `WriteSessionLog` does the same. So `Build/Gravemarch.exe` with no arguments writes no sound log anywhere
  (no `%LOCALAPPDATA%/Gravemarch/SoundLogs`, no table in Player.log).
