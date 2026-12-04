# Sorcerer sandbox fix 2 (Codex): visual problems found in the player-build shots

Same rules as `docs/codex_sorc_brief.md`. The player build works and every spell logs `missing=0`, but the lead's
review of `docs\shots\sorc\skill_*.png` and `bolt_*_runes.png` (1920x1080, 22 m top-down camera) shows that many
effects don't read as `docs/briefs/sorcerer_design.md` specifies. A layer count is not proof. For each skill,
compare what is on screen with the design's layer table, find out why each layer is missing, tiny, wrongly tinted or
gone before the capture (scale, lifetime, sorting, alpha, URP material, parent at the wrong place, wrong capture
moment), and fix it. Read the PNGs yourself. You can view images.

## Found (lead review, 2026-12-01)
1. **Staff Bolt:** a flat, opaque teal disc. There is no dart, no smoke tail, and no rune-colour tail. With two runes
   (`bolt_2_runes.png`) it looks the same as with none. The design says a teal dart, a smoke tail and rune-coloured
   tail, hit arc and burst (section 7 table). The bolt must also read in a crowd.
2. **Withering Glyph:** no drawn rune and no thorns are visible in `skill_05_glyph.png`. The design wants the
   `Runes_Inner` letters on the ground, readable from the 22 m camera, with the thorns springing.
3. **Blood Ray:** no beam is visible, only bright red blood splats. The beam must read, and the splats must be the
   design's dark wine (`#5A1426`), not stock red. Stock red is reserved for elites, captains, bosses and Lords.
4. **Red Tide:** tall, flat, saturated crimson-pink flame cones. That is too close to reserved red and to enrage
   magenta, and it reads as cartoon flames. Follow the design's "crown of liquid splashes" in dark wine.
5. **Bloodstones:** bright red shards. Use the design's tint.
6. **Glacier Heart:** only a thin blue outline ring shows. That is a generic ring, which the owner bans. The orb and
   its ice darts must show.
7. **Grave Spikes** and **Marrow Shards:** almost nothing is visible in their shots.
8. **Charnel Skull:** a grey smoke puff, and the skull itself doesn't read.
9. **Every shot:** a faint pale scribbled ground decal (like scratched lines) shows near the bottom centre of every
   capture, at about (900, 850) in 1920x1080. Find out what it is. If it is a Sorcerer layer left behind (for
   example the glyph), fix its lifetime; if it is arena dressing, say so.
10. **Captures:** make sure each `skill_*` frame is taken when that skill's main layer is at full size (per-skill
    capture delay), and that the camera framing includes the effect. Add a second, closer frame per skill at about
    12 m (`skill_XX_<name>_close.png`).
Rime Lance, Hoarfrost Field and Witchfall look right. Keep them as they are.

## Then
Write the code so it compiles (the lead builds and runs it). In `docs/sorc_commands.md`, list each fix with its cause
in one line. Report what you changed and any design layer that you think can't be made to read, with the reason.
