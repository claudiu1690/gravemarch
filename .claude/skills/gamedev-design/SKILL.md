---
name: gamedev-design
description: Design game systems for the owner's games (Ground and Pound, Gym Wars, Irongate City, Ashwood, or a new game) from the game dev brain - core loops, mechanics, progression, onboarding/FTUE, retention, rewards, quests, daily rewards, loot, matchmaking, narrative, genre conventions, and GDD sections. Use for "design a mechanic", "how should progression work", "write the GDD section", "review this design", "what do games in this genre do".
---

# Game design

Pages live in `E:/Projects/Game-development-wiki/wiki/`. Read `E:/Projects/Game-development-wiki/index.md` first, then:

1. The game's hub (`games/<slug>/`) and the game repo's GDD / design docs. They win over the wiki.
2. The genre guide in `wiki/genres/` for the game's genre: it lists the mechanics, economy, balancing and
   UI pages that matter for that genre.
3. The specific pages: `wiki/design/` (Core Loops, MDA Framework, Player Motivation, Onboarding and
   FTUE, Retention Design, Progression Systems, Reward Schedules, Session Design for Browser Games …)
   and `wiki/mechanics/` (the mechanic catalog, including Enemy AI and Spawn Directors, Camera Design and
   Level-Up Card Drafts). Genre guides for the Steam games: Survivors-likes, Push-Your-Luck Games,
   Survival Crafting Games, Third-Person Action Combat, Turn-Based Party Combat.
4. For a written design, use the shape in `wiki/production/Game Design Document.md`: goal and player
   fantasy, loop, rules, numbers (as data, not prose), UI touchpoints, edge cases, metrics to watch,
   open questions.
5. Check every proposal against the pitfalls on the pages you used, including the ethics flags on
   Reward Schedules, Energy and Timer Systems, Gacha and Pity Systems and Daily Rewards and Streaks.

For a brand-new game idea use `gamedev-concept`; before relaying a design to the owner run the
"Before relaying a design" checks in `wiki/production/Build QA and Handover Checklist.md`.

Name the pages you applied. Numbers that need tuning go to `gamedev-balance`. File decisions into the
game hub and log the work in `E:/Projects/Game-development-wiki/log.md`.
