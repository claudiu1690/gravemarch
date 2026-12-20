using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        static readonly bool SorcererMarchFlag = Environment.GetCommandLineArgs().Contains("-sorcerermarch");
        internal static bool SorcererMarchRequested => SorcererProof && SorcererMarchFlag;

        static readonly (string Name, Domain Domain, string First, string Second)[] SorcererBuilds =
        {
            ("bolt-storm", Domain.Bone, "spikes", "charnelskull"),
            ("witch-hunter", Domain.Hex, "witchmark", "witchfall"),
            ("winter-siege", Domain.Frost, "hoarfrost", "glacierheart"),
            ("blood-engine", Domain.Blood, "redtide", "bloodstones")
        };
        readonly Dictionary<string, ForkSide> sorcererPreferredSides = new(StringComparer.OrdinalIgnoreCase);
        int sorcererBuildIndex = -1;

        IEnumerator PlaySorcererMarch()
        {
            var gm = GM.I;
            if (Arg("-battles") == null) battles = MarchRun.Steps;
            if (battles < 1 || battles > MarchRun.Steps)
                throw new ArgumentException($"-battles must be between 1 and {MarchRun.Steps}.");
            if (Seed >= 0) UnityEngine.Random.InitState(Seed);
            marchReview = true;
            Hero.AutoAim = true;
            gm.HeroPicker.Select(1, true);
            yield return WaitFlow(FlowState.MarchRoute, 90f);
            RequireFlow(FlowState.MarchRoute);
            if (!SorcererCombat.IsSorcerer || Battle.Build.attack.def.id != "bolt")
                throw new InvalidOperationException("The selected hero did not start with Staff Bolt.");
            if (!Forks.UsesForks("bolt"))
                throw new InvalidOperationException("Staff Bolt Paths are unavailable in this player.");
            ReadSorcererPlan();
            Note($"March setup: {Setups.Describe(Setups.Current)}");   // A2: -setup <id>

            try
            {
                for (int step = 0; step < battles; step++)
                {
                    if (sorcererBuildIndex < 0 || Arg("-marchpick") != null)
                        yield return PickTerritory(step);
                    else
                        yield return PickSorcererTerritory(step);
                    yield return WaitFlow(FlowState.Battle, 90f);
                    RequireFlow(FlowState.Battle);
                    BeginSorcererBattle();
                    yield return FightSorcererBattle();
                    yield return TakeSorcererSpoils();

                    RecordSorcererProgress();
                    var result = gm.LastResult ?? throw new InvalidOperationException("Battle ended without a result.");
                    WriteSorcererBattle(step + 1, result);
                    if (GameState.Flow == FlowState.MarchResult) break;
                }
            }
            finally { WriteSorcererSummary(); }
        }

        void ReadSorcererPlan()
        {
            var entries = plan.Split(';');
            sorcererBuildIndex = Array.FindIndex(SorcererBuilds,
                build => string.Equals(build.Name, entries[0].Trim(), StringComparison.OrdinalIgnoreCase));
            int start = sorcererBuildIndex >= 0 || entries[0].Trim().Equals("random", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            foreach (var entry in entries.Skip(start))
            {
                var pair = entry.Split('=', 2);
                string skill = pair[0].Trim().ToLowerInvariant();
                string side = pair.Length == 2 ? pair[1].Trim().ToUpperInvariant() : "";
                if (!Forks.UsesForks(skill) || side is not ("A" or "B") ||
                    !sorcererPreferredSides.TryAdd(skill, side == "A" ? ForkSide.A : ForkSide.B))
                    throw new ArgumentException($"Invalid Sorcerer plan entry '{entry}'. Use a build name and/or skill=A|B entries separated by semicolons.");
            }
        }

        IEnumerator PickSorcererTerritory(int step)
        {
            var wanted = SorcererBuilds[sorcererBuildIndex].Domain;
            int slot = Enumerable.Range(0, MarchRun.Choices(step)).Where(i => MarchRun.Offered(step, i))
                .OrderByDescending(i => RouteScore(MarchRun.NodeAt(step, i))).ThenBy(_ => rng.Next()).First();
            if (GM.ForcedEliteSlot(step) is int elite) slot = elite;
            var map = GM.I.MarchMapView;
            var node = MarchRun.NodeAt(step, slot);
            Note($"Sorcerer battle {step + 1}: {node.Name} ({node.Domain}), slot {slot}.");
            map.Hover(slot);
            yield return new WaitForSecondsRealtime(.4f);
            map.Pick(slot);

            int RouteScore(MarchRun.Node n)
            {
                int score = n.Domain == wanted ? 2 : 0;
                if (n.Line is 2 or 4 && n.SpoilSkillDomain == wanted && MissingSorcererBuildSpells() > 0) score += 3;
                return score;
            }
        }

        IEnumerator FightSorcererBattle()
        {
            float deadline = Time.realtimeSinceStartup + 1500f;
            while (GameState.Flow is FlowState.Battle or FlowState.LevelUp)
            {
                if (Time.realtimeSinceStartup >= deadline)
                    throw new InvalidOperationException("Sorcerer battle timed out.");
                if (GameState.SigilChoiceOpen) GameRequests.ResolveSigilChoice?.Invoke(true);
                else if (GameState.Flow == FlowState.LevelUp && GM.I.CurrentCards is { Count: > 0 } cards)
                {
                    yield return new WaitForSecondsRealtime(.7f);
                    // CurrentCards projects a fresh list around the same card views for each read.
                    if (GameState.Flow != FlowState.LevelUp || GM.I.CurrentCards is not { } currentCards ||
                        !cards.SequenceEqual(currentCards)) continue;
                    int choice = string.IsNullOrEmpty(GameState.ChoiceKind)
                        ? AutoPilotSetupSweep.Filter(cards, PickSorcererCard(cards)) : cards.Count - 1;   // A4: sweep extra runs
                    var card = cards[choice];
                    cardLog.Add($"L{GameState.Level}: {string.Join(" | ", cards.Select(c => c.title))} -> {card.title} ({card.cardId ?? card.skillId})");
                    GameRequests.ChooseCard?.Invoke(choice);
                    RecordSorcererProgress();
                }
                else if (GameState.Flow == FlowState.Battle && Hero.I is Hero hero && hero)
                {
                    Drive(hero);
                    SeekSorcererShards(hero);
                    KeepSorcererCastingDistance(hero);
                    FollowMarchAim(hero);
                    SampleSorcererBattle(Battle.I, hero);
                }
                yield return null;
            }
            FlushAimSecond();
        }

        // Bot fix (2026-12-19): the bolt kills far away, so walk over to loose XP shards like a player would.
        // Only when no foe is within 6 m of the hero (closer foes are kited below) and the shard has no foe
        // within 4 m of it; at most 30 m away, and not below 30% life. The bolt keeps auto-firing at the target.
        const float ShardSeekRange = 30f, ShardSafeFromHero = 6f, ShardGuard = 4f, ShardCluster = 5f;
        readonly List<Vector3> looseShards = new();

        void SeekSorcererShards(Hero hero)
        {
            if (hero.Dead || Hero.Manual || hero.intent.dodge || !Horde.I || XpShards.Live is not { } xp) return;
            if (hero.Hp < hero.HpMax * .30f || xp.GroundShards(looseShards) == 0) return;
            Vector3 at = hero.transform.position;
            if (Horde.I.LaneThreat(at, .65f, out _) || FoeWithin(at, ShardSafeFromHero)) return;

            float best = ShardSeekRange * ShardSeekRange;
            int pick = -1;
            for (int i = 0; i < looseShards.Count; i++)
            {
                Vector3 d = looseShards[i] - at;
                d.y = 0f;
                float distance = d.sqrMagnitude;
                if (distance >= best || FoeWithin(looseShards[i], ShardGuard)) continue;
                best = distance;
                pick = i;
            }
            if (pick < 0) return;

            // Head for the middle of the shards lying around the nearest safe one.
            Vector3 centre = Vector3.zero;
            int count = 0;
            foreach (var shard in looseShards)
            {
                if ((shard - looseShards[pick]).sqrMagnitude > ShardCluster * ShardCluster) continue;
                centre += shard;
                count++;
            }
            Vector3 to = centre / count - at;
            to.y = 0f;
            if (to.sqrMagnitude < .25f) to = looseShards[pick] - at;
            to.y = 0f;
            if (to.sqrMagnitude < .01f) return;
            hero.intent.move = to.normalized;
        }

        static bool FoeWithin(Vector3 point, float radius)
        {
            float r2 = radius * radius;
            foreach (var e in Enemy.All)
            {
                if (!e.Alive || e.state == Enemy.State.Rising) continue;
                Vector3 d = e.Pos - point;
                d.y = 0f;
                if (d.sqrMagnitude < r2) return true;
            }
            return false;
        }

        void KeepSorcererCastingDistance(Hero hero)
        {
            if (hero.Dead || Hero.Manual || hero.intent.dodge || !Horde.I) return;
            Vector3 at = hero.transform.position;
            if (Horde.I.LaneThreat(at, .65f, out _)) return;
            var threat = Horde.I.Nearest(at, 6f);
            if (!threat) return;
            Vector3 away = at - threat.Pos;
            away.y = 0f;
            if (away.sqrMagnitude < .01f) return;
            away.Normalize();
            Vector3 orbit = Vector3.Cross(Vector3.up, away) * circleSign;
            hero.intent.move = (orbit * .65f + away * .75f).normalized;
        }

        IEnumerator TakeSorcererSpoils()
        {
            float deadline = Time.realtimeSinceStartup + 90f;
            var pages = new HashSet<int>();
            while (GameState.Flow == FlowState.MarchTravel && Time.realtimeSinceStartup < deadline)
            {
                var map = GM.I.MarchMapView;
                if (map && map.TakenVisible && map.RewardScreen is GMRewardScreen reward && reward)
                {
                    if (reward.PageNumber == GMRewardScreen.SkillPage)
                        reward.SubmitSpoilSkill(PickSorcererSpoil);
                    else
                        yield return SubmitMarchReward(reward, pages);
                }
                yield return null;
            }
            if (GM.I.LoadingScene || GameState.Flow is not (FlowState.MarchRoute or FlowState.MarchResult))
                throw new InvalidOperationException($"Sorcerer spoils ended in {GameState.Flow}.");
        }

        bool IsSorcererBuildSpell(string id) => sorcererBuildIndex >= 0 &&
            (id == SorcererBuilds[sorcererBuildIndex].First || id == SorcererBuilds[sorcererBuildIndex].Second);

        int MissingSorcererBuildSpells()
        {
            if (sorcererBuildIndex < 0) return 0;
            var build = SorcererBuilds[sorcererBuildIndex];
            return (Battle.Build.Owned(build.First) == null ? 1 : 0) + (Battle.Build.Owned(build.Second) == null ? 1 : 0);
        }

        int PickSorcererSpoil(CardView[] cards)
        {
            int preferred = Array.FindIndex(cards, card => IsSorcererBuildSpell(card.skillId));
            if (preferred >= 0) return preferred;
            if (Battle.Build.skills.Count + MissingSorcererBuildSpells() >= Build.Slots) return -1;   // A8: three under the Lone Hand
            int wanted = Array.FindIndex(cards, card => sorcererPreferredSides.ContainsKey(card.skillId));
            return wanted >= 0 ? wanted : rng.Next(cards.Length);
        }

        int PickSorcererCard(List<CardView> cards)
        {
            int baseline = StartingPick(cards, GameState.Level, rng);
            int free = Build.Slots - Battle.Build.skills.Count;
            int missing = MissingSorcererBuildSpells();
            return Enumerable.Range(0, cards.Count).OrderByDescending(i => Score(cards[i]))
                .ThenByDescending(i => i == baseline).First();

            int Score(CardView card)
            {
                if (card.kind == CardKind.NewSkill)
                {
                    if (IsSorcererBuildSpell(card.skillId)) return 12;
                    // Lead (A9): a skill-less start (Unbound, Penitent, Lone Hand) takes its first spells like a player would.
                    if (Battle.Build.skills.Count < 2 && free > 0) return 11;
                    if (free <= missing) return -1;
                    return sorcererPreferredSides.ContainsKey(card.skillId) ? 8 : Spells.Owns(card.skillId) ? 4 : 0;
                }
                if (card.kind == CardKind.Fork)
                {
                    if (sorcererPreferredSides.TryGetValue(card.skillId, out var side))
                        return card.cardId == card.skillId + (side == ForkSide.A ? ".a" : ".b") ? 11 : -2;
                    return 9;
                }
                if (card.kind == CardKind.Side) return card.rarity == 2 ? 10 : 9;
                if (card.kind == CardKind.SkillLevel && (IsSorcererBuildSpell(card.skillId) ||
                    sorcererPreferredSides.ContainsKey(card.skillId) || card.skillId == "bolt")) return 5;
                return 0;
            }
        }
    }
}
