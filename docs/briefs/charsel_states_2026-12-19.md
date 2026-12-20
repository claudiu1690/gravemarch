# Character select: every state, checked against Design 3 (2026-12-19)

Read-only check of the code against Design 3, "The Two Steps", in `charsel_designs_2026-12-19.md` (§3 and §0).
Paths are under `Assets/Gravemarch/`. "Not found" means the code has no such thing.

## 1. Title screen

| Button | Shown | Leads to |
|---|---|---|
| CONTINUE | Only when the main save holds an unfinished march (`GMTitleScreen.cs:227`, `Campaign.cs:180-181`) | Goes straight into that march: the road, or the battle if you quit mid-battle (`GM.cs:548-557`, `MarchRun.cs:348-354`). **No select screen.** |
| NEW GAME | Always | Fades to the Muster Hall (`GM.cs:443-475`) |
| DEEDS | Always, gold dot while a Deed is unread (`GMTitleScreen.cs:165-168`) | DEEDS page |
| OPTIONS, CREDITS, QUIT | Always | QUIT asks "QUIT GAME" / "Close Gravemarch?" / KEEP PLAYING |

The caption under CONTINUE reads "Knight-Marshal · Battle 5 of 14", or "Knight-Marshal · Retry Battle 5 of 14" when you quit mid-battle (`Campaign.cs:398-408`).

CONTINUE only resumes the hero who saved last. The other hero's running march can only be reached through NEW GAME → hall → that hero → CONTINUE (`Campaign.cs:298-317`).

**Design 3:** the flow says "Title → PLAY". There is no PLAY button. CONTINUE skips select entirely. The design must say whether the title keeps CONTINUE + NEW GAME, or whether both become one button.

## 2. First launch, no save

**What NEW GAME shows today** (the owner's question):

- Fade to the Muster Hall. The Knight-Marshal is chosen. Both heroes stand in the hall.
- **No tutorial and no training first.** Training exists only in the sandbox build (`GM_SANDBOX`, `SandboxArena.cs:72`).
- **The Sorcerer is open from the start.** No hero lock was found.
- Info panel: "KNIGHT-MARSHAL", "Fights in the thick of the crowd with a two-handed greatsword." (`HeroKit.cs:29`). Rows LIFE / WEAPON / ATTACK.
- SETUP row: "Chosen when you begin." (`GMSetupPicker.cs:688-690`).
- RUNES: two bare sockets. Hover only: "Empty socket" / "Socket a rune on the march." (`GMMusterHall.cs:403-415`).
- DIFFICULTY: Night chosen, Storm with a padlock, "Defeat the Pale Regent to open the Storm." (`GMMusterHall.cs:419-428, 687-689`).
- One button: BEGIN.
- LOOK row: "Worn soldier" worn. Three locked tiles read "Beat 1 Lords", "Beat 8 Lords", "Beat 20 Lords" (`GMMusterHall.cs:539-544`). **Bug: "Beat 1 Lords".** The tooltip also says "Beat 1 Lords to open it."
- The Sorcerer's line: "Keeps his distance and kills with bolts and spells." (`HeroKit.cs:32`).

BEGIN opens "CHOOSE YOUR SETUP" with the hero name under it. Captions: SETUPS and RULE SETUPS.

- Only the plain start is open: Oathsworn, or Unbound for the Sorcerer. The other six say "Locked".
- Detail: "OATHSWORN" · "No Domain" · "Begin with your Greatsword alone."
- YOU BEGIN WITH: Greatsword. YOUR SKILLS: "No skill in hand. All six skill slots are your choice."
- Buttons: "Begin the march" and "Back".
- YOUR LOOK: "Worn soldier" · "This setup keeps your own armour." · "A Domain setup wears its own look once its banner is full." (`GMSetupPicker.cs:241-246, 370-405, 535-545`).

"Begin the march" fades straight to the march road (`GM.cs:479-530`).

**Design 3 on first launch:**

- The HERO step would read "Lords beaten 0" and "Setups open 1 of 7".
- The SETUP step would show 1 open card and 6 locked ones.
- The RUNES block would not be drawn (§0).
- None of these are drawn or worded in the design. Six padlocked cards is the "bland" risk at its worst. The first screen a new player sees needs its own mockup.
- The design gives 3 clicks for a first-time player (PLAY, hero, MARCH). Today's NEW GAME → BEGIN → Begin the march is also 3.

## 3. A march in progress

| Question | Today | Design 3 |
|---|---|---|
| Both heroes running at once? | Yes. Each hero has his own save slot (`Campaign.cs:298-317`). | Not covered. The HERO step shows no "march running" mark. |
| Hall with a running march | Big button START ANEW. Small CONTINUE beside it. Line "Battle 5 of 14 · Level 12 · Rimebound" (`GMMusterHall.cs:434-449`). | Same line above CONTINUE. START ANEW is smaller. Matches. |
| START ANEW confirm | "START ANEW" / "This ends the Knight-Marshal’s campaign at battle 5. His Deeds and looks are kept. His runes are lost." If Storm is open, it also has a DIFFICULTY Night/Storm pick. Buttons: END IT AND START ANEW / KEEP IT. Then it opens the setup picker (`GMMusterHall.cs:622-650`). | "Today's confirm dialog stays." But difficulty now sits on step 2, so the dialog's own difficulty pick is redundant. Decide which one stays. |
| What is lost | Runes owned and socketed (`MarchRun.cs:300`, keepRunes false). Kept: Lord wins, looks, Storm open, Deeds. | Matches the dialog. |
| Switch hero mid-march | Yes. Pick the other hero in the hall. The first hero's march stays saved. | Implied by step 1, not stated. |
| Setup fixed? | Yes. CONTINUE never opens the picker and uses the saved setup (`GMMusterHall.cs:595-610`). | Matches: "cannot be changed". |
| Difficulty fixed? | Yes. "This campaign: Storm" / "This campaign: Night" (`GMMusterHall.cs:687`). | Matches. |
| Look fixed? | **No.** A look clicked in the hall is saved and worn on CONTINUE (`GM.cs:519-521`). | The design does not say. It should stay changeable. |
| Keys | In the hall, Enter / pad A runs the big button, which is START ANEW. **CONTINUE has no key** (`GMMusterHall.cs:716`). | MARCH reading CONTINUE as the main button fixes this. |

## 4. After a death or a win

**The march-end screen** (`GMMarchMap.cs:690-726`):

- Title: "THE PALE KEEP HAS FALLEN" on a win, or "YOU FELL AT <FIELD>" on a death.
- Progress line, then the level and Domain points.
- "The Storm has opened." on a first Keep win with that hero.
- A "Deeds this march" block, with captions NEW SETUPS and NEXT SETUP (`GMDeedsReport.cs:56,66`).
- Buttons: "March again" and "Main menu". R or Enter also means March again.

**"March again" skips select completely** (`MarchRun.cs:270-284`). It uses the same hero, the same setup, the same difficulty, the same look, and keeps the runes. A newly opened setup or Storm is never offered on this path.

"Main menu" goes to the title. The finished march no longer counts as a save, so CONTINUE is hidden. NEW GAME then shows BEGIN. Runes are **kept** into the next march on this path (BEGIN passes keepRunes true; `GM.cs:528`).

**During the march** (the reward screen after each battle):

- "New look unlocked: Dark knight", with the page "NEW LOOK · DARK KNIGHT" (`MarchRun.cs:533-536`, `GMRewardScreen.Previews.cs:170`).
- DEEDS DONE: "Setup: <name>" under a Deed, and a "NEW SETUP" page.
- "New setup look": "Worn when you begin a march as Rimebound." (`GMRewardScreen.Deeds.cs:76-193`).

**Design 3:** the design never mentions March again. Either step 2 opens after a march ends, or March again stays a shortcut that bypasses it. Owner's call.

## 5. Unlock moments

| Thing | How it opens | Lock text today | "New" marker |
|---|---|---|---|
| Domain setup | Finish any Path of that Domain with that hero (`Setups.cs:96-106`) | "Finish any Frost Path with the Knight-Marshal." (`Setups.cs:116-121`) | Yes. Beams, open lock and "New" on the banner until looked at (`GMSetupPicker.cs:178-190`). DEEDS dot on title and hall. |
| The Penitent | Feat "Win a march without drinking a flask." | Same sentence | Same |
| The Lone Hand | Feat "Finish both Paths of your main attack." (`DeedsCatalogue.cs:209-213`) | Same | Same |
| Setup's own armour | Every Path on that Domain's banner, with that hero (`Setups.cs:111-113`) | "Finish every Frost Path with the Knight-Marshal." / "Until then you wear your own armour." | Reward "New setup look" page |
| Lord looks | 1, 8 and 20 Lord wins (`KnightLooks.cs:10`). Knight: Worn soldier, Knight, Dark knight, Grave champion. | "Beat 8 Lords" (and the "Beat 1 Lords" bug) | Reward "NEW LOOK" page. No marker in the hall. |
| Storm | Win the Pale Keep with that hero (`MarchRun.cs:560-563`) | "Defeat the Pale Regent to open the Storm." | "The Storm has opened." on the march-end screen |
| Sorcerer | Not found. He is always open. | none | none |

The rule setups are not tied to one hero. One Feat opens them for **both** heroes, so both heroes' counts go up at once.

**Design 3:** the design's lock lines match the code word for word. It does not say where the "New" marker goes on a card, so carry the beams and "New" over.

## 6. Runes

**The basics:**

- Each hero has 2 sockets (`RuneBook.cs`, SocketCount 2) and his own rune pouch.
- Socket names exist only on the RUNES tab. The Knight has HILT and TIP. The Sorcerer has **HEAD and SHAFT** (`GMRunesScreen.Domains.cs:33`). The hall shows no names.
- **Runes cannot be changed at select.** Sockets can only be edited on the march map or road (`RuneBook.CanEdit`). In the hall they are hover-only, mouse-only tooltips.
- Today's empty wording: "Empty socket" / "Socket a rune on the march."
- Runes are lost only by START ANEW. Death, a win and March again all keep them.
- **"Echo" is not a rune.** No rune repeats a strike.

**Where runes come from:** both Lords and Captains give them.

- A Lord battle gives that Lord's rune (`MarchDeal.cs:120, 336`).
- An elite (Captain) battle gives an unowned rune of its Domain (`MarchDeal.cs:371-378`).
- So "Win runes from Captains on the march." is half true. Lords give them too.

**The eight runes** (`RuneBook.cs`):

| Rune | Lord | Text (Knight) |
|---|---|---|
| Rune of the Still Winter | Hrimgar the Pale Warden | Stand still for half a second: frost spreads from 2.5 m to 5 m over 2 seconds. Foes inside gain 1 Chill each second. |
| Rune of Breaking Ice | Isolde Rimeheart | Your roll gives 2 Chill to foes within 1.4 m. Already Frozen foes shatter for 3x your damage instead. |
| Rune of the First Blow | Ysolde of the Black Verdict | Your first hit on each foe Curses it for 6 seconds. |
| Rune of the Black Draught | Malachar Gravecant | For 6 seconds after drinking a flask, your hits Curse foes for 6 seconds. |
| Rune of the Red Pact | Sanguis the Tithe-Taker | Your Sigil has no cooldown. Each use costs 25% of your full life. |
| Rune of the Open Wound | Brand the Reeve | Below half life, your hits apply Bleed for 4 seconds, dealing 25% of your damage per second. |
| Rune of the Marrow Crown | Vael Marrowcrown | When a foe hits you, spikes deal 1x your damage within 3 m and leave foes Brittle for 4 seconds. At most once every 1.5 seconds. |
| Rune of the Ossuary | Osric the Ossuary King | Each XP shard you pick up throws a bone shard at the nearest foe within 10 m for 60% of your damage. |

The two Blood runes add "Blood flame trails your Staff Bolts." for the Sorcerer.

**Design 3:**

- Replace "Echo" with a real rune, such as Rune of the First Blow.
- "Clicking a socket opens the existing rune pouch" needs new code, or drop it.
- The empty-socket line needs the owner's pick. A true option: "Win runes from Lords and Captains on the march."
- Use HEAD / SHAFT for the Sorcerer.
- A long rune text, like Marrow Crown's, will not fit one row of the 480 × 240 RUNES box at 24 px. Test it.

## 7. Difficulty

| | Today |
|---|---|
| Choices | Night, Storm |
| Per hero or global | Per hero. Storm opens per hero slot (`Campaign.cs:39, 84-91`). |
| Saved | Only inside a march. **A new march always starts on Night**, even if you played Storm last (`GMMusterHall.cs:95`). March again keeps the last march's difficulty. |
| What Storm changes | "Tougher foes. More elite battles. A captain in every last wave." (`GMMusterHall.cs:689`) |
| What Storm gives | Domain points from elite battles (0 on Night; `MarchSpoils.cs:29-31`). Storm marks per Lord on the DOMAINS tab ("Win in Storm" / "Won"). The Feat "Defeat the Pale Regent in the Storm as the Knight-Marshal." |
| Text when Storm is open and Night is picked | "Storm: the Regent has fallen" |

**Design 3:** only the locked state is written. It needs the open, picked and running states. Storm does win extra, so the design's "dominated pick" worry is answered: Storm is not dominated.

## 8. "Lords beaten"

- The real counter is `Campaign.LordWins`. It is **per hero** and **all-time**. It goes up by one for every Lord battle that hero wins, in any march (`Campaign.cs:93-99`, `MarchRun.cs:533`).
- It survives START ANEW. It is lost only if that hero's save slot file is lost.
- It opens the Lord looks at 1, 8 and 20 wins. It opens nothing else.
- **No screen shows it as a number in the release game.** Only the sandbox's old hero card shows "(3 so far)" (`GMHeroSelectScreen.cs:185`).
- The DEEDS page already words it as **"LORD VICTORIES"**, with rows like "Defeat 8 Lords as the Knight-Marshal." (`GMDeedsScreen.Pages.cs:332-341`). That is an existing in-game phrase that could replace "Lords beaten".
- The design's sample "3" is valid: Knight is open, Dark knight is not.

## 9. Other entry points

| Entry | Today | Design 3 gap |
|---|---|---|
| Training or sandbox | Sandbox build only. It allows any setup and does not save. It uses the old `GMHeroSelectScreen` (`SorcererHeroPicker.cs:2`). | None for players |
| Old save after an update | `ArchiveOldSaves` opens the hall by itself on the title (`GM.cs:113, 411`) | Should land on step 1 |
| Pause menu | RESUME, OPTIONS, QUIT TO TITLE: "You’ll lose your progress in this battle." No START ANEW (`GMPauseScreen.cs:22, 102-109`). | None |
| Start anew from the map | Not found | None |
| Back / Esc in the hall | Closes the dialog, else returns to the title | Step 1 Esc → title |
| Back / Esc in the picker | Back to the hall (`GMSetupPicker.cs:638-642`) | Step 2 Esc → step 1, keeping choices. Matches. |
| Keyboard and pad, hall | 1/2 or left/right pick the hero. Enter / A = big button. Look tiles and rune sockets: **mouse only**. | Look arrows, rune sockets, the Night/Storm plates, the "HERO" trail and DEEDS all need focus. |
| Keyboard and pad, picker | Spatial focus with arrows, WASD, d-pad and stick. Enter, Space or A begins with the picked banner. | Same pattern fits seven cards |
| 1280x720 / 4K | Everything is drawn in a 1920x1080 frame and scaled uniformly (`GMMenuStyle.cs:100-101`). 4K = ×2. 720p = ×0.67, so the 24 px minimum renders at 16 screen px. The picker audit already captures 1280x720, 1920x1080 and 3840x2160 (`GMSetupPickerAudit.cs:14-15`). | Seven 240 px cards with Pirata 34 names: check "Gravebreaker", "The Lone Hand", "Winter-Sworn", "Bone-Reader". The lock lines run three lines in 240 px. |

## 10. The word "setup" on screen

| Screen | Strings |
|---|---|
| Setup picker | "CHOOSE YOUR SETUP", "SETUPS", "RULE SETUPS", "Rule setup", "This setup wears its own look.", "This setup keeps your own armour.", "A Domain setup wears its own look once its banner is full." (`GMSetupPicker.cs:241-246, 377, 529-545`) |
| Hall | Caption "SETUP" (`GMMusterHall.cs:400`) |
| DEEDS page | "SETUP", "Opens the setup <name>.", "Setup: <name>", "This setup keeps the look you wear.", "This setup wears its own look.", "A setup for either hero." (`GMDeedsScreen.Pages.cs:211, 408, 536-626`) |
| Reward screen | "Setup: <name>", "NEW SETUP" (`GMRewardScreen.Deeds.cs:76, 99`) |
| March-end block | "NEW SETUPS", "NEXT SETUP" (`GMDeedsReport.cs:56, 66`) |
| HUD, map THIS MARCH, pause tabs | The word was not found. The pause STATS "Weapon life steal" row shows the setup's **name** ("Red Marshal: …"), not the word. |
| Audits | `GMSetupPickerAudit.cs` (44 mentions), `GMSetupPicker.Audit.cs` (11), `GMRewardDeedsAudit.cs` (11), `GMDeedsPageAudit.cs` (5). Some check exact strings. |

**Size of a rename:** about 20 player strings in 5 UI files, plus the audits. Code names (`Setups`, `SetupDef`) can stay. Small.

## 11. Edge cases

- **Zero setups open beyond the plain start:** the normal first launch. Not drawn (see §2).
- **All seven open:** no "all done" state is written. The armour progress line reads "Frost Paths 6 of 6".
- **A running march whose setup is now locked:** cannot happen in normal play, because Deeds are never undone. CONTINUE uses the saved setup id without checking the lock (`Setups.cs:151-162`). A new march with a locked last-used setup falls back to the plain start (`GMSetupPicker.cs:109-110`, `Setups.cs:205`).
- **The setup armour is forced** once the banner is full (`SetupLooks.cs`, `Worn`). The design's "worn by default" with a way out needs new code. It also needs the owner's answer to open point 1.
- **Card pictures:** today a locked or unfinished setup look is shown dimmed with a padlock (`GMSetupPicker.cs:500-507`). Design 3 says each card shows the hero "in that setup's look". It must say what a card shows before its banner is full.
- **Rule-setup detail band:** today it is "THE RULE" + sentence, then "YOU BEGIN WITH" "Your Greatsword and no skill in hand." The design only writes the Domain version.
- **The Sorcerer's seven:** Unbound, Winter-Sworn, Witch-Marked, Tide-Caller, Bone-Reader, The Penitent, The Lone Hand (`Setups.cs:59-65`). Not in the design.
- **A save from before setups:** the march reads as the plain start. The hall line drops the setup name.
- **The comparison modes** (-oldstart, -legacyanim, -oldknight): setups are off and the picker is skipped. Dev only.

## 12. Gaps and conflicts, most important first

1. **Title flow.** No PLAY button exists. CONTINUE skips select. The second hero's running march is only reachable through NEW GAME. Decide the title buttons first.
2. **March again** bypasses both steps. That is the most common way into a new march.
3. **The first-launch screen is not designed.** It means "Lords beaten 0", "Setups open 1 of 7", 6 locked cards, and no runes.
4. **Two running marches.** Step 1 needs a per-hero "march running · Battle 5 of 14" mark. Clicking that hero must open step 2 in CONTINUE mode.
5. **Runes.** "Echo" is invented. The pouch can't be opened at select. The empty-socket line is half true. The Sorcerer's sockets are HEAD/SHAFT.
6. **Difficulty.** It resets to Night every march. The START ANEW dialog has its own pick. The Storm-open texts are missing.
7. **Setup armour is forced today.** The design's opt-out is a code change.
8. **Card pictures for banners that are not full.** Not defined.
9. **Keyboard and pad focus** for the LOOK arrows, rune sockets, Storm, the trail and DEEDS. Today these are mouse-only.
10. **Wording.** "Lords beaten" (use the existing "Lord victories"?). "SETUP" (about 20 strings). The "Beat 1 Lords" bug.
11. **Rule-setup detail band, the Sorcerer's names, and the all-open state** are not written.
12. **720p.** Seven narrow cards at 16 screen px. Run the existing three-size audit.

## 13. Design assumptions the code contradicts or qualifies

| Design says | Code says |
|---|---|
| Title → PLAY | No PLAY. CONTINUE and NEW GAME (`GMTitleScreen.cs:62`). |
| Hilt socket holds "Echo", "The strike repeats 0.4 s later at 60%." | No such rune. The 8 real runes are in §6. |
| "Win runes from Captains on the march." | Captains **and** Lords give runes |
| Clicking a socket opens the rune pouch | Sockets are locked outside the map and road (`RuneBook.CanEdit`) |
| "Setups open 4 of 7" | Valid for the sample: Oathsworn, Rimebound, Headsman, The Penitent. The 7 counts the plain start and both rule setups. A new player sees 1 of 7. |
| "Lords beaten 3" | A per-hero, all-time count of Lord battles won. Never shown today. 3 fits the sample's looks. |
| Returning player lands on the SETUP step (2 clicks) | A returning player with a running march uses CONTINUE (1 click, no select). After a march ends, March again (1 click, no select). |
| Rimebound armour "worn by default", can be swapped | Forced today |
| Night chosen, "Storm locked" | Correct for a hero who hasn't won the Keep. Storm is per hero and never remembered between marches. |
| Lock lines, Rimebound detail, rule texts, "Battle 5 of 14 · Level 12 · Rimebound" | Match the code word for word |
