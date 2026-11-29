# Step 8A integration on round37

Core A integrated the Knight, Look and Inventory lanes against main project checkout `6704f04`. The release uses one Knight-Marshal conquest and the existing Create Hero flow. The changes are uncommitted. The owner’s save was never opened. Player-build verification is pending with Opus. [Commands and expected results](step8_integrate_commands.md)

## Knight roster, attack and effects

- `BuildData.cs` registers Rime Sweep, Shatterblow, Marking Thrust, Headsman’s Leap, Rending Flurry, Bonebreaker (the Kick) and Grave Quake. The three deferred definitions are commented together under `step 8A.2`. Red Harvest keeps its existing kill-triggered spin. The merged Weapon Attack starts with a single target, offers Marshal’s Cleave as Mastery, and unlocks Shockwave after Mastery. The three shared skills remain eligible.
- `HeroKit.cs` removes Rime Stomp from the Knight’s crowd list. `Build.cs` reads that list from the kit. Red Harvest, Grave Circle, Rime Sweep and Grave Quake cover the four Domains for first-hand crowd offers. Missing definitions are ineligible. `Carry.cs` and the `AutoPilot.cs` starting-skill flag apply the same eligibility check.
- `Techniques.cs` retains the wave 2 rules and clip IDs. `HeroTechniques.cs` checks that the current Knight owns the registered skill before starting a cast. The same check at contact prevents a stale or fabricated skill from resolving. Both War Cry terms in `Stats.cs` are intact. With War Cry unowned, `CrySteal` returns 0 and `CrySpeed` returns 1.
- Marking Thrust now has a 6-second cooldown and 1.0 power. Headsman’s Leap has a 12-second cooldown and 1.0 power. Grave Quake has 1.25 power. Leap plays the authored `t_leap_dash` with its original colour. If the library lacks it, Leap plays `dash` with the Hex tint.
- `GMStep8Look.cs` binds skill icons only for registered definitions. `GMStep8LookProof.cs` uses the seven available techniques for Knight hands, belts and sound exercises. Retained 8A.2 art, clips or cues can stay in the generated libraries.
- `GMAudioAudit.cs` still requires a cue for every registered `BuildData` skill and checks clip bindings and the five mixer groups. The full Look bank contains 132 cues and 310 distinct WAVs. With all four deferred recordings omitted (Rime Stomp has two), the required minimum is 128 cues and 294 WAVs. Extra valid cues pass. Only copied WAVs reserved for those deferred recordings may be unreferenced.

## Title, Create Hero, pause and map

In a player built without `GM_DEBUG`, both `HeroKit.Configure` and `HeroKit.Set` select the Knight. Passing `-hero sorcerer` or `-oldknight` cannot change the release kit. The editor and debug builds retain the seam’s comparison modes.

| Surface checked | Finding |
| --- | --- |
| Title and Create Hero | `GM.StartNewGame` opens the existing appearance editor. Confirm creates the conquest and enters the map. Continue loads the single checkpoint and enters the map. |
| Pause and map | Both open the merged Inventory. Pause resumes the current Knight and the map enters the selected province. The UI source and serialized screen text contain no hero-choice entry or visible Sorcerer label. |
| Selection contract | The reserved `ChooseHero` flow value and the selection-screen stub have no active player route. The Inventory debug bot was the one caller waiting for this state. `AutoPilotStep8Inventory.cs` now follows the ordinary New Game route. |

## Existing conquests and forward compatibility

`Campaign.cs` uses the Select lane’s serialized `version`, `hero` and `carry` field names. A successful load upgrades v1 or v2 in place at `gravemarch_save.json`. New saves use version 3. The first replacement of legacy data saves the exact old bytes beside it as `gravemarch_save.json.before_step8` through the same atomic file replacement. Later saves leave that backup alone. Ordinary saves, migration and earned-Domain checkpoint writes share the writer. In-memory restore performs no checkpoint write. A failed upgrade write logs a warning and leaves the loaded campaign playable.

| Source | Conversion |
| --- | --- |
| Version 1 | Preserves conquest and appearance. Select’s v1 branch creates a fresh level-1 Weapon Attack and empty technique slots because v1 stored the last province’s temporary build. |
| Version 2 Weapon Attack | Finds dedicated or slotted `cleave`. Keeps Damage, Area, Capstone and Evolution. Grants Marshal’s Cleave, drops Throws Further and sets Shockwave to 1 if the old Mastery was owned, otherwise 0. |
| Version 2 spells | Maps `lance → rimesweep`, `hoarfrost → shatterblow`, `witchmark → markingthrust`, `spikes → gravequake` and `shards → bonebreaker`. Each swap logs once. Keeps Damage, level, Mastery and runes, clamps other matching tracks to the technique’s caps, zeroes unsupported tracks and clears the old spell’s Capstone and Evolution. |
| Version 3 | Loads directly. `Carry.Restore` gets the attack from `BuildData.Skill(HeroKit.Current.attackId)`. Absent or foreign skill definitions cannot enter the belt. |

The port follows `Campaign.Upgrade` at Select commit `5e1562e`, including its legacy-road handling. **The later Select merge needs a storage change.** Its `Upgrade` skips version 3, but its outer `StartStorage` rejects an existing `.before_step8` and rejects a version above 2 at the original path. It also tries to rename the old file onto that backup. The merge must adopt the existing v3 Knight checkpoint into its slot, preserve the original backup, and carry forward the profile sigils and pending Regent receipt. The Select worktree was read only.

## Purge

`BattlePurge.PurgeTick` requires a slain captain, zero field left, zero second line, empty pending posts and calls, and all planned calls raised. If the roster has cleared with a different death total, it logs `[Purge] clear with rollDead=… of roll=…` and proceeds to the usual clear/result path. This covers discrepancies in either direction.

The double-count path found in `Horde.Think` was an attacker dying inside its own strike. Bulwark can kill it synchronously inside the hero’s hit callback. The strike then used to overwrite its Dead state with Recover, making another death and reward possible. The attacker’s recovery transition now checks that it is alive. The inspected startle and pack-wake paths did not show a dead body being revived. The exact cause of the earlier undercount and the two reported battles remains unverified.

## Proof and verification

- `GMStep8Seam.cs` checks the active roster, deferred IDs, first-hand crowd list and Weapon Attack sequence. Its integrated player entry uses the new `GMCoreBuild.cs` build option to omit `GM_DEBUG` for this target. `AutoPilot.cs` can drive the actual Continue button from a copy-local fixture, capture map and Inventory, enter battle, pause and resume.
- `GMStep8Knight.cs`, `AutoPilotStep8Knight.cs`, `Tools/Step8Knight.ps1` and `Tools/Step8KnightSheets.ps1` scope the proof roster to the available definitions. There are 18 clip auditions including Red Harvest. The player runner rejects unavailable requested techniques and companions, skips unavailable override rows, and measures registered skills. Its opt-in screenshot flag records the first damaging contact and Leap departure.
- The Unity 6000.6.5f1 Roslyn compiler checked current sources against the project’s cached references. Player release, player with `GM_DEBUG`, editor runtime and editor tools all compiled with **zero errors**. The compiler reported 129, 135, 129 and 113 warnings respectively.
- An offline Mono probe ran the compiled release code against synthetic objects and files. It passed both release hero gates, seven techniques, 18 auditions, hidden contacts, neutral War Cry values, the three balance settings, v1 carry, both v2 Mastery states, the slotted-attack fallback, five swaps per fixture, track caps, v3 idempotence, and exact backup bytes across a second write. Standalone Mono reported the missing native Unity clock binding during method compilation. The inactive War Cry path short-circuited and its assertions passed. The native JSON serializer and scene flow require the player.
- The serialized Look-lane bank was checked against its WAV GUIDs and all 21 registered skill IDs. Main’s existing generated bank still has the pre-generation 106 cues and 218 WAVs. The runbook regenerates the owned audio and bindings before invoking the Unity audit. No generated project assets were edited for this integration.
- The runbook covers isolated v1/v2/v3 Continue, backup hashes, title/Create Hero, map, Inventory, pause/resume, the no-debug hero flag, a seeded Purge clear and all seven battle-four technique receipts. It records the expected logs, screenshots and balance thresholds. Unity compilation/import, player-build shots, actual balance and the live Purge result await Opus. Local managed proof artifacts are under `docs/step8_proof/integrate/managed/`.
