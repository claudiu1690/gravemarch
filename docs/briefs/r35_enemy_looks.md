# Round 35: looks for the stand-in enemies (Fable, 2026-11-25)

_For Codex Looks. Owned Synty and Sidekick kit only; nothing generated. Part names were checked to exist in
`Assets/Synty`; **I did not see the models rendered this session**, so every pick has a fallback and the line-up still
decides. Scales and offsets are start values to tune. No stat or behaviour changes: looks only._

## The problem
Several enemies borrow another enemy's body, so the player can't tell them apart:

| Enemy | Body today | Shares it with |
|---|---|---|
| Armoured Soldier (Arena) | Sidekick `FantasySkeletons_02`, scale 1.05 | the Bone Captain and the Champion's fallback |
| Skeleton Archer | Sidekick `FantasySkeletons_03` with a bow | an ordinary armoured skeleton |
| Big brute, Pale (Arena) | Grave Behemoth at x1.35 | the Grave Behemoth |
| Big brute, Cinder (Arena) | Gargoyle or Fiend at x1.35 | the Cinder Brute |
| "Armoured", Cinder (Arena) | Cinder Fiend | the Cinder Brute |
| Cinder Hurler | `CH_Witch`, small | the Ash Witch (an elite) |
| Cinder Warden | `CH_Gargoyle` with a cleaver | the Cinder Brute |

(Read from `BattleArena.cs`, `Enemy.cs`, `GMCoreBuild.cs` and `docs/core_state_r26.md`.)

## Rules for every look
1. **Silhouette first.** Each enemy must be told apart as a black shape from the high camera: a different head, back or
   weapon line, not a different colour.
2. **Night is the poor tier.** Rusted, bare, mismatched. No shields, no crowns, no veils, no full plate: those are kept
   for Storm and Eclipse (list at the end).
3. **No red and no glow** on any of these. Red is for elites, captains, bosses and Lords; magenta for the enrage; pale
   gold for lit ground.
4. **No weapon the hero can wear.** Check each pick against the gear list (`r19_gear.md`, `r19_weapon_types.md`)
   before using it; two earlier picks had to be swapped for this reason.
5. Serious: no comic proportions. A scale above 1.4 needs a look at the line-up beside the hero (head at 1.64 m).
6. Every enemy material must still take one tint or rim value later (the tier glow).
7. Props seated on bones are separate renderers. The captains' banners already work this way; check that hit flash,
   frost and the death fade still cover them, or merge them as `EnemyBuilder.MergeToOne` does for the demons.

## The looks, in order of need

### 1. Armoured Soldier -> **Grave Guard** (Pale Court) - must
- **Body:** Dark Fantasy `SM_Chr_Skeleton_LightArmor_01` with its own helmet
  `SM_Chr_Attach_Skeleton_LightArmor_Helmet_01` (no other enemy uses this body).
- **Weapon:** Dungeon Realms `SM_Wep_Mace_Medium_01` (a short flanged mace; armoured skeletons carry swords, so the
  weapon line differs too). Fallback: `SM_Wep_WarHammer_Small_01`.
- **Reads as:** a helmeted skeleton in a rusted breastplate with a mace. Shorter and squarer than the Bone Captain,
  no banner.
- **Fallback body:** Dungeon Realms `Chr_Skeleton_02` with Dark Fortress `SM_Chr_Attach_Helmet_03`.

### 2. Big brute, Pale -> **Tomb-bearer** - must
- **Body:** the Behemoth (`SM_Chr_Behemoth_01`) at x1.35, as now.
- **Dress:** a headstone chained to its back: Dark Fantasy `SM_Prop_Tomb_Stone_03` on the chest bone, behind, tilted,
  with `SM_Prop_Chain_01` across the chest; Dungeon Realms `SM_Chr_Attach_Bone_Shoulder_01` on one shoulder only.
- **Weapon:** Dungeon Realms `SM_Wep_WarHammer_Large_02`, one-handed like a sexton's maul. (The ordinary Grave
  Behemoth stays unarmed and undressed: that is the difference.)
- **Reads as:** the big one with a gravestone on its back. The stone rises above its head, so it is known from any side.
- **The x1.6 Behemoth (wave 8):** the same dress plus `SM_Prop_Skull_Pile_01` on the other shoulder. Could, not must.

### 3. Big brute, Cinder -> **Slag Golem** - must
- **Body:** Fantasy Rivals `SM_Chr_BR_ElementalGolem_01`, recoloured to the Host's ramp (`#120A0C`, `#5A1410`,
  `#B8301A`, `#F08A3A`) through `EnemyBuilder` like the seven demons: one renderer, one material. New prefab
  `World/Enemies/CH_Golem.prefab`. Ember only in the cracks, the body near black.
- **Weapon:** none (fists); or its own `SM_Wep_ElementalGolem_01` if it sits well.
- **Reads as:** a walking lump of cooled slag, wider than tall. Nothing else in the Host has that shape.
- **Check first:** the roster report must say "humanoid: yes" for it (the Red Demon and Big Demon big rigs did). If it
  does not, or it looks like a toy beside the hero, **fallback:** `CH_Gargoyle` at x1.35 without wings (`noWings`),
  with Dungeon Realms `SM_Wep_WarHammer_Large_04` and a `SM_Prop_Chain_02` (Dark Fortress) across the chest.

### 4. "Armoured", Cinder -> **Cinder Legionary** - must
- **Body:** `CH_Thrall_B` (the antlered demon) at x1.1, so it stands a little over the Thralls.
- **Dress:** Dungeon Realms `SM_Chr_Attach_Shoulder_01` on both shoulders and `SM_Chr_Attach_Neckwrap_01`; a
  ragged Host banner strip (`SM_Prop_Flag_Witch_Damaged_01`, scale about 0.12) at the belt, not on the back (the back
  banner is the Ember Captain's).
- **Weapon:** Dungeon Realms `SM_Wep_Axe_Large_01` (the Thralls are unarmed: an armed demon in the line is the tell).
  Fallback: `SM_Wep_Sword_Large_04`.
- **Reads as:** the Thrall that has armour and an axe. Not a brute: brutes are wide and winged, this one is upright.

### 5. Skeleton Archer -> **Grave Ranger** - should
- **Body:** Dark Fantasy `SM_Chr_Skeleton_Ranger_01` with `SM_Chr_Attach_Skeleton_Ranger_Hood_01` and
  `SM_Chr_Attach_Skeleton_Ranger_Cape_01`. Keep the bow seated on the left hand as today.
- **Reads as:** hooded and cloaked, the only cloaked body in the Night horde, so archers are found at a glance.
- **Note:** the cape is a rigid piece; if it clips badly in the draw animation, keep the hood and drop the cape.

### 6. Cinder Hurler -> its own body - should
- **Body:** `CH_Thrall_A` (the charred body) at x0.9 with Dungeon Realms `SM_Chr_Attach_Hood_02` and
  `SM_Chr_Attach_Neckwrap_02`. No weapon: it throws.
- **Reads as:** a small hooded thing at the back. The Ash Witch keeps the Spirit Demon body and her crown to herself.

### 7. Cinder Warden -> could
- Keep the Gargoyle and cleaver, add Dark Fortress `SM_Chr_Attach_Collar_01` (if it fits the neck) and two
  `SM_Prop_Chain_03` hanging from the wrists, and stand him at x1.15. If the collar does not fit, leave him: the
  mid-battle banner already names him.

## Kept back for Storm and Eclipse (do not use on Night enemies)
| Tier | Kept |
|---|---|
| Storm (shields, helmets, wet cloaks) | every shield: Dark Fortress `SM_Wep_Shield_01..03`, Dark Fantasy `SM_Wep_Shield_01`, Dungeon Realms `SM_Wep_Shield_01..08`; Dark Fortress helmets `SM_Chr_Attach_Helmet_01..09` (except the one fallback above); capes `SM_Chr_Attach_Hunter_Cape_01`, `SM_Chr_Attach_PlagueDoctor_Cape_01`; Dungeon Realms spears `SM_Wep_Spear_01..08` |
| Eclipse (full plate, crowns, veils) | Dark Fantasy `SM_Chr_Skeleton_HeavyArmor_01` and its helmet beyond the Champion; Dungeon Realms Undead Knight pieces (`SM_Chr_Attach_Undead_Knight_Crown_01`, `_Helmet_01`, `_AnimalSkull_01`); Dark Fortress `SM_Chr_Attach_Crown_01..02`, masks `SM_Chr_Attach_Mask_01..04`; `SM_Chr_Attach_Priest_Veil_01` and `SM_Chr_Attach_Priest_Hat_01` for the casters; the Sidekick Fantasy Knights outfits not used by a hero |
| Unused bodies kept for later enemies | Dark Fortress `SM_Chr_Plague_Lord_01`, `SM_Chr_Inquisitor_01`, `SM_Chr_Undead_01..02`; Fantasy Rivals `SM_Chr_BR_Troll_01`, `SM_Chr_BR_FortGolem_01`, `SM_Chr_EvilGod_01`, `SM_Chr_AncientQueen_01` |

## Where the work goes
- New demon prefabs (`CH_Golem`, the Legionary, the Hurler) are built by a new editor script
  `World/Editor/R35Looks.cs` on `EnemyBuilder`'s pattern, into `World/Enemies/`.
- The Pale Court looks need entries in the `Dressed` table, which lives in `Core/Editor/GMCoreBuild.cs` (Core A's
  file), and model keys in `Enemy.cs` / `BattleArena.cs`. **Lead:** either Core A adds those lines from this brief, or
  Codex gets leave for those three spots only.
- Display names (Grave Guard, Tomb-bearer, Slag Golem, Cinder Legionary, Grave Ranger) are suggestions; the owner may
  prefer the old names.

## Proof before the owner sees it
- One line-up still per faction from the player build: old stand-in beside new look beside the hero, at the low and
  the high camera, plus the same line-up as black silhouettes.
- Each look once in a real wave: hit flash, frost and death fade cover the added props; weapons sit in the grip with
  the edge leading (the round 33 checks).
- Report anything that fell back, and why.
