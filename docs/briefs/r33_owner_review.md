# Owner review of round 32 (2026-11-25), collected by the lead

Played `Build/` (round 32, 12:58: The Rounds for Holds).

## Notes (owner's words, then what they mean)
0. "Looks like hold emberford is the old hold"
   Emberford's Hold ran the old rules (no place slots there), so it played like round 31.
1. "the shrine has spawned almost at the starting position in Hold emberford"
   On Emberford the shrine appears next to the hero's start; it should be a place to go to.
2. "hold emberford - the warden has a weapon but it's attached to the back of his hand"
   The Warden's weapon is parented or offset wrong: it sits on the back of his hand, not in his grip.
3. "the info banners need to sit a bit more up, they are blocking my vision"
   The centre banners (and lines) sit too low over the battle; move them up.
4. "the altar.. it says to sit on the altar but the character is clipping inside the altar"
   The altar's prompt says to stand on it, but the hero stands inside the mesh. Stand point or collider is wrong.
5. "hold vesper abbey - the xp shrine has an odd glow on the characters while sitting inside it"
   Inside the shrine's ring the characters (hero and enemies) take an odd glow: the ring's light or effect lights the
   bodies, not only the ground.
6. "hold versper abbey - the whole map is basically impossible. is tiny and it too hard.. i killed the captain and
   instantly the warden spawned."
   Vesper Abbey's Hold is too small (36 x 35 m inside the round 31 fences) and too hard; the grounds chain with no
   breath (captain done, Warden lit 2 s later).
8. (added while watching the test run) "some of the sword are orientate with the part the cut sideways, we might need
   to rotate them on some of the creatures"
   On some creatures the sword's edge faces sideways, so the flat leads the swing. Fix each creature's attach rotation
   (same pass as note 2). Sent to Core A for round 33.
7. "no.. i don't like this style of hold at all. it's like an arena.. but it's impossible. we need to revert back to
   what it was and we can talk about it later"
   **Decision: The Rounds is rejected for now.** Holds go back to how they played before (round 30/31 rules, round 30's
   Vesper Abbey field). The Hold design is to be talked about later; nothing new is designed until the owner asks.
