# Gravemarch round 34 sound

The reviewed bank contains **68 cues, 118 WAVs and five mixer groups**. The Regent’s rune charge and sustained drone now share one cue. All 138 clip references still resolve. Every project WAV matches its recorded Gamemaster source by SHA-256. [Clip manifest](audio_clips_r34.md)

## Review after the double run

| Event | What the review found and fixed |
|---|---|
| Lord and Warden | Matching the word “Warden” in banner titles gave Hrimgar the Pale Warden and Hadrin the Iron Warden a second entrance cue. “THE WARDEN FALLS” could also play the Warden arrival cue over the ranked death. Only “THE WARDEN RISES” plays the arrival cue. A Lord entrance requires a successful spawn. |
| Reliquary and ground notices | “THE RELIQUARY OPENS” could replay the guard announcement over the positional chest sound. The guard title now has an exact match. Ground notices previously sounded on receipt, even when a later line replaced them before display. Each presenter now sounds the notice it displays. The visible failed-shrine line uses the shrine cue, as does the legacy shrine-fade title. |
| Banner-bearer | A bearer inherited the Captain death sound. The Regent encounter also sounded a falling standard when it advanced over a dead or missing bearer. The kill handler now selects only `standard.falls` for an actual bearer death. Progressing past an absent bearer is silent. |
| Regent attacks and elite warnings | The rune tell requested separate charge and hum IDs. `regent.runes` now starts both recordings with one request and one play count. The drone occupies a second, looping voice until the strike, interruption or battle exit. The strike owns `regent.burst`. Regent and ranked attack warnings now require the attack to enter its tell state. |
| Grave Circle and Sigils | Grave Circle activation or a level change could overlap its mastery pulse in the same tick. The pulse owns that tick’s sound. A carried Sigil value outside the four named branches resolves to Bone Storm in gameplay and previously constructed a missing cue ID. Each release now plays the sound for the branch that actually resolves. |
| Cards, ambience and optional music | Leaving a battle card screen for the map could sound like a selection. Only a return to the screen that offered the cards plays the pick. Repeated flow notifications leave the current bed playing. Optional music checks for an assigned track, and entering another screen using the same active track preserves its playback position. |
| Battle results | The result handler played a pending crowd death and immediately stopped it, adding a play to the report. Victory or defeat now discards the pending batch. A repeated result notification after the log closes produces no second sting. |

The remaining paired sounds have separate triggers. A sword can miss after its whoosh, XP can be earned independently of a death sound, and a chest opens before a gear grant. A UI card uses its pick sound and the salvage hold sounds only at completion. The prefab has 104 buttons and six toggles, with no nested selectable targets. All three card buttons exclude the generic click. The one hold-to-salvage control has no selectable child.

The bank, mixer, clip sidecars and manifest agree. The scan found zero unreferenced WAVs, duplicate source paths, identical payloads or orphan metadata. It retained every clip. The manifest’s drone row now points to `regent.runes`.

## What plays

| Trigger | Playback |
|---|---|
| Hero weapon and movement | Light or heavy swing at wind-up. A connected swing produces one bone, flesh or heavy impact, with a 1.5 dB lift for multiple targets. Positive incoming damage triggers hurt with a 0.4 s cue cooldown. Footsteps follow 1.65 m of on-foot travel. |
| Horde | Nearby ordinary deaths use bone breaks or demon vocals. Ranked foes have separate tell and death sounds. |
| Skills and Sigils | Cleave and Bulwark use steel, Rime Lance and Hoarfrost Field use ice, Witchmark and Grave Circle use dark wind, Red Harvest and Crimson Aegis use body and suction sounds, and Grave Spikes and Marrow Shards use cracks and projectile snaps. The five Sigils share a charge and have distinct releases. A roll that resolves a pending Sigil uses the same release path. |
| Rewards and UI | Positive kill XP and a Grave-iron payout sound a pickup. Gear grants, chests, level offers and card picks each have a cue. Pickup pitch rises during a streak and resets after one second. Menus have hover and click. Captain, Warden, shrine, altar and Reliquary notices sound when presented. |
| Bosses and outcomes | The bell marks a successful bearer spawn. The standard falls on its death. The Regent’s sweep, lunge and rune ring have distinct tells and strikes. A short hush introduces the Lord. A bell closes a victory and a low rumble marks defeat. |

### Ambience and footing

The loaded battlefield scene selects the bed, accents and footstep surface. This also covers provinces that share a scene.

| Scene | Bed and accents | Footsteps |
|---|---|---|
| Cold Harrow | Graveyard wind and a distant crow | Dirt |
| Gallows Heath | Moor gusts and a gibbet creak | Grass |
| Vesper Abbey | Soft wind, dusk insects and a muted bell | Gravel |
| Blackfen | Night marsh, frogs and scattered drips | Mud |
| Cinderwick | Fire and wind | Gravel |
| Rimewatch | Two layers of cold wind and creaking iron | Gravel |
| Pale Keep | Gusts, low drone and a distant bell | Gravel |
| Keep Terrace | Soft wind and creaking iron | Gravel |
| Conquest map | Soft wind and a low drone | — |

The six optional music slots cover menu, conquest, battle, Lord duel, victory and defeat. All are empty pending the owner’s track selections. [Fable’s sound direction](briefs/r34_sound_direction.md)

## Mix and settings

The persistent pool has 24 sources against the project’s 32 real voices. Positional cues use horizontal distance from the hero and pan against the camera’s right axis. Camera height does not attenuate sounds. Each cue defines its own voice cap, retrigger interval, take gain and pitch variation. Multi-take cues avoid repeating the previous take. Audio randomness is independent of gameplay randomness.

Ordinary deaths within 23 m are grouped over 0.2 s. The nearest body sets the type and position, and ten or more deaths select a crowd take. Shared caps allow four horde-death voices, four hero-impact voices, three ranked-enemy voices and six skill voices, with at most two per skill. Hero impacts, hurt and boss cues have priority over the crowd. While a story cue plays, crowd, ambience and music drop to 66% gain and footsteps fall silent.

The mixer exposes `MasterVolume`, `MusicVolume`, `SFXVolume`, `UIVolume` and `AmbienceVolume`. The existing master slider and `GMAudio` share `gm.volume`. Child settings use `gm.audio.Music`, `gm.audio.SFX`, `gm.audio.UI` and `gm.audio.Ambience`. `GMAudio.GetVolume` and `GMAudio.SetVolume` take a `SoundBus` and use linear values from zero to one. The master slider remains the only audio menu control.

## Verification and playback test

The lead’s Unity audit **before this review** reported 69 cues, 118 imported WAVs and five groups, with zero `error CS` or exception matches. After the edits, an in-memory Roslyn check against the project’s cached compiler inputs reported zero errors across 184 runtime and 97 editor sources. A separate C# harness exercised 53 event-routing cases using the production method bodies and recording substitutes for playback and scene operations. The revised Unity import, audible mix and measured 300-enemy run remain for the lead. [Lead’s Unity log](shots/round34/sound/unity_audit_lead.log) · [Post-review checks](shots/round34/sound/static_audit.log)

1. From the project root, the lead can rerun the editor audit through the wrapper. The expected success line is `GMAudio check OK | 68 cues | 118 imported WAVs | 5 mixer groups`. Check the same log for compiler errors and exceptions.

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File E:\Projects\Gravemarch\Tools\RunUnity.ps1 -Method Gravemarch.Core.Editor.GMAudioAudit.Check -Log docs\shots\round34\sound\unity_audit_review.log
   ```

2. In the round-34 sound proof player, use the project root as the working directory and supply the following arguments. The save path isolates the test. The `-sounddebug` overlay shows current and peak voices against the 24-source pool.

   ```text
   -autotest docs/shots/round34/sound/crowd -savedir docs/shots/round34/sound/testsave -crowd 300 -seed 1 -battles 1 -autotestProvince cold_harrow -lordsigil -sounddebug
   ```

3. Check the gameplay log for the actual enemy peak. In `docs/shots/round34/sound/crowd/sound/battle_*.log`, check the outcome, total peak, folded deaths, and each cue’s plays, peak voices and refused requests. A layered cue counts as one play and can reach two voices. With only `-savedir <folder>`, sound logs go in `<folder>/sound`. Normal Windows play uses `%LOCALAPPDATA%/Gravemarch/SoundLogs`.
4. Listen for hero hits during a crowd burst. In Pale Keep, trace one bell per spawned bearer, one falling standard per defeated bearer, and a rune drone that stops both on strike and on interruption. Check one named Warden Lord, a Reliquary opening, a card pick, an exit from an unpicked battle offer, victory and defeat. Verify slider persistence on relaunch using the isolated test save.

## Files changed in this review

| Directory | Files edited |
|---|---|
| `Assets/Gravemarch/Audio/` | `GMAudio.cs`, `GMAudio.Events.cs`, `GMSoundBank.cs`, `Resources/GMSoundBank.asset`, `Editor/GMAudioAudit.cs` |
| `Assets/Gravemarch/Core/Scripts/` | `Abilities.cs`, `Battle.cs`, `BattleRegent.cs`, `Hero.cs`, `Horde.cs` |
| `Assets/Gravemarch/UI/Scripts/` | `GMGrounds.cs` |
| `docs/` | `audio_clips_r34.md`, `sound_state_r34.md`, `shots/round34/sound/static_audit.log` |

Additional files inspected include the mixer, importer, `GMAudioButton.cs`, `Reaping.cs`, `Skills.cs`, `GMBannerView.cs`, `GMHoldButton.cs`, `GMOptionsScreen.cs`, `GMUIRoot.cs` and the UI prefab. This review made no clip, mixer, ProjectSettings, contract or brief edits.
