# Sorcerer Paths: design for build (11 Dec 2026)

Step 6 of `docs/SORCERER_PLAN.md` (step A, item 2). Docs only. Codex builds from this in three lanes:
lane 1 Staff Bolt + kit contract; lane 2 Hoarfrost Field, Glacier Heart, Witchmark, Witchfall; lane 3 Red
Tide, Bloodstones, Grave Spikes, Charnel Skull. Frame: `BUILD_DESIGN.md` 2.3 (approved). Format follows
`knight_forks_design.md`. "Path" on screen; "Fork" only in code names.

All numbers are start values. "Power" = `SkillTracks.Power(s)`. ★ = the one card on a side that needs a new
code path; the others are a number or a branch on existing code.

---

## 0. Kit contract (lane 1 lands this first; lanes 2 and 3 build on it)

| # | Change | Where |
|---|---|---|
| 1 | Paths work for the Sorcerer: remove the `HeroKit.Current == HeroKit.Knight` guard in `Forks.Side`, `Forks.Has`, `Forks.UsesForks`. | `Forks.cs` |
| 2 | Sorcerer Path data: `ForkData.Sorcerer1.cs` (bolt), `ForkData.Sorcerer2.cs` (hoarfrost, glacierheart, witchmark, witchfall), `ForkData.Sorcerer3.cs` (redtide, bloodstones, spikes, charnelskull); `Forks.Defs` adds the three arrays. Card ids `<skill>.<a\|b>.<word>` as listed below. | `ForkData.*.cs` |
| 3 | Delete the Sorcerer's Mastery / Capstone / Evolution entries for the nine spells; every `s.mastery`, `s.capstone`, `s.evolved` read in `SorcererCombat*.cs` becomes the `Forks` call named in each section. | `SorcererSkills.cs`, `SkillTracks.cs`, `SorcererCombat*.cs` |
| 4 | Shared skills (Bulwark, Grave Circle, Aegis) drop `SkillTracks.sorcererShared` Masteries and use the Knight's Path data unchanged. | `SkillTracks.cs` |
| 5 | Deal rules unchanged (`Build.RollOffers17`): Path pair forced after 4 upgrades (`Forks.Gate`), side card weight 3, last card 6. | none |
| 6 | Path effects are built by a new editor step `SorcererFxBuild.Paths.cs` into `Assets/Gravemarch/FX/Sorcerer/Paths/` (prefab copy + material copies, as `KnightFxBuild*.cs` does for `PathRebuild`), keyed `<skill>.<a\|b>.<piece>` in `SorcererCatalogue`. | editor |
| 7 | Sandbox: `-forks "bolt=A+keen+heavy;witchmark=B"` must work for the Sorcerer (existing `Forks.DebugTake`). | none |

**Look rules for every piece below** (from the 19 rejected Knight looks):

- A Path **adds** to the spell's base layers; it never replaces them.
- Recolour only on a material copy under `Assets/Gravemarch/FX/Sorcerer/Paths/`. Synty pieces keep their own
  shader. No layer without a texture ships: if a prefab has one, switch that layer off (named below where known).
- Colours: bolt teal `#28C7A5` / core `#0B3A32`; Frost blue `#4A90C4` / `#CFEFFF` (never cyan); Hex violet
  `#7B4FD6` / `#2A1B52`; Blood dark wine `#6B1A2E` / `#4A1022` (never brighter than `#8A2A40`); Bone ivory
  `#D8CDB4` / `#B9AD92`. No grey.
- First cast after taking a side (`Forks.FirstCast`): the side's new pieces play at 1.25× size and 1.6×
  brightness with `Forks.FirstCastLight`, once. Sound: the spell's own cast sound plus `Forks.SideSound` and
  `fork.first`, as for the Knight. No new audio.
- The pieces were re-picked by eye on 11 Dec from the picture catalogue (`Logs/fxcat`); see 10.5. Each lane still
  shows its pieces on the effects sheet first; a piece that reads wrong is swapped for a spare from 10.5 or the
  moment goes without a piece. It is never just enlarged.

**Path card layout** (unchanged from the Knight): title = side name; second line = spell name; body = the
text in the tables; last line "Closes <other side>."

---

## 1. Staff Bolt

### 1.0 New base: three casts

Today [code]: `CastFrames` bolt case fires one dart per cast (`Projectile`, 22 m/s, 14 m, pierce
`BoltHits = 2 + Count`); the burst on every third cast needs `s.mastery`; fork needs `s.capstone`; fan needs
`s.evolved` (`Volley`).

New base (no card needed):

| Cast | Clip | Bolt | Numbers |
|---|---|---|---|
| 1, 2 | `k_c_bolt` (staff hand) | quick dart, as today | 100% Power, passes through 2 + Pierce cards, 22 m/s, 14 m |
| 3 | `s_c_ray_in` played to its release (about 0.30 s), both hands on the staff; fallback `k_c_bolt` at 0.7× speed | heavy bolt: dart at 1.6× size, stops at the first foe and bursts | 160% to the foe it hits, burst 2.2 m for 80%, 18 m/s, 14 m |

Rhythm: gaps after casts 1 / 2 / 3 are 0.7 / 0.9 / 1.4 × Attack Time, so three casts still take 3 × Attack
Time. Hook: `++boltCasts % 3 == 0` without the `s.mastery` test; new `bool heavy` passed to `Projectile`.
Look: cast 3 uses the base `bolt.dart` + `bolt.tail` at 1.6× and `bolt.burst` at 2.2 m. No new prefab.

Reference: three-hit basic attack ending in a heavy (Diablo III Wizard signature spells; Halls of Torment's
slow heavy shot classes).

### 1.1 Side A: Forked Bolt

Reference: Vampire Survivors Magic Wand to Holy Wand (more bolts, never stops), Diablo forking projectiles.
Twist: the fork is earned by the kill, so it gets wilder as foes get weaker. Payoff: about 5 s into a pack,
one bolt becomes seven.

Path card: **"On its first kill a bolt splits into three."**
Behaviour: any bolt (quick or heavy) that kills spawns 3 bolts at the corpse at −20°, 0°, +20° of its
heading; each 60% Power, passes through 1 foe, 10 m. Split bolts do not split. Hook: the existing fork
branch in `Projectile` (`fork` flag), gated by `Forks.A(s)` instead of `s.capstone`.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `bolt.a.keen` | Keen Splinters | Split bolts pass through one more foe. | split pierce 1 → 2 |
| `bolt.a.heavy` | Heavy Splinters | Split bolts hit as hard as the bolt they came from. | split fraction 0.6 → 1.0 |
| `bolt.a.second` ★ | Second Split | A split bolt that kills splits once more. | splits carry `depth`; depth 1 may split into 3 at 60% of itself; depth 2 never splits |
| `bolt.a.storm` (last) | Bolt Storm | Every bolt is a fan of three. | `Volley(s)` returns `Forks.Has("bolt.a.storm")`: every cast fires 3 bolts at ±12°, each `FanPower` 0.6; the heavy cast fires three heavy bolts at 0.6 |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Kill | a sharp teal star-flash at the corpse, then three thin darts leave it | flash 1 m, 0.2 s; darts 0.6× base | new `bolt.a.split` = Synty ParticleFX `FX_RainbowSparkle_01` (teal copy, white core kept) (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_3/5,4); darts = base `bolt.dart` |
| Bolt Storm | three darts leave the staff head in a fan; base muzzle 1.3× | fan 2.5 m wide at 6 m | base pieces only |

Test: `-forks "bolt=A"` on a pack of 12 weak foes: every killing bolt throws three; with `+second` chains of
two splits are visible; with `+storm` no single-dart cast remains.

### 1.2 Side B: Grave Bolt

Reference: Diablo II Frozen Orb / Path of Exile slow piercing orbs. Twist: only the heavy third cast changes,
so the 1-2-3 rhythm becomes "two pokes, then the wall". Payoff: every 3 × Attack Time one orb crosses the
whole pack.

Path card: **"The heavy third cast flies slowly through the whole crowd and bursts at the end of its flight."**
Behaviour: heavy cast = orb, 7 m/s, 12 m, hit radius 0.9 m, passes through every foe (100% once each), bursts
at the end of its flight or on a wall: 3 m, 160%. Pierce cards keep working on casts 1 and 2. Hook: new
`heavy && Forks.B(s)` branch in `Projectile` (speed, radius, pierce = all, end burst through `Reach`).

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `bolt.b.road` | Long Road | The heavy bolt flies half again as far. | range 12 → 18 m |
| `bolt.b.deep` | Deep Grave | Its burst is half again as wide. | burst 3 → 4.5 m |
| `bolt.b.drag` ★ | Grave Drag | The heavy bolt drags the foes it passes along to the burst. | foes hit are pulled with the orb (max 4 m, bosses and Lords not moved); reuse the Knight's Blood Tide drag code |
| `bolt.b.march` (last) | Grave March | Your quick bolts hit much harder, and each Pierce card widens the heavy burst. | casts 1 and 2 stay quick darts at +60% damage; Pierce cards owned widen the heavy burst by 10% each (section 11) |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Flight | one large slow teal orb with a dark core; base tail behind it | orb 1.4 m; flight about 1.7 s | new `bolt.b.orb` = AllIn1 `Plasma Ball` (teal + dark-core copy) (confirmed on the 11 Dec render) |
| Along the path | **no piece.** Nothing owned reads as a ground wash (the first pick rendered as a flat square outline). The orb and the base tail carry the flight. | | none (11 Dec) |
| End | the orb collapses into a wide teal star-burst with a dark ring | 3 m (4.5 m with Deep Grave), 0.5 s | new `bolt.b.end` = Synty ParticleFX `FX_RainbowGlow_01` (teal copy: white-teal core, its rainbow ring tinted `#0B3A32`; scale 2) (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_3/5,2) + base `bolt.burst` |

Test: `-forks "bolt=B"` on a line of 10 foes: casts 1 and 2 quick, cast 3 visibly slow, hits all 10, bursts
at 12 m. `+drag`: the pack ends up at the burst point.

**When each wins.** Forked Bolt: many weak foes (kills feed it), wide fronts. Grave Bolt: deep columns,
tough foes that do not die to one bolt (no kill needed), and any build that bunches foes (Hoarfrost, Red
Tide, Grave Circle). Neither dominates: on a row of 6 elites Forked Bolt adds nothing until something dies.

---

## 2. Hoarfrost Field

Today [code]: `Field` (cooldown 6 s, radius 4 + 0.4 per Area, lasts `FrostLasts` 4 + 0.5 s, tick 0.5 s at
55% Power, 18 crystals); `FrostChill` = `mastery ? 2 : 1`. Base look: Dungeon Realms crystals, crust, flurry.
(`hoarfrost.crust` is `FX_Hewn_frozen_crust`: Hewn, untextured. Lane 2 replaces it with the crystals' own
textured material on a flat cluster; not a Path piece.)

### 2.1 Side A: Deep Frost

Reference: Diablo Blizzard / Halls of Torment frost fields that lock a zone. Twist: a place, not a hit; you
choose where the freeze happens. Payoff: foes that walk in are frozen within 1 s.

Path card: **"The field Chills twice as hard: foes in it freeze within a second."**
Hook: `FrostChill` returns `Forks.A(s) ? 2 : 1` (2 stacks per 0.5 s tick, freeze at 4).

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `hoarfrost.a.long` | Long Freeze | Foes frozen in the field stay frozen twice as long. | freeze time ×2 for freezes applied by `Field` |
| `hoarfrost.a.bite` | Frostbite | The field hits frozen foes twice as hard. | tick ×2 on frozen foes |
| `hoarfrost.a.break` ★ | Breaking Ice | When the field ends, frozen foes in it burst and hurt the foes around them. | at field end each frozen foe inside: 2.5 m burst, 120%, unfreezes it |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Field up | a pale blue column rises from the middle of the field over a spreading ground disc; it pulses again every second while the field lasts | disc 5 m wide, column 2.5 m tall, 0.9 s per pulse | new `hoarfrost.a.whirl` = Synty ParticleFX `FX_MagicBlast_01` (its own blue, no recolour; scale 2.5) (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_2/8,5) |
| Breaking Ice | each frozen foe's ice shell bursts outward | 2.5 m, 0.4 s | base crystal mesh shards (the field's own crystals thrown outward) |

Test: `-forks "hoarfrost=A"`: 10 walkers entering the field are all frozen by 1.0 s.

### 2.2 Side B: Creeping Frost

Reference: Vampire Survivors Garlic / Soul Eater (an aura that walks with you). Twist: it still Chills and
freezes, so standing still inside a pack locks it. Payoff: permanent Chill on everything within 3 m.

Path card: **"The field is cast at your feet and follows you."**
Behaviour: centre = hero, moves with him, radius ×0.75 (3 m + Area), same tick. Crystals rise at the
leading edge and sink behind. Hook: `Field` takes `Transform follow` when `Forks.B(s)`; `CastFrames` skips
target placement.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `hoarfrost.b.stay` | Unbroken Winter | The field lasts until the next one is cast. | duration = cooldown (no gap) |
| `hoarfrost.b.wake` ★ | Frozen Wake | The frost you leave behind stays for 2 seconds and Chills. | every 1.5 m moved drops a 2 m patch for 2 s: 1 Chill per 0.5 s, 30% tick |
| `hoarfrost.b.ward` | Winter Coat | You take less damage while a foe stands in the field. | `Forks.Guard` 0.85 while any foe is inside |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Cast and walking | pale blue arcs sweep round his feet on the ground and keep turning while the field lasts | 6 m wide, looping | new `hoarfrost.b.creep` = Synty ParticleFX `FX_Swirl_01` (Frost-blue copy, scale 3, looped, parented to the hero) (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_4/4,3). Small at 2 m on the render, hence scale 3; if it is still thin, this moment goes without a piece. |
| Walking | crystals rise ahead and sink behind. **No melt-splash piece:** nothing owned reads at that size. | crystals 0.5 m | base crystals only (11 Dec) |

Test: `-forks "hoarfrost=B"`: walk a circle through a pack; the field never leaves the hero; `+wake` leaves
a visible trail of patches.

**When each wins.** Deep Frost: you kite to a chokepoint or pair it with something that holds foes (Grave
Circle, Still Heart). Creeping Frost: melee-range play with Bloodstones or Bulwark, and long battles where
the pack comes from all sides.

---

## 3. Glacier Heart

Today [code]: `Glacier` (cooldown 9 s): drifts 3 s at 3 m/s, darts every 0.4 s at 2 + Count foes within
3.5 m (50%, 1 Chill), burst 3 m for 160% with `s.mastery ? 6 : 1` Chill.

**Base look, confirmed in code: real, not a stand-in.** A rolling spiked ice boulder built from Dungeon
Realms crystal props (`SM_Prop_Crystal_02` core, `Crystal_01/03/04` spikes) on a textured copy of
`PolygonDungeonRealms_Crystal_02.mat`, with darts, steam and burst. It differs from the 1 Dec "dark orb"
wording but is the look that was iterated; keep it. Two base layers fail today's rules and lane 2 swaps
them: `glacierheart.steam` (AllIn1 Thick Smoke: keep only if its layers pass the texture check) and
`glacierheart.ice` (Kevin Iglesias, Built-in pipeline: remove). Card text says "the Heart", not "the orb".

### 3.1 Side A: Deep Winter

Reference: Diablo Frozen Orb's final nova. Twist: the burst is a guaranteed freeze you can time. Payoff:
every 9 s everything within 3 m is frozen.

Path card: **"When the Heart bursts, the foes it reaches freeze."**
Hook: burst Chill `Forks.A(s) ? 6 : 1` in `Glacier`.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `glacierheart.a.wide` | Wide Winter | The burst is half again as wide. | 3 → 4.5 m |
| `glacierheart.a.hard` | Hard Ice | Foes frozen by the burst stay frozen twice as long. | freeze time ×2 from this burst |
| `glacierheart.a.shards` ★ | Heart Shards | The burst throws the Heart's spikes outward. They hit and Chill. | the 12 spike meshes fly 6 m as real hits: 60%, 1 Chill, pass through 2 foes |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Burst | ice clusters punch up from the ground around the burst point, then sink | ring of 5 clusters at 2 m, each 1.4 m tall, up 0.15 s, stay 1.2 s | new `glacierheart.a.bloom` = Dungeon Realms `SM_Env_Crystals_Cluster_Large_02` (own textured crystal material, Frost-blue copy) (confirmed on the 11 Dec render): shape passes; the sheet's violet tint was a tint bug, the copy must be Frost blue |
| Burst | blue-white glints over the frozen foes | 3 m, 0.6 s | new `glacierheart.a.glint` = Dungeon Realms `FX_Big_Sparkle_01` (blue-white copy) (confirmed on the 11 Dec render) |

Test: `-forks "glacierheart=A"`: every foe within 3 m of the burst is frozen; `+shards` kills stragglers at 5 m.

### 3.2 Side B: Still Heart

Reference: Diablo III Hydra / turret skills. Twist: it picks its own spot (the thickest crowd), so it rewards
bunching foes. Payoff: 4 s of ice spears from inside the pack.

Path card: **"The Heart stops in the thickest crowd and stays there, throwing ice until it ends."**
Behaviour: flies at 9 m/s to the densest cluster within 12 m (most foes within 3.5 m), sinks to knee height,
sits 4 s (+ Duration cards), throws a spear every 0.5 s at each of the 2 + Count nearest foes within 5 m:
60%, 1 Chill, passes through 2. Then bursts as base. Hook: `Forks.B(s)` branch in `Glacier` (target pick,
park, spear cadence); spear = `Projectile` with a mesh.

Change from 2.3: the spear is **not** the parked Rime Lance spear (`FX_Hewn_missile_frost`, Hewn,
untextured: fails the look rules). It is one of the Heart's own textured spike meshes (`cat.iceSpikes`,
0.9 m) with the spell's own `glacierheart.dart` trail.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `glacierheart.b.vigil` | Long Vigil | The Heart stays half again as long. | 4 → 6 s |
| `glacierheart.b.deep` | Deep Spears | Its spears pass through every foe. | spear pierce = all, range 8 m |
| `glacierheart.b.cold` ★ | Cold Ground | Foes near the Heart are slowed and Chilled every second. | within 3.5 m: move speed ×0.7, 1 Chill per 1 s |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Park | the boulder drops and locks; a blue swirl with drifting motes turns on the ground around it | swirl 3.2 m wide, whole stay | new `glacierheart.b.swirl` = Synty ParticleFX `FX_Swirl_03` (Frost-blue copy: it is cyan as shipped and must be recoloured; scale 1.6, looped) (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_4/4,5) |
| Throw | a spike leaves the boulder, base dart trail behind it; the boulder regrows the spike in 0.3 s | spear 0.9 m | Heart's own spike mesh + base `glacierheart.dart` |

Test: `-forks "glacierheart=B"`: with two packs (4 and 10 foes) the Heart parks in the 10; spears are solid
ice spikes, not darts of light.

**When each wins.** Deep Winter: mobile play, and Frost builds that want the Shatter payoff on a timer.
Still Heart: zone builds (Winter Siege) and long fights against one big pack; weak when foes are spread.

---

## 4. Witchmark

Today [code]: `Mark` (cooldown 3 s, 150% Power, Curse 6 s; Curse = foe takes ×1.2 damage); on a Cursed foe's
death `MarkDeath` jumps a dart to `CurseJumps` = 1 + Count foes; `(s.mastery ? 2 : 1)` darts per cast.

**Base change (check 4):** cooldown 3 → 2.5 s, Curse 6 → 8 s. Reason and targets in 10.4.

### 4.1 Side A: Second Mark

Reference: Vampire Survivors multi-target seekers; Diablo curses with "+1 target". Twist: bolts stack on one
foe when alone, so it is also the boss side. Payoff: twice the Curse cover from the first cast.

Path card: **"Each cast also fires a bolt at a second foe."**
Hook: dart count `Forks.A(s) ? 2 : 1` in `CastFrames`; with fewer foes than bolts the spare bolts go to the
same foe.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `witchmark.a.third` | Third Mark | Each cast fires one more bolt. | 2 → 3 |
| `witchmark.a.hunt` ★ | Witch Hunt | The first bolt seeks the strongest foe in reach. | target pick: highest max life within 14 m (Lords and elites first) |
| `witchmark.a.twice` | Twice Cursed | A bolt that hits a foe already Cursed hits twice as hard. | ×2 on Cursed targets |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Hit | each extra bolt lands with a violet four-point star on its foe. **No ribbon:** no owned trail reads from the battle camera, so the extra bolt is marked where it lands, not in flight. | star 1.2 m, 0.3 s | new `witchmark.a.star` = AllIn1 `Purple Impact` (its own violet, no recolour) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/7,4); base dart unchanged |

Test: `-forks "witchmark=A"`: two foes are Cursed per cast; against one dummy both bolts hit it.

### 4.2 Side B: Plague Mark

Reference: Diablo II / Path of Exile curse-on-death spread, Diablo III Locust Swarm. Twist: the spread also
hurts, so the Curse itself becomes the clear. Payoff: one death in a pack Curses up to 6 foes at once.

Path card: **"When a marked foe dies, the Curse jumps to every foe near it, not one."**
Behaviour: on a Cursed foe's death, darts go to every non-Cursed foe within 4 m, at most 6 per death and 12
per second; each dart 40% Power + Curse 8 s. "+1 Curse Jump" cards raise the cap by 2 each. Hook:
`MarkDeath` with `Forks.B(s)`.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `witchmark.b.far` | Far Plague | The Curse jumps half again as far. | 4 → 6 m |
| `witchmark.b.rot` ★ | Rot | Cursed foes lose life every second. | 15% Power per 1 s while Cursed (counts as Witchmark damage) |
| `witchmark.b.grip` | Long Curse | Your Curses last twice as long. | Curse time ×2 |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Death | a violet pillar with a ground splash stands up over the corpse and the spell's own darts leave it in a fan | pillar 1.4 m tall, 1.5 m wide at the ground, 0.6 s | new `witchmark.b.pillar` = AllIn1 `Evil Aura` (its own violet; scale 1.5; a looping aura, so start it 1 s into its cycle) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/3,1) + base `witchmark.dart` |

Test: `-forks "witchmark=B"`: kill one marked foe in a pack of 8: six darts leave the corpse, six foes carry
the curse mark.

**When each wins.** Second Mark: Lords, elites, thin waves (nothing needs to die). Plague Mark: thick waves
of weak foes, and with Witchfall Forked Fall (more Cursed targets). The curse-mark ring on Cursed foes stays
as it is.

---

## 5. Witchfall

Today [code]: `Fall` (cooldown 8 s, 400% Power): ground mark 0.35 s, strike, splash `Reach` 1.5 m + Area at
40% (80% on Cursed), ×2 on a Cursed target; `if (s.mastery)` two extra `Fall` on Cursed foes.

**Base look, confirmed in code: real, as designed** (Synty `FX_LightningStrike_01`, arcs, line discharge).
One layer to swap in lane 2: `witchfall.mark` is Brushwork `curse_mark` (the Brushwork set read as smoke on
the Knight); replace with the Hex ink on a textured Synty decal the lane picks in audition. Not a Path piece.

### 5.1 Side A: Forked Fall

Reference: Diablo chain / multi-strike lightning, Vampire Survivors Lightning Ring. Twist: only Cursed foes
draw the extra bolts, so Witchmark sets the size of the storm. Payoff: 3 strikes per cast.

Path card: **"Two more bolts fall on other Cursed foes."**
Hook: the existing extra-`Fall` branch with `Forks.A(s)`; extra bolts 0.15 s apart, each full damage.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `witchfall.a.four` | Four Falls | Four more bolts fall, not two. | extras 2 → 4 |
| `witchfall.a.any` ★ | Open Sky | The extra bolts also fall on foes that are not Cursed, and Curse them. | extras fill from nearest non-Cursed foes within 10 m; Curse 8 s |
| `witchfall.a.wide` | Wide Fall | Each bolt's blast is twice as wide. | splash radius ×2 |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Extra bolts | the base strike at 0.75× on each extra foe, then a violet orb with a turning ring burns for a moment where each one landed | strike 6 m tall; orb and ring 1 m, 0.6 s | base `witchfall.strike` + new `witchfall.a.ember` = AllIn1 `Holy Aura` (violet copy; looping, start 1 s in) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/5,4). No owned piece gives rising lines. |

Test: `-forks "witchfall=A"` with 3 Cursed dummies: three strikes land within 0.4 s.

### 5.2 Side B: Black Sky

Reference: execute-and-reset skills (Diablo III, Hades "on kill, refresh"). Twist: the reset needs the kill,
so Curse (×1.2, ×2 from Witchfall) is what makes it chain. Payoff: one cast can become three in 3 s on
elites.

Path card: **"One bolt, twice as heavy. If it kills, Witchfall is ready again at once."**
Behaviour: 800% Power, no extra bolts; if the main target dies, cooldown = 0 (the cast clip, about 0.9 s, is
the only limit). Hook: `Forks.B(s)` in `Fall` (damage ×2, kill check → `s.cooldownLeft = 0`).

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `witchfall.b.doom` | Doom | Triple damage to a Cursed foe, not double. | Cursed target ×2 → ×3 |
| `witchfall.b.scar` ★ | Black Scar | The ground where it lands burns black for 3 seconds and Curses foes that cross it. | 2 m patch, 3 s, Curse 8 s on entry, 20% Power per 0.5 s |
| `witchfall.b.quake` | Skyfall | Foes near the landing are staggered. | stagger 1 s within splash radius |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Strike | the sky darkens over the target for 0.3 s, then one thick violet-black column comes down | column 9 m tall, 1.6 m wide (it rendered a bit thin at 1.2 m), 0.5 s | new `witchfall.b.column` = AllIn1 `Toon Beam Orange` (violet / `#2A1B52` copy, turned vertical; charge-sphere layers off) over the base strike (confirmed on the 11 Dec render) |
| Landing | a turning violet disc with a dark core on the ground | 2 m, 1 s (3 s with Black Scar) | new `witchfall.b.scorch` = AllIn1 `Purple Area` (its own violet with the dark core; keep the violet streaks visible, do not darken to black) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/7,3) |

Test: `-forks "witchfall=B"`: on a row of 4 Cursed weak dummies, four casts chain with no cooldown; on a
Lord it is one heavy hit every 8 s.

**When each wins.** Forked Fall: packs, with Plague Mark feeding Cursed targets. Black Sky: elites and Lords
after Second Mark; in a pack it chains only while each bolt kills.

---

## 6. Red Tide

Today [code]: `Tide` (cooldown 10 s, 160% Power, radius 4.5 + 0.45 per Area): 9 plumes, throws foes
`tideTravel` 2.5–5.5 m, Bleed; `s.mastery` Undertow: 1 s later pulls XP in and heals 3% per Bleeding foe
(max 5). Base look: AllIn1 Water Splash plumes in wine, `FX_PowerDraw_01` pull.

### 6.1 Side A: Undertow

Reference: Vampire Survivors heal-on-area (Soul Eater), Diablo blood nova sustain. Twist: heal counts
Bleeding foes, so every Blood spell raises it. Payoff: up to 15% life back 1 s after each cast.

Path card: **"A second later the tide pulls back: it draws in the spoils on the ground and heals you for each Bleeding foe."**
Hook: the existing Undertow block with `Forks.A(s)`.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `redtide.a.deep` | Deep Draw | Each Bleeding foe heals you twice as much. | 3% → 6% (max 5 foes) |
| `redtide.a.drag` ★ | Drag Under | The undertow drags the thrown foes back to you. | pull foes thrown by this cast to 2 m from the hero over 0.4 s |
| `redtide.a.bite` | Second Wave | The undertow hits foes for half the tide's damage. | 80% Power in the tide radius at the pull |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Pull (+1 s) | on each Bleeding foe dark red runs down in thick drips; the base pull streaks run to the hero | 0.9 m tall per foe, 0.6 s | new `redtide.a.drip` = Dark Fortress `FX_Dripping_Wall_01` (its own dark red, no recolour; it builds up slowly, so simulate 20 s ahead before showing it) (re-picked by eye 11 Dec, catalogue tile DarkFortress_1/1,3) + base `redtide.pull` |

Test: `-forks "redtide=A"` at half life with 5 Bleeding foes: life rises 15% one second after the cast.

### 6.2 Side B: Riptide

Reference: Brotato / Halls of Torment knockback builds; Knight's Driven Back in this game. Twist: thrown
foes are the weapon. Payoff: a pack thrown into the next pack takes the tide twice.

Path card: **"The tide throws foes twice as far. Foes thrown into other foes hurt them."**
Behaviour: travel ×2 (5–11 m); where a thrown foe lands, foes within 1.5 m take 60% Power and stagger
0.5 s. Hook: `Forks.B(s)` in `Tide`; landing check as the Knight's `ScatterAtRest`.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `redtide.b.stun` | Breakwater | Thrown foes are staggered for 1.5 seconds where they land. | stagger 1.5 s on the thrown foe |
| `redtide.b.slick` ★ | Red Shore | The tide leaves blood on the ground for 4 seconds. Foes that cross it Bleed. | the tide's area stays 4 s; Bleed on entry |
| `redtide.b.haste` | Rising Tide | When it throws five or more foes, the next tide is ready in half the time. | cooldown ×0.5 for the next cast |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Cast | a low wine wall of water bursts up in a ring around the hero as the plumes go out. **No tall spout:** the only owned tall column (Fire Tornado) vanished when tinted wine. | ring 2.6 m wide, 1 m tall, 0.4 s | new `redtide.b.wall` = AllIn1 `Red Area` (wine copy, scale 2) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/7,6) |
| Landing | a short wine flash with a spike, pointing up, where each thrown foe hits | 1.2 m, 0.2 s | new `redtide.b.crash` = AllIn1 `Gun Muzzle Flash` (wine copy at the bright end `#8A2A40` with a pale core; scale 2.5) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/5,3) |

Test: `-forks "redtide=B"`: 6 foes near, 6 foes 8 m behind them; the far 6 take damage from the landings.

**When each wins.** Undertow: sustain builds (Blood Engine), low life. Riptide: crowd control and damage;
the right pick with no other Bleed source.

---

## 7. Bloodstones

Today [code]: `Stones`: 3 + Count stones orbit at 2.6 m + Area, 180°/s; each cuts every 0.5 s for 50% Power,
Bleed, life steal; `s.mastery && Hp < 50%` ×2.

**Base look, confirmed in code: a stand-in.** The catalogue prefab is `FX_Hewn_ward_blood` (Hewn), its
renderer is switched off and replaced by a project-made mesh (`cat.socketMesh`) on the untextured procedural
`SorcererCrystal.shader` material. That is an untextured crystal: it fails the look rules. **Real look
(lane 3 builds it before the Paths):**

| Part | Spec |
|---|---|
| Stone | Dungeon Realms `SM_Prop_Gem_04` (`Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Gem_04.prefab`, guid `89c4fbcfe06d34e4ab8e2d4c9b436c33`), 0.45 m tall, on a copy of its own material `PolygonDungeonRealms_01_A` (Synty shader kept) tinted `#6B1A2E`; rough cut, not a jewel shine. If the cut reads as jewellery, audition `SM_Prop_Gem_01`–`07` and take the roughest. |
| Motion | each stone tumbles on its own axis (120°/s) while orbiting; a short wine smear behind it (0.6 m) from the base `bloodstones.cut` splat stretched along the orbit |
| Cut | base `bloodstones.cut` (`FX_BloodSplat_Small_01`) at the foe, as today |
| Remove | the Hewn prefab, `socketMesh` and `bloodCrystal` material from this spell |

### 7.1 Side A: Blood Price

Reference: low-life builds (Path of Exile, Vampire Survivors Bloody Tear + low HP). Twist: the stones are
both the risk payoff and the heal, so the player rides half life. Payoff: below half life, double damage.

Path card: **"While you are below half life, the stones turn twice as fast and cut twice as hard."**
Hook: the `s.mastery && Hp < 50%` test becomes `Forks.A(s) && …`; orbit speed ×2 added.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `bloodstones.a.feed` | Feeding Stones | Below half life, each cut heals twice as much. | life steal ×2 under 50% |
| `bloodstones.a.early` | Early Price | The stones speed up from three-quarters life. | threshold 50% → 75% |
| `bloodstones.a.answer` ★ | Blood Answer | When you are hit, the nearest stone cuts the attacker. | on hero damaged: 150% Power + Bleed to the attacker within 8 m, at most once per 0.5 s |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Below the threshold | dark red arcs whirl round the hero at the stones' orbit; they stop when life is back above. **No per-stone ribbon:** no owned trail reads. | arcs 5 m across, replayed every 0.5 s | new `bloodstones.a.whirl` = AllIn1 `Digital Muzzle Flash` (its own dark red; brightness ×1.6, it is faint as shipped) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/2,3) |

Test: `-forks "bloodstones=A"`: set life to 40%: stones visibly double their speed and dark red arcs whirl round the hero; set
100%: back to base.

### 7.2 Side B: Hurled Stones

Reference: Vampire Survivors Cross / boomerang weapons. Twist: it picks the strongest foe, giving a melee
orbit spell a reach of 12 m. Payoff: every 3 s, 300% to the biggest foe on screen.

Path card: **"Every few seconds a stone leaves the circle, flies at the strongest foe and returns."**
Behaviour: every 3 s one stone flies at 16 m/s to the foe with the highest max life within 12 m; 150% Power
+ Bleed to every foe on its line, out and back (so 300% to the target); the orbit keeps its other stones.
Hook: `Forks.B(s)` timer in `Stones`; flight as a `Projectile` with the stone mesh.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `bloodstones.b.pair` | Paired Stones | Two stones leave together, each at a different foe. | 2 per throw (second strongest foe) |
| `bloodstones.b.quick` | Quick Hands | A stone leaves every 2 seconds. | 3 → 2 s |
| `bloodstones.b.hop` ★ | Thirsting Stone | A hurled stone that kills flies on to the next strongest foe before it returns. | on kill: one more target within 8 m, max 2 hops |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Flight | the stone leaves the orbit, tumbling, with the base smear stretched behind it. **No streak piece:** no owned trail reads. | smear 1.5 m | stone mesh + base `bloodstones.cut` smear (11 Dec) |
| Hit | a hard bright stab-streak with a star at the target, along the stone's flight | 1.5 m, 0.2 s | new `bloodstones.b.stab` = Synty ParticleFX `FX_SwordStab_01` (wine copy `#8A2A40`, white core kept; scale 1.5) (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_4/5,2) |

Test: `-forks "bloodstones=B"`: one elite at 10 m behind 6 weak foes: the stone goes to the elite, cuts the
weak foes on its line, and returns to its place in the orbit.

**When each wins.** Blood Price: with Undertow or Seeping Shield (you can stay low and live). Hurled
Stones: any build without sustain, and against Lords at range.

---

## 8. Grave Spikes

Today [code]: `Spikes` (cooldown 5 s, 150% Power): a line of `Spikes` = 4 + Count spikes 2 m apart, radius
1.7 + 0.15 per Area, Brittle (foe takes ×1.2), knock 1.2; `s.mastery` → two lines at ±18°, 70% each. Also
cast on roll (`Abilities.cs`). Base look: `spikes.row` is a baked Sigil `bone_burst`; lane 3 checks it
against the texture rule when it touches the spell.

**Number change (check 4):** see 10.4 for the share target; the Path numbers below are set for it.

### 8.1 Side A: Forked Grave

Reference: Diablo II Bone Spear → Bone Spirit fan upgrades; Vampire Survivors Knife spread. Twist: the fork
covers the dodge directions, and it also fires on roll. Payoff: a 36° cone instead of a line.

Path card: **"The line splits in two, one to each side."**
Hook: the existing two-line branch with `Forks.A(s)` (±18°, 70% each).

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `spikes.a.third` | Third Grave | A third line runs straight ahead. | adds the 0° line at 70% |
| `spikes.a.stand` ★ | Standing Graves | The spikes stay up for 3 seconds and hurt foes that touch them. | spikes persist 3 s; 30% Power per 0.5 s on contact; no blocking |
| `spikes.a.rot` | Old Bone | Brittle from the spikes lasts twice as long. | Brittle time ×2 |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Cast | a ring of bone chips scatters at the split point in front of the hero, then both lines run | 1.8 m wide, 0.5 s | new `spikes.a.kick` = Rivals `FX_Fire_Circle_01` (ivory copy) (re-picked by eye 11 Dec, catalogue tile FantasyRivals_1/2,2) + base rows. Weakest pick: if the chips read as squares, this moment goes without a piece (the two lines are the look). |

Test: `-forks "spikes=A"`: two lines at ±18°; `+third` three; `+stand` the spikes are still up 3 s later.

### 8.2 Side B: Marching Graves

Reference: Diablo III Seismic Slam / wave skills, Halls of Torment advancing shockwaves. Twist: each
eruption pushes foes into the next one. Payoff: 13 m of reach in 0.7 s.

Path card: **"The line erupts three times, each one further out."**
Behaviour: three rows of 3 + Count spikes, set across the aim (1.5 m apart), at 3 m, 7 m and 11 m, 0.35 s
apart; each row 60% Power, Brittle. Hook: `Forks.B(s)` in `Spikes` using `SpikeFront` three times.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `spikes.b.fourth` | Fourth March | The line erupts a fourth time. | row 4 at 15 m |
| `spikes.b.swell` | Swelling Graves | Each eruption hits harder than the one before. | +30% per row (60 / 78 / 96 / 114%) |
| `spikes.b.shove` ★ | Driven On | Each eruption throws foes forward into the next. | knock 1.2 → 4 m along the aim; bosses and Lords not moved |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Between rows | low ivory streaks rush along the ground from one row to the next | 3 m long, 0.35 s per hop | new `spikes.b.wave` = Synty ParticleFX `FX_Wind_01` (ivory copy, scale 2; looping, start it mid-cycle) (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_4/6,3). Thin: if it does not read, no piece (three rows erupting in turn are the look). |

Test: `-forks "spikes=B"`: three eruptions at 3 / 7 / 11 m, 0.35 s apart; `+shove` moves a pack from row 1
to row 3.

**When each wins.** Forked Grave: foes close and around you, roll-heavy play. Marching Graves: foes coming
down a lane, kiting backward, and with Grave Bolt (same line).

---

## 9. Charnel Skull

Today [code]: `Skull` (cooldown 6 s, 140% Power): 5 + Count hops at 14 m/s between foes up to 5 m apart,
arc 1.2 m; `s.mastery` → 2.5 m burst at the last hop for 100% Power.

**Base look, confirmed in code: real.** A Synty skull mesh (`cat.boneMesh`, Dark Fortress skull) with
textured bone materials and corpse-light eyes, 0.70 m wide, dust trail, dirt bounce. Keep it. One layer to
check in lane 3: `charnelskull.break` is a baked Sigil `urn_break` (texture rule).

### 9.1 Side A: Last Laugh

Reference: chain lightning that ends in a blast (Diablo), Vampire Survivors bouncing weapons with a final
explosion. Twist: the blast position is where the chain ends, so more bounces carry it deeper. Payoff: one
2.5 m burst per cast, in the middle of the pack.

Path card: **"On its last bounce the skull bursts and hurts every foe near it."**
Hook: the existing burst with `Forks.A(s)`.

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `charnelskull.a.loud` | Loud Laugh | The burst is half again as wide. | 2.5 → 3.75 m |
| `charnelskull.a.crack` | Cracked Bone | The burst makes foes Brittle. | Brittle 4 s on foes hit by the burst |
| `charnelskull.a.every` ★ | Every Laugh | The skull also bursts, smaller, on every bounce. | each hop: 1.5 m, 40% Power |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Last bounce | the skull stops, jaw open, then a hard star-flare in ivory with corpse-light in the core | 2.5 m (3.75 m), 0.4 s | new `charnelskull.a.laugh` = Synty ParticleFX `FX_GlowSpot_01` (ivory copy, core pale green-white as the skull's eyes; scale 1.7) (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_2/2,1) + base `charnelskull.break` |

Test: `-forks "charnelskull=A"`: the sixth hop ends in a burst that hits every dummy within 2.5 m.

### 9.2 Side B: Twin Skulls

Reference: Vampire Survivors "Amount +1" evolutions; Diablo multishot. Twist: two chains never share a
target, so cover doubles, not overkill. Payoff: 12 hits per cast instead of 6.

Path card: **"Two skulls are thrown, each at a different foe."**
Behaviour: second skull released 0.12 s later at the second nearest foe; a skull never hops to the foe the
other one hit last; each skull 80% of base damage. Hook: `Forks.B(s)` in `CastFrames` (two `Skull` calls,
shared exclude list).

| id | Name | Card text | Exact effect |
|---|---|---|---|
| `charnelskull.b.chase` | Long Chase | The skulls reach foes further apart. | hop range 5 → 8 m |
| `charnelskull.b.jaw` | Jaw Lock | Each skull's first hit staggers the foe. | stagger 1 s on hop 1 |
| `charnelskull.b.hungry` ★ | Hungry Skulls | A skull that kills bounces once more. | +1 hop per kill, max +4 per skull |

| Moment | What appears | Size / time | Piece |
|---|---|---|---|
| Throw | a second, different skull leaves the off hand side and arcs the other way, a curl of bone dust behind it | skull 0.65 m; curl 1 m | second skull = Dark Fantasy `SM_Prop_Skull_04` mesh **on the base skull's bone material with the same corpse-light eyes** (its own Synty atlas material rendered flat grey on 11 Dec; do not use it) + new `charnelskull.b.curl` = Synty ParticleFX `FX_Swirl_02` (ivory copy) (confirmed on the 11 Dec render) |

Test: `-forks "charnelskull=B"`: two skulls visibly different, on different foes at every hop.

**When each wins.** Last Laugh: dense packs (the burst hits many). Twin Skulls: spread foes and long
chains, and Bolt Storm (more Brittle targets). Twin Skulls at 2 × 80% beats Last Laugh on single chains but
has no area; Last Laugh wins from about 5 foes inside the burst.

---

## 10. Checks

### 10.1 No dominated pick

- **Hero select.** This doc adds no pick there: the Sorcerer starts with Staff Bolt only. In battle 1 the
  only new spells from level-up cards are Bone (Grave Spikes, Charnel Skull); battle-1 spoils then offer one
  Hex, one Frost and one Blood spell. Bone is early for everyone, so it must not also be the strongest:
  see 10.4 (Spikes share cap).
- **Each pair.** "When each wins" is the last paragraph of every section. Shortest form:

| Spell | Side A wins when | Side B wins when |
|---|---|---|
| Staff Bolt | many weak foes, wide fronts | deep columns, tough foes, bunched packs |
| Hoarfrost | you can hold foes in one place | you fight inside the pack |
| Glacier Heart | you keep moving | one big pack, zone builds |
| Witchmark | Lords, elites, thin waves | thick weak waves |
| Witchfall | packs with many Cursed foes | elites and Lords |
| Red Tide | you need healing | you need control and damage |
| Bloodstones | you have sustain and ride low life | no sustain; Lords at range |
| Grave Spikes | foes around you, rolling | foes down a lane, kiting |
| Charnel Skull | dense packs | spread foes |

### 10.2 Six slots: do Paths open and do side cards arrive?

Model of `Build.RollOffers17` (4,000 marches, 41 hands = the long march's level 42; the 9-row figure was
about 33; weights as in code: upgrade 1.6 + 0.8 per upgrade owned, Path pair forced at 4 upgrades, side card
3, last card 6, new skill 1.5 then 0.8, passive 1.0, one card per skill per hand). An estimate, not a bot run.

| Player | Skills held | Paths opened | Sides finished | Side cards taken | First Path at hand | Finish ≥ 1 side |
|---|---|---|---|---|---|---|
| Favours Staff Bolt, then its side cards | 5.9 | 2.7 | 1.8 | 7.1 | 9.5 | 99% |
| Favours one spell | about 6 | 2.8 | 1.7 | 6.5 | 11 | high |
| Picks at random | 5.5 | 2.4 | 0.2 | 2.1 | 21 | 18% |

Result: with 6 skills, Paths open (first at about level 10–12, i.e. battle 3–4) and a player who takes side
cards gets 6–7 of them. 2.7 Paths is a little under the long march's "3 Paths" hope. Not a rule change: one
number to try if the bot confirms it (side card weight 3 + 0.8 per upgrade on that skill: sides finished
1.8 → 2.1, random picker 18% → 48%). Staff Bolt's fourth card fits: its side needs 4 of the ~7 side cards.

### 10.3 The four 7.2 builds on a dealt march

Map rows: Bone 1–5, Hex 2–4, Frost 4–8, Blood 5–8. Level-up new-skill cards come from Bone plus the Domain
of the land being fought. Battle-1 spoils: one Hex, one Frost, one Blood spell. Battle-start levels:
1, 5, 8, 11, 14, 16, 20, 23, 26, 29, 31, 33, 36, 39.

| Build | Spells and where they come from | Paths open about | Domain bonuses (Lord +2, battle +1) | Verdict |
|---|---|---|---|---|
| Bolt Storm | Bolt (start); Spikes, Skull, Bulwark from level-up in battle 1–2 | Bolt level 10, Skull / Spikes 16–22 | Bone 3 by row 3; Bone 6 with the Graven Hollow Lord | reachable on every march |
| Witch-hunter | one Hex spell at battle-1 spoils, the other from level-up on a Hex land (rows 2–4); Grave Circle shared | first Hex Path 14–18, second 22–28 | Hex 3 needs the Hex Lord + one Hex land (max 4 at Night) | reachable; route must take 2 Hex lands |
| Winter Siege | one Frost spell at battle-1 spoils; the second only from a Frost land (row 4+, level 16+) or a lucky row-2 / row-4 spoils tag | first 14–18, second 26–32 | Frost 3 from row 4 on (max 5 at Night) | reachable, second Path late: its last side card may not land |
| Blood Engine | one Blood spell at battle-1 spoils; the second from a Blood land (row 5+, level 23+) or a spoils tag | first 14–18, second 31–36 | Blood 3 by row 6; Blood 6 with the second Blood Lord | **tight**: the second Blood Path opens in the last third |

Findings for the lead (no rule added here):
- BUILD_DESIGN 7.2 lists "Bone 9 / Hex 9 / Frost 9 / Blood 9". Under the long-march points (Lord +2) no
  Domain reaches 9 at Night; the builds work on the first bonus (3), Bone and Blood can reach 6, and 9 is a
  Storm goal. 7.2 should say so.
- Winter Siege and Blood Engine depend on the second spell's arrival. The bot should log the level at which
  each build holds both of its Domain spells. If Blood is later than level 20 in most marches, the existing
  lever is the row-2 spoils tag (already per slot); no new system.

### 10.4 Witchmark share and the Spikes share

1 Dec proof: Witchmark 1.6% of damage; Marrow Shards + Spikes 56% (Shards now parked).

| Fix | Number |
|---|---|
| Witchmark base | cooldown 3 → 2.5 s; Curse 6 → 8 s |
| Second Mark | 2 bolts (3 with Third Mark); ×2 on already Cursed foes (Twice Cursed): about 4–6× the base Witchmark damage on a Lord |
| Plague Mark | up to 6 darts per Cursed death at 40% Power; Rot 15% Power per second on every Cursed foe |
| Witchfall | already ×2 on Cursed; Black Sky 800% and Doom ×3 make the Curse the multiplier that matters |
| Grave Spikes | Forked Grave lines stay 70%; Marching Graves rows 60%; no side adds spikes per row beyond the Count cards |

What the bot measures (per build, 200 dealt marches, per battle and per march):

| Measure | Target |
|---|---|
| Witchmark direct damage share, Witch-hunter | ≥ 10% |
| Witchmark + Witchfall share, Witch-hunter | ≥ 35% |
| Share of all damage that lands on Cursed foes, Witch-hunter | ≥ 60% |
| Curse uptime on Lords and elites | ≥ 70% |
| Plague darts per minute; Witchfall hits on Cursed targets | logged (no target) |
| Any single spell's share, any build | ≤ 40% |
| Grave Spikes + Charnel Skull share, Bolt Storm | ≤ 40%; Spikes alone ≤ 30% |
| Enemies within 6 m of the hero, idle seconds per battle | logged, as on the Knight |

If Witchmark is still under 10%: raise Plague dart damage 40 → 60% and Rot 15 → 25% before touching the base.

### 10.5 Effect pieces: paths and GUIDs

Every path below exists on disk (checked 11 Dec) and its GUID is read from its `.meta`. No GUID repeats in
this table. None is named in the Sorcerer catalogue, the current `KnightFxBuild*.cs` / `KnightFxFork*.cs`,
`StormStrikes.cs`, the Sigil bake, the enemy weapon bake or any arena builder. Earlier, now inactive, bindings
of the re-picked pieces are listed under the table.

Prefixes: **T** = `Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/`;
**P** = `Assets/Synty/PolygonParticleFX/Prefabs/`; **R** = `Assets/Synty/PolygonFantasyRivals/Prefabs/FX/`;
**DR** = `Assets/Synty/PolygonDungeonRealms/Prefabs/`; **DF** = `Assets/Synty/PolygonDarkFantasy/Prefabs/`;
**FO** = `Assets/Synty/PolygonDarkFortress/Prefabs/FX/`; **H** = `Assets/Hovl Studio/Sword slash VFX/Prefabs/`.

| Key | Path | GUID |
|---|---|---|
| `bolt.a.split` (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_3/5,4) | P`FX_RainbowSparkle_01.prefab` | `0058d5de97db72045a6e7a53526e4937` |
| `bolt.b.orb` (confirmed on the 11 Dec render) | T`Plasma Ball.prefab` | `d56b87557a2d32340bf36655f72d7ef8` |
| `bolt.b.wash` | none: no owned piece reads (11 Dec) | — |
| `bolt.b.end` (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_3/5,2) | P`FX_RainbowGlow_01.prefab` | `bb6904452295d0d4ba1ce77f66662d0a` |
| `hoarfrost.a.whirl` (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_2/8,5) | P`FX_MagicBlast_01.prefab` | `79f561344a9b0d54bb31290904c765bb` |
| `hoarfrost.b.creep` (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_4/4,3) | P`FX_Swirl_01.prefab` | `3ccd54180d4b3e54eaf3027dcaf14742` |
| `hoarfrost.b.melt` | none: no owned piece reads (11 Dec) | — |
| `glacierheart.a.bloom` (confirmed on the 11 Dec render) | DR`Environments/SM_Env_Crystals_Cluster_Large_02.prefab` | `c20f45e06be0ebe43aa33b74913eba10` |
| `glacierheart.a.glint` (confirmed on the 11 Dec render) | DR`FX/FX_Big_Sparkle_01.prefab` | `9f21036c7c5308c4797dc95d8aba17d2` |
| `glacierheart.b.swirl` (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_4/4,5) | P`FX_Swirl_03.prefab` | `2cfd9cf3b1dc4ad489f9d2a7574d2463` |
| `witchmark.a.star` (was `.ribbon`) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/7,4) | T`Purple Impact.prefab` | `ca168918dcbdf16499c659dd970e55c3` |
| `witchmark.b.pillar` (was `.swirl`) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/3,1) | T`Evil Aura.prefab` | `4779b010dbd1403488ea49e9d17ffd85` |
| `witchfall.a.ember` (was `.rise`) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/5,4) | T`Holy Aura.prefab` | `586feea8620dbf144a7df821bbc81ae6` |
| `witchfall.b.column` (confirmed on the 11 Dec render) | T`Toon Beam Orange.prefab` | `5fd51f8a759b0ee47a7514f35dceda52` |
| `witchfall.b.scorch` (re-picked by eye 11 Dec, catalogue tile AllIn1_1/7,3) | T`Purple Area.prefab` | `eb8b1e24c1e847e468ff4293c7d56b7e` |
| `redtide.a.drip` (re-picked by eye 11 Dec, catalogue tile DarkFortress_1/1,3) | FO`FX_Dripping_Wall_01.prefab` | `bdd9d74c124e7174087c2735639f54b6` |
| `redtide.b.wall` (was `.spout`) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/7,6) | T`Red Area.prefab` | `e3f2adf95423d494fb1bff5a380480f4` |
| `redtide.b.crash` (re-picked by eye 11 Dec, catalogue tile AllIn1_1/5,3) | T`Gun Muzzle Flash.prefab` | `09e753e00edbb714ebf549c2dd326f01` |
| `bloodstones.stone` (new base; shape confirmed on the 11 Dec render, the blue was a sheet tint bug) | DR`Props/SM_Prop_Gem_04.prefab` | `89c4fbcfe06d34e4ab8e2d4c9b436c33` |
| `bloodstones.a.whirl` (was `.ribbon`) (re-picked by eye 11 Dec, catalogue tile AllIn1_1/2,3) | T`Digital Muzzle Flash.prefab` | `df2e711cc0744ce45819d3540feb0dc1` |
| `bloodstones.b.streak` | none: no owned piece reads (11 Dec) | — |
| `bloodstones.b.stab` (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_4/5,2) | P`FX_SwordStab_01.prefab` | `16b154ffbfe6c5841b0a46456345a632` |
| `spikes.a.kick` (re-picked by eye 11 Dec, catalogue tile FantasyRivals_1/2,2) | R`FX_Fire_Circle_01.prefab` | `d7974f8657de17b419d82f0d9530a5a0` |
| `spikes.b.wave` (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_4/6,3) | P`FX_Wind_01.prefab` | `60d9c53605152d3459e9db61f5d3bad2` |
| `charnelskull.a.laugh` (re-picked by eye 11 Dec, catalogue tile Synty ParticleFX_2/2,1) | P`FX_GlowSpot_01.prefab` | `6066b7833d493734a9af353bbd046758` |
| `charnelskull.b.skull` (mesh only; base bone material, not its grey atlas material) | DF`Props/SM_Prop_Skull_04.prefab` | `818ed293b255e9d4daac6c06eee0a60e` |
| `charnelskull.b.curl` (confirmed on the 11 Dec render) | P`FX_Swirl_02.prefab` | `9efac3ef75f3a054f93c32ffa91c05e7` |

**11 Dec re-pick.** The first picks were made from layer and material names; 19 of 27 failed when rendered
(`Logs/pathfx/pathfx_sheet_*.png`). Every row marked "re-picked by eye" was chosen from its tile in the picture
catalogue (`Logs/fxcat/*.png`, tile = sheet/row,column), where it visibly fills its tile next to the Sorcerer.

- **Probable cause of the "invisible" fails (not verified):** dark wine and violet-black tints on additive
  materials add almost no light. Tint additive copies to the bright end of the family (`#8A2A40`, `#7B4FD6`) and
  keep a pale core, or use pieces that are already the right colour (marked "its own" above).
- **Looping pieces** (`Evil Aura`, `Holy Aura`, `FX_Dripping_Wall_01`, `FX_Wind_01`, `FX_Swirl_*`) peak late in the
  catalogue; start them part-way into their cycle (`ParticleSystem.Simulate`) or they show nothing in a 0.5 s moment.
- **Earlier bindings of the re-picked pieces, all inactive today:** `Purple Impact`, `Red Area`, `Holy Aura`,
  `Evil Aura`, `Purple Area` are in the shared library under keys nothing plays (`k_hex_hit`, `k_area_red`,
  `k_aura_gold`, `k_aura_evil`, `k_area_hex`); `Evil Aura` and `Purple Area` are also sources in the old Step-8
  table (War Cry, since rebuilt, and the parked Glyph: if Glyph returns it needs another disc). `FX_MagicBlast_01`
  is the library `burst` played only with `-legacyanim`. `FX_SwordStab_01`, `Digital Muzzle Flash` and
  `Gun Muzzle Flash` appear in the 7 Dec ledger for the Knight but no current build script names them.
- **Moments left without a piece** (nothing owned reads): Grave Bolt ground wash, Creeping Frost melt splash,
  Second Mark ribbon in flight (replaced by a star at the hit), Blood Price per-stone ribbon (replaced by arcs
  round the hero), Hurled Stones flight streak, Riptide tall spout (replaced by a low ring wall). Weak, may also
  go: `spikes.a.kick`, `spikes.b.wave`, `hoarfrost.b.creep`.
- The owned pool that reads from the battle camera is small (about 40 of 374, most already bound). A trail pack
  and a liquid/blood pack would be the first things to buy if the owner wants these moments filled.

Layers to switch off: `Toon Beam Orange` charge-sphere layers. Judge every piece by eye on the effects sheet: a
visible square or quad edge is a fail.

Spares, chosen by eye from the catalogue (use each once):

| Path | GUID | Good for |
|---|---|---|
| P`FX_Swirl_Fast_01.prefab` (confirmed on the 11 Dec render) | `e57dd934961ce0e4d9f17115bb382f19` | fast ground curls |
| P`FX_Fireworks_Medium_Blue_01.prefab` (tile Synty ParticleFX_1/7,2; bursts late, start 3 s in) | `b7b829cd4d996b54ab15cbdc5de62a02` | Frost sparkle burst |
| P`FX_Fireworks_Large_Red_01.prefab` (tile Synty ParticleFX_1/7,1; bursts late, start 3 s in) | `ca38b4fca70a84e47892790122a1ec48` | Blood spray burst (wine copy) |
| DR`Props/SM_Prop_Gem_01.prefab` | `061cb3c332b609645944473ae3e5ca43` | other stone cut |

Dropped after the 11 Dec render (do not use): `FX_Small_Energy_Soft_01`, `Green Area`, `Explosion Galaxy`,
`Blue Tornado`, `Blue Area + Distort Sphere`, `FX_WaterDrip_01`, `Water Shield`, `Pink Trail`, `FX_Magic_Swirl_01`,
`FX_Spirit_Lines_01`, Dark Fantasy `FX_Portal_01`, `FX_Blood_Drip_01`, `Fire Tornado`, `FX_Rain_Collision_01`,
`Fire Trail`, `Fire Bullet`, `Prick 4`, `FX_Sand_Waterfall_Base_01`, `Sand Shield`, `Toon Explosion`, `Magic Spiral`,
`Fire Shield`, `Green Portal`, `FX_Sparkle_Orbit_02`, `FX_Portal_Sparkles`.

Do not use (taken or failing): AllIn1 `Lightning Strike`, `Electricity` (Storm weather), `Slash Magic`,
`Magic Explosive Spell`, `Blue Fire` (bakes); Synty `FX_Lightning_Background_01`, `FX_Rain_Splash_01`,
`FX_Fire_Blue_Small_01` (enemy weapons); `FX_Electricity_01`, `FX_Nuke_*`, `FX_Fire_Swirls_01`,
`FX_Small_Energy_Cube_01`, `FX_Lava_Rocks_Spread_01` (no texture); everything in `FX/Hewn`, Brushwork, Kevin
Iglesias; any Hovl slash on the Sorcerer.

### 10.6 Changes from BUILD_DESIGN 2.3

| What | Check it failed | Replacement |
|---|---|---|
| Still Heart "darts become the parked Rime Lance spear" | look rules: the spear is `FX_Hewn_missile_frost` (Hewn, untextured) | the Heart's own textured spike mesh with its own dart trail (3.2) |
| Glacier Heart card text "the orb" | plain words: the spell on screen is an ice boulder | "the Heart" |
| Grave Bolt last card had text but no name | every card needs a title | **Grave March**, same text |
| Witchmark base cooldown and Curse time | check 4 (1.6% share) | 2.5 s and 8 s (4) |
| 7.2 "Domain 9" per build | long-march points: 9 is not reachable at Night | builds stand on the first bonus; 6 and 9 are goals (10.3) |

All 18 side names, A/B choices and Path card texts are otherwise as approved.

---

## 11. Owner decisions (11 Dec, after this doc)

- **Staffs by look:** first look = staff 2 (`Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Staff_01.prefab`),
  second look = staff 3 (`Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Staff_01.prefab`), third look = staff 11
  (`Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Staff_06.prefab`). Numbers from the staff sheet
  (`Logs/staffsheet/staffs_pick.png`). Today's bundle staff is dropped. **Four looks (KnightLooks milestones 1, 8, 20
  Lord wins):** start = staff 2; after 1 win = staff 2 with a new robe; after 8 wins = staff 3; after 20 wins = staff 11 (owner).
- **Black Sky** (5.2): violet-black column and dark turning scorch: OK as written.
- **Bloodstones** (7): faceted cut gems (`SM_Prop_Gem_04`, wine copy), as written (lead's choice; owner left it to us).
- **Grave March** (`bolt.b.march`, 1.2): casts 1 and 2 stay quick darts; the card makes them hit harder instead
  (+60% damage on casts 1 and 2, and Pierce cards widen the heavy burst by 10% each). The 1-2-3 rhythm stays (lead's
  choice; owner left it to us; the three-cast rhythm was agreed 7 Dec).
- **Heavy third cast clip:** the staff sheet shows `s_c_ray_in` lays the staff flat behind his head; use the fallback
  `k_c_bolt` at 0.7× speed (lead).
- **Staff flame:** `FX_Fire_Blue_Small_01` is taken by enemy weapons (10.5); lane 1 picks another owned flame and
  shows it on the effects sheet.
