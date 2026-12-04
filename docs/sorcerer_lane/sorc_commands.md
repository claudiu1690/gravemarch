# Sorcerer in Gravemarch

Run from the main checkout on branch `round37` with Unity 6000.6.5f1. The release and sandbox build from the same spell and art catalogue.

## Real player and march proof

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch'
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuild.Player -SaveDir 'Temp\saves_sorcgame\editor' -Log 'Temp\saves_sorcgame\build.log'
.\Tools\MachineLock.ps1 -Script .\Tools\RunSorcererMarchProof.ps1
```

The proof launches `Build\Gravemarch.exe` with `-autotest <absolute docs\shots\sorcgame> -autopilothero sorcerer -seed 7 -battles 3`, a new isolated save directory, and a 1920x1080 window. It opens New game, captures the picker at both sizes, selects the Sorcerer, opens RUNES and resumes the saved hero through the title's Continue button. It also reads an in-memory Knight checkpoint with its hero field omitted. It selects real level-up cards and follows the opening march route.

Inspect these files in `docs\shots\sorcgame\` after the proof exits successfully.

| Capture | What to check |
|---|---|
| `hero_pick_1280x720.png` and `hero_pick_1920x1080.png` | Both textured hero cards, readable labels and socket icons at native resolution |
| `runes_staff.png` | Equipped staff and both Domain sockets |
| `levelup_sorcerer.png` | Sorcerer cards with the immediate effect of the upgrade |
| `battle_three_spells.png` | Three distinct spell effects in the same 1920x1080 battle frame |

The player checks image dimensions, picker text bounds, at least two completed battles, six applied card choices, a Staff Bolt cast, and three distinct Sorcerer spells cast. The log contains one `[SorcGame] <skill> casts=<n>` line per held ability and the final totals. Render bounds, active particles and trails identify the candidate battle frame. Use the PNG to judge visual separation.

## Integrated sandbox and Look 16 proof

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch'
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMSandboxBuild.Player -SaveDir 'Temp\saves_sorc\editor' -Log 'Temp\saves_sorc\build.log'
.\Tools\MachineLock.ps1 -Script .\Tools\RunSandbox.ps1 -ScriptArgs @('-Mode','SorcererLookTest')
```

The sandbox player is `Builds\Sandbox\Gravemarch.exe`. Look 16 writes to the isolated test save and validates the expected images, cast rows and push distances. When the original nine Knight comparison frames are absent, the runner first captures them from the integrated Knight sandbox. For interactive Sorcerer training, launch `Builds\Sandbox\Play Sorcerer Sandbox.bat`. The ordinary sandbox launch keeps the Knight and captain controls.

## Original sandbox look notes

The dated notes below record the visual decisions and historical checks. Use the commands above for the current player proof.

## Look 16

| Skill | Change | What to inspect in the next player capture |
|---|---|---|
| Witchmark | Digital Proj Impact's `ImpactGlow` now emits a steady violet centre and a wider halo. Three ParticleFX ice chips orbit at fixed offsets, and Fantasy Rivals' missile trail follows the curved flight. The Brushwork curse mark follows the struck foe until its curse ends or it dies. | `skill_04_witchmark_close.png` shows the flight. `witchmark_curse_12m.png` shows the marked foe. |
| Bloodstones | Three upright, solid Gravemarch crystals orbit at the base 2.6 m radius. Each measures 0.48 × 0.56 × 0.44 m before tilt. The lit facets use `#8A2A40` and `#4A1022`, with `#F0D9DE` confined to a tip glint. Contact leaves a short wine cut and falling drops. The continuous slashes and the Sigil ground dot were cut. | Compare `skill_09_bloodstones_close.png` and `bloodstones_orbit_12m.png` a quarter-second later. One foe stands on the orbit so a contact can be seen separately from the other stones. |
| Red Tide | Nine Water Splash sectors open with the push. The two splash sheets lean forward over a dark backing as they travel to the landing line in 0.30 s. The pack streaks and drops ride the front. The Brushwork bursts at the caster and the extra ground brush stamps were cut. | `skill_08_redtide_close.png`, `redtide_150ms_12m.png` and all 16 motion frames use the fixed 12 m view. The 22 m companion frames and `redtide_distances.tsv` still cover the push. |

**Materials.** The pack particles retain their source shaders, maps and materials. The chip pigment uses the native tint on an instance of `FX_Ice_02`. The wine facets use the existing project-owned socket mesh and Bloodstone material. The cut uses the project's streak mask.

**Verification.** Standalone Roslyn compiled the sandbox player, both non-sandbox players (with and without `GM_DEBUG`), editor runtime and editor tools with zero errors. All 74 retained Sorcerer kit prefab GUIDs are distinct and the named emitter references resolve. The existing PNGs and player log are from Look 15. To capture Look 16, build the sandbox player and run `./Tools/RunSandbox.ps1 -Mode SorcererLookTest`.

The 22 m coverage floors remain 0.4% for single-target skills and 1.5% for area skills. The log records `[LookPass]` as `advisory` with the measured values. The Glacier Heart crowd framing, Blood Ray image measurements and Charnel Skull eye count also go to the log for visual review. Missing frames, broken casts, incorrect model bindings and failed push distances still fail the test.

**Files changed.** In `Assets/Gravemarch/Core/Scripts/Editor`, `SorcererSandboxBuild.cs`. In `Assets/Gravemarch/Core/Scripts/Sandbox`, `SorcererCatalogue.cs`, `SorcererFx.cs`, `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererTest.cs` and `SandboxArena.SorcererLookPass.cs`. The handoff is `docs/sorc_commands.md`.

## Look 15

**Player verification is pending.** The percentages below are the supplied Look 14 measurements at 22 m. Look 15 passed standalone C# compilation for the sandbox player, both non-sandbox player configurations (with and without GM_DEBUG), the editor runtime and the editor tools. DXC compiled both stages of the two edited shaders against the lane's URP headers. The source audit resolved 75 distinct Sorcerer kit prefab GUIDs and 34 Knight kit GUIDs with zero overlap.

After building with `Gravemarch.CoreEditor.GMSandboxBuild.Player`, the lead can capture from this lane with `./Tools/RunSandbox.ps1 -Mode SorcererLookTest`. The launcher writes the player log under `Temp/saves_sorc/SorcererLookTest` and the test writes image pairs under `docs/shots/sorc`.

| Skill | Look 14 peak touched | Look 15 change and material choice |
|---|---:|---|
| Staff Bolt | 0.10-0.14% | The 0.78 m violet bolt has a faceted travelling core. Two offset Digital Projectile strands use their original `ProjGlowTrail` and `ProjTrail1` materials for shaft and head colour. Both expire within 0.18 s. The hit adds the two authored ParticleFX spark streams on `FX_Cutout_Round_02`. |
| Rime Lance | 0.21% | The spear and Hewn chips keep their original silhouette. Ice Impact's `ImpactSparks` on `IceFlares` travels with the spear and repeats at contact. Gun Bullet's authored `GunBulletTrail` draws a frost streak behind it. |
| Hoarfrost Field | 1.21% | ParticleFX Snow on `FX_Cutout_Round_01` emits a low flurry inside the field radius. Crystals can shift up to 0.48 m sideways to clear occupied feet before rising. The six perimeter seats stay on the original radius. Look 14 recorded one enemy failure here. |
| Glacier Heart | 0.06% | The cluster starts on the selected ground target, with clearance from the caster, then rolls through the crowd. Dungeon Realms crystals 01, 03 and 04 form the spikes, 02 the core and 05 the alternative shape. All use `PolygonDungeonRealms_Crystal_02` with its original atlas, emission mask and shader. The instance enables the converted graph's emission input and uses ice tints `#95D1F6` and `#B7E1F9`. The fissures remain a separate overlay. The crust and shedding particles use a readable scene copy. The cast disposes of the cluster and crust on exit. |
| Witchmark | 0.21% | Digital Proj Impact's soft `ImpactGlow` forms the violet seeker. Three ParticleFX crystal chips on `FX_Ice_02` orbit it, while Fantasy Rivals' `FX_Lighting_01` draws its curved wake. The close capture waits for the core and all three chips. |
| Withering Glyph | 0.36% tree / 0.34% briar | Both variants release authored wood splinters at six existing root seats. The pack uses `PolygonParticles_Material_01_A` and `FX_Cutout_Round_01`. The leaf emitter now sheds from the branches inside the trap. |
| Witchfall | 0.38% | The vertical strike and its close framing remain. Dungeon Realms' Electric emitter sends short discharges from the main contact and the struck secondary targets on its native `FX_Portal_02` trail material. |
| Blood Ray | 1.21% | The ten-metre, 1.16 m wine band aims across the front rank at head height, depth-tests against opaque bodies and fades where they intersect its surface. Its softer outer wash keeps the body and core masks. Target spray sits at the lower outside edge of each victim. Look 14 measured a 348.6-degree core at 64.8% saturation but reported 20 enemy failures and 2,489 reserved pixels. The graded core, enemy failures and reserved pixels need a new measurement. |
| Red Tide | 1.08% | The nine Water Splash crests keep their native splash, backing, streak and drop materials. Each crest carries an authored Polygon Generic spray on `Generic_Circle_Multiply_01`. The broad glow is cut. Wine tint goes through the native pack inputs and the original crest and droplet masks use linear palette values. Look 14 reported 6,635 reserved pixels. |
| Bloodstones | 0.26% | Each orbit carries one half-metre, three-dimensional Gravemarch `M_Shard` on its own lit crystal shader. Broad faces use `#8A2A40` and `#4A1022` as linear shader inputs. A small tip reflection and a tapered 0.15 s wine streak show its rotation and motion. |
| Grave Spikes | 0.07% | Each of the seven existing tusk seats emits the Sigil soil crack, clods and crumbs as the tooth rises. The ParticleFX rock debris burst uses `FX_Rock_01`. Tusk height, spacing and the 150 ms front are preserved. |
| Marrow Shards | 0.13% | Each moving needle sheds the pack's distance-emitted chips on `FX_Rock_01`. Metal Impact supplies two short splinter streams on `FX_Cutout_Round_01_VertexLit` at contact. The needle and its fan keep their sizes. |
| Charnel Skull | 0.19% | Each bounce and the final break now include ParticleFX Large Impact's stretched fragments on `FX_Cutout_Round_01_VertexLit`. Its dust uses `FX_Cutout_Round_01` subject to the one-mist limit. The skull keeps its 0.70 m width, bone atlas and teal eyes. |

**Robe.** The default is the shipped Sidekick FantasySorcerers 02 midnight set for both robe and hat. The palette override still selects the other shipped sets.

**Layer cuts and source selections.** These are the differences from Look 14. Its existing cuts and per-cast smoke and flash limits still apply. The selected pack emitters use their own materials. The projectile facet, Bloodstones mesh and streak, Blood Ray ribbon, ground masks and crack overlays are Gravemarch geometry or materials.

- **Staff Bolt.** Cut the Step 8 `halo` and the extra radial flight card that made the round disc. The Ghost Trail kit's fixed ramps override vertex tint on Trail and TrailDark. CenterSmoke and DropSmoke leave with that kit. GhostSphere was already excluded. The replacement uses Digital Projectile's two tintable strands and omits `Digital Projectile`, `ProjectileHead`, `Glow`, `ProjSmallTrail` and `ProjTrail` to avoid a second projectile and extra strands. Cut `FX_Sparks_Glow_01` from the contact kit to retain one impact flash.
- **Rime Lance.** Take only the `Trail` renderer from Gun Bullet and leave out `BulletCore`. Take only `ImpactSparks` from Ice Impact. Its `Impact`, `ImpactFlakes`, `ImpactFlare`, `ImpactGlow`, `ImpactGlowLight`, `ImpactRing` and `ImpactRing2` belong to the full contact explosion.
- **Glacier Heart.** Retire the Hovl core and `Ice4lf`, the red Fortress fallback crystal, and the legacy Kevin Iglesias spike surfaces as cluster geometry. The break still uses the Kevin prefab's ground seats for the blue replacement chips where its original renderer is disabled.
- **Witchmark.** Retire the Hewn `dart`, `orbit` and `chips`, the added socket meshes and the radial aura. Digital Proj Impact contributes only its soft core. Its `Impact`, `ImpactBigSparks`, `ImpactFlare`, `ImpactSparks`, `QuadWave`, `QuadWave2` and `Triangle` would turn the seeker into an impact burst. From Shard Magic Explosion, only `FX_ShardIce_Debris_End_01` is the orbit chip. The unused renderers are `FX_ShardMagic_Explosion_01`, `FX_ShardIce_Blast_01`, `FX_ShardIce_Debris_End_02`, `FX_ShardIce_Dust_01`, `FX_ShardIce_Dust_End_01/02`, `FX_ShardIce_Embers_01`, `FX_ShardIce_Embers_End_01/02` and `FX_ShardIce_Smaller_01`.
- **Grave Spikes.** From Shard Rock Shooting, only `FX_ShardRock_Debris_End_01` supplies the three-chip burst at each tooth. The other renderers would add a second projectile or its explosion. Under the `FX_ShardRock_` prefix these are `Blast_01`, `Blast_Trail_01`, `Debris_02`, `Debris_End_02/03`, `Dust_01/03`, `Dust_End_01/02`, `Dust_Trail_01`, `Embers_01/03`, `Embers_End_01/02`, `Embers_Trail_01`, `Explosion_01`, `Shooting_01`, `Smaller_01` and `Smaller_Trail_01`.
- **Red Tide and Bloodstones.** Cut Water Splash's additive `Glow` as a source of pink overlap. Replace Bloodstones' project-owned plate and its droplet-patterned wake with a volumetric shard and streak. The contact droplets remain.

**LookPass.** The fixed 22 m on/off comparison still requires 0.4% single-target or 1.5% area coverage, plus changed pixels inside 3 m of the target at peak. The test now also mutes each required renderer group and checks that its removal changes at least eight pixels that the cast changed in the full frame. Staff Bolt requires separate evidence for its body, both strands and the impact. Enemy failures, reserved colours, solid coverage and white clipping still fail the run independently. The next player log and images determine visual acceptance.

**Files changed.** Under `Assets/Gravemarch/Core/Scripts/Editor` the files are `SorcererSandboxBuild.cs` and its `Bone`, `Gates` and `Looks` partials. Under `Assets/Gravemarch/Core/Scripts/Sandbox` they are `SandboxArena.Sorcerer.cs`, `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererTest.cs`, `SandboxArena.SorcererLookPass.cs`, `SorcererCatalogue.cs`, `SorcererFx.cs`, `SorcererProps.cs`, `SorcererCrystal.shader` and `SorcererMask.shader`. The handoff file is `docs/sorc_commands.md`.

## Look 14

**Build and capture.** From this lane, build with `Gravemarch.CoreEditor.GMSandboxBuild.Player`. Then run the command below in PowerShell. The synced `Tools/RunSandbox.ps1` starts an interactive player and does not forward a test mode. This command supplies the look-test flag directly and keeps its log and saves in the lane.

```powershell
$proofDir = New-Item -ItemType Directory -Force -Path '.\Temp\saves_sorc\SorcererLook14Test'
& '.\Builds\Sandbox\Gravemarch.exe' -sandboxsorc -sandboxsorclooktest -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -savedir $proofDir.FullName -logFile (Join-Path $proofDir.FullName 'player.log')
```

**Status.** All five C# configurations compiled offline against Unity 6000.6.5f1. DXC compiled both stages of the two edited shaders, `SorcererCrystal` and `SorcererStaff`, and the three retained shaders, `SorcererMask`, `SorcererSurface` and `SorcererLookProbe`, against the lane's URP headers. The source check resolved 62 distinct Sorcerer kit GUIDs and 34 distinct Knight kit GUIDs with zero overlap. The following percentages come from the **Look 13 player log**. Look 14 still needs the lead's player run for pixel coverage, colour under the battle grade, framing and enemy visibility.

| Skill | Look 13 peak touched | Look 14 change to inspect |
|---|---:|---|
| Staff Bolt | 0.07% | The 0.78 m violet dart has a bright centre and a soft halo. Both moving pack trails keep their materials and distance-based playback. Rune colour stays on the strands and hit. The close shot waits for both strands. |
| Rime Lance | 0.14% | The 2.8 m travelling spear keeps its authored size and lifetime curves. The actual hit gets a fractured ice mask and becomes the proximity target. |
| Hoarfrost Field | 1.17% | A broken rime mask sits at the base of each of the 18 growth seats. The authored crystals still rise and sink at their original positions. |
| Glacier Heart | 7.37% | The 2.4 m cluster uses Hovl ice and native Fortress crust with separate cold fissures. One authored muzzle burst replaces seven overlapping bursts at the break. Look 13 recorded one sustained enemy failure here. |
| Witchmark | 0.09% | Seven participating layers previously produced a nearly bare dart. A lit violet core, 1.12 m aura and three revolving chips share the existing orbit. The close shot requires a live dart, aura and orbit or chips. |
| Withering Glyph | 0.35% / 0.29% | Hanging Tree keeps Synty bark and separate violet veins. Witherbriar keeps its thorn cutouts. Six discontinuous root cracks mark the sprung patch inside its radius. Capture both variants. |
| Witchfall | 0.10% | The native two-particle lightning burst starts at contact. Nearby struck enemies receive short connecting discharges. The 12 m close view keeps the gameplay lens and centres 1.35 m above contact. The 22 m measurement runs independently. |
| Blood Ray | 1.18% | A procedural ribbon carries the fix-11 wine band and its original masks. The pack charge particles keep their slots. Check the graded hue and reserved-colour count. Look 13 recorded 81 reserved pixels. |
| Red Tide | 0.59% | Each of the nine moving splash seats carries a broken wine crest. The delayed native undertow now emits while its carrier is alive. Look 13 recorded 123 reserved pixels. |
| Bloodstones | 0.23% | The three orbiting plates retain the wine body `#8A2A40` and shadow `#4A1022`. A narrow glint uses `#F0D9DE`. A 0.15 s wake starts on the orbit, and contact drips appear before the carrier expires. Look 13 recorded 1,515 reserved pixels. |
| Grave Spikes | 0.06% | Broken soil appears under each of the seven emerging ivory tusks. The crumb burst now starts during the eruption. Both use the original row footprint. |
| Marrow Shards | 0.07% | Each moving ice needle leaves a tapered 0.12 s sliver trail along its flight. At contact the trail detaches and fades on that path. |
| Charnel Skull | 0.02% | The 0.70 m skull retains its source UVs and material slots. The smoke trail emits by distance. Bone fragments mark each bounce and the final break, and proximity follows the struck foe. |

**How to read the capture.** At 1920 ? 1080 and 22 m the peak on/off pair must exceed or equal 0.4% touched for single-target skills or 1.5% for area skills, with changed effect pixels inside 3 m of the target. Upper limits are 25% touched for single-target skills, 30% for area skills, 8% solid and 2% white. Require `enemyFail=0` and `reservedPixels=0` separately from `visible=true`. Inspect the PNG pairs under `docs/shots/sorc`, both Glyph variants, `[WitchfallProof]`, `[RayColour]`, `[BloodRayProof]`, `[GlacierProof]` and `[SkullProof]`. The colour check includes saturated pure red as well as pink and magenta. The offscreen coverage pass retains scene depth, clears only colour, and redraws an isolated cull of the cast with its native opaque and transparent materials. Enemy IDs use a diagnostic draw against scene depth. Short casts are sampled every simulated frame. Long holds and persistent fields use alternate frames.

**Material and mesh audit**

| Source | Finish used by the skill |
|---|---|
| Converted Synty particles | Removed the Sorcerer build-time replacement table and runtime fallback. The kit references `Leaf_Mat_01`, `FX_Blank_01`, `FX_Bubble_01`, `FX_Circle_01`, `FX_Cutout_Round_01`, `FX_Cutout_Round_01_VertexLit`, `FX_Cutout_Round_02`, `FX_Default_01`, `FX_Lightning_01`, `FX_Material_01`, `FX_Rock_01`, `FX_Shell_01`, `FX_Smoke_02`, `FX_Sparkle_01`, `FX_SphereGlow_01`, `FX_VertexLit_Blended_01_Dark` and `FX_Wind_01`. Each resolves to its source material. Native particle colour, lifetime gradients and same-shader instance tints supply the identity colour. Bone keeps its authored colours. |
| All In 1 ribbons and splashes | Removed the fix-11 shader assignment on `BlueBeam` / `8_Beam1.mat`. The demo strip is disabled. The original `OrbSpark` and `BlueFireTrail` charge slots remain. Ghost Trail, Ice Projectile, Ice Muzzle Flash, Thick Smoke and Water Splash use their own materials on retained layers. Removed the render-queue replacement formerly applied to the Blood Ray pack splat. |
| Unconverted demo particles | Main's conversion audit skips the Kevin Iglesias demo. `HumanSpellcastingAnimations_Spell_Ice_Spikes`, `HumanSpellcastingAnimations_Spell_Ice_Sparks` and `HumanSpellcastingAnimations_Spell_Smoke_Ice` still use `Particles/Standard Unlit`. The three Synty blood splat roots reference Unity built-in material 10754. Water Splash's carrier references built-in 10308. Incompatible layers are suppressed. Blood Ray spray, Red Tide spray and the Bloodstones cut use separate project-owned contact effects when their source renderer is suppressed. |
| Glacier Heart | `HOVLCrystalPiese` and its chips use `Ice4lf`, the material Hovl pairs with that mesh in Sword Slash 15. The default crust, darts and wake use the approved Fortress `SM_Prop_Crystal_01` and `PolygonDarkFortress_Mat_01_A` while the Kevin finish is legacy. The Kevin option uses its six original mesh/material pairs when converted. Cold fissures are separate geometry. |
| Trees, skulls, tusks and staves | Hanging Tree and the Dark Fantasy skull use `PolygonDarkFantasy_01_A`. The seven Fortress briars keep `Thorns`. The alternate Fortress skull keeps `PolygonDarkFortress_Mat_01_A` and the battle-skeleton option keeps its skinned renderer's submesh slots. Comparison ribs and horns keep `PolygonDungeonRealms_01_A`. The four staves keep `PolygonDungeonRealms_01_A`, `PolygonDarkFortress_Mat_01_B` or `PolygonDarkFantasy_01_A`. The socket overlay draws only on gem facets. |
| Project-owned art | Grave Spikes uses the project tusk `M_BoneSpike_Main_a`. The Hewn/Sigil darts and `M_ShieldPlate` are project meshes. The Blood Ray ribbon, small socket/eye meshes and added trails are procedural. The added impact, rime, soil and glow layers use project textures, including the Round 3 masks. The custom crystal shader is used on the project Witchmark and Bloodstone geometry. |
| Robe | The default uses the shipped `FantasySorcerers_03` material through the same Sidekick preset resolver as the Knight. Database preset 341 supplies olive torso swatches `#698445` and `#465A2C`. The other robe selections use shipped sets 06, 02 and 05. The runtime and outfit comparison both use the preset directly. |

**Layer cuts and timing**

| Source | Layers and reason |
|---|---|
| Staff Bolt | Cut `bolt.tail/GhostSphere` (demo carrier), `bolt.cast/triangle` and `bolt.burst/stamp` (geometric marks). Duplicate `bolt.tail/DropSmoke` can lose the single mist slot. Duplicate `bolt.hit/core` and `bolt.burst/core` can lose the contact-flash slot. The live core, halo, `Trail` and `TrailDark` remain eligible. |
| Hoarfrost and Glacier Heart | Cut `hoarfrost.end/star`, both Glacier `SnowFlakes` sprites and `glacierheart.hit/stamp` (marks). Cut `glacierheart.dart/Head` (duplicates the fitted icicle). `hoarfrost.end/puffs` and Glacier dart/burst `IceFlares` can lose the mist or flash slot. The previous solid-sphere steam donor `FX_Steam_01` remains excluded. Disable the loose FBX renderer when fitting the same Hovl core. At the final break use one muzzle burst. |
| Glacier Heart demo ice | On the present Kevin materials, suppress `Ice (1)` through `Ice (6)`, the six `IceSparks` emitters, `Smoke` and `SmokeBig`. The empty `Human_Spell_Ice` root supplies no visible material. Native Fortress chips mark suppressed ice seats within the actual break radius. Smoke layers also compete for the single mist slot if the primary materials become compatible. |
| Glyph and Witchfall | `glyph.smoke/FX_Poison_Purple_Smoke_01`, `glyph.wither/FX_Smoke_Black_Small_01` and `glyph.earth/FX_Smoke_Small_Dark_01` can lose the mist slot. Witchfall retains the lightning root. Pack light components are disabled. |
| Blood Ray and Red Tide | Cut `ShootAura`, `Charging Distortion` and `ChargeSphere` (demo charge envelope), and `BlueBeam` (duplicate strip). Cut `redtide.splash/Rings` and `Shockwave` (ground circles). `SmokeWater`, `redtide.skid/FX_Trail_Dust_01` and `redtide.hit/puffs` can lose the mist slot. Only the unused Water Splash carrier is eligible for the built-in-material cut. Its native splash children remain independent. |
| Blood contacts and orbit | Conditionally suppress `bloodray.splat/FX_BloodSplat_FX`, `redtide.splat/FX_BloodSplat_01` and `bloodstones.cut/FX_BloodSplat_Small_01` for their incompatible built-in material. Disable the home-made full `shields` ring because each orbit seat carries one plate. |
| Grave Spikes and Marrow Shards | Cut `spikes.row/main` and `sides` (duplicate tusks), `spikes.hit/stamp` and `shards.needle/ring` (marks). `shards.hit/FX_Impact_Small_Dust_01` can lose the mist slot. |
| Charnel Skull | Cut `charnelskull.trail/FX_Missile_01` (duplicate body) and `FX_Missile_Explosion_01`, `FX_Missile_Explosion_Blast_01`, `FX_Missile_Explosion_Debris_01`, `FX_Missile_Explosion_Flash_01`, `FX_Missile_Explosion_Smoke_01` and `FX_Missile_Explosion_Smoke_02` (the skull has its own bounce and break). `charnelskull.bounce/FX_Impact_Dust_01` and `charnelskull.break/dust` can lose the mist slot. |

The kit's existing scale caps are retained. The authored lifetime curves can now run inside their carriers. The three delays intentionally shortened are `redtide.pull/FX_PowerDraw_Electricity_01` from 1.00 to 0.08 s, `spikes.row/crumbs` from 0.74 to 0.15 s and `bloodstones.drip/mark` from 0.30 to 0.07 s. Witchfall primes its authored time-zero burst and checks the live root for its close shot. Per-cast mist and contact-flash cuts depend on overlapping casts. The exact rejected source and reason are logged as `[SorcLayerCut]`.

**Sync and changed files.** The sync restored a Knight-only training bootstrap and spell stubs in several shared files. The Sorcerer sandbox now restores its training campaign before battle creation, registers the missing four skill definitions and spell cards, opens the Sorcerer picker, and owns its cast input, witness formation and optional staff pose through Sorcerer scripts. Automated look tests skip writes to hero slots. Normal player builds exclude those adapters.

All paths below are relative to `Assets/Gravemarch/Core/Scripts` except the handoff itself.

| Location | Changed files |
|---|---|
| `Sandbox/` runtime | `HeroBody.Sorcerer.cs`, `SandboxArena.Sorcerer.cs`, `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererLookPass.cs`, `SandboxArena.SorcererLooks.cs`, `SandboxArena.SorcererTest.cs`, `SorcererCatalogue.cs`, `SorcererFx.cs`, `SorcererProps.cs` |
| `Sandbox/` additions | `SorcererSkills.cs`, `SorcererHeroPicker.cs` and their two Unity `.meta` files |
| `Sandbox/` shaders | `SorcererCrystal.shader`, `SorcererStaff.shader` |
| `Editor/` | `SorcererSandboxBuild.cs`, `SorcererSandboxBuild.Bone.cs`, `SorcererSandboxBuild.Gates.cs`, `SorcererSandboxBuild.Looks.cs`, `SorcererSandboxBuild.Options.cs` |
| Handoff | `docs/sorc_commands.md` |

## Look 13

Build the inventory lane with `GMSandboxBuild.Player` and run `.\Tools\RunSandbox.ps1 -Mode SorcererLookTest`. The lead's Look 12 player log counted 7/7 Witchmark layers while only 0.07% of the frame changed. The Knight cover budget was charging whole renderer rectangles, including the empty space around orbiting chips and through long trails. Look 13 keeps the authored bursts and sub-emitters, simulates off-camera casts, and measures the finished Sorcerer pixels. The build carries URP particle replacements for legacy materials, including Witchfall's lightning mask.

| Skill | Look 13 change or retained proof |
|---|---|
| Staff Bolt | Restores the 0.78 m flight core and its bright centre. The flight shot requires live core, halo and both moving rune trails. |
| Rime Lance | Seats the authored 2.8 m spear on the travelling projectile. The capture waits for both spear and chips. |
| Hoarfrost Field | Each of the 18 base clusters starts its burst as the growth wave reaches its seat. The local-space crystals grow and sink with the field. |
| Glacier Heart | Retains the 2.4 m cluster, volley and crust. The proximity check follows the moving centre of the spell. |
| Witchmark | The violet seeker uses lit facets and an emissive rim. Its close frame requires the dart and a live orbit or chips. |
| Withering Glyph | Both Hanging Tree and Witherbriar use the selected ground centre for their visibility check. The bark, veins and spring witnesses retain their earlier proofs. |
| Witchfall | The owned lightning mask draws on a vertical billboard anchored at the victim. The 12 m shot centres on the strike with the gameplay lens. |
| Blood Ray | Retains the fix-11 band, width and colour measurements. The visibility pass isolates the current cast from unrelated pooled effects. |
| Red Tide | The wave layers stay visible through the outward push. The proof moves the hero's controller with the witness formation and searches more reachable positions for both ranks. |
| Bloodstones | Three lit crystals use a wine body (#8A2A40), blood shadow (#4A1022) and a small tip glint (#F0D9DE). Only the trailing tip stretches. Cuts and drips use the blood pigment value. |
| Grave Spikes | Retains the seven ivory tusks and native debris. The visibility check uses the centre of the damaging row. |
| Marrow Shards | Retains the Count fan, needle masks and impact. The shot and peak probe include the authored moving layers. |
| Charnel Skull | Retains the 0.70 m skull and its textured bone finish. The socket dots receive the body light and the eyes carry their teal emission map. |

At 1920 x 1080 and 22 m, the test compares the same frame with the current spell shown and hidden. It saves the pair with the highest touched percentage. On that frame, `visible=true` requires at least 0.4% touched for a single-target spell or 1.5% for an area spell, plus a changed pixel within 3 m of the release target or active area centre. A depth-clipped on/off pair checks proximity. A projectile that merely lines up with a distant target cannot qualify.

Solid coverage counts changed pixels that transmit less than half the calibrated background difference. The black and white backdrops retain scene depth, including terrain. Failed calibration fails the trial. The previous touched, solid, white and enemy limits still apply. `reservedPixels` counts newly pink or magenta changed pixels on the worst sampled frame, excluding the existing background and the approved near-neutral glint. A nonzero count fails the colour check.

**Verification.** Standalone Roslyn compiled the sandbox player, both non-sandbox player configurations, editor runtime and editor tools against Unity 6000.6.5f1. DXC compiled both stages of the crystal and probe shaders. The source audit found 62 Sorcerer references and 34 Knight references with distinct GUIDs. Recounting the 13 saved Look 12 peak PNG pairs put 11 below the new floor. Only Hoarfrost (1.65%) and Blood Ray (1.28%) cleared their respective touched thresholds in those older frames. Look 13 visibility, colour and framing await the lead's player captures.

**Changed files.** Under `Assets/Gravemarch/Core/Scripts/Editor`, this pass edits `SorcererSandboxBuild.cs` and `SorcererSandboxBuild.Bone.cs`. Under `Sandbox` in the same scripts directory, it edits `SorcererFx.cs`, `SorcererCatalogue.cs`, `SorcererProps.cs`, `SandboxArena.Sorcerer.cs`, `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererTest.cs` and `SorcererLookProbe.shader`. It adds `SandboxArena.SorcererLookPass.cs` and `SorcererCrystal.shader` with their Unity metadata. This handoff is in `docs/sorc_commands.md`. Look 13 adds no layer exclusions or cast clips.

## Look 12 - Sorcerer battle effects

The lead builds with `GMSandboxBuild.Player` and runs `.\Tools\RunSandbox.ps1 -Mode SorcererLookTest` from the inventory lane. The test samples each cast at 1920 x 1080 with the gameplay lens, 22 m from the hero. The normal skill views, Blood Ray colour proofs and B-key Glyph comparison are still available.

| Skill | Look 12 change |
|---|---|
| Staff Bolt | Violet core and halo use the Step8 masks. Head and shaft Domains shift the two authored trail gradients independently. |
| Rime Lance | The ice spear, chips and evolved streak retain their individual finishes and burst timing, including the evolved puff within the mist budget. |
| Hoarfrost Field | The field keeps its growing crystals, restores the rime tick layer and ends with a capped ice puff. |
| Glacier Heart | The 2.4 m rolling cluster, regrowing darts and ground crust use Synty's prop lighting and Ice4 fissures. The cluster glows without a point light. One soft smoke emitter trails it. |
| Witchmark | The violet seeker carries its orbit and chips. Its impact keeps the authored splat and limited puffs. |
| Withering Glyph | The Hanging Tree keeps its Synty bark and violet vein overlay. B selects Witherbriar with the Fortress thorn atlas, normals and cutouts. The armed mist sits at the patch edge. |
| Witchfall | The overhead mark restores its drips. The strike and arcs retain their pack materials, with a pale violet core and capped impact dust. |
| Blood Ray | The fix-11 wine band keeps its feathered masks and overlay. The charge, spray and heal use their pack materials. The spray draws above the band. |
| Red Tide | Wine splash, streaks and drops follow the expanding wave. Mist and contact flashes have cast budgets. Push distances and timing use the existing combat path. |
| Bloodstones | Each standing orbit carries one tangential plate with the source material. Cuts and drips use the blood palette and authored emission. |
| Grave Spikes | The seven ivory tusks use a root-to-tip colour map on the Synty prop shader. Clods, crumbs and floor dust use their bone source colours. |
| Marrow Shards | The needle and impact shift to the ice palette. The impact keeps its authored dust within the body-height limits. |
| Charnel Skull | The 0.70 m skull and teal eye seats use the battle skeleton finish and its actual colour-map slot. The smoke thread, bounce and break keep their bone source colours. |

**Layer cuts.** These names are relative to the owned source in the kit table. The build still checks source presence and unique GUIDs against the Knight.

| Source | Cut or adaptation |
|---|---|
| `bolt.tail`, `bolt.cast`, `bolt.burst` | `GhostSphere` is the trail demo's carrier. `triangle` and `stamp` are geometric marks. |
| `hoarfrost.end` | Cut the `star` sprite. |
| `glacierheart.dart`, `glacierheart.hit`, `glacierheart.burst`, `glacierheart.steam` | Cut both `SnowFlakes` sprites, the hit `stamp`, and the projectile `Head` already represented by the fitted icicle. Replaced Dungeon Realms' default-material steam spheres with the owned All In 1 `Thick Smoke/Smoke` billboard. |
| `bloodray.beam` | Cut `ShootAura`, `Charging Distortion` and `ChargeSphere`. The fitted ribbon uses the `BlueBeam` seat. |
| `redtide.splash` | Cut `Rings` and the circular `Shockwave`. |
| `spikes.row`, `spikes.hit`, `shards.needle` | Cut `main` and `sides` where they duplicate the tusks, the hit `stamp`, and the needle's `ring`. |
| `charnelskull.trail` | Cut `FX_Missile_01` and the `FX_Missile_Explosion_` body, blast, debris, flash and two smoke layers. The skull supplies the moving body and owns separate bounce and break effects. |

`[SorcLayerCut]` identifies rejected source layers, including prohibited material or texture shapes and surplus mist or flash emitters. All Sorcerer pack lights are disabled. The two floor-dust sources use the low envelope with a 0.5 m ceiling. Unconfined clouds use the high envelope.

**Reading the capture.** Each `[LookPass]` line reports the peak sampled touched frame, its solid and near-white pixel percentages, the number of enemies that failed for over 100 ms, and the number of distinct source renderers observed playing out of those encountered during that cast. The test writes the corresponding `*_peak22m_on.png` and `*_peak22m_off.png` under `docs/shots/sorc`. It samples every second simulated frame at 60 fps. Solid coverage comes from the fraction of background light transmitted through the effect over black and white scene geometry. The enemy test uses depth-tested visible mesh IDs and display luminance from the normal on/off pair.

The test fails above 25% touched (30% for Hoarfrost, Glacier Heart, Glyph, Witchfall, Red Tide and Grave Spikes), 8% solid or 2% white, or on sustained enemy failure. It also checks for visible spell and enemy samples. Standalone Roslyn compilation passed for the sandbox player, both non-sandbox player configurations and both editor assemblies. DXC compiled the vertex and fragment stages for the wine band, tree veins and capture probe against the lane's URP headers. The peak values and the graded Blood Ray hue require the lead's player run.

### Files changed in Look 12

Paths in the table are relative to `Assets/Gravemarch/Core/Scripts`.

| Directory | Files |
|---|---|
| Scripts root | `FxPool.cs`, `KnightFxLimits.cs`, `KnightFxSources.cs` |
| `Editor` | `SorcererSandboxBuild.cs`, `SorcererSandboxBuild.Bone.cs`, `SorcererSandboxBuild.Looks.cs`, `SorcererSandboxBuild.Options.cs` |
| `Sandbox` runtime | `SorcererFx.cs`, `SorcererCatalogue.cs`, `SorcererProps.cs`, `HeroBody.Sorcerer.cs`, `SandboxArena.Sorcerer.cs`, `SandboxArena.SorcererEffects.cs` |
| `Sandbox` capture and shaders | `SandboxArena.CameraCapture.cs`, `SandboxArena.SorcererTest.cs`, `SorcererMask.shader`, `SorcererSurface.shader`, `SorcererLookProbe.shader` and its `.meta` |

The handoff is in `docs/sorc_commands.md`. The former staff shader has no build or runtime references.

## Fix 11 · Blood Ray

The tint conversion discarded AllIn1’s separate `_MaskTex`, and the replacement shader held opacity almost constant across 82% of the ribbon while its overlay drew over the droplets.

The Fix 8 build and `SorcererLookTest` commands produce both mid-hold views. For each PNG, `[RayColour]` reads the rendered core pixel and `[BloodRayProof]` reports mean on/off RGB differences at the centre, ±0.30 m and ±0.55 m across 40 stations. Values use the largest absolute channel change on a 0–255 scale. The edge must measure below half the shoulder, and the shoulder below the centre.

## Fix 10 · Blood Ray

Fix 9 feathered most of the ribbon to near transparency and boosted the narrow core by 3.0–4.1×, leaving a bright pink line through the crowd.

The build and `SorcererLookTest` commands under Fix 8 capture the same two mid-hold PNGs. For each view, `[RayColour]` logs the saved midpoint pixel's hue in degrees and saturation and value in percent (pixel origin at bottom left). `[BloodRayProof]` checks the core and both sides of the body at ±0.45 m against the same frame with the ribbon hidden.

## Fix 9 · Blood Ray

Fix 8's dim, alpha-blended core used the default depth test, so skeletons hid the ribbon through the crowd while the hit splashes stayed visible.

The beam starts at the animated staff tip and rises to at least 1.95 m above the hero's feet at the 10 m endpoint. The overlay uses premultiplied blending, a feathered `#5A1426` body at 56–64% central opacity, and an emissive `#B0304A` core. Fix 9 supersedes section 1.7's original dark-core palette for the held beam.

**Measured fix 8 baseline.** In the existing 1920×1080 player PNGs, bright wine covered **0/40** sampled positions at 22 m (3/200 pixels) and **0/40** at 12 m (2/200 pixels). These are colour-only measurements along the estimated line through the crowd. In top-left pixel coordinates the segments ran from (1069, 815) to (906, 405) and from (1034, 673) to (859, 227). Each position had five samples across the line, spaced two and three pixels apart respectively. A position required three pixels with R ≥ 110, R − G ≥ 24 and B − G ≥ 4.

**Rebuilt-player proof.** Run the build and `SorcererLookTest` commands below. The test saves `skill_07_bloodray.png` and `skill_07_bloodray_close.png` mid-hold, then uses each saved frame's RGB buffer for its comparison. Each view is rendered again during the same simulation frame with only the ribbon hidden. The two `[BloodRayProof]` lines in `Temp/saves_sorc/SorcererLookTest/player.log` report the mean maximum RGB-channel difference (0–255), visible wine stations out of 40, and longest gap in stations. The test requires all 200 samples on screen, at least 38 visible stations along the projected 10 m span, and at most one consecutive missed station. Each visible station needs three bright wine pixels that differ by at least 20 levels from the ribbon-off frame. New PNGs and their measured deltas require the lead's rebuilt player.

The runtime changes are in `SandboxArena.cs`, `SandboxArena.Sorcerer.cs`, `SandboxArena.SorcererEffects.cs`, `SorcererFx.cs` and `SorcererMask.shader`. The two-view check uses `SandboxArena.SorcererTest.cs` and `SandboxArena.CameraCapture.cs`. All five standalone C# configurations and both DirectX shader stages compiled. The cast uses the existing clips.

## Fix 8 review

- **Glacier Heart.** The 1.70 m fit, rim-only core emission and narrow dart trails lost definition at 22 m. Both crust options now fit 2.40 m tip to tip, with emissive Ice4 fissures, a pale Fresnel rim on the blades, an ice-blue point light, larger darts and ground crust that fades over 1.5 s.
- **Blood Ray.** The demo mesh and 97% opacity across most of its width gave the beam a solid silhouette. A camera-facing ribbon now blends a feathered dark-wine wash with a narrower wine core, each scrolling outward at a different speed. Its width pulses, droplets peel away along the beam, foes shed wet splashes on hit, and a flare follows the staff head.

The lead can regenerate the 1920×1080 pairs from the inventory lane with these commands.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMSandboxBuild.Player -SaveDir 'Temp\saves_sorc\editor' -Log 'Temp\saves_sorc\build.log'
if ($LASTEXITCODE -eq 0) { .\Tools\RunSandbox.ps1 -Mode SorcererLookTest }
```

| Moment | 22 m in `docs/shots/sorc/` | 12 m in the same folder |
|---|---|---|
| Glacier Heart mid-drift with both “One more dart” cards. The test keeps the crowd frame with the most live darts. Ties favour ice above skeleton height, then darts further from launch. | `skill_03_glacierheart.png` | `skill_03_glacierheart_close.png` |
| Blood Ray mid-hold, just after the damage tick over the crowd. | `skill_07_bloodray.png` | `skill_07_bloodray_close.png` |

Both views in a pair render on the same simulation frame. In `Temp/saves_sorc/SorcererLookTest/player.log`, `[GlacierProof]` reports the fitted diameter, top of the ice bounds above ground, skeleton height, dart count and live mist, chips and crust. `[BloodRayProof]` reports the ribbon width, scrolling texture, staff flare count and whether a solid mesh is enabled. `[SorcCrowd]` gives the living witness count for each spell.

The changed runtime files are `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererTest.cs`, `SorcererCatalogue.cs`, `SorcererFx.cs`, `SorcererProps.cs` and `SorcererMask.shader`. Editor sizing, materials and gate framing are in `SorcererSandboxBuild.cs`, `SorcererSandboxBuild.Bone.cs` and `SorcererSandboxBuild.Gates.cs`. This pass uses the existing cast clips and owned kit sources.

## Fix 7 review

- **Glacier Heart.** The 1.38 m opaque core hid the short crust, its Ice4 ramp painted whole faces pale, and the steam emitter drew solid mesh puffs. The rolling cluster now measures 1.70 m tip to tip, with a deep teal Ice4lf crystal, offset fissures and frost rims on twelve exposed blades, a soft world-space mist trail and falling ice chips.
- **Blood Ray.** The beam feathered away much of its hit width and put its lighter wine on the edges, while the drops used the generic facet shader. The held mesh now has a dense `#5A1426` body, a lighter scrolling central streak, soft edges and wine-shaded hit drops.

The Spellblade olive palette (`3`) remains the default. The primary crust uses the Kevin Iglesias ice mesh. Alternate B uses the owned Dark Fortress `SM_Prop_Crystal_01` because the former Hovl `IceSpikes2` fallback is also a dependency of the Knight's Headsman's Leap. The core and shedding chips use Hovl's `HOVLCrystalPiese`. The Dungeon Realms steam emitter uses Hovl's `Smoke17` mask. The sandbox build checks Glacier Heart's sources against the other kits' dependencies.

The lead's `GMSandboxBuild.Player` build and `.\Tools\RunSandbox.ps1 -Mode SorcererLookTest` regenerate these 1920×1080 player captures under `docs\shots\sorc`. Each pair uses the same frame.

| Cast moment | 22 m | 12 m |
|---|---|---|
| Glacier Heart among the crowd between dart volleys | `skill_03_glacierheart.png` | `skill_03_glacierheart_close.png` |
| Blood Ray over the crowd halfway through the hold, just after a hit tick on the base cast | `skill_07_bloodray.png` | `skill_07_bloodray_close.png` |

The player log records the living witness count for both casts. `[GlacierProof]` reports the fitted tip-to-tip diameter, core material and live mist and chip counts. `[BloodRayProof]` reports the held mesh width and scrolling texture. The build, flag and save paths are in the lead run below.

**Changed files.** Editor asset preparation and sizing are in `SorcererSandboxBuild.cs` and `SorcererSandboxBuild.Bone.cs`. The runtime changes are in `SorcererCatalogue.cs`, `SorcererProps.cs`, `SorcererFx.cs`, `SandboxArena.SorcererEffects.cs`, `SorcererSurface.shader` and `SorcererMask.shader`. Capture timing and checks are in `SandboxArena.SorcererTest.cs`. This pass also updates `docs/sorc_commands.md`.

**Verification.** Standalone Roslyn compilation passed for the sandbox player, both non-sandbox player configurations and both editor assemblies against Unity 6000.6.5f1. DXC compiled both changed shaders' vertex and fragment programs. The source audit resolved 94 distinct GUIDs and found no overlap between the designated Glacier Heart art and the other kits' dependencies. Fresh PNGs and visual sign-off await the lead's Unity build and player run.

## Fix 6 review

| Finding | Cause and correction |
|---|---|
| Withering Glyph | The shader discarded the thorn card alpha and source normals and painted the upper quarter lavender. Both props now use their own cutout albedo and normal maps, dark wood, localized violet veins and the Glyph's own smoke, motes and spring pulse. B selects between the two forms and the Hanging Tree starts selected. |
| Glacier Heart | The core was only 1.10 m before fitting, with black emission and Fresnel, and the trial took a timed frame in a solid pack. Both crust choices now fit a 1.70 m envelope measured from their mesh vertices, with a fuller glossy ice core, textured inner light, and a mid-drift capture between volleys. |
| Charnel Skull | The 0.45 m shell and fixed-depth eyes made the face hard to see. The 0.70 m shell uses stained URP Lit bone, and the socket and eye positions follow the selected mesh's surface. The 12 m player capture checks the shell material, width and visible teal pixels from both eyes. |
| Blood Ray and Red Tide captures | Formation selection discarded partial layouts, Blood Ray rejected 24 living targets, and a Red Tide witness exception interrupted the spell before release. The harness keeps the best reachable layout, targets at least 24, reserves captain and Lord positions, and captures the push from a fixed camera before reporting any shortfall. |
| Red Tide skids | The dust colour took the generic effect-material path. The skid now uses its owned mask and alpha-blended dark wine `#5A1426`. |
| Palette sheet | The front camera shared the five-skeleton battle setup and the 22 m views were reduced into short tiles. The top row now fits four clean portraits and the bottom row shows the same four palettes at 12 m beside three skeletons. |

The editor and player commands below regenerate the evidence in this lane. In `Temp/saves_sorc/SorcererLookTest/player.log`, `[GlacierProof]` reports the live drift age, rotated renderer bounds and core material. `[SkullProof]` reports the measured width, lit material check and number of visible eyes. Compare `redtide_before_12m.png` with `redtide_500ms_12m.png` and the per-enemy distances in `redtide_distances.tsv`.

### Fix 6 files and validation

| Location | Changed files |
|---|---|
| `Assets/Gravemarch/Core/Scripts/Sandbox` | `SandboxArena.Sorcerer.cs`, `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererTest.cs`, `SandboxArena.CameraCapture.cs`, `SorcererCatalogue.cs`, `SorcererFx.cs`, `SorcererProps.cs`, `SorcererSurface.shader` |
| `Assets/Gravemarch/Core/Scripts/Editor` | `SorcererSandboxBuild.cs`, `SorcererSandboxBuild.Bone.cs`, `SorcererSandboxBuild.Gates.cs` |
| `docs` | `sorc_commands.md` |

The larger ice core uses the luminance of the owned Ice4 texture on a blue-to-pale Frost ramp. Its opaque URP Lit material supplies gloss and emission. The full crust determines the final scale. The skull keeps the owned prop mesh and uses 4.3 cm teal points seated on its sockets. This pass registered no clips and added no effect prefab sources.

Standalone Roslyn compilation passed for the sandbox player, both non-sandbox player configurations and both editor assemblies against Unity 6000.6.5f1. DXC compiled the forward, shadow and depth vertex and fragment programs. The 94 existing source GUIDs resolved uniquely, and all eleven Glyph props reference an owned albedo and normal map. These checks cover source and assets. The saved PNGs and player log still describe fix 5. The lead's Unity run supplies the fix 6 captures and visual sign-off.

## Lead run

Use PowerShell in the inventory lane. The editor gates write to `docs\shots\sorc_options\`. The two player tests use separate saves in `Temp\saves_sorc\`. The look-test wrapper uses FFmpeg to assemble the Red Tide clip after it verifies the source frames.

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch'
$sorcSave = 'Temp\saves_sorc\editor'
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuild.RegisterSorcererCasts -SaveDir $sorcSave -Log 'Temp\saves_sorc\register.log'
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMSandboxBuild.CheckClips -SaveDir $sorcSave -Log 'Temp\saves_sorc\clips.log'
foreach ($gate in 'RenderGlyphGate','RenderGlacierGate','RenderBloodRayGate','RenderRedTideGate','RenderSkullGate','RenderPaletteOptions','RenderWizardOptions') {
    .\Tools\RunUnity.ps1 -Method "Gravemarch.CoreEditor.SorcererSandboxBuild.$gate" -SaveDir $sorcSave -Log "Temp\saves_sorc\$gate.log"
    if ($LASTEXITCODE) { throw "$gate failed. See Temp\saves_sorc\$gate.log" }
}
```

| Editor method on `SorcererSandboxBuild` | Evidence and decision |
|---|---|
| `RenderGlyphGate` | A and B armed and sprung among 35 skeletons at 22 m and 12 m. The log gives the measured stem bounds and checks the centre width. If the central wither smoke obscures foes, set `$env:GM_SORC_THIN_SMOKE='1'` for the next gate and build. |
| `RenderGlacierGate` | Both crust sources beside a skeleton at three rotations, before any darts. A uses the six Kevin Iglesias emitters' meshes. Select B with `$env:GM_SORC_ICE_PICK='B'` only if A fails the silhouette check. The log gives the rotated bounds. |
| `RenderBloodRayGate` | A, B and C at entry, hold and a 45-degree turn, each at both distances. `ray_hold_sheet.png` labels palm gaps and shaft angles. `ray_hold_pick.txt` carries the first candidate within 3 cm at both palms and 10 degrees at the head during the hold and turn into the next build. If the arm clips beard or robe, review the next candidate in A/B/C order and set `$env:GM_SORC_RAY_PICK='B'` or `'C'`. C is the final fallback. Check running sideways in the player. If the legs slide, rebuild with `$env:GM_SORC_RAY_STRAFE='1'`. |
| `RenderRedTideGate` | Both views of a moving skid. The gate measures particle geometry throughout 0.30 s of travel and requires a visible streak at most 0.50 m wide. |
| `RenderSkullGate` | Three turning 0.70 m skulls at 22 m and 12 m. Keep Dark Fantasy 01 unless Fortress 02 or the actual Risen Soldier head has clearer sockets. Use `$env:GM_SORC_SKULL_PICK='2'` or `'3'` for a selected alternative. |
| `RenderPaletteOptions` | Four clean front three-quarter portraits, four 12 m field views with three skeletons, and `palette_sheet.png`. Spellblade olive (`3`) is the owner's default. `GM_SORC_PALETTE` accepts `1` through `4` for the four build-time families. |
| `RenderWizardOptions` | Regenerates the eight earlier wizard options, including the first front and battle frames. The first request warms the camera and the capture checks for the red-cloth/black-field failure. |

With the selected gates reviewed, run the following in the same shell.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMSandboxBuild.Player -SaveDir $sorcSave -Log 'Temp\saves_sorc\build.log'
.\Tools\RunSandbox.ps1 -Mode SorcererTest
.\Tools\RunSandbox.ps1 -Mode SorcererLookTest
```

### Fix 5 causes and fixes

| Finding | Cause and correction |
|---|---|
| Withering Glyph | The Step8 mesh, letter mask and dome produced the rejected ground mark. The trap now raises seven lit thorn props or a single ash-shedding tree. Both repeat the tip flash on Mastery snaps. |
| Glacier Heart | A 0.60 m navy sphere, electrical arcs and sprite head gave the projectile little visible mass. A 1.10 m textured core rolls with twelve icicles, a point light and a steam wake, then breaks into four solid pieces. |
| Blood Ray | The two-palm load was held on a single frame with an upright staff. Polearm entry and exit now bracket a separate upper-body hold with shaft placement, grip and recoil. |
| Red Tide | Ordinary-hit flinch suppression swallowed knockback during wind-ups or recent flinches. An explicit stagger starts a wall-checked 0.30 s cubic throw, with rank resistance, personal hit-stop, camera shake, nine moving plumes, skid trails and one body-hit sound. |
| Charnel Skull | The staff shader flattened the swatched atlas with a clamped light term. The skull now uses the battle skeleton's URP Lit material with a baked 5 cm object-space beam-noise stain, dark cavities and two small emissive eyes. |
| Playable robes | The earlier builder used outfit 03 and the indigo palette. Look 1 now uses outfit 01, skirt 01, beard 02 and wide hat 03, with Stormcoast cloth, leather, brass and pale gold. |
| Wizard option 1 render | The first cold URP request was written directly to disk. The old sheet shows the same outfit rendering normally in slot 7 while slot 1 also loses background lighting. The capture now warms and synchronizes the camera first, retries the bad colour signature and fails if it persists. The underlying Unity first-frame behaviour still needs the lead rerun. |
| Crowd evidence | Older trials used sparse lanes, four Skull targets and a single Red Tide frame. The revised trials stage and count living witnesses, capture both distances, and measure each Tide landing from its own starting position. |

### Player proof and source checks

`SorcererLookTest` requires **164 fresh PNGs, two TSVs and the encoded Red Tide clip**. The A/B Glyph files include armed and sprung pairs. The numbered Glacier Heart, Blood Ray and Charnel Skull pairs target 24 or more living foes. Red Tide records before, impact, +0.15 s and +0.50 s at both distances, and sixteen consecutive 30 fps views in `redtide_push.mp4`. Its TSV and player log give start radius, travel, end radius and expected travel per enemy. The test requires at least 24 horde bodies starting in reach, a captain and a Lord. Horde must finish at least 6.5 m away, the captain must travel 35% and the Lord must stay put. The test also checks the shared immovable-motion counter.

The combined [source inventory](sorc_fx_unique.tsv) contains 27 Knight prefabs, 62 Sorcerer prefabs and five Glacier mesh, material and texture references. Each GUID resolves to a different owned asset. The tests write the combined audit to `fxtest_unique.txt` in the isolated save folder. All seven thorn prefabs and their model GUIDs were checked against all twelve battle scenes.

The hold-only strafe substitute uses the six directional StrafeRun takes actually present. Straight forward and backward use the pack's corresponding Run01 takes. All primary effect sources are present. The crust uses the source ice texture with an opaque tip-emission shader. The bone atlas bakes the object-space dirt into face UVs so the skeleton's own lighting and shadow shader can render it.

### Fix 5 files

| Directory | Files |
|---|---|
| `Assets/Gravemarch/Core/Editor` | `GMCoreBuild.cs`, `GMSandboxBuild.cs` |
| `Assets/Gravemarch/Core/Scripts` | `Anim.cs`, `BuildData.cs`, `Enemy.cs`, `Horde.cs`, `KnightFx.cs`, `Skills.cs`, `TwoHandGrip.cs` |
| `Core/Scripts/Editor` | `KnightLooksBuild.cs`, `SorcererSandboxBuild.cs`, `SorcererSandboxBuild.Looks.cs`, `SorcererSandboxBuild.Options.cs`, new `SorcererSandboxBuild.Bone.cs` and `SorcererSandboxBuild.Gates.cs` with metadata |
| `Core/Scripts/Sandbox` | `SandboxArena.cs`, `SandboxArena.Sorcerer.cs`, `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererLooks.cs`, `SandboxArena.SorcererTest.cs`, `HeroBody.Sorcerer.cs`, `SorcererCatalogue.cs`, `SorcererFx.cs`, `SorcererMask.shader`, `SorcererStaff.shader`, new `SorcererProps.cs` and `SorcererSurface.shader` with metadata |
| `Tools` and `docs` | `RunSandbox.ps1`, `sorc_commands.md`, `sorc_fx_unique.tsv` |

Standalone Roslyn compilation passed for the sandbox player, both ordinary player configurations, editor runtime and editor tools against the Unity 6000.6.5f1 references. DirectX Shader Compiler passed the vertex and fragment stages for the three sandbox shaders. The wrapper parsed, all 166 expected filenames were distinct, and the cubic throw and scatter bounds passed numerical checks. Unity import, scene baking, actual displacement, the owner palette choice and visual gate acceptance remain for the lead's run.

## Launch and prove

Run each interactive mode separately. The wrappers check for a running player under the main project's `Build` or `Build_previous` before launch. The two test modes wait for the player to exit and expect thirteen successful spell rows.

| Launch | Player flag | Entry point |
|---|---|---|
| Double-click `Builds\Sandbox\Gravemarch.exe` | none | Open the Sorcerer training field |
| Double-click `Builds\Sandbox\Play Sorcerer Sandbox.bat` | `-sandboxsorc -savedir "<player directory>\save"` | Open the same field with the protected-player check |
| `.\Tools\RunSandbox.ps1` or `.\Tools\RunSandbox.ps1 -Mode Sorcerer` | `-sandboxsorc` | Open the Sorcerer field |
| `.\Tools\RunSandbox.ps1 -Mode HeroPicker` | `-sandboxpick` | Open the two cards over the Sorcerer field |
| `.\Tools\RunSandbox.ps1 -Mode SorcererTest` | `-sandboxsorctest` | Cast each skill against a fresh group, log releases and exit |
| `.\Tools\RunSandbox.ps1 -Mode SorcererLookTest` | `-sandboxsorclooktest` | Run the spell test, capture the effects, equipment and picker, then exit |

Interactive modes use `-savedir Builds\Sandbox\save` resolved to an absolute path. Hero cards use separate `arena_knight.json` and `arena_sorcerer.json` slots there. Choosing **Start a new one** requires holding the confirmation button and carries the hero's runes and unlocked looks forward. The Sorcerer campaign buttons open his training slot. The Knight card shows his portrait and saved campaign for inspection. Battle and level come from that slot. The training horde uses the existing quiet-arena rules, which suppress campaign rewards and progression.

Each test uses an isolated `-savedir Temp\saves_sorc\<Mode>` inside this copy. Its `player.log` and `sandbox_casts.log` stay there. Each spell reports `[SorcFx] <skill> layers=<n> missing=<n>`. Layers count distinct retained renderer names per effect source observed while that skill played. This is a runtime wiring check. Camera visibility and readability require reviewing the frames.

## Controls and cast clips

| Key | Skill | Animation library key |
|---|---|---|
| Left mouse | Staff Bolt | `k_c_bolt`, release 0.383 s |
| F1 | Rime Lance | `k_c_direct` |
| F2 | Hoarfrost Field | **`s_c_spread`**, 0.450 s |
| F3 | Glacier Heart | **`s_c_push`**, measured on the humanoid rig by the generator |
| F4 | Witchmark | `k_c_call`, 0.633 s |
| F5 | Withering Glyph | `k_c_ground`, 0.433 s |
| F6 | Witchfall | **`s_c_call_down`**, 0.633 s |
| F7 | Blood Ray | `s_c_ray_in` over 0.30 s, `s_c_ray_a` (polearm), `s_c_ray_b` (rifle) or `s_c_ray_c` (staff-hand load), then `s_c_ray_out` over 0.20 s |
| F8 | Red Tide | `k_c_omni` |
| F9 | Bloodstones | Persistent orbit, no cast clip |
| F10 | Grave Spikes | **`s_c_staff_strike`**, 0.433 s. Rolling also produces spikes |
| F11 | Marrow Shards | Independent fire, no cast clip |
| F12 | Charnel Skull | **`s_c_throw`**, 0.750 source seconds at 1.6× playback |

The five bold keys came from the original build. Their source takes, in table order, are `HumanM@MagicAttackOmni02`, `HumanM@MagicAttackDirect2H02`, `HumanM@MagicAttackCall1H02_L`, `HumanM@MagicAttackGround01_R` and `HumanM@ThrowBall01_L`. The carried stance is `s_idle_cast`. Animation assets that need a generated copy use the existing generator.

| Control | Action |
|---|---|
| B | Switch Withering Glyph between Witherbriar (A) and The Hanging Tree (B, default) |
| T | Toggle automatic casting of the full kit. The spell rows remain available for individual auditions |
| K | Cycle Hedge sorcerer, Grave scholar, Witch-warden and Gravecaller. Their unlock milestones are start, 1, 3 and 5 Lord wins. The audition picker exposes all four |
| N / M | Cycle the head / shaft socket independently through empty and the 12 Domain/grade combinations |
| J / U | Grant a rune / open the editable RUNES tab |
| P | Open the two-card hero picker |
| 1 / 2, left / right, D-pad | Focus the Knight or Sorcerer card |
| Enter / controller A | Enter the field from the Sorcerer card |
| Esc / controller B in picker | Close the confirmation or return to the field |
| WASD / Space / mouse wheel | Move / roll / zoom |
| H / [ / ] | Start or stop the horde / reduce or increase the active horde size |
| R / Backspace / C | Respawn the test crowd / clear the field / spawn a captain |
| G / V / + / − | Toggle invincibility / change shake mode / raise or lower the hero level |
| Tab / Esc in field | Toggle the sandbox HUD / quit the player |

## Capture output

The player writes into `docs\shots\sorc\` inside this copy.

| File pattern | Contents |
|---|---|
| `current_casts.tsv` | One row per skill with the library key, source release and observed clip time at release. The two animation-free skills are marked `none` |
| `skill_00_bolt.png` through `skill_12_charnelskull.png` | Thirteen 22 m mid-effect frames, in hotbar order |
| `skill_XX_<id>_close.png` | All thirteen skills at 12 m, rendered at the same simulation instant as their 22 m partners |
| `glyph_{a,b}_{armed,sprung}_{22m,12m}.png`, `bolt_mastery_impact.png` | Both trap concepts and phases, and the two-rune hit arc and Mastery burst on contact |
| `charnelskull_bounce.png` | The live skull meeting its first target at 12 m. The two numbered Skull frames show the preceding rising hop |
| `bolt_0_runes.png` through `bolt_2_runes.png` | Empty sockets, Grand Frost head only, and Grand Frost head with Greater Hex shaft |
| `bolt_crowd_<Domain>.png` | Twenty simultaneous bolts for each head Domain beside an elite and an enraged foe |
| `gate_staff_01_battle.png` through `gate_staff_10_close.png` | Battle and close views of the six Dungeon Realms, three Dark Fortress and one Dark Fantasy staff, in that order |
| `s_c_*_battle.png` and `s_c_*_close.png` | Six staff cast contact pairs, including Blood Ray entry |
| `look_1.png` through `look_4.png`, plus `look_*_battle.png` | Close and battle views of each outfit with empty sockets |
| `look_<1–4>_head_<00–12>.png` | 52 contact sheets covering all 676 ordered look/head/shaft combinations. Read shaft cells left to right, then top to bottom. Index 0 is empty. Indices 1-3 are Frost, 4-6 Hex, 7-9 Blood and 10-12 Bone. Within each Domain the order is Lesser, Greater, Grand |
| `peaks_greyscale.png`, `peaks_with_knight_references.png` | Sorcerer silhouettes, then a colour sheet with the nine existing `docs\fx_preview\current_*.png` Knight references |
| `hero_pick_1920x1080.png`, `hero_pick_1280x720.png` | Composited cards with live hero portraits. The test verifies resolution and checks visible text bounds before capture |
| `runes_1920x1080.png` | The editable staff RUNES tab for comparison with the cards |

The sheets and battle views are 1920×1080. The smaller picker proof is 1280×720. Review both Glyph silhouettes, the rolling core, the skull sockets, the beam grip and the measured Tide landings alongside the rune and outfit views.

## Owner play-test corrections (fix 4, historical)

| Item | Cause and fix |
|---|---|
| Sandbox launch | The no-flag route called the old menu and the picker could load a Knight arena. The sandbox now starts on Cold Harrow as the Sorcerer, saves beside the executable in `save`, and exposes the two cards through P. The Knight card is a preview. |
| Withering Glyph | The masked letters were fitted to a fixed 2.2 m plane, pulsed in opacity and disappeared just after the trigger. Their visible span now follows the damage radius, with 2.2? stroke emission, 18?19 cm ground clearance and full strength through the last thorns. |
| Grave Spikes | The vine demo emitted rock, blast and dust particles along the damage path. Seven solid ivory tusks now rise along each damage row in 75 ms apiece, hold until 320 ms, and sink over 240 ms. Each base emits three small dust puffs. |
| Robes | The hood and face attachment hid the features the owner expects from a wizard. Eight preview figures use the six owned outfits with uncovered faces, different hems, beards and two labelled wizard hats. The owner chooses before the four playable looks change. |
| Animation | The current casting takes were authored for empty hands. The accompanying inventory identifies the owned polearm holds, casting gestures, and locomotion candidates for a grip overlay. This pass registers zero clips. |

### Lead run

From the project root, run these in order, with the protected main player closed. Registration supplies the idle used by the option renderer and the build checks clip contacts again.

```powershell
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuild.RegisterSorcererCasts -SaveDir 'Temp\saves_sorc\editor' -Log 'Temp\saves_sorc\register.log'
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.SorcererSandboxBuild.RenderSpikeOptions -SaveDir 'Temp\saves_sorc\editor' -Log 'Temp\saves_sorc\spike_options.log'
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.SorcererSandboxBuild.RenderWizardOptions -SaveDir 'Temp\saves_sorc\editor' -Log 'Temp\saves_sorc\wizard_options.log'
.\Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMSandboxBuild.Player -SaveDir 'Temp\saves_sorc\editor' -Log 'Temp\saves_sorc\build.log'
.\Tools\RunSandbox.ps1 -Mode SorcererTest
.\Tools\RunSandbox.ps1 -Mode SorcererLookTest
```

The standalone contact check is `Gravemarch.CoreEditor.GMSandboxBuild.CheckClips`. A successful look run requires 132 fresh PNGs and `current_casts.tsv` in `docs\shots\sorc`. Inspect `glyph_crowd.png` from the live battle camera when the rune arms, then `skill_05_glyph.png` and `skill_05_glyph_close.png` from the same cast as the thorns rise. Both sampling points require at least 30 living, targetable enemies inside the actual radius. The log records the count at arming. The spike capture checks for seven active tusk meshes per row at 250 ms.

The two editor methods write 20 additional PNGs into `docs\shots\sorc_options`. The three `spikes_<n>.png` files use the battle camera angle, field of view and 22 m distance. Each of the eight `wizard_<n>_front.png` portraits has a matching `_battle.png`. The numbered and labelled `wizard_sheet.png` presents the eight front views for selection. All eight carry the look 1 Dungeon Realms 05 wood staff. Figures 1, 3, 5 and 7 use the floor-length skirt, whose source hem measures 2 cm above the sole. Figures 7 and 8 wear wizard hats.

### Owned spike mesh survey

| Source | Candidates and selection |
|---|---|
| `Assets/Gravemarch/FX/Meshes/` | **Selected and rendered as option 1** ? `M_BoneSpike_Main_a.asset`. Its sculpted notches, forward rake, buried root and height UVs suit the brief. The other single-tusk variants are `Main_b` and `Main_c` in the same series. Other candidates include `M_BoneSpike_Side3_{a,b,c}`, `Side4_{a,b,c}`, `Side6Teeth_{a,b}`, `M_Spike`, `M_SpikeBurst`, `M_SpikeBurstSmall`, `M_Thorn`, `M_ThornCrown`, `M_BoneChip` and `M_BoneClod`. The clusters and debris have different silhouettes. |
| `Assets/Synty/PolygonDungeonRealms/Models/` | **Option 2** ? `SM_Env_Bone_Rib_01.fbx`, a broad arch. **Option 3** ? `SM_Prop_HornSmall_01.fbx`, a curved, banded horn. The search also found rib variants 02?06, `SM_Prop_HornSmall_02`, `SM_Prop_BigHorn_01`, the single `SM_Prop_Hell_Spike_01`, and grouped prop/environment Hell spikes. Each option shows seven pieces at comparable exposed heights. |
| Other Synty models | Dark Fortress has `SM_Prop_Bone_01`?`03`, `SM_Env_Bones_01`?`06`, `SM_Env_Bones_Ribs_01`, flat thorn sets and spiked architecture. Dark Fantasy and Fantasy Rivals have piles or groups of bones. The Swamp Marshland set adds a loose bone, ribcage and spine. ParticleFX has spiked spheres. |
| Hovl / AllIn1 | Hovl's `Assets/Hovl Studio/HSFiles/Models/IceSpikes2.fbx` is an ice cluster. The AllIn1 directories yielded no separate bone, rib, tusk, spike or horn model under those names. |

The spell uses `FX_Sigil_bone_burst.prefab` exclusively for its small dust emitter and builds the tusks from the mesh. The ordinary tier and the Knight's tier-three Grave Quake prefab have distinct GUIDs. The shader receives an ivory body of `#E8DCC0`, a darker root of `#665846`, and a pale tip. The old vine prefab and its ground trails have no part in this kit. These effect changes and the preview-only pointed hats follow the owner's December 2 instructions.

### Owned animation candidates

The inventory contains 611 entries. It gives the clip name, exact asset path, possible use and audition note for each take. It includes the male and female Kevin Iglesias sources, split cast/load takes, long-weapon poses, root-motion variants, and Synty humanoid idle and running bases that could carry a masked grip. Each path was checked on disk. Hand contact and staff clearance are pending visual audition. [Full clip inventory](sorc_staff_clip_candidates.tsv)

| Use | Direct candidates |
|---|---|
| Empty-hand casting idle in use | `Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/HumanM@CastingIdle01.fbx` |
| Two-hand long-weapon idle | `Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Polearm/HumanM@CombatIdlePolearm01.fbx` |
| Grip over locomotion | `Assets/Kevin Iglesias/Human Animations/Animations/Masked Poses/HumanM@WeaponHoldPolearm01.fbx` |
| Forward run | `Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Forward.fbx` |
| Off-hand cast with the staff carried in the right | `Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_L.fbx` |
| Ground strike in use | `Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/MagicAttacks/Ground/HumanM@MagicAttackGround01_R.fbx` |

### Fix 4 files and verification

| Location | Changed files |
|---|---|
| `Assets/Gravemarch/Core/Editor` | `GMSandboxBuild.cs` |
| `Assets/Gravemarch/Core/Scripts` | `GM.cs` |
| `Assets/Gravemarch/Core/Scripts/Editor` | `KnightFxBuild.cs`, `SorcererSandboxBuild.cs`, new `SorcererSandboxBuild.Options.cs` and its `.meta` |
| `Assets/Gravemarch/Core/Scripts/Sandbox` | `SandboxCombat.cs`, `SandboxArena.cs`, `SandboxArena.SorcererLooks.cs`, `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererTest.cs`, `SorcererCatalogue.cs`, `SorcererFx.cs`, `SorcererMask.shader`, `HeroBody.Sorcerer.cs` |
| `Assets/Gravemarch/FX/Editor` and `Assets/Gravemarch/UI/Scripts` | `GMStep8Fx.cs` (sandbox build identification), `GMHeroSelectScreen.cs` |
| `Tools` and `Builds/Sandbox` | `Tools/RunSandbox.ps1`, `Tools/Play Sorcerer Sandbox.bat`, and its build-folder copy |
| `docs` | `sorc_commands.md`, `sorc_staff_clip_candidates.tsv` |

Roslyn compiled the sandbox, normal debug and normal release players, editor runtime and editor tools against the Unity 6000.6.5f1 references. DirectX Shader Compiler compiled both glyph shader stages. The PowerShell launcher parsed and both batch files matched byte for byte. All 47 Sorcerer FX GUIDs are distinct and disjoint from the 27 Knight GUIDs. Every option part, comparison mesh and listed animation path was present. The executable and existing screenshots predate fix 4. Player rebuild, both editor renders, both self-tests and the owner's visual selection are pending the lead's Unity run.

## Second player review (fix 3, historical)

The supplied rebuilt player produced 124 PNGs, thirteen successful spell rows and four exceptions in `GMSelectMark.LateUpdate`. The current look test expects 131 fresh PNGs and `current_casts.tsv`.

| Finding | Cause and correction |
|---|---|
| Staff Bolt, Marrow Shards and peaks sheets | The fixed flight ages could outlast the first projectile. The test now observes the actual spawns, polls all live projectiles for travel and checks both bolt strands before rendering the pair. Both sheets require all thirteen pairs from this run. |
| Charnel Skull | The end-over-end spin exposed the blank cranium, the arena fill tinted it teal and the hop ended inside the victim. The 0.45 m ivory prop rolls with its face visible and meets the incoming surface of the foe. The test captures the rising hop and first bounce. |
| Blood Ray | The tubular mesh painted both faces at constant 95% opacity. Its front surface now samples the owned scrolling noise along the beam and fades across its silhouette and ends, with a dark wine body centred on `#5A1426`. |
| Glacier Heart | The core relied on a particle mesh and its arc emitter started only about 0.43 m from the centre. The held mesh measures 0.60 m across, with pale arcs originating 0.90 m from the centre. |
| Withering Glyph | Small masked strokes competed with the packed crowd underfoot. The four enlarged violet letters sit 0.10 m above the spell origin. The 22 m frame samples full reveal at smoke onset, before the spring, with two held witnesses. |
| Close framing | The camera aimed at effect bounds alone and substituted the rig's high pitch. Close proofs keep the live rotation at 12 m, centre between hero and subject, and fit both feet and head together with the effect or staff. |
| Look 1 | Clearing the horde started its death animations while the portrait camera could still see bodies and foreground props. The test waits for the fallen to leave and hides obstructing renderers for the outfit session, then restores them. |
| Robes | All four sets classified cloth and trim from the Knight helmet atlas. The looks now use the owned Sorcerer 03 swatches with their section 2 indigos, leather, metal and trim colours. |
| Portrait wells | The generic inset and white vignette produced a pale border. Both portraits now use the RUNES cloth display bay and the kit's live portrait finish. |
| Socketed runes | The picker multiplied the coloured stone sprite by a tint without applying the stone material. It now uses the same tint and material as the equipped RUNES sockets. |
| Selection exception | Enabling a bracket directly let its animation run before it had a target. One window-level bracket follows the focused card and stationary marks retain their authored position. |
| Exit status | Spell rows alone could pass despite missing or stale files. The launcher additionally checks the full list and timestamps for this invocation and rejects capture errors and null references. |

Use the existing `GMSandboxBuild.Player` command above, followed by `.\Tools\RunSandbox.ps1 -Mode SorcererLookTest`. A successful wrapper run ends with `Verified 131 new captures and current_casts.tsv.` The supplied PNGs predate these source changes. The rebuilt player's appearance and exit status are pending the lead's run. This pass adds no cast keys and uses the named primary assets throughout.

| Files changed in fix 3 | Purpose |
|---|---|
| `SandboxArena.SorcererTest.cs`, `SandboxCombat.cs`, `Tools/RunSandbox.ps1` | Live sampling, witness placement, framing, foreground cleanup and fresh-file checks |
| `SandboxArena.SorcererEffects.cs`, `SorcererFx.cs`, `SorcererMask.shader`, `SorcererStaff.shader` | Skull travel and lighting, orb geometry, beam surface and rune lettering |
| `SorcererSandboxBuild.Looks.cs`, `HeroBody.Sorcerer.cs` | Sorcerer outfit atlas and garment finishes |
| `GMHeroSelectScreen.cs`, `GMMenuStyle.Dressing.cs`, `GMRunesScreen.cs` | Portrait backing, socket material and focus marker |
| `docs/sorc_commands.md` | Capture inventory, causes and lead verification |

## First player review (fix 2, historical sampling points)

The supplied PNGs cover thirteen spells and three socket states. The next `SorcererLookTest` writes both skill views to `docs\shots\sorc`. Each row below gives the cause found in the capture and source, the change, and the sampling point for the new pair.

| Skill | Cause and correction | Frame |
|---|---|---|
| Staff Bolt | Two round core billboards overlapped, and Ghost Trail's strands had metre-scale offsets and a black vertex gradient. The Step8 masks now form a 0.78 m teal dart aligned to travel. Both smoke strands start at its heel, retain separate rune colours, widths and grade opacity, and expire after impact. The hit arc and outward Mastery burst have separate teal centres. | 180 ms into flight |
| Rime Lance | The existing ice spear reads through the crowd. Both cameras follow the same spear. | 100 ms into flight |
| Hoarfrost Field | The ice crystals already show the field. The camera fits the patch after its growth wave. | 750 ms after the first crystal |
| Glacier Heart | The retained portal core was a rotating ring billboard. Its emitter now carries a 0.6 m faceted navy sphere inside the pale arcs. The ice dart's two trail gradients are reset, and the cameras wait for a live volley. | 50 ms into the first volley |
| Witchmark | The violet seeker is present in the supplied frame. The proof gives it a clear approach to its target. | 140 ms into flight |
| Withering Glyph | The inner rune had a spinning plane and shared its texture with circles. The 240 ms capture preceded arming. Lay the retained mesh flat, reveal only the four glyphs in the atlas alpha, raise three source thorns from the inscription, and tighten the victim thorns around each foe's feet. | Armed letters at 375 ms, paired frames 66 ms after the spring |
| Witchfall | The existing strike reads. Both views include the ground contact and the vertical bolt. | 40 ms after the lightning appears |
| Blood Ray | The Toolkit beam retained its demo animators, and the generic sprite shader used its texture and vertex colour as cutouts. Hold the owned mesh from the staff tip over the full ten-metre damage segment, scroll the texture over a continuous wine body, and render five small, non-emissive `#5A1426` drops per visible hit without additive rim lighting. | 320 ms into the held beam |
| Red Tide | Stretched and vertically growing billboards produced tall cones, and the shared band shader painted most of the sheet its brightest colour. Lay nine low splash sheets outward, preserve their flipbook masks, and give the wine body, wet streaks, separated falling drops and dark backing their own values. | 160 ms into the outward slide |
| Bloodstones | Every orbit slot stretched a six-plate mesh and added its lit rim over the stock facets. Each slot now uses one of those owned plates with a matte `#4A1022` body, `#8A2A40` facets and a short tangential stretch. | 320 ms into the orbit |
| Grave Spikes | The three retained sub-emitters were played below ground at demo offsets after their travelling parent link was disabled. Emit their rock, blast and dust meshes along the ground from the staff foot, reaching seven metres in 150 ms and holding each tooth for 600 ms. | 180 ms after release |
| Marrow Shards | The needle is a pair of crossed, textured planes that the generic mesh conversion treated as solid facets. Close targets also consumed it before the shot. Preserve its mask on both planes with a tapered ivory tip and show the normal three-needle Count upgrade on an open approach. | 150 ms into flight |
| Charnel Skull | The dust inherited the enlarged prop scale, and flat bone paint discarded the skull's atlas shading. Size the owned prop to 0.45 m across in mesh space, keep its facial shading under the scene light, and emit the fading 0.3 s dust thread behind its flight path. | 190 ms into the first hop |

**Ground mark.** The angular eyes, centre diamond and crossbars visible around pixel (900, 850) match the two halves of `SM_Bld_Gates_Cemetary_02` in the shipped Cold Harrow scene. The doors sit at Z = -35.5 m, between the banners and 5.5 m behind HeroStart. `CameraOccluders` fades the foreground ironwork to reveal the fight through it. The same geometry is present in the first bolt frame, before a Glyph has been cast.

**Capture framing.** The harness listens for the pictured layer on the real cast and checks that it survives to the selected frame. Both PNGs use the battle camera's URP settings and high pitch. The camera centres on the live effect and widens its field of view when needed to include long beams, ground patches and the top of Witchfall. The three rune proofs use the same flight age. The four crowd proofs aim twenty simultaneous bolts across the actual elite and enraged witnesses.

**Asset adaptations.** The Step8 bolt uses an owned crossed quad as the carrier for its original core mask. The portal uses the owned ParticleFX sphere. The retained Glyph footprint is fitted to 2.2 m after removing the outer mesh, with the kit root at 0.9 scale. Its four isolated letters need no 300-degree cut. The authored crown contains five downward nails and the shield mesh contains six plates. The sandbox uses their original spike and plate components to draw the specified counts. No cast clips were added in this pass.

**Verification.** The existing PNGs document the previous player build. Roslyn compiled the sandbox, both non-sandbox player configurations and both editor assemblies against Unity 6000.6.5f1. DirectX Shader Compiler compiled both shaders' vertex and fragment entry points against this copy's URP headers. Colour after scene grading, the spring through overlapping enemies and the reserved-colour crowd comparisons still need the lead's new player captures. No specified layer has been dropped.

## Original source decisions and verification history

- Section 7 settles the count at 13. The implementation uses Staff Bolt, eight returning spells and the four new spells. The shared Knight/Sorcerer skills keep their existing effects.
- All 47 owned FX prefab references exist. Their GUIDs are unique and disjoint from the 27 in the Knight reference list. The named primaries were available throughout.
- The Step8 bolt assets store some approved layer names on empty transforms. The implementation duplicates the retained core mask for independently tinted surrounds and uses the retained hit material on a short open arc. The Glyph source likewise has a container named `FX_Runes_01`. Its visible letters come from `Runes_Inner`; the disc and outer band are disabled. The December 1 correction also masks the circular lines inside the retained texture.
- The owned `BlueBeam` is a mesh strip. The runtime fits that mesh to the ten-metre damage segment and scrolls the source texture. The Bloodstones use their own mesh stretched along their path.
- The design identifies the first staff by its icon. The selected model is Dungeon Realms `SM_Wep_Staff_05`, inferred from the crooked mesh and atlas colours. It remains a Gate 0 visual decision. The later staffs are the specified Fortress 02, Fortress 03 and horned Dark Fantasy 01. The hooded base uses the actual outfit-03 preset. Staff gem facets share an atlas with the wood, so separate material passes isolate them. A staff without a detectable red head facet uses the owned socket gem at its head.
- The look matrix is packed into contact sheets to show all 676 combinations. Knight comparison frames come from the existing reference folder. The editor-side family comparison with a March fork card and the four-build combat balance study still require a lead-run session. The sandbox capture path supplies the picker and RUNES views.
- This handoff contains the implementation and capture harness. Unity import, shader compilation, player build, in-game input, the Gate 0 visuals and PNG generation remain for the lead's Unity run.

## Original handoff checks

Standalone Roslyn compilation against this copy's Unity assemblies passed for the sandbox player, the non-sandbox player with and without debug defines, the editor runtime assembly and the editor tools. The launcher passed PowerShell parsing. Source inspection verified all 47 unique FX GUIDs, zero overlap with the Knight's 27, every specified retained transform, 33 outfit-part sources, ten staff prefabs, five new cast FBXs and six hero-picker sprites. These checks cover source and asset references. Unity will author the generated clip entries, import the shader and produce the in-game evidence during the lead's run.

## Original build files

Paths below are relative to the project root. Each new Unity source or shader also has a matching `.meta`.

| Directory | Files |
|---|---|
| `Assets/Gravemarch/Core/Editor` | `GMCoreBuild.cs`, `GMSandboxBuild.cs` |
| `Assets/Gravemarch/Core/Scripts` | `Abilities.cs`, `Battle.cs`, `Build.cs`, `BuildData.cs`, `Campaign.cs`, `GM.cs`, `Hero.cs`, `HeroPreview.cs`, `HeroStaff.cs`, `Spells.cs` |
| `Core/Scripts/Editor` under `Assets/Gravemarch` | `SorcererSandboxBuild.cs`, `SorcererSandboxBuild.Looks.cs` |
| `Core/Scripts/Runes` | `RuneBook.World.cs` |
| `Core/Scripts/Sandbox` | `HeroBody.Sorcerer.cs`, `SorcererCatalogue.cs`, `SorcererFx.cs`, `SorcererMask.shader`, `SorcererStaff.shader`, `SandboxArena.cs`, `SandboxArena.CameraCapture.cs`, `SandboxArena.Looks.cs`, `SandboxArena.Sorcerer.cs`, `SandboxArena.SorcererEffects.cs`, `SandboxArena.SorcererLooks.cs`, `SandboxArena.SorcererTest.cs`, `SandboxCombat.cs` |
| `Assets/Gravemarch/FX/Runtime` | `GMFxWeaponHook.cs` |
| `Assets/Gravemarch/UI/Scripts` | `GMHeroSelectScreen.cs`, `GMRunesScreen.cs`, `GMRunesScreen.Layout.cs`, `GMRunesScreen.Sword.cs` |
| `Tools`, `docs` | `RunSandbox.ps1`, `sorc_commands.md` |
