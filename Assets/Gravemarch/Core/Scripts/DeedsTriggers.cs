// Owner: stream A (Deeds + Setups, round A1, 18 Dec). When a Deed is done. Every trigger is a battle or card event:
// the last card of a Path taken, a battle won (its Lord, its Captain, the Domain bonus its points earn, the Regent),
// a Lord win reaching a look milestone, a flask drunk. Never from Build.earned (old saves re-derive it on the first map
// sync) and never from a restored save, except the two rows an old save already proves (Lord wins, an open Storm),
// which are filled in quietly.
using System;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class DeedsTriggers
    {
        /// A real game is running: not quick play (it puts the campaign back) and not clip capture.
        internal static bool Live => GM.I && !GM.QuickPlayActive && !ClipCapture.Active;

        static bool hooked;

        static void Hook()
        {
            if (hooked) return;
            hooked = true;
            Forks.FlaskDrunk += _ => { if (MarchCampaign() is Campaign campaign) DeedsStore.MarchFlask(campaign.HeroId); };
            Forks.BattleStarted += () => { if (MarchCampaign() is Campaign campaign) NoteSockets(campaign); };
        }

        /// The campaign of the march being played, when its Deeds tracker is open; else null.
        static Campaign MarchCampaign()
        {
            var campaign = Live && MarchRun.Active ? GM.I.campaign : null;
            return campaign != null && DeedsStore.MarchOpen(campaign.HeroId) ? campaign : null;
        }

        // ---------------------------------------------------------------- march start, Continue, march end

        /// A new march (BEGIN, START ANEW, a test start). Deeds are kept; only the march tracker starts over.
        /// testWins: the march's Lord wins were set by a test or mock, so Lord-win rows are not written from them.
        public static void MarchStarted(Campaign campaign, bool testWins = false)
        {
            if (campaign == null) return;
            Hook();
            DeedsStore.BeginMarch(campaign.HeroId, campaign.mapSeed, testWins);
            Debug.Log($"[Deeds] march start hero={campaign.HeroId} seed={campaign.mapSeed} done={DeedsStore.DoneCount}/{DeedsCatalogue.Count}");
        }

        /// Continue a saved march.
        public static void MarchContinued(Campaign campaign)
        {
            if (campaign == null) return;
            Hook();
            DeedsStore.ResumeMarch(campaign.HeroId, campaign.mapSeed);
            Backfill(campaign);
        }

        /// The march ended (lost, or the Pale Regent fell). Logs the march's Paths and Deeds for the bots.
        internal static void MarchEnded(Campaign campaign, bool won)
        {
            if (campaign == null) return;
            string hero = campaign.HeroId;
            Debug.Log($"[Deeds] march end hero={hero} seed={campaign.mapSeed} won={won} " +
                $"paths={DeedsStore.MarchPaths(hero)} flasks={DeedsStore.MarchFlasks(hero)} " +
                $"deeds={DeedsStore.MarchDeeds(hero).Count} [{string.Join(",", DeedsStore.MarchDeeds(hero))}] " +
                $"total={DeedsStore.DoneCount}/{DeedsCatalogue.Count}");
            DeedsStore.EndMarch(hero);
        }

        /// Rows an existing save already proves: Lord-win milestones and an open Storm (the Regent fell with this hero).
        /// Filled in quietly (no plate). Everything else starts empty.
        public static void Backfill(Campaign campaign)
        {
            if (campaign == null) return;
            LordWinRows(campaign, quiet: true);
            if (campaign.StormOpen) DeedsStore.Record(DeedsCatalogue.FeatRegent(campaign.HeroId), quiet: true);
        }

        // ---------------------------------------------------------------- cards

        /// A level-up card was taken. The last card of a Path side finishes that Path.
        internal static void CardTaken(Campaign campaign, Offer offer)
        {
            if (campaign == null || offer == null || offer.kind != CardKind.Side || offer.skill == null) return;
            var skill = campaign.build.Owned(offer.skill.id);
            var side = Forks.PickedSide(skill);
            if (side == null || !Finished(skill, side)) return;
            // Only the card that completes the Path counts (a repeat card on a finished Path never reaches here twice).
            if (offer.sideCard == null || !(offer.sideCard == side.last || side.last == null && side.cards.Contains(offer.sideCard))) return;
            string hero = campaign.HeroId;
            string id = DeedsCatalogue.PathId(hero, skill.def.id, skill.fork);
            int inMarch = DeedsStore.MarchPathFinished(hero);
            Debug.Log($"[Deeds] path finished hero={hero} {id} paths this march={inMarch}");
            DeedsStore.Record(id);
            if (inMarch >= 3) DeedsStore.Record(DeedsCatalogue.FeatThreePaths);
            string attack = DeedsCatalogue.AttackId(hero);
            if (DeedsStore.IsDone(DeedsCatalogue.PathId(hero, attack, ForkSide.A)) &&
                DeedsStore.IsDone(DeedsCatalogue.PathId(hero, attack, ForkSide.B)))
                DeedsStore.Record(DeedsCatalogue.FeatBothAttackPaths);
        }

        /// Every card of the side, and its final card when it has one, is held.
        public static bool Finished(OwnedSkill skill, ForkSideDef side) =>
            skill != null && side != null && side.cards != null && side.cards.All(c => skill.side.Contains(c.id)) &&
            (side.last == null || skill.side.Contains(side.last.id));

        // ---------------------------------------------------------------- battles

        /// A march battle was won. Called after the Lord win, the rune and the battle's Domain points are credited.
        internal static void BattleWon(Campaign campaign, MarchRun.Node node, int pointsGained)
        {
            if (campaign == null || node == null) return;
            string hero = campaign.HeroId;
            NoteSockets(campaign);

            if (node.Lord != null && !node.Keep)
            {
                var rune = RuneBook.ForLord(node.Lord);
                if (rune != null) DeedsStore.Record(DeedsCatalogue.LordId(rune.Id));
                else Debug.LogWarning("[Deeds] no Lord row for " + node.Lord);
                LordWinRows(campaign, quiet: false);
            }

            if (node.Elite && !string.IsNullOrEmpty(node.Captain))
            {
                DeedsStore.AddCaptain(node.Captain);
                if (DeedsCatalogue.Captains.All(name => DeedsStore.CaptainsDefeated.Contains(name)))
                    DeedsStore.Record(DeedsCatalogue.FeatCaptains);
            }

            // The Domain bonus earned live by this battle's points (3, 6, 9), as the march's points read now.
            campaign.marchPoints.TryGetValue(node.Domain, out int after);
            int before = after - Math.Max(0, pointsGained);
            foreach (var bonus in BuildData.Dominions.Where(b => b != null && b.domain == node.Domain))
                if (before < bonus.rank && after >= bonus.rank)
                    DeedsStore.Record(DeedsCatalogue.DomainId(bonus.domain, bonus.rank));
            if (BuildData.Domains.Count(d => campaign.marchPoints.TryGetValue(d, out int p) && p >= 9) >= 2)
                DeedsStore.Record(DeedsCatalogue.FeatTwoNines);

            if (RuneBook.All.All(rune => campaign.Runes.Owns(rune)))
                DeedsStore.Record(DeedsCatalogue.FeatRunes);

            if (node.Keep)
            {
                DeedsStore.Record(DeedsCatalogue.FeatRegent(hero));
                if (campaign.Tier == 2) DeedsStore.Record(DeedsCatalogue.FeatStorm(hero));
                if (!DeedsStore.MarchPartial(hero) && DeedsStore.MarchOpen(hero))
                {
                    if (DeedsStore.MarchFlasks(hero) == 0) DeedsStore.Record(DeedsCatalogue.FeatNoFlask);
                    if (!DeedsStore.MarchSocketsUsed(hero)) DeedsStore.Record(DeedsCatalogue.FeatNoSockets);
                }
            }
        }

        static void LordWinRows(Campaign campaign, bool quiet)
        {
            if (!quiet && DeedsStore.MarchTestWins(campaign.HeroId)) return;
            for (int index = 1; index <= KnightLooks.LastIndex; index++)
                if (campaign.LordWins >= KnightLooks.WinsForIndex(index))
                    DeedsStore.Record(DeedsCatalogue.LordWinsId(campaign.HeroId, index), quiet);
        }

        static void NoteSockets(Campaign campaign)
        {
            for (int i = 0; i < RuneBook.SocketCount; i++)
                if (campaign.Runes.Socketed(i) != null) { DeedsStore.MarchSockets(campaign.HeroId); return; }
        }
    }
}
