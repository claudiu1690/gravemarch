# Round 29: the owner's review, part 1 (lead, 2026-11-24)

Source: `docs/briefs/r29_owner_review.md` (owner's words). The owner said "do those"; more review notes follow
later and may be added to this round. Standing rules as in `r27_round3.md` (proof in a player build, shots you check
yourself; only Core A writes `Build/` through `GMCoreBuild`, mirror first; owned art only; red is for elites,
captains and bosses, magenta for the enrage/ward; never grey; plain text).

## Core A (rules)
1. **Arena from four directions.** Every Arena wave, both factions, splits its bodies across all four stairs/sides
   (spread evenly, specials included; a single elite or boss picks a side by seed). The wave table's "far stair /
   two stairs" placements are overridden by the owner. Proof: high view of waves 1, 6 and 12 per faction with
   enemies visibly arriving from all four sides.
2. **More enemies per Arena wave.** Multiply the horde counts in the wave table by **1.6** (one tunable constant;
   elites, captains, Warden, Champion and Tyrant counts unchanged). Keep 60 fps average and a 1% low of at least 50
   in the player build; if not, tell the lead the highest multiplier that holds. Re-run both Arenas to wave 20 and
   report time, level and result; they should still be winnable but harder.
3. **Arena spawns like other battles.** Undead rise from the ground with the grave spawn used in Holds and Marches;
   demons appear in the flame spawn used elsewhere. Reuse the existing spawn code; no instant pop-ins.
   **Demon portals:** when one side gets 15 or more demons at once, they come through a portal at that side
   (open ~1 s, bodies stream out over ~2 s, close). VFX makes the portal; you call it.
4. **Enemies are no longer interrupted by every hit (all battles, not only the Arena).** Today hits cancel enemy
   attacks, so constant damage means bosses, elites and captains never land a blow. New rules:
   - **Once an attack's wind-up starts, ordinary hits never cancel it**, for every enemy.
   - **Bosses, Lords, elites, captains, Oath-bearers, the Warden, brutes:** no flinch from ordinary hits at all.
     Only explicit stagger effects (Cleave, Iron shockwave, etc.) can stagger them, and then at most once per 4 s
     (after a stagger they are immune for 4 s). Iron's Dominion "Unbroken Line" ("Your strikes also stagger elites
     and break their attacks") keeps working as its text says, under the same 4 s limit.
   - **Horde bodies:** may flinch from hits only when not attacking, at most once per 1.5 s.
   - Proof: a test where the hero stands and swings at a Bone Captain, a Lord and the Pale Regent in a duel; log how
     many of their attacks started and how many landed (before vs after); a Hold run to show the battle still plays
     fair (time, flasks used, damage taken vs round 27's run on the same seed).

## VFX
- **Demon portal** for Core A's call: a ring of fire opening on the ground or upright at the Arena's stair top,
  ember-orange and deep gold (not red, not magenta), ~3 m tall, open 1 s, hold while bodies stream out, close
  0.5 s. Owned packs only (All In 1 VFX Toolkit, Synty Particle FX). Proof: three stills (opening, open with demons
  coming through, closing) from the player build.

## The lead checks before the owner sees it
Arena waves from four sides with the new spawns and a portal; the bigger wave counts with fps; a captain and the
Regent landing hits while being hit; the Hold comparison. Then the final build when the lead says go.
