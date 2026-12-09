# March map UI: research for a redesign (2026-12-09)

_Research only. No game file was changed. This is for the owner's notes on the march map:_

> 1. "the map cards on the bottom overlap the points on the map.. i don't like the UI for the march map. not
>    necessarily the colors but how it is displayed.."
> 3. "on hovering the points on the march map.. same, i don't like the design.. those modifiers are just texts.. no
>    bullet point.. i don't know if a bullet point will fix it.. but check other games, we have enough art to make
>    something up."

Labels used below: **[code]** = read in the game's code, **[doc]** = read in a design brief, **[source]** = a web
page listed in the Sources table, **Inference** = my own reasoning, not from a source.

---

## A. What the march map shows today

### A.1 Where the code and the docs stand

| Document | What it describes | Matches today's code? |
|---|---|---|
| `march_map_design.md` (30 Nov) | A road on the war-hide, two big fork cards left and right, YOUR BUILD panel | No: replaced |
| `march_road_design.md` (1 Dec) | 9-step road, drag and zoom, cards fixed left and right | No: replaced |
| `march_territory_map.md` (4 Dec) | 20 territories in 9 lines on a diagonal land, fixed camera, **"Two or three plates, off the land"** in a row bottom right | **Yes**: this is what `GMMarchMap.cs` builds |

The territory brief already named today's problem as a risk: plates "sit away from their territories", and "If the
owner wants plates on the land, two fit, three do not" (`march_territory_map.md`, Risks table) **[doc]**.

### A.2 The screen, piece by piece (`UI/Scripts/GMMarchMap.cs`, `ShowRoute`) [code]

| Piece | Where | What it holds |
|---|---|---|
| The land | Full screen, 3D scene `MarchLand`, fixed camera. Per the brief the land runs from bottom left (camp about 250, 950) to top right (Keep about 1650, 150) **[doc]** | Territories dressed by their dealt field; the choices are lit; `land.Hover(i)` brightens the pointed territory |
| Region words | On the land, rotated along the land's slope, 40 px, warm ink at 72% | `land.words` (place words baked into the scene) |
| Header plate | Top left, 300 × 76 | "Line N of 9" |
| Two buttons | Top left, under the header, 300 × 50 | RUNES (G), SKILLS AND STATS (Tab) |
| Prompt plate | Top centre, 506 or 864 wide | "Choose your next battle", or "… - a Lord waits on this line", or "… - one is an elite battle" |
| Past marks | On the land | Diamond sockets: green = line you won on, grey = territories passed by; 44 / 34 px |
| Current position | On the land | Green diamond 54 px plus a small plate "You are here"; it hides itself when a card covers it |
| Choice markers | On the land, one per option | Ember-gold diamond 52 px, pulsing; lifts when pointed at |
| **Choice plates (the "cards")** | **A row along the bottom right.** Two options: 424 × 300 each; three options: 402 × 278 each; 8 px apart, 18 px above the bottom edge. With three, the row runs from x ≈ 678 to 1900, y ≈ 784 to 1062 | See A.3 |
| **Hover card ("Territory details")** | 552 px wide, placed beside the pointed marker (52 px to its right, or to its left on the right half), pushed above the plate row when it would overlap | See A.4 |

Input [code]: hover or click a marker or a plate; keys 1 / 2 / 3; left/right arrows or D-pad move focus; Enter or A
picks; G opens RUNES; Tab opens SKILLS AND STATS. Picking flares the chosen marker for 0.24 s and fades the others.

**Why the plates cover the points (Inference).** The land is diagonal from bottom left to top right, so its lower
lines pass through the bottom half of the screen. A 1222 px wide row of three plates fills the bottom right quarter,
where the lower and middle lines of the land are drawn. Nothing in the code moves the plates away from a marker; only
the "You are here" plate hides itself when covered (`Pin()`).

### A.3 What one choice plate holds [code: `ChoicePlate`, `MarchSpoils`]

```
[ ELITE BATTLE ]                      (red band, elite only: MarchSpoils.Tag)
(◇) BLACKFEN                          (small socket + name in gold capitals)
──────────────
Held by   Cinder Host                 (Keep: The Pale Regent)
Lord      Malachar Gravecant          (Lord lines)  or  Captain  Corvin Blackbriar  (elites, captains)
Battle    4 waves. Ends when the Captain falls.      (MarchSpoils.BattleLine)
Spoils    +3 Hex                                     (MarchSpoils.SpoilsLines, one per line)
```
Trim: red (`LordTrim`) for elite, Lord and Keep; warm iron otherwise; gold on focus. Text is 21 px, key column 78 px.

### A.4 What the hover card holds [code: `ChoiceDetails`]

```
BLACKFEN                                (30 px, gold)
Field     Blackfen                      (the arena name, FieldName)
Held by   Cinder Host
Captain   Corvin Blackbriar             (or Lord / Boss)
────────────── (brass rule)
<one sentence from MarchSpoils.DetailLine>
```
The sentence is the rune's effect line (`RuneBook.Find(id).Line`), or "You already carry this rune." / "You already
carry his rune." / "You carry both {Domain} runes."

**What the owner is reacting to (Inference).** The hover card is a second form of key/value text rows plus one
sentence; there is no icon, no grouping and no colour cue that says "this is a threat" or "this is a spoil". It also
repeats three rows the plate already shows (name, Held by, Captain/Lord), so pointing at a marker adds one row
(Field) and one sentence while covering more land.

### A.5 Everything the march map must keep showing (from the code)

A redesign may move or redraw these, but must not lose them.

| Information | Source in code | Notes |
|---|---|---|
| Step progress "Line N of 9" | `ShowRoute` | |
| RUNES (G) and SKILLS AND STATS (Tab) | `ArtButton`, `Update` | Both keys too |
| The prompt, with the Lord-line and elite-line variants | `ShowRoute` | |
| Number of options on this line (1, 3, 2, 3, 3, 2, 3, 2, 1) | `MarchLand.Count` | Up to 3 at once |
| Per option: name | `Node.Name` | |
| Per option: field / arena name | `FieldName(node.Field)` | Today only in the hover card |
| Per option: held by (Pale Court / Cinder Host / The Pale Regent) | `Node.Faction` | Domain is implied by faction and spoils |
| Per option: kind (battle, elite, Lord, Keep) and the "ELITE BATTLE" tag | `MarchSpoils.Kind`, `Tag` | Red trim for elite, Lord, Keep |
| Per option: Lord name, or Captain name, or "The Pale Regent" | `Node.Lord`, `Node.Captain` | |
| Per option: battle shape ("4 waves", "4 waves. A captain leads the last.", "4 waves. Ends when the Captain falls.", "3 waves. He joins the last." or "2 waves, then a duel", "The last battle") | `MarchSpoils.BattleLine` | Wave counts from `MarchRun.Waves` |
| Per option: spoils (+N Domain; Lord: +N Domain · Sigil name, plus rune name; elite: rune name; Keep: "The Storm opens" / "The march is won") | `MarchSpoils.SpoilsLines` | Word is "Spoils", never "pays" |
| Per option: the rune's effect sentence, or "already carry" lines | `MarchSpoils.DetailLine` | Today only on hover |
| Key number 1 / 2 / 3 per option | `Update` | Not drawn on screen today |
| Past lines: won (green) and passed (grey); current position + "You are here" | `PastMarks`, `ShowRoute` | |
| Hover/focus brightens the territory on the land | `land.Hover` | |
| Confirm flare on pick | `AnimateMarkers` | |
| Result panel (title, line, wave, Lord, level, Domain points, Storm line, March again / Main menu) | `ShowResult` | Same land behind it |

House rules that apply [memory/docs]: red only for Lords, elites and the Regent; plain words, no rank teasers; "Spoils"
not "pays"; "path" not "fork" on screen; textured Synty Dark Fantasy plates, no flat fills; label every picker.

---

## B. How shipped games do it

Read the "Confidence" column: several UI details could only be confirmed from wikis and guides, not from the studio.
Where a detail was not found, it says so.

| Game | How nodes are drawn | Where details go | How modifiers are shown | How the map stays clear | Confidence |
|---|---|---|---|---|---|
| **Slay the Spire** | Seven node types, each its own icon (monster, elite, rest, unknown, treasure, merchant, boss) **[1]**. The act boss's own image is its map icon, at the top of the map **[2][3]**. A buffed elite carries an animated flame behind it **[2]** | A legend lists the icons **[1]**; in StS 2 the legend is on the right and hovering a legend entry highlights every node of that type **[4]** | The icon is the modifier: a type, not a sentence. The burning elite is a badge on the node | No cards on the map at all. Node icons carry the meaning; the boss is known from the start | Wiki + guides |
| **Darkest Dungeon II** | Nodes are small icons with names; **roads carry their own icons**: road battle, hazardous (−1 Armor), rough (−1 Wheel), Oblivion's Tear (+1 Loathing), safe road has none **[5]** | Hover an icon on the map for what it is **[6][7]** | Each threat is an icon with one short number effect ("−1 Wheel"). Unscouted nodes show an unknown icon **[5]** | Information lives on the icons; no panels on the road. Players did complain the in-game legend was incomplete **[7]** | Wiki + player threads |
| **Monster Train** | Between battles you choose one of two routes; each route shows its benefits before you pick (heal the pyre, remove cards, upgrades, events) **[8][9]** | Before every battle there is a preview of the foes, boss included **[10]**; the whole map and each boss can be seen from the start **[11]** | Rewards as icons on each branch | Two choices only, each a column of icons | Reviews + fan wiki |
| **Monster Train 2** | After each battle you choose between two paths with different rewards; map icons were "refined" **[12]** | (not found) | (not found) | (not found) | One review |
| **Hades** | No map: each **door** shows the next chamber's reward as a symbol in a blue or yellow laurel wreath **[13]** | In the world, on the door | **A small skull under the reward symbol marks a harder encounter** **[13][14]**. Boon symbols are colour-coded by god **[14]** | The reward preview is part of the scene, never a panel | Fandom wiki + guides |
| **Hades II** | Same: the symbol over the door previews the next room's reward; Wardens and bosses have their own icons **[14][15]** | On the door | Skull marks a mini-boss room; god colours **[14]** | As Hades | Guides |
| **Inscryption** (Act I) | A branching map you climb bottom to top, one node per step; boss battles are large icons at the top **[16][17]** | Icons only, explained by guides **[16][18]** | Node type as icon | No panels on the map | Guides |
| **Across the Obelisk** | Fixed map; icon type per node; coloured borders show how rare an event is **[19]**. Hovering an unexplored node previews possible event types (skull = combat, tent = rest) **[20]** | Hover on the node; corruption choice is a pop-up before combat **[20]** | **Corruptions trade difficulty for rewards and are colour-coded by difficulty** **[20]**; champion immunities shown on the map **[21]** | Details appear only on hover or just before combat | Guides + patch notes |
| **Halls of Torment** | Stage select with an Agony toggle (X) per stage **[22]** | (layout not found) | Agony difficulty as a separate toggle | (not found) | Guide only |
| **Death Must Die** | No route map found: a timed free-roam run; encounters are yellow dots on the minimap **[23]** | (not found) | Shrines offer a trade-off line such as no XP for 60 s, then +13% XP **[24]** | n/a | Guides |
| **Vampire Survivors** (stage select) | A list of stages with thumbnails; an exclamation mark flags an uncollected relic **[25]** | **Detail panel beside the list**: flavour line, time limit, and a list of stat changes **[25]** | Modifiers as short stat lines with signed numbers ("+10% Move Speed", Hyper "+50% Gold") **[25]** | List and detail sit side by side; nothing overlaps | Fan wiki |
| **Diablo IV** (Nightmare Sigil) | An item that opens a dungeon | Item tooltip | **One beneficial affix and several harmful ones; guides describe the beneficial one in green and harmful ones in red or as "monster affixes"** **[26][27]** (sources disagree on blue vs green) | n/a (tooltip on the item) | Guides, conflicting |
| **Path of Exile** (map items, Atlas) | Atlas nodes | Hovering an Atlas node shows its objective and completion; holding a map item highlights the nodes it can complete **[28]** | Map items carry modifier lines plus summary stats (quantity, rarity, pack size) **[28]**; I could not confirm the tooltip colours | Highlight-on-hold instead of labels | Guides |
| **Total War: Warhammer III** | Settlements and armies on a 3D map | **Selection panel at the edge** with province data (income, control, corruption) or the lord's data **[29]**; the balance-of-power bar shows relative strength before a battle **[30]** | Panel rows; I could not confirm a green/red rule for effect text **[31]** | Panels dock to screen edges; tactical view adds colour layers to the map **[29]** | Guide + fan wiki |

---

## C. Patterns that answer the owner's notes

### C.1 Seven patterns

| # | Pattern | Games | Fixes note | How it maps to Gravemarch (Inference) |
|---|---|---|---|---|
| 1 | **The node carries the meaning.** A sized socket with one icon for the kind (battle, elite, Lord, Keep) and one for the spoil, readable without any card | Slay the Spire, Hades doors, Inscryption, DD2 | 1 | Swap the plain diamond for kind-specific sockets already listed in the briefs: `Icon_Swords_01` battle, `Icon_Helmet_01` Lord, `ICON_..._Map_Home_01` Keep, `Map_Skull_01` for elite/captain, plus the game's own Domain icon as the spoil badge |
| 2 | **Threat badge on the node.** A small mark on the reward icon says "harder" | Hades (skull under symbol), StS (burning elite), AtO (coloured border) | 1, 3 | Elite = small skull badge on the socket; Lord = red ring. Red stays reserved for these |
| 3 | **No card row over the map.** Details live on the node (hover/focus) or in one docked panel on a screen edge where the land never runs | StS, DD2, Hades (none); Vampire Survivors, Total War (docked panel) | 1 | The land runs bottom-left to top-right, so the empty corners are top-left (mountains) and bottom-right (sea). Either drop the plates and use hover only, or put **one** details panel in the corner the land does not use, showing only the focused option. Keys 1 / 2 / 3 drawn on the node sockets |
| 4 | **Split the hover card into "Threat" and "Spoils"**, each a short list of icon + line, not a form of key/value rows | Diablo IV sigils (beneficial vs harmful), AtO corruption (difficulty for reward), DD2 road effects | 3 | THREAT: faction icon + "Cinder Host"; Captain/Lord portrait or helm + name; waves line. SPOILS: Domain icon + "+3 Hex"; rune icon + rune name; rune effect line under it in smaller text |
| 5 | **Signed short lines, icon first.** "+3 Hex", "−1 Wheel", "+10% Move Speed": a number and a word, not a sentence | DD2 roads, Vampire Survivors stage stats, Death Must Die shrines | 3 | The spoils already are signed lines; the waves line can shorten to an icon + "4 waves". Keep the rune's sentence but under its icon as a sub-line |
| 6 | **Card anchored to the node and kept off the other options.** Open on the side away from the next choices and away from the land's line | (Inference; no source describes the rule. StS 2 and PoE highlight nodes instead of opening labels) | 1, 3 | Today's card opens left/right only; it should also avoid covering the other two options. Highlight the other options' sockets, never their territories, while one is pointed at |
| 7 | **Show the goal and Lords from the first screen.** | Slay the Spire (boss icon at top), Monster Train (whole map and bosses visible), Inscryption (boss icons at top) | supports 1 | The Keep and the three Lord lines can carry their sockets from line 1 so the player reads distance without cards |
| 8 | **Legend that highlights** (optional). Pointing at "Elite" in a small key lights every elite node | Slay the Spire 2 | 3 | Only if icons alone prove unclear in a test |

### C.2 A combined direction to mock up (Inference, for the designer)

1. Remove the bottom-right plate row. On the land, each option gets a kind socket (pattern 1) with its number 1/2/3
   and a small spoil badge (Domain icon), plus the elite skull or Lord ring (pattern 2).
2. Hover/focus opens one card next to the socket, on the side away from the other options (pattern 6), in two
   blocks: **THREAT** and **SPOILS**, icon-first lines (patterns 4, 5). The field name sits under the title.
3. For controller and keyboard play, the focused option's card stays open, so nothing needs the mouse.
4. Header, buttons and prompt stay top left / top centre; the bottom-right sea stays empty or holds the focused card
   only if a test shows hover cards cover too much of a three-option line.
5. Use owned art only: Synty INTERFACE Dark Fantasy frames and rings already named in the briefs, `Icons_Map`, the
   game's Domain icons; no flat fills; one render beside today's screen for the owner before any build.

---

## Sources

Checked 2026-12-09. Most UI facts come from fan wikis and guides; studio sources for map UI were not found.

| # | Source | Used for |
|---|---|---|
| 1 | [Slay the Spire Wiki: Map Locations](https://slaythespire.wiki.gg/wiki/Map_Locations) | Seven node types, icon legend |
| 2 | [Slay the Spire Fandom: Map locations](https://slay-the-spire.fandom.com/wiki/Map_locations) | Boss image as map icon; burning elite flame |
| 3 | [dood.gg StS map guide](https://dood.gg/en/slay-the-spire/guides/map-guide/) | Boss icon at top of map |
| 4 | [untapped.gg StS 2 map guide](https://sts2.untapped.gg/guides/how-to-make-the-best-map-choices-in-slay-the-spire-2) (via search summary; page refused direct fetch) | Legend on the right; hover highlights node type |
| 5 | [Darkest Dungeon Wiki: Locations (DD II)](https://darkestdungeon.wiki.gg/wiki/Roads) | Node and road icons, road effects, scouting |
| 6 | [Darkest Dungeon Fandom: Locations (DD II)](https://darkestdungeon.fandom.com/wiki/Locations_(Darkest_Dungeon_II)) | Hover an icon on the map |
| 7 | [Steam thread: "UX is atrocious"](https://steamcommunity.com/app/1940340/discussions/0/6741370072193440470/) | Hover in game; incomplete legend (player view) |
| 8 | [RPGFan review: Monster Train](https://www.rpgfan.com/review/monster-train/) | Route benefits visible before choosing |
| 9 | [BlueStacks beginner's guide: Monster Train](https://www.bluestacks.com/blog/game-guides/monster-train/mstn-beginners-guide-en.html) | One of two routes between battles |
| 10 | [Monster Train Fandom: Battle](https://monster-train.fandom.com/wiki/Battle) | Foe preview before every battle |
| 11 | [Steam thread, Monster Train](https://steamcommunity.com/app/1102190/discussions/0/4406291330027088479) | Whole map and bosses visible from start (player view) |
| 12 | [FullCleared: Monster Train 2 review](https://fullcleared.com/reviews/monster-train-2-review/) | Two paths after battles; refined map icons |
| 13 | [Hades Fandom: Chambers and Encounters](https://hades.fandom.com/wiki/Chambers_and_Encounters) | Door symbol in laurel wreath; skull = harder |
| 14 | [Gamepressure: Hades 2 door symbols](https://www.gamepressure.com/hades-2/symbols-on-the-doors/zd1142e) | God colours; skull under symbol = mini-boss |
| 15 | [Destructoid: Hades 2 door symbols](https://www.destructoid.com/hades-2-door-symbols-explained/) | Door previews reward before you enter |
| 16 | [Prima: Inscryption Act 1 map symbols](https://primagames.com/gaming/inscryption-map-symbols-act-1-guide) | Icons; bosses as large icons at top |
| 17 | [Prima: Inscryption beginner's guide p.3](https://primagames.com/gaming/inscryption-beginners-guide-card-upgrades-vendors/3) | Branching, forward only |
| 18 | [Steam guide: Act1 map icons](https://steamcommunity.com/sharedfiles/filedetails/?id=2648768530) | Icon list (fan) |
| 19 | [Steam thread: Across the Obelisk map icons](https://steamcommunity.com/app/1385380/discussions/0/5836080604449610857) | Border colour = event rarity |
| 20 | [TheGamer: Across the Obelisk tips](https://www.thegamer.com/across-the-obelisk-beginner-tips-tricks-guide/) and [Steam guide: Game Breakdown](https://steamcommunity.com/sharedfiles/filedetails/?id=2455500347) | Hover preview of event type; corruption trade, colour by difficulty |
| 21 | [SteamDB patch notes, AtO 1.0.3](https://steamdb.info/patchnotes/7868230) | Immunities visible on the map |
| 22 | [Prima: Halls of Torment Agony mode](https://primagames.com/gaming/halls-of-torment-what-is-agony-mode) | Agony toggle on stage select |
| 23 | [Celxius: Death Must Die 101](https://celxiusgaming.com/death-must-die/) | Timed run; encounters as minimap dots |
| 24 | [SteamAH: Death Must Die encounters](https://steamah.com/death-must-die-all-encounters-shrines-lootables-npcs/) | Shrine trade-off line |
| 25 | [Vampire Survivors Wiki: Stages](https://vampire.survivors.wiki/w/Stages) | Stage list, detail panel, signed stat lines |
| 26 | [Wowhead: Nightmare Dungeon affixes](https://www.wowhead.com/diablo-4/guide/zones/nightmare-dungeon-affixes) | Beneficial affix vs monster affixes |
| 27 | [Sportskeeda: Nightmare Dungeon pointers](https://www.sportskeeda.com/mmo/pointers-will-help-clear-diablo-4-nightmare-dungeons-easily) | Green positive, red negative (guide) |
| 28 | [expcarry: PoE mapping guide](https://expcarry.com/poe-mapping-guide-map-tiers-modifiers-sustain) | Atlas hover; held map highlights nodes; summary stats |
| 29 | [Gamepressure: TW Warhammer 3 user interface](https://www.gamepressure.com/total-war-warhammer-3/user-interface/z9f67f) | Panels at edges; selection panel content; tactical colour layers |
| 30 | [Total War Warhammer Fandom: Battles](https://totalwarwarhammer.fandom.com/wiki/Battles) | Balance of power indicator |
| 31 | [NamuWiki: TW Warhammer sorcery](https://en.namu.wiki/w/%ED%86%A0%ED%83%88%20%EC%9B%8C:%20%EC%9B%8C%ED%95%B4%EB%A8%B8/%EB%A7%88%EB%B2%95) | Green/red tooltip text (not confirmed as a rule) |

**Gaps.** Not found or not confirmed: Monster Train 2 map details, Halls of Torment stage-select layout, a Death
Must Die route screen (it may not have one), PoE tooltip colours, a Total War green/red rule, Diablo IV current
affix colours (guides disagree). Screenshots on [gameuidatabase.com](https://www.gameuidatabase.com) and
[interfaceingame.com](https://interfaceingame.com) were not reachable by my fetch tool; the designer should look at
them by eye before drawing.
