# Step 8 Knight handoff

## Status (Opus, 2026-11-29)

Wave 1 (seven techniques) and wave 2 (Rime Stomp, Dooming Blow, War Cry) are in. **Onslaught is left out** (no owned
clip passed Gate 0; lead's ruling; main b07f0da removed its SkillDef): the Knight-Marshal has 11 own skills and Bone
has two Knight-Marshal techniques (Bonebreaker, Grave Quake).

### Clips as shipped (`Techniques.Clips`; contact = clip seconds)

| Technique | 1H (sword, axe, mace) | GS (greatsword) | Notes |
|---|---|---|---|
| Rime Sweep | `w_gs_turn` 0.894 | `w_gs_turn` 0.894 | |
| Shatterblow | `t_shatter` 0.771 | `k_atk2h` 0.557 | |
| Marking Thrust | `k_atk1` 0.297 | `w_sword_thrust` 0.915 | |
| Headsman's Leap | `t_leap` 1.030 | `w_mace_slam` 0.488 | travel by code 0.35 s; landing `burst_hex` + `crack`, no slash |
| Rending Flurry | `h_thrust` 0.564 | `t_flurry_gs` 0.40 and 0.849 | GS cuts land on the clip's two cuts; a third (and fourth with the card) follow by 0.12 s |
| Bonebreaker | `t_kick` 0.40 | `t_kick` 0.40 | plants 0.3 s |
| Grave Quake | `k_atk5` 0.262 | `w_axe_hew` 0.86 | |
| Rime Stomp | `t_stomp_hop` 0.599 | `t_stomp_hop` 0.599 | plants 0.3 s |
| Dooming Blow | `t_pommel` from 0.30, jab 0.46 | `w_mace_slam` 0.488 | the clip starts after its parry guard |
| War Cry | `t_cry_c` 0.45 | `t_cry_c` 0.45 | upper body over running legs; no plant; takes the technique slot |

Gate 0 review corrections applied (the harness's fastest-blade metric was wrong on some): `t_kick` 0.40 (not 0.124),
`w_axe_hew` 0.86 (0.722 was mid-descent), `t_flurry_gs` 0.40 / 0.849, `t_pommel` 0.46 after the guard. The timing proof
compares each blow to this table (`[KnightTiming]` observed vs gate, with the frame's clip advance).

### Wave 2 behaviour (brief 3.5)
- **Rime Stomp:** every 8 s with 4+ foes within 3 m; ring 3.0 m (+0.3 a Wider card), power 1.2, stagger 0.3 s; the 3
  nearest freeze 1.5 s (Deep Freeze: 5 for 2.2 s), a captain/elite/Warden/Lord among them is Chilled 3 stacks short of
  freezing; the rest Chill 2. Effects `t_stomp_ring` (fallback `burst_frost`) + `gs_dust_wave`.
- **Dooming Blow:** every 6 s at the strongest foe within 2.4 m (captain/elite/Warden/Lord first, else most life); power
  2.2, always a critical hit (HitOne's own roll is peeked so it never double-crits), Curse 8 s (+2 s a Longer Curse card),
  stagger 0.6 s (not Lords or the Regent). Spreading Doom: a foe that dies Cursed passes Curse 6 s to foes within 3 m.
  Effects `t_doom_hit` (fallback `curse_hit`), `burst_hex` small on the spread.
- **War Cry:** every 14 s with 6+ foes within 6 m or a captain/elite/Warden/Lord within 8 m; foes within 4 m (not the
  big ones) stagger 0.3 s; for 5 s (+1 s a Lasts longer card) attack speed +25% (+5% a Stronger card) and life steal
  +2%. Both go through `Stats.AttackSpeed` / `Stats.LifeSteal`, so the heal runs through `Hero.LifeSteal` and its 3% a
  second cap. Bloodlust: +0.3 s a kill while it lasts, 4 s more at most. No "More damage" cards. Effects `t_cry_ring`
  (fallback `blood_cast`); the aura is left out (Look ruling).
- Sound cue id = the skill id, falling back to an existing cue while the Look lane's cues are missing.

### Wave 1 numbers (3x, Cold Harrow, seed 41; solo: the technique with one small card per track and its Mastery, the attack without its cleave)

Share = share of all damage dealt (`Battle` ledger); "1/4" = battle 1 (held 0, entry 1) / battle 4 (held 3, entry 28).

| Technique | Weapon | Fires/min b1, b4 | Foes/fire b1, b4 | Attack share b1, b4 | Technique share b1, b4 |
|---|---|---|---|---|---|
| Rime Sweep | sword | 1.64, 2.07 | 8.8, 11.7 | .66, .68 | .34, .32 |
| Rime Sweep | GS | 0.67, 1.34 | 8.7, 16.7 | .88, .85 | .12, .15 |
| Shatterblow | sword | 5.20, 5.66 | 1.3, 1.7 | .75, .74 | .25, .26 |
| Shatterblow | GS | 1.82, 5.80 | 1.9, 1.6 | .91, .83 | .09, .17 |
| Marking Thrust (brief 1.8 / 4 s) | sword | 10.9, 11.5 | 1.8, 3.6 | .47, .40 | **.53, .60** |
| Marking Thrust (brief) | GS | 10.2, 11.9 | 1.6, 2.8 | .61, .66 | **.39**, .34 |
| Marking Thrust (proposed 1.0 / 6 s) | sword | 7.8, 8.3 | 1.8, 2.7 | .68, .75 | .32, .25 |
| Marking Thrust (proposed) | GS | 7.6, - | 1.7, - | .82, - | .18, - |
| Headsman's Leap (brief 2.4 / 9 s) | sword | 0.45, 4.16 | 9.3, 6.3 | .79, .43 | .21, **.57** |
| Headsman's Leap (brief) | GS | 0.28, 3.49 | 9.0, 7.0 | .88, .65 | .12, .35 |
| Headsman's Leap (1.5 / 12 s) | sword, GS b4 | 3.90, 3.24 | 8.6, 8.0 | .49, .73 | **.51**, .27 |
| Rending Flurry | sword | 3.82, 5.26 | 1.8, 3.1 | .80, .81 | .20, .19 |
| Rending Flurry | GS | 1.81, 3.29 | 3.0, 3.0 | .83, .92 | .17, .08 |
| Bonebreaker | sword | 3.16, 4.94 | 1.5, 1.6 | .87, .88 | .13, .12 |
| Bonebreaker | GS | 1.61, 4.46 | 1.3, 1.7 | .94, .93 | .06, .07 |
| Grave Quake (brief 1.5) | sword | 0.85, 2.15 | 9.6, 16.5 | .76, .60 | .24, **.40** |
| Grave Quake (brief) | GS | 0.85, 1.26 | 7.3, 15.4 | .86, .82 | .14, .18 |
| Grave Quake (proposed 1.25) | sword b4 | 1.70 | 14.0 | .75 | .25 |

The attack never fell below 25% (lowest .40, Marking Thrust with the brief's numbers). Over 35%: Marking Thrust,
Headsman's Leap and Grave Quake with a sword in a dense battle 4. Their power and cooldown live in `BuildData`
(Core A); the proposed values were measured through the proof-only `-knightdef` override (see the report to Core A).
Timings: every blow within 0.05 clip s of the table except single frame hitches at 3x (worst 1.12 s on the first leap
of a run, a first-use stall; others 0.06 to 0.14), all with the blow on the first frame past the contact.
The shortest gap between two technique blows was 1.20 s; a roll before the hit refunded the cooldown every time
(`[KnightRefund] cooldown=0.0000 reason=roll`, then `[KnightRetry]` and a resolved blow).
The bot rolls often, so many casts are rolled out before their hit (up to 49 refunds in a battle 4 Rime Sweep run,
whose 0.48 s wind-up is the longest); fires per minute are what landed.
Leap retune: at 1.0 every 12 s, sword b4 seed 41 .34, GS b4 seed 109 .24, sword b1 seed 73 .03 (one fire).

### Wave 2 numbers (3x; battle 1 seed 73, battle 4 seed 109 or 41; solo with Mastery unless "mixed")

| Technique | Weapon | Fires/min b1, b4 | Foes/fire b1, b4 | Technique share b1, b4 | Attack share b1, b4 |
|---|---|---|---|---|---|
| Rime Stomp | sword | 0.74 / 1.15, 2.02 / 1.99 | 11.0 / 8.4, 12.7 / 14.9 | .17 / .16, .30 / .32 | .83, .70 / .68 |
| Rime Stomp | GS | 0.11 (one fire), 1.58 | 7.0, 12.7 | .01, .16 | .99, .84 |
| Dooming Blow | sword | 4.43, 7.15 / 6.64 | 1, 1 | .21, .26 / .22 | .79, .74 / .78 |
| Dooming Blow | GS | 2.34, 5.64 | 1, 1 | .10, .16 | .90, .84 |
| War Cry | sword | 0.89, 0.95 | 6.0, 5.3 staggered | 0, 0 | 1.0, 1.0 |
| War Cry | GS | 1.08, 1.36 | 0.4, 5.7 staggered | 0, 0 | 1.0, 1.0 |

- **Rime Stomp frozen per fire: 0** in every run (54 fires, before and after making the nearest *surviving* foes
  freeze). Power 1.2 kills every fodder foe in the ring (about 51 a foe in battle 1, 130 in battle 4, all equal), so
  nothing is left to freeze, and captains/elites only Chill. Shatterblow therefore never shattered a stomp-frozen foe
  (mixed runs, seeds 41 and 73). A design call for the lead: a lower stomp power (so fodder lives to freeze) or the
  freeze landing before the blow; no rule added.
- **Dooming Blow** on a captain/elite/Warden/Lord: 30%, 58%, 7%, 0%, 10% solo; 40% and 42% in the mixed runs.
  Spreading Doom (after counting a foe the blow itself kills, since the Curse lands first): 35 spreads to 155 foes in
  one battle 4 run.
- **War Cry** up 7.9 to 13.6 s a minute; life healed through it 17 to 154 a minute (max life 460 to 748); the life
  steal peak per second sat exactly at the cap (0.0300 of max life) and never above it.
- Mixed (Rime Stomp with Mastery, Shatterblow, Dooming Blow, War Cry, battle 4): shares .05/.06/.02/0 (GS, seed 41)
  and .10/.09/.10/0 (sword, seed 73); the attack .87 and .71.
- **Normal-speed final** (battle 4, GS, seed 41, Rime Sweep with Mastery + Marking Thrust, Grave Quake, Rending Flurry,
  proposed numbers): worst timing error 0.005 clip s, shortest gap 1.47 s, attack .81, Thrust .11, Sweep .06, Flurry
  .02, Quake 0 (no fire). In a mixed loadout Marking Thrust (one foe is enough) takes most technique slots and the
  crowd techniques rarely find their crowd when the slot is free (Quake 0 to 1 fires, Sweep 1 to 4 a battle).
- One run (Leap, seed 73, battle 4, sword) stalled after the captain fell: the field was empty, "Reaping 0:00 left",
  the battle never ended and the player timed out without a receipt (Purge flow, not technique code as far as the log
  shows; bot shots in that run's `bot` folder).

These runs strip the build to one technique and an uncleaved attack, so the bot loses most of them; they measure
shares, not win rates. `-oldknight` battle 1 (1x): won at level 13, Grave Spikes 29%, Marrow Shards 23%, Sword 17%,
Marshal's Cleave 13% (the old Knight still works).

## Combat

- `Techniques.cs` holds the clip choices and contact times first, followed by the seven upgrade tracks, triggers, dimensions, statuses and Masteries. Base power and cooldown come from the seam's `SkillDef`. Weapon type selects the animation. The hit uses the technique's dimensions and the Knight's base hit.
- The queue holds one skill and rechecks its trigger at the combo cancel window. The cast commits cooldown on start, resolves on the action playable's contact frame, and refunds a pre-contact roll. The 1.2 s spacing applies across skills. Roll recovery starts the half-second lockout. Bonebreaker plants for 0.3 s. Other moving casts retain the game's action mask and directional legs.
- Headsman's Leap tests groups of five within the forward 60° on either side, chooses a legal crowd centre and travels there over 0.35 s. The walk grid, capsule sweep, duel radius and March corridor constrain the path. The March centreline uses the authored 5.5 m road half-width with clearance for the controller. The path is checked again during flight. A newly blocked route cuts the cast and refunds it.
- Rime Wake samples a two-metre strip around the swept arc every half second for three seconds. Cold Snap gives a protected target Chill short of freezing. Deep Mark uses the first contact along the thrust. Final Stroke reads Curse before applying the landing's Curse. Each Flurry cut carries its own Bleed. Deep Cuts keeps the per-second damage for six seconds. Scatter samples where a thrown foe comes to rest. Aftershock follows the original ground position.
- The native `Skills.Line` and `Skills.Ring` pass a null skill to their damage routine. Attributed thrust and landing contacts use `Skills.HitOne` with the owned technique. Sweep uses `Skills.Arc` and Quake uses `Skills.Area`. The existing audio bank supplies fallback cues until the corresponding technique cues land. Each spatial cue plays once.
- Red Harvest continues through its existing kill counter and body spin. The seam can already offer wave 2 cards in ordinary play. This handoff supplies their clip auditions. Their four combat behaviours and the shared leap/rush lock belong to the resumed run.

## Proof and assumptions

Gate 0 runs in the actual battle player with Soldier's Sword or Executioner's Greatsword, Bonewarden's Mail and Gravedigger's Gauntlets. It keeps the battle camera and scene light, adds a close camera and records MotionLog's post-grip blade tip. A standalone `k_atk3` take accompanies the chained Flurry fallback so its second contact can be measured. Red Harvest's reference uses `Hero.BodySpin` and the normal running legs. There are 32 takes per weapon.

**Damage accounting.** `Hero.DamageBy` is written when the hero is hurt and includes enemy and Regent sources. The runner publishes its sum as `incoming`. For outgoing shares it reads the full `Battle.ReportDamage` ledger through a read-only accessor in the owned proof file. Weapon share counts ledger changes during actual weapon resolves, since other effects can also post to the generic Sword bucket. Technique share includes delayed damage, the frost strip, the aftershock and Flurry's Bleed. All outgoing sources contribute to the denominator. `[Technique]` reports the immediate hit. The end-of-battle receipt includes later contacts and damage.

The balance matrix holds the province and worn equipment fixed per weapon. It uses the game's native held-count and entry-level fixtures for battles 1 and 4. Each individual run controls the offensive skill loadout to one mastered technique while the bot earns levels. The separate four-technique run exercises contention. Its roll fixture allows dodging by removing Unmoved if the simulated incoming build dealt it. The 1× replay uses the same mixed setup as its 3× counterpart.

## Checks completed in this copy

- Compiled the player, editor runtime and editor assemblies with Roslyn against the local Unity 6000.6.5f1 reference sets.
- An offline managed check loaded the production tables, verified all seven track merges, cooldowns, power multipliers and small-card totals, and counted 32 unique auditions per weapon.
- Parsed both PowerShell scripts. Exercised the sheet and encoding pipeline with synthetic frames under `Temp`. ffprobe reported 1920×1080, 90 frames, 30 fps and 3.000 seconds. This exercise verified the media tooling.
- The real renders, animation contacts, measured damage shares, roll receipt and owner approval await Opus. The submission contains source and runbooks. The later card, regression and gameplay media proofs follow the resumed work.

## Seam follow-up for Core A

The existing HUD cooldown query bypasses lane-owned skills. The combat cooldown and refund work through `OwnedSkill.cd`. To show the technique's cooldown in the belt, replace the early return at `Assets/Gravemarch/Core/Scripts/Abilities.cs:104` with the following. The file belongs to Core A.

```csharp
if (!On || s == null) return 0f;
if (Techniques.Owns(s.def.id)) return Mathf.Clamp01(s.cd / Mathf.Max(.01f, s.lastCdTotal));
if (Spells.Owns(s.def.id)) return 0f;
```

The existing `ShortenCooldowns` loop also skips lane-owned skills. For effects intended to shorten active technique cooldowns, insert the following directly before `if (LaneOwns(id)) continue;` at `Abilities.cs:56`.

```csharp
if (Techniques.Owns(id) && skill.cd > 0f)
{
    skill.cd = Mathf.Max(0f, skill.cd - seconds);
    changed++;
}
```
