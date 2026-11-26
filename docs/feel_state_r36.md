# Feel lane, round 36 (owner notes 3 and 6)

Lane: Codex Feel (Codex gpt-6.2-astra wrote the code, session `01a216cb-80f3-7a63-a1e1-5d643646d088`; the Claude
dispatcher built, ran, checked). Test player: `Builds/Player_r36_feel` (GM_DEBUG, scripts-only build through
`Tools/RunUnity.ps1 -Method Gravemarch.CoreEditor.GMFeelBuildR36.Player`). `Build/` and `Build_previous/` not touched.
Backups of every edited file: `<scratchpad>/feel-r36-backup/` (before Codex) and `feel-r36-backup2/Hero.cs` (before review pass 1).

## Note 3: the roll ends without a stop
Owner: "the roll is not fluid. there's a pause at the end of the roll before you can move again".

Cause (round 35): the roll's speed eased to zero (`1.6 x (1 - k)`), movement input was ignored for the whole 0.8 s,
then `ToFree` faded the clip out and the run started from a standstill. Frames show the hero standing upright for about
0.2 s after each roll.

Now (`Hero.cs`, `StartDodge` / `Dodging` / `Free`):
- With a direction held, the hero leaves the roll at 80% of it (0.64 s after the press for `k_roll`; 0.44 s legacy) straight
  into the run in the held direction. The roll's action layer fades out over 0.18 s while the legs already run (loco
  layer fed in the same frame).
- Speed: starts at the old launch speed (8.8 m/s) and ramps linearly to run speed at the hand-over; never below run speed.
  From standing it ramps 11 m/s to 0 as before in distance. Distance by hand-over with a direction held: 4.35 m (round 35's
  whole roll: 3.52 m).
- Protection unchanged: invulnerable 0.04 s to 0.608 s after the press (0.76 x 0.8 s); the hand-over at 0.64 s comes after it.
- No direction held: the roll finishes its 0.8 s, coasting, and blends to idle (no frozen hold).
- A second roll press is accepted from 0.8 s after the previous one (same spacing as before; the early hand-over does not
  allow faster chained rolls).
- Charges, recharge, `Relics.OnRoll`, `Abilities.OnRoll`, `SigilCut`, the attack cancel, `unmoved`, legacy path: unchanged.
- Review pass 1 (dispatcher): Codex's first version started the run-out roll at only 6.1 m/s (a jog). It now keeps the old
  8.8 m/s launch (`peak = max(peak, dodgeDist / dodgeDur * 1.6)`).

Test trace: new `Core/Scripts/RollTrace.cs` (only with `-rolltrace <csv>`; writes frame, time, state, speed, position,
input, invulnerable).

### Proof (player, `-clips <dir> -clipset roll -clipfps 20`, frames 0.05 s apart; same script on both builds)
- Roll 1 (forward, press at 1.30 s), side view, frames 1.70-2.55 s:
  - round 35: `docs/shots/round36/feel/r35_roll_side_end1.png`: upright and still from 1.95 to 2.15 s, stride from 2.20 s.
  - round 36: `docs/shots/round36/feel/r36_roll_side_end1.png`: stride from 2.00 s, no upright hold.
- Roll 2 (to the right, press at 3.40 s), frames 3.80-4.65 s:
  - round 35: `r35_roll_side_end2.png`: feet together and standing from 4.05 to 4.25 s, stride from 4.30 s.
  - round 36: `r36_roll_side_end2.png`: stride from 4.10 s.
- Game camera, 1.20-2.35 s: `r35_roll_game_1.png`, `r36_roll_game_1.png`.
- Raw frames: `docs/shots/round36/feel/r35_roll/roll_{game,side}/`, `r36_roll/roll_{game,side}/`.
- Trace `docs/shots/round36/feel/r36_roll/rolltrace.csv`, roll 1: press 4.80, then 8.64, 8.33 ... 5.52, 5.21 m/s (Dodge,
  13 frames = 0.65 s), then Free at 4.90, 4.80 m/s. Lowest speed from the press to 1 s later: 4.80 m/s (run speed).
  All four rolls in the capture: Dodge lasts 0.65 s (round 35: 0.8 s plus the fade).

## Note 6: the Arena's next wave as a centre banner
Owner: "arena, next wave in X seconds should be a banner".

Now (`GMBannerView.cs`, `GMBattleHud.cs`): during the Arena's break countdown the game's own centre banner (same band,
position at 14-23% of screen height, crimson threat colours, fade) reads `NEXT WAVE IN 4 SECONDS` / `Wave 2 of 20`
(`1 SECOND` singular), the number updating in place each second (5, 4, 3, 2, 1; no re-fade, the banner sound plays once
at most). It fades out when the wave comes. It hides while paused or picking and comes back after. A normal banner
arriving during the countdown (a Wager, the Champion) waits and plays in full after it. The plate's old
`Next wave in N s` line is removed; the plate keeps "NEXT WAVE" and the wave bar. `BattleArena.cs` is unchanged (UI only).

Proof (player, `-autotest ... -autotestProvince rimewatch -uishots ... -uiarena`, Keep Terrace Arena, first break):
- `docs/shots/round36/feel/r36_arena/ui/arena_banner_3s_w01.png`: "NEXT WAVE IN 4 SECONDS", "Wave 2 of 20".
- `docs/shots/round36/feel/r36_arena/ui/arena_banner_1s_w01.png`: "NEXT WAVE IN 2 SECONDS" (taken at 1.39 s left).
New test shots in `GMUITestShots.cs`: `arena_banner_3s_wNN`, `arena_banner_1s_wNN`.

## Files changed
- `Assets/Gravemarch/Core/Scripts/Hero.cs` (roll; `FreeMovement` split out of `Free`)
- `Assets/Gravemarch/Core/Scripts/RollTrace.cs` (new, test only)
- `Assets/Gravemarch/UI/Scripts/GMBannerView.cs` (countdown mode, kept announcements)
- `Assets/Gravemarch/UI/Scripts/GMBattleHud.cs` (`RefreshArena` drives the banner; plate line removed; ceil count by dispatcher)
- `Assets/Gravemarch/UI/Scripts/GMUITestShots.cs` (two shots, additive)
- `Assets/Gravemarch/Core/Editor/GMFeelBuildR36.cs` (new: the lane's build method)

## Not verified
- I-frames in the player: the clip capture forces `ClipInvulnerable`, so the trace shows 1 throughout. The window is the
  unchanged code condition (`state == Dodge`, 0.04-0.608 s) and Dodge now lasts 0.65 s; not measured against real hits.
- Roll with no direction held, the legacy roll, a roll into an attack, and the autopilot over a whole battle: not run
  (the four captured rolls all had a direction held). A second Space press 0.64-0.8 s after a roll is dropped, not buffered (as before).
- The banner: only the first break, on Keep Terrace (Rimewatch), was captured. A Wager or Champion banner during the
  countdown, pause/picker hide and return, later waves and the Cinder Seat were not captured.
- Not played by hand (Manual clip mode drives the intent); the feel at 60+ fps is inferred from the 20 fps frames and the trace.
