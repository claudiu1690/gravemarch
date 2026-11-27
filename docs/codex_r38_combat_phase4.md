Phase 4 (small, layout only). Core A ran after2 and looked at every frame: note 2 is fixed (no dither, soft dust, torso
alternation 0.474% vs light 0.705%), note 8 is accepted (seated rocks, upright trees, road ends at the camp gate), note 6
works. One polish on the defeat panel (`after2\loss_gain\...\loss_02_cold_harrow\loss_map_15s.png`): the body text
starts right against the panel's left frame (no inner margin) and the panel's bottom ornaments/frame run off the bottom
of the 1600x900 screen; the last line ("battle.") sits on the bottom frame. Give the text the same inner padding as the
game's other framed panels (about 24-32 design units each side), keep the whole panel including its corner ornaments
inside the screen with a margin above the bottom edge, still clear of the legend, the right province sheet and as few
province tags as possible, at 1600x900 and 1920x1080. Change only the panel layout code. Do not rebuild; update
docs/combat_state_r38.md in two lines and stop.
