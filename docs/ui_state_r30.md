# UI state, round 30

Brief: docs/briefs/r30_round.md, sections 4 and 1 (UI parts). Proof player: `Builds/Player_r30_ui` (GMUIBuild.PlayerR30UI, not Build/). All shots below were checked by eye. Paths are under docs/shots/round30/ui/.

## 4. The province card no longer runs off the screen (owner bug)
- **Fix (GMMapScreen.FitCard):**
  - The card never grows past the screen space (canvas height minus 40 top and 40 bottom, i.e. 2080 units).
  - The Attack button stays pinned to the card's bottom.
  - When the content is taller, the middle blocks (loot, Domains row, starting skills, Sigil) shrink together, down to 62%. Only past that does the whole card shrink.
  - The canvas scales by height, so every 16:9 and 16:10 resolution has the same space in canvas units.
- **Survey (`-uicards`):** 3 battles per resolution, so the cards grew. At every map visit it measured every province not held: the card's y range, its natural height against the space, the shrink factor, and whether Attack was on or off screen.
  - 613 cards measured, **0 with Attack off screen**.
  - The tallest cards were 2252 units naturally. They shrank to 87%, with Attack at y 39..101 of 1080 at 1920x1080.
- **Shots:** the tallest card of each type (March, Hold, Lord, Treasure, Arena, PaleKeep) at visits 1, 2 and 3: cards_1920x1080/, cards_2560x1440/, cards_1920x1200/, cards_1280x720/, cards_3840x2160/.
  - Checked: card_1920x1080_v3_Treasure_emberford.png (the full card: Domains row, 6 skills, Sigil, Attack at the bottom) and card_1280x720_v3_Arena_rimewatch.png.
- **Caveats:**
  - **3840x2160:** Windows clamped the 4K window to this monitor's 2560x1440, so that folder repeats 2560x1440. The canvas units, and so the layout, are the same at 4K.
  - **Pale Keep card:** it was locked in these runs, so it was short. An open one has the same blocks.

## 1. The Pale Keep HUD (banner-bearers)
Data names (agreed via the lead, added by Core A): BearerAlive, BearerPos, NextBearerIn, RegentBanners / RegentBannersBroken, Hexed, HexedLeft. The bearer's name bar is Core's BossName "Banner-bearer" / Boss01.

What the HUD shows:
- **Counter:** "Banners: N of 3" by the objective bar. The objective text is Core's (KILL THE BANNER-BEARER, then SLAY THE PALE REGENT in a duel or the final fight).
- **Timer:** "Banner-bearer coming: 0:09" as a gold second row under the objective while NextBearerIn > 0.
- **Bearer marker:** a grave-green shield mark (50 px) over the bearer while he lives. Off screen it is held at the screen edge with a grave-green arrow.
- **Hexed:** a violet plate above the health bar's left end: "Hexed: you take 20% more damage.  5 s".
- **Pale Keep card:** "Boss: The Pale Regent. Kill his three banner-bearers, then kill him." BREAK THE THREE BANNERS / BREAK THE NEXT BANNER no longer appear (Core's texts; checked in the log).

Proof: a Pale Keep run (keep/), won at 312 s, level 13, no exceptions. The timings, from keep/ui_levelups.txt:
- bearer 1 enters at 0:30, dies about 0:55, then a duel;
- next-bearer timer at 1:25, bearer 2 at 1:35, banner 2 about 1:55;
- bearer 3 at 2:40, final fight from 2:48;
- won at 5:12.

Shots:
- keep_v2/keep_0m20_timer.png: 0:20, no bearer; "Banners: 0 of 3" and "Banner-bearer coming: 0:09".
- keep/keep_bearer_offscreen_marker_t030.png: bearer 1 enters; the "Banner-bearer" bar, the green mark at the screen edge with its arrow, and Core's "A BANNER-BEARER COMES" banner.
- keep_v2/keep_bearer1_onscreen_t039.png: the green mark over him on screen, and the bar.
- keep/keep_duel_t055.png: the duel; SLAY THE PALE REGENT, "Banners: 1 of 3".
- keep/keep_next_bearer_timer_t085.png: the timer before bearer 2.
- keep_v3/keep_hexed_t007.png and keep_v3/zoom_hexed.png: the Hexed plate.

- **Timer size (lead's change):** "Banner-bearer coming: 0:09" is now 56 canvas units (about 28 px at 1080p) in the objective gold, with the plate's second row made taller to hold it. Proof: keep_v4/keep_0m20_timer.png, keep_v4/zoom_timer.png.
  - Why the first enlarge looked unchanged: it did apply, but 48 units on the 2160-tall canvas is only about 24 px at 1080p, barely more than the old 21 px. There was no auto-size or layout override.

## Files (UI)
- Scripts/GMMapScreen.cs (FitCard, Pale Keep line)
- Scripts/GMBattleHud.cs (RefreshRegent: counter, timer, Hexed)
- Scripts/GMArena.cs (bearer and Hexed reads)
- Scripts/GMRankMarkers.cs (bearer marker)
- Scripts/GMUITestShots.cs (`-uicards`, `-uir30`)
- Editor/GMUIBuilderBattle.cs (Hexed plate)
- Editor/GMUIBuild.cs (PlayerR30UI)
