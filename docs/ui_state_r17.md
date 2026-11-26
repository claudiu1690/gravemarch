# UI state, round 17 (2026-11-19)

Built into `Assets/Gravemarch/UI/GMUIRoot.prefab` and shot with `GMUIHarness17` into `docs/shots/round17/`
(README.txt there lists every frame). Not checked in the real exe; nothing built into Build/ or Builds/.
Re-run: `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/RunUnity.ps1 -Method GMUIHarness17.BuildAndShoot -Log docs/ui_r17.log`

## Note 4: bar fills spilling past the frames (done)
- Cause: every HUD bar (`GMUIBuilder.Bar`: health, experience, objective) put a plain rectangle fill under
  `Frame_Bar_18`, whose pointed ends are 220 units long, so the rectangle ran out past the points. Synty's boss bar masked
  its fill with the bar's OUTER shape, so the red ran past its points too.
- Fix: `Editor/GMUIMasks.cs` cuts a mask from the frame sprite's inner opening (flood fill from the centre, grown 3 px
  under the bevel) and saves it as a sprite with the frame's size, slice borders and PPU
  (`Assets/Gravemarch/UI/Art/Masks/*_Inner.png`). `GMUIBuilder.FillSpan` lays it over the frame's exact rect as a stencil
  Mask; the fill sits in a span from the opening's left tip to its right tip, so 0..1 runs tip to tip at any bar length.
- Applied to: health, experience, objective (`Bar`), the boss / champion bar (Synty slider hidden, our own masked fill
  in `hud.bossFill`), and the result screen's damage-by-skill bar (now framed like the HUD bars).
- Checked at 3%, 50% and full. The options volume slider (Synty) was checked low and full: no spill. The march road
  bar has no frame and the sockets / flask / sigil fills use the same sprite as their frame, so they cannot spill.
- Shots: `zoom_bars_health_xp.png`, `zoom_bars_objective.png`, `zoom_bars_boss.png`, `zoom_bars_result.png`
  (each with BEFORE rows from ui9); full frames `bars_after_003/050/100.png`, `bars_after_result.png`,
  `bars_after_options_low/full.png`.
- Small leftover: at full, the boss fill stops a few units short of the frame's right point (dark sliver).

## Note 11: level-up header (done, per brief section E)
- Own header group (no Synty prefab): "LEVEL UP" centred at y -70, diamond (Diamond_01_Background + Diamond_05, 220 drawn)
  centred at y -240, 30+ units clear between them. Soft menu glow behind the diamond.
- Number and caption are centred by their DRAWN glyphs: `GMUIStyle.CentreInk` (reads `textBounds` after
  `ForceMeshUpdate`), called from `GMLevelUpScreen.SetLevel`. Font 96, auto-size to 64 for three digits.
- Shots: `zoom_header_levels.png` (levels 2, 9, 14, 100 with a debug centre cross), `zoom_header_before_after.png`,
  full frames `header_level_*.png`.
- HUD: there is no level badge on the HUD (the level is plain text "Level 14" left of the health bar), so no centring bug there.

## Section A: card backgrounds (both options built, switchable)
- `GMCard.BackgroundOption` (static): 0 = round 16 look (still the default in the prefab, as the brief says not to build
  either until the owner picks), 1 = Domain cloth + type emblem, 2 = kind is the background. One line to switch.
- Both: Box_01 in the deep top colour, Gradient_Vertical_01 in the bottom colour, vignette #080408 70%, no mottle; emblem by
  Form behind the icon (accent 14%); icon plate shape by Form (Strike diamond, Projectile triangle point up, Zone ring,
  Ward shield, Passive pentagon); gold frame on MASTERY / EVOLUTION / KEYSTONE; tags UPGRADE / MASTERY / PASSIVE.
  Option 2 also fills the Domain foot with the Domain's top colour and changes the legend's second line.
- Iron colour clash (BuildData.DomainColour orange vs GMUIStyle.DomainColor steel blue): cards use GMUIStyle's steel blue.
  **Core: please align BuildData's Iron colour, or tell the lead which one wins.**
- Shots for the owner: `cards_option1.png`, `cards_option2.png` (in context, 3 cards), `cards_option1_sheet.png`,
  `cards_option2_sheet.png` (six cards: Iron Strike upgrade, Frost Projectile new skill, Hex Zone mastery, Blood Ward
  upgrade, Bone Strike new skill, a passive with no Domain), and `cards_before_round16_look.png` for comparison.
  Card names are the brief's; numbers are the brief's examples or placeholders. The Rime Lance sentence is placeholder text.

## Section C, UI side (done, driven by fake data)
- Card: 1000 x 1240, top edge 440 below the screen top (clear of the header and of the War Belt sockets). Title,
  subtitle, sentence (2 lines, hidden when empty: the number rows then move up), up to 3 rows "label ... value";
  an upgrade shows `old → new` (old #B9A88C, new #58E0A0).
- Pause: Build Sheet now reads YOUR DOMAIN POINTS, YOUR SKILLS (icon, name, every number on one line, runes on the
  right), YOUR PASSIVES (plus the keystone line). The sheet ends 480 above the screen foot so the sockets stay clear.
- War Belt hover: the six sockets sit in a nested canvas that is lifted above the dim (and gets a raycaster) only while
  paused or levelling up, not while Options is open; in battle no pointer target and no panel. Hovering shows
  `GMSkillTip` (name, numbers, runes) above the socket on its own top layer.
- Shots: `pause_your_skills.png`, `hover_paused.png`, `hover_levelup.png`, `hover_battle_none.png`.

## Needed from Core (contract additions; UI already reads them by name, no UI change needed when they land)
- `CardView.stats` and `SkillView.stats`: `List<StatRow>`, `StatRow { string label; string now; string next; }`
  (ready-made text with units, e.g. label "Damage", now "52", next "65"; next "" = no change; a value that is words,
  e.g. "Every 3rd swing", is shown without its label on the pause line). Optional `unit` field is also understood.
  Floats are also accepted for now/next (formatted to at most 2 decimals).
- `CardKind.Mastery` (or `Capstone`) and `CardKind.Passive`; `SkillLevel` (or a new `Upgrade`) shows as UPGRADE.
- `CardView.noDomain` (bool) for passives that belong to no Domain (umber card, no Domain foot).
- `GameState.Passives` (`List<string>`, plain lines like "All damage +20%") for YOUR PASSIVES.
- Card subtitles per brief C ("More damage", "New skill", ...), never "Level 5 of 5".

## Files (UI only)
New: `Editor/GMUIMasks.cs`, `Editor/GMUIHarness17.cs`, `Scripts/GMSkillStats.cs`, `Scripts/GMSkillTip.cs`,
`Art/Masks/*_Inner.png`.
Changed: `Editor/GMUIBuilder.cs` (Bar, FillSpan, BuildSkillTip call), `Editor/GMUIBuilderBattle.cs` (boss fill, sockets
canvas and hover targets, level-up header, MakeCard), `Editor/GMUIBuilderMenus.cs` (result bar, pause sheet, build row,
tip panel), `Scripts/GMCard.cs`, `Scripts/GMLevelUpScreen.cs`, `Scripts/GMUIStyle.cs` (tags, palettes, CentreInk),
`Scripts/GMBattleHud.cs` (socket lift), `Scripts/GMSkillSlot.cs` (hover), `Scripts/GMBuildRow.cs`,
`Scripts/GMPauseScreen.cs` (passives), `Scripts/GMUIRoot.cs` (skillTip field, OverlayOpen in Apply; the F11/Alt+Enter
block and GMOptionsScreen untouched).

## Open
- Owner picks option 1 or 2; then set `GMCard.BackgroundOption` default and drop the other option's code.
- Section D (Core data) skipped as instructed.

---

# Round 17b: cards v2 (owner picked option 1; brief docs/briefs/r17_cards_v2.md), 2026-11-19

Built into the prefab, shot with `GMUIHarness17b.BuildAndShoot` into `docs/shots/round17b/` (README.txt lists them).
Option 0 and 2 code is removed; `GMCard.BackgroundOption` stays at 1 only for old callers. Variants switch with
`GMCard.FrameVariant` (0 = A, frame grows with rarity; 1 = B, one frame, rarity is metal and fire). The prefab defaults to A.
Old `GMUIHarness17.CardOptions` now renders option 1 three times; don't use it for card comparisons.

## What is in
- Frames: Medium_02 / Large_04 / Large_06 sliced with pixelsPerUnitMultiplier 1.04 / 1.6 / 1.15 so each bar is ~46 units
  (bars measured on the sprites: 48 / 74 / 53 px), offset so the bar's outer edge sits on the card edge. Domain metal tints
  as in the brief; their `_Background` as a drop shadow (#05030A 85%, 10 down).
- Cloth: Body, Lit pool, lower fall-off, grain (multiply), wear (additive), Form emblem 18%, Domain sigil watermark 9%,
  vignette in Edge colour, edge burn, corner brackets in metal 55%. Clipped by a RectMask2D 20 units inside the card
  (under the 46-unit bar) rather than a GMUIMasks stencil: the three frames' openings are plain rectangles.
- Stat panel always drawn (Edge 78%, Accent rim 28%, rules between rows); 1 row = hero number (label on top, value 110).
  Domain foot in Edge 90% with an Accent 40% top rule. Divider Line_Horizontal_02 in Accent 75%.
- Rarity: `GMSkillStats.Rarity` reads `CardView.rarity` when Core adds it; until then Mastery/Capstone/Evolution/Keystone
  = Legendary, Rune = Rare, the rest Common (the brief's count-upgrade Rares need Core's field).
  Common: dark tag with kind-coloured text and rule. Rare: solid tag, inner rule, accent glow 0.22-0.38 on 3.2 s.
  Legendary: ember-gold frame, crown (Curlicue_10, rises 70 above the card so it clears the level diamond), foot piece,
  wide gold tag with flanks, glow outer #FF9A2E 0.40-0.70 + inner #FFF1D0 0.35-0.55 on 2.4 s, sheen every 4 s over the
  frame metal only, 12 embers up the sides (behind the card, never over text), fire-light pool, 0.35 s landing pop and flash.
  Each card has its own nested Canvas so the per-frame effects rebuild only that card. All on unscaled time.
- Keystone (Legendary): gold tag like Mastery, with a #FF6A3C rule under the text so it differs from Mastery.

## Deviations from the brief (judgement calls after rendering)
- `G/Gradient_Outwards_Solid_01` is a horizontal band (bright middle column, dark sides, opaque everywhere), not a radial:
  the Lit pool uses `FX/Glow_01` as the brief's fallback.
- `M/Frame_Box_Small_02` does not exist; it is in `General/`, a rough white ink outline with NO slice border. Used as a
  copy, `Art/Cards/GM_PanelRim.png`, with a 36 px border (Synty's file untouched).
- `M/Frame_Brackets_02`: fine as named (four corner pieces, slice border 240 already set); drawn at multiplier 2.2.
- `M/Frame_Box_Medium_02_Background` is an opaque plate, not an edge mask: as the "edge burn" it would darken the whole
  card by 45%. The edge burn is a generated sliced soft edge (`GM_CardEdgeBurn.png`) instead.
- Synty's `SyntyStudios/UI/Multiply` shader samples its own `_Sprite` texture, not the Image sprite: the grain uses
  its own material `Art/Cards/GM_CardGrain_Multiply.mat` with `_Sprite` = the grain.
- Grain range deepened from 0.62-1.0 to 0.5-1.0 (mean 0.85): at the brief's strength it barely showed at 1080p.
  Weave lines every 4 px, not 3 (3 does not tile in 512).
- Legendary inner rule at 50%, not 80%, and 2 units: at 80% it read as a stark white box.
- Glow: a generated sliced soft box (`GM_CardGlow.png`, long falloff) instead of a stretched Glow_01, so it hugs the frame;
  the first render with a short falloff read as a flat orange slab.
- Sheen (Gem_Sheen_01) is stencilled to the frame metal: across the whole card it read as shards of glass over the text.
- Stat font sizes are in our canvas units (3 rows 44/52, 2 rows 48/60, hero 44/110), not the brief's points.
- Gold on Bone: ember gold on the ochre Bone card holds (the dark frame shadow and the inner rule separate them), so
  Bone keeps the same glows as the rest.

## Frame time
Editor batch mode, CPU only: three Legendaries animated plus the canvas rebuild = 0.35 ms per frame (300 frames).
Not measured in the player.

## Needed from Core
- `CardView.rarity` (int: 0 Common, 1 Rare, 2 Legendary) per brief section 3, including the count-upgrade Rares
  and the passives Splinters and Second Wind.

## Files
New: `Editor/GMUIBuilderCards.cs` (MakeCardTextures, MakeCard), `Editor/GMUIHarness17b.cs`,
`Art/Cards/GM_CardGrain.png`, `GM_CardWear.png`, `GM_CardGlow.png`, `GM_CardEdgeBurn.png`, `GM_PanelRim.png`,
`GM_CardGrain_Multiply.mat`. Changed: `Scripts/GMCard.cs` (rewritten), `Scripts/GMUIStyle.cs` (Lit/Body/Edge/Metal
palettes; round 17 option palettes removed), `Scripts/GMSkillStats.cs` (Rarity), `Editor/GMUIBuilderBattle.cs` (old MakeCard removed).

## Round 17b follow-up (owner picked variant A), 2026-11-19
- Variant A is the only look: `GMCard.FrameVariant` and variant B are removed; the frame is chosen by rarity
  (Medium_02 Common, Large_04 Rare, Large_06 Legendary). `GMUIHarness17b` shoots variant A only; the b_ shots are deleted.
- The inner rule is now Legendary only (50%, 2 units). On Rare cards it read as a debug outline (lead's review), so it is dropped there.
- Prefab rebuilt and re-shot (docs/ui_r17b_e.log, no errors): docs/shots/round17b/a_*.png, zoom_*.png, legendary_*.png/gif,
  before_after.png. Not checked in the player.

## Three-act battles: HUD hooks (round 17, after Core's docs/core_state_r17.md "UI hooks"), 2026-11-19
- **Event pips** on the hold bar from `GameState.EventTimes` / `EventNames`. There are up to 12 pips, spanning the bar's opening tip to tip at time / battle length (RunTime + ObjectiveTimeLeft, else 6:00).
  - Passed pips go dim.
  - The next pip is drawn larger and named under it in plain words ("The Warden in 0:30", "A shrine in 0:30").
  - Colours: Warden red, Shrine and the end gold, the rest bone.
  - Only one label is shown at a time, to keep it uncluttered. There is no hover, because in battle the mouse aims.
  - The objective plate grows one line only when there are events. Marches show no pips.
- **Shrine prompt:** while `ShrineActive`, a plate under the objective reads "Shrine: 17 / 25 kills" with "0:32 left" in gold, beside a shrine icon. The existing objective marker points at `ObjectivePoint` with the shrine icon and the word SHRINE (SITE otherwise).
- **Act banner and the Warden:** both come through the existing banner and boss bar and look right. No change.
- The War Belt is untouched.
- **Files:** `Scripts/GMBattleHud.cs` (RefreshEvents, RefreshShrine, EventWords), `Scripts/GMObjectiveMarker.cs` (shrine caption and icon), `Editor/GMUIBuilderBattle.cs` (pips, label, shrine plate), and the new `Editor/GMUIHarnessActs.cs`.
- **Shots** (docs/shots/round17/):
  - `hud_acts_battle1_pips.png`, `hud_acts_battle1_pips_later.png`, `hud_acts_battle2_pips.png`
  - `hud_acts_act2_banner_warden.png`
  - `hud_acts_act2_shrine.png` (marker at the edge), `hud_acts_act2_shrine_onscreen.png`
  - The prefab was rebuilt (docs/ui_r17_acts.log, no errors). Not checked in the player.
- In battle 2 an archer pip shares its time with the second shrine (4:30) and with the elites (5:15). Those pips sit on top of each other and the label names the first one. That is fine for now; Core could merge them if it wants one word.

---

# Round 17c: Build Sheet redesign (brief docs/briefs/r17_build_sheet.md), 2026-11-19
Both layouts are built into the prefab, switchable with `GMPauseScreen.Layout` (0 = A "War Table", the default; 1 = B "Marshal's Ledger").
The second ground for comparison is `GMBuildSheet.VioletGround`. Shots: `GMUIHarness17c.BuildAndShoot` into docs/shots/round17c/
(README.txt there lists every frame and marks the placeholder data). Not checked in the player.

## What is in
- Pause screen: the Paused menu (800 x 1100 at -1440, -40) and the Build Sheet (2800 x 1580 at 440, 190; its foot 480 above
  the screen foot) on a scorched-oak ground (card cloth stack in Lit #4A3014 / Body #2A1A0C / Edge #0E0804) with the
  Large_04 star frame in umber bronze. Header "Your Build", place line, bronze divider; section titles with a bronze bar.
- Skill tile = a small card (`GMSkillTile`): Domain cloth, Medium_02 frame in Domain metal x 0.85, Form plate, upgrade
  pips, name, number panel (rows from `stats`), foot with the Domain on the left and, only when the skill has runes, gold
  diamonds with their names on the right. Mastery or evolved = Legendary tile: Large_06 ember gold, "Mastery: <name>"
  line, half-strength glow (0.20-0.35 on 2.4 s). Layouts: A small 860x310 (4-6 skills, 3x2, empty sockets), A tall
  860x650 (1-3 skills, with the sentence), B small 865x290 (2x3), B wide 1760x290 (1-3, sentence on the right).
- Hover or gamepad focus (tiles are Selectables): the tile lifts 6, its rim goes to 60%, the matching War Belt socket
  lights (and hovering a socket lights its tile). The restyled `GMSkillTip` opens beside the tile: Domain Edge fill
  (fully opaque), accent rim, 620 wide, with name, sentence, every number row, the Mastery sentence and runes.
  `GMHoverTip` gives the same panel with plain text for banners, chips, stat rows and medallions.
- A: Domain banners only for Domains with points (compact under 600 wide), "No points yet: ..." line, skills, passive
  chips (one row of two-line chips for 1-3 or 4, else up to three rows of 64, "+N more" past the cap), keystone plaque
  in the right column.
- B: YOUR STATS panel (rows from `HeroStats`; value green when `changed`, 55% when `atBase`), Domain medallions 3x2
  (45% at zero), skills, passive medallions with their value ("+20%"), keystone medallion at the right end.
- New script files: `GMBuildSheet.cs`, `GMSkillTile.cs`, `GMCloth.cs`, `GMHoverTip.cs`; `GMSkillTip.cs` rewritten;
  `GMPauseScreen.cs` rewritten (the old rows and ranks are gone; `GMBuildRow.cs` is no longer used). Builder:
  `Editor/GMUIBuilderSheet.cs` (BuildPause, the tile, the tip); the old BuildPause, BuildRow and BuildSkillTip were removed from
  GMUIBuilderMenus.cs. Harness: `Editor/GMUIHarness17c.cs`.

## Fields the UI reads (by name; the harness fakes them with GMSkillStats.FakeField / FakePassiveItems / FakeKeystoneItems / FakeHeroStats)
- `SkillView.stats` (List<StatRow> label, now, next), `effect`, `runes`, `level` (pips), `evolved`, `domain`, `form`, `icon`, `id` (link to the socket).
- `SkillView.mastery`: Core's bool (Mastery taken). A string is also accepted (then it is the name).
- **`SkillView.masteryName` (string): needed from Core**, for the line "Mastery: Grave Pulse". Without it the tile says "Mastery".
- `SkillView.masteryEffect` (string): the tooltip's Mastery sentence.
- `GameState.PassiveViews` (List<PassiveView>: name, line, domain, noDomain; `icon` is a string key and is not used yet:
  the chip shows the Domain icon, or a generic one when noDomain). If it is empty, `GameState.Passives` (plain lines, umber chips) is used.
- `GameState.Keystones` (List<PassiveView>: name, line). The fallback is `GMPauseScreen.Keystones` (names only).
- `GameState.HeroStats` (List<StatRow>: label, now). Optional extras the UI reads when present: `source` (hover text),
  `domain` (icon), `changed` (green), `atBase` (55%). Core's StatRow has none of these yet. Until it does, the stat's
  icon comes from its label (Damage = Iron, Attack speed / Life steal = Blood, Critical = Hex, Area / Slow = Frost,
  Projectile = Bone), and the hover says "Your base value." when there is no source.
- `GameState.DomainPoints`, `DomainStats` (banner line, "Now:"), `DomainStatEach` ("Each point:").
- Runes: the foot draws them only when `SkillView.runes` has entries (the lead is checking whether runes are in the game).

## Checks
- Smallest text on screen: 32 units (16 px at 1080p): auto-size floor on tile rows, chip lines and the compact banner line.
- Frame time (editor, batch, CPU): opening the full build (Refresh plus the first canvas build) about 6-10 ms once; each
  frame after (Legendary glow plus the canvas rebuild) about 0.09 ms.
- Bone tiles separate from the oak ground through the ivory frame and their lit pool. On the violet ground the only Hex
  tile is the Legendary one, whose gold frame separates it; a Common Hex tile on violet was not rendered.
- Fixed after rendering: the tooltip leaked the sheet through at 96% (linear colour), so it is now fully opaque. The
  rune diamond glyph is missing from the font, so the gems are images. The tall tile's number panel was crushed and was re-laid out.
- Reads a bit empty: layout A at the start of a battle (2 tall tiles left-aligned, empty right half, "No passives yet").

## Round 17c follow-up: the owner picked layout B, "Marshal's Ledger" (2026-11-19)
- B is now the only layout. Layout A's code is removed:
  - `GMPauseScreen.Layout`;
  - A's banners, chips and keystone plaque, and `RefreshA`;
  - the A tile modes in `GMSkillTile` (only SmallB and WideB remain);
  - `BuildSheetA` in the builder.
- Passives stay B's icon strip with hover text. B has no room for A's chips.
- **Ground, until the owner picks** (`GMBuildSheet.Ground`, default 0):
  - 0 = the oak / umber ground with the restyled Paused menu (round 17c);
  - 1 = the round 16 purple, built the same way as round 16 (`GMUIBuilder.Cloth`): textured indigo banner cloth with mottle, sigil watermark, crimson wash and vignette; the gold Frame_Box_Large_05 border; on the Paused menu the crimson rail and the March Standard crest. Recessed panels go indigo.
  - Both grounds are in the prefab (`Ground_Oak` and `Ground_Purple` under each panel), and Refresh shows one.
  - The old night-violet tint (`VioletGround`) is gone. `a_full_violet.png` is obsolete: it only tinted the oak stack.
- Shots (docs/shots/round17c/, prefab rebuilt, docs/ui_r17c_i.log clean):
  - `b_oak.png` and `b_purple.png`: the full build on each ground;
  - B's check set re-shot: `b_early.png`, `b_mid.png`, `b_full.png`, `b_hover.png`, `b_hover_passive.png`, `b_hover_stat.png`, `zoom_tile.png` (B tiles at 200%).
  - The `a_*` shots are from before the pick.
- On the purple ground the round 16 gold border's spikes reach the screen's top and right edges, and the sheet's lower border touches the "FIRING ON THEIR OWN" caption. Round 16's sheet was smaller (1900 x 1500). If the owner picks purple, the sheet border needs pulling in.
- Frame time (editor, CPU): about 6.6 ms to open the full build, then about 0.06 ms per frame.

## Round 17c final: dark oak is the only ground (owner's pick), 2026-11-19
- The purple ground and its switch are removed (`GMBuildSheet.Ground`, `PurpleGround`, the oakOnly / purpleOnly lists).
  The Paused menu and the Build Sheet (layout B) are on dark oak only. Prefab rebuilt and shots re-made
  (docs/ui_r17c_j.log, no errors). `b_purple.png` stays in docs/shots/round17c/ as a record of the comparison.
- **Clash to fix later (not restyled yet, as asked):** the Options overlay opened from the oak Paused menu is still the
  round 16 purple banner panel, with its crimson rail and crest. It clashes with the oak menu and sheet.
  Shot: docs/shots/round17c/overlay_options_from_oak_pause.png.
  - The War Belt sockets drawn over it in that shot are a harness artefact. The shot skips the HUD refresh that un-lifts
    them; in the game GMBattleHud un-lifts them every frame while Options is open.
  - Credits cannot be opened from the pause menu (only from Title), so it does not clash there. It is the same purple
    panel on the title screen.

**For Core: UI round 17 is done.** The prefab `Assets/Gravemarch/UI/GMUIRoot.prefab` is rebuilt and compiles clean,
ready for the player build into Builds/Player_r17. Fields the UI wants from Core are listed above. The open one is
`SkillView.masteryName`; the optional extras on the HeroStats rows are `source`, `domain`, `changed` and `atBase`.

---

# Round 17d: every menu is dark oak (owner: "one family"), 2026-11-19
The prefab is rebuilt (docs/ui_r17d_after2.log, no errors). Shots are in docs/shots/round17d/: `before_*` (the prefab before this
change), `after_*`, and `pair_*` (before beside after). Not checked in the player.

## What changed
- **New `GMUIBuilder.OakPanel`:** the oak cloth stack plus a bronze frame with its drop shadow. Large panels use the
  Large_04 star frame; small ones use the Medium_02 plate, the same as the Paused menu and Build Sheet. `BannerPanel`,
  `CrimsonPanel` and `SkullPanel` now all build oak panels. The crimson rail and the panel crest are gone with the purple;
  the result screen keeps its own crest.
  - Title menu: small plate.
  - Options (from title and pause), Credits, the result screen and Create Hero: large star frame.
- **Map plates** (`Texture()`): oak grain, wear, a dark foot, a vignette and bronze rules. Re-tinted to oak:
  - the hero, Domain points, legend, province panel and hint plates;
  - the panel rows, the starting-skill and Sigil blocks, the reward chips and the tag chips;
  - the locked-province tag and its legend chip (umber), the empty danger pips, the disabled Attack button.
  - The "Yours" steel blue, the gold "open to attack" and the world-map art are unchanged.
- **Create Hero:** the arch's backing and glow are warm; the name and picker plates are oak.
- **Result screen:** stat tiles and the reward plate are oak. The defeat veil is a dark warm veil, not cold navy. The defeat
  stamp and Continue plate are umber, not plum.
- **`Brand()`:** neutral dark kit backs (Synty settings rows, buttons, sliders) now take the oak body colour. Inside the
  battle HUD, damage numbers and banner they keep the old indigo, so the approved HUD is unchanged.
- **The dim behind Pause, Result and Level-up** is warm dark instead of violet. This also changes the backdrop behind the
  level-up cards; the cards themselves are untouched.
- **Not touched:** the in-battle HUD (War Belt, objective, boss bar), the level-up cards, the world-map art, and the title
  backdrop render.

## Shots (docs/shots/round17d/)
Pairs: `pair_title.png`, `pair_title_options.png`, `pair_credits.png`, `pair_create_hero.png`, `pair_map_selected.png`,
`pair_map_nothing_selected.png`, `pair_pause.png` (already oak), `pair_pause_options.png`, `pair_result_won.png`,
`pair_result_lost.png`. Full frames: `before_*.png` and `after_*.png`. The harness is `Editor/GMUIHarness17d.cs`
(ShootBefore, BuildAndShootAfter).

**For Core: UI round 17 is done.** The prefab is rebuilt and compiles clean, ready for the player build.

## Round 17d final: rail and crest back (owner), 2026-11-19
- The crimson rail and March Standard crest (round 16 crimson and metal, as on the result screen) are back on the Title menu,
  Options (from title and pause) and the Paused menu (`GMUIBuilder.CrestRail`). Credits, Create Hero and the Build Sheet have none.
- The old brass metal sits well with the oak bronze, so it is not re-tinted.
- Shots: docs/shots/round17d/after_title_crest.png, after_title_options_crest.png, after_pause_crest.png. The empty stat panel
  and empty number rows in after_pause_crest come from the harness: GMUIFake has no `stats` or `HeroStats`, and Core fills them in the game.
- The prefab is rebuilt (docs/ui_r17d_crest.log, no errors).

**UI done, ready for the player build.**
