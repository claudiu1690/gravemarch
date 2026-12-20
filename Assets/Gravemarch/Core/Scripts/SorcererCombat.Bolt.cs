using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    public partial class SorcererCombat
    {
        int boltCasts;
        ForkSide boltPathFlashPending;
        bool NextBoltHeavy => boltCasts == 2;

        internal static float BoltBurstRadius(OwnedSkill skill, bool grave)
        {
            if (!grave) return 2.2f * Stats.Area;
            float radius = skill.side.Contains("bolt.b.deep") ? 4.5f : 3f;
            if (skill.side.Contains("bolt.b.march")) radius *= 1f + .1f * Up(skill, SkillTracks.Count);
            return radius * Stats.Area;
        }

        float BoltAnimationRate => (NextBoltHeavy ? .7f : 1f) / .83f;

        // 13 Dec owner: "Keep full bolt range": bolts pick foes anywhere within the bolt's own range, not the Knight's reach.
        List<Enemy> BoltCandidates(float range)
        {
            var foes = new List<Enemy>();
            Horde.I.Query(Origin, range, foes);
            return foes.OrderBy(e => Horizontal(e.Pos - Origin).sqrMagnitude).ToList();
        }

        int ReleaseBoltClock(OwnedSkill skill)
        {
            bool heavy = NextBoltHeavy;
            float gap = boltCasts == 0 ? .7f : heavy ? 1.4f : .9f;
            int step = boltCasts + 1;
            boltCasts = step % 3;
            float every = SorcererSkills.Every(skill).Value;
            // The cooldown leads into the next release, including that clip's windup.
            var clip = Library.Clip("k_c_bolt");
            float windup = clip == null ? 0f : clip.hit / BoltAnimationRate;
            skill.lastCdTotal = every * gap;
            skill.cd = Mathf.Max(0, skill.lastCdTotal - windup);
            return step;
        }

        void CastBolt(OwnedSkill skill, Vector3 aim, int step, Enemy aimedFoe)
        {
            bool heavy = step == 3;
            if (aim.sqrMagnitude < .001f) aim = Forward;
            Setups.NoteCast();   // A3: the second stroke's share of casts (ledger)
            var side = Forks.Side(skill);
            bool grave = heavy && side == ForkSide.B;
            bool split = side == ForkSide.A;
            if (Forks.FirstCast(skill))
            {
                boltPathFlashPending = side;
                Forks.FirstCastLight(Caster, skill);
            }
            else if (side == ForkSide.None) boltPathFlashPending = ForkSide.None;
            Forks.SideSound(skill, Head);

            bool storm = SorcererSkills.Volley(skill);
            int count = SorcererSkills.BoltCount(skill, step);
            float fraction = SorcererSkills.BoltPower(skill, step);
            var cast = new BoltCast(skill, RuneBook.Socketed(0) ?? RuneBook.Socketed(1))
            {
                SplitDepth = split ? skill.side.Contains("bolt.a.second") ? 2 : 1 : 0,
                SplitPierce = skill.side.Contains("bolt.a.keen") ? 2 : 1,
                SplitPower = skill.side.Contains("bolt.a.heavy") ? 1f : .6f,
                Drag = grave && skill.side.Contains("bolt.b.drag"),
                Range = grave ? skill.side.Contains("bolt.b.road") ? 18f : 12f : 14f,
                BurstRadius = heavy ? BoltBurstRadius(skill, grave) : 0f,
                BurstPower = grave ? 1.6f : .8f
            };
            Vector3 launch = Head;
            var targets = BoltCandidates(cast.Range).Where(e => e && e.Alive).ToList();
            if (aimedFoe && targets.Remove(aimedFoe)) targets.Insert(0, aimedFoe);
            cast.Targets = new HashSet<int>(targets.Select(e => e.serial));
            float volleySide = Random.value < .5f ? -1f : 1f;
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * .5f) * (storm ? 25f : 14f);
                int pierce = grave ? int.MaxValue : heavy ? 1 : SorcererSkills.BoltHits(skill);
                var target = targets.Count == 0 ? null : targets[i % targets.Count];
                float bend = storm && angle != 0 ? Mathf.Sign(angle) : volleySide;
                StartCoroutine(BoltProjectile(cast, launch, Yaw(aim, angle), fraction, pierce,
                    heavy, grave, target: target, bend: bend, storm: storm));
                volleySide = -volleySide;
            }
        }

        static bool InBoltCone(Enemy foe, Vector3 from, Vector3 heading, float angle) =>
            Vector3.Angle(Horizontal(heading), Horizontal(foe.Pos - from)) <= angle;

        static Enemy NextBoltTarget(Vector3 from, Vector3 heading, HashSet<int> hit, HashSet<int> allowed) =>
            Nearby(from, 6f).FirstOrDefault(e => !hit.Contains(e.serial) && (allowed == null || allowed.Contains(e.serial)) && InBoltCone(e, from, heading, 75f));

        // Parabolic bow, measured at the midpoint. Integrating its analytic tangent
        // keeps the configured speed in metres along the path.
        static Vector3 BowPoint(Vector3 from, Vector3 to, Vector3 offset, float phase) =>
            Vector3.LerpUnclamped(from, to, phase) + offset * (4f * phase * (1f - phase));

        static float LobHeight(float phase, float apex, float apexAt)
        {
            float edge = phase < apexAt ? phase / apexAt : (1f - phase) / (1f - apexAt);
            return apex * Mathf.SmoothStep(0f, 1f, edge);
        }

        static Vector3 LimitBoltBow(float distance, Vector3 offset, float ratio)
        {
            if (distance < .05f) return Vector3.zero;
            offset *= Mathf.Min(1f, distance / 8f);
            // The arc length of x=t*d, y=4*t*(1-t)*h is monotonic in h/d.
            float low = 0f, high = 1f;
            for (int i = 0; i < 10; i++)
            {
                float mid = (low + high) * .5f;
                float k = 4f * offset.magnitude * mid / distance;
                float length = k < .001f ? 1f :
                    .5f * (Mathf.Sqrt(1f + k * k) + Mathf.Log(k + Mathf.Sqrt(1f + k * k)) / k);
                if (length <= ratio) low = mid;
                else high = mid;
            }
            return offset * low;
        }

        sealed class BoltCast
        {
            internal readonly OwnedSkill Skill;
            internal readonly DomainRune Rune;
            internal readonly int ParticleLimit;
            internal int SplitDepth, SplitPierce;
            internal float SplitPower, Range, BurstRadius, BurstPower;
            internal bool Drag, BurstImpact;
            internal HashSet<int> Targets;
            /// A2 seam: the heavy (third) cast already told the setups it landed (one bone per cast, A4).
            internal bool HeavyHitHeard;
            /// A3 (Hex setup): this cast already called its second burst (one per cast, Bolt Storm volleys included).
            internal bool StrokeCalled;

            internal GameObject PlayLayer(string key, Vector3 position, Vector3 aim, bool first = false,
                float life = 0f, Transform parent = null, float multiplier = 1f, float density = 1f) =>
                PlayPath(key, position, aim, first, life, parent, multiplier, density,
                    boltLimit: ParticleLimit, boltRune: Rune);

            internal BoltCast(OwnedSkill skill, DomainRune rune)
            {
                Skill = skill;
                Rune = rune;
                // The separate finisher stamp prefab contains two systems capped at four each.
                ParticleLimit = (Forks.Side(skill) == ForkSide.None ? 300 : 450) - 8;
            }
        }

        /// A2 seam (Setups.HeavyCastHit): the first hit of a heavy cast, bolt or burst, once per cast.
        void HearHeavyHit(BoltCast cast, Enemy foe)
        {
            if (cast.HeavyHitHeard) return;
            cast.HeavyHitHeard = true;
            Setups.HeavyCastHit(Caster, foe);
        }

        // stroke-begin (GMSetupsAudit.StrokeGuards scans this block: it never re-enters a cast)
        /// A3 (Hex setup): a depth-0 Staff Bolt hit was critical. SecondStrokeDelay later a burst of SorcererStrokeRadius
        /// metres goes off where it struck (the place, not the foe), SorcererStrokeShare of the bolt's damage. One per cast;
        /// its own crits call nothing (Skills.SecondStroke). Domain 3 rules, life steal, First Blow and kills fire as for
        /// any bolt hit.
        void CallBoltStroke(BoltCast cast, Vector3 at, Vector3 aim, float fraction)
        {
            if (cast.StrokeCalled || !Setups.ClaimBoltStroke()) return;
            cast.StrokeCalled = true;
            var battle = Battle.I;
            var hero = Caster;
            var skill = cast.Skill;
            var setup = Setups.ThisBattle;
            float power = fraction * Setups.SorcererStrokeShare;
            Battle.After(Setups.SecondStrokeDelay, () =>
            {
                if (!Setups.StrokeLive(battle, hero, setup)) return;
                int foes = 0;
                Skills.SecondStroke = true;
                try
                {
                    foreach (var foe in Nearby(at, Setups.SorcererStrokeRadius))
                    {
                        Strike(skill, foe, at, power);
                        foes++;
                    }
                }
                finally { Skills.SecondStroke = false; }
                Setups.StrokeLanded(setup, at, aim, Setups.SorcererStrokeRadius, 360f, foes, sorcerer: true);
            });
        }
        // stroke-end

        bool TakeBoltPathFlash(ForkSide side)
        {
            if (boltPathFlashPending != side) return false;
            boltPathFlashPending = ForkSide.None;
            return true;
        }

#if GM_SANDBOX
        protected event System.Action<string> BoltFlightMeasured;

        protected IEnumerator BoltColourSample(OwnedSkill skill, Vector3 position, Vector3 aim, DomainRune rune) =>
            BoltProjectile(new BoltCast(skill, rune) { Range = 14f }, position, aim, .01f, 8);
#endif

        IEnumerator BoltProjectile(BoltCast cast, Vector3 pos, Vector3 aim, float fraction, int pierce,
            bool heavy = false, bool grave = false, int depth = 0, Enemy target = null, float bend = 1f,
            bool storm = false, HashSet<int> ancestors = null)
        {
            var skill = cast.Skill;
            var allowed = depth == 0 ? cast.Targets : null;
            var start = pos;
            float range = depth > 0 ? 10f : cast.Range;
            float maximumBend = depth > 0 ? 1.15f : storm || heavy ? 1.12f : 1.09f;
            float pathRange = range;
            float speed = grave ? 7f : heavy && !storm ? 18f : 22f;
            float turn = grave ? 90f : depth > 0 ? 720f : heavy && !storm ? 360f : 540f;
            float size = heavy ? 1.6f : 1f;
            bool firstGrave = grave && TakeBoltPathFlash(ForkSide.B);
            string body = grave ? "bolt.b.orb" : depth > 0 ? "bolt.a.dart" : "bolt.comet";
            var visual = cast.PlayLayer(body, pos, aim, multiplier: grave || !heavy ? 1f : 1.3f);
            if (grave && visual) cast.PlayLayer("bolt.b.halo", pos, aim, parent: visual.transform);
            var tail = grave || depth == 0
                ? cast.PlayLayer(grave ? "bolt.b.rain" : "bolt.comet.trail", pos, aim)
                : null;
            var hit = new HashSet<int>();
            var excluded = ancestors == null ? new HashSet<int>() : new HashSet<int>(ancestors);
            var dragged = cast.Drag ? new List<(Enemy foe, int life, Vector3 start)>() : null;
            var contacts = new List<(Enemy foe, float distance)>();
            bool canSplit = depth < cast.SplitDepth;
            var heading = aim.normalized;
            var legStart = pos;
            int targetLife = target ? target.serial : -1;
            Vector3 targetPoint = target ? target.Pos + Vector3.up : pos + heading * range;
            Vector3 bow = Vector3.zero;
            float phase = 0;
            float travelled = 0;
            float apex = skill.side.Contains("bolt.b.road") ? 4.5f : 3.5f;
            float launchLift = pos.y - GroundAt(pos).y;
            float graveDistanceScale = grave && skill.side.Contains("bolt.b.road") ? 1.5f : 1f;
            float graveFlight = target ? Mathf.Min(range, Horizontal(target.Pos - pos).magnitude * graveDistanceScale) : range;
            float sway = bend * Random.Range(0f, .5f);
            if (grave)
            {
                pos = GroundAt(pos);
                if (target && Horizontal(target.Pos - pos).sqrMagnitude > .0001f)
                    heading = Horizontal(target.Pos - pos).normalized;
            }
            Vector3 groundLeg = pos;
            float groundLegAt = 0f;
#if GM_SANDBOX
            float measuredSide = 0f, measuredLift = 0f;
            bool reportedFlight = false;
            float flightSampleAt = (grave ? graveFlight : target ? (targetPoint - pos).magnitude : range) * .40f;
#endif
            SetLeg(targetPoint, true);
            try
            {
                while (travelled < pathRange && hit.Count < pierce)
                {
                    yield return null;
                    if (!Caster || Caster.Dead || !battle || battle.over) yield break;
                    float step = Mathf.Min(speed * Time.deltaTime, pathRange - travelled);
                    if (step <= 0f) continue;
                    if (targetLife >= 0 && (!Valid(target) || target.serial != targetLife))
                    {
                        target = NextBoltTarget(pos, heading, excluded, allowed);
                        targetLife = target ? target.serial : -1;
                        if (!grave) SetLeg(target ? target.Pos + Vector3.up : pos + heading * range, false);
                        else if (target)
                        {
                            groundLeg = pos;
                            groundLegAt = travelled;
                            graveFlight = Mathf.Min(range, travelled + Horizontal(target.Pos - pos).magnitude * graveDistanceScale);
                        }
                    }
                    if (Valid(target))
                    {
                        targetPoint = target.Pos + Vector3.up;
                        if (grave) targetPoint += Horizontal(targetPoint - groundLeg) * (graveDistanceScale - 1f);
                    }

                    var destination = targetPoint - pos;
                    if (grave) destination = Horizontal(destination);
                    if (grave && !target) destination = heading;
                    if (grave)
                    {
                        step = Mathf.Min(step, Mathf.Max(0f, graveFlight - travelled));
                        if (step <= 0f) break;
                        if (target)
                        {
                            float length = Mathf.Max(.01f, graveFlight - groundLegAt);
                            float t = Mathf.Clamp01((travelled + step - groundLegAt) / length);
                            var chord = Horizontal(targetPoint - groundLeg);
                            var side = Vector3.Cross(Vector3.up, chord.normalized) * (sway * Mathf.Min(1f, length / 8f));
                            destination = Horizontal(BowPoint(groundLeg, GroundAt(targetPoint), side, t) - pos);
                        }
                    }
                    else if (target && bow != Vector3.zero)
                    {
                        var chord = targetPoint - legStart;
                        var tangent = chord + bow * (4f * (1f - 2f * phase));
                        phase = Mathf.Min(1f, phase + step / Mathf.Max(.01f, tangent.magnitude));
                        var guide = BowPoint(legStart, targetPoint, bow, phase);
                        destination = guide - pos;
                    }
                    else if (!target) destination = heading;
                    if (destination.sqrMagnitude > .000001f)
                        heading = Vector3.RotateTowards(heading, destination.normalized,
                            turn * Mathf.Deg2Rad * Time.deltaTime, 0f);
                    var flat = Horizontal(heading);
                    float horizontalStep = step * flat.magnitude;
                    float open = ClearBoltDistance(pos, flat.normalized, horizontalStep);
                    float advance = horizontalStep > .0001f ? step * open / horizontalStep : step;
                    var end = pos + heading * advance;
                    bool landing = grave && target && Horizontal(targetPoint - pos).magnitude <= step &&
                        ClearBoltDistance(pos, Horizontal(targetPoint - pos).normalized, Horizontal(targetPoint - pos).magnitude)
                            >= Horizontal(targetPoint - pos).magnitude;
                    if (landing) end = GroundAt(targetPoint);
                    if (grave) end = GroundAt(end);
                    contacts.Clear();
                    flat = Horizontal(end - pos);
                    float width = grave ? .9f : .18f;
                    foreach (var foe in Nearby((pos + end) * .5f, flat.magnitude * .5f + width + 2f))
                    {
                        if (excluded.Contains(foe.serial) || allowed != null && !allowed.Contains(foe.serial)) continue;
                        var offset = Horizontal(foe.Pos - pos);
                        float along = flat.sqrMagnitude < .000001f ? 0f : Mathf.Clamp01(Vector3.Dot(offset, flat) / flat.sqrMagnitude);
                        if ((offset - flat * along).sqrMagnitude > Mathf.Pow(foe.Radius + width, 2)) continue;
                        if (open < horizontalStep && Vector3.Dot(offset - flat, flat) > 0f) continue;
                        contacts.Add((foe, along));
                    }
                    contacts.Sort((a, b) => a.distance.CompareTo(b.distance));
                    bool seekAgain = false;
                    foreach (var (foe, along) in contacts)
                    {
                        if (!Valid(foe) || !excluded.Add(foe.serial)) continue;
                        hit.Add(foe.serial);
                        var point = foe.Pos + Vector3.up;
                        SorcererTarget?.Invoke(skill.def.id, point);
                        Skills.LastCrit = false;
                        var struckAt = foe.Pos;
                        bool killed = Strike(skill, foe, start, fraction, directContact: depth == 0);
                        if (heavy) HearHeavyHit(cast, foe);
                        if (depth == 0 && Skills.LastCrit) CallBoltStroke(cast, struckAt, heading, fraction);   // A3: Hex second stroke
                        BoltHit(cast, point, heading, hit.Count, size, depth > 0);
                        if (killed && canSplit)
                        {
                            SplitBolt(cast, point, heading, fraction, depth, excluded);
                            canSplit = false;
                        }
                        if (dragged != null && !killed && !foe.kind.boss && !foe.Immovable && foe != battle.lord)
                            dragged.Add((foe, foe.serial, foe.Pos));
                        if (grave) continue;
                        end = Vector3.Lerp(pos, end, along);
                        seekAgain = hit.Count < pierce;
                        break;
                    }
                    if (dragged != null)
                    {
                        foreach (var (foe, life, seat) in dragged)
                        {
                            if (!Valid(foe) || foe.serial != life) continue;
                            var targetSeat = seat + Vector3.ClampMagnitude(Horizontal(end - seat), 4f);
                            var pull = Vector3.ClampMagnitude(Abilities.PullToward(foe.Pos, targetSeat, 0f, 1f), step);
                            foe.transform.position += pull.normalized * ClearBoltDistance(foe.Pos, pull.normalized, pull.magnitude);
                        }
                    }
                    pos = end;
                    travelled += advance;
                    float flightPhase = landing ? 1f : Mathf.Clamp01(travelled / Mathf.Max(.01f, graveFlight));
                    float lob = grave ? LobHeight(flightPhase, apex, .55f) : 0f;
                    var flightPoint = grave ? pos + Vector3.up * (launchLift * (1f - flightPhase) + lob) : pos;
#if GM_SANDBOX
                    if (BoltFlightMeasured != null)
                    {
                        var from = grave ? groundLeg : legStart;
                        var chord = Horizontal(targetPoint - from);
                        var offset = Horizontal(pos - from);
                        float along = chord.sqrMagnitude > .0001f ? Vector3.Dot(offset, chord) / chord.sqrMagnitude : 0f;
                        float sideOffset = (offset - chord * along).magnitude;
                        if (sideOffset > Mathf.Abs(measuredSide))
                            measuredSide = sideOffset * Mathf.Sign(Vector3.Cross(chord, offset).y);
                        measuredLift = Mathf.Max(measuredLift, grave ? lob : pos.y - Mathf.LerpUnclamped(from.y, targetPoint.y, along));
                    }
#endif
                    if (seekAgain)
                    {
                        target = NextBoltTarget(pos, heading, excluded, allowed);
                        targetLife = target ? target.serial : -1;
                        SetLeg(target ? target.Pos + Vector3.up : pos + heading * range, false);
                    }
                    if (visual) visual.transform.SetPositionAndRotation(flightPoint, Face(heading));
                    if (tail) tail.transform.SetPositionAndRotation(flightPoint, Face(heading));
#if GM_SANDBOX
                    if (!reportedFlight && visual && travelled >= flightSampleAt && !landing && hit.Count < pierce)
                    {
                        reportedFlight = true;
                        Signal(body + ".midflight", visual);
                    }
#endif
                    if (landing || open < horizontalStep) break;
                }
                if (heavy && !cast.BurstImpact && (grave || hit.Count > 0))
                {
                    GMAudio.Play("bolt.burst", pos);
                    float visualScale = cast.BurstRadius / (grave ? 3f : 2.2f);
                    if (grave)
                    {
                        cast.PlayLayer("bolt.b.end", pos, heading, firstGrave, .10f, multiplier: visualScale);
                        cast.PlayLayer("bolt.b.spray", pos, Vector3.forward, firstGrave, .6f, multiplier: visualScale);
                        cast.PlayLayer("bolt.b.cloud", pos, Vector3.forward, firstGrave, .8f, multiplier: visualScale);
                    }
                    else Play("bolt.burst", pos, heading, .25f, multiplier: visualScale, head: cast.Rune);
                    foreach (var other in Nearby(pos, cast.BurstRadius))
                    {
                        if (!grave && allowed != null && !allowed.Contains(other.serial)) continue;
                        bool burstKilled = Strike(skill, other, pos, cast.BurstPower);
                        HearHeavyHit(cast, other);
                        if (!burstKilled || !canSplit) continue;
                        excluded.Add(other.serial);
                        SplitBolt(cast, other.Pos + Vector3.up, heading, fraction, depth, excluded);
                        canSplit = false;
                    }
                    SpellImpact(skill, pos, level: 2);
                    cast.BurstImpact = true;
                }
            }
            finally
            {
#if GM_SANDBOX
                BoltFlightMeasured?.Invoke(System.FormattableString.Invariant(
                    $"body={body} split_depth={depth} heavy={heavy} lateral_offset_m={measuredSide:F3} lift_m={measuredLift:F3} travel_m={travelled:F3}"));
#endif
                LeavePathTrail(tail);
                if (depth > 0 && visual)
                {
                    LeavePathTrail(visual, .35f);
                    if (isActiveAndEnabled) StartCoroutine(LingerSplinterStreak(visual, cast.Rune));
                }
                else if (visual) Destroy(visual);
            }

            void SetLeg(Vector3 to, bool launch)
            {
                legStart = pos;
                targetPoint = to;
                phase = 0;
                var chord = to - pos;
                float legLength = chord.magnitude;
                var sideAxis = Vector3.Cross(Vector3.up, Horizontal(chord).normalized);
                float sideOffset = depth > 0 ? Random.Range(1f, 1.8f) : storm ? Random.Range(.8f, 1.5f) :
                    heavy ? Random.Range(1f, 1.5f) : Random.Range(.6f, 1.2f);
                float lift = storm ? Random.Range(.2f, .6f) : heavy ? Random.Range(.4f, .8f) : Random.Range(.2f, .5f);
                bow = grave || !target ? Vector3.zero : LimitBoltBow(legLength, sideAxis * (bend * sideOffset) +
                    Vector3.up * lift, maximumBend);
                for (int i = 1; i <= 8 && bow != Vector3.zero; i++)
                {
                    var from = BowPoint(pos, to, bow, (i - 1) / 8f);
                    var segment = Horizontal(BowPoint(pos, to, bow, i / 8f) - from);
                    if (ClearBoltDistance(from, segment.normalized, segment.magnitude) < segment.magnitude)
                        bow = Vector3.zero;
                }
                if (!launch || !target || grave) return;
                if (bow != Vector3.zero)
                    pathRange = Mathf.Clamp(legLength * maximumBend, range, range * maximumBend);
                if (depth == 0 || legLength < 2f || bow == Vector3.zero)
                    heading = (chord + bow * 4f).normalized;
            }
        }

        static IEnumerator LingerSplinterStreak(GameObject body, DomainRune rune)
        {
            var trail = body.GetComponent<TrailRenderer>();
            if (!trail || trail.positionCount < 2) yield break;
            var line = body.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = trail.sharedMaterial;
            var endColor = new Color(.16f, .78f, .65f);
            if (rune != null)
            {
                var block = new MaterialPropertyBlock();
                trail.GetPropertyBlock(block, 0);
                line.SetPropertyBlock(block, 0);
                endColor = Color.white * endColor.maxColorComponent;
            }
            var path = new Vector3[trail.positionCount];
            int points = trail.GetPositions(path);
            line.positionCount = points;
            for (int i = 0; i < points; i++) line.SetPosition(i, path[i]);
            line.widthCurve = trail.widthCurve;
            trail.enabled = false;
            for (float time = 0; time < .35f && line; time += Time.deltaTime)
            {
                line.startColor = Color.clear;
                endColor.a = 1f - time / .35f;
                line.endColor = endColor;
                yield return null;
            }
        }

        static void BoltHit(BoltCast cast, Vector3 point, Vector3 aim, int hit, float size, bool splinter)
        {
            GMAudio.Play("bolt.hit", point);
            cast.PlayLayer("bolt.hit", point, aim, life: .09f, multiplier: splinter ? .65f : size);
            float density = splinter || hit > 2 ? .33f : 1f;
            cast.PlayLayer("bolt.contact", point, aim, life: .32f, multiplier: size, density: density);
            if (!splinter && hit <= 2) cast.PlayLayer("bolt.cloud", point, aim, life: .8f, multiplier: size);
        }

        void SplitBolt(BoltCast cast, Vector3 point, Vector3 aim, float fraction, int depth, HashSet<int> hit)
        {
            var at = GroundAt(point) + Vector3.up * .23f;
            bool first = TakeBoltPathFlash(ForkSide.A);
            float scale = depth == 0 ? 1f : .75f;
            cast.PlayLayer("bolt.a.split", at, aim, first, .09f, multiplier: scale);
            cast.PlayLayer("bolt.a.spray", at, aim, first, .4f, multiplier: scale,
                density: depth == 0 ? 1f : .4f);
            if (depth == 0) cast.PlayLayer("bolt.a.cloud", at, aim, first, .45f, multiplier: scale);
            float power = fraction * (depth == 0 ? cast.SplitPower : .6f);
            var targets = Nearby(point, 10f).Where(e => !hit.Contains(e.serial)).Take(3)
                .OrderBy(e => Vector3.SignedAngle(Horizontal(aim), Horizontal(e.Pos - point), Vector3.up)).ToArray();
            int firstFan = targets.Length == 1 ? 1 : 0;
            for (int i = 0; i < 3; i++)
            {
                int slot = targets.Length == 2 && i == 2 ? 1 : i - firstFan;
                var target = targets.Length == 2 && i == 1 || slot < 0 || slot >= targets.Length ? null : targets[slot];
                float side = i == 1 ? Random.value < .5f ? -1f : 1f : i - 1;
                StartCoroutine(BoltProjectile(cast, point, Yaw(Horizontal(aim).normalized, (i - 1) * 50f), power,
                    cast.SplitPierce, depth: depth + 1, target: target, bend: side, ancestors: hit));
            }
        }

        float ClearBoltDistance(Vector3 pos, Vector3 aim, float distance)
        {
            var nav = battle.nav;
            var end = pos + aim * distance;
            if (nav == null || nav.IsWalk(end) && nav.Clear(pos, end)) return distance;
            float low = 0f, high = distance;
            for (int i = 0; i < 6; i++)
            {
                float mid = (low + high) * .5f;
                end = pos + aim * mid;
                if (nav.IsWalk(end) && nav.Clear(pos, end)) low = mid;
                else high = mid;
            }
            return low;
        }
    }
}
