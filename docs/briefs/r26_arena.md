# Round 26 (step 5, round 2): the Arena (lead, 2026-11-23)

The owner said "Start the Arena". Design source: `docs/briefs/r23_step5_spec.md` **section 3** (rules, wave table,
Wagers, courtyard) and section 4 (where the 3 Arenas sit). Read section 3 in full; this page says who does what.
The owner will play **Harrowmark's 3 Arenas** in the player build.

## Standing rules (unchanged)
- Every owner-visible item is proven in a **player build** (`Builds/Player_r26_<lane>`), with shots or clips of the
  real situation that you check yourself, listed in `docs/<lane>_state_r26.md`. Editor renders are not proof.
- Only Core A writes `Build/`, through `GMCoreBuild` (mirror to `Build_previous/` first; stop if Gravemarch.exe runs
  from either folder). Round 25 is in `Build/` now.
- Owned art and animation only. Plain in-game text, no rank teasers, every picker labelled. Red stays for elites,
  captains and bosses. The word "Host" never appears in new player text; say "demons" / "the dead".
- Tell the owning lane when you touch shared code (CameraRig = Core B, HUD/pickers = UI, Battle/Horde = Core A).
- If a test build is refused by the session's permission check, stop and tell the lead; don't route around it.

## Core C (World): Keep Terrace
- New battlefield scene **Keep Terrace**, moonlit, from Dark Fortress and Dungeon Realms (owned Synty packs only).
- A raised terrace about 45 m across, open sky. Edge: a drop with a knee-high broken parapet and an unseen barrier
  that sits **exactly** at the parapet (round 25 lesson: what blocks must match what the player sees; no bare
  invisible wall beyond the visible edge). Four stairs 8 m wide where waves come up. Graves or rifts in the paving.
- **Camera rule:** inside the fight area nothing taller than 1 m; outside it, no piece taller than its distance
  from the edge, up to 15 m out; beyond 15 m any height. Check it by turning the camera 360° at every zoom.
- Saturated moonlight, never grey (owner rule). Show it next to Cold Harrow for colour.
- Give Core A: the 4 stair spawn points, the far-side Archer spots, grave/rift points, the hero start.
- Proof: high view of the whole terrace; one close third-person shot facing each of the four sides with no geometry
  between camera and hero; an edge run on each side showing the hero stopped at the parapet.

## Core A: the Gauntlet (both factions)
- Arena battle type exactly as spec section 3: no clock, 20 waves from the table (Pale and Cinder stand-ins as in
  brackets; tell the lead where a stand-in doesn't exist), next wave 5 s after the last dies or 45 s after the last
  started; waves 16 to 18 two seconds apart with no break.
- **No card during a wave.** Levels earned are banked and paid in the break, one picker after another; the 5 s
  starts after the last pick. XP as section 3 (level 15 or 16 at wave 20).
- **Wagers** after waves 5, 10 and 15, before the cards: two curses from the table plus "No wager"; at most three;
  rarity stops at Ancient; dying loses the wagered loot. Reward: Domain points, the Champion's piece, wager loot.
- Champion at wave 20: the Pale Champion / the Tyrant for Cinder. Use existing bosses and elites only.
- Harrowmark gets **3 Arena provinces, kind Elite**, about a third in, two thirds in, and next to the boss
  (spec section 4). Keep the first three provinces from Gallowgate as two Holds and a March. Write down which three.
- Publish on the contract (additive, tell UI): `GameState.BattleKind` = "Arena", `ArenaWave`, `ArenaWaves` (20),
  `ArenaBreak` (bool), `ArenaBreakLeft` (s), `ArenaQueuedPicks`, and a Wager offer/choice event.
- Autotest: one Pale and one Cinder Arena won (log wave times, level per wave, fps); one with three wagers taken;
  one death after a wager (loot lost); one March and one Hold unchanged.
- After all lanes report: the final build into `Build/`.

## UI
- HUD in an Arena: "Wave 7 of 20" in place of the clock; a break countdown; nothing about a clock.
- Picker in the break: queued pickers one after another, with "2 more cards" shown plainly while more are queued.
- The **Wager** picker: titled "Wager", two curse cards with the exact texts from the table, and "No wager".
- Province card: "Arena · Elite" and "Arena: 20 waves, no clock. Cards are dealt between waves."
- Proof: player shots of wave 1, a break with two cards queued, the Wager picker, wave 20 HUD, the province card.

## Core B (camera)
- Check the camera on Keep Terrace at every zoom with free turning; nothing may cut between camera and hero. If
  something does, tell Core C which piece. No camera changes unless one is needed.

## VFX
- Wave start: a short readable cue at the stairs where the wave comes up (not red). Active wagers shown as a small
  mark near the HUD that UI places; one plain look per curse. Proof in the player.

## The lead checks before the owner sees it
Waves 1, 10 and 20 in the high view; the four third-person sides; a break with two cards queued; the Wager picker;
a Cinder Arena; a full Pale Arena played to the Champion; a March and a Hold unchanged.
