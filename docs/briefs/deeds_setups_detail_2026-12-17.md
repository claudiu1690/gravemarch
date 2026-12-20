# Deeds and Setups in detail (Fable, 2026-12-17)

Design only. Nothing is built. Follows `replay_plan_2026-12-17.md`.
**Inference** = my reasoning. **(P)** = a start value, tuned by the bot test. **[code]** = read in source today.

**Two changes from the replay plan. Please read these first.**

1. The plan said "four setups, one per Domain, the first one open". Now: **the open setup is today's plain start**, and
   four Domain setups are earned. Reason: skills fill six slots [code, `Build.MaxSlots = 6`], so a starting skill costs
   a slot. The plain start must stay for players who want all six picks.
2. **The Bone setup also starts with 3 Bone points.** The first battle of every march is Bone land (BUILD_DESIGN 3.2,
   T5), so "a Bone skill in hand" alone is nearly free everywhere else. That is how Bone became the dominated pick last
   time.

Not re-checked: "Bone land is always first" and "Blood land comes late" are from the 7 and 8 Dec design docs. The
march is 14 battles now. Round 1 confirms both against the deal before any setup is tuned.

## 0. What the reference games do (searched 17 Dec 2026)

| Game | What it does | Source |
|---|---|---|
| Halls of Torment | Quests sit in grids by chapter, hero and milestones. Some stay hidden until a neighbour is done. Rewards are things you use: heroes, abilities, items, traits, gold. The guide I could read lists 201; the plan's "about 500" was not re-checked. | [steamah guide](https://steamah.com/halls-of-torment-comprehensive-guide-to-100-all-achievements/), [Xbox Wire](https://news.xbox.com/en-us/?p=227965) |
| Vampire Survivors | An Unlocks list: icon, the condition, what it opens. 501 as of v1.17. A separate Collection on the main menu shows unknown items as question marks. | [Unlocks](https://vampire.survivors.wiki/w/Unlocks), [Collection](https://vampire.survivors.wiki/w/Collection) |
| Brotato | 74 characters, most "unlocked through Progress". Conditions are one plain sentence: "Win a run in Danger 1", "Kill 10000 enemies". One guide says a locked character shows its condition on hover. | [wiki](https://brotato.wiki.spellsandguns.com/Characters), [guide](https://www.gamenguides.com/how-to-unlock-new-characters-in-brotato) |
| Hades | The Fated List is a list in the hub. Each prophecy names its reward. | [Prima](https://primagames.com/gaming/hades-guide-mirror-of-night-upgrades-fated-list-of-prophecies) |
| Slay the Spire | Unlocks come from score added up at the end of each run. | [slaythespire.info](https://slaythespire.info/en/how-to-unlock-characters-cards-and-relics-spoiler-warning/) |

Not confirmed by a source today: whether Halls of Torment and Vampire Survivors show a popup **during** a run. One
Steam post says Vampire Survivors showed it at the end of the run
([post](https://steamcommunity.com/app/1794680/discussions/0/4631482917606960311)). So the in-battle plate below is my
proposal, not a copied pattern.

What we take: one sentence per row, the reward shown on the row, a list you can open from the main menu, and locked
picks that say how to open them.

## 1. Deeds

**Deed** = one named thing you did. Earn: do it in any march. Does: lights a seal and may open a setup or a look.
Failure: none. Dying keeps it.
**Seal** = the lit mark on a done row. Earn: one per Deed. Does: counts on the page, nothing else. Cannot be lost.

About 90 at Early Access.

| Category | Count | Exact trigger | Opens |
|---|---|---|---|
| **Paths** | 54 (Knight 30, Sorcerer 24) | You take the last card of that Path side. For the main attack that is its final card. | A seal. The **first** Path you finish in a Domain with a hero opens that hero's setup for that Domain. |
| **Lords** | 8 + 6 | The Lord dies in a battle you win (8). Lord wins reach 1, 5, 12 with a hero (6; today's look rule, now shown as rows). | A seal. The six milestone rows open the looks they open today. No new art. |
| **Domains** | 12 | You earn that Domain bonus in a march (3, 6 or 9 points). | A seal. |
| **Feats** | 10 | See below. | A seal. Two open rule setups (section 2). |

Examples, with real names:

| Deed (the row's sentence) | Category | Opens |
|---|---|---|
| Finish Earthshaker. | Path, Knight | Seal |
| Finish Sundering Verdict. | Path, Knight | Seal |
| Finish Winter Edge on Rime Sweep. | Path, Knight | Seal + setup Rimebound (if it is your first Frost Path) |
| Finish Death Sentence on Dooming Blow. | Path, Knight | Seal + setup Headsman (first Hex Path) |
| Finish Bolt Storm. | Path, Sorcerer | Seal |
| Finish Plague Mark on Witchmark. | Path, Sorcerer | Seal + setup Witch-Marked |
| Finish Still Heart on Glacier Heart. | Path, Sorcerer | Seal + setup Winter-Sworn |
| Defeat Hrimgar the Pale Warden. | Lord | Seal |
| Defeat Sanguis the Tithe-Taker. | Lord | Seal |
| Defeat 5 Lords as the Knight-Marshal. | Lord | Look: Dark Knight |
| Earn Contagion. | Domain | Seal |
| Earn Charnel Crown. | Domain | Seal |
| Defeat the Pale Regent as the Sorcerer. | Feat | Seal |
| Win a march without drinking a flask. | Feat | Setup The Penitent |
| Finish both Paths of your main attack. | Feat | Setup The Lone Hand |

The other feats: the Regent as the Knight; the Regent in the Storm (one per hero); own all eight runes; defeat all
eight Captains; finish three Paths in one march; reach 9 points in two Domains in one march; win a march with both
sockets empty.

Rules:

- A Deed counts the moment it happens and is written to the save at once.
- Deeds never close a card. Everything in the deal today stays in the deal.
- Deed text uses only words already on screen. No hidden combat rule is ever named.
- Paths are per hero. Lords, Domains and most feats count with either hero.

## 2. Setups

**Setup** = how a march begins. Earn: the plain one is open; the rest come from Deeds. Does: sets what you hold in
battle 1. Costs nothing. One per march, fixed when the march starts. Failure: losing a march loses nothing.

| Hero | Setup | You begin with | What it opens up | Earned by |
|---|---|---|---|---|
| Knight | **Oathsworn** | Weapon Attack only (today's start). | All six skill slots are your choice. | Open |
| Knight | **Rimebound** | Rime Sweep in hand. Frost cards from the first battle. | A Frost build from card one, before any Frost land. | First Frost Path finished |
| Knight | **Headsman** | Marking Thrust. Hex cards from the first battle. | Curse builds; Dooming Blow and the Leap early. | First Hex Path |
| Knight | **Red Marshal** | Rending Flurry. Blood cards from the first battle. | Bleed and healing early; Blood land comes late in a march. | First Blood Path |
| Knight | **Gravebreaker** | Bonebreaker. 3 Bone points: Brittle Bones from the first blow. | Bone bonuses one battle sooner all march. | First Bone Path |
| Sorcerer | **Unbound** | Staff Bolt only. | All six slots. | Open |
| Sorcerer | **Winter-Sworn** | Hoarfrost Field. Frost cards from the first battle. | Freeze builds early. | First Frost Path |
| Sorcerer | **Witch-Marked** | Witchmark. Hex cards from the first battle. | Witchmark + Witchfall early. | First Hex Path |
| Sorcerer | **Tide-Caller** | Red Tide. Blood cards from the first battle. | Bleed and healing early. | First Blood Path |
| Sorcerer | **Bone-Reader** | Charnel Skull. 3 Bone points. | Bone bonuses one battle sooner. | First Bone Path |
| Both | **The Penitent** (rule) | No flask. Each kill heals you a little. (P) | A march with no panic button. Flask cards are not dealt. | Win a march without drinking |
| Both | **The Lone Hand** (rule) | Three skills, not six. Your main attack hits half again as hard. (P) | A weapon build. | Finish both Paths of your main attack |

A Domain setup adds no points (except Bone's 3), so no bonus arrives early.

**Checked for dominated and must-pick options (on paper; the bot decides):**

| Risk | Why it might happen | Answer |
|---|---|---|
| Plain start is dominated | Domain setups hand you a free skill. | The free skill takes one of six slots and is fixed. Plain keeps six free picks. Bot must show plain within range. |
| Bone is dominated again | Bone land is always first. | The 3 points. If the bot still shows it weakest, raise to 6 (P). No new rule. |
| Blood is must-pick | Blood land comes late; healing early is strong. | Watch win rate and life lost in battles 1 to 4. |
| Weak six-skill build | The starter is not a skill you wanted. | No hero has six skills in one Domain (Knight: Frost 3, Hex 4, Blood 4, Bone 2; Sorcerer: 2, 3, 3, 2), so every build mixes Domains. A starter is never off-plan for a build in its Domain. |
| Weak five-skill build | The starter sits unused. | Bot run that never upgrades the starter. It must not do worse than plain. |
| Lone Hand is must-pick or a trap | One number carries it. | Tune the number only. |

**The bot test, before you see any setup:** 10 fixed seeds × each setup × each hero, Night. Logged: marches won,
battle reached, time to clear battle 1, life lost in battles 1 to 4, skills held at the end. Pass: every setup's wins
within 15 points of the plain start (P), and no setup best on every measure. Near enough is fine.

## 3. Every screen, in the order you meet it

All of it uses the `GMMenuStyle` helpers and the owned Synty INTERFACE Dark Fantasy plates, sockets, pips and lock
icon. No flat fills. Text never shrinks or ends in "…". Nothing under size 24. No key hints.

| # | Where | What you see |
|---|---|---|
| 1 | **Battle** | A small plate (about 380 × 64) slides in at the top right for 3 s: seal icon, "DEED DONE", the Deed's name. One at a time. Never while level-up cards are open; it waits until they close. Never during a "takes the field" banner. Nothing else in combat. Codex checks the corner is clear of the HUD first. |
| 2 | **Level-up cards** | Nothing. A Path Deed finished by a card shows its plate after the cards close. |
| 3 | **Reward screen** | A new page, only when a Deed was done in that battle. Order: Domain, Rune, **Deeds**, New look (the look stays last and largest). Title "DEEDS DONE". Up to six rows: lit seal, sentence, what it opened. A new setup takes the right half: "NEW SETUP · RIMEBOUND", its skill icon, "You begin with Rime Sweep in hand. Frost cards from the first battle.", then "Choose it when you start a march." |
| 4 | **Result screen** (won or lost) | A block "DEEDS THIS MARCH": the rows done, in two columns. Under it "NEW SETUPS" with names, if any. On the last row, "NEXT SETUP": one sentence, e.g. "Headsman: finish any Hex Path." That is the reason to press start again. |
| 5 | **Title** | A new button DEEDS between NEW GAME and OPTIONS. A lit pip on it while something new is unread. |
| 6 | **Hall (hero select)** | A DEEDS button beside BACK. Each hero's CAMPAIGN row adds the setup's name: "Battle 5 · Level 12 · Rimebound". |
| 7 | **Setup picker** | After START A CAMPAIGN (not on Continue). Window "CHOOSE YOUR SETUP". Left: a labelled list "SETUPS", one plate per setup; locked ones carry the lock icon. Right: the setup in focus. Its name; caption "YOU BEGIN WITH"; the skill's icon and its own card sentence; one line for what it opens. Open: button "Begin the march". Locked: no button, the lock and one sentence: "Finish any Frost Path with the Knight-Marshal." The last setup you used is lit. A newly opened setup has a glow pip until you look at it. |
| 8 | **Pause book** | A fifth tab DEEDS after RUNES. Same page, look-only. |
| 9 | **March map, THIS MARCH** | Nothing added. It never lists skills. |

**The DEEDS page** (one Large window, filled, no scrolling):

- Top: title "DEEDS", the count "23 of 90", and a labelled picker "SHOW DEEDS FOR": Knight-Marshal · Sorcerer · Both.
- Left: four tabs with their counts: PATHS · LORDS · DOMAINS · FEATS.
- Middle: the rows. PATHS shows one row per skill (15 for the Knight): skill icon, skill name, then both Path names,
  each with its own seal. LORDS: eight Lord rows, then the look rows. DOMAINS: four columns of three. FEATS: ten rows.
- Right: the row in focus. The sentence, what it opens, and "Done" or nothing.

| Row state | Shows |
|---|---|
| Done | Seal lit in the Domain's colour. "Done". What it opened. |
| Not done | Empty socket. The sentence. What it opens: "Setup: Rimebound" or "Look: Dark Knight". |
| Locked | Lock icon and why, in words used today: "Defeat the Pale Regent to open the Storm." Only the Storm feats are locked. Nothing is hidden. |

Words never used on screen: "pays", "Fork", "line", rank numbers, "later you will get".

**How a new setup is announced:** the plate in battle (Deed only), then the big half-page on the reward screen, then
the result screen row, then the glow pip in the picker and on the title button.

## 4. What it gives

- **The player:** every march ends with something kept, even a lost one. The result screen always names the next thing.
- **Reasons to start again:** 54 Paths at about 2 a march is about 25 marches (inference, from the replay plan). Ten
  setups (twelve with the rule setups) change the first ten minutes.
- **Hours:** inference only. Deeds and Setups alone move most players from "one win and done" toward the 8 to 15
  hours in the replay plan. Not measured.
- **Store page bullet:** "90 Deeds to finish. 12 ways to begin a march. Two heroes, 54 Paths."
- **Beside the reference games:** Vampire Survivors and Halls of Torment have far longer lists (501 and 201+ in the
  sources above). Ours is short but every Path row is a skill change we already built. Like Brotato, the start pick
  changes the build. Unlike Halls of Torment, nothing here adds permanent stats (your 9 Dec decision).

## 5. Saves

| Stored | Where | Kept on death | Cleared by |
|---|---|---|---|
| Deeds done (a list of ids) | Each hero's save, next to runes and looks | Yes | NEW GAME only |
| Deeds not yet looked at (for the pips) | Same | Yes | NEW GAME |
| This march's setup | The campaign | No, it ends with the march | The march ending |
| Last setup used | Each hero's save | Yes | NEW GAME |

- Open setups are worked out from the Deeds. They are not stored.
- **Existing saves:** no version bump and no wipe. A missing list reads as empty. Two things are filled in from what
  the save already proves: Lord wins (the look rows) and an open Storm (the Regent row). Everything else starts empty.

## 6. Build size (Codex rounds of 20 to 60 minutes)

| Round | Work |
|---|---|
| 1 | Deed list, triggers, save, bot log. No screens. |
| 2 | DEEDS page; title, Hall and pause-book entries. |
| 3 | Battle plate, reward-screen page, result-screen block. |
| 4 | Setups: start states, the picker, lock sentences. |
| 5 | Bot balance runs, fixes, text-fit checks, one player build. |
| +1 | The two rule setups. |

**Smallest version, 3 rounds:** Path, Lord and Domain Deeds with seals; the DEEDS page from the title; the
result-screen block; the plain start and four Domain setups. No battle plate, no reward page, no feats, no rule setups.

## 7. Questions for you

1. **Plain start open, four Domain setups earned, Bone with 3 points?** I recommend yes (see the top of this doc).
2. **The small plate in battle?** I recommend yes, in the sandbox first. If it bothers you it goes, and the reward
   screen carries the moment alone.
3. **The count "23 of 90" on the DEEDS page?** You removed "N of 8" from RUNES. I recommend showing it here: the
   count is the chase.
4. **Rule setups (The Penitent, The Lone Hand) in Early Access?** I recommend after the Domain setups pass the bot
   test. They are one extra round.
