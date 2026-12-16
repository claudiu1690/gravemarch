<!-- gamedev-brain hookup: start -->
## Game dev brain

The game dev brain is at `E:/Projects/Game-development-wiki`: a cross-linked wiki on designing and
building games, mostly browser games: design, mechanics, economy and monetization,
balancing and analytics, game UI/UX, art and audio, browser tech, production and
genre guides. Marketing belongs to marketing-brain.

This project's hub is `E:/Projects/Game-development-wiki/games/gravemarch/`.

Before a design or build task (a mechanic, an economy, a curve, a balance pass, a
UI review, an engine or netcode choice, a GDD section, a launch), read
`E:/Projects/Game-development-wiki/index.md`, the game's hub, and the wiki pages for the task. This
repo's own GDD and design docs beat generic advice; say where they disagree. The
gamedev-* skills in `.claude/skills/` route into the pages.

Always:
- Cite the pages you applied; label your own reasoning as inference.
- Never recommend a monetization or retention pattern the wiki flags as
  harmful or illegal without saying so.
- A question ("can we…?", "how would…?") gets an answer, not a build.

After the work, file decisions and results into the game's hub and reusable
lessons into the wiki, and add a line to `E:/Projects/Game-development-wiki/log.md`.
<!-- gamedev-brain hookup: end -->

# Gravemarch project rules (2026-11-17)

- **Nothing from Karrowfell.** The owner ordered it dropped: the only kept piece is the third-person camera (`Assets/Gravemarch/Core/Camera/`). The Karrowfell archive folder was deleted 2026-12-02 (the original project is still in `E:/Projects/Platformer3D`); don't copy its combat, UI, VFX, grade or assets back.
- **Look:** rich, saturated Synty dark fantasy. Serious, never kid-like, and **never grey or desaturated**. UI is built from Synty's INTERFACE Dark Fantasy HUD/Menus prefabs and sprites in their own colours, with our own layout, and not with Cinzel/Barlow.
- **Hero:** a modular Sidekick character that starts plain (base body, no gear); gear shows on the body as it is equipped. Not a king.
- **Folders and ownership:** Core gameplay `Assets/Gravemarch/Core/`; UI `Assets/Gravemarch/UI/`; World (maps, lighting) `Assets/Gravemarch/World/`. Editor code goes in each folder's `Editor/`. `Core/Contracts/GameContract.cs` is the shared state, events and requests; change it only through the lead.
- **Unity runs:** only through `Tools/RunUnity.ps1`, which queues behind other runs. Batch mode has no player loop: skinned meshes need `BakeMesh` for renders.
- **Synty assets keep their own shaders (owner's rule, 2026-12-03).**
  - Never strip, swap or replace the shaders or materials a Synty pack ships with: characters, props, VFX and UI. No swaps to URP Lit or to a shader of our own, and no builders that throw the pack material away.
  - If an asset needs a Synty tool or shader, install it first. For example, Sidekick needs the Sidekick character creator (Unity menu **Synty > Sidekick Tool Downloader**). Don't work around a missing tool.
  - Our own effects (hit flash, fade, freeze, tells) work through overlays or the shader's own properties, never by swapping materials.
  - If a pack can't be used as shipped, stop and ask the owner.
  - Every Synty character, Big Rig creatures included, is Humanoid.

