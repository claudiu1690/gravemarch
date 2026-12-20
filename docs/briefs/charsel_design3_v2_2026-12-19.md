# Character select, Design 3 v2: "The Two Steps" (Fable, 2026-12-19)

> Owner 2026-12-19: "Vow" rejected; the word is **Loadout** (rule ones: **Hard loadout**). Replaced throughout.

**Design only. Nothing here is built.** It replaces §3 and §0 of `charsel_designs_2026-12-19.md`.
Facts come from `charsel_states_2026-12-19.md` ("the report") and four strings I read in the code
(`BuildData.cs`, `SorcererSkills.cs`, `Setups.cs`). Strings marked **(new)** do not exist yet. All others exist today.

## 1. The new word for "setup": **Loadout**

| | Word | Why | Clash check |
|---|---|---|---|
| **Pick** | **Loadout** (rule setups: **Hard loadout**) | The names already sound sworn: Oathsworn, Winter-Sworn, Rimebound, The Penitent. Three letters, fits every plate. | None with Domain, Path, Lord, Sigil, rune, banner, Deeds, march, battle. Near "Rune of the Red Pact" in meaning only. "Loadout: Unbound" reads a little odd. |
| Alt 1 | Creed (rule: Strict Creed) | No clash at all. | Less plain. Brings another game to mind. |
| Alt 2 | Calling (rule: Hard Calling) | Plain English. | "Calling: Tide-Caller" repeats itself. |

Rejected: Oath ("Oath: Oathsworn"), Mantle (sounds like a look), Order (reads as a command).

**What a Loadout is, in one sentence (new, for the manual and store page):** "A Loadout is how your hero begins a march."
A Hard loadout is a Loadout with one rule. The heading "THE RULE" stays.

**Every string the rename changes.**

| Screen | Old | New |
|---|---|---|
| Picker | CHOOSE YOUR SETUP | gone; the trail plate reads LOADOUT |
| Picker | SETUPS / RULE SETUPS | LOADOUTS / HARD LOADOUTS |
| Picker | Rule setup | Hard loadout |
| Picker | This setup wears its own look. | This Loadout wears its own look. |
| Picker | This setup keeps your own armour. | This Loadout keeps your own armour. |
| Picker | A Domain setup wears its own look once its banner is full. | A Domain Loadout wears its own look once its banner is full. |
| Hall | SETUP · "Chosen when you begin." | gone with the hall panel |
| DEEDS | SETUP | LOADOUT |
| DEEDS | Opens the setup <name>. | Opens the Loadout <name>. |
| DEEDS, reward | Setup: <name> | Loadout: <name> |
| DEEDS | This setup keeps the look you wear. | This Loadout keeps the look you wear. |
| DEEDS | This setup wears its own look. | This Loadout wears its own look. |
| DEEDS | A setup for either hero. | A Hard loadout for either hero. |
| Reward | NEW SETUP / New setup look | NEW LOADOUT / New Loadout look |
| March end | NEW SETUPS / NEXT SETUP | NEW LOADOUTS / NEXT LOADOUT |

Unchanged: "One rule for the whole march.", "Worn when you begin a march as Rimebound.", every lock sentence.
Code names (`Setups`, `SetupDef`) stay. The four audits that check exact strings need the new words.

## 2. "Lords beaten" is removed

The count only opens Lord looks. It does not help you pick a hero. So the hero card does not show it.

**The hero card shows instead:**
- One plate: **"Loadouts open 4 of 7"** (new). It is the chase, and it is true on day one ("Loadouts open 1 of 7").
- If he has a march running, a gold plate above it: **"On the march"** (new) and "Battle 5 of 14 · Level 12 · Rimebound".
- "New" on the Loadouts plate while one of his Loadouts has not been looked at.

The count lives where it is used: on a locked look. Old "Beat 8 Lords" → **"Defeat 8 Lords as the Knight-Marshal."**
(the DEEDS wording). This also fixes the "Beat 1 Lords" bug: "Defeat 1 Lord as the Knight-Marshal." (new, singular).

## 3. The flow from the title

**The title gets no new buttons.**

| Button | Does |
|---|---|
| CONTINUE | Unchanged. Straight into the last-saved march. No select. Caption as today. |
| NEW GAME | Opens step 1, always. Also where an old save lands after an update. |
| "March again" (march end) | Unchanged: same hero, Loadout, difficulty, look, runes. No select. |
| **"Change Loadout"** (new, march end) | Opens step 2 for that hero. Runes are kept. Shows "New" when a Loadout or the Storm opened this march. Order: March again · Change Loadout · Main menu. |

"Change Loadout" is the fix for the report's gap 2: today a newly opened Loadout is never offered after a march.

**Clicks.** First launch: NEW GAME, hero, MARCH = 3 (same as today). Running march: CONTINUE = 1.

**Step 1, HERO.** As the mockup, with the §2 plates. The last-played hero is focused. Click a hero → step 2.

**Step 2, LOADOUT, has three modes.** The cards and bottom blocks never move. Only the buttons and locks change.

| Mode | When | Buttons (bottom right) | What can change |
|---|---|---|---|
| New march | No march running for this hero | **MARCH** | Loadout, look, difficulty |
| Running | He has a march | **CONTINUE** (main) + START ANEW (smaller, under it) | Look only |
| Start anew | After START ANEW is pressed | **MARCH** (main) + KEEP MY MARCH (new) | Loadout, look, difficulty |

- Above the main button there is always one summary row. New march: "Knight-Marshal · Rimebound · Night" (new).
  Running: "Battle 5 of 14 · Level 12 · Rimebound".
- **Running mode.** The march's Loadout card is the gold one. Other cards are lit normally but cannot be chosen.
  Difficulty reads "This campaign: Night". Enter runs CONTINUE (today it runs START ANEW).
- **Start anew, with no doubled difficulty.** START ANEW opens no dialog. It unlocks the screen. The player picks
  Loadout and difficulty on the screen itself, then presses MARCH. Only then the confirm dialog appears, **with its
  difficulty pick removed**: "START ANEW" / "This ends the Knight-Marshal’s campaign at battle 5. His Deeds and looks
  are kept. His runes are lost." / END IT AND START ANEW / KEEP IT.
- **Where the loss is told.** Twice. In start-anew mode the RUNES caption reads "RUNES · lost when you start anew"
  (new) and the summary row reads "Ends your march at battle 5." (new). Then the dialog says it again.
- Lost: runes owned and socketed. Kept: Deeds, looks, open Loadouts, the Storm.

**Back and Escape.**

| From | Goes to |
|---|---|
| Step 1 | Title |
| Step 2, new march or running | Step 1. Choices are kept. The trail plate "HERO · Knight-Marshal" does the same. |
| Step 2, start anew | Running mode (same as KEEP MY MARCH) |
| Confirm dialog | Closes it (same as KEEP IT) |
| Step 2 opened by "Change Loadout" | The march-end screen |

## 4. Step 2 layout changes from the mockup

| Element | Box | Change |
|---|---|---|
| Captions over cards | y 96 | "LOADOUTS" over cards 1–5, "HARD LOADOUTS" over 6–7 |
| Cards | y 130–770 | Same seven cards. Card text by kind, below |
| Kit band | 72, 800, 700 × 240 | Was 820 wide |
| RUNES | 788, 800, 440 × 240 | Names only; see §6 |
| DIFFICULTY | 1244, 800, 604 × 156 | Wider: caption and plates on one row, up to three text rows under |
| Summary row + main button | 1244, 964, 604 × 76 | Second button (START ANEW / KEEP MY MARCH) is a 220 × 52 plate on the summary row's right |

**Card text.**

| Card kind | Under the name | Foot |
|---|---|---|
| Plain | "Greatsword only" / "Staff Bolt only" (new) | "No Domain" |
| Domain, open | Skill name | Domain icon + "Frost" / "Hex" / "Blood" / "Bone" |
| Strict, open | Its rule sentence | "Hard loadout" |
| Locked | Padlock top right; the lock sentence replaces the text | as above |

**Card picture.** Always true to what he will wear.
- Open Loadout, armour earned and worn: the Loadout armour.
- Open Loadout, armour not earned, and plain and Hard loadouts: his own look.
- Locked Loadout: the Loadout armour lit low on its coloured cloth, with the padlock. This keeps six armours on screen on day one.

**LOOK on the chosen card.** Caption "LOOK", arrows either side of the look's name. The arrows step through every
look he has, open or locked, plus this Loadout's armour on a Domain card. A locked look shows lit low with a padlock, and
its one sentence takes the place of the name. It is a preview: he keeps wearing the last open look.

**Kit band text** (existing picker text, unchanged):
- Domain: YOU BEGIN WITH · skill name · skill sentence | YOUR GREATSWORD or YOUR STAFF BOLT · weapon sentence.
- Strict: THE RULE · Loadout name · rule sentence | YOU BEGIN WITH · "Your Greatsword and no skill in hand."
- Plain: YOU BEGIN WITH · GREATSWORD · its sentence | YOUR SKILLS · "No skill in hand. All six skill slots are your choice."

## 5. State table

Sample hero: the Knight-Marshal unless stated.

| State | Step 1 | Step 2 |
|---|---|---|
| **First launch** | Both cards: "Loadouts open 1 of 7". Knight focused. No march plate. | Oathsworn chosen. Six locked cards with their lock sentences. LOOK: "Worn soldier". RUNES: "No runes yet." block (§6). Night chosen, Storm locked. Summary "Knight-Marshal · Oathsworn · Night". MARCH. |
| **Mid-progress** | "Loadouts open 4 of 7" | The last Loadout used is chosen. If it is locked or unknown, the plain Loadout (today's fallback). |
| **All open** | "Loadouts open 7 of 7" | No padlocks. Nothing else changes; no "all done" text. |
| **One hero on the march** | That card: "On the march" + "Battle 5 of 14 · Level 12 · Rimebound". The other card is normal. | Running mode for him. New-march mode for the other. |
| **Both on the march** | Both cards carry the plate, each with its own row. | Running mode for both. Title CONTINUE still resumes the last-saved one. |
| **Hard loadout chosen** | — | The Penitent card gold. Card: "No flask. Each kill heals you a little." · "Hard loadout". Band: THE RULE version. LOOK: his own looks only. |
| **Locked card focused** | — | The band shows that Loadout's kit. Its right half is replaced by a padlock and the lock sentence. The chosen (gold) card does not change. The summary row still names the chosen Loadout, so MARCH is never unclear. |
| **No runes held** | — | "No runes yet. Win them from Lords and Captains on the march." (new) |
| **Runes held** | — | "HILT · Rune of the First Blow" / "TIP · Empty · Socket a rune on the march." |
| **Sorcerer sockets** | — | Captions HEAD and SHAFT. |
| **Storm locked** | — | "Night" gold, "Storm" with padlock. "Defeat the Pale Regent to open the Storm." |
| **Storm open, Night picked** | — | "Storm: tougher foes. Elite battles give Domain points." (new; replaces "Storm: the Regent has fallen") |
| **Storm open, Storm picked** | — | "Tougher foes. More elite battles. A captain in every last wave." then "Elite battles give Domain points. Lord wins are marked on the DOMAINS tab." (new) |
| **Running march, difficulty** | — | "This campaign: Storm" / "This campaign: Night". Plates do not react. |
| **Loadout armour not earned** | — | Card shows his own look. LOOK steps to "Rimebound armour" as a locked preview: "Finish every Frost Path with the Knight-Marshal." Band foot: "Frost Paths 4 of 6". |
| **Loadout armour earned** | — | Worn by default. LOOK reads "Rimebound armour"; the arrows can swap to any open look. **New code** (today it is forced): one saved yes/no per Loadout. If the owner keeps it forced: no arrows on that card, and "This Loadout wears its own look." under the name. |
| **Right after an unlock** | "New" on that hero's Loadouts plate | The card keeps today's beams, open lock and "New" until it is focused. A Hard loadout shows it for both heroes. |
| **New Lord look** | — | "New" by the LOOK caption until the arrows reach it (new code, small). |
| **1280x720** | Uniform ×0.67; 24 px draws at 16 px. | Run the existing three-size audit. Watch: "Gravebreaker", "Winter-Sworn", "The Lone Hand" at Pirata 34 (may shrink to 26, no lower); The Lone Hand's rule runs four rows in 240 px. If it does not fit, the cards grow to y 790 and the bottom band starts at 810. |

**Difficulty is never remembered** between marches (as today): a new march opens on Night. March again keeps the last one.

**Dominated picks.** Storm is not dominated: it gives elite Domain points. The plain Loadout is still the weakest on
screen (no skill, no weapon change). That is still open from the first brief. Nothing here patches it.

**Keyboard and controller focus path** (no key caps on screen).

| Screen | Path |
|---|---|
| Step 1 | Left/right (or 1/2) moves between heroes. Confirm → step 2. Up → BACK, DEEDS. |
| Step 2 | Opens on the chosen card. Left/right moves across the seven cards; landing on an open card chooses it, landing on a locked card previews it. Down → LOOK (left/right steps the looks). Down → bottom row: HILT, TIP, Night, Storm, main button, second button. Up from the cards → BACK, DEEDS, HERO plate. |
| Confirm | On a card or the main button: MARCH or CONTINUE. On a locked card: nothing. |
| Dialog | Opens on KEEP IT. |

New focus work: LOOK arrows, the two sockets, Night/Storm, the HERO plate, DEEDS. All are mouse-only today.

**The Sorcerer's seven cards.**

| Card | Kind | Under the name | Kit band |
|---|---|---|---|
| Unbound | Plain | Staff Bolt only | STAFF BOLT · "Fire one bolt, then two, then three. The first two casts pierce. The third can burst on impact." |
| Winter-Sworn | Frost | Hoarfrost Field | "A field of frost damages and Chills enemies caught inside." · YOUR STAFF BOLT · "Your Staff Bolts Chill the foes they hit." |
| Witch-Marked | Hex | Witchmark | "A seeking bolt Curses a foe; the Curse jumps on when it dies." · "When a Staff Bolt lands a critical hit, it bursts again where it struck." |
| Tide-Caller | Blood | Red Tide | "A blast around you. Foes are thrown back and Bleed." · "Your Staff Bolts heal you for 5% of their damage." |
| Bone-Reader | Bone | Charnel Skull | "A skull flies at a foe and bounces to four more. Each foe hit turns Brittle." · "When your third Staff Bolt cast hits, a bone circles you to cut damage taken." |
| The Penitent | Strict | No flask. Each kill heals you a little. | THE RULE · "Your Staff Bolt and no skill in hand." |
| The Lone Hand | Strict | Three skill slots, not six. Your main attack deals 50% more damage. | same pattern |

Lock sentences: "Finish any Frost Path with the Sorcerer." (and Hex, Blood, Bone) · "Win a march without drinking a
flask." · "Finish both Paths of your main attack."
**Opus must confirm** against the code before drawing: the picker's `SkillText` for each skill (it may differ from
the skill's card sentence; the Knight's Rime Sweep reads "When a foe is close, you sweep low and Chill everything you
hit." in `BuildData.cs`), the Sorcerer's look names, and each Loadout armour's name from `SetupLooks.Name`.

## 6. Runes on step 2

- **View-only.** Runes can only be socketed on the march map or road. Step 2 does not open the pouch. No new code.
- **Names only in the block.** Each row: socket ring with the rune's icon, the socket caption, the rune's name.
  The long texts (Marrow Crown is three rows) do not fit two to a box at 24 px.
- **The full text shows in the kit band** while a socket is focused or hovered: the rune's name, its Lord, its real text.
  Sockets are in the focus path, so this is not mouse-only.
- **Empty socket:** "Empty" and "Socket a rune on the march." (today's wording, true whether or not the pouch holds runes).
- **No rune held at all:** the block stays, with no sockets drawn: "No runes yet. Win them from Lords and Captains on
  the march." (new). No bare rings, no empty box.
- **Running mode:** the march's runes. **Start-anew mode:** the caption adds "lost when you start anew".
- Real names only: Still Winter, Breaking Ice, First Blow, Black Draught, Red Pact, Open Wound, Marrow Crown, Ossuary
  (each "Rune of the …"). "Echo" is gone.

## 7. Mockups for Opus (8 screens, 1920x1080)

Shared on every step 2: BACK · DEEDS · "HERO · <hero>" · "LOADOUT" (gold) · captions LOADOUTS, HARD LOADOUTS, LOOK, RUNES,
DIFFICULTY. Art rules as before: owned Synty INTERFACE Dark Fantasy sprites and game captures, textured frames, no
flat fills, 24 px minimum, no key caps. Name each file as below.

| File | State | Strings beyond the shared ones |
|---|---|---|
| `v2_1_step1_first_launch` | NEW GAME, no save. Knight focused (gold frame). | KNIGHT-MARSHAL · "Fights in the thick of the crowd with a two-handed greatsword." · "Loadouts open 1 of 7" / SORCERER · "Keeps his distance and kills with bolts and spells." · "Loadouts open 1 of 7". Top: BACK, DEEDS, HERO (gold), LOADOUT (dim). |
| `v2_2_step2_first_launch` | Knight, first launch. | Cards: OATHSWORN · "Greatsword only" · "No Domain" (gold, LOOK "Worn soldier") / RIMEBOUND · "Finish any Frost Path with the Knight-Marshal." · Frost / HEADSMAN · same with Hex / RED MARSHAL · Blood / GRAVEBREAKER · Bone / THE PENITENT · "Win a march without drinking a flask." · "Hard loadout" / THE LONE HAND · "Finish both Paths of your main attack." · "Hard loadout". Band: plain version. RUNES: "No runes yet. Win them from Lords and Captains on the march." DIFFICULTY: Night, Storm (padlock), "Defeat the Pale Regent to open the Storm." Summary "Knight-Marshal · Oathsworn · Night". MARCH. |
| `v2_3_step2_mid` | Knight, 4 of 7. Rimebound chosen, armour earned. | Open: Oathsworn, Rimebound "Rime Sweep", Headsman "Marking Thrust", The Penitent (rule sentence). Locked: Red Marshal, Gravebreaker, The Lone Hand. LOOK "Rimebound armour". Band: RIME SWEEP + sentence · YOUR GREATSWORD · "Your sword hits Chill foes." · "Frost Paths 6 of 6". RUNES: "HILT · Rune of the First Blow" / "TIP · Empty · Socket a rune on the march." Storm locked. Summary "Knight-Marshal · Rimebound · Night". MARCH. |
| `v2_4_step2_strict_vow` | As 3, The Penitent chosen. | Card gold, LOOK "Knight". Band: THE RULE · THE PENITENT · "No flask. Each kill heals you a little." · YOU BEGIN WITH · "Your Greatsword and no skill in hand." Summary "Knight-Marshal · The Penitent · Night". |
| `v2_5_step2_sorcerer` | Sorcerer, all seven open, Tide-Caller chosen, Storm picked, HEAD socket focused. | Cards from §5. Band shows the focused rune: RUNE OF THE RED PACT · "Sanguis the Tithe-Taker" · "Your Sigil has no cooldown. Each use costs 25% of your full life. Blood flame trails your Staff Bolts." RUNES: "HEAD · Rune of the Red Pact" / "SHAFT · Rune of the Open Wound". DIFFICULTY: Storm gold + the two Storm rows from §5. Summary "Sorcerer · Tide-Caller · Storm". MARCH. Nothing purple. |
| `v2_6_step1_march_running` | Knight on the march, Sorcerer not. | Knight card: "On the march" · "Battle 5 of 14 · Level 12 · Rimebound" · "Loadouts open 4 of 7". Sorcerer: "Loadouts open 3 of 7". |
| `v2_7_step2_continue` | Knight, running mode. | As 3, plus: "This campaign: Night" in DIFFICULTY; summary "Battle 5 of 14 · Level 12 · Rimebound"; CONTINUE (gold) and START ANEW (small). Other open cards lit but with no gold. |
| `v2_8_step2_start_anew` | After START ANEW, Headsman picked, MARCH pressed: the dialog is up. | Behind: Headsman gold; "RUNES · lost when you start anew"; summary "Ends your march at battle 5."; MARCH and KEEP MY MARCH. Dialog: "START ANEW" · "This ends the Knight-Marshal’s campaign at battle 5. His Deeds and looks are kept. His runes are lost." · END IT AND START ANEW · KEEP IT. No difficulty pick in the dialog. |

**New captures needed:** each hero posed in every Loadout armour and every look (twelve Loadouts, the Lord looks). Stand-in
crops must be named on each still's note.

## 8. Decisions for the owner

| # | Decision | My recommendation |
|---|---|---|
| 1 | The word: Loadout / Creed / Calling | **Loadout**, with **Hard loadout** for the two rule ones |
| 2 | Hero card: drop "Lords beaten", show "Loadouts open 4 of 7" and the march plate | Yes |
| 3 | Add "Change Loadout" to the march-end screen | Yes. Without it a new Loadout is never offered after a march |
| 4 | Title keeps CONTINUE + NEW GAME, no new buttons | Yes. NEW GAME is also the way to the other hero's march, as today |
| 5 | Loadout armour: forced (today) or a choice in LOOK | A choice, worn by default. Small new code |
| 6 | START ANEW unlocks the screen, and the dialog loses its own difficulty pick | Yes |
| 7 | Runes on step 2 are view-only, names in the block, full text on focus | Yes |
| 8 | New Storm wording that says what Storm gives | Yes; replaces "Storm: the Regent has fallen" |
| 9 | "Defeat 8 Lords as the Knight-Marshal." on locked looks | Yes; fixes "Beat 1 Lords" |
