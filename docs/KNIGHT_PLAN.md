# Gravemarch: Knight step plan (priority 2)

_Written 2026-12-07 from docs/BUILD_DESIGN.md (approved 7 Dec), sections 2.1 (fork rules) and 2.2 (the Knight's 15 forks).
Revised the same day: four lanes at once and one review, about 2 to 4 hours (owner's choice)._

**Done when:** all 15 Knight skills have forks you can see and feel in the player build: the fork hand (icon and two
curved, textured lines), both sides of every skill, their side cards, the main attack's last card, and an obvious
effect change on every side.

Who does what: Fable writes the skill design (below); Codex writes the code in four lanes; the lead checks every result
in the player (screenshots, clips, hand close-ups) before it reaches the owner.

## Step A: the skill design (Fable, docs only)

`docs/briefs/knight_forks_design.md`: the fork rules every lane codes against (what a side is, how a side card hooks
in, card data shape, deal rules), and for each of the 15 skills both sides ready to build: behaviour, numbers, card
text, the owned effects and sound for each side (checked to exist in the project), the first-cast flash, and how to
test it.

## Step B: four lanes at once (Codex)

| Lane | Builds | Owns |
|---|---|---|
| 1. Fork system | Forks replace Mastery, Capstone and Evolutions; fork after four shared upgrades; the fork hand (pair, normal card apart, skill icon, two curved textured lines that draw out, hover light, the closed line burning away); plain card text; SKILLS tab; save v7 fresh start | The shared card and build files (only lane 1 edits them) |
| 2. Side B batch 1: things that fly out | Weapon Attack, Red Harvest, Rime Sweep, Shatterblow, Rime Stomp | Its skills' behaviour and effects |
| 3. Side B batch 2: Hex and Blood | Marking Thrust, Headsman's Leap, Dooming Blow, Rending Flurry, Grave Circle | Its skills' behaviour and effects |
| 4. Side B batch 3: the rest | War Cry, Bonebreaker, Grave Quake, Bulwark, Crimson Aegis | Its skills' behaviour and effects |

Each lane works in its own project copy. Per change: compile and a quick editor test only. Lanes 2 to 4 also wire the
side cards for their skills through the hooks lane 1 defines.

The effects sheet and the fork-line options are rendered at the start; you pick while the lanes build, and the lanes
swap in your picks at the end.

## Step C: one proof pass, your review, the final build

- Lanes merged; one player build; one bot march (cards per march about 33, forks opened, sides finished); clips of base,
  side A and side B for all 15 skills at the battle camera; full-res hand close-ups; every effect used once (asset GUID).
- **You play all 15 forks in the sandbox exe** (it opens straight on the forks).
- Fixes from your notes, merge to main, player build to Build\ (Build_previous\ mirrored first). Proof shots deleted
  after your review.

## Your checkpoints

1. Pick from the effects sheet and the fork lines (during step B).
2. Play the forks in the sandbox exe (step C).
3. Play the final build.

## Size (from measured rounds: one Codex round takes 20 to 60 minutes)

Step A: Fable, under an hour. Step B: about 2 to 3 rounds with the lanes in parallel. Step C: 1 or 2 rounds. About 4 to
5 rounds, roughly 2 to 4 hours, plus your reviews. Risks: four lanes can collide (lane 1 alone owns shared files); a
rejected effect sends only its batch back for one more round.
