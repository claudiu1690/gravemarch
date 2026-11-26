# Round 35 scenery colour comparison

The fixed camera set contains 34 views across nine scenes. The table below records the two reference captures for pass 5. The pass 5 batch writes the same views with all three measurements and the individual checks that missed their targets. [Pass 5 results after capture](shots/round35/scenery/pass5/raw/colour.md) · [Capture log](shots/round35/scenery/pass5/raw/stats.txt)

Each pair reads **BEFORE → pass 4**. Y is mean linear Rec. 709 luminance. S is the mean HSV saturation of the saved sRGB pixels. Grey is the percentage of all pixels with S < 0.15, including black. Hue is the largest 30° bin as a percentage of pixels with S > 0.25 and V > 0.08.

For pass 5, Y must reach 85–120% of BEFORE, S must reach 0.38 (0.35 for Cold Harrow), grey must stay below 10% (15% for Cinderwick and Rimewatch) and the dominant hue should stay below 55%. The batch uses the full precision of each measurement. Cold Harrow’s original shoulder view contains the blown-out white disc. That reference remains in the Y comparison.

| Field | View | Y | S | Grey % | Hue % | Pass 4 Y / BEFORE |
|---|---|---:|---:|---:|---:|---:|
| Cold Harrow | 1 start | 0.06594 → 0.04468 | 0.735 → 0.263 | 0.26 → 29.34 | 33.12 → 34.84 | 67.8% |
| Cold Harrow | 2 landmark | 0.01828 → 0.02795 | 0.512 → 0.295 | 0.15 → 18.45 | 45.51 → 58.77 | 152.9% |
| Cold Harrow | 3 wide | 0.02177 → 0.02500 | 0.529 → 0.291 | 0.39 → 20.22 | 36.28 → 60.11 | 114.8% |
| Cold Harrow | 4 third | 0.39919 → 0.04089 | 0.371 → 0.287 | 42.78 → 31.74 | 45.32 → 36.54 | 10.2% |
| Gallows Heath | 1 start | 0.05891 → 0.05566 | 0.745 → 0.575 | 0.04 → 0.87 | 91.19 → 76.53 | 94.5% |
| Gallows Heath | 2 landmark | 0.05871 → 0.06537 | 0.662 → 0.528 | 0.05 → 1.01 | 54.66 → 67.44 | 111.3% |
| Gallows Heath | 3 wide | 0.05053 → 0.05555 | 0.668 → 0.481 | 0.04 → 1.64 | 61.51 → 59.08 | 109.9% |
| Gallows Heath | 4 third | 0.05071 → 0.05034 | 0.719 → 0.558 | 0.02 → 2.04 | 64.37 → 62.19 | 99.3% |
| Vesper Abbey | 1 start | 0.02478 → 0.02724 | 0.376 → 0.316 | 23.18 → 4.47 | 28.29 → 73.31 | 109.9% |
| Vesper Abbey | 2 landmark | 0.05212 → 0.04175 | 0.564 → 0.275 | 6.81 → 12.59 | 52.67 → 32.07 | 80.1% |
| Vesper Abbey | 3 wide | 0.03972 → 0.03786 | 0.515 → 0.272 | 8.30 → 9.11 | 38.05 → 27.41 | 95.3% |
| Vesper Abbey | 4 third | 0.05728 → 0.04832 | 0.484 → 0.409 | 17.63 → 4.26 | 21.95 → 37.97 | 84.4% |
| Blackfen | 1 start | 0.04514 → 0.04657 | 0.374 → 0.259 | 6.10 → 19.30 | 26.39 → 48.87 | 103.2% |
| Blackfen | 2 landmark | 0.03978 → 0.04037 | 0.319 → 0.236 | 16.33 → 11.49 | 35.10 → 36.02 | 101.5% |
| Blackfen | 3 wide | 0.04825 → 0.04679 | 0.447 → 0.321 | 6.56 → 9.59 | 19.74 → 52.33 | 97.0% |
| Blackfen | 4 third | 0.06540 → 0.06321 | 0.439 → 0.317 | 3.07 → 31.36 | 27.66 → 32.36 | 96.6% |
| Cinderwick | 1 start | 0.02468 → 0.02726 | 0.676 → 0.244 | 0.00 → 43.40 | 71.35 → 47.62 | 110.4% |
| Cinderwick | 2 landmark | 0.01617 → 0.01970 | 0.674 → 0.182 | 0.00 → 64.79 | 58.02 → 63.60 | 121.9% |
| Cinderwick | 3 wide | 0.02008 → 0.02769 | 0.686 → 0.205 | 0.18 → 52.02 | 84.27 → 55.63 | 137.9% |
| Cinderwick | 4 third | 0.03772 → 0.04843 | 0.659 → 0.272 | 0.33 → 29.85 | 50.57 → 64.01 | 128.4% |
| Rimewatch | 1 start | 0.08790 → 0.08313 | 0.446 → 0.196 | 0.62 → 55.32 | 68.81 → 53.69 | 94.6% |
| Rimewatch | 2 landmark | 0.04806 → 0.06559 | 0.540 → 0.159 | 0.17 → 71.26 | 90.10 → 68.16 | 136.5% |
| Rimewatch | 3 wide | 0.14840 → 0.13596 | 0.527 → 0.217 | 2.28 → 48.43 | 83.95 → 85.49 | 91.6% |
| Rimewatch | 4 third | 0.09514 → 0.09546 | 0.462 → 0.259 | 2.01 → 45.68 | 65.19 → 50.14 | 100.3% |
| Pale Keep | 1 start | 0.08421 → 0.08990 | 0.497 → 0.234 | 0.17 → 23.73 | 68.25 → 89.55 | 106.8% |
| Pale Keep | 2 landmark | 0.07513 → 0.06180 | 0.524 → 0.308 | 0.02 → 11.74 | 72.71 → 93.71 | 82.3% |
| Pale Keep | 3 wide | 0.07996 → 0.06025 | 0.513 → 0.324 | 0.01 → 4.85 | 76.88 → 96.77 | 75.3% |
| Pale Keep | 4 third | 0.06697 → 0.06446 | 0.520 → 0.264 | 0.63 → 23.00 | 51.17 → 90.87 | 96.3% |
| Keep Terrace | 1 start | 0.07940 → 0.06355 | 0.510 → 0.172 | 0.02 → 48.29 | 66.06 → 61.43 | 80.0% |
| Keep Terrace | 2 landmark | 0.07251 → 0.06960 | 0.501 → 0.222 | 0.07 → 37.13 | 73.58 → 87.91 | 96.0% |
| Keep Terrace | 3 wide | 0.08022 → 0.06047 | 0.509 → 0.163 | 0.01 → 59.34 | 76.47 → 76.86 | 75.4% |
| Keep Terrace | 4 third | 0.06388 → 0.05760 | 0.512 → 0.177 | 0.71 → 65.17 | 52.22 → 31.12 | 90.2% |
| Title · Wight Gate | 1 title | 0.04064 → 0.04561 | 0.633 → 0.415 | 1.07 → 13.64 | 32.14 → 33.62 | 112.2% |
| Title · Wight Gate | 2 wide | 0.03983 → 0.04377 | 0.638 → 0.421 | 0.97 → 12.47 | 31.58 → 37.06 | 109.9% |

An independent full-resolution PNG read reproduced the archived luminance, saturation, grey and hue values for all 68 reference images to the precision recorded by the capture tool. [Pass 4 measurements](shots/round35/scenery/pass4/raw/stats.txt)
