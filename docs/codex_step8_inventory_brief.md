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
