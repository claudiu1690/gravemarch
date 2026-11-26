# VFX state, round 18 (FX lane): spawn tells, archer aim line, shrine circle

Brief: `docs/briefs/r18_enemies.md` section A and the VFX part of its split. Status: the prefabs below are built and in
`Assets/Gravemarch/FX/Sigil/`, so Core's next library build registers them by key. Rendered in the editor in Vesper Abbey
(Pale Court) and Cinderwick (Cinder Host), war-table camera with a crowd plus close views. **Not wired into Core** (Core's
files are Core's) and **frame time in a player not measured**. Owner has not seen the shots yet.

Run: `Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR18Preview.All` (builds these prefabs, then every shot).
`GMFxSpawn.BuildOnly` builds only these prefabs; `GMFxBuild.Build` also builds them now.

## The effects (all authored at scale 1; FxPool's forced scale 1 for Sigil keys is right, no KeepScale entry needed)

| Key | What | Origin, rotation | Pool life |
|---|---|---|---|
| `spawn_grave` | Pale Court tell, 0.8 s, then the burst | ground at the spawn point; **random yaw** (`Quaternion.Euler(0, Random.value * 360, 0)`) | 2.4 s |
| `spawn_grave_fast` | same with a 0.6 s tell (horde in a surge) | same | 2.2 s |
| `spawn_rift` | Cinder Host tell, 0.8 s, then the flare | ground; **+Z = the way the demon steps out** (the tear runs across, along local X) | 2.4 s |
| `spawn_rift_fast` | same with a 0.6 s tell | same | 2.2 s |
| `spawn_edge_banner` | Pale Court: a 16 m wide, low grave-dust wall rolling in from a map edge (surge, Warden's guard) | ground at the edge; +Z = into the field | 4.2 s |
| `spawn_edge_banner_cinder` | Cinder Host: ash wall, embers and a line of 10 low flames (the "torch-line") | same | 4.2 s |
| `archer_aim` | Pale Court archer's draw (Skeleton Archer, Grave Wraith): bone-white thread, faint green glow | set by the drive call | tell + 0.1 s |
| `archer_aim_cinder` | Cinder Hurler's draw: ember orange | set by the drive call | tell + 0.1 s |
| `shrine_circle` | the 6 m shrine: candle-gold double rim with ticks and four diamonds, 12 runes inside turning slowly, a dark track with the progress ring over it, faint dark disc, motes off the rim | ground at the centre; **+Z = where the fill starts** | as now (47 s); held pieces live 60 s |
| `shrine_circle_end` | taken: ring and full progress ring flash and fade, a pulse runs to the centre, 16 motes rise | same place and rotation | 1.5 s |
| `shrine_circle_fade` | time ran out: rim and runes erode away | same | 1.2 s |

### spawn_grave (T = 0.8 s; `_fast` T = 0.6 s, every time below scales with T)
- 0 to 0.5 s: a dark crack (2.8 m) opens from a torn hole and its jagged cracks run outward; a mound of earth heaves up
  (peak 0.35 m at 0.76 s); a faint sickly-green glint shows on the hole's rim and down the cracks (strongest at T); two green
  motes rise; one puff of pale bone dust at 0.28 s; two clods roll off the mound.
- T: the ground bursts: the mound collapses, 6 clods and 2 bone chips are thrown 1 to 2 m, 4 dust puffs.
- The crack stays and fades from T + 0.8 to T + 1.5 s (gone at 2.3 s).
- **Body lift (Core):** the shots use: body hidden until T - 0.1 (0.7 s), then lifted from 1.8 m below to ground level by
  T + 0.5 (1.3 s), ease-out cubic (`k = 1 - (1 - k)^3`): the head breaks through in the burst. The brief's version (lift over
  the whole tell) shows the skull in the crack from the first frame; it works, but the burst then lands mid-rise.
  If the body must be targetable at 0.8 s, it is still 0.5 m down then; untargetable until about 1.1 s fits the look better.

### spawn_rift (T = 0.8 s; `_fast` 0.6 s)
- 0 to 0.36 s: a 2.4 m fire tear rips open from its middle outward, with six side cracks and a black scorch round it;
  it glows brighter toward T; embers rise all along it (about 6, then 5 more at T).
- T: the flare: three flame tongues (2 m) over the tear and a short ground flash hide the demon appearing.
- The glow cools by T + 0.8 s; the scorch fades by T + 1.5 s (2.3 s); two puffs of ash rise after the flare.
- **Demon (Core):** the shots show it from T - 0.02 s, 0.3 m behind the tear (-Z), walking 1 m forward (+Z) over 0.8 s.
- No heat haze: it needs the camera's opaque texture (a full-screen copy every frame); left out as not cheap.

### archer_aim / archer_aim_cinder (a LineRenderer, no particles; shader `Gravemarch/FX/Aim`)
Core calls, every frame of the draw (FxPool strips scripts, so the drive is a static call on the pooled object):
```csharp
// at the draw start (Horde.Archer, where StartAttack(e, ..., 0.8f) is called)
e.aimFx = FxPool.Play(pale ? "archer_aim" : "archer_aim_cinder", bow, Quaternion.identity, 1f, 0.9f);
// every frame while drawing (the archer may turn)
Gravemarch.FX.GMFxDrive.Aim(e.aimFx, bow, target, (Time.time - drawStart) / 0.8f);
// at release, and if the archer dies, is staggered or frozen mid-draw
FxPool.Stop(e.aimFx, 0f);
```
- `bow` = start of the line: the shots use `e.Pos + up * 1.45 + facing * 0.35` (better: the bow hand bone if handy);
  `target` = `hero.Pos + up * 1.1` (the line stops 0.35 m short of it so it never stabs into the body).
- Look over the draw: the line appears in 0.06 s as a thin dashed thread with a dark edge; the taut (solid) part creeps from
  the bow to the target; in the last 15% (0.68 to 0.8 s) the whole line brightens and narrows: the release cue. Behind bodies it
  is drawn at 40% (reads the depth texture), so it stays readable through a crowd without looking painted over everything.
  Width 0.2 m. Lines from archers off-screen still point to them (seen in the shots).
- Without any drive call it shows a 12 m line along the play rotation's +Z at half draw.

### shrine_circle
```csharp
shrineFx = FxPool.Play("shrine_circle", shrinePos, Quaternion.LookRotation(camFwdFlat), 1f, 47f);   // camFwdFlat: camera forward with y = 0
// every frame in ShrineTick (cheap: one particle)
Gravemarch.FX.GMFxDrive.ShrineFill(shrineFx, shrineKills / (float)shrineNeed);
// taken
FxPool.Stop(shrineFx, 0f); FxPool.Play("shrine_circle_end", shrinePos, rotSame, 1f, 1.5f);   // lord_sigil_take can stay on top
// time ran out
FxPool.Stop(shrineFx, 0f); FxPool.Play("shrine_circle_fade", shrinePos, rotSame, 1f, 1.2f);
```
- The progress ring fills clockwise (seen from above) from the effect's +Z, so with the camera's flattened forward it starts at
  12 o'clock on screen. Checked in the shots: 6/25 ends near 3 o'clock, 12/25 near 6 o'clock.
- The ring opens in 0.65 s (drawn round from 12 o'clock) with a gold pulse running out to the rim.
- Radius 6 m = `Battle.ShrineRadius`. If that changes, add `shrine_circle` (and `_end`, `_fade`) to FxPool's KeepScale and pass radius / 6.
- How it differs from the duel ring: 6 m, not 14 m; candle gold, not ivory with a violet edge; clean double rim with ticks,
  no thorns; a progress ring. **Found while checking:** today's stand-in (`duel_ring` at `ShrineRadius / 14`) is played at scale 1,
  because FxPool forces Sigil keys not in KeepScale to scale 1, so the game shows the full 14 m duel ring as the shrine
  (`pale_shrine_before/still_duel_ring_stand_in.png`).
- Colour: the brief's Warden ring was also gold; `rank_ring_warden` is now red copper instead (below). The shrine's colour is one
  constant (`GMFxSpawn.Gold`).

### Prewarm (GM.cs list), per battle for its faction only
`spawn_grave` 16 + `spawn_grave_fast` 8, or `spawn_rift` 16 + `spawn_rift_fast` 8 (brief: 16 of each tell);
`archer_aim` or `archer_aim_cinder` 8; `shrine_circle`, `shrine_circle_end`, `shrine_circle_fade` 1 each;
`spawn_edge_banner` or `_cinder` 1. All prefabs are in the library, so `GMFxWarmup` warms their shaders (including the new
`Gravemarch/FX/Aim`, which a LineRenderer draws) with no Core change.

## Perf (counts from the prefabs, `docs/shots/round18/vfx/perf.txt`; peaks from the shots, `stats.txt`)

| Key | Particle systems | Particles at most | Mesh triangles | Materials |
|---|---|---|---|---|
| `spawn_grave` / `_fast` | 8 | 20 (peak seen 20) | 277 (mound, clods, chips) | 6 shared: Spawn_Grave_Crack, _Glint, _Mote, _Dust, Bone_Earth, Bone_Spike (the last two are Grave Spikes' own) |
| `spawn_rift` / `_fast` | 6 | 20 / 18 (peak seen 19) | 36 (two decal boxes) | 6 shared: Spawn_Rift_Char, _Glow, _Flame, _Flash, Spawn_Ember, Spawn_Ash |
| `spawn_edge_banner` | 1 | 44 (peak seen 35) | 0 | Spawn_Grave_Dust |
| `spawn_edge_banner_cinder` | 3 | 68 (peak seen 48) | 0 | Spawn_Ash, Spawn_Ember, Spawn_Rift_Flame |
| `archer_aim` / `_cinder` | 0 (1 line renderer) | 0 | 4 verts | 1 each |
| `shrine_circle` | 7 | 12 (peak seen 10) | 72 (decal boxes) | 7 |

- Brief worst case, 12 tells alive: graves 96 particle systems, 240 particles, about 3,300 triangles; rifts 72 systems,
  240 particles. Up to 24 projected ground boxes (Ground shader reads the depth texture over each box's screen area).
- No lights, no shadows (casting off, receiving off), no collision, no trails, no scripts. Every material is shared by all
  instances (no per-instance copies, no property blocks). **Deviation:** the brief asks for one material per faction; each tell
  uses six (lit earth clods and bone chips, projected crack, additive glint, dust), all shared. A one-material version would
  need an atlas and one shader for decals, sprites and lit meshes.
- Draw calls: up to one per particle system if Unity does not batch them; not measured. **Still to do (Core):** the 110-crowd
  autotest with live tells (the brief's "peak live tells and the fps line"), against round 17.

## Shots (`docs/shots/round18/vfx/`, 1280x720; `f_0000.png` frame sequences at 30 fps, `still_*.png`, `clip_*.mp4`)
- Spawn sequence per faction (close, 5 frames): `pale_spawn_close/still_1_tell_0.3s` ... `still_5_risen_1.7s`;
  `cinder_spawn_close/` the same labels. Times in the labels are from the tell's start.
- War-table camera with a crowd, five spawns staggered (the fifth, left, is the `_fast` one): `pale_spawn_high/still_*.png`,
  `cinder_spawn_high/still_*.png`; clips `clip_pale_spawn_high.mp4`, `clip_cinder_spawn_high.mp4`, `clip_*_spawn_close.mp4`.
- Edge: `pale_edge/still_*.png`, `cinder_edge/still_*.png` (right side of the plaza; bodies walk in behind it); clips.
- Aim lines: `pale_aim_high/`, `cinder_aim_high/` (four archers 12 m out, mostly off-screen as in play, two draws each, Pale
  arrows fly at release); close: `pale_aim_close/still_draw_0.25|0.6|0.95.png`, `cinder_aim_close/` the same.
- Shrine: `pale_shrine/still_1_opening` ... `still_6_25of25`, `still_7_taken`, `still_8_taken_late`; `cinder_shrine/`;
  `pale_shrine_fade/` (10/25 then the fade); `pale_shrine_before/still_duel_ring_stand_in.png` (what the game shows now).
- `overview_VesperAbbey.png`, `overview_Cinderwick.png`: top-down layout used to place the shots.

## Files
- New: `FX/Editor/GMFxSpawn.cs` (textures T_GraveCrack, T_GraveGlint, T_RiftScar, T_ShrineRing, T_ShrineRunes, T_ShrineBand,
  T_ShrineDisc; mesh M_GraveHeave; materials Spawn_*, Shrine_*, Aim_*; the 15 prefabs), `FX/Editor/GMFxR18Preview.cs` (shots,
  overview, perf), `FX/Runtime/GMFxDrive.cs` (`Aim`, `ShrineFill`), `FX/Shaders/GMFxAim.shader` (`Gravemarch/FX/Aim`).
- Second request: `FX/Editor/GMFxRanks.cs` (rank rings, Warden entrances; textures T_RankCaptain/Elite/Warden/Champion, materials
  Rank_*), `FX/Editor/GMFxCinderPools.cs` (Probe / Apply for Cinderwick), `FX/Materials/SpiritPool_Ember.mat`,
  `World/Scenes/Battle_Cinderwick.unity` (pools and lights re-coloured; lead-approved one-off), `World/Editor/MarchBuilder.cs`
  (`PoolLight`, `CinderPool`; lead-approved), `FX/Shaders/GMFxTrim.shader`, materials `Trim_Weapon_*`, `Trim_Eyes*`. GMFxSpawn is now `partial`.
- Changed: `FX/Editor/GMFxBuild.cs` (Sigil() also calls `GMFxSpawn.BuildAll()`), `FX/README.md` (round-18 table).

## Second request (lead): rank rings, the Warden's entrance, Cinderwick's green pools

Built in `FX/Editor/GMFxRanks.cs` (part of GMFxSpawn, so `GMFxSpawn.BuildOnly` and `GMFxBuild.Build` make them too).

### Rank rings (brief D): `rank_ring_captain`, `rank_ring_elite`, `rank_ring_warden`, `rank_ring_champion`
- A subtle ring projected on the ground under the special, its shape also tells the rank: captain = bone-white double ring
  with 8 ticks (#E6DFC8); elite = violet ring with a diamond at each quarter (#B48CFF), turning slowly; Warden = red copper
  segmented band with six teeth pointing in, crimson edge, turning slowly the other way (moved off the brief's gold, which
  the shrine uses; first try was a lighter copper that read gold under Cinderwick's warm light); champion = blood-red ring with
  twelve thorns pointing out (#E0442E). Each has a faint dark disc under it and six slow motes in its colour. No lights.
- Radius 1.0 m at scale 1. FxPool multiplies a followed effect's scale by the enemy's scale, so it is 1.3 m under a captain or
  elite at 1.3, 1.5 m under the Warden, 1.6 m under the champion with no extra work.
- Core (when the special finishes its spawn tell):
```csharp
e.rankFx = FxPool.Play("rank_ring_captain", e.Pos, Quaternion.identity, 1f, 3600f, default, e.transform);   // follow: FxFollow keeps the world rotation
// on death (or when the rank is lost)
FxPool.Stop(e.rankFx, 0f);
```
  Pieces live an hour (particle life 3600 s), so pass a pool life of 3600 and stop them on death; prewarm 2 of each the battle
  uses (`rank_ring_captain` 2, `_elite` 2, `_warden` 1, `_champion` 1).
- Cost: 3 particle systems, at most 9 particles, two projected boxes each; there are only a handful of specials alive.
- Stills: `pale_ranks_high/still_lineup_captain_elite_warden_champion.png`, `cinder_ranks_high/` (war-table camera, left to
  right captain, elite, Warden, champion); `pale_ranks_close/still_lineup_close.png` (looking back down the road, so right to
  left), `cinder_ranks_close/still_lineup_close.png` (left to right). **The bodies are stand-ins** for the brief's new Warden and
  Pale champion (Pale: FantasySkeletons_02, Necromancer, Wraith, Lord; Cinder: CH_Captain, CH_Witch, CH_Fiend, CH_Tyrant); some
  show a T-pose because the preview poses every body with the horde walk clip.

### The Warden's entrance: `warden_enter_pale`, `warden_enter_cinder` (pool life 3.6 s)
- `warden_enter_pale` (bone eruption): origin on the ground where the Warden comes up, any yaw. 0 to 1.0 s: a 6 m crack
  spreads, a 2.6 m mound of earth heaves, a stronger green glint, three dust puffs; at 1.0 s the ground bursts: six solid bone
  spikes (the Grave Spikes tusks, 2.2 to 2.6 m) erupt in a ring 2.1 to 2.5 m out, raked outward, the centre left clear; 14 clods,
  6 bone chips, 8 dust puffs. Spikes sink from 2.2 s and are gone by 2.8 s; the crack fades by 3.4 s. 13 particle systems,
  at most 46 particles, about 1,300 triangles (once per battle).
  Core: lift the Warden (scale 1.5, so 2.7 m tall) from 2.7 m below, starting 0.9 s after the play, to ground level by 1.7 s
  (ease-out); the shots use 0.9 to 1.7 s. Guards can rise through normal `spawn_grave` tells round it.
- `warden_enter_cinder` (great rift): origin on the ground, +Z = the way the Warden steps out; the tear runs 4.8 m along X.
  0 to 0.6 s the rift tears open from the middle, glows brighter, embers stream up (about 17, 12 more at the flare); at 1.2 s
  five 3 m flame tongues and a 5 m ground flash; five puffs of ash; the glow cools by 2.4 s and the scorch fades by 3.4 s.
  6 particle systems, at most 43 particles. Core: show the Warden at 1.18 s, 0.4 m behind the tear (-Z), walking 1.5 m
  forward over 1.0 s (the shots do exactly this).
```csharp
FxPool.Play(pale ? "warden_enter_pale" : "warden_enter_cinder", spot, pale ? Quaternion.Euler(0, Random.value * 360f, 0) : Quaternion.LookRotation(stepOutDir), 1f, 3.6f);
```
  Prewarm 1 of the battle's one. The brief also names a crypt door as a source: I built the bone eruption and not a door,
  because no door can open as a particle effect; a crypt-door prop would be World's.
- Stills (`1_tell_0.4s`, `2_tell_0.8s`, `3_burst`, `4_coming`, `5_out`, `6_after`): `pale_warden_close/`, `pale_warden_high/`,
  `cinder_warden_close/`, `cinder_warden_high/`; clips `clip_pale_warden_high.mp4`, `clip_cinder_warden_high.mp4`,
  `clip_pale_warden_close.mp4`, `clip_cinder_warden_close.mp4`. The rank ring appears under the Warden when it is out.

### Cinderwick's green pools (lead approved this one edit to a World scene; Vesper Abbey untouched)
- What they are: `SM_Env_Spirit_Pool_01` (Synty Dark Fortress, material `Soul_Water_05`) plus a green point light
  (`Light_Wight_Grave` / `Light_Wight_Ambush`, realtime, (0.24, 1, 0.54)) that World's `MarchBuilder` puts on every grave spawn
  marker (3 on the plaza) and every ambush point along the road (15). **They mark gameplay spawn points**: `BattleMarkers.graveSpawns`
  feeds `Battle.graves` (spawn sources; the elite spawns at the grave farthest from the hero), `ambushSpawns` the march ambushes. So they were re-coloured,
  not removed.
- Done (`GMFxCinderPools.Apply`, `Battle_Cinderwick.unity` saved): the 18 pools use a copy of the Synty material,
  `FX/Materials/SpiritPool_Ember.mat` (water tint and emission moved from green to ember, brightness kept; the shared Synty
  material is untouched, so other scenes keep green); the 18 lights are ember (1, 0.45, 0.16), intensity kept. They now read as
  small lava pools. Probe and result: `docs/shots/round18/vfx/cinder_pools.txt`, `cinder_pools_applied.txt`; before:
  `pools_before_Cinderwick.png`; after: `cinder_ranks_high/`, `cinder_warden_*` stills. The scene before the edit is not kept in
  the project (a copy was made in the session scratchpad only).
- **Lasting fix (lead-approved edit to World's `World/Editor/MarchBuilder.cs`):** two helpers, `PoolLight` (ember
  (1, 0.45, 0.16) for `Theme.Cinder`, else `Wight`) and `CinderPool(pool)` (for `Theme.Cinder` only, swaps `Soul_Water_05` for
  `SpiritPool_Ember.mat`), used at the two places that put a spirit pool and its light: `Ambushes()` and the end pocket's grave
  markers. Other themes build exactly as before. Same values as the hand edit, so a rebuild keeps Cinderwick ember.
  **No scene rebuild was run:** I could not show that a rebuild reproduces today's Cinderwick exactly (other lanes have edited
  the built scenes since World last built it), so only the code changed; the saved scene already has the ember look.

### Emissive trims on specials (brief D: "emissive trim = eyes and weapon edge only")
Built in `GMFxRanks.cs` (`Trims()`), shader `FX/Shaders/GMFxTrim.shader` (`Gravemarch/FX/Trim`), API in `FX/Runtime/GMFxDrive.cs`.
- **Weapon edge:** an additive overlay material per rank (`Trim_Weapon_captain` bone white, `_elite` violet, `_warden` red copper,
  `_champion` blood red): appended as an extra material slot on the weapon renderers, it draws the weapon a second time lighting
  only the edges seen side-on (fresnel), with a slow pulse running up the weapon. The weapon's own material is untouched, and
  the slot comes after it, so the tell glow's `_EmissionColor` property block still works. The materials ride in the FX library
  as holder prefabs `trim_weapon_<rank>` (so Core needs no new library field and GMFxWarmup warms the shader). **Never play
  `trim_weapon_*` through FxPool** (it would show a 5 cm quad).
- **Eyes:** `trim_eyes_pale` (cold bone white, faint green halo) and `trim_eyes_cinder` (ember): two small glints 6.4 cm apart and a
  faint halo, drawn with a small depth pull so they show through a helm slit or a hood's shadow. Placed every frame by `GMFxDrive.Eyes`.
- Core:
```csharp
// when a special finishes its spawn tell (rank = "captain", "elite", "warden", "champion")
Gravemarch.FX.GMFxDrive.AddWeaponTrim(e.weapon, rank);   // e.weapon: Enemy's GM_Weapon renderers
e.eyesFx = FxPool.Play(pale ? "trim_eyes_pale" : "trim_eyes_cinder", e.Pos, Quaternion.identity, 1f, 3600f);
// every frame, after animation (LateUpdate)
Gravemarch.FX.GMFxDrive.Eyes(e.eyesFx, e.headBone, e.transform.forward, e.scaleMul, up, fwd);
// on death / despawn (enemies are pooled)
FxPool.Stop(e.eyesFx, 0f); Gravemarch.FX.GMFxDrive.RemoveWeaponTrim(e.weapon);
```
  Eye point from the head bone (metres at scale 1), measured on Core's round-18 bodies with the preview's `GMFX_EYETEST=1`
  calibration (pairs at three heights and two depths), then checked in the close stills:

  | Body | up | fwd | note |
  |---|---|---|---|
  | BoneCaptain | 0.06 | 0.17 | the skull is blindfolded: the glints sit on the cloth |
  | NecromancerStaff / Necromancer | 0.09 | 0.16 | |
  | PaleWarden | 0.14 | 0.19 | in the closed helm's visor slit |
  | PaleChampion | 0.14 | 0.17 | |
  | EmberCaptain | 0.03 | 0.18 | the body already has glowing eye slits; the glints sit on them, so they are optional here |
  | AshWitch | 0.07 | 0.20 | inside the hood |
  | CinderWarden | 0.09 | 0.11 | |
  | CinderTyrant | 0.02 | 0.24 | |
  | anything else | 0.09 | 0.14 | the `Eyes` defaults |
  (The table is also `GMFxR18Preview.EyeOffset`. If the head bone turns a lot in an animation, use the head's flattened forward
  instead of `transform.forward`.)
- The brief's glow column lists "pale eyes only" for the Bone Captain and "ember eyes" for the Ember Captain: Core can skip
  `AddWeaponTrim` for captains if the owner wants captains quieter; the elites have no weapon right now (Core left the staffs
  out), so their trim material is ready for when a staff comes back.
- Cost: weapon trim = one extra draw of the weapon mesh per special; eyes = 3 particles (1 system each for two glints and a halo).
- Stills, one close per rank, with the rank ring and eyes on and the weapon trim applied: `pale_trim_captain|elite|warden|champion/still_close.png`,
  `cinder_trim_captain|elite|warden|champion/still_close.png`. **Preview limits:** the Synty human bodies (NecromancerStaff,
  PaleWarden, PaleChampion) stay in their T-pose in the editor (posing them through a PlayableGraph does nothing in batch mode;
  the Sidekick and demon bodies pose fine), so their weapons hang from a raised hand. The bodies render live here because baking
  them dropped the root scale and left the attachments floating (an editor bake issue only; probe: the skinned meshes and the
  attachments share one skeleton, so the game is fine).

## Open points
- **World:** Vesper Abbey keeps its three green spirit pools near the field centre (grave-spawn markers); they sit next to the
  Pale Court glint colour, which is acceptable for Pale Court. Cinderwick's are now ember (see above).
- Grave tell on paving: the crack is painted on whatever is underfoot (the Ground shader), so on the abbey's flagstones it reads
  as a cracked slab; earth clods on stone are a small cheat. Spawn sources (tombstones, bone piles) are World's; the tell is
  placed at the point Core picks.
- Sound cues for the tells are not done.
- The Cinder edge flames are subtle from the war-table camera (as asked); if the surge edge must read more, raise the flame
  count or size in `GMFxSpawn.Edge`.

## Owner decision (lead, 2026-11-20)
- Eye glints are dropped on all Cinder Host (demon) enemies: owner said they were misplaced. `trim_eyes_cinder` stays in the library but is not used. Pale Court specials keep `trim_eyes_pale`; demons keep their weapon trims and rank rings.
