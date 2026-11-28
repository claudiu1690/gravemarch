# Step 8, lane KNIGHT (copy E:\Projects\Gravemarch_lanes\quick, branch round37)

You build section 3 of `docs/briefs/step8_build.md` (Fable's build brief): the Knight-Marshal's techniques. Read the
whole brief once (sections 1, 2, 3, 5, 8, 9.2, 10 and 11) and the seam commit (`git log -3`;
`docs/step8_seam_notes.md`). The seam already: re-shaped the weapon attack and its cards (3.1) in the frozen files,
added the eleven technique `SkillDef`s, `HeroKit`, the stubs `Core/Scripts/Techniques.cs` and
`Core/Scripts/HeroTechniques.cs`, the hooks in `Hero.TryStartAction` and `Abilities` (Tick/OnKill/OnHit forward to
`Techniques`; `Abilities` skips ids `Techniques.Owns`), `-oldknight`, and registered the clip keys of 2.5.
**NO whirlwind:** no whirlwind test render, no whirlwind skill (lead's change; Red Harvest stays the spin).

## Files you own
`Core/Scripts/Techniques.cs`, `Core/Scripts/HeroTechniques.cs`, `Core/Scripts/Hero.cs`, `Core/Scripts/Weapons.cs` (the
four melee kinds only; not `Weapons.Staff`), `Core/Scripts/TwoHandGrip.cs`, `Core/Scripts/Stats.cs` (attack card numbers
only); new files `Core/Scripts/AutoPilotStep8Knight.cs`, `Core/Editor/GMStep8Knight.cs` (Gate 0 renders, proof
runners), `Tools/Step8Knight*.ps1`. Do NOT touch `Abilities.cs`, `Skills.cs` (call `Skills.Arc`, `Area`, `Line`,
`Ring`; edit none), `Build.cs`, `BuildData.cs`, `SkillTracks.cs`, `HeroBody.cs`, `Enemy.cs` (call its public members,
e.g. `ApplySlow`, statuses), `GameContract.cs`, anything in `UI/`, `FX/` or `Audio/`. Effects and sounds: call the keys
of section 9.2 and 3.3 with the fallback rule of 2.3 (a key the Look lane has not landed plays its fallback key).

## This run, part 1: Gate 0 renders (write the tool; Opus runs it)
`GMStep8Knight.RenderGate0` (batchmode safe, or a play-mode `-autotest` path if the hero only animates in play): every
row of the clip table in 3.2 (primary clips 1H and GS, and the fallbacks) and every row of 3.5 (`t_stomp` beside
`t_stomp_hop`; `t_pommel` and `t_punch`; `t_cry`, `t_cry_b`, `t_cry_c`; `k_sprint_F` into `t_barge` and into `t_shove`),
each on the real hero (his worn-look body, the real grips, the upper-body split the game uses) with a sword and with a
greatsword, from the real battle camera and a close camera, with the blade path drawn (`MotionLog` gives it), in a real
battle scene's light (never a grey void). Output per clip and weapon: one contact sheet PNG (battle + close, 6 to 8
frames) and a numbered frame sequence for a 3 s video at 30 fps (write the ffmpeg command; ffmpeg is on PATH), plus a
log line `[Gate0] <technique> <clipKey> <weapon> hit=<clip seconds> len=<s>` (hit frame = the blade's fastest point or
the foot's lowest point near contact, say which). Sheets go to `docs\step8_proof\gate0\knight\` in this copy, named
`<technique>_<clip>_<weapon>.png`; one index PNG per wave that tiles the sheets small with labels is welcome.

## This run, part 2: wave 1 code (the seven techniques of 3.2, Red Harvest unchanged)
Write the full behaviour now, with each technique's clip, fallback and hit time in ONE table at the top of
`Techniques.cs` (so Opus can switch a row to its fallback after Gate 0 without code changes elsewhere). Rules of 3.2:
`Techniques.Tick` decides, one queued technique, 1.2 s minimum gap, `Hero.TryStartTechnique` starts it free or at the
combo's cancel window through `StartAttack(State.Cast, clipKey, hitAfter)`, blow lands through `Techniques.Resolve` on
the hit frame, legs keep moving (upper-body split) except "plants", a roll before the hit frame cancels and refunds the
cooldown, none within 0.5 s after a roll, reach/damage do not read the weapon type. The numbers tables of 3.2 (fires,
hit shape, power, status, small cards, Mastery) go into `Techniques.Tracks` (merged into `SkillTracks.Defs` by the
seam). Headsman's Leap: moved by code like `Hero.SigilStep`, only to walkable `NavGrid` ground, never out of a duel ring
(`Hero.RingActive`), never off a March road; no legal point = no fire; fires by itself. Card lines are already in
`BuildData`. Tests: `-technique <id>` gives the hero that technique at battle start and logs every fire
(`[Technique] rimesweep t=12.4 foes=5 dmg=...`); `-weapon greatsword` exists.

## Part 3 (only after Opus resumes you): wave 2 (3.5's four techniques, the shared 3 s leap/rush lock), then the
number proofs, timings, card checks, regression and player shots/videos of section 3 "Proofs".
Write the proof runners for wave 1's numbers now (3 seeds, battle 1 and battle 4, sword and greatsword; fires per
minute, foes per fire, damage share via `Hero.DamageBy`; the attack never below 25%, no technique above 35% with one
Mastery; the timings: hit within 0.05 s of the Gate 0 value, 1.2 s gap, roll refund). Tune at 3x speed
(`Time.timeScale` 3 in the proof runner only), one normal-speed final run.

Then write `docs/step8_knight_commands.md` and `docs/step8_knight_notes.md` and stop.
