# Round 17c: Build Sheet redesign (pause screen)

Owner: "i also don't like that build sheet. we need to redesign it". Looked at `docs/shots/round17/pause_your_skills.png`
and `docs/shots/ui9/after_texture_pause.png`. The sheet must now match the cards the owner picked
(`docs/briefs/r17_cards_v2.md`, shots in `docs/shots/round17b/`).

UI only, no gameplay change. Build **both layouts**, switchable with one static (`GMPauseScreen.Layout`, 0 = A, 1 = B);
the owner picks from renders, then the loser's code is deleted. Canvas 3840 x 2160. All animation on unscaled time.
Sprite roots `M/`, `G/`, `FX/` as in the card brief. Card colours come from `GMUIStyle.CardLit/CardBody/CardEdge/CardMetal`.

---

## 1. What is wrong with the current sheet

- **It is a text list, not a build.** Six identical dark strips; every number is run into one comma line
  ("Damage 65, Every 3rd swing, Reach 4 m") at the same size and colour, so nothing can be read at a glance.
- **It does not match the cards at all.** The Domain shows only as the name's text colour and a 46 px icon. No Domain
  cloth, no metal frame, no rarity: a skill with a Mastery looks the same as one picked a second ago.
- **Wrong panel.** One flat purple Synty slab with the olive thorned frame that the card brief already threw out.
  Red "Blood" and blue "Iron" text sit badly on purple.
- **Wasted and repeated space.** "No runes yet" is printed four times; six Domain medallions take a full band to show
  three zeros and never say what the points give; the header repeats the HUD.
- **Passives and the keystone are an afterthought:** one comma-joined sentence and a "Keystone: Bloodprice" text line
  at the foot, the weakest spot on the sheet for the strongest thing in the build.
- **No hierarchy between sections.** Three small dim captions of the same weight; with 2 skills (the start of every
  battle) two thirds of the panel is empty purple.

---

## 2. Shared by both layouts

**Placement.** Paused menu: 800 x 1100, centre (-1440, -40). Build Sheet: **2800 x 1580**, centre (440, 190), so its
foot stays 480 above the screen foot (War Belt sockets clear, as now). Coordinates below are from the sheet's
top-left, y down. Content inset 80 (content width 2640).

**Ground ("war table": scorched oak and leather; never purple, never grey).** Same layer stack as a card
(card brief section 2, layers 1-5, 8, 9; no emblem, no watermark, no brackets), in a darker No-Domain palette:
Lit `#4A3014` (a 1800-wide pool behind the skills), Body `#2A1A0C`, Edge `#0E0804`. Frame `M/Frame_Box_Large_04`
(star corners) at a 46-unit bar, umber bronze `#B8905A`, with its `_Background` drop shadow. The Paused menu panel
gets the same ground with `M/Frame_Box_Medium_02`; its buttons stay as they are.
Reuse `GM_CardGrain`, `GM_CardWear`, `GM_CardEdgeBurn`, `GM_PanelRim`, `GM_CardGrain_Multiply.mat`.

**Header** (y 40-170): "Your Build", display font 110, `#F6E7C8`, left. Right: "Brandholt   2:22   Level 14", 44,
`#F2C25A`. Under it `G/Line_Horizontal_02`, 2640 wide, bronze 75%, at y 185.

**Section titles:** YOUR DOMAIN POINTS, YOUR SKILLS, YOUR PASSIVES (and YOUR STATS in B). Label font 40, spaced,
`#D8C39A` (not the dim grey-violet used now), each with a 6 x 40 bronze bar to its left.

**Text.** Nothing under 32 units (16 px at 1080p). Labels `#D8C39A`, values `#FFF6E4`. No levels, no "rank", no
"next at". Upgrades taken show as pips only (as on the War Belt).

**Skill tile = a small card.** Same build as `GMUIBuilderCards.MakeCard`, without the tag ribbon:
- Frame `M/Frame_Box_Medium_02`, 30-unit bar, Domain metal x 0.85, drop shadow. Cloth layers 1-5, 8, 9 in the
  skill's Domain colours; Form emblem behind the icon at 18%.
- Icon plate by Form (diamond, triangle, ring, shield), upgrade pips under it (5 diamonds of 22: taken = Accent,
  not taken = Edge with an Accent 40% outline).
- Name, label font, `#FFF6E4` (auto-size down, never wrap).
- Stat panel: Edge 78%, `GM_PanelRim` Accent 28%, up to 3 rows "label ... value" from `GMSkillStats.For`, rules between.
- Foot (Edge 90%, Accent 40% top rule): left the Domain icon and name in Accent; right the runes as up to three
  gold diamonds each followed by its name ("◆ Echo  ◆ Hungering"). No runes = nothing on the right (never "No runes yet").
- **Mastery or evolved = Legendary tile:** frame `M/Frame_Box_Large_06` in ember gold `#F2B040`, name `#FFE6A8`, a gold
  line under the name "Mastery: Grave Pulse" (36), and the card's glow at **half** strength (outer `#FF9A2E` 0.20-0.35,
  2.4 s). No embers, no crown, no sheen: this is a reference screen with up to six tiles, not a reward moment.
- Hover: tile lifts 6 units, Accent rim to 60%, and the matching War Belt socket brightens (and the reverse).
  A tooltip opens beside the tile (restyle `GMSkillTip`: Edge fill of the skill's Domain, `GM_PanelRim` in Accent,
  620 wide): name, the one-sentence `SkillView.effect`, **every** stat row, the Mastery sentence, runes. Kept on screen.
  Gamepad: d-pad moves the same focus.

**Passive** = Domain-coloured (umber when it has no Domain), pentagon plate (`Frame_Pentagon_01`).
**Keystone** = ember gold, always the last and largest item of the passives section, with the tag text colour `#FF6A3C`.

---

## 3. Layout A, "War Table": cards in rows (my pick)

Reading order top to bottom: what your points give, your skills as cards, your passives in plain words.

| Block | y | Content |
|---|---|---|
| YOUR DOMAIN POINTS | title 205, banners 260-450 | one banner per Domain **that has points**, equal widths filling 2640 with 30 gaps, never wider than 860 |
| (same) | 458-498 | one dim line for the rest: "No points yet: Frost, Ash, Blood" (34, `#8A7558`) |
| YOUR SKILLS | title 520, tiles 575-1225 | see below |
| YOUR PASSIVES | title 1250, chips 1305-1517 | see below |

**Domain banner** (190 high): Domain cloth (Body, Lit pool left, grain), `G/Box_01` hung-banner shape with a 2-unit
metal rule top and bottom. Left: Domain medallion 120. Then the number at 110 (`#FFF6E4`) with the Domain name above
it (40, Accent). Right, the plain line from `GameState.DomainStats`: "+12% damage, take 12% less damage" (38, two
lines at most). Under 600 wide (4 or more banners) the line moves under the number. Hover: "Each point: ..."
(`DomainStatEach`). No points anywhere: one recessed strip, "No Domain points yet. Take provinces to earn them."

**Skills, 4 to 6 owned:** 3 x 2 grid, tiles **860 x 310**, gaps 30 (rows 575-885 and 915-1225).
Left 250: icon plate 170 at (135, 120), pips at y 235. Right (x 270-830): name 54 at y 22-84;
`G/Line_Horizontal_02` 400 wide, Accent 75%, y 92; stat panel y 104-250, rows 46 (label 36, value 42); foot y 258-300 (34).
Unused slots: recessed socket (Edge `#0E0804` 80%, `GM_PanelRim` bronze 25%, `G/Sigil_Ring_Large_08` 10%, "Empty slot" 40 `#8A7558`).

**Skills, 1 to 3 owned (the start of every battle):** one row of tall tiles **860 x 650** (y 575-1225), left-aligned,
no empty sockets. Card layout: icon plate 220 at y 150, name 64 centred at y 280, divider, the `effect` sentence
(40, two lines, y 350-440), stat panel y 455-585, foot y 595-640. The sheet is never mostly empty.

**Passives:** chips in 4 columns of 637, gap 30. Each chip: pentagon icon 52, then the plain line
"All damage +20%" (36). 1-4 passives: one row of chips 110 high with the name on the first line and the effect on
the second. 5-12: rows of 64, gap 10, up to three rows. More than 12: the last chip reads "+3 more" and lists them on hover.
None: recessed strip, "No passives yet."
**Keystone:** takes the right-hand column for the full section height (637 x 212): ember-gold `Frame_Box_Large_06`
plaque, "KEYSTONE" tag text, the name at 54 `#FFE6A8`, its one sentence at 34. Passives then use three columns.

Strengths: closest to the cards, plain words everywhere, works with today's data. Weakness: no single list of hero totals.

---

## 4. Layout B, "Marshal's Ledger": stats left, skills right

A character sheet. Left column is the hero; right column is what he carries.

| Block | x | y | Content |
|---|---|---|---|
| YOUR STATS | 80-900 | title 205, panel 260-1030 | recessed panel (Edge 78%, `GM_PanelRim` bronze 28%), 10 rows of 76 |
| YOUR DOMAIN POINTS | 80-900 | title 1055, 1110-1500 | 3 x 2 medallions, cells 253 x 190 |
| YOUR SKILLS | 960-2720 | title 205, 260-1190 | 2 x 3 tiles |
| YOUR PASSIVES | 960-2720 | title 1215, 1270-1500 | icon strip |

**Stat row:** a 44 Domain icon where a Domain feeds the stat (Iron on Damage), label 40 left, value 46 right. A stat
still at its base value is drawn at 55%. Hover: where it comes from ("From 3 Iron points and Whetstone").
A value that changed since the battle began shows in `#58E0A0`. List in section 5.

**Domain medallion:** 120, the number in a badge, the name under it in Accent. No points = 45% alpha. Hover: what the
points give now, or "Each point: ...".

**Skills, 4 to 6:** 2 columns x 3 rows, tiles **865 x 290**, gap 30 (rows 260-550, 580-870, 900-1190); same inside as
A's small tile, 20 shorter (stat rows 42). Unused slots as recessed sockets.
**1 to 3:** one column of wide tiles **1760 x 290**: icon and pips, name, stat panel (x 300-1000), then the `effect`
sentence on the right (x 1040-1720, 38, three lines).

**Passives:** a strip of pentagon medallions 130 at a pitch of 160 (11 fit), Domain-coloured; under each its value
only ("+20%", 34). Hover: name and the plain line. **Keystone:** a 170 ember-gold medallion at the right end with its
name under it in `#FFE6A8`; hover gives the sentence.

Strengths: shows the hero getting stronger in one list; denser. Weaknesses: smaller tiles, passives need a hover to
read (less plain), and it needs new data from Core (section 5).

---

## 5. Hero stats (layout B only; A shows none beyond the Domain banners)

Ask Core for one ready-made list, `GameState.HeroStats` (`List<StatRow>`: label, now, optional `source` text and
`domain`), so the UI never recomputes. The UI reads it by name like the other round 17 additions; the harness fakes it.

| # | Label | Example | Where it is today |
|---|---|---|---|
| 1 | Life | 742 / 1100 | exists: `GameState.Hp`, `HpMax` |
| 2 | Damage | +12% | **new to expose:** `Stats.Damage` (Iron) plus passives |
| 3 | Damage taken | 12% less | **new to expose:** `Stats.DamageTaken` |
| 4 | Attack speed | +6% | **new to expose:** `Stats.AttackSpeed` (Blood) |
| 5 | Critical hit chance | 6% | **new to expose:** `Stats.Crit` (Hex) |
| 6 | Life steal | 4% of damage dealt | **new to expose:** `Stats.LifeSteal` |
| 7 | Area | +8% | **new to expose:** `Stats.Area` (Frost) |
| 8 | Projectile damage | +8% | **new to expose:** `Stats.ProjectileDamage` (Bone) |
| 9 | Extra projectiles | +1 | **new to expose:** `Stats.ExtraProjectiles` |
| 10 | Flasks | 2 of 3 | exists: `GameState.Flasks`, `FlasksMax` |

Added below only when not zero: Slow strength (`Stats.Slow`), Damage to cursed foes (`Stats.CurseDamage`), Critical
hit damage (when the Cruel Mark passive lands), Move speed (`Hero.moveSpeed`, only if something permanent changes it).
**Not shown: pickup range.** The game has no pickups or pickup radius; do not invent one.

**Needed from Core for either layout** (UI reads by name; harness fakes until they land):
- `SkillView.mastery` (string, the Mastery's name; "" = none) and `masteryEffect` (one sentence).
- Passives as views, not bare strings: name, line, domain, noDomain, icon. Bare `GameState.Passives` strings still work
  (umber chip, generic pentagon icon).
- Keystones as name + sentence (today only names through `GMPauseScreen.Keystones`).
- The lead to confirm whether runes are in the current game (`Build.RollOffers` cuts them when `Abilities.On`).
  If they are out, the rune part of the foot is simply never drawn.

---

## 6. Check shots (`docs/shots/round17c/`, 1920 x 1080, `a_` and `b_` for each layout)

Fake data through `GMUIFake` and `GMSkillStats.Fake`; reuse the round 17 harness names and numbers (Marshal's Cleave
Damage 65, Every 3rd swing, Reach 4 m, and so on). Anything new is placeholder test data and is marked so in the README.

1. `*_early.png`: 2 skills (Marshal's Cleave, Grave Spikes), Iron 1 point and nothing else, no passives, no runes.
   Checks the tall or wide tiles, the "No points yet" line and "No passives yet."
2. `*_mid.png`: 5 skills (the round 17 five: Cleave, Grave Spikes, Rime Lance, Hoarfrost Field, Crimson Aegis), one
   empty socket, points Iron 3 / Bone 2 / Hex 2, 3 passives ("All damage +20%", "Maximum life +12%", "The roll comes
   back 15% faster"), Cleave with the rune Echo.
3. `*_full.png`: 6 skills, Grave Circle with the Mastery **Grave Pulse** (Legendary tile, runes Hungering and
   Lingering), points in five Domains, 9 passives, keystone Bloodprice. Shot at the glow's peak.
4. `*_hover.png`: the full build with the pointer on Grave Circle (tooltip and the lit War Belt socket); for B also
   one with the pointer on a passive medallion and one on the Damage row.
5. `zoom_tile.png`: one Common and the Legendary tile at 200%, to judge frame, grain and text sharpness.
6. `before_after.png`: `round17/pause_your_skills.png` beside `a_full.png`.
7. `a_full_violet.png`: layout A's full build on a second ground for the owner to compare: night violet,
   Lit `#2E1A4A`, Body `#1C1030`, Edge `#0A0614`, same bronze frame.

Report to the lead: the smallest text size that ended up on screen, anything that read as flat, empty, grey or
cartoony in the render (say so rather than ship it), whether Bone tiles separate from the umber ground and Hex tiles
from the violet one, and frame time with the full build open.
