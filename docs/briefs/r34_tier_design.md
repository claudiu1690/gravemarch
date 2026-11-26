# Round 34: tier design for the Harrowmark (Fable, 2026-11-25)

_One page, no build. Feeds roadmap step 6 "Map boss, tiers and new maps" (`docs/plan/plan.json`) and
`docs/design/GAME_LOOP.md`. Every number is a **start value to tune**, not a measured fact. Not checked while writing:
the gear rules in `r19_gear.md`, what lit ground does in code today, how many provinces the map has. Two assumptions the
owner should confirm are marked **(assumed)**._

## The idea in one line

The same land, three times, and each time the enemy comes back **better armed, better led and under a worse sky**, so
the build that won last time has a hole in it.

## The three tiers

**Night (assumed: this is the game as it stands today).** Tier Storm and Eclipse are the two harder ones.

| | Night | Storm | Eclipse |
|---|---|---|---|
| Sky and land | Today's look. | Rain, wind-bent grass, lightning that lights the whole field for a blink. Deep blue-green, wet stone, strong colour; not washed out. | A black sun with a white rim. Indigo sky, copper light low on the horizon, long shadows. Lit ground (pale gold) is the only warm place. |
| Tier glow on every enemy | None. | Cold blue-white: eyes and weapon edges, a faint flicker when lightning strikes. | The body is darkened and wears a thin white rim, like the sun above it. |
| Enemy kit (owned Synty/Sidekick) | Rusted, bare, mismatched. | Shields, helmets, wet cloaks. | Full plate, crowns and veils on the casters. |
| New enemy behaviour | Today's. | **Shield-bearers** walk in front and block from the front: go round them, break the shield with a heavy hit, or use area and pierce. **Flanking archers** circle to your side instead of standing in the line. | Storm's, plus **casters**: one lays curse ground you must leave, one raises a few of the fallen once. Kill order starts to matter. |
| Lords | Today's attacks. | Each Lord gains one new attack. | Each Lord gains a second, and changes pace at low health. |
| Province modifiers | None. | One per province, shown on the conquest map before you march. | Two per province. |
| Gear drops | Today's. | A better grade, visibly finer on the hero. | The best grade; a few pieces with an effect found only here. |

Glow colours stay clear of the reserved ones: red (elites, captains, bosses, Lords), magenta (enrage), pale gold (lit
ground). An elite in Storm is still red first; the tier glow sits under it. Nothing turns grey: the harder tiers are
darker **and** more saturated.

**Modifiers (start list, plain names, one line each on the map):**
- Storm: *Lightning* (marked ground is struck every so often; it hurts the horde too, so you can lure them in);
  *Forced March* (the surge comes earlier); *Flooded Ground* (low ground slows everyone); *Shield Wall* (more
  shield-bearers).
- Eclipse: *Black Sun* (enemies outside lit ground slowly heal); *Two Captains*; *The Dead Rise Once* (part of the horde
  gets up again); *No Shrine*.
- A harder modifier means a better drop from that province's Lord. The route across the map becomes a choice of risk as
  well as of Domains. Whether modifiers are fixed per province or re-rolled each conquest is open.

More health and damage per tier is allowed, but it is the last lever, not the first.

## The map boss and the unlock

- **The Pale Regent** stands at the top of the Harrowmark and is the map boss on every tier. He stays humanoid, so step 6
  should not need the giant-animation purchase (the owner's yes is needed anyway if that changes).
- **Kill him on Night:** the conquest map plays the reveal. The storm rolls in over the map and the Storm tier opens.
  **Kill him on Storm:** the sun goes dark over the map and Eclipse opens. **Kill him on Eclipse:** the Harrowmark is
  truly won; in step 7 this same beat also opens the Emberfells.
- He is not the same fight three times: Storm adds an attack and guards with shields; Eclipse adds a second and a
  change of pace when he is nearly dead **(assumed: he returns each tier; the story must allow it)**.
- A tier is picked when you start a new conquest. Lower tiers stay open for farming and for trying another character.
- The conquest map shows the tier at a glance: the weather over the land, the tier's name by the land's name, and each
  province's modifiers under its Domains.

## What carries over

| Starting a new conquest (new tier, or later a new land) | |
|---|---|
| **Resets** | Domain points (your route is your build again), province ownership, level and cards. |
| **Kept** | Gear, collected Lord's Sigils, characters, tiers unlocked. |

So a new conquest is never from zero: you arrive with better gear and more Sigils to choose from, into a harder land.

## What changes for the player

Times are rough guesses that depend on battle length and provinces per map; both are still open.

- **Around hour 1 (Night, first provinces):** learning the horde, the first Lord duel, the first Sigil. Any build works.
  The map already shows a locked mark beside the land's name, so the player knows there is more above the Regent.
- **Around hour 10 (Storm):** the Regent has fallen once. Now the front rank has shields, so a pure single-target build
  stalls and the player wants area, pierce or a heavy hit, which changes the route for Domain points. Archers come from
  the side, so standing still is punished. Lords the player knows have a new attack to learn. Modifiers make "which
  province next" a real choice. Storm gear is the chase.
- **Around hour 50 (Eclipse and beyond):** the player owns most Sigils and picks one per plan. Casters force a kill
  order; lit ground decides where to fight. They take hard modifiers on purpose for Eclipse-only gear, run a second or
  third character through the tiers with a different starting Domain, and (from step 7) carry all of it into the
  Emberfells.

## Rounds 34–36: do not break, and prepare

**Round 34 (sound)**
- Ambience in two layers (land bed + weather), so Storm adds rain and thunder without rework.
- A music slot and a reveal-sting slot that can stay empty; victory over the Regent must not sound like the end of the game.
- The bell stays the Regent's and victory's sound only.
- Voice limits must leave room for a new common sound later (blade on shield).

**Round 35 (stand-in enemy looks, more battlefields, the Regent's ending)**
- Keep a ladder of kit: do not spend the best owned armour sets on Night enemies; Storm and Eclipse need to look better.
- No glow on ordinary Night enemies, and no red on them. Enemy materials should be able to take one tint/rim value later.
- Lighting, sky, fog and weather per battlefield as a profile that can be swapped, not baked in, so a tier is a profile
  change. Check lit ground still reads pale gold under a darker profile.
- The Regent's ending ends on the conquest map with room for a reveal, not on "The End" or credits, and its words must
  not say he is gone for good.
- Save data: record the highest tier cleared per land now (even if it is always the first), and keep Domain points
  stored apart from gear, Sigils and characters so a reset touches only the points.

**Round 36 (two Sidekick characters)**
- Characters are kept across conquests and tiers; do not tie unlocking or stats to Domain points beyond the starting Domain.
- Hero colours stay away from red, magenta, the Storm blue-white and the Eclipse white rim, so heroes never read as enemies.
- One hurt/effort voice set per character in the audio system.

## Open for the owner

1. Is Night today's game, with Storm and Eclipse above it (three tiers in all)?
2. Does the Regent return on every tier, or does each tier want a different final boss?
3. Modifiers: fixed per province, or re-rolled each conquest?
