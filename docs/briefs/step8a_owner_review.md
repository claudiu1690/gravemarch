# Owner review of step 8A (2026-11-29), collected by the lead

The owner played `Build/` (step 8A with the Knight tuning, a1499e4). Their words come first, then what each note
means. **Status 2026-11-29 22:15:** the owner chose a sandbox ("I check the sandbox, you add it after my OK").
- Done in the lane copy E:\Projects\Gravemarch_lanes\inventory, commit bd71b6e (main and Build/ untouched): the
  Knight sandbox (`Builds\Sandbox\Gravemarch.exe`, launched with `Tools\RunSandbox.ps1`, its own save) and the
  stage 1 fixes for notes 2, 4, 8 and 9.
- Research (Codex): `docs/research/step8a_*.md`. Proposals (Fable): `docs/briefs/step8a_review_proposals.md`, with
  5 questions for the owner.
- Waiting on the owner: their sandbox check, and answers on Purge A/B/C and the effect questions. Not started:
  bigger effects (3), per-weapon moves (10), pause tabs (1, 5, 7), Purge (6).

1. "bring back the backgroudn of the invetory"
   Step 8 removed the Inventory's background panel. Put it back, keeping the textured Synty INTERFACE art. Keep the
   new sorting, rarity colours and hover stats.
2. "i had multiple skills on melee, and one of them didn't trigger at all. i had a mace equiped maybe something to
   do with that?"
   One Knight technique doesn't fire with a mace. Find out why: a missing clip, a weapon gate or a target check.
   Fix it for every weapon the player can equip.
3. "melee skills need more vfx. BIGGER / FLASHIER. i barely see them"
   Every Knight technique must read clearly at the default zoom in a crowd: bigger, brighter impacts, longer
   arcs and trails, ground marks, and shake or hit-stop where it fits.
   - Use the effects we already own. Keep the serious tone and the domain colours. Don't use red (elites,
     captains, bosses and Lords) or magenta (the enrage). Don't cover the hero or the foes.
   - Show before and after shots.
4. "grave quake looks like it doesn't trigger at all"
   Check whether it fires and whether it can be seen. Fix both.
5. "if you hit escape and highlight a skills to read it.. that skill will remain highlighted when you resume"
   The hover highlight in the pause screen stays on in battle. Clear it on resume.
6. "the purge mode is extremely boring. i'm having a hard time to figure out how this should play out. please
   investigate other games and tell me how they handle the first couple of levels because we're doing it wrong 100%"
   **Research only, no code.** Study how comparable horde and action games run their first one or two levels:
   pacing, enemy count, goals, rewards, and what the player does minute by minute. Compare that with Purge as it
   is now (`r40_clear_idea.md`, `r40_purge_build.md`) and bring the owner options to pick from.
7. "when the game is pause, that components if extremely crowded, we should have more sections in that component
   and toggle between them. should have at the top SKILLS / STATS / DOMAINS / INVENTORY"
   Split the pause screen into four tabs along the top: SKILLS, STATS, DOMAINS and INVENTORY.
   - Use the owned textured tab and plate art.
   - It must fit at 1920x1080 and 1280x720.
   - Show a side-by-side render before building it into the game.
8. "some skills are either not firing or not firing on a cooldown"
   Check every Knight technique, Red Harvest and Weapon Attack/Cleave on the sword, greatsword and mace. Measure
   the time between casts against each cooldown. Fix anything that skips, stalls or blocks another skill.
9. "the captain levitates when summoning skeletons"
   The captain floats during the summon. Keep it on the ground (root motion, height or animation).

10. "some of the skills are not following the attack of the weapon, because we have different type of weapons with
    different animations"
    Some techniques play a move or effect that doesn't match the equipped weapon's attack. The weapon types (sword,
    greatsword, mace, …) each have their own attack animations. Each technique's animation, swing arc and effect
    must match the weapon in hand: no sword slash on a mace, no greatsword slam on a one-hander.
    - Map every technique against every weapon type to owned clips only.
    - Where no clip fits, say so and ask before using a stand-in.
    - Related to notes 2 and 3; the skills lane owns it.

## Plan (proposed, not started)

| Lane | Notes | Who | Estimate |
|---|---|---|---|
| Skills | 2, 4, 8 (firing bugs) | Codex code, Opus tests | 2-3 h |
| Skills | 9 (captain) | Codex code, Opus tests | about 1 h |
| Skills | 3 (bigger effects, with shots) | Codex/Opus | 3-5 h |
| Skills | 10 (skills match each weapon's animation) | Codex code, Opus tests and shots | 2-4 h |
| UI | 1 (background back) | Codex code, Opus tests | about 1 h |
| UI | 5 (highlight on resume) | Codex code | about 0.5 h |
| UI | 7 (pause tabs: render first, then build) | Codex code, Opus renders | 4-6 h, plus the owner's look at the render |
| Research | 6 (Purge and the first levels) | research agent, no Unity | 1-2 h |
| End | merge, player build into Build/, shot check, 30-min soak (skill-firing code is battle code) | Opus + lead | 2-3 h |

- The skills and UI lanes run side by side, in separate project copies.
- The research runs alongside them; it needs no Unity.
- **Total: about 11-15 h** (note 10 lengthens the skills lane) from go to a new `Build/`. The Purge report arrives in the first 1-2 h.
- The pause-tab render needs the owner's OK before the build step. If they're away, that waits.

## Sandbox round 2 review (2026-11-30)
The owner played horde mode and the no-minimum skills: "the rest feels good". Two notes:
- "rime sweep - vfx has some kind of delay.. or is ahead.. can't tell.. but you need to investigate it"
- "shatterblow - vfx doesn't follow the weapon. it looks odd"
Codex is investigating both in the sandbox copy, with a frame-by-frame effect test.

## Owner decision 2026-11-30: fixed gear
No items and no inventory from now on: see docs/briefs/fixed_gear_runes_plan.md. Note 1 (the Inventory background)
is replaced by the RUNES tab. Note 7's tabs become SKILLS / STATS / DOMAINS / RUNES. Note 10 (per-weapon moves)
only keeps the chosen weapon's column.

## Owner review of the 30 Nov 20:32 build: menus
"when you hit escape during the game.. those tab up the top are atrocious... background doesn't make any sense.. what they
contained is not designed at all.. rune is an entirely different component... i think i like the design more of the runes
tab than our usual menu. so redesign all of the menus with this color / design"
Plan: Codex captures every screen as it is now, Fable designs a menu style and per-screen layouts from the RUNES tab,
Codex builds it, and every screen passes the layout audit (0 problems at 1920x1080 and 1280x720).
