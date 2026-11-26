# Round 36 listening index

Start with music item 2 for battle, item 5 for the map and item 7 for the rain ending. On the skill reel each current take is immediately followed by its three-layer proposal. Item 21 is the charge shared by all five Sigils. All times address decoded audio from the start of the MP3.

## Music

[Play music_candidates.mp3](music_candidates.mp3) · **05:33.000** · FFmpeg EBU R128 on the decoded MP3 measured -16.3 LUFS integrated, 6.2 LU loudness range and -2.1 dBTP.

| # | Reel start | Use | Version and source | Excerpt |
|---:|---:|---|---|---|
| 1 | 00:00.000 | Battle reference | Now · Rejected · Darkness Falls<br>`zzzBonus_Music_16bit44kOnlyzzz/music_cinematic_darkness_falls.wav` → edited game WAV `Music/music_cinematic_darkness_falls.wav` under Clips | 8 s in, 15 s long |
| 2 | 00:17.000 | Battle · first choice | Proposal · Iron drum and low drone<br>`Cinematic Sounds/cinematic_LowDrone1.wav` (10.135 s), `Metal/metal_drum_impact_thud_01.wav` (2.000 s), `Punches/kick_heavy_impact_02.wav` (0.450 s), `Metal/metal_med_impact_02.wav` (1.043 s) | 113 s in, 52 s long |
| 3 | 01:11.000 | Battle · orchestral option | Proposal · Epic Orchestral BG Underscore<br>`zzzBonus_Music_16bit44kOnlyzzz/music_epic_orchestral_bg_underscore.wav` | 34 s in, 52 s long |
| 4 | 02:05.000 | Battle · march or escalation | Proposal · Journey to the Battlefield<br>`zzzBonus_Music_16bit44kOnlyzzz/music_journey_to_the_battlefield.wav` | 19 s in, 50 s long |
| 5 | 02:57.000 | Conquest map · first choice | Proposal · Misty Woods Calling<br>`zzzBonus_Music_16bit44kOnlyzzz/music_misty_woods_calling.wav` | 38 s in, 50 s long |
| 6 | 03:49.000 | Regent ending · scored option | Proposal · Epic Fallen Empire<br>`zzzBonus_Music_16bit44kOnlyzzz/music_epic_fallen_empire.wav` | 34 s in, 50 s long |
| 7 | 04:41.000 | Regent ending · first choice | Proposal · Low drone under light rain<br>`Cinematic Sounds/cinematic_LowDrone1.wav` (10.135 s), `Animals_Nature_Ambiences/rain_light_hard_surface_loop_01.wav` (9.225 s) | 0 s in, 52 s long |

**Music rebuild.** FFmpeg 8.1.2. Read the stereo track or bed at unity gain. Trim as listed, resample to 48 kHz, fade in over 1 s and out over 2 s. Use triangular fades. Apply two-pass loudnorm with the settings below. Resample to 48 kHz stereo PCM24, apply the post trim, then insert 2 s digital silence between items. Encode the joined PCM once with libmp3lame at 192 kbps. Each excerpt master measures −16.0 LUFS integrated. The gaps affect the joined reading.

| # | FFmpeg second pass | Post trim (dB) |
|---:|---|---:|
| 1 | `loudnorm=I=-16:TP=-1.8:LRA=11:measured_I=-9.95:measured_TP=-0.17:measured_LRA=4.50:measured_thresh=-20.20:offset=0.34:linear=true` | -0.4 |
| 2 | `loudnorm=I=-16:TP=-1.8:LRA=11:measured_I=-18.27:measured_TP=-2.75:measured_LRA=2.40:measured_thresh=-28.97:offset=0.27:linear=true` | +0.0 |
| 3 | `loudnorm=I=-16:TP=-1.8:LRA=11:measured_I=-10.79:measured_TP=-0.08:measured_LRA=6.30:measured_thresh=-20.89:offset=0.77:linear=true` | -0.1 |
| 4 | `loudnorm=I=-16:TP=-1.8:LRA=11:measured_I=-9.56:measured_TP=-0.18:measured_LRA=4.90:measured_thresh=-19.68:offset=-0.59:linear=true` | -0.1 |
| 5 | `loudnorm=I=-16:TP=-1.8:LRA=11:measured_I=-13.39:measured_TP=-0.99:measured_LRA=7.40:measured_thresh=-23.62:offset=-1.66:linear=true` | -0.1 |
| 6 | `loudnorm=I=-16:TP=-1.8:LRA=11:measured_I=-11.29:measured_TP=0.07:measured_LRA=5.60:measured_thresh=-21.37:offset=1.34:linear=true` | -0.2 |
| 7 | `loudnorm=I=-16:TP=-1.8:LRA=11:measured_I=-17.24:measured_TP=-4.36:measured_LRA=4.40:measured_thresh=-27.56:offset=0.12:linear=true` | -0.1 |

**Battle bed, item 2.** At 48 kHz, take the drone from 1.000–7.000 s. Crossfade its last 750 ms linearly into source 0.250–1.000 s. Repeat this 6 s cell twice through a two-pole low-pass at 900 Hz. Keep the second cell so the filter is already settled at the loop boundary. Loop it at −9 dB throughout.

The 144 s pattern contains 48 three-second bars. Rows below give local offsets in each bar. Count bars from 1. A, B and C are bars 1–16, 17–32 and 33–48. The pulse group is mixed at −2 dB after the individual layer gains. Parameters in the table apply before that group gain.

| Source | Offset | Gain | Input trim from 0 | Speed | Low-pass | Bars |
|---|---:|---:|---:|---:|---:|---|
| `Metal/metal_drum_impact_thud_01.wav` | 0 ms | −2 dB | 720 ms | 0.72× | 950 Hz | Every bar |
| `Punches/kick_heavy_impact_02.wav` | 1500 ms | −7 dB | 240 ms | 0.85× | 1100 Hz | Every bar except every fourth in C |
| `Metal/metal_med_impact_02.wav` | 750 ms | −15 dB | 190 ms | 0.78× | 1550 Hz | First three bars of each four throughout |
| `Metal/metal_drum_impact_thud_01.wav` | 2250 ms | −9 dB | 370 ms | 0.85× | 850 Hz | B and C except every fourth in C |
| `Metal/metal_med_impact_02.wav` | 2625 ms | −18 dB | 160 ms | 0.92× | 1300 Hz | Even bars of B |

Duplicate mono to both channels. Resample each hit to 48 kHz. Trim, change speed with asetrate and aresample, then low-pass with two poles. Fade each hit in for 2 ms and out for 80 ms at its pitched end. Apply gain and delay, sum at unity with amix normalize=0, and zero-pad each bar to 3 s. Trim any overlap at the bar line. The excerpt begins 113 s into the cycle. It crosses the wrap 31 s into the excerpt, at **00:48.000** in the reel. A 360 s decode produced 17,280,000 stereo frames. Both wraps stepped −19/−19 counts on 16-bit left/right. The in-game horde mix still needs owner listening.

**Ending bed, item 7.** Build one 6 s cell from each source with the same 1–7 s trim and 750 ms linear crossfade used for the drone above. Loop both from 0 ms for 54 s. Drone gain −4 dB, 800 Hz two-pole low-pass. Rain gain −10 dB, 4200 Hz two-pole low-pass. Sum with amix normalize=0. The reel uses the first 52 s.

**Rejected reference.** Item 1 uses seconds 8–23 of the shipped 42.857 s loop. The source in the pack is 48 s. The project’s loop edit, frame offsets and crossfade are documented in the [round 35 notes](E:/Projects/Gravemarch/docs/audio_state_r35.md).

## Skills and Sigils

[Play skill_candidates.mp3](skill_candidates.mp3) · **01:30.414** · FFmpeg EBU R128 on the decoded MP3 measured -13.8 LUFS integrated, 7.8 LU range, -14.0 LUFS maximum short-term and -1.1 dBTP. There is 1.5 s of digital silence between items.

Pack paths below start at the Gamemaster collection root. For a proposal, read the three lines as impact, body and tail. Each line lists source length, source in-point plus source seconds used, output delay, relative gain, speed and low-pass. “Open” means the filter is bypassed. “Now” uses the first bank take, its bank gain and nominal pitch. For stereo current takes marked Force To Mono, average left and right at 0.5 each before duplicating the mono result. Import normalisation is off. Unity codec and in-player mix are outside this render. The game varies the take, pitch and gain. The selected game WAVs match their pack sources by SHA-256.

| # | Reel start | Event | Version and layers | Audition trim (dB) |
|---:|---:|---|---|---:|
| 1 | 00:00.000 | Marshal’s Cleave | Now · `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_ringing_01.wav` (1.097604 s)<br>Whole file from 0, delay 0 ms, -4.75 dB, 1×, open. | +20.2500 / +0.40 |
| 2 | 00:02.598 | Marshal’s Cleave | Proposal A<br>`Punches/kick_heavy_impact_01.wav` (0.525313 s) · in 0 + 0.24 s · 0 ms · -4 dB · 1× · open<br>`Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_01.wav` (0.493563 s) · in 0 + 0.46 s · 13 ms · -1 dB · 0.88× · 4500 Hz<br>`Cinematic Sounds/cinematic_deep_bass_pass_whoosh_05.wav` (4.323354 s) · in 0.12 + 0.78 s · 48 ms · -10 dB · 1× · 760 Hz | +1.2500 / +0.30 |
| 3 | 00:04.926 | Bulwark | Now · `Metal/metal_med_impact_01.wav` (0.498729 s)<br>Whole file from 0, delay 0 ms, -7.4 dB, 1×, open. | +13.1500 / +0.30 |
| 4 | 00:06.924 | Bulwark | Proposal A<br>`Punches/punch_low_deep_impact_02.wav` (0.306208 s) · in 0 + 0.3 s · 0 ms · -3 dB · 1× · open<br>`Metal/metal_med_impact_02.wav` (1.042583 s) · in 0 + 0.64 s · 9 ms · +0 dB · 0.9× · 4300 Hz<br>`Metal/metal_scrape_deep_grind_squeak_01.wav` (1.057458 s) · in 0.03 + 0.55 s · 55 ms · -9 dB · 0.84× · 1400 Hz | -2.9500 / +0.40 |
| 5 | 00:09.144 | Rime Lance | Now · `Magic_Spells/ice_spell_forming_shards_04.wav` (1.500000 s)<br>Whole file from 0, delay 0 ms, -7.9 dB, 1×, open. | +12.0500 / +0.70 |
| 6 | 00:12.144 | Rime Lance | Proposal A<br>`Punches/punch_low_deep_impact_01.wav` (0.376833 s) · in 0 + 0.22 s · 0 ms · -5 dB · 1× · open<br>`Magic_Spells/ice_blast_projectile_spell_01.wav` (1.722583 s) · in 0.04 + 0.64 s · 12 ms · -1 dB · 1.04× · 5900 Hz<br>`Magic_Spells/ice_spell_impact_hit_shard_02.wav` (0.466438 s) · in 0.02 + 0.446438 s · 80 ms · -10 dB · 0.86× · 3000 Hz | -3.5000 / +0.30 |
| 7 | 00:14.272 | Hoarfrost Field | Now · `Magic_Spells/ice_spell_freeze_ground_01.wav` (1.839917 s)<br>Whole file from 0, delay 0 ms, -5.72 dB, 1×, open. | +9.0500 / +0.30 |
| 8 | 00:17.612 | Hoarfrost Field | Proposal A<br>`Impacts_Smashable/rock_impact_heavy_slam_02.wav` (1.357875 s) · in 0 + 0.35 s · 0 ms · -5 dB · 0.94× · 1000 Hz<br>`Snow_Ice/ice_cracking_melting_02.wav` (2.996938 s) · in 0.1 + 1.05 s · 28 ms · -1 dB · 1× · 3800 Hz<br>`Magic_Spells/ice_spell_freeze_ground_02.wav` (2.886042 s) · in 0.12 + 1.55 s · 110 ms · -5 dB · 0.86× · 2600 Hz | +2.8000 / +0.40 |
| 9 | 00:21.024 | Witchmark | Now · `Magic_Spells/fear_confuse_horror_spell_06.wav` (1.965250 s)<br>Whole file from 0, delay 0 ms, -11.62 dB, 1×, open. | +11.8500 / +0.40 |
| 10 | 00:24.489 | Witchmark | Proposal A<br>`Punches/punch_low_deep_impact_02.wav` (0.306208 s) · in 0 + 0.23 s · 0 ms · -4 dB · 1× · open<br>`Magic_Spells/dark_magic_conjure_blast_3.wav` (3.700000 s) · in 0.09 + 0.62 s · 19 ms · -2 dB · 1.08× · 3200 Hz<br>`Voice/Ghost/ghost_witch_voice_hiss_02.wav` (1.508688 s) · in 0.04 + 0.61 s · 58 ms · -10 dB · 0.86× · 1700 Hz | -3.6000 / +0.20 |
| 11 | 00:26.757 | Grave Circle | Now · `Magic_Spells/dark_wind_growls_03.wav` (3.200000 s)<br>Whole file from 0, delay 0 ms, -7.78 dB, 1×, open. | +14.8500 / +0.30 |
| 12 | 00:31.457 | Grave Circle | Proposal A<br>`Impacts_Smashable/rock_impact_heavy_slam_01.wav` (1.300000 s) · in 0 + 0.45 s · 0 ms · -5 dB · 0.86× · 1100 Hz<br>`Magic_Spells/dark_portal_wind_effect_02.wav` (7.336521 s) · in 0.75 + 1.65 s · 30 ms · -2 dB · 0.96× · 1700 Hz<br>`Voice/Monster/voice_monster_roar_growl_groan_distant_01.wav` (5.383250 s) · in 0.3 + 1.7 s · 140 ms · -10 dB · 0.9× · 820 Hz | -0.9000 / +0.30 |
| 13 | 00:34.986 | Red Harvest | Now · `Punches/punch_grit_wet_impact_01.wav` (0.400000 s)<br>Whole file from 0, delay 0 ms, -13.12 dB, 1×, open. | +13.5500 / +0.40 |
| 14 | 00:36.886 | Red Harvest | Proposal A<br>`Punches/kick_heavy_impact_02.wav` (0.450000 s) · in 0 + 0.25 s · 0 ms · -3 dB · 1× · open<br>`Punches/punch_grit_wet_impact_02.wav` (0.620000 s) · in 0 + 0.46 s · 10 ms · +0 dB · 0.92× · open<br>`Magic_Spells/dark_wind_suck_conjure_01.wav` (3.366208 s) · in 0.6 + 0.69 s · 39 ms · -7 dB · 0.89× · 2150 Hz | +3.9500 / +0.37 |
| 15 | 00:39.200 | Crimson Aegis | Now · `Magic_Spells/dark_wind_suck_conjure_01.wav` (3.366208 s)<br>Whole file from 0, delay 0 ms, -11.9 dB, 1×, open. | +6.8000 / +0.30 |
| 16 | 00:44.066 | Crimson Aegis | Proposal A<br>`Punches/punch_low_deep_impact_01.wav` (0.376833 s) · in 0 + 0.32 s · 0 ms · -2 dB · 0.89× · open<br>`Magic_Spells/water_spell_impact_hit_02.wav` (1.155146 s) · in 0 + 0.72 s · 18 ms · -2 dB · 0.77× · 2700 Hz<br>`Magic_Spells/dark_wind_suck_conjure_01.wav` (3.366208 s) · in 1.05 + 1.22 s · 92 ms · -8 dB · 0.88× · 1700 Hz | +0.1500 / +0.30 |
| 17 | 00:47.044 | Grave Spikes | Now · `Miscellaneous/Wood/wood_tree_branch_break_01.wav` (0.135667 s)<br>Whole file from 0, delay 0 ms, -2 dB, 1×, open. | +30.4500 / +0.40 |
| 18 | 00:48.680 | Grave Spikes | Proposal A<br>`Impacts_Smashable/rock_impact_spike_trap_02.wav` (0.900000 s) · in 0 + 0.43 s · 0 ms · -3 dB · 0.9× · 1900 Hz<br>`Foley/bone_break_neck_snap_crack_01.wav` (0.705917 s) · in 0 + 0.55 s · 58 ms · +0 dB · 1× · open<br>`Impacts_Smashable/rock_smashable_falling_debris_02.wav` (2.927938 s) · in 0.06 + 0.72 s · 124 ms · -8 dB · 1.08× · 2200 Hz | -2.2500 / +0.30 |
| 19 | 00:50.971 | Marrow Shards | Now · `Guns_Weapons/Bow_Arrow/bow_crossbow_arrow_shoot_type1_05.wav` (0.353792 s)<br>Whole file from 0, delay 0 ms, -7.32 dB, 1×, open. | +13.5500 / +0.30 |
| 20 | 00:52.825 | Marrow Shards | Proposal A<br>`Punches/punch_low_deep_impact_02.wav` (0.306208 s) · in 0 + 0.18 s · 0 ms · -7 dB · 1.15× · open<br>`Foley/bone_break_neck_snap_crack_02.wav` (0.335208 s) · in 0 + 0.28 s · 8 ms · -2 dB · 1.12× · 5600 Hz<br>`Whooshes/whoosh_swish_small_harsh_02.wav` (0.193229 s) · in 0 + 0.193229 s · 50 ms · -5 dB · 0.86× · 2100 Hz | +1.5000 / +0.30 |
| 21 | 00:54.599 | Shared Sigil charge | Now · `Magic_Spells/casting_charge_whoosh_buildup1.wav` (0.230000 s)<br>Whole file from 0, delay 0 ms, -14.04 dB, 1×, open. | +9.8000 / +0.20 |
| 22 | 00:56.329 | Iron Sigil | Now · `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_02.wav` (0.460000 s)<br>Whole file from 0, delay 0 ms, -3.53 dB, 0.7×, open. | +2.7500 / +0.40 |
| 23 | 00:58.486 | Iron Sigil | Proposal A<br>`Cinematic Sounds/cinematic_deep_boom_impact_01.wav` (2.800000 s) · in 0 + 1.55 s · 0 ms · -3 dB · 0.94× · 1350 Hz<br>`Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_02.wav` (0.460000 s) · in 0 + 0.46 s · 19 ms · +0 dB · 0.73× · 4300 Hz<br>`Metal/metal_scrape_deep_grind_squeak_02.wav` (1.500000 s) · in 0.02 + 1.32 s · 145 ms · -7 dB · 0.79× · 1900 Hz | +1.1000 / +0.30 |
| 24 | 01:01.802 | Frost Sigil | Now · `Magic_Spells/ice_spell_impact_shatter_07.wav` (0.892583 s)<br>Whole file from 0, delay 0 ms, -4.1 dB, 1×, open. | +2.2000 / +0.40 |
| 25 | 01:04.195 | Frost Sigil | Proposal A<br>`Impacts_Smashable/rock_impact_heavy_slam_02.wav` (1.357875 s) · in 0 + 0.71 s · 0 ms · -2 dB · 0.8× · 1200 Hz<br>`Magic_Spells/ice_spell_impact_shatter_02.wav` (0.997604 s) · in 0 + 0.997604 s · 55 ms · +0 dB · 0.84× · 6000 Hz<br>`Magic_Spells/ice_spell_freeze_ground_02.wav` (2.886042 s) · in 0.28 + 1.87 s · 400 ms · -5 dB · 0.83× · 2700 Hz | -0.5500 / +0.40 |
| 26 | 01:08.348 | Hex Sigil | Now · `Magic_Spells/dark_magic_conjure_blast_4.wav` (3.100000 s)<br>Whole file from 0, delay 0 ms, -8.58 dB, 1×, open. | +9.4000 / +0.40 |
| 27 | 01:12.948 | Hex Sigil | Proposal A<br>`Explosion_Fire_Gas/explosion_deep_low_1.wav` (3.247938 s) · in 0 + 0.85 s · 0 ms · -4 dB · 0.92× · 740 Hz<br>`Magic_Spells/dark_magic_conjure_blast_4.wav` (3.100000 s) · in 0 + 1.54 s · 24 ms · -1 dB · 0.9× · 3300 Hz<br>`Magic_Spells/dark_portal_wind_effect_01.wav` (15.784958 s) · in 1.1 + 2.18 s · 148 ms · -7 dB · 0.91× · 1300 Hz | -2.0000 / +0.20 |
| 28 | 01:16.992 | Blood Sigil | Now · `Magic_Spells/water_spell_impact_hit_06.wav` (0.760313 s)<br>Whole file from 0, delay 0 ms, -3.13 dB, 0.72×, open. | +3.1500 / +0.20 |
| 29 | 01:19.548 | Blood Sigil | Proposal A<br>`Punches/kick_heavy_impact_01.wav` (0.525313 s) · in 0 + 0.42 s · 0 ms · -2 dB · 0.82× · 1000 Hz<br>`Punches/punch_grit_wet_impact_02.wav` (0.620000 s) · in 0 + 0.62 s · 18 ms · +0 dB · 0.78× · 4300 Hz<br>`Magic_Spells/dark_wind_suck_conjure_01.wav` (3.366208 s) · in 0.36 + 1.75 s · 145 ms · -6 dB · 0.78× · 1800 Hz | +6.7500 / +0.30 |
| 30 | 01:23.436 | Bone Sigil | Now · `Impacts_Smashable/rock_smashable_falling_debris_04.wav` (2.484250 s)<br>Whole file from 0, delay 0 ms, -2 dB, 0.83×, open. | +14.4500 / +0.30 |
| 31 | 01:27.929 | Bone Sigil | Proposal A<br>`Cinematic Sounds/cinematic_deep_boom_impact_01.wav` (2.800000 s) · in 0 + 1.1 s · 0 ms · -4 dB · 0.85× · 1150 Hz<br>`Foley/bone_break_neck_snap_crack_01.wav` (0.705917 s) · in 0 + 0.61 s · 25 ms · +0 dB · 0.83× · open<br>`Impacts_Smashable/rock_avalanche_landslide_debris_01.wav` (4.658625 s) · in 0.16 + 2.12 s · 180 ms · -4 dB · 0.92× · 2400 Hz | +0.1000 / +0.20 |

**Skill rebuild.** Duplicate mono to both channels and preserve stereo. Resample to 48 kHz and trim in source seconds. Pitch and speed use asetrate=48000×speed rounded to the nearest Hz, then aresample=48000. Apply the listed two-pole low-pass. Use linear fades, 2 ms in. For the impact and body, fade out over the smaller of 55 ms or 20% of pitched duration. For the tail use the smaller of 200 ms or 25%. Set fade start to pitched duration minus fade length. Apply layer gain, delay both channels with adelay, then sum in float with amix normalize=0.

For a standalone prototype, apply the static peak trim below to the raw sum to reach −1.00 dBFS. For the reel, use the raw sum or nominal current take. The two audition trims above are the gain before the limiter and the gain after it. If starting from a peak-trimmed prototype, subtract its peak trim from the first audition trim. Oversample to 192 kHz, use alimiter with limit=0.7161, attack=1 ms, release=20 ms, level=0 and latency=1, then return to 48 kHz PCM24. Apply the second trim and concatenate at 192 kbps as for the music.

EBU short-term loudness requires 3 s. For files under 3.1 s, repeat the complete item **for metering only** to fill 3.1 s. Take the maximum 3 s reading for every item. Each sound is played once in the reel. Re-measuring the decoded MP3 items gave -14.1 to -13.9 LUFS on that test. This matches audition level and includes limiting on sharp transients. The audit uses the unnormalised bank sounds.

| Prototype | Static peak trim (dB) | Result length |
|---|---:|---:|
| Marshal’s Cleave | -3.421385 | 0.828000 s |
| Bulwark | -5.049369 | 0.720125 s |
| Rime Lance | -2.316403 | 0.627396 s |
| Hoarfrost Field | +2.223217 | 1.912333 s |
| Witchmark | +0.313465 | 0.767313 s |
| Grave Circle | -1.062060 | 2.028896 s |
| Red Harvest | -5.691768 | 0.814292 s |
| Crimson Aegis | +0.652560 | 1.478375 s |
| Grave Spikes | -6.495701 | 0.790667 s |
| Marrow Shards | -2.638266 | 0.274688 s |
| Iron Sigil | -3.495562 | 1.815896 s |
| Frost Sigil | -3.059464 | 2.653021 s |
| Hex Sigil | -3.650316 | 2.543625 s |
| Blood Sigil | -5.491804 | 2.388604 s |
| Bone Sigil | -5.346953 | 2.484354 s |

[Audit and buying shortlist](E:/Projects/Gravemarch/docs/audio_audit_r36.md)
