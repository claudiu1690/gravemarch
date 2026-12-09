using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class ForkCombatLane2
    {
        internal static bool Live(Battle battle, Hero hero, OwnedSkill skill) =>
            battle && Battle.I == battle && !battle.over && hero && Hero.I == hero && !hero.Dead &&
            Battle.Build?.Owned(skill.def.id) == skill && Horde.I;

        internal static Vector3 Turn(Vector3 direction, float yaw) => Quaternion.Euler(0f, yaw, 0f) * direction;

        internal static Vector3 Ground(Vector3 point)
        {
            point.y = Horde.GroundY(point, point.y) + .025f;
            return point;
        }

        // A broad-phase query followed by a horizontal swept circle test. The segment may
        // cross more than one enemy in a frame, including at the end of a flight.
        internal static void Segment(Vector3 start, Vector3 end, float halfWidth, List<Enemy> hits)
        {
            Vector3 step = KnightFx.Flat(end - start);
            float lengthSq = step.sqrMagnitude;
            Horde.I.Query((start + end) * .5f, Mathf.Sqrt(lengthSq) * .5f + halfWidth, hits);
            for (int i = hits.Count - 1; i >= 0; i--)
            {
                var foe = hits[i];
                Vector3 offset = KnightFx.Flat(foe.Pos - start);
                float along = lengthSq > 0f ? Mathf.Clamp01(Vector3.Dot(offset, step) / lengthSq) : 0f;
                float radius = halfWidth + foe.Radius;
                if (!Techniques.Targetable(foe) || (offset - step * along).sqrMagnitude > radius * radius)
                    hits.RemoveAt(i);
            }
        }

        internal static void AttributedHit(Hero hero, Action hit)
        {
            using var impact = FxPool.SuppressKnightImpact();
            hero.AutomaticTechnique(hit);
        }
    }
}
