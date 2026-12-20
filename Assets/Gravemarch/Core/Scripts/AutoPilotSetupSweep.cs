// Owner: stream A (Deeds + Setups, round A4, 18 Dec). The setup bot sweep (build plan section 6). Dry run after A4, full
// run in A9. Tools\SetupSweep.ps1 launches the player's own march bots (Knight: the player march; Sorcerer:
// -autopilothero sorcerer -sorcerermarch), one march per process, at most 3 windows, each with its own -savedir, and adds:
//   -setup <id>            the march's setup (Setups.cs)
//   -setupsweep            this file: one row per battle to <-autotest dir>\setup_sweep.tsv, no screenshots
//   -sweeprule <rule>      the extra runs: "nostarterup" (the setup's skill is never upgraded) or "nodomain" (no card of
//                          the setup's Domain is taken); the bot then takes the best card that obeys the rule
//   -sweepspeed <n>        battle clock speed (1 = real time; the script passes 2 by default, as AutoPilotStep8Knight's 3)
// The script then reads every setup_sweep.tsv and prints the table and the plan's pass checks.
// A8: the rule setups run through the same bots (-setup penitent / lonehand): the Penitent's bot never has a flask to drink
// and keeps fighting at low life (kills heal it), the Lone Hand's bots stop taking skills at Build.Slots. The rows add the Penitent's
// kill heal a minute, the skills held, the march's slots and the flask charges, so the script checks both rules.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public static class AutoPilotSetupSweep
    {
        public const string Flag = "-setupsweep", RuleFlag = "-sweeprule", SpeedFlag = "-sweepspeed", FileName = "setup_sweep.tsv";
        public const string NoStarterUp = "nostarterup", NoDomain = "nodomain";

        static readonly string[] args = Environment.GetCommandLineArgs();

        /// The sweep is on: an autotest player run with -setupsweep.
        public static readonly bool Active = args.Contains("-autotest") && args.Contains(Flag);

        /// The extra run's card rule ("" = none).
        public static readonly string Rule = Active ? (Arg(RuleFlag) ?? "").ToLowerInvariant() : "";

        static readonly float speed = Active && float.TryParse(Arg(SpeedFlag), NumberStyles.Float, CultureInfo.InvariantCulture, out float s)
            ? Mathf.Clamp(s, 1f, 4f) : 1f;

        static string Arg(string name)
        {
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        static readonly string[] Columns =
        {
            "hero", "setup", "rule", "seed", "step", "field", "won", "time", "level", "kills", "lifeLost", "lifeMax", "flasks",
            "mainShare", "weaponFreeze", "bossTellsPerMin", "weaponHealPerMin", "bloodPoints", "bonesAvg", "bonesGrown",
            "bonesBroken", "blowsThinned", "bonesSaved", "floorBlows", "swings", "strokes", "strokeFoes", "strokeDamageShare",
            "paths", "deeds", "killHealPerMin", "skills", "slots", "flasksMax"
        };

        /// Battle end (Setups.BattleEnded): one row for this battle. Columns above; the march's Paths and Deeds are its running
        /// totals so far (the last row of a march holds the march's own).
        internal static void BattleEnded(Battle battle, bool won, SetupDef setup, float mainShare, float bonesAvg, float minutes)
        {
            if (!Active || !battle || setup == null) return;
            try
            {
                string dir = Arg("-autotest") ?? "autotest";
                if (!Path.IsPathRooted(dir)) dir = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, dir));
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, FileName);
                string hero = HeroKit.Current.id;
                var h = Hero.I;
                float total = 0f, stroke = 0f;
                foreach (var kv in battle.KnightProofDamage)
                {
                    total += kv.Value;
                    if (kv.Key == Setups.StrokeSource) stroke = kv.Value;
                }
                string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
                var row = new object[]
                {
                    hero, setup.Id, Rule == "" ? "none" : Rule, AutoPilot.Seed, MarchRun.Active ? MarchRun.Current.Line : 0,
                    (battle.provinceName ?? "").Replace('\t', ' '), won ? 1 : 0, F(battle.time), Battle.Build?.level ?? 0, battle.kills,
                    h ? h.damageTaken : 0, h ? Mathf.RoundToInt(h.HpMax) : 0, h ? h.flasksUsed : 0,
                    F(mainShare), F(Setups.WeaponFreeze), F(Setups.BossTellsFrozen / minutes), F(Setups.WeaponHealed / minutes),
                    Stats.Pt(Domain.Blood), F(bonesAvg), Setups.BonesGrown, Setups.BonesBroken, Setups.BlowsThinned,
                    F(Setups.BonesSaved), Setups.FloorBlows, Setups.Swings, Setups.Strokes, Setups.StrokeFoes,
                    F(total > 0f ? stroke / total : 0f), DeedsStore.MarchPaths(hero), DeedsStore.MarchDeeds(hero).Count,
                    // A8: the Penitent's kill heal a minute, skills held against the march's slots (the Lone Hand: 3), flask charges
                    F(Setups.KillHealed / minutes), Battle.Build?.skills.Count ?? 0, Build.Slots, h ? h.FlasksMax : 0
                };
                var lines = new List<string>();
                if (!File.Exists(file)) lines.Add(string.Join("\t", Columns));
                lines.Add(string.Join("\t", row.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture))));
                File.AppendAllLines(file, lines);
            }
            catch (Exception e) { Debug.LogWarning("[SetupSweep] row not written: " + e.Message); }
        }

        /// The bot's card pick under the extra run's rule: the chosen card if it obeys, else the first card that does, else the
        /// chosen one (every card breaks the rule). Wager and Sigil choices are left alone by the callers.
        internal static int Filter(IList<CardView> cards, int chosen)
        {
            if (!Active || Rule == "" || cards == null || chosen < 0 || chosen >= cards.Count) return chosen;
            var setup = Setups.ThisBattle;
            if (setup == null || !setup.HasDomain) return chosen;
            if (Obeys(cards[chosen], setup)) return chosen;
            for (int i = 0; i < cards.Count; i++)
                if (Obeys(cards[i], setup))
                {
                    Debug.Log($"[SetupSweep] {Rule}: {cards[chosen].title} -> {cards[i].title}");
                    return i;
                }
            return chosen;
        }

        static bool Obeys(CardView card, SetupDef setup) => Rule switch
        {
            // any card that changes the setup's own skill once held (levels, Paths, mastery, evolution, runes)
            NoStarterUp => card.skillId != setup.StarterId || card.kind == CardKind.NewSkill,
            NoDomain => card.noDomain || card.kind == CardKind.Boon || card.domain != setup.Domain,
            _ => true,
        };

        /// No screenshots in a sweep run (AutoPilot.Shot asks).
        internal static bool SkipShots => Active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Active) return;
            Debug.Log($"[SetupSweep] on: setup={Setups.FlagId} rule={(Rule == "" ? "none" : Rule)} speed={speed}");
            if (speed <= 1f) return;
            var go = new GameObject("[Setup sweep clock]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<SweepClock>();
        }

        /// Battle clock at the sweep speed: only ever raises a running battle's 1x (pauses and level-ups keep their 0).
        sealed class SweepClock : MonoBehaviour
        {
            void LateUpdate()
            {
                if (GameState.Flow == FlowState.Battle && Mathf.Approximately(Time.timeScale, 1f)) Time.timeScale = speed;
            }
        }
    }
}
