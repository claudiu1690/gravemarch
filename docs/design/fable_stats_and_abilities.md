# Gravemarch: stats and always-on abilities

_2026-11-18. Written by the Fable creative-direction agent for the owner. Nothing here is built. All numbers and new names are proposals to test. Skill names, cooldowns and evolution names were read from `Assets/Gravemarch/Core/Scripts/BuildData.cs`. Web sources searched 2026-11-18._

## The short version

- **Stats: yes.** But not as plain "+8% damage" level-up cards. Stats belong to Domains. In a run they come as **Relics** from your two Domains. Between runs they come as **Tithes** from the provinces you hold. The lords are the source of everything.
- **Abilities:** all ten become always-on, each with a different trigger (every third swing, when you are hit, every N kills, at the cursor, on a roll), so the screen does not just pulse on timers.
- **Keys:** move, aim, roll, and the Lord's Sigil. The old ultimate goes.
- **Two Domains per run:** one comes with the character, the other you pick on the map before the march.

---

## 1. Stats

### Do we want them? Yes

Without stats, level-ups only add or level skills, and with four skills per run that is about 20 picks with little choice in them. Stats are also how "overpowered" is felt outside the skills: faster swings, bigger areas, more life.

### Would that copy Halls of Torment?

Partly, if we did it their way. The facts:

- In **Halls of Torment**, a level-up offers a random *trait* that changes your stats. Abilities are a separate track ([Prima Games](https://primagames.com/gaming/how-to-get-your-characters-to-level-100-in-halls-of-torment), search summary). Its store page lists "1000+ traits" and 25 blessings bought with gold (checked 2026-11-16, concepts v3 §1).
- In **Vampire Survivors**, stats come from passive items, and each evolution needs a maxed weapon plus its matching passive plus a chest (Vampire Survivors wiki, concepts v3 §1).
- **Brotato** has 241 items in 4 tiers (Brotato wiki, concepts v3 §1). That most are stat changes is the coordinator's statement; I did not check it.

So the coordinator is right that stats are a genre staple. But "level up, pick a stat trait" is exactly the Halls of Torment loop, and I would not do that one.

### My pick: Domain stats, Relics in the run, Tithes on the map

**Ten stats, two per Domain** (names are proposals):

| Domain | Stat | What it does |
|---|---|---|
| Iron | **Might** | Damage of everything you do |
| Iron | **Guard** | Less damage taken |
| Frost | **Reach** | Size of every area, arc and ring |
| Frost | **Stillness** | Chill, Curse, Bleed and Brittle last longer |
| Hex | **Malice** | Damage against foes that carry any status |
| Hex | **Fortune** | More XP and gold, better chests |
| Blood | **Vigour** | More life, and life back on kills |
| Blood | **Frenzy** | Attack and movement speed |
| Bone | **Edge** | Critical hits |
| Bone | **Multitude** | One more shard, lance, bolt or spike |

**In the run: Relics.** A Relic is a passive item that raises one stat, with 5 levels. You hold 4. The cards only offer Relics from **your two Domains**, so a run shows 4 of the 10 stats. Each Relic is also the key to one evolution.

**Between runs: Tithes.** Every province you hold pays a small, permanent bonus to one stat of its lord's Domain. Gold raises a province's Tithe by ranks. The permanent upgrade shop is the conquest map, not a list.

**Items** (the lead's item slots) stay as planned and are where odd, rule-bending bonuses live. Not redesigned here.

### What makes it ours

1. **Stats belong to Domains.** Your pair decides which stats exist this run. An Iron and Bone run cannot stack attack speed; a Blood run can. In Halls of Torment and Vampire Survivors every stat is available to everyone.
2. **Everything comes from a lord.** Killing a lord gives three things: his Sigil, his Domain as a choice for your second Domain, and his province's Tithe. The order you conquer in decides what you can build next. That is the Lords of the Harrowmark hook doing the work of the upgrade shop.
3. **No filler cards.** Every card is an ability or a Relic that feeds an evolution.

> [!note] Inference
> The frame (passives plus evolutions) is the Vampire Survivors one, and I would say so openly. The ownership is in where things come from, not in the card format.

### Where I disagree with the coordinator's suggestion

"Each lord killed gives a stat choice for the run" does not fit the test as built. The lord dies at the end of the stage, so a bonus "for the run" has no run left to matter in. Either a run crosses several provinces, or the lord's stat is permanent. I chose permanent (the Tithe).

**Guard rail:** keep Tithes small (proposal: +3% per rank, 5 ranks). Jotunnslayer was criticised for heavy numeric meta that made early runs weak and later runs samey ([[Jotunnslayer Hordes of Hel]]).

---

## 2. Always-on abilities

The sword is the main attack: it swings on its own toward the cursor. Each ability has **5 levels**. An evolution needs the ability at level 5 plus its Relic at any level, and then appears as a gold card.

| Ability | What it does on its own | Rhythm | Levelling | Evolution (Relic needed) |
|---|---|---|---|---|
| **Marshal's Cleave** (Iron) | Every 3rd sword swing is a wide cleave that staggers and throws foes back | Tied to the combo, about every 2 s | Wider arc; a shockwave from level 3; every 2nd swing at level 5 | **Sundering Verdict**: three shockwaves roll 10 m ahead (Might) |
| **Bulwark** (Iron) | A ward soaks one hit, then breaks in an iron burst around you | Fires when you are hit; recharges in 8 s | Faster recharge; bigger burst; 2 charges at level 4 | **The Wall**: every blow you take bursts, once a second (Guard) |
| **Rime Lance** (Frost) | An ice lance flies at the cursor, pierces 3 and Chills | Every 2.5 s | More pierce; a second lance at level 3; faster | **Winter's Spear**: the lance ends in a nova that freezes all nearby (Stillness) |
| **Hoarfrost Field** (Frost) | A patch of frost settles under the cursor for 4 s, hurting and Chilling | Every 6 s | Larger; lasts longer; near-permanent at level 5 | **Long Winter**: foes that die frozen leave their own frost patch (Reach) |
| **Witchmark** (Hex) | A seeking bolt Curses a foe near the cursor. When a Cursed foe dies, the Curse jumps to a neighbour | Every 3 s, then chains by itself | Jumps to 2, then 3; stronger Curse | **Witching Hour**: every jump also explodes (Malice) |
| **Grave Circle** (Hex) | A ring of grave-light stays at your feet and Curses whatever stands in it | Always on; hurts twice a second | Wider; stronger; an outward pulse every 5 s at level 4 | **The Open Grave**: foes that die inside leave a small circle behind (Fortune) |
| **Red Harvest** (Blood) | After every 12 kills the hero spins: everything around Bleeds, each foe hit heals you | Driven by kills, so it speeds up as the horde grows | 12 kills down to 6; wider; more healing | **Crimson Wheel**: the spin stays as a wheel of blades for 3 s (Frenzy) |
| **Crimson Aegis** (Blood) | Healing above full life fills a blood shield. When full, it bursts and makes foes Bleed | Fill and burst: about 10 s early, 3 s late | Bigger shield; wider burst | **Red Tide**: the burst also pulls in all XP nearby and heals (Vigour) |
| **Grave Spikes** (Bone) | Bone spikes erupt in a line toward the cursor, staggering and making foes Brittle. Every roll also leaves a line | Every 5 s, plus each roll | Longer; wider; two lines in a V at level 5 | **Ossuary Road**: spikes stand for 3 s as a wall (Edge) |
| **Marrow Shards** (Bone) | A bone shard flies at the nearest foe on any side, making it Brittle | Every second | 1 shard up to a fan of 5 | **Ossuary**: Brittle foes fling shards when they die (Multitude) |

Notes:

- "Sundering Verdict" and "Winter's Spear" already exist in the code. "The Wall", "Long Winter" and "Ossuary" reuse names from the old Dominions list. "Crimson Wheel" comes from the first rune test. The rest are new.
- Marrow Shards and Bulwark deliberately ignore the cursor: they cover your back.
- Hoarfrost Field and Rime Lance are the two that reward good aim.
- The old kill-charged ultimate lives on inside Red Harvest's kill counter.

### An honest limit

With 10 abilities and 2 Domains per run, every run of a pair ends with the same four abilities. Variety then comes only from the 10 pairs, the Relics and the order. For Early Access the game needs about 4 abilities per Domain (20), with 4 ability slots, so that you choose 4 of 8. Concepts v3 already named 24 as the fallback count.

---

## 3. The manual keys

| Key | Action |
|---|---|
| WASD | Move |
| Mouse | Aim |
| Space | Roll |
| R or right mouse | The Lord's Sigil (28 s cooldown, as built) |
| Mouse wheel | Zoom |

- **The old ultimate (V) goes.** Two big buttons blur each other, and the Sigil is the hook's reward, so it must be the only one.
- **Before the first lord dies you have no Sigil.** That makes the first kill a real moment in hour 1.
- **Later you own several Sigils and take one into a run.** One slot only. Choosing it is part of the map decision, because each lord is weak to another's Sigil.
- Flasks are not decided here.

---

## 4. Cast animations without interrupting the hero

The rule: **nothing automatic ever stops the legs.**

| What fires | What the hero's body does |
|---|---|
| Sword combo, Marshal's Cleave | The Kevin combo as it is. The cleave is the existing finisher swing |
| Red Harvest | A short full-body spin, done on the move, never rooted |
| Rime Lance, Hoarfrost Field, Witchmark | A quick off-hand flick with the Sigil flash at the hand. Upper body only, at most one gesture every 1.5 s; casts in between just fire from the hand flash |
| Bulwark, Grave Circle, Crimson Aegis, Marrow Shards, Grave Spikes | No animation. They come from Sigil glyphs at the feet or around the body |
| The Lord's Sigil | The full two-handed cast. You pressed it, so the pause is your choice |

> [!note] Inference
> This keeps the long two-handed and off-hand casts you approved, but saves the big ones for the pressed Sigil and for the first time an evolution fires.

---

## 5. The level-up card offer

- **1 of 3**, drawn only from your two Domains.
- **Slots:** 4 abilities, 4 Relics.
- **Every offer holds at least one ability card and one Relic card.** Never three of a kind.
- **Card types:** a new ability; an ability level; a new Relic; a Relic level; an evolution (gold, shown as soon as its recipe is met, and always offered).
- **On each card:** Domain colour frame, icon, name, one plain sentence, "New" or "Level 2 to 3", and a footer naming the other half of the evolution with a tick if you hold it. Example footer on Marshal's Cleave: "Evolves with Whetstone (Might) ✓".
- **Chests** from elites give 1 to 3 free levels on things you already hold, with the show.
- One reroll and one banish per run, unlocked through quests.

Example offer at level 4, Iron and Bone run:

| Card 1 | Card 2 | Card 3 |
|---|---|---|
| **Marrow Shards**, New (Bone). A shard flies at the nearest foe every second. Evolves with Multitude ✗ | **Whetstone**, level 1 to 2 (Iron Relic). +Might. Evolves Marshal's Cleave ✓ | **Bulwark**, level 1 to 2 (Iron). The ward recharges faster. Evolves with Guard ✗ |

**Two Domains: who chooses?** The character brings one (the Knight-Marshal is Iron). You pick the second on the map before the march, from the Domains whose lords you have killed. The province does not set your Domains; it sets the enemy's, and so which choice is clever.

---

## 6. Builds at full power

| Build | Domains | How it plays |
|---|---|---|
| **The Anvil** | Iron + Bone | Stand your ground. Sundering Verdict and The Wall answer every blow; spikes and shards make everything Brittle. Might, Guard, Edge. |
| **The Butcher's Wheel** | Iron + Blood | Frenzy speeds the sword, so the cleave comes faster and kills trigger Crimson Wheel almost without pause. You live at the centre of the horde and heal there. |
| **Red Winter** | Frost + Blood | Freeze the pack with fields and lances, then spin through it. Long Winter spreads frost from every death; Red Tide pulls the XP in. |
| **The Witching Tide** | Hex + Bone | Shards make foes Brittle, Witchmark Curses them, and every death passes the Curse and flings more shards. One kill becomes fifty. |
| **Gravefrost Warden** | Frost + Hex | You paint the ground. Frost at the cursor, the Grave Circle on you, Reach and Stillness making both vast. Little reaches you. |
| **The Glass Reliquary** | Bone + Frost | Edge and Multitude: fans of lances and shards that crit on frozen, Brittle foes. Huge damage, little defence. |

---

## 7. The chase, in brief

| Hour | What you chase |
|---|---|
| 1 | Kill the first lord. Own your first Sigil. Open a second Domain. Your first evolution and first Tithe. |
| 10 | Four lords down. Four Domains open, so six pairs to try. Six of ten evolutions seen. A worked-out conquest order. Three characters. |
| 50 | All eight lords and Sigils. All ten pairs and evolutions. The first **Oaths**: one combined evolution per Domain pair, ten in all. Lords' harder forms. Rarer items. |
| 100 | Every lord on the deepest Night with every character. All ten Oaths. Tithes at their cap. Endless mode. The full codex. |

> [!note] Inference
> Ten abilities will not carry 100 hours. The table assumes the 20-ability Early Access target and the Oaths as later content.

---

## 8. Questions for the owner

1. **Second Domain:** the character brings one Domain and you pick the other on the map before the march. Agreed?
2. **Keys:** the old ultimate is removed, and the Lord's Sigil is the only spell you press. Agreed?
3. **Stage length:** a full build is about 40 picks, and the 3:30 test gives about 6. How long should a real stage run before the lord arrives? My proposal is 12 to 15 minutes.

---

## Sources

- [Prima Games, Halls of Torment levelling guide](https://primagames.com/gaming/how-to-get-your-characters-to-level-100-in-halls-of-torment): level-ups offer random stat traits; abilities and their upgrades are a separate track (search summary, 2026-11-18; partly from the Early Access period).
- `raw/web/synty-themes-2026-11-16/concepts-v3-build-depth.md` §1 (Game-development-wiki): counts for Halls of Torment, Vampire Survivors and Brotato; the Vampire Survivors evolution rule.
- `wiki/sources/Jotunnslayer Hordes of Hel.md`: criticism of heavy numeric meta.
- `E:/Projects/Gravemarch/Assets/Gravemarch/Core/Scripts/BuildData.cs` and `Hero.cs`: the 10 skills, the 2 existing evolutions, the Sigil's 28 s cooldown, the existing ultimate.
- Not checked: how Halls of Torment's ability scrolls work in detail; the share of Brotato items that are stat changes.
