# Hero-select screen: research and 3 options (Fable, 2026-12-04)

**Design only. Nothing is built.** Roadmap step 11: remove character creation, replace it with a hero-select
screen. The owner's note on today's screen: "looking really bland.. maybe having something as Halls of Torment has".

**Units:** layout units on a 1920x1080 canvas, origin top-left, as in `menu_style_and_pause.md`.

---

## 1. What we have today (read from the code)

| Thing | Today | Source |
|---|---|---|
| Screen | An iron window "CHOOSE YOUR HERO" with two 855x724 cards side by side | `GMHeroSelectScreen.cs` |
| Hero shown | A 330x520 live render in a small bay on each card | same |
| Text per card | Name banner, WEAPON, ATTACK, 2 rune sockets, one story line, CAMPAIGN line | same |
| Buttons | Per card: START A CAMPAIGN or CONTINUE CAMPAIGN, plus START A NEW ONE (hold to confirm) | same |
| After picking | Knight goes to a create-hero screen (look editor, name entry). Sorcerer skips it | `GM.cs` |
| Heroes | Knight-Marshal (320 life, greatsword), Sorcerer (240 life, staff) | `HeroKit.cs` |
| Knight looks | Worn soldier; Knight, Dark knight, Grave champion after 1, 3, 5 Lord wins | `KnightLooks.cs`, `KnightLooksBuild.cs` |

**Why it reads as bland:** the hero is a small picture inside a box inside a box. Two thirds of the screen is
flat panel and labels. Nothing on screen is a place. Looks, the reward for beating Lords, are not shown at all.

---

## 2. Research

### 2.1 Halls of Torment: what the screen really does

Checked 2026-12-04 from two in-game captures of the screen and the reviews below. I looked at the captures
myself; I did not play the game today.

| Part | What it does |
|---|---|
| Where | Not a menu. It is the **camp**, a real place drawn with the same top-down camera as a battle. No window, no cards |
| Heroes | Every unlocked hero **stands in a loose ring around a campfire**, at game size (small, about 6% of screen height), idling |
| Prompt | Bottom centre, plain serif text: "Choose a hero!" When you point at a hero, this becomes the hero's name |
| Pointing | The hero you point at gets a thin **bright outline** (red in their game). Nothing else moves |
| Left panel | Dark panel with a thin gold frame: name; Base Health, Base Defense, Block Strength, Regeneration, Movement Speed; one plain line on how the hero plays; "Each level up:" and 4 green bonus lines |
| Right panel | Same frame: the starting weapon's icon and name, two tag words, one line on what it does, then Damage, Crit Chance, Crit Bonus, Attack Speed and one special number |
| Other UI | A MENU button top right, the gold count bottom left. That is all |
| Locked heroes | **Not shown.** The 2023 capture has 5 heroes at the fire, the 2024 capture about 10. The ring fills as you unlock. How to unlock a hero is in the quest list at the camp, not on this screen |
| Camp props | A big chained gate with glowing eyes at the back (the way into the halls), candles, gold shrine statues, a stone board, a chest. Each is a thing you can use, none has a text sign |
| Light | One warm orange fire in the middle is the key light. Everything else falls to deep red-brown and black at the edges. Small candle and torch points far out. Saturated and dark, never grey |
| Camera | Fixed. The battle camera. No zoom, no turn |
| Mood | Quiet before the descent. The heroes look like a party waiting for you |

**Why it feels rich**
1. It is a place in the world, not a form. You are already in the game.
2. The fire gives one strong warm light and deep dark around it, so the eye has a centre.
3. The roster is physical: you see your collection standing there, and it grows.
4. The panels float on the scene and hold real numbers, so the text is useful, not decoration.
5. The gate behind them says where you go next without a word.

> [!note] Inference
> Half of the richness is the head count. With 10 heroes the ring looks like a war band. With 2 it would look
> empty. Any Gravemarch match has to fill the camp with props and light, not with heroes we do not have.

**Sources**
- [Dot Esports tier list, in-game capture of the select screen with the Exterminator panels](https://dotesports.com/general/news/halls-of-torment-tier-list) (image dated 2024-10)
  (the capture itself: `https://dotesports.com/wp-content/uploads/2024/10/C-tier.jpg`)
- [IGN guide "All Characters and How to Unlock", capture "Hero_selection"](https://oyster.ignimgs.com/mediawiki/apis.ign.com/halls-of-torment/d/d1/Hero_selection.jpg) (about 2023 by the image search's dating; seen as a preview, the IGN page itself was not opened)
- [Wikipedia: Halls of Torment](https://en.wikipedia.org/wiki/Halls_of_Torment): 11 heroes, start as the Swordsman, pre-rendered look of 1990s RPGs, full release 2024-09-24
- [Playday review](https://playday.one/2025/10/28/halls-of-torment-review/) (2025-10-28): heroes are picked "at a bonfire"
- [Gaming Pastime review](https://gamingpastime.com/halls-of-torment-review/) (2026-06-05): "dark and gritty look", pre-rendered retro style
- [Attack of the Fanboy](https://attackofthefanboy.com/guides/how-to-unlock-all-characters-in-halls-of-torment/) and [Gamezebo](https://www.gamezebo.com/walkthroughs/halls-of-torment-characters/) unlock guides: each hero unlocks from one named quest (beat a boss, survive to a time, kill a count)
- Not reached: the game's wiki (blocked) and video. The outline colour and panel wording come from one capture.

### 2.2 Other select screens with a dark, serious tone

Only the lines with a link were checked today. The rest is from my knowledge of these games, **not checked
against a capture today**; treat it as a pointer, not a fact.

| Game | What its screen does | What it does well |
|---|---|---|
| Darkest Dungeon II | Each run starts at the Crossroads, where you pick 4 heroes, their path and skills ([wiki](https://darkestdungeon.wiki.gg/wiki/Heroes_(Darkest_Dungeon_II))). Heroes stand full-size in a dark roadside scene; only some are open at the start and the rest are bought with Candles of Hope | Close, life-size heroes under one hard light. You read the costume, so a new look would matter |
| Death Must Die | One hero at a time with a large painted portrait; each hero has "Signs" (variants) earned by named feats such as "Defeat the Baron with each character" ([Prima Games](https://primagames.com/tips/death-must-die-how-to-unlock-characters)) | A locked variant says exactly what to do. The chase is on the select screen |
| Brotato | A grid of small icons with one big stat panel. Locked entries show a silhouette and a hint ([ludo.guide](https://www.ludo.guide/guide/brotato/weapon-item-unlocks)) | Fast and clear. Wrong tone for us: flat and bright |
| Hades | No hero select. Weapons sit on stands in a courtyard and you walk up to one | Choice as a prop in a place, no sign needed |

**What to take:** the place and the fire from Halls of Torment; the life-size read of a costume from Darkest
Dungeon II; the plain "do this to unlock" line from Death Must Die.

---

## 3. The three options

All three share section 4 (what the text says) and section 5 (answers to the owner's questions).

| | A. The March Camp | B. The Muster Hall | C. The Iron Roster |
|---|---|---|---|
| One line | Halls of Torment match: battle camera, heroes at a campfire, two floating panels | Life-size heroes in a torch-lit hall, the chosen one steps into the light | Today's iron window, rebuilt around one big lit hero |
| Hero shown | Live 3D in a scene, game size | Live 3D in a scene, life size | Live 3D render inside a big bay |
| Feels like | The camp before the march | A lord's hall, a duel about to start | A good menu |
| Looks read | In the look row (rendered busts) and on the small hero | Fully, on the hero | Well, on the hero |
| Works with 2 heroes | Needs props to fill the camp | Yes, 2 is enough | Yes |
| Build size | Medium | Large | Small |
| Main risk | Camp looks empty or the hero looks tiny | Close camera shows every grip and clipping flaw | Still a window; may still read as bland |

### Option A: The March Camp (the Halls of Torment match)

**On screen.** No window. The whole screen is a small camp seen with the **battle camera at its nearest zoom**,
fixed. A campfire burns at screen centre, a little below the middle (960, 600). The Knight-Marshal stands left
of the fire, the Sorcerer right of it, both turned to the fire, idling. Behind them at the top of the screen:
a chained crypt door between two pillars, the way to the march. Around the edge, falling into dark: the March
Standard on a pole, a weapon rack, two tombs, a brazier far left and far right, candles on the steps.

| Element | Place | Content |
|---|---|---|
| Hero panel | left, 40..460 x 150..800 | name, life, weapon, play style, attack, starting skill and Domain, Lords beaten |
| Look and weapon panel | right, 1460..1880 x 150..800 | the look's name and one line; look row of 4 framed busts; 2 rune sockets |
| Name line | bottom centre, y 880 | "Choose your hero" until one is focused, then the hero's name |
| Campaign line | under the name, y 930 | "Battle 4 of 9 · Level 12" or nothing |
| Begin | bottom centre, y 980, 360 wide | BEGIN or CONTINUE (primary, Gold frame) |
| Start anew | right of Begin, 300 wide | only when a campaign exists; hold to confirm, as today |
| Back | bottom left | BACK |

**How you pick.** Point at a hero, or press left/right. The focused hero gets a thin warm outline (Gold, not
red: red is for elites and Lords), turns a little toward the camera and lifts the weapon to a ready idle. The
fire flares slightly. The other hero keeps the fire idle. Panels change at once. Pick a look and the hero in
the scene changes clothes on the spot.

**Locked heroes.** Halls of Torment leaves them out. With only two heroes we cannot: a locked Sorcerer stands
**back from the fire at the edge of the light**, turned half away, lit only by a faint purple glow on his
staff. Pointing at him shows his panel with the name and, instead of BEGIN, one line saying how to open him.
Heroes that are not in Early Access are not shown at all.

**Light.** The fire is the only key light (Ember orange, 226/128/52). Ground and stone are warm umber and dark
moss, not grey. A low cold-blue moon rim from behind separates the heroes from the dark. Vignette to near
black at the corners. Slow embers rise from the fire; thin ground fog at the far edge.

**Owned art.**
- Scene: PolygonDarkFantasy `SM_Prop_Campfire_Setup`, `SM_Prop_Crypt_Door_Chained`, `SM_Prop_Chain`, `SM_Prop_Tomb`, `SM_Prop_Tomb_Stone`, `SM_Prop_Candle_*`, `SM_Bld_Pillar`, `SM_Bld_Stairs`; PolygonDarkFortress `SM_Prop_Brazier`, `SM_Prop_Banner`, `SM_Prop_Statue_*`; ground from the Harrowmark battlefield set
- FX: PolygonParticleFX `FX_Fire_01`, `FX_Embers_01`, `FX_Dust_Blowing_Soft_01`
- Heroes: Sidekick Knight and Sorcerer in their shipped shader, the game's own battle lighting rig as a base
- UI: the textured iron panels, name banner, sockets and buttons already in `GMMenuStyle` (Synty INTERFACE Dark Fantasy Menus and HUD sprites, LT Museum and Markazi fonts)

**Build: medium.** One small scene, the existing battle camera, the existing hero bodies and look swap, two
panels from the existing kit. New: the outline, the focus pose, look busts rendered once per look.

**Mockup to render (one still, 1920x1080).** Battle camera, nearest zoom, looking at the campfire at (960, 600).
Knight-Marshal in the Dark knight look 2.2 m left of the fire, focused: Gold outline, sword at ready, body
turned 30 degrees to camera. Sorcerer 2.2 m right, fire idle, unlocked. Chained crypt door top centre with
two lit candles each side, March Standard top left, weapon rack and tomb right, braziers at far left and far
right edges, half in the dark. Left panel filled for the Knight-Marshal (section 4). Right panel: "Dark knight",
its one line, four busts (three lit, Grave champion dark with a lock and "Beat 5 Lords"), two rune sockets.
Bottom centre: "KNIGHT-MARSHAL", "Battle 4 of 9 · Level 12", CONTINUE with Gold frame, START ANEW beside it.
A second still of the same frame with the Sorcerer locked at the edge of the light, pointed at.

### Option B: The Muster Hall

**On screen.** A fortress hall seen from chest height, camera 6 m back, slight low angle. Heroes stand in a
row on a stone dais, each about 60% of screen height. The focused hero **steps one pace forward** into the
light of two braziers; the rest stand back in half shadow. The camera slides a little to keep the focused
hero left of centre (x 760), so the right third is free for text.

| Element | Place | Content |
|---|---|---|
| Hero | x 500..1000, feet at y 940 | the focused hero, life size |
| Other heroes | behind, right and left, 80% size by distance | half lit |
| Text column | right, 1260..1860 x 140..760, on one textured panel | name banner, story line, life, weapon, play style, attack, starting skill and Domain, Lords beaten |
| Look row | under the hero, 420..1100 x 960..1050 | 4 framed busts, the picked one with the selection brackets |
| Begin, Start anew, campaign line | right column, y 800..1000 | as in A |
| Back | bottom left | BACK |

**Locked heroes.** A locked hero stands at the back of the dais in full shadow with a single rim light, arms
down, weapon grounded. Focus on him: he does not step forward; the text column shows his name and how to open
him. Locked looks stay as dark busts in the look row.

**Light.** Two braziers left and right of the dais (Ember), a cold shaft from a high window behind. Dark
umber stone, deep red-brown banner cloth (not bright red) behind the dais, black beyond the pillars.

**Owned art.** PolygonDarkFortress `SM_Bld_Pillar`, `SM_Bld_Wall_Arch`, `SM_Bld_Stairs_Tiles`, `SM_Prop_Brazier`,
`SM_Prop_Banner`, `SM_Prop_Throne_01_Damaged`, `SM_Prop_Statue_*`, `SM_Prop_Chain`; ParticleFX fire, embers,
dust; Sidekick heroes; AnimationIdles and AnimationSwordCombat for the step and ready pose; the same UI kit.

**Build: large.** New scene and a new close-up light setup, step-forward and step-back blends with no foot
slide, camera slide, and a full-size check of every look's hands, grip and cloth. Close cameras are where our
weapon-grip and clipping faults have shown before.

**Mockup to render.** Camera at 1.4 m height, 6 m from the dais, 35 mm look. Knight-Marshal (Dark knight) one
pace forward at x 760, sword point down, both hands on the grip, lit warm from both sides with a cold rim.
Sorcerer two paces back at x 1120, half shadow, purple staff glow. Text column on the right as in the table.
Look row under the Knight with Grave champion dark and locked. CONTINUE with Gold frame.

### Option C: The Iron Roster

**On screen.** The existing iron window stays, re-cut into three parts.

| Element | Place | Content |
|---|---|---|
| Hero list | left, 30..330 | one tall banner plate per hero with a bust and the name; locked heroes dark with a lock |
| Display bay | centre, 350..1150 x 130..900 | the live 3D hero, 800x770, on a stone floor with a cloth banner behind, Ember spotlight from above, slow turn |
| Look row | inside the bay, bottom, 4 framed busts | |
| Detail panel | right, 1170..1890 | name banner, story line, the rows of section 4, rune sockets, campaign line, BEGIN / CONTINUE, START ANEW |

**Locked heroes.** Dark plate in the list. Selected: the bay shows the hero unlit with a rim light; the detail
panel shows how to open him in place of BEGIN.

**Owned art.** Only the UI kit, `GMCrest`, the dressing kit from `menu_dressing.md`, one floor tile and one
banner from PolygonDarkFortress inside the bay, Sidekick heroes.

**Build: small.** Mostly a re-layout of `GMHeroSelectScreen.cs` with one render instead of two.

**Mockup to render.** The window at 1920x1080. Knight-Marshal plate selected (Gold trim, brackets), Sorcerer
plate below. Bay: Knight in Dark knight, three-quarter view, Ember top light, deep umber cloth behind. Look
row with Grave champion locked. Detail panel filled, CONTINUE with Gold frame.

---

## 4. What the text says (all options)

Plain words, no rank numbers, no "coming at rank" teasers. Every line must pass `VerifyTextFit`.

| Row | Knight-Marshal | Sorcerer |
|---|---|---|
| Name | KNIGHT-MARSHAL | SORCERER |
| Story (one line, max 70 letters) | "Fights in the thick of the crowd with a two-handed greatsword." (in code today) | "Keeps his distance and kills with bolts and spells." (in code today) |
| Life | 320 | 240 |
| Weapon | Greatsword | Staff |
| Play style | Close. Hits many at once. | Far. Fast bolts, weak up close. |
| Attack | Weapon Attack: "You swing your weapon at nearby foes." | Staff Bolt: "A bolt flies from your staff at the nearest foe and passes through it." |
| Starting skill and Domain | ⬜ builder reads it from the game data; do not invent | ⬜ same, after his kit is done |
| Runes | 2 sockets, with the socketed rune stones | 2 sockets on the staff |
| Lords beaten | "Lords beaten: 3" | "Lords beaten: 0" |
| Best tier | Hidden until difficulty tiers ship (step 10). Then "Hardest tier won: <tier name>" | same |
| Look row | Worn soldier, Knight, Dark knight, Grave champion | his looks, once step 11 gives them Lord-win unlocks |
| Locked look | dark bust, lock, "Beat 3 Lords" and under it "2 of 3" | same pattern |

Play-style lines are my wording; the owner can change them.

---

## 5. The owner's questions: my recommendation

| # | Question | Recommendation | Why |
|---|---|---|---|
| a | Sorcerer now or locked? | **Locked until his fixed-staff kit is done.** He is on screen, dark, with "The Sorcerer is not ready yet." A debug switch keeps him playable in the sandbox. When the kit is done, the lock becomes a real one: "Beat the first Lord as the Knight-Marshal." | Showing an unfinished hero as ready breaks the first impression. A real unlock gives hour 1 a goal, as Halls of Torment (start as Swordsman) and Death Must Die do. The owner decides if he wants the Lord unlock or the Sorcerer open from the start |
| b | The hero's name | **The title only: "Knight-Marshal", "Sorcerer".** No personal name | Halls of Torment names heroes by role. Later looks close the helm, so a named face means little. Nothing to invent or localise |
| c | Looks | **Yes, pick any unlocked look here**, any time, also mid-campaign (it changes nothing but the look). Locked looks: a dark, unlit bust in the same textured frame with a lock and "Beat 3 Lords" plus progress | It is the only place left to see the Lord-win reward now that the look editor is gone. Dark render, not a grey fill |
| d | Live 3D or portrait | **Both: the hero is live 3D in the scene; the look row uses rendered busts** made from the same rig | Live 3D gives the place and the instant costume change; busts make a look readable at a glance even when the hero is small (option A) |
| e | Continue and Start anew | **One primary button at bottom centre** that reads BEGIN, or CONTINUE when that hero has a campaign, with "Battle 4 of 9 · Level 12" above it. START ANEW is a smaller button beside it, only when a campaign exists, hold to confirm with today's dialog | Matches the plan's "one Begin button". The dangerous action is small and guarded |

---

## 6. My pick

**Option A, The March Camp**, shown first as one still.

- It is what the owner asked for, and his rule is to match the named game's layout, camera and light first.
- It reuses the battle camera, hero scale and light that are already checked in the player, so a close-up
  cannot expose grip or clipping faults (option B's risk).
- The camp can grow: later heroes join the fire, which is the chase Halls of Torment's screen shows.

**The risk, said plainly:** with two heroes the camp can look empty and the hero small. The first still
answers that. If the owner finds the hero too small, option B is the next shot, not a bigger zoom on A.

**Order of work if A is chosen:** one still of the mockup for the owner; then the scene and panels; then the
look busts and locks; then remove the create-hero screen and name entry.
