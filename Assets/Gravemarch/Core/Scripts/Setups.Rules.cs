// Owner: stream A (Deeds + Setups, round A8, 18 Dec). The two rule setups play by their rules for the whole march, for
// both heroes, through the real systems. The player reads only Setups.RuleSentence; the numbers here stay off screen.
// The Penitent ("No flask. Each kill heals you a little."):
//   - no flask charges: Stats.StartingFlasks is 0, Second Wind is never dealt, Field Dressing heals without its flask half,
//     Hero.DrinkFlask does nothing; the HUD hides the flask (GMBattleHud) and STATS drops the Flasks row;
//   - every kill heals a little (Hero.KillCredit -> PenitentKill) instead of filling a flask, under its own hidden limit.
// The Lone Hand ("Three skill slots, not six. Your main attack deals 50% more damage."):
//   - Build.Slots is LoneHandSlots: the level-up deal, the spoils' skill offers, the bots, the HUD skill bar and the pause
//     Skills list all read it, so a fourth skill is never offered, learnt or shown;
//   - every hit of the main attack deals LoneHandAttackBonus more (Skills.HitOne: the sword's swings and the mace's ring,
//     Marshal's Cleave and its shockwaves, every Staff Bolt hit, splits and the heavy burst included).
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Setups
    {
        // Start values (P). The A9 sweep tunes these numbers only; no new rules.
        /// The Penitent: the share of full life a kill heals. Elites, captains, Lords and the Regent heal PenitentBigHeal.
        public const float PenitentKillHeal = .0025f, PenitentBigHeal = .04f;
        /// The Penitent (hidden, never on screen): the ordinary kills' heal stops at this share of full life each second, so a
        /// crowd wiped at once cannot refill the bar. The big kills are not limited.
        public const float PenitentLimitPerSecond = .03f;

        static SetupDef rulesForTest;

        /// Editor tests: play the rule setups' rules as this setup (null = back to the march's own setup).
        public static void SetRulesForTest(SetupDef setup) => rulesForTest = setup;

        /// The setup whose rules the march plays (the editor tests' setup while one is set). Never null.
        public static SetupDef RulesSetup => rulesForTest ?? Current;

        /// The march's (or quick battle's) setup is this one: read for the flasks at battle start, the skill slots and the
        /// card deal, which also run between battles.
        static bool MarchIs(string id) => rulesForTest != null ? rulesForTest.Id == id : !Disabled && Current.Id == id;

        /// The battle's setup (read once at battle start) is this one: read on every hit and kill.
        static bool BattleIs(string id) => rulesForTest != null ? rulesForTest.Id == id : ThisBattle != null && ThisBattle.Id == id && !Disabled;

        /// The Penitent's rules are in play for this march.
        public static bool PenitentOn => MarchIs(Penitent);
        /// The Lone Hand's rules are in play for this march.
        public static bool LoneHandOn => MarchIs(LoneHand);
        internal static bool PenitentBattle => BattleIs(Penitent);
        internal static bool LoneHandBattle => BattleIs(LoneHand);

        /// Skill slots of the march's build (Build.Slots): LoneHandSlots under the Lone Hand, else Build.MaxSlots.
        public static int SkillSlots => LoneHandOn ? LoneHandSlots : Build.MaxSlots;

        /// The flask charges a battle starts with: none under the Penitent.
        public static int FlaskCharges(int normal) => PenitentOn ? 0 : normal;

        /// The Lone Hand: a hit of the main attack deals this much (1 for every other setup).
        public static float MainAttackMul => LoneHandBattle ? 1f + LoneHandAttackBonus : 1f;

        /// Field Dressing (the filler card) under the Penitent: the life only.
        public static string FieldDressingEffect => PenitentOn
            ? "Restores 35% of Maximum Life."
            : "Restores 35% of Maximum Life and half a Flask Charge.";

        /// The Penitent's battle ledger (logged at battle end; the sweep reads it): life the kills healed, kills that healed.
        public static float KillHealed { get; private set; }
        public static int KillHeals { get; private set; }
        static float killHealWindow = -10f, killHealUsed;

        static void ResetRules()
        {
            KillHealed = 0f;
            KillHeals = 0;
            killHealWindow = -10f;
            killHealUsed = 0f;
        }

        /// The Penitent: a kill heals a little (Hero.KillCredit, in place of the flask fill). Through Hero.Heal, so the
        /// Arena's halved healing, Path healing bonuses and overheal into wards all apply as for any heal.
        /// The Penitent: an elite, captain, Lord or Regent kill healed you. It stands in for a flask drink: the Flask of Blood
        /// card and the Rune of the Black Draught fire on it (their text says so under the Penitent).
        public static event System.Action<Hero> PenitentBigKill;

        internal static void PenitentKill(Hero hero, Enemy foe)
        {
            if (!hero || hero.Dead || !foe) return;
            bool big = foe.kind.elite || foe.kind.captain || foe.kind.boss;
            float amount = hero.HpMax * (big ? PenitentBigHeal : PenitentKillHeal);
            if (!big)
            {
                if (Time.time >= killHealWindow + 1f) { killHealWindow = Time.time; killHealUsed = 0f; }
                amount = Mathf.Min(hero.HpMax * PenitentLimitPerSecond - killHealUsed, amount);
                if (amount <= 0f) return;
                killHealUsed += amount;
            }
            float before = hero.Hp;
            hero.Heal(amount);
            KillHealed += Mathf.Max(0f, hero.Hp - before);
            KillHeals++;
            if (big) PenitentBigKill?.Invoke(hero);
        }

        /// Editor test: the heal one kill gives a hero of this full life (big = elite, captain, Lord or Regent), before the limit.
        public static float KillHealForTest(float hpMax, bool big) => hpMax * (big ? PenitentBigHeal : PenitentKillHeal);
    }
}
