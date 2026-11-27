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
#if GM_DEBUG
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

        internal bool CanPlayRegentEnding => attacking!=null && (attacking.stronghold || attacking.kind=="Boss") &&
            !QuickPlayActive && !AutoPilot.I && !ClipCapture.Active && endingReceipt==null;
        bool FirstRegentVictory(RunResult result) => result.won && battle && battle.FallenRegent && CanPlayRegentEnding;

        bool StartRegentEnding(RunResult result)
        {
            if (!FirstRegentVictory(result)) return false;

            // Reserve the offer UIDs in gear.json even if the relic was previously collected.
            Gear.Save();
            endingReceipt = RegentEndingReceipt.Create(result, spoilChoice);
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
            // Gear.Add saves before the receipt acknowledgment. A quit in that gap must never pay twice.
            if (endingReceipt.offers.Any(p => Gear.Find(p.uid) != null))
            {
                EndingAcknowledge();
                return false;
            }
            spoilChoice.Clear();
            spoilChoice.AddRange(endingReceipt.offers);
            spoilSource = spoilChoice.FirstOrDefault()?.source ?? "";
            GameState.SpoilsChoice = spoilChoice.Select(Gear.View).ToList();
            LastResult = endingReceipt.Restore(campaign);
            lastLoot = string.Join(", ", LastResult.gearFound.Select(v => v.title));
            FinishEnding();
            return true;
        }

        void FinishEnding()
        {
            endingResultOnMap = true;
            ShowBattleResult(LastResult);
            // The relic is already in gearFound. Only the three actual choices may be indexed by ChooseSpoil.
            if (spoilChoice.Count > 0) GameEvents.SpoilsOffered?.Invoke(spoilChoice.Select(Gear.View).ToList(), true);
            if (!RegentEnding.Active) GMAudio.ResumeRegentMapMix(); // Continue can load a pending reward directly
        }

        void EndingAcknowledge()
        {
            endingReceipt.pending = false;
            endingReceipt.offers.Clear();
            endingReceipt.Write();
        }

        void EndingSpoilChosen()
        {
            if (endingResultOnMap && endingReceipt != null && endingReceipt.pending) EndingAcknowledge();
        }

        bool ReturnFromEndingResult()
        {
            if (!endingResultOnMap || GameState.Flow != FlowState.Result) return false;
            if (spoilChoice.Count > 0)
            {
                GameEvents.SpoilsOffered?.Invoke(spoilChoice.Select(Gear.View).ToList(), true);
                return true;
            }
            if (endingReceipt != null && endingReceipt.pending) EndingAcknowledge();
            endingResultOnMap = false;
            SetFlow(FlowState.ConquestMap);
            return true;
        }
    }

    [Serializable]
    internal sealed class RegentEndingReceipt
    {
        public bool pending = true;
        public RunResult result;
        public List<Gear.Piece> offers;
        public List<string> paid, skill;
        public List<float> share;
        internal static string FilePath => Path.ChangeExtension(Path.GetFullPath(Campaign.SavePath), "regent-ending.json");

        internal static RegentEndingReceipt Create(RunResult r, List<Gear.Piece> choices)
        {
            return new RegentEndingReceipt
            {
                result = new RunResult { won = r.won, provinceName = r.provinceName, domain = r.domain, battle = r.battle,
                    siteName = r.siteName, time = r.time, level = r.level, kills = r.kills, elitesSlain = r.elitesSlain,
                    damageTaken = r.damageTaken, flasksUsed = r.flasksUsed, urnsBroken = r.urnsBroken, urnsTotal = r.urnsTotal,
                    reapKills = r.reapKills, reapIron = r.reapIron, xpFromPlaces = r.xpFromPlaces, fieldLines = r.fieldLines },
                offers = new List<Gear.Piece>(choices), paid = r.gearFound.Select(v => v.uid).ToList(),
                skill = r.damageShare.Select(x => x.skill).ToList(), share = r.damageShare.Select(x => x.share).ToList()
            };
        }

        internal RunResult Restore(Campaign campaign)
        {
            result.ranks = campaign.build.RankTable();
            result.damageShare = skill.Zip(share, (s, v) => (s, v)).ToList();
            result.gearFound = paid.Select(Gear.Find).Where(p => p != null).Select(Gear.View).ToList();
            return result;
        }

        internal static RegentEndingReceipt Read() => File.Exists(FilePath)
            ? JsonUtility.FromJson<RegentEndingReceipt>(File.ReadAllText(FilePath)) : null;

        internal void Write()
        {
            string path = FilePath, staging = path + ".tmp";
            File.WriteAllText(staging, JsonUtility.ToJson(this, true));
            if (File.Exists(path)) File.Replace(staging, path, null);
            else File.Move(staging, path);
        }

        internal static void Clear() { if (File.Exists(FilePath)) File.Delete(FilePath); }
    }
}
