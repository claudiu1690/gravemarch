Fixed the goal row inside the textured `QuestCurrent_01` frame. At 1080p it now measures **356 × 35 px**, up from 300 × 27, with the goal type held at 22 px. The extra height clears descenders in words such as “Captain” and “gate.” The row also has room for `PURGE THE FIELD` alongside `Dead left: 46` or a three-digit count.

The player log contained one HUD failure covering 33 goals. A check against the shipped font metrics reproduced all 61 original pass/fail results. With the revised layout, all 61 goals, all 60 headings and both Purge count samples fit at 1080p and 720p in that check. All three C# compilation passes succeeded.

Changed `GMUIBuilderBattle.cs`, `GMBattleHud.cs`, `GMR40Hud.cs`, `AutoPilotR40Hud.cs`, the [proof runner](E:/Projects/Gravemarch_lanes/rules/docs/shots/round40/r40_hud_run.ps1) and the [runbook](E:/Projects/Gravemarch_lanes/rules/docs/r40_hud_commands.md).

`-CheckBeforeOnly` verified all seven existing baseline frames, including the corrected Keep shot. Core A can run `.\docs\shots\round40\r40_hud_run.ps1` without arguments to reuse them. Fresh player captures and rendered text-fit results remain pending.