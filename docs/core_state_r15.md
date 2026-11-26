# Core state, round 15 (paused 2026-11-19 on the coordinator's PAUSE)

Staging copies of every Core file are in the session scratchpad (`scratchpad/core/{Scripts,Editor}`); all of them were
copied into `Assets/Gravemarch/Core/` before the pause, so Assets is current. Both assemblies compiled clean (Roslyn check)
after the last change. Nothing has been played or recorded yet with the round-15 code.

## Done (code in Assets, compiled)

1. **Map click-drag and wheel zoom** (owner: "the map needs to be able to be moved with click and drag").
   - New `Core/Camera/MapPan.cs`, added to the camera rig by `GM.UseMapCamera(true)`; `End()` when leaving the map.
   - Grab-the-map drag after 8 px; the view's centre is clamped to the provinces' bounds (+8%). Wheel zoom runs 0.5x to 1x of the authored view, toward the cursor.
   - A drag may start on a province tag (pans), never on other UI. `GM.SelectProvince` ignores the press that ended a drag (`MapPan.SwallowClick`).
   - Autotest: `-recordclips <dir> -mapdragclip` records `map_drag` (a scripted drag, zoom in, drag back, zoom out) and shoots `03_map_after_drag`.
2. **Never rooted while auto-attacking** (top priority).
   - `Anim.SetActionUpperLayer(mask)`: a third layer (spine, head, both arms) under the off-hand flick layer. `Anim.SetSplit(0..1)`: 0 plays the action full body (standing), 1 keeps the legs on the 8-way locomotion and plays the swing on the upper body. The base and upper clip copies stay time-synced, including hit-stop.
   - `Hero.Acting`: with auto-attack (not `-manual`, not `-legacyanim`), move input moves at 0.92x run speed during swings and casts; legs get `MoveDir`/`Move`; the swing still lands. The roll's free abort is unchanged.
   - New metrics `Hero.RootedInStrike` / `MoveInputInStrike` (time with move input while swinging, and how much of it the hero was held below 40% of run speed). Target: rooted about 0.
   - Clip set: `-clips <dir> -clipset moveattack` (36 harmless dummies; run forward, strafe, back-pedal through them; game and side views; the log line gives rooted seconds).
3. **2nd combo swing was a stab.** Measured in the editor (`GMCoreBuild.SwingShape`, in `docs/core_generate.txt`): Attack1H01 moves the hand 1.86 m forward and 0.36 m sideways (a stab). Combo is now `k_atk4, k_atk3, k_atk2` (Attack1H03: 0.66 m sideways, 0.64 m down = a slash; the arc is rolled to its measured swing). VFX's `sword_thrust` is therefore not used.
4. **Card text plain** (owner: "rank 0 to 1 ... brittle bones at 3. NO!"): no rank footers, no "Level 5 opens its evolution" teaser; evolution footer = "Replaces <ability>". **Decision: Domain rank and Dominions are retired** (`Build.Dominion` returns false): hidden rank 3/6/9 bonuses the player cannot see; Domain points are the one Domain stat. Balance not yet re-checked.
6. **Cooldowns back**: `Abilities.Cooldown01(skill)` per ability (timers for Lance/Hoarfrost/Witchmark/Spikes/Shards, swings for Cleave, kills for Harvest, recharge for Bulwark, fill for Aegis, pulse for Grave Circle); `SkillView.cooldown01` and `level` are filled by `Build.FillViews` (no contract change needed).
- Note 5, flask key: **X** on keyboard, D-pad up on gamepad (`GameInput.Glyph(Act.Flask)`).
- Note 7: rolled points, as designed (UI explains it).
- **VFX round-15 hooks** wired: `FxPool.FxKey(base, level, evolved)` (evo, then `_t3` at level 5, `_t2` at 3-4, falling back down to base); tier keys inherit the base key's scale rule; `harvest` and `sword_thrust` keep the caller's scale. Used for missile_frost, missile_hex, zone_frost, zone_hex (via ZoneFx), ward_blood (swaps when the tier changes), bone_burst (abilities and cast spikes), harvest (one effect at the feet, radius / 4, no tint, in `Abilities.OnKill` and the Skills Strike). Bulwark: `ward_iron_t2` while it holds 2 charges, swapped when the count changes. Sundering Verdict: `crack_evo`. Grave Circle: the next tier replaces the old ring at once (`ZoneFx.EndSilent`, no end flourish). All tier prefabs are pre-warmed in `GM.Prewarm`.
- New build method `GMCoreBuild.PlayerR15Test` writes `Builds/Player_r15/` (the owner's `Build/` untouched).

## In progress at the pause

- `PlayerR15Test` build (into `Builds/Player_r15/`) finished at the hard stop. Runner output: `runtime exit 0 editor exit 0 Unity OK
 [GMCoreBuild] player Succeeded, 1537.4 MB, 0 errors, scenes: Assets/Gravemarch/Core/Scenes 0  [exited with code 1]` (the trailing 0 is the count of `error CS` lines). Not yet run or checked by hand.

## Left to do (in order)

1. Clips with `Builds/Player_r15` (one at a time, no other load):
   - `powershell -File scratchpad/runexe.ps1 Builds\Player_r15 r15_moveattack -clips docs\shots\round15\clips -clipset moveattack` (check the log line: rooted seconds about 0; look at legs vs. upper body in the side view).
   - `... r15_combo -clips docs\shots\round15\clips -clipset combo` (the full combo, game and side).
   - map drag: `scratchpad/round14.ps1 Builds\Player_r15 docs\shots\round15\mapdrag -battles 1 -recordclips docs\shots\round15\clips -mapdragclip -endingsonly -holdtime 30`.
   - Make MP4s with ffmpeg (`/c/ProgramData/chocolatey/bin/ffmpeg -framerate 30 -i f_%04d.png -pix_fmt yuv420p out.mp4`).
2. Waiting on lanes: World's Cinder Host demon prefab paths (wire Cinder Host provinces to spawn them: EnemyKind models by faction), World's ground texture, UI's prefab. Then the final build into `Build/` with `GMCoreBuild.Player`.
3. Tests on the final build: the 4-province `-vsync -seed 1` run (report locked/rooted-in-strike seconds, per-battle depth, hand, pool, level, health, result, points) and the 110-alive fps check at depth 4 (`-autotestProvince marrowgate`), including the VFX top tiers (up to 8 systems each).
4. Re-check difficulty with Dominions retired and the moving swings (the hero can now kite while swinging).
5. Hub entry in `E:/Projects/Game-development-wiki/games/gravemarch/Gravemarch.md` and a `log.md` line; report to the coordinator with clip paths.

## Resumed 2026-11-19 (Opus lanes only)

- Cinder Host wired (World's 7 demons; roster per faction on Battle: Thrall horde, Brute 12% of spawns, Ember Captain,
  Ash Witch, the Tyrant as Elite champion). Domain stats on the contract (`GameState.DomainStats`, `DomainStatEach`).
- Fixed: a stack overflow (Crimson Aegis burst -> life steal -> overheal -> burst ...), seen at The Cinder Seat.
- Difficulty re-tuned for moving swings (crowd 1.4x, hp 1.35x, damage 2.4x at depth 1, horde chase speed 1.15x +4%/depth);
  skeleton pre-warm 150 -> 190.
- All tests below are on `Builds/Player_r15/`; results in the hub entry (round 15). Clips: `docs/shots/round15/mp4/`.
- Left for after the reset: the final build into `Build/` (`GMCoreBuild.Player`) once UI, World and VFX hand in;
  a 4-province rerun on it; owner's HUD option (UI).

## Queued for the final build (lead, 2026-11-19)
- VFX added `Assets/Gravemarch/FX/Runtime/GMFxWarmup.cs`. It draws every library effect off-screen twice on each Battle_* load. Skip it with `-nofxwarm`. It is UNVERIFIED: VFX may not build players.
- When you make the final build, run Marrowgate twice: `-autotestProvince marrowgate -vsync -seed 1`, once with `-nofxwarm` and once without.
  - Compare the hitch frames over 25 ms with 90+ alive, and the GPU max, against `docs/shots/round15/deep_pale/report.txt` (3 hitches; 66.8 ms; GPU max 61.2 ms).
  - Read the warm-up cost from the `[GMFxWarmup] ... in X ms` line in Player.log.
  - If the spike survives, the next suspect is the FrostSkin overlay material, which isn't on any library prefab. See `docs/vfx_state_r15.md`.

## Round 16 (Core takes over World's and VFX's hands-on work), 2026-11-19: done
- World: `WorldBuild.Round15c` run. `WorldKit.MergeShadows` merged nothing at first (it required static flags, which
  the scenes never set, and counted every Synty material as a cut-out because Synty clips alpha at queue 2450). Fixed
  in WorldKit: "static" = nothing in the parent chain animates; cut-out = transparent, foliage shader, or a texture
  with a real alpha channel; a kept-reason count in the report. Scene casters: Cold Harrow 342 -> 90, Blackfen 139 ->
  127, Cinderwick 216 -> 31, Rimewatch 122 -> 26, Vesper Abbey 227 -> 39. `shadowcheck` stills match the approved
  ground (the only differences are drifting ash particles). Height line-up shows all ten; title backdrop has the new ground.
- Demons regenerated from World's one-renderer prefabs; the generator now measures model height from the baked mesh
  (World's merged meshes carry wide renderer bounds, which would have oversized elite curse marks).
- The Cinder Seat at 110 alive, 60 Hz: shadow casters 756 -> 315; GPU 13.2 / 16.6 -> 12.6 / 14.3 ms; 0 hitches.
- Thrall horns flash and fade with the body: `docs/shots/round16/thrall_horns_sheet.png` (clip set `thrallflash`).
- GMFxWarmup: 92 effects, 48-58 ms at battle load, no errors. Marrowgate with it 3 hitches, without 5; all 33 ms
  single missed vsyncs; the earlier 61 ms GPU spike did not recur either way. Kept on.
- UI hooks (additive): `SkillView.effect`, `SkillView.maxLevel` (5), `GameEvents.SkillFired(id)`. Resource01 is still
  written (roll recharge 0-1); UI may ignore it.
- Pool: horde pre-warm 190 -> 240 (per-model share ran out once).
- Final build in `Build/` (GMCoreBuild.Player, War Belt HUD): 4-province `-vsync -seed 1`: 4 won, 0 errors, 60 fps,
  1% low 60, 0 hitches. HUD shot `docs/shots/round16/hud_warbelt_crowd100.png`.
- World README round-15 sections written.
