using System;
using System.Collections.Generic;
using System.Linq;

namespace Gravemarch.Core
{
    public partial class Campaign
    {
        Carry battleEntry;

        public void BeginBattleCarry()
        {
            RevertBattleCarry();
            build.ResetForProvince();
            battleEntry = Carry.Capture(build);
        }

        public void CommitBattleCarry() => battleEntry = null;

        public void RevertBattleCarry()
        {
            if (battleEntry == null) return;
            battleEntry.Restore(build);
            battleEntry = null;
        }
    }

    // One representation for both the on-disk carry and the in-memory battle checkpoint.
    [Serializable]
    internal sealed class Carry
    {
        [Serializable]
        public sealed class Ability
        {
            public string id;
            public int level;
            public int[] up;
            public bool mastery, capstone, evolved;
            public string[] runes, side;
            public int fork;
            public bool forkFlashPlayed, forkCuePlayed;

            public static Ability Capture(OwnedSkill s) => new Ability {
                id = s.def.id, level = s.level, up = (int[])s.up.Clone(), mastery = s.mastery,
                capstone = s.capstone, evolved = s.evolved, fork = (int)s.fork,
                side = s.side.OrderBy(card => card, StringComparer.Ordinal).ToArray(),
                forkFlashPlayed = s.forkFlashPlayed, forkCuePlayed = s.forkCuePlayed, runes = s.runes.Select(r => r.id).ToArray()
            };

            public OwnedSkill Restore(SkillDef def)
            {
                var s = new OwnedSkill { def = def, level = Math.Min(5, Math.Max(1, level)),
                    mastery = mastery, capstone = capstone, evolved = evolved };
                if (up != null) Array.Copy(up, s.up, Math.Min(up.Length, s.up.Length));
                if (Forks.UsesForks(def.id) && (fork == (int)ForkSide.A || fork == (int)ForkSide.B))
                {
                    s.fork = (ForkSide)fork;
                    if (side != null) s.side.UnionWith(side);
                    s.forkFlashPlayed = forkFlashPlayed;
                    s.forkCuePlayed = forkCuePlayed;
                }
                if (level <= 0) s.Relevel();
                if (runes != null)
                    foreach (var rune in runes.Select(BuildData.Rune)) if (rune != null) s.runes.Add(rune);
                return s;
            }
        }

        [Serializable]
        public sealed class Passive { public string id; public int count; }

        public int level, xp;
        public Ability attack;
        public Ability[] skills;
        public Passive[] passives;
        public string[] keystones;

        public static Carry Capture(Build b) => new Carry {
            level = b.level, xp = b.xp, attack = Ability.Capture(b.attack),
            skills = b.skills.Select(Ability.Capture).ToArray(),
            passives = b.passives.OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => new Passive { id = p.Key, count = p.Value }).ToArray(),
            keystones = b.keystones.Select(k => k.id).ToArray()
        };

        public void Restore(Build b)
        {
            b.level = Math.Max(1, level);
            b.xp = b.level == int.MaxValue ? 0 : Math.Max(0, xp);
            var attackDef = BuildData.Skill(HeroKit.Current.attackId);
            var savedAttack = attack?.id == attackDef.id ? attack : skills?.FirstOrDefault(s => s?.id == attackDef.id);
            b.attack = savedAttack?.Restore(attackDef) ?? new OwnedSkill { def = attackDef };
            b.skills.Clear();
            foreach (var saved in skills ?? Array.Empty<Ability>())
            {
                var def = BuildData.Skill(saved?.id);
                if (HeroKit.CanDeal(def) && b.Owned(def.id) == null && b.skills.Count < Build.MaxSlots)
                    b.skills.Add(saved.Restore(def));
            }
            b.passives.Clear();
            foreach (var p in passives ?? Array.Empty<Passive>())
                if (p?.id != null && p.count > 0) b.passives[p.id] = p.count;
            b.keystones.Clear();
            foreach (var id in keystones ?? Array.Empty<string>())
            {
                var k = BuildData.Keystone(id);
                if (k != null) b.keystones.Add(k);
            }
            b.ResetForProvince();
        }
    }
}
