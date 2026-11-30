# Fixed gear and rune enchantment (owner decision, 2026-11-30)

**Decided by the owner. Design only. Nothing is built yet.**

The owner (2026-11-30): "we remove items entirely. we figure out what weapon should a fighter have. 2h / 1h +
shield. we don't want to spend extra time tweaking skills per weapon or tweaking animations … i don't want to have
DROPPED items … after defeating X amount of lords you get your whole look upgraded … 3-4 sets of armor + weapons
(same weapons just different look) … 2 sockets per weapon is fine because you can combine them and you get
different looks of the glow." And: "from now on moving forward we have fixed items so inventory goes away. instead
of it we can have the rune enchantment tab".

## The rules from now on
1. **No items and no inventory.** No gear drops, no stash, no item rarities, no Temper, Salvage or Grave-iron. No
   armour or trinket stats. The Inventory screen and the INVENTORY pause tab are replaced by **RUNES**: the rune
   enchantment tab.
2. **One fixed weapon per hero.** The Knight's weapon type is chosen once, and every skill is tuned and animated
   for that weapon only. The lead and Fable recommend **1H sword + shield**, pending a sandbox check that the shield
   fits the one-handed clips. Alternative: 2H greatsword. The owner decides after seeing it.
   - Consequence: the per-weapon skill moves built in the sandbox (note 10: axe, mace and greatsword columns) won't
     ship. Only the chosen weapon's column stays.
3. **Looks are upgraded, not dropped.** 3–4 armour-and-weapon sets. Each is the same weapon type with the same
   animations, only a different look. The whole look upgrades at milestones: after defeating a set number of Lords
   (for example 1, 3 and 5, or one per tier). It's a short "re-forged" moment, purely visual: it adds no stats.
   Which sets we own is being checked (see the asset search below).
4. **Runes: Domain runes only, 2 sockets on the weapon.**
   - Frost, Hex, Blood and Bone runes, in grades, give Domain points. They reuse the existing Domain rank effects
     and the existing gear Domain cap.
   - Two sockets, freely combined. Each rune colours the weapon glow, so two runes give a mixed glow: 4 single and
     6 paired looks. The glow builds on the existing per-Domain weapon trail (`GMFxWeaponHook.DomainTrail`) and
     owned VFX.
   - Runes come only from Lords and treasure chests, with better grades in later tiers.
   - **No Lord runes for now.** The owner is unsure. The old relic effects could return later as rare skill cards.
   - The Blood glow must not read as the elite and captain red: use dark wine with an ember edge.

## Weapon decided: 2H greatsword (owner, 2026-11-30)
The owner tried sword + shield in the sandbox: "the shield is too small and the stance is not good for the shield..
the shield is to the side.. check if we have animations for the shield, if not we're going to go with the
greatsword".
- **Owned shield animation:** only 4 Kevin Iglesias clips (Attack Shield 01/02, Block Shield hit and loop). There is
  no shield idle, run, guard stance or 1H+shield combo set, and Synty Sword Combat and Base Locomotion have no
  shield clips.
- So the Knight's one weapon is the **2H greatsword**. The shield and the sword, axe and mace columns won't ship.
- Greatsword looks for the 4 sets (from the asset search): Dungeon Realms Sword_Large_03 (1.25 m) and Large_02
  (1.28 m, mute the gold), Dark Fantasy Sword_01 (1.79 m), and Dark Fortress Sword_03 (1.60 m). The existing 2H
  path holds them at 1.60 m (TwoHandGrip).

## What it saves
- Today: 42 items (32 plain, 10 relics), 6 slots and 4 rarities, so 168 item variations. About 30 stat-line kinds,
  read at 55 places in battle code. A stash of 12, Temper, Salvage, Grave-iron and two drop tables over 4 tiers.
- After: 1 weapon, about 12 runes (4 Domains × 3 grades) and 3–4 cosmetic sets.
- Also cuts all planned step 9 gear work: sets, off-hands, tomes and more stats.
- Skills, effects and animations are tuned for one weapon, not four.

## Risks and what to test first
1. **Power hole.** Battles 2–4 are tuned around 6 worn pieces. Without them, levels, skill cards and runes must
   carry the power. Measure it in the sandbox (horde mode, no gear, Domain points faked per tier) before
   retuning.
2. **The shield fit.** It must stay in the left hand through every one-handed clip and every Knight technique
   without clipping. Sandbox check first.
3. **Glow readability** in a crowd, and Blood against elite red.
4. **A name clash.** "Rune" is already an older card kind (`CardKind.Rune`). Rename one of them.
5. **Saves.** The gear save needs a migration: each owned item turns into runes of its Domain. The campaign
   save stores pre-rolled chest and Lord item keys, so it needs a new version that rolls runes instead.

## Work this changes
- The 8A Inventory becomes the RUNES tab: the weapon, 2 sockets and the rune pouch. The tiles, tooltips, colours and
  background art are reused.
- The planned pause tabs become SKILLS / STATS / DOMAINS / RUNES.
- Lord rewards: the "first win on each tier" reward becomes a rune and counts toward the next look upgrade.

## Status
- Written 2026-11-30.
- In progress:
  - the sword and shield shown on the Knight in the sandbox;
  - an asset search for 3–4 owned armour-and-weapon sets.
- Not started: everything else.
