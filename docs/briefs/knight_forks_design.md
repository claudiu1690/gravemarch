# Knight skill forks: the design four lanes build from

> **On-screen word (owner, 2026-12-07):** players never see "Fork". The card tag is **PATH**, the hand header is "<SKILL> · choose your path", the SKILLS tab caption is "Path". "Fork" stays only as the code and doc name.
> **Chain line (owner, 2026-12-07):** line 3, the heavy chain, is the default.

_Written 2026-12-07 by Fable (creative director). Docs only: no code, asset, scene, plan or save was changed, nothing was run._
_Sources: `docs/BUILD_DESIGN.md` (approved 7 Dec) sections 2.1, 2.2, 8.1 to 8.4, 10; `docs/KNIGHT_PLAN.md`; `build_facts.md`; and the
code as it is on disk on branch round37._

**How to read this**

- **[owner]** = decided in BUILD_DESIGN. **[code]** = read from source today, with file and line. Paths are relative to
  `Assets/Gravemarch/` unless they start with `Assets/` or `docs/`.
- **(P)** = my proposal. Every number marked (P) is a start value; near enough is fine, no extra rules to hit a target.
- Fork names, fork card text and side card text are taken word for word from BUILD_DESIGN 2.2. Where the code shows a text
  cannot be true as written, section 5 says so; I did not change it here.
- I could not look at any particle effect (nothing was run). Every effect pick is a **candidate that exists on disk and
  is not used by another skill**, with one fallback. The effects sheet (KNIGHT_PLAN step B) decides.

---

## 1. The fork contract

### 1.1 What today's code does, in the places the fork replaces

| Fact | Where |
|---|---|
| A skill's state is `OwnedSkill`: `up[5]` (cards taken per track), `mastery`, `capstone`, `evolved`, `level`. `Upgrades` = sum of `up`. | `Core/Scripts/Build.cs:8-30` |
| The deal is `RollOffers17`: Mastery at 3 small upgrades (weight 4), big track after the Mastery (4), Capstone (3) and Evolution (6) at 6 small upgrades, one small upgrade per skill (1.6), new skill (1.5 / 0.8), passive (1.0). One card per skill per hand (`pool.RemoveAll(p => p.o.skill == o.skill)`). | `Build.cs:164-223` |
| Card text is built in `View17`; the effect line is cut at 110 characters. | `Build.cs:269-344` |
| Track and Mastery data: `SkillTracks.Defs` (cleave, bulwark, gravecircle, harvest, aegis) and `Techniques.Tracks` (the ten techniques, class `Rule`). | `SkillTracks.cs:24-57`, `Techniques.cs:101-153` |
| Technique behaviour is one static function per skill (`Sweep`, `Shatter`, `Thrust`, `Landing`, `Flurry`/`Cut`, `Kick`, `Quake`, `Stomp`, `Doom`, `Cry`), called from `Resolve` on the clip's contact frame. Each reads `s.mastery` inline. | `Techniques.cs:420-833` |
| Weapon Attack, Red Harvest, Grave Circle, Bulwark and Crimson Aegis live in `Abilities` (`OnSwing`, `OnKill`, `Tick`, `OnHit`, `OnOverheal`). | `Abilities.cs:131-492` |
| Knight effects are a catalogue of 42 keyed prefabs (`KnightFxBuild.Kits`), played through `KnightFx.Play` / `KnightFxWave2.Play`. `KnightFx.Begin` fails unless the catalogue holds **exactly 42** sources, and reports any prefab GUID used twice across the Knight and Sorcerer catalogues. | `Core/Scripts/Editor/KnightFxBuild.cs:32-78`, `KnightFx.cs:26-70` |
| Per-effect shaping is dispatched by key in `FxPool` (`KnightFxWave2.Owns(role)` → `Shape`, else `KnightFxLimits.Tint`). | `FxPool.cs:545-565` |
| The Sorcerer's twelve spells read the same `mastery` / `capstone` / `evolved` fields. | `SorcererCombat*.cs`, `Spells.cs`, `SorcererSkills.cs` |
| Save: `Carry.Ability` stores `id, level, up, mastery, capstone, evolved, runes`. `Campaign.SaveVersion = 6`; an older file is moved aside, not deleted. | `Carry.cs:33-56`, `Campaign.cs:98, 152-178` |

### 1.2 Scope decision for this step **(P1, the lead confirms before lanes start)**

The 15 Knight skills (12 own + Bulwark, Grave Circle, Crimson Aegis) move to forks now. **The Sorcerer's own spells keep
today's Mastery / Capstone / Evolution cards until the Sorcerer step**, because their side B does not exist yet and a fork
cannot be dealt with one side. So in this step:

- `OwnedSkill.mastery`, `.capstone`, `.evolved` and `CardKind.Mastery` / `Evolution` **stay in the code**, used only by
  skills that have no fork definition (the Sorcerer's). They are deleted in the Sorcerer step.
- A skill **with** a fork definition never gets a Mastery, big-track, Capstone or Evolution card.
- This keeps every test tool that reads those fields compiling (the list in `build_facts.md` section 9).

If the lead prefers the full deletion now, lane 1 grows by the Sorcerer's files and the lanes below do not change.

### 1.3 Data shape

```csharp
namespace Gravemarch.Core
{
    public enum ForkSide { None = 0, A = 1, B = 2 }

    public sealed class ForkCard          // one side card, taken once
    {
        public string id;                 // globally unique: "<skill>.<a|b>.<word>", e.g. "rimesweep.b.splinter"
        public string name;               // shown in the SKILLS tab only, e.g. "Splinter"
        public string line;               // the card's one sentence
    }

    public sealed class ForkSideDef
    {
        public string name;               // "Winter Edge"
        public string line;               // fork card body: what you get now
        public ForkCard[] cards;          // exactly 3
        public ForkCard last;             // main attacks only, else null. id "<skill>.<a|b>.last"
        public int[] deadTracks;          // SkillTracks indexes that do nothing on this side (see 1.6), else null
    }

    public sealed class ForkDef { public string skill; public ForkSideDef a, b; }
}
```

`OwnedSkill` gains two fields (additive): `public ForkSide fork;` and `public HashSet<string> side = new();` (ids of side
cards taken, the last card included). `CopyForBattle` copies the set.

Card ids used by code are the ones printed in section 3. A lane never invents an id.

### 1.4 The calls lanes 2 to 4 code against

All in one static class, `Core/Scripts/Forks.cs`, **owned by lane 1**.

| Call | Meaning |
|---|---|
| `Forks.Side(OwnedSkill s)` / `Forks.Side(string skillId)` | `None`, `A` or `B`. The string form reads `Battle.Build.Owned(id)`. |
| `Forks.A(s)`, `Forks.B(s)` | Shorthand. **Every `s.mastery` read on a Knight or shared skill becomes `Forks.A(s)`.** |
| `Forks.Has(string cardId)` | True when that side card is taken. `Forks.Has("cleave.a.relentless")` replaces `s.capstone`; `Forks.Has("cleave.b.last")` replaces `s.evolved`. |
| `Forks.FirstCast(OwnedSkill s)` | True exactly once after a side is taken (the next cast). The lane then plays the first-cast flash (2.4 of this doc). |
| `Forks.SideSound(OwnedSkill s, Vector3 at)` | Plays the side's sound layer cue (`"<skill>.a"` or `"<skill>.b"`), and `"fork.first"` on top when it is the first cast. Does nothing when no side is taken. |
| `Forks.Get(string skillId)` | The `ForkDef`, or null (a Sorcerer spell). |
| Events: `Forks.Killed(Enemy)`, `Forks.Rolled(Hero, Vector3 dir)`, `Forks.FlaskDrunk(Hero)`, `Forks.Ticked(Hero, float dt)`, `Forks.BattleStarted()` | Raised from `Abilities.OnKill`, `Abilities.OnRoll`, `Hero.DrinkFlask`, `Abilities.Tick`, `Abilities.Reset`. Lanes subscribe once in a static constructor and clear their own state on `BattleStarted`. |
| `Forks.Guard(string source, float damageTakenMult, float seconds)` | The hero takes less damage for a time. Same `source` refreshes, different sources multiply. |
| `Forks.Untouchable(string source, float seconds)` | Nothing can hurt the hero. |
| `Forks.Haste(string source, float moveMult, float seconds)` | Run speed. |
| `Forks.Fury(string source, float attackSpeedMult, float seconds)` | Attack speed. |
| `Forks.Quicken(string source, float rate, float seconds)` | All skill cooldowns run faster (rate 1.3 = 30% faster). |
| `Forks.Mend(string source, float healMult, float seconds)` | Healing received. |
| `Forks.Expose(Enemy e, string source, float damageMult, float seconds, bool nextHitOnly, string onlySkillId = null)` | That foe takes more damage from the hero. |
| `Forks.CritMark(Enemy e, string source, float seconds, string onlySkillId)` | Hits of that skill on that foe always crit. |
| `Forks.DebugTake(Build b, string skillId, ForkSide side, params string[] cardIds)` and the launch argument `-forks "rimesweep=B+splinter+twinedge;cleave=A"` | For lane tests and the lead's clips: sets sides and cards at battle start. Card words are the last part of the id. |

A "while it lasts" effect calls its modifier every `Ticked` with a short time (0.25 s). No lane edits `Stats.cs`,
`Hero.cs` or `Skills.cs` to get one of these effects.

### 1.5 Step 0: created first, copied into all four project copies

Lane 1 does this **before** the lanes split (one short pass, compile only, no behaviour change). After step 0 every lane
compiles and can test its sides with `-forks`, whatever lane 1 has finished.

1. `Core/Scripts/Forks.cs` with the types of 1.3 and every call of 1.4. In the step-0 version: `Side` / `Has` read the
   two new `OwnedSkill` fields; `DebugTake` and `-forks` work; the five events are raised from their one-line call
   sites; `FirstCast` works; `SideSound` plays the cue if the bank has it, else nothing; the eight modifiers **store
   their values and nothing reads them yet** (lane 1 wires them in its own pass).
2. `OwnedSkill.fork` and `.side` (1.3).
3. **File split, pure moves** (so three lanes never open the same file):

| New file | Holds (moved, unchanged) | Lane |
|---|---|---|
| `Core/Scripts/Techniques.Frost.cs` | `Sweep`, `Shatter`, `Stomp`, `FreezeCount`, `FreezeSeconds`, `ShatterRadius`, `ChillBelowFreeze` stays in the main file | 2 |
| `Core/Scripts/Techniques.HexBlood.cs` | `Thrust`, `Landing`, `Flurry`, `Cut`, `CutBleed`, `Doom`, `SpreadDoom`, a new `OnKillDoom(Enemy)` (the doom half of `OnKill`) | 3 |
| `Core/Scripts/Techniques.BoneCry.cs` | `Kick`, `ScatterAtRest`, `Quake`, a new `QuakeCast(Blow)` (the `gravequake` case of `Resolve`), `Cry`, a new `OnKillCry(Enemy)` | 4 |
| `Core/Scripts/Abilities.Cleave.cs` | `OnSwing`, `KnightCleaveWave`, `SandboxCleaveNext` | 2 |
| `Core/Scripts/Abilities.Harvest.cs` | the Red Harvest half of `OnKill`, as `HarvestKill(Hero, Enemy)` | 2 |
| `Core/Scripts/Abilities.Circle.cs` | the `gravecircle` block of `Tick`, as `TickCircle(Hero, Build)` | 3 |
| `Core/Scripts/Abilities.Wards.cs` | the `bulwark` and `aegis` blocks of `Tick` (`TickBulwark`, `TickAegis`), the ward halves of `OnHit`, `OnOverheal`, `AegisBurst`, `AegisCap` | 4 |
| `Core/Scripts/KnightFxFork.cs` | new: `internal static partial class KnightFxFork` with `Owns(role)` (true when the key contains `".a."` or `".b."`) and `Shape(role, go)` which tries `Shape2`, `Shape3`, `Shape4` | 1 |
| `Core/Scripts/KnightFxFork.Lane2.cs`, `.Lane3.cs`, `.Lane4.cs` | new: `static bool ShapeN(string role, GameObject go) => false;` and that lane's play functions | 2, 3, 4 |
| `Core/Scripts/Editor/KnightFxBuild.Lane2.cs`, `.Lane3.cs`, `.Lane4.cs` | new: `static readonly (string key, string path)[] ForkKitsN = { };` | 2, 3, 4 |
| `Core/Scripts/ForkData.Lane2.cs`, `.Lane3.cs`, `.Lane4.cs` | new: `internal static partial class ForkData { internal static readonly ForkDef[] LaneN = { }; }` | 2, 3, 4 |

   `Techniques` becomes `static partial`; `Abilities` already is. `KnightFxBuild` becomes `partial` and `Kits` becomes
   the 42 base rows followed by `ForkKits2`, `ForkKits3`, `ForkKits4`. `KnightFx.Begin`'s check changes from
   `Length != 42` to `Length < 42`. `FxPool.cs:564` gains one branch: `else if (authored && KnightFxFork.Owns(role)) KnightFxFork.Shape(role, go);`
   before the `KnightFxLimits.Tint` fallback. `Forks.Defs` is built from `ForkData.Lane2`, `Lane3`, `Lane4`.

If step 0's split is skipped for time, the ownership below still holds **by function**, and the lead merges the three
copies of `Techniques.cs` and `Abilities.cs` against the common base with a three-way merge.

### 1.6 Files each lane may edit

| Lane | May edit | Must not edit |
|---|---|---|
| **1** | `Forks.cs`, `KnightFxFork.cs`, `Build.cs`, `BuildData.cs`, `SkillTracks.cs`, `Carry.cs`, `Campaign.cs`, `Stats.cs`, `Skills.cs`, `Hero.cs`, `FxPool.cs`, `KnightFx.cs`, `Core/Contracts/GameContract.cs`, `Techniques.cs` (the main file: `Tracks`, `Rule`, `Rows`, `Aim`, `Resolve`, `OnKill`), `Abilities.cs` (the main file: `Cooldown01`, `ShortenCooldowns`, `Tick`, `LevelLine`, `TestFire`), all of `UI/Scripts/` and `UI/Editor/`, `Audio/Editor/GMForkSound.cs` (new), the test tools (`AutoPilot*.cs`, `Sandbox/*`, `GMPauseAudit.cs`, `GMUIAuditRunner.cs`, `ClipCapture.cs`, `GMStep8SeamShots.cs`, `FX/Runtime/GMStep8LookProof.cs`) | the lane files below |
| **2** | `Techniques.Frost.cs`, `Abilities.Cleave.cs`, `Abilities.Harvest.cs`, `KnightFxFork.Lane2.cs`, `KnightFxBuild.Lane2.cs`, `ForkData.Lane2.cs`, new files named `*Lane2*` | everything else |
| **3** | `Techniques.HexBlood.cs`, `Abilities.Circle.cs`, `KnightFxFork.Lane3.cs`, `KnightFxBuild.Lane3.cs`, `ForkData.Lane3.cs`, new files named `*Lane3*`; in `HeroTechniques.cs` **only** `LeapTarget` and the leap's travel code | everything else |
| **4** | `Techniques.BoneCry.cs`, `Abilities.Wards.cs`, `KnightFxFork.Lane4.cs`, `KnightFxBuild.Lane4.cs`, `ForkData.Lane4.cs`, new files named `*Lane4*` | everything else |

Rules for lanes 2 to 4:

- A new number goes in the lane's own file as a named constant, never into `Techniques.Rule` (lane 1's file).
- A new effect key is `"<skill>.<a|b>.<part>"`, added to the lane's `ForkKitsN`, shaped in the lane's `ShapeN`. Existing
  keys (`"rimesweep.primary"` and so on) may be played again by their own skill; their shaping in `KnightFxLimits` and
  `KnightFxWave2` is not edited.
- A lane needs something from a shared file → it writes one line in its report ("lane 1: please …"); it does not edit.
  The requests I can already see are in 1.9.
- Existing `KnightFx.*` and `KnightFxWave2.*` play functions are called, not changed. A side that needs a different
  placement writes its own play function in `KnightFxFork.LaneN.cs`.

### 1.7 Deal rules (lane 1, in `Build.RollOffers17`)

| Rule | Value |
|---|---|
| Shared upgrade | A card on any open track. Weight 1.6, as today. Iron frame (`rarity 0`, also for the Count track, which is brass today: `Build.cs:298`). |
| Fork pair is offered | The skill has a `ForkDef`, `fork == None`, and `Upgrades >= 4` **[owner]**. `Forks.Gate = 4`. Every skill can reach 4 (the smallest total of track caps is War Cry's 8: `Techniques.cs:151`). |
| Fork pair weight | 4 (the Mastery's weight today) **[owner, 2.1]**. The pair is one entry in the pool. |
| When the pair is drawn | The hand is: card 1 = side A, card 2 = side B, card 3 = one normal card of another skill, or a passive (the next draw from the pool with this skill removed). If nothing else can be offered, card 3 is Field Dressing. At most one fork pair per hand; a second fork-ready skill waits for a later hand. The crowd-skill guarantee (`Build.cs:209-220`) may replace card 3, never the pair. |
| Taking card 3 | Nothing closes. The pair comes back at weight 4 in later hands. It is never forced. |
| Taking a side | `fork = A` or `B`; the side's behaviour and look apply at once; `Forks.FirstCast` is armed; the other side is closed for this march; the side's cards join the pool. |
| Side card | Skill has a side and an untaken side card: one random untaken card, weight 3. Brass frame (`rarity 1`). |
| Last card (Weapon Attack only) | The side's three cards are all taken and `last` is not: weight 6. Gold frame (`rarity 2`). |
| One card per skill per hand | Stays, except the pair. A skill with a side can show a shared upgrade **or** a side card in one hand, not both. |
| Shared upgrades after the fork | Still dealt. A track listed in the side's `deadTracks` is not dealt on that side, and cards already taken on it are converted as section 3 says for that side (nothing a player took is wasted). **(P)** |
| HUD pips | `Relevel`: 1 + shared upgrades, at most 5. A side no longer forces level 2. |
| Passive gate `quickhands` | `s.mastery` for Grave Circle becomes `Forks.A(s)` (`Build.cs:188`). |
| The Sorcerer's own spells | No `ForkDef`: dealt exactly as today (1.2). |

Card kinds: add `Fork` and `Side` **at the end** of `CardKind` (`GameContract.cs:13`; the UI reads kinds by name,
`GMSkillStats.cs:28`). `CardView` gains `string cardId`, `string closes` (`"Closes Winter Edge."`), `bool forkPair`.
`SkillView` gains `int forkSide`, `string sideAName, sideALine, sideBName, sideBLine`, and
`List<SideCardView> sideCards` (`name`, `line`, `bool taken`) for the taken side. The 110-character cut in `View17`
does not apply to Fork and Side cards; the longest fork body is 125 characters and must fit by layout.

### 1.8 What is deleted in this step, and the save

| Deleted | Where |
|---|---|
| For the 15 forked skills: `mastery`, `masteryLine`, `capstone`, `capstoneLine` in their `Def`s; the Mastery, big-track, Capstone and Evolution branches of `RollOffers17`, `View17`, `Apply` never run for them. | `SkillTracks.cs:26-52`, `Techniques.cs:129-152`, `Build.cs:171-179, 301-323, 360-376` |
| Weapon Attack's big track "Shockwave" (it is side B's base) and its Evolution `verdict` (it is side B's last card): the `Extra` track, `evolution = "verdict"`, the `EvolutionDef`. | `SkillTracks.cs:34`, `BuildData.cs:38, 111` |
| Grave Circle's after-Mastery track "-1 s Pulse Cooldown" (it is the side card Quick Pulse). | `SkillTracks.cs:47` |
| `SkillTracks.HasCleave`, `HasShockwave`, `CleaveEvery`, `BulwarkCharges`: rewritten on `Forks`. | `SkillTracks.cs:73-74, 120, 131` |
| Effect tiers by level for forked skills: `FxPool.FxKey(…, s.level, s.evolved)` is no longer called for `gravecircle` (`Skills.cs:371`). | 1.9 |
| **Not this step** (BUILD_DESIGN 8.2 lists them, they touch Sorcerer and legacy files): keystones, the twelve Form runes, `-oldknight`, the Sorcerer's Masteries. | |

**Save:** `Carry.Ability` gains `int fork` and `string[] side`. `Campaign.SaveVersion` 6 → **7**. No migration: the
existing "older file is moved aside" path (`Campaign.cs:152-178`) handles it **[owner, decision 93]**.

### 1.9 Lines lane 1 changes on behalf of the lanes

| Change | Why |
|---|---|
| `Skills.cs:371`: for `gravecircle` the zone key is `zone_hex`, or `zone_hex_t3` when `Forks.B(skill)`. | Today the circle already switches to `zone_hex_t2` / `_t3` by level, so side B's look would not be new. |
| `Hero.Invulnerable` (`Hero.cs:207`) also true while `Forks.Untouchable` holds; `Abilities.OnHit` multiplies by the `Guard` product first; run speed, attack speed, cooldown ticking and `Hero.Heal` read `Haste`, `Fury`, `Quicken`, `Mend`; `Skills.HitOne` reads `Expose` and `CritMark`. | The eight modifiers of 1.4. |
| `Techniques.Aim` and `Hero.LeapTarget` take the leap's far limit from `Techniques.LeapFar(s)` (lane 3 writes that one function in its file). | Long Leap. |
| `Techniques.Rows` and `SkillTracks.Rows`: every `s.mastery` → `Forks.A(s)`; rows for side B where the numbers differ (lane reports give the labels). | Stat rows. |
| `Cooldown01` for `cleave` and `gravecircle`, `ShortenCooldowns` for `gravecircle`. | They read `mastery`. |

---

## 2. The fork hand, card text and the SKILLS tab (lane 1)

### 2.1 Layout (1920 × 1080; today three cards sit 436 px apart, `GMLevelUpScreen.cs:119`)

```
            FORK · RIME SWEEP · take one side                    <- one plate, centred over the pair

   ┌────────────┐ ┌────────────┐            ┌────────────┐
   │  side A    │ │  side B    │    gap     │ normal card │
   └─────┬──────┘ └──────┬─────┘            └────────────┘
          ╲__          __╱
             ╲_[icon]_╱
```

| Piece | Spec |
|---|---|
| Pair | Cards 1 and 2 at today's spacing (436 px centre to centre). |
| Normal card | Card 3 stands apart: its centre is 436 + 150 px from card 2 **(P)**, so the gap between the pair and it is clearly wider than the gap inside the pair. The whole group is centred on screen. |
| Plate | The existing caption plate art, text `FORK · <SKILL NAME> · take one side`. It spans the pair only. It labels the picker (owner rule: every picker is labelled). |
| Icon | The skill's SKILLS-tab icon (`Library.Icon("skill.<id>")`, falling back to `def.icon`, as `GMCard.cs:70-73`), 96 px, in the brass card frame's own corner or medallion art. Centred under the pair, its centre 130 px below the cards' lower edge **(P)**. Not a button. |
| Frames | Fork cards brass, card 3 by its own kind. Existing plates and frames only: no flat fills, no drawn stand-ins. |
| Keys | 1 / 2 / 3, arrows, Enter, as today. The legend line is unchanged. |
| Hand of two (not used in the march) | Pair only, no third card. |

### 2.2 The two lines

- **Shape.** Each line is a cubic curve from the icon's upper edge (left line from its upper-left, right line from its
  upper-right) to the middle of its card's lower edge. Control points make an **S-bend**: the line leaves the icon
  sideways, rises, and enters the card's foot going straight up. The two lines mirror each other. Never a straight
  segment, never an elbow.
- **Texture.** A tiled strip that follows the curve: a UI mesh (one `MaskableGraphic`, quads laid along the curve,
  about 24 px wide **(P)**, the strip's U running along the line, one sprite repeat per quad group so the links keep
  their proportions). No line renderer, no flat colour, no stretched single sprite.
- **Candidate strips** (all exist; I looked at the first two, they tile left to right):

| # | Sprite | Note |
|---|---|---|
| 1 | `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Chain_04.png` (1024 × 256) | A spiked steel chain, six links. Its inner faces are painted dark red: check against the "red is for Lords" rule on the render. |
| 2 | `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_Greeble_Chain_01_Section.png` (1024 × 512) | A heavier dark iron chain, three and a half links, the same red inner faces. Reads better at small size. |
| 3 | `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Chain_05.png` (128 × 512) | A vertical chain, not viewed. |

  I found **no tileable brass filigree or cracked-gold trim** in the two kits: the "Curlicue" pieces are one-off skull
  and thorn ornaments, and `SPR_DarkFantasyMenus_Line_Horizontal_01.png` is a plain white rule. The owner picks from a
  render of 1 to 3 under a dealt fork (BUILD_DESIGN 8.4).
- **Draw-out.** The cards land as today. 0.1 s after the pair has landed, both lines grow from the icon to the cards
  in 0.3 s (ease out), link by link, on unscaled time. The icon is visible from the first frame.
- **Hover / focus.** The focused side's line brightens (about ×1.25) and one glint runs from the icon to the card in
  0.4 s; the other line drops to about 35% alpha. With card 3 focused both lines sit at rest.
- **Taking a side.** The closed card folds away with the existing choice animation; its line **burns away from the
  card down to the icon** in 0.35 s (an alpha edge travelling along the line, a thin warm brass glow at the edge, a few
  sparks from an owned UI spark sprite if one fits). The taken line stays lit until the hand leaves.
- **Taking card 3.** Both lines retract into the icon in 0.2 s.

### 2.3 Card text rules

| Card | Title | Second line | Body | Last line |
|---|---|---|---|---|
| Fork card | The side's name | The skill's name | `ForkSideDef.line`: what you get **now** | `Closes <other side>.` |
| Side card | The skill's name ("Weapon Attack" for `cleave`) | The side's name | `ForkCard.line`, one sentence | none |
| Last card | The skill's name | The side's name | `last.line` | none |

- No rank numbers, no "level", no "1 of 3", no list of the side's cards, no "later you will", never the word "pays".
- No stat rows on Fork and Side cards. Numbers are in the sentence where the owner's text has them ("8 m", "4 s").
- No text may overflow its plate: the two longest bodies are Frost Road's and Bone Spray's fork cards; check both.

### 2.4 The first cast after taking a side

Same for all 30 sides, so the owner learns one signal:

- The side's new effect pieces play at **1.25× size and about 1.6× brightness** for that one cast (the lane scales its
  own pieces when `Forks.FirstCast(s)` is true).
- A short light pulse at the hero in the skill's Domain colour (a real light, 0.25 s, no prefab, nothing left on the
  ground): Frost pale blue-white, Hex brass, Blood dark wine, Bone ivory, no-Domain steel white. `Forks.FirstCastLight(hero, skill)`, lane 1.
- `Forks.SideSound` adds the cue `fork.first` (`Assets/Gravemarch/Audio/Clips/SpellLayers/r36_sigil_orb_accent.wav`) over the side's own layer.

Sound layers: lane 1 writes `Audio/Editor/GMForkSound.cs`, which adds one cue per side from the "Sound layer" rows of
section 3 (the clip as a single layer, about 6 dB under the skill's main cue) and `fork.first`. All clips named in
section 3 are in `Assets/Gravemarch/Audio/Clips/`. Lanes only call `Forks.SideSound`.

### 2.5 SKILLS tab

Today a mastered skill shows "Mastered" and a "Mastery" paragraph (`GMPauseScreen.Pages.cs:160, 196-201`;
`GMSkillTile.cs:46-84`; `GMSkillTip.cs:117-119`). New:

| State | Tile | Detail panel |
|---|---|---|
| No side yet | No tag. | Both sides side by side: name and fork sentence each. Nothing about when the fork comes. |
| Side taken | Brass tag with the side's name. | The taken side lit, with its cards listed by name and sentence, each "Taken" or "Not yet taken". The other side dimmed, tagged "Closed", name and sentence only. |
| Weapon Attack | Same. | The last card is listed after the three, in gold. |

The belt tooltip (`GMSkillTip`) shows the taken side's name and sentence where it shows the Mastery today. Sorcerer
spells keep today's Mastery lines.

---

## 3. The fifteen skills

**Common to every skill below**

- "Power" = `SkillTracks.Power(s, hero)`, the number the skill's Damage row shows. Percentages are of that.
- Side A is today's Mastery: its code exists, behind `s.mastery`. The lane's work on side A is to switch it to
  `Forks.A(s)`, add its three cards, and add the new look piece where one is listed.
- Side B uses the **same clip and the same contact frame** (`Techniques.Clips`, `Techniques.cs:79-91`). Things that fly
  leave on that frame (`hero.AtWeaponContact`).
- ★ marks the one card per side that needs a new code path. The other two change numbers of the thing the side added.
- "Captains and Lords" below means `Techniques.Special(e)` (elite, captain, Warden, boss), which today are Chilled
  instead of frozen and are not staggered by War Cry.
- Colour rules for every pick: no red (blood is dark wine), nothing purple or violet on the Knight, Hex is soot, brass
  and bone, no ground arrows or chevrons, no solid-colour ring, Synty prefabs keep their shipped materials (a Synty
  pick whose shipped colour is wrong is dropped for its fallback, not recoloured).
- Each test line is what the lead checks in a two-second clip at the battle camera, base, side A and side B side by side.

---

### 3.1 Weapon Attack (`cleave`) · lane 2

**Today [code].** The greatsword combo: light, light, finisher (`Weapons.cs:114-128`). With the Mastery, every third
swing is also a Cleave: 360°, radius 3.2 m + 0.6 m, Power (2.6× base), stagger, throw (`Abilities.cs:311-344`,
`SkillTracks.cs:109-116`). Big track Shockwave: one wave 3.2 m ahead, radius 2.2 m, 60%, 0.1 s later
(`Abilities.cs:366-373`). Capstone Relentless: every second swing (`SkillTracks.cs:120`). Evolution Sundering Verdict:
three waves in a row at 2.5, 5.9 and 9.3 m, radius 2.4 m, 80% each (`Abilities.cs:345-357`). The swing counter only
runs after the Mastery (`OnSwing` returns early without it).

**Side A · Marshal's Cleave.** Exists. Switch `HasCleave` to `Forks.A(s)`.

**Side B · Sundering Blow.** The third swing stays a normal finisher, no circle. On its contact frame a shockwave
leaves the blade and **rolls** along the aim: it travels 6 m at 14 m/s **(P)**, hitting a 2.2 m radius area at 2.5 m
and at 5.5 m (today's `KnightCleaveWave`, called twice), 60% of Power each, throw 1.8, no stagger. The swing counter
runs on side B too.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `cleave.a.relentless` | Relentless | "Every second swing cleaves." | `CleaveEvery` 3 → 2. Existing code. |
| `cleave.a.drivenback` ★ | Driven Back | "Foes thrown by the cleave hurt the foes they land on." | When a thrown foe comes to rest (the `ScatterAtRest` pattern, `Techniques.cs:695-712`), foes within 1.5 m take 40% of Power and stagger 0.3 s. **(P)** |
| `cleave.a.ironfooting` | Iron Footing | "For a moment after each cleave you take less damage." | `Forks.Guard("ironfooting", 0.75f, 1.5f)`. **(P)** |
| `cleave.a.last` | Earthshaker | "After each cleave the ground breaks around you and hits everything in the circle again." | 0.25 s after each cleave, a wave centred on the hero: radius 1.5× the cleave's, 60% of Power, stagger, throw 1.8. This is today's mace "quake Shockwave" path (`Abilities.cs:358-365`), freed from the mace check. |
| `cleave.b.longreach` | Long Reach | "The shockwave rolls twice as far." | 12 m: four hit areas, 3 m apart. |
| `cleave.b.breakingwave` | Breaking Wave | "The shockwave staggers every foe it passes." | `stagger: true`, 0.5 s. |
| `cleave.b.quickverdict` | Quick Verdict | "Every second swing sends a shockwave." | Every 2nd swing. |
| `cleave.b.last` ★ | Sundering Verdict | "Each shockwave becomes three, rolling ahead in a fan." | Three waves at -20°, 0°, +20°, each 80% of the single wave **(P)**. Replaces `s.evolved`. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `weapon.slash`, `weapon.hit` (no cleave) | |
| A | Today's `cleave.primary` (steel crescent), `cleave.foe`. `cleave.ground` (`Assets/Gravemarch/FX/Knight/CleaveWave.prefab`) is now **only** Earthshaker's: it is no longer drawn by any shockwave. | `Combat/sword_swing_heavy_02.wav` |
| B | New `cleave.b.wave`: `Assets/Hovl Studio/Sword slash VFX/Prefabs/Slash wave.prefab`, upright, slid along the ground for the wave's flight (`KnightFxMotion.Slide`), steel white with a gold edge. Fallback: `…/Sword Slash 15.prefab`. **Check first:** `Slash wave` is the library key `k_wave`, played by `Hero.SwingFallback` (`Hero.cs:1266`) and the legacy cast (`Skills.cs:69`); if either still runs for the kit Knight, use the fallback. No ground crack. | `SpellLayers/r36_verdict_wave_accent.wav` |

**Test.** A: a full steel circle round the hero on the third swing, foes thrown outward. B: no circle; one upright
slash leaves the blade and runs 6 m through the crowd; with the last card, three in a fan.

---

### 3.2 Red Harvest (`harvest`) · lane 2

**Today [code].** After 12 kills (10 / 8 / 6 with the track) the hero spins: 360°, radius 3.5 m, Power (2.0×), throw
1.0, Bleed 35% of Power, heal 1.2% of max life per foe hit, at most 12% (`Abilities.cs:453-492`). Mastery Blood Tide:
foes within 7 m are moved to 1.6 m from the hero before the spin lands (`Abilities.cs:474-479`).

**Side A · Blood Tide.** Exists.

**Side B · Flying Blades.** On the spin's contact, six blades leave the spiral, evenly spaced (60° apart, a random
start angle), and fly outward 8 m at 16 m/s **(P)**. Each passes through every foe on its path: 40% of Power and the
spin's Bleed for 3 s. The spin itself still lands. Blades are simple moving hit areas (radius 0.8 m, one hit per foe
per blade), not `Missile`s.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `harvest.a.secondturn` ★ | Second Turn | "The spin turns twice." | A second spin 0.35 s after the first, 60% of Power, same radius and Bleed; it heals too. **(P)** |
| `harvest.a.redwake` | Red Wake | "Dragged foes Bleed before the spin lands." | Each dragged foe: Bleed 20% of Power for 3 s at the drag. |
| `harvest.a.glut` | Glut | "Each foe killed by the spin brings the next Harvest sooner." | Each kill by the spin counts as two kills toward the next. |
| `harvest.b.homecoming` ★ | Homecoming | "The blades fly back to you and cut again." | At 8 m each blade turns and flies to the hero's current position; it can hit each foe once more. |
| `harvest.b.bladefeast` | Blade Feast | "Each foe a blade cuts heals you." | 0.4% of max life per cut, at most 6% per cast. **(P)** |
| `harvest.b.widecast` | Wide Cast | "Twice as many blades." | 12 blades, 30° apart. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `harvest.primary` (dark wine double spiral), `harvest.foe` | |
| A | Base, plus new `harvest.a.drag`: `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Magic Spiral.prefab`, flat on the ground, dark wine, running inward 0.2 s before the spin; use only its streak layers, drop any layer that closes a circle. Fallback: `Assets/Synty/PolygonParticleFX/Prefabs/FX_Swirl_Fast_01.prefab`. | `Variants/whoosh_slow_deep_04.wav` |
| B | New `harvest.b.blade`: `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 12.prefab`, one short slash per blade, dark wine with a pale edge, moving with the blade. Fallback: `…/Sword Slash 16.prefab`. The spiral plays at 0.7× life. | `Combat/sword_swing_03.wav` |

**Test.** A: wine streaks run inward and the crowd visibly slides to the hero before the spin. B: six separate
slashes leave the spin and fly out to 8 m; with Homecoming they come back.

---

### 3.3 Rime Sweep (`rimesweep`) · lane 2

**Today [code].** A 200° sweep, reach 3.4 m (+0.3 m per track card), Power (1.9×), throw 0.8, Chill 2
(`Techniques.cs:129-130, 514-531`). Mastery Rime Wake: a 2 m wide strip at the sweep's reach for 3 s; every 0.5 s it
hits for 30% of Power and Chill 1.

**Side A · Rime Wake.** Exists.

**Side B · Winter Edge.** The sweep lands as today. On the contact frame the crescent leaves the blade and flies
along the aim: 8 m at 12 m/s, 3 m wide **(P)**, passing through every foe: 70% of Power and Chill 2, once per foe.
No strip is left.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `rimesweep.a.lastingfrost` | Lasting Frost | "The frost stays twice as long." | 3 s → 6 s. |
| `rimesweep.a.blackice` ★ | Black Ice | "Foes that stand on the frost for two seconds freeze." | A foe with 2 s total on one strip freezes for 1.5 s; captains and Lords get Chill 2 instead (`ChillBelowFreeze`). |
| `rimesweep.a.homeground` | Home Ground | "While you stand on your frost, the sweep is ready twice as fast." | While the hero is on a live strip, this skill's cooldown runs at double speed. |
| `rimesweep.b.splinter` ★ | Splinter | "At the end of its flight the crescent breaks into three shards." | At 8 m: three small crescents at -25°, 0°, +25°, 4 m more, 35% of Power, Chill 1. **(P)** |
| `rimesweep.b.twinedge` | Twin Edge | "A second crescent flies behind you." | The same crescent along the opposite direction. |
| `rimesweep.b.keenfrost` | Keen Frost | "A frozen foe hit by the crescent takes double." | ×2 on frozen foes; they stay frozen. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `rimesweep.primary` (spiked crescent on the blade), `rimesweep.foe` | |
| A | Base + today's `rimesweep.ground` (`FX/Knight/RimeWake`) | `SpellLayers/r36_hoarfrost_tail.wav` |
| B | `rimesweep.primary` played a second time as the flying crescent (its own piece, slid 8 m; the shards are the same piece at 0.4×). New `rimesweep.b.trail`: `Assets/Synty/PolygonParticleFX/Prefabs/FX_Smoke_Trail_Small_01.prefab`, small white puffs behind the crescent. Fallback: `…/FX_Smoke_Trail_Large_01.prefab` at half size. No ground strip. | `SpellLayers/r36_lance_body.wav` |

**Test.** A: a white strip stays on the ground after the sweep. B: nothing stays; a crescent of ice flies 8 m out of
the swing, leaving puffs.

---

### 3.4 Shatterblow (`shatterblow`) · lane 2

**Today [code].** An overhead blow: 70° cone, reach 2.8 m, up to 3 foes, frozen foes first; Power (3.0×), stagger. A
frozen foe takes double, is unfrozen, and bursts: 3 m (+0.4 m per track card), 50% of Power, Chill 1
(`Techniques.cs:131-132, 532-569`). Mastery Cold Snap: if no frozen foe was hit, the first foe struck freezes 1.5 s
(captains and Lords: Chill 2).

**Side A · Cold Snap.** Exists.

**Side B · Avalanche.** Every foe shattered by the blow throws 4 ice shards along the ground, fanned ±40° away from
the hero, 5 m **(P)**. A shard stops at the first foe: 35% of Power. A **frozen** foe hit by a shard shatters too
(double, the same burst, and its own 4 shards). Limits that protect the frame rate, not a play rule: 12 shatters per
cast.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `shatterblow.a.hardfrost` | Hard Frost | "Foes frozen by the blow stay frozen twice as long." | 1.5 s → 3 s. |
| `shatterblow.a.twoatastroke` | Two at a Stroke | "The blow also freezes the second foe it strikes." | Same rule, second foe. |
| `shatterblow.a.markedforbreaking` ★ | Marked for Breaking | "A foe frozen by the blow takes double from your next Shatterblow." | `Forks.Expose(e, "marked", 2f, 8f, true, "shatterblow")`, on top of the frozen double. **(P)** |
| `shatterblow.b.rollingice` | Rolling Ice | "The shards Chill every foe they hit." | Chill 2. |
| `shatterblow.b.breaker` | Breaker | "Each shatter brings the next Shatterblow sooner." | -0.5 s per shatter, at most -3.5 s per cast. **(P)** |
| `shatterblow.b.giantsbane` ★ | Giant's Bane | "A Chilled captain or Lord is struck as if frozen." | A captain or Lord with any Chill takes the frozen double and bursts; its Chill is cleared. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `shatterblow.blade`, `shatterblow.primary` (row of ice shards at the plant), `shatterblow.foe`, `shatterblow.frozen` | |
| A | Base, plus new `shatterblow.a.snap`: one hard white snap on the foe that freezes. BUILD_DESIGN names `…/Demo/Prefabs/Ice Impact.prefab`; it is still in the Sorcerer catalogue as `lance.fracture` (`SorcererSandboxBuild.cs:20`), so the duplicate-GUID check fails until that row is removed. Use it only if the lead removes that row; otherwise `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_03.prefab` as a short white burst. | `SpellLayers/r36_rimestomp.freeze_impact_a.wav` |
| B | More instances of `shatterblow.primary`, one low spray per shattered foe, aimed away from the hero, 0.06 s apart down the chain, so a chain reads as a line of bursts running through the crowd. No new prefab. | `SpellLayers/r36_shatterblow.shatter_tail.wav` |

**Test.** A: with no frozen foe, the struck foe turns to ice with a white snap. B: freeze a group (Rime Stomp), strike
one: bursts run outward from foe to foe.

---

### 3.5 Rime Stomp (`rimestomp`) · lane 2

**Today [code].** A stamp: every foe within 3 m (+0.3 m per track card) takes Power (1.2×) and staggers 0.3 s; the
nearest 3 survivors freeze 1.5 s; captains and Lords among them get Chill 3; the rest Chill 2
(`Techniques.cs:144-145, 747-780`). Mastery Deep Freeze: 5 foes, 2.2 s.

**Side A · Deep Freeze.** Exists.

**Side B · Frost Road.** Instead of all round: one line along the aim, 8 m long, 1.6 m wide **(P)**. Every foe on it
takes Power and staggers. The first foe on the line that is not a captain or Lord freezes for 3 s; the others on the
line get Chill 2 (captains and Lords Chill 3). The Radius track is dead on this side: each Radius card taken or still
to take adds 0.8 m to the line instead (`deadTracks` is not needed, the track is re-read).

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `rimestomp.a.icetomb` | Ice Tomb | "Foes frozen by the stomp take double from your next hit." | `Forks.Expose(e, "icetomb", 2f, freezeSeconds, true)`. |
| `rimestomp.a.widecold` | Wide Cold | "The stomp Chills twice as far." | Foes between the stomp's radius and twice that get Chill 2, no damage. |
| `rimestomp.a.again` ★ | Again | "If three or more foes freeze, the stomp is ready again at once." | `s.cd = 0` when 3 or more froze. |
| `rimestomp.b.threeroads` | Three Roads | "Three lines fan out." | Lines at -30°, 0°, +30°; each freezes its own first foe. |
| `rimestomp.b.holdfast` ★ | Hold Fast | "Captains and Lords caught on the line are frozen for a moment." | They freeze 0.8 s. **(P)** |
| `rimestomp.b.coldtrail` | Cold Trail | "The line stays for 3 s and Chills foes that cross it." | Chill 1 every 0.5 s to foes on the line. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `rimestomp.boot`, `.spray`, `.tongue` (low white tongues all round), `.foe` | |
| A | Base all round, plus a new piece so the deeper freeze is seen: `rimestomp.a.pillar`, a short pale column of cold rising over each foe that freezes: `…/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Air Column.prefab`, white, 1.2 m, 0.5 s. Fallback: `Assets/Synty/PolygonParticleFX/Prefabs/FX_Steam_02.prefab`. **(P: BUILD_DESIGN gives side A no new piece; without one, A looks like the base.)** | `SpellLayers/r36_rimestomp.freeze_body.wav` |
| B | `rimestomp.tongue` laid one after another in a straight row along the line (0.04 s apart), `rimestomp.spray` at the far end only. New `rimestomp.b.trail` for Cold Trail only: `Assets/Gravemarch/FX/Knight/StompIce.prefab` (the stomp's own unused piece), tiled along the line for 3 s. | `SpellLayers/r36_sigil_frost_tail.wav` |

**Test.** A: frost goes out all round and pale columns stand over five frozen foes. B: nothing goes sideways; frost
runs 8 m ahead in a line and the first foe on it is a block of ice.

---

### 3.6 Marking Thrust (`markingthrust`) · lane 3

**Today [code].** A thrust along the densest direction: line 4.5 m (+0.6 m per track card) by 1 m; Power (1.4×), throw
0.6, Curse 6 s to every foe on it (`Techniques.cs:133-134, 570-594`). Mastery Deep Mark: the first foe takes 1.5× and
its Curse lasts 12 s.

**Side A · Deep Mark.** Exists.

**Side B · Black Lane.** The thrust lands as today, then leaves a lane on its line (the thrust's reach by 1.2 m) for
4 s. Every 0.25 s, foes standing in it are Cursed for 6 s.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `markingthrust.a.pinned` | Pinned | "The first foe in the line is staggered for longer." | Stagger 1.2 s on the first foe (`stop:`). |
| `markingthrust.a.surekill` | Sure Kill | "If the first foe dies while Cursed, the thrust is ready again at once." | `s.cd = 0`, checked on `Forks.Killed`. |
| `markingthrust.a.openguard` ★ | Open Guard | "Your Weapon Attack always crits the foe you marked." | `Forks.CritMark(first, "openguard", 12f, "cleave")`: swings and the cleave. |
| `markingthrust.b.longlane` | Long Lane | "The thrust and its lane reach half again as far." | Reach ×1.5. |
| `markingthrust.b.chokingsoot` | Choking Soot | "Foes in the lane are slowed." | `ApplySlow(0.35f, 0.5f)` each tick. **(P)** |
| `markingthrust.b.smoulder` ★ | Smoulder | "The lane hurts foes standing in it." | 25% of Power per second, in two ticks. **(P)** |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `markingthrust.primary` (thin needle), `.tip`, `.foe` | |
| A | Base, plus new `markingthrust.a.star`: `Assets/Hovl Studio/Sword slash VFX/Prefabs/Prick 3.prefab`, a small hard brass-and-bone star on the first foe only, at its marker point. Fallback: `…/Prick 4.prefab`. | `Skills/r36_witchmark_hit_accent.wav` |
| B | New `markingthrust.b.soot`: knee-high black smoke along the lane, several small instances with gaps, never one stretched sprite. BUILD_DESIGN names Rivals `FX_Smoke_Small_Dark_01`; it is the Sorcerer's `glyph.earth` (`SorcererSandboxBuild.cs:50`), so it is not free. Candidate: `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Smoke_Small_01.prefab` (used only as arena dressing). Fallback: `Assets/Synty/PolygonParticleFX/Prefabs/FX_Grenade_Smoke_01.prefab`. Drop either if its shipped colour is grey, not black. | `Variants/gas_small_flame_ignite_01.wav` |

**Test.** A: one brass star on the first foe of the line. B: a strip of low black smoke stays where the thrust went;
foes that walk in gain the Curse mark.

---

### 3.7 Headsman's Leap (`headsmansleap`) · lane 3

**Today [code].** The hero leaps to the thickest group between 3.5 m and 9 m ahead (`rule.trigger`, within 60° of his
heading: `HeroTechniques.cs:623-645`). Landing: radius 3.2 m (+0.35 m per track card), Power (1.6×), stagger 0.4 s,
throw 1.2, Curse 6 s; cooldown 10 s (`Techniques.cs:135-136, 595-610`). Mastery Final Stroke: Cursed foes take 1.5×.

**Side A · Final Stroke.** Exists.

**Side B · Long Leap.** Far limit 9 m → 18 m (`Techniques.LeapFar`, 1.9). Cooldown ×0.6 (10 s → 6 s) **(P)**.
Landing as today. The flight uses the same clip; the hero covers more ground in the same time (see risks).

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `headsmansleap.a.chosenhead` ★ | Chosen Head | "You leap at the strongest Cursed foe in reach instead of the thickest group." | Target: the Cursed foe with the most life in the band, captains and Lords first; with none, the thickest group as today. |
| `headsmansleap.a.cleancut` | Clean Cut | "If the landing kills, the leap is ready again in half the time." | Cooldown ×0.5 for that cycle. |
| `headsmansleap.a.dread` | Dread | "When the landing kills, the foes around it are staggered." | Foes within 4 m of the landing stagger 0.8 s (not captains or Lords). |
| `headsmansleap.b.untouchable` | Untouchable | "From take-off until a moment after landing, nothing can hurt you." | `Forks.Untouchable("leap", flight + 0.5f)`. |
| `headsmansleap.b.leapagain` ★ | Leap Again | "If the landing hits five or more foes, you can leap again at once." | `s.cd = 0`. |
| `headsmansleap.b.crater` | Crater | "The landing throws every foe it hits outward." | Throw 1.2 → 3.0, away from the landing point. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `headsmansleap.primary` (wide burst of dark spikes), `.foe` | |
| A | `headsmansleap.primary` pulled tight: 0.6× wide, 1.6× tall, at the struck foe. New `headsmansleap.a.cut`: one tall falling stroke over the landing, soot with a brass edge: `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 9.prefab`, upright. Fallback: `…/Sword Slash 6.prefab`. **(P: the new piece; BUILD_DESIGN only reshapes the spikes.)** | `Combat/sword_hit_heavy_03.wav` |
| B | New `headsmansleap.b.streak`: `Assets/Gravemarch/FX/Step8/FX_Step8_t_leap_dash_primary.prefab` (own, unused: `KnightEffects.LeapTrail` is empty), a thin dark streak along the flight. New `headsmansleap.b.dust`: `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Large_01.prefab`, three uneven fans thrown out at the landing. Spikes at 0.6×. | `Combat/cinematic_deep_low_whoosh_impact_05.wav` |

**Test.** A: a short leap, one tall stroke and a tight knot of spikes on the target. B: a leap across half the
screen with a dark streak behind it and dust thrown out where he lands.

---

### 3.8 Dooming Blow (`doomingblow`) · lane 3

**Today [code].** One blow to the strongest foe within 2.4 m (captains and Lords first): Power (2.2×), always a crit,
Curse 8 s (+2 s per track card), stagger 0.6 s (not Lords); cooldown 6 s (`Techniques.cs:146-147, 784-806`). Mastery
Spreading Doom: if the foe dies while that Curse lasts, foes within 3 m are Cursed 6 s (`SpreadDoom`, `OnKill`).

**Side A · Spreading Doom.** Exists.

**Side B · Death Sentence.** The struck foe is "doomed" while the blow's Curse lasts. Each second it has lived since
the blow, it takes 8% more damage from the hero, up to +80% **(P)** (`Forks.Expose`, refreshed each second). One doomed
foe at a time: a new blow moves the sentence.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `doomingblow.a.widedoom` | Wide Doom | "The Curse passes twice as far." | 3 m → 6 m. |
| `doomingblow.a.doomsweight` | Doom's Weight | "Foes that catch the Curse are staggered." | Stagger 0.5 s (not captains or Lords). |
| `doomingblow.a.unending` ★ | Unending | "A Curse passed on this way can pass on again." | Foes that catch the Curse are added to `doomed`; each foe can catch it once per blow. |
| `doomingblow.b.noreprieve` | No Reprieve | "The Curse on a doomed foe does not end until it dies." | The Curse is refreshed every second while it is the doomed foe. |
| `doomingblow.b.next` | Next | "When the doomed foe dies, the blow is ready again at once." | `s.cd = 0`. |
| `doomingblow.b.headsmansdue` ★ | Headsman's Due | "When the doomed foe dies, you are healed." | 6% of max life. **(P)** |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `doomingblow.blade`, `.star`, `.feet`, `.strand` (thread of smoke over the foe) | |
| A | Base + today's `doomingblow.spread` (black puff where the Curse spreads). With Unending the puff repeats down the chain. | `SpellLayers/r36_sigil_hex_tail.wav` |
| B | `doomingblow.strand` grows with the sentence: one more instance every 2 s, stacked upward (up to 5), so the doomed foe carries a black column. New `doomingblow.b.end`: `Assets/Synty/PolygonParticleFX/Prefabs/FX_Explosion_Large_Dark_01.prefab` at 0.4× when it dies. Drop it if it shows fire or red; then the column simply falls. | `UI/bell_med_ringing_01.wav` (one low toll on the blow) |

**Test.** A: kill the struck foe: black puffs jump to its neighbours. B: strike a captain and wait: the smoke over him
grows into a column, and hits on him show bigger numbers each second.

---

### 3.9 Rending Flurry (`rendingflurry`) · lane 3

**Today [code].** Three cuts (+1 per track card) on the clip's two contacts, then every 0.12 s: 90° cone, reach
2.6 m, up to 3 foes per cut, Power (0.8×) each; each cut's damage leaves a Bleed of 40% of it over 3 s
(`Techniques.cs:137-138, 614-675`). Mastery Deep Cuts: the same Bleed rate for 6 s.

**Side A · Deep Cuts.** Exists.

**Side B · Reaping Flurry.** Cut number i is aimed at the cast aim turned by i × (360° ÷ cuts): with three cuts 0°,
120°, 240°. Each cut's cone is 120° and it hits up to 5 foes **(P)**. The clip is unchanged (see risks).

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `rendingflurry.a.openartery` ★ | Open Artery | "A foe already Bleeding takes all the Bleed it has left at once when the flurry hits it." | On hit: damage = `bleedDps` × seconds left, then the new Bleed is applied. |
| `rendingflurry.a.hamstring` | Hamstring | "Bleeding foes are slowed." | Foes the flurry makes Bleed: `ApplySlow(0.3f, bleedSeconds)`. |
| `rendingflurry.a.bloodtrail` | Blood Trail | "When a Bleeding foe dies, its Bleed passes to the nearest foe." | The flurry's remaining Bleed moves to the nearest foe within 4 m. |
| `rendingflurry.b.lastcut` | Last Cut | "The last cut throws foes back." | Throw 2.4 on the last cut. |
| `rendingflurry.b.killcount` ★ | Kill Count | "Each kill during the flurry adds one more cut." | +1 cut per kill, at most +3 per cast, 0.12 s apart. |
| `rendingflurry.b.quickened` | Quickened | "After the flurry your Weapon Attack is faster for a few seconds." | `Forks.Fury("quickened", 1.2f, 4f)`. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `rendingflurry.primary` (two thin dark-wine cuts crossing in an X in front), `.foe` | |
| A | Base, plus new `rendingflurry.a.spatter`: `Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_axe_blood.prefab` (own; its only users are the cut axe and a dead helper, `Techniques.cs:945`), a short dark spatter on each foe cut. Wine, never red (`FxPool` already inks this key wine, `FxPool.cs:440`). No fallback found; if rejected, side A keeps the X and shows its change through longer Bleed marks. | `Combat/sword_hit_flesh_02.wav` |
| B | `rendingflurry.primary`, one stroke per cut, each placed on its own side of the hero, so they never cross: three separate strokes round him. | `Combat/sword_swing_01.wav` |

**Test.** A: the X in front, dark spatter on each foe. B: no X; one cut in front, one behind left, one behind right,
foes hit on every side.

---

### 3.10 Grave Circle (`gravecircle`) · lane 3

**Today [code].** A circle of radius 3 m (+0.36 m per track card) that follows the hero; it ticks twice a second for
Power (0.5×) each and Curses (`Abilities.cs:181-203`, `Skills.cs:360-500`). Mastery Grave Pulse: every 5 s a burst of
radius + 1.5 m, 2× Power, stagger, throw 1.5, Curse 6 s. The circle's art already changes with level (`zone_hex`,
`_t2`, `_t3`: `Skills.cs:371`); lane 1 stops that (1.9).

**Side A · Grave Pulse.** Exists.

**Side B · Planted Circle.** The circle no longer follows. It is planted where the hero stands when the side is
taken, and at each battle's start. Its ticks deal double. A roll calls it: when the roll ends, the circle moves to the
hero (`Forks.Rolled`).

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `gravecircle.a.quickpulse` | Quick Pulse | "The circle bursts more often." | Every 5 s → every 3 s (today's two track cards in one). |
| `gravecircle.a.throwingpulse` | Throwing Pulse | "The burst throws foes back." | Throw 1.5 → 3.5. |
| `gravecircle.a.longmark` | Long Mark | "Foes hit by the burst stay Cursed twice as long." | 6 s → 12 s. |
| `gravecircle.b.hallowed` | Hallowed Ground | "Inside your circle you take less damage." | `Forks.Guard("hallowed", 0.8f, 0.25f)` each tick while inside. **(P)** |
| `gravecircle.b.twocircles` ★ | Two Circles | "When you call the circle, the old one stays for a few seconds." | The old circle lives 4 s more at full strength. |
| `gravecircle.b.hungryground` | Hungry Ground | "Each foe that dies inside the circle heals you a little." | 0.5% of max life per foe. **(P)** |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `zone_hex` (textured rune circle), `zone_hex_tick`, `zone_hex_end` | |
| A | Base, and the pulse is `burst_hex` as today (`Abilities.cs:200`). Note: `burst_hex` is also the Black Verdict Sigil's burst (`Hero.cs:716`). It is today's approved look, so it stays; say so on the effects sheet. | `SpellLayers/r36_gravecircle_renew_accent.wav` |
| B | `zone_hex_t3` (`Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_hex_t3.prefab`), the taller rim, so a circle left behind still reads from the battle camera. Still a textured rune circle, never a flat disc. On a call: `zone_hex_end` at the old place, the new one rises. | `Variants/rock_door_slide_block_move_drag_02.wav` (on a call) |

**Test.** A: the circle walks with the hero and bursts outward every 5 s. B: the hero walks away and the taller
circle stays behind; he rolls, and it is under him.

---

### 3.11 War Cry (`warcry`) · lane 4

**Today [code].** When a foe is within 6 m: foes within 4 m stagger 0.3 s (not captains or Lords); for 5 s (+1 s per
track card) the hero attacks 25% faster (+5% per track card) and steals 2% more life; cooldown 14 s; Power is 0
(`Techniques.cs:148-152, 818-833`). Mastery Bloodlust: each kill while it lasts adds 0.3 s, up to +4 s
(`Techniques.cs:349-355`).

**Side A · Bloodlust.** Exists.

**Side B · Commanding Roar.** Foes within 4 m are thrown outward (throw 2.6) and staggered 0.6 s (not captains or
Lords). Cooldown 14 s → 9 s **(P)**. No attack-speed or life-steal buff. The "+1 s Duration" and "+5% Attack Speed"
tracks are dead on this side (`deadTracks`); cards already taken on them convert: each Duration card adds 0.15 s of
stagger, each Attack Speed card adds 0.5 m of reach **(P)**.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `warcry.a.secondwind` ★ | Second Wind | "When the cry ends you roar once more, and foes stagger again." | At the end: the stagger again, same reach, no new buff. |
| `warcry.a.charge` | Charge | "You run faster while the cry lasts." | `Forks.Haste("charge", 1.2f, 0.25f)` each tick. |
| `warcry.a.bloodup` | Blood Up | "While the cry lasts, your skills are ready sooner." | `Forks.Quicken("bloodup", 1.3f, 0.25f)` each tick. |
| `warcry.b.laststand` ★ | Last Stand | "When you fall below a third of your life, the cry sounds by itself." | Each time life crosses below one third, the cry fires at once, cooldown or not. |
| `warcry.b.brokenranks` | Broken Ranks | "Thrown foes Bleed." | Bleed of 30% of the hero's base hit per second for 3 s. **(P)** |
| `warcry.b.shaken` | Shaken | "Staggered foes take more from your next hit." | `Forks.Expose(e, "shaken", 1.3f, 3f, true)`. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `warcry.mouth` (breath blast), `.air`, `.foe` | |
| A | Base at the cry. Each kill that lengthens the cry replays `warcry.mouth` at half size at the hero's mouth, so the Marshal is seen to keep roaring while it lasts. Nothing on the hero between breaths (owner, 4 Dec: no embers, no aura). **(P; BUILD_DESIGN gives side A no change. This is the thinnest side A of the fifteen: see risks.)** | `SpellLayers/r36_warcry_tail.wav` |
| B | `warcry.mouth` at 1.4×. New `warcry.b.streaks`: `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Wind_Streaks_01.prefab`, low streaks racing outward along the ground in six uneven directions. New `warcry.b.dust`: `Assets/Synty/PolygonParticleFX/Prefabs/FX_Dust_Blowing_Soft_01.prefab` under the thrown foes (BUILD_DESIGN's `FX_Dust_Big_01` is an enemy's bell dust, `GMVariantsLaneB.cs:43`). No ring. | `Combat/cinematic_deep_low_whoosh_impact_03.wav` |

**Test.** A: foes flinch, and each kill brings another short breath from the hero. B: foes are thrown outward on
streaks of wind and dust; the hero does not speed up.

---

### 3.12 Bonebreaker (`bonebreaker`) · lane 4

**Today [code].** A kick: 60° cone, reach 2.4 m, **up to 3 foes** (captains first), Power (1.7×), stagger, throw 2.6
(+0.6 per track card), Brittle 5 s; cooldown 6 s (`Techniques.cs:139-140, 677-694`). Mastery Scatter: where a thrown
foe comes to rest, foes within 1.5 m turn Brittle (`ScatterAtRest`).

**Side A · Scatter.** Exists.

**Side B · Bone Spray.** The kicked foes take the damage, the stagger and Brittle, but are not thrown. Behind the
first foe struck, 7 bone shards burst out in a 70° fan and fly 5 m **(P)**. A shard stops at the first foe: 35% of
Power and Brittle 5 s. The Knockback track is dead on this side: each of its cards adds 1 m to the shards' flight.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `bonebreaker.a.bowling` ★ | Bowling | "The thrown foe hurts and staggers every foe it hits on the way." | While it flies, foes within 0.9 m of it take 50% of Power and stagger 0.4 s, once each. **(P)** |
| `bonebreaker.a.cleanbreak` | Clean Break | "If the kick kills, the next kick is ready at once." | `s.cd = 0`. |
| `bonebreaker.a.threeatonce` | Three at Once | "The kick throws up to three foes." | **The kick already hits and throws up to 3 foes today** (`limit = 3`). See risks: proposed effect is up to 6 foes in a 100° cone; the text needs the owner's word. |
| `bonebreaker.b.longspray` | Long Spray | "The shards fly twice as far and pass through foes." | 10 m, no stop. |
| `bonebreaker.b.brittleburst` ★ | Brittle Burst | "A foe already Brittle sends out twice as many shards." | 14 shards when the first foe struck was Brittle before the kick. |
| `bonebreaker.b.quickfoot` | Quick Foot | "Each foe the shards hit brings the next kick sooner." | -0.3 s each, at most -3 s per cast. **(P)** |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `bonebreaker.primary` (low wall of bone dust), `.boot`, `.foe` | |
| A | Base, plus new `bonebreaker.a.land`: `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Large_Soft_01.prefab`, a soft puff where the thrown foe lands. | `Combat/rock_smashable_falling_debris_02.wav` |
| B | Dust wall at 0.6×. New `bonebreaker.b.needles`: a fan of thin ivory streaks past the kicked foe. BUILD_DESIGN names `FX_Sigil_missile_bone`; it is not free (the Regent's marrow shards use it, `FX/Runtime/GMFxRegentHex.cs:58`, and the Sorcerer catalogue, `SorcererSandboxBuild.cs:84`). Candidate: `Assets/Synty/PolygonParticleFX/Prefabs/FX_Gunshot_Shotgun_01.prefab` (a fan by shape; keep only its tracer layers; drop it if the shipped colour is not pale). Fallback: `Assets/Hovl Studio/Sword slash VFX/Prefabs/Prick 4.prefab`, one per shard, ivory (only if Prick 4 was not used for Deep Mark). | `Combat/bone_break_neck_snap_crack_03.wav` |

**Test.** A: the foe flies back and dust rises where it lands. B: the foe stays put; a fan of pale needles shoots out
behind it into the crowd.

---

### 3.13 Grave Quake (`gravequake`) · lane 4

**Today [code].** The hero strikes the ground: every foe within 3.5 m (+0.35 m per track card) takes Power (1.5×),
staggers 0.5 s and turns Brittle 5 s; five bone spikes rise at 1.8 to 3.2 m and sink; cooldown 7 s
(`Techniques.cs:141-142, 714-743`; `KnightFx.cs:179-201`). Mastery Aftershock: 0.4 s later a second quake, radius
×1.5, 60% of Power.

**Side A · Aftershock.** Exists.

**Side B · Bone Garden.** The five spikes do not sink: they stand for 4 s. A foe within 0.7 m of a spike takes 30% of
Power and turns Brittle 5 s, at most once every 0.5 s per foe **(P)**. Spikes do not block movement (no pathing change).

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `gravequake.a.thirdshock` | Third Shock | "A third, wider quake follows." | 0.8 s after the first: radius ×2, 40% of Power. **(P)** |
| `gravequake.a.gathering` ★ | Gathering | "The last quake drags foes toward you." | Foes in the last quake's radius are moved to 2 m from the hero (the Blood Tide move, `Abilities.cs:478`), not Lords. |
| `gravequake.a.longstagger` | Long Stagger | "Foes stay staggered twice as long." | 0.5 s → 1.0 s. |
| `gravequake.b.deeproots` | Deep Roots | "The spikes stand twice as long." | 8 s. |
| `gravequake.b.impaled` ★ | Impaled | "A foe thrown into the spikes takes heavy damage." | A foe that is being thrown (in `Flinch` with a throw) and touches a spike takes 150% of Power, once per spike. **(P)** |
| `gravequake.b.collapse` | Collapse | "When the spikes fall they burst and stagger foes near them." | Each spike: 1.5 m, 50% of Power, stagger 0.5 s. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `gravequake.ground` (branching crack), `.primary`, `.spikes`, `.foe` | |
| A | Base; the second (and third) crack is `gravequake.ground` again, further out, turned 36°. | `SpellLayers/r36_gravequake.after_tail.wav` |
| B | `gravequake.spikes` held standing for the garden's life (the lane holds the instance, it does not re-emit). New `gravequake.b.fall`: `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Rockslide_01.prefab` at 0.3×, a small tumble of stone as each spike falls. | `Combat/rock_smashable_falling_debris_04.wav` (when the spikes fall) |

**Test.** A: one crack, then a second, wider one. B: one crack, and five bone spikes stay standing like a low fence
for 4 s, then tumble.

---

### 3.14 Bulwark (`bulwark`) · lane 4 · shared with the Sorcerer

**Today [code].** A ward with one charge, back after 8 s (-12% per track card). The next blow is soaked whole; the
ward breaks in a burst: radius 3.5 m (+0.35 m per track card), 1.2× Power (Power is 1.4×), stagger, throw 2
(`Abilities.cs:239-249, 390-407`). Mastery Second Ward: two charges; the art is `ward_iron`, or `ward_iron_t2` with two.

**Side A · Second Ward.** Exists.

**Side B · Breaking Ward.** A roll with a charge spends it: the burst goes off where the roll starts
(`Forks.Rolled`). On this side every burst, from a roll or from a blow, is twice as wide (7 m) and throws 3.5 **(P)**.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `bulwark.a.fedbythefallen` | Fed by the Fallen | "Each kill brings the ward back sooner." | -0.25 s per kill. **(P)** |
| `bulwark.a.lightstep` | Light Step | "While the ward holds, you run faster." | `Forks.Haste("lightstep", 1.12f, 0.25f)` each tick with a charge. |
| `bulwark.a.thirdward` ★ | Third Ward | "The ward holds three charges." | 3 charges. |
| `bulwark.b.stunningbreak` | Stunning Break | "The burst staggers every foe it hits." | Stagger held for 1.0 s (today's burst flinches only). |
| `bulwark.b.openmoment` | Open Moment | "For a moment after the burst nothing can hurt you." | `Forks.Untouchable("openmoment", 0.6f)`. |
| `bulwark.b.quickmend` ★ | Quick Mend | "If the burst kills three or more foes, the ward returns at once." | Charge +1, timer cleared. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `ward_iron`, `ward_iron_end`, `burst_iron` | |
| A | `ward_iron_t2` for two charges (exists, `Assets/Gravemarch/FX/Sigil/FX_Sigil_ward_iron_t2.prefab`). **No three-plate piece exists.** Third Ward **(P)**: `ward_iron_t2` plus one `ward_iron` turned 60°. | `SpellLayers/r36_bulwark_tail.wav` |
| B | `burst_iron` wider and flatter (height 0.6×), plus `mace_shock` (`Assets/Gravemarch/FX/Sigil/FX_Sigil_mace_shock.prefab`; its only user is the cut mace, `FX/Runtime/GMFxSwing.cs:190`): a hard shock of sparks at the hero. Note: `burst_iron` is also the Iron Oath Sigil's burst (`Hero.cs:729`); today's approved look, so it stays. | `SpellLayers/r36_sigil_iron_impact_a.wav` |

**Test.** A: two plates round the hero; one blow removes one. B: the hero rolls and the ward bursts wide with sparks,
throwing the ring of foes back.

---

### 3.15 Crimson Aegis (`aegis`) · lane 4 · shared with the Sorcerer

**Today [code].** Healing past full life fills a shield up to 20% of max life (+5% per track card). It soaks damage.
When full it bursts: radius 4 m (+0.4 m per track card), damage = 80% of the shield's size + Power (1.2×), throw 1.2,
Bleed 60% of Power, and it empties (`Abilities.cs:251-265, 408-439`). The shell shows above 10% fill. Mastery Seeping
Shield: while it holds anything, foes within 3 m Bleed 30% of Power each second.

**Side A · Seeping Shield.** Exists.

**Side B · Blood Debt.** The shield holds twice as much (40% of max life at base) and does not burst when full; it
stays until blows empty it. When it is emptied it breaks with a burst of the usual radius for Power only **(P: so the
Damage and Radius tracks still do something on this side before Paid in Full)**.

| Card id | Name | Card text | Exact effect |
|---|---|---|---|
| `aegis.a.wideseep` | Wide Seep | "The shield makes foes Bleed twice as far." | 3 m → 6 m. |
| `aegis.a.thirsting` ★ | Thirsting | "Foes that die Bleeding near you fill the shield." | A Bleeding foe that dies within 6 m adds 2% of max life to the shield. **(P)** |
| `aegis.a.fed` | Fed | "While the shield holds any blood, healing is stronger." | `Forks.Mend("fed", 1.25f, 0.25f)` each tick. |
| `aegis.b.paidinfull` ★ | Paid in Full | "When the shield breaks, it bursts for everything it held." | The break's burst adds 80% of all damage the shield soaked since it last broke. |
| `aegis.b.sworn` | Sworn | "While the shield is full you attack faster." | `Forks.Fury("sworn", 1.15f, 0.25f)` each tick at full. |
| `aegis.b.flaskofblood` | Flask of Blood | "Drinking a flask fills the shield." | `Forks.FlaskDrunk` → fill to the cap. |

| Side | Effect pieces | Sound layer |
|---|---|---|
| Base | `aegis.shell` (dark wine shell), `aegis.break` | |
| A | Base, plus new `aegis.a.seep`: `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Blood_Drip_01.prefab`, a few dark drops falling from the shell's lower edge once a second while it seeps. Fallback: `Assets/Synty/PolygonParticleFX/Prefabs/FX_WaterDrip_01.prefab`. Drop either if it ships red and cannot play wine. **(P: BUILD_DESIGN gives side A no new piece.)** | `SpellLayers/r36_aegis_fill_accent.wav` |
| B | Below half: `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_blood_t2_wine.prefab`; from half: `…/FX_Sigil_Step8_ward_blood_t3_wine.prefab` (the thick shell). It grows visibly heavier as it fills. The break is `aegis.break` at 1.3×. | `SpellLayers/r36_sigil_blood_body.wav` |

**Test.** A: the shell drips, and foes next to the hero gain Bleed marks every second. B: the shell fills past the
old size into the thick shell and stays; it does not burst until blows empty it.

---

## 4. Acceptance checks and merge order

### 4.1 Per lane (editor compile and a quick editor test per change; no player build inside a lane)

| Lane | Checks |
|---|---|
| **Step 0** | The project compiles in all four copies. A bot battle plays as before (no behaviour change). `-forks "rimesweep=A"` shows the Rime Wake strip with no Mastery card taken. The catalogue check passes with 42 sources. |
| **1** | A skill with 4 shared upgrades is dealt its pair as cards 1 and 2 with a third card apart; with 3 it is not. Taking card 3 closes nothing and the pair returns. Taking a side: the other never appears again this march; its three cards appear one at a time; Weapon Attack's last card appears only after the three. No Mastery, Capstone, Evolution or big-track card is ever dealt for the 15 skills (bot march, card log). The Sorcerer still gets his Masteries. Lines: curved, textured, draw out, hover, burn away, in a player-size window at 1920 × 1080; no text overflow on any of the 30 fork cards and 92 side cards (UI audit). SKILLS tab shows both sides, "Closed", taken / not yet taken. Each of the eight modifiers changes the number it names (one assertion each). Save: a v6 file is moved aside; a v7 save and load keeps `fork` and `side`. Bot march: about 33 cards, forks opened and sides finished are logged. |
| **2, 3, 4** | For each of the lane's five skills, with `-forks`: base, side A and side B each cast in the sandbox arena against a crowd; the side's behaviour matches its row in section 3 (hit counts and damage in the cast trace); each of the six (eight) cards changes what its row says; first cast after taking a side plays the flash and `fork.first` once, never again. No `s.mastery`, `s.capstone` or `s.evolved` read is left in the lane's files. Every new effect key is in the lane's `ForkKitsN`, resolves, and the duplicate-GUID report is "none". No new clip is referenced: `Techniques.Clips` is unchanged. Things that fly leave on the contact frame (cast trace `effect_spawn` time equals contact). Frame time with a 60-foe crowd does not rise when the side's worst case fires (12 returning blades; an Avalanche chain; three Frost Roads; a Bone Garden with Collapse). |

### 4.2 Merge order

1. **Step 0** into all four copies (before any lane starts).
2. **Lane 1** into the integration copy (the only lane that touches shared files). Compile, bot march.
3. **Lanes 2, 3, 4**, in any order: their files do not overlap. After each: compile, and the duplicate-GUID report.
4. The requests collected in lane reports ("lane 1: please …") are applied by lane 1 in one pass.
5. **One** player build; then KNIGHT_PLAN step C: clips of base, side A and side B for all 15 skills at the battle
   camera, full-resolution hand close-ups, every effect used once by GUID, the owner's sandbox exe opening straight
   on the forks.
6. The owner's effect and line picks are swapped in by changing the path in the lane's `ForkKitsN` row or the line
   sprite; no behaviour code changes for a swap.

---

## 5. Open risks

| # | Risk | What I suggest |
|---|---|---|
| 1 | **Rending Flurry B (Reaping Flurry)** is the riskiest side B. The clip swings twice in front of the hero; cuts landing behind him may look detached from the sword. | Check in the first clip. If it reads wrong, fall back to: the cuts fan across the front 240° (left, centre, right) so every stroke is still under a swing. That still breaks the X and reads as "wider", and needs no new clip. |
| 2 | **Headsman's Leap B (Long Leap)**: 18 m on the same clip means twice the flight speed; it may read as a teleport (the owner has rejected warped speed before). | The streak along the path is there to sell it. If it still warps, lengthen the hold in the air (same clip, slower mid-section) before shortening the distance. |
| 3 | **Bonebreaker "Three at Once"** says "throws up to three foes", and the kick already throws up to three in code. The card would do nothing. | Owner's word needed on new text, for example "The kick is wider and throws up to six foes." Lane 4 builds the 6-foe, 100° version meanwhile. |
| 4 | **Side A that looks like the base.** BUILD_DESIGN gives no new piece to Rime Stomp A, War Cry A, Crimson Aegis A, and only a reshape to Headsman's Leap A. I added one proposed piece or motion to each (3.5, 3.7, 3.11, 3.15). War Cry A stays the thinnest because the owner banned anything on the hero while the cry lasts. | The contact-sheet test decides. If War Cry A still fails "obvious", the honest option is a bigger change to what Bloodlust does, which is a design question for the owner, not an effect swap. |
| 5 | **Three candidates in BUILD_DESIGN are not free**: `Ice Impact` and Rivals `FX_Smoke_Small_Dark_01` are still in the Sorcerer catalogue (parked spells are still listed, and the GUID check reads the whole list); `FX_Sigil_missile_bone` is used by the Regent. `FX_Dust_Big_01` is an enemy's bell dust. `Slash wave` is bound to `k_wave`, which two old code paths still play. | Replacements are named in 3.1, 3.4, 3.6, 3.11, 3.12. Removing the parked spells' rows from the Sorcerer catalogue would free the first two; that is a Sorcerer-step file, so it is the lead's call. |
| 6 | **`burst_hex` and `burst_iron`** (Grave Pulse, the Bulwark burst) are shared with two Sigils today. They are approved looks on side A / base, so I left them; strictly they break "one effect, one skill". | Sigil effects get their own swap round later (scope step 7). Note it on the effects sheet so the owner is not surprised. |
| 7 | **Dead shared upgrades on a side B** (War Cry's two buff tracks, Bonebreaker's Knockback, Rime Stomp's Radius, Aegis's Damage and Radius before Paid in Full). | Each is converted or re-read in section 3 so no card is wasted. These conversions are my proposals and change what four shared cards mean after a fork; the SKILLS tab stat rows must show the converted value. |
| 8 | **Loops that reset a cooldown** (Rime Stomp "Again", Leap Again, Clean Break, Next, Sure Kill, Quick Mend). In a dense crowd some can chain for a long time. | No cap added: the cast animation is the limit, and "overpowered" is wanted. Watch the bot's idle time and enemies-nearby numbers, not only wins. |
| 9 | **Fewer sides finished** with the gate at four (BUILD_DESIGN's own note). | First lever is the shared-upgrade weight, not the gate. Read it from the bot march's "forks opened / sides finished" log. |
| 10 | **P1: the Sorcerer keeps Masteries for now.** Two card systems live side by side until his step; a Sorcerer march shows forks only on the three shared skills. | Accept for this step, or widen lane 1. Either way lanes 2 to 4 are unchanged. |
| 11 | **Fork line art.** Both chain sprites carry dark red inner faces, and no brass filigree strip exists in the owned kits. | Show the three chains on the render. If the owner wants filigree or gold, it is a pack to buy or a different owned sprite to find; nothing is drawn by hand. |
| 12 | **Planted Circle and Breaking Ward both use the roll**, and the Sorcerer's Grave Spikes fire on a roll too. | They stack without conflict (each listens to `Forks.Rolled`). Check one clip with all three so the roll does not become a wall of effects. |
| 13 | **Sound.** The 30 side layers reuse existing recordings (there are no new ones); some will sound close to their base cue. | Good enough for the sandbox review. A recording pass can replace them later without code changes (`GMForkSound` table). |
| 14 | **Step 0's file split** is a mechanical move across two large files with uncommitted work on the branch. | Do it in one pass with a compile and one bot battle before copying. If it is skipped, ownership by function (1.6) still avoids most collisions. |
