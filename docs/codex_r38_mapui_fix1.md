# Round 38 map UI: review pass 1 (dispatcher)

The player built (`GMCoreBuildR38.PlayerR38MapUi`, 0 errors) and all 38 PNGs were written to
`E:\Projects\Gravemarch_lanes\domains\docs\shots\round38\map_ui\` (one finding: the player must run in a normal window;
a hidden window captures black frames; nothing to change for that). I looked at every shot. They are rejected for the
problems below. Fix them all, keep everything else as it is, and keep the same flags and file names.

## Must fix (all options)
1. **Province tags draw on top of tips and panels.** In A_2, A_5, A_9, B_11 the map's province tags (Rimewatch,
   Mirewake, Graven Hollow, Blackfen, Cold Harrow, Redwater Gate, Gallowgate) sit over the tip text and cut it. Tips,
   pinned tips, the drawer, the ledger, the province card and the map key must always render above every province tag
   and chip (own top canvas / sorting order, or tags under a lower sibling). Tags under the A column must also not show
   over the column; in A they may show above the map only.
2. **Truncated province names.** "The Sanguine …", "The Pale Caus…", partly "The Cin…" (cut by the card): tags must
   fit the full name ("The Sanguine Stair", "The Pale Causeway"). Widen the tag to its text, or let the name use a
   second line; no ellipsis anywhere. Also "Armoury (…" in B's rail button (B_7, B_4, B_11, B_12): show the full
   label, e.g. two lines "Armoury" / "(G)", inside a real button plate.
3. **Tip header clipped.** In A_5 the "Win here: +2 Hex" title is cut by the top of the tip frame. Give the tip a top
   padding that clears the frame's top edge in every tip kind.
4. **Panels washed out.** The hero plate, the "Provinces 3 / 20" plate, A's column, the province card, B's rail and
   drawer, C's ledger and the contact sheets' backgrounds are a light grey-taupe. The owner hates grey/washed looks.
   Tint the box backgrounds to dark oak (around `#2B1B12`–`#3A2618`, rich, not grey), keep the bronze frames, keep text
   parchment. Tips already look right (dark); match them.
5. **Loss skull token is tiny.** Graven Hollow's skull is an ~8 px red dot under the tag. The owner's round 37
   complaint was that skulls are not visible. Make it a clear token per Fable 2.4: the skull icon about 30–36 px
   inside a `Frame_Diamond_02` socket, hung under the tag, readable at a glance at 1920x1080 and 1280x720.
6. **Map key (A, and the B/C key panel).** Entries are ~11 px and "Champion" breaks as "Champio / n". Make every
   label at least 16 px at 1080p (14 px at 720p), never break inside a word: two rows or wider cells.
7. **Buttons without plates.** A's "All Domains (Tab)" and "Armoury (G)" float over a 3D map prop (a wooden piece shows
   behind them at x 0–120, y 560–690); B's "Map key (K)" has no plate. Every button gets its Synty plate
   (`Button_DarkFantasyMenus_Basic_03` or `_Icon_01`) and sits on the panel, not over map props.
8. **Dimmed chips.** While a Domain is pinned/drawer is open, the other reward chips turn into grey bars with no
   readable content (B_4, C_10). Dim them by darkening and lowering alpha (content still legible), never desaturate
   to grey.

## Option B
9. **Medallion seal digits collide with the count.** "6 0 → 2 3" and "6 4 → 5 3": the 3/6/9 labels sit beside the
   centre text and read as one number. Put the 3/6/9 inside the seal diamonds on the ring (seal 18–22 px with the digit
   inside), keep the count / "4 → 5" under the icon with clear space.
10. **The ring gauge is not readable.** The nine segments and their fill are not visible; the medallion reads as a
    dark spiky ring. Make the filled segments clearly lit in the Domain colour, unfilled ones dark, and the ghost
    preview segments a visible parchment outline (pulse may be frozen for the shot). In B_7 the Hex ring must show 2
    ghost segments and Bone 1 ghost segment; in B_8 the Blood 3 seal must show its parchment outline.
11. **Drawer list.** "Where Bone comes from" shows one row before the drawer ends. Make the three bonus plaques more
    compact (or the drawer taller up to 900 px) so at least four source rows show at 1080p; B_10 must show the hovered
    "Graven Hollow +2" row and that province lit on the map.
12. **Controller focus (B_11).** No focus ring is visible on the Hex medallion. Draw a clear focus ring
    (`Greeble_DarkFantasyMenus_Ring_Medium_01` or a bronze-gold ring) on the focused medallion.

## Option C
13. **Ledger opens scrolled.** In C_10 (and C_4) the top of the ledger is cut: "You have now: …" is half hidden under
    the header. Open at Bone with "Bone · 4 points" fully visible at the top; content scrolls under a clean mask.
14. **Plan pennants are tiny.** The "1" and "2" marks on Blackfen and Graven Hollow are ~12 px digits. Use the
    `SPR_DarkFantasyMenus_Flag_0x` pennants at about 40 px tall with the number on them, beside the tag.
15. Top bar counters: the "3 6 9" after each number are plain digits; show them as three small seals lit/unlit as in
    the medallions (digit inside), so they do not read as one long number.

## Contact sheet
16. In `00_art_panels.png` the footer prefab's vertical "Select / B" text spills over the neighbouring cells
    (`ICON_DarkFantasy_Map_Skull_01_Clean`, `Treasure`), and the tooltip/button prefabs show Synty placeholder text
    ("Press F to wear edgy haircut", "Label_Button"). Clip each cell to its box and replace placeholder text with
    "Sample".

## Check before you finish
The renders must show no clipped or overlapping text, nothing grey or washed out, no red on Blood, no "Host", and
every control labelled. Make the harness log a `TEXT FIT` line only for real clipping and make sure none remain for
province names and buttons. You still cannot run Unity; the dispatcher rebuilds and re-captures.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
