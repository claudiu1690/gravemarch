Pass 2 is ready for Core A’s player rerun. The [commands file](<E:/Projects/Gravemarch_lanes/rules/docs/r39_signals_commands.md>) starts with the After build, `-Phase Fields -Tag take2`, and `check_signals.py take2 --reuse take1`. This reuses the original HUD captures, controls and video. All four new player runs use `-WindowStyle Normal`.

- `BattleSky.cs` now calibrates lighting per field, with a stronger blue-violet tint on Gallows Heath in act 3.
- `GMBannerView.cs` enlarges the Herald lettering on the original quest strip. The checker measures visible letters against floors of 22 px at 1080p and 15 px at 720p.
- `AutoPilotR39Signals.cs` captures the landscape without combat bodies or VFX, centres the live shrine count at two distinct alphas, and takes native 720p captain and shrine shots.
- Moved `build_before.py`, `run_signals.ps1` and `check_signals.py` to [Tools/r39_signals](<E:/Projects/Gravemarch_lanes/rules/Tools/r39_signals>). Proof output remains under `docs/shots/round39/signals/`.

**Validation:** Five Roslyn compilation checks passed. A PowerShell rehearsal verified the four launch arguments. The checker reproduced all nine take1 sky measurements and detected the known Heath and Gate failures.

**Pending:** Core A’s take2 captures will establish the actual brightness, saturation, lettering heights and shrine visibility. Temporary compiler outputs remain under `Builds/R39SignalsCompile/pass2` because the sandbox rejected their cleanup.