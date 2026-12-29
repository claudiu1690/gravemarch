using System;
using System.Collections.Generic;
using System.Linq;

namespace Gravemarch.Core
{
    internal sealed class MarchSpoils
    {
        internal enum Kind { Ordinary, Elite, Lord, Keep }
        internal const int OrdinaryPoints = 1, LordPoints = 2;
        internal const int StormNewRunePoints = 1, StormOwnedRunePoints = 2;
        internal static readonly Domain[] OpeningSkillDomains = { Domain.Hex, Domain.Frost, Domain.Blood };

        internal Kind kind;
        internal int points;
        internal Domain domain, skillDomain;
        bool taggedSkill;
        internal string runeId, captain, sigil;

        // Domain points polish (2026-12-09)
        internal static MarchSpoils For(MarchRun.Node node, Campaign campaign = null)
        {
            campaign ??= GM.I ? GM.I.campaign : null;
            var kind = node.Keep ? Kind.Keep : node.Lord != null ? Kind.Lord : node.Elite ? Kind.Elite : Kind.Ordinary;
            int points = kind switch
            {
                Kind.Keep => 0,
                Kind.Lord => LordPoints,
                Kind.Elite when campaign?.Tier == 2 =>
                    string.IsNullOrEmpty(node.RuneId) || campaign.Runes.Owns(RuneBook.Find(node.RuneId))
                        ? StormOwnedRunePoints : StormNewRunePoints,
                Kind.Elite => 0,
                _ => OrdinaryPoints,
            };
            return new MarchSpoils
            {
                kind = kind, points = points, domain = node.Domain, skillDomain = node.SpoilSkillDomain, runeId = node.RuneId,
                taggedSkill = node.Line is 2 or 4,
                captain = node.Captain, sigil = kind == Kind.Lord ? Battle.SigilId(node.Domain) : null,
            };
        }

        internal static bool IsSkillDomain(Domain domain) => domain is Domain.Hex or Domain.Frost or Domain.Blood or Domain.Bone;
        internal static bool HasSkillOffer(MarchRun.Node node) => node.Line is 1 or 2 or 4;

        internal static Domain[] TagDomains(int row, bool sorcerer) => row == 4 && sorcerer
            ? new[] { Domain.Bone, Domain.Frost, Domain.Blood } : OpeningSkillDomains;

        static IEnumerable<SkillDef> LearnableSkills(Build build, Domain domain, bool ignoreSlotLimit = false) =>
            BuildData.Skills.Where(skill => !skill.noDomain && skill.domain == domain &&
                (build.attack.def.id != HeroKit.Sorcerer.attackId || SorcererCombat.PathSpellIds.Contains(skill.id)) &&
                build.CanLearn(skill, fromSpoils: true, ignoreSlotLimit: ignoreSlotLimit));

        internal static SkillDef[] SkillOffers(MarchRun.Node node, Build build, int seed)
        {
            if (!HasSkillOffer(node) || build.skills.Count >= Build.Slots) return Array.Empty<SkillDef>();   // A8: Lone Hand
            if (node.Line != 1 && !IsSkillDomain(node.SpoilSkillDomain)) return Array.Empty<SkillDef>();

            // A checkpoint can reopen the same offer. Keep these draws independent of card hands and the road deal.
            var rng = new Random(unchecked((seed * 397 ^ node.Line) * 397 ^ node.Slot));
            return node.Line == 1
                ? OpeningSkillDomains.SelectMany(domain => LearnableSkills(build, domain).OrderBy(_ => rng.Next()).Take(1)).ToArray()
                : LearnableSkills(build, node.SpoilSkillDomain).OrderBy(_ => rng.Next()).Take(3).ToArray();
        }

        internal static void LogEmptySkillOffer(MarchRun.Node node, Build build, int battle)
        {
            bool opening = node.Line == 1;
            bool tagged = IsSkillDomain(node.SpoilSkillDomain);
            int learnable = opening ? OpeningSkillDomains.Sum(domain => LearnableSkills(build, domain, ignoreSlotLimit: true).Count()) :
                tagged ? LearnableSkills(build, node.SpoilSkillDomain, ignoreSlotLimit: true).Count() : 0;
            string domain = opening ? string.Join("/", OpeningSkillDomains) : tagged ? node.SpoilSkillDomain.ToString() : "none";
            string reason = !opening && !tagged ? "missing_domain" :
                build.skills.Count >= Build.Slots ? "slots_full" : "no_learnable_skills";
            UnityEngine.Debug.Log($"[SpoilSkill] offered= picked=skip battle={battle} row={node.Line} " +
                $"slots={build.skills.Count}/{Build.Slots} domain={domain} learnable={learnable} reason={reason}");
        }

        internal string SkillTag(Build build)
        {
            if (!taggedSkill || !IsSkillDomain(skillDomain)) return null;
            if (build.skills.Count >= Build.Slots) return "No free slot";
            return LearnableSkills(build, skillDomain).Any() ? $"{skillDomain} skill" : $"No {skillDomain} skill available";
        }

        internal static string Tag(MarchRun.Node node) => node.Elite ? "ELITE BATTLE" : "";
        internal static string BattleLine(MarchRun.Node node, int battle)
        {
            if (node.Keep) return "The last battle";
            if (node.Lord != null) return ReviewFlags.LordDuel ? "2 waves, then a duel" : "3 waves. He joins the last.";
            string waves = MarchRun.Waves(node, battle) + " waves";
            if (node.Elite) return waves + ". Ends when the Captain falls.";
            return MarchWaves.Storm && battle >= MarchWaves.StormSpecialDebut ? waves + ". A captain leads the last." : waves;
        }

        internal string MainSpoils()
        {
            if (kind == Kind.Keep)
                return GM.I && GM.I.campaign?.StormOpen == true ? "The march is won" : "The Storm opens";
            if (points == 0) return null;
            string gain = $"+{points} {domain}";
            return kind == Kind.Lord ? gain + " · " + Battle.SigilName(sigil) : gain;
        }

        internal string RuneDetail()
        {
            if (kind == Kind.Elite && string.IsNullOrEmpty(runeId)) return $"You own both {domain} runes.";
            if (RuneBook.Owns(runeId))
                return kind == Kind.Lord ? "You already own his rune." : "You already own this rune.";
            return RuneBook.Find(runeId)?.Line;
        }
    }
}
