# Step 8 Look lane notes

## Opus update (2026-11-28, after the lead's Gate 0 picks)

- Merged round37 `b07f0da`: Onslaught is gone. Dropped its FX key (`t_rush_dash` row and prefab), its two sound
  recordings (`onslaught`, `onslaught.end`, eight WAVs deleted), its icon key (`skill.onslaught`) and its proof rows.
- The lead's picks are now the rows' `approved` values in `GMStep8Fx.Rows` (so a clean copy reproduces them) and
  in the local `docs/step8_proof/gate0/look/picks.tsv`: `t_rime_arc` primary (Slash Blue), `t_mark_prick` prick2,
  `t_doom_hit` primary (Prick 2 with the Sigil mace blow), `ray_blood` primary (Beam Blue in wine), `t_cry_ring`
  sigil, `tide_pull` sigil; fallbacks for `t_shatter_ice` (burst_frost), `t_quake_ring` (mace_ring), `glyph_set`
  (zone_hex), `t_cry_aura` (left out: empty), `tide_push` (the Harvest ring), `t_leap_slash` (empty, see below).
- New pick `sigil` for `t_cry_ring` and `tide_pull`: a copy of `FX_Sigil_nova_frost` in Blood ink (`BloodDeep`),
  sized to the ring (War Cry 2 m, Undertow 4.5 m), over the Sigil dark ground disc 1.15x the ring, held at
  near-black wine in its own material (`Blood_winering_dark_0.mat`). Re-rendered (warcry, redtide sheets): the ring's
  95th-percentile pixel is (133, 3, 6), i.e. the `BloodDeep` reference, never brighter, never magenta; the captain
  stays the brighter red.
- Headsman's Leap landing: the Knight lane calls `Fx("t_leap_slash","k_slash_fin")` and then `burst_hex` and
  `crack` itself, so `t_leap_slash` now has no fallback key: its fallback (the pick) is an empty prefab and the
  landing plays only burst_hex + crack, with no slash.
- Gate 0 partial re-render: set `GM_GATE0_SKILLS=warcry,redtide` before `GMStep8Look.RenderGate0`.
- Sound: 23 recordings, 92 layers, 3 aliases; the bank adds 26 cues (132 in all) and 92 WAVs (310). `Bind` now
  logs `[LookMix]` rows (loudest 50 ms of each take + take gain + bus fader) and a verdict line with
  `boltQuietest` and `enemiesUnderHero`.
- Runner: new phase `Ui` (cards, belt, Build Sheet, tooltip shots at 1920x1080 and 1280x720 with their round 39
  pairs) that needs only the seam.

The Look generator, the card, belt and Build Sheet changes, 92 local audio layers (100 before Onslaught was cut) and the proof runners are ready on the `round37` seam at `e06ff7e`. Gate 0 visual review, listening approval and the integrated player measurements await Opus. The bolt is still at the owner's starting teal. There is no recorded shade adjustment.

## Effects and Gate 0

`GMStep8Fx.Rows` holds the source, optional companion, use scale, Domain ink, fallback and approved selection for each new key. The editor generates independent prefab and material assets under `Assets/Gravemarch/FX/Step8/`. It registers the selected prefab in the same `Library.Named` list that serves the existing Sigil and `k_*` keys. It rebinds after Core generation in the runbook and before player dependency collection. A new editor play session also binds the generated content.

| Skill | New keys | Candidate or source |
|---|---|---|
| Rime Sweep | `t_rime_arc` | Slash Blue, with the finishing slash as fallback |
| Shatterblow | `t_shatter_chop`, `t_shatter_ice` | Sigil axe chop, owned ice shard explosion and frozen snap |
| Marking Thrust | `t_mark_prick` | Hovl Prick 1 through 5 against the Sigil sword thrust |
| Headsman's Leap | `t_leap_dash`, `t_leap_slash` | Violet Sigil dash, Slash Magic against the finishing slash |
| Bonebreaker | `t_bone_kick` | Sigil mace impact and ivory bone chips |
| Grave Quake | `t_quake_ring` | Ground Crack Blast with Sigil mace shock against the mace ring |
| Rime Stomp | `t_stomp_ring` | Frost nova and ground dust |
| Dooming Blow | `t_doom_hit` | Small Prick 2 with the Sigil mace impact |
| War Cry | `t_cry_ring`, `t_cry_aura` | Brief Energy Push, optional low Evil Aura. The aura fallback has no visible component. |
| Staff Bolt | `bolt_cast`, `bolt`, `bolt_hit`, `bolt_burst` | Sigil cast triangle, missile runes, curse eye and burst pulse, each with a near-black core |
| Withering Glyph | `glyph_set`, `glyph_go` | Ritual Circle or Runes over a dark ground disc, then Purple Area with a Sigil burst |
| Blood Ray | `ray_blood` | The beam mesh from Beam Blue or PowerBeam, fitted to 10 m by 1 m, or a held row of wine slashes |
| Red Tide | `tide_push`, `tide_pull` | Wine Energy Push and Energy Pull. The existing `burst_blood` accepts the Tide's scale of 3. |

The glyph is sized to 2.2 m across. The 12 gated keys default to their fallbacks. A local tab-separated decision file selects a candidate without editing prefabs. After the lead returns the sheets, promote accepted choices into the corresponding row's `approved` field so clean copies reproduce the decision. The file is optional at build time. Red Harvest retains the Knight's spin.

Frost uses ice blue, Hex uses blue-leaning violet and Bone uses ivory with a grave-green edge. The Blood copies use the `BloodDeep` sRGB reference of (0.52, 0.015, 0.03). Their pack surfaces use alpha blending. Sigil copies retain their erosion data and use the shader's opaque blend setting. The originals of `hit_axe_blood` and `bleed_drip` already use alpha-blended dark splat and drop materials. The generated wine replacements cover `k_slash_blood`, `blood_cast`, `burst_blood`, all three Harvest tiers and all three Blood ward tiers. Some original materials in this group had HDR red values above 1.

The Gate 0 tool uses the Cold Harrow field, production Hold light treatment, battle-camera framing and 80 posed owned bodies. The bolt panels include the staff, Frost, Witchmark, Bone, red captain, magenta enrage, gold ground and the two green reference labels. Gate 0 is an editor contact sheet. The section 7 effect exhibits are separate captures from the player.

## Sound

`Tools/Step8LookAudio.ps1` records the exact take, cut duration, filter and layer assignment for every cue. Bare filenames resolve uniquely within the installed Gamemaster Pro Sound Collection. Entries beginning `project/` reuse the game's existing cuts of that collection. The generated quartet is `r36_<id>_body`, `_impact_a`, `_impact_b`, `_tail` in `Audio/Clips/SpellLayers/`. The 23 recorded IDs include each skill ID and its distinct section 7.2 moments. `glyph.set` aliases the `glyph` recording. `ui.hero.select` and `ui.hero.confirm` reuse the existing UI click used by the menu and map buttons.

| Sound requested | Owned source selected |
|---|---|
| Blade | `Whooshes/whoosh_weapon_knife_swing_01`, `whoosh_swish_med_fast_01` and the existing sword cuts |
| Dull body and helm hits | `kick_hard_impact_01`, `punch_general_body_impact_01`, `punch_head_weapon_bat_impact_01` |
| War Cry | `voice_male_d_battle_shout_01`, from the same Human Male D voice family as the existing hurt take |
| Blood Ray | `water_running_shower_dripping_loop_01`, cut to 1.5 seconds and low-pass filtered, with existing Crimson Aegis layers |
| Flurry | Three closely spaced blade or gravel-step pulses in the body take |
| Red Tide | Wet body splash and the existing Aegis impacts, followed by the short wind pull |

Each new source receives the round 38 Lance bus and priority, two impact variants, a body, a delayed tail and a three-voice cap. The bank calibrates the loudest 50 ms of each take against the existing Lance impact. Bolt cast and burst target 10 dB below Lance, bolt hit 13 dB below, glyph placement 5 dB below and the other new impacts 2 dB below. Layer sources are peak-normalized before this attenuation. Applying the authored impact gains to the local PCM gave a loudest bolt-family impact of -32.38 dBFS and a quietest other new impact of -27.38 dBFS over 50 ms. These are pre-mixer measurements. All generated WAVs (100 then, 92 now) were read back as non-silent 48 kHz stereo PCM. Music, warning and crowd-foley levels use the existing bank. The Hold proof measures actual music source gain, music and master faders, clip name, cue plays and dropped requests. The two menu aliases ordinarily have zero battle requests.

## Cards, belt and Build Sheet

The existing Synty frames, cloth, icon plates and socket components carry the new content. Both attacks use their own names and icons. The seam supplies their plain card lines and the current Fervour subtitle, “Faster attacks”. The major card label distinguishes Capstone and the existing legendary frame serves the major cards. The Build Sheet takes its title from the active hero. Its first tile lists the attack's taken tracks and counts, Mastery, Capstone and Evolution. Six skill sockets sit below it. The proof includes Fervour, the extra attack card, both hero sheets, the Knight's second belt and checks for overflowing text at both sizes.

### Icon registrations

All paths below are relative to `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/`. Icons are direct references to the original sprites in `GMCoreLibrary`.

| Key | Sprite |
|---|---|
| `skill.bolt` | `Icons_Stats/ICON_DarkFantasy_Stat_Magic_03_Stroke.png` |
| `skill.rimesweep` | `Icons_Inventory/ICON_DarkFantasy_Inventory_Swords_01_Stroke.png` |
| `skill.shatterblow` | `Icons_Status/ICON_DarkFantasy_Status_DefenseBroken_01_Stroke.png` |
| `skill.markingthrust` | `Icons_Status/ICON_DarkFantasy_Status_Targeted_01_Stroke.png` |
| `skill.headsmansleap` | `Icons_Status/ICON_DarkFantasy_Status_Critical_01_Stroke.png` |
| `skill.rendingflurry` | `Icons_Status/ICON_DarkFantasy_Status_Wounded_01_Stroke.png` |
| `skill.bonebreaker` | `Icons_Inventory/ICON_DarkFantasy_Inventory_Boots_01_Stroke.png` |
| `skill.gravequake` | `Icons_Elements/ICON_DarkFantasy_Element_Earth_01_Stroke.png` |
| `skill.rimestomp` | `Icons_Status/ICON_DarkFantasy_Status_Down_01_Stroke.png` |
| `skill.doomingblow` | `Icons_Status/ICON_DarkFantasy_Status_Cursed_02_Stroke.png` |
| `skill.warcry` | `Icons_Status/ICON_DarkFantasy_Status_FortifiedAttack_01_Stroke.png` |
| `skill.glyph` | `Icons_Stats/ICON_DarkFantasy_Stat_Magic_04_Stroke.png` |
| `skill.bloodray` | `Icons_Status/ICON_DarkFantasy_Status_Thirst_01_Stroke.png` |
| `skill.redtide` | `Icons_Status/ICON_DarkFantasy_Status_Wet_01_Stroke.png` |

## Integration handoff

- **Knight lane.** The brief recolours the existing `dash` key for the leap. Use `"t_leap_dash"` in place of `"dash"` for Headsman's Leap (`HeroTechniques.cs` line 53 in the Knight copy), with `"dash"` as its pre-integration fallback. Preserve the existing position, direction, scale, lifetime and follow arguments. The generated ink is authored on the prefab, so leave the optional `tint` at its default. The shared dash continues to serve the ordinary dodge.
- **Audio audit owner.** The pre-existing audit enforces the round 39 totals after validating every clip, cue and mixer group. In `Assets/Gravemarch/Audio/Editor/GMAudioAudit.cs` line 92 replace the count assertion with the line below for the integrated Step 8 bank. This file was outside the named Look ownership. Run the full audit after generating the new bank.

```csharp
Require(ids.Count == 132 && clips.Count == 310 && groups.Count == 5, "Expected 132 cues, 310 WAVs and 5 mixer groups for step 8");
```

## Validation status

Roslyn compiled the runtime, editor and standalone Windows proof code against the cached Unity 6000.6.5f1 references. All 75 effect exhibit keys resolved in the existing library or the new registration table. All 15 listed sprite files exist. The three PowerShell scripts parsed, and a synthetic two-Hold fixture exercised the sound report's 56 cue rows, request totals, bolt shares and music comparison.

The player exhibits use a staged loadout and keep the hero alive. The storm samples live pooled flights, and Hold sound counts come from gameplay requests. The actual render, player text-fit checks, maximum pool count, frame timings, Hold cue coverage, sound mix and battle-four recordings require Opus's runs. The stock round 39 bot supplies the paired card, HUD and pause images. Its pause capture has the tooltip closed. A second pair, `compare_neutral_tip.png`, shows the same open Bulwark tooltip and socket with the former Domain colours and the current neutral colours. Both frames of this colour comparison are from the Step 8 player. The test fixtures and managed compilation outputs live under the ignored `Builds/Step8LookCompile/` directory. Generated packs, media and player outputs stay outside the public commit.
