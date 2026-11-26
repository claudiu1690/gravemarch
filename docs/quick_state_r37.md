# Quick lane · round 37

## A. Sound

**Player proof is blocked.** Both Unity 6000.6.5f1 launches through the lane wrapper exited with code 198 before import or compilation. The license client returned zero matching entitlements. The requested player, fights, WAV and MP4 could not be produced. Runtime exception counts, music starts and gain, peak voices, drops, skill and Sigil plays, and master headroom are unmeasured. [Unity build log](quick_r37_sound_build.log)

**Controls.** Buttons, cards, numbered card shortcuts, options, gear tiles and province tags use `click`. Salvage plays it once when the hold completes. There is no extra card page-turn or hold reward. The shared hover uses a fixed take and a 120 ms global guard. Province terrain and marker colliders use the same hover through `MapPan`. Announcements, gear rewards and level offers keep their event sounds. The prefab and map source inventory covers 142 activating controls, 48 hover-only targets and 20 world provinces. [Control inventory](shots/round37/quick/sound/menu_controls_source.tsv)

**Pale Keep.** Round 36 started the score after clearing the pool, and its allocator protected loops already playing. The drum recording measures −18.2 LUFS before the old −16 dB fader. The Keep adds wind and drone, loses the +3 dB quiet-field lift at ten enemies, and repeatedly triggers the story duck through Regent tells. A bearer bell could cut music by 18.4 dB during its lead-in, with another 6 dB possible during a Sigil. These are source-level findings. Their relative contribution during the owner's fight still needs a capture.

Music now has its own priority-zero source outside the 24 SFX voices. Battle and Lord share one playhead. Story or bell ducking costs at most 1.5 dB, a Sigil 2 dB, and a pressed skill 1 dB. Overlapping combat ducks take the strongest dip. Pause and pick screens lower music by a further 3 dB. The recorded ending keeps its deliberate fade. The Keep scene has no serialized AudioSource and the mixer has one default snapshot. With default faders, the calculated music gain during unobstructed combat ranges from −11.94 to −6.94 dB. The new `-soundlog` samples the live source, playhead, virtualization, faders, effective gain and SFX occupancy every second.

| Cue group | Round 36 dB | Round 37 dB | Change |
|---|---:|---:|---:|
| Enemy deaths, fallen standard and hurt vocal | −15.54 to −2 | −20.54 to −7 | −5 |
| All four footstep surfaces | −11.30 to −5.94 | −17.30 to −11.94 | −6 |
| Ordinary swings, hits, physical Regent attacks and metal tells | −16.41 to −2 | −20.41 to −6 | −4 |
| Ten skills, contacts, renewals and evolution hits | −29.054 to 0 | −26.054 to +3 | +3 |
| Sigil charge, releases and follow-ups except Bone pulse | −30.08 to −4.642 | −27.08 to −1.642 | +3 |
| Bone Sigil pulse | 0 | +1.5 | +1.5 for transient headroom |
| Battle / Lord music | −16 | −8 | +8 |
| Keep wind / Keep drone | −18.05 / −30.02 | −21.05 / −36.02 | −3 / −6 |

Values are authored take and layer gains before variation, distance and user faders. The project has hero footstep hooks and no separate enemy walking cue. The audio files retain their round 36 PCM.

**Checks run.** Standalone Roslyn compiled the player with `GM_DEBUG`, editor runtime and editor build/audit assemblies against the lane's Unity references. All returned zero errors. An independent check resolved 94 cues, 190 WAVs and five mixer groups and checked all take/layer deltas and clip load/codec sidecars. The control inventory traces serialized components and handlers. Unity's own `GMAudioAudit.Check()` and per-control event test still require a licensed editor. [Compiler results](shots/round37/quick/sound/compiler.txt) · [Bank check](shots/round37/quick/sound/bank_check.txt)

**Proof entry points.** `Gravemarch.Core.Editor.GMAudioR37Quick.Player` runs both editor checks and requests the same build kind as round 36. The PowerShell runner passed parsing and stopped at the missing lane executable. It requests a full Pale Keep fight, 110 seconds of Cold Harrow, and the allowed 50-second Cold Harrow capture with max skills and a Frost Sigil. The existing capture starts three seconds into battle. The runner checks per-run exceptions and music continuity, summarizes plays and drops, muxes the video, and measures the float WAV peak. [Player proof runner](shots/round37/quick/sound/run_sound.ps1)

**Files.** The runtime changes are in `Audio/GMAudio.cs`, `GMAudio.Events.cs`, `GMAudioButton.cs`, `GMAudioHover.cs`, `GMSoundBank.cs`, `Resources/GMSoundBank.asset`, `Core/Camera/MapPan.cs`, `Core/Scripts/RegentEndingSound.cs`, and the UI scripts `GMHoldButton.cs`, `GMLevelUpScreen.cs` and `GMSkillSlot.cs`. Editor changes are in `GMAudioAudit.cs` and `GMAudioR37Quick.cs`. Both new C# files have Unity meta files. The lane's `Tools/RunUnity.ps1` now skips the restricted WMI query when no Unity process exists and waits on a process with an unknown project path.

### A measured (dispatcher, 2026-11-26)

The dispatcher ran Unity outside Codex's sandbox: `GMAudio check OK | 94 cues | 190 imported WAVs | 5 mixer groups`,
`R37 menu audio OK | 184 controls` (every control plays exactly one `click` and one `hover`:
`shots/round37/quick/sound/menu_controls.txt`). `run_sound.ps1` from `Builds/Player_r37_quick`, 0 exceptions in all three:

| Run | Result | Peak SFX voices | Music | Effective music gain (1 s samples) |
|---|---|---:|---|---|
| Pale Keep, full fight | victory | 21/24 | `music.Battle` 1 start, 0 drops, playing and not virtual in all 278 samples | -11.94 to -6.94 dB |
| Cold Harrow, 110 s | (cut at 110 s) | 17/24 | 1 start, 0 drops, 115 samples | -11.94 to -6.94 dB |
| Sound video, Cold Harrow 50 s | – | 15/24 | 1 start, 0 drops | -11.94 to -6.94 dB |

- Video with the game's own sound: `shots/round37/quick/sound/r37_sound_video.mp4` (50 s; master WAV peak -0.72 dBFS,
  no clipping). Per-run tables of plays/drops per cue group in `shots/round37/quick/sound/<run>/summary.txt`.
- Pale Keep drops are the hero's skill *contacts* (lance.hit 300, shards.hit 697, witchmark.hit 182) from the 80 ms
  contact limit, as in round 36; skill casts themselves 1-9 drops; Sigils 0.
- Kept from Codex: music under the pause / level-up / Sigil-choice screens is now 3 dB down instead of silent, so the
  Keep's many level-ups no longer cut the score. Revert in `GMAudio.MixVoice` if the owner wants silence there.
- Not verified: listening by ear (the owner decides the mix); the conquest-map hover by a real mouse (source and prefab
  check only).

## B. Combat

The additive body rim has been removed from gameplay and the round 36 lighting capture. The hero, horde, captains, bosses, Lords and Regent use the existing body key (0.75), top (0.45) and texture self-light (0.08). The install log now ends in `edge glow off`. The unused shader remains in Resources.

Automatic sword swings prefer the exposed Regent within 3.3 m. A nearer enemy can still take the swing when he is farther away. The same rule applies to auto-cast and always-on abilities for both player and bot. Projectiles acquire him within 18 m, targeted ground zones within 12 m, and strikes within their attack reach. Grave Circle and drifting zones remain centred on the caster. Witchmark keeps its primary homing target while he can take damage. Marrow Shards can reach him at 18 m while other targets keep their ordinary 12 m contact range. Swing and projectile contacts favour him when bodies overlap inside the hit shape. The normal hit caps still apply.

The Regent spawns with `RegentNightHp x TierHp`. His blows use the DK 4 duel multiplier of `1.6 x PactDmg`. The source comparison covered the bearer schedule, two 30-second duels, 20% duel cap, final phase and spells.

| Tier | Factor | Authored health |
|---|---:|---:|
| Night | 1.0 | 72,000 |
| Storm | 1.6 | 115,200 |
| Eclipse | 2.4 | 172,800 |
| Tier 4 | 3.4 | 244,800 |

**Player results are to be measured by the dispatcher.** This includes both runs' depth and logged health, three banner times, two duel percentages, final-fight duration, kill time, eligible AutoAim seconds and exception counts. Three-field images and visual acceptance are pending. The Night target is 45 to 60 seconds after the last banner, with 40 to 65 seconds accepted. The starting health is still 72,000.

**Offline checks.** Unity 6000.6.5f1 standalone Roslyn compiled the GM_DEBUG player and editor runtime against the lane's Bee references with 96 warnings each. The editor build/audit assembly compiled against the fresh editor runtime with 112 warnings. All three returned zero errors. An isolated managed harness ran 21 checks on the source targeting methods using stand-ins for Unity objects and positions. It covered simultaneous nearer enemies, range boundaries and fallbacks, ward and rising immunity, death, manual aim, the Lord duel, and overlapping targets at the swing cap. A source search found the rim shader name and GUID only in the shader and its own metadata. The lighting setup, per-field tints and self-light method matched the prior source. PowerShell parsed the runner. Offline fixtures exercised report and image processing, exception detection, the depth comparison, eligible-second counts and the one-time retune calculation.

**Dispatcher run.** From the lane root, with the owner's player closed and the Unity editor available, run the following commands. The wrapper log and player outputs stay in the lane. The runner is under the repository's ignored `docs/shots/` tree and needs explicit inclusion in the dispatcher's commit. [Combat proof runner](shots/round37/quick/combat/run_combat.ps1)

```powershell
.\Tools\RunUnity.ps1 -projectPath E:\Projects\Gravemarch_lanes\quick -Method Gravemarch.Core.Editor.GMAudioR37Quick.Player -Log docs\shots\round37\quick\combat\build.log
.\docs\shots\round37\quick\combat\run_combat.ps1
```

- **Balance and targeting.** Both visible 1600x900 runs use Night, seed 1, greatsword, vsync, normal skill progression and isolated saves. The first uses the map depth and the second uses GM's `-depth 1` override. The runner compares the observed depths and health lines. If the baseline win falls outside 40 to 65 seconds, its summary supplies the single replacement value, `72000 x 50 / measured seconds` rounded to the nearest 1,000. After changing `RegentNightHp`, rebuild and run the script with `-FightsOnly` to repeat both fights. The depth comparison does not drive tuning.
- **Logs.** Each run prints its summary and saves it in `docs/shots/round37/quick/combat/runs/<session>/<run>/summary.txt`, alongside `player.log`. Each fight also writes `report.txt`. The session's `comparison.txt` records both depth/HP pairs. In the autotest log an `[AutoAim]` row covers one sampled battle second while the Regent can take damage. A second is eligible if at least one targeting decision had him within that attack's reach. It counts as Regent only if every eligible decision chose him. The runner reports both the share of eligible seconds and the raw choice counts. Saves use `Builds/testsave_r37_quick/combat/<session>/<run>/`.
- **Images.** Under `docs/shots/round37/quick/combat/shots/<session>/`, `pale_keep/` receives the Regent close-ups and available gameplay duel/final frames. `cold_harrow/` and `cinder_seat/` receive HUD-free `body_high.png` and `body_low.png`. These two photo runs use the old crowd staging and camera positions, with the installed lights active. The runner checks field identity, hero and enemy renderer counts, frame size and central image content. The dispatcher judges the bodies in the images.
- **Before views.** The round 36 body-light and Regent shot folders are absent from this copy. The round 36 handoff identifies the same Regent camera events under `docs/shots/round36/regent/pass6/fight/01_warded.png` and `03_final.png`. Two pre-combat images actually present in this lane show the first duel and the final fight. Their player log records the old 0.9 rim. [Duel before](shots/round37/quick/sound/pale_keep/12_regent_duel_1.png) and [Final fight before](shots/round37/quick/sound/pale_keep/12_regent_final.png)

### B measured (dispatcher, 2026-11-27)

Player `Builds/Player_r37_quick` (GMAudioR37Quick.Player: `GMAudio check OK | 94 cues | 190 imported WAVs | 5 mixer groups`,
`R37 menu audio OK | 184 controls`). Every run below: 0 exceptions, `[BodyLight] installed: ... edge glow off`.

| Pale Keep run (Night, depth 5 unless noted) | Regent health | Banners fell | Duels | Final fight | Kill | Result |
|---|---:|---|---|---:|---:|---|
| seed 1, `-depth 1` (runner) | 72,000 | 49 / 102 / 160 s | 19% / 20% | **44 s** | 204 s | won, level 13 |
| seed 2 (r36 final-build args) | 72,000 | 52 / 111 / 154 s | 20% / 20% | **49 s** | 203 s | won |
| seed 2 + `-regentshots` | 72,000 | 44 / 102 / 154 s | 16% / 20% | **48 s** | 201 s | won |
| seed 3 + `-regentshots` | 72,000 | 41 / 100 / 160 s | 10% / 17% | 75 s | 235 s | won |
| seed 1 (r36 final-build args; and the runner's greatsword run) | 72,000 | 50 s | died in duel 1 | – | – | **lost at 70-72 s, level 5** |

- Health no longer moves with depth: depth 5 and depth 1 both log `Regent 72000 health` (`combat/runs/20261126_235718_776/comparison.txt`).
- Final fight 44 / 49 / 48 s in three of four wins (target 45-60, accept 40-65); seed 3 75 s. **72,000 kept, no retune.**
  Whole battle about 3:20-3:55 (round 36: 5:08).
- Auto-aim: in the won runs 96-123 of the sampled seconds target the Regent; every second in which he was exposed and
  within an attack's reach chose him (runner: 20/20 and 96/96 eligible seconds; 770/770 and 2,447/2,447 choices).
- **Watch:** seed 1 at depth 5 now loses in the first duel (skeletons 674 of 828 damage): the hero's sword and skills
  stay on the Regent while the court surrounds him at level 4-5. Round 36 won that seed. This is the owner's rule
  (note 6) working as asked; the bot does not step out of the court. A player can walk out. Flag for the owner/lead.
- Shots (no edge glow on any body; reviewed by the dispatcher):
  - Pale Keep: `combat/keep/regentshots/01_warded.png`, `02_duel_sweep.png`, `03_final.png`, `04_fall.png`, `05_enraged.png`;
    `combat/runs/20261126_235718_776/pale_keep_depth1/12_regent_final.png`.
  - Cold Harrow and Cinder Seat: `combat/shots/20261126_235718_776/{cold_harrow,cinder_seat}/body_high.png`, `body_low.png`.
  - Before (with the 0.9 rim): `sound/pale_keep/12_regent_duel_1.png`, `12_regent_final.png`.
- Pale Keep runner script: `combat/run_keep.ps1` (dispatcher); Codex's `combat/run_combat.ps1` failed its own check
  only because its seed-1 fight was lost.
