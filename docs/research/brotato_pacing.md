# Wave pacing for Gravemarch’s march test

**Brotato opens with 4–5 enemies every three seconds.** With six seconds left in one Danger 0 run, seven Baby Aliens were visible. For Gravemarch, bring the second pack into reach while the player is still swinging at the first. [Wave 1 data](https://brotato.unpacked.wiki/enemies/baby-alien/) · [Gameplay at 0:50](https://www.youtube.com/watch?v=OHZRrRLhHqQ&t=50s)

## Brotato — solo Crash Zone

At zero, surviving enemies disappear and queued spawns clear. On wave 20, you win by surviving the timer or killing the last boss early. [Wave rules](https://brotato.unpacked.wiki/topics/waves/) · [Wave ending](https://www.youtube.com/watch?v=OHZRrRLhHqQ&t=54s) · [Boss rules](https://teemo.dev/game-design/brotato/wiki/waves/wave-20/)

| Wave | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9–19, each | 20 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| [Seconds](https://brotatodb.com/waves/crash-zone) | 20 | 25 | 30 | 35 | 40 | 45 | 50 | 55 | 60 | 90 |

Schedules use PC 1.1.15.4, Danger 0, default enemy numbers. Visible counts are **single-frame estimates** from an earlier Generalist run. Kills and camera position affect them. The solo arena limit is 100 ordinary enemies across these waves. [Wave files](https://brotatodb.com/waves/crash-zone) · [Enemy limit](https://brotato.unpacked.wiki/topics/waves/)

| Wave | Visible in sample | Scheduled groups, seconds from wave start |
|---|---|---|
| 1 | [~7](https://www.youtube.com/watch?v=OHZRrRLhHqQ&t=50s) | From 1 s, 4–5 Babies every 3 s. That averages 1.5/s, delivered in bursts. [Data](https://brotato.unpacked.wiki/enemies/baby-alien/) |
| 5 | [~10–14](https://www.youtube.com/watch?v=OHZRrRLhHqQ&t=320s) | From 1 s, 8 Babies every 4 s. From 3 s, 3–4 Chasers every 5 s, accelerating to every 2 s. From 25 s, 1–2 Spitters every 6 s. [Data](https://teemo.dev/game-design/brotato/wiki/waves/wave-5/) |
| 10 | [~15–20](https://www.youtube.com/watch?v=OHZRrRLhHqQ&t=800s) | From 1 s, 8–9 Babies every 2 s. Add 2–3 Bruisers at 5 s, 2 Chargers at 20 s and 4–5 Chasers at 30 s. Their repeat intervals shorten from 8 to 5, 5 to 2 and 3 to 2 s respectively. [Data](https://teemo.dev/game-design/brotato/wiki/waves/wave-10/) |
| 20 | [~8–12, including boss](https://www.youtube.com/watch?v=OHZRrRLhHqQ&t=1990s) | Boss at start. Three overlapping schedules send groups of 5 every 3 s, starting at 1, 10 and 15 s, six groups each. At 20–25 s, 5 Fins and 1 Horned Bruiser arrive every second. From 30 s, groups totaling 6 recur every 6 s, accelerating to every 3 s. [Data](https://teemo.dev/game-design/brotato/wiki/waves/wave-20/) |

**Placement.** Groups scatter across the arena, cluster around a random point or enter at the edges. Ordinary spawns start at least 300 game units from the player. A red X gives 1 s warning, about 1.4 s for grouped edge arrivals. Standing on an expiring mark relocates it and restarts the warning. [Spawner](https://teemo.dev/game-design/brotato/systems/wave-scripting-and-spawns/) · [Markers](https://brotato.unpacked.wiki/topics/waves/) · [Red X](https://gameplay.tips/guides/brotato-ultimate-guide-to-enemies-and-waves.html)

**Variety.** Wave 1 starts with Babies. Wave 2 adds Chasers. Wave 3 keeps both and can introduce Chargers on Danger 1+ and a Fly on Danger 2+. A rare Gobbler can appear from wave 1, and a Looter can roll at 25 s on wave 3. On Danger 0, Spitters debut on 4, Chargers on 6, Bruisers on 8 and Pursuers on 11. [Roster by wave](https://brotatodb.com/waves/crash-zone) · [Rare spawns](https://teemo.dev/game-design/brotato/systems/wave-scripting-and-spawns/)

**Elites and hordes.** Danger 0–1 skips both. Danger 2–3 gets one special wave on 11 or 12. Danger 4–5 adds slots on 14/15 and 17/18. Normally the first two slots each have a 40% chance of extra ordinary packs instead of an elite. The third guarantees an elite. Wave 20 separately brings one boss, or two on Danger 5. [Special waves](https://brotato.wiki.spellsandguns.com/Elite_and_Horde_Waves) · [Boss schedule](https://brotato.unpacked.wiki/zones/crash-zone/)

**Shop break.** Untimed. Choose earned stat upgrades, resolve crates, buy weapons or items with materials, reroll stock, or lock an offer. Start the next wave when ready. [Upgrades](https://brotato.wiki.spellsandguns.com/Upgrades) · [Shop](https://brotato.wiki.spellsandguns.com/Shop) · [Developer overview](https://store.steampowered.com/app/1942280/Brotato/) · [Waves](https://brotato.wiki.spellsandguns.com/Waves)

## At one and five minutes elapsed

| Starting stage | Around 1:00 | Around 5:00 | Placement and breaks |
|---|---|---|---|
| Vampire Survivors · Mad Forest | Bats and zombies. Minimum 30 alive, checked every 1 s. [~15–20 visible at 1:04](https://www.youtube.com/watch?v=RMZnMzWn8yQ&t=90s) | Mudmen, a boss and a flower-ring event. Minimum 10, checked every 1 s. [~10–15 visible at 5:02](https://www.youtube.com/watch?v=RMZnMzWn8yQ&t=390s) | Ordinary enemies enter just outside the screen from all sides. Minute changes happen during play. [Stage data](https://hypegeiger.com/vampire-survivors/stages/mad-forest/) · [Spawn rules](https://vampire.survivors.wiki/w/Enemies) |
| Halls of Torment · Haunted Caverns | [~15–20 visible](https://www.youtube.com/watch?v=BEUJ6YGQ164&t=110s), mostly scattered skeletons | [~30–45 visible](https://www.youtube.com/watch?v=BEUJ6YGQ164&t=400s), approaching in clusters | Packs spawn within a range of the hero. Distant enemies can reposition around you. Combat continues through these marks on a 30-minute countdown, with level-up choices during play. Exact group sizes, intervals and radius at these marks are unverified. [Placement observations](https://steamcommunity.com/app/2218750/discussions/5/4029096058473717882/) · [Stage clock](https://hot.fandom.com/wiki/Haunted_Caverns) |

## Numbers to copy — Gravemarch playtest estimates

| Wave | Enemies visible | Group interval | Group size | Ground warning | Min. player distance | Wave length |
|---|---:|---:|---:|---:|---:|---:|
| 1 | 8–12 | 2.5 s | 4–5 | 1.0 s | 6 m | 25 s |
| 2 | 12–16 | 2.25 s | 4–6 | 1.0 s | 6 m | 35 s |
| 3 | 16–22 | 2.0 s | 5–7 | 1.0 s | 7 m | 45 s |
| 4 | 20–26, elite included | 2.0 s | 6–8 | 1.0 s | 7 m | 60 s |

Open wave 1 with two marked packs, one ahead and one on a visible flank, 6–8 m away. Refill toward the visible target each interval. Aim for first contact within 3 s and at most 2 s between reachable targets thereafter.
