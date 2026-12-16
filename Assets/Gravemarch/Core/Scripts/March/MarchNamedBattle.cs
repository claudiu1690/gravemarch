using System;
using System.Collections.Generic;
using Gravemarch.FX;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        Enemy namedMarchFoe;
        int namedMarchSerial;
        readonly List<(Enemy foe, int serial)> namedMarchCourt = new();
        internal EnemyKind MarchNamedKind { get; private set; }
        internal float MarchNamedEnteredAt { get; private set; }
        internal bool NamedMarchWon { get; private set; }
        Vector3 namedFallPosition;
        bool namedEndingStarted;
        const float EnrageInterval = 20f;
        const int MaxEnrageSteps = 6;
        internal const float StandardNamedEnrageDelay = 90f;
        internal static float NamedEnrageDelay => AutoPilot.EnrageShots ? 10f : StandardNamedEnrageDelay;
        Enemy namedFightFoe;
        int namedFightSerial;
        float namedFightSpawnAt;
        NamedEnrageBurn namedBurn;

        internal float NamedFightAge => time - namedFightSpawnAt;

        void BeginNamedFight(Enemy foe)
        {
            namedFightFoe = foe;
            namedFightSerial = foe.serial;
            namedFightSpawnAt = time;
            foe.MarchNamed = true;
        }

        void TickNamedEnrage()
        {
            var foe = namedFightFoe;
            if (!foe || !foe.Alive || foe.serial != namedFightSerial ||
                GameState.Flow != FlowState.Battle || GameState.SigilChoiceOpen) return;
            float age = NamedFightAge;
            while (foe.NamedEnrageSteps < MaxEnrageSteps &&
                age >= NamedEnrageDelay + foe.NamedEnrageSteps * EnrageInterval)
            {
                foe.StepNamedEnrage();
                if (foe.NamedEnrageSteps == 1)
                {
                    namedBurn = foe.gameObject.AddComponent<NamedEnrageBurn>();
                    namedBurn.Begin(foe);
                }
                Debug.Log(FormattableString.Invariant(
                    $"[Enrage] battle={MarchWaves.BattleNumber} foe={foe.kind.name} step={foe.NamedEnrageSteps} t={age:F2}"));
            }
        }

        void StopNamedBurn()
        {
            if (namedBurn) namedBurn.Stop();
            namedBurn = null;
        }

        void PrepareNamedMarchBattle()
        {
            var node = MarchRun.Current;
            lordDuel = node.Lord != null && ReviewFlags.LordDuel;
            if (node.Lord != null && !lordDuel)
                MarchNamedKind = EnemyKind.LordFor(node.Domain, node.Lord);
            else if (node.Elite)
            {
                string body = node.Domain switch
                {
                    Domain.Frost => "V_P16",
                    Domain.Blood => "V_H20",
                    _ => kChampion.models[0],
                };
                MarchNamedKind = kChampion.With(kChampion.id, node.Captain, new[] { body }, kChampion.scale, kChampion.models);
            }
            if (MarchNamedKind != null && !AutoPilot.NoPrewarm)
                horde.Prewarm(MarchNamedKind, 1);
        }

        void EnterNamedMarchFoe(Enemy foe)
        {
            namedMarchFoe = foe;
            namedMarchSerial = foe.serial;
            MarchNamedEnteredAt = time;
            BeginNamedFight(foe);
            if (foe.kind.behaviour == "lord")
            {
                lord = foe;
                lordSpawnAt = time;
                BeginLordProbe(foe);
                GMAudio.LordEntrance();
            }
            GameState.BossName = foe.kind.name;
            GameState.Boss01 = 1f;
            GameState.ObjectiveText = MarchNamedObjective;
            GameEvents.Banner?.Invoke(foe.kind.name.ToUpperInvariant() + " TAKES THE FIELD", "Kill him to end the battle.");
            Debug.Log($"[March] {foe.kind.name} entered at {time:F2}s, HP {foe.maxHp:F0}, blows {foe.kind.damage * foe.dmgMult:F2}");
        }

        void RecordMarchFoeDeath(Enemy foe)
        {
            if (foe == namedFightFoe && foe.serial == namedFightSerial)
            {
                Debug.Log(FormattableString.Invariant(
                    $"[NamedFight] battle={MarchWaves.BattleNumber} foe={foe.kind.name} seconds={NamedFightAge:F2} enraged={foe.NamedEnrageSteps}"));
                StopNamedBurn();
                namedFightFoe = null;
            }
            if (foe.kind.behaviour == "lord") CompleteLordProbe(foe);
            if (foe != namedMarchFoe || foe.serial != namedMarchSerial || NamedMarchWon) return;

            NamedMarchWon = true;
            Debug.Log($"[March] {foe.kind.name} fell at {time:F2}s, alive {time - MarchNamedEnteredAt:F2}s");
            namedFallPosition = foe.Pos;
            if (foe == lord) lordDiedAt = time;
            EndMarchWave("named foe fell");
            waveCleared = true;
            CancelMarchMarks();
            // CreditMarchWaveKill places the named reward in a shard at the point of death.
            foe.noXp = true;
            MarchRun.BankedPicks = ReviewFlags.WavePick ? 1 : 0;
        }

        void TickNamedMarchEnding()
        {
            if (namedEndingStarted) return;
            namedEndingStarted = true;
            Crumble();
            Missile.Clear();
            var rune = RuneBook.Find(MarchSpoils.For(MarchRun.Current).runeId);
            bool wonRune = rune != null && !RuneBook.Owns(rune.Id);
            GameState.ObjectiveText = lord ? "THE LORD IS FALLEN" : "THE CAPTAIN IS FALLEN";
            if (!lord)
                GameEvents.Banner?.Invoke(marchWave.namedTarget.ToUpperInvariant() + " IS FALLEN",
                    wonRune ? "His rune is yours." : "The field is yours.");
            if (wonRune) RuneBook.FlySpoils(rune.Id, namedFallPosition, FinishNamedMarchEnding);
            else After2(1.6f, FinishNamedMarchEnding);
        }

        void FinishNamedMarchEnding()
        {
            if (over || !Hero.I || Hero.I.Dead) return;
            if (MarchRun.Current.Lord != null) FinishMarchWithPicks(LordFalls);
            else Win();
        }
    }
}
