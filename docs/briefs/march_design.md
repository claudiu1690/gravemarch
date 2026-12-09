# The March (step 4): the design four lanes build from

_Written 2026-12-08 by Fable (creative director). Docs only: no code, asset, scene, plan or save was changed, nothing was run._
_Sources: `docs/MARCH_PLAN.md` (approved 8 Dec), `docs/BUILD_DESIGN.md` (approved 7 Dec) sections 3 to 6, 8, 10,
`docs/plan/plan.json`, `docs/research/brotato_pacing.md`, and the code on disk today._

**How to read this**

- **[owner]** = decided by the owner. **[code]** = read from source today, with the file. Paths are relative to
  `Assets/Gravemarch/` unless they start with `Assets/` or `docs/`.
- **(P)** = my proposal. Every number marked (P) is a start value. Near enough is fine; no extra rules to hit a target.
- I could not look at any effect, icon or mesh (nothing was run). Every pick is a **candidate that exists on disk**
  (all paths checked 8 Dec). The contact sheets (section 10) decide.
- Section 11 lists where the documents and the code disagree. Read it before starting.

**Rules that hold in every lane [owner]**

- Owned art only. Synty and pack pieces keep their shipped shaders and materials. A piece whose shipped colour is wrong
  is dropped, not recoloured. Our own `FX/Sigil`, `FX/Step8` and Hovl effects may be recoloured.
- Serious tone, never grey or washed out. Red only on Lords, elites, captains and bosses (fire on their weapons is
  allowed). No purple, magenta or pink (the curse mark is the one exception). Blood is dark wine. The Knight's Hex is
  soot, brass and bone.
- No ground arrows or chevrons. No solid-colour or untextured rings. No Hewn effects, no untextured Synty smoke.
- Every rune effect looks different from every skill effect and from the other runes (shape and motion, not only tint).
- Weapons the right way round in the hand; full-size hand close-ups before any build reaches the owner.
- In-game text is plain: what you get now. No rank numbers. Never "pays", never "gives" (use Spoils / Win / Carries).
  Never "Fork" (say Path).
- No rule that takes a choice away from the player to patch one of ours.
- Per change: compile and a quick editor test. Player builds only at the merge.

---

## 0. Step 0: one pass before the four copies are made

Lane 2 does this first (compile only, no behaviour change), then the project is copied four times. After step 0 every
lane compiles whatever the others have finished.

1. **Save v8** with the fields of section 8, and `Campaign.InheritKept(previous)` (section 8.3).
2. **The rune type.** `DomainRune` keeps its class name and gets `Id, Domain, Name, Line, Lord, Icon`. `Grade`, `Points`,
   `RuneGrade`, `GradePoints`, `PointCap`, `GrantFromLord`, `GrantFromChest`, `GrantMarchRune` are deleted. Lane 2 fixes
   every file that stops compiling in this pass (today: `March/MarchRun.cs`, `GMHeroSelectScreen.cs`,
   `HeroBody.Sorcerer.cs`, `GMRunesScreen*.cs`, `GMMapWords.cs`, the `AutoPilot*` tools) with the smallest change.
3. **The calls of section 9.2**, as stubs that return today's behaviour: `RuneBook` (new API), `RuneHooks`,
   `MarchSpoils`, `MarchReward`, `GMRewardScreen.Show`, `Battle.Named`, `Campaign.Tier`, `Campaign.StormOpen`,
   `Campaign.WearLook`.
4. **Test switches** (launch arguments, all lanes may read them):

| Argument | Does |
|---|---|
| `-runes "stillwinter,redpact"` | Puts those runes in the pouch and the two sockets at march start. |
| `-elite 2` (or `4`, `5`, `7`, or `all`) | Forces the elite battle onto that line; `-marchroute` (exists) then walks to it. |
| `-lordduel` | Lords keep today's duel (sets `ReviewFlags.LordDuel`). Without it Lords use the new rule. |
| `-enemytier 2` | Storm numbers (exists today, `Gear.EnemyTier`). |
| `-lordwins 4` | Sets the hero's Lord wins, for the look tests. |
| `-coldstart` | The hero enters the battle at level 1 with no cards (the retune probe, section 7). |

---

## 1. Elite and Lord battles (lane 1)

### 1.1 What the code does today [code]

| Fact | Where |
|---|---|
| Wave rows per line: `(density, kills)` pairs plus health, damage and group-interval factors. Lords have **two** rows. | `March/MarchWaves.cs`, `MarchWaves.Steps` |
| `MarchRun.Waves(lord)` is `lord ? 2 : 4`; the map plate prints "2 waves, then a duel". | `March/MarchRun.cs`, `UI/Scripts/GMMarchMap.cs` (`Fight`) |
| A wave ends at its kill count (`CreditMarchWaveKill`, `EndMarchWave`). XP per kill is a share of the wave's budget (`MarchBudget`, `MarchKillXp`); a spawn flagged `noXp` gives none. | `March/MarchWaves.cs` |
| After a Lord battle's last wave: `ClearMarchSurvivors`, then `DuelDirector` (ring, step-in, heal to full, horde despawn, Lord spawned 5 m past the ring centre). | `March/MarchWaves.cs` (`TickMarchBreak`), `Battle.cs` (`DuelDirector`) |
| Lord health in a march: `950 × hero level × TierHp` (780 for the Blood Lord who heals himself). Blows: `(1 + 0.034 × (level − 1)) × TierDmg`. | `Battle.cs` (`DuelDirector`) |
| Court groups that open waves: `MarchRoster.Opening`. Lord lines: line 3 four Grave Guards; later lines a captain and four guards (dead) or a captain and two fiends (demons); line 8 dead: the Warden and two captains. | `March/MarchWaves.cs` |
| Champion kinds exist and are not used by march battles except the Keep's last court: `EnemyKind.Champion` (body `PaleChampion`) and `EnemyKind.CinderTyrant` (body `CinderTyrant`), both `behaviour = "boss"` with a slam. | `Enemy.cs`, `Battle.cs` (`kChampion`) |
| The deal marks two territories `rune = true, points = 0` (one on line 2 or 4, one on 5 or 7) and every Lord `rune = true`. | `March/MarchDeal.cs` (`Deal`) |
| A win grants: Lord → `GrantFromLord` plus a look check; rune territory → a Greater rune, socketed without asking; then `CreditMarchPoints`, which skips every `rune` node, so **Lords give no points**. | `March/MarchRun.cs` (`FinishMarchBattle`, `CreditMarchPoints`) |
| The "horde falls back" effect is `Crumble()` (`horde_recede`, no XP). The Lord's Sigil orb is `LordFalls()`. | `Battle.cs` |

### 1.2 The rule

**The named foe joins the horde on the last wave, and the battle ends when he dies.** One piece of code at two sizes.

| | Elite battle | Lord battle |
|---|---|---|
| Lines | one on 2 or 4, one on 5 or 7 (Storm: one on each of 2, 4, 5, 7) | 3, 6, 8 |
| Waves | 4 | 3 (was 2 and a duel) |
| Waves before the last | The line's normal rows. Waves 2 and 3 each open with a captain and his guard. | The line's two rows, as today. |
| Last wave opens with | **The Captain** of that land and his guard (1.4) | **The Lord** and his court (1.5) |
| Horde in the last wave | Keeps coming at 70% of the previous wave's density. No kill count. | The same. |
| XP in the last wave | Horde and guard give none (`noXp`). The named foe's death gives the wave's whole budget (`marchWaveXp`). | The same. |
| Cards | 4 | 3 |
| End | He dies. The rest fall back (`Crumble`), no XP. The rune rises and flies to the hero. Then `Win()`. | The same, then his Sigil orb as today (`LordFalls`), then `Win()`. |

Why the last wave's XP sits on the named foe **[owner-approved, BUILD_DESIGN 5.3]**: with a fixed budget per wave, a
paying horde would make "keep him alive and farm" the best play.

### 1.3 Wave tables (P)

Rows are `(density, kills)`. Only the **bold** cells are new. Health, damage and group factors of each line stay.

| Line | Kind | Wave 1 | Wave 2 | Wave 3 | Wave 4 |
|---|---|---|---|---|---|
| 2 | Elite | (25, 30) | (33, 50) + captain's guard | (41, 79) + captain's guard | **(29, named)** |
| 4 | Elite | (36, 40) | (44, 66) + guard | (52, 95) + guard | **(36, named)** |
| 5 | Elite | (45, 45) | (54, 71) + guard | (62, 103) + guard | **(43, named)** |
| 7 | Elite | (71, 53) | (79, 83) + guard | (86, 116) + guard | **(60, named)** |
| 3 | Lord | (32, 36) | (49, 60) | **(34, named)** | |
| 6 | Lord | (64, 49) | (81, 77) | **(57, named)** | |
| 8 | Lord | (85, 58) | (95, 90) | **(67, named)** | |

- "named" = the wave has no kill target; it ends when `Battle.Named` dies. Do not store it as `kills = 0`:
  `BeginMarchWave` ends a wave at once when `kills >= killTarget` **[code]**.
- `MarchRun.Waves(lord)` becomes 3. `MarchBudget` divides by the row count, so a Lord battle's XP budget must grow from
  two levels to three (one level per wave, as everywhere else).
- The 70% densities are derived (0.7 × the row before, rounded). Tune by the Lord test, not by eye.
- The "captain's guard" in waves 2 and 3 of an elite battle is the existing Lord-court group: a captain and four
  Grave Guards (the dead), a captain and two Cinder Fiends (demons). It replaces that wave's debut group.
- **These courts do not call `MarchRoster.Meet`.** An elite battle on line 2 must not pull captains and guards into
  ordinary battles earlier than the roster ladder says.
- A captain's slam is already capped at 15% of the hero's life on lines 1 and 2 (`MarchWaves.CapSpecialDamage`); the
  Captain is a captain-and-elite kind, so the cap covers him there.

### 1.4 The Captain of each land (P)

The Captain is the faction's Champion kind (`kChampion`, the `Role.Champion` slot) with a body, name and guard per
Domain. Two names per Domain so a march does not meet the same man twice; the deal takes them in order, as it does Lords.
**At most two elite battles of one Domain in a march** (the line layout always allows it).

| Land | Body (existing prefab) | Weapon on the body today | Names | Guard in the last wave |
|---|---|---|---|---|
| Bone (graveyard levy) | `Assets/Gravemarch/Core/Generated/Prefabs/GM_PaleChampion.prefab` | great axe, crown | Aldric Barrowhand · Edda Charnelwatch | 4 Grave Guards |
| Frost (keep garrison) | `Assets/Gravemarch/Core/Generated/Prefabs/GM_V_P16.prefab` | halberd, torn banner on the back | Halvard of the Rime Gate · Sigrun Hoarhelm | 4 Grave Guards (the field's halberd and shield bodies) |
| Hex (the Coven) | `Assets/Gravemarch/Core/Generated/Prefabs/GM_CinderTyrant.prefab` | its own | Corvin Blackbriar · Maelis Thornwife | 2 Cinder Fiends |
| Blood (the Tithe) | `Assets/Gravemarch/Core/Generated/Prefabs/GM_V_H20.prefab` | the Slayer's blade | Garron Redhand · Ottar the Flenser | 4 Cinder Legionaries |

- Scale: the Champion kind's (1.55 the dead, 1.6 demons). He wears the champion rank ring and weapon trim he already
  has, and his weapon burns (section 6.3). The health bar carries his name (`GameState.BossName`, `Boss01`).
- `GM_V_P16` and `GM_V_H20` are also ordinary captain bodies late in a march (`VariantRoster.pools`, lines 6+ and 7+).
  So the Captain is never one of two look-alikes: **remove `V_P16` from the `BoneCaptain` pool and `V_H20` from the
  `EmberCaptain` pool** (two rows; ordinary captains keep `V_BoneCaptain`, `EmberCaptain`, `V_H19`). If the lead would
  rather keep those rows, the Frost and Blood Captains use `GM_PaleChampion` and `GM_CinderTyrant` too, with their own
  names. Conflict 11.8.
- Weapon the right way round: a hand close-up of each of the four, in the player build, before the merge.

### 1.5 Health, blows and the Lord's court (start values)

| | Health | Blows | Notes |
|---|---|---|---|
| Lord | today's formula **[owner: start value]**: `950 × hero level × TierHp` (780 for the Blood Lord who heals) | today's | The hero is **not** healed to full when he enters. First lever if he outlasts 90 s: 950 → 750. |
| Captain | 40% of that: `380 × hero level × TierHp` (P) | the Lord formula on the Champion kind's own damage (38 against the Lord's 50) | Expect about 3,000 on line 2 (level 8) and about 9,900 on line 7 (level 26). |
| Lord's court (wave 3) | wave row values | wave row values | The same group that opens his wave 2 today. Storm: one more captain. |

Target kill times: Captain 20 to 40 s after he enters (P, 40% of the Lord's window). Lord 45 to 90 s **[owner]**.

### 1.6 Spoils, and the exact words

**What a win grants (replaces both old rune grants and the silent socket):**

| Battle | Points | Rune | Sigil | Lord win |
|---|---|---|---|---|
| Ordinary | +3 of its Domain | no | no | no |
| Elite | none (but +3 if you own both runes of the Domain) | the rune named on the map, into the **pouch** | no | no |
| Lord | **+3 of his Domain (new)** | his own rune, into the pouch, if you do not own it | yes, as today | +1 |
| The Pale Keep | none | no | no | no. First win with this hero sets `StormOpen`. |

- The rune goes into the pouch the moment the battle is won. The reward screen then only moves it (section 3). A game
  closed on the reward screen loses nothing, and no "pending reward" is saved.
- Which rune an elite battle carries is fixed when the map is dealt: a rune of the land's Domain you do not own; never
  the rune of a Lord dealt in the same march when the other one is free; if you own both, +3 points.

**The march map plate** (`GMMarchMap.ChoicePlate`, lane 3 draws it, lane 1 supplies every string through `MarchSpoils`):

| Battle | Tag above the name | Rows |
|---|---|---|
| Ordinary | none | `Held by` Pale Court · `Battle` 4 waves · `Spoils` +3 Bone |
| Ordinary, Storm | none | `Battle` 4 waves. A captain leads the last. |
| Elite | **ELITE BATTLE** (red plate; red is theirs) | `Held by` Cinder Host · `Captain` Corvin Blackbriar · `Battle` 4 waves. Ends when the Captain falls. · `Spoils` Rune of the Black Draught |
| Elite, both runes owned | ELITE BATTLE | `Spoils` +3 Hex |
| Lord | (the Lord trim it has today) | `Lord` Hrimgar the Pale Warden · `Battle` 3 waves. He joins the last. · `Spoils` +3 Frost · his Sigil / Rune of the Still Winter (two rows) |
| Lord, rune owned | | `Spoils` +3 Frost · his Sigil |
| Lord, while `-lordduel` | | `Battle` 2 waves, then a duel |
| The Pale Keep | | `Battle` The last battle · `Spoils` The Storm opens (first win) / The march is won |

The detail card under the plate (`ChoiceDetails`) adds one line for a rune: its sentence (section 2.3). For a Lord whose
rune you own: "You already carry his rune." For an elite battle with both owned: "You carry both Hex runes."
The prompt above the map on an elite line: "Choose your next battle - one is an elite battle".

**In the battle:**

| Moment | Banner (title / second line) | Objective line |
|---|---|---|
| Battle start, elite | THE CHAINED RING / Four waves. The Captain leads the last. | WAVE 1   KILLS 0 / 30 (as today) |
| Battle start, Lord | COLD HARROW / Three waves. The Lord joins the last. | as today |
| The Captain enters | CORVIN BLACKBRIAR TAKES THE FIELD / Kill him to end the battle. | DEFEAT CORVIN BLACKBRIAR |
| The Lord enters | HRIMGAR THE PALE WARDEN TAKES THE FIELD / Kill him to end the battle. | DEFEAT HRIMGAR THE PALE WARDEN |
| The Captain dies | CORVIN BLACKBRIAR IS FALLEN / His rune is yours. | THE CAPTAIN IS FALLEN |
| The Lord dies | THE LORD IS FALLEN / Take his Sigil. (today's) | THE LORD IS FALLEN |

No ground arrow or ring points at the named foe. He is found by size, rank marks, burning weapon and the named bar.

### 1.7 What the duel needs until the test is judged

- The duel stays in the code, reached only with `-lordduel` (`ReviewFlags.LordDuel`). Nothing of `DuelDirector`, the
  ring, the step-in, `RefillLife` or the despawn is edited or deleted in this step.
- Both ways must run on the same deal seed, so the owner can play the same Lord twice in one sitting.
- The bot's march log prints, for either way: seconds from the Lord's spawn to his death (a new log value), hero
  life lost in that window, foes alive at his spawn and at his death, and frames per second in that window.
- After the owner's verdict the lead orders one of two clean-ups: pass → delete the duel (BUILD_DESIGN 8.2);
  fail → Lords keep the duel as the only way and the elite battles keep the new rule.

### 1.8 The Lord test as measurable checks

Run on lines 3, 6 and 8, Night, in the **player build**, 1920 × 1080, camera C.

| # | Check **[owner, 5.3]** | How it is measured | Pass |
|---|---|---|---|
| 1 | You find him at once | Five stills per Lord line, taken 5, 15, 30, 45 and 60 s after he enters, each with **60 or more** living foes in frame. Before the owner sees them I check: the Lord is fully inside the frame, not hidden behind scenery, and his head is the highest on the field (log line: Lord height against the tallest other body). | The owner points at him at once in every still. My pre-check: the Lord stands at least 0.3 m above every other body. If it fails, report it; do not rescale approved bodies. |
| 2 | Fight length | `lordDiedAt − lordSpawnAt`, 10 bot marches (seeds fixed) and the owner's own runs. | Median 45 to 90 s on each Lord line; no run under 30 s or over 120 s. |
| 3 | Fair deaths | Every hit on the hero in the Lord window is logged with its source, the tell's length, and whether the attacker (or its ground mark) was on screen when the tell began. | No Lord hit with a tell under 0.6 s; no Lord hit whose tell began off screen; and the owner does not report a death he could not see coming. |
| 4 | Frame rate | Frame times in the Lord window, player build, full crowd (80 or more alive), the Lord's effects on. | Average 60 fps or more; slowest 1% of frames no worse than 50 fps. |
| 5 | Feel | The owner plays the same Lord both ways. | He says it is better than the duel. |

Also logged, not pass or fail: runs where the Lord died before the court, hero deaths in the Lord window, Sigil casts.

---

## 2. The eight runes (lane 2)

### 2.1 What the code does today [code]

| Fact | Where |
|---|---|
| 12 stones: 4 Domains × 3 grades, each worth 1 to 3 Domain points (`DomainRune`, `RuneGrade`, `PointsByGrade`, `PointCap = 8`). | `Core/Scripts/Runes/RuneBook.cs` (the folder is `Core/Scripts/Runes/`, not `Core/Runes/`) |
| Pouch is stacks (`RunePouch.Stack`), two sockets, Lord claims, an "unseen" list. | `Core/Scripts/Runes/RunePouch.cs`, `Campaign.Runes.cs` |
| Grants: `GrantFromLord`, `GrantFromChest`, `GrantMarchRune`. | `RuneBook.cs`, `RuneBook.Drops.cs` |
| **Runes are kept only for the Sorcerer**: `StartMarch(..., keepRunes: SorcererCombat.IsSorcerer)`. The Knight's are dropped at every new march. | `March/MarchRun.cs` (`RestartMarch`, `StartMarch`) |
| Events that already exist: `Forks.Rolled(hero, dir)`, `Forks.FlaskDrunk(hero)`, `Forks.Ticked(hero, dt)`, `Forks.Killed(enemy)`, `Forks.BattleStarted()`. | `Core/Scripts/Forks.cs` |
| The roll: `Hero.StartDodge`, 0.55 s (0.8 s for the long roll), 5.2 m. | `Hero.cs` |
| The flask: `Hero.DrinkFlask`. It does nothing at full life. | `Hero.cs` |
| The Sigil: `Hero.CastSigil` sets `sigilCd = 28 s`; `SigilCut` refunds a cast cut by a roll; `SigilResolve` fires it. | `Hero.cs` |
| A hit on the hero: `Hero.TakeHit`, which calls `Abilities.OnHit` (wards) before life is lost. | `Hero.cs` |
| A hit on a foe: `Enemy.Hurt(amount, from, stagger, knockback, crit, source)`. Statuses: `ApplyChill(stacks)`, `ApplyCurse(seconds)`, `ApplyBleed(dps, seconds)`, `ApplyBrittle(seconds)`, `Frozen`. | `Enemy.cs` |
| **There are no XP shards.** XP is credited on the kill (`b.GiveXp(gain)`), with a "pickup" sound. | `Battle.cs` (kill path) |
| The RUNES page: `GMRunesScreen*.cs`; its right half is a "DOMAIN POINTS" panel fed by rune points; the empty hint names treasure chests; the glow word for Hex is "violet". | `UI/Scripts/GMRunesScreen*.cs` |

### 2.2 Rules [owner]

- **8 runes, two per Domain, no grades.** Two sockets. Each rune is owned once (no stacks).
- **Kept between marches (7 Dec):** the pouch and both sockets carry into the next march, for both heroes, with their
  glow and effects. **Delete the clear-at-march-start path:** the `keepRunes` parameter goes; `InheritKept` always
  restores pouch and sockets. `ClaimLord`, `runeLordClaims` and `runeUnseen` go.
- Runes come only from the eight Lords and from elite battles. A rune adds **no Domain points**. `Campaign.DomainPoints`
  stops adding rune points; points can no longer fall.
- Sockets are changed on the map only, as today. In a battle or on the result screen the page is look-only.
- The weapon glow keeps its two places (hilt and tip; staff head and shaft) by Domain, at one strength.
  **Glow and stone colours:** Frost glacier blue, Bone ivory, Blood dark wine, **Hex brass on soot** for the stone
  and First Blow (conflict 11.6). Review R2 uses the existing violet weapon glow for Black Draught.

### 2.3 The eight runes

Ids are fixed; no lane invents another. "Sentence" is the in-game text, word for word **[owner-approved in
BUILD_DESIGN 4.3]**. The Black Draught wording was approved in review R2 (2026-12-09). The Ossuary wording is open
(conflict 11.1). All numbers (P). `Base` = `Skills.Base(hero)`.

| Id | Rune · carried by | Sentence | Hook (the exact event) | Numbers (P) |
|---|---|---|---|---|
| `stillwinter` | **Rune of the Still Winter** · Hrimgar the Pale Warden (Frost) | "Stand still and frost spreads from your feet: foes near you are Chilled every second. It stops when you move." | `Forks.Ticked`. Still = no move input and under 0.2 m/s for 0.5 s; swinging or casting on the spot counts as still; a roll or a leap does not. | Radius grows 2.5 m → 5 m over 2 s. Every 1 s: `ApplyChill(1)` on every foe inside. Ends the frame you move. |
| `breakingice` | **Rune of Breaking Ice** · Isolde Rimeheart (Frost) | "Your roll Chills the foes you pass through, and shatters those already frozen." | `Forks.Rolled` opens a window of the roll's length; inside it, on `Forks.Ticked`, every foe within 1.4 m of the hero, once per roll. | Not frozen: `ApplyChill(2)`. Frozen: 3 × `Base`, the freeze ends, ice burst on that foe. |
| `firstblow` | **Rune of the First Blow** · Ysolde of the Black Verdict (Hex) | "Your first hit on any foe Curses it." | `Enemy.Hurt` with `amount > 0`, once per foe (a new flag on `Enemy`, cleared where its statuses are cleared). | `ApplyCurse` for the same seconds Marking Thrust's base Curse uses (one number, read from its rule). |
| `blackdraught` | **Rune of the Black Draught** · Malachar Gravecant (Hex) | "After you drink a flask, your hits Curse foes for 6 seconds." | `Forks.FlaskDrunk` opens or refreshes the window. `Enemy.Hurt` applies Curse on weapon and skill hits for either hero. | 6 s from the most recent drink, ending when the battle ends. Each hit uses the same Curse duration as First Blow. |
| `redpact` | **Rune of the Red Pact** · Sanguis the Tithe-Taker (Blood) | "Your Sigil has no cooldown. Each use costs a quarter of your life." | `Hero.CastSigil` (cost and cooldown), `Hero.SigilReady` (can you afford it), `Hero.SigilCut` (refund). | Cost 25% of **maximum** life, taken at the cast. `sigilCd` stays 0. Not ready while life is at or under a quarter: the Pact never kills you. A cut cast refunds the life. The cost is not a hit (no ward, no Marrow Crown) but it does count as life lost for War Cry's Last Stand. |
| `openwound` | **Rune of the Open Wound** · Brand the Reeve (Blood) | "While you are below half your life, every hit you land makes the foe Bleed." | `Enemy.Hurt` with `amount > 0` while `hero.Hp < 0.5 × HpMax`. Not on a Bleed's own ticks. | `ApplyBleed(0.25 × Base per second, 4 s)`. `ApplyBleed` keeps the larger of two Bleeds, so it cannot stack up. |
| `marrowcrown` | **Rune of the Marrow Crown** · Vael Marrowcrown (Bone) | "When a foe hits you, bone spikes burst around you and turn foes Brittle." | `Hero.TakeHit`, at the `Abilities.OnHit` call, so a blow a ward soaks still sets it off. | 3 m: 1 × `Base` and `ApplyBrittle(4 s)`. At most once every 1.5 s. |
| `ossuary` | **Rune of the Ossuary** · Osric the Ossuary King (Bone) | **Open, question 1.** Approved: "Each XP shard you pick up throws a bone shard at the nearest foe." Build this (P): "Foes that die near you throw a bone shard at the nearest foe." | `Forks.Killed(enemy)` when the foe died within 5 m of the hero. | One shard (0.6 × `Base`) at the nearest foe within 10 m (`DomainRules.ShardRange`). At most 6 a second. |

Notes for the build:

- Every rune works for both heroes and needs no skill of its Domain **[owner]**.
- The Red Pact can only be won on lines 5 to 8 and a Sigil is always held from line 3 **[code, derived]**, but with kept
  runes a march can **start** with the Pact socketed and no Sigil. Then it does nothing until the first Lord. The RUNES
  page says so on that rune's panel: "You carry no Sigil yet."
- Watch in the bot runs: the Blood Sigil heals a fifth, so the Pact's cost is nearly cancelled with it. Measure Sigil
  casts per minute; if it passes 8, the first lever is the cost (25% → 35%), not a new rule.
- The Black Draught does nothing at full life, because the flask cannot be drunk then **[code]**. Leave it.
- The first time a rune works in a battle, its short name shows once over the hero in the "+1 FLASK" banner style
  ("STILL WINTER"), once per battle per rune (the same idea as T3 for Domain bonuses, BUILD_DESIGN 3.3). The Black
  Draught shows its banner once per drink.
- The HUD's Sigil slot with the Pact socketed: no cooldown sweep; dimmed while life is at or under a quarter.

### 2.4 Effects: two candidates each (the sheet decides)

Rune effects never take `BuildData.DomainColour` for Hex or Blood (that table is violet and bright red **[code]**).
Use soot and brass for First Blow and dark wine for Blood. The Black Draught reuses the violet Hex weapon glow.

| Rune | Look in words | Candidate A | Candidate B |
|---|---|---|---|
| Still Winter | Thin frost creeping out over the ground in uneven fingers; gone the moment you step. Never a closed ring. | `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_frost_t2.prefab` grown from 2.5 to 5 m | `Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_crust.prefab`, five laid outward at uneven angles |
| Breaking Ice | A burst of ice chips on each frozen foe you pass. | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Blue Impact.prefab` | `Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_frost.prefab` at half size |
| First Blow | A small soot mark with a brass core jumps onto each foe on its first hit. | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Prick 1.prefab`, soot and brass | `Assets/Synty/PolygonParticleFX/Prefabs/FX_SwordStab_01.prefab` |
| Black Draught | A brief violet flash follows the Knight's weapon hand or the Sorcerer's staff head on drinking. The existing violet Hex glow brightens on the weapon or staff head and fades as the window closes. | `Assets/Gravemarch/FX/Sigil/FX_Sigil_hex_cast.prefab`, core flash only | — |
| Red Pact | A dark wine thread from the hero's chest into the Sigil's burst. | `Assets/Gravemarch/FX/Step8/FX_Step8_ray_blood_primary.prefab` (the parked Blood Ray), thinned, 0.35 s | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_blood_cast_wine.prefab` at the chest |
| Open Wound | The blade, or the staff head, drips dark wine while it is active. | `Assets/Gravemarch/FX/Sigil/FX_Sigil_bleed_drip.prefab` on the weapon's last third | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Blood_Drip_01.prefab` (dropped if it is bright red) |
| Marrow Crown | Short ivory spikes jump out of the ground in a rough crown round the hero, then sink. Gaps between them. | `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst_t2.prefab`, six at 1.6 m, uneven heights | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Spikes attack.prefab`, ivory, half height |
| Ossuary | A thin ivory needle leaves the hero toward the nearest foe. | `Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_bone.prefab`, thinner and faster than Bone Spray's | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Prick 4.prefab`, ivory, flown 10 m |

- When a rune is won, a stone in its Domain colour rises from the fallen foe and flies to the hero, the way the Lord's
  Sigil orb does (`lord_sigil_drop`, `lord_sigil_orb`). Stone mesh: one of
  `Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/Currency/SM_Prop_Gem_01.prefab`, `SM_Prop_Gem_02.prefab`,
  `SM_Prop_Gem_03.prefab`, on its shipped material if the colour fits, else the existing pouch stone art.
- Lane 2 registers its effect keys in its own catalogue file and runs the "one prefab, one look" check by asset GUID
  against the Knight and Sorcerer catalogues. A reused source must read differently (owner, 7 Dec).

### 2.5 Icons: two candidates each

Eight icons that differ in **shape**. All are the pack's `_Clean` sprites. Drawn in the rune's Domain colour on the
existing pouch stone. Prefix `H` = `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/`, `M` =
`Assets/Synty/InterfaceDarkFantasyMenus/Sprites/`.

| Rune | Candidate A | Candidate B |
|---|---|---|
| Still Winter | `H` `Icons_Elements/ICON_DarkFantasy_Element_Ice_01_Clean.png` | `H` `Icons_Status/ICON_DarkFantasy_Status_Time_01_Clean.png` |
| Breaking Ice | `H` `Icons_Status/ICON_DarkFantasy_Status_DefenseBroken_01_Clean.png` | `H` `Icons_Status/ICON_DarkFantasy_Status_SpeedUp_01_Clean.png` |
| First Blow | `H` `Icons_Status/ICON_DarkFantasy_Status_Targeted_01_Clean.png` | `H` `Icons_Status/ICON_DarkFantasy_Status_Critical_02_Clean.png` |
| Black Draught | `H` `Icons_Inventory/ICON_DarkFantasy_Inventory_Potions_01_Clean.png` | `H` `Icons_Map/ICON_DarkFantasy_Map_Potions_01_Clean.png` |
| Red Pact | `M` `Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Heart_01_Clean.png` | `H` `Icons_Status/ICON_DarkFantasy_Status_Vampiric_01_Clean.png` |
| Open Wound | `H` `Icons_Status/ICON_DarkFantasy_Status_Wounded_02_Clean.png` | `H` `Icons_Status/ICON_DarkFantasy_Status_Wounded_01_Clean.png` |
| Marrow Crown | `M` `Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Skull_03_Clean.png` | `H` `Icons_Status/ICON_DarkFantasy_Status_Fortified_01_Clean.png` |
| Ossuary | `H` `Icons_Status/ICON_DarkFantasy_Status_XP_01_Clean.png` | `H` `Icons_Status/ICON_DarkFantasy_Status_Dead_01_Clean.png` |

Not used for runes: the four status icons the game already uses for Cold, Cursed, Bleeding and Broken Bones.

### 2.6 What is deleted

| Old | What happens |
|---|---|
| The 12 stones, `RuneGrade`, grade words (Lesser, Greater, Grand), `Points`, `PointsByGrade`, `PointCap` | Deleted. |
| `GrantFromLord`, `GrantFromChest`, `GrantMarchRune`, `GrantSandboxRune`, tier drops, the march's Greater rune | Deleted. One grant remains: `RuneBook.Grant(id)`. |
| Rune stacks and the count badge on pouch tiles | Deleted: one of each. |
| `Swap` | Deleted (no SWAP button, decision 98). |
| Flavour suffixes on rune names | Deleted: one name each. |
| Chest text: "No runes yet. Lords and treasure chests carry them.", the "Rune from the … chest / vault" lines, "LORD'S RUNE … Gives N points. It is in your rune pouch." card, "RUNES FOUND" summary | Deleted or replaced by 2.7. The conquest map is hidden; its rune lines in `GMMapWords.cs` are removed by lane 3 at lane 2's list. |
| The RUNES page's "DOMAIN POINTS" panel, the sword's point share, the point preview on hover | Replaced by the rune panel (2.7). The DOMAINS page is not touched. |
| Staff motes that only a Grand rune lit (`HeroBody.Sorcerer.cs`) | A socketed head rune lights them (one strength). |
| Old saves | Renamed aside by the existing `ArchiveOldSaves` when the version is under 8. Never deleted. |

### 2.7 The RUNES page and the map words

The page keeps its frame, the 3D weapon bay, the two sockets and the pouch **[code]**. Text:

| Place | Text |
|---|---|
| Weapon heading | YOUR GREATSWORD / YOUR STAFF |
| Socket labels | HILT SOCKET · TIP SOCKET (staff: HEAD SOCKET · SHAFT SOCKET) |
| Pouch heading | RUNE POUCH |
| Right panel heading (was DOMAIN POINTS) | THE RUNE |
| Right panel, a rune in focus | its icon and name · its sentence · "Carried by Hrimgar the Pale Warden." · one of: "In the hilt socket." / "In the tip socket." / "In the pouch." |
| Right panel, nothing in focus | "Point at a rune to read it." |
| Right panel, the Red Pact with no Sigil | adds "You carry no Sigil yet." |
| Empty socket tip | "Empty socket. Pick a rune from the pouch to fill it." (today's) |
| Hint, on the map | "Pick a rune, then pick a socket." |
| Hint, no runes | "No runes yet. Lords and elite battles carry them." |
| Hint, in a battle or on the result screen | "You can change runes on the map." (today it says "on the road") |
| Pouch tile not owned yet | Not shown. The pouch lists what you own; it is not a collection page. |
| Hero screen socket tip | the rune's name; empty: "Empty socket" |
| Map button | RUNES (as today) |

No grade word, no points, no "N of 8" counter.

---

## 3. The reward screen (lane 3)

### 3.1 What the code does today [code]

`GMMarchMap.ShowTaken(reward, lookReward)` draws one plate ("<FIELD> TAKEN · +3 Bone · Deep Chill unlocked", plus a look
line), and `GM.ReturnToHide` leaves it up for 1.2 s. There is no reward screen.

### 3.2 Shape: one window, up to three pages, in this order

BUILD_DESIGN 3.2 draws one page. A Lord win can carry points, a bonus, a Sigil choice, a rune choice and a look; on one
page that needs scrolling or text too small for 1280 × 720. So (P): **one window whose content changes, in the owner's
order.** Conflict 11.12.

| Page | Shown when | Button |
|---|---|---|
| 1. Domain | always | "Continue", or "Back to the map" when it is the last page |
| 2. Rune | a rune was won | (the three choices are the buttons) |
| 3. New look | this Lord win reached 1, 5 or 12 | "Wear it now" · "Keep my current look" |

A new file, `UI/Scripts/GMRewardScreen.cs` (split into partial files as it grows). Opened by
`GMRewardScreen.Show(MarchReward r, Action done)` from `FinishMarchBattle` in place of `ShowTaken`; `done` loads the map.
No timer: it waits for the player. Enter or the pad's south button presses the lit button.

### 3.3 Art: built from what the menus already use

Build with the `GMMenuStyle` helpers so every plate, frame, socket and button is the existing textured Synty art:
`DressedWindow` (size `Large`, 1800 × 984), `DressedTitle`, `Panel`, `Plate`, `DisplayBay` + `BayRender`, `Socket`,
`Button`, `BrassRule`, `SelectionMark`, `CaptionPip`; the Domain banner is `GMDomainBanner.Create` (the DOMAINS page's
hanging banner); stat rows are `GMStatRow`; the weapon is the RUNES page's sword stage; the hero figures are
`HeroPreview`. No flat fills, no drawn stand-ins. The sprites behind those helpers, for reference:

| Use | Sprite |
|---|---|
| Panel frame and its backing | `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Box_Medium_02.png`, `…/SPR_DarkFantasyMenus_Frame_Box_Medium_02_Background.png` |
| Brackets round the next bonus and the chosen socket | `…/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bracket_01_Top.png`, `…/SPR_DarkFantasyMenus_Frame_Bracket_01_Bottom.png` |
| Rules between blocks | `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Line_Horizontal_01.png` |
| Ladder pips and socket diamonds | `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01.png` |
| Glow behind "earned now" and behind the new look | `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/FX/SPR_DarkFantasyMenus_FX_Glow_01.png` |
| The arrow between old look and new look; look arrows on the hero screen | `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_Button_Arrow_11_Right.png` (and `…_Left.png`) |
| Banner cloth | `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Banner_03.png` |
| Lock on a locked look and on Storm | `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/Icons_Menu/ICON_DarkFantasyMenus_Menu_Lock_Closed_01_Clean.png` |

### 3.4 Page 1: Domain

Positions are inside the 1800 × 984 window, in 1920 × 1080 units (P).

```
 ┌───────────────────────────────────────────────────────────────────────────────────────────────┐
 │  FIELD TAKEN · THE CHAINED RING                                              (title plate)    │
 │                                                                                               │
 │  ┌ banner ┐    YOU GAIN                               HEX BONUSES                             │
 │  │  HEX   │    +3 Hex                                 ◆ 3  Marked Flesh                Earned │
 │  │ ●●●    │    Critical hit chance     9% → 18%            Cursed foes take 25% more damage.  │
 │  │ ●●●    │    Damage to Cursed foes  12% → 24%       ◆ 6  Contagion               Earned now │
 │  │ ○○○    │                                              When a Cursed foe dies, its Curse    │
 │  └────────┘    UNLOCKED · CONTAGION                        jumps to another foe.                │
 │                When a Cursed foe dies, its Curse      ┌ NEXT BONUS ────────────────────────┐  │
 │                jumps to another foe.                  │ ◇ 9  Last Rite   3 more Hex points │  │
 │                It lasts for the rest of this march.   │   Cursed foes burst when they die  │  │
 │                                                       │   and hurt the foes around them.   │  │
 │                                                       └────────────────────────────────────┘  │
 │  SIGIL TAKEN · WINTER'S BREATH   Three rings of frost spread from you, Chilling everything…   │
 │                                                                                               │
 │  Cards waiting: 1                                                              [ Continue ]   │
 └───────────────────────────────────────────────────────────────────────────────────────────────┘
```

| Block | Where (x, y, w, h) | Text size |
|---|---|---|
| Title plate | 54, 25, 900, 76 | 37 |
| Domain banner (pips fill one by one, 0.25 s each) | 54, 140, 300, 560 | as on the DOMAINS page |
| YOU GAIN column | 400, 140, 640, 480 | caption 24, "+3 Hex" 37 in the Domain's ink, rows 27 |
| Ladder column | 1090, 140, 656, 520 | heading 24, bonus name 27, sentence 24, state 24 |
| Sigil row (Lords only) | 54, 720, 1692, 130 | name 27, sentence 24 |
| Footer | y 904 | "Cards waiting: N" 27; button 320 × 58 |

Rows, in order; a row appears only when it applies **[owner-approved table, BUILD_DESIGN 3.2]**:

| Row | When | Exact text |
|---|---|---|
| Title | always | "FIELD TAKEN · <TERRITORY>" · elite: "ELITE BATTLE WON · <TERRITORY>" · Lord: "<LORD'S NAME> IS FALLEN" |
| Points | ordinary and Lord battles; elite with both runes owned | "YOU GAIN" / "+3 Hex" / the Domain's two stats as totals, old → new |
| No points | elite battle with a rune | "ELITE BATTLE" / "No Domain points here. Your Hex stands at 6." |
| New cards | the first points ever in that Domain this march | "Hex skills can now appear on your cards:" then the names of that Domain's skills you do not own |
| Bonus unlocked | the win crosses 3, 6 or 9 | "UNLOCKED · CONTAGION" / its sentence / "It lasts for the rest of this march." |
| Missing piece | a bonus needs a status none of your skills causes | "None of your skills makes foes Brittle yet. Bonebreaker and Grave Quake do." (names from the hero's own skill list) |
| Ladder | always | "HEX BONUSES", three rows: number, name, sentence, and one of "Earned" / "Earned now" / "N more Hex points" |
| Next bonus | a bonus is still unearned | the first unearned row sits in the bracket frame under the caption "NEXT BONUS" **[owner, 7 Dec]** |
| All earned | 9 points reached | caption "ALL HEX BONUSES EARNED" in place of "NEXT BONUS" |
| Rune already owned | a Lord whose rune you own | "You already carry his rune." (in the YOU GAIN column) |
| Sigil | Lords | "SIGIL TAKEN · WINTER'S BREATH" / its sentence (`Battle.SigilLine`). Carrying another: the caption "CHOOSE YOUR SIGIL" over two buttons, "Take Winter's Breath" · "Keep Black Verdict" (the existing choice, moved here) |
| Storm | the first Regent win | not on this screen: the march ends on the win panel, which adds the line "The Storm has opened." |
| Cards waiting | banked level-ups exist | "Cards waiting: 1" |

The twelve bonus sentences are the table in BUILD_DESIGN 3.2, word for word, with one edit that follows T4:
Marked Flesh reads "Cursed foes take 25% more damage." once T4 is in (15% until then; print the number from
`DomainRules`, never a typed one). One set of sentences in `GMMapWords`, used here, on the map and on the DOMAINS page.

### 3.5 Page 2: the rune

```
 │  RUNE TAKEN · RUNE OF THE BLACK DRAUGHT                                                       │
 │                                                                                               │
 │   (icon in a socket, 120)   After you drink a flask, your hits Curse foes for 6 seconds.     │
 │                             Carried by Malachar Gravecant.                                    │
 │                                                                                               │
 │  YOUR GREATSWORD   ┌───────────── the 3D weapon, sockets lit ──────────────┐                  │
 │                    └────────────────────────────────────────────────────────┘                 │
 │  WHERE DOES IT GO?                                                                            │
 │  [ Hilt socket: empty ]   [ Tip socket: Rune of the Still Winter ]   [ Keep it in the pouch ] │
 │  (line under the lit button)                                                                  │
```

- "WHERE DOES IT GO?" is the caption that labels the picker. Three buttons, each 540 × 64 at y 700, text 24.
- The lit default is the first empty socket; with both full, "Keep it in the pouch".
- The line under the lit button (27): empty socket: "It goes into the hilt." · full socket: that rune's sentence, then
  "This rune goes to the pouch." · pouch: "You can socket it later on the map."
- Choosing calls `RuneBook.Place(id, socket)`; the weapon's glow changes at once (0.6 s), then the next page or the map.
- An elite battle's rune line reads "Carried by Corvin Blackbriar." Staff: "YOUR STAFF", "Head socket", "Shaft socket".
- Rune sentence size 30; it must fit two lines in 1100 px (the longest, Still Winter, is 110 characters).

### 3.6 Page 3: the new look, last and largest [owner]

The whole window is the look. Nothing else is on this page.

```
 │  NEW LOOK · DARK KNIGHT                                                                       │
 │                                                                                               │
 │     ┌──────────────┐                    ┌────────────────────┐                                │
 │     │  the hero in │        ─►          │ the hero in the    │                                │
 │     │  his current │                    │ new look, turning  │                                │
 │     │  look, still │                    │ slowly             │                                │
 │     └──────────────┘                    └────────────────────┘                                │
 │        NOW: KNIGHT                          NEW: DARK KNIGHT                                  │
 │                                                                                               │
 │              Looks change how you look, nothing else.                                         │
 │              [ Wear it now ]            [ Keep my current look ]                              │
```

| Block | Where | Notes |
|---|---|---|
| Old look bay | 250, 130, 440, 640 | `HeroPreview`, not turning, slightly dimmed |
| Arrow | between, 90 wide | the arrow sprite, brass |
| New look bay | 900, 110, 560, 690 | larger, turning, the glow sprite behind, lit like the STATS page figure |
| Captions | under each bay, 27 | "NOW: <LOOK>" · "NEW: <LOOK>" |
| Line | y 820, 27 | "Looks change how you look, nothing else." |
| Buttons | y 880, 420 × 64 each | "Wear it now" is the lit default |

Worn from the next battle. The Sorcerer's page is the same; his robe and staff change together.

### 3.7 Reading at 1920 × 1080 and 1280 × 720

- The canvas scales as one piece from 1920 × 1080 (the menus already do), so 1280 × 720 is the same layout at two
  thirds. **Smallest text on this screen is 24, which is 16 px at 720p.** Nothing under 24.
- Text never shrinks to fit and never ends in "…". If a line does not fit, the box grows or the line breaks; the
  longest strings to test are the Still Winter sentence, "Hrimgar the Pale Warden", "Ysolde of the Black Verdict",
  "Tip socket: Rune of the Black Draught" and the Brittle Bones sentence.
- Lane 3 adds a `VerifyTextFit` for this screen like the hero picker's, and renders every page at both sizes, for a
  Knight and a Sorcerer, for: an ordinary win with a bonus, an elite win, a Lord win with rune, Sigil choice and look.
  I check those renders against the old plate side by side before the owner sees them.

---

## 4. Looks (lane 3)

| | Today [code] | After |
|---|---|---|
| Milestones | `KnightLooks.LordWinMilestones = { 1, 3, 5 }` | **`{ 1, 5, 12 }`** [owner] |
| Looks | Knight: Worn soldier (start), Knight, Dark knight, Grave champion (`KnightLooksBuild`). Sorcerer: four in `SorcererCatalogue.looks`. | The same looks. |
| On a milestone | `Campaign.RecordLordWin` puts the new look on at once; a text line on the plate. | The look is **owned**; page 3 of the reward screen asks. `knightLookIndex` now means "the look worn". |
| Choosing a look | not possible | on the hero screen, before a march |

**The hero screen** (`GMHeroSelectScreen.BuildCard`, card 855 × 724). The right column gains two rows, so WEAPON and
ATTACK move onto one line (P):

| Row | y | Content |
|---|---|---|
| WEAPON · ATTACK | 112 | two columns of 210, as today's rows, side by side |
| RUNES | 214 | caption, two sockets (tip: the rune's name) |
| LOOK | 318 | caption "LOOK"; then `‹  Dark knight  ›` (arrow buttons, the name between, 27); one line under it |
| DIFFICULTY | 432 | caption "DIFFICULTY"; two buttons "Night" · "Storm"; one line under them |
| hero line, CAMPAIGN, buttons | 536 on | as today |

- The portrait on the left shows the look in focus, owned or not, so a locked look can be seen.
- Line under the look: owned and worn: "Worn." · owned: "Enter to wear it." · locked: the lock icon and
  **"Defeat 5 Lords (3 so far)"** (singular for the first: "Defeat 1 Lord (0 so far)").
- The arrows step through all four. Choosing an owned look calls `Campaign.WearLook`. A locked look cannot be worn;
  "START A CAMPAIGN" then starts with the look last worn.
- The look can be changed while a campaign is running (it is only a look); it shows from the next battle.

**The Night / Storm picker** (same card):

| State | Buttons | Line under them |
|---|---|---|
| Storm not open | Night (lit) · Storm (lock icon, cannot be pressed) | "Defeat the Pale Regent to open the Storm." |
| Storm open, Night lit | Night · Storm | "Storm: the Regent has fallen" |
| Storm open, Storm lit | Night · Storm | "Tougher foes. More elite battles. A captain in every last wave." |
| A campaign is running | the campaign's own tier lit, the other dimmed | "This campaign: Night" / "This campaign: Storm" |

The choice applies to a **new** march only and is fixed for that march (`Campaign.Tier`). Storm opens per hero. Night
always stays open. The confirm dialog keeps "His runes and looks are kept."

---

## 5. Storm (lane 4, with lane 1 for the battles)

### 5.1 Values

| | Night | Storm | Who |
|---|---|---|---|
| Opens | from the start | first Regent win with that hero (`StormOpen`) | lane 1 sets it, lane 2 stores it |
| Enemy health / damage | × 1 | **× 1.6 / × 1.3** (`Progression.TierHp(2)`, `TierDamage(2)`, existing) | lane 4 |
| How the tier is read | `Gear.Tier` is `-geartier` or 1 [code] | `Gear.Tier` = `-geartier`, else the campaign's `Tier` | lane 4 |
| Elite battles | 2 a march | **4: one on each of lines 2, 4, 5 and 7** | lane 1 |
| Last wave of every ordinary battle | the line's row | **opens with a captain and his guard** (the court group of 1.3; no Captain, the wave keeps its kill count and its XP) | lane 1 |
| Lord's court | today's | one more captain | lane 1 |
| Sky | today's | rain, a darker and more saturated sky, far lightning (5.2) | lane 4 |
| Enemy weapons | as Night | a cold blue-white edge on ordinary enemies' weapons (5.3) | lane 4 |
| Looks, runes, cards | | the same | |

`Gear.TierCleared` lives in the gear file, which is switched off (`ItemsEnabled = false`) **[code]**; it is not used.
The Regent's own Storm numbers already follow `TierHp` (`BattleRegent.cs`); check his fight length once, do not retune.

### 5.2 Rain and sky, per arena

The weather is one new component (`StormWeather`, lane 4's file) added next to `BattleSky` when the tier is 2. It never
edits a scene or a shipped material: it works on a runtime copy of the scene's sky material and restores fog and light
the way `BattleSky.Restore` does.

| Setting (P) | Storm value |
|---|---|
| Sky | runtime copy of the arena's sky material, exposure × 0.6, tinted toward deep storm blue; saturation not below Night's |
| Fog | colour 30% darker, a little more saturated; distances unchanged |
| Key light | intensity × 0.8, slightly cooler. The hero and the foes must stay as readable as at Night: check the BodyLight still lifts them |
| Rain | one prefab following the camera; splashes within 15 m of the hero |
| Lightning | the far prefab beyond the arena's edge, one flash every 8 to 20 s, with the key light × 1.6 for 0.12 s; never over the fight floor |
| Never | grey, washed out, or a flat dark filter over the whole frame |

Rain candidates: `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Rain_01.prefab` ·
`Assets/Synty/PNB_Core/Prefabs/FX_Rain_01.prefab` · `Assets/Synty/PolygonParticleFX/Prefabs/FX_Rain_01.prefab`.
Splashes: `Assets/Synty/PNB_Core/Prefabs/FX_Rain_Splash_01.prefab` or
`Assets/Synty/PolygonParticleFX/Prefabs/FX_Rain_Collision_01.prefab`.
Lightning: `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Lightning_Background_01.prefab`.

Each arena's sky material today **[code: the scene's `m_SkyboxMaterial`]**, all in `Assets/Gravemarch/World/Generated/`:

| Arena (scene) | Sky material | Storm note |
|---|---|---|
| Battle_ColdHarrow | `BattleSky_ColdHarrow.mat` | sheet arena 1 (the dead) |
| Battle_GallowsHeath | `BattleSky_GallowsHeath.mat` | |
| Battle_Blackfen | `A43_Blackfen_Sky.mat` | rain on the marsh water: check the splashes sit on the water plane |
| Battle_VesperAbbey | `A44_VesperAbbey_Sky.mat` | store art is this field at dusk: keep its warm rim |
| Battle_KeepTerrace | `BattleSky_KeepTerrace.mat` | |
| Battle_Rimewatch | `A42_Rimewatch_Sky.mat` | snow field: rain stays rain (we own one snow prefab per pack; not swapped in this step) |
| Battle_RedwaterFord | `A45_RedwaterFord_Sky.mat` | |
| Battle_RedwaterGate | `A46_RedwaterGate_Sky.mat` | |
| Battle_Scorchmoor | `BattleSky_Scorchmoor.mat` | ember field: keep the embers, darken the sky only |
| Battle_CinderSeat | `R35_CinderSeat_Sky.mat` | |
| Battle_Cinderwick | `A41_Cinderwick_Sky.mat` | |
| Battle_ChainedRing | `A53_ChainedRing_Sky.mat` | sheet arena 2 (demons) |
| Battle_Thornwald | `A52_Thornwald_Sky.mat` | |
| Battle_Ironmaw | `A51_Ironmaw_Sky.mat` | |
| Battle_PaleKeep | `BattleSky_PaleKeep.mat` | if the fight floor is roofed, no rain on the floor; lightning through the openings only |

Proof: Night next to Storm on Cold Harrow and The Chained Ring (the sheet), then one still of every arena in the player
build, and 60 fps with rain over a full crowd.

### 5.3 The cold weapon edge

A cold blue-white edge (about `#BFE6FF`) on **ordinary** enemies' weapons in Storm. Captains, elites and Lords keep
their red marks and their fire; they do not get the cold edge. It must not hide the red wind-up glow on the weapon
(`Enemy` weapon tell overlay): the tell wins while it plays.

| Candidate | Asset | Notes |
|---|---|---|
| A | a Storm copy of `Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_weapon_captain.prefab`, added with `GMFxDrive.AddWeaponTrim` | The existing rank trim in a new colour. Up to about 100 weapons: measure fps. |
| B | the same from `Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_weapon_elite.prefab` | Other trim shape. |
| Fallback | an edge colour on the weapon tell overlay material the enemies already share | Only if A and B cost frames. No pack material is edited. |

---

## 6. Enemy weapons (lane 4)

### 6.1 What the code does today [code]

- A body's weapon is fixed when the body is built: `GMVariants.Define` lists `V(key, weaponPrefab, make, scale)`, and
  `GMCoreBuild.BuildModel` seats it under a node named `GM_Weapon` (`Core/Editor/GMVariants.cs`, `GMCoreBuild.cs`).
- Variety today comes from **bodies** (`VariantRoster.pools`): Risen Soldiers have ten bodies with eight weapons; most
  other types have one or two.
- `Enemy` finds its weapon renderers under `GM_Weapon` and keeps them as props that are never re-tinted; the wind-up
  glow and the rank trims use them (`Enemy.cs`, `Horde.cs`, `FX/Runtime/GMFxDrive`).

### 6.2 More weapons per type (P)

**How (so grips stay right):** an editor step seats each candidate on its body with the **same** seat code and saves,
per body, a small table of alternates (mesh, shipped materials, local position, rotation and scale under `GM_Weapon`).
At spawn `Horde` picks one by the foe's serial number and sets it on the existing `GM_Weapon` renderer. One renderer,
no extra objects, pooled bodies pick again on respawn. Shipped materials only.

A hold never changes: a one-hand body gets one-hand weapons, a polearm body gets polearms. Prefix for every path:
`Assets/Synty/`. Today's weapon stays in each pool.

| Enemy type | Hold | Today | Candidates to add |
|---|---|---|---|
| Risen Soldier | one hand | by body: sickle, small axes, cleaver, small swords, club | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Mace_Medium_01.prefab` · `…/SM_Wep_Sword_Small_03.prefab` · `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Axe_01.prefab` |
| Grave Runner | one hand | knives | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Knife_Small_01.prefab` · `…/SM_Wep_Knife_Large_02.prefab` · `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sickle_01.prefab` |
| Grave Guard, shield | one hand + shield | medium swords, shields 01 and 02 | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_05.prefab` · `…/SM_Wep_Mace_Medium_02.prefab` · shield `…/SM_Wep_Shield_03.prefab` |
| Grave Guard, halberd | polearm, two hands | halberds 01 and 02 | `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Polearm_01.prefab` · `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Spear_03.prefab` · `…/SM_Wep_Spear_05.prefab` |
| Grave Behemoth | club hand | club, or none | `PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Hammer_01.prefab` · `…/SM_Wep_Mace_02.prefab` · `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_WarHammer_Large_01.prefab` |
| Necromancer | staff | staffs 02 and 03 | `PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Staff_01.prefab` · `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Staff_04.prefab` |
| Bone Captain | one hand heavy; polearm on the halberd body | small axe; halberd 01 | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Axe_Large_02.prefab` · `…/SM_Wep_Mace_Large_02.prefab` · polearm body: `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Halberd_02.prefab` |
| Cinder Thrall and acolytes | one hand | sickle, knife, pick, small axe | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Knife_Small_02.prefab` · `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Cleaver_01.prefab` · `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Axe_Small_06.prefab` |
| Cinder Legionary | one hand + shield; polearm; two hands | its own, sword and shield 05, halberd 02, large sword | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_07.prefab` · shield `…/SM_Wep_Shield_07.prefab` · polearm `…/SM_Wep_Spear_06.prefab` · `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Halberd_01.prefab` |
| Cinder Fiend | one hand, large body | cleaver; the butcher's own | `PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Saw_01.prefab` · `…/SM_Wep_Axe_01.prefab` · `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Axe_Large_05.prefab` |
| Ash Witch | staff | staff 01; the forest witch's own | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Staff_05.prefab` · `…/SM_Wep_Staff_06.prefab` |
| Ember Captain | heavy | its own; halberd 01; the Slayer's blade | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_08.prefab` · `…/SM_Wep_WarHammer_Large_02.prefab` · `…/SM_Wep_Axe_Large_06.prefab` |

Left as they are: archers and hurlers (bow, thrown), Ember Runners, gargoyles, wraiths, golems, the Tomb-bearer and his
bell and coffin brothers, the Warden, the eight Lords (their own weapons **[owner]**), the Regent.

Dropped on sight: any weapon with a red, violet or pink gem or glow; any "large" weapon that needs two hands on a
one-hand body; anything that clips the forearm or the shield in the attack clip.

### 6.3 Which weapons carry an effect

| Who | Effect on the weapon | Candidates |
|---|---|---|
| Ordinary enemies | **None.** The crowd stays calm so the special ones stand out. | |
| One type per field: the **armoured** type. Grave Guards on Bone and Frost fields, Cinder Legionaries on Hex and Blood fields (about 12% of a crowd). | The field's Domain look, small, on the blade or head. Never red, never purple. | Frost, cold mist: `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Fire_Blue_Small_01.prefab` (only if blue-white) or `Assets/Synty/PolygonParticleFX/Prefabs/FX_Snow_01.prefab` scaled to the head · Hex, soot smoulder with brass sparks: `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Embers_Small_01.prefab` (only if amber, not red) or `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Incense_01.prefab` · Blood, wine drip: `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Blood_Drip_01.prefab` (only if dark) or `Assets/Gravemarch/FX/Sigil/FX_Sigil_bleed_drip.prefab` · Bone, falling bone dust: `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_FallingDust_Small_01.prefab` or `Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_chips.prefab` |
| Captains and elites (kinds with `captain` or `elite`: Bone and Ember Captains, Necromancer, Ash Witch, the Warden, the Champion kinds, so also the four named Captains) | **Burning.** Fire on the blade or the staff head. It must read from the battle camera. | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Fire_Small_03.prefab` · `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Fire_Wild_01.prefab` · `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Real Fire.prefab` · `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Fire Trail.prefab` (behind the swing) · `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Fire_Small_01.prefab` |
| Lords | Their own weapon and the blade arcs they have today (`GMFxBossBlade`). No change in this step. | |
| Storm | The cold edge of 5.3 on ordinary enemies. | |

- The Domain type comes from the field's Domain (`MarchRun.Current.Domain`), not from the faction.
- The effect is a child of `GM_Weapon`, placed on the weapon's far third from its bounds, in local space, so it rides
  the swing. It goes back to the pool with the body. No real-time light per weapon.
- If Open Wound takes `FX_Sigil_bleed_drip`, the Blood weapons take the other candidate, and the other way round.
- Fire and the red rank trim sit together on a captain: check the pair on the sheet, not each alone.

### 6.4 Proof before the merge

For every new weapon: one full-size hand close-up in the player build, in the attack clip's contact frame and at rest
(grip in the palm, blade or head the right way, shield face out, spear point forward). I check every one. Then one
battle-camera still per field with 60 foes: the armoured type's effect is visible but quiet, a captain's fire is found
at once.

---

## 7. Retune targets for battles 2 to 4 (lane 1, last)

Lines 2, 3 and 4 are `MarchWaves.Steps` rows 1, 2 and 3 **[code]**. Redwater Gate is a Frost field, so its first line
is line 4. The note being answered (plan.json): "Redwater Gate deep in a march at level 1 overwhelms the bot in about
20 s (cold-start test)".

**Measure first, change second.** Before any number moves: 5 seeds per field on each of lines 2, 3 and 4, a carried bot
and a `-coldstart` bot. Redwater Gate first.

| Metric | Read from | Target (P) | Why |
|---|---|---|---|
| First foe in reach | `MarchWaveResult.firstReachableWithin10mAt` | 3 s or less, every wave | `docs/research/brotato_pacing.md`: first contact within 3 s; Brotato marks spawns 1 s ahead and sends 4 to 5 every 3 s from second 1 (PC 1.1.15.4, read Dec 2026). |
| Idle time | `longestReachableGapAfterContact`, `secondsWithZeroWithin10m` | longest gap 2 s or less; zero-foe time under 10% of the wave | Same page: "at most 2 s between reachable targets". This is the measure the owner asked for (1 Dec): idle time, not only wins. |
| Enemies near the hero | `averageAliveWithin20m`, `peakAliveWithin20m` | average: line 2 from about 20 (wave 1) to 35 (wave 4); line 3 about 25 to 40; line 4 about 30 to 45. Peak never above the wave's density × 1.3 (`MarchCap`). | Halls of Torment shows about 15 to 20 foes at 1:00 and 30 to 45 at 5:00; Vampire Survivors holds at least 30 alive at 1:00; Brotato caps ordinary foes at 100 (all from the same research page, single-frame counts). Lines 2 to 4 are march minutes 4 to 16, so they belong in the Halls of Torment 5-minute band. Today's rows aim at 25 to 49, 32 to 49 and 36 to 57 nearby: the top of that band or above it. |
| Time to death, fresh level-1 hero (`-coldstart`) | battle clock at death | Redwater Gate, line 4: **30 s or more** (today about 20 s). Every Frost field on line 4 within 25% of the others. | Wave 1's clock is 25 s (`MarchWaves.Seconds`): a hero with no build should at least see the first wave out. Fields differ in look, not in rules (the owner removed field rules on 6 Dec), so one field must not be far deadlier than its neighbours. A real hero is about level 13 here; this is a pressure probe, not a play state. |
| Carried bot | win or loss per line, 10 seeds | wins: line 2 about 9 in 10, line 3 (Lord) about 7 in 10, line 4 about 8 in 10 | Inference from BUILD_DESIGN 7.3: in hour 1 most marches end on lines 3 to 5, so line 3 must bite and line 2 must not. |
| Battle length | battle clock | ordinary 3.5 to 4.5 min; Lord and elite may run longer | Owner, decisions 114 and 115: about 4 minutes. |

Levers, in this order, one at a time, re-measured after each:

1. **Where foes appear on Redwater Gate** (spawn and mark distance at that arena: `minSpawnDistance`,
   `averageSpawnDistance`, the far share). If the Gate kills in 20 s while its sister fields do not, the cause is the
   site, and the fix belongs to the site.
2. Wave 1 and wave 2 **density** on the line's row.
3. The row's health and damage factors.

Near enough is fine. No per-field rule, no grace timer, no hidden help for a weak hero.

---

## 8. The save list (lane 2 alone edits the save)

### 8.1 Version

`Campaign.SaveVersion` 7 → **8**, comment "The march: elite battles, eight runes, Storm." A fresh start: any file under 8
is renamed aside by the existing `ArchiveOldSaves` (never deleted) **[owner, decision 93]**. No migration.

### 8.2 Fields

| Lane | Field | Where | Meaning | Kept between marches? |
|---|---|---|---|---|
| 1 | `bool elite` | `MarchRun.Territory` (inside the checkpoint) | this territory is an elite battle | no (dealt per march) |
| 1 | `string runeId` | `MarchRun.Territory` | the rune this territory carries, or empty. Replaces `bool rune`. | no |
| 1 | `string captain` | `MarchRun.Territory` | the Captain's name on an elite territory | no |
| 2 | `List<string> runesOwned` | `Campaign.SaveData` | rune ids in the pouch or a socket. Replaces `runePouch`. | **yes** |
| 2 | `string[] runeSockets` | `Campaign.SaveData` | two rune ids or empty (the field exists; it now holds the new ids) | **yes** |
| 2 | removed: `runePouch`, `runeLordClaims`, `runeUnseen` | | | |
| 3 | `int knightLookIndex` | `Campaign.SaveData` (exists) | now "the look worn", for either hero | **yes** |
| 3 | `int lordWins` | `Campaign.SaveData` (exists) | Lord wins of this hero, all marches | **yes** |
| 4 | `int tier` | `Campaign.SaveData` | this march's tier: 1 Night, 2 Storm. Set when the march starts. | no |
| 4 | `bool stormOpen` | `Campaign.SaveData` | this hero has beaten the Regent | **yes** |

`MarchRun.Territory` sits in lane 1's file, so lane 2 types those three fields there in step 0 and lane 1 uses them.
After step 0, **nobody adds a saved field**; a lane that needs one asks the lead.

### 8.3 What a new march keeps

`Campaign.InheritKept(previous)` replaces `InheritMarchLooks` and the `keepRunes` branch of `StartMarch`. For the same
hero it copies: `runesOwned`, `runeSockets`, `lordWins`, `knightLookIndex`, `stormOpen`. Everything else is new: level,
cards, skills, Domain points, Sigil, the deal, `tier` (from the hero screen).

---

## 9. Who owns which file, and the calls between lanes

### 9.1 Ownership: one owner per shared file

A lane edits only its own files. New files belong to the lane that creates them.

| Lane | Owns |
|---|---|
| **1. Battles** | `Core/Scripts/March/MarchDeal.cs`, `MarchWaves.cs`, `MarchRun.cs` · new `March/MarchSpoils.cs`, `March/MarchReward.cs` · `Battle.cs`, `BattleArena.cs`, `BattleRules.cs`, `BattlePlaces.cs`, `BattlePlan.cs`, `HudBossFeed.cs` · `VariantRoster.cs` · `ReviewFlags.cs` · the march bots `AutoPilotPlayerMarch.cs`, `AutoPilotFieldPace.cs` |
| **2. Runes** | `Core/Scripts/Runes/*` (new `RuneHooks.cs`, `RuneEffects.cs`, its effect catalogue) · `UI/Scripts/GMRunesScreen*.cs` · `Campaign.cs`, `Carry.cs` (the save) · `Hero.cs`, `Enemy.cs`, `Forks.cs` (hook lines only) · `HeroBody.Sorcerer.cs` (staff glow) · `FxPool.cs` · `DomainRules.cs`, `Stats.cs` (rune points out; T4 numbers) |
| **3. Reward screen and looks** | new `UI/Scripts/GMRewardScreen*.cs` · `UI/Scripts/GMMarchMap.cs`, `GMMapWords.cs`, `GMDomainBanner.cs`, `GMDomainRank.cs`, `GMDomainLedger.cs` · `KnightLooks.cs`, `Editor/KnightLooksBuild.cs`, `HeroBody.KnightLooks.cs`, `HeroPreview.cs` · `UI/Scripts/GMHeroSelectScreen.cs` · `GM.cs` (hero-select flow, look messages) |
| **4. Storm and enemy weapons** | `Gear.cs`, `Progression.cs`, `ProgressionDebug.cs` · `Horde.cs` · `Core/Editor/GMVariants.cs`, `Core/Editor/GMCoreBuild.cs` · new `EnemyWeapons.cs` and its editor bake · `BattleSky.cs`, `BattleFieldLighting.cs`, new `StormWeather.cs` · `FX/Runtime/GMFxDrive*.cs` (weapon trims) |

Two traps: `MarchRun.cs` also holds parts of `GM`, `Campaign` and `Battle` (`FinishMarchBattle`, `CreditMarchPoints`,
`StartMarch`); they belong to lane 1 with the file, and lane 1 changes them only through the calls below.
And `MarchRun.Node.Province` already writes `kind = "Elite"` for **every** ordinary march battle **[code]**; the new
elite battle is `Territory.elite`, never that word.

### 9.2 The calls (all exist as stubs after step 0)

| Call | Owner | Used by | Meaning |
|---|---|---|---|
| `RuneBook.All` (the 8), `RuneBook.Find(id)`, `RuneBook.OfDomain(Domain)`, `RuneBook.ForLord(name)` | 2 | 1, 3 | Definitions: `Id, Domain, Name, Line, Lord, Icon`. |
| `RuneBook.Owns(id)`, `RuneBook.Grant(id)` (to the pouch; false if owned) | 2 | 1 | The deal asks `Owns`; a win calls `Grant`. |
| `RuneBook.Socketed(i)`, `RuneBook.Place(id, socket)` (socket −1 = pouch; the rune that was there goes to the pouch), `RuneBook.Has(id)` (socketed now) | 2 | 3, own | The reward screen and the RUNES page place; rune effects ask `Has`. |
| `RuneHooks.FoeHit(Enemy, amount)`, `RuneHooks.HeroHit(Hero, Enemy)`, `RuneHooks.SigilCast(Hero)` | 2 | own | Raised from one line each in `Enemy.Hurt`, `Hero.TakeHit`, `Hero.CastSigil`. Roll, flask, tick and kill use the `Forks` events. |
| `MarchSpoils.For(node)` → `{ kind (Ordinary, Elite, Lord, Keep), points, domain, runeId, captain, sigil }` | 1 | 3 | What a territory will give. |
| `MarchSpoils.Tag(node)`, `.BattleLine(node)`, `.SpoilsLines(node)`, `.DetailLine(node)` | 1 | 3 | The exact strings of 1.6 for the map plate. Lane 3 draws them; it types no spoils text. |
| `MarchReward` (filled in `FinishMarchBattle`): territory, kind, domain, points before and after, bonus crossed, first points in the Domain, `runeId` (already in the pouch) or "already owned", Sigil id and whether a choice is needed, look index newly owned or −1, Lord wins, banked cards | 1 | 3 | Everything the reward screen shows. The screen grants nothing. |
| `GMRewardScreen.Show(MarchReward, Action done)` | 3 | 1 | Replaces `marchMap.ShowTaken` and the 1.2 s wait. Step-0 stub: today's plate, then `done`. |
| `Battle.Named` (the living Captain or Lord, else null) | 1 | 4, HUD | Fire, the named bar, the bot. |
| `Campaign.LordWins`, `Campaign.RecordLordWin()` → the look index newly owned or −1 (it no longer puts the look on), `Campaign.WearLook(i)` | 2 | 1, 3 | Lane 1 calls `RecordLordWin` on a Lord win; lane 3 wears. |
| `Campaign.Tier`, `Campaign.StormOpen`, `Campaign.OpenStorm()` | 2 | 1, 3, 4 | Lane 3 sets `Tier` at march start; lane 1 calls `OpenStorm` on a Regent win; lane 4 reads `Tier` in `Gear.Tier`. |
| `Gear.EnemyTier >= 2` | 4 | 1 | "Is this Storm?" for the four elite battles, the captain in the last wave and the larger court. |

Merge order (the lead): lane 2, then 1, then 3, then 4. The retune (section 7) runs on the merged build.

---

## 10. Contact sheets

Rendered at the start; the owner picks while the lanes build. One sheet per group. Every sheet shows each candidate from
the battle camera (camera C, field light) and close, next to the 1.8 m figure, on the real ground of one arena.

| Group | Shows | The owner picks |
|---|---|---|
| `rune_effects` | 16: two per rune, on the Knight, with 10 skeletons round him (and each once on an empty field) | one per rune |
| `rune_icons` | 16: two per rune, on the pouch stone in the Domain colour, at pouch size and at reward-screen size, all eight side by side so shapes can be compared | one per rune |
| `enemy_weapons` | every candidate in its body's hand: battle camera, and a full-size hand close-up at rest and at the attack's contact frame; plus the Domain effects and the Storm edge on a weapon | keep or drop, per weapon |
| `captain_fire` | five fires on a Bone Captain's axe and an Ember Captain's blade, with the red rank trim on, in a crowd of 40 | one (or one plus the trail) |
| `storm_sky` | Cold Harrow and The Chained Ring, Night next to Storm, with each rain candidate and a lightning frame | the look, and the rain |

The list is the appendix at the end of this file, and the same list is in `docs/briefs/march_sheets.json` (90 entries, every path checked on disk 8 Dec).

---

## 11. Where the documents and the code disagree

| # | Conflict | What this brief does |
|---|---|---|
| 11.1 | **The Rune of the Ossuary has nothing to hook.** Its approved sentence is about picking up XP shards; the game has no XP shards, XP is credited on the kill (`Battle.cs`). The Bone 6-point bonus is also called "Ossuary" and also throws a bone shard. | Builds "Foes that die near you throw a bone shard at the nearest foe." Owner question 1. |
| 11.2 | BUILD_DESIGN 8.1 says runes are cleared at march start; the owner said on 7 Dec they are kept. The code keeps them only for the Sorcerer (`keepRunes: SorcererCombat.IsSorcerer`). | Kept for both heroes; the `keepRunes` path is deleted (2.2, 8.3). |
| 11.3 | Lords give no Domain points today (`CreditMarchPoints` skips `rune` nodes) and can grant two runes (`GrantFromLord` plus the march's Greater rune). The design says +3 points, his Sigil and his one rune. | 1.6. |
| 11.4 | Lord battles are two waves and a duel in code and on the map plate; `MarchRun.Waves(true)` is 2. | Three waves; the duel stays behind `-lordduel` until the Lord test is judged (1.7). |
| 11.5 | The task named `Core/Runes/`. The rune code is in `Assets/Gravemarch/Core/Scripts/Runes/`. | Paths here use the real folder. |
| 11.6 | `BuildData.DomainColour` is violet for Hex and bright red for Blood, and the RUNES page calls the Hex glow "violet". The owner's rules: no purple, red only for Lords and elites, Blood is dark wine. | The original brief uses brass on soot for Hex rune art and dark wine for Blood. In review R2 (2026-12-09), the owner chose the existing violet Hex weapon glow for Black Draught. |
| 11.7 | The Red Pact with the Blood Sigil (heals a fifth) costs almost nothing. | Built as written; measured; first lever is the cost (2.3). |
| 11.8 | Only two champion bodies are unused in the march (`GM_PaleChampion`, `GM_CinderTyrant`). The Frost and Blood Captains I picked (`GM_V_P16`, `GM_V_H20`) are also ordinary captain bodies on late lines. | Remove them from the ordinary captain pools, or fall back to two bodies with four names (1.4). Owner question 2. |
| 11.9 | The Lord must "stand above the crowd", but captain bodies were built near his height. Not measured (nothing was run). | Lord test check 1 measures it; a failure is reported, approved bodies are not rescaled (1.8). |
| 11.10 | Storm's unlock (`Gear.TierCleared`) sits in the gear file, which is switched off, and `Gear.Tier` reads only a launch argument. | `stormOpen` and `tier` move to the hero's save (5.1, 8.2). |
| 11.11 | The Pale Keep territory has `points = 3`, so its Spoils row would read "+3 Bone". | The Keep gives no points; its row is in 1.6. |
| 11.12 | BUILD_DESIGN 3.2 draws the reward on one page. A Lord win with points, bonus, Sigil choice, rune choice and look does not fit one page at 1280 × 720 without text under 24. | One window, up to three pages, in the owner's order (3.2). |
| 11.13 | `MarchRun.Node.Province` writes `kind = "Elite"` for every ordinary march battle. | The new elite battle is `Territory.elite`; that word is not reused (9.1). |
| 11.14 | The RUNES page hint names treasure chests and "the road"; chests and the road are gone. | New lines in 2.7. |

## 12. Questions for the owner (taste calls only)

1. **The Ossuary rune.** (A) "Foes that die near you throw a bone shard at the nearest foe." (no new system, works in last waves), or (B) build XP shard pickups so the approved sentence is true (a new system, about one round). And should the Bone 6-point bonus keep the name "Ossuary" next to a rune of the same name?
2. **The four Captains.** Four bodies and eight names as in 1.4 (two of the bodies leave the ordinary captain pools), or two bodies (one for the dead, one for the demons) with their names?
3. **The Hex rune glow.** Brass on soot for every Hex rune, on both heroes, instead of today's violet?

---


**Owner's answers (2026-12-08):**
1. Ossuary: **(A)** "Foes that die near you throw a bone shard at the nearest foe." No XP shards.
2. Captains: **four bodies**, eight names, as in 1.4.
3. Hex glow: **keep violet** (an owner exception, like the curse mark). **Blood runes make the hero's weapon burn with
   fire** instead of the dark-wine glow (owner, 8 Dec, clarified: this is the rune effect on the hero's weapon, not on
   enemies). Enemy weapons keep section 6.3 as written; demon enemies get no extra fire.

## Appendix: the contact-sheet list

```json
{
 "rune_effects": [
  {
   "id": "still_winter.a",
   "label": "Still Winter A: frost patch creeping out",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_frost_t2.prefab",
   "kind": "prefab",
   "attachTo": "ground",
   "notes": "Scaled 2 m to 5 m over 2 s while standing; fades in 0.3 s on the first step. Must not read as a closed ring."
  },
  {
   "id": "still_winter.b",
   "label": "Still Winter B: five uneven frost fingers",
   "assetPath": "Assets/Gravemarch/FX/Brushwork/FX_Brushwork_frozen_crust.prefab",
   "kind": "prefab",
   "attachTo": "ground",
   "notes": "Five instances laid outward at uneven angles and lengths, growing one after another."
  },
  {
   "id": "breaking_ice.a",
   "label": "Breaking Ice A: ice-chip burst on each frozen foe passed",
   "assetPath": "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Blue Impact.prefab",
   "kind": "prefab",
   "attachTo": "body",
   "notes": "At chest height of the foe. Check it is ice blue-white, not violet."
  },
  {
   "id": "breaking_ice.b",
   "label": "Breaking Ice B: small frost burst",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_frost.prefab",
   "kind": "prefab",
   "attachTo": "body",
   "notes": "Scale 0.5. One per foe, capped at 8 per roll."
  },
  {
   "id": "first_blow.a",
   "label": "First Blow A: soot-and-brass prick mark",
   "assetPath": "Assets/Hovl Studio/Sword slash VFX/Prefabs/Prick 1.prefab",
   "kind": "prefab",
   "attachTo": "body",
   "notes": "Tinted soot with a brass core. One per foe, on its first hit only. Scale 0.6."
  },
  {
   "id": "first_blow.b",
   "label": "First Blow B: short stab flash",
   "assetPath": "Assets/Synty/PolygonParticleFX/Prefabs/FX_SwordStab_01.prefab",
   "kind": "prefab",
   "attachTo": "body",
   "notes": "Brass tint. Fallback if Prick 1 reads like Marking Thrust."
  },
  {
   "id": "black_draught.a",
   "label": "Black Draught: violet hand flash",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_hex_cast.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Use the core flash at 0.65 scale on the weapon hand or staff head. The existing violet Hex glow fades at the end of the six-second window."
  },
  {
   "id": "red_pact.a",
   "label": "Red Pact A: wine thread from chest to the Sigil burst",
   "assetPath": "Assets/Gravemarch/FX/Step8/FX_Step8_ray_blood_primary.prefab",
   "kind": "prefab",
   "attachTo": "body",
   "notes": "The parked Blood Ray, thinned to 8 cm, 0.35 s. Dark wine, never red."
  },
  {
   "id": "red_pact.b",
   "label": "Red Pact B: wine flash at the chest",
   "assetPath": "Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_blood_cast_wine.prefab",
   "kind": "prefab",
   "attachTo": "body",
   "notes": "Plays at the chest on each paid cast."
  },
  {
   "id": "open_wound.a",
   "label": "Open Wound A: wine drip from the blade or staff head",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_bleed_drip.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "On the weapon's last third, only while below half life."
  },
  {
   "id": "open_wound.b",
   "label": "Open Wound B: Synty blood drip",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Blood_Drip_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Shipped colours only: drop it if it is bright red."
  },
  {
   "id": "marrow_crown.a",
   "label": "Marrow Crown A: six bone spikes in a rough crown",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_burst_t2.prefab",
   "kind": "prefab",
   "attachTo": "ground",
   "notes": "Six instances at 1.6 m, uneven heights, sink after 0.5 s. Not a ring: gaps between spikes."
  },
  {
   "id": "marrow_crown.b",
   "label": "Marrow Crown B: spike burst, ivory",
   "assetPath": "Assets/Hovl Studio/Sword slash VFX/Prefabs/Spikes attack.prefab",
   "kind": "prefab",
   "attachTo": "ground",
   "notes": "Ivory tint, half height, 0.4 s. Check it does not read as Headsman's Leap."
  },
  {
   "id": "ossuary.a",
   "label": "Ossuary A: thin bone needle",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_missile_bone.prefab",
   "kind": "prefab",
   "attachTo": "body",
   "notes": "Leaves the hero's chest toward the nearest foe. Thinner and faster than Bone Spray."
  },
  {
   "id": "ossuary.b",
   "label": "Ossuary B: ivory prick flown as a needle",
   "assetPath": "Assets/Hovl Studio/Sword slash VFX/Prefabs/Prick 4.prefab",
   "kind": "prefab",
   "attachTo": "body",
   "notes": "Ivory tint, flown 10 m in 0.25 s."
  }
 ],
 "rune_icons": [
  {
   "id": "still_winter.icon.a",
   "label": "Still Winter: ice crystal",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Elements/ICON_DarkFantasy_Element_Ice_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: crystal."
  },
  {
   "id": "still_winter.icon.b",
   "label": "Still Winter: hourglass",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Time_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: hourglass (standing still). Already used once in the UI; check where."
  },
  {
   "id": "breaking_ice.icon.a",
   "label": "Breaking Ice: broken shield",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_DefenseBroken_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: cracked plate."
  },
  {
   "id": "breaking_ice.icon.b",
   "label": "Breaking Ice: speed mark",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_SpeedUp_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: motion (the roll)."
  },
  {
   "id": "first_blow.icon.a",
   "label": "First Blow: target mark",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Targeted_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: reticle."
  },
  {
   "id": "first_blow.icon.b",
   "label": "First Blow: critical mark",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Critical_02_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: strike."
  },
  {
   "id": "black_draught.icon.a",
   "label": "Black Draught: potion",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Inventory/ICON_DarkFantasy_Inventory_Potions_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: bottle. Used once in the UI today; check it is not the flask icon."
  },
  {
   "id": "black_draught.icon.b",
   "label": "Black Draught: map potion",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Map/ICON_DarkFantasy_Map_Potions_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: bottle, heavier outline."
  },
  {
   "id": "red_pact.icon.a",
   "label": "Red Pact: heart",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Heart_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: heart (life spent)."
  },
  {
   "id": "red_pact.icon.b",
   "label": "Red Pact: vampiric",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Vampiric_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: fangs or drop."
  },
  {
   "id": "open_wound.icon.a",
   "label": "Open Wound: wound",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Wounded_02_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: cut."
  },
  {
   "id": "open_wound.icon.b",
   "label": "Open Wound: wound, other shape",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Wounded_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: cut."
  },
  {
   "id": "marrow_crown.icon.a",
   "label": "Marrow Crown: skull",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Skull_03_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: skull. Pick the one that reads as crowned."
  },
  {
   "id": "marrow_crown.icon.b",
   "label": "Marrow Crown: fortified",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Fortified_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: bulwark."
  },
  {
   "id": "ossuary.icon.a",
   "label": "Ossuary: XP mark",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_XP_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: star or shard."
  },
  {
   "id": "ossuary.icon.b",
   "label": "Ossuary: death's head",
   "assetPath": "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Status/ICON_DarkFantasy_Status_Dead_01_Clean.png",
   "kind": "sprite",
   "attachTo": "body",
   "notes": "Shape: skull and bones. Only if Marrow Crown does not take a skull."
  }
 ],
 "enemy_weapons": [
  {
   "id": "risen.1h.a",
   "label": "Risen Soldier, one hand: mace",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Mace_Medium_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Added to the bodies that hold a small sword or axe today."
  },
  {
   "id": "risen.1h.b",
   "label": "Risen Soldier, one hand: short sword",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_03.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "risen.1h.c",
   "label": "Risen Soldier, one hand: hatchet",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Axe_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Check length: must be a one-hand axe."
  },
  {
   "id": "runner.1h.a",
   "label": "Grave Runner, one hand: small knife",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Knife_Small_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "runner.1h.b",
   "label": "Grave Runner, one hand: long knife",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Knife_Large_02.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "runner.1h.c",
   "label": "Grave Runner, one hand: sickle",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sickle_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Already on Risen body V_P1; fine on a different type."
  },
  {
   "id": "guard.1h.a",
   "label": "Grave Guard, sword hand with shield: sword",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_05.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "guard.1h.b",
   "label": "Grave Guard, sword hand with shield: mace",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Mace_Medium_02.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "guard.shield.a",
   "label": "Grave Guard, shield arm",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Shield_03.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Shield face outward (round 9 fault: inverted shield)."
  },
  {
   "id": "guard.pole.a",
   "label": "Grave Guard, polearm: polearm",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Polearm_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Two-hand polearm row (halberd clips)."
  },
  {
   "id": "guard.pole.b",
   "label": "Grave Guard, polearm: spear",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Spear_03.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Point forward (round 9 fault: reversed spear)."
  },
  {
   "id": "guard.pole.c",
   "label": "Grave Guard, polearm: spear, other head",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Spear_05.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "behemoth.2h.a",
   "label": "Grave Behemoth, club hand: hammer",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Hammer_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Scale 1.25 like today's club."
  },
  {
   "id": "behemoth.2h.b",
   "label": "Grave Behemoth, club hand: mace",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Mace_02.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "behemoth.2h.c",
   "label": "Grave Behemoth, club hand: war hammer",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_WarHammer_Large_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "necro.staff.a",
   "label": "Necromancer, staff",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Staff_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Scale 0.5 like today's staffs."
  },
  {
   "id": "necro.staff.b",
   "label": "Necromancer, staff, other head",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Staff_04.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Check for a red or violet gem: drop it if so."
  },
  {
   "id": "captain.pale.a",
   "label": "Bone Captain, heavy: large axe",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Axe_Large_02.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Heavier than the troops' small axes. Carries fire."
  },
  {
   "id": "captain.pale.b",
   "label": "Bone Captain, heavy: large mace",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Mace_Large_02.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Carries fire."
  },
  {
   "id": "captain.pale.c",
   "label": "Bone Captain, polearm: halberd",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Halberd_02.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "For the halberd body V_P16. Carries fire."
  },
  {
   "id": "thrall.1h.a",
   "label": "Cinder Thrall, one hand: small knife",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Knife_Small_02.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "thrall.1h.b",
   "label": "Cinder Thrall, one hand: cleaver",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Cleaver_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "thrall.1h.c",
   "label": "Cinder Thrall, one hand: small axe",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Axe_Small_06.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "legionary.1h.a",
   "label": "Cinder Legionary, sword hand with shield: sword",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Medium_07.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "legionary.shield.a",
   "label": "Cinder Legionary, shield arm",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Shield_07.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Shield face outward."
  },
  {
   "id": "legionary.pole.a",
   "label": "Cinder Legionary, polearm: spear",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Spear_06.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Point forward."
  },
  {
   "id": "legionary.pole.b",
   "label": "Cinder Legionary, polearm: halberd",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Halberd_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "fiend.1h.a",
   "label": "Cinder Fiend, one hand: saw",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Saw_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Scale 1.2 like today's cleaver."
  },
  {
   "id": "fiend.1h.b",
   "label": "Cinder Fiend, one hand: axe",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Axe_01.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": ""
  },
  {
   "id": "fiend.1h.c",
   "label": "Cinder Fiend, one hand: large axe",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Axe_Large_05.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Only if it fits one hand at scale."
  },
  {
   "id": "witch.staff.a",
   "label": "Ash Witch, staff",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Staff_05.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Check for a red or violet gem."
  },
  {
   "id": "witch.staff.b",
   "label": "Ash Witch, staff, other head",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Staff_06.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Check for a red or violet gem."
  },
  {
   "id": "captain.host.a",
   "label": "Ember Captain, heavy: large sword",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_08.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Carries fire."
  },
  {
   "id": "captain.host.b",
   "label": "Ember Captain, heavy: war hammer",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_WarHammer_Large_02.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Carries fire."
  },
  {
   "id": "captain.host.c",
   "label": "Ember Captain, heavy: large axe",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Axe_Large_06.prefab",
   "kind": "mesh",
   "attachTo": "hand",
   "notes": "Carries fire."
  },
  {
   "id": "domain.frost.a",
   "label": "Frost fields, Grave Guard weapon: cold flame",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Fire_Blue_Small_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Scale 0.3 on the blade's last third. Must be blue-white, not violet."
  },
  {
   "id": "domain.frost.b",
   "label": "Frost fields, Grave Guard weapon: falling snow motes",
   "assetPath": "Assets/Synty/PolygonParticleFX/Prefabs/FX_Snow_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Scaled to 0.4 m, local space, a few flakes off the head."
  },
  {
   "id": "domain.hex.a",
   "label": "Hex fields, Cinder Legionary weapon: soot smoulder with brass sparks",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Embers_Small_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Brass-amber embers only; drop it if they are red."
  },
  {
   "id": "domain.hex.b",
   "label": "Hex fields, Cinder Legionary weapon: thin black thread",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Incense_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Black thread off the head. Dooming Blow uses it over a foe; on a weapon it is 0.3 m."
  },
  {
   "id": "domain.blood.a",
   "label": "Blood fields, Cinder Legionary weapon: wine drip",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Blood_Drip_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Shipped colours: only if it is dark wine."
  },
  {
   "id": "domain.blood.b",
   "label": "Blood fields, Cinder Legionary weapon: own wine drip",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_bleed_drip.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "If Open Wound takes this prefab, the enemy weapon takes the other."
  },
  {
   "id": "domain.bone.a",
   "label": "Bone fields, Grave Guard weapon: falling bone dust",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_FallingDust_Small_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Pale ivory dust off the head."
  },
  {
   "id": "domain.bone.b",
   "label": "Bone fields, Grave Guard weapon: bone chips",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_bone_chips.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Scale 0.3, loops every 2 s."
  },
  {
   "id": "storm.edge.a",
   "label": "Storm: cold blue-white edge on every enemy weapon",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_weapon_captain.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "The existing rank trim, as a new blue-white Storm variant (a copy; the rank trims keep their colours)."
  },
  {
   "id": "storm.edge.b",
   "label": "Storm: cold edge, other trim shape",
   "assetPath": "Assets/Gravemarch/FX/Sigil/FX_Sigil_trim_weapon_elite.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Same idea from the elite trim."
  }
 ],
 "captain_fire": [
  {
   "id": "fire.a",
   "label": "Captain fire A: small Synty fire",
   "assetPath": "Assets/Synty/PolygonParticleFX/Prefabs/FX_Fire_Small_03.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "On the blade or head, local space, scale 0.35."
  },
  {
   "id": "fire.b",
   "label": "Captain fire B: wild fire",
   "assetPath": "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Fire_Wild_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Scale 0.3."
  },
  {
   "id": "fire.c",
   "label": "Captain fire C: Toolkit real fire",
   "assetPath": "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Real Fire.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Scale 0.3; textured flame."
  },
  {
   "id": "fire.d",
   "label": "Captain fire D: Toolkit fire trail",
   "assetPath": "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Fire Trail.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Trails behind the swing; may be combined with A, B or C."
  },
  {
   "id": "fire.e",
   "label": "Captain fire E: Dark Fortress small fire",
   "assetPath": "Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Fire_Small_01.prefab",
   "kind": "prefab",
   "attachTo": "hand",
   "notes": "Scale 0.35."
  }
 ],
 "storm_sky": [
  {
   "id": "rain.a",
   "label": "Rain A: Dark Fantasy rain",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Rain_01.prefab",
   "kind": "prefab",
   "attachTo": "sky",
   "notes": "Follows the camera."
  },
  {
   "id": "rain.b",
   "label": "Rain B: Nature Biomes rain",
   "assetPath": "Assets/Synty/PNB_Core/Prefabs/FX_Rain_01.prefab",
   "kind": "prefab",
   "attachTo": "sky",
   "notes": "Follows the camera."
  },
  {
   "id": "rain.c",
   "label": "Rain C: Particle FX rain",
   "assetPath": "Assets/Synty/PolygonParticleFX/Prefabs/FX_Rain_01.prefab",
   "kind": "prefab",
   "attachTo": "sky",
   "notes": "Follows the camera."
  },
  {
   "id": "rain.splash.a",
   "label": "Rain splashes on the ground",
   "assetPath": "Assets/Synty/PNB_Core/Prefabs/FX_Rain_Splash_01.prefab",
   "kind": "prefab",
   "attachTo": "ground",
   "notes": "Within 15 m of the hero only."
  },
  {
   "id": "rain.splash.b",
   "label": "Rain with ground collision",
   "assetPath": "Assets/Synty/PolygonParticleFX/Prefabs/FX_Rain_Collision_01.prefab",
   "kind": "prefab",
   "attachTo": "ground",
   "notes": "Alternative to the splash prefab."
  },
  {
   "id": "lightning.a",
   "label": "Far lightning",
   "assetPath": "Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Lightning_Background_01.prefab",
   "kind": "prefab",
   "attachTo": "sky",
   "notes": "Beyond the arena edge, one flash every 8 to 20 s, never over the fight floor."
  },
  {
   "id": "sky.coldharrow",
   "label": "Storm sky on Cold Harrow (undead field)",
   "assetPath": "Assets/Gravemarch/World/Generated/BattleSky_ColdHarrow.mat",
   "kind": "material",
   "attachTo": "sky",
   "notes": "Rendered Night next to Storm: the same sky darkened and more saturated."
  },
  {
   "id": "sky.chainedring",
   "label": "Storm sky on The Chained Ring (demon field)",
   "assetPath": "Assets/Gravemarch/World/Generated/A53_ChainedRing_Sky.mat",
   "kind": "material",
   "attachTo": "sky",
   "notes": "Rendered Night next to Storm."
  }
 ]
}
```
