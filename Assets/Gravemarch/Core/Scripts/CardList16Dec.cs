#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;

namespace Gravemarch.Core
{
    /// 16 Dec: owner asked for a list of every card. Dumps each hero's dealable cards from the live data.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.Core.CardList16Dec.Run  -> Logs/cardlist_16dec.md
    public static class CardList16Dec
    {
        public static void Run()
        {
            var md = new StringBuilder();
            foreach (var hero in new[] { "knight", "sorcerer" })
            {
                HeroKit.Set(hero);
                md.AppendLine($"# {HeroKit.Current.name}\n");
                var skills = BuildData.Skills.Where(s => s.id == HeroKit.Current.attackId).Concat(
                    BuildData.Skills.Where(s => s.id != HeroKit.Current.attackId && s.id != "cleave" && s.id != "bolt" && HeroKit.CanDeal(s)));
                foreach (var raw in skills)
                {
                    var def = BuildData.Skill(raw.id) ?? raw;
                    bool weapon = def.id == HeroKit.Current.attackId;
                    string dom = def.noDomain ? "no Domain" : def.domain.ToString();
                    md.AppendLine($"## {def.name} ({(weapon ? "weapon" : dom)}){(def.hero == "" ? " — shared" : "")}");
                    if (!weapon) md.AppendLine($"- NEW SKILL card: {def.line}");
                    var t = SkillTracks.Get(new OwnedSkill { def = def });
                    if (t != null)
                    {
                        foreach (var tr in t.tracks)
                            md.AppendLine($"- {(tr.big ? "BIG upgrade" : "Upgrade")}: {tr.sub} (up to {tr.cap}x){(tr.afterMastery ? " [after Mastery]" : "")} — {tr.line}");
                    }
                    var fork = Forks.Get(def.id);
                    if (fork != null)
                    {
                        foreach (var (label, side) in new[] { ("A", fork.a), ("B", fork.b) })
                        {
                            if (side == null) continue;
                            md.AppendLine($"- PATH {label}: {side.name} — {side.line}");
                            foreach (var c in side.cards ?? new ForkCard[0]) md.AppendLine($"  - Path {label} card: {c.name} — {c.line}");
                            if (side.last != null) md.AppendLine($"  - Path {label} final card: {side.last.name} — {side.last.line}");
                        }
                    }
                    else if (t != null)
                    {
                        if (t.mastery != null) md.AppendLine($"- MASTERY: {t.mastery} — {t.masteryLine}");
                        if (t.capstone != null) md.AppendLine($"- CAPSTONE: {t.capstone} — {t.capstoneLine}");
                        var ev = def.evolution != null ? BuildData.Evolution(def.evolution) : null;
                        if (ev != null) md.AppendLine($"- EVOLUTION: {ev.name} — {ev.line}");
                    }
                    md.AppendLine();
                }
                md.AppendLine("## Passives");
                foreach (var p in SkillTracks.Passives.Where(p => HeroKit.Current.AllowsPassive(p.id)))
                    md.AppendLine($"- {p.name}{(p.domain.HasValue ? $" ({p.domain})" : "")}: {p.sub} (up to {p.times}x) — {p.line}");
                md.AppendLine();
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/cardlist_16dec.md", md.ToString());
        }
    }
}
#endif
