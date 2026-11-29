# Step 8: operating notes for Opus lane agents (Core A, 2026-11-28)

Codex hit its usage limit (until 5 Dec): Opus agents now write the lane code. Read `docs/codex_step8_rules.md`
(standing rules; they apply to you) and `docs/briefs/step8_build.md` (the build brief, with the owner's answers at the end).

Lead's changes and rulings (final):
- No whirlwind. Ancient rarity stays ember gold with its crown above Epic. The Knight-Marshal ships 11 own skills
  (Onslaught is left out after Gate 0; main commit b07f0da removed its SkillDef), the Sorcerer 8.
- Knight clips: Rime Sweep w_gs_turn (both); Shatterblow t_shatter (1H) / k_atk2h (GS); Marking Thrust k_atk1 (1H) /
  w_sword_thrust (GS); Headsman's Leap t_leap (1H) / w_mace_slam (GS), travel by code, landing FX burst_hex + crack, no
  slash; Rending Flurry h_thrust (1H) / t_flurry_gs (GS); Bonebreaker t_kick (both, plants 0.3 s); Grave Quake k_atk5 (1H)
  / w_axe_hew (GS); Rime Stomp t_stomp_hop (both); Dooming Blow t_pommel started after its guard (1H; t_punch backup if
  weak in battle) / w_mace_slam (GS); War Cry t_cry_c (Menacing enter+exit), upper body, legs keep moving.
- Sorcerer: outfit 03, hood up; staff Dark Fantasy SM_Wep_Staff_01; idle s_idle_cast; bolt k_c_bolt; ray
  k_c_ray_load/k_c_ray_cast; Red Tide k_c_omni; glyph k_c_ground. Hide the crook on his back if it is a separate
  part/attachment (if baked into the outfit, keep it and say so). Roll: the staff lying flat 0.2 s is accepted; fix only
  if cheap (hide or reparent during the roll).
- Look picks: teal bolt as rendered; Slash Blue for Rime Sweep; Prick 2 for Marking Thrust and Dooming Blow; Beam Blue
  (wine) for Blood Ray; fallbacks burst_frost (Shatterblow shatter), mace_ring (Grave Quake ring), zone_hex (glyph set);
  War Cry aura left out; Red Tide push = the Harvest ring; War Cry ring and Undertow pull = a darker-backed wine ring
  built from the Sigil set (copies in FX/Step8). Never magenta outside the enrage.

Machine rules (owner): at most TWO Unity instances machine-wide and ONE game window.
- Unity only through the copy's `Tools\RunUnity.ps1` (`-projectPath <copy>`, `-Log`/`-SaveDir` relative inside the copy).
  It waits on a machine-wide semaphore of two and checks free RAM; waiting is normal (other lanes).
- Any script that launches Gravemarch.exe must run under the copy's `Tools\MachineLock.ps1 -Script <script>` (one
  game-window mutex). Lane scripts must not refuse because another Unity is running; only a running Gravemarch.exe
  blocks a player launch. Never hoard semaphore permits.
- Never build or launch while Gravemarch.exe runs from E:\Projects\Gravemarch\Build\ or Build_previous\. `-savedir`
  inside the copy, never the owner's LocalLow save. Never send keys or clicks to other windows. No junctions or
  symlinks, nothing written outside the copy. Delete nothing you did not create (list before removing).
- Do not edit Tools\RunUnity.ps1 or Tools\MachineLock.ps1. Long runs: run_in_background and wait for the notice.
- Build cadence: compile + quick editor/batch test per change; tune at 3x speed, one normal-speed final run. No
  extra player builds beyond what your proofs need.

Git: work on `round37` in your copy only; never push, never branch. When your lane's step is done and proven,
commit your own code and docs only (no generated scenes/prefabs/GMCoreLibrary/GMGearLooks/GMSoundBank/GMUIRoot
unless your lane owns that generator change and Core A asked; no screenshots, media, pack assets: the repo is
PUBLIC). End the commit message with the line `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
Keep proof media under `docs\step8_proof\<lane>\` in your copy (it is untracked) and list every folder you made.
