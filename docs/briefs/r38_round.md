# Round 38: the owner's round 37 review, before step 7 (lead, 2026-11-27)

Owner: "review first, go". Notes: `docs/briefs/r38_owner_review.md` (9 notes). Step 7 is NOT built this round;
Fable writes its design while the fixes are built.

## Git
- Owner (2026-11-27): "we're building on the same branch ... we have main and the 2nd branch. thats it".
  All work lands on **`round37`** (the one working branch). `main` stays at round 36. No other branches anywhere:
  lane copies work on their own `round37` checkout; Core A merges with `git fetch <copy> round37` + `git merge
  FETCH_HEAD`. Never push, never touch `main`.

## Workflow (as round 37)
Per-lane project copies under `E:\Projects\Gravemarch_lanes\` (reset to `round38` first), Codex
(gpt-6.2-astra) writes the code, an Opus dispatcher runs Unity, Opus Core A merges into `round38` as each lane proves.
Fast build: the fixes go to `Builds\Player_r38` first; the lead checks player shots; only after the lead's go, mirror
`Build\` → `Build_previous\` and build to `Build\`.

## Standing rules (copy into every Codex brief: Codex sees no CLAUDE.md)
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

## Lanes
### Codex Sound (notes 1, 3, 4, 5, 9), copy `quick`
- Find what round 37's mix change broke (reserved music voice, ducking, voice limit, group volumes) with `-soundlog`
  runs, then: menu music plays; battle music clearly audible in every battle; enemies audible again (attack swings,
  hits, voices, footsteps), captains/elites/Lords/Regent louder and distinct; new flask drink and flask-recharged
  sounds. Keep round 37's wins: one click/hover sound everywhere, skills and Sigils up.
- Proof: `-soundlog` summaries for the title, a Hold, an Arena and the Pale Keep (events played vs requested per
  category, music level), plus a short sound video of a battle with a captain.

### Codex Combat and map (notes 2, 6, 8), copy `carry`
- Note 2: the mace finisher texture break: find the cause, fix it, proof with before/after player shots of the finisher.
- Note 6: reproduce a real loss in a player build; confirm rollback and skulls work; make the loss result unmissable on
  the map (see the review). Proof: a short video and shots of the map after a loss.
- Note 8: Redwater Gate has no edge visible from anywhere the hero can stand, incl. looking back from the start.
  Proof: shots looking back from the start and along every side.

### Fable (design only)
- `docs/briefs/r38_map_ui.md`: the conquest map UI redesign (note 7). 2–3 options for the owner to pick from, each
  concrete enough to build and render; hover and click on every Domain point and bonus show what it gives.
- `docs/briefs/step7_build.md`: step 7 "Battles that open quietly and differ" as a buildable brief, from
  `progression_design.md` and plan.json step 7.

### After Fable's map UI brief
- Codex builds the options as editor renders for the owner to pick; then builds the pick.
</content>
</invoke>
