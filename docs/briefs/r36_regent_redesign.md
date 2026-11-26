# Round 36: the Pale Regent as a knight-king (Fable, 2026-11-26)

_For the Regent lane (Codex + Opus). Owner note 10: "it needs to look more epic, like a knight... now it looks like a
golem, teal, it looks bad." Design only. Part names were checked to exist under `Assets/Synty`; the only render I saw
is the grey Sidekick line-up `docs/shots/preview/knights.png`, so colours and fit are **start values** and the line-up
decides. Looks only: no change to his health, attacks, ward, banner-bearers or the ending._

## What he is today
`Dressed` entry `PaleRegent` in `Core/Editor/GMCoreBuild.cs` (line 1048): Dark Fortress `SM_Chr_Colossus_01` at x1.6
with Dark Fortress `SM_Wep_Sword_01` (x1.15, blue-violet glowing edge, round 30). The Colossus is a lumpy blue-green
giant: that is the "golem". The sword was the owner's own request in round 30 and **stays**.

## What he must read as
**A dead king in full plate who still holds court.** Tall, upright, armoured head to foot, crowned, cloaked, a
greatsword longer than the hero is tall. From the high camera: a ring of crown points, two wide shoulders, a long cape
behind, a long bright blade in front. Twice the hero's height, not three times: a man, not a monster.

## Option 1: the Crowned Knight (Sidekick)  **(my pick)**

- **Body:** Sidekick `SidekickCharacters/Characters/FantasyKnights/FantasyKnights_03/FantasyKnights_03.prefab`, the
  whole outfit as it comes: **closed helm with a crown ring built into it**, spiked layered pauldrons, breastplate,
  long tabard to the knee, full arm and leg plate. (Third figure in `docs/shots/preview/knights.png`.) No face is
  shown: the helm stays closed.
- **Cape:** Dark Fantasy `Characters/Attachments/SM_Chr_Attach_DarkLord_Cape_01` seated on the upper chest bone,
  scaled to reach his calves (about 2.2 m long at his size), merged or covered by hit flash / frost / death fade like
  the round 35 props. If it clips through the pauldrons, drop it 8 cm and narrow it 10% before giving up on it.
  Fallback: the cape part of `FantasyKnights_02` through the Sidekick part swap.
- **Crown, only if the helm's ring is lost from the high camera:** Dark Fortress
  `Characters/Chr_Attach/SM_Chr_Attach_Crown_02` over the helm at about x1.25, tarnished gold. Check the line-up first;
  do not stack two crowns if one reads.
- **Sword:** unchanged: Dark Fortress `SM_Wep_Sword_01` with the `enemy_weapon_regent` material (blue-violet edge and
  skull). Scale it so the blade tip stands **2.7 m** from the grip (longer than the hero's 1.64 m head height by a
  clear metre). Two-handed grip as today (`TwoHandGrip`).
- **Scale:** start **x1.85**, so the top of the crown is at about **3.3 m** (the hero's head is at 1.64 m). Then
  adjust until his shoulder height matches today's Regent within 10 cm, so the ward ring, the sweep's reach, the hit
  volume and the health-bar anchor need no retuning.
- **Rig:** Sidekick humanoid, the same rig family as the hero and the skeleton horde. His clips (`sweep`, `l_leap`,
  walk, the death held on its last frame for the ending) retarget as they are. See `r36_enemy_animations.md` for his
  own clip set.
- **Model keys stay as they are** (the `Dressed` key `PaleRegent`, and `"Colossus"` in `EnemyKind.Colossus.models`
  in `Enemy.cs`, whichever the Library resolves him by: only the body behind the key changes), so `BattleRegent`, `Horde` ("regent" behaviour), `GMFxRegent`, the ending
  (`RegentEnding*`, the dust that leaves his body, the sword left standing) and the audio events find him unchanged.

### Colours (recolour the Sidekick colour map the way the gear looks do, `T_FantasyKnights_03ColorMap.png`)
| Part | Hex | Note |
|---|---|---|
| Plate, main | `#D8CFB8` (bone ivory) | the "pale" in Pale Regent; warm, never grey |
| Plate, shadowed layers and mail | `#2B2E44` (blue-black steel) | under-plates, joints, gorget |
| Trim, crown, pommel, buckles | `#B8923C` (tarnished gold) | smoothness 0.55 so it glints; all other plate 0.35 |
| Tabard and cape, outside | `#1F2F72` (royal blue) | the same blue as the Keep's runner and dais cloth |
| Cape lining, tabard edge | `#C9B37A` (pale gold thread) | a thin edge only |
| Leather, straps | `#3A2A22` | |
| Visor slit | `#3DFF8A` (the Court's wight green), emissive x2 | two small points of light: the only green on him |
| Body self-light | emission 0.07 of his own texture, as round 30 | keeps him readable under the braziers |

- **Share of the figure, by eye from the high camera:** ivory about 50%, royal blue 25%, blue-black 15%, gold 10%.
  Green is two pixels. **No teal, no mint.** If he reads mint under the green braziers again, the fix is the lighting
  on the dais (see `r36_pale_keep_hall.md`: his dais is lit pale gold and moon blue), not his colours.
- Red: none on the model. He keeps the boss's red ring and health bar as every boss does. Magenta stays for the enrage
  only: in the enrage his visor and the sword's edge turn magenta, nothing else.

### Silhouette checks (black shape, high camera, beside the hero, a Lord, the Warden and the Champion)
1. He is the tallest figure and the only one with **crown points plus cape plus a blade longer than himself**.
2. The Warden (Dark Fortress Knight, x1.5) is the nearest shape. The Regent must differ by the cape, the crown ring
   and the ivory plate; if the two still read alike in black, widen his pauldrons (the Sidekick shoulder parts scale
   separately) by 15%.
3. The hero's own knight armour comes from the same Sidekick family (`gear_k*`). The Regent must never be taken for a
   big hero: ivory-and-blue is not offered to the hero (check `GearLooks`; if any hero look is ivory with a blue
   tabard, shift the Regent's tabard to `#3A1F5E` deep violet).

## Option 2: the Skeleton King (Dark Fantasy heavy armour)

- **Body:** Dark Fantasy `SM_Chr_Skeleton_HeavyArmor_01` with `SM_Chr_Attach_Skeleton_HeavyArmor_Helmet_01`, **open
  skull face showing**, at x1.75.
- **Crown:** Dark Fortress `SM_Chr_Attach_Crown_02` on the helmet, tarnished gold `#B8923C`.
- **Cape:** `SM_Chr_Attach_DarkLord_Cape_01`, royal blue `#1F2F72`, as option 1.
- **Colours:** bone `#D8CFB8`, armour blue-black `#2B2E44` with gold trim `#B8923C`, eye sockets wight green.
- **Sword, scale target, key, rig:** as option 1 (this body is already built as a humanoid for the Champion).
- **For:** the cheapest build (the body is in the pipeline), and a skull under a crown says "dead king" at once.
- **Against:** it is **the Champion's body** (`PaleChampion`, x1.55), so the two would be told apart only by crown,
  cape and sword; a skeleton is thinner than a plated knight, so he looks less massive; and the owner asked for "a
  knight", which option 1 is and this is only partly.

## Why option 1
It is the only owned body that is a full-plate knight with a crown already modelled into the helm, it is on the
best-supported rig, and no enemy uses it. The Colossus body goes back in the box for a later tier.

## Small things that sell "epic" (looks only, cheap)
- **Idle on the dais:** both hands on the pommel, sword point-down in front of him, cape still. Use the standing
  two-hand idle named in `r36_enemy_animations.md`. He does not shuffle.
- **Coming down:** when the banner falls he lifts the sword to his shoulder and walks, never runs.
- **Dust:** the bone dust his sword already sheds stays; add the same dust from the cape hem (one small emitter).
- **Throne:** in the new hall he starts **seated or standing before the throne**; standing is enough this round.

## Proof before the owner sees it
1. Line-up from the player build, low camera and high camera, and the same as black silhouettes: hero, old Regent,
   new Regent, the Warden, the Champion, a Lord.
2. Three stills in the real fight on the Pale Keep: warded on the dais, mid-sweep in a duel, enraged (magenta visor
   and edge only).
3. A check that hit flash, frost, the red boss ring, the enrage tint and the ending's dust-and-sword sequence all still
   work on the new body, cape included.
4. Report whatever fell back (cape, crown, colours) and why.
