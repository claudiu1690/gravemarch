# Character select ("The Two Steps"): build plan (Opus, 2026-12-19)

Plan only. No code was changed. Unity, the game, dotnet, csc and msbuild were not run. It builds
`charsel_design3_v2_2026-12-19.md` (owner-approved; "Vow" is now **Loadout**, the rule ones **Hard loadout**), matched to the
8 mockups `charsel_redesign/v2_1..v2_8_*.png` and to the code facts in `charsel_states_2026-12-19.md`. Paths are under
`Assets/Gravemarch/`. **No round starts without the owner's go.**

## 1. Scope

### 1.1 Screens

| Piece | Decision | Files |
|---|---|---|
| Step 1 HERO | New overlay screen over the hall scene: two hero cards, BACK, DEEDS, the HERO / LOADOUT trail. | new `UI/Scripts/GMHeroStep.cs` |
| Step 2 LOADOUT | New overlay screen: 7 cards, kit band, RUNES, DIFFICULTY, summary row, main and second button, three modes (new march, running, start anew), the confirm dialog. It replaces the setup picker. | new `UI/Scripts/GMLoadoutScreen.cs`, `.Cards.cs`, `.Band.cs`, `.Focus.cs`, `.Stages.cs` |
| The 3D hall | **Kept behind the steps.** The scene load, the travel cover, the two heroes, the room light and fires, `Dress`, `Idle`, `Choose` and the `start` callback into `GM.BeginHero` all stay. Its own UI is **retired**: the info panel, LOOK row and bust renders, hero strip, BEGIN / CONTINUE / START ANEW, the in-panel DIFFICULTY and the old confirm dialog. The room shows dimmed behind the steps, as it does behind the picker today. | `GMMusterHall.cs` (panels out, step 1 in), `GM.cs` (only if the callback changes) |
| Old setup picker | Retired once step 2 passes its audit. Its text, banner art calls, "New" beams and `MarkSeen` logic move into step 2. | delete `GMSetupPicker.cs`, `.Look.cs`, `.Audit.cs`, `GMSetupPickerAudit.cs` |
| Old sandbox hero card | Not touched (sandbox only). | `GMHeroSelectScreen.cs` |

Step 2 does not need the hall scene. It is a stand-alone canvas with its own far-away portrait stages (as the picker's
`LookStage` is today). So "Change Loadout" can open it over the march-end screen with no scene load.

### 1.2 Hero and armour pictures: live, not pre-rendered

The code already does live render-to-texture. `GMSetupPicker.Look.cs` builds a small lit stage at (-4000, 0, 4000) with a
real `HeroBody`, the real `SetupLooks.DressPreview` / `GMMusterHall.Dress`, and the battle idle, seen by its own camera into
a 640 x 960 texture. **Recommendation: live**, so every card is always true to what he will wear, with no art to re-render
when a look changes.

| Picture | How |
|---|---|
| Step 1, two hero cards | Two extra cameras in the hall scene, framed on each hero's `GMMusterHallStage.spot`. The arch and room behind him come free, as in the mockup. The focused hero gets the hall's chosen light. |
| Step 2, seven cards | One stage per card (generalised from `LookStage`). Each locked or unchosen card **renders once, then its camera turns off**. Only the chosen card idles live. Texture about 384 x 576, sized from the screen height, so 4K stays sharp and 7 textures stay small. |
| Locked card | The Loadout armour (`DressPreview`) lit low over its Domain cloth, with the padlock. A plain or Hard loadout shows his own look. |

Risk: 7 stages built in one frame is a hitch. Build one stage a frame behind the opening fade, like the hall's bust loop.

### 1.3 Other changes

| Change | What | Files |
|---|---|---|
| Loadout rename (about 20 strings) | Every row of the design's §1 table. The picker strings move into step 2 with the new words. Code names (`Setups`, `SetupDef`) stay. Add `setups?` to `GMTextAudit.Forbidden` so the word can never come back on screen. | `GMDeedsScreen.Pages.cs`, `GMRewardScreen.Deeds.cs`, `GMDeedsReport.cs`, `GMTextAudit.cs`, and the exact-string audits: `GMRewardDeedsAudit.cs`, `GMDeedsPageAudit.cs`, `GMSetupsAudit.cs`, `GMDeedsAudit.cs` |
| Loadout armour as a LOOK choice | `SetupLooks.Worn` also returns false when the player chose his own look for that Loadout. It is one choke point, so battle, menus and the hall all follow. LOOK arrows on the chosen card step through his Lord looks (open and locked) plus the Loadout armour. Locked looks are a preview only. | `SetupLooks.cs`, `DeedsStore.cs`, `GMLoadoutScreen.Cards.cs` |
| "Change Loadout" on the march end | Third button: March again · Change Loadout · Main menu (three buttons of about 228 px in the 762 px panel). It opens step 2 for that hero in new-march mode. MARCH restarts with the picked Loadout, look and difficulty. Runes are kept. Back returns to the march-end screen. It shows "New" when `GMDeedsNews.ThisMarch` holds a Loadout Deed or the Storm opened. | `GMMarchMap.cs` (≈ :718-724), `MarchRun.cs` (`RestartMarch` gains setup, tier and look) |
| CONTINUE / START ANEW / KEEP MY MARCH | Running mode: CONTINUE (main, and Enter) plus START ANEW (220 x 52). START ANEW unlocks the screen. MARCH then opens the confirm dialog **without its difficulty pick**: END IT AND START ANEW / KEEP IT, opening on KEEP IT. It reuses `style.Dialog` and the existing sentence. | `GMLoadoutScreen.Band.cs` (the logic moves from `GMMusterHall.Confirm`) |
| Locked-look lines | Use the Deeds sentence that already exists (`DeedsCatalogue.cs:174-175`): "Defeat 8 Lords as the Knight-Marshal." For 1 win the existing Deed reads "Defeat a Lord as the Knight-Marshal.", so the bug "Beat 1 Lords" is gone. The plan uses the Deed's wording so the two screens agree. The design's "Defeat 1 Lord …" would be new text. | `GMLoadoutScreen.Cards.cs` |
| Hero card plates | "Loadouts open N of 7" from `Setups.Open` / `Setups.For`. "On the march" plus the existing line ("Battle 5 of 14 · Level 12 · Rimebound", from today's `SetupLine`). "New" while `GMDeedsScreen.SetupIsNew` is true for one of his Loadouts. | `GMHeroStep.cs` |
| Storm wording | Night picked: "Storm: tougher foes. Elite battles give Domain points." Storm picked: the two rows from the design. Running: "This campaign: Night / Storm". It replaces "Storm: the Regent has fallen". | `GMLoadoutScreen.Band.cs` |
| Runes block (view only) | Names only. Captions HILT / TIP, or HEAD / SHAFT for the Sorcerer. Empty socket: "Empty · Socket a rune on the march." No runes at all: "No runes yet. Win them from Lords and Captains on the march." Start anew: "RUNES · lost when you start anew". A focused or hovered socket shows the rune's name, Lord and text in the kit band. No pouch, no `RuneBook` change. | `GMLoadoutScreen.Band.cs` |
| New markers | Loadout card: today's beams, open lock and "New" until focused (moved from the picker). Hero card: "New" on the Loadouts plate. LOOK: "New" by the caption until the arrows reach a newly opened Lord look. | step 1 and 2 files, `DeedsStore.cs` |
| Keyboard and controller | Every control is in a spatial focus path (design §5 table). New focus: LOOK arrows, both sockets, Night and Storm, the HERO plate, DEEDS, and the second button. No key caps on screen. Esc and pad East follow the design's Back table. | `GMLoadoutScreen.Focus.cs`, `GMHeroStep.cs` |
| 720p / 4K | Everything is drawn in the 1920 x 1080 frame and scaled (`GMMenuStyle.FitMenu`). Watch the Pirata 34 card names (Gravebreaker, Winter-Sworn, Bone-Reader, The Lone Hand; may drop to 26, no lower) and The Lone Hand's four-row rule. Fallback from the design: cards grow to y 790 and the band starts at 810. | step 2 files |

### 1.4 The save

**No `Campaign` field and no `SaveVersion` change. No migration.** Two optional fields go in the Deeds file's
per-hero entry (`DeedsStore.HeroEntry`). `FileVersion` stays 1, and a missing field loads as empty, guarded with `??=`
like `done` and `unread` (`DeedsStore.cs:258`).

| Field | Holds |
|---|---|
| `ownLook` (list of Loadout ids) | Loadouts whose earned armour the player swapped for his own look. Empty means the armour is worn, as today. |
| `looksSeen` (int) | The highest Lord look index the LOOK arrows have reached, for the "New" by LOOK. |

Already saved and reused: the last Loadout (`DeedsStore.LastSetup`), the worn Lord look (`Campaign.KnightLookIndex`,
`SaveWornLook`), the running march's Loadout and difficulty, and the last hero (`HeroKit.Current`). An old save loads as
before. A save from before setups reads as the plain Loadout.

## 2. Rules for every builder brief (copy word for word)

- Opus agents write the code. The builder never runs dotnet, csc, msbuild, Roslyn, Unity or the game. It never runs
  commit, push, branch, stash or reset. The lead compiles, tests and builds.
- Only owned Synty INTERFACE Dark Fantasy sprites (the `GMDeedsArt` / `GMMenuStyle` calls the picker uses). Keep the
  textured plates and frames. No flat fills.
- Text at least 24 px in the 1920 x 1080 frame. No "…", no overflow. Fits at 1280x720, 1920x1080 and 3840x2160.
- No key caps or key hints on screen. Never the words "pays", "Fork" or "line". Never "setup" on screen.
- No hidden rules on screen. Label every picker. No rank teasers.
- Test runs use `-savedir` inside the project (e.g. `E:\Projects\Gravemarch\Temp\charsel_save`). Never the owner's
  LocalLow saves. Check the LocalLow timestamps after each run.
- Builders touch only the files their round names.

## 3. Rounds

Measured pace: 20 to 60 minutes of agent work per round, plus about 10 minutes for the lead's compile and quick test.

| # | Lane | Goal | Files | Risks | Check (lead) |
|---|---|---|---|---|---|
| **C1** | X | Step 2 core: the screen, seven cards by kind (plain, Domain, Hard, locked), card text, captions, live portrait stages (render once, chosen live), "New" beams, choosing and previewing. | new `GMLoadoutScreen.cs`, `.Cards.cs`, `.Stages.cs` | Stage cost; Sorcerer staff seat (copy the picker's `LateUpdate`); card text at 720p. | Compile. Editor: open for both heroes with `-deedsmock`; render vs v2_2 and v2_3. |
| **C2** | X | Step 2 bottom and modes: kit band (3 versions plus the rune and locked-card versions), RUNES block, DIFFICULTY with new Storm text, summary row, MARCH / CONTINUE / START ANEW / KEEP MY MARCH, confirm dialog without difficulty, Back / Esc table, full focus path. | new `GMLoadoutScreen.Band.cs`, `.Focus.cs` | Enter must run CONTINUE in running mode; one Esc must not close two layers (copy the picker's `ClosedFrame`). | Compile. Editor: each mode by mouse, keys and pad; render vs v2_4, v2_5, v2_7, v2_8. |
| **C3** | X | Step 1 and hall wiring: hero cards with hall-camera portraits, plates, "On the march", "New"; NEW GAME → step 1 → step 2 → `start` callback; retire the hall panels, look row and bust renders; DEEDS from both steps; old-save landing. | new `GMHeroStep.cs`; `GMMusterHall.cs`; `GM.cs` only if needed | `GMMusterHall.cs` is shared with A9; the hall's `Update` keys must yield to the steps. | Compile. Editor: title → NEW GAME → both heroes → MARCH and CONTINUE; render vs v2_1 and v2_6. |
| **C4** | Y | Look choice data plus the rename: `SetupLooks.Worn` opt-out, `DeedsStore` fields, all strings of design §1, `setups?` in `GMTextAudit.Forbidden`, exact strings in the four audits. | `SetupLooks.cs`, `DeedsStore.cs`, `GMDeedsScreen.Pages.cs`, `GMRewardScreen.Deeds.cs`, `GMDeedsReport.cs`, `GMTextAudit.cs`, `GMRewardDeedsAudit.cs`, `GMDeedsPageAudit.cs`, `GMSetupsAudit.cs`, `GMDeedsAudit.cs` | The forbidden word must not hit code names or log lines (it checks only drawn text). | Compile. `GMSetupsAudit.Run`, `GMDeedsAudit`. Deeds file round-trip with an old file that lacks the new fields. |
| **C5** | X | LOOK arrows on the chosen card (open, locked preview, Loadout armour, "New") plus Change Loadout: march-end button, `RestartMarch(setup, tier, look)`, step 2 over the march map, Back → march-end. | `GMLoadoutScreen.Cards.cs`, `GMMarchMap.cs`, `MarchRun.cs` | Three buttons in a 762 px panel; R / Enter still mean March again; step 2 must not need the hall scene. | Compile. Editor: march-end → Change Loadout → MARCH, and → Back; LOOK swap is worn in battle 1. |
| **C6** | X | Audits: new `GMCharselAudit` (`-charselaudit -charselmock <state> -savedir …`) captures the 8 mockup states at three sizes with `GMTextAudit`, then drives keys and pad. It replaces `GMSetupPickerAudit`. `GMMusterHallProof` is moved to step 1 (input test, hero shots; grip close-ups stay). Delete the old picker files. Sandbox launch files. | new `GMCharselAudit.cs`; `GMMusterHallProof.cs`; delete `GMSetupPicker*.cs`, `GMSetupPickerAudit.cs`; `GMUIMockShots.cs` if it calls the hall panels | Mock states need a fake running march and a fake rune slot, in the temp save only. | Compile. Run `-charselaudit` once at 1920x1080. |
| **S** | lead | Sandbox exe: `GMMusterHallBuild.SandboxPlayer` (GM_HALL_SANDBOX) to `Builds\HeroSelectSandbox\`. It opens straight on step 1. One launch file per state (first launch, mid, all open, Knight on the march, both on the march, march end → Change Loadout), each with its own `-savedir` next to the exe. | — | Never build while the game runs. | **Owner sandbox check** |
| **C7** | X | Fixes from the owner's check (only what he names). | as needed | — | Compile plus the affected audit. |
| **F** | lead | Final checks (section 4) and the one player build. | — | — | **Player build** |

**Lanes.** Lane X runs C1 → C2 → C3 → C5 → C6 → C7. Lane Y runs C4 beside C2 or C3. C4 shares no file with lane X.
C5 needs C4's `Worn` opt-out to wear the choice, but it can be written before C4 lands. No third lane.

## 4. Checks at the end (F)

| Check | How |
|---|---|
| Player-build screenshots | From the final player build, one shot of each of the 8 mockup states (v2_1 … v2_8) at 1920x1080 via `-charselaudit`. The lead opens each **at full size**, side by side with its mockup: layout, words, gold card, locks, pictures true to the look. Named `charsel_v2_N_<state>.png`. |
| Text and audits | `GMTextAudit` on every state at 1280x720 and 1920x1080 (3840x2160 when the window reaches it). Passing: `GMCharselAudit`, `GMMusterHallProof`, `GMSetupsAudit`, `GMDeedsAudit`, `GMDeedsPageAudit`, `GMRewardDeedsAudit`, `GMPauseAudit`. Forbidden-word scan clean (no "setup", "pays", "Fork", "line"). |
| Controls | Keyboard (arrows, WASD, Enter, Esc, 1/2), controller (d-pad, stick, A, B) and mouse through every control on both steps, the dialog and the march-end buttons. Every Back row of the design's table. |
| Saves | Copy an old save set (pre-setups and pre-Deeds fixtures, plus a read-only copy of the current saves) into `E:\Projects\Gravemarch\Temp\charsel_oldsave\` and run with `-savedir` there. Check that CONTINUE resumes, step 1 shows the right plates, the plain Loadout is chosen for a pre-setups save, and the Deeds file gains the new fields. LocalLow timestamps unchanged. |
| Play-through | One per hero, in the player build: NEW GAME → step 1 → step 2 → MARCH → battle 1 → die → March again → die → Change Loadout → a different Loadout and look → battle 1. The look and Loadout must be right in battle. Also START ANEW from running mode (runes gone, Deeds kept), and CONTINUE for the other hero. |
| Proof shots | Delete them all after the lead's review and the owner's review. Never commit them. |

**Final build.** Close the game first. Mirror `Build\` to `Build_previous\`, then build once into `Build\`.
Commit only when the owner asks.

## 5. Owner check points

1. **Sandbox check (S)**, before the final build: the hall sandbox exe opens straight on step 1, and the launch files
   open each state.
2. **Final player build (F)**: shots side by side with the mockups, then the owner plays.

## 6. Conflicts with A9 (Deeds + Setups, same branch `round37`)

A9 is tuning, running the full sweep and making the final build into `Build\`. Its working tree is large and not
committed.

| Must wait for A9 to finish (final build done, tree quiet) | Can start now, beside A9 |
|---|---|
| C3 (`GMMusterHall.cs`, `GM.cs`), C4 (`SetupLooks.cs`, `DeedsStore.cs`, Deeds and reward screens, audits), C5 (`GMMarchMap.cs`, `MarchRun.cs`), C6 (deletes `GMSetupPicker*`), every compile of the new files, the sandbox and the final build. | C1 and C2 as **new files only**, in `UI/Scripts/Charsel/`, wrapped in `#if GM_CHARSEL` (a define nobody sets yet). A9's compiles and its build skip them. The lead turns them on in C3. The lead can also prepare the mock-state list and launch files. |

Risk of the parallel start: C1 and C2 read `Setups`, `DeedsStore` and `SetupLooks` while A9 may still change them. A9 is
tuning-only, so the API should hold. Any drift is fixed when C3 compiles them.

## 7. Estimate

| Part | Time |
|---|---|
| C1 + C2 (can run during A9) | about 1 h 45 min |
| After A9: C3 55 min · C5 40 min · C6 55 min, with C4 (35 min) beside C3; plus the lead's checks | about 3 h |
| Sandbox build and the owner's check | about 20 min plus the owner's time |
| C7 fixes | about 30 min |
| F: audits, controls, old saves, two play-throughs, the final build | about 1 h 15 min |
| **Total after A9** | **about 5 h** (about 6 h 45 min if C1 and C2 cannot start early) |

**Owner check points: 2** (one sandbox, one final build).

## 8. Open questions for the owner

| # | Question | Recommendation |
|---|---|---|
| 1 | Commit A9 before this starts, so the character-select diff stays separate? | **Yes.** Commit A9 once its build is approved, then start C3. Nothing is committed unless you ask. |
| 2 | "Change Loadout" opens step 2 on which difficulty? The design says a new march opens on Night, and March again keeps the last. | **The last march's difficulty**, the same as March again. Night or Storm can still be changed on the screen. |
