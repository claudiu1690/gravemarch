---
name: gamedev-qa
description: Check a build, sandbox, mockup or design before it goes to the owner of the game (Gravemarch, Graveyard Shift, Workshop Gamble, TurnBattle, Skeleton Workshop, THAW or any game in the game dev brain) - player-eye pass, weapon/tool grip close-ups, every-state testing, UI layout and wording audit, idle-time count, build cadence, handover note. Use for "test the build", "is it ready to show", "check before handover", "QA pass", "write the build brief checks", "review this design before I relay it".
---

# Build QA and handover

The rules live in `E:/Projects/Game-development-wiki/wiki/production/Build QA and Handover Checklist.md` (the source of truth).

1. Read that page, the game's hub in `E:/Projects/Game-development-wiki/games/<slug>/`, and the game repo's own QA or polish
   docs (they win where they are stricter).
2. Pick the check level from the page's cadence table (per change / midpoint / final / POC). Don't add
   player builds the table does not call for.
3. For a build brief: paste the matching checklist sections into the brief and ask the lane for player
   screenshots of every owner-visible item, in the state the owner will see it.
4. For a handover: launch the exe from the owner's launcher with no flags, press the keys the note will
   name, look at full-size shots yourself, and run the player-eye pass. Fix basic misses first.
5. For a design: run the "Before relaying a design" checks (earn/spend/fail per term, dominated options,
   5–6-skill player, changes vs what the owner was told).
6. Write the handover note in the page's format, saying what was checked in the player, what only by
   autotest, and what not at all. Delete proof shots after the check.
7. A new kind of miss the owner finds becomes a new dated line on the page; log it in
   `E:/Projects/Game-development-wiki/log.md`.
