# GRAVEMARCH: Creative Brief (proof of concept)

_Written 2026-11-16 by the creative director (Fable) for the engineer (Opus). Scope: the look of the
POC only: one Pale Court province battlefield, the in-run HUD and the menus. Buildable detail is in
`UI_SPEC.md` and `MAP_SPEC.md`; the owner's summary is `README_CREATIVE.md`._

Sources: the Gravemarch hub (`Game-development-wiki/games/gravemarch/Gravemarch.md`), concepts v3
sections 2.1 to 2.5, `RuneTest.cs`, Karrowfell's `UI.cs` / `UIMenus.cs`, the Synty catalogues in
`docs/synty_catalog/`, and the extracted Synty UI sprites, which I looked at as contact sheets.

Everything here is a proposal for the owner to accept or change. Place names (Cold Harrow, the Lich
Gate) are new and are mine; nothing else in the fiction is invented.

---

## 1. The one idea

**A marshal's campaign, not a necromancer's lair.** The player is a commander taking land. So the
game looks like a cold field at first light with an army coming out of the fog, and the interface
looks like a commander's muster roll: flat ink, thin iron rules, plain words, hard numbers.

Three consequences:

1. **Warm behind you, cold ahead.** What you hold is lit by tallow and brass. What the enemy holds is
   lit by pale wightfire. On the battlefield the south (your side) has warm torches and the north
   (their gate) has cold fires. In the interface, brass means "yours".
2. **The horde is the spectacle.** The ground is plain and the props are low, so three hundred
   skeletons read as a mass. The interface stays at the edges and stays quiet.
3. **Words before colour.** Every colour-coded thing also has an icon and a written name. This is the
   fix for the owner's playtest note about the level-up cards.

Taste limits (the owner's hard rules): serious and grounded, never kid-like or candy; restrained
juice; the player should feel overpowered through what happens to the horde, not through UI fireworks.

---

## 2. Palette

### 2.1 Pale Court land (the POC battlefield)

A graveyard field under a high overcast just before dawn, with a dusting of frost. Cold, grey-blue,
low saturation. **No green fog and no giant moon** (those are the signature of Synty's sample art).

| Role | Hex | Use |
|---|---|---|
| Sky zenith | `#2C3440` | Top of the sky gradient |
| Sky horizon band | `#8C99A6` | Pale band behind the gate; the brightest large area in frame |
| Fog | `#6C7A88` | Distance fog and ground mist |
| Frosted dead grass | `#5C6660` | Main ground |
| Grave soil | `#3B3632` | Grave plots, churned ground |
| Mud road | `#46403A` | South road and north causeway |
| Wet stone | `#5E646B` | Walls, tombs, statues |
| Dark stone | `#33383E` | Stone in shadow, gate interior |
| Dead wood | `#40372F` | Trees, gallows, fence posts |
| Frost highlight | `#C9D3DA` | Top faces of stones and tombs (from the light, not painted) |
| Bone (enemy bodies) | `#D5CDB8` | Skeletons; must stay the lightest thing on the ground |
| Wightfire (Pale Court emissive) | `#9FD3E6`, core `#E6F7FF` | Enemy eyes, the gate's braziers, grave-burst spawn light. Enemy side only |
| Tallow (player-side fire) | `#E0A050`, core `#FFE2B0` | South torches, the banner brazier. Player side only |
| Banner red (the marshal's colours) | `#8E2A22` | Hero banner cloth only; dark and low in saturation |

Rule: outside the two fires and the banner, nothing in the environment is above about 30%
saturation.

### 2.2 Cinder land (for later; not built in the POC)

Scorched ground under a low sulphur haze. Warm, brown-black, with ember light from below.

| Role | Hex | Use |
|---|---|---|
| Sky zenith | `#2A2220` | |
| Haze / horizon | `#7A5A40` | Sulphur-brown band |
| Fog | `#5A4636` | |
| Scorched earth | `#3A2E28` | Main ground |
| Ash drift | `#8A8480` | Pale ash on top faces (replaces frost) |
| Basalt | `#2B2A2C` | Rock and walls |
| Rusted iron | `#6B4A3A` | Cinder Host structures |
| Ember (Cinder emissive) | `#E8642A`, core `#FFD08A` | Enemy eyes and cracks, lava, forge fires. Enemy side only |
| Tallow (player-side fire) | `#E0A050` | Unchanged, but see the note below |

> [!note] Inference
> In Cinder land the enemy's ember and the player's tallow are both warm. The "warm behind you, cold
> ahead" rule has to flip there: the player's side should carry cold steel light (lanterns at
> `#BFD4E6`). Decide this when the first Cinder map is built; it does not affect the POC.

### 2.3 Interface palette (both lands)

| Token | Hex | Use |
|---|---|---|
| Ink | `#0B0D10` | Panel fill, scrims |
| Ink raised | `#14181D` | Chips, card footer, list rows under the cursor |
| Iron dark | `#2B3138` | Shadow tone of every Synty frame (see the iron ramp, UI_SPEC 2.3) |
| Iron | `#6E7781` | Hairlines, dividers, empty pips |
| Iron light | `#AEB6BE` | Highlight tone of every Synty frame |
| Bone | `#E4DDCB` | Primary text and icons |
| Ash | `#9AA0A6` | Secondary text |
| Dim | `#5F666E` | Disabled and locked |
| **Brass (the one accent)** | `#C8A45A`, bright `#E8CF8E`, deep `#6B5527` | See 2.4 |
| Blood | `#B3372C`, ghost `#E8B9A6`, deep `#4A1512` | Health, damage taken, enemy bars, danger |
| Resolve | `#9DB4C8` | The resource bar (Tempest in the prototype) |

Domain colours. Each is always paired with its own icon, and is only ever used on that Domain's
mark, its rank pips and a 6 px strip on a card. Never on frames or text blocks.

| Domain | Hex | Land |
|---|---|---|
| Bone | `#D8CFB4` | Pale Court |
| Frost | `#8FC1DE` | Pale Court |
| Hex | `#9B7FC2` | Pale Court |
| Ash | `#E08A3C` | Cinder Host |
| Blood | `#C0392F` | Cinder Host |
| Iron | `#A9B4BE` | Cinder Host |
| Storm (prototype stand-in) | `#56C7DB` | Karrowfell's lightning effects; replaced when real Domains have effects |

### 2.4 The accent rule

**Brass means "yours" or "your choice". Nothing else is brass.**

- In the interface: the selected item, the XP bar, a filled ultimate ring, a newly gained pip, the
  result title when you win, evolution and keystone ribbons.
- Blood red means danger or loss, and nothing else.
- A Domain colour means that Domain, and nothing else.
- Everything else in the interface is ink, iron, bone or ash. If a screen has more than one brass
  element competing for the eye, one of them is wrong.
- In the world, brass has no role. The player's world colour is tallow firelight plus the effect
  colours of the skills in play.

---

## 3. Light, fog and grade (Pale Court)

Full numbers are in `MAP_SPEC.md` section 9. The intent:

- **Time:** the last ten minutes before sunrise under high cloud. Not night. A pale band on the
  northern horizon, behind the gate.
- **Key light:** low and cold, from behind the gate (north-north-west), so the horde walking toward
  the player is rim-lit with long shadows pointing at the camera, and the gate is a dark shape on a
  light sky. A crowd lit from behind separates into figures; a crowd lit from the front becomes a
  beige sheet.
- **Fill:** a fairly strong cool ambient, so shadow sides stay readable. This is brighter than
  Karrowfell; three hundred enemies need it.
- **Fog:** cold grey-blue, thin inside the field and thick beyond the walls. The far towers are
  silhouettes. Ground mist only at the edges of the field, never where the fight is.
- **Air:** sparse, slow frost or ash flakes. No rain (Karrowfell has rain; Gravemarch should not
  look like it).
- **Grade:** slightly desaturated, cool shadows, neutral highlights, mild contrast. Only fire and
  eyes bloom.

## 4. Mood references, in words

- A winter battlefield at dawn after the snow has stopped: grey sky, black trees, breath in the air,
  one red banner.
- An old parish graveyard where the stones lean and the grass is stiff with frost.
- A besieging army's camp seen from the wall: small warm fires in a large cold landscape.
- A regimental muster book: ruled lines, columns of names and tallies, a stamp, nothing decorative.
- Engraved Roman capitals on a memorial, not blackletter on a spellbook.
- Plate armour that has been used: dull steel, leather straps, a dent, no gold filigree.

What it is not: neon-green necromancy, a moon the size of a house, purple crystals, skulls on every
frame corner, glowing gems, parchment scrolls, horns on the health bar.

---

## 5. Typography

Two families, both already in `Assets/ThirdParty/Fonts` (SIL Open Font License):

- **Cinzel** for names and titles: engraved capitals. Always upper case, always tracked out.
- **Barlow Condensed** (Regular, Medium, SemiBold, Bold) for everything read at speed: numbers,
  labels, body text.

Not used: Pirata One, Markazi Text and LT Museum, which ship with Synty's UI packs and are what make
its samples recognisable. No gradient-filled or bevelled lettering; text is a flat colour with a
1.5 px ink shadow.

Scale at 1920 x 1080 (the canvas scales with the screen):

| Style | Font | Size | Tracking | Colour | Use |
|---|---|---|---|---|---|
| Display | Cinzel | 112 | +14% | Bone | Game title |
| H1 | Cinzel | 56 | +10% | Bone or Brass | Screen titles, result title |
| H2 | Cinzel | 40 | +8% | Bone | "LEVEL 7", hero name |
| H3 | Cinzel | 30 | +6% | Bone | Card name, menu items |
| H4 | Cinzel | 22 | +10% | Bone | Boss name, small headers |
| Label | Barlow Condensed SemiBold, caps | 18 | +12% | Ash | Kind ribbons, column heads, field labels |
| Body | Barlow Condensed Medium | 24 | 0 | Bone | Card effect line, descriptions |
| Body small | Barlow Condensed Regular | 20 | 0 | Ash | Notes, sub-names, legend |
| Number large | Barlow Condensed Bold | 40 | 0 | Bone | Run timer |
| Number | Barlow Condensed Bold | 22 | 0 | Bone | Health, kills, cooldowns, ranks |
| Micro | Barlow Condensed SemiBold | 15 | +8% | Ash | Key caps only |

Rules: nothing the player must read during a fight is smaller than 18. Body lines are left-aligned;
only titles and single numbers are centred. No italics. Numbers never change width as they count
(right-align or fixed-width boxes).

> [!note] Optional font, needs the owner's yes before any download
> Barlow Condensed is narrow for the 24 px effect line on the level-up cards. If the cards still read
> as cramped after the redesign, the fix is **Barlow Semi Condensed** (same family, same designer,
> SIL Open Font License 1.1, from Google Fonts) for the Body style only. The POC is specified with
> what is already in the project.

---

## 6. Interface motion

Restrained. The interface confirms; it does not celebrate.

- **Durations:** 120 ms (state change), 180 ms (element enters), 240 ms (screen enters). Nothing in
  the interface animates for longer than 300 ms except the two idle states below.
- **Easing:** ease-out cubic in, ease-in cubic out. No bounce, no elastic, no overshoot.
- **Moves:** at most 24 px of travel and at most 1.04 scale. Most changes are fades.
- **Selection:** a brass hairline draws from the left in 120 ms; the pennant marker slides to the
  item in 120 ms. No pulsing on the selected item.
- **Screens:** fade through ink, 200 ms out and 240 ms in.
- **Level-up cards:** the scrim fades in 180 ms; the three cards rise 24 px and fade in, 60 ms apart.
  Input opens 250 ms after the first card starts moving, so a mashed key cannot pick blind (the
  prototype already has a similar guard). On pick: the chosen card's border flashes to brass bright
  for 120 ms, the other two fade out in 120 ms, then the panel closes in 180 ms.
- **Bars:** health drops at once and a pale ghost catches up in 0.5 s. XP fills over 0.3 s. No
  shimmer or scrolling texture on any bar.
- **Cooldown ready:** the slot frame flashes to bone for 120 ms. No scale change.
- **Idle states (the only loops):** the ultimate ring breathes in alpha (70% to 100%, 1.6 s) when
  full; a blood vignette holds at the screen edge under 30% health (it fades in over 240 ms and does
  not pulse).
- **Banners** (elite arrives, Dominion gained, gate breaks): fade in 180 ms, hold, fade out 240 ms.
  One at a time; a newer one replaces an older one.
- **Never:** screen shake from the interface, particles on the interface, rotating sigils, glowing
  gems, flame sheets, number count-up tickers longer than 0.6 s.
- **Reduce motion** (the existing option): every move and scale becomes a fade; the ultimate ring
  stops breathing and stays at 100%.

---

## 7. How the three documents fit

| Document | Decides |
|---|---|
| `CREATIVE_BRIEF.md` (this) | Idea, palette, accent rule, light and grade intent, type scale, motion rules |
| `UI_SPEC.md` | Every HUD element and POC screen at 1920 x 1080, sprite by sprite; the redesigned level-up card; how we differ from Synty's samples |
| `MAP_SPEC.md` | The Cold Harrow battlefield: plan, coordinates, prefab paths, spawns, two objective variants, lighting numbers, performance rules |
| `README_CREATIVE.md` | The owner's plain summary and the choices to make |
