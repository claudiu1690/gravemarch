# Round 23 (step 5, round 1): March comes back (lead, 2026-11-22)

Design source: `docs/briefs/r23_step5_spec.md` sections 0 and 2, and round 1 of its build table. Read those two
sections; this page says who does what. The owner said "ok start round 1".

## Standing rules (unchanged)
- Every owner-visible item is proven in a **player build** (`Builds/Player_r23_<lane>`), with shots or clips of the
  real situation, and listed in your state note `docs/<lane>_state_r23.md`. Editor renders and "compiles clean" are
  not proof. Check the screens next to your change as well.
- Only Core A writes `Build/`, and only through `GMCoreBuild` (it mirrors `Build/` into `Build_previous/` first and
  stops if Gravemarch.exe runs from either folder).
- Owned art and animation only. Plain in-game text. Red stays for elites, captains and bosses. No word "Host" in any
  text the player reads that you add (the faction name question is open with the owner; don't rename anything).
- If you change shared code (hooks, grips, layouts, the contract), tell the owning lane so it re-checks its feature.

## Order
1. **VFX first: the enrage render sheet** (spec section 0). Three candidates: spectral teal (0.05, 1.0, 0.72),
   witchfire magenta (1.0, 0.15, 0.62), sulphur yellow (1.0, 0.92, 0.15), HDR about 2.5. Each on an armoured
   skeleton and on a Thrall, enraged, next to a grave tell, a rift, a red-glowing captain, and a Frost and a Hex
   effect, in the high view and in third person. Also one tile of each next to the conquest map's Pale Court line
   (#58E0A0). Send the sheet to the lead as soon as it exists; the owner picks before the glow ships. Until then
   the colour is one constant (`EnrageColour`), default teal.
2. Everyone else starts at once.

## Core A (combat, Battle, Horde, final build)
- **March on again** (spec section 2), on the three roads Blackfen, Cinderwick and Rimewatch. Vesper Abbey stays a
  Hold, fought as today. Harrowmark gets **6 Marches: 2 Lord and 4 Treasure provinces** on those roads; pick them so
  the first three provinces from Gallowgate are two Holds and one March. Set it where the anchors' battle type comes
  from (World's `ConquestBuilder` data or `Campaign`), and write down which six you chose.
- Rules exactly as spec section 2: three rune walls at 55 / 110 / 165 m (40-strong ambush, opens at 34 dead); the
  site at 220 m (captain + necromancer; Cinder: Ember Captain + Ash Witch); on a Lord province the Lord stands in for
  the captain and the duel is at the site; on Treasure the vault is behind the site guards.
- **XP only from enemies ahead**, a fixed budget (full clear about level 14, a rush about level 10); the dead raised
  at the site give none; enemies ahead scale with distance, not time. **Remove the 20-seconds-standing rule.**
- **The Pursuit:** from 0:30, the province's faction spawns 28 m behind the hero, off screen; no XP, no loot; 4 alive,
  +3 every 30 s, cap 36, speed 0.9 of the hero. **Enrage at 6:00:** speed 1.15, damage x1.5, +6 every 30 s, cap 60;
  from 8:00 damage x1.25 every 30 s. Ends at the site or in death.
- **Field places in a March:** off (no shrines, Reliquary or altar on the road) for this round. The lead will tell
  the owner; ask Core C only if you need its code switched.
- Publish on the contract (additive, tell UI): `GameState.BattleKind` = "March"; `Objective01` = road progress;
  new `MarchWalls01` (the three wall positions 0-1), `MarchWallsOpen` (bools), `PursuitEnraged`, and a
  `GameEvents.Banner` call at 5:00 (small) and 6:00 (big) with the texts below.
- Texts: 5:00 "The dead are gathering behind you." / "The demons are gathering behind you."; 6:00 "THE DEAD CLOSE
  IN!" / "THE DEMONS CLOSE IN!"
- Autotest: one Pale and one Cinder March won, one where the bot stalls on the road until enrage (it should die or
  be pushed, never farm: log XP from pursuers = 0), and one Hold unchanged. Report level at the end, time, fps.
- After all lanes report: the final build into `Build/`.

## Core B (camera)
- **Owner fix:** when fully zoomed out, the mouse turns the camera the same way as in third person (aiming then
  works as in third person). Q/E still turn it from half zoom up. Check the zoom steps between, so nothing jumps.
- Proof: a clip in the player, fully zoomed out, turning with the mouse while fighting, and then Q/E.

## VFX
- The render sheet above, first.
- **Pursuit look:** a faint ground wisp in `EnrageColour` at 30% on every pursuer from the start; at enrage, the full
  glow on the weapon and a body rim. It must read differently from the red captain glow at a glance.
- **Owner fix:** in close third person the slash effects sit too high. Seat them at the blade's real height in
  every zoom, for all four weapon types, without breaking the high view (re-check it there).
- Proof: player shots of pursuers at 1:00 and enraged next to a red captain (Pale and Cinder); slashes in close
  third person and in the high view for sword, axe, mace and greatsword.

## UI
- **Road bar** for Marches (spec section 2): a slim bar with the three walls and the site, filled by `Objective01`,
  walls marked open or closed. No clock in a March.
- **The two banners** (5:00 small, 6:00 big) in our existing banner style.
- **Province cards** name the battle type and kind, for example "March · Treasure", and a March card says:
  "March: fight up the road to the site. XP comes only from what stands ahead. What follows you gives nothing."
- Proof: player shots of the road bar at the start, after wall 1, at the site; both banners; a March and a Hold
  province card on the conquest map.

## The lead checks before the owner sees it
Every proof shot named above, in the player, plus a full March played start to site on each faction.
