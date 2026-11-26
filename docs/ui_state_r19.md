# UI state, round 19: gear and loot (brief docs/briefs/r19_gear.md), 2026-11-20

The screens are built into `Assets/Gravemarch/UI/GMUIRoot.prefab` and shot with `GMUIHarness19.BuildAndShoot` into
docs/shots/round19/ui/ (README.txt there marks the placeholder data). The prefab compiles clean (docs/ui_r19_c.log).
- No player build was made: Core builds.
- Not checked in the player.
- Core's docs/core_state_r19.md did not exist yet, so everything runs on harness data. The UI reads the brief's contract
  (section 8) by name, so it needs no change when Core's fields land, as long as the names match. Mismatches are listed below.

## What is in
- **The Armoury** (`GMArmoury`, overlay; dark oak, crest rail).
  - **Opening it:** from the map with the "Armoury (G)" button or the G key. From the pause menu it opens read-only, via
    the new Armoury button, with the line "Gear changes only between battles".
  - **Tabs:** Gear and Ledger. Grave-iron count. Drop odds button. Back.
  - **The hero:** the live preview (`GameState.HeroPreviewRT`, whatever HeroBody renders) in the arch, with six round
    sockets named Weapon, Armour, Gloves, Helm, Trinket and Boots. Each socket has a rarity rim and pips; an empty slot
    shows a dim slot icon.
  - **The stash:** "Stash, 7 of 12" (the title says so when full), word filters (All, Weapon, ... Trinket), and a 4 x 3
    grid of tiles. Each tile has the rarity frame (plate, star corners, studded hooks), pips, a Domain mark and "New".
  - **Cards:** the selected or hovered piece beside "Worn now". Every line is compared: "old -> new" in green or red
    with an up or down arrow. Lines the new piece lacks read "none" in red. A relic's signature sits in its own box.
  - **Buttons:**
    - Equip.
    - Take off.
    - Salvage: hold to confirm (0.8 s fill). It shows "+N Grave-iron".
    - Temper: the first press shows the result card ("After tempering" beside "Now"); the second confirms. It shows
      the cost, "needs N Grave-iron", or "at its best now".
  - **Your stats:** the hero's rows. When Core says what a piece would change, a row shows "now -> next" (only rows that change).
  - **The ledger:** 40 items x 4 rarity pips. Never-found items are dark shapes with a source line ("Falls from the lord
    of ..."); relics keep their source line.
  - **Drop odds:** the brief's tier table, in plain words.
- **Spoils** (`GMSpoils`, over the result screen).
  - The pieces lie face down (oak back with the March Standard) and turn over one at a time, 0.45 s apart. Each turn
    takes 0.4 s; the frame and glow light by rarity.
  - Each piece has "Equip" and "To the stash", marks "Better" and "New", and a status once handled ("On your hero now", "In the stash").
  - A vault shows three face up under "Choose one to keep", with "Keep this"; the other two dim. Done closes it.
- **The pickup notice** (`GMPickupNotice`): top right in battle, 2.5 s, no pause. It shows the icon in its rarity frame,
  "Rimewatch Helm, Tempered" and the first line.
  - **The piece on the ground and its beam are not drawn by the UI.** Core or VFX draws them in the world, as the brief says.
- **The map:**
  - Provinces holding gear get a chest mark on their tag.
  - The province panel gets a "LOOT HERE" block above the starting skills, with the lines ("Warden's chest: Helm",
    "Vault: choose 1 of 3", "Lord: ...").
  - The Armoury button sits under the Domain points.
- **The Build Sheet:** a "WORN GEAR" strip under the stats: six round sockets with rarity rims. Hovering one shows the
  piece in plain lines. The stats panel is shorter (rows of 60) to make room.
- **Item card** (`GMItemCard`, shared by the Armoury, Spoils and the four-rarity sheet). Same language as the level-up cards:
  - Domain cloth, rarity frame, ember gold for Lordly and Ancient;
  - Ancient: crown plus the crest's crimson fire light;
  - name, "Helm, Tempered, Frost", pips, lines, the relic box.
- Icons are Synty HUD stand-ins by slot (Swords, Armor, Helmets, Gauntlets, Boots, Rings; Minerals for Grave-iron). No
  generated art.

## Shots (docs/shots/round19/ui/)
- **Armoury:** `armoury_compare.png`, `armoury_hover_new_slot.png`, `armoury_relic_ancient.png`, `armoury_temper_preview.png`,
  `armoury_ledger.png`, `armoury_drop_odds.png`, `armoury_from_pause_readonly.png`.
- **Spoils:** `spoils_turning.png`, `spoils_revealed.png`, `spoils_vault_choose.png`, `item_rarities.png` (one helm in all four rarities).
- **In battle and on the map:** `pickup_notice.png`, `map_loot.png`, `map_loot_vault.png`.
- **Build Sheet:** `build_sheet_gear.png`, `build_sheet_gear_hover.png`.

## For Core: what the UI reads (by name, all optional until they exist)
- **Gear lists:** `GameState.GearWorn` and `GameState.GearStash`: lists of GearView.
  - Fields read: `id`, `name`, `slot` (GearSlot or int), `rarity` (Rarity or int), `domain`, `noDomain`, `icon` (Sprite),
    `lines` (List<StatRow>), `signature`, `relic`, `source`, `isNew`, `better`.
  - Wanted extras: `temperLines` (the lines one rarity up, for the Temper preview), `canTemper` (false at the tier cap),
    `salvage`, `temperCost`. Without the last two the UI uses the brief's 1/3/9/27 and 5/15/45.
- **Currency:** `GameState.GraveIron` (int).
- **Ledger:** `GameState.Ledger`: one entry per item, with `id`, `name`, `slot`, `domain`, `relic`, `source` (plain words:
  "Falls from the lord of Marrowgate"), `owned` (bool[4]) and `icon`. The brief describes `Ledger` as strings
  ("defId:rarity"), and the UI cannot show unfound items from those. Please send entries for all 40, found or not.
- **Stat preview:** `GameState.HeroStatsIf` (List<StatRow> with now/next): the hero's rows if the hovered or selected piece
  were worn. Empty means no preview.
- **Map:** `ProvinceView.loot` (List<string>), in plain lines.
- **Requests** (`GameRequests`, each an Action taking a string id, or an int / GearSlot for TakeOff): `Equip`, `TakeOff`,
  `Salvage`, `Temper`, `ChooseSpoil` (int index), and one new: **`ToStash`**, for the Spoils "To the stash" button.
  If found pieces always go to the stash, it can be a no-op.
- **Events** (`GameEvents`): `GearFound(view, bool midBattle)` shows the notice; `SpoilsOffered(views, bool chooseOne)`
  shows Spoils. They are hooked by name, without expression compiling, so they are IL2CPP safe.
- **Drop odds:** the panel shows the brief's table as text. If Core's numbers differ, send `GameState.DropOdds` and the UI will read it.
- **Stash full:** the title says so. Spoils does not yet block "To the stash" when it is full (the brief's "salvage one
  first" step); tell the UI how Core wants that handled.

## Open
- Item art: stand-in icons until the owner approves generation.
- The hero turntable and the gear-on-hero swap come from HeroBody (another agent). The Armoury only shows the preview texture.
- The level-up cards, the War Belt and the world-map art are untouched.
