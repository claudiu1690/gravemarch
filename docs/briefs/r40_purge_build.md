# The Purge: the build brief (Fable, 2026-11-28)

_Design brief for Codex lanes. Nothing is built. Sources: `r40_clear_idea.md`, the owner's answers to it (below),
`docs/research/r40_research.md` sections 4 and 5, the round 40 battle 1 brief (`docs/codex_r40_battle1_resume1.md`),
and the code, read and not changed. Every number is a start value to tune. **Suggestion** marks a number with no source._

**The goal:** every Hold becomes a Purge. You walk a big field and pull the dead in small packs. When three
quarters of them are dead the captain comes and summons more. Kill him and empty the field. Six to eight minutes.

**The owner decided (2026-11-28):**
- The Purge replaces every Hold.
- Won when the captain is dead and the field is empty.
- No early wake by striking the captain. No "graves open at half".
- "The captain will come when you kill 3/4 of what's already there. It will come and summon other skeletons."
- Cold Harrow and Gallows Heath grow to 100 m now.
- "Make sure this battle is still 6-8 minutes long. I don't want it to end in 2 minutes."

**My defaults, the owner may change:** the name "Purge"; the top HUD shows a "dead left" count; the Reaping counts
kills from the captain's arrival to the end.

**Words.** "Battle n" is your n-th battle of this conquest. **The roll** is every body that belongs to the field
before the captain comes. **Standing** means on the field now, waiting. **The second line** is the part of the roll
not yet standing. **A call** is one summon by the captain. In code and saves the kind stays `"Hold"`; only the
shown word changes, in one place, so the name can change in one line.

---

## 1. Pacing: the timeline math

### The pull model (research section 5; the same rules round 40 is building for battle 1)
- Packs stand at homes or walk a 6 to 10 m patrol at 0.6 speed. About half patrol.
- A pack wakes when the hero is within 8 m all round, or 10 m inside its 60° front cone, with line of sight. Or when one of it is hit. Both ranges are inside the camera view, so nothing wakes from off screen.
- Only its own pack joins. No alarm across packs.
- Leash: 20 m from home, or 6 s without seeing the hero. It walks home and regains half its missing health. Captains, the Warden and Lords never leash.
- One-hit kills stay. No health or damage change.
- Nothing rises at the hero and nothing is sent, until the captain comes.

### The roll, and how the second line counts
- The roll is fixed per battle. **75% of the roll dead brings the captain.** The roll is "what's already there".
- On a 100 m field in battle 1 the whole roll stands from the start. No second line.
- Where the roll is larger than the field can carry, the rest is the second line. A second-line pack is placed at a free home at least 22 m from the hero and off screen, and waits like any other. **It counts toward the roll.** It is never sent at the hero.
- The second line is placed while fewer than the standing number are alive and a legal home exists. Checked every 2 s. It ends when the roll is used up. It never refills past the roll, so nothing can be farmed.
- The captain's summoned skeletons are not in the roll. They must still die for the field to be empty.

### Numbers per battle (100 m field: about 7,000 m² of walkable ground)

| Battle | Roll | Pack size | Homes apart | Standing at once | Captain's calls | Kills to win |
|---|---|---|---|---|---|---|
| 1 | 80 | 20 singles, 18 pairs, 8 trios (46 packs) | 13 m | all 80 | 5 × 8 = 40 | 123 |
| 2 | 100 | 2 to 3 | 13 m | 90 | 5 × 10 = 50 | about 155 |
| 3 | 120 | 2 to 4 | 15 m | 100 | 5 × 10 = 50 | about 180 |
| 4 and later | 144 | 3 to 6 (36 packs) | 17 m | 104 | 5 × 12 = 60 | about 215 |

- In battle 1, singles and pairs fill the first 30 m from the start. Trios stand farther out. Packs grow with distance, not with time.
- Two packs are in view at the start, 8 to 11 m ahead (round 40's wanderers). No other home within 12 m of the start.
- At most 110 alive at any time (`crowdCap`). The last measured run held 60 fps at 117 alive (`core_c_state_r21.md`).
- From battle 7 the count does not grow. The packs get heavier kinds, as step 7's table.

### Battle 1, minute by minute (a normal player)

| Step | Math | Time |
|---|---|---|
| One pack | walk (13 − 8) ÷ 4.8 m/s = 1 s; they close 8 m in 1 s; 1 or 2 swings = 1 to 2 s; turning, looking, picking the next = 3 to 4 s | about 8 s |
| The quiet | 75% of 80 = 60 dead = about 35 packs × 8 s | 0:00 to about 4:40 |
| The captain comes | horn and line 4 s before; he walks in from the gate with 2 guards and calls 8 round himself | about 4:45 |
| The captain fight | 5 calls of 8 (below); 1,400 health; 40 summoned to kill | 75 to 100 s, to about 6:10 |
| Cleanup | 20 left in about 11 packs × 8 s, less the last 8, who come to you | 45 to 60 s |
| **Total** | | **about 7:00** |

- A fast, clean player: 5.5 s a pack, so about 3:15 + 1:15 + 0:40 = **5:10**. A slow one: about **8:30**.
- **The floor.** Even a build that kills on touch must walk it: 35 packs × 13 m = 455 m, or 95 s, then the captain and his 40, then 11 more packs. About **3:30** in battle 1. Never 2 minutes.
- **Level-ups.** The XP budget stays as it is (`SetEntryXpBudget`, 12 picks set for battle 1). Only its progress source changes: kills so far ÷ kills to win, in place of the clock. About half the XP lands before the captain, so 5 or 6 picks in the quiet. Target 9 to 12 in battle 1. Near-miss is fine. No top-up rule.

### Battle 4 and later

| Step | Math | Time |
|---|---|---|
| One pack | walk (17 − 8) ÷ 4.8 = 2 s; fight 4 bodies with area skills 4 to 5 s; picking the next 3 s | about 10 s |
| The quiet | 75% of 144 = 108 dead = 27 packs × 10 s. The second line (40 bodies) is placed behind you as you go | 0:00 to about 4:30 |
| The captain fight | 5 calls of 12; with the Warden or elites still standing if you left them | about 1:45 |
| Cleanup | 36 left in 9 packs, less the last 8 | about 1:10 |
| **Total** | | **about 7:30** |

### If the proofs miss 6 to 8 minutes
Turn these knobs in this order, one at a time: the roll (±10); the captain's call size; the captain's health. Do
not shrink the spacing under 12 m (packs would chain) and do not add a timer.

### The captain
- **Arrival:** when the roll is 75% dead. `GameEvents.Herald("captain", gate)` 4 s before. He walks in from the field's gate (`holdGateA` or `gate`) with a 2-body guard and goes to the hero. Line: "A Bone Captain comes from the east."
- **Calls:** five. The first when he reaches 15 m from the hero. The next at 80%, 60%, 40% and 20% of his health. Each call is his rally shout (the clip he has) and `Battle.Raise` round himself, radius 4 m. The summoned wake at once and fight. They are one-hit soldiers of the province's horde kind.
- **Health** in a Purge: 1,400 in battle 1 (**suggestion**; today 520). Later battles: today's value × 2.7, then tune so he lives 60 to 120 s.
- A strong build breaks him faster and so meets the calls faster. That is the reward, and the 40 still have to die.
- **The last ones:** after he dies, every pack left gets an edge marker. When 8 or fewer bodies are left they come to the hero, pack by pack, 2 s apart (step 7's leftover rule; round 40 keeps the entry point `WakeField`).
- **The end:** captain dead and nothing alive. The crowd-crumble is not needed. The vault opens as today.

---

## 2. The plan moves from clock times to kill counts

In a Purge no rule reads `Battle.time`. It still runs for logs. `BattlePlan.Beat` gains `share` (the part of the
roll that must be dead) and `placed` (stands on the field from the start).

| Step 7 beat (clock) | In a Purge |
|---|---|
| Crowd curve, `TargetAlive`, arrivals, sides | Off. The roll, pack sizes, spacing and standing number from section 1 |
| Captain at 1:00 or 2:00 | The captain: `share` 0.75, comes and calls |
| Second, third, fourth captain (battles 5, 10, 15) | Placed: each stands at a place slot with a 4-body guard, waits, never leashes. In the roll |
| Warden at 3:00 (battle 2 on) | Placed at the field's middle (`placeMiddle`) with his wedge guard. Waits. His chest as today |
| Elites at 5:15 (battle 3 on) | Placed: two packs of 2 to 4 in the third of the field farthest from the start |
| Grave Rangers at 2:30, Wraiths at 4:30 | In the packs: a ranger in every third pack from battle 3; a wraith in every fifth from battle 10. A ranger shoots only once its pack is awake |
| Runners, Behemoths by time | By share of pack members, same shares as `HordeKind` today |
| Shrine at 1:45 and 4:30: 25 kills in the circle before it fades | A guarded shrine at a place slot: 8 guards stand on it. Kill them and the gift is yours. No fading. (The Reliquary's rule, reused.) Battle 1: one. Battle 3 on: two |
| Surge at 4:00 | Gone. The captain's calls are the surge |
| Acts and sky: 3:00 and 5:15 | Act 2 at 40% of the roll dead. Act 3 when the captain arrives |
| The Reaping from 5:00 | From the captain's arrival to the end. The guard choice is offered at his arrival (default, owner may change) |
| Ending at 6:00 | Captain dead and field empty |

**Map things, same names:**
- **Armies.** The Flood: roll +20%, soldiers only, packs of 5 to 8. The Rangers: roll −35%, two rangers in every pack. The Guard: roll −25%, Behemoths 30% of pack members, two captains arrive at 75%, one Tomb-bearer placed.
- **Events.** Second Surge: the captain's first and third calls are double; map line "The captain calls twice as many." Runner Packs: three placed packs of 10 Grave Runners. Captain's Guard: unchanged, he arrives with 8 in a wedge. Restless Shrine: a third guarded shrine.
- **Risks.** No Shrine: none on the field. Two Captains: two more placed captains.
- **Skulls.** One: one more placed captain. Two: also one more elite pack.
- **Lord province.** A Purge with the roll at 80%. The captain comes at 75% as always. When he is dead and the field is empty, the Lord walks in through the gate and the duel runs as today (`DuelDirector`, unchanged).
- March, Arena and the Pale Keep: no change.

---

## 3. Fields

| Field | Provinces | Walkable today | In a Purge |
|---|---|---|---|
| Cold Harrow | cold_harrow, mirewake | 66 m across (radius 33) | grows to 100 m (radius 50) |
| Gallows Heath | hollowfane, brandholt, scorchmoor | 66 m | grows to 100 m |
| Vesper Abbey (road scene) | graven_hollow, vesper_abbey, ironmaw | 60 m circle cut to 36 m between the rails | same size, scaled rules |
| Cinderwick (road scene) | emberford | the same | same size, scaled rules |

**Growing the two fields.**
- `BattleMarkers.radius` 33 → 50, `halfExtents` 35 → 52. The walk grid already handles it (up to 400 m).
- The ring from 33 to 50 m becomes fighting ground: the field's own ground, graves and bone piles (homes for the second line), low walls, dead trees. Today's rim props inside that ring are thinned, not deleted blind: list them first.
- A few large props stay inside the field as cover. Line of sight is a pull rule, so cover lets the player choose a pull.
- Nothing taller than 8 m within 15 m of the walk edge unless ground and dressing stand behind it (research section 4).
- The start corners, gates, edge spawns and the 8 place slots move out and re-spread. Slots at least 25 m apart.
- **Edges (research section 4):** round 40's `R40Edges` must read the walk edge from `BattleMarkers` and be run again after the growth. Then the 30 m dressed band sits from 50 to 80 m, the ground skirt reaches 150 m, and the fog and background colour match. The 8-point edge check is repeated at the new edge.
- Owned art only (POLYGON Dark Fantasy, Dark Fortress, Nature Biomes, Dungeon Realms). No signs. Never grey.

**Narrow fields.** The same roll, a smaller standing number, a longer second line.

| Battle | Roll | Standing at once | Homes apart |
|---|---|---|---|
| 1 to 3 | 80, 100, 120 | 24, 30, 34 | 11 m |
| 4 and later | 144 | 36 | 13 m |

- This is what round 40 builds for battle 1 on today's small field, with a budget added.
- Second-line homes need 22 m and off screen, so on a 36 m wide field they appear at the far end. The gap proof decides if that works. If gaps run long, lower the roll for narrow fields by 20% before changing any rule.
- The captain comes down the road from the site end.
- Lengthening the road fields is World work for a later round. Not now.

---

## 4. What changes in round 40's battle 1 work

Nothing is thrown away. The battle 1 lane's code becomes the Purge's base, with its numbers read from the plan.

| Round 40 battle 1 (in progress) | In the Purge |
|---|---|
| Placed packs, patrols, 8/10 m aggro with line of sight, own-pack alert, leash | Kept as built. No longer only `Number == 1`: every Purge, sizes from the plan |
| 12 packs, 20 bodies on the 33 m field | Stays until Cold Harrow grows, then 46 packs, 80 bodies. Narrow fields keep the small numbers |
| Refill every 10 s under 14 idle, 28 at most, endless | Becomes the second line: checked every 2 s, ends when the roll is used up. On the 100 m field battle 1 has none |
| Packs grow at 2:00 and 4:00 | Packs grow with distance from the start |
| The captain waits at a marked spot from 2:00 with 2 guards | He comes at 75% and calls. The marked-spot code is reused for extra captains, the Warden and elites |
| `WakeField(cause)`, kept unused | Used once: the last 8 come to you |
| The battle ends on today's clock | Ends on captain dead and field empty |
| The shrine on the clock | A guarded shrine |
| `[B1] gap` log and the walking bot | Kept. Renamed `[Purge]`, and the bot plays every Purge |

The round 40 lanes finish and merge first. The Purge starts from their merge.

---

## 5. The seam commit (Core A), then four lanes

**Seam, no behaviour change:**
- `Battle.cs`: `bool purge` (a Hold kind; not March, Arena, Regent or `-oldthreat`). In `Update`, a Purge calls `PurgeTick(dt)`. The stub in the new `BattlePurge.cs` calls today's director.
- `BattlePlan.cs`: empty fields `Roll`, `Standing`, `PackMin`, `PackMax`, `PackSpacing`, `Calls`, `CallSize`; `Beat.share`, `Beat.placed`.
- `Core/Contracts/GameContract.cs` (Core A is the only writer):

| Member | Written by | Read by |
|---|---|---|
| `GameState.FieldLeft` (int: alive plus second line not yet placed) | Core | HUD |
| `GameState.FieldRoll` (int) | Core | HUD, tests |
| `GameState.CaptainCame` (bool) | Core | Plan (Reaping), HUD |
| `GameEvents.CaptainCall` (`Action<Vector3, int>`) | Core | Signals (sound, a ground flash) |
| `GameState.LastPacks` (list of positions) | Core | Signals (edge markers) |
| `GameState.KindWord` (string, "Purge") | Plan | HUD, Map |

**One owner per system:**

| System | Owner |
|---|---|
| What the field holds: roll, pack sizes, kinds, placed named enemies, calls | `BattlePlan` (Plan lane) |
| Placing, patrol, aggro, leash, second line, the 75% count, the captain's arrival and calls, the last ones, the win | `BattlePurge.cs`, `BattleOpening.cs` (Core lane) |
| XP and picks | `BattlePlaces.SetEntryXpBudget`, `Progression` (Plan lane). Only the progress source changes |
| Carry and rollback | `Carry.cs`. Untouched |
| Field size and markers | the scenes and `BattleMarkers` values (Fields lane) |
| HUD, banners, markers, sky, sounds | Signals lane |

### Lane 1: Core (copy `quick`, carries on from BATTLE1)
**Owns:** `Battle.cs`, `BattlePurge.cs` (new), `BattleOpening.cs`, `Horde.cs`, `Enemy.cs`, `AutoPilotR40Purge.cs` (new), `Core/Editor/GMR40Purge.cs` (new). **Does not touch:** `BattlePlan.cs`, scenes, `UI/`, `Audio/`.
- Sections 1 and 4. Placement: random points on the walk grid at least the plan's spacing apart, seeded and logged; 6 m clear of place props.
- Standing bodies more than 30 m from the hero and off screen skip animation and tick every fourth frame.
- **Proofs** (player build, 5 bot runs each of battle 1 and battle 4 on Cold Harrow, battle 1 on Vesper Abbey; `[Purge]` log lines):
  - total time 5:30 to 7:30 for the bot (it is faster than a person), and one stopwatch run by the lead at 6 to 8 minutes;
  - 75% lands at 3:15 to 5:00; the captain lives 60 to 120 s; cleanup under 75 s;
  - gap between fights in the quiet: mean 5 s or less, no more than a third over 8 s, none over 12 s;
  - largest pack woken together: 3 in battle 1, 6 in battle 4; most chasing at once in battle 1's quiet: 4;
  - nothing placed within 22 m of the hero or on screen after the start; nothing woken from off screen;
  - level-ups in battle 1: 9 to 12; kills to win match the table within 5;
  - fps with 104 standing on the 100 m field: 60 average, 1% low 50 or more, at 1920×1080;
  - shots at 0:05, 2:00, the captain's arrival, a call, the last 8 coming; a 15 s frame sequence of one pull.

### Lane 2: Plan (copy `rules`)
**Owns:** `BattlePlan.cs`, `Campaign.cs`, `CampaignRules.cs`, `BattleRules.cs`, `Reaping.cs`, `BattlePlaces.cs`, `FieldPlaces.cs`, `FieldPlacesLib.cs`, `Progression.cs`.
- Section 2: the tables, armies, events, risks, skulls, the Lord roll, the guarded shrine, the Reaping's start, the XP progress source, the Second Surge map line, `KindWord`.
- **Proofs** (bot runs with `-plan`, 3 seeds): for battles 1 to 7 print roll, standing, packs, placed named enemies, calls; each army, event, risk and skull count shows the change in the table above; a Lord province ends in the duel after an empty field; no beat in a Purge has a clock time; March and Arena plans print unchanged from round 39.

### Lane 3: Fields (copy `carry`, carries on from EDGES)
**Owns:** `Battle_ColdHarrow.unity`, `Battle_GallowsHeath.unity`, `World/Editor/R40Grow.cs` (new, re-runnable, own root `R40_Grow`), `World/Editor/R40Edges.cs`. Never the old builders.
- Section 3. Cold Harrow first.
- **Proofs** (player build, 1920×1080): a top-down layout shot with the walk edge, slots, gates and start corners drawn; walkable area logged (7,000 m² ± 10%); 8 edge points at the 22 m camera with no flat colour and no prop top against the background; 6 shots from inside the new ring; frame time before and after on each field; a before and after pair from the same start corner.

### Lane 4: Signals (copy `domains`, after round 40's HUD and MAP lanes merge)
**Owns:** `GMBattleHud.cs`, `GMBannerView.cs`, `GMPlaceMarkers.cs`, `GMObjectiveMarker.cs`, `BattleSky.cs`, `GMAudio*.cs`, `GMMapWords.cs`.
- The objective plate: "PURGE THE FIELD" and the count "Dead left: 46", on the existing textured plate. The count goes up when the captain calls. No timer (default, owner may change).
- The shown kind word on the map card and tags, from `KindWord`.
- Lines: "A Bone Captain comes from the east." "The captain calls the dead." "The last of them come." "The field is yours."
- The horn only for the captain and the Lord in a Purge. A bone-rattle and a short pale flash on the ground at each call.
- The shrine marker shows its guards left ("3 / 8"). Edge markers for the last packs.
- The sky needs no change if it follows `ActIndex`.
- **Proofs:** side-by-side HUD shots at 1920×1080 and 1280×720 with the current HUD, text inside its plate; the count before and after a call; each line on screen; the map card with the new word.

### Order and merge
1. Round 40's four lanes merge. Core A lands the seam and resets the copies.
2. Plan, Core, Fields and Signals run side by side. Core tests on today's small Cold Harrow until Fields merges.
3. Merge order: Plan, Core, Fields, Signals. Core's proofs are run again on the grown fields.
4. One player build to `Builds\Player_r40_purge`. The lead checks the shots and plays battle 1 with a stopwatch. `Build\` only after the lead's go, with `Build_previous\` mirrored first.
5. At most 3 game windows at once. Standing rules: copy the list in `docs/briefs/r38_round.md` into every Codex brief.

---

## 6. Open questions for the owner (my default in brackets)

1. After the captain dies, do the last few come to you, or do you hunt every one? (The last 8 come, pack by pack. The rest have markers.)
2. The shrine in a Purge: a place with 8 guards on it, in place of "25 kills in the circle before it fades"? (Yes.)
3. The Warden and the elites: standing on the field for you to choose, or arriving with the captain? (Standing.)
4. The captain's five calls follow his health, so a strong build meets them faster. Or one call every 15 s? (His health.)
5. Does the HUD count go up when he summons? (Yes. It shows what is left to kill.)
6. Do summoned skeletons pay XP? (Yes, inside the same budget.)
7. A Lord province: the captain first, then the Lord's duel on the empty field? Or the Lord in place of the captain? (Captain first.)
8. A build that kills on touch can finish battle 1 in about 3:30. Fine, or do you want a harder floor? (Fine. It is the reward for the build.)
9. The road fields (Vesper Abbey, Cinderwick) stay their size this round with scaled rules? (Yes. Lengthen them later.)
10. Still on my defaults: the name Purge, the "dead left" count, the Reaping from the captain's arrival.
