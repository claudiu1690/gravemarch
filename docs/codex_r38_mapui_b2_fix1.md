Context: fresh Codex session. You built B2 in this copy (uncommitted changes on top of commit d2f991e). Read
docs/codex_r38_mapui_b2.md (the B2 brief; all its rules still apply) and docs/codex_r38_mapui_notes.md first.

# B2 review pass 1 (dispatcher)

Built and captured: `docs\shots\round38\map_ui_b2\` (14 PNGs, log clean). Big step forward: the tags, the card
(ribbon, Blackletter name, spiked Attack, Domain ticks), the hero plate and the blue PROVINCES bar now match round 37.
The attached images show what is still rejected. Fix all of these; change nothing else.

1. **Tips are see-through.** In B2_2, B2_9, B2_10 and B2_11 the tags behind a tip show through it (ghost "Graven
   Hollow", "Blackfen", "Rimewatch", "Mirewake", "Cinderwick" text inside the tip). Tip backing must be fully opaque
   (textured old panel art at alpha 1, plus an opaque dark underlay if the sprite has transparent holes).
2. **Drawer open = map squeezed and tags washed out** (overview_B2, B2_4, B2_10). When the drawer opens, the map
   re-centres/shrinks, the round 37 tags (which do not shrink) collide (Hollowfane/Vesper Abbey/Graven Hollow overlap,
   "+2" amount plates sit on tag names), and the non-paying tags are faded to a ghostly translucent grey (washed out,
   the owner hates that). Fix: do NOT move or rescale the map when the drawer opens (the drawer may cover the left
   of the map). Do NOT fade tags with alpha. Mark paying provinces with the amount plate placed so it never covers a
   tag name (e.g. at the tag's right end or above with clearance), and leave the other tags as they are (at most
   darken their reward chips slightly; tag plates and names stay fully opaque).
3. **Map markers over tag text.** In B2_10 a province ring/highlight oval sits on top of "The Pale Causeway"'s name
   ("The ale C seway"), and highlight ovals overlap Hollowfane/Graven Hollow tags. Tags (and their text) must draw
   above the map's highlight rings/ovals, or the highlights must sit under the tag.
4. **Drawer header and footer.** The "Domain ledger" / "Close" header text sits on a thin bar line with the line
   running through/under the text, and "Previous 1/2 Next" sits on the frame's bottom line with the big corner
   ornaments touching it. Put the header text on a proper old header plate (as the old card's ribbon or the old
   caption style) with clear padding, give Close and Previous/Next real old button plates, and keep all of them inside
   the frame with clearance from the corner ornaments. The empty band between the last row and the footer should go:
   size the page so rows fill it, or shrink the drawer to the content.
5. **Rail buttons overflow.** "Armoury (G)" and "Map key (K)" text is wider than its plate and touches/overruns the
   plate edges. Make the plates fit the text with padding (wider plate, or two lines), at the old button text size.
6. **Medallion "9" labels** sit in the gap between medallions and crowd the Domain name above ("Frost" / next ring's
   "9", "Hex"/"9", "Blood"/"9"). Give each medallion enough height that its 9 seal is clearly inside its own medallion,
   with space between the name and the next medallion.
7. **Controller focus (B2_11)**: no focus ring is visible on the Hex medallion. Draw a clear gold focus ring.
8. Check again: no text overflow or cut rows at 1920x1080 and 1280x720; the harness log must stay free of TEXT FIT
   and CUT ROW lines, and it should also log `OVERLAP <shot> | <a> / <b>` when two province tag rects overlap or a
   tip/drawer/card rect is not fully opaque.

Same flags and names (`-mapui B -mapuiname B2`). You cannot run Unity; compile-check with Roslyn as before.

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

Scope: `Assets\Gravemarch\UI\**`, `docs\codex_r38_mapui_notes.md` (keep the part -> old art table current).

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
