Context: fresh Codex session. You built B2 in this copy (uncommitted changes on top of commit d2f991e). Read
docs/codex_r38_mapui_b2.md (the B2 brief; all its rules still apply), docs/codex_r38_mapui_b2_fix1.md (last pass) and
docs/codex_r38_mapui_notes.md first.

# B2 review pass 2 (dispatcher)

Rebuilt and recaptured. Pass 1 worked: opaque tips, map no longer squeezed, tags opaque, old button plates, drawer
header/footer clean, focus ring visible. Two things are still rejected (see the attached images). Fix only these.

1. **Medallion preview text collides with the seal digits.** When a province is selected the centre shows
   "0 → 2" / "4 → 5" / "4 → 6", and the 6 and 3 seal digits at the ring's left and right touch it, so it reads
   "6 0 → 2 3" and "6 4 → 6 3" (B2_7, B2_8, B2_9, overview_B2, and worst at 1280x720 in B2_12_1280x720_selected).
   Keep the plain count in the centre at every time. Show the preview under the ring, on its own line between the ring
   and the Domain name (e.g. "4 → 5" in parchment, the old label font, not smaller than the Domain name's size at 720p
   minus nothing), with clear space from the 6/3 seals; or move the 3/6/9 seals so no digit is level with the centre
   text. At 1280x720 nothing may touch.
2. **Tag fragments at panel edges.** When the drawer is open, tags half under its right edge show fragments
   ("e", "1", "ow", "w" at x ≈ 705 in overview_B2 and B2_10). When a tip covers part of a tag, fragments like "Cold"
   and "derwick" show beside it (B2_9). For the drawer (a persistent panel): hide every tag (and its amount plate and
   skull token) whose rect overlaps the drawer, and restore it when the drawer closes. For tips: place the tip so it
   does not cut a tag in half where possible (try the other side / above / below of the hovered thing and pick the
   placement that overlaps the fewest tags); if every placement cuts a tag, hide the tags it overlaps while the tip is
   open. Add an `OVERLAP` log line for any tag that is partly (not fully) covered by an open panel in a shot.

Same flags and names (`-mapui B -mapuiname B2`). Compile-check with Roslyn as before.

## Standing rules (copied from `docs\briefs\r38_round.md`)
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

Scope: `Assets\Gravemarch\UI\**`, `docs\codex_r38_mapui_notes.md`.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
