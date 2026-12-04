# Step 8A review: proposals to pick from (Fable, 2026-11-29)

_Design only. Nothing is built or changed. Sources: `step8a_owner_review.md` (your ten notes) and the three
research files in `docs/research/` (`step8a_purge_openings.md`, `step8a_pause_tabs.md`, `step8a_skill_vfx.md`).
Every number is a start value to tune. **Suggestion** marks a number of mine with no source._

**What I checked in the repo (branch round37), and what I did not:**
- Checked: all 28 effect prefabs the research names exist. Every clip key in the move table exists in
  `GMCoreBuild.cs`. The sound cues exist. The Quake ring scale, the Shatterblow height offset and Flurry's
  fixed slash angles are in `Techniques.cs` as the research says. Battle 1's numbers (144 bodies, 14 calls
  of 14) are in `BattlePlan.cs`.
- Not checked: I did not run the game or watch any clip. The move picks come from clip names and the notes
  in `Weapons.cs`. Each one needs a side-by-side shot before it ships. The web sources were not re-opened.

---

## 1. Purge and the first battles (note 6)

### What is wrong today (research section 1 and 3, confirmed in code)
- **343 kills** to win battle 1: 144 on the field, then the captain's 14 calls of 14. Over half the battle is
  his summons. Your build brief asked for 123.
- **Your new skill often cannot fire.** Rime Sweep needs 3 foes close, Grave Quake 4, Headsman's Leap 5.
  Battle 1 is 12 singles, 42 pairs, 12 trios and 3 fours. You pick a skill, then see plain swings.
- **Walking has no goal.** The shrine is placed far from the start. New packs appear quietly behind you.
- **Killing the captain is not the win.** Every call he still owed is summoned anyway, then you hunt stragglers.
- The lesson from Valve's postmortem (research, top): clearing bodies to earn more clearing is boring.
  Clearing must feed something you are heading toward.

All three options keep your rules: pull one or two at a time, the captain comes at 75% dead, no timer, won when
the captain is dead and the field is empty. Where an option bends a rule, it says so. No option needs new art,
and none uses a sign or plank: places read by their props and light (the shrine's glow, the gate, a brazier).

### Option A: Hunt the captain (recommended)

**The idea:** a short road of fights from the start, past the shrine, to the gate. Fewer bodies, each fight a
little different. 56 on the field, 3 calls, about 83 kills (**Suggestion**; today 343).

| Time | What happens | What you decide |
|---|---|---|
| 0:00–0:30 | One soldier walks across the middle of your view. A second stands 10 m on. Each takes two light cuts or one heavy thrust (the code's numbers today: 40 life, 20 a cut). The shrine glows ahead, in view. | Which one first. Light cuts or the heavy. |
| 0:30–1:00 | **First skill card** after the second kill. This hand only offers skills that fire on one foe: Bonebreaker, Marking Thrust, Shatterblow, Rending Flurry. One more lone soldier stands 8 m ahead. The skill fires on him inside 15 seconds. | Which skill. |
| 1:00–2:00 | Pairs on the road to the shrine, standing side by side or one behind the other. Second card. | Pull one or both. Line them up for the Thrust, or kick one away. |
| 2:00–3:00 | The shrine: 8 guards in two squads of 4. From here the hand also offers the crowd skills (Rime Sweep, Grave Quake, Headsman's Leap), and the squads are big enough to fire them. The shrine gives its gift. | Take the shrine now for the gift, or cut straight to the gate and come back. |
| 3:00–4:00 | Trios and two fours between the shrine and the gate. One patrol crosses your path. At 42 dead the horn sounds. | Hit the patrol's side or let it pass. |
| 4:00–5:00 | The Bone Captain walks in with 2 guards. First call: 6. Everything left on the field walks toward the gate in groups you can see. | Go through the guards or roll round to his flank. |
| 5:00–6:30 | Two more calls, 8 and 10, as his health drops. When he dies, calls he has not made are never made. The few left walk to you. The vault opens. | Burn the captain down fast (fewer summons) or clear the summons first (safer). |

- **First power spike:** about 0:40. Your first skill fires on a soldier you already know. He took two cuts
  before. Now he dies to one skill.
- **Second spike:** the shrine gift at about 2:30. **Third:** your first crowd skill on a squad of four.
- **How it ends:** captain dead, at most 15 seconds of mopping up, vault.
- **Why it fixes "boring":** the skill you pick always has a target (research section 3, row 2). The shrine
  gives walking a goal you can see (row 3). Killing the captain ends the battle (rows 4 and 5). Each minute
  has a different fight: one, two, a squad, a patrol, the captain.
- **Reuses:** the field, soldiers, pull rules, shrine and gift, gate, horn, captain, guards, calls, vault,
  level-up cards. All existing art.
- **New work, M in total:**
  - an authored placement for battle 1: start, shrine in view, gate, packs growing along the road (M);
  - the first two hands of battle 1 offer single-foe skills only (S);
  - new numbers: 56 on the field, calls of 6, 8, 10 (S);
  - the captain's death cancels calls he still owes, and all survivors walk in, not only the last eight (S);
  - the top band names the goal in plain words: "Draw out the Bone Captain: 42 to go", then "Kill the Bone
    Captain", then "Finish the field: 6 left" (S).
- **Risk:** 83 kills may run short of 6 minutes. Near-miss is fine. If it lands under 5:30, add pairs on the
  road. Do not add calls.
- **Battle 2:** the same shape with more in it. Runners that overtake the soldiers, and the Warden as a side
  fight for a chest and a flask refill. Both are in the plan already.

### Option B: Two positions, either order

**The idea:** two defended places are in view from the start. The shrine gives a gift now. The captain's post
holds his escort: clear it and he later arrives with no guards.

| Time | What happens | What you decide |
|---|---|---|
| 0:00–0:40 | One soldier, then a second. First skill card (single-foe skills, as in A). The shrine glows on the left, the post's brazier burns on the right. | Which skill. |
| 0:40–1:30 | Pairs on both approaches. | **Shrine or post first.** |
| 1:30–3:00 | The first position: two squads of 4. Shrine: the gift. Post: his escort dies here, and the banner falls. | Pull squads apart or take them together with a crowd skill. |
| 3:00–4:00 | Cross to the other position. The short way goes through a pack of four. The long way is clear. | Short and dangerous, or long and safe. |
| 4:00–4:45 | The second position falls. That is about 75% dead. The horn sounds. | |
| 4:45–6:30 | The captain comes, alone if you took the post. Three calls. Ends as in A. | Flank or front, captain or summons first. |

- **First power spike:** about 0:40, as in A. The bigger one is the position you chose: a gift, or a weaker captain.
- **How it ends:** as in A.
- **Why it fixes "boring":** the same reasons as A, plus a real route choice each run (research section 4,
  option B; the Hades reward doors).
- **Reuses:** all of A, plus a brazier, banner and barricade from PolygonDarkFantasy / DarkFortress for the post.
- **New work, M to L:** all of A's work, plus tracking guards per position, the post's effect on the captain's
  arrival, and making both rewards readable from a distance without signs. That last one is the hard part.
- **Risk:** a fast player could clear both positions before 75%. Then the captain's arrival must wait for the
  count, or the rule bends.

### Option C: A short first battle, then the full field

**The idea:** battle 1 is a 4-minute lesson that ends in a win. Battle 2 is the first full Purge (option A's
shape with runners and the Warden).

| Time | Battle 1, about 4 minutes | What you decide |
|---|---|---|
| 0:00–0:40 | One soldier, then another. First skill card. | Which skill. |
| 0:40–1:40 | Pairs, then one squad of four at a guarded post. Second card. | Pull apart or together. |
| 1:40–2:30 | 75% of 30 dead. The captain comes with 2 guards. | Front or flank. |
| 2:30–4:00 | One call of 8. Kill him, finish the field, vault. | Captain or summons first. |

- **First power spike:** 0:40. **How it ends:** captain dead, field empty, vault, at about 4:00.
- **Why it fixes "boring":** the first battle has no slow middle at all. This matches the 3–4 minute battles
  in `EARLY_ACCESS_PLAN.md` (run structure, step 1).
- **Reuses:** everything in A.
- **New work, S to M:** a smaller authored placement, the first-hand rule, numbers. Battle 2 still needs A's work.
- **It breaks your rule** of 6 to 8 minutes for battle 1 ("I don't want it to end in 2 minutes"). It only moves
  the problem to battle 2.
- The research's version also has you carry a prize back to the gate. I cut that: it plays like a March and
  needs a new ending.

### Recommendation: A

- It keeps every rule you set and fixes all four causes above.
- It is the least new work that does so, and all of it is numbers, placement and two small rules.
- B's best idea (clear the post, the captain comes alone) can be added to A later if A tests well.
- **The test for A** (research, last paragraph of section 4): a fresh player pulls the first soldier on
  purpose; the picked skill fires within 15 seconds and they can say what it did; the vault opens within
  15 seconds of the captain's death.

---

## 2. Skill effects and per-weapon moves (notes 3, 4, 10)

### Why you barely see them (research top section, confirmed in code)
- **Grave Quake:** the bright ring is drawn at less than half size. It is scaled by radius ÷ 3.5, but the ring
  was made for 1.6 m. It also needs 4 foes within 3.5 m, which battle 1 rarely gives. So it fires seldom, and
  small. Both get fixed: the ring here, the packs in section 1.
- **Shatterblow:** the chop is drawn 1 m too high (the effect already lifts itself, then the code lifts it again).
- **Rending Flurry:** the slashes are drawn at three fixed angles, whatever the weapon is doing. On one-handers
  it plays a fencing thrust under a slash effect.
- **Every skill:** one move for sword, axe and mace alike. Only the greatsword has its own.

### The size rule
The Knight stands about 1.8 m. The greatsword is 1.6 m. **Small flash, big ground mark.** The bright flash at
the point of contact stays under 0.6 m and under 80 ms, so it never hides him or a foe. The arc, ring or lane
shows the true reach at full size. The mark on the ground stays longest. That is where "bigger" goes.

### Effect recipe per technique

All prefabs are owned and in `Assets/Gravemarch/FX/Step8` or `FX/Sigil`. Sizes are what you see in the world,
at base reach. "Hold" is hit-stop on the hero and the struck foes only. "Shake" goes through the existing
camera shake, which respects the reduce-motion option.

| Technique | Layers (owned prefabs) | Size against the hero | How long | Hold / shake |
|---|---|---|---|---|
| **Rime Sweep** (Frost) | 1. `FX_Step8_t_rime_arc_primary`, scaled to the real reach (today it never grows). 2. Up to 3 `FX_Sigil_frost_hit`. 3. A frost strip on the ground along the arc (today mastery only: a thin, short one for everyone, the wide hurting one stays mastery). | 200° arc, 3.4 m out: nearly twice his height. Bright edge 20 cm. | Arc 0.3 s. Ground frost 0.8 s. | None. |
| **Shatterblow** (Frost) | 1. `FX_Step8_t_shatter_chop_primary`, seated at the feet. 2. A 0.45 m frost flash on the first foe. 3. Frozen foe only: `FX_Step8_t_shatter_ice_primary` (the ice shards, owned, not used today) plus a frost ring at the real 3 m. | Chop: his height. Shatter ring: 3 m radius. Shards under 0.9 m high. | Chop 0.35 s. Shatter 0.45 s. Ice chips on the ground 0.8 s. | Frozen break: hold 45 ms, light shake. Plain hit: none. |
| **Marking Thrust** (Hex) | 1. `FX_Step8_t_mark_prick_prick2` from the weapon's tip, stretched forward only. 2. `FX_Sigil_curse_hit` on up to 3 foes, the first one larger. 3. A thin scorch line on the ground along the lane (the `FX_Sigil_crack` mark, narrow). | Lane 4.5 m long, 1 m wide. Core 0.25 m. First mark 0.45 m. | Streak 0.2 s. Marks 0.4 s. Ground line 0.6 s. | None. |
| **Headsman's Leap** (Hex) | 1. `FX_Step8_t_leap_dash_primary` streak behind him. 2. Landing: `FX_Sigil_burst_hex` scaled to the real radius (today it stays small). 3. `FX_Sigil_crack` under him, scaled the same. | Streak 0.35 m wide. Landing ring 3.2 m radius. Core flash 0.55 m. | Streak 0.15 s. Ring 0.3 s. Crack 1.0 s. | Hold 40 ms, medium shake on landing. |
| **Rending Flurry** (Blood) | 1. `FX_Step8_k_slash_blood_wine`, one per cut, following the real swing. Mace: `FX_Sigil_mace_blunt` in its place. 2. `FX_Sigil_hit_axe_blood` on struck foes. 3. The last cut is half again as large. | Each cut 2.6 m reach, edge 12 cm. Mace hit 0.35 m. | Each cut 0.1 s, clear before the next. Last cut 0.25 s. | Hold 25 ms on the last cut only. No shake. |
| **Bonebreaker** (Bone) | 1. `FX_Step8_t_bone_kick_primary` at the boot. 2. `FX_Sigil_hit_gs_push` along the throw. 3. Bone chips where the foe was. 4. Mastery: `FX_Sigil_bone_hit` where he lands, at the real 1.5 m. | Shock 0.55 m. Push streak as long as the throw. | Shock 0.1 s. Streak 0.2 s. Chips 0.5 s. | Hold 35 ms. No shake. |
| **Grave Quake** (Bone) | 1. A thin ivory ring at the full radius at once (the truth about the damage). 2. The bright ring of `FX_Step8_t_quake_ring_fallback` running out to it, scaled by radius ÷ 1.6. 3. `FX_Sigil_gs_dust_wave`, kept low. 4. Six `FX_Sigil_bone_burst` on the edge, lower than now. 5. `FX_Sigil_crack` under him. 6. Mastery: `FX_Sigil_mace_shock` at 5.25 m, 0.4 s later. | 3.5 m radius: two greatsword lengths every way. Core flash 0.6 m. Dust below the knee. | Ring 0.2 s out, 0.45 s fade. Crack 1.2 s. | Hold 55 ms, medium shake. The strongest of the set. |
| **Red Harvest** (Blood) | 1. `FX_Sigil_Step8_harvest_wine` (and the `_t2`, `_t3` tiers) on the outer edge, turning with the body. 2. A small glint inward for the heal. | 3.5 m radius, grows with Area like the damage (today it does not). Centre left open. | 0.35 s turn, clear by 0.5 s. | None. It fires often. |
| **Marshal's Cleave** | One enlarged trail on the swing that set it off: `FX_Sigil_swing_sword`, `FX_Sigil_swing_axe`, `FX_Sigil_mace_ring` or `FX_Sigil_swing_greatsword`. Never two trails on one swing. | Sword and axe 3.2 m, mace 3.2 m ring, greatsword 3.8 m ring. | 0.2 to 0.25 s. | The weapon's own. |

**Worth one extra look for Quake:** `FX_Step8_t_quake_ring_primary` (Synty's ground-crack blast) is owned and
sits unused beside the fallback. Show both in the before/after shots and pick by eye.

### The move per weapon (owned clip keys)

Today the code picks between two columns only: one-handed and greatsword. Four columns need a small code change.
**Bold** = a change from today.

| Technique | Sword | Axe | Mace | Greatsword |
|---|---|---|---|---|
| Rime Sweep | `w_gs_turn` (a Synty sword flourish, full turn) | **`k_atk4`** (the axe's own wide cut) | **`k_atk3`** (the mace's own cross blow) | `w_gs_turn` |
| Shatterblow | `t_shatter` | **`k_atk5`** (the axe's overhead chop) | **`k_atk5`** (the mace's overhead smash) | `k_atk2h` |
| Marking Thrust | `k_atk1` (the sword's stab) | `k_atk1` **stand-in** | **`t_pommel`** (a haft jab) **stand-in** | `w_sword_thrust` |
| Headsman's Leap | `t_leap` | `t_leap` | **`w_mace_slam`** (the mace's own leap slam) | `w_mace_slam` |
| Rending Flurry | **`k_atk4`** | **`k_atk2`** | **`k_atk3`** | `t_flurry_gs` |
| Bonebreaker | `t_kick` | `t_kick` | `t_kick` | `t_kick` |
| Grave Quake | `k_atk5` | **`w_axe_hew`** (the axe's own heavy) | `k_atk5` | `w_axe_hew` |
| Red Harvest | body spin | body spin | body spin | body spin |
| Marshal's Cleave | the swing that set it off | same | same | same |

- **Two stand-ins need your OK (note 10):** nothing owned is a true axe thrust or mace thrust. The axe borrows
  the sword stab. The mace jabs with the haft. See question 4.
- I kept the sword on `w_gs_turn` and `t_shatter` where the research swapped them for plain combo cuts. They
  are sword clips, and a technique should not look like an ordinary swing.
- I kept the greatsword's Shatterblow on `k_atk2h`. The research's `w_axe_hew` is already its Grave Quake.
- A borrowed combo clip (Flurry, the axe and mace rows) must not read as a normal attack. The effect and the
  hold carry the difference. Check this in the shots.

### Readability rules for the coder
1. Every effect is scaled to the real reach or radius, including upgrades and Area. No fixed ×1.
2. Arcs and trails follow the weapon in hand: its real swing direction and its tip or head. No fixed angles.
3. The contact flash is at most 0.6 m and 80 ms. The centre of every ring stays open. The Knight is never covered.
4. Ground marks sit under the feet and last 0.6 to 1.2 s. Dust stays below the knee.
5. Colours: Frost glacier blue, Hex violet (never pink), Bone ivory, Blood as question 2 decides. **No red. No
   magenta.** A captain's wind-up and an arrow in flight must stay visible on the brightest frame of any skill.
6. One hold per contact, hero and struck foes only, never the whole game. Shake only on Quake, the Leap landing
   and a frozen Shatter (question 3). All shake goes through the reduce-motion option.
7. Effects that fire often (Flurry, Harvest, Cleave) are short. Effects that fire rarely (Quake, Leap) are long.
8. No effect, no cast: if a technique's cooldown ends without a legal target, the belt icon shows "ready", not
   a silent miss.
9. Proof per technique: before and after shots at the default camera, in a crowd of 12, with a captain
   winding up behind. Each weapon once. Shots are deleted after you have seen them.

### What the research proposed that we do not have
- **No unowned effect or clip.** Every prefab, clip and sound cue it names is in the repo.
- **New code, not new art:** following the weapon's tip on one-handers (today only the greatsword's trail does
  this), and the four-column move table.
- **A colour change, not owned as such:** it recolours the Blood effects from wine to blackened bronze with an
  amber edge. That is a material change on owned effects, but it overturns an earlier pick. Question 2.
- **Unused but owned:** the ice-shard burst and the ground-crack blast were both passed over earlier for their
  fallbacks. I bring them back for audition only.
- **Unverified:** all timings and sizes are targets. Nobody has seen them in the game.

---

## 3. The pause screen with tabs (notes 1, 5, 7)

Reference: Halls of Torment for the layout, V Rising for four named tabs in a dark frame
(`step8a_pause_tabs.md` section 2). Sizes come from its "Fit and frame" table.

### What stays on every tab
- **One frame:** the oak panel with the bronze frame and crest rail (the old Inventory backing). 1800×984 at 1080p.
- **Header:** "Paused", the hero's name, the province, battle time, level.
- **Tab row:** SKILLS / STATS / DOMAINS / INVENTORY. The chosen tab is raised with a bronze edge and
  underline, so it reads without colour.
- **Footer:** Resume, Options, Quit to Title, always in the same place.
- **Behind the frame:** the dimmed battle. The skill belt stays visible but does nothing while paused.

**Tab art:** the owned Synty INTERFACE packs have no sprite made as a tab. The tabs are the owned textured menu
button plate with its "selected" state. No flat fills.

### Keys
- **Esc** pauses and opens **SKILLS**. **Esc** again resumes, from any tab.
- **Q / E**: previous / next tab. **1 2 3 4**: straight to a tab. Click works. The key hints are printed at the
  ends of the tab row.
- **Controller:** LB / RB change tab, A chooses, B resumes, Start resumes.
- These keys are skill keys in battle. While paused they belong to the menu only, and the press that closes
  the menu never reaches the battle.
- **G** on the campaign map still opens Inventory: the same page in the same frame, with Back in place of Resume.

### What each tab shows

| Tab | At a glance | On hover |
|---|---|---|
| **SKILLS** | Weapon Attack in a wide row. The six belt skills in two columns: icon, name, level pips, one plain line (how often it fires, or "Fires after 12 kills"), "Mastered" when earned. Empty slots say "Empty". | The panel on the right: what it does, when it fires (including "needs 4 foes close"), damage, reach, runes, mastery. |
| **STATS** | Two groups. **Attack:** Damage, Attack speed, Critical hit chance, Area, Foes per swing, Reach. **Survival:** Life, Flasks, Damage taken, Life steal. Then **Bonuses:** passives, the keystone, shrine gifts (marked "Until the battle ends"). Changed numbers are coloured. The list scrolls. | Where the number comes from: level, gear piece, passive, Domain. |
| **DOMAINS** | Four rows: Frost, Hex, Blood, Bone. Each: icon, points, a bar with three marks, the bonuses earned by name, and the next one in plain words ("Next: Shatter, 1 more point"). | All three bonuses of that Domain with their full effect, and where the points come from. Looking never awards anything. |
| **INVENTORY** | As now, on the restored backing: the hero, six worn slots, Stash 7/12, sorted by rarity with rarity rims, Grave-iron, and Equip / Take off / Temper / Salvage (hold). | The item card. For a stash item: "Selected" beside "Worn now", with the changed stats. |

The projectile rows on STATS are hidden for the Knight (he has no projectiles). The old "Domain bonuses" pop-up
goes away: DOMAINS is that sheet now.

### How the Inventory background returns (note 1)
Step 8 removed the `Panel_Armoury` cloth, frame and crest rail and left the item plates floating. That same
oak-and-bronze stack is now the shared frame of all four tabs, so Inventory sits on it again. Step 8's sorting,
rarity colours and hover stats stay. The old portrait arch does not come back. The hero keeps his soft floor glow.

### The highlight rule (note 5)
**Looking is not choosing, and nothing looked at survives the menu.** On every way out of a tab (Esc, Resume,
B, a tab change, opening Options) the game clears the inspected tile, clears the highlight on all six belt
sockets, hides the tooltip and drops menu focus. Test: pause, hover a skill, leave the mouse still, press Esc.
On the first frame of battle the belt socket is normal size with no glow. Repeat with a controller, with the
Resume button, and after a tab change.

### Wireframes at 1920×1080

Frame 1800×984. Left column 1050 wide, gap 30, right column 660. Body text 27 px.
**Item names, bonus names and all numbers inside the wireframes are placeholders** to show the layout. The game
fills in its real ones.

**SKILLS**
```
+--------------------------------------------------------------------------------------------+
| PAUSED            Knight · Cold Harrow · 3:42 · Level 6                                    |
| [Q]  | SKILLS |   STATS    DOMAINS    INVENTORY                                       [E]  |
|====================================================================================== ====|
| +---------------------------------------------------+  +--------------------------------+  |
| | WEAPON ATTACK   Mace · Strikes 2 foes             |  | GRAVE QUAKE            Bone    |  |
| +---------------------------------------------------+  | (icon)                         |  |
| +------------------------+ +------------------------+  | Slams the ground. Hurts and    |  |
| | (i) Rime Sweep   ●●○   | | (i) Grave Quake  ●○○   |  | staggers every foe around you. |  |
| | Swings every 3.5 s     | | Slams every 3.5 s      |  |                                |  |
| +------------------------+ +------------------------+  | Fires when 4 foes are close    |  |
| +------------------------+ +------------------------+  | Damage      48                 |  |
| | (i) Bonebreaker  ●○○   | | (i) Red Harvest  ●●○   |  | Reach       3.5 m              |  |
| | Kicks every 2.2 s      | | Fires after 12 kills   |  | Runes       none               |  |
| +------------------------+ +------------------------+  | Mastery     Aftershock: a      |  |
| +------------------------+ +------------------------+  |             second, wider quake|  |
| | Empty                  | | Empty                  |  |                                |  |
| +------------------------+ +------------------------+  +--------------------------------+  |
|============================================================================================|
|  [ RESUME ]            [ OPTIONS ]                                   [ QUIT TO TITLE ]     |
+--------------------------------------------------------------------------------------------+
```

**STATS**
```
+--------------------------------------------------------------------------------------------+
| PAUSED            Knight · Cold Harrow · 3:42 · Level 6                                    |
| [Q]    SKILLS   | STATS |   DOMAINS    INVENTORY                                      [E]  |
|============================================================================================|
| +------------------------+ +------------------------+  +--------------------------------+  |
| | ATTACK                 | | SURVIVAL               |  | DAMAGE                 +35%    |  |
| | Damage            +35% | | Life               140 |  |                                |  |
| | Attack speed      +10% | | Flasks               2 |  | Where it comes from:           |  |
| | Critical hit chance 10%| | Damage taken       -8% |  |   Level 6             +10%     |  |
| | Area              +15% | | Life steal          2% |  |   Warden's Mace       +15%     |  |
| | Foes per swing       2 | |                        |  |   Heavy Hand          +10%     |  |
| | Reach            2.2 m | |                        |  |                                |  |
| +------------------------+ +------------------------+  |                                |  |
| +---------------------------------------------------+  |                                |  |
| | BONUSES                                         ^ |  |                                |  |
| | (i) Heavy Hand   (i) Thick Hide   (i) Keystone    |  |                                |  |
| | (i) Shrine gift: Fury  · Until the battle ends  v |  |                                |  |
| +---------------------------------------------------+  +--------------------------------+  |
|============================================================================================|
|  [ RESUME ]            [ OPTIONS ]                                   [ QUIT TO TITLE ]     |
+--------------------------------------------------------------------------------------------+
```

**DOMAINS**
```
+--------------------------------------------------------------------------------------------+
| PAUSED            Knight · Cold Harrow · 3:42 · Level 6                                    |
| [Q]    SKILLS     STATS   | DOMAINS |   INVENTORY                                     [E]  |
|============================================================================================|
| +---------------------------------------------------+  +--------------------------------+  |
| | (i) FROST   5 points   [#####|-----|-----]        |  | FROST               5 points   |  |
| |     Earned: Deep Chill    Next: Shatter, 1 more   |  | Each point: Chill lasts longer |  |
| +---------------------------------------------------+  |                                |  |
| | (i) HEX     2 points   [##---|-----|-----]        |  | Deep Chill           Earned    |  |
| |     Next: (name), 1 more point                    |  |   (its full effect)            |  |
| +---------------------------------------------------+  | Shatter         1 more point   |  |
| | (i) BLOOD   0 points   [-----|-----|-----]        |  |   (its full effect)            |  |
| |     Next: (name), 3 more points                   |  | Long Winter    4 more points   |  |
| +---------------------------------------------------+  |   (its full effect)            |  |
| | (i) BONE    3 points   [###--|-----|-----]        |  |                                |  |
| |     Earned: (name)        Next: (name), 3 more    |  | Points from: 2 provinces,      |  |
| +---------------------------------------------------+  | 3 worn items                   |  |
|                                                        +--------------------------------+  |
|============================================================================================|
|  [ RESUME ]            [ OPTIONS ]                                   [ QUIT TO TITLE ]     |
+--------------------------------------------------------------------------------------------+
```

**INVENTORY**
```
+--------------------------------------------------------------------------------------------+
| PAUSED            Knight · Cold Harrow · 3:42 · Level 6                Grave-iron  34      |
| [Q]    SKILLS     STATS     DOMAINS   | INVENTORY |                                   [E]  |
|============================================================================================|
| +-------------------+ +-------------------------------+  +------------------------------+  |
| | [Weapon]   [Helm] | | STASH 7/12        Show: All v |  | SELECTED       | WORN NOW    |  |
| |                   | | [##][##][##][##][##][##]      |  | Grave Maul     | Iron Mace   |  |
| | [Armour]  HERO    | | [##][  ][  ][  ][  ][  ]      |  | Rare mace      | Common mace |  |
| |          [Trinket]| |                               |  | Damage    +22  | +14         |  |
| |                   | | [ EQUIP ]      [ TAKE OFF ]   |  | Area      +10% | --          |  |
| | [Gloves]  [Boots] | | [ TEMPER 12 ]  [ SALVAGE +4 ] |  | Bone      +1   | --          |  |
| |   (floor glow)    | |                 (hold)        |  |                              |  |
| +-------------------+ | Pick an item to equip it.     |  | Your Damage  +35% -> +43%    |  |
|                       +-------------------------------+  +------------------------------+  |
|============================================================================================|
|  [ RESUME ]            [ OPTIONS ]                                   [ QUIT TO TITLE ]     |
+--------------------------------------------------------------------------------------------+
```

### At 1280×720
- Frame 1200×656. Columns 700 / 20 / 440. Body text 18 px, never smaller.
- SKILLS: the wide row and three rows of tiles need 392 px of the 448 available. It fits with no scrolling.
- STATS: the two groups fit. Bonuses scrolls inside its own box.
- DOMAINS: four rows fit. Long bonus text on the right scrolls inside the panel.
- INVENTORY: hero 250 px, stash 434 px, six 56 px cells across. The seven filters are already one "Show: All"
  selector. Long relic text wraps under the comparison.
- Nothing may push the footer off the screen. Long text scrolls inside the right panel only.
- **Before any build:** a side-by-side render of all four tabs at both sizes, on the real sprites, for you to OK
  (note 7).

---

## 4. Questions for you

1. **Purge: which shape?**
   - A. Hunt the captain: one road, shrine on the way, about 6:30. (my pick)
   - B. Two positions in either order: more choice, more work.
   - C. A 4-minute first battle, then the full field in battle 2. Breaks your 6-to-8-minute rule for battle 1.

2. **The colour of the Knight's Blood skills (Rending Flurry, Red Harvest).** Red is kept for elites, captains
   and Lords. Today these are dark wine, which is a red.
   - A. Blackened bronze with an amber edge. No red on the hero at all. (my pick)
   - B. Keep the dark wine as it is.
   - C. Show both in the before/after shots and choose then.

3. **Shake and hit-stop.**
   - A. Only on the three heavy moments: Grave Quake, the Leap landing, a frozen Shatterblow. (my pick)
   - B. A small one on every technique.
   - C. None. Effects only.

4. **Marking Thrust with an axe or a mace.** We own no true thrust for either.
   - A. Use the stand-ins (the axe borrows the sword stab, the mace jabs with the haft), judged in shots. (my pick)
   - B. Do not offer Marking Thrust while an axe or mace is in hand.
   - C. Leave it as today until you buy an animation set that has them.

5. **Battle 1's first skill.**
   - A. The first two hands only offer skills that work on a single foe, so the pick always fires. (my pick)
   - B. Any skill can come first, and bigger packs stand near the start so the crowd skills fire too.
