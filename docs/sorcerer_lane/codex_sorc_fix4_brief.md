# Sorcerer sandbox fix 4 (Codex): owner's play-test, 2026-12-02

Same rules as `docs/codex_sorc_brief.md`. The owner played the sandbox and is unhappy. Fix these. You can't run
Unity; write code that compiles, and the lead builds, runs and reviews the shots.

## 1. The sandbox holds only the current work
The owner launched it and saw old sandbox content. From now on the sandbox shows only the Sorcerer work.
- Launching `Builds\Sandbox\Gravemarch.exe` with **no flags** (a plain double-click) must open straight on the
  Sorcerer training field, with its own `-savedir` default of `Builds\Sandbox\save` worked out in code, not the
  owner's LocalLow save. **P** opens the hero-pick screen (Knight and Sorcerer cards stay, because that screen is
  part of this work).
- Remove the old sandbox title menu and the old Knight-arena rows, keys and help text from what the owner can
  reach in this build: the `Menu` mode, Knight-only sandbox keys, and every leftover test row. On-screen help lists
  only Sorcerer controls, each labelled in plain text.
- `Tools\RunSandbox.ps1`: drop `Menu`, make the default `Sorcerer`, and keep `HeroPicker`, `SorcererTest` and
  `SorcererLookTest`.
- Add `Builds\Sandbox\Play Sorcerer Sandbox.bat`, written by `GMSandboxBuild.Player` after each build. It starts
  the exe with the right save folder, so the owner never meets PowerShell's script block.
- Don't delete shared game code the main game uses. Strip by guarding the sandbox entry, not by removing systems.

## 2. Withering Glyph: "I can barely see it"
The letters must read clearly from the battle camera in a crowd. Make the drawn rune bigger (fill the spell's real
radius), raise its emission so it glows against the dark ground, put it above the ground so it doesn't z-fight, and
hold it at full strength for the whole spell. Keep the thorns. No disc or ring behind it. Capture
`skill_05_glyph.png`, `_close.png`, and `glyph_crowd.png` with 30 or more enemies on it.

## 3. Grave Spikes: "looks like mud, not a skill"
Today it reads as brown mud. The design wants a straight row of **ivory bone spikes bursting up from the ground**:
real 3D bone meshes that punch up fast, hold briefly and sink, with a small dust kick at each base.
- Search the owned packs for bone, spike, rib, tusk or horn meshes (`Assets/Synty/*`, `Assets/Gravemarch/FX/*`, Hovl,
  AllIn1). List the candidates in your report. Don't use any prefab the Knight's kits use.
- Pick the best one and build it: 6 to 8 spikes in a row, each taller than an enemy's knee, ivory `#E8DCC0` with a
  darker root. No brown smear, ground decal, ring or arrow.
- Add an editor method `Gravemarch.CoreEditor.SorcererSandboxBuild.RenderSpikeOptions` that renders up to 3
  candidate meshes as a row from the battle camera into `docs\shots\sorc_options\spikes_<n>.png`.

## 4. Robes: "looks like a ninja, not a wizard"
The hood and face pieces make him look like a ninja. The owner wants him to read as a **wizard**. Don't change the
looks yet. Render options for the owner to choose from:
- Add an editor method `Gravemarch.CoreEditor.SorcererSandboxBuild.RenderWizardOptions` that builds 8 candidate
  figures from the owned Sidekick FantasySorcerers parts (outfits 01 to 06) in the look palette (indigo cloth, never
  grey). Show the variety: long floor-length robes, hood down or no hood, no face covering, a beard
  (`09FCHR`) on some, and **two figures with a wizard hat** (the design had banned pointed hats; show them anyway,
  labelled, so the owner can decide again). Each holds the look 1 staff.
- Render each figure full-body from the front at 3/4 view, and again from the battle camera, into
  `docs\shots\sorc_options\wizard_<n>_front.png` and `_battle.png`, plus one contact sheet `wizard_sheet.png` with
  plain labels under each (the parts used, in words).

## 5. Animation (no change yet)
We own no staff or wand animations, only Kevin Iglesias's empty-hand spellcasting. The owner is deciding about
buying a pack. Don't change cast clips. In your report, list every owned clip that could pass for holding a staff
(idle, run, cast), with its path.

## Report
Add a one-line cause and fix for each item to `docs/sorc_commands.md`, and list the exact editor methods for the
lead to run. Report files changed and anything you couldn't do.
