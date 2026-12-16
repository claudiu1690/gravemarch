---
name: gamedev-tech
description: Game technology (browser games, and Steam PC games in Unity) for the owner's games (Ground and Pound, Gym Wars, Irongate City, Ashwood, or a new game) from the game dev brain - engine choice (Phaser, PixiJS, Three.js, Babylon, Godot/Unity web, plain DOM), game loop and timing, rendering performance, asset loading and bundle size, browser saves, multiplayer and netcode, server authority and anti-cheat, mobile browser quirks, Web Audio, and distribution on portals (Poki, CrazyGames, itch.io) or desktop wrappers; Unity project setup for AI agents, Unity profiling and performance, desktop saves and Steam Cloud, Steamworks (achievements, input, depots), Steam Deck compatibility. Use for "which engine", "it lags on mobile", "save system", "add multiplayer", "stop cheating", "ship to Poki", "Unity is slow with 300 enemies", "add Steam achievements", "is it Deck-ready".
---

# Game tech (browser and Unity/Steam)

Pages live in `E:/Projects/Game-development-wiki/wiki/tech/`. Read `E:/Projects/Game-development-wiki/index.md` first, then:

1. The game's hub and the game repo's architecture docs / ADRs (they win over the wiki).
2. The task page: `Browser Game Engines Compared`, `Game Loop and Timing`, `Rendering Performance in
   the Browser`, `Asset Loading and Bundle Size`, `Save Systems in the Browser`, `Multiplayer and
   Netcode for Browser Games`, `Server Authority and Anti-Cheat`, `Mobile Browser Quirks`, `Web Audio
   for Games`, `Browser Game Distribution`.
   Steam PC / Unity games: `Unity Project Setup for AI Agents`, `Unity Profiling and Performance`,
   `Save Systems for Desktop Games`, `Steamworks Integration`, `Steam Deck Compatibility`.
3. Facts marked `checked: <date>` (engine versions, portal rules, browser limits) older than 12 months
   must be re-verified on the official docs before you rely on them; update the page when they changed.
4. Measure before optimising: profile in DevTools on a real mid-range phone or throttled CPU (browser),
   or with the Unity Profiler on a development player build (Unity), and report numbers before and after.
5. Before launch: `wiki/production/Launch Checklist for Browser Games` or `wiki/production/Steam Release
   Checklist`. Before any build goes to the owner: `wiki/production/Build QA and Handover Checklist`.

Cite the pages applied; label inference. Log in `E:/Projects/Game-development-wiki/log.md`.
