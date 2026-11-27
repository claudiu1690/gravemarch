# Codex brief: Gravemarch round 38, Combat and map lane (owner notes 2, 6, 8)

You work in the lane copy `E:\Projects\Gravemarch_lanes\carry` (git branch `lane/r38-combat`, made from `round38`).
Gravemarch is the owner's Steam PC dark-fantasy horde roguelite, Unity 6000.6.5f1 URP.
Claude Code (Opus Core A) runs Unity, the player builds and the player runs for you, and makes the commits. You cannot
run Unity from your sandbox (licence exit 198): do not try. Write the code, the editor entry points and the PowerShell
runner scripts; Core A runs them and sends you the logs and screenshots.

## Standing rules (verbatim from docs/briefs/r38_round.md; mandatory)
- Unity 6000.6.5f1 URP. Unity only through `Tools/RunUnity.ps1` (in a lane copy: the copy's own script with
  `-projectPath` set to the copy), one Unity per copy, `-logFile` inside that copy.
- Never build or launch while `Gravemarch.exe` runs from `E:\Projects\Gravemarch\Build\` or `Build_previous\`.
- Test runs: `-savedir` inside the copy, never the owner's LocalLow save. Never send keys or clicks to other windows.
- No junctions or symlinks; nothing written outside the copy. Debug/proof code must not build paths with
  `Application.dataPath + "../../.."` (it escapes the project when run from `Build\`).
- Delete nothing you didn't create; list a folder before removing it; absolute paths only.
- Owned assets only (Gamemaster Pro Sound Collection for sounds). Serious tone, never grey. Red only for
  elites/captains/bosses/Lords, magenta only for the enrage, pale gold for lit ground. Plain in-game text, every
  control labelled, no "Host".
- Do not run the old World builders (`BattleBuilder`, `HeathBuilder`, `MarchBuilder`, `TerraceBuilder`).

Extra: all proof/debug flags you add must be GM_DEBUG-only (like the existing `AutoPilot.cs` flags) and write only under
the `-savedir` / `-autotest` folder passed on the command line. Proof shots go to
`E:\Projects\Gravemarch_lanes\carry\docs\shots\round38\combat\...`.

## Two phases
- **Phase 1 (this run): proof tooling only, no fixes, no change to gameplay, UI or the field.** Write the three GM_DEBUG
  proof flags and three runners below (finisher frames, `-letdie` real loss + map captures, Redwater Gate edge shots) and
  the editor entry point (with a second method `PlayerBefore` building to `Builds/Player_r38_combat_before/Gravemarch.exe`).
  Read the code for all three notes and write your best reading of each cause into the state doc. Then stop and report.
  Core A builds the "before" player and runs the three runners on it.
- **Phase 2 (after Core A sends the before shots and logs, via `codex exec resume`):** the fixes, then the after runs.

## Note 2: the mace finisher texture break
Owner: "on the last swing with a mace, the textures brake on the character. this is new. fix it". New since round 37.
Round 37 suspects (the lead's list; do not guess, prove): the removed rim pass in `Core/Scripts/BodyLight.cs` (round 37
removed the additive edge glow; check what replaced the material/pass setup and whether the finisher path still swaps
or adds a material), the finisher VFX (`Hero.cs` finisher/heavy branch around `FxPool.Play("slash_big")`, `WeaponFx`,
the mace finisher's ground ring in `Weapons.cs`: `finisher`, `k_atk5`, `ring = 1.6f`), a material swap/flash on the
finisher (hit flash, MaterialPropertyBlock, hit-stop, camera shake/zoom), or the HUD life change in
`Hero.ResetForBattle` (round 37 step 6 commit 7deaaaf). Also check the mace's own model/LOD/gear look
(`GMGearLooks.asset`, weapon mount) during the k_atk5 clip.
- Add a GM_DEBUG proof flag (e.g. `-finishershots <n>`) that, in a real player battle with a mace equipped, captures
  consecutive game-camera frames (HUD hidden) from the start of the finisher swing to ~0.3 s after its hit, close on the
  hero, plus the same for light swing 1 for comparison. Also log, per captured frame, the hero renderers' materials /
  shader names / keywords / property-block state, so the cause can be read from the log.
- Write `docs/shots/round38/combat/run_finisher.ps1` (`-Exe`, `-Tag before|after`) that runs it in a visible
  1600x900 window with a mace (see `-gear` / `-plan` / `-swapweapon` handling in `AutoPilot.cs`; the owned maces are in
  the gear/weapon tables, e.g. `ossuary_mace`).
- Core A will run it first on a player of this branch's tip BEFORE your fix (the "before" shots), then after.
- Fix the cause. Proof: before/after frames of the same swing.

## Note 6: a real loss, then an unmissable result on the map
Owner: "losing a battle sends you back with none of that battle's levels and adds skulls to bordering provinces; - this
doesn't work.. i seen a extremely breif red highlight on the one that i lost to.. but nothing else.."
Rules (keep them as designed; do not change the rule): a loss returns to the map with the level rolled back to the
level you entered the battle with (none of that battle's levels or cards kept). Every bordering, unheld province of the
same Domain as the lost province gains one skull (cap 2). 1 skull = one more captain in that battle; 2 skulls = also two
elites at 5:15 (see `Core/Scripts/CampaignRules.cs` `LoseProvince`, `BattleRules.cs`, `Carry.cs`
`BeginBattleCarry`/`RevertBattleCarry`, `GM.cs` settlement, `UI/Scripts/GMRuleMarkers.cs` map badges and the 2.6 s
flash/drop, `GMMapScreen.cs`, `GMProvinceTag.cs`, `Core/Camera/MapPan.cs`).
- Add a GM_DEBUG `-letdie` bot mode: the autotest bot stops attacking, casting and drinking flasks and stands still (or
  walks into enemies) so the hero REALLY dies from enemy damage through the normal death path. No forced-loss clock, no
  `-loseat`. Write `docs/shots/round38/combat/run_loss.ps1` that plays a fresh conquest (normal new save, no
  `-startlevel`/`-heldcount` overrides) where the bot wins battle 1 normally, then in battle 2 picks a province and lets
  the hero die, then captures the map: right after the result screen, during the flash, after 5 s and after 15 s, plus
  the lost province's and each skulled province's tag/hover. Log entry level, peak level, level after the loss, and
  `LoseProvince`'s border line. If the chosen province has no bordering unheld same-Domain province, also run one that
  has.
- Report what actually happens to the rollback and the skulls in the player, and fix whatever is broken.
- Make the result obvious on the map after a loss:
  - a clear result panel when the map opens after a loss (plain words): "Defeat at <province>." "Level back to N."
    Then one line per province that gained a skull: "<Province> gained a skull (now 1/2): one more captain will join
    that battle." / "(now 2/2): one more captain, and two elites at 5:15." The panel stays until the player closes it
    with a labelled button. Use the game's existing UI style (`GMUIStyle`, existing panel prefabs/builders in
    `UI/Editor/GMUIBuilder*.cs`); red only on the skull marks (skulls belong to elites/captains), never grey panels.
  - skull badges that stay visible on the map on every skulled province (not only during the flash), readable at the
    normal map zoom, with a hover/click tip saying what the skull means.
  - if no province qualified: a plain line, e.g. "No bordering <Domain> province, so no province gained a skull."
- If the code only gives skulls in cases the owner rarely hits (for example the lost province's neighbours are almost
  never the same Domain, or are usually already held), report that with numbers from the real map seeds (how often a
  loss on battle 1-5 qualifies); don't change the rule.
- Proof: shots of the map after a real loss in the player (panel, badges after 15 s, hover tip), and the log lines.

## Note 8: Redwater Gate ground edge
Owner: "redwater gate is fine but there's no textures if i turn back from where i start.. it's just ..the textures end".
The field is built by `Gravemarch.WorldEditor.R37Gate.Build()` (`Assets/Gravemarch/World/Editor/R37Gate*.cs`; read
`docs/gate_state_r37.md`). The road runs +Z for 230 m from HeroStart; ground and dressing stop not far behind the start
(the verge table lists only "-40 to 0").
- Extend the ground (same painted earth/road finishes, no new look) and the dressing (camp tents, pickets, rubble,
  rock skyline, fog/sky already there) behind the start and outwards along both sides, so that no ground edge, void or
  sky-below-horizon is visible from anywhere the hero can stand (incl. behind the start, the shoulders and both side
  rails, the courtyard and keep end) at the game's camera angles and its maximum zoom-out. Keep the collision rails, the
  ambush reachability, the luminance check and the report checks passing; keep triangle growth modest (report it).
- Add a GM_DEBUG proof flag (e.g. `-edgeshots`) that, in the player on Redwater Gate, places the hero at the start and
  at the farthest standable points (behind the start, each side rail at 4-5 points along the road, the keep end) and
  captures the game camera at normal and maximum zoom, looking back where the camera can turn (if the camera has a
  fixed yaw, also capture with the hero walking back toward -Z so the view shows what the owner saw). Runner:
  `docs/shots/round38/combat/run_edges.ps1`.
- Core A runs `R37Gate.Build()` then the player build, then the runner. Before shots first (current field), after your
  change.

## Editor entry points
Add `Gravemarch.CoreEditor.GMCombatR38.Player` (new file `Assets/Gravemarch/Core/Editor/GMCombatR38.cs`): runs
`Gravemarch.WorldEditor.R37Gate.Build()`, `GMUIPrefabCheck.Run()` (if your UI change touches prefabs, and any UI builder
you need), then `GMCoreBuild.BuildExe(false, "Builds/Player_r38_combat/Gravemarch.exe")` (relative to this copy).
Generated content that is git-ignored must come back by running an editor script (store packs and their bakes are
never committed).

## Report
Write `docs/combat_state_r38.md`: for each note the cause found with evidence, the fix (files), the runners and their
flags, and exactly what Core A must run. Keep it short and exact.

You are called by Claude Code on the owner's behalf. Do not commit, push, merge or touch git (you cannot write `.git`).
Do not run Unity or the player. Do not edit anything outside `E:\Projects\Gravemarch_lanes\carry`. When done, reply with
a short summary: files changed, what Core A must run, and anything you could not do.
