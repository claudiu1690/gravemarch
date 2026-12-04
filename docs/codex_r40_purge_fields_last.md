Implemented the Lane 3 growth builder and proof runners on `round37`. Core A’s [Fields runbook](E:/Projects/Gravemarch_lanes/carry/docs/r40_purge_fields_commands.md) contains the exact build and player commands.

**Build order:** round 39 preparation, including `R37Gate.Build` and the map, audio, UI and rules checks → `R40Grow.Build` for Cold Harrow, then Gallows Heath → `R40Edges.Build` → `BuildExe`.

Added `R40Grow.cs`, `GMR40Fields.cs` and `AutoPilotR40Fields.cs` with Unity metadata. Updated `R40Edges.cs` and `AutoPilotR40Edges.cs`. The builder records the rim inventory and thinning decisions before modifying props.

**Verified locally:** player and editor C# compiled against Unity 6000.6.5f1 with zero errors. Both scenes’ source markers and all nine growth prefab paths checked out. The PowerShell runbook parsed, and `git diff --check` passed.

**Pending Core A:** the scene files remain at their 66 m baseline for the before captures. The Unity run will save the grown scenes and produce the walkable areas, edge measurements, screenshots, frame timings and idempotency results.