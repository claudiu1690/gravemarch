# Core C state, round 22: the owner's review of the places

Owner's notes (2026-11-21), via the lead:
- (2) "remove the urns";
- (8) "remove shrines that are not currently active.. it's very confusing".

Round 21 is in `docs/core_c_state_r21.md`. Test player: `Builds/Player_r21c` (`GMR21C.PlayerR21cFull`: Prepare + core library
+ build). Shots and reports: `docs/shots/round22/core_c/`. Status: **done**. Core A does the final build.

## 1. The urns are gone

- No urn props, no XP, no flask or Grave-iron from urns, no `PlaceEvent` text, nothing in `GameState.Places` (kind "urn"
  never appears).
- `GameState.UrnsBroken` / `UrnsTotal` and `RunResult.urnsBroken` / `urnsTotal` stay 0, and there is no "Urns" end-screen line.
- The explore bot no longer looks for urns.
- The urn code is deleted from `FieldPlaces.cs` (placement, break, publish, results, autotest lines). The `urns` /
  `urnsBroken` prop lists in `GMFieldPlaces.asset` are now unused.
- **Their XP moved to the Reliquary:** 150 -> **630** (150 + the urns' 480), so working the field keeps its lead.

## 2. A shrine is invisible until it wakes

- Nothing is drawn at a shrine spot before it wakes: no `shrine_dark`, no line ring.
- A shrine is in `GameState.Places` **only while it is open** (state "open", `edge` true). Before that, and after it is
  taken or fades, it is not in the list, so the UI draws nothing for it.
- The spots stay fixed internally (Shrine A wakes at 1:45, Shrine B at 4:30), and Battle plays `shrine_circle` at the spot when it wakes, as before.
- The explore bot no longer walks to a spot before it wakes (it could not know). Both bots head for an open shrine.
- **For UI:** no data change is needed. `GMPlaceMarkers` already draws only entries with `edge` true, and dark shrines and
  urns no longer arrive, so its "dark" dimming and its urn icon are dead code you can drop.
  - The HUD's timer bar still says "A shrine in 0:26" before a wake. That comes from the round-17 event list
    (`GameState.EventTimes` / `EventNames`), not from a place. Say if the owner wants it gone too.
  - The active shrine also sets `ObjectivePoint` (round 17), as before.

## 3. Proof in the player (Cold Harrow, `docs/shots/round22/core_c/`)

The autotest takes these on its own (FieldPlaces.ProofShots, autotest only):

| Shot | What it shows |
|---|---|
| `s1_explore/r22_Cold_Harrow_field_0030.png` | the game at 0:30: no urns, no shrine mark; markers only for the Reliquary |
| `s1_explore/r22_Cold_Harrow_shrine1_spot_0030.png` | a close render of Shrine A's spot at 0:30: plain ground, nothing on it |
| `s1_explore/r22_Cold_Harrow_shrine1_spot_active.png` | the same view 1.5 s after it wakes: VFX's gold `shrine_circle` |
| `s1_explore/r22_Cold_Harrow_shrine1_active_hud.png` | the game as the shrine wakes, on screen: its marker over it, "Shrine: 0 / 25 kills" |
| `s1_plain/r22_Cold_Harrow_shrine2_active_hud.png` | Shrine B awake 49 m away: its **edge arrow** "Shrine 49 m"; nothing for the finished Shrine A |
| `*_b/r22_*_offscreen_arrow.png` | (final build) the first frame each open shrine is off screen |

The log line at 0:30 in every run reads: `places listed 2 (reliquary:guarded, altar:dormant)`, so no shrine and no urn is in the
list. At each wake: `listed True, edge True`.

## 4. Levels (Cold Harrow, one battle; plain = ignores places, explore = `-field explore`)

| | Seed 1 | Seed 3 |
|---|---|---|
| Plain (no urns) | **13** (3,614 XP) | **14** (3,814 XP) |
| Explore, no urns, Reliquary 150 | 16 (4,785) | 15 (4,716) |
| Explore, no urns, **Reliquary 630** (final) | **17** (5,470) | **17** (5,711) |

Round 21 with urns: plain 14 / 14, explore 16 / 17. 0 errors in every run. All runs won.

## 5. Final check (Reliquary 630, `s1_explore_b`, `s3_explore_b`)

- Levels: **standing still 13-14, working the field 17** (targets 13-14 / 16-18). Explore XP: kills 4,080 / 4,321, Reliquary 630,
  blood pact 760, the guard's elites 0 / 270. The Reliquary opened at 2:58 / 3:07. 0 errors, both won.
- The plain runs (13 / 14) were taken on the previous build, which differed only in the Reliquary XP. The plain bot never
  opens the Reliquary on Cold Harrow, so their levels hold.
- Proof logs on the final build:
  - 0:30: `places listed 2 (reliquary:guarded, altar:dormant)`;
  - Shrine B: `open and off screen at 270 s, 39 m, edge True`.
- `s1_explore_b/r22_Cold_Harrow_shrine2_offscreen_arrow.png` shows the arrow "Shrine 39 m" at the screen edge, and no
  marker for the finished Shrine A.
- Code: `FieldPlaces.cs` (urns removed, shrine listing, proof shots, `ReliquaryXp` 630) and the PlaceView doc in
  `GameContract.cs` (comment only). No other file changed this round.
