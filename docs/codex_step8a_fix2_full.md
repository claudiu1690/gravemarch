# Step 8A fix 2 (Core A), main project E:\Projects\Gravemarch, branch round37

The lead's check of `Builds\Player_8A` found a BLOCKER and a small UI fix. Fix both. Do not commit (Opus commits). You
cannot run Unity: write the code plus a proof runner, and the exact commands, and Opus runs them.

## 1. Blocker: pale-blue flat shards cover the battle view
`docs\step8_proof\8a\20261129_080251\knight_sword_rimesweep\bot\04_battle_046s.png` (Cold Harrow, battle 4 setup
`-heldcount 3 -startlevel 28 -seed 41 -plan bone -autotestProvince cold_harrow -camzoom 1 -weapon sword`, 0:46, before any
technique fired): huge translucent pale-blue flat triangles cover most of the screen. Also the Gate 0 "cyan smear" at
Cold Harrow's start gate (a previous agent found `CameraOccluders` alpha-fades the north gate walls `SM_Bld_Wall_L_*`,
`Battlements`, and the Wightlight glow cards `Wightlight/Card_*` show through), and in
`docs\step8_proof\8a\20261129_083156\knight_greatsword_headsmansleap\bot\headsmansleap.png` the hero is mostly hidden by a
faded statue. Owner of the fade: `Core/Camera/CameraOccluders.cs` (round 40 commit 64b59a3 added a rescan every 2 s that
picks up props placed after the battle starts). Find the cause (which renderers: ice/crystal clusters, the Wightlight
cards, the faded material drawing back faces or losing its texture so it reads as flat pale blue, the rescan catching
huge or ground-level props, etc.: log renderer names, bounds and material/shader at the moment) and fix it so that:
tall props between the camera and the hero fade to a low alpha WITHOUT showing flat shards, inside faces or glow cards
(e.g. render the faded copy with the original texture and cull back faces, hide additive/glow card renderers outright
while their parent is faded, or keep prop types that cannot fade cleanly out of the fade and hide them instead), and the
hero is never hidden by a faded statue. Do not change the scenes or the World builders. Keep Enemies and the hero out of
the fade as today.

Proof runner (GM_DEBUG `-autotest` path; Opus runs Builds\Player_8A rebuilt by `Gravemarch.CoreEditor.GMStep8Seam.Player8A`):
a flag (e.g. `-fadeshots <dir>`) that takes player shots at given battle times (`0:46` in the setup above, plus the start
gate in the first seconds of a Cold Harrow battle, plus one from Vesper Abbey or the Pale Keep with tall props) and logs
`[Fade]` lines (what is faded now, how). Also make the same flags usable on the round 40 build
`E:\Projects\Gravemarch_lanes\inventory\Builds\Player_step8_seam\Gravemarch.exe` if possible (it is commit 64b59a3, the
code that is in the owner's Build\ today) so Opus can tell the lead whether Build\ has the problem; if that build cannot
take a new flag, give Opus the plain autotest arguments that reach the same spot and time there.

## 2. Small: tooltip line at 1280x720
`docs\step8_proof\8a\20261129_080925\inventory_1280\rarity_2.png`: the hover tip's line "Damage +6% -> none" runs into the
arrow icon. Give the value text room before the arrow, or shorten "none" to "0" ("+6% -> 0"). Inventory files
(`UI/Scripts/GMItemTip.cs`, `GMItemCard.cs`, `UI/Editor/GMUIBuilderGear.cs`). Recheck uses the Inventory runner at 1280.

Write `docs/step8a_fix2_notes.md` and `docs/step8a_fix2_commands.md`, then stop.
## Standing rules (verbatim from docs/briefs/r38_round.md and step8_build.md section 8; Codex sees no CLAUDE.md)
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
- UI rule (owner): reuse the existing component art (the Synty INTERFACE Dark Fantasy sprites, frames, plates and
  buttons the B2 map and round 37 HUD use); no flat colour fills; no drawn stand-ins; text fits at 1920x1080 and
  1280x720; side-by-side shots with the current UI for every UI change.
- Step 8 additions: Domain colours are Hex violet, Frost ice blue, Bone ivory and grave-green, Blood dark wine (never
  bright red). No rank numbers and no "at rank 3" lines on cards: a card says what you get now. Every owner-visible
  result is proved with player-build shots or video. No AI-made characters or animation. Pack files are never edited:
  copy, then change the copy. In the Inventory a colour on a box or on an item's name means rarity (Common white, Rare
  blue, Epic purple, Ancient ember gold with its crown above Epic, Set green); a Domain's colour appears only on the
  tooltip's Domain line. The gear screen is called "Inventory" wherever the player reads its name.
- Lead changes to the brief (2026-11-28, final): NO whirlwind (no whirlwind test render, no whirlwind skill; Red Harvest
  stays the spin). Ancient stays ember gold with its crown above Epic. The Knight-Marshal ships 12 own skills, the
  Sorcerer 8.
- Machine limits: at most ONE Unity instance and ONE game window at a time across all copies. You (Codex) cannot run
  Unity from your sandbox anyway: Opus runs it for you.
- Git: only `main` and `round37` exist. Never push, never create a branch, never commit (Opus commits). Commit-worthy
  files are code and docs only: no pack assets, no screenshots, no media (the repo is PUBLIC).
- Generated files (scenes, prefabs, `GMCoreLibrary`, `GMGearLooks`, `GMSoundBank`, `UI/GMUIRoot.prefab`) are rebuilt by
  editor scripts; never hand-edit them.

## How this works
- You cannot run Unity. Opus runs Unity for you and reads logs and shots. So: write the code AND the proof runners
  (editor methods and/or `-autotest` bot paths that write plain log lines and PNG shots), then write
  `docs/step8_<lane>_commands.md` in this copy listing the exact PowerShell commands Opus must run (RunUnity.ps1 calls
  with `-Method`, player builds to `Builds\Player_step8_<lane>\Gravemarch.exe` inside this copy, player launches with
  their arguments, `-savedir` and `-logFile` inside this copy), in order, with the log lines or files each should
  produce and the pass numbers to check. Opus resumes you with the results. Keep commands non-interactive.
- Shots and proof output go under `docs\step8_proof\<lane>\` in this copy (Opus moves what matters). Player-build shots
  at 1920x1080 unless a size is named.
- Read the code before changing it. `Core/Contracts/GameContract.cs` is read-only for lanes (Core A owns it). If you
  need a change in a file you do not own, stop and write the exact lines into your report instead.
