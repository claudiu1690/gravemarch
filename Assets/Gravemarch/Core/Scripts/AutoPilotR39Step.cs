#if GM_DEBUG
namespace Gravemarch.Core
{
    /// Round 39 (Opus Core A): the whole-step proof. `-r39steplose N` makes the stock -autotest bot stand passive in its
    /// N-th attack (no moves, rolls or flasks) so it loses that battle to the enemy, then carries on with the conquest.
    public partial class AutoPilot
    {
        int stepAttempt;
        bool stepPassiveNoted;

        int StepLose => int.TryParse(Arg("-r39steplose"), out var n) ? n : 0;

        void StepBeginAttempt(int attempt)
        {
            stepAttempt = attempt;
            stepPassiveNoted = false;
        }

        bool StepPassive(Hero hero)
        {
            if (StepLose <= 0 || stepAttempt != StepLose || GameState.Flow != FlowState.Battle) return false;
            if (!stepPassiveNoted)
            {
                stepPassiveNoted = true;
                Note($"R39 step: attack {stepAttempt} stands passive to lose on purpose (level {Battle.Build?.level}, HP {hero.Hp:F1})");
            }
            return true;
        }
    }
}
#endif
