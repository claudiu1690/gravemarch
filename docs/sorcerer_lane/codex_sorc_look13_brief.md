# Sorcerer look 13 (Codex): look 12 made most skill effects invisible

Same rules as `docs/codex_sorc_look12_brief.md` and `docs/codex_sorc_brief.md`. Work only in this lane. You may read
main (`E:\Projects\Gravemarch`) but never write there. No junctions. Don't run Unity; the lead builds and captures.

## Hard rule: main's shared files are off-limits

Look 12 edited `FxPool.cs` and `KnightFxLimits.cs`. Those are main's files, the Knight uses them, and another session
is changing them in main right now. The lead has put main's current versions back in the lane. **Don't edit `FxPool.cs`,
`KnightFxLimits.cs`, `KnightFx*.cs`, `GMCoreBuild*.cs` or any other non-Sorcerer file.** If the Sorcerer needs
`PlayAuthored`, `Map` or similar logic, copy it into a Sorcerer file, such as a new `SorcererFxAuthored.cs` in
`Sandbox/`. `KnightFxSources.Source` may keep its two optional Sorcerer fields (`excludedLayers`, `scaleCap`); nothing
else.

## What the lead saw in the look 12 player shots (`docs\shots\sorc\skill_*_close.png`)

Before look 12, every skill had a visible effect. After look 12:

| Skill | Shot |
|---|---|
| Staff Bolt | Nothing visible but a tiny violet hex star on one skeleton. No bolt, trail or halo. |
| Rime Lance | Only a 10-pixel blue speck at the staff. No spear, chips or streak. |
| Hoarfrost Field | Nothing at all: no crystals, no field. |
| Glacier Heart | Fine: cluster, darts and crust all show. Keep. |
| Witchmark | Only a flat, unlit violet diamond mesh mid-air. No seeker glow, orbit or chips. |
| Witchfall | The close capture is a far, wide shot of the whole battle with no strike visible. The camera framing is wrong as well as the effect. |
| Blood Ray | Fine (fix-11 band, hue 349.7, sat 63%). Keep. |
| Bloodstones | Three flat **pale-pink** slabs. Pink is forbidden, and they're flat, unlit plates with no glow, cuts or drips. |
| Grave Spikes / Red Tide / Glyph / Skull | Check against the earlier approved looks; don't regress them. |

The `[LookPass]` numbers hid this: `touched` was 0.01–1.6% on almost every skill, and `solid` read about 22% on every
skill, which can't be right if touched is under 2%. The probe is broken.

## Do this

1. **Find why pack particle layers don't render or don't play** at the capture moment in the player. Likely causes:
   - pack materials whose shaders aren't URP-compatible or are stripped from the player build;
   - authored burst times or start delays pushing everything past the capture moment;
   - `playOnAwake` off with no `Play()`;
   - layers parented and scaled to zero;
   - `excludedLayers` catching the main layers.

   Compare with how main's current `FxPool.cs` plays pack layers for the Knight (which shaders it keeps, which it
   swaps, and when it calls play). Every skill must show an effect at least as visible as before look 12, now with the
   authored layering.
2. **Pink is forbidden.** Bloodstones must be wine/blood (`#8A2A40` body, `#4A1022` shadow, `#F0D9DE` only as a
   small highlight) and lit or glowing like a blood crystal, not flat unlit plates. Check no other skill renders pink
   or magenta.
3. **Witchmark:** the seeker must read as a glowing violet projectile with its orbit or chips, not a bare flat
   diamond.
4. **Fix the capture:**
   - Witchfall's close shot must frame the strike at the same distance as the others.
   - Fix the `[LookPass]` solid metric.
   - Add a visibility floor: the test fails a skill if touched at the peak is under 0.4% for single-target skills or
     under 1.5% for area skills, or if no effect pixels fall within 3 m of the skill's target point.
   - Log `[LookPass]` as before, plus `visible=<true|false>`.
5. Compile in all five configurations. Report the files you changed (none may be non-Sorcerer except
   `KnightFxSources.cs`) and add one line per skill to `docs/sorc_commands.md`.
