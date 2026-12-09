## Lane A

- Floating battle damage and HUD health use compact `k` and `m` values. Critical hits keep their size and colour and drop the exclamation mark.
- Fresh and continued battles enter at full HP after start-level and passive bonuses. The Lord duel refills HP when the Lord enters. Old march checkpoints can still load and their saved HP is ignored.
- The march route marks the current position, dims unavailable territories and pulses the available markers in ember gold. The heading calls out a Lord only when one is on offer. Mouse, keyboard and D-pad focus share the field card and hover audio. A choice flares for 0.24 seconds as the others fade, then the existing travel transition begins.
- The dealer is untouched. Unity Play Mode, the build and visual review are pending.

## Lane C

- **Blackfen**. Temporary probes sample the visible peat, bank and water at each exterior prop's center and at the corners of large footprints. Props sink into the sampled surface and unsupported placements are discarded. The four causeways taper into reed-fringed shallows with stepping stones. Dark teal-green distance fog starts at 68 m in camera depth, with low Synty swamp mist drifting around the island.
- **Vesper Abbey**. The lane, graveyard and backdrop trees are seated on the visible ground after placement. Trees with unsupported footprints are removed.
- **Cinderwick**. A continuous rolling ash apron and offset bands of ruined masonry, chimneys and rocky ridges break up the far view. The street yards have carts, rubble, fences and ember braziers. More ruined houses fill the midground. Chimney smoke and warm haze provide depth. All new dressing is beyond the rim.

| Scene | Rebuild method | Render method |
| --- | --- | --- |
| `Battle_Blackfen` | `ArenaBlackfen.Build` | `ArenaBlackfen.Shots` |
| `Battle_VesperAbbey` | `ArenaVesper.Build` | `ArenaVesper.Shots` |
| `Battle_Cinderwick` | `ArenaCinderwick.Build` | `ArenaCinderwick.Shots` |

Run each method with `Tools/RunUnity.ps1 -Method <method>`. The three shot methods now include eight `camc_rim_*` views at Camera C's far zoom, with a 37.5-degree pitch and 58-degree FOV. Output goes to the existing `Logs/arena_blackfen/work`, `Logs/arena_vesper/work` and `Logs/arena_cinderwick/work` folders under the selected `GM_ARENA_PASS` (defaults to `pass1`). The existing player audit accepts `-camc Blackfen,VesperAbbey,Cinderwick`.

Offline C# 9 compilation against Unity 6000.6.5f1's cached Editor references returned zero errors and zero warnings in Lane C. All 23 checked Synty prefab paths resolved. Camera projection math places the far edge of the Blackfen fight floor at 62.2 m eye depth for nominal Camera C far zoom. The lead still needs to rebuild and inspect the sweep and gameplay for surface contact, road transitions, horizon coverage and the clear duel floor.

References consulted in Claude's read-only game development wiki include the Gravemarch hub and Art Direction and Style Guides.

## Lane B

- The Chained Ring keeps its basalt floor, carved seams and chained landmark. The floor seams are static paint. The builder no longer attaches the burn component or adds seam lights and sparks.
- Thornwald keeps the lantern-lit wood and low, collider-free briar. The builder no longer attaches the slow component. The shared camera check enforces the half-metre fight-floor limit without field exemptions.
- Ironmaw keeps the weighing-yard slabs, crane, cages and quarry golem. Four interior fences and their blockers are gone. The spawn layout uses four cardinal mouths and feet, six distributed rifts and six archers patterned after Cinder Seat and fitted to the circular court. Core has no field-specific wave or count overrides for these three fields.
- The three circular arenas have supported stairs and landings that end in rockfalls. Ironmaw's grounded quarry rails end at ore spills. Cinder Seat keeps its court paving and markers, with supported bridges reaching the throne dais to the north and collapsed furnace gates on the three other roads. Slag banks, ruins, chains, braziers, steam and distant cliff silhouettes fill the exterior.
- Rebuild methods for the lead are `ArenaRing.Build`, `ArenaThornwald.Build`, `ArenaIronmaw.Build` and `R35FieldSeat.Build`. The current scene files predate the builder changes. Regeneration, camera edge review and in-game movement and wave checks are pending in Unity.
