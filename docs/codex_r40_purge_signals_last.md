Implemented Lane 4 on `round37`. Changed the battle HUD, banner, shrine and pack markers, map card and tags, and audio presenters. The Purge count reads `FieldLeft` directly. The sky already follows `ActIndex`.

Added the [player build runner](E:/Projects/Gravemarch_lanes/domains/Assets/Gravemarch/UI/Editor/GMR40Signals.cs), the [test-only `-purgefake` runner](E:/Projects/Gravemarch_lanes/domains/Assets/Gravemarch/Core/Scripts/AutoPilotR40Signals.cs), and [Core A’s commands](E:/Projects/Gravemarch_lanes/domains/docs/r40_purge_signals_commands.md).

**Validation passed.** Roslyn compiled the baseline and changed player and editor sources with zero errors and matching warning counts. `git diff --check`, PowerShell parsing, and all 11 baseline source-hash checks passed.

**Pending Core A:** run the two Unity builds and review the 18 before/after pairs at 1080p and 720p, plus audio playback. No player screenshots were generated in the sandbox.