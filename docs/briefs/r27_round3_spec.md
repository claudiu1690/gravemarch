# Step 5 round 3, pass 2: build spec (Fable, 2026-11-23)

Build-ready text for the owner's picks. Numbers are **starting values to tune**. Where this file and
`r23_step5_spec.md` disagree, this file wins. Prefab names inside the packs are for the lanes to choose; I name
the pack. Round 3 ends the boss with today's ending (relic and a choice of 3 gear pieces).

## Round 3

### 1. Arena wave table (Core)
Replace the table in `BattleArena` with the one in `r27_round3_options.md` section 1, as written. Rules, XP,
Wagers and breaks do not change. **Accept:** waves 3, 6, 11 and 15 for each faction in the player build.

### 2. Gallows Heath: the hanging hill (World)
- 70 x 70 m Hold field, edged the same way as Cold Harrow. Used by 3 of Harrowmark's 9 Holds, none of them
  neighbours.
- **Ground:** open moor. Rust-coloured grass with patches of purple heather (Swamp Marshland grass, shrubs and
  rocks). Three low rises, at most 2 m high, all walkable.
- **Set:** a great gallows tree on the middle rise; gibbets, hanging cages and gallows on the other two; a broken
  cart track across the field; dead trees only in the outer 8 m (Dark Fantasy).
- **Light:** just after sunset. Sky amber at the horizon to deep indigo above; a warm low key light from the
  west; a lantern on each gibbet; crows circling. Saturated, never grey.
- Three start corners (south-west, south-east, north). 8 seeded slots for the shrines, Warden, Reliquary and altar.
- **Accept:** the high view from each start corner; one third-person shot facing the sunset; Gallows Heath beside
  Cold Harrow and Blackfen so the three read as different places.

### 3. The Pale Regent and his court (Core, World, VFX, UI)
The boss is renamed **The Pale Regent** everywhere the player can read "the Colossus". Body: today's Colossus
body at 1.6 size, with a crown. Great sword and a casting hand (Kevin Iglesias 2H and spellcasting).

**Place:** Keep Terrace, boss dressing. A dais 1 m high takes the place of the far stair; his throne stands 3 m
beyond the edge and is at most 3 m tall. The court comes from the graves and the other three stairs.

**Rules.** One full battle, about 6 to 7 minutes; no duel at the end. Start at level 1 with the opening hand.
- He sits on the dais and takes no damage. Health: 2.4 times a Lord's.
- **Three Oath-bearers** stand in the yard (left, right, near side): Bone Captain body at 1.2 size with a banner on
  the back, 1.5 times a Bone Captain's health, 4 armoured guards each. Each is warded (a ring in grave green) until
  its time: **0:45, 2:30, 4:15.** A bell marks each ward ending. The clock does not wait for the earlier bearer.
- **When a banner falls** he steps down 3 s later and fights for 30 s, losing at most 20% of his health, then
  returns to the dais. Attacks: a wide sweep; an 8 m lunge; a 6 m ring of grave runes with a 1.2 s tell.
- **After the third banner** his ward breaks for good and he fights to the death.
- **The court:** a wave from the graves every 20 s, 12 bodies growing to 24. Skeletons from the start, Runners
  from 1:30, Archers from 2:30, armoured from 4:15. The court's XP is a fixed budget that reaches level 13 at
  about 5:15; after that the court gives no XP and carries the pursuit wisp.
- Effects: Hovl Sword Slashes for his swings, our Sigil effects for the rune ring, in grave green.

**Text**

| Where | Text |
|---|---|
| Boss name bar | The Pale Regent |
| Province card, The Pale Keep | "Boss: The Pale Regent holds the Keep. Break his three banners, then kill him." |
| Objective at the start | BREAK THE THREE BANNERS |
| Counter | Banners broken: 1 of 3 |
| Oath-bearer name bar | Oath-bearer |
| Hitting a warded bearer or the Regent | Warded |
| A banner falls | THE REGENT COMES DOWN |
| He returns to the dais | BREAK THE NEXT BANNER |
| Third banner falls | THE PALE REGENT STANDS ALONE |
| Objective in the final fight | SLAY THE PALE REGENT |
| Victory | THE PALE REGENT HAS FALLEN |

**Accept:** minute 1 (warded Regent, court, three banners), a duel in third person, the final fight, the victory
line, and a search of the player build's text showing no "Colossus".

### 4. As specced (Core, UI)
- **Bring three Domains:** `r23_step5_spec.md` section 8. Row label: "Domains for this battle".
- **Start corners and road direction:** section 4; seeded by province.
- **Loot tier split:** section 1. Split `Gear.Tier` into enemy tier and loot tier now; on Night both are 1.

### 5. Main menu: three renders, no building (World, UI)
One still each at 1920 x 1080, and a 5 s clip if cheap. Staged in a scratch scene; the buttons are a mock-up with
the game's font and panel, in today's order. Title "GRAVEMARCH". The owner picks from the three.

**A. The gate at Gallowgate**
- **Set:** a stone gate arch and wall (Dark Fortress); a road running downhill; two gibbets and two fire bowls by
  the road (Dark Fantasy); the land below as dark hills with the river; the Pale Keep small on the horizon with
  grave-green light at its top. The hero wears the player's current gear and stands with his back to us.
- **Camera:** 4.5 m behind the hero, 0.8 m to his left, 1.1 m high, tilted up 4 degrees, field of view 38. Hero on
  the right third; the Keep left of centre on the horizon.
- **Light:** warm fire on the hero's right side, a cold moon rim on the left, deep blue sky, low mist on the road.
- **Moves:** cloak and banner cloth, fire, mist, three crows crossing; the camera pushes in 0.5 m and back.
- **Buttons:** title top left (x 96, y 120). A column on a dark textured panel, x 96 to 516, first button at
  y 560, 64 high, 12 apart. The left third of the picture stays dark and quiet behind them.

**B. The war table**
- **Set:** the conquest table with Harrowmark on it, in a dark stone hall (Dungeon Realms walls, one tall window).
  On the near right edge: a gauntlet and a drawn sword. Six candles; small banners on the provinces.
- **Camera:** at the Gallowgate end, 0.35 m above the table, looking along it to the Pale Keep, field of view 30.
  Sharp on the river, soft on the Keep.
- **Light:** candle gold on the near provinces, a cold shaft from the window on the Keep, black beyond.
- **Moves:** flames, dust in the window shaft, banner cloth; the camera drifts 0.3 m sideways.
- **Buttons:** the same left column as A; the title above it. The sword and gauntlet balance it on the right.

**C. Keep Terrace**
- **Set:** the built Keep Terrace. The hero's sword planted in the paving, left of centre; green-lit graves around
  it; fire bowls on the parapet; the moon low over the far edge.
- **Camera:** 0.5 m high, 3 m from the sword, facing the moon, field of view 45.
- **Light:** the moon behind the sword, fire from both sides, green from the graves.
- **Moves:** fire, grave motes, and in the left foreground one skeleton hand rising from a grave (the game's grave
  spawn at a sixth of its speed), looping.
- **Buttons:** a column on the right, x 1404 to 1824, first button at y 520; the title above it.

## Round 4 (Storm): the parts the picks touch

### 6. The tier picker
"Choose the sky" is removed everywhere. The picker's label is **"Difficulty"**; its three choices stay
**Night, Storm, Eclipse**, each with its line (spec section 1).

### 7. Storm conquest map: weather and the enemy's land (World, VFX)
- **Weather:** rain over the whole table, slanted; drifting cloud shadows; lightning every 8 to 14 s that lights
  the table white-blue for 0.15 s; wet, shining ground; the river higher and faster with white water. The candles
  become storm lanterns, still warm. Synty Particle FX and All In 1 VFX.
- **The enemy's land:** every enemy province has 3 to 5 palisade pieces on the border facing your land and one
  shield banner; Lord provinces also have a gate tower (Dark Fortress, Fantasy Rivals). They are removed when you
  take the province.
- In round 4 the three Oath-bearers are three Lords under their own names, with their Storm attack.
- **Accept:** Night and Storm tables side by side from the same camera; the difference must read in a thumbnail a
  quarter of the size.

### 8. The reveal: shot list (World, VFX, UI). 10 s, can be skipped with any key
Plays on the conquest table after "THE PALE REGENT HAS FALLEN" and the loot.

| Time | Camera | What happens | Sound | Words |
|---|---|---|---|---|
| 0.0-2.0 | Close and low on the Pale Keep, slow push in | The Regent's banner burns from the bottom and falls | Battle noise cuts to silence; one bell | "THE PALE REGENT HAS FALLEN", small |
| 2.0-4.5 | Rises and pulls back along the river until the whole table is in view | The candles gutter and go out one by one toward the camera; your banners start to shake | Wind rising; a low drum roll | none |
| 4.5-6.5 | Holds wide, a slow sideways drift | A cloud shadow rolls from the Keep across the table; rain begins; as it passes each province your banner blows down and palisades and shield banners rise | Rain swelling; timber thuds province by province | none |
| 6.5-7.5 | Fast push toward the Keep | Lightning strikes the Keep; two white frames; cut on the flash | Thunderclap, then quiet rain | none |
| 7.5-10.0 | The normal campaign view, settling on Gallowgate | The Storm table, lanterns lit, only Gallowgate yours | One deep horn | "THE STORM" / "Harrowmark stands against you again. Its dead carry shields." |

**Ending:** at 10.0 two buttons appear under the words: **"Begin the Storm"** (starts Harrowmark on Storm) and
**"Not yet"** (back to the land screen, where Storm is now open under "Difficulty").

**Accept:** the clip in the player build, and stills at 1.0, 5.5, 7.0 and 10.0.

## Last round (Eclipse)

### 9. Eclipse conquest map
- **Weather:** a black sun with a gold rim above the table; one low gold key light and long shadows; slow falling
  ash as glowing gold flecks, not grey; the ground a deep umber with gold light along the province borders.
- **The enemy's land:** spike rows on the borders and one pyre per enemy province, burning grave green on Pale
  Court land and orange on demon land. Shield banners become gold-edged.
- **Reveal:** the same shot list with these changes. 4.5-6.5: the sun's shadow crosses the table, gold light runs
  along the borders, spikes rise and pyres light. 6.5-7.5: the gold rim flares in place of lightning, with a deep
  horn in place of thunder. Words: "THE ECLIPSE" / "Harrowmark stands against you again. Its dead march in
  ranks." Buttons: "Begin the Eclipse" and "Not yet".
- **Accept:** the three tables side by side; the clip.

## Flags
1. **Sound.** The reveal names sound beats; I don't know which audio the project owns. Lead to confirm before
   round 4, or the beats use what the game already plays.
2. **Menu buttons.** I don't know today's button list; the renders use it as it is.
3. **"Difficulty"** is my replacement label; the sky names Night, Storm and Eclipse stay unless the owner objects
   to those too.
4. Files opened: the owner's picks at the end of `r27_round3_options.md`. Nothing else.
