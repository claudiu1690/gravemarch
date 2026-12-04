Core A, Purge CORE tuning, resume 2. The 3x Tune stage ran 10 hunts; all won. Then the runner stopped because another project's Unity was running (not ours). Results, in game time:
- Battle 1, Cold Harrow (5 seeds): total 4:45-5:17. 75% at 3:11-3:19. Captain life 38-47 s. Cleanup 43-62 s. 12 level ups (planned 12). Largest pull 4. Quiet chasing at most 4. 287 kills.
- Battle 4, Cold Harrow (4 seeds): total 4:25-4:54. Captain life 16-31 s. Cleanup 46-70 s. 5 level ups (planned 6). Largest pull 6. 467 kills.
- Vesper Abbey battle 1 (2 seeds): total 3:59-4:30. Captain life 29-38 s.
Close, but still short of the bot target of 5-6 min, and the captain must live 60-120 s.
Second pass:
- Captain to 60-120 s, mostly from his calls (more or bigger calls, his guard re-forming, calls at shorter health steps), not raw HP (at most 5x his original HP).
- Battle 4 and the road fields: raise the roll or standing so the bot lands at 5-6 min.
- Keep battle 1's pulls at 3-4, gaps, one-hit kills and level ups as now.
Also make the runner's "already running" check ignore Unity editors whose -projectPath is not this copy: other projects' editors run on this machine. Still refuse any Gravemarch.exe, and any Unity on this copy.
Then report. Core A reruns -Stage Tune.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
