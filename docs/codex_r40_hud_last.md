**Core A contract change needed for the Captain’s health bar.** At 2:00, Cold Harrow announces the Bone Captain by name. While it lives, `GameState.RankMarkers` publishes its ID, rank and position, but no health. The Captain spawn also leaves `BossName` and `Boss01` untouched. The HUD can identify the goal, but it cannot draw an accurate health bar from the published state. [Captain spawn](E:/Projects/Gravemarch_lanes/rules/Assets/Gravemarch/Core/Scripts/Battle.cs:423) · [Rank marker publication](E:/Projects/Gravemarch_lanes/rules/Assets/Gravemarch/Core/Scripts/Horde.cs:381)

Please add and populate this member on `GameState`:

```csharp
public static (string role, string name, float hp01) HudBoss = (null, null, -1f);
```

Publish one living `captain`, `warden`, `lord`, or `regent`, with its actual display name and current health fraction. Keep the selected enemy stable while it lives, and clear the value when no eligible enemy remains or the battle ends. This also lets the HUD exclude Champions and Banner-bearers, which currently share `BossName` and `Boss01`.

I stopped at the contract boundary as requested. I ran `git status` and read-only source searches on `round37`. No files changed and no Unity or player process ran. The HUD, proof runners, commands document and captures remain pending.