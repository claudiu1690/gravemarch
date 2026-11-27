# Round 39 Signals player proofs

## Pass 2 rerun with the take1 baseline

Run this block in Windows PowerShell. It builds the After player through the lane wrapper, captures three 1920x1080 fields plus two lines in a native 1280x720 player, and checks the new evidence against take1.

```powershell
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\rules'
Set-Location -LiteralPath $lane
$scripts = Join-Path $lane 'Tools\r39_signals'
$proof = Join-Path $lane 'docs\shots\round39\signals'
$tag = 'take2'
.\Tools\RunUnity.ps1 -projectPath $lane -Method Gravemarch.CoreEditor.GMR39Signals.Player -Log Builds\r39_signals_take2_build.log -SaveDir Builds\testsave_r39_signals\editor_take2
& "$scripts\run_signals.ps1" -Phase Fields -Tag $tag
python -B "$scripts\check_signals.py" $tag --reuse take1
if ($LASTEXITCODE) { throw 'Signals check failed. See the terminal and measurements.json.' }
```

The build log should contain `[GMCoreBuild] player Succeeded`. Four normal-window players should exit with `[Signals] restored=True`. Each launch uses a separate in-copy save and log. The wrapper and player runner check for protected owner players. The checker writes `runs\take2\measurements.json` and `runs\take2\comparisons\` under the proof folder and prints `PASS` when all checks succeed. A partial Fields run can resume with `-Only` and the missing case names.

`--reuse take1` reads the original Hold/March/Arena/Keep pictures, control logs and both audio/video windows from take1. The field PNGs, field timing/sound logs and 720p lettering must all come from take2. The JSON records each source tag. The take1 movies document timing and mix with the earlier lettering and lighting. The revised visuals are in the new field and 720p pictures. To record an updated movie as well, run `& "$scripts\run_signals.ps1" -Phase Video -Tag $tag`, then check with `--reuse take1 --encode`.

### What to review in take2

- In each `after\<field>\proof`, compare `sky_1.png`, `sky_2.png` and `sky_3.png`. The proof records the authored landscape before combat spawns. For each exposure it uses the same pose and lens and masks gameplay meshes and shadows, particles, transient lights, decals and canvases for one frame. The PNG analysis uses every pixel. Act 2 must be 75–85% of act 1 and act 3 must be 57–67%. Act 3 saturation must meet or exceed act 1.
- The runtime adjusts scene-light colours using per-field RGB gains derived from take1. Gate receives the largest brightness correction. Heath gains more blue at dusk to move the amber-lit field through the desaturated midpoint. The prescribed sun, ambient and fog settings and the six-second transitions still have independent checks.
- `comparisons\captain.png` shows the old subtitle and the new Herald on the same quest strip art. The checker measures contiguous rows of bright letter pixels inside the rendered text bounds. The take1 reference measures 13 px for the old subtitle and 15 px for the first-pass Herald. Each new 1080p line must meet the original subtitle height and a 22 px floor. `after\small\proof\line_captain.png` and `line_shrine.png` must each be 1280x720 with at least 15 px of lettering. It also checks that the line fits the strip and that its measured height scales with the viewport.
- `shrine_fading.png` and `shrine_dim.png` use the same view centred on the live shrine marker. Combat visuals and floating labels are hidden for those frames. The marker displays its actual kills / need and its gameplay alpha. The brighter exposure is taken with 7–9 seconds left and the dimmer with 1–4 seconds left. The checker requires at least 0.38 alpha separation. `comparisons\shrine_flicker_<field>.png` places native-resolution crops of both centres side by side.

## Complete reproduction from the seam (optional)

For a fresh baseline on the prepared `74880b8` copy, run the following sections in order under a fresh tag. The Before runs photograph the original HUD first. For the pass 2 rerun use the single block above.

### 1. Build and photograph the original HUD

```powershell
$ErrorActionPreference = 'Stop'
$lane = 'E:\Projects\Gravemarch_lanes\rules'
Set-Location -LiteralPath $lane
$scripts = Join-Path $lane 'Tools\r39_signals'
$proof = Join-Path $lane 'docs\shots\round39\signals'
$tag = 'fresh1'
foreach ($p in Get-Process Gravemarch -ErrorAction SilentlyContinue) {
    if (!$p.Path -or $p.Path -match '^E:\\Projects\\Gravemarch\\Build(?:_previous)?\\') { throw 'Protected player is running' }
}
foreach ($editor in Get-CimInstance Win32_Process -Filter "Name='Unity.exe'") {
    if (!$editor.CommandLine -or ($editor.CommandLine -replace '/', '\') -like "*$lane*") { throw 'Close the editor for this copy before staging the baseline' }
}
python "$scripts\build_before.py"
if ($LASTEXITCODE) { throw 'Baseline build or source restore failed' }
& "$scripts\run_signals.ps1" -Phase Before -Tag $tag
```

The baseline helper retrieves the eight owned gameplay/HUD/audio files from the seam with `git cat-file`. It verifies a byte-for-byte backup of the candidate under `Builds\r39_signals_baseline_sources\<receipt>`, writes the original sources and sound bank, and runs the following wrapper command. Its `finally` block restores and verifies every candidate file. Prepared fields and HUD assets are used in both builds. The opt-in proof observer is present in both so the gameplay and camera inputs can match. The debug Herald and Startled raisers are off for the baseline.

```powershell
# Executed by build_before.py while the original sources are installed
# .\Tools\RunUnity.ps1 -projectPath $lane -Method Gravemarch.CoreEditor.GMR39Signals.Before -Log Builds\r39_signals_before_build.log -SaveDir Builds\testsave_r39_signals\editor_before
```

Expect `player Succeeded`, `Verified candidate sources restored` and four successful exits. Each Before case has a `proof\hud.png` under `$proof\runs\$tag\before\`. Cold Harrow also produces `province_title.png`, `captain_banner.png` and `shrine_fading.png`. The original Hold log must show its clock, bar, pips and next-event label. After a machine interruption, the receipt printed before the build identifies the backup. From this copy, `python "$scripts\build_before.py" recover <receipt>` verifies and restores it. An unexpected concurrent source edit is preserved for inspection.

### 2. Build the Signals player

```powershell
.\Tools\RunUnity.ps1 -projectPath $lane -Method Gravemarch.CoreEditor.GMR39Signals.Player -Log Builds\r39_signals_build.log -SaveDir Builds\testsave_r39_signals\editor
```

Expect `[Signals] bank OK: 9 horn takes, 4 positional bone takes, 1 quiet wood layer` and `[GMCoreBuild] player Succeeded` at `Builds\Player_r39_signals\Gravemarch.exe`. Both build methods use the prepared project and call the existing player packager directly. The shared round 38 `GMAudioAudit.Check` still pins its totals to 104 cues and 209 WAVs. Release integration needs the shared audit counts raised to 106 and 218. That file is outside the Signals lane.

### 3. Run the fields, the control HUDs and one continuous Hold for video

```powershell
& "$scripts\run_signals.ps1" -Phase Fields -Tag $tag
& "$scripts\run_signals.ps1" -Phase Controls -Tag $tag
& "$scripts\run_signals.ps1" -Phase Video -Tag $tag
```

`run_signals.ps1` prints every fully expanded executable and argument list. It checks for a protected player immediately before each launch and waits for exit. The following arguments apply to the 1080p launches. The small case substitutes `-screen-width 1280 -screen-height 720`.

```text
-screen-fullscreen 0 -popupwindow -screen-width 1920 -screen-height 1080
-savedir <lane>\Builds\testsave_r39_signals\<tag>\<side>\<case>
-logFile <run>\player.log -soundlog <run>\sound -autotest <run>\bot
-autotestProvince <province> -battlescene <scene> -r39signals <mode>
-seed 39 -startcorner 0 -depth 1 -heldcount 0 -battles 1 -plan bone -loseat <end> -norounds -nooverview
```

`<run>` is `$proof\runs\$tag\<side>\<case>`. All candidate cases add `-heraldtest -startletest`. Only the video adds `-startskulls 1`. Use `-Only heath`, for example, to select an individual case. A fresh tag preserves earlier evidence on retries.

| Case | Province | Scene | Mode | End in battle seconds |
|---|---|---|---|---:|
| Before cold | cold_harrow | Battle_ColdHarrow | before | 155 |
| After cold | cold_harrow | Battle_ColdHarrow | field | 365 |
| After small (1280x720) | cold_harrow | Battle_ColdHarrow | small | 108 |
| After heath | hollowfane | Battle_GallowsHeath | field | 365 |
| After gate | brandholt | Battle_RedwaterGate | field | 365 |
| Before and after march | blackfen | Battle_Blackfen | control | 19 |
| Before and after arena | rimewatch | Battle_KeepTerrace | control | 19 |
| Before and after keep | pale_keep | Battle_PaleKeep | control | 19 |
| After video | cold_harrow | Battle_ColdHarrow | video | 364 |

Hollowfane is a Lord Hold. Brandholt supplies a demon Hold on the authored Redwater Gate field. The campaign's Redwater Gate province is a March. The stills bot stands at its starting spot so a shrine can expire naturally. The movie and control bots use the stock movement routine. The proof hero is invulnerable. The existing forced-result argument ends each run and exercises the real lighting restoration path.

Each field run (`cold`, `heath` and `gate`) writes the following inside `proof\`:

- `sky_1.png`, `sky_2.png` and `sky_3.png` at 60, 210 and 330 battle seconds. All three use the same player camera pose and lens. The field-only exposure and single-frame restoration are described above.
- `hud.png`, `province_title.png`, `reaping.png`, `shrine_fading.png` and `shrine_dim.png` with the actual HUD. The active shrine has one count marker, including at the screen edge. Its last ten seconds are shown by flicker and dimming. The staged pair records the kill count in two phases of the live flicker.
- `line_captain.png`, `line_shrine.png`, `line_warden.png`, `line_surge.png`, `line_elites.png` and, on a Lord Hold, `line_lord.png`. Gate supplies the demon surge and Ember Captain wording.
- `palette.png` after the act 3 fade. This separately staged colour witness uses a real ranked captain, a second soldier bearing the shipping March enrage effect, and the shipping pale-gold ground FX. It leaves the round 31 encounter rules off. Review the hero lighting, visible eye glow, ranked red, magenta and gold in the image.

The seam test raiser reads the published event names/times and calls Herald four seconds before each supported event. Its screen bearings are fixtures because the old director places the enemies when they rise. North is up on the rendered camera, which also determines the real Herald text. The seam's `Ending` marks the start of the Lord entrance at 360 seconds. The body follows during that entrance. Once Plan and Opening land, launch without `-heraldtest` and `-startletest` to observe the real publishers. The expected schedule and fixture bearings below describe this unmerged lane.

### 4. Measure, compare and encode

```powershell
python "$scripts\check_signals.py" $tag --encode
if ($LASTEXITCODE) { throw 'Review the failed Signals checks and the raw receipts' }
```

This uses Python 3.8+, FFmpeg and ffprobe. The script decodes the original PNGs as RGB24. It averages Rec.709-weighted brightness in display RGB over every pixel, and averages HSV saturation over the same pixels, counting black as zero saturation. `measurements.json` records the absolute values and the ratios to act 1 for each field. Expected results:

| Check | Pass |
|---|---|
| Mean brightness on each field | Act 1 = 100%, act 2 = 75-85%, act 3 = 57-67% |
| Mean saturation | Act 3 at least act 1 on every field |
| Sun / ambient / fog | Act 2 0.80 / 0.85 / 1.15, act 3 0.62 / 0.70 / 1.30 of entry. Linear fog distances also contract. |
| Fades and restoration | Starts within 0.2 s of 180 / 315 s, duration 6.0 s +/-0.15 s. Each run logs entry/result values and `[Signals] restored=True` from an independent readback. |
| Horn | Every expected request played, far or close take matched, actual battle banner or skull spawn 4.0 s +/-0.2 s after source playback started |
| Text | One displayed line per Herald for 3.0 s +/-0.15 s, with the expected name, article, faction and screen bearing |
| Startle | Six synthetic requests at 2-4 s. Five plays and one rate-limited drop. No four plays inside a rolling half-second. Both layer voices share the soldier position. |
| Isolated modes | March road, Arena wave count and Keep bearer display match the original HUD at the same battle time. Zero horn/startle plays there. |
| Hold | Objective and kills visible, main clock, bar, pips and next event hidden. Shrine count only. Reaping countdown visible after 5:00. |

`comparisons\` contains 3840x1080 pairs with the original image on the left and the candidate on the right. Compare the Hold HUD, province title, captain announcement, shrine, March, Arena and Keep. Per-battle `sound\battle_*.log` contains the requested/played summaries, actual take names, times and startle positions. Inspect the player pictures and listen to the encoded mix in addition to the numeric checks.

**Movie capture.** The video run plays one six-minute Hold. The game captures the final framebuffer and master mix at 30 fps for the 1:30-3:30 and 5:00-6:00 windows. Each window has numbered JPEGs, a 32-bit float `mix.wav` from Unity's `AudioRenderer`, and `capture.txt` with actual battle start/end, frame count, rate, channels and sample count. Frames during a choice retain matching audio. The seam's first captain rises at 1:00. The video uses the existing one-skull reinforcement at 2:00, and the test Herald also covers that reinforcement. The checker matches it to the actual captain spawn count. Encoding produces `after\video\proof\video_90\hold.mp4` and `video_300\hold.mp4`. It checks continuous frames, positive non-clipped audio and A/V duration within one frame.

## Player-facing changes and sound manifest

The Hold suppresses `THE CAPTAIN RISES`, `A SHRINE WAKES`, `THE WARDEN RISES`, `THE DEAD CHARGE`, `THE DEMONS CHARGE`, `AN ELITE RISES`, `TWO ELITES RISE`, `ACT II` and `ACT III`. During a Lord entrance it also suppresses the faction's fall-back announcement with "Their lord comes for you." and the named entrance with "Face him alone." The vault fall-back instruction, province title, victory/defeat, Warden and shrine results and Reaping retain their existing presentation. A Herald takes the banner strip immediately. Simultaneous Heralds share the strip with a row per warning, each with its own expiry. Any interrupted result resumes afterwards.

The serialized clip manifest is `Assets/Gravemarch/Audio/Resources/GMSoundBank.asset`. The nine unedited licensed WAVs live in `Audio/Clips/Story/`. The existing `GMAudioImporter` imports them as preloaded stereo PCM at 48 kHz. Keep the nine WAVs with their matching metadata when moving the lane because the repository ignores WAV payloads and the shots directory.

| Sound key | Pack takes, in manifest order | Per-take trim in dB |
|---|---|---|
| `war.horn`, captain/shrine/surge/elites | `Comedy_Cartoon/battle_viking_horn_call_far_01..05.wav` | -7.8, -10.7, -11.1, -11.0, -10.3 |
| `war.horn`, Warden/Lord | `Comedy_Cartoon/battle_viking_horn_call_close_01..04.wav` | -6.8, -9.0, -9.0, -9.2 |
| `soldier.startle` | Existing `Combat/bone_break_neck_snap_crack_01..04.wav` plus `wood_block_sticks_hit_clap_rattle_05.wav` | -11, -11, -12, -12. Wood -22. |

The far takes target -19.5 LUFS and the near takes -18.7 LUFS before master gain. Round 38's battle music is approximately -22.7 LUFS after its slot trim. Skill and Sigil attacks briefly duck the horn by up to 5 dB. The single horn key carries both take groups and there is no bell routing. The owner's listening pass decides the final horn choice.
