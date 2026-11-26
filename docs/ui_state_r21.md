# UI state, round 21: the owner's gear review (2026-11-21)

Shots go to docs/shots/round21/ui/ (README.txt there). The "before" shots are the round 19 set in docs/shots/round19/ui/
(same harness and data). No player builds from the UI lane: Core A builds. Not checked in the player.

## 8. The Armoury bugs: the UI sent the wrong id (fixed on the UI side)
- **Cause:** Core's requests (`Equip`, `Salvage`, `Temper`, `ToStash`) name a piece by `GearView.uid`. The round 19 UI read
  `GearView.id`, which is the item's id, not the piece's. So every one of the owner's three bugs came from the UI:
  - "can't equip Gallowgate Maul";
  - "can't re-equip a weapon I took off";
  - "salvaged item doesn't disappear".
- **Fixed:** `GMGear.Item` now carries `uid` as the request id and keeps `id` as `itemId` (used for renders).
- **Empty worn slots:** Core sends them as views with uid "". The UI now treats them as empty; before, they became nameless pieces.
- **TakeOff:** sends the slot (GearSlot), as before.
- **Refresh:** the Armoury refreshes on `GameEvents.GearChanged`.
- **Hover:** it writes `GameState.GearHover` (the hovered or selected uid), so Core's `HeroStatsIf` preview works.
- **For Core B:** nothing to change for these three, unless a request still fails with the right uid. Please confirm in one play.

## The owner's other items
1. **Squished hero, arch border:** the arch frame is gone. The preview keeps the texture's own aspect (Core renders
   1070 x 920, landscape). It fills the column's height and its empty sides are cropped. A soft glow and a floor shadow
   sit behind him.
2. **Idle and dressed preview:** for Core A.
   - The preview body is Core's (`HeroPreview`). `GM.AfterGear` already calls `DressBody(preview.body)` after gear changes.
   - Asks:
     - play the worn weapon type's idle on the preview (it plays `h_idle_plain` today);
     - apply the greatsword's 1.6 m scale and the left hand (`SetHeld(1.6f, true)`) on the preview too;
     - check that DressBody runs on equip, take-off, temper and salvage (the owner saw no change).
   - A portrait render texture (about 0.62:1) would fill the Armoury column better than the 1070 x 920 one; the UI
     follows whatever aspect it gets.
3. **See the actual item:**
   - **Renders:** new `Editor/GMItemRenders.cs` renders every item that has a model, in all four rarities, through Core's
     own API (`HeroBody.ApplyWeapon` / `ApplyGear`, the real parts and finishes).
     - Weapons are shown alone; helm, armour, gloves and boots are framed on a plain hero.
     - Each is rendered on black and on white and matted to a transparent background.
     - Output: `Resources/GearRenders/<itemId>_<rarity>.png`.
   - **Where they show:** the card shows the render in a view at its top, and stash tiles and sockets show it too.
     Trinkets (no model) keep the icon.
   - **Hover compare in Spoils** (vault, boss, every pick): the pointer on a card turns every line into "old -> new"
     against the worn piece, with arrows. A line above the card says "Against your Marshal's Longsword, Tempered", or
     "Nothing worn as gloves: every line is new".
   - The card uses Core's `GameState.GearCompare(uid)` when it is set, else its own label match.
4. **Ledger and drop odds:** the tabs and the Drop odds button are off screen; the code stays.
5. **Item details:** the card's second line says what the item is: "Axe, one-handed, Lordly, Hex", "Greatsword,
   two-handed, ...", "Helm, ...". Under it is Core's type line without the repeated type word ("Wide cuts. Strikes 4
   foes. They Bleed."). The pickup notice shows `typeLine` for the first weapon of a type, else `firstLine`.
6. **Faded cards:**
   - **Cause:** after a vault pick, Spoils dimmed the two cards not kept to 35%, and the next Spoils reused those card
     objects without resetting their alpha. So later loot came up faded.
   - **Fixed:** no card is ever faded now. The two left behind say "Left in the vault". When the stash is full,
     "To the stash" is off and the card says "Stash full: salvage a piece first".
7. **Edge arrows:**
   - **Rank markers:** elites, the Warden, champions, lords and the boss all clamp to the screen edge with an arrow,
     at full strength, when off screen. Before, only rank 3+ did, at 70%. The arrows are bigger.
   - **The shrine:** it already uses the objective marker (edge pointer, "SHRINE"), from Core's `ObjectivePoint`
     while it is open.
   - **The map boss:** stronghold bosses also get the objective marker from Core.

## Files (UI only)
- **New:** `Editor/GMItemRenders.cs`, `Scripts/GMSpoilsSlot.cs`, `Resources/GearRenders/*.png`.
- **Changed:**
  - `Scripts/GMGear.cs`: uid, itemId, type words, renders.
  - `Scripts/GMItemCard.cs`: rewritten. 590 x 960, the view, the type line, runtime layout, GearCompare.
  - `Scripts/GMItemTile.cs`: renders.
  - `Scripts/GMArmoury.cs`: aspect, GearChanged, GearHover, temper lines.
  - `Scripts/GMSpoils.cs`: no fade, hover compare, stash full.
  - `Scripts/GMPickupNotice.cs`.
  - `Scripts/GMRankMarkers.cs`: ranks 2+ clamp, bigger arrows, editor harness.
  - `Editor/GMUIBuilderGear.cs`.
  - `Editor/GMUIHarness19.cs`: BuildAndShoot21.

## Edge arrows: final placement
Off-screen rank markers are drawn 1.6x larger and held inside a safe box (200 from the sides, 700 from the top, 780 from
the bottom). So they never sit under the province plate, the shrine line or the War Belt. The shrine keeps the
objective marker's edge pointer.

## Shots (docs/shots/round21/ui/)
- **Before and after** (round 19 left, round 21 right): `pair_armoury_compare.png`, `pair_spoils_revealed.png`,
  `pair_spoils_vault_choose.png`, `pair_pickup_notice.png`, `pair_item_rarities.png`, `pair_armoury_relic_ancient.png`.
- **New:**
  - `spoils_hover_compare.png`: the hover compare against the worn weapon;
  - `spoils_vault_hover.png`;
  - `spoils_vault_kept.png`: "Left in the vault", no fade;
  - `spoils_stash_full.png`: the plain label, no fade;
  - `edge_arrows.png`: shrine, Warden, elite and lord off screen.
- **Plus the full round 19 set re-shot with the fixes:**
  - armoury_*: no Ledger or Drop odds on screen. The armoury_ledger and armoury_drop_odds frames still exist from the
    harness; ignore them.
  - map_loot*, build_sheet_gear*.
- **Item renders:** 140 (35 items with models x 4 rarities) in `Assets/Gravemarch/UI/Resources/GearRenders/`, made by
  `GMItemRenders.All`. Re-run it when Core adds items or looks.
- **The hero in the shots** is Core's old creation-preview still (docs/shots/core2), not the live preview. Its aspect is
  now right; dressing and the idle are Core A's (item 2).

The prefab is rebuilt and compiles clean (docs/ui_r21_d.log).

## Item renders centred and bigger (owner, on spoils_vault_hover.png), 2026-11-21
- `GMItemRenders` now renders at 1024, then crops every still to its visible pixels with an even 7.5% padding. Each
  item is centred by what you see, not by the prefab's pivot, and fills about 85% of its art panel (aspect kept).
- Weapons lie on a diagonal, rising to the right at about 35 degrees, so swords and greatswords fill the panel.
  Helm, armour, gloves and boots are front-on and upright.
- The card's art panel is larger (498 x 310). Stash tiles use a 7.5% inset; round sockets keep the item inside the rim.
- All 140 stills are re-rendered (docs/ui_r21_e.log, 0 problems).
- **Shots** (docs/shots/round21/ui/):
  - `pair_spoils_vault_hover_centered.png`, `pair_armoury_compare_centered.png`, `pair_spoils_revealed_centered.png`,
    `pair_stash_closeup_centered.png`: before beside after;
  - the after frames on their own: `spoils_vault_hover_centered.png`, `armoury_compare_centered.png`, `spoils_revealed_centered.png`, `stash_closeup_after_centered.png`.

## Centring, second pass (owner: "They are not centered in the cards. They are left."), 2026-11-21
- **Cause:** `Image.preserveAspect` places the fitted sprite by the RectTransform's pivot. The card's picture rect was
  laid out top-left (pivot 0,1), so a tall sprite in the wide panel hugged the left edge (about 40-48 px off).
  The crop and the renders were fine.
- **Fix:** the picture's pivot is now its centre (`GMUIBuilder.Centred`). Tiles and sockets already stretched about the centre.
- **Check** (`GMUIHarness19.MeasureCentring`): each frame is rendered with and without the item pictures. The changed
  pixels are the item, and the centre of their bounding box is compared with the panel's centre.
  - Result: every card, stash tile and socket is within 1.5 px. Most are -0.5 / +0.5, which is pixel rounding.
  - Full table: docs/shots/round21/ui/centring_check.txt.
  - The weapons fill about 87% of the panel's height (the limiting side for a diagonal sword in a wide panel).
- **Shots:** spoils_vault_hover_centered2.png, armoury_compare_centered2.png, spoils_revealed_centered2.png, and the pairs
  pair_spoils_vault_hover_centered2.png and pair_armoury_compare_centered2.png (before beside after).

## Places on the field (Core C, docs/core_c_state_r21.md section 3), 2026-11-21
- **Edge markers** (`GMPlaceMarkers`, built in the battle layer over the objective marker, under the HUD):
  - Every `GameState.Places` entry with `edge` true gets a dark disc with a rim in the place's colour and its icon
    (urn, shrine, reliquary, altar; Synty stand-ins), plus its name.
  - Off screen it is held inside the same safe box as the rank markers, with an arrow and the distance ("Reliquary 48 m").
  - A shrine in state "dark" is dimmed.
- **Altar ring:** while `AltarStanding`, a ring fills with `Altar01` over the altar, with "Stand on the altar". The
  altar's edge marker hides meanwhile.
- **Floating lines:** `GameEvents.PlaceEvent` shows a short line at the place ("+40 XP", "+1 flask", "+2 Grave-iron").
  It rises and fades over 1.6 s, on unscaled time. Grave-iron lines are gold and the guard's are red.
- **The Reaping:** a crimson plate under the objective, "Reaping: 412 kills, 6 Grave-iron" with the time left. It sits
  under the shrine line when a shrine is open at the same time.
- **Choices:** when `ChoiceKind` is "altar" or "guard", the card screen swaps the level diamond for a plate: "The Altar"
  with "Choose a pact. Each one costs something now and gives something now.", or "The Lord's Guard" with "Call the
  lord's guard? They fight for him, and pay if you break them."
  - The cards' tag reads PACT or CHOICE instead of BOON.
  - A two-card offer now sits centred, not in the first two of three slots.
- **End screen:** `RunResult.fieldLines` are shown on one line between the damage bar and the buttons, after "THE FIELD".
- **Shots** (placeholder positions and numbers; stage = World's render):
  - `places_edge_arrows.png`, `places_altar_ring.png`;
  - `places_reaping.png`, `places_reaping_alone.png`;
  - `places_altar_choice.png`, `places_guard_choice.png`;
  - `places_result_field_lines.png`.
- **Harness:** `GMUIHarnessPlaces.BuildAndShoot`. The prefab is rebuilt with no errors (docs/ui_r21_places.log).
- **Not checked in the player.** In the shots the places are projected through a stand-in camera.
- **For Core C:** the UI's pact and guard sentences on the plate are UI wording. If Core wants its own, add
  `GameState.ChoiceLine` and the UI will show it.

## Choice cards v2 and the old-prefab guard (lead's review), 2026-11-21
- **The altar's pacts and the guard call have their own look.** While `ChoiceKind` is set:
  - umber ground with the altar's crimson light, an ember-gold frame, no Domain colour, no Domain foot band, no Domain
    legend line;
  - an icon per choice (Core's own icon when it sends one): blood drop for "Pact of Blood", coin for "Pact of the Due",
    the running figure for "Walk Away", the monster for "Call the ... Guard", the hourglass for "Let Them Sleep";
  - with no number rows the stat panel is hidden and the sentence gets the space.
  - The plate reads "The Altar: Choose a pact, or walk away." or "The Guard: Call the guard for a harder last minute,
    or let them sleep."
- **The shots use Core C's real cards** (FieldPlaces.OfferPacts, Reaping.cs): titles, subtitles and sentences copied as Core builds them.
  Shots: `places_altar_choice_v2.png`, `places_guard_choice_v2.png`.
- **Old prefab, 40 errors in Core C's player:**
  - **Cause:** `GMBattleHud.RefreshReaping` used `reapingPlate` unchecked, and that player was built before this round's prefab rebuild.
  - **Guards added:** reaping plate, the event-pip label's bar, the place markers' area and their places list, and the
    Spoils compare-label arrays. The field lines, choice plate, type label, card view and Armoury fit were already guarded.
  - **Wiring check:** the rebuilt prefab is checked by `GMUIPrefabCheck.Run` (docs/ui_prefab_check.txt).
    - Every round 21 field is wired: reapingPlate, placeMarkers, choicePlate, choiceTitle, choiceLine, fieldLabel,
      typeLabel, view, compare and full labels, the icons.
    - The 122 empty fields it lists are optional by design: round sockets have no square frame, stash tiles no rim, the
      retired HUD layouts' fields and the harness-only camera. All of them are null-checked in code.
  - The player must be rebuilt with this prefab (Core A's build) to show the new HUD parts.
