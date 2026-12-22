# Storm: simple options (research note, 21 Dec 2026)

Owner's ask: "I don't want to overcomplicate the game anymore. What can we do with Storm?"
Answer below: what small, successful horde games do with their hard mode, then 4 simple options.
No new systems, screens or currencies in any option. Web searched 2026-12-21.

## 1. What the reference games do

| Game | Hard mode | What changes (numbers) | Reward | Source |
|---|---|---|---|---|
| Brotato | Danger 0-5, picked before a run; each unlocked by winning the one below | D1 new enemies; D2 elites/hordes in wave 11 or 12; D3 enemies +12% HP and damage; D4 +26%, elites waves 11-18; D5 +40%, two bosses at wave 20 (each -25% HP) | Each Danger win unlocks a character (One Armed, Bull, Soldier, Masochist, Knight, Demon). Elites drop a legendary crate | [Brotato wiki: Dangers](https://brotato.wiki.spellsandguns.com/Dangers) |
| 20 Minutes Till Dawn | Darkness 0-15, each unlocked by clearing the one below; effects stack | One rule per level, e.g. D1 small foes spawn 25% more, D2 +25% HP, D5 elites deal double damage, D9 one fewer upgrade choice, D11 -15% XP | None listed. Only an icon and number under the hero and weapon | [20MTD wiki: Darkness](https://20minutestilldawn.wiki.gg/wiki/Darkness) |
| Vampire Survivors | Hyper / Hurry / Inverse: toggles on the stage-select screen, can be combined | Hyper: player and enemy speed +65-75%, projectiles +15-25%. Hurry: clock x2. Inverse: map flipped and darker hue, enemies +200% HP (+5% per minute) | Hyper +50% gold; Hurry +25% XP; Inverse +200% gold, +20% luck | [VS wiki: Stages](https://vampire.survivors.wiki/w/Stages) |
| HoloCure | 4 "Hard" stages = the same maps at Night / Evening | Different bosses; recommended upgrade level goes up one step per stage | Coin multiplier x1.4 / x1.6 / x1.8 / x1.9 and a clear bonus | [HoloCure wiki: Stage](https://holocure.wiki.gg/wiki/Stage) |
| Halls of Torment | Agony: an on/off toggle on stage select once unlocked | Difficulty climbs during the run, fastest steps at 4/8/12/16/20 min (player recap, not confirmed by the devs) | Not confirmed | [Steam thread](https://steamcommunity.com/app/2218750/discussions/0/3878218563594773499) |
| Deep Rock Galactic: Survivor | Hazard levels, unlocked through player level | Faster enemy moves and attacks, more enemy HP and damage (exact numbers not found) | Hazard gates new maps | [GINX unlock guide](https://www.ginx.tv/en/deep-rock-galactic/survivor-unlock-new-maps) |

Not found with sources: exact numbers for Death Must Die, Soulstone Survivors, Army of Ruin. They are left out rather than guessed.

**What this shows**
- Every one of these hard modes is a **fresh run from level 1 on the same maps**. "Level 1 again" is normal for the genre; nobody carries a build into the hard mode.
- The hard mode is **numbers plus one or two rule changes**, picked on the run-start screen. No new screens.
- The look change, where there is one, is **cheap**: HoloCure re-lights the same map as Night or Evening; VS Inverse flips the map and darkens it.
- Rewards are small: **an unlock** (Brotato: one character per Danger level) or **more of the normal currency** (VS gold, HoloCure coins). 20MTD gives only a badge.
- Player complaints found were about **frustration** (e.g. a Brotato player who failed Danger 5 in more than 30 runs), not about "same game but harder". I found no review evidence that players reject a numbers-only hard mode. (A search for that complaint came back empty. That is not proof it never happens.)

Gravemarch's Storm already has more than most of these games: +25% HP, +30% damage, +15% speed, -15% attack time, +20% crowd, earlier foes, a captain, rain and lightning, plus marks, Domain points and Deeds. **Inference:** the issue is not missing features. It is that Storm feels like a slower, longer Night (Lord Vael takes about 150 s vs 74 s), with no time for Paths.

## 2. Options (simplest first)

### A. Keep Storm, tune it (numbers only)
- **What changes:** fix the two bot problems and the "no time for Path cards" complaint, using numbers alone.
  1. Lord HP in Storm: bring Vael back toward ~100 s, either with a lower Storm HP multiplier for Lords only or a slightly lower `StormHealth`.
  2. Scorchmoor deaths: lower the lightning hit from 18% of max HP (`StormStrikes.cs` line 407, `hero.HpMax * .18f`) to something like 10-12%, or space strikes further apart.
  3. Storm XP gain, e.g. +20-25%, so Path cards arrive on time. VS Hurry gives +25% XP for the same reason.
- **Files:** `MarchWaves.cs` (Storm constants, lines 74-81); `StormStrikes.cs` (.18f and the strike timer); the XP gain where `ExperienceTarget` is used.
- **Work:** 1 round, plus a bot run on Night and Storm.
- **Downside:** the battles look and play the same, so "the map looks the same" is not fixed. The numbers above are starting guesses (**Inference**). The bot run sets the final values.

### B. A + a stronger Storm look (lighting only, owned assets)
- **What changes:** A, plus Storm gets a clearly different light instead of the current darker tint: a colder sun, fog and ambient grade, like HoloCure's Night versions of the same map. No new art. The rain stays as reduced on 11 Dec.
- **Files:** `StormWeather.cs` (the `Darken(...)` fog and ambient values, lines 57-72; the sun colour Lerp at line 71); `BattleSky.cs` sky tint.
- **Work:** 1-2 rounds, including a player-build check against the "Not too dark" rule (measure luminance; the hero must stay the brightest thing).
- **Downside:** it is still the same fields. It needs a visual check by the owner. If it goes too dark it breaks a standing rule.

### C. Fold Storm into Setups (no Difficulty plate)
- **What changes:** remove the Night/Storm plate from Loadout. "The Storm" becomes a 13th Setup next to The Penitent and The Lone Hand, using the same numbers and weather, unlocked by the first Regent win. One way to pick a challenge instead of two.
- **Files:** `GMLoadoutScreen.Band.cs` (`BuildDifficulty`, `ChooseTier`); the Setups catalogue; `Campaign.cs` (Tier/StormOpen stay internal); the Storm marks and the 9-point Domain bonus need a rule for which Setup counts.
- **Work:** 2-3 rounds (UI, save carry-over of `tier`/`stormOpen`, Deeds wording).
- **Downside:** it touches the Loadout screen that just shipped (C1-C6) and the Storm Deeds and marks. It is a bigger change than it sounds. It also raises the question of whether Storm can be combined with other Setups, which is a new rule.

### D. Drop Storm for Early Access
- **What changes:** hide the Storm button for EA. Deeds and the 12 Setups are the replay goals. Bring Storm back after EA with the character unlocks the owner already planned (10 Dec), which is exactly Brotato's model: each harder level unlocks a character.
- **Files:** `GMLoadoutScreen.Band.cs` (hide Storm, remove the "Defeat the Pale Regent to open the Storm" text); `Campaign.cs` untouched (keep the saved fields). The Storm Deeds, the Storm marks on DOMAINS, and the captain Domain points must be hidden or moved. The 9-point Domain bonus becomes unreachable unless it is re-tuned for Night.
- **Work:** 1-2 rounds.
- **Downside:** EA launches with no difficulty step after the first win, while most reference games ship one. It also removes content that already works (rain, lightning, the captain) and the reason to earn the 9-point Domain bonus.

## 3. Recommendation
**A now (1 round), B only if the owner still says "it looks the same" after playing A.**
Every reference game is "same maps, fresh run, bigger numbers", so Storm's design is already genre-normal. It needs faster Lords, fairer lightning and quicker Paths, not new systems.
Keep D as the fallback if Storm still feels flat after A. Skip C: it reworks a screen that just shipped.
