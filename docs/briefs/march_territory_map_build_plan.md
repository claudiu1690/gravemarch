# March territory map: build plan (Opus, 2026-12-04)

**A plan only. No code, scene, asset or build was changed.** It turns the approved round-5 mockup
(`Assets/Gravemarch/World/Editor/MarchTerritoryMock.cs` → `World/Scenes/Mock_MarchTerritory.unity`, render
`Logs/territory_mock/territory_mock.png`) into the game's march map. Read with `march_territory_map.md`
(incl. "Owner direction"), `march_map_concepts.md` section 4, `iron_domain_removal.md` (Owner decisions) and
`docs/plan/plan.json` decisions 97-113, steps 9 and 12.

Where I give my own reasoning rather than something read in code or docs, it says **(inference)**.

## Owner decisions (2026-12-04), settled

1. **Break the line:** win any one territory and that whole line is yours.
2. **Three choices on lines 2, 4, 5 and 7**; two on lines 3, 6, 8; one on lines 1 and 9.
3. **Ordinary battles about 4 minutes** (3 is too short). Lord and Keep battle lengths are not set yet.
4. **Each fork's twist is a trade-off:** something harder for the player against something better for them
   (an enemy modifier and a player modifier together).
5. **The shuffle rules stay:** Lords on lines 3, 6 and 8; the Keep last; at least two demon battles; never the same
   field twice in a row.

---

## 1. What we have and what's missing

### 1.1 Fields in use today (`MarchRun.Route`)

15 named places load only 6 scenes. Everything else in `World/Scenes` is an old road scene.

| Scene | Arena today? | Places that load it today (Domain today) |
|---|---|---|
| Battle_ColdHarrow | yes | Cold Harrow (Bone), Mirewake Lord (Hex), Graven Hollow (Bone), Marrowgate (Hex) |
| Battle_GallowsHeath | yes | Gallows Heath (Blood), Brandholt Lord (Blood), Blackfen (Hex), Hollowfane Lord (Frost) |
| Battle_KeepTerrace | yes | Keep Terrace (Frost), Rimewatch (Frost), Pale Causeway Lord (Bone, or Malachar/Hex by the step-7 hack) |
| Battle_Scorchmoor | yes | Scorchmoor (Blood), Ironmaw (Bone) |
| Battle_CinderSeat | yes | The Cinder Seat Lord (Blood) |
| Battle_PaleKeep | yes (boss) | The Pale Keep |
| Battle_Blackfen, _Rimewatch, _VesperAbbey, _Cinderwick, _RedwaterFord, _RedwaterGate | **no: road scenes** | none |

**Can the six road scenes host an arena battle today?** Only as a stop-gap. Their `BattleMarkers` carry a
`route`, so `IsRoad` is true and `GM.cs` (around line 793) fights them as a **30 m circle round the hero's start**
with no edge spawns (the round-12 Hold fallback). Vesper Abbey and Cinderwick are 36 m wide between the rails
(`r40_clear_idea.md`). The arena wants a 60-66 m open field (`fieldRadius` 33), four stair/edge spawn mouths,
graves and a captain spot. `BattleSky`/`BattleFieldLighting` also special-case Blackfen, Rimewatch and both
Redwaters by scene name. **They all need conversion** (section 6, phase 3).

### 1.2 Domain per field under the new split (owner, 4 Dec; the mock's regions)

Undead hold **Bone** and **Frost** (mountain side), demons hold **Hex** and **Blood** (sea side). Each field
belongs to one faction and one region.

| Region (faction) | Fields | Arenas today | Territories on the map |
|---|---|---|---|
| Bone (undead), mountain side, lines 1-5 | Cold Harrow, Gallows Heath, Blackfen, Vesper Abbey | 2 | 6 (L1, L2 inland, L2 mid, L3 inland, L4 mid, L5 mid) |
| Frost (undead), mountain side, lines 4-8 | Keep Terrace, Rimewatch, Redwater Ford, Redwater Gate | 1 | 6 (L4, L5, L6, L7 inland, L7 mid, L8 inland) |
| Hex (demons), sea side, lines 2-4 | Cinderwick | **0** | 3 (L2, L3, L4 sea side) |
| Blood (demons), sea side, lines 5-8 | Scorchmoor, The Cinder Seat | 2 | 4 (L5, L6, L7, L8 sea side) |
| (goal) | The Pale Keep, line 9, fixed | 1 | 1 |

Consequences for today's names: Gallows Heath moves from Blood to Bone; Blackfen from Hex to Bone; Hollowfane
(a Frost Lord on Gallows Heath) cannot stay on a Bone field; Ironmaw (Bone on a demon field) must become
Blood; Hex stops being an undead Domain, so Ysolde and Malachar become demon Lords (body `LordHex`, Cinder
Host guard). Names are re-dealt per field anyway (section 2.3).

### 1.3 Gaps

| Gap | Size | Where it is solved |
|---|---|---|
| **Hex has no arena at all.** Its only field, Cinderwick, is a road scene. | blocking for a "real" Hex | Phase 3 (Cinderwick first); until then Hex borrows the demon arenas (2.4) |
| **Demons have only 3 fields** (Scorchmoor, Cinder Seat, Cinderwick); research says 5-6 per faction (step 12) | content, not this feature | Step 12. The map takes new fields as data (one row each) |
| **Frost has one arena** (Keep Terrace). Line 7 has two Frost territories, so they cannot differ | blocking for line 7 | Phase 3 (Rimewatch first); until then line 7 borrows a Bone field |
| **Snow: we own no snow ground or ice models.** Rimewatch's snow is our own painted ground; Keep Terrace is stone. | look | On the map: the Frost layer is our own paint on the hide (as in the mock), no asset needed. In battle: Frost = Keep Terrace stone + snow particles (owner: keep lands fold into Frost) and Rimewatch's painted snow once converted. No purchase. |
| Six Lord slots per run, all needed | ok | 8 Lord names exist, two per Domain (`Campaign.LordName`); bodies: `Lord`, `LordHex`, `LordBlood` |

---

## 2. The run model

### 2.1 Lines and how a run is dealt (plan step 9's shuffle)

The **layout is fixed** (one painted land, 20 territories, fixed regions, fixed borders). **The deal is per run**:
which field each territory gets (from its region's pool), its name, Lord, reward and twist.

| Line | Territories (inland → sea) | Choices | Kind |
|---|---|---|---|
| Camp | Gallowgate | 0 | yours |
| 1 | Bone | 1 | battle |
| 2 | Bone, Bone, Hex | 3 | battle |
| 3 | Bone, Hex | 2 | **Lord** |
| 4 | Frost, Bone, Hex | 3 | battle |
| 5 | Frost, Bone, Blood | 3 | battle |
| 6 | Frost, Blood | 2 | **Lord** |
| 7 | Frost, Frost, Blood | 3 | battle |
| 8 | Frost, Blood | 2 | **Lord** (the gates) |
| 9 | The Pale Keep | 1 | boss |

The dealer (new, `MarchDeal.Deal(seed, layout)`), in order:

| Step | Rule |
|---|---|
| 1. Fields | Each territory draws a field from its region's pool. **Hard:** no two territories in a line share a field; a field never leaves its faction. **Soft:** fewest repeats between neighbouring lines. |
| 2. Names | One unused name from the field's name list (brief section 3 table, plus the mock's new names: Hoarfell, Slag Steps, Soot Wharf, Ashfall Forge). |
| 3. Lords | Lines 3, 6, 8: each territory gets a Lord from its Domain's two names, no name twice in a run. Body by Domain as `Enemy.cs` does today. |
| 4. Rewards | As today's mix: Lords pay a Greater rune; two ordinary battles pay a Greater rune (one in lines 2-4, one in 5-7); the rest pay +3 of the territory's Domain. |
| 5. Twists | Owner decision 4: each fork's twist pairs an enemy modifier (harder) with a player modifier (better), saved as one entry per territory and shown on the plate's Twist row. The twist list itself is plan step 9's work, not this plan's; the map only needs the data slot and the row. |

**"Never the same field twice in a row"** (owner decision 5). Fields never leave their region, so a repeat can only
happen inside one region on two neighbouring lines. The strict rule (no field appears on two neighbouring lines, so
no path can repeat) needs, at the least: Bone 3 fields (line 1 one + line 2 two), Frost 3 (line 7 two + lines 6/8),
Hex 2, Blood 2. (inference: my own counting.)

| When | Arenas per region (Bone / Frost / Hex / Blood) | Rule the dealer can keep |
|---|---|---|
| Phase 2 (today's 5 arenas) | 2 / 1 / 0 / 2 | Only the weak form: **you are never forced** to fight the same field twice in a row (every line 2-8 shows at least two fields). The strict rule is impossible with these fields. |
| After phase 3 (all 6 converted) | 4 / 4 / 1 / 2 | **Strict**, with Hex alternating Cinderwick and a borrowed Blood field (the dealer keeps line 4's Hex field off line 5's Blood field). A second Hex field from step 12 ends that borrow. |

**"At least two demon battles"** (owner decision 5). Every line 2-8 has one demon territory on the sea side, so a run
always **offers** seven. Making the player **fight** two needs either demon-only lines or a forced pick: see
question 4.

### 2.2 Domain per territory
**The territory's region** (fixed by where it is on the land). Rewards, Lord name and `Province.domain` read it.
Today's `Node.Domain` stops being hand-set.

### 2.3 Which field loads
`Node.Scene` = the dealt field's scene, `Node.Faction` = the field's faction. A field table in data replaces the
hard-coded `Route`:

| Field key | Scene | Faction | Region pool | Arena |
|---|---|---|---|---|
| harrow | Battle_ColdHarrow | Pale Court | Bone | yes |
| gallows | Battle_GallowsHeath | Pale Court | Bone | yes |
| fen | Battle_Blackfen | Pale Court | Bone | phase 3 |
| vesper | Battle_VesperAbbey | Pale Court | Bone | phase 3 |
| terrace | Battle_KeepTerrace | Pale Court | Frost | yes |
| rime | Battle_Rimewatch | Pale Court | Frost | phase 3 |
| ford | Battle_RedwaterFord | Pale Court | Frost | phase 3 |
| gate | Battle_RedwaterGate | Pale Court (question 3) | Frost | phase 3 |
| cinderwick | Battle_Cinderwick | Cinder Host | Hex | phase 3 |
| scorch | Battle_Scorchmoor | Cinder Host | Blood | yes |
| cinder | Battle_CinderSeat | Cinder Host | Blood | yes |
| keep | Battle_PaleKeep | Pale Court | line 9 only | yes |

A field marked "not arena" is never dealt. Converting one in phase 3 is a one-word data change.

### 2.4 Borrowing until the fields exist (interim, phase 2 only)

| Shortfall | Borrow | Ends when |
|---|---|---|
| Hex has no arena | Hex territories draw from the Blood pool (Scorchmoor, Cinder Seat). Same faction, so the lock holds. No line has both Hex and Blood. | Cinderwick converted (and better, a second Hex field from step 12) |
| Line 7 needs two Frost fields | The second Frost territory on line 7 draws an undead Bone field | Rimewatch converted |

The map paints the **field that loads**, never the region's ideal look (concepts doc rule: a zone looks like the
scene that loads). So the borrowed territories look like Scorchmoor or Gallows Heath until phase 3.

### 2.5 "Break the line" in `MarchRun`
Already how `MarchRun` works: any option of the next step is open. What changes:

| Today | New |
|---|---|
| `static Node[][] Route`, 1/2/2/2/2/2/2/1/1 | `MarchRun.Lines` built from the run's deal, 1/3/2/3/3/2/3/2/1 |
| `NodeAt(step, side)` + the `AlternateGateLord` hack on step 8 | `NodeAt(line, slot)` reads the deal; line 8 is a real 2-way choice; hack deleted |
| `path[step]` = 0 or 1 | `path[step]` = slot 0-2 (same list, same meaning: what you fought) |
| Province id `Battle_<scene>_<step>` | `march_L<line>_S<slot>` (Lord claims still do not carry across runs) |

After a win on line N, **every** territory of line N becomes yours (fought = standard; others = held, darker, no
standard). Map states come only from `path` and `cleared`; nothing else is stored.

### 2.6 The Pale Keep
Line 9, fixed, always lit (castle + `WorldKit.Wightlight` beam). Not dealt. On a win the beam goes out and the gold
border closes round the castle; on a death the skull token stays on the territory where you fell.

### 2.7 Keeping the run at 25-35 minutes
The map adds **no battles** (still 9) and only a third option on four lines. Run length is set by the battles.

| Part | Budget | How it is checked |
|---|---|---|
| Ordinary battle (lines 1, 2, 4, 5, 7) | **about 4 min** (owner decision 3; 4 waves, `MarchRun.Waves`) | bot + owner runs |
| Lord battle (3, 6, 8) | **not set** (owner) | same |
| Pale Keep | **not set** (owner) | same |
| Map screen per step | ≤ 10 s look + ≤ 2 s scene load each way | new `mapSeconds` in the checkpoint |
| **Run** | 5 × 4 + ~1.5 map = 21.5 min before the three Lords and the Keep | `battleSeconds + mapSeconds` at the end of every run |

What that leaves for the open numbers: to stay at or under 35 minutes, the three Lord battles and the Keep share
about **13.5 minutes, roughly 3.4 minutes each**. At 4 minutes each the run is ~37.5; at 5 each, ~41.5.
(inference: my arithmetic; the benchmark page's band is 25-35.) The map cannot fix this; plan step 9's "measure and
aim for 25-35" item does. This plan only makes it measurable: both timers are saved and the win/death panel's log
line prints them.

---

## 3. The map scene

### 3.1 Builder: a new one, not a ConquestBuilder variant
`ConquestBuilder` (1,401 lines, variants A-D and W) shares only the table, candles and `WorldKit` helpers with the
mock. The mock already has its own land maths (`At`, `HalfWidth`, relief, coast, river), its own hide painter and
its own scatter. **Promote the mock** to `World/Editor/MarchLandBuilder.cs` and keep `Conquest_Harrowmark_Wide`
untouched (decision 97: conquest code kept).

| Output (all in `World/Generated/MarchLand/` unless said) | Baked at edit time | Per run |
|---|---|---|
| `World/Scenes/March_Harrowmark.unity`: table, candles, hide mesh, mountains (9 ranges, ~115 cliffs), sea, coast, boats, camp, Keep, beam, key/fill light, post profile, camera pose | yes | no |
| `MarchLandLayout.asset`: 20 territories (line, slot, region, centre, socket point), territory weight maps, line-coordinate map, territory id map for hover, scatter spots | yes | no |
| Hide base texture: leather, mountains, sea, river, rim, grain (no field colour) | yes | no |
| Ink layer: borders, gold hairlines, hatching, coast ink | yes | no |
| One field layer per field (the mock's `FieldColor` painted over the whole board) in a `Texture2DArray`, plus an emission array for lava fields | yes | no |
| `MarchLandHide.shader` (our own material; decision 101 is about pack assets) | yes | uniforms only |
| Field kit prefabs (`Kits/MarchKit_<field>.prefab`, LODs stripped as `OneLod` does) and stripped mini prefabs for scatter, Synty materials kept | yes | instantiated |
| Field → kit, scatter palette, light colour, name list | `MarchFields.asset` | read |

**Why layers and a shader, not a per-run repaint:** the mock paints 3072 x 2156 pixels on the CPU with heavy
noise, which is far too slow at a scene load (inference: not timed; the editor bake takes long enough to notice).
With a weight map per territory (20 weights in 5 RGBA textures at the mock's 768 x 539) the shader can blend
`Σ weight(territory) × fieldLayer[field(territory)]`. That gives the mock's soft blending for **any** deal. State
(fought, held, choice, ahead-in-haze, hover) is a 20-entry uniform array. The gold border round your land is the
contour of the baked line coordinate at `cleared + 0.5`, so it climbs with no new art.

### 3.2 Per-run dressing (`MarchLandDresser`, runtime)
On scene load: read the deal; set the shader arrays; instantiate each territory's kit prefab and one lamp in the
field's light colour; place scatter from the baked spots (each spot stores its two strongest territories and the
blend, so the prop follows the dealt field as the mock's `Scatter` does); then `StaticBatchingUtility.Combine` on
the dressing root. Lord standards (red) on Lord lines, your standards (dark) on fought territories, numbered sockets
on the current choices.

### 3.3 Performance

Measured in the mock scene: **1,224 mesh renderers, 36 lights (1 directional with soft shadows, 35 point without),
7 particle systems.** The PC renderer is Forward+ (`PC_Renderer.asset`, rendering mode 2), so 35 point lights do
not hit the per-object light limit.

| Item | Budget |
|---|---|
| Renderers | ≤ 1,300 (the mock's count plus standards and sockets) |
| After static batching | ≤ 400 batches, ≤ 120 SetPass calls (Frame Debugger, player dev build) |
| Shadows | one directional, soft, 2 cascades, shadow distance clipped to the board; scatter under 0.3 units tall casts none (the mock already turns it off for tombstones); point lights cast none |
| Hide mesh | the mock's 0.2-unit grid (~57k vertices, 6.4 MB asset) is fine; keep |
| Textures | base + ink at 3072 x 2156 BC7, field array at 2048 x 1437 BC7 (12 slices) + emission: **≤ 64 MB** with mips. The mock imports its hide uncompressed, which must change. If 2048 looks soft on lava cracks against the mock, crop each slice to its region. |
| Frame | ≤ 6 ms GPU at 1920 x 1080 on the owner's PC; nothing moves except mist, embers, beam |
| Load | map scene ≤ 2 s from Build/ (it loads 18 times a run) |

### 3.4 Camera
Fixed, the mock's pose (40° lens, 72° down, 50 units back). No drag, no wheel, no MY POSITION. At other aspect
ratios the lens widens so camp and Keep stay in frame; the table fills the edges. Checked at 1280 x 720,
1920 x 1080, 2560 x 1440, 2560 x 1080 and 1920 x 1200.

---

## 4. UI

| Part | Build | Notes |
|---|---|---|
| **Plates** | One per choice, bottom right on the sea, inland to sea order, `GMMenuStyle.Panel` with the Synty frame (owned INTERFACE Dark Fantasy art, as the mock). Rows: Place (strip in field colour), Enemy, Domain, Lord (Lord lines), If you win, Twist (only if any). | The mock's plates are 366 x 236. Three of those do not fit beside the land: **three plates at 300 wide** (x 976-1900 at 1080p), two or one right-aligned. Check no text overflow (rule). |
| **Sockets** | The numbered Synty ring socket on each choice territory and on its plate. | The mock used red trim on both because both were Lords. **Red only on Lord lines**; ordinary lines get the gold/iron trim. |
| **Header** | Top left, 300 x 76: "Line 6 of 9"; on the last step "Line 9 of 9: The Pale Keep". | No pips, no YOUR BUILD box. |
| **RUNES (G), SKILLS AND STATS (Tab)** | Under the header, 300 x 50, the existing textured buttons; they call today's `OpenRunes()` / `OpenBuild(0)`. | Same keys as today. |
| **Keyboard** | 1 / 2 / 3 pick (today only 1 and 2); left/right arrows and d-pad move focus across up to 3; Enter confirms the focused one; Esc pause. Space (was "look at next step") goes. | `-marchroute` test argument grows from 6 characters of 0/1 to 7 of 0/1/2 (lines 2-8). |
| **Mouse hover** | Raycast to the hide → UV → baked territory id map → territory. Hovering a territory or its plate lifts both (plate moves up, territory brightens through the shader hover uniform), and one line under the plate: "Frost goes from 2 to 5" (`GMMapWords.Unlocks`). Click either to pick. | Held and ahead territories: hover names them and what they would have paid (brief). |
| **Domain words** | "Bone", "Frost", "Hex", "Blood" inked lightly on the land, as in the mock. | Fixed text placed by the builder. |

**What goes from today's `GMMarchMap` (1,836 lines):** the cards (440 x 432), `LayoutRoad`, `MarchRoad`,
`MarchLanternFog`, `MarchHideVignette`, pan/zoom/`MapPan`, MY POSITION, the opening glide from the Keep, the header
with nine pips, `BuildPlate`, `Backdrop()` that borrows `Conquest_Harrowmark_Wide` and paints `MarchHide.jpg` over it,
the `MarchHide` and `MarchFields` resources, and the card/road audits (`AuditCardsFit`, `AuditDottedRoadEndpoints`, ...).

**What stays:** the page and fades (`FadeOut`, `Reveal`), `ShowTaken`, `ShowResult` (death and win panel), the
sandbox `ShowMenu`, `RewardLine`, `OpenRunes`/`OpenBuild`. New file `GMMarchLandUI.cs` for the route screen; the old
route code is **deleted in phase 2 before the owner sees it** (owner rule: the sandbox shows current work only).
`GM.MarchRoadScene` changes from `Conquest_Harrowmark_Wide` to `March_Harrowmark`.

New audits replace the old: every plate inside the frame and off the land, sockets on their territories, no text
overflow, territory hover hits the right id at 10 sample points.

---

## 5. Saves

| | v5 (today) | v6 |
|---|---|---|
| `Campaign.SaveVersion` | 5 | 6 |
| `MarchRun.Checkpoint` | path, cleared, bankedPicks, rosters, hp, battleSeconds, finished | + `deal` (20 entries: line, slot, field key, Domain, faction, name, Lord, reward, points, twist), `dealSeed`, `layoutVersion`, `mapSeconds` |
| `Valid()` | `path[step] < Route[step].Length` | `path[line] <` that line's count in the deal; deal matches the layout |

The deal is saved **in full**, not just its seed, so a later change to the dealer never changes a run in progress.
If `layoutVersion` differs from the build's layout, the run is closed (as below).

**Old saves.** Today `ArchiveOldSaves` moves any save with a version below `SaveVersion` aside. With v6 that would
archive the owner's v5 file, and with it `lordWins` and `knightLookIndex` (his look unlocks) and his runes. So:

| Case | Handling |
|---|---|
| v5, no march or march finished | Read it, keep everything, write v6 at the next save |
| v5, march in progress | Keep hero, look, Lord wins, runes; close the run (Continue hidden, New Game starts a dealt run). Question 1. |
| Hero slot files (`gravemarch_save.knight.json`, `.sorcerer.json`) | Same rules |
| Before the first v6 write | Copy the v5 file once to `<name>.v5_backup` (so playing Build_previous later cannot silently lose the look unlocks: a v5 build ignores a v6 file and would overwrite it on New Game) |
| `ArchiveOldSaves` | Threshold stays at "below 5"; v5 is migrated, never archived |

**Testing never touches the owner's save** (`%USERPROFILE%/AppData/LocalLow/.../gravemarch_save*.json`):

- Player test runs: always `-savedir Builds/testsave_march_land/<case>`. The sandbox exe already saves under
  `SandboxArena.SaveFolder`; editor tests set `Campaign.SavePathOverride`.
- v5 fixtures are made by running **today's Build/** with `-savedir` (a real v5 file: mid-march, finished march,
  Lord wins 2, Sorcerer slot), never by copying the owner's file.
- Each proof script records the size and modified time of the LocalLow save files before and after the run and
  fails if they changed.

---

## 6. Phases

Hours are agent hours (inference: my estimates). Builder per the current rules: Opus agents until Sunday
6 Dec morning, then Codex (gpt-6.2-astra) for code, Opus if Codex hits a limit; Fable for look reviews.

### Phase 1: the editor still (≈ 10-14 h)

Builder, layout asset, layered hide, shader, kits and scatter as data, `March_Harrowmark.unity`. Editor only:
no runtime wiring, no build-settings change.

| Definition of done | Check |
|---|---|
| The builder renders the **mock's own deal** (line 6, Rimewatch vs Cinder Seat) through the shader | Side-by-side with `territory_mock.png`: same land, borders, regions, relief, props, light; I compare full-res crops of camp, line 3 border, line 6 choices, Keep, plates |
| Two more seeds render without seams, holes or quilting | 2 extra stills, different deals, incl. one with the phase-2 borrowing |
| Counts | renderers ≤ 1,300, lights 36 ± 5, texture memory ≤ 64 MB (log lines) |
| The mock script, mock scene and `Generated/MockTerritory/` are deleted; `territory_mock.png` stays as the reference until phase 4 | file list |

**Owner check:** the three stills, side by side with the mock (the "quilt" risk is judged here).

### Phase 2: a playable map driving MarchRun (≈ 22-30 h)

Field table and dealer; `MarchRun.Lines`/`NodeAt`; save v6 + migration + backup; `MarchLandDresser`; shader state
(fought, held, choice, haze, hover, gold border, skull); `GMMarchLandUI` (plates, sockets, header, buttons, keys,
hover); `GM` wiring; old route code, `MarchHide`/`MarchFields` and the conquest-scene borrowing deleted;
`-marchroute` and the bot (`AutoPilotPlayerMarch`) on 3-way lines; new audits; build-settings scene list.

| Definition of done | Check |
|---|---|
| Bot plays all 9 lines on 5 seeds, every slot of every line at least once, 0 errors | `[March]` log lines; one route per seed through the sea side and one through the mountain side |
| The map shows the right state after each battle | player screenshots at lines 1, 2, 3, 6, 8, 9, a win and a death; I check every one at full resolution |
| Saves | v5 fixtures (mid-march, finished, slot files) load as section 5 says; quit and Continue mid-run returns to the same deal; LocalLow files unchanged |
| Input | 1/2/3, arrows, d-pad, Enter, mouse hover and click, G, Tab, Esc on lines with 1, 2 and 3 choices |
| Frame and load | ≤ 6 ms GPU, map load ≤ 2 s (player dev build, Profiler) |
| UI | no text overflow, plates off the land at 1280 x 720 and 2560 x 1440 |

**Midpoint player build here** (the owner sandbox exe, opening straight on the march map with `-march`).
**Owner check:** he plays a few lines in the sandbox exe. Borrowed fields (Hex on Scorchmoor/Cinder Seat, line 7's
second Frost on a Bone field) are named in the note that goes with it.

### Phase 3: the 6 extra fields as arenas (≈ 24-36 h; 4-6 h each)

Order: **Rimewatch** (ends the Frost borrow), **Cinderwick** (gives Hex a field), then Blackfen, Vesper Abbey,
Redwater Ford, Redwater Gate. Per field: open a 60-66 m playable disc (Rimewatch: widen our painted snow ground;
the others: their own ground), new `BattleMarkers` without a `route` (so `IsRoad` is false: centre, radius 33,
edge spawns, graves, hero start, captain spot), nav grid, check the `BattleSky`/`BattleFieldLighting` name cases,
Synty materials kept as shipped, then flip the field's `arena` flag.

| Definition of done (per field) | Check |
|---|---|
| Bot: 3 ordinary battles + 1 Lord battle, 0 errors, enemies reach the hero from all four mouths, no one stuck | `[Arena]` log: 4 stairs, archer spots, peak alive near the crowd cap |
| Looks like its map territory, no grey, no stripped materials | editor play-mode shots for me; the owner sees it in the final build |

**Owner check:** one look pass per field in the final build (or a sandbox exe after Rimewatch + Cinderwick if he
wants to see them earlier; that would be an extra build, his call).

### Phase 4: polish and the end build (≈ 10-14 h)

The win sequence (next line's colours come up 0.6 s, gold border climbs 0.8 s, standard drops; any key skips), mist
on lines ahead, beam out on a Keep win, skull on a death, sounds on hover/pick (existing UI events), aspect checks,
perf pass, ultrawide framing, docs and plan update, then `territory_mock.png` deleted.

| Definition of done | Check |
|---|---|
| A full owner-style run in the player: 9 lines, ≥ 2 Lords, the Keep | screenshots at every line + the result panel; run time logged |
| A 30-minute soak on the map and back (memory steady) | Profiler memory before/after |
| Material audit, UI render check, input test (memory: verify in the player) | as phase 2 |

**End player build**: `Build/` mirrored to `Build_previous/` first. **Owner check:** he plays a full run.

**Total ≈ 66-94 agent hours.**

---

## 7. Workflow constraints

### 7.1 The hero_select lane (E:/Projects/Gravemarch_lanes/hero_select)

It is a full copy on `round37` with uncommitted work. Overlap, from a diff against this folder:

| File | hero_select changes | This work changes | Clash |
|---|---|---|---|
| `March/MarchRun.cs` | `StartMarch(..., lookIndex, mockWins)`, `ChooseLook` | `Route` → deal, `NodeAt`, `StartMarch` deals a run, `Checkpoint` | **yes**, same method |
| `GM.cs` | `StartNewGame` → Muster Hall, `BeginHero`, hero slots, `GM_HALL_SANDBOX` save folder | `MarchRoadScene`, map flow | yes, light |
| `Campaign.cs` | `LordWins`, `ChooseLook`, `MockLordWins`, slot loading | `SaveVersion` 6, `ReadCheckpoint`, migration | **yes**, save code |
| `Editor/GMCoreBuild.cs`, `GMSandboxBuild.cs` | scene list, sandbox defines | add `March_Harrowmark` to the scene list | yes |
| `AutoPilotPlayerMarch.cs`, `GMMapShots.cs`, `GMUIRoot.cs`, `plan.json` | changed | changed | yes |
| `GMMarchMap.cs` | not changed | rewritten | no |

**Recommendation:**
- **Phase 1 goes into main now.** It adds only new files (builder, layout data, shader, generated assets, one new
  scene) and touches none of the files above. No build.
- **Phases 2-4 wait** until the hero-select lane is approved, merged into main and deleted. Then cut **one** new
  lane (`E:/Projects/Gravemarch_lanes/march_land`) from main. Not into the hero_select lane: it would mix two owner
  reviews into one merge and both rewrite `StartMarch` and the save.
- Merge the march lane into main and delete it when the owner approves the end build (finish = merge + build).

### 7.2 Builds, proof shots
- Player builds **only twice**: the midpoint (end of phase 2, sandbox exe) and the end (phase 4, `Build/`, after
  mirroring to `Build_previous/`). Between them: compile + quick editor tests per change.
- Every owner-visible change is checked by me in **player-build screenshots** at full resolution before he sees it.
- Proof shots go to `Logs/march_land_proof/`; deleted once checked (and the owner's reviewed shots once he has seen
  them). Never committed. Test save folders under `Builds/testsave_march_land/` are deleted at the end.
- Nothing is committed unless the owner asks.

---

## 8. Risks and owner questions

| Risk | Answer |
|---|---|
| With 5 arenas the map shows only 5 looks until phase 3, poorer than the mock's 12 | Expected; stated with the midpoint build. Phase 3 order puts Rimewatch and Cinderwick first. |
| The shader blend does not match the mock | Phase 1 is judged against the mock render before anything is wired |
| Save migration loses look unlocks | v5 read path + one-time backup + fixtures from today's build |
| Lane clash on `StartMarch` and the save | Phase 2 starts only after hero-select merges |
| Run too long: with 4-min ordinary battles, Lords and the Keep must average ~3.4 min for a 35-min run | Not a map problem; the timers make it measurable for step 9, where the Lord and Keep lengths get set |
| Strict "never the same field twice" cannot hold in phase 2 | Weak form until phase 3 (section 2.1), stated with the midpoint build |
| Hex Lords (Ysolde, Malachar) change side to the demons | Follows from "Hex: demons"; their bodies (`LordHex`) exist; only the guard changes |

**Questions for the owner**
1. A march in progress in your current save: **end it** and keep your looks, Lord wins and runes (my pick), or
   keep it playable on the old road (more work, a second route kept alive)?
2. Until Rimewatch and Cinderwick are arenas, may the sandbox map **borrow** fields (Hex fights on Scorchmoor /
   Cinder Seat; line 7's second Frost on a Bone field) (my pick), or should the sandbox wait for those two?
3. Redwater Gate (siege camp): the debug panel lists it as a **demon** field, the mock puts it in **Frost (undead)**.
   Which faction owns it?
4. "At least two demon battles": is it enough that every run **offers** a demon territory on every line from 2 to 8
   (it always does; my pick, no forcing), or must the player **fight** at least two, which needs demon-only lines
   or a forced pick?

---

**Owner, 2026-12-04:** runs don't have to be 25–35 minutes. Ordinary battles stay at about 4 minutes; the Lord and Keep battles don't need shortening, so a run of about 40–45 minutes is fine. Keep the `mapSeconds` timer for measuring.

**Owner, 2026-12-04 (overrides the phases above):** no save migration. A fresh save is fine; old saves are set aside, as before. The hour estimates above are rejected as unrealistic. Build the lean way: reuse the mock script as the map, wire it to the march with the 5 existing arenas and borrowed fields, then one build. Converting the six road scenes into arenas is separate step-12 content work.
