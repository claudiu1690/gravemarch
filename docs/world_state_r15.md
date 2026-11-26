# World, round 15b: state note and brief for Opus (2026-11-19, handover)

From here Opus does the hands-on World work. This note is the handover. The earlier round-15 work (ground detail on
all five battlefields, the seven Cinder Host prefabs, the rig survey) is done and the owner approved the ground.

## Nothing of mine is running
The "before" player test has finished (see the numbers below). No Unity run of mine is going.

## Before numbers (measured by me, 2026-11-19 15:24)
`scratchpad\round14.ps1 Builds\Player_r15 docs/shots/world/round15/perf_before -autotestProvince cinder_seat
-battles 1 -vsync -seed 1` on Core's existing test build (demons not yet merged), display at 60 Hz.
Report: `docs/shots/world/round15/perf_before/report.txt`.
- Shadow casters with 100+ alive: **756** on average (Core's earlier run: 827).
- GPU with 100+ alive: **13.2 ms average, 16.6 ms max** (median 14.7). Read the note on this figure in point 5 below.
- Frame rate with 100+ alive: 60 average, 57 at worst; no frame over 25 ms.
- No "after" run exists yet.

## Done and verified
1. **One renderer per demon, horns included** (`EnemyBuilder.MergeToOne`, called from `EnemyBuilder.Build`).
   Ran in Unity (`WorldBuild.Round15b`, log `docs/world_r15_e.log`, no errors). Result in `docs/import/enemy_roster.txt`:
   | Prefab | Before | After |
   |---|---|---|
   | CH_Thrall_A | 1 skinned + 1 rigid (horns), 2 materials | 1 skinned, 1 material (atlas `CH_Atlas_CH_Thrall_A`) |
   | CH_Thrall_B | 2 skinned (body, hair) | 1 skinned |
   | CH_Gargoyle | 2 skinned + 2 rigid (wings) | 1 skinned |
   | CH_Fiend | 2 skinned + 2 rigid (wings) | 1 skinned |
   | CH_Witch | 2 skinned, 2 materials | 1 skinned, 1 material (atlas `CH_Atlas_CH_Witch`) |
   | CH_Captain | 1 skinned | unchanged |
   | CH_Tyrant | 1 skinned + 2 rigid | 1 skinned |
   Rigid parts are weighted fully to the transform they hung on, so they still follow the bone. Meshes are
   `World/Generated/CH_Mesh_<key>.asset` (GUID kept between builds). Seen in stills: wings and horns sit where they
   did (`docs/shots/world/round15/enemies_01..04`, `enemies_07_thrall_horns_one_mesh.png`).
2. **Horn fix**: the horns are now part of CH_Thrall_A's one skinned mesh, so Core's material swaps (hit flash, frost,
   death fade) cover them. Verified as a still only; **not seen in a player**.
3. **Heights** at Core's scales, walk pose (`docs/import/enemy_heights.txt`): hero body head 1.64 m; skeleton 1.64;
   Thrall_A 1.59 (horns to 1.77); Thrall_B 1.59 (antlers to 2.02); Gargoyle 1.97 (wings to 2.66); Fiend 1.97;
   Witch 1.76 (horns 2.03); Captain 2.10 (2.50); undead lord 1.85 (2.21); Tyrant 2.69 (horns 3.47).
   Core's 2.1 / 2.65 / 3.7 m were T-pose bounds including antlers, wings and horns. My read: the horde is hero-sized,
   brutes a head taller, the captain taller again, the Tyrant 1.6x the hero. **No scale change needed.**
4. **Where the shadow casters come from** (`docs/import/world_shadow_casters.txt`): Cold Harrow (the scene of The
   Cinder Seat) has 342 static shadow casters, all inside the 70 m shadow distance with 4 cascades. Blackfen (the
   scene of Marrowgate, where the undead gave about 350) has 139, most of them out of range. So the scene is the
   bigger part of the gap, not only the demons.
5. **The 12 to 13 ms GPU figure is not load.** Core's own runs show 2.0 to 2.3 ms GPU at 100+ alive when the display
   ran at 165 Hz, and 11 to 13 ms when it ran at 60 Hz, undead and demons alike. Under 60 Hz vsync the timer
   includes the wait for the display. Compare before and after only at the same refresh rate.

## Half-done (code written, NOT compiled, NOT run)
These edits were made after the last Unity run. Nothing has compiled them yet; if they fail to compile they block
every agent, so compile first.
- `Assets/Gravemarch/World/Editor/WorldKit.cs`: new `MergeShadows(Transform root, string key, params Transform[] skip)`.
  Merges static, opaque shadow casters into shadow-only meshes per 40 m cell (`World/Generated/<key>_ShadowProxy_<n>.asset`,
  group `Shadows` in the scene), turns the originals' casting off, leaves alpha-clipped cards, non-static pieces and
  the `Backdrop` group alone, stops lower LODs casting.
- `BattleBuilder.Build` and `MarchBuilder.BuildT`: one line each calling it before the report is written.
- `EnemyBuilder.HeightLineUp`: row re-centred and camera moved (FOV 40 at z = -24). The still on disk
  (`enemies_05_heights_...png`) is from the old framing and cuts off the Captain, the lord and the Tyrant.
- `ConquestBuilder.cs`: new `WorldBuild.Round15c` = five battlefield builds, stills tagged `shadowcheck`,
  height line-up, shadow report, title scene and backdrop.
- **Scenes are unchanged**: the five battlefields and the title scene are as the owner approved them.
- Core's generated `GM_CH_*` prefabs are stale: they were made from the old demon prefabs. Core's generator must run
  before any build (`GMCoreBuild.Generate`, part of `PlayerR15Test`).

## Brief for Opus (in order)
1. Run `Tools\RunUnity.ps1 -Method WorldBuild.Round15c -Log docs\world_r15_f.log`. Fix any compile error first.
   Check:
   - `docs/import/battle_report.txt` and `march_report_*.txt` each have a `shadow casters: N before, M after` line.
     Target for Cold Harrow: from 342 to under 60.
   - `docs/shots/world/round15/ground_*_shadowcheck.png` against the approved `ground_*_after.png`: shadows must
     look the same (same shapes, no missing or doubled shadows). If a scene differs, drop the `MergeShadows` line
     for that builder and rebuild.
   - `enemies_05_heights_...png` shows all ten figures with the gold bar at the hero's head height.
   - `World/Renders/title_backdrop.png` shows the new ground and no stray shadow where the removed tower and
     crystals were.
2. Ask Core to regenerate and make a test build (`GMCoreBuild.PlayerR15Test` writes `Builds/Player_r15`; never
   `Build/`). Then run the before command again with `perf_after` as the folder, display at 60 Hz.
   Targets at 110 alive: shadow casters at or under 350, against 756 before (expected: about 110 demons x 1 renderer
   x cascade overlap, plus under 60 for the scene); frame rate unchanged. Report before and after side by side.
3. In that run, look at a hit on a Cinder Thrall with horns: the horns must flash and fade with the body.
4. If shadow casters are still over 350: turn shadows off on Cold Harrow props under 0.8 m tall (7 pieces) and on
   pieces farther than 45 m from the origin (63 pieces), then on dying enemies (Core's side: about 20 to 35 bodies
   were fading at any time in Core's run).
5. `Assets/Gravemarch/World/README.md`, still missing round 15. Add:
   - section 3: the `WorldBuild.Round15`, `Round15b` (demons + line-ups), `Round15c` rows; `EnemyBuilder.cs`;
   - section 4: ground detail (4096 px texture, slabs, cobbles, flecks, shared 6 m detail layer, 150 low clutter);
   - a new section on the Cinder Host: the seven prefabs, source models, palette ramp
     (`#120A0C`, `#5A1410`, `#B8301A`, `#F08A3A`), one renderer each, heights above;
   - section 7: the shadow-caster numbers before and after, and the note on the 60 Hz GPU figure;
   - section 9: drop the lines that are no longer true (one battlefield, four scenes, no figure seen).
6. Wiki: one `## [2026-11-19] apply | Gravemarch round 15 (World)` entry in
   `E:/Projects/Game-development-wiki/log.md` and a World line under round 15 in `games/gravemarch/Gravemarch.md`.

## Commands
- Demons and line-ups only: `WorldBuild.Round15b`. Battlefields, stills, title: `WorldBuild.Round15c`.
- Do not re-run `WorldBuild.Round15a`: it would overwrite the approved "before" ground stills.
