# Character select: four designs (Fable, 2026-12-19)

**Design only. Nothing here is built or decided.** Input: `charsel_research_2026-12-19.md`, today's captures in
`Temp/charsel_now/`, `hero_select_options_v2.md`, `ui_redesign/design.md`. One 1920x1080 still per design.
Units: pixels, origin top-left, boxes are `x, y, w × h`, about ±20 px.

## 0. Shared by all four

**What every design fixes.** One screen flow with **one** start button, called **MARCH**. The setup sits beside the
hero it changes. No "Chosen when you begin." slot. One hero picker, one look picker.

**Lessons from the two earlier rejections.** The card screen was "bland", the hall was "too zoomed in". So in every
design: the hero's body is at most 40% of screen height (430 px), floor shows under the feet, there is air above
the head, and a real game scene or hero render is always on screen.

**Sample state for every still.** Knight-Marshal chosen. Setup Rimebound, Frost banner 6 of 6, so he wears Rimebound
armour. 3 Lords beaten. Hilt socket holds Echo, tip socket empty. Night chosen, Storm locked. No march running.

**Strings (use exactly).**

| Thing | Text |
|---|---|
| Heroes | KNIGHT-MARSHAL · "Fights in the thick of the crowd with a two-handed greatsword." / SORCERER |
| Setups, Knight | Oathsworn (open) · Rimebound (open) · Headsman (open) · Red Marshal (locked) · Gravebreaker (locked) |
| Rule setups | The Penitent (open) · The Lone Hand (locked) |
| Rimebound detail | "Frost" · YOU BEGIN WITH · RIME SWEEP · "A low sweep that Chills every foe it hits." · YOUR GREATSWORD · "Your sword hits Chill foes." |
| Other skill names | Headsman: Marking Thrust · Red Marshal: Rending Flurry · Gravebreaker: Bonebreaker · Oathsworn: "Greatsword only" |
| Rule setup text | "No flask. Each kill heals you a little." / "Three skill slots, not six. Your main attack deals 50% more damage." |
| Lock lines | "Finish any Blood Path with the Knight-Marshal." · "Finish any Bone Path with the Knight-Marshal." · "Finish both Paths of your main attack." |
| Looks (one row, label LOOK) | Worn soldier · Knight · Dark knight ("Beat 8 Lords") · Grave champion ("Beat 20 Lords") · **Rimebound armour** (worn) |
| Armour progress | "Frost Paths 6 of 6". Not full yet: "Finish every Frost Path with the Knight-Marshal." |
| Runes | HILT SOCKET · "Echo" · "The strike repeats 0.4 s later at 60%." / TIP SOCKET · "Empty" · "Win runes from Captains on the march." |
| Difficulty (label DIFFICULTY) | "Night" (chosen) · "Storm" (padlock) · "Defeat the Pale Regent to open the Storm." |
| Buttons | MARCH · BACK · DEEDS |

**The look row.** The setup's armour is the fifth tile of the same LOOK row, so the look is shown once. It appears
only when a Frost, Hex, Blood or Bone setup is chosen. It is worn by default once earned. (Today it is forced; see
open points.)

**Runes.** No bare sockets. A filled socket shows icon, name and its sentence. An empty socket says "Empty" and how
to fill it. With no rune kept at all, the RUNES block is not drawn. Clicking a socket opens the existing rune pouch.

**A running march.** MARCH reads **CONTINUE**, with the line "Battle 5 of 14 · Level 12 · Rimebound" above it. Setup,
runes and difficulty show the march's own values and cannot be changed. A second, smaller button reads START ANEW
(today's confirm dialog stays).

**Text.** Pirata One for names and titles (26 to 64 px). LT Museum Bold for everything else, **24 px minimum**.
Captions are 24 px, bronze, spaced. No key caps. No "pays", "Fork", "line".

**Owned art (all four).**

| Part | Source |
|---|---|
| Window | `SPR_DarkFantasyMenus_Frame_Box_Large_04` + `_Background`, tinted dark slate over `GM_CardLeather` grain |
| Plates, tiles | `SPR_DarkFantasy_Frame_Box_Medium_05_Variant_01` frame, `Frame_Box_Medium_23_Background` tinted |
| Buttons | `SPR_DarkFantasyMenus_Frame_Bar_Large_17` + `_Background`. MARCH has the gold frame tint and `FX_Glow_01` |
| Rune socket | `SPR_DarkFantasy_Ring_Small_12_Variant_01` + `_Background` |
| Skill and setup icon sockets | The game's own octagon sockets and icons: crop from `Temp/charsel_now/save2/setupaudit/*_1920x1080.png` |
| Domain cloth | The game's banner cloth: crop from the same captures (each banner about 180 × 380 at y 205) |
| Domain icons | `ICON_DarkFantasy_Status_Cold_01`, `Cursed_01`, `Bleeding_01`, `BrokenBones_01`, in the game's Domain ink |
| Rules, pips, glow, padlock | `Line_Horizontal_02`, `Sigil_Diamond_Medium_01`, `FX_Glow_01`, the `Icons_Menu` padlock used today |
| Knight in Rimebound armour | Stand-in: crop from `setup_knight_unlocked_rimebound_1920x1080.png` (x 1470–1750, y 250–750). Clean cut-out = **new capture** |
| Other armours and looks | Red Marshal and Worn soldier: crops from `setup_knight_locked_redmarshal` and `setup_knight_rule_open_penitent`. Headsman, Gravebreaker, Knight, Dark knight, Grave champion: **new captures** (posed, not the T-pose sheet in `Logs/looks_survey`) |

Menus stay dark grey. Red only on padlocked Blood cloth. Nothing purple on or near the Sorcerer.

---

## 1. The Banner Hall (family A, the camp)

**Idea.** Both heroes stand small in a wide hall, and the setups are the banners hanging on the wall behind them.
**Borrows:** Halls of Torment (heroes in a place, panels round one scene), Hades (the variant is picked at the
thing), Diablo campfire (the group in a place), and our own approved march map (name tag on the thing, one card).

**Flow.** Title → PLAY → Banner Hall → MARCH → battle 1. Click a hero to choose him. Click a banner: he changes
armour on the spot and the card shows that setup. Returning player: **2 clicks**. First-time player: **2 clicks**
(Knight, Oathsworn and Night are already chosen; the locked banners teach what to chase).

**Layout.**

| Element | Box | Content |
|---|---|---|
| Scene | full screen | Hall, 35° lens, camera still. Floor visible to the bottom edge. Fire dimmer than the faces |
| BACK, DEEDS | 28, 28, 170 × 56 and 210, 28, 200 × 56 | |
| Captions | 400, 66 and 1250, 66 | "SETUP" and "RULE SETUPS" |
| Seven banners on the wall | y 110–400, each 140 wide, centres x 480, 640, 800, 960, 1120, 1330, 1500 | 3D cloth with the setup icon. Rimebound lit, gold glow. Locked: real cloth lit low + padlock |
| Name tags | under each banner, y 410–450 | Pirata One 26: OATHSWORN, RIMEBOUND (gold), HEADSMAN, RED MARSHAL, GRAVEBREAKER, THE PENITENT, THE LONE HAND |
| Knight (chosen) | feet at 800, 880; body 320 px tall, sword tip near y 430 | Rimebound armour, warm key light |
| Sorcerer | feet at 1140, 880; 340 px with hat | Cool low light, fully readable |
| Hero tags | 690, 896, 220 × 44 and 1050, 896, 180 × 44 | "KNIGHT-MARSHAL" (gold), "SORCERER". The figures are the picker; no hero strip |
| LOOK row | 580, 950, 460 × 122 | "LOOK · Rimebound armour" (24 px), then five 84 px busts; two with padlock. Focused locked bust shows "Beat 8 Lords" in place of the name |
| Setup card | 40, 470, 430 × 440 | RIMEBOUND (44) · Frost icon "Frost" · YOU BEGIN WITH · 72 px socket + RIME SWEEP (30) + its sentence · YOUR GREATSWORD · sentence · "Frost Paths 6 of 6" |
| March plate | 1500, 470, 380 × 420 | RUNES: two rows as in §0 (56 px sockets). DIFFICULTY: "Night" and "Storm" plates 170 × 52, lock line under |
| MARCH | 1500, 950, 380 × 76 | |

**Art.** New capture needed: the hall at a 35° lens with both heroes at this size, the Knight in Rimebound armour,
and seven banners on the wall. Stand-in for the still: the hall from `Temp/charsel_now/hall/hall_knight_look0.png`
scaled to 65% over a dark extension, with banner crops from the setup captures.

**Strengths.** A place, both heroes together, the banner and the armour change in front of you. UI covers about 21%.
**Risks.** It is still the hall, which the owner has turned down twice. Seven banners behind two heroes may read
busy. With two heroes the group is thin.
**Build cost: large.** New camera and light, clickable scene banners, live armour swap, the setup picker rebuilt
into the scene.

---

## 2. The Armoury (family B, one screen)

**Idea.** One hero stands in the hall on the left; one window on the right holds SETUP, RUNES and DIFFICULTY in
reading order, ending in MARCH.
**Borrows:** Risk of Rain 2 (loadout on the select screen), Monster Train (variant beside its owner), Diablo IV
2.0 (one class shown alone, overview on the right), Slay the Spire (difficulty on the same screen, made larger).

**Flow.** Title → PLAY → Armoury → MARCH → battle 1. Returning: **2 clicks**. First time: **2 clicks**.

**Layout.**

| Element | Box | Content |
|---|---|---|
| Scene | x 0–960 | The hall, wide lens, 40% darker than today, only the chosen hero in it |
| BACK, DEEDS | 28, 28, 170 × 56 and 210, 28, 200 × 56 | |
| HERO tabs | caption 150, 128; plates 250, 110, 280 × 64 and 546, 110, 220 × 64 | "HERO" · "KNIGHT-MARSHAL" (gold frame) · "SORCERER" |
| Hero | feet at 540, 900; body 430 px tall, sword tip near y 300 | Knight in Rimebound armour, floor under him |
| Hero line | 200, 196, 700 × 64 | The Knight's one line, 24 px, two lines |
| LOOK row | 250, 930, 600 × 124 | "LOOK · Rimebound armour", five 92 px busts |
| Window | 960, 40, 920 × 1000 | |
| SETUP caption | 1000, 70 | "SETUP" |
| Setup list | 990, 110, 290 × 470 | Seven rows of 64 px: 48 px icon + name in Pirata One 28. Rimebound row gold. Red Marshal, Gravebreaker, The Lone Hand with padlock. A thin rule and the caption "RULE SETUPS" before the last two |
| Setup detail | 1310, 110, 540 × 470 | RIMEBOUND (48) · "Frost" · YOU BEGIN WITH · 80 px socket + RIME SWEEP (34) + sentence · YOUR GREATSWORD · 64 px socket + sentence · "Frost Paths 6 of 6" with a full bar. A locked setup shows the same kit, then its lock line in place of the bar |
| RUNES caption | 1000, 610 | "RUNES" |
| Rune tiles | 1000, 646, 420 × 160 and 1436, 646, 420 × 160 | 72 px socket + the three text rows from §0 |
| DIFFICULTY | caption 1000, 836; plates 1000, 876, 180 × 56 and 1190, 876, 180 × 56; line 1000, 946 | |
| MARCH | 1440, 890, 416 × 88 | |

**Art.** New capture: one hero in the hall at this size (wide lens), per look. Stand-in: hall background from the
hall capture, darkened, with the Rimebound crop on top.

**Strengths.** Fixes the empty slot, the two begin buttons, the doubled look and the scattered parts in one move.
Every choice is visible at once and reads top to bottom.
**Risks.** The window is half the screen; it can feel like a form if the hero side is weak. Only one hero on screen.
**Build cost: medium.** One new screen that merges the hall panel and the setup picker. All data and the hall stage
exist; the stage needs a one-hero camera pose.

---

## 3. The Two Steps (family C, stepped)

**Idea.** Step one picks the hero, step two fills the screen with his seven setups as tall cards, each showing him
in that setup's look.
**Borrows:** Deep Rock Galactic: Survivor (class, then class mod), Brotato (hero, weapon, Danger), 20 Minutes Till
Dawn (progress marks on the tile), Death Must Die (exact unlock lines on the variant).

**Flow.** Title → PLAY → HERO step → SETUP step → MARCH → battle 1. A returning player lands on the SETUP step with
his last hero and setup: **2 clicks**. First time: **3 clicks** (PLAY, hero, MARCH). **The still is the SETUP step.**

**HERO step (not the still).** Two halves, 960 wide each. Each: the hero 400 px tall in the hall, name in Pirata
One 64, his one line, and two marks: "Lords beaten 3" and "Setups open 4 of 7". Clicking a half moves on.

**SETUP step layout.**

| Element | Box | Content |
|---|---|---|
| Background | full screen | The hall capture, blurred and darkened 60%, under the pack vignette |
| BACK, DEEDS | 28, 24, 170 × 56 and 210, 24, 200 × 56 | BACK returns to the HERO step and keeps every choice |
| Trail | 440, 24, 300 × 56 and 752, 24, 200 × 56 | "HERO · Knight-Marshal" (click to change) and "SETUP" (gold) |
| Seven cards | y 110–770, each 240 × 660, 16 px gaps, x 72–1848 | Order: Oathsworn, Rimebound, Headsman, Red Marshal, Gravebreaker, The Penitent, The Lone Hand |
| Card picture | top 340 px | Domain cloth behind the hero, hero 300 px tall in that setup's look |
| Card text | below the picture | Name in Pirata One 34 · Domain icon + word ("Frost"; rule setups: "Rule setup") · skill name 26 px ("Rime Sweep") |
| Chosen card (Rimebound) | raised 20 px, gold frame and glow | Adds a labelled row under the picture: "LOOK" with left and right arrow buttons round "Rimebound armour" |
| Locked cards | picture lit low, padlock top right | The lock line replaces the skill name, three lines at 24 px |
| Detail band | 72, 800, 820 × 240 | YOU BEGIN WITH · RIME SWEEP + sentence · YOUR GREATSWORD · sentence |
| RUNES | 920, 800, 480 × 240 | Two rows: 56 px socket, name, sentence (§0) |
| DIFFICULTY | 1430, 800, 418 × 130 | Caption, "Night" and "Storm" plates 200 × 52, lock line |
| MARCH | 1430, 950, 418 × 84 | |

**Art.** Seven hero renders per hero, about 240 × 340. Existing crops cover Rimebound, Red Marshal and Worn soldier
(used for Oathsworn, The Penitent, The Lone Hand). New captures: Headsman and Gravebreaker armour, posed.
Arrow buttons: `SPR_DarkFantasyMenus_Button_Arrow_05_Left` / `_Right`.

**Strengths.** The armours are the chase and they are all on screen, big. One decision per step. Closest to what
horde players know.
**Risks.** One more click for a new player. The look picker is small (arrows, not a row). No place on the main step,
so it can drift toward "bland" if the cards are weak.
**Build cost: medium.** The setup picker becomes cards with live hero renders (the bust render code exists). A new
HERO step replaces the 3D hall panel work.

---

## 4. The War Roll (family D, build cards)

**Idea.** There is no hero step: fourteen cards on two shelves, and each card is a whole kit: hero, setup skill,
weapon change and armour.
**Borrows:** Rogue Legacy 2 (the pick is a full card), Deep Rock Galactic: Survivor (class mod = weapon + stats),
Monster Train (owner and variant as one pairing), Death Must Die (locked variants with exact lines).

**Flow.** Title → PLAY → War Roll → MARCH → battle 1. The last card used is chosen on entry. Returning:
**2 clicks**. First time: **2 clicks**.

**Layout.**

| Element | Box | Content |
|---|---|---|
| Background | full screen | Dark slate window over the blurred hall; no 3D scene |
| BACK, DEEDS | 28, 20, 170 × 52 and 210, 20, 200 × 52 | |
| Shelf 1 heading | 40, 84 | "KNIGHT-MARSHAL" Pirata One 40, then "Lords beaten 3" at 24 px |
| Shelf 1 cards | y 132–512, seven cards 180 × 380, 8 px gaps, x 40–1348 | Same order as design 3 |
| Shelf 2 heading | 40, 536 | "SORCERER" · "Lords beaten 0" |
| Shelf 2 cards | y 584–964 | Unbound, Winter-Sworn, Witch-Marked, Tide-Caller, Bone-Reader, The Penitent, The Lone Hand (Sorcerer sample: only Unbound, Tide-Caller and The Penitent open) |
| Card | 180 × 380 | Picture 180 × 236: hero 210 px tall on Domain cloth. Name in Pirata One 28. Skill name 24 px, up to two lines. Locked: lit low + padlock; its line shows in the panel |
| Chosen card | Rimebound, shelf 1 | Gold frame and glow |
| Panel | 1380, 40, 510 × 1000 | |
| Panel head | 1410, 64 | RIMEBOUND (52) · "Knight-Marshal · Frost" |
| LOOK | 1410, 170, 450 × 130 | "LOOK · Rimebound armour", five 80 px busts |
| Kit | 1410, 320, 450 × 320 | YOU BEGIN WITH · 72 px socket + RIME SWEEP + sentence · YOUR GREATSWORD · sentence · "Frost Paths 6 of 6" |
| RUNES | 1410, 660, 450 × 200 | Two rows (§0), 48 px sockets |
| DIFFICULTY | 1410, 872, 450 × 90 | Caption, "Night" and "Storm" plates 150 × 52 on the caption's row, lock line under |
| MARCH | 1410, 972, 450 × 68 | |

**Art.** Fourteen hero renders, about 180 × 236. Knight crops as in design 3; Sorcerer plain from
`setup_sorcerer_open_1920x1080.png`, Tide-Caller from `setup_sorcerer_unlocked_tidecaller_1920x1080.png`. New
captures: Headsman, Gravebreaker, Winter-Sworn, Witch-Marked, Bone-Reader.

**Strengths.** Everything the game offers on one page; look, skill and progress are said once. Shortest path.
**Risks.** Heroes are small (210 px) and the cards are tight at 24 px text. It is a card screen again, which the
owner once called bland. A third hero needs paging.
**Build cost: medium to large.** Fourteen renders on screen at once (memory, or pre-rendered stills that must be
redone when looks change), and both old screens are replaced.

---

## 5. Comparison

| | 1 Banner Hall | 2 Armoury | 3 Two Steps | 4 War Roll |
|---|---|---|---|---|
| Family | A camp | B one screen | C stepped | D build card |
| Screens | 1 | 1 | 2 | 1 |
| Clicks, returning / first time | 2 / 2 | 2 / 2 | 2 / 3 | 2 / 2 |
| Hero on screen | both, 320 px, in the hall | one, 430 px, in the hall | seven renders, 300 px | fourteen renders, 210 px |
| Setup sits | on the wall behind him | beside him | on a card with him | on a card with him |
| Shows all armours at once | no | no | yes (one hero) | yes (both) |
| Grows to 6+ heroes | weak | good (more tabs) | good (step 1 grid) | weak (paging) |
| Main risk | third try at the hall | reads as a form | no place | small and crowded |
| Build cost | large | medium | medium | medium to large |

**Dominated picks checked.**
- **Oathsworn / Unbound.** On screen the plain start has no skill and no weapon change, so any open Domain setup
  beats it. No screen can hide that. Either the plain start gains something, or it is shown first as the starting
  kit and accepted as such. Owner's call; no design here patches it.
- **Storm.** The screen says only that it is harder. If Storm wins nothing extra, Night beats it. Check the rule
  before the build.
- **The Penitent, The Lone Hand, looks, runes.** Real trade-offs or cosmetic. Fine.

**Open points for the owner.**
1. May the player wear a Lord look while using a setup whose armour is earned? The designs allow it (one LOOK row).
2. "Win runes from Captains on the march." is new wording for the empty socket. Today's is "Socket a rune on the march."

## 6. Recommendation

**Design 2, The Armoury.** It follows the two patterns the research rates highest (the variant beside its owner, one
start button), it removes five of the nine listed anti-patterns in one screen, it keeps a real place behind the
hero, and it is the cheapest of the four to build. **Second choice: Design 3**, if the owner wants the armours as
big pictures; it costs one extra click for new players. Design 1 has the most atmosphere and the most risk. Design
4 is the shortest path and the most cramped.

**Checks on every still before the owner sees it.** No text under 24 px. No empty box. Hero at most 430 px, floor
visible. Every picker labelled. Only owned sprites and game captures; stand-in crops named on the still's note.
