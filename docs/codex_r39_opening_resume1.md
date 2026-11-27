Gate 0 result (Core A, round 39). Your render ran cleanly: all checks passed and the six mp4s were encoded. Output is in docs\shots\round39\opening\gate0\run_20261127_140237_6836952\.

Pick: candidate 1. Use A_MOD_IDL_Look_L_Scared_Masc and A_MOD_IDL_Look_R_Scared_Masc, choosing left or right by the side the hero is on.
- Use the logged sharpest windows: L frames 4-19 (0.133-0.633 s) and R frames 2-17 (0.067-0.567 s), at 30 fps.
- Play only that 0.5 s window as the startle.
- HumanM@Fear01 is rejected: it reads as a timid hands-up cower. Never use HumanM@Angry01.
- The wander pauses use the three look clips (A_MOD_IDL_Look_L_Masc, _R_, _Down_).
- From the high camera the clip is small. Keep the brief's quick turn to face the hero during the startle; it carries most of the read at that distance.

Now do the behaviour work. Build all of `docs/briefs/step7_build.md` section 3, inside your owned files only:
- Hold and Lord-province wanderers: 6 bodies in two groups, with the distance and side rules.
- Wander: 0.6 of walk speed, pauses of 2-4 s with a look clip.
- Seeing the hero: within 12 m; or within 18 m and inside the 120-degree cone in front; or when hit.
- The 0.5 s startle, raising `GameEvents.Startled`.
- The alarm: within 10 m, 0.5 s per link.
- Wake: at the first startle or 30 s after the hero can move. Set `GameState.BattleWoke`. `Battle.time` stays 0 until wake, which is your `OpeningTick` returning false.
- Leftovers: each one startles 1.5-3 s after wake.
- March groups: idle with the look clips, and each wakes when the hero is within 14 m or when hit. The pursuit starts at the first startle.
- The Pale Regent: unchanged.
- Arena: not yours; the Plan lane handles its opening.
- `-wakeat N`.
- The bot: walk to the nearest wanderer, or stand still and be woken at 0:30. Test both paths.
- Lead default 6: rename "Ash Witch of the Cinder Host" to "Ash Witch". Remove every player-visible "Host" from enemy names in Enemy.cs, and list any you find elsewhere.

Then do every proof in section 3:
- numbers over 10 Hold starts on Cold Harrow, Gallows Heath and Redwater Gate;
- the timing log lines;
- the standing bot waking at 30.0;
- the March pursuit timing;
- the Pale Keep regression and the battle 1 picks of 12 +-1;
- the player-build shots at 1920x1080, under docs\shots\round39\opening\;
- the two 40 s videos.

Put the player build in `Builds\Player_r39_opening\` inside this copy. Write the exact commands in docs/r39_opening_commands.md, replacing the Gate 0 content but keeping it as a section at the end. Then report. Same rules and footer as your first brief.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
