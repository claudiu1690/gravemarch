using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class MarchRun
    {
        internal static int Waves(Node node, int battle) => node.Lord != null ? (ReviewFlags.LordDuel ? 2 : 3) :
            MarchWaves.ExtraFieldWave(node, battle) ? 5 : 4;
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
            public int line, slot, field;
            public int points = -1; // Domain points polish (2026-12-09): banked on a win.
            public Domain domain, spoilSkillDomain;
            public string name, scene, lord;
            public bool cinder, elite, closed;
            public string runeId, captain;
            public string wonRuneId, wonSkillId;
        }

        internal sealed class Node
        {
            internal readonly string Name, Scene, Faction, Lord, RuneId, Captain;
            internal readonly Domain Domain, SpoilSkillDomain;
            internal readonly int Line, Slot, PreviewStep;
            internal readonly bool Elite, Keep;
            internal bool Rune => !string.IsNullOrEmpty(RuneId);
            internal readonly MarchLand.Field Field;

            internal Node(Territory t, int previewStep = -1)
            {
                Name = t.name; Scene = "Battle_" + t.scene; Faction = t.cinder ? "Cinder Host" : "Pale Court";
                Domain = t.domain; SpoilSkillDomain = t.spoilSkillDomain;
                Lord = string.IsNullOrEmpty(t.lord) ? null : t.lord;
                Elite = t.elite;
                RuneId = t.runeId ?? RuneBook.ForLord(Lord)?.Id;
                Captain = t.captain;
                PreviewStep = previewStep;
                Keep = t.line == MarchLand.Lines; Field = (MarchLand.Field)t.field; Line = t.line; Slot = t.slot;
            }

            internal StepKind Kind => Keep ? StepKind.Keep : Lord != null ? StepKind.Lord : StepKind.Battle;
            internal string Enemy => Faction == "Cinder Host" ? "Demons" : "The dead";
            internal int FirstEmptySocket()
            {
                for (int i = 0; i < RuneBook.SocketCount; i++)
                    if (RuneBook.Socketed(i) == null) return i;
                return -1;
            }
            internal Campaign.Province Province(int step) => new Campaign.Province
            {
                id = Scene + "_" + step, name = Name, battleScene = Scene, faction = Faction,
                battle = Keep ? "Boss" : "Arena", kind = Keep ? "Boss" : Lord != null ? "Lord" : "Battle",
                stronghold = Keep, lordName = Keep ? "The Pale Regent" : Lord ?? "", domain = Domain,
                // Open the field's Domain in the card pool before the reward is earned.
                pointsA = Domain, amountA = 1
            };
        }

        internal const int Steps = 14;
        static readonly int[] Rows = { 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 8, MarchLand.Lines };
        internal static int RowAt(int step) => Rows[step];
        internal static int Choices(int step) => MarchLand.Count[RowAt(step)];
        internal static bool Offered(int step, int side) => Offered(checkpoint, step, side);
        internal static bool Offered(Checkpoint run, int step, int side)
        {
            int row = RowAt(step);
            return !TerritoryAt(run, step, side).closed &&
                !run.road.Take(step).Any(visit => visit.row == row && visit.slot == side);
        }
        internal static int AvailableSlot(int step, int preferred)
        {
            int count = Choices(step);
            preferred = Mathf.Clamp(preferred, 0, count - 1);
            for (int offset = 0; offset < count; offset++)
            {
                int slot = (preferred + offset) % count;
                if (Offered(step, slot)) return slot;
            }
            throw new InvalidOperationException($"Battle {step + 1} of {Steps} has no unused arena.");
        }
        internal static Node NodeAt(int step, int side) => NodeAt(checkpoint, step, side);
        internal static Node NodeAt(Checkpoint run, int step, int side) => new(TerritoryAt(run, step, side));
        internal static Territory TerritoryAt(Checkpoint run, int step, int side) =>
            run.deal[MarchLand.Index(RowAt(step), side)];
        internal static Territory TerritoryAt(Checkpoint run, Visit visit) =>
            run.deal[MarchLand.Index(visit.row, visit.slot)];
        internal static IReadOnlyList<Territory> Deal => checkpoint.deal;

        [Serializable]
        internal struct Visit
        {
            public int row, slot;
            internal Visit(int row, int slot) { this.row = row; this.slot = slot; }
        }

        // Existing map and proof callers index the path by battle and read or append its slot.
        internal sealed class SlotPath
        {
            readonly List<Visit> road;

            internal SlotPath(List<Visit> road) => this.road = road;
            internal IReadOnlyList<Visit> Visits => road;
            internal int Count => road.Count;
            internal int this[int step] => road[step].slot;
            internal void Add(int slot) => road.Add(new Visit(RowAt(Count), slot));
            internal void AddRange(IEnumerable<int> slots)
            {
                foreach (int slot in slots) Add(slot);
            }
        }

        [Serializable]
        internal sealed class Checkpoint
        {
            public List<Visit> road = new();
            public List<Territory> deal = new();
            // Deeds + Setups (A2): the march's setup id (Setups.cs). Saves from before setups have none: plain start.
            // A new field, so SaveVersion stays 11; Continue restores the setup's main attack and look from it.
            public string setup = "";
            public int cleared, bankedPicks, paleRoster, hostRoster;
            public float hp; // Legacy save field. Battle entry uses the hero's current maximum life.
            public float battleSeconds;
            public bool finished, pendingSpoilSkill;

            internal SlotPath path => new SlotPath(road);
            internal bool InBattle => !finished && cleared < road.Count;
            internal bool Valid()
            {
                if (road == null || deal == null || deal.Count != MarchLand.Spots || road.Count > Steps || cleared < 0 ||
                    road.Count - cleared is < 0 or > 1 || (!finished && cleared == Steps) ||
                    bankedPicks < 0 || !float.IsFinite(battleSeconds) || battleSeconds < 0)
                    return false;
                for (int row = 0; row <= MarchLand.Lines; row++)
                    for (int slot = 0; slot < MarchLand.Count[row]; slot++)
                    {
                        var territory = deal[MarchLand.Index(row, slot)];
                        if (territory == null || territory.line != row || territory.slot != slot ||
                            string.IsNullOrEmpty(territory.scene) ||
                            !ValidSpoilTag(row, territory.spoilSkillDomain)) return false;
                    }
                var territories = new HashSet<int>();
                var fields = new HashSet<int>();
                for (int step = 0; step < road.Count; step++)
                {
                    var visit = road[step];
                    if (visit.row != RowAt(step) || visit.slot < 0 || visit.slot >= Choices(step) ||
                        !territories.Add(MarchLand.Index(visit.row, visit.slot))) return false;
                    var territory = TerritoryAt(this, visit);
                    if (territory.closed || territory.field == (int)MarchLand.Field.None ||
                        !fields.Add(territory.field)) return false;
                }
                return !pendingSpoilSkill || (!finished && !InBattle && cleared > 0 && RowAt(cleared - 1) is 1 or 2 or 4);
            }

            static bool ValidSpoilTag(int row, Domain domain) => row switch
            {
                2 => domain is Domain.Hex or Domain.Frost or Domain.Blood,
                4 => MarchSpoils.IsSkillDomain(domain), // Previous Sorcerer saves retain their Hex tag.
                _ => domain == Domain.Bone
            };
        }

        static Checkpoint checkpoint;
        static Node preview;
        internal static SlotPath Path => checkpoint?.path;
        internal static int Stage => preview?.PreviewStep ?? (checkpoint?.road.Count ?? 0) - 1;
        internal static Node Current => preview ?? new Node(TerritoryAt(checkpoint, checkpoint.road[Stage]));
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
            for (int step = 0; step < march.road.Count; step++)
            {
                var territory = MarchRun.TerritoryAt(march, march.road[step]);
                var node = new MarchRun.Node(territory);
                var province = node.Province(step);
                province.held = step < march.cleared;
                provinces.Add(province);
                if (province.held)
                {
                    // Proof routes can mark skipped battles as held without running their spoils.
                    int gain = territory.points < 0 ? MarchSpoils.For(node, this).points : territory.points;
                    CreditMarchPoints(node.Domain, gain);
                }
            }
        }

        internal void CreditMarchPoints(Domain domain, int gain)
        {
            if (gain <= 0) return;
            marchPoints.TryGetValue(domain, out int points);
            marchPoints[domain] = points + gain;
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

        internal void RestartMarch() => RestartMarch(null, 0, -1);

        /// C5: March again (setupId null, tier 0, look -1: the last march's Loadout and difficulty, the look he wears) or
        /// Change Loadout's MARCH (step 2's Loadout, difficulty 1 Night / 2 Storm and Lord look index). Runes are kept.
        internal void RestartMarch(string setupId, int tier, int look)
        {
            if (loading) return;
#if GM_SANDBOX
            HeroKit.Configure(Array.Empty<string>());
            Hero.ClipInvulnerable = false;
            Hero.LegacyAnim = false;
#endif
            var previous = campaign;
            if (previous == null && CanSaveCampaign) previous = Campaign.Load();
            // Setups (A2): March again keeps the setup the last march began with (plain for a save from before setups).
            string again = previous != null && previous.HeroId == HeroKit.Current.id && previous.march != null &&
                !string.IsNullOrEmpty(previous.SetupId) ? previous.SetupId : null;
            if (!string.IsNullOrEmpty(setupId)) again = setupId;
            int marchTier = tier == 1 || tier == 2 ? tier : campaign?.Tier ?? 1;
            StartMarch(campaign?.look ?? new HeroLook(), previous, marchTier, lookIndex: look, setupId: again);
        }

        /// setupId (A2): the setup the march begins with (the A6 picker, March again); null = the -setup flag, else plain.
        void StartMarch(HeroLook look, Campaign previous = null, int tier = 1, int lookIndex = -1, int mockWins = 0, bool keepRunes = true,
            string setupId = null)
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
            campaign.InheritKept(previous, keepRunes);
            // The Muster Hall: the look picked on the dais (only an unlocked one).
            if (mockWins > 0) campaign.MockLordWins(mockWins);
            campaign.ChooseLook(lookIndex);
            AutoPilot.I?.SeedKnightLook(campaign);
            if (ReviewFlags.LordWins is int wins) campaign.SetTestLordWins(wins);
            else if (stormProof && !campaign.StormOpen) campaign.SetTestLordWins(Math.Max(5, campaign.LordWins));

            var runes = ReviewFlags.Runes;
            if (stormProof && !AutoPilot.IdleMarchRequested && !campaign.StormOpen && RuneBook.Socketed(0) == null && RuneBook.Socketed(1) == null &&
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
            campaign.march.deal = MarchDeal.Deal(new System.Random(dealSeed),
                sorcerer: campaign.HeroId == HeroKit.Sorcerer.id);
            // Setups (A2): the setup goes in the checkpoint and its skill in a free slot (no points; AllowedDomains unchanged).
            Setups.BeginMarch(campaign, setupId);
            // Deeds (A1): kept through every new march and START ANEW; only the march tracker starts over. Lord wins
            // set by a test or the hall's mock never write Lord-win rows.
            if (DeedsTriggers.Live)
                DeedsTriggers.MarchStarted(campaign, testWins: campaign.LordWins != (previous?.HeroId == campaign.HeroId ? previous.LordWins : 0));
            BeginMarchFlow();
            if (LordSigilTest.Requested)
            {
                LordSigilTest.SetFirstOpponent(campaign.march);
                MarchRun.Path.Add(0);
                var province = MarchRun.Current.Province(MarchRun.Stage);
                campaign.provinces.Add(province);
                SaveMarch();
                EnterMarchBattle(province);
                return;
            }
            SaveMarch();
            LoadMarchRoad(firstLook: true);
        }

        void ContinueMarch()
        {
            if (DeedsTriggers.Live) DeedsTriggers.MarchContinued(campaign);
            // Setups (A2): the checkpoint brings the march's setup back (a save from before setups reads as plain).
            Debug.Log($"[Setups] continue hero={campaign.HeroId} setup={Setups.Describe(Setups.Resolve(campaign.HeroId, campaign.SetupId))}");
            BeginMarchFlow();
            if (campaign.march.InBattle) EnterMarchBattle(campaign.provinces[MarchRun.Stage]);
            else if (campaign.march.pendingSpoilSkill) StartCoroutine(Load(MarchRoadScene, () =>
            {
                ShowMarchRoad();
                var reward = new MarchReward { territory = MarchRun.Current };
                var skills = MarchSpoils.SkillOffers(reward.territory, campaign.build, campaign.mapSeed);
                if (skills.Length > 0)
                {
                    SetFlow(FlowState.MarchTravel);
                    BindSpoilSkill(reward, skills);
                    GMRewardScreen.Show(marchMap.Page, reward, null, () => CompleteMarchReward(reward));
                }
                else
                {
                    MarchSpoils.LogEmptySkillOffer(reward.territory, campaign.build, MarchRun.Stage + 1);
                    campaign.march.pendingSpoilSkill = false;
                    SaveMarch();
                }
            }));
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
            MarchDeal.PrepareStep(campaign.march, step, campaign.mapSeed, paceLine, pace);
            int count = MarchRun.Choices(step);
            int missing = Enumerable.Range(0, count).Count(slot => !MarchRun.Offered(step, slot));
            if (missing == count) throw new InvalidOperationException($"Battle {step + 1} of {MarchRun.Steps} has no unused arena.");
            if (missing > 0) Debug.LogWarning($"[March] Battle {step + 1} of {MarchRun.Steps}: {missing} of {count} sockets have no unused arena in their region.");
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
                else if (route != null)
                {
                    int pick = route.Length == MarchRun.Steps - 2 ? next - 1 :
                        route.Length == MarchLand.Lines - 2 ? MarchRun.RowAt(next) - 2 : -1;
                    if (pick >= 0 && route[pick] is >= '0' and <= '2')
                        index = Mathf.Min(route[pick] - '0', MarchRun.Choices(next) - 1);
                }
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
            if (!MarchDeal.ForcedElite(MarchRun.RowAt(step))) return null;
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
            // Longer battles (2026-12-23): real play times, player log only.
            Debug.Log(FormattableString.Invariant($"[MarchTime] battle={MarchRun.Stage + 1} field={node.Name} tier={Gear.EnemyTier} won={result.won} wave={MarchRun.LastWave}/{battle.WaveCount} seconds={result.time:F0} level={result.level} march={state.battleSeconds:F0}"));
            AutoPilot.I?.RecordIdleMarchBattle(battle, result);
            AutoPilot.I?.RecordSorcererMarchBattle(battle, result);
            campaign.CommitBattleCarry();
#if GM_SANDBOX
            AutoPilot.I?.RecordMarchBattle(battle, result);
#endif
            state.finished = !result.won || node.Keep;
            SetFlow(FlowState.MarchTravel);
            MarchReward reward = null;
            if (result.won)
            {
                // Domain points polish (2026-12-09): determine the gain before granting the rune.
                var spoils = MarchSpoils.For(node, campaign);
                var territory = MarchRun.TerritoryAt(state, state.road[MarchRun.Stage]);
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
                    campaign.RecordStormMark(node.Lord);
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
                    if (RuneBook.Grant(spoils.runeId))
                    {
                        reward.runeId = spoils.runeId;
                        territory.wonRuneId = spoils.runeId;
                    }
                    else reward.runeAlreadyOwned = RuneBook.Owns(spoils.runeId);
                }
                if (node.Keep && !campaign.StormOpen)
                {
                    campaign.OpenStorm();
                    result.fieldLines.Add("The Storm has opened.");
                }
                reward.lordWins = campaign.LordWins;
                territory.points = spoils.points;
                campaign.CreditMarchPoints(node.Domain, spoils.points);
                if (DeedsTriggers.Live) DeedsTriggers.BattleWon(campaign, node, spoils.points);
                if (MarchSpoils.HasSkillOffer(node))
                {
                    var skills = MarchSpoils.SkillOffers(node, campaign.build, campaign.mapSeed);
                    state.pendingSpoilSkill = skills.Length > 0;
                    if (state.pendingSpoilSkill) BindSpoilSkill(reward, skills);
                    else MarchSpoils.LogEmptySkillOffer(node, campaign.build, MarchRun.Stage + 1);
                }
            }
            attacking.held = result.won;
            if (state.finished && DeedsTriggers.Live) DeedsTriggers.MarchEnded(campaign, result.won && node.Keep);
            PublishSkills();
            PublishMap();
            SaveMarch();
            StartCoroutine(ReturnToHide(result, state.finished, reward));
        }

        void BindSpoilSkill(MarchReward reward, SkillDef[] skills)
        {
            var state = campaign.march;
            var build = campaign.build;
            int battleNumber = MarchRun.Stage + 1;
            reward.skillOffers = skills.Select(build.NewSkillCard).ToArray();
            reward.resolveSkill = index =>
            {
                if (!state.pendingSpoilSkill) return;
                state.pendingSpoilSkill = false;
                reward.skillLearned = index >= 0 && index < skills.Length && build.LearnSkill(skills[index], fromSpoils: true);
                Debug.Log($"[SpoilSkill] offered={string.Join(",", skills.Select(skill => skill.id))} " +
                    $"picked={(reward.skillLearned ? skills[index].id : "skip")} battle={battleNumber}");
                if (reward.skillLearned)
                {
                    MarchRun.TerritoryAt(state, state.road[battleNumber - 1]).wonSkillId = skills[index].id;
                    PublishSkills();
                }
            };
        }

        void CompleteMarchReward(MarchReward reward)
        {
            SaveMarch();
            if (reward.skillLearned) marchMap.ShowRoute();
            SetFlow(FlowState.MarchRoute);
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
                GMRewardScreen.Show(marchMap.Page, reward, result, () => CompleteMarchReward(reward));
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
