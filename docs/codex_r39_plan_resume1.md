Core A results for Plan pass 1 (round 39). Session folder: docs\shots\round39\plan\20261127_162115_616\.

How Core A ran it: your runbook, split into 5 player groups in parallel (scripts docs\r39_plan_build.ps1, r39_plan_g1..g5.ps1, r39_plan_check.ps1, r39_plan_all.ps1), with players set to `-WindowStyle Normal` because Hidden captures are black. The `Get-Content earliest.tsv` line failed because no earliest.tsv is written; Core A removed it, since the log table is enough. Remove it from the runbook too, or write the file.

**Decision from the owner, through the lead.** Battle 1 paying 9-10 levels instead of 12 is accepted. Do NOT add any XP top-up and do not touch BattlePlaces.cs. In every proof, battle 1 passes at 9-13 levels. Battles 2-5 stay within +-1 of 8/7/6/6.

**Passed**
- The map proof: 20 rolls with disk reloads; earliest Lord at battle 4 and earliest Arena at battle 6 on every seed.
- Gate rebuild and the build.
- Battle 1 numbers: alive 19-20 at 1:30 and 35-37 at 3:20; shrine at 105.0, captain at 120.0, surge at 240.0, Heralds 4.0 s early; only Risen Soldier plus one Bone Captain spawned.
- Peaks 50/70/85/100/100/100/110 on all three seeds.
- Armies: Flood 110 with no captains, Rangers 65, Guard 75 with 2 captains.
- Risks: 2/2/4/4 captains for masks 0-3, and 5 captains with a skull plus Two Captains.
- Iron: bonus +50% per risk (e.g. base 18, bonus 9).
- Arena waves: 1 = 8 bodies, heavies in waves 12 and 16.
- Cinder Seat: 7 hurlers.
- The real 5-battle carry run (seed 1): 10/8/7/5/7.

**Failed (19 checks)**

1. Baseline levels for battles 2-5: 3, 3, 4 and 4 on every seed (the targets are 8/7/6/6). The real carry run gives 8/7/5/7, so the `-heldcount/-startlevel` staging is the problem, not the plan: a start level of 13/21/28/34 does not reproduce the hero the carry run has. Replace the levels proof with real carry runs:
   - three seeds, five battles each, following the map, each in its own `-battles 5` player;
   - check battles 2-5 against +-1 and battle 1 against 9-13.

   Keep the staged baselines for peaks and kinds only.

2. One Herald lead was 4.27 s: `baseline_s2_b5 event b5 kind=captain t=210.29 lead=4.27`. The event fired 0.29 s late (210.29 instead of 210), probably because it waits for a spawn point or a frame. Make the event time and its Herald consistent: either raise the Herald from the actual planned time and spawn at it, or re-time the Herald when the spawn slips. The lead must be 4.0 +-0.2 s in every log.

3. Shots:
   - `plan_b1_300` and `plan_tomb_bearer_hold` were never written. Fix both.
   - `plan_cinder_seat_hurler.png` shows the hero alone in an empty courtyard, "Wave 3 of 20", with no hurler in frame.
   - `plan_captain_arrival.png` shows the captain barely visible behind bone spikes.

   For every subject shot, verify in code before writing that the subject body projects inside the middle 80% of the screen, is at least 4% of screen height, and is not occluded (raycast to head and chest). If needed, reposition or wait for the moment (for example, the first hurler that has risen). Fail the run if a subject shot is not taken.

   Subjects:
   - plan_captain_arrival: the captain;
   - plan_tomb_bearer_hold: the Tomb-bearer, using The Guard on a Hold at 4:30;
   - plan_cinder_seat_hurler: a Cinder Hurler;
   - each army's peak shot: a crowd in frame.

4. The riskLines wording must match what the Map lane displays: "No shrine wakes here. Pays +50% Grave-iron from this battle." and "Two more captains rise. Pays +50% Grave-iron from this battle." Fill `ProvinceView.riskLines` with exactly those, and make the map line for the army and the event exactly the brief's 4.5 / 4.7 lines (yours already are).

5. Integration note for Battle.cs: the Opening lane needs this line in `Battle.Begin`, immediately after `RoundsPrepare();` and before `BeginPlaces();`. Add it now; the Opening partial defines `OpeningPlacesPending`, so add a temporary stub property in a new file `Core/Scripts/BattlePlanOpeningStub.cs` returning false, which Core A deletes at merge.
   ```csharp
   if (OpeningPlacesPending) return;   // round 39: the places (the Reliquary camp) wait for wake (BattleOpening.cs)
   ```

Update docs/r39_plan_commands.md so Core A can rerun only what changed: the carry runs over 3 seeds, the shots, and the s2_b5-style Herald case. Then report.

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
