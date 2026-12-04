Core A on your phase 1 report: you may also own Core/Scripts/Hero.cs this round (no other lane touches it): make carried skills (Grave Spikes and any other auto-target) not pick waiting/patrolling bodies that are not aggroed, so the hero never wakes a pack from off screen.

Round 40 BATTLE1 lane, phase 2 (Core A). The research is written: `docs/research/r40_research.md` section 2 (read
"What battle 1 does today" for the code map). The owner has since overridden its arrival plan twice. THIS brief is the
decision; where the research disagrees, follow this. Build on your phase 1 work where it fits, same files and rules as
your first brief.

Owner, in order: "most are one hit. i want one hit but not 5 at a time." then "don't send 2-3 at a time... let the
player agro them... do what the other games do".

## Battle 1 (Cold Harrow, `Number == 1`) works like an action RPG field (Diablo, Path of Exile, Last Epoch)
- One-hit kills stay: do NOT change hero damage or enemy HP (no x1.75). Revert any HP change you made.
- No spawning at the player: no arrivals rising round the hero, no enemies running in from the edges, no full ring,
  ever, in battle 1. The ActsDirector/`TwoSides` arrival groups, surges and spawn-at-hero paths are off in battle 1.
- Placed across the field: singles and pairs spread over the whole walk area (not clustered, not in a corner), idle
  (look clips) or wandering on short patrols (6-10 m, 0.6x speed, look pauses at the ends). Many in view from the start
  camera: at 0:05 at least 3 groups on screen, in front and to both sides.
- They wait to be aggroed. A group comes at the hero only when the hero is within 9 m with line of sight (start value)
  or when one of it is hit. Only its own partner joins; no chain alarm across the field (the round 39 alarm links do
  not reach other groups in battle 1). The startle clip plays on aggro as today.
- Keep XP flowing: when the field thins, place new singles and pairs out of view and at least 25 m from the hero, on
  the walk grid, also waiting. Keep about 20-28 waiting on the field (start value 24). Tune that count (and, only if
  needed, the battle 1 horde kill XP) so battle 1 gives near 9-10 level ups with the autopilot; fewer is fine; near
  miss is fine; no top-up rule.
- The Bone Captain stands at a spot on the field with a pair beside him, waiting like the others; the existing Herald
  line at 2:00 says where he is (e.g. "A Bone Captain stands by the north graves", using a direction or landmark the
  field has). He comes only when aggroed.
- The battle clock, acts/sky steps, shrine and how battle 1 is won stay as they are (the battle still ends the way it
  ends today); only how enemies appear and engage changes. If the win condition needs a kill count or a timer that
  assumed the old arrivals, keep it reachable and say what you changed. The quiet-opening wake at 0:30 must not send
  the field at the hero: after wake the groups keep waiting.
- Battle 2 onward: step 7 as it is (unchanged), for now. Other battles' wanderers: unchanged.
- The bot (`-autotest`): it must walk to groups to fight them (it can no longer wait for them to come), so battle 1 still
  ends in a win with the autopilot. Write that path in your own AutoPilotR40Battle1.cs.
- The research agent may add a short section on how ARPGs place packs and set aggro ranges to
  `docs/research/r40_research.md`; if it is there when you read it and gives better start values, use them and say so.


## Start values (research section 5 "how ARPGs place packs", the lead's pick; these replace the numbers above)
- 12 packs, 20 bodies, mostly 1-2 per pack, homes at least 9 m apart. The nearest two packs are the in-view wanderers.
  About half patrol 6-10 m; the rest stand and look around.
- Aggro at 8 m all round, or 10 m in a 60-degree front cone, with line of sight, or on a hit. Only its own pack joins.
- Leash: 20 m from home, or 6 s without seeing the hero: it walks home and heals 50% of its missing HP.
- Refill every 10 s if fewer than 14 are idle: a new pack rises off screen at 22 m or more and waits; it is never sent
  at the player. Packs grow to 2-3 at 2:00 and 3-4 at 4:00, with 28 alive at most.
- The Captain waits at a marked spot with a 2-body guard.
- No 4:00 rush at the player in battle 1 for now. The owner is deciding on a "the place wakes at half" test; do NOT
  build it, but keep one clear entry point (e.g. `WakeField(string cause)`) that would send the waiting packs, unused.
- Extra proof: time the gaps between fights in the player run (seconds from one pack dead to the next pack aggroed),
  logged as `[B1] gap <s>`, with min/mean/max.
## Lead decision (latest): keep it general
The owner is replacing the Hold with a new battle kind ("Purge", brief to come): a field of placed packs you pull,
the captain arrives when 3/4 are dead, win when the captain is dead and the field is empty. So:
- Build the placed packs, aggro, leash and refill as a general system (e.g. a `FieldPacks` partial / class with its
  settings in a table that `BattlePlan` turns on per battle), not hard-wired to `Number == 1`. Battle 1 is the first
  battle that turns it on this round.
- Keep the wake trigger ready (one entry point, unused) and expose counts the next brief will need: placed total, dead,
  idle, chasing.
- Do not build other Hold-specific battle 1 changes beyond this brief, and do not change field sizes.
## Proofs (player build `Builds\Player_r40_battle1\`, 1920x1080, under docs\shots\round40\battle1\)
- Battle 1 from the battle camera at 0:05, 0:30 and 1:30: enemies standing or wandering in view (hero standing still
  for 0:05 and 0:30; the bot playing for 1:30), plus the Captain's spot after 2:00.
- A short frame sequence (about 15 s) of the hero aggroing one pair: only that pair comes (write the ffmpeg command).
- Numbers over at least 5 autopilot runs of battle 1 (log lines Core A can grep, e.g. `[B1] ...`), and the same
  "before" numbers from the unchanged build: hits to kill a Risen Soldier at level 1 (per move type); waiting, chasing
  and alive counts at 30, 60 and 120 s; the largest group chasing at once (and the largest group that aggroed together);
  placements by distance from the hero (none under 25 m after the start); kills; level ups; win or loss.
- A regression run of battle 2 and one later battle: alive peak and level ups unchanged.
Update `docs/r40_battle1_commands.md`, then report.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
