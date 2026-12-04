# Sorcerer look 16 (Codex): the last three skills

Same rules as `docs/codex_sorc_look15_brief.md`:
- The owner's never-swap rule for pack materials applies.
- Edit only Sorcerer files.
- Don't run Unity.

## The lead's check of the look 15 player shots

These are good now. **Don't change them:**
- Staff Bolt
- Rime Lance
- Hoarfrost
- Glacier Heart
- Witchfall
- Withering Glyph and Witherbriar
- Blood Ray
- Grave Spikes
- Marrow Shards
- Charnel Skull
- The midnight robe

`[LookPass]` still says `visible=false` for most of them even though they read clearly in the close shots, so the
floors are too strict for a 22 m view. From now on the lead judges by eye, and the floors are advisory only. Keep the
log line, but make it say `advisory` instead of failing the run, so the test exits 0.

Three skills still fail by eye:

| Skill | What `docs/shots/sorc` shows | Fix |
|---|---|---|
| Witchmark | `skill_04_witchmark_close.png`: a single tiny violet dot, about 20 px, halfway to the crowd. You can't tell it's a spell. | The seeker must read clearly at the close-shot distance: a violet core about the size of a skeleton's head, with a visible glow halo, three orbiting chips and a short violet trail behind it, plus a curse mark on the foe it hits. Use pack particles; keep the size within the approved look (no bigger than the Glacier Heart orb). |
| Bloodstones | `skill_09_bloodstones_close.png`: three thin wine slashes near foes with small pinkish dots. Nothing circles the Sorcerer; you can't see three stones. | Three wine blood-crystal stones, each about the size of a skeleton's head, clearly orbiting the Sorcerer at a steady radius, lit or glowing (`#8A2A40` body, `#4A1022` shadow, `#F0D9DE` only as a small highlight). A short wine cut and drip when a stone hits a foe. No pink dots. |
| Red Tide | Every Red Tide frame (`skill_08_redtide_close.png`, `redtide_150ms_12m.png`, `redtide_motion_*`) is a far, wide view of the whole battle. The wave is invisible; only a thin red-orange ring at the hero shows. | Fix the capture so Red Tide's close and 12 m frames frame the hero and the wave like the other skills. Make the wave read clearly as a wine blood wave rolling outward and pushing foes, using pack layers. Drop the thin red-orange ring if it's a reserved colour (pure red is reserved). |

## Report

Compile in all five configurations. Report the files you changed, and add one line per changed skill to
`docs/sorc_commands.md`.
