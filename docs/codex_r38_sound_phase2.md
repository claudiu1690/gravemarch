Phase 2. Core A built `Builds\Player_r38_sound_before` (GMAudio check OK, R37 menu audio OK) and ran your runner with
`-Tag before`. All results are in `E:\Projects\Gravemarch_lanes\quick\Builds\testsave_r38_sound\before\` (title,
cold_harrow, rimewatch, pale_keep, captain_video: summary.txt, sound\session.log, sound\battle_*.log, player.log,
r38_sound_video.mp4). 0 player exceptions in all five runs. Key facts:
- Title: music request Menu -> missing (twice); CreateHero also silent. ConquestMap starts at -23.94 dB.
- Every battle: Enemy swing / hit on hero / voice / step = 0 requested, 0 played. Enemy deaths 288 played in Cold Harrow.
  Hero hurt played once in Cold Harrow despite 91,994 damage taken.
- Battle music effective dB min/median/max: Cold Harrow -11.94 / -9.94 / -6.94; Rimewatch -9.94 / -9.94 / -6.94;
  Pale Keep -11.44 / -9.94 / -6.94; pause/choice -12.94. "Other" category dropped 296 of 645 in Cold Harrow: say what
  those are.
- Captain video: master WAV peak **+1.62 dBFS, samples at or above 0 dBFS** in the before mix. The after mix must not clip.
- The Pale Keep bot lost at 352 s (level 7, no Regent kill); that is the bot's strength, not sound. For the after runs,
  make the Pale Keep check accept a fight that reaches the Regent (or give the Keep run the same seed/args that round 37
  won with, see docs/quick_state_r37.md "B measured": seed 2, depth 5), but do not weaken the game.

Note on git (owner, 2026-11-27): there are only two branches, `main` and `round37`; this copy is now on `round37`. No
new branches anywhere. You still do not touch git.

Now do Phase 2: items 1-7 of the brief (menu music, battle music level, enemy swings/hits/voices/footsteps/deaths with
captains/elites/Lords/Regent louder and distinct, flask drink + flask ready, keep round 37's wins, audit counts), the
`GMAudioR38Sound.Player` entry, and the runner's after checks (add: master peak below 0 dBFS; enemy categories > 0 in
every battle; Menu music started on the title; flask cues counted when flasks were used/regained). Update
`docs/sound_state_r38.md` with the causes (with these before numbers) and the changes. Same rules as before. Then stop
and report what Core A must run.
