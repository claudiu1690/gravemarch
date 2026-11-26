# Round 35 audio clip changes

All recordings come from the purchased Gamemaster Audio Pro Sound Collection v1.3. Pack paths below start at `E:/Assets/Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k/Gamemaster Audio - Pro Sound Collection v1.3 - 16bit 48k/`. Sword WAVs live in `Assets/Gravemarch/Audio/Clips/Combat/`. Each old project WAV had the same filename as its pack source. The [round-34 manifest](audio_clips_r34.md) covers the rest of the bank.

## Battle music

| Slots | Project WAV under `Clips/` | Pack source |
|---|---|---|
| Battle and Lord duel | `Music/music_cinematic_darkness_falls.wav` | `zzzBonus_Music_16bit44kOnlyzzz/music_cinematic_darkness_falls.wav` |

The source is 48 seconds. The project copy is a 42.857143-second stereo loop at 44.1 kHz. Source SHA-256 is `d8576a08ee91a982bc525c944890463e2e65f02837f640874983757731e3b213`. Project SHA-256 is `8be5c03ca388afa1d617326552586e63975cdde96c96895b493e01e7c1c24985`. [Loop edit and playback check](audio_state_r35.md#battle-music)

## Sword replacements

Rows follow the bank's take order. A plus sign joins two sources mixed into one WAV. Each hit also uses the live layer listed below when its shared voice budget permits.

| Cue and take | Old pack source | New project WAV | New pack sources |
|---|---|---|---|
| `swing` 1 | `Whooshes/whoosh_swish_med_fast_03.wav` | `sword_swing_01.wav` | `Whooshes/whoosh_low_deep_01.wav` + `Foley/foley_soldier_gear_equipment_metal_cloth_heavy_movement_med_01.wav` |
| `swing` 2 | `Whooshes/whoosh_swish_med_fast_01.wav` | `sword_swing_02.wav` | `Whooshes/whoosh_low_deep_04.wav` + `Foley/foley_soldier_gear_equipment_metal_cloth_heavy_movement_med_03.wav` |
| `swing` 3 | `Whooshes/whoosh_swish_med_fast_02.wav` | `sword_swing_03.wav` | `Whooshes/whoosh_low_deep_07.wav` + `Foley/foley_soldier_gear_equipment_metal_cloth_heavy_movement_med_07.wav` |
| `swing.heavy` 1 | `Whooshes/whoosh_low_deep_soft_03.wav` | `sword_swing_heavy_01.wav` | `Whooshes/whoosh_slow_deep_03.wav` + `Foley/foley_soldier_gear_equipment_metal_cloth_heavy_movement_strong_01.wav` |
| `swing.heavy` 2 | `Whooshes/whoosh_low_deep_soft_01.wav` | `sword_swing_heavy_02.wav` | `Whooshes/whoosh_slow_deep_07.wav` + `Foley/foley_soldier_gear_equipment_metal_cloth_heavy_movement_strong_03.wav` |
| `swing.heavy` 3 | Additional take | `sword_swing_heavy_03.wav` | `Whooshes/whoosh_slow_deep_11.wav` + `Foley/foley_soldier_gear_equipment_metal_cloth_heavy_movement_strong_07.wav` |
| `hit.bone` 1 | `Miscellaneous/Wood/wood_block_sticks_hit_clap_03.wav` | `sword_hit_bone_01.wav` | `Punches/punch_head_weapon_bat_impact_01.wav` |
| `hit.bone` 2 | `Miscellaneous/Wood/wood_block_sticks_hit_clap_01.wav` | `sword_hit_bone_02.wav` | `Punches/punch_head_weapon_bat_impact_03.wav` |
| `hit.bone` 3 | `Miscellaneous/Wood/wood_block_sticks_hit_clap_04.wav` | `sword_hit_bone_03.wav` | `Punches/punch_head_weapon_bat_impact_04.wav` |
| `hit.flesh` 1 | `Guns_Weapons/Knife_Sword_Pick/sword_impact_body.wav` | `sword_hit_flesh_01.wav` | `Punches/punch_general_body_impact_01.wav` + `Punches/punch_grit_wet_impact_03.wav` |
| `hit.flesh` 2 | `Punches/punch_grit_wet_impact_01.wav` | `sword_hit_flesh_02.wav` | `Punches/punch_general_body_impact_05.wav` + `Punches/punch_grit_wet_impact_07.wav` |
| `hit.flesh` 3 | `Punches/punch_grit_wet_impact_05.wav` | `sword_hit_flesh_03.wav` | `Punches/punch_general_body_impact_07.wav` + `Punches/punch_grit_wet_impact_09.wav` |
| `hit.heavy` 1 | `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_02.wav` | `sword_hit_heavy_01.wav` | `Punches/kick_heavy_impact_02.wav` + `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_01.wav` |
| `hit.heavy` 2 | `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_03.wav` | `sword_hit_heavy_02.wav` | `Punches/kick_heavy_impact_04.wav` + `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_04.wav` |
| `hit.heavy` 3 | Additional take | `sword_hit_heavy_03.wav` | `Punches/kick_heavy_impact_06.wav` + `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_05.wav` |

| Live layer | Old pack source | New project WAV | New pack source |
|---|---|---|---|
| `hit.bone` | `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_02.wav` | `sword_bone_edge.wav` | `Guns_Weapons/Knife_Sword_Pick/sword_hit_impact_heavy_04.wav` |
| `hit.flesh` and `hit.heavy` | `Punches/punch_low_deep_impact_04.wav` | `punch_low_deep_impact_05.wav` | `Punches/punch_low_deep_impact_05.wav` |

The swings combine a low air pass with a short section of soldier gear movement. Bone hits pair a dry bat crack with a damped steel edge. Flesh hits use a body impact and a quieter wet contact. Heavy hits combine a low kick with pitched-down steel. The deep punch layer is a byte-for-byte pack copy. The other sixteen combat WAVs are edited pack recordings.

Eleven old combat WAVs and their sidecars were retired. Four old takes still serve other cues and remain in the project. `punch_grit_wet_impact_01.wav` and `punch_grit_wet_impact_05.wav` serve `harvest`. `sword_hit_impact_heavy_02.wav` and `sword_hit_impact_heavy_03.wav` serve `sigil.iron`.
