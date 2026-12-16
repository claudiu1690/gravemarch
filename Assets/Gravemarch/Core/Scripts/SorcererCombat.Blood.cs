using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    public partial class SorcererCombat
    {
        protected bool stonesActive;

        int undertowXp;
        float undertowUntil;
        internal bool BankUndertowXp(Vector3 position, int award)
        {
            if (Time.time >= undertowUntil || !Caster || Caster.Dead ||
                (position - Origin).sqrMagnitude > 64 || award <= 0) return false;
            undertowXp += award;
            return true;
        }

        bool BloodBoneLive => Caster && !Caster.Dead && battle && !battle.over && Horde.I;

        bool BeginBloodBonePath(OwnedSkill skill, Vector3 at)
        {
            bool first = Forks.FirstCast(skill);
            if (first) Forks.FirstCastLight(Caster, skill);
            Forks.SideSound(skill, at);
            return first;
        }

        IEnumerator Tide(OwnedSkill s)
        {
            const float undertowSweep = .62f;
            Vector3 p = Origin;
            float radius = Reach(s);
            bool undertow = Forks.A(s), riptide = Forks.B(s);
            bool first = BeginBloodBonePath(s, p);
            SorcererFx.Signal("redtide.before",Caster.gameObject);
            if (undertow) undertowUntil = Time.time + 1f;
            bool shore = riptide && Forks.Has("redtide.b.slick");
            var victims = Nearby(p, radius);
            float waveRadius = radius;
            if (riptide && victims.Count > 0)
                waveRadius = victims.Max(foe =>
                {
                    float distance = Horizontal(foe.Pos - p).magnitude;
                    return distance + 2f * Mathf.Clamp(radius + 2.5f - distance, 2.5f, 5.5f);
                });
            StartCoroutine(TideWave(p, waveRadius, Forward, undertow, riptide, shore,
                undertow ? undertowSweep : .30f));
            var landingFx = riptide ? new RiptideVisuals() : null;
            var thrown = new List<(Enemy foe, int life)>();
            var contacts = victims.Select(foe => (foe, life: foe.serial, distance: Horizontal(foe.Pos - p).magnitude));
            var ordered = (undertow ? contacts.OrderByDescending(hit => hit.distance) : contacts).ToArray();
            float releasedAt = Time.time;
            int flashes = 0;
            float power = Damage(s);
            foreach (var (e, life, startDistance) in ordered)
            {
                if (undertow)
                {
                    float delay = undertowSweep * Mathf.InverseLerp(radius, .55f, startDistance) - (Time.time - releasedAt);
                    if (delay > 0f) yield return new WaitForSeconds(delay);
                    if (!BloodBoneLive) break;
                    if (!Valid(e) || e.serial != life) continue;
                }
                float distance = Horizontal(e.Pos-p).magnitude;
                float travel = Mathf.Clamp(radius+2.5f-distance,2.5f,5.5f) * (riptide ? 2f : 1f);
                if (undertow) travel = Mathf.Clamp(distance - .55f, 0f, 2.8f);
                GMAudio.Play(undertow ? "redtide.undertow" : "redtide.hit", e.Pos);
                Skills.HitOne(e,p,power,s,stagger:true,knock:0,bleed:power*.5f,chill:0,curse:0,tideTravel:travel,
                    directContact: true);
                if (travel > 0f && e.Alive && e.tideRecovery>0 && e.tideAge==0)
                {
                    if (undertow) e.tideOffset = -e.tideOffset;
                    if (flashes++ < 12)
                        PlayPath("redtide.splat", e.Pos + Vector3.up, undertow ? p - e.Pos : e.Pos - p, life: .06f);
                    thrown.Add((e, e.serial));
                    if (riptide)
                        StartCoroutine(RiptideLanding(s, e, e.serial, e.Pos, power, first, Forks.Has("redtide.b.stun"), landingFx));
                }
            }
            if (!undertow || BloodBoneLive)
            {
                if (thrown.Count >= 3) HoldSpellContact(s, thrown.Select(entry => entry.foe), holdCaster: true);
                SpellImpact(s, p);
            }
            if (riptide)
            {
                if (thrown.Count >= 5 && Forks.Has("redtide.b.haste"))
                {
                    s.cd *= .5f;
                    s.lastCdTotal *= .5f;
                }
                if (Forks.Has("redtide.b.slick")) StartCoroutine(RedShore(p, radius, power * .5f / 3f));
            }
            if (!undertow) yield break;
            float remaining = undertowUntil - Time.time;
            if (remaining > 0f) yield return new WaitForSeconds(remaining);
            if (battle && !battle.over && undertowXp > 0) battle.GiveXp(undertowXp);
            undertowXp = 0;
            if (!BloodBoneLive) yield break;
            Vector3 pullAt = Origin;
            var nearby = Nearby(pullAt, radius);
            var bleeding = nearby.Where(e => e.Bleeding).ToArray();
            float heal = Forks.Has("redtide.a.deep") ? .06f : .03f;
            Caster.Heal(Caster.HpMax * heal * Mathf.Min(5, bleeding.Length));
            ReturningTide(pullAt, bleeding, first);
            if (Forks.Has("redtide.a.bite"))
                foreach (var e in nearby) Strike(s, e, pullAt, .5f);
            if (Forks.Has("redtide.a.drag")) yield return DragUndertow(thrown);
        }

        IEnumerator DragUndertow(List<(Enemy foe, int life)> thrown)
        {
            const float duration = .4f;
            for (float elapsed = 0; elapsed < duration;)
            {
                yield return null;
                if (!BloodBoneLive) yield break;
                float fraction = Mathf.Clamp01(Time.deltaTime / (duration - elapsed));
                elapsed += Time.deltaTime;
                foreach (var (foe, life) in thrown)
                {
                    if (!foe || !foe.Alive || foe.serial != life || foe.Immovable) continue;
                    var pull = Abilities.PullToward(foe.Pos, Origin, 2f, fraction);
                    var direction = pull.normalized;
                    var at = foe.Pos + direction * ClearBoltDistance(foe.Pos, direction, pull.magnitude);
                    at.y = foe.groundY = Horde.GroundY(at, at.y);
                    foe.transform.position = at;
                }
            }
        }

        sealed class RiptideVisuals { internal int Bursts; }

        IEnumerator RiptideLanding(OwnedSkill s, Enemy thrown, int life, Vector3 from, float power, bool first,
            bool breakwater, RiptideVisuals visuals)
        {
            // Horde finishes the displacement at 0.30 s, before the recovery animation ends.
            while (BloodBoneLive && thrown && thrown.Alive && thrown.serial == life &&
                thrown.tideRecovery > 0f && thrown.tideAge < .30f && thrown.tideOffset.sqrMagnitude > 0f)
                yield return null;
            if (!BloodBoneLive || !thrown || !thrown.Alive || thrown.serial != life ||
                Horizontal(thrown.Pos - from).sqrMagnitude < .01f) yield break;
            Vector3 at = thrown.Pos;
            if (breakwater)
            {
                // Continue the existing flinch after landing without restarting the throw.
                thrown.tideAge = Mathf.Max(.30f, thrown.tideAge);
                thrown.tideRecovery = thrown.timer = 1.5f;
                thrown.staggerUntil = Time.time + 1.5f;
                thrown.cooldownUntil = Mathf.Max(thrown.cooldownUntil, thrown.staggerUntil);
            }
            GMAudio.Play("redtide.hit", at);
            int landing = visuals.Bursts++;
            if (landing < 8)
                StartCoroutine(RiptideBurst(GroundAt(at), thrown.Pos - from, first, landing));
            foreach (var other in Nearby(at, 1.5f))
            {
                if (other == thrown) continue;
                StrikeWithStagger(s, other, at, power * (.6f / 1.6f), .5f);
            }
        }

        static IEnumerator RiptideBurst(Vector3 at, Vector3 aim, bool first, int index)
        {
            // Stagger presentation only. The landing damage stays on its original frame.
            if (index > 0) yield return new WaitForSeconds(index * .085f);
            if (!Horde.I) yield break;
            PlayPath("redtide.b.crash", at + Vector3.up * .35f, aim, first && index == 0, .08f);
            PlayPath("redtide.b.spray", at + Vector3.up * .15f, aim, life: .5f);
            PlayPath("redtide.b.cloud", at + Vector3.up * .2f, aim, life: .5f);
        }

        void StrikeWithStagger(OwnedSkill s, Enemy foe, Vector3 from, float power, float seconds)
        {
            var state = foe.state;
            float flinchAt = foe.flinchFreeAt, staggerAt = foe.staggerFreeAt;
            Skills.HitOne(foe, from, power, s, stagger: true, knock: 0f, bleed: 0f, chill: 0, curse: 0f);
            Techniques.SetAcceptedStaggerDuration(foe, state, flinchAt, staggerAt, seconds);
        }

        IEnumerator RedShore(Vector3 at, float radius, float bleed)
        {
            var inside = new HashSet<int>();
            var next = new HashSet<int>();
            float until = Time.time + 4f;
            while (BloodBoneLive && Time.time < until)
            {
                next.Clear();
                foreach (var e in Nearby(at, radius))
                {
                    if (next.Add(e.serial) && !inside.Contains(e.serial)) e.ApplyBleed(bleed, 3f);
                }
                (inside, next) = (next, inside);
                yield return new WaitForSeconds(.05f);
            }
        }
        void ReturningTide(Vector3 centre, Enemy[] bleeding, bool first)
        {
            var flash = PlayPath("redtide.a.flash", GroundAt(centre), Vector3.forward, first, .1f);
            var heal = PlayPath("redtide.a.heal", GroundAt(centre), Vector3.forward, first, .5f);
            if (flash) flash.transform.SetParent(Caster.transform, true);
            if (heal) heal.transform.SetParent(Caster.transform, true);
            int count = Mathf.Min(60, bleeding.Length);
            for (int i = 0; i < count; i++)
            {
                var foe = bleeding[i];
                var start = foe.Pos + Vector3.up;
                var inward = centre + Vector3.up - start;
                PlayPath("redtide.a.pull", start, inward, life: Mathf.Max(.05f, inward.magnitude / 13.5f),
                    density: (60 / count + (i < 60 % count ? 1 : 0)) / 60f);
                if (i < 5)
                    PlayPath("redtide.a.drip", GroundAt(foe.Pos), Vector3.forward, first, .8f, foe.transform, warmup: 20f);
            }
        }

        sealed class Bloodstone
        {
            public GameObject visual, trail;
            public Vector3 position;
            public Enemy target;
            public int targetLife, hops;
            public float launchedAt, dropDistance, sprayAt, phase, bow;
            public Vector3 dropPosition, legStart;
            public bool flying, returning, first;
            public readonly HashSet<int> hits = new();
        }

        Bloodstone[] bloodstoneOrbit;
        float bloodAnswerAt;

        // The hero damage owner calls this after accepting health damage from an enemy.
        internal static void OnBloodstoneDamage(Enemy attacker)
        {
            SorcererCombat combat = Active;
#if GM_SANDBOX
            if (SandboxArena.Current) combat = SandboxArena.Current;
#endif
            if (combat) combat.BloodAnswer(attacker);
        }

        void BloodAnswer(Enemy attacker)
        {
            if (!stonesActive || bloodstoneOrbit == null || !BloodBoneLive || Caster.Hp <= 0f || !IsSorcerer ||
                !Valid(attacker) || Time.time < bloodAnswerAt || Horizontal(attacker.Pos - Origin).sqrMagnitude > 64f)
                return;
            var skill = Battle.Build?.Owned("bloodstones");
            if (!Forks.A(skill) || !Forks.Has("bloodstones.a.answer")) return;
            var nearest = bloodstoneOrbit.OrderBy(stone => (stone.position - attacker.Pos).sqrMagnitude).First();
            bloodAnswerAt = Time.time + .5f;
            CutWithStone(skill, attacker, nearest.position, attacker.Pos - nearest.position, 3f, true);
        }

        IEnumerator Stones(OwnedSkill s)
        {
            stonesActive = true;
            int count = 3 + Up(s, SkillTracks.Count);
            var stones = new Bloodstone[count];
            bloodstoneOrbit = stones;
            var cuts = new Dictionary<(int stone, int foe), float>();
            var side = Forks.Side(s);
            float angle = 0, window = 0, throwAt = 0, whirlAt = 0, loadAt = 0;
            var loaded = new HashSet<Bloodstone>();
            int shown = 0;
            bool first = BeginBloodBonePath(s, Origin);
            throwAt = Time.time + StoneThrowInterval();
            GameObject whirl = null;
            for (int i = 0; i < count; i++)
            {
                var radial = Yaw(Vector3.forward, 360f * i / count);
                var at = Origin + Vector3.up + radial * Reach(s);
                stones[i] = new Bloodstone
                {
                    position = at, visual = PlayBloodstone(at),
                    trail = StoneTrail(side, at, Vector3.Cross(Vector3.up, radial))
                };
            }
            try
            {
                while (stonesActive && bloodstoneOrbit == stones && BloodBoneLive && count == 3 + Up(s, SkillTracks.Count))
                {
                    if (Time.deltaTime <= 0f || GameState.Flow != FlowState.Battle)
                    {
                        yield return null;
                        continue;
                    }
                    if (side != Forks.Side(s))
                    {
                        var next = Forks.Side(s);
                        if ((side == ForkSide.None) != (next == ForkSide.None))
                            foreach (var stone in stones)
                            {
                                LeavePathTrail(stone.trail, .5f);
                                stone.trail = StoneTrail(next, stone.position, Forward);
                            }
                        side = next;
                        first = BeginBloodBonePath(s, Origin);
                        throwAt = Time.time + StoneThrowInterval();
                        whirlAt = Time.time;
                        loadAt = Time.time;
                    }
                    bool low = side == ForkSide.A && Caster.Hp < Caster.HpMax *
                        (Forks.Has("bloodstones.a.early") ? .75f : .5f);
                    bool feed = side == ForkSide.A && Forks.Has("bloodstones.a.feed") && Caster.Hp < Caster.HpMax * .5f;
                    if (!low && whirl) Destroy(whirl);
                    if (low && Time.time >= whirlAt)
                    {
                        if (whirl) Destroy(whirl);
                        whirl = PlayPath("bloodstones.a.whirl", Origin + Vector3.up, Forward, first, .5f, Caster.transform);
                        first = false;
                        whirlAt = Time.time + .5f;
                    }
                    if (side == ForkSide.B && Time.time >= throwAt)
                    {
                        if (ThrowBloodstones(stones, first))
                        {
                            first = false;
                            throwAt = Time.time + StoneThrowInterval();
                        }
                        else throwAt = Time.time + .15f;
                    }

                    if (side == ForkSide.B && Time.time >= loadAt)
                    {
                        loadAt = Time.time + .1f;
                        FindLoadedStones(stones, loaded);
                    }

                    angle = Mathf.Repeat(angle + 180f * (1 + .15f * Up(s, SkillTracks.Speed)) *
                        (low ? 2f : 1f) * Time.deltaTime, 360f);
                    if (Time.time >= window)
                    {
                        window = Time.time + 1f;
                        shown = 0;
                        foreach (var key in cuts.Where(pair => pair.Value <= Time.time).Select(pair => pair.Key).ToArray())
                            cuts.Remove(key);
                    }
                    for (int i = 0; i < count; i++)
                    {
                        var stone = stones[i];
                        var radial = Yaw(Vector3.forward, angle + 360f * i / count);
                        var at = Origin + Vector3.up + radial * Reach(s);
                        var tangent = Vector3.Cross(Vector3.up, radial);
                        if (stone.flying && side == ForkSide.B)
                        {
                            AdvanceBloodstone(s, stone, at);
                            continue;
                        }
                        stone.flying = false;
                        bool ready = side == ForkSide.B && loaded.Contains(stone);
                        PoseBloodstone(stone, at, ready, ready ? .9f : 0f);
                        SeatStoneTrail(stone, at, tangent, low ? 40f : side == ForkSide.None ? 34f : 15f);
                        foreach (var e in Nearby(at, .75f))
                        {
                            var key = (i, e.serial);
                            if (cuts.TryGetValue(key, out float due) && Time.time < due) continue;
                            cuts[key] = Time.time + .5f;
                            bool spray = shown < 6 && Time.time >= stone.sprayAt;
                            if (spray)
                            {
                                shown++;
                                stone.sprayAt = Time.time + .5f;
                            }
                            CutWithStone(s, e, at, tangent, low ? 2f : 1f, spray, baseOrbit: side == ForkSide.None);
                            Caster.LifeSteal(Damage(s) * (feed ? .10f : .05f));
                        }
                    }
                    yield return null;
                }
            }
            finally
            {
                foreach (var stone in stones)
                {
                    LeavePathTrail(stone.trail, .5f);
                    if (stone.visual) Destroy(stone.visual);
                }
                if (whirl) Destroy(whirl);
                if (bloodstoneOrbit == stones)
                {
                    bloodstoneOrbit = null;
                    stonesActive = false;
                }
            }
        }

        static GameObject StoneTrail(ForkSide side, Vector3 at, Vector3 tangent) =>
            PlayPath(side == ForkSide.None ? "bloodstones.base.ribbon" : "bloodstones.trail", at, tangent);

        static float StoneThrowInterval() => Forks.Has("bloodstones.b.quick") ? 2f : 3f;

        bool ThrowBloodstones(Bloodstone[] stones, bool first)
        {
            var targets = StoneThrowTargets();
            int launched = 0;
            foreach (var target in targets)
            {
                var stone = stones.Where(candidate => !candidate.flying)
                    .OrderBy(candidate => (candidate.position - target.Pos).sqrMagnitude).FirstOrDefault();
                if (stone == null) break;
                stone.flying = true;
                stone.returning = false;
                stone.first = first;
                stone.launchedAt = Time.time;
                stone.position += Vector3.up * .9f;
                stone.dropPosition = stone.position;
                stone.bow = Random.Range(1.5f, 2.5f) * (Random.value < .5f ? -1f : 1f);
                StartStoneLeg(stone);
                stone.dropDistance = 0f;
                stone.hops = 0;
                stone.hits.Clear();
                stone.target = target;
                stone.targetLife = target.serial;
#if GM_SANDBOX
                if (stone.visual) Signal("bloodstones.b.flight", stone.visual);
#endif
                launched++;
            }
            return launched > 0;
        }

        Enemy[] StoneThrowTargets() => Nearby(Origin, 12f).OrderByDescending(e => e.maxHp)
            .Take(Forks.Has("bloodstones.b.pair") ? 2 : 1).ToArray();

        void FindLoadedStones(Bloodstone[] stones, HashSet<Bloodstone> loaded)
        {
            loaded.Clear();
            int count = Forks.Has("bloodstones.b.pair") ? 2 : 1;
            foreach (var target in StoneThrowTargets())
            {
                var next = stones.Where(stone => !stone.flying && !loaded.Contains(stone))
                    .OrderBy(stone => (stone.position - target.Pos).sqrMagnitude).FirstOrDefault();
                if (next != null) loaded.Add(next);
            }
            foreach (var stone in stones)
            {
                if (loaded.Count >= count) break;
                if (!stone.flying) loaded.Add(stone);
            }
        }

        static void StartStoneLeg(Bloodstone stone)
        {
            stone.legStart = stone.position;
            stone.phase = 0f;
        }

        void AdvanceBloodstone(OwnedSkill s, Bloodstone stone, Vector3 orbit)
        {
            if (!stone.returning && Time.time - stone.launchedAt > 3f) ReturnBloodstone(stone);
            if (!stone.returning && (!Valid(stone.target) || stone.target.serial != stone.targetLife))
            {
                var next = Nearby(stone.position, 12f).Where(e => !stone.hits.Contains(e.serial))
                    .OrderByDescending(e => e.maxHp).FirstOrDefault();
                if (next)
                {
                    stone.target = next;
                    stone.targetLife = next.serial;
                    StartStoneLeg(stone);
                }
                else ReturnBloodstone(stone);
            }

            Vector3 from = stone.position;
            Vector3 goal = stone.returning ? orbit : stone.target.Pos + Vector3.up;
            var chord = goal - stone.legStart;
            // Reversing the chord reverses the normal, putting the return bow
            // on the other side of the same lane.
            var bow = Vector3.Cross(Vector3.up, Horizontal(chord).normalized) * stone.bow;
            var tangent = chord + bow * (4f * (1f - 2f * stone.phase));
            stone.phase = Mathf.Min(1f, stone.phase + 16f * Time.deltaTime / Mathf.Max(.05f, tangent.magnitude));
            var end = BowPoint(stone.legStart, goal, bow, stone.phase);
            Vector3 aim = end - from;
            if (aim.sqrMagnitude < .000001f && stone.phase < 1f) return;
            Vector3 flat = Horizontal(aim);
            var contacts = Nearby((from + end) * .5f, flat.magnitude * .5f + .9f)
                .Select(foe => (foe, along: Vector3.Dot(Horizontal(foe.Pos - from), flat) /
                    Mathf.Max(.000001f, flat.sqrMagnitude))).OrderBy(contact => contact.along);
            foreach (var (foe, along) in contacts)
            {
                Vector3 contact = Vector3.Lerp(from, end, Mathf.Clamp01(along));
                if (Horizontal(foe.Pos - contact).sqrMagnitude > .9f * .9f || !stone.hits.Add(foe.serial)) continue;
                GMAudio.Play("bloodstones.hit", contact);
                bool killed = Strike(s, foe, from, 3f, bleed: .5f);
                if (Time.time >= stone.sprayAt)
                {
                    stone.sprayAt = Time.time + .5f;
                    var at = foe.Pos + Vector3.up;
                    PlayPath("bloodstones.b.star", at, aim, stone.first, .08f);
                    PlayPath("bloodstones.b.spray", at, aim, life: .5f);
                    PlayPath("bloodstones.b.cloud", at, aim, life: .5f);
                    var gem = stone.visual ? stone.visual.GetComponentInChildren<MeshFilter>() : null;
                    var cat = SorcererCatalogue.Current;
                    if (gem && cat)
                        MeshSpray("bloodstones.b.chips", at, new[] { cat.bloodstoneChips },
                            gem.GetComponent<MeshRenderer>().sharedMaterial, 20, 10f, 14f, 2.5f);
                    stone.first = false;
                }
                if (!killed || stone.returning || stone.hops >= 2 || !Forks.Has("bloodstones.b.hop")) continue;
                var next = Nearby(foe.Pos, 8f).Where(candidate => !stone.hits.Contains(candidate.serial))
                    .OrderByDescending(candidate => candidate.maxHp).FirstOrDefault();
                if (!next) continue;
                stone.hops++;
                stone.target = next;
                stone.targetLife = next.serial;
                stone.launchedAt = Time.time;
                PoseFlyingStone(stone, contact, aim);
                StartStoneLeg(stone);
                return;
            }
            PoseFlyingStone(stone, end, aim);
            if (stone.phase < 1f) return;
            if (stone.returning) stone.flying = false;
            else ReturnBloodstone(stone);
        }

        static void ReturnBloodstone(Bloodstone stone)
        {
            stone.returning = true;
            stone.hits.Clear();
            StartStoneLeg(stone);
        }

        static void PoseFlyingStone(Bloodstone stone, Vector3 at, Vector3 aim)
        {
            var segment = at - stone.dropPosition;
            float length = segment.magnitude;
            if (length > .0001f)
            {
                for (float distance = 1f - stone.dropDistance; distance <= length; distance += 1f)
                    PlayPath("bloodstones.b.streak", stone.dropPosition + segment * (distance / length), aim, life: .5f);
                stone.dropDistance = Mathf.Repeat(stone.dropDistance + length, 1f);
                stone.dropPosition = at;
            }
            PoseBloodstone(stone, at, true, 0f);
            SeatStoneTrail(stone, at, aim, 50f);
        }

        static void PoseBloodstone(Bloodstone stone, Vector3 at, bool fast, float lift)
        {
            stone.position = at;
            if (!stone.visual) return;
            stone.visual.transform.position = at + Vector3.up * lift;
            stone.visual.transform.Rotate(new Vector3(1f, .4f, .7f), (fast ? 360f : 120f) * Time.deltaTime, Space.Self);
        }

        static void SeatStoneTrail(Bloodstone stone, Vector3 at, Vector3 heading, float rate)
        {
            if (!stone.trail) return;
            stone.trail.transform.SetPositionAndRotation(at - heading.normalized * .18f, Face(heading));
            var system = stone.trail.GetComponentInChildren<ParticleSystem>();
            if (!system) return;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var main = system.main;
            main.maxParticles = Mathf.CeilToInt(rate * .5f) + 2;
        }

        bool CutWithStone(OwnedSkill s, Enemy foe, Vector3 from, Vector3 aim, float damage, bool show, bool baseOrbit = false)
        {
            var at = foe.Pos + Vector3.up;
            bool answer = damage == 3f;
            if (!baseOrbit)
                PlayPath(answer ? "bloodstones.a.answer" : "bloodstones.cut", at, aim, life: answer ? .08f : .06f);
            if (show && !baseOrbit)
            {
                PlayPath(answer ? "bloodstones.a.spray" : "bloodstones.cut.spray", at, aim, life: .5f);
                PlayPath("bloodstones.drip", at, aim, life: .6f, parent: foe.transform);
            }
            float hp = foe.hp;
            GMAudio.Play("bloodstones.hit", at);
            bool killed = Strike(s, foe, from, damage, bleed: .5f);
            if (baseOrbit && show && (killed || foe.hp < hp))
            {
                // Six contacts per window, with at most two windows overlapping.
                PlayPath("bloodstones.base.splash", at, aim, life: .24f);
                PlayPath("bloodstones.hit.drops", at, aim, life: .40f);
            }
            return killed;
        }
    }
}
