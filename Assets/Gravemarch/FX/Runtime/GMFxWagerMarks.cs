using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 26: the five Wager curse marks (built by GMFxArenaBuild into FX/Resources/GMFxWagerMarks.asset), in the order of
    /// GMFxArena.Ids. Read with GMFxArena.Mark(id or text).
    public class GMFxWagerMarks : ScriptableObject
    {
        public Sprite[] marks = new Sprite[0];
    }
}
