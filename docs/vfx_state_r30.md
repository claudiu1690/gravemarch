# VFX state, round 30: the Pale Regent's Hex and Bone sword and spells

Brief: `docs/briefs/r30_round.md`, sections 2 and 3. Proof is from `Builds/Player_r30_vfx` (`-fxshot regent30`, Cold Harrow). I checked every still listed below.

## Colours

- **Hex violet** is kept on the blue side of the enrage magenta (1.0, 0.15, 0.62):
  - dark (0.04, 0.03, 0.14)
  - mid (0.38, 0.34, 1.0)
  - core (0.80, 0.80, 1.0)
- **Bone ivory:** (0.93, 0.85, 0.68), with a hot core of (1, 0.97, 0.9).
- **No red and no magenta** in any effect.
- **Wards:** the Regent's dais ward and the old oath wards stay grave green.

## API (Core A has wired these into BattleRegent)

All of these are on `Gravemarch.FX.GMFxRegent` (`FX/Runtime/GMFxRegentHex.cs` and `GMFxRegent.cs`).

| Call | What it shows | Timing for Core |
|---|---|---|
| `SwordFlame(Transform sword, Transform hand = null, bool bright = false)` and `SwordBright(blade, bool)` | A violet flame along the blade, a violet glow, sparks, and ivory bone dust and chips drifting off and falling. It finds the blade from the sword's meshes (longest axis; the hilt is the end nearer the hand) and parents itself to the sword. It is not pooled. | dim = warded on the dais; bright = duels and the final fight |
| `Sweep(regent)`, `Lunge(regent, dir)` | His swing trails (Hovl Sword Slash 10 and Prick 2), now violet | as before |
| `SpikeLine(from, towards)` | A 12 m × 1.4 m line: a violet tell brightens along it, then turns ivory and the bone spikes erupt | damage at `SpikesStrikeAt` = 1.0 s |
| `MarrowTell(regent, aim, hand)` | An ivory fan on the ground (7 spokes, 50 degrees, 10 m) and bone light gathering at his hand | fire at `MarrowWindup` = 0.6 s; shards use `MarrowShardKey` "missile_bone" and `MarrowHitKey` "bone_hit" |
| `Witchbolt(from, dir)` and `WitchboltHit(at)` | A slow blue-violet bolt (core, spinning ring, rune trail) with a violet ring on the ground under it | Core moves it, then calls `FxPool.Stop(bolt, 0)` on hit |
| `Hexed(heroTransform, 5f)` and `Unhex(mark)` | A violet ring and sigil over the hero's head, a violet ring at his feet, rising motes | follows the hero |
| `GraveCircle(centre)` | A 5 m circle: the violet rim draws itself and the runes brighten (1.2 s), then a shock, a violet fill and rising motes for 4 s, then a fade | ticks from `CircleStrikeAt` 1.2 s for `CircleLasts` 4 s |
| `Runes(centre)` | The 6 m rune ring, now violet | strike at 1.2 s, as before |

**Prefabs:** `regent_blade`, `regent_spikes`, `regent_marrow_tell`, `regent_marrow_hand`, `regent_witchbolt`, `regent_hexed` and `regent_circle`, plus the recoloured `regent_sweep`, `regent_lunge` and `regent_runes`. They are built by `GMFxRegentBuild` (which calls `GMFxRegentHexBuild`); `GMFxBuild.Sigil()` already calls it.

**Packs and reuse:** everything is from owned packs. The flame sheet is All In 1 VFX Toolkit `Fire12`; the swing trails are Hovl Sword Slashes. The spike line reuses the Lord's solid bone spikes (`GMFxSpikes.LaneSpikes`), moved to the 1.0 s strike. The Marrow shards are the hero's own Marrow Shards. The Witchbolt was first the hero's Witchmark at 1.5×, but it read pink beside the enrage magenta, so it is now its own violet bolt.

## Proof stills (`docs/shots/round30/vfx/`)

- **Sword:**
  - `r30_sword_dim_third.png`: the dim state, with a few violet licks.
  - `r30_sword_bright_third.png`: the bright state, a full violet flame with ivory dust.
  - `zoom_*`: close crops of both.
  - `r30_sweep_third_1.png`: the violet sweep trail.
- **Spike line:** `r30_third/high_1_spikes_0.95` (the tell, just before the strike) and `_1.35` (the spikes up).
- **Marrow:** `r30_third/high_2_marrow_tell` (the fan) and `r30_third_3_marrow_shards` (the 7 shards in flight).
- **Witchmark:** `r30_third/high_4_witchbolt` (the bolt and its ground ring) and `r30_third/high_5_hexed` (the Hexed mark).
- **Grave Circle:** `r30_third/high_6_circle_1.10` (the tell), `r30_high_6_circle_1.35` (the strike) and `r30_third_6_circle_2.60` (the zone).
- **Rune ring and lunge:** `r30_third_7_runes_0.80`, `r30_high_7_runes_1.30` and `r30_third_8_lunge_1`.
- **All frames:** `raw3/`.

## Open notes

- **The sword's own red, for Core A:** the blade edge and cross-guard render red-orange under the flame. This comes from the sword model's own colour or Core's boss weapon glow, not from VFX. In the bright state the violet glow over the red reads lavender-pink at the blade's centre. If the guard glow is Core's red boss glint, turning it off for the Regent would make the flame read cleaner.
- **Spikes in green light:** the bone spikes reuse a lit material, so the green braziers on Cold Harrow make them look mint. They will read ivory on the Pale Keep.
- **Swing trails are scripted:** in the stills, the sweep and lunge are played at a pinned Regent, not on his real swing animation. The sweep sits high and left of him (Hovl's offset, a known issue from r27). Core A's mid-sweep and mid-lunge shots will show it on the real swing.
- **Shards and bolt moved by script:** the harness moves the shards and the bolt, standing in for Core's missiles. The damage numbers are Core A's.

## Round 30b: the Regent's slashes follow his sword (owner: "too high in 3rd person, not aligned")

- **Cause:** Hovl's prefab roots sit 1 m up (Prick 2 also sits 1 m forward). GMFxRegent added its own fixed 1.8 m / 1.3 m on top, and the sweep was scaled 2.4×, a 6 m radius.
- **API change** (Core A has it):
  - `GMFxRegent.Sweep(Enemy regent, Transform sword = null, float roll = -20f)`. The old `Sweep(regent, float roll)` still works.
  - `GMFxRegent.Lunge(Enemy regent, Vector3 dir, Transform sword = null)`.
  - If `sword` is null, FX uses the sword SwordFlame is on (Core's GM_Weapon). Call both at the hit frame, as before.
- **New `FX/Runtime/GMFxBossBlade.cs`**, a generic sword-path trail for any boss or Lord:
  - `Follow(sword, hand)` once when the sword is fitted. SwordFlame calls it for the Regent.
  - `Slash(sword, edge, mid, core, alpha)` at the hit frame. It draws a ribbon over the blade's real sampled path, from 0.4 s before to 0.15 s after (the hero's greatsword-trail technique), so the arc can only lie on the sword's path.
  - `Blade(sword, out mid, out dir, out length)` gives the blade as it is now.
- **What the swings play:**
  - The Regent's Sweep is the violet ribbon.
  - The Lunge plays the ribbon, plus the violet thrust (Prick 2) starting at the blade's mid-point.
  - With no sampled sword, both fall back to the Hovl prefabs, now re-centred (root offset removed, sweep 1.1×) at chest height × his scale. The lunge's ground lane box is now 7 m deep, so it still reaches the ground from blade height.
- **Spike line:** the Regent's spikes now use an unlit bone-ivory material (Facet shader; ivory 0.93, 0.85, 0.68 mid). The Lord's lit Bone material read brown-orange under the Keep's warm lights.
- **Proof:** Core A's real-fight shots (`run6\arc_sheet.png`) show the Regent's violet sweep on his blade, the Lords' ivory arcs on theirs and the ivory spike line. The lead accepted these. My own Pale Keep duel run (`-fxshot regentduel`, which forces Battle's real Regent into a duel) was stopped on the lead's request before it captured anything. The harness code stays in `GMFxSheet.cs` for later use.
