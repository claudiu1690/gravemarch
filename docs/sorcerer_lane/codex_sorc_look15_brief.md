# Sorcerer look 15 (Codex): fix what the look 14 player shots show

Same rules as `docs/codex_sorc_look14_brief.md`, including the owner's never-swap rule for pack materials. Edit only Sorcerer files.
Don't run Unity.

## Lane state the lead changed after look 14

`SandboxCombat.cs` is back to its committed HEAD version. Your look 14 code compiled against the main copies of `Anim.cs`, `Build.cs`,
`BuildData.cs`, `HeroStaff.cs`, `SandboxArena.Looks.cs`, `Spells.cs`, `TwoHandGrip.cs` and `GMHeroSelectScreen.cs`; those
stay as they are. `Tools/RunSandbox.ps1` is back to the lane's `-Mode` version. The player build compiles with 0 errors.

## What the player look test showed (`docs/shots/sorc`, `Temp/saves_sorc/SorcererLookTest/player.log`)

| Skill | What the shot shows | Fix |
|---|---|---|
| Glacier Heart | **Broken.** `NullReferenceException` in `SandboxArena.<Glacier>d__96.MoveNext` (offset 0x174). Also: "Read/Write is disabled on mesh 'SM_Prop_Crystal_01' used by particle system 'Glacier frost crust'". A cluster of **bright red crystals around a yellow core** stays stuck on the hero in the Witchmark and Bloodstones shots. Pure red and yellow are forbidden, and the cluster must never sit on the hero. | Fix the null. Make the crust use a mesh that is readable, or a pack particle mesh that already is, without changing import settings of pack files unless the mesh is our own copy. The cluster must be an ice cluster (pale blue or white: pick a pack crystal material variant that is ice-coloured, for example a Dungeon Realms or Fortress ice or blue crystal material, never a red one) placed at the target point, and cleaned up when the skill ends. |
| Staff Bolt | A flat violet disc with a white dash on one skeleton; no visible bolt, trail or hit. touched 0.10–0.14%. | Show the travelling violet bolt with its two trails, and a hit that reads at 22 m. |
| Witchmark | Still the flat violet diamond mesh, now with a violet ball behind it. touched 0.21%. | Replace the diamond mesh with a glowing violet seeker made from pack particles (core glow plus orbiting chips). No flat unlit mesh. |
| Bloodstones | Three flat **pink** plates with pink dots. touched 0.26%. Pink is forbidden. | Wine or blood (`#8A2A40` body, `#4A1022` shadow), lit or glowing like a blood crystal. If the plates are a pack mesh with a pink pack material, use a different pack material variant or a different owned blood crystal and log it. |
| Rime Lance | A clean blue ice spear. Good shape, but touched only 0.21%. | Keep the spear. Add the authored pack chips and frost streak so it clears the floor. |
| Grave Spikes, Marrow Shards, Charnel Skull, Hoarfrost, Witchfall, Glyph, Red Tide | All `visible=false` at 22 m (0.07–1.2%). | Raise each to the floors (0.4% single-target, 1.5% area) using the authored pack layers, never by enlarging past approved sizes. |
| Blood Ray | `visible=true`, but `enemyFail=20` and `reservedPixels=2489`. | Bring enemyFail to 0 and stop reserved-colour pixels (check the band's hue stays 340–355° and saturation under 75%). |
| Red Tide | `reservedPixels=6635`. | Same: no reserved pink, magenta or pure red pixels. |
| Robe and hat | The hat reads bright lime green. | The look should be olive or dark. Pick a darker shipped Sidekick colour set, or keep the previous robe and say so. |

## Do this

1. Fix every row above.
2. Before you finish, read `SandboxArena.SorcererLookPass.cs` and make sure the `[LookPass]` lines will
   show `visible=true` for every skill only if what you changed actually renders. Don't loosen the floors.
3. Compile in all five configurations. Report the files changed, every material variant you picked, and every layer cut,
   and add one line per skill to `docs/sorc_commands.md`.
