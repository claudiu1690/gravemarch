using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 39 (step 7, docs/briefs/step7_build.md section 4). OWNER: the Plan lane. One table for who spawns, how many and
    /// when: crowd peak and curve, kinds and shares, captains, shrines, the Warden, elites, the surge, armies, risks and
    /// events. Seam stub (Core A): `Current` returns today's values, so nothing changes until the Plan lane fills it.
    public class BattlePlan
    {
        /// The plan of the battle running now (Battle reads it). The Plan lane sets it in Battle.Begin from For().
        public static BattlePlan Current = new BattlePlan();

        /// The plan for the n-th battle of this conquest (Battle.taken + 1) on this province. Stub: today's values.
        public static BattlePlan For(int battle, string provinceId) => new BattlePlan();

        // Event times in seconds from the start (from wake once the Opening lane lands). Today's values.
        public float captainAt = 60f, shrine1At = 105f, archersAt = 150f, act2At = 180f, wardenAt = 180f,
            captain2At = 225f, surgeAt = 240f, shrine2At = 270f, elitesAt = 315f, act3At = 315f;

        /// Crowd target alive now. `today` is Battle's own formula (the round 17-33 curve); the stub returns it.
        public virtual float TargetAlive(Battle b, float today) => today;

        /// The kind of the next horde body. `today` is Battle's own pick; the stub returns it.
        public virtual EnemyKind HordeKind(Battle b, EnemyKind today) => today;
    }
}
