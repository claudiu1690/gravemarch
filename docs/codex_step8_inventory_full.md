# Step 8, lane INVENTORY (copy E:\Projects\Gravemarch_lanes\inventory, branch round37)

You build section 7A of `docs/briefs/step8_build.md` (Fable's build brief): the Armoury redesigned as the Inventory.
Read the whole brief once (sections 1, 2, 7A, 8 and 11 at least) and the seam commit (`git log -3`;
`docs/step8_seam_notes.md`). The seam already renamed the map and pause buttons to "Inventory" and added an empty
`UI/Scripts/GMItemTip.cs`.

## Files you own
`UI/Scripts/GMArmoury.cs`, `GMItemTile.cs`, `GMItemTip.cs`, `GMItemCard.cs`, `GMGear.cs`, `GMSpoils.cs`,
`GMSpoilsSlot.cs`, `GMPickupNotice.cs`, `GMPreviewFit.cs`, `UI/Editor/GMUIBuilderGear.cs`; new proof files
`Core/Scripts/AutoPilotStep8Inventory.cs`, `Core/Editor/GMStep8Inventory.cs`, `Tools/Step8Inventory*.ps1`.
Do NOT touch `Gear.cs`, `GearTable.cs`, `HeroPreview.cs` (Sorcerer lane), `GMSkillTip.cs` and the card files (Look),
`GMUIRoot.cs` (Select), the map screen files, `GameContract.cs`, anything else in `Core/`, `FX/` or `Audio/`. If you
need something from those (e.g. a test item of Set rarity, a sort key), write the exact lines into your report.

## What to build (7A.2 items 1 to 7, 7A.3, 7A.4; all of it)
- The name "Inventory" on the screen's title (and anywhere this lane's files print the screen's name). The province
  site "Armoury" keeps its name.
- No background: the whole `Panel_Armoury` cloth, frame and crest rail go; no veil replaces them; the map or paused
  battle shows behind. Text never sits bare: title, headings, Grave-iron count and the read-only line sit on the
  `SPR_DarkFantasyMenus_Box_01` plate with the bronze rim (as the stat chips); every box keeps its dark plate and
  frame; the hero stands on the soft dark glow `SPR_DarkFantasyMenus_FX_Glow_01`; an unseen full-screen layer takes
  the pointer so the map neither reacts nor shows its own tooltips.
- Smaller boxes: stash boxes 176 canvas units (canvas 3840x2160), twelve in six columns of two rows at pitch 192;
  sockets 132. If unreadable at 1280x720, go to 192 and say so. Render the candidate small frame
  `SPR_DarkFantasy_Frame_Box_Small_01` (+ `_Background`) beside the Medium frame at 176 and keep the one that reads
  better at 59 px; say which.
- By rarity: stash always sorted Set, Ancient, Epic, Rare, Common; inside a rarity by slot (Weapon, Armour, Helm,
  Gloves, Boots, Trinket) then by name. Heading "STASH, 7 OF 12, BEST FIRST". New pieces keep the "New" stamp. The
  seven slot buttons stay, behind the label "Show".
- Rarity words and colours (in `GMGear.RarityNames` only; core names and flags unchanged): Common `#FFF6E4` (was Worn),
  Rare `#5C8AFF` (Tempered), Epic `#D070F5` (Lordly), Ancient `#F2B040` with its crown, above Epic (unchanged), Set
  `#7BD650` (built now, shown on a test item only). The colour goes on the item's name wherever this lane prints one
  (tooltip, Spoils cards, pickup notice) and on the box edge (frame tinted); Epic, Ancient and Set boxes get a soft
  tinted low-alpha glow behind the frame. Rarity pips leave the boxes; the frame shape still changes with rarity.
- The rule that keeps rarity and Domain apart: box back plates lose their Domain tint (all dark oak `#2A1A0C`); the
  Domain mark in the corner is drawn in parchment; the Domain colour shows only on the tooltip's Domain line.
- Stats on hover: the two fixed cards go. Pointing at a box (or reaching it with keyboard or pad) opens `GMItemTip`
  beside it (never under the pointer, always wholly on screen at both sizes, including the last column and lowest
  socket): name in rarity colour; rarity word and slot ("Epic helm"); the type line; the Domain line; stat lines with
  labels, values and arrows vs the worn piece; the relic box; the "Better" mark; for a stash piece a second tooltip
  "WORN NOW" (or "NOTHING WORN AS HELM"); foot line "Click to choose". 590 wide, text 32 to 52 units. Frame:
  `SPR_HUD_DarkFantasy_Tooltip_01` tinted (render it; if its outline does not read, use the fallback in 7A.3).
  Clicking still chooses for Equip, Take off, Salvage (hold), Temper (unchanged, with their cost words); Temper's
  preview shows as two tooltips ("AFTER TEMPERING" beside "NOW") pinned beside the chosen box until confirmed or
  another box is clicked. "YOUR STATS" stays with "now -> next" for the piece under the pointer.
- Text and labels of 7A.4; test with the longest strings named there.
- The Inventory must work with whichever hero is current (`HeroKit.Current`); the Sorcerer's worn set arrives with the
  Sorcerer lane: read worn pieces only through what `Gear` exposes today; Core A wires the Sorcerer's set later.

## Proofs (7A "Proofs") and their runners
Player-build proof paths (no harness shots for the owner's side-by-side): before/after at 1920x1080 and 1280x720 for
each state listed (opened from the map with a full stash; pointer on a stash box with both tooltips; pointer on a worn
socket; a relic; the Temper preview; opened from pause in a battle; read-only). The "before" shots must come from the
OLD screen: write the runner so it can run against a build of the commit before your work (Opus builds that). Then:
readable over the brightest map view, the darkest, and a paused act 3 battle; the rarity row (Common, Rare, Epic,
Ancient, Set test item) beside a Frost item, a Hex item, the Better mark and a Bone effect; a twelve-piece mixed stash
with its sorted order in the log; component-art side by side; pointer/keyboard/pad checks logged; Equip/Take
off/Salvage/Temper regression through `GearSwapTest`; the Spoils screen and pickup notice with coloured names.
Shots under `docs\step8_proof\inventory\` in this copy.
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

## Note from Opus
A player build of the commit BEFORE step 8 (the old Armoury screen, round 40, commit 64b59a3, GM_DEBUG autotest paths included) already exists in this copy at `Builds\Player_step8_seam\Gravemarch.exe` (it also contains the seam proof driver `-seamshots`). Use it for every "before" shot: your runner must drive the old screen only through flags/paths that exist in that old build (read the old code with `git show 64b59a3:<path>`), or, if that is impossible, write a small before-only driver and say so; Opus can rebuild the old commit in a scratch state if needed. Do not overwrite that build folder.
