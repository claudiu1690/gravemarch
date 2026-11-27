Core A results for the Opening behaviour run (round 39). Runs are in docs\shots\round39\opening\run_20261127_164426_0914286\. Core A ran the proof groups in parallel, made the players' windows Normal (Hidden renders black captures; keep Normal in the commands file), and inserted the Battle.cs guard line.

**Passed**
- 30/30 Hold starts: 6 wanderers in groups of 3/3 at 25-35 m, separation 49-62 m on different sides, 0 other enemies, 0 damage, clock 0 before wake.
- The Lord with demons.
- Forced wake at 7.0.
- Hit, with alarm links of 0.500 s each.
- Sight wake at 7.133, with alarm links of 0.500 and leftovers 1.7-2.1 s after wake.
- Timer wake at 30.000.
- March, marchhit and marchforced.
- Finish: 360.0 s.
- Picks: 11 and 12 against a table value of 12.
- Both films encoded.

**Failed**

1. `keep` (Pale Keep regression): "FAIL proof timeout" after `keep_005` (5.033 s, bearers 0, banners 3). The proof never reached its next condition (one bearer at 0:30). Find out why: either the opening broke the Keep's bearer arrival, or the proof waits for the wrong signal. Fix whichever it is. The Regent must open exactly as before.

2. The March alarm has no delay. In march_forced and marchhit the log shows `alarm 1->2 sent 6.000 received 6.033 delay 0.033` and `delay 0.000`. The brief's alarm rule is 0.5 s per link (each soldier within 10 m of a startled one startles 0.5 s later), and March groups wake "with the startle". Use the same 0.5 s link in March groups, and make the March proof check it.

3. The stills are not usable. Look at sight\field_005.png, wander_pause.png, startle.png, hit\alarm_0/1/2.png and march\*.png:
   - field_005 shows a gate wall with no group in frame;
   - the alarm frames show a wall and a tree with no bodies at all;
   - wander_pause is a skeleton half hidden behind a pillar;
   - startle is two small bodies far off.

   The game's real view (see the films) is the low third-person camera behind the hero. Use that camera's height, pitch and FOV, placed or turned so the subject is framed. Before writing each still, verify in code that every subject body:
   - projects inside the middle 80% of the screen;
   - covers at least 3% of the screen height (6% for wander_pause and startle);
   - is not occluded (raycast from the camera to the head and chest).

   If a check fails, move the camera back and up along the same pitch until it passes, and log the camera pose. Required:
   - field_005: both groups and the hero visible;
   - wander_pause: one soldier mid look-clip;
   - startle: the startle frame, with the soldier turned toward the hero;
   - alarm_0/1/2: 0.5 s apart, with the receiving soldiers visibly changing state;
   - field_wake_plus_5;
   - march_idle and march_waking: a group, readable;
   - keep_005.

   Fail the proof if a still does not pass its check. Core A looks at every still.

Then update docs/r39_opening_commands.md if the commands change, and report. Core A will rebuild and rerun the hit, sight, timer, march, marchhit, march_forced and keep cases plus the stills check.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
