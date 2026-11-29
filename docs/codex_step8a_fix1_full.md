# Step 8A fix 1 (Core A), main project E:\Projects\Gravemarch, branch round37

Player shots from `Builds\Player_8A` (built from 9c8d171 + `GMStep8Seam.Player8A`) show two problems. Fix them; do
not commit (Opus commits). You cannot run Unity; Opus will.

1. **Rime Sweep's Mastery (Rime Wake) washes the screen.** `docs\step8_proof\8a\20261129_080251\knight_sword_rimesweep\bot\rimesweep.png`:
   tall translucent ice shards cover most of the battle view. `Core/Scripts/Techniques.cs` (~line 388-396) spawns nine
   `zone_frost` effects (the Hoarfrost Field's standing-ice zone) along the arc for 3 s. The brief (section 3.2 and 9.2)
   wants "a 2 m wide frost zone along the arc", "small", and the Sigil rule "dark discs under line work, so a crowd never
   whites out". Replace it with a ground-hugging, low, dark-backed frost strip: pick the flattest owned Sigil frost key
   (read `Assets/Gravemarch/FX/Sigil/FX_Sigil_*frost*.prefab` and how `zone_frost`, `zone_frost_tick`, `nova_frost`,
   `frost_hit`, `burst_frost` are built in the FX editor code; prefer one whose particles stay on the ground) and play
   at most 5 of them at a scale that covers about 2 m each. Also check every other technique's effect call in
   `Techniques.cs`/`HeroTechniques.cs` for the same risk (large, tall, white or additive effects repeated many times) and
   fix any you find. Write what you chose and why.
2. **The proof shots catch the wrong moment.** `AutoPilotStep8Knight.Capture` takes the screenshot on the frame of the
   first contact: the effect has not bloomed yet (`knight_sword_shatterblow\bot\shatterblow.png` shows no effect) and
   the opening banner ("COLD HARROW / Kill the captain...") covers the top. Change it so the shot is taken 0.15 s after a
   contact (unscaled delay is fine), only once the battle's opening banner is gone (battle time >= 12 s or the banner
   hidden: find the real signal), and prefer a contact that hit 3 or more foes; keep one shot per technique per run.
   Also add a second shot 0.35 s after the same contact (name `<id>_b.png`).

Write `docs/step8a_fix1_notes.md` and stop.
## Standing rules (verbatim from docs/briefs/r38_round.md and step8_build.md section 8; Codex sees no CLAUDE.md)
- Unity 6000.6.5f1 URP. Unity only through `Tools/RunUnity.ps1` (in a lane copy: the copy's own script with
  `-projectPath` set to the copy), one Unity per copy, `-logFile` inside that copy.
- Never build or launch while `Gravemarch.exe` runs from `E:\Projects\Gravemarch\Build\` or `Build_previous\`.
- Test runs: `-savedir` inside the copy, never the owner's LocalLow save. Never send keys or clicks to other windows.
- No junctions or symlinks; nothing written outside the copy. Debug/proof code must not build paths with
  `Application.dataPath + "../../.."` (it escapes the project when run from `Build\`).
- Delete nothing you didn't create; list a folder before removing it; absolute paths only.
- Owned assets only (Gamemaster Pro Sound Collection for sounds). Serious tone, never grey. Red only for
  elites/captains/bosses/Lords, magenta only for the enrage, pale gold for lit ground. Plain in-game text, every
  control labelled, no "Host".
- Do not run the old World builders (`BattleBuilder`, `HeathBuilder`, `MarchBuilder`, `TerraceBuilder`).
- UI rule (owner): reuse the existing component art (the Synty INTERFACE Dark Fantasy sprites, frames, plates and
  buttons the B2 map and round 37 HUD use); no flat colour fills; no drawn stand-ins; text fits at 1920x1080 and
  1280x720; side-by-side shots with the current UI for every UI change.
- Step 8 additions: Domain colours are Hex violet, Frost ice blue, Bone ivory and grave-green, Blood dark wine (never
  bright red). No rank numbers and no "at rank 3" lines on cards: a card says what you get now. Every owner-visible
  result is proved with player-build shots or video. No AI-made characters or animation. Pack files are never edited:
  copy, then change the copy. In the Inventory a colour on a box or on an item's name means rarity (Common white, Rare
  blue, Epic purple, Ancient ember gold with its crown above Epic, Set green); a Domain's colour appears only on the
  tooltip's Domain line. The gear screen is called "Inventory" wherever the player reads its name.
- Lead changes to the brief (2026-11-28, final): NO whirlwind (no whirlwind test render, no whirlwind skill; Red Harvest
  stays the spin). Ancient stays ember gold with its crown above Epic. The Knight-Marshal ships 12 own skills, the
  Sorcerer 8.
- Machine limits: at most ONE Unity instance and ONE game window at a time across all copies. You (Codex) cannot run
  Unity from your sandbox anyway: Opus runs it for you.
- Git: only `main` and `round37` exist. Never push, never create a branch, never commit (Opus commits). Commit-worthy
  files are code and docs only: no pack assets, no screenshots, no media (the repo is PUBLIC).
- Generated files (scenes, prefabs, `GMCoreLibrary`, `GMGearLooks`, `GMSoundBank`, `UI/GMUIRoot.prefab`) are rebuilt by
  editor scripts; never hand-edit them.

## How this works
- You cannot run Unity. Opus runs Unity for you and reads logs and shots. So: write the code AND the proof runners
  (editor methods and/or `-autotest` bot paths that write plain log lines and PNG shots), then write
  `docs/step8_<lane>_commands.md` in this copy listing the exact PowerShell commands Opus must run (RunUnity.ps1 calls
  with `-Method`, player builds to `Builds\Player_step8_<lane>\Gravemarch.exe` inside this copy, player launches with
  their arguments, `-savedir` and `-logFile` inside this copy), in order, with the log lines or files each should
  produce and the pass numbers to check. Opus resumes you with the results. Keep commands non-interactive.
- Shots and proof output go under `docs\step8_proof\<lane>\` in this copy (Opus moves what matters). Player-build shots
  at 1920x1080 unless a size is named.
- Read the code before changing it. `Core/Contracts/GameContract.cs` is read-only for lanes (Core A owns it). If you
  need a change in a file you do not own, stop and write the exact lines into your report instead.
