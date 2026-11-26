# Round 17 brief: map pacing, battle length and threat scaling

Design brief only (Fable, 2026-11-19). Nothing here is built. Opus agents implement after the owner decides.
Answers the owner's playtest notes 6, 7, 8, 9 and 10 of 2026-11-19.

Web research was done on 2026-11-19. The official Halls of Torment wiki and the Vampire Survivors wiki refused
automated reading, so their facts below come from the Steam store page, Wikipedia and named guides. Every number
carries its source; my own reasoning is marked **Inference**.

---

## 1. What the other games do

| Game | Run length | Map | What happens during the run | Source |
|---|---|---|---|---|
| **Halls of Torment** | "30 minute runs"; 6 stages | Layouts vary by stage, from open spaces to a long bridge with enemies on both sides | Mini-bosses join the horde at set times. A boss drops a scroll (a new ability) and a chest (pick 1 of 3 gear pieces). A well in the stage stores an item for later. Breakable objects hold consumables. The run ends with the stage's Lord | [Steam store page](https://store.steampowered.com/app/2218750/Halls_of_Torment/), [Wikipedia](https://en.wikipedia.org/wiki/Halls_of_Torment) |
| Halls of Torment, first stage (Haunted Caverns), one guide's timeline, converted from the countdown clock to time played | 30:00 | A scroll pickup marked at the bottom of the map, a "Hand of Greed" pickup at the top | 2:20 elite (drops a scroll) · 6:00 boss · 8:20 surround wave · 10:15 elite · 12:00 hound horde · 14:00 boss · 15:00 mages join · 18:00 hound horde · 18:40 elite · 22:00 boss · 30:00 Lord | [Haunted Caverns guide](https://funario.pages.dev/posts/how-to-beat-haunted-caverns-in-halls-of-torment) (secondary; Prima Games also gives "24-minute mark" for the first boss, which matches 24:00 left on the clock) |
| Halls of Torment, side objective on each stage | inside the run | You must leave the start area and follow a trail | Haunted Caverns: find two shrines along a blood trail and kill a set number of enemies inside each shrine's circle. Reward: a token that removes 50% of the Lord's health when he appears. Other stages: follow statues, a raven or lights to a hidden boss whose drop weakens the Lord | [Steam community guide](https://steamcommunity.com/app/2218750/discussions/5/7179373038239950353) (current to the 2024-03-13 update) |
| **Vampire Survivors** | Soft limit of 15, 20 or 30 minutes by stage | Endless, auto-generated repeating layout | Constant waves; chests drop from powerful monsters and hold 1, 3 or 5 items; a chest is needed to evolve a weapon; at the limit the field is cleared and the Reaper comes | [Wikipedia](https://en.wikipedia.org/wiki/Vampire_Survivors) |
| **Death Must Die** | 20 minutes at most | Not described | Something new at 1:00, 2:00, 3:00, 4:00, then bosses at 7:00, 14:00 and 20:00 with hordes at 12:00, 17:00 and 19:00. Shrines on the map give small permanent boosts, short strong buffs, or a choice with a cost | [Beginner's guide](https://kosgames.com/death-must-die-beginners-guide-and-tips-48993/) (secondary, one source) |
| **Brotato** | 20 waves; wave 1 is 20 s, +5 s per wave up to 60 s; wave 20 is 90 s | One small arena | An elite or horde wave on wave 11 or 12 (Danger 2-3); three such waves on Danger 4-5 | [Brotato wiki: Waves](https://brotato.wiki.spellsandguns.com/Waves), [Elite Wave](https://brotato.wiki.spellsandguns.com/Elite_Wave) |
| **Deep Rock Galactic: Survivor** | A dive is 5 short stages | One cave per stage | Stages 1-4: survive, collect the supply drop, kill the elite, reach the drop pod inside a 30-second timer. Stage 5 is the boss | Guides found by search ([TechRaptor](https://techraptor.net/gaming/guides/deep-rock-galactic-survivor-guide), [The Nerd Stash](https://thenerdstash.com/deep-rock-galactic-survivor-starter-guide)); secondary, not checked against the game |
| **Jotunnslayer: Hordes of Hel** | A timed raid; 20 minutes on Insane; one review describes ten minutes | Open map with marked points | Complete 3 objectives on Easy (4 on Normal), which opens the portal to the boss, before the timer runs out. Elites drop chests; health fountains and gold imps are marked on the map | [Beginner's guide](https://progameguides.com/jotunnslayer-hordes-of-hel/jotunnslayer-hordes-of-hel-beginners-guide/), [spawn guide](https://progameguide.pages.dev/posts/all-spawn-times-in-jotunnslayer-hordes-of-hel-chests-items-monsters-healing), [Pocket Tactics review](https://www.pockettactics.com/jotunnslayer-hordes-of-hel/review) (via search summaries) |

**What this means for note 9 (inference):**

- Halls of Torment's 30 minutes are the *whole build*. A Gravemarch battle resets to level 1 and is one of many
  provinces, so it is closer to a Deep Rock Galactic: Survivor stage than to a Halls of Torment run. Eight minutes
  with one arena is long for that role.
- Halls of Torment never leaves the player alone for long. In the timeline above, the longest gap between two
  events in the first 22 minutes is under 4 minutes, and most gaps are about 2 minutes. Death Must Die opens with
  something new every minute.
- Each event pays out: a scroll, a chest with a pick of 3, or a weaker Lord. Events are rewards, not only threats.
- Each stage gives one reason to walk somewhere (shrines, a marked pickup), so the map is used.
- Not found: the size of a Halls of Torment stage in metres, and how its enemy health scales over time. No number
  is given for either.

---

## 2. Why minute 4 onward is boring in Gravemarch now

Read from `Battle.cs`, `GM.cs`, `BuildData.cs`, the World README and the round 12-15 autotests in the hub.

1. **Nothing new happens after 2:45.** At depth 1 the captain comes at 2:00 and the elite at 2:45
   (`Director`). The next event is the ending at 8:00. That is 5 minutes 15 seconds with no event. Deeper
   provinces make it worse: both come 15 s earlier per depth step. The owner started watching the timer at 4:00.
2. **The crowd curve is one smooth ramp, then flat.** `TargetAlive` at depth 1 goes 14, 34 at 1:12, 73 at 4:24,
   105 at 7:12. At depth 2 it reaches the cap of 110 at about 6:26 and at depth 4 at about 4:46, then nothing
   changes until 8:00.
3. **One enemy type.** The Pale Court horde is all skeletons (`kHeavy` is null). The Cinder Host adds a Brute
   as 12% of spawns. No horde enemy shoots.
4. **The hero's power outruns the threat inside a battle.**
   - Enemy health grows 26% over a battle (`HpMul`: 1.35 at 0:00, 1.70 at 8:00, depth 1). Enemy damage does
     not grow at all (`DmgMul` is constant).
   - The hero's single-target damage was measured at about 20 + 26 x level per second (comment on `LordHp`),
     so about 46 at level 1 and about 330 at level 12: roughly 7 times.
   - Result: after the first few levels the hero is ahead and stays ahead. This is note 7.
5. **The field is small and has nothing on it.** The arena is 70 x 70 m, treated as a disc of radius 33 m
   (World README, `BattleMarkers`). Enemies appear 17 to 21 m from the hero (`RingPoint`), so the field is
   about two screens wide. Old march scenes are fought as a 30 m circle. There is no pickup, shrine or
   objective, so there is no reason to move except to dodge.
6. **The reward at the end is empty** (note 10): the vault chest plays an effect and vanishes.

**Inference:** length is the smaller problem. 8 minutes with one event at the start reads as long; 8 minutes
with an event every minute would not. But because the build resets every province, the battle only needs to
be long enough to reach the "rank 4 kills everything near me" moment (note 8) and enjoy it for a while.

`docs/design/GAME_LOOP.md` still lists stage length as open (3:30 was too short; 12-15 minutes was proposed).
This brief replaces that proposal.

---

## 3. Options

All three use the same event kit. Banners already exist (`GameEvents.Banner`).

**The event kit**

| Event | What the player sees | Numbers | Reward |
|---|---|---|---|
| Captain | As now | As now | Flask refill (as now) |
| Shrine | A lit circle appears on the far side of the field with a marker at the screen edge | 6 m circle, 20-24 m from the hero; kill 25 enemies inside it within 45 s (30 at depth 3+) | One free card pick (the normal 1 of 3) |
| Warden (mid-battle elite) | The province's elite with a guard ring | Elite at 2.5x the normal elite health, 12 horde guards; crowd target x0.6 while he lives (the rule the champion already uses) | He drops a chest: one free card pick and a full flask |
| Surge | "THE DEAD CHARGE": a dense wave from one edge | 30 s at 2x spawn rate, crowd target x1.3 (still capped at 110) | Extra XP from the kills only |
| Archer pack | Ranged enemies take a position and shoot | See section 5 | None |

### Option A: 6-minute battles in three acts (same arena)

- **Duration:** 360 s (`battle.duration = 360f`). The crowd and health curves are fractions of the duration,
  so they compress on their own. The captain and elite times are absolute and must be reset.
- **Arena:** unchanged, 70 x 70 m.
- **Schedule (depth 1; no event shifts with depth, so the timeline is the same every battle):**

| Time | Event |
|---|---|
| 0:00 | Act 1. 14 enemies, slow start as now |
| 1:00 | Captain |
| 1:45 | Shrine 1 |
| 2:30 | First archer pack; brutes start to appear |
| 3:00 | Act 2. The Warden and his chest |
| 4:00 | Surge |
| 4:30 | Shrine 2; second archer pack |
| 5:15 | Act 3. Two elites at depth 2+, one at depth 1; third archer pack |
| 6:00 | The ending, as now (lord, champion or vault) |

- Longest gap without an event: 60 s.
- **XP:** levels were 11-13 at 8:00 in the round-13 autotest. To keep that at 6:00, cut `XpToNext` by 20%
  (40 + 40 per level, from 50 + 50). The two shrines and the Warden's chest add three free picks. Target: first
  ability at rank 4 by 3:30, level 12-14 at 6:00. Lord health can stay on its current formula if the final
  level holds. **Inference; Core confirms with the autotest.**
- **Build cost:**
  - Core: one round. Event timeline in `Director`, shrine logic (kill count inside a circle), the Warden's
    chest, the surge, the archer and brute kinds (section 5), XP change, autotest updates.
  - UI: small. Pips on the timer bar for the coming events, a shrine counter ("17 / 25"), an edge marker.
    `GameState.HasObjectivePoint` already exists for a marker.
  - World: none for the first test (shrines can use the existing grave and captain markers). One shrine prop
    and circle effect later.
  - VFX: a shrine circle and a chest burst; existing effects can stand in for the test.

### Option B: a bigger field with shrines, 8 minutes kept

- **Duration:** 480 s, unchanged.
- **Arena:** 110 x 110 m, disc radius 52 m (2.5 times the area). Three landmarks about 35 m from the centre:
  two shrines and one vault mound, each visible from the start as a tall lit prop.
- **Schedule:** an event every 90 s: 1:30 captain, 3:00 shrine 1, 4:30 Warden, 6:00 shrine 2 and a surge,
  7:30 two elites, 8:00 ending. Archer packs at 2:30, 4:00, 5:30 and 7:00. Breakable grave urns (20 on the
  field) drop a flask charge or an XP burst, as in Halls of Torment's breakables.
- **Spawns:** unchanged ring at 17-21 m from the hero; the crowd cap stays 110 (the frame budget is the
  limit, see round 13).
- **Build cost:**
  - World: two to three rounds. All five battlefields are rebuilt at the new size, the owner re-approves
    the look, and shadow casters and frame rate are measured again (the shadow distance is 70 m and the field
    would be 110 m).
  - Core: one round (the same event kit, plus breakables).
  - UI: one round (edge markers for three landmarks or a small map).
- **Risk:** the owner's complaint may be the empty time, not the size. A bigger empty field is worse.

### Option C: keep 8 minutes, add four phases (same arena)

- **Duration:** 480 s. **Arena:** unchanged.
- **Schedule:** four 2-minute phases, an event about every 60 s: 1:00 captain, 2:00 shrine 1, 3:00 archers
  and brutes, 4:00 Warden, 5:00 surge, 6:00 shrine 2, 7:00 two elites, 8:00 ending.
- **XP:** unchanged.
- **Build cost:** the same as option A (Core one round, UI small). No World work.
- **Risk:** the hero reaches rank 4 at the same time as in A but must then hold for 2 more minutes. If the
  threat fix in section 5 is not exact, the last third is the idle screen again.

---

## 4. Recommendation

**Option A, built together with the threat fix in section 5.**

- It answers note 6 directly: 6 minutes, and no minute without an event.
- It keeps note 8: the free picks bring rank 4 earlier, and Act 2 and Act 3 are where the player enjoys it.
- It needs no World rebuild, so it can be tested in one round.
- It borrows what Halls of Torment does for its maps (note 9): timed mini-bosses that pay out, and a shrine
  objective that makes the player cross the field.
- The owner can feel the length before anything is built: the existing `-holdtime 360` flag runs a 6-minute
  battle today (without the new events).

Hold option B's bigger field until gear exists (step 4). Chests and breakables are the reason to roam a
large map; without loot a large map is only a longer walk. If after round 17 the field still feels small,
B's size change can be added on top of A's events.

**Owner decisions needed:** A, B or C; and whether threat may follow provinces taken (section 5, point 1),
which changes the round-13 rule that threat follows depth only.

---

## 5. Immediate fix for note 7: map 1 hard, map 2 trivial

**What happens now**

- Per province, threat steps are small and shrink: enemy health +22% from depth 1 to 2, then +18%, then +15%;
  damage +12.5%, +11%, +10% (`HpMul`, `DmgMul`). The hero gains about 3 Domain points per province, a wider
  card pool and later a bigger opening hand.
- A province next to Home is always depth 1, however strong the hero is. Autotest: Redwater Ford, depth 1,
  fought with 11 points, ended at 100% health (lowest 85%).
- Inside a battle the threat is highest in the first minute (level 1, no build) and then falls behind
  (section 2, point 4). That is why map 1 felt hard and map 2 felt trivial "after the first 2 levels".
- The autopilot dodges almost every blow, so a person finds depth 1 harder than the tests show (hub, round 13).
- Blackfen has been easy in every round, and the Blood route keeps the Crimson Aegis full through life steal
  (hub, round 15).

**The rule to design to (inference):** the basic horde tests the build and should keep dying on contact at
rank 4 (note 8). Special enemies test the feet. A player who stands still should be safe for a short while,
never for a whole map.

**Proposed numbers (starting values; Core tunes them to the targets below)**

1. **Threat step per province.** `DK = max(depth - 1, 0.75 x provinces taken on this map, Home not counted)`.
   A backfilled province near Home is no longer free.
2. **Enemy health.** `HpMul = (1.2 + 0.35 x DK) x (1 + 1.0 x t^1.5)`, where t is time / duration.
   Depth 1: 1.2 at the start (softer than today's 1.35), 2.4 at the end (today 1.70).
3. **Enemy damage.** `DmgMul = (2.0 + 0.3 x DK) x (1 + 0.5 x t)`. Depth 1: 2.0 at the start (today 2.4),
   3.0 at the end.
4. **Density.** Keep `k = 1.4 + 0.2 x DK` and the cap of 110. Density cannot grow past the frame budget, so
   deeper provinces get tougher enemy types, not more bodies.
5. **Brutes for both factions.** From t = 0.3, 12% of spawns (15% at depth 3+): 4x horde health, not
   staggered by ordinary hits, 1.5x damage, slow. The Pale Court needs a heavy model (World to name one).
6. **Archers (new ranged horde kind).** From t = 0.4. A pack of 4, +1 per DK, every 40 s. They stop 11-14 m
   from the hero, show a 0.8 s aim line, and fire a shot at 12 m/s for 1.0x horde damage. Health 0.6x horde,
   so walking to them kills them. A hero who stands still is hit by every shot; a hero who walks is not.
   World to confirm a bow or caster model per faction; the Necromancer's bolt can stand in.
7. **Elite slam.** The captain, the Warden and the late elites mark the hero's position with a 3.5 m circle,
   1.2 s warning, 30% of maximum health, every 6 s.
8. **Elites by depth.** Depth 1: captain, Warden, 1 late elite. Depth 2-3: 2 late elites. Depth 4+: 2 late
   elites and a second captain at 3:45.
9. **Life steal cap.** Life steal heals at most 3% of maximum health per second. Check that the Crimson Aegis
   cannot be refilled by its own burst.
10. **Blackfen.** Log peak alive against the target. **Inference:** in the 30 m circle with no edge spawns,
    `RingPoint` rejects many points (the 0.95 x radius and height checks), so the crowd stays under target.
    If so, give Blackfen proper hold markers.

**Targets for the autotest**

| Test | Target |
|---|---|
| Normal autopilot, depths 1 to 4 and one backfilled depth-1 province | Lowest health in the battle between 30% and 60%; no battle above 75% |
| New idle autopilot (stops moving and rolling at 2:00) | Still alive at 3:00 at depth 1; dead or under 25% health before the ending at every depth |
| Rank 4 moment | With one area ability at rank 4, a basic horde enemy inside it dies within 1 s at every depth |
| First minute, first province | Health never under 50% before 1:00 (the first map should not open hard) |

**Build cost:** Core, in the same round as option A. Formula changes are minutes of work; the archer, the
brute and the slam are the real cost. World supplies two models. No UI change beyond the aim line and the
slam circle (VFX).

---

## 6. The chest (note 10)

Until gear exists, the vault chest should stay on the field until the hero walks to it, open with a burst, and
pay something real that is named on screen: **+1 Domain point, the player's pick of the province's two Domains**.

---

## Sources (all read or searched 2026-11-19)

- Steam store page, Halls of Torment: https://store.steampowered.com/app/2218750/Halls_of_Torment/ (30-minute runs, 6 stages, item and quest counts)
- Wikipedia, Halls of Torment: https://en.wikipedia.org/wiki/Halls_of_Torment (stage layouts, timed mini-bosses, scroll and chest drops, wells, breakables, developer quotes)
- Steam community guide, Halls of Torment stage quests: https://steamcommunity.com/app/2218750/discussions/5/7179373038239950353 (shrines, hidden bosses, 50% token)
- Haunted Caverns guide: https://funario.pages.dev/posts/how-to-beat-haunted-caverns-in-halls-of-torment (event times; secondary)
- Prima Games, Imp Chieftain: https://primagames.com/gaming/how-to-defeat-the-imp-chieftain-and-unlock-ember-grounds-in-halls-of-torment (via search summary)
- Wikipedia, Vampire Survivors: https://en.wikipedia.org/wiki/Vampire_Survivors
- Death Must Die beginner's guide: https://kosgames.com/death-must-die-beginners-guide-and-tips-48993/
- Brotato wiki: https://brotato.wiki.spellsandguns.com/Waves and https://brotato.wiki.spellsandguns.com/Elite_Wave (via search summary)
- Deep Rock Galactic: Survivor guides: https://techraptor.net/gaming/guides/deep-rock-galactic-survivor-guide , https://thenerdstash.com/deep-rock-galactic-survivor-starter-guide (via search summary)
- Jotunnslayer: https://progameguides.com/jotunnslayer-hordes-of-hel/jotunnslayer-hordes-of-hel-beginners-guide/ , https://progameguide.pages.dev/posts/all-spawn-times-in-jotunnslayer-hordes-of-hel-chests-items-monsters-healing , https://www.pockettactics.com/jotunnslayer-hordes-of-hel/review
- Not readable by the tools (HTTP 401/402/403 or not found): wiki.hallsoftorment.com, hallsoftorment.wiki.gg, halls-of-torment.fandom.com, vampire-survivors.fandom.com. Check these by hand before quoting Halls of Torment's boss times as exact.
- Gravemarch: `Assets/Gravemarch/Core/Scripts/Battle.cs`, `GM.cs` (line 302), `BuildData.cs` (line 119), `Assets/Gravemarch/World/README.md` (field size), `docs/core_state_r15.md`, the round 12-15 entries in `E:/Projects/Game-development-wiki/games/gravemarch/Gravemarch.md`.
