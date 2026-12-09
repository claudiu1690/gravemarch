## Lane D4

- **Cinder Seat** keeps its forge court as the base look. Slag Steps takes the north road into stepped basalt benches with lava falls, cranes and chains under deep amber haze. The Sanguine Stair sends the same road into three temple flights with basalt buttresses, a bronze gate, banners and amber braziers.
- **Chained Ring** keeps its original look as the base. Wyrdmouth replaces the great ring with two rock arches. The stalactites mount to sampled arch undersides. Raised basalt shelves enclose a chasm lit in sulphur gold `#D8C040`.
- **Thornwald** keeps its original look as the base. Hagsbrake gives the wood a cluster of stilt huts, suspended cages and cauldrons with sulphur witchfire in thicker olive mist.
- **Ironmaw** keeps its quarry as the base. The Weighing Yard replaces the quarry giant with a beam balance and hanging pans, counting houses, tithe carts, sacks and brass lanterns.

All five alternate looks use existing Synty prefabs and the builders' visible ground meshes for placement. Scene generation checks the new mesh bounds against the fight rim and checks for scenery colliders. Alternates hide the old combined shadow proxies because those meshes include removed landmarks. The base variants keep the authored scene lighting and empty hide lists.

Run `Gravemarch.WorldEditor.VariantsDemonSeats.Build` after the arena and scenery builders and after importing D1's shared component. Then run `Gravemarch.WorldEditor.VariantsDemonSeats.Shots` for nine stills under `Logs/variants_dec6`. The shots use an intermediate Camera C zoom to frame the landmarks. Unity scene generation and visual review at the far zoom and all camera edges are pending.

Offline Roslyn compilation with C# 9 and the project's cached Unity 6000.6.5f1 editor references succeeded with zero errors and zero Lane D4 warnings, using a temporary stub of D1's supplied API. Static checks found all 46 Synty prefab paths, four scene paths and nine dealer names. The Cinder north-road extensions overlap the existing treads in the builder geometry.

References consulted in Claude's read-only game development wiki include Gravemarch, Gravemarch Reuse Kit, and Art Direction and Style Guides.
