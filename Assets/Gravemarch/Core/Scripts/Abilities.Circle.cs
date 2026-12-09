using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Abilities
    {
        const float GravePulseSeconds = 5f, QuickPulseSeconds = 3f, GravePulseRadius = 1.5f;
        const float PulsePower = 2f, PulseThrow = 1.5f, ThrowingPulse = 3.5f, PulseCurse = 6f, LongPulseCurse = 12f;
        const float PlantedDamage = 2f, TwoCirclesSeconds = 4f, HungryGroundHeal = .005f;
        const float HallowedGuard = .8f, HallowedRefresh = .25f, CircleRefresh = 25f;

        static readonly List<(ZoneFx zone, float until)> lingeringCircles = new();
        static Hero circleRoll;
        static ForkSide circleSide;
        static float circlePower, circleArea, pulseInterval;

        static class CircleForkEvents
        {
            static CircleForkEvents()
            {
                Forks.Rolled += CircleRollStarted;
                Forks.Killed += CircleKilled;
                Forks.BattleStarted += ResetCircleFork;
            }

            internal static void Subscribe() { }
        }

        static void ResetCircleFork()
        {
            lingeringCircles.Clear();
            circleRoll = null;
            circleSide = ForkSide.None;
            circlePower = circleArea = pulseInterval = 0f;
            circlePulseAt = circleRenewAt = 0f;
        }

        static void CircleRollStarted(Hero hero, Vector3 dir)
        {
            if (Forks.B(S("gravecircle"))) circleRoll = hero;
        }

        static void CircleKilled(Enemy foe)
        {
            var hero = Hero.I;
            if (hero && Forks.B(S("gravecircle")) && Forks.Has("gravecircle.b.hungryground") && InPlantedCircle(foe.Pos))
                hero.Heal(hero.HpMax * HungryGroundHeal);
        }

        static bool InPlantedCircle(Vector3 at)
        {
            if (Contains(circle)) return true;
            foreach (var old in lingeringCircles)
                if (Time.time < old.until && Contains(old.zone)) return true;
            return false;

            bool Contains(ZoneFx zone)
            {
                if (zone == null || zone.Done) return false;
                Vector3 delta = at - zone.At;
                delta.y = 0f;
                float r = zone.Radius * Stats.Area;
                return delta.sqrMagnitude <= r * r;
            }
        }

        internal static bool CirclePulses(OwnedSkill skill) =>
            Forks.UsesForks(skill.def.id) ? Forks.A(skill) : skill.mastery;

        internal static float CirclePulseEvery(OwnedSkill skill)
        {
            float seconds = !Forks.UsesForks(skill.def.id)
                ? Mathf.Max(QuickPulseSeconds, GravePulseSeconds - skill.up[SkillTracks.Speed])
                : skill.side.Contains("gravecircle.a.quickpulse") ? QuickPulseSeconds : GravePulseSeconds;
            return seconds * (1f - .05f * Stats.Pass("quickhands"));
        }

        static void TickCircle(Hero hero, Build build)
        {
            CircleForkEvents.Subscribe();
            var skill = S("gravecircle");
            if (skill == null) return;

            Vector3 at = hero.transform.position;
            float radius = SkillTracks.Radius(skill);
            float power = Power(skill, hero);
            if (!Forks.UsesForks(skill.def.id))
            {
                TickMasteryCircle(hero, build, skill, at, radius, power);
                return;
            }

            var side = Forks.Side(skill);
            if (side == ForkSide.A) KnightFxFork.WatchPathArt3(hero);
            bool planted = side == ForkSide.B;
            float now = Time.time;
            bool newSide = circleSide != side;
            for (int i = lingeringCircles.Count - 1; i >= 0; i--)
            {
                var old = lingeringCircles[i];
                if (now < old.until && !old.zone.Done) continue;
                if (!old.zone.Done) old.zone.EndNow();
                lingeringCircles.RemoveAt(i);
            }

            bool called = planted && circleRoll == hero && hero.state != Hero.State.Dodge;
            if (called || !planted) circleRoll = null;
            float every = side == ForkSide.A ? CirclePulseEvery(skill) : 0f;
            if (side == ForkSide.A && !newSide && every < pulseInterval)
                circlePulseAt -= pulseInterval - every;
            bool pulseDue = side == ForkSide.A && (newSide || now >= circlePulseAt);
            pulseInterval = every;

            bool renewed = now >= circleRenewAt;
            bool replaced = newSide || circleLevel != skill.level || circleArea != radius || circlePower != power;
            if (circle == null || circle.Done || called || renewed || replaced)
            {
                bool hadCircle = circle != null && !circle.Done;
                bool firstPlant = planted && (newSide || !hadCircle);
                Vector3 centre = planted && !firstPlant && !called ? circle.At : at;
                if (hadCircle)
                {
                    if (called && Forks.Has("gravecircle.b.twocircles"))
                        lingeringCircles.Add((circle, now + TwoCirclesSeconds));
                    else if (called) circle.EndNow();
                    else circle.EndSilent();
                }
                if (hadCircle && renewed && !called && !replaced) GMAudio.Play("gravecircle.renew", centre);
                if (!pulseDue && (firstPlant || !hadCircle)) GMAudio.Play("gravecircle");

                build.lastSkillId = "gravecircle";
                build.lastSkillDamage = planted ? power * PlantedDamage : power;
                if (called || firstPlant) KnightFxFork.BeginCast3(hero, skill, centre);
                circle = new ZoneFx(centre, radius, 1e6f, build.lastSkillDamage, skill, "gravecircle",
                    BuildData.DomainColour(Domain.Hex), planted ? null : hero.transform, plantedArt: planted);
                if (planted) KnightFxFork.GravePlant3(circle, called || firstPlant);
                circleLevel = skill.level;
                circleSide = side;
                circleArea = radius;
                circlePower = power;
                circleRenewAt = now + CircleRefresh;
            }

            if (planted && Forks.Has("gravecircle.b.hallowed") && InPlantedCircle(at))
                Forks.Guard("hallowed", HallowedGuard, HallowedRefresh);

            if (pulseDue) PulseCircle(hero, skill, at, radius, power, every, forked: true);
        }

        static void TickMasteryCircle(Hero hero, Build build, OwnedSkill skill, Vector3 at, float radius, float power)
        {
            float now = Time.time;
            bool pulseDue = skill.mastery && now >= circlePulseAt;
            bool newTier = circleLevel != skill.level;
            bool renewed = now >= circleRenewAt;
            if (circle == null || circle.Done || newTier || renewed)
            {
                if (newTier) circle?.EndSilent();
                else circle?.EndNow();
                if (circle != null && !newTier && renewed) GMAudio.Play("gravecircle.renew", at);
                if (!pulseDue && (circle == null || newTier)) GMAudio.Play("gravecircle");
                build.lastSkillId = "gravecircle";
                build.lastSkillDamage = power;
                circle = new ZoneFx(at, radius, 1e6f, power, skill, "gravecircle",
                    BuildData.DomainColour(Domain.Hex), hero.transform);
                circleLevel = skill.level;
                circleRenewAt = now + CircleRefresh;
            }

            if (pulseDue) PulseCircle(hero, skill, at, radius, power, CirclePulseEvery(skill), forked: false);
        }

        static void PulseCircle(Hero hero, OwnedSkill skill, Vector3 at, float radius, float power, float every, bool forked)
        {
            circlePulseAt = Time.time + every;
            float pulse = power * PulsePower;
            Fired("gravecircle", pulse);
            bool first = forked && KnightFxFork.BeginCast3(hero, skill, at);
            if (forked) KnightFxFork.GravePulse3(at, (radius + GravePulseRadius) * Stats.Area, first);
            else FxPool.Play("burst_hex", at + Vector3.up * .4f, Quaternion.identity, radius / 1.5f, 1.5f);
            Skills.Area(at, radius + GravePulseRadius, pulse, at, skill, stagger: true,
                knock: Forks.Has("gravecircle.a.throwingpulse") ? ThrowingPulse : PulseThrow,
                curse: Forks.Has("gravecircle.a.longmark") ? LongPulseCurse : PulseCurse);
        }
    }
}
