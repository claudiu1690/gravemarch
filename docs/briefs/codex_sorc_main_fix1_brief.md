# Sorcerer main port, fix 1 (Codex)

Same rules as `docs/briefs/codex_sorc_main_port_brief.md`. Don't run Unity; compile offline in all configurations.

The lead built `Build/` and ran `Tools/RunSorcererMarchProof.ps1`. It passed: 3 battles, 20 cards, 6 spells.
The hero pick and the level-up cards look right. The captures are in `docs/shots/sorcgame/`, and three things are wrong:

1. **`runes_staff.png`: the staff in "YOUR STAFF" is a flat grey, untextured model.** The owner hates grey. Make it
   render with its real Sidekick/pack materials and colours, as on the hero, using the same shader the hero's staff
   uses in battle. Don't swap pack materials. Find out why the render path loses the material in the player (a
   shader stripped from the build, a `_ColorMap` vs `_BaseMap` read, the render layer or light, or an editor-only
   load) and fix it. Make sure it works for all four looks.
2. **`runes_staff.png`: the right-hand panel says "Your sword adds nothing yet."** For the Sorcerer it must say staff.
   Check every RUNES/SKILLS/STATS string for Knight-only words ("sword", "greatsword", "blade") shown to the Sorcerer.
3. **`battle_three_spells.png`: a flat, bright teal, 12-sided faceted blob, about 3 m across, sits around the hero.**
   Find which skill draws it; the log says Bulwark cast 15 times.
   - If it is a Sorcerer skill, it must match its approved look-16 effect.
   - If it is the shared Bulwark, check whether the Knight's Bulwark draws exactly the same thing in the game
     (compare the code paths). Report it, but don't change the Knight's look.

Report in `docs/briefs/codex_sorc_main_fix1_report.md`: the cause of each item, the fix, and the files changed.
