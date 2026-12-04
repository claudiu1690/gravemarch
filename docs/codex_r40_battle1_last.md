Implemented the phase‑1 patrol change for Cold Harrow and the start of battle 2. Singles and pairs walk 8–20 m legs on the walk grid, pause with the existing look clips, and resume. Sight is 4 m inside the 120° cone, hearing is 2 m, and an alarm reaches only a partner within 5 m. Hold keeps its 30-second wake and `-wakeat`. Counts, HP and damage are untouched.

The default camera sees about **11.48 m ahead** on level ground. Its farthest corner is 19.79 m from the hero. Archived round 39 placements exceeded that distance on Cold Harrow, Gallows Heath and Redwater Gate in Hold mode. Later battles retain their round 39 openings under the lead’s scope.

**Files changed:** `BattleOpening.cs`, `BattleMarch.cs`, `Enemy.cs` and `Horde.cs`. Added the player proof bot, editor build runner, their Unity metadata and [Core A’s command runbook](E:/Projects/Gravemarch_lanes/quick/docs/r40_battle1_commands.md).

**Validation:** Roslyn compiled the player runtime, editor runtime and editor tools. All five PowerShell blocks parsed, and `git diff --check` passed. Core A still needs to capture the unchanged build first, then run the player proofs for visibility, bearings, first-contact pulls, wake times and the 20-second film.

**Open issue:** A carried Grave Spikes can target a quiet patrol from 7 m through a separate selector in `Hero.cs`, outside this lane’s ownership. The runbook includes a battle‑2 reproduction. Notes 4–6 remain for the resume. Sandbox policy blocked deletion of the temporary Roslyn outputs, which remain in the lane’s `Temp` folder.