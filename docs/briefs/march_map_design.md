# The march map: design (Fable, 2026-11-30)

**Design only. Phase-2 brief for `UI/Scripts/GMMarchMap.cs`.** Mockup: `docs/mockups/march_map.html` (fork after
battle 1). Names, rewards and wave counts are examples; the game's logic fills in its own. Sprites were listed and
viewed on a contact sheet; nothing is rendered in Unity yet.

## 1. The route on the war-hide
- One road runs up the hide from Gallowgate (south) to the Pale Keep (north): one anchor per step.
- A step that is reached **opens into two nodes**, 280 px apart, either side of its anchor. Steps ahead show one
  quiet node on the road.
- The 20 province rings, chips and tags are off. The hide is dimmed to about 60%; only the road is lit.
- Test march: 4 anchors. Full game: 9 on an S-shaped road (battle, battle, Lord, battle, battle, Lord, battle, Lord,
  Pale Keep; about 3 minutes each, 27 in all).

## 2. Nodes
- **Battle, open:** iron octagon socket, crossed swords, pale glow, name and reward beside it.
- **Lord, open:** spiked ring, helm, red, the Lord's name.
- **The Pale Keep:** the largest ring, castle mark, red, lit and named from battle 1.
- **Taken:** gold socket, gold flag. **Current:** the last taken node, with "You stand here."
- **Ahead, not open:** dark recess, dim mark of its kind, no glow, "A Lord waits here". No padlocks.
- **Road not chosen:** fades to a bare recess.
- Roads: taken solid gold, the two open roads pale dashes, ahead thin dots. No arrowheads. Red is only for Lords and
  the Regent.

## 3. The fork and its cards
Two cards, left and right of the hide, each tied to its node by a thin bronze line. Heading: **CHOOSE YOUR NEXT
BATTLE**, then "Battle 2 of 4 · then a Lord · then the Pale Keep". Pointing at a card or its node turns frame, node
and road gold, and YOUR BUILD previews the gain. Click the card or node, or press 1 / 2. No confirm box.

```
BATTLE                     BATTLE                     LORD BATTLE (red)
BLACKFEN                   CINDERWICK                 GRAVEN HOLLOW
Battlefield  Marsh road    Battlefield  Forge town    Battlefield  Bone pits
Enemy        The dead      Enemy        Demons        Enemy        The dead
Length       8 waves       Length       8 waves       Lord         Osric the Ossuary King
If you win   +2 Hex        If you win   +2 Blood      Length       6 waves, then the duel
Hex goes from 0 to 2.      Blood goes from 2 to 3.    If you win   Greater Bone Rune, +1 Bone
[ MARCH TO BLACKFEN ]      Red Thirst switches on.    Bone goes from 2 to 3.
                           [ MARCH TO CINDERWICK ]    [ FIGHT OSRIC ]
```
The Lord row is only on Lord cards. No ranks, no "next at" teasers. The Pale Keep has no fork: one centred card,
button **STORM THE PALE KEEP**.

## 4. Between battles (under 3 seconds without control)
1. Last wave dies: a 1.2 s line over the field, "BLACKFEN TAKEN · +2 Hex". No results screen.
2. 0.4 s fade to the hide. The node turns gold and the road draws to the next two nodes (0.5 s).
3. The cards are clickable from the first frame; the drawing never blocks input.
4. Pick: 0.4 s fade into the battle.

RUNES (G) and SKILLS AND STATS (Tab) are optional buttons. Nothing else opens by itself.

## 5. Death and restart
Same hide, no new scene. The road stays as marched; the node where you fell carries a red skull token. One centred
panel:
```
YOU FELL AT GRAVEN HOLLOW
Battle 3 of 4 · wave 5 of 6 · Osric the Ossuary King
Level 11 · Frost 1 · Hex 2 · Blood 0 · Bone 2
Kept: Lesser Hex Rune            (only if something is kept)
[ MARCH AGAIN ]   [ MAIN MENU ]
```
MARCH AGAIN has focus (Enter, R, A) and starts battle 1 at once. A win uses the same panel: "THE PALE KEEP HAS
FALLEN", with the march time.

## 6. Specs (1920×1080; x, y, w × h)
- Heading 560, 22, 800 × 112. Cards 40, 160 and 1420, 160, 460 × 684. YOUR BUILD 40, 868, 460 × 190. Buttons
  1420, 880 and 1420, 962, 460 × 64. Card picture 404 × 176: a render of that battlefield.
- **Panels** = `GMMenuStyle.Panel`: `Box_Large_Parchment_01` tinted Iron `#191B1E`, grain, `Frame_Box_Medium_02` in
  IronTrim `#75797F`; focus trim Gold. **Buttons:** `Frame_Bar_Large_05` + `_Background`.
- **Battle node** 108: `SPR_DarkFantasy_Ring_Small_12_Variant_01` + `_Background`,
  `SPR_DarkFantasyMenus_Icon_Swords_01`. **Taken** 92: same socket, `ICON_DarkFantasy_Map_Flag_01_Clean`.
- **Lord node** 104: `SPR_DarkFantasyMenus_Frame_Ring_03`, `Icon_Helmet_01`. **Pale Keep** 136: `Frame_Ring_07`,
  `ICON_DarkFantasy_Map_Home_01_Clean`. **Death token** 44: `ICON_DarkFantasy_Map_Skull_01_Clean` in `Frame_Diamond_02`.
- Rule `Line_Horizontal_02`; key badge `Sigil_Diamond_Medium_01`; Domain marks are the game's own icons.
- **Colours:** Parchment `#F1E3C2`, Muted `#BDB7AA`, Bronze `#B98C58`, Gold `#F2C25A`, Lord red `#FF6E5D`, Domains
  from `GMMenuStyle.DomainInk`. No flat fills.
- **Fonts:** the kit's display and body faces. Card name 37, panel title 30, body 27, caption 24; nothing smaller.
- **Roads:** 6 px on a 12 px dark underlay, dashes 16 / 11; ahead 4 px dots at 32%.
- Frame the hide so its top edge sits 150 px below the screen top, for the heading.
- First: an editor render of this state and of a Lord fork, beside the mockup, for the owner's OK.

## 7. Questions for the owner
1. **How much road is shown ahead?** A: every step's kind (battle or Lord), names hidden until the fork (my pick).
   B: only the next two nodes, like Brotato. C: the whole web with names, like Slay the Spire.
2. **What does the fork before a Lord offer?** A: two Lords, each with its own rune (my pick). B: one fixed Lord.
3. **The hide during the march:** A: dimmed, only the road lit (my pick). B: full colour, as today.
