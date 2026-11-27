- **Pale Keep:** A skeleton killed the proof hero at 14.03 s. The battle recorded the loss at 16.233 s, so the proof could never observe the 30 s bearer. The runner now protects the observer and fails immediately on an early battle end. The Regent encounter code was untouched.
- **March:** Alarm links now take 0.5 s within 10 m. The proof checks every link and verifies that pursuit still starts on the first startle.
- **Stills:** Each PNG now requires every subject to pass the middle-80% framing check, the 3% or 6% height threshold, and clear head and chest rays. A second render checks actual visible body pixels. The runner logs the accepted camera pose and each actor’s measurements.

**Files changed:** `BattleOpening.cs`, `Enemy.cs`, `AutoPilotR39Opening.cs`, and the [opening runbook](E:/Projects/Gravemarch_lanes/quick/docs/r39_opening_commands.md).

**Verified here:** Roslyn compiled the runtime, player and editor sources with zero errors. All seven PowerShell blocks parsed. The stills checker rejected the old evidence and a synthetic undersized portrait.

**Pending Core A:** rebuild and run the seven cases with Normal windows, then inspect all ten new PNGs. The runbook defaults to that rerun.