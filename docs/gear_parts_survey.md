# Gear parts survey and hero gear looks (round 19, roadmap step 4)

Survey of owned assets that can show gear on the hero, and the look families built from them for the brief
(`docs/briefs/r19_gear.md`, section 5). All renders are editor batch renders (no player build), in
`docs/shots/round19/gear_survey/`. Measured 2026-11-20.

## 1. What the hero is made of

- **Sidekick packs owned:** Fantasy Knights (6 presets, 119 outfit parts), Fantasy Sorcerers (6 presets, 131 parts),
  Fantasy Skeletons (5 presets, 106 parts, skeleton species `SN01`), Human Species (4) and Skeleton Species (5) bases.
  Parts: `Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/<Pack>/SK_FANT_<KNGT|SORC|SKTN>_<nn>_<nn><CODE>_<HU01|SN01>.fbx`.
- **No Sidekick runtime tool** (only `Scripts/Editor/Utility/ToolDownloader.cs`), and **no Sidekick shader** (its
  blood, dirt and cut masks are not in the project). `HeroBody` binds each part's skinned mesh onto one skeleton by
  bone name and paints it with URP Lit plus a 32 x 32 colour map. All Sidekick colour maps share one cell layout,
  so any part can take any preset's map, or a recoloured copy.
- **Part codes:** HAIR, FCHR (beard), HEAD, NOSE, EAR, EBR, EYE, TETH; TORS, AUPL/R (upper arms), ALWL/R (lower
  arms), HNDL/R, HIPS (hips + thighs), LEGL/R (shins), FOTL/R; attachments AHED (helm), AFAC (face), ABAC (back),
  ASHL/R (shoulders), AEBL/R (elbows), AKNL/R (knees), AHPF/AHPB/AHPL/AHPR (hip plates and tabards).
- **Binding:** every part binds to the hero rig. Human parts carry the four body blend shapes (masculine, heavy,
  skinny, buff); attachments (AHED, ASH, ABAC, AHP...) have none or one, so they do not follow body shape (fine at
  the default build; risk on very heavy bodies, not tested). Skeleton (`SN01`) parts bind to the human rig without
  visible distortion (`slot_*.png`). Hair, back and hip parts add a few dynamic bones (`*_dyn_*`), created by
  `HeroBody.Ensure`. Every Sidekick part has **2 submeshes** (`parts_probe.csv`), so each part is 2 draws.

Probe data: `parts_probe.csv` (every part: vertices, triangles, blend shapes, extra bones), `weapons_probe.csv`
(every POLYGON weapon: size, triangles, shaders; none unsupported in URP).

## 2. Part inventory per slot (counts by part number)

| Slot | Knights | Sorcerers | Skeletons | Sheet |
|---|---|---|---|---|
| Helm (AHED) / face (AFAC) | 13 / 0 | 8 / 3 | 9 / 2 | `slot_helms.png` |
| Torso (TORS) | 6 | 6 | 7 | `slot_torso.png` |
| Upper arms / lower arms / hands | 3 / 3 / 3 | 7 / 6 / 6 | 6 / 5 / 3 | `slot_arms_hands.png` |
| Hips / legs (shins) / feet | 5 / 4 / 4 | 6 / 6 / 6 | 5 / 4 / 3 | `slot_lower.png` |
| Shoulders (pairs) | 6 | 4 | 5 | `slot_shoulders.png` |
| Back (cape, sheathed weapon, trophy) | 15 | 10 | 7 | `slot_back.png` |
| Elbows / knees / hip plates | 3 / 4 / 4 front + 4 side | 0 / 0 / 7 side | 2 / 5 / 4 side | `slot_pads_hipplates.png` |

Best candidates for a serious dark-fantasy hero (exact ids `PACK nn CODE`):
- **Helm:** KNGT 02 (open bascinet, beast crest), KNGT 04 (closed great helm), KNGT 07 (spired great helm), KNGT 03
  (crown over hood and visor), KNGT 05 (horned visor), KNGT 13 (bucket helm), SORC 06 (plain hood), SORC 07 (cowl),
  SKTN 03 (open sallet). Avoid: wizard hats (SORC 01, 03, 05), plumes (KNGT 10, 11), skull faces (SKTN 02, 04: the
  enemy look), lion hood KNGT 01 (cartoonish).
- **Torso:** KNGT 05 (studded brigandine), KNGT 02 (plate with cross), KNGT 03 (belted plate), KNGT 04 (heraldic
  plate), KNGT 06 (plain cuirass), SORC 04 (padded with straps). Skeleton torsos show ribs (enemy look).
- **Arms and hands:** KNGT 01 (big gauntlets), 02 (bracers and gloves), 03 (full plate arms); SORC 02 (fingerless
  leather). Sorcerer sleeves are robes.
- **Lower body:** hips KNGT 02 (tabard), 03 (plate skirt), 05 (hose); shins KNGT 01 to 04 (greaves); feet KNGT 01 to
  04 (sabatons), SORC 02 (dark boots).
- **Shoulders:** KNGT 02, 04, 05, 06; SKTN 05 (heavy rounded). Avoid SORC 01, 04 (owls and hats on the shoulders).
- **Back:** KNGT 11 (tattered cape), KNGT 02 (fur-trimmed cape), KNGT 14 (sheathed greatsword), KNGT 09 (shield on the
  back). Avoid trophies and creatures (KNGT 05 to 08, 12; SORC 01, 03, 07, 08).
- **Pads:** knees KNGT 03, 04; tabard and side plates KNGT 04 (red cloth); elbows KNGT 01 to 03.

## 3. Weapons (POLYGON props, `weapons_*.png`)

133 weapon prefabs surveyed, tools and ammo left out (DR = POLYGON Dungeon Realms, DF = Dark Fantasy, DFort = Dark
Fortress, Rivals = Fantasy Rivals). Swords seat with Core's `GMCoreBuild.SeatSword`. **Axes, maces and cleavers do not:** SeatSword takes the
widest slice for a cross-guard and grips beside it, which puts the fist at the axe head with the haft forward. New
`GMGearLooksBuild.SeatHafted` grips 22% up from the butt, head forward (`weapons_axes_maces.png`).

| Kind | Best candidates (dark, one-handed size) |
|---|---|
| Sword | DR Sword_Small_03 (start), DF Sword_03 (1.06 m), DF Sword_02 (1.54 m, black), DR Sword_Medium_09 (1.41 m, ember veins), DR Sword_Medium_08 (1.51 m), DFort Sword_01/02 |
| Axe | DR Axe_Small_06, DF Axe_02 (bearded), DFort Axe_01, DR Axe_Large_06 (ember) |
| Mace | DR Mace_Medium_01, DF Mace_02 (flanged), DFort Mace_02 (morning star), DR Mace_Large_05 (ember) |
| Cleaver | DF Cleaver_01 |
| Shield (no slot yet) | DFort Shield_02/03 (skull), DF Shield_01, DFort Shield_01 (`weapons_shields.png`: seat on the forearm works) |

Most Dungeon Realms weapons are bright brass and gold (`weapons_swords.png`), so they suit a Lordly look poorly; the
Dark Fantasy and Dark Fortress ones fit. Staffs, spears, halberds and the Rivals boss weapons are two-handed or giant.

## 4. Look families (built: `Resources/GMGearLooks.asset`)

The survey's four visual tiers became families A to D (plain, soldier, knight, legendary) per slot, plus relic looks.
**Rarity changes only the finish** (section 5). Core maps item -> family id; this is the table for
`docs/core_state_r19.md`.

| Family id | Name | Parts (always) | Added at Lordly and Ancient | Notes |
|---|---|---|---|---|
| `helm_A` | Hood | SORC 06 AHED | | beard shows |
| `helm_B` | Bascinet | KNGT 02 AHED | | open face, beard shows |
| `helm_C` | Great helm | KNGT 04 AHED | | closed: hides beard and nose |
| `helm_D` | Spired helm | KNGT 07 AHED | | closed |
| `helm_R` | Crowned helm (relic: Crown of the Pale Warden) | KNGT 03 AHED | | closed |
| `armour_A` | Brigandine | KNGT 05 TORS, 05 HIPS | KNGT 06 shoulders | keeps the start sleeves |
| `armour_B` | Plate and tabard | KNGT 02 TORS, 02 AUPL/R, 02 HIPS | KNGT 02 shoulders | |
| `armour_C` | Full plate | KNGT 03 TORS, 03 AUPL/R, 03 HIPS | KNGT 04 shoulders | |
| `armour_D` | Black plate | KNGT 04 TORS, 01 AUPL/R, 02 HIPS, 04 AHPF/L/R (red tabard), 11 ABAC (cape) | KNGT 05 shoulders | |
| `gloves_A` | Leather bracers | SORC 02 ALWL/R, HNDL/R | | |
| `gloves_B` | Bracers | KNGT 02 ALWL/R, HNDL/R | KNGT 02 elbows | |
| `gloves_C` | Plate gauntlets | KNGT 03 ALWL/R, HNDL/R | KNGT 03 elbows | |
| `gloves_D` | War gauntlets | KNGT 01 ALWL/R, HNDL/R | KNGT 01 elbows | |
| `boots_A` | Wrapped boots | SORC 02 LEGL/R, 02 FOTL/R | | |
| `boots_B` | Greaves | KNGT 01 LEGL/R, 02 FOTL/R | | |
| `boots_C` | Plate greaves | KNGT 03 LEGL/R, 03 FOTL/R, 04 AKNL/R | | |
| `boots_D` | War greaves | KNGT 02 LEGL/R, 04 FOTL/R, 02 AKNL/R | | |

**Owner, 2026-11-20:** Boots carry the shins (greaves) and the knees as well as the feet, so boots read from the game
camera; Armour keeps the torso, upper arms, hips, tabards and cape. With no boots worn the start shins and shoes show.

| Weapon id | Model | Grip |
|---|---|---|
| `sword_A` Short sword | DR SM_Wep_Sword_Small_03 (the start sword) | sword |
| `sword_B` Arming sword | DF SM_Wep_Sword_03 | sword |
| `sword_C` Black longsword | DF SM_Wep_Sword_02 | sword |
| `sword_D` Ember-veined blade | DR SM_Wep_Sword_Medium_09 | sword |
| `sword_R` Oathbreaker (relic) | DR SM_Wep_Sword_Medium_08 | sword |
| `axe_A` .. `axe_D` | DR Axe_Small_06, DF Axe_02, DFort Axe_01, DR Axe_Large_06 | hafted |
| `mace_A` .. `mace_D` | DR Mace_Medium_01, DF Mace_02, DFort Mace_02, DR Mace_Large_05 | hafted |
| `cleaver_A` | DF SM_Wep_Cleaver_01 | hafted |

Suggested mapping for the brief's 12 example items (Core decides): Marshal's Longsword `sword_B`; Headsman's Axe
`axe_B`; Rimewatch Helm `helm_B`; Gallowgate Plate `armour_C`; Leech-Knight's Cuirass `armour_D`; Gravedigger's
Gauntlets `gloves_C`; Fenwalker Boots `boots_A`; Winter's Last Breath `boots_D`; Crown of the Pale Warden `helm_R`;
Oathbreaker `sword_R`; Hexwright's Band and Marrow Reliquary: trinkets, no model.

## 5. Finishes (rarity and Domain), `GearLooks.Finish`

Each family has a base map (Knights_01 for Knights parts: light steel, gold trims, blue cloth; Sorcerers_02 for
Sorcerers parts). Each cell is sorted by colour into metal, leather, cloth or gilt trim and repainted:

| Rarity | Metal | Leather | Cloth | Trim cells | Extra |
|---|---|---|---|---|---|
| 0 Worn | rusted brown iron | faded | greyed, darker | dark iron | |
| 1 Tempered | clean bright steel | oiled dark brown | muted original | darker steel | |
| 2 Lordly | bright steel | dark | Domain colour | antique gilt | shoulders / elbows parts |
| 3 Ancient | blackened | near black | Domain colour, darker | antique gilt | + glowing trim in the Domain colour |

Domain cloth: Frost icy blue (0.44, 0.64, 0.80; the first pale blue-grey read as steel), Blood dark madder, Hex violet-black, Bone ivory, Iron steel blue, Ash charcoal,
none = dark crimson (`looks_domains.png`). The Ancient trim is the VFX lane's `Gravemarch/FX/Trim` (from
`trim_weapon_champion`) recoloured to the Domain: full strength on weapons, a soft copy (intensity 0.3, power 6) on
armour. At full strength on armour the hero became a red glowing silhouette (first `tiers_front.png` attempt).
Weapons change only at Ancient (their POLYGON atlases are not recoloured).

## 6. Runtime API (`HeroBody`, owned by this lane)

```csharp
// Look: Helm, Armour, Gloves, Boots.  rarity: 0 Worn .. 3 Ancient.  domain: null for none.
bool ok = body.ApplyGear(HeroBody.Look.Armour, "armour_C", rarity, Domain.Blood);
body.ClearGear(HeroBody.Look.Armour);
bool ok2 = body.ApplyWeapon("axe_B", rarity, domain);   // ResetWeapon() = the start sword
body.ClearAllGear();                                    // all looks off, start sword back
string fam = body.LookOf(HeroBody.Look.Helm);            // and body.WeaponOf
```
- Core: GearSlot Helm/Armour/Gloves/Boots -> `HeroBody.Look` of the same name; Weapon -> `ApplyWeapon`; Trinket -> no
  model (the glow is VFX's). Call it where `GM.cs` now does `foreach (var g in campaign.armoury) body.Equip(g)`, and on
  the Armoury preview body (`HeroPreview.body`). `HeroPreview.Rebuild(look)` keeps worn looks.
- **Visibility is now by part code** (also for the old `Equip(Library.Gear)`): a base part hides only when a worn
  piece brings the same code, so a piece without hands or feet keeps the hero's own; a helm hides the hair; a face
  piece or a closed helm hides the beard; a closed helm hides the nose (it poked through visors). Do not mix the old
  `Equip` sets and the new looks on one slot.
- **Cost** (editor batch, `looks_swap_timing.txt`): one `ApplyGear` 3.4 ms; a full outfit (4 looks + weapon) 13 ms.
  Fine on the map and in the Armoury; in battle it would be a one-frame hitch, so equip only between battles (the
  agreed rule). Each call makes one material and two 32 x 32 textures; `ClearGear` destroys them.
- **Draw cost:** plain hero 24 skinned parts; family D Ancient 32 enabled parts, 20,300 vertices, 86 material slots
  (2 submeshes per part + the trim). One hero, acceptable on PC; a combined mesh is the fix if the profiler disagrees.
- **Assets:** `GearLooks.cs` (runtime), `Resources/GMGearLooks.asset` (built by
  `Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMGearLooksBuild.Generate`; Core's `GMCoreBuild.Generate` does not
  touch it). Sidekick meshes sit in Synty's own `Resources` folder, so every part already ships in the player.

## 7. Renders (`docs/shots/round19/gear_survey/`)

- Survey: `slot_*.png` (every part per slot), `weapons_*.png` (every weapon in hand), `tiers_front|back|battle.png`
  (the first four tier outfits with preset maps), `palette_variants.png` (one outfit on the six Knights maps and the
  recolour).
- Looks through the API: `looks_helm|armour|armour_back|gloves|boots.png` (every family in all 4 rarities),
  `looks_weapons.png`, `looks_domains.png`, `looks_tiers.png` (families A to D at rarities 0 to 3),
  `looks_mixed_front|back|battle.png` (3 mixed outfits), `swing_h_a1|h_a2|h_a3|h_heavy|h_thrust.png` + `swing_check.txt`. Tool: `GMGearSurvey.LooksOnly` /
  `GMGearSurvey.BuildAndLooks`.

## 8. Risks and open points

- **Boots:** fixed by moving the shins and knees into Boots (owner); `looks_boots.png`.
- **Frost Lordly cloth:** now icy blue, clearly apart from steel and from Iron's navy (`looks_domains.png`).
- **Swing clips checked** (`GMGearSurvey.Swings`, `swing_<clip>.png` = 10 weapons x 9 frames, `swing_check.txt` from 49
  samples per clip): h_a1, h_a2, h_a3, h_heavy and h_thrust (h_cleave = h_heavy, h_spin = h_a2, h_stab = h_a3) with the
  three long swords, `axe_C`, `axe_D`, `mace_B`, `mace_C`, `mace_D`, `cleaver_A` and the start sword. No weapon goes
  below the ground (lowest point 0.10 m: `sword_C` and `sword_R` at the start of h_a2). No weapon vertices enter the
  leg capsules (0% in every clip). Torso and head: at most 4% (`axe_D`, first frame of h_a3: the head beside the
  right shoulder plate), 2% `sword_D` in h_heavy; all others 0 to 1%. In the heavy wind-up (0.2 s) the long blades
  pass close in front of the shins, not through them. Arms are not measured (the capsules cover torso, head and legs).
- **Skeleton parts** fit but are the skeleton enemies' gear (teal, ribs, skull faces): not used for the hero.
- **Body shape:** attachments have no body blend shapes; on heavy bodies, shoulders and plates may float or clip (not
  tested).
- **Lion hood** (KNGT 01) and other cells show pure red on the Knights_04 map; the Knights_01 base avoids it.
- **Shields and two-handers** seat fine but need Kevin's Shield, 2H or Polearm clips; no slot in the brief.
- Knights_02 preset names a part from a pack we do not own (`AFAC WARR02`); irrelevant to the hero.
- Not verified in play mode or in a player build (none built, per the rule); the hit flash and `HeroPreview` paths use
  the same renderers and should work unchanged.
