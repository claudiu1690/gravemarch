# Step 8 Core A seam

The default Knight starts with Weapon Attack. Marshal's Cleave opens after three small attack cards. Shockwave occupies the Extra slot and uses the Mastery frame. Relentless and Sundering Verdict require the Mastery and six small cards. With `-hero knight -oldknight`, the Knight draws from the round 40 pool and can cleave on the third swing of his opening combo.

## Changed files and lane entry points

Paths in the table are relative to `Assets/Gravemarch`. Each of the ten new C# files has its own Unity `.meta` file.

| File | Change |
|---|---|
| `Core/Scripts/HeroKit.cs` | New. `HeroId`, `HeroDef`, `Current`, `Set`, `Configure`, `OldKnight`, `CanDeal`, per-hero Crowd and passive eligibility. Reads the launch flags before the first build. |
| `Core/Scripts/Techniques.cs`, `Core/Scripts/Spells.cs` | New Knight and Sorcerer entry points. Each supplies `Owns`, `Tracks`, `Tick(Hero,float)`, `OnKill(Enemy)`, `OnHit(Hero,float)`, `Resolve(Hero,OwnedSkill,Vector3,Vector3)`, `Every`, `Radius` and `Rows`. The existing skill type is `Gravemarch.Core.OwnedSkill`. Empty hit hooks return incoming damage. Empty stat hooks return null. |
| `Core/Scripts/HeroTechniques.cs`, `Core/Scripts/HeroStaff.cs`, `Core/Scripts/Hero.cs` | New partials provide `TryStartTechnique`, `TryStartBolt` and `ResolveBolt`. Hero checks dodge, techniques and ranged attack in that order. The cast frame dispatches to the matching lane. Both melee paths use the attack cards. Starting life follows the hero. |
| `Core/Scripts/Abilities.cs`, `Core/Scripts/Skills.cs` | Forward ticks, kills and incoming hits. Generic casts, timers and test firing skip lane-owned IDs. Swing resolution gates cleave and Shockwave separately. Removed the hidden third-Strike repeat. |
| `Core/Scripts/BuildData.cs`, `Core/Scripts/Build.cs` | Added hero ownership, fourteen skill definitions, Staff Bolt and its evolution entry. Filter learning, upgrades, opening crowd cards and passives by hero. Initialize the attack from the kit and count only small cards for the attack gates. |
| `Core/Scripts/SkillTracks.cs`, `Core/Scripts/Stats.cs`, `Core/Scripts/Weapons.cs` | Merge both lane track dictionaries, delegate unknown stat rows, switch cleave tracks for the comparison, and update Fervour. `Stats` exposes per-card damage, speed, swing and cleave reach, arc and foe count. Added `WeaponType.Staff` and the empty `Weapons.Staff` kind. |
| `Core/Scripts/Enemy.cs`, `Core/Scripts/Horde.cs` | `ApplySlow(share,seconds)` replaces the active slow and expiry. Chase movement multiplies its current speed by the remaining share before crowd separation. Pool reuse clears the effect. |
| `Core/Editor/GMCoreBuild.cs` | Registers all 18 new clip keys in section 2.5, including the second table. Checked all 23 source FBXs on disk. The generator reports missing source and return clips. |
| `Core/Contracts/GameContract.cs` | Appended `ChooseHero`. Added `HeroSlotView`, `HeroId`, `Heroes`, `HeroPreviewRT2` and the `OpenHeroes`, `ContinueHero` and `NewConquest` requests. |
| `UI/Scripts/GMHeroSelectScreen.cs`, `UI/Scripts/GMItemTip.cs` | New empty components for Select and Inventory. |
| `UI/Editor/GMUIBuilderBattle.cs`, `UI/Editor/GMUIBuilderSheet.cs`, `UI/Scripts/GMConquestLayouts.cs`, `UI/Scripts/GMMapWords.cs` | Renamed the gear control to Inventory on both map layouts, the older map button, the pause menu and the tooltip. |
| `Core/Editor/GMStep8Seam.cs`, `Core/Editor/GMStep8SeamPlayer.cs`, `Core/Scripts/GMStep8SeamShots.cs` | New seeded `DealCheck`, isolated `Player` build entry and opt-in `-seamshots` driver. The last two also compile against round 40 for the paired player captures. |

The two documentation changes are `docs/step8_seam_commands.md` and this file.

## Validation and handoff

- Roslyn compiled the player and editor code against the project's cached Unity references. A separate managed run of the production deal and editor check passed all 1,200 hands. Each hero mode offered a crowd skill in all 200 opening hands. The Knight drew zero spells, the Sorcerer drew zero techniques or Weapon Attack cards, and the old Knight drew zero new techniques.
- In a separate matched-seed comparison, 5,000 old-Knight hands matched pre-seam commit `64b59a3` in order, card identity and card text. Both produced SHA-256 `D8E173E3001E1570CD9695AE5FC8F6A251E60701286D19BDDF80EB6289F00633`. These managed checks used platform shims. The commands file covers Unity batch validation, the actual round 40 bot's picks and peaks, repeated prefab hashes and paired player screenshots. Those results await Opus.
- **Select** owns the remaining Sorcerer restore path. In `Core/Scripts/Carry.cs` lines 79–81, resolve the definition with `BuildData.Skill(HeroKit.Current.attackId)` and use that definition for the existing lookup and restore. The current loader restores cleave for either hero.
- **Look** owns the cue registrations. `Audio/Editor/GMAudioAudit.cs` line 72 requires a cue with the exact ID of every entry in `BuildData.Skills`, including the bolt and fourteen additions. The runbook builds the seam proof player directly after asset generation. The standard round 40 integration audit still requires those cue registrations.
