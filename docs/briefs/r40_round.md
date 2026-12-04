# Round 40: the owner's round 39 review (lead, 2026-11-28)

Notes: `docs/briefs/r40_owner_review.md` (10 notes). Step 8 (brief `docs/briefs/step8_build.md`) is NOT built
this round. Research first for notes 2, 4-6, 7 and 10: `docs/research/r40_research.md` (an Opus research agent).

## Git
Only `main` (round 36) and `round37` (all work). Lane copies commit on their own `round37`; Core A merges with
`git fetch <copy> round37` + `git merge FETCH_HEAD`. No new branches. Never push. Commit only own work; generated
scenes/prefabs/GMCoreLibrary/GMGearLooks churn and line-ending-only files stay out of commits.

## Lead defaults (owner may change)
- Note 1: no level counts anywhere on the conquest map (cards, tooltips, tags). The defeat screen keeps
  "LEVEL BACK TO".
- Note 2: rewrite the province card from the research: a short list of what you get, each with an icon from the
  owned Synty INTERFACE sprites and a plain noun phrase (e.g. "Hex point", "Gear: a helm", "Pick 1 of 3 relics" style
  wording as the research suggests); hover explains. Drop "Switches on now", "If you win", "Loot here" headings.
  Every chip and line fits inside its frame at 1920x1080 and 1280x720.
- Notes 3-6, battle 1 only (and the start of battle 2), from the research:
  - wanderers spread over the field and roam on paths in view of the start camera; never parked off to one side;
  - enemies arrive one or two at a time in battle 1, from the front and sides (no full ring), lower peak;
  - a basic Risen Soldier takes several level-1 attack hits (the research gives the number); tougher enemies
    more; later battles keep their step 7 numbers unless the research says the curve breaks;
  - the owner accepted 9-10 level ups in battle 1; fewer kills may lower that; near-miss is fine, no top-up rule.
- Note 7: rebuild the top battle HUD on the existing textured plates (no flat band); show what the research says
  helps (e.g. level and XP, the current goal, the act/sky step, captain/boss warnings). No Hold timer (step 7 rule).
- Note 8: the skull tooltip in full words, singular/plural right, saying what it adds to the next battle there.
- Note 9: find NEXT GROUP. If it is debug or proof UI, it never shows in the player; if it is a real control,
  rename it to what it does, label it, or remove it.
- Note 10: every battle field reads as a world to the horizon from the battle camera: extend ground and dressing
  (owned Synty art), cliffs/fog/darkness at the edge as the research suggests; no tower or prop past the ground;
  no flat colour visible anywhere. Pale Keep first, then every other field.

## Workflow (as rounds 37-39)
- Copies under `E:\Projects\Gravemarch_lanes\` (`quick`, `carry`, `rules`, `domains`), each reset to the main
  `round37` tip after Core A's seam/WIP commit. Codex (gpt-6.2-astra) writes the code; Opus runs Unity and commits.
  If Codex hits a usage limit, Opus codes instead.
- Proof builds go to `Builds\Player_r40*`. `Build\` only after the lead's go (mirror to `Build_previous\` first).
- At most 3 game windows at once (the PC crashed with 7). Player proof runs need visible windows.
- Standing rules: as `docs/briefs/r38_round.md` (copy verbatim into every Codex brief).
- UI rule (owner): reuse the existing component art (B2 map, round 37 HUD sprites, frames, plates, buttons); no
  flat colour fills; text fits at 1920x1080 and 1280x720; side-by-side shots with the current UI for every change.

## Owner change (2026-11-28, after the research)
"most are one hit. i want one hit but not 5 at a time." Basic enemies stay one-hit kills: no battle 1 HP change.
Notes 4-6 are fixed by fewer enemies at once (singles and pairs, front arc first, peak 28), not by tougher enemies.
Then (2026-11-28): "don't send 2-3 at a time... let the player agro them... do what the other games do". Battle 1 works
like an action RPG: singles and pairs are placed across the field, idle or on patrol, and come only when the hero
gets near (start value 9 m with line of sight) or hits them. No spawning at the player and no ring. Refills are
placed out of view (25 m or more) and also wait. One-hit kills stay. Battle 2 onward keeps step 7 for now.

## Owner decision: the Hold becomes a cleared field (2026-11-28)
On Fable's `r40_clear_idea.md`: "replace hold, captain dead and field empty, no, the captain will come when you kill
3/4 of what's already there.. it will come and summon other skeletons. 100m sure. make sure this battle is still 6-8
minutes long i don't want it to end in 2 minutes". It replaces every Hold. You win with the captain dead and the
field empty. The captain arrives at 3/4 of the placed enemies dead and summons skeletons. Cold Harrow and Gallows
Heath grow to 100 m. 6-8 minutes. The name ("Purge", Fable's pick), the HUD count and the Reaping stay on defaults
until the owner says. Build brief: `docs/briefs/r40_purge_build.md` (Fable).

Owner (2026-11-28): "Purge is fine. Kill count yes. The reaping yes." The name Purge, the HUD kill count and the Reaping counting from the captain are decided.
