# Step 5: answers to Fable's questions for the lead (2026-11-22)

Read from the code (file:line under `Assets/Gravemarch`). Use these in pass 2 together with the context pack.

1. **Colours already taken.**
   - Domain card colours (`Core/Scripts/BuildData.cs:109-117`): Iron #6FA8E8 blue, Frost (0.35, 0.8, 1) ice blue,
     Hex (0.72, 0.35, 1) violet, Blood (0.95, 0.12, 0.16) red, Ash (1, 0.4, 0.1) orange. Bone has no entry and falls
     to (0.85, 0.9, 0.75) bone white. Gear glows per Domain match these (`GearLooks.cs:49-66`).
   - Domain VFX: Frost ice blue, Hex violet (0.62, 0.24, 1), Blood red; Iron effects are orange (1, 0.44, 0.07), not
     the blue of the Iron card.
   - Pale Court grave tell: **sickly green** glint #6A9A46 / #B8DC8A and green motes #8FC46A (`FX/Editor/GMFxSpawn.cs:205`).
   - Cinder Host rift tell: orange #E8561A / #FFB868, embers #FF7A24.
   - Warning glow on elites, captains and bosses: HDR red (2.6, 0.1, 0.05) on the weapon and the striking hand
     (`Core/Scripts/Enemy.cs:201, 443-455`).
   - **So both of pass 1's enrage candidates clash:** green is the Pale Court's grave tell; violet is Hex.
2. **Sigils:** 5, one per Domain (`Battle.cs:989`): Iron Oath, Winter's Breath, Black Verdict, Red Tide, Bone Storm.
   The boss (The Pale Keep) gives no Sigil: it pays a relic plus a choice of 3 gear pieces.
3. **Harrowmark today:** 5 Lord, 6 Elite, 7 Treasure, 1 Home, 1 Boss (20 provinces).
4. **Domain points to cards:** an unlock, not a weight. Cards can come from every Domain you have points in, plus Iron
   always, plus the attacked province's Domains (`GM.cs:279-289`, filter in `Build.cs:112-176`). Within that pool the
   weights are fixed. Points = held provinces plus gear (gear capped at +8).
5. **Gear rarity:** odds by gear tier 1-4 (`Gear.cs:307-322`): T1 Worn 75% / Tempered 25%; T2 35 / 50 / Lordly 15;
   T3 10 / 45 / 40 / Ancient 5; T4 0 / 30 / 50 / 20. Champions drop one step up; boss rarity 1, 2, 2, 3. `Gear.Tier` is
   not tied to the campaign yet (a test switch, default 1). It also scales enemy health and damage. Province depth
   changes enemy strength only, not loot.
6. **The boss province** is a normal Hold that ends in a duel against **the Colossus** (1.6 times a lord's health).
   No special battle.
7. **Camera:** in third person the mouse turns it freely. From half zoom up the mouse aims and Q/E turn it (the owner
   asked in step 5 for the mouse to turn it when fully zoomed out too). High view: pitch 50, FOV 40, 16 m (22 m in
   crowds, 13.5 m in a duel). So the camera can face any way in an Arena.
8. **Enemy kit:** enemies are whole Synty prefabs, not Sidekick bodies. Armoured skeletons are Synty's
   FantasySkeletons 03-05 presets. No code puts Sidekick gear parts on enemies today. Tier kit therefore means other
   prefabs or a new kit step.
9. **The level-up picker pauses the battle** (time scale 0, `GM.cs:167`).
