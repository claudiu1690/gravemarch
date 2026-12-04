# Sorcerer look pass (Codex, round look12): make the Sorcerer's skills match main's new look

Work only in this lane: `E:\Projects\Gravemarch_lanes\inventory`. You may read `E:\Projects\Gravemarch` (main) but
never write there. No junctions or reparse points, and no new folders outside the lane. Don't run Unity or the
player; the lead builds, captures and checks. Same standing rules as `docs/codex_sorc_brief.md`:
- owned assets only;
- one effect per skill, never shared with another skill or the Knight;
- no ground arrows, chevrons, runes or ritual circles;
- serious tone: no rainbow sparks and no star sprites;
- spells stay violet;
- no pink or magenta (reserved for the enrage);
- no pure red (reserved).

## Why

Main's looks port moved characters and skeletons to the Synty Sidekick shader, relit every battle, and retuned the
Knight's effects to follow `E:\Projects\Gravemarch\docs\briefs\port_vfx_spec.md`. Read that spec first: sections 1.1
to 1.7 are the global rules. The Knight now shows the pack effects much as they were authored: layered streaks,
shards, sparks and a little mist, instead of one flat-coloured band. Main's code is `FxPool.cs`, `KnightFx.cs` and
`KnightFxBuild.cs`; read them for how the rules were implemented.

The Sorcerer kit (`SorcererFx.cs`, `SorcererProps.cs`, `SorcererCatalogue.cs`, `SorcererSandboxBuild*.cs`,
`SandboxArena.SorcererEffects.cs`) still uses the old trims:
- a layer whitelist (`layers` per row in `SorcererSandboxBuild.cs`);
- flat `Ink`/`Palette` tints that repaint every system one colour (`Flat(...)`, around `SorcererFx.cs:540–600`);
- forced emission, lifetime and size overrides, and bursts forced to t=0 (`ConfigureEmitter`);
- home-made props (tusks, ice cluster, Hanging Tree, briars, skull) on custom shaders (`SorcererSurface`,
  `SorcererStaff`, `SorcererMask`) that don't match the Synty props and skeletons in the new light.

So next to the new Knight and skeletons, the Sorcerer's skills look flat and unchanged. The owner asked for the skills
to match the new look.

## Do this

1. **Apply spec sections 1.1–1.6 to every Sorcerer skill effect**, the same way main did for the Knight:
   - Turn the layer whitelist into a blacklist.
   - Pack layers keep their own pack materials, authored gradients and emission (capped at 1.0), authored bursts,
     lifetimes and size curves (clamped, never raised), and sub-emitters and trails.
   - Apply the smoke and mist limits (1.3), the flash and white-pixel limits (1.4) and the screen-cover and enemy test
     (1.6).
   - Replace flat tints with the hue-shift rule (1.5). Multiply the authored gradient by the identity body colour and
     keep the authored value and alpha. Sparks take the highlight, smoke the shadow, and a blade or beam core stays
     near white only where the skill is steel; spells keep a pale violet core.
   - Identity colours:
     - Spell / curse (Bolt, Witchmark, Witchfall, Glyph accents): highlight `#D9CCFF`, body `#7B4FD6`, shadow
       `#2E1A5C`.
     - Ice (Lance, Hoarfrost, Glacier Heart, Shards): highlight `#CFEFFF`, body `#4A90C4`, shadow `#1E4E7A`.
     - Blood (Blood Ray, Red Tide, Bloodstones): highlight `#F0D9DE`, body `#8A2A40`, shadow `#4A1022`. For Blood Ray
       keep the fix-11 band: body `#5A1426`, core `#8A2236`, hue 340–355°, saturation under 75%, soft sides, and keep
       `[RayColour]` and `[BloodRayProof]`.
     - Bone (Grave Spikes, Charnel Skull): pack bone colours, untinted.
   - Domain runes on the staff may still shift the spell colour. Do it as a hue shift on the authored gradient, never a
     flat repaint.
2. **Props get the battle's prop shading.** The tusks, the Glacier Heart ice cluster and frost crust, the Hanging Tree
   and Witherbriar wood, and the skull (keep the lead's `MapSlot` fix in `SorcererSandboxBuild.Bone.cs`) must shade
   like the Synty props and skeletons in the same battle:
   - Find which shader and material setup the battle scenes' Synty props and the Sidekick skeletons use after the port,
     and put these props on that same family. Keep their textures and colour maps.
   - Keep an emissive or fresnel glow only where the design needs it: the Glacier Heart's cold glow and the violet
     veins on the Glyph tree.
   - Retire `SorcererSurface.shader` and `SorcererStaff.shader` wherever a matching battle shader can do the job.
     Keep `SorcererMask.shader` only for the Blood Ray band if it's still needed.
3. **Keep each approved idea.** The owner approved these looks. This pass changes shading, layering and colour
   handling, not the concept, size or motion:
   - Grave Spikes: ivory tusks.
   - Red Tide: wave and push.
   - Charnel Skull: 0.7 m bone skull with teal eyes.
   - Glacier Heart: a 2.4 m glowing ice cluster with darts and a frost trail.
   - Glyph: Hanging Tree with violet veins; B switches to Witherbriar.
   - Blood Ray: the fix-11 wine band.
   - The staff and robe.

   Don't enlarge anything. If a pack layer that now plays breaks an owner rule, cut that layer and log it.
4. **Measure.** Extend the look test (`SandboxArena.SorcererTest.cs` / `CameraCapture.cs`) so every skill capture logs
   one line `[LookPass] <skill> touched=…% solid=…% white=…% enemyFail=<n> layers=<played>/<source>` at 22 m, using
   the spec's 1.6 method (`CaptureWithoutEffects` or the existing on/off capture). Caps: touched 25% (30% for
   area skills), solid 8%, white 2%, enemyFail 0.
5. **Compile.** Make sure it compiles in all five configurations you used before (sandbox player, both non-sandbox
   players, both editor assemblies) and that the changed shaders compile. Add one line per skill to
   `docs/sorc_commands.md` saying what changed, then report the files you changed and any layer you cut.
