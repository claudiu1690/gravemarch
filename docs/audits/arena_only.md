# Arena-only battle audit

2026-12-03 ? Gravemarch ? round37 ? Unity 6000.6.5f1

## Removed

- Hold, including the timed director, Purge clear and refill, patrol openings, muster and risk rules, Second Surge, the Rounds, Hold shrines and gifts, Reaping, and the associated warnings, objective markers and proofs.
- The old road battle, including ForceMarch, ambush gates and countdowns, the pursuit director, route reversal, the gate objective and its HUD, and related bot paths.
- Old campaign event rows now read only supported Arena events. The four-column saved plan layout remains readable and writable.

## Retained

- The nine-step run, its map and navigation, arena wave definitions, wave clocks and pick budget, the Lord duel, and the Pale Regent?s court, counters, Hex and ending. Standalone Arena retains Runner Packs and Captain?s Guard because its director consumes them.
- Conquest_Harrowmark_Wide and its scene assets. Road waypoint markers still identify terrain that needs the landing centre and gap blockers. All 13 authored battle-marker components matched their former geometry classification.
- Version 5 checkpoint layout and validation. Legacy encounter override strings and authored conquest anchors resolve to Arena. Stronghold data still selects the Pale Regent. A converted conquest Lord uses an Arena followed by the existing duel. Unknown and empty battle kinds default to Arena.
- The Sandbox captain?s call, rally and guard formation survive under GM_SANDBOX. The Sandbox horde uses the same helpers. Its captain setup no longer depends on the Purge director.
- Road and gate art, source scenes, serialized marker fields, and shared FX libraries. The Regent still uses the pursuit wisp and the ward floating text. GMGrounds and GMObjectiveMarker keep their component identities to hide obsolete elements on existing HUD prefabs. Arena and Regent camera and light adjustments remain in BattleSky.
- Existing art, save files, historical proof records and shell launchers. Launchers for the retired proofs refer to their historical builds. This pass did not run them.

## Files

Paths below are relative to Assets/Gravemarch. The associated Unity metadata was removed with deleted scripts.

### Edited

- `Audio/` `GMAudio.cs`, `GMAudio.Events.cs`.
- `Core/Contracts/` `GameContract.cs`.
- `Core/Editor/` `GMCoreBuild.cs`, `GMCoreBuildR40.cs`, `GMR18.cs`, `GMR21C.cs`, `GMR39Plan.cs`, `RulesR37Build.cs`.
- `Core/Scripts/` `AutoPilot.cs`, `AutoPilotCaptures.cs`, `AutoPilotR31.cs`, `AutoPilotR37.cs`, `AutoPilotR38Edges.cs`, `AutoPilotR39Plan.cs`, `AutoPilotR40Edges.cs`, `AutoPilotR40Hud.cs`, `AutoPilotStep8Inventory.cs`, `Battle.cs`, `BattleArena.cs`, `BattlePlaces.cs`, `BattlePlan.cs`, `BattleRules.cs`, `BattleSky.cs`, `Build.cs`, `Campaign.cs`, `CampaignRules.cs`, `ClipCapture.cs`, `DebugPanel.cs`, `Enemy.cs`, `GM.cs`, `GMPauseAudit.cs`, `Hero.cs`, `HeroTechniques.cs`, `Horde.cs`, `NavGrid.cs`, `Progression.cs`, `RegentEndingFlow.cs`, `RegentEndingLook.cs`, `SkillTracks.cs`, `Stats.cs`, `Techniques.cs`.
- `Core/Scripts/Sandbox/` `SandboxArena.cs`, `SandboxArena.HordeTest.cs`, `SandboxCombat.cs`, `SandboxHorde.cs`.
- `FX/Runtime/` `GMFxSheet.cs`, `GMStep8LookProof.cs`.
- `UI/Editor/` `GMDomainProof.cs`, `GMUIBuilderBattle.cs`, `GMUIFake.cs`, `GMUIHarness.cs`, `GMUIHarness17d.cs`, `GMUIHarness19.cs`, `GMUIPrefabCheck.cs`.
- `UI/Scripts/` `GMBannerView.cs`, `GMBattleHud.cs`, `GMBattleHud.MenusB.cs`, `GMCard.cs`, `GMCard.MenusB.cs`, `GMConquestClassic.cs`, `GMConquestClassicCard.cs`, `GMConquestProvinces.cs`, `GMGrounds.cs`, `GMMapScreen.cs`, `GMMapShots.cs`, `GMMapShotsR39.cs`, `GMMapShotsR40.cs`, `GMMapShotsR40Cards.cs`, `GMMapWords.cs`, `GMObjectiveMarker.cs`, `GMPauseScreen.Pages.cs`, `GMPlaceMarkers.cs`, `GMRankMarkers.cs`, `GMResultScreen.cs`, `GMRuleMarkers.cs`, `GMUIAuditRunner.cs`, `GMUIRoot.cs`, `GMUIStyle.cs`, `GMUITestShots.cs`.
- `World/` `BattleMarkers.cs`, `ProvinceAnchor.cs`.
- `World/Editor/` `ConquestBuilder.cs`, `HeathBuilder.cs`, `MarchBuilder.cs`, `R35FieldFord.cs`, `R35FieldShots.cs`, `R37Gate.cs`, `R40Edges.cs`, `R40Grow.cs`.

### Deleted or moved

- `Core/Editor/` `GMR39Opening.cs`, `GMR40Fields.cs`, `GMR40Plan.cs`, `GMR40Purge.cs`.
- `Core/Scripts/` `AutoPilotR39Opening.cs`, `AutoPilotR39Signals.cs`, `AutoPilotR40Battle1.cs`, `AutoPilotR40Fields.cs`, `AutoPilotR40Plan.cs`, `AutoPilotR40Purge.cs`, `AutoPilotR40Signals.cs`, `BattleMarch.cs`, `BattleOpening.cs`, `BattlePurge.cs`, `BattleRounds.cs`, `FieldPacks.cs`, `FieldPlaces.cs`, `Reaping.cs`, `ShrineGifts.cs`, `WardCurtain.cs`.
- `UI/Editor/` `GMR40Signals.cs`, `GMUIHarnessActs.cs`, `GMUIHarnessPlaces.cs`.
- `UI/Scripts/` `GMMapFake.cs`.

The Sandbox captain code was extracted from BattlePurge.cs into Core/Scripts/Sandbox/SandboxCaptain.cs, with the original metadata moved alongside it.

## Offline validation

| Roslyn configuration | Runtime errors | Editor errors |
| --- | ---: | ---: |
| Bee editor response files | 0 | 0 |
| Bee player response file | 0 | ? |
| Player with GM_DEBUG | 0 | ? |
| Player with GM_DEBUG and GM_SANDBOX | 0 | ? |
| Player with GM_LOOKS | 0 | ? |
| Player with GM_LOOKS_PORT | 0 | ? |

- Invoked `dotnet <Unity>/Editor/Data/DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll @<temporary-response-file>`. Reused Bee references and compiler settings from `Library/Bee/artifacts/1900b0aE.dag` and `1900b0aP.dag`, refreshed the first-party C# source lists from the working tree, and pointed the editor compile at the freshly compiled runtime assembly. Compiler outputs went to the system temporary directory. The editor configuration reported 118 runtime warnings and 111 editor warnings. The pre-edit baseline reported 131 and 111, respectively.
- Invoked the compiled battle-kind normalizer in a temporary .NET harness. All six inputs passed, including legacy Hold and March, Arena, Boss, empty and null. End-to-end Unity JSON loading was outside the offline check.
- Searched first-party C# with `Get-ChildItem` and `Select-String`. The two retired battle-kind literals appear together only in the compatibility mapping. The march route?s UI node is still named `March`. No ForceMarch, MarchDirector, PurgeTick or SecondSurge references remain.
- Checked first-party scene and prefab references for deleted MonoBehaviour GUIDs. No dangling script references were found. No battle or conquest scene was regenerated.

Unity was not launched. Gameplay, live HUD and end-to-end checkpoint loading remain for the lead's Unity pass.

The Gravemarch hub supplied the project history. The wiki?s scope, HUD and save pages informed the review. The owner's 2026-12-03 scope supersedes the older battle mix in the hub. The wiki was consulted read-only. See [Gravemarch](<E:/Projects/Game-development-wiki/games/gravemarch/Gravemarch.md>), [Scope Management](<E:/Projects/Game-development-wiki/wiki/production/Scope Management.md>), [HUD Design](<E:/Projects/Game-development-wiki/wiki/ui-ux/HUD Design.md>) and [Save Systems in the Browser](<E:/Projects/Game-development-wiki/wiki/tech/Save Systems in the Browser.md>).
