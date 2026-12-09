# Knight Paths: effect plan after the owner's sandbox review

2026-12-07 · creative brief for the lead · docs only, nothing is wired by this file

The owner played the Path sandbox and rejected 19 looks. This file gives each one a new concept, planned moment
by moment the way the base skills were planned in `step8_build.md` section 9, with owned candidates for the lead
to render on a Gate 0 audition sheet **before** anything is wired. The candidate table is section 4.

Sources read: `docs/briefs/knight_forks_design.md` (skill sections and "Effect pieces"), `docs/briefs/step8_build.md`
9.1 to 9.3, `docs/vfx_distinct_audit.md` (ledger and the "Prefab → effect keys" table),
`Core/Scripts/Editor/KnightFxBuild*.cs`, `Core/Scripts/KnightFx.cs`, `KnightFxFork.Lane2/3/4.cs`.

---

## 1. The 19 notes mapped

| # | Owner's words (short) | Skill · side | Keys at fault today |
|---|---|---|---|
| 1 | Sundering Blow: "don't even know what those are" | Weapon Attack (`cleave`) · Path B | `cleave.b.wave` |
| 2 | Blood Tide looks the same as the base | Red Harvest (`harvest`) · Path A | `harvest.a.drag` |
| 3 | Flying Blades: not a blade; coming back looks glitchy | Red Harvest · Path B | `harvest.b.blade` |
| 4 | Rime Wake: "that ice looks bad" | Rime Sweep (`rimesweep`) · Path A | `rimesweep.ground`, `rimesweep.a.crystals` |
| 5 | Avalanche: "looks like nothing happens" | Shatterblow (`shatterblow`) · Path B | `shatterblow.b.spray` |
| 6 | Frost Road: "blue spikes, I don't like it" | Rime Stomp (`rimestomp`) · Path B | `rimestomp.b.road`, `rimestomp.b.trail` |
| 7 | Marking Thrust base: same spike as Frost Road, brown | Marking Thrust (`markingthrust`) · **BASE** | `markingthrust.foe` |
| 8 | Black Lane: smoke "extremely bad" | Marking Thrust · Path B | `markingthrust.b.soot` |
| 9 | Final Stroke: one slash, behind the character | Headsman's Leap (`headsmansleap`) · Path A | `headsmansleap.a.cut` |
| 10 | Long Leap: effect behind the character | Headsman's Leap · Path B | `headsmansleap.b.streak`, `.b.dust` |
| 11 | Dooming Blow: "textures that appear" | Dooming Blow (`doomingblow`) · **BASE** | `doomingblow.star`, `.feet`, `.strand` |
| 12 | Spreading Doom: barely any effect, odd crystals | Dooming Blow · Path A | `doomingblow.a.mark`, `doomingblow.spread` |
| 13 | Death Sentence: same | Dooming Blow · Path B | `doomingblow.b.mark`, `doomingblow.b.end` |
| 14 | Planted Circle: a halo, no texture | Grave Circle (`gravecircle`) · Path B | `gravecircle.b.rim`, `.b.columns` |
| 15 | Bloodlust: opaque smoke | War Cry (`warcry`) · Path A | `warcry.mouth` (replayed on each kill) |
| 16 | Commanding Roar: "don't know what to say" | War Cry · Path B | `warcry.b.mouth`, `.b.streaks` |
| 17 | Grave Quake: a stone in the middle of the bones | Grave Quake (`gravequake`) · **BASE** (and Path A, which draws the base) | `gravequake.primary` |
| 18 | Bone Garden: four untextured crystals | Grave Quake · Path B | `gravequake.b.spikes` |
| 19 | Second Ward: untextured solid smoke, "looks like a bug" | Bulwark (`bulwark`) · Path A | `bulwark.a.plate` |

Notes 7, 11 and 17 are on base skills. Crimson Aegis, Rending Flurry, Bonebreaker and the other sides not listed
were not rejected and are not touched here.

---

## 2. Why these failed, and the rules every pick below follows

I read the materials of every prefab bound today and of every candidate below (material file, texture slots,
mesh). Three families of art cause most of the 19 notes.

1. **Our own Hewn set has no textures.** Every `Assets/Gravemarch/FX/Hewn/FX_Hewn_*.prefab` draws flat faceted
   meshes (`M_Shard`, `M_SpikeBurst`, `M_SpikeBurstSmall`, `M_Thorn`, `M_ThornCrown`, `M_ObeliskRing*`) with
   `Hewn_*.mat` on the `GMFxFacet` shader: no texture slot is filled. That is notes 5 (`FX_Hewn_zone_hex` chips),
   6 (`Knight/FrostRoadCrystals`, a Hewn variant on `M_SpikeBurstSmall`), 7 (`FX_Hewn_curse_hit`, the **same**
   `M_SpikeBurstSmall` mesh, which is exactly what the owner saw), 12 (`FX_Hewn_curse_mark`, a thorn crown) and
   18 (`FX_Hewn_missile_hex`, the `dart` thorn). **Hewn is not used for anything below.** The Brushwork set
   (`FX/Brushwork/`) has textures, but they are single brush sprites, and the owner read them as bad smoke
   (note 8) and as a bug (note 19); it is not used either.
2. **Synty Particle FX smoke, steam, fog and blasts are untextured sphere meshes.** `FX_CannonShot_01`,
   `FX_Smoke_Black_*`, `FX_Smoke_White_*`, `FX_Steam_*`, `FX_Fog_*`, `FX_Grenade_Smoke_*`, `FX_Fire_Explosion_01`
   and the `Dust` layers inside the `FX_Shard*` prefabs all draw `FX_Sphere*` or `SM_Particle_Smoke_01` meshes
   with `FX_Default_*`, `FX_Material_01` or `FX_VertexLit_Blended_*`: no texture. That is the "opaque smoke" of
   note 15 (the War Cry breath, replayed on every kill), the "untextured" look in notes 12 and 13, and half of 16.
   The same is true of Dark Fantasy `FX_Wind_Streaks_01` and `FX_Incense_01` (`Blank_01`) and of
   `SM_Env_Fog_Ring_01` used as a rim (note 14). **None of these is a candidate.** Where a candidate prefab
   contains such a layer, the table names the layers to keep and the rest are switched off on the copy.
3. **The add-on replaced the skill instead of joining it.** The uniqueness pass masked the base layers on many
   Path sides (the audit's cast map: Black Lane, Avalanche and Death Sentence mask the base blade; Final Stroke
   and Long Leap drop the landing burst; Bone Garden drops the crack; Planted Circle masks the rune circle). The
   owner's "the base looks much more busy and nice" in notes 5, 9, 10, 14 and 18 is this. **A skill's own base
   layers are that skill's art: a Path keeps them unless its verb removes them.** Uniqueness is between skills
   and against enemies, which is the owner's rule; it was never between a skill and its own Path.

Rules for every pick:

- **Owned art only**, checked by path. Kevin Iglesias effects are Built-in pipeline and are excluded.
- **Texture gate.** A layer whose material has no texture is rejected. Two exceptions, because the owner already
  likes them in base skills: the bone spikes of Grave Quake (`GMFxBone`) and the ice of base Shatterblow
  (`FX_Ice_01`). They are used only inside their own skill.
- **Recolour** as `step8_build.md` 9.1 says: copy the prefab (and for All In 1 and Synty props, the material) into
  `Assets/Gravemarch/FX/` (a `Paths/` folder keeps them together), change colour properties on the copy only. Never strip or swap a Synty shader.
  A Synty prop marked "none" in the tint column keeps its shipped material untouched.
- **Palette.** Steel (0.78, 0.82, 0.86) with a gold edge (0.85, 0.68, 0.32). Frost white (0.86, 0.94, 1.0) over
  ice blue (0.55, 0.78, 0.95). Hex is soot (0.06, 0.055, 0.05), brass (0.72, 0.55, 0.24) and bone
  (0.88, 0.84, 0.72). Blood is dark wine (0.36, 0.05, 0.07) with a pale edge. Dust (0.59, 0.51, 0.39). No purple,
  magenta or pink anywhere; no red outside the wine of the Blood skills. Several candidates ship orange, pink,
  green or blue: every one is recoloured on its copy, and one that will not take the palette is dropped at Gate 0.
- **No ground arrows or chevrons, no solid rings, no flat discs, no opaque smoke.** Round All In 1 "area" bases are
  used only as small overlapping patches or masked, never as one clean ring.
- **In front of the hero.** Every directional piece is placed from the hero's position plus his aim, at the
  weapon's contact point or beyond it, and faces the aim. Nothing is placed at a negative distance along the aim.
  The Gate 0 sheet shows each directional piece with the hero in frame from camera C so this is checked by eye.
- **Motion matches the verb**, stated in the first line of each note.
- **A rejected look gets a new concept.** Nothing below is the old effect made bigger.
- **Unique.** No candidate prefab is offered to two skills. Each was checked against the audit ledger and the
  Knight, Sorcerer and enemy bindings. The exceptions, all deliberate, are listed in section 5.
- **Camera C.** Each plan has at least one layer taller than 1 m or wider than 2 m so it reads over a crowd, and
  at least one ground layer so it reads on an empty field. Gate 0 renders both: 25 foes, and none.

---

## 3. The plans

Candidate IDs (1a, 1b …) point to the table in section 4, which has the full path, the layers to keep, scale and
tint. "Kept" means a base layer of the same skill, unchanged unless a scale is given.

### Note 1 · Sundering Blow (Weapon Attack, Path B)

**What the player sees:** on the third swing the blade's edge leaves the sword and rolls forward through the
crowd, an upright steel crescent as tall as a man, 6 m. **Verb: rolls.**

Base has 2 layers (`weapon.slash`, `weapon.hit`). Path A has 3. This plan has 5.

| Moment | Layer | Candidates |
|---|---|---|
| Wind-up | `weapon.slash` | kept: the normal finisher arc, no circle |
| Release, on the contact frame, at the blade tip, 1.2 m ahead of the hero | `cleave.b.release`: a bright steel edge snapping off the blade | 1a, 1b, 1c |
| Travel, 6 m at 14 m/s | `cleave.b.wave`: one upright crescent, 2.2 m tall, slid along the aim; it does not grow or shrink | 1d, 1e, 1f |
| Travel, under it | `cleave.b.wake`: dust and grit kicked off the ground every metre, so the path stays visible for 0.4 s after the wave has passed | 1g, 1i |
| Impact, at 2.5 m and 5.5 m | `cleave.b.hit`: a steel-and-gold spark burst at chest height on each foe hit; `weapon.hit` kept on the foes | 1j, 1l |
| End, at 6 m | the crescent thins and breaks into its own sparks over 0.15 s; no pop, no second shape | the wave's own spark layer |

Sundering Verdict (last card): three waves at -20°, 0°, +20°; the same pieces, the side waves at 0.85.

**Rejected:** `cleave.b.wave` = `FX_ShardVine_Explosion_01`, a moving wall of **vine and thorn meshes**. Nothing
about it says "sword" or "shockwave", which is the owner's "I don't even know what those are". Also rejected: the
other three sandbox audition picks (`FX_Grenade_Explosive_01`, `FX_Wind_Hard_01`: sphere smoke; `Spatial section`
is moved to note 12 where its dark burst fits).

1d (`Slash wave`) is the one prefab in the pack built as a travelling blade wave and was the design's first pick.
It is still the library key `k_wave`, called from `Hero.cs:1269` (legacy full-circle swing) and `Skills.cs:69`
(only when the hero is **not** the kit Knight). The lead confirms the first call cannot run for the kit Knight; if
it can, 1e or 1f is used.

### Note 2 · Blood Tide (Red Harvest, Path A)

**What the player sees:** before the blade turns, the ground itself pulls: dark wine streaks race inward from 7 m,
the crowd slides in on them, and the spin lands in a low whirlpool of blood. **Verb: drags in.**

Base has 2 layers (`harvest.primary`, `harvest.foe`). This plan has 5.

| Moment | Layer | Candidates |
|---|---|---|
| Gather, 0.25 s before the spin | `harvest.a.drag`: streaks flat on the ground, running **inward** from 7 m to 1.6 m, open-ended (no closed circle) | 2a, 2b, 2c, 2d |
| Gather, on each dragged foe (up to 10) | `harvest.a.skid`: a low wine splash at the feet, thrown back along the drag, so each slide is seen | 2e, 2f, 2g |
| Spin | `harvest.primary` kept; under it `harvest.a.pool`: a low turning wine whirl, 3.5 m, turning with the blade | 2h, 2j |
| Impact | `harvest.foe` kept | |
| End | the pool spreads 0.5 m and sinks over 0.4 s | the pool's own fade |

**Rejected:** `harvest.a.drag` = `Slash Venom`: one more slash, drawn in the same place and time as the base
spiral, so the side read as the base (the owner's note). The new drag comes **before** the spin and covers four
times the area; the pool keeps it different during the spin.

### Note 3 · Flying Blades (Red Harvest, Path B)

**What the player sees:** six real swords spin out of the spiral, each trailing a thin wine arc, fly 8 m through
the crowd and bury themselves in the ground. **Verb: throws.**

| Moment | Layer | Candidates |
|---|---|---|
| Spin | `harvest.primary` kept at full life (today it is cut to 0.7) | |
| Launch, on contact, at the six leaving points on the spiral, 1.2 m from the hero | `harvest.b.launch`: one steel glint each | 3h, 3i, 3j |
| Travel, 8 m at 16 m/s | `harvest.b.blade`: a **sword mesh**, blade flat to the ground at chest height, turning twice a second like a thrown blade | 3a, 3b, 3c, 3d |
| Travel, on each blade | `harvest.b.trail`: a thin wine arc following the blade tip, one half-turn long | 3e, 3f, 3g |
| Impact, each foe cut | `harvest.b.cut`: a short wine splash across the foe, along the blade's path; `harvest.foe` kept at 0.2 on the first foe only | 3k |
| End, at 8 m | the blade tips point-down, sticks in the ground, stands 0.25 s and sinks; a small puff where it lands. **It never moves backward.** | 3m |
| Homecoming card only | at 8 m the blade hangs 0.1 s, **turns in a visible arc** (0.2 s, 1.5 m wide) and flies to the hero; the launch glint plays in his hand as each arrives | same pieces |

**Rejected:** `harvest.b.blade` = Hovl `Sword Slash 12`: a slash smear, not an object; six of them read as six
small copies of the base spiral ("doesn't look like a blade"). I did not trace the "coming back before they
disappear" glitch to a line of code; the art is a slash sprite held alive and slid by the lane
(`FlyingHarvestBlade`, `HoldParticles`), so any reverse move shows as the whole smear sliding backward. A mesh
with an authored end (stick and sink) and an authored turn (Homecoming only) removes the case.

The swords are Dungeon Realms weapon models that no hero, enemy or arena script names (checked by file name
across `Assets/Gravemarch`).

### Note 4 · Rime Wake (Rime Sweep, Path A)

**What the player sees:** where the blade passed, the ground stays white: a band of hoarfrost with cold breath
rising off it for 3 s. Foes that stand in it are bitten. **Verb: leaves behind.**

Base has 2 layers. This plan has 6 (the base slash is shown again; today the Path masks it).

| Moment | Layer | Candidates |
|---|---|---|
| Wind-up and sweep | `rimesweep.primary`, `rimesweep.foe` | kept |
| Lay, behind the blade as it sweeps (the patches appear in sweep order over 0.12 s) | `rimesweep.a.frost`: five overlapping frost patches, uneven sizes 0.9 to 1.3 m, along the arc at the sweep's reach. Patches, not one arc mesh and not a ring | 4a, 4b, 4c, 4d |
| Linger, 3 s | `rimesweep.a.mist`: knee-high cold breath rising off the patches, see-through | 4e, 4f, 4g |
| Linger, 3 s | `rimesweep.a.motes`: slow snow motes in the air above the strip, up to 1 m | 4h, 4i, 4j |
| Tick, every 0.5 s on each foe inside | `rimesweep.a.bite`: a small white snap at the shins | 4k, 4l |
| End | the patches shrink toward their centres over 0.5 s, the mist stops first | own fade |

**Rejected:** `rimesweep.ground` = `Knight/RimeWake` (a prefab variant; I could not read its layers one by one)
with `rimesweep.a.crystals` =
`FX_ShardMagic_Shooting_01` crystal shards (`FX_Ice_02`, no texture) standing as a fringe. It read as plastic
spikes on a flat strip. The new wake has no spikes at all.

### Note 5 · Avalanche (Shatterblow, Path B)

**What the player sees:** every foe that shatters throws a low, wide surge of ice and powder along the ground
into the foes behind it; frozen foes it reaches shatter too, so the surge runs through the crowd. **Verb:
cascades.**

Base has 4 layers (`.blade`, `.primary`, `.foe`, `.frozen`). This plan has 7.

| Moment | Layer | Candidates |
|---|---|---|
| Wind-up and blow | `shatterblow.blade`, `shatterblow.primary` | kept (today the Path masks the blade) |
| Shatter, on each shattered foe | `shatterblow.frozen` kept at **1.2** (today the Path shows two small bursts) | |
| Travel, 5 m, fanned ±40° away from the hero, 0.3 s | `shatterblow.b.surge`: the base's own ice row (`shatterblow.primary`) at 0.8, one down the middle of each fan | same-skill layer |
| Travel, with it | `shatterblow.b.powder`: a rolling front of white powder, 0.5 m tall, 2.5 m wide at the far end | 5a, 5b |
| Travel, with it | `shatterblow.b.blocks`: six fist-to-head-sized ice blocks tumbling along the ground inside the front | 5d, 5e, 5f, 5g |
| Impact, each foe a shard stops at | `shatterblow.foe` kept | |
| Chain | each further shatter repeats all of the above 0.06 s later, so the surge is seen to travel from foe to foe | |
| End | blocks sink into the ground over 0.3 s; the powder hangs 0.4 s and thins | own fade |

**Rejected:** `shatterblow.b.spray` = `FX_Hewn_zone_hex`, its `chips` layer only: a handful of untextured grey-blue
flakes, with the base blade masked. That is the owner's "two tiny ice explosions". The base effect is now the
**floor** of this side and the surge is added on top.

### Note 6 · Frost Road (Rime Stomp, Path B)

**What the player sees:** the stamp does not go round; a white crack of ice races 8 m straight ahead with cold
rolling along it, and the first foe on it is frozen solid. **Verb: runs ahead.**

Base has 4 layers (`.boot`, `.spray`, `.tongue`, `.foe`). This plan has 6.

| Moment | Layer | Candidates |
|---|---|---|
| Stamp | `rimestomp.boot` kept at the boot, on the aim side | |
| Travel, 8 m in 0.2 s, starting 0.6 m ahead of the hero | `rimestomp.b.road`: a frost fissure laid tile after tile (1.6 m each, 0.04 s apart), white with an ice-blue core, lying **in** the ground | 6a, 6b |
| Travel, on it | `rimestomp.tongue` kept, laid in a row along the line: the base's low white tongues, now all pointing one way | same-skill layer |
| Travel, on it | `rimestomp.b.glint`: one cold glint per tile as it lands | 6d, 6e |
| Impact | `rimestomp.foe` kept on each foe on the line; the frozen foe shows the game's frozen status look | |
| End, at 8 m | `rimestomp.spray` kept, at the far end only; optional `rimestomp.b.cap`: a knee-high lump of frosted ice that rises and sinks in 1 s | 6f, 6g, 6h |
| Cold Trail card, 3 s | the fissure stays lit; `rimestomp.b.trail`: thin cold breath over it | 6i |

**Rejected:** `rimestomp.b.road` = `Knight/FrostRoadCrystals`: rows of untextured blue `M_SpikeBurstSmall`
clusters ("blue spikes"); `rimestomp.b.trail` = `FX_Sparkles_Small_01` glints that could not carry it. The new
road is a crack in the ground, not things standing on it.

The cap (6f to 6h) is the one place a crystal shape returns. It is frosted white, knee-high and brief. If it
reads as "spikes" on the sheet, it is dropped and the spray alone ends the road.

### Note 7 · Marking Thrust, base (`markingthrust.foe`)

**What the player sees:** each foe on the thrust line is pricked: a thin bone-white point with a brass flick, at
its marker point. **Verb: pierces and marks.**

Base keeps its 3 layers: `markingthrust.primary` (`FX_SwordStab_01`) and `markingthrust.tip` (`Prick 5`) are not
rejected and stay. Only the hit changes.

| Moment | Layer | Candidates |
|---|---|---|
| Thrust | `markingthrust.primary`, `markingthrust.tip` | kept |
| Impact, each foe on the line, 0.025 s per metre down the line | `markingthrust.foe`: a pierce point along the aim, 0.5 to 0.8 m long, with a short brass spark | 7a, 7b, 7c |
| Linger | the Curse mark (status look, unchanged) | |

**Rejected:** `markingthrust.foe` = `FX_Hewn_curse_hit`: the untextured `M_SpikeBurstSmall` burst, the same mesh
as Frost Road's crystals in brown, as the owner saw. This also frees Marking Thrust from sharing a shape with
Rime Stomp. (Sibling to check on the same sheet: `rimesweep.foe` is `FX_Hewn_frost_hit`, the larger `M_SpikeBurst`
of the same family. The owner has not rejected it. If it reads the same next to the new picks, it needs the same
treatment; I have not planned it.)

7a to 7c are our own Step 8 copies made for this skill and never bound. 7b and 7c are copies of Hovl Prick 4 and
Prick 1; `markingthrust.tip` is Prick 5 and Deep Mark's star is Prick 3, so keep only the layers named so the hit
does not repeat the tip.

### Note 8 · Black Lane (Marking Thrust, Path B)

**What the player sees:** the thrust burns its line into the ground: a black scorch with low soot-dark flames
licking along it and brass cinders rising, for 4 s. Foes that step in catch the Curse. **Verb: brands the
ground.**

Base has 3 layers. This plan has 6.

| Moment | Layer | Candidates |
|---|---|---|
| Thrust | `markingthrust.primary`, `.tip`, and the new `.foe` | kept (today the Path masks the thrust) |
| Lay, 0.1 s after contact, running from the hero's side to the far end in 0.15 s | `markingthrust.b.scorch`: a ragged black scar on the ground, the thrust's reach by 1.2 m, with a thin brass seam | 8a, 8b, 8c |
| Linger, 4 s | `markingthrust.b.flame`: six to eight low flames (0.35 m), uneven gaps, soot bodies with brass tips, drawn see-through. Fire light is small and brass, never red | 8d, 8e, 8f |
| Linger, 4 s | `markingthrust.b.cinders`: sparse cinders and ash rising to 1 m | 8g, 8h, 8i |
| Tick, a foe catches the Curse | the new `markingthrust.foe` at 0.6 on that foe | same-skill layer |
| End | flames go out from the hero's end to the far end over 0.5 s; cinders stop; the scar fades last | own fade |

**Rejected:** `markingthrust.b.soot` = `FX_Brushwork_hex_cast` (`puffs`, `swirl`): round brush blobs drifting along
the lane, with the thrust itself masked. It read as bad smoke. The new lane has no smoke layer at all.

Smoulder card (damage in the lane): flames at 0.5 m and twice the cinders. Choking Soot card (slow): the scar
widens by a third; no smoke is added.

### Note 9 · Final Stroke (Headsman's Leap, Path A)

**What the player sees:** he lands and the landing is an execution: the base burst, and through it one tall
falling stroke **in front of him**, with a brass bolt on every Cursed foe it kills or wounds. **Verb: executes.**

Base has 2 layers (`headsmansleap.primary`, `.foe`). This plan has 4.

| Moment | Layer | Candidates |
|---|---|---|
| Landing | `headsmansleap.primary` kept at the base's 1.4 (today the Path drops it) | |
| Landing, same frame, 1.2 m ahead of the hero along his aim, facing the aim | `headsmansleap.a.cut`: one upright falling stroke, 2.4 m tall, soot with a brass edge, top to ground in 0.12 s | 9a, 9b, 9c |
| Impact, each **Cursed** foe hit (up to 6) | `headsmansleap.a.mark`: a thin brass strike from above onto that foe, 0.15 s. Foes without the Curse get the base hit only, so the bonus is visible | 9d, 9e, 9f |
| Impact | `headsmansleap.foe` kept | |
| End | the stroke's own dissolve; nothing lingers | |

**Rejected:** `headsmansleap.a.cut` = Hovl `Sword Slash 9` at the **target's** position rotated (0, -90, -90), with
the base burst removed (`LeapImpact3`). It is anchored to the target, not to the hero, so when the target is
beside or behind the landing point the slash is drawn behind him, and it was the only layer. The new stroke is placed from the hero's own position and aim, never from the target.

9a is our own unbound copy made for this skill's landing blow (`t_leap_slash`).

### Note 10 · Long Leap (Headsman's Leap, Path B)

**What the player sees:** a leap across half the screen with the blade drawing a dark line through the air, and
a landing that breaks the ground and throws it **forward**. **Verb: crosses and crashes.**

| Moment | Layer | Candidates |
|---|---|---|
| Flight | `headsmansleap.b.streak`: a streak that follows the **blade** through the arc and stays in the air 0.35 s. It is drawn by the hero as he moves, so it is always where he has just been in the air, never a row of pieces laid behind his feet | 10a, 10b, 10c |
| Landing | `headsmansleap.primary` kept at 1.4, centred on the landing point (today the Path drops it) | |
| Landing | `headsmansleap.b.crater`: a 3.2 m ground crack under him with stone debris thrown up and **forward**: three fans at -40°, 0° and +40° of his aim, none behind | 10d, 10e, 10f |
| Impact | `headsmansleap.foe` kept | |
| End | debris falls in 0.5 s; the crack fades over 1 s | own fade |

Crater card (throw 3.0): the crack at 4.2 m and twice the debris.

**Rejected:** `headsmansleap.b.dust` = three `FX_Smoke_Trail_Large_01` fans at -57°, +49° and **166°** of the aim,
the last one straight behind him, with the base burst removed; `headsmansleap.b.streak` = a row of flat
`t_leap_dash` quads left along the flight path behind him. Together the whole effect sat behind the character.

### Note 11 · Dooming Blow, base

**What the player sees:** one heavy blow that stamps a brass doom-sign into the foe, cracks the ground under it,
and leaves a small brass mark turning over its head while the Curse lasts. **Verb: condemns.**

Base has 4 layers and keeps 4; three of them are replaced.

| Moment | Layer | Candidates |
|---|---|---|
| Wind-up | `doomingblow.blade` (Hovl `Sword Slash 5`) kept, in front | |
| Impact, on the foe's chest | `doomingblow.star`: a hard brass-on-soot stamp, 0.9 m, 0.3 s, with a few bone sparks | 11a, 11b, 11c |
| Impact, under the foe | `doomingblow.feet`: soot cracks with a brass glow, 1.2 m, fading over 0.8 s | 11d, 11e |
| Linger, while the Curse lasts (8 s) | `doomingblow.strand`: a small textured brass sign, 0.5 m, lying flat above the head and turning slowly. Small enough that it is a mark, not a ring | 11f, 11h, 11i |
| End | the sign tightens and snuffs in 0.2 s | own fade |

**Rejected:** `doomingblow.star` = All In 1 `Gun Muzzle Flash`: crossed flat **planes** with a muzzle texture and a
cone, which is the "textures that appear"; `doomingblow.feet` = `FX_Gunshot_Heavy_Repeating_Tracers_Impact_01`
(bullet tracers and untextured puffs); `doomingblow.strand` = `FX_Incense_01` (`Blank_01`, an untextured thread).

11a is our own unbound stamp made for this skill (`t_doom_hit` fallback: `stamp`, `core`, `eye`). Its materials
are named Hex; set the copy to brass on soot so nothing violet survives. Not offered: Hovl `Prick 2`, the design's
original pick, because the Regent's lunge (`regent_lunge`) is built from it.

### Note 12 · Spreading Doom (Dooming Blow, Path A)

**What the player sees:** when the doomed foe dies, the doom jumps: a dark burst at the corpse and thin
soot-and-brass arcs lash out to every foe within 3 m, each of which gets the brass sign over its head. **Verb:
spreads.**

| Moment | Layer | Candidates |
|---|---|---|
| Blow | all four base layers (note 11) | kept |
| Death of the struck foe, at the corpse, chest height | `doomingblow.a.burst`: a dark burst with brass sparks, 1.2 m, 0.3 s | 12a, 12b, 12c |
| Travel, 0.15 s, corpse to each neighbour (up to 8 shown) | `doomingblow.a.arc`: a thin line, soot core with a brass edge, drawn from the corpse to the foe and fading from the corpse end | 12d, 12e, 12f |
| Catch, each neighbour | the base stamp (`doomingblow.star` pick) at 0.5, then the base sign (`doomingblow.strand` pick) over its head | same-skill layers |
| Unending card | each further death repeats burst, arcs and catch | |
| End | signs snuff as each Curse ends | |

Wide Doom card (6 m): arcs to 6 m, up to 12 shown.

**Rejected:** `doomingblow.a.mark` = `FX_Hewn_curse_mark`, an untextured thorn crown (`M_ThornCrown`), the "odd
crystals"; `doomingblow.spread` = `FX_Smoke_Black_01`, an untextured sphere puff. Nothing showed the Curse
**moving**, which is the whole side.

### Note 13 · Death Sentence (Dooming Blow, Path B)

**What the player sees:** blades gather over the doomed foe, one more every two seconds, under a shaft of dim
brass light; when it dies they fall. **Verb: counts down.**

| Moment | Layer | Candidates |
|---|---|---|
| Blow | all four base layers (note 11) | kept (today the Path masks the blade) |
| Sentence, from the blow | `doomingblow.b.shaft`: a narrow shaft of dim brass light on the foe, 2.5 m tall; it brightens a step every 2 s | 13e, 13f, 13g |
| Sentence, every 2 s (up to 5; the damage bonus is +16% per step) | `doomingblow.b.count`: one more small blade hanging point-down in a 0.5 m ring above the head; each arrives with a short drop and stop. Five blades = full sentence | 13a, 13b, 13c, 13d |
| Execution, when the doomed foe dies | the hanging blades drop into it; `doomingblow.b.end`: one great blade falls from 3 m in 0.12 s, stands in the corpse 0.4 s and sinks | 13h, 13i, 13j |
| Execution, on the hit | `doomingblow.b.endhit`: a brass-and-bone impact with a ground mark; the base ground cracks (`doomingblow.feet` pick) at 1.3 | 13k |
| Sentence moves (a new blow) | the blades and shaft lift off the old foe in 0.2 s and build again on the new one | |

**Rejected:** `doomingblow.b.mark` = the `dust` layer of `FX_Step8_t_doom_hit_primary` (a faint dust column; the
prefab is also a copy of the Regent's lunge source) and `doomingblow.b.end` = `FX_Fire_Explosion_01` (untextured
sphere blast plus embers). The count could not be read and the end looked like a small fire.

The blades are steel props with their shipped material. The shaft and impact are brass. No red.

### Note 14 · Planted Circle (Grave Circle, Path B)

**What the player sees:** the rune circle is staked into the ground and stays when he walks away: the full
textured circle, taller and brighter than the base, with four grave markers driven in round its rim. **Verb:
plants.**

Base has 3 layers (`zone_hex`, `zone_hex_tick`, `zone_hex_end`). This plan has 5.

| Moment | Layer | Candidates |
|---|---|---|
| Plant | `gravecircle.b.rim`: the skill's own tier-3 rune circle (seven textured ground layers: two rune rings, ring, rim, two inner shapes, dark ground). Lane 1 has already stopped the tiers changing with level, so tier 3 is free to mean "planted" | 14a, 14b |
| Plant, 0.1 s later | `gravecircle.b.stakes`: four markers thrust up through the rim (0.15 s rise), at uneven spacing, up to 0.9 m tall so the circle reads from camera C when he is 15 m away | 14c, 14d |
| Linger | `gravecircle.b.rise`: a low see-through brass glow rising 0.8 m at each marker | 14f, 14g, 14h |
| Tick | `zone_hex_tick` kept | |
| Call (a roll) | old place: markers sink in 0.2 s, then `zone_hex_end`; new place: the plant again | same-skill layers |
| Two Circles card | the old circle keeps its markers for its 4 s | |

**Rejected:** `gravecircle.b.rim` = `SM_Env_Fog_Ring_01`, a scenery fog ring ("just a halo circle") with the rune
circle masked, and `gravecircle.b.columns` = `Ghost Trail` smoke wisps. The Path had less than the base. It now
has the base's own best circle plus the markers.

### Note 15 · Bloodlust (War Cry, Path A)

**What the player sees:** each kill while the cry lasts feeds him: a dark wine streak flies from the corpse into
his chest and he roars again, a short hard breath. Between kills there is nothing on him. **Verb: feeds.**

Base has 3 layers (`warcry.mouth`, `.air`, `.foe`). This plan has 5.

| Moment | Layer | Candidates |
|---|---|---|
| Cry | `warcry.mouth` **replaced** (see below): a textured cone of breath from his mouth, 1.5 m, 0.3 s, pale with a wine edge, along his facing | 15a, 15b, 15c |
| Cry | `warcry.air`, `warcry.foe` | kept |
| Each kill that lengthens the cry | `warcry.a.feed`: a small wine streak, corpse to his chest in 0.2 s, at most four in flight | 15d, 15f, 15g |
| Each kill, as the streak arrives | `warcry.mouth` at 0.5 (the second breath) and `warcry.a.surge`: a quick wine curl round the sword hand | 15h |
| End of the cry | one last breath at 0.4 | |

**Rejected:** the breath itself. `warcry.mouth` = `FX_CannonShot_01`: four layers, all untextured sphere and flame
meshes (`FX_Material_01`, `FX_Default_01`). On Bloodlust it replays on every kill, so in a crowd the hero stands
in a pile of solid grey-white balls: the "opaque smoke". It cannot be fixed by tint.

**Scope for the lead to confirm:** `warcry.mouth` is also the base cry and is drawn at 1.4 by Commanding Roar. The
same flat puff is there too, once per cast. I plan one new breath for all three, so the skill stays one family.
If the owner wants the base left alone, the new piece is bound as `warcry.a.mouth` and `warcry.b.mouth` only.

No embers and no aura on the hero between breaths (owner, 4 December).

### Note 16 · Commanding Roar (War Cry, Path B)

**What the player sees:** a shout that hits like a ram: a low wall of dust and force bursts out from him to 4 m
and the ring of foes is flung outward on it. He does not speed up. **Verb: blasts back.**

| Moment | Layer | Candidates |
|---|---|---|
| Roar | the new `warcry.mouth` at 1.4 | note 15 |
| Roar, same frame, from his feet | `warcry.b.front`: a low, broken front of dust and streaked force racing out to 4 m in 0.25 s, 0.6 m tall, thickest ahead of him. A torn wave, not a clean ring | 16a, 16b, 16c |
| Roar | `warcry.b.streaks`: ground streaks in six uneven directions, drawn stretched along their travel | 16d, 16e |
| Impact, under each thrown foe | `warcry.b.dust` kept (`FX_Dust_Blowing_Soft_01`, textured) at **0.9** instead of 0.55, moving with the foe for the throw | |
| Impact | `warcry.foe` kept | |
| End | the front thins as it reaches 4 m; dust settles in 0.5 s | own fade |

Last Stand card (the cry fires by itself under a third of life): the same, with the front at 1.2.

**Rejected:** `warcry.b.mouth` = All In 1 `Digital Muzzle Flash`: a sci-fi digital wave in a dark-fantasy shout;
`warcry.b.streaks` = Dark Fantasy `FX_Wind_Streaks_01` (`Blank_01`, untextured lines). The pieces did not belong to
one event.

### Note 17 · Grave Quake, base: remove the stone

Remove the layer **`gravequake.primary`** from the plant. It is `FX_ShardRock_Explosion_01` with the layers
`FX_ShardRock_Explosion_01` and `FX_ShardRock_Smaller_01` kept: grey rock shards that rise at the strike point, in
the middle of the five bone spikes. It is played by `KnightFxFork.QuakePlant4` (`KnightFxFork.Lane4.cs:598`) and by
the older `KnightFx.QuakePlant`. Nothing replaces it: the crack (`gravequake.ground`), the five bone spikes
(`gravequake.spikes`) and the hits (`gravequake.foe`) stay as they are. The binding is deleted, not hidden, so the
prefab is free again.

Check on the same clip: the spike prefab's own `clods` layer (small bone lumps at each spike's foot,
`KnightFxFork.Lane4.cs:635`) is bone-coloured and at the ring, not the middle, so it should stay. If the owner
still sees a stone after `gravequake.primary` is gone, `clods` is the layer to remove next.

Path A (Aftershock) draws the base plant, so the stone goes there too.

### Note 18 · Bone Garden (Grave Quake, Path B)

**What the player sees:** the same quake, but the bone spikes do not sink: they stand as a low fence of bone for
4 s, shedding bone dust, and anything that touches them is hurt. **Verb: stays standing.**

Base has 4 layers and, after note 17, 3 (`.ground`, `.spikes`, `.foe`). This plan has 5.

| Moment | Layer | Candidates |
|---|---|---|
| Plant | `gravequake.ground` kept (today the Path drops the crack) | |
| Rise, 0.09 to 0.17 s after the plant, nearest first | `gravequake.b.spikes`: the **base's own bone spikes**, risen the same way, then held standing for 4 s at 0.85 (base is 0.70), `main` and `sides` layers held, the instance kept alive by the lane rather than re-emitted | 18a, then 18b + 18c, 18d as other looks |
| Linger, 4 s | `gravequake.b.motes`: bone dust drifting off each spike | 18e |
| Tick, a foe within 0.7 m | `gravequake.foe` kept at 0.6 on that foe | |
| Fall, at 4 s (8 s with Deep Roots) | the spikes crack and drop 0.3 s; `gravequake.b.fall`: the prefab's own bone crumbs and dust. No stone | 18g |
| Collapse card | each fall adds `gravequake.foe` at 1.0 | |

**Rejected:** `gravequake.b.spikes` = `FX_Hewn_missile_hex`, its `dart` layer: three untextured thorns per cluster
("crystals with no textures"), with the crack removed; `gravequake.b.fall` = `FX_Rockslide_01`, stone again.

18a is what the design asked for in the first place ("`gravequake.spikes` held standing"). The uniqueness pass
split it only because base and Path shared a prefab, which the owner's rule does not forbid. 18b to 18d are
textured Synty bone props for the sheet in case the owner wants the garden to look different from the base's
spikes: skeletal hands clawing out of the ground, or planted long bones.

### Note 19 · Second Ward (Bulwark, Path A)

**What the player sees:** two iron plates guard him instead of one; a blow breaks one with sparks and the other
is still there. **Verb: holds twice.**

Base has 3 layers (`ward_iron`, `ward_iron_end`, `bulwark.break`).

| Moment | Layer | Candidates |
|---|---|---|
| Gain a charge | the plate arrives from above in 0.15 s and settles; `bulwark.break` sparks at 0.4 where it stops | same-skill layer |
| Held | `bulwark.a.plate`: one plate per charge. Either the skill's own two-band iron shell, or real shield plates orbiting him at chest height, 0.95 m out, opposite each other, turning slowly | 19a, or one of 19b, 19c, 19d |
| A blow is soaked | the plate nearest the blow flashes, breaks and drops (0.2 s); `bulwark.break` kept as the burst; `ward_iron_end` on the last plate | same-skill layers |
| Third Ward card | three plates, 120° apart | same piece |

**Rejected:** `bulwark.a.plate` = `FX_Brushwork_zone_hex_end`, its `flames` layer: a brush-flame sprite stretched
round the hero in one flat colour, which is the "smoke, looks like a bug". It is also a Hex piece on an Iron
skill.

19a is Bulwark's own two-charge shell (`ward_iron_t2`), approved art of this same skill, textured bands. The
uniqueness pass replaced it only because the library key and the Knight key pointed at one prefab; both are
Bulwark. 19b to 19d are for the owner to compare: actual shield models read as "plates" without any explanation.

---

## 4. Gate 0 audition sheet: every candidate

For the lead to render before wiring. One row per candidate. Render each at the scale and tint given, on the hero
at camera C, twice: 25 foes around him, and an empty field. Directional pieces are rendered with the hero aiming
screen-right and again aiming toward the camera, so "in front of him" is checked both ways. Paths were checked to
exist on 2026-12-07. "Layers kept" names the particle layers that stay on; every other layer of the copy is
switched off. A tint of "none" means the shipped material is used untouched.

| ID | Key | Moment | Candidate prefab | Layers kept | Scale | Tint |
|---|---|---|---|---|---|---|
| 1a | `cleave.b.release` | release at the blade | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 3.prefab` | Sword Slash 3, Flare, SparksCore (no Leaves) | 1.1 | steel, gold edge |
| 1b | `cleave.b.release` | release at the blade | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 16.prefab` | Sword Slash 16, Cut, FlashCore | 1.0 | steel, gold edge |
| 1c | `cleave.b.release` | release at the blade | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 17.prefab` | Sword Slash 17, Cut, Flare | 1.0 | steel, gold edge |
| 1d | `cleave.b.wave` | travel 6 m | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Slash wave.prefab` | Slash wave, SlashPath, SlashWind, SlashSparks | 1.5 (2.2 m tall) | steel white, gold edge |
| 1e | `cleave.b.wave` | travel 6 m | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 17.prefab` | Slashes, Cut2, CutBlack2, Wind | 1.4 upright | steel white, gold edge |
| 1f | `cleave.b.wave` | travel 6 m | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 16.prefab` | Slashes, Cut2, CutBlack2, Wind | 1.4 upright | steel white, gold edge |
| 1g | `cleave.b.wake` | ground under the wave | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Gunshot_Sniper_Line_01.prefab` | FX_Gunshot_Sniper_Impact_Dust_01, FX_Gunshot_Sniper_Impact_02 | 0.7, one per metre | dust |
| 1i | `cleave.b.wake` | ground under the wave | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Slash wave.prefab` | Derbis, Sparks | 1.0 | dust, steel |
| 1j | `cleave.b.hit` | hit at 2.5 m and 5.5 m | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Sparks_01.prefab` | all | 1.2 | steel, gold |
| 1l | `cleave.b.hit` | hit at 2.5 m and 5.5 m | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Gold_Sparkle_01.prefab` | all | 1.0 | steel, gold |
| 2a | `harvest.a.drag` | gather, 0.25 s before the spin | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Magic Explosive Spell.prefab` | Magic Explosive Spell (streaks), AbosrbMagicChargeUpLines, AbosrbMagicPieces | to 7 m radius, flat | dark wine, pale edge |
| 2b | `harvest.a.drag` | gather, 0.25 s before the spin | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Magic Spiral.prefab` | Spiral, Base (no Leafs, no Magic) | to 7 m, flat, played inward | dark wine |
| 2c | `harvest.a.drag` | gather, 0.25 s before the spin | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Swirl_Fast_01.prefab` | all | to 7 m, flat | dark wine |
| 2d | `harvest.a.drag` | gather, 0.25 s before the spin | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Blue Tornado.prefab` | TornadoExterior, Base | 7 m wide, 0.35 m tall | dark wine |
| 2e | `harvest.a.skid` | under each dragged foe | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Blood_Drip_01.prefab` | FX_Bloodsplash | 0.8 | dark wine |
| 2f | `harvest.a.skid` | under each dragged foe | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Rain_Collision_01.prefab` | FX_Rain_Collision_Splash_01 | 1.0 | dark wine |
| 2g | `harvest.a.skid` | under each dragged foe | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Dripping_Wall_01.prefab` | all | 0.6, tipped along the drag | dark wine |
| 2h | `harvest.a.pool` | tide under the spin | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Swirl_01.prefab` | all | 3.5 m, flat | dark wine |
| 2j | `harvest.a.pool` | tide under the spin | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Blue Tornado.prefab` | Base | 3.5 m | dark wine |
| 3a | `harvest.b.blade` | blade body, travel | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_07.prefab` | mesh | 0.9, spun flat | none (shipped steel) |
| 3b | `harvest.b.blade` | blade body, travel | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_08.prefab` | mesh | 0.9, spun flat | none |
| 3c | `harvest.b.blade` | blade body, travel | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_09.prefab` | mesh | 0.9, spun flat | none |
| 3d | `harvest.b.blade` | blade body, travel | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Knife_Large_02.prefab` | mesh | 1.3, spun flat | none |
| 3e | `harvest.b.trail` | trail on each blade | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Swirl_02.prefab` | FX_Swirl_02 (no sparkles) | 0.9 m, flat, on the blade | dark wine, pale edge |
| 3f | `harvest.b.trail` | trail on each blade | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Pink Trail.prefab` | Energy (no Leafs) | 0.8 | dark wine, pale edge |
| 3g | `harvest.b.trail` | trail on each blade | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 6.prefab` | Slash (Slash4 mesh) only | 0.45, flat, one per half turn | dark wine, pale edge |
| 3h | `harvest.b.launch` | launch glint; Homecoming catch | `Assets/Synty/PolygonParticleFX/Prefabs/FX_GlowSpot_03.prefab` | all | 0.5 | pale steel |
| 3i | `harvest.b.launch` | launch glint; Homecoming catch | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Sparkle_Orbit_02.prefab` | all | 0.5 | pale steel |
| 3j | `harvest.b.launch` | launch glint; Homecoming catch | `Assets/Synty/PolygonParticleFX/Prefabs/FX_ExperienceGain_01.prefab` | all | 0.4 | pale steel |
| 3k | `harvest.b.cut` | cut on each foe | `Assets/Synty/PolygonParticleFX/Prefabs/FX_WaterDrip_01.prefab` | FX_WaterDrip_Splash_01 | 0.9 | dark wine |
| 3m | `harvest.b.end` | blade lands at 8 m | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Dust_Spots_01.prefab` | all | 0.6 | dust |
| 4a | `rimesweep.a.frost` | frost patches on the arc | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Blue Area + Distort Sphere.prefab` | Base, Base2 (no ShereDistortion, no Sparks) | 1.1 m each, 5 on the arc | frost white over ice blue |
| 4b | `rimesweep.a.frost` | frost patches on the arc | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Green Area.prefab` | Base, Base2 | 1.1 m each | frost white over ice blue |
| 4c | `rimesweep.a.frost` | frost patches on the arc | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Water Shield.prefab` | WaterBase | 1.1 m each | frost white |
| 4d | `rimesweep.a.frost` | frost patches on the arc | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Fire Shield.prefab` | Base | 1.1 m each | frost white over ice blue |
| 4e | `rimesweep.a.mist` | cold rising for 3 s | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Blue Area + Distort Sphere.prefab` | VerticalBorders | 0.5 m tall | frost white, low alpha |
| 4f | `rimesweep.a.mist` | cold rising for 3 s | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Green Area.prefab` | Vertical | 0.5 m tall | frost white, low alpha |
| 4g | `rimesweep.a.mist` | cold rising for 3 s | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Fog_01.prefab` | all | 0.4, box on the strip | frost white, low alpha |
| 4h | `rimesweep.a.motes` | snow motes for 3 s | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Snow_01.prefab` | all | box 2 m x arc, 1 m tall | white |
| 4i | `rimesweep.a.motes` | snow motes for 3 s | `Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Snow_01.prefab` | all | same | white |
| 4j | `rimesweep.a.motes` | snow motes for 3 s | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Portal_Sparkles.prefab` | all | 0.6 | ice white |
| 4k | `rimesweep.a.bite` | tick on a foe in the frost | `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Small_Energy_Soft_01.prefab` | all | 0.5, at the shins | ice white |
| 4l | `rimesweep.a.bite` | tick on a foe in the frost | `Assets/Synty/PolygonParticleFX/Prefabs/FX_GlowSpot_01.prefab` | all | 0.5, at the shins | ice white |
| 5a | `shatterblow.b.powder` | powder front, travel 5 m | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Explosion_01.prefab` | FX_Explosion_01 (no Fire, no Sparks) | 1.3, slid 5 m, 0.5 m tall | white, ice blue shadow |
| 5b | `shatterblow.b.powder` | powder front, travel 5 m | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Sand_Waterfall_Large_01.prefab` | all | 0.6, tipped along the fan | white |
| 5d | `shatterblow.b.blocks` | tumbling ice blocks | `Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_Rock_E_01.prefab` | mesh, 6 per fan | 0.25 to 0.45 m | ice blue copy of the crystal material |
| 5e | `shatterblow.b.blocks` | tumbling ice blocks | `Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_Rock_G_01.prefab` | mesh, 6 per fan | 0.25 to 0.45 m | ice blue copy |
| 5f | `shatterblow.b.blocks` | tumbling ice blocks | `Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Crystals_Cluster_Large_03.prefab` | mesh, 4 per fan | 0.2 to 0.3 | ice blue copy |
| 5g | `shatterblow.b.blocks` | tumbling ice blocks | `Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_Rock_B_02.prefab` | mesh, 6 per fan | 0.25 to 0.45 m | frosted (white-blue) copy |
| 6a | `rimestomp.b.road` | racing frost fissure | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 8.prefab` | GroundCrack only | 1.6 m per tile, 5 tiles | frost white, ice blue core |
| 6b | `rimestomp.b.road` | racing frost fissure | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash 15.prefab` | GroundCrack, SmallStones, SwordSparks (no Sword, no Fire) | 1.6 m per tile | frost white, ice blue core |
| 6d | `rimestomp.b.glint` | glints along the road | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Big_Sparkle_01.prefab` | all | 0.5, one per tile | ice white |
| 6e | `rimestomp.b.glint` | glints along the road | `Assets/Synty/PolygonParticleFX/Prefabs/FX_RainbowSparkle_01.prefab` | FX_RainbowSparkle_Sparkles_01 only | 0.5 | ice white |
| 6f | `rimestomp.b.cap` | end cap at 8 m | `Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Crystals_Cluster_Large_02.prefab` | mesh, rises 0.15 s, sinks after 1 s | 0.35 (knee high) | frosted white-blue copy |
| 6g | `rimestomp.b.cap` | end cap at 8 m | `Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Crystals_Cluster_Large_04.prefab` | mesh | 0.35 | frosted white-blue copy |
| 6h | `rimestomp.b.cap` | end cap at 8 m | `Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Crystal_Rock_C_02.prefab` | mesh | 0.5 | frosted white-blue copy |
| 6i | `rimestomp.b.trail` | Cold Trail card, 3 s | `Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Fog_01.prefab` | all | 0.4, box on the line | frost white, low alpha |
| 7a | `markingthrust.foe` | hit on each foe (BASE) | `Assets/Gravemarch/FX/Step8/FX_Step8_t_mark_prick_fallback.prefab` | streak, tip | 0.8 | bone core, brass edge, soot tail |
| 7b | `markingthrust.foe` | hit on each foe (BASE) | `Assets/Gravemarch/FX/Step8/FX_Step8_t_mark_prick_prick4.prefab` | Prick 4, Glow, Sparks, Trail (no RoseTrail, no Petals) | 0.5 | bone, brass |
| 7c | `markingthrust.foe` | hit on each foe (BASE) | `Assets/Gravemarch/FX/Step8/FX_Step8_t_mark_prick_primary.prefab` | Prick 1, Flash, Sparks, LongSparks (no ShockWave, no Smoke) | 0.5 | bone, brass |
| 8a | `markingthrust.b.scorch` | scorch track, 4 s | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Slash Orange.prefab` | SlashDark, SlashSmokeDark, SlashAsh, SlashCore (thin) | laid straight, reach x 1.2 m | soot, brass core |
| 8b | `markingthrust.b.scorch` | scorch track, 4 s | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 3.prefab` | Cut only | 1.5 m per tile, on the ground | soot, brass core |
| 8c | `markingthrust.b.scorch` | scorch track, 4 s | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Explosion Galaxy.prefab` | Burnmark only | 1.2 m per tile | soot |
| 8d | `markingthrust.b.flame` | low black flames, 4 s | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Fire_Blue_Small_01.prefab` | FX_Fire_Blue_Small_01 (flipbook), embers | 0.35 m tall, 6 to 8 with gaps | soot body, brass tips, alpha blend |
| 8e | `markingthrust.b.flame` | low black flames, 4 s | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Fire_Small_01.prefab` | flipbook, embers | 0.35 m tall | soot body, brass tips, alpha blend |
| 8f | `markingthrust.b.flame` | low black flames, 4 s | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Blue Fire.prefab` | Parent (Fire), BackgroundFire, StylizedSparks (no Smoke, no Glow) | 0.35 m tall | soot body, brass tips |
| 8g | `markingthrust.b.cinders` | rising cinders, 4 s | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Ash_01.prefab` | all | box on the lane, 1 m tall | bone ash, brass embers |
| 8h | `markingthrust.b.cinders` | rising cinders, 4 s | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Fire_Embers_01.prefab` | all | box on the lane | brass |
| 8i | `markingthrust.b.cinders` | rising cinders, 4 s | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Dust_Embers_Large_01.prefab` | all | 0.5 | brass |
| 9a | `headsmansleap.a.cut` | the stroke, in front | `Assets/Gravemarch/FX/Step8/FX_Step8_t_leap_slash_primary.prefab` | VenomSlash, OutwardsWorldSpace, ParticlesWorldSpace (no SphereToCalibrateAnim) | 1.3, upright, 2.4 m tall | soot body, brass edge |
| 9b | `headsmansleap.a.cut` | the stroke, in front | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash mirror.prefab` | Sword Slash mirror, Hit, Flare, Sparks (no TriPoints layers) | 1.2, upright | soot body, brass edge |
| 9c | `headsmansleap.a.cut` | the stroke, in front | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 9.prefab` | Sword Slash 21 (Slash1 mesh), Dissolve, Cut, Flare (no Flowers, no GroundCrack) | 1.2, upright | soot body, brass edge |
| 9d | `headsmansleap.a.mark` | on each Cursed foe hit | `Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Lightning_01.prefab` | all | 0.5, 1.8 m tall, 0.15 s | brass white |
| 9e | `headsmansleap.a.mark` | on each Cursed foe hit | `Assets/Synty/PolygonParticleFX/Prefabs/FX_PowerBeam_01.prefab` | FX_PowerBeam_01, FX_PowerBeam_Glow_01 | 6 cm wide, 2 m tall, 0.2 s | brass |
| 9f | `headsmansleap.a.mark` | on each Cursed foe hit | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_Lightning_Background_01.prefab` | all | 0.3, 1.8 m tall, 0.15 s | brass white |
| 10a | `headsmansleap.b.streak` | flight | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Fire Trail.prefab` | Sparks | 0.8, on the blade, world space | soot, brass |
| 10b | `headsmansleap.b.streak` | flight | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 4.prefab` | Trail (QuadCV) only | one per 1.5 m of flight | soot, brass edge |
| 10c | `headsmansleap.b.streak` | flight | `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Magic_Swirl_01.prefab` | all | 0.6, on the blade | brass |
| 10d | `headsmansleap.b.crater` | landing | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash Combo 4.prefab` | GroundCrack, Derbis, Derbis2, SparksCore | 3.2 m crack | soot crack, dust debris |
| 10e | `headsmansleap.b.crater` | landing | `Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_Hell_Rocks_Floating_01.prefab` | rock meshes as a 0.5 s burst | 0.3 rocks, thrown 1.5 m up | none (shipped rock) |
| 10f | `headsmansleap.b.crater` | landing | `Assets/Synty/PolygonGeneric/Prefabs/FX/FX_Smoke_01.prefab` | all | 1.2, three fans at -40, 0, +40 degrees | dust |
| 11a | `doomingblow.star` | impact on the foe (BASE) | `Assets/Gravemarch/FX/Step8/FX_Step8_t_doom_hit_fallback.prefab` | stamp, core, eye | 0.9 m, at the chest, facing the camera | brass on soot |
| 11b | `doomingblow.star` | impact on the foe (BASE) | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Incinerate Spell.prefab` | Debris, CenterSparks, Sparks, Glow (no Pentagram layers, no Spiral) | 0.8, at the chest | brass, bone, soot debris |
| 11c | `doomingblow.star` | impact on the foe (BASE) | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Lightning Strike.prefab` | Strike, Sparks, Sparks2 (no Orb) | 0.7, 2 m tall, 0.15 s | brass white |
| 11d | `doomingblow.feet` | ground under the foe (BASE) | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Lightning Strike.prefab` | CrackLighting, CrackLighting2, CrackLighting3 (no Strike, no Orb) | 1.2 m | soot crack, brass glow |
| 11e | `doomingblow.feet` | ground under the foe (BASE) | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Incinerate Spell.prefab` | Debris only, low | 0.6 | soot, dust |
| 11f | `doomingblow.strand` | doom mark over the foe (BASE) | `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Runes_01.prefab` | Runes_Inner | 0.5 m, flat over the head, slow turn | brass |
| 11h | `doomingblow.strand` | doom mark over the foe (BASE) | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Hexagon_02.prefab` | all | 0.35, over the head | brass on soot |
| 11i | `doomingblow.strand` | doom mark over the foe (BASE) | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Portal_Round_01.prefab` | FX_Portal_Round_01, FX_Portal_Dots_01 (no Electricity) | 0.4, flat over the head | brass, soot centre |
| 12a | `doomingblow.a.burst` | at the corpse | `Assets/Hovl Studio/Sword slash VFX/Prefabs/Spatial section.prefab` | DarkSmoke, DarkSparks, ShockWave, Flare (no Light, no Borders) | 0.6 | soot, brass |
| 12b | `doomingblow.a.burst` | at the corpse | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Plasma Ball.prefab` | Ray, SparksThin (no Sphere, no Sparks) | 0.7 | brass, bone |
| 12c | `doomingblow.a.burst` | at the corpse | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Electricity.prefab` | Lightning, ElectricSparks, CenterGlow | 0.7 | brass, bone |
| 12d | `doomingblow.a.arc` | corpse to each neighbour | `Assets/Synty/PolygonParticleFX/Prefabs/FX_PowerDraw_Shoot_01.prefab` | FX_PowerBeam_01, FX_PowerBeam_Swirl_01 | 5 cm wide, stretched corpse to foe | soot core, brass edge |
| 12e | `doomingblow.a.arc` | corpse to each neighbour | `Assets/Synty/PolygonParticleFX/Prefabs/FX_LazerBeam_01.prefab` | FX_LazerBeam_01, FX_PowerBeam_Swirl_01 | 5 cm wide | soot core, brass edge |
| 12f | `doomingblow.a.arc` | corpse to each neighbour | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Gunshot_Heavy_Single_Tracers_01.prefab` | FX_Gunshot_Tracer_Single_01 | 0.6, flown along the arc | brass |
| 13a | `doomingblow.b.count` | tally over the doomed foe | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_05.prefab` | mesh, point down, one more per 2 s (up to 5) | 0.7, ring of 0.5 m over the head | none (shipped steel) |
| 13b | `doomingblow.b.count` | tally over the doomed foe | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_04.prefab` | mesh | 0.7 | none |
| 13c | `doomingblow.b.count` | tally over the doomed foe | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Small_06.prefab` | mesh | 0.7 | none |
| 13d | `doomingblow.b.count` | tally over the doomed foe | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Knife_Small_01.prefab` | mesh | 1.0 | none |
| 13e | `doomingblow.b.shaft` | judgement light | `Assets/Synty/PolygonParticleFX/Prefabs/FX_SunBeam_Small_01.prefab` | all | 0.5 m wide, 2.5 m tall | brass, dim; brighter per step |
| 13f | `doomingblow.b.shaft` | judgement light | `Assets/Synty/PolygonParticleFX/Prefabs/FX_SunBeam_Large_01.prefab` | all | 0.35 | brass, dim |
| 13g | `doomingblow.b.shaft` | judgement light | `Assets/Synty/PolygonDarkFantasy/Prefabs/FX/FX_SunBeam_01.prefab` | all | 0.35 | brass, dim |
| 13h | `doomingblow.b.end` | execution on death | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_11.prefab` | mesh, falls 3 m in 0.12 s, stays 0.4 s | 1.3 | none (shipped steel) |
| 13i | `doomingblow.b.end` | execution on death | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_12.prefab` | mesh | 1.3 | none |
| 13j | `doomingblow.b.end` | execution on death | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_10.prefab` | mesh | 1.3 | none |
| 13k | `doomingblow.b.endhit` | execution impact | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Fire Impact.prefab` | ImpactMark, ImpactSparks, ImpactBigSparks, ImpactFlare (no glow spheres) | 1.0 | brass, bone |
| 14a | `gravecircle.b.rim` | ground circle | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_zone_hex_t3_original.prefab` | all | circle radius | none (approved Hex look) |
| 14b | `gravecircle.b.rim` | ground circle | `Assets/Gravemarch/FX/Sigil/FX_Sigil_zone_hex_t3.prefab` | all | circle radius | none |
| 14c | `gravecircle.b.stakes` | planted markers on the rim | `Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Dwarf_Obelisk_01.prefab` | mesh, 4 on the rim | to 0.9 m tall | none (shipped stone) |
| 14d | `gravecircle.b.stakes` | planted markers on the rim | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_05.prefab` | mesh, point down, 4 on the rim | 1.0, sunk a third | none |
| 14f | `gravecircle.b.rise` | light rising at each marker | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Pickup_Health_01.prefab` | FX_Pickup_Beams_01 only | 0.4, 0.8 m tall | brass, low alpha |
| 14g | `gravecircle.b.rise` | light rising at each marker | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Heal_02.prefab` | FX_Heal_02 (cylinder) only | 0.4, 0.8 m tall | brass, low alpha |
| 14h | `gravecircle.b.rise` | light rising at each marker | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Pickup_Death_01.prefab` | FX_Pickup_Beams_01, FX_Pickup_Sparkles_01 (no skull) | 0.4, 0.8 m tall | brass, soot |
| 15a | `warcry.mouth` | the breath (all sides) | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Fire Muzzle Flash.prefab` | FireMuzzleCone, FireSparks (no GlowSpheres) | 1.0 (0.5 on a kill, 1.4 for the Roar) | pale breath, wine edge |
| 15b | `warcry.mouth` | the breath (all sides) | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Flame_Booster_01.prefab` | FX_Flame_Booster_01 (mesh), embers | 0.8 | pale breath, wine edge |
| 15c | `warcry.mouth` | the breath (all sides) | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Toon Beam Orange.prefab` | ShootAura only | 0.8 | pale breath, wine edge |
| 15d | `warcry.a.feed` | corpse to the hero on each kill | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Fire Bullet.prefab` | BulletBody, FireSparkTrail (no glow layers) | 0.5, flown corpse to chest in 0.2 s | dark wine, pale core |
| 15f | `warcry.a.feed` | corpse to the hero on each kill | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Fireball_Shooting_Straight_01.prefab` | FX_Fireball_Shooting_Straight_01, FX_Fireball_Shooting_Straight_Embers_Trail_01 (no sphere layers) | 0.35, flown corpse to chest in 0.2 s | dark wine, pale core |
| 15g | `warcry.a.feed` | corpse to the hero on each kill | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Fireball_01.prefab` | FX_Fireball_01, FX_Fireball_Embers_Trail_01 (no sphere trail) | 0.35, flown | dark wine, pale core |
| 15h | `warcry.a.surge` | on the sword hand on each kill | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Swirl_03.prefab` | all | 0.4 m, 0.25 s | dark wine, pale sparkles |
| 16a | `warcry.b.front` | shock front to 4 m | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Toon Explosion.prefab` | ExpansionWave, Streaks, SmokeSideToon (no Burnmark, no embers, no FaintOrange) | to 4 m in 0.25 s, 0.6 m tall | dust, ivory edge |
| 16b | `warcry.b.front` | shock front to 4 m | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Sand Shield.prefab` | SandWaves | to 4 m in 0.25 s | dust |
| 16c | `warcry.b.front` | shock front to 4 m | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Fire Tornado.prefab` | TornadoExterior, Base | 8 m wide, 0.4 m tall, 0.3 s | dust |
| 16d | `warcry.b.streaks` | ground streaks, six uneven directions | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Gunshot_BarrelSmoke_01.prefab` | all | stretched x3 along each direction | dust, ivory |
| 16e | `warcry.b.streaks` | ground streaks, six uneven directions | `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Toon Explosion.prefab` | Trails | 1.0 | dust |
| 18a | `gravequake.b.spikes` | standing spikes, 4 s | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_burst_t3_original.prefab` | main, sides held; crack; dust on the rise | 0.85 (base is 0.70) | none (approved bone) |
| 18b | `gravequake.b.spikes` | standing spikes, 4 s | `Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Bone_Hand_L_01.prefab` | mesh, with R_01, clawing up | to 1.0 to 1.4 m tall | ivory copy if it ships red-brown |
| 18c | `gravequake.b.spikes` | standing spikes, 4 s | `Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Bone_Hand_R_01.prefab` | mesh | to 1.0 to 1.4 m tall | ivory copy |
| 18d | `gravequake.b.spikes` | standing spikes, 4 s | `Assets/Synty/PolygonFantasyRivals/Prefabs/Props/SM_Prop_Bones_01.prefab` | mesh, planted upright, 3 per spot | to 1.0 m tall | none |
| 18e | `gravequake.b.motes` | bone dust off the spikes, 4 s | `Assets/Synty/PolygonParticleFX/Prefabs/FX_Fireflies_01.prefab` | all | box round each spike, slow | ivory |
| 18g | `gravequake.b.fall` | spikes fall | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_bone_burst_t3_original.prefab` | crumbs, dust | 0.85 | none |
| 19a | `bulwark.a.plate` | the plates, held | `Assets/Gravemarch/FX/Step8/FX_Sigil_Step8_ward_iron_t2_original.prefab` | all | 1.0 | none (approved Iron look) |
| 19b | `bulwark.a.plate` | the plates, held | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Shield_07.prefab` | mesh, one per charge, orbiting | 0.9, 0.95 m from the hero, chest height | none (shipped iron) |
| 19c | `bulwark.a.plate` | the plates, held | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Shield_06.prefab` | mesh | 0.9 | none |
| 19d | `bulwark.a.plate` | the plates, held | `Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Shield_08.prefab` | mesh | 0.9 | none |
﻿
---

## 5. Uniqueness: what was checked, and the deliberate exceptions

Every candidate path was checked against the audit's "Prefab → effect keys" table, `KnightFxBuild*.cs`, the
Sorcerer catalogue and the enemy variant bindings, and by file name across the scripts in `Assets/Gravemarch`. No
candidate is offered to two skills. These rows are in the ledger and are used on purpose:

| Candidate | Ledger entry | Why it is still offered |
|---|---|---|
| 14a, 14b (`zone_hex_t3`) | Library `zone_hex_t3` | Grave Circle's own art, same skill |
| 18a, 18g (`bone_burst_t3_original`) | Knight `gravequake.spikes` | Grave Quake's own spikes, same skill |
| 19a (`ward_iron_t2_original`) | Library `ward_iron_t2` | Bulwark's own two-charge shell, same skill (also the Sorcerer's Bulwark, which is the same skill) |
| 1d, 1i (`Slash wave`) | Library `k_wave` | Legacy key; usable only if the lead confirms `Hero.cs:1269` cannot play it for the kit Knight |
| 12a (`Spatial section`) | Audition `sunder_audition_1` | Only a sandbox audition key; that audition list is retired by this plan |
| 6b (`Sword Slash 15`) | "Before `gravequake.ground`" | No longer bound |
| 14h (`FX_Pickup_Death_01`) | "Before `doomingblow.b.end`" | No longer bound; skull layer off |

Things the lead should know before choosing:

- **Arena dressing.** These candidates are also placed as ambient scenery by arena builders (not by any skill or
  enemy): 4g and 6i (`FX_Fog_01`, two different packs), 4h and 4i (`FX_Snow_01`), 8g (`FX_Ash_01`), 8h
  (`FX_Fire_Embers_01`), 8i (`FX_Dust_Embers_Large_01`), 3m (`FX_Dust_Spots_01`), 18e (`FX_Fireflies_01`), 10e
  (`FX_Hell_Rocks_Floating_01`), 18b and 18c (the bone hands, on the march land map). On a field that already has
  the same motes in the air, prefer the other candidate.
- **Sources of unbound copies.** 9e (`FX_PowerBeam_01`) is the source of the unbound Blood Ray alternate copy and
  11f (`FX_Runes_01`) of the unbound Withering Glyph alternate copy. Neither copy is bound to anything today. If
  the lead ever binds one, drop the candidate.
- **Same pack, same family.** 4h and 4i are two packs' snow; 15f and 15g are two fireball prefabs; 13a to 13d and
  3a to 3d are sword models. They are alternatives for one moment, so only one of each group ships.
- **Hovl combos.** `Sword Slash Combo 1` to `7` are mostly assembled from the single slashes already bound to
  other Knight skills, so they would repeat a look under a new path. Only single layers that are their own art
  are offered from combos (6a, 8b, 9c, 10b, 10d, 3g); the rest of each combo is switched off.
- **Retired by this plan** (their bindings are deleted, which frees the prefabs): `cleave.b.wave`
  (`FX_ShardVine_Explosion_01`), `harvest.a.drag` (`Slash Venom`), `harvest.b.blade` (`Sword Slash 12`),
  `rimesweep.a.crystals` (`FX_ShardMagic_Shooting_01`), `shatterblow.b.spray` (`FX_Hewn_zone_hex`),
  `rimestomp.b.road` (`Knight/FrostRoadCrystals`), `rimestomp.b.trail` (`FX_Sparkles_Small_01`),
  `markingthrust.foe` (`FX_Hewn_curse_hit`), `markingthrust.b.soot` (`FX_Brushwork_hex_cast`),
  `headsmansleap.a.cut` (`Sword Slash 9`), `headsmansleap.b.streak` (`t_leap_dash_primary`),
  `headsmansleap.b.dust` (`FX_Smoke_Trail_Large_01`), `doomingblow.star` (`Gun Muzzle Flash`), `doomingblow.feet`
  (`FX_Gunshot_Heavy_Repeating_Tracers_Impact_01`), `doomingblow.strand` (`FX_Incense_01`), `doomingblow.spread`
  (`FX_Smoke_Black_01`), `doomingblow.a.mark` (`FX_Hewn_curse_mark`), `doomingblow.b.mark`
  (`t_doom_hit_primary`), `doomingblow.b.end` (`FX_Fire_Explosion_01`), `gravecircle.b.rim`
  (`SM_Env_Fog_Ring_01`), `gravecircle.b.columns` (`Ghost Trail`), `warcry.mouth` (`FX_CannonShot_01`),
  `warcry.b.mouth` (`Digital Muzzle Flash`), `warcry.b.streaks` (`FX_Wind_Streaks_01`), `gravequake.primary`
  (`FX_ShardRock_Explosion_01`), `gravequake.b.spikes` (`FX_Hewn_missile_hex`), `gravequake.b.fall`
  (`FX_Rockslide_01`), `bulwark.a.plate` (`FX_Brushwork_zone_hex_end`).

---

## 6. Where owned art is thin

I have not seen any candidate rendered: every pick is from reading prefab layers, meshes, materials and textures.
Gate 0 is where they are judged. These are the places I expect trouble, most serious first.

1. **Ice (notes 4, 5, 6).** We own no textured ice effect. The only ice particle art is `FX_ShardIce_*`, which is
   base Shatterblow's, and its crystals are untextured. The plans avoid standing ice: frost patches from
   recoloured All In 1 ground bases (note 4), the base's own ice plus recoloured Dungeon Realms crystal rocks as
   tumbling blocks (note 5), a Hovl ground-crack layer as a frost fissure (note 6). All three depend on a
   recolour reading as frost rather than as tinted water, sand or lava cracks. Note 6 has only two road
   candidates. If the sheet fails here, this is the one place I would ask the owner about buying a frost pack.
2. **Fewer than three candidates.** The brief asks for three or four per moment. These moments have fewer because
   I could not find more owned, textured, unused art that fits: `cleave.b.wake` (2), `cleave.b.hit` (2),
   `harvest.a.pool` (2), `harvest.b.cut` (1), `harvest.b.end` (1), `rimesweep.a.bite` (2), `shatterblow.b.powder`
   (2), `rimestomp.b.road` (2), `rimestomp.b.glint` (2), `rimestomp.b.trail` (1), `doomingblow.feet` (2),
   `doomingblow.b.endhit` (1), `gravecircle.b.rim` (2, both the skill's own), `gravecircle.b.stakes` (2),
   `warcry.a.surge` (1), `warcry.b.streaks` (2), `gravequake.b.motes` (1), `gravequake.b.fall` (1, the skill's
   own), and note 19's plate (one own look plus three shield models). All are secondary layers except the frost
   road and the Grave Circle rim.
3. **The War Cry breath (notes 15, 16).** There is no textured "breath" in what we own. The three candidates are a
   fire muzzle cone, a flame mesh and a beam splash, each recoloured pale. If none reads as breath, the fallback is
   to drop the mouth piece and let `warcry.air` (textured) carry the cry at 1.3.
4. **Sword and shield props as effects (notes 3, 13, 14, 19).** They are textured, owned and unmistakable, which
   is why they are here, but they are props: they need a rise, a spin or a fall authored in the lane, and a short
   dissolve so they do not pop. If the owner finds real swords over a foe's head too literal for note 13, the
   shaft (13e to 13g) can carry the count alone by brightening in five steps.
5. **Colour of shipped materials.** `PolygonDungeonRealms_Crystal_01` (5d to 5f, 6f, 6g), the Hex-named Step 8
   materials (7a, 11a) and several All In 1 prefabs (`Pink Trail`, `Blue Area`, `Explosion Galaxy`, `Plasma Ball`)
   may ship in purple, pink or saturated blue. Each is offered only as a recoloured copy. Any that keeps a purple
   or pink cast after the recolour is dropped.

Nothing here needs a purchase to proceed to Gate 0. Notes 7, 9, 11, 14, 17, 18 and 19 are the safest: they lean on
art made for these skills that the owner has already accepted in the base.
