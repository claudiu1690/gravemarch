# Round 30: the Pale Keep made readable, the Regent armed, the province card fixed (lead, 2026-11-24)

Owner's words (2026-11-24): "go with 1. also the open to attack component on the right on the map gets outside the
screen at the bottom and i can't hit attack button . also make the sword that the pale boss is having more epic, add
some vfx on it based on the domain. in this case hex and bone. it should have a purple flame or something . also he
needs to use bone and hex spells". Background: `r29_owner_review.md` notes 5 and 6 ("extremly confusing everything").
Standing rules as in `r27_round3.md`. Builds on round 29 (now in `Build/`).

## 1. Banner-bearers: option 1, fight them at once (Core A, UI)
Replaces the timed wards of `r27_round3_spec.md` section 3. Everything else of the fight stays (the court waves and
their XP budget to level 13, the 30 s duels capped at 20%, the final fight, the texts that still fit).
- **No hidden clocks and no standing still.** The bearers are not in the yard at the start.
- **One bearer at a time.** Bearer 1 enters at **0:30** from a stair, walks to the hero and fights (Bone Captain body
  ×1.2, banner on his back, 1.5× a Bone Captain's health, his 4 armoured guards with him). He is never warded.
- **When he dies**, his banner falls: "THE REGENT COMES DOWN", the duel as today; when the Regent returns to the
  dais, the **next bearer enters 10 s later**. After the third bearer: "THE PALE REGENT STANDS ALONE", the final fight.
- Tune the timing so the battle still lasts about 5:30 to 6:30 at a normal pace and level 13 comes around the end of
  the third duel; report the times.
- **The Regent on the dais** stays warded (a hit says "Warded") but now **casts at the hero from the dais** (section
  3), so the waiting part is never empty.
- **UI, what the player reads:**
  - Objective: **"KILL THE BANNER-BEARER"**, with the counter **"Banners: 1 of 3"** (or "0 of 3" at the start).
  - Before a bearer enters: **"Banner-bearer coming: 0:08"** under the objective.
  - The bearer gets the boss-style name bar **"Banner-bearer"** and an off-screen arrow/marker in grave green while he
    is alive.
  - The opening line: "The Pale Regent holds the Keep. Kill his three banner-bearers, then kill him."
  - Province card text for the Pale Keep: "Boss: The Pale Regent. Kill his three banner-bearers, then kill him."
  - Remove "BREAK THE THREE BANNERS" and "BREAK THE NEXT BANNER"; the next-bearer timer replaces them.

## 2. The Regent's sword (Core A picks and fits; VFX makes the flame)
- **A real greatsword in his hands**, from the owned Synty packs (the 142 weapon models), the most ornate two-handed
  sword there is, scaled to his 1.6 body so it reads as a boss weapon; gripped correctly for every Kevin Iglesias 2H
  attack, the idle and the walk. Proof: third-person close shots in idle, mid-sweep and mid-lunge.
- **VFX, a Hex and Bone sword:** a **violet flame** running along the blade (Hex purple, the Hex Domain's own colour;
  must read as clearly different from the magenta enrage/ward colour (1.0, 0.15, 0.62), keep it blue-violet), with
  **ivory bone shards/dust** drifting off the edge (Bone). A trail on his swings in the same violet. Owned packs
  only (All In 1 VFX Toolkit, Synty Particle FX, Hovl Sword Slashes). Brighter during his duels and final fight;
  dimmer while he sits warded.

## 3. Bone and Hex spells (Core A rules, VFX looks)
Reuse the hero's Bone and Hex skill effects where possible (Grave Spikes, Marrow Shards, Witchmark, Grave Circle),
recoloured where needed. Every spell has a readable tell on the ground. Tells in violet (Hex) or ivory/bone (Bone),
never red, never magenta. Starting values to tune:
| Spell | When | What it does |
|---|---|---|
| **Bone: Grave Spikes line** | from the dais, every 9 s while warded; in duels and the final fight too | a line of bone spikes erupts from him toward the hero, 1.0 s tell along the line, then spikes; dodge sideways |
| **Bone: Marrow volley** | duels and final fight, every 7 s | a fan of 7 bone shards at the hero, 0.6 s wind-up with his casting hand |
| **Hex: Witchmark** | from the dais, every 12 s; final fight every 10 s | a slow violet bolt that homes weakly; if it hits, the hero is **Hexed** for 5 s (takes 20% more damage; a violet mark over the hero and the status icon) |
| **Hex: Grave Circle** | duels and final fight, every 12 s | a 5 m violet circle under the hero, 1.2 s tell, then 4 s of damage inside |
| (keep) the 6 m rune ring round himself | as today | recolour it violet to match |
Damage values: set so a level-13 hero who dodges nothing loses about a third of his health per minute to the spells
alone in the final fight; report the numbers. Plain text: the Hexed status reads "Hexed: you take 20% more damage."

## 4. The province card goes off screen (UI)
The right-hand "OPEN TO ATTACK" card on the conquest map runs off the bottom of the screen and the **Attack button
can't be clicked**. Fix so the whole card, Attack button included, always fits:
- Test at 1920×1080, 2560×1440, 1920×1200, 1280×720 and 3840×2160 (with whatever UI scaling the game uses).
- The **Attack button is pinned** to the card's bottom and always on screen; if the content is taller than the
  space, the middle part (reward, loot, starting skills, Domains row) scrolls or tightens, never the button.
- Check every province type (March, Hold, Arena, Lord, Treasure, the Pale Keep) because their cards differ in height.
- Proof: shots of the tallest card at each resolution from the player build, bottom edge and button visible.

## Proof and order
- Player builds per lane (`Builds/Player_r30_<lane>`), shots you check yourself, write-ups in
  `docs/<lane>_state_r30.md`.
- The lead checks: the fight at 0:20 (no bearer, timer showing), bearer 1 with marker and name bar, a duel, the
  final fight with spells and the flaming sword, the Hexed mark, the sword close-ups, the card at every resolution.
- Core A builds `Build/` only after the lead says go (mirror first).
