# Round 40 Purge Core pacing proofs

Use the quick copy on Core A’s machine. The runner builds one player, launches each hunt in its own visible 1920×1080 window, waits for it to exit, and writes a fresh save and log inside the copy. Before each build or launch it checks every Gravemarch player and the project path of each Unity editor. An editor on another project can keep running. A Gravemarch player, an editor on this copy, or an editor whose project cannot be identified stops the batch. The build uses the merged PLAN and the grown fields. All stages omit `-purgefake`.

## Run the tuning batch

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\quick'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\docs\shots\round40\r40_core_run.ps1 -Stage Tune
```

This builds once through `Tools\RunUnity.ps1 -projectPath E:\Projects\Gravemarch_lanes\quick -Method Gravemarch.CoreEditor.GMR40Purge.Player` into `Builds\Player_r40_purge_core\Gravemarch.exe`. The editor log, editor save, player logs and player saves go under `Logs\r40_purge_core\<batch>\`. Five seeds each run Cold Harrow battle 1 (40010–40014), Cold Harrow battle 4 (40040–40044), and Vesper Abbey battle 1 (40070–40074). Hunts use `-autotest`, `-purgeproof run` and `-proofscale 3`. The proof restores its requested speed after a picker resumes. Timings in the result are game seconds.

The first Abbey hunt takes five milestone PNGs. Every hunt writes a full player log and a shorter `<run>-purge.txt`. `hunts.csv` separates tuning and final rows. `review.txt` lists misses, and the script exits with an error if any checks fail. Return those files to Core for the next tuning pass if the accelerated runs miss.

## Take final measurements

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\quick'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\docs\shots\round40\r40_core_run.ps1 -Stage Final -ReusePlayer
```

Use the same player that produced the accepted tuning rows. Compare `player-hash.txt` across batches for both the executable and the managed gameplay assembly. This runs **one** normal-speed hunt each on Cold Harrow, battle 1 at seed 40010 and battle 4 at seed 40040. Both runs omit the speed argument and must log `scale=1.00 scaleApplications=0`. Each captures 0:05, 2:00, captain arrival, a call, and the last eight under `docs\shots\round40\purge\core\<batch>\<run>\`. The lead’s human stopwatch target is 6–8 minutes.

## Verify performance and the pull film

```powershell
Set-Location -LiteralPath 'E:\Projects\Gravemarch_lanes\quick'
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\docs\shots\round40\r40_core_run.ps1 -Stage Evidence -ReusePlayer
```

The FPS run requires exactly 104 waiting bodies on Cold Harrow at radius 50, at least 60 average FPS and at least 50 FPS for the slowest 1% of frames. It measures a continuous 20 seconds of wall time at normal speed with zero screenshots in the sample. The film separately records one pull over 450 consecutive JPEGs at 30 simulation frames/s. To run all three stages in order with one build, use `-Stage All` in place of `-Stage Tune` in the first command. Omit `-ReusePlayer` to build once at the beginning of any individual stage.

## Encounter values to verify

| Battle | Wide roll / standing | Road roll / standing | Wide / road spacing | Ordinary pack sizes | Calls | Plain wide / road kills |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 144 / 44 | 156 / 18 | 18 / 12 m | 1–4 | 14 × 14 | 343 / 355 |
| 2 | 184 / 56 | 192 / 22 | 18 / 12 m | 2–3 | 14 × 16 | 411 / 419 |
| 3 | 220 / 64 | 224 / 26 | 19 / 13 m | 2–4 | 14 × 18 | 475 / 479 |
| 4+ | 276 / 72 | 264 / 32 | 19 / 13 m | 3–6 | 14 × 20 | 559 / 547 |

The arriving captain has 4.5 times his previous Purge health (6,300 in battle 1). Each call fills vacancies among his six front-rank soldiers. He can withdraw up to 14 m on clear ground and fight from behind them. Hits from the front can strike an intervening soldier. A flank or a broken rank exposes the captain. His escort and the called soldiers pay their usual share of the kill budget.

The reference rows use the Muster, no event, zero skulls and a vault. The first wide roll budgets 69 homes before named guards spend their share. In battle 1, singles and pairs can patrol near entry. Larger packs stay beyond the near band. The Lord modifier takes 80% of the revised local roll. The optional Reaping guard adds its actual body count to the kill ledger. The 104-body benchmark forces its own standing load.

| Receipt | What to check |
| --- | --- |
| `start`, `opening`, `entryView` | Correct scene, merged plan, two entry packs in view, legal home spacing, and the appropriate roll and standing from the table. |
| `result`, `checks` | Bot total 300–360 s. Captain life 60–120 s. Cleanup under 75 s. All roll bodies dead and actual kills equal the live plan ledger. |
| `threshold`, `arrival` | The herald fires on roll deaths 108, 207 and 117 for the three test scenarios. Arrival follows four game seconds later. Report the actual threshold time separately, including the original 195–300 s reference window. |
| `callDue`, `call` | First call within 15 m, then at each fourteenth of health lost (13/14 through 1/14 remaining). Check all fourteen waves and their individual count increases. `nearestSummon` in the result must be at least 2.75 m from the hero at placement. |
| `captainDown`, `result` | Compare `liveCalls` with the 14 raised over the entire hunt. `guardBlocks` counts hits taken by a soldier in the attack path. Compare these with captain life and cleanup across seeds. |
| `gaps`, `aggro`, `place`, `startle` | Quiet gaps average ≤5 s, maximum ≤12 s, at most one third over 8 s. Largest battle 1 pull ≤4, battle 4 ≤6. Report battle 1 quiet chasing peak against 4. Second-line members spawn offscreen at least 22 m away. Natural offscreen wakes and unsafe placements must both be zero. |
| `result`, `rewards`, `reaping` | Battle 1 gains 9–12 levels. Battle 4 plans six picks at entry level 28, with five to seven accepted as a near miss. All guarded shrines must be claimed with their eight registered kills. Reaping counts the kills since actual captain arrival. |
| `clock`, `fps`, `film` | Accelerated hunts report scale 3 and at least one application. Final hunts report scale 1. The FPS receipt requires `sampleShots=0`. The film receipt requires `pulls=1` and `cleared=True`. |

## Measured baseline

In batch `20261128_141919_1635620`, the five-seed median Cold Harrow totals were 129.0 s in battle 1 and 141.6 s in battle 4. Median captain lives were 11.7 s and 13.2 s. Abbey battle 1 took 156.3 s at the median. All 15 runs won.

The next 3× batch (`20261128_153457_1442452`) still had captain lives of 38–47 s in Cold Harrow battle 1, 16–31 s in battle 4, and 29–38 s at Vesper Abbey. Its ten completed hunts won. The table above is the second tuning pass. Rerun `-Stage Tune` to measure it.

The earlier FPS receipt shows 104 standing throughout, 437.43 average FPS and 200.74 FPS for the 1% low. The old Hold runner scheduled a second Warden close-up during the measurement. It recorded `sampleShots=1`, which failed the clean-sample check. The revised proof suppresses those legacy camera cuts.

The separate PLAN table runner (`-r40plan table`) still contains the previous round’s fixed expectations. Use the pacing runner above for Decision B. The project ignores `docs/shots/` in Git, so include the updated PowerShell file when transferring this lane.
