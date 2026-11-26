# Gravemarch proof of concept: what it will look like

_For the owner. Written 2026-11-16. This is design on paper only: nothing has been built, and Unity
was not opened. The detail for the engineer is in `CREATIVE_BRIEF.md`, `UI_SPEC.md` and
`MAP_SPEC.md`._

## The idea in one line

You are a marshal taking land, so the game looks like a cold field at dawn with an army coming out
of the fog, and the menus look like a commander's muster roll: flat dark panels, thin iron lines,
plain words and hard numbers.

## The five strongest choices

1. **It will not look like Synty's samples.** Their look is green fog, a huge moon, blackletter type,
   glass health orbs, and steel frames with horns, skulls and red edges round everything. Ours is
   grey-blue dawn, engraved capitals (Cinzel), a thin health bar, and almost no frames. Synty's art
   appears in exactly three framed places (the skill slot, the ultimate ring, a small crest on
   special cards), plus their plain white icons and a few thin lines. Every Synty frame is recoloured
   to one cold iron tone, so their red and green are gone. `UI_SPEC.md` section 1 lists fourteen
   Synty habits and what we do instead.

2. **One accent colour: brass means "yours".** The selected menu item, your XP, a full ultimate, a
   rank you just gained, the words "COLD HARROW IS YOURS". Red only ever means danger or lost health.
   Everything else is ink, iron and bone-white.

3. **The level-up cards are rebuilt around your playtest note.** No more guessing from a border
   colour. Each card says what it is in words at the top ("NEW SKILL", "RUNE", "EVOLUTION"), shows
   the skill's picture in the same frame as on your skill bar with its key under it, names the Domain
   and Form in words next to their icons ("Blood Domain", "Strike Form"), gives one plain sentence
   for the effect, and says at the bottom what the pick does to your Domain rank. The dots and arrows
   are gone: "Rune for Riving Arc", "Level 3 of 5". A one-line legend under the cards explains
   Domains, runes and evolutions.

4. **Warm behind you, cold ahead.** On the battlefield your side (the south gate, the crypts) is lit
   by warm torches. Their side (the gate, the causeway) burns pale blue-white. You always know which
   way is theirs. The dawn light comes from behind their gate, so the horde walking at you is edged
   with light and throws long shadows toward you.

5. **The middle of the map is empty on purpose.** Three hundred skeletons read best on plain ground.
   The cover (headstone rows, two crypts, two ruins, statues) sits round an open field 23 m across,
   and every obstacle is small and round so the horde flows round it instead of piling up.

## What each screen will look like

- **Title.** The battlefield itself, live: the Knight-Marshal on the right with his banner, the gate
  a dark shape in the fog. On the left, "GRAVEMARCH" in large engraved capitals, a thin line, the
  hook, and a plain text menu (March, Options, Credits, Quit) with a small brass pennant marking the
  selected line. No logo plate, no button boxes.
- **Hero select.** A roster down the left: Knight-Marshal (open), then Gravecaller, Cinder Apostate
  and Winter Huntress with a padlock. The hero stands in the middle of the scene. On the right, the
  hero's name, Domain and Form, rule and starting skills; for locked heroes, how to unlock them.
- **In-run HUD.** Bottom centre, one compact block: a thin health bar, a thinner resource bar, then
  the six skills and the ultimate, each skill with its key above and three small rune sockets below.
  A brass XP line runs across the very top of the screen with your level beside it. Top centre: the
  timer, the province name, your kill count, and the objective with a small progress bar; an elite
  or boss bar appears below that. Top left: your Domain ranks as rows of nine pips with the name of
  the Dominion you have unlocked. Nothing else is on screen. Hold TAB to see your full build.
- **Damage numbers.** Small and bone-white, brass for critical hits. They merge and cap so they never
  fill the screen. When you hit more than about 120 enemies in a second, the small numbers give way
  to one large tally ("x 86, ENEMIES HIT"). That is the one deliberately loud thing in the HUD.
- **Level-up.** The game dims and three cards rise. See choice 3.
- **Pause.** A text menu on the left, the controls under it, and your current build on the right.
- **Options.** A plain list in four groups (Sound, Camera, Display, Game) with flat sliders.
- **Province result.** "COLD HARROW IS YOURS" in brass, or "YOU FELL AT COLD HARROW" in white. Three
  columns: the run's numbers; damage by skill as bars; your build. Then March Again, Change Hero,
  Quit to Title.

## The map: Cold Harrow

A parish graveyard below a gate of the Pale Court, about 70 by 70 metres. You come in through the
cemetery gates on the south side and look up a mud road, across an open field between four plots of
leaning headstones, to a causeway lined with statues and the Lich Gate: a fortress gatehouse with
two towers. To the east is a broken chapel wall, to the west a cliff with dead trees. The dead come
through the gate, the breaches in the chapel wall, gullies in the cliff, gaps in the fence, and up
out of the graves.

Two battle types on the same map, so you can feel the difference:

- **Hold the Field** (default): your banner is planted in the middle; outlast them for 3:30. Elites
  at 1:10 and 2:20, everything at once at 3:00, and at 3:30 whatever is still standing falls apart.
- **Break the Gate:** the gate is shut and has a health bar. Fight up the road, break it, and the
  captain walks out with his guard. Kill him to take the province.

## What I could not check

- Synty's sample screenshots turned out to be background pictures with no interface on them, and I
  could not open their sample scenes with Unity closed. My list of "what Synty does" comes from
  looking at every sprite and from the names of their ready-made pieces. Before the UI is called
  finished, someone should open two of their sample scenes beside ours.
- I have not seen any of the 3D models, only their names. The map says what each piece is for and
  how big it should be, and tells the build script to measure and fit each one. Some named pieces
  will need swapping for a neighbour once they can be seen.
- Province and gate names (Cold Harrow, the Lich Gate) are mine. Change them freely.

## Choices for you

1. **Brass as the one accent colour.** Yes, or would you rather the accent were something else
   (a cold steel-blue, or the banner's dark red)?
2. **Health at the bottom centre** with the skills, rather than bottom left as in Karrowfell. It
   keeps your eyes near the hero in a crowd. Yes or no?
3. **The names** Cold Harrow and the Lich Gate.
4. **The Knight-Marshal's labels.** The design calls him an Iron hero, but the prototype starts him
   with a Blood skill and a Storm skill. For the POC, should the hero screen say "Iron Domain" (the
   design) or "Blood Domain, Storm Domain" (what you will actually be playing)?
5. **Which battle type to build first.** I suggest Hold the Field, then Break the Gate.
6. **A small custom recolouring shader** for Synty's frames (it is what removes their red and green
   edges). The alternative is grey copies of nine sprites. The result looks the same; this is only
   about which you prefer in the project.
7. **Optional font.** If the card text still feels cramped, the fix is Barlow Semi Condensed (free,
   Open Font License, same family as the font already in the project). Nothing will be downloaded
   unless you say so.
8. **The legend under the level-up cards**: always shown, or only for the first few runs?
