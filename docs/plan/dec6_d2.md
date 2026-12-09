## Lane D2

- **Gallows Heath / Brandholt.** Brandholt puts a burned farmstead beyond the north rim. Synty beams form the windmill's broken sails and barn frames. Scorched stakes with iron staples, palisade, banked smoke and small amber embers dress the yards. Burned pyres and singed vegetation stand in for haystacks because the installed packs have no haystack prefab.
- **Keep Terrace / The Pale Causeway.** The terrace's stair feet lead onto supported broken bridge spans, with pale pennants at the landings. The bailey and enclosing keep give way to a cold, mist-filled ravine and a single ruined tower on a far abutment.
- **Rimewatch / Hoarfell.** Synty's snow mountain meshes form the frozen cascade and ice spires. Damaged statues sit partly below the sampled snow surface, with drifting snow over the exterior banks. The rim, lanes and snowy fight floor stay in place.
- The saved scene starts with its base province selected. Each alternate owns its exterior dressing and uses Lane D1's `ArenaVariant` for its hide list, light and fog. New props use the existing Synty materials. The builders sample visible ground meshes with temporary probes and reject any hide target that contains a collider.

After staging is copied in and the other scene builders have run, invoke `Gravemarch.WorldEditor.VariantsHeathTerraceRime.Build`. Then run `Gravemarch.WorldEditor.VariantsHeathTerraceRime.Shots` with graphics enabled. It writes one Camera C still per name under `Logs/variants_dec6` using the existing output junction helper. The shot pose is held constant within each arena pair.

The three scene paths, six exact dealer names, and 35 Synty prefab paths resolved. Offline C# 9 compilation used Unity 6000.6.5f1's cached Editor references and Lane D1's staged component. The baseline and D2 build both succeeded with 113 existing warnings and zero errors. Unity scene generation and the six rendered stills are pending. Review the landmark silhouettes, road connections, prop contact, chasm depth and frame edges across the camera sweep in Unity.

References consulted in Claude's read-only game development wiki include the Gravemarch hub, Gravemarch Reuse Kit, Art Direction and Style Guides, and Shape Language and Silhouettes.
