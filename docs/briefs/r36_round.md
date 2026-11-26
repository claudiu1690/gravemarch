# Round 36: the owner's round 35 review (lead, 2026-11-26)

Owner notes: `docs/briefs/r36_owner_review.md` (12 notes). Owner: "delegate as much tasks to codex as you can to make
this faster". The characters (Knight, Sorcerer, picker) move to round 37. Round 36's build also ships the rain ending
default (already in `RegentEnding.cs`).

## Standing rules (every lane)
As in `docs/briefs/r34_round.md` ("Standing rules") and `docs/briefs/r35_round.md`, in short:
- `E:\Projects\Gravemarch`, Unity 6000.6.5f1 URP, Steam PC. Not git; never commit. Back up every file you edit first
  (scratchpad, `<lane>-r36-*` names).
- Unity only through `Tools/RunUnity.ps1`; one Unity at a time (if busy or a compile fails on another lane's
  half-written file, wait and retry). Always `-logFile` inside the project.
- Never build or launch while `Gravemarch.exe` runs from `Build/` or `Build_previous/` (the owner plays there). Only Opus
  Core A writes `Build/`, after the lead's go. Lane players: `Builds/Player_r36_<lane>`.
- Test runs: `-savedir` inside the project, never the owner's LocalLow save. Never send keys or clicks to other windows.
  One test exe at a time; stop your own.
- Owned assets only (Synty Dark Fantasy / Dark Fortress / Fantasy Rivals / Sidekick kits, owned animation packs,
  the Gamemaster sound pack). No AI-made characters.
- Serious tone, never grey. Red only for elites/captains/bosses/Lords; magenta only for the enrage; pale gold for lit
  ground. Plain in-game text, every control labelled, no "Host" in player text.
- Do NOT run the old World builders (`BattleBuilder`, `HeathBuilder`, `MarchBuilder`, `TerraceBuilder`): they wipe the
  round 35 scenery polish (`R35Scenery*`). Redwater Ford: `R35FieldFord.Build`; Cinder Seat: leave as is (owner: ok).
- Proof = player-build shots the lane looked at itself, under `docs/shots/round36/<lane>/`; write-up
  `docs/<lane>_state_r36.md`.

## How Codex lanes work
A Claude dispatcher writes the brief (`<scratchpad>/<lane>-r36-brief.md`, standing rules copied in: Codex sees no
CLAUDE.md), runs
`codex --search exec -m gpt-6.2-astra -s workspace-write --skip-git-repo-check --color never -C "E:\Projects\Gravemarch" -o <scratchpad>/<lane>-r36-last.md - < <scratchpad>/<lane>-r36-brief.md`
(prefix `PATH="/c/Users/claud/AppData/Local/nvm/v22.12.0:$PATH"` if `codex` is not found), resumes the same Codex thread
for review passes with `-i <png>` renders, and itself runs Unity (Codex's sandbox can't). Scratchpad:
`C:\Users\claud\AppData\Local\Temp\claude\9acf423caba1c5fa\289cce6b-16d8-4538-9f95-8f9ea396ce10\scratchpad`.
Check what Codex changed (no git: back up files first, compare after). Report to the lead with SendMessage.

## Lanes and file ownership
- **Fable (design only)**: `docs/briefs/r36_*` design docs listed in its prompt. No code.
- **Codex Feel** (notes 3, 6): the roll, the Arena next-wave banner. Owns the hero movement/roll code (`Hero*.cs`,
  `Abilities*.cs` roll parts), `BattleArena.cs` (banner call only), the banner UI it uses.
- **Codex Ending** (note 12): owns `RegentEnding*.cs`, `RegentEnding*.shader`, `GMMapScreen.cs`, `GMResultScreen.cs`,
  `World/ConquestMap.cs`. Resume Codex session `01a21444-f0d7-7891-af80-8c01343161a6`. Rain variant is the one that
  ships; keep zoom working.
- **Codex Ground** (notes 7, 8): Vesper Abbey grass and Cinderwick ground. Owns `World/Editor/R35Scenery*.cs` /
  `R36Ground*.cs` and `World/Generated/R35Scenery/**` for those two fields. Resume Codex session
  `01a21446-12cc-78a2-b9dd-45253612bf48`.
- **Codex Ford** (notes 1, 2, after Fable's Ford note): owns `World/Editor/R35Field*.cs`, `Battle_RedwaterFord.unity`.
  Resume session `01a21443-b614-7d83-98a0-3d30a309556e`.
- **Codex Keep / Regent / Anim / Light** (notes 9, 10, 11b, 5): start after Fable's briefs, lead assigns.
- **Opus Core A**: enemy-look screenshots now (note 11a); renders of the lighting options for the owner (note 5);
  integration, `Builds/Player_r36_test`, proofs, final build after the lead's go.

## Next round's workflow (owner's yes, 2026-11-26)
From round 37: (1) per-lane project copies for big lanes (3–4 at once), (2) two build speeds (quick fixes ship within
hours, big visual work later), (3) review passes in the editor, one player build per lane at the end, (4) Core A
merges each lane as it reports.
