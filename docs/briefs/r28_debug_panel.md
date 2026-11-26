# Debug panel: unlock and play any battle (lead, 2026-11-24)

Owner's words: "i need a debug panel so i can unlock and play any maps i want". ("Map" means one battle to the owner.)
This is a tool for the owner, not a player feature: no Fable brief, plain and readable is enough.

## What it does
1. **Opens with F10** from the main menu, the conquest map and the land screen (not inside a battle). Esc or F10
   closes it. A small corner hint on the title screen: "F10: Debug". Compiled in only when the scripting define
   `GM_DEBUG` is on; turn that define on for `Build/` now (release builds will drop it later).
2. **Play any battle now** (quick play):
   - A list of every province in every land that is built today (Harrowmark's 20, the Pale Keep boss included),
     each row showing: province name, battle type (March / Hold / Arena / Boss), battlefield name, faction.
   - Also a "Battlefields" list: every battlefield scene (Cold Harrow, Vesper Abbey, Blackfen, Cinderwick, Rimewatch,
     Keep Terrace, Gallows Heath, the Pale Keep, the March roads...) with a mode picker so any field can be played as
     any mode it supports.
   - Options under the list, each labelled: **Difficulty** (only tiers that are playable today; Night now),
     **Start corner** (for Holds: Random / SW / SE / N), **Road direction** (for Marches: Normal / Reversed),
     **Faction** (for the Arena: Pale Court / Demons), **Seed** (number, blank = random).
   - A **Play** button. The battle uses the current save's hero, gear, Sigils and Domains (or a default hero when
     there is no save). **Quick play never changes the campaign**: winning or losing returns to the panel's screen with
     no province taken, no loot banked and no save written. Say so in one line on the panel.
   - Reuse the existing flags (`-seed`, `-startcorner`, `-roadreverse`, `-clipprovince`, `-clipfaction`, ...) and the
     autotest launch path under the hood; don't duplicate battle setup.
3. **Unlock in the save** (changes the campaign; a confirm box "This changes your saved campaign. A backup is made
   first." with Unlock / Back):
   - **Unlock all provinces:** every province in the current land can be attacked from the conquest map.
   - **Unlock all difficulties:** every built tier is open on the land screen (only Night today; keep it working for
     Storm and Eclipse when they exist).
   - Before any write, copy the save file to `<save>.bak_<yyyyMMdd_HHmmss>`. Show the backup path after.
   - **Restore last backup** button.
4. **Hero shortcuts** (quick play only, never written to the save): "Start level" (1 to 20, default 1), using the
   existing start-level path (`-startmax` style).

## Rules
- Plain labels on every control; no "Host" in text. Not red, not magenta. Dark oak panel like the other menus is fine.
- Mouse and keyboard both work; the list scrolls; it fits 1920x1080 and 1280x720.
- Don't touch other lanes' files without saying so in your state note.

## Proof (player build `Builds/Player_r28_debug`, shots you check yourself, in `docs/shots/round28/debug/`)
1. The panel open on the title screen and on the conquest map (two shots).
2. Quick play: the Pale Regent, Gallows Heath as a Hold from corner N, a reversed March, a Demon Arena: one shot each
   at about 0:30, and a shot back at the panel after one win, with the save file's timestamp unchanged.
3. Unlock all provinces on a fresh save: before/after conquest map shots; the backup file exists; Restore brings the
   before state back.
4. 0 exceptions in the logs.
Write it up in `docs/core_state_r28.md`. Then build `Build/` through `GMCoreBuild` (mirror to `Build_previous/` first;
stop if Gravemarch.exe runs from either folder) **only after the lead says go**.
