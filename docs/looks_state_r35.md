# Round 35 enemy looks

Six enemy looks have their own Library keys. Their previous keys remain available as runtime fallbacks.

| Enemy | Previous body and scale | Final body, scale and distinguishing equipment |
|---|---|---|
| Grave Guard | FantasySkeletons_02 ×1.05 | GraveGuard ×1.05. LightArmor skeleton with rusted helmet, pauldrons and greaves, bare bone and Mace_Medium_01. |
| Tomb-bearer | Arena Behemoth ×1.5525 | TombBearer ×1.5525. Raised umber Tomb_Stone_03, dark Chain_01, one bone pauldron and a one-handed WarHammer_Large_02. The ordinary Behemoth keeps its original body. |
| Slag Golem | Arena CH_Gargoyle or CH_Fiend ×1.512 | CH_Golem ×1.512. Elemental Golem with wide shoulders, raised head and bare stone fists. Orange albedo follows narrow cracks on up to 3% of its near-black surface. Emission is zero. |
| Cinder Legionary | CH_Fiend ×1.12, also CH_Gargoyle in the old pool | CinderLegionary ×1.00. Thrall B body colours, blackened shoulders and Axe_Large_01, dark neckwrap and torn belt flag. |
| Grave Ranger | SkeletonArcher ×1.00 | SkeletonArcherRanger ×1.00. Deep umber hood and cape with the original feather, stitching and left-hand recurve bow. |
| Cinder Hurler | CH_Witch ×0.85 | CinderHurler ×0.90. Thrall A body colours, rounded Hood_02, charred Neckwrap_02 and empty hands. Its generated mesh omits the 340 triangles rigidly bound to the horns. |

## Golem and fallback switches

The Golem's `Dressed` entry supplies only its body. The primary generator accepts the single Elemental body skin and attaches nothing to either hand. The fitter binds the posed stone fingers to each forearm so the shared walk and attack clips carry a compact fist.

- `GM_R35_WINGLESS=1` selects the wingless Gargoyle with Chain_02 and WarHammer_Large_04. An unavailable or unusable Elemental source also selects this fallback. Only this source builds a hammer socket, using the Round 33 haft seat at ×0.82. The hammer vertices join the body skin. At wrapper import the socket becomes the right-hand `GM_Weapon` marker. A leftover hammer prefab cannot equip the primary.
- `GM_R35_NO_CAPE=1` selects the hood-only Ranger if the cape clips during the draw. A missing cape also selects this fallback.
- An unavailable Guard body uses Chr_Skeleton_02 with Fortress Helmet_03. A missing or wearable Guard mace or Legionary axe selects WarHammer_Small_01 or Sword_Large_04, respectively. Build records each substitution.

Leave both switches unset for the reviewed primary looks. After changing a switch, rerun Apply and LineupAfter.

## Dispatcher run

```powershell
.\Tools\RunUnity.ps1 -Method R35Looks.LineupBefore
.\Tools\RunUnity.ps1 -Method R35Looks.Apply
.\Tools\RunUnity.ps1 -Method R35Looks.LineupAfter
```

The before keys and scales are fixed. Apply calls `R35Looks.Build`, then `Gravemarch.CoreEditor.GMCoreBuild.Generate`, and verifies the Library wrapper and material set for every look. Outputs are in `docs/shots/round35/looks/`. Consult `build_report.txt` for the selected Golem loadout and each folder's `lineup_order.txt` for the figures and camera settings.

The Cinder after sheet starts with the hero, Golem, Legionary, Hurler and existing Cinder Warden, followed by the comparisons. The Warden occupies the fourth Host slot at ×1.5. The before sheet also includes both historical big-brute variants. The Cinder high and silhouette sheets use a 55 m camera at the game's 50° pitch and target 85% of the width. The separate Golem walk sheet keeps the gameplay camera at 19 m. The Golem attack panels fit the baked upper body and both fists at ×1.512.

## Verification and lead item

The dispatcher's second Unity run passed all three methods with one visible skin and one material per look. The approved lineup shows the restored brute sizes, clearer Golem arms, rusted Guard, umber headstone and Host palette. The Legionary axe measured 36.3° from edge-first at contact. The hornless Hurler, darker Ranger cloth, revised Golem fists and attack crops, and new Cinder order await the next renders. Battle flash, frost and death fade still need an in-game check.

Both assemblies passed an offline Roslyn compile against Unity 6000.6.5f1. A mesh check isolated all 340 Hurler horn triangles and all 778 fallback Gargoyle wing triangles, with zero shared body faces. This pass edits `World/Editor/R35Looks.cs`, the Golem entry inside the `GMCoreBuild.cs` Dressed initializer, and this document.

**Lead decision pending.** The Arena wave tables never schedule `aBigBrute`. Placing the Tomb-bearer and Slag Golem in waves remains with the lead.
