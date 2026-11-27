using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 39 (step 7, docs/briefs/step7_build.md section 3). OWNER: the Opening lane. The quiet opening of a battle:
    /// wanderers, the startle, the alarm and the wake. Seam stubs (Core A): today's behaviour, 14 bodies at the start and
    /// the clock running from the first frame.
    public partial class Battle
    {
        /// Called from Begin on a Hold (and a Lord province) where the 14 opening bodies used to spawn.
        void OpeningBegin()
        {
            for (int i = 0; i < 14; i++) SpawnOne(false);
        }

        /// Called from Update every battle frame just before `time += dt`. Return false to hold the battle (the clock, the
        /// director and the rest of the frame) until wake; Battle then publishes and returns.
        bool OpeningTick(float dt)
        {
            GameState.BattleWoke = true;
            return true;
        }
    }
}
