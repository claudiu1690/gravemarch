namespace Gravemarch.Core
{
    public partial class Hero
    {
        bool TryStartBolt()
        {
#if GM_SANDBOX
            if (!MarchRun.Active) return false; // The training harness owns manual casting.
#endif
            var bolt = Battle.Build?.attack;
            return intent.attack && bolt != null && bolt.cd <= 0 && SorcererCombat.Active &&
                SorcererCombat.Active.CastSpell(bolt);
        }
    }
}
