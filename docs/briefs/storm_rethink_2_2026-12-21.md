# Storm rethink 2 (Fable, 2026-12-21)

Design note only. Nothing is built or changed. You pick; then it goes to a brief.

What is new since my first note (10 Dec): the march is 14 battles, Path cards come sooner (P1 + P2), and
Deeds + Setups shipped (91 Deeds, 12 setups). So this note does not repeat the 10 Dec options. Where one comes
back, I say what is different.

## 1. My honest take

**The Storm is a harder copy of the march with almost nothing to win, and the game now has a better "what next"
than the Storm: the Deeds page.**

| What is wrong | The fact behind it |
|---|---|
| Nothing you can use | A Storm win gives: Storm marks (8, a banner on the DOMAINS page), one Deed per hero, and Domain points from Captain battles. No rune, no look, no setup. 20 Minutes Till Dawn does the same (a number under the character) and it is the weakest reward in section 2. |
| Its one real prize is never said | The third Domain bonus (9 points) is in practice only reached in the Storm, and the Deed "Reach 9 points in two Domains in one march" needs it. Nothing on the Loadout screen says so. |
| It is one step | Won once per hero, then over. Every game in section 2 has 4 to 20 steps or a free choice of conditions. |
| The storm itself is decoration | Lightning falls every 9 to 14 s in battles 1 to 4 and every 6 to 10 s later, two at once when a Captain or Lord is on the field. It takes 18% of your health or kills ordinary foes in a small patch. You cannot do anything with it. (`StormStrikes.cs`) |
| "The map looks the same" | It is the same. The only change on the map is the word STORM in the header. (`GMMarchMap.Route.cs`) |
| "Level 1 again" | True of every game in section 2. It hurts more here because battle 1 in the Storm opens with 4 ranged enemies against a bare hero. |
| Deeds and Setups overtook it | After a first win the player now has 91 Deeds, 10 Domain setups, The Penitent and The Lone Hand. Those give looks and new starts. The Storm gives a line. A player will rightly do Deeds on Night and skip the Storm. |
| Two open bot notes | Vael (row 3) takes about 150 s in the Storm, 74 s at Night. A bot carrying runes died on Storm row 6 (Scorchmoor). Both untested since. |

> Inference: "no time for Path cards" was mostly answered by the 14-battle march and P1 + P2 (the 8 Dec bot
> opened 6 Paths). I do not treat it as a Storm problem any more. If you still feel it in the current build,
> tell me and I will look at it on its own.

> Inference: a new player does not reach the Storm in the first 30 minutes. The bot target is 20 to 35% wins at
> Night and a march is planned at 25 to 35 minutes, so a first Regent win is somewhere around hour 2 to 4. By
> the freeze rule's own test (refund or quit in the first 30 minutes) **nothing in this note is a must before
> launch.** I say for each option what I would still do before launch, and why. It is your call.

## 2. What the proven games do

Read on 2026-12-21. Where a number could not be confirmed today, the row says so.

| Game | Hard mode | What it changes (numbers) | What you win | Steps |
|---|---|---|---|---|
| Brotato | Danger 0 to 5 | D2: one elite or horde round (round 11 or 12). D3: enemies +12% damage and health. D4: +26%, three elite or horde rounds (11 to 18). D5: +40%, two bosses in round 20, each with 25% less health. Totals, not stacked. | The wiki lists one unlock per Danger won: One Armed, Bull, Soldier, Masochist, Knight, Demon (characters). | 6 |
| Brotato | Endless (a switch) | The run goes on after round 20 until you die. Both bosses every 10th round (30, 40, 50). Enemy health and speed grow by a factor that climbs faster from round 36. | A round number to beat. | no end |
| Hades | Pact of Punishment (Heat) | You pick from 15 conditions. Hard Labor: enemy damage +20% a rank (5 ranks). Jury Summons: +20% foes a rank (3). Calisthenics: enemy health +15% a rank (2). Forced Overtime: enemies move and attack 20% faster a rank (2), 3 Heat each. Extreme Measures: one boss a rank gets new techniques (3). Approval Process: one fewer choice on offers a rank (2). | Boss rewards (Titan Blood, Diamonds, Ambrosia) come back at each new Heat point, **per weapon**, up to Heat 20 by one source. The first boss already gives its reward; you do not need the full escape. | up to 63 Heat; rewards to about 20 |
| Slay the Spire | Ascension 1 to 20, per character | One change a step, stacked. A1 about 60% more elites. A5 heal only 75% after a boss. A10 a curse card in your deck. A11 one fewer potion slot. A17 to 19 harder enemy move sets. A20 two bosses at the end of Act 3. | Only the next step, per character. | 20 |
| 20 Minutes Till Dawn | Darkness 0 to 15 | One change a step, stacked. D1 small foes spawn 25% more often. D2 small foes +25% health. D5 elites deal double damage. D7 small foes 15% faster. D9 one fewer upgrade choice. D11 experience −15%. D15 bosses attack 80% more often. | A number under the character and the weapon. Nothing else. | 16 |
| Vampire Survivors | Hyper, per stage | Player and enemy move speed +65 to 75%, gold +50% (varies by stage). | More gold for permanent power-ups. | 1 per stage |
| Vampire Survivors | Hurry | The clock runs twice as fast; experience +25%. | A shorter run. | 1 |
| Vampire Survivors | Endless | No Reaper at the time limit. Each 30-minute cycle: enemy health +100%, 50% more spawns, +25% damage (one guide; not confirmed on the wiki today). | Gold and a longer run with a finished build. | no end |
| Vampire Survivors | Arcanas | You pick 1 at the start of a run; up to 3 in a run, the other two from chests (one guide: the bosses at 11:00 and 21:00). | A run-long rule you chose before the first enemy. | |
| Halls of Torment | Agony, per map | Opens when you beat that map's Lord. Adds Champion enemies (yellow outline). The level moves with how you do. Later Torment levels: about +10 to 12% enemy health a level in patch notes; the notes disagree, so treat as rough. | Uncommon items (Agony only), quests such as "kill 100 Champions", Torment Shards. | several |
| Ravenswatch | Adventure, Twilight, Darkness, Nightmare | Each opens by finishing the one before, without modifiers. No numbers found today. | The next difficulty. | 4 |

Not found today, so left out: Death Must Die and Deep Rock Galactic: Survivor numbers, Hades' exact reward per
Heat point (sources disagree: 1 or 2 Titan Blood).

What I take from it:

1. **A hard mode is a ladder or a menu, never one step.** We have one step.
2. **The ones players praise give something you use, and give it early.** Brotato: a character per Danger. Hades:
   the first boss of a new Heat already gives its reward, so even a lost run brings something home.
3. **Two games let the finished build keep going** (Brotato Endless, Vampire Survivors Endless). That is the
   opposite answer to "level 1 again": not a softer restart, but more time with the hero you built.
4. **A choice before the first enemy** (Vampire Survivors' Arcana) is the proven way to make a restart feel
   different from minute 0.
5. Our Storm numbers (health ×1.25, damage ×1.30, 20% more foes, 15% faster) sit between Brotato Danger 4 and 5
   and equal about one rank each of four Hades conditions. **The numbers are still fine.**

## 3. Options

Rounds are 20 to 60 minutes each, compile and a quick editor test per change, one player build at the end,
checked by me in the exe before you see it.

### Option A. Storm Spoils: the Storm gives things you use, from the first Lord

The Storm stays what you decided on 10 Dec: a separate fresh march, same 14 battles, same numbers. Five small
changes around it.

| # | Change | From which game | Owned art it uses |
|---|---|---|---|
| A1 | **The Stormcaller rune.** Yours the first time you beat any Lord in the Storm (battle 4 or 5), even if you lose the march after. Rune text: "Lightning falls on the thickest group of foes near you." About every 10 s (to be tuned). Works at Night too. | Hades: the first boss of a new Heat gives its reward. Brotato: a win gives a thing you play with. | The Storm lightning exactly as built: warning patch, leader, three bolts, steam, crackle and blast sounds (`StormStrikes.cs`). Rune stone: the existing rune stone with a new tint (`RuneStoneTint.shader`). No new effect. |
| A2 | **The Storm look.** Fill the Storm banner (all 8 Storm marks) with a hero and that hero gets a Storm look. Same rule as today's setup looks (fill the banner, get the look). | Brotato character unlocks; our own Deeds rule. | Owned Synty armour parts, picked by you from a labelled render. The cold edge now on enemy weapons, moved to the hero's weapon. **Unsure:** whether the cold edge reads well on the Knight's greatsword and the Sorcerer's staff; needs one look check. |
| A3 | **Storm start.** A Storm march begins with a Sigil of your choice (Bone, Hex, Frost or Blood), before battle 1. At Night you still get your first Sigil from the first Lord. | Vampire Survivors: pick 1 Arcana before the run. | The four Sigils and the Sigil choice window that exist today. **Unsure:** how much of that window can be reused at march start. |
| A4 | **The storm is on the map.** In a Storm march the conquest table sits under the storm front, with rain on the table. | Hades and Ravenswatch show the harder state in the world, not only in a label. | The storm front built for the Regent ending (`RegentEndingWeather.cs`). **Unsure:** whether it holds up as a standing look for a whole march; needs a player-build check. |
| A5 | **Say it, and fix the two bot notes.** The Storm row on Loadout says in one sentence what the Storm holds: "Harder foes. Captains carry Domain points. Lords give Storm marks." Vael's 150 s and the Scorchmoor death are measured again and tuned. | | Text only. |

Every new word, explained:

| Word | How you get it | What it does | Can you lose it |
|---|---|---|---|
| Storm mark | Beat a Lord in the Storm. One per Lord, 8 in all. (Exists today.) | Fills the Storm banner. | No. |
| Stormcaller rune | Your first Storm mark. | Goes in a rune socket like any rune. | No. Runes are kept, as today. |
| Storm look | A full Storm banner with that hero (about two Storm marches). | A look you choose on Loadout. | No. |
| Storm start | Every Storm march. | You carry one Sigil from battle 1. | It is swapped if you take a Lord's Sigil later, as today. |

**Why play it.** At Night you finish Deeds. In the Storm you get the one rune Night cannot give, the third
Domain bonuses, and a look that shows you did it.

| Hour | What the player does |
|---|---|
| 1 | Has not seen the Storm. Loadout shows its row closed with the sentence that exists today: "Defeat the Pale Regent to open the Storm." |
| 10 | Two to four Storm marches. Owns the Stormcaller rune (first try, about 8 minutes in). Has 3 to 6 Storm marks, has seen a 9-point bonus. Maybe one Storm win. |
| 50 | Storm banner full on both heroes, both Storm looks, both Storm Deeds, "9 points in two Domains" done. |
| 100 | **Nothing new from A alone.** This is where B or C must take over. |

- **Work: 4 to 5 rounds.** A1 rune and reward moment (1). A3 Storm start (1). A4 map (1). A2 look, after your
  pick (1). A5 words, bot runs, tuning, player build (1).
- **Risks.** (1) Stormcaller may be too strong: a patch that kills ordinary foes every 10 s is a lot of kills.
  The bot measures it against the other 8 runes; the time between strikes is the dial. (2) Storm start: one Sigil
  may be the only sane pick against battle 1's four ranged enemies. I test all four before you see it. (3) A 9th
  rune pulls "more runes" forward from the after-launch list, and the Deed "Own all eight runes" counts runes
  from the code, so Stormcaller must be left out of that count or the Deed quietly needs the Storm. (4) A3 bends
  "fresh start" a little. Question 3.
- **Before or after launch.** Not needed by the 30-minute test. I would still do A1 and A5 before launch (2
  rounds): the win screen says "The Storm has opened", and a mode that opens with nothing in it is a review
  risk around hour 3 to 5, when Early Access reviews get written. A2 to A4 can be the first small update.

### Option B. Storm Ranks: a ladder whose prizes are the new heroes (after launch)

This is 10 Dec option B again, so here is what is different. Then, the ladder had 3 steps and the prizes were
a rune socket and a look, which is thin. Now the prizes are **the heroes you already said the Storm will unlock
after Early Access** (dual axes, Necromancer, Archer are on the after-launch list). That is Brotato's exact
model: one character per Danger.

| Rank | Adds (each rank keeps the ones before) | From which game | Uses |
|---|---|---|---|
| Storm I | Today's Storm. | | built |
| Storm II | Lords cast their Sigil more often (today about every 20 s). | Hades, Extreme Measures: bosses get more | built Lord Sigils |
| Storm III | Two Captains alive at once from battle 8 (Night: battle 12). Lightning twice as often. | Brotato D4: more elite rounds | built |
| Storm IV | Enemy health and damage up to about +45% (today +25% and +30%). | Brotato D5: +40% | numbers |
| Storm V | The Regent does not stand alone: a Lord you met this march returns beside him, both with less health. | Brotato D5 (two bosses, 25% less health each); Slay the Spire A20 | owned Lords |

- Ranks are per hero, shown on the Loadout row and on each setup's plate (the highest rank won with it).
- **Why play it:** each rank won opens the next hero. Twelve setups times five ranks is the long chase.

| Hour | What the player does |
|---|---|
| 1 | Nothing. |
| 10 | Storm I won or close. Sees the next hero's closed slot and the rank that opens it. |
| 50 | Rank III to IV on a main hero, a new hero opened and started on its own Deeds. |
| 100 | Rank V on one hero, filling ranks across setups. |

- **Work: 5 to 7 rounds** for the ladder (splitting flags into ranks 2, Loadout row and plates 1 to 2, the
  two-boss Keep 1 to 2, bots and build 1), **not counting the heroes**, which are the real cost and are already
  planned for after launch.
- **Risks.** Without the heroes the prizes run out after rank I; I would not build B before hero 3 exists. Two
  bosses in the Keep hall needs a crowd and camera check. "Storm II" is a mode name, not a card, but check it
  against your rule on rank numbers before I mock anything.
- **Before or after launch:** after. It is the home for the heroes, when they come.

### Option C. The Last Stand: win in the Storm, then keep going with the hero you built

New. It answers "level 1 again" from the other side: the Storm restart stays, but a Storm win no longer ends
just as the build is finished.

- **What changes.** After the Regent falls in the Storm, the win is yours and recorded. Then one choice:
  **End the march** or **Stand**. Stand keeps the same hero, level, skills, Paths and runes, and the waves keep
  coming until you fall. Falling in the Stand does not take the win away.
- **Waves (proposal, to be measured):** each wave has about 12% more enemy health than the one before; a
  Captain pair every third wave; a Lord you beat this march returns every fifth. Brotato sends both bosses every
  10th round; Vampire Survivors doubles enemy health every 30-minute cycle. Ours is steeper because a stand
  should last 5 to 10 minutes, not an hour.
- **What you win.** Your best wave, per hero and per setup, on the Loadout plate. Three Deeds from words already
  used: "Hold 5 waves in the Stand", 10, 15. **Unsure** whether a stand should also give a Storm mark for each
  returning Lord; I lean no, to keep marks about the march.
- **Why play it.** It is the only place a level-46 hero with finished Paths, two runes and three Domain bonuses
  fights at full strength for more than one battle. Every setup and rune pair becomes a question: how far does
  this one go?

| Hour | What the player does |
|---|---|
| 1 | Nothing. |
| 10 | First Storm win, first Stand, a wave number to beat. |
| 50 | Chasing a better wave with each setup; the three Stand Deeds. |
| 100 | Still has a number to beat with a build nobody has tried. This is the option that reaches hour 100 without new art. |

- **Owned art:** none new. Existing enemies, Captains, Lords, the Keep field, the Storm lightning.
  **Unsure:** where the Stand is fought. The Keep hall is indoors (no rain, no lightning today); the Keep
  Terrace is outdoors. One editor look decides.
- **Work: 4 to 5 rounds.** Waves past the Regent from one formula (1). The End / Stand choice, best wave on
  Loadout, three Deeds (1). Cards after level 46: the hero has about 49 cards plus passives, so hands may run
  dry; decide what a hand holds then (1). Bot runs, a 30-minute soak with the bigger crowd, player build (1 to 2).
- **Risks.** (1) Empty card hands late; solvable, but it is the part I cannot size until measured. (2) Crowd
  size and memory in a long stand; the soak test exists. (3) It is only reached after a Storm win, so few
  players see it early. That is normal for the genre (Brotato Endless sits behind nothing, Vampire Survivors
  Endless behind a relic) but it means C cannot carry the Storm alone.
- **Before or after launch:** after. A good first update: "The Last Stand" is one sentence of news and needs no
  art.

### Cut

- **Vows you tick (Hades' Pact).** Still the strongest long chase, still a new screen and reward table. And The
  Penitent and The Lone Hand already are our vows. Not re-pitched.
- **A shorter, faster Storm** (Vampire Survivors' Hurry). It would bring back "no time for Path cards".
- **A third rune socket as a Storm prize.** Changes every rune pair and the rune screen. Too much for a prize.
- **Storm palisades and shield banners on the map** (an old plan line). Art work for a look; A4 gets most of it
  from what is built.

## 4. My pick

**A now, C as the first update, B when the third hero exists.**

- A is the only option that fixes what you said (underwhelming, same map, level 1 again) for 4 to 5 rounds with
  nothing new to buy or draw, and it leaves your 10 Dec decision alone.
- A does not reach hour 100. C does, without art. B does, but only with new heroes.
- If you want the least before launch: **A1 + A5 only (2 rounds)**: the Stormcaller rune, the sentence on
  Loadout, and the two bot notes. The rest waits.

> Inference: A1 is the piece that matters most. One usable prize, won in the first eight minutes of the first
> Storm march, turns "why play it" into "I want that rune". Everything else in A is support.

## 5. Questions

1. Which: **A**, **B**, **C**, or my pick (**A now, C later**)?
2. Before launch: **all of A**, **A1 + A5 only**, or **nothing**?
3. Storm start with a Sigil of your choice (A3): **yes** or **no**?
4. Storm look for a full Storm banner (A2): **yes** or **no**? If yes I send labelled renders, one per message.

## 6. Sources (read 2026-12-21)

- Brotato Dangers: https://brotato.wiki.spellsandguns.com/Dangers (fan wiki; totals per Danger, one unlock per
  Danger). The page does not say the unlocks are characters; the names are Brotato characters.
- Brotato Endless: https://brotato.wiki.spellsandguns.com/Endless_Mode (via search summary: both bosses every
  10th round, the factor climbing from round 36).
- Hades Pact conditions, ranks and Heat costs:
  https://www.rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards
- Hades: 15 conditions, 63 Heat at most: https://www.thegamer.com/hades-heat-pact-punishment-trivia/ (via search
  summary). Rewards per weapon up to Heat 20: https://www.thegamer.com/hades-how-to-get-more-titan-blood/ and
  https://www.gamesradar.com/hades-weapon-upgrades (via search summary; they disagree on the amount).
- Slay the Spire Ascension, all 20 steps, per character: https://slaythespire.wiki.gg/wiki/Ascension
- 20 Minutes Till Dawn Darkness, all 16 steps and the reward: https://20minutestilldawn.wiki.gg/wiki/Darkness
- Vampire Survivors Hyper, Hurry, Endless: https://vampire-survivors.fandom.com/wiki/Stages (via search summary;
  the page itself refused reading today). Endless cycle numbers from one guide in the same search, not confirmed.
- Vampire Survivors Arcanas: https://primagames.com/gaming/all-arcana-cards-in-vampire-survivors and
  https://rogueranker.com/vampire-survivors-arcanas/ (via search summary; 1 at the start, 3 at most; the 11:00
  and 21:00 chests come from one guide).
- Halls of Torment Agony: https://primagames.com/gaming/halls-of-torment-what-is-agony-mode (via search
  summary). Torment level numbers: Steam patch notes via https://steamdb.info/patchnotes/15993466 and
  https://steamdb.info/patchnotes/17250974 (via search summary; the notes disagree).
- Ravenswatch difficulties: https://gamerblurb.com/articles/ravenswatch-how-to-unlock-difficulty-changes
  (unlock order only; no numbers).
- Our own facts, read today: `MarchWaves.cs` (Storm numbers and ladders), `StormStrikes.cs` (strike timing,
  18% to the hero, patch size), `StormWeather.cs`, `Campaign.cs` (Storm marks), `MarchSpoils.cs` (Captain
  points, "The Storm opens"), `DeedsCatalogue.cs` (Storm feat per hero, "9 points in two Domains", runes
  counted from code), `Setups.cs` (12 setups, look for a full banner), `GMMarchMap.Route.cs` (STORM header),
  `RegentEndingWeather.cs` (the storm front exists), `docs/plan/plan.json` (now line, scope, the two bot notes,
  the after-launch list), `docs/briefs/long_march_design_2026-12-10.md` sections 6, 8 and 9,
  `docs/briefs/storm_rethink_2026-12-10.md`.
