# Round 18 brief: enemies (spawning, own-faction variety, markers, special looks)

_Creative brief, 2026-11-20, from the owner's round-17 notes 3 to 6. For the Opus build agent. Owned assets only
(Synty, Sidekick, Kevin Iglesias / Synty animation); no AI characters or animation. Serious dark fantasy. Plain text,
no rank numbers. Numbers marked "start" are proposals to tune after play, not measured._

Checked while writing: `Battle.cs` 15-45, the kind list in `Enemy.cs`, `core_state_r17.md`, the Synty folders, three
marker sprites (viewed). **Not checked:** which Synty source each `CH_*` prefab was built from (see
`docs/import/enemy_roster.txt`), and whether the five battlefields already hold tombstones or bone piles.

## A. Spawn presentation

**Rule for both factions.** Nothing appears out of thin air. Every body comes out of a *source* the player can see:
a prop, a rift, or the map edge.

- **Where:** a ring 3 to 8 m beyond the camera's view edge (so mostly just off-screen), never under 14 m from the hero
  (start), on walkable ground only (NavMesh sample, reject on fail). Prefer a source prop inside the ring; if none, place
  a temporary source (ground crack / rift) at the ring point.
- **On-screen spawns are allowed only at a source prop** and only 14 m or more from the hero; cap them at about one in
  five spawns (start) so the player sometimes watches it happen. Raised dead (necromancer) always use the tell too.
- **Tell:** 0.8 s of effect at the point before the body shows (0.6 s for horde in a surge). The body is not targetable
  and does no damage until the tell ends.
- **Never:** inside 14 m of the hero, inside the camera view without a source, on water / cliffs / inside props.

**Pale Court (undead): out of the ground.**
- Sources: `Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Tomb_Stone_01..06`, `SM_Prop_Tomb_01/02`,
  `SM_Prop_Bone_Pile_01/02`, `SM_Prop_Skull_Pile_01`, `SM_Prop_Crypt_01/02` (crypt door = a walk-out source). World
  scatters 20 to 30 per battlefield in loose clusters and tags them as spawn sources.
- Tell: dark soil cracks and dirt bursts (`PolygonParticleFX/Prefabs/FX_Impact_Dirt_01`, `FX_Dust_Small_01`,
  `FX_GroundCrack_Blast_01` as bases), then the body rises.
- Animation: **no owned claw-out or rise clip was found** (searched Synty animation packs and Kevin Iglesias for rise,
  climb, spawn, crawl, zombie). Fallback: the body starts 1.8 m below ground and lifts to ground level over the tell
  while playing `Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@Knockdown01 - StandUp.fbx`; dirt hides the
  feet. If that clip reads wrong on skeletons, use the lift with the idle pose.

**Cinder Host (demons): out of fire, or marching in.**
- Sources: fire rifts (a burning crack in the ground; bases `FX_Portal_Thin_01`, `FX_Fire_Small_01..03`, `FX_Embers_01`
  in `PolygonParticleFX/Prefabs`, and `PolygonDarkFantasy/Prefabs/FX/FX_Portal_01`). 6 to 8 fixed rift scars per demon
  battlefield (a scorched decal that is always visible, lit only while spawning), plus temporary rifts on the ring.
- Tell: the scar glows and embers rise for 0.8 s, then the demon steps out (walk forward 1 m, no pop). Recolour to the
  Cinder palette (ember orange on black), never purple or green.
- About one third of demon horde spawns skip rifts and simply walk in from beyond the map edge in files of 4 to 6.

**Surges and the Warden's guards.** One edge, one visible group.
- Surge (4:00): pick the edge the hero faces least; bodies enter from beyond that edge in rows (Pale Court: a line of
  graves erupting along that edge; Cinder Host: a marching column with one large rift behind it). A screen-edge arrow
  and the existing banner point at the edge.
- Warden (3:00): arrives through one large source (crypt door / great rift) 20 m out, guards first in a wedge, the
  Warden last, walking, not sprinting, for the first 3 s.
- Ends (lord, champion): same grand entrance, as today plus the source.

**Perf budget (110 alive at 60 fps must hold).**
- All tells from `FxPool`; pre-warm 16 dirt and 16 rift instances; at most 12 tells alive at once (extra spawns queue).
- Each tell: 20 particles or fewer, one material per faction, no lights, no shadows, no collision, no trails. Scar
  decals share one material.
- Source props are static batched and are not NavMesh obstacles bigger than a tombstone.
- Autotest: add peak live tells and the fps line to the existing battle test; pass = no drop against round 17.

## B. Variety inside one faction (replaces "the other faction joins at 1:50")

Remove `kOther` mixing. Also remove "skeleton archers for every province": a demon province has no skeletons at all.
The act schedule (banners, Warden 3:00, surge 4:00, Act III 5:15, ending 6:00) stays.

| Mark | Role | Pale Court | Cinder Host |
|---|---|---|---|
| 0:00 | Horde | Risen Soldier (`SkeletonSpecies_01..05`, `FantasySkeletons_03..05`) | Cinder Thrall (`CH_Thrall_A/B`) |
| 1:50 | Fast runners, 0% rising to 25% | **no kind yet** (see below) | **no kind yet** (see below) |
| 2:30 | Brutes, 12% (15% deep) | Grave Behemoth (`Behemoth`) | Cinder Brute (`CH_Gargoyle`, `CH_Fiend`) |
| 2:30 on | Ranged packs | Skeleton Archer (`SkeletonArcher`) | Cinder Hurler (`CH_Witch`, small) |
| 3:00 | Warden + guards | see D | see D |
| 4:30 | Second ranged type | Grave Wraith (`Wraith`, the unused caster kind) | **none owned as a kind** (flag) |
| 5:15 | Elites | Necromancer (`Necromancer`) | Ash Witch (`CH_Witch`) |
| 3:45 deep | Captain | Bone Captain (`FantasySkeletons_02`) | Ember Captain (`CH_Captain`) |

Flags (roles with no existing kind or a clash):
1. **Fast runner, both factions:** no kind exists. Add one new kind per faction (about 0.6x horde health, 1.5x speed,
   start) from owned models not yet used as a horde body. Pale Court candidates:
   `PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Skeleton_Flesh_01`, `PolygonDarkFortress/Prefabs/Characters/SM_Chr_Corpse_01`,
   `SM_Chr_Undead_01/02`. Cinder Host: a lean demon not already a thrall, e.g. `SM_Chr_Demon_01` or `SM_Chr_Gargoyle_01`
   without wings at scale 0.85; check the roster file first so the runner is not the thrall's own model. Runners need a
   run clip from the owned locomotion pack, leaning forward; if only a model reuse is possible, say so in the state doc.
2. **Hurler and Ash Witch share `CH_Witch`.** Section D separates them (the hurler stays small and bare; the elite gets
   crown, staff, aura, scale).
3. **Cinder second ranged type:** nothing owned stands out; skip it and send a second hurler pack instead.
4. **Bone Captain and the Pale champion share `FantasySkeletons_02`.** Section D splits them.

## C. Markers over special enemies

A screen-space overlay (UI canvas, positions projected from each special's head bone), **not** world-space quads: it
keeps a fixed pixel size and can never be hidden behind bodies.

| Rank | Shape | Colour | Size at 1080p | Sprite (under `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/`) |
|---|---|---|---|---|
| Captain | shield | bone white `#E6DFC8` | 26 px | `DarkFantasy/SPR_DarkFantasy_Greeble_Shield_01.png` (not viewed; pick the plainest of Shield_01/03/04) |
| Elite | diamond | violet `#B48CFF` | 30 px | `DarkFantasy/SPR_DarkFantasy_Frame_Diamond_Small_01.png` (viewed: open diamond frame) |
| Warden | skull | gold `#F0C24A` | 40 px | `DarkFantasy/SPR_DarkFantasy_Greeble_Skull_01.png` (viewed: fanged skull) |
| Champion / lord | horns over skull | blood red `#E0442E` | 44 px | `DarkFantasy/SPR_DarkFantasy_Greeble_Horns_01.png` (viewed) above the skull |
| Brute | none | - | - | scale and silhouette are enough; add a 14 px pip only if play shows they are missed |

- The three viewed sprites are shaded 3D art with red trim, so a flat tint will look muddy. Draw each as: dark disc
  backing (`#14110F`, 80% alpha) + the sprite desaturated then tinted + a 1 px dark outline. If that is still unclear at
  26 px, fall back to the flat set `Icons_Map/ICON_DarkFantasy_Map_Skull_01_Clean.png` (not viewed). No crown icon was
  found in the pack.
- Shape carries the rank, colour only supports it (colour-blind safe). Same shapes for both factions.
- Height: head bone + 0.35 m x the enemy's scale, so it sits clear of helmets and horns. Scales with UI scale setting.
- Crowd: markers draw above all enemies, **below** damage numbers and the HUD. Two
  markers closer than 24 px stack vertically, higher rank on top.
- Off-screen: captain and elite markers fade out over 0.2 s. Warden and champion clamp to the screen edge as the same
  icon with a small arrow, 70% alpha.
- Appear with the spawn tell's end (0.2 s scale-in); gone on death. No text on markers.
- **Nameplate only for the Warden and the champion / lord:** the existing boss bar. Plain names: "The Warden",
  "The Champion", "The Tyrant". Nothing over captains and elites but the icon.

## D. Making the specials stand out

Shared rules: specials are few, so extra attachments are fine, but run them through `EnemyBuilder` so each stays one
skinned renderer where it can. Aura = one pooled ground ring + 6 slow particles in the rank colour of section C, no
light. Emissive trim = eyes and weapon edge only. Weapons and props are never tinted (already the rule in `Enemy.cs`).
Guards of the Warden carry no marker: they are plain horde in a wedge.

**Pale Court** (cold bone, verdigris, grave green glow)

| Rank | Model | Scale | Dress and props | Glow |
|---|---|---|---|---|
| Bone Captain | `FantasySkeletons_02` (as now) | 1.3 (from 1.22) | `PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_Skeleton_HeavyArmor_Helmet_01`; `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Halberd_01`; tattered banner on the back: `PolygonDarkFantasy/Prefabs/Props/SM_Prop_Flag_Dark_Damaged_01` on the spine bone at 0.6 scale | pale eyes only |
| Necromancer (elite) | `PolygonDarkFortress/Prefabs/Characters/SM_Chr_Necromancer_01` (as now) | 1.3 (from 1.05) | `PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Staff_02`, staff head emissive | green ground ring |
| The Warden | **new, not the elite's body:** `PolygonDarkFortress/Prefabs/Characters/SM_Chr_Knight_01` in dark iron | 1.5 | `PolygonDarkFortress/Prefabs/Characters/Chr_Attach/SM_Chr_Attach_Helmet_05` (pick the most closed helm of 01..09), `PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_DarkLord_Cape_01`, `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Mace_02` | gold ring, slow |
| The Champion | **change from `FantasySkeletons_02`** to `PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Skeleton_HeavyArmor_01` | 1.6 | `Chr_Attach/SM_Chr_Attach_Crown_02`, `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Axe_Large_03`, two back banners (`SM_Prop_Flag_Dark_01`) | red ring, embers of bone dust |

If `SM_Chr_Knight_01` is already a lord body in `Library`, use `SM_Chr_Inquisitor_01` or `SM_Chr_Plague_Lord_01`
instead and note it. The Warden keeps the elite's attacks and stats rule (2x health, guards); only the body changes.

**Cinder Host** (black iron, ash skin, ember orange)

| Rank | Model | Scale | Dress and props | Glow |
|---|---|---|---|---|
| Ember Captain | `CH_Captain` (as now) | 1.3 (from 1.25) | `PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Mace_Large_01`; back banner `SM_Prop_Flag_Witch_Damaged_01` re-coloured to black and ember | ember eyes |
| Ash Witch (elite) | `CH_Witch` | 1.3 (from 1.05) | `PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_Witch_Crown_01`, `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Staff_01`; darker robe tint than the hurlers. Hurlers: no crown, no staff, scale 0.85 | violet-to-ember ring |
| The Warden | **new body:** `PolygonDarkFantasy/Prefabs/Characters/SM_Chr_Demon_Male_01` (if the roster shows it is already the thrall or captain source, use `SM_Chr_Gargoyle_01` at 1.5 with `Attachments/SM_Chr_Attach_Wing_02`) | 1.5 | `SM_Chr_Attach_Wing_03`, `PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Scythe_01`; built through the Cinder palette ramp like the other `CH_*` | gold ring + rising embers |
| The Tyrant (champion) | `CH_Tyrant` (as now) | 1.6 | `Chr_Attach/SM_Chr_Attach_Crown_03`, `SM_Wep_Axe_Large_05`; two burning back banners | red ring, heat embers |

Read test for both factions: in a still of 110 alive at the game camera, each special must be found within one second
without the marker (scale + silhouette + ring), and named by rank with it.

## Split

- **Core:** spawn-point picker (ring, 14 m, NavMesh, source preference, on-screen cap), tell delay and untargetable
  window, edge groups for surge / Warden, remove `kOther` and the all-province skeleton archer, the per-faction timer
  table in B, two runner kinds, Warden as its own kind per faction, model and scale changes in D, autotest lines
  (live tells, own-faction-only check: zero bodies of the other faction per battle).
- **World:** scatter and tag grave / bone-pile sources (Pale Court) and rift scars (Cinder Host) on the five
  battlefields; build the new bodies (runners, both Wardens, the Pale champion) with attachments through
  `EnemyBuilder`; refresh `enemy_roster.txt`.
- **UI:** the marker overlay (C), edge clamp for Warden / champion, surge edge arrow, boss-bar names.
- **VFX:** pooled dirt tell, rift tell, large crypt / great-rift entrance, rank ground rings, emissive trims; all within
  the budget in A.
- **Shots to hand back:** one spawn sequence per faction (3 frames), a surge edge, the marker line-up over a crowd, and
  a line-up of horde / captain / elite / Warden / champion per faction.
