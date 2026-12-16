---
name: gamedev
description: Entry point for designing and building the owner's games (Ground and Pound, Gym Wars, Irongate City, Ashwood, Gravemarch, Graveyard Shift and any new game), browser games and Steam PC games in Unity. Use for game design, mechanics, game economy, monetization, balancing, analytics, game UI/UX, art direction, game audio, browser or Unity/Steam tech, new game ideas, build QA, GDDs, prototyping, launch and live ops, or genre questions when no more specific gamedev-* skill fits. Routes into the game dev brain wiki. Not for marketing (game-marketing) or slot games (zeus-brain).
---

# Game dev (router)

The knowledge lives in the game dev brain at `E:/Projects/Game-development-wiki`. This skill only routes.

1. Read `E:/Projects/Game-development-wiki/CLAUDE.md` (golden rules: cite sources, game docs win, browser first, ethics
   and law, a question is not a build request) and `E:/Projects/Game-development-wiki/index.md`.
2. Identify the game (from the request or the repo you are in; ask if unclear). Read its hub in
   `E:/Projects/Game-development-wiki/games/<game-slug>/` and the game repo's own GDD / design docs. A game with no hub
   yet: create one from `templates/game.md` (INGEST in CLAUDE.md).
3. Route by task:
   - mechanics, loops, progression, FTUE, retention, GDD sections, genre questions → `gamedev-design`
   - currencies, faucets/sinks, pricing, IAP, ads, battle pass, loot box law → `gamedev-economy`
   - XP/difficulty curves, combat math, sims, spreadsheets, playtests, KPIs, A/B tests → `gamedev-balance`
   - HUD, menus, feedback, responsive/touch, accessibility, tooltips, UI animation → `gamedev-ui`
   - art direction, palettes, sprites, animation, atlases, AI art, icons, SFX/music, asset licences → `gamedev-art`
   - engine choice, game loop, performance, loading, saves, netcode, anti-cheat, mobile browsers, portals,
     Unity project setup and profiling, desktop saves, Steamworks, Steam Deck → `gamedev-tech`
   - checking a build, sandbox, mockup or design before it goes to the owner → `gamedev-qa`
   - a new game idea, pitching concepts, "is this worth making" → `gamedev-concept`
   - scope, prototypes, vertical slice, launch checklists (browser or Steam), live ops, postmortems → `wiki/production/`
4. Plan first, naming the pages you apply. Work happens in the game repo. Cite the pages; label your
   own reasoning as inference.
5. File decisions and results into the game hub, reusable lessons into the wiki pages, and add a line
   to `E:/Projects/Game-development-wiki/log.md`.
