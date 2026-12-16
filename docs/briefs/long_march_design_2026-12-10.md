# The long march: 14 battles (Fable, 2026-12-10)

Design only. Nothing is built, and no code, scene, asset, save or build was touched. You review it point by
point; after that it becomes Codex briefs.

How to read it:

- **Today** = what the code does now (read on 2026-12-10). **New** = the proposal.
- **(P)** = a starting number I derived; the bot tunes it. **Inference** = my reasoning, not a measured fact.
- "Row" = a row of territories on the conquest map (today the code calls it a line). "Step" = one battle of the
  march. Today row and step are the same thing. In this design they are not. On screen neither word appears: the
  player reads "Battle 6 of 14".

**The short version**

| # | Point | Today | New |
|---|---|---|---|
| 1 | Length | 9 battles | **14 battles**: 13 fields and the Pale Keep. One field is left out each march. |
| 2 | Map | one battle per row | **Same map, same art. You fight two territories in rows 2 to 6.** No rebake. |
| 3 | Lords | 3 of 8 | **5 of 8**: one of each Domain, plus a second Bone or Blood Lord before the Keep. |
| 4 | Enemy types | all met by battle 7 | spread to battle 11; one new type per battle up to battle 8. |
| 5 | Levels | about 33 at the end | **about 42** at the end; 14 at battle 5, 29 at battle 10, 39 at the Keep. |
| 6 | Domain points | Lord +3, battle +1 | **Lord +2**, battle +1. Ladder stays 3 / 6 / 9. About 4 bonuses a march, as now. |
| 7 | Path cards | weighted draw | the Path pair is in the next hand; upgraded skills come up more often. |
| 8 | Storm | 9 battles | 14 battles, fresh start, same rules, ladder moved to match. |
| 9 | Time | 10 to 15 min (you) | 16 to 23 min for you, 22 to 30 for a median player (estimate). One extra wave if under 25. |
| 10 | Saves | | A 9-battle march in progress ends. Runes, looks, Lord wins and the Storm are kept. |
| 11 | Work | | 9 to 11 Codex rounds in four lanes, one player build. |

---

## 1. Step count: 14

**14, not 15.** There are 14 fields and each may be fought once. A 15-battle march would need every field every
march, with no spare: the deal would have exactly one way to lay out the road, and any choice you made could
leave a later row with nothing to offer. With 14 battles one field is spare. That spare is what keeps one real
"which do I leave" choice per march and lets the deal always find a road.

### 1.1 The step table

The map keeps its 8 rows and 19 territories. Row regions are as baked today (`MarchLand.Layout`); nothing moves.

| Battle | Map row | Kind | Territories shown | You fight | Faction |
|---|---|---|---|---|---|
| 1 | 1 | ordinary | 1 (Bone) | it | Pale Court |
| 2 | 2 | ordinary or Captain | 3 (Bone, Bone, Hex) | one | Pale Court or Cinder Host |
| 3 | 2 | ordinary or Captain | the 2 left | one | Pale Court or Cinder Host |
| 4 | 3 | **Lord** | 2 (Bone Lord, Hex Lord) | one | your choice of order |
| 5 | 3 | **Lord** | the 1 left | it | the other one |
| 6 | 4 | ordinary or Captain | 3 (Frost, Bone, Hex) | one | Pale Court or Cinder Host |
| 7 | 4 | ordinary or Captain | the 2 left | one | Pale Court or Cinder Host |
| 8 | 5 | ordinary or Captain | 3 (Frost, Bone, Blood) | one | Pale Court or Cinder Host |
| 9 | 5 | ordinary or Captain | the 2 left | one | Pale Court or Cinder Host |
| 10 | 6 | **Lord** | 2 (Frost Lord, Blood Lord) | one | your choice of order |
| 11 | 6 | **Lord** | the 1 left | it | the other one |
| 12 | 7 | ordinary or Captain | 3 (Frost, Frost, Blood) | one | Pale Court or Cinder Host |
| 13 | 8 | **Lord** | 2 (Graven Hollow, Bone Lord · a Blood Lord) | one | Pale Court or Cinder Host |
| 14 | Keep | the Pale Regent | 1 | it | Pale Court |

- **Lord rows stay rows 3, 6 and 8. Captain (elite) rows stay rows 2, 4, 5 and 7.** Both rules are unchanged;
  only the number of battles fought in a row changes. (Today: `IsLordLine` 3, 6, 8; `IsEliteLine` 2, 4, 5, 7.)
- Captain battles at Night: 2 a march, one in row 2 or 4 and one in row 5 or 7. **Unchanged.**
- A territory whose region has no unused field left is shown closed, with no marker. **This exists today**
  (review R3, 9 Dec). It will show more often late in the march; see the honest note below.

### 1.2 What you really choose

Each field is fought at most once, and Cold Harrow is held back for Graven Hollow in row 8 (today's rule, kept).
That leaves, outside the Lord battles:

| Region | Fields | Territories they can appear on |
|---|---|---|
| Bone | Gallows Heath, Blackfen, Vesper Abbey (+ Cold Harrow, row 8 only) | rows 1, 2, 2, 3, 4, 5 |
| Hex | Cinderwick, The Chained Ring, Thornwald | rows 2, 3, 4 |
| Frost | Keep Terrace, Rimewatch, Redwater Ford, Redwater Gate | rows 4, 5, 6, 7, 7 |
| Blood | Scorchmoor, The Cinder Seat, Ironmaw | rows 5, 6, 7, 8 |

So a march is: battle 1 Bone; a Bone and a Hex Lord; a Frost and a Blood Lord; and seven more battles drawn from
1 Bone, 2 Hex, 3 Frost and 2 Blood fields (8 on offer, 7 fought). Your choices:

1. **The order** inside each row: which Lord first, which field first. The same field as battle 6 or battle 9 is
   a different fight (other enemy types, other strength).
2. **The one field you leave.**
3. **Battle 13:** the second Bone Lord at Graven Hollow, or the second Blood Lord. This decides whether Bone or
   Blood can reach its second bonus (section 6).
4. Where the two Captain battles fall, and with them which rune.

**Faction spread.** Pale Court (Bone and Frost fields): 7 or 8 battles plus the Keep. Cinder Host (Hex and Blood):
5 or 6. Battles 1 and 14 are always Pale Court. The first Cinder Host battle is battle 2 at the earliest and
battle 5 at the latest (today: line 2 at the earliest).

> Honest note (inference): with 13 of 14 fields used, the last third of the road is close to fixed. That is the
> price of "each field once" on 14 fields, on any map. The genre games you asked about work the same way (Hades
> and Slay the Spire show every region every run); what differs is the build, the Lords and the order.

---

## 2. Fit check on the conquest map

I read `World/MarchLand.cs`, `World/Editor/MarchLandBuilder.cs`, `March/MarchDeal.cs`, `March/MarchRun.cs` and the
three `GMMarchMap` files.

**Result: a 14-row road does not fit the map. A 14-battle road on the existing 8 rows does, with no art work.**

| Fact (from the code) | What it means |
|---|---|
| The land is baked by `MarchLandBuilder` for exactly 9 rows: `MarchLand.Lines = 9`, `Spots = 21`, row height `LinePx = 172.6` screen pixels, `Count = {1,1,3,2,3,3,2,3,2,1}`. Coast, territory borders and each field's paint are baked per territory into a 3072 × 2156 texture. | Rows are not a number you can change. 14 rows on the same hide would be about 111 px tall each (172.6 × 9 / 14). A territory's marker alone is 76 px and its name tag 36 px, under a landmark. **It does not fit.** |
| Landmark kits are written per row (`t.line == 3`, `== 4`, `== 7`, `< 7`), and Lord flags are baked on rows 3, 6 and 8 only. | A rebake to more rows means re-authoring the dressing and re-approving the look. Several rounds plus your eye. Not the cheap road. |
| The map has **19 battle territories**; a march today fights 8 of them and passes 11. | There is room for 13 battles on the land as it stands. |
| The shader arrays hold 24 territories (`br[6]`, `mask[FieldCount * 6]`); 21 are used. | No shader limit is hit. |
| `MarchRun.Checkpoint.path` is one choice per row; "win any territory of a line and the whole line is yours". The gold border advances by `cleared` rows (`_Top`). | **The one real code change:** a step is no longer a row. Path becomes a list of (row, territory); the border advances when a row's battles are done. |
| The header draws one diamond per battle at a 43 px pitch in a 420 px plate (`RouteHeader`). 14 diamonds need 597 px. | Widen the header plate from 420 to about 650 px. The "choose next battle" plate starts at x = 707, so it clears. Same plate art. |
| `PrepareLine` re-deals a row's fields when the row opens, from fields not yet fought, and closes a territory with none left. | Kept. It must also run before the second battle of a row, and the deal must check at the start that a full 13-field road exists (a small solver over 4 regions; no player-visible rule). |

**The cheapest fix, and my pick: two battles in rows 2 to 6.** No rebake, no new art, the approved map look
untouched. Your standard goes up on each territory you win (the hero flag per territory already exists), and the
gold border closes round the row when its second battle is won.

Not checked by running the game: how two won territories side by side look with their flags and tags. That is the
first thing lane 1 shows you as an editor still.

---

## 3. Lords: 5 of 8

| | Today | New |
|---|---|---|
| Lords a march | 3 (rows 3, 6, 8: you pick one territory in each) | **5**: both territories of row 3, both of row 6, one of row 8 |
| Battles | 3, 6, 8 | **4, 5, 10, 11, 13** |
| Which Lords | whichever territory you pick | Battles 4 and 5: one Bone Lord and one Hex Lord. 10 and 11: one Frost and one Blood. 13: the other Bone Lord (Graven Hollow) or the other Blood Lord. |
| How they are drawn | each Domain's two Lords are shuffled; territories take them in order (`Deal`, `lordsLeft`) | **the same code**, no change |
| Sigil | each Lord gives his Domain's Sigil; if you carry another you choose | the same. You are now offered all four Domains' Sigils every march. |
| Rune | each Lord gives his own rune (8 Lords, 8 runes) | the same |
| Lord's court | row 3: four Grave Guards. Later: a captain and four guards (Pale) or a captain and two fiends (Cinder). Row 8 Pale Lord: the Warden and two captains. | the same, by row. Battles 4 and 5 use the row-3 court, 10 and 11 the middle one, 13 the row-8 one. |
| First Lord is softer (300 health per level, not 380) | battle 3 | battles 4 **and** 5 (P) |

**Lords come in pairs** (4 and 5, then 10 and 11). I chose this because the Lord flags and the row rule already
sit on rows 3, 6 and 8, so it costs nothing on the map. A Lord battle is the short kind (3 waves; Vael at Night
was measured at 74 s), so two in a row is about one long battle. The other way, spreading five Lords over other
rows, needs new flags and a map rebuild. Question 2.

**Two things this changes outside the march** (both need your word):

- **Looks.** Today a new look comes at 1, 5 and 12 Lord wins: marches 1, 2 and 4 at 3 Lords a march. At 5 Lords a
  march that would be marches 1, 1 and 3. New: **1, 8 and 20** (P), which is marches 1, 2 and 4 again.
- **Runes.** A march now has 7 rune chances (5 Lords, 2 Captains) instead of 5. A new player could own all 8
  runes after two marches either way; the first march just gives more of them. I would leave it. Flagged so it
  is your choice, not an accident.

---

## 4. Enemy ladder over 14 battles

"Battle" below is the earliest battle a type may first appear in (`Pale`, `Host`, `StormPaleLadder` in
`MarchWaves.cs`). Battle 1 stays plain skeletons, with Grave Runners joining in its third wave, as today.

### 4.1 Night

| Type (Pale Court · Cinder Host) | Pale today | Pale new (P) | Host today | Host new (P) |
|---|---|---|---|---|
| Fast (Grave Runner · Ember Runner) | 1 | 1 | 4 | 3 |
| Ranged (Grave Ranger · Cinder Hurler) | 2 | 2 | 5 | 5 |
| Armour (Grave Guard · Cinder Legionary) | 3 | 3 | 6 | 7 |
| Second (Grave Wraith · Gargoyle) | 4 | 5 | 6 | 8 |
| Brute (Grave Behemoth · Cinder Fiend) | 5 | 7 | 7 | 10 |
| Captain (Bone Captain · Ember Captain) | 6 | 9 | 6 | 9 |
| Caster (Necromancer · Ash Witch) | 7 | 10 | 7 | 10 |
| Giant (Tomb-bearer · Slag Golem) | 7 | 11 | 7 | 11 |
| The Warden (Pale only, in the last Pale Lord's court) | 8 | 13 | | |

| Rule | Today | New (P) |
|---|---|---|
| New types a battle may introduce | 1 before battle 5, 2 from battle 5 | 1 through battle 8, 2 from battle 9 |
| Two captains alive at once | from battle 8 | from battle 12 |
| Necromancer may open wave 2 | the last Lord battle (8) and the Keep | the last Lord battle (13) and the Keep |
| Giant's first entrance | wave 4 of its battle; in a Captain battle he joins the Captain's guard | the same |
| Captain battle (waves 2 and 3 open with a captain and guard; ends when the named Captain falls) | | the same |

Why the Host numbers are not simply stretched: Hex fields are only on rows 2 to 4 (battles 2 to 7) and Blood
fields on rows 5 to 8 (battles 8 to 13). So the Host's first three types are met on Hex ground and its heavy ones
on Blood ground.

### 4.2 Storm

| | Today | New (P) |
|---|---|---|
| Pale Court | Ranger 1, Runner 1, Guard 2, Wraith 2, Behemoth 3, Captain 5, Necromancer 5, Tomb-bearer 5 | Ranger 1, Runner 1, Guard 2, Wraith 3, Behemoth 4, Captain 6, Necromancer 7, Tomb-bearer 8 |
| Cinder Host | the Night number minus 2; Captain and Ash Witch from 5 | the Night number minus 3 (not before battle 2); Captain 6, Ash Witch 7 |
| Captains and casters join ordinary waves from | battle 5 | battle 6 |
| A captain leads each ordinary battle's last wave | from battle 5 | from battle 6 |
| New types a battle may introduce | 2 | 2 |

---

## 5. Wave strength and XP

### 5.1 Levels

**The level curve does not change** (`BuildData.XpToNext`). Only the XP each battle holds is re-cut.

| | Today | New |
|---|---|---|
| Level at the start of battle 5 | 16 | **14** |
| Level at the start of battle 10 | (the march has ended at about 33) | **29** |
| Level at the start of the Keep | 30 | **39** |
| Level at the end | about 33 | **about 42** |
| Level-ups per battle, average | 3.6 | 3.0 |

Why 42 and not 50: a hero with six skills has about 49 cards to take (main attack 9, five skills 8 each), plus
passives (BUILD_DESIGN pick budget). At 42 you finish the main attack and about three skills, and still have to
choose what to leave. At 50 you would take everything and the build would stop being a choice. It also means a
card hand about every 34 seconds instead of every 22 (inference from the time estimate in section 9).

XP held by each battle (P). Today's nine: 370, 930, 1,065, 2,975, 3,400, 3,250, 4,800, 4,000, 4,200 (24,990).

| Battle | 1 | 2 | 3 | 4 L | 5 L | 6 | 7 | 8 | 9 | 10 L | 11 L | 12 | 13 L | 14 Keep |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| XP | 370 | 800 | 1,000 | 1,470 | 2,400 | 2,900 | 3,200 | 3,500 | 3,750 | 3,200 | 3,300 | 3,900 | 3,600 | 4,760 |
| Level at its start | 1 | 5 | 8 | 11 | 14 | 16 | 20 | 23 | 26 | 29 | 31 | 33 | 36 | 39 |

Total 38,150. Battle 1 is exactly today's battle 1.

### 5.2 Enemy health and damage (P)

Rule used: **an enemy is as strong against a hero of a given level as it is today.** Today's nine rows were read
as "strength at the level the hero arrives with" (levels 1, 5, 9, 12, 16, 20, 23, 27, 30) and the new rows are
read off that line at the new arrival levels. Past level 30 the line is continued at its last slope.

| Battle | 1 | 2 | 3 | 4 L | 5 L | 6 | 7 | 8 | 9 | 10 L | 11 L | 12 | 13 L | 14 Keep |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Health × | .80 | 1.05 | 1.28 | 1.62 | 2.08 | 2.40 | 4.20 | 6.00 | 7.20 | 8.80 | 10.0 | 11.2 | 13.0 | 14.8 |
| Melee damage × | .44 | .60 | .74 | .89 | .97 | 1.00 | 2.15 | 2.45 | 2.64 | 2.93 | 3.17 | 3.40 | 3.75 | 4.10 |
| Ranged damage × | .26 | .38 | .50 | .61 | .82 | 1.00 | 2.15 | 2.45 | 2.64 | 2.93 | 3.17 | 3.40 | 3.75 | 4.10 |

Today's rows, for comparison: health .80, 1.05, 1.35, 1.75, 2.40, 4.20, 6.00, 7.60, 9.40; melee .44, .60, .78,
.94, 1.00, 2.15, 2.45, 2.70, 3.05.

- The step from battle 6 to 7 (2.40 to 4.20) is today's step from battle 5 to 6, kept. If the bot shows a wall
  there, it is the first number to soften.
- Lord health is already "950 × the hero's level" (`DuelDirector`), so Lords follow the levels by themselves.
- Everything past level 30 is new ground. Nobody has played a level-39 hero. The bot must prove battles 10 to 14.

### 5.3 Kill counts: not raised

| Battle kind | Waves | Kills in the battle today | New |
|---|---|---|---|
| Ordinary and Captain | 4 | 136 to 176 | inside the same range. No row above 176. |
| Lord | 3 (he joins the last) | 60 to 90 before he joins | the same range. No row above 90. |
| Keep | 3 | 132 | 132 |

Foes near you and time between groups: each new row takes the values of today's row at the same strength. More
battles, the same battles.

---

## 6. Domain points and spoils

| | Today (9 battles) | New, if nothing changed | **New, my pick** |
|---|---|---|---|
| Ordinary battle | +1 | +1 | +1 |
| Captain battle (Night) | a rune, no points | the same | the same |
| Lord | +3 | +3 | **+2** |
| Ladder | 3 / 6 / 9 | 3 / 6 / 9 | 3 / 6 / 9 |
| Points in a march | 12 (3 Lords, 3 ordinary) | 21 | **16** (5 Lords, 6 ordinary) |
| Bonuses in a march | about 4 | 5 to 7 | **3 to 5** |

Why change the Lord: with +3, a Lord alone gives his Domain's first bonus. Now that every march meets a Lord of
every Domain, every march would get all four first bonuses without choosing anything. With +2 you need the Lord
**and** one of his Domain's fields, so the route decides the build again.

What a march can reach with +2 and +1:

| Domain | Most points at Night | Bonuses |
|---|---|---|
| Bone | 4, or 6 with the Graven Hollow Lord | 1, or 2 |
| Hex | 4 | 1 |
| Frost | 5 | 1 |
| Blood | 4, or 6 with the second Blood Lord | 1, or 2 |

- The second bonus is a commitment, made at battle 13. The third (9 points) is reached only in the Storm, where
  Captain battles also give points. That matches "Storm is where the third bonuses are won" (9 Dec).
- This reverses "Lords give 3 Domain points" (yours, 7 Dec). Question 3. If you keep +3 the ladder stays and a
  march gives 5 to 7 bonuses.
- Reward screen, map tags and the DOMAINS page read the number from one place (`MarchSpoils.For`), so the words
  follow. The tag reads "+2 Bone · Bone Storm", as today's "+3".
- Keep win line: "The Storm opens" (first win) or "The march is won". Unchanged.

---

## 7. Path cards

Two changes to how hands are dealt (`Build.RollOffers17`). No choice is removed.

| | Today | New |
|---|---|---|
| **P1.** A skill has its 4 upgrades and no Path yet | its Path pair goes into the draw at weight 4, against everything else | **the next hand is that skill's Path pair plus one ordinary card.** If you take the ordinary card, the pair is in the following hand again. Two skills ready: the one that was ready first. |
| **P2.** An upgrade card for a skill you own | weight 1.6, whatever you have put into it | **1.6 + 0.8 for each upgrade already taken on that skill**: 1.6, 2.4, 3.2, 4.0 |
| The gate | 4 upgrades | 4 (unchanged) |
| New skill card | 1.5 with fewer than 3 skills, then 0.8 | unchanged |
| Path side card / last card | 3 / 6 | unchanged |
| Most skills | 6 | unchanged |

What P2 does, from the weights alone: with four skills and nothing upgraded, each skill's upgrade is a quarter of
the skill cards. After two upgrades on one skill it is 40% (3.2 of 8.0), after three 45%. It follows what you
pick; it never hides the other skills.

Target (inference, to be measured): a player who favours one skill opens the first Path during battle 3 or 4,
and ends a march with at least three Paths opened and one finished.

---

## 8. Storm

It stays what it is: opened by the first Regent win with that hero, chosen on hero select for a new march, a
fresh start at level 1. It gets the same 14 battles and the same map.

| | Today | New |
|---|---|---|
| Battles | 9 | 14 |
| Health × / damage × / speed / attack time / foes and kill counts | 1.25 / 1.30 / +15% / −15% / +20% | unchanged |
| Enemy types | two battles early | three battles early (4.2) |
| Captain battles | 4, one in each of rows 2, 4, 5, 7 | unchanged |
| Captain battle points | +1 with a new rune, +2 if you own it | unchanged |
| A captain in the last wave of ordinary battles | from battle 5 | from battle 6 |
| Lord's court | one more captain | unchanged |
| Lightning, rain, sky, cold weapon edge | | unchanged |
| Storm marks | one per Lord won in the Storm, 8 in all | unchanged. 5 Lords a march, so the banner fills in two Storm marches instead of three. |
| Level at the end | Night + about 3 | Night + about 4 (20% more kills): about 46 (inference) |

Kill counts with the Storm's +20% go to at most about 211 in an ordinary battle (176 × 1.2), as today.
Characters unlocked by the Storm are after Early Access and not part of this design.

---

## 9. Target time

Measured: bot battles take 90 to 150 s. Vael's Lord battle took 74 s at Night. You finished 9 battles in 10 to
15 minutes including cards and the map, which is 67 to 100 s a battle all in.

| Estimate | How | March time |
|---|---|---|
| You | 14 × (67 to 100 s) | **16 to 23 min** |
| A median player (inference) | 8 ordinary or Captain battles at 90 to 150 s, 5 Lords at 75 to 120 s, the Keep at about 3 min (not measured), about 41 card hands at 5 s, 14 map stops at 10 s | **27 to 39 min of play at bot pace; I expect 22 to 30** once players are as quick as the bot's better runs |

Not measured: the Keep's length, card and map seconds, and any battle past level 30. The first bot run replaces
this table.

**The trigger.** After the build, take the wall-clock time of winning marches: yours, and the active bot's median
over 20 marches.

- **25 min or more (bot median): stop.** Nothing is added.
- **Under 25 min:** ordinary and Captain battles from battle 6 on get a **fifth wave**, opened by that battle's
  newest enemy type, with a kill count like their fourth. That is 5 battles and roughly 2 to 3 minutes.
- **Still under 25:** Lord battles get one more wave before the Lord joins (5 battles, about 2 more minutes).
- Never: higher kill counts in the existing waves.

Your own time will likely stay near 20 minutes. The target is the median player, who also loses marches first.

---

## 10. Saves

- `Campaign.SaveVersion` 9 → 10, because the march's path changes shape.
- **A 9-battle march in progress ends.** The file is set aside under a new name, as was done for versions 8 and
  9. The hero keeps runes and sockets, Lord wins, the chosen look, the Storm and its marks. Level, skills, Domain
  points and the road are gone, as after any march.
- No conversion of old marches. Lord wins already earned stay as they are, even with the new look thresholds.

---

## 11. Work plan

Rounds are Codex rounds of 20 to 60 minutes: compile and a quick editor test per change, **one player build at
the end**. Lanes share no files except where marked.

| Lane | Files | Work | Rounds |
|---|---|---|---|
| **1. The road** | `March/MarchRun.cs`, `March/MarchDeal.cs`, `Campaign.cs` (save), `World/MarchLand.cs` (`Apply` only; no builder, no scene) | Step is no longer row: 14 steps over 8 rows, two battles in rows 2 to 6; path as (row, territory); the deal's road check; second-battle re-deal; Lords on both territories of rows 3 and 6; save version 10. First output: an editor still of a row with two won territories. | 3 |
| **2. Battles** | `March/MarchWaves.cs`, `March/MarchNamedBattle.cs`, `Battle.cs` (first-Lord softness only) | 14 strength rows, XP per battle, the three ladders, and every rule keyed to a battle number (list below). | 3 |
| **3. Map and words** | `March/GMMarchMap*.cs`, `UI/Scripts/GMMarchMap.cs`, `March/MarchSpoils.cs`, `KnightLooks.cs`, reward screen and DOMAINS page text | Header for 14 diamonds (plate 420 → 650 px, same art); markers and flags for a half-won row; Lord +2; looks at 1 / 8 / 20; "Battle N of 14" everywhere. Starts after lane 1's first round (it reads the new path). | 2 |
| **4. Cards** | `Build.cs`, `Forks.cs` | P1 and P2. Independent; can go first. | 1 |
| Merge, bots, tuning, player build | | Section 11.2 | 2 to 3 |
| **Total** | | | **9 to 11** (+1 to 2 if the time trigger fires) |

Rules keyed to a battle number that lane 2 must move (all read from `MarchWaves.cs` unless noted):

| Rule today | New |
|---|---|
| `Steps` table and `Experience()`: 9 entries | 14 (section 5) |
| First Lord softer when the battle is 3 | battles 4 and 5 |
| Two new types allowed from battle 5 | from battle 9 |
| Two captains alive from battle 8 (`Stage >= 7`) | from battle 12 |
| Necromancer may open wave 2 in battle 8 | in battle 13 |
| Pale Lord court by battle (3: guards; 8: the Warden) | by row (row 3, row 8) |
| Warden may appear from battle 8 | from battle 13 |
| `StormLadderLead` 2, `StormSpecialDebut` 5 | 3 and 6 |
| Damage cap on special hits in battles 1 and 2 | unchanged |

### 11.1 What is not touched

`MarchLandBuilder`, the baked hide, `March_Harrowmark.unity`, every battle scene, all art and effects, the hero,
skills and their Paths, runes, the Regent and the ending.

### 11.2 Tests

| # | Check | How | Pass |
|---|---|---|---|
| T1 | The deal always works | 2,000 seeded deals walked by a bot that picks at random, Night and Storm | 14 battles every time, no field twice, never a row with nothing to fight, 5 Lords, 2 Captains (Storm 4) |
| T2 | Levels land | Active bot, 20 Night marches, level logged at each battle's start | within 1 of 14 at battle 5, within 2 of 29 at battle 10 and of 39 at the Keep |
| T3 | Time | The same runs, wall clock and `battleSeconds` | median winning march reported; the section 9 trigger applied |
| T4 | Deaths | Where each lost march ended | no single battle takes more than 30% of all deaths; active bot wins 20 to 35% at Night (the 9 Dec target) |
| T5 | Standing still loses | Idle bot, 10 seeds | dead in battle 1, as now |
| T6 | Enemy types | Spawn log | no type before its battle in 4.1; no battle up to 8 introduces more than one |
| T7 | Paths | Active bot with a favourite skill, and one that picks at random | favourite: first Path by the end of battle 4 in 9 of 10 marches. Random: at least one Path by the Keep in 9 of 10. |
| T8 | Points | 200 dealt marches walked by a bot | 3 to 5 bonuses; no Domain at its first bonus from a Lord alone; no march reaches 9 at Night |
| T9 | Storm | Active bot, 10 Storm marches | ends 3 or more levels above Night; wins no more than Night |
| T10 | Old saves | Start the build on a version-9 save with a march in progress | no error; march gone; runes, looks, Lord wins, Storm kept |
| T11 | Player build | I play a full Night march in the exe myself: map after every battle, a half-won row, both Lord pairs, battle 13's choice, the Keep, the ending | no closed territory I am asked to pick; header, tags and plates clear of each other at 16:9 and 16:10; proof shots checked and deleted |

---

## 12. Questions for you

1. **14 battles with two fights in rows 2 to 6**, on the map as it is. Yes?
2. **Lords in pairs** (battles 4 and 5, 10 and 11, then 13). Yes, or spread them, which costs new flags and a map
   rebuild (about 2 more rounds and your eye on the map)?
3. **Lord +2** instead of +3, so a march still gives about 4 bonuses. Or keep +3 and accept 5 to 7?
4. **Looks at 1 / 8 / 20 Lord wins** instead of 1 / 5 / 12?
5. **End level about 42.** Higher means more cards and nearly every skill finished; lower means fewer hands.
6. Path fix **P1 + P2** with these numbers: yes? It can be built first, on its own, in one round.

## Owner decisions (2026-12-10)
1. 14 battles, two fights in rows 2-6: **yes**.
2. Lords in pairs (4-5, 10-11): **pairs**.
3. Lord Domain points: **+2**.
4. Looks at 1 / 8 / 20 Lord wins: **yes**.
5. End level about 42: **OK**.
6. Path fix P1 + P2: **yes**, goes first as its own round.
Nothing built yet; build starts only on the owner's go.
