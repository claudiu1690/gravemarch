using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        internal RegentEndingSound endingSound;
        bool endingImpactMarked;
        internal void SoundRegentImpact(Enemy subject)
        {
            if (endingImpactMarked || subject!=regentE || !regentAlone || !GM.I || !GM.I.CanPlayRegentEnding) return;
            endingImpactMarked=true;
            RegentEnding.MarkImpact(endingSound);
        }
        internal Enemy FallenRegent => regentWon ? regentE : null;
        internal bool EndingHadPicks { get; private set; }
#if GM_DEBUG || DEBUG
        internal bool EndingTestStrike()
        {
            if (!regentE || !regentE.Alive || !Hero.I) return false;
            regentAlone = true;
            regentE.warded = false;
            if (regentWard) { regentWard.SetActive(false); regentWard = null; }
            return regentE.Hurt(regentE.hp + regentE.maxHp, Hero.I.transform.position, false, 0f, false, "sword");
        }

        internal Transform EndingTestTarget => regentE ? regentE.transform : null;
#endif
    }

    public partial class GM
    {
        bool freshEndingCampaign, endingResultOnMap;
        RegentEndingReceipt endingReceipt;
        internal static bool ShowingEndingResult => I && I.endingResultOnMap && GameState.Flow==FlowState.Result;

        internal bool CanPlayRegentEnding => !MarchRun.Active && attacking!=null && (attacking.stronghold || attacking.kind=="Boss") &&
            !QuickPlayActive && !AutoPilot.I && !ClipCapture.Active && endingReceipt==null;
        bool FirstRegentVictory(RunResult result) => result.won && battle && battle.FallenRegent && CanPlayRegentEnding;

        bool StartRegentEnding(RunResult result)
        {
            if (!FirstRegentVictory(result)) return false;

            endingReceipt = RegentEndingReceipt.Create(result);
            endingReceipt.Write();
            RegentEnding.Play(this, battle.FallenRegent, battle.endingSound, battle.EndingHadPicks, ToMap, FinishEnding);
            return true;
        }

        bool EndingMapReady(ConquestMap map)
        {
            endingResultOnMap = false;
            if (QuickPlayActive || AutoPilot.I || ClipCapture.Active) return false;
            if (freshEndingCampaign)
            {
                freshEndingCampaign = false;
                RegentEndingReceipt.Clear();
                endingReceipt = null;
            }
            if (RegentEnding.Active) { RegentEnding.MapReady(map); return true; }
            endingReceipt = RegentEndingReceipt.Read();
            if (!map || (!campaign.regionTaken && endingReceipt == null)) return false;
            RegentEndingWeather.LeaveBand(map);
            if (endingReceipt == null || !endingReceipt.pending || !campaign.regionTaken) return false;
            LastResult = endingReceipt.Restore(campaign);
            FinishEnding();
            return true;
        }

        void FinishEnding()
        {
            endingResultOnMap = true;
            ShowBattleResult(LastResult);
            if (!RegentEnding.Active) GMAudio.ResumeRegentMapMix(); // Continue can load a pending reward directly
        }

        void EndingAcknowledge()
        {
            endingReceipt.pending = false;
            endingReceipt.Write();
        }

        bool ReturnFromEndingResult()
        {
            if (!endingResultOnMap || GameState.Flow != FlowState.Result) return false;
            if (endingReceipt != null && endingReceipt.pending) EndingAcknowledge();
            endingResultOnMap = false;
            SetFlow(FlowState.ConquestMap);
            return true;
        }
    }

    [Serializable]
    internal sealed class RegentEndingReceipt
    {
        public int version = Campaign.SaveVersion;
        public bool pending = true;
        public RunResult result;
        // Legacy proof tools still refer to these fields.
        [NonSerialized] public List<Gear.Piece> offers = new();
        [NonSerialized] public List<string> paid = new();
        public List<string> skill;
        public List<float> share;
        internal static string FilePath => Path.ChangeExtension(Path.GetFullPath(Campaign.SavePath), "regent-ending.json");

        internal static RegentEndingReceipt Create(RunResult r)
        {
            return new RegentEndingReceipt
            {
                result = new RunResult { won = r.won, provinceName = r.provinceName, domain = r.domain, battle = r.battle,
                    siteName = r.siteName, time = r.time, level = r.level, kills = r.kills, elitesSlain = r.elitesSlain,
                    damageTaken = r.damageTaken, flasksUsed = r.flasksUsed, urnsBroken = r.urnsBroken, urnsTotal = r.urnsTotal,
                    reapKills = r.reapKills, reapIron = r.reapIron, xpFromPlaces = r.xpFromPlaces, fieldLines = r.fieldLines },
                skill = r.damageShare.Select(x => x.skill).ToList(), share = r.damageShare.Select(x => x.share).ToList()
            };
        }

        internal RunResult Restore(Campaign campaign)
        {
            result.ranks = campaign.build.RankTable();
            result.damageShare = skill.Zip(share, (s, v) => (s, v)).ToList();
            return result;
        }

        internal static RegentEndingReceipt Read() => Campaign.IsCurrentCheckpoint(FilePath)
            ? JsonUtility.FromJson<RegentEndingReceipt>(File.ReadAllText(FilePath)) : null;

        internal void Write() => Campaign.WriteCheckpoint(FilePath, JsonUtility.ToJson(this, true));

        internal static void Clear() { if (Campaign.IsCurrentCheckpoint(FilePath)) File.Delete(FilePath); }
    }
}
