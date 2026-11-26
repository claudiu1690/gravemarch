# UI state, round 31

Brief: docs/briefs/r31_round.md ("UI"), owner notes 15 and 17 (r31_owner_review.md); then, at the lead's request,
the UI part of docs/briefs/r31_rounds_spec.md (The Rounds, section 5). Proof player: `Builds/Player_r31_ui`
(GMUIBuild.PlayerR31UI, not Build/). `Builds/Player_r31_ui_b` was an intermediate test build (can be deleted).
All shots are under docs/shots/round31/ui/ and were checked by eye.

## 1. Note 15: Domains for this battle is a plain toggle
- **Click an off chip:** it switches on. **Click an on chip:** it switches off. At most three on.
- **A fourth:** a click on an off chip while three are on changes nothing; the line "Three Domains at most. Switch one
  off first." shows under the chips (amber, 4 s).
- **Look:** on chips filled in their Domain's colour, bright edge, white tick; off chips dim (no fill, greyed icon and
  name). The caption counts: "DOMAINS FOR THIS BATTLE: 2 OF 3 ON". The line "Your cards and opening hand come only from
  these three." stays.
- **None on:** Attack reads "Choose a Domain" and can't be clicked; the line "Switch on at least one Domain to attack."
  shows. (My call: a battle with no Domain makes no sense. Change it if the owner wants something else.)
- **The battle uses exactly the chosen ones:** test run (final build) switched to Bone and Frost only and attacked
  Graven Hollow. The log has `[GM] Domains for this battle: Bone/Frost`; every card offer was Bone, Frost or
  Domain-less, 0 outside (final_toggle/ui_levelups.txt and toggle_lord/ui_levelups.txt, "offer L..").
- **Core change (GM.cs, Core A's file; told the lead):** ChooseBattleDomains now takes 0 to 3. The choice is kept exactly
  as made: the marker "set" in campaign.battleDomains turns off the old fill-to-three. Until the player first touches the
  row, three are on as before. If none are on at battle start (only reachable without the UI), it falls back to the old
  three.
- **Shots** (final_toggle/, Graven Hollow, 1920x1080):
  - domains_3_on_*, domains_at_most_*, domains_1_on_*, domains_0_on_* (Attack "Choose a Domain"), domains_2_on_before_attack_*
  - zoom_domains_row_3_atmost_1_0.png: the row in the four states side by side.

## 2. Note 17: "Choose your Sigil"
- **What it is:** a dark oak menu panel (the Paused menu's family: cloth stack, bronze frame, crest rail) over a warm dark veil.
- **Heading and line:** "Choose your Sigil", then "You can carry one Sigil. Nothing changes until you choose."
- **Two textured boxes side by side:**
  - THE FALLEN LORD'S SIGIL and THE SIGIL YOU CARRY;
  - each with its Domain icon on a ring, its name in the Domain's colour, and Core's plain line of what it does now.
- **Buttons:** "Take <new name>" and "Keep <your name>", both dark steel (no red).
- **While it is open:** Esc does nothing, and the cursor is freed.
- **Data (Core A's, read by name; exactly as agreed):**
  - GameState.SigilChoiceOpen, SigilOfferId, SigilCurrentId;
  - SigilOfferName / SigilCurrentName / SigilOfferLine / SigilCurrentLine;
  - GameRequests.ResolveSigilChoice(bool take).
- **Proof: a real Lord kill** in the final build (final_sigil_rounds/sigil_choice_core.png, Brandholt, `-lordsigil` so Bone Storm is carried):
  - The panel opened on Hadrin's death with the battle paused (time scale 0). It read Iron Oath against Bone Storm, with the buttons "Take Iron Oath" / "Keep Bone Storm".
  - Keep was pressed and the panel closed.
  - Shot: sigil_choice_core.png. The earlier run's sigil/sigil_choice_core.png has the first layout; in it the line under the heading touched the boxes, which is fixed now.
- **For Core A (test only):**
  - After Keep, the autotest notes "carried iron".
  - Cause: `-lordsigil` sets only Hero.CarriedSigil, so campaign.carried is empty. GM's SigilGranted then sets it to the Lord's Sigil.
  - In a real campaign a carried Sigil is always in campaign.carried, so I think players are not affected. Core A should confirm.

## 3. Card survey with the toggle row (`-uicards`)
- 1920x1080 (cards_1920x1080/): 3 battles, 80 cards measured, **0 with Attack off screen**. Tallest: Treasure (Cold Harrow)
  1434 units natural, unshrunk, Attack at y 362..424 of 1080.
- 2560x1440 (cards_2560x1440/): 3 battles, 78 cards, **0 with Attack off screen**. Tallest: Treasure (Emberford, visit 3)
  2050 of 2080 units, unshrunk, Attack at y 72..155 of 1440 (zoom_card_v3_treasure.png: Domain row, 6 skills, Attack).
- The "at most" line adds 44 units to the block only while shown; FitCard absorbs it.
- Note: the bot lost all three 1080p battles (level 7 to 9); that is the bot and balance, not the UI.

## 4. The Rounds (spec r31_rounds_spec.md section 5), UI side
Core A's Grounds contract is **not in yet**. The UI reads it by name, so it builds before and after the contract lands:
- GameState.Grounds: a list; each item has kind, pos, metres, main and state. A state of done, dark, unlit or off is hidden.
- GameState.GroundsDone, GroundsTotal, NearLitGround.
- GameEvents.GroundLit as Action<string kind, string text>.

When Core sends an empty text, the spec's line for that kind is used. The kinds GMGrounds.Line knows (**to agree with Core A**):
- shrine1 (or shrine), captain, reliquary, warden, altar, shrine2, shrine_extra (or shrine3);
- gate (sent at 5:30) and gate_open;
- captain_ignored, warden_ignored, elites_ignored, shrine_failed, opening.

The gate lines switch on a Lord province. Shrine 1 says 30 kills at depth 3 or deeper.

What is built:
- **Edge markers (GMPlaceMarkers):**
  - every lit ground gets a pale-gold marker with "Kind, N m" ("Shrine, 31 m");
  - the main ground's is large with its icon; others are small with the same words;
  - off screen, a marker sits at the edge with an arrow.
  - With Rounds on, the old shrine, Reliquary and altar markers are not drawn; urns stay.
- **Altar colour (lead):** the altar marker and the altar's progress ring are pale gold #FFE08A, no longer #FF6A5A.
- **Opening line:** shown 4.2 s into a Hold, after Core's opening banner, so the two never overlap. Text: "Hold the field until the Lord comes. Fight at the lit ground." / "Hold the field for six minutes. Fight at the lit ground."
- **The one-line message:** a textured plate at the top centre, under the banner band, shown for 3 s.
- **"Lit ground: +25% XP":** a small gold-edged plate just above the health bar's right end, shown while NearLitGround.
- **End screen:** "Grounds 6 / 7" is first on THE FIELD line (Holds with GroundsTotal > 0).
- **Province card, Hold:** "Hold: fight at the lit ground. Finish it and the next one lights." For a Lord province, the Lord sentence follows. This shows only once the contract is in (or under `-uirounds`); `-norounds` keeps the old line.

Proof so far (final_sigil_rounds/, Brandholt):
- **This is a stand-in.** The contract is not in, so the test puts fake grounds around the hero 14 s in.
- rounds_card_cold_harrow.png: the Hold card line.
- rounds_opening_line.png: the Lord opening line.
- rounds_markers_main_edge_small_onscreen.png: "Shrine, 31 m" large at the screen edge with its arrow, and "Captain, 11 m" small on screen.
- rounds_markers_main_onscreen.png: both markers on screen.
- rounds_lit_ground_xp.png: the +25% XP plate.
- rounds_line_<kind>.png: each of the 13 lines once (shrine1, captain, reliquary, warden, altar, shrine2, shrine_extra, gate, gate_open, captain_ignored, warden_ignored, elites_ignored, shrine_failed).
- End screen: final_rounds_end/rounds_end_screen.png and zoom_end_grounds.png ("THE FIELD  Grounds 6 / 7  Shrines 2 / 2 ...";
  Cold Harrow won; the vault picker is fading in over it, as it does on a Treasure win). The test jumps the result's
  reveal to its end, because the autotest leaves the result within 2 s.

**Still to do once Core A lands Grounds:** the same `-uirounds` run then logs and shoots every real GroundLit, and the markers at 0:20, 1:30, 3:00 and 4:40.

## Files (UI)
- **New:**
  - Scripts/GMSigilChoice.cs
  - Scripts/GMGrounds.cs
  - Editor/GMUIBuilderR31.cs
- **Changed:**
  - Scripts/GMMapScreen.cs (ToggleDomain, caption, warning line, Attack gate, Hold card line)
  - Editor/GMUIBuilderBattle.cs (warning label, ground markers' icons, altar ring colour, Ground_Line plate, LitGround_XP plate)
  - Scripts/GMPlaceMarkers.cs (grounds pass, altar colour)
  - Scripts/GMResultScreen.cs (Grounds line)
  - Scripts/GMUIRoot.cs (sigilChoice, Esc)
  - Editor/GMUIBuilder.cs (BuildSigilChoice)
  - Scripts/GMUITestShots.cs (`-uir31`, `-uisigil`, `-uirounds`)
  - Editor/GMUIBuild.cs (PlayerR31UI)
- **Another lane's file:** Core/Scripts/GM.cs (Core A): ChosenDomains / ChooseBattleDomains / battle start, three small edits marked "round 31".

## Fixes after the lead's review (Core A's two notes)
- **Sigil panel spacing:** the heading is a little smaller and higher (140 at -130), and the sub-line is lower (-355), so they no longer touch. Shot: shots/round31/ui/fixes/sigil_brandholt/sigil_choice_core.png; zoom: fixes/zoom_sigil_heading.png. In this run, Keep left "carried bone" (correct).
- **"LORD'S SIGIL / SLAY THE LORD":** with no Sigil carried, the caption now shows only when the battle's province is a Lord (GMBattleHud.BattleHasLord). Otherwise only the locked slot shows. Proof: fixes/zoom_sigil_caption_palekeep_vs_lord.png (Pale Keep: no caption; Graven Hollow: caption).
- **With no Grounds data the Rounds UI stays off:** the old markers draw as before ("Reliquary" in fixes/lord_graven/r22_Graven_Hollow_field_0030.png). The +25% XP plate, the ground lines and "Grounds N / M" need GroundsTotal > 0. The Hold card line needs the Grounds field to exist (or `-uirounds`).
