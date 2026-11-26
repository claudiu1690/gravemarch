# Core C state, round 21: places on the field, levels, the last minute

Brief: `docs/briefs/r21_explore_and_levels.md` (Fable). Owner picks 2026-11-21: exploration option A on every hold field
(12 urns, 2 fixed shrines, a guarded Reliquary, an altar), levels option B (still 13-14, working the field 16-18), last
minute option B (the Reaping tally and the lord's guard call). Not in scope: Veteran skills, option C (marches, round 22).
Test players: `Builds/Player_r21c` (`GMR21C.PlayerR21cTest`). Status: **done** for this round (code in, autotests run, no player build into Build/; Core A builds the final player).

## 1. Files (all new unless marked)

| File | What |
|---|---|
| `Core/Scripts/FieldPlaces.cs` | the places: layout, props, urns, shrine spots, the Reliquary camp and chest, the altar and pacts, XP tallies, the explore autopilot's goals, autotest lines, the overview picture |
| `Core/Scripts/Reaping.cs` | the Reaping tally (5:00-6:00) and the guard call (5:00) |
| `Core/Scripts/BattlePlaces.cs` | `partial class Battle`: Battle's side (spawning camp bodies, XP and level grants, the pact's damage, the guard's elites) |
| `Core/Scripts/FieldPlacesLib.cs` | ScriptableObject with the props and two materials (`Resources/GMFieldPlaces.asset`) |
| `Core/Editor/GMR21C.cs` | `Prepare` (the library), `PlayerR21cTest` / `PlayerR21cQuick` (Builds/Player_r21c) |
| `Core/Generated/FieldPlaces/*.mat` | ring materials (Legacy Particles Alpha Blended, vertex colour) |

## 2. Hooks in other files (one line each, marked `round 21 (Core C)`)

**Battle.cs** (Core B owns its chest / loot part; mine are elsewhere):
- `Begin`: `BeginPlaces();` after the first 14 spawns (holds only; marches return earlier).
- `Update`: `PlacesTick(dt);` after `LevelUpGate();`.
- `Timeline`: `(300f, "Reaping")` added (the HUD's event bar gets a "Reaping" mark at 5:00).
- `OpenShrine`: `bool atSpot = FixedShrine(out var spot)`: the 1st and 2nd shrine wake at Shrine A / B; the old ring search runs only without places.
- `ActsDirectorFrame`: `int camp = CampReserved;` the Reliquary's standing camp is subtracted from `horde.Alive` and from the cap.
- `OnEnemyKilled`: `build.xp += b.KillXp(e);` (was `e.kind.xp`): Act III kills x2, the Reaping's tally, the camp elite opens the chest.
- `DmgMul()` and `DuelDmg()`: `* PactDmg` (1, or 1.15 after the altar's "Pact of the Due").
- `End`: `PlacesResult(r);` before `Finished`.
- Uses Core B's `Battle.LootChest(c, toHero, rarity, domain, itemId, taken)` for the Reliquary's chest (no change to it).

**Horde.cs** `Think`, Chase case: `if (Battle.I && Battle.I.PlaceDormant(e, dist)) break;` (camp bodies stand still until woken).

**GM.cs**:
- `CurrentCards` falls back to the open choice's cards.
- New `OfferChoice(List<CardView>, Action<int>)`: the card screen for a non-level-up choice; `ChooseCard` answers it first.
- `PayEnding`: `StepUp(piece)` on every piece and vault / boss offer: rarity + `GameState.EndRarityStep` (max Ancient).
  **For Core B:** this is inside your loot payout; it only raises `rarity` before `Gear.Add` / the offer list.

**AutoPilot.cs**: `Pick` answers a choice with `FieldPlaces.AutoChoice()`; `Drive` (auto-fire block, before the shrine) walks
to `FieldPlaces.I.Goal(...)` under `-field explore`; battle stats add `FieldPlaces.I.Lines(n)` and `reaping.Line(n)`; a
`field:` note after each result.

**GameContract.cs** (additive): `PlaceView`; `GameState.Places, UrnsBroken, UrnsTotal, AltarStanding, Altar01, ReapingActive,
ReapingKills, ReapingIron, ReapingTimeLeft, ChoiceKind, EndRarityStep`; `GameEvents.PlaceEvent(kind, pos, text)`;
`RunResult.urnsBroken, urnsTotal, reapKills, reapIron, xpFromPlaces, fieldLines`.

## 3. For the UI lane (asks)

1. **Edge arrows for places:** read `GameState.Places` (same objects every frame). Draw an arrow when `edge` is true; Core
   applies the owner's rule (Reliquary and altar while they matter, shrines while dark or open, urns only within 20 m).
   Use `kind` for the icon and `metres` for the distance; dim a shrine whose `state` is "dark".
2. **Choices on the card screen:** the altar's pacts and the guard call come through `GameEvents.LevelUpOffered` as plain
   `CardKind.Boon` cards (2-3 of them), with `GameState.ChoiceKind` = "altar" or "guard" while they show. It works today
   with no change; a plate title ("THE ALTAR" / "THE LORD'S GUARD") when `ChoiceKind` is set would read better.
3. **Altar progress:** `GameState.AltarStanding` and `Altar01` (0..1 over the 2 s stand) for a small ring or bar.
4. **The Reaping tally:** `ReapingActive` (5:00-6:00), `ReapingKills`, `ReapingIron` (kills / 60 so far), `ReapingTimeLeft`.
5. **Place events:** `GameEvents.PlaceEvent(kind, pos, text)`: "+40 XP", "+1 flask", "+2 Grave-iron", "+2 levels",
   "The guard wakes", "Reaped 312: +5 Grave-iron". A small floating line at `pos` is enough.
6. **End screen:** `RunResult.fieldLines` (e.g. "Urns 7 / 12", "Shrines 2 / 2", "Reliquary opened", "Pact: ...",
   "The Reaping: 312 kills, +5 Grave-iron").

## 4. For the VFX lane (asks; Core plays the key when the prefab exists, else the stand-in)

| Key | Where / when | Stand-in now |
|---|---|---|
| `urn_break` | at the urn's feet when it breaks (shards, grave dust), 1.5 s | `bone_chips` + small `crack` |
| `shrine_dark` (new idea) | a dormant shrine spot from 0:00 (6 m), until it wakes | a dark LineRenderer ring (FieldPlaces) |
| `altar_wake` | the altar when the Warden falls | a red point light + red ring |
| `altar_pact` | the altar when a pact is made | `lord_sigil_take` |
| `reliquary_guard` (idea) | a faint glow over the sleeping camp | two braziers with a warm point light |
| chest | Core B's `LootChest` (VFX's `chest_open`, `gear_drop_*`) | as Core B's note |

## 5. Numbers (brief section 2 and 3)

- Urns: 12 in 4 clusters of 3, 12 m+ from the start, 8 m+ from other places, 14 m+ between clusters; 40 XP; one in four a
  flask charge; one holds 2 Grave-iron. Broken by a resolved sword swing within 2.9 m and 80 degrees, or by walking into one (1.15 m).
- Shrines: spots 25 m+ from the start and from each other (relaxed by 15% steps when a field has no room), at least 6 m
  of open ground; wake at 1:45 and 4:30 as before (25 kills in 45 s, 30 at depth 3+).
- Reliquary: the farthest part of the field by path, with room for the camp; 1 elite (1.3x health) + 3 brutes + 5 of the
  horde, at the horde's mid Act II strength; stand still until the hero is within 9 m or one is hurt; the elite's death
  opens the chest: 150 XP and a piece at the tier's normal odds (through Core B's chest).
- Altar: wakes when the Warden falls; stand 2 s; "Pact of Blood" (lose 30% of your health now, gain 2 levels), "Pact of
  the Due" (enemies hit 15% harder this battle; the ending's reward one rarity higher; only when the ending pays a piece),
  "Walk Away". One pact a battle.
- The Reaping: kills 5:00-6:00, 1 Grave-iron per 60, paid at 6:00. The guard: offered at 5:00 when the ending pays a
  piece; two elites now, the reward one rarity higher. Guard and pact steps add (max Ancient).
- Act III kills (from 5:15) pay x2 XP (`-act3xp N` to test other values).

## 6. Flags

`-noplaces` (round 20's field), `-oldxp` (no place XP, no Act III bonus), `-field explore` (or `-plan explore`: the
autopilot visits places and takes the blood pact / calls the guard when healthy), `-act3xp N`, `-nooverview`.

## 7. Results (autotests, `Builds/Player_r21c`, shots and reports in `docs/shots/round21/core_c/`)

Two autopilots: **plain** (the round-20 autopilot: fights where it is, walks to an open shrine and the Warden's piece,
ignores urns, the Reliquary and the altar, walks away from the altar, lets the guard sleep) and **explore** (`-field explore`:
urns, the Reliquary from level 6 or 2:30, a shrine about to wake, the altar; drinks a flask before the blood pact; takes the
blood pact above 45% health; calls the guard above 50%). Several players ran side by side, so fps in these runs is not a
measure (see the fps run below).

### Measured first (the brief marked both as assumptions)
- **Run speed:** nominal 4.8 m/s (`moveSpeed` 4.8 x `Stats.MoveSpeed`; 5.0-5.6 with Fleet / gear). Measured over 0.5 s
  windows: median 2.4-2.8 m/s (the autopilot circles and stops to fight), 90th percentile 4.5-5.0 m/s. A 70 m field is
  about 15 s across at the 90th, not 12 s (the brief assumed 6 m/s).
- **Act III's share of kill XP:** 18-28% across 12 battles (brief assumed 40%). So x2 adds about +0.5 level; measured on
  Cold Harrow seed 1: plain level 12, explore 13 with x2. **Tuned to x3.**

### Levels, final build (x3 Act III, camp below), seed 1, 4 provinces in a row (`four2_plain`, `four2_explore`)

| Battle | Province (scene) | Plain: level (XP) | Explore: level (XP) | Explore's places |
|---|---|---|---|---|
| 1 | Cold Harrow | **14** (3,713) | **16** (5,348) | 12/12 urns, Reliquary 2:38, blood pact, guard called |
| 2 | Graven Hollow (Vesper Abbey, march scene) | 16 (4,952) | 18 (6,453) | 12/12, Reliquary 1:19, blood pact, guard |
| 3 | Blackfen (march scene) | 19 (7,051) | 20 (8,466) | 12/12, Reliquary 1:03, blood pact, guard |
| 4 | Redwater Ford (Rimewatch, march scene) | 17 (5,479) | 21 (8,571) | 12/12, Reliquary 1:13, blood pact, guard |

Cold Harrow, other seeds (`ch_s3_*`; seed 2 ran with an earlier camp): seed 3 plain **14**, explore **17**; seed 2 plain 14,
explore 14 (that run's camp was 3x / 1.6x health: 77 s to clear, and no blood pact because health was low; both changed).
All won, 0 errors, 0 Field Dressing cards (the card pool never ran out, levels 14-21).

- **Reading:** the first battle of a map hits the owner's targets (plain 14, explore 16-17). Deeper provinces end higher
  for both because kill XP already grows with the crowd: without the Act III bonus, Blackfen's plain run would still end at
  level 15-16 (4,729 XP). The explore lead is +1 to +4 levels (the blood pact is +2 of it).
- XP from places on explore: urns 480, Reliquary 150, the blood pact 760-1,000 (2 levels at 13-16), the guard's two elites
  45-270. Explore kills about as many as plain (the places cost less kill XP than they pay once the camp fight is short).
- Lowest health on explore: 28-35% (the brief's band is 25-50%); plain 34-87%.
- **Reliquary timing:** Cold Harrow seeds 1-3: opened 2:23-2:38 (the brief's "not before 2:00" holds). On deeper provinces
  the explore bot is level 6 by 1:00 and opens it at 1:03-1:19. Options for the owner: leave it (a strong hero is paid for
  going early), or scale the camp with the threat step.
- **The Reaping:** 432-882 kills from 5:00 to 6:00 (the last minute is the densest), so 7-14 Grave-iron a battle at 1 per 60,
  not the brief's "about 5" (it assumed 300 a minute). If the owner wants about 5, the rule would be 1 per 100-150.

### Layout fixes made from the tests
- March scenes fought as holds (Vesper Abbey, Blackfen, Rimewatch) use a 30 m disc round the start, so every place sat
  within 26 m of it and the plain bot woke and cleared the Reliquary by 0:50. Places now use 42 m of the walk grid on those
  scenes and the Reliquary is 30 m+ from the start (37-40 m measured).
- Shrine spots need 90% open ground at 4.8 m, all of it at 2.5 m, and the whole 6 m circle inside the field (one spot sat
  across a march rail; one under Cold Harrow's tree line).
- The camp: 1.3x / 1x health fell in 12 s at level 6; 3x / 1.6x took 77 s and cost more kill XP than the chest paid; final
  2.5x elite, 1.3x guards at the horde's late-Act-II strength: 19-23 s on Cold Harrow.

### fps at 110 alive (`fps_places`, `fps_noplaces`; Marrowgate on the Blackfen scene, depth 4, tier 3, `-startmax -startskills cleave -vsync`, run alone except one other agent's player)

| | Peak alive | fps avg / 1% low | Frames over 25 ms with 100+ alive | GPU with 100+ alive avg / 99th / max |
|---|---|---|---|---|
| Places on, explore | 117 | 60 / 60 | 6 | 10.0 / 12.7 / 16.0 ms |
| `-noplaces` | 117 | 60 / 60 | 16 | 10.3 / 14.1 / 16.3 ms |

Round 20's same run: GPU 10.5 / 12.4 / 13.1 ms, 16 frames over 25 ms. The props, rings and three point lights cost nothing visible.
Placement takes 5-30 ms at battle start (once). Note: `-noplaces` also turns off the Act III bonus (round 20's XP), so the
no-places run ended at level 15 against 20.

### Shots
- Layout pictures (top-down, rendered by the autotest at 0:00; white = start, yellow = urns, blue = shrine circles, red =
  Reliquary camp, purple = altar): `four2_explore/places_map_Cold_Harrow.png`, `places_map_Blackfen.png`,
  `places_map_Graven_Hollow.png`, `places_map_Redwater_Ford.png`, `fps_places/places_map_Marrowgate.png`.
- In play (the explore bot on arrival): `four2_explore/07p_<province>_<place>.png` (Reliquary, its piece, altar, shrines).
- The first layout run (`quick_explore/`) had the Reliquary in Cold Harrow's NE corner; the final layout has it NW
  (the shrine rules changed the seeded picks; same seed, so it stays put from now on).

## 8. Open points for the owner / lead
1. Deeper provinces end at level 16-21 (plain 16-19, explore 18-21): kill XP grows with the crowd, as before this round.
   The Act III dial (`-act3xp`) cannot bring a deep battle to 13-14 without starving map 1. Say if deeper battles should taper.
2. The Reaping pays 7-14 Grave-iron a battle at the brief's 1 per 60 (the last minute is 430-880 kills). 1 per 100-150 gives the brief's "about 5".
3. The Reliquary opens before 2:00 on deeper provinces (1:03-1:19 for a level-6+ hero); fine on Cold Harrow (2:23-2:38).
4. The guard call and the "Pact of the Due" both add a rarity step (the explore bot took both once: +2 possible). Tier 1's
   vault can then pay Lordly. Cap at +1 if that is too generous.
5. True marches (`ProvinceView.battle == "March"`) get no places this round (option C, round 22); every province fought
   today is a hold, including the march scenes.
6. Urns break on a resolved swing within 2.9 m in front, or by walking into them. Skills (zones, projectiles) do not break them.
7. The camp's bodies can be hit from range while asleep (auto-fire skills target the nearest enemy); a hit wakes the camp.

## 9. Lead's defaults (2026-11-21), applied and checked

- **The Reaping: 1 Grave-iron per 120 kills** (`Reaping.KillsPerIron`). Check: 573 and 497 kills paid 4 each.
- **Rarity cap:** the guard call and the Pact of the Due add +1 in all on tier 1 and +2 from tier 2 (`FieldPlaces.RarityCap`,
  applied in GM `StepUp`). A choice that would pass the cap is not offered: on tier 1, after the Pact of the Due, the
  guard is not offered, and the other way round. Check (`check_t1`, `check_t2`, Cold Harrow seed 1, explore):
  - tier 1: Pact of Blood taken, guard offered and declined (health), step +0, vault Worn;
  - tier 2 (`-geartier 2`): guard called, step +1, vault piece Tempered.
- No XP taper for deeper provinces, Reliquary timing kept, no places on true marches (unchanged).
- **The Reliquary chest** goes through Core B's `Battle.LootChest(...)`: open, drop, auto-pickup to the hero, fade. There is
  no walk-over and no own `chest_open`. This was already switched before the first report. The explore bot no longer walks
  to the landing spot either. Check: both runs logged "Reliquary: Hexbinder Wraps -> worn" about 2 s after the open, with
  no walk.
- **For UI:** `GMBattleHud.RefreshReaping` throws a NullReferenceException every frame while `ReapingActive` (40 errors in
  each check run): `reapingPlate` is null in the current player, because the HUD prefab is not rebuilt yet, and line 300
  casts it unguarded. Add `if (!reapingPlate) return;` or rebuild the HUD. Core C's own code logged no errors.

## 10. VFX's place effects wired (docs/vfx_state_r21.md, "Places on the field")

- `shrine_dark`: held at each shrine spot from 0:00 (facing the camera's flat forward), in place of the line ring; stopped
  (linger 0) when the shrine wakes, then Battle plays `shrine_circle` as before.
- `altar_wake` as before, then `altar_awake` held until a pact is made (stopped, linger 0). It replaces the red line ring
  and point light; those stay only if the key is missing.
- Pact effect: `altar_pact_due` for the Pact of the Due, else `altar_pact`.
- `reliquary_guard` at the chest when the camp is placed; stopped with linger 1.5 s when the camp wakes.
- `urn_break` unchanged.
- The Reliquary's braziers: 0.66 m tall (was 1.1) and set 0.6 m back, so they no longer hide the chest and the mist.
- The keys reach the player only through `GMCoreBuild.Generate` (the core library). New `GMR21C.PlayerR21cFull`
  (Prepare + Generate + build into Builds/Player_r21c). Core A's final build runs Generate anyway.
