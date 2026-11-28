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

## Standing rules (verbatim from docs/briefs/r38_round.md and step8_build.md section 8; Codex sees no CLAUDE.md)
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
- UI rule (owner): reuse the existing component art (the Synty INTERFACE Dark Fantasy sprites, frames, plates and
  buttons the B2 map and round 37 HUD use); no flat colour fills; no drawn stand-ins; text fits at 1920x1080 and
  1280x720; side-by-side shots with the current UI for every UI change.
- Step 8 additions: Domain colours are Hex violet, Frost ice blue, Bone ivory and grave-green, Blood dark wine (never
  bright red). No rank numbers and no "at rank 3" lines on cards: a card says what you get now. Every owner-visible
  result is proved with player-build shots or video. No AI-made characters or animation. Pack files are never edited:
  copy, then change the copy. In the Inventory a colour on a box or on an item's name means rarity (Common white, Rare
  blue, Epic purple, Ancient ember gold with its crown above Epic, Set green); a Domain's colour appears only on the
  tooltip's Domain line. The gear screen is called "Inventory" wherever the player reads its name.
- Lead changes to the brief (2026-11-28, final): NO whirlwind (no whirlwind test render, no whirlwind skill; Red Harvest
  stays the spin). Ancient stays ember gold with its crown above Epic. The Knight-Marshal ships 12 own skills, the
  Sorcerer 8.
- Machine limits: at most ONE Unity instance and ONE game window at a time across all copies. You (Codex) cannot run
  Unity from your sandbox anyway: Opus runs it for you.
- Git: only `main` and `round37` exist. Never push, never create a branch, never commit (Opus commits). Commit-worthy
  files are code and docs only: no pack assets, no screenshots, no media (the repo is PUBLIC).
- Generated files (scenes, prefabs, `GMCoreLibrary`, `GMGearLooks`, `GMSoundBank`, `UI/GMUIRoot.prefab`) are rebuilt by
  editor scripts; never hand-edit them.

## How this works
- You cannot run Unity. Opus runs Unity for you and reads logs and shots. So: write the code AND the proof runners
  (editor methods and/or `-autotest` bot paths that write plain log lines and PNG shots), then write
  `docs/step8_<lane>_commands.md` in this copy listing the exact PowerShell commands Opus must run (RunUnity.ps1 calls
  with `-Method`, player builds to `Builds\Player_step8_<lane>\Gravemarch.exe` inside this copy, player launches with
  their arguments, `-savedir` and `-logFile` inside this copy), in order, with the log lines or files each should
  produce and the pass numbers to check. Opus resumes you with the results. Keep commands non-interactive.
- Shots and proof output go under `docs\step8_proof\<lane>\` in this copy (Opus moves what matters). Player-build shots
  at 1920x1080 unless a size is named.
- Read the code before changing it. `Core/Contracts/GameContract.cs` is read-only for lanes (Core A owns it). If you
  need a change in a file you do not own, stop and write the exact lines into your report instead.
