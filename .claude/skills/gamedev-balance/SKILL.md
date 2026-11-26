---
name: gamedev-balance
description: Balance and tune the owner's games (Ground and Pound, Gym Wars, Irongate City, Ashwood, or a new game) from the game dev brain - XP and level curves, difficulty and flow, cost curves, combat math (DPS, TTK, EHP), Monte Carlo and headless simulations, balance spreadsheets, playtests, analytics and KPIs, A/B tests. Use for "balance", "tune the curve", "is this overpowered", "simulate fights", "set up analytics", "plan a playtest", "read these metrics".
---

# Game balancing and analytics

Pages live in `E:/Projects/Game-development-wiki/wiki/balancing/`. Read `E:/Projects/Game-development-wiki/index.md` first, then:

1. The game's hub and the game repo's balance docs and config/data files (they win over the wiki).
2. Pick the method page: `Progression Curves and XP Formulas`, `Difficulty Curves and Flow`,
   `Cost Curves and Balance Methods`, `Combat Balance Math`, `Simulation and Monte Carlo Balancing`,
   `Balance Spreadsheets`.
3. Prefer measuring to guessing: write or run a headless sim in the game repo against the real formulas
   and data, report distributions (median, p10, p90), not single runs.
4. For player evidence: `Playtesting` (plan and observe), `Game Analytics and KPIs` (events, funnels,
   retention), `A-B Testing in Games` (sample size and stopping rules before starting).
5. Changes go into the game's data/config, with a before/after table and the expected effect on the
   KPIs to watch.

Cite the pages applied; label inference. File results into the game hub's Results section; log in
`E:/Projects/Game-development-wiki/log.md`.
