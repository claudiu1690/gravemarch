# VFX state, round 21 (FX lane): the Warden's chest as loot

Owner (via the lead): "the chest needs to open with an effect, the item drops down and it will automatically be picked up by
the player so the player knows he looted something. after that, the chest needs to fade out."
For Core B (owns the chest part of `Battle.cs`). Status: built and rendered in the editor; not wired by Core B yet; not seen in a
player. Never built the player.

Run: `Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxR21Preview.All` (build the loot effects, then the four takes).
`GMFxLootBuild.BuildOnly` builds only these prefabs; `GMFxBuild.Build` also builds them.

## For Core B: one call replaces the chest, the beam and the walk-over pickup

```csharp
// Battle.cs, where the Warden falls (today: FxPool.Play("chest", ...) then DropGear(c, toHero))
Gravemarch.FX.GMFxLoot.Loot(
    chestPos,                                   // on the ground
    Quaternion.LookRotation(Flat(heroPos - chestPos)),   // the chest's front (+Z, the latch) faces the hero
    Hero.I.transform,                           // the item homes on him
    rarity,                                     // 0 Worn, 1 Tempered, 2 Lordly, 3 Ancient (the piece's rarity)
    domain,                                     // the piece's Domain (null = none); used at Ancient
    itemModel,                                  // what drops: see below (null = a cloth bundle)
    null,                                       // where it lands (default 1.6 m from the chest toward the hero)
    () => { GearPickup?.Invoke(); /* banner, ledger, sound */ });   // runs when the item reaches the hero
```
- **Do not also play Core's `chest` prop**: the chest is part of `chest_open` (Synty Dark Fantasy `SM_Prop_Chest_01`, which has a
  separate lid, 1.3 m wide at scale 1 — the old prop was the Dark Fortress chest played at 1.4).
- **The pickup is automatic** (the owner's request): no walk-over, no `PickupActive` wait. Remove `pickupFx` / `gear_beam`
  and the "Walk over the piece to take it" banner text; the beam now shows only while the item lies on the ground (0.65 s).
- `itemModel`: for a weapon `GearLooks.I.Weapon(item.look).prefab`; for armour, helm, gloves and boots the family's first part
  (`GearLooks.I.Find(item.look).parts[0]`, a Sidekick part: the API re-centres it and fits it to 0.75 m); for a trinket, null
  (a small cloth bundle, `loot_item_default`). The API instantiates its own copy and destroys it at the pickup.
- The vault chest (Treasure provinces, `Battle.cs` ~line 910) can use the same call.
- Prewarm (once per battle with a Warden): `chest_open`, `chest_fade`, `loot_land`, `loot_beam`, `loot_streak`, `loot_pickup`, 1 each.
- Nothing to tick: the call creates one small driver object (`[GMFxLoot]`) that runs the timeline; it is destroyed with the scene.

### Timeline (seconds from the call; constants in `GMFxLoot`)
| t | What |
|---|---|
| 0.00 | the chest stands closed (`chest_open`) |
| 0.12 | the lid bursts open: a flash, a ring of dust, light spills up out of the chest in the rarity colour, motes rise; a soft glow on the ground. Ancient adds crimson flame tongues and crimson embers |
| 0.35 | the item rises straight out of the chest (to about 1.8 m), turning, then arcs down toward the hero |
| 1.10 | it lands lying flat (`loot_land`: a small ring and dust); `loot_beam`: a thin vertical beam in the rarity colour, a ground glow and a pulsing glint over it |
| 1.75 | the beam goes; the item streaks to the hero's chest (homing, 0.28 s, shrinking, leaving a short trail of motes: `loot_streak`) |
| 2.03 | `loot_pickup` bursts at the hero (flash, a ring, motes) in the rarity colour; **`onPickedUp` runs here** |
| 2.30 | `chest_fade`: the open chest dissolves from the top down with a thin burning edge in the rarity colour, sinking a little, dust at its base |
| 3.75 | the chest is gone |

### Rarity colours (colour only, never shape)
The swing finishes of round 20 (`GMFxSwing.Palette`), brighter for light: Worn dull grey, Tempered steel, Lordly ember-gold rim,
Ancient the Domain colour (`GMFxWeaponHook.DomainTrail`, mixed with `GearLooks.DomainGlow`) plus crimson fire in the chest.

### Pieces (if Core B wants its own timing)
`GMFxLoot.Open(pos, rot, rarity, domain)` returns the held chest; `GMFxLoot.DropItem(chestPos, land, hero, rarity, domain, model,
onPickedUp, delay, pickupAfter)` (pickupAfter < 0 = wait for `GMFxLoot.Pickup()`); `GMFxLoot.Fade(openFx, rarity, domain)`.
`GMFxLoot.Clear()` drops everything (scene change; the driver calls it).

## Effects and budget
| Key | Contents | Particles |
|---|---|---|
| `chest_open` | the chest body and lid as mesh particles (`Gravemarch/FX/PropDissolve`, the Synty atlas, lit by the main light and ambient); the lid closed, at -45 degrees for 0.035 s, then open at -112; flash, light spill (upright beam), ground glow, 7 motes, 6 dust; Ancient: 3 crimson flames, 8 crimson embers | 3 meshes + 16 (27 at Ancient) |
| `chest_fade` | body and lid dissolving (particle R drives the dissolve), sinking 0.12 m/s; up to 8 dust and 10 motes | 2 meshes + 18 |
| `loot_land` | ring decal, 4 dust | 5 |
| `loot_beam` | upright beam, ground glow, pulsing glint | 3 |
| `loot_streak` | a head glow and world-space motes left along the path (45 per metre, max 40) | up to 41 |
| `loot_pickup` | flash, flat ring, 8 motes | 10 |
| `loot_item_default` | Synty `SM_Prop_Sack_03` (the trinket's stand-in) | mesh |
Once or twice a battle; no lights, no shadows, shared materials (tinted by property block), pooled.

## Shots (`docs/shots/round21/vfx/`)
One take per rarity in Vesper Abbey: the hero 4 m from the chest, ten skeletons standing off, the whole `GMFxLoot.Loot` call.
Items: Worn = a helm (the first helm family's part), Tempered = `axe_B`, Lordly = `sword_B`, Ancient (Blood) = `sword_D`.
- **Still sequences** (11 moments: closed, lid bursts, light spills, item rises, arcs, landed with beam, streak to the hero,
  pickup burst, chest dissolving, almost gone, gone): `sequence_<rarity>_close.png` and `sequence_<rarity>_high.png`
  (war-table camera); single frames `<rarity>_close/still_<n>_<moment>.png`, `<rarity>_high/still_*.png`.
- **Clips:** `clip_<rarity>_close.mp4`, `clip_<rarity>_high.mp4` (rarity = worn, tempered, lordly, ancient).

What I tuned from the first renders: the chest was near-black (it took only the main light; the abbey is lit by torches), now lit
like the scene's props (URP lit: main light, Forward+ point lights, ambient); the dissolve's burning edge read as white blotches
and the chest was gone in under a second, now a thin ember line and a 1.45 s dissolve; the lid flash, the ground glow and the
pickup flash were large white blobs at Tempered, now smaller and dimmer.

Open points:
- Sound (lid thud, a soft chime on landing, a pickup tick) is not this lane's.
- The beam is thin from the war-table camera (it reads by its glint and the item); widen `fin_beam` in `GMFxLootBuild` if wanted.
- At Worn the light is dim grey by design (the brief's Worn: "almost just moved air"); the item and the motion carry it.

## Chest readability from the war-table camera (lead, after Core B's clips)
- **Size by zoom:** `GMFxLoot.Loot(..., float scale = -1)`, a new last parameter. Left out (or <= 0) it is taken from the camera:
  `GMFxLoot.ScaleForZoom(CameraRig.I.Zoom01)` = 1 close in, **1.4 above zoom 0.6** (smooth from 0.5 to 0.7), so Core B's call needs no
  change. Pass a number to force it. The chest, lid, light, beam (so the beam is 1.4x thicker and taller), landing ring, streak,
  pickup burst and the item all scale; the landing point Core B passes is used as is. `GMFxLoot.Open(..., scale = -1)` too; `Fade`
  keeps the open chest's size.
- **Rim and under-glow in the rarity colour from the first frame:** the chest shader has a rim light (`_Rim` 0.9, colour = the
  rarity's mid colour by property block), and `chest_open` has a soft under-glow decal (`fin_under`, 2.6 m) while closed and
  open; `chest_fade` fades it out over 0.9 s.
- **Fixed (Core B's note):** `onPickedUp` now runs at the end of the streak even when there is no item model.
- Core B delays the chest 1.0 s after the Warden's death and holds the level-up cards during the sequence (its side; no change here).
- Shots: `chest_high_before_after_tempered.png` (top: before, scale 1; bottom: after, 1.4 with rim and under-glow; closed, open,
  landed beam), the full sequences `chest_high_before_tempered.png` and `chest_high_after_tempered.png`, frames
  `tempered_high_scaled/still_*.png`, clips `clip_tempered_high_scaled.mp4`, `clip_tempered_close_scaled.mp4`.
- The ground glows under and inside the chest are shallow boxes now (0.4 m): the first renders painted the chest's inside white.

## Places on the field (Core C, `docs/core_c_state_r21.md` section 4)
Built in `FX/Editor/GMFxPlaces.cs`; all Sigil/ prefabs at scale 1, no scripts, no lights, shared materials.

| Key | Core C plays it | What | Life / budget |
|---|---|---|---|
| `urn_break` | as now: at the urn's feet when it breaks (`FieldPlaces.BreakUrn`) | 10 clay shards (lit, Bone shader in clay colours) thrown out, 5 puffs of grave dust, a pale soul wisp rising and thinning out with four motes (the XP) | 2 s; 20 particles |
| `shrine_dark` | **new call:** at each shrine spot from 0:00, `FxPool.Play("shrine_dark", spot, Quaternion.LookRotation(camFwdFlat), 1f, 900f)`, in place of the `Ring(..)` LineRenderer; at the wake `FxPool.Stop(it, 0f)` then `shrine_circle` as now | the same rim, ticks and runes as `shrine_circle` drawn cold and dim (slate grey over a dark disc), the runes worn and broken, turning very slowly, a cold mote now and then: clearly asleep; the wake lights the same circle in gold | held; 5 particles |
| `altar_wake` | as now, at the altar's foot when the Warden falls | a crimson flash, a crimson ring running out to the altar's 1.7 m, six flame tongues catching along the altar top, 12 sparks, a puff of dark smoke | 2.5 s; 23 particles |
| `altar_awake` | **new call:** right after `altar_wake`, `FxPool.Play("altar_awake", altar.pos, Quaternion.identity, 1f, 900f)`; `FxPool.Stop(it, 0f)` when a pact is made (it can replace the LineRenderer ring and the point light) | held: low crimson fire along the top, slow embers, the crimson ring and a glow on the ground | held; up to 19 particles |
| `altar_pact` | as now (the blood pact) | the ring draws in to the altar, runes flare on the ground, a shaft of crimson light and a flare of flame rise from the top, embers, the fire gutters out in smoke | 2 s; 26 particles |
| `altar_pact_due` | **new key:** for the Pact of the Due play this instead of `altar_pact` (one line: `k == "due" ? "altar_pact_due" : "altar_pact"`) | the same in ember-gold | 2 s; 26 particles |
| `reliquary_guard` | **new call:** at the Reliquary's chest when the camp is placed, `FxPool.Play("reliquary_guard", reliquary.pos, Quaternion.identity, 1f, 900f)`; `FxPool.Stop(it, 1.5f)` when the camp wakes | a dim slate ring marking the camp (4.6 m), a low, slow cold shade of mist inside it (pre-warmed, there at 0:00), a warm glow on the ground at the chest, a few gold motes rising off it | held; up to 28 particles |

The altar effects are sized to Synty Dark Fortress `SM_Prop_Altar_01` at Core C's scale 1.1 (2.4 m wide, top at 0.73 m, measured at
build time). Note for Core C: the Reliquary's two braziers (`SM_Prop_Brazier_01` at 1.1, 1.6 m to each side) are larger than the
chest and hide it from low angles (see the close still); from the war-table camera they frame it.

Shots (`docs/shots/round21/vfx/`): `places_<take>_close/still_*.png` and `places_<take>_high/still_*.png` for urn, shrine (dormant,
waking, awake), altar_blood and altar_due (asleep, wakes, burning, awake held, pact, pact shaft, after), reliquary; frame
sequences beside them; clips `clip_places_<take>_close.mp4`. Render: `GMFxPlacesPreview.All` (or `.AllWithChest` with the loot chest).

## Files
- New: `FX/Shaders/GMFxPropDissolve.shader`, `FX/Runtime/GMFxLoot.cs` (the API and its driver), `FX/Editor/GMFxLootBuild.cs`
  (meshes `M_LootChestBody`, `M_LootChestLid`; textures `T_LootBeam`, `T_LootGlint`; materials `Loot_*`; the 7 prefabs),
  `FX/Editor/GMFxR21Preview.cs`.
- Changed: `FX/Editor/GMFxBuild.cs` (Sigil() also calls `GMFxLootBuild.BuildAll()` and `GMFxPlaces.BuildAll()`).
- Places: `FX/Editor/GMFxPlaces.cs`, `FX/Editor/GMFxPlacesPreview.cs`.
- Noted: Core A changed one line in `FX/Runtime/GMFxWeaponHook.cs` (round 21: the arc uses `SwingCall.dir`). Kept as is.
