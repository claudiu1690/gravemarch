# Setup looks survey: 8 new hero outfits (Opus, 2026-12-18)

Read-only survey. No project files changed. Renders are Blender T-pose previews of the real Sidekick FBX parts
with a quick recolour of shipped Synty colour maps. They are not in-game shots: no Synty shader, no pose, no sword.
Images are in `Logs/looks_survey/`.

**Answer: we can make all 8 looks from art we own. No purchase is needed.** Two are weaker (see section 4).

## 1. How looks work today [code]

- `KnightLooks.Set` = a list of Sidekick parts + one Sidekick preset material + an optional colour map per part
  (`colourMapOverride`) + a weapon with measured grips. `HeroBody.ApplyKnightLook` binds each part to the hero rig
  and keeps the preset's Synty material. Colour comes from a 32 x 32 colour map through a property block, so a
  **recoloured copy of a shipped map changes the colours without touching the Synty shader**.
- Knight sets are built in `Core/Scripts/Editor/KnightLooksBuild.cs`. Sorcerer sets are built in
  `SorcererSandboxBuild.Looks.cs`. Sorcerer cloth uses the charcoal `FantasyKnights_02` material; hair and beard
  use a Sorcerer material.
- `GearLooks.DomainCloth` already holds Domain cloth colours (frost blue, dark madder, violet-black, ivory). Its
  `Classify` sorts map cells into metal, cloth and leather, so a recolour per Domain can be made in code.

| Current look | Main parts (pack, number, slot) | Map |
|---|---|---|
| Knight: Worn soldier | SORC06 hood and upper arms, KNGT05 torso and hips, SORC02 limbs | Knights 2 |
| Knight: Knight | KNGT02 helm, torso, arms, hips, feet, shoulders, elbows; KNGT01 shins | Knights 4 |
| Knight: Dark knight | KNGT04 great helm, shoulders, knees; KNGT02 fur cape; KNGT03 body | Knights 2 / 4 |
| Knight: Grave champion | KNGT07 spired helm, KNGT04 torso and tabards, KNGT05 shoulders, KNGT01 arms, KNGT11 cape | Knights 5 / 2 |
| Sorcerer: Hedge sorcerer | SORC01 robe, SORC03 hat, SORC02 beard | charcoal |
| Sorcerer: Grave scholar | SORC03 base, SORC04 torso, SORC06 hood | charcoal |
| Sorcerer: Witch-warden | as Scholar + SORC07 hood and sleeves, SORC05 hip cloths, SORC02 shoulders | charcoal |
| Sorcerer: Gravecaller | as Scholar + SORC07 hood, SORC01 torso and hips, SORC03 shoulders | charcoal |

## 2. What we own

| Source | Parts | Usable on the hero? |
|---|---|---|
| Sidekick Fantasy Knights | 119 parts, 6 presets | Yes (same rig). Only 3 arm sets and 6 torsos, so arms repeat. 13 helms, 15 back pieces: most unused. |
| Sidekick Fantasy Sorcerers | 131 parts, 6 presets | Yes. All 10 back pieces unused; 5 of 8 hats and hoods unused. |
| Sidekick Fantasy Skeletons | 106 parts (`SN01`) | Yes: the round 19 survey found they bind to the human rig without distortion. Helms, shoulders, backs, knees look like dark armour. Torsos and limbs show ribs and bone hands: skip those. **Never used on the hero yet: the biggest untapped source.** |
| POLYGON Dark Fantasy, Dark Fortress, Dungeon Realms attachments | Static helmets, crowns, masks, capes, `SM_Chr_Attach_Bone_Shoulder_01`, `Undead_Knight_Skull_01` and others | Only by parenting to a bone with a hand-set offset (no skinning). Possible, not needed. |
| POLYGON whole characters (Necromancer, Inquisitor, Dark Lord...) | POLYGON rig | **No**: different rig, not modular. Not counted. |

Sheets: `sheet_presets_knights_sorc.png`, `sheet_presets_skeletons.png` (every shipped preset),
`sheet_helms.png` (30 helms), `sheet_backs.png` (32 back pieces), `sheet_shoulders.png` (15 shoulder pairs).

## 3. The 8 proposed looks

Codes: `K` = Fantasy Knights, `S` = Fantasy Sorcerers, `B` = Fantasy Skeletons; number = part number. Full path:
`Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/<Pack>/SK_FANT_<KNGT|SORC|SKTN>_<nn>_<slot>_<HU01|SN01>.fbx`.
Colour: one recoloured copy of a shipped map per pack per Domain (Knights 1 or 2, Sorcerers 1 or 2, Skeletons 1, 2 or 4),
in the `GearLooks` cloth / metal / trim / leather sorting. Preview: `setup_looks_front.png` and `setup_looks_back.png`.

| # | Look | Parts | Colours | What makes it new | Verdict |
|---|---|---|---|---|---|
| 1 | Knight, Frost | K05 horned-visor helm; K06 cuirass and shoulders; K01 arms, hands, elbows, knees, feet, hips; K04 shins; K02 fur cape | Frost-white steel, pale ice-blue cloth, white fur | Only all-pale hero. Spiked crown visor and K06 torso never used. | **Can build**. Fur cape is also the Dark knight's (white here, dark there). |
| 2 | Knight, Hex | B06 bat-winged helm; B02 spiked shoulders and knees; K04 torso; K03 arms, legs, hips, feet; B01 armoured back | Blackened steel, violet cloth and belt, antique gold | Skeleton-pack helm and shoulders: a new silhouette. | **Can build**. Torso is Grave champion's, arms are Dark knight's: the colour and the head carry it. |
| 3 | Knight, Blood | K03 crowned hood with visor; K05 studded brigandine; K02 arms and hips; K04 red tabard and side plates; K03 shoulders, shins, feet; K11 tattered cape | Black iron, wine cloth, brass studs | Hooded executioner with a crown. Wine cape and tabard. | **Can build**. Several parts are reused by other looks; the K03 hood (unused) is the hook. |
| 4 | Knight, Bone | B07 spiked open helm; B05 heavy shoulders and knees; K06 cuirass; K01 arms, hips, feet; K02 shins; B04 bone wings | Ivory, dark brown trim | Bone wings on the back: the strongest silhouette of the 8. | **Can build**. The shared K06 torso with Frost is hidden by colour. Recolour needs more contrast than my preview (flat khaki). |
| 5 | Sorcerer, Frost | S08 fringed hood with face wrap; S02 robe, sleeves, skirt, shins; S06 hands; S03 feet; K02 fur cape | White robe, ice-blue trim, white fur | A white-robed, hooded caster. None of these robe parts are worn today. | **Can build**. |
| 6 | Sorcerer, Hex | B05 thorned halo crown; S06 robe, sleeves, hands, skirt; S04 shins; S02 feet; S04 long cape with diamond pattern | Black robe, violet accents only, antique gold | Thorn halo and long diamond cape. Violet stays in accents (owner rule). | **Weak**: the body is still a black robe, close to today's charcoal Sorcerer. The halo and cape carry it. Needs a lighter grey robe or gold edging to separate. |
| 7 | Sorcerer, Blood | S02 horned headband + S02 face mask; S03 torso with straps; S06 sleeves, hands, skirt, feet; S04 shins; B03 tattered cloak | Wine robe, black leather, brass | Horned blood-priest with a mask. | **Can build**. Horns may read as "demon"; the K03 crowned hood is the backup (same as Knight 3). |
| 8 | Sorcerer, Bone | B08 bone-masked hood; B03 shoulders; S05 robe, sleeves, skirt; S02 hands; S03 shins, feet; B06 skeleton bound on the back | Ivory robe, bone, dark brown | An ossuary priest carrying a corpse. | **Weak**: the skeleton on the back reads as a prop and the front looks like a plain pale robe. Swap to B04 bone wings (then shared with Knight 4) or add `SM_Chr_Attach_Bone_Shoulder_01` (Dungeon Realms, static). |

**Distinct from each other:** every look has its own helm and its own back piece, apart from the fur cape on both
Frost looks (one per hero, so they never stand together). **Distinct from the current 8:** all 8 helms and 7 of 8
backs are unworn today. Knight arms and torsos must repeat (only 3 arm sets exist), so colour does that work.

## 4. Risks and gaps

- **Previews are rough.** Blender T-pose with a quick recolour script, not the Synty shader. The real check is the
  looks sandbox: all 8 side by side, with the sword, from the game camera.
- **Bone needs a tuned map.** Ivory on ivory goes flat. Use a dark brown or iron trim and leather.
- **Hex Sorcerer** is the closest to the current Sorcerer (see #6).
- **Grips are unchanged.** Each look keeps its hero's current weapon; no sword or staff swap.
- **Skeleton parts on the hero** were checked bound in round 19 (no distortion), not in combat swings. Check the
  helm horns and bat wings against the greatsword swing.
- Fable's 18 Dec brief recommended colours only, saying the owned sets are used up. With the Skeletons pack and the
  unused back pieces, that is not true; this survey replaces that line.

## 5. Purchases

None needed. If the owner wants more variety later (more arm and torso shapes for the Knight, fur for Frost):

| Pack | What it adds | Price seen | Where |
|---|---|---|---|
| Viking Warriors, Sidekick | 177 parts: furs, bone and horn trims, new arms and torsos | $199.99 (Unity Asset Store, 18 Dec 2026); Synty store page says sold out | [Synty](https://syntystore.com/products/viking-warriors-sidekick-character-pack), [Unity](https://assetstore.unity.com/packages/package/325292) |
| Synty subscription | Every Sidekick pack | from $30/month (Synty store page) | [Synty](https://syntystore.com/en-gb/collections/sidekick-character-packs) |

I could not load the full Sidekick collection page (the store returned "too many requests"). I found no Sidekick
pack themed on vampires or necromancers. Nothing was bought, and I did not sign in anywhere.

## 6. Cost to build (estimate from past rounds)

One round: 8 new `KnightLooks.Set` entries (2 lists), 4 recoloured maps per pack made with the `GearLooks` sorting,
and the setup-to-look switch. One sandbox review round with all 8 side by side before merging.
