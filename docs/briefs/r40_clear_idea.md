# The "Clear" idea: a Hold you walk through, then it wakes (Fable, 2026-11-28)

Design talk only. Nothing is built. Every number is a start value to tune. Research section 5 (ARPG aggro) was not
in `docs/research/r40_research.md` when I wrote this, so the pull numbers come from the round 40 owner change.

## 1. The Hold today, and is the owner right?

- You stand on a field 66 m across (Cold Harrow, Gallows Heath; Vesper Abbey and Cinderwick use a 60 m circle).
- The dead rise round you wherever you stand, on a hidden six-minute clock. Captain, shrine, Warden and surge come on that clock.
- You win by still being alive when the clock ends.

**Yes, the owner is right.** An Arena is the same thing with a wave count: a small closed place, the enemy comes to
you, you outlast it. The Arena yards are 42 and 57 m across, so even the size is close. The word "Hold" also says
"stand still". And since today's change (battle 1 enemies wait to be pulled) the name is wrong anyway: nothing comes,
so there is nothing to hold.

## 2. The idea, made concrete

**The quiet.** A bigger field. The dead are already there, in singles, pairs and small packs, standing or walking
patrols. Nothing rises and nothing is sent. You choose who to pull, as in battle 1 now.
**The wake.** When half of them are dead, a horn sounds, the sky drops a step and the line reads "The graves open."
Every body left on the field comes at you. Graves open and send groups from all sides.
**The end.** A captain rises halfway through the wake. The battle is won when the captain is dead and the field is
empty. In the wake everything walks to you, so you never hunt the last skeleton.

**No clock anywhere.** The count is fixed, so nothing can be farmed and the XP of a battle is exact. The HUD can
show one honest number: the dead left on the field.

| Start value | Battle 1 | Battle 4 and later |
|---|---|---|
| Field | 100 m across (radius 50 m; today 33 m). 2.3 times the ground. 21 s to cross | same |
| Placed | 50, singles and pairs, about 15 m apart | 90, packs of 3 to 6, about 20 m apart |
| Pull | 9 m with line of sight, or a hit (today's owner rule) | same; a pack wakes together |
| Wake starts | 25 dead | 45 dead |
| Wake sends | the 25 left, plus 60 from graves, groups of 5 to 8, at most 28 alive | the 45 left, plus 150 from graves, at most 100 to 110 alive |
| Captain | when half the wake is dead | same; the Warden and elites come later in the wake |
| Length | 4 to 6 minutes | 5 to 7 minutes |

One-hit kills stay. Shrines move into the wake, because a shrine needs 25 kills inside its circle and the quiet
has no crowd. Sky steps and horns stay, but follow the kill count, not the clock.

## 3. Three variants

**A. The wake at half (the owner's idea, as above).**
- Hour 1: you learn to pull one or two. The first six picks come in the quiet. Then the horn, and you find out if those picks hold a crowd.
- Hour 10: packs have a Grave Ranger behind the soldiers. Pull order matters. You pick single-target cards early and area cards before the wake.
- Hour 50 (Eclipse): packs stand close, so one bad pull chains three packs. Shields and casters sit in the packs. Risks add two captain packs.
- Builds: the quiet rewards reach, speed and hard single hits. The wake rewards area, slows (Frost) and life steal. A build must do both, and you know the wake is coming while you pick.

**B. Camps.** The same, but the placed dead sit in three or four camps (the captain's post, the Reliquary, the
altar, a grave ring) with patrols between. The wake starts when the second camp falls.
- Hour 1: clear places, not a number. Easy to read: "two camps left".
- Hour 10: you choose the order. Take the Reliquary first for gear power, or the altar for a pact before the wake.
- Hour 50: armies change the camps (The Guard: Behemoth camps). Route planning inside the battle, as on the map.
- Builds: an area build takes the big camp first and levels faster. A duelist build picks off patrols and takes the captain's post early.
- Cost: more World work per field. The places exist (8 place slots per Hold field, round 31).

**C. You wake it.** No half rule. The captain stands in the middle with his guard. Hit him, or kill his guard, and
the field wakes at once. The more you left standing, the bigger the wake.
- Hour 1: clear the edges first, then the captain. Safe and slow.
- Hour 10: you leave a third standing and go in, because a bigger wake levels you faster.
- Hour 50: an area build walks straight to the captain and wakes all 90 at once. This is the "overpowered" moment, and the player chose it.
- Builds: the strongest link of the three. Your build decides when you dare to wake the field.
- Risk: a new player may hit the captain by accident in battle 1. So not in battle 1.

## 4. The name

"Clear" is plain, but as one word on a map card it reads like a button that erases something.
- **Purge** (my pick). "Purge the field." Serious, fits the dead, and nobody reads it as standing still.
- **Clear.** The owner's word. Fine in a sentence, weak as a label.
- **Rout.** Short and military, but a rout means they run away, and ours never run.

In-game words for the second half: "The graves open." Not "wave", not "Host".

## 5. What it changes elsewhere

- **March:** no change. A March is one road with a pursuit behind you from the first fight. A Purge is an open field with no pressure until half.
- **Arena:** no change, and it becomes more distinct. It is now the only battle where you stand in a small yard and they come to you. Cards between waves stay its own rule.
- **Lord province:** a Purge where the Lord walks in at the end of the wake, in place of the captain. The duel is as today.
- **The Reaping:** today it counts kills from 5:00 to 6:00 for Grave-iron. With no clock it would count the wake's kills.
- **Pale Regent:** no change.
- **Conquest map:** the kind's name changes on the card. Armies still work (The Flood: 130 placed soldiers; The Rangers: fewer bodies, a Ranger in each pack). Risks still work. Skulls add a captain's pack. The four events are on clock times today ("Runner Packs at 1:30") and must move to the wake.
- **Code, for cost only:** the battle plan is a list of clock times. It would become a list of kill counts. That is the main Core work.

## 6. Cost and risk

**Assets: nothing to buy, nothing we cannot make.** No new characters or animations. Wandering, the startle and the
alarm were built in round 39; patrol paths and pull-on-sight are being built now for battle 1. Ground, rocks, dead
trees, graves, ruins and cliffs come from owned packs (POLYGON Dark Fantasy, Dark Fortress, Nature Biomes, Dungeon Realms).

**Which fields can grow.**
- Cold Harrow and Gallows Heath: yes. Round 40 is adding ground out to 150 m and a 30 m dressed band past today's edge. Growing to radius 50 m moves the walk edge out 17 m, so the band and the fog move out too, and the new ground needs graves and cover inside it. About half a World round per field, after the edges work lands.
- Vesper Abbey and Cinderwick (road scenes fought as a Hold): they are 36 m wide between the rails. They can grow longer, not wider. A long thin Purge would feel like a March. Leave them small, or give those provinces another field.
- Arena and Pale Keep fields: do not grow.
- The walk grid handles up to 400 m, so size is not a code limit.

**Performance.** The last measured run held 60 fps with 117 alive (round 21, this PC). The start values keep at most
90 standing in the quiet and 110 alive in the wake, so it stays inside what is proven. Standing bodies off screen can
skip animation. Not yet measured: 90 standing bodies with patrols on the bigger field. One test run answers it.

**Design risks.**
- Walking. A bigger field with one-hit kills can turn into jogging between pairs. The 15 m spacing is the guard; if the quiet drags past 3 minutes in tests, shrink the field before adding enemies.
- Level-ups. The quiet has fewer kills per minute, so early picks come slower. XP per kill is set from the fixed count; near-miss is fine.
- Two battles in one. If the wake feels like the old Hold glued on, variant C fixes it, because the player starts it.
- Only two fields grow. Nine provinces are Holds today. Until more fields exist, some keep the small field.

## 7. My recommendation

**Do it, in two steps, and do not grow any field yet.**
1. **Test on Cold Harrow at today's size.** Round 40 already builds the quiet half for battle 1. Add only the half rule: 30 placed, the wake at 15 dead, 40 from graves, the captain, the end. This is cheap and shows in one build whether "pull, then it wakes" feels right.
2. **If it does:** grow Cold Harrow and Gallows Heath to 100 m, use variant A for battles 1 and 2, and add variant C's rule (strike the captain to wake it early) from battle 3. That keeps battle 1 safe and gives hour 10 and hour 50 the build choice. Variant B's camps can come later, field by field.

**Questions only you can answer** (my default in brackets):
1. The name? (Purge.)
2. Does it replace every Hold, or sit beside the Hold? (Replace. Battle 1 first, the rest after the test.)
3. How is it won? (The captain dead and the field empty. No clock.)
4. Show "dead left" on the top HUD? (Yes. A count, never a timer.)
5. May the player wake the field early by striking the captain? (Yes from battle 3, never in battle 1.)
6. Field size? (100 m across for Cold Harrow and Gallows Heath; Vesper Abbey and Cinderwick stay small for now.)
7. The Reaping's Grave-iron tally? (It counts the wake's kills.)
8. Test first at today's size, or grow the field first? (Test first.)
