# Weapon-type animation survey (round 19)

Owner, 2026-11-20: "we need some weapon type animations for each weapon type". This page lists every **owned**
animation clip that can give the hero a moveset per weapon type, rendered on our Sidekick hero holding the matching
weapon. It also says what is missing and which packs would fill it. Nothing was bought or downloaded. All clips are
bought motion-capture or keyframe sets; none are AI animation.

Tool: `GMGearSurvey.WeaponTypes` (editor batch). Frame sheets are in `docs/shots/round19/weapon_types/<type>.png`
(rows = clips, 8 frames each, the hero in plate holding the type's weapon). Every clip was measured on the hero rig
into `clip_probe.csv`: length, loop, rig, root motion, the gap between the hands, the lowest head height, and the
right hand's peak speed and when it happens (the hit frame).

## 1. What we own

| Source | Content for melee | Rig and fit on our hero |
|---|---|---|
| Kevin Iglesias Human Mega Animations (bought; PDFs in `Assets/Kevin Iglesias/Human Animations/`) | **Human Melee 2.1** (`Male/Combat/`): 1H, 5 right-hand and 5 left-hand attacks, combat idle, enter and exit, parry; 2H, 4 attacks, idle, parry; Polearm, 4 attacks, idle, parry; Shield, 2 attacks and block; Dual wield, 2 attacks; Unarmed, 3 punches and 2 kicks; Dodge01, Roll01 (in place and `[RM]`), damage, deaths, knockdown, stun. **Basic Motions**: walk, run, sprint and strafe, weapon-free. **Crafting**: tree chopping, hammering (anvil, ground, wall, table). | Humanoid (`animationType` Human), so it retargets through Mecanim. Plays cleanly on the Sidekick hero; the fingers do not animate (our `HandGrip` closes them). Melee attacks are in place only (hips travel 0.00 m); only movement and roll have `[RM]` versions. |
| Synty ANIMATION Sword Combat (`Assets/Synty/AnimationSwordCombat/Animations/Sidekick/`) | Light combo A/B/C, heavy combo A/B/C, heavy flourish, heavy stab, light fencing, light leaping; each with a ReturnToIdle and `_RM_` root-motion copies. Idles (base, energetic, flourish, menacing, sheathed), draw and sheathe, block, parry (counter-shove, pommel strike), dodge F/B/L/R, dodge-roll F/B/L/R, hits, staggers, knockdown, stun, deaths. | Authored for the Sidekick rig: the best fit. **Each FBX holds the full take plus WindUp / Hit / FollowThrough sub-clips** (see section 5). |
| Synty ANIMATION Base Locomotion, Idles, Bow Combat | Weapon-free walk, run, sprint, crouch, turns; 330 idles; bow set (used by the skeleton archers). | Sidekick rig. |
| Kevin Human Melee FREE (`Gravemarch/ThirdParty/KevinIglesias`) | Female copies of 1H, 2H, polearm and shield samples. | Superseded by the paid male set. |

No Mixamo clips are in the project. Sidekick itself ships no animation. POLYGON packs hold no character clips beyond one
gargoyle crouch.

## 2. Coverage per weapon type

Lengths are full takes. "Gap" is the mean distance between the hands: 0.10 to 0.30 m means both hands are on one grip.

| Type | Idle | 3-hit combo | Heavy / charged | Spin | Slam | Walk / run with it | Roll | Verdict |
|---|---|---|---|---|---|---|---|---|
| **1H sword** | Synty Idle_Base 1.77 s; Kevin CombatIdle1H01 | Synty LightCombo01 A 0.80, B 0.67, C 0.73 s | Synty HeavyStab01 1.37 s, LightLeaping01 1.57 s (leap strike), LightFencing01 1.20 s | Synty HeavyFlourish01 2.03 s (turns, ends kneeling; two-handed) | Synty LightLeaping01 (lands low) | none weapon-specific (generic run with an upper-body sword pose) | Synty DodgeRoll F/B/L/R 1.17 s, Dodge 0.57 s | **Covered** |
| **2H sword** | Kevin CombatIdle2H01 (gap 0.24) | Synty HeavyCombo01 A 2.03, B 1.67, C 1.60 s (gap 0.16-0.27: two hands) | Kevin Attack2H01 1.60, 2H03 1.53 s | Synty HeavyFlourish01 | Kevin Attack2H02 1.57 s (overhead to the ground), Attack2H04 1.40 s (leap slam) | none | none two-handed (the sword rolls read one-handed) | **Mostly covered** (no 2H locomotion or roll) |
| **1H axe** | Kevin CombatIdle1H01 | Kevin Attack1H01_R 1.10, 02_R 1.17, 03_R 1.30 s | Kevin Attack1H05_R 1.17 s (overhead), 1H04_R | none | none | none | generic | **Partly**: same clips as 1H mace |
| **2H axe** | Kevin CombatIdle2H01 | Kevin Attack2H01, 2H03 (sweeps), 2H02 | Kevin TreeChopping01 loop 1.73 s (work clip, a level chop) | none | Kevin 2H02, 2H04 | none | none | **Partly**: same clips as warhammer |
| **1H mace / hammer** | Kevin CombatIdle1H01 | Kevin Attack1H01-03_R (or Synty heavy combo, which is two-handed) | Kevin Attack1H05_R | none | none | none | generic | **Partly**: same clips as 1H axe |
| **2H warhammer** | Kevin CombatIdle2H01 | Kevin Attack2H01-03 | Kevin Attack2H02 | none | Kevin 2H02, **2H04 leap slam** (best owned slam). HammeringGround01 is a kneeling work loop, not a combat slam. | none | none | **Partly**: shares Kevin 2H with the 2H axe |
| Spear / polearm (optional) | Kevin CombatIdlePolearm01 (gap 0.46) | Kevin AttackPolearm01 1.37, 02 1.53, 03 1.37 s (gap 0.29-0.37) | Kevin AttackPolearm04 1.73 s (wide one-hand sweep) | none (04 is the nearest) | AttackPolearm03 (overhead to the ground, head down to 0.74 m) | none | none | **Covered** (basic) |
| Sword + shield (optional) | Kevin BlockShield01 loop; Synty Block_Loop | Kevin Attack1H01-03_R with the shield on the arm | Kevin AttackShield01 0.90, 02 1.10 s (shield bash) | none | none | none | generic | **Covered** (basic) |

**Distinct movesets possible today, with no purchase** (inference; this is how the owned sets split without
repeating clips):
1. **1H sword:** Synty light combo, fencing and leaping (fast slashes).
2. **2H sword:** Synty heavy combo (two hands on the hilt), heavy flourish (spin), heavy stab.
3. **1H axe and 1H mace:** Kevin 1H attacks. These are wider and heavier, with an overhead finisher.
4. **2H axe and 2H warhammer:** Kevin 2H attacks, ending in the overhead slam and the leap slam.
5. **Polearm:** Kevin polearm.
6. **Sword and shield:** Kevin shield attacks and block plus the 1H attacks.

So five or six types can each move differently. **Axe vs mace, and greataxe vs warhammer, would share the same
clips** and could differ only by effects, sound and hit timing.

## 3. Gaps (what is missing)

- **Weapon-held locomotion for every type:** walk and run carrying a greatsword, greataxe, hammer or polearm. All
  owned locomotion is weapon-free. Today the hero runs with a held upper-body pose.
- **A separate 1H mace (or 1H axe) set**, so the two differ in motion.
- **A separate 2H warhammer set:** ground slam with impact, overhead smash, a spin. Today it shares Kevin 2H with the
  greataxe, and the only slams are Kevin 2H02 and 2H04.
- **Spins** for 2H axe, hammer and polearm. The only owned spin is Synty's heavy flourish (a sword move).
- **Two-handed roll and dodge.**
- **2H combat idles per weapon:** one Kevin 2H idle serves all two-handers.

## 4. Packs that would fill the gaps (none bought; nothing downloaded)

Prices are as shown on the Unity Asset Store pages fetched 2026-11-20, in the store's euro display, with tax at
checkout. Several pages show no description, animation count or rig type in the fetched text. Check the Package
Content tab, the humanoid rig and Unity 6 support before any purchase, and try a free sample first where one exists.

| Pack | Publisher | Fills | Price seen | Version / Unity |
|---|---|---|---|---|
| [Hammer Warrior Mecanim Animation Pack](https://assetstore.unity.com/packages/3d/animations/hammer-warrior-mecanim-animation-pack-46860) | Explosive | 2H warhammer set | €16.09 | 2.1.1 (May 7, 2025); Unity 6000.0 and 2022.3 |
| [2-Handed Warrior Mecanim Animation Pack](https://assetstore.unity.com/packages/3d/animations/2-handed-warrior-mecanim-animation-pack-42286) | Explosive | 2H sword or axe set | €17.93 | 2.0.1 (May 7, 2025); Unity 6000.0 and 2022.3 |
| [RPG Character Mecanim Animation Pack](https://assetstore.unity.com/packages/3d/animations/rpg-character-mecanim-animation-pack-63772) | Explosive | Broad multi-weapon set; weapon list not in the fetched text | €55.20 (shown -50% from €110.40) | 7.2.2 (Jan 20, 2026); Unity 6000.3, 6000.0, 2022.3 |
| [2Handed Hammer AnimSet](https://assetstore.unity.com/packages/3d/animations/2handed-hammer-animset-154725) | wemakethegame | 2H hammer, large set | €64.39 | 1.13 (Oct 25, 2024); original Unity 2020.3 |
| [Massive GreatSword AnimSet](https://assetstore.unity.com/packages/3d/animations/massive-greatsword-animset-251438) | wemakethegame | Heavy greatsword set | €64.39 | 1.03 (Nov 27, 2024); original Unity 2020.3 |
| [Brutal Axe Shield AnimSet](https://assetstore.unity.com/packages/3d/animations/brutal-axe-shield-animset-193567) | wemakethegame | Axe and shield set | €64.39 | 1.33 (Nov 8, 2024); original Unity 2020.3 |
| [GreatSword_Animset](https://assetstore.unity.com/packages/3d/animations/greatsword-animset-160113) | WM_Animset | Greatsword | €45.99 | 2 (Jun 8, 2020; original Unity 2018.4, old) |

- **Kevin Iglesias** has no separate two-handed, axe or hammer pack. His Human Melee pack
  ([store](https://assetstore.unity.com/packages/3d/animations/melee-warrior-animations-151650), 2.1, Jun 19, 2026,
  shown €21.16) is already owned through the Mega pack. Its 2H attacks are meant for "greatswords, greataxes, big clubs,
  mauls" ([itch.io page](https://kevdev.itch.io/human-melee-animations)), which are the clips above.
- **Synty:** no two-handed, axe, hammer or polearm ANIMATION pack was found in a web search on 2026-11-20. Sword Combat
  ([store](https://syntystore.com/products/animation-sword-combat)) is the only melee one, and it is owned. The Synty
  store listing could not be read (rate-limited), so check it directly for newer packs.
- Rig risk (inference): the wemakethegame and Explosive sets are humanoid Mecanim sets in the store category, but the
  fetched pages did not say so. Kevin and Synty retarget cleanly today, which is a reason to prefer them.

## 5. Finding for the Core lane: the hero's swings are fragments

`GMCoreBuild.FbxClip(path)` returns the first clip in an FBX. Synty's Sword Combat files hold the full take plus
WindUp / Hit / FollowThrough sub-clips, and the first one is often a sub-clip. `Joined` then appends the ReturnToIdle.
Measured in this round (the clip lengths match the Library's):

| Hero clip | Gets | Full take it should use |
|---|---|---|
| h_a1 | LightCombo01A **WindUp** (0.33 s) + return | LightCombo01A 0.80 s |
| h_a2, h_spin | LightCombo01B **Hit** (0.13 s) + return | LightCombo01B 0.67 s |
| h_a3, h_stab | LightCombo01C **Hit** (0.13 s) + return | LightCombo01C 0.73 s |
| h_heavy, h_cleave | HeavyCombo01A **Hit** (0.20 s) + return: no wind-up at all | HeavyCombo01A 2.03 s |
| h_thrust | LightFencing01 **Hit** (0.47 s) + return | LightFencing01 1.20 s |

This is part of why the attacks read alike (inference). The fix is in Core's file: pick the clip named like the file,
as `GMGearSurvey.FullClip` does. **Not changed here**, because it is Core's lane and it changes swing timing and hit
frames.

## 6. Renders

`docs/shots/round19/weapon_types/`:

| Sheet | Weapon held | Clips shown |
|---|---|---|
| `sword_1h.png` | sword_B | Synty idle, light A-C, heavy A-C, flourish, leaping |
| `sword_2h.png` | DF Sword_01, 1.79 m | Kevin 2H idle and attacks 1-4 |
| `axe_1h.png` | axe_B | Kevin 1H idle and attacks 1-5 |
| `axe_2h.png` | DF Axe_01 | Kevin 2H attacks 1-4, tree chopping |
| `mace_1h.png` | mace_B | Synty heavy A-C, Kevin 1H 3 and 5 |
| `hammer_2h.png` | DF Hammer_01 | Kevin 2H attacks 1-4, hammering ground |
| `polearm.png` | DF Halberd_01 | Kevin polearm idle and attacks 1-4 |
| `sword_shield.png` | sword_B + DFort Shield_02 | Kevin shield attacks 1-2, block loop, 1H 2; Synty block |

Two-handed weapons are seated in the right hand only. The left hand lands on the grip from the clip itself (gaps
0.16-0.27 m), with no hand IK.
