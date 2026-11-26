# VFX state, round 15 (FX lane)

## Shader warm-up (2026-11-19): written, compiles, NOT yet verified in a player

- Problem: Marrowgate, 110 alive: one 66.8 ms frame at 302 s with a 61 ms GPU spike and nothing newly instantiated
  (`docs/shots/round15/deep_pale/report.txt`).
- Fix: `Assets/Gravemarch/FX/Runtime/GMFxWarmup.cs` draws every effect in Core's library (`Library.I.fx`: Sigil tiers,
  All In 1, Sword Slashes PRO, Synty) once, off-screen, one frame after a `Battle_*` scene loads. A copy of the game camera
  renders them twice (at 0.12 s and 0.52 s of simulated time) into a 256x256 render texture with the pipeline's MSAA, so
  passes, formats and particle vertex layouts match the battle.
- **Core needs no call**: it hooks itself with `RuntimeInitializeOnLoadMethod` + `SceneManager.sceneLoaded`.
  `-nofxwarm` on the command line skips it, so one build gives both the before and the after run.
- It logs `[GMFxWarmup] drew N effects (...) off-screen twice in X ms`: X is the load-time cost.
- The FX lane may not build the player, so the autotest check is Core's:
  1. build a test player (for example `GMCoreBuild.PlayerR15Test`);
  2. before: the Marrowgate run (`-autotestProvince marrowgate -vsync -seed 1`, crowd 110) with `-nofxwarm`;
  3. after: the same run without it;
  4. compare "hitch frames with 90+ alive (dt > 25.0 ms)" and the GPU max line; read X from Player.log.
- Not covered: materials that are not on an effect prefab in the library (for example the FrostSkin overlay Core adds to
  frozen enemies). If the spike survives, that is the next suspect; tell the FX lane which materials Core adds at runtime.
