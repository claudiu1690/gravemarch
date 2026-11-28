# Step 8 seam commit (Core A), main project E:\Projects\Gravemarch, branch round37

Build brief: `docs/briefs/step8_build.md` (Fable). Read ALL of it, especially section 2 (the seam), section 3.1 (the
weapon attack and its cards), section 5 (the skill lists) and section 8 (order, rules). Then write the seam: data,
empty hooks and the shared contract, so that five lanes can work after it without two lanes editing one file.

## What to write (section 2 of the brief, plus the decisions below)
1. New files with an owner header comment: `Core/Scripts/HeroKit.cs`, `Core/Scripts/Techniques.cs`,
   `Core/Scripts/HeroTechniques.cs`, `Core/Scripts/Spells.cs`, `Core/Scripts/HeroStaff.cs`,
   `UI/Scripts/GMHeroSelectScreen.cs`, `UI/Scripts/GMItemTip.cs` (section 2.1). Stubs compile and do nothing.
   - `HeroKit`: `enum HeroId { Knight, Sorcerer }`; `HeroKit.Current` (a `HeroDef`: id `"knight"`/`"sorcerer"`, name
     "Knight-Marshal"/"Sorcerer", attackId `cleave`/`bolt`, life 320/240, `ranged` false/true, the `Crowd` list of
     section 2.2, which passives it may see, the hero line of 6.1). `HeroKit.Set(string id)`. Command line
     `-hero knight|sorcerer` sets it at start (before a conquest exists). Also a static `HeroKit.OldKnight` set by
     `-oldknight` (see 4 below).
   - `Techniques` and `Spells`: `Tick(Hero, float dt)`, `OnKill(...)`, `OnHit(...)` (match the signatures
     `Abilities.OnKill`/`OnHit` use), `Resolve(Hero, Build.OwnedSkill, Vector3 origin, Vector3 aim)`, a static
     `Dictionary<string, SkillTracks.Def /*whatever type SkillTracks.Defs holds*/> Tracks` (empty), and
     `bool Owns(string id)` returning true for that lane's skill ids (Techniques: the 11 new techniques; Spells: `bolt`,
     `glyph`, `bloodray`, `redtide`). `Every`/`Radius`/`Rows` fall-through hooks (section 2.2 SkillTracks) return null or
     a "don't know" value.
   - `HeroTechniques.cs`: `partial class Hero { bool TryStartTechnique() => false; }` (stub). `HeroStaff.cs`:
     `partial class Hero { bool TryStartBolt() => false; void ResolveBolt() {} }`.
2. Edits of section 2.2: `Hero.cs` (partial; `TryStartAction` hooks; `HpMax` from `HeroKit.Current.life`),
   `Abilities.cs` (forward `Tick`/`OnKill`/`OnHit` to both; **and** make every generic path in `Abilities` skip any
   skill for which `Techniques.Owns(id)` or `Spells.Owns(id)` is true, so a new skill dealt before its lane lands
   simply does nothing; and skip the attack when the attack is `bolt`), `BuildData.cs` (`SkillDef.hero`; the fourteen
   new SkillDefs of section 5 with name, Domain, form, cooldown, power, fallback icon and the card lines of 3.2, 3.5
   and 4.3; `bolt`; the existing ten get `hero`; the cleave's name becomes "Weapon Attack", id stays `cleave`),
   `Build.cs`, `SkillTracks.cs`, `Weapons.cs` (`WeaponType.Staff`, empty `Weapons.Staff`), `Enemy.cs`
   (`ApplySlow(float share, float seconds)`: moves at `1 - share` speed, does not stack with itself, Chill still
   applies on top), `Core/Editor/GMCoreBuild.cs` (register the NEW clip keys of section 2.5, both tables; the brief
   gives the files: confirm each file exists under `Assets/` and log any that does not), the word "Inventory" in the
   four files of 2.2, and `Core/Contracts/GameContract.cs` (additive members of the 2.2 table; `HeroSlotView` class).
3. **The Knight-Marshal's weapon attack re-shape (section 3.1) lands in the seam**, because it lives in the frozen files
   (`SkillTracks.Defs["cleave"]`, `Abilities.OnSwing`, `Build`): the attack's card tracks become More damage x4 (+12%
   every swing and cleave), Faster swings x3 (+8% swing speed each, multiplies `Stats.AttackSpeed`), Longer reach x3
   (+0.2 m swings, +0.4 m cleave each), One more foe x2 (+1 foe a swing and +12 degrees of arc); the Mastery is
   **Marshal's Cleave** (offered after 3 small attack cards; until it is owned no cleave fires from the combo);
   **Shockwave** is a big `Extra` card after the Mastery (today's Mastery effect, shown in the Mastery frame);
   Relentless Capstone and Sundering Verdict Evolution after the Mastery and 6 small cards. The "Throws further" track
   is dropped. Card texts exactly as the table in 3.1. `strikeCount` and its repeat go (Build and `Skills.Strike`).
   Fervour's `sub` becomes "Faster attacks".
   Expose the numbers through `Stats` or `SkillTracks` so the Knight lane can tune them in `Stats.cs` (it owns "attack
   card numbers only" there).
4. **`-oldknight`** (`HeroKit.OldKnight`, Knight only): today's Knight-Marshal exactly: the cleave from swing one with
   today's cleave tracks (incl. Throws further and Shockwave as the Mastery), today's spell list (`lance`, `hoarfrost`,
   `witchmark`, `spikes`, `shards` dealt to him, with `bulwark`, `gravecircle`, `aegis`, `harvest`), today's Crowd list,
   none of the new techniques dealt. It exists for the owner's side-by-side feel check and is the seam's regression
   baseline. Keep it small: a branch in the deal and in the cleave gate, not a copy of the systems.
5. `Build.CanLearn` also needs `skill.hero == "" || skill.hero == HeroKit.Current.id` (or the old list under
   `-oldknight`). The `Crowd` list per hero (section 2.2). The passive filter reads `HeroKit` (Knight never sees Marrow
   or Splinters, as today; the Sorcerer sees all 16). `Build.attack` is built from `HeroKit.Current.attackId`.
6. Do NOT change carry, rollback, XP, the picks table, `BattlePlan`, `BattleOpening`, `BattleSky` or the step 7/r40
   signals. Do not change saves (that is the Select lane).
7. Every new player-visible string is plain English, no numbers on cards, no rank numbers, no "Host".

## Proof runners to write
- An editor method `Gravemarch.CoreEditor.GMStep8Seam.DealCheck` (new file `Core/Editor/GMStep8Seam.cs`), batchmode
  safe: for `knight`, `knight -oldknight` and `sorcerer`, deal 200 fresh first hands and 200 hands from random mid
  builds (seeded), and log `[Seam] hero=<id> hands=200 spellCards=<n> techniqueCards=<n> attackCards=<n> crowdFirst=<n>`
  plus the list of skill ids that were ever dealt per hero, and `[Seam] cleaveMasteryAfter=<n small attack cards>`
  for knight. Expected: knight 0 spell cards; sorcerer 0 technique cards and 0 Weapon Attack cards; oldknight 0
  technique cards.
- The no-behaviour check: Opus will run the existing round 40 bot (find the newest whole-step bot path, e.g.
  `AutoPilotR40*`/`Tools/R40Proof*.ps1`, and name the exact player or editor command) once BEFORE the seam (on a copy at
  the old commit) and once after with `-oldknight`, and compare picks and peaks. Write that command into the commands
  file; make sure `-oldknight` reaches the bot runner.

Write `docs/step8_seam_commands.md` (commands, expected lines) and a short `docs/step8_seam_notes.md`: every file
changed, every hook added, anything in the brief you could not do and why. Then stop.

