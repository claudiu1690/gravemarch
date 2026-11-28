using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 21 (Core C; brief r21_explore_and_levels, "the last minute", option B, owner 2026-11-21):
    ///   - the Reaping (5:00 to 6:00): every counted kill goes on a tally shown on the HUD; at 6:00 the tally pays
    ///     Grave-iron, 1 per 120 kills (lead 2026-11-21; about 4-7 a battle);
    ///   - the lord's guard (a choice at 5:00): "Call the lord's guard. Two more elites now. The lord drops one rarity higher."
    ///     Take it or leave it. Offered only when the province's ending pays a piece (ProvinceView.lootEnd).
    /// Hold battles in three acts only (not -oldthreat, not marches).
    public class Reaping
    {
        public const float From = 300f; public const int KillsPerIron = 120;   // lead 2026-11-21: 1 per 120 (the brief's 1 per 60 paid 7-14 a battle)
        readonly Battle b;
        public bool started, paid, guardOffered, guardCalled;
        public int kills, iron; public float guardAt = -1f;
        public Reaping(Battle battle) { b = battle; }

        public void OnKill()
        {
            // The first kill after arrival can precede this frame's PlacesTick.
            if (b.PurgeField && GameState.CaptainCame && !started) StartReaping();
            if (started && !paid) kills++;
        }

        void StartReaping()
        {
            started = true;
            GameEvents.Banner?.Invoke("THE REAPING", $"Every kill until the end counts: 1 Grave-iron per {KillsPerIron}");
            GameEvents.PlaceEvent?.Invoke("reaping", Hero.I ? Hero.I.transform.position : b.centre, "The Reaping begins");
        }

        void Pay()
        {
            if (!started || paid) return;
            paid = true;
            iron = kills / KillsPerIron;
            if (iron > 0)
            {
                Gear.AddGraveIron(iron);
                GMAudio.Play("pickup");
            }
            GameEvents.PlaceEvent?.Invoke("reaping", Hero.I ? Hero.I.transform.position : b.centre, $"Reaped {kills}: +{iron} Grave-iron");
        }

        public void Tick()
        {
            if (!b.ActsOn) return;
            bool purge = b.PurgeField;
            if (!started && (purge ? GameState.CaptainCame : b.time >= From)) StartReaping();
            if (started && !guardOffered && GameState.Flow == FlowState.Battle && !FieldPlaces.choiceOpen && b.duelPhase == 0) OfferGuard();
            if (!purge && b.time >= b.duration) Pay();
            GameState.ReapingActive = started && !paid;
            GameState.ReapingKills = kills; GameState.ReapingIron = paid ? iron : kills / KillsPerIron;
            GameState.ReapingTimeLeft = !purge && started && !paid ? Mathf.Max(0f, b.duration - b.time) : 0f;
        }

        void OfferGuard()
        {
            guardOffered = true;
            string lootEnd = GameState.Provinces.Find(p => p.id == GameState.SelectedProvinceId)?.lootEnd ?? "";
            string reward = FieldPlaces.EndRewardLine(lootEnd);
            if (reward.Length == 0 || !FieldPlaces.CanStepUp) return;   // nothing at the end to make richer (or the tier's cap is reached): no offer
            string who = lootEnd switch { "vault" => "the vault's guard", "champion" => "the champion's guard", "boss" => "the boss's guard", _ => "the lord's guard" };
            string title = lootEnd switch { "vault" => "Call the Vault's Guard", "champion" => "Call the Champion's Guard", "boss" => "Call the Boss's Guard", _ => "Call the Lord's Guard" };
            var cards = new List<CardView>
            {
                new CardView { kind = CardKind.Boon, title = title, subtitle = b.PurgeField ? "Two more elites" : "A harder last minute", effect = "Two more elites now. " + reward, footer = "", domain = Domain.Iron, noDomain = true, icon = Library.Icon("ultimate"), rarity = 2 },
                new CardView { kind = CardKind.Boon, title = "Let Them Sleep", subtitle = "Fight on as you are", effect = "No more elites. The reward stays as it is.", footer = "", domain = Domain.Iron, noDomain = true, rarity = 0 },
            };
            FieldPlaces.OfferChoice("guard", cards, i =>
            {
                if (i != 0) return;
                guardCalled = true; guardAt = b.time;
                GameState.EndRarityStep++;
                b.CallGuard(2);
                GameEvents.Banner?.Invoke(who.ToUpperInvariant() + " COMES", reward);
                GameEvents.PlaceEvent?.Invoke("guard", Hero.I ? Hero.I.transform.position : b.centre, "Two elites rise");
            });
        }

        public void Results(RunResult r)
        {
            if (b.PurgeField)
            {
                Pay();
                GameState.ReapingActive = false;
                GameState.ReapingIron = iron;
                GameState.ReapingKills = kills;
            }
            r.reapKills = kills; r.reapIron = paid ? iron : 0;
            if (started) r.fieldLines.Add($"The Reaping: {kills} kills, +{r.reapIron} Grave-iron");
            if (guardCalled) r.fieldLines.Add("You called the guard: the reward is one rarity higher");
        }

        public string Line(int n) => $"battle {n} Reaping: {(started ? $"{kills} kills from {(b.PurgeField ? "the captain's arrival" : "5:00")}, paid {(paid ? iron : 0)} Grave-iron" : "not reached")}; the guard {(guardOffered ? guardCalled ? $"called at {guardAt:0} s" : "offered, declined" : "not offered")}; the ending's rarity step +{GameState.EndRarityStep}";
    }
}
