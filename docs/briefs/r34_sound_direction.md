# Round 34: sound direction (Fable, 2026-11-25)

_For the Codex Sound lane. Design only. Folder and file names below were read from the Gamemaster pack's directory
listing; **no clip was listened to**. Treat every named file as a candidate to audition, not a pick. Counts and volumes
marked "start" are proposals to tune by ear. Skill names were not checked in code, so skills are mapped by Domain._

Pack root: `E:\Assets\Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k\Gamemaster Audio - Pro Sound Collection v1.3 - 16bit 48k`

## The sound of Gravemarch

- **Tone:** cold, dry, heavy. A graveyard war heard from above: wind, iron, bone, a bell. Few sounds, each with weight.
- **Weight:** low end belongs to the hero's hits, the Lords and the bell. The horde is mid and high (clatter, cracks) and
  stays thin, so 300 bodies sound like a crowd of bones, not a wall of noise.
- **Magic is dark and physical:** wind, ice cracking, a low blast. Never sparkles, twinkles or chimes.
- **Rewards are quiet and metallic:** a coin bag, a page turn, one bell. No jingles, no "ta-da".
- **Silence is a tool:** before the Lord enters and before the bell, duck everything else for a moment.
- **Avoid (whole folders):** `Comedy_Cartoon`, `Retro`, `Retro_Classic`, `Sci-Fi`, `Sci-Fi Weapons`, `Guns_Weapons\Guns`,
  `Bullets`, `Guns_Silenced`, `Taser`, `zzzFun Weaponszzz`, `Alarms_Beeps_Siren`, `Animal_Impersonations`,
  `Voice\Fun Characters`, `Fun Creatures`, `Goblin Fairy`, `Announcer Classic FPS`, `Human Radio`, `Backgrounds`
  (machines and crowds), `Vehicles_Engines_Motors`, `Electricity_Hums`.
- **Avoid (by name inside good folders):** anything with `comedy`, `happy`, `jingle`, `sparkle`, `twinkle`, `shinny`,
  `pop`, `bubble`, `cha_ching`, `retro`, `beep`; `zombie_voice_brains_*`, `zombie_voice_comedy_01`, `zombie_eating_*`;
  `voice_male_b_hurt_pain_comedy_*`; all `voice_male_soldier_*` lines (modern speech). No spoken words anywhere.

## Priority order (who wins when voices run out)

Higher rows are louder and are never cut. Lower rows are quieter, limited, and are the first to be dropped.
Volumes are relative to the hero's hit = 100. All numbers are **start values, tune by ear**.

| Rank | Group | Volume (start) | Voices at once (start) | Rule |
|---|---|---|---|---|
| 1 | Boss and story cues: bell, Lord's entrance, Regent sweep/lunge/rune ring, victory, defeat | 110 | 1 each | Never cut. Ducks ambience and horde by about a third while it plays. |
| 2 | Hero hurt | 100 | 1 | Never cut. At most one every 0.4 s. Not 3D (always heard). |
| 3 | Hero's own hits (sword on body) | 100 | 4 | Never cut. Many enemies hit by one swing = one hit sound, a little louder, not one per enemy. |
| 4 | Sigil cast | 100 | 1 | Never cut. |
| 5 | Banners on screen, level-up, card pick | 85 | 1 each | UI group, not 3D. |
| 6 | Elite, captain and Warden attacks and deaths | 80 | 3 | These warn the player; keep them clear of the horde. |
| 7 | Skill casts (the always-on skills) | 60 | 2 per skill, 6 in all | A skill firing twice inside 0.1 s plays once. |
| 8 | Hero swing (whoosh) | 55 | 2 | The hit matters more than the swing. |
| 9 | Gear and loot pickups | 55 | 2 | |
| 10 | Enemy deaths (horde) | 40 | 4 | At most one new death sound every 0.06 s; the rest are silent. Nearest to the hero wins. A mass kill (10 or more in 0.2 s) plays one "many bones" sound instead. |
| 11 | Small pickups (XP, coins) | 30 | 2 | At most one every 0.05 s; raise pitch a step per pickup in a streak, reset after 1 s. |
| 12 | Hero footsteps | 25 | 2 | Silent while a rank 1 cue plays. |
| 13 | Menu clicks and hovers | 50 (UI) | 1 | Hover at most one every 0.08 s. |
| 14 | Ambience, music | bed | 2 loops + sparse one-shots | Always under everything. |

Horde bodies make **no** sound when they spawn, walk, swing or get hit without dying (this round). Only deaths.
Every limited sound gets pitch variation of about ±6% and volume ±2 dB (start), and never repeats the same file twice in
a row. With the high camera, do not let distance falloff hide rank 1–5: play those flat (2D).

## Events and candidate sounds

| Event | Folders / kinds | Candidate files (audition) | Notes |
|---|---|---|---|
| Sword swing | `Whooshes` | `whoosh_swish_med_fast_01..04`, `whoosh_weapon_knife_swing_01..04`, `whoosh_low_deep_soft_01..03` (heavy weapons) | Short and dry. Not `fan_spin_*`. |
| Sword hit on a body | `Guns_Weapons\Knife_Sword_Pick`, `Punches` | `sword_impact_body`, `sword_hit_impact_01..04`; layer `punch_low_deep_impact_01..10` under it for weight | Only one `sword_impact_body` exists: vary with pitch and the layer. |
| Heavy hit / kill blow on elite | same | `sword_hit_impact_heavy_01..05`, `punch_heavy_huge_distorted_01..04` (very quiet layer) | Rank 3. |
| Hit on bone (skeletons) | `Miscellaneous\Wood`, `Punches` | `wood_block_sticks_hit_clap_*`, `punch_head_weapon_bat_impact_01..05` | Dry crack instead of a wet thud. |
| Hit on flesh (demons) | `Punches` | `punch_grit_wet_impact_01..10`, `punch_general_body_impact_01..08` | |
| Hero hurt | `Voice\Human Male D` or `C`, `Punches` | `voice_male_d_hurt_pain_*`, `voice_male_c_hurt_pain_*`; layer `kick_hard_impact_01..08` | One voice set per character: the two Sidekick characters in round 36 may need `Voice\Human Female A/B`. Keep the voice quiet, the impact loud. |
| Skeleton death | `Foley`, `Miscellaneous\Wood`, `Miscellaneous\Gravel Dirt Stones` | `bone_break_neck_snap_crack_*` (4 files), `wood_block_sticks_hit_clap_rattle_*`, `wood_tree_branch_break_*`, `stones_gravel_small_dirt_movement_*` (the collapse) | Only 4 real bone files: build 8–10 variants by layering crack + rattle + pitch. Mass kill: `rock_smashable_falling_debris_01..04` pitched up. |
| Demon death | `Voice\Troll Monster`, `Voice\Monster`, `Magic_Spells` | `troll_monster_death_low_*`, `troll_monster_death_croak_*`; tail `fireball_impact_sizzle_burn_*` | Pitch down a little. Not `troll_monster_laugh_*` or `taunt`. Short ones only for the horde. |
| Elite / captain / Warden death | `Voice\Troll Monster`, `Cinematic Sounds` | `troll_monster_death_slow_*`, `cinematic_deep_low_whoosh_impact_01..05` | Rank 6. Longer and lower than horde deaths. |
| Skills: Iron | `Guns_Weapons\Knife_Sword_Pick`, `Metal`, `Whooshes` | `sword_hit_impact_ringing_01`, `metal_med_impact_*`, `whoosh_low_deep_01..09` | Steel and weight. |
| Skills: Frost | `Magic_Spells` (ice), `Snow_Ice` | `ice_spell_forming_shards_*` (cast), `ice_spell_impact_shatter_*` (hit), `ice_spell_freeze_ground_*` (area), `ice_cracking_melting_*` | Best-covered Domain in the pack. |
| Skills: Hex | `Magic_Spells` (dark, fear), `Voice\Ghost` | `fear_confuse_horror_spell_*`, `dark_magic_conjure_blast_1..4`, `dark_wind_growls_*`, `ghost_witch_voice_hiss_*` (very quiet layer) | Not `twinkle_glitter_dark_spell` unless it sounds dark. |
| Skills: Blood | `Punches`, `Magic_Spells` | `punch_grit_wet_impact_*`, `dark_wind_suck_conjure_01` (life steal), `water_spell_impact_hit_*` pitched down | Wet and close, never gory-comic. |
| Skills: Bone | `Guns_Weapons\Bow_Arrow`, `Whooshes`, `Foley` | `bow_crossbow_arrow_shoot_type1_*` (projectile), `whoosh_swish_small_harsh_01..05`, `bone_break_neck_snap_crack_*` (hit) | |
| Lightning-type skill, if one exists | `Magic_Spells`, `Animals_Nature_Ambiences` | `electric_lightning_blast_*`, `thunder_lightning_strike_rumble_*` | Use the thunder, not the sci-fi-sounding `electric_sparks_*` loops. |
| Sigil cast (each Lord's Sigil) | `Magic_Spells`, `Cinematic Sounds` | Charge: `casting_charge_whoosh_buildup1..7`. Release: `dark_magic_conjure_blast_*`, `energy_blast_large_*`, `cinematic_deep_boom_impact_01` | Same charge for every Sigil, a release in the Sigil's Domain colour of sound (ice shatter for Frost, and so on). |
| Hero footsteps | `Footsteps`, `Foley` | `footstep_dirt_walk_run_*`, `footstep_grass_run_*`; `footstep_mud_run_*` (Blackfen); `footstep_gravel_run_*` (abbey paths, Cinder ash); layer `foley_soldier_gear_equipment_rattle_movement_light_*` | Not concrete, metal, snow or sand. One surface per battlefield is enough this round. |
| Small pickups (XP, coins) | `Collectibles_Items_Powerup` | `coin_ring_gemstone_item_*`, `collect_coin_*` (only if dry), `item_pickup_swipe` | Rank 11. If every candidate sounds arcade, use `metal_tiny_hit_impact` / `metal_small_movement_*` instead. |
| Loot and gear drop / pickup | `Collectibles_Items_Powerup`, `Foley`, `Metal` | `coin_bag_ring_gemstone_item_*` (15 files), `foley_soldier_gear_equipment_movement_grab_item_*`, `metal_object_small_move_impact_*` | A bag and a buckle, not a fanfare. Chest: `small_box_open_*`, `door_lock_open_*` (`Doors`). |
| Level-up | `Miscellaneous\Bell`, `Magic_Spells` | `bell_med_ringing_01..03` + `spell_harness_magic_*` or `light_in_dark_spell_*` | One clear bell, lower than the story bell. |
| Card pick | `Magic_Spells`, `User_Interface_Menu` | Cards appear: `magic_spell_book_page_flips_*`. Pick: `magic_spell_book_page_turn_*` + `ui_stamp_*` | |
| Menu click | `User_Interface_Menu` | `ui_button_simple_click_*`, `ui_button_socket_movement_*`, `ui_menu_button_confirm_*` (only wooden/soft ones) | No `ui_menu_button_beep_*`. |
| Menu hover | `User_Interface_Menu` | `ui_menu_button_scroll_*` (pick the softest two) | Very quiet. |
| The bell | `Miscellaneous\Bell` | `bell_large_ringing_01` | The only large bell in the pack. Pitch it down a few semitones for the Regent; never use it for anything else except victory. |
| Regent's sweep | `Whooshes`, `Guns_Weapons\Knife_Sword_Pick` | Tell: `whoosh_slow_deep_*`. Swing: `whoosh_object_pass_large_to_left_01` / `to_right_01`. Hit: `sword_hit_impact_heavy_*` | The tell sound starts with the tell on screen; it is the warning. |
| Regent's lunge | `Cinematic Sounds`, `Impacts_Smashable` | `cinematic_deep_bass_pass_whoosh_01..06` then `rock_impact_heavy_slam_01..04` | |
| Regent's rune ring | `Magic_Spells`, `Impacts_Smashable` | Charge: `casting_charge_matter_grow_*`. While live: `metallic_glimmer_drone_*` loop. Burst: `dark_magic_conjure_blast_*` + `rock_earthquake_impact_01..02` | Stop the loop the instant the ring ends. |
| A banner falls (a standard is cut down in the battle) | `Miscellaneous\Wood`, `Miscellaneous\Object Deep Thud`, `Foley` | `wood_tree_branch_break_*`, `impact_deep_thud_bounce_*`, `foley_cloth_light_fast_movement_*` | Wood crack, cloth, thud. |
| Banner on screen: captain | `Cinematic Sounds` | `cinematic_deep_low_whoosh_impact_01..05` | All on-screen banners share one family so the player learns "a banner = something arrived". |
| Banner on screen: Warden | `Cinematic Sounds`, `Voice\Monster` | `cinematic_deep_boom_impact_01` + `voice_monster_roar_growl_groan_distant_01..03` | Heavier than the captain's. |
| Banner on screen: shrine | `Magic_Spells` | `light_in_dark_spell_*`, `healing_magic_spell_*` (if not sweet), `witch_dr_shrine_bells_*` (quiet) | The one warm sound in a battle. |
| Banner on screen: altar | `Magic_Spells` | `fear_confuse_horror_scare_*`, `dark_wind_growls_*` | The shrine's dark twin. |
| Banner on screen: Reliquary | `Doors`, `Magic_Spells` | `rock_door_slide_block_move_drag_*`, `door_old_wooden_close_thud_*` + `metallic_glimmer_drone_*` (short) | Stone and old iron. |
| The Lord's entrance | `Cinematic Sounds`, `Magic_Spells` | `cinematic_buildup_reverse_whoosh_01..02` → `cinematic_deep_boom_impact_01`; tail `dark_portal_wind_effect_*` | Half a second of near-silence before the boom. Music and ambience duck. |
| Victory | `Miscellaneous\Bell`, `Cinematic Sounds` | `bell_large_ringing_01` (natural pitch) + `cinematic_deep_bass_rumble_*` fading out | Relief, not a party. Music sting only if the owner picks one (below). |
| Defeat | `Collectibles_Items_Powerup`, `Cinematic Sounds` | `game_over_dark_bell_chime` (if it is not arcade), `cinematic_deep_bass_rumble_01..02`, `cinematic_LowDrone1` | |
| Ambience: Cold Harrow (graveyard wind) | `Animals_Nature_Ambiences` | Bed: `wind_cold_howling_haunted_*`. Sparse: `bird_crow_call_squawk_distant_*`, `door_creak_long_*` far away | |
| Ambience: Gallows Heath (moor wind) | `Animals_Nature_Ambiences`, `Metal` | Bed: `wind_general_gusty_low_*`. Sparse: `bird_crows_many_call_squawk_distant_*`, `metal_low_creak_squeak_*` (gibbet chains) | Wider and emptier than Cold Harrow. |
| Ambience: Vesper Abbey (dusk) | `Animals_Nature_Ambiences`, `Miscellaneous\Bell` | Bed: `wind_general_soft_low_*` + `crickets_chirping_night_ambience_loop_*`. Sparse: `bell_small_muted_01..03` far off, `bird_pigeon_call_*` | The quiet one. |
| Ambience: Blackfen / marsh | `Animals_Nature_Ambiences`, `Water` | Bed: `swamp_night_frogs_crickets_insects_*`. Sparse: `water_drops_drips_multiple_*`, `water_splash_small_item_*`, `fly_buzz_flying_*` | Not the daytime swamp files (birdsong). |
| Ambience: Cinder fields (fire) | `Explosion_Fire_Gas`, `Animals_Nature_Ambiences`, `Magic_Spells` | Bed: `fire_burning_flames_crackle_loop_01..03` + `wind_general_gusty_low_*`. Sparse: `fire_large_flames_magic_*`, `explosion_deep_low_1` very far and quiet | No `gas_*` or `lighter_*` files (modern). |
| Ambience: conquest map | `Animals_Nature_Ambiences`, `Cinematic Sounds`, `Magic_Spells` | `wind_general_soft_low_*` + `cinematic_LowDrone1`; maybe `strange_ghostly_ambience_loop_*` | Calm; the player thinks here. |

**Build ambience in two layers** (a land bed plus a weather/sparse layer). Step 6 adds Storm and Eclipse tiers; with layers,
Storm is `rain_heavy_*` and `thunder_lightning_strike_rumble_*` added on top, with no rework (see `r34_tier_design.md`).

**Thin spots in the pack** (tell the lead, do not fill from elsewhere): one large bell, one sword-on-body file, four
bone-break files, no dedicated skeleton or demon voices, no church/choir or drum loops.

## Music: the owner must listen and decide

Nothing below was heard. The marks are from the file name and length only. Lengths are worked out from file size
(16-bit 44.1 kHz stereo assumed), so they are approximate. **Do not put any track in the game until the owner has
listened and said yes.** Most tracks are short for a 6-minute battle; a looping track will be heard several times a
battle. If nothing fits, ship this round with ambience and the low drone only: no music is better than wrong music.

| Track (`zzzBonus_Music_16bit44kOnlyzzz`) | Length (about) | By name only |
|---|---|---|
| `music_8bit_jammer` | 1:56 | No (retro) |
| `music_bytes_the_retro_adventure` | 3:15 | No (retro) |
| `music_calm_green_lake_serenade` | 1:32 | Unlikely (probably too pleasant) |
| `music_calm_tree_of_life` | 2:24 | Maybe: conquest map, if it is sombre |
| `music_candyland` | 0:56 | No |
| `music_cinematic_darkness_falls` | 0:48 | **Maybe: Lord duel or defeat** |
| `music_cinematic_reveal` | 0:15 | **Maybe: victory sting or the tier reveal** |
| `music_comedy_quirky_fun_knockout` | 1:13 | No |
| `music_epic_fallen_empire` | 1:39 | **Maybe: main menu or conquest map** |
| `music_epic_heroes_story` | 3:08 | Maybe: battle, if it is not too bright and heroic |
| `music_epic_orchestral_bg_underscore` | 2:01 | **Maybe: battle bed (an "underscore" should sit under sound effects)** |
| `music_fun_crazy_circus` | 0:53 | No |
| `music_fun_funky_gnome` | 0:39 | No |
| `music_fun_funky_mushroom` | 0:18 | No |
| `music_fun_funky_toadstool` | 0:19 | No |
| `music_fun_funky_whistle_groove_loop` | 0:41 | No |
| `music_happy_bounce` | 0:31 | No |
| `music_happy_high_pop_advertising_jingle` | 1:35 | No |
| `music_harp_peaceful_loop` | 0:21 | Unlikely (too short, probably too sweet) |
| `music_journey_to_the_battlefield` | 1:29 | **Maybe: start of a battle or the march between provinces** |
| `music_kids_picnic_fun_loop` | 0:31 | No |
| `music_kids_play_loop_01` | 0:21 | No |
| `music_kids_play_loop_02` | 0:11 | No |
| `music_kids_play_loop_03` | 0:11 | No |
| `music_magical_story_intro` | 0:27 | Unlikely (probably fairy-tale) |
| `music_misty_woods_calling` | 2:19 | **Maybe: conquest map or Vesper Abbey** |
| `music_modern_war` | 1:08 | Unlikely (the name says modern) |
| `music_mountainous_journey` | 2:16 | Maybe: conquest map, if it is not cheerful |
| `music_oriental_sunrise` | 2:31 | No (wrong setting) |
| `music_sting_short_groovy_flute_01` | 0:06 | No |
| `music_sting_short_groovy_flute_02` | 0:03 | No |
| `music_sting_short_groovy_flute_03` | 0:03 | No |

Six worth the owner's first listen: `cinematic_darkness_falls`, `cinematic_reveal`, `epic_fallen_empire`,
`epic_orchestral_bg_underscore`, `journey_to_the_battlefield`, `misty_woods_calling`. Four more only if those fail:
`epic_heroes_story`, `calm_tree_of_life`, `mountainous_journey`, `modern_war`.

For Codex: build the Music group and a slot per screen (menu, conquest map, battle, Lord duel, victory, defeat) that can
stay empty. Do not copy any music file into the project until the owner has chosen.
