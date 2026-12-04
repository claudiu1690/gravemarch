# Owner review of round 39 (2026-11-28), collected by the lead

Played `Build/` (round 39, step 7). The owner said "fix those". Their words, then what each note means.
The owner is very unhappy with polish: every fix must look finished in the player, checked in shots.

1. "on each battle on the campaign map i don't need to see LEVELS how many it's shit."
   The map's battle card shows a levels count. Remove it everywhere on the map.
2. "same on battle on the map what is SWITCHES ON NOW ????" Sub-notes:
   1. "LOOT HERE ? sounds confusing and bad.. PUT CODEX / OPUS TO RESEARCH OTHER GAMES FOR THIS AND ADAPT IT"
   2. "if you win.. again.. wtf is this ... also the domains there are getting outside of their art boxes"
   3. "Vaul[t] choose 1 of 3.. man the wording and everything in this component is ... shit"
   The whole map province card (`GMConquestClassicCard.cs`, `GMConquestProvinces.cs`, `GMMapWords.cs`,
   `Campaign.cs` lines ~555) reads badly: "Switches on now", "If you win", "Loot here", "Vault: choose 1 of 3".
   Domain chips overflow their art frames. Research how other games preview what a map node gives, and adapt.
3. "when joining the first battle cold warrow, the enemies are on the side.. i can barely see them .. they need to
   roam around not in a ... corner"
   Battle 1 (Cold Warrow) quiet-opening wanderers sit at one side, off camera. They must roam the field in view.
4. "we should not be powerfull enough to one shot everything ... on the first battle. CHECK OTHER ... GAMES !!!!"
5. "LOWER THE ENEMY COUNT.. THEY COME AT YOU IN GROUPS OF 5-6 AT THE SAME TIME.. it's like everything is extremly
   scripted. i should be able to get them one by one.. or 2 not comming at me from all directions on the first map"
6. "if I'm one shotting everything at lvl 1.. why ... will i need extra powers ?"
   Notes 4-6: battle 1 is too easy per enemy and too crowded and scripted. Enemies come singly or in pairs, not
   from every side; a level-1 hero needs several hits per basic enemy, so the level-up powers matter. Research
   other horde games' first minutes and adapt.
7. "the UI during the battle up top.. large ... solid color background with little writing nothing helpfull.."
   The top battle HUD band: a big flat fill with little, unhelpful text. Rework it on the existing textured art,
   showing what actually helps (research other games).
8. "on the skull that appears.. the tooltip says 1skull... unpolished ... UI."
   The map loss-skull tooltip reads "1skull". Plain, finished words that say what the skull does.
9. "wtf is NEXT GROUP button ??????"
   A button labelled NEXT GROUP appears somewhere (find it). Explain it or remove it; no unexplained controls.
10. "the outside of the map is one solid color.. the pale keep towers get outside of the map looking bad. either
   extend the map to make it more nice looking or check other games and come up with solutions."
   Battle fields end in a flat colour; the Pale Keep towers stick out past the ground. Fix the edges.
