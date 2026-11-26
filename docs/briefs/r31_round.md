# Round 31: the owner's review of round 30 (lead, 2026-11-24)

Source: `docs/briefs/r31_owner_review.md` (17 notes, owner's words). Owner: "Yes, start it". Standing rules as in
`r27_round3.md`: proof in a player build (`Builds/Player_r31_<lane>`), shots you check yourself, write-up in
`docs/<lane>_state_r31.md`; only Core A writes `Build/` through `GMCoreBuild` after the lead's go (mirror first);
owned art only; red for elites/captains/bosses, magenta for the enrage; never grey; plain text, every control
labelled. Tell the lead when you touch another lane's file. **Note 10 (Holds) waits for the owner's pick of
Fable's options; nobody builds it this round until the lead says.**

## Core A (rules, the Regent, final build)
- **Notes 1, 2, the Regent's model.** One arm vanishes in his walk; his body glows but his head doesn't. Check the
  PaleRegent model on every clip (idle, walk, sweep, lunge, cast, hit, death) for missing or hidden arm meshes or
  wrong skinning. Make the whole body one consistent material: remove the 0.05 ivory self-light if it only lands on
  the body, or apply it to every part. Proof: full-body shots in walk (front and side), idle and cast.
- **Notes 3, 4, enemies at all times in the Pale Keep.** No gaps: the court keeps coming continuously (a steady
  trickle from graves and stairs between the bigger waves) so the hero always has something to fight, including
  while a bearer is on his way and during duels. Keep the XP budget to level 13. Proof: a log of living enemies
  every 5 s for a whole run (never below about 10 near the hero), and shots at three quiet moments of round 30.
- **Note 5, no pushing the Regent.** Hits and knockback never move the Regent. Apply the same to every boss and
  Lord (Furnace King, Champion, Tyrant, Warden, Lords). Staggers may still play their animation in place.
- **Note 7, the Sigil needs several presses.** Find why a click / R often doesn't fire (UI raycast eating the
  click, a cooldown or state gate swallowing the input, input read in the wrong update). One press must always
  fire it when it's ready; if it isn't ready, show why (cooldown ring). Proof: a log of 50 presses, all fired when
  ready, in a battle with heavy UI on screen.
- **Note 8, archers leave the field.** Archers' kiting stays inside the field's edge (the same bound as the hero);
  if cornered they stand and shoot. All battlefields. Proof: an archer-heavy wave on Cold Harrow and Gallows
  Heath, high view.
- **Note 16, the demon elite stuck at the March's end.** Find the spawn or path that puts him inside scenery; every
  March end spawn point must be on open navmesh. Proof: each March road's end with its elite, high view.
- **Note 17, taking a Lord's Sigil while carrying one (rules).** Killing a Lord whose Sigil differs from yours opens
  a clear choice (UI builds the panel): both Sigils side by side with name, icon and what each does now, and two
  buttons: "Take <new Sigil>" and "Keep <your Sigil>". Nothing changes until a button is pressed; the battle is
  paused while it's open. If you carry none, the Sigil is simply taken, with the line "<Sigil> is yours." Agree the
  data names with UI through the lead.

## Core B (camera)
- **Note 9, the camera goes under the ground.** Clamp the pitch and add a ground collision so the camera never
  goes below the terrain, on every battlefield and the conquest map. Proof: max tilt up on Cold Harrow, Gallows
  Heath, the Pale Keep and a March road.
- **Note 14, the Gallows Heath tree vanishes when the camera gets close.** Find whether it is the near clip plane,
  the camera's occluder fade, or LOD culling. Big set pieces should fade to partly transparent, never pop out.
  Proof: the camera moving up to the tree, three frames.

## Core C (World)
- **Note 6, the Pale Keep dais** has untextured sides and an untextured last step. Texture every face with the
  Keep's stone. Proof: the dais from four sides at game camera height.
- **Notes 11 to 13, Gallows Heath.** (11) Perfectly square green patches on the ground: find them (place-slot
  markers, grave glow decals, or a ground material tile) and remove them or make them organic. (12) A seam in the
  sky: fix the sky dome/skybox. (13) The central gallows tree floats: seat it on the ground; every hanging cage,
  gibbet body and item hangs from a rope or chain (owned Dark Fantasy pieces). Proof: high view of the whole
  field, third person at the tree, and the sky at the seam's old angle.
- Tell Core B about the tree's colliders and LOD if they matter for note 14.

## UI
- **Note 15, Domains for this battle.** A plain toggle: click a Domain chip to switch it on, click again to switch
  it off; at most three on (a fourth click on an off chip does nothing and the line says "Three Domains at most.
  Switch one off first."). On chips are bright with a tick; off chips are dim. Keep the line "Your cards and opening
  hand come only from these three." Proof: shots of 0, 1, 3 chosen and the "at most" line.
- **Note 17, the Sigil choice panel** with Core A's data: both Sigils side by side (icon, name, what each does
  now, plain text), buttons "Take <name>" and "Keep <name>", labelled heading "Choose your Sigil". Textured panel
  like the other menus. Proof: the panel in a real Lord kill.
- Check the card survey still passes with the toggle row.

## Fable (design only)
- **Note 10, Holds give no reason to move.** Write `docs/briefs/r31_hold_options.md`: 2 or 3 options that make a
  Hold battle pull the player across the field over its 6 minutes, and that answer why the field has a road that
  leads nowhere. Use what Holds have today (the Warden, the shrines, the Reliquary, the altar, the place slots,
  the start corners). For each: one line idea, what the player does minute by minute, what's built and what's new,
  cost. Mark your pick. No code.

## The lead checks
Every proof above in player-build shots, then the final build.
