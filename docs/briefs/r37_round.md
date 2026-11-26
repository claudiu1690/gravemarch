# Round 37: review fixes, then roadmap step 6 "Progression that carries" (lead, 2026-11-26)

Owner: "we're going to go to step 6 but first fix the review tickets. on step 6 skip the test build the whole step.
but we're going to work on a different branch. let's keep this branch as is ... use codex as much as you can".

- Review tickets: `docs/briefs/r37_owner_review.md` (8 notes on round 36).
- Step 6 spec: `docs/briefs/progression_design.md` (Fable, agreed), sections 1–4, 7, 8 and 14; roadmap step 6 in
  `docs/plan/plan.json`. **Skip "the cheapest test"**: build the whole step.
- Step 7 items (quiet openings, no Hold timer, crowd tables, introductions, variety) are NOT this round.

## Git (new this round)
- `main` stays exactly as it is (round 36). All round 37 work lands on branch **`round37`** in `E:\Projects\Gravemarch`.
- Lane copies work on their own local branch `lane/<name>` and may commit there. **Never push, never touch `main`.**
- Only the lead pushes, when the owner asks.
- `.gitignore` keeps store packs and everything baked from them out of git, so anything a lane generates must be
  reproducible by an editor script. Core A re-runs those scripts after merging.

## Workflow (owner's yes, 2026-11-26)
1. **Per-lane project copies.** Big lanes get their own full copy at `E:\Projects\Gravemarch_lanes\<name>`
   (robocopy of the whole project incl. Library, ignored store packs and .git; minus Build/, Build_previous/, Builds/,
   docs\shots). Each copy runs its own Unity, so lanes never queue for one Unity or break each other's compiles.
   The PC has 64 GB RAM and ~210 GB free on E:. Keep at most 4 copies at once.
2. **Two build speeds.** Quick fixes reach `Build/` as soon as they're proven (fast build). Step 6 ships as one later
   build when it's whole.
3. **Reviews in the editor.** Review passes use editor renders and play-mode captures. Each lane makes one player
   build at the end for its proof.
4. **Rolling integration.** Core A merges each lane into `round37` (in the main project) as soon as it reports,
   compiles, and runs its proofs.

## Standing rules (copy into every Codex brief: Codex sees no CLAUDE.md)
- Unity 6000.6.5f1 URP. Unity only through `Tools/RunUnity.ps1` (in a lane copy, run the copy's own script with
  `-projectPath` set to the copy), one Unity per copy, `-logFile` inside that copy.
- Never build or launch while `Gravemarch.exe` runs from `E:\Projects\Gravemarch\Build\` or `Build_previous\`.
  Only Core A writes `Build/`, after the lead's go.
- Test runs: `-savedir` inside the copy, never the owner's LocalLow save. Never send keys or clicks to other windows.
- **No junctions or symlinks**, and nothing written outside the copy (Codex: not to `D:\Codex\outputs`).
- Delete nothing you didn't create; list a folder before removing it; absolute paths only.
- Owned assets only. Serious tone, never grey. Red only for elites/captains/bosses/Lords, magenta only for the
  enrage, pale gold for lit ground. Plain in-game text, every control labelled, no "Host".
- Do not run the old World builders (`BattleBuilder`, `HeathBuilder`, `MarchBuilder`, `TerraceBuilder`).

## Lanes
### Quick fixes (fast build)
- **Codex Sound** (notes 1–3), copy `quick`:
  - One click and one hover sound for every menu button.
  - The same one hover sound for everything on the conquest map.
  - The mix: battle music audible in the Pale Keep (give music its own reserved voice that the 24-voice limit can't
    take, check ducking); enemy grunts/voices, footsteps and weapon sounds down; skills and Sigils up.
  - Proof: `-soundlog` battles incl. the Pale Keep, plus a sound video.
- **Codex Combat** (notes 4, 6, 7), copy `quick`:
  - Remove the edge glow (the rim pass in `BodyLight.cs`), keeping the body lights and the self-light.
  - The hero's auto-attack/auto-aim prefers the Pale Regent when he's within range.
  - Lower the Regent's health to the number in Fable's `r37_regent_health.md`.
  - Proof: a Pale Keep bot win with a time-to-kill, plus shots.

### Fable (design only)
- `docs/briefs/r37_battlefield_options.md`: 2–3 replacements for Redwater Ford, for the owner to pick (note 8).
- `docs/briefs/r37_regent_health.md` (short): the Regent's health on Night tier, and how it scales per tier, in line
  with `progression_design.md` §8.

### Step 6 (one later build), each in its own copy
- **Codex Carry** (copy `carry`): level and every card carry through the conquest, and the opening-hand screen goes.
  Picks per battle front-loaded (12, 8, 7, 6, 6, then 5, 4, 3; 96 a conquest), deeper enemies give more XP. Six skill
  slots with no replacing, and new skills only from Domains you hold points in. Owns the leveling, card and
  skill-slot code and the save fields for them.
- **Codex Domains** (copy `domains`):
  - Domain bonuses at 3, 6 and 9 points switched back on and shown on the map and the Build Sheet; all 12 reachable.
  - Iron becomes the Knight-Marshal's own kit: four Domains on the map (Frost, Hex, Blood, Bone), with Iron
    provinces, Lords and gear points re-assigned.
  - Owns Domain code, `ConquestMap.cs`, `GMMapScreen.cs`, the Build Sheet UI and the province/Lord tables in
    `Campaign.cs` (Domain fields only).
- **Codex Rules** (copy `rules`):
  - Shrines give a battle-only gift (1 of 3 from about 8), shown as an icon by the health bar; no build card.
  - Losing: back to the map, keeping none of that battle's levels; bordering same-Domain provinces gain a skull (1 =
    one more captain, 2 = also elites at 5:15).
  - The Regent's strength fixed per tier. Provinces next to Home are never Lords or Arenas. The first gear piece
    comes from the vault.
  - Lords tuned by provinces held; the Arena wave table and March XP re-tuned for a carried level.
  - Owns the shrine, defeat/result, gear-vault and Lord/Arena tuning code and the rest of `Campaign.cs`.
- Overlaps: where two lanes must touch one file, keep edits minimal and additive and note them. Core A resolves the
  merge.

### Opus Core A (main project, branch `round37`)
- Make the lane copies, merge each lane as it reports, compile, run its proofs and the full smoke.
- Fast build of the quick fixes to `Build/` after the lead's go: mirror `Build/` → `Build_previous/` first.
- Step 6 build after the lead's go.

### After the owner picks a battlefield
- **Codex Field** (copy `quick` or a new one) builds it.
