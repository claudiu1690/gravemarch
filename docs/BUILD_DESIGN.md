# Gravemarch: Early Access build design

_Written 2026-12-06 by Fable (creative director). Docs only: no code, asset, scene or save was changed._
_Revised 2026-12-07 with the owner's answers (section 10). Status: **approved by the owner, 2026-12-07**. After approval the freeze rule applies: new ideas go to the Noticed list._

**How to read this doc**

- **[owner]** = decided by the owner (6 Dec decisions, or an earlier dated decision in `docs/plan/plan.json`).
- **[code]** = how the game works today, read from the source survey of 6 Dec (`build_facts.md`), not run.
- Everything with no tag is a **design proposal** by Fable. Every number in a proposal is a start value to tune.
- Effect picks are **candidates from owned packs, described in words**. I could not look at the effects while writing
  (the contact sheets were deleted after the last review), so each pick is confirmed on a new contact sheet before it is
  built. See section 8.3.

---

## 1. One-page summary: how a march builds your hero

1. **Pick a hero.** Knight-Marshal (greatsword, fights in the crowd) or Sorcerer (staff, fights from range). One fixed
   weapon each, no items **[owner]**. You go straight from the hero screen to the map.
2. **March nine lines to the Pale Keep.** You win one battle on each line. Level, skills and cards carry through the
   whole march **[owner, code]**. A lost battle ends the march **[code]**.
3. **Every level gives one card out of three** **[code]**. A card is a new skill, a shared upgrade for a skill you own,
   a fork side, a card from the side you took, or a passive. About 33 cards in a full march (was about 30; Lords gain
   one wave, section 5.3).
   **[owner, 14 Dec]** Every hand holds at least one upgrade for a skill you own (when one is left to take); the other
   cards stay random, and fork hands are unchanged. Skill cards show a one-line description plus up to four numbers:
   Damage, Range (or Radius / Reach), Cooldown (or Attack Time / Attack Speed) and one number of the skill's own. A new
   skill shows plain values; an upgrade shows what it changes as a **percentage** ("Cooldown −10%", "Damage +25%"),
   counts as "+1", never old → new values.
4. **Every skill forks once.** After four shared upgrades on a skill (usually battle 2 or 3), both sides of its fork are dealt together. You take
   one side. The skill changes at once (what it does and how it looks), the other side closes for this march, and the
   side's own three cards join your deck. Your main attack's side ends in one last, strongest card.
5. **Every battle you win gives its land's Domain: +3 points.** Points make that Domain's skills appear on your cards,
   add its two stats, and unlock a bonus at 3, 6 and 9. A **reward screen** after each battle says plainly what you
   just unlocked.
6. **Runes come from two places only: elite battles and Lords** **[owner]**. A rune is not a number. Each of the eight
   runes changes one thing you do (rolling, standing still, drinking, using the Sigil, being hurt). Two sockets in
   your weapon. Runes are kept between marches **[owner, 7 Dec]**, so their glow and effects carry into the next march.
7. **On the map you choose your risk.** Two lines of every march offer an **elite battle**: captains lead the waves and
   it gives a rune instead of points. The other territories on that line are the safer choice.
8. **Three Lords stand on lines 3, 6 and 8.** The Lord walks into the horde on the last wave and the battle ends when
   he dies (no more 1v1 duel, if the test passes) **[owner]**. He gives his Domain's points, his own rune, his Sigil
   (your one pressed spell) and a Lord win toward your armour looks.
9. **The Pale Regent waits on line 9.** Beat him and the **Storm** tier opens: the same march, harder, with more
   captains and a worse sky.
10. **What you keep between marches:** armour and weapon looks, the runes you have won, the tiers you opened. **What resets:** level, cards,
    skills, Domain points, Sigil. Runes are kept (section 4.2).

So a finished hero is: one main attack with a finished side, five or six skills (two or three of them with finished
sides), two or three Domain bonuses, two runes and one Sigil. Two marches with the same hero should not end the same.

---

## 2. Skill forks

### 2.1 Rules

| Question the owner asked | Answer |
|---|---|
| Forks per skill | **One fork for every skill**: main attacks, hero skills and the three shared skills. No second fork on main attacks in Early Access; instead their sides are deeper (next row). |
| Cards per side | **Three**, each taken once, in any order. Main attacks: **three plus one last card**. |
| Does a capstone end each side? | **Only on main attacks** **[owner, 7 Dec]**. The last card is dealt after the side's other three are taken. Other skills have no capstone: a march does not have enough picks for fifteen of them, and a capstone that is rarely reached is wasted work. |
| When is the fork offered? | When the skill has **four shared upgrades** **[owner, 7 Dec]**: two was too soon, you would fork a skill before you know how it works. Four puts the fork in battle 2 or 3 for a skill you build. (Today the Mastery needs three **[code]**.) |
| How is it offered? | **Both sides in the same hand**, as cards one and two. The third card is a normal card. You may take the third card; the fork then comes back in a later hand (same weight as the Mastery has today). It is never forced on you. |
| What happens when you take a side? | Its change applies at once. The skill's effect changes to that side's look. The other side closes for this march. The side's cards join the deal. |
| Shared upgrades after the fork | Still dealt, as today. Taking a side closes nothing but the other side. |
| What replaces what | Fork card replaces the **Mastery**. Side cards replace the **big track**, the **Capstone** and the **Evolution** **[owner]**. One side of each fork is the old Mastery, so approved behaviour and effects are kept. |

**Deal weights (proposal, reusing today's numbers):** fork pair 4 (the Mastery's weight), side card 3, a main attack's
last card 6 (the Evolution's weight). Shared upgrade 1.6 and new skill 1.5 / 0.8 stay as they are **[code]**.

**Card frames** (iron, brass, gold exist **[owner, decision 96]**): shared upgrade iron, fork and side cards brass, the
main attack's last card gold.

**How a fork is dealt [owner, 7 Dec]:** the two sides sit side by side as cards one and two; the third (normal) card
stands apart, with a clear gap. **Under the pair sits the skill's own icon**, and **two lines run from the icon up to
the two cards**, so it reads at a glance as "this skill, one way or the other".

- The lines are **never straight**: each is a soft curve (an S-bend or an arc) leaving the icon and rising into the
  foot of its card, mirrored left and right.
- The lines are **textured**, never flat colour: a tiled strip from the owned Synty INTERFACE Dark Fantasy art (an
  iron chain, a brass filigree or a cracked-gold trim; which one is picked from a render, candidates checked in the
  pack before building). Drawn as a curved UI strip so the texture follows the bend.
- When the hand is dealt, the lines draw out from the icon to the cards (about 0.3 s). Hovering a side lights its line
  and dims the other; taking a side burns the other line away with the closed card.
- The icon is the same icon the SKILLS tab uses, in the brass fork frame.

```
        FORK · RIME SWEEP · take one side            <- one plate above the two cards (labels the picker)

  ┌──────────────────────┐   ┌──────────────────────┐        ┌──────────────────────┐
  │ RIME WAKE            │   │ WINTER EDGE          │        │ (a normal card)      │
  │ Rime Sweep           │   │ Rime Sweep           │        │                      │
  │                      │   │                      │        │                      │
  │ The sweep leaves a   │   │ The sweep throws a   │        │                      │
  │ strip of frost that  │   │ crescent of ice      │        │                      │
  │ hurts and Chills.    │   │ ahead. It flies 8 m  │        │                      │
  │                      │   │ and Chills every foe │        │                      │
  │ Closes Winter Edge.  │   │ Closes Rime Wake.    │        │                      │
  └──────────┬───────────┘   └───────────┬──────────┘        └──────────────────────┘
              ╲__                     __╱
                 ╲__   ┌──────┐   __╱          <- two curved, textured lines (chain / filigree strip)
                    ╲__│ icon │__╱
                       └──────┘                 <- the skill's icon in the brass fork frame
```

- Title = the side's name. Second line = the skill's name. Body = what you get **now**, one or two sentences.
- Last line = "Closes <other side>." That is the only thing a fork card says about the future.
- No rank numbers, no "later you will get", no list of the side's cards on the card **[owner rule]**.
- A side card reads: title = skill name, second line = side name, body = one sentence.
- The SKILLS tab is where a player reads ahead: each skill shows both sides, the taken one lit, the other marked
  "Closed", and the taken side's cards as taken or not yet taken.

**Pick budget (derived from [code], with the Lord change in 5.3):** lines 1, 2, 4, 5, 7 give 4 cards each (20); Lords
give 3 each (9); the Keep about 4. About **33 cards**.

| Where 33 cards can go (an example, not a rule) | Cards |
|---|---|
| 5 new skills | 5 |
| Main attack: 4 shared, the fork, 3 side cards, the last card | 9 |
| One skill taken to the end: 4 shared + fork + 3 side cards | 8 |
| Two skills forked only: 4 shared + fork each | 10 |
| Passives | 1 |

So a march finishes about two sides (the main attack and one skill) and opens about four forks. Which skill to finish is the build choice. (With four shared upgrades before a fork, fewer sides get finished than with two; that is the cost of the later fork. Inference: if testers end marches with most forks unopened, the first lever is the shared-upgrade weight, not the gate.)

**Rules a fork side must follow**

1. A side works with the skill's **existing animation**. It may change where the hit lands, what is left behind, what
   flies out, how often it fires, and what it does to statuses. No side needs a new clip **[owner rule]**.
2. A side has **its own look**, built from the skill's own approved pieces plus pieces no other skill uses
   **[owner rule]**. **It must be obvious that the skill changed [owner, 7 Dec]:** each side changes the effect's
   *shape and motion* (what flies, what is left behind, where it lands), not only its size or tint, so at battle-camera
   distance you can tell the base skill, side A and side B apart in a two-second clip. This also holds for side A:
   where today's Mastery looks close to the base skill, side A gets new owned pieces too. The contact-sheet test in 8.4
   checks this before a side is built. On the first cast after you take a side, the new effect plays with a short
   brighter flash and its own sound layer, so the change is noticed. No ground arrows or chevrons. No solid-colour rings. Red stays for Lords, elites, captains and
   bosses. The Knight's Hex skills stay soot, brass and bone, not violet **[code]**.
3. Of a side's three cards, **at most one needs a new code path**. The other two tune the thing the side added
   (they are "numbers", but only on that side, and written as what you see).
4. No side restricts what the player may pick elsewhere.

### 2.2 Knight-Marshal: every skill's fork

Side A of each fork is today's Mastery (text unchanged **[code]**), unless noted. "Look" says what changes on screen.
"Today's look" is the approved kit in `KnightFxBuild.Kits` **[code]**.

**Weapon Attack** (greatsword combo). Today the wide cleave exists only after the Mastery **[code]**; that stays true
for side A.

| Side | Fork card (what you get now) | Its cards | Look |
|---|---|---|---|
| **A · Marshal's Cleave** | "Every third swing becomes a wide cleave all around you that staggers foes and throws them back." | **Relentless**: "Every second swing cleaves." (today's Capstone) · **Driven Back**: "Foes thrown by the cleave hurt the foes they land on." · **Iron Footing**: "For a moment after each cleave you take less damage." · *Last card* **Earthshaker**: "After each cleave the ground breaks around you and hits everything in the circle again." | Today's steel crescent with the gold edge. Earthshaker adds the cleave's own ground wave (`FX/Knight/CleaveWave`, already part of this skill). |
| **B · Sundering Blow** | "Every third swing sends a shockwave rolling ahead." (the third swing stays a normal finisher, no circle) | **Long Reach**: "The shockwave rolls twice as far." · **Breaking Wave**: "The shockwave staggers every foe it passes." · **Quick Verdict**: "Every second swing sends a shockwave." · *Last card* **Sundering Verdict**: "Each shockwave becomes three, rolling ahead in a fan." (today's Evolution) | A low, upright slash that travels along the ground, steel white with a gold edge. Candidate: Hovl `Slash wave` (not used by any skill today). Three of them for the last card. No ground crack: only Grave Quake cracks the ground. |

**Red Harvest** (Blood: after enough kills you spin; foes Bleed, each foe hit heals you)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Blood Tide** | "Foes within 7 m are dragged to you before the spin lands." | **Second Turn**: "The spin turns twice." · **Red Wake**: "Dragged foes Bleed before the spin lands." · **Glut**: "Each foe killed by the spin brings the next Harvest sooner." | Today's dark wine double spiral. The drag shows as thin wine streaks pulled inward along the ground just before it (candidate: Toolkit `Magic Spiral`, wine tint, only if it does not close a circle). |
| **B · Flying Blades** | "The spin throws blood blades outward in every direction. They fly 8 m and foes they cut Bleed." | **Homecoming**: "The blades fly back to you and cut again." · **Blade Feast**: "Each foe a blade cuts heals you." · **Wide Cast**: "Twice as many blades." | Six short dark-wine slashes that leave the spiral and fly outward, each with a pale edge (candidate: Hovl `Sword Slash 12`, wine tint). The spiral itself is shorter on this side. |

**Rime Sweep** (Frost: a low sweep that Chills)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Rime Wake** | "The sweep leaves a strip of frost that hurts and Chills." | **Lasting Frost**: "The frost stays twice as long." · **Black Ice**: "Foes that stand on the frost for two seconds freeze." · **Home Ground**: "While you stand on your frost, the sweep is ready twice as fast." | Today's spiked crescent plus today's frost strip (`FX/Knight/RimeWake`). |
| **B · Winter Edge** | "The sweep throws a crescent of ice ahead. It flies 8 m and Chills every foe it passes." | **Splinter**: "At the end of its flight the crescent breaks into three shards." · **Twin Edge**: "A second crescent flies behind you." · **Keen Frost**: "A frozen foe hit by the crescent takes double." | The same spiked crescent leaves the blade and flies, trailing small white puffs. No strip on the ground. |

**Shatterblow** (Frost: an overhead blow; a frozen foe hit by it shatters)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Cold Snap** | "If no frozen foe is hit, the first foe struck freezes." | **Hard Frost**: "Foes frozen by the blow stay frozen twice as long." · **Two at a Stroke**: "The blow also freezes the second foe it strikes." · **Marked for Breaking**: "A foe frozen by the blow takes double from your next Shatterblow." | Today's row of ice shards. The freeze shows as one hard white snap of frost on the struck foe (candidate: Toolkit `Ice Impact`, free once Rime Lance is parked, section 2.3). |
| **B · Avalanche** | "A shattered foe throws ice shards. Frozen foes they hit shatter too." | **Rolling Ice**: "The shards Chill every foe they hit." · **Breaker**: "Each shatter brings the next Shatterblow sooner." · **Giant's Bane**: "A Chilled captain or Lord is struck as if frozen." | Each shattered foe throws its own low spray of shards along the ground (more instances of this skill's own `FX_ShardIce_Shooting_01`), so a chain reads as a line of bursts running through the crowd. |

**Rime Stomp** (Frost: a stamp; foes around you are Chilled and the nearest freeze)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Deep Freeze** | "It freezes two more foes, and they stay frozen longer." | **Ice Tomb**: "Foes frozen by the stomp take double from your next hit." · **Wide Cold**: "The stomp Chills twice as far." · **Again**: "If three or more foes freeze, the stomp is ready again at once." | Today's low white frost tongues thrown all round from the boot. |
| **B · Frost Road** | "The frost runs ahead in a line 8 m long instead of all around. The first foe it reaches freezes solid, and stays frozen longer." | **Three Roads**: "Three lines fan out." · **Hold Fast**: "Captains and Lords caught on the line are frozen for a moment." · **Cold Trail**: "The line stays for 3 s and Chills foes that cross it." | The same frost tongues laid one after another in a straight row, with the pale spray at the far end instead of at the boot. |

**Marking Thrust** (Hex: a long thrust through a line of foes; all are Cursed)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Deep Mark** | "The first foe in the line takes half again as much, and its Curse lasts twice as long." | **Pinned**: "The first foe in the line is staggered for longer." · **Sure Kill**: "If the first foe dies while Cursed, the thrust is ready again at once." · **Open Guard**: "Your Weapon Attack always crits the foe you marked." | Today's thin needle. A small hard brass star on the first foe only (candidate: Hovl `Prick 3`, brass and bone tint). |
| **B · Black Lane** | "The thrust leaves a lane of soot for 4 s. Foes that cross it are Cursed." | **Long Lane**: "The thrust and its lane reach half again as far." · **Choking Soot**: "Foes in the lane are slowed." · **Smoulder**: "The lane hurts foes standing in it." | A strip of low black smoke along the thrust, knee high, with gaps (candidate: Rivals `FX_Smoke_Small_Dark_01`, free once Withering Glyph is parked; several small instances, never one stretched sprite). |

**Headsman's Leap** (Hex: you leap at the thickest group; foes hit are Cursed)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Final Stroke** | "Cursed foes take half again as much from the landing." | **Chosen Head**: "You leap at the strongest Cursed foe in reach instead of the thickest group." · **Clean Cut**: "If the landing kills, the leap is ready again in half the time." · **Dread**: "When the landing kills, the foes around it are staggered." | Today's burst of dark spikes, pulled tight: fewer, taller spikes at the struck foe instead of a wide burst. |
| **B · Long Leap** | "The leap reaches twice as far and is ready much sooner." | **Untouchable**: "From take-off until a moment after landing, nothing can hurt you." · **Leap Again**: "If the landing hits five or more foes, you can leap again at once." · **Crater**: "The landing throws every foe it hits outward." | A thin dark streak along the flight path (own piece `FX_Step8_t_leap_dash_primary`, unused today) and uneven fans of dust thrown out at the landing (candidate: Dungeon Realms `FX_Dust_Large_01`). The spikes are smaller. |

**Dooming Blow** (Hex: one blow to the strongest foe near you; always crits and Curses)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Spreading Doom** | "If the foe dies while Cursed, the Curse passes to the foes around it." | **Wide Doom**: "The Curse passes twice as far." · **Doom's Weight**: "Foes that catch the Curse are staggered." · **Unending**: "A Curse passed on this way can pass on again." | Today's black stroke and thread of smoke; today's black puff when it spreads. |
| **B · Death Sentence** | "The doomed foe takes more damage the longer it lives." | **No Reprieve**: "The Curse on a doomed foe does not end until it dies." · **Next**: "When the doomed foe dies, the blow is ready again at once." · **Headsman's Due**: "When the doomed foe dies, you are healed." | The thread of smoke over the doomed foe grows taller and thicker the longer it lives (more of this skill's own `FX_Incense_01`), so the doomed captain is the one with the black column. A dark puff when it dies (candidate: ParticleFX `FX_Explosion_Large_Dark_01`, small). |

**Rending Flurry** (Blood: three fast cuts in front of you; foes hit Bleed)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Deep Cuts** | "Its Bleed lasts twice as long." | **Open Artery**: "A foe already Bleeding takes all the Bleed it has left at once when the flurry hits it." · **Hamstring**: "Bleeding foes are slowed." · **Blood Trail**: "When a Bleeding foe dies, its Bleed passes to the nearest foe." | Today's thin dark-wine cuts crossing in an X. A short dark spatter on each foe cut (own piece `FX_Sigil_hit_axe_blood`, free since the axe was cut; wine, never red). |
| **B · Reaping Flurry** | "Each cut turns to a new side, so the flurry strikes all around you." | **Last Cut**: "The last cut throws foes back." · **Kill Count**: "Each kill during the flurry adds one more cut." · **Quickened**: "After the flurry your Weapon Attack is faster for a few seconds." | The same thin cuts, one per side, so they never cross: three separate strokes around the hero instead of an X in front. |

**War Cry** (Blood: a roar; for a short time you attack faster and your hits heal you more)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Bloodlust** | "While the cry lasts, each kill makes it last a little longer." | **Second Wind**: "When the cry ends you roar once more, and foes stagger again." · **Charge**: "You run faster while the cry lasts." · **Blood Up**: "While the cry lasts, your skills are ready sooner." | Today's breath blast at the mouth and thin lines of air. Nothing on the hero while it lasts (owner, 4 Dec: no embers, no aura). |
| **B · Commanding Roar** | "The cry throws foes back and staggers them twice as long. It is ready sooner, and no longer quickens you." | **Last Stand**: "When you fall below a third of your life, the cry sounds by itself." · **Broken Ranks**: "Thrown foes Bleed." · **Shaken**: "Staggered foes take more from your next hit." | The breath blast is larger and low streaks of wind and dust race outward along the ground under the thrown foes (candidates: Dark Fantasy `FX_Wind_Streaks_01`, ParticleFX `FX_Dust_Big_01`). No ring. |

**Bonebreaker** (Bone: a kick that throws foes back and makes them Brittle)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Scatter** | "A thrown foe makes foes Brittle where it lands." | **Bowling**: "The thrown foe hurts and staggers every foe it hits on the way." · **Clean Break**: "If the kick kills, the next kick is ready at once." · **Three at Once**: "The kick throws up to three foes." | Today's low wall of bone dust at the boot. A soft puff of dust where the thrown foe lands (candidate: Dungeon Realms `FX_Dust_Large_Soft_01`). |
| **B · Bone Spray** | "The kick no longer throws its target. Bone shards burst out behind it in a wide fan; every foe they hit turns Brittle." | **Long Spray**: "The shards fly twice as far and pass through foes." · **Brittle Burst**: "A foe already Brittle sends out twice as many shards." · **Quick Foot**: "Each foe the shards hit brings the next kick sooner." | A fan of thin ivory needles flying out past the kicked foe (candidate: own `FX_Sigil_missile_bone`, free once Marrow Shards is parked). The dust wall is smaller. |

**Grave Quake** (Bone: you strike the ground; foes around you stagger and turn Brittle)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Aftershock** | "A second, wider quake follows." | **Third Shock**: "A third, wider quake follows." · **Gathering**: "The last quake drags foes toward you." · **Long Stagger**: "Foes stay staggered twice as long." | Today's branching crack with bone spikes; the second crack is this skill's own crack again, further out. |
| **B · Bone Garden** | "The bone spikes stay standing for 4 s. Foes that touch them are hurt and turn Brittle." | **Deep Roots**: "The spikes stand twice as long." · **Impaled**: "A foe thrown into the spikes takes heavy damage." · **Collapse**: "When the spikes fall they burst and stagger foes near them." | The same bone spikes do not sink back: they stand as a low fence along the crack, then fall in a small tumble of stone (candidate: Dark Fantasy `FX_Rockslide_01`, small). |

**Bulwark** (shared: a ward soaks one blow whole, then breaks in an iron burst)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Second Ward** | "The ward holds two charges." | **Fed by the Fallen**: "Each kill brings the ward back sooner." · **Light Step**: "While the ward holds, you run faster." · **Third Ward**: "The ward holds three charges." | The ward shows one plate per charge (own piece `ward_iron_t2` exists for two). |
| **B · Breaking Ward** | "Your roll breaks the ward on purpose. Its burst is twice as wide and throws foes back." | **Stunning Break**: "The burst staggers every foe it hits." · **Open Moment**: "For a moment after the burst nothing can hurt you." · **Quick Mend**: "If the burst kills three or more foes, the ward returns at once." | A wider, flatter iron burst with a hard shock of sparks at the hero (own pieces `burst_iron` and `FX_Sigil_mace_shock`; the second is free since the mace was cut). |

**Grave Circle** (shared, Hex: a ring of grave-light at your feet that hurts and Curses)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Grave Pulse** | "Every 5 s the circle bursts outward and staggers everything it reaches." | **Quick Pulse**: "The circle bursts more often." (today's after-Mastery track) · **Throwing Pulse**: "The burst throws foes back." · **Long Mark**: "Foes hit by the burst stay Cursed twice as long." | Today's textured circle; the pulse is the own `burst_hex` piece (free: War Cry no longer uses it). |
| **B · Planted Circle** | "The circle stays where you stood and is twice as strong. Roll to call it to you." | **Hallowed Ground**: "Inside your circle you take less damage." · **Two Circles**: "When you call the circle, the old one stays for a few seconds." · **Hungry Ground**: "Each foe that dies inside the circle heals you a little." | The circle's taller version (own `zone_hex_t3`) with a higher rim, so a circle you have walked away from still reads from the battle camera. It stays a textured rune circle, never a flat disc. |

**Crimson Aegis** (shared, Blood: healing past full life fills a blood shield; when full it bursts and foes Bleed)

| Side | Fork card | Its cards | Look |
|---|---|---|---|
| **A · Seeping Shield** | "While the shield holds any blood, foes within 3 m Bleed each second." | **Wide Seep**: "The shield makes foes Bleed twice as far." · **Thirsting**: "Foes that die Bleeding near you fill the shield." · **Fed**: "While the shield holds any blood, healing is stronger." | Today's dark wine shell. |
| **B · Blood Debt** | "The shield no longer bursts when full. It holds twice as much and stays until it is broken." | **Paid in Full**: "When the shield breaks, it bursts for everything it held." · **Sworn**: "While the shield is full you attack faster." · **Flask of Blood**: "Drinking a flask fills the shield." | The thicker shell (own `ward_blood_t3` wine version). It grows visibly heavier as it fills. |

Count for the Knight: 15 forks, 30 sides, 92 side cards (14 × 6 + 2 × 4). 16 of the 30 fork cards and 3 side cards
are existing behaviour.

### 2.3 Sorcerer

**Eight spells at launch** (plus Staff Bolt and the three shared skills). He has 12 today **[code]**; four are parked
(kept in code, not dealt, the way Onslaught is parked today).

| Domain | Kept | Parked | Why |
|---|---|---|---|
| Frost | **Hoarfrost Field**, **Glacier Heart** | Rime Lance | Rime Lance is a straight bolt that passes through foes, which is what Staff Bolt already is. The field is his Frost crowd skill; the drifting orb is a shape nothing else has. |
| Hex | **Witchmark**, **Witchfall** | Withering Glyph | Witchmark Curses and Witchfall hits Cursed foes for double: the two are a build by themselves. The Glyph's look was rejected more than once and needs the most pieces (briars, dead trees, smoke). |
| Blood | **Red Tide**, **Bloodstones** | Blood Ray | Red Tide is his way out of a crowd and the owner kept Bloodstones on purpose (1 Dec). The Ray roots his aim on one line for 1.5 s, which fights auto-aim, and it takes two clips. |
| Bone | **Grave Spikes**, **Charnel Skull** | Marrow Shards | Marrow Shards fires at the nearest foe every second: a second main attack. In the lane's proof it and Grave Spikes did 56% of all damage. Spikes is his Bone crowd skill; the skull is the one spell that bounces. |

The eight keep eight different cast motions, all owned **[code: `castKeys`]**. The four parked spells free three cast
clips (left-hand direct, left-hand ground, the two-hand ray) and their effect pieces for use on fork sides.

**Staff and main attack: direction.** The owner dislikes the staff's look and how the main attack works. I do not have
his exact words, so this is a direction to test, and question 5 in section 10 asks what bothered him.

- **Main attack [owner, 12 Dec].** Staff Bolt fires one homing bolt, then two, then three. Each cast spreads
  its bolts across different foes where possible, anywhere within the bolt's full 14 m range (owner, 13 Dec: "Keep
  full bolt range"; not the Knight's reach). The third cast bursts once on impact. The base release gaps are 0.581, 0.747 and
  1.162 seconds. Bolt Storm adds one bolt per cast. Grave Bolt replaces the third cast with one slow orb.
- **Why:** the Knight's third swing is his finisher and hits a group; the Sorcerer has 240 life and needs the same
  beat to clear the foes nearest him. It also gives the attack a rhythm you can hear.
- **Staff [owner, 7 Dec]: today's staff is a bundle of sticks; it looks thick and odd.** Replace it with a single,
  slim shaft. **Proposal: a tall war-staff with a live flame in its head, no gem.** The two staff heads I know carry a
  red gem (red is reserved) and a soft glow sprite that reads as a dot from the battle camera. Proposal: a staff that
  stands higher than his head, and a small pale corpse-light flame held in the head (candidate: Dark Fortress
  `FX_Fire_Blue_Small_01`; check it is not purple). The flame stays lit and rises softly on a cast. Overlapping casts share that rise. The flame takes the colour of the socketed rune's Domain, as the gem glow does today.
- **First job of the Sorcerer step:** one render of all ten owned staffs in his hand, in battle light, from the battle
  camera and close, with the flame. The owner picks from that sheet. He is not purple; outfit 7 stays **[owner]**.
- **Staff skills reviewed:** Grave Spikes is the only kept spell where the staff touches the ground; check it with the
  new staff length.

**Sorcerer forks, outline.** Side A is today's Mastery **[code]**. Each side gets three cards written in the Sorcerer
step, by the rules in 2.1. Looks are directions only.

| Spell | Side A (today's Mastery) | Side B (new) | Side B's look, in words |
|---|---|---|---|
| **Staff Bolt** (after the rework) | **Forked Bolt**: "On its first kill a bolt splits into three." Last card **Bolt Storm**: "Every cast fires one more bolt." (today's Capstone and Evolution) | **Grave Bolt**: "The heavy third cast flies slowly through the whole crowd and bursts at the end of its flight." Last card: "Every cast is a heavy bolt." | One large slow teal orb with a dark core instead of a dart; small bursts along its path. |
| **Hoarfrost Field** | **Deep Frost**: "The field Chills twice as hard: foes in it freeze within a second." | **Creeping Frost**: "The field is cast at your feet and follows you." | The same small ice crystals, growing in a patch that moves with him and melts behind him. |
| **Glacier Heart** | **Deep Winter**: "When the orb bursts, the foes it reaches freeze." | **Still Heart**: "The orb stops in the thickest crowd and stays there, throwing ice until it ends." | The orb sinks to knee height and sits; its darts become full ice spears (the parked Rime Lance spear). |
| **Witchmark** | **Second Mark**: "Each cast also fires a bolt at a second foe." | **Plague Mark**: "When a marked foe dies, the Curse jumps to every foe near it, not one." | The single hopping dart becomes a short burst of several small darts from the dead foe. |
| **Witchfall** | **Forked Fall**: "Two more bolts fall on other Cursed foes." | **Black Sky**: "One bolt, twice as heavy. If it kills, Witchfall is ready again at once." | One thicker bolt with a long dark after-image, instead of three thin ones. |
| **Red Tide** | **Undertow**: "A moment later the tide pulls nearby XP to you and heals you for each Bleeding foe." | **Riptide**: "The tide throws foes twice as far. Foes thrown into other foes hurt them." | The splash sheets roll further and break where thrown foes land. |
| **Bloodstones** | **Blood Price**: "While you are below half life, the stones turn twice as fast." | **Hurled Stones**: "Every few seconds a stone leaves the circle, flies at the strongest foe and returns." | A stone leaves its orbit on a straight line with a thin wine trail and comes back. |
| **Grave Spikes** | **Forked Grave**: "The spikes erupt in two lines, a V." | **Marching Graves**: "The line erupts three times, each one further out." | Three short rows of knuckle-bones, one after another, walking away from him. |
| **Charnel Skull** | **Last Laugh**: "On its last bounce the skull bursts. Everything near it turns Brittle." | **Twin Skulls**: "Two skulls are thrown, each at a different foe." | Two skulls, each with its own thin dust trail. |
| Bulwark, Grave Circle, Crimson Aegis | Same forks, cards and looks as in 2.2. | | |

Count for the Sorcerer: 9 own forks, 18 sides, 56 side cards, plus the three shared forks built in the Knight step.

---

## 3. Domains and the reward screen

**No system redesign [owner].** Four Domains (Frost, Hex, Blood, Bone), stats per point, bonuses at 3, 6 and 9, all as
in code today. What changes is that the game now says what you got.

### 3.1 What a Domain gives (unchanged) [code]

| Domain | Each point | At 3 | At 6 | At 9 |
|---|---|---|---|---|
| Frost | +4% area, +4% stronger slow | Deep Chill | Shatter | Long Winter |
| Hex | +3% critical hit chance, +4% damage to Cursed foes | Marked Flesh | Contagion | Last Rite |
| Blood | heal 2% of damage dealt, +3% attack speed | Red Thirst | Open Veins | Bloodburst |
| Bone | +4% projectile damage, +1 projectile per 3 points | Brittle Bones | Ossuary | Charnel Crown |

Points in a Domain also let that Domain's skills and passives appear on your cards **[code]**.

### 3.1a The first bonus feeds your weapon [owner, 14 Dec]

**Problem [code]:** Domain points come from the battles you win, not from your skills (`MarchRun.CreditMarchPoints`).
A Knight with no Frost skills still earns Deep Chill and nothing on his side builds Chill stacks, so the bonus does
nothing. The same holds for the first two bonuses of every Domain: they need Chill, Curse, Bleed or Brittle, which only
some skills apply. Only Long Winter (Frost 9) and Charnel Crown (Bone 9) work on their own.

**Rule:** each Domain's 3-point bonus also makes the hero's weapon apply that Domain's status: the Knight's sword hits,
the Sorcerer's Staff Bolt hits. A small dose: skills stay the main source, the weapon keeps statuses topped up.
If you reach 3 in several Domains, **every one applies**: one hit can Chill, Curse, Bleed and make Brittle. Spreading
points is its own build (a bit of everything); the cost is that spread points rarely reach the strong 6 and 9 bonuses,
so "wide or deep" is the choice (Hades works the same way: mixing gods gives Duo boons, one god goes deeper).
Rejected: choosing one status for the weapon (an extra menu) and hits taking turns between statuses (hidden).

The text is per hero **[owner, 14 Dec: "adapt the texts for Sorcerer too"]**: the game shows the line for the hero
being played, everywhere the bonus appears (reward screen, DOMAINS page, Ledger, map). The Sorcerer's weapon is the
Staff Bolt; each bolt that hits applies the dose (a three-bolt cast can apply it three times).

| Bonus | Knight text | Sorcerer text | Weapon dose |
|---|---|---|---|
| Deep Chill (Frost 3) | Your sword hits Chill foes. Foes freeze at three Chill stacks instead of four. | Your Staff Bolts Chill the foes they hit. Foes freeze at three Chill stacks instead of four. | 1 Chill stack per hit |
| Marked Flesh (Hex 3) | Your sword hits Curse foes. Cursed foes take 25% more damage, on top of the Curse. | Your Staff Bolts Curse the foes they hit. Cursed foes take 25% more damage, on top of the Curse. | Curse for 2 s |
| Red Thirst (Blood 3) | Your sword hits make foes Bleed. Bleeding heals you for 4% of the damage it deals. | Your Staff Bolts make the foes they hit Bleed. Bleeding heals you for 4% of the damage it deals. | Bleed for 2 s at 20% of the hit per second |
| Brittle Bones (Bone 3) | Your sword hits make foes Brittle. Brittle lasts twice as long and foes take 30% more damage instead of 20%. | Your Staff Bolts make the foes they hit Brittle. Brittle lasts twice as long and foes take 30% more damage instead of 20%. | Brittle for 2 s (4 s with the bonus) |

Before a hero is chosen (no hero yet), the text says "Your weapon hits …".

- **Curse and Brittle add, they do not multiply:** both raise damage taken; with both, a foe takes the sum of the two
  bonuses. Today they multiply **[code]** (`Enemy.Hurt`): with both 3-point bonuses a foe takes ×1.30 × ×1.45 =
  ×1.89; added it is ×1.75.
- Doses are a first guess (inference): the balance sim checks weapon-only status uptime and that a mixed build does not
  beat a deep one; tune the dose, not the rule.
- The reward screen, the DOMAINS page and the Ledger show the new text (one shared sentence, `DomainRules.Effect`).
- The foe shows its statuses as today; no new effect is needed for weapon-applied ones.

### 3.2 The reward screen

One screen after every won battle. It replaces the "Field taken" plate's single line ("+3 Bone · Deep Chill
unlocked"). It is built from art we own and already use: the four hanging war banners of the DOMAINS page, the card
plates, the 3D weapon of the RUNES page, the hero figure of the STATS page.

**Layout (1920 × 1080):**

```
  FIELD TAKEN · THE CHAINED RING                                              (title, the territory's name)

  ┌─ banner ─┐   YOU GAIN
  │  HEX     │   +3 Hex                                   (three pips fill one by one on the banner's track)
  │ ●●● ●●● ○○○ │   Critical hit chance   9% → 18%
  │          │   Damage to Cursed foes 12% → 24%          (totals, old → new; not "per point")
  └──────────┘
                 UNLOCKED · CONTAGION                     (brass plate; only when this win crosses 3, 6 or 9)
                 When a Cursed foe dies, its Curse jumps to another foe.
                 It lasts for the rest of this march.

                 HEX BONUSES                              (the ladder: always shown)
                 3   Marked Flesh   Cursed foes take 15% more damage.              earned
                 6   Contagion      When a Cursed foe dies, its Curse jumps on.     earned now
                 9   Last Rite      Cursed foes burst when they die.                3 more Hex points

  CARDS WAITING: 1                                        (banked level-ups, if any)                [ Back to the map ]
```

**What it shows, in this order. A row appears only when it applies.**

| Row | When | What it says |
|---|---|---|
| Points | every ordinary and Lord battle | "+3 <Domain>", the pips filling, and the Domain's two stats as totals, old → new. |
| New cards | the first points you ever earn in a Domain this march | "<Domain> skills can now appear on your cards:" and the names of that Domain's skills you do not own. |
| Bonus unlocked | the win crosses 3, 6 or 9 | The bonus's name, one plain sentence, and "It lasts for the rest of this march." |
| Missing piece | you unlocked a bonus that needs a status none of your skills causes | One line, e.g. "None of your skills makes foes Brittle yet. Bonebreaker and Grave Quake do." |
| Ladder | always | The Domain's three bonuses with their sentences: earned, earned now, or "N more <Domain> points". |
| Rune | elite battles and Lords | Section 4.4. |
| Sigil | Lords | The Sigil's name and sentence. If you carry another, the existing Take / Keep choice, labelled "Choose your Sigil". |
| New look | a Lord win that reaches a look | Section 6. |
| Cards waiting | banked level-ups exist | "Cards waiting: N". They are dealt at the start of the next battle **[code]**. |

**The plain sentences for the twelve bonuses** (same effects as today **[code]**, shorter words):

| | 3 points | 6 points | 9 points |
|---|---|---|---|
| Frost | **Deep Chill**: "Foes freeze sooner: after three Chills, not four." | **Shatter**: "Frozen foes shatter when they die and Chill the foes around them." | **Long Winter**: "Every 8 seconds a freezing blast bursts from you." |
| Hex | **Marked Flesh**: "Cursed foes take 15% more damage." | **Contagion**: "When a Cursed foe dies, its Curse jumps to another foe." | **Last Rite**: "Cursed foes burst when they die and hurt the foes around them." |
| Blood | **Red Thirst**: "Bleeding foes heal you." | **Open Veins**: "Killing a Bleeding foe makes all your skills ready sooner." | **Bloodburst**: "Bleeding foes burst when they die. The foes around them Bleed three times as hard." |
| Bone | **Brittle Bones**: "Brittle lasts twice as long, and Brittle foes take 30% more damage instead of 20%." | **Ossuary**: "A Brittle foe that dies throws a bone shard at the nearest foe." | **Charnel Crown**: "Every 15th kill, grave spikes burst around you." |

The same sentences are used on the map tooltip and the DOMAINS page, so a bonus is worded one way everywhere.

### 3.3 Small tuning so rewards feel worth it

| # | Change | Why |
|---|---|---|
| T1 | **Lords give +3 points of their Domain** (today a Lord gives no points **[code]**). | With number runes gone, points come only from battles. Hex land exists only on lines 2, 3 and 4 and Blood only on lines 5 to 8 **[code]**; without Lord points Hex could never pass 6 (derived). With T1 every Domain can reach 9. A march then gives 24 points with no elite battles and 18 with both (derived). Today's ceiling is 15 (9 from battles plus 6 from two Grand runes), so watch for two 9-point bonuses becoming routine; if they do, the first lever is Lords giving 2. |
| T2 | **Points never fall.** | Runes no longer add points, so nothing can lower them. The "bonuses remain earned after points fall" rule is no longer needed. |
| T3 | **The first time a bonus triggers in a battle, its name shows once** over the hero, in the style of the existing "+1 FLASK" banner (e.g. "SHATTER"). Once per battle per bonus, never again in that battle. | A bonus the player cannot see working "looks useless". This names it at the moment it works, without spam. |
| T4 | **Make the 3-point bonuses felt.** Start values: Marked Flesh 15% → 25%; Red Thirst heals 2% → 4% of Bleed damage; Deep Chill and Brittle Bones unchanged. | The first bonus is the one every march reaches. Tune by feel; near enough is fine. |
| T5 | **The "missing piece" line** on the reward screen (table above). | Line 1 is always Bone **[code]**, so every march unlocks Brittle Bones after battle 1, often before the hero has anything that makes foes Brittle. Today that first reward does nothing and says nothing. The line tells the player what makes it work, and takes no choice away. |

Not changed: the per-point stats, the thresholds, the twelve effects, the DOMAINS page.

---

## 4. Runes

**Decided [owner]:** runes come only from Lords and elite fork battles; a rune that only adds numbers is cut.

### 4.1 The owner's four questions

| Question | Today [code] | After this design |
|---|---|---|
| Are they polished? | No. 12 stones that are one stat in three sizes; a Lord win grants two at once; the empty page talks about treasure chests the march does not have. | 8 runes, one sentence each, one way to earn each, one reward moment. |
| How hard to obtain? | Automatic: two rune territories and three Lords every march. | You choose to fight for them: an elite battle is harder than the land next to it, and a Lord is a Lord. Up to 5 in a march (2 elite battles, 3 Lords). |
| Do they make sense? | A rune adds 1 to 3 Domain points. The player must know the point table to know what he got. | A rune says what it does in one sentence about something the player does with his hands. |
| Are they boring? | Yes: no rune changes how you play. | Each rune changes one habit: when you roll, whether you stand, when you drink, how you use the Sigil, how hurt you let yourself get. |

### 4.2 Rules

| | |
|---|---|
| How many | **8**: two per Domain. No grades (Lesser, Greater and Grand are deleted). |
| Sockets | **2**, in the hero's weapon, as today. A third socket is not needed. |
| Rarity | None. Every rune is as rare as its Lord. |
| Who carries which | **Each of the 8 named Lords carries his own rune.** An elite battle gives one of the two runes of its land's Domain, chosen when the map is dealt and shown on the territory before you pick it. |
| Kept between marches? | **Yes [owner, 7 Dec]**: the runes you win stay in your pouch, and the two you socketed are in your weapon when the next march starts, with their glow and their effects. **[owner, 13 Dec]: kept when the hero dies; NEW GAME (Start Anew) empties the pouch and both sockets.** |
| A rune you already own | An elite battle offers the Domain's other rune. If you own both, it gives +3 points of that Domain instead. A Lord whose rune you own still gives his points, his Sigil and a Lord win. The map shows this before you choose. |
| Changing sockets | On the map only, as today **[code]**. Spare runes wait in the pouch. |
| Weapon glow | The socketed runes still colour the sword's glow, or the staff's flame, by Domain, hilt and tip, as today. With no grades the glow has one strength. |

**Why runes are kept [owner, 7 Dec].** Their effects and the weapon glow are something you carry and see in the next
march. What follows from it (derived, to watch in tests): (1) a march has three Lords and two elite battles, so a player
who wins can own all eight runes in about two or three marches; after that, elite battles give points, and the rune chase
is over. If testers say elite battles stop mattering once every rune is owned, that is the moment to add runes after
launch, not to change this rule. (2) Battle 1 starts with two runes socketed, so the early march gets easier on the
second march; watch it in the first outside test. (3) The hero screen keeps "His runes and looks are kept".

### 4.3 The eight runes

Every rune works for both heroes and needs no skill of its Domain. The sentence is the in-game text.

| Rune | Carried by | In-game text | How it changes play | Look, in words |
|---|---|---|---|---|
| **Rune of the Still Winter** (Frost) | Hrimgar the Pale Warden | "Stand still and frost spreads from your feet: foes near you are Chilled every second. It stops when you move." | You hold ground instead of circling. Strong with Deep Chill and anything that shatters. | Thin frost creeping outward over the ground in uneven fingers; it melts back the moment you step. |
| **Rune of Breaking Ice** (Frost) | Isolde Rimeheart | "Your roll Chills the foes you pass through, and shatters those already frozen." | The roll becomes an attack. You roll into the crowd, not away from it. | A burst of ice chips at each frozen foe you pass. |
| **Rune of the First Blow** (Hex) | Ysolde of the Black Verdict | "Your first hit on any foe Curses it." | You spread hits across the crowd instead of finishing one foe. Every build can now use Hex bonuses. | A small soot mark jumps onto each foe on its first hit. |
| **Rune of the Black Draught** (Hex) | Malachar Gravecant | "Drinking a flask also Curses and staggers every foe near you." | The flask becomes a way to break out of a ring, not only a heal. You drink earlier. | Black smoke bursts low from the hero and rolls outward along the ground. |
| **Rune of the Red Pact** (Blood) | Sanguis the Tithe-Taker | "Your Sigil has no cooldown. Each use costs a quarter of your life." | Your big spell is ready whenever you have the life to spend. Life becomes the thing you manage. | A dark wine thread runs from the hero's chest into the Sigil's burst. |
| **Rune of the Open Wound** (Blood) | Brand the Reeve | "While you are below half your life, every hit you land makes the foe Bleed." | You stay hurt on purpose. Flasks are saved; healing skills become a risk as well as a help. | The blade or the staff head drips dark wine while it is active. |
| **Rune of the Marrow Crown** (Bone) | Vael Marrowcrown | "When a foe hits you, bone spikes burst around you and turn foes Brittle." | Being hit is an attack. Suits a Knight who stands in the crowd, or Bulwark and Aegis builds. | Short ivory spikes jump out of the ground in a rough crown round the hero, then sink. |
| **Rune of the Ossuary** (Bone) | Osric the Ossuary King | "Each XP shard you pick up throws a bone shard at the nearest foe." | You run through the dead to gather, instead of backing away from them. | A thin ivory needle leaves the hero for each shard gathered. |

Notes:
- The Red Pact needs a Sigil. Blood land starts on line 5 and the first Lord (line 3) always gives a Sigil **[code]**,
  so it can never be earned before you carry one (derived).
- Breaking Ice makes its own Chill, so it works without any Frost skill.
- Each rune's effect is its own; none borrows a skill's effect.

### 4.4 Seeing a rune earned, and the socket screen

**On the map, before you choose:** an elite territory carries a red "ELITE BATTLE" tag and the line "Spoils: Rune of the
Black Draught" with the rune's sentence in the tooltip. A Lord territory shows the Lord's name and "Spoils: +3 Frost ·
Rune of the Still Winter · his Sigil". **[owner, 7 Dec]: never "gives" in the game.** Other in-game words to use:
"Spoils", "Win:", "Carries:" (the captain carries the rune).

**When you win it:** the rune rises from the fallen captain or Lord as a stone in its Domain colour and flies to the
hero (the Lord's Sigil orb already does this **[code]**). On the reward screen:

```
  RUNE TAKEN · RUNE OF THE BLACK DRAUGHT
  Drinking a flask also Curses and staggers every foe near you.

  YOUR GREATSWORD            (the 3D weapon from the RUNES page)

  WHERE DOES IT GO?
  [ Hilt socket: empty ]   [ Tip socket: Rune of the Still Winter ]   [ Keep it in the pouch ]
```

- An empty socket is the lit default. Choosing a full socket shows that rune's sentence and "This rune goes to the
  pouch."
- Today the rune is socketed without asking **[code]**; the player never sees the choice. This screen is that moment.

**The RUNES page** (the existing tab and its weapon view **[code]**), with these changes:

- Each rune in the pouch and in a socket shows its name and its sentence. No grade word, no points, no flavour suffix.
- Heading "YOUR GREATSWORD" / "YOUR STAFF"; sockets labelled "HILT SOCKET" and "TIP SOCKET" (staff: "HEAD SOCKET" and
  "SHAFT SOCKET"). Hints stay: "Pick a rune, then pick a socket."
- Empty page: "No runes yet. Lords and elite battles carry them."
- In a battle or on the result screen the page is look-only, as today: "You can change runes on the map."
- No SWAP button **[owner, decision 98]**: to change the glow's order, move the runes.

---

## 5. The march

### 5.1 The map and its choices

Unchanged **[code]**: nine lines to the Pale Keep; one territory on line 1; three on lines 2, 4, 5 and 7; two Lords on
lines 3, 6 and 8; the Keep on line 9; win one territory and the line is yours; the map is dealt fresh each march.

**The choice on a three-territory line [owner]:** an elite battle that gives a rune, or a safer battle that gives less.
No battlefield rule modifiers.

- **Each march deals two elite battles:** one on line 2 or 4, one on line 5 or 7. This is exactly where today's two
  "rune territories" are dealt **[code]**, so the deal does not change; the territory becomes a harder battle
  instead of a free rune.
- The other two territories on that line are ordinary battles of other Domains. So the choice is always: **a rune, or
  3 points** of one of two Domains.
- On the other two three-territory lines the choice is between three Domains, as today.

### 5.2 Battle types and what they give

| Battle | Lines | Waves | How it ends | Spoils | Cards |
|---|---|---|---|---|---|
| **Ordinary** | 1, 2, 4, 5, 7 | 4 **[code]** | The last wave's kill count is met; the rest are wiped **[code]**. | +3 points of its Domain. | 4 |
| **Elite** | one on 2 or 4, one on 5 or 7 | 4 | **The Captain dies.** | A rune (named on the map). No points. | 4 |
| **Lord** | 3, 6, 8 | 3 (today 2 and a duel) | **The Lord dies.** | +3 points of his Domain (new) · his rune · his Sigil · one Lord win toward looks. | 3 |

**Lords cast their Sigil [owner, 13 Dec].** Each Lord casts the Sigil he carries (the one you win from him), with the
same effect and sound centred on himself, so the player sees what he is fighting for. First cast about 8 s into the fight,
then every 20 s, after a 1.2 s cast with the Sigil's charge in his hand; damage about his heavy hit. He **keeps** his old
Domain special as well (owner chose "Keep old special too"); the two never go off within 3 s of each other.
| **The Pale Keep** | 9 | as today | The Regent falls (unchanged). | The march is won. First win opens the Storm tier. | about 4 |

A Lord win gives **one** rune. Today it gives two (a graded Lord rune and a Greater march rune) **[code, derived]**;
both of those grants are deleted.

### 5.3 Elite battles and Lords: one rule for both

**The named foe joins the horde on the last wave, and the battle ends when he dies.** Elite battles and Lord battles
are the same piece of work at two sizes.

| | Elite battle | Lord battle |
|---|---|---|
| Earlier waves | The line's normal waves. Waves 2 and 3 each open with a captain and his guard (the "court" groups Lord battles already use **[code]**). | Two guard waves, as today **[code]**. |
| Last wave | Wave 4 opens with **the Captain** of that land: a named champion with a health bar, his guard round him. | Wave 3 opens with **the Lord** and his court. Banner: "<LORD'S NAME> TAKES THE FIELD". |
| The horde in the last wave | Keeps coming at about 70% of the previous wave's density. No kill count. | The same. |
| XP in the last wave | The horde gives none; the named foe's death gives the wave's whole level. | The same. |
| End | He dies. The rest crumble (the existing "fall back" effect), no XP. | The same. |
| Health, start value | 40% of what a Lord would have on that line. | Today's duel formula **[code]**, then tuned in the test. |

Why the last wave's XP sits on the named foe: the march sets a fixed XP budget per wave **[code]**. If the horde also
paid in that wave, the best play would be to keep the Captain alive and farm. This way there is nothing to farm and
no reason to stall.

Marks: captains, the Captain and Lords wear the red rank marks they already have (red is theirs). Lords are about
2.4 m tall **[owner]**, so they stand above the crowd. The health bar carries the name. No ground arrow points at them.

**The Lord test (pass or fail, before the duel is deleted) [owner: "if that test works"]:**

| Check | Pass |
|---|---|
| Can you find him? | In player-build shots with 60+ foes on screen, the owner points at the Lord at once. |
| Fight length | The Lord dies 45 to 90 s after he enters, on the bot's runs and in the owner's hands. |
| Fair deaths | The owner does not die to a Lord attack he could not see coming. |
| Frame rate | 60 fps holds with the Lord's effects over a full crowd. |
| Feel | The owner says it is better than the duel. |

If it passes: the duel director, the duel ring, the step-in, the heal to full and the horde despawn are deleted. If it
fails: Lords keep the duel and only elite battles use the new rule. The Regent's fight is not part of this test and
stays as it is.

### 5.4 The harder tier: Storm

**One harder tier after beating the Regent [owner].** The tier multipliers already exist in code (tier 2: enemy health
× 1.6, damage × 1.3) **[code]**. The owner's rule (22 Nov) is that a tier must look and play different, not only have
more health. Within Early Access scope, with no new enemy behaviour:

| | Night (today) | Storm |
|---|---|---|
| Opens | from the start | after the first Regent win with that hero |
| Enemy health and damage | today's | × 1.6 and × 1.3 (existing values, to tune) |
| Elite battles | 2 per march | **one on every three-territory line: 4 per march**. Up to 7 runes for 2 sockets, so runes are swapped more. |
| Captains | in elite and late battles | one captain's court opens the last wave of **every** ordinary battle |
| Lords | today's court | a larger court (one more captain) |
| Sky | today's | rain and a darker, more saturated sky; far lightning. Owned: Synty rain and `FX_Lightning_Background_01`. Never grey. |
| Enemy mark | none | a cold blue-white edge on enemy weapons (not red, not magenta) |
| Reward | | the hero screen shows "Storm: the Regent has fallen"; the last look (section 6) |

The tier is picked on the hero screen when a new march starts ("Difficulty": Night / Storm). Night stays open.
Not in Storm (after launch): Lords' new attacks, shield-bearers and flanking archers, a second harder tier.

---

### 5.5 Enemy weapons [owner, 7 Dec]

The owner wants enemies to carry new weapons, and some of them glowing, burning or with an effect on the weapon.
Proposal, within Early Access scope (owned art only, existing animations):

| Who | Weapon | Effect on the weapon |
|---|---|---|
| Ordinary enemies | More variety: each enemy type gets 2 or 3 weapons from the owned Synty packs that fit its existing hold (one-hand, two-hand, spear), picked at spawn. | None, so the crowd stays calm and the special ones stand out. |
| Some ordinary enemies (one type per Domain field) | A weapon in the field's Domain look: frost-rimed (Frost), soot-and-brass (Hex), wine-dark (Blood), bone (Bone). | A small owned effect on the blade or head: frost mist, a smoulder, a drip. Never red, never purple. |
| Captains and elites | A heavier weapon than their troops. | **Burning**: fire on the blade (red and fire are allowed on captains and elites by the colour rule). Reads at battle-camera distance. |
| Lords | Their own weapon, as today. | Their Domain's effect, the strongest on the field. |
| Storm tier | Same weapons. | A cold blue-white edge on every enemy weapon (section 5.4). |

Rules: weapons the right way round in the hand (20 Nov note); full-res hand close-ups before a build; the effect sits on
the weapon, not on the ground. Checked in 8.4.

---

## 6. Looks from Lords

**Decided [owner]:** armour looks come from Lord wins, are visual only, and are shown clearly when earned. Starting-look
choices are cut. One fixed weapon per hero.

- Today **[code]**: three looks after 1, 3 and 5 Lord wins, counted per hero across marches; a text line on the plate
  ("New look unlocked: <name>" / "Your staff is re-forged: <name>").
- **Shown clearly.** On the reward screen, a look row is the last and largest thing:

```
  NEW LOOK · DARK IRON
  [ the hero in his current look ]   →   [ the hero in the new look, turning slowly ]
  Looks change how you look, nothing else.

  [ Wear it now ]     [ Keep my current look ]
```

  It uses the hero figure the STATS page already renders. The new look is worn from the next battle.
- **The hero screen** lists the looks you own under each hero and lets you pick one before a march
  **[owner, decision 106]**. A locked look shows what earns it: "Defeat 5 Lords (3 so far)".
- **Milestones, proposal: 1, 5 and 12 Lord wins.** A full march is three Lord wins, so today's 1 / 3 / 5 hands out
  every look within two marches (derived). At 1 / 5 / 12 the first look still comes from the first Lord (inside the
  demo), the second in about the second full march, and the last after about four full marches. One array changes.
- The Sorcerer's looks are the same three moments: robe and staff change together.

---

## 7. Example builds, and what the player chases

### 7.1 Knight-Marshal

| Build | Skills and sides | Domains | Runes | How it plays |
|---|---|---|---|---|
| **The Frozen Line** | Rime Stomp (Deep Freeze) · Shatterblow (Avalanche) · Rime Sweep (Rime Wake) · Weapon Attack (Marshal's Cleave) · Bulwark (Second Ward) | Frost to 9 (Long Winter), Bone 3 | Still Winter + Breaking Ice | Plant your feet. The stomp and the still frost freeze the ring round you, one Shatterblow sets off a chain, the cleave clears what is left. The roll is your second shatter. |
| **The Headsman** | Marking Thrust (Deep Mark) · Dooming Blow (Death Sentence) · Headsman's Leap (Final Stroke, Chosen Head) · Grave Circle (Grave Pulse) · Weapon Attack (Sundering Blow) | Hex to 9 (Last Rite) | First Blow + Black Draught | Slow on the rank and file, fast on what matters. Mark the captain, doom him, leap on him. Elite battles and Lords are where this build earns its runes fastest. |
| **The Red Marshal** | Red Harvest (Blood Tide) · Rending Flurry (Deep Cuts, Open Artery) · War Cry (Bloodlust) · Crimson Aegis (Blood Debt) · Weapon Attack (Marshal's Cleave) | Blood to 9 (Bloodburst) | Open Wound + Red Pact | Stay hurt, stay in the middle. Everything Bleeds, Bleeding heals, the shield holds what the healing overflows, and the Sigil is paid for in life you win straight back. |
| **The Bonebreaker** | Bonebreaker (Scatter, Three at Once) · Grave Quake (Bone Garden, Impaled) · War Cry (Commanding Roar) · Headsman's Leap (Long Leap, Crater) · Weapon Attack (Marshal's Cleave, Driven Back) | Bone to 9 (Charnel Crown), Blood 3 | Marrow Crown + Ossuary | You decide where the crowd stands. Raise the bone fence, then kick, roar and cleave foes into it. The leap moves you to the next pack. |

### 7.2 Sorcerer

| Build | Spells and sides | Domains | Runes | How it plays |
|---|---|---|---|---|
| **Bolt Storm** | Staff Bolt (Forked Bolt to Bolt Storm) · Charnel Skull (Twin Skulls) · Grave Spikes (Forked Grave) · Bulwark | Bone to 9 | Ossuary + First Blow | Back away in a line and never stop casting. Skulls and spikes turn the front rank Brittle; every bolt in the fan then hits harder and splits on the kill. |
| **Winter Siege** | Hoarfrost Field (Deep Frost) · Glacier Heart (Still Heart) · Grave Circle (Planted Circle) · Staff Bolt (Grave Bolt) | Frost to 9, Hex 3 | Still Winter + Breaking Ice | Choose a spot and build it: field, orb and circle on one patch of ground. The horde has to cross it to reach you. You stand, and the standing itself Chills. |
| **Witch-hunter** | Witchmark (Plague Mark) · Witchfall (Black Sky) · Grave Circle (Grave Pulse) · Staff Bolt (Forked Bolt) | Hex to 9 | First Blow + Black Draught | Curse everything, keep moving, let the sky do the killing. Each Witchfall kill readies the next. |
| **Blood Engine** | Bloodstones (Blood Price) · Red Tide (Undertow) · Crimson Aegis (Seeping Shield) · Staff Bolt (Grave Bolt) | Blood to 9 | Open Wound + Marrow Crown | The sorcerer who walks into the crowd. Below half life the stones spin double and every hit Bleeds; being hit throws spikes; Red Tide resets the space when it goes wrong. |

The lane's proof found Witchmark doing 1.6% of damage **[brief, 1 Dec]**. Witch-hunter is a build only if Plague Mark
and Black Sky move that number; check it with the bot in the Sorcerer step.

### 7.3 What the player chases

A full march is about 40 to 45 minutes **[owner]**; early marches end sooner.

| At | What a march looks like | What the player is chasing |
|---|---|---|
| **Hour 1** | Two or three marches, most ending on lines 3 to 5. In the first one: the first fork in battle 1 or 2, the first reward screen after four minutes, the first elite battle and rune on line 2 or 4, the first Lord in the horde on line 3, his Sigil, and the first look. All of that is inside the demo's three lines. | The first finished side. The first Domain at 6. Beating the line-6 Lord. |
| **Hour 10** | About fifteen marches. The Regent has fallen once or twice. Every fork of the favourite hero has been seen, about half of the sides played. All eight runes have been held at least once. One favourite build, taken on purpose from the first card. | The Storm tier. The last look (12 Lords). The side not yet tried on the favourite skills. The second hero. A planned route: "Hex land on 2, Ysolde on 3, the elite Frost battle on 4". |
| **Hour 50** | Storm marches with both heroes. Starts are planned from the dealt map: which two Lords, which elite battles, which pair of runes. | A Storm Regent win with each of the four builds per hero. The fastest march time (the win panel already shows it). Odd pairs: Red Pact on a Sorcerer, Still Winter on a leaping Knight. |

Honest limit: this design carries a player well to about hour 20 to 30. Hour 50 leans on Storm and on two heroes.
What stretches it further is on the after-launch list (a second harder tier, hero 3, more Knight cards) and is not
pretended here.

---

## 8. What changes in code, what is deleted, what assets to check

Nothing here is done. Areas follow the file list in `build_facts.md` section 9. No file was opened for writing.

### 8.1 By area

| Area | Files (from the survey) | Change |
|---|---|---|
| Skill data | `BuildData.cs`, `SkillTracks.cs`, `Techniques.cs`, `SorcererSkills.cs` | Each skill's `Def` gets a fork: two sides, each with a name, a sentence and 3 cards (4 on main attacks). The old Mastery text and behaviour become side A. `afterMastery` tracks become side cards. Four Sorcerer spells flagged as parked. |
| The deal | `Build.cs` (`OwnedSkill`, `RollOffers17`, `View17`, `Apply`, `FillViews`, `Relevel`) | `OwnedSkill` gets `fork` (none / A / B) and which side cards are taken; `mastery`, `capstone`, `evolved` go. New gates: fork pair when shared upgrades ≥ 2 (both sides in one hand, the one case where two cards of one skill share a hand); side cards when a side is taken; last card when the three are taken. HUD pips count shared upgrades only. |
| Skill behaviour | `Techniques.cs`, `Abilities.cs`, `Skills.cs`, `Spells.cs`, `SorcererCombat*.cs` | Every `.mastery` branch becomes "side A taken". New branches for side B and for the side cards. `Abilities.cs`: Cleave only on side A; Shockwave and Verdict on side B. |
| Stats and views | `Stats.cs`, `Core/Contracts/GameContract.cs` | `CardKind.Fork` and `CardKind.Side` replace `Mastery` and `Evolution`; `CardView` gains the "Closes …" line and the pair flag; `SkillView` reports the side. |
| Effects | `KnightFx*.cs`, `KnightFxBuild.cs`, `FxPool.cs`, `SorcererFx.cs`, `SorcererSandboxBuild.cs` | Kits keyed by skill **and side**. The level tiers in `FxPool.FxKey` (`_t2`, `_t3`, `_evo`) are no longer driven by level. |
| Cards and build UI | `GMLevelUpScreen.cs`, `GMCard*.cs`, `GMPickCardArt.cs`, `GMSkillTile.cs`, `GMSkillTip.cs`, `GMSkillStats.cs`, `GMBuildRow.cs`, `GMBuildSheet.cs`, `GMPauseScreen.Pages.cs` | The fork plate above a pair; the "Closes" line; the SKILLS tab's two-sides view. |
| Reward screen | `GMMarchMap.cs` (`RewardLine`), `GMMapWords.cs`, `GMDomainBanner.cs`, `GMDomainRank.cs`, `GMDomainLedger.cs`, `GM.cs` (look messages) | New screen (3.2) in place of the one-line plate; one set of bonus sentences shared by the map, the DOMAINS page and this screen. |
| Domains | `Stats.cs`, `DomainRules.cs`, `MarchRun.cs` | T1 (Lords give points), T3 (first-trigger name), T4 (two numbers). `Campaign.cs` point total no longer adds rune points. |
| Runes | `Core/Runes/RuneBook*.cs`, `RunePouch.cs`, `GMRunesScreen*.cs`, `MarchRun.cs`, `MarchDeal.cs` | Eight rune definitions with one hook each (roll, stand still, first hit, flask, Sigil, low life, on hit taken, XP pickup). Grades, point cap, chest and tier drops go. Runes cleared at march start (the existing `keepRunes` path). The "where does it go" choice replaces silent auto-socketing. |
| March | `MarchDeal.cs`, `MarchWaves.cs`, `MarchRun.cs`, `Battle.cs` | The two rune territories become elite battles. One "named foe on the last wave" rule for elite and Lord battles; Lord battles get a third wave. Lords give one rune and points. |
| Tier | `Gear.cs` (`Tier`), `Progression.cs`, `GM.cs`, `GMHeroSelectScreen.cs` | Storm = tier 2 behind a Regent win, picked on the hero screen; four elite battles per march; rain and the weapon-edge mark. The unlock moves out of the unused gear file into the save. |
| Looks | `KnightLooks.cs`, `HeroBody.*.cs`, `GMHeroSelectScreen.cs` | Milestones 1 / 5 / 12; the look row on the reward screen; the locked-look line on the hero screen. |
| Hero flow | `GM.cs`, `GMHeroSelectScreen.cs` | The Knight no longer passes through `CreateHero`; hero-select confirm text. |
| Sorcerer | `SorcererCombat.cs`, `HeroStaff.cs`, `SorcererSkills.cs` | The three-cast main attack; the staff model and flame; 8 spells dealt. |
| Tests and tools | `AutoPilot*.cs`, `GMStep8SeamShots.cs`, `ClipCapture.cs`, `GMPauseAudit.cs`, `Sandbox/SandboxArena*.cs`, `SandboxCombat.cs`, `GMStep8LookProof.cs`, `GMUIAuditRunner.cs` | They read `mastery`, `capstone` and `evolved` **[code]** and must be moved to forks, or they stop compiling. The bot needs a "take side A / side B" plan to test both sides of each fork. |

### 8.2 Deleted

- Mastery, Capstone and Evolution as card kinds; `EvolutionDef` and its three entries (Winter's Spear with them).
- Keystones (Bloodprice, Unmoved) and the twelve legacy Form runes, with their hooks in `Skills.cs` and
  `OwnedSkill.runes`. None is dealt today **[code]**.
- Domain runes: the 12 stones, grades, `PointCap`, graded Lord drops, the march's Greater rune, chest drops from the
  march path, rune flavour-name suffixes.
- The Lord duel (`DuelDirector`, the ring, the step-in, the heal to full), only after the test in 5.3 passes.
- The Knight's Create Hero step.
- The `-oldknight` path and its old Shockwave Mastery, if nothing else needs it.
- From dealing, not from disk: Rime Lance, Withering Glyph, Blood Ray, Marrow Shards (parked).

### 8.3 Save data

- Save version 6 today **[code]**. Changed fields: per skill `mastery`, `capstone`, `evolved`, legacy `runes` → `fork`
  and side-card flags; `runePouch` and `runeSockets` now hold the new rune ids and belong to the march;
  `runeLordClaims` and `runeUnseen` go; a tier-unlocked flag per hero is added.
- **No migration.** Bump to version 7 and start fresh; old files are renamed, not deleted, as on 30 Nov
  **[owner, decision 93]**. This drops test saves' Lord wins and looks. The game is not released, so nobody loses a
  real save.

### 8.4 Owned assets to check before building

| Check | Why | When |
|---|---|---|
| **A new contact sheet of the candidate effects** named in 2.2 (about 20 prefabs), next to the 1.8 m figure, battle camera and close | The old sheets were deleted. Every side look in 2.2 is a candidate until seen. Check colour (no red, no purple on the Knight, nothing grey), no closed rings, no arrows. | First job of the Knight step |
| One prefab, one skill side: check by asset GUID across both heroes' kits | The owner's rule; the last pass that checked by name missed duplicates. | Each fork round |
| Synty pieces keep their shipped materials and colours | Owner rule (3 Dec). A Synty candidate whose shipped colour is wrong is dropped, not recoloured. | Each fork round |
| Each side B on the existing clip, in a player build | No new animation. Winter Edge, Frost Road, Bone Spray and Flying Blades send something out of an unchanged swing; it must leave on the contact frame. | Each fork round |
| All ten owned staffs in the Sorcerer's hand, with the flame | The staff direction in 2.3 is a proposal until seen. | First job of the Sorcerer step |
| The two-hand cast clip with the new staff | The heavy third cast depends on it; the first staff grip render failed on two-hand clips **[brief, 1 Dec]**. Fallback: the staff-hand clip at a slower speed. | Sorcerer step |
| Captain and champion models for elite battles | Scope: "only the ones the fork battles use". Weapons the right way round (20 Nov review note). | March step |
| A Lord in a crowd of 60+, player build | The test in 5.3. | March step |
| Rune stones and icons: the Menus kit gem model and the HUD kit's rune icons | Eight runes need eight icons that differ in shape, not only colour. | March step |
| Rain and far lightning on each arena | Storm must be darker and more saturated, never grey. | March step |
| The fork lines: 2 or 3 candidate textured strips from the owned Synty INTERFACE Dark Fantasy kit, drawn as curves under a dealt fork | Owner rule: curved, textured, never straight or flat. The owner picks from the render. | Knight step, with the first fork |
| Base skill vs side A vs side B, two-second clips at battle camera | Owner rule: the change must be obvious; shape and motion differ, not only size or tint. | Each fork round |
| Enemy weapons: owned weapon meshes per enemy hold, and the burning / Domain effects on them | Section 5.5; weapons the right way round; hand close-ups. | March step |

---

## 9. Resolutions for the conflicts found in the survey

| Conflict (survey section 10 and its UNCONFIRMED lines) | Resolution |
|---|---|
| Hub (21 Nov) says every battle starts at level 1; plan (26 Nov) and code carry levels and cards. | **Carry is the rule.** The hub line is history; note it there as replaced. |
| Plan "removed" list (18 Nov) names Dominions and runes in sockets; later decisions and code have both. | **Both stay, in the form of this doc:** Domain bonuses at 3 / 6 / 9, and two sockets holding the eight runes of section 4. Domain-point runes go. Reword the "removed" entry. |
| Decision 89 "no Lord runes for now"; code grants a Lord rune plus a Greater rune per Lord win. | **A Lord gives exactly one rune: his own.** Both old grants are deleted. Decision 89's line is replaced by the 6 Dec decision. |
| Decision 106 "no character creation"; the Knight still enters `CreateHero`. | **Remove the step.** Both heroes go from the hero screen to the map. Starting looks are cut, so the screen has nothing left to ask. |
| The RUNES page's empty hint names treasure chests; the march has none. | New text: "No runes yet. Lords and elite battles carry them." |
| `docs/EARLY_ACCESS_PLAN.md` is superseded. | Move it to `docs/superseded/`. The live documents are `docs/plan/plan.json` and this file. |
| Decision 114 says fork twists are trade-off modifiers. | Replaced by the 6 Dec decision: elite or safer battle, no battlefield rules. |
| UNCONFIRMED: the march cuts four Domains to three with no screen to choose. | **Remove the cut in the march.** It hides cards from the player without telling him, which is the kind of patch the owner rejects. Four Domains and six skill slots already force the choice. |
| UNCONFIRMED: Winter's Spear reachable. | Moot: Evolutions are deleted and Rime Lance is parked. |
| UNCONFIRMED: a rune swap control. | No button (decision 98). Order follows the sockets. |
| UNCONFIRMED: rune name suffixes ("of the Silent Watch"). | Deleted with the old runes. Each rune has one name. |
| UNCONFIRMED: the Pale Keep's card count. | Give one level per wave, as every other battle does. Check it in play. |
| Derived: a Lord win grants two runes. | Fixed by the one-rune rule above. |
| "Bonuses remain earned after points fall." | Points can no longer fall (T2); remove the note from the DOMAINS page. |

---

## 10. The owner's answers (7 Dec)

1. **Runes are kept between marches**, because of the effects and glow they carry into the next march. Section 4.2
   rewritten.
2. **The fork comes after four shared upgrades**, not two: two is too soon to know the skill. It lands in battle 2
   or 3. Section 2.1 and the pick budget rewritten.
3. **Only main attacks end in a last card.** Yes.
4. **Rime Lance, Withering Glyph, Blood Ray and Marrow Shards are parked.**
5. **The staff is a bundle of sticks today, thick and odd**: replace it with a single slim staff (render first). The
   three-cast main attack is agreed.
6. **Look milestones at 1, 5 and 12 Lord wins.** Agreed.
7. **Lords give 3 Domain points.** Agreed.
8. **Storm as written, plus enemy weapons**: new weapons on enemies, and glow, fire or an effect on some enemies'
   weapons (section 5.5, which applies to both tiers).
9. **The reward screen shows the next bonus on the ladder.** Agreed.

Also from the owner (7 Dec): fork hands show the skill's icon under the two cards with two curved, textured lines to
them (section 2.1); every fork side must change the effect so it is obvious (section 2.1, rule 2); the game never says
"pays" (section 4.4).

**After approval:** the freeze rule applies. Anything new goes to "Noticed, to sort" on the plan page and is sorted
with the three questions.
