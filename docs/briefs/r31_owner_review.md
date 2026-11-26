# Owner review of round 30 (2026-11-24), collected by the lead

Played `Build/` (round 30, 16:02). The owner said "don't start on it now"; more notes may follow. Nothing started.

## Notes (owner's words, then what they mean)
1. "the Regent doesn't have an arm when he walks"
   One of the Regent's arms disappears (or isn't drawn) in his walk animation; check the PaleRegent model on every
   clip, not only the attack frames.
2. "has a odd glow on his body but not on his head wtf .. looks like the texture is wrongly colored"
   His body glows and his head doesn't: likely round 30's ivory self-light (0.05) or a material applied to the body
   meshes only. The whole model must read as one material.
3. "after the first wave of enemies.. i was sitting.. waiting for another wave.. doing nothing"
4. "the enemies need to come at all times"
   In the Pale Keep, after the first court wave the hero waits with nothing to fight. Enemies must keep coming
   all the time (no gaps), not in widely spaced waves.
5. "when i hit the regent looks like i'm pushing him.. moving him.. don't do that"
   Hits (knockback) move the Regent. Bosses must not be pushed by hits.
6. "the platform where the regent is, is missing textures on the side and on the last step"
   The Pale Keep dais has untextured sides and an untextured top step.
7. "something is keeping me from activating the sigil . i need to click / press r a few times to activate it ."
   The Sigil input (click / R) often doesn't fire on the first press. Check input handling (UI eating the click,
   cooldown, a state gate) in all battles.
8. "the archers are fleeing outside the zone"
   Archers kite away and leave the playable area. They must stay inside the field's edge.
9. "if i tilt the camera way up, i can see under the ground. we don't want that"
   Camera pitch limit: tilting up lets the camera dip below the ground plane. Clamp it so it never goes under the
   ground (all battlefields).
10. "I did a hold map. there's no incentive to move at all.. everything is happening at the start.. there's no point
    to move. and i think ok.. it's a HOLD map.. but it looks like i have a road and i can go somewhere.. we need
    solutions for this also"
    Holds: nothing pulls the player across the field; all the action happens at the start corner, and the road
    suggests a destination that doesn't exist. Needs a design answer (Fable options).
11. "gallow heath - there are some square green stuff on the ground.. they are perfectly square. thats not good"
    Gallows Heath: perfectly square green patches on the ground (likely the place-slot markers or the grave glow
    decals); must be removed or made organic.
12. "gallow heath - there's a seam in the sky.."
    A visible seam in the Gallows Heath sky (skybox/sky dome UV seam).
13. "gallow heath - the tree in the middle is floating. there's no strings to hold the items coming from the tree"
    The central gallows tree floats above the ground, and the hanging cages/bodies have no ropes or chains.
14. "gallow heath - if i get close to the tree, it disappears"
    The tree vanishes when the camera gets close (near-clip or camera-occlusion fade too aggressive).
15. "Domains for this battle - make them like this - click one activate click again deactivate . right now it's a
    fucking confusing mess on how to select those"
    The Domain row must be a plain toggle: click a Domain to switch it on, click again to switch it off (at most
    three on).
16. "the elite demon at the end of the march was stuck in textures"
    A demon elite at the March's end was stuck inside scenery (spawn point inside geometry, or navigation).
17. "when you kill a lord and you already have a sigil equiped.. it says take it's sigil but nothing happens.. it's
    confusing ? how to i switch sigils ? maybe i don't want to switch ?"
    Taking a Lord's Sigil while carrying one: the prompt says "take its Sigil" but nothing visible happens; there is no
    clear choice between keeping yours and taking the new one. Needs a clear swap choice.

"that's the whole review" (2026-11-24).

Correction to note 10 (owner, 2026-11-24): "no.. the road was leading somewhere, i said that the road was pointless".
The road does lead somewhere; the problem is that it serves no purpose in the battle. The Rounds answers this by
putting the grounds along the road and bringing the Lord in by it (r31_rounds_spec.md), not by hiding the road.
