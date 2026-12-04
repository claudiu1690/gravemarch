# Sorcerer main port, fix 1

## Grey staff in RUNES

`SwordView.ShowStaff` already clones the equipped staff, including its pack materials and socket overlays. The colour was lost after the preview camera rendered it. The foreground UI image used `Finish.Steel` for both heroes. In `GMMenuDressing.shader` that finish converts the render to luminance and uses it to shade grey steel, preserving only selected glow colours.

The Sorcerer foreground now uses the existing neutral live-render path. It displays the camera's RGB directly. The Knight still uses the steel finish. I traced each look from the catalogue builder through its weapon prefab to the assigned material and shader graph. All four materials have a populated `_Albedo_Map`.

| Look | Pack and staff | Battle and preview material | Pack shader graph |
| --- | --- | --- | --- |
| Hedge sorcerer | Dungeon Realms 05 | `PolygonDungeonRealms_01_A` | `Generic_Basic` |
| Grave scholar | Dark Fortress 02 | `PolygonDarkFortress_Mat_01_B` | `Generic_Standard` |
| Witch-warden | Dark Fortress 03 | `PolygonDarkFortress_Mat_01_B` | `Generic_Standard` |
| Gravecaller | Dark Fantasy 01 | `PolygonDarkFantasy_01_A` | `Generic_Basic` |

## Weapon and hero wording

The RUNES contribution line hard-coded “Your sword” for empty sockets, equipped runes and prospective socket changes. All three states now use the selected hero's weapon. For example, an empty Sorcerer staff reads “Your staff adds nothing yet.”

The RUNES, SKILLS and STATS audit also found two fallback paths. RUNES could show the default greatsword while waiting for the staff model. It now clears the old preview and labels the weapon “Staff” until the equipped staff is ready. The standalone RUNES header, shared pause header and STATS portrait caption now use “Sorcerer” when the Sorcerer's saved name is blank. The SKILLS weapon tile and details already select the staff and projectile stats for this hero.

## Teal shape in the battle capture

The hero is crossing a **Cold Harrow grave-marker pool**. A second matching pool is visible at the upper right of `battle_three_spells.png`. In `BattleBuilder`, each of the six grave markers gets a walkable `SM_Env_Spirit_Pool_01` mesh, flattened vertically beside a grave light. The six enabled scene renderers use the Dark Fortress `Soul_Water_05` material. Both heroes see this scenery.

The capture shows level 3. At 48.6 seconds the proof recorded Staff Bolt, Charnel Skull and Marrow Shards on screen. The first Bulwark card came at level 4. The 15 Bulwark activations are the total across all three battles. For both heroes, a held charge uses the same `Abilities.Tick` path and `ward_iron` effect (or `ward_iron_t2` at two charges). `Abilities.OnHit` consumes the charge, counts the activation and plays the break effects. This finding required no scene or spell edit.

## Verification

Unity 6000.6.5f1's bundled Roslyn compiler completed the real player, real player with `GM_DEBUG`, sandbox player, editor runtime and editor tools assemblies with zero errors. The fix changes C# UI code only. The supplied captures predate it. A rebuilt-player capture is still needed for visual confirmation of the staff colours. The existing `Tools/RunSorcererMarchProof.ps1` captures the starting look. The other three looks can be compared on the RUNES tab at 1, 3 and 5 Lord wins.

## Changed files

All seven source files are under `Assets/Gravemarch/UI/Scripts/`.

| File | Change |
| --- | --- |
| `GMRunesScreen.Layout.cs` | Select the foreground finish by hero and use the shared hero name in the standalone header. |
| `GMRunesScreen.Domains.cs` | Use the correct weapon noun in every rune contribution state. |
| `GMRunesScreen.cs` | Keep Sorcerer preview updates on the staff path while the model becomes available. |
| `GMRunesScreen.Sword.cs` | Hide the previous model and invalidate its preview cache when the staff is unavailable. |
| `GMMenuStyle.cs` | Resolve the saved display name and its class-specific fallback. |
| `GMPauseScreen.cs` | Use that display name in the pause header. |
| `GMPauseScreen.Pages.cs` | Use it in the STATS portrait caption. |

Report added at `docs/briefs/codex_sorc_main_fix1_report.md`.
