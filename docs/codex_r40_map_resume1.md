Round 40 MAP lane, phase 2 (Core A). The research is written: `docs/research/r40_research.md` section 1, "Adapt for
Gravemarch". Build note 2 now, on top of your phase 1 work (keep it), same files and rules as your first brief.

Note 2: "same on battle on the map what is SWITCHES ON NOW ????", "LOOT HERE ? sounds confusing and bad", "if you win..
again.. wtf is this ... also the domains there are getting outside of their art boxes", "Vaul[t] choose 1 of 3.. man
the wording and everything in this component is ... shit".

Build the research's new card exactly (its "New card order", "Exact replacement lines" table and "Rules for the coder"):
- Headings: "Rewards" (was "If you win"), "The fight" (was "The battle"), the Card Domains block, "Risks". No "LOOT HERE"
  caption, no "Switches on now", no "Skulls: none" row, no levels line (phase 1).
- Each reward one line with an owned Synty INTERFACE icon: "+2 Hex  Hex 1 -> 3" with the dim "1 more for X" under it,
  "Unlocks X" only when this win reaches a threshold (effect line in the hover), "A helm, from the Warden's chest",
  "Pick 1 of 3 relics, from the vault", "X, from the Champion", "X, from the Lord", "Pick 1 of 3 relics, and X, from
  the Regent". Hovers as the table says. Use the real loot nouns the game has (check what the vault really offers:
  if it is gear, say gear, not relics).
- The fight: the battle line, Army, Event, the loss skull line ("Loss skull: one more Bone Captain at 2:00." /
  "2 loss skulls: ..."), matching your phase 1 skull wording.
- The tag hover and `GMMapWords.Reward` / `Tag`: "Unlocks X" wording, no "Switches on".
- Risk chips: "No Shrine - +50% Grave-iron" style label (use a plain separator that the font renders), hover keeps the
  rule and what it pays.
- Domain chips: never outside their art frames. Autosize with a 70% floor; three per row at 1920 wide, two per row
  below 1600 px if a label still does not fit. Check every Domain name and every chip state.
- `Campaign.LootLines` (Core/Scripts/Campaign.cs ~555) is not yours: build the new wording in your own map code from
  the same data (or write the exact replacement lines for Campaign.cs into your report for Core A). The "LOOT HERE"
  caption is built in `UI/Editor/GMUIBuilderBattle.cs` near line 758: you may change only that card block in that file
  (the HUD lane owns the rest of it); if the card is built at runtime, hide the caption in your own code instead.
- No flat fills; the existing classic plates, frames and rules. Text fits at 1920x1080 and 1280x720.

Proofs (player build, 1920x1080 and 1280x720, under docs\shots\round40\map\, "before" from the unchanged build first,
or reuse your phase 1 before shots where they match): side-by-side before/after cards for battle 1 (Cold Harrow), a
Domain province that unlocks a bonus, a vault/Treasure province, a Champion province, a Lord province, the Pale Keep
(Regent), a card with an army and event, the Risks row on, a card with one and two loss skulls; hovering a Domain point
row and a reward row; the tag hover. A text-fit log for every card line and chip at both sizes (`[MapFit] <province>
<row> fits=<true|false>`), all true. Update `docs/r40_map_commands.md`, then report.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
