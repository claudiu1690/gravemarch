# Round 31 spec: The Rounds (Holds, option A; owner's pick 2026-11-24)

Pass 2 of `r31_hold_options.md`. Lanes: **Core A** (rules), **Core C** (gates, slots), **UI**, **VFX**. Every number is
a starting value to tune. `-norounds` restores round 30's Hold. Marches, Arenas and the Pale Keep do not change.

**The rule in one line:** a Hold always has one main lit ground far from the hero; finishing it lights the next at
once; the clock lights it anyway if the player is slow; at 6:00 the Lord comes in by the gate.

## 1. Order and rules (Core A)

| # | Ground | Lights at the latest | Done when | Pays (as today) |
|---|---|---|---|---|
| 1 | Shrine 1 | 0:00 | 25 kills inside its 6 m ring within 45 s (30 at depth 3+). The 45 s starts when the hero first steps in | free card |
| 2 | Captain's post | 1:00 | the captain dies | flask refill |
| 3 | Reliquary | 2:00 | its elite dies and the chest is opened | gear piece, 150 XP |
| 4 | The Warden | 3:00 | the Warden dies | chest: free card, full flask |
| 5 | Altar | when the Warden dies | a pact is taken, or the hero leaves its ring after standing on it | pact |
| 6 | Shrine 2, the late elites on it | 4:30 | the shrine's kills are made (elites count) | free card |
| 7 | Extra shrine (only if 6 is done before 5:00) | — | as shrine 1 | free card |
| — | The gate | 5:30 | see section 4 | |

- **Early:** 2 s after a ground is done, the next lights, whatever the clock says.
- **Late:** at its latest time a ground lights even if an older one is unfinished. The **oldest unfinished ground is
  the main one** (large marker, light column); newer lit grounds get a small marker only.
- **Never lost:** an unfinished shrine, the Reliquary and the altar stay lit until 5:45, then go dark. A shrine
  failed on its 45 s goes dark for 10 s, then can be tried again.
- **The pull:** kills within 12 m of the main ground pay **+25% XP**. The ring spawn round the hero is unchanged, so
  enemies never stop and fps cost is nil.
- Grounds not yet lit are **not shown** (no dark shrine rings, no early Reliquary arrow). Urns stay as today.
- Unchanged: the Garrison at 2:30, the second captain at 3:45 (depth 4+, walks in), the Reaping 5:00–6:00, the
  guard call, Act III XP, the enrage.

## 2. Slots (Core A reads, Core C places)

- Each Hold field has **8 `placeSlots`**, at least 18 m apart, at least 8 m inside the edge, one of them tagged
  `middle` (on the road's midpoint, or the field's centre where there is no road).
- Seed: province + battlefield (the seed that picks the start corner).
- Ground 1: of the slots 25 m or more from the start corner, take the two farthest; the seed picks one.
- Each next ground: of the free slots, take the two farthest from **the previous ground's slot**; the seed picks
  one. At least 20 m; if none qualifies, take the farthest.
- The Warden always takes `middle` (reserved from the start). The altar takes the farthest free slot from `middle`.
- FieldPlaces lays out shrines, the Reliquary and the altar from these slots on every Hold field (today it uses
  the start marker). Urn layout rule unchanged, measured from the start corner.
- Run speed is 4.8 m/s (r21 measure): 25–45 m between grounds is 5–10 s of running.

## 3. Standing enemies and ignored grounds (Core A)

- **The captain** stands at his post with 6 plain guards. **The Warden** stands on `middle` with his 12 guards.
  **The late elites** (1 at depth 1, 2 from depth 2) stand on shrine 2's ring. All use the Reliquary's stand-still
  rule and are reserved from the crowd cap while they stand.
- They face the hero, play idle, keep the red glow, and are spawned only when their ground lights.
- **They wake** when the hero is within 9 m or any of them is hit. Awake, they fight exactly as today.
- The Warden's "crowd target x0.6" rule starts when he wakes, not when he appears.
- **Ignored:** a standing captain or Warden not woken within **45 s** of lighting leaves his post and walks to the
  hero with his guards, as in round 30. The late elites walk at **5:15** at the latest. So standing still gives round
  30's battle minus the +25% XP; the battle never stalls and no reward is removed.
- An ignored Warden still wakes the altar when he dies, wherever that is.

## 4. Gates, the Lord, Holds without a Lord

**Gate pieces (Core C).** Two gates per field, `gateA` and `gateB` markers facing in. Each is a barred double gate
or a heavy barricade from owned Synty packs (Dark Fantasy, Dark Fortress, Dungeon Realms), 2.5–3.5 m high, closed,
with a collider on the field's edge line and the camera fade the edge trees use. One gate must be able to open
(swing or lift, 2 s). List the prefabs used in the state note. No red, no magenta on them.

| Field | Gates |
|---|---|
| Gallows Heath | where the cart track meets the dry-stone wall, at the SW and NE cut corners. The broken cart stays on the track |
| Cold Harrow | **check first:** if the ground has a painted path, gates at its two ends. If it has none, a lych-gate in the south wall near (0,-30) and one in the north wall, and paint a worn path between them through `middle` |
| Vesper Abbey | two barricades with a gate across the pilgrim road, between the rails, on the circle's line either side of the centre (about 35 m each way; confirm the circle's radius). The road beyond is seen but barred |
| Blackfen, Cinderwick, Rimewatch | none: they are March roads. The province named Blackfen is fought on Gallows Heath. A later Hold re-dress (Tarfen) follows Vesper Abbey's rule |

A start corner may sit beside a gate; that gate stays shut all battle.

**The gate ground (Core A).** At **5:30** the gate farthest from the hero becomes the main lit ground. It opens at
**5:50**.
- **Lord province:** the Lord walks in at 6:00 and comes down the road to the hero; the duel is as today.
- **Elite and Treasure provinces:** from 5:45 to 6:00 the horde's spawns come through the open gate instead of the
  ring; the battle ends as today.

## 5. Texts, word for word (UI)

- Opening line, Lord province: **"Hold the field until the Lord comes. Fight at the lit ground."**
- Opening line, other Holds: **"Hold the field for six minutes. Fight at the lit ground."**
- Province card, Hold: **"Hold: fight at the lit ground. Finish it and the next one lights."**
- Edge marker: kind, then metres. **"Shrine, 31 m"**, **"Captain, 28 m"**, **"Reliquary, 40 m"**, **"Warden, 22 m"**,
  **"Altar, 18 m"**, **"The gate, 35 m"**. The main marker is large with its icon; others small, same words.
- When a ground lights (one line, 3 s):
  - shrine 1: **"A shrine is lit. Kill 25 inside its ring."** (30 at depth 3+)
  - captain: **"The captain holds his post. Kill him."**
  - Reliquary: **"The Reliquary is guarded. Kill the elite to open the chest."**
  - Warden: **"The Warden holds the middle of the field. Kill him."**
  - altar: **"The altar is awake. Stand on it to choose a pact, or leave it."**
  - shrine 2: **"The last shrine is lit. Its guards stand on it."**
  - extra shrine: **"One more shrine is lit."**
  - gate, Lord: **"The gate opens soon. Meet the Lord there."** then at 5:50 **"The gate is open. The Lord is coming."**
  - gate, other: **"The gate opens soon."** then at 5:45 **"The gate is open. The last of them come through."**
- Ignored: **"The captain comes for you."** / **"The Warden comes for you."** / **"The elites come for you."**
- Shrine failed: **"The shrine went dark. Try again."**
- Near the main ground, beside the XP bar: **"Lit ground: +25% XP"**.
- End screen: **"Grounds 6 / 7"** (the extra shrine makes 7 / 7; without it the total is 6).
- Existing reward lines ("+1 flask", pact names, the altar plate) stay.

Contract (Core A adds, tells UI): `GameState.Grounds` (kind, pos, metres, main, state), `GroundsDone`,
`GroundsTotal`, `NearLitGround`; `GameEvents.GroundLit(kind, text)`. The event bar keeps the clock.

## 6. The lit ground (VFX)

- `ground_lit`: a pale-gold ring on the ground (6 m; 9 m for the captain, Warden and Reliquary) and a soft, thin
  column of light about 12 m high, seen from across the field in the high view and in third person.
- Colour: pale gold, about HDR (1.0, 0.85, 0.45). Never red, never magenta, not the Pale Court's grave green.
  On Gallows Heath it must read against the amber sunset and the lanterns: if it does not, go whiter, not brighter.
- The main ground has ring and column; other lit grounds the ring only. `ground_done`: the column sinks, 0.6 s.
- `gate_lit` (the same gold on the gateposts) and `gate_open` (dust, 2 s).
- The altar's red light and red ring become pale gold (red is for elites and bosses).
- Cheap: no more than 20 particles alive per ground.

## 7. Acceptance, all in the player build

**Core A** (`-startcorner`, seeds; Cold Harrow, Gallows Heath, Vesper Abbey; one Cinder Hold):
- a field overview per start corner with the seeded order drawn 1 to 7 (9 pictures);
- a timeline log of a rounds bot (follows the main ground) and a stand-still bot: when each ground lit and was done;
- the stand-still run shows the captain and the Warden walking in at 45 s; both bots win; rounds bot level 15–18,
  stand-still 12–14; 60 fps average, 50 at the 1% low;
- shots: the captain standing at his post; the Warden on `middle` with guards; elites on shrine 2; the Lord in
  the open gate; a Treasure Hold's last surge coming through the gate.

**Core C:** each field's two gates in the high view and in third person from inside; the hero pushed against each
gate (held, nothing clips, camera not blocked); 8 slots drawn on each field; Cold Harrow's answer (path found, or
path painted) before and after; Vesper Abbey's road barred at both ends from the centre.

**UI:** the opening line (both); the main marker "Shrine, 31 m" with a small second marker; every lighting line
once; "The captain comes for you."; "Lit ground: +25% XP"; the end screen with "Grounds 6 / 7"; the Hold province card.

**VFX:** `ground_lit` at minute 1 on all three fields, high view and third person, Pale and Cinder; beside a red
captain and beside an enraged enemy in one shot (three clearly different colours); the gold altar; the gate lit
and opening.

**Lead:** one full Hold played by hand on each field from the player build, shots at 0:10, 1:30, 3:00, 4:45, 6:00.

## 8. Not known, check before building
- Whether Cold Harrow's ground has a path (decides its gates).
- Vesper Abbey's circle radius (decides the gate distance).
- Whether the captain has an escort today (this spec gives him 6 guards).
- Which field the owner played for note 10.

## Lead's note (2026-11-24): owner correction
The owner says the road did lead somewhere; it was "pointless", not a dead end. Build the gates so the road still
reads as leading out of the field (the far gate is where the Lord comes from), and make the road the way between
grounds. Do not make it look walled off or fake.
