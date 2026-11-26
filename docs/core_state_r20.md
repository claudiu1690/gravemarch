# Core state, round 20: weapon types

Brief: `docs/briefs/r19_weapon_types.md` (Fable). Survey: `docs/weapon_anim_survey.md`. Owner decisions 2026-11-20:
four types now (sword, axe, mace, greatsword; spear later); the start cut is the sword's trait (2 foes, arc drawn
at its true 100 degrees); the first non-sword weapon is left to loot (battle 1 stays as built, helm in the chest);
owned animations first, never AI animation; 2 new items (ledger 42); Oathbreaker stays one-handed; Champion's
Greatblade's icon is the sword.

Status: **done**. Four types on the owner-approved moves, VFX's effects through the hooks, mace polish; tests clean; Build/ rebuilt (section 8).

## 1. The full-clip fix

`GMCoreBuild.FbxClip` returned the first clip in an FBX. Synty Sword Combat files hold the full take plus WindUp /
Hit / FollowThrough pieces, so `h_a2`, `h_spin` (0.13 s piece of a 0.67 s swing) and `h_heavy`, `h_cleave`,
`e_heavy`, `e_slam` (0.20 s piece, no wind-up, of 2.03 s / 1.60 s takes) were fragments. Now: the clip named like
the file, else the longest. Hit frames are re-measured on the full takes (hand peak). `-oldclips` (editor arg)
keeps the old pick for comparison.

What this changes in play: enemy swings (`e_attack`, `e_heavy`, `e_slam`, `e_cast`) now play the whole Synty take.
Their tell timing does not change (Horde.StartAttack fits the hit frame to the tell); the body now winds up instead
of snapping. The hero's Kevin clips were single-clip files and are unchanged. Numbers: section 6.

## 2. The type table (Scripts/Weapons.cs)

Swing time = seconds from the press to the hit frame (round 19: 0.26 light, 0.32 finisher, 0.36 heavy) x the type's
time. Recovery is slowed by the same share. Long full takes start part-way into the wind-up so the clip never
plays faster than 1.8x. Item "foes" lines add to all three moves and widen an arc 12 degrees each.

**Owner, 2026-11-20 (after VFX's preview takes): "It's perfect ... just implement them as I saw there, maybe with extra
polishing on the mace."** No phase-2 clip and no animation purchase. The moves are now the preview's picks
(`docs/shots/round20/vfx/timing.txt`); my first picks (section history below) are replaced.

| Type | Move | Clip | Hit after | Damage | Reach | Shape | Foes | Hit-stop | Shake |
|---|---|---|---|---|---|---|---|---|---|
| Sword | light 1, 2 | `h_a1`, `h_a2` (Synty LightCombo01A, B full takes) | 0.234 s | 1.0 | 2.3 m | 100 deg | 2 | 0.03 | none |
| Sword | finisher | `h_a3` (Synty LightCombo01C) | 0.288 s | 1.6 | 2.6 m | 150 deg | 3 | 0.05 | none |
| Sword | heavy thrust | `w_sword_thrust` (Synty HeavyStab01) | 0.36 s | 2.4, x1.5 first foe | 3.4 m | line 0.9 m | 4 | 0.05 | small |
| Axe | sweep, backhand | `k_atk1`, `k_atk2` (Kevin 1H01, 1H02) | 0.299 s | 1.15 | 2.4 m | 150 deg | 4 | 0.045 | none |
| Axe | chop (finisher) | `k_atk5` (Kevin 1H05 overhead) | 0.368 s | 1.9 | 2.6 m | 90 deg | 3 | 0.07 | small |
| Axe | hew (heavy) | `w_axe_hew` (Kevin 2H02, overhead to the ground) | 0.468 s | 3.0 | 2.8 m | 70 deg | 3 | 0.07 | medium |
| Mace | cross blow, backhand | `k_atk3`, `k_atk2` (Kevin 1H03, 1H02) | 0.325 s | 1.3 | 2.2 m | 80 deg | 2 | **0.065** | none |
| Mace | smash (finisher) | `k_atk5` (Kevin 1H05) | 0.40 s | 2.0 + ring 1.6 m at 40% | 2.4 m | 80 deg | 2 + ring | **0.12** | medium, **x1.25** |
| Mace | slam (heavy) | `w_mace_slam` (Kevin 2H04, the leap slam) | 0.504 s | 2.6 + ring 2.2 m at 40% | 2.6 m | 80 deg | 3 + ring | **0.15** | strongest, **x1.1** |
| Greatsword | sweep, sweep back | `w_gs_a`, `w_gs_b` (Synty HeavyCombo01A, B full takes) | 0.39 s | 1.7 | 3.1 m | 200 deg | 5 | 0.05 | small if 3+ hit |
| Greatsword | turn (finisher) | `w_gs_turn` (Synty HeavyFlourish01) | 0.512 s | 2.4 | 3.3 m | 360 deg | 7 | 0.07 | small if 3+ hit |
| Greatsword | heavy | `w_gs_heavy` (Kevin 2H04) | 0.648 s | 3.6 | 3.6 m | 220 deg | 8 | 0.10 | strong |

Shared clips: Kevin 1H02 (axe backhand, mace backhand), Kevin 1H05 (axe chop, mace smash), Kevin 2H04 (mace slam,
greatsword heavy). The effects tell them apart (the owner's call on the preview).

**Mace polish (owner):** hit-stop 0.05 / 0.09 / 0.09 -> 0.065 / 0.12 / 0.15 s; the foes a mace strikes freeze with the
hero for the hit-stop + 0.03 s (`Skills.FoeFreeze`, their own Anim hit-stop), then recoil; shake on the smash x1.25
(level 2) and the slam x1.1 (level 3); knock-back on the blow 0.6 -> 0.8 (lights), 1.0 -> 1.2 (smash), 1.4 -> 1.6
(slam); the ring now shoves outward (knock 0.6 -> 1.2 on the smash's ring, 1.2 -> 1.8 on the slam's); the stagger
plays Synty's `Hit_F_Stagger` recoil (its first 0.75 s) inside the 0.4 s stop, faded in over 0.03 s. The ring and dust
themselves are the VFX lane's (`mace_ring`, `mace_blow`, `hit_mace_stagger`), being polished there.

On-hit rules:
- **Sword:** +10% critical hit chance of its own; a critical hit adds 0.02 s hit-stop. Full run speed while swinging.
- **Axe:** every foe struck Bleeds 15% of the hit (after a critical hit) over 3 s. Run speed while swinging 92%
  (as round 19).
- **Mace:** a directly struck horde foe stops 0.4 s (new `Enemy.Stagger`, Synty `Hit_F_Stagger` clip, breaks a
  committed swing). Captains, elites, Wardens and lords do not stop; they take +15% from the blow. The ring hits
  every foe in it except those the blow struck, no limit; Area widens it (as it widens every swing). The slam's
  ring stops foes 0.8 s. Run speed while swinging 90%.
- **Greatsword:** knock-back 1.8 on every swing (about 1.2 m on a horde foe; 2.0 on the heavy). Run speed while
  swinging 80%. Two-hand seat: the blade is scaled to 1.6 m about the right fist and the left hand is laid on the
  grip 0.16 m below it every frame (`TwoHandGrip`, analytic two-bone solve; the hero runs on a PlayableGraph, so
  there is no Animator IK pass). Stance: Kevin `CombatIdle2H01` (`l_idle`) as the standing idle and over the run's
  upper body.

Relic rules carry over unchanged (Oathbreaker no limit and x2, Champion's Greatblade heavy no limit, Ironoath
Bulwark, Margrave's Gauntlets' finisher Bleed).

Cleave (the card, every Nth swing) per type: sword the flat sweep (unchanged); axe the reaping sweep (at least 200
degrees, Bleed 30% of the hit over 3 s); mace the quake (a ring of the Cleave radius, 3.2 m base, round the hero;
Shockwave mastery adds a second ring at 1.5x radius after 0.25 s); greatsword the great turn (360 degrees, radius
+0.6 m = 3.8 m base, knock x1.3).


## 3. Items (GearTable)

- Types: Marshal's Longsword, Sanguine Falchion, Oathbreaker = sword; Headsman's Axe, Rimecleaver = axe; Ossuary
  Mace, Gallowgate Maul = mace; Champion's Greatblade, Executioner's Greatsword = greatsword.
- New: **Gallowgate Maul** (Iron, look `mace_D` "Ember maul", the warhammer look): damage 6/6/9/9%, damage taken
  -0/3/3/6%, Iron +0/1/1/1, foes +0/0/0/1. **Executioner's Greatsword** (Blood, new look `sword_G` = Dungeon
  Realms `SM_Wep_Sword_Large_03`): damage 6/6/6/9%, attack speed 0/3/6/6%, life steal 0/0/1/1%, foes +0/0/0/1.
  Both drop from the normal loot pool. Ledger 42 (10 relics).
- Champion's Greatblade icon `hammer` -> `sword`.
- Battle 1 is unchanged (the helm in the Warden's chest).

## 4. Contract (additive)

- `GearView.weaponType` ("Sword" / "Axe" / "Mace" / "Greatsword", "" for other slots), `GearView.typeLine` (the
  brief's line, e.g. "Axe. Wide cuts. Strikes 4 foes. They Bleed."), `GearView.firstOfType` (true for the first
  weapon of a non-sword type: the pickup notice shows `typeLine` as its second line).
- `LedgerView.weaponType` (the type word on the ledger).
- Hero stats: a new first row "Weapon" (type name, source = the type line); "Foes per swing" and "Reach" now read
  the worn type.

## 5. Effects: names and call points (for the VFX lane, `docs/vfx_state_r20.md`)

Core calls one hook per swing and one per foe struck, with the TRUE resolve numbers, so the drawn shape always equals
the hit shape:

```csharp
// Core/Scripts/Weapons.cs
public static class WeaponFx {
    public static Func<SwingCall, bool> Swing;   // return true if you drew it; false/null -> Core's round-19 fallback
    public static Func<HitCall, bool> Hit;       // per foe struck by a hero swing; true suppresses Core's k_hit
}
SwingCall { type, move ("light1" | "light2" | "finisher" | "heavy" | "cleave"), origin (feet), aim (flat),
            shape (Arc | Line), reach (m, after Area), arc (deg, 0 for a line), width (line, m),
            ringAt, ring (mace ground ring radius after Area, 0 = none; the mace Cleave sends ring = radius at the hero),
            roll (the clip's measured swing roll at the hit frame), rarity (-1 plain start sword, 0..3), domain, hits, hero }
HitCall   { type, move, at (foe chest), dir (flat, from the hero), crit, killed, first, rarity }
```

Call points: `Hero.ResolveTyped` on the hit frame (after the damage, so `hits` is known), `Abilities.OnSwing` for
the Cleave (move "cleave"), `Skills.Strike` per foe. Rarity changes the colour only; the start sword (-1) and Worn
are steel. Core's fallback until the hook is set: sword `k_slash` at 0.7 / 0.95 (thrust `sword_thrust`), axe a
lower wider `k_slash`, mace no crescent (only `crack` at the ring), greatsword a big `k_slash` and `k_wave` for the
turn; gold only at Lordly and Ancient.

Suggested prefab keys if the VFX lane prefers keys to a hook: `wt_sword_cut`, `wt_sword_thrust`, `wt_sword_crit`,
`wt_axe_sweep`, `wt_axe_chop`, `wt_axe_blood`, `wt_mace_drop`, `wt_mace_ring`, `wt_mace_blunt`, `wt_gs_sweep`,
`wt_gs_turn`, `wt_gs_dust`, `wt_cleave_reap`, `wt_cleave_quake`, `wt_cleave_turn`.

## 6. Test hooks

- `-oldweapons`: round 19 exactly (one sword moveset for every weapon, arcs 130 / 180 / 170, gold on finisher and
  heavy).
- `-weapon sword|axe|mace|greatsword`: forces the type; with no matching item worn the hero holds a stand-in
  (`axe_B`, `mace_B`, `sword_G`).
- `-swapweapon <sec>:<type>`: the type changes mid-battle at that time; with `-recordclips` it records one 24 s
  clip, 12 s before and 12 s after (`swap_sword_to_<type>`).
- Autotest line per battle: `battle N weapon: <type>; typed swings, foes per swing, swing dps on the Warden (over
  the seconds the Warden lived), kills per minute (swing kills), staggers, Bleed kills`.
- Editor: `GMR20.Prepare` (gear looks + library + type check), `GMR20.TypeCheck` ->
  `docs/shots/round20/type_check.txt`.
- Test builds: `GMCoreBuild.PlayerR20Test` / `PlayerR20Quick` -> `Builds/Player_r20`.

## 7. Results (the first part is history: the first clip picks, replaced by the owner's)

### Editor type check (`docs/shots/round20/type_check.txt`)
All 16 moves have their clip; 42 items, 10 relics; two maces, two greatswords; Oathbreaker a sword; the Greatblade's
icon the sword; looks `sword_G` (1.25 m before scaling), `mace_D` seated. The full-clip fix: every Synty take now joins
its ReturnToIdle with a hand jump of 0.00 m (the pieces jumped before). Enemy clips now: `e_attack` 1.62 s (hit 0.35),
`e_heavy` 3.02 s (hit 1.13), `e_slam` 2.98 s (hit 0.95); `Horde.StartAttack` starts part-way into the wind-up when the
hit frame would need more than 1.5x, so blows still land on the tell's last frame.

Measured swing shapes on the hit frame (GMCoreBuild report): axe sweep `w_axe_a` a diagonal slash (sideways +0.79 m,
down 0.75 m); **axe backhand `w_axe_b` measures as a STAB** (forward 1.04 m) at its peak; mace cross blow `w_mace_a` a
forward-down blow; mace smash `w_mace_smash` straight down (1.14 m); axe hew `w_axe_hew` straight down (1.02 m);
greatsword heavy `w_gs_heavy` straight down (1.95 m); greatsword turn a diagonal.

### Superseded: my first clip picks (Cold Harrow, seed 1, first build, no VFX hooks; `docs/shots/round20/types_s1/`)

| Type | Result | Swings | Foes per swing | Swings that killed 3+ | Swing dps on the Warden | Kills / min | Damage taken (hits) | Flasks | Other |
|---|---|---|---|---|---|---|---|---|---|
| Round 19 sword (`-oldweapons`) | won | 625 | 1.39 | 4 | - | 298 | 70 (3) | 0 | |
| Sword | won | 726 | 1.33 | 8 | 16 (Warden 49 s) | 312 | 79 (3) | 0 | |
| Axe | won | 516 | 1.52 | 17 | 4 (Warden 138 s) | 259 | 577 (23) | 6 | 22 Bleed kills; lowest 37% |
| Mace | won | 492 | 1.29 | 0 | 10 (65 s) | 305 | 289 (10) | 4 | 272 staggers |
| Greatsword | won | 370 | 2.66 | 82 | 24 (46 s) | 315 | 189 (8) | 0 | |

All 60 fps (no 100+ crowd at depth 1). Reading: the greatsword is the crowd clearer (2.66 foes, 82 triple kills, the
fastest Warden); the mace stops foes (272 staggers) but its ring only comes every 3rd swing; the sword is the round-19
sword, a little faster. **The axe is the weak one on this seed**: slowest Warden kill and 577 damage taken (rooted by
the crowd 47 s against the sword's 30 s). The brief ranks it last for staying alive (it has no stop or push); one seed is
noisy, so seeds 2 and 3 follow before any tuning.



### Final movesets, VFX hooks on (`docs/shots/round20/types_v2/`, Cold Harrow, seeds 1-3, one battle each)

| Type | Seed | Result | Swings | Foes / swing | Swing dps on the Warden (Warden lived) | Kills / min | Damage taken | Flasks | Staggers / Bleed kills |
|---|---|---|---|---|---|---|---|---|---|
| Sword | 1 / 2 / 3 | won x3 | 713 / 720 / 727 | 1.40 / 1.37 / 1.38 | 19 (30 s) / 27 (26 s) / 13 (49 s) | 333 / 327 / 320 | 73 / 84 / 131 | 0 / 0 / 0 | - |
| Axe | 1 / 2 / 3 | won x3 | 529 / 514 / 540 | 1.55 / 1.48 / 1.50 | 23 (37 s) / 5 (62 s) / 21 (39 s) | 303 / 306 / 318 | 76 / 177 / 52 | 0 / 0 / 0 | Bleed kills 8 / 14 / 9 |
| Mace | 1 / 2 / 3 | won x3 | 462 / 484 / 488 | 1.30 / 1.35 / 1.29 | 11 (70 s) / 7 (56 s) / 7 (63 s) | 286 / 309 / 307 | 447 / 143 / 29 | 2 / 0 / 0 | staggers 269 / 353 / 299 |
| Greatsword | 1 / 2 / 3 | won x3 | 367 / 380 / 368 | 2.77 / 2.71 / 2.71 | 29 (32 s) / 33 (26 s) / 22 (34 s) | 318 / 334 / 332 | 269 / 112 / 158 | 4 / 0 / 0 | - |

12 of 12 won, 0 exceptions, fps 60 / 1% low 60 in every battle. Reading: the greatsword clears the crowd (2.7 foes a
swing, the fastest Warden); the axe hits wider than the sword (1.5 against 1.4) and Bleeds; the mace stops 270-350
foes a battle but kills the Warden slowest (its 2-foe limit and the Warden's +15% are not enough against the time
its blows take) - inference: if the owner finds the mace slow on Wardens, raise `staggerTaken` before anything else.
Damage taken swings with the seed (the mace 447 / 143 / 29), so no tuning was made from it.

### fps at 100+ alive with the new effects (`docs/shots/round20/fps/`; Marrowgate, depth 4, tier 3 from the start, `-startmax -startskills cleave`)

| Weapon | Result | Peak alive | fps avg / 1% low | Frames over 25 ms with 100+ alive | GPU at 100+ alive avg / 99th / max | Foes per swing |
|---|---|---|---|---|---|---|
| Greatsword + Cleave L5 (mastery) | won, level 17 | 115 | 60 / 60 | 16 (single 33 ms frames, CPU 17 ms, GPU 5-10 ms) | 10.5 / 12.4 / 13.1 ms | 3.45 |
| Mace + Cleave L5 (mastery) | won, level 16 | 115 | 60 / 60 | 10 | 10.4 / 12.5 / 13.2 ms | 1.39 (390 staggers) |

Round 18's same run: GPU 11.1 / max 18.9 ms, 4 frames over 25 ms, 1% low 54. The new effects cost nothing visible on
the GPU; the over-25 ms frames are single missed vsyncs with low GPU and main-thread time (5-7 ms), as in round 18.

### Campaign, 4 provinces (seed 1, the default start: sword, gear from loot; `docs/shots/round20/four/`)
All four won (Cold Harrow, Graven Hollow, Blackfen, Redwater Ford), 0 exceptions, fps 60 / 1% low 60. No weapon dropped
in these four, so the hero stayed on the sword (battle 1's chest is the helm, unchanged).

### Looks
- Greatsword two-hand seat: `docs/shots/round20/gs_grip_crop0.png`, `gs_grip_crop40.png` (both fists on the grip, blade
  about 1.6 m), contact sheet `gs_side_sheet.png` (`-clips ... -clipset combo -weapon greatsword`).
- Mace in play: `docs/shots/round20/mace_game_sheet.png` (stagger rings on struck foes, the smash's ground ring and dust).

## 8. Build

`Build/` rebuilt 19:00 with `GMCoreBuild.Player` after the tests, with no Gravemarch.exe running (checked). Test builds:
`Builds/Player_r20`.

## 9. Open points
- The phase-2 owner clip and the animation purchase were dropped (owner: "No need to make the clip").
- Shared clips: Kevin 1H02 (axe and mace backhand), 1H05 (axe chop, mace smash), 2H04 (mace slam, greatsword heavy).
- Measured on the hit frame, Synty LightCombo01C (sword finisher) and HeavyCombo01B (greatsword sweep back) read as
  forward strokes, not sweeps; the owner approved them as seen.
- `-weapon` stand-ins in tests: `axe_B`, `mace_B`, `sword_G`.
- The Armoury's hover preview of stats (`HeroStatsIf`) shows the worn type's rows, not the hovered weapon's type.
- The Armoury mannequin (HeroPreview) holds a greatsword one-handed at its seated size (the 1.6 m scale and the left
  hand are applied by the in-battle hero only).
- VFX ask 5 (the Ancient blade trail): Core now raises `HeroBody.OnWeapon(body, weapon, rarity, domain)` whenever a
  weapon look is put in the hand; the FX lane can hang the trail there.
- VFX asks 1-4 done: `HitCall.domain`; `GMFxSwing.BleedTick(foe)` from `Horde.TickStatus` on Bleed (any source), at
  most twice a second per foe; prewarm of the worn type's keys in `GM.Prewarm` (the doc's counts); every arc, line and
  ring sorts nearest first, so `Hit` gets the nearest foes first.
