# Huntress: paper design of hero 3 (Fable, 2026-12-29, fix round 1)

_Docs only. Look B is approved; the rest is a proposal. **[code]** = read today, not run. **[measured]** = today's
test. Every number is a start value **to tune**. Effects are **candidates I have not viewed**._

## 1. Pitch

The Knight cuts all round him. The Sorcerer stays outside the ring. The Huntress **herds**: her spear kills in long,
narrow rows, so a ring is her worst shape and a row her best. Her sweep hooks foes round to her front; a bait
stake, a harpoon and a wheel of the spear do the rest.

**Name on screen:** **Huntress**. Alternates: Spear-Maiden, Pike-Warden.
**In one sentence:** hook the crowd into a row, then run it through.
Life 280 (Knight 320, Sorcerer 240 [code]). Melee. The three shared skills are dealt to her unchanged.

### The core fantasy, tested against the code

"Run, the horde strings out, turn and skewer the column" **does not happen by itself.**

Foes rise at a random angle all round the hero, 14 m or more out (`Battle.OffScreenPoint`); inside 7 m each walks to
its own slot round the hero (`Horde.cs`); common foes walk 2.4 to 2.6 m/s, one kind 3.9, the hero 4.8 [code].

> Inference: running gives a clump behind you for a few seconds, never a column, and new foes rise ahead.

**So she builds the row, from the first minute:** the hook is in her base attack. The kit uses only **two crowd
behaviours**: **drag** (hook, Black Wheel, Harpoon) and **lure** (Carrion Stake). The original kite survives as a
choice: Carrion Stake's Path **Dragged Bait**.

## 2. Main attack: Spear

Three beats, aimed at the thickest direction (`DensestDirection` exists [code]). Cycle about 1.9 s.

| Beat | Clip and timing [measured] | Hit | Effect candidate |
|---|---|---|---|
| 1 **Long thrust** | `AttackPolearm01` whole; hits 0.35 s in | 4.5 m × 1.0 m, through every foe, 100% | Hovl `Sword Slash 17` streak, steel white, 4.5 m |
| 2 **Jab** | The same clip entered 0.12 s in, 1.3× speed | 3.0 m × 1.2 m, 70% | Hovl `Prick 4` star at the tip |
| 3 **Hook** | `AttackPolearm02` (sweep); hits 0.5 s in | 160° in front, 3.0 m, 60%; **foes hit are dragged in front of her** | Hovl `Sword Slash mirror`, flat, knee high |

**How the jab differs with no new clip:** she turns to the next-thickest direction (at least 30° off), steps in
0.4 m, skips the wind-up, hits shorter and wider, and shows a star, not a streak. The Knight's sword aims within
3.3 m and his arc is 360° [code]; hers is 4.5 m long and 1 m wide.

| Path side | Card | In play | On screen | Last card |
|---|---|---|---|---|
| **A · Three Points** | "The jab strikes to the left and right of your long thrust at once." | You face one way and own a wide front. | Three streaks fan forward. | **Full Fan**: "The long thrust also strikes in three." |
| **B · Two Ends** | "Every thrust also strikes behind you." | You stand in the middle and kill across the ring. | A second streak straight back. | **Both Hooks**: "The sweep also hooks the foes at your back into a row behind you." |

Neither side adds more hook.

## 3. Eight skills

Power = multiple of her base hit [code]. Eight different motions.

| Domain | Skill and card text | Clip | Start numbers | Effect candidates (owned) |
|---|---|---|---|---|
| Frost | **Icebreaker**: "You charge 7 m the way you are moving. Foes in your way are Chilled and thrown aside." | Thrust pose of `AttackPolearm01`, held while she slides | cd 8 s, power 1.2, 1.6 m wide, 2 Chill | Path streak Hovl `Sword Slash 16`; side spray Hovl `Sword Slash Combo 7` |
| Frost | **Rimed Spear**: "Frost runs up your spear. Your next three long thrusts freeze the foes they pierce for 2 s." | `ParryPolearm01 - Loop`, 0.4 s | cd 12 s | Spear tinted white; streak Hovl `Sword Slash Combo 9`. Weapon frost: no source found |
| Hex | **Black Flight**: "A black flight tears out ahead of you through the crowd. Every foe it passes is Cursed." | Kevin one-hand cast | cd 6 s, power 0.8, 60°, 10 m, Curse 6 s | Dark Fortress `FX_Spirit_Lines_01`, soot black |
| Hex | **Black Wheel**: "You whirl the spear. Every foe around you is Cursed and dragged round in front of you." | `AttackPolearm04` (full spin) | cd 10 s, power 1.0, 4 m, Curse 6 s; captains and Lords are not dragged | Hovl `Sword Slash Combo 5`, soot with a brass edge, an open spiral |
| Blood | **Harpoon**: "You throw a barbed spear 12 m through the crowd and haul it back. Foes it pierced Bleed and are dragged toward you." | `ThrowSpear01_R`, started 0.34 s in | cd 7 s, power 1.4, drag 4 m, Bleed 4 s | Mesh `SM_Wep_Spear_02` (her own spear stays in hand); wake Toolkit `Fire Trail`, wine. Rope: no source found |
| Blood | **Bloodfall**: "You bring the spear down on the row in front of you. Foes hit Bleed, and each one heals you." | `AttackPolearm03` (slam), hits 0.55 s in | cd 6 s, power 2.0, 4.5 m × 1.4 m, Bleed 4 s, heal 1.5% per foe | Stroke Hovl `Sword Slash Combo 1`, wine; drops Dark Fortress `FX_Blood_Drip_01` |
| Bone | **Spear Rain**: "You throw a spear high. Six bone spears fall on the thickest crowd. Foes hit turn Brittle." | `ThrowSpear02_R` | cd 8 s, 4 m patch within 12 m, power 0.7 each | Meshes `SM_Wep_Spear_02`, ivory. Landing chips: no source found |
| Bone | **Carrion Stake**: "You plant a bait stake. Foes near it gather round it for 4 s and turn Brittle. Captains and Lords ignore it." | `SetTrap02` | cd 14 s, gathers within 7 m | Mesh `SM_Prop_Corpse_Spike_01` or `SM_Prop_Pyre_Stake_01`; Dark Fantasy `FX_Flies_01` |

**Movement that casts by itself.** Headsman's Leap [code `HeroTechniques`] casts only when a crowd stands 3.5 m or
more away, within 60° of his aim, with a legal landing on the walk grid. **Icebreaker is stricter:** it casts only
while the player holds a move direction, goes that way, and only with three or more foes in the 7 m ahead and an end
point that passes the Leap's landing check. Standing still, it never fires. Nothing else moves her.

**Against the nearest skill:** Icebreaker goes **through** on the ground; Headsman's Leap lands **on** a group.
Rimed Spear changes her thrust, not her speed (War Cry). Black Flight is a wide fan, not one bolt (Witchmark).
Black Wheel moves the ring to one side; Red Harvest hurts and heals. Harpoon is a pull at range. Bloodfall is a
row, not one spot (Shatterblow). Spear Rain is six visible spears on an area, not one bolt (Witchfall) or a row from the ground (Grave
Spikes): **it replaces Ossuary Row.** Carrion Stake is a lure for the whole crowd: **it replaces Hexpin.**

## 4. Paths for the eight

| Skill | Side A | Side B | Play and screen |
|---|---|---|---|
| Icebreaker | **Frozen Wake**: "Foes thrown aside freeze for 2 s." | **Ram**: "Foes in your way are carried with you and dropped in a heap at the end." | A: two frozen rows beside her track. B: one heap where she stops. |
| Rimed Spear | **Splinters**: "A frozen foe hit by your jab shatters and Chills the foes beside it." | **Hoar Hook**: "The frost is on your sweep instead: it freezes every foe it drags." | A: ice bursts down a frozen row. B: a white arc and a frozen crowd in front. |
| Black Flight | **Driven Flock**: "The flight pushes foes 3 m along its way." | **Feeding Flock**: "The flight stops on the thickest crowd for 3 s. Foes in it are Cursed and slowed." | A: a far heap. B: a dark cloud on one spot. |
| Black Wheel | **Two Herds**: "Foes are dragged into two bunches, one before you and one behind." | **Knot**: "Foes are dragged into one tight knot at the end of your reach." | A: the ring splits to her two ends. B: one heap ahead. |
| Harpoon | **Wide Return**: "The spear swings back to your hand in a wide arc and cuts every foe in the arc. Nothing is dragged." | **Reel In**: "Pierced foes are dragged all the way to your feet." | A: back in a curve through a second crowd. B: the row slides to her. |
| Bloodfall | **Hammer Fall**: "The blow bursts where the tip lands. Foes within 3 m of it Bleed and are thrown outward." | **Red Spray**: "Blood sprays from each foe hit. Foes to both sides Bleed." | A: a burst at the far end of the row. B: sprays left and right along it. |
| Spear Rain | **Thicket**: "The spears stay standing for 4 s. Foes among them are slowed." | **Close Rain**: "The spears fall round you and follow you for 3 s." | A: a wood of spears far off, her only standing spears. B: spears fall about her as she moves. |
| Carrion Stake | **Rotten Bait**: "When the bait ends it bursts and throws foes outward." | **Dragged Bait**: "The bait drags 3 m behind you. Foes chase it, not you." | A: a planted bomb. B: the kite; foes trail the carcass, she turns and thrusts. |

## 5. Runes and Lord Sigils

All eight runes work [BUILD_DESIGN 4.3]. Still Winter suits Two Ends. Breaking Ice's roll shatters foes frozen by
Rimed Spear. First Blow: every thrust pierces, so she spreads Curse fastest of the three; watch it in the bot.

Special cases, all small: the rune glow needs two points on the spear; the 3-point Domain bonus text needs "Your
spear hits" [code `WeaponSentence`]; Bone's "+1 projectile per 3 points" means +1 spear in Spear Rain only; the two
bone-shard passives stay ranged-only [code `AllowsPassive`].

**Lord Sigils:** all five are bursts round the hero [code `Battle.SigilLine`], so all work. She needs one cast
motion: the Kevin two-hand cast.

## 6. Loadouts

As the others [code `Setups.cs`]: one plain, four opened by her first finished Path in that Domain, Bone with 3
points. No starter moves her. Each look is look B recoloured with a new head and back.

| Loadout | You begin with | Look | Spear |
|---|---|---|---|
| **Outrider** (open) | Spear only | Look B as approved | Spear 07 |
| **Frost-Stalker** | Rimed Spear | Frost white; white fur back; unworn Sorcerer hood | Spear 08 |
| **Night-Hunter** | Black Flight | Soot and antique gold; unworn Skeleton helm; tattered cloak | Spear 04 (a blade at each end) |
| **Red Huntress** | Harpoon | Wine and black leather; no helm; unworn Knights cape | Spear 07, wine wrap |
| **Carrion-Caller** | Spear Rain, 3 Bone points | Ivory and dark brown; unworn Skeleton back piece | Spear 01 |

Head and back numbers come from `sheet_helms.png` and `sheet_backs.png`, which I did not view.

**The two Hard ones:** The Penitent and The Lone Hand both work; neither breaks.

## 7. Lord-win looks

Four, on the code's milestones: start, then 1, 8 and 20 Lord wins [code `KnightLooks`]; the docs still say 1 / 5 / 12.

| Look | Parts | Spear |
|---|---|---|
| **Huntress** (start) | Look B | Spear 07, 1.77 m |
| **Wolf-Sworn** (1) | B, fur cape, open hood | Spear 08, 1.96 m |
| **Grave Stalker** (8) | Dark leather, Skeleton shoulders and knees, low helm | Spear 04 |
| **Pale Huntress** (20) | Ivory and steel, tall helm, long back piece | Polearm 01, 2.30 m |

Hit reach stays 4.5 m with every spear. Six spears serve eight looks; two repeat with a new wrap.

## 8. Deeds

**29 new rows**, by the existing rules [code `DeedsCatalogue`]: 24 Paths (her 9 skills and 3 shared skills, two sides
each), 3 Lord-win rows, 2 feats (the Regent; the Regent in the Storm). Examples: "Finish Full Fan." · "Finish Reel
In on Harpoon." (opens Red Huntress if it is her first Blood Path) · "Defeat 8 Lords as the Huntress." (look Grave
Stalker) · "Defeat the Pale Regent as the Huntress."

## 9. Hour 1, 10, 50

- **Hour 1:** thrust, jab, hook, and the hooked row run through, from the first battle. The first Path on Spear: a
  wide front, or front and back.
- **Hour 10:** all nine Paths seen, a favourite pair of herding tools, an answer to Lords, who cannot be dragged.
- **Hour 50:** Storm wins with her builds. Honest limit: a third set of builds for the same chase.

| Build | Skills and sides | Domains, runes | How it plays |
|---|---|---|---|
| **The Drover** | Carrion Stake (Dragged Bait) · Harpoon (Reel In) · Spear Rain (Thicket) · Spear (Three Points) | Bone 9, Blood 3; Ossuary + Open Wound | Always running; the crowd trails the bait. |
| **The Still Spear** | Black Wheel (Two Herds) · Rimed Spear (Splinters) · Bloodfall (Red Spray) · Bulwark · Spear (Two Ends) | Frost 9, Hex 3; Still Winter + Marrow Crown | Never moves. The wheel splits the ring in two; frozen thrusts go front and back. |
| **The Night Hunt** | Icebreaker (Ram) · Black Flight (Driven Flock) · Harpoon (Wide Return) · Grave Circle · Spear (Three Points) | Hex 9; First Blow + Breaking Ice | Steers through the crowd and heaps it. |

## 10. Work list, in build order

1. **Riskiest: is she strong enough in minute one?** Bare-code test on the real horde, no skills: thrust, jab, hook
   with its drag. The bot logs foes hit per long thrust, time surrounded, idle time, enemies nearby and life lost in
   battle 1, beside the Knight. If the thrust after a hook averages under about three foes, widen the hook first.
2. **The lure**, the one new enemy behaviour; then the three drags on one piece of code.
3. **Motion checks in the player camera:** the slide and its trigger, the jab, both throws (release 0.66 s after the
   0.34 s start [measured]: slow for an automatic skill), the spin's one-hand moment, hand close-ups, the run carry.
4. **Reach read:** a 1.77 m spear and a 4.5 m hit; the streak must carry it.
5. **Effect contact sheet:** base, A and B side by side for all nine.
6. Kit, skills and Paths in code; eight looks with grips per spear.
7. Loadouts, Deeds rows, hero screen, rune glow, Sigil cast.
8. Bot balance, soak, real play-through.

## 11. Not verified, and left out

- **No effect was viewed.** `Sword Slash 3`, `Prick 2` and `FX_Bats_01` were dropped as already used. The new picks
  `Sword Slash mirror`, `Sword Slash Combo 9` and `Prick 4` have no row in the audit table and no name in our
  scripts (searched today).
- **`FX_Spirit_Lines_01` was removed once** for "6 m ribbons that live 20 s" (`GMCoreBuild.cs` comment). Black
  Flight needs it cut short, or another piece; none found yet.
- **No source found:** a rope for the Harpoon, frost on the weapon, landing chips for Spear Rain.
- **Not viewed:** the stake props, Spear 01 and 04, the hoods, helms and backs.
- **Drag:** Blood Tide already drags foes toward the hero (`Abilities.Harvest.cs`, `HarvestPull`) [code, checked in review]. Dragging foes **round** her
  is new. "Thrown aside", "carried" and "pushed" assume the existing knock-back.
- **Still weak:** Black Wheel is a larger cousin of the base hook. Rimed Spear has the least motion of the eight.
  Bloodfall's two sides both widen a thin hit. Her long thrust resembles the Knight's Marking Thrust (a 4.5 m row
  [code]).
- **Not tested on her:** `SetTrap02`, both cast clips, the parry loop.
- **Left out:** side cards, upgrade tracks, opening-deal skills, sound, icons, balance.
