# Owner review of round 37 (2026-11-27), collected by the lead

Played `Build/` (round 37 step 6, 05:25). Owner chose "review first, go": fix these before step 7.

## Notes (owner's words, then what they mean)
1. "there's no music in main menu"
   The title/main menu plays no music. Likely broken by round 37's music voice/ducking change.
2. "on the last swing with a mace, the textures brake on the character. this is new. fix it"
   The mace combo's last swing (the finisher) makes the hero's textures break up (flicker/tear/wrong material). New
   since round 37: suspects are the removed rim pass in `BodyLight.cs`, the finisher VFX, a material swap on the
   finisher, or the HUD life change in `Hero.ResetForBattle`. Find the cause; don't guess.
3. "there's no swing sound or any sound on the enemies when they attack especially captains / elites / etc"
   Enemy attacks are silent, worst on captains, elites and other big enemies.
4. "enemies have no sounds at all"
   No enemy sound of any kind (voices, hits, footsteps, deaths). Round 37 turned enemy grunts/footsteps/weapons DOWN;
   the owner meant quieter, not gone. Bring them back at a level under skills and music.
5. "music volume is extremly low in battles"
   Battle music far too quiet everywhere (round 37 aimed to make it audible in the Pale Keep).
6. "losing a battle sends you back with none of that battle's levels and adds skulls to bordering provinces; - this
   doesn't work.. i seen a extremely breif red highlight on the one that i lost to.. but nothing else.."
   After a real loss the owner saw only a brief red flash on the lost province: no visible skulls, no clear message.
   Check the real loss path in the player (not the forced-loss proof); fix whatever doesn't work, and make the result
   obvious: what you lost (level back to N), which provinces gained a skull and what that skull means, with the
   skull badges staying visible on the map. If no province qualifies (no bordering same-Domain province), say so in
   plain words.
7. "the UI of the conquest map i don't like.. looks like you are ... afraid to use hover or CLICK on the ... domain
   points to see what they bring to the table... put fable on this."
   Redesign the conquest map UI (Fable). Hover and click on Domain points and bonuses must show what they give.
8. "redwater gate is fine but there's no textures if i turn back from where i start.. it's just ..the textures end"
   Redwater Gate: behind the starting point the ground and dressing stop. Extend the field so no edge shows.
9. "needs sound for when we drink a flask and when a flask has recharged."
   Two new sounds: drinking a flask, and a flask charge coming back.
</content>
</invoke>
