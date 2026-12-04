# Sorcerer into the main game (Codex): `E:\Projects\Gravemarch`, branch round37

The owner approved the Sorcerer from the sandbox (2026-12-04) and wants it **in the main game**: playable from New
game, in the real march battles, not only in the sandbox. The sandbox lane `E:\Projects\Gravemarch_lanes\inventory`
will be deleted after this round, so everything must live in main.

The design is final and owner-approved: `docs/briefs/sorcerer_design.md` (section 7 "Owner answers" overrides earlier
sections). The approved **look** is sandbox look 16: its reports are in `docs/sorcerer_lane/codex_sorc_look16_last.md`,
`docs/sorcerer_lane/sorc_commands.md` and the earlier `codex_sorc_*` files there. Don't redesign anything and don't change
how any skill looks. The owner judged the sandbox by eye and said "all good".

## State the lead left you

- **Copied into main already:**
  - all the Sorcerer-only files: `Core/Scripts/Sandbox/*Sorc*`, `HeroBody.Sorcerer.cs`, the `Sorcerer*.shader` files,
    `Core/Scripts/Editor/SorcererSandboxBuild*.cs`, `FX/Textures/BloodRay*.png`, `Tools/Play Sorcerer Sandbox.bat`;
  - the lane's `Core/Scripts/Sandbox/SandboxArena.CameraCapture.cs` and `Tools/RunSandbox.ps1` (main had not changed
    either since HEAD).
- **Not ported yet: the lane's edits to shared files.** Main kept moving after the lane last synced, so main's copies
  stay. For each shared file, the diff from main to the lane is in `docs/sorcerer_lane/shared_diffs/<File>.diff`
  (`-` = main, `+` = lane), and the lane's full copy is in `docs/sorcerer_lane/lane_copies/`.
  - **Most of those hunks are main's newer work, which the lane simply doesn't have yet.** Never port those back.
  - Port only what the Sorcerer needs: the `#if GM_SANDBOX` Sorcerer blocks, `IsSorcerer` branches, staff/socket code
    in `GMRunesScreen*.cs`, `AddSorcererCasts`/`RegisterSorcererCasts` in `GMCoreBuild.cs`, the Sorcerer checks in
    `GMSandboxBuild.cs`, the hooks in `GM.cs`, `Battle.cs`, `Hero.cs`, `Abilities.cs`, `Horde.cs`, `Enemy.cs`,
    `KnightFx*.cs`, `GMFxWeaponHook.cs`, `RuneBook.World.cs`, `SandboxArena.cs`, `GMPauseScreen.Pages.cs`,
    `GMRunesScreen.Sword.cs`, and anything else the Sorcerer files reference.
  - The compiler is your check.
- **Main's own sandbox work stays as it is:** `SandboxCaptain.cs`, `SandboxCombat.cs`, the captain mode.
- **Files main deleted** (`GMR39*`, `GMR40*`, `AutoPilotR39*`/`R40*` except Edges, `BattleOpening`, `BattlePurge`,
  `BattleRounds`, `BattleMarch`, `FieldPacks`, `FieldPlaces`, `Reaping`, `ShrineGifts`, `WardCurtain`, `GMMapFake`,
  `GMUIHarness*`) stay deleted.
- **Generated assets keep main's copies:** scenes, `Core/Generated/Prefabs`, `GMCoreLibrary.asset`, `GMGearLooks.asset`,
  `FX/Step8/*.prefab`, `GMUIRoot.prefab`. If the Sorcerer needs library entries (cast clips, looks), they must come
  from the build code (`GMCoreBuild.Player` / the generators), not from hand-edited assets.
- **Backup** of every main file the merge touches: `docs/backup_before_sorc_merge_2026-12-04.zip`.

## What to build

1. **Port the shared-file hooks** (above) so the Sorcerer sandbox still builds from main (`GMSandboxBuild.Player`
   into `Builds/Sandbox`, `Tools/RunSandbox.ps1 -Mode SorcererLookTest`) with the look 16 result unchanged, and so
   main's captain sandbox still works.
2. **The Sorcerer in the real game, outside `GM_SANDBOX`.**
   - **Hero pick at New game.** Use `GMHeroSelectScreen` (a stub in main) built to design section 4, with the GMMenuStyle
     iron kit and the existing textured plates, frames and buttons: no flat fills, and no text overflow at
     1920x1080 or 1280x720. Reuse what `SorcererHeroPicker.cs` already does where it fits.
     - The choice is Knight or Sorcerer.
     - New game → hero pick → the march, exactly as today for the Knight.
     - The choice is saved; Continue resumes with that hero.
     - Old saves with no hero field load as the Knight.
   - **Combat in the march battles.** Move the Sorcerer runtime (staff, Staff Bolt auto-attack, the 12 spells, the
     `SorcererFx` effects, Bloodstones always on, the Witchmark curse, Red Tide push, etc.) out of the sandbox-only
     partials into game code. `SandboxArena` keeps only the sandbox harness: pickers, F-key casting, auto-cast toggle,
     look tests. The skills, timings, damage and effects are the ones from the sandbox and the design.
   - **Level-up cards.** Spells come through the existing card system, as the design says ("Every spell uses the
     existing card system"): each spell's cards, Mastery and evolution from section 1. The Sorcerer gets the Sorcerer
     card pool; the Knight's pool is unchanged. Card text is plain, says what you get now, and has no rank numbers.
   - **Looks and runes.**
     - The four staff looks unlock at 1, 3 and 5 Lord wins (sections 2 and 7). The `GM.cs` "Your staff is re-forged"
       hook moves to the real game.
     - The two Domain-rune sockets show on the staff (section 3).
     - The RUNES tab shows the staff for the Sorcerer.
   - **The Knight must play exactly as today.**
3. **The build includes the Sorcerer.** `GMCoreBuild.Player` (the real game into `Build/`) must ship everything the
   Sorcerer uses:
   - the cast clips (`AddSorcererCasts` in the normal library build);
   - the Sidekick parts and colour set (midnight);
   - the FX prefabs and the `BloodRay*` textures;
   - the Sorcerer shaders (always-included, or referenced by materials in the build).
   The owner's rule: never strip, swap or replace the shaders or materials that bought packs ship with. Pack layers
   keep their pack materials and use only native tint inputs, exactly as look 16 does.
4. **A self-test the lead can run on the real player.** Add `-autopilothero sorcerer` (or the existing autopilot's
   equivalent) so the existing autopilot plays New game → hero pick (Sorcerer) → the first march battles as the
   Sorcerer. Pick at least 6 level-up cards so several spells are live. Capture 1920x1080 PNGs:
   - the hero pick at both resolutions;
   - mid-battle, with three different spells on screen;
   - a level-up card screen with Sorcerer cards;
   - the RUNES tab with the staff.
   Log one `[SorcGame] <skill> casts=<n>` line per live spell. Captures go to `docs/shots/sorcgame/`. Document the
   exact command in `docs/sorcerer_lane/sorc_commands.md`.

## Limits and standing rules

- You cannot run Unity or the player. The lead compiles, builds and captures, and will send you errors.
  - Compile offline in all configurations: real player, real player with `GM_DEBUG`, sandbox player, editor runtime
    and editor tools.
  - Compile changed shaders.
- Never write to `Build/`, `Build_previous/` or `Builds/`. No git commits, branches, stashes or resets. Don't touch
  the lane folder. No junctions.
- Don't touch the March runtime's rules (waves, steps, rewards), except where the hero choice has to flow through it.
- Owned assets only. Serious tone, not cartoon, not grey. Red only for elites, captains, bosses and Lords (dark wine
  for Blood is approved). Magenta only for the enrage. No ground arrows or chevrons. Plain in-game text, with every
  control labelled.
- **Report** in `docs/briefs/codex_sorc_main_port_last.md`:
  - the files you changed;
  - which shared-file lane hunks you ported, and which you left as main's;
  - what is in game code and what stays sandbox-only;
  - anything stubbed;
  - every place you had to decide something the design does not cover.
