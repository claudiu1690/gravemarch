# Round 36 audio files

All audio comes from the purchased Gamemaster Audio Pro Sound Collection v1.3, 16-bit/48 kHz edition. Project WAV paths in this manifest start at `Assets/Gravemarch/Audio/`. Pack paths start at `E:\Assets\Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k\Gamemaster Audio - Pro Sound Collection v1.3 - 16bit 48k`. SHA-256 covers the complete project file, including its WAV header. The 81 new paths below each have a new Unity .meta beside them.

## Music

| Use | Project WAV | Pack source files | SHA-256 |
| --- | --- | --- | --- |
| battle | `Clips/Music/music_iron_drum_low_drone.wav` | `Cinematic Sounds/cinematic_LowDrone1.wav`<br>`Metal/metal_drum_impact_thud_01.wav`<br>`Punches/kick_heavy_impact_02.wav`<br>`Metal/metal_med_impact_02.wav` | `5750a4018a66154c39172d86a679fce841c6b63a4131cc12b11474eef9fdaf76` |
| map | `Clips/Music/music_misty_woods_map.wav` | `zzzBonus_Music_16bit44kOnlyzzz/music_misty_woods_calling.wav` | `9abe59bc1e8f50ccf1aaf2345c09bf924dec5c59090ab7aaac210a138eba33ab` |
| ending | `Ending/Music/music_low_drone_light_rain.wav` | `Cinematic Sounds/cinematic_LowDrone1.wav`<br>`Animals_Nature_Ambiences/rain_light_hard_surface_loop_01.wav` | `ec9c1a7e659f869b5843b29141fc83b65af5bb5b7fe42f81c4a6b274c9a4a7cc` |

| Use | Length and frames | Integrated / true peak | Last → first PCM step, L / R¹ | RMS last / first 50 ms |
| --- | --- | --- | --- | --- |
| Battle and Lord | 144.000000 s · 6,912,000 at 48 kHz | −18.2 LUFS / −1.4 dBTP | −4,910 / −4,867 | −24.357 / −10.558 dBFS |
| Conquest map | 96.010249 s · 4,234,052 at 44.1 kHz | −18.2 LUFS / −5.3 dBTP | +15,760 / +91,908 | −25.758 / −23.944 dBFS |
| Regent score | 54.000000 s · 2,592,000 at 48 kHz | −17.1 LUFS / −4.4 dBTP | One-shot | — |

¹ Signed 24-bit counts. On a 16-bit scale the steps are about −19 / −19 for battle and +62 / +359 for the map. The downbeat accounts for the rise in energy after the battle wrap. On the map the rendered step differs from the gain-adjusted adjacent source samples by less than one 16-bit count per channel.

- **Battle.** Render 48 three-second bars at 80 BPM. Apply the reel’s per-bar hits, pitch, filters, fades, delays and pulse-group gain. The drone cell is six seconds long. Run it through the 900 Hz filter twice and retain the second pass for the wrap. Store the full arrangement as PCM24 stereo. The listening excerpt’s mastering and silence are exclusive to the reel. [Complete drum pattern and gains](audio_r36_listen/index.md)
- **Map.** At the original 44.1 kHz, choose the matching passages by comparing pitch-class energy and attack level, then refine the alignment by waveform correlation. Keep source frames 352,800 through 4,586,851 inclusive. Crossfade the final 33,075 frames linearly into source frames 319,725 through 352,799. Apply −4.3 dB. Both game loops measure −18.2 LUFS before their slot gains. The map therefore sits 6 dB under the nominal battle bed.
- **Ending.** Make a six-second cell for each source. Crossfade the tail of source 1–7 s into source 0.25–1 s over 750 ms. Loop both for 54 s. Apply −4 dB and an 800 Hz two-pole low-pass to the drone. Apply −10 dB and a 4,200 Hz two-pole low-pass to the rain. Sum at unity. The new score measures 2.1 LU below the previous score. Both use the same −12 dB ending slot.

All three music WAVs use stereo Vorbis streaming at import, preserve the source sample rate and have preload disabled.

## New effect WAVs

Cuts are in source seconds. Copy mono into both stereo channels, resample to 48 kHz, trim, change pitch with asetrate and resample to 48 kHz. Apply the listed two-pole low-pass and a 2 ms fade-in. End with the listed linear fade. Spatial projectile accents fold the two channels to mono. All outputs are PCM24. Any positive baked gain passes through a 0.988 peak limiter with 1 ms attack, no makeup and latency compensation. Release is 20 ms for the single accents and 25 ms for the layered effects. Bank gains are applied after these edits. [Bank gains, offsets and tail cadence](audio_audit_r36.md#round-36-implementation)

| Project WAV | Pack source | Start + cut (s) | Speed | Low-pass Hz | End fade ms | Baked dB | Output | SHA-256 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `Clips/SpellLayers/r36_cleave_impact_a.wav` | `Punches/kick_heavy_impact_01.wav` | 0 + 0.24 | 1× | Open | 48 | +0 | 0.2400 s · 2 ch | `e7dc41d0e4057b4f1046e7f106140ac8d7eac9f159c85e7b5d947e7d4a25f922` |
| `Clips/SpellLayers/r36_cleave_impact_b.wav` | `Punches/kick_heavy_impact_02.wav` | 0 + 0.24 | 1× | Open | 48 | +0 | 0.2400 s · 2 ch | `c4d8b1b41831dc6f44fac2fa4deaa0e827f823c11dc2cc575852fac846e9eccf` |
| `Clips/SpellLayers/r36_cleave_body.wav` | `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_01.wav` | 0 + 0.396 | 0.88× | 4500 | 55 | +0 | 0.4500 s · 2 ch | `153e8e61b2a11101db49d559bcc0de838efd3b618de569c0cd764076d04924ae` |
| `Clips/SpellLayers/r36_cleave_tail.wav` | `Cinematic Sounds/cinematic_deep_bass_pass_whoosh_05.wav` | 0.12 + 0.42 | 1× | 760 | 105 | +0 | 0.4200 s · 2 ch | `95e4f046f2166b065aa89a60012933db8bc3da19ac31331ee4372be21e8ea195` |
| `Clips/SpellLayers/r36_bulwark_impact_a.wav` | `Punches/punch_low_deep_impact_02.wav` | 0 + 0.3 | 1× | Open | 55 | +0 | 0.3000 s · 2 ch | `6cf21d0e933f3c02600cb1ac77f023cb5efca3c8d041c6d6373a3b111749111f` |
| `Clips/SpellLayers/r36_bulwark_impact_b.wav` | `Punches/punch_low_deep_impact_03.wav` | 0 + 0.3 | 1× | Open | 55 | +0 | 0.3000 s · 2 ch | `57e245a54056118c59ff149a243075a227e76f139c6ecef130f5c3f9976eff6c` |
| `Clips/SpellLayers/r36_bulwark_body.wav` | `Metal/metal_med_impact_02.wav` | 0 + 0.64 | 0.9× | 4300 | 55 | +0 | 0.7111 s · 2 ch | `62cf79d3eedab675a64bf019e0148a19e4f5d057fbf5810b59b1a3160f2c4cbb` |
| `Clips/SpellLayers/r36_bulwark_tail.wav` | `Metal/metal_scrape_deep_grind_squeak_01.wav` | 0.03 + 0.55 | 0.84× | 1400 | 163.69 | +0 | 0.6548 s · 2 ch | `ad3aed481310557a2600edc5f7101a0d9e490e3b16ecf34b1bc037c6b09f9fbe` |
| `Clips/SpellLayers/r36_lance_impact_a.wav` | `Punches/punch_low_deep_impact_01.wav` | 0 + 0.22 | 1× | Open | 44 | +0 | 0.2200 s · 2 ch | `be2e7e47ff3fc885572284a99fe4e87496b5ef51d0cc3cd0c10a96676f254900` |
| `Clips/SpellLayers/r36_lance_impact_b.wav` | `Punches/punch_low_deep_impact_02.wav` | 0 + 0.22 | 1× | Open | 44 | +0 | 0.2200 s · 2 ch | `537eb0323f4719d6c17af1aed476b32892f6f388d2e50ce30acb90844ff5f6bd` |
| `Clips/SpellLayers/r36_lance_body.wav` | `Magic_Spells/ice_blast_projectile_spell_01.wav` | 0.04 + 0.468 | 1.04× | 5900 | 55 | +0 | 0.4500 s · 2 ch | `6e6ce959c10842b7b8ecb5ce452f5550fa5abe0fea019dbdfb64688a3d6a4ed0` |
| `Clips/SpellLayers/r36_lance_tail.wav` | `Magic_Spells/ice_spell_impact_hit_shard_02.wav` | 0.02 + 0.3612 | 0.86× | 3000 | 105 | +0 | 0.4200 s · 2 ch | `0e0ef20cf83835c063bab904a3ecc1b69d13a15b1778904c856e8d3c3d8a7d41` |
| `Clips/SpellLayers/r36_hoarfrost_impact_a.wav` | `Impacts_Smashable/rock_impact_heavy_slam_02.wav` | 0 + 0.35 | 0.94× | 1000 | 55 | +0 | 0.3724 s · 2 ch | `2e4ebb17eaa323a507cff30c6124583b631f7ac329c53fa89aa0058352da865b` |
| `Clips/SpellLayers/r36_hoarfrost_impact_b.wav` | `Impacts_Smashable/rock_impact_heavy_slam_03.wav` | 0 + 0.35 | 0.94× | 1000 | 55 | +0 | 0.3724 s · 2 ch | `ede65942f78f02aed7812d802fd7bbb26b58bcd8aa17c71fa81653b5d60dc9bd` |
| `Clips/SpellLayers/r36_hoarfrost_body.wav` | `Snow_Ice/ice_cracking_melting_02.wav` | 0.1 + 1.05 | 1× | 3800 | 55 | +0 | 1.0500 s · 2 ch | `52857d77417499b40b519125508f3ae5010f2cbf675d4a2cd9d28480c8fb58d1` |
| `Clips/SpellLayers/r36_hoarfrost_tail.wav` | `Magic_Spells/ice_spell_freeze_ground_02.wav` | 0.12 + 1.55 | 0.86× | 2600 | 200 | +0 | 1.8023 s · 2 ch | `a3225c0c3a6f34b219cee175e85c6a011fb4056c97da57de7ed899be8eb0c70e` |
| `Clips/SpellLayers/r36_witchmark_impact_a.wav` | `Punches/punch_low_deep_impact_02.wav` | 0 + 0.23 | 1× | Open | 46 | +0 | 0.2300 s · 2 ch | `1c6b291bfa349fccff71396eba0d2cc63e3cc4f5bcb27c7071d32a89e9566384` |
| `Clips/SpellLayers/r36_witchmark_impact_b.wav` | `Punches/punch_low_deep_impact_03.wav` | 0 + 0.23 | 1× | Open | 46 | +0 | 0.2300 s · 2 ch | `f215291a172416cb92450c63be4b7599487c73dc06a4901af87a49d2bb0fb4bd` |
| `Clips/SpellLayers/r36_witchmark_body.wav` | `Magic_Spells/dark_magic_conjure_blast_3.wav` | 0.09 + 0.486 | 1.08× | 3200 | 55 | +0 | 0.4500 s · 2 ch | `c7d92e7439237e0b679d6140751a25b780c8ad21e315b2dd3ae561945966fd24` |
| `Clips/SpellLayers/r36_witchmark_tail.wav` | `Voice/Ghost/ghost_witch_voice_hiss_02.wav` | 0.04 + 0.3612 | 0.86× | 1700 | 105 | +0 | 0.4200 s · 2 ch | `348898e9d3a5fd27c012b1b17257b8a90049fee2184a7f9ffc110a2649c63288` |
| `Clips/SpellLayers/r36_gravecircle_impact_a.wav` | `Impacts_Smashable/rock_impact_heavy_slam_01.wav` | 0 + 0.45 | 0.86× | 1100 | 55 | +0 | 0.5233 s · 2 ch | `18dbe7f2a77231c1e8ca4884957188dd6e5dd700d91cbe69671d2478b27797c1` |
| `Clips/SpellLayers/r36_gravecircle_impact_b.wav` | `Impacts_Smashable/rock_impact_heavy_slam_02.wav` | 0 + 0.45 | 0.86× | 1100 | 55 | +0 | 0.5233 s · 2 ch | `97096b97d0b83b4445fd223537215617387c6d1a307d20b442f03a7e224373ca` |
| `Clips/SpellLayers/r36_gravecircle_body.wav` | `Magic_Spells/dark_portal_wind_effect_02.wav` | 0.75 + 1.65 | 0.96× | 1700 | 55 | +0 | 1.7188 s · 2 ch | `f2fb0797be3736497efaa1d199c66a3800bc6f327d3225f356369beaa45bc55f` |
| `Clips/SpellLayers/r36_gravecircle_tail.wav` | `Voice/Monster/voice_monster_roar_growl_groan_distant_01.wav` | 0.3 + 1.7 | 0.9× | 820 | 200 | +0 | 1.8889 s · 2 ch | `bfdbd4054d48691328680283c592a0632278c7590c2aa252cb4e1a62aefd4b34` |
| `Clips/SpellLayers/r36_harvest_impact_a.wav` | `Punches/kick_heavy_impact_02.wav` | 0 + 0.25 | 1× | Open | 50 | +0 | 0.2500 s · 2 ch | `58723c7c5743e2a122ea68e55efd5452d87653566d9f19234ba9278c0ae14111` |
| `Clips/SpellLayers/r36_harvest_impact_b.wav` | `Punches/kick_heavy_impact_03.wav` | 0 + 0.25 | 1× | Open | 50 | +0 | 0.2500 s · 2 ch | `8e64b6ecb7f6b39731f3879bd28e9e20e24c1ae31374e7003d9ade8c27ad82e1` |
| `Clips/SpellLayers/r36_harvest_body.wav` | `Punches/punch_grit_wet_impact_02.wav` | 0 + 0.46 | 0.92× | Open | 55 | +0 | 0.5000 s · 2 ch | `dd8369c7b92f34b1233ae6c14ed2914bd735981c24feb272be9d9cbe8f9f86b1` |
| `Clips/SpellLayers/r36_harvest_tail.wav` | `Magic_Spells/dark_wind_suck_conjure_01.wav` | 0.6 + 0.69 | 0.89× | 2150 | 193.82 | +0 | 0.7753 s · 2 ch | `96fdf79a0724c2e773288a98a9c0e350a8f26a4c6c311218c06b5de1e6b058ba` |
| `Clips/SpellLayers/r36_aegis_impact_a.wav` | `Punches/punch_low_deep_impact_01.wav` | 0 + 0.32 | 0.89× | Open | 55 | +0 | 0.3596 s · 2 ch | `2aeac3322504bc440a9db0a8a52716273902fe529c83465e102cebe98cbb7d7c` |
| `Clips/SpellLayers/r36_aegis_impact_b.wav` | `Punches/punch_low_deep_impact_02.wav` | 0 + 0.306208 | 0.89× | Open | 55 | +0 | 0.3441 s · 2 ch | `7f95630fb8ef0469df1f294b2e06d0bfe2d3758c570117fe66de6619d3267d49` |
| `Clips/SpellLayers/r36_aegis_body.wav` | `Magic_Spells/water_spell_impact_hit_02.wav` | 0 + 0.72 | 0.77× | 2700 | 55 | +0 | 0.9351 s · 2 ch | `575dbca2c9d8905ac60dfeb7569bfa073634865dae707ba9e18a94a0db13ec03` |
| `Clips/SpellLayers/r36_aegis_tail.wav` | `Magic_Spells/dark_wind_suck_conjure_01.wav` | 1.05 + 1.22 | 0.88× | 1700 | 200 | +0 | 1.3864 s · 2 ch | `8558536dde6ebcf75eb9d04497fbc1a312f4affac4ccb643d2c0e75a1428d494` |
| `Clips/SpellLayers/r36_spikes_impact_a.wav` | `Impacts_Smashable/rock_impact_spike_trap_02.wav` | 0 + 0.378 | 0.9× | 1900 | 55 | +0 | 0.4200 s · 2 ch | `ee1566ae5977a00801c7e7ea747eb0193521d28fd0d822926ff7ebc983cd4f2e` |
| `Clips/SpellLayers/r36_spikes_impact_b.wav` | `Impacts_Smashable/rock_impact_spike_trap_03.wav` | 0 + 0.378 | 0.9× | 1900 | 55 | +0 | 0.4200 s · 2 ch | `b001d4b8bbf962e3718d15fef1407e24fc6065131cc78bd338f8188185c60338` |
| `Clips/SpellLayers/r36_spikes_body.wav` | `Foley/bone_break_neck_snap_crack_01.wav` | 0 + 0.45 | 1× | Open | 55 | +0 | 0.4500 s · 2 ch | `a86fd9ccdb688c0abd43217d4b7e0eb5434f16bd64cacaae72a7a52b71bdbac9` |
| `Clips/SpellLayers/r36_spikes_tail.wav` | `Impacts_Smashable/rock_smashable_falling_debris_02.wav` | 0.06 + 0.4536 | 1.08× | 2200 | 105 | +0 | 0.4200 s · 2 ch | `0614302a6eb6a891dd6bca16128ef8835f1c74df14a321fe2c44dfad3b32b7dd` |
| `Clips/SpellLayers/r36_shards_impact_a.wav` | `Punches/punch_low_deep_impact_02.wav` | 0 + 0.18 | 1.15× | Open | 31.304 | +0 | 0.1565 s · 2 ch | `9ae6ba9ac0ea4bec375408325fd552367bf33a1648162208329a1d9ef2b513ba` |
| `Clips/SpellLayers/r36_shards_impact_b.wav` | `Punches/punch_low_deep_impact_03.wav` | 0 + 0.18 | 1.15× | Open | 31.304 | +0 | 0.1565 s · 2 ch | `ea2d9a2aa3e5ff00530a1285070a24a5a1f982012eb58688e99053dc4b39d4b1` |
| `Clips/SpellLayers/r36_shards_body.wav` | `Foley/bone_break_neck_snap_crack_02.wav` | 0 + 0.28 | 1.12× | 5600 | 50 | +0 | 0.2500 s · 2 ch | `06139b2e3795aeb6c4354c572fb1c0b65dd48ad6f9eb60e4b8d12d3275898fc1` |
| `Clips/SpellLayers/r36_shards_tail.wav` | `Whooshes/whoosh_swish_small_harsh_02.wav` | 0 + 0.193229 | 0.86× | 2100 | 56.171 | +0 | 0.2247 s · 2 ch | `e3df61ea9d7bd488d2c962a76436218358fd6bee98dabb61a999e9f4bc467cb9` |
| `Clips/SpellLayers/r36_sigil_charge_body.wav` | `Whooshes/whoosh_low_deep_soft_02.wav` | 0 + 0.18 | 1× | 850 | 36 | +0 | 0.1800 s · 2 ch | `90b028a52899f32498ac0338cf39db9b2532118d8ba30151012b25a28461cc80` |
| `Clips/SpellLayers/r36_sigil_charge_tail.wav` | `Metal/metal_scrape_deep_grind_squeak_01.wav` | 0.16 + 0.12 | 0.94× | 1200 | 25.532 | +0 | 0.1277 s · 2 ch | `a04e44517a66acfde4a7614d85d88719ea89a9134b4c98a8fa56c10e1c77e1af` |
| `Clips/SpellLayers/r36_sigil_iron_impact_a.wav` | `Cinematic Sounds/cinematic_deep_boom_impact_01.wav` | 0 + 1.55 | 0.94× | 1350 | 55 | +0 | 1.6489 s · 2 ch | `883384214fb6e167ff0d247291d63b2694bd6de36a11a02f226909b8f3733062` |
| `Clips/SpellLayers/r36_sigil_iron_impact_b.wav` | `Cinematic Sounds/cinematic_deep_boom_impact_01.wav` | 0 + 1.55 | 0.9024× | 1350 | 55 | +0 | 1.7177 s · 2 ch | `7a77c04de8043081ad003bd206a742bef2f6fe60c3b79af60546d9c22adcd4da` |
| `Clips/SpellLayers/r36_sigil_iron_body.wav` | `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_02.wav` | 0 + 0.46 | 0.73× | 4300 | 55 | +0 | 0.6301 s · 2 ch | `76f3fc40d8039909eb4c792b95651a53f6e0c4bd5f22042e3975710b6695cc5d` |
| `Clips/SpellLayers/r36_sigil_iron_tail.wav` | `Metal/metal_scrape_deep_grind_squeak_02.wav` | 0.02 + 1.32 | 0.79× | 1900 | 200 | +0 | 1.6709 s · 2 ch | `884ce1a2155a390969910a53ef6d5807bc9d2579da39e9f0097b74a425a51a4b` |
| `Clips/SpellLayers/r36_sigil_frost_impact_a.wav` | `Impacts_Smashable/rock_impact_heavy_slam_02.wav` | 0 + 0.71 | 0.8× | 1200 | 55 | +0 | 0.8875 s · 2 ch | `8c1af615d07f59e97c837529a28bbbac3efd1778866819de0cb689dac487cddc` |
| `Clips/SpellLayers/r36_sigil_frost_impact_b.wav` | `Impacts_Smashable/rock_impact_heavy_slam_03.wav` | 0 + 0.71 | 0.8× | 1200 | 55 | +0 | 0.8875 s · 2 ch | `ec5e952d55e76bf8c4a4996025697fde791a8ad980a5e06a17a24cffc3f5b63e` |
| `Clips/SpellLayers/r36_sigil_frost_body.wav` | `Magic_Spells/ice_spell_impact_shatter_02.wav` | 0 + 0.997604 | 0.84× | 6000 | 55 | +0 | 1.1876 s · 2 ch | `1ccb7d12cf7ab7a2dd931b973f424d8b9552b1df70840ba1a8c8915885c5116e` |
| `Clips/SpellLayers/r36_sigil_frost_tail.wav` | `Magic_Spells/ice_spell_freeze_ground_02.wav` | 0.28 + 1.87 | 0.83× | 2700 | 200 | +0 | 2.2530 s · 2 ch | `a81eb72474670c0eb36252c75ce2b2a03b88736dc8e80070821561ae83930696` |
| `Clips/SpellLayers/r36_sigil_hex_impact_a.wav` | `Explosion_Fire_Gas/explosion_deep_low_1.wav` | 0 + 0.85 | 0.92× | 740 | 55 | +0 | 0.9239 s · 2 ch | `30ea2b9abe88981ca00bda4b180a90ed453d336daca84375a4508b6025e112b2` |
| `Clips/SpellLayers/r36_sigil_hex_impact_b.wav` | `Explosion_Fire_Gas/explosion_deep_low_1.wav` | 0 + 0.85 | 0.8832× | 740 | 55 | +0 | 0.9624 s · 2 ch | `34fd6f874686dce2dfca8e13551437fe1f700f12b545f68d0cd0e59139369d4d` |
| `Clips/SpellLayers/r36_sigil_hex_body.wav` | `Magic_Spells/dark_magic_conjure_blast_4.wav` | 0 + 1.54 | 0.9× | 3300 | 55 | +0 | 1.7111 s · 2 ch | `dc0f3a8db9f76f0eedb58c08415bfd5861d384a171ce30b81bc077a7fb6103fe` |
| `Clips/SpellLayers/r36_sigil_hex_tail.wav` | `Magic_Spells/dark_portal_wind_effect_01.wav` | 1.1 + 2.18 | 0.91× | 1300 | 200 | +0 | 2.3956 s · 2 ch | `24a7392957d45358eeeabb84782f79b6155106fa9db669770a708a67f9e1fc03` |
| `Clips/SpellLayers/r36_sigil_blood_impact_a.wav` | `Punches/kick_heavy_impact_01.wav` | 0 + 0.42 | 0.82× | 1000 | 55 | +0 | 0.5122 s · 2 ch | `87deb64fef0e67fdade990f5cd62a5e6409b23028401b853480c54efe4f7352d` |
| `Clips/SpellLayers/r36_sigil_blood_impact_b.wav` | `Punches/kick_heavy_impact_02.wav` | 0 + 0.42 | 0.82× | 1000 | 55 | +0 | 0.5122 s · 2 ch | `019a72000fcc555ba1330eda9d0573469be43f1236759025d5e5b540ee401156` |
| `Clips/SpellLayers/r36_sigil_blood_body.wav` | `Punches/punch_grit_wet_impact_02.wav` | 0 + 0.62 | 0.78× | 4300 | 55 | +0 | 0.7949 s · 2 ch | `5de92d600c7d6ba7d2c9e4cfc52c254f8e2ddf6cd8fb475fa521bb50a7f9b1f0` |
| `Clips/SpellLayers/r36_sigil_blood_tail.wav` | `Magic_Spells/dark_wind_suck_conjure_01.wav` | 0.36 + 1.75 | 0.78× | 1800 | 200 | +0 | 2.2436 s · 2 ch | `08fe03b5f18581142c5099e7c91dc26bdc0dac7c2c530500f694226a68a20521` |
| `Clips/SpellLayers/r36_sigil_bone_impact_a.wav` | `Cinematic Sounds/cinematic_deep_boom_impact_01.wav` | 0 + 1.1 | 0.85× | 1150 | 55 | +0 | 1.2941 s · 2 ch | `3315069ada079de045d8502ab9690b525b58ebc4e08b603d7d4d12e4eaaedcca` |
| `Clips/SpellLayers/r36_sigil_bone_impact_b.wav` | `Cinematic Sounds/cinematic_deep_boom_impact_01.wav` | 0 + 1.1 | 0.816× | 1150 | 55 | +0 | 1.3480 s · 2 ch | `51703d1fcb22512b07d9f0283d4677b5e60aa97b91cc8108b6306fd32e001b92` |
| `Clips/SpellLayers/r36_sigil_bone_body.wav` | `Foley/bone_break_neck_snap_crack_01.wav` | 0 + 0.61 | 0.83× | Open | 55 | +0 | 0.7350 s · 2 ch | `eeb10e6497a17782ba86b50883d352ce56b607de95ba31ec9eda9641fd918fcf` |
| `Clips/SpellLayers/r36_sigil_bone_tail.wav` | `Impacts_Smashable/rock_avalanche_landslide_debris_01.wav` | 0.16 + 2.12 | 0.92× | 2400 | 200 | +0 | 2.3044 s · 2 ch | `53b5ca983839a1c6abf1da788b2c2c793f4fc5dfcf9793866542919aae30f588` |
| `Clips/Skills/r36_lance_hit_accent.wav` | `Magic_Spells/ice_spell_impact_hit_shard_02.wav` | 0 + 0.19 | 0.9× | 5200 | 42.222 | +0 | 0.2111 s · 1 ch | `ecb4e4f67602734dc78db99f9f9734a64042b7c8a4da5e69542dca5ac8fdb5f8` |
| `Clips/Skills/r36_witchmark_hit_accent.wav` | `Magic_Spells/dark_magic_conjure_blast_3.wav` | 0.09 + 0.22 | 1.08× | 2700 | 40.741 | +0 | 0.2037 s · 1 ch | `b9312629c99103d6f5f07f73330bddf01aa0dcca7dbeafea69bdbbc18ef3c7d4` |
| `Clips/Skills/r36_shards_hit_accent.wav` | `Foley/bone_break_neck_snap_crack_02.wav` | 0 + 0.17 | 1.12× | 5300 | 30.357 | +0 | 0.1518 s · 1 ch | `26ae0e5827709c31ecadc062f2777f1629acb1cb8e142fb69ebc67d7592eb99b` |
| `Clips/SpellLayers/r36_sigil_frost_nova_accent.wav` | `Magic_Spells/ice_spell_impact_shatter_01.wav` | 0 + 0.21 | 0.96× | 4700 | 43.75 | +0 | 0.2188 s · 2 ch | `ea5da4677582aaa52ff92bbf10f53ba933a1a0c765432ce56861238819282ab7` |
| `Clips/SpellLayers/r36_sigil_bone_pulse_accent.wav` | `Foley/bone_break_neck_snap_crack_03.wav` | 0 + 0.22 | 0.86× | 3500 | 51.163 | +1.575 | 0.2558 s · 2 ch | `52c360c31589df0198ccead896814bbfcf49eb6767173111b7989bae9f9f8d3b` |
| `Clips/SpellLayers/r36_sigil_area_accent.wav` | `Impacts_Smashable/rock_impact_heavy_slam_01.wav` | 0 + 0.23 | 0.87× | 1800 | 52.874 | +0 | 0.2644 s · 2 ch | `94f77e4ff3200153b003d8145a5e74c3835bd58f95e5969e965d169f6a7fd5f8` |
| `Clips/SpellLayers/r36_verdict_wave_accent.wav` | `Impacts_Smashable/rock_impact_spike_trap_01.wav` | 0 + 0.1 | 1.04× | 2900 | 19.231 | +0 | 0.0962 s · 2 ch | `544c645220baf60794fb4723ee158967b1d675c8a2d93faf055857961dea0ede` |
| `Clips/SpellLayers/r36_winterspear_nova_accent.wav` | `Magic_Spells/ice_spell_freeze_frost_01.wav` | 0 + 0.56 | 0.9× | 4400 | 55 | +0 | 0.6222 s · 2 ch | `a010b0b710f719035e61e07f1a84af9ea2a8cfd55de02faa8117638026f4381a` |
| `Clips/SpellLayers/r36_gravecircle_renew_accent.wav` | `Magic_Spells/dark_portal_wind_effect_02.wav` | 0.75 + 0.55 | 0.98× | 1700 | 55 | +0 | 0.5612 s · 2 ch | `70bd77d41dda9d2b3e5ccb699ee9d4aa6ced626ad7965852e4d46a63b91fbaff` |
| `Clips/SpellLayers/r36_aegis_fill_accent.wav` | `Magic_Spells/dark_wind_suck_conjure_01.wav` | 0.28 + 0.32 | 0.94× | 1900 | 55 | +14.186 | 0.3404 s · 2 ch | `97ce629af1d1374d00909d5bfce92719cbb0431fe555708f85807ad0e8bf4e6d` |
| `Clips/SpellLayers/r36_lord_iron_accent.wav` | `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_03.wav` | 0 + 0.491354 | 0.77× | 4700 | 55 | +0 | 0.6381 s · 2 ch | `c793e03de5222e2aa398207187eb7111720911dc06915fa91b7ac1244def7e42` |
| `Clips/SpellLayers/r36_lord_frost_accent.wav` | `Magic_Spells/ice_spell_impact_shatter_07.wav` | 0 + 0.78 | 0.86× | 5400 | 55 | +0.031 | 0.9070 s · 2 ch | `5299aa17c24cb6d0f84ec979b72765aeeb61e9b10d6df889b0b8818a34ab6665` |
| `Clips/SpellLayers/r36_lord_hex_accent.wav` | `Magic_Spells/dark_magic_conjure_blast_4.wav` | 0.32 + 0.8 | 0.93× | 3200 | 55 | +0 | 0.8602 s · 2 ch | `2c91f94052d9e082355d8f0435e4a770a72a7e66cc1ea4dfa471d1f75b18187b` |
| `Clips/SpellLayers/r36_lord_blood_accent.wav` | `Magic_Spells/water_spell_impact_hit_06.wav` | 0 + 0.7 | 0.75× | 3100 | 55 | +0 | 0.9333 s · 2 ch | `1360b9b658ddc98d4b1953b5eef6af37f686a3891f94726e893fa3ff205e0c43` |
| `Clips/SpellLayers/r36_lord_bone_accent.wav` | `Impacts_Smashable/rock_impact_spike_trap_02.wav` | 0 + 0.64 | 0.84× | 3500 | 55 | +0 | 0.7619 s · 2 ch | `0ff407875b8c610618fc8c725322069ae6d07518243b6a35dbe00b4e82e41a06` |
| `Clips/SpellLayers/r36_sigil_orb_accent.wav` | `Metal/metal_med_impact_02.wav` | 0 + 0.58 | 0.88× | 2800 | 55 | +0 | 0.6591 s · 2 ch | `dbbc44925be1bb126ae8a5c488e2a6ae66e4d9f2332eb847a2aadde4b9c2d228` |

## Full change list

Each of the 81 WAVs listed above and its .meta was added. The new folder `Clips/SpellLayers.meta` identifies the stereo layer directory. The three mono contacts live in Clips/Skills. The other non-audio files changed under the audio root are listed below.


- `GMSoundBank.cs`
- `GMAudio.cs`
- `GMAudio.Events.cs`
- `Editor/GMAudioImporter.cs`
- `Editor/GMAudioAudit.cs`
- `Resources/GMSoundBank.asset`
- New debug capture and sidecar, `R36SoundVideo.cs` and `R36SoundVideo.cs.meta`.

The table gives every Core edit, including the two existing cast calls updated to identify a pressed skill. Four calls in Hero.cs sit inside existing delayed callbacks. All other text on those lines belongs to the gameplay code.

| Under Assets/Gravemarch/Core/Scripts unless labelled Editor | Exact sound statement |
| --- | --- |
| Abilities.cs:143 | `if (circle != null && circleLevel == gc.level && Time.time >= circleRenewAt) GMAudio.Play("gravecircle.renew", p);` |
| Abilities.cs:277 | `GMAudio.Play("verdict.wave", c);` |
| Abilities.cs:338 | `if (aegisFill <= 0f) GMAudio.Play("aegis.fill", h.transform.position);` |
| Abilities.cs:358 | `GMAudio.Play("spikes", pressed: true);` |
| Battle.cs:1115 | `GMAudio.Play("sigil.orb", lp);` |
| Hero.cs:583 | `GMAudio.Play("sigil.frost.nova", c);` |
| Hero.cs:589 | `GMAudio.Play("sigil.area", c);` |
| Hero.cs:595 | `GMAudio.Play("sigil.area", c);` |
| Hero.cs:602 | `GMAudio.Play("sigil.area", c);` |
| Hero.cs:616 | `GMAudio.Play("sigil.bone.pulse", c);` |
| Horde.cs:939 | `GMAudio.Play(k.lordSpecial == "nova" ? "lord.frost" : k.lordSpecial == "blood" ? "lord.blood" : "lord.iron", e.Pos);` |
| Horde.cs:950 | `GMAudio.Play("lord.hex", e.Pos);` |
| Horde.cs:962 | `GMAudio.Play("lord.bone", e.Pos);` |
| Skills.cs:25 | `if (h && !repeat) GMAudio.Play(s.def.id, origin, pressed: Hero.Manual && !h.autopilot);` |
| Skills.cs:53 | `GMAudio.Play("verdict.wave", c);` |
| Skills.cs:547 | `GMAudio.PlayNearest(lance ? "lance.hit" : bone ? "shards.hit" : "witchmark.hit", e.Pos);` |
| Skills.cs:572 | `GMAudio.Play("winterspear.nova", pos);` |
| Editor/RegentEndingSetup.cs:73 | `Add("score", "Ending/Music/music_low_drone_light_rain", SoundBus.Music, -12f);` |

Documentation files are `docs/audio_audit_r36.md`, `docs/audio_clips_r36.md`, `docs/audio_state_r36.md`, `docs/audio_r36_before.zip`. The ZIP contains the original bytes of the edited files and retired WAV/meta pairs. The owned pack, selection reels and their index remain the source for rebuilding the chosen sounds.

### Retired WAVs

The following project-local WAVs and their .meta files were retired after checking game references. Their pre-edit copies are in the backup. Reused files remain in the bank.

- `Clips/Combat/punch_grit_wet_impact_01.wav`
- `Clips/Combat/punch_grit_wet_impact_05.wav`
- `Clips/Combat/sword_hit_impact_heavy_02.wav`
- `Clips/Combat/sword_hit_impact_heavy_03.wav`
- `Clips/Music/music_cinematic_darkness_falls.wav`
- `Clips/Skills/bow_crossbow_arrow_shoot_type1_01.wav`
- `Clips/Skills/bow_crossbow_arrow_shoot_type1_05.wav`
- `Clips/Skills/dark_wind_growls_03.wav`
- `Clips/Skills/dark_wind_growls_04.wav`
- `Clips/Skills/dark_wind_suck_conjure_01.wav`
- `Clips/Skills/fear_confuse_horror_spell_01.wav`
- `Clips/Skills/fear_confuse_horror_spell_06.wav`
- `Clips/Skills/ice_spell_forming_shards_03.wav`
- `Clips/Skills/ice_spell_forming_shards_04.wav`
- `Clips/Skills/ice_spell_freeze_ground_01.wav`
- `Clips/Skills/ice_spell_freeze_ground_02.wav`
- `Clips/Skills/ice_spell_impact_shatter_02.wav`
- `Clips/Skills/ice_spell_impact_shatter_07.wav`
- `Clips/Skills/sword_hit_impact_ringing_01.wav`
- `Clips/Skills/water_spell_impact_hit_05.wav`
- `Clips/Skills/water_spell_impact_hit_06.wav`
- `Ending/Music/music_cinematic_reveal.wav`

### Other project WAVs

These 109 retained WAVs complete the SHA-256 inventory of the 190 active WAVs. Earlier manifests cover their existing sources and edits. [Round 34](audio_clips_r34.md) · [Round 35](audio_clips_r35.md)

| Retained project WAV | SHA-256 |
| --- | --- |
| `Clips/Ambience/bell_small_muted_01.wav` | `35f9ab549a117cadd9a6bd92ac9e53c7d9aa3f1f8c6de19fd2a96cae597a57a8` |
| `Clips/Ambience/bell_small_muted_02.wav` | `b00be45f4a31401390efe4cb585780be2ceaea77f02e017e2dc349c3140d4a9a` |
| `Clips/Ambience/bird_crow_call_squawk_distant_01.wav` | `554326c2bd84042ca835c52ed009b279c781ad07b91bc45966f1e57a5ca2ef7a` |
| `Clips/Ambience/cinematic_LowDrone1.wav` | `db2eed1fff39096c86b4c90c259c2c00334920f208158be14ade74590fac51e9` |
| `Clips/Ambience/crickets_chirping_night_ambience_loop.wav` | `1248d184db39de4d15004d263d3afe86cd61a33d89e95a2d135ab8da13d13d0b` |
| `Clips/Ambience/fire_burning_flames_crackle_loop_02.wav` | `61539d21d63e77d142bcc18eb9c812cfb783f5bc64c755e6b126dabd57fe452c` |
| `Clips/Ambience/metal_low_creak_squeak_04.wav` | `d41d5cbf1f3fe8eb656171c2927354e393d33180851938756a9f9d7a9ad0cbb7` |
| `Clips/Ambience/metal_low_creak_squeak_08.wav` | `a4ac6cc657adf183da98bae46cdac5c13ae14b3d3e63bd44ded818c3eba498b2` |
| `Clips/Ambience/swamp_night_frogs_crickets_insects_loop_02.wav` | `6987cf4a9c4fdf75d1731047093aba2438c727dde08da22af0dd1afdd69bc45f` |
| `Clips/Ambience/water_drops_drips_multiple_05.wav` | `0829b201923d4c042de6488a20b0cfdb03b1737f61636e6ed00de5ff640d05b5` |
| `Clips/Ambience/water_drops_drips_multiple_08.wav` | `9a0d3503f3379726a5760282dfae5f2aee60a2bbf366ea77bbe2d6b0dc15bc61` |
| `Clips/Ambience/wind_cold_howling_haunted_loop_02.wav` | `13d4cacf8e5d907951cf07125a2d2f2fc9e7e0c0bbfdbfd2342ee4b36f3b55a2` |
| `Clips/Ambience/wind_general_gusty_low_loop_02.wav` | `503daa7e14e852e275abfe2129371cc2e7164e09bb7854e7536ec857ea1d7bd4` |
| `Clips/Ambience/wind_general_soft_low_loop_05.wav` | `076c758557f5e6b42fd2b4d23d70c1c6a77dc39fbca21cb031e48e87d6b7ff14` |
| `Clips/Combat/bone_break_neck_snap_crack_01.wav` | `7fef5a25c2f83680957935587f114999bfd3de2fb9f629678204c5351ed17178` |
| `Clips/Combat/bone_break_neck_snap_crack_02.wav` | `6b1040bc56fbfd49ba50084892d7c5967c85de6df45fbe97eedc701e5e4b757d` |
| `Clips/Combat/bone_break_neck_snap_crack_03.wav` | `21b186090756f0c812d51ecf9e8642aca66fe2e714fa2b2354329dfd04a4fccb` |
| `Clips/Combat/bone_break_neck_snap_crack_04.wav` | `b6f3dd4b12c93a92dde89224b2eae25d85c8f5b504285494b8271586dbabf1cc` |
| `Clips/Combat/cinematic_deep_low_whoosh_impact_03.wav` | `bb8c734e6903da359ba95a3c9daced93da0e579268140cf288217f276e8973cb` |
| `Clips/Combat/cinematic_deep_low_whoosh_impact_05.wav` | `a07f0cdce0adf50af9b5b097d6fd5c5931b3ef423ec42c6e7ef15770b77c4856` |
| `Clips/Combat/metal_med_impact_01.wav` | `0a78dd8154909bc5469505eeabad8cd1dd37ea56a67d180877fcbc7c1e2c9279` |
| `Clips/Combat/metal_med_impact_02.wav` | `50a16d9ebd956c9ac1d36b02674c81472f0d4a0a688fb7e588932067831f8d05` |
| `Clips/Combat/punch_low_deep_impact_05.wav` | `767294a4f8b49aad9434736a74004107219b976c94c8140b2aa8893ed151c6e4` |
| `Clips/Combat/rock_smashable_falling_debris_02.wav` | `838283ef9b7cafd958e2f15decb2c52194f7650b98b2624aab976f46ecb52fef` |
| `Clips/Combat/rock_smashable_falling_debris_04.wav` | `3a244f4b5c63492785f0191c9b2780c34501c8bb5d2d53687ec728179f7abbf1` |
| `Clips/Combat/sword_bone_edge.wav` | `2ba247c4bd9ebc172954ab35ad29b9e16b7a969aec8a79121e8c1a24f26161b3` |
| `Clips/Combat/sword_hit_bone_01.wav` | `2e03c53f0a15cc90cfe15706f7ce62004aaeef672bf6b309d0b80fd15afb4329` |
| `Clips/Combat/sword_hit_bone_02.wav` | `58add867af83933e80d2611f8648feb36c1ff07574244b768336677c254abb00` |
| `Clips/Combat/sword_hit_bone_03.wav` | `79d4ab99492f4fc897d0e479b261c18a49486b8b2d70b0c38e540cbdb191fcde` |
| `Clips/Combat/sword_hit_flesh_01.wav` | `c98a5936b790f00ed41900e8c9f1c9891979f9e016aab5504e873d290643c312` |
| `Clips/Combat/sword_hit_flesh_02.wav` | `57def8a64921b66b4fe12058f6c24ddb1d72853356465d4073ffd08771e15d71` |
| `Clips/Combat/sword_hit_flesh_03.wav` | `637671a54e0f8bf90e5006d0dd651838c834a04350024b62e790223013d84441` |
| `Clips/Combat/sword_hit_heavy_01.wav` | `2981fa1b37a2c6c0bf74abfe39f43598f3d2873324611fad41df1f339dba185a` |
| `Clips/Combat/sword_hit_heavy_02.wav` | `53656a1399b6440d2875cac9cec126e27e9ae0531fba9c688cf9b46839f67db0` |
| `Clips/Combat/sword_hit_heavy_03.wav` | `9a102a332208ccf1effb6e40a469bc1330cf0aa2e1bd8c07f0138b7ab57d6491` |
| `Clips/Combat/sword_swing_01.wav` | `22e15a2f320ee8a07b46f2a5d10403e17196a176c6411c66a7c4ac8f8f9fb746` |
| `Clips/Combat/sword_swing_02.wav` | `1bb2446e5db113f359c361ac258c88f3421a37920d86ac726a2597f2d0d37d82` |
| `Clips/Combat/sword_swing_03.wav` | `c9a8e3515e7609f986777937e8ec20f510102fd43a4328637847c810d6b387e0` |
| `Clips/Combat/sword_swing_heavy_01.wav` | `2c46cca8b716fefdaf68e60ee286d5b134d4225699b2314b7f49e6e7cd3dee85` |
| `Clips/Combat/sword_swing_heavy_02.wav` | `a0e20b3ccb3aa53c3d3bb329d697b19351cb85e7edb7d930ed56aa52e7dea681` |
| `Clips/Combat/sword_swing_heavy_03.wav` | `23ce61e1e9155ef25838aafef0f0ea6f3e15ed3228f30543dc91762c5f021ca3` |
| `Clips/Combat/troll_monster_death_croak_01.wav` | `3b05a9ac43c20b8cfa1f078367c2c2a9b5844962feb37c92d868cbfb4aac4a59` |
| `Clips/Combat/troll_monster_death_croak_02.wav` | `fc7e6e3836b066aaf3172250f26afa1985372a8f7345e75be259ce461397e350` |
| `Clips/Combat/troll_monster_death_low_01.wav` | `ab1093268ffada08a15ad63462e019bb8c6b6dad2c4f0316b87cdc49fd22a7cf` |
| `Clips/Combat/troll_monster_death_slow_04.wav` | `8470da8af8fa3f87750071de93a48ad511f09f057a0656a00852bc5a27609045` |
| `Clips/Combat/troll_monster_death_slow_08.wav` | `bda84064e0050f3a0462aafc5275340b73affb1addc56af54a11ab2a2e2adce6` |
| `Clips/Combat/voice_male_d_hurt_pain_low_01.wav` | `615d258e3c4c46c73530fedb14da742b2c78ad63bd817ee260c20be1335640e0` |
| `Clips/Combat/voice_male_d_hurt_pain_low_02.wav` | `d2c6a932fbe34d7c87a804abd26b524a718a63a94338417f8a0ed1d1420e0e92` |
| `Clips/Combat/wood_block_sticks_hit_clap_rattle_05.wav` | `80d83668396538de315616854d24faea7be826b2d4f26709bf100ecb087063cb` |
| `Clips/Skills/casting_charge_whoosh_buildup1.wav` | `ec7997835f7b9089f5b4618d5c1c3ac44d203ffb7fc63e6aa99c5596d017e7a1` |
| `Clips/Skills/casting_charge_whoosh_buildup7.wav` | `a9a7207b6aa3f52238458fb67f445a58b892f6d08e31bcf5308bf205d3eb8f0a` |
| `Clips/Skills/dark_magic_conjure_blast_3.wav` | `30934a1290e2c0b245ff1a7e27aaab7479102e446e1bae1547eef5dc5cce0b0a` |
| `Clips/Skills/dark_magic_conjure_blast_4.wav` | `1d6eef2f16838c946acd4cfa038229958f796d8086580d03d46f745d12f25491` |
| `Clips/Skills/wood_tree_branch_break_01.wav` | `89d50c630209f88bb1948325cc169d3c525244dfe9f468dbbd9d57fb36a76688` |
| `Clips/Skills/wood_tree_branch_break_03.wav` | `3fd5641119bb2ca17cc1202dc84474ab4c8cef8cc2bcfe3bd33a19a186860d5a` |
| `Clips/Steps/footstep_dirt_walk_run_01.wav` | `d9243bbc188e1f54d785d33584ae77d9787eaedde73e2387d191beb1d39b9dd2` |
| `Clips/Steps/footstep_dirt_walk_run_02.wav` | `bd0a8cb40ae6de8621c36e0f38167cfbf46911d50a3e238d607d6461cdf46915` |
| `Clips/Steps/footstep_dirt_walk_run_05.wav` | `09da57dcd5013cc187c4d1a76a0be32ac1694464a35e74b5265d931ab1001944` |
| `Clips/Steps/footstep_grass_run_02.wav` | `9a0834dd09897b568e6ef84cd5aaa3fbe655f6db17165d5f6ca5d189be0c3684` |
| `Clips/Steps/footstep_grass_run_04.wav` | `cb8d3f16a1d5023facc39f7748999d865559fa97966728b488cd3b7fb59fb70d` |
| `Clips/Steps/footstep_grass_run_05.wav` | `29e70af6b3b3807635c0972448162858130f8ec83d0e3a13c02101dadf42debb` |
| `Clips/Steps/footstep_gravel_run_02.wav` | `b7c8dd9365589b55e205d5126d0ab6f0c17f3af24499a2971e7b283a6b7b3a3d` |
| `Clips/Steps/footstep_gravel_run_03.wav` | `fd9e4668f258c4d8b2a10ca2de029886483902d684aa8e205fd8ea3db2d63e9c` |
| `Clips/Steps/footstep_gravel_run_04.wav` | `344ea924eba6e41a47848052e3a55f50bcac92947b5f3d1dbc7a14cca0b7c451` |
| `Clips/Steps/footstep_mud_run_01.wav` | `b141120065a2dd8391b0b65f88af9e7afecc67f02709ab8b15a4f2c80d81a09f` |
| `Clips/Steps/footstep_mud_run_02.wav` | `4df7df2850ad8e6bc92426789fd9faf345425bab3771642c5b820fd88e90220e` |
| `Clips/Steps/footstep_mud_run_04.wav` | `8ed8675776d56414bb8577468d8a95b9df159344cf1ff32818af36694c7c0b92` |
| `Clips/Story/bell_large_ringing_01.wav` | `66ad83db257db79a1ead7b4abe4619cda3105f495a957599d6dee51667268d53` |
| `Clips/Story/casting_charge_matter_grow_01.wav` | `2e6c0744b909955c3ecacf00d5b46d08dfe47f5afe170065b4657671d0e1c697` |
| `Clips/Story/casting_charge_matter_grow_03.wav` | `00d1ce0d2cec44b595c2abf1b79bfad1aba9ac723754b8feff5708459b4056a5` |
| `Clips/Story/cinematic_deep_bass_pass_whoosh_05.wav` | `6339a54a03812977e96377c0c3282a465bdc1fc62598a71ce9eba056a1c1e156` |
| `Clips/Story/cinematic_deep_bass_pass_whoosh_06.wav` | `728b5302a3fcb0acd4cbd06cd70a28a98425af97b5d4e943f6ef363d3abb1ce8` |
| `Clips/Story/cinematic_deep_bass_rumble_01.wav` | `8a37d3769270d76b0746203dee414c051e174adf45fff482d35cf2e1b3cbd28e` |
| `Clips/Story/cinematic_deep_bass_rumble_02.wav` | `ddbfb5636bde0aa1baf9648c7c3ef1c92f0b42136fcde9d30b4ac7547299c005` |
| `Clips/Story/cinematic_deep_boom_impact_01.wav` | `5cb9d8ba022f290547c4c8c71711d3ca3446f46c81e8f7ba962d3d7e26c91df6` |
| `Clips/Story/door_old_wooden_close_thud_04.wav` | `f79d590c38a75b4890c2c17ef0a3cda250defc603e50394d033ab526ee00da07` |
| `Clips/Story/door_old_wooden_close_thud_05.wav` | `f6aaa9bf74452ac0acc5fdd414ca53c84763468cf54022e8e27af638360d980a` |
| `Clips/Story/fear_confuse_horror_scare_01.wav` | `498fa82b688e5b5c5c604d5f60883e01699750812d9116160bd362aa9bed6620` |
| `Clips/Story/fear_confuse_horror_scare_02.wav` | `076b92b8dd4c1c7d26ea64391ebb2c24bad85be90d2876215f379e5f43b1606a` |
| `Clips/Story/impact_deep_thud_bounce_04.wav` | `c827597693199ecbacc0c4e3354c0f96960cb1c0478b22945b6e2f5628cdb2de` |
| `Clips/Story/light_in_dark_spell_01.wav` | `b05a28340b3556007809fd2366f44ff2bba6c53b25e052010ded519349d15011` |
| `Clips/Story/light_in_dark_spell_05.wav` | `f608593b21cddba7bf29443404beff34b74cf285980e5455e2fa2faf942e64c7` |
| `Clips/Story/metallic_glimmer_drone_05.wav` | `f1b12bd426638222a1d21c65c6470ead8132fe82a6b2153abaa9f0fe26131b70` |
| `Clips/Story/rock_impact_heavy_slam_03.wav` | `414cbb6fc047f4feadfa5ce1977afd99493927b0a3c11bba15937c39facb3b5a` |
| `Clips/Story/rock_impact_heavy_slam_04.wav` | `df6a88ca68f96bf10f5c06b935a188bfa9564a89c93e0312038d12bbfed3bbd5` |
| `Clips/Story/whoosh_object_pass_large_to_left_01.wav` | `d97f8f3fb3f0c27fc9ad8d4364ecca79eb95efcaea604910ea2a928ddaa17ce3` |
| `Clips/Story/whoosh_object_pass_large_to_right_01.wav` | `ed85a7f6af9891ffd498a74f018800418b1953423b6703c9fc0c483fbad4f5ef` |
| `Clips/Story/whoosh_slow_deep_04.wav` | `c560d4fff108cac1170eb1cb1dbc564054ad2dbbe06c639cc8239614380c5fd9` |
| `Clips/Story/whoosh_slow_deep_05.wav` | `c8d1a60da5f6d5502d54cfa2f67511ba70b9fb35c732a4c96d0ff1c43ab492bb` |
| `Clips/UI/bell_med_ringing_01.wav` | `c564f679d8c9514e28229b156e28dd084769b6efebfc9d3138602e433376bd5b` |
| `Clips/UI/bell_med_ringing_02.wav` | `b5885f0f63634a1b5ae36ddd245f59a342004bad868601f0e1d8c3c791c627a7` |
| `Clips/UI/foley_soldier_gear_equipment_movement_grab_item_05.wav` | `c26b5e6dcf82e9a4e93e6f1c1b3df97db14e3df8131476ed6b6f209ed599a5b4` |
| `Clips/UI/foley_soldier_gear_equipment_movement_grab_item_07.wav` | `f47549e74ac375655f854c6ad53ef5e76d5d7276fa6b0436518ea15c9aaae2ba` |
| `Clips/UI/magic_spell_book_page_turn_01.wav` | `c7e062d2480026bad7dfd425ed9b297360a9777e3bace10ec8c04d0bfb17cd69` |
| `Clips/UI/magic_spell_book_page_turn_04.wav` | `40d2a0e58f8d18ccad0c1eaa95b443c839cf9cf5b63116a3f7ad88baef66a2f2` |
| `Clips/UI/magic_spell_book_page_turn_05.wav` | `e486990806778e716312b8ee7455cf44619ced857f14629a496365f6fff28adb` |
| `Clips/UI/metal_small_movement_08.wav` | `d898d20fa9490f45af061ad05e223c97663558bcf39e7b94d2b11c298d752fa1` |
| `Clips/UI/metal_tiny_hit_impact_01.wav` | `ced09753a04d05a15fb1a82900e583df952323aedf60ba03e2faae689569bc2c` |
| `Clips/UI/small_box_open_03.wav` | `8dfc4a382d1d7fc102b53ba3c76d9b2a28e7eeb7a9f56a9ab96ce70b9a109b6b` |
| `Clips/UI/small_box_open_04.wav` | `d3105e4848fde0f2718db6c127a9f3b49ca3321485a37e5ffd90b8e3f7867fec` |
| `Clips/UI/ui_button_simple_click_03.wav` | `e68beb7af3ec438940470de7571f547940d30f4e5763606a9111740c79a27ddf` |
| `Clips/UI/ui_button_simple_click_06.wav` | `cffe89ca7c611349bf33ce7175b96dd9c7da104196b1197b323a798768fa1192` |
| `Clips/UI/ui_menu_button_scroll_05.wav` | `909e9d70b162b9bf2489eca93b7cba8079f69a66ca0cf476d7268ec54291feaf` |
| `Clips/UI/ui_menu_button_scroll_07.wav` | `7ecfe9b1758b8931b75752755e225314b19de62f61dd4db33776d758f05267a5` |
| `Ending/Ambience/rain_heavy_loop_01.wav` | `78c5b04f7b0042ba45bc9bcd7e077b00ee32a6399ad37828b2c0e42f673fdfce` |
| `Ending/Ambience/rain_light_hard_surface_loop_01.wav` | `837a80705d06bd748445fb860701f919fbf58d2fd419ff6c4322cb48ef91516b` |
| `Ending/Weather/thunder_lightning_strike_rumble_03.wav` | `6955b09625d2b42f2732bcfa235ababc46131251b2eaadab8c5fcefb1db025b2` |
| `Ending/Weather/thunder_lightning_strike_rumble_04.wav` | `ffa7ad096f7ae31f683b1ad14f32beeed43ee022eb773b7a326e2d287c213c6e` |
| `Ending/Weather/thunder_lightning_strike_rumble_05.wav` | `70899bbcd8660fd3769da28714e494ce671540c654efe277aa2d93fe2d777916` |
