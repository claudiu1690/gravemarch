# Gravemarch: reset each battle, or carry?

_2026-11-18. Written by the Fable creative-direction agent for the owner. Nothing here is built. Numbers marked "proposal" are to be tested. Based on `GAME_LOOP.md` and the round-12 result reported by the lead (level 9, 15 and 20 after provinces 1, 2 and 3; no damage taken in battle 3)._

## My answer

**Reset the level every battle, but let your conquests buy you a stronger start.** I call it the **opening hand**: before each battle you choose a few abilities to start with, and the number grows as you take the map.

In plain words:

- Every battle you start at level 1 and build up again with the cards. That climb from weak to unstoppable is the fun of this kind of game, and you get it in every province instead of once.
- What you conquered still counts, in three ways you can see. Your Domain points make you hit harder and decide which cards show up. Your Lord's Sigil comes with you. And you no longer start with nothing: you march in already holding abilities you picked.
- So province 10 does not feel like province 1. You start stronger, the cards are better, and the enemies are tougher to match.

## Why not just carry everything

Three reasons, the first one decisive.

1. **We run out of cards.** There are 10 abilities with 5 levels each, so 50 upgrades in total. The test hero was level 20 after three provinces. At that pace every ability is maxed around province 7 or 8, and the last twelve provinces have no level-up choices at all (my arithmetic from the lead's numbers). Choosing 1 of 3 is the heart of the game; it would be gone for most of the map.
2. **Scaling the enemies up cancels the reward.** If enemies grow exactly as you do, getting stronger changes nothing. If they don't, you get battle 3 of the test: no damage taken, nothing to do.
   > [!note] Inference
   > There is no stable middle over 20 battles. One lucky build early makes the rest of a 2.5-hour map trivial; one bad build makes it a slog you cannot fix.
3. **It is not the game you asked for.** In Halls of Torment the character's level resets with each run ([Prima Games](https://primagames.com/gaming/how-to-get-your-characters-to-level-100-in-halls-of-torment), search summary 2026-11-18). In Vampire Survivors each run starts fresh and only gold-bought power-ups stay ([Wikipedia](https://en.wikipedia.org/wiki/Vampire_Survivors)). In both, what you keep is the slow layer: blessings, items, unlocks. Our slow layer is Domain points, Sigils and gear.

The game that does carry everything is Brotato: one run of 20 short waves with a shop between them, under 30 minutes in total (Brotato wiki, in concepts v3 §1; [[ARPG Market Survey 2026]]). That works because the whole run is short. Our map is about 20 battles of 8 minutes, more than two and a half hours.

`GAME_LOOP.md` already leans this way: it says random cards "keep each battle different". That is only true if each battle starts fresh.

## The options side by side

| Option | First minute | Minute 8 | Province 10 | Does the route matter? | Fair difficulty? | Main risk |
|---|---|---|---|---|---|---|
| **1. Full reset** | Weak, one ability | Strong | Same climb as province 1, with bigger numbers | Yes, through Domain points | Easy to tune: we know roughly how many points you have at each depth | Conquest can feel like it gave you only numbers; the first minute is slow every time |
| **2. Carry all, scale enemies** | Already strong | Nothing new to pick once maxed | No choices left; a numbers race | Less: every route ends with everything | Hard: too easy or pointless, as the test showed | The cards die; one build decides the whole map |
| **3a. Keep skills, reset their levels** | All abilities firing at level 1 | Levels climbing | You own all 10 by now, so cards only add levels | Weakly | Fair enough | No more "new ability" moments; every battle becomes the same |
| **3b. Pick 2 to keep** | Your two favourites, ready | Strong | A plan you chose, plus fresh cards | Yes, and your own choice adds to it | Easy: a fixed, known head start | You may keep the same two for ever |
| **3c. Carry a fraction of the level** | Somewhat strong | Strong | Hard to tell what you kept | Somewhat | Tunable but invisible | Players can't see or feel the rule |
| **3d. Stretches between rest points** (carry for 3–5 provinces, then reset) | Strong inside a stretch | Maxed early | Depends where you are in the stretch | Yes | Uneven: the test hero was level 20 after 3 | Same card problem, only smaller; more rules to explain |
| **3e. Start level from Domain points** | Several free picks at once | Strong | A burst of cards before the fight | Yes | Tunable | A pile of cards before anything happens |
| **My pick: reset + opening hand** (3b and 3e combined) | You start with abilities you chose; more as the map grows | Strong, built from fresh cards | Three chosen abilities at the start, tougher enemies, better cards | Yes: points decide the pool, you decide the hand | Easy: head start and depth are both known | Needs one small screen before each battle |

**Fit with "like Halls of Torment / Vampire Survivors":** options 1, 3b and my pick match it. Option 2 is closer to an action RPG campaign, which you said you don't want.

## How the opening hand works (proposal)

- **Before each battle,** on the province screen, you pick your starting abilities from the Domains you have points in.
- **How many:** 1 at the start of a map, 2 once you hold 5 provinces, 3 once you hold 10. Each starts at level 1.
- **Everything else comes from the cards,** as now.
- **Enemies** are set by how deep the province is on the map, not by your level. Deeper provinces assume more Domain points and a bigger hand.
- **Losing a battle** costs you only the time. You keep the map and try again, perhaps with a different hand.

**What makes the route matter:** the route sets your Domain points; the points set your stats and which abilities you may put in your hand and see on cards. Taking a Frost province is no longer just "+2 Frost": it opens Frost abilities for your hand.

**What keeps the same hand from getting stale:** the province's enemies and lord. A hand that is right against one lord is wrong against the next.
> [!note] Inference
> If players still pick the same hand every time, the fix is on the enemy side (lords that punish one style), not a rule that forbids the choice.

## Risks of my pick

- **"I lost my build."** Some players feel a reset as a loss. The opening hand and the visible Domain points are the answer; the province screen should show what you are bringing in.
- **Eight minutes may be short** for a satisfying build from level 1. Watch how many picks a battle gives. The earlier test reached about level 9 in the first province.
- **Balance of the head start.** Three abilities at once in minute 1 must meet a matching horde, or the first minute is empty.

## Decisions for the owner

1. **Reset with an opening hand: yes or no?** If no, my second choice is option 1, the plain reset. I would not carry.
2. **How big may the hand get?** My proposal is 1, then 2, then 3 over a map.
3. **Does losing a battle cost anything?** My proposal is no: you only lose the time.

## Sources

- [Prima Games, Halls of Torment levelling guide](https://primagames.com/gaming/how-to-get-your-characters-to-level-100-in-halls-of-torment): character levels reset each run (search summary, 2026-11-18; partly from Early Access).
- [Wikipedia, Vampire Survivors](https://en.wikipedia.org/wiki/Vampire_Survivors): runs and gold-bought permanent power-ups.
- Game-development-wiki, `raw/web/synty-themes-2026-11-16/concepts-v3-build-depth.md` §1 and `wiki/sources/ARPG Market Survey 2026.md`: Brotato's 20-wave runs with a shop between waves, under 30 minutes.
- `E:/Projects/Gravemarch/docs/design/GAME_LOOP.md`: the agreed loop. The round-12 levels are as reported by the lead; I did not rerun the test.
