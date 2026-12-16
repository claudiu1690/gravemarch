# Polish step (step 5): design for the owner's seven points

_Written 2026-12-09 by Fable (creative director). Design only: no code, asset, scene, plan or save was changed and
nothing was run. The owner picks from this; then Codex builds._

_**Revision 2, 2026-12-09, after the owner's answers:** 1.1 (XP from kills), 1.5 (replay without a cap), 3.3 and the
new 3.5 (lightning), 6, 7 and 8.1 were rewritten; 1.2, 1.3, 1.4, 3.4 and 9 got the small edits those changes need.
Sections 2, 4 and 5 are untouched._

_Read for this: `docs/briefs/march_design.md`, `docs/briefs/polish_research_2026-12-09.md`, `docs/plan/plan.json`
(step 5 "Polish", freeze rule), `docs/research/brotato_pacing.md`, and the code on disk today
(`Core/Scripts/March/MarchWaves.cs`, `MarchRun.cs`, `MarchSpoils.cs`, `BattlePlaces.cs`, `DomainRules.cs`, `Stats.cs`,
`VariantRoster.cs`, `Progression.cs`, `UI/Scripts/GMRunesScreen*.cs`), plus web research on 2026-12-09 (section 9)._

**How to read this**

- **[owner]** = your words or an earlier decision. **[measured]** = today's tests. **[code]** = read from source today.
- **(P)** = my proposal. Every (P) number is a start value; near enough is fine, no extra rules to hit a target.
- "Battle 3" always means the third battle of the nine in a march. A "round" is one Codex round (20 to 60 minutes,
  measured on this project).
- Each point has: what is wrong, options, my pick, and checks we can measure. Section 7 is the build order,
  section 8 the questions only you can answer.

**The short version** (revised after your answers, see "Owner decisions" at the end)

| # | Your point | What is built | Rounds |
|---|---|---|---|
| 1 | Too easy; idle wins | Standing still is the losing play: harder hits and more foes early, not spongier foes. The hero you never touch loses battle 1. | 2 |
| 1b | Levels must not be fixed | **XP comes from kills**, as shards you pick up. Each enemy type has a worth, later battles are worth more, the level curve stays. (1.1) | 3 |
| 2 | Replay to level up | **Any land you have won can be fought again, as often as you like.** It gives XP and cards only, and its garrison thins each time, so the return shrinks without a cap. (1.5) | 3 |
| 3 | Domain points too easy | Ordinary battle +1, Lord +3, ladder stays 3 / 6 / 9. First bonus around battle 3, about four bonuses a march instead of eight. | 1 |
| 4 | Battle 1 shows "every type" | Battle 1 gets plain skeletons only; dressed bodies belong to the type that owns them; one new type per battle early on. | 1 |
| 5 | Runes panel | The rune leaves its slot and follows the cursor; both sockets answer with a frame and a caption. Spec in section 4. | 2 |
| 6 | Sound | Sonniss free bundle for a listen; you buy "Battles", Intersonic "Boss Battles", and BOOM "Medieval Melee" (Designed) after its demo. | 3 |
| 7 | Storm = Night with rain | Faster and more foes, the enemy ladder two battles early, its own spoils, **and lightning that strikes the battlefield** (3.5). | 3 + 3 |
| | Merge, player build, idle and active tests | | 2 |
| | **Total** | | **23** |

---

## 1. Difficulty, replay and Domain points: one problem, three faces

### 1.1 How levels are earned: XP from kills (revised 2026-12-09, your decision)

**What is wrong.** Today every battle hands out exactly one level per wave, whatever you do
(`BattlePlaces.SetEntryXpBudget`: target level = level + wave count; each kill gives a share of that). A march is
4+4+3+4+4+3+4+3+3 = 32 levels for everybody. None of the games we follow does this:

| Game | Where XP comes from | Numbers (read 2026-12-09, sources in section 9) |
|---|---|---|
| Vampire Survivors | Gems dropped by kills, picked up by walking near them | Blue gems hold up to 2 XP, green up to 9, red anything above. With more than 400 gems on the ground, new XP is added to one red gem instead of a new drop. |
| Brotato | Materials dropped by kills, picked up | A level costs (level + 3)²: 16 for the first, 25 for the second, 169 for the tenth, 529 for the twentieth. |
| Halls of Torment | Gems dropped by kills, picked up; the pick-up range starts small and is a stat | Gem sizes about 1 / 10 / 100 / 1000 (a player's post, not the developer). |

**The rule (P).**

1. **Every foe is worth XP when it dies.** XP = the type's worth × the battle's XP factor.
2. **The type worth is the number each enemy already carries in `Enemy.cs` [code]**, unused by the march until now:

| Foe | Worth | Foe | Worth |
|---|---|---|---|
| Risen Soldier / Cinder Thrall | 1 | Grave Behemoth / Cinder Fiend | 30 |
| Grave Runner / Ember Runner | 1 | Bone Captain / Ember Captain | 45 |
| Grave Ranger / Cinder Hurler | 2 | Necromancer / Ash Witch | 45 |
| Grave Guard / Cinder Legionary | 4 | The Champion | 40 |
| Grave Wraith / Gargoyle | 4 | Tomb-bearer / Slag Golem | 120 |

   Codex confirms each row against the kind table before building on it (I matched them by their stat lines).
   Foes a Necromancer raises are worth nothing (as today, `noXp`), so nobody keeps a Necromancer alive to farm.
3. **The level curve stays as it is in the code** (`BuildData.XpToNext`): 35 × level + 5 up to level 12 (40, 75,
   110, 145 …), then 850 a level to 20, 1,200 to 27, 1,400 to 39. Every skill, card pool and Lord was tuned on it.
4. **The battle's XP factor** is one number per battle. It is set so that a player who clears the battle and picks
   up what falls lands on today's pace. Codex computes it from the final wave tables (after 1.3), from this table:

| Battle | 1 | 2 | 3 (Lord) | 4 | 5 | 6 (Lord) | 7 | 8 (Lord) | 9 (Keep) |
|---|---|---|---|---|---|---|---|---|---|
| Level at the start, at par | 1 | 5 | 9 | 12 | 16 | 20 | 23 | 27 | 30 |
| XP the battle should hold | 370 | 930 | 1,065 | 2,975 | 3,400 | 3,250 | 4,800 | 4,000 | 4,200 |

   Example: battle 1 after 1.3 has about 360 kills of worth 1, so its factor is about 1. Battle 2 has about 415 kills
   with Rangers among them (worth about 450), so its factor is about 2.
5. **The named foe's wave keeps its approved rule** (BUILD_DESIGN 5.3): the horde around a Captain or a Lord drops
   nothing, and he drops that wave's whole share when he falls. Otherwise "keep him alive and farm" is the best play.
6. **Pick-up, not instant.** A kill leaves an **XP shard** on the ground. Shards within **3.5 m** of the hero fly to
   him. When the battle is won, every shard left on the field flies to him, so a win never loses XP.
   - Three sizes by what they hold: small (under 4), medium (4 to 29), large (30 and more).
   - At most 150 shards lie on the field; past that, new XP is added to the nearest shard (the Vampire Survivors rule).
   - Look: a pale gold ember with a short trail, never red (red is Lords and Blood) and never purple. Candidates on
     disk: `Assets/Gravemarch/FX/Sigil/FX_Sigil_spark.prefab` recoloured (our own, may be recoloured), or the gem
     meshes `Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/Currency/SM_Prop_Gem_01.prefab` to `_03` on their
     shipped materials if a colour fits. A contact sheet decides; I have not seen them.
   - The existing "pickup" sound moves from the kill to the pick-up.

**Options I weighed**

| | A. Kill targets stay, XP per kill (my pick) | B. Timed waves, as Brotato and Vampire Survivors | C. Instant XP on the kill |
|---|---|---|---|
| What it means | A wave still ends at its kill count. What changes your level is what you choose to fight (elite battles, Storm, replays), what you pick up, and how far you get. | A wave lasts a set time and foes keep coming, so killing faster means more kills and more XP. | As A, with no shards. |
| Plus | Battles stay as fast as you can kill: strength is rewarded with time. One retune. | The purest form of "XP from kills": a strong build levels faster inside the battle. | Cheapest (2 rounds). |
| Minus | Inside one battle, two players who both clear it earn about the same. | Every battle becomes a fixed length however strong you are, the snowball is steep, and all nine wave tables are rebuilt (3 or more extra rounds). | Nothing asks you to move; the Ossuary rune's approved sentence still has nothing to hang on. |

> Note (inference): with A, a level is no longer handed out per wave, but two players who clear the same battles
> once still end close together. If you want killing speed itself to change levels, that is B. Question 15.

**What is no longer fixed, with A** (estimates, to be measured by X1 and X2):

| Play | Level at the Keep |
|---|---|
| Clears everything once, no elite battles, Night | about 33 (today's pace) |
| Takes both elite battles (a Captain and two guard courts each) | about 34 to 35 |
| Storm (20% more foes, four elite battles, earlier big foes) | about 37 to 39 |
| Leaves shards lying (fights at range, never walks in) | lower, by what is left |
| Fights lands again (1.5) | higher, as far as the player has patience for |

- **Minute 1:** kills leave embers; you walk through them and the bar moves. The first level comes after about 40
  kills. **Battle 3:** the Lord's fall drops one large ember, and the level-up lands with his Sigil.
  **End of the march:** your level says how you marched, not which battle you are on. **Across marches:** nothing
  carries; but a Storm march ends several levels higher than a Night one, one more reason to go there.
- **The Ossuary rune.** Its approved sentence was "Each XP shard you pick up throws a bone shard at the nearest foe",
  parked because there were no shards (`march_design.md` 2.3). Now there are. Question 14 in section 8.

**Checks**

| # | Check | How | Pass |
|---|---|---|---|
| X1 | Par pace holds | Active bot, 20 Night marches, no elite battles, no replays | Level at the start of battles 3, 6 and 9 within 1 of 9, 20 and 30. |
| X2 | Levels differ | Same bot: with both elite battles; in Storm | Higher than X1 at the Keep by at least 1 level, and by at least 3 in Storm. |
| X3 | Shards are collected in normal play | Shard log, active bot | 95% or more of dropped XP picked up before the battle ends; median time from drop to pick-up under 3 s. |
| X4 | No clutter, no cost | Player build, fullest wave of battle 7 | Never more than 150 shards; average 60 fps or more with them. |
| X5 | Readable | Still of battle 1, wave 4 | Shards do not hide enemy tells or the hero; you can tell a shard from a skill's sparks at a glance (your eye). |
| X6 | No farming a named foe | Bot circles a Captain for 120 s without hitting him | XP gained in that time: 0. |

### 1.1b Why difficulty, replay and points are still decided together

- **Enemy strength comes from the battle number**, not from your level (`MarchWaves.Steps`).
- **Life is refilled at every battle** ([code]: "Battle entry uses the hero's current maximum life"), so an extra
  battle costs minutes, not wounds.
- With XP from kills, a fought-again land gives XP at **its own** factor against a level cost that has moved on.
  That is the price of replay, and it is why 1.5 needs no cap.
- **The idle checks do not move.** An untouched Knight kills at arm's length, so he picks up his shards where he
  stands and levels like anyone while he lives. He must lose battle 1 because of the blows he takes (1.3, D1 and
  D2), not because XP is withheld from him.

Order of work: XP first, then Domain points, then the difficulty passes measured against both, then replay.

### 1.2 What the genre does (checked 2026-12-09, sources in section 9)

| Game | Can you re-fight a cleared stage inside a run? | Where extra power comes from | How "harder" is made |
|---|---|---|---|
| Brotato | No. 20 waves, forward only. | Nothing permanent to your stats; only unlocks. | Danger 0 to 5, picked by the player: Danger 1 new enemies, Danger 2 elites and hordes, Danger 3 +12% damage and health, Danger 4 +26% and more elite waves, Danger 5 +40% and two bosses. |
| Hades | No. A cleared chamber is closed. | Between runs (the Mirror). In a run: boons, with the best ones (Duo, Legendary) needing earlier boons first. | Pact of Punishment, chosen by the player: +20% enemy damage per rank, +20% more foes per rank, +15% health per rank, foes move and attack 20% faster per rank, bosses get new techniques. |
| Vampire Survivors | No. You replay the whole stage. | Gold buys permanent PowerUps between runs. | Hyper mode (player and enemies much faster, +50% gold or more by stage), Inverse mode (enemies start with +200% health, +200% gold), and the Curse stat (enemy speed, health, number). |
| Halls of Torment | No. You replay the whole hall. | Gold buys permanent Blessings (6 at first, 16 later). | Agony, unlocked by beating the hall's Lord and switched on at stage select: more enemies, more enemy health, more XP; champions and uncommon items appear only there. |
| Soulstone Survivors | No. | Between runs. | Curses in tiers, each tier unlocked by clearing the map on the tier below; more challenge, more rewards (per-curse numbers not confirmed). |
| Death Must Die | No. | Gear you keep between runs. | A difficulty picker (the Star Crux); the top setting is reported as no healing, stronger elites and bosses, better loot (not confirmed from a primary source). |

Two things to take from this:

- **None of the six lets you farm a finished stage inside a run.** When they want to give the player a lever, it is
  an optional harder fight for a better reward, or something that carries between runs.
- **"Harder" is never only bigger numbers.** Every one of them adds speed, enemy count, new enemy types or new boss
  behaviour, and pays it back with a reward that the easier mode does not have. This matters again for Storm.

> Note (inference): your instinct ("if it is harder, players will want to level up more") is right about the need.
> Players do need one lever besides "play better". These six price that lever instead of forbidding it.
>
> Revision 2: you decided replay is in, without a cap. 1.5 prices it the way role-playing games do: old ground is
> worth little against a rising level cost, and a land thins each time you return.

### 1.3 Difficulty

**What is wrong.** A hero who is never touched by the player wins battle 1 in 71 s with life never under 81%, and
battle 2 in 71 s **[measured]**. The four waves were written for 25 + 35 + 45 + 60 = 165 s, and the design target for a
battle was about 4 minutes ([owner], decisions 114 and 115). So the early horde dies about three times faster than
planned and barely hurts. A Risen Soldier's blow in battle 1 is 15 × 0.26 = 3.9 points **[code]**. Then battle 6 jumps to
4.55× health straight from 1.72× (a 2.6× step) and the active bot dies at battle 8. Easy for five battles, then a wall.

**Options**

| | A. Numbers only | B. Pressure, not sponge (my pick) | C. XP from kill speed (revision 2: decided separately, see 1.1) |
|---|---|---|---|
| What changes | Raise the health and damage rows of battles 1 to 5. | Early blows hurt, more foes are alive at once and the kill targets grow, foes that reach an idle hero arrive sooner. Health rises only a little. The 5-to-6 step is smoothed. | Levels come from kills, as in Vampire Survivors, so slow killing means a weak hero. |
| How it plays | Each foe takes more swings. Slower, heavier. | Foes still fall fast, but there are more of them and standing in them costs life. You move, you pick targets, you use the roll. | Snowball: good players get far ahead, weak ones fall behind. |
| Cost | 1 round | 2 rounds (two measure-and-change passes) | 4+ rounds; rewrites the XP budget every battle is tuned on |
| Risk | "Fast-paced" is lost; skills feel weak. | Ranged foes have killed the battle-2 hero before ([code] note in `Enemy.cs`: arrows were cut to 0.6×), so arrows stay as they are and are watched. | High as a difficulty fix on its own. XP from kills is now built for its own sake (1.1), with kill counts kept, and B is measured on top of it. |

**B in detail (P).** Levers in this order, one at a time, re-measured after each (same method as `march_design.md`
section 7; no per-field rule, no grace timer, no hidden help):

1. **Blows.** Battle 1: a Risen Soldier's hit takes 5 to 6% of the Knight's starting life (Codex reads the starting
   life and sets the row; today the multiplier is 0.26). Battles 2 to 5 rise evenly from there to today's battle-5
   value. Battles 6 to 9 keep their damage.
2. **Kill targets** of battles 1 and 2 up by about half (today 239 and 276 kills). More kills would mean more XP
   now (1.1), so the battle's XP factor is recomputed after every pass to hold the par table.
3. **Foes alive nearby** (the density pairs) up about a quarter on battles 1 to 3, inside the Halls of Torment band
   already written in `march_design.md` section 7.
4. **Health**, last and least. Start values for the rows:

| Battle | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|---|---|---|---|---|---|---|---|---|---|
| Health today **[code]** | 0.60 | 0.78 | 0.96 | 1.16 | 1.72 | 4.55 | 6.50 | 8.00 | 9.40 |
| Health (P) | 0.80 | 1.05 | 1.35 | 1.75 | 2.40 | 4.20 | 6.00 | 7.60 | 9.40 |
| Step from the battle before, today | | 1.30 | 1.23 | 1.21 | 1.48 | **2.65** | 1.43 | 1.23 | 1.18 |
| Step (P) | | 1.31 | 1.29 | 1.30 | 1.37 | 1.75 | 1.43 | 1.27 | 1.24 |

5. Nothing is taken from the player: automatic attacks and auto-aim stay. Idle must lose because of where the hero
   stands, not because the sword stops.

Why this is the genre's way: Brotato gives the player 10 maximum life at the start (wiki), so the first enemies
already matter; its first waves add count and new chasers, not health (`docs/research/brotato_pacing.md`). Hades'
difficulty knobs are damage, count and speed before health.

**Checks**

| # | Check | How | Pass |
|---|---|---|---|
| D1 | Idle hero, battle 1, Night | The same idle bot as today, 10 seeds | Loses in at least 9 of 10. Median death between 60 and 120 s. No death before 45 s (a new player may stand and read the screen). |
| D2 | Idle hero never clears a battle | Idle bot, battles 1 to 3, 10 seeds each | 0 wins on battles 2 and 3; at most 1 in 10 on battle 1. |
| D3 | Active bot, per battle | 10 seeds | Battle 1: 10 of 10, lowest life in the battle between 30 and 70%. Battle 2: 9 of 10. Battle 3 (Lord): about 7 of 10. Battle 4: about 8 of 10 (the three later figures are the targets already in `march_design.md` 7). |
| D4 | Active bot, whole march, Night, no runes | 20 marches | Wins 20 to 35%. With two runes socketed: 35 to 50%. |
| D5 | No wall | Where the active bot's marches end | No single battle ends more than 40% of the lost marches. |
| D6 | Battle length, active bot | Battle clock | Ordinary battle 2.5 to 4 minutes. No wave ended by the safety timer. |
| D7 | Still fast | From the wave log | Median time to kill a Risen Soldier in battle 1 no more than 1.4× today's. Longest gap without a reachable foe 2 s or less (the existing idle-time measure). |
| D8 | Fair | Hit log on the hero, battle 1 | At least 70% of the damage comes from foes on screen when their tell began. |

### 1.4 Domain points

**What is wrong.** Every won battle gives +3 and the ladder steps are 3 / 6 / 9 **[code]**, so one win is one whole
bonus. The first battle is always Bone, so every march starts with Brittle Bones and an extra projectile for free.
A march hands out up to 24 points, about eight of the twelve bonuses. Nothing is earned and nothing is given up.

**Options**

| | A. Slower ladder (my pick) | B. Earned by deeds | C. Chosen bonuses |
|---|---|---|---|
| Rule | Ordinary battle **+1**. Lord **+3** (your 7 Dec decision stays). Elite battle: the rune, no point (Night). Ladder stays 3 / 6 / 9. Points still reset every march. | A win gives +1; two more for conditions in the battle (never under half life, the leader killed early…). | At 3 / 6 / 9 you pick one of two bonuses. |
| How it plays | Lords are the big steps, ordinary land is one step. Which land you march through decides which one or two ladders you climb. | A checklist to play to. | More build choice. |
| Cost | 1 round (numbers, words on the map and reward screen, a reach test) | 2 to 3 rounds | 6+ rounds: 12 new bonuses with effects |
| Risk | Fewer points also means lower Domain stats, so the hero is weaker. Wanted here; measured with 1.3. | It is a puzzle bolted on; you rejected those. | Breaks the freeze rule. After launch at the earliest. |

**A in numbers.** A Night march without elite battles gives 5 ordinary + 3 Lords = 5 + 9 = **14** points (today 24).
With both elite battles taken: 12 and two runes. A typical march:

| After battle | 1 | 2 | 3 (Lord) | 4 | 5 | 6 (Lord) | 7 | 8 (Lord) |
|---|---|---|---|---|---|---|---|---|
| Example | Bone 1 | Frost 1 | Frost 4 → **Deep Chill** | Frost 5 | Hex 1 | Hex 4 → **Marked Flesh** | Frost 6 → **Shatter** | Blood 3 → **Red Thirst** |

- **Minute 1:** you own nothing. The first win shows "+1 Bone" and "2 more Bone points" to Brittle Bones.
- **Battle 3:** the first bonus lands with the first Lord's fall, together with his Sigil. That is one loud moment
  instead of a quiet line after battle 1.
- **End of the march:** about four bonuses, usually one Domain at 6. The third bonus of a Domain (9 points: Long
  Winter, Last Rite, Bloodburst, Charnel Crown) needs both of that Domain's Lords or nearly every ordinary battle,
  so most marches do not see one.
- **Across marches:** "I have never seen Charnel Crown" becomes a reason to march through Bone on purpose. In Storm
  (section 3) there are a few more points, which is where the third bonuses live. Fighting a land again (1.5) gives
  no points.
- The map plate reads `Spoils  +1 Frost` (Lord: `+3 Frost · his Sigil`), and the detail card adds
  "2 more Frost points to Deep Chill." Never "pays".
- Per-point stats (`Stats.cs`: 4% area, 3% critical chance and so on per point) stay as they are for the first pass.
  If the Domain stats feel thin after the difficulty pass, raise the per-point values; do not add points back.

**Checks**

| # | Check | How | Pass |
|---|---|---|---|
| P1 | Time to first bonus | 200 bot marches, any route | Never after battle 1. Median at battle 3. In 9 of 10 marches by battle 5. |
| P2 | Bonuses per won march | Same | Median 4, never more than 6. |
| P3 | The third bonus is rare but real | 1,000 dealt maps, best possible route per Domain, no battle fought | At least one Domain can reach 9 in 30 to 60% of deals. If it is under 30%, lower the third step to 8 before touching anything else. |
| P4 | Words | Map plate, reward screen, DOMAINS page at 1920 × 1080 and 1280 × 720 | No "+3" left on an ordinary battle; "N more … points" always right; nothing overflows. |

### 1.5 Replay: fight any won land again, no cap (REMOVED 2026-12-10)

> **Removed by the owner on 2026-12-10.** It was built on 9 Dec, then taken out: none of the six genre games in 1.2 lets you re-fight a cleared stage inside a run, so the march stays forward-only. The owner had meant "no cap" for the second fields, and the revision changed it to same-land replay without asking. What follows is kept as a record only; do not build it.


**What is wrong.** A lost or finished march deals a new map and you can only move forward **[code]**. Once 1.3 makes
the game hard, a player stuck on a Lord has no way to get stronger inside the march except the elite battle.
(The two-per-march "second fields" of the first draft are dropped: you called the cap useless.)

**The rule (P).**

| | |
|---|---|
| Which lands | Every land you have won in this march, on any row behind you, as often as you like. On the map it stays lit, with the tag **FIGHT AGAIN**. |
| Who is there | The same arena, the same faction, the same enemy types it had, at **its own battle's strength and XP factor**. Not scaled to you. |
| How many | **A thinned garrison.** The first time you return, 6 in 10 of the kill targets and of the foes alive at once; then 3.5 in 10; from the third return on, 2 in 10. It never reaches zero. |
| Named foes | The Captain or Lord is dead and stays dead. An elite land returns as an ordinary battle. A Lord's land returns with its two horde waves only. |
| What you win | **XP, and the cards your levels bring.** No Domain points, no rune, no Sigil, no Lord win, no look progress: those are for taking land, and you took it once. |
| What you risk | The same as any battle: if the hero dies, the march is over. |
| Not replayable | The Pale Keep (winning it ends the march). |

**What stops it being always the right thing to do. Three things, none of them a cap:**

1. **The level curve.** A land's XP is fixed by its battle; the cost of your next level is not. Battle 1 holds
   370 XP. At level 13 a level costs 850, so all of battle 1 again would be under half a level, and its thinned
   garrison makes that a quarter.
2. **The thinning.** Even the land you won a minute ago shrinks:

| Return to the land you just won | Share of its XP | Levels it brings (example: battle 5, 3,400 XP, hero at level 20) | Minutes |
|---|---|---|---|
| First | 60% | about 2 | about 2 |
| Second | 35% | about 1 | about 1 |
| Third and every later one | 20% | about 0.6, then less as costs rise | under 1 |

   The first return is clearly worth it when you are short. The fourth clearly is not.
3. **Time.** A player who returns once or twice to every land adds roughly 20 to 30 minutes to a 30-minute march.

**Is farming then "correct"? For safety, yes, and that is fine.** It is the lever you asked for: a player who wants
an easier Lord buys it with minutes, as in any RPG, and the return falls off by itself. What it must not do is make
skill irrelevant or let you leave the game running. Checks R2 to R7 hold that line; if one fails, the lever to pull
is the thinning (60 / 35 / 20), not a cap. A player who never returns anywhere must still be able to win (R5), so
replay is never required.

**Why own strength and not "scaled to you".** I weighed sending the next battle's foes to a won land (the first
draft's idea). Then every return would hold full XP for ever and farming would never tail off: that needs a cap,
which you rejected. Own strength with a thinning garrison limits itself.

- **Minute 1:** nothing new. After battle 1 the Bone land stays lit: "FIGHT AGAIN".
- **Battle 3:** the Lord beat you last march. This time you go back to the battle-2 land once, gain about two levels
  and two cards in two minutes, and meet him at level 11 instead of 9.
- **End of the march:** the result panel shows "Lands fought again: 5". A careful player arrives at the Keep near
  level 40, a bold one at 33 and twenty minutes sooner.
- **Across marches:** nothing carries from it. It is a lever inside the march only.

**Words on the map.** Tag `FIGHT AGAIN`. Rows: `Held by` Stragglers of the Pale Court · `Battle` 4 waves ·
`Garrison` 6 in 10 remain (then "About a third remain", then "A few remain") · `Spoils` XP only. Never "pays".

**Save rules.**

- Each land in the deal stores how many times it has been fought again (one new number on `MarchRun.Territory`).
- The march checkpoint stores which land a running replay is on; quitting in the middle resumes that battle, as an
  ordinary battle does today. Winning it does not move the march forward. Losing it ends the march.
- The enemy ladder (`MarchRoster`) is not changed by a replay: a land shows the types it had when you won it.
- Save version goes up by one. Older saves are set aside by the existing `ArchiveOldSaves`; no migration.

**What carries between marches: unchanged.** Runes and their sockets, looks, Lord wins, the Storm. Not levels, not
Domain points, and no permanent stat upgrades (decided). The chase stays: 8 runes, looks at 1 / 5 / 12 Lord wins,
the Storm and its marks (section 3), and the four third-step bonuses most marches never reach.

**Checks**

| # | Check | How | Pass |
|---|---|---|---|
| R1 | The first return is worth it | Bot wins a battle, returns once; 10 seeds each on battles 2, 4, 5, 7 | 1.5 to 2.5 levels gained, in 1.5 to 2.5 minutes. |
| R2 | It tails off | Bot returns five times to the land it just won | The third return gives under 1 level; the fifth under 0.5. |
| R3 | Old land is scraps | Bot at level 20 returns to battle 1 | Under 0.3 level. |
| R4 | No leaving it running | The idle bot (no input) at level 13, returning to battle 1 for 30 minutes | Under 2 levels in the half hour. |
| R5 | Never required | Active bot that never returns, 20 Night marches | Still wins 20 to 35% (D4). |
| R6 | A lever, not a skip | Active bot that returns once to every land, 20 Night marches | Wins more than R5's bot, but no more than 65%. Its march is no more than 25 minutes longer. |
| R7 | Storm still bites | The R6 bot in Storm | Wins no more than 40%. |
| R8 | Nothing else is farmed | Log after 10 returns, including a Lord's land and an elite land | Domain points, runes, Sigil, Lord wins and look progress unchanged. |
| R9 | Save | Quit during a replay; quit on the map after two returns; reload each | The battle resumes; the counts and the garrison words are right. |

---

## 2. Enemy variety: battle 1 looks like every type at once

**What is wrong.** Battle 1 spawns one enemy, the Risen Soldier, plus five Grave Runners in wave 3 **[measured]**. But
the Risen Soldier draws its body from a pool: plain bone skeletons and dressed ones (green armour and hat, purple
horned armour, dark winged armour), with random weapons **[measured]**. `VariantRoster.pools["SkeletonSpecies_01"]`
lists ten body keys for Bone fields and none of them has a first-battle number **[code]**. One of the dressed bodies,
`FantasySkeletons_03`, is also the Grave Ranger's body (`GMCoreBuild.cs`). So the player sees "an archer, a horned
elite, a winged knight" in the first minute, and when the real Ranger arrives in battle 2 it is nobody new.
A second, smaller fault: on a Cinder Host field first met at battle 4, Runners, Hurlers, Legionaries and Gargoyles
all unlock at once (`MarchRoster.Host`), one per wave.

**Options**

| | A. Sort the bodies (my pick) | B. A + one new type per battle (my pick, same round) | C. B + a favourite per field |
|---|---|---|---|
| What changes | The Risen Soldier in battles 1 and 2 uses only the plain skeleton bodies and two weapon families. Every dressed body belongs to exactly one type. Uses the `from` number the table already has. | Before battle 5, a battle introduces at most one new enemy type; later at most two. The Host's ladder is spread over battles 4 to 6. | Each field doubles the share of one type (a marsh full of Wraiths, a gate full of Guards). |
| How it plays | Battle 1 is clearly "the levy": one silhouette, one runner. A dressed skeleton now always means something. | Each battle has a "new this battle" moment that the player can learn from. | Fields differ in play a little, on top of look. |
| Cost | Half a round | Together with A: 1 round | +1 round |
| Risk | Battle 1 could look plain. The fix for that is count and motion (section 1.3), not costumes. | Spreading the Host ladder makes battle 4 on Host land slightly easier; measured in D3. | You removed field rules on 6 Dec; this is a weight, not a rule, but it is close. Park it unless you want it. |

**The cast per battle (P), Pale Court.** The unlock numbers stay as they are **[code]**; only bodies and the cap move.

| Battle | New this battle | On the field |
|---|---|---|
| 1 | Risen Soldier (plain bone bodies only); Grave Runner in wave 3 | 2 names, at most 4 body looks |
| 2 | Grave Ranger (the green hat body is his alone) | 3 names |
| 3 (Lord) | Grave Guard, as the Lord's court | 4 names and the Lord |
| 4 | Grave Wraith | 5 |
| 5 | Grave Behemoth | 6 |
| 6 (Lord) | Bone Captain, as the court | 7 and the Lord |
| 7 | Necromancer; Tomb-bearer in wave 4 | 9 |
| 8 (Lord), 9 (Keep) | The Warden; the banner-bearer and Champion | all |

The purple horned and dark winged bodies leave the Risen Soldier pool on every field. Where they go (Guard variant,
late-march soldier from battle 6, or unused) is picked from a contact sheet, since I cannot see them. Shipped
materials stay; a body whose colour breaks the purple rule is dropped, not recoloured.

- **Minute 1:** one kind of foe, many of them. **Battle 3:** you can name four kinds and know what each does.
  **End of march:** you have met them all, one at a time. **Across marches:** Host land and Pale land teach two
  different ladders, so a different route is a different set of first meetings.

**Checks**

| # | Check | How | Pass |
|---|---|---|---|
| V1 | Battle 1 cast | Log every spawn's type name and body prefab, 5 seeds | 2 type names. At most 4 body prefabs. None of them is a body any other type uses. |
| V2 | One body, one type | Compare body prefabs across all types in the roster table | 0 shared prefabs between two types (the named Captains keep their own rule from `march_design.md` 1.4). |
| V3 | Debut cap | Log first sightings per battle, 20 marches over mixed routes | At most 1 new type per battle before battle 5, at most 2 after. Every type met by the Keep. |
| V4 | Your eye | Five stills of battle 1 from the player build | Asked "how many kinds of enemy?", the answer is two. |

---

## 3. Storm: what differs today, and what to add

### 3.1 The differences today

| | Night | Storm |
|---|---|---|
| Enemy health / damage | ×1 | ×1.6 / ×1.3 |
| Elite battles on the map | 2 | 4 (battles 2, 4, 5 and 7) |
| Last wave of an ordinary battle | the usual | opens with a captain and his guard |
| Lord's court | the usual | one more captain |
| Look | night sky | rain, storm sky, far lightning, a cold edge on enemy weapons |
| Loot tier | 1 | 2 (does nothing: items are switched off) |
| Wave tables, which enemies appear and when, speed | | **the same** |
| Spoils, Domain points, runes, cards, looks | | **the same** |

**What is wrong.** Every difference is a bigger number or a coat of paint. Nothing new happens to you, and you win
nothing you could not win at Night. Fatter foes (×1.6 health) make it slower, which is the opposite of what a storm
should feel like. You are right: it is the same thing with rain.

### 3.2 Options

All within owned art and existing systems.

| | A. Storm pace | B. Storm ladder | C. Storm spoils | D. The storm strikes |
|---|---|---|---|---|
| What changes | Health ×1.6 → **×1.25**. Foes move **15% faster** and attack **15% sooner**. **20% more** foes alive at once and 20% higher kill targets. Damage stays ×1.3. | The enemy ladder arrives **two battles early**: Rangers in battle 1, Guards and Wraiths in battle 2, Behemoths in battle 3, Captains and Necromancers from battle 5. | Elite battles also give **+1 Domain point** with the rune (**+2** once you own that rune). The first Storm win over each of the 8 Lords is recorded as a **Storm mark** on his banner on the DOMAINS page. | Lightning hits the fight floor: a marked spot, a 1.2 s warning, then a strike that hurts foes and the hero alike. |
| How it plays | Quicker, denser, more dangerous to stand in, and foes still fall fast. | Battle 1 of a Storm march is already a different fight from battle 1 at Night. | Storm is where the third-step bonuses and the full 8-mark banner are won. | A new thing to do: pull the horde under the strike. |
| Genre | Hades: foes move and attack 20% faster per rank; +20% foes per rank. Vampire Survivors' Hyper mode speeds everything up and raises gold. | Brotato Danger 1 is "new enemies appear", Danger 2 "elites and hordes appear", before any stat rise. | Halls of Torment's Agony has things only it gives (champions, uncommon items); Hades' heat gives its own bounties. | Hades' Extreme Measures gives bosses new techniques. |
| Cost | 1 round | 1 round | 1 round | 2 to 3 rounds and an audition |
| Risk | Faster foes with 20% more of them may cost frames: measure with rain on. | With the Night variety fix (section 2), Storm is where "many types early" is right; it must still follow one body, one type. | Small. | High: the warning cannot be an arrow or a plain ring, and `march_design.md` 5.2 says lightning stays off the floor so the fight stays readable. |

### 3.3 What is built: A + B + C + D (your decision)

- **Minute 1:** rain, and the first wave already has archers standing off behind quicker soldiers. Ten seconds in,
  the ground crackles near you and a bolt takes six of them. You move at once, and you learn the storm can be used.
- **Battle 3:** the Lord comes with his extra captain, and you have already fought Guards, Wraiths and a Behemoth,
  which at Night you would not see until battles 4 and 5. Strikes now fall in the middle of his court: stand your
  ground and take it, or lead him into the next one.
- **End of the march:** with four elite battles giving a point each on top of their runes, a committed route can
  finish a Domain's ladder. More foes also means more XP (1.1), so a Storm hero reaches the Keep several levels up.
- **Across marches:** eight Storm marks to collect, one per Lord. The deal gives three Lords a march, so the banner
  takes several Storm marches and asks for different routes.

Not proposed: a new look for all eight marks (needs your pick from the owned parts; it can follow after launch),
and player-chosen vows like Hades' Pact (a new system; "Noticed, to sort").

### 3.4 Checks

| # | Check | How | Pass |
|---|---|---|---|
| S1 | It plays differently with the weather off | Two 20 s clips of battle 1, same seed, Night and Storm, rain and sky disabled by a test switch | You can tell which is Storm. |
| S2 | Different foes | Spawn log, battle 1 | Night: 2 type names. Storm: 3 or more. |
| S3 | Faster, not fatter | Wave log, battle 1, active bot | Average foe speed +15%. Kills per minute +20% or more. Median time to kill a Risen Soldier no more than 1.3× Night's (today's rule makes it 1.6×). |
| S4 | Harder | Active bot, 20 marches; idle bot, 10 seeds | Active: 10 to 20% of Storm marches won (Night 20 to 35%). Idle: dead before the end of wave 2 of battle 1. |
| S5 | Its own spoils | 200 bot marches | Marches that end with a third-step bonus: Storm at least twice Night's share. |
| S6 | Frames | Player build, rain on, the fullest wave of battle 7 | Average 60 fps or more; slowest 1% of frames 50 fps or more. |

### 3.5 Lightning strikes the battlefield (option D, spec)

This overrides one line of `march_design.md` 5.2 ("never over the fight floor"). The far lightning behind the arena
stays as it is; this is a second, nearer kind.

**Rule (P)**

| | |
|---|---|
| Where it happens | Storm only. Every battle except the Pale Keep's roofed hall. Never at Night. |
| How often | The first strike no sooner than 10 s into a battle. Then one every 9 to 14 s in battles 1 to 4, every 6 to 10 s in battles 5 to 8. One mark at a time; two at once only while a Captain or Lord is on the field. Never during the card picker. |
| Where it lands | Always inside the camera's view. Half of the strikes on the thickest knot of foes within 12 m of the hero; half on the spot where the hero stands when the warning starts. The spot does not move once marked. |
| Warning | **1.2 s**, the same every time. |
| Size | 3 m radius. The warning patch on the ground is exactly as wide as the hit. |
| To foes | Damage equal to 1.5 times a Risen Soldier's health in that battle: soldiers, runners and rangers in the patch die, Guards and Wraiths are badly hurt, a Behemoth is dented. Captains, Champions and Lords lose 5% of their health and are staggered for 0.6 s if their poise allows. |
| To the hero | 18% of maximum life. It is an ordinary hit: a roll goes through it, wards soak it, the Marrow Crown answers it. The hero cannot be struck twice within 4 s. |
| XP | Foes killed by lightning drop their shards like any other kill. Leading the horde under a strike is meant to be good play. |

**What you see and hear, in order.** No arrow, no chevron, no ring, no solid-colour disc.

| Beat | Time | Look | Candidate on disk |
|---|---|---|---|
| The ground wakes | 0 to 1.2 s | Thin blue-white arcs crawl over the wet ground in a rough, uneven patch that fills out to the full 3 m and brightens. The patch has a broken edge, not a drawn line. | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Electricity.prefab` laid flat and scattered, with arcs from the tileable `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Textures/Trails/TrailElectric.png` set |
| The sky answers | 0.7 to 1.2 s | A faint, thin leader flickers from the cloud down to the patch twice. | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Lightning_01.prefab` at low strength |
| The strike | 1.2 s | One thick forked bolt, sky to ground, for about 0.15 s. The key light jumps ×1.6 for 0.12 s (the flash rule of `march_design.md` 5.2). A short camera kick, half the Sigil's. | A: `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Lightning Strike.prefab` · B: `Assets/Synty/PolygonParticleFX/Prefabs/FX_LightningStrike_01.prefab` · C: `Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/Prefabs/Spells/Human_Spell_LightningStrike.prefab` |
| What it leaves | 1.2 to 3.5 s | Sparks skitter outward and die; steam rises off the wet ground for two seconds. | Sparks: `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_spark.prefab` in the storm's blue-white · steam: `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Thick Smoke.prefab`, small and pale |
| Sound | | A rising crackle through the warning, then the crack and a rumble. | `Assets/Gravemarch/Audio/Ending/Weather/thunder_lightning_strike_rumble_03.wav`, `_04`, `_05` (three takes on disk) for the strike; the crackle from the Gamemaster library or the pack bought in section 5 |

- Colour: the storm's cold blue-white (about `#BFE6FF`, the weapon edge of `march_design.md` 5.3). Never purple.
- Synty, AllIn1 and Kevin Iglesias prefabs keep their shipped shaders and materials; only our own `FX/Sigil` piece
  is recoloured. A bolt whose shipped colour is wrong is dropped, not recoloured.
- It must not look like any skill, Sigil or rune effect. Not used here for that reason:
  `Blue Impact.prefab` (Breaking Ice's candidate) and the frost Sigil's pieces. Codex runs the "one prefab, one
  look" check by asset GUID, including against `FX_Sigil_hit_spark` (if a skill already uses it, take the sparks
  from the AllIn1 `Electricity` prefab instead).
- I have not seen any of these run. **The three bolts and the ground patch are auditioned in the sandbox first**,
  opened straight on a Storm battle with a key that calls a strike, with and without foes on the field. You pick.
  If none of the three bolts passes, that is a stop and a new idea, not a bigger copy of a rejected one.
- A name search of the project found no scorch-mark decal, so the strike leaves steam and sparks and no burn mark.

**Checks**

| # | Check | How | Pass |
|---|---|---|---|
| L1 | Fair | Strike log over 10 Storm battles | Every warning starts on screen and lasts 1.2 s. The hero is never hit twice within 4 s. |
| L2 | Avoidable | Active bot, which rolls or walks out when marked | Hit by 15% or fewer of the strikes aimed at it. Lightning is 15% or less of the damage the hero takes in a battle. |
| L3 | It punishes standing | Idle bot, Storm, battle 1 | Hit by every strike aimed at it; dead before the end of wave 2 (S4). |
| L4 | Useful | Active bot, kill log | 4 or more foes hit per strike on average; 5% or more of a Storm battle's kills come from lightning. |
| L5 | Seen at once | Five stills at 0.6 s into a warning, each with 60 or more foes in frame | You point at the spot at once in every still. |
| L6 | Honest size | Stills from above at 1.1 s, with the hit radius drawn by a debug switch | The lit patch covers 90 to 110% of the radius. |
| L7 | House rules | Asset list of the effect | No arrow, chevron or ring sprite; no untextured mesh; no prefab shared with a skill, Sigil or rune. |
| L8 | Frames | Player build, rain on, two marks at once in the fullest wave of battle 7 | Average 60 fps or more; slowest 1% of frames 50 fps or more. |
| L9 | Not at Night, not in the hall | Logs of a Night march and of the Pale Keep in Storm | 0 strikes. |
| L10 | The owner's keys | The lead launches the sandbox exe and calls strikes with and without foes | Done before you are asked to look. |

Cost: 3 rounds (the strike rule and its log; the effect and the sandbox audition; tuning to the checks).

---

## 4. The runes panel: screen spec

**What is wrong.** Today the only sign of selection is a thin gold ring while the pointer is over a rune, and a
picked-up rune rises 4 px (`GMRunesScreen.UpdateStone`) **[code]**. The sockets do pulse while a rune is held, but
faintly (glow alpha 0.28 to 0.54) and without words. Any rune fits either socket, so the true answer to "can I put
it here" is always yes, and nothing on the screen says so.

**Options**

| | A. Carry and answer (my pick) | B. Click a rune, then three buttons | C. Drag only |
|---|---|---|---|
| Rule | The rune leaves its slot and follows the pointer; both sockets light up with a frame and a caption that says what will happen. | The reward screen's rune page reused: "Hilt socket · Tip socket · Keep it in the pouch". | Hold the mouse button and drag. |
| Plus / minus | Matches the research patterns 1 to 8; works with mouse and pad; keeps the 3D weapon as the place you act on. | Clearest of all, but the weapon becomes decoration and it is one more list to read. | Poor on a pad. |
| Cost | 2 rounds (build, then fixes after your look) | 1 to 2 rounds | 1 round |

### 4.1 Layout

The page keeps its frame, the 3D weapon bay with its two sockets, the pouch and the right-hand panel "THE RUNE".
Every frame, plate, bracket and glow is the existing textured Synty art through `GMMenuStyle` (`Panel`, `Plate`,
`Socket`, `SelectionMark`, the `Frame_Bracket_01` pair, `FX_Glow_01`). No flat fills, no drawn stand-ins.

Three additions to the layout:

1. **A name under every pouch rune** ("Still Winter", 24 px), so a rune is never only a coloured stone.
2. **A caption plate under each socket**, two lines: the socket's name, then what it holds ("HILT SOCKET" /
   "Rune of the Red Pact" or "Empty").
3. **A hand spot** between the two sockets, above the weapon: where a held rune sits when a pad is used.

### 4.2 States

| State | The rune | The pouch | The sockets | Right panel | Sound |
|---|---|---|---|---|---|
| **Idle** | In its slot, with its name. | Normal. | Quiet. Each shows its rune's icon in the Domain colour, and its caption. | "Point at a rune to read it." | none |
| **Hover / focus** (hand empty) | Grows to 112%. The textured bracket frame closes round it (not a thin ring). | Others unchanged. | The weapon previews the glow where the rune would go (the existing preview), and that socket's caption adds a third line: "Would go here." or "Would replace Rune of the Marrow Crown." | Icon, name, its sentence, "Carried by …", "In the pouch." | soft tick |
| **Holding** (picked up) | Mouse: it leaves the slot and follows the pointer at 125%, with a Domain-coloured glow under it. Pad: it jumps to the hand spot. | Its slot shows an empty recess with the bracket still round it, so you see where it came from. The other runes dim to 55%. | **Both** get the bracket frame and a strong pulse in the rune's Domain colour (alpha 0.45 to 0.9). Each caption's third line appears: empty socket "It fits here."; full socket "It fits here. Rune of the Marrow Crown returns to the pouch." | Heading changes to **IN YOUR HAND**; name and sentence. | stone lifted |
| **Over a socket** (holding) | As above. | As above. | That socket grows to 115% and its bracket turns gold; the other keeps its pulse. The weapon shows the glow in that place. | Two blocks: **IN YOUR HAND** (name, sentence) and, if the socket is full, **COMES OUT** (name, sentence). | tick |
| **Place** (empty socket) | Drops into the socket (the existing 0.12 s seat and flash). | The empty recess closes up. | Caption now names the new rune. Brackets and pulse stop. | Back to the rune, "In the hilt socket." | stone set in metal |
| **Replace** (full socket) | As Place. No question is asked: it is free and can be undone. | The old rune flies in an arc to its pouch slot (0.3 s) and the slot flashes (the existing arrival flash). | As Place. | As Place. | set, then a softer return |
| **Take from a socket** | Clicking a full socket with an empty hand picks that rune up; everything behaves as Holding. The pouch frame becomes a third place to put it, with the line "Back to the pouch." | | The other socket: "It fits here." | IN YOUR HAND | stone lifted |
| **Cancel** | Glides back to where it came from (0.15 s). | Normal. | Quiet. | Back to idle. | soft return |
| **Look only** (in a battle, on the result screen) | Nothing lifts. | Normal. | No brackets. | The rune's text, and one line at the foot: "You can change runes on the map." (today's) | none |

There is no "does not fit" state because none exists. If a rule ever blocks a socket, that socket is dimmed **and**
carries the closed-lock icon and a line saying why, never a colour alone.

### 4.3 Mouse and controller

| Action | Mouse | Controller |
|---|---|---|
| Read a rune | Point at it | Move focus to it (stick or D-pad) |
| Pick up | Click it | South button |
| Choose the socket | Move over it | Focus jumps to the first empty socket, else the hilt; left / right moves between the two; down goes to the pouch |
| Place or replace | Click the socket | South button |
| Quick place into the first empty socket | Double-click the rune (exists) | Hold the south button (exists) |
| Take out | Click a full socket, then click the pouch | South on the socket, down to the pouch, south |
| Cancel | Right-click, or click anywhere that is not a socket or the pouch | East button |
| Close the page | As today | As today (east button with an empty hand) |

### 4.4 Words

- No key caps and no hint line. The line "Pick a rune, then pick a socket." is removed; the socket captions do its
  job by saying what will happen.
- Empty pouch and empty sockets: "No runes yet. Lords and elite battles carry them." (today's).
- Socket names: HILT SOCKET · TIP SOCKET; staff: HEAD SOCKET · SHAFT SOCKET.
- The Red Pact with no Sigil still adds "You carry no Sigil yet."
- Minimum text size 24 px at 1920 × 1080; the longest caption ("It fits here. Rune of the Black Draught returns to
  the pouch.") must fit its plate at 1280 × 720 on two lines.

### 4.5 Checks

| # | Check | How | Pass |
|---|---|---|---|
| U1 | The six states exist | Player-build stills: idle, hover, holding, over an empty socket, over a full socket, look only; mouse and pad | All twelve captured and checked by the lead before you see them. |
| U2 | Readable from a still | Three "holding" stills, shown to you without explanation | You can say which rune is in hand, where it can go, and what comes out. |
| U3 | Not colour alone | The same stills in greyscale | The held rune, its empty slot and the lit sockets are still told apart (by place, size, frame and words). |
| U4 | Size | Measured in the stills | Held rune at least 120% and at least 40 px from its slot (or on the pointer). Bracket frame at least 4 px thick at 1080p. |
| U5 | Pad only | Scripted input, no mouse: place, replace, move hilt to tip, take out, cancel | All five end in the right state; logged. |
| U6 | The owner's keys | The lead launches the exe and does the same five by hand | Done before the build is handed over. |
| U7 | Nothing overflows | All eight rune names in every caption, both resolutions | No clipped or shrunken text. |

---

## 5. Sound and music

**What is wrong.** One 144 s drum loop carries every battle (`docs/sound_state_r38.md`), and the swings, hits and
kills come from a general library, not a designed weapon set. You called the result horrendous and asked for a
fast-paced feel. This needs bought audio and your ear; no mix setting will fix it.

Prices below are from `polish_research_2026-12-09.md`, read on 2026-12-09; check each at checkout. Nothing is bought
or downloaded without your yes.

### 5.1 Options

| | A. Music only | B. Music and melee (my pick) | C. B plus magic |
|---|---|---|---|
| Buy | Jacob Lives "Battles" ($24.99 on sale) + Intersonic "Dark Fantasy Music: Boss Battles" ($10.00 on sale) | A + BOOM Library "Medieval Melee", Designed edition (the range for all editions is €119 to €229 excl. VAT; the Designed price was not shown) | B + a spell-impact pack |
| Fixes | Pace and variety of the music. | Also the swings, hits and kills, which you hear three times a second. | Also Sigil and Sorcerer impacts. |
| Risk | The sounds you hear most stay as they are. | BOOM is the one large spend. Its page showed an unexplained "/ year" label on another product: confirm it is a one-off price. | The Sorcerer is step 6; buying now is early. "Massive Spells Impacts" ($15.99) states no licence: ask first. |

### 5.2 What to listen to before paying

1. **Free first: the Sonniss GDC 2026 Game Audio Bundle** (https://gdc.sonniss.com/, royalty-free, no attribution).
   If it holds sword and impact sets that beat ours, the BOOM purchase may shrink or wait. The download is your call.
2. **BOOM's own demo tracks** for Medieval Melee (Designed and Construction Kit) on its page.
3. **The "Battles" sampler video** on its itch page. It states no tempo, so "fast" is for your ear.
   Intersonic's pack has **no preview**; at $10 it is a blind buy and the one I would risk.
4. If BOOM is too much: **"Sword Combat Sounds" by The Sound Guild** ($19.99, 116 sounds, has a demo) is the cheap
   test of whether a designed sword set is enough.

What to listen for: a driving drum pulse from the first second (no slow intro), a clean loop point, a darker tone
than "adventure"; on hits: short, dry bodies with the tail as a separate file, and at least four takes of each.

### 5.3 What gets replaced

| Moment | Today | With the packs (P) |
|---|---|---|
| Title and hero screen | "Epic Fallen Empire" loop (round 38, your review was pending) | Stays unless you dislike it. |
| March map | map ambience | A no-drums version of a "Battles" track (the pack has two), low. |
| Battle, waves 1 and 2 | the one iron-drum loop | A "Battles" loop, **drums-only version** (four tracks have one). Three loops rotate so battles 1 to 2, 4 to 5 and 7 do not share one. |
| Battle, waves 3 and 4 | the same loop | The full version of the same track comes in on the bar. |
| The Captain or Lord takes the field | the same loop | Intersonic adaptive loop with its percussion loop on top (all its loops share key and tempo); a stinger when he falls. |
| The Pale Keep | the same loop | Its own track, not used anywhere else. |
| Win and loss | existing stings | An Intersonic stinger if it fits; else stay. |
| Hero swing (three steps of the chain) | library whoosh | BOOM large-sword whooshes, one set per step, heavier on the third. |
| Hit on a foe | library impact | By what is hit: bone (dry crack), armour (metal), demon flesh (dull, kept quiet for the serious tone). |
| Kill | bone and demon death cues, batched | A short finisher layer on the killing blow; the crowd batching stays. |
| Critical hit | none of its own | One sharper layer on top of the hit. |
| Level-up and card pick | library | Stays for now (not in a melee pack); retimed to the new music's bar. |
| Sigil cast and impact | library | Stays until the magic pack question; ducking rules stay. |
| Enemy swing and hit on the hero | added in round 38 | The Captain and Lord get BOOM heavy weapons; the rank rules stay. |
| Rune lifted, set, returned (section 4) | none | Three short stone-and-metal cues. |

- **Minute 1:** drums from the first second, and every swing has weight. **Battle 3:** the music changes when the
  Lord walks in, so you hear him before you find him. **End of the march:** the Keep has music you have not heard
  yet. **Across marches:** three battle loops and their stems, so march five does not sound like march one.

### 5.4 Checks

| # | Check | How | Pass |
|---|---|---|---|
| A1 | Your ear | A 60 s capture of battle 1, old and new, same seed | You prefer the new one. Nothing else in this table outranks this. |
| A2 | No machine-gun | Sound log | Swing, hit and kill each have 4 or more takes; the same take never plays twice in a row. |
| A3 | Starts at once | Capture | Music audible within 1 s of the battle starting. |
| A4 | States change | Sound log over one march | A different track or layer at: wave 3, the named foe's entry, his fall, the Keep. |
| A5 | Levels | The round-38 meter | Battle music −16 to −14 LUFS integrated; master peak at or under −1.5 dBFS (the limiter exists). |
| A6 | Clean bank | `GMAudioAudit` | Passes; every new clip has its pack, licence and source file written in the clip manifest. |

Cost: 3 rounds after the files are on disk (swings, hits and kills; music states and stems; fixes after you listen).

---

## 6. How the package plays, end to end

| | Today | After this step |
|---|---|---|
| **Minute 1** | One kind of foe in eight costumes falls over; you can put the pad down. | One clear enemy in numbers, drums from the first second, kills leave embers you walk through, and standing still costs you the battle. |
| **Battle 3** | You hold a bonus in every Domain you touched; the Lord is the first real fight. | Your first bonus lands as the Lord falls. You have met four enemy types one by one. If he beat you last time, you can go back to a won land for two more levels first. |
| **End of the march** | About eight bonuses and exactly 32 levels, picked up without noticing. A wall at battle 6. | About four bonuses, each one felt. Your level depends on how you marched. The climb is even to the Keep. |
| **Across marches** | Runes, looks, and a Storm that is Night with rain. | Runes, looks, a Storm that is faster, with its own enemies, spoils and lightning, eight Storm marks, and the third-step bonuses most marches never reach. |

---

## 7. Build order for Codex (revised 2026-12-09)

Five lanes with files that do not overlap. A shared file has one owner. **Lane 3 and lane 1 (a) have started from
the first text; their scope is unchanged.**

| Lane | Owns | Work, in order | Rounds |
|---|---|---|---|
| **1. Battle numbers** | `March/MarchWaves.cs`, `BattlePlaces.cs`, `Enemy.cs`, `VariantRoster.cs`, `Progression.cs`, `AutoPilotIdleMarch.cs`, a new `XpShards.cs` | (a) Variety: body pools and the debut cap (section 2). **Started, unchanged.** (b) XP from kills: worth × battle factor, the named-wave rule, shards, pick-up, the 150 limit (1.1). (c) Difficulty passes (1.3), after lane 2 (a), with the XP factors recomputed at the end of each pass. (d) Storm pace and Storm ladder (3.2 A, B). | 1 + 3 + 2 + 2 = 8 |
| **2. Points and the march** | `March/MarchRun.cs`, `March/MarchSpoils.cs`, `March/MarchDeal.cs`, `March/GMMarchMap*.cs`, `GMRewardScreen*.cs`, `GMMapWords.cs`, the DOMAINS page, the save | (a) Points +1 / +3 and all words, plus the reach test (1.4). (b) Storm spoils and marks (3.2 C). (c) Replay (1.5): the FIGHT AGAIN plate, the thinned garrison, the save, the bot checks. | 1 + 1 + 3 = 5 |
| **3. Runes panel** | `UI/Scripts/GMRunesScreen*.cs` only | The spec of section 4; then fixes after your look. **Started, unchanged.** | 2 |
| **4. Sound** | `GMAudio*.cs`, `GMSoundBank.asset`, the audio folders, the clip manifest | Waits for the files. Swings, hits, kills; music states; fixes after you listen. | 3 |
| **5. Storm strikes** | a new `StormStrikes.cs`, its own effect prefabs and catalogue file, the sandbox entry | The strike rule and log; the effect and the sandbox audition; tuning to L1 to L10 (3.5). | 3 |
| **Merge** | the lead | Merge to main, one player build, the idle and active tests of sections 1 and 3, the lead's own play-through. | 2 |

- **Order that matters.** Lane 1 (b) XP and lane 2 (a) points both land before lane 1 (c), because both change how
  strong the hero is and the difficulty is measured against them. Lane 2 (c) replay comes after lane 1 (b) (it
  uses the XP factor) and is measured after lane 1 (c). Lane 1 (d) and lane 5 meet only at the merge. Lanes 3 and 4
  run beside everything.
- **Total: 23 rounds** (was 17: XP from kills +3, lightning +3; replay stays at 3). Lane 1 is now the long one:
  eight rounds one after another, then the merge, so about ten rounds end to end at the 20 to 60 minutes a round
  takes here, plus your reviews (runes stills, the sound A/B, the shard sheet, the lightning audition, the Storm
  clips, the battle-1 stills).
- **Calls between lanes.**
  - Lane 2's replay asks lane 1 for one thing: "start this land's battle with this share of its garrison" (a
    number from 0.2 to 1 applied to kill targets and foes alive). Lane 1 reads nothing from lane 2.
  - Lane 5 hurts foes and the hero through the existing `Enemy.Hurt` and `Hero.TakeHit`, finds its target with the
    helper the zone skills already use (`Hero.DensestCluster`), and asks the weather for its flash. It edits none
    of those files.
  - The pick-up cue and the three rune cues are keys that lane 4 fills.
  - The Ossuary rune (question 14), if you say yes, is a small change in the rune effects file, done by lane 1
    after (b).
- **Freeze rule.** Points 1, 3, 4, 5 and the runes panel are "broken or confusing: fix now". XP from kills, replay
  and Storm are on the step's own list by your decision. Everything in 8.2 goes to "Noticed, to sort".

---

## 8. Decisions

### 8.1 Only you can make these

**Answered 2026-12-09** (your words are under "Owner decisions" at the end):

| # | Question | Your answer |
|---|---|---|
| 1 | Should a hero who is never touched lose the first battle? | Yes. |
| 2 | Ordinary battles about 3 minutes when played well? | Yes. |
| 3 | Domain points: ordinary battle +1, Lord +3, bonuses at 3 / 6 / 9? | Yes. |
| 4 | Replay | Yes, **without a cap** (1.5). And levels must not be fixed: XP from kills (1.1). |
| 5 | No permanent stat upgrades between marches? | Yes. |
| 6 | Dressed skeleton bodies become their own types? | Yes. |
| 7, 8 | Storm | All four: pace, ladder, spoils **and lightning** (3.5). |
| 9 | Runes panel of section 4, without the hint line? | Yes. |
| 10, 11 | Sound | Sonniss for a listen; the two music packs, and BOOM after its demo; you buy. |
| 12 | Title music stays? | Yes. |

**New, from the revision:**

| # | Question | My answer |
|---|---|---|
| 13 | XP as shards you pick up (3.5 m reach; every shard left comes to you when the battle is won), or instantly on the kill? | Shards. |
| 14 | Now that shards exist, does the Ossuary rune go back to its approved sentence, "Each XP shard you pick up throws a bone shard at the nearest foe."? | Yes. |
| 15 | Waves still end at their kill count (my pick), or timed waves so that killing faster gives more XP inside a battle? Timed waves cost 3 or more extra rounds and make every battle a fixed length. | Keep kill counts. |
| 16 | A fought-again land gives XP and cards only: no Domain points, runes, Sigils or Lord wins? | Yes. |
| 17 | A fought-again land holds 6 in 10 of its foes, then about a third, then a fifth, and never less? | Yes, as start values. |
| 18 | Lightning: 1.2 s warning, 18% of the hero's life, kills ordinary foes within 3 m; and you pick the bolt from the sandbox audition? | Yes. |
| 19 | The XP shard's look: a pale gold ember (my pick) or a small gem? From a contact sheet. | Ember. |

### 8.2 Noticed, to sort (not in this step)

- A seal on the DOMAINS page for each of the twelve bonuses the first time you earn it (a cheap collection).
- A favourite enemy type per field (section 2, option C).
- A fourth look for all eight Storm marks.
- Player-chosen Storm vows in the manner of Hades' Pact.
- A magic-impact pack for Sigils and the Sorcerer (decide in step 6).

---

## 9. Sources (web, all read 2026-12-09)

| What | Source | Note |
|---|---|---|
| Brotato Danger 0 to 5 | https://brotato.wiki.spellsandguns.com/Dangers | Page read in full. An older Chinese wiki and one guide place the stat rises on other levels; I used the English wiki. |
| Brotato starting life (10) | https://brotato.wiki.spellsandguns.com/Max_HP | Search extract. |
| Brotato waves, first enemies, counts | `docs/research/brotato_pacing.md` (our own page, Dec 2026, with its links) | |
| Hades Pact of Punishment, every condition and number | https://www.rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards | Page read in full. A fan guide, not Supergiant. |
| Hades boons: rarity, Duo and Legendary needing earlier boons | https://hades.wiki.fextralife.com/Boons · https://primagames.com/tips/hades-what-are-duo-boons-how-get-duo-boons | Search extracts. |
| Vampire Survivors Hyper, Inverse, Curse | https://vampire-survivors.fandom.com/wiki/Stages · https://vampire-survivors.fandom.com/wiki/Curse · https://gamespot.com/articles/vampire-survivors-1-0-patch-notes-new-stage-and-modes/1100-6508498/ | Search extracts only (the wiki refused a direct read). Hyper's speed figure differs by stage, so I quote none. |
| Halls of Torment Agony | https://primagames.com/gaming/halls-of-torment-what-is-agony-mode · https://steamdb.info/patchnotes/12169502 | Search extracts (Prima refused a direct read). |
| Halls of Torment Blessings (6 growing to 16, bought with gold) | https://pcinvasion.com/?p=373765 · https://primagames.com/gaming/best-blessings-in-halls-of-torment | Search extracts; no price list confirmed. |
| Vampire Survivors gems (sizes, the 400-gem rule) | https://vampire-survivors.fandom.com/wiki/Experience_Gem | Search extract (revision 2). The level-cost formula was **not confirmed**, so none is quoted. |
| Brotato level cost, (level + 3)² | https://brotato.wiki.spellsandguns.com/XP | Search extract (revision 2). That materials are what carries the XP is the owner's statement; the wiki extract did not say. |
| Halls of Torment gem sizes, pick-up range | https://steamcommunity.com/app/2218750/discussions/0/4344355442320677668/ · https://pcinvasion.com/?p=373765 | Search extracts (revision 2). Gem sizes are a player's post; no level formula or range number confirmed. |
| Soulstone Survivors curses | https://progameguides.com/soulstone-survivors/how-to-unlock-curses-in-soulstone-survivors/ | Search extract; per-curse numbers **not confirmed**. |
| Death Must Die difficulty and kept gear | https://gamesfuze.com/guides/death-must-die-most-broken-build-for-maximum-difficulty/ · https://gamesfuze.com/guides/death-must-die-complete-loot-guide/ | Search extracts from fan guides; **not confirmed** from a primary source. |
| Rune-socket patterns, audio packs, prices, licences | `docs/briefs/polish_research_2026-12-09.md` | Its own links, same date. |

Not verified and so not used as evidence: any claim about Slay the Spire's map (the wiki refused a read today), and
exact enemy damage in Brotato.

---

## Owner decisions (2026-12-09)

- 1.1: levels must NOT be fixed. XP comes from kills, like Vampire Survivors (gems), Brotato (materials, level n costs (n+3)^2) and Halls of Torment (orbs). Fable revises 1.1/1.3 for this.
- 1.5: replay without the two-per-march cap ("it's useless"). Fable revises 1.5.
- 3.3: Storm takes A + B + C + D (lightning strikes the battlefield).
- Every other answer in 8.1: as Fable recommended (hero you never touch loses battle 1; ~3-minute battles; points +1/+3 with a 3/6/9 ladder; no permanent stat upgrades; dressed bodies become their own types; new runes panel without the hint line; Sonniss free bundle for a listen; two music packs and BOOM after the demo, which the owner buys; the title music stays).
- 2026-12-10: replay removed entirely ("you said that the other games don't have a replay, if that's true, remove it for us too"). Checked against 1.2: true for all six.
- 2026-12-10: XP shards keep dropping from every foe during Captain and Lord waves (Fable reversed its own rule 1.1 point 5; the named foe keeps NamedWorth; named-wave XP factors lowered so par 9/20/30 holds). Hidden enrage on Captains and Lords, owner's idea, Fable's numbers, owner chose 90 s and Captains too: 90 s after the named foe appears, then every 20 s (max 6 steps), damage x1.30, move x1.15, attack time x0.85, no stagger; tell = blade fire, body smoke and embers (owned Blood-rune burn + Synty embers), no timer or text. Measured: battle-3 Lord fight 70.6 s (no enrage), battle-6 Lord 144.6 s (3 enrage steps), active bot.
