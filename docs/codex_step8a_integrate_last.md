Implemented Step 8A on `round37` and left it uncommitted. The release is Knight-only, with all seven wave 1 techniques, Red Harvest, Marshal’s Cleave, Inventory and Look effects. The three wave 2 techniques cannot be dealt, restored or fired.

All four managed compilations passed with zero errors. Synthetic save tests passed for v1 and v2 migration, v3 reload, all five spell swaps and byte-for-byte preservation of `gravemarch_save.json.before_step8`. War Cry contributed zero life steal and a `1×` attack-speed multiplier. The owner’s save was never opened.

I fixed a Purge double-count path where Bulwark could kill an attacker during its own strike, then the strike code put it back into recovery. Purge now clears when the captain is dead, the field and queues are empty, and all calls have been raised. A mismatched death count produces a warning.

**One issue for the later Select merge:** commit `5e1562e` rejects both a v3 save at the original path and an existing `.before_step8` backup. Its storage handoff needs to accept the upgraded save and preserve that backup.

Unity import, player-build screenshots, live balance and the seeded Purge run remain for Opus. [Integration notes](E:/Projects/Gravemarch/docs/step8a_integrate_notes.md) · [Proof commands and expected results](E:/Projects/Gravemarch/docs/step8_integrate_commands.md)