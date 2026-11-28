# Step 8 "Two characters: Knight-Marshal and Sorcerer": the build brief (Fable, 2026-11-28)

_Design brief for Codex and Opus lanes. Nothing is built. Sources: `docs/briefs/progression_design.md` section 10,
step 8 in `docs/plan/plan.json`, `docs/design/fable_stats_and_abilities.md`, `docs/briefs/r19_gear.md`. Code and
asset folders were read, not changed. Every number is a start value to tune; near misses are fine. A line marked
**suggestion** is mine, not the owner's. A line marked **not seen** names an asset that exists by file name but that
nobody has looked at on the hero or from the battle camera yet._

_**Updated 2026-11-28 (second pass).** The owner answered section 11: every answer is now a decision and is applied
in the body. Two owner requests were added: more Knight-Marshal melee skills (section 3.5, with the clip audit) and
the Armoury redesigned as the Inventory (section 7A, a fifth lane). A line marked **guess** is my reading of something
I could not check._

**The goal (plan.json):** two heroes that play differently, in Early Access.

**Words.** "Hero" is the Knight-Marshal or the Sorcerer. "Attack" is the hero's own auto-attack (no slot). "Technique"
is a Knight-Marshal skill (a weapon or body move). "Spell" is a Sorcerer skill. "Skill" covers both. "Conquest" is one
hero's run over the map. "Base hit" is `Hero.BaseDamage` (20 at level 1, +7% a level).

---

## 1. What step 8 covers

| # | plan.json item | Lane |
|---|---|---|
| 1 | Each hero's kit is only its auto-attack with its own upgrade cards (the weapon attack takes over Marshal's Cleave, Shockwave, Relentless, Sundering Verdict; the Sorcerer gets the Staff Bolt) | Knight; Sorcerer |
| 2 | 8 skills per hero (2 per Domain) plus 3 shared (Bulwark, Grave Circle, Crimson Aegis); the Knight-Marshal casts no spells | seam (the lists); Knight; Sorcerer |
| 3 | Knight-Marshal: 7 new techniques on owned melee clips; his feel re-approved by the owner | Knight (wave 1) |
| 4 | Sorcerer: the Staff Bolt, a staff grip, robes from Sidekick Sorcerers, 3 new spells; bolt colour picked from renders | Sorcerer (body, bolt, spells); Look (renders, effects) |
| 5 | A screen to pick your hero; each hero has its own conquest in progress | Select |
| 6 | The Knight-Marshal keeps Lord's Sigils | seam (no change: both heroes press the Sigil) |
| 7 | More Knight-Marshal melee skills from owned clips (whirlwind if we have the clips, stomp and others) | Knight (section 3.5: four more techniques, one per Domain; no whirlwind, because no spin clip is owned) |
| 8 | Armoury becomes Inventory: smaller item boxes, no background, by rarity, stats on hover; name colours Common white, Rare blue, Epic purple, Set green | Inventory (section 7A) |

**Not in step 8 (step 9 or later):** the off-hand slot, shields, tomes, the four sets and their flames (the effect
picks for them are parked in section 9.6), the 26 Sorcerer items, Capstones and Evolutions for the 20 skills that have
none today (decided: step 9), more stats on items (the owner's note, 2026-11-28; already an item of step 9 in
`plan.json`, not designed here), a Whirlwind technique (no owned spin clip, section 3.5), the Archer, any change to
carry, rollback, the picks table, `BattlePlan` or the step 7 signals.

**What the code already has (read this before planning):**
- `Build.attack` exists and holds `cleave` (round 37). The cleave already fires from the combo through
  `Abilities.OnSwing`. Shockwave is its Mastery, Relentless its Capstone, Sundering Verdict its Evolution
  (`SkillTracks.Defs["cleave"]`, `BuildData.Evolutions`). So item 1 for the Knight-Marshal is a re-shape, not a new system.
- Bulwark is already `noDomain`. Iron is already off the map. `DomainRules.Effect(Hex, 9)` already has the fighter-safe
  Last Rite wording.
- Skills are always-on: `Abilities.Tick` fires them, `SkillTracks` holds the numbers, `Build.RollOffers17` deals the cards.
- One conquest save (`gravemarch_save.json`, `Campaign.SaveData` version 2) and one gear save (`gravemarch_gear.json`).
- `Build.strikeCount` ("every third Strike repeats") only lives in the old `Skills.Strike` path. It goes.

---

## 2. Before the lanes start: one seam commit (Core A)

Core A lands one commit first. It adds data, empty hooks and the shared contract. With the hero left at
`knight` it changes no behaviour (proof: the round 39 whole-step bot run gives the same picks and peaks). The one
thing a player can see after it is the word "Inventory" on the map and pause buttons (2.2). After it, no
two lanes edit the same file.

### 2.1 New files (created by Core A, owner named in the header)

| File | Owner | What it is |
|---|---|---|
| `Core/Scripts/HeroKit.cs` | Core A | `enum HeroId { Knight, Sorcerer }`; `HeroKit.Current`; per hero: id (`"knight"`, `"sorcerer"`), name, attack skill id, life, the lists below. `-hero knight\|sorcerer` (tests) sets it before a conquest exists |
| `Core/Scripts/Techniques.cs` | Knight | `Tick(Hero, dt)`, `OnKill`, `OnHit`, `Resolve(Hero, OwnedSkill, origin, aim)`, `Tracks` (a dictionary merged into `SkillTracks.Defs`), the numbers. Empty stubs |
| `Core/Scripts/HeroTechniques.cs` | Knight | `partial class Hero`: `bool TryStartTechnique()` (stub returns false) |
| `Core/Scripts/Spells.cs` | Sorcerer | the same shape as `Techniques.cs` for the three new spells and the bolt. Empty stubs |
| `Core/Scripts/HeroStaff.cs` | Sorcerer | `partial class Hero`: `bool TryStartBolt()`, `void ResolveBolt()` (stubs) |
| `UI/Scripts/GMHeroSelectScreen.cs` | Select | empty screen class |
| `UI/Scripts/GMItemTip.cs` | Inventory | empty class: the item tooltip of section 7A |

### 2.2 Edits Core A makes in the seam (then the file has the owner in section 2.4)

- **`Hero.cs`:** the class becomes `partial`. In `TryStartAction`, after the dodge check: `if (TryStartTechnique()) return true;`
  then `if (HeroKit.Current.ranged) return TryStartBolt();`. `HpMax` starts from `HeroKit.Current.life`.
- **`Abilities.cs`:** `Tick` calls `Techniques.Tick` and `Spells.Tick` at its end; `OnKill` and `OnHit` forward to both.
  After the seam nobody edits `Abilities.cs`.
- **`BuildData.cs`:** `SkillDef` gains `string hero` (`""` shared, `"knight"`, `"sorcerer"`). The fourteen new
  `SkillDef`s from sections 3.2, 3.5 and 4.3 (the list is section 5) are added with their names, Domains, forms,
  cooldowns, powers and card lines. The existing ten
  get their `hero` value. A new `SkillDef` `bolt` (the Staff Bolt, `noDomain`, `hero = "sorcerer"`). The cleave's
  `name` becomes "Weapon Attack" (decided; section 3; its id stays `cleave` so old saves load).
- **`Build.cs`:** `attack` is built from `HeroKit.Current.attackId`. `CanLearn` also needs
  `skill.hero == "" || skill.hero == HeroKit.Current.id`. The `Crowd` list becomes per hero (Knight: `harvest`,
  `gravecircle`, `rimesweep`, `gravequake`, `rimestomp`; Sorcerer: `spikes`, `hoarfrost`, `gravecircle`, `redtide`). The passive
  filter reads `HeroKit` (the Knight-Marshal never sees Marrow or Splinters, as today; the Sorcerer sees all 16).
  `strikeCount` and its repeat are removed.
- **`SkillTracks.cs`:** `Defs` also reads `Techniques.Tracks` and `Spells.Tracks`; `Every`, `Radius` and `Rows` fall
  through to `Techniques` / `Spells` for ids they do not know. Fervour's `sub` becomes "Faster attacks".
- **`Weapons.cs`:** `WeaponType.Staff` and an empty `Weapons.Staff` kind (the Sorcerer lane fills it).
- **`Enemy.cs`:** `public void ApplySlow(float share, float seconds)` (moves at `1 - share` speed; does not stack with
  itself; Chill still applies on top). Withering Glyph needs it and there is no slow today that is not Chill.
- **`Core/Editor/GMCoreBuild.cs`** (Core A only, all step): the new clip keys of section 2.5 registered in `Generate`.
- **The word "Inventory" (owner, 2026-11-28).** The gear screen's name changes where the player reads it, in the
  four files outside the Inventory lane: `UI/Editor/GMUIBuilderBattle.cs` (the old map's button, "Inventory  (G)"),
  `UI/Editor/GMUIBuilderSheet.cs` (the pause menu's button, "Inventory"), `UI/Scripts/GMConquestLayouts.cs` (both
  map buttons, "Inventory (G)") and `UI/Scripts/GMMapWords.cs` (the button's tooltip title, "Inventory"). Code names
  do not change (`GMArmoury`, `OpenArmoury`, `GameState.ArmouryOpen`, the `armoury` button id), so no reference
  breaks. The province site called "Armoury" (Rimewatch, `ProvinceSite.Armoury`, the "THE ARMOURY" banner) is a place
  on the map, not the screen: it keeps its name (**guess** that the owner meant the screen only).
- **`Core/Contracts/GameContract.cs`** (additive; Core A is the only writer in step 8):

| Member | Written by | Read by |
|---|---|---|
| `FlowState.ChooseHero` (added at the end of the enum) | Select | UI root |
| `GameState.HeroId` (string) | Core | every UI screen that names the hero |
| `GameState.Heroes` (`List<HeroSlotView>`: id, name, line, attackName, hasConquest, provincesHeld, provincesTotal, level, tierName) | Select | the select screen, the title |
| `GameRequests.OpenHeroes` (`Action`) | title | Select |
| `GameRequests.ContinueHero`, `GameRequests.NewConquest` (`Action<string>`: hero id) | select screen | Select |
| `GameState.HeroPreviewRT2` (RenderTexture) | Select | select screen (the second hero's preview) |

### 2.3 Fallback rule for looks and sounds
Lanes 1 and 2 call the FX and sound keys named in this brief from day one. Until the Look lane lands a key, the call
plays the "fallback" key in the tables (an effect or cue that exists today). No lane waits for another.

### 2.4 Systems with one owner

| System | Owner | Rule |
|---|---|---|
| Who the hero is; the skill lists; the card deal | `HeroKit.cs`, `BuildData.cs`, `Build.cs` (Core A, seam) | lanes ask Core A for a change; they do not edit these |
| When a skill fires | `Techniques.cs` (Knight), `Spells.cs` (Sorcerer) | `Abilities.cs` is frozen after the seam |
| The Knight-Marshal's swings, techniques and their clips | `Hero.cs`, `HeroTechniques.cs`, `Weapons.cs` (sword, axe, mace, greatsword), `TwoHandGrip.cs` (Knight) | |
| The Sorcerer's body, staff and bolt | `HeroStaff.cs`, `HeroBody.cs`, `GearLooks.cs`, `HandGrip.cs`, `Weapons.Staff`, `Skills.cs` (`Missile`), `Gear.cs`, `GearTable.cs` (Sorcerer) | the Knight lane calls `Skills.Arc`, `Area`, `Line`, `Ring` and edits none of them |
| Hits, statuses, enemy bodies | `Enemy.cs`, `Horde.cs` (Core A) | untouched after the seam |
| Level and card carry, rollback, XP, picks | `Carry.cs` battle checkpoint, `BattlePlaces.SetEntryXpBudget`, `Progression.Picks` (round 37) | untouched. Select only adds the hero to what is saved (section 6) |
| Saves on disk, the game flow | `Campaign.cs` (save part), `Carry.cs` (`Restore`), `GM.cs` (Select) | one writer of each file on disk |
| Who spawns, the battle clock, the sky, the horn | `BattlePlan`, `BattleOpening`, `BattleSky` (step 7) | untouched |
| Effects | `FX/` (Look) | lanes call keys; they add no prefabs |
| Sounds | `Audio/GMAudio*.cs`, `GMSoundBank.cs`, `Audio/Clips/` (Look) | lanes call keys; they add no clips |
| Cards, belt, Build Sheet text | `UI/Scripts/GMCard.cs`, `GMLevelUpScreen.cs`, `GMBuildSheet.cs`, `GMSkillSlot.cs`, `GMSkillTip.cs` (Look) | |
| Menus | `GMHeroSelectScreen.cs`, `GMTitleScreen.cs`, `GMCreateHeroScreen.cs`, `GMUIRoot.cs`, `UI/Editor/GMUIBuilderMenus.cs` (Select) | |
| The Inventory screen (the old Armoury), item boxes, item tooltip, item cards, Spoils, the pickup notice, rarity names and colours | `UI/Scripts/GMArmoury.cs`, `GMItemTile.cs`, `GMItemTip.cs`, `GMItemCard.cs`, `GMGear.cs`, `GMSpoils.cs`, `GMSpoilsSlot.cs`, `GMPickupNotice.cs`, `GMPreviewFit.cs`, `UI/Editor/GMUIBuilderGear.cs` (Inventory) | the Sorcerer lane owns what gear exists and what is worn (`Gear.cs`, `GearTable.cs`); the Inventory lane only shows it. It does not use or edit `GMSkillTip.cs` (Look) |
| The word on the map and pause buttons | the four files named in 2.2 (Core A, seam) | after the seam nobody in step 8 edits those lines |
| The built UI prefab `UI/GMUIRoot.prefab` | Core A | new rule for step 8: three lanes change UI builders (Select, Look, Inventory), and the prefab is one generated file of about 344,000 lines. A lane rebuilds it in its own copy for its proofs and does not merge it; Core A rebuilds it in the main project after each merge. (**Guess** that the builder gives the same prefab from the same code on every copy: Core A checks this in the seam by building twice) |
| Clip and model registration | `Core/Editor/GMCoreBuild.cs` (Core A) | |

### 2.5 Clip keys Core A registers (all files exist; paths checked)

`KI` = `Assets/Kevin Iglesias/Human Animations/Animations/Male/`. `SWD` = `Assets/Synty/AnimationSwordCombat/Animations/Sidekick/`.

| Key | File | Registered today? |
|---|---|---|
| `w_gs_turn` | `SWD/Attack/HeavyFlourish01/A_MOD_SWD_Attack_HeavyFlourish01_Neut.fbx` + `_ReturnToIdle_Neut` | yes |
| `w_sword_thrust` | `SWD/Attack/HeavyStab01/A_MOD_SWD_Attack_HeavyStab01_Neut.fbx` + return | yes |
| `h_thrust` | `SWD/Attack/LightFencing01/A_MOD_SWD_Attack_LightFencing01_Neut.fbx` + return | yes |
| `k_atk5` | `KI/Combat/1H/HumanM@Attack1H05_R.fbx` | yes |
| `k_atk2h`, `w_axe_hew`, `w_gs_b`, `w_mace_slam` | `KI/Combat/2H/HumanM@Attack2H01.fbx`, `02`, `03`, `04` | yes |
| `t_shatter` | `SWD/Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01C_Neut.fbx` + `C_ReturnToIdle_Neut` | new |
| `t_leap` | `SWD/Attack/LightLeaping01/A_MOD_SWD_Attack_LightLeaping01_Neut.fbx` + `_ReturnToIdle_Neut` | new |
| `t_flurry_gs` | `SWD/Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01B_Neut.fbx` + return | new |
| `t_kick` | `KI/Combat/Unarmed/HumanM@AttackKick01_R.fbx` | new |
| `t_barge` | `KI/Combat/Shield/HumanM@AttackShield01.fbx` | new |
| `k_c_bolt` | `KI/Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_R.fbx` | new |
| `k_c_direct`, `k_c_call`, `k_c_ground`, `k_c_ward`, `k_c_omni` | the left-hand casts and `MagicAttackOmni01` | yes |
| `k_c_ray_load`, `k_c_ray_cast` | `.../Directional/HumanM@MagicAttackDirect2H01 - Load.fbx`, `... - Cast.fbx` | new |
| `s_idle_cast`, `s_idle_pole` | `KI/Combat/Spellcasting/HumanM@CastingIdle01.fbx`; `KI/Combat/Polearm/HumanM@CombatIdlePolearm01.fbx` | new |

**Added 2026-11-28 for section 3.5** (all files exist; none has been seen on the hero). `BL` =
`Assets/Synty/AnimationBaseLocomotion/Animations/Sidekick/Masculine/`.

| Key | File | Registered today? |
|---|---|---|
| `t_stomp` | `KI/Combat/Unarmed/HumanM@AttackKick02_R.fbx` | new |
| `t_stomp_hop` | `BL/InAir/A_MOD_BL_Jump_Idle_Masc.fbx` joined with `BL/InAir/A_MOD_BL_Land_IdleHard_Masc.fbx` | new |
| `t_pommel` | `SWD/Block/A_MOD_SWD_Parry_F_PommelStrike_Neut.fbx` | new |
| `t_punch` | `KI/Combat/Unarmed/HumanM@AttackPunch01_L.fbx` | new |
| `t_cry` | `KI/Social/Emotions/HumanM@Angry01.fbx` | new |
| `t_cry_b`, `t_cry_c` | `KI/Social/Emotions/HumanM@Cheer01.fbx`; `SWD/Idle/Menacing/A_MOD_SWD_Idle_Menacing01_Enter_Neut.fbx` + `_Exit_Neut` | new |
| `t_shove` | `SWD/Block/A_MOD_SWD_Parry_F_CounterShove_Neut.fbx` | new |
| `k_sprint_F` | `KI/Movement/Sprint/HumanM@Sprint01_Forward.fbx` | yes |

---

## 3. Lane 1: Knight (copy `quick`)

**Owns:** `Techniques.cs`, `HeroTechniques.cs`, `Hero.cs`, `Weapons.cs` (the four melee kinds), `TwoHandGrip.cs`,
`Stats.cs` (attack card numbers only). **Does not touch:** `Abilities.cs`, `Skills.cs`, `Build.cs`, `BuildData.cs`,
`HeroBody.cs`, `Enemy.cs`, anything in `UI/`, `FX/` or `Audio/`.

### Gate 0: the clips on the hero (before any technique code)
None of the technique clips has played on the hero as a technique. One-hand clips on a greatsword broke the grips in
round 33. Render every row of the table in 3.2 on the hero with a sword and with a greatsword, from the battle camera
and from a close camera, with the blade path drawn (`MotionLog` gives it).
**Proof:** one contact sheet and one 3 s video per technique and weapon, plus the hit frame in clip seconds. Fable or the
lead passes each one. A clip that fails takes its fallback from the table. If both fail the technique waits and the
rest go on.

**Gate 0, second sheet (added 2026-11-28): the new clips of section 3.5.** The same render, for every row of the
clip table in 3.5: `t_stomp` and `t_stomp_hop` side by side; `t_pommel` and `t_punch`; `t_cry`, `t_cry_b` and
`t_cry_c`; `k_sprint_F` into `t_barge` and into `t_shove`. Each with a sword and with a greatsword, from the battle
camera and close. What to look for is written beside each clip in 3.5. One more render, not a skill: the **whirlwind
test** (3.5). The first sheet does not wait for the second: wave 1 (the seven techniques) starts as its own rows pass.

### 3.1 The weapon attack and its cards
The combo is unchanged: three swings and the type's rules (sword, axe, mace, greatsword), aimed for you. The attack's
`SkillDef` keeps the id `cleave`; its card name is **Weapon Attack** (decided, 2026-11-28).

| Card | Kind | Times | Card text | Rule (start value) |
|---|---|---|---|---|
| More damage | small, `Dmg` | 4 | "Your swings hit harder." | every swing and every cleave +12% each |
| Faster swings | small, `Speed` | 3 | "You swing faster." | swing speed +8% each (multiplies `Stats.AttackSpeed`) |
| Longer reach | small, `Area` | 3 | "Your swings reach further." | swings +0.2 m each; the cleave +0.4 m each (as today) |
| One more foe | small, `Count` | 2 | "Each swing hits one more foe." | +1 foe a swing each (and +12 degrees of arc, as the gear line does) |
| **Marshal's Cleave** | Mastery | 1 | "Every third swing becomes a wide cleave that staggers and throws foes back." | after 3 small cards. Today's cleave, by weapon type (`SkillTracks.CleaveForm`) |
| **Shockwave** | big, `Extra`, after the Mastery | 1 | "Each cleave sends a shockwave ahead." | 3.2 m ahead, 60% of the cleave (today's Mastery effect). Shown in the Mastery frame |
| **Relentless** | Capstone | 1 | "Every second swing cleaves." | after the Mastery and 6 small cards |
| **Sundering Verdict** | Evolution | 1 | "The cleave becomes three shockwaves rolling ahead." | after the Mastery and 6 small cards; 10 m, as today |

- 12 small cards and 4 big ones. The "Throws further" track is dropped.
- **What changes for the player:** a new conquest starts with no cleave. It arrives as the Mastery, usually by pick 4
  to 6 of battle 1. This is the biggest change to the approved Knight-Marshal. **Decided (owner, 2026-11-28): the
  Cleave is earned as the attack's Mastery card.** The side-by-side build stays, so he can still feel both.
- "Every third Strike repeats" is gone. No other hidden rule.

### 3.2 The seven techniques (and Red Harvest)

**How a technique fires.** `Techniques.Tick` decides one is due (its cooldown is up and its trigger is true) and
queues it. `Hero.TryStartTechnique` starts the queued one when the hero is free or at the combo's cancel window, through
`StartAttack(State.Cast, clipKey, hitAfter)`. The blow lands on the clip's hit frame through `Techniques.Resolve`. Rules:
- one technique in the queue; at least 1.2 s between two techniques, so the combo is still seen;
- the legs keep moving (upper-body split, as swings do), except where the table says "plants";
- a roll cancels a technique before its hit frame and gives the cooldown back;
- a technique never fires in the first 0.5 s after a roll;
- techniques use the weapon held: reach and damage do not read the weapon type, the clip does.

**Clips.** 1H = sword, axe, mace. GS = greatsword.

| Technique (id) | Domain | Clip 1H | Clip GS | Fallback |
|---|---|---|---|---|
| Rime Sweep (`rimesweep`) | Frost | `w_gs_turn` (Synty `HeavyFlourish01`) | `w_gs_turn` | `w_gs_b` (Kevin `Attack2H03`) |
| Shatterblow (`shatterblow`) | Frost | `t_shatter` (Synty `HeavyCombo01C`) | `k_atk2h` (Kevin `Attack2H01`) | `k_atk5` (Kevin `Attack1H05_R`) |
| Marking Thrust (`markingthrust`) | Hex | `w_sword_thrust` (Synty `HeavyStab01`) | `w_sword_thrust` | `k_atk1` (Kevin `Attack1H01_R`, the stab) |
| Headsman's Leap (`headsmansleap`) | Hex | `t_leap` (Synty `LightLeaping01`) | `w_mace_slam` (Kevin `Attack2H04`, the leap slam) | `w_mace_slam` for both |
| Rending Flurry (`rendingflurry`) | Blood | `h_thrust` (Synty `LightFencing01`) | `t_flurry_gs` (Synty `HeavyCombo01B`, two cuts) | `k_atk4` then `k_atk3` chained |
| Bonebreaker (`bonebreaker`) | Bone | `t_kick` (Kevin `AttackKick01_R`), plants 0.3 s | `t_kick` | `t_barge` (Kevin `AttackShield01`, played as a shoulder barge: no shield until step 9) |
| Grave Quake (`gravequake`) | Bone | `k_atk5` (Kevin `Attack1H05_R`) | `w_axe_hew` (Kevin `Attack2H02`) | `w_mace_slam` |
| Red Harvest (`harvest`) | Blood | today's body spin (`Hero.BodySpin`) | the same | none needed |

**Decided (owner, 2026-11-28):** Bonebreaker is a kick until step 9 brings shields. Step 9 gives it the shield bash
(`AttackShield01` with a shield worn). Its second fallback, after `t_barge`, is `t_shove` (Synty
`Parry_F_CounterShove`, a shove with the free hand; **not seen**).

**Numbers.** Power is a multiple of the base hit. "Sooner" = the cooldown −10% a card. Every technique has `Dmg` x4
("More damage", +25% each, as `SkillTracks.Power`) unless said.

| Technique | Fires | Hit shape | Power | Status | Small cards | Mastery |
|---|---|---|---|---|---|---|
| Rime Sweep | every 5 s, when 3 or more foes are within 3.5 m | arc 200 degrees, 3.4 m, no foe limit, knock 0.8 | 1.6 | Chill 2 stacks | Longer reach x3 (+0.3 m), Sooner x3 | **Rime Wake:** "The sweep leaves a strip of frost that hurts and Chills." (a 2 m wide frost zone along the arc for 3 s, 30% a tick) |
| Shatterblow | every 7 s; aims at the nearest frozen foe within 3 m, else the nearest foe | arc 70 degrees, 2.8 m, 3 foes, stagger | 2.6 | a frozen foe it hits takes double, shatters, and hurts foes within 3 m for 1.5 and Chills them 1 stack | Wider shatter x3 (+0.4 m), Sooner x3 | **Cold Snap:** "If no frozen foe is hit, the first foe struck freezes." (1.5 s; captains, elites, Wardens and Lords are Chilled 2 stacks instead) |
| Marking Thrust | every 4 s, toward the thickest crowd within 5 m (`Hero.DensestDirection`) | line 4.5 m long, 1.0 m wide, no foe limit, knock 0.6 | 1.8 | Curse 6 s | Longer x3 (+0.6 m), Sooner x3 | **Deep Mark:** "The first foe in the line takes half again as much, and its Curse lasts twice as long." |
| Headsman's Leap | every 9 s, when 5 or more foes stand together 3.5 to 9 m away, within 60 degrees of where you are moving or facing | leap 0.35 s to the crowd's centre, then a ring 3.2 m, stagger 0.4 s, knock 1.2 | 2.4 | Curse 6 s | Wider x3 (+0.35 m), Sooner x3 | **Final Stroke:** "Cursed foes take half again as much from the landing." |
| Rending Flurry | every 4.5 s, when a foe is within 2.6 m | three cuts 0.12 s apart, arc 90 degrees, 2.6 m, 3 foes each | 0.7 a cut | Bleed: 40% of each cut over 3 s | Sooner x3, One more cut x2 | **Deep Cuts:** "Its Bleed lasts twice as long." |
| Bonebreaker | every 6 s, at the nearest foe within 2.2 m; a captain, elite or Warden in reach is picked first | cone 60 degrees, 2.4 m, 3 foes, knock 2.6 | 1.4 | Brittle 5 s | Throws further x2 (+0.6 knock), Sooner x3 | **Scatter:** "A thrown foe makes foes Brittle where it lands." (1.5 m round the landing point) |
| Grave Quake | every 8 s, when 4 or more foes are within 3.5 m | ring 3.5 m round you, stagger 0.5 s | 1.5 | Brittle 5 s | Wider x3 (+0.35 m), Sooner x3 | **Aftershock:** "A second, wider quake follows." (0.4 s later, radius x1.5, 60%) |
| Red Harvest | as today (`SkillTracks.HarvestNeed`) | as today | 2.0 | as today | as today | Blood Tide, as today |

- The leap moves the hero by code (as `Hero.SigilStep` does), never by root motion. It lands only on walkable ground
  (`NavGrid`), never outside a duel ring (`Hero.RingActive`), never off a March road. If no legal landing point exists
  it does not fire. The hero can be hit during the leap. **Decided (owner, 2026-11-28): Headsman's Leap fires by
  itself** when its rule is true; there is no "hold a move key" rule.
- No Capstones or Evolutions on the techniques in step 8 (today only the cleave and Rime Lance have them).
  **Decided (owner, 2026-11-28): the big upgrade cards come in step 9.**
- **Mastery names (decided: they stay unless I see a clash).** I searched the game's strings for each name. One
  clash: "Executioner" (Headsman's Leap) against the item "Executioner's Greatsword" (`GearTable`), which a player
  can hold while reading the card. That Mastery is renamed **Final Stroke**. The rest stay: Rime Wake, Cold Snap,
  Deep Mark, Deep Cuts, Scatter, Aftershock, Lingering Glyph, Bloodletting, Undertow. Two near misses kept on
  purpose: Deep Mark and Deep Cuts sit on different skills in different Domains; "Forked Bolt" (the bolt's Capstone)
  and "Forked Grave" (in `SkillTracks` today) both mean "it splits".
- Card lines (already in `BuildData` from the seam, 110 characters at most, no numbers):

| Skill | Card line |
|---|---|
| Rime Sweep | "A wide low sweep. Everything it hits is Chilled." |
| Shatterblow | "An overhead blow. A frozen foe hit by it shatters and hurts those around it." |
| Marking Thrust | "A long thrust through a line of foes. All of them are Cursed." |
| Headsman's Leap | "You leap into the thickest crowd ahead and strike. Foes hit are Cursed." |
| Rending Flurry | "Three fast cuts in front of you. Foes hit Bleed." |
| Bonebreaker | "A kick that throws foes back and makes them Brittle." |
| Grave Quake | "You drive your weapon into the ground. Foes around you stagger and turn Brittle." |

### 3.3 Effects and sounds the Knight lane calls
Keys and their owned prefabs are in section 9.2. Sound cue id = the skill id (`GMAudio.Play(id, position)`), as today.

### 3.4 Tests
`-autotest` with `-hero knight`. New: `-technique <id>` gives the hero that technique at battle start and logs every
fire (`[Technique] rimesweep t=12.4 foes=5 dmg=...`). `-weapon greatsword` already exists.

### 3.5 More melee skills (owner, 2026-11-28: "Create melee skills: whirlwind if we have animations, stomp? Etc")

#### The clip audit
I searched every `.fbx` and `.anim` under `Assets/` by name. The animation we own is: Synty Sword Combat (`SWD`),
Synty Base Locomotion (`BL`), Synty Idles (`Assets/Synty/AnimationIdles/Animations/Sidekick/Masculine/`, `IDL` below),
Synty Bow Combat, and Kevin Iglesias Human Animations (`KI`). Nothing else. I read file names and the project's code;
I could not play a clip, so "what it shows" for a clip the game does not use yet is a **guess from the name** and the
clip is **not seen**.

Two facts hold for every row:
- **Root motion.** Synty Sword Combat ships each attack twice: in place (`..._Neut.fbx`) and with root motion
  (`..._RM_Neut.fbx`; the leap also has `_RMH` and `_RMV`). Kevin Iglesias attacks, kicks, punches and emotions are
  in place only; his `[RM]` files exist for walking, running, jumping and rolling. The game never uses root motion
  (`Anim.cs` sets `applyRootMotion = false`): the hero is moved by code. So every skill uses the in-place file.
- **The hero's rig.** Both packs are humanoid clips and already play on the hero (the combo is Synty `LightCombo01`,
  the axe and mace swings are Kevin `Attack1H`). Synty Idles clips play on enemies today (`r36_aggressive`); on the
  hero they are **not seen**.

| Move | Owned clip (under `Assets/`) | What it shows | Used today |
|---|---|---|---|
| **Spin, whirlwind** | none | No clip in any pack spins the body. `GMCoreBuild.cs` already says so: "Synty Sword Combat has no spin" | Red Harvest fakes it: the wide backhand `SWD/Attack/LightCombo01/A_MOD_SWD_Attack_LightCombo01B_Neut.fbx` (`h_spin`) while code turns the body once (`Hero.BodySpin`) |
| Turning cut (the nearest thing) | `SWD/Attack/HeavyFlourish01/A_MOD_SWD_Attack_HeavyFlourish01_Neut.fbx` (`w_gs_turn`) | one wide turning cut, not a spin | the greatsword's finisher; Rime Sweep |
| Sword twirl in the hand | `SWD/Idle/Fidgets/A_MOD_SWD_Idle_Flourish01_Neut.fbx` | an idle flourish; the body does not turn (**guess**, **not seen** on the hero) | enemies (`r36_flourish`) |
| **Stomp** | `KI/Combat/Unarmed/HumanM@AttackKick02_R.fbx` (also `_L`) | a second kick; whether it goes down like a stamp or forward is **not seen** | no |
| Stomp, by a hop | `BL/InAir/A_MOD_BL_Jump_Idle_Masc.fbx` then `BL/InAir/A_MOD_BL_Land_IdleHard_Masc.fbx` | a jump on the spot and a hard landing (**not seen** as an attack) | no |
| Kick at the ground | `IDL/Bored/Actions/A_MOD_IDL_Bored_KickGround_Masc.fbx` | a bored scuff of the foot (**guess**): wrong mood, not proposed | no |
| **Ground slam with the weapon** | `KI/Combat/1H/HumanM@Attack1H05_R.fbx` (`k_atk5`), `KI/Combat/2H/HumanM@Attack2H02.fbx` (`w_axe_hew`), `KI/Combat/2H/HumanM@Attack2H04.fbx` (`w_mace_slam`), `SWD/Attack/HeavyCombo01/A_MOD_SWD_Attack_HeavyCombo01C_Neut.fbx` (`e_slam`, `t_shatter`) | overhead blows that end low | combo swings; Grave Quake, Shatterblow |
| **Leap slam** | `SWD/Attack/LightLeaping01/A_MOD_SWD_Attack_LightLeaping01_Neut.fbx` (`t_leap`); `KI/Combat/2H/HumanM@Attack2H04.fbx` | a leaping cut | Headsman's Leap; enemies (`r36_leaping`, `l_leap`) |
| **Charge, shoulder rush** | `KI/Movement/Sprint/HumanM@Sprint01_Forward.fbx` (`k_sprint_F`) into `KI/Combat/Shield/HumanM@AttackShield01.fbx` (`t_barge`; `AttackShield02.fbx` is a second take) | a sprint, then a bash with the shield arm (no shield until step 9, so it must read as a shoulder; **not seen**) | the sprint is the run's fast variant; the bash is new |
| Shove | `SWD/Block/A_MOD_SWD_Parry_F_CounterShove_Neut.fbx` | a parry that ends in a shove (**not seen**; it may open in a guard pose) | no |
| **Pommel blow** | `SWD/Block/A_MOD_SWD_Parry_F_PommelStrike_Neut.fbx` | a parry that ends in a blow with the sword's pommel (**not seen**; it may open in a guard pose) | no |
| Punch with the free hand | `KI/Combat/Unarmed/HumanM@AttackPunch01_L.fbx` (`02_L`, `03_L` are other takes) | a left-hand punch (**not seen**) | no |
| Kick | `KI/Combat/Unarmed/HumanM@AttackKick01_R.fbx` (`t_kick`) | a kick (**not seen**) | Bonebreaker (this brief) |
| **War cry, taunt** | `KI/Social/Emotions/HumanM@Angry01.fbx`, `Angry02.fbx`, `Cheer01.fbx`, `Cheer02.fbx`; `SWD/Idle/Menacing/A_MOD_SWD_Idle_Menacing01_Enter_Neut.fbx`, `_Loop_Neut`, `_Exit_Neut`; `IDL/Posture/Stances/A_MOD_IDL_Posture_Aggressive_Enter_Masc.fbx`, `_Loop_Masc`, `_Exit_Masc`; `KI/Combat/HumanM@CombatIdle01_Action01_R.fbx` | no clip is named "roar" or "taunt". These are an angry gesture, a cheer, a menacing stance, an aggressive stance and an idle action (all **not seen** on the hero) | the aggressive stance is on enemies (`r36_aggressive`) |
| **Sweep** | `KI/Combat/2H/HumanM@Attack2H03.fbx` (`w_gs_b`), `KI/Combat/1H/HumanM@Attack1H01_R.fbx` (`k_atk1`), `HeavyFlourish01` | wide cuts | combo swings; Rime Sweep |
| Thrust | `SWD/Attack/HeavyStab01/A_MOD_SWD_Attack_HeavyStab01_Neut.fbx`, `SWD/Attack/LightFencing01/A_MOD_SWD_Attack_LightFencing01_Neut.fbx` | stabs | Marking Thrust, Rending Flurry |
| Two-weapon cuts | `KI/Combat/1H/HumanM@AttackDW01.fbx`, `AttackDW02.fbx` | need a weapon in each hand: not usable | no |
| Polearm cuts | `KI/Combat/Polearm/HumanM@AttackPolearm01.fbx` to `04` | need a polearm grip: not usable | no |

**Whirlwind: no.** We own no spin clip, so by the owner's own condition there is no Whirlwind technique in step 8.
Red Harvest is the Knight-Marshal's spin already and stays as it is. What a Whirlwind would take: a bought
sword-spin clip (none picked; nothing is bought without the owner's yes), or accepting a body turned by code. To let
the owner judge the second without building a skill, Gate 0 renders one **whirlwind test**: the body turned three
times in 1.2 s by the code Red Harvest uses (`Hero.BodySpin`), the arms held at the widest frame of `w_gs_turn`,
the legs running. Owned clips and code only, no AI animation. If it reads as a real whirlwind it can become Red
Harvest's big card in step 9 (open question 1 in section 11); if it reads as a toy it is dropped.

**Stomp: Grave Quake is a ground slam with the weapon, not a stamp of the foot.** It already does a stomp's job for
Bone (a ring around you that staggers). A true foot stomp is added below as Rime Stomp, for Frost, if one of its two
clips passes Gate 0.

#### The four added techniques (wave 2)
One per Domain, so each Domain has three Knight-Marshal skills. **None of the current seven is swapped out.** The
Knight-Marshal's own list becomes 12 (it was 8); with the 3 shared skills he chooses 6 of 15.

| Technique (id) | Domain | Clip, 1H and GS | Fallback | What to look for in Gate 0 |
|---|---|---|---|---|
| Rime Stomp (`rimestomp`) | Frost | `t_stomp` (Kevin `AttackKick02_R`), plants 0.3 s | `t_stomp_hop` (Synty `Jump_Idle` + `Land_IdleHard`), then `w_mace_slam` | the foot comes down on the ground, not out at a foe; the weapon arm does not pass through the body |
| Dooming Blow (`doomingblow`) | Hex | `t_pommel` (Synty `Parry_F_PommelStrike`), upper body | `t_punch` (Kevin `AttackPunch01_L`, a blow with the gauntlet), then `k_atk3` | a short hard blow at one foe; if it opens with a long guard pose, start the clip after the parry |
| War Cry (`warcry`) | Blood | `t_cry` (Kevin `Angry01`), upper body, legs keep moving | `t_cry_b` (Kevin `Cheer01`), then `t_cry_c` (Synty `Menacing01` Enter + Exit) | a shout by a soldier with a weapon in hand: no dance, no comic fist-shake, no arm through the blade. If none passes, War Cry has no body move and plays as effect and sound only (as Bulwark does) |
| Onslaught (`onslaught`) | Bone | `k_sprint_F` (Kevin `Sprint01_Forward`) for the rush, then `t_barge` (Kevin `AttackShield01`) | `t_shove` (Synty `Parry_F_CounterShove`) for the end blow, then `t_kick` | the sprint reads as a charge with the weapon low; the end blow reads as a shoulder, not as an empty shield arm |

**Numbers** (start values, next to the seven in 3.2, whose cooldowns run 4 to 9 s and whose power runs 0.7 to 2.6).
Each has "More damage" x4 (+25% each) unless said.

| Technique | Fires | Hit shape | Power | Status | Small cards | Mastery |
|---|---|---|---|---|---|---|
| Rime Stomp | every 8 s, when 4 or more foes are within 3 m | ring 3.0 m round you, stagger 0.3 s | 1.2 | Chill 2 stacks; the 3 nearest foes freeze for 1.5 s (captains, elites, Wardens and Lords are Chilled 3 stacks instead) | Wider x3 (+0.3 m), Sooner x3 | **Deep Freeze:** "It freezes two more foes, and they stay frozen longer." (5 foes, 2.2 s) |
| Dooming Blow | every 6 s, at the strongest foe within 2.4 m: a captain, elite, Warden or Lord first, else the foe with the most life | one foe, stagger 0.6 s (not Lords or the Regent) | 2.2, and it is always a critical hit | Curse 8 s | Longer Curse x2 (+2 s), Sooner x3 | **Spreading Doom:** "If the foe dies while Cursed, the Curse passes to the foes around it." (3 m, Curse 6 s) |
| War Cry | every 14 s, when 6 or more foes are within 6 m, or a captain, elite, Warden or Lord is within 8 m | no hit. Foes within 4 m stagger 0.3 s (not captains, elites, Wardens, Lords) | none | for 5 s you attack 25% faster and each hit heals you a little more (+2% through `Hero.LifeSteal`, so the 3% a second cap holds) | Lasts longer x3 (+1 s), Sooner x3, Stronger x2 (+5% attack speed). No "More damage" cards | **Bloodlust:** "While the cry lasts, each kill makes it last a little longer." (+0.3 s a kill, 4 s more at most) |
| Onslaught | every 10 s, when 5 or more foes stand in a line 2 to 8 m ahead, within 45 degrees of where you are moving or facing | a rush of 6 m in 0.4 s; every foe within 1.2 m of the path is hit and knocked aside (knock 1.8); the end blow is a cone of 60 degrees, 2.4 m, knock 2.2 | 1.3 on the path, 1.6 for the end blow | Brittle 5 s | Longer x2 (+1 m), Sooner x3 | **Unstoppable:** "You take far less damage during the rush and for a moment after." (60% less, for the rush and 1.5 s) |

For comparison: Grave Quake is a 3.5 m ring, power 1.5, Brittle; Rime Sweep is a 200 degree arc, power 1.6, Chill 2
stacks; Bonebreaker is power 1.4 with knock 2.6; Headsman's Leap is power 2.4 every 9 s.

- **Onslaught moves the hero** by code, under every rule of the leap in 3.2 (walkable ground, the duel ring, the
  March road, no legal end point means no rush, the hero can be hit). The leap and the rush share one lock: neither
  fires within 3 s of the other. Like the leap it fires by itself (the owner's answer 8, applied to both).
- **War Cry never stops the legs** and does not plant. It still takes the technique slot for its clip, so the
  1.2 s gap holds.
- **Rime Stomp and Shatterblow** work together: the stomp freezes, the blow shatters. Cold Snap stays as written.
- Card lines (110 characters at most, no numbers):

| Skill | Card line |
|---|---|
| Rime Stomp | "You stamp the ground. Foes around you are Chilled and the nearest freeze." |
| Dooming Blow | "A pommel blow to the strongest foe near you. It always crits and Curses." |
| War Cry | "You roar. For a short time you attack faster and your hits heal you more." |
| Onslaught | "You charge through a line of foes. They are thrown aside and turn Brittle." |

- If Dooming Blow ends up on its fallback (the punch), its card line says "A gauntlet blow" instead of "A pommel
  blow". Core A changes the line; the lane reports which clip passed.
- **Order of work.** Wave 1 is the seven techniques of 3.2, as planned. Wave 2 is these four. Wave 2 starts when
  its Gate 0 rows pass and wave 1's number proofs are in. If wave 2 runs late, the Knight lane merges wave 1 alone
  and wave 2 follows as a second Knight merge, before the Look lane's (section 8). A wave 2 technique whose clips
  all fail Gate 0 is left out and that Domain has one skill fewer: say so in the lane notes; never use a clip
  nobody passed.

### Proofs
- **Numbers (log, 3 seeds, battle 1 and battle 4, sword and greatsword):** fires per minute per technique; foes hit
  per fire; damage share per technique and for the attack (`Hero.DamageBy`). No technique above 35% of all damage with
  one Mastery; the attack never below 25%. Report near misses; do not add rules to hit them.
- **Wave 2 numbers (the same runs, with the four techniques of 3.5):** fires per minute; for Rime Stomp the foes
  frozen per fire and how often Shatterblow then shatters one; for Dooming Blow the share of fires that hit a
  captain, elite, Warden or Lord; for War Cry the seconds a minute it is up and the life healed through it (it must
  stay under the 3% a second cap); for Onslaught the metres moved, the foes hit, and the count of rushes refused for
  want of legal ground. The leap and the rush never fire within 3 s of each other.
- **Timings:** hit frame within 0.05 s of the Gate 0 value; at least 1.2 s between techniques; a rolled-out technique
  refunds its cooldown.
- **Cards:** a fresh conquest's first hand never shows a spell (`lance`, `hoarfrost`, `witchmark`, `spikes`, `shards`,
  `glyph`, `bloodray`, `redtide`, `bolt`); over 200 dealt hands, zero spell cards; the cleave Mastery is offered after
  the third small attack card; picks in battles 1 to 5 still 12, 8, 7, 6, 6, each within 1.
- **Regression:** the swing effects per weapon type unchanged (round 20 shots side by side); the Sigil cast unchanged.
- **Shots (player build, 1920x1080, battle camera and zoomed in):** each technique at its hit frame with a sword and
  with a greatsword; each Mastery; the attack with and without the cleave; a red captain beside a Frost and a Blood
  technique, to show the colours do not clash.
- **Video (player build, with sound):** 60 s of battle 4 with four techniques owned; 20 s per technique alone
  (eleven techniques with wave 2); the whirlwind test, 10 s, in a crowd.
- **The owner's re-approval:** a player build where battle 1 can be played as today's Knight-Marshal (`-oldknight`:
  the cleave from swing one, the old spell list) and as the new one, for a side-by-side feel check.

---

## 4. Lane 2: Sorcerer (copy `carry`)

**Owns:** `Spells.cs`, `HeroStaff.cs`, `HeroBody.cs`, `GearLooks.cs`, `HandGrip.cs`, `Weapons.cs` (the `Staff` kind
only), `Skills.cs` (`Missile` and the zone code), `Gear.cs`, `GearTable.cs`, `HeroPreview.cs`. **Does not touch:**
`Hero.cs` beyond its own partial file, `Techniques.cs`, `Abilities.cs`, `Build.cs`, `Enemy.cs`, `UI/`, `FX/`, `Audio/`.

### Gate 0: the body, the staff, the cast (before any spell code)
**Found in the project:**
- Sidekick Fantasy Sorcerers is there: `Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/FantasySorcerers`,
  131 parts. Outfits 01 to 06 are whole (6 torsos `10TORS`, 6 hips, 6 pairs each of lower arms, hands, legs and feet,
  8 head pieces `22AHED`, 10 back pieces `24ABAC`). Outfits 07 to 10 are a few extra parts each.
- Staff models are there, 10: `Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Staff_01.prefab`;
  `Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Staff_01.prefab`, `_02`, `_03`;
  `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Staff_01.prefab` to `_06`. Staff icons exist in
  `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/Icons_Weapons/` (`ICON_SM_Wep_Staff_01_DarkFantasy`,
  `ICON_SM_Wep_Staff_Gem_01_Dungeon`, and others).
- A staff seat exists for enemies: `R36AnimCheck.SeatHaftedLong` (grip at 40% of the length, `Library.Model.staffGrip`)
  and `R36AnimGrip`. The hero has none: round 18 found staffs sit sideways in the sword grip.
- **Not found:** any staff-swing clip set. Kevin Iglesias `Combat/Polearm` has `AttackPolearm01` to `04` and
  `CombatIdlePolearm01`; they are not used by this design (the Sorcerer never swings).
- Nothing needs buying.

**Render and pick:**
1. **Robes:** a line-up of outfits 01 to 06 on the hero skeleton, hood up and hood down, from the battle camera and
   close. Cloth colours through the pack's colour map, as `clothColorMap` does for the Knight-Marshal's plain clothes:
   dark indigo cloth, worn leather, tarnished brass. Not grey, not bright purple (it would read as Hex), no red.
   **Decided (owner, 2026-11-28): the Sorcerer starts in the plainest outfit, in dark indigo.** The lead names which
   of the six is the plainest from this line-up; the owner is not asked again.
2. **Staff grip:** staff in the right hand, upright, held at 40% of its length, foot of the staff off the ground while
   running. Use the enemy seat's method on the hero (`HandGrip` closes the fingers). Render idle, run, roll and the
   bolt cast with `SM_Wep_Staff_01` (Dark Fantasy) and `SM_Wep_Staff_02` (Dark Fortress).
3. **Idle:** `s_idle_cast` against `s_idle_pole` against today's `k_idle`. Pick the one where the staff does not cut
   through the robe.
4. **Two-hand casts with a staff held:** `k_c_ray_load` / `k_c_ray_cast` and `k_c_omni`. If the staff cuts through
   the body, the fallbacks are the left-hand clips `k_c_direct` and `k_c_call`.
**Proof:** contact sheets and 3 s videos for each. Fable or the lead passes them.

### 4.1 The Sorcerer's body and numbers

| | Knight-Marshal (today) | Sorcerer (start value) |
|---|---|---|
| Life | 320 | 240 |
| Built-in bonus | +8% damage, 8% less damage taken (`Stats.MarshalBaseBonus`) | none |
| Run speed | 4.8 m/s | 4.8 m/s |
| Rolls, flasks | 2, 3 | 2, 3 |
| Weapon | sword, axe, mace, greatsword | staff |
| Lord's Sigil | yes | yes (the full two-handed cast, as today) |

- **Start gear:** a starter staff, "Apprentice's Staff" (`GearTable`, like `Starter`: `starter = true`, no lines,
  `weaponType = Staff`, model Dark Fantasy `SM_Wep_Staff_01`, icon `ICON_SM_Wep_Staff_01_DarkFantasy`). The robe is the
  Sorcerer's plain clothes, not an item.
- **Gear in step 8.** `ItemDef` gains `hero` (`""` both). Today's 9 weapons, 7 armours and 6 helms are the
  Knight-Marshal's. Gloves, boots and trinkets are shared. `Gear` keeps one stash and one Grave-iron count for both
  heroes, and a worn set per hero (section 6.3). A drop is rolled for the hero you are playing: for the Sorcerer a
  weapon, armour or helm roll is re-rolled into a shared slot until step 9 adds his items. **Decided (owner,
  2026-11-28): Sorcerer loot is gloves, boots and trinkets until step 9.**
- A Knight-Marshal armour or helm look is never drawn on the Sorcerer, and the other way round.

### 4.2 The Staff Bolt and its cards
`Weapons.Staff` has one move, "bolt". `Hero.TryStartBolt` starts it when a foe is in range; the clip `k_c_bolt`
plays on the upper body only, so the legs never stop; the bolt leaves the staff head on the cast frame
(`Missile.Fire`). Auto-aim picks the nearest foe within 14 m, a Lord or the Regent first, as `Abilities.ProjectileTarget`
does. With auto-aim off (F) the bolt flies at the cursor.

| | Start value |
|---|---|
| Every | 1.0 s (Fervour and Blood points speed it up, as they speed swings) |
| Damage | 1.3 x the base hit (Marrow and Bone points raise it, as for any projectile) |
| Passes through | 1 foe (so it hits 2) |
| Speed, range | 22 m/s, 14 m |
| Critical hits | the normal chance |

| Card | Kind | Times | Card text | Rule |
|---|---|---|---|---|
| More damage | small, `Dmg` | 4 | "Your bolts hit harder." | +25% each |
| Faster | small, `Speed` | 3 | "You fire bolts faster." | −10% of the interval each |
| Passes through one more | small, `Count` | 3 | "Each bolt passes through one more foe." | +1 each |
| **Bursting Bolt** | Mastery | 1 | "Every third bolt bursts in a small area." | 2.2 m, 80% of the bolt |
| Bigger burst | small, `Area`, after the Mastery | 2 | "The burst is wider." | +0.5 m each |
| **Forked Bolt** | Capstone | 1 | "On its first kill a bolt splits into three." | the `fork` code in `Missile` |
| **Bolt Storm** | Evolution | 1 | "Every bolt is a fan of three." | the `volley` code in `Skills.Projectile`, each at 60% |

12 small cards and 3 big ones. Splinters ("One more") adds a bolt to the fan, as it does for shards.

### 4.3 The spells

**The five that exist** move over unchanged in rule and number: Rime Lance (`lance`), Hoarfrost Field (`hoarfrost`),
Witchmark (`witchmark`), Grave Spikes (`spikes`), Marrow Shards (`shards`). Their body move is today's left-hand flick
(`Hero.Flick`), with the staff in the right hand.

**The three new ones.** Each has `Dmg` x4.

| Spell (id) | Domain | Fires | What it does (start values) | Clip | Small cards | Mastery |
|---|---|---|---|---|---|---|
| Withering Glyph (`glyph`) | Hex | every 7 s; placed on the thickest crowd within 12 m (`Hero.DensestCluster`), else 3 m in front of the nearest foe | A rune 2.2 m wide arms in 0.4 s. When a foe steps on it, it goes off: 3 m burst, power 1.8, Curse 6 s, `ApplySlow(0.4, 3 s)`. Unsprung, it fades after 6 s. Two may lie at once | `k_c_ground` (Kevin `MagicAttackGround01_L`), upper body | Wider x3 (+0.3 m), Sooner x3, One more glyph x2 | **Lingering Glyph:** "The glyph goes off three times before it fades." (1 s apart) |
| Blood Ray (`bloodray`) | Blood | every 6 s, toward the thickest crowd within 10 m (`Hero.DensestDirection`) | A beam 10 m long and 1.0 m wide, held 1.5 s. It hits every 0.25 s for power 0.35; foes in it Bleed (30% of each hit over 3 s); each hit heals you through `Hero.LifeSteal` (so the 3% a second cap holds). While it is held you move at 70% speed and the beam turns with you at 60 degrees a second | `k_c_ray_load`, hold, `k_c_ray_cast` (Kevin `MagicAttackDirect2H01`); fallback `k_c_direct` | Lasts longer x3 (+0.4 s), Sooner x3, Wider x2 (+0.3 m) | **Bloodletting:** "A foe killed by the ray bursts and makes those around it Bleed." (2 m, 50%) |
| Red Tide (`redtide`) | Blood | every 10 s, when 5 or more foes are within 3 m, or when you are hit with 3 or more within 3 m | A blast round you: 4.5 m, power 1.6, knock 3.0 (about 3.5 m), Bleed 40% over 3 s. Your way out when cornered | `k_c_omni` (Kevin `MagicAttackOmni01`), upper body; fallback `k_c_call` | Wider x3 (+0.45 m), Sooner x3 | **Undertow:** "A moment later the tide pulls nearby XP to you and heals you for each Bleeding foe." (1 s later; XP within 8 m; 3% of life a foe, 15% at most) |

Card lines:

| Skill | Card line |
|---|---|
| Staff Bolt | "A bolt flies from your staff at the nearest foe and passes through it." |
| Withering Glyph | "A rune on the ground. It goes off when stepped on, Cursing and slowing foes." |
| Blood Ray | "A beam held on one line. Foes in it Bleed and you are healed a little." |
| Red Tide | "A blast around you. Foes are thrown back and Bleed." |

### 4.4 The horde against a hero who backs away
No new enemy rule in step 8. Measure first (proofs). The two risks are a bot that circles for ever and takes nothing,
and a hero who dies as soon as he is boxed in. The levers, in order, are the Sorcerer's life, the bolt's damage and
Red Tide's cooldown. Enemy numbers stay `BattlePlan`'s.

### Proofs
- **Numbers (bot, `-hero sorcerer`, 3 seeds, battles 1 to 5 of one conquest):** bolts a minute; foes hit a bolt; damage
  share of the bolt and of each spell; damage taken a minute against the Knight-Marshal's on the same seeds; deaths;
  levels gained 12, 8, 7, 6, 6, each within 1 (the XP budget is untouched: show the empty diff). A bot that only
  circles: kills a minute and damage taken, reported.
- **Timings:** the bolt leaves within 0.05 s of the cast frame; the legs never stop during a bolt (foot speed log);
  the ray holds 1.5 s; a glyph arms in 0.4 s.
- **Cards:** over 200 dealt hands, zero technique cards (`rimesweep`, `shatterblow`, `markingthrust`, `headsmansleap`,
  `rendingflurry`, `bonebreaker`, `gravequake`, `harvest`, and wave 2's `rimestomp`, `doomingblow`, `warcry`,
  `onslaught`) and no Weapon Attack card.
- **Gear:** 50 drops as the Sorcerer: none is a Knight-Marshal weapon, armour or helm; the Knight-Marshal's worn set
  is unchanged after the Sorcerer changes his.
- **Regression:** the Knight-Marshal's body, sword seat and greatsword seat unchanged (round 33 shots side by side).
- **Shots (player build):** the Sorcerer idle, running, rolling, firing; the staff in the hand from four sides, close;
  each new spell at its peak from the battle camera; the bolt in a crowd of 80; the Sorcerer beside a red captain and
  in act 3's dark sky; the Inventory with the Sorcerer in it (after the Inventory lane's merge; before it, the
  old screen).
- **Video (player build, with sound):** battle 1 start to 2:30 as the Sorcerer; 20 s per new spell.

---

## 5. The skill lists (the data Core A puts in `BuildData` in the seam)

`form`, `cooldown` and `power` as `SkillDef` fields. Icons: the fallback is an icon key that exists today; the Look lane
replaces it (section 9).

| id | Name | Hero | Domain | Form | Cooldown | Power | Fallback icon |
|---|---|---|---|---|---|---|---|
| `cleave` | Weapon Attack | knight | none | Strike | 4 | 2.6 | `attack` |
| `bolt` | Staff Bolt | sorcerer | none | Projectile | 1 | 1.3 | `curse` |
| `rimesweep` | Rime Sweep | knight | Frost | Strike | 5 | 1.6 | `cold` |
| `shatterblow` | Shatterblow | knight | Frost | Strike | 7 | 2.6 | `ice` |
| `markingthrust` | Marking Thrust | knight | Hex | Strike | 4 | 1.8 | `curse` |
| `headsmansleap` | Headsman's Leap | knight | Hex | Strike | 9 | 2.4 | `curse3` |
| `harvest` | Red Harvest | knight | Blood | Strike | 0 | 2.0 | `bleed` |
| `rendingflurry` | Rending Flurry | knight | Blood | Strike | 4.5 | 0.7 | `bleed` |
| `bonebreaker` | Bonebreaker | knight | Bone | Strike | 6 | 1.4 | `bones` |
| `gravequake` | Grave Quake | knight | Bone | Strike | 8 | 1.5 | `dead` |
| `rimestomp` | Rime Stomp (wave 2) | knight | Frost | Strike | 8 | 1.2 | `cold` |
| `doomingblow` | Dooming Blow (wave 2) | knight | Hex | Strike | 6 | 2.2 | `curse` |
| `warcry` | War Cry (wave 2) | knight | Blood | Ward | 14 | 0 | `vampiric` |
| `onslaught` | Onslaught (wave 2) | knight | Bone | Strike | 10 | 1.3 | `bones` |
| `lance` | Rime Lance | sorcerer | Frost | Projectile | 2.5 | 1.6 | `ice` |
| `hoarfrost` | Hoarfrost Field | sorcerer | Frost | Zone | 6 | 0.55 | `cold` |
| `witchmark` | Witchmark | sorcerer | Hex | Projectile | 3 | 1.5 | `curse` |
| `glyph` | Withering Glyph | sorcerer | Hex | Zone | 7 | 1.8 | `curse3` |
| `bloodray` | Blood Ray | sorcerer | Blood | Projectile | 6 | 0.35 | `bleed` |
| `redtide` | Red Tide | sorcerer | Blood | Zone | 10 | 1.6 | `vampiric` |
| `spikes` | Grave Spikes | sorcerer | Bone | Strike | 5 | 1.5 | `bones` |
| `shards` | Marrow Shards | sorcerer | Bone | Projectile | 1 | 0.9 | `dead` |
| `bulwark` | Bulwark | shared | none | Ward | 8 | 1.4 | `fortify` |
| `gravecircle` | Grave Circle | shared | Hex | Zone | 5 | 0.5 | `curse3` |
| `aegis` | Crimson Aegis | shared | Blood | Ward | 0 | 1.2 | `vampiric` |

- The Sorcerer chooses 6 of 11. The Knight-Marshal chooses 6 of 15 once wave 2 is in (6 of 11 before it): three of
  his own per Domain, where the Sorcerer has two. Six slots, no replacing, as decided. The uneven lists are open
  question 3 in section 11.
- War Cry's form is `Ward` (a timed effect on the hero) and its power is not used (**guess** at how the field is
  read for a Ward: Core A sets what the code needs). A wave 2 `SkillDef` whose technique fails Gate 0 is taken out
  of the list by Core A, so it is never dealt.
- New skills appear only from Domains you hold points in (or the attacked province's Domains, the round 37 default);
  Bulwark can always appear. Unchanged.
- Bulwark keeps today's ward and no body move for both heroes. The shield raise (`BlockShield01`) waits for the shield
  in step 9.
- Two Hex skills are shared-or-own for each hero (Grave Circle is shared), so Hex offers three per hero. That is the
  design's list, kept as written.

---

## 6. Lane 3: Select (copy `domains`)

**Owns:** `GM.cs`, `Campaign.cs` (the save part), `Carry.cs`, `GMHeroSelectScreen.cs`, `GMTitleScreen.cs`,
`GMCreateHeroScreen.cs`, `GMUIRoot.cs`, `UI/Editor/GMUIBuilderMenus.cs`. **Does not touch:** `Build.cs`, `Hero.cs`,
`HeroBody.cs`, `Gear.cs` (it asks the Sorcerer lane for the worn-set call), the map screen, `FX/`, `Audio/`.

### 6.1 The flow
- **Title:** "Continue" (shown when any conquest exists; it resumes the hero you played last), "Heroes", "Options",
  "Credits", "Quit". "New game" is replaced by "Heroes".
- **Heroes screen** (`FlowState.ChooseHero`): two panels side by side, the Knight-Marshal left, the Sorcerer right.
  Both are open from the start.

| On each panel | Knight-Marshal | Sorcerer |
|---|---|---|
| The hero, turning slowly (`HeroPreview`, one per panel; the second writes `GameState.HeroPreviewRT2`) | in his worn gear | in his robe with his staff |
| Name plate | "Knight-Marshal" | "Sorcerer" |
| One line | "Fights in the thick of the crowd with sword, axe, mace or greatsword." | "Keeps his distance and kills with bolts and spells." |
| Attack row, labelled "Attack" | "Weapon Attack" | "Staff Bolt" |
| Conquest plate, labelled "Conquest" | "In progress: 7 of 20 provinces. Level 41. Night." or "None yet." | the same |
| Button 1 | "Continue conquest" (only with a conquest in progress) | the same |
| Button 2 | "Start a new conquest" | the same |

  Under both: "Gear, Grave-iron and Sigils are shared by both heroes." and a "Back" button.
- **Start a new conquest** with one in progress: a confirm panel, "This ends the Knight-Marshal's conquest in progress.
  Gear, Grave-iron and Sigils are kept.", with "End it and start anew" on a hold button (`GMHoldButton`) and "Keep it".
- A new conquest goes to Create Hero (name and face) as today, then the map. Each hero keeps his own `HeroLook`. The
  body sliders, head, hair, beard and colours work for both; a hood may hide the hair. **Decided (owner, 2026-11-28):
  the Sorcerer uses the same Create Hero screen.** No extra choices for him (no hood toggle).
- "Quit to title" from the map or pause saves, as today. Switching hero is done from the Heroes screen only.

### 6.2 The screen's look (owner's UI rule)
- Built in `GMUIBuilderMenus.cs` from the sprites `GMUIStyle` already serves to the conquest map, the Create Hero
  screen and the HUD (the Synty INTERFACE Dark Fantasy frames, plates, backgrounds, rules, dividers, the selected
  mark, the skull and shield greebles). Dark oak, as every menu. No new sprite, no flat colour fill, no drawn stand-in.
- The selected panel shows the existing selected frame; the other dims a little, never to grey.
- Every control is labelled. No rank numbers. The word "Host" appears nowhere.
- Text fits at 1920x1080 and at 1280x720: the longest strings are the two hero lines and the confirm sentence; test
  with "Level 97" and "20 of 20 provinces".
- **Shots asked for:** the Heroes screen side by side with the Create Hero screen and with the conquest map's province
  card, at both sizes, to show the same frames, plates and buttons.

### 6.3 Saves and migration

**Today:** `gravemarch_save.json` (one conquest: `Campaign.SaveData` version 2, with the look, the carry, held
provinces, rolls, skulls, plans, Sigils and the carried Sigil) and `gravemarch_gear.json` (pieces, one worn set, stash,
Grave-iron, ledger, relics, tier). Both in `Application.persistentDataPath`. Writes go to a temp file and are swapped in.

**After step 8:**

| File | Holds | Shared? |
|---|---|---|
| `gravemarch_save_knight.json` | the Knight-Marshal's conquest: `SaveData` version 3 = version 2 + `hero = "knight"` | his |
| `gravemarch_save_sorcerer.json` | the Sorcerer's conquest, the same shape, `hero = "sorcerer"` | his |
| `gravemarch_profile.json` (new) | `version`, `lastHero`, `sigils` (every Lord's Sigil collected, by either hero) | both |
| `gravemarch_gear.json` | as today, plus `wornSorcerer` (6 uids). `worn` stays the Knight-Marshal's | both (stash, Grave-iron, ledger, tier); worn per hero |

- `Campaign.SavePath` becomes per hero. `Campaign.HasSave` becomes `HasSave(hero)`. `-savedir` and
  `SavePathOverride` keep working for tests (the override names a folder; both hero files live in it).
- **Per conquest, per hero:** level, cards, Domain points and bonuses, provinces, skulls, armies, events, risks, the
  map seed, the carried Sigil, the look. **Shared:** gear, stash, Grave-iron, the Sigil collection, tiers cleared.
- **Migration, run once at start, before the title shows:**
  1. If `gravemarch_save.json` exists and `gravemarch_save_knight.json` does not: read it, write it as
     `gravemarch_save_knight.json` with `version = 3`, `hero = "knight"`; write `gravemarch_profile.json` with
     `lastHero = "knight"` and the save's `sigils`.
  2. Rename the old file to `gravemarch_save.json.before_step8`. It is never deleted and never read again.
  3. A version 1 or 2 file with no `hero` field always loads as the Knight-Marshal.
  4. **The attack.** In a version 2 carry the cleave was always on and its Mastery was Shockwave. On loading one:
     the new Mastery (Marshal's Cleave) = on; Shockwave (`up[Extra]`) = 1 if the old Mastery was owned, else 0;
     `up[Dmg]` and `up[Area]` are kept; the old "Throws further" picks are dropped; Capstone and Evolution are kept.
  5. **Spells on an old Knight-Marshal conquest** (**decided, owner, 2026-11-28: old conquests swap the spells for
     the technique of the same Domain**). Each is swapped for the
     technique of its Domain, keeping its slot and Mastery; `up[Dmg]` is kept and the other tracks are cut to the new
     caps: `lance` to `rimesweep`, `hoarfrost` to `shatterblow`, `witchmark` to `markingthrust`, `spikes` to
     `gravequake`, `shards` to `bonebreaker`. Shared and own skills (`bulwark`, `gravecircle`, `aegis`, `harvest`)
     are untouched. One log line per swap. Passives are kept (Marrow and Splinters stay counted and do nothing).
     The swap table names only wave 1 techniques, so it does not wait for wave 2.
  6. The gear file needs no migration: a missing `wornSorcerer` means the starter staff and nothing else.
- **Sigils.** `Campaign.sigils` reads and writes the profile's list. `carried` stays in each hero's conquest.
- **Safety:** a failed migration leaves `gravemarch_save.json` in place and the title offers "Continue" from it as the
  Knight-Marshal, with the reason in the log. Nothing is ever written to a file that could not be read back.
- **Rollback on a loss** (`Carry` battle checkpoint) is per conquest already; it needs no change.

### Proofs
- **Migration (editor test and player build, in a `-savedir` folder, never the owner's LocalLow):** four fixture saves:
  a round 36 version 1 file; a round 39 version 2 file mid-conquest with three spells, a Sigil carried and a skull;
  a version 2 file with a pending defeat; no file. For each: the files on disk after start, the hero, level, held
  provinces, skulls, carried Sigil, the skills before and after, the backup's name and size. Start twice: the second
  start changes nothing.
- **Two conquests:** play two battles as the Knight-Marshal, one as the Sorcerer, quit, start again: both plates show
  the right provinces and level; "Continue" resumes the last played; a Sigil won by one hero can be carried by the
  other; Grave-iron spent by one is gone for the other; each hero's worn gear is his own.
- **New conquest:** the confirm panel; after it, the old conquest file is replaced and gear, Grave-iron and Sigils
  are unchanged.
- **Loss:** lose a battle as the Sorcerer: his level rolls back, the Knight-Marshal's file is byte-identical.
- **Shots (player build):** the Heroes screen with no conquest, with one, with two; the confirm panel; the title with
  and without "Continue"; all at 1920x1080 and 1280x720; the side-by-side shots of 6.2.
- **Video (player build):** title, Heroes, continue as the Knight-Marshal, quit, Heroes, new conquest as the Sorcerer.

---

## 7. Lane 4: Look and sound (copy `rules`)

**Owns:** everything in `FX/` (new prefabs and materials under `Assets/Gravemarch/FX/Step8/`), `Audio/GMAudio.cs`,
`GMAudio.Events.cs`, `GMSoundBank.cs`, new clips under `Audio/Clips/`, the card and belt UI files named in 2.4, the
icon keys. **Does not touch:** `Core/Scripts`. Pack files are never edited: an effect that needs a new colour is a
copy of the prefab and of its materials in `FX/Step8/`.

### Gate 0: the bolt colour, and the pack effects from the battle camera
1. **The bolt colour. Decided (owner, 2026-11-28): corpse-light teal, in the Sigil (rune) style.** Start value, sRGB:
   0.15, 0.85, 0.70 over a near-black core. The four-colour board is not rendered. The pack style is dropped (its
   rows in 9.3 are struck). What is left is one check, not a choice: the teal bolt as cast flash, flight, hit and
   burst in a crowd of 80 from the battle camera, with Rime Lance, Witchmark, a red captain, a magenta enraged body
   and pale gold lit ground in frame, in act 1 and act 3 light. It must read apart from Frost ice blue, from Bone's
   grave-green and from the green "Better" mark and the Set-green item names of section 7A (teal sits between blue
   and green). If it does not, shift its shade and say so in the lane notes; the colour's name stays teal.
2. **Every pack prefab marked "not seen" in section 9** is rendered once at its use (scale, colour, from the battle
   camera and close) on one contact sheet per skill. An effect that reads as cartoon, washes the crowd white, or shows
   bright red is replaced by its fallback. Fable or the lead passes the sheets.

### 7.1 Effects
Build the keys in section 9 and register them the way the Sigil set is registered. Rules for every one:
- Domain colours: Frost ice blue, Hex violet (on the blue side, never magenta), Bone ivory and grave-green, Blood dark
  wine. Blood is alpha-blended, never additive, and never bright (the `BloodDeep` colour in `Skills.cs`, 0.52, 0.015,
  0.03, is the reference).
- No bright red anywhere on a hero effect.
- Dark discs under line work, so a crowd never whites out (the Sigil rule).
- An effect that repeats every second or faster (the bolt, the ray's ticks) uses at most two particle systems; check
  `FxPool.Budget` (220) with Bolt Storm and a full crowd, and report the live count.

### 7.2 Sounds
Cue id = skill id, played by `GMAudio.Play(id, position)`. Each new skill gets the round 36 layer set under
`Audio/Clips/SpellLayers/`: `r36_<id>_body`, `_impact_a`, `_impact_b`, `_tail` (as `r36_lance_*`, `r36_harvest_*`).
Sources: the owned Gamemaster pack only. The files below were found by name; listen before using.

| Cue | What it should sound like | Source to start from |
|---|---|---|
| `bolt`, `bolt.hit`, `bolt.burst` | a short dry crack and hiss, quiet (it fires every second) | `Magic_Spells/casting_charge_matter_fast_01` to `03`; burst: `dark_magic_conjure_blast_1` to `4`, cut short |
| `rimesweep` | a blade whoosh with a rime crackle | a sword whoosh from `Whooshes/` (name not found yet) + `Magic_Spells/ice_spell_freeze_frost_01` to `05` |
| `shatterblow`, `shatterblow.shatter` | a heavy blow, then ice breaking | today's heavy hit cue + `ice_spell_impact_shatter_01` to `10` |
| `markingthrust` | a thrust, then a low hex hum | today's thrust whoosh + `r36_witchmark_hit_accent` |
| `headsmansleap`, `headsmansleap.land` | a rush of air, then a ground blow | `dark_wind_suck_conjure_01` (short) + `rock_earthquake_impact_01`, `02` |
| `rendingflurry` | three quick cuts, wet | today's sword whoosh x3 + `r36_harvest_impact_a` quiet |
| `bonebreaker` | a dull kick, a bone crack | a body hit from `Punches/` (name not found yet) + `bone_break_neck_snap_crack_01` to `04` (in the project) |
| `gravequake`, `gravequake.after` | a deep ground blow, bones rattling | `rock_earthquake_impact_01`, `02` + `wood_tree_branch_break_01`, `03` (in the project) |
| `rimestomp`, `rimestomp.freeze` (wave 2) | a boot on hard ground, then ice taking hold | `rock_earthquake_impact_01` quiet and short + `ice_spell_freeze_frost_01` to `05` |
| `doomingblow` (wave 2) | one dull, heavy knock on a helm, then a low hex hum | a body hit from `Punches/` (name not found yet) + `r36_witchmark_hit_accent` |
| `warcry` (wave 2) | one short, hard shout from a grown man: a command, not a scream | the Gamemaster voice set that `Audio/Clips/Combat/voice_male_d_hurt_pain_low_01.wav` comes from; a shout or effort take by the same voice (**guess** that one exists: name not found yet). If there is none, a horn-less low swell from `Magic_Spells/` and no voice |
| `onslaught`, `onslaught.end` (wave 2) | running steps and a rush of air, then a heavy body blow | today's footstep cue fast x3 + a whoosh from `Whooshes/` (name not found yet); the end: the `bonebreaker` layers |
| `glyph.set`, `glyph.go` | a quiet scratch as it is written; a dark burst | `r36_gravecircle_body` quiet; `dark_magic_conjure_blast_3`, `4` |
| `bloodray` (held 1.5 s), `bloodray.end` | a low, thick stream; no laser whine | from `Water/` and `Magic_Spells/` (names not found yet); if nothing fits, layer `r36_aegis_body` |
| `redtide`, `redtide.undertow` | a heavy wet burst outward; a pull back in | `r36_aegis_impact_a`, `_b` + `dark_wind_suck_conjure_01` |
| `ui.hero.select`, `ui.hero.confirm` | the menu click and the map's confirm | today's UI cues, no new clip |

The round 38 mix holds: skills sit above enemy foley and under the horn. The bolt is the quietest skill cue. Captains,
elites, Lords and the Regent stay louder than any hero cue.

### 7.3 Cards, belt and Build Sheet
- The attack's cards show the attack's name and icon, the plain line from 3.1 or 4.2, and the neutral (no Domain)
  frame. Big cards use the Mastery, Capstone and Evolution frames that exist.
- No card says "Marshal's" for the Sorcerer or "bolt" for the Knight-Marshal. Fervour reads "Faster attacks".
- The Build Sheet's first row is the attack with its cards taken; then the six skills. Its title reads the hero's name.
- Icons: one per new skill and for the bolt, picked from `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/` (the set the
  ten existing skill icons come from). No AI-made icon is needed. Register the keys; list them in the lane's notes.
- Text fits at 1920x1080 and 1280x720. Side-by-side shots of a new card against a round 39 card.

### Proofs
- **Renders:** the Gate 0 sheets; the teal bolt check (act 1 and act 3).
- **Numbers:** `FxPool.LiveCount` peak with Bolt Storm in a crowd of 110; frame time against round 39 on the same seed.
- **Sound (`-soundlog`):** events requested and played per new cue in one Knight-Marshal Hold and one Sorcerer Hold;
  the bolt's share of all played events; music level unchanged.
- **Shots (player build):** every effect of section 9 at its peak, battle camera and close; a full hand of three new
  cards for each hero; the Build Sheet for each hero; a red captain, a magenta enrage and pale gold lit ground beside
  Blood Ray and Red Tide, to show Blood stays dark wine.
- **Video with sound (player build):** 30 s per hero in battle 4.

---

## 7A. Lane 5: Inventory (new copy `inventory`)

The owner (2026-11-28): "redesign the armory. Name it inventory, the items boxes could be smaller a bit. No
background. We will have them by rarity and it will unveil their stats on hover, white name common rare blue epic
purple set green. Also we need more stats on them but that can be on step 9."

**Owns:** `UI/Scripts/GMArmoury.cs`, `GMItemTile.cs`, `GMItemTip.cs` (new, from the seam), `GMItemCard.cs`,
`GMGear.cs`, `GMSpoils.cs`, `GMSpoilsSlot.cs`, `GMPickupNotice.cs`, `GMPreviewFit.cs`, `UI/Editor/GMUIBuilderGear.cs`.
**Does not touch:** `Gear.cs`, `GearTable.cs`, `HeroPreview.cs` (Sorcerer), `GMSkillTip.cs` and the card files (Look),
`GMUIRoot.cs` (Select), the map screen files, `GameContract.cs`, anything in `Core/`, `FX/` or `Audio/`. The word on
the map and pause buttons is Core A's, in the seam (2.2). Why its own lane and not part of Select: its files touch
no other lane's, Select already carries the saves and merges first, and a UI-only lane can run from day one.

### 7A.1 What the Armoury is today (read from `GMArmoury.cs` and `GMUIBuilderGear.cs`)
- It opens from the map (the button "Armoury (G)" and the G key) and from the pause menu. The canvas is built at
  3840 x 2160; every size below is in those units (halve them for 1920 x 1080, a third for 1280 x 720).
- **One panel fills the screen:** `Panel_Armoury`, 3640 x 1940. It is the banner cloth (the parchment plate
  `SPR_DarkFantasyMenus_Box_Large_Parchment_01` with mottling, a watermark, a crimson wash and a vignette), the
  bronze frame `SPR_DarkFantasyMenus_Frame_Box_Large_04`, and the crimson crest rail with the March Standard. It
  hides the map and stops the pointer reaching it.
- Title "The Armoury". Left: "YOUR HERO", the live turning hero with six round sockets of 150 (Weapon, Armour,
  Gloves; Helm, Trinket, Boots). Middle: "STASH, n OF 12", seven filter buttons (All and the six slots), twelve
  boxes of 240 in four columns, then Equip, Take off, Salvage (hold) and Temper. Right: two item cards of
  590 x 960 that are always on screen, the chosen piece and the piece worn in its slot, every line compared. Foot:
  "YOUR STATS" (ten chips), the line "Gear can't be changed right now.", and Back.
- A box shows: a back plate tinted in the item's Domain colour, the item's picture, a frame whose shape and metal
  tell the rarity, four rarity pips, the Domain mark, a "New" stamp.
- Four rarities: Worn (dull iron, `#9A9284`), Tempered (steel, `#D8E4F0`), Lordly and Ancient (both ember gold,
  `#F2B040`; Ancient adds a crown). Every item name is printed in the same warm white, `#FFF6E4`.
- The Ledger tab and the drop odds have been hidden since round 21 (the owner's call). They stay hidden and are not
  redesigned.

### 7A.2 The Inventory
1. **The name.** "Inventory" on the screen's title, the map button "Inventory (G)", the pause button, the button's
   tooltip and the G key's entry in the map key if the key lists it (I found no such line in the map's strings).
   No "Armoury" is left where a player reads the screen's name. The province site "Armoury" keeps its name (2.2).
2. **No background.** What goes: the whole of `Panel_Armoury`, that is the banner cloth, the `Frame_Box_Large_04`
   frame and the crest rail. No veil or vignette replaces it. The map (or the paused battle) stays in view behind
   the Inventory. What keeps it readable:
   - no text sits bare on the map: the title, the headings, the Grave-iron count and the read-only line each sit on
     the plate the buttons use today (`SPR_DarkFantasyMenus_Box_01` with the bronze rim), as the stat chips do;
   - every box keeps its own dark plate and frame;
   - the hero stands on the soft dark glow he has today (`SPR_DarkFantasyMenus_FX_Glow_01`), drawn straight over
     the map. His render already has a clear background (`HeroPreview` clears to alpha 0);
   - an unseen full-screen layer takes the pointer, so the map under the Inventory neither reacts nor shows its own
     tooltips (the map already checks `GameState.ArmouryOpen`).
   **My reading:** "no background" means no panel behind the boxes. If the owner meant "no plate inside each box",
   say so and only the boxes change; the two cannot both go, or the boxes are lost against the map.
3. **Smaller boxes.** Stash boxes 176 (they were 240: 88 px at 1920 x 1080, 59 px at 1280 x 720), twelve in six
   columns of two rows at a pitch of 192. Sockets 132 (they were 150). The item picture fills the box as today. If
   a picture is unreadable at 59 px in the 1280 x 720 proof, go up to 192 and say so.
4. **By rarity.** The stash is always sorted best first: Set, Ancient, Epic, Rare, Common; inside a rarity by slot
   (Weapon, Armour, Helm, Gloves, Boots, Trinket), then by name. The heading reads "STASH, 7 OF 12, BEST FIRST".
   A new piece takes its sorted place and keeps its "New" stamp. The seven slot buttons stay, behind the label "Show".
5. **Rarity words and colours.** Start values; text colours on the dark plate.

   | Rarity (the word the player reads) | Today's word | Name and box-edge colour | sRGB |
   |---|---|---|---|
   | Common | Worn | white | `#FFF6E4` (today's item-name white: warm, never grey) |
   | Rare | Tempered | blue (cobalt) | `#5C8AFF` |
   | Epic | Lordly | purple (on the red side) | `#D070F5` |
   | Ancient | Ancient | ember gold with its crown, unchanged | `#F2B040` (open question 2) |
   | Set | none yet | green (leaf) | `#7BD650` |

   - The owner named four colours; the game has a fourth rarity today, Ancient, that he did not name. Until he
     says, it keeps its word, gold and crown, above Epic.
   - No set item exists before step 9. Set green is built now and shown in the proofs on a test item only.
   - The word changes are in `GMGear.RarityNames` only (what the player reads). Core's own names and test flags
     (`-gearset tempered`) do not change. "Temper" keeps its name: it lifts a piece one rarity.
   - **Where the colour goes:** the item's name, wherever a name is printed by this lane's files (the tooltip, the
     Spoils cards, the pickup notice); and the edge of its box (the frame is tinted). Epic, Ancient and Set boxes
     also get a soft glow behind the frame. The rarity pips leave the boxes. The frame's shape still changes with
     rarity as today, so rarity is never told by colour alone, and the tooltip prints the word.
   - The map's loot list is not this lane's file and was not checked: if it prints item names, it keeps today's
     colour in step 8.
6. **Colour clashes (checked against the code's colours).**

   | Colour | Nearest reserved or Domain colour | Verdict |
   |---|---|---|
   | Common white `#FFF6E4` | Bone ivory `#ECDDA8` | no clash: ivory is yellower and is never used for a name |
   | Rare blue `#5C8AFF` | Frost ice blue `#58C8FF` | **close.** A plain "blue" would sit on Frost. Cobalt is 23 degrees of hue away and darker; Frost stays the light, green-leaning ice blue |
   | Epic purple `#D070F5` | Hex violet `#B46CFF`; the enrage magenta (`BattleRegent.RegentMagenta`, 1.00, 0.045, 0.65) | **the real clash.** Purple has Hex on its blue side and the reserved magenta on its red side. This shade is 14 degrees from Hex and 39 from the magenta, and much paler than the magenta. Shade alone will not keep Epic and Hex apart, so the rule below does |
   | Set green `#7BD650` | the green "Better" mark `#58E0A0`; the teal bolt; Bone's grave-green effects | no clash if it stays a yellow-leaning leaf green: 51 degrees from the "Better" mint, further from teal. Grave-green is an effect colour I did not read: the proofs put a Bone effect shot beside a Set name |
   | all four | red (elites, captains, bosses, Lords), pale gold (lit ground) | none is red or gold |

   **The rule that keeps rarity and Domain apart:** in the Inventory a colour on a box or on a name always means
   rarity. So the box's back plate loses its Domain tint (every box is dark oak, `#2A1A0C`), and the Domain mark in
   the box's corner is drawn in parchment, told by its shape. The Domain colour appears in one place only: the
   tooltip's Domain line, beside the Domain's mark and name ("+2 Hex").
7. **Stats on hover.** The two fixed cards go. A box shows only the picture, the rarity edge, the Domain mark and
   the "New" stamp. Pointing at a box (or moving to it with the keyboard or a pad) opens a tooltip beside it, never
   under the pointer, always wholly on screen:
   - the item's name, in its rarity colour;
   - the rarity word and the slot ("Epic helm");
   - the type line, as today ("Axe. Wide cuts. Strikes 4 foes. They Bleed.");
   - the Domain line;
   - the stat lines, each with its label and value, and the arrow against the piece worn in that slot, as the cards
     do today; the relic box if it is a relic; the "Better" mark;
   - for a stash piece, a second tooltip beside the first, headed "WORN NOW", for the piece it would replace (or
     "NOTHING WORN AS HELM");
   - a foot line: "Click to choose".
   The tooltip is the item card without its 310-unit picture: 590 wide, text sizes as the card (32 to 52 units, so
   11 to 17 px at 1280 x 720, as today). It is its own class (`GMItemTip`), not `GMSkillTip`.
   Clicking still chooses a piece for Equip, Take off, Salvage (hold) and Temper; those four buttons and their cost
   words stay as they are. Temper's preview ("AFTER TEMPERING" beside "NOW") shows as the two tooltips, pinned
   beside the chosen box until Temper is confirmed or another box is clicked. "YOUR STATS" stays and still shows
   "now -> next" for the piece under the pointer.
8. **More stats on items: step 9.** Not designed here. The tooltip takes five stat lines today; step 9 says how
   many it needs.

### 7A.3 The owned art (Synty INTERFACE Dark Fantasy; no flat fills, no drawn stand-ins)
All under `Assets/Synty/`. Everything marked "today" is on the screen now and stays.

| Part | Sprite | State |
|---|---|---|
| Box back plate | `InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Box_01.png` | today |
| Box frame, by rarity | `InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Box_Medium_02.png` (Common, Rare), `SPR_DarkFantasyMenus_Frame_Box_Large_04.png` (Epic), `SPR_DarkFantasyMenus_Frame_Box_Large_06.png` (Ancient, Set) | today's three frames, now tinted in the rarity colour |
| Box frame, second candidate for the small size | `InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Frame_Box_Small_01.png` with `SPR_DarkFantasy_Frame_Box_Small_01_Background.png` | owned, not used yet. I looked at the file: a square iron frame with four corner spikes. Render it at 176 beside the Medium frame and keep the one that reads better at 59 px |
| Round sockets | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Ring_Medium_01_Clean.png`, `SPR_HUD_DarkFantasy_Circle_01_Med_Clean.png` | today; the ring takes the rarity colour |
| Rarity glow (Epic, Ancient, Set) | `InterfaceDarkFantasyMenus/Sprites/FX/SPR_DarkFantasyMenus_FX_Glow_01.png`, tinted, low alpha | today's glow sprite |
| Chosen-box rim, button and plate rim | `InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Frame_Box_Small_02.png` (the game's `GM_PanelRim` is a copy of it) | today |
| Tooltip frame | `InterfaceDarkFantasyHUD/Sprites/HUD/SPR_HUD_DarkFantasy_Tooltip_01.png` | owned, not used yet: a white shape made to be tinted; its outline is **not seen** |
| Tooltip frame, fallback | `SPR_DarkFantasyMenus_Frame_Box_Medium_02.png` with `SPR_DarkFantasyMenus_Frame_Box_Medium_02_Background.png` over a `Box_01` fill | today's item-card frame |
| Tooltip divider, compare arrow | `InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_Line_Horizontal_02.png`; `SPR_HUD_DarkFantasy_Arrow_Small_01_Clean` | today |
| Buttons, heading plates, stat chips | `SPR_DarkFantasyMenus_Box_01.png` with the rim above | today |

Nothing needs buying. No new sprite is drawn.

### 7A.4 Text and labels
- Plain words. Every control carries its word: "Show" before the slot buttons, "Equip", "Take off",
  "Salvage (hold)", "Temper", "Back". No rank numbers. The word "Host" appears nowhere.
- Fits at 1920 x 1080 and 1280 x 720. Test with the longest strings: "STASH, 12 OF 12, BEST FIRST   (full: salvage
  one to take new pieces)", "NOTHING WORN AS TRINKET", "Temper: needs 45 Grave-iron", the longest item name in
  `GearTable`, and a relic's signature line in the tooltip.
- A tooltip never runs off the screen at either size, including for the box in the last column and the lowest socket.

### Proofs
- **Side by side, before and after (the owner's rule), at 1920 x 1080 and 1280 x 720:** the old Armoury and the new
  Inventory in the same state for each of: opened from the map with a full stash; the pointer on a stash box (both
  tooltips); the pointer on a worn socket; a relic; the Temper preview; opened from the pause menu in a battle;
  read-only. Player build, not the harness.
- **Readable over the map:** the Inventory over the brightest map view (a day province in view) and the darkest
  (night), and over a paused act 3 battle. Every word is readable; if the hero is lost against the map, enlarge his
  floor glow and show it again. No panel comes back without the owner's word.
- **Rarity:** one box of each of Common, Rare, Epic, Ancient and Set in a row (Set on a test item), boxes and
  tooltips; the same row beside a Frost item, a Hex item, the "Better" mark and a Bone effect shot, to show the
  colours read apart. A stash of twelve mixed pieces in sorted order, with the order written out in the log.
- **The same component art:** a box, a tooltip and a button beside the old screen's, to show the same plates,
  frames and rims.
- **Pointer:** with the Inventory open the map takes no click and shows no tooltip of its own; the G key and Back
  close it; a keyboard and a pad can reach every box and open its tooltip.
- **Both heroes:** the Inventory with the Knight-Marshal and, after the Sorcerer lane's merge, with the Sorcerer.
- **Regression:** Equip, Take off, Salvage and Temper change the same things as before (`GearSwapTest`);
  the Spoils screen and the pickup notice still fit, now with coloured names.
- **Video (player build):** open from the map, sweep the pointer over the stash, equip a piece, temper one, close.

---

## 8. Order and merge

1. Core A lands the seam commit (section 2) on `round37`, resets the four lane copies to it and makes the fifth
   (`inventory`) from it.
2. Knight, Sorcerer and Look start with their Gate 0 renders; lane code starts as each gate passes. Select and
   Inventory have no gate and start at once. The Knight lane's second Gate 0 sheet (the wave 2 clips and the
   whirlwind test) is rendered with the first and judged after it.
3. Knight, Sorcerer, Select, Look and Inventory run side by side. Each has its own files (2.4).
4. Merge order: **Select** (saves first, so every later proof runs on per-hero files), then **Knight** (wave 1),
   then **Sorcerer**, then **Inventory**, then **Knight wave 2** if it was not ready for the first Knight merge,
   then **Look** (last, so it lands the effects and sounds for whatever techniques made it in). After each merge
   Core A re-runs that lane's log proofs in the main project and rebuilds `GMUIRoot.prefab` (2.4).
5. Core A wires what crosses lanes: the Select screen's previews with the Sorcerer's body, the final FX and sound
   keys, the Inventory with the Sorcerer's worn set, and the removal of any wave 2 `SkillDef` whose clips failed.
6. One player build of the whole step to `Builds\Player_step8`. The lead checks player shots and video. Only after the
   lead's go: mirror `Build\` to `Build_previous\`, then build to `Build\`.

**The whole-step proof (Core A, player build):** from a copy of a round 39 save: start, see it migrated, continue as
the Knight-Marshal, win one battle with two techniques, quit; start a Sorcerer conquest, play battles 1 to 3 and lose
battle 2 once on purpose; quit and start again. Report per hero: provinces, level, skills, skulls, worn gear, Sigils.
In the same run: open the Inventory from the map and from pause as each hero, equip one piece and temper one.
The owner's questions in play: does the Knight-Marshal still feel right, with the cleave as a card and the new
techniques; does the Sorcerer play differently; is the Inventory what he asked for; is the whirlwind test worth
a skill.

**Workflow** (as `docs/briefs/r39_round.md`): copies under `E:\Projects\Gravemarch_lanes\` (`quick` = Knight,
`carry` = Sorcerer, `domains` = Select, `rules` = Look, and a new copy `inventory` = Inventory, made by Core A the
way the other four were). Codex writes the code; Opus runs Unity and commits; Core A
merges with `git fetch <copy> round37` + `git merge FETCH_HEAD`. Only `main` and `round37`. Never push. Proof builds
go to `Builds\Player_step8*`.

**Standing rules (copied from `docs/briefs/r38_round.md`; copy into every Codex brief: Codex sees no CLAUDE.md)**
- Unity 6000.6.5f1 URP. Unity only through `Tools/RunUnity.ps1` (in a lane copy: the copy's own script with
  `-projectPath` set to the copy), one Unity per copy, `-logFile` inside that copy.
- Never build or launch while `Gravemarch.exe` runs from `E:\Projects\Gravemarch\Build\` or `Build_previous\`.
- Test runs: `-savedir` inside the copy, never the owner's LocalLow save. Never send keys or clicks to other windows.
- No junctions or symlinks; nothing written outside the copy. Debug/proof code must not build paths with
  `Application.dataPath + "../../.."` (it escapes the project when run from `Build\`).
- Delete nothing you didn't create; list a folder before removing it; absolute paths only.
- Owned assets only (Gamemaster Pro Sound Collection for sounds). Serious tone, never grey. Red only for
  elites/captains/bosses/Lords, magenta only for the enrage, pale gold for lit ground. Plain in-game text, every
  control labelled, no "Host".
- Do not run the old World builders (`BattleBuilder`, `HeathBuilder`, `MarchBuilder`, `TerraceBuilder`).

**UI rule (owner, round 38; from `r39_round.md`):** reuse the existing component art (the B2 map's and the round 37
HUD's sprites, frames, plates and buttons); no flat colour fills; text fits at 1920x1080 and 1280x720; side-by-side
shots with the current UI for every UI change.

**Step 8 additions to the rules:** Domain colours are Hex violet, Frost ice blue, Bone ivory and grave-green, Blood
dark wine (never bright red). No rank numbers and no "at rank 3" lines on cards: a card says what you get now. Every
owner-visible result is proved with player-build shots or video. No AI-made characters or animation. Pack files are
never edited: copy, then change the copy. In the Inventory a colour on a box or on an item's name means rarity
(Common white, Rare blue, Epic purple, Set green; Ancient gold until the owner says); a Domain's colour appears only
on the tooltip's Domain line. The gear screen is called "Inventory" wherever the player reads its name.

---

## 9. Effects: what we own and what each skill uses

### 9.1 VFX packs in the project

| Pack | Folder | What is there | Used today |
|---|---|---|---|
| Hovl Studio, Sword slash VFX (the "Sword Slashes PRO" buy) | `Assets/Hovl Studio/Sword slash VFX/Prefabs/` | 35 prefabs: `Sword Slash 1` to `17`, `Sword Slash Combo 1` to `9`, `Prick 1` to `5`, `Slash wave`, `Spikes attack`, `Spatial section`, `Sword Slash mirror` | `Sword Slash 10` (`k_slash`), `Sword Slash 7` (`k_slash_fin`), `Slash wave` (`k_wave`), `Spikes attack` (`k_spikes`) |
| All In 1 Vfx Toolkit | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/` | 58 effect prefabs (beams, slashes, areas, impacts, projectiles, auras, shields, explosions) and the toolkit's shader | `Red Impact`, `Ice Impact`, `Ice Projectile`, `Dark Magic Orb`, `Purple Impact`, `Purple Area`, `Red Area`, `Holy Aura`, `Evil Aura` (the `k_*` keys) |
| Synty POLYGON Particle FX | `Assets/Synty/PolygonParticleFX/Prefabs/` | 180 prefabs (`FX_*`) | `FX_Slash_Large_01` (the blood crescent `k_slash_blood` is built from it) |
| Synty pack effects | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/` (26), `PolygonDarkFortress/Prefabs/FX/` (14), `PolygonDungeonRealms/Prefabs/FX/` (32), `PolygonFantasyRivals/Prefabs/FX/` (17), `PolygonGeneric/Prefabs/FX/` (17), `PolygonNatureBiomes/PNB_Swamp_Marshland/FX/FX_Prefabs/` (16) | fires, embers, smoke, portals, a magic missile, energy push and pull, runes, blood drip, spirit fire | scenery |
| Our own Sigil set (built from Synty Dark Fantasy kit sprites) | `Assets/Gravemarch/FX/Sigil/` | about 145 prefabs `FX_Sigil_<key>.prefab`; shaders in `Assets/Gravemarch/FX/Shaders/` (`GMFxSwing`, `GMFxTrim`, `GMFxGround`, `GMFxBone`, others) | every spell, the weapon swings, places, the Regent |

Not found: any other bought VFX pack in `Assets/`.

**How to recolour.** Never tint a pack file in place. (1) Hovl and Synty particle prefabs: copy the prefab to
`Assets/Gravemarch/FX/Step8/`, set each particle system's start colour and colour-over-lifetime gradient to the Domain
colour, and for Blood switch the copied material to alpha blending (the way `GMCoreBuild` builds `k_slash_blood`).
(2) All In 1 prefabs: copy the prefab and its materials, set the colour properties on the copied materials. (3) Sigil
prefabs: copy the prefab and its material from `FX/Materials/`; colours live in the material, and they are played with
no `FxPool` tint. Exact shader property names were not read for this brief: the Look lane reads them from the materials.

### 9.2 Knight-Marshal

"Key" is what the Knight lane calls. "Fallback" plays until the Look lane lands the key. All paths under `Assets/`.

| Skill | Moment | Key | Owned effect (exact prefab) | Recolour | Fallback key |
|---|---|---|---|---|---|
| Weapon Attack | swings, cleave, Shockwave, Verdict | as today | `Gravemarch/FX/Sigil/FX_Sigil_swing_sword.prefab`, `_swing_axe`, `_swing_greatsword`, `_mace_ring`; `Hovl Studio/Sword slash VFX/Prefabs/Slash wave.prefab`; `FX_Sigil_crack.prefab`, `FX_Sigil_crack_evo.prefab` | none: approved, unchanged | |
| Rime Sweep | the sweep | `t_rime_arc` | `Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Slash Blue.prefab` (**not seen**) | to Frost ice blue if its blue is off | `k_slash_fin` |
| | each foe hit | `frost_hit` | `Gravemarch/FX/Sigil/FX_Sigil_frost_hit.prefab` | none | |
| | Rime Wake strip | `zone_frost` | `Gravemarch/FX/Sigil/FX_Sigil_zone_frost.prefab`, small | none | |
| Shatterblow | the blow | `t_shatter_chop` | `Gravemarch/FX/Sigil/FX_Sigil_swing_axe_chop.prefab` | copy to ice blue | `k_slash` |
| | the shatter | `t_shatter_ice` | `Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Explosion_01.prefab` (**not seen**) with `Gravemarch/FX/Sigil/FX_Sigil_frozen_snap.prefab` | ice blue; no white flash | `burst_frost` |
| | area | `burst_frost` | `Gravemarch/FX/Sigil/FX_Sigil_burst_frost.prefab` | none | |
| Marking Thrust | the thrust line | `t_mark_prick` | `Hovl Studio/Sword slash VFX/Prefabs/Prick 1.prefab` (**not seen**; `Prick 2` to `5` are the other candidates) | Hex violet | `sword_thrust` (`FX_Sigil_sword_thrust.prefab`) |
| | each foe hit, the mark | `curse_hit`, `curse_mark` | `Gravemarch/FX/Sigil/FX_Sigil_curse_hit.prefab`, `FX_Sigil_curse_mark.prefab` | none | |
| Headsman's Leap | the leap trail | `dash` | `Gravemarch/FX/Sigil/FX_Sigil_dash.prefab` | copy to Hex violet | |
| | the landing blow | `t_leap_slash` | `Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Slash Magic.prefab` (**not seen**) | Hex violet, blue side | `k_slash_fin` |
| | the landing ring | `burst_hex` + `crack` | `Gravemarch/FX/Sigil/FX_Sigil_burst_hex.prefab`, `FX_Sigil_crack.prefab` | none | |
| Rending Flurry | three cuts (rolls −25, 200, 160 degrees) | `k_slash_blood` | the blood crescent built from `Synty/PolygonParticleFX/Prefabs/FX_Slash_Large_01.prefab` (exists) | none: already dark wine, alpha-blended | |
| | each foe hit, the Bleed | `hit_axe_blood`, `bleed_drip` | `Gravemarch/FX/Sigil/FX_Sigil_hit_axe_blood.prefab`, `FX_Sigil_bleed_drip.prefab` | check they are wine, not bright red | |
| Bonebreaker | the impact | `t_bone_kick` | `Gravemarch/FX/Sigil/FX_Sigil_mace_blunt.prefab` with `FX_Sigil_bone_chips.prefab` | chips ivory | `hit_puff` |
| | the push | `hit_gs_push` | `Gravemarch/FX/Sigil/FX_Sigil_hit_gs_push.prefab` | none | |
| | Scatter landing | `bone_hit` | `Gravemarch/FX/Sigil/FX_Sigil_bone_hit.prefab` | none | |
| Grave Quake | the ring | `t_quake_ring` | `Gravemarch/FX/Sigil/FX_Sigil_mace_shock.prefab` with `Synty/PolygonParticleFX/Prefabs/FX_GroundCrack_Blast_01.prefab` (**not seen**; drop it if it glows orange) | ivory and grave-green | `mace_ring` |
| | bone spikes round the ring (6, at 60 degree steps, scale 0.6) | `bone_burst` | `Gravemarch/FX/Sigil/FX_Sigil_bone_burst.prefab` | none | |
| | dust | `gs_dust_wave` | `Gravemarch/FX/Sigil/FX_Sigil_gs_dust_wave.prefab` | none | |
| | Aftershock | `crack` | `Gravemarch/FX/Sigil/FX_Sigil_crack.prefab`, as a ring at 1.5 x | none | |
| Red Harvest | the spin | `harvest` | `Gravemarch/FX/Sigil/FX_Sigil_harvest.prefab` (`_t2`, `_t3`) | none: unchanged | |
| Rime Stomp (wave 2) | the ring | `t_stomp_ring` | `Gravemarch/FX/Sigil/FX_Sigil_nova_frost.prefab`, at 3 m, with `FX_Sigil_gs_dust_wave.prefab` | none | `burst_frost` |
| | each frozen foe | `frozen_snap` | `Gravemarch/FX/Sigil/FX_Sigil_frozen_snap.prefab` | none | |
| | each other foe hit | `frost_hit` | `Gravemarch/FX/Sigil/FX_Sigil_frost_hit.prefab` | none | |
| Dooming Blow (wave 2) | the blow | `t_doom_hit` | `Gravemarch/FX/Sigil/FX_Sigil_mace_blunt.prefab` with `Hovl Studio/Sword slash VFX/Prefabs/Prick 2.prefab` (**not seen**), small | Hex violet, blue side | `curse_hit` |
| | the mark; Spreading Doom | `curse_mark`; `burst_hex` | `Gravemarch/FX/Sigil/FX_Sigil_curse_mark.prefab`; `FX_Sigil_burst_hex.prefab`, small | none | |
| War Cry (wave 2) | the shout | `t_cry_ring` | `Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPush_01.prefab` (**not seen**; the copy Red Tide's `tide_push` makes), small and brief | dark wine, alpha-blended | `blood_cast` |
| | on the hero while it lasts | `t_cry_aura` | `Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Evil Aura.prefab` (in the project as `k_aura_evil`; **not seen** on the hero), low and dim at his feet | dark wine, alpha-blended; it must not read as Crimson Aegis's ward | none (leave out) |
| Onslaught (wave 2) | the rush trail | `dash` | `Gravemarch/FX/Sigil/FX_Sigil_dash.prefab` | copy to ivory | |
| | foes thrown aside | `hit_gs_push`, `bone_chips` | `Gravemarch/FX/Sigil/FX_Sigil_hit_gs_push.prefab`, `FX_Sigil_bone_chips.prefab` | chips ivory | |
| | the end blow | `t_bone_kick` + `gs_dust_wave` | as Bonebreaker's impact, with `Gravemarch/FX/Sigil/FX_Sigil_gs_dust_wave.prefab` | none | `hit_puff` |
| Whirlwind test (a render, not a skill) | the turns | `harvest` | `Gravemarch/FX/Sigil/FX_Sigil_harvest.prefab`, three times | none | |

### 9.3 Sorcerer

| Skill | Moment | Key | Owned effect (exact prefab) | Recolour | Fallback key |
|---|---|---|---|---|---|
| Staff Bolt, style "Sigil" (**decided**) | flight | `bolt` | a copy of `Gravemarch/FX/Sigil/FX_Sigil_missile_hex.prefab` | to corpse-light teal (0.15, 0.85, 0.70 over a near-black core) | `missile_hex` |
| | cast flash at the staff head | `bolt_cast` | a copy of `Gravemarch/FX/Sigil/FX_Sigil_hex_cast.prefab` | teal | `hex_cast` |
| | hit | `bolt_hit` | a copy of `Gravemarch/FX/Sigil/FX_Sigil_curse_hit.prefab` | teal | `curse_hit` |
| | Bursting Bolt | `bolt_burst` | a copy of `Gravemarch/FX/Sigil/FX_Sigil_burst.prefab` | teal | `burst_iron` |
| Staff Bolt, style "pack" (**dropped**: the owner chose the Sigil style, 2026-11-28; this row and the next two are kept only as a record) | flight | `bolt` | `Synty/PolygonFantasyRivals/Prefabs/FX/FX_Magic_Missile_01.prefab` (**not seen**); second candidate `Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Dark Magic Orb.prefab` (in use as `k_hex_orb`) | bolt colour | |
| | hit and burst | `bolt_hit`, `bolt_burst` | `Plugins/.../Demo/Prefabs/Purple Impact.prefab` (in use as `k_hex_hit`); `Plugins/.../Demo/Prefabs/Magic Explosive Spell.prefab` (**not seen**) | bolt colour | |
| | a small glow at the staff head while idle | `bolt_idle` | `Synty/PolygonDungeonRealms/Prefabs/FX/FX_Orb_01.prefab` (**not seen**), small | bolt colour, dim | none (leave out) |
| Rime Lance, Hoarfrost Field, Witchmark, Grave Spikes, Marrow Shards | all | as today | the Sigil set: `FX_Sigil_lance_cast`, `_missile_frost` (`_t2`, `_t3`, `_evo`), `_frost_hit`, `_nova_frost`, `_frost_cast`, `_zone_frost` (+ `_tick`, `_end`), `_hex_cast`, `_missile_hex`, `_curse_hit`, `_curse_mark`, `_bone_cast`, `_missile_bone`, `_bone_hit`, `_bone_burst`, `_bone_chips` | none | |
| Withering Glyph | the armed rune | `glyph_set` | `Synty/PolygonParticleFX/Prefabs/FX_Ritual_Circle_01.prefab` (**not seen**); second candidate `Synty/PolygonFantasyRivals/Prefabs/FX/FX_Runes_01.prefab` (**not seen**) | Hex violet, thin lines over a dark disc, 2.2 m | `zone_hex` small |
| | it goes off | `glyph_go` | `Gravemarch/FX/Sigil/FX_Sigil_burst_hex.prefab` with `Plugins/.../Demo/Prefabs/Purple Area.prefab` (in use as `k_area_hex`) | none / to Hex violet | `burst_hex` |
| | on foes | `curse_mark` | `Gravemarch/FX/Sigil/FX_Sigil_curse_mark.prefab` | none | |
| Blood Ray | the beam | `ray_blood` | `Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Beam Blue.prefab` (**not seen**); second candidate `Synty/PolygonParticleFX/Prefabs/FX_PowerBeam_01.prefab` (**not seen**) | dark wine, alpha-blended, no additive glow; a thick dark core with a thin wine edge | a row of `k_slash_blood` |
| | cast flash | `blood_cast` | `Gravemarch/FX/Sigil/FX_Sigil_blood_cast.prefab` | none | |
| | on foes | `bleed_drip` | `Gravemarch/FX/Sigil/FX_Sigil_bleed_drip.prefab` | none | |
| | Bloodletting burst | `burst_blood` | `Gravemarch/FX/Sigil/FX_Sigil_burst_blood.prefab`, small | none | |
| Red Tide | the blast (scale 3 for 4.5 m) | `burst_blood` | `Gravemarch/FX/Sigil/FX_Sigil_burst_blood.prefab` | none | |
| | the push ring | `tide_push` | `Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPush_01.prefab` (**not seen**) | dark wine, alpha-blended | `harvest` |
| | Undertow | `tide_pull` | `Synty/PolygonFantasyRivals/Prefabs/FX/FX_EnergyPull_01.prefab` (**not seen**) | dark wine | `blood_cast` |

`Plugins/.../Demo/Prefabs/Red Area.prefab` and `Red Impact.prefab` are bright red by name. They are not used for any
hero effect in step 8.

### 9.4 Shared skills
Bulwark (`FX_Sigil_ward_iron`, `_t2`, `_end`, `FX_Sigil_burst_iron`), Grave Circle (`FX_Sigil_zone_hex`, `_t2`, `_t3`,
`_tick`, `_end`, `FX_Sigil_burst_hex`) and Crimson Aegis (`FX_Sigil_ward_blood`, `_t2`, `_t3`, `FX_Sigil_burst_blood`)
keep their effects for both heroes.

### 9.5 Character select and the Inventory
No new effect. The Heroes screen's panels and the Inventory's rarity glow use the menu's existing glow sprite
(section 7A.3); nothing from the VFX packs.

### 9.6 Parked for step 9: the set flames (not built in step 8)
So the choice is on file and step 9 does not start from nothing. All **not seen** on a held weapon.

| Set | Flame on the weapon | Second piece of look | Recolour |
|---|---|---|---|
| Frost | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Fire_Blue_Small_01.prefab` | edge glow, shader `Assets/Gravemarch/FX/Shaders/GMFxTrim.shader` | deeper ice blue; on the hero's weapon only (Storm's enemy glow is blue-white) |
| Hex | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_SpiritFire_01.prefab` | `GMFxTrim` | violet on the blue side, never magenta |
| Bone | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Fire_Small_01.prefab` with `FX_Embers_01.prefab` | `GMFxTrim` | ivory core, pale grave-green edge; not pale gold, not a white rim |
| Blood | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Blood_Drip_01.prefab` | no glow | dark wine drip, no bright red, no flame |

Swing arcs for set weapons come from the Hovl pack (`Sword Slash 1` to `17`), one per Domain, picked in step 9.

---

## 10. The biggest risks

1. **The approved Knight-Marshal changes most.** He loses his five spells and his off-hand casts, and the cleave now
   arrives as a card. The `-oldknight` side-by-side build is there so the owner can feel both.
2. **Techniques move or stop a hero the player is steering.** Headsman's Leap moves him; Bonebreaker's kick plants him
   0.3 s; every technique pauses the combo. The 1.2 s gap, the 60 degree rule and the roll-cancel are the guards. If
   the leap still feels like losing control, it becomes "leap only while you hold a move key toward the crowd" (the
   owner chose "fires by itself" on 2026-11-28; this stays on file only as the fallback if he changes his mind in play).
3. **One-hand clips on the greatsword.** Seven techniques times two weapon classes is fourteen clip checks, and
   wave 2 adds four techniques whose clips nobody has seen. Gate 0 exists for this.
4. **A ranged hero and the horde.** He may trivialise battles by circling, or die the moment he is boxed in. Measured
   in the Sorcerer proofs; tuned with his life, the bolt and Red Tide, not with new enemy rules.
5. **Pack effects nobody has seen in our camera.** Several All In 1 and Synty prefabs are picked by name. Some will be
   too cartoon or too bright; every one has a Sigil fallback.
6. **Saves.** One file becomes three and old skills are rewritten. The backup file, the fixture saves and the
   run-twice test are the guards.
7. **The Sorcerer's loot is thin until step 9** (shared slots only).
8. **Four lanes near `Hero.cs`, `Build.cs` and `Abilities.cs`.** The seam freezes them; if a lane finds it needs one,
   it asks Core A.
9. **Eleven skills to choose six from** is a narrow choice for the Sorcerer, and Hex is the widest. Known and
   accepted for Early Access. With wave 2 the Knight-Marshal chooses from fifteen: see risk 12.
10. **We own no spin, stomp or war-cry clip by name.** Whirlwind is out. Rime Stomp, War Cry and Dooming Blow each
    rest on a clip chosen by its file name; any of them may fail Gate 0. Each has a fallback, and the rule is to
    ship one skill fewer in that Domain before using a clip nobody passed. Wave 2 is cut first if the lane runs long.
11. **Two techniques that move the hero** (Headsman's Leap, Onslaught), both firing by themselves. This doubles
    risk 2. The shared 3 s lock and the legal-ground rules are the guards; if the owner feels pushed around,
    Onslaught is the one to drop.
12. **The Knight-Marshal has 12 skills of his own, the Sorcerer 8.** The Knight-Marshal's cards are spread thinner,
    so a given technique comes up less often, and the heroes are no longer built to one count (open question 3).
    The Knight lane is also the heaviest lane now: eleven techniques.
13. **War Cry is the first skill that only strengthens the hero.** With Fervour, Blood points and Crimson Aegis it
    may stack into too much attack speed or healing. The life-steal cap covers healing; attack speed is measured
    in the wave 2 numbers.
14. **The Inventory with no panel may be hard to read over a bright map,** and a hero drawn over the map may look
    pasted on. The readability proofs decide; the fix is a bigger glow under him, not a panel.
15. **Epic purple sits beside Hex violet,** and the teal bolt sits between Frost blue and the greens. Shade alone
    does not separate them; the "colour on a box means rarity" rule does. If a Hex item of Epic rarity still
    confuses, the owner hears it before anything else changes.
16. **Renamed rarities.** "Worn, Tempered, Lordly" become "Common, Rare, Epic" on screen while the code and old
    briefs keep the old words; Ancient has no place in the owner's four colours yet (open question 2).
17. **Three lanes build the same UI prefab.** Without the rule in 2.4 (lanes do not merge `GMUIRoot.prefab`; Core A
    rebuilds it) the merges collide in a file nobody can merge by hand.

---

## 11. Decided by the owner (2026-11-28), and what is still open

### Decided
Each answer is applied in the section named.

1. **The Cleave is earned as the attack's Mastery card.** A new conquest starts without it (3.1).
2. **The bolt is corpse-light teal, in the Sigil (rune) style.** The colour board and the pack style are dropped
   (section 7 Gate 0, 9.3).
3. **Old conquests swap the spells for the technique of the same Domain** (6.3, migration step 5).
4. **The card is named "Weapon Attack".** The Mastery names stay, with one change for a clash I found: the leap's
   Mastery "Executioner" becomes "Final Stroke", because the item "Executioner's Greatsword" exists (3.2).
5. **Bonebreaker is a kick until step 9 brings shields** (3.2).
6. **The Sorcerer starts in the plainest outfit, in dark indigo** (section 4 Gate 0; the lead names the outfit).
7. **Sorcerer loot is gloves, boots and trinkets until step 9** (4.1).
8. **Headsman's Leap fires by itself** (3.2). I applied the same answer to Onslaught (3.5).
9. **The big upgrade cards (Capstones and Evolutions for the other skills) come in step 9** (3.2, section 1).
10. **The Sorcerer uses the same Create Hero screen** (6.1).

Also from the owner on 2026-11-28: more Knight-Marshal melee skills (3.5), the Armoury becomes the Inventory (7A),
and more stats on items in step 9 (not designed here).

### Still open (none blocks the build; each has a default)
1. **Whirlwind.** We own no spin clip, so there is none in step 8. Gate 0 renders a test of a body turned by code,
   as Red Harvest does today. If you like it, should it become Red Harvest's big card in step 9; or do you want a
   bought spin clip looked for (your yes before any buy); or leave Red Harvest as the spin? Default: leave it.
2. **The fourth rarity.** You named Common, Rare, Epic and Set. The game also has Ancient today, above Lordly.
   Default: Worn, Tempered and Lordly become Common, Rare and Epic; Ancient keeps its name, gold and crown above
   Epic; Set green waits for step 9's set items. Or should Ancient go, or take another colour?
3. **The Knight-Marshal now has 12 skills of his own and the Sorcerer 8.** Default: ship it uneven and give the
   Sorcerer four more spells in step 9. Or hold the four new techniques back until the Sorcerer has his?

### Owner's answers to the second questions (2026-11-28)
1. Whirlwind: none. Red Harvest stays the spin; no code-turned whirlwind and no clip bought.
2. Ancient rarity stays: ember gold with its crown, above Epic.
3. Knight-Marshal 12 skills vs Sorcerer 8 ships uneven for now. Written down: the Sorcerer gets 4 more spells later (plan step 9 item).
