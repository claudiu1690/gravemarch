# Round 35 · The Pale Keep

The first campaign victory over the Regent plays **zoom** by default. **Rain** spends another four seconds on the battlefield. Both cuts finish on the live Harrowmark map and open the saved gear choice. The dispatcher built and recorded both pass-3 cuts through loot. Pass 4 revises the cloud bodies, the bolt and its landing, the courtyard light during rain, and the rim light on the Keep.

## What the player sees and hears

Battle times below start on impact. The bell uses the impact frame. Other battle cues use an unscaled presentation clock. The map has its own clock, starting when the cloud begins to open. The log and PNG index record actual elapsed time, including loading and capture stalls.

| After impact | Zoom | Rain |
|---|---|---|
| 0–1 s | The preloaded bell sounds on the victory frame. The HUD and Regent tells clear. The battle mix falls over 0.72 s. Sub rumble enters at 0.22 and bone dust starts at 0.88. | Same. |
| 1–2 s | Wind starts at 1.14. The crane starts at 1.50 while the pale dust streams north. | Wind starts at 1.20. A shallow camera drift carries the eye towards the dais. |
| 2–3 s | Skip opens at 2.00. The camera rises through a dark, wind-driven leading edge coming from the right. | Skip opens at 2.00. Taps begin at 2.08 and visible rain at 2.23. From 2.00 the main light, ambient gradient and lantern pools begin to dim. The wet stone picks up faint, scattered glints. |
| 3–4 s | Rain on stone and the main cloud wipe enter at 3.50. | Wind leans the cloth and flames. The courtyard catches a cold strike at 3.88. Rain approaches full strength at 3.96. The moon reaches 54% intensity at 4.00. The lanterns and ambient light shift blue-green as they dim. |
| 4–5 s | Light catches folds inside the cloud at 4.05 and filtered cloud thunder enters at 4.35. The first fully covered frame requests the map at about 4.55. | Three brief surface-light pulses finish about 4.17. Distant thunder starts 0.27 s after the first pulse. The soft wet sheen carries the shot. |
| 5–6 s | The sub hit and score lead the opening by 0.30 s. On a fast load the board starts to emerge in this interval. | The drifting shot carries into the crane at 5.50. |
| 6–7 s | Follow the map clock below. | The dais recedes through wind and rain. Its lanterns keep their flicker at the lower brightness through scene departure. |
| 7–8 s | | The main cloud wipe starts at 7.50. |
| 8–9 s | | Inner fold light at 8.05 and cloud thunder at 8.35. The first fully covered frame requests the map at about 8.55. The courtyard thunder keeps playing through the change. |
| 9–10 s | | On a fast load the score and sub hit pre-lap the opening. Follow the map clock below. |

Full opacity covers scene activation and two settling frames. On a fast load the earliest opening is 0.67 s after the first fully opaque frame, including the 0.30 s music lead. The ends of the two soft wipes bring the intended visually covered span to about 0.8–1.0 s. A slower load extends the moving cloud. The driver timestamps the actual request, settle and opening.

| Map time | Both cuts |
|---|---|
| 0–1 s | An irregular opening parts around the standard and clears by 0.68. The Keep is framed close. Rain already has a deeper front on its flanks. The castle stands against an indigo cloud bank. |
| 1–2 s | The standard changes at 1.29. At 1.50 “The Pale Keep has fallen” begins to appear in the ruled band above the castle. |
| 2–3 s | The title reaches full opacity at 2.25. The camera continues to gain height as the broader rain bed takes over. |
| 3–4 s | An internal flicker lights the advancing folds at 3.22. A thin dark shadow moves ahead of the cloud. A faint cold rim picks out the western battlements. |
| 4–5 s | The title fades from 4.01 to 4.80. The pull-back reveals the adjoining provinces as the wind carries cloud down both sides of the Keep. |
| 5–6 s | The second internal glow travels through the shelf at 5.40. The board stays visible through a thinner pocket at the gate. |
| 6–7 s | The dense cloud rolls over roughly the northern third of the visible board. Lower billows drift faster than the rear bank. The outlying provinces pass through shadow and retain their own colours. |
| 7–8 s | At 7.48 a cold bolt with two branches runs from the shelf to the Pale Causeway southwest of the Keep. A small pool lights the land at contact. Three pulses light surfaces for 58, 50 and 56 ms, with dark gaps. Close thunder enters 0.15 s after the first pulse. Green begins to appear in the gate at about 7.77. |
| 8–9 s | The gate and surrounding stone glow Court green at full strength from about 8.03. The front reaches its widest extent at 8.85, then starts to withdraw. The camera keeps rising. |
| 9–10 s | A last glow lights the northern folds at 9.20. The green gate holds to 9.53, then fades. Broad rain starts to ease. |
| 10–11 s | The green window fades by about 10.20. The camera reveals more board while the shelf pulls back towards the northern edge. |
| 11–12 s | Wind and rain diminish. The score begins to resolve at 11.70. |
| 12–13 s | The continuous pull slows into the map framing. The periphery of the table comes into view. |
| 13–14 s | The front settles into the drifting northern band and the tower rim fades out by 13.70. The camera reaches the exact MapPan pose at 13.80. At 14 the ordinary result and saved gear choices open. |

The shot owns the camera, input, cursor and a dedicated overlay while it runs. It hides the game UI root, other canvases and event systems, and restores their previous enabled states. The title is drawn once in its own frame. The ordinary banner queue is bypassed. Its audio switch also has no match for this title. The original battle camera, field scenes, map scene and UI prefabs need no edits.

## Switch, skip and save

- `-regentending zoom` or `-regentending rain` takes precedence. Otherwise set the PlayerPrefs string `gm.regentEnding` to `zoom` or `rain`. The default is `rain` (owner's pick, 2026-11-26). The debug driver's variant applies when `-regentending` is absent.
- A fresh keyboard press, Esc or any mouse button skips from two real seconds after the kill. A press during the first two seconds is consumed. Both routes finish with the Keep held and the same three offers. Skip waits for the actual map if it is still loading.
- GM calls the existing PayEnding, marks the Keep held and saves the march before playing the shot. The sidecar `gravemarch_save.regent-ending.json` lives beside `gravemarch_save.json`. It records the first viewing, the result and paid item IDs, and the exact three rolled pieces, including their reserved gear IDs.
- Continue after a mid-shot quit opens the pending result on the conquered map. Choosing a piece calls the ordinary gear payment, then acknowledges the receipt. Recovery also checks whether that ID already reached the gear file. Returning from the result with a choice still pending reopens the choice. A new hero gets a fresh marker when its first map is saved. An older completed campaign gets the northern band on its next map visit.
- Each run writes event times, clip names and linear source gains to `<savedir>/ending/ending_log.txt`. Without an override this is under the campaign’s persistent data folder. Start lines include target gains for fade-ins. The mixer applies the player’s bus settings after those gains.

## Recordings and routing

Source paths below are relative to `E:\Assets\Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k\Gamemaster Audio - Pro Sound Collection v1.3 - 16bit 48k\`. Project paths are relative to `Assets/Gravemarch/Audio/`. Gain is the cue’s peak source setting before envelopes and the player’s mixer. The close thunder recording contains both the crack and its tail.

| Cue and job | Pack path | Project path | Bus and gain |
|---|---|---|---|
| ending.bell · the Regent’s stroke at impact | Miscellaneous/Bell/bell_large_ringing_01.wav | Clips/Story/bell_large_ringing_01.wav | SFX −7.97 dB, pitch 0.82 |
| ending.rumble · weight under the bell | Cinematic Sounds/cinematic_deep_bass_rumble_01.wav | Clips/Story/cinematic_deep_bass_rumble_01.wav | SFX −17.11 dB |
| ending.wind · approach and link across the change of scene | Animals_Nature_Ambiences/wind_general_gusty_low_loop_02.wav | Clips/Ambience/wind_general_gusty_low_loop_02.wav | Ambience −17 dB |
| ending.stone · close taps in the courtyard and at the front of the cloud | Animals_Nature_Ambiences/rain_light_hard_surface_loop_01.wav | Ending/Ambience/rain_light_hard_surface_loop_01.wav | Ambience −17 dB |
| ending.rain · broader rainfall over the board | Animals_Nature_Ambiences/rain_heavy_loop_01.wav | Ending/Ambience/rain_heavy_loop_01.wav | Ambience −14 dB |
| ending.far · distant thunder, 620 Hz low-pass and slightly left | Animals_Nature_Ambiences/thunder_lightning_strike_rumble_05.wav | Ending/Weather/thunder_lightning_strike_rumble_05.wav | SFX −18 dB |
| ending.near · close crack and roll, slightly right | Animals_Nature_Ambiences/thunder_lightning_strike_rumble_04.wav | Ending/Weather/thunder_lightning_strike_rumble_04.wav | SFX −9 dB, enters at clip time 0.56 s |
| ending.score · 15 s cinematic reveal starting 0.30 s before the map opens | zzzBonus_Music_16bit44kOnlyzzz/music_cinematic_reveal.wav | Ending/Music/music_cinematic_reveal.wav | Music −12 dB |
| ending.cloud · rumble heard inside the passing cloud, 890 Hz low-pass, right of centre | Animals_Nature_Ambiences/thunder_lightning_strike_rumble_03.wav | Ending/Weather/thunder_lightning_strike_rumble_03.wav | SFX −18.5 dB |
| ending.break · soft sub hit leading the cloud opening by 0.30 s | Cinematic Sounds/cinematic_deep_boom_impact_01.wav | Clips/Story/cinematic_deep_boom_impact_01.wav | SFX −15.5 dB |

Four recordings use existing project imports, including the boom. Six pack WAVs live under Audio/Ending. Pass 2 added thunder take 03, with the same stereo compressed-in-memory Vorbis profile as the other thunder recordings. The score and 9.23 s stone rain stream. Heavy rain uses compressed-in-memory Vorbis. The shot owns the AudioSources across the load and routes them to the bank's mixer groups. Setup supplies ten ending cues. The score plays from its first sample. A 300 ms RMS scan put its largest crest around 7.8 seconds into the file. The first map stroke is scheduled at score time 7.78. Cloud thunder fades over its last 0.40 s on the audio clock. The courtyard recording rings out on its own persistent source.

## Dispatcher build and capture

From the project root run this single command. The build method calls **RegentEndingSetup.Install()**, then **Gravemarch.Core.Editor.GMAudioAudit.Check()**, then builds the enabled scenes with Boot first and GM_DEBUG enabled. The first method is `Gravemarch.Editor.RegentEndingSetup.Install` if running setup alone. It is safe to rerun.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.Editor.RegentEndingBuild.Player -Log docs\ending-r35-build.log
```

Expected audit line is `GMAudio check OK | 78 cues | 131 imported WAVs | 5 mixer groups`. Build destination is `Builds/Player_r35_ending/Gravemarch.exe`.

Run the captures from the existing D: output root. Both save and shot directories below are relative to that working directory. Use a new pass directory for additional takes. The debug driver starts a fresh campaign and gear set each time it receives `-endingtest`. To revisit an existing ending save, launch with its `-savedir` alone and choose Continue.

```powershell
Set-Location 'D:\Codex\outputs'
$player = 'E:\Projects\Gravemarch\Builds\Player_r35_ending\Gravemarch.exe'
& $player -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -endingtest zoom -savedir 2026-11-26\Gravemarch\r35-ending\pass4\zoom\save -endingshots 2026-11-26\Gravemarch\r35-ending\pass4\zoom\frames -endinginterval 0.25 | Out-Null
& $player -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -endingtest rain -savedir 2026-11-26\Gravemarch\r35-ending\pass4\rain\save -endingshots 2026-11-26\Gravemarch\r35-ending\pass4\rain\frames -endinginterval 0.25 | Out-Null
```

The driver opens a route to the stronghold through GM.DevOpen, selects it, requests the normal attack, protects the hero and stages the final strike through Enemy.Hurt. It uses ScreenCapture at window resolution from about one second before impact. The files run from `f_0000.png` with actual signed seconds in `frames.txt`. After two seconds of loot frames it verifies the Keep, saved payment and three choices, then exits. Without `-endingshots`, it leaves the result interactive. `-endingskip 2.25` sends one test press at that time. `-endingskip 1` tests the locked interval.

For the quit proof, close the player while the cloud is crossing the lens. Relaunch with the same isolated save and choose Continue. Confirm the three choices are present, choose one and return to the map. Continue again and compare the chosen gear ID and territory. For the full-cut proofs, check two channels by ear, try the Music and Ambience sliders, and inspect the cloud seam, title, green window, final northern silhouette and map drag after loot.

## Files

Paths below are under `Assets/Gravemarch/` unless noted.

| File | Change |
|---|---|
| Core/Scripts/BattleRegent.cs | Warm the kit and bell, sound the stroke at impact, settle the campaign victory and suppress reward triggers on the court sweep. |
| Core/Scripts/GM.cs | Small hooks for the shot, saved choices and result on the loaded map. Resolve the existing save override before the first gear read. |
| Core/Scripts/RegentEnding.cs | Timeline, camera, skip, scene handoff and log. |
| Core/Scripts/RegentEndingFlow.cs | Campaign/result bridge, atomic sidecar, recovery and test access to the real Regent. |
| Core/Scripts/RegentEndingLook.cs | UI takeover, title, skin shedding, particles, sky and lighting. |
| Core/Scripts/RegentEndingWeather.cs | World-space shadow and three layers of indigo and teal vapor over the province ink, persistent northern band and Court window light. |
| Core/Scripts/RegentEndingSound.cs | Persistent, mixer-routed sources, filtering, envelopes and cue logging. |
| Core/Scripts/RegentEndingKit.cs | Asset references for the shot. |
| Core/Scripts/RegentEndingTest.cs | GM_DEBUG campaign, strike, skip and PNG driver. |
| Core/Resources/RegentEndingVeil.shader, RegentEndingDustSkin.shader, RegentEndingDrops.shader | Animated passage and irregular reveal, forked bolt, localized gate halo, skin shedding, rain and motes. |
| Core/Resources/RegentEndingShelf.shader, RegentEndingWetStone.shader | Layered cloud billows, leading ground shadow, localized internal light, wet highlights and scattered short glints. Both include importer sidecars. |
| Core/Editor/RegentEndingSetup.cs, RegentEndingBuild.cs | Idempotent kit and cue wiring, audit and lane build. |
| Audio/GMAudio.Events.cs | Trigger the primed bell directly from the Regent’s normal lethal hit callback. |
| Audio/GMAudio.cs | Fade active battle voices, block ordinary cues during the shot and log their stops. |
| Audio/Editor/GMAudioAudit.cs | Check the new cue list, WAV locations and totals. |
| Audio/Ending/Ambience, Weather and Music | Six WAVs and their importer sidecars, including the new cloud thunder recording. |
| docs/ending_research_r35.md, docs/ending_state_r35.md | Research, timing, files and handoff. |

Pass 2 changed BattleRegent.cs, RegentEnding.cs, RegentEndingLook.cs, RegentEndingWeather.cs, RegentEndingSound.cs, RegentEndingKit.cs, RegentEndingSetup.cs, GMAudioAudit.cs, the veil and dust-skin shaders, and both ending documents. New files are the shelf shader, wet-stone shader and thunder take 03, each with its .meta. Setup updates RegentEndingKit.asset and the ending cues in GMSoundBank.asset on import. The gate light reuses the lane's North cloud material. The forked bolt is drawn in the flash pass. Both battle and map scenes use their existing serialized assets.

Pass 3 changed six files in Core/Scripts (BattleRegent.cs, RegentEnding.cs, RegentEndingFlow.cs, RegentEndingLook.cs, RegentEndingWeather.cs and RegentEndingSound.cs), three shaders in Core/Resources (RegentEndingVeil, RegentEndingShelf and RegentEndingWetStone), the impact callback in Audio/GMAudio.Events.cs, and this state document. The existing build, setup, mixer and recordings serve both cuts.

## Verification

Pass 1 passed the dispatcher's editor setup, Unity audio audit (76 cues, 130 WAVs), player build and two complete captures through the gear choice. The cyan-lit fall, lingering spell path, cloud gaps and hidden Keep in those captures informed this revision.

The dispatcher verified the pass-2 Unity setup, audio audit (78 cues, 131 WAVs and five mixer groups) and player build. Both variants reached the loot choice without exceptions. In the rain log the map request was at 9.249 s and the opening at 10.030 s. The new rain request is scheduled at 8.55 presentation seconds.

For pass 3, Roslyn compiled the runtime against the installed Unity 6000.6.5f1 assemblies for editor, GM_DEBUG player and ordinary player. The full project editor assembly compiled on the final check, including the ending setup, audit and build methods. DXC compiled the vertex and fragment entry points of all five ending shaders against the installed URP headers.

An offscreen Direct3D check used the actual fragment code, the authored map camera and the Keep socket. Across four samples on the flanks the zoom front reached 17%, 31% and 37% of a frame below the board’s north edge at map seconds 4, 6 and 8. Rain reached 25%, 33% and 37%. Both returned to about 4% below that edge at the end. The standard stayed clear through its change. The roof projected to 74–78% of viewport height during the title, below the rule at 87%. Camera depth from the gate grew from 23 to 31, 47 and 62 map units at seconds 0, 4, 8 and 13.8.

In the same shader check the courtyard flash added zero overlay opacity. On the map, only about 2% of test pixels exceeded 1% overlay opacity during the bolt. At half reveal, 61% of pixels had intermediate cloud opacity. With the fast-load timing, over 99% of the frame stayed at more than 97% opacity for 0.825 s in both cuts. Visible glints occupied 0.04–0.15% of the test dais. These are isolated shader and projection measurements. The dispatcher subsequently verified the pass-3 player through loot in both variants, with a clean audit at 78 cues, 131 WAVs and five mixer groups.

Pass 4 changed Core/Scripts/RegentEnding.cs, RegentEndingLook.cs and RegentEndingWeather.cs, Core/Resources/RegentEndingShelf.shader and RegentEndingVeil.shader, and this document. The same setup, audit, build and ten sound cues apply. All scene lighting edits take place on the live scene during the shot.

Roslyn compiled the pass-4 runtime and editor assemblies and both player configurations. DXC compiled all five ending shaders at their vertex and fragment entry points. A Direct3D offscreen test used the actual shaders, camera path and board coordinates. At map seconds 6–8 the median dense edge across the flanks reached 31–33% of the visible board in zoom and 33–35% in rain, measured from the board’s north edge. At map second 8 the median linear luminance of the opaque cloud dropped from 0.067 in pass 3 to 0.022 in pass 4. The rear bank covered the board seam through the reveal. The standard stayed clear through the flip.

The Pale Causeway mesh contains the contact point at world X −3.4, Z 10.1. In the offscreen strike test the contact appeared at about 44% of frame width and 47% of frame height measured from the bottom. The hot core, blue halo and pool shared the three existing pulses. The courtyard moon loses 46% intensity between 2 and 4 s. Linear red, green and blue output from the authored lanterns and ambient gradient falls by 54%, 46% and 40% respectively. This applies to the dressing lanterns, brazier and landing lights at their current brightness, and preserves their flicker.

Pass-4 Unity playback, the in-game mix and the final rim-light balance await dispatcher capture. Use the standard 0.25 s captures for the whole sequence. For the 286 ms lightning sequence, use a fresh capture folder and `-endinginterval 0.03`. Heavy PNG capture can still skip pulses, so verify timing and the decay of both thunder recordings in normal-speed playback. Check the skip gate, quit/Continue result and map drag as described above.
