# Round 17 addendum: cards v2 (border, texture, rarity)

Owner picked **Option 1 (Domain colour)** from `docs/shots/round17/cards_option1*.png`, with four complaints: the
border, the cards feel empty, the colours are bland and flat, and powerful cards need to stand out.
This replaces section A's frame, fill and "gold frame on Mastery" rules. Everything else in A stays (Form emblem
behind the icon, icon plate by Form, tags, Domain foot, plain text, no rank teasers).

Set `GMCard.BackgroundOption` default to 1 and delete option 0 and 2 code. UI only; no gameplay change.
All animation on cards runs on **unscaled time** (the game is paused on the level-up screen).

Sprite roots: `M/` = `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_`,
`G/` = `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/General/SPR_DarkFantasyMenus_`,
`FX/` = `Assets/Synty/InterfaceDarkFantasyMenus/Sprites/FX/SPR_DarkFantasyMenus_FX_`.

---

## 1. Border

Drop `Frame_Box_Large_05` + `Frame_Box_Medium_01_Top/Bottom` (the thorned rails read as bamboo, and the olive gold
fights every Domain colour). I looked at all 17 box frames; three are right for a card:

| Sprite | Look | Slice border | Use |
|---|---|---|---|
| `M/Frame_Box_Medium_02.png` | heavy bevelled plate, flared corners, no spikes | 180 | base frame |
| `M/Frame_Box_Large_04.png` | iron bar with a four-point star at each corner | 440 | Rare (variant A) |
| `M/Frame_Box_Large_06.png` | dark iron, gem studs, hooked blade corners | 450 | Legendary (variant A) |

Rejected: `Large_01`/`Large_03` (thorns again), `Large_13` (lattice, too busy), `Medium_04` (bones, cartoony),
`Medium_05` (side spikes collide with the next card).

Draw them sliced with `pixelsPerUnitMultiplier` set so the bar is about **46 units** wide on the 1000-wide card
(the current frame is about 70: too fat). Corner pieces may overhang the card by up to 40 units.

**Metal per Domain** (frame tint; the sprites are neutral iron with a red underlight, so a tint reads as metal):

| Domain | Metal | Tint |
|---|---|---|
| Iron | blued steel | `#8FA6C8` |
| Frost | frost silver | `#BFE4F2` |
| Hex | violet bronze | `#A884C4` |
| Blood | dark red gold | `#C8683C` |
| Bone | ivory | `#E8D9AC` |
| Ash (if in the build) | scorched copper | `#D08A4A` |
| No Domain | umber bronze | `#B8905A` |

Behind the frame add its own `_Background` sprite (same name + `_Background`) in `#05030A` 85% as a drop shadow,
offset 0 / −10, so the card lifts off the battle.

---

## 2. Texture and fill

New colours, deeper and more saturated than round 17. **Lit** is the centre of the card behind the icon,
**Body** the main cloth, **Edge** the corners and the stat panel. Accent is unchanged (`GMUIStyle.DomainColor`).

| Domain | Lit | Body | Edge | Accent |
|---|---|---|---|---|
| Iron | `#2E62B8` | `#173A7A` | `#081430` | `#6FA8E8` |
| Frost | `#1489AA` | `#0A566E` | `#031E2A` | `#58C8FF` |
| Hex | `#6A2CC0` | `#42188A` | `#160632` | `#B46CFF` |
| Blood | `#B01830` | `#7A0E20` | `#2A0408` | `#F02C48` |
| Bone | `#A07C22` | `#6E5416` | `#241A06` | `#ECDDA8` |
| Ash | `#B4521A` | `#7A340C` | `#2A1004` | `#FF8A2E` |
| No Domain | `#6E4A1E` | `#4A3014` | `#1A1006` | `#F2C25A` |

Layers, bottom to top, all clipped to the frame's inner opening (reuse `GMUIMasks` to cut the mask from the frame):

| # | Layer | Source | Colour and opacity |
|---|---|---|---|
| 1 | Body | `G/Box_01.png` | Body, 100% |
| 2 | Lit pool | `G/Gradient_Outwards_Solid_01.png` (if it does not read as a soft radial, use `FX/Glow_01.png`), 1300 wide, centred on the icon | Lit, 85% |
| 3 | Lower fall-off | `G/Gradient_Vertical_01.png`, dark end down | Edge, 70% |
| 4 | **Cloth grain** | new generated `Assets/Gravemarch/UI/Art/Cards/GM_CardGrain.png` (below), Image type Tiled, material on `SyntyStudios_UI_Multiply` | white, 100% (the texture carries the strength) |
| 5 | **Wear** | new generated `GM_CardWear.png` (below), additive (`SyntyStudios_UI_Additive`) | Accent, 7% |
| 6 | Form emblem | as round 17 (behind the icon, 760 units) | Accent, 14% → **18%** |
| 7 | **Domain watermark** | sigil from the table below, 900 units, centred on the lower half (centre 300 below the card centre), rotated 0 | Accent, 9% |
| 8 | Vignette | `G/Menu_Gradient_Vignette_01.png` | Edge (not black: black greys it), 85% |
| 9 | Edge burn | `M/Frame_Box_Medium_02_Background.png` sliced, inset 0 | `#05030A`, 45% |
| 10 | Corner brackets | `M/Frame_Brackets_02.png` sliced (four corner pieces; set its border if 0), inset 34 from the frame's inner edge | frame metal tint, 55% |

**Generated textures** (one editor method `GMUIBuilder.MakeCardTextures`, no outside assets, both 512 x 512, tileable):
- `GM_CardGrain`: 4-octave value noise (cell 6 px) multiplied by a woven pattern (1 px lines every 3 px, both
  directions, ±6%) and a few soft dark blotches (cell 120 px). Output brightness **0.62 to 1.0**, mean about 0.85,
  greyscale. It must read as worn dyed cloth at 1080p; if it reads as TV static, raise the cell size.
- `GM_CardWear`: black with 60 to 80 thin, short, mostly diagonal scratches and a little speckle, peak alpha 100%.
Do not use the Hovl or AllIn1 noise textures (cloudy, they bring back the round 16 mottle).

**Domain watermark sigils** (all in `G/`):

| Domain | Sprite |
|---|---|
| Iron | `Sigil_Diamond_Medium_03.png` (crossed bars) |
| Frost | `Sigil_Diamond_Medium_02.png` (barbed diamond) |
| Hex | `Sigil_Box_Medium_01.png` (horned eye) |
| Blood | `Sigil_Box_Medium_02.png` (whorl) |
| Bone | `Sigil_Triangle_Medium_01.png` (skull) |
| Ash | `Sigil_Diamond_Medium_01.png` |
| No Domain | `Sigil_Ring_Large_08.png` |

**Divider** between the name block and the rest: `G/Line_Horizontal_02.png` (diamond ends), 640 wide, Accent 75%,
replacing the hairline. One only; the second hairline above the stats goes (the panel does that job).

**Stat panel** (fills the empty bottom half): from 24 under the sentence (or under the divider when there is no
sentence) down to 20 above the Domain foot, inset 48 left and right. Always drawn, at that full height.
- Fill `G/Box_01.png`, Edge colour 78%. Rim `G/Frame_Box_Small_02.png` sliced, Accent 28%.
- 3 rows: as now, spread evenly over the panel height, a 1 px Accent 12% rule between rows.
- 2 rows: same, label 30 pt and value 38 pt.
- **1 row** (most upgrades and passives): "hero number" layout: label centred on top (28 pt, `#B9A88C`), the value
  centred below at **72 pt** (`52 → 65`, old `#B9A88C`, new `#58E0A0`). No empty panel, ever.
- Domain foot: fill Edge 90% with a 2 px Accent 40% top rule, so it joins the panel instead of floating.

Text colours unchanged (`#FFF6E4` / `#FFF3D6`); re-check contrast on Bone and Frost Lit.

---

## 3. Rarity tiers

Core adds `CardView.rarity` (0 Common, 1 Rare, 2 Legendary). Until it lands the UI derives it from the kind
(Mastery, Evolution, Keystone = 2; Rune = 1; all else 0). No rarity word is printed on the card: the kind tag
already says what it is.

**Which cards**
- **Common:** Damage / Area / Speed / Lasts upgrades, new skills, all passives not listed below.
- **Rare** (they change a count or a rule, not a percentage): every **Rune** card; the Count-column upgrades in
  section D (Rime Lance pierces +1, Witchmark jumps +1, Grave Spikes +1 spike, Marrow Shards +1 shard, Marshal's
  Cleave throw, Crimson Aegis shield +5%, Red Harvest heal); passives **Splinters** and **Second Wind**.
- **Legendary:** Mastery, Capstone, Evolution, Keystone.

| | Common | Rare | Legendary |
|---|---|---|---|
| Frame (variant A) | `Frame_Box_Medium_02`, Domain metal x 0.85 | `Frame_Box_Large_04`, Domain metal full | `Frame_Box_Large_06`, **ember gold `#F2B040`** on every Domain |
| Frame extras | none | 2 px inner rule, Accent 60% | inner rule `#FFE9B8` 80%; crown `M/Greeble_Curlicue_10.png` (spiked arch, 420 wide) top centre behind the banner; `M/Greeble_Curlicue_09.png` (360 wide) centred under the foot; both ember gold |
| Glow behind card | none | `FX/Glow_01.png` stretched 40 beyond the frame, Accent, alpha 0.22 ↔ 0.38, **3.2 s** sine | two layers: outer 120 beyond the frame `#FF9A2E`, alpha 0.40 ↔ 0.70, **2.4 s**; inner 30 beyond `#FFF1D0` (bone-white), alpha 0.35 ↔ 0.55, same phase |
| Shimmer | none | none | sheen `FX/Gem_Sheen_01.png` sweeps the frame corner to corner in 0.6 s every 4 s, `#FFE9B8` 35%, additive |
| Particles | none | none | 12 embers (`FX/Glow_Dot_01.png`, 6 to 12 units) rising from the bottom and side edges at 50 to 80 units/s, life 2.5 s, `#FFC060` → `#FF5A1E` → clear; UI images in a pooled script, no ParticleSystem, never over the text block |
| Banner | dark: ribbon fill `#140C12` 92%, tag text and a 2 px lower rule in the kind colour | solid: ribbon in the kind colour, text `#1A1014` (as now) | 20% wider, vertical gradient `#FFD98A` → `#E0861C`, text `#2A1404`, flanked by `M/Greeble_Curlicue_21.png` (left) and `_22.png` (right) in ember gold |
| Name colour | `#FFF6E4` | `#FFF6E4` | `#FFE6A8` |
| Fill | section 2 | section 2, Lit pool 85% → 100% | section 2, plus a second Lit pool in `#FF9A2E` at 16% low on the card (fire-light from below) |
| On reveal | fade in as now | fade in as now | 0.35 s: scale 1.05 → 1.0 and a white-gold flash at 40% fading out |
| Sound (later) | soft parchment tick | a single low bell | deep bell with an ember crackle tail; nothing shrill |

Rules: at most the glow and embers may leave the card rect; nothing overlaps a neighbour's text. Keystone keeps its
`#FF6A3C` tag text colour inside the gold banner rule line so it differs from Mastery. Hover and selected states keep
working on top (selected = existing highlight; do not reuse the Legendary glow for selection). No rainbow, no
spinning rays, no bouncing.

---

## 4. Two variants to render (owner picks)

The open question is how loud the frame should be.

- **Variant A, "frame grows with rarity" (my pick):** three frame shapes as in the table: plate, star corners,
  studded with hooked corners. A Legendary is a different silhouette.
- **Variant B, "one frame, rarity is metal and fire":** every card uses `Frame_Box_Medium_02`. Rare = Domain metal
  full + inner rule + glow. Legendary = ember gold + crown, foot piece, glows, sheen, embers. Calmer and more uniform.

Same in both: everything in section 2, the metal table, the banners, glows, embers, texts and layout.
Switch with one static (`GMCard.FrameVariant`); delete the loser after the pick.

---

## 5. Checks to shoot (`docs/shots/round17b/`, per variant: `a_` and `b_`)

1. `*_levelup_tiers.png`: the real level-up screen, 1920 x 1080, three cards: **Common** (Marshal's Cleave, More
   damage, one row: checks the hero-number panel), **Rare** (Grave Spikes, One more), **Legendary** (Grave Circle,
   Grave Pulse mastery). Shot at the glow's peak.
2. `*_levelup_tiers_low.png`: same at the glow's lowest point, so the pulse range is visible in stills.
3. `*_domains_sheet.png`: Common cards for Iron, Frost, Hex, Blood, Bone and the no-Domain passive, two rows.
4. `*_legendary_sheet.png`: one Legendary per Domain (five), to check ember gold sits well on every colour,
   Bone above all (gold on ochre is the risk; if it merges, switch Bone's Legendary inner glow to `#FFF1D0` only).
5. `zoom_texture.png`: one card at 200%, to judge grain, wear, watermark and the stat panel.
6. `before_after.png`: round 17 option 1 beside variant A.

Report to the lead: any sprite that needed its slice border changed, whether `Gradient_Outwards_Solid_01` worked,
frame time with three Legendaries on screen, and anything that looked cartoony in the render (say so rather than ship it).
