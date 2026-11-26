# Round 34 · Codex Fixes

Both changes compile with the Unity 6000.6.5f1 C# compiler. The sandbox denied the Unity queue's process query before the editor launched. The test player, three Hold results, levels at 6:00, camp damage shares and four camera screenshots are pending.

## Reliquary

Round 33's final seed-1 smoke lost Graven Hollow after waking the camp at 1:34 and Blackfen after waking it at 3:19. The latter is already past the new ramp. Blackfen still faces the original full-strength camp if the bot takes that route and wakes it at the same time. [Round 33 final build](core_state_r33.md#final-build-leads-go-2026-11-25)

On the default Hold, the camp starts with the province's opening horde multipliers. I used the faction's Act I captain as the elite's opening health budget and ordinary health for each guard. The table gives code-derived examples for threat step zero and tier one. The damage column covers bolts and ordinary enemy attacks relative to their original late-camp values.

| Battle clock | Elite max HP | Brute max HP | Attack damage |
|---|---:|---:|---:|
| Through 2:00 | 520 | 160 | 74.1% |
| 2:30 | 1,766 | 245 | 87.0% |
| 3:00 onward | 3,013 | 330 | 100% |

Living members gain stats linearly in that minute, retaining their fraction of health if wounded. The late endpoint samples the same director at 70% of Hold duration with the historical elite and guard bonuses. The optional Rounds mode starts at the late endpoint.

The elite slam deals 20% of hero max health independently of the enemy damage multiplier. An early wake gives the hero at least four seconds before the first slam tell and seven before the first bolt tell. Those extra delays taper to zero by 3:00. The camp wakes on the existing nine-metre approach or on damage, including a lethal first hit. Until then, it holds its spawn positions and facing through the horde's separation step.

## Camera

The round 33 Cold Harrow captain frame shows the HUD over an entirely teal field. The old occluder skipped big or shadowless pieces in third person, excluded meshes larger than 30 m and measured reach from a renderer's centre. A collider-free statue could cover the lens before another occlusion check ran. [Original 1:00 frame](shots/round33/corea/banner_1610/33_banner_thecaptainrises.png) · [Round 31 camera rules](core_b_state_r31.md)

The occluder now checks nearby scenery every frame after the rig's final pose, including blends, ground correction and shake. A blocking set piece fades to the existing 45% opacity at any zoom. Within the last metre, opacity is capped by clearance from the lens and its near-plane corners. At contact the renderer stops drawing in that frame, including specular highlights, and fades back when clear. The broad search uses distance to the bounds and refreshes immediately on large camera or hero movements. The existing ground and wall collision still runs in the rig.

The runner enables a passive landmark capture. If the route passes a partially faded statue, tower or cemetery gate while the hero is on screen, it writes `34_landmark.png` and logs the object, opacity, camera and hero positions. Cold Harrow runs at the original 1920×1200 and the existing banner capture supplies the 1:00 frame. Gallows Heath's scene contains a cemetery gate and gallows structures. The gate is the capture target there. A route that misses a landmark still needs a dedicated camera pass.

## Files and checks

- Runtime changes are in `Core/Scripts/BattlePlaces.cs`, `Core/Scripts/FieldPlaces.cs` and `Core/Camera/CameraOccluders.cs` under `Assets/Gravemarch/`.
- The lane's editor entry uses the enabled scenes, Windows x64 and `GM_DEBUG`. Its output is fixed to `Builds/Player_r34_fixes/Gravemarch.exe`. [Build entry](../Assets/Gravemarch/Core/Camera/Editor/R34FixesBuild.cs)
- Unity's bundled `dotnet.exe csc.dll` compiled the runtime scripts with cached player references and the new entry with editor references. Both exited 0. The compiler reported 79 warnings and zero C# errors. The PowerShell parser also accepted the runner. [Compiler log](shots/round34/fixes/csharp_check.log) · [Runner](shots/round34/fixes/run_r34.ps1)
- The command below exited 1 in `RunUnity.ps1` line 6. Windows returned `0x80041003 Access denied` to `Get-CimInstance Win32_Process`. The editor produced no build log or executable. No player was launched. [Wrapper output](shots/round34/fixes/unity_wrapper.log)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File E:\Projects\Gravemarch\Tools\RunUnity.ps1 -Method Gravemarch.Editor.R34FixesBuild.Player -Log docs\shots\round34\fixes\unity_build.log
```

The lead can run each seed-1 Hold separately after the build succeeds. Each invocation uses a fresh project-local save and proof folder.

```powershell
.\docs\shots\round34\fixes\run_r34.ps1 blackfen
.\docs\shots\round34\fixes\run_r34.ps1 graven_hollow
.\docs\shots\round34\fixes\run_r34.ps1 cold_harrow
```

**Damage attribution for the integration harness.** The existing `Hero.DamageBy` pools slams across elites and captains, bolts across casters and melee by enemy kind. A camp-only percentage needs the attacker's camp spawn serial at the hit, carried through missile impact for bolts. Use the same damage stage for numerator and denominator. The round 33 source totals alone cannot establish the camp's share.

The fixed clock ramp and the captain health budget are implementation choices based on the round brief and the project's Act I roster. The game hub and the wiki's encounter and difficulty pages informed that choice. [Gravemarch hub](<E:/Projects/Game-development-wiki/games/gravemarch/Gravemarch.md>) · [Difficulty Curves and Flow](<E:/Projects/Game-development-wiki/wiki/balancing/Difficulty Curves and Flow.md>) · [Level and Encounter Design](<E:/Projects/Game-development-wiki/wiki/design/Level and Encounter Design.md>)
