# UI state, round 24 (owner note 3: icons over the mobs in a March)

Lane: UI (Assets/Gravemarch/UI/** only). Brief: docs/briefs/r24_review_fixes.md, note 3. The lead approved the fix before anything was removed.

## What the icons were (player survey, before the fix)
Builds/Player_r24_ui with `-oldsitepointer -uiicons` (a shot and a log line every 12 s in battle, naming every overlay on screen).
Logs and shots: docs/shots/round24/ui/before_redwater (Cinder), before_mirewake (Pale), file ui_levelups.txt and icons_NN.png.

- **The site pointer** (GMObjectiveMarker: the red diamond with a flag, captioned SITE) was on the field in nearly every frame of both Marches. It was usually pinned at canvas y 380, on the road where the enemies walk. Example: before_redwater/icons_04.png, beside the demons next to the hero.
  - **Why:** in a March, Core's ObjectivePoint is never the site. It is the next road waypoint while marching (BattleMarch.cs:222), the nearest ambusher in an ambush (:216), and a living guardian at the site (:372). So even "over its target" put SITE on a road point or an enemy.
- **Place markers:** 0 in every March frame.
- **Rank markers:** only at the site, on the guardians (captain r1, elite r2). True, so kept.
- **Core A's side:** the ward curtain's Synty pictograms (eye, witch hat, pentagram, wand) read as icons over the ambush crowd. On the lead's decision, Core A replaced them with plain rune strokes. Core A also moved ObjectivePoint during an ambush to the wall's place on the road.

## Fix (approved by the lead)
- **In a March nothing is drawn on the field.** The site pointer's group is hidden.
- **A small gold arrow on the road bar's flag** turns toward the way on (the next waypoint's screen direction) and pulses gently. It shows while marching and hides during an ambush (objective text contains "AMBUSH") and at the site (Objective01 = 1), where the guardians wear their own rank markers.
- Holds and the shrine pointer are unchanged.
- `-oldsitepointer` brings back the round 23 pointer, used for the before shots.

Files:
- **Scripts/GMObjectiveMarker.cs:** the March branch; static SiteOffscreen and SiteDir; the `-oldsitepointer` switch.
- **Scripts/GMBattleHud.cs:** RoadSiteArrow().
- **Editor/GMUIBuilderBattle.cs:** a Site_Arrow node on Road_Site.
- **Scripts/GMUITestShots.cs:** the `-uiicons` survey.
- **Editor/GMUIBuild.cs:** PlayerR24UI, which builds into Builds/Player_r24_ui.

## Proof (player build Builds/Player_r24_ui, after Core A's Weapons start-up fix)
docs/shots/round24/ui/:
- **after3_redwater (Cinder) and after3_mirewake (Pale):** in all 28 survey frames, the objective marker is "not on field".
  - The road-bar arrow shows in the marching frames and is hidden in the ambush frames (road held at about 20%, 45% and 70%) and at the site.
  - Rank markers show only at the site.
  - Places: 0.
  - No exceptions in either player.log.
- **after3_redwater/icons_02.png:** an ambush; no icon over the demons.
- **after3_redwater/icons_04.png:** marching; nothing on the field, and the arrow is on the road bar's flag.
- **zoom_roadbar_before_after.png:** the road bar before (no arrow) and after (the arrow on the flag).
- **after3_hold_graven (a Hold):** unchanged. The Reliquary and altar places, the shrine when open, and the elite and Warden rank markers all show as before.

## Notes
- An earlier after run (after_redwater, after_mirewake, from before the change to "nothing on the field in a March") showed "SITE" landing on ambushers and guardians. That led to the change the lead approved.
- The War Belt caption "LORD'S SIGIL / SLAY THE LORD" stays (lead's decision).
