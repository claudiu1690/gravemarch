# Round 38: the conquest map UI, redesigned (Fable, 2026-11-27)

_Design only. No code, scene or build was changed. For owner note 7 in `r38_owner_review.md`: "afraid to use hover
or CLICK on the domain points to see what they bring to the table"._

Three options for the owner to pick from screenshots. Every number and name below was read from the code
(`BuildData.cs`, `Stats.cs`, `Battle.cs`, `Enemy.cs`, `Hero.cs`, `Horde.cs`, `Skills.cs`, `Campaign.cs`,
`CampaignRules.cs`, `Progression.cs`). Sprite and prefab names were checked to exist in `Assets/Synty/Interface*`;
their **look was not checked**, so Codex makes a contact sheet first (render list, item 0).

Positions are for a 1920×1080 screen, as `x, y, width × height` from the top-left corner. The map canvas looks to be
authored at 3840×2160 (`GMMapScreen.FitCard` falls back to 2160), so double them in the prefab.

---

## 1. What is wrong today (from the four round 37 shots)

- Almost nothing on the map answers to hover. A province tag can be clicked and three buttons work; the Domain
  column, the bonus names, the `+2` chips on the tags, the skull badges, the Danger pips and the legend are pictures
  with no hover and no click (`raycastTarget = false`).
- The column prints teaser text ("Next: Deep Chill at 3") and never says what Deep Chill does. The only explanation is
  behind the "Domain bonuses" button, on a full-screen page that hides the map.
- What a point gives by itself (for Frost: +4% area and 4% stronger slows) is real in `Stats.cs` but is shown nowhere
  on the map.
- The province card says "+2 Hex, +1 Bone" but not where that leaves you. It only speaks up when a bonus switches on.
- A skull means two things: the Lord icon is a skull, and the loss badge is a skull.
- Blood is written in red (`#F02C48`), next to red Lord and loss marks. Red is for elites, captains, bosses and Lords.
- The legend and the card say "Cinder Host". "Host" is not allowed in player text.
- Suspected bug, to confirm: the card's Danger pips read `GameState.ProvinceDepth` (steps from Home), but enemy
  strength follows `ProvinceView.danger` (which also rises with provinces taken). The pips should show `danger`.

---

## 2. Rules every option shares

### 2.1 Hover, click, keyboard, controller

| Input | What it does |
|---|---|
| **Hover** (mouse over, 0.15 s) | Opens the tip for that thing. It closes when the mouse leaves. |
| **Click** | Pins the tip, or opens the deeper view (per option). A pinned tip shows "Pinned" and closes on a click elsewhere or Esc. |
| **Keyboard** | Tab moves between groups (Domains, provinces, the province card, the buttons). Arrow keys move inside a group. On the map the arrows jump to the nearest province in that direction. Enter is click. Esc closes. |
| **Controller** | D-pad or left stick moves focus, A is click, B closes, LB and RB step through the four Domains. |

Focus shows the same tip as hover (`GMHoverTip` already answers to both). Every tip ends with one line of key hints,
built from `Input_DarkFantasyMenus_Hotkey_Prompt_01` and the `InterfaceCore/Sprites/Icons_Input` icons
(`ICON_Input_PC_Mouse_Left_Clean`, `ICON_Input_PC_Tab_Clean`; the Xbox, PlayStation and Steam Deck sets are there too).

Everything in this list must answer to hover and click: each Domain's name, its number, each point pip, each of the
three threshold marks, every bonus name wherever it is printed, each reward chip on a province tag, each reward line on
the province card, each skull badge, the Lord mark, the Danger pips, the loot lines, the enemy line, the battle kind,
the level, the provinces count, the Armoury button and every map key entry.

### 2.2 The words (same in every option)

No teaser lines printed on the map. What is coming is in the hover or the click.

**A Domain** (example: the round 37 save with Bone 4):

> **Bone · 4 points** (provinces 4, worn gear 0)
> Each point: +4% projectile damage. Every 3 points: +1 projectile.
> You have now: +16% projectile damage, +1 projectile.
> New Bone skills and cards can be offered in battle.
>
> **On · Brittle Bones** (3 points)
> Brittle lasts twice as long. Brittle foes take 30% more damage instead of 20%.
>
> **Next · Ossuary** (6 points, 2 more)
> A Brittle foe that dies fires a bone shard at the nearest foe within 10 m.
>
> **Charnel Crown** (9 points, 5 more)
> Every 15th kill, grave spikes burst around you: 5 m wide, 150% of your damage. Foes are staggered and thrown back.
>
> Points past 9 still add the per-point bonus.
> Bone from here: Graven Hollow +2, Marrowgate +2, The Pale Keep +3

A Domain with 0 points says "You have no Frost points. No Frost skills or cards are offered yet." in place of the
"You have now" lines. The last line lists unheld provinces that pay this Domain, open ones first.

**The per-point lines** (from `Stats.Each`, `Stats.Describe`):

| Domain | Each point |
|---|---|
| Frost | +4% area, slows 4% stronger |
| Hex | +3% critical hit chance, +4% damage to Cursed foes |
| Blood | heal 2% of the damage you deal, +3% attack speed |
| Bone | +4% projectile damage; every 3 points +1 projectile |

**The twelve bonuses, with the numbers the code uses.** The first sentence is today's line in `BuildData.Dominions`.
The second is the added number. Radii are before your Area stat, which widens them.

| Domain | Points | Name | Tip text |
|---|---|---|---|
| Frost | 3 | Deep Chill | Foes freeze at three Chill stacks instead of four. |
| Frost | 6 | Shatter | Frozen foes shatter when they die. Foes within 3 m take 2 Chill stacks. |
| Frost | 9 | Long Winter | Every 8 s a freezing nova breaks out around you: 5 m wide, 60% of your damage, 4 Chill stacks. |
| Hex | 3 | Marked Flesh | Cursed foes take 15% more damage, on top of the Curse. |
| Hex | 6 | Contagion | When a Cursed foe dies its Curse passes to one more foe within 6 m, for 8 s. |
| Hex | 9 | Last Rite | A Cursed foe that dies bursts, 3 m wide, dealing your last skill's damage. |
| Blood | 3 | Red Thirst | Bleeding heals you for 2% of the damage it deals. |
| Blood | 6 | Open Veins | Killing a Bleeding foe takes 0.4 s off every cooldown. |
| Blood | 9 | Bloodburst | Bleeding foes burst when they die. Foes within 3 m start to Bleed, three times as hard. |
| Bone | 3 | Brittle Bones | Brittle lasts twice as long. Brittle foes take 30% more damage instead of 20%. |
| Bone | 6 | Ossuary | A Brittle foe that dies fires a bone shard at the nearest foe within 10 m. |
| Bone | 9 | Charnel Crown | Every 15th kill, grave spikes burst around you: 5 m wide, 150% of your damage. Foes are staggered and thrown back. |

The tip numbers must be read from the same constants the battle uses, not typed in twice. If a number has no constant
yet, Codex names one and both sides read it.

**One threshold mark** (hover the "6" mark on Bone): only that bonus, with its state.

> **Ossuary · Bone 6**
> Not on yet. You have 4 Bone. 2 more points.
> A Brittle foe that dies fires a bone shard at the nearest foe within 10 m.

**One point pip** (hover pip 5 on Bone): "Point 5 of Bone. Not earned yet. It adds +4% projectile damage." An earned
pip names where it came from: "From Cold Harrow."

**A reward chip on a province tag** (hover the `+2` Hex chip on Blackfen):

> **Win here: +2 Hex**
> Hex 0 → 2
> Adds +6% critical hit chance and +8% damage to Cursed foes.
> Hex skills and cards can be offered from then on.
> Next: Marked Flesh at 3 (1 more after this).

**A province tag** (hover the plate, not a chip):

> **Blackfen** · March · Champion · open to attack
> Win: Hex 0 → 2, Bone 4 → 5
> Switches on: nothing yet
> Danger 2 · no skulls
> Click to see the battle

When a win does switch a bonus on, that line is the whole bonus: "Switches on: **Marked Flesh**. Cursed foes take 15%
more damage, on top of the Curse."

### 2.3 The province card: "If you win"

The card keeps its place and its Attack button. Its middle changes to one block that reads the same in every option:

```
BLACKFEN                         OPEN TO ATTACK
March · Champion        Enemy: the dead        Danger ◆◆◇◇◇

IF YOU WIN
  +2 Hex     Hex 0 → 2      1 more for Marked Flesh
  +1 Bone    Bone 4 → 5     1 more for Ossuary
  Switches on now: nothing
  Loot: Champion: Black Verdict Signet
  Levels: about 7 picks here

THE BATTLE
  March: fight up the road to the site. XP comes only from what stands ahead.
  Skulls: none

DOMAINS FOR THIS BATTLE: 3 OF 3 ON      (only when you hold points in all four)
  [Bone ✓] [Frost ✓] [Hex] [Blood ✓]

                [ Attack ]
```

- Each reward line is three things in a row: the chip, the before → after, and the distance to the next threshold.
  Hover any of the three for the full tip.
- "Levels: about 7 picks here" comes from `Progression.Picks(provinces held)`. Hover: "You are level 28. Levels and
  cards carry through this conquest. A lost battle keeps none of its levels."
- "Points are rolled for each province, so some pay more than others" leaves the card and becomes the hover on the
  words "IF YOU WIN".
- "Enemy: the dead" or "Enemy: demons" replaces the faction name. Hover lists who fights there, from the code's own
  names: "Risen Soldiers, Grave Runners, Grave Rangers, Grave Behemoths, a Bone Captain, the Warden."
- The Domain toggles keep today's rules and warnings. Hover a toggle: "On: Hex skills and cards can be offered in this
  battle. Three Domains at most."
- A held province's card says "Yours. Its points are counted: +2 Bone, +1 Frost." A locked one says "Locked. Take a
  province that borders it first." and still shows the whole "If you win" block, so routes can be planned.
- Two rows are reserved for step 7, empty until it is built: "Army" and "Event", and a "Risks" toggle row above Attack.

### 2.4 Skulls, Lords and danger

- **A skull means one thing: a loss skull.** The Lord mark changes from a skull to a helm
  (`SPR_DarkFantasyMenus_Icon_Helmet_01`). The champion mark becomes crossed swords
  (`SPR_DarkFantasyMenus_Icon_Swords_01`). The Regent keeps the boss mark.
- **Lords, champions and the Regent are the only red on the map UI:** their mark, a thin red edge on their tag, and
  the Lord's name on the card. Hover the Lord mark: "Lord: Osric the Ossuary King. Break the horde, then duel him. Win
  and you take a Lord's Sigil, a piece of gear and +1 Bone."
- **Loss skulls** hang under the tag as one or two tokens (`ICON_DarkFantasy_Map_Skull_01_Clean` in a
  `SPR_DarkFantasyMenus_Frame_Diamond_02` socket), red, because they stand for a captain and elites. They never sit
  inside the tag's row of chips. Hover:

  > **1 skull**
  > One more Bone Captain rises here at 2:00.
  > You lost at Graven Hollow, which borders this province and shares its Domain.
  > The skull stays until you take this province. Two at most.

  With two: "One more Bone Captain at 2:00 and two more elites at 5:15." The card repeats it under "The battle".
- **Danger** is five ember pips on the card and, for open provinces only, a row of small pips on the tag's lower edge.
  Hover:

  > **Danger 3**
  > Enemies here have 60% more health than at Danger 1 and hit harder.
  > Danger grows with distance from Home and with every province you take (3 taken).

  The health figure is `0.3 × (danger − 1)` from `Battle.HpMul`; print the damage figure from `Battle.DmgMul` the same
  way. Past five pips the number is written: "Danger 7".

### 2.5 Colours

| Thing | Colour | Note |
|---|---|---|
| Frost | ice blue `#58C8FF` | as today |
| Hex | violet `#B46CFF` | as today, kept on the blue side of magenta |
| Bone | ivory `#ECDDA8` | as today |
| **Blood** | **wine rose `#D9778B`** | replaces crimson `#F02C48`. Always shown with the drop icon |
| Lords, champions, the Regent, loss skulls | red `#FF6E5D` | the only red |
| Danger pips | ember `#FF7A2E` | as today |
| Open to attack | gold plate | as today |
| Text | parchment `#F1E3C2`, dim parchment `#B9A88C` | never grey |
| Panels | dark oak and bronze, textured | never flat |
| "The dead" / "demons" | pale green `#8CF0B0` / ember `#FF7A2E` | the demon label is red today (`#FF6A5A`) |

Blood is the hard one: every warm hue is taken. Wine rose sits between enemy red and the magenta enrage and is paler
than both. It must be judged next to them, so the render list has a colour strip with two fallbacks: parchment text on
a dark wine plaque (`#6E1F33`), and rust copper (`#C8794F`). `GMDomainLedger.Accent`, `GMDomainCounter` and
`GMUIStyle.DomainColor` each special-case Blood today; one colour function should serve the map, the Build Sheet, the
level-up cards and the HUD.

### 2.6 Owned art (all options)

| Use | Asset |
|---|---|
| Panel ground and frame | `SPR_DarkFantasyMenus_Frame_Box_Large_05` + `_Background` (pick from 01 to 15 on the contact sheet) |
| Tips | `HUD_DarkFantasy_Event_Tooltip_01.prefab`, or `SPR_DarkFantasy_Frame_Box_Medium_05_Variant_01` + `_Background` |
| Rules between blocks | `Component_DarkFantasyMenus_Section_Break_02.prefab` |
| Threshold seals | `SPR_DarkFantasyMenus_Frame_Diamond_02` + `_Background` |
| Point pips | `SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01` |
| Buttons | `Button_DarkFantasyMenus_Basic_03.prefab`, `Button_DarkFantasyMenus_Icon_01.prefab`, `Button_DarkFantasyMenus_Toggle_01.prefab` |
| Key hints | `Input_DarkFantasyMenus_Hotkey_Prompt_01.prefab`, `Input_DarkFantasyMenus_Footer_01.prefab` |
| Map marks | `ICON_DarkFantasy_Map_Skull_01_Clean`, `_Map_Lock_01_Clean`, `_Map_Home_01_Clean`, `_Map_Treasure_01_Clean`, `_Map_Flag_01_Clean` |
| Effect marks in tips | `ICON_DarkFantasy_Status_Cold_01_Clean` (Chill), `_Status_Cursed_01_Clean`, `_Status_Bleeding_01_Clean`, `_Status_BrokenBones_01_Clean` (Brittle) |

Domain icons stay the game's own (`GMUIStyle.DomainIcon`). Fonts stay as on the Build Sheet.

---

## 3. Option A: "Same seats, everything answers"

**The idea.** Keep today's layout. Clean the column, and put a tip on everything. One layer deep. Cheapest to build.

**Layout**

| Panel | Place | Holds |
|---|---|---|
| Hero plate | 24, 20, 300 × 64 | name, "Level 21" |
| Provinces bar | 24, 92, 300 × 40 | "Provinces 3 / 20" |
| Domain column | 24, 140, 300 × 420 | four rows of 100 |
| All Domains button | 24, 568, 300 × 48 | "All Domains (Tab)" |
| Armoury button | 24, 624, 300 × 56 | "Armoury (G)" |
| Map key | 24, 968, 620 × 88 | one row of marks, each one hoverable |
| Province card | 1524, 20, 372 × up to 1040 | section 2.3 |
| Tip | beside the thing hovered, 440 wide, kept on screen | |

A Domain row: icon 44 × 44, the name, the number in large type, then a straight track of nine pips with a larger seal
at 3, 6 and 9. A lit seal carries the Domain's colour. Nothing else is printed in the row: no "Next:" line.

**Hover and click**

- Hover a row: the full Domain tip (section 2.2) opens to the right of the column.
- Hover a seal or a pip: the one-bonus or one-point tip.
- Click a row or a seal: the tip pins. While it is pinned the map rings every unheld province that pays this Domain
  and dims the reward chips of the others.
- "All Domains (Tab)" opens today's full-page ledger, with the numbers from section 2.2 added.

**A province before you attack.** Hover its tag for the short tip. Click for the card with "If you win".

**Skulls, Lords, danger.** Section 2.4.

**Legend and Armoury.** The map key stays bottom-left as one row. Each entry answers to hover ("Open to attack: it
borders a province you hold"). The line about land colours becomes "Ember land is yours. Green edge: the dead. Red
edge: demons." The Armoury button's hover: "Change your worn gear. Gear gives up to 8 Domain points. Yours gives:
+1 Frost."

**Art.** The column on `Frame_Box_Large_05`; rows parted by `Section_Break_02`; seals and pips as in 2.6.

**Good:** small job; nothing moves, so nothing is lost. **Weak:** the column still covers the left provinces
(Hoarfell, Mirewake); the map shows nothing about a win until you open the card.

---

## 4. Option B: "The medallion rail"

**The idea.** The column shrinks to a rail of four round medallions. Hover gives the tip. Click opens a drawer for
that Domain, and the map answers by showing where its points are. Selecting a province shows the win on the rail
itself. Two layers deep.

**Layout**

| Panel | Place | Holds |
|---|---|---|
| Hero plate | 24, 20, 300 × 64 | name, "Level 21", "Provinces 3 / 20" on one plate |
| Medallion rail | 24, 104, 112 × 620 | four medallions of 112 × 148, 8 apart |
| Armoury button | 24, 736, 112 × 72 | gear icon, "Armoury (G)" |
| Map key button | 24, 816, 112 × 56 | "Map key (K)" |
| Drawer | 148, 104, 460 × up to 640 | opens beside the rail on click |
| Province card | 1524, 20, 372 × up to 1040 | section 2.3 |
| Tip | beside the thing hovered, 440 wide | |

The left of the map gains about 190 px. Hoarfell and Mirewake are no longer under a panel.

**A medallion.** A ring gauge: the Domain icon in the middle, the number under it, and the ring around it filling
clockwise as nine segments. Three seals sit on the ring at 4, 8 and 12 o'clock for 3, 6 and 9. A lit seal burns in the
Domain's colour. Built from `SPR_DarkFantasyMenus_Frame_Ring_03` + `_Background` with a radial-filled copy as the
gauge, and `Frame_Diamond_02` seals.

**Hover and click**

- Hover a medallion: the full Domain tip (section 2.2).
- Hover a seal: the one-bonus tip.
- Click a medallion, or LB/RB: the **drawer** opens and stays until closed. It holds, for that one Domain:
  1. "Bone · 4 points", then "provinces 4, worn gear 0". Hover "worn gear" for the pieces.
  2. Each point, and what you have now.
  3. Three bonus plaques, one under the other, each with its state ("On", "2 more points", "5 more points") and its
     full text.
  4. **"Where Bone comes from"**: every unheld province that pays Bone, open ones first, as rows: "Graven Hollow +2 ·
     open · Lord · Danger 3 · 1 skull". Hover a row and the map lights that province. Click a row and it is selected,
     with its card open.
- While a drawer is open the map rings every province that pays this Domain, with its amount written large, and dims
  the other reward chips.

**A province before you attack.** Select a province and the rail previews the win: ghost segments appear on the rings
that would grow (an outline in parchment, pulsing slowly), the number shows "4 → 5", and a seal that would light
shows a parchment outline. So the answer to "what does this province do to my Domains" is visible in one glance, and
the card's "If you win" block says it in words.

**Skulls, Lords, danger.** Section 2.4. In the drawer's province rows the skull and Lord marks repeat, so a route can
be judged without leaving the drawer.

**Legend and Armoury.** The legend is off the map. "Map key (K)" opens a small panel (148, 620, 460 × 252) with the
same entries, each one hoverable; and every mark on the map explains itself on hover, so the key is a back-up. The
Armoury sits at the foot of the rail. Its hover is the same as in A. If worn gear gives Domain points, the medallion
shows a small bronze stud on the segments that come from gear.

**Art.** Rail and drawer on `Frame_Box_Large_05` grounds; drawer plaques on `SPR_DarkFantasy_Frame_Box_Medium_05`
variants; `Greeble_DarkFantasyMenus_Ring_Medium_01.prefab` behind a medallion whose bonus has just switched on.

**Good:** more map; hover for a quick answer, click for depth; the map and the Domain talk to each other in both
directions; the win preview needs no reading. **Weak:** a ring is a touch harder to count than a straight track (the
number under it is the safeguard); more to build than A.

---

## 5. Option C: "The campaign ledger"

**The idea.** The map is left almost bare: one thin bar on top. All depth lives in a ledger that slides in beside the
map, and it has a route planner. Three layers deep. The biggest job.

**Layout**

| Panel | Place | Holds |
|---|---|---|
| Top bar | 0, 0, 1920 × 60 | hero and level (left); four Domain counters (middle); "Ledger (Tab)", "Armoury (G)", "Map key (K)" (right) |
| Ledger | 0, 60, 720 × 1020 | slides in from the left on click or Tab |
| Province card | 1524, 72, 372 × up to 990 | section 2.3 |
| Tip | under the counter hovered, 440 wide | |

A Domain counter in the bar is 200 × 44: icon, name, number, and three small seals. The four sit at x = 560, 768, 976
and 1184.

**Hover and click**

- Hover a counter: the full Domain tip. Hover a seal: the one-bonus tip.
- Click a counter, or Tab: the **ledger** slides in, opened at that Domain. The map stays live in the rest of the
  screen and re-centres to the right of the ledger.
- The ledger has all four Domains, one under the other, each as in B's drawer (points and sources, per-point lines,
  three bonus plaques with full text and state).
- **The plan.** With the ledger open, right-click (X on a controller) marks an unheld province. Marked provinces get
  a numbered pennant (`SPR_DarkFantasyMenus_Flag_01`). The ledger's foot shows the sum:

  > **Your plan: Blackfen, then Graven Hollow**
  > Hex 0 → 3: **Marked Flesh** switches on
  > Bone 4 → 7: **Ossuary** switches on
  > Highest Danger on the way: 3. Skulls on the way: 1.
  > Clear plan

  Each ring in the ledger shows the planned points as ghost segments. The plan is saved with the conquest.

**A province before you attack.** Hover the tag for the short tip, click for the card, or mark it and read the plan.

**Skulls, Lords, danger.** Section 2.4, and the plan totals them along the route.

**Legend and Armoury.** Both are buttons in the top bar. The map key opens as a panel under its button.

**Art.** Bar on `SPR_DarkFantasyMenus_Frame_Bar_Large_05` + `_Background`; ledger on `Frame_Box_Large_05`; pennants
from `SPR_DarkFantasyMenus_Flag_01` to `06`; `Crest_DarkFantasyMenus_Banner_01.prefab` as the ledger's head.

**Good:** the cleanest map; the planner answers "which three provinces get me Shatter". **Weak:** the Domains become
small numbers in a bar, so less is seen at a glance than today; the ledger covers a third of the map; the planner
needs save data, a new input and its own tests. A counter bar under the Pale Keep's tag is tight at the top of the map.

---

## 6. Recommendation

**Option B, the medallion rail.**

- It answers the note directly: hover any Domain, seal, pip, bonus name or reward and it says what it gives, now and
  next, in numbers. Click goes one step deeper and stays open.
- It is the only option where the map itself shows a win before you attack (the ghost segments), and where a Domain
  shows you where to go for more of it.
- It gives the map room back without hiding the Domains in a bar.
- C's planner is the best single feature here, but it is a second job. It can be added on top of B's drawer later
  without moving anything.
- If the owner wants today's seats kept, A is the fallback. Sections 2.2 to 2.5 are the same work in all three, so
  that part is not wasted whichever is picked.

One caution for the build: keep the tip text in one place (one function per tip kind), fed by the battle's own
constants. The map, the Build Sheet and the level-up screen then say the same thing.

---

## 7. Render list for Codex

Editor renders at 1920×1080, one PNG each, into `docs/shots/round38/map_ui/`. Use the round 37 carry save state:
Level 21, 3 provinces held, Frost 1, Hex 0, Blood 2, Bone 4; Graven Hollow is a Lord with 1 skull; Blackfen is open
and pays +2 Hex, +1 Bone. Where a state needs a bonus to switch on, select a province that takes Blood 2 to 3
(Redwater Gate pays Blood).

**0. Contact sheets (before anything else)**
- `00_art_panels.png`: every sprite and prefab named in section 2.6 and in each option's Art line, labelled with its
  file name, on the map's dark background.
- `00_blood_colours.png`: the word "Blood", the drop icon, a "+2" chip and a lit seal in wine rose `#D9778B`, in
  parchment on a wine plaque `#6E1F33`, and in rust copper `#C8794F`; each beside a red Lord mark, a red loss skull,
  a magenta enrage swatch, a pale gold swatch and the other three Domains.

**For each option (A, B, C): the same nine states**
1. `X_1_idle.png`: nothing selected, nothing hovered.
2. `X_2_hover_domain.png`: mouse on Bone; the full Domain tip.
3. `X_3_hover_seal.png`: mouse on Bone's 6 seal; the Ossuary tip.
4. `X_4_click_domain.png`: Bone clicked. A: pinned tip and ringed provinces. B: the drawer and ringed provinces.
   C: the ledger open at Bone.
5. `X_5_hover_chip.png`: mouse on Blackfen's `+2` Hex chip.
6. `X_6_hover_tag.png`: mouse on Blackfen's tag; the short province tip.
7. `X_7_selected_open.png`: Blackfen selected; the card with "If you win" and the Domain toggles; in B the ghost
   segments on the rail.
8. `X_8_selected_switches_on.png`: a province that takes Blood from 2 to 3 selected; "Switches on now: Red Thirst"
   in full; in B the seal's outline.
9. `X_9_lord_skull_danger.png`: Graven Hollow (Lord, 1 skull, locked) selected, mouse on its skull token; the skull
   tip, the helm mark, the red edge, the Danger pips.

**Extra states**
- `B_10_drawer_row_hover.png`: Bone drawer open, mouse on the "Graven Hollow +2" row, that province lit on the map.
- `C_10_plan.png`: ledger open with Blackfen and Graven Hollow marked; the plan lines and the pennants.
- `A_10_map_key_hover.png`: mouse on the "Open to attack" entry of the map key.
- `X_11_controller_focus.png` (one option is enough, B): focus ring on the Hex medallion with its tip and the
  controller key hints.
- `X_12_1280x720.png` (B): the idle and selected states at 1280×720, to check that 14 px text holds.

Checks on every render: no red outside Lords, champions, the Regent and loss skulls; no magenta; nothing grey or flat;
no "Host"; no "Next: … at 3" line printed on the map; every control has a label.
