# Impact and Domains (Fable, 2026-12-11)

Design only. No code, scene, asset, save or build was touched. You review it; after your answers it becomes
build briefs.

How to read it:

- **Today** = what the code does now (read on 2026-12-11, branch round37, not run). **New** = the proposal.
- **(P)** = a starting number of mine; the sandbox and the bot tune it. **Inference** = my reasoning, not a
  measured or sourced fact.
- Sources are listed at the end of each section. Where I could not find a source today I say "from play
  memory".

**The short version**

| # | Your note | What I found | Proposal |
|---|---|---|---|
| A | "grave quake needs a screen shake.. most skills have no impact" | You are right. Grave Quake has no shake and no hit-stop at all. Of the Knight's 10 Domain skills only 2 shake (Rime Stomp, Headsman's Leap) and **none** freeze on contact: the hit-stop code for skills exists but is never switched on. Of the Sorcerer's 13 skills 2 shake. The shakes that do exist move the picture only about 5 pixels in the battle camera (my estimate). | Three weights of skill. Heavy slams get a real shake, a short freeze on contact and a camera punch. Fast skills get none. One budget in the camera so a full build cannot shake all the time. A shake slider in Options. |
| B | "which battle is the first hex / blood battle? .. how will I get paths of blood / hex skills" | Hex cards cannot appear before battle 2, Frost before 6, Blood before 8, because cards follow the map row. And with five skills nothing lets you push the one you want: a model of the dealing rules puts a Hex skill's PATH at battle 8. | **Second version (the first was rejected).** Early territories show a skill in their spoils: battle 1 offers one Hex, one Frost and one Blood skill, rows 2 and 4 show a Domain per territory. On the map you name one skill to **train**; in the next battle one card of every hand is for it. PATH at battle 3 or 4. The map and the 14 battles do not change. |

---

# A. Impact

## A1. What the code does today

`CameraRig.Shake(level, source, range, amount)` has three levels. The skill callers:

| Fact (from the code) | What it means |
|---|---|
| `Techniques.ShakeContact` is called by two skills only: `Stomp` (Techniques.Frost.cs 404) and `Landing` (Techniques.HexBlood.cs 246). Both were added in review R1 on 9 Dec. | 8 of the Knight's 10 Domain skills never shake. |
| `QuakeCast` (Techniques.BoneCry.cs 257) plays sound, the ground crack, the bone burst and dust on foes, staggers for 0.5 s and makes foes Brittle. It calls no shake, no hit-stop, no knock. Its aftershocks (`QuakeEcho`) the same. | Grave Quake is the heaviest-looking Bone skill and the camera does not react to it. |
| `Blow.Hold` and `Hero.HoldTechniqueContact` (Techniques.cs 467 to 478, HeroTechniques.cs 40) freeze the hero and the struck foes for a moment. `heldFoes` is never created and `Hold` is never called. | **No Knight Domain skill has hit-stop.** The part is built and unplugged. |
| Weapon swings do have it: every weapon move has its own `hitStop` (0.035 to 0.15 s) and the heavy moves shake (mace finisher level 2, mace slam level 3). `Weapons.cs`, `Hero.cs` 1175 to 1269. | The plain weapon attack hits harder than the skills you level up for. That is backwards. |
| Sorcerer: shake at Glacier Heart's burst (level 1) and Red Tide (level 2, plus a 0.07 s freeze when 3 or more foes are thrown). `SorcererCombat.Effects.cs` 120, 674 to 677. Witchfall, a bolt from the sky at 4× damage, has nothing. | 11 of 13 Sorcerer skills never shake. |
| The hero takes a level-1 shake on **every** hit received (`Hero.cs` 1602). Nothing limits how often shakes arrive; the only limit is that the stored shake cannot pass 1.0. | There is no budget. In a crowd the small shake from being hit is the most frequent shake in the game. |
| `CameraRig.ReduceMotion` and `ShakeScale` exist as fields. I searched all of `Assets/` and found nothing that sets either one. | The switch exists in code; I could not find it in the Options screen. To verify by the lead. |

**Why the existing shakes feel like nothing (inference from the rig's numbers, not measured).** The battle camera
sits 14 to 18 m from the hero at 58° field of view, so one metre at the hero is about 60 pixels at 1080p.

| Level | What the rig adds | On screen, about |
|---|---|---|
| 1 | 3 cm push, almost no noise | 2 px |
| 2 | 7 cm push, 2 cm noise, 0.1° turn | 5 to 6 px |
| 3 | 15 cm push, 8 cm noise, 0.4° turn | 15 to 20 px |

Two more reasons. The push goes "away from the source". When the source is at the hero's feet, away is straight
back along the camera's own line of sight, and the eye hardly sees a camera moving along its own view. And the
amounts are in metres, so the same shake reads smaller the further the camera is zoomed out.

## A2. How the proven games tune it

| Principle | Where it comes from |
|---|---|
| **Add feedback in layers, and scale it to the hit.** Hit reaction on the foe, knockback, a brief freeze, then screen shake, each sized to the blow. | Jan Willem Nijman (Vlambeer), "The art of screenshake", 2013: he builds a shooter and adds these one at a time. |
| **Small hits should barely shake.** Store shake as a value from 0 to 1, let hits add to it, let it drain, and use its square for the motion. | Squirrel Eiserloh, GDC 2016 camera talk. Our rig already works this way (`trauma`, squared, drains 1.6 a second). |
| **Shake is for select attacks, not all of them.** | Diablo IV has a "Screen Shake Effects" setting; a settings guide describes it as shake "for select attacks and abilities" (2023). Brotato's setting is described as covering "powerful hits, boss attacks, or certain item activations" (community guide, checked 2026-12-11). |
| **Hits follow the direction of the blow and land on the frame the effect lands.** | Blizzard's Diablo IV combat notes: area and melee damage is spread over the frames of the visual instead of one frame, and hit effects on monsters flow with the direction of the attack (repost of the developer notes). |
| **The player can turn it down.** | Diablo IV (toggle, above). Path of Exile has a screen shake option (forum reply; a 2020 community wiki lists it under UI). Last Epoch has one too: players filed a bug when shake ignored it (forum, bug report). |
| **In a horde game the crowd must stay readable.** | Vampire Survivors lets you turn off flashing effects, and players still complain that late-run effects hide the screen (accessibility review; Steam forum). |

From play memory, no source found today: Hades freezes briefly on heavy hits and keeps shake for big blows;
Vampire Survivors, Brotato and Halls of Torment do not shake the screen for ordinary kills; Last Epoch and Path
of Exile slams (Earthquake-type skills) shake, fast attacks do not. I searched for a developer statement on hit-stop
in Hades and Diablo IV and found none, so no numbers are taken from them.

## A3. The rules (new)

**Three weights.** Every skill gets one.

| Weight | Which skills | Screen shake | Freeze on contact (hero and the foes hit) | Camera | Foes |
|---|---|---|---|---|---|
| **Heavy** | A slam or a blast on a cooldown of 7 s or more that hits an area | level 3 | 0.08 to 0.10 s (P) | zoom punch 0.4 m (P), `Punch` | stagger or throw, already there |
| **Medium** | One strong blow, a kick, a burst; cooldown 5 s or more | level 2 | 0.05 to 0.09 s (P) | none | stagger or knock, already there |
| **Light** | Anything on 4.5 s or less, anything with several hits, projectiles, beams, zones, orbiting things, anything fed by kills | **none** | 0.03 s at most, or none | none | flinch, knock, hit effect |

**The budget.** One gate inside `CameraRig`, so no skill can get round it.

| Rule | Number (P) |
|---|---|
| Kills never shake. Ticks of zones, bleeds, beams and orbiting stones never shake. | already true; now written down |
| Level 3 from the hero's skills | at most one every 1.5 s |
| Level 2 from the hero's skills | at most one every 0.5 s |
| A shake that arrives inside the window | plays one level lower at half strength; a level 1 inside the window is dropped |
| Repeats inside one cast (Grave Quake's aftershocks, Witchfall's extra bolts, the Bone Sigil's pulses) | the first at full, the rest one level lower |
| Shake from being hit | at most one every 0.6 s (today: every hit) |
| Skill shake cannot push the stored shake above | 0.6 (one level 3). Only Lords, the Regent and the hero's Sigil stack higher. |
| Freeze on contact | only when at least one foe is hit; never longer than 0.10 s; at most one every 0.3 s; it freezes the hero's and the foes' animation only, never the game clock, and never blocks moving or rolling |

Check on the worst case: a late Knight with Grave Quake, Rime Stomp, Headsman's Leap and Shatterblow at 30%
cooldown reduction casts about 0.7 heavy or medium slams a second. With the budget that is at most 6 or 7 big
shakes in 10 s, each about a third of a second (inference; test A-T3 measures it).

**Three changes to the shake itself.**

| # | Today | New |
|---|---|---|
| S1 | The push goes away from the source, which for a slam at the hero's feet is along the view. | A slam jolts the picture **down and back up** on screen. A swing or a kick pushes it **along the blow**. |
| S2 | Amounts are in metres. | Amounts scale with camera distance, so a level 2 reads the same zoomed in and zoomed out. |
| S3 | Level 1, 2, 3 are about 2, 5, 17 px. | Targets at 1080p: about **4, 10 and 24 px** at the peak, lasting about 0.15, 0.25 and 0.4 s (P). You judge them in the sandbox by eye; these are only where I would start. |

**Options.** A "Screen shake" slider, 0 to 100%, driving `ShakeScale`, and the "Reduce motion" switch driving
`ReduceMotion` (no shake, no punch, no freeze). If the switch is already on the Options screen the lead keeps it
and only the slider is new.

## A4. The table: every hero skill

"cd" is the cooldown before upgrades. Shake is written as level × strength. Empty "Today" cells mean the code
does nothing there.

### Knight

| Skill (Domain, cd) | Today: shake | Today: freeze | Today: foes | Weight | New: shake | New: freeze | New: other |
|---|---|---|---|---|---|---|---|
| Weapon Attack | by move: none on light swings, 2 on the mace finisher, 3 on the mace slam, 1 on a greatsword swing that hits 3 | 0.035 to 0.15 s by move | knock 1.2 to 1.6 m, stagger | (has it) | no change | no change | It goes through the same budget. |
| **Grave Quake** (Bone, 7 s) | **none** | **none** | stagger 0.5 s, Brittle | **Heavy** | **3 × 1.0, down-jolt, on the frame the weapon meets the ground** (inside `AtWeaponContact`, where the crack is spawned) | 0.09 s | Zoom punch 0.4 m. Aftershock Path: each later shock 2 × 0.6. Bone garden Path: 3 on the planting, nothing on the garden's ticks. |
| Bonebreaker (Bone, 6 s) | none | none | thrown 2.6 units, stagger, Brittle | Medium | 2 × 0.8 along the kick, only if a foe is hit | 0.07 s | Nothing when the thrown foe lands (too frequent with the bowling Path). |
| Rime Sweep (Frost, 4.5 s) | none | none | knock 0.8, Chill | Light | none | 0.035 s if 3 or more foes are hit | |
| Shatterblow (Frost, 7 s) | none | none | 3× damage; a frozen foe shatters | Medium, Heavy on a shatter | 2 × 0.9 on the blow; **3 × 0.8 when a frozen foe shatters** (the reward moment) | 0.10 s (the longest in the kit; it is the biggest single blow) | |
| Rime Stomp (Frost, 8 s) | 2 × 0.85; 3 with a Path | none | stagger 0.3 s, Chill, nearest freeze | Heavy | keep the levels; down-jolt | 0.06 s | Zoom punch 0.3 m. |
| Marking Thrust (Hex, 5 s) | none | none | knock 0.6, Curse; Deep Mark pins | Light | none | 0.05 s on the hero and the first foe | A thrust should stick, not shake. |
| Headsman's Leap (Hex, 10 s) | 2 × 0.85; 3 with a Path | none | knock 1.2, stagger 0.4 s, Curse | Heavy | **3 × 0.8 from the start**, 3 × 1.0 with a Path; down-jolt | 0.08 s | Zoom punch 0.5 m on landing. |
| Dooming Blow (Hex, 6 s) | none | none | always crits, stagger 0.6 s, Curse | Medium, one target | 2 × 0.6 | 0.09 s on the hero and the target | One foe, one crit: the freeze carries it, not the shake. |
| Rending Flurry (Blood, 4.5 s) | none | none | 3 cuts, Bleed | Light | none | 0.04 s on the last cut only | |
| War Cry (Blood, 14 s) | none | none | stagger 0.3 s | Medium, rare | 2 × 0.7 as the roar goes out | none | A short widen of the view (`Kick`, +2°) (P). |
| Red Harvest (Blood, fed by kills) | none | none | spin, Bleed, heal | Light | **none** (kill-fed: the "100 kills" rule) | 0.03 s once per spin | |
| Bulwark (no Domain, 8 s) | 1 when the ward breaks | none | knock 2, stagger | Medium | 2 × 0.7 on the break | none | Level 1 is not visible; this is a rare event. |
| Grave Circle (Hex, 5 s pulse) | none | none | pulse throws | Light | none | none | |
| Crimson Aegis (Blood, when full) | none | none | burst knock 1.2, Bleed | Medium, rare | 2 × 0.6 on the burst | none | |
| Lord's Sigil | 2 (Iron 3); Bone 1, 1, 1, 2 | none | by Sigil | (has it) | no change | none | Allowed above the skill ceiling. |

### Sorcerer

| Skill (Domain, cd) | Today: shake | Today: freeze | Today: foes | Weight | New: shake | New: freeze | New: other |
|---|---|---|---|---|---|---|---|
| Staff Bolt (1 s) | none | none | pierce | Light | none | none | |
| Marrow Shards (Bone, 1 s) | none | none | Brittle | Light | none | none | |
| Grave Spikes (Bone, 5 s and on every roll) | none | none | knock 1.2, Brittle | Light (it fires on every roll) | none | none | |
| Charnel Skull (Bone, 6 s) | none | none | 5 bounces, Brittle | Light | none | 0.03 s on the foe at each bounce | |
| Rime Lance (Frost, 2.5 s) | none | none | pierce, Chill | Light | none | none | Winter's Spear nova: not surveyed, see below. |
| Hoarfrost Field (Frost, 6 s) | none | none | zone, Chill | Light | none | none | |
| Glacier Heart (Frost, 9 s) | 1 at the burst | none | Chill | Medium | 2 × 0.8 at the burst | 0.05 s on foes in the burst | |
| Witchmark (Hex, 3 s) | none | none | Curse, jumps on death | Light | none | none | |
| **Witchfall** (Hex, 8 s) | **none** | **none** | 4× damage, double on a Cursed foe | **Heavy** | **3 × 0.8 at the strike, down-jolt** | 0.08 s on the foe struck (the caster stands far off and does not freeze) | The Storm's own lightning is 2 × 0.5; the player's bolt must hit harder than the weather. Extra bolts one level lower. |
| Withering Glyph (Hex, 7 s) | none | none | Curse, slow | Medium | 2 × 0.5 when a glyph goes off | none | Several glyphs: the budget thins them. |
| Bloodstones (Blood, orbit) | none | none | Bleed, heal | Light | none | none | |
| Blood Ray (Blood, 6 s) | none | none | beam, Bleed | Light | none | none | |
| Red Tide (Blood, 10 s) | 2 | 0.07 s if 3 or more are thrown | thrown 2.5 to 5.5 m, Bleed | Heavy | **3 × 0.8** | keep | Zoom punch 0.4 m. It is the Sorcerer's slam. |

Not surveyed: the two evolutions (Winter's Spear's nova, Bolt Storm) and each Path's own extra hits beyond the
ones named above. They take the weight of their parent skill unless you say otherwise.

Effects: no new effect is asked for here. Every heavy skill already has its ground effect and its dust on foes.
If, with the shake in, a skill still reads weak, that skill goes to the VFX list as its own item; it is not made
bigger (your rule of 2 Dec).

## A5. Build size and tests

Two to three build rounds, then you look at it in the sandbox.

| Step | Files | Work |
|---|---|---|
| 1 | `Core/Camera/CameraRig.cs` | The budget, S1 to S3, receipts in the autotest log (the `[Shake]` line exists). |
| 2 | `Techniques*.cs`, `HeroTechniques.cs`, `Abilities.Wards.cs`, `SorcererCombat.Effects.cs` | One table of weight per skill; plug in the existing `Hold`; the calls from A4. |
| 3 | Options screen | Shake slider; check the Reduce motion switch. |

| # | Check | Pass |
|---|---|---|
| A-T1 | Sandbox, each skill cast alone, with and without skeletons, V key cycling the shake modes | Every row of A4 does what its row says. I launch the exe and press the keys myself. |
| A-T2 | Grave Quake at 60 fps, frame by frame | Shake, freeze and ground crack start on the same frame as the weapon touching the ground. |
| A-T3 | Late Knight build (Quake, Stomp, Leap, Shatterblow, 30% cooldown reduction), 60 s in a full wave, `[Shake]` log | No more than 7 level-3 shakes in any 10 s; picture shaken less than 20% of the time (P). |
| A-T4 | Same build, 200 kills | No shake line whose cause is a kill or a tick. |
| A-T5 | Freeze | Moving and rolling are never delayed by a freeze (input log). |
| A-T6 | Reduce motion on; slider at 0 | No shake, punch or freeze; at 0 no shake. |

Sources (A): [Nijman, The art of screenshake (video, 2013)](https://www.youtube.com/watch?v=AJdEqssNZ-U) ·
[Game Developer on the same talk](https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games) ·
[Eiserloh, camera math talk (Game Developer, talk 2016)](https://gamedeveloper.com/programming/video-sprucing-up-cameras-with-math) ·
[Diablo IV screen shake setting (Gfinity, 2023)](https://www.gfinityesports.com/article/diablo-4-turn-off-screen-shake) ·
[Blizzard, accessibility in Diablo IV (2023)](https://news.blizzard.com/en-us/article/23954932/combatting-demons-with-accessibility-in-diablo-iv) ·
[Diablo IV combat notes, repost](https://www.vhpg.com/diablo-4-combat-changes/) ·
[Brotato accessibility options (ludo.guide, community)](https://www.ludo.guide/guide/brotato/getting-started/controls-keybindings/accessibility-options) ·
[Path of Exile forum thread on the shake option](https://www.pathofexile.com/forum/view-thread/3638092) ·
[Last Epoch forum bug report](https://forum.lastepoch.com/t/screen-shake-happening-even-when-the-option-is-disabled/60321) ·
[Vampire Survivors accessibility review](https://www.familygamingdatabase.com/accessibility/Vampire+Survivors).
All checked 2026-12-11. The brain page "Game Feel and Juice" holds the first three.

---

# B. Domain skills reach the player too late (second version, 2026-12-11)

**The first version of this section was rejected.** What was in it and why it is dead:

| Was | Owner's word | Why it fails |
|---|---|---|
| D1 / D2: choose a Domain at hero select, start with 1 point and a first skill of it | "why would i ever choose bone since bone is the first 4 battles ???" | The map hands you Bone for free, so Bone is never the right pick. A choice with a dead option is not a choice. |
| D3: one card in every hand is for a skill you own | "what if i have 5 skills ???" | With five skills the card is for a random one of them. It does not push the skill you want. My model had assumed a player with one favourite and little else. |
| D0: remove the old three-Domain cut in the march | "not yet" | Not part of this design. Nothing below depends on it. See B7. |

This version answers two things: **(a)** getting a Hex, Frost or Blood skill early on any road, and **(b)** pushing
the one skill you choose to its PATH around battle 4 to 6, even when you hold five skills.

## B1. Why it happens (today)

**1. Cards follow the map row.** A new skill can be dealt only if its Domain has points or the territory you
attack belongs to it (`Build.CanLearn`, `GM.AllowedDomains`).

| Domain | First battle its cards can appear in | Your level then | Card hands already used (of 41) |
|---|---|---|---|
| Bone | 1 | 1 | 0 |
| Hex | 2 or 3 | 5 to 8 | 4 to 7 |
| Frost | 6 | 16 | 15 |
| Blood | 8 | 23 | 22 |

**2. Even when a Domain is open, the skill you want is one card among many.** A new skill has weight 1.5 while
you hold fewer than three skills and 0.8 after. Each upgrade card has 1.6 to 4.0, each passive 1.0.

**3. Nothing lets you say which skill you are building.** With five skills and the weapon attack there are six
upgrade cards competing for three places, next to passives and new skills.

**The model, redone for the player you described.** A small script that copies the dealing weights; 4,000 marches
per row. This time the player **collects skills up to five or six** (takes a new skill whenever one is offered),
wants **one chosen skill**, and takes every card for it that he is shown. It is a model, not the game; the bot
must measure the real thing.

| Chosen skill | Learnt, median | PATH chosen, median | PATH by the end of battle 4 | battle 5 | battle 6 |
|---|---|---|---|---|---|
| A Hex skill, Hex ground at battle 2 (today) | level 9, battle 3 | level 25, battle 8 | 9% | 18% | 34% |
| A Blood skill (today) | level 40, battle 14 | never | 0% | 0% | 0% |

The Hex row is your march: level 9, battle 3, one Hex skill, no upgrades. And it shows the second half of the
problem: with five skills, even a Hex skill learnt in battle 3 does not reach its PATH until battle 8.

## B2. How the proven games do these two jobs

**Job (a): getting the thing you want into your build.**

| Game | How | Source |
|---|---|---|
| **Hades** | Every door shows its reward before you walk through. A god's door ends in a choice of that god's boons. You steer by choosing the door. A god's keepsake, worn before a region, makes the next boon come from that god; keepsakes are swapped only between regions. | door guides; Hades wiki |
| **Slay the Spire** | After a fight: choose 1 of 3 cards, or skip. The reward is separate from the fight itself. | wiki, Card Rewards |
| **Brotato** | Six weapon slots. From play memory: to take a new weapon when full you sell or recycle one. | play memory |

**Job (b): deepening the one thing you chose.**

| Game | How | What it costs the player | Source |
|---|---|---|---|
| **Hades**, Pom of Power | Pick one of up to three of your boons to level up. | It is a door: you took it instead of another reward. | Hades wiki, Pom of Power |
| **Slay the Spire**, rest site | Upgrade a card of your choice. | You did not heal. | wiki, Rest Sites |
| **Monster Train**, merchants | Buy an upgrade for the unit or spell you choose. One refresh per merchant. | Gold, and the branch of track you took. | fan guide |
| **Brotato**, shop | **Lock** an item: it stays in the shop until you unlock it, free. **Reroll** the shop for materials; each reroll in a shop costs more. | Lock: one of four shop places. Reroll: materials. | Brotato wiki, Shop |
| **Vampire Survivors** | Reroll, Skip and Banish (remove an option for the rest of the run), each a small stock bought between runs. | Charges. | GamePur guide |

Two families. **Point at it** (keepsake, Pom, smith, lock): you name the thing and the game brings it. **Shake
the draw** (reroll, banish): you remove what you do not want and hope. The first is exact and costs a slot or an
alternative. The second needs a stock of charges and still depends on luck.

## B3. Job (a), getting in early: three options

| | **G1. A skill in the spoils** (my pick) | **G2. Second Domain on a territory** | **G3. Every Domain in the hands from battle 1** |
|---|---|---|---|
| What it is | Some territories' spoils include "a Blood skill" (or Hex, or Frost), shown on the map tag before you choose. Win there and you choose 1 of up to 3 skills of that Domain, or leave it. | Some territories open a second Domain's cards in that battle's hands, as the old conquest provinces did. | The row rule is deleted; any Domain's skills can be dealt in any hand. |
| Like | Hades god doors; Slay the Spire card reward | Old Gravemarch conquest map | Slay the Spire class pool |
| The 5-skill player who wants one Blood skill (model) | Has it the moment the battle is won: level 5 or level 8. | Blood open from battle 2: learnt at level 11 (median), and in more than 1 march in 10 never, because his slots fill first. | Learnt at level 6 (median), but 1 march in 10 not before battle 11 (from the first version's model, a player who does not grab every skill; the collector does worse). |
| What goes wrong | Six skills already: nothing can be taken (see B5). Up to five skills come without spending a card hand (see B6). | He still has to find the card. This is today's problem with a wider net. | Same, and the territory you attack stops mattering for skills. |
| Size | 2 build rounds | 1 to 2 | 1 |

**G1 in detail.**

| Battle | Map row | What the spoils add |
|---|---|---|
| 1 | 1 | **Choose a skill: one Hex, one Frost, one Blood.** Three cards, one from each. Or leave it. |
| 2 and 3 | 2 | Each of the three territories shows one Domain: "Hex skill", "Frost skill", "Blood skill", shuffled each march. You fight two of the three. |
| 6 and 7 | 4 | The same, shuffled again. |
| Lords, rows 5 to 8, the Keep | | Nothing new. Blood and Frost ground is native there. |

- **Why Bone is not an option here:** Bone skills are already in every early hand. The offer is only ever the
  three Domains the early map does not give you. No option is dead: which of the three you take is your build.
- **Is leaving it a real option?** Yes. A skill takes one of six slots for the whole march. A Bone player who
  wants his slots for Bone skills and Bulwark leaves it.
- **Does the map still matter?** More than now. In rows 2 and 4 the Domain on the tag is a reason to pick one
  territory over another, next to its field, its Captain and its rune. Points, Sigils and runes are unchanged.
- **Do runs differ?** Which skill of each Domain is shown at battle 1 changes every march, and so does which
  territory carries which Domain.
- **On screen.** Map tag, as it lists runes today: "+1 Bone · Blood skill". Reward screen: "CHOOSE A BLOOD
  SKILL", the existing card screen, with a labelled "Leave it" button. No key hints.

| Thing | You get it | You use it | You lose it / it fails |
|---|---|---|---|
| A skill in the spoils (no new word: it is a line on the territory's spoils, like a rune) | By winning that battle. Shown on the map before you choose the territory. | Choose 1 of up to 3 skills of that Domain that you do not own. It is a normal skill from then on. | Lose the battle: the march is over, as always. All six slots full: the tag reads "No free slot" before you attack, and nothing is offered. Left on purpose: gone, no refund. |

Domain points are not touched. The skill you take does not open its Domain's other cards in your hands; those
still come from that Domain's ground or its points, as today. One skill is enough to start a build, and row 4
offers a second.

## B4. Job (b), pushing one skill: three options

All rows use the same model player: he took his chosen Blood skill from the spoils, **collects up to five
skills**, and takes every card for the chosen skill that he is shown.

| | **S1. Train one skill** (my pick) | **S2. Rerolls** | **S3. A free upgrade after each battle** |
|---|---|---|---|
| What it is | On the march map you choose one skill you own to train. In the next battle, one card of every hand is for that skill. | A stock of rerolls each battle; a reroll deals the hand again. | After each won battle, one upgrade on a skill of your choice. |
| Like | Hades keepsake (name it before the region, swap only between regions); Brotato lock (your item stays in the shop) | Brotato and Vampire Survivors reroll | Hades Pom of Power; Slay the Spire smith; Monster Train merchant |
| Skill from battle 1's spoils: PATH chosen | **level 10, battle 3, every march** | 2 a battle: level 12 (median), 79% by the end of battle 4. 4 a battle: level 10, 94%. | level 10 (median), 98% by the end of battle 4 |
| Skill from battle 2's spoils: PATH chosen | **level 13, battle 4, every march** | 2 a battle: level 16, 36% by battle 4, 62% by 5, 87% by 6. 4 a battle: level 14, 62% / 85% / 97%. | level 14 (median), 63% by battle 4, 95% by 5 |
| All four PATH cards taken | level 14 or 17, **battle 4 or 6** | level 21 to 25, battle 7 to 8 (2 a battle) | level 22 to 26, battle 7 to 8: it speeds the gate, not the PATH cards |
| With no steering at all, for comparison | PATH at level 17 to 21, battle 6 to 7; only 7 to 34% by battle 4 | | |
| What it costs the player | One of his three cards each hand is spoken for, so he sees fewer new skills and passives. The choice is fixed for the whole battle. | Nothing, unless rerolls are made scarce; then a new stock to earn and track. | Nothing. |
| What goes wrong for the 5-skill player | His other four skills move slowly while one is trained; by battle 6 he has one finished skill and four near zero. The first PATH becomes near certain at battle 3 to 4, so it stops being a surprise. A skill learnt from a hand in mid-battle cannot be trained until the next map stop. | Luck remains: 1 march in 10 has no PATH before battle 7 to 8. He spends his rerolls on one skill and has none left for anything else. A new button on every hand. | 13 extra upgrades a march on top of 41 hands: the end level of 42 you approved would act like 55. Every battle and Lord would need retuning. |
| Size | 2 build rounds | 2, plus tuning the stock | 2, plus a retune of the march |

Not offered: **Banish** (Vampire Survivors). It removes a card for the rest of the run. To focus one skill out
of five you would have to banish your other four skills' upgrades, which wrecks the build. It solves "I never
want this", not "I want that".

**S1 in detail.**

- **Where.** The march map, beside the "choose next battle" plate: a plate in the owned HUD art reading
  **TRAINING** with the skill's icon and name. Selecting it opens a labelled list, "CHOOSE A SKILL TO TRAIN", of
  the skills you own, weapon attack included. No key hints.
- **What it does.** In the next battle, the first card of every hand is for the trained skill: an upgrade; then,
  at 4 upgrades, its PATH pair ("choose your path"); then its PATH cards. The other two cards are dealt exactly
  as today. If two skills are ready for a PATH at once, the trained one's pair comes first.
- **Which skill is your decision**, and with five skills that is the whole point: train the Blood skill to its
  PATH, then move the training to the next. None of the five is a dead pick; it depends on the build.
- **Why it is not D3.** D3 chose for you, at random among what you own. Here you name the skill.

| Thing | You get it | You use it | You lose it / it fails |
|---|---|---|---|
| **Training** (the one new word) | Free, from the first map stop at which you own a skill. | Choose one owned skill on the map. One card of every hand in the next battle is for it. | It cannot be changed during a battle. That card takes the place of a random card. If the trained skill has no cards left, the hand is dealt as normal and the training does nothing until you move it. It ends with the march. |

**The two together, for your case** (Knight, wants a Blood build, picks up skills as they come):

| When | What happens |
|---|---|
| Battle 1 won, level 5 | Spoils: one Hex, one Frost, one Blood skill. He takes the Blood skill. He holds 2 or 3 skills. |
| Map, before battle 2 | He sets TRAINING to the Blood skill. |
| Battle 2, levels 6 to 8 | Three hands, three upgrades on it. He picks a territory in row 2 whose tag shows the Domain he wants next. |
| Battle 3, levels 9 to 11 | Fourth upgrade, then the PATH pair: **PATH chosen at level 10.** First PATH card. |
| Battles 4 and 5, levels 12 to 16 | The other PATH cards. He holds 4 or 5 skills (the model's average is 3.7 at the PATH, 5 soon after). |
| Map, before battle 5 or 6 | He moves TRAINING to his second skill. |

If he only gets his skill at battle 2 or 3 (row 2), every line moves one battle later: PATH at level 13 in battle
4, finished in battle 6. Both are inside "around battle 4 to 6"; the early case is a battle ahead of it.

Against the level curve (14 at battle 5, 29 at battle 10, about 42 at the end; 41 hands): one trained skill
takes 9 hands to finish its PATH (4 upgrades, the PATH, 4 PATH cards). Training four skills end to end would use
36 of 41 hands, so the limit you approved yesterday still holds: about three skills and the weapon attack
finished, and a choice of what to leave.

## B5. What goes wrong, and what I would do

| Risk | Answer |
|---|---|
| Six skills held when a spoils skill is offered. In the model, 5% of players who grab everything are full by the end of battle 2. | The tag says "No free slot" before the choice is made, so it is a known cost of grabbing everything, not a surprise. Letting him swap a skill out (Brotato's six weapon slots work that way, from play memory) is a later option; it needs its own picker and I would wait to see whether anyone hits it. |
| Free skills. Up to five skills arrive without spending a card hand. | It is at most 5 picks on top of 41, and only if he fills five slots from spoils. If the bot shows levels 8 to 16 too easy, the lever is the XP of battles 2 to 5, not the offer. |
| Training makes the first PATH certain by battle 3 or 4. | That is the request. If it turns out too early, the gentle lever is that training starts with the battle after the next map stop, which costs one battle. I would not touch the gate of 4. |
| A lopsided build at battle 6: one finished skill, four untouched. | The bot measures battles 4 to 7 with such a build against an even one. |
| The Sorcerer has no PATH. | Spoils skills and training work the same; training brings his Mastery (3 upgrades) forward. |
| Does a free skill make battle 1 easier? | No. It comes with battle 1's spoils, after the battle. |

## B6. Build size and tests

Four build rounds, no map art, no scene, no save conversion (a march in progress has no spoils skills and no
training set; it just continues).

| Step | Files | Work |
|---|---|---|
| 1 | `March/MarchDeal.cs`, `March/MarchRun.cs`, `March/MarchSpoils.cs` | Deal a spoils Domain to row 1 (all three), row 2 and row 4 territories; carry it on the node. |
| 2 | `March/MarchReward.cs`, `March/GMMarchMap*.cs`, `Build.cs` | Tag text; the skill choice on the reward screen using the card screen; "No free slot". |
| 3 | `Build.cs` (`RollOffers17`), `Campaign.cs`, `March/GMMarchMap*.cs` | Training: stored on the march, set on the map, first card of each hand. |
| 4 | Bot and one player build | Tests below. |

| # | Check | Pass |
|---|---|---|
| B-T1 | 2,000 dealt marches | Battle 1 always offers one skill of each of Hex, Frost, Blood for the hero played. Rows 2 and 4 always show all three Domains across their three territories. Never a skill the hero cannot use or already owns. |
| B-T2 | Bot: takes the Blood (then Hex, then Frost) skill at battle 1, trains it, collects up to five skills; 20 marches each | PATH chosen by the end of battle 4 in every march; all PATH cards by the end of battle 6 in 9 of 10. |
| B-T3 | Bot: same but never trains | Unchanged from today's dealing (proves training is the only change to the hands). |
| B-T4 | Bot filling six slots | The tag shows "No free slot"; no offer screen opens; nothing breaks. |
| B-T5 | Levels and deaths, 20 Night marches with spoils skills taken | Level within 1 of 14 at battle 5; yesterday's death and win-rate targets still met. |
| B-T6 | Player build, 16:9 and 16:10 | Tags, the TRAINING plate and both pickers use the owned art, are labelled, fit their plates, show no key hints. I open the exe and play battles 1 to 5 myself. |

## B7. The three-Domain cut ("not yet")

Nothing above needs it removed. A skill from the spoils never passes through the hand's Domain list, and training
deals a card for a skill you already own, which that list does not filter. What the cut can still do, if my
reading of `GM.ChosenDomains` is right (not run): from about battle 6, when four Domains are open, further cards
of your lowest Domain, new skills and passives, stay out of the hands. It can be looked at whenever you want;
the log line `[GM] Domains for this battle` shows it.

Sources (B): [Hades door symbols (Shacknews)](https://shacknews.com/article/122186/door-symbol-meanings-hades) ·
[Hades door symbols (Prima)](https://primagames.com/tips/hades-door-symbols-guide-boons-artifacts) ·
[Hades wiki, Boons: keepsakes and the next boon (stub page)](https://hades.fandom.com/wiki/Boons?oldid=6594) ·
[Hades wiki, Pom of Power](https://hades.wiki.fextralife.com/Pom+of+Power) ·
[Slay the Spire wiki, Card Rewards](https://slay-the-spire.fandom.com/wiki/Card_Rewards) ·
[Slay the Spire wiki, Rest Sites](https://slaythespire.wiki.gg/wiki/Rest_Sites) ·
[Brotato wiki, Shop: lock and reroll](https://brotato.wiki.spellsandguns.com/Shop) ·
[Monster Train merchants (fan guide)](https://gameplay.tips/guides/7842-monster-train.html) ·
[Vampire Survivors reroll, skip, banish (GamePur)](https://gamepur.com/?p=354223).
All checked 2026-12-11. I found no source today for card removal in Monster Train or for swapping weapons in
Brotato; those are marked "from play memory" or left out.

---

## What I did not check

- I did not run the game. Everything under "Today" is read from the code on branch round37.
- The pixel sizes of today's shakes (A1) are worked out from the rig's constants, not measured on screen.
- Every PATH timing in section B is from a model of the dealing rules, not from the game's bot. The model player
  is single-minded; a real player will be slower.
- The three-Domain cut (B7) is my reading of the code; one log line confirms or kills it.
- Whether the Reduce motion switch is on the Options screen: I found the field and no code that sets it.

## Questions for the owner

Section A (impact) is approved and in build; no question is open there.

1. **A skill in the spoils** (B3, G1): battle 1 offers one Hex, one Frost and one Blood skill, and the
   territories of rows 2 and 4 each show a Domain whose skill you can win. *My answer: yes.*
2. **Training** (B4, S1): on the map you name one skill; in the next battle one card of every hand is for it.
   Or would you rather have rerolls (S2), which keep some luck and need a stock to manage? *My answer:
   training.*
3. **The first PATH then lands in battle 3 or 4** (battle 3 if you take the skill at battle 1). Is battle 3 too
   early? If so, training starts one battle later. *My answer: leave it and let the bot and your own play
   decide.*
