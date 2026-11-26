# UI state, round 23 (March road bar, 5:00/6:00 banners, province cards)

Lane: UI (Assets/Gravemarch/UI/** only). Brief: docs/briefs/r23_round1.md (UI section), spec docs/briefs/r23_step5_spec.md section 2.
Contract: Core A's round-23 names (Core/Contracts/GameContract.cs): BattleKind, Objective01, MarchWalls01, MarchWallsOpen, PursuitEnraged, and GameEvents.Banner.

## Proof: player build `Builds/Player_r23_ui` (built by GMUIBuild.PlayerR23UI through GMCoreBuild; not Build/)

Run: `Gravemarch.exe -autotest <dir> -battles 1 -seed 1 -autotestProvince <redwater|mirewake> [-marchstall] -uishots <dir> -uimarch`

| Item | Shot |
|---|---|
| March province card ("March · Treasure" + March sentence) | docs/shots/round23/ui/final_redwater/map_card_march_redwater.png |
| Hold province card ("Hold · Treasure", "Break the horde and open the vault.") | docs/shots/round23/ui/final_redwater/map_card_hold_cold_harrow.png |
| Road bar at the start (7%, three locks, site flag) | final_redwater/road_1_start.png |
| Road bar after wall 1 (24%, key on wall 1, two locks) | final_redwater/road_2_after_wall1.png |
| Road bar at the site (100%, three keys) | final_redwater/road_3_site.png |
| All three bars zoomed | final_redwater/zoom_road_bar_1_2_3.png |
| 5:00 small banner, Pale ("The dead are gathering behind you.") | final_stall_mirewake/banner_500_small_1.png |
| 6:00 big banner, Pale ("THE DEAD CLOSE IN!") | final_stall_mirewake/banner_600_big_2.png |
| 6:00 big banner, Cinder ("THE DEMONS CLOSE IN!") | p_stall_redwater/banner_600_big_2.png (one build earlier; big banner code unchanged since) |

The banner runs use Core's `-marchstall`, so the bot stands still long enough for the clock to reach 5:00 and 6:00. The road-bar runs are normal autopilot Marches.

## What changed (UI files)
- **Scripts/GMBattleHud.cs**
  - In a March, the HUD shows the road bar. The fill and the walker follow Objective01.
  - Three wall markers sit at GameState.MarchWalls01. If that array is empty, they fall back to 0.25/0.5/0.75.
  - Each wall shows a lock while closed and a gold key once MarchWallsOpen says it is open. If that array is empty, a wall counts as open once Objective01 passes it.
  - There is no clock in a March: the timer and its icon are hidden, and the label shows the road percent.
- **Editor/GMUIBuilderBattle.cs**
  - Three Road_Wall nodes: a diamond plate with a lock or key icon, 66 px.
  - The walker is drawn under the walls, so a wall's state always reads.
  - The old mile ticks are hidden.
- **Scripts/GMBannerView.cs**
  - An empty title with a subtitle (Core's 5:00 call) is the small banner. The title is hidden, and the line is set in the readable label face at 1.45x, centred in the band, in parchment, with the band at 0.8 scale.
  - All-capital titles stay the big banner.
- **Scripts/GMMapScreen.cs**
  - The Battle row reads "March · Treasure" or "Hold · Elite", from ProvinceView.battle + kind.
  - An attackable March shows the hint: "March: fight up the road to the site. XP comes only from what stands ahead. What follows you gives nothing."
- **Scripts/GMUITestShots.cs**: the `-uimarch` shots (map cards, road 1/2/3, banners).
- **Editor/GMUIBuild.cs** (new): `PlayerR23UI` builds the prefab and then the UI test player into Builds/Player_r23_ui.

## Lead review fixes (second pass)
1. **Readable banners.** Every banner title is now the readable label face, the one "MARCH TO THE HEX MUSTER" uses. It is in capitals, size 84 auto-sizing down to 52, with slight letter spacing. Blackletter is gone from banners, so "THE DEAD CLOSE IN!" can no longer read as "CLOSE IM". The province name in the top-left and the boss name keep blackletter. Change in Editor/GMUIBuilderBattle.cs (banner block).
2. **Objective never hidden.**
   - The objective label shrinks to fit: 980 wide, min size 28, no ellipsis. "BREAK THE GUARDIANS OF THE BLOOD MUSTER" now fits inside its plate with a margin.
   - The banner band moved down (y -470 to -680 on the 3840x2160 canvas), so it no longer overlaps the objective plate or the boss bar.
3. The test shots now catch every distinct banner once (`banner_other_*`), so the new face is checked across all of them.

Proof, from `Builds/Player_r23_ui` after the rebuild (docs/shots/round23/ui/):
- **v2_banner_sheet.png**: the band area of all 22 banner shots on one sheet.
  - The two 5:00 and 6:00 banners for both factions: v2_stall_mirewake/banner_500_small_2, banner_600_big_3; v2_stall_redwater/banner_500_small_2, banner_600_big_3.
  - March banners: Ambush, The Road Is Open, The Last Wall Falls, The Blood Muster Is Guarded, The Vault Is Yours.
  - Hold banners from Graven Hollow: A Shrine Wakes, The Captain Rises, Act II, The Warden Falls, The Reliquary Opens, The Reliquary's Guard.
  - Battle-start name banners.
  - All read cleanly.
  - Two shots (the_shrine_is_yours, the_blood_muster_is_guarded) caught the banner behind a level-up card screen. That is shot timing, not a UI fault: the same banner shows clear in road_3_site.
- **v2_redwater/v2_road_top.png**: the objective and road bar at the start, after wall 1 and at the site. The long site objective fits, and the banner sits below the plate.
- **Road bar shots:** v2_redwater/road_1_start, road_2_after_wall1, road_3_site.

The first-pass shots above (final_*, p_*) show the old blackletter banners and are kept for comparison.

## Notes for other lanes
- **Core:** in Redwater Ford (a Cinder March), the site win banner reads "THE DEAD FALL BACK" (v2_redwater/banner_other_the_dead_fall_back_6.png). In a Cinder battle it should name the demons.
- **Lead:** the word "Host" is still in player text I did not add: the province card's Faction row says "Cinder Host", and the map legend says "red line is the Cinder Host". Both come from Core's faction name.
- **Core A:** no contract change needed. PursuitEnraged is not used by the UI; the 6:00 banner carries it.
