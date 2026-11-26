# Core A state, round 35: integrate, fixes, proofs (2026-11-26)

Brief: `docs/briefs/r35_corea.md`. Test player: `Builds/Player_r35_test` (GM_DEBUG). **`Build/` and `Build_previous/` not
touched**; no Gravemarch.exe ran from either during this work. Every test run used a save under `Builds/testsave_r35/<run>`
or `docs/shots/round35/corea/ending/save_*` (never LocalLow), one exe at a time, all exited on their own (one fps batch I
stopped myself, see Frame rate). Shots and logs: `docs/shots/round35/corea/`. Runners there: `run_r35.ps1`
(`<name> <w> <h> <args>`), `run_smoke.ps1`, `run_fps.ps1`, `run_looks.ps1`, `run_ending.ps1`; sheets `mk.py`, `endsheet.py`.

## 1. Integrate
- `GMCoreBuildR35.Integrate` (new `Core/Editor/GMCoreBuildR35.cs`): `RegentEndingSetup.Install` (ten cues), `R35Looks.Apply`
  (all six looks: one skin, one material, seat check OK; Legionary axe 36.3 deg from edge-first at contact), the audit
  **`GMAudio check OK | 78 cues | 131 imported WAVs | 5 mixer groups`**, texture caps, scene check. Log `docs/core_r35_integrate.log`.
- Build list: 12 World scenes (all 10 battlefields, Title_WightGate, Conquest_Harrowmark_Wide) + Boot + 2 stand-ins; none missing.
- Build `GMCoreBuildR35.FordAndPlayer` (Ford rebuild, then `PlayerR35Test`): **0 errors**, 2534.9 MB (round 34: 1970 MB;
  the two new fields and the scenery pass). Two script-only rebuilds (`PlayerR35Quick`), 0 errors.
  `GMCoreBuild.BuildExe(bool,string)` is now `internal` so the r35 entry can call it. `PlayerR35Final` is written for the go.

## 2. Fixes
a. **Redwater Ford red** (`World/Editor/R35FieldFord.cs`, scene rebuilt with `R35FieldFord.Build`, 0 missing prefabs, marker
   checks passed): the 31 crystal clusters use one dim cold-teal material (`R35_RedwaterFord_ColdShard`); their underlights
   E43446 -> 3E8F8A (range 20 -> 16, intensity 9 -> 6); the red odd arch lights F34745 -> teal 4FA7A0; the water's crystal
   reflections teal; the river wine 390D1C/611929 -> umber/peat 2A1D15/443123, the ford film 582234 -> 4A3626.
   Proof: `smoke_ford/sheet.jpg` (teal shards, brown water), elite/captain shots `high_ford/35_rank_2.png`,
   `smoke_ford/35_rank_2.png`. **Still red on the Ford (not in the brief, not changed):** the crimson Dark Fantasy standards
   at the site and landing, and the hero's own red Blood-skill ring; with those, the captain's red rank mark does not stand
   out much at the site. Lead's call.
b. **DebugPanel.cs**: ten province rows match `Campaign.Fields35` (Blackfen March/Blackfen road, Mirewake Hold/Cold Harrow,
   Redwater March/Redwater Ford, Cinderwick March, Emberford Hold/Cinderwick road, Brandholt and Scorchmoor Hold/Gallows
   Heath, Ironmaw Hold/Vesper Abbey, Sanguine Stair March/Redwater Ford, Cinder Seat Arena/The Cinder Seat); Redwater Ford
   (March) and The Cinder Seat (Arena) added to the field list; the comment now names `Campaign.Fields35` / `Arenas26`.
   Compiled; the panel itself was not opened in a run.
c. **Texture size**: 59 PNGs in `World/Generated/R35Scenery/` capped at 2048 (GateFlame 1024), normal compression (were
   default 4096, high-quality BC7). Editor footprint estimate 1400.6 -> 197.9 MB. The source PNGs on disk are unchanged
   (still 176 MB in the project). `R35SceneryTerrain.cs` applies the same cap if the scenery pass is re-applied. In-play
   shots of all fields show no visible softness in the high camera. Player size did not drop below round 34 (new content).
d. **Ending colour**: cause found. Ours is ember orange, the Court's is teal-green. The map opens with the Keep shown as the
   Court's (by design, `RegentEnding.MapReady` -> `SetOwner(false)`), it turns ours at 1.29 s, then at ~7.8 s the "Court
   light inside the gate" (sphere, point light range 7 and a veil-shader halo, all Court green) painted the Keep green again
   for ~2.5 s: that read as green -> orange -> green. Fixed: the gate window (`RegentEndingWeather.cs`, its light, and the
   `_Court` colours in `RegentEndingVeil.shader`) now burns in our ember, so the Keep turns ours once and stays.
   **Candles**: the eight `Light_Candle` lights are dimmed to 20% (colour, so FireFlicker keeps working) for the map shot and
   ramp back over 12.3-13.8 s; restored on skip, on the end and on destroy (`RegentEnding.cs`).

## 3. Proofs
### Smoke (seed 1, vsync, 1600x900): 10/10 won, 0 exceptions
| Field (province) | Mode | Result | Time | Level | Peak voices |
|---|---|---|---|---|---|
| Cold Harrow (cold_harrow) | Hold, full 6:00 | won (vault) | 6:06 | 14 | 16/24 |
| Gallows Heath (brandholt) | Hold + Lord duel | won | 8:37 | 10 | 16 |
| Vesper Abbey (graven_hollow) | Hold | won | 6:52 | 14 | 17 |
| Blackfen (blackfen) | March | won | 2:00 | 12 | 16 |
| Cinderwick (cinderwick) | March | won | 3:09 | 12 | 16 |
| Rimewatch (hoarfell) | March | won | 2:08 | 12 | 15 |
| Keep Terrace (rimewatch) | Arena, 20 waves | won | 7:45 | 16 | 14 |
| The Pale Keep (pale_keep) | Boss | won, Regent fell, 3/3 banners | 5:11 | 13 | 17 |
| **Redwater Ford** (redwater) | March | won | 2:55 | 12 | 13 |
| **The Cinder Seat** (cinder_seat) | Arena, 20 waves | won (4 stairs, 6 archer spots, 6 graves) | 13:02 | 16 | 17 |
Each run's sound log names the scene it loaded. Reports: `smoke_<field>/report.txt`.

### Frame rate (`-hordefill 300`, hero untouchable, `-quitat 200`, uncapped)
The display presents at 60 with vsync on although it reports 165 Hz (every vsync run averaged exactly 60), so these runs are
uncapped. A/B on the same machine: round 34's test player, same Cold Harrow run: **118 avg / 36 1% low** (r35: 127 / 31): no regression.
| Field | avg fps | 1% low | worst frame (100+ alive) | GPU avg |
|---|---|---|---|---|
| Cold Harrow | 127 | 31 | 4 fps single hitch at 2:24, 294 alive | 5.1 ms |
| Vesper Abbey | 142 | 37 | 4 fps at 0:30 | 3.0 ms |
| Cinderwick (March) | 225 | 131 | 78 | 1.9 ms |
| Redwater Ford (March) | 216 | 132 | 75 | 1.9 ms |
| The Cinder Seat (Arena) | 227 | 140 | 93 | 2.0 ms |

### Enemy looks in real waves (`AutoPilotR35.cs`: `-looksshots`, `-spawnbig`)
- Keep Terrace Arena: Grave Guard (mace in grip, rusted helmet), Grave Ranger (umber hood/cape, bow), hit flash
  (`looks_keepterrace/35_look_grave_guard_2_fade.png`), death fades. Sheet `looks_keepterrace/sheet_looks.jpg`.
- Cinder Seat Arena: Cinder Legionary (axe in grip, edge leading: `looks_cinderseat/35_look_cinder_legionary_2_a.png`),
  flash/fade. Sheet `looks_cinderseat/sheet_looks.jpg`.
- **Cinder Hurler never spawns in the Cinder Seat Arena** (0 in all 20 waves; the Host Arena has no ranged slot). Proven on
  the Ford March instead: `looks_hurler/sheet_looks.jpg` (hornless hood, empty hands, flash `_2_flash`, fades).
- Tomb-bearer / Slag Golem: no wave slot (not added). There was no debug spawn, so `-spawnbig` (test flag) spawns one Arena
  big brute at 0:12: both spawn, fight, flash and fade (`35_spawnbig_*`, `35_look_tombbearer_*`, `35_look_slag_golem_*`).

### Ending (`ending/`)
- zoom and rain both reach the map, Keep held, boss paid, three choices; 0 exceptions. Sheets `ending/sheet_zoom_00..03.jpg`,
  `ending/sheet_rain_00..04.jpg`; logs `save_zoom/ending/ending_log.txt`, `save_rain/...`.
- Skip `-endingskip 2.25`: accepted at 2.252, choice on screen at 2.9 s (`sheet_skip_00.jpg`).
- Second Regent kill on the same save folder (`zoom2`): plays and settles again, three choices, no exception.
- Quit mid-cinematic (graceful close at 6.45 s, map shot running): Continue -> result with the same three offers once;
  keeping g3 -> receipt cleared, g3 in the gear file once (plus its worn slot); second Continue -> map, no offers, nothing
  paid twice (`continue1/continue_log.txt`, `continue2/continue_log.txt`).

### Sound (Cold Harrow 6:00 Hold, `smoke_coldharrow/sound/`)
Peak 16/24 voices, `music.Battle` 1 start, swing 455 / swing.heavy 100 / hit.bone 417 / hit.heavy 90 plays (the bank holds
only the new takes), 0 errors. Not listened to (no ears here): loop wraps, sword weight and the duck need the owner's ear.

### Round 34 leftovers: not done (time).

## Open
1. Ford: crimson standards and the Blood ring keep red around the captain (above).
2. Hurler absent from the Host Arena waves (design).
3. Vsync at 60 on this display; fps comparisons need uncapped runs.
4. Player is 2.5 GB.

## Final build (lead's GO, 2026-11-26)
- Before: no Gravemarch.exe running, no Unity with this project open. Build/ held round 34 (Assembly-CSharp 2026-11-25 20:42:31).
- `GMCoreBuildR35.PlayerR35Final` (audit, scene check, GMR21C, item renders, gear looks, Generate, type check, UI prefab
  check, GM_DEBUG on). Its KeepPrevious mirrored Build/ -> Build_previous/ (robocopy /MIR, exit 1 = copied) at 03:47 before
  writing. Log `docs/core_r35_final_build.log`: `GMAudio check OK | 78 cues | 131 imported WAVs | 5 mixer groups`; player
  **Succeeded, 2533.2 MB, 0 errors**; build took about 3 minutes.
- **Build/**: Assembly-CSharp **2026-11-26 03:48:40** (round 35), exe + Gravemarch_Data present, 4055 MB on disk.
  **Build_previous/**: Assembly-CSharp **2026-11-25 20:42:31** (round 34), exe + Gravemarch_Data present, 3492 MB on disk
  (folder sizes include Unity's BackUpThisFolder folder).
- Smoke from `Build/Gravemarch.exe`, seed 1, 1600x900, saves `Builds/testsave_r35final/<run>` (`docs/shots/round35/final_build/run_final.ps1`):

| Run | Result | Level | Peak voices | Exceptions |
|---|---|---|---|---|
| Cold Harrow Hold (Battle_ColdHarrow) | won, 6:06 | 15 | 17/24 | 0 |
| Redwater Ford March (Battle_RedwaterFord) | won, 3:16 | 12 | 15/24 | 0 |
| The Pale Keep (Battle_PaleKeep) | won, the Regent fell, 4:56 | 13 | 17/24 | 0 |
| Regent ending, zoom (`-endingtest zoom`) | Keep held, boss paid, three choices; flip at 6.56 s, ember gate, candles back at the end | - | - | 0 |
  Sheets: `final_build/final_sheet.jpg`, `final_build/sheet_ending_zoom_00..01.jpg`. All exes exited; none running.
