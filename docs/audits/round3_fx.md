# Round 3 lane B · Older skill masks

Source scope is A13 and E04 in the pack materials audit and item 9 in the round brief. The tables use effect keys so each entry can be traced through the Sigil or Brushwork prefab and its Step 8 copies. Generated masks live in `Assets/Gravemarch/FX/Textures`. Material names, rune asset GUIDs, particle timing, scale, gradients and colour settings carry forward.

## All In 1 textures

| Former `Shapes/` input | Gravemarch mask | Effects |
|---|---|---|
| `Impact41.png` | `T_Round3_FrostStar`, irregular radial ice flash | Brushwork `lance_cast`, `frost_hit`, `frozen_snap` |
| `ImpactToon.png` | `T_Round3_FrostSpikes`, three tapered shards | Brushwork `frost_hit`, `frozen_crust` |
| `Smoke17.png` | `T_Round3_DustPuffs`, four soft lobed puffs in the existing 2×2 layout | Brushwork Frost cast, missile, hit and frozen effects. Sigil bone burst tiers, Lord and Regent spikes, altar smoke, reliquary mist, urn and spawn dust. The same input also feeds arena, gate, chest, portal, pursuit and weapon impacts, including the Step 8 Bonebreaker, Gravequake, Rimestomp and Dooming Blow layers that use them. |
| `Splash10.png` | `T_Round3_Droplets`, four curved drops in a 2×2 sheet | Brushwork `hex_cast`, `missile_hex`, `curse_hit`, `curse_mark`, `ward_blood`, `burst_blood` |
| `Splash27.png` | `T_Round3_Splatter`, asymmetric radial splash | Brushwork `curse_hit`, `burst_blood` |
| `Spiral3.png` | `T_Round3_Spiral`, widening curved band | Brushwork `hex_cast`, `missile_hex`, `curse_mark`, `zone_hex`, `zone_hex_end` |
| `Fire12.png` | `T_Round3_FlamePuffs`, four bent flames in a 2×2 sheet | Sigil `altar_wake`, `altar_awake`, `altar_pact`, `altar_pact_due`, `regent_blade`, chest open, rift and Cinder entry effects, demon portal and close |
| `Fire14.png` | `T_Round3_FlameTongue`, tall curved flame | Brushwork `zone_hex` and its tick and end |
| `Circle14.png` | `T_Round3_Ripple`, uneven soft annulus | Brushwork `zone_hex_tick` |

## Synty HUD textures and extracted glyphs

The ring, triangle, cross and box inputs below use the `SPR_FX_DarkFantasy_Sigil_` filename prefix and have a matching `T_Round3_` mask. Each mask has its own outline or finial layout.

| Former input | Authored shape | Sigil effects |
|---|---|---|
| `Ring_Small_01` | Light ring with three finials | `bone_cast`, `horde_recede`, frost missile and tiers, `spark`, `ward_blood_t3` |
| `Ring_Medium_02` | Ring with four diagonal finials | Frost cast, lance, missile, missile tiers and evolution, `frozen_crust`, Frost zone tiers, Hex missile tiers |
| `Ring_Medium_03` | Ring with four cardinal finials | Blood and Iron casts, Blood ward tiers, Harvest tiers, Iron bursts, `dash`, `fissure` |
| `Ring_Medium_04` | Double ring with cardinal tips | Hex missile and tiers, Hex zone tiers, `curse_mark` |
| `Ring_Large_01` | Double ring with three tips | `burst_hex`, `curse_hit`, Lord bone and Sigil drop, orb and take |
| `Ring_Large_03` | Broad thin seal with compact finials | Frost hit, snap, burst, nova and zone tiers and end, `harvest` and tiers |
| `Ring_Large_05` | Heavy double seal | Hex zones and end, Lord duel ring and end, `lord_bone`, `lord_sigil_drop` |
| `Triangle_Medium_01` | Fine inverted triangle | Hex cast, `curse_mark`, `missile_hex_t3`, Blood cast |
| `Triangle_Medium_02` | Inverted triangle with a lower tip | Frost nova, zone, tiers and end |
| `Triangle_Medium_03` | Broad inverted triangle with an upper tick | Frost and lance casts, frost missile tier 3 and evolution |
| `Cross_Medium_01` | Crossed strokes with diamond tips | Frost and Bone hits, Frost, Hex and Iron bursts, `spark` |
| `Box_Medium_03` | Square and marked inner ring | Iron ward and tier 2 |
| `Box_Medium_04` | Diamond and inner ring | Bone cast, missile and hit, Iron cast, Lord Bone cast |
| `Box_Medium_05` | Square with extended corners | Legacy Iron variant material. The current Iron ward builder uses the 03 version. |
| `Box_Medium_06` | Nested squares | Hex zone, tiers and end, Lord bone and Sigil drop, orb and take |
| `ICON_DarkFantasy_Status_Cursed_02_Clean.png` | `T_Round3_Cursed_02_Clean`, eye outline with iris and slit | `curse_hit`, including Step 8 Bolt hit and Dooming Blow fallback |
| `ICON_SM_Env_Rune_Rounded_01_Dungeon.png` through `05` | Five original line glyphs assembled into `T_Runes` (4-frame strip), `T_RuneBand` (8-glyph ribbon), `T_RuneRing` (8-glyph seal), and `T_ShrineRunes` (12 glyphs with dots) | The strip feeds Hex missiles, Regent witchbolt and Hexed, horde recede and the Lord's Sigil orb. The band feeds Blood and Iron wards, Blood burst and Harvest. The seal feeds Frost and Hex zones and ticks, `fissure`, `duel_ring` and `harvest_t3`. Shrine runes feed shrine and altar effects and Regent Grave Circle. |

Step 8 applies these masks to its owned material copies, including Glyph's Sigil fallback, Bolt, Crimson Aegis, Bulwark, and the War Cry and Red Tide ring variants. The authored glyphs keep their atlas coordinates and retain the texture names used by the pool's ground alignment.

## Meshes and regeneration

The audited authored renderers use project meshes. The spike clusters and urn shards already come from the bone spike builder. Hovl slash pieces on the Regent and vendor beam and glyph candidates in Step 8 use the pack renderer materials in their builders. The altar prefab is measured for emitter placement. This pass replaces zero meshes.

`Gravemarch.CoreEditor.GMRound3Fx.Run` repaints the four shared rune textures, rebinds the audited texture slots on Gravemarch FX materials, and regenerates the Step 8 copies. It logs progress with `[Round3Fx]`. The regular FX builder, Places, Regent and Step 8 generation also resolve the authored masks. Unity regeneration and the skill-bot review are pending the lead's run.
