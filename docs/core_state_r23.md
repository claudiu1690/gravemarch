# Core A state, round 23 (step 5, round 1): March comes back

Brief: `docs/briefs/r23_round1.md` (Core A), design `docs/briefs/r23_step5_spec.md` section 2. Test player:
`Builds/Player_r23_corea`. Status: **done; final round 23 build in `Build/`** (2026-11-22 23:03, lead's GO). Round 22's build kept in `Build_previous/`.

## The six Marches (Harrowmark)

Set in `Campaign` (`Campaign.Marches23`, applied after the map's anchors; `-oldbattles` keeps round 22's all-Hold map).
The anchors in the conquest scene say "Hold" for every province, so World's scene is not touched.

| Province | Kind | Faction | Road scene |
|---|---|---|---|
| Redwater Ford | Treasure | Cinder | Battle_Rimewatch |
| Hoarfell | Treasure | Pale Court | Battle_Rimewatch |
| Mirewake | Treasure | Pale Court | Battle_Blackfen |
| Scorchmoor | Treasure | Cinder | Battle_Cinderwick |
| Marrowgate | Lord | Pale Court | Battle_Blackfen |
| The Sanguine Stair | Lord | Cinder | Battle_Cinderwick |

Two Marches per road. Vesper Abbey stays a Hold. Gallowgate's neighbours are Cold Harrow (the fixed first battle, a Hold)
and Redwater Ford (a March); every province next to either of them (Blackfen, Graven Hollow, Emberford, Cinderwick,
Brandholt) is a Hold, so the first three battles from Gallowgate are two Holds and one March in any order.

## The rules (Scripts/BattleMarch.cs, rewritten)

- Road: the scene's route (measured 221 m on Blackfen, 231 m on Rimewatch). Three rune walls at 55 / 110 / 165 m of a
  220 m road, scaled to the scene's length; each closes the road (a wall only the hero meets, VFX's curtain) and wakes a
  40-strong ambush when the hero comes within 14 m: four pulses of 10, 5 s apart, on his side of the wall (one in five a
  ranged kind after the first pulse). It opens when 34 have fallen (a body that failed to spawn counts as fallen;
  stragglers more than 18 m away slip off after 15 s without a kill, so a kiting Hurler cannot hold the road).
- Site: captain + necromancer (Cinder: Ember Captain + Ash Witch, the faction's own kinds). A **Lord** province: the
  necromancer guards, then the Lord's duel is fought at the site (the existing duel, its ring at the site, the Sigil orb).
  A **Treasure** province: the vault opens at the site behind the guards (the existing vault ending).
- **XP only from what stands ahead, on a fixed budget.** Level L needs 20 L(L-1) XP in all (1,800 for level 10, 3,640 for
  14). Wall bodies pay 14 (3 x 40 x 14 = 1,680) and the two site guards 60 each: the walls and the site alone come to
  1,800, about level 10. The road between walls has a fixed pool of 46 bodies per stretch at 10 XP (4 x 46 x 10 = 1,840):
  a full clear is about level 14. Pursuers and the dead raised at the site pay 0 (`Enemy.noXp`, `Battle.KillXp`).
- Enemies ahead grow with distance, not time: health x(1 + 0.9 p) and damage x(1 + 0.4 p) with p = how far up the road
  they stand. The 20-seconds-standing rule and its "THE DEAD CLOSE IN / Keep marching" are gone.
- **The Pursuit** from 0:30: the province's faction, 28 m behind the hero (behind the start while he is near it), no XP,
  no loot. Alive: 4 at 0:30, +3 every 30 s, at most 36 (`Battle.PursuitTarget`). Pace 0.9 of the hero's run speed
  (`Enemy.speedAbs`, `Hero.RunSpeed`). **Enrage at 6:00:** pace 1.15, damage x1.5, +6 every 30 s, at most 60; from 8:00
  damage x1.25 every 30 s. Ends at the site (the pursuers recede) or in death. A pursuer left 60 m behind comes back in.
- Field places: off in a March (no shrines, Reliquary or altar; places are only created for Holds, so no Core C switch
  was needed).

## Contract (additive; UI told, and UI has switched to them)

`GameState.BattleKind` = "March"; `Objective01` = road progress (1 from the site fight on); `MarchWalls01` (float[3]),
`MarchWallsOpen` (bool[3]), `PursuitEnraged` (bool). Banners through `GameEvents.Banner`: at 5:00 an empty title with
the subtitle "The dead are gathering behind you." / "The demons are gathering behind you." (UI's small banner), at 6:00
the title "THE DEAD CLOSE IN!" / "THE DEMONS CLOSE IN!".

## VFX wiring (asked by the lead: VFX's own build was refused)

`GMFxPursuit.Mark(e)` on every pursuer spawn, `EnrageAll()` at 6:00 and `Enrage(e)` for pursuers spawned after,
`Unmark(e)` when one is despawned (outrun, or at the site). The optional SetMat rim was not added: VFX's driver re-applies
it. Hooks for the future: `Battle.PursuerSpawned`, `Battle.PursuitEnrage`, `Enemy.pursuer`, `Enemy.enraged`.

## Tuning made while testing (all in the player runs below)

- Pursuit: spawns paced (one batch of up to 3 per second, two per second once enraged); pursuer health grows with time
  (x(1 + (t - 30 s) / 110 s), and x the enrage damage factor once enraged) so a standing hero cannot mow them forever.
  **Enraged pursuers do not flinch**: before this a stalling bot flinched every wind-up and took 0 damage for 9 minutes.
- Walls: a body that fails to spawn counts as fallen; stragglers more than 18 m away slip off after 15 s without a kill
  (a Cinder wall had stalled 128 s on two kiting Hurlers). Ranged bodies per wall 0 / 2 / 4 (the Sanguine Stair, a
  depth-4 Cinder Lord, was lost at wall 1 to six Hurlers before).
- Site: the two elite guards at x1.0 health (was x1.3; the Cinder vault was lost to the Ash Witch's bolts).

## Results (player `Builds/Player_r23_corea`, seed 1, 1600x900, autotest; shots under `docs/shots/round23/corea/`)

| Run | Province | Kind | Result | Time | Level | fps avg / 1% low | XP road / pursuers / raised |
|---|---|---|---|---|---|---|---|
| run6/pale_treasure | Mirewake (Blackfen road) | Pale Treasure | won | 2:05 | 13 | 60 / 60 | 3173 / 0 / 0 |
| run6/cinder_treasure | Redwater Ford (Rimewatch road) | Cinder Treasure | won | 3:49 | 13 | 60 / 60 | 3144 / 0 / 0 |
| run6/cinder_lord | The Sanguine Stair (Cinderwick road) | Cinder Lord | won; the duel at the site won (254 s) | 7:16 | 12 | 60 / 60 | 3013 / 0 / 0 |
| run3 (one build earlier) | Marrowgate (Blackfen road) | Pale Lord | won; the duel at the site won (62 s) | 3:19 | 12 | 60 / 60 | 0 from pursuers |
| run7/stall_pale | Mirewake, `-marchstall` (the bot never walks up the road) | stall | **died at 6:40**, 40 s after the enrage | 6:40 | 5 | 60 / 60 | 460 / **0** (887 pursuers killed) / 0 |
| run7/stall_cinder | Redwater Ford, `-marchstall` | stall | **died at 6:42** | 6:42 | 6 | 60 / 60 | 670 / **0** (843 killed) / 0 |
| run7/hold_coldharrow | Cold Harrow | Hold (unchanged) | won | 6:06 | 13 | 60 / 55 | (Hold) |

0 exceptions in every log. A full clear lands at level 12-13 (the budget's level 14 is reached only if every road body
is killed; the bot walks past some), and a stall cannot farm: pursuers paid 0 XP in every run.

Proof shots in the player (game camera, real battles):
- March start, each wall (ambush), the site: `run6/<run>/07m_march_start.png`, `07m_ward_1..3.png`, `07m_site.png`,
  for both factions (cinder_lord / cinder_treasure, pale_treasure).
- The Lord duel at the site: `run6/cinder_lord/10_duel.png`, `10_duel_b.png`, `04_battle_366s.png`.
- The enraged Pursuit in a real battle: `run7/stall_cinder/04_battle_366s.png` (magenta demons, "MARCH TO THE BLOOD
  MUSTER"), `run7/stall_pale/04_battle_366s.png`.
- VFX's staged sheet in the same player: `fxsheet/pursuit_cold_harrow/` and `fxsheet/pursuit_cinderwick/`
  (`pursuit_1min_*`, `pursuit_enraged_captain_*`), and the enrage colour options `fxsheet/enrage_*/`. Seen: the enraged
  magenta reads strongly next to the captain; the 1:00 wisp on non-enraged pursuers is hard to see at the game camera
  (`pursuit_1min_high.png` shows plain skeletons): VFX to judge.

## Texts per faction (lead's ask: never "the dead" in a Cinder March, never "Host")

Every March text I set, Pale / Cinder: ambush "The dead bar the road. Break them to march on." / "The demons bar the
road. ..."; 5:00 "The dead are gathering behind you." / "The demons are ..."; 6:00 "THE DEAD CLOSE IN!" / "THE DEMONS
CLOSE IN!"; the Lord's site and the vault win "THE DEAD FALL BACK" / "THE DEMONS FALL BACK"; the Hold banner and "THE
DEAD / DEMONS CHARGE" too. Faction-free: "MARCH TO THE <site>", "THE ROAD IS OPEN" / "March on.", "THE LAST WALL FALLS",
"THE <site> IS GUARDED", "BREAK THE GUARDIANS OF THE <site>". Seen in the player: "The demons bar the road" at the
Sanguine Stair's first wall (`run6/cinder_lord/07m_ward_1.png`), "BREAK THE GUARDIANS OF THE BLOOD MUSTER" at its site.
No new text uses "Host" (the code's `Host` is a property name). **Already there, not mine to rename:** the Cinder
necromancer's kind name is "Ash Witch of the Cinder Host" (Enemy.cs) and the faction string is "Cinder Host"; if
either reaches the screen (an elite name bar, the province panel) the owner may read "Host". Left as is while the
faction name question is open.

## Core B's aim change (CameraRig.CursorAims) re-checked

In all the runs above the hero fights with auto-aim on (the HUD shows AUTO-AIM ON) and hits; no aim regression seen.
VFX's slash sheet drives the hero in manual mode with a fixed aim forward and every swing went forward. **Not
covered:** aiming with a real mouse at each zoom; no autotest can move the cursor, so that needs a human hand.

## VFX slash height, checked in this player

VFX's `GMFxSheet` could not fire a swing: it set `hero.autopilot = false`, so `Hero.ReadPlayer` cleared the scripted
attack every frame (the first sheet run, `fxsheet/slash_*`, shows no arcs). I changed that one line to `true`, as
ClipCapture does (`FX/Runtime/GMFxSheet.cs`, Stage; VFX told through the lead). Rerun `fxsheet2/`: `seq_<weapon>_third.png`
and `seq_<weapon>_high.png` (16 frames round the first two swings, all four weapons). In close third person the arc
now sits at the blade (sword at waist to chest; the greatsword's front passes at the hip, its far edge reaches the
enemies' shoulders in perspective, no longer above their heads); at the war-table zoom it lies flat round the hero.

## Final build (lead's GO, 2026-11-22)

`GMCoreBuild.PlayerR23Final` (new): GMR21C.Prepare, the gear looks, `Generate` (registers every FX_Sigil_* prefab,
VFX's `pursuit_wisp` / `pursuit_wisp_enraged` included), GMR20.TypeCheck, GMUIPrefabCheck, then `Build/Gravemarch.exe`.
BuildExe mirrored `Build/` (round 22, 2026-11-21 19:30) into `Build_previous/` first (robocopy exit 1 = copied; no
Gravemarch.exe was running). Log `docs/core_r23_final_build.log`: Succeeded, 1766.9 MB, 0 errors.

| Folder | Assembly-CSharp.dll | What |
|---|---|---|
| `Build/` | 2026-11-22 23:03 | round 23: March + Pursuit, all lanes' r23 code (VFX GMFxPursuit, magenta EnrageColour, pursuit prefabs, slash fix; UI banners, objective fit, road bar, province cards; Core B camera) |
| `Build_previous/` | 2026-11-21 19:30 | round 22 |

### Smoke test from `Build/Gravemarch.exe` itself (seed 1, `docs/shots/round23/corea/final/`)

| Run | Province | Result | Time | Level | fps avg / 1% low | XP from pursuers | Exceptions |
|---|---|---|---|---|---|---|---|
| march_pale | Mirewake (Pale Treasure) | won at the site | 1:56 | 13 | 60 / 60 | 0 | 0 |
| march_cinder | Redwater Ford (Cinder Treasure) | won at the site | 2:57 | 12 | 60 / 60 | 0 | 0 |
| march_cinder_ui (UI shots on) | Redwater Ford | won | 2:48 | 12 | 60 / 60 | 0 | 0 |
| stall_cinder (`-marchstall`) | Redwater Ford | died at 7:06, past the enrage | 7:06 | 7 | 60 / 55 | 0 (930 killed) | 0 |
| stall_pale_ui (`-marchstall`, UI shots) | Mirewake | died at 6:30 | 6:30 | 5 | 60 / 60 | 0 (884 killed) | 0 |
| stall_cinder_ui (`-marchstall`, UI shots) | Redwater Ford | died at 6:14 | 6:14 | 5 | 60 / 60 | 0 (758 killed) | 0 |
| hold | Cold Harrow (Hold) | won | 6:06 | 14 | 60 / 54 | (Hold) | 0 |

Checked in the shots:
- Enraged pursuers, magenta: `final/stall_cinder/04_battle_366s.png` (demons, real battle) and in the Pale stall's
  6:00 shot. **Next to a red captain:** in a real March the captains stand only at the site, and the Pursuit recedes
  there, so the two never meet in play; the side-by-side is VFX's staged sheet in the r23 player
  (`fxsheet/pursuit_*/pursuit_enraged_captain_*.png`, same code as Build/).
- The road bar (three wall locks, the site flag, %): every March shot, e.g. `final/march_pale/07m_ward_2.png`,
  `final/ui_march_cinder/road_1_start.png`, `road_2_after_wall1.png`, `road_3_site.png`.
- 5:00 and 6:00 banners readable: `final/ui_stall_pale/banner_500_small_2.png` ("The dead are gathering behind you.")
  and `banner_600_big_3.png` ("THE DEAD CLOSE IN!"); the Cinder pair `final/ui_stall_cinder/banner_500_small_2.png` ("The demons are gathering behind you.") and
  `banner_600_big_4.png` ("THE DEMONS CLOSE IN!"), cropped side by side in `final/cinder_banners_crop.png`.
  Damage numbers can float over the banner in a big fight (UI's call).
- A demon March's win text: `final/ui_march_cinder/banner_other_the_demons_fall_back_6.png` ("THE DEMONS FALL BACK /
  The vault lies open."). Every other banner of that March is in the same folder (ambush, road open, last wall, the
  Blood Muster guarded / taken, the vault).
- Province cards: `final/ui_march_cinder/map_card_march_redwater.png` ("March - Treasure"). **"Host" is on screen
  there** (not my text): the card's "Faction: Cinder Host" and the map legend "red line is the Cinder Host". Left for
  the owner's faction-name decision.
