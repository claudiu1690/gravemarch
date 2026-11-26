# Third-party content (not in this repository)

Gravemarch uses paid store packs whose licences allow use in the game but not public redistribution, so they are
not in this repo. Import them from the owner's store library into the paths below before opening the project.

| Pack | Publisher | Path in the project |
|---|---|---|
| POLYGON Dark Fantasy, Dark Fortress, Dungeon Realms, Fantasy Rivals, Generic, Nature Biomes, Particle FX, Maps Dwarf Dungeon | Synty Studios | `Assets/Synty/Polygon*` |
| Sidekick Characters | Synty Studios | `Assets/Synty/SidekickCharacters` |
| ANIMATION Base Locomotion, Bow Combat, Idles, Sword Combat | Synty Studios | `Assets/Synty/Animation*` |
| INTERFACE Core, Dark Fantasy HUD, Dark Fantasy Menus | Synty Studios | `Assets/Synty/Interface*` |
| PNB Core, Synty Package Helper, Tools | Synty Studios | `Assets/Synty/PNB_Core`, `SyntyPackageHelper`, `Tools` |
| Human Animations | Kevin Iglesias | `Assets/Kevin Iglesias/`, `Assets/Gravemarch/ThirdParty/KevinIglesias/` |
| Sword slash VFX | Hovl Studio | `Assets/Hovl Studio/` |
| All In 1 Assets | (Asset Store) | `Assets/Plugins/AllIn1Assets/` |
| Pro Sound Collection v1.3 | Gamemaster Audio | clips copied into `Assets/Gravemarch/Audio/**` (`.wav` files) |

Also left out, because they are copied or baked from those packs by the game's editor builders (their `.meta` files are
kept so references survive; rebuild them in Unity with the packs installed):

- `Assets/Gravemarch/Core/Generated/**` (baked meshes, textures, FX, animation clips)
- `Assets/Gravemarch/World/Generated/**` (scene dressing meshes and textures; builders `R35Scenery*`, `R35Field*`, `R36*`)
- `Assets/Gravemarch/World/Enemies/R35/**` meshes and textures (`R35Looks.Apply`)
- `Assets/Gravemarch/FX/Textures/**`, `Assets/Gravemarch/UI/Resources/GearRenders/**`, `Assets/Gravemarch/World/Renders/**`

Unity packages come from `Packages/manifest.json`. Engine: Unity 6000.6.5f1, URP.
