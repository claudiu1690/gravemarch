# Deeds + Setups: build plan (Opus, 2026-12-18)

Plan only. No code changed; Unity, dotnet and the game were not run. Built from `setup_infusion_2026-12-18.md`
(owner decisions at the end win), `deeds_setups_detail_2026-12-17.md`, `replay_plan_2026-12-17.md`, both 18 Dec
reviews, `setup_looks_survey_2026-12-18.md` and `deeds_visuals/design.md` (style B). File:line refs are from the
tech review. **(P)** = start value the bot tunes. **No round starts without the owner's go.**

## 1. What gets built (final decisions)

| Piece | Decision |
|---|---|
| Setups per hero | Plain start (no bonus; Oathsworn / Unbound) + 4 Domain setups: Knight Rimebound, Headsman, Red Marshal, Gravebreaker; Sorcerer Winter-Sworn, Witch-Marked, Tide-Caller, Bone-Reader. Plus rule setups The Penitent and The Lone Hand (both heroes). Earned: first finished Path of that Domain, with that hero. Setup gives the skill in hand, no points, gates no card. |
| Frost | 1 Chill stack per weapon hit. Lords and the Regent resist the freeze (short boss freeze immunity, a number only, never on screen). |
| Blood | Weapon hits heal 5% of their damage, own per-second limit (P, 3% of life a second, off screen), own STATS row "Weapon life steal: Red Marshal 5%". |
| Bone | Up to 4 bones circling the hero (long bone, rib, long bone, skull; tilted ring 0.8 m, 60°/s, no trail), one per hit of the heavy swing/cast. Only a blow from a foe or projectile breaks one, max one per 0.25 s; hazards never break. 6% less damage each, inside `Stats.DamageTaken` (40% floor holds). No free Bone points. Card: "When your heavy swing hits, a bone circles you." |
| Hex | Second stroke: a crit calls a plain `Skills.Arc`/`Line` 0.35 s later, same place, guarded by `Skills.SecondStroke`; never re-enters `Resolve`. Knight 35% (P), Sorcerer burst 2 m at 50% (P), one per cast. Violet is fine on Hex. |
| One swing counter | Hero-level count of resolved weapon swings, reset at battle start, shared with Marshal's Cleave / Sundering Blow (`Abilities.Cleave.cs:35-37`, `SkillTracks.CleaveEvery`): heavy = every 3rd, 2nd with Relentless / Quick Verdict. RMB heavy excluded. Sorcerer: `boltCasts` step 3, one plate per cast. |
| Colours | Setup colours the swing trail, hit FX and bolt core; runes keep blade glow and staff flame; plain start unchanged; Path A/B keep their own looks. |
| Looks | Lord looks stay the hero's own armour. A setup's new look is worn once its whole Domain banner is full (Knight 6/8/8/4, Sorcerer 4/6/6/4 Paths); before that: own armour + setup colours. 8 looks from owned Sidekick parts, Synty shader kept, grips copied. |
| Deeds | Own file `gravemarch_deeds.json` (both heroes, stable string ids for later Steam achievements, unread ids, last setup per hero). Survives START ANEW; only runes reset. Count is computed from the catalogue, never typed. |
| Cut for good | "Domain cards from the first battle" line; Bone's 3 points; plain +10%; the 3.1 recolours. |

## 2. Rules baked into every Codex brief (copy verbatim)

- Owned art only; keep Synty shaders and materials; no flat fills (tinted pack sprites x leather); no text
  overflow, nothing under 24 px, no "…"; text fits at 1280x720, 1920x1080, 3840x2160.
- No key hints or key caps on screen (only the existing 1-8 numerals and the Sigil plate).
- Never the words "pays", "Fork", "line"; no rank numbers or "later you get" teasers; label every picker.
- Card stats as %, never old -> new. THIS MARCH never lists skills.
- No bone throwing: nothing leaves the hero toward a foe from the setup.
- Hidden combat rules never on screen (life-steal limits, the 40% floor, falloff, "never calls another",
  hazard ticks, boss freeze immunity, the sword's extra crit).
- Unique skill VFX: no effect shared with another skill on one screen (Hex burst is not Witchfall's).
- Never write the owner's LocalLow saves: every test run uses `-savedir <temp>`; check LocalLow timestamps after.
- Codex never commits, never runs dotnet/csc/msbuild/Roslyn or Unity. The lead compiles, tests, builds, commits
  (branch `round37` only, when the owner asks). Max 3 game windows at once.

## 3. Streams and file ownership

Two streams: **A = main (`round37`)**, owns every shared system. **B = the one sandbox lane**
(`E:\Projects\Gravemarch_lanes\setups`, GM_SANDBOX build to `Builds\Sandbox`), created from main after A2 lands,
visuals only. B never edits A's files; A adds empty seams in A2 that B fills.

| Owner | Files |
|---|---|
| A | `Hero.cs`, `Skills.cs`, `Enemy.cs`, `Stats.cs`, `Build.cs`, `Campaign.cs`, `MarchRun.cs`, `GM.cs`, `DomainRules.cs`, `Abilities*.cs`, `SkillTracks.cs`, `SorcererCombat*.cs`, `FxPool.cs`, `Battle.cs`, AutoPilot*, all `UI/Scripts` screens, audits, new `Deeds*.cs`, `Setups*.cs` |
| B | `GMFxWeaponHook.cs`, `GMFxBlade.cs`, `SorcererFx*.cs`, `KnightLooks.cs`, `KnightLooksBuild.cs`, `SorcererSandboxBuild.Looks.cs`, `GearLooks.cs`, `HeroBody*.cs`, new `SetupLooks*.cs`, `SetupFx*.cs`, `BonePlatesView.cs`, sandbox showroom |

## 4. Before round 1 (lead + Opus, no Codex)

- Refresh style B mocks (`deeds_visuals/_build`): picker with "YOUR SWORD"/"YOUR STAFF BOLT", "YOUR LOOK" (lock +
  sentence), the two rule setups, Sorcerer Paths list (24 names); DEEDS page with the LOOK line in each SETUP box;
  remove "cards from the first battle" and "3 Bone points" text; header count from the catalogue. Owner approves.
- Settle the Deed total: Paths 54 + Lords 14 (8 + 6) + Domains 12 + Feats 11 = **91**; detail doc and mocks say 91.
- Owner answers the open questions in section 7 (defaults stand if not).

## 5. Rounds

| # | Stream | Goal | Touches | Must NOT touch | Acceptance (lead runs) | Ends with |
|---|---|---|---|---|---|---|
| **A1** | A | Deeds data + save + triggers. Pre-existing fixes: Muster Hall "FIRST SKILL ... by level 5" (`GMMusterHall.cs:381-389`) becomes the setup line slot; "Battle X of 9" (`:430, :593`) reads `MarchRun.Steps`. | New `DeedsCatalogue.cs` (ids built from card data, not hand-typed), `DeedsStore.cs` (own file, `-savedir` override, sandbox mock set); triggers on battle events: Path last card, Lord killed in a won battle, Lord-win rows from `KnightLooks.WinsForIndex`, Domain bonus earned live (not the `earned[]` resync, `Campaign.cs:427-431`), 11 Feats. Backfill Lord rows/Storm from `LordWins`/`StormOpen`. START ANEW (`GMMusterHall.cs:593-612`, `GM.cs:527`) keeps Deeds. | `SaveVersion` (stays 11), checkpoint layout, any screen | New editor `GMDeedsAudit`: unique ids, 91 rows, every Path name exists in card data, forbidden words, no hidden rule text. Save round-trip incl. START ANEW and an old save. AutoPilot march, 3 seeds per hero, `-savedir` temp: deeds file written, Paths finished per march logged, LocalLow untouched. | Compile + editor tests |
| **A2** | A | Setup core + shared swing counter + seams. | `Setups.cs` (12 ids, unlock from Deeds), start state (starter in a slot, no points, `AllowedDomains` unchanged), `MarchRun.Checkpoint` field so Continue restores, `-setup <id>` on `StartHeroForTest`, Quick Play, debug panel, all AutoPilots (logged in the march note, `AutoPilotPlayerMarch.cs:296`); off under `-oldstart`/`-legacyanim`. Hero swing counter (D1) driving cleave + plate events. Seams: `SetupLooks.Resolve`, `SetupFx.*` (empty). `GMLevelUpCardsAudit` learns setups and loses the removed crowd-skill check (`:55-57`). | Card texts, FX, looks | `GMLevelUpCardsAudit` passes for 12 setups x 2 heroes. Cleave cadence bot: cleaves a minute within 5% of before (with/without Relentless). Continue after quit keeps the setup. AutoPilot march per setup, 1 seed. | Compile + editor tests; B lane is cut from main here |
| **A3** | A | Frost, Blood, Hex effects + text + ledger. | Weapon-hit flag through cleave/shockwave `Arc` calls (`weaponSetup`, not `WeaponBlow`, per D2); Chill per hit + hidden boss freeze immunity (`Enemy.cs:877-890`); Blood heal on `weaponHit` with own limit; second stroke at `Hero.cs:1163/1229` and after depth-0 `Strike` (`SorcererCombat.Bolt.cs:298`), `Battle.After(0.35f)` + live check, frozen origin, same `maxHits`. Ledger sources "Second stroke", "Weapon life steal". STATS rows (`Stats.cs:58-59`) name the setup, no limit numbers. Card/picker sentences. Calls `SetupFx` seams. | Shared 3% limit, `Resolve` state (oath swings, cleave count, bot counters) | Editor test: a second stroke never calls another; `oathSwings`, cleave `swings`, `SwingStats` unchanged by it. Bot 3 seeds x 3 setups x 2 heroes: Lord tells cancelled by freeze a minute, healing a minute at Blood 0/6/9, second-stroke share. Text audit for hidden rules. | Compile + editor tests |
| **A4** | A | Bone plates logic + HUD pips + Second Ward fix + sweep bot. | Plates in `Stats.DamageTaken`; break in `TakeHit` after shields (`Hero.cs:1617-1618`), only `src != null` or projectile, 0.25 s gap; hazard callers (`FloorZone.cs:156`, `PyreFire.cs:58`, `BattleRegent.cs:518`, `StormStrikes.cs:407`, `Horde.cs:1161`) never break. Plate ledger. Bone pips by the life bar (owned HUD sprites). Second Ward plates as held leases (`FxPool.cs:235`, `Abilities.Wards.cs:53-127`, `KnightFxFork.Lane4.cs:853+`). New `AutoPilotSetupSweep` (section 6). | `FxPool.Budget`, Bloodstones | 100-foe soak 10 min: Second Ward plates never vanish. Standing in a hazard 10 s: 0 plates lost. Sweep dry run 1 seed x all setups. | Compile + editor tests |
| **B1** | B | Colour split + hit effects. | Trail override in `StartTrail` (`GMFxWeaponHook.cs:68-76`, works with no rune ribbon), setup Domain wins in `DomainTrail`; tint path for owned Knight slash/hit (`GMFxBlade.cs:148`, `GMFxWeaponHook.cs:123-131`, 6-a-frame cap); `Ink` override on `BoltCast` core + burst; Blood rune drip per D3; hit FX: Frost `frost_hit`, Blood wine thread + `burst_blood` family, Hex violet/soot copy of the Hovl slash and a Sorcerer burst that is not Witchfall's. | Staff flame, blade glow, Path A/B looks, Lord Sigils | Showroom: 4 setups x base/A/B side by side per hero; a Sigil cast in each colour; Frost next to the Storm trim. Full-res stills checked by the lead. | **Owner sandbox** (opens on the colour showroom) |
| **B2** | B | Circling bones + second-stroke visual polish. | `BonePlatesView` (meshes: `FX/Redesign/Meshes/SM_Prop_Bone_01`, `SM_Env_Bones_Ribs_01`; `PolygonDarkFortress` `SM_Prop_Bone_03`, `SM_Prop_Skull_01`; warm-ivory copy of the Synty bone material), held leases or hero-owned objects; arrive spiral, break toward the attacker with `bone_chips`. | Bone storm Sigil material | 22 m still with 100 foes: plate count readable in 1 s; Knight with Second Ward + plates, Sorcerer with Bloodstones + plates, plates alone; clips of arrive and break; 5-second clip per setup, a stranger names it. | **Owner sandbox** (opens on bones + second stroke) |
| **B3** | B | 8 setup looks + the switch. | Separate per-hero list keyed by setup id (not `KnightLooks.sets` / `SorcererCatalogue.looks`; no save field); recoloured maps via `GearLooks` sorting; grips copied (`swordPath`, palms, grip Ys; staff/ray seat `SorcererCombat.cs:131-138`); `SetupLooks.Resolve` = banner full ? setup look : Lord look, used by `GM.DressBody`, `HeroPreview.DressForMenu`, Muster Hall `Dress` (A adds the calls in A2). Sorcerer Hex: lighter robe or gold edging; Bone: B04 wings or the bone shoulder attach, both built for the owner to pick. | Lord looks, `knightLookIndex` clamp | Material audit of new parts (no pink). Full-res grip close-ups, idle and mid-swing. | Compile + editor renders |
| **B4** | B | Looks sandbox review + fixes. | Looks showroom from the game camera: all 8 with weapon, horns/wings/capes against the 360° finisher and staff. | | Owner's eye; lead checks close-ups first. | **Owner sandbox** (opens on the 8 looks); on OK, merge B into main and delete the lane |
| **A5** | A | DEEDS page (style B) + entries. | New `GMDeedsScreen`; title DEEDS button + pip (`GMTitleScreen.cs:52-58`, panel grows); Hall DEEDS button + setup on the CAMPAIGN row; pause 5th tab (`GMPauseScreen.cs:75-89, 378-386`: tabs 144 wide or header moved, cycle by `tabs.Length`, digit 5); `GMPauseAudit` (`:87, 128`) and `GMUIMockShots.cs:168` loop all tabs. Pad/keyboard nav like `GMRewardScreen.Update`. | Battle code | Text-fit check on all 54 Path names at 1280x720 and 3840x2160; `GMPauseAudit` passes on 5 tabs; render vs `deeds_b` mock side by side. | Compile + renders |
| **A6** | A | Setup picker (style B). | Picker in the Hall scene before `TravelFromHall` (after BEGIN/START ANEW, not Continue); banners, lock sentences ("Finish any Frost Path with the Knight-Marshal."), YOUR SWORD / YOUR STAFF BOLT, YOUR LOOK with lock + "A setup wears its own look once its banner is full. Until then you wear your own armour.", last used lit, new pip; rule setups as in the approved mock; sandbox "pick any". | | Render vs mock; every setup selectable by mouse, keys, pad; forbidden-word scan. | **Owner sandbox** for A5 + A6 (opens on DEEDS page / picker with mock Deeds) |
| **Mid** | lead | Midpoint player build (A1-A6 + B merged). | | | One march per hero via the picker; `-setup` march per setup; material audit of new assets; input test; LocalLow untouched. | **Player build** (`Builds\Player_ds_mid`, lead checks; not `Build/`) |
| **A7** | A | Battle plate + reward Deeds page + result block + banner look reward + Feats tab. | Plate top right behind level-up and banners (`GameEvents.Banner`), clear of `HudBossFeed`; reward page order Rune -> Skill -> **Deeds** -> Look (`GMRewardScreen.cs:331-336`), new-setup half page; "DEEDS THIS MARCH" + NEW SETUPS + NEXT SETUP only on the march's last result (`GMResultScreen.Regent.cs`); last banner Path -> Deed plate -> existing "New look" page. | Per-battle result | Bot march with forced Deeds: plate never over cards; reward page order; render vs `pieces_b`. | Compile + renders |
| **A8** | A | Rule setups. | The Penitent: no flask, flask cards out of the deal, kills heal a little (P). The Lone Hand: 3 slots, main attack +50% (P). Opened by their Feats. | Domain setups | `GMLevelUpCardsAudit` for both; sweep 3 seeds each. | Compile + editor tests |
| **A9** | A | Sweep, tuning, final checks. | Tune P values only, no new rules. | Design | Full sweep (section 6); all audits; text fit; one play-through per hero; 30-min soak (battle code changed); player shots of every owner-visible item, checked full size, then deleted. | **Player build** -> mirror `Build_previous\`, then `Build\` |

**Order:** A1 -> A2 -> (A3, A4) ‖ (B1 -> B2 -> B3 -> B4) -> A5 -> A6 -> Mid -> A7 -> A8 -> A9. A5 can start
beside B3/B4 (screens only). 13 Codex rounds (A1-A9, B1-B4); with two streams about 9 rounds of wall time,
plus owner sandbox reviews (B1, B2, B4, A6).

**Cut order if short:** A8 rule setups -> battle plate (A7) -> reward-screen Deeds page (A7) -> Feats tab ->
hit effects in B1 (trail and bolt tint stay). **Never cut:** the sentence on card and STATS, the looks, the
Deeds save, the bot sweep.

## 6. Setup bot sweep (`AutoPilotSetupSweep`, A4; full run in A9)

10 seeds x 5 setups (7 with rule setups) x 2 heroes, Night, `-savedir` temp, max 3 windows. Logs: marches won,
battle reached, time to clear battles 1-2, life lost battles 1-4, flasks drunk, main-attack damage share, weapon
freeze time, Lord tells cancelled by freeze a minute, healing a minute (Blood 0/6/9), plates held on average,
blows thinned, damage plates took off, second-stroke share of swings / foes hit / damage share, Paths and Deeds
per march. Extra runs: starter never upgraded; no cards from the setup's Domain. **Pass:** every setup's wins
within 15 points of plain (P), none best on every measure, Blood drinks at least half of plain's flasks, plates
average 1.5 or more (else a hidden one-break-a-second cap), the 40% floor not reached by a Bone Knight. Near
misses are fine.

## 7. Open questions (defaults stand if the owner does not answer)

1. **Does the Knight's cleave and shockwave count as "your sword"** for Chill, heal and the second stroke (D2)?
   Today it does not. Default: yes (the brief's line says so).
2. **Blood rune on a setup-coloured bolt** (D3): keep its blood drip or drop it? Default: keep (runes all still work).
3. **Lord look milestones:** code 1/8/20 or design 1/5/12? Rows read the code either way. Default: keep 1/8/20.
4. **Rule setups in the picker:** two extra banners (narrower row) or a small pair beside the plain banner?
   Decided on the refreshed mock.
5. **Deeds reset:** is there ever an Options "reset progress"? Default: no.

Flagged only: Bone 6 already fires a bone shard at the next foe when a Brittle foe dies (`DomainRules.cs:71`);
it is a Domain bonus, not the setup, and stays unless the owner says.

## Owner speed-ups (18 Dec) — these override the table above

1. No midpoint player build. One player build only, at the end (A9): mirror `Build_previous\`, then `Build\`.
2. Two owner sandbox checks instead of four:
   - Sandbox 1 (combat): after B3 — colour split, hit effects, circling bones, second stroke and the 8 looks together. B1, B2 and B4 no longer end with their own sandbox; B4 becomes fixes from Sandbox 1.
   - Sandbox 2 (screens): after A7 — setup picker, Deeds page, title/Hall/pause tab, battle plate, reward-screen Deeds page, result block, Feats. A6 no longer ends with its own sandbox.
3. Lighter per-round checks: compile + quick editor test per round. Full bot runs only twice: the sweep dry run after A4 and the full sweep in A9. Soak/hazard tests stay in A4 and A9.
4. Still two streams only (main + one sandbox lane); no third lane.
Target: about 7-8 hours of work plus the owner's two sandbox checks.
5. Builder (owner, 18 Dec): Opus agents write the code for every round, not Codex. Same rules: no commits, no dotnet/csc/msbuild, no Unity or game runs by the builder; the lead compiles, tests and builds.
6. Lead change (18 Dec, for speed): stream B works in the main working tree on its own files only (the ownership table above), not in a separate lane copy; the owner sandbox exe is built from main with GM_SANDBOX. Both streams never edit each other's files. Rounds chain without asking (owner).
