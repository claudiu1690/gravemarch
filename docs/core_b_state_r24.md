# Core B state, round 24 (owner's review notes 5 and 6)

Brief: `docs/briefs/r24_review_fixes.md`. Status: **done, proven in the player** `Builds/Player_r24_coreb`
(`GMCoreBuild.PlayerR24CoreBTest`: re-renders the items, then builds). Never `Build/`. Shots: `docs/shots/round24/coreb/`.

## Note 5: "i only need to see the item on the card not the character wearing the item"
- **Cause:** `UI/Editor/GMItemRenders.cs` dressed a plain hero and framed the slot, so armour showed the neck, arms and
  shirt, and hoods the head and beard under them.
- **Fix:** the render notes what the bare body draws before the gear goes on and keeps only what the gear adds or
  replaces. No body, head or skin. Weapons were already alone.
  - All 35 items that have a model are re-rendered at all four rarities (140 pictures in `UI/Resources/GearRenders/`).
  - The 7 trinkets have no model; their cards keep the icon.
  - Every place that shows an item picture reads these files: the Armoury stash, sockets and card; the Spoils and drop
    cards; the salvage card. The 3D piece that drops out of a chest is the gear part itself, not a dressed body.
- Left as modelled: Frostbitten Grips and Hexbinder Wraps are fingerless gloves, so their own mesh shows fingertips.
  That is the item, not the hero's hand.
- **Proof:**
  - `item_renders_tempered.png`: all 35 pictures exactly as the player loads them.
  - The pause Armoury in the player (`armoury/shots/`):
    - `armoury_grid.png`: 12 hoods, helms and chests in the stash;
    - one shot per selected card, e.g. `armoury_00_witch_hunters_hood.png` (the hood alone, empty inside);
    - `armoury_01_hexed_brigandine.png`, `armoury_02_leech_knights_cuirass.png`, and the rest.
  - Test flag `-armouryshots <dir>` (`Core/Scripts/GearSwapTest.cs`).
- **For UI:** I changed your `GMItemRenders.cs` (lead's assignment). The output names and sizes are the same.

## Note 6: "the zoom out max.. is a bit lower right now?"
- **Cause:** yes, round 23 lowered it. Round 23 carried the mouse's tilt into the fully zoomed-out pitch, so any up or
  down mouse movement while turning (and any tilt left over from third person) lowered the view.
- **Fix:** the fully zoomed-out end is round 22's again (pitch 50, 44 in a duel; 16-22 m; FOV 40). The mouse still turns
  it (round 23's change), and Q/E still work. The mouse's tilt now only affects the lower zooms. `-r23tilt` keeps round
  23 for the comparison.
- **Measured** in the player: Cold Harrow, seed 1, fully zoomed out, the mouse sweeping sideways and drifting down a
  little (`-camsweep -camsweepy`). Averages over the run, camera relative to the hero's feet:

| | Pitch, avg (lowest) | Height, avg (lowest) | Ground distance | FOV |
|---|---|---|---|---|
| Round 22 camera (`zoom_r22.txt`) | 50.0 (50.0) | 13.8 m (13.2) | 11.9 m | 40 |
| Round 23 camera (`zoom_r23.txt`) | **41.0 (33.1)** | **11.6 m (9.7)** | 13.4 m | 40 |
| Round 24 (`zoom_r24.txt`) | 50.0 (50.0) | 13.8 m (13.2) | 12.0 m | 40 |

- **Pictures:**
  - `zoom_r22_left_r24_right.png`: the real round-22 build (`Build_previous/`) next to round 24, same seed, 0:14.
    The autopilot does not walk the same path in both builds, so the ground differs; the framing is the same.
  - `zoom_r23_left_r24_right_mouse.png`: with the mouse moving.
  - Clips: `clip_zoom_r24.mp4` (the mouse turns the view, the height holds) and `clip_zoom_r23.mp4`.

## Also
- At 11:00-11:20 my `CameraRig.cs` did not compile for a few minutes (a broken string in the test log line). It blocked
  the UI lane's build until I fixed it; UI confirmed their build passed after.
