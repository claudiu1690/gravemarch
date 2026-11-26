# Gravemarch: combat, camera and the hook

_2026-11-18. Written by the Fable creative-direction agent for the owner. Nothing here is built. Every number that is not marked with a source is a proposal to test. Web sources were searched on 2026-11-18._

## The short version

- **Combat:** make the sword and spells fire on their own, aimed by the mouse. You move, roll, and close rings (see the hook). This is the Halls of Torment control model, not the Diablo one.
- **Camera:** leave third-person. Use a high, fixed "war-table" camera: 20 m away, tilted 50° down, FOV 40. Keep the third-person rig for boss intros and victory shots only.
- **Hook:** "Close the Ring". Your sprint leaves a Sigil line on the ground. Run a loop around the dead, close it, and everything inside is hit by your Domain. Test it in a 2-day prototype before building anything else.

What I looked at before judging: `CameraRig.cs`, the crowd clip frames in `round7b/clips/crowd_spells/`, and battle shots in `round8d/`.

- In `f_0030.png` six skeleton backs fill the foreground and hide the hero, and nothing behind the camera can be seen.
- In `round8d/04_battle_166s.png` the camera is pressed against a wall, and brick fills most of the screen.
- In `round8d/06_crowd_100.png` the hero's head fills the lower half of the frame while the crowd is a strip along the top.

One correction to the brief: the code holds the camera at 5.2 m and pulls back to 6.4 m only when 4 or more enemies are near, with FOV 60 to 64 (not a fixed 62).

---

## 1. Combat

### Recommendation: automatic attacks, mouse aim, two things you do yourself

| | What happens |
|---|---|
| **You press** | WASD to move. Mouse to aim (the hero's upper body faces the cursor). Space to roll. One key for the Lord's Sigil, the single big spell with a long cooldown. |
| **Automatic** | The sword combo swings at whatever is in reach, toward the cursor. Every spell casts toward the cursor when its cooldown ends. |
| **Optional** | A setting that turns auto-attack off, for players who want to click. Halls of Torment has the same toggle. |

**Why this and not the manual combat you approved**

- You asked for "exactly like Halls of Torment or Vampire Survivors". Halls of Torment's keyboard and mouse controls are: mouse aims, auto-attack is a toggle, auto-aim is a second toggle ([Prima Games controls guide](https://primagames.com/tips/halls-of-torment-controls-guide-keyboard-and-controller); the guide is over two years old). Vampire Survivors attacks for you and you only move ([Wikipedia](https://en.wikipedia.org/wiki/Vampire_Survivors)).
- Soulstone Survivors, which began with aimed skills, later added auto-aim, with a hold-to-override ([player.one](https://player.one/soulstone-survivors-useful-features-path-ascension-156398); single source).
- > [!note] Inference
  > Six cooldown keys plus a click combo is fine for 3 minutes with 100 enemies. For 20 minutes with 300 it becomes hand work, and the hands leave no attention for the two things this genre is about: where you stand and what you pick.

**Minute 1** (about 15 to 25 skeletons, one skill): the hero swings the sword on his own at whatever you point at. You circle a small pack, roll through a gap, and close your first small ring around ten of them.

**Minute 25** (300 enemies, six skills, evolutions): the screen is full of your Domain colours. Your hands still do only four things: move, point, roll, and drop the Lord's Sigil. Your head is busy: which side of the horde is thin, where the chest is, where the elite's swing will land, how big a ring you dare to run.

**What we keep from the approved feel**

- The long-stride sprint and the sword-guard upper body. The sprint becomes the most important verb in the game, because it draws the ring.
- The roll dodge, unchanged.
- The sword combo clips and the Hovl slash arcs. They now chain on their own.
- The two-handed strike skills and the off-hand casts, as animations on auto-cast.
- The Sigil effects (thin runes, thorn rings, Domain colours). They become the hook.
- The crowd performance (114 skeletons at 250 to 300 fps).
- "Hits don't interrupt the hero" and "strafe while facing the aim", both already built.

**Cost to change** (estimates; I read the file list, not every line)

| Change | Size | Why |
|---|---|---|
| Auto-swing and auto-cast | Small | `AutoPilot.cs` (426 lines) already plays the game for the test runs. The same decisions move into the hero. |
| Aim at the cursor instead of "where the camera faces" | Small | Two places in `Hero.cs` read the camera's forward direction. |
| Enemies arrive from all sides in a ring around the hero | Medium | `Horde.cs` spawns from set points today. |
| Enemy damage rules for big crowds | Medium | Ten "attack tokens" suit a duel-style fight; a horde needs simple contact and telegraphed hits. Needs tuning by play. |
| Camera | Medium | See section 2. |

In total, days of agent work, not weeks. Nothing bought is wasted.

### Alternative A: keep the manual combat (combo, dodge, aimed casts)

A third-person action roguelite with hordes. It keeps exactly what you approved. But it is the game you just said you don't want: more demanding, closer to an action RPG, and the "where are inventory, classes and a skills screen" questions follow it. It also caps the crowd: you can't hand-fight 300.

### Alternative B: fully automatic, like Vampire Survivors

Move only. No aim, no roll. Cheapest, and the easiest to play. It throws away the roll and the aim, which are the parts of the feel you liked, and leaves Gravemarch with nothing in the hands that the 5-euro games don't have.

### Alternative C: automatic sword, manual spells

The sword swings itself; Q/E/R/F stay as pressed, aimed casts. A fair middle. It breaks down late: with six spells you are back to pressing six keys. It works only if spells are capped at two or three, which cuts build variety.

---

## 2. Camera

### Recommendation: a high, fixed war-table camera

| Setting | Value |
|---|---|
| Distance from hero | 20 m (16 m in the first minutes, easing out to 22 m as the crowd grows; 24 m for bosses) |
| Pitch | 50° down |
| FOV | 40 |
| Height above ground | about 15 m, set back about 13 m |
| Rotation | none. The camera never turns; the mouse is a cursor |
| Hero on screen | slightly above centre, about a tenth of the screen height |

With these numbers you see roughly 9 m behind the hero, 12 m ahead and 13 m to each side (my arithmetic from the angles, at 16:9). A skeleton walking in from the bottom edge takes about 3 seconds to reach you.

**Reasons**

1. **Threats from all sides.** In this genre the horde surrounds you. Third-person shows the 60° in front. Today's frames show the result: the hero hidden behind enemy backs, and the camera buried in a wall.
   A review of Dark Light Survivor, which offers both views, says the isometric one lets you "see your surroundings and plan paths through the swarm" and that third-person needs on-screen warning arrows for flankers ([Lords of Gaming, May 2026](https://lordsofgaming.net/2026/05/dark-light-survivor-early-access-review-in-progress-a-diamond-in-the-rough/)).
2. **Crowd scale.** From above, 300 enemies look like 300. From behind the hero, the front row hides the rest.
3. **Mouse aiming.** A fixed camera frees the mouse to be a cursor on the ground. In third-person the mouse turns the camera, so aiming and looking are the same motion and you can never look behind while firing ahead.
4. **Spectacle.** The Sigil effects are flat shapes on the ground. From above they are the picture. From 14° they are thin slivers.
5. **Precedent.** Jotunnslayer, the dark-fantasy 3D game closest to ours, uses a fixed isometric camera ([[Jotunnslayer Hordes of Hel]] in the wiki; Steam tags). Halls of Torment and Vampire Survivors are top-down.
   Megabonk is the counter-example: third-person and a million copies in two weeks ([GamesRadar](https://www.gamesradar.com/games/roguelike/out-of-nowhere-roguelike-hit-megabonk-has-sold-1-million-copies-in-2-weeks-solo-creator-says-ill-be-eating-spaghetti-with-extra-sauce-tonight)). But reviewers describe it as built around jumping, sliding and terrain, which is a different game from a sword-and-sigil one. I could not find a source on how Megabonk handles enemies behind you.

**Keep the third-person rig for moments.** Boss arrival, an evolution, the killing blow on a lord, the victory orbit. The rig, its shake and its blends already exist. That keeps the close-up spectacle without making you fight in it.

**How it changes the look of the Synty art**

- > [!note] Inference
  > Everything in this list is my judgement from the frames, not a tested result.
- **The ground becomes the main subject.** Grass, mud, flagstones, blood, light pools and Sigils fill most of the frame. The ground needs more work than it has now; the walls need less.
- **Characters become small.** Faces and armour detail stop mattering. Silhouette, weapon shape and one strong colour per enemy type matter instead.
- **It helps the "not a Synty demo" rule.** Synty's demo scenes are shot at eye level, where the chunky faceted props are most recognisable. From 15 m up, with our lighting, they are much less so.
- **The risk is "toy diorama".** A high camera on low-poly art can look like a board game for children. The counters: keep the dark values and saturated light you approved, use long shadows from a low moon, and keep FOV at 40 so it reads as a war table, not a dollhouse.
- **Tall pieces must move.** Gates, towers and the lych-house block the view when they stand between camera and hero. Tall things go on the far (north) side; anything near the camera fades. `CameraOccluders.cs` exists and would be extended.
- **Colour rule for the ground:** wightfire green on the ground always means "enemy attack, get out". Every other colour on the ground is yours.

**The honest risk:** the feel you approved was judged in third-person. So before committing, add a key that switches between both cameras in Cold Harrow and play five minutes each. That is about a day of work.

---

## 3. The hook

All three options share the lead's base, which I agree with: timed stages with a lord at the end, level-up picks of 1 in 3, evolutions, chests, item slots with one item sent home, characters with one rule each, gold and a permanent shop, a quest list, light story, the conquest map as stage select.

One fix applies to all three, for "random cards from 5 Domains was confusing": **a run uses 2 Domains, chosen with the character**. Cards come only from those two. This is Jotunnslayer's "pick a god, then a blessing" idea, which makes builds readable ([[Jotunnslayer Hordes of Hel]]).

### Option 1: Close the Ring (my pick)

**Pitch:** "Run a ring around the dead. Close it. Everything inside is yours."

**The rule:** while sprinting, the hero leaves a glowing Sigil line. It fades after a few seconds and has a maximum length. If the line crosses itself, the loop closes and a Seal fires on everything inside, in your lead Domain: Frost freezes and shatters, Blood drains and heals you, Hex curses and spreads, Iron raises blades, Bone erupts in spikes. All XP inside the ring flies to you.

**A run (20 minutes, proposal):** you start with a sword, one spell and a short line, enough to ring ten skeletons. Auto-attacks thin the edges; the ring is your big hit. By minute 10 the line is three times longer and rings leave burning ground. At minute 20 the lord arrives. He can't be killed by a ring, and his swings cut your line, so you ring his guards and time your loops between his attacks.

**Builds (names are proposals)**

- **The Reaper's Round:** longest line, one huge ring, slow and devastating.
- **Knotwork:** very short line, tiny rings every two seconds, effects that fire "per ring closed".
- **Frost Cage:** the line becomes a wall that enemies can't cross; you pen the horde and let the spells work.
- **Blood Tithe:** every kill inside a ring heals; overheal becomes a shield; you fight at the centre.
- **Tripwire:** never close the loop. The line itself burns and curses whatever crosses it.
- **Standing Stone:** a character who draws no line. Standing still grows a circle around him. For players who don't want to run loops.

**Meta:** gold buys small permanent upgrades (line length, fade time, the usual health and damage). The quest list unlocks characters, skills and ring shapes. One item per run is sent home. Each lord you kill gives his Lord's Sigil, the one spell you press yourself.

**The chase**

| Hour | What you are chasing |
|---|---|
| 1 | Your first lord. Your first evolution. A second character. Ringing 25 enemies at once. |
| 10 | Half the map held. All 5 Domains opened, 4 characters, most evolutions seen once. A ring of 100. A first favourite build. |
| 50 | All 8 lords dead and their Sigils owned. Each province on higher Night levels, each adding one rule. Items in rarer versions. Most of the quest list. |
| 100 | Every province on the deepest Night with every character (a grid of marks). An endless mode with personal bests: biggest ring, longest survival. The full codex. |

**Why it is not Vampire Survivors or Halls of Torment:** in both, movement is only for avoiding damage. Here movement is your strongest attack. A 10-second clip shows it with no explanation: a glowing line, a closed loop, a hundred skeletons gone.

**Risk**

- It may be awkward when the horde is on all sides. I expect it works, because chasing enemies cut the corner and end up inside the curve, but that is geometry on paper until it is played.
- Running circles for 20 minutes may get tiring; the builds above that don't loop are the answer.
- Prior art: a search found at least one small survivors-like built on drawing sigils (The Magus Circle) and itch.io projects with loop-drawing. I did not check them in depth. Do a proper Steam search before the store page claims "first".
- It depends on the high camera. From third-person you can't judge a loop.

### Option 2: Lords of the Harrowmark

**Pitch:** "Eight lords hold the kingdom. Kill one, and carry his power into the next war."

**A run:** pick a province on the conquest map. Its lord's rule shapes the stage (the Frost lord's field freezes over in waves). Survive, kill him, take his Sigil. You bring one Lord's Sigil into each later run, and each lord is weak to another's.

**Builds:** Winter's Heir (Frost lord's Sigil, freeze and shatter), the Red Tithe (Blood, heal on kill), Gravecaller's Bane (Bone, spikes on every 15th kill), the Iron Verdict (Iron, heavy single hits), Hexbound (Hex, curses that spread), and mixed pairs through the 2-Domain rule.

**Meta:** the map is the progression. The order you conquer in is a choice, because each Sigil makes some provinces easier.

**Chase:** hour 1, the first lord. Hour 10, four lords and a route worked out. Hour 50, all eight, then each lord's harder form. Hour 100, every lord on the deepest Night with every character.

**Why it is not VS or HoT:** the bosses are the reward and the map is a puzzle of order. In those games, stages are a list.

**Risk:** minute-to-minute play is a standard survivors-like. The difference shows on the map screen, not in a gameplay clip. Eight good bosses is the most expensive content for a solo developer.

### Option 3: The Line

**Pitch:** "Not a circle of enemies. A front line. Push it to their gate, or lose your camp."

**A run:** the dead pour from the Wight Gate toward your camp. A visible line on the field shows who holds what. Killing pushes it forward. There is no timer: you win at the gate.

**Builds:** Vanguard (melee at the line), Siegebreaker (long-range spells over it), Flanker (fast, strikes behind the line), Anchor (wards that hold ground), Reaver (pushes fast, risks the camp).

**Meta and chase:** as in the base; hour 50 and 100 are harder fields and faster pushes.

**Why it is not VS or HoT:** the threat has a direction and the field has territory. This is the one option where third-person could work, because the enemy is in front of you.

**Risk:** it is the furthest from what you asked for. It is closer to a battle game than to Vampire Survivors, and the "surrounded and overpowered" feeling is weaker.

### The pick: Option 1, Close the Ring

It is the only option where the difference is in the hands and in every second of play. It uses what is already approved (the sprint, the Sigil effects, the Domain colours). It needs no extra key. And its test is cheap: a line, a loop check and a damage call, about two days.

Take one piece of Option 2 with it: each lord drops his Lord's Sigil. That gives the conquest map a reason to exist and costs one spell per boss.

If the 2-day test shows the ring is not fun, fall back to Option 2, which needs no new mechanic.

---

## 4. The fun: what those two games get right, and how Gravemarch delivers it

| # | What makes them fun | Source | Gravemarch |
|---|---|---|---|
| 1 | **Almost nothing to press.** Attention goes to moving and choosing. | VS attacks for you; you move and pick upgrades ([Wikipedia](https://en.wikipedia.org/wiki/Vampire_Survivors)). HoT has auto-attack and auto-aim toggles ([Prima Games](https://primagames.com/tips/halls-of-torment-controls-guide-keyboard-and-controller)). | Auto sword and spells. Move, point, roll, close rings. |
| 2 | **Weak to absurd in one sitting.** | Survivors-likes "deliberately end in absurd power" ([[Roguelikes and Roguelites]]); becoming overpowered fast is what sold them ([[ARPG Market Survey 2026]]). | The ring grows from 10 kills to 100+. One skill becomes six, then evolutions. You see your power as area on the ground. |
| 3 | **A small choice every minute, and recipes to find.** | VS evolutions need a maxed weapon, its passive and a boss chest; 29 in the base game (Vampire Survivors wiki, in concepts v3 §1). | 1-of-3 cards from only 2 Domains, with the evolution recipe printed on the card. |
| 4 | **Rewards are a show.** Chests, gems flying in. | VS's creator worked on gambling apps; by his account that shaped only the chest openings ([PC Gamer](https://pcgamer.com/vampire-survivors-saved-its-creator-from-working-on-mobile-gambling-games), search summary). Analysts tie the chest to slot-machine presentation ([The Conversation, 2023](https://theconversation.com/vampire-survivors-how-developers-used-gambling-psychology-to-create-a-bafta-winning-game-203613)). | The lord's reliquary opens in the close-up camera. Closing a ring pulls all the XP inside to you at once. No real-money hooks. |
| 5 | **Every run ticks something off a long list.** | HoT: 500 quests, 11 characters, items that "can be sent up to the overworld" (Steam page, checked 2026-11-16 in concepts v3). | The quest list on the conquest map, one item sent home per run, marks per province and character. |

> [!note] Inference
> Rows 1 to 3 are why a run is fun. Rows 4 and 5 are why you start another. The first playtest failed on row 3: too many Domains, cards that could not be read. Fix that before adding content.

---

## 5. Open questions for the owner

1. **Camera:** will you play a 5-minute comparison in Cold Harrow, third-person against the high camera, and accept the high camera if it reads better? The feel you approved was third-person.
2. **Hands:** are you happy with the sword and spells firing on their own, so that you press only move, roll and one Lord's Sigil?
3. **Hook:** shall we spend two days on a "Close the Ring" test before any other system is built?

---

## Sources (searched 2026-11-18 unless dated)

- [Prima Games, Halls of Torment controls](https://primagames.com/tips/halls-of-torment-controls-guide-keyboard-and-controller): mouse aim, auto-attack and auto-aim toggles (search summary; older guide).
- [gaming.net, bullet heavens with manual aiming](https://www.gaming.net/best-bullet-heaven-games-with-manual-aiming/): Halls of Torment has manual and automatic aim and attack.
- [player.one, Soulstone Survivors](https://player.one/soulstone-survivors-useful-features-path-ascension-156398): auto-aim added, hold to override (search summary; single source).
- [Lords of Gaming, Dark Light Survivor review, May 2026](https://lordsofgaming.net/2026/05/dark-light-survivor-early-access-review-in-progress-a-diamond-in-the-rough/): isometric against third-person in one game.
- [GamesRadar, Megabonk](https://www.gamesradar.com/games/roguelike/out-of-nowhere-roguelike-hit-megabonk-has-sold-1-million-copies-in-2-weeks-solo-creator-says-ill-be-eating-spaghetti-with-extra-sauce-tonight): sales (from the wiki's market survey). Game8's Megabonk review could not be read.
- [PC Gamer on Vampire Survivors' creator](https://pcgamer.com/vampire-survivors-saved-its-creator-from-working-on-mobile-gambling-games) and [The Conversation, 2023](https://theconversation.com/vampire-survivors-how-developers-used-gambling-psychology-to-create-a-bafta-winning-game-203613): chests.
- [Wikipedia, Vampire Survivors](https://en.wikipedia.org/wiki/Vampire_Survivors): auto-attack, evolutions, time limits.
- Game-development-wiki: `wiki/sources/Jotunnslayer Hordes of Hel.md`, `wiki/sources/ARPG Market Survey 2026.md`, `wiki/genres/Roguelikes and Roguelites.md`, `raw/web/synty-themes-2026-11-16/concepts-v3-build-depth.md` §1, `games/gravemarch/Gravemarch.md`.
- Not found: any developer statement on why a 3D survivors-like chose its camera. The camera reasoning is mine.
