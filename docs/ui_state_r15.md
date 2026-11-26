# UI state, round 15 (paused 2026-11-19 for the usage limit)

## Done and built
Everything below is in `Assets/Gravemarch/UI/GMUIRoot.prefab` (built 10:31) and shot into `docs/shots/ui8/`
(52 images plus `README.txt`). Nothing has been checked in the real exe. The exe was not built.

Owner notes, part A:
1. Province panel is always at the right edge (`GMMapScreen`, `GMUIBuilderBattle.BuildMap`).
2. Reward row on the panel shows each Domain as a chip with icon, name and amount ("Iron +2", "Blood +1"), with the
   line "Points are rolled for each province, so some pay more than others." Map tag chips now show icon then amount.
3. Opening hand is titled "CHOOSE YOUR STARTING SKILL" (or "CHOOSE n STARTING SKILLS"). Each option is a row with
   icon, name and one line. The line under the list says why: "Every battle starts at level 1. More starting skills
   as you hold more provinces (2 at 5, 3 at 10)." (`GMHandOption`, `GMMapScreen.RefreshHand`).
4-5. Cards no longer show Core's footer. The foot of a card shows only the Domain name; keystones and boons have no
   foot line. Any sentence containing "rank" is dropped from subtitle and effect (`GMUIStyle.NoRanks`, `GMCard`).
6. Flask shows its key from `GameInput.Glyph(Act.Flask)` (X on keyboard); the roll shows `Glyph(Act.Dodge)` (SPACE).
7. Cooldowns: each skill slot has a dark radial sweep on its icon and a small bar under it that fills as the ability
   comes back (gold when ready). Driven by `SkillView.cooldown01` (`GMSkillSlot`).
8. Texture: banner panels and map plates are layered from kit pieces (torn-edge parchment plate, mottled patches,
   sigil watermark, crimson wash, vignette, gold rules). Cards have the same mottle and watermark.

Part B, three HUD mock-ups (not in the prefab; drawn by `GMUIBuilderHudOptions.cs`):
`docs/shots/ui8/hud_option_A.png`, `hud_option_B.png`, `hud_option_C.png`.

## Edited but NOT built yet
Three small tweaks are saved in the code and will appear on the next build:
- the mottle texture is too strong (it reads as camouflage); alpha halved in `GMUIBuilder.Cloth` and `Texture`;
- option B: the left column plate shortened to fit its list;
- option C: ability icons enlarged (84 to 112 units).
The last build attempt failed on World's editor files (`World/Editor/BattleBuilder.cs`, `MarchBuilder.cs`: "px" and
"tex" not found), not on UI code.

## Left to do
- Rebuild and re-shoot once the project compiles, then look at: a menu screen (title, pause, result), a level-up card,
  and `08_battle_hud` for the cooldown bars and key plates. None of these were inspected this round; only the map
  shot `05` and the three HUD options were.
- Wait for the owner's HUD choice, then build it into the prefab.

## Needed from Core
- A one-line description on `SkillView` for the starting-skill rows. The UI already reads a string field named
  `effect` (or `description`) by reflection; until it exists each row says "<Domain> skill".
- Card text: the rank wording comes from `Build.cs` `RankFooter` (NewSkill and SkillLevel cards), and the Rune and
  Evolution footers ("rank stays", "Needs ... rank 6"). The UI hides all footers now, so Core need not change them,
  but subtitles and effects must say what the card gives now.
- `SkillView.cooldown01` must be filled for auto-firing skills, or the sweep and bar stay at "ready".

## How to resume
`powershell -ExecutionPolicy Bypass -File Tools\RunUnity.ps1 -Method GMUIHarness.BuildAndShoot -Log docs\ui8_build.log`
(wait for no `Gravemarch.exe` first). Shots go to `docs/shots/ui8/`; the output folder is the `Out` constant in
`Assets/Gravemarch/UI/Editor/GMUIHarness.cs`.

## Queued for when the owner unpauses Fable (lead, 2026-11-19)
The owner chose HUD **option A, War Belt**, but questioned whether a row of framed squares is the right way to show automatic abilities.
- **Build War Belt with a split.**
  - Centre: what you press (Sigil R/RMB, flask X, roll SPACE). Big, framed, with key labels.
  - Either side: the always-on abilities as round sockets with no frames and no keys. Each has a cooldown sweep, a brief flash when it fires, and its level as small pips.
  - Health and XP bars stay under them.
- **Also mock up ONE alternative** for showing the automatic abilities, so the owner can compare before it goes in.
- **Apply the saved tweaks:** a softer panel texture (halve the mottle). Option C's icon size no longer matters.
- **Core inputs:** Core now fills `SkillView.cooldown01` and `level`. Core may add a per-Domain stats line to the contract; ask the lead.

## Round 16 (UI), 2026-11-19: done
- War Belt HUD is in the prefab (GMUIBuilderBattle.BuildWarBelt): framed centre with Sigil, flask (X) and roll (SPACE);
  automatic abilities as round sockets either side with a cooldown sweep, a fire flash and level pips; health and
  experience bars under them; auto-aim tag at the right end. The resource orb is gone from the HUD.
- Alternative mock-up (charge lanes): GMUIBuilder.AltAbilityLanes = true, rendered by the harness only.
- Panel mottle halved. Pause sheet shows Domain points with no milestones and no skill keys.
- Map points column reads GameState.DomainStats / DomainStatEach.
- Shots: docs/shots/ui9/ (before_* files are copies of older shots; 30 and 31 are the HUD; after_texture_* the panels).
- Not checked in the real exe. The exe was not built.

## Owner decision (2026-11-19)
War Belt with round sockets approved ("perfect"). The charge-lanes alternative is dropped; don't build it.
