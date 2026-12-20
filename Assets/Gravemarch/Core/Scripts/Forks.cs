using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Gravemarch.Core
{
    public enum ForkSide { None = 0, A = 1, B = 2 }

    public sealed class ForkCard
    {
        public string id;
        public string name;
        public string line;
        /// The card's text under The Penitent (no flask), when it differs.
        public string penitentLine;
        public string Line => penitentLine != null && Setups.PenitentOn ? penitentLine : line;
    }

    public sealed class ForkSideDef
    {
        public string name;
        public string line;
        public ForkCard[] cards;
        public ForkCard last;
        public int[] deadTracks;
    }

    public sealed class ForkDef
    {
        public string skill;
        public ForkSideDef a, b;
    }

    public static class Forks
    {
        public const int Gate = 4;
        public static readonly ForkDef[] Defs = ForkData.Lane2.Concat(ForkData.Lane3).Concat(ForkData.Lane4)
            .Concat(ForkData.Sorcerer1).Concat(ForkData.Sorcerer2).Concat(ForkData.Sorcerer3).ToArray();

        public static ForkSide Side(OwnedSkill s) => s?.fork ?? ForkSide.None;
        public static ForkSide Side(string skillId) => Side(Battle.Build?.Owned(skillId));
        public static bool A(OwnedSkill s) => Side(s) == ForkSide.A;
        public static bool B(OwnedSkill s) => Side(s) == ForkSide.B;

        public static bool Has(string cardId)
        {
            int dot = cardId?.IndexOf('.') ?? -1;
            return dot > 0 && Battle.Build?.Owned(cardId.Substring(0, dot))?.side.Contains(cardId) == true;
        }

        internal static bool UsesForks(string skillId) => Get(skillId) != null;

        public static ForkDef Get(string skillId) => HeroKit.OldKnight && skillId is ("cleave" or "hoarfrost" or "witchmark" or "spikes")
            ? null : Array.Find(Defs, def => def.skill == skillId);

        internal static bool Ready(OwnedSkill skill)
        {
            if (skill == null || skill.fork != ForkSide.None || skill.Upgrades < Gate) return false;
            var def = Get(skill.def.id);
            return def?.a?.cards?.Length == 3 && def.b?.cards?.Length == 3;
        }

        internal static ForkSideDef PickedSide(OwnedSkill skill)
        {
            if (skill == null || skill.fork == ForkSide.None) return null;
            var def = Get(skill.def.id);
            return skill.fork == ForkSide.A ? def?.a : def?.b;
        }

        public static bool FirstCast(OwnedSkill s)
        {
            if (Side(s) == ForkSide.None || s.forkFlashPlayed) return false;
            s.forkFlashPlayed = true;
            return true;
        }

        public static void FirstCastLight(Hero hero, OwnedSkill skill)
        {
            if (!hero || skill == null) return;
            Color color = skill.def.id == "bolt" ? new Color32(40, 199, 165, 255) :
                skill.def.noDomain ? new Color(.86f, .92f, 1f) : skill.def.domain switch
            {
                Domain.Frost => new Color(.76f, .89f, 1f),
                Domain.Hex => new Color(1f, .69f, .31f),
                Domain.Blood => new Color(.42f, .18f, .23f),
                Domain.Bone => new Color(1f, .93f, .76f),
                _ => new Color(.86f, .92f, 1f)
            };
            var pulse = new GameObject("Fork first cast light");
            pulse.transform.SetParent(hero.transform, false);
            pulse.transform.localPosition = Vector3.up * 1.15f;
            var light = pulse.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 4f;
            light.intensity = 2.2f;
#if GM_SANDBOX
            FirstCastLit?.Invoke(skill);
#endif
            UnityEngine.Object.Destroy(pulse, .25f);
            hero.StartCoroutine(FadeLight(light));
        }

        static IEnumerator FadeLight(Light light)
        {
            float intensity = light.intensity;
            float end = Time.time + .25f;
            while (light && Time.time < end)
            {
                light.intensity = intensity * ((end - Time.time) / .25f);
                yield return null;
            }
        }

        public static void SideSound(OwnedSkill s, Vector3 at)
        {
            var side = Side(s);
            if (side == ForkSide.None || s.def.hero == "sorcerer") return;
            GMAudio.Play(s.def.id + SideSuffix(side), at);
            FirstCastSound(s, at);
        }

        internal static void FirstCastSound(OwnedSkill s, Vector3 at)
        {
            if (s.forkCuePlayed) return;
            s.forkCuePlayed = true;
            GMAudio.Play("fork.first", at);
        }

        static string SideSuffix(ForkSide side) => side == ForkSide.A ? ".a" : ".b";

        public static event Action<Enemy> Killed;
        public static event Action<Hero, Vector3> Rolled;
        public static event Action<Hero> FlaskDrunk;
        public static event Action<Hero, float> Ticked;
        public static event Action BattleStarted;
#if GM_SANDBOX
        internal static event Action<OwnedSkill> FirstCastLit;
#endif

        internal static void RaiseKilled(Enemy e) => Killed?.Invoke(e);
        internal static void RaiseRolled(Hero h, Vector3 dir) => Rolled?.Invoke(h, dir);
        internal static void RaiseFlaskDrunk(Hero h) => FlaskDrunk?.Invoke(h);
        internal static void RaiseTicked(Hero h, float dt) => Ticked?.Invoke(h, dt);

        internal static void RaiseBattleStarted()
        {
            RuneHooks.Subscribe();
            guards.Clear();
            untouchables.Clear();
            hastes.Clear();
            furies.Clear();
            quickens.Clear();
            mends.Clear();
            enemyMarks = new();
            ApplyLaunchArgument(Battle.Build);
            BattleStarted?.Invoke();
        }

        static readonly Dictionary<string, (float multiplier, float until)> guards = new();
        static readonly Dictionary<string, float> untouchables = new();
        static readonly Dictionary<string, (float multiplier, float until)> hastes = new();
        static readonly Dictionary<string, (float multiplier, float until)> furies = new();
        static readonly Dictionary<string, (float multiplier, float until)> quickens = new();
        static readonly Dictionary<string, (float multiplier, float until)> mends = new();
        sealed class EnemyMarks
        {
            internal int serial;
            internal readonly Dictionary<string, (float multiplier, float until, bool nextHitOnly, string onlySkillId)> exposures = new();
            internal readonly Dictionary<string, (float until, string onlySkillId)> crits = new();
        }

        static ConditionalWeakTable<Enemy, EnemyMarks> enemyMarks = new();
        static readonly List<string> consumedExposures = new();

        static float Product(Dictionary<string, (float multiplier, float until)> values)
        {
            float now = Time.time, product = 1f;
            foreach (var value in values.Values)
                if (now < value.until) product *= value.multiplier;
            return product;
        }

        internal static float DamageTaken => Product(guards);
        internal static float MoveSpeed => Product(hastes);
        internal static float AttackSpeed => Product(furies);
        internal static float CooldownRate => Product(quickens);
        internal static float Healing => Product(mends);
        internal static bool IsUntouchable
        {
            get
            {
                float now = Time.time;
                foreach (float end in untouchables.Values)
                    if (now < end) return true;
                return false;
            }
        }

        internal static float HitMultiplier(Enemy enemy, string skillId)
        {
            if (!enemyMarks.TryGetValue(enemy, out var marks) || marks.serial != enemy.serial) return 1f;
            float now = Time.time, multiplier = 1f;
            consumedExposures.Clear();
            foreach (var entry in marks.exposures)
            {
                var mark = entry.Value;
                if (now >= mark.until) { consumedExposures.Add(entry.Key); continue; }
                if (mark.onlySkillId != null && skillId != mark.onlySkillId) continue;
                multiplier *= mark.multiplier;
                if (mark.nextHitOnly) consumedExposures.Add(entry.Key);
            }
            foreach (string source in consumedExposures) marks.exposures.Remove(source);
            return multiplier;
        }

        internal static bool ForcesCrit(Enemy enemy, string skillId)
        {
            if (!enemyMarks.TryGetValue(enemy, out var marks) || marks.serial != enemy.serial) return false;
            float now = Time.time;
            foreach (var mark in marks.crits.Values)
                if (now < mark.until && mark.onlySkillId == skillId) return true;
            return false;
        }

        public static void Guard(string source, float damageTakenMult, float seconds) => guards[source] = (damageTakenMult, Time.time + seconds);
        public static void Untouchable(string source, float seconds) => untouchables[source] = Time.time + seconds;
        public static void Haste(string source, float moveMult, float seconds) => hastes[source] = (moveMult, Time.time + seconds);
        public static void Fury(string source, float attackSpeedMult, float seconds) => furies[source] = (attackSpeedMult, Time.time + seconds);
        public static void Quicken(string source, float rate, float seconds) => quickens[source] = (rate, Time.time + seconds);
        public static void Mend(string source, float healMult, float seconds) => mends[source] = (healMult, Time.time + seconds);
        public static void Expose(Enemy e, string source, float damageMult, float seconds, bool nextHitOnly, string onlySkillId = null) =>
            ForLife(e).exposures[source] = (damageMult, Time.time + seconds, nextHitOnly, onlySkillId);
        public static void CritMark(Enemy e, string source, float seconds, string onlySkillId) =>
            ForLife(e).crits[source] = (Time.time + seconds, onlySkillId);

        static EnemyMarks ForLife(Enemy enemy)
        {
            var marks = enemyMarks.GetOrCreateValue(enemy);
            if (marks.serial == enemy.serial) return marks;
            marks.serial = enemy.serial;
            marks.exposures.Clear();
            marks.crits.Clear();
            return marks;
        }

        internal static void TakeSide(OwnedSkill skill, ForkSide side)
        {
            if (skill.fork == side) return;
            skill.fork = side;
            skill.side.Clear();
            skill.forkFlashPlayed = skill.forkCuePlayed = false;
        }

        public static void DebugTake(Build b, string skillId, ForkSide side, params string[] cardIds)
        {
            if (b == null || !UsesForks(skillId) || side is not (ForkSide.A or ForkSide.B)) return;
            var skill = b.Owned(skillId);
            if (skill == null)
            {
                var def = BuildData.Skill(skillId);
                if (def == null || !HeroKit.CanDeal(def)) return;
                skill = new OwnedSkill { def = def };
                b.skills.Add(skill);
            }
            TakeSide(skill, side);
            if (cardIds == null) return;
            string prefix = skillId + SideSuffix(side) + ".";
            foreach (var id in cardIds)
            {
                string card = id?.Trim();
                if (string.IsNullOrEmpty(card)) continue;
                if (card.IndexOf('.') < 0) card = prefix + card;
                if (card.StartsWith(prefix, StringComparison.Ordinal) && card.Length > prefix.Length)
                    skill.side.Add(card);
            }
        }

        static void ApplyLaunchArgument(Build b)
        {
            if (b == null) return;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-forks");
            string requested = AutoPilot.I?.StoreShotForks ?? (index >= 0 && index + 1 < args.Length ? args[index + 1] : null);
            if (string.IsNullOrEmpty(requested)) return;
            foreach (var entry in requested.Split(';'))
            {
                var pair = entry.Split('=', 2);
                if (pair.Length != 2) continue;
                var pieces = pair[1].Split('+');
                string side = pieces[0].Trim();
                if (side.Equals("A", StringComparison.OrdinalIgnoreCase))
                    DebugTake(b, pair[0].Trim(), ForkSide.A, pieces[1..]);
                else if (side.Equals("B", StringComparison.OrdinalIgnoreCase))
                    DebugTake(b, pair[0].Trim(), ForkSide.B, pieces[1..]);
            }
        }
    }
}
