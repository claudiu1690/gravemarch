## Lane D3

- `VariantsCinderwickScorch.Build()` adds Cinderwick, Ashfall Forge and Soot Wharf to `Battle_Cinderwick`, plus Scorchmoor and Ashen Down to `Battle_Scorchmoor`. Run after the base builders and exterior passes. The two base roots are empty and retain the saved arena lighting.
- Ashfall Forge puts a bellows, smelters, chimneys, anvils and molten troughs beyond the rim. Soot Wharf replaces the outer town with a dark channel, a continuation of the north street across a bridge, piers, grounded wrecks, a dock crane and burned warehouses. Ashen Down lays an ochre surface over the exterior ground and puts a broken stone ring in front of a dead tree line and staggered ridges.
- The builder saves four `Dec6_D3_*` surface assets beside the two scenes. Keep them with the scenes when handing off. Their references survive reruns.
- The offline C# 9 compile passed against Unity 6000.6.5f1 and the existing editor helper assemblies, using the specified `ArenaVariant` API. All 39 owned Synty references and the five dealer names were checked on disk.
- `VariantsCinderwickScorch.Shots()` uses the north-facing Camera C rim pose and writes five 1920×1080 PNGs to `Logs/variants_dec6`. Review the northern landmark framing, water glints, ash apron and gate approaches in these stills. Unity scene generation and captures are for the lead's Unity pass.
