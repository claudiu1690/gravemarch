Core A results for pass 1 (round 39, Signals lane), from the take1 run.

Core A changed one thing before running: `run_signals.ps1` launched players with `-WindowStyle Hidden`, which renders black captures. It is now `-WindowStyle Normal`; keep that.

**Passed**
- Both builds.
- All Before and After runs, with restoration verified.
- Horn leads of 4.0 s +-0.2 on every event on every field, including the 2:00 skull captain in the video.
- Hold HUD: no clock, bar, pips or next-event label. Side by side with the before HUD, it reads well.
- The text lines are correct, e.g. "A Bone Captain rises to the east.", "Demons surge from the west." and "The Lord comes."
- The video captured both windows with audio: 3599 and 1800 frames, peaks at -3.9 and -3.0 dBFS.

**Failed (check_signals.py FAIL)**

1. Brightness and saturation on two fields:
   - heath: act 2 at 74.1%, act 3 at 55.8%, and act 3 saturation 0.489, below act 1's 0.535;
   - gate: act 2 at 69.9%, act 3 at 45.9%;
   - cold passed: 77.2%, 64.8%, and saturation up.

   The fixed sun/ambient/fog factors darken Gallows Heath and Redwater Gate more than the brief's 80% / 62% screen targets. Make the steps reach the screen targets on every field, for example per-field factors measured once (a calibration table in BattleSky, keyed by scene) or an in-engine luminance measurement at the step start. On Heath, act 3 saturation must not fall below act 1; raise it there. The brief says never grey.

   The measurement is also noisy, because the sky shots include moving enemies and the hero's skill VFX. Take the three sky exposures with gameplay bodies and VFX hidden (the same camera pose), or from a fixed camera on an empty part of the field, so the numbers measure the light.

2. The Herald text line is far too small. In `line_captain.png` it is about 14 px tall at 1920x1080, smaller than the province subtitle, and it reads as a footnote.
   - Make it at least the size of the old banner subtitle line (the one under "THE CAPTAIN RISES" in before/cold/proof/captain_banner.png), on the same banner strip art.
   - It must stay readable at 1280x720: add 1280x720 shots of two lines.
   - Plain words, no capitals shouting.

3. `shrine_dim.png` and `shrine_fading.png`: in cold's shot the hero's frost skill VFX covers most of the screen, so the shrine marker cannot be judged. Stage these shots so the shrine marker with its "kills / need" count is clearly visible: hide the skill VFX for that frame, or pick a frame without it, and show the flicker/dim at two different alphas.

4. Housekeeping:
   - Move the proof scripts (`build_before.py`, `run_signals.ps1`, `check_signals.py`) from `docs\shots\round39\signals\` (git-ignored) to `Tools\r39_signals\`.
   - Update their paths and docs/r39_signals_commands.md.
   - Keep the output under `docs\shots\round39\signals\`.

Do not touch `GMAudioAudit`: Core A raises its counts to 106 / 218 at merge.

Then update the commands file and report. Core A reruns the After build, Fields and the check; the before captures from take1 can be reused, so say how.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
