using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public enum Gift { Swings, Damage, Cooldowns, Area, Flask, Protection, Leech, Speed }

    public sealed class ShrineGifts
    {
        static readonly (string title, string line, string icon, string stat, string amount)[] gifts =
        {
            ("Faster swings", "You swing 25% faster.", "attack", "Attack speed", "+25%"),
            ("More damage", "You deal 25% more damage.", "gift.fist", "Damage", "+25%"),
            ("Quicker skills", "Your skill cooldowns are 25% shorter.", "gift.hourglass", "Cooldown time", "-25%"),
            ("Wider reach", "Your area skills reach a third farther.", "gift.burst", "Area reach", "+1/3"),
            ("One more flask", "Gain one flask charge and refill every flask now.", "gift.flask", "", ""),
            ("Protection", "You take 20% less damage.", "gift.shield", "Damage taken", "-20%"),
            ("Life steal", "Heal for 5% more of the damage you deal.", "vampiric", "Life steal", "+5%"),
            ("Faster steps", "You move 15% faster.", "gift.run", "Movement speed", "+15%"),
        };
        readonly HashSet<Gift> offered = new();
        readonly List<Gift> held = new();
        public IReadOnlyList<Gift> Held => held;
        public static Sprite Icon(Gift gift) => Library.Icon(gifts[(int)gift].icon);
        public static string Name(Gift gift) => gifts[(int)gift].title;
        public static string Effect(Gift gift) => gifts[(int)gift].line;
        public static bool Has(Gift gift) => Battle.I && Battle.I.gifts.held.Contains(gift);
        public static float Multiplier(Gift gift, float active) => Has(gift) ? active : 1f;

        internal Gift[] Draw(System.Random rng)
        {
            if (offered.Count >= 6) return System.Array.Empty<Gift>();
            var choices = Enumerable.Range(0, gifts.Length).Select(i => (Gift)i).Where(g => !offered.Contains(g))
                .OrderBy(_ => rng.Next()).Take(3).ToArray();
            foreach (var g in choices) offered.Add(g);
            return choices;
        }

        static float Value(Gift g) => g switch
        {
            Gift.Swings => Stats.AttackSpeed, Gift.Damage => Stats.Damage, Gift.Area => Stats.Area,
            Gift.Protection => Stats.DamageTaken, Gift.Speed => Stats.MoveSpeed, Gift.Leech => Stats.LifeSteal,
            Gift.Flask => Hero.I ? Hero.I.FlasksMax : 0f, _ => Multiplier(Gift.Cooldowns, .75f)
        };

        public void Offer()
        {
            var choices = Draw(new System.Random(Random.Range(0, int.MaxValue)));
            if (choices.Length == 0) return;
            var cards = choices.Select(g => new CardView { kind = CardKind.Boon, noDomain = true,
                title = Name(g), subtitle = "Until this battle ends", effect = gifts[(int)g].line + " Until this battle ends.", icon = Icon(g),
                stats = string.IsNullOrEmpty(gifts[(int)g].stat) ? new List<StatRow>() :
                    new List<StatRow> { new StatRow { label = gifts[(int)g].stat, next = gifts[(int)g].amount } } }).ToList();
            GameState.ChoiceKind = "gift";
            GM.I.OfferChoice(cards, index =>
            {
                GameState.ChoiceKind = "";
                if (index < 0 || index >= choices.Length) return;
                var g = choices[index];
                float before = Value(g);
                held.Add(g);
                if (g == Gift.Flask && Hero.I) { Hero.I.FlasksMax++; Hero.I.RefillFlask(Hero.I.FlasksMax); }
                Debug.Log($"[Rules] shrine gift {Name(g)} applied: {gifts[(int)g].line} Value {before:F3}->{Value(g):F3}, held {held.Count}");
            });
        }

        public void End()
        {
            if (held.Contains(Gift.Flask) && Hero.I)
            {
                Hero.I.FlasksMax--;
                Hero.I.Flasks = Mathf.Min(Hero.I.Flasks, Hero.I.FlasksMax);
            }
            var expired = held.ToArray();
            held.Clear();
            offered.Clear();
            foreach (var g in expired) Debug.Log($"[Rules] {Name(g)} expired at battle end, value {Value(g):F3}, held {held.Count}");
        }
    }
}
