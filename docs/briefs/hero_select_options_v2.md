# Hero select, round 2: what is wrong with the Muster Hall and 4 new directions (Fable, 2026-12-05)

**Design only. Nothing here is built.** This replaces the option table in `hero_select_options.md`.
Scope: the hero-select screen only.

Owner's verdict on the built Muster Hall: "i don't like it.. it's too zoomed in.. come up with something new",
and "we will have more characters.. we need to think about that also".

**Units:** pixels on a 1920x1080 canvas, origin top-left. Sizes read from the shots are by eye, about ±20 px.

---

## 1. What is wrong with the built screen

Read from `both.jpg`, `muster_hall_knight.png`, `muster_hall_sorcerer.png`, `hall_still.png`,
`hall_still_sorcerer.png` and `GMMusterHallStage.cs`.

### 1.1 Why it reads "too zoomed in"

| # | Fact from the shots | What it does to the picture |
|---|---|---|
| 1 | The lens is a long one: field of view 22 degrees (`GMMusterHallStage.fieldOfView`) | A long lens flattens depth. The hall looks like a brick wall right behind the heroes, not a room |
| 2 | The chosen Knight is about 590 px tall, helm to boots (y 270 to 860): **55% of screen height**. With the raised sword he runs from y 10 to 860: **79%**. The Sorcerer is about 660 px with hat: **61%** | The hero touches the top of the frame. There is no air above him |
| 3 | Panels cover about **30% of the screen**. The free window between them is x 530 to 1470: only **49% of the width** | The scene is seen through a slot, not a screen |
| 4 | In that slot the two heroes span x 690 to 1560: about **93% of the slot width** | The heroes fill their window edge to edge. This is the main cause of the "zoomed in" feeling |
| 5 | Feet are at y 860. The look panel starts at y 857 and BEGIN sits at y 960 to 1050 | **No floor is visible in front of the heroes.** They look cut off at the ankle by UI |
| 6 | Nothing is in front of the heroes and the back wall is about 2 m behind them | One depth layer. No near, middle and far |
| 7 | The camera eases *toward* the chosen hero | The one moving part of the screen makes it tighter still |

Short version: a close lens, a slot between panels, heroes that fill the slot, no floor, no ceiling, no depth.

### 1.2 What else is weak

- **The eye goes to the fire, not the hero.** In `hall_still.png` the brazier flames at x 1080 to 1300 are the
  brightest and most saturated thing, right beside the Knight's head. In the Sorcerer still the flame at
  x 1200 to 1500 beats his face too.
- **One colour.** Wall, banners, floor, fire and the Knight's armour are all orange-brown. The hero does not
  separate from the wall by colour, only by the spotlight. It is not grey, but it is one note.
- **The second hero gets damaged.** When the Knight is chosen, the Sorcerer's hat sits under the HEROES panel.
  When the Sorcerer is chosen, the Knight is half hidden behind the left panel (x 530 to 750). The hero you did
  not pick always looks like a mistake.
- **Two pickers for one choice.** You can pick the hero in the scene and in the HEROES list. The list wins the
  eye because it is text in a frame. The word "Available" beside the other hero is unclear: it reads like a
  status, and the chosen hero has no word at all.
- **Close-up shows the model's limits.** At 55% height the low-poly facets, the flat face light and the wide
  crouch read as "chunky". Synty heroes look best at a third of the screen or less.
- **The left panel is a form.** 482 x 712 px of labels. The four first-skill names say nothing about what they
  do. "Blood, Hex, Frost, Bone" have no label. "2 sockets, empty" tells a new player nothing.
- **Locked looks are black boxes.** Two of the four look tiles are near-black with a padlock.
- **Colour rule to check.** The Sorcerer's "Hedge sorcerer" robe reads violet under this light
  (`hall_still_sorcerer.png`). The rule is no purple for the Sorcerer. Check the look or the light before any
  new render.

### 1.3 Why it cannot grow to 6 to 10 heroes

- At this size each hero needs about 420 px of width with his weapon. Two fill the slot. Eight would need
  about 3360 px. The scene has no room for a third hero.
- The scene is built as a pair: two marks, two camera poses, one spotlight that glides between two points
  (`spot[2]`, `cameraPose[2]`, `spotPose[2]`). It is a duel layout, not a roster layout.
- The HEROES list would grow to 8 rows (about 660 px tall). It would cover the right hero and become the real
  picker. Then the 3D scene is decoration.
- There is no state for a hero you cannot play yet, and no rule for a hero that is not announced.

---

## 2. Research: how other games handle a growing roster

Searched 2026-12-05. **Checked** means a source below says it. **From memory** means I know the screen but
did not confirm it against a capture today; treat it as a pointer.

| Game | What its screen does | Status | What I take |
|---|---|---|---|
| Risk of Rain 2 | Roster grew from 6 survivors in Early Access to 19 or more. Locked survivors show as a silhouette with the unlock condition in the description. One secret survivor never appears on the select screen | Checked ([PC Gamer](https://www.pcgamer.com/risk-of-rain-2-character-unlocks), [GamesRadar](https://gamesradar.com/risk-of-rain-2-character-unlock), [Gameranx](https://gameranx.com/features/id/291300/article/risk-of-rain-2-survivors-of-the-void-dlc-how-to-unlock-the-void-fiend-survivor/)) | Locked = dark shape plus one plain line on how to open it |
| Risk of Rain 2 | One row of small survivor icons; the chosen survivor's model stands in a lobby scene; info sits in tabs | From memory | A small strip is the picker; the 3D figure is the reward |
| Vampire Survivors | A locked character's silhouette appears in the select menu only after its condition is met. Secret characters are never shown before that | Checked ([N4G](https://n4g.com/articles/all-characters-and-unlock-requirements-in-vampire-survivors), [BlueStacks guide](https://www.bluestacks.com/blog/game-guides/vampire-survivors/vps-secret-characters-en.html)) | **Unannounced heroes are not on screen at all.** No empty slots that promise a number |
| Brotato | Dozens of characters, 5 open at the start, the rest opened by named feats. A grid of small icons and one info panel | Count and unlocks checked ([Common Sense Gamer](https://commonsensegamer.com/brotato-how-to-unlock-all-characters/)); layout from memory | Pointing at a hero shows his facts at once. No wait, no animation gate |
| Diablo IV | Classes first stood around a campfire. Patch 2.0 removed it: you now pick a class with buttons and see that one class large. Players were split: some missed the group, some liked the bigger single focus | Checked ([Icy Veins](https://icy-veins.com/d4/news/the-campfire-is-gone-diablo-4-2-0-has-a-new-character-creation-screen), [Blizzard forum](https://us.forums.blizzard.com/en/d4/t/new-character-screen-show-campfire-other-classes/187864)) | The group has pull and the single focus has clarity. A good screen gives both: the whole band in view and one hero lit |
| Darkest Dungeon II | Every run starts at the Crossroads where you choose heroes. New heroes are opened elsewhere, then appear there. A patch added saving of party and hero loadout at the Crossroads | Checked ([wiki](https://darkestdungeon.wiki.gg/wiki/Heroes_(Darkest_Dungeon_II)), [Gamepressure](https://www.gamepressure.com/darkest-dungeon-ii/how-to-unlock-new-heroes/zaf0c1), [RPGFan](https://www.rpgfan.com/review/darkest-dungeon-ii/)) | Remember the last hero and the last look. The screen opens on them |
| Hades | No hero select. You choose a weapon in a courtyard, then open its Aspects (variants) at the weapon itself | Checked ([RPG Site](https://www.rpgsite.net/feature/10254-hades-infernal-arms-weapon-aspects-guide-every-weapon-aspect-and-upgrade-unlock), [Pro Game Guides](https://progameguides.com/hades/hades-how-to-use-titan-blood/)) | The variant picker lives **at the thing it changes**. Looks sit under the hero, not in a far corner |
| Dead Cells | Outfits are picked at the Tailor, a separate stop, with a description per outfit | Checked ([wiki](https://deadcells.wiki.gg/wiki/Tailor)) | Looks can be a small second step. They do not need a permanent panel |
| Slay the Spire | A row of small character buttons at the bottom; the whole background becomes the chosen character | From memory. Slay the Spire 2 unlocks characters in a fixed order, one per finished run: checked ([Prima Games](https://primagames.com/tips/how-to-unlock-each-character-in-slay-the-spire-2)) | Small strip below, big picture above |
| 20 Minutes Till Dawn | Character first, then weapon, as two steps | From memory; nothing found today | Not used |
| Halls of Torment | Heroes in a ring at a camp, battle camera, two floating panels | Checked in `hero_select_options.md` | Not copied. No direction below uses a top-down camp or a ring at a fire |

**Rules I draw from this, used in every direction below**

1. **One picker.** A strip of small hero plates is the picker at any roster size. The 3D figures can also be
   clicked, but the strip is always there and always complete.
2. **Three hero states.** *Open*: lit, playable. *Locked*: you know who it is; shown dark, with one line on how
   to open it. *Unannounced*: not shown anywhere, not even as an empty slot.
3. **Group and focus together.** The band is in view; one hero is lit.
4. **Facts appear at once** when you point at a hero. No animation blocks reading.
5. **Looks live under the hero they change.**
6. **The screen opens on your last hero and last look.**

---

## 3. What all four directions share

**The frame.** A lens of 30 to 40 degrees, not 22. Floor visible under the feet. Air above the head. Something
near the camera, the heroes in the middle, something far behind. UI covers at most 20% of the screen.

**The roster strip (the one picker).** Bottom centre, one row of hero plates, each 96 x 120 with a rendered bust
in the owned textured frame and the name under it. The chosen plate gets the gold trim and the selection
brackets. At 2 heroes the strip is 2 plates wide. At 8 it is about 860 px wide. At 10 about 1080 px. It never
needs a second row before 12. Label left of the strip: **HERO**.

**The info panel.** One panel, right side, 420 wide (x 1460 to 1880, y 120 to 700), textured iron plate from
the owned kit. It replaces the big left panel and the HEROES list.

| Row | Content |
|---|---|
| Name banner | KNIGHT-MARSHAL |
| One line | "Fights in the thick of the crowd with a two-handed greatsword." (in code today) |
| LIFE / WEAPON / ATTACK | as today, with their icons |
| FIRST SKILL | "You pick one of these in battle, by level 5." Then four rows: skill icon, name, and one short line on what it does, read from game data. The word after each name gets the label **Domain** once in the heading row |
| RUNES | the two sockets. If both are empty, show the sockets and no sentence |

**The look row.** Label **LOOK**, then the look's name, then four framed busts, each 96 x 96. It sits directly
under or beside the chosen hero (the place is given per direction). A locked look shows the real bust, lit
low but readable, with a padlock and "Beat 3 Lords". No black boxes. Picking a look changes the hero on the
spot.

**Buttons.** BEGIN, 360 wide, under the info panel (x 1490 to 1850, y 960 to 1040). BACK top left. No title
bar: the screen does not need "CHOOSE YOUR HERO" written on it when the strip is labelled HERO.

**Locked hero.** His plate in the strip is the real bust, lit low, with a padlock. In the scene he is the real
model, unlit, with one rim light. No material is changed; it is light only. The info panel shows his name,
his one line, and in place of BEGIN one plain line: how to open him. BEGIN is not shown.

**Unannounced hero.** Not in the strip. Not in the scene. No empty plate, no question mark.

**Stance.** Every hero faces the camera in his owned battle idle. Nobody turns away. Nobody walks. All
motion on the screen is camera and light, so no new animation is needed.

**Light and colour.** Light colours may change; Synty materials are never tinted. Give the scene two notes
instead of one: a warm key on the chosen hero and a cold, pale fill from the far side or the sky. Keep fires
smaller and dimmer than the hero's face. Red stays off the screen. No magenta. Nothing purple or blue-and-gold
on or around the Sorcerer.

**Click by click (the same in every direction)**

1. The screen opens on the last hero and look. Everything is readable without a click.
2. Point at a plate or a figure: the info panel shows that hero at once. Nothing else moves yet.
3. Click it: he becomes the chosen hero. Light and camera respond (per direction, 0.4 s or less).
4. Click a look bust under him: his look changes on the spot.
5. Click BEGIN.
Left and right arrow keys move along the strip. Enter is BEGIN. Esc is BACK.

---

## 4. The four directions

| | 1. The Long Hall | 2. The War Band | 3. The Gate | 4. The Arcade |
|---|---|---|---|---|
| 5-second read | The same hall, seen from further back; heroes in a row of arches | My whole war band stands on the keep steps, looking at me | One hero, small against a huge gate at dusk | A wall of tall stone arches, one hero in each |
| Chosen hero, % of screen height | 40% | 34 to 42% (by roster size) | 36% | 62% of a framed arch |
| Heroes in view | 3 at a time | **All, always** | 1 | All, always |
| Camera | Slides sideways along the row | **Fixed** | Fixed | None (flat screen) |
| Works at 2 | Yes | Yes, with dressing | Yes | Thin |
| Works at 8 to 10 | Yes (row slides) | Yes (three tiers) | Yes (strip only) | Yes |
| Change from what is built | **Smallest** | Medium | Medium | Medium |
| Main risk | Still the same orange hall | Back row partly hidden by front row | No sense of a roster | Close to the old card screen he called bland |

### Direction 1: The Long Hall (the cheapest change)

**5-second read.** The hall he already has, but now you see it is a hall: floor, pillars, vault, a row of
stone arches along the back wall with one hero standing in each.

**Camera and framing.** Lens 34 degrees. Camera at chest height, about 8 m from the row. The chosen hero
stands at screen x 800, feet at y 800, head at y 370: **40% of screen height** (was 55%). About 200 px of
floor shows under his feet and 300 px of wall and vault above his head. A pillar and a hanging chain sit near
the camera at the left edge, out of focus, to give a near layer. The far end of the hall falls to dark.

**Heroes at 2.** Knight in the centre arch, Sorcerer in the arch to his right at 85% brightness. The arch to
the left holds a lit brazier and a banner, so the row does not look like it is waiting for someone.

**Heroes at 8.** Eight arches in a row along the wall, 2.6 m apart. Three are in view: the chosen hero and
his two neighbours. The strip at the bottom shows all eight.

**Locked hero.** Stands in his arch, unlit, rim light only, brazier beside him cold.

**Switching.** The camera slides sideways along the row to the new hero (0.4 s, ease in and out). The
spotlight glides with it, as built. Neighbours two or more arches away: the camera slides faster, never more
than 0.6 s.

**Looks and first skill.** Look row under the chosen hero at x 600 to 1010, y 850 to 950. First skill in the
info panel on the right.

**Art needed.** All in the built scene already: PolygonDarkFortress walls, arches, pillars, braziers,
banners, chain; PolygonParticleFX fire and embers; Sidekick heroes; the owned idles; the INTERFACE Dark
Fantasy plates, frames and buttons already in `GMMenuStyle`. New: more arches (repeat the same pieces) and
one cold window light.

**Risks.** It is the same room and the same orange. If the owner's dislike is the hall itself and not only
the zoom, this will not fix it. A sliding row is close to a carousel: you never see the whole band.

### Direction 2: The War Band on the Steps (my pick)

**5-second read.** A wide, fixed picture: the steps of a keep at night, and your war band standing on them
in tiers, all facing you, like a company drawn up before the march. One of them is lit. As you unlock heroes
the steps fill.

**Camera and framing.** Lens 32 degrees. **The camera never moves while you choose.** It sits at eye height,
straight on, 9 to 13 m back depending on roster size (set once when the screen opens):

| Roster on screen | Camera distance | Front-tier hero | Middle tier | Top tier |
|---|---|---|---|---|
| 2 to 3 | 9 m | 42% of screen height | none | none |
| 4 to 6 | 11 m | 37% | 32% | none |
| 7 to 10 | 13 m | 34% | 29% | 25% |

The band is centred at x 760, leaving the right 460 px for the info panel. Floor fills the bottom 22% of the
frame: wide flagstones with a low ground mist. The keep door and two tall windows fill the top 30%. Near the
camera, left and right edges: a banner pole and a brazier stand, dark, out of focus.

**Heroes at 2.** Both on the front tier, 2.6 m apart, either side of the centre line. Behind them the two
upper tiers hold lit candle stands, a standard on a pole, and the closed keep door. The tiers read as
architecture, not as empty seats.

**Heroes at 8.** Three tiers, each 0.9 m higher than the one in front: 3 on the front tier, 3 on the middle,
2 on top, placed in the gaps of the tier in front (a brick pattern) so every face and weapon is in the
clear. Order is fixed: heroes take their places in unlock order, front tier first. A hero never changes
place.

**Locked hero.** Stands in his place, unlit, with a thin cold rim light from the windows. You see his outline
and his weapon, not his face.

**Switching.** Nothing moves but light. The warm key light leaves the old hero and lands on the new one in
0.3 s. The candle stand nearest him brightens. The others fall to about 45% brightness, still readable. The
chosen hero's idle is the battle idle; the others use the same idle (no new animation). Because the camera
is fixed, a hero on the top tier is chosen at 25% height; the look row and the plate give the close read.

**Looks and first skill.** The look row sits bottom left (x 60 to 520, y 890 to 1040), next to the strip,
labelled LOOK. The first bust in the row is larger (150 x 150): it is the chosen look, rendered large, so a
back-tier hero's costume is still easy to read. First skill in the info panel on the right.

**Art needed.** PolygonDarkFortress stairs or platform pieces for three tiers, wall, door, arched windows,
pillars, braziers, banners; PolygonDarkFantasy candle stands and chains; PolygonParticleFX small fires,
embers, ground mist; Sidekick heroes; the owned battle idles; the same INTERFACE Dark Fantasy kit. The built
hall's light rigs, look swap and bust renders are reused. New: the tier set, one fixed camera per roster
size, a key light that moves between up to 10 marks instead of 2.

**Risks.**
- A greatsword held upright on the front tier can cover a face on the tier behind. The brick pattern and the
  0.9 m rise are there to stop it; the still must prove it.
- With 2 heroes the steps can look empty. The still is the 2-hero state for this reason.
- At 10 the top-tier heroes are 25% of screen height (270 px). That is still larger than a hero in battle,
  but it is the floor. Above 10, the layout needs a fourth tier or a new plan.
- Ten lit characters on screen: a builder should check frame time. All are idle and the camera is fixed, so
  this should be modest.

> [!note] Inference
> This is the only direction where the growing roster is itself the picture. Diablo IV's players missed the
> group when it was removed; Risk of Rain 2 and Vampire Survivors show that a dark figure with a plain unlock
> line is enough to make a locked hero a goal. I have not seen a game use tiered steps with a fixed front-on
> camera for this, but I did not search for one either.

### Direction 3: The Gate

**5-second read.** One hero, alone, small against a huge closed gate at dusk. Sky behind the wall. He is about
to walk out. The roster is a strip of plates at the bottom.

**Camera and framing.** Lens 38 degrees, camera low (1.2 m) and 8 m back, tilted up slightly so the gate
towers. The hero stands at x 760, feet at y 830, head at y 440: **36% of screen height**. The gate and wall
fill the frame behind him to the top. Above the wall, a strip of dusk sky: deep teal falling to a low
ember-orange band at the horizon. Two large gate braziers left and right, well away from his head. Road
stones and dry grass in the bottom 23% of the frame. A leaning banner pole near the camera, right edge, dark.

**Heroes at 2 and at 8.** Only the chosen hero stands in the scene. The strip shows 2 plates or 8. The
picture is the same size and quality at any roster size.

**Locked hero.** He stands at the gate as a dark figure against the sky band, rim light only, braziers low.

**Switching.** The braziers dip for 0.15 s, the hero is swapped in the dip, the braziers flare back up for
0.25 s. No walk, no fade through black. Total 0.4 s.

**Looks and first skill.** Look row under the hero at x 550 to 970, y 880 to 980. First skill in the info
panel on the right.

**Art needed.** PolygonDarkFortress gate, wall, towers, braziers, banners; PolygonNatureBiomes ground, dry
grass and rocks; a sky gradient (light and sky settings, no material tint); PolygonParticleFX fire, embers,
drifting dust; Sidekick heroes; owned idles; the INTERFACE Dark Fantasy kit. The built look swap, bust
renders and panels are reused.

**Risks.** You never see your band together, so a new hero is only a new plate. It is the pattern Diablo IV
moved to and some of its players called colder. Outdoor dusk light is new for this screen: the first render
must show it is rich and not grey. The hero in front of a tall dark gate needs a strong rim to separate.

### Direction 4: The Arcade (the flat option)

**5-second read.** A stone arcade across the whole screen: a row of tall pointed arches, one hero standing in
each, like saints in a cathedral wall. The chosen arch is wide and lit; the others are narrow.

**Camera and framing.** No 3D camera on the screen. Each hero is a full-body render (made with the existing
bust renderer, pulled back) set inside an arch frame built from owned UI frames and a rendered stone arch.
The arches run from x 60 to 1420, y 110 to 860. The chosen arch is 520 wide; the hero in it is 62% of screen
height, full body with floor under his feet and stone above his head, so it does not read as a close-up. The
other arches are 120 to 400 wide, showing a centre slice of each hero.

**Heroes at 2.** Two arches, each 660 wide. No accordion yet. This is close to the two-card screen the game
had before, and that is its weak point.

**Heroes at 8.** One wide arch and seven narrow ones (about 120 each). All eight are visible at once.

**Locked hero.** His arch shows the render lit low with a padlock at the keystone.

**Switching.** The arches slide: the old one narrows, the new one widens, 0.25 s.

**Looks and first skill.** Look row inside the bottom of the wide arch. First skill in the info panel on the
right. The roster strip is not needed here; the arches are the strip.

**Art needed.** One stone arch render from PolygonDarkFortress pieces; full-body renders per hero and look;
the INTERFACE Dark Fantasy frames and plates. No live scene, no lights at run time.

**Risks.** The owner called the first card screen "bland" and asked for a place. This is a better-looking
card screen, not a place. A 120 px slice of a hero is hard to read. I list it because it is the pattern that
holds 10 or more with the least trouble, not because I think he will like it.

---

## 5. Recommendation

**Direction 2, The War Band on the Steps.**

- It answers the complaint directly. The camera is fixed and wide; the chosen hero is 34 to 42% of the
  screen, with floor, air and depth.
- It answers the roster question with the picture itself: 2 heroes now, 10 later, the same frame, the steps
  filling up. Locked heroes are dark figures in their places; unannounced heroes do not exist on screen.
- It needs no new animation and no camera moves, so there is little to polish and little to go wrong.
- It is not the Halls of Torment layout: front-on at eye level, tiers, no camp, no ring, no battle camera.

**If the owner wants the fastest result instead:** Direction 1. It is the built hall with a new lens, more
arches and a sliding camera.

**What I would not do:** Direction 4, unless the roster is expected to pass 12.

**Open questions for the owner (one at a time, after he picks):**
1. Should a locked hero be shown before he can be opened, or only once his condition is close?
2. At 2 heroes, are both open from the start, or is the Sorcerer locked first?

---

## 6. One still per direction (for Opus agents to render)

Each still is 1920x1080, a player-build capture, UI on, with **today's roster: Knight-Marshal chosen,
Sorcerer open and not chosen**. Use the "Knight" look for the Knight and a Sorcerer look that does not read
purple. No stand-in art: every panel, frame and button is an owned sprite.

| Direction | The still must show |
|---|---|
| 1. The Long Hall | Lens 34 degrees. Knight in the centre arch at x 800, 40% of screen height, 200 px of floor under his feet, vault above. Sorcerer in the arch to the right, slightly dimmer, fully clear of all UI. Left arch with brazier and banner. Dark pillar near camera at the left edge. Info panel right, look row under the Knight, strip of 2 plates bottom centre, BEGIN under the info panel |
| 2. The War Band | Lens 32 degrees, camera 9 m, straight on, fixed. Knight and Sorcerer on the front tier, 2.6 m apart, centred at x 760, each about 42% of screen height. Two empty upper tiers dressed with candle stands, a standard and the keep door. Flagstones and low mist in the bottom 22%. Warm key on the Knight, Sorcerer at 45%, cold window light from behind. Info panel right, look row bottom left with the large chosen bust, strip of 2 plates bottom centre, BEGIN |
| 2b. Scaling proof (only if 2 is liked) | Same camera at 13 m. Eight places on three tiers (3, 3, 2). Fill the six extra places with the two heroes' other looks as **layout placeholders**, four of them unlit as locked. Strip of 8 plates. This still is marked "placeholder heroes" and is only there to prove faces and weapons do not cover each other |
| 3. The Gate | Lens 38 degrees, camera at 1.2 m, 8 m back. Knight alone at x 760, 36% of screen height, before the closed gate. Teal-to-ember dusk sky above the wall. Two gate braziers well clear of his head. Info panel right, look row under him, strip of 2 plates, BEGIN |
| 4. The Arcade | Two arches, 660 wide each, Knight's lit and chosen, Sorcerer's lit lower. Full-body renders with floor and stone above. Look row inside the Knight's arch. Info panel right, BEGIN |

**Checks on every still before the owner sees it**
- The chosen hero's height is within 3 points of the percentage given.
- No hero, weapon or hat is under a panel.
- The hero's face is brighter than any fire in the frame.
- UI covers 20% of the screen or less.
- No text is cut or overflowing; every picker has its label (HERO, LOOK, FIRST SKILL).
- No red, no magenta, nothing purple on the Sorcerer, no grey wash.
