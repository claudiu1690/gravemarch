# Step 8A fix 2 (Core A), main project E:\Projects\Gravemarch, branch round37

The lead's check of `Builds\Player_8A` found a BLOCKER and a small UI fix. Fix both. Do not commit (Opus commits). You
cannot run Unity: write the code plus a proof runner, and the exact commands, and Opus runs them.

## 1. Blocker: pale-blue flat shards cover the battle view
`docs\step8_proof\8a\20261129_080251\knight_sword_rimesweep\bot\04_battle_046s.png` (Cold Harrow, battle 4 setup
`-heldcount 3 -startlevel 28 -seed 41 -plan bone -autotestProvince cold_harrow -camzoom 1 -weapon sword`, 0:46, before any
technique fired): huge translucent pale-blue flat triangles cover most of the screen. Also the Gate 0 "cyan smear" at
Cold Harrow's start gate (a previous agent found `CameraOccluders` alpha-fades the north gate walls `SM_Bld_Wall_L_*`,
`Battlements`, and the Wightlight glow cards `Wightlight/Card_*` show through), and in
`docs\step8_proof\8a\20261129_083156\knight_greatsword_headsmansleap\bot\headsmansleap.png` the hero is mostly hidden by a
faded statue. Owner of the fade: `Core/Camera/CameraOccluders.cs` (round 40 commit 64b59a3 added a rescan every 2 s that
picks up props placed after the battle starts). Find the cause (which renderers: ice/crystal clusters, the Wightlight
cards, the faded material drawing back faces or losing its texture so it reads as flat pale blue, the rescan catching
huge or ground-level props, etc.: log renderer names, bounds and material/shader at the moment) and fix it so that:
tall props between the camera and the hero fade to a low alpha WITHOUT showing flat shards, inside faces or glow cards
(e.g. render the faded copy with the original texture and cull back faces, hide additive/glow card renderers outright
while their parent is faded, or keep prop types that cannot fade cleanly out of the fade and hide them instead), and the
hero is never hidden by a faded statue. Do not change the scenes or the World builders. Keep Enemies and the hero out of
the fade as today.

Proof runner (GM_DEBUG `-autotest` path; Opus runs Builds\Player_8A rebuilt by `Gravemarch.CoreEditor.GMStep8Seam.Player8A`):
a flag (e.g. `-fadeshots <dir>`) that takes player shots at given battle times (`0:46` in the setup above, plus the start
gate in the first seconds of a Cold Harrow battle, plus one from Vesper Abbey or the Pale Keep with tall props) and logs
`[Fade]` lines (what is faded now, how). Also make the same flags usable on the round 40 build
`E:\Projects\Gravemarch_lanes\inventory\Builds\Player_step8_seam\Gravemarch.exe` if possible (it is commit 64b59a3, the
code that is in the owner's Build\ today) so Opus can tell the lead whether Build\ has the problem; if that build cannot
take a new flag, give Opus the plain autotest arguments that reach the same spot and time there.

## 2. Small: tooltip line at 1280x720
`docs\step8_proof\8a\20261129_080925\inventory_1280\rarity_2.png`: the hover tip's line "Damage +6% -> none" runs into the
arrow icon. Give the value text room before the arrow, or shorten "none" to "0" ("+6% -> 0"). Inventory files
(`UI/Scripts/GMItemTip.cs`, `GMItemCard.cs`, `UI/Editor/GMUIBuilderGear.cs`). Recheck uses the Inventory runner at 1280.

Write `docs/step8a_fix2_notes.md` and `docs/step8a_fix2_commands.md`, then stop.
