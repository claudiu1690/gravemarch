using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class MarchRun
    {
        internal static int Waves(bool lord) => lord ? 2 : 4;
#if GM_SANDBOX
        internal static bool Active { get; private set; }
        internal static readonly bool TestRequested = HasFlag("-marchtest");
        internal static bool HasFlag(string name) =>
            Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));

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
            internal string Reward => Rune ? $"Greater {Domain} Rune" : $"+{Points} {Domain} points";
            internal int FirstEmptySocket()
            {
                for (int i = 0; i < RuneBook.SocketCount; i++)
                    if (RuneBook.Socketed(i) == null) return i;
                return -1;
            }
            internal int Gain => !Rune ? Points : FirstEmptySocket() < 0 ? 0 : RuneBook.GradePoints(RuneGrade.Greater);
            internal string Length => Keep ? "3 waves, then the Regent" :
                $"{Waves(Lord != null)} waves" + (Lord != null ? ", then the Lord" : "");
            internal string Landmark => Scene switch
            {
                "Battle_ColdHarrow" => "The Wight Gate",
                "Battle_KeepTerrace" => "Keep battlements",
                "Battle_GallowsHeath" => "The gallows tree",
                "Battle_CinderSeat" => "Foundry court",
                "Battle_PaleKeep" => "The Regent's dais",
                _ => Name
            };
            internal Campaign.Province Province() => new Campaign.Province
            {
                id = Scene + "_" + Stage, name = Name, battleScene = Scene, faction = Faction,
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
                    new Node("Gallows Heath", "GallowsHeath", true, Domain.Blood, rune: true) },
            new[] { new Node("Mirewake", "ColdHarrow", false, Domain.Hex, rune: true, lord: "Ysolde of the Black Verdict"),
                    new Node("Brandholt", "GallowsHeath", true, Domain.Blood, 3, lord: "Brand the Reeve") },
            new[] { new Node("Blackfen", "GallowsHeath", false, Domain.Hex, 3),
                    new Node("Cinderwick", "CinderSeat", true, Domain.Blood, 3) },
            new[] { new Node("Rimewatch", "KeepTerrace", false, Domain.Frost, 3),
                    new Node("Graven Hollow", "ColdHarrow", false, Domain.Bone, 3) },
            new[] { new Node("Hollowfane", "GallowsHeath", false, Domain.Frost, rune: true, lord: "Hrimgar the Pale Warden"),
                    new Node("The Cinder Seat", "CinderSeat", true, Domain.Blood, rune: true, lord: "Sanguis the Tithe-Taker") },
            new[] { new Node("Marrowgate", "ColdHarrow", false, Domain.Hex, 3),
                    new Node("Scorchmoor", "GallowsHeath", true, Domain.Bone, rune: true) },
            new[] { new Node("The Pale Causeway", "KeepTerrace", false, Domain.Bone, 3, lord: "Osric the Ossuary King") },
            new[] { new Node("The Pale Keep", "PaleKeep", false, Domain.Bone, 3, keep: true) }
        };
        // One gate on step eight. The approach taken on step seven determines its defender.
        static readonly Node AlternateGateLord = new("The Pale Causeway", "KeepTerrace", false,
            Domain.Hex, rune: true, lord: "Malachar Gravecant");
        // Campaign uses Keep Terrace for the Cinder Seat in players packaged without its court.
        static readonly Node CinderSeatStandIn = new("Cinderwick", "KeepTerrace", true, Domain.Blood, 3);
        static readonly Node CinderLordStandIn = new("The Cinder Seat", "KeepTerrace", true,
            Domain.Blood, rune: true, lord: "Sanguis the Tithe-Taker");
        internal static Node NodeAt(int step, int side)
        {
            if (step == 7 && Path.Count > 6 && Path[6] == 1) return AlternateGateLord;
            var node = Route[step][side];
            if (node.Scene == "Battle_CinderSeat" && !Application.CanStreamedLevelBeLoaded(node.Scene))
                return node.Lord == null ? CinderSeatStandIn : CinderLordStandIn;
            return node;
        }
        internal static readonly List<int> Path = new();
        internal static int Stage => Path.Count - 1;
        internal static Node Current => NodeAt(Stage, Path[Stage]);
        internal static bool BreakCard;
        internal static int Picks;
        internal static int BankedPicks;
        internal static float BattleSeconds;
        internal static int LastWave;
        internal static void Reset(bool active)
        {
            Active = active;
            Path.Clear();
            BreakCard = false;
            Picks = 0;
            BankedPicks = 0;
            BattleSeconds = 0f;
            LastWave = 0;
        }
#else
        internal static bool Active => false;
#endif
    }

#if GM_SANDBOX
    public partial class Campaign
    {
        internal readonly Dictionary<Domain, int> marchPoints = new();
    }

    public partial class GM
    {
        GMMarchMap marchMap;
        internal bool MarchTakenVisible => marchMap && marchMap.TakenVisible;

        void EnterSandbox()
        {
            marchMap = GMMarchMap.Install(GMUIRoot.Instance);
            if (MarchRun.TestRequested || MarchRun.HasFlag("-march")) { StartMarchRun(); return; }
            // Existing sandbox audition / capture commands still boot directly into the training field.
            if (Array.Exists(Environment.GetCommandLineArgs(), a => a.StartsWith("-sandbox", StringComparison.OrdinalIgnoreCase)))
                StartSandbox();
            else ShowSandboxMenu();
        }

        void ShowSandboxMenu()
        {
            MarchRun.Reset(false);
            attacking = null; campaign = null; Battle.Build = null;
            StartCoroutine(Load("Conquest_Harrowmark_Wide", () =>
            {
                UseMapCamera(true);
                SetFlow(FlowState.SandboxMenu);
                marchMap.ShowMenu(StartMarchRun, StartSandbox);
            }));
        }

        internal void StartMarchRun()
        {
            if (loading) return;
            MarchRun.Reset(true);
            HeroKit.Configure(Array.Empty<string>());
            Hero.ClipInvulnerable = false; Battle.Quiet = false;
            CameraRig.BossArena = CameraRig.Duel = Hero.RingActive = false;
            GameState.SigilChoiceOpen = false; GameState.ChoiceKind = "";
            Hero.LegacyAnim = false;
            campaign = new Campaign();
            attacking = null;
            Battle.Build = campaign.build;
            GameState.SelectedProvinceId = null;
            PublishMap();
            LastResult = null;
            offers = null; choiceViews = null; choicePick = null; afterCards = null;
            GameState.Skills.Clear();
            SetFlow(FlowState.MarchTravel);
            StartCoroutine(Load("Conquest_Harrowmark_Wide", () =>
            {
                UseMapCamera(true);
                SetFlow(FlowState.MarchRoute);
                marchMap.ShowRoute();
                marchMap.Reveal();
            }));
        }

        internal void ChooseMarchNode(int index)
        {
            if (loading || !MarchRun.Active || GameState.Flow != FlowState.MarchRoute) return;
            int next = MarchRun.Stage + 1;
            if (MarchRun.TestRequested && next < MarchRun.Route.Length)
            {
                // The autopilot also visits the fixed starting node before its first battle.
                string route = GMMapUi.Argument("-marchroute");
                if (MarchRun.Route[next].Length == 1) index = 0;
                else if (route == "0" || route == "1") index = route == "1" ? 1 : 0;
            }
            if (next < MarchRun.Route.Length && index >= 0 && index < MarchRun.Route[next].Length)
            {
                SetFlow(FlowState.MarchTravel);
                StartCoroutine(Depart(index));
            }
        }

        IEnumerator Depart(int index)
        {
            if (MarchRun.TestRequested)
                yield return marchMap.CaptureTestRoad(MarchRun.Stage + 1);
            yield return marchMap.FadeOut(index);
            BeginMarchNode(index);
        }

        void BeginMarchNode(int index)
        {
            marchMap.Hide();
            MarchRun.Path.Add(index);
            MarchRun.Picks = 0;
            attacking = MarchRun.Current.Province();
            campaign.provinces.Add(attacking);
            GameState.SelectedProvinceId = attacking.id;
            PublishMap();
            StartCoroutine(Load(attacking.battleScene, () =>
            {
                StartBattle();
                battle.RestoreMarchPicks();
                AutoPilot.I?.CheckMarchEntry(hero);
                marchMap.Reveal();
            }));
        }

        void FinishMarchBattle(RunResult result)
        {
            var node = MarchRun.Current;
            LastResult = result;
            MarchRun.BattleSeconds += result.time;
            MarchRun.LastWave = battle.MarchWavesReached;
            campaign.CommitBattleCarry();
            AutoPilot.I?.RecordMarchBattle(battle, result);
            bool terminal = !result.won || node.Keep;
            SetFlow(FlowState.MarchTravel);
            if (result.won && node.Rune)
            {
                var rune = RuneBook.GrantSandboxRune(node.Domain, RuneGrade.Greater);
                int socket = node.FirstEmptySocket();
                if (socket >= 0) campaign.Runes.Socket(rune, socket);
            }
            else if (result.won)
            {
                campaign.marchPoints.TryGetValue(node.Domain, out int points);
                campaign.marchPoints[node.Domain] = points + node.Points;
            }
            attacking.held = result.won;
            PublishMap();
            StartCoroutine(ReturnToHide(result, terminal));
        }

        IEnumerator ReturnToHide(RunResult result, bool terminal)
        {
            if (!terminal)
            {
                marchMap.ShowTaken();
                yield return new WaitForSecondsRealtime(1.2f);
            }
            yield return marchMap.FadeOut();
            yield return Load("Conquest_Harrowmark_Wide", () =>
            {
                UseMapCamera(true);
                SetFlow(terminal ? FlowState.MarchResult : FlowState.MarchRoute);
                if (terminal) marchMap.ShowResult(result);
                else marchMap.ShowRoute();
                marchMap.Reveal();
            });
        }

        void LeaveMarch()
        {
            if (loading) return;
            if (battle) { battle.over = true; battle.enabled = false; }
            Hero.RingActive = CameraRig.BossArena = CameraRig.Duel = false;
            GameState.SigilChoiceOpen = false;
            marchMap.Hide();
            ShowSandboxMenu();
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

        List<(EnemyKind k, int n, string at)> MarchWave(int number)
        {
            int total = lordDuel ? 24 + 6 * (number - 1) : 12 + 8 * taken + 4 * (number - 1);
            int runners = number >= 2 ? total / 4 : 0;
            int archers = taken > 0 && number >= 2 ? total / 6 : 0;
            int guards = lordDuel || number == 4 ? total / 6 : 0;
            var groups = new List<(EnemyKind, int, string)>
            {
                (kHorde, total - runners - archers - guards, "all")
            };
            if (runners > 0) groups.Add((Runner, runners, "all"));
            if (archers > 0) groups.Add((Archer, archers, "all"));
            if (guards > 0) groups.Add((aArmoured, guards, "all"));
            return groups;
        }
    }
#endif
}
