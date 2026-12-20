# Deeds and Setups: design gap review before the build (Fable, 2026-12-18)

Design only. Nothing is built or changed. I read the five briefs, `cards_16dec.md`, `BUILD_DESIGN.md` and the three
style B mocks. I did not read code; **[code]** claims below are quoted from the briefs. Severity: **B** = blocker,
**D** = must-decide, **m** = minor.

**Verdict: not ready to build.** Style B is fine. The rules under it have holes: 3 blockers, 9 must-decides.

## 1. What I got wrong in earlier briefs

- **I dropped Bone's 3 starting points without telling you.** 17 Dec gave them; my 18 Dec table says "a setup gives no
  points". The mocks disagree with each other (see 2.1).
- **"Frost cards from the first battle" contradicts "the setup gates no card".** Both are mine. BUILD_DESIGN says
  points make a Domain's skills appear. The line is on the chosen picker mock and has no rule behind it.
- **I wrote "heavy third cast" for the Sorcerer as if it always exists.** In `cards_16dec.md` it appears only on
  Path B, Grave Bolt. Not checked in code.
- **I said the owned outfits were used up.** The survey proved that false.
- **Deed counts drift.** 80 in the plan, 90 in the detail doc; the mock tabs (30 + 11 + 12 + 9) do not add up to 90,
  and the detail doc says Lords 14, Feats 10.
- I proposed bone shards and three Curse ideas you had to reject. Out for good.

## 2. Gaps

| # | Sev | Gap | Proposed answer |
|---|---|---|---|
| 2.1 | **B** | Bone's 3 points: in or out? | **Out.** The plates are now Bone's reason. Remove the line from every screen. |
| 2.2 | **B** | What does "Frost cards from the first battle" do? | The setup's Domain counts as open for the deal from battle 1, with no points and no bonus. If the code cannot do that cheaply, delete the line. |
| 2.3 | **B** | Sorcerer plates need a "heavy third cast" he may not have without Grave Bolt. | Code agent confirms. If he has none: "Every third cast that hits grows a plate". |
| 2.4 | D | The plate sentence says "third swing". With Relentless or Quick Verdict it is every second swing. | "When your heavy swing hits, a bone circles you." No number. |
| 2.5 | D | Sorcerer side is half written. Names exist. Missing: the picker caption ("YOUR STAFF BOLT"), his four final looks, the two weak looks' fixes chosen. | Write all four Sorcerer cards before round 1. Pick the fixes in the looks sandbox. |
| 2.6 | D | Setup look against Lord looks. The picker shows "YOUR LOOK", so the setup dresses you. Then what do Lord looks do? | A Domain setup comes with its look, always. Lord looks are worn on the plain start only. No mixing, no switch. This gives the plain start a real use. |
| 2.7 | D | "Wear it now / Keep my current look" on the Lord reward page. | Stays, but on a Domain setup it reads "Worn when you march as Oathsworn." |
| 2.8 | D | Locked banners: do they show the weapon change and the look? | **Yes, both.** Seeing the armour is the reason to chase it. Only the button is missing. |
| 2.9 | D | The starting skill offered again. | It is a held skill: its upgrades come as today, one owned-skill upgrade per hand. Its Path comes at four upgrades, as for any skill. The skill is never dealt as new. |
| 2.10 | D | The 13 Dec "bolt = staff rune colour" rule is changed for setups. Does the setup colour also override the Path A and B looks? | No. Setup tints the base trail and bolt core only. A Path keeps its own look. Sandbox: base, A, B side by side in each setup colour. |
| 2.11 | m | Look milestones are 1, 8, 20 in code and 1, 5, 12 in the design. The Deeds rows print the number. | Fix code to 1, 5, 12 in round 1. |
| 2.12 | m | Do plates break on a blow the Bulwark ward or Crimson Aegis soaks? | No. Only a blow that hurts you. |
| 2.13 | m | The weapon has three names: Weapon Attack (cards), Greatsword (mocks), sword (brief). | One name per hero on every screen. I suggest Greatsword / Staff Bolt. |
| 2.14 | m | With "Knight-Marshal" picked, the header still says "23 of 90". | The count follows the picker. |

## 3. Player confusion

| # | Sev | Risk | Proposed answer |
|---|---|---|---|
| 3.1 | D | **About 80 of 90 Deeds give only a seal, and a seal does nothing.** Eight Path Deeds open setups; the other 46 are a checklist. This is the chore risk. | Cheapest fix: each banner column, when full, opens a recolour of that setup's look (maps only, no new parts). If that is too much, ship the seals and be honest that Deeds are a record, not a chase. |
| 3.2 | D | All four setups for a hero can open in 3 to 5 marches (one finished Path each). After that Setups are a choice, not a goal. | Accept it. The chase after that is 3.1, Storm and the Long Night. |
| 3.3 | m | You may not notice your setup in battle. Frost and Blood show on every hit. The second stroke and the plates are the test. | Sandbox pass test for all four, not only Bone: a stranger names the setup from a 5-second clip. |
| 3.4 | m | Picker: banners, detail, two captions, look. Five blocks. | It reads well in the mock. Keep. Never add a sixth. |
| 3.5 | m | The battle plate says "DEED DONE · AFTERSHOCK". A new player does not know a Deed yet. | Fine. The reward page explains it one battle later. |
| 3.6 | m | "NEXT SETUP: Headsman" on the result screen is a teaser. | It names a goal, not a rank. Keep, unless you read it as a teaser. |

## 4. Balance risks (all on paper; the bot decides)

| # | Sev | Risk | Proposed answer |
|---|---|---|---|
| 4.1 | D | **Plain start is dominated.** A Domain setup now gives a skill, a weapon effect and new armour. Plain gives a sixth slot. "+10%" is still open. | 2.6 (Lord looks live here) plus "+10% harder" (P). |
| 4.2 | D | **Bone plates may be dead in a horde.** A plate grows about every third swing. In a crowd you are hit more often than that, so you hold zero or one. They then only matter against Lords. | Bot logs plates held. If under 1.5 on average: a plate breaks at most once a second (P). That rule is never shown on screen. |
| 4.3 | D | **Second stroke: uneven by hero.** For the Knight any crit in the swing calls it, so in a crowd it fires almost every swing and crit cards barely matter. For the Sorcerer each bolt rolls alone, so it is rare. | Tune apart. Knight share lower (35%, P). Sorcerer burst wider. |
| 4.4 | m | Bone Knight with five Tempered Plate cards reaches the 40% floor. Cards past the floor do nothing. | Bot watches. If reached, lower the plate share to 5%. The floor never appears on screen. |
| 4.5 | m | Blood: 5% is two and a half points on day one. Red Pact rune on top. | As planned: bot counts flasks. Lower to 4% if it drinks under half of plain. |
| 4.6 | m | Frost with Frost at 3 points: 2 stacks a hit freezes a crowd. | As planned: lower the dose. |
| 4.7 | m | Early battles become trivial with a skill in hand from the first second. | Bot logs time to clear battles 1 and 2 against plain. |

## 5. Conflicts with your standing rules

| # | Sev | Rule | Conflict | Answer |
|---|---|---|---|---|
| 5.1 | D | Scope freeze (6 Dec) | All of this is new scope. "No Knight starting looks" was a freeze decision; setup looks reverse it. | You already asked for it. I need one clear yes to unfreeze, with the list in section 6. |
| 5.2 | D | Sorcerer not purple; no purple on the Knight | Hex setup: violet cloth on the Knight, violet accents on the Sorcerer, violet-black bolt. | Hex goes soot-black and antique gold on both heroes, trail and bolt too. Violet stays on the banner and the icon only. |
| 5.3 | m | No hidden combat rules on screen | Four exist: the life steal limit, the 40% floor, "a second stroke never calls another", Lords shrugging off Chill. | None in STATS, cards or Deeds. Written into the Codex brief as a check. |
| 5.4 | m | No key hints | The battle mock shows X, SPACE and F on the HUD. | Old capture, not the design. Check the live HUD in the build. |
| 5.5 | m | THIS MARCH never lists skills | Nothing added there. The Hall row adds only the setup name. | Holds. |
| 5.6 | m | Owned art only; keep Synty shaders; no bone throwing; magenta curse mark | Looks are owned Sidekick parts with recoloured maps. Bones only circle. Hex avoids magenta. | Holds. Check the bat-wing helm and bone wings against the sword swing. |
| 5.7 | m | Words | The mocks have no "pays", "Fork" or "line", and no rank numbers. | Holds. |

## 6. Scope and cost (Codex rounds of 20 to 60 minutes)

| Work | Rounds |
|---|---|
| Deeds: list, triggers, save; page; plate, reward page, result block | 3 |
| Setups: start states, picker, lock sentences | 1 |
| Weapon effects: Chill, heal, plates with pips, second stroke; STATS rows | 2 |
| Trail, bolt and hit effects; circling bones; sandbox | 1 to 2 |
| Looks: 8 sets, recoloured maps, the setup-to-look switch; sandbox review | 2 |
| Style B dressing across five screens; text-fit pass | 1 |
| Bot runs, fixes, one player build | 2 |
| **Total** | **12 to 13** (my 18 Dec "7 to 9 plus looks" was low) |

Not in that total: the two rule setups (+1), Storm steps, the Long Night.

**Cut first, in order:** rule setups · battle plate · reward-screen Deeds page · Feats tab · hit effects (trail tint
stays) · the 3.1 recolours.

**Never cut:** the sentence on the card, the looks, the bot test.

**Smallest version worth shipping, about 8 rounds:** Path, Lord and Domain Deeds with seals; the DEEDS page and the
result block; five setups per hero with the picker, the four weapon effects and the eight looks; trail tint only.

## 7. Questions for you

1. **Unfreeze the scope for this, about 12 rounds, with the cut order above?** I recommend yes, and the 8-round
   version first.
2. **A Domain setup always wears its own look; Lord looks belong to the plain start?** I recommend yes. It also
   answers "why would I pick plain". Add "+10% harder" as well.
3. **Hex in soot-black and gold, no violet on either hero?** I recommend yes. It keeps your "not purple" rule whole.
4. **Bone's 3 starting points go, and "Frost cards from the first battle" stays only if it is a real rule?** I
   recommend yes to both.
5. **Path Deeds beyond the first give only a seal. Add a look recolour for filling a banner column, or leave Deeds
   as a plain record?** I recommend the recolour, built last, cut first.
