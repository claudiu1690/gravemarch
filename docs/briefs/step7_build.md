# Step 7 "Battles that open quietly and differ": the build brief (Fable, 2026-11-27)

_Design brief for Codex lanes. Nothing is built. Sources: `docs/briefs/progression_design.md` sections 5, 6, 7 and 12,
and step 7 in `docs/plan/plan.json`. Code was read, not changed. Every number is a start value to tune; where the
design gave no number the line is marked **suggestion**._

**The goal (plan.json):** no battle starts with every enemy on you, and each battle has its own job.

**Words.** "Battle n" is your n-th battle of this conquest: `Battle.taken + 1`, wherever on the map it is. "Wake" is
the moment the battle really starts. A "Hold" includes a Lord province (a Hold that ends in a duel).

---

## 1. What step 7 covers

| # | plan.json item | Lane |
|---|---|---|
| 1 | Quiet opening on every battle kind: wanderers, startle, the alarm, the summoning by itself at 0:30 | Opening (Hold, March); Plan (Arena) |
| 2 | The six-minute count starts at the first startle or at 0:30 | Opening |
| 3 | No visible timer on Holds: sky in three steps, a war horn, a text line; the shrine countdown goes | Signals |
| 4 | Battle 1 (Risen Soldiers, one Bone Captain at 2:00, peak 50); crowd tables for battles 2 to 6; cap 110 from battle 7 | Plan |
| 5 | Features and enemies introduced slowly, battle by battle | Plan |
| 6 | A different army per province, opt-in risks, one event per battle, shown on the map | Plan (rules), Map (display) |
| 7 | Hold design: talk about how Holds should play | no lane: owner talk, section 8 |
| 8 | From step 5: the owner's picks from round 35 (music, sword sound, looks and names, Gallows Heath colour) | no lane: owner answers, section 8 |
| 9 | From step 5: Tomb-bearer and Slag Golem have no wave slot; the Cinder Hurler never shows in the Cinder Seat; red banners at Redwater | Plan |

Left out: the five "From step 5" items round 37 finished.

**Not in step 7:** new skills, the Sorcerer, sets, the map UI redesign (`r38_map_ui.md`), any change to carry,
rollback or the picks table.

---

## 2. Before the lanes start: one seam commit (Core A)

Last round two lanes each wrote their own rollback and XP. To stop that, Core A lands one small commit first. It adds
empty hooks and the shared contract, and changes no behaviour. After it, no two lanes edit the same file.

**In `Battle.cs`** (after this commit the file belongs to the Plan lane only):
- In `Begin`, the line `for (int i = 0; i < 14; i++) SpawnOne(false);` becomes `OpeningBegin();`. The stub in
  `BattleOpening.cs` still spawns the 14.
- In `Update`, just before `time += dt;`: `if (!OpeningTick(dt)) { Publish(); return; }`. The stub returns true.
- `TargetAlive`, `HordeKind` and the event times in `ActsDirector` read from `BattlePlan.Current`. The stub returns
  today's values.

**New files, created empty with their owners named in the header:**
- `Core/Scripts/BattleOpening.cs` (partial `Battle`): Opening lane.
- `Core/Scripts/BattlePlan.cs`: Plan lane.
- `Core/Scripts/BattleSky.cs`: Signals lane.

**In `Core/Contracts/GameContract.cs`** (additive; Core A is the only writer of this file in step 7):

| Member | Written by | Read by |
|---|---|---|
| `GameState.BattleWoke` (bool) | Opening | Signals, Plan |
| `GameEvents.Startled` (`Action<Vector3>`) | Opening | Signals (sound) |
| `GameEvents.Herald` (`Action<string, Vector3>`: kind, where) | Plan, raised 4 s before a big event | Signals (horn, text line) |
| `GameState.ActIndex` (exists) | Plan | Signals (sky step) |
| `ProvinceView.army`, `armyLine`, `eventName`, `eventLine` (strings), `risks` (list) | Plan | Map |
| `GameRequests.ChooseRisks` (`Action<List<string>>`) | Map | Plan |

**Systems with one owner, which no step 7 lane may write a second copy of:**

| System | Owner | Rule |
|---|---|---|
| Level and card carry, rollback on a loss | `Carry.cs` (round 37) | untouched |
| XP per battle and the picks table | `BattlePlaces.SetEntryXpBudget`, `Progression.Picks` (round 37) | untouched. A smaller crowd must still pay the same picks through this budget. If it does not, report it; do not add an XP rule |
| The battle clock (`Battle.time`) | Opening | nobody else starts, stops or offsets it |
| Who spawns, how many, when | `BattlePlan` (Plan) | one table. Skull extras, risks, armies and events all go through it |
| Skulls after a loss | `CampaignRules.cs`, `BattleRules.cs` (round 37; round 38 fixes the loss screen) | Plan folds `SkullReinforcements` into the plan's captain and elite counts and deletes nothing else |
| Sounds | `GMAudio*.cs` (Signals) | other lanes call a key; they add no clips |
| The battle HUD | `GMBattleHud.cs`, `GMBannerView.cs` (Signals) | |
| The map screen | `GMMapScreen.cs`, `GMProvinceTag.cs` (Map) | never two lanes at once, including the round 38 map UI build |

---

## 3. Lane 1: Opening (copy `opening`)

**Owns:** `BattleOpening.cs`, `Enemy.cs`, `Horde.cs`, `Anim.cs`, `R36AnimSet.cs`, `Library.cs` (clip registration
only), `BattleMarch.cs`. **Does not touch:** `Battle.cs` after the seam, `BattleArena.cs`, `BattleRegent.cs`,
anything in `UI/` or `Audio/`.

### Gate 0: the startle clip (before any behaviour code)
The clips exist in the project but have never been played on the enemy bodies:

| Clip | File |
|---|---|
| Look left, look right, look down (wander pauses) | `Assets/Synty/AnimationIdles/Animations/Sidekick/Masculine/Look/Actions/A_MOD_IDL_Look_L_Masc.fbx`, `A_MOD_IDL_Look_R_Masc.fbx`, `A_MOD_IDL_Look_Down_Masc.fbx` |
| Startle candidate 1 | `A_MOD_IDL_Look_L_Scared_Masc.fbx`, `A_MOD_IDL_Look_R_Scared_Masc.fbx` (same folder) |
| Startle candidate 2 | `Assets/Kevin Iglesias/Human Animations/Animations/Male/Social/Emotions/HumanM@Fear01.fbx` |
| Not to be used | `HumanM@Angry01` (it is the Bone Captain's rally shout) |

There is no clip named "startle". Render each candidate, cut to its sharpest 0.5 s, on three bodies:
`SkeletonSpecies_01`, `FantasySkeletons_03` and `CH_Thrall_A`, from the battle camera and from a close camera.
**Proof:** one contact sheet and one short video per candidate, plus the frame range used. Fable or the lead picks. If
none reads from the high camera, the fallback is: stop, snap to face the hero in 0.15 s, a 0.3 s flare in the eyes,
and the sound. The fallback needs no clip.

### Hold (and a Lord province)
- **At 0:00:** six of the province's horde kind (Risen Soldiers; Cinder Thralls in demon provinces), in two groups of
  three, each group 25 to 35 m from the hero, on walkable ground, the groups at least 20 m apart and not both on the
  same side. Nothing else on the field. Today's 14 at the start are gone.
- **Wandering:** a soldier walks at 0.6 of its walk speed between points within 6 m of its group's spot, and stops
  for 2 to 4 s between walks, playing one of the three look clips. Two new enemy states: `Wander` and `Startle`.
- **Seeing you** (any one): the hero is within 12 m; or within 18 m and inside the 120° in front of the soldier; or
  the soldier is hit. No line-of-sight check.
- **The startle:** 0.5 s. The soldier stops, turns to face the hero, plays the picked clip (left or right by the
  hero's side), raises `GameEvents.Startled`, then runs at the hero as any horde body does. It can be hit during the
  startle.
- **The alarm:** each soldier within 10 m of a startled one startles 0.5 s later, and passes it on.
- **Wake:** the first startle, or 30 s after the hero can move, whichever comes first. At wake `GameState.BattleWoke`
  turns true and `Battle.time` starts from 0. Before wake `time` stays at 0, so every timed event in the plan counts
  from wake with no other change.
- **Leftovers:** any soldier still wandering 1.5 to 3 s after wake startles by itself (a spread of times, not all at
  once).
- **No reward difference** between waking early and late. Wanderers pay XP like any horde kill, inside the round 37
  budget.

### March
- The road's first groups already stand ahead. They now stand idle with the look clips, and each group wakes with the
  startle when the hero is within 14 m (or one of them is hit).
- The pursuit behind the hero starts when the first group wakes, never before. `pursuitWake` already exists; tie it
  to the first startle.
- March rules and numbers are otherwise unchanged.

### The Pale Regent
No change. He already opens quietly.

### Tests and bots
`-autotest` bots today expect a fight at once. The bot must walk to the nearest wanderer, or stand and be woken at
0:30; both paths are tested. Add `-wakeat N` (test only) to force the wake.

### Proofs
- **Numbers (log, 10 Hold starts on 3 fields: Cold Harrow, Gallows Heath, Redwater Gate):** wanderers at 0:00 = 6;
  other enemies alive before wake = 0; group distance from the hero 25 to 35 m; hero damage taken before wake = 0.
- **Timings (log):** `[Opening] woke by sight at t`, `by hit at t`, `by timer at 30.0`. Startle length 0.5 s ± 0.05.
  Alarm delay 0.5 s per link. The battle ends at wake + 360 s ± 1 s on a Hold. The first grave opens within 1 s of
  wake.
- **A bot that stands still:** wake at 30.0 s ± 0.2.
- **March:** pursuit wake time equals the first group's startle time ± 0.2 s; no pursuer alive before it.
- **Regression:** the Pale Keep opening unchanged (one shot at 0:05, banner-bearer count as before); the picks earned
  in battle 1 still match `Progression.Picks(0)` = 12 ± 1.
- **Shots (player build, 1920×1080):** the field at 0:05 with both groups wandering; one soldier mid-pause in a look
  clip; the startle frame; the alarm spreading (three frames, 0.5 s apart); the field 5 s after wake; a March group
  idle and then waking.
- **Video:** 40 s from battle start through the wake, on Cold Harrow, by sight; and one by the 0:30 timer.

---

## 4. Lane 2: Plan (copy `plan`)

**Owns:** `BattlePlan.cs`, `Battle.cs`, `BattleRules.cs`, `BattleArena.cs`, `Campaign.cs`, `CampaignRules.cs`,
`Progression.cs` (crowd numbers only, not picks). **Does not touch:** `Carry.cs`, `BattlePlaces.SetEntryXpBudget`,
`Enemy.cs`, `Horde.cs`, `BattleMarch.cs`, `UI/`, `Audio/`.

### 4.1 One table
`BattlePlan.For(battle n, province)` returns everything the director asks: the crowd peak and its curve, which sides
enemies come from, which kinds may spawn and their shares, how many captains and when, shrines, the Warden, elites,
the surge, and which features are on. `DK`-based crowd multipliers in `TargetAlive` (`k = 1.4 + 0.2 × DK`, the ×0.8
and ×0.85 start cuts) are replaced by the table's peak. Enemy health and damage scaling stay as they are.

### 4.2 Battle 1 (owner: first try)

| Time from wake | What happens |
|---|---|
| 0:00 | Groups of 5 to 8 Risen Soldiers rise, from two sides only |
| 1:30 | About 20 alive |
| 1:45 | One shrine |
| 2:00 | The one Bone Captain |
| 3:20 | About 35 alive |
| 4:00 | A surge of Risen Soldiers |
| 5:00 | Peak of 50 |
| 6:00 | The crowd crumbles; the vault opens |

No Grave Behemoths, Grave Runners, Grave Rangers, Warden or elites. Today's first battle has all of them and its
formula peaks near 84.

### 4.3 Battles 2 to 20

| Battle | Peak alive | Sides | New enemies | Captains | Shrines | Other |
|---|---|---|---|---|---|---|
| 1 | 50 | two | Risen Soldier, Bone Captain | 1 at 2:00 | 1 at 1:45 | surge at 4:00 |
| 2 | 70 | all | Grave Runner (from 1:50), the Warden (3:00) | 1 at 1:00 | 1 | the Warden's chest; March battles can appear |
| 3 | 85 | all | Grave Ranger (a pack at 2:30), elites at 5:15 | 1 | 2 (1:45, 4:30) | armies differ from here (4.5) |
| 4 | 100 | all | Grave Behemoth (from 2:30) | 1 | 2 | the Reliquary camp; the first Lord duel |
| 5 | 100 | all | a second captain (3:30) | 2 | 2 | the altar and its pacts |
| 6 | 100 | all | | 2 | 2 | Arena battles; opt-in risks (4.6) |
| 7 to 9 | 110 | all | demon lands: Cinder Thrall, Ember Runner, Cinder Hurler, Cinder Brute, Ember Captain, the demon Warden | 2 | 2 | set items are not step 7 |
| 10 to 14 | 110 | all | Grave Wraith as a second ranged pack (4:30) | 3 | 2 | |
| 15 to 20 | 110 | all | | 4 | 2 | more heavy enemies, not more bodies |

- The crowd curve for every battle is battle 1's shape scaled to the peak: 20% at wake + 0:30, 40% at 1:30, 70% at
  3:20, 100% at 5:00. `crowdCap` stays 110.
- Captain times past the second (**suggestion**): the third at 4:30, the fourth at 5:15 with the elites.
- Today archers are gated on `taken >= 1`. The table moves them to battle 3.
- A feature that is not on yet does not appear on the field at all (no dormant Reliquary, no altar).
- Skeletons are not slowed. Risen Soldier 2.6 m/s, hero 4.8 m/s, as today.

### 4.4 Arena, and the two bodies without a slot
- **Arena opening:** the courtyard is empty for 3 s (today's first break is 2.5 s), then wave 1 rises, and wave 1 is
  small: 8 bodies (**suggestion**).
- **Tomb-bearer and Slag Golem** exist only as the Arena's big brute look (`ArenaBigBruteLook`) and are placed in no
  wave. Give them waves 12 and 16, one body each, in place of two brutes; never in the captain wave (9) or the elite
  wave (18). On a Hold they come with "The Guard" army (4.5), one at 4:30.
- **The Cinder Hurler never shows in the Cinder Seat.** `UseFaction` sets `kArcher` to `CinderHurler` for demon
  provinces, so the cause is elsewhere (the model key, its fallback, or the pack gate). Find the cause, fix it, and
  log how many spawned.
- **Red banners near the captain at Redwater.** Redwater Ford was replaced by Redwater Gate in round 37. Check
  whether the Gate still carries them and report; do not change the scene (owner's call, section 8).
- **Text check:** two enemy names in `Enemy.cs` contain "Host" or read oddly in a banner: "Ash Witch of the Cinder
  Host", "Necromancer of the Pale Court". Banners print `kind.name`. Report every player-visible "Host"; the Opening
  lane owns `Enemy.cs`, so the fix is handed to it with the names from section 8.

### 4.5 A different army per province (from battle 3)
Rolled per province from the map seed, saved with the conquest, sent to the map as `ProvinceView.army` and
`armyLine`. Battles 1 and 2 always fight "The Muster".

| Army | What it is | Numbers (**suggestion**) | Map line |
|---|---|---|---|
| The Muster | the standard mix from 4.3 | as the table | "The usual dead: soldiers, runners, a captain." |
| The Flood | Risen Soldiers only, and many | peak +20% (never past 110); no runners, rangers or Behemoths; two surges | "A flood of Risen Soldiers. Nothing else." |
| The Rangers | a small army that shoots | peak −35%; a Grave Ranger pack at 0:45, 2:30 and 4:15 | "Few bodies. Many Grave Rangers." |
| The Guard | heavy bodies under two captains | peak −25%; Behemoths 30% of spawns from 1:00; captains at 1:00 and 3:00; one Tomb-bearer at 4:30 | "Grave Behemoths under two Bone Captains." |

Share on a map of 20 (**suggestion**): Muster 8, Flood 4, Rangers 4, Guard 4. A Lord province, an Arena and the Pale
Keep are always the Muster. Demon provinces use the same four with their own kinds (Slag Golem for Tomb-bearer).

### 4.6 Opt-in risks (from battle 6)
Chosen on the map before Attack, through `GameRequests.ChooseRisks`. Off by default. Holds and Lord provinces only.

| Risk | Rule | Map line |
|---|---|---|
| No Shrine | no shrine wakes in this battle | "No shrine wakes here." |
| Two Captains | two more captains, at 2:00 and 4:00 | "Two more captains rise." |

What a risk pays is not in the design (section 8). Build it as one number in `BattlePlan`, start value: +50%
Grave-iron from this battle for each risk taken. Risks never pay XP or picks.

Extra captains from skulls, risks and armies are added up in the plan and spawned by one piece of code. The cap is 4
captains alive at once; a fifth waits.

### 4.7 One event per battle (from battle 3)
The design names no events. These four are **suggestions**, each built only from things the game has. One is rolled
per province, saved, and sent to the map as `eventName` and `eventLine`. Battles 1 and 2 have none.

| Event | Rule | Map line |
|---|---|---|
| Second Surge | a second 30 s surge at 2:30, from another side | "The dead surge twice." |
| Runner Packs | ten Grave Runners at 1:30, 3:00 and 4:30 | "Packs of Grave Runners." |
| Captain's Guard | the first captain rises with eight guards in a wedge (the Warden's wedge) | "The captain brings his guard." |
| Restless Shrine | a third shrine wakes at 3:15. A battle still gives two gifts at most; a third won shrine refills your flasks | "A third shrine wakes." |

### 4.8 Heralds
Four seconds before each of these, the plan raises `GameEvents.Herald(kind, where)`: `captain`, `shrine`, `warden`,
`surge`, `elites`, `lord`. The plan also sets `GameState.ActIndex` (1 from wake, 2 at 3:00, 3 at 5:15), as today.
`GameState.EventTimes` and `EventNames` stay filled (tests read them); the HUD stops drawing them on Holds.

### Proofs
- **Numbers (bot runs with `-plan`, 3 seeds each, logged every 10 s):** peak alive for battles 1 to 7 = 50, 70, 85,
  100, 100, 100, 110, each within ± 5 and never over. Battle 1: alive at 1:30 = 20 ± 4, at 3:20 = 35 ± 5. Kinds
  spawned per battle as a table; battle 1 must show only Risen Soldier and one Bone Captain.
- **Timings:** captain at 2:00 ± 2 s in battle 1; shrine at 1:45 ± 2 s; surge at 4:00; every Herald 4.0 s ± 0.2
  before its event.
- **Picks:** levels gained in battles 1 to 5 = 12, 8, 7, 6, 6, each ± 1, with `Carry.cs` and the XP budget unchanged
  (show the diff is empty for those files).
- **Armies:** one run per army on the same field: peak, kinds and captain times against 4.5; the map seed's army list
  for all 20 provinces, the same after save and load.
- **Risks:** Two Captains on: captains spawned = table + 2; No Shrine on: shrines woken = 0; Grave-iron paid with and
  without. With a skull and Two Captains together: the count is the sum, spawned once each.
- **Events:** one run per event with its log lines.
- **Arena:** first body at 3.0 s ± 0.2; wave 1 size; a Tomb-bearer in wave 12 and wave 16 (a Slag Golem in a demon
  Arena).
- **Cinder Seat:** Cinder Hurlers spawned > 0, with the cause written down.
- **Shots (player build):** battle 1 at 1:30, 3:20 and 5:00 from the battle camera; the captain's arrival; each army
  at its peak; a Tomb-bearer on a Hold; the Cinder Seat with a hurler in frame.

---

## 5. Lane 3: Signals (copy `signals`)

**Owns:** `BattleSky.cs`, `UI/Scripts/GMBattleHud.cs`, `GMBannerView.cs`, `GMPlaceMarkers.cs`,
`GMObjectiveMarker.cs`, `Audio/GMAudio.cs`, `Audio/GMAudio.Events.cs`, new clips under `Audio/Clips/`. **Does not
touch:** anything in `Core/Scripts` except `BattleSky.cs`. Until the Plan lane is merged, test with a debug argument
that raises the Heralds on today's times.

Holds and Lord provinces only. March keeps its pursuit as the clock, Arena keeps its wave count, the Pale Keep keeps
its bell.

### No visible timer
- The Hold's time bar, its event pips, the "The Warden in 1:12" label and the clock digits are not drawn on a Hold.
  The objective plate keeps "HOLD THE FIELD" and the kill count.
- The shrine's "left" countdown goes. The shrine's own marker shows only its kills ("14 / 25"). In its last 10 s the
  marker flickers and dims (driven by `GameState.ShrineTimeLeft`, which is already published), so the player sees it
  fading. No digits. If the lit ground itself should dim too, that effect lives in `Battle.cs` and is asked of the
  Plan lane; Signals does not edit it.
- The Reaping's countdown is asked about in section 8; leave it as it is.

### The sky, in three steps
One step per act, read from `GameState.ActIndex`. Changed in memory only (as `RenderTuning` does); the scene and the
pipeline assets are never written; everything is restored when the battle ends.

| Act | From | Sun | Ambient | Fog | Tint |
|---|---|---|---|---|---|
| 1 | wake | 100% | 100% | as the scene | as the scene |
| 2 | 3:00 | 80% | 85% | 15% denser | a little colder |
| 3 | 5:15 | 62% | 70% | 30% denser | cold blue-violet |

Each step fades over 6 s. Never grey: raise colour saturation a little as the light drops, so the field gets darker
and richer, not washed out. The hero's body light, enemy eye glow, red on captains and elites, the magenta enrage and
the pale gold of lit ground keep their brightness.

### The war horn
- From the owned pack (`E:\Assets\Gamemaster_Audio_Pro_Sound_Collection_v1.3_16bit_48k\...\Comedy_Cartoon\`):
  `battle_viking_horn_call_far_01` to `05` for the captain, the shrine, the surge and the elites;
  `battle_viking_horn_call_close_01` to `04` for the Warden and the Lord. Found by file name only: nobody has
  listened to them yet. Listen first; if they sound comic, report it and stop (do not buy or generate a horn).
  Import through `GMAudioImporter` and add them to the clip manifest.
- Played on each `GameEvents.Herald`, 4 s before the event. Never the bell: the bell stays the Regent's.
- It sits above the music and under skills, in round 38's mix.

### The startle sound
On `GameEvents.Startled`: a short bone rattle from clips already in the project
(`Audio/Clips/Combat/bone_break_neck_snap_crack_01` to `04`, layered quietly with
`wood_block_sticks_hit_clap_rattle_05`), placed at the soldier. At most three in any 0.5 s.

### The text line
One short line, on the banner strip, for 3 s, with each Herald. The direction is from the hero to the place: north is
up the screen.

| Herald | Line |
|---|---|
| shrine | "A shrine stirs to the north." |
| captain | "A Bone Captain rises to the east." (the kind's own name) |
| warden | "The Warden comes from the south." |
| surge | "The dead surge from the west." In demon provinces: "Demons surge from the west." |
| elites | "Elites rise." |
| lord | "The Lord comes." |

The loud capital banners ("THE CAPTAIN RISES", "ACT II") are not shown on Holds any more; the line replaces them.
Plain words, no "Host".

### Proofs
- **Numbers:** mean screen brightness at 1:00, 3:30 and 5:30 from a fixed camera on Cold Harrow, Gallows Heath and
  Redwater Gate: 100%, 80% ± 5, 62% ± 5 of act 1; mean saturation not lower in act 3 than in act 1. Light values
  after the battle equal the values before it.
- **Timings:** the horn starts 4.0 s ± 0.2 before each event; the line shows 3 s; the sky fade takes 6 s; `-soundlog`
  summary with horn and startle events requested and played.
- **Shots (player build):** the same view in acts 1, 2 and 3 on three fields; the HUD on a Hold with no bar, pips or
  digits; the HUD on a March and an Arena unchanged; a shrine in its last 10 s; each text line once; a red captain,
  a magenta enrage and pale gold lit ground in act 3, to show they still read.
- **Video with sound:** one Hold from 1:30 to 3:30 (the shrine, the captain, the act 2 sky) and 5:00 to 6:00.

---

## 6. Lane 4: Map (after the owner picks a map UI option)

**Owns:** `UI/Scripts/GMMapScreen.cs`, `GMProvinceTag.cs`, `GMRuleMarkers.cs`. This is the same lane that builds the
round 38 map UI pick. If that build is still running, this work joins its queue; it does not start a second copy.

- The province card's reserved rows (`r38_map_ui.md` section 2.3) are filled: "Army: The Guard" and "Event: Second
  Surge", each with its line on hover.
- A "Risks" row of toggles above Attack, from battle 6: "No Shrine", "Two Captains", each with its rule and what it
  pays on hover. Labelled, off by default.
- The province tag shows a small mark when the army is not the Muster. Hover gives the army's line.
- Battles 1 and 2: no army, event or risk rows at all.

**Proofs (player build shots):** a card with the Muster and no event; a card with an army and an event, each hovered;
the Risks row off, on, and hovered; a battle 1 card with none of the rows; the choice kept after save and load.

---

## 7. Order and merge

1. Core A lands the seam commit (section 2) and resets the lane copies to it.
2. Opening, Plan and Signals run side by side. Each has its own files.
3. Merge order: Opening, then Plan, then Signals. After each merge Core A re-runs that lane's log proofs in the main
   project.
4. Map last, after the owner's map UI pick.
5. One player build of the whole step to `Builds\Player_step7`. The lead checks player shots. Only after the lead's
   go: mirror `Build\` to `Build_previous\`, then build to `Build\`.

**The whole-step proof (Core A, player build):** a bot plays battles 1 to 5 of one conquest and loses battle 3 once
on purpose. Report per battle: wake time and cause, peak alive, kinds seen, captain and shrine times, levels gained,
and the skull on the map after the loss. The question from the design's "cheapest test" is the owner's to answer in
play: is battle 5 more fun than battle 1?

Standing rules: copy the list in `docs/briefs/r38_round.md` into every Codex brief. Owned assets only.

---

## 8. Open questions for the owner

**Step 7**
1. Risks: what should taking one pay? My pick: +50% Grave-iron from that battle for each risk.
2. Events: are these four right to start with (Second Surge, Runner Packs, Captain's Guard, Restless Shrine)?
3. Armies: are the names and the three special armies right (The Flood, The Rangers, The Guard)?
4. A Lord or an Arena reached before battle 4 or 6: move them deeper on the map (my pick), or let them be fought early?
5. The Reaping's countdown at 5:00: keep it, or does it go with the Hold timer?
6. Demons' elite is named "Ash Witch of the Cinder Host". New name without "Host"? My pick: "Ash Witch".
7. Redwater Gate: if red banners still stand near its captain, keep them or remove them?

**The Hold talk (plan item 7)**
8. With no timer, is six minutes still the right length for a Hold, or should a Hold end when its last event is beaten?
9. Should the lit grounds from round 31 ("The Rounds") come back as the Hold's own job, or stay off?

**From step 5, still waiting for your answer**
10. Round 35 picks: does the music suit; the sword sound; the new enemy looks and names; Gallows Heath in ochre and olive.
