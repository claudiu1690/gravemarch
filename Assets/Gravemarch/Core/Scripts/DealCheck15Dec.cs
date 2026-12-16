#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    /// 15 Dec check of the level-up deal (owner: no upgrades for owned skills; Grave Spikes / Charnel Skull over and over).
    /// Plays 40 Sorcerer marches of 12 level-ups each with a player who always takes the weapon or a passive and refuses
    /// every new skill, like the owner's run. Writes Logs/dealcheck_15dec.txt.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.Core.DealCheck15Dec.Run
    public static class DealCheck15Dec
    {
        public static void Run()
        {
            HeroKit.Set("sorcerer");
            var rng = new System.Random(15);
            int hands = 0, withSkillUpgrade = 0, pathHands = 0, restBroken = 0, newSkillCards = 0;
            var newSeen = new Dictionary<string, int>();
            var report = new StringBuilder();
            for (int march = 0; march < 40; march++)
            {
                Stats.Points = new Dictionary<Domain, int> { { Domain.Bone, 2 }, { Domain.Frost, 1 }, { Domain.Blood, 1 }, { Domain.Hex, 1 } };
                Build.AllowedDomains = new[] { Domain.Bone, Domain.Frost, Domain.Hex };
                var b = new Build();
                foreach (var id in new[] { "bulwark", "glacierheart", "bloodstones", "witchmark" }) b.LearnSkill(BuildData.Skill(id), true);
                var lastShown = new Dictionary<string, int>();
                for (int h = 1; h <= 12; h++)
                {
                    b.level++;
                    var hand = b.RollOffers(rng);
                    hands++;
                    bool path = hand.Any(o => o.kind == CardKind.Fork);
                    if (path) pathHands++;
                    else if (hand.Any(o => o.skill != null && o.skill != b.attack.def && b.Owned(o.skill.id) != null &&
                        o.kind is CardKind.SkillLevel or CardKind.Mastery or CardKind.Side or CardKind.Evolution)) withSkillUpgrade++;
                    foreach (var o in hand.Where(o => o.kind == CardKind.NewSkill))
                    {
                        newSkillCards++;
                        newSeen[o.skill.name] = newSeen.TryGetValue(o.skill.name, out int n) ? n + 1 : 1;
                        if (lastShown.TryGetValue(o.skill.id, out int last) && h - last <= 3) restBroken++;
                        lastShown[o.skill.id] = h;
                    }
                    if (march == 0)
                        report.AppendLine($"hand {h}: " + string.Join(" | ", hand.Select(o => $"{o.kind} {o.skill?.name ?? o.passive?.name ?? "-"}")));
                    // The owner's habit: weapon card first, then a passive, then anything that is not a new skill.
                    var pick = hand.FirstOrDefault(o => o.skill == b.attack.def) ?? hand.FirstOrDefault(o => o.kind == CardKind.Passive)
                        ?? hand.FirstOrDefault(o => o.kind != CardKind.NewSkill) ?? hand[0];
                    b.PassedOn(hand, pick);
                    b.Apply(pick);
                }
            }
            int normal = hands - pathHands;
            report.Insert(0, $"hands {hands}, Path hands {pathHands}, other hands with an owned-skill upgrade {withSkillUpgrade}/{normal}\n" +
                $"new-skill cards {newSkillCards}; shown again within 3 hands of being passed on: {restBroken}\n" +
                "new-skill cards by name: " + string.Join(", ", newSeen.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value}")) + "\n\n");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/dealcheck_15dec.txt", report.ToString());
            Debug.Log("[DealCheck] " + report.ToString().Split('\n')[0]);
        }
    }
}
#endif
