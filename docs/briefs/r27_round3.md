# Round 27 (step 5, round 3): Harrowmark on Night, home to the boss (lead, 2026-11-23)

Design source: **`docs/briefs/r27_round3_spec.md` sections 1-5** (wins over the old spec where they differ), and
`r23_step5_spec.md` sections 1, 4 and 8 for the "as specced" parts. The owner's picks are at the end of
`r27_round3_options.md`. Round 4 parts of the spec (picker, Storm map, reveal) are **not** built now.
The owner will play **all of Harrowmark on Night, from Gallowgate to the Pale Regent**.

## Standing rules (unchanged)
- Proof in a **player build** (`Builds/Player_r27_<lane>`), shots or clips you check yourself, written up in
  `docs/<lane>_state_r27.md`. Editor renders are not proof (except the menu renders, which are renders by design).
- Only Core A writes `Build/`, through `GMCoreBuild` (mirror to `Build_previous/` first; stop if Gravemarch.exe runs
  from either folder). Round 26 is in `Build/` now.
- Owned art and animation only. Plain text, no rank teasers, every picker labelled. Red stays for elites, captains
  and bosses; magenta is the enrage/ward colour. No "Host" in new player text. Never grey or washed out.
- A world edge's barrier sits on the visible edge (round 25 and 26 lesson).
- Tell the owning lane when you touch shared code. If a test build is refused, stop and tell the lead.

## Core A (rules, final build)
1. Arena: swap in the approved wave table (options file section 1). Proof: waves 3, 6, 11, 15 for each faction.
2. **The Pale Regent** (spec section 3): court fight on Keep Terrace's boss dressing, warded dais, three
   Oath-bearers unwarding at 0:45 / 2:30 / 4:15 with 4 armoured guards each, 30 s duels capped at 20% of his
   health, final fight after the third banner, court waves every 20 s with the XP budget (level 13 at ~5:15, then
   no XP and the pursuit wisp). Victory pays as today. Rename every "Colossus" the player can read; proof is a text
   search of the player build.
3. **Bring three Domains** (old spec section 8), with UI. **Loot tier split** (`Gear.Tier` into enemy tier and loot
   tier, both 1 on Night). **Start corners** for Holds and **road direction** for Marches, seeded by province.
4. Gallows Heath goes to 3 of the 9 Holds, none neighbours; list which.
5. Autotest: the Regent won (log banner times, duel damage share, level at each banner); Gallows Heath Hold from
   each corner; a March run backwards; an Arena per faction; a battle with the Domain row picking three, showing
   only those three in level-ups. Then the final build when the lead says.

## Core C (World)
1. **Gallows Heath** (spec section 2): 70 x 70 m sunset moor, three rises, gallows tree, gibbets, cages, cart
   track, three start corners, 8 seeded place slots, edge like Cold Harrow. Saturated amber-to-indigo light.
   Proof: high view from each corner; third person facing the sunset; beside Cold Harrow and Blackfen.
2. **Keep Terrace boss dressing:** a 1 m dais in place of the far stair, the throne 3 m beyond the edge (max 3 m
   tall), Oath-bearer spots left, right and near. Keep the camera rule; re-run the 360° check.
3. Markers for start corners on all Hold fields and both road ends on the March roads, for Core A.

## UI
- The "Domains for this battle" row on the province card (pick three; remembers; fills with your highest).
- The Regent texts from the spec table, the banner counter "Banners broken: 1 of 3", "Warded".
- The province card text for the Pale Keep.
- For the menu renders: a mock-up of today's menu buttons in the game's font and panel at the spec's positions,
  as an overlay Core B can render.

## VFX
- Oath-bearer ward ring in grave green; the bell moment at unwarding; the Regent's sweep and lunge with Hovl Sword
  Slashes; the 6 m grave-rune ring with a 1.2 s tell, in grave green. Not red, not magenta.

## Core B (camera, item art, renders)
- **The three main-menu renders** (spec section 5, A gate at Gallowgate, B war table, C Keep Terrace): stage each
  in a scratch scene from owned art at the spec's camera and light, with UI's button overlay; one 1920 x 1080 still
  each, and a 5 s clip if cheap. These go to the owner first, so send them to the lead as soon as each exists.
- The Regent's crown: find an owned crown piece that fits the Colossus body at 1.6 size. If none exists, say so;
  don't make one.
- The boss camera on the dais terrace: free turning, nothing between camera and hero.

## The lead checks before the owner sees it
The three renders (sent to the owner at once); the Regent at minute 1, a duel, the final fight; Gallows Heath from
each corner; the Domain row and a level-up showing only the three; a backwards March; no "Colossus" anywhere.
