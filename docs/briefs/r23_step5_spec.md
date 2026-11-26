# Step 5 build spec (Fable, 2026-11-22)

Build-ready design for the owner's picks. Lanes: **Core** (rules, numbers), **World** (battlefields), **VFX**
(enrage, tier looks), **UI** (pickers, warnings, province cards). Every number is a **starting value to tune**.
Words: battle = one fight in one province; land = one campaign; tier = difficulty. The word "Host" never appears in
text the player reads (see Flags). Land 3 (Crownbarrow) and mixed-faction battles are after Early Access.

## 0. Enrage glow: render first, owner picks

Taken: blue, ice blue, violet, red (Blood and the elite warning), orange (Ash, Iron effects, rifts), bone white,
sickly green (graves). Candidates, all HDR at about 2.5 intensity:

| | Colour | Nearest taken colour |
|---|---|---|
| A (my pick) | **Spectral teal** (0.05, 1.0, 0.72) | Ice blue and grave green; sits between them, bluer than any green in the game |
| B | **Witchfire magenta** (1.0, 0.15, 0.62) | Hex violet and Blood red; pinker than both |
| C | **Sulphur yellow** (1.0, 0.92, 0.15) | Rift amber #FFB868; check it on Thralls beside a rift |

VFX: one render sheet in the player build: each colour on an armoured skeleton and on a Thrall, enraged, standing
beside a grave tell, a rift, a red-glowing captain, and a Frost and a Hex effect. Night and Storm sky. Nothing else
in section 2 or 5 ships until the owner picks.

## 1. Tiers and lands (Core, UI)

- **2 lands x 3 tiers.** Tiers are named by their sky: **Night, Storm, Eclipse.** No tier numbers in game text.
- Killing a land's boss on your highest tier unlocks the next tier. The first boss kill also unlocks the Emberfells.
  Any unlocked land can be started on any unlocked tier. Nothing is ever forced to be replayed.
- Starting a land resets Domain points from provinces. Gear, Sigils, characters and tiers stay.
- **Split `Gear.Tier` into two values:** enemy tier (health, damage) and loot tier (rarity odds). Night = loot
  tier 1, Storm = 2, Eclipse = 3, using today's odds tables. Loot tier 4 is used only by Wagers and the Eclipse
  boss. Enemy tier: Night x1 / x1, Storm x1.6 health / x1.3 damage, Eclipse x2.4 / x1.6 (if today's scaling is
  close, keep today's).
- **Sigils:** the 5 that exist, from Lords. A Lord whose Sigil you own drops one gear piece one rarity step up.
  Text: "You already carry this Sigil. The Lord drops better gear instead."
- UI: tier picker on the land screen, labelled "Choose the sky". Storm: "Enemies carry shields and better arms.
  Better gear drops." Eclipse: "Enemies fight in formation. The best gear drops."

**Accept:** land screen with both lands and the three skies; a Storm gear drop next to a Night one.

## 2. March: The Pursuit (Core, VFX, UI)

- Switch March back on. Road 220 m, rune walls at 55, 110 and 165 m, each a 40-strong ambush that opens at 34
  dead. Site at 220 m: captain and necromancer (Cinder: Ember Captain and Ash Witch). Lord province: the Lord
  stands in for the captain and the duel is at the site. Treasure province: the vault is behind the site guards.
- **XP comes only from enemies ahead:** ambush waves, the three walls, the site guards. Fixed budget: a full clear
  ends at level 14, a rush through the walls only at about level 10. **The dead raised at the site give no XP.**
- Enemies ahead get stronger with distance, not time. Remove the 20-seconds-standing rule.
- **The pursuit:** from 0:30, enemies of the province's faction spawn 28 m behind the hero, off screen. No XP, no
  loot. 4 alive at 0:30, then +3 every 30 s (about 12 at 2:00, 24 at 4:00, cap 36). Speed 0.9 of the hero's:
  moving outruns them, stopping does not.
- **Enrage at 6:00:** pursuit speed 1.15 of the hero's, damage x1.5, +6 every 30 s, cap 60. From 8:00 damage
  grows x1.25 every 30 s. Ends only at the site or in death.
- **Look:** pursuers carry a faint ground wisp in the enrage colour (30%) from the start, so "this colour gives
  nothing" is learned early. Enraged: full glow on weapon and body rim. Red stays for elites.
- **Text.** At 5:00, small: "The dead are gathering behind you." / "The demons are gathering behind you." At 6:00,
  banner: "THE DEAD CLOSE IN!" / "THE DEMONS CLOSE IN!" Province card: "March: fight up the road to the site. XP
  comes only from what stands ahead. What follows you gives nothing."
- UI: a slim road bar with the three walls and the site. No clock.
- Storm: pursuit starts at 0:20 and one in four is a Runner. Assets: existing road scenes and enemies; All In 1
  VFX and Synty Particle FX for the wisp and glow.

**Accept:** minute 1 (ambush, wisp-marked pursuers behind), minute 3 (fight on two sides at a rune wall), 6:00
(banner, enraged pursuit beside a red captain: two clearly different glows), the site, a Cinder March with its
warning.

## 3. Arena: The Gauntlet (Core, World, UI)

**Rules.** No timer. 20 waves; a wave ends when it is dead; the next comes 5 s later, or 45 s after the last one
started, whichever is first. Start at level 1 with the opening hand. **No card during a wave.** Levels earned are
paid in the break, one picker after another; the picker pauses as today; **the 5 s starts after the last pick.**
XP: waves 1 to 5 give one level each; after that about two levels per three waves; level 15 or 16 at wave 20.
Province card: "Arena: 20 waves, no clock. Cards are dealt between waves." HUD: "Wave 7 of 20".

**Waves, Pale Court** (Cinder in brackets; counts to tune)

| # | Wave | # | Wave |
|---|---|---|---|
| 1 | 30 skeletons, one stair (Thralls) | 11 | Necromancer + 30 skeletons he raises again (Ash Witch) |
| 2 | 16 Runners, two stairs | 12 | Pincer: 25 + 25 from opposite stairs |
| 3 | 12 Archers on the far side (Hurlers) | 13 | 14 Runners with 10 armoured |
| 4 | 20 armoured in a line (Fiends) | 14 | 4 Brutes in pairs |
| 5 | **Test:** Brute + 40 skeletons | 15 | **Test:** the Warden + 8 guards (Cinder Warden) |
| 6 | 8 Wraiths, all four stairs (Gargoyles) | 16-18 | Three waves of 25, 2 s apart, no break |
| 7 | 12 Runners + 8 Archers | 19 | One elite alone: a quiet wave |
| 8 | Behemoth + 15 skeletons (Fiend pack) | 20 | **The Champion** + 30 mixed (the Tyrant) |
| 9 | 35 + 35 skeletons, two stairs | | |
| 10 | **Test:** Bone Captain + 10 armoured, Archers on two stairs (Ember Captain) | | |

**Wagers.** After waves 5, 10 and 15, before the cards, a picker labelled "Wager": two curses drawn from the
list, and "No wager". At most three. Rarity stops at Ancient. Dying loses the wagered loot.

| Curse text | Value |
|---|---|
| "Enemies move faster until the Arena ends. The Champion drops one more gear piece." | +20% |
| "Enemies hit harder until the Arena ends. The Champion's gear is one rarity better." | +25% |
| "You heal half as much until the Arena ends. The Champion's gear is one rarity better." | 50% |
| "Every wave brings one more elite. The Champion drops one more gear piece." | +1 |
| "Your next three card picks show two cards, not three. The Champion drops one more gear piece." | 3 picks |

**Reward:** the province's Domain points, the Champion's piece (one step up, as today), wager loot.

**Courtyard (World).** A raised terrace 45 m across, open sky. Edge: a drop with a knee-high broken parapet and
an unseen barrier. Four stairs 8 m wide. Graves or rifts in the paving. Because the camera turns freely: **inside
the fight area nothing is taller than 1 m; outside it, a piece may be no taller than its distance from the edge,
up to 15 m out; beyond 15 m any height.** Harrowmark: **Keep Terrace**, moonlit (Dark Fortress, Dungeon Realms).
Emberfells: **Forge Terrace**, lava light from below (Dark Fortress, Dwarf Dungeon).

**Accept:** waves 1, 10 and 20 in the high view; one third-person shot facing each of the four sides with no
geometry between camera and hero; a break with two cards queued; the Wager picker; a Cinder Arena.

## 4. Province mix, battlefields and variety (Core, World)

Kinds stay 5 Lord, 6 Elite, 7 Treasure per land.

| | Hold | March | Arena |
|---|---|---|---|
| Harrowmark | 9: 3 Lord, 3 Elite, 3 Treasure | 6: 2 Lord, 4 Treasure | 3: Elite |
| The Emberfells | 8: 3 Lord, 3 Elite, 2 Treasure | 7: 2 Lord, 5 Treasure | 3: Elite |

Arenas sit about one third in, two thirds in, and next to the boss. The first three provinces from home are two
Holds and a March. The province card names the type and kind.

| Land | Hold on | March on | Arena, boss |
|---|---|---|---|
| Harrowmark (7) | Cold Harrow; **Gallows Heath** (new 70 x 70 m field, Dark Fantasy, Swamp Marshland); Vesper Abbey as a circle | Blackfen, Cinderwick, Rimewatch | **Keep Terrace** (new); the boss uses it with a dais added |
| Emberfells (7) | **Slagfields** (new field, Dwarf Dungeon, Dark Fortress); Cold Harrow re-dressed as Ashen Graves; Blackfen re-dressed as Tarfen | **The Kiln Road** (new 220 m road); Cinderwick and Rimewatch re-dressed | **Forge Terrace** (new); the boss uses it with vents and anvils |

5 new scenes, 4 re-dresses. A re-dress changes light, ground material and at least a third of the props; it must
stay saturated, never grey. **Cheap variety:** a March can run either way along its road; a Hold field has three
start corners; both are seeded by province.

**Accept:** each new scene and each re-dress beside its original, in the player build; the same road walked both
ways.

## 5. Tiers: kit, sky, behaviours (Core, VFX, World)

**No body glow for tiers.** Tier is read from kit and sky.

- **Sky.** Night: as today. Storm: deep blue-teal night, lightning, wet ground (indigo if enrage colour A is
  picked). Eclipse: black sun with a gold rim, long hard shadows. Saturated in all three.
- **The tier must read from the high camera too (owner, 2026-11-22: "fully zoomed out we don't see the sky").**
  At pitch 50 the screen is ground, so each tier also changes what lies on and falls onto the ground:
  - Storm: rain streaks falling through the view, wet glossy ground with puddles, lightning flashes that light the
    whole field for a moment, cold blue-teal light.
  - Eclipse: low gold-rimmed light with long hard shadows across the field, slow ash falling, faint gold cracks
    in the ground.
  - Particles must stay cheap (110 alive held about 59 fps in round 22). None of it may use red or the enrage
    colour. **Accept:** the same Hold on Night, Storm and Eclipse in the fully zoomed-out view, side by side, and
    each tier must be told apart without the sky in frame.
- **Kit.** Enemies are whole Synty prefabs, so each enemy gets one prefab per tier, and a tier must change the
  **silhouette** (shield, helm, bigger weapon), never just a tint. Pale Court: Night uses the lightest
  FantasySkeletons presets, Storm 03 to 05 with a shield prop in the off hand, Eclipse the heaviest preset with
  polearms and captain banners. Cinder: the same ladder from the owned demon prefabs. One small kit step is
  allowed: attaching a Synty weapon, shield or banner prop to a hand.

| Family | Storm | Eclipse |
|---|---|---|
| Skeletons, Thralls | One in four carries a shield: hits from the front 120 degrees do 30%; area and back hits do full; a heavy hit drops the guard 2 s. Slain Thralls burst: 1.5 m, 0.6 s tell | Ranks of 6 with polearms, reach 3.5 m, advance at a walk |
| Runners | Roll 3 m aside from one attack, 6 s cooldown | Come in pairs from two sides |
| Archers, Hurlers | Three or more fire together down a marked lane 2 m x 14 m, 1 s tell. Hurler fire stays 4 s, 2.5 m | Hold fire until a captain signals, then all at once |
| Captains | Every 12 s a shout (0.8 s tell): enemies within 8 m move 30% faster for 5 s | Banner: enemies within 8 m do not stagger |
| Necromancer, Ash Witch | Wards one ally for 6 s (absorbs half its health); a line shows who; kill the caster to end it | Raises the fallen as armoured dead |
| Lords | One new attack: a slam that sends a 12 m line, 1 s tell | A three-swing chain with a lunge; a last stand at 15% health |

Tells and wards use the faction's own colour (grave green, rift orange). Animation: Kevin Iglesias shield,
polearm, spellcasting and 2H sets.

**Province modifiers** (Storm one, Eclipse two; seeded; shown on the province card): "The slain rise once more."
"Shrines wake late." (2:30 and 5:15) "Two Wardens walk this field." "Slain enemies leave fire." "Captains come in
pairs." "The Reliquary has twice the guard."

**Accept:** the same Hold at minute 1 on Night, Storm and Eclipse side by side; one shot per behaviour with its
tell visible; a province card with a modifier.

## 6. Bosses: the boss and his court (Core, World, VFX)

A boss province is one full battle, about 6 to 7 minutes, on the land's terrace. No separate duel. Court enemies
give XP up to a fixed budget (level 13 at the final fight); any court enemy after that carries the pursuit wisp and
gives nothing. Reward as today: a relic and a choice of 3 gear pieces.

**Harrowmark: the Colossus** (scale 1.6, great sword and a casting hand; 2H and spellcasting sets). Health 2.4
times a Lord's.
- He sits warded on a dais at the terrace edge. Three **Oath-bearers** (Bone Captain class, banner on the back)
  stand in the yard, warded until their turn: 0:45, 2:30, 4:15. The court rises from graves throughout.
- When a banner falls he steps down and duels for 30 s (sweep, an 8 m lunge, a 6 m ring of grave runes with a
  1.2 s tell), losing at most 20% of his health, then returns. After the third banner the ward breaks for good.
- Storm: the Oath-bearers are three Lords with their Storm attack. Eclipse: he rises once at 25% health, faster,
  his sword burning in the enrage colour.
- Text: "Break the three banners." then "The Colossus stands alone."

**The Emberfells: the Furnace King** (demon lord prefab, scale 1.7, glaive; polearm and spellcasting sets). Boss
province: The Great Kiln.
- The floor has 6 vent lanes, 2 m wide: 1.5 s tell, 3 s burn; two lanes at a time, later three, then four. Thralls
  come from rifts.
- Until 1:30 he works the centre forge and only the vents fight you. Then he walks the floor at half hero speed
  and cannot be staggered. He throws the glaive 20 m down a lane and calls it back.
- At 75%, 50% and 25% health he goes to one of the edge anvils to mend: 8 s, +10% health. Each anvil has 6 Fiends
  and a captain; if they are dead when he arrives, the anvil breaks and he is staggered 4 s.
- Storm: two glaives thrown crosswise; vents burn 5 s. Eclipse: a last stand as above.
- Text: "Kill the anvil guards before he mends." then "The Furnace King stands alone."

Effects: Hovl Sword Slashes and our Sigil effects. **Kevin Giant is not needed.**

**Accept:** each boss at minute 1, 3 and 6; a duel shot in third person; the mend with its guards; the Storm
version of each.

## 7. The Emberfells (Core, UI)

- 20 provinces in a long valley: home at the mouth, The Great Kiln at the head. A low road of 12 Cinder provinces
  and a high road of 6 Pale Court provinces, joined at three crossings.
- **Land rule: Garrisons.** A province that borders a living Lord of its own faction has a captain and 8 escorts
  added: in a Hold at 2:30, in a March at the second wall, in an Arena in wave 10. Kill the Lord and they are gone.
  Province card: "Garrisoned: a captain and his guard fight here until the Lord next door is dead." The campaign
  screen shows a garrison mark on those provinces and a line from each to its Lord.
- Opens on Storm the first time; also playable on Night.

**Accept:** the campaign screen with garrison marks before and after a Lord dies; a garrisoned Hold at 2:30.

## 8. Bring three Domains (Core, UI)

- When the battle's pool (your Domains with points, plus the province's) holds four or more, the province card
  shows a row labelled "Domains for this battle": pick three. Iron is then a choice like the others. Cards and the
  opening hand come only from the three.
- It remembers the last choice; if one is missing it fills with your highest. Unchanged means no extra click.
- With fewer than four, no row and today's rule.

**Accept:** the province card with and without the row; a late battle's level-up cards showing only the three.

## 9. Conquest map, the reveal and the main menu (owner, 2026-11-22; Fable to detail before round 3)

- **The conquest map must show where you are.** Each land has its own look on the map (shape, ground, colour), and
  the tier changes it too: Storm rain and lightning over the table, Eclipse gold-rimmed shadows and ash. It must be
  clear at a glance that this is a harder, new map.
- **The reveal.** Beating a land's boss plays a short animation on the conquest map that reveals the next land
  (and the new tier). Owned effects only; it ends on the new land, ready to play.
- **Main menu.** It needs more work; the owner doesn't know what yet. Fable shows 2 or 3 directions as renders for
  the owner to pick from. No building until then.

**Accept:** the map on each land and tier side by side; the reveal as a clip in the player build; the menu renders.

## Build rounds (each ends in a player build the owner can play; mirror to Build_previous first)

| Round | Contents | The owner plays |
|---|---|---|
| 1 | Enrage render sheet (section 0). March with the Pursuit on today's roads; road bar; type and kind on province cards. The owner's two fixes: slash effects too high in close third person; the mouse turns the camera when fully zoomed out (Q/E stays) | Harrowmark's 6 Marches |
| 2 | Keep Terrace; the Gauntlet for both factions; cards in breaks; Wagers | Harrowmark's 3 Arenas |
| 3 | Gallows Heath; start corners and road direction; bring three Domains; loot tier split; the Colossus and his court; the boss reveal on the conquest map | All of Harrowmark on Night, home to boss |
| 4 | Storm: sky, ground and weather, kit, behaviours, modifiers, Lords' new attack, tier unlock and picker, the Storm conquest map | Harrowmark on Storm |
| 5 | The Emberfells: layout, Garrisons, 3 new scenes, 4 re-dresses, the Furnace King | The second land |
| 6 | Eclipse: sky, kit, formations, two modifiers, last stands | Both lands on Eclipse |

## Flags and open points

1. **"Host" is in the faction's name.** If "Cinder Host" is shown anywhere in game, it needs a new name from the
   owner. This spec only says "demons" in player text.
2. **Boss name.** I kept "the Colossus" because it is in the game; "The Pale Regent" was my pass 1 name. Owner's
   call; nothing else depends on it.
3. **No new Sigils in land 2:** Lords there pay better gear once you own theirs. Five new Sigils would be a
   separate step.
4. **Cinder Lords.** The Emberfells needs 3 Cinder Lord provinces; I assumed the Tyrant is the Cinder champion and
   that Cinder Lords exist or reuse him with different arms. Lead to confirm.
5. **Cinder stand-ins in the wave table** (Fiend for armoured, Gargoyle for Wraith) are assumed from names.
6. **Gear points can put four Domains in the pool early** in a new land, so the Domain row may show from the first
   battle. I think that is fine.
7. **Demon prefabs per tier** must be listed by the lead from the owned packs before round 4; if there are not
   three clear steps, Cinder kit uses weapon and armour props.
8. Files opened: the pass 1 brief, the context pack, the facts file. Nothing else.

## Owner decision, 2026-11-23: enemies in the wave table
- **Now (not started):** Fable rewrites the Arena wave table using only enemies the game has (dead: skeletons,
  runners, archers, armoured look, necromancer, Bone Captain, Warden, Champion; demons: Thralls, Gargoyle, Fiend,
  Witch, Captain, Tyrant). No Behemoth, Wraith or Brute names without a model.
- **Round 4:** the tier-kit work also dresses the stand-ins (scaled brute, armoured skeleton) with owned weapons,
  armour and Sidekick parts so they read as their own enemies.

## Owner decision, 2026-11-23: the Emberfells moves to step 6
- Step 5 build round 5 (the Emberfells: layout, Garrisons, 3 new scenes, 4 re-dresses, the Furnace King) moves to
  **step 6**. Step 5 is now rounds 1-4 and 6: Harrowmark only, on Night, Storm and Eclipse.
- Round 6 (Eclipse) plays on Harrowmark only. The boss reveal in step 5 reveals the next tier; the reveal that opens
  the Emberfells comes with it in step 6. Lands x tiers design (section 1) is unchanged.
