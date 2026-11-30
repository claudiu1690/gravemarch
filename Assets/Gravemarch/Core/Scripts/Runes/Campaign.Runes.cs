using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Campaign
    {
        internal readonly RunePouch Runes = new();

        partial class SaveData
        {
            public List<RunePouch.Stack> runePouch;
            public string[] runeSockets;
            public List<string> runeLordClaims, runeUnseen;
        }

        void WriteRunes(SaveData data)
        {
            data.runePouch = Runes.SavePouch();
            data.runeSockets = Runes.SaveSockets();
            data.runeLordClaims = Runes.SaveLordClaims();
            data.runeUnseen = Runes.SaveUnseen();
        }

        void ReadRunes(SaveData data) => Runes.Restore(data.runePouch, data.runeSockets, data.runeLordClaims, data.runeUnseen);

        // Persist the pouch and sockets without checkpointing a battle's temporary card picks.
        internal void SaveRuneSockets()
        {
            if (!HasSave) return;
            try
            {
                var checkpoint = ReadCheckpoint(File.ReadAllText(SavePath));
                int previousVersion = checkpoint.version;
                Upgrade(checkpoint);
                WriteRunes(checkpoint);
                checkpoint.earnedDomains = build.earned;
                WriteCheckpoint(SavePath, JsonUtility.ToJson(checkpoint, true), previousVersion);
                build.bonusesChanged = false;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Campaign] could not save rune sockets: " + error.Message);
            }
        }
    }

    public partial class GM
    {
        internal void RefreshRunes()
        {
            bool fighting = battle && !battle.over && Hero.I;
            var totals = campaign.DomainPoints();
            var previous = Stats.Points;
            Stats.Points = totals;
            if (fighting)
                Build.AllowedDomains = ChosenDomains(attacking) ?? AllowedDomains(totals, attacking);
            GameState.HeroStats = Stats.HeroRows(fighting ? Hero.I : null);
            if (!fighting) Stats.Points = previous;

            GameState.DomainPoints = totals;
            GameState.Ranks = campaign.Ranks();
            GameState.DomainStats = new();
            GameState.DomainStatEach = new();
            foreach (var domain in BuildData.Domains)
            {
                GameState.DomainStats[domain] = Stats.Describe(domain, totals.TryGetValue(domain, out int points) ? points : 0);
                GameState.DomainStatEach[domain] = Stats.Each(domain);
            }
            if (GameState.Flow == FlowState.ConquestMap) PublishBattleDomains();
            if (GMUIRoot.Instance && GMUIRoot.Instance.pause) GMUIRoot.Instance.pause.Refresh();
#if !GM_SANDBOX
            if (CanSaveCampaign) campaign.SaveRuneSockets();
#endif
        }
    }
}
