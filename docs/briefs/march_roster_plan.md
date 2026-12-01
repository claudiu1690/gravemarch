# The march roster: which enemies come when (Fable, 2026-12-01)

**Design only.** Replaces the type roll in `MarchWaves.MarchEnemyKind()` (forced runner / archer / guard / captain /
elite by spawn index, then a roll that can give anything in wave 1). Wave counts, densities, kill targets, timings,
health and damage per step stay as they are in `MarchWaves.Steps`. Steps are numbered 1–9 here (code `Stage` 0–8).
Shares are start values; near misses are fine.

Owner's rule, firm: **battle 1 has two enemy types. Waves 1–2 are skeletons only. Waves 3–4 are skeletons plus one
other type.** Variety is added step by step after that.

Noted for Codex, not designed here: leftovers die at the end of the battle, not at the end of each wave.

## 1. The types (all exist today)

| Role | Pale Court | Cinder Host | What the player reads |
|---|---|---|---|
| Basic | **Risen Soldier** (`kHorde`, skeleton species) | **Cinder Thrall** (`CH_Thrall_A/B`) | the crowd |
| Fast | **Grave Runner** (`PaleRunner`) | **Ember Runner** (`CH_Runner`) | small, quick, dies in one hit |
| Ranged | **Grave Ranger** (`SkeletonArcherRanger`) | **Cinder Hurler** (`CinderHurler`) | stands back and shoots |
| Armoured | **Grave Guard** (`GraveGuard`, 3× soldier health) | **Cinder Legionary** (`CinderLegionary`) | takes several hits, holds a line |
| Second line type | **Grave Wraith** (`Wraith`: ranged, hits harder) | **Gargoyle** (`CH_Gargoyle`: tough melee) | Pale: a caster at range. Host: a winged bruiser |
| Brute | **Grave Behemoth** (`kHeavy`, `Behemoth`) | **Cinder Fiend** (`CH_Fiend`) | big, slow, not staggered by light hits |
| Captain | **Bone Captain** (`BoneCaptain`) | **Ember Captain** (`EmberCaptain`) | tall, halberd, long tell |
| Elite caster | **Necromancer** (`NecromancerStaff`, raises soldiers) | **Ash Witch** (`AshWitch`) | kill it first |
| Giant | **Tomb-bearer** (`TombBearer`, 7× brute health) | **Slag Golem** (`CH_Golem`) | one per battle, the wave-4 arrival |
| Court only | **The Warden** (`PaleWarden`), **The Champion** (`PaleChampion`), **Banner-bearer** | not used in the march: `CinderWarden`, `CinderTyrant` | see §4 |

Three clean-ups so that one name is always one body:
- Pale Court: the march uses `kHeavy` as the Grave Behemoth and the Tomb-bearer as the giant. The oversized
  `aBehemoth` (same model, same name, 8× health) is not used.
- Cinder Host: the march does not use `kHeavy` ("Cinder Brute"), because it picks the gargoyle or the fiend body at
  random. The Gargoyle and the Cinder Fiend are two types. Today the Gargoyle's model list also holds `CH_Fiend`
  (and the Fiend's holds `CH_Gargoyle`); in the march each uses its own model only.
- The Host has no second ranged type. That is fine: the Host is the melee-heavy army, the Court is the one that
  shoots. It makes the two factions feel different.

## 2. The debut rule (one rule for both factions and every path)

Each faction has a **ladder**: its types in a fixed order, each with an earliest step. The game remembers which types
the player has **met** in this run.

1. **Wave 1 never shows a new type.** It uses only types the player has met from this faction. If none are met, it is
   the basic type alone.
2. **From wave 2, each wave may introduce one new type**: the next unmet type on the ladder whose earliest step has
   come. At most three in one battle (waves 2, 3 and 4).
3. **Battle 1 is the exception**, by the owner's rule: no new type in wave 2. The only debut is in wave 3.
4. **Lord steps** (two guard waves): guard wave 1 follows rule 1. Guard wave 2 brings **the Lord's court** (§4),
   whether its types are met or not. No other debuts on a Lord step.
5. **The Pale Keep** uses the whole Pale ladder, met or not. Its only showcases are the Banner-bearers and the Champion.
6. Never in wave 1 of any battle: captains, elite casters, giants.

Why a ladder and not a table per step: steps 2–7 fork, so two players reach step 5 having met different things. The
ladder gives every player "a new enemy" in every battle, in the same teaching order, and never dumps five unknown
types at once.

## 3. How a new type is shown

- **It opens its wave alone.** The first group of the debut wave is only the new type. No other group is marked for
  3 seconds after it.
- **In view.** That group's marks are placed on screen, in front of the hero or on a visible flank. Ranged types are
  placed at their own range (11–14 m), in view, so the first shot is seen coming.
- **Group size by role:** fast 5 · ranged 4 · armoured 4 in a line · wraith 3 · gargoyle 3 · brute 2 · captain 1
  with 4 basics behind him · elite caster 1 · giant 1.
- **A name line.** The existing banner line, 1.5 s, no pause, name only: "GRAVE RUNNERS". Once per type per run.
  No rank numbers, no description.
- After the showcase group the type joins the mix at its normal share (§5).

## 4. The Lords' and the Regent's courts

The court arrives as one formation, as the opening group of guard wave 2, the same way as a debut.

| Step | Pale Court Lord | Cinder Host Lord |
|---|---|---|
| 3 (first Lord) | **4 Grave Guards** in a line | no Host Lord at step 3 (see `march_demon_fields.md`) |
| 6 (second Lord) | **1 Bone Captain + 4 Grave Guards** | **1 Ember Captain + 2 Cinder Fiends** at his sides |
| 8 (the last Lord) | **The Warden + 2 Bone Captains** | none: step 8 is Pale Court |
| 9 (the Pale Keep) | court waves 1–3: **a Banner-bearer with 4 Grave Guards** each (as today). Court wave 3 adds **the Champion** | |

The court's types count as met afterwards and join later battles at their normal share. The Warden and the Champion
never join ordinary waves.

Champion at the Keep: give him 40% of this step's Lord health, not the wave multiplier on his own 3200. If court
wave 3 runs past 75 s in a test, swap him for a Tomb-bearer.

Not used in the march: `CinderWarden` and `CinderTyrant` (no Host step is late enough to earn them, and the Tyrant's
health would stall a 60 s wave). They stay for the campaign.

## 5. The mix

Shares are of the bodies spawned in a wave. The basic type fills what is left and is **never under 50%** (40% at the
Keep).

| Type | Share once met | Limits |
|---|---|---|
| Fast | 20% (25% in wave 4) | |
| Ranged (Ranger + Wraith, or Hurler) | 12% together; Ranger : Wraith = 2 : 1 | at most 6 alive |
| Armoured | 12% | |
| Gargoyle (Host) | 8% | comes in threes |
| Brute | 6% | at most 3 alive |
| Captain | 1 per wave from wave 3 | at most 1 alive (2 on steps 8–9) |
| Elite caster | 1 per wave from wave 3 | at most 1 alive (2 at the Keep) |
| Giant | 1, in wave 4 only | 1 per battle |

- **Wave 1 of any battle from step 2:** met types only, basic at least 70%, and rule 6.
- **Debut wave:** the showcase group, then roughly **80% the mix so far / 20% the new type** (10% for a ranged
  type; 1 body for captain, caster, giant).
- **The waves after:** the table above.
- Summoned soldiers (Necromancer, Ash Witch) are basics and stay outside these shares, as today.

## 6. Pale Court: the road if every step is Pale

**Bold = first appearance.** Shares are basic / the rest.

| Step | Wave 1 | Wave 2 | Wave 3 | Wave 4 |
|---|---|---|---|---|
| 1 Battle | Soldier 100% | Soldier 100% | **Grave Runner**: 5 alone, then Soldier 80 / Runner 20 | Soldier 70 / Runner 30 |
| 2 Battle | Soldier 75 / Runner 25 | **Grave Ranger**: 4 alone, then Soldier 70 / Runner 20 / Ranger 10 | Soldier 68 / Runner 20 / Ranger 12 | Soldier 63 / Runner 25 / Ranger 12 |
| 3 Lord | Soldier 68 / Runner 20 / Ranger 12 | Court: **4 Grave Guards**, then the same mix + Guard 12 | the duel | |
| 4 Battle | Soldier 70 / Runner 15 / Ranger 8 / Guard 7 | **Grave Wraith**: 3 alone, then Soldier 56 / Runner 20 / Ranged 12 / Guard 12 | same | Runner up to 25 |
| 5 Battle | Soldier 70 / the four met types 30 | **Grave Behemoth**: 2 alone, then Soldier 50 / Runner 20 / Ranged 12 / Guard 12 / Behemoth 6 | same | Runner up to 25, Soldier 50 at least |
| 6 Lord | the step-5 mix | Court: **Bone Captain** + 4 Guards, then the mix | the duel | |
| 7 Battle | the step-5 mix, Soldier 70 | **Necromancer**: 1 alone, then the mix | the mix + 1 Captain + 1 Necromancer | the mix + 1 Captain + 1 Necromancer + **Tomb-bearer** (1, opens the wave) |
| 8 Lord | the mix, Soldier 70 | Court: **The Warden** + 2 Bone Captains, then the mix + 1 Necromancer | the duel | |
| 9 Keep | court wave 1: the mix + **Banner-bearer** and his 4 Guards | court wave 2: the same + 1 Captain + 1 Necromancer | court wave 3: the same + **the Champion**, then the Regent | |

One new enemy at every step: Runner, Ranger, Guard, Wraith, Behemoth, Captain, Necromancer and Tomb-bearer, Warden,
Champion.

Pale ladder for the rule in §2 (type: earliest step): Runner 1 · Ranger 2 · Wraith 4 · Behemoth 5 · Necromancer 7 ·
Tomb-bearer 7 (wave 4 only). Guard, Captain and Warden are met through the courts at steps 3, 6 and 8. A player who
skipped a Pale Lord meets the Guard or the Captain as a normal debut at the next Pale battle (Guard from step 4,
Captain from step 7).

## 7. Cinder Host: by meeting, not by step

The Host can be met at steps 2, 4, 6 (Lord) and 7, at most four times in a run. Because it is met less often, **a Host
battle introduces two or three types**, not one.

Host ladder (type: earliest step): Ember Runner 2 · Cinder Hurler 2 · Cinder Legionary 4 · Gargoyle 4 · Ash Witch 7 ·
Slag Golem 7 (wave 4 only). The Ember Captain and the Cinder Fiend are met through Sanguis' court at step 6; without
it, the Fiend is a normal debut from step 7 and the Captain is not seen.

**The first Host battle is the same lesson at any step: thralls alone, then one new type per wave.** Only health,
damage and density come from the step.

| Host battle | Wave 1 | Wave 2 | Wave 3 | Wave 4 |
|---|---|---|---|---|
| First meeting, at step 2 | Thrall 100% | **Ember Runner**: 5 alone, then Thrall 80 / Runner 20 | **Cinder Hurler**: 4 alone, then Thrall 68 / Runner 20 / Hurler 12 | Thrall 63 / Runner 25 / Hurler 12 |
| First meeting, at step 4 or 7 | Thrall 100% | **Ember Runner**, as above | **Cinder Hurler**, as above | **Cinder Legionary**: 4 in a line, then Thrall 56 / Runner 20 / Hurler 12 / Legionary 12 |
| Step 4, met at step 2 | Thrall 70 / Runner 20 / Hurler 10 | **Cinder Legionary**: 4 in a line, then the mix + Legionary 12 | **Gargoyle**: 3 alone, then the mix + Gargoyle 8 | Thrall 50 at least, Runner 25 |
| Step 6 Lord, Host met before | met types, Thrall 70 | Court: **Ember Captain + 2 Cinder Fiends**, then the mix | the duel | |
| Step 6 Lord, first meeting | Thrall 100% | Court: **Ember Captain + 2 Cinder Fiends**, then Thrall 100% | the duel | |
| Step 7, on the full Host path (2, 4, 6) | met types, Thrall 70 | **Ash Witch**: 1 alone, then the mix | the mix + 1 Captain + 1 Witch | the mix + 1 Captain + 1 Witch + **Slag Golem** (1, opens the wave) |
| Step 7, met only at step 6 | Thrall 94 / Fiend 6 | **Ember Runner** | **Cinder Hurler** | **Cinder Legionary** |
| Step 7, met only at step 4 | Thrall 56 / Runner 20 / Hurler 12 / Legionary 12 | **Gargoyle** | **Ash Witch** | **Slag Golem** |

Any other path follows §2 and gives the same kind of row.

## 8. Coming back to the Pale Court after Host steps

The same rule catches the player up, one type per wave. Example: steps 1 (Pale), 2 and 4 (Host), 3 (Pale Lord), then
step 5 (Pale). Met: Soldier, Runner, Guard. Step 5 runs: wave 1 Soldier 70 / Runner 20 / Guard 10 · wave 2
**Grave Ranger** · wave 3 **Grave Wraith** · wave 4 **Grave Behemoth**.

## 9. Checks for the first test

- Battle 1, all four waves: only Risen Soldiers before wave 3; only Soldiers and Grave Runners after. Nothing else,
  including summons and forced spawns.
- No battle shows a type in wave 1 that the player has not met.
- Every battle (Lord steps through the court) shows at least one first appearance while unmet types remain.
- The showcase group is on screen when it rises, in a player build, on both a Pale and a Host field.
- A first Host battle at step 7 is still a fight: if the bot clears its waves more than 20% faster than a Pale
  step 7, raise the Host's density there, not its roster.
