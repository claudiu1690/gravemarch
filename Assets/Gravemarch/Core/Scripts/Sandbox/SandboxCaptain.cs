#if GM_SANDBOX
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        readonly Queue<(Vector3 position, int size)> pendingCalls = new();
        readonly Enemy[] captainGuardRank = new Enemy[6];
        Enemy sandboxCaptain;
        internal bool SandboxCaptainArrived { get; private set; }
        Vector3 captainArrival, rallyPoint;
        float rallyMoveUntil;
        bool rallyPending, captainSlain;
        int callsQueued;

        internal static bool FieldVisible(Vector3 foot)
        {
            var cam = GM.I ? GM.I.cam : null;
            if (!cam) return false;
            for (int i = 0; i < 2; i++)
            {
                var p = cam.WorldToViewportPoint(foot + Vector3.up * (i == 0 ? .15f : 1.6f));
                if (p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1) return true;
            }
            return false;
        }

        bool CaptainBodyFits(Vector3 p) => Flat(p - centre).sqrMagnitude <= fieldRadius * fieldRadius;

        Vector3 CaptainGround(Vector3 p)
        {
            if (nav.Snap(p, 2f, out var q) && nav.Reached(q) && CaptainBodyFits(q) &&
                Flat(q - Hero.I.transform.position).sqrMagnitude >= 16f) return q;
            return heroStart;
        }

        void ArriveCaptain()
        {
            Vector3 forward = FlatV(Hero.I.transform.position - captainArrival).normalized;
            Vector3 at = CaptainGround(captainArrival);
            sandboxCaptain = horde.Spawn(kCaptain, at, Look(at), false, HpMul(), DmgMul());
            if (!sandboxCaptain) throw new InvalidOperationException("Missing sandbox captain");
            sandboxCaptain.hp = sandboxCaptain.maxHp = 1400f * 4.5f;
            sandboxCaptain.shoutPending = false;
            sandboxCaptain.walkUntil = float.PositiveInfinity;
            rallyPending = false;
            for (int i = 0; i < 2; i++)
            {
                var p = CaptainGround(captainArrival + forward + Vector3.Cross(Vector3.up, forward) * (i == 0 ? 1 : -1));
                var guard = horde.Spawn(kHorde, p, Look(p), false, HpMul(), DmgMul());
                if (!guard) throw new InvalidOperationException("Missing sandbox captain guard");
                guard.xpWorth = 18;
                EnlistCaptainGuard(guard);
            }
            SandboxCaptainArrived = true;
            GameState.ActIndex = 3;
        }

        internal void TickCaptainCalls()
        {
            if (!captainSlain && sandboxCaptain && sandboxCaptain.Alive)
            {
                float hp = Mathf.Clamp01(sandboxCaptain.hp / sandboxCaptain.maxHp);
                GameState.BossName = sandboxCaptain.kind.name; GameState.Boss01 = hp;
                QueueCaptainCalls(sandboxCaptain.Pos, hp, false);
            }
            RaiseCaptainCalls();
        }

        void QueueCaptainCalls(Vector3 position, float hp, bool lethal)
        {
            const int calls = 14, size = 14;
            bool inRange = Flat(position - Hero.I.transform.position).sqrMagnitude <= 225f;
            while (callsQueued < calls &&
                (lethal || (callsQueued == 0 ? inRange : hp <= (calls - callsQueued) / (float)calls + 1e-7)))
            {
                callsQueued++;
                pendingCalls.Enqueue((position, size));
            }
        }

        void RaiseCaptainCalls()
        {
            while (pendingCalls.Count > 0)
            {
                var call = pendingCalls.Peek();
                if (LiveBodies() + call.size > crowdCap) return;
                Vector3 at = !captainSlain && sandboxCaptain ? sandboxCaptain.Pos : call.position;
                if (!RaiseCaptainCall(at, call.size)) return;
                if (!captainSlain && sandboxCaptain)
                {
                    sandboxCaptain.walkUntil = 0f;
                    sandboxCaptain.PlayGesture(sandboxCaptain.moves.spawn);
                    rallyPending = true;
                }
                pendingCalls.Dequeue();
                GameEvents.CaptainCall?.Invoke(at, call.size);
            }
        }

        void EnlistCaptainGuard(Enemy e)
        {
            if (captainSlain || !sandboxCaptain) return;
            for (int i = 0; i < captainGuardRank.Length; i++)
            {
                var previous = captainGuardRank[i];
                if (previous && previous.captainGuardSlot == i + 1)
                {
                    if (previous.Alive && Flat(previous.Pos - sandboxCaptain.Pos).sqrMagnitude <= 64f) continue;
                    previous.captainGuardSlot = 0;
                }
                captainGuardRank[i] = e;
                e.captainGuardSlot = i + 1;
                return;
            }
        }

        // Two ranks of three stand between the nearest threat and their captain.
        // Horde still owns their attacks, reactions, collision and movement.
        internal bool FormGuardRank(Enemy guard, float slow, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (captainSlain || !sandboxCaptain) return false;
            var at = sandboxCaptain.Pos;
            var toHero = Flat(Hero.I.transform.position - at);
            if (toHero.sqrMagnitude < 9f) return false;
            int slot = guard.captainGuardSlot - 1;
            var forward = toHero.normalized;
            float lateral = slot % 3 == 0 ? 0f : slot % 3 == 1 ? -1.4f : 1.4f;
            var post = at + forward * (slot < 3 ? 3.5f : 2f) + Vector3.Cross(Vector3.up, forward) * lateral;
            var toPost = Flat(post - guard.Pos);
            if (!CaptainBodyFits(post) || !nav.IsWalk(post) || !nav.Clear(guard.Pos, post)) return false;
            if (toPost.sqrMagnitude > .25f)
                velocity = Vector3.ClampMagnitude(toPost * 3f, guard.kind.speed * Horde.SpeedMul * slow);
            return true;
        }

        internal Enemy InterceptingGuard(Enemy target, Vector3 from)
        {
            if (captainSlain || target != sandboxCaptain) return null;
            var guard = FindCoveringGuard(target, from);
            return guard;
        }

        Enemy FindCoveringGuard(Enemy target, Vector3 from)
        {
            var attack = Flat(from - target.Pos);
            float range = attack.magnitude;
            if (range < .5f) return null;
            var direction = attack / range;
            Enemy first = null;
            float furthest = 0f;
            for (int i = 0; i < captainGuardRank.Length; i++)
            {
                var g = captainGuardRank[i];
                if (!g || !g.Alive || g.captainGuardSlot != i + 1 || g.inTell || g.state == Enemy.State.Rising) continue;
                var offset = Flat(g.Pos - target.Pos);
                float along = Vector3.Dot(offset, direction);
                if (along <= furthest || along > range || offset.sqrMagnitude > 36f) continue;
                // A soldier in the path can take the blow within one weapon's reach.
                if ((offset - direction * along).sqrMagnitude > 1.5f * 1.5f || !nav.Clear(g.Pos, target.Pos)) continue;
                first = g;
                furthest = along;
            }
            return first;
        }

        // Find room to fall back behind the called wave. Try a shorter step on
        // roads and against the rim, where a full retreat can be obstructed.
        float RallySpeed => sandboxCaptain.kind.speed * Horde.SpeedMul * 1.55f;

        void SetRallyPoint(Vector3 at)
        {
            var hero = Hero.I.transform.position;
            var away = FlatV(at - hero).normalized;
            float best = float.NegativeInfinity;
            rallyMoveUntil = 0f;
            for (int i = 0; i < 12; i++)
            {
                var direction = Quaternion.Euler(0, i * 30f, 0) * away;
                for (float distance = 14f; distance >= 7f; distance -= 7f)
                {
                    var p = at + direction * distance;
                    if (!CaptainBodyFits(p) || !nav.IsWalk(p) || !nav.Reached(p) || !FieldClear(at, p)) continue;
                    float score = Flat(p - hero).magnitude + 3f * Vector3.Dot(away, direction);
                    if (score > best)
                    {
                        best = score;
                        rallyPoint = p;
                        rallyMoveUntil = Time.time + distance / RallySpeed + 1f;
                    }
                    break;
                }
            }
        }

        internal bool HoldingCaptainSummon(Enemy e) => rallyPending && !captainSlain && e == sandboxCaptain &&
            e.moves.spawn != null && e.anim.PlayingOrBlendingOut(Library.AnimClip(e.moves.spawn));

        internal bool RallyMove(Enemy e, float slow, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (captainSlain || e != sandboxCaptain) return false;
            if (rallyPending)
            {
                rallyPending = false;
                SetRallyPoint(e.Pos);
            }
            if (Time.time < rallyMoveUntil)
            {
                var to = Flat(rallyPoint - e.Pos);
                if (to.sqrMagnitude >= 1f)
                {
                    velocity = to.normalized * (RallySpeed * slow);
                    return true;
                }
                rallyMoveUntil = 0f;
            }
            // Once the captain reaches cover, let the front rank meet the hero.
            // A flank, a melee approach or a broken rank returns him to combat.
            var hero = Hero.I.transform.position;
            var approach = Flat(hero - e.Pos);
            if (approach.sqrMagnitude < 36f || approach.sqrMagnitude > 256f ||
                !nav.Clear(e.Pos, hero) || !FindCoveringGuard(e, hero)) return false;
            velocity = approach.normalized * (e.kind.speed * Horde.SpeedMul * slow * .5f);
            return true;
        }

        static Vector3 PackOffset(Vector3 wing, int i)
        {
            if (i == 0) return Vector3.zero;
            if (i == 1) return wing;
            if (i == 2) return -wing;
            var forward = Vector3.Cross(Vector3.up, wing);
            if (i == 3) return forward;
            if (i == 4) return -forward;
            // Additional ranks alternate left and right, clear of the first five bodies.
            int row = (i - 5) / 4 + 1;
            return wing * ((i & 1) == 1 ? row : -row) + forward * ((i - 5) % 4 < 2 ? row : -row);
        }

        internal bool FieldClear(Vector3 a, Vector3 b)
        {
            if (!nav.Clear(a, b)) return false;
            Vector3 delta = Flat(b - a), step = delta.normalized * .001f;
            bool CrossesWalk(float x, float y)
            {
                float hi = Mathf.Max(x, y);
                for (int edge = Mathf.FloorToInt(Mathf.Min(x, y)) + 1; edge < hi; edge++)
                {
                    var p = a + delta * ((edge - x) / (y - x));
                    if (!nav.IsWalk(p - step) || !nav.IsWalk(p + step)) return false;
                }
                return true;
            }
            return CrossesWalk((a.x - nav.origin.x) / NavGrid.Cell, (b.x - nav.origin.x) / NavGrid.Cell) &&
                   CrossesWalk((a.z - nav.origin.z) / NavGrid.Cell, (b.z - nav.origin.z) / NavGrid.Cell);
        }


        bool RaiseCaptainCall(Vector3 at, int count)
        {
            const float radius = 4f;
            var arc = new List<Vector3>(count * 4);
            var hero = Hero.I.transform.position;
            float phase = UnityEngine.Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count * 4; i++)
            {
                float angle = phase + i * (2f * Mathf.PI / (count * 4));
                var dir = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                for (int ring = 0; ring < 3; ring++)
                {
                    var p = at + dir * (radius - .8f * ring);
                    if (!nav.IsWalk(p) || !nav.Reached(p) || !CaptainBodyFits(p) ||
                        Flat(p - hero).sqrMagnitude < 2.75f * 2.75f || !nav.Clear(at, p)) continue;
                    p.y = nav.Height(p, at.y);
                    arc.Add(p);
                    break;
                }
            }
            if (arc.Count == 0) return false;
            int guardStride = Mathf.Max(1, count / captainGuardRank.Length);
            for (int i = 0; i < count; i++)
            {
                var e = RiseAt(kHorde, arc[i * arc.Count / count]);
                if (!e) throw new InvalidOperationException("Missing sandbox captain summon");
                e.xpWorth = 18;
                if (i % guardStride == 0) EnlistCaptainGuard(e);
            }
            return true;
        }

        void SandboxEnemyDied(Enemy e)
        {
            SandboxHordeDeath(e);
            if (captainSlain || e != sandboxCaptain) return;
            captainSlain = true;
            QueueCaptainCalls(e.Pos, 0f, true);
            GameState.BossName = null;
            GameState.Boss01 = -1;
        }
    }
}
#endif
