# Gravemarch: March step plan (step 4)

_Written 2026-12-08 from `docs/BUILD_DESIGN.md` (approved 7 Dec), sections 3.2, 4, 5 and 6, and the step 4 list in
`docs/plan/plan.json`. Plan only: nothing is built until you say go._

**Done when:** a full march in the player build plays the new way. Its pieces:
- elite battles you choose on the map, each giving a named rune;
- Lords who join the horde on the last wave and give one rune, 3 Domain points and their Sigil;
- 8 runes that each change how you play, kept between marches;
- a reward screen after every battle (Domain ladder, "where does the rune go", new looks shown big);
- looks at 1, 5 and 12 Lord wins, picked on the hero screen;
- the Storm tier after the Regent;
- more enemy weapons, with fire on captains and elites;
- battles 2 to 4 retuned.

Who does what:
- Fable writes the design brief.
- Codex writes the code in four lanes.
- I check every result in the player before it reaches you.
- You make the taste calls: effect and icon picks, the Lord test, and playing it.

## What exists today (checked in code, 8 Dec)

- Lords fight a **duel** (`DuelDirector` in `Battle.cs`, `BattleArena.cs`, `MarchWaves.cs`).
- A Lord win grants two graded runes.
- The 12 old runes are one stat in three sizes.
- Runes are socketed without asking.
- Look milestones are `{ 1, 3, 5 }` (`KnightLooks.cs`).
- There is **no reward screen**: a one-line plate shows after each battle. The design was approved in step 1 (section
  3.2) but never built, so it is built here. The rune choice and the look reward both live on it.
- The save is version 7 (Knight forks).

## Step A: the march design brief (Fable, docs only, under an hour)

`docs/briefs/march_design.md`, the brief every lane codes against:

- **Elite and Lord battles.** Wave tables for both, the Captain per land (model, name, guard), health start values and
  the last-wave XP rule (section 5.3).
- **The 8 runes.** For each: its hook (roll, stand still, first hit, flask, Sigil, low life, hit taken, XP pickup),
  its numbers, the in-game sentence, and candidate owned effects and icons (checked to exist).
- **The reward screen.** Layout from section 3.2 with the owned Synty INTERFACE Dark Fantasy art. Order: Domain ladder,
  then the rune choice, then the look row last and largest.
- **Storm.** Values, the rain and lightning per arena, the cold weapon edge.
- **Enemy weapons.** Per enemy type and hold, from the owned packs; which type per Domain gets an effect; fire on
  captains and elites.
- **Retune targets for battles 2 to 4.** From measured runs (enemies near the hero, idle time, time to death of a
  fresh level-1 hero), not from guesses. Redwater Gate first.
- **One save list.** The fields every lane may add, so only one lane edits the save.

**Contact sheets rendered at the start.** You pick from them while the lanes build:
- rune effects;
- rune icons (8, different in shape, not only colour);
- enemy weapons in hand, with close-ups so the grips are right;
- fire on captain weapons;
- the Storm sky on two arenas.

## Step B: four lanes at once (Codex)

| Lane | Builds | Owns |
|---|---|---|
| 1. Battles | Elite battles on the map (the two rune territories become elite battles, with the spoils shown on the map). The "named foe joins the last wave, battle ends when he dies" rule for elites and Lords. Lord battles get a third wave and give 3 points, his rune and his Sigil. The duel stays until the Lord test passes. Then the retune of battles 2 to 4. | `MarchDeal`, `MarchWaves`, `MarchRun`, `Battle.cs` |
| 2. Runes | The 8 runes with their hooks and effects. Old runes, grades and chest text deleted. Pouch and sockets kept between marches. RUNES page text. Save v8 (fresh start, old files renamed). | `Core/Runes/*`, `GMRunesScreen*`, the save file |
| 3. Reward screen and looks | The new reward screen after every battle: Domain ladder and next bonus, "where does the rune go", and the look row (old next to new, Wear it now / Keep my look). Looks at 1, 5 and 12 Lord wins. Hero screen: owned looks to pick, locked looks with "Defeat 5 Lords (3 so far)", and the Night / Storm picker. | `GMMarchMap` reward code, `KnightLooks`, `GMHeroSelectScreen` |
| 4. Storm and enemy weapons | Storm tier behind a Regent win: × 1.6 health, × 1.3 damage, an elite battle on every three-territory line, a captain in every last wave, rain and darker sky, the cold weapon edge. Enemy weapons: 2 or 3 per enemy type, Domain effects on one type per field, fire on captains and elites. | `Gear.cs` tier, `Progression`, enemy weapon setup |

Rules for the lanes:
- All four lanes work in the main project at the same time (no project copies: your one-sandbox rule). This is safe
  because each lane owns different files and checks with a compile only; one Unity run at the end.
- Shared files have one owner each (above). The others hook in through what the owner lane defines.

## Step C: proof, the Lord test, your play, the final build

1. Lanes merged.
2. One sandbox exe that opens straight on the march, and one player build.
3. Bot marches on Night and Storm. I measure:
   - elite battles taken;
   - runes won;
   - Lord fight length;
   - fps with a full crowd;
   - time to death of a fresh hero on Redwater Gate;
   - errors.
4. Full-res hand close-ups of every new enemy weapon.
5. **The Lord test (section 5.3), which you judge:**
   - you spot the Lord at once in shots with 60+ foes;
   - he dies 45 to 90 s after he enters;
   - no unfair deaths;
   - 60 fps;
   - you say it is better than the duel.

   If it passes, the duel code is deleted. If it fails, Lords keep the duel and only elite battles use the new rule.
6. **You play:** an elite battle, a Lord, the rune choice, a look reward, then Storm.
7. Fixes from your notes, merge, player build to Build\ (Build_previous\ kept). Proof shots deleted after your review.

## Your checkpoints

1. Say go.
2. Pick from the contact sheets (during step B).
3. The Lord test, and playing the sandbox exe (step C).
4. Play the final build.

## One conflict in the design doc (flag, not a question)

Section 8.1 says "Runes cleared at march start". Section 4.2 has your 7 Dec decision: **runes are kept between
marches**. The plan follows your decision; lane 2 deletes the clear-at-start path.

## Size

These estimates come from measured rounds: one Codex round takes 20 to 60 minutes.

| Step | Work | Rounds |
|---|---|---|
| A | Fable, under an hour | n/a |
| B | Four lanes in parallel | 3 to 4 |
| C | The merge and proof, plus the fixes your notes bring (the Knight step needed several effect passes after its lanes) | 2 to 3 |

Total: about 6 to 8 rounds, plus your reviews. This step is bigger than the Knight step: three new screens or screen
parts, eight new runes and a new battle rule.

**Risks:**
- The Lord test can fail, which keeps the duel.
- The retune depends on lane 1's new waves, so it comes last in that lane.
- Enemy weapons can come back with wrong grips and need a pass.

## Integration pass

The four lanes now share the rune spoils flight, named-foe and projectile tell reporting, reward-screen input for march bots, and per-hero look saves that preserve the Continue slot. The Red Pact HUD shows Sigil readiness and low life, and the conquest legend drops the vault rune promise. Ordinary demon troops keep their weapon swaps, while captains and elites retain their fire and rank trim. The Knight and Sorcerer use pooled orange-gold fire from the owned Real Fire prefab for the Red Pact and Open Wound sockets, including the RUNES preview, with a larger flame when both Blood runes are socketed. Hex keeps its violet glow.
