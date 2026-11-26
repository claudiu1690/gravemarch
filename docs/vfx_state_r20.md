# VFX state, round 20 (FX lane): weapon types

Brief: `docs/briefs/r19_weapon_types.md` sections 1, 4, 5. Survey: `docs/weapon_anim_survey.md`. Core's side:
`docs/core_state_r20.md` (section 5, "Effects: names and call points"). Status: effects built and **already subscribed to
Core's hooks** (`WeaponFx.Swing` / `WeaponFx.Hit`), rendered on the hero in the editor. Not seen in a player and not
measured at 110 alive. The owner has not seen the shots.

Run: `Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR20Preview.All` (build the weapon effects, then every take).
`GMFxWeapons.BuildOnly` builds only these prefabs; `GMFxBuild.Build` also builds them.

## How Core gets them: nothing to call (the hook is filled by the FX lane)

`FX/Runtime/GMFxWeaponHook.cs` sets `WeaponFx.Swing` and `WeaponFx.Hit` at start-up (`RuntimeInitializeOnLoadMethod`,
before the first scene). Both return true, so Core's round-19 fallback (`k_slash`, `k_hit`) no longer plays for typed
swings. `-oldweapons` and `-noweaponfx` leave the hooks empty (Core's fallback plays). The mapping:

| SwingCall | Drawn |
|---|---|
| `move` light1 / light2 | the type's arc; light1 sweeps toward the hero's left (cut from the right), light2 toward his right |
| finisher / heavy / cleave | sword thrust when `shape == Line`; axe chop wedge for finisher and heavy; greatsword arc at `arc` (360 for the turn), heavy adds the dust wave; mace: the blow at `ringAt` plus `Ring(ringAt, ring)` |
| mace `cleave` | the quake: `Ring(ringAt or origin, ring or reach)` |
| `reach`, `arc` | the arc's outer radius and its angle, exactly (what is drawn is what hits) |
| `roll` | tilts the arc, clamped to +-30 degrees so it still reads from the high camera |
| `rarity` | -1 (plain start sword) and 1 = Tempered steel; 0 Worn; 2 Lordly; 3 Ancient in the Domain's muted cloth colour |

`HitCall`: one mark per foe, at most 6 per swing (frame-counted; Core sends the nearest first, which I assume).
**Asks for Core:**
1. Add `domain` to `HitCall`: Ancient hit marks are grey until it is there (the swing itself is Domain-coloured).
2. A Bleed tick hook (`GMFxSwing.BleedTick(foeFeet)`, the axe's drip and small dark mark) has no call point yet;
   call it from `Enemy` on each Bleed tick (any source, so Margrave's Gauntlets drips too).
3. Prewarm in `GM.cs` for the worn type: `swing_<type>` 4, `hit_spark` 8, `hit_spark_lordly` 4, `hit_puff` 6, and per type
   `hit_sword_crit` 2 + `swing_sword_thrust` 2; `hit_axe_blood` 6 + `swing_axe_chop` 2 + `bleed_drip` 12;
   `mace_blow` 3 + `mace_ring` 3 + `hit_mace_stagger` 6; `gs_dust_wave` 2 + `hit_gs_push` 8.

Direct API if Core wants it instead of the hook (`Gravemarch.FX.GMFxSwing`):
```csharp
GMFxSwing.Swing(SwingType t, SwingMove m, Finish f, Color domain, Vector3 heroFeet, Vector3 aim, float reach, float arcDeg, int dir = 1, float roll = 0, Vector3? impact = null);
GMFxSwing.Hit(SwingType t, Finish f, Color domain, Vector3 foeFeet, Vector3 fromHero, bool crit = false);
GMFxSwing.Ring(Finish f, Color domain, Vector3 centre, float radius);
GMFxSwing.BleedTick(Vector3 foeFeet);
```

## The effects (one shape per type, never shared; brief section 4)

All shapes live in prefabs under `FX/Sigil/` (Core's library picks them up by key). The arcs are one new shader,
`Gravemarch/FX/Swing` (`FX/Shaders/GMFxSwing.shader`): a band of a flat ring (mesh `M_SwingRing`), the effect's scale =
the reach, `_ArcDeg` = the arc, drawn as a sweep whose head runs from one end of the arc to the other while the tail
fades behind it. Parts named `fin_*` take the finish colours through one property block (no per-swing materials).

| Type | Key | Shape | Time | Height |
|---|---|---|---|---|
| Sword | `swing_sword` | thin crescent (band 14% of the reach) with a crisp rim, no smear | gone at 0.28 s | chest, 1.05 m |
| | `swing_sword_thrust` | a straight streak 3.4 m (scale = reach / 3.4) and a small flash at its tip | 0.3 s | chest |
| | `hit_sword_crit` | a second thin bright line across the foe and four sparks | 0.2 s | foe's chest |
| Axe | `swing_axe` | wide band (half the reach) with a torn, noisy inner edge and a dark smear behind the head | 0.42 s | lower: 0.9 m |
| | `swing_axe_chop` | a vertical wedge falling from overhead to the front, a dark gash on the ground at 1.9 m, dust | 0.36 s / gash 0.8 s | hero's feet |
| | `hit_axe_blood` | a fan of nine dark blood drops along the swing direction, a dark splat on the ground | 1 s | foe's chest |
| | `bleed_drip` | two drops and a small dark mark at the feet (per Bleed tick) | 1.2 s | foe's feet |
| Mace | `mace_blow` | **no arc**: a weight streak, then a blunt round burst, a small crater, dust and chips (polished, below) | 0.35 s (crater 0.8 s) | ground at the impact |
| | `mace_ring` | a shock ring running out to the radius (1.6 m at scale 1), a dark crack, 12 dust puffs, 6 stones | 0.5 s ring, crack 1.5 s | ground |
| | `hit_mace_stagger` | a flat shock ring round the foe's middle, dust | 0.24 s | foe |
| Greatsword | `swing_greatsword` | thick band (half the reach) with a bright rim and a dark after-smear that lingers; 200 / 220 / 360 degrees | 0.62 s | chest |
| | `gs_dust_wave` | low dust along the heavy's 220-degree front | 1.1 s | ground |
| | `hit_gs_push` | dust thrown away from the hero and three streaks (the foe is pushed) | 0.8 s | foe's feet |
| All | `hit_spark` (Tempered, Ancient), `hit_spark_lordly` (+ three embers), `hit_puff` (Worn; Ancient adds it in the Domain colour) | the finish's mark | 0.1 to 0.6 s | foe's chest |

### Rarity: colour, never shape (brief section 5)
`GMFxSwing.Palette`: Worn dull grey (`847F76` body, `B8B1A5` rim) at 65% opacity, a puff on hit; Tempered clean steel
(`98A3AE` / `EEF2F6`), a short white spark; Lordly steel with an ember-gold rim (`F2B24A`), spark and embers; Ancient
the body in the Domain's cloth colour darkened, the rim pale (Frost `8FB8D8`, Blood `8A2228`, Hex violet-black
`4A2A5E` so it never meets the elites' violet, Bone `D8CBA4`, Iron `6F8FB0`, Ash `8A7466`). Gold no longer marks big swings.
Worn was first drawn at the brief's "half as opaque" and vanished on the bright abbey paving; it is 65% now.
Not built: the Ancient trail that follows the blade between swings (it needs a trail on the held weapon, which is Core's
`HeroBody`; the brief's "short trail" is a TrailRenderer the weapon would carry).

### Budget (per swing)
One arc or one ring (one particle, one draw) plus at most 6 hit marks (1 to 3 systems each, 1 to 9 particles); the mace
finisher and heavy add the ring (5 systems, about 20 particles). No lights, no shadows, no collision, shared materials,
pooled. The worst case of the brief (greatsword with Cleave's capstone at 110 alive) is not measured: **Core's autotest**.

## Shots (`docs/shots/round20/vfx/`)

Hero in armour C holding the type's weapon (`sword_B`, `axe_B`, `mace_B`, `sword_D`), 95 skeletons round him in Vesper
Abbey, every effect fired at its clip's hit frame (right hand's peak speed, `timing.txt`) and hit marks on the foes the
swing really reaches (true arc and reach; greatsword foes pushed 1.2 m).
- **Full combo per type** (three combo swings and the heavy, Tempered): `<type>_combo_high/` (war-table camera) and
  `<type>_combo_close/` (close 3/4), stills `still_<n>_<move>_tempered_a.png` (just after the hit) and `_b` (a beat later);
  clips `clip_<type>_combo_high.mp4`, `clip_<type>_combo_close.mp4`. Types: sword, axe, mace, greatsword.
- **Finishes** (Worn, Tempered, Lordly, Ancient on the light swings): `<type>_finish_high|close/`, clips
  `clip_<type>_finish_*.mp4`; `finish_sheet.png` (rows sword, axe, mace, greatsword; columns Worn to Ancient).
- **Proof sheet** (brief section 4): `proof_sheet_types.png` and `proof_sheet_types_bw.png` (sword finisher, axe sweep,
  mace smash ring, greatsword sweep, from the game camera, black and white copy).

**The clips in these takes are this harness's own picks from the survey, not Core's final movesets** (Core's table in
`core_state_r20.md` section 2 differs: e.g. the sword uses Kevin 1H02-04 and the axe Synty HeavyCombo01A/B). The effects
are driven by Core's hit frame in the game, so the pictures show the shapes and timing, not Core's exact motion.
Preview limits: the greatsword is held in the right hand only (Core's `TwoHandGrip` is not in the harness).

## What reads, and what is weakest (from the stills)
- **Mace** is unmistakable from above: the only type with a circle on the ground and no crescent.
- **Greatsword** reads by size and linger: a thick 3.1 m half-ring that stays about 0.6 s, the turn a full ring.
- **Sword** reads as a thin, fast arc that is gone almost at once; the thrust is a straight line.
- **Axe vs sword from the high camera is the closest pair** in black and white: the axe is wider-banded, lower, ragged,
  slower and throws blood, but both are crescents of similar reach (2.4 vs 2.3 m). If the owner cannot tell them apart in
  the proof sheet, the next step is a thicker, shorter axe band (inner edge 0.4) with more dark smear, or a red tint in the
  smear even at Tempered (the brief's "dark red fan").

## Mace polish (owner: "It's perfect", "maybe with extra polishing on the mace")

Sword, axe and greatsword are unchanged. Same keys, same call points: **no new call for Core** (the hook already plays
`mace_blow` on every mace blow, `mace_ring` on the smash, slam and quake, `hit_mace_stagger` per struck foe).
- **Weight before the impact** (`mace_blow`, every blow): a bright drop streak from 2.3 m plus a wide dark smear behind it,
  falling in 0.08 s; the impact lands 0.07 s after Core plays the effect (on the hit frame), so it reads as the weight arriving.
  **For Core's hit-stop:** the visual impact is 0.07 s after the hit frame; start the stronger hit-stop then if it should
  freeze on the ground blow rather than on the swing.
- **Every blow:** a small dark crater (0.9 m, fades by 0.8 s), six dust puffs, three stone chips.
- **Smash, slam, quake** (`mace_ring`, starts with the impact at 0.07 s): a dark crater (1.7 m at radius 1.6, scales with it),
  a ground crack that spreads to the **true radius** in 0.15 s and fades by 1.7 s, a thick dust ring (16 large puffs) that
  rolls out to the radius and settles there, 8 stones and 6 chips thrown, the shock ring and flash as before. The slam's ring
  is the same effect at radius 2.2 (scale 1.375), so it is bigger and heavier by its own numbers.
- **Stagger** (`hit_mace_stagger`): a thick jolt ring snapping out round the foe's middle, a thin one at its knees 0.03 s later,
  dust shaken off its body (four puffs from the torso drifting out and down) and two at its feet.
- **Rarity:** colours only, as before (the shock rings, drop and flash are the `fin_*` parts; crater, crack, dust and stones stay
  earth-coloured at every finish).
- **Budget:** `mace_blow` 7 systems, at most 13 particles; `mace_ring` 7 systems, at most 34 particles (once per 3rd swing or
  heavy); `hit_mace_stagger` 4 systems, 8 particles, at most 6 per swing. Worst swing (slam with 6 staggers): about 95
  particles for under a second. No lights, shadows or collision; shared materials (new: `Mace_Jolt`, `Mace_Weight`,
  `Mace_Crater`). Prewarm unchanged in count (`mace_blow` 3, `mace_ring` 3, `hit_mace_stagger` 6). Not measured at 110 alive.
- **Shots** (`docs/shots/round20/vfx/`): `mace_combo_polish_high/`, `mace_combo_polish_close/` (stills `still_<n>_<move>_tempered_a|b.png`),
  clips `clip_mace_combo_polish_high.mp4`, `clip_mace_combo_polish_close.mp4`; finishes on the smash and slam
  `mace_finish_polish_high|close/`, `clip_mace_finish_polish_*.mp4`, and the finish row `finish_sheet_mace_polish.png`
  (Worn, Tempered, Lordly, Ancient Bone); `mace_before_after_high_polish.png` (top: polish, smash and slam; bottom: before).
  Render: `GMFX_ONLY=polish` with `GMFxR20Preview.All` (the approved takes are not re-rendered).

## Files
- New: `FX/Shaders/GMFxSwing.shader` (`Gravemarch/FX/Swing`), `FX/Runtime/GMFxSwing.cs` (types, finishes, Swing / Hit / Ring /
  BleedTick), `FX/Runtime/GMFxWeaponHook.cs` (subscribes to Core's `WeaponFx`), `FX/Editor/GMFxWeapons.cs` (textures
  `T_ShockRing`, mesh `M_SwingRing`, materials `Swing_*`, `Hit_*`, `Blood_*`, `Mace_*`, `Axe_Gash`, the 16 prefabs),
  `FX/Editor/GMFxR20Preview.cs` (the takes).
- Changed: `FX/Editor/GMFxBuild.cs` (Sigil() also calls `GMFxWeapons.BuildAll()`).

## Open points
- Sound for the swings (brief section 1) is not in this lane's round.
- The Ancient blade trail between swings (above).
- Frame time at 110 alive with the greatsword and Cleave's capstone (Core's autotest).

## Owner decision (lead, 2026-11-20)
- The weapon-type effects (preview clips) are APPROVED: "It is perfect". Keep the shapes and colours as built. The sword-vs-axe fallback (thicker axe band, red tint) is not needed unless the in-game clip changes that.
