# Round 36 · The Pale Keep ending

Rain is the shipped cut for the first campaign victory over the Regent. The battle settles before the camera leaves the hall. The flight ends above the live Harrowmark board, the map menus slide back, and the player keeps one of three saved offers.

## Rain timeline

Times are seconds after the killing blow. Picture timings come from the dispatcher's 1080p30 captures (pass 3 and the final pass 4 share the same shot clock; pass 4 adds the wind swell and map audio handoff below). A slow load extends the moving, opaque interior and shifts later beats. **Final video:** [shots/round36/ending/ending_rain.mp4](shots/round36/ending/ending_rain.mp4) (pass 4, 1920x1080, 30 fps, AAC sound, 18.5 s, kill at 2.30 s into the file) · frame sheet [shots/round36/ending/ending_rain_frames.jpg](shots/round36/ending/ending_rain_frames.jpg) (every 0.5 s from −1 s) · per-pass takes, sheets and logs in `shots/round36/ending/p1`–`p4` (runner `run_video.ps1 -Pass pN [-V rain|zoom]`, then `python mux.py pN rain`).

| After kill | Picture, input and sound |
|---|---|
| 0–1 s | The bell rings on impact. The Regent falls and sheds pale bone dust. The hero lowers the weapon. Rumble enters at 0.23 and begins to lift as the battle mix fades out at 0.73. The Regent is down by 0.97. |
| 1–2 s | Hold the battle camera and HUD while the last grains settle. A low, filtered gust enters at about 1.05 under the rumble tail. |
| 2–3 s | At 2.20 the HUD closes and the cinematic starts. The gust strengthens. At 2.40 rain reaches the stone and the hall lighting cools and dims. |
| 3–4 s | Lightning catches the stone at 3.17. The camera climbs vertically from 3.27, with the dais shrinking below. Far thunder follows at 3.47. Keyboard and mouse skip unlock at 3.50. |
| 4–5 s | The camera clears the walls. Wind reaches its full flight level as the first cloud shoulders enter at 4.67. The hall remains visible between the closing corners. |
| 5–6 s | The climb accelerates through staggered banks. A new shoulder passes roughly every 0.4 s. Cloud thunder enters at 5.43 and cold light catches the folds at 5.53. The map load is requested at 5.67, after the first fully covered frame. |
| 6–7 s | In the reference run the new scene settled at 6.03, after two covered frames. The break, score and map rain start under cover. At 6.33 the last rounded banks part laterally over 0.66 s. The rising camera sees the board through thinning wisps and the wind filter opens. |
| 7–8 s | The wind eases as the map rain comes forward. The Keep standard changes at 7.60 and “The Pale Keep has fallen” appears at 7.83. |
| 8–9 s | The camera pulls back while a distant flicker crosses the upper shelf at 8.37. |
| 9–10 s | The front advances. Light travels through the lower shelf at 9.73 as the title starts to fade. |
| 10–11 s | The title clears at 10.20. The far courtyard thunder finishes its tail at 10.83 over the board. |
| 11–12 s | The forked bolt strikes near the Keep at 11.07 in three short pulses. Close thunder follows at 11.23. Court green lights the gate at 11.37, and the front starts to withdraw at 11.90. |
| 12–13 s | An internal glow crosses the northern band at 12.13. The gate stays green while the camera reveals more provinces. |
| 13–14 s | Cloud thunder fades from 13.57. The gate glow ends at 13.80 and the storm settles into the persistent northern band at 13.97. Wind and rain carry on underneath. |
| 14–14.67 s | The camera settles at 14.03. Map menus begin their 0.44 s slide at 14.20. The three saved offers appear at 14.67 over the dimmed live map. Province tags fade to 10% over 0.18 s. |

At loot entry the regular conquest music, map wind and drone fade in while the ending weather fades out over 1.25 s, completing near +15.92 on this clock. The normal map loops continue through the choice. Taking a piece acknowledges the receipt. Closing the result restores the province tags and map controls. Continue with a pending receipt reopens the same three gear UIDs with the normal map mix.

## Score and cues

The music lane selected `Audio/Ending/Music/music_low_drone_light_rain.wav`. The 54 s stereo recording repeats a six-second phrase. With playback from the start and the existing 0.30 s lead, the bolt lands about 5.0 s into the file, during the quieter tail. The phrase returns about one second later while the green gate is lit. The former 7.78 s crest alignment belonged to the previous track. The score keeps its Music route and −12 dB cue gain.

| Bus | Ending cues and recordings |
|---|---|
| Music | score · `music_low_drone_light_rain` |
| Ambience | wind · `wind_general_gusty_low_loop_02`, stone · `rain_light_hard_surface_loop_01`, map rain · `rain_heavy_loop_01` |
| SFX | bell · `bell_large_ringing_01`, rumble · `cinematic_deep_bass_rumble_01`, cloud break · `cinematic_deep_boom_impact_01`, far / cloud / near thunder · `thunder_lightning_strike_rumble_05` / `03` / `04` |

The climb uses the gust already in the bank, starting at 16.7 s in its recording so the stronger gust coincides with lift-off. The low-pass filter opens from roughly 650 Hz to 14.3 kHz. Courtyard rain and cloud thunder overlap the gust before the first map rain enters. At the reward the ordinary map mix uses `music_misty_woods_map`, `wind_general_soft_low_loop_05` and `cinematic_LowDrone1`, through the normal Music and Ambience buses.

## Switch, skip and test

- Use `-regentending rain` or `-regentending zoom` to override the cut. In debug players, `-endingtest rain|zoom` also selects the cut. Otherwise the game reads the PlayerPrefs string `gm.regentEnding`, defaulting to rain.
- Press any keyboard key (including Esc) or a mouse button after +3.50 s in rain or +2.00 s in zoom. Earlier presses are ignored. A skip still loads the map under cover and presents the saved reward.
- Run the PowerShell commands below from the project root. Each capture writes into a fresh test folder inside the project. The video driver writes numbered JPEGs, `audio.wav` and `video.txt`, then stops four seconds after result entry. Each isolated save has its own `ending/ending_log.txt`.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.Editor.RegentEndingBuild.Player -Log docs\ending-r36-build4.log
$player = (Resolve-Path '.\Builds\Player_r36_ending\Gravemarch.exe').Path
$take = Join-Path $PWD ('docs\shots\round36\ending\p4\' + (Get-Date -Format yyyyMMdd-HHmmss))
foreach ($cut in 'rain','zoom') {
    & $player -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -endingtest $cut -savedir "$take\save_$cut" -endingvideo "$take\capture_$cut" | Out-Null
}
```

The build method runs `RegentEndingSetup.Install` and `GMAudioAudit.Check`, then builds the Windows player with `GM_DEBUG`. To exercise the skip gate, use fresh test saves for the two runs below. To test recovery, launch without the test driver against the rain capture’s save, select Continue, keep one piece and verify the province tags, map drag and wheel zoom after returning.

```powershell
foreach ($seconds in '2.0','3.7') {
    & $player -endingtest rain -endingskip $seconds -savedir "$take\skip_$seconds" -endingshots "$take\skip_frames_$seconds" -endinginterval 0.25 | Out-Null
}
& $player -savedir "$take\save_rain"
```

## Files

Paths below are relative to `Assets/Gravemarch/`.

| Area | Files |
|---|---|
| Timeline, sound and presentation | `Core/Scripts/RegentEnding.cs`, `RegentEndingLook.cs`, `RegentEndingSound.cs`, `RegentEndingWeather.cs` |
| Flight and lighting | `Core/Resources/RegentEndingVeil.shader` draws the rain flight and parting banks. The shelf, dust skin, wet stone and drops use the sibling `RegentEnding*.shader` files. |
| Receipt, capture and build | `Core/Scripts/RegentEndingFlow.cs`, `RegentEndingTest.cs`, `R35EndingVideo.cs`, `Core/Editor/RegentEndingSetup.cs` and `RegentEndingBuild.cs` |
| Live map and reward | `World/ConquestMap.cs`, `UI/Scripts/GMMapScreen.cs`, `GMResultScreen.cs` and `GMSpoils.cs` |

Pass 4 edits `Core/Resources/RegentEndingVeil.shader` for the continuous cloud volume, `Core/Scripts/RegentEnding.cs` for wind, rain and handoff timing, and `Core/Scripts/RegentEndingSound.cs` for the gust filter and map loop crossfade. `Core/Scripts/RegentEndingFlow.cs` resumes the map mix on recovery. This handoff document is the fifth changed file.

## Validation

The dispatcher verified the pass‑3 Unity player with a clean audit, zero exceptions and loot at +14.67 s. Its captured mix measured about −41 dBFS RMS in the one-second windows starting at +2, +3 and +4 s and reached digital silence under loot.

For pass 4, Roslyn compiled the runtime and editor code and both Windows player configurations. DXC compiled the veil vertex and fragment stages. Offscreen Direct3D renders covered 151 cases. Across eight simulated exit times from 1.18 to 50.81 s into the flight, every activation pair was fully opaque and pixel-identical. Halfway through each 0.66 s exit, average cloud opacity was 32–38%. An offline mix of the actual wind and rain recordings puts the weather alone at about −33, −25 and −25 dBFS RMS in those same three windows. The model includes the gust filter, authored envelopes and default levels. 

### Dispatcher, pass 4 (final, 2026-11-26)

- Build: `RegentEndingBuild.Player` → `Builds/Player_r36_ending/Gravemarch.exe` Succeeded, 0 errors; audit `GMAudio check OK | 94 cues | 190 imported WAVs | 5 mixer groups`. The build includes the Hall lane's great hall and whatever the Regent lane had landed by about 12:40.
- Rain capture: 1080p30 with the game's own offline mix, exit 0, 0 exceptions in the player log, loot at +14.7 s. The dispatcher checked the frames: the Regent is down by about +1.0 s, stillness until +2.2 s, vertical climb over the hall, corner entry, a new volumetric bank roughly every 0.4 s, soft lateral exit onto the board, title, bolt and green gate, a 0.3–0.4 s menu slide, and the loot over the dimmed live map with plates faded.
- Captured mix, per-second RMS after the kill: −23 (0–1 s), −32 (stillness), −28 / −24 / −24 (climb and cloud), −22 to −27 (map shot), then −32 / −35 / −39 / −40 under the loot. There is no silent stretch any more (pass 3 had −41 dB during the climb and digital silence under the loot).
- Zoom smoke capture (`shots/round36/ending/p4/ending_zoom.mp4`): exit 0, 0 exceptions, reaches the same loot over the live map. Zoom keeps its round 35 timing and cloud look (no hold, older veil) because only rain was polished.

### Not verified

- Nobody has listened. Levels above are measured numbers only; the owner should judge the mix by ear, including the music lane's `music_low_drone_light_rain` score.
- The Regent's new Sidekick body may not be final in this build. Re-record after the Regent lane lands to confirm that the dust collapse works on the final rig.
- Not run this round: skip presses (`-endingskip`), quit and Continue recovery, map drag and wheel zoom after closing the loot, and a slow-load run (extended cloud).
