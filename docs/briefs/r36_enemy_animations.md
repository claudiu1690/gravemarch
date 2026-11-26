# Round 36: each enemy type moves its own way (Fable, 2026-11-26)

_For the Anim lane (Codex + Opus). Owner note 11b: "all of the enemies have more or less the same walk / run / hit
animations. we have a lot of animations to choose from". Design only. Every clip below was checked to **exist as a file**
in the project; **I could not watch any of them**, so each pick is a best guess from its name with a fallback, and the
preview sheet at the end decides. Owned packs only; no AI animation (standing rule)._

## What happens today (read from `GMCoreBuild.Clips`, `Horde.cs` line 179-194, `Enemy.cs`)
Only three animation sets exist:
- **everything** (skeletons, demons, brutes, captains, casters, bosses): `e_idle`, `e_walk`, `e_run` (Synty
  `A_MOD_BL_Walk_F_Masc` / `Run_F_Masc`), `e_attack` (Synty LightCombo01A), `e_heavy` (HeavyCombo01A), `e_cast`
  (LightFencing01), `e_hit`, `e_stagger`, `e_death_b/f`, `e_rise`;
- **archers** (`SkeletonArcher*`): `b_idle`, `b_draw`, `b_shoot` on the same walk and run;
- **Lords and the Regent**: `l_idle`, `l_cleave`, `l_sweep`, `l_leap`, `l_cast` (Kevin 2H) on the same walk and run.

So every body in the game walks, runs, flinches and dies with the same five clips. That is the note.

## What the code needs (for the builders)
- `EnemyKind` gets its own clip keys: `idleClip`, `walkClip`, `runClip`, `hitClip`, `deathClips[]` (it already has
  `attackClip`, `heavyClip`). `Horde` passes them to `Anim.Init` instead of the fixed `e_*` keys; missing key = today's.
- New clips are registered in `GMCoreBuild.Clips` with the existing helpers (`Loco` for walk/run so the natural speed
  is measured from the root-motion twin; `Attack` so the hit frame is found; `Single` for the rest).
- Walk and run speeds stay each kind's own; the clip is time-scaled to the speed as today (0.6x to 1.6x). If a pick
  needs more than that to match, choose the fallback.

## Packs and path shorthands
| Short | Path | Rig |
|---|---|---|
| **BLm / BLf** | `Assets/Synty/AnimationBaseLocomotion/Animations/Sidekick/Masculine/` and `/Feminine/` (files `A_MOD_BL_*_Masc.fbx` / `_Femn.fbx`, root-motion twins `*_RM_*`) | Sidekick humanoid |
| **SWD** | `Assets/Synty/AnimationSwordCombat/Animations/Sidekick/` (files `A_MOD_SWD_*_Neut.fbx`) | Sidekick humanoid |
| **BOW** | `Assets/Synty/AnimationBowCombat/Animations/Sidekick/Neutral/` (files `A_MOD_BOW_*_Neut.fbx`) | Sidekick humanoid |
| **IDL** | `Assets/Synty/AnimationIdles/Animations/Sidekick/Masculine/` (files `A_MOD_IDL_*_Masc.fbx`) | Sidekick humanoid |
| **KI** | `Assets/Kevin Iglesias/Human Animations/Animations/Male/` (files `HumanM@<name>.fbx`, root-motion twins in `RootMotion/… [RM].fbx`) | Kevin humanoid |

**Rigs and retargeting.** Every enemy body is a Unity **Humanoid** (the roster reports "humanoid: yes" for the Sidekick
skeletons, the Polygon characters and the big "BR" rigs), and all five packs are Humanoid clips, so **no retargeting
work is needed**: any clip plays on any body through the avatar. Three things to watch:
1. **Big rigs** (Behemoth, Tomb-bearer, Slag Golem, Ember Captain's Red Demon, the Tyrant, the Gargoyle and Fiend):
   long arms and short legs. Check feet do not slide (set the natural speed from the scaled body) and that hands do not
   pass through the belly on crossing swings.
2. **Rigid extras** (wings, the headstone, banners, capes, hoods) do not animate. Crouched and leaping clips can push
   them through the ground or the body: check the Tomb-bearer's stone and the captains' banners.
3. **Weapon grips.** One-hand clips on a two-hand weapon (and the reverse) break the round 33 grip seats. Each row
   below keeps the hand count the enemy has today.

## The table
Clip names are file names without `.fbx`. "now" = keep today's clip. `KI x` means `HumanM@x`. Two clips separated by
" / " alternate at random.

### Pale Court
| Enemy (model key) | Idle | Walk | Run | Attack(s) | Hit | Death | Should read as |
|---|---|---|---|---|---|---|---|
| **Risen Soldier** (horde skeletons `SkeletonSpecies_*`, `FantasySkeletons_03..05`) | now (SWD `Idle/Base/…Idle_Base`) | now (BLm `Locomotion/Walk/…Walk_F`) | now (BLm `Locomotion/Run/…Run_F`) | SWD `Attack/LightCombo01/…LightCombo01A` / `…LightCombo01B` | SWD `Hit/HitReact/…Hit_F_React` / `Hit_L_React` / `Hit_R_React` (by the side struck) | SWD `Death/…Death_B` / `Death_F` / `Death_L` / `Death_R` (by the side struck) | the baseline: everything else is told apart from this |
| **Grave Guard** (`GraveGuard`, mace) | KI `Combat/1H/CombatIdle1H01` | KI `Movement/Walk/Walk01_Forward` | KI `Movement/Run/Run01_Forward` | KI `Combat/1H/Attack1H03_R` (cross) / `Attack1H05_R` (overhead) | KI `Combat/CombatDamage01` | KI `Combat/CombatDeath01` / `CombatDeath02` | a drilled soldier: upright, guard up, heavier step |
| **Grave Runner** (`PaleRunner`, knife) | KI `Movement/Crouch/Crouch01_Idle` | BLm `Locomotion/Run/…Run_F` | BLm `Locomotion/Sprint/…Sprint_F` | SWD `Attack/LightLeaping01/…LightLeaping01` (leaps in) | SWD `Hit/HitStagger/…Hit_B_Stagger` | SWD `Death/…Death_F` (pitches forward) | never walks: low, fast, jumps at you |
| **Grave Behemoth** (`Behemoth`, unarmed) | IDL `Posture/Stances/…Posture_Aggressive_Loop` | BLm Walk_F at 0.7x | BLm Walk_F at 1.1x (it does not run) | KI `Combat/Unarmed/AttackPunch03_R` / `AttackPunch02_L`; heavy: now (`e_slam`) | SWD `Hit/Stun/…Stun_Enter` (only on stagger; small hits show no flinch) | KI `Combat/Knockdown01 - Fall` held | a wall of meat: slow, punches, shrugs off small hits |
| **Tomb-bearer** (`TombBearer`, headstone + hammer) | IDL `Posture/Stances/…Posture_Slumped_Loop` | BLm `Locomotion/Crouch/…Crouch_FwdStrafeF` (bent under the stone); fallback BLm Walk_F at 0.65x | same walk, faster | KI `Combat/1H/Attack1H05_R` (overhead, the sexton's maul); heavy: now (`e_slam`) | as the Behemoth | KI `Combat/CombatDeath04`; fallback Behemoth's | bowed under the grave on its back |
| **Grave Ranger** (`SkeletonArcherRanger`, bow) | now (`b_idle`) | BLf `Locomotion/Walk/…Walk_F_Femn` (lighter, narrower step) | BLf `Locomotion/Run/…Run_F_Femn` | now (`b_draw`, `b_shoot`). **Could:** every second Ranger kneels to shoot: BOW `Kneeling/Aim/…BowDown_ToKneeling`, `…Kneeling_Aiming_ToDrawn`, `…Kneeling_ToBowDown` | KI `Combat/Bow/BowDamage01` / `BowDamage02` | KI `Combat/Bow/BowDeath01` | light on its feet, keeps the bow up even when hit |
| **Grave Wraith** (`Wraith`, caster) | KI `Combat/Spellcasting/CastingIdle01` | **the idle, no step cycle** (it glides); bob the body 6 cm | same | KI `…/MagicAttacks/Directional/MagicAttackDirect1H01_R` | KI `Combat/Spellcasting/CastingDodge01` (it slips aside) | now + the death fade at double speed (it comes apart) | does not walk at all: floats |
| **Bone Captain** (`BoneCaptain`, axe + back banner) | SWD `Idle/Menacing/…Idle_Menacing01_Loop` | KI Walk01_Forward | KI Run01_Forward | SWD `Attack/HeavyCombo01/…HeavyCombo01A` / `…HeavyCombo01B`; on spawn once: KI `Social/Emotions/Angry01` (the rally shout) | SWD `Hit/HitStagger/…Hit_F_Stagger` only | KI `Combat/CombatDeath03` | the one who shouts and hits in twos |
| **Banner-bearer** (Regent fight, `BoneCaptain` x1.2) | IDL `Posture/Stances/…Posture_Dramatic_Loop` | KI Walk01_Forward at 0.85x | **does not run** | as the Bone Captain, no shout | as the Bone Captain | KI `Combat/CombatDeath05` | a slow, proud march to the hero |
| **Necromancer** (`NecromancerStaff`) | KI `Combat/Spellcasting/CastingIdle01` | BLm Walk_F at 0.8x | BLm Walk_F at 1.2x | KI `…/MagicAttacks/Call/MagicAttackCall1H02_R` (raising the dead) / `…/Ground/MagicAttackGround01_R` | KI `Combat/Spellcasting/CastingDamage02` | KI `Combat/Spellcasting/CastingDeath02` | arm raised, never hurries |
| **The Warden, Pale** (`PaleWarden`, the Dark Fortress knight) | KI `Combat/2H/CombatIdle2H01` | KI Walk01_Forward | KI Run01_Forward at 0.9x | KI `Combat/2H/Attack2H01` (thrust) / `Attack2H02` (chop) | KI `Combat/2H/Parry2H01 - Hit` (he turns the blow instead of flinching) | KI `Combat/CombatDeath06` | parries: the hit "reaction" is a block |
| **The Champion** (`PaleChampion`) | SWD `Idle/Fidgets/…Idle_EnergeticStance01` | KI Walk01_Forward | KI Run01_Forward | SWD `…HeavyCombo01C` / SWD `Attack/HeavyFlourish01/…HeavyFlourish01`; heavy: now (`e_slam`) | SWD `Hit/Stun/…Stun_Enter` on stagger only | SWD `Death/…Death_R` | restless, flourishes the weapon |
| **Lords** (`Lord`, `LordHex`, `LordBlood`) | now (`l_idle`) | KI Walk01_Forward | KI Run01_Forward | now (`l_cleave`, `l_sweep`, `l_leap`, `l_cast`). Tell the three apart by one extra each: `Lord` SWD `Block/…Parry_F_PommelStrike`; `LordHex` KI `…/Directional/MagicAttackDirect2H01` as its cast; `LordBlood` SWD `…LightLeaping01` | SWD `…Hit_F_Stagger` | KI `CombatDeath01` (`Lord`), `CastingDeath01` (`LordHex`), SWD `Death_B` (`LordBlood`) | same family, one signature move each |
| **The Pale Regent** (`PaleRegent`) | on the dais: KI `Idles/MilitaryIdle01` (still, at attention, sword grounded); in a duel: now (`l_idle`) | KI Walk01_Forward at 0.8x | **does not run**: the same walk at up to 1.3x | **unchanged** (`l_sweep`, `l_leap`); the rune cast becomes KI `…/MagicAttacks/Special/SpecialMagicAttack01` | none while warded; SWD `…Hit_F_Stagger` when a duel ends | preview KI `CombatDeath01..06` and pick the one that goes to the knees first; it is held on its last frame for the ending | a king: unhurried, never flinches |

### Cinder Host
| Enemy (model key) | Idle | Walk | Run | Attack(s) | Hit | Death | Should read as |
|---|---|---|---|---|---|---|---|
| **Cinder Thrall** (`CH_Thrall_A`, `CH_Thrall_B`, unarmed) | IDL `…Posture_Aggressive_Loop` | KI `Movement/Crouch/CrouchWalk/Crouch01_Walk_Forward` (prowling); fallback KI Walk01_Forward | KI Run01_Forward | KI `Combat/Unarmed/AttackPunch01_R` / `AttackPunch01_L` (claws) | KI `Combat/Damage01` / `Damage02` | KI `Combat/Death01` / `Death03` | hunched, clawing: not soldiers |
| **Ember Runner** (the imp, `CH_Runner`) | KI `Movement/Crouch/Crouch01_Idle` | KI Run01_Forward | KI `Movement/Sprint/Sprint01_Forward` | KI `Combat/Unarmed/AttackKick02_R` / `AttackPunch03_L`; **could:** hop back after a hit with KI `Combat/Dodge01` | KI `Combat/Damage03` | KI `Combat/Death04` | small, sprinting, kicks and hops away |
| **Cinder Brute** (`CH_Gargoyle`, `CH_Fiend`) | IDL `…Posture_Aggressive_Loop` | KI Walk01_Forward at 0.8x | KI Run01_Forward at 0.85x | KI `Combat/1H/AttackDW01` (both claws) ; heavy KI `Combat/1H/AttackDW02` | KI `Combat/CombatDamage02` | KI `Combat/CombatDeath05` | swings both arms |
| **Slag Golem** (`CH_Golem`, fists) | KI `Idles/Idle01` at 0.6x | BLm Walk_F at 0.6x | **does not run** | KI `Combat/Thrown/Rock/ThrowBigRock01` (both fists up and down: the pound; hit frame at the release) / KI `AttackPunch03_R` | none; KI `Combat/Stun01` on stagger | KI `Combat/Knockdown01 - Fall` held, then the fade | a slow lump that pounds the ground |
| **Cinder Legionary** (`CinderLegionary`, axe) | KI `Idles/MilitaryIdle01` | KI Walk01_Forward | KI Run01_Forward | KI `Combat/1H/Attack1H01_R` (sweep) / `Attack1H04_R` | SWD `Hit/HitReact/…Hit_R_React` | SWD `Death/…Death_L` | the demon that stands like a soldier |
| **Cinder Hurler** (`CinderHurler`, throws) | KI `Combat/CombatIdle01` | BLf Walk_F_Femn | BLf Run_F_Femn | KI `Combat/Thrown/Ball/ThrowBall01_R - Hold` as the tell, then `ThrowBall01_R` | KI `Combat/Damage04` | KI `Combat/Death05` | a real overarm throw you can see coming |
| **Ember Captain** (`EmberCaptain`, Red Demon, banner) | SWD `…Idle_Menacing01_Loop` | KI Walk01_Forward at 0.9x | KI Run01_Forward at 0.9x | KI `Combat/Shield/AttackShield01` (shoulder charge) / SWD `…HeavyCombo01B`; on spawn once: KI `Social/Emotions/Angry02` | SWD `…Hit_B_Stagger` | KI `Combat/CombatDeath02` | charges with the shoulder; roars |
| **Ash Witch** (`AshWitch`) | KI `Combat/Spellcasting/CastingIdle01` | BLf Walk_F_Femn at 0.8x | BLf Walk_F_Femn at 1.2x | KI `…/Omnidirectional/MagicAttackOmni02` / `…/Call/MagicAttackCall1H01_R` | KI `Combat/Spellcasting/CastingDamage01` | KI `Combat/Spellcasting/CastingDeath01` | both arms out, a burst |
| **The Warden, Cinder** (`CinderWarden`, cleaver) | KI `Combat/1H/CombatIdle1H01` | KI Walk01_Forward at 0.85x | KI Run01_Forward at 0.85x | KI `Combat/1H/Attack1H02_R` (backhand) / `Attack1H04_R` | KI `Combat/1H/Parry1H01_R - Hit` | KI `Combat/CombatDeath06` | bats blows aside with the cleaver |
| **The Tyrant** (`CinderTyrant`, boss) | KI `Combat/2H/CombatIdle2H01` | KI Walk01_Forward at 0.75x | KI Run01_Forward at 0.8x | now (`e_heavy`, `e_slam`); at the enrage once: KI `Social/Emotions/Angry01` | SWD `Hit/Stun/…Stun_Enter` on stagger only | KI `Combat/Knockdown01 - Fall` held | heavy, and you see it get angry |

### The six round 35 looks (where to find them above)
| Look | Row |
|---|---|
| Grave Guard | Pale Court, row 2: Kevin 1H soldier set |
| Tomb-bearer | Pale Court, row 5: bent walk, overhead maul |
| Slag Golem | Cinder Host, row 4: slow, two-fist pound, no run |
| Cinder Legionary | Cinder Host, row 5: military idle, axe sweep |
| Grave Ranger | Pale Court, row 6: light step, bow clips, optional kneel |
| Cinder Hurler | Cinder Host, row 6: overarm throw with a hold as the tell |

## Rules that keep the horde readable
1. **Tells do not get shorter.** If a new attack clip reaches its hit frame sooner than today's, slow the wind-up so
   the tell lasts as long as now. This is a looks change, not a balance change.
2. **The horde stays cheap.** Risen Soldiers and Thralls (the 100+ bodies) get at most two attack clips and three hit
   clips. Variety comes from *types* differing, not from each body picking at random.
3. **Walk says rank.** Horde: plain walk or prowl. Runners: never walk. Big ones: never run. Captains and above:
   upright Kevin walk. Casters: slow or gliding. The Regent: one unhurried walk.
4. **Hit reactions say weight.** Small bodies flinch every hit. Guards and Legionaries flinch. Brutes, the Golem,
   Champions and bosses only react to a stagger. Wardens parry. The Wraith slips aside.
5. Serious tone: no dance, cheer, laugh or salute clips. The two `Angry` clips are the only "emotion" clips used, once
   per captain or boss.

## Risks I could not check
- `Crouch_FwdStrafeF`, `Crouch01_Walk_Forward` and `ThrowBigRock01` are named for other uses; they may look like
  sneaking or like holding an invisible rock. The fallbacks are in the table; the preview decides.
- `Knockdown01 - Fall` may end in a pose meant to get up from. If the body visibly "waits", use `CombatDeath0x`.
- `MilitaryIdle01` with a two-handed sword may leave the off hand in the air: if so the Regent keeps `l_idle`.
- Kevin 1H clips swing with the right hand (`_R`); any enemy whose weapon is seated in the left needs `_L`.

## Proof before the owner sees it
1. **A preview strip per enemy type** from the player build: idle, walk, run, each attack, hit, death, on the real
   body at its real scale with its weapon and extras, low camera. One PNG per type, or one clip.
2. **A side-by-side clip of the horde in a real wave**, old against new, on Cold Harrow and Cinderwick, high camera,
   20 s each: the owner should be able to name three types by movement alone.
3. Every attack's hit frame logged beside today's (`GMCoreBuild` already reports them), with no tell shorter than now.
4. Regent autotest and one Arena autotest: 0 exceptions, his sweep and leap unchanged, the ending's held death frame
   still correct.
5. A list of every pick that fell back, and why.
