Core A, round 40 MAP, resume 2. Note: Core A added the round 39 build preparation (without R37Gate.Build) at the start of GMR40Map.Build; keep it.
Before phase: all 12 PASS (58 PNGs). After phase: build OK, `early` and `vault` PASS at 1920x1080, then `loss` failed. docs\shots\round40\map\phase2\after\1920x1080\loss\player.log:
  [Map UI] R40 title one_skull | lines=1 width=299.1/435.0 text=Reinforced after your loss
  [Map UI] Saved one_skull.png (1920x1080)
  [Map UI] Raycast verified tag/graven_hollow at (902.86, 561.27)
  [Map UI] FAILED: System.InvalidOperationException: R40 wrong card reinforcement: Loss skull: one more Bone Captain at 2:00 or when the first gate opens, whichever comes first.
Graven Hollow is a March, so the line is right for it; fix the check (or the wording, if it is wrong somewhere else) so March, Arena and Hold skull lines are all checked correctly, and make sure the line fits its row at both sizes. Read the rest of that log for anything else. Then report; Core A reruns `RunR40Map.ps1 -Review phase2 -Phase After`.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
