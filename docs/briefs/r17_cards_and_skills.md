# Round 17 brief: cards, skill numbers, a bigger card pool, real Grave Spikes

Creative brief (Fable, 2026-11-19) for Opus agents. Answers the owner's playtest notes 1, 3, 8, 11 and 12.
Sizes are in UI builder units as used in `GMUIBuilderBattle.BuildLevelUp` / `MakeCard` (the canvas looks like
3840x2160; check before trusting my arithmetic). Every number in section D is a first pass and untested.

Hard taste rules for everything below: serious dark fantasy; no grey, no washed-out colour; plain text that says what
you get now ("Damage 52 → 65"); never a rank or level number on a card; every picker has a plain title.

What I read: `GAME_LOOP.md`, `BuildData.cs`, `Abilities.cs`, `Build.cs` (card text), `GMCard.cs`,
`GMLevelUpScreen.cs`, `GMUIStyle.cs`, `GMUIBuilderBattle.cs` (level-up and card builder), `docs/shots/ui9/11c_levelup_cards.png`,
the `grave_spikes` parts of `GMFxBuild.cs` / `GMFxPreview.cs`. I did not open any mesh or sprite image except that one
shot, so every asset named here is picked by file name: look at it before using it.

---

## A. Card backgrounds by skill type (note 1)

**What is wrong now.** Cards are already washed with the Domain colour, but the wash is `colour x 0.62` at 55% over
indigo with a white blotch texture (`SPR_FX_DarkFantasy_GlowPatches_01`) on top. Result: three pastel cards with the
same blotches and the same ring watermark. In a real run the owner mostly holds one or two Domains, so every card
looks the same. A card must tell two things at a glance: **which Domain** and **what type of thing it is**.

**Shared changes (both options):**
- Remove `SPR_Mottle` (GlowPatches) from cards. It reads as camouflage and greys the colour.
- Background = `SPR_DarkFantasyMenus_Box_01` (sliced) tinted with a deep colour, then
  `SPR_DarkFantasyMenus_Gradient_Vertical_01` darkening the lower half, then `Menu_Gradient_Vignette_01` at
  `#080408` 70%. Text stays `#FFF6E4` / `#FFF3D6`; check contrast on every colour.
- Domain accent colours stay as in `GMUIStyle.DomainColor` (icon, glow, foot line).
- The kind tag "SKILL LEVEL" becomes **"UPGRADE"**; new tags **"MASTERY"** and **"PASSIVE"** (section D).

Deep Domain colours (top of card → bottom of card):

| Domain | Top | Bottom | Accent (unchanged) |
|---|---|---|---|
| Iron | `#1F3F6B` | `#0B1626` | `#6FA8E8` |
| Frost | `#0F5673` | `#06202E` | `#58C8FF` |
| Hex | `#44207A` | `#170A2E` | `#B46CFF` |
| Blood | `#7A1222` | `#2A060C` | `#F02C48` |
| Bone | `#6B5524` | `#261D0C` | `#ECDDA8` |
| Ash | `#7A360E` | `#2A1204` | `#FF8A2E` |

Bone is old-bone ochre on purpose: ivory darkened straight down turns grey.

### Option 1 (my pick): "Domain cloth, type emblem"
The **Domain** is the colour of the whole card. The **type of skill** (its Form) is a large emblem behind the icon and
the shape of the icon plate. The **card kind** is the top band.

- Background: the Domain's Top → Bottom gradient from the table, full strength (no white layers).
- Emblem (replaces the `Sigil_Ring_Large_04` watermark): centred behind the icon, about 760 units, tinted with the Domain
  accent at 14% alpha.

| Type (Form) | Emblem sprite | Icon plate |
|---|---|---|
| Strike | `SPR_DarkFantasyMenus_Greeble_Sword_01` | `Frame_Diamond_04` (as now) |
| Projectile | `SPR_DarkFantasyMenus_Icon_Arrow_01` (folder `Icons_DarkFantasyMenus`) | `Frame_Triangle_02` point up |
| Zone | `SPR_DarkFantasyMenus_Sigil_Ring_Large_05` | `Frame_Ring_03` |
| Ward | `SPR_DarkFantasyMenus_Shield_03_Background` | `Shield_02` |
| Passive (no Form) | `SPR_DarkFantasyMenus_Greeble_Curlicue_05` | `Frame_Pentagon_01` |

- Top band (kind): keep the solid ribbon, colours: NEW SKILL `#58E0A0`, UPGRADE `#F1E3C2`, MASTERY `#F2C25A`,
  RUNE `#6CD8FF`, PASSIVE `#C9A0FF`, EVOLUTION `#F2C25A` with a second gold rule under it, KEYSTONE `#FF6A3C`.
- Frame (`Frame_Box_Medium_01_Top/Bottom` + `Frame_Box_Large_05`): tint `#CACACA` as now; MASTERY, EVOLUTION and
  KEYSTONE get `#F2C25A` so the rare cards stand out.
- Passives with no Domain use a neutral deep umber `#4A3218 → #1C1208`, accent `#F2C25A`.

### Option 2: "Kind is the background"
The **card kind** is the colour of the whole card; the Domain shrinks to the icon plate, the glow and a coloured band
at the foot (the existing `Row_Domain`, filled with the Domain's Top colour at 90%).

| Kind | Top | Bottom |
|---|---|---|
| NEW SKILL | `#0F4A38` | `#061C16` |
| UPGRADE | `#4A3218` | `#1C1208` |
| MASTERY | `#6B4E0C` | `#261C04` |
| RUNE | `#123A66` | `#081626` |
| PASSIVE | `#3A1C52` | `#160A22` |
| EVOLUTION | `#6B4E0C` | `#261C04` + gold frame |
| KEYSTONE | `#6B1E0C` | `#260A04` |

Same emblem-by-Form and icon-plate rules as option 1. The legend line changes to "A card's colour shows what kind of
card it is; its foot shows the Domain."

### Render for the owner (he picks from images)
Add a harness method that renders each option as one PNG, **six cards in two rows** so every Domain and every kind is
on the sheet: Iron Strike upgrade, Frost Projectile new skill, Hex Zone mastery, Blood Ward upgrade, Bone Strike new
skill, a neutral passive. Use real names and the numbers from section C. Save to
`docs/shots/ui10/cards_option_1.png`, `cards_option_2.png`, and one in-context shot of each (three cards on the
level-up screen). Do not build either into the prefab until the owner picks.

Sprite folders: `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/` (frames, greebles, shields),
`.../Sprites/General/` (Box_01, gradients, sigil rings), `.../Sprites/Icons_DarkFantasyMenus/` (arrow, swords),
`Assets/Synty/InterfaceDarkFantasyHUD/Sprites/` (the `SPR_DarkFantasy_*` set used through `DF()`).

---

## B. Grave Spikes: actual spikes (note 3)

**What is wrong now.** `bone_burst` (GMFxBuild.cs ~line 611) is a glowing sign on the ground with stretched streaks of
light standing up from it. It is light, not matter. The owner wants solid spikes that come out of the ground.

**The effect, per hit point** (Core spawns one `bone_burst` per point, 4 to 8 points along a line, 2 m apart,
0.06 s apart, each hitting in a 1.7 m radius; the pooled effect lives 1.4 s, so everything must finish inside 1.4 s):

- **Shape:** one main spike 1.8 m tall and 0.35 m wide at the base, plus 3 side spikes 0.7 to 1.1 m tall leaning
  15 to 30 degrees outward, random yaw. The whole cluster rakes 12 degrees forward along the line. Spikes are faceted
  (5 or 6 sides), slightly curved like a tusk or rib tip, never a smooth cone. Footprint about 1.4 m wide so it matches
  the hit radius without hiding the horde.
- **Material:** solid, lit, opaque (URP Lit or the Synty atlas material; **not** additive, no transparency). Old bone:
  tip `#E6D7A8`, body `#C2AD78`, root stained dark earth `#5A4526`. No grey, no white glow. A faint warm emission
  (`#ECDDA8` at 0.3) for the first 0.15 s only, so the burst reads in dark provinces, then none.
- **Timing:**

| Time | What happens |
|---|---|
| 0.00 s | Ground cracks: a dark radial crack decal 1.6 m wide, a low ring of dust, 8 to 12 dirt clods thrown up 0.5 to 1 m. Damage lands here (already so in Core). |
| 0.00–0.09 s | Spikes shoot up from below ground to 112% height. Side spikes start 0.03 s after the main one. |
| 0.09–0.16 s | Settle to 100%. |
| 0.16–0.70 s | Hold. Nothing glows, nothing spins. |
| 0.70–1.05 s | Sink straight down, slow start and fast end, with a few crumbs of dirt. |
| 1.05–1.35 s | Crack decal and dust fade out. |

- **Hit read:** every foe hit gets 6 to 10 small bone chips flying off it and the existing knock-back; the Brittle mark
  appears on it. No screen shake for the auto-cast; the small existing shake only on the roll version.
- **Stronger versions** (Core already asks for `bone_burst`, `bone_burst_t2`, `bone_burst_t3` through `FxPool.FxKey`,
  so keep those names): t2 = 5 spikes, main 2.2 m; t3 = 7 spikes, main 2.6 m, with a ring of six 0.5 m teeth round the
  base. More and bigger matter, not more brightness.
- **Also uses these spikes:** the Bone 9 Dominion ring (Charnel Crown) and `lord_spikes`: swap their streaks for the
  same meshes in the same pass.
- **Build it as** a mesh particle system (`Mode.Mesh` already exists in GMFxBuild) with size over lifetime doing the
  rise, hold and sink, pivot at the spike's base. Worst case is two lines of 8 points at t3, about 110 spike meshes for
  one second: check the frame time in the 110-crowd autotest.
- **Sound cue (to add later):** a low earth thump with a dry bone crack on top and a gravel scatter tail, 0.35 s,
  pitch varied by 8% per point, at most 3 voices per line so a line sounds like a fast rattle, not a roar. The sink is a
  quiet gravel slide.

**Meshes to try, in order** (picked by name; open each and check size, base pivot, triangle count, and that it has no
skulls or bodies on it):
1. `Assets/Synty/PolygonDungeonRealms/Models/SM_Prop_Hell_Spike_01.fbx` (single) and
   `SM_Env_Hell_Spikes_01.fbx` … `_06.fbx` (clusters). Likely rock coloured: re-material to bone.
2. `Assets/Synty/PolygonDungeonRealms/Models/SM_Env_Bone_Rib_01.fbx` … `_06.fbx`: curved ribs, the best "bone" read;
   stand them upright, tips up.
3. `Assets/Synty/PolygonDarkFortress/Models/SM_Env_Thorns_01.fbx` … `_07.fbx`: thorn shapes for the small side spikes.

Do not use `SM_Prop_Corpse_Spike_*`, `SM_Prop_Head_Spike_*`, `SM_Prop_Hell_Spike_Skull_*` (bodies and heads on them),
`SM_Bld_Railing_Spikes_*` (an iron fence), or `Hovl Studio/.../IceSpikes2.fbx` (ice, reads as Frost).
**If none fit:** GMFxBuild already builds a 5-sided lathe spike (`M_Spike`, line 138). Make a bone version: 6 sides,
height 1, base radius 0.1, a slight bend in the top third, two notch rings, vertex colour dark at the root.

**Show the owner:** stills at 0.1 s, 0.4 s and 0.9 s from the normal high battle camera, with a crowd, in a dark and a
bright province, plus one clip, in `docs/shots/round17/spikes/`. Put the old effect beside it.

---

## C. Numbers on skills (note 12)

**Rule:** every number on a card or in the skill list is computed by Core from the same code that deals the hit, with
the hero's current Domain points and upgrades. Nothing is typed by hand in the UI. Warning: `SkillDef.cooldown` in
`BuildData.cs` is stale (Bulwark says 12, the game uses 8; Hoarfrost says 9, the game uses 6; Marrow Shards says 3.5,
the game uses 1) and several `line` texts carry typed numbers. Take numbers out of the `line` texts.

**Stat rows a skill can have** (show at most 3 on a card, in this order of priority):

| Row | Example | Used by |
|---|---|---|
| Damage | `Damage 52` (per hit; zones show `Damage 10 each second`) | all |
| How often | `Every 2.5 s`, `Every 3rd swing`, `Every 12 kills`, `Recharges in 8 s` | all |
| Count | `Lances 1`, `Spikes 4`, `Shards 1`, `Pierces 3`, `Charges 1`, `Curse jumps to 1` | lance, spikes, shards, bulwark, witchmark |
| Area | `Reach 3.6 m`, `Radius 4 m`, `Line 8 m` | cleave, zones, wards, harvest, spikes |
| Lasts | `Lasts 4 s` | hoarfrost |
| Shield | `Shield 20% of your life` | aegis |
| Heal | `Heals 1.2% per foe hit` | harvest |

Format: damage as whole numbers; seconds and metres with up to 2 decimals, trailing zeros dropped; the arrow is `→`.
On an upgrade the new value is green `#58E0A0`, the old value is `#B9A88C`.

**Card layout.** Title = the skill's name. Subtitle = what the card is in two or three words ("New skill", "More
damage", "Wider", "Faster", "Rune for Rime Lance"). Then one short sentence (max 2 lines), then the stat rows, then the
Domain foot. To fit, the card grows from 1000x1160 to 1000x1320 and moves up 80 (centre y −100); the sentence box
shrinks to 130 high; the stat block is 3 rows of 62 with font 50, label left and value right inside a 700-wide column,
with a thin brass rule above it.

- **New skill card:** sentence + up to 3 rows of what it does right now.
- **Upgrade card:** only the rows that change, as `old → new`. No sentence unless the upgrade adds a behaviour.
- **Mastery, rune, evolution, keystone:** sentence first; add rows if the card has numbers.
- **Passive:** one row, `old → new` ("All damage +10% → +20%").

**Example cards** (hero base hit 20, no Domain points; the game shows live values):

| Tag | Title / subtitle | Sentence | Rows |
|---|---|---|---|
| NEW SKILL | Grave Spikes / New skill | Bone spikes erupt in a line at the thickest crowd, and on every roll. Foes hit turn Brittle. | Damage 21 · Spikes 4 · Every 5 s |
| UPGRADE | Marshal's Cleave / More damage | (none) | Damage 52 → 65 |
| UPGRADE | Rime Lance / Faster | (none) | Every 2.5 s → 2.25 s |
| MASTERY | Grave Circle / Grave Pulse | Every 5 s the circle bursts outward and staggers everything it reaches. | Pulse damage 20 · Radius 4.5 m · Every 5 s |
| NEW SKILL | Hoarfrost Field / New skill | Frost settles on the thickest crowd, hurting and Chilling. | Damage 11 each second · Radius 4 m · Every 6 s, lasts 4 s |

(Core: confirm how often a zone ticks so "each second" is true; if it ticks faster, show the per-second sum.)

**Where the player sees current numbers during a run:**
1. **Pause screen, new block "YOUR SKILLS"** under the Domain points: one row per owned skill: icon, name, then all
   its stat rows on one line ("Damage 65 · Every 3rd swing · Reach 4 m"), then its runes by name. Below it
   "YOUR PASSIVES": one line each ("All damage +20%").
2. **Hover on a War Belt socket while paused or on the level-up screen:** the same rows in a small panel above the
   socket, titled with the skill's name. No tooltips while fighting (the mouse aims).
3. **Level-up screen:** the War Belt stays visible and hoverable under the cards, so the player can check what they
   own before choosing.

---

## D. A bigger card pool (notes 8 and 12)

**Now:** each skill has one "SKILL LEVEL" card taken 4 times (+25% damage, faster, plus a fixed bonus at some levels).
With Iron and one more Domain that is 4 skills, 16 level cards, a few runes. Every battle starts at level 1, so after
two maps the player has seen everything.

**Change:** replace the single level track with **named upgrade cards per skill**, each with its own cap, plus one
**Mastery** card per skill and a set of **Passive** cards. A skill goes from 4 possible cards to 11–15.

**Keep the power spike the owner loved** (note 8: the fourth pick made everything near him die; that is Grave Circle's
pulse at level 4):
- A skill's **Mastery** card can only be offered once that skill has **3 upgrades** of any kind, and then with weight 4
  (upgrades are 1.6), so it is very likely to be the 4th pick. The tag is MASTERY, the frame is gold.
- Mastery is the moment the skill changes what it does. Existing fixed-level bonuses move here unchanged.
- Some skills keep a second, later one (**Capstone**, same MASTERY tag) after 6 upgrades: these are today's level-5 bonuses.

**Rules for Core:**
- Upgrade steps are added on the base value, not multiplied together (as today: damage = base x (1 + 0.25 x steps)).
- "Skill level" for HUD pips and effect tiers = 1 + upgrades taken, capped at 5; taking the Mastery forces at least tier 2.
- Offer weights: upgrade 1.6 (as SKILL LEVEL now), Mastery 4, Capstone 3, passive 1.0, new skill as now.
- Never offer two cards for the same skill track in one hand. At most one passive per hand until level 4.
- Subtitle words by track: Damage "More damage", Area "Wider" / "Longer reach", Speed "Faster", Count "One more",
  Lasts "Lasts longer".

### Upgrade cards per skill (step value, and how many times it can be taken)
"new" = behaviour that does not exist in `Abilities.cs` yet. Base values are today's level-1 values.

| Skill | Damage | Area | Speed | Count / other | Mastery (after 3 upgrades) | Capstone (after 6) |
|---|---|---|---|---|---|---|
| Marshal's Cleave (Iron) | +25% x4 | Reach +0.4 m and arc +16° x3 (base 3.6 m, 178°) | none | Throws foes 1 m further x2 (new) | **Shockwave:** the cleave sends a shockwave 3.2 m ahead for 60% damage | Every 2nd swing cleaves (was every 3rd) |
| Bulwark (Iron) | +25% x4 (burst) | Burst radius +0.35 m x3 (base 3.5 m) | Recharge −12% x3 (8 → 7.04 → 6.08 → 5.12 s) | none | **Second Ward:** holds 2 charges | none |
| Rime Lance (Frost) | +25% x4 | none | −10% x3 (2.5 → 2.25 → 2.0 → 1.75 s) | Pierces +1 x3 (base 3) | **Twin Lance:** two lances at once | (its Evolution, Winter's Spear) |
| Hoarfrost Field (Frost) | +25% x4 | Radius +0.4 m x3 (base 4 m) | −10% x3 (6 → 5.4 → 4.8 → 4.2 s) | Lasts +0.5 s x3 (base 4 s) | **Deep Frost (new):** a foe that stays in the field 2 s is Frozen | none |
| Witchmark (Hex) | +25% x4 | none | −10% x3 (3 → 2.7 → 2.4 → 2.1 s) | Curse jumps to +1 foe x2 (base 1) | **Second Mark (new):** each cast fires a second bolt at another foe | none |
| Grave Circle (Hex) | +25% x4 | Radius +0.36 m x3 (base 3 m) | Pulse −1 s x2 (5 → 4 → 3 s; only offered after the Mastery) | none | **Grave Pulse:** every 5 s the circle bursts 1.5 m past its edge for double damage, staggering and Cursing (today's level 4, unchanged) | none |
| Red Harvest (Blood) | +25% x4 | Radius +0.35 m x3 (base 3.5 m) | 2 fewer kills x3 (12 → 10 → 8 → 6) | Heals +0.3% per foe hit x2 (base 1.2%, cap stays 12%) | **Blood Tide (new):** foes within 7 m are dragged to you before the spin lands | none |
| Crimson Aegis (Blood) | +25% x4 (burst) | Burst radius +0.4 m x3 (base 4 m) | none | Shield +5% of your life x3 (base 20%) | **Seeping Shield (new):** while the shield holds any blood, foes within 3 m Bleed each second | none |
| Grave Spikes (Bone) | +25% x4 | Each spike's radius +0.15 m x3 (base 1.7 m) | −10% x3 (5 → 4.5 → 4.0 → 3.5 s) | +1 spike, line 2 m longer x3 (base 4 spikes, 8 m) | **Forked Grave:** two lines in a V (today's level 5, moved earlier) | **Standing Graves (new):** spikes stay up 2 s and foes cannot pass them |
| Marrow Shards (Bone) | +25% x4 | none | −10% x3 (1 → 0.9 → 0.8 → 0.7 s) | +1 shard x4 (base 1) | **Bone Storm (new):** every 3rd cast is a full ring of 8 shards | none |

Note: today's speed steps are 0.9 to the power of the level; the table uses flat −10% of base per step so the card can
show clean numbers. Standing Graves needs the section B spikes to hold for 2 s and block movement: do it last, and drop
it if blocking breaks the horde's pathing.

### New passive cards (kind `Passive`, tag PASSIVE)
A Domain passive is offered only if the player has at least 1 point in that Domain. Card row shows `old → new`.

| Passive | Domain | Each pick | Times |
|---|---|---|---|
| Whetstone | Iron | All damage +10% | 5 |
| Tempered Plate | Iron | Damage taken −6% | 5 |
| Long Winter's Reach | Frost | Area of all skills +8% | 5 |
| Biting Cold | Frost | Chill slows 10% more and lasts 1 s longer | 3 |
| Keen Eye | Hex | Critical hit chance +5% | 5 |
| Cruel Mark | Hex | Critical hits deal +25% damage | 4 |
| Leech | Blood | Life steal +1% | 5 |
| Fervour | Blood | Attack speed +6% | 5 |
| Splinters | Bone | +1 projectile on every projectile skill | 2 |
| Marrow | Bone | Projectile damage +10% | 5 |
| Fragile Dead | Bone | Brittle foes take a further 5% damage | 3 |
| Vigour | none | Maximum life +12%, and heals that much | 5 |
| Fleet | none | Move speed +6% | 4 |
| Quick Hands | none | All skills come back 5% faster | 4 |
| Second Wind | none | +1 flask charge | 2 |
| Quickstep | none | The roll comes back 15% faster | 3 |

Sixteen passives, 65 picks. These stack on top of Domain points using the same stat hooks in `Stats.cs`
(for example Whetstone adds to `Stats.Damage`). Passives reset each battle like everything else on cards.

**Pool size after this round:** per skill 4 → 11–15 cards; plus 16 passives. With Iron and one more Domain (4 skills)
the player draws from about 50 skill cards, 12 rune cards and 9–11 passives, instead of 16 + runes.

**Check after building:** run the autotest with plans "strike", "blood" and "random" and report the kill time and
survival against round 16. The damage ceiling per skill is the same as today's level 5 (x2.0); the added power is in
area, speed, count and passives, so watch Whetstone + Quick Hands stacking first.

---

## E. Level-up header fix (note 11)

**What is wrong now** (`BuildLevelUp`, shot `11c_levelup_cards.png`): the "LEVEL UP" caption is placed at y −44 and
the Synty level diamond at y −450 scaled 1.2, positioned independently, so the caption sits on the diamond's top
point. The number is Synty's own `Label_PlayerLevel` with its original rect, so with the new font it sits high and
slightly off to one side.

**Layout:** one `Header` group anchored top-centre, everything inside positioned relative to it, top to bottom:

| Element | Position (y from the top of the screen) | Size | Notes |
|---|---|---|---|
| Caption "LEVEL UP" | centre at −70 | 900 x 60, font 54, gold `#F2C25A`, letter spacing 14 | TMP adds the spacing after the last letter too: shift the label right by half of one spacing (7) so the word is truly centred |
| Gap | 30 clear units between the caption's bottom and the diamond's top point | | never overlap, at any level number |
| Level diamond | centre at −240 | 220 x 220 on screen (set the scale so its drawn art is that size; do not guess from the prefab's rect) | the caption is centred on the diamond's centre line |
| Level number | parented to the diamond art, stretched to its rect, zero margins | font 96, auto-size down to 64 for three digits | alignment Center + Middle, letter spacing 0, no word wrap, pivot 0.5/0.5, rect offsets all 0 |

- Centre the number by its **drawn glyph bounds**, not its line box: after setting the text, read `textBounds` and
  nudge so the bounds' centre is within 4 units of the diamond's centre, both ways. Digits in this font sit above the
  line-box centre, which is why "14" looks high now. Do it in code so it holds for 1, 9, 14 and 100.
- With the cards moved up (section C) their top edge is near y −520, the diamond's bottom point is at −350: 170 clear.
- Harness: shoot the header at levels 2, 14 and 100 with a 1-unit centre cross drawn over the diamond (debug only) and
  save to `docs/shots/ui10/header_level_*.png`.

---

## Who does what

**Core (skill data and numbers from gameplay)**
- One function that returns a skill's stat rows (label, value, unit) now and after a given card; fill
  `CardView.stats` and `SkillView.stats` from it. Remove typed numbers from `SkillDef.line`; fix or delete the stale
  `SkillDef.cooldown`.
- Replace the single level with upgrade tracks, Mastery and Capstone per the D table; offer rules and weights; skill
  tier = 1 + upgrades (max 5).
- New `CardKind.Passive` and `CardKind.Mastery` (or a flag), the 16 passives wired into `Stats.cs`, a list of owned
  passives on the contract for the pause screen.
- The "new" behaviours in D (Deep Frost, Second Mark, Blood Tide, Seeping Shield, Bone Storm, Standing Graves, cleave
  knock-back). Autotest report against round 16.
- Card subtitles per section C (no "Level 5 of 5").

**UI (cards, header, pause stats)**
- Two card background option sheets rendered for the owner (section A); build the chosen one after he picks.
- Taller card with stat rows, old → new colouring, new tags UPGRADE / MASTERY / PASSIVE and their legend lines.
- Header fix (section E) with the three check shots.
- Pause screen "YOUR SKILLS" and "YOUR PASSIVES"; hover panel on War Belt sockets while paused or levelling up.

**VFX (spikes)**
- New solid-mesh `bone_burst`, `bone_burst_t2`, `bone_burst_t3` (same names), and the same spikes in the Charnel Crown
  ring and `lord_spikes`; stills and a clip for the owner; frame-time check at 110 alive.
- Later: the sound cue, and the 2 s standing version if Core builds Standing Graves.

**Owner decisions needed:** card background option 1 or 2 (from the renders); yes or no on the spikes stills.
