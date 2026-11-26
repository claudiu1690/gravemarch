# Core state, round 18 (owner's playtest notes 2026-11-20: 1, 2, 4; then brief r18_enemies A-D)

Test build: `GMCoreBuild.PlayerR18Test` -> `Builds/Player_r18/` (never `Build/` until the end).
Editor checks: `Gravemarch.CoreEditor.GMR18.Survey` (walk grid vs old disc + model candidates), `GMR18.Prepare` (Cinder
runner body, Generate, bow check, rank line-up, survey). Outputs in `docs/shots/round18/`.

## Note 1: "Redwater Ford: the whole map is not opened for AI, mobs hit an invisible wall"

**Cause:** `Horde.Think` clamped every enemy to a disc (`horde.radius` = field radius + 1.5 m round `horde.centre`).
Redwater Ford is fought on `Battle_Rimewatch`, a MARCH scene (220 m road, rails 18 m either side). Since round 12 a march
scene is fought as a hold whose field is a 30 m circle round the hero's start, so the horde stopped at 31.5 m while the
hero could walk the whole road. Same on every province using Blackfen, Cinderwick, Rimewatch, Vesper Abbey. Cold Harrow
(+-35 m square, cut corners) lost its corners (disc 34.5 m, corners to 43 m).
Measured (`docs/shots/round18/nav_survey.txt`, pictures `nav_<scene>.png`, red = hero ground the old horde could not
enter): ground outside the old disc: Cold Harrow 945 m2 (23%), Blackfen 83%, Cinderwick 84%, Rimewatch 89-92%,
Vesper Abbey 84%.
**Second cause found on the way:** World's march scenes leave a gap where the side rails meet the end caps, so on
Blackfen and Rimewatch the hero (and now the horde) could leave the road into the valley slopes (walkable grew from
7.6k to 17k m2 on Blackfen). Core closes it at battle start: `NavGrid.CloseMarchGaps` bridges cap ends to rail ends
(3-5 walls per march scene; Blackfen 17212 -> 7623 m2). World should fix `MarchBuilder.Boundary` at the source.
**Fix:** `NavGrid` (new, `Core/Scripts/NavGrid.cs`): at battle start a 1 m grid of the ground the hero can reach, flood
filled from his start through the same colliders that stop him (ray + capsule per cell, step 1.1 m). 3-17 ms per scene.
The disc clamp is gone (kept only for the lord's duel ring, or a scene with no colliders).

## Note 2: "they are going through textures like hills and stuff"

**Cause:** the horde steered straight at the hero; the only world checks were a ground ray for height and the disc.
Blockers, walls and rails were ignored. Spawns used a 17-21 m ring checked only against the disc, so on the 36 m-wide
march roads 27-42% of spawn points landed beyond the rails inside the render-only valley slopes and rocks
(survey: Cold Harrow 17%, Blackfen 28%, Cinderwick 34%, Rimewatch 27%, Vesper 42%) and walked through them. Rimewatch also
has rocks, cliff pieces, basalt and dead trees on the road with no collider (the hero walked through them too).
**Fix:**
- Flow field (Dial's algorithm, 8 neighbours, no corner cutting) from the hero over the walk grid, recomputed when he
  enters a new cell (at most 5/s). Each enemy checks the straight line to the hero on the grid every 0.2-0.3 s: clear =
  straight steering as before (slots round the hero within 7 m); blocked = follows the field 3 cells ahead.
- Every move is checked against the grid: walls, rails and blockers are slid along, never crossed. Height comes from the
  grid cell (no per-enemy raycasts on the grid).
- `NavGrid.Solidify`: solid-looking props on walkable ground with no collider (rocks, cliff pieces, basalt, boulders,
  dead trees, stumps, statues, pillars; LOD0 or single, 1.2 m+ tall, under 9 m) get a capsule at battle start, so the
  hero and the horde both go round them (Cold Harrow 19, Cinderwick 8, Rimewatch 55, Vesper 13).
- Spawns only on reached grid cells whose path distance is at most 1.7 x straight + 8 m (never behind a wall).

## Note 4: "skeletons and liches in Redwater Ford" -> OWN FACTION ONLY

**Cause:** round 17's `kOther` mix (the other faction joined at 1:50, 40% by 3:00) and "skeleton archers in every
province" (owner decision of round 17). In a Cinder Host province both brought Pale Court bodies (skeletons, and the
Sidekick skeleton archers, which read as liches; inference).
**Fix:** `kOther` removed; archers per faction (Pale: Skeleton Archer, Host: Cinder Hurler); autotest line "bodies of
the other faction" per battle (must be 0). Variety on the timer: brief B (below), which replaced the interim rule.

## Brief r18_enemies

### B. Faction variety on the timer (Battle.HordeKind, ActsDirector)
| Mark | Pale Court | Cinder Host |
|---|---|---|
| 0:00 | Risen Soldier | Cinder Thrall |
| 1:50 | Grave Runner (`SM_Chr_Skeleton_Flesh_01`), 0% -> 25% by 3:00 | Ember Runner (`CH_Runner`: Demon_01 without wings, Cinder palette, 0.85) |
| 2:30 | Grave Behemoth 12% (15% deep) | Cinder Brute 12% (15%) |
| 2:30 on | Skeleton Archer packs | Cinder Hurler packs |
| 4:30 | Grave Wraith pack | a second Hurler pack (the Host owns no second ranged type) |
| 3:00 | The Warden (own body, below) + 8 guards in a wedge | same |
| 5:15 | Necromancer(s) | Ash Witch(es) |
Runners: 0.6x horde health (24), 1.5x speed (3.9), 12 damage; on the shared enemy clips (run above 2.6 m/s). **Model
reuse:** every Synty demon is already a thrall, brute, witch, captain or tyrant source, so the Ember Runner reuses the
Fiend brute's body (Demon_01) without wings at 0.85. If a runner body is missing, brutes come at 1:50 at half share.

### D. Looks (GMCoreBuild.Dressed; all owned Synty bodies and props)
- Bone Captain `BoneCaptain`: FantasySkeletons_02 + Halberd_01 + Flag_Dark_Damaged_01 on the back; 1.3.
- Necromancer `NecromancerStaff`: + Staff_02; 1.3.
- Pale Warden `PaleWarden`: SM_Chr_Knight_01 (not a lord body; its own closed helm 08) + Mace_02; 1.5.
- Pale Champion `PaleChampion`: SM_Chr_Skeleton_HeavyArmor_01 + Axe_Large_03 + two Flag_Dark_01; 1.55.
- Ember Captain `EmberCaptain`: CH_Captain + Mace_Large_01 + Flag_Witch_Damaged_01; 1.3.
- Ash Witch `AshWitch`: CH_Witch + Witch_Crown_01 + Staff_01; 1.3. Hurlers stay bare CH_Witch at 0.85.
- Cinder Warden `CinderWarden`: CH_Gargoyle (the brief's fallback; Demon_Male_01 is Thrall_B's source) + Scythe_01; 1.5.
- The Tyrant `CinderTyrant`: CH_Tyrant + Crown_03 + Axe_Large_05; 1.6.
- Changed after seeing them in the player (`clips/ranks_*`): the brief's halberd, staffs and scythe sat sideways on the
  one-hand sword grip and the staff was oversized, so the Bone Captain carries Axe_02, the Necromancer and the Ash Witch
  no staff (scale, crown and marker carry them), the Cinder Warden a Cleaver_01. Banners at 0.2 scale on the back.
- Not done: the brief's rank ground rings and emissive trims (VFX did not build them this round), banner re-colours, the
  Pale champion's crown (Crown_02 collided with the heavy-armour helm).

### C. Rank markers (UI/Scripts/GMRankMarkers.cs, added to the UI root's canvas as its first child)
Shield (captain, bone white), open diamond (elite, violet), skull (Warden, gold), horned skull (champion / lord / boss,
red) from Synty InterfaceDarkFantasyHUD flat icons (Status_Defense_01, Map_Skull_01, Map_Monster_01; the diamond drawn),
white glyph + baked dark outline + dark disc, tinted; 26/30/40/44 px at 1080p. Captains and elites fade out off-screen;
Warden and champion clamp to the edge with an arrow at 70%. Stacking: closer than 24 px moves up, higher rank keeps its
spot. Scale-in 0.2 s at the tell's end. Contract: `GameState.RankMarkers` (Core fills it per frame), `SurgeActive` /
`SurgeFrom` (an ember edge arrow while the surge lasts). Sprites: `UI/Resources/Markers/`.

### A. Spawn presentation (Battle.SpawnOne and friends)
- Off-screen ring: 3-8 m beyond the camera's view edge (found per direction by stepping out until a point is off
  screen), never under 14 m from the hero, on reached walkable ground.
- In view only at a source 14-30 m away (Pale Court: the grave markers and any tomb / grave / bone pile / skull pile /
  crypt / coffin mesh in the scene), about one spawn in five, always with the tell. The Host has no fixed rift scars.
- Tell 0.8 s (0.6 s in the surge): Pale Court lifts the body 1.8 m out of the ground on the owned stand-up clip
  (`e_rise`, Synty SWD KnockDown exit) with `spawn_grave`; the Host hides the body for the tell over `spawn_rift`, then
  it steps 1 m out. Untargetable and harmless during the tell; markers appear at its end. At most 12 tells alive (more
  spawns appear off-screen without one).
- The Host: about a third of bodies march in from beyond the edge in files of 4-6 (no rift).
- Surge: the edge behind the hero (turned to the way with most walkable room); a great source effect there, bodies
  from that sector only, an edge arrow (UI).
- The Warden: through one great source about 20 m out (off-screen if possible), guard in a wedge before him, he walks
  at half speed for his first 3.8 s.

### VFX's effects, wired (docs/vfx_state_r18.md)
- `spawn_grave` / `_fast` (random yaw), `spawn_rift` / `_fast` (+Z = the step-out way, toward the hero): `_fast` for the
  0.6 s surge tells. Scale 1 (removed my KeepScale entries). Pale body: hidden until T - 0.1, lifted from -1.8 m to the
  ground by T + 0.5 (ease-out cubic) on the stand-up clip, untargetable until T + 0.3. Demon: shows at T - 0.02 0.3 m
  behind the tear and walks 1 m forward over 0.8 s, untargetable until T.
- `spawn_edge_banner` / `_cinder` (+Z into the field): the surge's edge (replayed every 4 s for its 30 s) and behind the
  Warden's entrance (with a `spawn_*` at his spot).
- `archer_aim` / `_cinder`: played at the draw, `GMFxDrive.Aim(fx, left-hand bone, hero + 1.1 up, draw01)` every frame of
  the tell, stopped (linger 0) at release, death, despawn, stagger or frost.
- `shrine_circle` rotated to the camera's flattened forward, `GMFxDrive.ShrineFill` every frame, `shrine_circle_end` /
  `_fade` with linger 0 on the old one (fixes the 14 m duel ring stand-in VFX found).
- Second request: rank rings `rank_ring_<rank>` follow every captain, elite, Warden, champion / lord / boss from the end of
  its tell, stopped (linger 0) on death or despawn. Warden entrances: `warden_enter_pale` (hidden, lifted from 2.7 m down
  between 0.9 and 1.7 s), `warden_enter_cinder` (+Z = out; shows at 1.18 s 0.4 m behind the tear, walks 1.5 m over 1 s);
  he then walks at half speed until 4.8 s; an edge banner behind him.
- Third request: weapon-edge trims (`GMFxDrive.AddWeaponTrim`) on elites, Wardens and champions (captains: eyes only, per
  the brief), removed on death / despawn / pool reuse. Eye glints `trim_eyes_pale` with VFX's per-body offsets, placed in
  `Horde.LateUpdate`. **Owner (2026-11-20): "the eyes are misplaced on the demon. drop the eyes on the demons":
  `trim_eyes_cinder` is never played; Cinder Host specials keep the rank ring and weapon trim only.**
- Staffs back for the elites as short sceptres (Staff_02 / Staff_01 at 0.5, scaled about the fist), so they carry a
  trimmed weapon.
- Prewarm (GM): this battle's faction only: tells 16 + fast 8, aim 8, edge banner 1; the three shrine keys 1 each.

### Round-17 open item: the archer's bow reads bright red
Under investigation: the bow's textures sample brown at its UVs (`bow_check.txt`), the materials render correctly on a
quad (`mat_check.txt`). Likely cause: Synty's bow is a SKINNED mesh, so it sat in the enemy's body renderer list and
`Enemy.SetMat` put the skeleton's body material on it (the body atlas is red at the bow's UVs). Fix in: skinned meshes
under GM_Bow / GM_Weapon / GM_Extra count as props (never re-tinted). To confirm in the player.

## Shots (docs/shots/round18/)
- `nav_survey.txt`, `nav_<scene>.png`: walk grid vs the old disc (before numbers above).
- `nav_redwater_before.png` / `_after.png` (clips `clips/nav_Redwater_Ford_*`): twenty dead on a 20 m ring round the hero
  at Redwater Ford, high camera, before (round-17 horde, `-navoff`) and after.
- `shot_sheet_ranks.png` (clips `clips/ranks_<faction>_<view>`): every kind of each faction with its marker.
- `spawn_tell_pale.png`, `spawn_tell_cinder.png` (clips `clips/spawns_*`): five spawns 10 m out, frames from the tell's start.
- Clip sets: `-clips <dir> -clipset nav|ranks|spawns [-clipprovince <id>] [-navoff] [-clipfaction pale|cinder]`.

## Note on the Pale rise (owner: "they raise completely still")
**Cause:** with VFX's timing the body was hidden, then lifted 1.8 m while the stand-up clip ran at 2.2x: the clip's
active part (sit up, push, crouch) happened underground and only the standing end showed, sliding up.
**Clips tried** (`docs/shots/round18/rise_clips.png` / `.txt`, on the Sidekick skeleton): Synty Sword Combat
`A_MOD_SWD_KnockDown_Exit_Neut` (2.03 s: lying, sits up, hand on the ground, pushes up, crouch, stands; the one used),
Kevin `HumanM@Knockdown01 - StandUp` (1.17 s: legs kick up and roll over: acrobatic, not a grave), Synty Polygon
`A_KnockDown_End_Sword` (same move as the Sidekick one), Kevin `Crouch01_Idle`, Kevin `Prone01_Crawling01_Forward01`,
Kevin `Death01` reversed. No owned claw-out or crawl-out clip exists.
**Fix:** the get-up from its sitting-up frame (20% in), the body sunk 0.45 m in the crack and lifted as it pushes up
(ease-out, 0.75 s), shown at T - 0.1 under VFX's burst; per body a random delay (0-0.15 s), speed (1.1-1.35x) and a
10-35 degree turn, so a group never rises in step; the end blends into the walk (0.3 s). Untargetable until 0.45 s after
the reveal. No bigger burst needed from VFX. Clip: `clips/rise_pale_close`, `rise_pale_game`; sheets `rise_pale_close.png`,
`rise_pale_game.png`.

## Owner: "untextured enemies", "skeletons flashing or untextured" (found in the player build)
Evidence: `kinds_pale_before_after.png`, `kinds_cinder_before_after.png` (clip set `-clipset kinds`: every body of a faction
in four states, game build), and frame-tagged recordings (`-recordclips`: each frame has `f_NNNN.txt` with every body's
screen point, state, body material (0 normal, 2 hit flash, 3 fade), frost flag and, from build 10, its material slot count).
Two causes, both older than round 18 (the round-17 build shows them too):
1. **Hit flash = a flat white body.** Since round 6 the flash material added a constant cold emission (0.24, 0.30, 0.40);
   under the dark battle light that drowns the texture, so for 0.06 s per hit the body showed as bare pale white, and a
   crowd under area skills flickered white. Fix: the flash's emission is the body's own texture tinted cold
   (`_EmissionMap` = the base map, colour (0.62, 0.72, 0.95)): the body brightens and keeps its detail.
2. **The frost overlay never came off.** Frozen bodies get VFX's FrostSkin as an extra material slot; on thaw
   `Enemy.SetMat` set `renderer.sharedMaterial`, which only replaces slot 0, so the overlay slot stayed for good, and
   pooled bodies came back with it: skeletons that had been frozen once kept a white ice crust (at full amount) for the
   rest of the battle. With Hoarfrost picked this covered much of the crowd. Fix: a thaw or a fresh spawn rewrites the
   whole material array.
Not a cause: textures and materials are in the build (`tex_check.txt`, `mat_check.txt`), the dressing kept its materials,
the trims append a slot after the body's material, and the rise's hide / show only toggles renderers.
Also seen: in Cold Harrow's corners the autopilot's camera goes inside the boundary wall (`probe_f81_tagged.png`);
camera collision is not in this round's scope.

## Test results

### 4-province autotest (build5: everything above except the rank rings, trims, eyes and the new rise), -vsync -seed 1
`docs/shots/round18/four/report.txt`. All four won.
| Battle | Province (faction, scene) | Lowest health (r17) | Level (r17) | Walk grid | Off the grid | Other faction | Peak tells |
|---|---|---|---|---|---|---|---|
| 1 | Cold Harrow (Pale, ColdHarrow) | 27% (37%) | 11 (11) | 4147 m2, 6 ms | 0 | 0 | 19 |
| 2 | Graven Hollow (Pale, VesperAbbey) | 37% (14%) | 14 (12) | 7806 m2, 15 ms | 0 | 0 | 22 |
| 3 | Blackfen (Pale, Blackfen) | 35% (36%) | 15 (14) | 7623 m2, 15 ms | 0 | 0 | 19 |
| 4 | Redwater Ford (Cinder, Rimewatch) | 19% (32%) | 16 (15) | 7867 m2, 102 ms | 0 | 0 | 18 |
- Flow field recompute 0.20-0.24 ms. Enemies standing off the walk grid: 0 in every battle (sampled each second).
- Spawns: Pale battles 1856-3576 off-screen ring, 415-716 at sources in view, fallback 4-276; Redwater 974 bodies marched in
  as files (25%), 0 at sources (the Host has none). Redwater's damage was mostly bolts (922 of 958): its archers are now
  Cinder Hurlers (bolt casters) instead of skeleton archers.
- **Tells over the cap:** peaks 18-22 live: the cap of 12 holds for the horde, but the Warden's 8 guards, necromancer
  raises and special/archer packs rise with a tell regardless (by design: on-screen bodies always get one).
- fps (60 Hz vsync): average 60 in every battle; 1% low 54-55 (r17: 60); frames under 60 with 100+ alive 63 / 1730 / 1771 /
  3983 (r17: 338 / 2360 / 4604 / 3908); frames over 25 ms with 100+ alive 0 / 1 / 3 / 0 (r17: 0 / 0 / 0 / 1); GPU with 100+
  alive 12.3 / 11.0 / 11.5 / 12.4 ms average, max 15-16 (r17: 10.9 / 11.0 / 10.8 / 11.0, max 13-29); main thread 3-4 ms.
  The slow frames are single missed vsyncs (18 ms) with GPU 13-15 ms; inference: the tells' particle systems and the
  projected ground boxes add about 1 ms of GPU at 100+ alive.

### fps with live tells (build 6), and an A/B against the round-17 build on the same machine the same hour
| Run | 1% low | Frames under 60 with 100+ alive | Over 25 ms | GPU at 100+ alive avg / max | Peak live tells |
|---|---|---|---|---|---|
| r18 Marrowgate, tier 3 from the start (`-startmax`) | 54 | 3753 | 4 | 11.1 / 18.9 ms | 35 |
| **r17 build**, same run, 15 min later | 55 | 2153 | 2 | 11.6 / 25.4 ms | - |
| r17 build, same run, last night (core_state_r17) | 60 | 5785 | 6 | - | - |
| r18 Redwater Ford, first battle of a map (peak 76 alive) | 54 | - | 0 | - | 12 |
The 1% low of 54-55 is the machine today (the round-17 build shows it too), not round 18. Main thread 3-4 ms; GPU 11-12 ms
average with 100+ alive, as in round 17. 12 grave tells alive (96 particle systems) did not show in the frame times;
peaks above 12 (up to 35 at Marrowgate) come from the necromancers' raises, the Warden's guard and packs, which always
get a tell.

### Final combined build (build 10 = `Builds/Player_r18`, all of the above incl. the two "untextured" fixes), -vsync -seed 1
- Marrowgate tier 3 from the start: won, level 17, lowest 31%; fps 60 average, **1% low 60**, 1886 frames under 60 with
  100+ alive, 1 over 25 ms; GPU 11.0 ms average, max 14.9; peak tells 29; 0 off the grid, 0 other faction.
- 4-province run (`final_four/report.txt`): 1% low 60 overall; GPU with 100+ alive 11.1-11.8 ms average, max 15.4;
  frames over 25 ms 0 / 0 / 6 / 2; 0 bodies off the grid and 0 of the other faction in every battle; peak tells 18-25.
  **Battle 1 (Cold Harrow, depth 1) was LOST at 4:53, level 9** (skeleton 725, brute 428, bolt 387, runner 325); the
  campaign retried it and won (lowest 59%), then Graven Hollow (lowest 82%) and Blackfen (34%). In build 5's run the same
  battle was won (lowest 27%). Inference: the new runners (25% of the horde by 3:00 at 1.5x speed) and a horde that now
  reaches every corner make depth 1 harder for a weak hand; a candidate tune is runners at 15% (or from 2:30) at depth 1.

## Depth-1 tune (lead, after the final run's battle-1 loss; owner's round-17 note "first map was pretty hard")
Only at threat step 0 (DK < 0.5); depth 2+ unchanged:
- runners 15% by 3:00 (25% deeper); first try alone: seed 1 still LOST at 3:29 (level 7, skeleton 762), seeds 2 / 3 won
  (lowest 35% / 85%).
- added: horde damage x0.88 and the Warden's guard 6 (8 deeper).
Cold Harrow, normal autopilot, `-vsync`: seed 1 WON, lowest 34% (level 11); seed 2 WON, 78% (level 12); seed 3 WON,
60% (level 12). Only seed 1 is inside the 25-50% target; 2 and 3 are on the easy side of it (card luck: seed 2/3 took
Iron 5 / Bone 4). Reports `docs/shots/round18/ch2_seed1..3/`.

## Build/ (the owner's)
Built 2026-11-20 13:16 with `GMCoreBuild.Player` (`docs/core_r18_final_build.log`, 0 errors); Gravemarch.exe was not
running. Same code and assets as `Builds/Player_r18` build 12 (build 10 + the depth-1 tune).

## Open
- Depth 1 now leans easy on 2 of 3 seeds (above). Tells above the cap of 12 from raises / guards / packs (by design, measured).
- Cold Harrow corners: the autopilot's camera clips into the boundary walls (camera collision).
- World: fix `MarchBuilder.Boundary`'s rail / cap gaps at the source (Core seals them at runtime).
- Staffs are short sceptres on a sword grip; a proper staff hold needs an owned staff idle (none found).
