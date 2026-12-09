# UI research: battle spoils, rune taken, passive cards

_Research for owner review notes 2, 7 and 8 (2026-12-09). Read-only on the game; this file is the only change._

Owner notes, verbatim:
- **2.** "at the end of a map.. that popup with what you got appears too fast. i didn't know that the map was finished, that should come on the march map after you exit the battlefield. also same as the above point.. we need to slightly redesign it. i like the domain flag.. but everything else i don't. maybe we can add some stats. total kills / total damage done / damage received. stuff like this."
- **7.** "the rune taken component is confusing.. we need to redesign it. it's too big, too confusing.. buttons don't look like buttons.. the buttons are also.. odd.. overall the design is bad"
- **8.** "cards that are passive.. it's just text without a border. you can barely read it"

("map" here means one battle.)

**Source caveat.** Many primary wikis and gameuidatabase.com blocked automated fetching on 2026-12-09 (403/402/401). Every game claim below has a URL. Where a detail could not be confirmed, the text says **not confirmed** instead of filling the gap from memory. Lines marked **Inference** are my own reasoning, not facts about shipped games.

---

## A. What the game does now (from the code)

### A1. End-of-battle spoils popup ("Battle spoils")

**When it appears.** There is no victory beat on a normal field:

| Battle type | What happens on the last kill | Code |
|---|---|---|
| Plain field (waves) | The last wave clears, then `Win()` → `End(true)` runs **in the same frame**. In a march, `Win()` skips the "THE FIELD IS YOURS" banner and the 2.5 s delay, because both only run when `!MarchRun.Active`. `horde.KillAll` sweeps the field. | `Core/Scripts/March/MarchWaves.cs` ~l.487–493; `Core/Scripts/Battle.cs` `Win()` ~l.824 |
| Elite / captain field | The banner "<NAME> IS FALLEN" / "His rune is yours." shows, the rune stone flies to the hero (0.32 s rise + 0.55 s flight, `RuneEffects.FlySpoils`) or a 1.6 s wait runs, then `Win()` fires at once. | `March/MarchNamedBattle.cs` l.70–97; `Runes/RuneEffects.cs` l.98 |
| Lord field | The rune flies, then `LordFalls()` shows the banner "THE LORD IS FALLEN / Take his Sigil." The sigil orb flies to the hero at 9 m/s, and on contact `OrbTick` calls `Win()` immediately (outside a march it waits 2.2 s). | `Battle.cs` l.650, 724–765 |

`End(true)` raises `Battle.Finished` → `GM.OnBattleFinished` → `FinishMarchBattle` (`March/MarchRun.cs` l.342). That builds the `MarchReward` and calls `GMRewardScreen.Show` **straight away, over the battle scene**. Only after the player closes it does `ReturnToHide` fade out and load the march road scene (l.412–433). So the popup comes the instant the last foe dies, while the field is still on screen, and before the player reaches the march map. This matches note 2.

**What it shows.** `UI/Scripts/GMRewardScreen*.cs`, one large dressed window titled "Battle spoils", in up to three pages:

**Page 1, Domain** (`GMRewardScreen.Domain.cs`)
- Title plate: "FIELD TAKEN · <territory>", "ELITE BATTLE WON · <territory>" or "<LORD> IS FALLEN", with a flag or elite glyph.
- **The domain flag** (`GMDomainBanner.Create`, left, 242×560): a hanging cloth in the domain dye on a chain, a sigil head with a halo, "N points", and 9 pips that fill from points-before to points-after with a drop/fill/glint animation. The owner likes this part.
- "Battle gains" panel (middle, 652×560): "YOU GAIN" caption, "+N <Domain>", two stat rows with before → after values (e.g. Frost: Area, Slow strength; Hex: Critical hit chance, Damage to Cursed foes). It also shows "<Domain> skills can now appear on your cards: …" on first points, "UNLOCKED · <bonus>" with its line and "It lasts for the rest of this march.", a "None of your skills … yet" hint, and "You already carry his rune."
- "<DOMAIN> BONUSES" ladder (right, 662×560): one 614×138 row per bonus, each with rank number, name, state ("Earned now" / "Earned" / "N more points"), a full description line, and a NEXT BONUS tag with a selection frame.
- "Cards waiting: N" label, bottom-left.
- Lord's Sigil strip (full width): "SIGIL TAKEN · <name>" plus its line. If you already carry another sigil, it reads "CHOOSE YOUR SIGIL" with two buttons, "Take X" and "Keep Y".
- One button, bottom-right: "Continue" or "Back to the map".

**Page 2, Rune** (below, A2). **Page 3, New look** (lord wins that unlock a look): old and new 3D portraits, "Wear it now" and "Keep my current look".

**Inference:** page 1 shows the same domain information three times (flag, "+N" with stat rows, and the ladder) and no battle stats at all. That is probably what "everything else i don't [like]" is reacting to.

### A2. "Rune taken" component

This is page 2 of the reward screen, `GMRewardScreen.Previews.cs` `ShowRune()`. It opens after the Domain page whenever a new rune was granted (`RuneBook.Grant` in `FinishMarchBattle`).

Layout, top to bottom, inside the 1800-wide window:
1. Title plate: "RUNE TAKEN · <RUNE NAME>".
2. A 120 px rune socket icon, the rune's line (30 pt), and "Carried by <Lord/captain>."
3. Caption "YOUR GREATSWORD" / "YOUR STAFF".
4. A **1692×315 weapon display bay** with a live render of the weapon (`RewardWeaponStage`). Two small 47 px socket counters sit on it, labelled "Hilt"/"Tip" (Sorcerer: "Head"/"Shaft"), and light up in the rune ink.
5. Caption "WHERE DOES IT GO?".
6. **Three 540×64 text buttons in a row:** "Hilt socket: <current rune or empty>", "Tip socket: <…>", "Keep it in the pouch". Their labels are 24 pt captions in the standard `GMMenuStyle.Button` plate. Nothing on a button shows the rune that is there now (no icon); it is all words. The gold `GMSelectMark` brackets follow focus.
7. A 99 px centred prompt that changes with focus: "It goes into the hilt.", or the old rune's full line plus "This rune goes to the pouch.", or "You can socket it later on the map."
8. On pick: `RuneBook.Place`, the weapon glow seats the rune (0.6 s), then the page advances.

The separate RUNES tab (`GMRunesScreen*.cs`) is the drag/pick-up socket editor on the map and in pause. It is not this popup.

**Inference on note 7:**
- The decision ("which socket?") sits at the bottom, under a full-width 3D bay.
- The buttons repeat the socket name as text, but the socket itself on the weapon is not clickable.
- The swap cost ("this rune goes to the pouch") only appears after you focus a button.
- The "pouch" choice looks the same as the two socket choices.
- Nothing shows old and new runes side by side.

### A3. Level-up / path cards: passive vs active

Code: `UI/Scripts/GMCard.MenusB.cs` `SetIron()` l.170–260. Spec: `docs/briefs/levelup_cards_design.md` §3.1 and §4.

| | NEW SKILL | UPGRADE | PASSIVE (common) |
|---|---|---|---|
| Kind tag | Gold plate, word in Gold | PlateTrim plate, word in Bronze | **No plate** (`kindPlate.SetActive(!passive \|\| rarity>0)`). The word "PASSIVE" in **Muted** (189,183,170) with a small pip on each side |
| Icon socket | 128 + rune circle + hanging banner cloth | 112 + level pips | **88** (smallest) |
| Body | Effect sentence | Stat row / sentence | One big number ("+6%", label above) **only if the passive has exactly one stat row**. Otherwise the effect sentence in caption size |
| Card frame | IronTrim (common), Brass (rare), Gold (legendary) | same | same |

So a common passive is the only card kind whose kind tag has no plate, and its tag is drawn in the low-contrast Muted grey. Its icon is also the smallest. **Inference:** "just text without a border… barely read it" most likely means this unplated grey "PASSIVE" tag and the plain sentence body. It may also mean the card as a whole reads as frameless, because the IronTrim frame is dark on dark leather. Check one capture with the owner before building.

Path (Fork/Side) cards use a separate copy layout (`LayoutForkCopy`) with a Brass frame. I found no passive-specific rule for them.

### A4. Battle stats already tracked

| Stat | Where | Notes |
|---|---|---|
| Kills | `Battle.kills` (`Battle.cs` l.486); copied to `RunResult.kills` | The end-of-battle sweep and recede are excluded |
| Elites / captains / bosses slain | `Battle.elitesSlain` → `RunResult.elitesSlain` | |
| Damage taken | `Hero.damageTaken` (`Hero.cs` l.1533) → `RunResult.damageTaken` | Rounded int |
| Flasks used | `Hero.flasksUsed` → `RunResult.flasksUsed` | |
| Battle time | `Battle.time` → `RunResult.time`; whole march: `campaign.march.battleSeconds` (`MarchRun.cs` l.83, 347) | |
| Level reached | `RunResult.level` | |
| **Damage dealt, by source** | `Battle.share[source]` via `Battle.ReportDamage` (`Battle.cs` l.580) → `RunResult.damageShare` | Only the **top 6 shares as fractions** are kept. **Total damage dealt** is `share.Values.Sum()` in `End()` but is not stored on `RunResult`; it needs one added field |
| Per-wave data | `Battle.MarchWaveResults` (`MarchWaves.cs` l.203): kills per wave, seconds, wipes, crowd samples | Debug/probe data |
| Domain ranks | `RunResult.ranks` | |

`RunResult` is in `Core/Contracts/GameContract.cs` l.164. `FinishMarchBattle` already gets `RunResult result` and stores `GM.LastResult = result`, so the spoils screen can read it without new tracking (except total damage).

---

## B. What shipped games do

### B1. End-of-run / end-of-stage results

| Game | What is shown | When | Button / size | Source |
|---|---|---|---|---|
| **Vampire Survivors** | Top left: stage, time survived, gold, level, enemies defeated. Bottom left: **per-weapon table** (level, damage, time held, DPS), with the top damage and top DPS in yellow and big numbers shortened (k, M…). Middle: weapons and passives with levels, pickups, arcanas | End of each run | One **DONE** button. The "unlocks" toggle only shows if something unlocked | https://vampire.survivors.wiki/w/Results |
| **Risk of Rain 2** | "Victory!"/"Defeat!" title. Panels: class, killed by, artifacts, items, unlocks. Stats: time alive, kills, **damage dealt**, most damage dealt, **damage taken**, highest level, gold, stages, purchases | End of run, also saved to Logbook → Run History | Buttons not confirmed | https://riskofrain2.wiki.gg/wiki/Ending_a_Run |
| **Halls of Torment** | End screen with **per-ability damage**. Torment Shard count and version added later. Overkill excluded so figures match quests | End of run | Layout not confirmed | patch notes mirror, https://patchbot.io/games/halls-of-torment/articles/1962-hot-patch-2026-10-27 |
| **Hades** | Victory Screen: pin boons for sharing, text "Commendations" for performance | After a win | Not confirmed | https://supergiantgames.com/blog/hades-long-winter-update-patch-notes |
| **Hades II** | Victory Screen shows **damage by source** (Patch 10 split Special/Omega damage) | After a win | Not confirmed | https://www.aol.com/hades-2s-unseen-patch-10-161326560.html (secondary) |
| **Brotato** | Weapons show **damage dealt last wave** (0.6.1.6). "Start and end of run animations" added (1.1.13.0) | Between waves / end | Layout not confirmed | https://brotato.wiki.spellsandguns.com/Patch_0.6.1.6 ; https://brotato.wiki.spellsandguns.com/Patch_1.1.*.* |
| **Darkest Dungeon** | Debriefing: mission reward (greyed if failed), heirlooms, gold, leftover provisions → gold; then resolve XP and quirks | **After the party leaves the dungeon.** After the objective you choose keep exploring or return to the Hamlet | Not confirmed | https://darkestdungeon.wiki.gg/wiki/Expedition |
| **Deep Rock Galactic** | Completion screen lists XP by source ("Hostiles Killed By Team", minerals) | After extraction | Not confirmed | https://deeprockgalactic.wiki.gg/wiki/Experience |
| **Diablo IV** (Infernal Hordes) | After the final boss you **spend Burning Aether on Spoils** chests (equipment, materials, gold) in the arena | After the boss fight, as a walk-up step | Physical chests in the world | https://news.blizzard.com/en-us/article/24119591 |
| **Dead Cells** | No run summary at a biome change. The Passage between biomes holds the Collector, blacksmith, mutations | Between biomes | n/a | https://deadcells.wiki.gg/wiki/Passages |
| **Death Must Die** | A "results screen" with per-item damage. The only evidence is from a satire site | Not confirmed | Not confirmed | https://hard-drive.net/?p=49308 (weak) |

### B2. "You won a rune/boon: place or replace" with limited slots

| Game | Flow | Button signal / info order / size | Source |
|---|---|---|---|
| **Hades** | One boon per slot (Attack, Special, Cast, Dash, Call). A god may offer a boon that **replaces another god's boon in that slot** at +1 rarity, level kept. Players say the card states which boon it replaces (not confirmed visually) | Pick 1 of 3 cards. Each names its slot and gives exact numbers. Rarity by colour (white, blue, purple, red). No deferral | https://hades.wiki.gg/wiki/Hades:Boons ; https://hades.wiki.fextralife.com/Boons ; https://steamcommunity.com/app/1145360/discussions/0/3005549744926404712 |
| **Hades II** | Same rule: "the second replaces the first" | Must pick | https://hades2.wiki.fextralife.com/Boon |
| **Slay the Spire / StS2** | 3 potion slots (2 at A11). StS2: on the reward screen you click a held potion to discard it and make room; if you skip, the reward is lost | Decided on the reward screen, small. Relics have no cap | https://slaythespire.wiki.gg/wiki/Potion ; https://gamerblurb.com/articles/slay-the-spire-2-how-to-sell-potions |
| **Diablo IV** | Imprinting a Codex aspect **replaces** the item's aspect. Since S4 the imprint UI marks which affixes are equipped. The tab has item slot, aspect slot and an "Item Preview". Gems: drag onto a free socket, instant; removing costs gold at the Jeweler | Preview box before you commit; adding is cheap, removing has a cost | https://www.icy-veins.com/d4/news/diablo-4-season-4-loot-reborn-patch-notes/ ; https://diablo4.wiki.fextralife.com/Aspects ; https://www.pushsquare.com/guides/diablo-4-aspect-imprinting-explained-and-how-to-unlock-the-occultist ; https://www.videogamer.com/guides/how-to-socket-gems-in-diablo-4 |
| **Path of Exile** | Socket colours (red/green/blue) show which gem fits; supports must be linked | The socket itself is the target; colour = compatibility | https://www.poe-vault.com/guides/path-of-exile-beginner-guide-skill-gems ; https://www.poewiki.net/wiki/Link |
| **Monster Train** | Cards have limited upgrade slots; an event upgrade on a full card adds a bonus slot | Not confirmed | https://steamcommunity.com/app/1102190/discussions/0/3062995463254658444 |
| **Balatro** | 5 Joker slots by default; effects say "(Must have room)"; a Negative joker adds +1 slot; selling gives half cost | Full row means sell one, then buy. Sell button on the joker: not confirmed | https://balatrowiki.org/w/Jokers ; https://balatrowiki.org/w/Shop |

### B3. Passive vs active on choice cards

| Game | How the type shows | Source |
|---|---|---|
| **Slay the Spire** | **Frame shape = type**: Attack has a tapered bottom, Skill a plain rectangle, Power an **oval** border. **Banner colour = rarity** (grey/blue/gold). One signal per job | https://slaythespire.wiki.gg/wiki/Card |
| **Hades** | Text names the slot. Rarity by colour. Boon list tags boons Attack/Special/**Passive**. Exact numbers in text; "Lv1→Lv2" on Pom upgrades (secondary source) | https://hades.wiki.fextralife.com/Boons ; https://saschb2b.github.io/game-mechanics/games/hades/boons-and-gods |
| **Hades II** | 4 slot boons, "as many passives as you want"; the wiki pairs each slot with an icon | https://maxroll.gg/hades-2/guides/hades-2-boons-and-gods-guide |
| **Vampire Survivors** | Weapons and passives mixed in 3–4 choices; the panels show current level, stats and evolution info. **6 weapon + 6 passive slots, kept separate**. Passives cap at 5, weapons at 8 | https://vampire.survivors.wiki/w/Level_up ; https://vampire.survivors.wiki/w/Passive_items |
| **Brotato** | Shop mixes items (~65%) and weapons (~35%), with tier colours white, blue, purple, red. Item stats are signed lines ("+8 Max HP") | https://brotato.wiki.spellsandguns.com/Shop ; https://brotato.wiki.spellsandguns.com/Items |
| **Halls of Torment** | Level-ups offer traits (tiers I–V); abilities come from Scrolls of Mastery. Card drawing not confirmed | https://steamcommunity.com/app/2218750/discussions/0/4845401032850837651 |

**Inference:** none of the sourced games draws a passive with *less* frame than an active. Slay the Spire gives powers a different frame of equal weight. Hades and Vampire Survivors keep one card shape and say the type in words and slots.

---

## C. Patterns that fix the notes

### C1. Timing: when the spoils summary appears

| Pattern | Used by | Fit |
|---|---|---|
| **Victory beat in the field** (banner + short pause, no menu) | Gravemarch already does this outside the march ("THE FIELD IS YOURS", 2.5 s; `Battle.cs Win()`). Darkest Dungeon asks keep-exploring vs return after the objective (https://darkestdungeon.wiki.gg/wiki/Expedition) | Tells the player the battle is over |
| **Summary after leaving, in the hub/map** | Darkest Dungeon debriefing after leaving the dungeon (same URL); Deep Rock Galactic completion screen after extraction (https://deeprockgalactic.wiki.gg/wiki/Experience) | What the owner asked for |
| Summary straight on the victory | Vampire Survivors, Risk of Rain 2 (run end, not stage end) | Run-end screen, not per stage |

**Recommended flow (Inference):**
1. Last kill: show the march banner "THE FIELD IS YOURS" / "FIELD TAKEN" for about 2 s, then fade out. The same code path is already there for non-march battles.
2. Load the march road.
3. On the map, open the spoils summary over the map, next to the field just taken.

In code: move the `GMRewardScreen.Show` call from `FinishMarchBattle` into the `ReturnToHide` load callback, after `ShowMarchRoad()`. Rune and look saves already happen on close.

### C2. Battle spoils screen (note 2): 7 patterns

1. **Keep the domain flag as the hero.** The owner likes it. Put it left and full height, with the fill animation.
2. **Stats block with 3–5 big numbers:** Kills, Damage dealt, Damage taken, Time, plus Elites slain. Vampire Survivors and Risk of Rain 2 lead with exactly these (URLs in B1). Data is already in `RunResult` (A4); total damage needs one new field.
3. **Top damage sources, short list (top 3).** Per-weapon/ability damage is the shared feature of Vampire Survivors, Halls of Torment and Hades II (B1). Highlight the top one, as Vampire Survivors does in yellow. Data: `RunResult.damageShare`.
4. **Show the domain gain once.** Keep "+N <Domain>" and the next bonus. Cut the full bonus ladder down to one "Next: <bonus> in N points" line. **Inference**, from the triple repeat in A1.
5. **Unlocks only when something unlocked.** Vampire Survivors shows its unlock toggle only if something was unlocked (https://vampire.survivors.wiki/w/Results). Show "UNLOCKED · <bonus>" or "Cards waiting" only when true.
6. **One clear exit button.** Vampire Survivors uses a single DONE (same URL). Keep one "Continue" (default focus, Enter/A), and make it a primary button.
7. **Rune and sigil as reward rows, not pages.** "Rune taken: X" as a row that opens the socket choice (C3). **Inference**: this shortens the page chain.

### C3. Rune taken (note 7): 7 patterns

1. **Make the sockets themselves the buttons.** Show two socket tiles, each with its current rune icon and name, and highlight them on hover. Path of Exile and Diablo IV both use the socket or slot as the drop target (B2). Drop the separate text buttons.
2. **New vs current side by side.** The new rune card on the left. On hover over a socket, show the rune it would displace with a "→ pouch" tag. Diablo IV has an "Item Preview" before committing (B2). Hades states what a boon replaces on the offer (B2, card visual not confirmed).
3. **State the trade on the choice, not after focus.** "Replaces Ember Rune (goes to pouch)" printed on the occupied socket tile. Hades replacement offers name the replaced boon (B2).
4. **Free slot first, default focus.** If a socket is empty, focus it and label it "Empty: socket here". The code already focuses the first empty socket. Make that visible.
5. **"Later" as a small secondary button.** StS2 lets you drop or keep on the reward screen itself (B2). Gravemarch already allows socketing later on the map, so render "Keep in pouch" as a smaller secondary button under the tiles, not as a third equal choice.
6. **Shrink the 3D bay.** The weapon render is 1692×315. A compact weapon render or the two socket tiles alone keeps the choice above the fold. **Inference**, from "too big".
7. **Real button look.** Use the owned framed button plate with hover glow and a key prompt (Enter/A) for the primary action, so buttons read as buttons; per memory, keep the textured Synty plates. Supported by the owner's note; the specific shipped-game button art was **not confirmed**.

### C4. Passive cards (note 8): 6 patterns

1. **Give PASSIVE a plated tag like every other kind.** Remove the `kindPlate.SetActive(!passive || rarity>0)` exception. Slay the Spire gives powers a frame of equal weight, never less (https://slaythespire.wiki.gg/wiki/Card).
2. **Type by shape, rarity by colour.** Give passives their own frame trim or emblem, e.g. the "Passive" emblem that already exists in `GMCard.emblems[5]`, and keep the frame colour for rarity. Slay the Spire uses shape for type and colour for rarity (same URL).
3. **Raise contrast.** Use Parchment instead of Muted for the tag and body, and keep the 37 pt number. **Inference** from the "barely read it" note and the Muted value (189,183,170) on dark leather.
4. **Signed stat line, large.** Use "+6% Attack speed" as one line. Brotato writes item stats as signed lines (https://brotato.wiki.spellsandguns.com/Items). Hades uses exact numbers (B3).
5. **Same icon size as an upgrade (112, not 88)**, so the passive card isn't the visually weakest. **Inference**.
6. **Show current level → next** for passives too, like Vampire Survivors panels show the current level (https://vampire.survivors.wiki/w/Level_up) and Hades "Lv1→Lv2" (secondary source). Check against the "no rank teasers" rule: say what you get now, not later ranks.

---

## Open questions for the owner

1. Note 8: is "without a border" the unplated grey PASSIVE tag, or the whole card? One capture of a passive card next to an upgrade card would settle it.
2. Note 2: should the summary open by itself when the map loads, or wait until the player clicks the field just taken?
3. Note 7: when both sockets are full, should the player have to choose here, or default to the pouch?
