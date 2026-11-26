# Round 37 · Conquest Domains

Lane `lane/domains`, based on `8c55395`. Work and proofs are in the domains copy. The map scene was used as shipped. No World builder was run.

## Final (dispatcher, 2026-11-27)

- **Done:** the 12 Domain bonuses (Frost, Hex, Blood, Bone at 3/6/9) are on, driven by conquest Domain points (held
  provinces + worn gear); a reached mark stays on for the rest of the conquest. Iron is gone from the map, Lords, gear
  points and Home (Home pays 0); the Knight-Marshal keeps Home's old +8% damage / 8% less damage taken in his base.
  Bulwark, Marshal's Cleave, Whetstone and Tempered Plate appear with no Domain points. Map column, province panel,
  Build Sheet and a "Domain bonuses" panel show points, the 3/6/9 marks and which bonuses are on.
- **Reach:** worst case over seeds 0-199, map points only: Frost 12, Hex 11, Blood 11, Bone 12 (all 12 bonuses
  reachable without gear). `shots/r37_domains/pass3/reach_count.txt`, `no_iron.txt`.
- **Reviews:** Codex passes 0-3; dispatcher checked the editor captures of each pass (`shots/r37_domains/pass1..pass3`).
- **Battle proof:** editor bot, 2 provinces (Cold Harrow, Graven Hollow), both won: 146 Brittle Bones + 71 Ossuary
  `[Domain]` lines (`shots/r37_domains/pass2/bot.log`). Player build bot, Cold Harrow won, 27 Brittle Bones lines
  (`shots/r37_domains/player/player.log`, map shot `player/03_map.png`).
- **Player build:** `Builds/Player_r37_domains/Gravemarch.exe` via `GMDomainBuild.Player` (prepare, gear looks,
  generate, type check, build; GM_DEBUG on). Its generate step rewrites tracked generated materials/prefabs/scenes;
  those were restored to the branch state and are not part of the lane (Core A regenerates on merge).
- **Unity in Codex:** the Codex sandbox cannot license Unity (exit 198, "Access token is unavailable"); the dispatcher
  ran every Unity step outside the sandbox.
- **Not verified:** the Build Sheet and bonus panel in the player build (editor renders only; the player bot shoots
  the map, not the pause screen); Shatter, Long Winter, Marked Flesh, Contagion, Last Rite, Red Thirst, Open Veins,
  Bloodburst and Charnel Crown firing in live battle (editor threshold tests only; the bots ran Bone builds); balance
  of the bonus numbers (untested since round 15, per the spec).
- **For the lead:** Blood's Domain colour is the existing crimson from `GMUIStyle.DomainColor`; lines like
  "Next: Red Thirst at 3" render bright red, which may clash with "red only for elites/captains/bosses/Lords".
  The opening-hand picker and "Every battle starts at level 1" text on the map panel belong to lane carry.

## Review pass 3

Each Build Sheet Domain row pairs its icon and total with a bar on the right. The smaller, muted **3 / 6 / 9+** labels sit above their notches. The second line keeps the bonus names at 14 nominal pixels at 720p. The full stats table saves 20 px at that resolution, about 1.4 px per stat row. Worn gear moves up with it.

The standalone C# compiler built both assemblies against the lane’s Bee response files. The warning lists match pass 2. A layout calculation using the shipped LT Museum glyph metrics gives at least **4.7 px between rows** and **11.1 px from Bone to the inner frame** at 720p. Those are calculated bounds. The licensed pass 3 measurements and images are pending.

`GMDomainProof.Review` checks all four rows at 720p and 1080p, including the six-skill, four-passive sheet. It requires at least 4 px between successive rows, 1 px above each notch and 10 px above the frame, accounting for text mesh height. The review log reports the minimum row gap and frame clearance. The full captures are `sheet_full_720.png` and `sheet_full_1080.png`.

Dispatcher commands from the domains copy (the [pass 3 output folder](shots/r37_domains/pass3/) is a plain folder in the copy; no junctions).

```powershell
Set-Location 'E:\Projects\Gravemarch_lanes\domains'
.\Tools\RunUnity.ps1 -Method GMDomainProof.Review -SaveDir Temp\saves_r37\domains_pass3_review -Log docs\shots\r37_domains\pass3\review.log
.\Tools\RunUnity.ps1 -Method GMDomainProof.Bot -PlayModeProof -SaveDir Temp\saves_r37\domains_pass3_bot -Log docs\shots\r37_domains\pass3\bot.log
```

## Review pass 2

The Build Sheet keeps the four Domains under Worn gear. The threshold labels end inside the stats column and the button clears the heading rule. The layout and frame art give the Bone row 10.7 px of clearance at 1280×720 and 16 px at 1920×1080. Blood uses the UI's crimson. Pending bonus names and effects use 43% opacity, with the point requirement at 82%.

Both assemblies passed the standalone C# compile with the same warnings as pass 1. The licensed review passed at both sizes, including the six-skill, four-passive captures. [Pass 2 review log](shots/r37_domains/pass2/review.log).

## Review pass 1

The map and Build Sheet now show a Domain icon and the live total together, for example **Frost 7**. The coloured bar fills to nine. The displayed number continues past nine. The three notches are labelled **3**, **6** and **9+** and stay lit once their bonuses are earned, including after gear removal. The map lists the active bonus names or the first bonus and its threshold. The Build Sheet fits four rows below Worn gear. Each row lists all three names and gives the next threshold beside its name. Both screens have one **Domain bonuses** button.

The ledger uses the Build Sheet’s oak ground, grain, wear and bronze frame. Its buttons use the menu’s sliced button sprites. An active bonus has a Domain-coloured edge, tint, lit diamond and **On** label. Pending names and effects use parchment at 48% opacity, with the required Domain and points above them. The province card gives **Taking it switches on** its own line and colours each forecast by Domain. Its height follows the number of bonuses and the battle hint retains its own space.

### Graven Hollow and combat evidence

The archived attack line came from the revision before `8e5f0f8`. Its diagnostic appended the literal `Iron` when formatting the pool. The same battle’s start line recorded Bone/Frost/Hex, and the held-point dictionary recorded Bone 5 and Frost 1. Hex came from the attacked province under this lane’s pool rules. The attack line now reports the province reward and held points. The battle-start line reads the resolved pool directly from `Build.AllowedDomains`. The UI screenshot fixtures also had hard-coded retired points and gear descriptions. Those fixtures now use the four active Domains. The legacy Iron Oath Sigil retains its item name and uses Frost in the choice panel.

The bot proof adds Lordly Bonewarden’s Mail (+1 Bone) to the pass 0 loadout. It starts with four Bone. Taking Cold Harrow adds two, so Brittle Bones and Ossuary are both available in the second battle. Ossuary still requires a Brittle enemy to die with another enemy in range. The wrapper extracts the actual firing lines, reports the distinct bonus names and checks both battle-start pools. Combat logging keeps the five-second limit for each bonus.

### Validation and dispatcher commands

Unity 6000.6.5f1’s standalone Roslyn compiler built the runtime and editor assemblies from the project’s Bee response files, with the editor compile referencing the new runtime assembly. Both exited successfully. The warning lists match pass 0 after accounting for shifted line numbers (96 runtime, 112 editor). A separate check using the shipped LT Museum glyph metrics fits all sixteen combinations of Domain and earned tier on the sheet at 14 nominal pixels at 720p. Map bonus names fit in up to two lines. The dispatcher’s captures will establish the rendered result. [Runtime compiler log](shots/r37_domains/pass1/Assembly-CSharp-compile.log) and [editor compiler log](shots/r37_domains/pass1/Assembly-CSharp-Editor-compile.log).

The dispatcher ran these commands on the pass 1 revision from `E:\Projects\Gravemarch_lanes\domains`.

```powershell
.\Tools\RunUnity.ps1 -Method GMDomainProof.Review -SaveDir Temp\saves_r37\domains_pass1_review -Log docs\shots\r37_domains\pass1\review.log
.\Tools\RunUnity.ps1 -Method GMDomainProof.Bot -PlayModeProof -SaveDir Temp\saves_r37\domains_pass1_bot -Log docs\shots\r37_domains\pass1\bot.log
```

The licensed review passed and captured 14 images at each resolution. The bot won Cold Harrow and Graven Hollow. Taking Cold Harrow brought Bone to six and unlocked Ossuary. The combat log recorded 145 Brittle Bones activations and 71 Ossuary activations. [Review log](shots/r37_domains/pass1/review.log) and [bot log](shots/r37_domains/pass1/bot.log).

## Rewards and saves

The 20-province Harrowmark map pays **at least 12 Frost, 11 Hex, 11 Blood and 12 Bone** over seeds 0 through 199, before gear. The Regent pays 3 Bone and 2 Hex. Worn gear can add eight points in total. Current totals drive stats and card eligibility. The highest 3/6/9 milestone actually reached in each Domain drives its bonuses until a new conquest. Removing gear lowers the displayed points. Its earned marks stay lit. Armoury comparisons calculate hypothetical points without awarding a milestone.

`Build.ObservePoints` records the totals from `Campaign.DomainPoints`. `Build.Dominion` tests the saved milestone in constant time. Conquest saves store `earnedDomains` by the original enum values. Gear-triggered unlocks also update this field in the last campaign checkpoint, including from a paused battle. The checkpoint keeps its existing card and province progress. A save without the field derives its milestones from the ownership, rewards and equipped items available at load. A retired piece that was already taken off before this migration leaves no historical evidence of an unlock.

### Province reassignments

The old pair comes from the serialized wide-map anchors. The last column gives the actual main and second awards for proof seed 37. The wide map fixes the identities of both Domains. The secondary amount on ordinary provinces still rolls 0 or 1. Existing saves keep their rolled amounts except for Home.

| Province | Old main / second | New main / second | Amounts |
|---|---|---|---|
| Blackfen | Hex / Bone | Hex / Bone | 2 / 1 |
| Brandholt | Iron / Blood | Frost / Blood | 2 / 1 |
| The Cinder Seat | Iron / Blood | Blood / Frost | 2 / 1 |
| Cinderwick | Iron / Blood | Frost / Blood | 2 / 1 |
| Cold Harrow | Bone / Frost | Bone / Frost | 2 / 0 |
| Emberford | Blood / Iron | Blood / Frost | 2 / 1 |
| Gallowgate | Iron / Iron | Bone / Frost | 0 / 0 |
| Graven Hollow | Bone / Hex | Bone / Hex | 2 / 1 |
| Hoarfell | Frost / Hex | Frost / Hex | 2 / 0 |
| Hollowfane | Hex / Frost | Hex / Frost | 2 / 1 |
| Ironmaw | Iron / Blood | Frost / Blood | 2 / 0 |
| Marrowgate | Bone / Frost | Bone / Frost | 2 / 1 |
| Mirewake | Hex / Frost | Hex / Frost | 2 / 1 |
| The Pale Causeway | Bone / Hex | Bone / Hex | 2 / 0 |
| The Pale Keep | Bone / Hex | Bone / Hex | 3 / 2 |
| Redwater Ford | Blood / Iron | Blood / Bone | 2 / 0 |
| Rimewatch | Frost / Bone | Frost / Bone | 2 / 1 |
| The Sanguine Stair | Blood / Iron | Blood / Bone | 2 / 1 |
| Scorchmoor | Blood / Iron | Blood / Hex | 2 / 1 |
| Vesper Abbey | Iron / Blood | Hex / Blood | 2 / 0 |

Home's pair is metadata for the existing non-nullable anchor. Its two amounts are zero. `ConquestMap.UpdateDomains` and `ProvinceDomains.Migrate` translate existing anchors and saved roll strings. `ConquestBuilder` authors the new pairs on a future rebuild. The enum numbering remains compatible. An old explicit battle selection maps Iron to Frost and Ash to Blood, preserving the selection order. Ash rewards fold into Blood. The former Iron Lord of Brandholt now fights as Frost, keeps the local Kord/Hadrin names, and pays Ironoath Bulwark as a Frost relic. A previously earned Iron Oath Sigil keeps its ability and uses the Frost association on the map.

### Gear and the Marshal

| Former Iron gear | New association | Point line at Worn / Tempered / Lordly / Ancient |
|---|---|---|
| Gallowgate Maul | Bone | 0 / 1 / 1 / 1 |
| Gallowgate Plate | Blood | 0 / 0 / 1 / 2 |
| Gallowgate Greathelm | Frost | 0 / 1 / 1 / 2 |
| Ironshod Sabatons | Frost | 0 / 0 / 1 / 2 |
| Iron Oath Ring | Hex | 0 / 1 / 1 / 2 |
| Marshal's Longsword, The Regent's Heart | Bone | No point line |
| Marshal's Vambraces | Blood | No point line |
| Ironoath Bulwark | Frost | No point line |
| Champion's Greatblade | Hex | No point line |

Gear saves carry item IDs and rarities. `Gear.Recompute` resolves those against `GearTable`, caps the full worn total at eight and admits only the four active Domains. The neutral Soldier's Sword retains its internal placeholder and gives zero points.

**The starting Knight-Marshal keeps +8% damage and 8% less damage taken.** The previous `RollAll` paid Home **two** Iron points. The subsequent minimum of one in `DomainPoints` had no effect on those two. At 4% per point the starting factors were 1.08 and 0.92. `Stats.MarshalBaseBonus` now supplies the same additive terms before the existing gear/passive modifiers and damage-taken floor.

## Combat and UI

| Domain | Combat implementation |
|---|---|
| Frost | `Enemy.ApplyChill` freezes on three stacks. A frozen death spreads Chill through `Battle.OnEnemyKilled`. The hero emits a freezing nova every eight seconds. |
| Hex | `Enemy.Hurt` applies Marked Flesh to Cursed targets. Contagion adds one transfer to the actual Witchmark jump count, including its other upgrades. Last Rite remembers the real skill hit and bursts at the corpse. Deaths caused by a burst are drained in order to keep chain deaths off the call stack. |
| Blood | `Horde.TickStatus` heals for 2% of Bleed damage. Open Veins shortens live ability timers, including ward recharge and the Grave Circle mastery pulse. Kill, swing and shield-fill counters retain their own rules. Bloodburst passes Bleed to nearby foes on death. |
| Bone | `Enemy.ApplyBrittle` doubles duration and `Enemy.Hurt` adds the damage modifier. Ossuary fires a shard at a living neighbour. Charnel Crown keys off the captured kill number so chain deaths cannot spend the same fifteenth kill twice. |

`Build.LogBonus` logs the effect at its firing site, at most once per bonus per five real-time seconds. The original Iron combat branches cannot pass `Build.Dominion`. The public bonus table contains the twelve active definitions and the revised Last Rite sentence.

The four counters, their shared ledger and the province forecast use the pass 1 layout described above. Existing UI prefabs and subsequently rebuilt ones use the same runtime counter layout.

## Integration notes for Carry and Rules

- `Build.cs` owns the Domain state, `RankTable` and combat log. Both card-pool filters let `SkillDef.noDomain` through, and neutral skill offers set `CardView.noDomain`. The legacy rune footer and unused rank-prediction methods were removed. `ResetForProvince` does not clear the conquest milestones.
- `BuildData.cs` keeps Marshal's Cleave on the Marshal's current attack path and marks it and Bulwark as Domain-free for gating. `SkillTracks.cs` makes Whetstone and Tempered Plate general stat cards. The attack-upgrade card system is deferred. The lane copy still offers the attacked province in the existing battle pool. Carry owns the change to a held-Domain-only pool and should retain the neutral exception.
- `Campaign.cs` changes the Domain fields in save/load, old-roll migration, standing map data, live points, the Brandholt Lord name/relic association and the shared-skill exception in `HandOptions`. Map sync can replace a smaller stand-in table while carrying forward its ownership. The Domain save update during a gear swap preserves the existing battle checkpoint.
- `GM.cs` removes the forced Iron entry from the two battle Domain pool paths, excludes hypothetical equipment from milestone tracking, publishes the four Domains, and checkpoints gear-earned bonuses in `AfterGear`.
- `AutoPilot.cs` removes the retired synthetic Iron entry from its diagnostic card-pool line. Pass 1 reports held points before attack and the resolved pool at battle start.
- `GMSkillStats.cs` stops inferring an Iron Domain icon for the Marshal's base damage and protection. `GMRankMarkers.cs` actually draws enemy rank markers. Domain counters live in `GMDomainRank.cs`. The owned-skill tile in `GMSkillTile.cs` uses the neutral frame for Cleave and Bulwark and labels their roles.
- `Abilities.cs`, `Battle.cs`, `Enemy.cs`, `Hero.cs`, `Horde.cs` and `Skills.cs` contain the firing sites and the timer / last-skill fixes. The changes follow the existing combat path.

## Archived pass 0 proof

The files below record the licensed pass 0 run in `docs/shots/r37_domains/`. Use the dispatcher commands above for the current review.

- `Count` reads the actual serialized wide-map anchors and calls the production reward roll for every seed. It also enumerates every gear point affix and rarity. [Reach counts](shots/r37_domains/reach_count.txt) and [province and gear dump](shots/r37_domains/no_iron.txt).
- `Review` checks the thresholds on either side of 3/6/9, retained unlocks after removing points and saving/loading, new conquest isolation, old Iron reward strings, the real map, the four zero-point cards and parked Iron. It renders the existing UI prefab over the actual map camera, progressing through connected provinces to reach each Frost band. Individual image entries are `GMDomainProof.Shoot` and `GMDomainProof.Shoot720`.
- The 1920×1080 files are `map_{0-2,3-5,6-8,9-plus}.png`, `sheet_{0-2,3-5,6-8,9-plus}.png`, `bonuses_{0-2,3-5,6-8,9-plus}.png` `province_tooltip.png` and `map_bonuses.png`. The native 1280×720 captures are `map_6-8_720.png`, `sheet_6-8_720.png`, `bonuses_6-8_720.png` and `province_tooltip_720.png`. See [the proof folder](shots/r37_domains/).
- `Bot` enters Play Mode through Boot and the shipped autopilot. The wrapper passes `-battles 2 -plan bone -seed 37` and equips the existing test gear with `-gear`. Its default save override is `Temp/saves_r37/domains`. A successful run produces [the full bot log](shots/r37_domains/bot.log), [the report](shots/r37_domains/bot/report.txt) and [the firing lines](shots/r37_domains/bot_bonus_log.txt).
- The sandbox launch logs `baseline.log` and `editor_compile.log` record local licensing exit 198. The dispatcher supplied the licensed session. The initial [licensed review log](shots/r37_domains/review.log) records the live tests and the first 1080p series. The independent runtime/editor Roslyn checks also used both Unity-generated response files and wrote their logs in the proof folder.

## Pass 0 results

The licensed Play Mode bot won Cold Harrow and Graven Hollow, including the Lord duel. It started with three worn Bone points and finished at seven Bone, one Frost and one Hex. The [146 rate-limited firing lines](shots/r37_domains/bot_bonus_log.txt) all come from Brittle Bones extending Brittle in combat. The bot exercised one bonus. The twelve threshold and persistence checks are separate editor tests.

The [bot report](shots/r37_domains/bot/report.txt) records one startup exception. The full log's stack at line 389 identifies Unity Editor Search indexing in `SearchInit.IndexationOnStartup`. Both battle results and the final report were written. The bot started on the earlier revision of its diagnostics, which still printed an extra Iron entry on each “card pool” line. Its card-offer and point summaries show the actual Domains. The updated diagnostic is in `AutoPilot.cs`.

The [licensed review](shots/r37_domains/review_verified.log) compiled with zero C# errors, passed the threshold, card, gear and legacy tests, and captured both resolutions. In the preceding attempt Unity had recreated `Temp` after the wrapper prepared it. The proof now creates its local save folder in the running editor. Visual inspection exposed a retired Iron label on the owned Marshal attack tile. The tile now shows its neutral role and the screenshot check asserts the label and icon state. The [final Unity 6000.6.5f1 batchmode log](shots/r37_domains/review_release.log) records zero C# errors and a successful exit after running all checks and rendering 14 native 1920×1080 images and four native 1280×720 images. The corrected attack tile, the all-bonus ledger and the province unlock preview were inspected in the saved captures. The proof folder is ignored by the existing Git configuration and remains in this lane copy.

## Reference and changed files

The lane follows the round brief and progression design sections 2–4, 10 and 14. Claude's read-only [Gravemarch hub](E:/Projects/Game-development-wiki/games/gravemarch/Gravemarch.md) and [Progression Systems](<E:/Projects/Game-development-wiki/wiki/design/Progression Systems.md>) supplied context for showing route rewards before commitment. Round 37 supplies the numeric rules.

- Core scripts: `Abilities`, `AutoPilot`, `Battle`, `Build`, `BuildData`, `Campaign`, `Enemy`, `GM`, `Gear`, `GearTable`, `Hero`, `Horde`, `SkillTracks`, `Skills`, `Stats`.
- World: `ConquestMap.cs`, `ProvinceDomains.cs`, `Editor/ConquestBuilder.cs`.
- UI: `GMBuildSheet.cs`, `GMDomainLedger.cs`, `GMDomainRank.cs`, `GMMapScreen.cs`, `GMSkillStats.cs`, `GMSkillTile.cs`, `Editor/GMUIBuilderBattle.cs`, `Editor/GMUIBuilderSheet.cs`, `Editor/GMDomainProof.cs`.
- Runner and handoff: `Tools/RunUnity.ps1`, this report and `docs/shots/r37_domains/`. The three new Unity scripts have matching metadata.
