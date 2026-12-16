using System;
using Gravemarch.Core;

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
        internal CardView[] skillOffers = Array.Empty<CardView>();
        internal Action<int> resolveSkill;
        internal bool skillLearned;
        internal string SkillTitle => territory.Line == 1 ? "Choose a skill" : $"Choose a {territory.SpoilSkillDomain} skill";
        internal int lookIndex = -1, lordWins, bankedCards;
        internal string lookMessage;
    }
}

internal sealed partial class GMRewardScreen
{
    internal void SubmitSpoilSkill(Func<CardView[], int> pick)
    {
        if (PageNumber != SkillPage || busy || UnityEngine.Time.unscaledTime < acceptAt ||
            openedFrame == UnityEngine.Time.frameCount) return;
        int index = pick(reward.skillOffers);
        Submit(index >= 0 ? index : reward.skillOffers.Length);
    }
}
