# Codex brief: round 38 map UI "B2", option B's layout with the round 37 components

Project: Gravemarch (Unity 6000.6.5f1 URP). Work ONLY in `E:\Projects\Gravemarch_lanes\domains`, branch `round37`
(the dispatcher commits). Your earlier work is commit `d2f991e`: options A/B/C behind `-mapui`, the harness
`GMMapShots` (`-mapuistage -mapuishots -mapuisheets`), notes in `docs\codex_r38_mapui_notes.md`. Read those first.

## The owner's verdict (their words)
"B is fine but you changed entirely the components visuals. it looks extremly bad right now. full blocks of collor with
no textures, text that overflows.. look how the ui looked before... i like the layout of B but ... not those ... ugly
components"

Reference: the round 37 map, `E:\Projects\Gravemarch\docs\shots\round37\coreA\step6\carry_continue_map.png` and
`loss_map_skull.png` (read-only; open them, they are images). The current B renders are in
`docs\shots\round38\map_ui\B_*.png` in this copy. The owner wants the round 37 look with B's layout.

## Keep (B's layout and behaviour)
- The four ring gauges on the left rail, the Domain drawer (points, per-point lines, three bonus plaques with state,
  "Where X comes from" rows that light the province and select on click), the province card on the right with
  "If you win", "The battle" and "Domains for this battle", hover tips and click-to-pin, keyboard/controller focus,
  the win preview on the rail.
- The Danger fix (`ProvinceView.danger`), the shared tip text functions and constants, Blood wine rose `#D9778B`,
  no "Host" anywhere, the helm Lord mark and the loss skull token under the tag.
- Options A and C may stay in code behind `-mapui`, but this job is B only. Do not spend effort on A or C; do not
  break their compile.

## Change: every component uses the SAME art as the round 37 map
Find the exact sprites, materials, fonts and prefab objects the round 37 map screen uses, in `GMMapScreen.cs`,
`GMProvinceTag.cs`, `Assets\Gravemarch\UI\Editor\GMUIBuilder*.cs` (map screen around `GMUIBuilderBattle.cs` line 640,
plus any later restyle passes such as `GMUIBuilderR28.cs`, `GMUIBuilderR31.cs`, `GMR28Menu.cs`) and, decisive, the
committed `Assets\Gravemarch\UI\GMUIRoot.prefab` (the prefab may have been restyled after the builders: what is IN the
prefab is what the owner saw). Reuse them. Do not invent new panel art and do not use the round 38 `GMMapArt` frames
for anything the old map already had a look for.

1. **Province tags**: exactly the round 37 tags (`GMProvinceTag`): the parchment/gold plate for open provinces, the
   dark plate for the others, the old reward chips, the old kind icons and fonts. B's additions (helm Lord mark, loss
   skull token under the tag, hover/click targets, Danger pips on open tags if they fit) are added onto the old tag
   without changing its plates. No flat colour blocks. Full province names must fit (the old tags fit "The Sanguine
   Stair" at their old size; if not, widen the plate the way the old prefab does, never shrink the text).
2. **The right-hand card**: the old province card's frame and parts: the gold "OPEN TO ATTACK" ribbon (and the old
   locked/held ribbon looks), the Blackletter display font for the province name, the old textured backing, the
   ornamented red Attack button with its spikes, the old Domain toggle chips with their tick, the old loot block with
   the treasure icon and caption style. Best: drive the existing round 37 card object in `GMUIRoot.prefab`
   (`GMMapScreen.provincePanel` and its children) and put B's "If you win" / "The battle" content inside it, styled
   with the card's own caption, label and chip styles, instead of building a new card.
3. **The drawer and the tips**: the same textured, framed panels and header plates as the old UI: the old map's
   "YOUR DOMAIN POINTS" column backing, the old Build Sheet panels, and the old "Domain bonuses" / "Armoury (G)"
   button plates. Bonus plaques and source rows use old card/chip plates. Tips use the old UI's tooltip or panel
   frame, textured, never a flat box.
4. **Rail and buttons**: the hero plate as the old hero plate (crest + "Marshal" + "Level 21"), the old blue
   "PROVINCES 3 / 20" bar, "Armoury (G)" and "Map key (K)" as the old ornamented buttons.
5. **Ring gauges**: a textured metal or stone ring from owned art (Synty INTERFACE rings/frames such as
   `SPR_DarkFantasyMenus_Frame_Ring_03` + `_Background`, the HUD objective/medallion sprites, or the diamond frames the
   old UI uses), with the lit segments in the Domain colour over it, not a flat stroke. Seal diamonds as the old
   diamond frames.
6. **Remove every flat fill and every plain brown box** in B. If a background is needed, it is a textured sprite.

## Text must fit, at 1920x1080 and 1280x720
- No overflow, no text running under neighbours, no half rows cut at the bottom of a scroll list (size scroll
  viewports to whole rows, or let the panel grow to fit its content up to the screen, or page the list).
- Use fixed sizes that fit the longest real string (check all 20 province names, all 12 bonus texts, all tips), or
  wrap inside a box that grows. Do NOT make text smaller than the round 37 map's sizes for the same role.
- Make the harness log `TEXT FIT <shot> | <text>` for any TMP text whose preferred size exceeds its rect or that is
  truncated/overflowing, and `CUT ROW <shot> | <text>` for any list row partly outside its viewport.

## Renders
Keep `-mapui B`. Add `-mapuiname B2` (or similar) so the harness writes the same B states with the prefix `B2_`
(`B2_1_idle` ... `B2_9_lord_skull_danger`, `B2_10_drawer_row_hover`, `B2_11_controller_focus`,
`B2_12_1280x720_idle`, `B2_12_1280x720_selected`) and `overview_B2.png` (Blackfen selected with the Bone drawer open).
The dispatcher builds, runs the player, makes side-by-side images with the round 37 shot and reviews them.

## Build
`Gravemarch.CoreEditor.GMCoreBuildR38.PlayerR38MapUi` stays the build method (into `Builds/Player_r38_mapui`).
You cannot run Unity; compile-check as before (your Roslyn method against the cached references worked).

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

## Scope
`Assets\Gravemarch\UI\**` and `Assets\Gravemarch\Core\Editor\GMCoreBuildR38.cs`; small read-only hooks in
`Core\Scripts` only if needed. Update `docs\codex_r38_mapui_notes.md` with a table: each B part -> the exact old
sprite/prefab object/font it now uses. Nothing outside the copy.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
