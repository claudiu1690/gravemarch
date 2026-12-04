using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class MarchRun
    {
        internal static int Waves(bool lord) => lord ? 2 : 4;
        internal static bool Active => checkpoint != null;
#if GM_SANDBOX
        internal static readonly bool TestRequested = HasFlag("-marchtest");
        internal static bool HasFlag(string name) =>
            Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
#endif

        internal enum StepKind { Battle, Lord, Keep }
        internal sealed class Node
        {
            internal readonly string Name, Scene, Faction, Lord;
            internal readonly Domain Domain;
            internal readonly int Points;
            internal readonly bool Rune, Keep;

            internal Node(string name, string scene, bool cinder, Domain domain, int points = 0,
                bool rune = false, string lord = null, bool keep = false)
            {
                Name = name; Scene = "Battle_" + scene; Faction = cinder ? "Cinder Host" : "Pale Court";
                Domain = domain; Points = points; Rune = rune; Lord = lord; Keep = keep;
            }

            internal StepKind Kind => Keep ? StepKind.Keep : Lord != null ? StepKind.Lord : StepKind.Battle;
            internal int FirstEmptySocket()
            {
                for (int i = 0; i < RuneBook.SocketCount; i++)
                    if (RuneBook.Socketed(i) == null) return i;
                return -1;
            }
            internal int Gain => !Rune ? Points : FirstEmptySocket() < 0 ? 0 : RuneBook.GradePoints(RuneGrade.Greater);
            internal Campaign.Province Province(int step) => new Campaign.Province
            {
                id = Scene + "_" + step, name = Name, battleScene = Scene, faction = Faction,
                battle = Keep ? "Boss" : "Arena", kind = Keep ? "Boss" : Lord != null ? "Lord" : "Elite",
                stronghold = Keep, lordName = Keep ? "The Pale Regent" : Lord ?? "", domain = Domain,
                // Open the field's Domain in the card pool before the reward is earned.
                pointsA = Domain, amountA = 1
            };
        }

        internal static readonly Node[][] Route =
        {
            new[] { new Node("Cold Harrow", "ColdHarrow", false, Domain.Bone, 3) },
            new[] { new Node("Keep Terrace", "KeepTerrace", false, Domain.Frost, 3),
                    new Node("Gallows Heath", "GallowsHeath", false, Domain.Blood, rune: true) },
            new[] { new Node("Mirewake", "ColdHarrow", false, Domain.Hex, rune: true, lord: "Ysolde of the Black Verdict"),
                    new Node("Brandholt", "GallowsHeath", false, Domain.Blood, 3, lord: "Brand the Reeve") },
            new[] { new Node("Blackfen", "GallowsHeath", false, Domain.Hex, 3),
                    new Node("Scorchmoor", "Scorchmoor", true, Domain.Blood, 3) },
            new[] { new Node("Rimewatch", "KeepTerrace", false, Domain.Frost, 3),
                    new Node("Graven Hollow", "ColdHarrow", false, Domain.Bone, 3) },
            new[] { new Node("Hollowfane", "GallowsHeath", false, Domain.Frost, rune: true, lord: "Hrimgar the Pale Warden"),
                    new Node("The Cinder Seat", "CinderSeat", true, Domain.Blood, rune: true, lord: "Sanguis the Tithe-Taker") },
            new[] { new Node("Marrowgate", "ColdHarrow", false, Domain.Hex, 3),
                    new Node("Ironmaw", "Scorchmoor", true, Domain.Bone, rune: true) },
            new[] { new Node("The Pale Causeway", "KeepTerrace", false, Domain.Bone, 3, lord: "Osric the Ossuary King") },
            new[] { new Node("The Pale Keep", "PaleKeep", false, Domain.Bone, 3, keep: true) }
        };
        // One gate on step eight. The approach taken on step seven determines its defender.
        static readonly Node AlternateGateLord = new("The Pale Causeway", "KeepTerrace", false,
            Domain.Hex, rune: true, lord: "Malachar Gravecant");
        internal static Node NodeAt(int step, int side) => NodeAt(Path, step, side);

        internal static Node NodeAt(List<int> path, int step, int side) =>
            step == 7 && path.Count > 6 && path[6] == 1 ? AlternateGateLord : Route[step][side];

        [Serializable]
        internal sealed class Checkpoint
        {
            public List<int> path = new();
            public int cleared, bankedPicks, paleRoster, hostRoster;
            public float hp, battleSeconds;
            public bool finished;

            internal bool InBattle => !finished && cleared < path.Count;
            internal bool Valid()
            {
                if (path == null || path.Count > Route.Length || cleared < 0 ||
                    path.Count - cleared is < 0 or > 1 || (!finished && cleared == Route.Length) ||
                    bankedPicks < 0 || !float.IsFinite(hp) || hp < 0 || !float.IsFinite(battleSeconds) || battleSeconds < 0)
                    return false;
                for (int step = 0; step < path.Count; step++)
                    if (path[step] < 0 || path[step] >= Route[step].Length) return false;
                return true;
            }
        }

        static Checkpoint checkpoint;
        internal static List<int> Path => checkpoint.path;
        internal static int Stage => (checkpoint?.path.Count ?? 0) - 1;
        internal static Node Current => NodeAt(Stage, Path[Stage]);
        internal static bool BreakCard;
        internal static int Picks;
        internal static int BankedPicks;
        internal static float BattleSeconds => checkpoint.battleSeconds;
        internal static int LastWave;

        internal static void Attach(Checkpoint state)
        {
            checkpoint = state;
            MarchRoster.Restore(state?.paleRoster ?? 0, state?.hostRoster ?? 0);
            BreakCard = false;
            Picks = 0;
            BankedPicks = state?.bankedPicks ?? 0;
            LastWave = 0;
        }
    }

    public partial class Campaign
    {
        internal MarchRun.Checkpoint march;
        internal readonly Dictionary<Domain, int> marchPoints = new();

        internal void InheritMarchLooks(Campaign previous)
        {
            if (previous?.march == null || previous.HeroId != HeroId) return;
            InheritLooks(previous);
        }

        internal void RestoreMarchRoad()
        {
            for (int step = 0; step < march.path.Count; step++)
            {
                var node = MarchRun.NodeAt(march.path, step, march.path[step]);
                var province = node.Province(step);
                province.held = step < march.cleared;
                provinces.Add(province);
                if (province.held) CreditMarchPoints(node);
            }
        }

        internal void CreditMarchPoints(MarchRun.Node node)
        {
            if (node.Rune) return;
            marchPoints.TryGetValue(node.Domain, out int points);
            marchPoints[node.Domain] = points + node.Points;
        }
    }

    public partial class GM
    {
        const string MarchRoadScene = "Conquest_Harrowmark_Wide";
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
            StartMarch(campaign?.look ?? new HeroLook(), previous, keepRunes: SorcererCombat.IsSorcerer);
        }

        void StartMarch(HeroLook look, Campaign previous = null, bool keepRunes = false)
        {
            campaign = new Campaign { look = look, march = new MarchRun.Checkpoint() };
            campaign.InheritMarchLooks(previous);
            // Runes carry into a new march, Lord claims do not: march province ids repeat every road
            // (scene + step), so an old claim would block the same Lord's rune in every later march.
            if (keepRunes && previous != null)
                campaign.Runes.Restore(previous.Runes.SavePouch(), previous.Runes.SaveSockets(), null, previous.Runes.SaveUnseen());
            AutoPilot.I?.SeedKnightLook(campaign);
            if (AutoPilot.I && AutoPilot.Seed >= 0) campaign.mapSeed = AutoPilot.Seed;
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
            if (!CanSaveCampaign) return;
            campaign.Save();
            GameState.HasSave = Campaign.HasSave;
        }

        void LoadMarchRoad(bool firstLook = false) => StartCoroutine(Load(MarchRoadScene, () => ShowMarchRoad(firstLook)));

        void ShowMarchRoad(bool firstLook = false)
        {
            UseMapCamera(true);
            SetFlow(FlowState.MarchRoute);
            marchMap.ShowRoute(firstLook);
            marchMap.Reveal();
        }

        internal void ChooseMarchNode(int index)
        {
            if (loading || !MarchRun.Active || GameState.Flow != FlowState.MarchRoute) return;
            int next = MarchRun.Stage + 1;
#if GM_SANDBOX
            if (MarchRun.TestRequested && next < MarchRun.Route.Length)
            {
                string route = GMMapUi.Argument("-marchroute");
                if (MarchRun.Route[next].Length == 1) index = 0;
                else if (route == "0" || route == "1") index = route == "1" ? 1 : 0;
                else if (route?.Length == 6 && route[next - 1] is '0' or '1') index = route[next - 1] - '0';
            }
#endif
            if (next >= MarchRun.Route.Length || index < 0 || index >= MarchRun.Route[next].Length) return;
            SetFlow(FlowState.MarchTravel);
            StartCoroutine(Depart(index));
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
            string takenReward = null, lookReward = null;
            if (result.won)
            {
                int gain = node.Gain;
                var unlock = System.Linq.Enumerable.FirstOrDefault(GMMapWords.Unlocks(node.Domain, gain));
                takenReward = GMMarchMap.RewardLine(node, gain, unlock);
                state.cleared++;
                state.hp = hero.Hp;
                state.bankedPicks = MarchRun.BankedPicks;
                state.paleRoster = MarchRoster.Capture(false);
                state.hostRoster = MarchRoster.Capture(true);
                if (node.Lord != null)
                {
                    RuneBook.GrantFromLord(attacking.id, RuneRewardTier);
                    lookReward = RecordLordLook(result);
                }
                if (node.Rune)
                {
                    var rune = RuneBook.GrantMarchRune(node.Domain, RuneGrade.Greater);
                    int socket = node.FirstEmptySocket();
                    if (socket >= 0) campaign.Runes.Socket(rune, socket);
                }
                campaign.CreditMarchPoints(node);
            }
            attacking.held = result.won;
            PublishSkills();
            PublishMap();
            SaveMarch();
            StartCoroutine(ReturnToHide(result, state.finished, takenReward, lookReward));
        }

        IEnumerator ReturnToHide(RunResult result, bool terminal, string takenReward, string lookReward)
        {
            if (!terminal)
            {
                marchMap.ShowTaken(takenReward, lookReward);
                yield return new WaitForSecondsRealtime(1.2f);
            }
            yield return marchMap.FadeOut();
            yield return Load(MarchRoadScene, () =>
            {
                if (!terminal) { ShowMarchRoad(); return; }
                UseMapCamera(true);
                SetFlow(FlowState.MarchResult);
                marchMap.ShowResult(result);
                marchMap.Reveal();
            });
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
            pendingLevels += MarchRun.BankedPicks;
            MarchRun.BankedPicks = 0;
        }
    }
}
