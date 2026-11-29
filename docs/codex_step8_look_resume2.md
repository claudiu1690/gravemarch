Opus ran Gate 0 (`Tools\RunUnity.ps1` directly: Generate, then `GMStep8Look.RenderGate0`; log
`docs\step8_proof\look\gate0_run\gate0.log`). Results, all must be fixed before the lead can judge the sheets:
1. `bolt_act1.png` / `bolt_act3.png`: no bolt effect is visible in any of the four panels (cast, flight, hit, burst).
   Only the crowd, the red captain, the magenta body and the gold ring show. The teal effect must be in frame, at its
   real scale, at a sample time where it is alive; add a close view too.
2. `rimesweep.png` (and check every sheet): the fallback `k_slash_fin` renders as a huge flat light-blue blob covering
   the view (battle and close). That key looks fine in the game today, so the render is wrong (scale, missing material
   or shader keyword, or a particle renderer drawn without its material/texture). Fix the render so every effect looks
   as it does in the game. In the primary panel several props render pure black (left half of the scene); fix that too.
3. The run ended with `ArgumentException: Invalid SceneManagerSetup` thrown by `RenderGate0` after the sheets were
   written (Unity exit 1). Fix the scene restore.
4. Note: the owner now allows TWO Unity instances at once, so your launcher must not refuse to start when another
   Unity (another copy) is running; only a running Gravemarch.exe (game window) blocks a player launch. Opus already
   patched line 12 of `Tools/Step8LookProof.ps1` that way; keep it.
Rerender-proof yourself as far as you can without Unity (you cannot run it), then tell Opus the command. Keep every
other part of your lane as it is. Update `docs/step8_look_commands.md`.
