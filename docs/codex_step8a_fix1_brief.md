# Step 8A fix 1 (Core A), main project E:\Projects\Gravemarch, branch round37

Player shots from `Builds\Player_8A` (built from 9c8d171 + `GMStep8Seam.Player8A`) show two problems. Fix them; do
not commit (Opus commits). You cannot run Unity; Opus will.

1. **Rime Sweep's Mastery (Rime Wake) washes the screen.** `docs\step8_proof\8a\20261129_080251\knight_sword_rimesweep\bot\rimesweep.png`:
   tall translucent ice shards cover most of the battle view. `Core/Scripts/Techniques.cs` (~line 388-396) spawns nine
   `zone_frost` effects (the Hoarfrost Field's standing-ice zone) along the arc for 3 s. The brief (section 3.2 and 9.2)
   wants "a 2 m wide frost zone along the arc", "small", and the Sigil rule "dark discs under line work, so a crowd never
   whites out". Replace it with a ground-hugging, low, dark-backed frost strip: pick the flattest owned Sigil frost key
   (read `Assets/Gravemarch/FX/Sigil/FX_Sigil_*frost*.prefab` and how `zone_frost`, `zone_frost_tick`, `nova_frost`,
   `frost_hit`, `burst_frost` are built in the FX editor code; prefer one whose particles stay on the ground) and play
   at most 5 of them at a scale that covers about 2 m each. Also check every other technique's effect call in
   `Techniques.cs`/`HeroTechniques.cs` for the same risk (large, tall, white or additive effects repeated many times) and
   fix any you find. Write what you chose and why.
2. **The proof shots catch the wrong moment.** `AutoPilotStep8Knight.Capture` takes the screenshot on the frame of the
   first contact: the effect has not bloomed yet (`knight_sword_shatterblow\bot\shatterblow.png` shows no effect) and
   the opening banner ("COLD HARROW / Kill the captain...") covers the top. Change it so the shot is taken 0.15 s after a
   contact (unscaled delay is fine), only once the battle's opening banner is gone (battle time >= 12 s or the banner
   hidden: find the real signal), and prefer a contact that hit 3 or more foes; keep one shot per technique per run.
   Also add a second shot 0.35 s after the same contact (name `<id>_b.png`).

Write `docs/step8a_fix1_notes.md` and stop.
