# Core state, round 19: gear and loot (brief docs/briefs/r19_gear.md, owner picked every recommendation)

Test build: `GMCoreBuild.PlayerR19Test` -> `Builds/Player_r19/`. `Build/` only at the end, after clean tests, and only
if Gravemarch.exe is not running (the owner plays from it).

## The UI contract (additive, in `Core/Contracts/GameContract.cs`; published first so UI can start on fake data)

Types:
- `enum GearSlot { Weapon, Armour, Helm, Gloves, Boots, Trinket }`, `enum Rarity { Worn, Tempered, Lordly, Ancient }`.
- `GearView`: `uid` (this piece; requests use it), `id` (the item), `name` ("Rimewatch Helm"), `title` ("Rimewatch Helm,
  Tempered"), `slot`, `rarity`, `domain` / `noDomain` (card background), `relic` + `signature` (the boxed "Relic" line),
  `icon` (a Resources path to a white icon texture: load with `Resources.Load<Texture2D>(icon)`; Synty HUD flat icons as
  stand-ins in `UI/Resources/GearIcons/`), `lines` (StatRow: label "Damage", now "+6%"), `firstLine` (one sentence for
  the pickup notice), `source`, `isNew` ("New"), `better` (the small arrow: more budget than the worn piece of its slot),
  `worn`, `salvageValue`, `temperCost` (0 = cannot), `canTemper`.
- `LedgerView`: `id, name, icon, source, slot, domain, noDomain, relic, owned[4]` (rarities ever owned).

GameState:
- `GearWorn` (6 views in GearSlot order; an empty slot has uid ""), `GearStash` (at most `StashMax` = 12),
  `GearWaiting` (pieces that arrived with the stash full: equip or salvage one to make room; nothing is dropped),
  `GraveIron`, `Ledger` (40 entries), `DropOdds` (rows "Worn" "75%" ... for the current tier, plus champion and boss
  rows), `GearDomainPoints` (also counted in `DomainPoints`), `GearLocked` (true in battle).
- `GearCompare(uid)` -> rows: label, `now` = the worn piece's value, `next` = this piece's ("" = none). Arrows and colours
  are the UI's.
- `SpoilsChoice`: a vault / boss offer still open (choose one), empty when none.
- `ProvinceView.loot` (lines for the map panel: "Warden's chest: Helm", "Vault: choose 1 of 3", "Lord: Crown of the Pale
  Warden"; claimed ones left out), `lootChest` (the chest mark), `lootEnd` ("vault", "champion", "lord", "boss", "").
- `RunResult.gearFound`: pieces taken this battle.

GameEvents: `GearFound(view, midBattle)` (the pickup notice: icon, title, firstLine, 2.5 s), `SpoilsOffered(views,
chooseOne)` (the Spoils row on the result screen; chooseOne = the vault / boss: answer with `ChooseSpoil`),
`GearChanged` (refresh the Armoury, the Build Sheet strip, the hero).

GameRequests (ignored while `GearLocked`): `Equip(uid)` (the worn piece of that slot goes to the stash), `TakeOff(slot)`
(refused when the stash is full), `Salvage(uid)`, `Temper(uid)`, `ChooseSpoil(index)`.

Build Sheet: `GameState.HeroStats` rows' `source` text gains gear lines ("Rimewatch Helm: +8%"); Domain rows read
"Frost 5 (provinces 3, gear 2)".

### Contract update (2026-11-20, after docs/ui_state_r19.md): names now match the UI's
- `GearView.icon` and `LedgerView.icon` are **Sprites** (white Synty HUD icons, made by Core); `iconPath` keeps the
  Resources path. `GearView.salvage` (was salvageValue), `temperCost`, `canTemper` (false at the tier's cap or Ancient),
  `temperLines` (the lines one rarity up; empty when it cannot be tempered).
- `GameState.Ledger`: one LedgerView per item, all 40, found or not: `id, name, slot, domain, noDomain, relic, source`
  (plain words), `owned` (bool[4]), `icon`.
- `GameState.GearHover` (UI writes the hovered / selected uid, "" = none) -> `GameState.HeroStatsIf` (rows: now = today,
  next = with that piece, "" = no change).
- `GameState.ArmouryOpen` (UI writes): Core renders the dressed hero (plain clothes + worn gear through HeroBody's
  ApplyGear / ApplyWeapon) into `HeroPreviewRT` only while it is true. The creation screen's preview is separate.
- `GameRequests.ToStash(uid)`: a piece that went straight onto the hero comes off to the stash; a stash piece stays.
- **Where found pieces go:** onto the hero if that slot is empty, else the stash, else (stash full) `GameState.GearWaiting`.
  Nothing is dropped. The Spoils "To the stash" button is `ToStash`; with a full stash the piece stays worn (TakeOff is
  refused), and a piece already waiting stays waiting until the player salvages or equips something (salvaging moves the
  first waiting piece into the freed stash space). The UI can show "Stash full: salvage one first" whenever
  `GearWaiting` is not empty or `GearStash.Count == StashMax`.
- `GameState.DropOdds`: Core's numbers are the brief's (rows Worn / Tempered / Lordly / Ancient: now = Warden's chests,
  vaults and lords; next = champions; plus a row for the map's boss).

## What is built (Core)
- `Scripts/GearTable.cs`: the 40 items (the brief's 12 as written, 28 more on its budget table: 5 Domains x 6 slots, with
  Fenwalker Boots the one no-Domain piece, and 10 relics). Each item names its look family (the survey's table; the
  brief's 12 use the survey's suggestions). Budgets: `GearTable.Budget(def, rarity)`.
- `Scripts/Gear.cs`: owned pieces, worn, stash (12), waiting, Grave-iron, ledger, relics taken per tier; its own save file
  `gravemarch_gear.json` (survives quitting, a new game and a lost battle; autotests and clips never touch it); salvage
  1/3/9/27, temper 5/15/45 up to the tier's cap; drop odds by tier; the migration of the old placeholder loot (one Worn
  piece per old entry, up to six, once).
- `Scripts/Relics.cs` + hooks: all 10 relic signatures: Crown (Stats.Damage window), Oathbreaker (after the Sigil: N
  swings with no foe limit at double damage), Marrow Reliquary (kill -> bone shard), Winter's Last Breath (frost trail on
  the roll, frozen foes take more), Ironoath Bulwark (a blow of 10%+ life charges the next swing), The Reeve's Spurs (roll
  heals), Black Verdict Signet (crits Curse), Margrave's Gauntlets (the finisher Bleeds), Champion's Greatblade (heavy:
  no foe limit, more damage), Colossus Heart (below a third of life, less damage taken).
- Stats: every gear line feeds Stats (damage, damage taken, attack speed, crit chance and damage, area, projectile damage
  and count, life steal, move speed) and the hero (life, flasks, roll charges, flask fill, reach, foes per swing). Gear's
  Domain points (at most +8) are added to the map's points, so they give stats, the card pool and the opening hand.
  Skill lines: Spikes, Hoarfrost, Witchmark, Bulwark, Aegis, Red Harvest, Marrow Shards, Rime Lance, Grave Circle, Cleave.
- Loot per province, rolled with the map and saved (`Campaign.Province.chestSlot / chestKey / endKind / endKeys`, claimed
  flags): about half the Wardens carry a chest of one slot; the ending: vault 1 of 3, champion (a piece of its Domain one
  rarity step up, or its relic the first time on the tier, plus 3 Grave-iron), lord (his relic the first time on the
  tier, else a piece), boss (1 of 3 at the tier's best rarity, plus a relic not owned). Shown in `ProvinceView.loot`.
  The first battle of a new save is fixed: a helm in the chest, armour / weapon / gloves at the end (choose one).
- Mid-battle: the Warden's chest drops the piece in front of the chest (a beam stands in: the Sigil orb, or VFX's
  `gear_beam` when it exists); walk over it (1.6 m); kept at once and saved, equipped if the slot is empty (that slot's
  look changes on the hero then), notice through `GearFound`. The autopilot walks to it.
- The start cut (`-oldstart` restores round 18): foes per swing 2 / finisher 3 / heavy 4, reach 2.3 / 2.6 / 2.9 m, +7%
  damage per level, crowd x0.85 at threat steps 0 and 1, Cleave 3.2 m. Tier scaling (`-geartier N`): enemy health / damage
  x1.6 / x1.3 (tier 2), x2.4 / x1.7 (tier 3), x3.4 / x2.2 (tier 4).
- Test hooks: `-gear id:r,...`, `-gearset bare|worn|tempered|lordly|ancient`, `-geartier N`, `-nogear`, `-oldstart`,
  `-startclip` (records 0:40-0:52 and 2:20-2:32 of battle 1). Autotest lines per battle: gear worn and budget, gear
  Domain points, swings, average foes hit per swing, swings that killed 3+ and the first one; pieces found by source.
- For the hero's looks: `GM.DressBody(body, slot?)` (battle start, the Armoury preview, the chest's one slot);
  `Gear.WornLook(slot)` and `GameEvents.GearChanged` for anyone else.

## Test results (Builds/Player_r19, -vsync)

Editor check (`GMR19.GearCheck`, `docs/shots/round19/gear_check.txt`): 15 of 15 pass (equip, stash, waiting list,
salvage, temper cap, stat sums, foes and reach, the save round trip to a scratch file), and the budgets of all 40 items
(non-relics within half a point of 2 / 4 / 6 / 9 except the brief's Rimewatch Helm and Gravedigger's Gauntlets at
Ancient, as written).

### The start cut, map 1 battle 1 (Cold Harrow), seed 1, before (-oldstart) and after
| | Average foes hit per swing | Swings that killed 3+ | The first | Kills at 2:26 | Result, lowest health |
|---|---|---|---|---|---|
| -oldstart (round 18 sword) | 2.33 | 63 | 0:05 | 491 | won, 36% |
| the cut | 1.61 | 7 | 1:12 | 388 | won, 4% |
Seeds 2 and 3 with the cut: 1.47 / 1.41 foes per swing, first 3-kill swing 1:16 / 2:43, won at 82% / 72%. The early
3-kill swings come from the finisher (3 foes) and the heavy (4), which the brief allows.
Clips (old left, new right, 12 s each): `docs/shots/round19/clip_startcut_start_a_old_left_new_right.mp4` (0:40-0:52),
`clip_startcut_start_b_old_left_new_right.mp4` (2:20-2:32); stills `startcut_start_a.png`, `startcut_start_b.png`.

### 4-province run with gear building up (tier 1, seed 1; `four/report.txt`): all won, 0 errors
| Battle | Gear worn | Budget | Foes per swing | Found |
|---|---|---|---|---|
| 1 Cold Harrow | (none) | 0 | 1.66 | Leech-Knight's Cuirass, Worn (vault) |
| 2 Graven Hollow | + cuirass | 2 | 1.61 | Hexwalkers (Warden's chest), Crown of the Pale Warden (lord's relic) |
| 3 Blackfen | + Hexwalkers, Crown | 8 | 1.51 | Black Verdict Signet, Tempered (champion's relic) |
| 4 Redwater Ford | + Signet | 12 | 1.40 | Gallowgate Plate (vault, to the stash) |
Battle 1 found no chest piece: the Warden was still standing at 6:00. Fixed after this run: an unclaimed chest piece is
paid at a win (and at a loss if it had dropped). Battle 4's lowest was 2%.

### Tier 2 (-geartier 2), Marrowgate (depth 4), seed 1
- bare: LOST at 0:26, level 1 (the brief's target: bare at tier 2 is lost or under 15%).
- the Tempered set (budget 24): WON, lowest 25%, level 14, 2.35 foes per swing (the brief's target: 25-50% when the set
  matches the tier).

### A loss at depth 1 and the tune
A bare Cold Harrow run on seed 1 (`chest/`) was LOST at 3:50, level 6 (Bone 1, Frost 1, Iron 2 cards), before the Warden
fell, so the 0:40-and-later seed 1 can go either way (won at 4% in `start_new_s1`). Tuned at threat step 0 only, with
the cut: crowd x0.8 (x0.85 at step 1), enemy damage x0.82 (x0.88 with -oldstart). Results of the three seeds below.

Still LOST on seed 1 after that (4:27, level 7): its card hands offered no crowd skill until level 7 (Marrow Shards,
Rime Lance and passives), and the 2-foe sword cannot hold a crowd alone. **Added with the cut:** until a crowd skill
(Grave Spikes, Hoarfrost Field, Grave Circle, Red Harvest) is owned, every hand up to level 5 offers one from the
allowed Domains (`Build.RollOffers17`). Cold Harrow, bare, after both tunes:
| Seed | Result | Lowest health | Level | Foes per swing | First 3-kill swing | Found |
|---|---|---|---|---|---|---|
| 1 | won | 39% | 11 | 1.49 | 3:04 | Gallowgate Greathelm (chest), Leech-Knight's Cuirass (vault) |
| 2 | won | 100% | 11 | 1.43 | 1:54 | the same |
| 3 | won | 77% | 11 | 1.46 | 1:44 | the same |
Seed 1 is inside the 25-50% target; 2 and 3 are easy (the owner found map 1 hard, so this errs that way).
Relic smoke run (Cold Harrow seed 2 with Crown, Oathbreaker, Marrow Reliquary, Winter's Last Breath, Ironoath Bulwark,
Margrave's Gauntlets at Ancient and the Sigil): won at 96%, 0 errors.

## Hero gear looks (looks lane, 2026-11-20): `docs/gear_parts_survey.md`

- API on `HeroBody` (unchanged since the first note): `ApplyGear(HeroBody.Look slot, string family, int rarity, Domain?
  domain)`, `ClearGear(slot)`, `ClearAllGear()`, `ApplyWeapon(string id, int rarity, Domain? domain)`, `ResetWeapon()`,
  `LookOf(slot)`, `WeaponOf`. `HeroBody.Look` = Helm, Armour, Gloves, Boots (GearSlot of the same name); Weapon ->
  `ApplyWeapon`; Trinket -> no model. Rarity = `(int)Rarity` (Worn 0 .. Ancient 3). Equip between battles only (3 to 13
  ms per change).
- Family ids: `helm_A..D`, `helm_R` (relic crown); `armour_A..D`; `gloves_A..D`; `boots_A..D`; weapons `sword_A..D`,
  `sword_R` (Oathbreaker), `axe_A..D`, `mace_A..D`, `cleaver_A`. Table and suggested item mapping in the survey doc.
- **Change (owner):** Boots now carry the shins and knees; Armour no longer does. Same ids, no code change for Core.
- Rebuild the looks asset after any family change: `GMGearLooksBuild.Generate` (not part of `GMCoreBuild.Generate`).

### Final build (Builds/Player_r19, then Build/)
4-province run, seed 1 (`final_four/report.txt`): all four won, 0 errors; fps 60 average, 1% low 55 overall (the
machine's figure today, see round 18's A/B), GPU with 100+ alive 11.0-12.1 ms average, max 16.4; frames over 25 ms
0 / 0 / 3 / 0. Foes per swing 1.46 / 1.55 / 1.73 / 1.69 as gear grows (budget 4 -> 12). Found: Gallowgate Greathelm
(chest) and Leech-Knight's Cuirass (vault) in battle 1; Hexwalkers (chest) and the Crown of the Pale Warden (lord's
relic) in battle 2; Black Verdict Signet, Tempered (champion's relic) in battle 3; Gallowgate Plate (vault, to the
stash) in battle 4. The autopilot wore the better pieces between battles.
The Warden's chest pickup (seed 2): `clip_warden_chest_pickup.mp4`, `warden_chest_pickup_sheet.png` (the drop, the
banner, the walk-over, the UI's pickup notice "Gallowgate Greathelm, Worn / Damage taken 6% less").

`Build/` rebuilt 2026-11-20 16:43 with `GMCoreBuild.Player` (`docs/core_r19_final_build.log`, 0 errors); Gravemarch.exe
was not running. It includes the UI lane's gear screens as they stood at that moment.

## Not done / open
- The "share of damage from gear lines" autotest line (the relic procs report under their own names only).
- Icons: Synty HUD stand-ins (`UI/Resources/GearIcons/`); generated item icons wait for the owner's yes on the cost.
- VFX: the four rarity beams (`gear_beam` is called when it exists) and the trinket ember.
- Tiers: `-geartier` sets the drop odds and the enemy scaling for tests; the tier ladder and the map boss (roadmap step 5)
  are not built, so in play everything is tier 1 (temper cap Tempered).
- Balance: depth 1 now errs easy on 2 of 3 seeds (lowest 77-100%); bare tier 2 dies at once, the Tempered set wins at
  25% (both on target).
