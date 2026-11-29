// Owner: Knight lane.
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Hero
    {
        internal OwnedSkill queuedTechnique;
        float nextTechnique, scanTechnique, afterRoll;
        Techniques.Take techniqueTake;
        Vector3 leapStart, leapEnd;
        internal bool ScanTechniqueDue => Time.time >= scanTechnique;
        internal bool CanQueueTechnique =>
#if GM_SANDBOX
            sandboxRequest == null &&
#endif
            Time.time >= nextTechnique && Time.time >= afterRoll && state != State.Dodge && !Stepping && !Dead;
        internal void ScannedTechniques() => scanTechnique = Time.time + .10f;
        bool TechniqueCast => state == State.Cast && techniqueTake != null && castSkill != null && Techniques.Owns(castSkill.def.id);
        internal float TechniqueClipTime => anim.Time;
        internal string TechniqueClipKey => curClip.key;
        internal float PreviousTechniqueHit { get; private set; } = float.NegativeInfinity;
        internal void TechniqueLanded()
        {
            PreviousTechniqueHit = Time.time;
            nextTechnique = Time.time + 1.2f;
        }

        bool TryStartTechnique()
        {
            var s = queuedTechnique;
            if (s == null) return false;
            bool audition = false;
#if GM_SANDBOX
            audition = s == sandboxRequest;
#endif
            if ((!audition && Time.time < nextTechnique) || Time.time < afterRoll || state == State.Dodge) return false;
            queuedTechnique = null;
#if GM_SANDBOX
            sandboxRequest = null;
            reportedWait = null;
#endif
            if (!Horde.I) { SandboxCastTrace.Skip(s.def.id, "No foes available"); return false; }
            bool auto = AutomaticSkillTick;
            AutomaticSkillTick = true;
            try
            {
                if (TryCastTechnique(s, audition)) return true;
                if (audition || Battle.Build == null) return false;
                // Targets can change between the scan and this animation window.
                Techniques.Scan(this, except: s);
                while ((s = Techniques.OldestReady()) != null)
                    if (TryCastTechnique(s, false)) return true;
                return false;
            }
            finally { AutomaticSkillTick = auto; }
        }

        bool TryCastTechnique(OwnedSkill s, bool audition)
        {
            Techniques.LeaveQueue(s);
            if (!Techniques.IsEquipped(s)) { SandboxCastTrace.Skip(s.def.id, "Skill no longer held"); return false; }
            if (!audition && s.cd > 0) { SandboxCastTrace.Skip(s.def.id, "On cooldown"); return false; }
            if (!Techniques.TryTake(s, out var take) || !Techniques.Aim(this, s, out var dir, out var destination, casting: true))
                return false;
            bool great = Weapons.Current == WeaponType.Greatsword;
            leapStart = transform.position; leapEnd = destination;
            aim = castAim = dir; castSkill = s; castOpenHand = false;
            techniqueTake = take;
            var rule = Techniques.For(s);
            techniqueHoldUntil = 0;
            float delay = rule.plant > 0 ? rule.plant * .8f : s.def.id == "headsmansleap" ? rule.leap.travel : Mathf.Min(.48f, take.Contact(great) - take.from);
            StartAttack(State.Cast, take.key, delay, contact: take.Contact(great), from: take.from);
            s.cd = s.lastCdTotal = SkillTracks.Every(s);
            nextTechnique = Time.time + 1.2f;
            if (s.def.id == "headsmansleap")
            {
                Techniques.Sound(s.def.id, leapStart, "swing");
                bool hasTrail = Library.Fx("t_leap_dash");
                FxPool.Play(hasTrail ? "t_leap_dash" : "dash", leapStart + Vector3.up, Quaternion.LookRotation(dir),
                    1f, .5f, hasTrail ? default : BuildData.DomainColour(Domain.Hex));
            }
            AutoPilotStep8Knight.CastStarted(this, s);
            return true;
        }

        void RefundTechnique(string reason)
        {
#if GM_SANDBOX
            if (queuedTechnique != null) SandboxCastTrace.Skip(queuedTechnique.def.id, "Interrupted by " + reason);
            sandboxRequest = null;
            reportedWait = null;
#endif
            if (TechniqueCast && !fired)
            {
                castSkill.cd = 0;
                nextTechnique = 0f;
                SandboxCastTrace.Skip(castSkill.def.id, "Interrupted by " + reason);
                AutoPilotStep8Knight.Refunded(this, castSkill, reason);
            }
            techniqueTake = null; queuedTechnique = null;
        }

        // The body stays hittable throughout. NavGrid handles static ground; the
        // capsule sweep also catches closed rune walls installed after the grid bake.
        internal bool LeapTarget(List<Enemy> near, Techniques.Rule rule, out Vector3 landing)
        {
            var from = transform.position;
            var direction = Flat(intent.move, transform.forward);
            landing = from;
            int best = rule.need - 1;
            float nearSq = rule.leap.minimum * rule.leap.minimum, farSq = rule.trigger * rule.trigger;
            float facing = Mathf.Cos(rule.leap.halfAngle * Mathf.Deg2Rad);
            var grid = Battle.I.nav;
            if (grid == null) return false;
            leapCrowd.Clear();
            foreach (var e in near)
            {
                var d = e.Pos - from; d.y = 0;
                if (e.Alive && e.state != Enemy.State.Wander && e.state != Enemy.State.Rising && d.sqrMagnitude >= nearSq &&
                    d.sqrMagnitude <= farSq && Vector3.Dot(direction, d.normalized) >= facing) leapCrowd.Add(e.Pos);
            }
            foreach (var centre in leapCrowd)
            {
                Vector3 sum = Vector3.zero; int n = 0;
                foreach (var other in leapCrowd)
                    if ((other - centre).sqrMagnitude <= rule.reach * rule.reach) { sum += other; n++; }
                if (n <= best) continue;
                var point = sum / n;
                if (grid.IsWalk(point)) point.y = grid.Height(point, from.y);
                else if (!grid.Snap(point, 1f, out point)) continue;
                var delta = point - from; delta.y = 0;
                if (delta.sqrMagnitude < nearSq || delta.sqrMagnitude > farSq || Vector3.Dot(direction, delta.normalized) < facing ||
                    !LeapClear(from, point, grid)) continue;
                best = n; landing = point;
            }
            return best >= rule.need;
        }
        readonly List<Vector3> leapCrowd = new();

        bool LeapClear(Vector3 from, Vector3 to, NavGrid grid)
        {
            Vector3 offset = to - RingCentre; offset.y = 0;
            if (RingActive && offset.magnitude > RingRadius - cc.radius) return false;
            if (!grid.IsWalk(to) || !grid.Clear(from, to)) return false;
            Vector3 delta = to - from;
            if (Physics.CapsuleCast(from + Vector3.up * .65f, from + Vector3.up * 1.6f,
                cc.radius, delta.normalized, delta.magnitude, Horde.GroundMask, QueryTriggerInteraction.Ignore)) return false;
            if (!Battle.I.march) return true;
            var route = Battle.I.route;
            for (int i = 0, steps = Mathf.CeilToInt(delta.magnitude / .5f); i <= steps; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)Mathf.Max(1, steps));
                bool onRoad = false;
                for (int j = 1; j < route.Length && !onRoad; j++)
                {
                    var a = route[j-1]; var ab = route[j] - a; ab.y = 0;
                    var ap = p - a; ap.y = 0;
                    var lateral = ap - ab * Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
                    onRoad = lateral.magnitude <= 5.5f - cc.radius;
                }
                if (!onRoad) return false;
            }
            return true;
        }

        bool AdvanceLeap(bool contact)
        {
            var grid = Battle.I.nav;
            if (grid == null || !LeapClear(transform.position, leapEnd, grid))
            {
                RefundTechnique("ground");
                ToFree(.1f);
                return false;
            }
            float k = contact ? 1f : Mathf.Clamp01((Time.time - atkStart) / Techniques.For(castSkill).leap.travel);
            var p = Vector3.Lerp(leapStart, leapEnd, Mathf.SmoothStep(0, 1, k));
            p.y = grid.Height(p, transform.position.y);
            cc.enabled = false; transform.position = p; cc.enabled = true; yVel = 0;
            return true;
        }

        bool PlantingCast => castSkill != null && Techniques.Owns(castSkill.def.id) && Techniques.For(castSkill).plant > 0;
        bool TechniquePlanted => TechniqueCast && PlantingCast && stateT < Techniques.For(castSkill).plant;
        bool HoldTechniquePose => TechniqueCast && (TechniquePlanted || fired && Time.time < techniqueHoldUntil);
        float techniqueHoldUntil;
        internal void HoldTechnique(float seconds) => techniqueHoldUntil = Time.time + seconds;
        internal Techniques.Take CurrentTake => techniqueTake;
        internal float TechniqueSpeedAfter => postSpeed;
        internal float TechniqueFrameStep => Time.deltaTime * preSpeed;

        void FollowFlurry()
        {
            if (!TechniqueCast || !fired || techniqueTake.then == null) return;
            var clip = Library.AnimClip(techniqueTake.then);
            if (anim.Current != clip) anim.Play(clip, .06f, 1f, Mathf.Max(0, techniqueTake.thenHit - Techniques.For(castSkill).flurry.interval));
        }

        internal void AutomaticTechnique(System.Action work)
        {
            bool save = AutomaticSkillTick;
            AutomaticSkillTick = true;
            try { work(); }
            finally { AutomaticSkillTick = save; }
        }

        internal void GateStance() { stanceOf = null; ApplyStance(); }
        internal void GateSpinTick(float dt) => TickBodySpin(dt);
    }
}
