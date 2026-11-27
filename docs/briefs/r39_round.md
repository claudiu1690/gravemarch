# Round 39: roadmap step 7 "Battles that open quietly and differ" (lead, 2026-11-27)

Owner: "Start step 7". Build brief: `docs/briefs/step7_build.md` (Fable). This file adds the lead's defaults for
Fable's open questions (section 8) and the round's workflow. The owner may change any default while lanes run.

## Lead defaults for Fable's open questions (owner may change)
1. Risks pay +50% Grave-iron from that battle per risk (Fable's pick), one number in `BattlePlan`.
2. Events: start with Fable's four (Second Surge, Runner Packs, Captain's Guard, Restless Shrine).
3. Armies: Fable's three special armies and names (The Flood, The Rangers, The Guard).
4. Lords/Arenas reached before battle 4/6: move them deeper on the map (Fable's pick).
5. The Reaping's 5:00 countdown: keep it as it is this round (Fable's brief already says leave it).
6. Rename the demons' elite to "Ash Witch" (no "Host" anywhere in player text).
7. Redwater Gate red banners near its captain: remove (red only for elites, captains, bosses, Lords).
8. Holds stay six minutes this round, with no visible timer.
9. The round 31 lit grounds stay off.
10. Round 35 picks (music, sword sound, looks, Gallows Heath) stay as they are until the owner says.

## Git (owner, 2026-11-27)
Only two branches: `main` (round 36) and `round37` (all work). Lane copies commit on their own `round37`; Core A merges
with `git fetch <copy> round37` + `git merge FETCH_HEAD`. No new branches. Never push.

## Workflow (as rounds 37-38)
- Copies under `E:\Projects\Gravemarch_lanes\`: `quick` = Opening, `carry` = Plan, `rules` = Signals, `domains` = Map
  (it holds the B2 map). Reset each to the main project's `round37` tip after Core A's seam commit.
- Codex (gpt-6.2-astra) writes the code; Opus runs Unity and commits; Core A merges each lane as it proves.
- Proof builds go to `Builds\Player_r39*`. `Build\` only after the lead's go (mirror to `Build_previous\` first).
- Standing rules: as `docs/briefs/r38_round.md` (copy verbatim into every Codex brief).
- UI rule (owner, round 38): reuse the existing component art (the B2 map's and the round 37 HUD's sprites, frames,
  plates and buttons); no flat colour fills; text fits at 1920x1080 and 1280x720; side-by-side shots with the current
  UI for every UI change.
</content>
</invoke>
