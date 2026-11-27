Core A results for pass 1 (round 39, Map lane).

The first runs rendered black frames, yet the launcher still reported PASS. The cause was `RunR39Map.ps1`, which started the players with `-WindowStyle Hidden`, and ScreenCapture of a hidden window is black. Core A changed line 31 to `-WindowStyle Normal`; keep that change. Then add a check to the launcher: reject any capture whose mean brightness is below 8/255, or that is a single flat colour.

Pass 2 ran with visible windows. Results:
- 10 Before PASS and 10 Shots PASS.
- The map renders fine.
- The B2 card shows "Army: The Guard" and "Event: Second Surge", and their hover tips work.
- The No Shrine tip reads "No shrine wakes here. +50% Grave-iron from this battle".

Fix these, as seen in Shots\1920x1080\risks\*.png and Shots\1280x720\risks\risks_on.png:
1. **The Off risk toggles have no visible plate.** "No Shrine / Off" floats as bare text, and at a glance it does not read as a control. The On state is a flat beige tint, which breaks the owner's no-flat-fills rule.
   - Make each risk a real toggle with the same art and behaviour as the "Domains for this battle" toggles directly above it: their framed chip and check mark, with on and off both clearly framed.
   - Keep the label (risk name), and add the state as the check mark plus On/Off text if it fits.
   - Use no colour fills of your own.
2. **The Attack button's spikes overlap the risk chips.**
   - At 1920x1080, the spike tips touch the "Off" text.
   - At 1280x720, the "On" text is tiny and sits on the spikes.
   - Give the risk row enough clearance above the Attack art (its top spikes included), and keep the On/Off text at least the size of the Domains toggle text.
   - Add a launcher check that no risk text rect intersects the Attack art's rect, spikes included.
3. **Line endings in tips.** Hover lines end without a full stop: "+50% Grave-iron from this battle". Make the risk lines read "No shrine wakes here. Pays +50% Grave-iron from this battle." and "Two more captains rise. Pays +50% Grave-iron from this battle." in the -mapfake fixture. The Plan lane fills the real text; tell me in your report the exact wording you expect from it.

Then update docs/r39_map_commands.md if it needs changes, and report. Core A will rebuild (GMR39Map.Player) and rerun the Before-free Shots phase.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
