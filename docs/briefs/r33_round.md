# Round 33: Holds back to how they were (lead, 2026-11-25)

Source: `docs/briefs/r33_owner_review.md`. The owner rejected The Rounds after playing round 32: "it's like an arena..
but it's impossible. we need to revert back to what it was and we can talk about it later".
Standing rules as in `r32_round.md`: proof in a player build (`Builds/Player_r33_corea`), shots you check yourself,
write-up in `docs/core_state_r33.md`; only Core A writes `Build/` through `GMCoreBuild` after the lead's go (mirror Build/
into Build_previous/ first; never build if Gravemarch.exe runs from either folder); saves only under `-savedir`, never
LocalLow; never send keys to other windows; owned art only; plain text; no "Host" in text.

## Core A
1. **The Rounds off.** Every Hold plays by the old rules again: what `-norounds` gives today (round 31's Hold), with no
   lit grounds, no edge arrows to grounds, no gate lines, no "+25% XP" plate, and the old province-card and opening lines.
   Make "off" the default (keep the code; a switch such as `-rounds` may turn it on for tests). Check that every UI and VFX
   piece of The Rounds is quiet when it's off (markers, `GMGrounds`, the objective diamond, the Reliquary's Places marker,
   the shrine line, the result screen's "Grounds N/M", banners hidden by `RoundsQuiet`/`PlanHook`): the old banners and
   markers must be back, nothing doubled, nothing missing.
2. **Vesper Abbey's Hold field back to round 30.** Round 31's `Rounds` group (`WorldRounds31`) put two barred gates,
   barricades and fences on both rails there; the owner found the field "tiny". Remove that group from Battle_VesperAbbey
   (or switch it off for Holds) so the Hold is fought as in round 30. The March on Vesper Abbey must stay as it is.
   Cold Harrow and Gallows Heath: their gates stay as shut scenery; check nothing blocks a path that used to be open.
3. **Keep** everything else from rounds 31 and 32 that is not The Rounds: the 17 round 31 fixes, the Gallows Heath tune
   (`-noopentune`), the bug fixes. Say if any of them depends on The Rounds.

Proof: from the player build, one Hold on each of Cold Harrow, Gallows Heath, Vesper Abbey and Emberford: won or lost,
level at 6:00, 0 exceptions; shots at 0:30, about 2:00 and the Lord or the end, third person and high, showing the old
banners and markers and no Rounds pieces. Vesper Abbey high view next to a round 30 shot of the same field if one exists.

## Owner notes 1–5, same build (owner: "Yes, same build", 2026-11-25)
Core A takes them (tell the lead which other lanes' files you touch):
1. Emberford Hold: the shrine appears almost at the hero's start. Shrines must wake a fair walk from the hero (as on the
   other fields); check every Hold field's shrine points.
2. The Warden's weapon sits on the back of his hand: fix its attach point/rotation so it is in his grip, on every clip.
3. The centre banners and lines block the view: move them higher on screen (top quarter), still readable; check all
   banner kinds and the 16:9 and 16:10 sizes.
4. The altar: "stand on the altar" but the hero clips into the mesh. Put the stand point on top of it (or change the
   line and ring so the hero stands at it, not in it). No clipping in third person.
5. The shrine's ring puts an odd glow on the characters inside it (seen on Vesper Abbey): the ring's light must light
   the ground only (light layers/culling, or drop the point light), never the bodies.
Proof: a shot of each fix in the player build (before/after where possible).

## The lead checks
The shots myself, then the go for the final build and a smoke test from Build/.
