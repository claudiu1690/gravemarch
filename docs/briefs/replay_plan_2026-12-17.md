# Replay plan (Fable, 2026-12-17)

Design only. Nothing is built. The scope is frozen; this is a proposal for you to decide on.
**Inference** = my reasoning, not a measured fact. Rounds are Codex rounds of 20 to 60 minutes.

## 1. The answer: do not make the map bigger

- **The march is already the right length.** It is 14 battles now (`MarchRun.Steps = 14`), designed for 22 to 30
  minutes for a median player (10 Dec estimate, not yet measured). The genre's run is 20 to 30: Vampire Survivors
  15 to 30, Brotato under 30, Halls of Torment 30, 20 Minutes Till Dawn 10 to 20.
- **Longer runs go wrong.** Ravenswatch went 24 → 40 → 60+ minutes. Players then said 60 is too long.
- **A finished build at the end is normal.** In Vampire Survivors a maxed hero gets only gold or a heal from
  level-ups. Nobody calls that game short.
- **Hours come from what is around the run.** Main story / with extras / everything, in hours: Vampire Survivors
  16.5 / 30.5 / 58.5, Brotato 6 / 23.5 / 69, Halls of Torment 12 / 32 / 86. One Brotato "story" is six hours. The
  rest is characters, difficulty steps, Endless and unlock lists.
- **A bigger map adds minutes, not reasons to start again.** It also needs a rebake of the land (10 Dec fit check).

**What is really missing.** You win once and the game shows you nothing left to do. But the two heroes have 54 Path
sides to finish (Knight 30, Sorcerer 24, counted from `cards_16dec.md`) and a march finishes one or two. That is
about 25 marches of builds you have not seen (inference: 54 sides at about 2 a march). The game does not count them, name them or give
anything for them. Fix that first.

## 2. Replay layers, best hours for the work first

| # | Layer | You do | You get | Reuses | Rounds | Proof |
|---|---|---|---|---|---|---|
| 1 | **Deeds** | Named feats inside ordinary marches | Seals, setups, looks | Owned INTERFACE book art, existing skill icons | 3 to 4 | Halls of Torment (about 500 quests), Vampire Survivors unlocks |
| 2 | **Setups** | Start a march a different way | A different first ten minutes and a different build | Existing skills and looks | 2 | Brotato characters, 20 Minutes Till Dawn character + weapon |
| 3 | **Storm steps** | Win the Storm, then a harder Storm | A setup or look per step, per hero | Storm rules already built | 3 | Brotato Danger 0 to 5, Hades Heat |
| 4 | **The Long Night** | After the Regent falls, hold the Keep until you die | Play the finished build; best wave kept; Deeds | The Keep, existing waves and enemies | 2 to 3 | Brotato Endless, Vampire Survivors Endless |
| 5 | **Second Regent** | A different last boss in the Storm | A new ending fight | Owned Pale Champion / Cinder Tyrant bodies, existing animation only | 3 to 4 + your eye | Slay the Spire (1 of 3 bosses per act) |

### 2.1 Deeds

- **What it is.** A DEEDS page in the book. Each Deed is one sentence about something you do: "Finish Earthshaker."
  "Defeat Hrimgar." "Win a march without drinking." About 80 at Early Access: 54 Path sides, 8 Lords, 12 Domain
  bonuses, a handful of feats.
- **How you earn one.** Do it in any march. It counts the moment it happens.
- **What it is for.** Nothing is spent. Each Deed shows what it opens on its own row: a seal on the page, a setup,
  or a look. Finishing a Domain's rows opens that Domain's setup.
- **Failure.** None. Dying keeps your Deeds. Only NEW GAME clears them, as with runes.
- **Our twist.** The Path cards we already built become the collection. No permanent stat upgrades (your 9 Dec
  decision): Deeds open choices, not power.

### 2.2 Setups

- **What it is.** On the hero screen you pick how the march starts. Four per hero at Early Access, one per Domain:
  you begin with one named skill of that Domain already in hand. Later setups carry a rule, Brotato style, for
  example "No flask. Kills heal you a little."
- **How you earn one.** The first is open. The rest come from Deeds and Storm steps.
- **What it costs.** Nothing. Pick one per march.
- **Failure.** Losing a march loses nothing.
- **Risk to test first.** A Domain pick at hero select was tried before and Bone was a dominated pick. The bot
  must show no setup wins far more or far less before you see any.

### 2.3 Storm steps

- **What it is.** Storm becomes three steps at Early Access. The pieces exist and are switched on together today.
  Step 1: earlier enemy types and Captain battles. Step 2: faster, denser foes and captains in last waves.
  Step 3: lightning and bigger Lord courts.
- **How you earn one.** Win the step before it with that hero. Step 1 opens with the Regent win, as now.
- **What you get.** First win of each step, per hero: a rule setup or a look, shown on the step before you start.
  Storm marks stay.
- **Failure.** The march ends. The step stays open.
- Six goals (2 heroes × 3 steps), each with something you use. Today Storm gives a mark only.

### 2.4 The Long Night

This is the direct answer to "the build is done and the game is over".

- **What it is.** When the Regent falls, the reward screen offers HOLD THE KEEP. Waves keep coming at the Keep,
  each stronger than the last, until you fall.
- **How you get in.** Win the Keep. It is optional every time.
- **What you get.** Time with the finished build. Your best wave is kept per hero and setup. Waves 10, 20 and 30
  are Deeds. When no cards are left, a level-up heals you (Vampire Survivors does the same).
- **Failure.** You fall. The march still counts as won. Nothing is lost.
- **Risk.** Frame rate at high counts. Cap foes alive and raise strength instead.

## 3. The chase

| Hour | What the player is doing |
|---|---|
| **1** | Two or three marches, most lost. First Lords, first runes, first finished Path. The DEEDS page already shows a dozen seals and the first setup one Deed away. |
| **10** | Regent beaten with both heroes. Storm step 1 or 2. Three or four setups each. About a third of the Path Deeds. A Long Night best to beat. All 8 runes owned. |
| **30** | Storm step 3 on both heroes. Every setup. Most Path Deeds. Long Night wave 30. This is the completionist, as in the genre's "everything" numbers. |

Inference: with all four layers most players get 8 to 15 hours, beside Brotato's 6 and Halls of Torment's 12
for the main game. I do not claim 30 hours for everyone.

## 4. Early Access or after

| Early Access | After |
|---|---|
| Deeds (about 80) | Second Regent |
| Setups (4 per hero, then rule setups from Storm) | Storm steps 4 and 5, vows you choose |
| Storm steps 1 to 3 | Heroes 3 and 4 (already decided) |
| The Long Night | New fields |

Early Access total: 10 to 12 rounds, plus 2 for merge, bot checks and one player build.

## 5. Risks and the cut order

Cut from the bottom:

1. **The Long Night** goes first if frame rate fails. It adds the fewest hours.
2. **Storm steps** fall back to today's one Storm, with a setup as its first-win reward.
3. **Setups** fall back to the four Domain setups only, no rule setups.
4. **Deeds stay.** Smallest form: Path, Lord and Domain Deeds with seals only, 2 rounds.

Other risks:

- Setups can be dominated (see 2.2). Bot test before any review.
- Deeds must never close a card until a Deed is done. Everything in the pool today stays in the pool.
- The march time is an estimate. Measure the median winning march before judging "short" again.

## 6. What I need from you

1. No bigger map: agreed?
2. Which layers go into Early Access: all four, or Deeds + Setups only?
3. Setups: Domain setups only, or rule setups too?
