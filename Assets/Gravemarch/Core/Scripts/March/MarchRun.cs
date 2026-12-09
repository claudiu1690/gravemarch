using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class MarchRun
    {
        internal static int Waves(bool lord) => lord ? (ReviewFlags.LordDuel ? 2 : 3) : 4;
        internal static bool Active => checkpoint != null || preview != null;
#if GM_SANDBOX
        internal static readonly bool TestRequested = HasFlag("-marchtest");
        internal static bool HasFlag(string name) =>
            Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
#endif

        internal enum StepKind { Battle, Lord, Keep }
        /// One territory of the run, as the deal made it (saved whole in the checkpoint).
        [Serializable]
        internal sealed class Territory
        {
            public int line, slot, field, points;
            public Domain domain;
            public string name, scene, lord;
            public bool cinder, elite, closed;
            public string runeId, captain;
        }

        internal sealed class Node
        {
            internal readonly string Name, Scene, Faction, Lord, RuneId, Captain;
            internal readonly Domain Domain;
            internal readonly int Points, Line, Slot;
            internal readonly bool Elite, Keep;
            internal bool Rune => !string.IsNullOrEmpty(RuneId);
            internal readonly MarchLand.Field Field;

            internal Node(Territory t)
            {
                Name = t.name; Scene = "Battle_" + t.scene; Faction = t.cinder ? "Cinder Host" : "Pale Court";
                Domain = t.domain; Lord = string.IsNullOrEmpty(t.lord) ? null : t.lord;
                Elite = t.elite; RuneId = t.runeId ?? RuneBook.ForLord(Lord)?.Id; Captain = t.captain;
                Keep = t.line == Steps; Field = (MarchLand.Field)t.field; Line = t.line; Slot = t.slot;
                Points = Keep ? 0 : Lord != null ? 3 : t.points;
            }

            internal StepKind Kind => Keep ? StepKind.Keep : Lord != null ? StepKind.Lord : StepKind.Battle;
            internal string Enemy => Faction == "Cinder Host" ? "Demons" : "The dead";
            internal int FirstEmptySocket()
            {
                for (int i = 0; i < RuneBook.SocketCount; i++)
                    if (RuneBook.Socketed(i) == null) return i;
                return -1;
            }
            internal int Gain => Points;
            internal Campaign.Province Province(int step) => new Campaign.Province
            {
                id = Scene + "_" + step, name = Name, battleScene = Scene, faction = Faction,
                battle = Keep ? "Boss" : "Arena", kind = Keep ? "Boss" : Lord != null ? "Lord" : "Battle",
                stronghold = Keep, lordName = Keep ? "The Pale Regent" : Lord ?? "", domain = Domain,
                // Open the field's Domain in the card pool before the reward is earned.
                pointsA = Domain, amountA = 1
            };
        }

        /// Nine lines of battles toward the Pale Keep (docs/briefs/march_territory_map.md): win any territory of a
        /// line and the whole line is yours, so every territory of the next line is open.
        internal const int Steps = 9;
        internal static int Choices(int step) => MarchLand.Count[step + 1];
        internal static bool Offered(int step, int side) => !checkpoint.deal[MarchLand.Index(step + 1, side)].closed;
        internal static int AvailableSlot(int step, int preferred)
        {
            int count = Choices(step);
            preferred = Mathf.Clamp(preferred, 0, count - 1);
            for (int offset = 0; offset < count; offset++)
            {
                int slot = (preferred + offset) % count;
                if (Offered(step, slot)) return slot;
            }
            throw new InvalidOperationException($"Line {step + 1} has no unused arena.");
        }
        internal static Node NodeAt(int step, int side) => NodeAt(checkpoint, step, side);
        internal static Node NodeAt(Checkpoint run, int step, int side) => new(run.deal[MarchLand.Index(step + 1, side)]);
        internal static IReadOnlyList<Territory> Deal => checkpoint.deal;

        [Serializable]
        internal sealed class Checkpoint
        {
            public List<int> path = new();
            public List<Territory> deal = new();
            public int cleared, bankedPicks, paleRoster, hostRoster;
            public float hp; // Legacy save field. Battle entry uses the hero's current maximum life.
            public float battleSeconds;
            public bool finished;

            internal bool InBattle => !finished && cleared < path.Count;
            internal bool Valid()
            {
                if (path == null || deal == null || deal.Count != MarchLand.Spots || path.Count > Steps || cleared < 0 ||
                    path.Count - cleared is < 0 or > 1 || (!finished && cleared == Steps) ||
                    bankedPicks < 0 || !float.IsFinite(battleSeconds) || battleSeconds < 0)
                    return false;
                for (int step = 0; step < path.Count; step++)
                    if (path[step] < 0 || path[step] >= Choices(step)) return false;
                for (int i = 0; i < deal.Count; i++)
                    if (deal[i] == null || MarchLand.Index(deal[i].line, deal[i].slot) != i || string.IsNullOrEmpty(deal[i].scene)) return false;
                return true;
            }
        }

        static Checkpoint checkpoint;
        static Node preview;
        internal static List<int> Path => checkpoint.path;
        internal static int Stage => preview != null ? preview.Line - 1 : (checkpoint?.path.Count ?? 0) - 1;
        internal static Node Current => preview ?? NodeAt(Stage, Path[Stage]);
        internal static bool BreakCard;
        internal static int Picks;
        internal static int BankedPicks;
        internal static float BattleSeconds => checkpoint.battleSeconds;
        internal static int LastWave;

        internal static void Attach(Checkpoint state)
        {
            preview = null;
            checkpoint = state;
            MarchRoster.Restore(state?.paleRoster ?? 0, state?.hostRoster ?? 0);
            BreakCard = false;
            Picks = 0;
            BankedPicks = state?.bankedPicks ?? 0;
            LastWave = 0;
        }

        // A quick battle needs the same director context without a route or save checkpoint.
        internal static void AttachPreview(Node node)
        {
            Attach(null);
            preview = node;
        }
    }

    public partial class Campaign
    {
        internal MarchRun.Checkpoint march;
        internal readonly Dictionary<Domain, int> marchPoints = new();

        internal void RestoreMarchRoad()
        {
            marchPoints.Clear();
            for (int step = 0; step < march.path.Count; step++)
            {
                var node = MarchRun.NodeAt(march, step, march.path[step]);
                var province = node.Province(step);
                province.held = step < march.cleared;
                provinces.Add(province);
                if (province.held) CreditMarchPoints(node);
            }
        }

        internal void CreditMarchPoints(MarchRun.Node node)
        {
            if (node.Points <= 0) return;
            marchPoints.TryGetValue(node.Domain, out int points);
            marchPoints[node.Domain] = points + node.Points;
        }
    }

    public partial class GM
    {
        const string MarchRoadScene = "March_Harrowmark";
        GMMarchMap marchMap;
        internal Transform MarchPage => marchMap ? marchMap.Page : null;
        internal GMMarchMap MarchMapView => marchMap;

#if GM_SANDBOX
        internal bool MarchTakenVisible => marchMap && marchMap.TakenVisible;

        void EnterSandbox()
        {
            if (MarchRun.TestRequested || MarchRun.HasFlag("-march")) { RestartMarch(); return; }
            // Existing sandbox audition / capture commands still boot directly into the training field.
            if (Array.Exists(Environment.GetCommandLineArgs(), a => a.StartsWith("-sandbox", StringComparison.OrdinalIgnoreCase)))
                StartSandbox();
            else ShowSandboxMenu();
        }

        void ShowSandboxMenu()
        {
            MarchRun.Attach(null);
            attacking = null; campaign = null; Battle.Build = null;
            StartCoroutine(Load(MarchRoadScene, () =>
            {
                UseMapCamera(true);
                SetFlow(FlowState.SandboxMenu);
                marchMap.ShowMenu(RestartMarch, StartSandbox);
            }));
        }
#endif

        internal void RestartMarch()
        {
            if (loading) return;
#if GM_SANDBOX
            HeroKit.Configure(Array.Empty<string>());
            Hero.ClipInvulnerable = false;
            Hero.LegacyAnim = false;
#endif
            var previous = campaign;
            if (previous == null && CanSaveCampaign) previous = Campaign.Load();
            StartMarch(campaign?.look ?? new HeroLook(), previous, campaign?.Tier ?? 1);
        }

        void StartMarch(HeroLook look, Campaign previous = null, int tier = 1)
        {
            bool marchBot = AutoPilot.I;
#if GM_SANDBOX
            marchBot |= MarchRun.TestRequested;
#endif
            var args = Environment.GetCommandLineArgs();
            int tierArg = Array.FindIndex(args, arg => arg.Equals("-geartier", StringComparison.OrdinalIgnoreCase));
            bool stormProof = marchBot && tierArg >= 0 && tierArg + 1 < args.Length &&
                int.TryParse(args[tierArg + 1], out int requestedTier) && requestedTier == 2;
            if (stormProof) tier = 2;
            campaign = new Campaign { look = look, Tier = Mathf.Clamp(tier, 1, 2), march = new MarchRun.Checkpoint() };
            campaign.InheritKept(previous);
            AutoPilot.I?.SeedKnightLook(campaign);
            if (ReviewFlags.LordWins is int wins) campaign.SetTestLordWins(wins);
            else if (stormProof && !campaign.StormOpen) campaign.SetTestLordWins(Math.Max(5, campaign.LordWins));

            var runes = ReviewFlags.Runes;
            if (stormProof && !campaign.StormOpen && RuneBook.Socketed(0) == null && RuneBook.Socketed(1) == null &&
                !Array.Exists(args, arg => arg.Equals("-runes", StringComparison.OrdinalIgnoreCase)))
                runes = new[] { RuneHooks.FirstBlow, RuneHooks.OpenWound };
            int socket = 0;
            foreach (var rune in runes.Select(RuneBook.Find).Where(rune => rune != null).Distinct())
            {
                RuneBook.Grant(rune.Id);
                if (socket < RuneBook.SocketCount) RuneBook.Place(rune.Id, socket++);
            }
            if (stormProof) campaign.OpenStorm();
            // Each run deals its own map: fields within each region's pool, names, Lords and rewards.
            int? fixedSeed = ReviewFlags.DealSeed;
            if (!fixedSeed.HasValue && AutoPilot.I && AutoPilot.Seed >= 0) fixedSeed = AutoPilot.Seed;
            int dealSeed = fixedSeed ?? campaign.mapSeed;
            if (fixedSeed.HasValue) SeedOffers(dealSeed);
            campaign.mapSeed = dealSeed;
            campaign.march.deal = MarchDeal.Deal(new System.Random(dealSeed));
            BeginMarchFlow();
            SaveMarch();
            LoadMarchRoad(firstLook: true);
        }

        void ContinueMarch()
        {
            BeginMarchFlow();
            if (campaign.march.InBattle) EnterMarchBattle(campaign.provinces[MarchRun.Stage]);
            else LoadMarchRoad();
        }

        void BeginMarchFlow()
        {
            MarchRun.Attach(campaign.march);
            Battle.Quiet = false;
            CameraRig.BossArena = CameraRig.Duel = Hero.RingActive = false;
            GameState.SigilChoiceOpen = false; GameState.ChoiceKind = "";
            attacking = null; Battle.Build = campaign.build;
            GameState.SelectedProvinceId = null;
            GameState.Provinces.Clear();
            LastResult = null;
            offers = null; choiceViews = null; choicePick = null; afterCards = null;
            Stats.PublishPassives();
            PublishSkills();
            PublishMap();
            SetFlow(FlowState.MarchTravel);
        }

        void SaveMarch()
        {
            if (!CanSaveCampaign || ReviewFlags.ColdStart) return;
            campaign.Save();
            GameState.HasSave = Campaign.HasSave;
        }

        void LoadMarchRoad(bool firstLook = false) => StartCoroutine(Load(MarchRoadScene, () => ShowMarchRoad(firstLook)));

        void ShowMarchRoad(bool firstLook = false)
        {
            PrepareMarchLine(MarchRun.Stage + 1);
            UseMapCamera(true);
            SetFlow(FlowState.MarchRoute);
            marchMap.ShowRoute(firstLook);
            marchMap.Reveal();
        }

        // review R3 (2026-12-09): resolve before drawing so the map and every picker use the same available slots.
        void PrepareMarchLine(int step)
        {
            int paceLine = 0;
            MarchDeal.BattleOption pace = default;
            if (AutoPilot.I && ReviewFlags.PaceField is string requested)
            {
                paceLine = ReviewFlags.PaceLine ?? AutoPilot.ArgInt("-autotestStep", 0);
                if (paceLine is < 2 or > 4) throw new ArgumentException("-pacefield requires a line from 2 to 4.");
                pace = MarchDeal.PaceBattlefield(requested);
                if (pace.Scene == null) throw new ArgumentException($"Unknown pace field '{requested}'.");
            }
            MarchDeal.PrepareLine(campaign.march, step + 1, campaign.mapSeed, paceLine, pace);
            int count = MarchRun.Choices(step);
            int missing = Enumerable.Range(0, count).Count(slot => !MarchRun.Offered(step, slot));
            if (missing == count) throw new InvalidOperationException($"Line {step + 1} has no unused arena.");
            if (missing > 0) Debug.LogWarning($"[March] Line {step + 1}: {missing} of {count} sockets have no unused arena in their region.");
        }

        internal void ChooseMarchNode(int index)
        {
            if (loading || !MarchRun.Active || GameState.Flow != FlowState.MarchRoute) return;
            int next = MarchRun.Stage + 1;
#if GM_SANDBOX
            if (MarchRun.TestRequested && next < MarchRun.Steps)
            {
                string route = GMMapUi.Argument("-marchroute");
                if (MarchRun.Choices(next) == 1) index = 0;
                else if (route is "0" or "1" or "2") index = Mathf.Min(route[0] - '0', MarchRun.Choices(next) - 1);
                else if (route?.Length == 7 && route[next - 1] is >= '0' and <= '2') index = Mathf.Min(route[next - 1] - '0', MarchRun.Choices(next) - 1);
                if (ForcedEliteSlot(next) is int elite) index = elite;
                index = MarchRun.AvailableSlot(next, index);
            }
#endif
            if (next >= MarchRun.Steps || index < 0 || index >= MarchRun.Choices(next) || !MarchRun.Offered(next, index)) return;
            SetFlow(FlowState.MarchTravel);
            StartCoroutine(Depart(index));
        }

        internal static int? ForcedEliteSlot(int step)
        {
            if (!MarchDeal.ForcedElite(step + 1)) return null;
            for (int i = 0; i < MarchRun.Choices(step); i++)
                if (MarchRun.Offered(step, i) && MarchRun.NodeAt(step, i).Elite) return i;
            return null;
        }

        IEnumerator Depart(int index)
        {
#if GM_SANDBOX
            if (MarchRun.TestRequested)
                yield return marchMap.CaptureTestRoad(MarchRun.Stage + 1);
#endif
            yield return marchMap.FadeOut(index);
            MarchRun.Path.Add(index);
            var province = MarchRun.Current.Province(MarchRun.Stage);
            campaign.provinces.Add(province);
            SaveMarch();
            EnterMarchBattle(province);
        }

        void EnterMarchBattle(Campaign.Province province)
        {
            marchMap.Hide();
            MarchRun.Picks = 0;
            attacking = province;
            GameState.SelectedProvinceId = province.id;
            PublishMap();
            StartCoroutine(Load(province.battleScene, () =>
            {
                StartBattle();
                battle.RestoreMarchPicks();
#if GM_SANDBOX
                AutoPilot.I?.CheckMarchEntry(hero);
#endif
                marchMap.Reveal();
            }));
        }

        void FinishMarchBattle(RunResult result)
        {
            var node = MarchRun.Current;
            var state = campaign.march;
            LastResult = result;
            state.battleSeconds += result.time;
            MarchRun.LastWave = battle.MarchWavesReached;
            campaign.CommitBattleCarry();
#if GM_SANDBOX
            AutoPilot.I?.RecordMarchBattle(battle, result);
#endif
            state.finished = !result.won || node.Keep;
            SetFlow(FlowState.MarchTravel);
            MarchReward reward = null;
            if (result.won)
            {
                var spoils = MarchSpoils.For(node);
                int before = GMMapWords.Points(node.Domain);
                var unlock = GMMapWords.Unlocks(node.Domain, spoils.points).FirstOrDefault();
                reward = new MarchReward
                {
                    territory = node, kind = spoils.kind, domain = spoils.domain,
                    pointsBefore = before, pointsAfter = before + spoils.points, bonusCrossed = unlock,
                    firstPoints = before == 0 && spoils.points > 0,
                    sigil = spoils.sigil, sigilChoiceNeeded = false, bankedCards = MarchRun.BankedPicks,
                };
                state.cleared++;
                state.bankedPicks = MarchRun.BankedPicks;
                state.paleRoster = MarchRoster.Capture(false);
                state.hostRoster = MarchRoster.Capture(true);
                if (node.Lord != null)
                {
                    reward.lookIndex = campaign.RecordLordWin();
                    if (reward.lookIndex >= 0)
                        reward.lookMessage = "New look unlocked: " + (SorcererCombat.IsSorcerer
                            ? SorcererCatalogue.Current.looks[reward.lookIndex].name : KnightLooks.NameOf(reward.lookIndex));
                    var carried = campaign.carried;
                    var earned = spoils.sigil;
                    Battle.SigilGranted?.Invoke(earned);
                    reward.sigilChoiceNeeded = !string.IsNullOrEmpty(carried) && carried != earned;
                    if (reward.sigilChoiceNeeded)
                        reward.resolveSigil = take =>
                        {
                            if (!reward.sigilChoiceNeeded) return;
                            reward.sigilChoiceNeeded = false;
                            Battle.SigilCarry?.Invoke(take ? earned : carried);
                            SaveMarch();
                        };
                    else Battle.SigilCarry?.Invoke(earned);
                }
                if (!string.IsNullOrEmpty(spoils.runeId))
                {
                    if (RuneBook.Grant(spoils.runeId)) reward.runeId = spoils.runeId;
                    else reward.runeAlreadyOwned = RuneBook.Owns(spoils.runeId);
                }
                if (node.Keep && !campaign.StormOpen)
                {
                    campaign.OpenStorm();
                    result.fieldLines.Add("The Storm has opened.");
                }
                reward.lordWins = campaign.LordWins;
                campaign.CreditMarchPoints(node);
            }
            attacking.held = result.won;
            PublishSkills();
            PublishMap();
            SaveMarch();
            StartCoroutine(ReturnToHide(result, state.finished, reward));
        }

        IEnumerator ReturnToHide(RunResult result, bool terminal, MarchReward reward)
        {
            yield return marchMap.FadeOut();
            yield return Load(MarchRoadScene, () =>
            {
                if (!terminal)
                {
                    // UI redesign (2026-12-09): reveal the won field, then open a modal over the route.
                    ShowMarchRoad();
                    SetFlow(FlowState.MarchTravel);
                    StartCoroutine(RevealSpoils());
                    return;
                }
                UseMapCamera(true);
                SetFlow(FlowState.MarchResult);
                marchMap.ShowResult(result);
                marchMap.Reveal();
            });

            IEnumerator RevealSpoils()
            {
                yield return new WaitForSecondsRealtime(.4f);
                GMRewardScreen.Show(marchMap.Page, reward, result, () =>
                {
                    SaveMarch();
                    SetFlow(FlowState.MarchRoute);
                });
            }
        }

        void LeaveMarch()
        {
            if (loading || GameState.Flow == FlowState.MarchTravel) return;
            AbandonBattleCarry();
            Hero.RingActive = CameraRig.BossArena = CameraRig.Duel = false;
            GameState.SigilChoiceOpen = false;
            marchMap.Hide();
#if GM_SANDBOX
            ShowSandboxMenu();
#else
            Title();
#endif
        }
    }

    public partial class Battle
    {
        internal int MarchWavesReached => regent ? courtWave : wave;

        internal void RestoreMarchPicks()
        {
            if (!ReviewFlags.ColdStart) pendingLevels += MarchRun.BankedPicks;
            MarchRun.BankedPicks = 0;
        }
    }
}
