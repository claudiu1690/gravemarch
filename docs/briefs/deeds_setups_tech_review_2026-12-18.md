# Deeds and Setups: pre-build technical review (Opus, 2026-12-18)

Read-only review of the design against the code. No project file was changed. Unity, builds and the game were
not run. Checked against `Assets/Gravemarch` (Core/Scripts, UI/Scripts, FX/Runtime, Core/Camera, Core/Editor).

Reviewed: `deeds_setups_detail_2026-12-17.md`, `setup_infusion_2026-12-18.md` (with "Owner decisions (18 Dec)"),
`setup_looks_survey_2026-12-18.md`, `deeds_visuals/design.md` (style B).

Severity: **blocker** = the design as written cannot be built correctly, or it breaks saves or another system.
**must-design** = the owner or Fable must pick before Codex builds it. **minor** = Codex fixes it in passing.

---

## 1. Main-attack hooks

### 1.1 "The heavy third swing" means three different things in code (blocker)

| What | Where | Behaviour |
|---|---|---|
| Combo finisher (`combo == 3`, `curMove.name == "finisher"`) | `Hero.cs:896`, `Hero.cs:901`, `Hero.cs:1152`, `Hero.cs:1202` | `combo = state == State.Attack ? combo % 3 + 1 : 1`: the chain **resets to swing 1** every time a swing starts from Free or after a cast. Auto-fire casts skills between swings, so with 4 to 6 skills the finisher is often never reached. |
| The real heavy attack (`State.Heavy`, RMB / pad Y) | `Hero.cs:513`, `Hero.cs:895`, `Hero.cs:900`, `GameInput.cs:58,72` | A separate move, damage x2.4, pressed by the player. RMB is also bound to the Sigil (`GameInput.cs:61`). The Sigil cast also runs in `State.Heavy` (`Hero.cs:701`), saved only by `sigilPending` in `Resolve` (`Hero.cs:1128`). |
| "Every third swing" of Marshal's Cleave / Sundering Blow | `Abilities.Cleave.cs:35-37`, `SkillTracks.cs:124-125` | Its own counter `swings`, never reset by casts, counted only when Path A or B is taken. Relentless / Quick Verdict make it every **second** swing. The card text says "Every third swing cleaves" (`ForkData.Lane2.cs`). |

The design says plates "grow faster with Relentless and Quick Verdict", which is only true for the third row.
If the plate hook uses the combo finisher, the plate and the cleave land on different swings, and plates stall
in skill-heavy builds. If it uses `State.Heavy`, RMB spam grows plates.

**Fix:** add one hero-level counter of resolved weapon swings (`Hero` field, incremented once per `Resolve` /
`ResolveTyped` when `state == State.Attack`, reset on `Forks.BattleStarted`), and fire "heavy third swing"
events on `count % SkillTracks.CleaveEvery(attack) == 0` when that swing hit at least one foe. Use the same
counter for Marshal's Cleave so the cleave, the plate and the big slash are the same swing. Exclude
`State.Heavy` (RMB) unless the owner says otherwise. Decision D1.

### 1.2 Sorcerer's third cast is clean (minor)

`SorcererCombat.Bolt.cs:13, 33-38, 50`: `boltCasts` cycles 0, 1, 2; `step == 3` is the heavy cast, with or
without Paths (Grave Bolt is `heavy && side == B`, `:53`). The third cast fires up to three bolts plus a burst
(`:61, :360-380`), so a "heavy third cast hits" event can fire up to four times. **Fix:** one plate per cast:
set a per-`BoltCast` flag on the first hit of a step-3 cast.

### 1.3 Weapon hits: what the hook counts today (must-design)

`Skills.cs:269`: `weaponHit = s?.def.id == "bolt" || (s == null && WeaponBlow && directContact)`.

- Knight: only the sword's own swing and the mace ring count. **Marshal's Cleave does not**: it calls
  `Skills.Arc(..., s = cleave skill)` (`Abilities.Cleave.cs:78`) after `WeaponBlow` is cleared
  (`Hero.cs:1164`, `Skills.ClearSwing` at `Hero.cs:1238`). Sundering Blow's wave goes through
  `SunderingCast` with the skill too. The brief's line "'Hit' means ... swings, the cleave, the shockwave" is
  wrong for the code.
- Sorcerer: every Staff Bolt damage counts, including split bolts (depth > 0), the heavy burst and the Grave
  Bolt (`SorcererCombat.Bolt.cs:298, :373`, all via `Strike(skill, ...)` → `HitOne`).

So Frost "per hit" and Blood "5%" are much stronger on the Sorcerer (splits + bursts) than the brief assumes,
and the Knight's cleave Paths do not carry the setup. **Fix:** decide whether cleave and shockwave are "your
sword" (D2). If yes, pass a `weaponSetup: true` flag through the cleave/shockwave `Arc` calls, not
`WeaponBlow` (that flag also changes flinch rules, `Enemy.cs:779-783`).

### 1.4 Staff Bolts do roll crits, at a lower rate than the sword (minor)

`Skills.cs:258`: every `HitOne` rolls `0.1 + Stats.Crit + (s == null ? ExtraCrit : 0)`. `ExtraCrit` is the
sword type's own crit (`Hero.cs:1215`), so the sword crits about 10 points more often than bolts. STATS shows
only `0.1 + Crit` (`Stats.cs:58`), so the sword's extra share is already hidden. Bolt crits are per bolt
(`Skills.LastCrit` after each `Strike`); `Skills.LastArcCrit` (`Skills.cs:168`) exists only for arc and line
swings. **Fix:** read `Skills.LastCrit` after the depth-0 `Strike` in `BoltProjectile`.

### 1.5 The second stroke: where it hooks, and what it must not re-trigger (blocker until specified)

Hook: Knight in `ResolveTyped` after `bool crit = Skills.LastArcCrit` (`Hero.cs:1229`) and in the legacy
`Resolve` after `Skills.Arc` (`Hero.cs:1163`). Sorcerer after the depth-0 `Strike` in `BoltProjectile`
(`SorcererCombat.Bolt.cs:298`).

It **must not call `Resolve`/`ResolveTyped` again**. Those consume or set state once per real swing:
`oathSwings--` (Oathbreaker), `ironoathReady` (Ironoath Bulwark), `pressingOn` (Pressing On, `Hero.cs:1167, 1240`),
`SwingStats` / `TypeSwings` (bot counters), `ultimate01`, `Abilities.OnSwing` (the cleave counter, `swings++`),
the AutoPilot swing observers (`Hero.cs:1260`). Call `Skills.Arc` / `Skills.Line` directly with `WeaponBlow = true`,
`SwingType` set and a new static `Skills.SecondStroke = true` guard.

What a second hit will still trigger, and the answer for each:

| System | Code | Should it? | Fix |
|---|---|---|---|
| Another second stroke | the crit roll in `HitOne` (`Skills.cs:258`) | No (design: never) | Skip the hook while `Skills.SecondStroke` is set. |
| Open Guard forced crit | `Forks.ForcesCrit` (`Skills.cs:258`, `Forks.cs:217`) | Yes, once | Guard above stops the loop. |
| Domain 3 weapon rules (Chill, Curse, Bleed, Brittle) | `Enemy.cs:692` → `DomainRules.WeaponHit` | Yes (design says it is a sword hit) | none |
| Life steal | `Skills.cs:260` | Yes | none |
| Black Verdict Signet (Curse on crit) | `Skills.cs:260` | Yes | none |
| Rune of the First Blow | `RuneHooks.cs:80-87` (first hit per foe) | Yes, on fresh foes only | none |
| Open Wound | `RuneHooks.cs:89-92` | Yes | none |
| `Forks.HitMultiplier` next-hit exposures | `Forks.cs:200-214` | They are consumed by the second hit | Accept, or skip `nextHitOnly` marks for the second stroke. |
| Sword falloff past N foes | `Skills.cs:128-137` | Yes, same hidden rule | Pass the same `maxHits`. |
| Kills: flask fill, Bone 9 spikes, Harvest, XP, Hex 6/9 | `Abilities.OnKill`, `Hero.cs:140` | Yes (kills are kills) | none |
| Deeds counters | new | Count it as a sword kill/hit | none |
| Weapon damage ledger in the Knight bot | `AutoPilotStep8Knight.cs:170-172` (`WeaponLedger` read only around `Resolve`, `Hero.cs:1104-1113`) | Must include it | Log second-stroke damage under its own source name (see 6.1). |

Timing: use `Battle.After(0.35f, ...)` (`Battle.cs:149`) with a live check like `ForkCombatLane2.Live` (hero
alive, battle not over, same battle). Freeze the origin and aim at the first swing (design: "same place").
Sorcerer: cap at one second burst per cast (a 3-bolt heavy cast and Bolt Storm volleys can crit several times).

### 1.6 Blood 5% versus the life-steal limit (must-design)

`Hero.cs:304-312`: all life steal shares one limit, 3% of max life a second. `Stats.LifeSteal` (`Stats.cs:148`)
is applied on **every** hit, skills too (`Skills.cs:260`), and before the crit multiplier, so "5% of their damage"
is 5% of the pre-crit, pre-Curse/Brittle damage. A Blood-heavy build (Blood points 2% each, Leech 1% each, War
Cry) is already at the limit in a crowd, so the setup adds nothing there; at low Blood it is the whole heal.
The STATS row "Life steal" (`Stats.cs:59`) shows one total for all hits; adding 5% there would be wrong, as the
setup is weapon-only.
**Fix:** heal `dmg * 0.05f` through `Hero.LifeSteal` only when `weaponHit` is true; show it on its own STATS line
("Weapon life steal: Red Marshal 5%"), keep the 3% limit off screen. Bot must log healing a minute with and without
the setup at Blood 0, 6 and 9 points.

### 1.7 Frost Chill per hit and Frost 3 (must-design)

`Enemy.cs:877-890`: chill adds stacks; freeze at 4 stacks, 3 with Frost 3 (`DomainRules.DeepChill`). Setup
(1) + Frost 3 (1) = 2 a hit: every foe in a swing freezes on the second hit. Freezing **cancels a tell**
(`Enemy.cs:889`: `state == Tell → Chase`). Lords resist half of all Chill (`:879`) and freeze 0.6 s, but at
two stacks a hit a Lord or the Pale Regent can still be frozen out of most tells. Sorcerer: splits and bursts
Chill too (1.3).
**Fix:** bot logs Lord/Regent tells cancelled by freeze per minute; if needed the setup's Chill skips bosses or
the boss freeze gains a short immunity (a number, no new visible rule).

### 1.8 Bone plates versus damage taken (must-design)

- The 40% floor is only inside `Stats.DamageTaken` (`Stats.cs:143`). `Hero.TakeHit` multiplies other factors
  after it (Colossus Heart, Bulwark ward 0.6, Iron, Unmoved, Hexed, `Forks.DamageTaken`;
  `Hero.cs:1590-1597`, `Abilities.cs:266`). If plates are multiplied in `TakeHit` they bypass the floor; if put
  in `Stats.DamageTaken` they obey it, and the STATS "Damage taken" row then changes with plates held.
  **Fix:** put plates in `Stats.DamageTaken` (floor holds) and show "Bone plates: 6% each while held" as a row
  source, not a changing value.
- **Which blows break a plate.** Plates should break after shields: in `TakeHit` after
  `dmg = Abilities.OnHit(...)` and `if (dmg <= 0) return;` (`Hero.cs:1617-1618`), so a Bulwark charge or the Aegis
  soaking the whole blow costs no plate. But `TakeHit` is also called every tick by ground hazards with no
  attacker: `FloorZone.cs:156`, `PyreFire.cs:58`, the Regent's circle ticks (`BattleRegent.cs:518`), Storm
  strikes (`StormStrikes.cs:407`), Lord lanes (`Horde.cs:1161`). A standing hazard would strip four plates in
  a second. **Fix (D5):** only a blow from a foe or a projectile breaks a plate (`src != null || projectileRank >= 0`),
  with at most one break per 0.25 s; hazard ticks thin but do not break. The debug kill `AutoPilotMarch.cs:359`
  is irrelevant.
- **Second Ward plates** (`Abilities.Wards.cs:53-87, 106-127`, `KnightFxFork.Lane4.cs:853+`) and **Bloodstones**
  (`SorcererCombat.Blood.cs:221-390`) are separate systems with their own arrays; nothing shared. The Second Ward
  plate class is the right template (orbit, `HeldBy`, break toward the attacker). Do not reuse its slots.
- **FX budget evicts persistent effects.** `FxPool.Budget = 220` (`FxPool.cs:21`); at the cap the oldest
  non-held effect is recycled (`FxPool.cs:528-531`). Only the rune weapon sets `held` (`FxPool.cs:235`). The Second
  Ward plates use `life = Infinity` but are not held, so in a 100-foe fight they can vanish (existing latent bug).
  **Fix:** spawn the bones as held leases (the `HoldRedesignedWeapon` pattern), or as plain GameObjects owned by
  the hero, outside the pool.
- **Mesh paths in the brief are wrong** (minor). `FX/Redesign/Meshes/` holds only `SM_Prop_Bone_01`,
  `SM_Env_Bones_Ribs_01`, `SM_Env_Bones_Skull_01`, `BoneChip`. `SM_Prop_Bone_03` is in
  `Synty/PolygonDarkFortress/Models/`, `SM_Prop_Skull_01` in `Synty/PolygonDarkFantasy/` and `PolygonDarkFortress/`.
- Bone setup + Bone 6 already fires a bone shard at the next foe when a Brittle foe dies (`DomainRules.cs:71`).
  Not the setup, but it is "a bone flying"; flagged only (minor).

## 2. Colour split

| Piece | Today | Conflict |
|---|---|---|
| Knight slash (Hovl Sword Slash 10, owned) | `GMFxBlade.PlayKnightSlash` → `FxPool.PlayOwnedKnight(KnightFx.WeaponSlash, ..., null)` (`GMFxBlade.cs:148`): **no tint parameter** | Needs a tint path for owned Knight FX. Material is premultiplied alpha (SrcBlend One, DstBlend OneMinusSrcAlpha, `Hovl Studio/HSFiles/Materials/SwordSlash10.mat:104,118`), so a dark "soot" copy is possible, but check that the shader uses vertex colour before promising black. |
| Knight rune trail | `GMFxWeaponHook.OnSwing` (`GMFxWeaponHook.cs:68-76`): with a non-Blood rune, `dc = RuneTint(rune)` and `glow.StartTrail(hilt, tip)`: the trail ribbon is drawn by `RuneBladeGlow`, the same component as the blade glow (`:470-496`) | "Runes keep the blade glow, setup colours the trail" splits one component. **Fix:** give `StartTrail` an override colour pair from the setup; the glow keeps the rune. With a Blood rune today there is no rune trail (`BloodCount > 0`), so the setup trail must not depend on the rune ribbon existing. |
| Knight trail fallback | `SwingCall.domain = Weapons.Domain` → `DomainTrail` (`Hero.cs:1246`, `GMFxWeaponHook.cs:45-49`) | The cleanest hook: set the setup Domain here and make it win over `RuneTint`. |
| Knight hit FX | `GMFxWeaponHook.OnHit` → `PlayOwnedKnight(KnightFx.WeaponHit, ..., null)` (`:123-131`); also `k_hit` with `ImpactTint` (`Skills.cs:185`) | No tint for the owned hit; add one. Max 6 hits a frame (`:120`). |
| Sorcerer bolt | `BoltCast(skill, RuneBook.Socketed(0) ?? Socketed(1))` (`SorcererCombat.Bolt.cs:64`); `TintBolt(..., Palette(head ?? shaft))` (`SorcererFx.cs:212-213`, `SorcererFx.Paths.cs:70`) | Add an `Ink` override on `BoltCast` for the core and burst. **Blood rune:** `RuneEffects.BloodStaffBolt` is subscribed to every played bolt (`RuneHooks.cs:44`) and adds blood to it; with a Frost setup the bolt is ice-blue with blood drips. Decide (D3). |
| Staff flame | `TintStaffFlame(staffFlame, Palette(head ?? shaft).body)` (`HeroBody.Sorcerer.cs:237`) | Keeps the rune, as approved. |

Other colour risks: the Hex setup's "witchfall strike family" for the Sorcerer burst re-uses Witchfall's own effect,
against the unique-skill-VFX rule (recolour is allowed since 7 Dec, but Witchfall and the setup would then look the
same on one screen) (minor). Frost "pale ice blue" sits next to the Storm's blue-white enemy trim; check side by side.

## 3. Looks

- **One integer for both heroes, clamped to the milestone count.** `Campaign.KnightLookIndex` is saved as
  `knightLookIndex` (`Campaign.cs:151, 361`), used for the Sorcerer too (`GM.cs:742`), and clamped on load to
  `KnightLooks.LastIndex` = 3 (`Campaign.cs:423`) and on wear to `UnlockedIndex(LordWins)` (`Campaign.cs:55, 71`).
  Appending 8 looks to `KnightLooks.sets` or `SorcererCatalogue.looks` makes them unreachable (clamped) and makes
  ownership "index <= unlocked" wrong (`GMHeroSelectScreen.cs:170`, `GMMusterHall.cs:92`). (blocker)
  **Fix:** keep the 4 milestone looks as they are. Put setup looks in a separate list per hero, keyed by setup
  id, and apply them as an override at the one dressing point `GM.DressBody` (`GM.cs:737-746`) and in
  `HeroPreview.DressForMenu` (`HeroPreview.cs:92-110`; pause, runes, reward portraits) and the Muster Hall's
  `Dress` (`GMMusterHall.cs:147-167`). No save field for the look itself: it follows the march's setup.
- **Which look wins (D4).** The design says "Lords give the armour" and "the setup dresses the hero". If the setup
  look overrides, a player who earns the Dark Knight sees it on the reward page (`MarchRun.cs:516-519`,
  `GMRewardScreen.Previews.cs:210`) but does not wear it on a Domain setup until a plain march. Options: setup look
  always; setup look with a Hall toggle; setup look only on the plain start's opposite. Decide before the build.
- **Milestones: code 1, 8, 20** (`KnightLooks.cs:10`); the Deeds doc says 1, 5, 12. The six Lord look rows must read
  from `KnightLooks.WinsForIndex`, never from text (must-design: pick the numbers).
- **Grips.** The Sorcerer's staff and ray seat from the look's own `Set` (`SorcererCombat.cs:131-138`,
  `art.looks[Caster.body.StaffLook]`), and Knight sets carry `swordPath`, palms and grip Ys (`KnightLooks.cs:52-56`).
  Each new set must copy those from its hero's current set, or the staff/sword seats at zero (blocker for the
  looks round, easy fix in `KnightLooksBuild.cs` / `SorcererSandboxBuild.Looks.cs`).
- Horns, bat wings, bone wings, capes against the greatsword's 360° finisher (`Weapons.cs:123`) and the staff:
  check in the looks sandbox from the game camera, with swing close-ups (survey already says so).
- Colour maps: `Part.colourMapOverride` + `GearLooks` cell sorting keep the Synty shader. Skeleton (`SN01`) parts on
  the hero were checked bound, not in combat (survey).

## 4. Saves

- **Where hero progress lives:** the campaign checkpoint, one file per hero (`Campaign.cs:296` `SlotPath`, main
  `gravemarch_save.json`), JsonUtility, `SaveVersion = 11` (`Campaign.cs:139`). Missing fields read as defaults, so
  new fields do not break old files. Any version bump would archive saves (`ArchiveOldSaves`, `Campaign.cs:162+`):
  do not bump (owner rule).
- **Every march starts a new `Campaign`** and copies kept things through `InheritKept` (`MarchRun.cs:280-292`,
  `Campaign.cs:84-90`). Any Deeds field not copied there is **lost at the next march** (blocker if stored in the
  checkpoint).
- **NEW GAME does not exist as a reset.** Title NEW GAME opens the Muster Hall (`GM.cs:441`). Only "START ANEW"
  (`GMMusterHall.cs:593-612`) is fresh: it calls `StartMarch(..., keepRunes: !fresh)` (`GM.cs:527`), which drops
  runes and keeps Lord wins, looks, Storm and Storm marks. The Deeds doc says Deeds are "cleared by NEW GAME only".
  If Deeds clear on START ANEW, the setups vanish while the Lord look rows (from `LordWins`) stay lit. (must-design, D6)
  **Recommend:** Deeds and "last setup used" survive START ANEW like looks; runes still reset.
- **"Written to the save at once"** mid-battle: `Campaign.Save()` writes the whole checkpoint including the march
  (`Campaign.cs:306-320`), so a mid-battle Deed would also rewrite Continue's state. `CanSaveCampaign` is false in the
  sandbox, autopilot, quick play and clip capture (`GM.cs:567-576`).
  **Fix:** store Deeds in their own small file (`gravemarch_deeds.json`, both heroes, ids + unread ids), written at
  once, never archived by checkpoint versions, with its own path override for bots and a mock set for the sandbox.
  "Both" and the title DEEDS page then need no second hero slot (the other hero's slot may not exist, `Campaign.cs:298-303`).
- **The march's setup** goes in `MarchRun.Checkpoint` (`MarchRun.cs:126-141`), so Continue restores the main-attack
  effect and look. The starter skill already rides `Carry.Capture(build)`.
- **Backfill on old saves:** Lord look rows and the Storm row from `LordWins`/`StormOpen`, as designed. Domain Deeds:
  `earned[]` is re-derived on the first map sync for old saves (`Campaign.cs:427-431`), so a Deed hook on
  `ObservePoints` (`Build.cs:133-142`) would fire old thresholds as "new" at load. Fire Deeds from battle events, not
  from `earned` changes (minor).
- The Bone setup's free 3 points (Deeds doc) would grant "Earn Brittle Bones" at march start (minor; exclude, or drop
  the 3 points, see D7).

## 5. UI

| Screen | Collision | Fix |
|---|---|---|
| Setup picker | Insert between the Hall's BEGIN / START ANEW and `BeginHeroMarch` (`GM.cs:477-527`). Every other march start bypasses it: `StartHeroForTest` (`GM.cs:533-537`), Quick Play (`MarchRun.cs:251-276`), debug panel, sandbox. | Picker lives in the hall scene before `TravelFromHall`; all other paths take a `-setup <id>` flag, default plain. |
| Muster Hall | Already shows "FIRST SKILL: You pick one by level 5" (`GMMusterHall.cs:381-389`), a rule the owner removed on 15 Dec (`Build.cs:336-337`); wrong again once a setup gives a skill. Row "Battle X of 9" clamps to 9 (`GMMusterHall.cs:430, 593`) but a march is 14 (`MarchRun.cs:72`). Text sizes 16 to 19 (design says nothing under 24). | Replace FIRST SKILL with the setup line; fix "of 9" to `MarchRun.Steps`. |
| Pause book, 5th tab | Rail is 744 px for 4 tabs of 180 at 188 steps (`GMPauseScreen.cs:75-87`); a 5th tab ends at 932 and hits the header at x 924. `armoury = tabs[3]`, `% 4` cycling and digits 1-4 (`:89, :379-386`), `G` key to tab 3 (`:378`). `GMPauseAudit` loops `tab < 4` (`GMPauseAudit.cs:87, 128`); `GMUIMockShots.cs:168` too. | Tabs 144 wide or move the header; cycle by `tabs.Length`; add digit 5; update both audits. |
| Title | 5 buttons in a 652 px panel (`GMTitleScreen.cs:52-58`). | Panel grows or buttons shrink for DEEDS; check the save summary line still fits. |
| Reward screen | Page order is Rune → Skill in the spoils → Look (`GMRewardScreen.cs:331-336`); the design's order omits the Skill page. | Deeds page after Skill, before Look. Its own keyboard/pad nav exists (`:306-327`); reuse `actions`. |
| Result screen | Per battle ("CONTINUE TO MAP", `GMResultScreen.MenusB.cs:72`). "DEEDS THIS MARCH" and "NEXT SETUP" belong on the march-end screens (defeat, Regent, `GMResultScreen.Regent.cs`). | Show the block only on the last result of a march. |
| Battle plate | Top-right toast; banners already use `GameEvents.Banner` (rune names, "+1 FLASK", `Hero.cs:145`, `RuneHooks.cs:68`). | Queue behind level-up and banners as designed; check the Boss feed (`HudBossFeed.cs`) corner. |
| Pad / keyboard | Menus use custom per-screen nav (pause: shoulders/Q/E, `GMPauseScreen.cs:379`; Hall: arrows/1/2, `GMMusterHall.cs:661-666`); `Navigation.Mode.None` on tabs. | Picker and DEEDS page need their own Up/Down/Left/Right/South/East handling like `GMRewardScreen.Update`. No key hints on screen. |
| Text fit | Style B's 264 px banner column at Museum 24 (~12.5 px a letter) holds about 16 letters a Path name; longest Knight names ("Marshal's Cleave" 16, "Commanding Roar" 15) fit only just. The Sorcerer list (24 Paths) was not in the mocks. | Run `VerifyTextFit`-style checks on all 54 names at 1280×720 and 3840×2160 before review. |

## 6. Bot, audits, sandbox

- **6.1 Damage share.** Sword damage reports as "Sword" (`Battle.cs:581-584`, null source). Second strokes and
  plates need their own sources ("Second stroke", and "damage the plates took off" as a hero-side ledger) or the
  bot cannot measure the design's pass criteria. `AutoPilotStep8Knight.WeaponLedger` (`:170-172`) will miss a delayed
  second stroke.
- **6.2 `GMLevelUpCardsAudit`** still throws when no crowd skill is offered by level 5 (`GMLevelUpCardsAudit.cs:55-57`),
  a rule removed on 15 Dec. It also builds `new Build()` with no starter. It must learn setups (start with the starter
  skill, Domain added to `Build.AllowedDomains`) and lose the stale check.
- **6.3 Deal rules.** "Frost cards from the first battle" needs the setup Domain added to `Build.AllowedDomains`
  wherever GM sets it (`GM.cs:627, 854, 858`; default `{ Bone }`, `Build.cs:171`). The 15 Dec rule "every hand carries
  one upgrade for an owned skill other than the weapon" (`Build.cs:338-345`) means a setup starter gets an upgrade
  card in **every** hand from level 2. That is strong; it also makes the bot's "starter never upgraded" run a choice,
  not the deal. (must-design)
- **6.4 Bots:** `AutoPilotStep8Knight`, `AutoPilotSorcerer.*`, `AutoPilotPlayerMarch` start marches through
  `StartHeroForTest` / `StartMarch`: add `-setup <id>` and log it in the march entry note (`AutoPilotPlayerMarch.cs:296`).
  `KnightMarchProof` was not found under `Assets/` (no class or file by that name).
- **6.5 Sandbox:** the owner reviews in a sandbox exe; `CanSaveCampaign` is false there, so Deeds need a mock state
  and the picker needs "pick any setup". Add one sandbox screen for: four setups side by side per hero (trail, hit,
  bolt, look), plates with Second Ward and with Bloodstones, and the 22 m 100-foe still from the brief.

## 7. Other risks

- **Performance.** Four bones + four crumbs per hero is cheap. Second strokes double the slash FX on most crowd
  swings (a crit on any struck foe calls it; the sword hits every foe in its shape, `Skills.cs:128`); with 8 foes at
  ~20% the chance is over 80% a swing. Keep the second stroke's hit marks inside the existing 6-a-frame cap
  (`GMFxWeaponHook.cs:120`). Sorcerer: cap second bursts per cast (1.5).
- **Hidden rules on screen.** Must stay off: the life-steal limit, sword falloff, "a second stroke never causes
  another", the sword's extra crit, hazard ticks not breaking plates, any boss Chill immunity. STATS rows should name
  the setup as a source without numbers for those rules.
- **Cards made pointless.** Black Verdict Signet + Hex setup doubles Curse-on-crit work (both fine). Earthshaker
  ("hits again after a cleave") and the second stroke both re-hit: check they read differently in the sandbox.
  Tempered Plate cards hit the 40% floor sooner with plates (design accepts).
- **Doc contradictions to settle:** Bone setup "3 Bone points" (Deeds doc, section 2) versus "the setup gives no
  points" (infusion, "How it stacks"); look milestones 1/5/12 versus code 1/8/20; "heavy third swing" (1.1).
- **Steam achievements:** no Steamworks code in the project (searched `SteamUserStats`, `Steamworks`,
  "achievement"). Give every Deed a stable string id now, so a later Steam pass maps achievements to Deed ids
  instead of adding a second tracker. Keep Steam achievement count well under the Deeds count (owner choice later).
- **Old command-line modes** (`-oldstart`, `-legacyanim`, `HeroKit.OldKnight`; `Stats.cs:110`, `Hero.cs:33`,
  `HeroKit.cs:35`): setups should be disabled under them so old comparison clips still run (minor).

---

## Decisions needed before round 1 (in order)

1. **D1, "heavy third swing":** one hero swing counter shared with Marshal's Cleave / Sundering Blow (every 3rd,
   every 2nd with Relentless / Quick Verdict), not the combo finisher and not the RMB heavy. Recommend yes.
2. **D6, NEW GAME / START ANEW:** Deeds and last setup survive START ANEW (only runes reset), stored in their own
   file. Recommend yes. Also: are Deeds ever reset (an Options "reset progress")?
3. **D4, which look is worn:** setup look always for that march, or a Hall choice between the setup look and the
   earned Lord look.
4. **D2, does the Knight's cleave / shockwave count as "your sword"** for Chill, 5% heal and the second stroke?
   Today it does not.
5. **D5, plates and hazards:** only blows from foes and projectiles break a plate, max one per 0.25 s.
6. **D3, Blood rune on a Domain-setup bolt:** keep the rune's blood drip on a setup-coloured bolt, or drop it.
7. **D7, Bone setup's 3 free Bone points:** in or out (the two docs disagree).
8. **Look milestones:** 1/8/20 (code) or 1/5/12 (Deeds doc and BUILD_DESIGN).
9. **Starter upgrade in every hand** (15 Dec deal rule): accept for setups, or exempt the starter.
10. **Plain start +10%** (already open).
