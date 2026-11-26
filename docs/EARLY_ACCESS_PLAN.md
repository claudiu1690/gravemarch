> **Superseded 2026-11-18.** The game loop changed (Halls of Torment / Vampire Survivors feel, Lords of the Harrowmark, Domain points from provinces, gear kept between maps, tiers and new maps). The current design is `docs/design/GAME_LOOP.md`, and the live roadmap is `docs/plan/plan.json`, rendered to the owner's page https://claude.ai/artifact/MWY5LzoGSE8MbeSXAU8S1t. Kept for history.

# Gravemarch: plan to Early Access

_Written 2026-11-18, after the owner's playtest of the Cold Harrow combat test. Sources: concepts v3 (`Game-development-wiki/raw/web/synty-themes-2026-11-16/concepts-v3-build-depth.md`), the Gravemarch hub, the Early Access shopping list and the wiki's production pages. Steps are in build order. No dates or durations are given; nothing here has been estimated. Lines marked **Inference** are the lead's reasoning, not sourced facts._

## Where we are (done)

- **Combat test, Cold Harrow:** the owner played it by hand on 2026-11-18. Approved:
  - run C and the roll dodge;
  - the sword combo and sword skills;
  - the off-hand casts;
  - the Sigil spell effects;
  - the enemy wind-up glow, now on elites, captains and bosses only.
- **The owner's verdict:** the first map is too hard and confusing.
- **Already in the build:**
  - map B (the war-hide) with 8 provinces;
  - 4 marches and 4 holds;
  - 5 battlefields (Blackfen, Cinderwick, Rimewatch, Vesper Abbey, Cold Harrow);
  - title, hero creation, HUD, cards, pause and result screens;
  - an autotest with seeds and profiling.
- **Content so far:**
  - 5 Domains have skills: Iron, Frost, Hex, Blood and Bone. Bone is not yet approved.
  - 10 skills, 12 runes, 2 evolutions and 2 keystones.
  - Pale Court undead only.
- **Bought:**
  - all Synty Early Access packs;
  - Kevin Iglesias Human Mega Animations Pack;
  - All In 1 Vfx Toolkit;
  - Sword Slashes PRO.

## The order

### 1. First run: make battle one teach instead of overwhelm
_The owner's playtest; v3 §2.3 heroes._
1. Start as the **Knight-Marshal** with Marshal's Cleave already on the bar. This is the v3 hero who is open from the start.
2. **Small card pool on the first province:** only the hero's Domain (Iron) and the province's Domain (Bone for Cold Harrow). Other Domains enter the pool as you take provinces of those Domains.
3. **Introduce systems in order:**
   - battle 1: new skills and skill levels only;
   - then runes, at the second battle or at a Forge;
   - keystones at a Shrine;
   - evolutions when you qualify.
   - A one-line explainer appears the first time each type shows up.
4. **Card readability** (open since the rune test): skill icons on the cards and a one-line colour legend.
5. **Difficulty curve across battles:**
   - the first province at about half today's crowd, with the first elite later;
   - later provinces climb back to today's numbers.
6. The owner plays it again. **Gate: "battle one is clear and beatable."**

### 2. One full run: the march (the vertical slice)
_v2/v3 run structure; [[Vertical Slice]]._
1. A run is a march across the war map: 6–7 battles of 3–4 minutes plus a stronghold, about 30 minutes.
   - The build carries across battles: level, skills and runes.
   - The map today has 8 provinces; v3 plans 12 per run map. Decide whether 8 is enough for the slice (**Inference:** yes).
2. **Province rewards (v3):**
   - +1 Domain rank while held.
   - Each Site gives its reward: Forge (rune), Muster (skill level), Shrine (keystone), Armoury (gear), Keep (elite fight), Crypt (re-scoped, because the Host was cut).
3. **Counterattacks:** enemy Hold battles on provinces you hold. Losing one loses its rank. v3 flags this as a risk to test, with a fallback that a lost province only pauses its rank.
4. **The stronghold assault:** The Pale Keep with the Colossus, as the run's end.
5. **Bring the marches up to Cold Harrow's standard.** The round 5–8 changes are untested there, and each needs its own look check.
6. **End-of-run screen and save/continue** mid-march. A save exists for the map; extend it to the run.
7. **The first audio pass** (see step 8): a slice without sound can't be judged or shown.
8. **Gate:** a full 30-minute run is fun twice in a row, and the v3 rune-test pass criteria hold:
   - two runs end as differently named builds;
   - 4+ builds reach "broken in my favour";
   - no rune is taken in more than about 70% of runs;
   - players ask for one more run.

### 3. Steam store page and the first trailer (from the slice)
_Steam ARPG Pricing and Assets 2026; marketing-brain._
1. Steam Direct fee $100 per product (recouped at $1,000 revenue, 21-day wait), checked 2026-11-09.
2. Store page with capsules, screenshots and a trailer from the slice. Marketing work goes through marketing-brain; nothing is published without the owner's yes.
3. **Price decision (open):** v2 said $9.99, v3 $9.99–14.99. The wiki's evidence page suggests $14.99–19.99 in Early Access for an unproven small team (**Inference** on that page).
4. Wishlists start counting from here. Benchmark tiers at launch: 5,000 / 8,000 / 50,000 / 90,000 (Zukowski, June 2026).

### 4. The skill system at full width
_v3 §2.2 and §2.5; v3 §2.6 risks._
1. Confirm the skill code is fully data-driven, with hooks on cast, hit, kill and expiry, so Form runes apply to every skill of that Form.
2. **Add the 6th Domain, Ash (Burn).** Settle Bone's identity without the Host (open question).
3. **Early Access targets:**
   - 36 skills (fallback 24: 4 per Domain);
   - 40 runes (6 per Form plus 10 universal);
   - 18 Dominions;
   - 6 reactions;
   - 36 evolutions, 12 fusions;
   - 12 keystones;
   - 40 unique items × 4 rarities.
4. **Effects:** about 72 at Early Access. This is what sets the schedule (v3). Build them in the approved Sigil look, Domain by Domain, with a clip review per Domain.
5. Readability at high Domain ranks in a 100+ crowd (v3 risk) gets an explicit check.

### 5. Enemies and the second faction
_v3 §2.5; roster check 2026-11-16; shopping list phase 3._
1. **Targets:** 14 enemy types, 6 elites, 4 bosses and 2 pinnacle bosses, about 7 / 3 / 2 / 1 per faction.
2. **Pale Court (undead):** fill out its roster. The roster check found undead covered 2–3 times over by the bought packs.
3. **Cinder Host (demons):** the second faction and second biome. Its battlefields, stronghold and boss.
4. **Buy when this step starts (phase 3, on the shopping list):**
   - Kevin Giant Animations (test the free sample first);
   - Kevin Zombie Monster Animations;
   - POLYGON Fantasy Rivals (pinnacle bosses and elites);
   - optionally UMotion Pro.
   - Check sale prices at the time.
5. **Crowd scale:** run the 300-enemy test. GPU Instancer Pro supports Unity 6 / URP, checked 2026-11-16. Buy only if the test fails without it.

### 6. Meta: the persistent realm
_v3 §2.3._
1. **A realm map of 12 regions.** Each run marches into a bordering region. Taking its stronghold annexes it for good. **Never lose land while away** (ethics rule).
2. Each annexed region adds 2–3 skills or runes to the pool and a building slot.
3. **Buildings:** 12 slots, each 1 of 3, swapped for free. Examples: Ossuary, Forge, Watchtower.
4. **Heroes:**
   - 4 at Early Access: Knight-Marshal, plus three unlocked by regions or challenges.
   - The Gravecaller was a Bone/Host hero; re-scope it now the Host is cut.
5. **Talent tree:** 30 nodes, 20 shared and 10 per hero, with free respec.
6. **Armoury:** carry one item home; equip 3 per run.
7. **Currencies:** Tribute (talents, buildings, Armoury slots) and Regalia (heroes, keystones), both finite.
8. **Codex:** 150 challenges, each unlocking something concrete; silhouettes for undiscovered evolutions and fusions.

### 7. Endgame and the chase
_v3 §2.4._
1. **Ruin:** 10 Oaths, 30 points, climbed one step at a time. First-clear Regalia per region per step.
2. **Pinnacle bosses:** the Pale King and the Cinder Tyrant, each with Ruin 15 and Ruin 30 versions.
3. **The Long March:** endless, with per-hero depth leaderboards.
4. **Daily march:** one seed, one leaderboard attempt, normal Tribute. No exclusive rewards, no streaks (ethics rule).
5. **Steam achievements** mapped from the Codex.

### 8. Audio (runs alongside, starting in step 2)
_Shopping list, audio section; [[Game Audio and SFX]]._
1. There is no audio today.
2. **The listed buy, about $59 in all:**
   - Sonniss GDC bundle (free);
   - Kenney UI Audio (CC0);
   - Khron Monster & Magic Bundle (Asset Store, about $29);
   - ad-sounds Melee Combat (about $10);
   - ElvGames Dark Fantasy Music (about $20, credit required).
3. **Flag:** the last two are on itch, where the owner can't buy as a company, so find Asset Store equivalents first.

### 9. UI, options and platform polish
1. **Full menus:** INTERFACE Dark Fantasy Menus is on the phase 3 list; check whether it's already owned.
2. **Settings:**
   - graphics, audio and key bindings;
   - **when vsync is off, cap frames at the display refresh** (round 8 found the uncapped stutter).
3. **Tooltips and the build summary screen** (the roguelite UI patterns on the wiki).
4. **Controller and Steam Deck:** not scoped yet. **Inference:** worth deciding before the store page, since it sets the Deck badge.
5. **Language:** English only unless the owner says otherwise.

### 10. Demo and Steam Next Fest
**Inference** (not from a sourced page; check current Steam rules at the time):
- a short demo built from the first region;
- a Next Fest slot before the Early Access date;
- the Steam Playtest feature for closed tests.

### 11. Playtests, balance and performance
_[[Playtesting]]; v3 §2.6._
1. **Closed playtests:** 5+ outside players with a session script.
2. **Telemetry:** pick and win rates per skill, rune and keystone (the genre's core balance data).
3. **Balance passes:**
   - kill one dominant build (v3 risk);
   - give strike-only builds a fair chance (round 8 found them fragile);
   - tune "overpowered too fast" (owner, rune test).
4. **Performance:** the hold at 110+ enemies with vsync shows no hitches today. Re-check at 300 and with demons.
5. Crash reporting and save safety.

### 12. Early Access launch
1. Store page in its Early Access form: what's in, what's planned, how the price will change.
2. **Valve rules (checked 2026-11-09):** the launch discount can start at release; any price rise starts a 30-day discount cooldown.
3. Launch trailer and posts through marketing-brain, with the owner's yes on every post.
4. Plan the first content update. v3 suggests following the most-played hero.

## Decisions the owner still owes

| When | Decision |
|---|---|
| Step 1 | Approve the first-run plan (starting hero, narrow pool, easier first province) |
| Step 1 | Bone's identity without the Host: Brittle + Grave Spikes + Marrow Shards (Core's inference, built but not approved) |
| Step 2 | Is the 8-province map enough for one run, or 12 as in v3? |
| Step 2 | Counterattacks: lose the rank, or only pause it? |
| Step 3 | Price and the store hook line |
| Step 3 | Controller / Steam Deck support at Early Access? |
| Step 4 | 36 skills or the 24-skill fallback |
| Step 6 | The 4 Early Access heroes now the Host is cut (Gravecaller re-scope) |
| 1.0 | How the Iron Tribunal fits the 6 Domains (already chosen as the 1.0 faction) |

## Rules that hold throughout
- Never post, publish, buy or spend without the owner's clear yes.
- Synty poly art, serious and never kid-like, rich colour, nothing exactly like Synty's demos.
- Fable for creative, map and environment work; Opus for the build.
- No paid power, no timers or energy, no loss while away, drop rates shown (v3 ethics).
