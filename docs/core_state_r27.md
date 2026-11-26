# Core A state, round 27 (step 5, round 3): Harrowmark on Night, home to the boss

Brief: `docs/briefs/r27_round3.md` (Core A). Spec: `docs/briefs/r27_round3_spec.md` sections 1–4.
Test player: `Builds/Player_r27_corea` (`GMCoreBuild.PlayerR27Test` / `PlayerR27Quick`; `Build/` not touched).
Shots: `docs/shots/round27/corea/`.
Status: **done; final round 27 build in `Build/`** (2026-11-24 08:16, lead's GO). Round 26's build kept in `Build_previous/`.

## 1. Arena: the approved wave table (BattleArena.PaleWave / DemonWave)
- Both factions follow `r27_round3_options.md` section 1 as written.
- Rules, XP, Wagers and breaks are unchanged.
- The test Brute and the Behemoth are gone. The demon Gargoyles have 3× brute health, so four of them make a real
  single-target wave.

Proof (player, Keep Terrace, high view): waves 3, 6, 11 and 15 for each faction, Pale over Cinder, in
`arena_r27_sheet.png`. Each run also has `run2/arena_{pale,cinder}/11_arena_wave_NN.png` for waves 1, 3, 6, 10, 11, 15
and 20.

| Run | Result | Level at wave 20 | Time |
|---|---|---|---|
| Rimewatch (Pale) | won | 15 | 5:28 |
| The Cinder Seat | won | 16 | 7:33 |

## 2. The Pale Regent (BattleRegent.cs; Horde "regent" behaviour; Enemy.held / warded)
- **Where:** Battle_PaleKeep (Core C's boss dressing). World's markers are read by name: bossSeat, throne, oathSpots
  and stairSpawns. Keep Terrace with a stand-in dais is the fallback; `-oldregent` brings back round 26's Colossus duel.
- **The Regent:** today's Colossus body ×1.6, with 2.4× a Lord's health. He starts warded on the dais, using VFX's
  `regent_ward`.
- **Oath-bearers:** Bone Captain body ×1.2, 1.5× a Bone Captain's health, each with 4 armoured guards. All are warded
  (`oath_ward`) and stand still until their bell at 0:45, 2:30 and 4:15, which plays `oath_unward`. The clock does not
  wait for an earlier bearer.
- **A banner falls:** "THE REGENT COMES DOWN". 3 s later his ward drops and he fights for 30 s, losing at most 20% of
  his health. Then he returns to the dais, warded again, with "BREAK THE NEXT BANNER". A second banner that falls
  during a duel queues the next duel.
- **The third banner:** "THE PALE REGENT STANDS ALONE". He fights to the death. Victory: "THE PALE REGENT HAS FALLEN",
  and the boss ending pays as today (a relic plus a choice of 3).
- **His attacks:**
  - the wide sweep (boss arc, with VFX's `Sweep` on the hit frame);
  - an 8 m lunge (`Lunge`);
  - a 6 m rune ring round himself with a 1.2 s tell (`Runes`; the damage lands at 1.2 s).
- **"Warded":** `PlaceEvent("warded", pos, "Warded")` when the hero hits a warded target, once per 0.6 s per target.
- **The court:** every 20 s from the graves and the stairs, 12 bodies growing to 24. Skeletons from the start, Runners
  from 1:30, Archers from 2:30, armoured from 4:15.
  - Its XP comes from a self-correcting budget toward level 13 at 5:15.
  - After 5:15 it gives no XP and carries the pursuit wisp.
- **Contract (UI's names):** `RegentBanners` (3), `RegentBannersBroken`, BossName "The Pale Regent" / "Oath-bearer",
  and the spec's texts.

Proof (player, Battle_PaleKeep, seed 1, `run3/regent/`; sheet `regent_sheet.png`):
- `12_regent_minute1.png`: the warded Regent on the dais, the court, the green ward rings, "Banners broken: 1 of 3".
- `12_regent_duel_1.png` and `_2`: the duels.
- `12_regent_final.png`: the final fight, with the rune ring.

| Moment | Time | Level |
|---|---|---|
| Bell 1 / banner 1 | 0:45 / 0:58 | 2 / 4 |
| Duel 1 ends (he lost 10%) | 1:31 | |
| Bell 2 / banner 2 | 2:30 / 2:42 | 7 / 7 |
| Duel 2 ends (he lost 9%) | 3:15 | |
| Bell 3 / banner 3 | 4:15 / 4:16 | 11 / 11 |
| The Regent falls | 5:47 | 12 |

Notes on the run above:
- Won with 275 damage taken. It paid the Marrow Reliquary relic (Tempered) and Hexwalkers (Tempered).
- An earlier run fell at 6:24 at level 13.
- Level 12 at 5:15 was one short of the spec's 13. The court's target is now 12.5 levels over 5:15, so the bodies
  that get away don't leave the hero short; this is in the next build.

**"Colossus" search of the player build** (every UTF-8 and UTF-16 string in `Gravemarch_Data`):
- No readable text contains "Colossus".
- What remains are internal names: the model key `Colossus`, the enemy id `colossus`, the item id `colossus_heart`, and
  the prefab and material names `GM_Colossus`, `SM_Chr_Colossus_01` and `enemy_Colossus_*`.
- Renamed: the boss name, every objective and banner, the boss province's lord name ("The Pale Regent"), and the
  relic "Colossus Heart", now "The Regent's Heart".

## 3. Bring three Domains, the loot tier split, start corners, road direction
- **Bring three Domains** (GM, with UI's row):
  - When the battle's pool (your Domains with points, Iron, the province's) holds four or more, the three chosen are
    the only ones dealt: skill cards, Domain passives and the opening hand.
  - The last choice is remembered (saved with the campaign). A missing Domain is filled with your highest.
  - Contract: `BattleDomainPool`, `BattleDomains`, `ChooseBattleDomains`.
  - The UI lane found Iron cards still offered, because the battle start rebuilt the pool. That is fixed.
  - Proof: Marrowgate with `-domains bone,frost,hex` offered cards only from those three (Frost 9, Hex 9, Bone 6,
    Iron 0); the Regent run likewise (Frost 8, Hex 9, Bone 9). Before the fix, 4–7 Iron cards appeared.
- **Loot tier split:** `Gear.EnemyTier` sets enemy health and damage; `Gear.LootTier` sets the rarity odds, the boss
  rarity and the place rarity cap. On Night both are 1. `-enemytier` and `-loottier` override them for tests.
- **Start corners** (World's `startCorners`, seeded by province, `-startcorner N`): Blackfen on Gallows Heath was played
  from all three corners, SW (-25, -25), SE (25, -25) and N (0, 27), and won each time.
- **Road direction** (World's `roadEndStart` / `roadEndSite`, seeded, `-roadreverse 1`): Mirewake was walked backwards,
  from the shrine's end to the landing. All three walls opened and it was won in 2:00.

## 4. Gallows Heath on three Holds (Campaign.Gallows27)
Blackfen (depth 2, Pale), Hollowfane (depth 3, Pale) and Ironmaw (depth 3, Cinder). None are neighbours. Cold Harrow
keeps its field and Vesper Abbey stays the circle.

## Results (player `Builds/Player_r27_corea`, seed 1; 0 exceptions in every log)

| Run | Result | Time | Level | fps avg / 1% low |
|---|---|---|---|---|
| The Pale Regent (run3) | won | 5:49 | 12 | 58 / 60 |
| Gallows Heath, Blackfen, corner SW / SE / N | won ×3 | 6:27 / 6:54 / 6:47 | 16 / 16 / 18 | 55–60 / 54 |
| Mirewake March, backwards | won | 2:00 | 13 | 57 / 54 |
| Arena Pale / Cinder | won / won | 5:28 / 7:33 | 15 / 16 | 59 / 54, 55 / 55 |
| Marrowgate, three Domains (run3) | won | 2:49 | 12 | 56 / 54 |
| Cold Harrow Hold | won | 6:06 | 15 | 54 / 54 |

Two test players ran at once, hence the 54–58 averages.

## Final build (lead's GO, 2026-11-24)

`GMCoreBuild.PlayerR27Final` (new) runs the same steps as round 26's final, then builds `Build/Gravemarch.exe`:
- GMR21C.Prepare;
- Core B's item renders (140, 0 problems);
- the gear looks;
- `Generate`;
- GMR20.TypeCheck;
- GMUIPrefabCheck.

It includes all lanes' round 27 code: UI's Domain row and Regent texts, VFX's Regent effects, Core C's Gallows Heath
and Battle_PaleKeep, and Core B's work. BuildExe mirrored `Build/` (round 26) into `Build_previous/` first (robocopy
exit 1 = copied). No Gravemarch.exe was running from either folder. Log `docs/core_r27_final_build.log`: Succeeded,
1931.9 MB, 0 errors.

| Folder | Assembly-CSharp.dll | What |
|---|---|---|
| `Build/` | 2026-11-24 08:16 | round 27 |
| `Build_previous/` | 2026-11-23 21:24 | round 26 |

### Smoke test from `Build/Gravemarch.exe` itself (seed 1, `docs/shots/round27/corea/final_build/`)
0 exceptions in all 5 logs.

| Run | Result | Time | Level | fps avg / 1% low | Notes |
|---|---|---|---|---|---|
| The Pale Regent (Battle_PaleKeep) | won | 5:31 | 13 | 60 / 60 | See the timeline below. Paid the Marrow Reliquary (Tempered) and Hexwalkers (Tempered) |
| Ironmaw Hold on Gallows Heath, corner N | won | 6:06 | 13 | 60 / 60 | Cinder, depth 3: 4218 damage taken, 9 flasks; a hard Hold |
| Mirewake March, backwards (`-roadreverse 1`) | won | 2:01 | 13 | 60 / 55 | All three walls opened |
| The Cinder Seat Arena | won | 7:44 | 16 | 60 / 55 | |
| Marrowgate, Domain row `-domains bone,frost,hex` (seeded backwards) | won | 2:47 | 12 | 60 / 55 | Cards offered: Frost 9, Hex 8, Bone 7, Iron 0 |

Pale Regent timeline: banners fell at 0:58, 2:33 and 4:17, at levels 4, 7 and 11. His losses in the two duels were
12% and 13%.

Shots (overview `final_build/final_sheet.png`):
- **The Regent:** `regent/12_regent_minute1.png`, `12_regent_duel_1.png`, `12_regent_duel_2.png`, `12_regent_final.png`.
- **Gallows Heath:** `heath_ironmaw/04_battle_*.png`.
- **The backwards March:** `march_back/07m_*.png`.
- **The Arena:** waves 1, 3, 6, 10, 11, 15 and 20 in `arena_cinder/11_arena_wave_NN.png`.
- **The Domain row:** `ui_domains/map_domains_row_blackfen.png` ("DOMAINS FOR THIS BATTLE", Bone, Frost and Hex chosen,
  Iron greyed), and the level-ups in `ui_domains/levelup_*.png`.
