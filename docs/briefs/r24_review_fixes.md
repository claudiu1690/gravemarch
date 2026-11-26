# Round 24: owner review of round 23 (lead, 2026-11-23)

The owner played `Build/` (round 23) and sent 8 notes. Fix them all before step 5 round 2 (Arena). Standing rules as
in `r23_round1.md`: proof in a player build (`Builds/Player_r24_<lane>`), shots or clips of the real situation that
you check yourself, measured where a claim is measurable; tell the owning lane when you touch shared code; only Core A
writes `Build/` through `GMCoreBuild` (round 23 then moves to `Build_previous/`). Write up in `docs/<lane>_state_r24.md`.
If your lane's test build is refused by the session's permission check, stop and tell the lead; don't route around it.

## The notes, word for word, and who owns them

1. "2h sword animations are very jerky." **Core A** (Anim, two-hand IK). Find the cause (clip blending, IK popping,
   root motion, playback speed, transitions between combo steps) and fix it. Proof: a clip of the greatsword combo,
   idle to run to attack and back, in the high view and close third person; compare to round 22's greatsword.
2. "2h sword slash animations are not on point." **VFX with Core A.** The greatsword arcs don't match the blade's
   path and timing. Each arc must follow the swing's real path and appear on the swing's hit frame, for every step of
   the greatsword combo. Core A gives VFX the measured hit frames and hand paths after fixing note 1.
3. "in march, there are icons above mobs that doesn't have anything to do with the mobs.. it's confusing." **UI with
   Core A.** First find which icons these are in a March (objective arrow, place markers, edge arrows, rank markers,
   Domain or point icons, something from the Hold that doesn't belong on the road) with shots, and tell the lead
   before removing anything. Expected result: no icon floats over enemies unless it says something true about that
   enemy.
4. "i couldn't tell the mobs that don't give xp from the ones that give xp." **VFX.** The followers' faint mark
   before 6:00 is too faint. Make every follower clearly different at a glance in the high view, from 0:30, in a
   crowd, without red and without looking like the 6:00 enrage (stronger than now, weaker than enraged). Proof:
   high-view shots of a crowd that mixes road enemies and followers, Pale and Cinder, where you can point at every
   follower.
5. "The items i only need to see the item on the card not the character wearing the item. i saw this on chests and
   hoods." **Core B** (item art). Chest and hood item pictures show the body under them. Render every item alone: no
   hero body, head or skin. Check all 42 items, at every rarity, in every place an item picture appears (drop card,
   Armoury, chest, salvage). Proof: one sheet of all 42 pictures as the player shows them.
6. "the zoom out max.. is a bit lower right now ?" **Core B** (camera). Measure the fully zoomed-out view in round 23
   against round 22 (`Build_previous/`): height, distance, pitch, FOV. If round 23 changed it (likely the round-23
   "one tilt across zoom" change), restore round 22's fully zoomed-out view and keep the mouse turning there. Proof:
   the same spot, round 22 vs round 24, fully zoomed out, side by side, with the numbers.
7. "the mace animations are good but i can see a drop that comes down before the effect takes place.. i don't like
   that." **VFX.** Something falls before the mace's effect (a droplet or particle above the head). Remove it; the
   effect starts only at the impact.
8. "the mace vfx with ground cracking happens on a swing or upswing.. it should happen on a down swing or just
   hitting the ground.. looks odd right now." **VFX with Core A.** The ground crack must appear the moment the mace
   head reaches the ground on a downswing, at the head's position, for every mace swing that has a crack. Swings
   that don't hit the ground get no crack. Core A gives the measured impact frames.

## The lead checks before the owner sees it
A clip per note in the player, at the moments above; and that a sword, axe and Hold still look as in round 23.
