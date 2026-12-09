using System;

namespace Gravemarch.Core
{
    internal sealed class MarchReward
    {
        internal MarchRun.Node territory;
        internal MarchSpoils.Kind kind;
        internal Domain domain;
        internal int pointsBefore, pointsAfter;
        internal DominionDef bonusCrossed;
        internal bool firstPoints;
        internal string runeId;
        internal bool runeAlreadyOwned;
        internal string sigil;
        internal bool sigilChoiceNeeded;
        internal Action<bool> resolveSigil;
        internal int lookIndex = -1, lordWins, bankedCards;
        internal string lookMessage;
    }
}
