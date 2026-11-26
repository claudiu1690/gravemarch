# Step 5 context pack (lead, 2026-11-22)

The current truth for step 5, in one page. It replaces reading the hub, old briefs and state notes. Where this
page and an old document disagree, this page wins. If you need more, the sources are listed at the bottom: open
one only when a question can't be answered without it, and say which one you opened.

## Words
- **Battle:** one 6-minute fight in one province. The owner calls this a "map". Never use "map" for anything else
  in text the owner reads.
- **Campaign / conquest map:** the whole land of about 20 provinces with a boss at the top.
- **Tier:** a difficulty level. Killing the campaign boss unlocks the next tier and a new campaign.

## What the game is today (built and played)
- Steam PC horde roguelite in Unity, like Halls of Torment: you move, aim and roll, skills fire on their own, and one
  key casts your carried Lord's Sigil. The camera is high, and the mouse wheel zooms down to third person.
- **One campaign exists:** Harrowmark, 20 provinces: your home (Gallowgate), 9 Pale Court (skeletons), 9 Cinder Host
  (demons), and the boss province, The Pale Keep (Pale Court). A river is the border between the two factions. Only bordering provinces can be attacked. Province kinds: Lord (duel, gives a Sigil), Elite
  (champion with loot), Treasure (vault). Domain points per province are rolled (2+1 or 2+0) and shown on the map.
- **Each battle has one faction only.** Enemies get stronger with province depth. Losing costs only time.
- **Battle:** 6 minutes in three acts. Every battle starts at level 1 with an opening hand (1 starting ability, 2 at
  5 provinces held, 3 at 10). Level-up cards: pick 1 of 3 from your Domains. Places on the field: 2 shrines that
  wake at 1:45 and 4:30 (invisible until they wake), the Warden with a chest mid-battle, a guarded Reliquary
  (elite and 8 guards, a gear piece and XP), and the altar with pacts. At the end comes the Reaping tally and the
  lord's duel (on lord provinces). An active player ends a battle at about level 13 to 16. The hero has no level
  cap; skills cap at rank 5.
- **5 battlefields for 20 provinces**, each used 3 to 5 times, shared by both factions: Cold Harrow (70 x 70 m night
  graveyard field) and four road scenes (about 220 m roads, rails 18 m either side): Blackfen (marsh), Cinderwick
  (burnt forge town), Rimewatch (snow pass), Vesper Abbey (dusk pilgrim road). The places on the field are seeded per
  battlefield + province, but the ground is the same every time.
- **Every province is a Hold today.** The **March** rules exist in code but have been switched off since round 12.
  The road scenes are fought as a circle around the start. March as built: fight along the road to the site; waves
  from ambush points ahead and a trickle from behind; three ambush holds close the road with a rune wall until 85% of
  a 40-strong ambush is broken; at the site a captain and a necromancer guard it, raising the dead every 5 s; the
  province falls when both are dead. No timer. Standing still 20 s shows "THE DEAD CLOSE IN" and adds about 12 enemies,
  which give XP like any others, so as built a player can farm it.
- **What carries:** within a campaign, Domain points and the opening hand. Forever: gear (42 items, 4 rarities:
  Worn, Tempered, Lordly, Ancient; shown on the hero), Lord's Sigils, characters, tiers. A new campaign resets Domain
  points. You carry one Sigil into a battle.
- **Domains:** Iron, Frost, Hex, Blood, Bone. (A 6th, Ash, is an open step-7 question.)
- **Enemies.** Pale Court: plain and armoured skeletons, Grave Runner (knife), Grave Behemoth, Skeleton Archer, Grave
  Wraith (bolt caster), Bone Captain (axe), Necromancer (staff), the Warden (mace), the Champion (great axe), three
  Lords (great swords). Cinder Host: Thralls (the horde), Ember Runner, Gargoyle, Fiend, Hurler, Ember Captain (mace),
  Ash Witch (staff), Cinder Warden (cleaver), the Tyrant (great axe). Brutes and an elite slam for both. Every enemy
  uses humanoid animation.
- **Looks already in use:** a red warning glow marks only elites, captains and bosses. Rank markers, rings and trims
  mark rank. Only the Necromancer keeps eye glints. Spawn tells: graves (Pale), rifts (Cinder).

## Owned assets (no buying in step 5)
- **Art:** Synty POLYGON (Dark Fantasy, Dark Fortress, Dungeon Realms, Fantasy Rivals, Dwarf Dungeon, Swamp
  Marshland) and Sidekick characters and gear. That covers heroes, weapons and armour sets, skeletons, demons and
  golems, a troll, and many places.
- **Animation:** Kevin Iglesias Human Mega Pack (melee 1H and 2H, polearm, shield, spellcasting, archer, movement) and
  the Synty Locomotion, Sword Combat, Bow Combat and Idles packs. **Humanoid only.** Kevin Giant (for big monster
  bosses, about $20) is bought only in step 6, and only if the bosses can't be done on the humanoid animations.
- **Effects:** Hovl Sword Slashes, All In 1 VFX Toolkit, Synty Particle FX, and about 234 of our own Sigil effects.

## The owner's rules
- Serious dark fantasy, rich and saturated, never grey, washed-out or cute. Restrained juice.
- Plain in-game text: say what you get now, no rank numbers, no "at rank 3" teasers, label every picker.
- Never change an established colour without showing both and asking. Red is taken (see above).
- Owned art and animation only. Never AI-made characters or animation.
- Halls of Torment pacing is the reference: power grows across many battles, not peaking in the first.
- Concepts without depth are "empty": show how an option plays out over a battle and over the campaign.
- Fast pacing; don't inflate hours or bolt on puzzles.

## Owner decisions for step 5 (2026-11-22)
- After the boss, the next campaign is **new land with the same two factions**.
- **Battlefield variety** is needed (today 5 battlefields for 20 provinces).
- **Arena**, a new battle type: about 20 designed waves (each asks something different of your build), no
  6-minute timer, 5 s between waves, in an **open courtyard, not walled in** (a closed pit breaks the camera). The
  owner likes **gamble cards** (take a curse, get better loot). Not sure about: **cards only between waves**
  (levels gained in a wave paid out as cards in the break).
- **March comes back without farming:** the dead grow stronger the longer the march takes, and after a soft clock
  they **enrage**, with a magical glow and the "THE DEAD CLOSE IN!" warning. The enrage glow can't be red.
- **Harder tiers must look and play different**, not just more health: ideas are a tier glow (not red), better
  weapons and armour per tier, a darker land, new behaviours, tier modifiers.
- Lords are reused across campaigns, with new attacks on higher tiers. Each campaign's top boss is unique.

## Sources (open only if needed)
- `docs/design/GAME_LOOP.md`: the agreed loop (2026-11-18)
- `docs/briefs/r21_explore_and_levels.md`: field places, level ceiling; its Option C is a March idea with barricades
- `docs/briefs/r18_enemies.md`: enemy roles, spawns and the act timer
- `docs/plan/plan.json`: the roadmap (step 5 items and open decisions)
- `E:/Projects/Game-development-wiki/games/gravemarch/Gravemarch.md`: full history (long; last resort)
