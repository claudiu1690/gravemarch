# Polish research: rune sockets UI, and audio to buy

_Research only, 2026-12-09. No code and no purchases. Every fact has a URL; all were checked on 2026-12-09.
Lines marked **Inference** are my reasoning, not facts about shipped games or stores._

**Source caveat.** Several primary sites blocked automated reading today: poewiki.net (bot wall),
primagames.com, massivelyop.com, icy-veins.com (403), humblebundle.com (blocked), and Unity Asset Store pages
loaded only partly (no description text, no audio players). Where a detail could not be confirmed, this file
says **not confirmed**. Unity prices show in euros because the store served the EU price.

---

## Part 1. Rune and socket UI clarity

### The problem today (from the brief)

- 8 runes (2 per Domain: Frost, Hex, Blood, Bone). 2 sockets on the weapon (Hilt/Tip, or Head/Shaft on a staff).
- Any rune fits either socket.
- Hover shows a thin gold ring. A picked-up rune lifts 4 px. Click to pick up, then click a socket.
- Owner: "there's no way to tell which rune you are selecting and if you can put it in the socket or not."

**Inference.** Two things are missing: a strong "this is in your hand" state, and a "you can drop it here" state
on the sockets. Since every rune fits every socket, the socket answer is always "yes", but the player can't see
that because the sockets never react.

### What shipped games do

| Game | How you pick and place | What makes it clear | Swap / remove | Source |
|---|---|---|---|---|
| **Path of Exile** | Gems go into sockets on items. Sockets are coloured red / green / blue, tied to Strength / Dexterity / Intelligence. | Colour of the socket = which gem colour fits. The socket itself is the target. | Gems come back out intact (not confirmed today: the wiki blocked reading). | https://maxroll.gg/poe/getting-started/attributes-for-beginners ; https://pathofexile.fandom.com/wiki/Chromatic_Orb |
| **Path of Exile (2026 change)** | The Curse of the Allflame update was reported to make most gem sockets colourless (reports disagree on how many stay coloured). | **Inference:** even PoE moved toward "any gem fits", like our runes, so colour as a fit rule matters less than a clear drop state. | – | https://massivelyop.com/2026/07/17/colorless-skill-gem-sockets-are-coming-in-path-of-exiles-curse-of-the-allflame/ (403 today; headline and search snippet only) ; https://games.gg/news/poe-curse-allflame-removes-socket-restrictions/ |
| **Diablo IV** | Drag a gem onto gear that has an empty socket. Gear with an empty socket shows a black circle on its icon. | The empty socket is shown on the item icon before you start. The same gem gives a different bonus by slot (weapon / armour / jewellery). | Maxroll: unsocketing is free and the gem comes back. **Contradiction:** our earlier brief `ui_research_results_runes_cards.md` says removal costs gold at the Jeweler; Maxroll (checked today) says it is free. Patch-dependent; not settled. | https://maxroll.gg/d4/resources/jeweler-gems-socketing ; https://www.videogamer.com/guides/how-to-socket-gems-in-diablo-4 |
| **Grim Dawn** | Right-click a component, then left-click the item to attach it to. | A **confirmation dialog** appears before it is applied. Each component fits only some item types (listed on the component). | Removing at the Inventor: you keep the item **or** the component, not both. | https://www.grimdawn.com/guide/items/components/ |
| **Destiny 2** | Mods go into sockets on armour. Each mod costs energy; the armour has an energy bar above the mod sockets. | The cost is shown on the mod and the bar shows what is left. If there is not enough spare energy you remove a mod or upgrade the armour. | – | https://www.thegamer.com/destiny-2-armor-charge-mods-explained/ ; https://www.bungie.net/7/en/News/article/buildcrafting |
| **Hades** | Keepsakes are chosen from a cabinet in the House; with the "Keepsake Collection, Regional" upgrade you can swap after a boss. | One keepsake slot; you pick from a case. | If you unequip a keepsake mid-run you can't re-equip it that run; closing the case mid-swap locks you out until the next boss room (fan wiki, not official). | https://hades.wiki.fextralife.com/Keepsakes |
| **Last Epoch** | Idols of different shapes (1x1 up to 1x4 / 4x1) go into a 20-slot grid; the grid shape can change with an Idol Altar. | Players report it is hard to see where a long idol will land (forum thread). **Not confirmed** whether there is a valid-cell highlight. | – | https://bloxodes.com/wiki/last-epoch/idols ; https://support.lastepoch.com/hc/en-us/articles/46361996303387 ; https://forum.lastepoch.com/t/inventory-item-placement-is-weird/26157 |
| **Slay the Spire** | Mouse: pick a card, aim at a target. A 2018 patch added keyboard "quick card select" that brings a card up from the hand to the centre; targeting still needed the mouse then. | The card moves up/out of the hand when selected. Damage numbers on the card change when you hover a target (player comment, not official). | – | https://steamcommunity.com/app/646570/discussions/0/3288067088123507740 ; https://itch.io/post/8190291 |
| **Balatro** | Click cards to select up to 5, then press Play. | **Not confirmed today** from a written source that selected cards rise; only community posts and an API doc confirming the 1–5 card selection. | – | https://coder.github.io/balatrobot/api ; https://steamcommunity.com/app/2379780/discussions/0/596263353496699603 |
| **Halls of Torment** | 7 gear slots (head, body, feet, hands, neck, two rings); chests offer a pick of 3 items. | **Not confirmed**: no source today described the equip screen visuals. Not a socket game, so of little use here. | – | https://gamesradar.com/halls-of-torment-items-tier-list ; https://thenerdstash.com/?p=429803 |
| **Accessibility rule** | – | Don't show key information by colour alone; add shape, icon or text too. | – | https://gameaccessibilityguidelines.com/ensure-no-essential-information-is-conveyed-by-a-colour-alone/ |

### The patterns, in plain words

**1. Selected state (what is in my hand).**
- Grim Dawn: once you pick the component, the next click is "where it goes", and it asks to confirm (source above).
- Slay the Spire: the selected card comes up out of the hand to the middle (source above).
- **Inference:** a 4 px lift is too small to read at a glance. Shipped games move the picked item clearly away
  from its row, or attach it to the cursor.

**2. Valid and invalid targets.**
- PoE: the socket colour says what fits. Destiny 2: the energy bar says if the mod fits.
- D4: empty sockets are drawn on the item before you start.
- **Inference:** our sockets should change when a rune is in hand. Both light up because both are valid.
  If we ever add a rule (for example, the same rune can't go in both sockets), the blocked socket should
  look dimmed **and** carry a mark, not just a colour (accessibility rule above).

**3. Before and after preview.**
- D4 bonuses change by slot, and the game shows what the gem does in each slot (Maxroll).
- Destiny 2 shows the cost against the energy left before you commit.
- **Inference:** on hovering a socket with a rune in hand, show the rune's line and, if the socket is
  full, the rune that will come out.

**4. Swap and replace.**
- Grim Dawn: a confirm dialog, because removal later costs you something.
- D4 (per Maxroll): removal is free, so no confirm.
- Hades: losing a keepsake mid-run is final, and the game is strict about it.
- **Inference:** our swap is free and the old rune goes back to the pouch, so a confirm dialog would slow
  things down. Show the result on hover instead, and make the swap instant.

**5. Controller path.**
- Slay the Spire's early keyboard support moved the card up but still needed the mouse to aim, and players
  asked for more (Steam thread above).
- **Inference:** with a pad, A on a rune picks it up, focus jumps to the first socket, left/right moves
  between the two sockets, A places, B puts it back. Only two targets, so no free cursor is needed.

### Fits for our 2-socket, 8-rune case (short list)

1. **Carry the rune.** When picked up, the rune leaves its slot and follows the cursor (or jumps to a
   "in hand" spot on a pad). Its pouch slot shows an empty outline so you can see where it came from.
   _(Grim Dawn / Slay the Spire pattern.)_
2. **Sockets answer when a rune is in hand.** Both sockets glow in the rune's Domain colour and pulse
   softly; hovering one makes it bigger and brighter. No rune in hand = sockets are quiet.
   _(PoE / D4: the socket is the target.)_
3. **Say the result on hover, before the click.** A small line under the socket: "Frost rune → Hilt",
   or, if full, "Replaces Bone rune (back to pouch)". _(D4 per-slot effect, Destiny 2 cost shown first.)_
4. **Show what is already there.** Each socket shows its current rune icon and name, or "Empty".
   _(D4 empty-socket mark.)_
5. **No confirm for swaps.** Swaps are free and undoable, so place at once; the replaced rune flies
   back to the pouch so the player sees where it went. _(D4 free unsocket; Grim Dawn confirms only
   because its removal costs.)_
6. **Not colour alone.** A selected rune gets a frame and lift, not only a gold tint; a full socket shows
   the old rune's icon. _(Game Accessibility Guidelines.)_
7. **Pad path with two stops.** Pick with A, focus snaps to Hilt, left/right toggles Hilt/Tip, A places,
   B cancels and returns the rune. **Inference.**
8. **Cancel is obvious.** Right-click or clicking the empty pouch slot returns the rune. **Inference.**

Note: house rules from memory apply (no key-cap hints on screen, plain words, keep the existing
textured plates and frames).

---

## Part 2. Sound and music packs to buy

The owner already has the Gamemaster Audio Pro Sound Collection (~8,000 SFX). Nothing here was bought and no
accounts were made. **Listen to every preview before buying**: "punchy" and "fast" are taste calls I can't
hear.

### Licence notes that apply to many options

- **Unity Asset Store.** Packs listed as "Extension Asset" need **one seat per person** who uses the asset in
  the project. Commercial use is fine when the asset is built into your product. For a solo owner that means
  one seat. https://assetstore.unity.com/browse/eula-faq
- A Unity forum thread (community, not official) reads the standard EULA as allowing store audio only inside
  Unity projects; that is fine for Gravemarch, but may matter for trailers made outside Unity.
  https://discussions.unity.com/t/for-which-purposes-may-i-use-music-sfx-bought-from-the-asset-store-for-whats-their-kind-of-license/657440
- **A Sound Effect.** Royalty-free, no attribution; you pick the number of users at checkout.
  https://www.asoundeffect.com/sound-library/sword-combat-sounds-weapons
- **itch.io.** Terms are set by each seller; read each page.

### Bundles live today

- **Humble "Gigantic Game Audio Bundle"** (Audio Hero): $5 to $20, $20 unlocks all items; ends
  **2026-12-16 19:00 UTC**. The report lists no combat, sword or dark battle packs and states no licence terms.
  Humble's site could not be read today. **Inference:** skip unless the item list shows combat audio.
  https://gamedevelopernews.com/news/2026-12-04-gigantic-game-audio-bundle-adds-300-000-tracks-on-humble-bundle ;
  https://gamedev.deals/news/gigantic-game-audio-bundle-300-000-sfx-and-music-tracks-on-humble-bundle-EBaVW9S8gYyEEeVVDEsMF9
- **Fanatical:** not checked successfully; no live audio bundle found in search.
- **Epidemic / Artlist:** subscription libraries; not shortlisted, because the licence is tied to an active
  subscription and I did not confirm game-shipping terms today.

### Shortlist (★ = top 3)

#### (a) Music

**★ 1. Battles – Fantasy Action RPG Music (Jacob Lives Music)**
- URL: https://jacoblivesmusic.itch.io/battles-fantasy-action-rpg-music
- Price: **$24.99 on sale** (list $49.99).
- Inside: 31 WAV files = 15 tracks + 16 loops, 64 min 20 s. Drums-only versions of 4 tracks and
  no-drums versions of 2, each with loops. BPM not stated. Menu tracks not stated.
- Preview: sampler video and walkthrough video on the page (no audio player).
- Licence: "Royalty-Free license"; full EULA linked, not read. Creator says YouTube use is safe.
- Why it fits: lots of loops for one price, and drums-only stems let us raise intensity in big waves.
  The seller says it suits roguelikes. Same publisher's full bundle on Unity is €92 (list €184), Standard
  EULA / Extension, updated 2023-06-12: https://assetstore.unity.com/packages/audio/music/orchestral/complete-bundle-fantasy-action-rpg-music-252009

**★ 2. Dark Fantasy Music: Boss Battles (Intersonic Sound)**
- URL: https://intersonic-sound.itch.io/dark-fantasy-music-boss-battles
- Price: **$10.00 on sale** (list $20). Bundle "Music For All (616 Tracks)" $45.
- Inside: 88 files, 28:39 total: 41 adaptive loops, 14 percussive loops, 7 stingers, 10 full tracks.
  All loops share tempo and key (values not stated).
- Preview: **none on the page**.
- Licence: commercial games allowed at no extra cost; no credit required; no time limit; can't resell the
  music itself. "No generative AI was used."
- Why it fits: built for layering (adaptive + percussion loops in one key), clear game licence, very cheap.
  Downside: no preview to judge "fast".

**3. Dark Fantasy Boss Battles – Premium Music Collection (BT Loops)**
- URL: https://bt-loops.itch.io/dark-fantasy-boss-battles (also Unity: https://assetstore.unity.com/packages/package/382534 , not loaded today)
- Price: **$99.00**.
- Inside: 10 orchestral pieces (30:38) cut into 346 files (187 min): intros, outros, bridges, stingers,
  loopable sections per battle phase. Live musicians. BPM not stated; menu tracks not stated.
- Preview: SoundCloud playlist + YouTube on the page.
- Licence: separate terms at btloops.com/licensing (not read today).
- Why it fits: dark, serious, made for stitching battle phases. Inspired by "the most famous Action-RPG
  series" in this setting (unnamed). **Inference:** orchestral boss music may be slower than the owner's
  "fast-paced" ask; check the preview. Their larger "Dark Fantasy Bundle" is €127.89 on Unity with no
  listed contents: https://assetstore.unity.com/packages/audio/music/orchestral/dark-fantasy-bundle-premium-music-collection-323335

**4. Goliath – Dark Fantasy Boss Battle Music (StevenMcDonaldMusic)**
- URL: https://stevenmcdonaldmusic.itch.io/goliath-dark-fantasy-boss-battle-music
- Price: **$25.00**. 5 tracks (~8:43), each with loops, stingers, one-shots and full stems. BPM in readme.
- Preview: https://play.reelcrafter.com/TiVqSWIdQ8qDIaSVJ3nStA
- Licence: no formal document; creator comment says use it in anything, credit optional. "No generative AI was used."
- Why it fits: stems let us strip down for menu or build up for elites. Small pack.

**5. War Drums – Fantasy Action Music Loops (Cyberwave Orchestra)**
- URL: https://cyberwave-orchestra.itch.io/war-drums-fantasy-action-music-loops
- Price: **$29.99**. 10 seamless drum loops, 16-bit/44.1 kHz WAV, 125 MB.
- Preview: SoundCloud set on the page. "No generative AI was used."
- Licence: **not stated on the page**; ask the seller before buying.
- Why it fits: a percussion layer to put under any of the above for the "fast" feel.

#### (b) Melee impact and slash

**★ 3. Medieval Melee (BOOM Library)**
- URL: https://www.boomlibrary.com/sound-effects/medieval-melee/ (also https://asoundeffect.com/sound-library/medieval-melee)
- Price: **€119 to €229 excl. VAT** across editions on BOOM; A Sound Effect lists **$135 to $255**. Which edition
  costs what was not shown; Designed is the cheapest edition by size (**inference**).
- Inside: Designed 870 sounds / 145 files / 2.4 GB; Construction Kit 9,296 sounds / 946 files; Bundle 10,166.
  Large sword, small sword, axes, hammer, mace, flail, spear, dagger, staff, two shields; impacts, deflects,
  whooshes, finishers, and gore from stabs and slices. 24-bit/96 kHz. Armour not mentioned.
- Preview: Designed and Construction Kit demo tracks + YouTube.
- Licence: royalty-free, unlimited projects, games included, perpetual; team licences exist; can't resell.
  Note: BOOM's Magic page showed a "/ year" price label today that I couldn't explain; check that the
  Medieval Melee price is a one-off purchase before paying.
- Why it fits: "Designed" means already mixed and punchy, with separate body and tail files, which is what a
  fast horde game needs (short hits, no long tails). Large sword covers the greatsword ask.

**6. Sword Combat Sounds (Weapons) – The Sound Guild**
- URL: https://www.asoundeffect.com/sound-library/sword-combat-sounds-weapons
- Price: **$19.99** (product data; the visible price field rendered blank, verify at checkout).
- Inside: 116 sounds, 112.6 MB, 24-bit/96 kHz: slash, cut, armour hit, block, critical hit, wounds, whooshes,
  shield hits. Flesh/bone not named.
- Preview: "Play Demo".
- Licence: royalty-free, users chosen at checkout.
- Why it fits: cheap test of whether a designed sword set beats what we have.

**7. Flesh, Bones & Gore (A Sound Effect)** _(add-on layer)_
- URL: https://www.asoundeffect.com/?p=523178
- Price: **$27.50** (search snippet; product page not loaded). Chopping body parts with sword or axe, bone
  crushing. Count not confirmed.
- Why it fits: a flesh/bone layer under any sword hit. **Inference:** keep it subtle for the serious tone.

**Free option: Sonniss GDC 2026 Game Audio Bundle**
- URL: https://gdc.sonniss.com/ (older years: https://sonniss.com/gameaudiogdc)
- Price: **free**. 7.47 GB+, 347+ files from ~17 vendors (Epic Stock Media, SoundBits and others).
- Licence: royalty-free, commercial, **no attribution**, unlimited projects; no AI training.
- Contents list is a separate spreadsheet I didn't read, so I can't say if it has sword or magic hits.
  Worth a download and a listen before paying for anything (downloading is the owner's call).

**Avoid:** Melee Arena SFX (Auhmline Studio), €68.99 on Unity / $74.99 per search: the listing has a
"Created with AI" section and says the samples are dry and need EQ, layering and reverb.
https://assetstore.unity.com/packages/audio/sound-fx/auhmline-studio-melee-arena-sfx-269129

#### (c) Magic impacts

**8. Magic (BOOM Library)**
- URL: https://www.boomlibrary.com/sound-effects/magic/
- Price: "from €119" (€119 to €229 excl. VAT), with an unexplained "/ year" label today.
- Inside: Designed 524 sounds / 131 files; Construction Kit 2,652 sounds; Bundle 3,176. Fire, ice, water, acid,
  electricity, healing, and dark spells. 24-bit/96 kHz, up to 6 variations per sound.
- Preview: six demo players.
- Why it fits: Frost and Hex spells could use the ice and dark sets. Expensive; buy only if the cheaper
  options below fail.

**9. Massive Spells Impacts (rawAmbience)**
- URL: https://rawambience.itch.io/massive-spells-impacts
- Price: **$15.99**. 110 WAV, 48 kHz/24-bit, ~4 min 50 s: magical explosions, elemental bursts, arcane
  detonations. SoundCloud preview. "No generative AI was used."
- Licence: **not stated on the page**; ask before buying.
- Why it fits: short, heavy hits for the spell "impact" the owner asked for on Sorcerer skills.

**10. Dark Magic (A Sound Effect listing)**
- Price: **$149**, 1,369 sounds (search snippet; a 20% off badge was shown). Designed spells, whooshes,
  explosions plus building blocks. Product page didn't load; creator not confirmed.
  https://www.asoundeffect.com/product-tag/dark-magic

### Top 3 picks

1. **BOOM Medieval Melee (Designed edition)**: the main fix for the "horrendous" sword slashes. Pro-designed,
   short body/tail files, large sword included, clear game licence, demo to check first.
2. **Jacob Lives "Battles"**: the most battle music and loops for $24.99, with drums-only versions for faster,
   harder waves.
3. **Intersonic "Dark Fantasy Music: Boss Battles"**: $10, layered adaptive and percussion loops in one key,
   clear licence. Pair with #2 for menu vs battle variety. (If the owner prefers live orchestra and is fine
   with $99, swap this for BT Loops.)

Before paying: grab the free Sonniss GDC 2026 bundle and check it against the current sounds.

---

## Sources (all checked 2026-12-09)

Part 1: maxroll.gg/poe/getting-started/attributes-for-beginners · pathofexile.fandom.com/wiki/Chromatic_Orb ·
massivelyop.com/2026/07/17/colorless-skill-gem-sockets-are-coming-in-path-of-exiles-curse-of-the-allflame/ ·
games.gg/news/poe-curse-allflame-removes-socket-restrictions/ · maxroll.gg/d4/resources/jeweler-gems-socketing ·
videogamer.com/guides/how-to-socket-gems-in-diablo-4 · grimdawn.com/guide/items/components/ ·
thegamer.com/destiny-2-armor-charge-mods-explained/ · bungie.net/7/en/News/article/buildcrafting ·
hades.wiki.fextralife.com/Keepsakes · bloxodes.com/wiki/last-epoch/idols ·
support.lastepoch.com/hc/en-us/articles/46361996303387 · forum.lastepoch.com/t/inventory-item-placement-is-weird/26157 ·
steamcommunity.com/app/646570/discussions/0/3288067088123507740 · itch.io/post/8190291 ·
coder.github.io/balatrobot/api · gamesradar.com/halls-of-torment-items-tier-list ·
gameaccessibilityguidelines.com/ensure-no-essential-information-is-conveyed-by-a-colour-alone/

Part 2: every store URL is given with its entry above, plus assetstore.unity.com/browse/eula-faq.
