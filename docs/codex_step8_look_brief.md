# Step 8, lane LOOK (copy E:\Projects\Gravemarch_lanes\rules, branch round37)

You build section 7 and section 9 of `docs/briefs/step8_build.md` (Fable's build brief): effects, sounds, cards, belt,
Build Sheet and icons for step 8's skills. Read the whole brief once (sections 1, 2, 3.2, 3.5, 4.2, 4.3, 5, 7, 8, 9,
10 and 11) and the seam commit (`git log -3`; `docs/step8_seam_notes.md`). **NO whirlwind** (lead's change): no
whirlwind render or key.

## Files you own
Everything in `Assets/Gravemarch/FX/` (new prefabs and materials under `Assets/Gravemarch/FX/Step8/`),
`Audio/GMAudio.cs`, `GMAudio.Events.cs`, `GMSoundBank.cs` (and what builds it), new clips under `Audio/Clips/`
(SpellLayers), the card and belt UI files `UI/Scripts/GMCard.cs`, `GMLevelUpScreen.cs`, `GMBuildSheet.cs`,
`GMSkillSlot.cs`, `GMSkillTip.cs`, the icon keys; new files `Core/Editor/GMStep8Look.cs`, `Tools/Step8Look*.ps1`.
Do NOT touch `Core/Scripts` (the Knight and Sorcerer lanes call your keys; until you land a key their call plays the
fallback key of the 9.2/9.3 tables), the Inventory files, `GMUIRoot.cs`, `GameContract.cs`. Pack files are never
edited: copy the prefab and its materials into `FX/Step8/`, then change the copy (9.1 "How to recolour").
How FX keys are registered today: read how the Sigil set (`Assets/Gravemarch/FX/Sigil/`, `FX_Sigil_<key>`) and the
`k_*` keys are registered and played through `FxPool`; register the new keys the same way, so a lane's
`FxPool`/FX call with the new key finds it.

## This run, part 1: Gate 0 renders (write the tool; Opus runs it)
`GMStep8Look.RenderGate0` (batchmode safe or play mode): (1) the teal bolt check: the copied `FX_Sigil_missile_hex`
recoloured to corpse-light teal sRGB 0.15, 0.85, 0.70 over a near-black core, as cast flash, flight, hit and burst, in
a crowd of 80 from the battle camera, with Rime Lance, Witchmark, a red captain, a magenta enraged body and pale gold
lit ground in frame, in act 1 and act 3 light; it must read apart from Frost ice blue, Bone grave-green, the green
"Better" mark `#58E0A0` and Set green `#7BD650` (if not, shift the shade and log it; the name stays teal). (2) every
pack prefab marked "not seen" in 9.2 and 9.3 (struck pack-style bolt rows excluded), rendered once at its use (scale,
colour, battle camera and close) on one contact sheet per skill, with its fallback beside it. Log
`[Gate0] <key> <prefab> ...`. Sheets to `docs\step8_proof\gate0\look\` in this copy. Real battle light, never grey.

## This run, part 2: the work, with the Gate 0 picks as data
Build every key of 9.2, 9.3 and 9.4 (whirlwind row excluded) with the rules of 7.1 (Domain colours; Blood alpha-blended
dark wine, `BloodDeep` 0.52, 0.015, 0.03 reference, never additive or bright; no bright red on hero effects; dark discs
under line work; repeat-every-second effects at most two particle systems; `FxPool.Budget` 220). A prefab that fails
Gate 0 switches to its fallback through one table. Sounds of 7.2 (cue id = skill id, round 36 layer set
`r36_<id>_body`, `_impact_a`, `_impact_b`, `_tail` under `Audio/Clips/SpellLayers/`, owned Gamemaster pack only; find
the named files and the "name not found yet" ones by searching the pack; the round 38 mix holds; the bolt is the
quietest skill cue). Cards, belt, Build Sheet (7.3): the attack's cards with the attack's name and icon and neutral
frame; Mastery/Capstone/Evolution frames that exist; no "Marshal's" for the Sorcerer, no "bolt" for the
Knight-Marshal; Fervour "Faster attacks"; Build Sheet first row the attack with its cards, then six skills, title the
hero's name; icons for every new skill and the bolt from `Assets/Synty/InterfaceDarkFantasyHUD/Sprites/` (list them).
Text fits at 1920x1080 and 1280x720.

## Part 3 (after Opus resumes you): the proofs of section 7 "Proofs" (FxPool peak with Bolt Storm in a crowd of 110,
frame time vs round 39, `-soundlog` per new cue, player shots and videos). Write the runners now.

Then write `docs/step8_look_commands.md` and `docs/step8_look_notes.md` and stop.
