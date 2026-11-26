# Round 32: The Rounds (lead, 2026-11-24)

Owner (2026-11-24): "A, The Rounds", then "No. Start round 32". Build spec: `docs/briefs/r31_rounds_spec.md` (Fable,
pass 2, with the lead's road note: the road leads somewhere; it must gain a purpose, never look walled off or fake).
Standing rules as in `r27_round3.md` and `r31_round.md`: proof in a player build (`Builds/Player_r32_<lane>`), shots you
check yourself, write-up in `docs/<lane>_state_r32.md`; only Core A writes `Build/` through `GMCoreBuild` after the
lead's go (mirror Build/ into Build_previous/ first; never build if Gravemarch.exe runs from either); saves only under
`-savedir`, never LocalLow; never send keys to other windows; owned art only; red for elites/captains/bosses/Lords,
magenta for the enrage, pale gold for lit ground; never grey; plain text, every control labelled, no "Host" in text.

## Core A (rules, balance, final build)
1. **The Rounds rules** on every Hold, per the spec: the seeded order (each ground at the slot farthest from the last),
   one lit ground at a time, the next lights 2 s after one is done, each lights by its latest time (shrine 1 0:00,
   captain 1:00, Reliquary 2:00, Warden 3:00, altar after the Warden, shrine 2 4:30, gate 5:30, opens 5:50, Lord 6:00).
   The captain, Warden and late elites wait at their ground (the Reliquary's stand-still rule) and come for the hero
   when ignored (the spec's times). +25% XP for kills near the lit ground; the bonus shrine if shrine 2 is done
   before 5:00. The Lord enters through the far gate and comes down the road; Lordless Holds get the last surge through
   it. The horde keeps coming from every side. Fill the Grounds contract and fire `GameEvents.GroundLit` with the
   agreed kinds; use VFX's `GMFxGround` and Core C's `HoldGate` / `BattleMarkers` (placeSlots, gateA/B, holdGateA/B).
2. **Gallows Heath Holds too hard.** The bot loses Blackfen and Hollowfane at level 6 to 8, bolts doing over half the
   damage. Find why (bolt rate, damage, archer count, the field's cover) and tune so a normal run of The Rounds is
   winnable; report before/after numbers on both fields.
3. **Levels.** Report the hero's level at 6:00 when following the grounds vs standing at the start, on all three
   Hold fields (expected about 15 to 18 when following). Flag if it runs past that.
Proof: a full Hold run on Cold Harrow, Gallows Heath and Vesper Abbey (timeline log of every ground lit/done with
times, the hero's distance travelled, level at 6:00), shots of each ground lit and the gate opening with the Lord on
the road, third person and high view.

## UI
Shoot the `-uirounds` proof on Core A's real data: the opening line, the edge marker with label and metres, the
"done" and "lit" lines, the gate lines, the ignored lines, on all three fields. Check the text is plain and readable
over the battle.

## VFX
Check the gold ring, beam, gate light and gate opening on the real gates and slots in Core A's runs; fix anything off
(height, scale, colour reading as grey or as red/magenta).

## The lead checks
Every proof in player-build shots, then the final build (`GMCoreBuild.PlayerR32Final`) and a smoke test from Build/.
