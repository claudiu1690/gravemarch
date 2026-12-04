# Sorcerer sandbox fix 11 (Codex): Blood Ray is a flat, hard-edged plank after the main sync

Same rules as `docs/codex_sorc_brief.md`. Work only in this lane (`E:\Projects\Gravemarch_lanes\inventory`). Never write
to `E:\Projects\Gravemarch` (main). You may read it. No junctions or reparse points. Don't run Unity or the player; the
lead builds and tests.

**Context.** The lane was just synced with main's looks port. Characters and enemies now use Synty Sidekick shader
materials instead of URP Lit, all battles have new lighting, and FxPool and KnightFx were retuned. `KnightFxSources.Source`
regained `layers` and `scaleCap` for the Sorcerer kit only. The lead fixed the Charnel Skull material separately; don't
touch `SorcererSandboxBuild.Bone.cs`.

**Problem.** In the new player capture (`docs\shots\sorc\skill_07_bloodray.png` and `_close.png`), the Blood Ray
(`bloodray.beam`, the AllIn1 `Beam Blue.prefab` renderer `BlueBeam` plus `ChargingParticles`, tinted in `SorcererFx.cs`
around lines 520–600) is a flat, uniform, semi-opaque pink-red rectangle with hard straight edges:
- no visible noise or scroll;
- no soft falloff at the sides;
- no bright core band;
- no droplets showing.

The log reads `[RayColour] core hue=338 sat=83% val=44%`, pinker than fix 10's 349.

Fix 10's target still stands:
- an outer body 0.9–1.2 m wide at `#5A1426`, about 70% opacity in the middle, fading to 0 at the edges;
- a core about 0.35 m wide at `#8A2236`, core hue 340–355°, saturation under 75%;
- scroll, pulse, droplets and splashes;
- no pink or magenta.

**Do this.**
1. Find why the beam lost its texture and alpha shape. Check whether the tint code overwrites the AllIn1 main texture or
   mask, whether a shader keyword or property name no longer matches, and whether the new camera settings change how it
   sorts or blends. Main now sets `requiresColorTexture = true` in `GM.MakeCamera`.
2. Fix it so the beam reads as a soft, flowing liquid band with soft sides. If AllIn1's beam can't do this reliably,
   build the band from two owned soft-edged textures (body and core) on an owned additive or alpha-blended particle or
   trail material. Keep only owned assets, and use none that another skill or the Knight already uses.
3. Keep the logs `[RayColour]` and `[BloodRayProof]`. Also log the beam's measured edge softness: the alpha or colour
   falloff across the band's width in the capture, sampled at the centre, 0.3 m and 0.55 m from the axis.
4. Write the code so it compiles. Add the cause in one line to `docs/sorc_commands.md`, then report the files you
   changed.
