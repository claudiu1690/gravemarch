# Core state, round 17 (owner's round-16 notes 2, 5, 7)

Code is in `Assets/Gravemarch/Core/` (staging copies in the session scratchpad are identical). Test build:
`GMCoreBuild.PlayerR17Test` -> `Builds/Player_r17/` (never `Build/`; the lead's `PlayerR16Test` and full-screen fix kept).

## Note 2: "the roll animation doesn't work anymore"

**Cause:** Core's own round-15 change. Swings on the move play on an upper-body layer (`Anim.SetSplit(1)`); the split
stayed at 1 after the swing, and `StartDodge` never reset it. With auto-attack the hero swings while moving almost all
the time, so the roll (Kevin's Roll01, 0.8 s) played on the chest and arms only while the legs kept the run.
**Fix:** `Hero.StartDodge` and the death set the split to 0 at once (full body). Verified with the clip set
`-clipset roll` (swing through dummies on the run, roll mid-swing twice; game and side views).

## Note 5: auras at the feet rotated with the hero

**Cause:** `FxPool.Play(..., follow)` parented followed effects to the target, so they took its rotation.
**Fix:** followed effects stay under the pool root; a small `FxFollow` component moves them to the target's position in
`LateUpdate` (no lag), keeping their own world rotation. Applies to every followed effect: Grave Circle, Bulwark and
Crimson Aegis wards, heal, the curse mark and frost crust on enemies, the bolt tell. Scale still includes the target's
scale, as before. The roll clip carries Bulwark and Grave Circle to show it.

## Note 7: map 1 hard, map 2 trivial (Fable's brief `docs/briefs/r17_map_pacing.md`, section 5)

Built (depth-only threat kept, per the lead; "threat follows provinces taken" and options A/B/C wait for the owner):
- Enemy health `(1.2 + 0.35 DK) x (1 + t^1.5)`, damage `(2.0 + 0.3 DK) x (1 + 0.5 t)` (t = time / duration): softer
  first minute, much tougher last minutes (round 15: 1.35 + 0.3 DK + 0.35 t and 2.4 + 0.3 DK).
- Brutes for both factions from 30% of the battle, 12% of spawns (15% at depth 3+): 4x horde health (160), 1.5x damage,
  slow, poise 60. Pale Court: the Dark Fortress Behemoth ("Grave Behemoth"); Cinder Host: Gargoyle/Fiend.
- Archers (new kind `archer`): packs of 4 + depth step every 40 s from 40% of the battle; hold 11-14 m, 0.8 s tell, a
  bolt at 12 m/s for 1.0x horde damage; 0.6x horde health. **No bow models are owned**: stand-ins are the Dark Fortress
  Wraith ("Grave Wraith") and CH_Witch at 0.85 ("Cinder Hurler"), with the necromancer's bolt and its glint as the tell
  (VFX's aim line not made).
- Elite slam: captains and elites mark the hero's spot (3.5 m, `slam_tell`, 1.2 s) every 6 s in the hold, 30% of max health.
- Elites by depth: depth 1 one late elite at 65%; depth 2+ a second at 80%; depth 4+ a second captain at 3:45.
- Life steal capped at 3% of max health per second (`Hero.LifeSteal`); the Aegis cannot refill from its own burst (round 15 guard).
- Crowd log: each battle reports "peak alive X of a target of Y" (Blackfen check).
- Autotest: `-plan idle` plays normally to 2:00, then stands still (no move, roll or flask). `-oldthreat` restores the
  round-15 numbers (curves, brute rule, no slams, no late elites or archers, no life-steal cap) for before/after.

Results: see "Test results" below (filled when the runs finish; the owner's game from Build/ was running, so the runner waited).

## Owner decisions built in the same round (lead, 2026-11-19)

### Option A: 6:00 battles in three acts (`Battle.ActsDirector`)
| Time | Event |
|---|---|
| 0:00 | Act 1, the province's own dead only |
| 1:00 | Captain |
| 1:45 | Shrine 1: a 6 m circle 20-24 m from the hero; kill 25 (30 at depth 3+) inside it within 45 s = a free card pick |
| 1:50 | The other faction starts to join the horde (0% rising to 40% by 3:00) |
| 2:30 | Brutes start (12%, 15% at depth 3+); first archer pack from the 2nd battle of the map on |
| 3:00 | Act II banner. The Warden: the province's elite at 2.5x health with 12 guards; crowd target x0.6 while he lives; his chest = a free pick and a full flask |
| 3:45 | Depth 4+ (threat step 3+): a second captain |
| 4:00 | Surge "THE DEAD CHARGE": 30 s, 2x spawn rate, crowd target x1.3 (cap 110), from one edge |
| 4:30 | Shrine 2; archer pack |
| 5:15 | Act III banner; one elite (two from threat step 1 up); archer pack |
| 6:00 | The ending as before (lord, champion or vault) |
- XP per level 40 + 40 x level (was 50 + 50) to keep rank 4 near 3:30.
- **Enemy types on the timer (owner):** the province's own faction's horde first (Pale Court: skeletons; Cinder Host:
  demons); the other faction's horde joins at 1:50 and is 40% of the horde from Act II (3:00). Proposed marks; tune after play.
- **Archers by battles won (owner):** battle 1 of a map (0 taken): none; battle 2: packs at 2:30, 4:30, 5:15
  (4 + threat step each); battle 3+: also 2 at 0:20 and 2 at 1:15.
- **Skeleton archer from owned assets only:** a Sidekick FantasySkeletons_03 with Synty's recurve bow on its `prop_l`
  bone, on Synty Bow Combat animations (Sidekick rig): bow-down idle, draw (looses at 0.6 s), shoot/reload; the enemy
  walk. The arrow is Synty's medieval arrow at 12 m/s. No AI animation. The grave-bolt casters stay as fallbacks.
- **Threat follows provinces taken (owner approved):** threat step = max(depth - 1, 0.75 x provinces taken, Home not
  counted). `ProvinceView.danger` and `GameState.ProvinceDanger` = 1 + that step, rounded.
- The autopilot walks to an active shrine (as a player would); `-plan idle` still plays normally to 2:00, then stands still.
- `-oldthreat` gives the round-15/16 battle (8:00, old curves, no events) for before/after.

### UI hooks (for the UI agent; all additive)
- Act banner: `GameEvents.Banner("ACT II", "The Warden comes")`, `("ACT III", "Hold until the end")`; `GameState.ActIndex` (1-3).
- Timer pips: `GameState.EventTimes` (seconds from the start) and `GameState.EventNames` ("Captain", "Shrine", "Archers",
  "Warden", "Surge", "Elites", "Ending"), same order, filled at the start of a battle (no "Archers" pip in battle 1).
  The battle length is still `GameState.ObjectiveTimeLeft` / `RunTime` as before (6:00 now).
- Shrine prompt: `GameState.ShrineActive`, `ShrineKills`, `ShrineNeed` ("17 / 25"), `ShrineTimeLeft` (seconds);
  `GameState.HasObjectivePoint` + `ObjectivePoint` = the shrine's centre while it is open (edge marker). Banners:
  "A SHRINE WAKES", "THE SHRINE IS YOURS", "THE SHRINE FADES".
- Warden bar: the existing boss bar (`GameState.BossName` = "The Warden", `Boss01`); banners "THE WARDEN RISES",
  "THE WARDEN FALLS".
- Surge: banner "THE DEAD CHARGE".
- Free picks (shrine, chest) come through the normal level-up cards (`GameEvents.LevelUpOffered`).

## Sections C and D (cards and numbers), in Assets since 20:13, built clean 20:15 (core_r17_build5.log)
- `Scripts/SkillTracks.cs` is the single source for every number: the hit (Abilities reads it) and the card/HUD rows.
  Upgrade tracks per skill (damage, area, speed, count, a skill-specific one) with the brief's caps and steps, added on
  the base value; Mastery after 3 upgrades (weight 4), Capstone after 6 (Cleave only: every 2nd swing), Evolution after
  the Mastery and 6 upgrades; 16 passives (Standing Graves dropped as risky). HUD pips / effect tiers = 1 + upgrades
  (max 5); the Mastery is at least tier 2. One card per skill per hand; at most one passive per hand until level 4.
- Masteries: Shockwave (cleave), Second Ward (bulwark), Twin Lance, Deep Frost (2 chill per tick: frozen within ~1 s;
  note that 1 chill per tick already froze foes after 2 s), Second Mark (new), Grave Pulse (the owner's "rank 4" spike,
  unchanged: still the 4th pick of that skill in practice), Blood Tide (new), Seeping Shield (new), Forked Grave, Bone Storm (new).
- Contract (additive): `StatRow {label, now, next}`; `CardView.stats`, `noDomain`, `rarity`; `SkillView.stats`, `mastery`,
  `masteryEffect`; `CardKind.Mastery`, `Passive`; `PassiveView`; `GameState.Passives`, `PassiveViews`, `Keystones`, `HeroStats`.
- Stale `SkillDef.cooldown` values fixed; the `line` sentences carry no numbers.
- Grave Spikes hits play VFX's `bone_chips` (3 per spike at most). Iron colour = GMUIStyle's steel blue.
- Magenta weapons: the archer's Synty bow and arrow used the built-in Standard shader; now URP Lit copies.
- Round 17c (after the 20:30 crash; staging matched Assets, the project compiles): `SkillView.masteryName`; `StatRow` optional
  `source` (hover text: where the value comes from), `domain` (Domain name as a string, "" for Life/Flasks), `changed`,
  `atBase`; `GameState.HeroStats` fills them (layout B). In Assets, not yet in a build.
- **Runes:** not in the current game. Rune and keystone offers have been cut since round 11 (always-on abilities);
  `OwnedSkill.runes` is always empty, so the UI should hide the rune area.

## Test results

Build: `Builds/Player_r17` (core_r17_build7.log, 0 errors), with the UI lane's final prefab (Build Sheet B, dark oak,
Domain-colour cards) and all Core work above. Set: idle plan (stands still from 2:00) at Cold Harrow and Graven Hollow
with `-oldthreat` (round-16 battle: 8:00, old curves, old cards, no events) and without; idle at Marrowgate; the normal
4-province run; Marrowgate with spikes, Grave Circle and Hoarfrost at tier 3 (`-startmax`) for fps.

(pending: queued behind the owner's open game from Build/)

### Attempt 1 (build7, the brief's starting numbers): too hard
- 4-province run: Cold Harrow (depth 1) won, level 10, lowest health 26%, 1097 damage, 7 flasks; Graven Hollow (depth 2)
  LOST at 3:06 (just after the Warden), level 8, 968 damage, 7 flasks.
- Idle Marrowgate (depth 4, 3 provinces held): died at 1:06 (still on the normal autopilot), level 4, 615 damage.
- Cause (inference): the new cards give damage only through the Damage track (old: every level card +25%); the Warden
  (2.5x, 12 guards), elite slams (30% of max health every 6 s) and archers stack in the second battle.
- Tuning (build8): enemy health (1.0 + 0.3 DK) x (1 + t^1.5) (brief 1.2 + 0.35 DK), damage (1.8 + 0.25 DK) x (1 + 0.5 t)
  (brief 2.0 + 0.3 DK), elite slam 20% every 8 s (brief 30%, 6 s), Warden 2x with 8 guards (brief 2.5x, 12), archer packs
  3 + threat step (brief 4 +).

### Attempt 2 (build8, tuned): idle plan (normal to 2:00, then standing still), -vsync -seed 1
| Province | Old (round-16 battle, -oldthreat) | New (option A + tuning) |
|---|---|---|
| Cold Harrow, depth 1 | dead at 2:41 (41 s after stopping), level 5 | dead at 2:44 (44 s after stopping), level 6 |
| Graven Hollow, depth 2 | dead at 2:25, level 5 | dead at 2:30, level 6 |
| Marrowgate, depth 4 (path held, 3 taken) | (not run) | alive until the lord at 6:10, level 4, 340 kills |
- Standing still kills at depth 1-2 in 25-45 s, old or new. The brief's "alive at 3:00 at depth 1" is not met (2:44).
- Marrowgate idle is an outlier: the hero stood where the horde's direct steering could not reach him (60 s of swinging
  in 6 minutes) while the crowd grew to **249 alive** (cap 110): the necromancer-type elites (now the Warden and the late
  elites) raise 4 every 8 s with no cap. Fixed in staging: raises respect the crowd cap.

Attempt 2, normal 4-province run: Cold Harrow won (level 11, 58% at 6:00, lowest 27%, 552 damage, 4 flasks); Graven
Hollow LOST at 3:46 (level 9, 1090 damage) in the Warden phase. Tuning for build9: the Warden does not raise the dead
(he is a necromancer type: his guard plus raises every 8 s was too much); raises respect the crowd cap; hero damage
+10% per level (was 6%), since the new cards give damage only through the Damage track.

Attempt 3 (build9/10): Cold Harrow won (level 13, 73% at 6:00, lowest 37%, 468 damage); Graven Hollow lost at 3:23
(level 8). A direct repro of battle 2 (Graven Hollow with Cold Harrow held) died at 1:12, level 3: **damage taken by
source: skeleton 722, elite slam 63** (new autotest line). The plain horde is the cliff: per enemy the new numbers are
softer than round 16, but 6:00 battles squeeze the crowd ramp a third faster while XP is only 20% faster (round 16's
battle 2 already bottomed at 24%). Build11: act 1 crowd x0.75 rising to x1 by 3:20; enemy damage starts at 1.7 + 0.25 DK.

Battle-2 repro iterations (Graven Hollow, Cold Harrow held): build11 lost at 3:12 (missiles 593, skeletons 551); build12
(arrows 0.6x horde, every 4-4.5 s) lost at 3:43 (skeletons 746, missiles 709); build13 (missiles split into arrow/bolt;
the autopilot walks at archers within 16 m, as the brief intends a player to) **won**: lowest 24%, level 14, 19 flasks,
damage by source arrow 565, skeleton 536, bolt 295, brute 98, elite slam 86. Build14: archer packs 2 + threat step.

## Final results (build14 = core_r17_build14.log, `Builds/Player_r17`), -vsync -seed 1

Normal autopilot, 4 provinces (6:00 battles, threat step = max(depth - 1, 0.75 x taken)):
| Battle | Province (depth, taken) | Result | Level | Health at 6:00 / lowest | Damage, flasks | Damage by source |
|---|---|---|---|---|---|---|
| 1 | Cold Harrow (1, 0) | won | 11 | 80% / 37% | 410, 3 | bolt 473, skeleton 103, elite slam 63 |
| 2 | Graven Hollow (2, 1) | won (lord) | 12 | 68% / 14% | 1226, 9 | bolt 1080, arrow 656, lord 116 |
| 3 | Blackfen (2, 2) | won (champion) | 14 | 53% / 36% | 2023, 16 | arrow 1367, bolt 582, elite slam 82 |
| 4 | Redwater Ford (1, 3: backfill) | won | 15 | 100% / 32% | 2091, 10 | arrow 1662, bolt 422 |
Round 16 (old numbers) for comparison: lows 53% / 24% / 59% / 71%, Redwater Ford trivial; Blackfen trivial every round.
The tally counts damage before the Bulwark and Aegis soak it. From battle 2 on, ranged damage (arrows, the Warden's and
elites' bolts) is most of it: the melee horde dies to the area skills before it lands blows.

fps (all at 60 Hz, vsync): the 4-province run 60 average, 1% low 60 in every battle, 1 frame over 25 ms in 30 min, 0 errors;
crowd reaches its target in every battle (Blackfen 114 of 110: the brief's Blackfen worry is answered).
Tier-3 check (Marrowgate, spikes + Grave Circle + Hoarfrost at tier 3 from the start, `-startmax`): won, level 16, 60
average / 1% low 60, 6 frames over 25 ms, each a single missed vsync (33.4 ms) with main thread 4-7 ms and GPU 10-12 ms.

Idle plan (normal to 2:00, then standing still), old (-oldthreat, round-16 battle) vs new:
| Province | Old | New |
|---|---|---|
| Cold Harrow, depth 1 | dead 2:41 | dead 2:51 (skeleton 267, brute 128, thrall 85) |
| Graven Hollow, depth 2 | dead 2:25 | dead 2:46 (skeleton 246, arrow 117, elite slam 63) |
| Marrowgate, depth 4 | - | dead 2:54 (all arrows: the archers reach a hero the melee horde cannot) |
Standing still dies in 45-55 s at every depth. The brief's "alive at 3:00 at depth 1" is missed by 9 s.

Also in this build: the autopilot walks at archers within 16 m (the brief's counterplay) and to open shrines.

## Owner's build
`Build/` rebuilt with `GMCoreBuild.Player` at 23:49 (core_r17_final_build.log, 0 errors; no game was running). Same code
as `Builds/Player_r17` build14 above.

## Open / for later
- Depth 2 is the tightest step (lowest 14% in the 4-province run); arrows and bolts are most of the damage from battle 2.
- The archer bow reads bright red in the clip (the URP copy took a red region of the pack atlas, inference): needs a look.
- VFX: an aim line for the archers' 0.8 s draw (the brief's tell); a shrine circle (stand-in: the duel ring at 0.43).
- The autopilot's rooted time grows in crowded late battles (body-blocking, 80-120 s of 380), not the swing.
