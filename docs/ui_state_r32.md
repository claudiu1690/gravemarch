# UI state, round 32 (The Rounds on Core A's real data)

Brief: docs/briefs/r32_round.md ("UI"); spec docs/briefs/r31_rounds_spec.md section 5; Core A's data: docs/core_state_r32.md.

**Proof player:** `Builds/Player_r32_ui` (GMUIBuild.PlayerR32UI, from the current code; never Build/).

**Runs:**
- One at a time with `docs/shots/round32/ui/run_r32ui.sh <name> <args>`: 1920x1080 windowed, autotest, `-uirounds`.
- Each run has its own `-savedir` under Builds/testsave_ui/.
- Every shot below was checked by eye. Each run folder holds `ui_levelups.txt`, the timeline of every GroundLit with the line that was on screen.

| Run (folder) | Field (province) | Result |
|---|---|---|
| coldharrow/ | Cold Harrow (Cold Harrow, Treasure, no Lord) | won 6:06, level 15, Grounds 5 / 6 |
| blackfen_gallows/ | Gallows Heath (Blackfen, Elite) | won 6:39, level 17, Grounds 7 / 7 |
| gravenhollow_vesper/ | Vesper Abbey (Graven Hollow, Lord) | won 6:52, level 17, Grounds 7 / 7; the Lord came in at the gate |
| coldharrow_stand/ | Cold Harrow, `-roundsbot stand` | won, level 13, Grounds 2 / 6: all three "ignored" lines |

`coldharrow_first/` is a run on an earlier build: shrine 1's line was lost, and the objective diamond showed. It is kept only as the "before".

## What was checked
**The opening line.** It is Core's opening banner subtitle, and it matches the spec on every field:
- Cold Harrow and Blackfen (no Lord): "Hold the field for six minutes. Fight at the lit ground."
- Graven Hollow (Lord): "Hold the field until the Lord comes. Fight at the lit ground."
- Shots: */rounds_opening_line.png.

Cold Harrow does **not** show "until the dead stop rising" in this build. That line is now only the `-norounds` Hold.

The UI no longer adds its own opening line on top of the banner. The "opening" GroundLit event is noted and nothing more.

**Every lit line, on screen (log "rounds_line_<kind>: on screen '...'"; shot rounds_line_<kind>.png):**
- shrine1, captain, reliquary, warden, altar, shrine2, shrine_extra.
- The gate lines:
  - Lordless: "The gate opens soon." / "The gate is open. The last of them come through."
  - Lord: "The gate opens soon. Meet the Lord there." / "The gate is open. The Lord is coming." (gravenhollow_vesper/rounds_line_gate_open.png)
- The ignored lines, in coldharrow_stand/: "The captain comes for you." (1:45), "The Warden comes for you." (2:51), "The elites come for you." (5:15).
- Not seen: "The shrine went dark. Try again." Neither bot fails a shrine (the stand bot never steps in). The code path is the same as the others.
- No "done" lines exist (Core sends none, as agreed).

**Readability.** The plate is textured, with a gold edge and bone text. It is plain and readable over:
- Cold Harrow's greens;
- Gallows Heath's amber sunset (blackfen_gallows/rounds_line_captain.png);
- Vesper Abbey's purple dusk (gravenhollow_vesper/rounds_line_gate_open.png).

**Edge markers, from GameState.Grounds only.** Shots: rounds_markers_<sec>s.png at 0:20, 1:05, 1:30, 2:30, 3:00, 4:00, 4:40, 5:35, 5:52. Each time is logged with every marker's words.
- The main ground's marker is large with its icon, e.g. "Reliquary, 42 m" at the edge with its arrow (coldharrow/rounds_markers_090s.png).
- Others are small, e.g. "Warden, 32 m" beside "Reliquary, 13 m" (blackfen_gallows/rounds_markers_180s.png).
- At 5:35: "Shrine, 33 m" at the edge and "The gate, 46 m" small on screen (coldharrow/rounds_markers_335s.png).

**One arrow per place (the lead's and Core A's note).** Fixes this round:
- **Places markers:** under The Rounds the Places pass draws urns only. The Reliquary's Places marker, which FieldPlaces lists from 0:00, never shows; its ground marker appears when it lights. The log lists those hidden Places entries each time, e.g. "[reliquary guarded, shrine open]".
- **Objective diamond:** the red diamond pointer (GameState.ObjectivePoint, the main ground) is off in a Rounds Hold, because the main ground has its own marker.
  - Before: coldharrow_first/rounds_opening_line.png has it at the right edge.
- **Elite and Warden rank markers:** they no longer get their own edge arrow when they stand within 12 m of a lit ground, or of the unlit Reliquary camp.
  - So the Reliquary elite standing from 0:00 gives no early arrow, which the spec asks for.
  - On screen they still show over the enemy as before.

**Lines at 0:00.** Shrine 1 lights at 0:00, before the battle HUD is on. The GroundLit hook is now static (GMUIRoot.Init), so that line is kept and shown as soon as the HUD is up.
- In the earlier build it was lost.
- Now it is under the banner at 0:01 in every run.

**+25% XP.** The plate "Lit ground: +25% XP" sits above the health bar's right end while NearLitGround (coldharrow/rounds_markers_020s.png).

**End screen.** Core now sends "Grounds N / M" in RunResult.fieldLines. The UI adds its own only if Core's is missing, so it shows once:
- logged as "... Grounds 7 / 7" (blackfen, gravenhollow);
- visible on THE FIELD line in gravenhollow_vesper/rounds_end_screen.png and blackfen_gallows/rounds_end_screen.png.

In each shot the vault picker is fading in over the result, as it does after these wins. Cold Harrow's shot is mostly covered by the vault.

**Province card, Hold:** "Hold: fight at the lit ground. Finish it and the next one lights." (*/rounds_card_*.png).

## For the lead and Core A (not UI)
- **Doubled texts.** Several grounds get both Core's banner and the UI's line at the same moment:
  - the altar: "THE ALTAR WAKES / Stand on it to make a pact" and "The altar is awake. Stand on it to choose a pact, or leave it.";
  - the Reliquary: Core's "THE RELIQUARY'S GUARD / Kill the elite to open the chest" sometimes comes before the Reliquary lights (Vesper Abbey 1:05, lit 1:30).
  - Both read fine, but it is two texts for one event. One of them could go; the call is yours.
- **Gaps with nothing lit:** at 1:05 on all three fields no ground was lit (captain done, the Reliquary waits for its 1:30 latest time). Spec 1 "Early" says the next lights 2 s after one is done, so this may be worth a look by Core A.

## Files (UI)
- Scripts/GMGrounds.cs: static hook; the line is kept until the HUD is up; no duplicate opening line.
- Scripts/GMPlaceMarkers.cs: unchanged this round; under Rounds it draws grounds plus urns only.
- Scripts/GMObjectiveMarker.cs: off in a Rounds Hold.
- Scripts/GMRankMarkers.cs: no edge arrow at ground sites.
- Scripts/GMResultScreen.cs: "Grounds" only once.
- Scripts/GMUIRoot.cs: GMGrounds.Hook.
- Scripts/GMUITestShots.cs: `-uirounds` on real data. It logs and shoots every GroundLit, the banners, the markers at the set times, and the hidden Places.
- Editor/GMUIBuild.cs: PlayerR32UI.
- New: docs/shots/round32/ui/run_r32ui.sh.
