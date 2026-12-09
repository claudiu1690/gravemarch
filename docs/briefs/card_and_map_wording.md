# Card and map wording

Wording brief, 2026-12-05. Words only: no code was changed. Paths are relative to `Assets/Gravemarch/`.
Line numbers are from the working tree on branch `round37` on this date.

Owner's review this answers:

- Map cards: "'Enemy: The dead' sounds corny, sounds bad. Also 'If you win' wtf is this? Refer to other games and come up with something more exciting."
- Upgrade cards: "'How often': NOBODY in no game is this term used... use Cooldown Reduction. Also refer to other games for terminology on the cards, almost all of it sounds bad."

## 1. The rules this brief follows

1. Stat names are the genre's names, in Title Case: Damage, Cooldown, Cooldown Reduction, Attack Speed, Area, Radius, Duration, Projectiles, Pierce, Critical Chance, Critical Damage, Maximum Life, Life Steal, Movement Speed, Damage Reduction.
2. An upgrade card's subtitle says what you get now, as a number: "+25% Damage", "+10% Cooldown Reduction", "+1 Projectile". Where one card does not give a clean fixed number (area tracks, see 4.3), the subtitle is the stat name and the stat row shows now → next.
3. A stat row is "Label  value". The value is a number with its unit, never a sentence ("Cooldown  2.5 s", not "How often  Every 2.5 s").
4. Every number below was read from the code. Nothing is invented. Where the code gives no number, the brief says so.
5. No rank numbers, no "at rank 3" teasers, nothing cute.

## 2. What other games call these things

Checked 2026-12-05. "Verified" means I read the page or a search extract of it this session. "From memory" means I could not open a source (Fandom, wiki.gg and poe2wiki refused automated reads), so treat it as a pointer, not proof.

| Term | Game | How it is written | Source |
|---|---|---|---|
| Cooldown Reduction | Diablo IV | "+X% Cooldown Reduction" (item affix); skill-specific "+X% Storm Skill Cooldown Reduction" | Verified, search extract of [Mobalytics affix list](https://mobalytics.gg/diablo-4/guides/gear-affixes-full-list/) and [PureDiablo affixes](https://www.purediablo.com/diablo4/Affixes) |
| Cooldown | Vampire Survivors | Stat is "Cooldown"; Empty Tome gives "-8% Cooldown" per level | Verified, search extract of [Prima Games passive guide](https://primagames.com/gaming/vampire-survivors-passive-item-guide) |
| Cooldown Time | Path of Exile 2 | Skill line "Cooldown Time: 3.50 sec", "Cast Time: 0.80 sec"; modifier "100% increased Cooldown Recovery Rate"; "Can Store 1 Use(s)" | Verified, search extract of [poe2wiki Cooldown](https://www.poe2wiki.net/wiki/Cooldown) |
| Attack Speed | Diablo IV, Brotato, Path of Exile 2 | D4 "+X% Attack Speed"; Brotato stat "Attack Speed", weapon line "Attack Speed: 1.01s"; PoE2 "50% less Attack Speed" | Verified: D4 as above; [Brotato Stats](https://brotato.wiki.spellsandguns.com/Stats), [Brotato Weapons](https://brotato.wiki.spellsandguns.com/Weapons) |
| Critical Strike Chance | Diablo IV | "+X% Critical Strike Chance" | Verified, search extract (Mobalytics, as above) |
| Crit Chance | Brotato | Stat "Crit Chance"; weapon line "x2.5 (20%)" | Verified (Brotato pages above) |
| Critical Damage | Hades | "Your critical strikes inflict additional damage. Critical Damage: +15%" | Verified, [Hades Boons, Fextralife](https://hades.wiki.fextralife.com/Boons) |
| Damage | Hades, Brotato | Hades "Attack Damage: +50%"; Brotato stats "Damage", "Melee Damage", "Ranged Damage" | Verified (both pages above) |
| Maximum Life | Diablo IV | "+X Maximum Life" | Verified, search extract (Mobalytics) |
| Max HP | Brotato | "Max HP", "HP Regeneration" | Verified (Brotato Stats) |
| Life Steal | Brotato | Stat "Life Steal"; weapon column "Lifesteal" | Verified (Brotato pages) |
| Movement Speed | Hades, Diablo IV | Hades "You move faster. Movement Speed +20%"; D4 "Movement Speed" | Verified (Fextralife; Mobalytics extract) |
| Area, Duration, Amount, Might | Vampire Survivors | Stats named "Might", "Area", "Speed", "Duration", "Amount", "Cooldown", "Max Health", "Recovery", "MoveSpeed"; Amount adds one projectile to all weapons | Partly verified (Area, Duration, Cooldown, Amount, Max Health, MoveSpeed in a search extract of [altema.jp](https://altema.jp/vampiresurvivors/powerupitiran)); "Might" from memory |
| Area of Effect | Path of Exile 2 | "40% less area of effect" | Verified, search extract (poe2wiki, as above) |
| Range, Knockback, Piercing, Bounce | Brotato | Weapon columns "Range", "Knockback"; piercing and bounce in the effect text | Verified (Brotato Weapons) |
| Dodge Chance | Hades | "Dodge Chance: +10%" | Verified (Fextralife) |
| Crit Chance, Crit Bonus, Multistrike, Movement Speed | Halls of Torment | "+6% Movement Speed", "+5% Critical hit Chance", "+3% crit chance / +30 base crit bonus", Attack Speed and Multistrike as stats | Verified only as search extracts of [Steam discussions](https://steamcommunity.com/app/2218750/discussions/5/4703538708010255449) and guides; not the game's own list |
| Elite, Boss, Treasure, Rest Site, Shop, Monster, Event | Slay the Spire | Map node names; Elite always gives a relic, Treasure a chest relic | Verified, [map and nodes write-up](https://saschb2b.github.io/game-mechanics/games/slay-the-spire/map-and-nodes) (a secondary page, not the in-game legend) |
| Reward shown before the fight | Dawn of War II | The mission screen shows the wargear you get for completing the mission before you start it | Verified, search extract of [Dawn of War II campaign wiki](https://dawnofwar2.wiki.gg/wiki/Dawn_of_War_II/Campaign) |
| Reward shown on the door | Hades | Each chamber door shows a symbol for the reward beyond it | Verified, search extract of [Prima Games door symbols](https://primagames.com/tips/hades-door-symbols-guide-boons-artifacts) |
| Common / Rare / Epic / Heroic | Hades | Boon rarities | Verified, search extract of [DBLTAP boon rarity](https://www.dbltap.com/posts/hades-boon-rarity-guide-to-standard-and-special-boons-01ek30qqebzt) |
| Cooldown Recovery Speed, Leech | Last Epoch | "Increased Cooldown Recovery Speed" | From memory. The search found no page that states it |
| Short / Medium / Long, Apprentice / Veteran / Champion | Darkest Dungeon | Quest length and difficulty words on the quest board | From memory. The search confirmed only that missions vary by size and difficulty ([Expedition](https://darkestdungeon.wiki.gg/wiki/Expedition)) |
| Garrison, Balance of Power | Total War | Settlement tooltip and pre-battle bar | From memory. The search returned nothing |

What the references agree on:

- The time between casts is "Cooldown" everywhere. The stat that shortens it is "Cooldown Reduction" (Diablo IV) or a minus on "Cooldown" (Vampire Survivors). No game says "How often", "Sooner" or "Ready in".
- A boon or affix is "+value Stat Name". Hades adds one plain sentence above it.
- Counts are nouns: Projectiles, Amount, Pierce, Bounce.
- Map nodes are named by what waits there (Elite, Boss, Treasure), and the reward is shown as an icon or a noun before you commit. No game writes "If you win".

## 3. Map cards

### 3.1 What is there now

The march card is built in `UI/Scripts/GMMarchMap.cs:394-423`. It is a title and three or four "key  value" rows.

| File:line | Current string | Where it shows |
|---|---|---|
| `UI/Scripts/GMMarchMap.cs:403` | field name in capitals | Card title |
| `UI/Scripts/GMMarchMap.cs:409` | key `Enemy`, value `The Pale Regent` (Keep) | Row 1 |
| `Core/Scripts/March/MarchRun.cs:45` | value `Demons` / `The dead` | Row 1 |
| `UI/Scripts/GMMarchMap.cs:410` | key `Domain`, value e.g. `Frost` | Row 2 (not on the Keep) |
| `UI/Scripts/GMMarchMap.cs:411` | key `Lord`, value the Lord's name | Row 3 (Lord fields only) |
| `UI/Scripts/GMMarchMap.cs:412` | key `If you win` | Last row |
| `UI/Scripts/GMMarchMap.cs:390-391` | `Win the march` / `a Greater {Domain} rune` / `+{n} {Domain}` | Last row value |
| `UI/Scripts/GMMarchMap.cs:225` | `{FIELD} TAKEN  ·  {reward}` | Banner after a win |
| `UI/Scripts/GMMarchMap.cs:468-472` | `Win the march` / `Greater {Domain} Rune · +{n} {Domain}` / `+{n} {Domain} · unlocks {Bonus}` | Reward text in that banner |
| `UI/Scripts/GMMarchMap.cs:270`, `:497` | `Line {n} of 9` | Header, result panel |
| `UI/Scripts/GMMarchMap.cs:495` | `THE PALE KEEP HAS FALLEN` / `YOU FELL AT {FIELD}` | Result title |

The older conquest map uses the same corny line in `UI/Scripts/GMMapWords.cs`:

| File:line | Current string |
|---|---|
| `GMMapWords.cs:116` | `Home garrison` / `Enemy: demons` / `Enemy: the dead` |
| `GMMapWords.cs:119` | `This is your home province.` |
| `GMMapWords.cs:69` | `Yours. Its points are counted.` |
| `GMMapWords.cs:73` | `Win here: +{n} {Domain}` |
| `GMMapWords.cs:74` | `{Domain} skills and cards can be offered from then on.` |
| `GMMapWords.cs:80` | `Win here and {Bonus} turns on. {line}` |
| `GMMapWords.cs:88-101` | `Rune from the Warden’s chest`, `Rune from the vault`, `Rune from the Champion’s chest`, `Rune from the Lord`, `Rune from the Regent’s chest` and their tips |
| `GMMapWords.cs:107` | `Boss` / `Arena` |
| `GMMapWords.cs:113` | `Reinforced after your loss` |
| `GMMapWords.cs:174` | `Danger {n} of 5` |
| `GMMapWords.cs:181` | `At this threat, horde enemies have {hp}% more health than at Danger 1 and hit {dmg}% harder. ...` |
| `GMMapWords.cs:183-184` | `Lord: {name}` / `Clear the field, then duel him. Win and you take a Lord’s Sigil and a rune.` |
| `GMMapWords.cs:186-187` | `Boss: break the three banners and defeat the Pale Regent.` / `Arena: fight through the waves. Cards are dealt between waves.` |
| `GMMapWords.cs:189-204` | Map key: `Yours`, `Open to attack`, `Locked`, `Home`, `Lord`, `Treasure`, `Champion`, `Regent`, `Loss skull`, `Land` and their lines |

### 3.2 Room on the card

From `GMMarchMap.cs:25` and `:413-419`:

- Three cards: plate 316 × 196. Key column 80 px, value column 168 px, text size 21 (shrinks to 70% before it cuts with "...").
- Two cards: plate 366 × 236. Key column 86 px, value column 212 px.
- Title: 206 px wide at size 26 on the narrow card.
- At most four rows fit the row height the code already allows.

Working limits I wrote to: key up to 9 characters, value up to 20 characters on the narrow card. "If you win" (10) and "a Greater Frost rune" (20) are the longest strings there today, so these limits are no worse than now. They are estimates from the pixel widths, not a render: the final strings need one render check on the three-card layout.

### 3.3 Facts the card may use

Only these exist on a march field (`MarchRun.Node`, `MarchRun.cs:29-61`):

- Name, faction (`Pale Court` or `Cinder Host`), Domain, points, rune or not, Lord's name or none, whether it is the Keep.
- A Lord field is 2 waves then a duel with the Lord; any other field is 4 waves (`MarchRun.cs:10`, `MarchWaves.cs:186`).
- There is no threat or danger number on a march field. I did not invent one. If the owner wants skull pips or "Threat III" on the card, Core has to expose a real number first (see section 6).

### 3.4 Three layouts

**Option A: the holder, the fight, the spoils (my pick)**

```
ASHEN FORD
Held by   Pale Court
Battle    4 waves
Spoils    +2 Frost
```

```
THORNWALD GATE
Held by   Cinder Host
Lord      Varr the Unburnt
Battle    2 waves, then a duel
Spoils    Greater Blood Rune
```

```
THE PALE KEEP
Held by   The Pale Regent
Battle    The last battle
Spoils    The Pale Keep
```

- "Held by" names who you take the ground from, with the faction's real name. It reads as conquest, not as a label on a jar.
- "Battle" tells you the shape of the fight, the way Slay the Spire and Darkest Dungeon tell you what kind of node it is.
- "Spoils" replaces "If you win". It is one plain, serious word, and it is what Dawn of War II and Hades do: name the reward before you commit.
- The "Domain" row goes. The Spoils line already names the Domain ("+2 Frost", "Greater Frost Rune"), so the row said the same thing twice.
- Lord fields keep their red trim, which is the elite mark. The Lord's name gets its own row, as now.

**Option B: smallest change**

```
ASHEN FORD
Foe       Pale Court
Domain    Frost
Reward    +2 Frost
```

Same rows as today with three words swapped: "Enemy" → "Foe", "The dead" → "Pale Court", "If you win" → "Reward". Safe, but still reads like a form.

**Option C: icons first**

```
ASHEN FORD
[Pale Court crest]  Pale Court
[Frost icon]  +2 Frost
```

No keys at all: the faction's mark and the Domain icon carry the meaning, as door symbols do in Hades and node icons do in Slay the Spire. Lord fields add a helm icon and the name. This is the strongest look, but it needs a faction mark for each side from owned art (the Domain icons, the helm and the chest already exist in `GMMapWords`), so it is more than a wording change. Worth doing after A if the owner likes the direction.

### 3.5 Replacement table, march map (Option A)

| File:line | Current | New |
|---|---|---|
| `UI/Scripts/GMMarchMap.cs:409` | key `Enemy` | `Held by` |
| `Core/Scripts/March/MarchRun.cs:45` | `Demons` / `The dead` | `Cinder Host` / `Pale Court` (the faction field already holds these names) |
| `UI/Scripts/GMMarchMap.cs:409` | `The Pale Regent` | `The Pale Regent` (keep) |
| `UI/Scripts/GMMarchMap.cs:410` | row `Domain  {Domain}` | Remove the row. New row in its place: key `Battle`, value `4 waves`, or `2 waves, then a duel` on a Lord field, or `The last battle` on the Keep. The wave counts must come from `MarchRun.Waves`, not be typed in |
| `UI/Scripts/GMMarchMap.cs:411` | key `Lord` | `Lord` (keep) |
| `UI/Scripts/GMMarchMap.cs:412` | key `If you win` | `Spoils` |
| `UI/Scripts/GMMarchMap.cs:391` | `Win the march` | `The Pale Keep` |
| `UI/Scripts/GMMarchMap.cs:391` | `a Greater {Domain} rune` | `Greater {Domain} Rune` |
| `UI/Scripts/GMMarchMap.cs:391` | `+{n} {Domain}` | `+{n} {Domain}` (keep) |
| `UI/Scripts/GMMarchMap.cs:468` | `Win the march` | `The Pale Keep` |
| `UI/Scripts/GMMarchMap.cs:472` | `+{n} {Domain} · unlocks {Bonus}` | `+{n} {Domain} · {Bonus} unlocked` |
| `UI/Scripts/GMMarchMap.cs:225` | `{FIELD} TAKEN  ·  {reward}` | keep |

If the owner prefers "Reward" to "Spoils", it is a drop-in swap in the same two places.

### 3.6 Replacement table, conquest map (`UI/Scripts/GMMapWords.cs`)

| Line | Current | New |
|---|---|---|
| 116 | `Enemy: demons` | `Held by the Cinder Host` |
| 116 | `Enemy: the dead` | `Held by the Pale Court` |
| 116, 119 | `Home garrison` / `This is your home province.` | `Your seat` / `Your march began here.` |
| 69 | `Yours. Its points are counted.` | `Held. Its points are yours.` |
| 73 | `Win here: +{n} {Domain}` | `Spoils: +{n} {Domain}` |
| 74 | `{Domain} skills and cards can be offered from then on.` | `{Domain} skills and cards join your level-up choices.` |
| 80 | `Win here and {Bonus} turns on. {line}` | `Take this province to unlock {Bonus}. {line}` |
| 88 | `Rune from the Warden’s chest` / `Claim a rune from the Warden’s chest.` | `Warden’s chest: a rune` / `The Warden guards a chest. It holds a rune.` |
| 92 | `Rune from the vault` / `Win and claim the rune in the vault.` | `Vault: a rune` / `Take the field and the vault’s rune is yours.` |
| 95 | `Rune from the Champion’s chest` / `Defeat the Champion and claim the rune in the chest.` | `Champion’s chest: a rune` / `Kill the Champion to open his chest. It holds a rune.` |
| 98 | `Rune from the Lord` / `Win the duel to earn a rune.` | `Lord’s rune` / `Win the duel and take the Lord’s rune.` |
| 101 | `Rune from the Regent’s chest` / `Defeat the Regent and claim the rune in his chest.` | `Regent’s chest: a rune` / `Kill the Regent to open his chest. It holds a rune.` |
| 105 | `Rune rewards` | `Spoils` |
| 113 | `Reinforced after your loss` | `Reinforced` |
| 174 | `Danger {n} of 5` / `Danger {n}` | `Threat {n} of 5` / `Threat {n}` |
| 181 | `At this threat, horde enemies have {hp}% more health than at Danger 1 and hit {dmg}% harder.` | `Enemy Life +{hp}%. Enemy Damage +{dmg}%. Both are measured against Threat 1.` |
| 181 | `Danger grows with distance from Home and with every province you take ({n} taken).` | `Threat rises with distance from your seat and with every province you take ({n} taken).` |
| 184 | `Clear the field, then duel him. Win and you take a Lord’s Sigil and a rune.` | `Clear the field, then face him alone. Spoils: a Lord’s Sigil and a rune.` |
| 186 | `Boss: break the three banners and defeat the Pale Regent.` | `Break the three banners, then kill the Pale Regent.` |
| 187 | `Arena: fight through the waves. Cards are dealt between waves.` | `Hold against the waves. You choose a card between waves.` |
| 192 | `Its points are already counted.` | `Held. Its points are yours.` |
| 195 | `Where your conquest began.` | `Your march began here.` |
| 198 | `A champion leads the horde here.` | `A Champion leads the horde here.` (keep) |
| 199 | `Defeat the Pale Regent to take the kingdom.` | `Kill the Pale Regent and the kingdom is yours.` |
| 204 | `Ember land is yours. Green edge: the dead. Red edge: demons.` | `Ember land is yours. Green edge: Pale Court. Red edge: Cinder Host.` |

"Danger" → "Threat" is optional. The tooltip at line 181 already says "threat", so one word for it is cleaner.

## 4. Upgrade, skill and passive cards

### 4.1 Where a card's words come from

A level-up card (`Core/Scripts/Build.cs:269-344`) shows: a tag (`UI/Scripts/GMSkillStats.cs:72-93`), the title (skill or passive name), a subtitle, one sentence (cut at 110 characters, `Build.cs:341`), and up to three stat rows as "label  now → next".

- Upgrade card: subtitle is the track's `sub`; the sentence is the track's `line`; stat rows show only when the track has no `line` (`Build.cs:292-297`).
- Passive card: subtitle is the passive's `sub`; one row from `SkillTracks.PassiveRow` (`Build.cs:324-334`).
- The pause sheet shows the same rows on one line (`UI/Scripts/GMBuildRow.cs:27-32`) and in the detail pane (`UI/Scripts/GMPauseScreen.Pages.cs:163-198`).

### 4.2 "How often" and its cousins

What each one really is, read from the code:

| File:line | Skill | Current row | What the number is | New row |
|---|---|---|---|---|
| `Core/Scripts/SkillTracks.cs:160` | Weapon Attack (cleave) | `How often  Every 3rd swing` | Every 3rd swing cleaves, every 2nd with Relentless (`:120`) | `Cleave  Every 3rd swing` |
| `SkillTracks.cs:169` | Bulwark | `How often  Recharges in 8 s` | Cooldown, 8 s base (`:88`) | `Cooldown  8 s` |
| `SkillTracks.cs:173` | Rime Lance | `How often  Every 2.5 s` | Cooldown (`:83`) | `Cooldown  2.5 s` |
| `SkillTracks.cs:177` | Hoarfrost Field | `How often  Every 6 s` | Cooldown (`:84`) | `Cooldown  6 s` |
| `SkillTracks.cs:181` | Witchmark | `How often  Every 3 s` | Cooldown (`:85`) | `Cooldown  3 s` |
| `SkillTracks.cs:186` | Grave Circle | `Pulse  Every 5 s` | Time between pulses (`:89`) | `Pulse Cooldown  5 s` |
| `SkillTracks.cs:189` | Red Harvest | `How often  Every 12 kills` | Kills needed for a cast (`:126`) | `Kills to Cast  12` |
| `SkillTracks.cs:196` | Grave Spikes | `How often  Every 5 s` | Cooldown (`:86`) | `Cooldown  5 s` |
| `SkillTracks.cs:200` | Marrow Shards | `How often  Every 1 s` | Cooldown (`:87`) | `Cooldown  1 s` |
| `Core/Scripts/Techniques.cs:175` | War Cry | `How often  Every 14 s` | Cooldown (`:164`) | `Cooldown  14 s` |
| `Techniques.cs:182` | every other technique | `How often  Every {n} s` | Cooldown (`:164`) | `Cooldown  {n} s` |
| `Core/Scripts/Spells.cs:24` | Sorcerer spells | `Ready in  {n} s` | Cooldown (`SorcererSkills.cs:67-73`) | `Cooldown  {n} s` |
| `Spells.cs:24` | Staff Bolt | `Ready in  1 s` | Time between bolts; Attack Speed shortens it, Quick Hands does not (`SorcererSkills.cs:71`) | `Attack Time  1 s` |
| `Core/Contracts/GameContract.cs:101` | (code comment) | `"How often", "Every 2.5 s"` | | `"Cooldown", "2.5 s"` |

An upgrade then reads "Cooldown  2.5 s → 2.25 s", which is the Diablo IV and Path of Exile 2 shape.

Code that reads these labels by name and has to move with them (not wording, but the coder must know):

- `UI/Scripts/GMPauseScreen.Pages.cs:168-171` finds the row labelled `How often` and rewrites "Every ..." into "Ready every ..." / "Fires after ...". With the new rows it should read `Cooldown` and `Kills to Cast`. New lines for the "When it fires" box: `Fires on its own. Cooldown {n} s.` and `Fires after {n} kills.`; for a technique: `Fires when a foe is in reach. Cooldown {n} s.`
- `GMPauseScreen.Pages.cs:187` hides the `How often` row from the Numbers list.
- `UI/Scripts/GMSkillStats.cs:137` drops the label when a value starts with a letter. `Every 3rd swing` still starts with a letter, so the pause line would lose the word "Cleave"; that is fine there.
- `SkillTracks.Changed` (`SkillTracks.cs:208-219`) matches old and new rows by label, so a label must be the same before and after an upgrade.
- `Core/Scripts/ClipCapture.cs:825` and `Core/Editor/GMStep8Seam.cs:160` test labels and the subtitle `Relentless`.
- Stand-in rows in `UI/Editor/GMUIHarness17.cs:190-228`, `GMUIHarness17b.cs:170-190`, `GMUIHarness17c.cs:129-132` still say "How often".

### 4.3 Upgrade card subtitles and sentences

Per-card values, from `SkillTracks.cs:80-131`, `Stats.cs:132-134`, `Techniques.cs:128-166`, `SorcererSkills.cs:60-78`, `Spells.cs:26-34`:

- Damage card: +25% of the skill's base damage. Weapon Attack: +12%.
- Speed card: cooldown −10% of base per card. Bulwark −12%. Grave Circle pulse −1 s. Red Harvest −2 kills. Bloodstones +15% orbit speed. Weapon Attack +8% Attack Speed.
- Area cards add a fixed length to the base radius, which the hero's Area stat then multiplies. So the metres on the card change with the build. For these the subtitle is the stat name and the row shows the true now → next.

**Knight Weapon Attack** (`SkillTracks.cs:30-37`, sentence shown, no rows)

| Line | Current subtitle / sentence | New subtitle / sentence |
|---|---|---|
| 30 | `More damage` / `Your swings hit harder.` | `+12% Damage` / `Every swing deals more damage.` |
| 31 | `Faster swings` / `You swing faster.` | `+8% Attack Speed` / `You swing faster.` |
| 32 | `Longer reach` / `Your swings reach further.` | `+0.2 m Reach` / `Your swings reach further.` |
| 33 | `One more foe` / `Each swing hits one more foe.` | `+1 Target` / `Each swing hits one more foe.` |
| 34 | `Shockwave` / `Each cleave sends a shockwave ahead.` | keep |
| 36 | `Marshal's Cleave` / `Every third swing becomes a wide cleave that staggers and throws foes back.` | keep |
| 37 | `Relentless` / `Every second swing cleaves.` | keep |

Its rows on the pause sheet (`SkillTracks.cs:153-165`):

| Line | Current row | New row |
|---|---|---|
| 153 | `Swing damage  112%` | `Damage  112%` |
| 154 | `Swing speed  108%` | `Attack Speed  108%` |
| 155 | `Extra reach  0.2 m` | `Reach  +0.2 m` |
| 156 | `Extra foes  1` | `Targets  +1` |
| 160 | `Damage` | `Cleave Damage` (so it does not clash with line 153) |
| 161 | `Quake ring  {n} m` | `Quake Radius  {n} m` |
| 162 | `Reach` / `Arc  {n}°` | `Cleave Reach` / `Arc  {n}°` |
| 163 | `Throws  {n} m` | `Knockback  {n} m` |
| 164 | `Bleed  30% of the hit over 3 s` | `Bleed  30% over 3 s` |
| 165 | `Shockwave  {n}` | `Shockwave Damage  {n}` |

**Shared skills and old Sorcerer set** (`SkillTracks.cs:39-56`; rows shown; sentences from `SorcererSkills.cs:48-59`)

| Line | Skill | Current subtitle | New subtitle |
|---|---|---|---|
| 39-55 | all | `More damage` | `+25% Damage` |
| 39 | Bulwark | `Wider` | `Radius` |
| 39 | Bulwark | `Faster` | `+12% Cooldown Reduction` |
| 41, 45, 53, 55 | Rime Lance, Witchmark, Grave Spikes, Marrow Shards | `Faster` | `+10% Cooldown Reduction` |
| 43 | Hoarfrost Field | `Faster` | `+10% Cooldown Reduction` |
| 41 | Rime Lance | `Pierces one more` | `+1 Pierce` |
| 43, 47, 49, 51, 53 | Hoarfrost Field, Grave Circle, Red Harvest, Crimson Aegis, Grave Spikes | `Wider` | `Radius` |
| 43 | Hoarfrost Field | `Lasts longer` | `+0.5 s Duration` |
| 45 | Witchmark | `Jumps one more` | `+1 Curse Jump` |
| 47 | Grave Circle | `Faster pulse` | `-1 s Pulse Cooldown` |
| 49 | Red Harvest | `Fewer kills` | `-2 Kills to Cast` |
| 49 | Red Harvest | `More healing` | `+0.3% Heal per Hit` |
| 51 | Crimson Aegis | `Bigger shield` | `+5% Shield` |
| 53 | Grave Spikes | `One more` | `+1 Spike` |
| 55 | Marrow Shards | `One more` | `+1 Projectile` |
| 60 | old Knight cleave | `Longer reach`, `Throws further` | `Reach`, `Knockback` (the old kit only runs with a debug flag) |

Their rows (`SkillTracks.cs:169-200`), besides the Cooldown rows in 4.2:

| Line | Current row | New row |
|---|---|---|
| 169 | `Charges  1` | keep |
| 173 | `Lances  1` | `Projectiles  1` |
| 174 | `Pierces  3` | `Pierce  3` |
| 177, 185 | `Damage  {n} each second` | `Damage  {n} per second` |
| 178 | `Lasts  4 s` | `Duration  4 s` |
| 181 | `Curse jumps to  1` | `Curse Jumps  1` |
| 182 | `Bolts  2` | `Projectiles  2` |
| 186 | `Pulse damage  {n}` | `Pulse Damage  {n}` |
| 190 | `Heal  1.2% per foe hit` | `Heal per Hit  1.2% of Life` — check: `HarvestHeal` is 0.012; confirm in `Abilities` that it is a share of maximum life before using "of Life" |
| 193 | `Shield  20% of your life` | `Shield  20% of Maximum Life` |
| 196 | `Spikes  4` | keep |
| 197 | `Spike radius` / `Lines  2` | `Spike Radius` / `Lines  2` |
| 200 | `Shards  1` | `Projectiles  1` |
| all | `Radius  {n} m` | keep |

Sentences for the old Sorcerer set (`SorcererSkills.cs:48-59`):

| Line | Current | New |
|---|---|---|
| 50 | `The spell hits harder.` | `The spell deals more damage.` |
| 51 | `The spell is ready sooner.` | `The spell's cooldown is shorter.` |
| 52 | `The spell reaches further.` | `The spell covers more ground.` |
| 53-57 | lance, hoarfrost, witchmark, spikes, shards lines | keep |

**Knight techniques** (`Techniques.cs:122-150`; rows shown)

| Line | Current subtitle | New subtitle |
|---|---|---|
| 122 | `More damage` (all techniques) | `+25% Damage` |
| 122 | `Sooner` (all techniques) | `+10% Cooldown Reduction` |
| 128 | Rime Sweep `Longer reach` | `Reach` |
| 130 | Shatterblow `Wider shatter` | `Shatter Radius` |
| 132 | Marking Thrust `Longer` | `Reach` |
| 134, 140, 143 | Headsman's Leap, Grave Quake, Rime Stomp `Wider` | `Radius` |
| 136 | Rending Flurry `One more cut` | `+1 Cut` |
| 138 | Bonebreaker `Throws further` | `Knockback` |
| 145 | Dooming Blow `Longer Curse` | `+2 s Curse Duration` |
| 147-150 | War Cry `Lasts longer` | `+1 s Duration` |
| 147-150 | War Cry `Stronger` | `+5% Attack Speed` |

Their rows (`Techniques.cs:175-191`):

| Line | Current row | New row |
|---|---|---|
| 176 | `Lasts  5 s` | `Duration  5 s` |
| 177 | `Attack speed  +25%` | `Attack Speed  +25%` |
| 178 | `Life steal  +2%` | `Life Steal  +2%` |
| 183 | `Reach  {n} m` | keep. For Headsman's Leap, Grave Quake and Rime Stomp (full circle) call it `Radius` so the label matches the subtitle |
| 184 | `Arc  200 degrees` | `Arc  200°` (the Weapon Attack row already uses °) |
| 187 | `Shatter radius` | `Shatter Radius` |
| 188 | `Cuts  3` / `Bleed lasts  3 s` | `Cuts  3` / `Bleed Duration  3 s` |
| 189 | `Throws  {n} m` | `Knockback  {n} m` |
| 190 | `Freezes  3 foes, 1.5 s` | `Freeze  3 foes, 1.5 s` |
| 191 | `Curse lasts  8 s` | `Curse Duration  8 s` |

**Sorcerer spells** (`SorcererSkills.cs:10-33`; sentence shown, no rows on the upgrade card)

| Line | Current subtitle / sentence | New subtitle / sentence |
|---|---|---|
| 10 | `More damage` / `The spell hits harder.` | `+25% Damage` / `The spell deals more damage.` |
| 11 | `Sooner` / `The spell is ready sooner.` | `+10% Cooldown Reduction` / `The spell's cooldown is shorter.` |
| 14 | Staff Bolt `More damage` / `Your bolts hit harder.` | `+25% Damage` / `Your bolts deal more damage.` |
| 15 | Staff Bolt `Faster` / `You fire bolts faster.` | `-10% Attack Time` / `You fire bolts faster.` |
| 15 | Staff Bolt `Passes through one more` / `Each bolt passes through one more foe.` | `+1 Pierce` / `Each bolt pierces one more foe.` |
| 18 | Withering Glyph `Wider` / `The blast reaches further.` | `Radius` / `The blast covers more ground.` |
| 19 | Withering Glyph `One more glyph` / `Set one more glyph at a time.` | `+1 Glyph` / `One more glyph can lie in wait.` |
| 21 | Blood Ray `Lasts longer` / `Hold the ray longer.` | `+0.4 s Duration` / `The ray holds longer.` |
| 22 | Blood Ray `Wider` / `The ray grows wider.` | `Width` / `The ray is wider.` |
| 24 | Red Tide `Wider` / `The tide reaches further.` | `Radius` / `The tide covers more ground.` |
| 26 | Glacier Heart `One more dart` / `Throw another dart.` | `+1 Projectile` / `Each volley throws one more dart.` |
| 26 | Glacier Heart `Drifts further` / `The orb travels further.` | `+0.5 s Duration` / `The orb drifts for longer.` |
| 28 | Witchfall `Wider` / `The strike reaches further.` | `Radius` / `The strike covers more ground.` |
| 30 | Bloodstones `One more stone` / `Another stone circles you.` | `+1 Stone` / `One more stone circles you.` |
| 30 | Bloodstones `Wider circle` / `The stones circle further out.` | `Orbit Radius` / `The stones circle further out.` |
| 30 | Bloodstones `Faster` / `The stones turn faster.` | `+15% Orbit Speed` / `The stones turn faster.` |
| 32 | Charnel Skull `One more bounce` / `The skull bounces to another foe.` | `+1 Bounce` / `The skull bounces to one more foe.` |

Their rows (`Spells.cs:23-36`):

| Line | Current row | New row |
|---|---|---|
| 28 | `Foes pierced  2` | `Pierce  2` |
| 28 | `Bolts  1` | `Projectiles  1` |
| 29 | `Darts per volley  2` | `Projectiles  2` |
| 29 | `Drifts for  3 s` | `Duration  3 s` |
| 30 | `Bounces  4` | keep |
| 31 | `Glyphs  1` | keep |
| 32 | `Lasts  1.5 s` | `Duration  1.5 s` |
| 33 | `Stones  3` | keep |
| 33 | `Orbit speed  180 deg/s` | `Orbit Speed  180°/s` |
| 36 | `Width` / `Radius` | keep |

Mastery and capstone names and sentences (`SkillTracks.cs:36-56`, `Techniques.cs:128-147`, `SorcererSkills.cs:16-33`) already read like the genre. Keep them. One fix: `SorcererSkills.cs:25` Undertow says "pulls nearby XP to you"; if the game's word for it is not "XP" on the HUD, use that word.

### 4.4 Passive cards

`SkillTracks.cs:234-249` (subtitle) and `:255-270` (row). Each value below is what one pick gives.

| Passive | Current subtitle | New subtitle | Current row | New row |
|---|---|---|---|---|
| Whetstone | `More damage` | `+10% Damage` | `All damage  +10%` | `Damage  +10%` |
| Tempered Plate | `Tougher` | `+6% Damage Reduction` | `Damage taken  -6%` | `Damage Reduction  +6%` |
| Long Winter's Reach | `Wider` | `+8% Area` | `Area of all skills  +8%` | `Area  +8%` |
| Biting Cold | `Colder` | `Stronger Chill` | `Chill  slows 10% more, lasts 1 s longer` | `Chill  +10% Slow, +1 s Duration` |
| Keen Eye | `More critical hits` | `+5% Critical Chance` | `Critical hit chance  +5%` | `Critical Chance  +5%` |
| Cruel Mark | `Harder critical hits` | `+25% Critical Damage` | `Critical hit damage  +25%` | `Critical Damage  +25%` |
| Leech | `More life steal` | `+1% Life Steal` | `Life steal  +1%` | `Life Steal  +1%` |
| Fervour | `Faster attacks` | `+6% Attack Speed` | `Attack speed  +6%` | `Attack Speed  +6%` |
| Splinters | `One more` | `+1 Projectile` | `Projectiles  +1 on every projectile skill` | `Projectiles  +1` |
| Marrow | `Harder projectiles` | `+10% Projectile Damage` | `Projectile damage  +10%` | `Projectile Damage  +10%` |
| Fragile Dead | `Brittle bites deeper` | `+5% Damage to Brittle` | `Brittle foes take  +5% more` | `Damage to Brittle  +5%` |
| Vigour | `More life` | `+12% Maximum Life` | `Maximum life  +12%` | `Maximum Life  +12%` |
| Fleet | `Faster` | `+6% Movement Speed` | `Move speed  +6%` | `Movement Speed  +6%` |
| Quick Hands | `Skills come sooner` | `+5% Cooldown Reduction` | `Skill cooldown  -5%` | `Cooldown Reduction  +5%` |
| Second Wind | `One more flask` | `+1 Flask Charge` | `Flask charges  +1` | `Flask Charges  +1` |
| Quickstep | `Roll again sooner` | `-15% Roll Cooldown` | `Roll recharge time  -15%` | `Roll Cooldown  -15%` |

- `Build.cs:329`, old Knight only: `Faster swings` → `+6% Attack Speed`.
- The subtitle and the row say the same thing on a first pick. Suggestion for the coder and owner: on the first pick show the subtitle only; from the second pick show the row as `Total  +10% → +20%`. That is a layout change, so it is a suggestion, not part of the word swap.
- Vigour stacks by multiplying (12%, 25%, 40%, 57%, 76%), so "+12%" is right for each pick and the row total already shows the true sum.
- `UI/Scripts/GMPauseScreen.Pages.cs:350-355` shortens these row labels for the Bonuses box by matching the old text (`All damage`, `Area of all skills`, `Critical hit chance`, `Critical hit damage`, `Maximum life`, `Roll recharge time`). With the new labels the mapping is no longer needed except `Maximum Life` → `Max Life` if space is short. Lines 359-362 keep their own text: `Slows 10% more` → `+10% Chill Slow`; `+5% damage vs Brittle` → `+5% Damage to Brittle`; `No cooldowns`, `25% less damage` → `25% Damage Reduction`.

### 4.5 Card frame words

| File:line | Current | New |
|---|---|---|
| `Core/Scripts/Build.cs:283` | `New skill` | keep |
| `Build.cs:282` | `Belt slot {n} of {max}` | keep (old kit only) |
| `Build.cs:337` | `Field Dressing` / `A breather` | `Field Dressing` / `Heal` |
| `Build.cs:338` | `Heal 35% of your life and fill half a flask charge.` | `Restores 35% of Maximum Life and half a Flask Charge.` |
| `UI/Scripts/GMSkillStats.cs:81-91` | tags `NEW SKILL`, `UPGRADE`, `MASTERY`, `MODIFIER`, `PASSIVE`, `EVOLUTION`, `KEYSTONE`, `BOON` | keep |
| `UI/Scripts/GMUIStyle.cs:191` | `adds a skill to your belt` | `a new skill for this march` |
| `GMUIStyle.cs:192` | `makes a skill you own stronger` | `improves one stat of a skill you own` |
| `GMUIStyle.cs:193` | `changes what a skill does` | keep |
| `GMUIStyle.cs:195` | `boosts a stat you keep on victory` | `a permanent stat bonus` — only if it truly lasts the whole march; I did not verify what "keep on victory" was meant to cover |
| `GMUIStyle.cs:196` | `turns a skill into its final form` | keep |
| `UI/Scripts/GMLevelUpScreen.cs:70`, `:172` | `LEVEL UP` | keep |
| `GMLevelUpScreen.cs:130` | `WAVE PICK` | keep |
| `GMLevelUpScreen.cs:156-157` | `1 / 2 / 3  Choose`, `Arrows  Move`, `Enter  Take` | keep |
| `GMLevelUpScreen.cs:225` | `Level {n}  |  {m} more to choose` | keep |

### 4.6 Hero sheet (the same stat names must match the cards)

`Core/Scripts/Stats.cs:55-103` builds the rows; `UI/Scripts/GMPauseScreen.Pages.cs` reads them by label at `:107-125`, `:203-206`, `:261`, `:405-408`, `:433-445`. If these labels change, those lines change in the same commit.

| `Stats.cs` line | Current label | New label |
|---|---|---|
| 55 | `Damage` | keep |
| 57 | `Damage taken  92%` | `Damage Reduction  8%` (needs the value flipped: 1 minus the current number) — or keep `Damage Taken  92%` if the coder would rather not touch the value |
| 58 | `Attack speed` | `Attack Speed` |
| 59 | `Critical hit chance` | `Critical Chance` |
| 60 | `Life steal` | `Life Steal` |
| 61 | `Area` | keep |
| 62 | `Projectile damage` | `Projectile Damage` |
| 63 | `Extra projectiles  +1` | `Projectiles  +1` |
| 65 | `Life` | keep |
| 67 | `Flasks` | keep |
| 75, 84, 90 | `Weapon attack`, `Weapon` | `Weapon Attack`, `Weapon` |
| 91, 96 | `Foes per swing` | `Targets per Swing` |
| 92, 97 | `Reach` | keep |
| 103 | `{Domain} points` | `{Domain} Points` |

Pause-sheet lines:

| `GMPauseScreen.Pages.cs` line | Current | New |
|---|---|---|
| 109-110 | `Hits every foe in reach` / `Hits up to {n} foes` | keep |
| 112, 125 | `Swing speed {n}` | `Attack Speed {n}` |
| 146 | `Your next level-up can fill this.` | keep |
| 170-173 | `Ready every {n} s` / `Fires after {n} kills` / `Fires every {n} s` / `Fires on its own` | `Cooldown {n} s` / `Fires after {n} kills` / `Cooldown {n} s` / `Always active` |
| 184 | `When it fires` | `Trigger` |
| 186 | `Numbers` | `Stats` |
| 434 | `How fast your weapon attacks.` | keep |
| 435 | `The chance that a hit deals extra damage.` | `The chance that a hit is a critical hit.` |
| 442 | `How much of each incoming hit you take.` | `How much of each incoming hit is turned aside.` (only with the Damage Reduction flip) |
| 443 | `How much of the damage you deal comes back as life.` | keep |

### 4.7 Domain point lines

`Core/Scripts/Stats.cs:160-172`, shown in map and rune tooltips. Per point: Frost 4% area and 4% slow; Hex 3% critical chance and 4% damage to Cursed; Blood 2% life steal and 3% attack speed; Bone 4% projectile damage, and +1 projectile every 3 points (`Stats.cs:155-157`).

| Line | Current | New |
|---|---|---|
| 162 | `+4% area, slows 4% stronger` | `+4% Area, +4% Chill Slow` |
| 163 | `+3% critical hit chance, +4% damage to Cursed foes` | `+3% Critical Chance, +4% Damage to Cursed` |
| 164 | `heal 2% of the damage you deal, +3% attack speed` | `+2% Life Steal, +3% Attack Speed` |
| 165 | `+4% projectile damage` | `+4% Projectile Damage` |
| 169 | `, +1 projectile` | `, +1 Projectile` |
| 172 | `. Every 3 points: +1 projectile` | `. Every 3 points: +1 Projectile` |

`UI/Scripts/GMMapWords.cs:41-48`:

| Line | Current | New |
|---|---|---|
| 41 | `Socket a {Domain} rune to gain points.` | keep |
| 42 | `You have now: {...}.` / `New {Domain} skills and cards can be offered in battle.` | `Now: {...}.` / `{Domain} skills and cards are in your level-up choices.` |
| 48 | `Each point adds {...}.` | `Per point: {...}.` |
| 48 | `Bonuses unlock at 3, 6, and 9 points.` | keep |
| 51, 55 | `{n} more points` / `Not on yet. You have {n} {Domain}. {m} more points.` | `{n} more points` / `Locked. {m} more {Domain} points.` |
| 55 | `On.` | `Active.` |

Rune and Domain bonus names, rune names (`Lesser / Greater / Grand {Domain} Rune`, `RuneBook.cs:21`) and the Domain bonus sentences (`DomainRules.cs:19-30`) already use plain genre words (Chill, Curse, Bleed, Brittle, stacks, cooldown). Keep them. One touch: `DomainRules.cs:26` `takes {n} s off every cooldown` → `cuts every cooldown by {n} s` (the number stays the one the code prints).

## 5. One vocabulary, so nothing drifts again

| Use | Never |
|---|---|
| Cooldown / Cooldown Reduction | How often, Ready in, Sooner, Recharges in, comes sooner |
| Attack Speed | Swing speed, Faster swings, Faster attacks |
| Damage | hits harder, Harder, More damage |
| Area / Radius / Reach / Width | Wider, Bigger, Longer |
| Duration | Lasts, Lasts longer, Drifts for |
| Projectiles / Pierce / Bounces / Targets | One more, Lances, Bolts, Shards, Foes pierced, Extra foes |
| Knockback | Throws |
| Critical Chance / Critical Damage | More critical hits, Harder critical hits |
| Maximum Life / Life Steal / Movement Speed / Damage Reduction | More life, Tougher, Faster, Move speed, Damage taken |
| Held by / Spoils / Threat | Enemy:, If you win, Danger |

## 6. Not sure about

1. **"Spoils" or "Reward".** I picked Spoils for tone. Reward is the plainer genre word. The owner should choose; it is a one-word swap.
2. **No threat number on march fields.** The brief asked for a threat line with a level or elite marks. The march data has none, so the card shows the holder and the fight's shape instead. A real "Threat" row needs Core to expose a number first.
3. **The Keep's "Battle" row.** I do not know its wave count from the code I read, so I wrote "The last battle" rather than a number.
4. **Staff Bolt.** "Attack Time 1 s" and "-10% Attack Time" is the most honest reading (Attack Speed shortens it, Quick Hands does not), but it is the one place a card would not say Cooldown. If the owner wants one word everywhere, use Cooldown there too.
5. **Area cards show a stat name, not a number.** One Area card adds a fixed length to the base radius, and the Area stat multiplies it, so a fixed "+0.4 m" on the subtitle would be wrong for most builds. The now → next row carries the true number.
6. **"+25% Damage" is of base.** Damage cards add 25% of the skill's base each time, so the fourth card raises current damage by less than 25%. The now → next row shows the real figures. Vampire Survivors words this as "Base damage up by"; "+25% Base Damage" is the stricter wording if the owner prefers it.
7. **Red Harvest heal.** I wrote "% of Life" without confirming in `Abilities` what the 1.2% is a share of.
8. **Widths.** Character limits come from pixel widths in code, not from a render. "2 waves, then a duel" (20 characters) and "+10% Cooldown Reduction" (23) are the longest new strings; both are no longer than the longest strings in those slots today, but they need one render check.
9. **Label-keyed code.** Renaming rows touches the lookups listed in 4.2, 4.4 and 4.6 and the editor harness stand-ins. That is coder work, listed so nothing is missed.
10. **Sources.** Fandom, wiki.gg and poe2wiki refused automated reads. Rows marked "from memory" in section 2 (Last Epoch, Darkest Dungeon, Total War, Vampire Survivors "Might") are not verified. Halls of Torment terms come from player posts, not the game's own list.
11. **"Line 3 of 9"** on the map header (`GMMarchMap.cs:270`, `:497`) is outside the cards, so I left it, but "March 3 of 9" would read better.
