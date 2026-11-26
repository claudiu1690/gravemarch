# Core A state, round 29: the owner's review, part 1 (2026-11-24)

Brief: `docs/briefs/r29_round.md` (Core A section); the owner's words are in `docs/briefs/r29_owner_review.md`.
Test player: `Builds/Player_r29_corea` (`GMCoreBuild.PlayerR29Test` / `PlayerR29Quick`). **`Build/` is not touched**;
it is still r28 (2026-11-24 11:09) and waits for the lead's go.

## 1. The Arena from four directions (`BattleArena.StartWave`)
- Every wave, both factions, splits its bodies across all four stairs. Bodies go to the sides in turn from a seeded
  starting side, so each side gets an even share and specials are spread too.
- A single elite, captain, Warden or Champion/Tyrant picks its side by the seed.
- The table's "far", "all" and "line:N" placements become the same placement at each body's own side. A line becomes
  a line across that side's stair.
- Each side streams its bodies 0.14 s apart. The wave cue (VFX) plays on every stair used.
- The log line per wave gives the split, for example `by stair 28/28/28/28`.
- `-oldarena` gives back round 28's Arena (the table's stairs, pop-in spawns, no portal) for comparison.

## 2. More enemies per wave
- `Battle.ArenaHordeMul = 1.6f` is one constant that multiplies the table's horde counts.
- Elites, captains, the Warden, the Champion and the Tyrant are not multiplied.
- Armoured soldiers, fiends, gargoyles and the other heavy horde are multiplied.
- `-arenamul X` overrides it for tests.
- The XP budget per wave is unchanged, so the levels follow the same table. Each body is worth less.
- Example: wave 9 is now 112 bodies (28 per side), held to the 110 crowd cap.

## 3. Spawns like other battles, and the demon portal
- Every Arena body now enters with its faction's spawn: undead rise out of the grave crack, demons step out of the flame
  rift. Both are the existing code in `Horde.Spawn` (RiseStyle 1 / 2, 0.8 s tell, untargetable while rising). There are
  no more instant pop-ins.
- **Portal:**
  - When one side of a demon wave gets **15 or more** horde bodies (`Battle.PortalAt`), Core calls VFX's
    `Gravemarch.FX.GMFxPortal.Open(stair top, into the terrace, hold)`.
  - The hold is 2.9 s: a 2 s stream plus 0.9 s for the last body to step out.
  - The bodies on that side come out of the ring at the stair top, starting 1 s after the call (`GMFxPortal.OpenTime`)
    and spread evenly over 2 s.
  - They use the rift reveal (hidden, then stepping 1 m forward) with no rift of their own (`Horde.NoRiseFx`).
  - A body held back by the crowd cap until after the portal shuts comes up in its own rift instead.
- With 1.6x, portals open on Cinder waves 5 (16 a side), 9 (28) and 12 (21–22), on all four stairs.
- `Battle.ArenaPortal` (an Action) is also invoked for anyone listening. The autotest uses it for its portal shots.
- VFX's file `FX/Runtime/GMFxPortal.cs` was not edited.

## 4. Hits no longer cancel every attack (all battles; `Enemy.React`)
- **Ordinary hits never cancel a wind-up.** An ordinary hit is any hit not flagged as a stagger, plus the hero's own
  weapon blow (light, chain and heavy swing, and the mace's ring), marked with `Skills.WeaponBlow`.
- **Unflinching** (`Enemy.Unflinching`): bosses, lords, the Champion/Tyrant, elites, captains (Oath-bearers are
  captains), the Warden and brutes (ids brute, fiend, gargoyle, behemoth).
  - No flinch at all from ordinary hits; the old poise build-up is gone.
  - An explicit stagger (a skill or effect flagged `stagger`: Cleave, shockwaves, ward bursts...) staggers them for
    0.45 s and breaks the attack. Then they are immune for 4 s (`Enemy.StaggerImmune`).
  - Iron's Dominion "Unbroken Line" ("Your strikes also stagger elites and break their attacks") counts the hero's
    weapon strikes and staggering hits as before (not bosses), under the same 4 s limit.
- **Horde bodies:**
  - They flinch only when not winding up an attack, and at most once per 1.5 s (`Enemy.HordeFlinchGap`).
  - An explicit stagger may still break a horde wind-up, also at most once per 1.5 s.
  - The mace's stop (`Enemy.Stagger`) is the weapon's ordinary blow: never on a wind-up, at most once per 1.5 s, and
    never on the unflinching. The mace's +15% damage now also applies to brutes.
- An enraged pursuer is still never knocked out of its swing.
- `-oldflinch` restores round 28's rules (the "before" in the duel test).

## Files changed (all Core A unless noted)
- `Enemy.cs`: React, Unflinching, the duel counters, OldFlinch, Stagger gate.
- `Skills.cs`: WeaponBlow; the mace's special list.
- `Hero.cs`: WeaponBlow around the swings; the landed counter in TakeHit.
- `Horde.cs`: attack counters; NoRiseFx.
- `BattleArena.cs`: four sides, 1.6x, rise spawns, the portal call.
- `AutoPilot.cs`: the high view, spawn and portal shots; the Arena wall-clock limit is raised to 1500 s, because the
  bigger waves ran past the old 11 min.
- `ClipCapture.cs`: `-clipset duel`.
- `Editor/GMCoreBuild.cs`: PlayerR29Test / PlayerR29Quick.
- Shared code was **called**, not edited: VFX's `GMFxPortal` (as agreed through the lead).

## Results (player `Builds/Player_r29_corea`, 1600x900 windowed, vsync; 0 exceptions in every log)
All shots are in `docs/shots/round29/corea/`. I checked the contact sheets myself.

### Duel test (`-clips <dir> -clipset duel`, `run4/`)
- The hero is at level 12, stands still and swings without stop, with Marshal's Cleave owned.
- Each foe fights for 45 s, with 200x health and almost no damage.
- "Before" is `-oldflinch` (round 28's rules).

| Foe | Before: started / reached the blow / landed | After: started / reached / landed | Wind-ups broken before / after |
|---|---|---|---|
| Bone Captain | 55 / 0 / **0** | 18 / 12 / **12** | 54 / 6 |
| The Lord of Cold Harrow | 17 / 15 / 11 | 18 / 18 / 14 | 2 / 0 |
| The Pale Regent | 16 / 10 / 10 | 15 / 9 / 9 | 5 / 6 |

- In round 28, the captain never landed a blow under constant hits: all 54 wind-ups were broken. Now he lands about two
  of every three.
- The Lord and the Regent were already landing most blows: their poise (900 / 400) was seldom crossed by a lone hero.
- What still breaks wind-ups now is only Cleave's explicit stagger: 9 in 45 s, one per 4.45 s, as the 4 s rule allows.
- A level-1 hero (run2) shows the same pattern. The captain landed 10 before and 10 after, but before, 32 of his 42
  wind-ups were broken and restarted.
- Shots of a blow landing while the hero swings: `run4/duel_sheet.png`, and `run4/duel_after/*_landed_*.png`.

### The Arena (seed 1 unless noted; `run3/`)
| Run | Result | Time | Level | fps avg / 1% low | Damage taken | Flasks |
|---|---|---|---|---|---|---|
| Rimewatch (Pale), 1.6x | won | 7:19 | 16 | 165 / 160 | 1113 | 10 |
| The Cinder Seat, 1.6x | won | 11:54 | 16 | 165 / 165 | 1505 | 3 |
| The Cinder Seat, seed 2 | won | 10:44 | 16 | 165 / 160 * | 1461 | 3 |
| The Cinder Seat, seed 3 | won | 12:31 | 16 | 165 / 161 * | 5927 | 9 |
| Round 27, for comparison: Pale / Cinder | won / won | 5:28 / 7:33 | 15 / 16 | | 418 / 111 | 4 / 0 |

\* Two players ran at once.

- The display runs at 165 Hz with vsync, so both fps checks (60 average, 50 1% low) hold with a wide margin at 1.6x.
  The lead asked for the highest multiplier that holds fps; 1.6 holds, so I did not try a lower one.
- **Harder but winnable:** five Cinder runs at 1.6x so far.
  - Won 3 times (run3: seeds 1, 2, 3).
  - Run1 seed 1 reached wave 20 at level 15, but the old 11-minute autotest limit cut it off. That limit is now 25 min.
  - Run2 seed 1 died in wave 13 at level 10 (2569 damage taken, 4 flasks).
  - Seed 1 is not fully repeatable; the two seed-1 runs played out differently.
  - Many Cinder waves now run to the 45 s timer instead of being cleared, and the Arena takes 11–12 min, not 7–8.
- High views (the HUD hidden for that one frame), waves 1, 6 and 12 for each faction: `run3/arena_high_sheet.png`.
  - Bodies come up all four stairs.
  - Cinder wave 12 shows three portals open.
  - More shots: `run3/arena_*/29_arena_high_wave_NN_{a,b}.png` (waves 1, 5, 6, 9, 12).
- Spawns and the portal: `run3/spawn_portal_sheet.png`.
  - VFX's portal at the far stair top on Cinder wave 5 (16 demons): opening, demons coming through, closing.
  - The Pale grave rise and the Cinder flame rift at a side stair (waves 1 and 6).
  - Files: `run3/arena_cinder/29_portal_1_*.png` and `29_spawn_wave_*`.

### The Hold still plays fair (Cold Harrow, seed 1; `run1/hold_coldharrow`)
| Round | Result | Time | Level | Damage taken | Flasks | Lowest health | Top damage sources |
|---|---|---|---|---|---|---|---|
| 27 | won | 6:06 | 15 | 263 | 3 | 38 % | bolt 541, skeleton 165, elite slam 68 |
| 29 | won | 6:06 | 14 | 600 | 6 | 30 % | bolt 383, elite slam 352, skeleton 300, brute 73 |

The Hold is still won at the same time. The hero now takes more hits, mostly the elite's slam and skeletons finishing
their swings, and drinks 3 more flasks. That is the intended effect: blows land.

## Not done / notes
- The Arena at 1.6x lasts 11–12 min for Cinder (was 7–8). If that is too long, a 1.3–1.4 multiplier or a shorter
  45 s timer would bring it back. That is the lead's or owner's call; nothing was changed.
- Only Cinder waves 5, 9 and 12 reach 15 a side, so they are the only portal waves. With all four sides at once there
  are four portals together.
- The portal shots are taken at the first portal of a run; four open at once on a big wave.
- The duel shots are taken from a still side camera; graveyard props partly cover the foreground.

## Final build (lead's GO, 2026-11-24)
- Built with `GMCoreBuild.PlayerR29Final` (new): the same steps as r28's final, GM_DEBUG on, VFX's `GMFxPortal` included,
  `ArenaHordeMul` 1.6. Log `docs/core_r29_final_build.log`: Succeeded, 1933.7 MB, 0 errors.
- No Gravemarch.exe was running from either folder. Build/ (r28) was mirrored into Build_previous/ first (robocopy
  exit 1 = copied).
- **Build/**: Assembly-CSharp 2026-11-24 14:30:57 (contains GMFxPortal and DebugPanel).
- **Build_previous/**: r28, Assembly-CSharp 2026-11-24 11:09:44.
- **Smoke test from `Build/Gravemarch.exe`** (`-autotest`, seed 1, `docs/shots/round29/corea/final_build/`). The
  autotest never writes a save. **0 exceptions** in all 3 logs.

| Run | Result | Time | Level | Notes |
|---|---|---|---|---|
| The Cinder Seat Arena | won (ran to wave 20) | 11:57 | 16 | Wave 5 brought 16 demons a side through four portals (stairs 0–3). Every wave split across four stairs |
| Cold Harrow Hold | won | 6:06 | 12 | 9 flasks, 827 damage taken |
| The Pale Regent | won | 5:47 | 13 | 3 banners broken |

- **The owner's save:** `gravemarch_save.json` in LocalLow changed at 14:35, during the smoke test, but not because of
  it.
  - My runs log to `-logFile` and never save.
  - The game's own `Player.log` (14:42) shows a normal session in `Build/` played on the Pale Regent.
  - The debug panel's backup `gravemarch_save.json.bak_20261124_143245` sits beside the save. That means someone used
    "Unlock in the save" in the new Build/ at 14:32 and then played. The backup is there to restore from.
