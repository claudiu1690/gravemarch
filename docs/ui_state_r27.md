# UI state, round 27

Lane: UI (Assets/Gravemarch/UI/** only). Brief: docs/briefs/r27_round3.md ("UI"); spec docs/briefs/r27_round3_spec.md sections 3 to 5, and r23_step5_spec section 8.

**Proof player:** `Builds/Player_r27_ui` (GMUIBuild.PlayerR27UI through GMCoreBuild; not Build/), run with `-uir27`. All shots are under docs/shots/round27/ui/.

## 1. Main-menu overlay for Core B's three renders (sent to Core B)
Today's title menu at the spec's positions (section 5), title "GRAVEMARCH":
- the same Synty menu button, label font, dark oak panel with the crimson crest rail, and the logo style;
- today's order: Continue (shown selected), New Game, Options, Credits, Quit.

| File | For |
|---|---|
| menu_overlay/overlay_left_AB.png | renders A and B. Title x 96, y 120; column x 96 to 516, first button y 560, 64 high, 12 apart |
| menu_overlay/overlay_right_C.png | render C. Column x 1404 to 1824, first button y 520; title right-aligned above it (y 200 to 350) |
| menu_overlay/*_preview.png | the same over dark grey (checked by eye) |

- Both PNGs are 1920x1080 with real transparency (taken from a black/white render pair).
- Live prefabs: Assets/Gravemarch/UI/MenuOverlay/MenuOverlay_Left.prefab and MenuOverlay_Right.prefab.
- Generator: Editor/GMMenuOverlay.cs (`-Method GMMenuOverlay.Run`).

## 2. Domains for this battle (province card)
- **When it shows:** while Core A's `BattleDomainPool` holds four or more.
- **Layout:** the caption "DOMAINS FOR THIS BATTLE", then Domain chips three to a row (icon, name, Domain colour), a tick on the three chosen and the rest dimmed, and the line "Your cards and opening hand come only from these three."
- **Picking:** clicking another chip drops the oldest pick (as the starting skills do). It always sends exactly three through `ChooseBattleDomains`, and the starting skills re-filter at once.
- **Shots:**
  - v2_regent_swap/map_domains_before_swap_pale_keep.png → map_domains_after_swap_pale_keep.png: Bone, Frost, Hex, then Iron clicked, giving Frost, Hex, Iron. The skill list changes to match.
  - regent/map_domains_row_blackfen.png: the row on the Pale Keep card (the file name is from a selection race).
- **Chosen vs not chosen (lead's fix):**
  - A chosen chip is filled in its Domain's colour, with a bright coloured edge, a white icon and name, and a white tick in a dark badge. The tick is drawn from two bars, because the owned packs have no check sprite.
  - A chip not chosen has no fill, a faint edge, and a greyed icon and name.
  - Proof: v7_domain_chips/zoom_domain_row_before_after.png. Before: Bone, Frost, Hex chosen, Iron off. After clicking Iron: Bone off, Frost, Hex, Iron chosen.
  - Full frames: v7_domain_chips/map_domains_before_swap_pale_keep.png and map_domains_after_swap_pale_keep.png.
- **Card filter:** in the final build both battles offered cards only from the three.
  - v3_domains (marrowgate, -domains bone,frost,hex): 11 offers, 9 Bone, 9 Frost, 9 Hex, 9 Domain-less, 0 outside.
  - v3_regent (pale_keep): 11 offers, 0 outside.
  - The log is in ui_levelups.txt ("offer L..").
  - Earlier builds offered Iron outside the chosen three. Core A fixed that after my report.

## 3. The Pale Regent (Core A's battle, UI text and HUD)
- **Banners broken: N of 3** on the objective plate's second row, from `RegentBanners` / `RegentBannersBroken`. It goes when the third banner falls.
  - v3_regent/regent_banners_*.png
  - v2_regent_swap/regent_banners_0/1/2/3_of_3_*.png
- **Warded:**
  - It floats in grave green from `PlaceEvent("warded")`, one at a time (several hits at once stacked into a garbled line), 1.2x size.
  - With a boss bar up, it is kept below the boss bar and the objective plate's row, so it never tucks under the HUD.
  - v5_regent_warded/regent_warded.png, zoom_regent_warded.png.
- **Shown as Core sends them (checked in the shots):**
  - the boss bar "The Pale Regent";
  - the objectives BREAK THE THREE BANNERS / SLAY THE PALE REGENT;
  - the opening banner "The Pale Keep: The Pale Regent holds the Keep. Break his three banners, then kill him.";
  - THE REGENT COMES DOWN, THE PALE REGENT STANDS ALONE, THE PALE REGENT HAS FALLEN (regent_banner_*.png).
- **Runs:** the Regent was won in every run (e.g. v3_regent: 359 s, level 12), with no exceptions.
- **Not in the shots:** no shot catches the "Oath-bearer" boss-bar name.

## 4. The Pale Keep card
"Boss: The Pale Regent holds the Keep. Break his three banners, then kill him." (on the card in the map shots above).

## "Colossus" search of the player build
- A byte search of Builds/Player_r27_ui finds no player-readable "Colossus".
- What remains is internal names:
  - the enemy id `colossus` and its model asset name `Colossus`, whose display name is "The Pale Regent";
  - the item id `colossus_heart`, displayed as "The Regent's Heart";
  - material names `enemy_Colossus*`.

## Files (UI)
- **New:**
  - Editor/GMMenuOverlay.cs (+ Assets/Gravemarch/UI/MenuOverlay/*.prefab)
- **Changed:**
  - Scripts/GMMapScreen.cs (Domain row, ToggleDomain, Pale Keep line)
  - Editor/GMUIBuilderBattle.cs (Domains block)
  - Scripts/GMBattleHud.cs (RefreshRegent)
  - Scripts/GMArena.cs (Regent reads)
  - Scripts/GMPlaceMarkers.cs (Warded colour, size, one at a time, kept below the HUD)
  - Scripts/GMUITestShots.cs (`-uir27`, `-uiswap`)
  - Editor/GMUIBuild.cs (PlayerR27UI)

## Passed to other lanes (all fixed)
- **Core A:** Iron cards were offered outside the chosen three, and BattleDomains could show a set other than the battle's own.
- **Core B:** GMR27Menu.cs didn't compile, which blocked builds.
