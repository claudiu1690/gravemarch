# Step 8A fix 1 · Core A

## Rime Wake

Rime Wake now places five dark-backed frost marks along the 200° sweep. Each mark is 2 m across the damage strip. Its long axis follows the tangent and grows with the sweep radius so the soft ends overlap. The marks stay at their full footprint for the three-second damage window and fade at the end. The wake still tests its original annular arc and applies damage and Chill every 0.5 s.

I chose the owned Sigil **`zone_frost_end`**. Its prefab and `GMFxBuild.ZoneSet` use three ground decals, a dark disc, a ring and an inner sign. The wake takes the disc and ring from a pooled copy, gives both the ring's fade, and replaces their short closing animation with the wake lifetime. Two shared material copies use the existing depth-tested floor sheet, with the ring at 48% opacity above a 78% dark backing. The pool seats each sheet on the sampled floor plane so opaque characters occlude the mark.

| Other frost source | What ruled it out for the strip |
|---|---|
| `zone_frost` | The current library binds the four-layer Sigil field. Its widest ring is authored at 10 m. Nine instances at 0.48 scale put overlapping 4.8 m rings along the arc. |
| `zone_frost_tick` | Both particles stay on the ground. The pulse and runes last 0.50 and 0.45 s and have no dark disc. |
| `nova_frost` | A 10 m ground pulse accompanies camera-facing stamps and ten moving spokes. |
| `frost_hit`, `burst_frost` | Both have camera-facing impacts and moving spokes. The burst also has a ground pulse. |

## Other technique effects

- **Rime Sweep, Marking Thrust and Rending Flurry** used to add a flash or spray for every struck foe. Each now draws up to three per blow, or per cut for Flurry. The Knight's requested scales of 0.65 for Frost and Hex hits and 0.60 for the blood spray reach the Sigil instances. The combat loops still process every eligible foe.
- **Shatterblow** used to play a second `burst_frost` at every shatter. In the 8A library, `t_shatter_ice` already resolves to a copy of that burst. The first frozen target now gets one shatter effect at 0.80 scale. Each further frozen target gets one 0.45-scale burst. Every shattered target still deals its area damage.
- **Rime Stomp** caps its additional frost hits at three and plays the separate dust wave only when the ring lacks its own dust. Stomp, Dooming Blow and War Cry are parked in the 8A skill list. Their effect paths were reviewed in source.
- **Grave Quake** places six solid bone tufts around the perimeter, as specified. At 0.60 scale the main 1.8 m tusk is about 1.1 m tall. The aftershock plays one crack. **Bonebreaker** has at most three push effects and one small Scatter mark per successful throw. **Headsman's Leap** has one departure trail in `HeroTechniques.cs` and one burst and crack on landing. **Dooming Blow** hits one target with one small spread effect per triggered mark. **War Cry** plays one ring. Red Harvest runs through its existing kill trigger.

## What the old shots establish

The large translucent blue shapes are already visible in the ordinary 46-second shot. The player log records that shot on line 363, then the run's **first** Rime Sweep contact at 46.4949 s on lines 364–365. The dead-left counter also changes from 286 to 283 between the images. This establishes a second source of screen obstruction. The screenshots alone do not identify its renderer. [Before contact](step8_proof/8a/20261129_080251/knight_sword_rimesweep/bot/04_battle_046s.png) · [At contact](step8_proof/8a/20261129_080251/knight_sword_rimesweep/bot/rimesweep.png) · [Player log](step8_proof/8a/20261129_080251/knight_sword_rimesweep/player.log)

The new Rime proof logs the live mark count, width and names of visible transparent or alpha-tested mesh bounds on the camera-to-Knight sightline at the second exposure. This gives Opus a way to identify foreground candidates if the obstruction recurs in the player.

## Proof capture

The bot reads the banner's real visibility from `GMBannerView.group`. It checks the battle state and banner at contact and through both exposures. If the banner reference is unavailable, it waits until 12 battle seconds. It reads the rendered frames at +0.15 and +0.35 gameplay seconds from the same contact, then encodes the two PNGs. A banner, pause, picker or battle exit during the interval discards the incomplete pair.

The first complete contact with at least three foes wins. Until then, the bot holds the highest-count one- or two-foe pair in memory and writes it on normal player exit if needed. Each technique with an eligible contact produces one `<id>.png` and one `<id>_b.png`. Leap retains its separate departure shot. In the old Shatterblow run, the first contact hit two foes at 7.9962 s with the banner visible. A later contact hit three at 88.0861 s. [Original Shatterblow shot](step8_proof/8a/20261129_080251/knight_sword_shatterblow/bot/shatterblow.png)

## Validation

Roslyn compiled the player scripts, editor-mode game scripts and editor scripts using the project's cached Unity 6000.6.5f1 response files. All three compilations exited with zero errors. The current library GUID and source decal meshes were checked, and the PowerShell receipt check accepted an on-time frame and rejected a late one. Player rendering and the new PNG pairs await Opus. [Build, run and visual checks](step8_8a_fix1_commands.md)
