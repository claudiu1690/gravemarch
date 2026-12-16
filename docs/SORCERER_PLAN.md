# Gravemarch: Sorcerer step plan (step 6)

_Written 2026-12-11 from docs/BUILD_DESIGN.md (approved 7 Dec) section 2.3 (Sorcerer spells, staff, main attack,
forks outline) and 7.2 (his four builds), and docs/briefs/sorcerer_design.md (1 Dec spell looks). Same shape as
docs/KNIGHT_PLAN.md, which finished in about a day (planned 7 Dec, done 8 Dec). **A plan only: no code until you say go.**_

**Done when:** you can pick the Sorcerer at hero select and play a full march with him in the player build:
a slim staff with a flame, the three-cast main attack, his 8 launch spells each with two Paths you can see and feel,
his looks at 1, 8 and 20 Lord wins (KnightLooks.cs milestones), and the march systems (spoils skills, map tags, runes, impact) working for him.

## Where he stands today (checked in the code, 11 Dec)

| Piece | Today | Step 6 does |
|---|---|---|
| Hero select | Merged today; the Sorcerer is a pick next to the Knight | Check it end to end with the finished Sorcerer |
| Spells | All 13 in code (12 spells + Staff Bolt), all dealt, with the old upgrade, Mastery and Capstone cards | Park 4 (Rime Lance, Withering Glyph, Blood Ray, Marrow Shards: kept in code, never dealt); 8 launch spells get Paths |
| Paths (forks) | The Knight's 15 have them; the Sorcerer has none | 9 Paths: Staff Bolt + 8 spells, 18 sides, about 56 side cards (outline in BUILD_DESIGN 2.3) |
| Main attack | One small teal dart every second | Two quick bolts, then a heavy two-hand cast that bursts where it lands |
| Staff | The "bundle of sticks" (you disliked it) | One slim staff, taller than him, small corpse-light flame in the head that flares on each cast and takes the rune's Domain colour |
| Looks | Outfit 7 (not purple) | Robe and staff change together at 1, 8 and 20 Lord wins (KnightLooks.cs milestones), as the Knight's armour does |
| Owned art | 10 Synty staffs (Dark Fantasy 1, Dark Fortress 3, Dungeon Realms 6) and the generated necromancer staff; ~636 owned effects; Kevin Iglesias spellcasting clips | No new animation, no new pack |

## Step A: render sheet + design (about 1 hour, runs in parallel)

1. **Staff sheet (Codex + me):** all 10 owned staffs in his hand, battle camera and close-up, with the flame
   candidate; and the two-hand cast clip with a slim staff (the heavy third cast depends on it; fallback: the
   staff-hand clip slowed). **You pick the staff from the sheet.**
2. **Path design (Fable, docs only):** `docs/briefs/sorcerer_paths_design.md`: for each of the 9 Paths both sides
   ready to build: behaviour, numbers, plain card text (no rank teasers, no "Fork", no "pays"), the owned effects for
   each side checked to exist (by asset GUID, never reused across skills), the brighter first cast, and how to test.
   Also the 4 new spells' looks (Glacier Heart, Witchfall, Bloodstones, Charnel Skull) where the code uses stand-ins.
   Checked against the map before you see it: no dead pick at hero select, a player holding 5 or 6 skills, each
   of his four builds (Bolt Storm, Winter Siege, Witch-hunter, Blood Engine) reachable on a dealt march.
3. **Effects sheet:** the candidate effects for the 18 sides, rendered at the battle camera. **You pick** while step B
   builds.

## Step B: four Codex lanes at once (2 to 3 rounds)

| Lane | Builds | Owns |
|---|---|---|
| 1. Staff, main attack, kit | Your staff and its flame; the three-cast Staff Bolt and its Paths (Forked Bolt / Grave Bolt); parking the 4 spells; Paths wired for the Sorcerer in the shared Path system; looks at 1/8/20 Lord wins; impact weights and shake for his spells | Shared card, build and hero files (only lane 1 edits them) |
| 2. Frost + Hex | Hoarfrost Field, Glacier Heart, Witchmark, Witchfall: both sides each | Those spells' behaviour and effects |
| 3. Blood + Bone | Red Tide, Bloodstones, Grave Spikes, Charnel Skull: both sides each | Those spells' behaviour and effects |
| 4. March fit | Spoils skill offers, map Domain tags and deal rules dealing his spells; runes (Still Winter, Blood runes' burning blade → his staff) working on him; the bot (AutoPilotSorcerer) playing a full march with Paths | March, rune and bot files |

Each lane works in its own project copy; per change compile + quick editor test only. You get one sandbox exe
that opens straight on the Sorcerer's Paths, not one per lane.

## Step C: one proof pass, your review, the final build (1 or 2 rounds)

- Lanes merged; one player build; bot marches with the Sorcerer (Paths opened, deaths, damage share per spell:
  the 1 Dec proof had Witchmark at 1.6% of damage, so Witch-hunter is only a build if its Paths move that number;
  Marrow Shards + Spikes did 56%, which is why Shards is parked).
- I play it myself first: staff in the hand at full-res close-ups (no clipping, right way round), each spell base /
  side A / side B at the battle camera, hero select → march → battle → spoils → map with him, Esc and pause.
- **You play the Paths in the sandbox exe**, then fixes, merge, player build to Build\ (Build_previous\ kept).
  Proof shots deleted after your review.

## Your checkpoints

1. Say go on this plan.
2. Pick the staff from the sheet (step A).
3. Pick from the effects sheet (during step B).
4. Play his Paths in the sandbox exe (step C).
5. Play the final build.

## Size (from measured rounds: one Codex round takes 20 to 60 minutes; the Knight step took about a day)

Step A about 1 hour; step B 2 to 3 rounds with the lanes in parallel; step C 1 or 2 rounds. About 5 to 6 rounds,
roughly 3 to 5 hours of work plus your reviews. Most likely spread over one to two days with your picks in between.

**Risks:** the two-hand clip may fail with a long staff (fallback named above); lane 1 alone owns shared files so
the lanes don't collide; a rejected effect sends only its lane back for one round; his life (240) against today's
harder battles is unknown until the bot runs, so a balance round may be needed.

## Not in this step

The 4 parked spells (later list), Ash as a 6th Domain, controller support, new animation or packs, sound (waits on
the pack purchase).
