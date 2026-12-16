using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Techniques
    {
        const float LastingFrostMultiplier = 2f, BlackIceTime = 2f, BlackIceFreeze = 1.5f;
        const int BlackIceSpecialChill = 2;
        const float WinterReach = 8f, WinterSpeed = 12f, WinterHalfWidth = 1.5f, WinterPower = .7f;
        const float SplinterReach = 4f, SplinterSpread = 25f, SplinterPower = .35f, SplinterScale = .4f;
        const float KeenFrostPower = 2f;
        const int WinterChill = 2, SplinterChill = 1;
        const float HardFrostMultiplier = 2f, MarkedDamage = 2f, MarkedSeconds = 8f;
        const int AvalancheShardCount = 4, AvalancheMaxShatters = 12, RollingIceChill = 2;
        const float AvalancheSpread = 40f, AvalancheReach = 5f, AvalanchePower = .35f;
        const float AvalancheStep = .06f, BreakerCut = .5f, BreakerCap = 3.5f;
        const float RoadBaseLength = 8f, RoadLengthPerRadiusCard = .8f, RoadHalfWidth = .8f;
        const float RoadFreeze = 3f, HoldFastFreeze = .8f, RoadSpread = 30f;
        const float ColdTrailSeconds = 3f, ColdTrailInterval = .5f, IceTombDamage = 2f, WideColdReach = 2f;
        const int ColdTrailChill = 1, AgainThreshold = 3;

        static float ShatterRadius(OwnedSkill s) => For(s).shatter.radius + For(s).shatter.grow * Up(s, SkillTracks.Area);
        static int FreezeCount(OwnedSkill s) => Forks.A(s) ? For(s).stomp.masteryFreeze : For(s).stomp.freeze;
        static float FreezeSeconds(OwnedSkill s) => Forks.A(s) ? For(s).stomp.masterySeconds : For(s).stomp.seconds;
        internal static float FrostRoadLength(OwnedSkill s) => RoadBaseLength + RoadLengthPerRadiusCard * Up(s, SkillTracks.Area);
        internal static float FrostRoadWidth => RoadHalfWidth * 2f;

        internal static void Lane2StaggerHit(Enemy foe, Vector3 from, float power, OwnedSkill skill,
            bool stagger, float knock, float seconds)
        {
            var before = foe.state;
            Skills.HitOne(foe, from, power, skill, stagger, knock, 0f, 0, 0f);
            if (stagger && seconds > 0f && before != Enemy.State.Flinch && foe.state == Enemy.State.Flinch)
            {
                foe.staggerUntil = Time.time + seconds;
                foe.StartCoroutine(EndStagger(foe, foe.staggerUntil));
            }
        }

        static void SetForkFreeze(Enemy foe, float seconds)
        {
            if (!foe.Frozen) foe.frozeAt = Time.time;
            var old = foe.frozenUntil;
            foe.ApplyChill(DomainRules.FreezeStacks);
            foe.frozenUntil = Mathf.Max(old, Time.time + seconds);
        }

        static void Sweep(Blow b)
        {
            var s = b.skill;
            var rule = For(s);
            Sound(s.def.id, b.origin, "lance");
            bool first = KnightFxFork.BeginLane2Cast(b.hero, s, b.origin);
            Skills.Arc(b.origin, b.aim, Reach(s), rule.angle, b.power, s, false, rule.knock, chill: rule.chillStacks,
                onDamage: b.RecordHold);
            b.Hold(minFoes: 3);
            foreach (var e in Skills.Struck) b.Count(e);
            var visualHits = Skills.Struck.ToArray();
            b.hero.AtWeaponContact(pose =>
            {
                if (!b.Live) return;
                if (!Forks.A(s))
                    KnightFx.Hits(KnightFx.Rime, visualHits, b.origin, b.aim, sweep: b.hero.KnightSweepDirection);
#if GM_SANDBOX
                if (!Forks.A(s) && visualHits.Length == 0 && b.previewAt is Vector3 sweepAt)
                    KnightFx.PreviewHit(KnightFx.Rime, sweepAt, b.aim);
#endif
                if (Forks.A(s))
                {
                    var wake = new FrostWake(b);
                    KnightFxFork.HoldRimeWake(b.origin, b.aim, b.reach, rule.angle, rule.wake.width, wake.Seconds,
                        b.hero.KnightSweepDirection, first);
                    FrostWake.Start(wake);
                }
                else if (Forks.B(s))
                {
                    Vector3 start = pose.valid ? pose.head : b.origin + b.aim * .8f + Vector3.up;
                    bool split = Forks.Has("rimesweep.b.splinter"), keen = Forks.Has("rimesweep.b.keenfrost");
                    b.hero.StartCoroutine(WinterCrescent(b, start, b.aim, split, keen, first));
                    if (Forks.Has("rimesweep.b.twinedge"))
                    {
                        Vector3 rear = b.origin - b.aim * .8f;
                        rear.y = start.y;
                        b.hero.StartCoroutine(WinterCrescent(b, rear, -b.aim, split, keen, first));
                    }
                }
            });
        }

        sealed class FrostWake
        {
            static readonly List<FrostWake> active = new();
            static int generation;

            static FrostWake() => Forks.BattleStarted += () =>
            {
                active.Clear();
                generation++;
            };

            readonly Blow blow;
            readonly Rule rule;
            readonly bool blackIce, homeGround;
            readonly Dictionary<int, float> standing = new();
            readonly List<Enemy> occupants = new();
            readonly float began = Time.time;
            float previous, nextHit;

            internal readonly float Seconds;

            internal FrostWake(Blow b)
            {
                blow = b;
                rule = For(b.skill);
                blackIce = Forks.Has("rimesweep.a.blackice");
                homeGround = Forks.Has("rimesweep.a.homeground");
                Seconds = rule.wake.seconds * (Forks.Has("rimesweep.a.lastingfrost") ? LastingFrostMultiplier : 1f);
                nextHit = rule.wake.interval;
            }

            bool Contains(Vector3 point, float padding = 0f)
            {
                Vector3 delta = Flat(point - blow.origin);
                return Mathf.Abs(delta.magnitude - blow.reach) <= rule.wake.width * .5f + padding &&
                    Vector3.Angle(blow.aim, delta) <= rule.angle * .5f;
            }

            internal static void Start(FrostWake wake)
            {
                active.Add(wake);
                if (active.Count == 1) wake.blow.hero.StartCoroutine(Run(wake.blow.hero, generation));
            }

            static IEnumerator Run(Hero hero, int battleGeneration)
            {
                while (battleGeneration == generation && active.Count > 0)
                {
                    yield return null;
                    if (battleGeneration != generation) yield break;
                    Tick(hero, Time.deltaTime);
                }
            }

            static void Tick(Hero hero, float dt)
            {
                OwnedSkill quick = null;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var wake = active[i];
                    float age = Mathf.Min(wake.Seconds, Time.time - wake.began);
                    if (!wake.blow.Live || !Forks.A(wake.blow.skill))
                    {
                        active.RemoveAt(i);
                        continue;
                    }
                    float elapsed = age - wake.previous;
                    if (elapsed <= 0f) continue;
                    if (wake.homeGround && wake.Contains(hero.transform.position)) quick = wake.blow.skill;
                    int pulses = 0;
                    while (wake.nextHit <= age)
                    {
                        pulses++;
                        wake.nextHit += wake.rule.wake.interval;
                    }
                    if (pulses > 0 || wake.blackIce) wake.Apply(elapsed, pulses);
                    wake.previous = age;
                    if (age >= wake.Seconds) active.RemoveAt(i);
                }
                if (quick?.cd > 0f) quick.cd = Mathf.Max(0f, quick.cd - dt * Forks.CooldownRate);
            }

            void Apply(float elapsed, int pulses)
            {
                Horde.I.Query(blow.origin, blow.reach + rule.wake.width * .5f, occupants);
                ForkCombatLane2.AttributedHit(blow.hero, () =>
                {
                    foreach (var foe in occupants)
                    {
                        if (!Targetable(foe) || !Contains(foe.Pos, foe.Radius)) continue;
                        for (int i = 0; i < pulses && foe.Alive; i++)
                            Hit(blow, foe, blow.origin, blow.power * rule.wake.power, chill: rule.wake.chill);
                        if (!blackIce || !foe.Alive) continue;
                        standing.TryGetValue(foe.serial, out float seconds);
                        if (seconds >= BlackIceTime) continue;
                        standing[foe.serial] = seconds + elapsed;
                        if (seconds + elapsed < BlackIceTime) continue;
                        if (Special(foe)) ChillBelowFreeze(foe, BlackIceSpecialChill);
                        else SetForkFreeze(foe, BlackIceFreeze);
                    }
                });
            }
        }

        static IEnumerator WinterCrescent(Blow b, Vector3 start, Vector3 direction, bool split, bool keen, bool first,
            bool shard = false)
        {
            float reach = shard ? SplinterReach : WinterReach;
            float scale = shard ? SplinterScale : 1f;
            KnightFxFork.WinterCrescent(start, direction, reach, reach / WinterSpeed, scale, first, puff: !shard);
            var struck = new HashSet<int>();
            var candidates = new List<Enemy>();
            float traveled = 0f;
            var previous = start;
            while (b.Live && traveled < reach)
            {
                yield return null;
                if (!b.Live) yield break;
                if (Time.deltaTime <= 0f) continue;
                traveled = Mathf.Min(reach, traveled + WinterSpeed * Time.deltaTime);
                Vector3 next = start + direction * traveled;
                ForkCombatLane2.Segment(previous, next, WinterHalfWidth * scale, candidates);
                using (FxPool.SuppressKnightImpact())
                {
                    foreach (var foe in candidates)
                    {
                        if (!foe.Alive || !struck.Add(foe.serial)) continue;
                        float frozenUntil = foe.frozenUntil;
                        float power = b.power * (shard ? SplinterPower : WinterPower);
                        if (keen && foe.Frozen) power *= KeenFrostPower;
                        Hit(b, foe, previous, power, chill: shard ? SplinterChill : WinterChill);
                        if (keen && foe.Alive) foe.frozenUntil = Mathf.Max(foe.frozenUntil, frozenUntil);
                    }
                }
                previous = next;
            }
            if (!split || !b.Live) yield break;
            for (int i = -1; i <= 1; i++)
                b.hero.StartCoroutine(WinterCrescent(b, previous, ForkCombatLane2.Turn(direction, i * SplinterSpread),
                    false, keen, first, shard: true));
        }

        static void Shatter(Blow b)
        {
            var s = b.skill;
            var rule = For(s);
            bool avalanche = Forks.B(s), giantsBane = avalanche && Forks.Has("shatterblow.b.giantsbane");
            bool firstCast = KnightFxFork.BeginLane2Cast(b.hero, s, b.origin);
            b.hero.AtWeaponContact(pose =>
            {
                var plant = Hero.KnightPlant(pose, b.origin, b.aim);
                if (avalanche) KnightFxFork.AvalancheSpray(plant, b.aim, firstCast, chain: true);
                else KnightFx.ShatterGround(plant, b.aim);
            });
            Sound(s.def.id, b.origin, "hit.heavy");
            var contacts = Contacts(b.origin, b.reach, b.aim, rule.angle, meleePadding: rule.meleePadding);
            var visualHits = new List<Enemy>();
            var shards = new List<(Enemy foe, Vector3 pos)>();
            Vector3? shatterImpact = null;
            foreach (var foe in contacts.OrderByDescending(e => CanShatter(e, giantsBane)).Take(rule.limit))
            {
                bool frozen = CanShatter(foe, giantsBane);
                float hp = foe.hp;
                if (!Hit(b, foe, b.origin, b.power * (frozen ? rule.shatter.frozenMultiplier : 1f), stagger: true)) continue;
                visualHits.Add(foe);
                if (frozen)
                {
                    if (foe.hp < hp) shatterImpact ??= foe.Pos;
                    shards.Add((foe, foe.Pos));
                    ConsumeShatter(foe);
                }
            }
            if (shatterImpact.HasValue) ShakeContact(s, shatterImpact.Value, b.aim, level: 3, amount: .8f);
            else if (b.DamagedFoes) ShakeContact(s, b.origin, b.aim);
            if (!avalanche) KnightFx.Hits(KnightFx.Shatter, visualHits, b.origin, b.aim);
            if (shards.Count == 0 && Forks.A(s))
            {
                int count = Forks.Has("shatterblow.a.twoatastroke") ? 2 : 1;
                bool marked = Forks.Has("shatterblow.a.markedforbreaking");
                float seconds = rule.shatter.freezeSeconds *
                    (Forks.Has("shatterblow.a.hardfrost") ? HardFrostMultiplier : 1f);
                for (int i = 0; i < count && i < visualHits.Count; i++)
                {
                    var foe = visualHits[i];
                    if (!foe.Alive) continue;
                    if (Special(foe)) ChillBelowFreeze(foe, rule.shatter.eliteChill);
                    else
                    {
                        SetForkFreeze(foe, seconds);
                        if (marked) Forks.Expose(foe, "marked", MarkedDamage, MarkedSeconds, true, "shatterblow");
                        var at = foe.Pos;
                        b.hero.AtWeaponContact(_ => { if (b.Live) KnightFxFork.ColdSnap(at, b.aim, firstCast); });
                    }
                }
            }
            foreach (var (foe, at) in shards)
                ShatterBurst(b, foe, at);
            b.Hold();
#if GM_SANDBOX
            if (b.previewAt is Vector3 shatterAt)
            {
                if (visualHits.Count == 0 && !avalanche) KnightFx.PreviewHit(KnightFx.Shatter, shatterAt, b.aim);
                if (shards.Count == 0 && (visualHits.Count == 0 || avalanche))
                    b.hero.AtWeaponContact(_ =>
                    {
                        if (avalanche) return;
                        if (Forks.A(s)) KnightFxFork.ColdSnap(shatterAt, b.aim, firstCast);
                        else KnightFx.ShatterBurst(shatterAt, b.aim);
                    });
            }
#endif
            if (avalanche && shards.Count > 0)
            {
                var cascade = new Avalanche(b, giantsBane, firstCast, shards);
                b.hero.AtWeaponContact(_ => { if (b.Live) cascade.Next(); });
            }
        }

        static bool CanShatter(Enemy e, bool giantsBane) =>
            e.Frozen || (giantsBane && Special(e) && e.chill > 0 && Time.time <= e.chillUntil);

        static void ConsumeShatter(Enemy foe)
        {
            if (foe.Frozen && stompFrozen.Remove(foe, out float until) && Time.time <= until)
                AutoPilotStep8Knight.StompShattered();
            foe.frozenUntil = 0f;
            foe.chill = 0;
        }

        static void ShatterBurst(Blow b, Enemy source, Vector3 at)
        {
            var rule = For(b.skill);
            if (!Forks.B(b.skill)) KnightFx.ShatterBurst(at, b.aim);
            Sound("shatterblow.shatter", at, "lance.hit");
            foreach (var foe in Contacts(at, ShatterRadius(b.skill) * Stats.Area, b.aim))
                if (foe != source) Hit(b, foe, at, b.power * (rule.shatter.power / b.skill.def.power), chill: rule.shatter.chill);
        }

        sealed class Avalanche
        {
            readonly Blow blow;
            readonly bool giantsBane, first, breaker, rollingIce;
            readonly List<(Enemy foe, Vector3 pos)> shards;
            readonly HashSet<int> shattered = new();
            readonly List<Enemy> contacts = new();
            int next, shatters;

            internal Avalanche(Blow b, bool giantsBane, bool first, List<(Enemy foe, Vector3 pos)> shards)
            {
                blow = b;
                this.giantsBane = giantsBane;
                this.first = first;
                this.shards = shards;
                breaker = Forks.Has("shatterblow.b.breaker");
                rollingIce = Forks.Has("shatterblow.b.rollingice");
                foreach (var (foe, _) in shards) Record(foe);
            }

            void Record(Enemy e)
            {
                shattered.Add(e.serial);
                if (breaker && shatters * BreakerCut < BreakerCap)
                    blow.skill.cd = Mathf.Max(0f, blow.skill.cd - BreakerCut);
                shatters++;
            }

            internal void Next()
            {
                var (source, at) = shards[next++];
                Vector3 away = Flat(at - blow.origin);
                away = away.sqrMagnitude > .0001f ? away.normalized : blow.aim;
                KnightFxFork.AvalancheSpray(at, away, first);
                blow.Later(AvalancheStep, () =>
                {
                    for (int i = 0; i < AvalancheShardCount; i++)
                    {
                        float yaw = Mathf.Lerp(-AvalancheSpread, AvalancheSpread, i / (float)(AvalancheShardCount - 1));
                        CastShard(source, at, ForkCombatLane2.Turn(away, yaw));
                    }
                    if (next < shards.Count) Next();
                });
            }

            void CastShard(Enemy source, Vector3 at, Vector3 dir)
            {
                ForkCombatLane2.Segment(at, at + dir * AvalancheReach, 0f, contacts);
                Enemy hit = null;
                float nearest = float.PositiveInfinity;
                foreach (var foe in contacts)
                {
                    if (foe == source) continue;
                    Vector3 delta = Flat(foe.Pos - at);
                    float along = Vector3.Dot(delta, dir);
                    if (along < 0f) continue;
                    float sideSq = (delta - dir * along).sqrMagnitude;
                    float entry = Mathf.Max(0f, along - Mathf.Sqrt(Mathf.Max(0f, foe.Radius * foe.Radius - sideSq)));
                    if (entry >= nearest) continue;
                    nearest = entry;
                    hit = foe;
                }
                if (!hit) return;
                bool bursts = shatters < AvalancheMaxShatters && !shattered.Contains(hit.serial) && CanShatter(hit, giantsBane);
                float power = blow.power * AvalanchePower * (bursts ? For(blow.skill).shatter.frozenMultiplier : 1f);
                if (!Hit(blow, hit, at, power, chill: rollingIce ? RollingIceChill : 0)) return;
                if (!bursts) return;
                Vector3 pos = hit.Pos;
                ConsumeShatter(hit);
                Record(hit);
                shards.Add((hit, pos));
                ShatterBurst(blow, hit, pos);
            }
        }

        static void Stomp(Blow b)
        {
            var s = b.skill;
            var rule = For(s);
            Sound(s.def.id, b.origin, "hit.heavy");
            ShakeContact(s, b.origin, level: Forks.A(s) || Forks.B(s) ? 3 : null);
            bool first = KnightFxFork.BeginLane2Cast(b.hero, s, b.origin);
            if (Forks.B(s))
            {
                StompRoads(b, first);
                b.Hold();
                return;
            }

            var struck = new List<Enemy>();
            var survivors = new List<Enemy>();
            foreach (var foe in Contacts(b.origin, b.reach, b.aim))
            {
                if (!Hit(b, foe, b.origin, b.power, true, stop: rule.staggerSeconds)) continue;
                struck.Add(foe);
                if (foe.Alive) survivors.Add(foe);
            }
            var frozen = new List<Enemy>();
            int count = FreezeCount(s);
            float freezeSeconds = FreezeSeconds(s);
            bool deep = Forks.A(s), iceTomb = deep && Forks.Has("rimestomp.a.icetomb");
            for (int i = 0; i < survivors.Count; i++)
            {
                var foe = survivors[i];
                if (i >= count) foe.ApplyChill(rule.chillStacks);
                else if (Special(foe)) ChillBelowFreeze(foe, rule.stomp.eliteChill);
                else
                {
                    TrackStompFreeze(foe, freezeSeconds, frozen);
                    if (iceTomb) Forks.Expose(foe, "icetomb", IceTombDamage, freezeSeconds, true);
                }
            }
            if (deep && Forks.Has("rimestomp.a.widecold"))
                foreach (var foe in Contacts(b.origin, b.reach * WideColdReach, b.aim))
                    if (Flat(foe.Pos - b.origin).magnitude > b.reach + foe.Radius)
                        foe.ApplyChill(rule.chillStacks);
            if (deep && frozen.Count >= AgainThreshold && Forks.Has("rimestomp.a.again")) s.cd = 0f;
            KnightFxWave2.StompAt(b.hero, b.origin, b.aim, b.reach, struck, frozen);
            if (deep)
                foreach (var foe in frozen) KnightFxFork.DeepFreezePillar(foe.Pos, b.origin, b.aim, first);
#if GM_SANDBOX
            if (frozen.Count == 0 && b.previewAt is Vector3 stompAt)
            {
                KnightFxWave2.PreviewStompHit(stompAt, b.aim);
                if (deep) KnightFxFork.DeepFreezePillar(stompAt, b.origin, b.aim, first);
            }
#endif
            b.Hold();
            AutoPilotStep8Knight.StompFroze(frozen.Count);
        }

        static void TrackStompFreeze(Enemy foe, float seconds, List<Enemy> frozen)
        {
            SetForkFreeze(foe, seconds);
            stompFrozen[foe] = foe.frozenUntil;
            frozen.Add(foe);
        }

        static void RoadContacts(Vector3 origin, Vector3 direction, float length, List<Enemy> foes)
        {
            ForkCombatLane2.Segment(origin, origin + direction * length, RoadHalfWidth, foes);
            Vector3 across = Vector3.Cross(Vector3.up, direction);
            foes.RemoveAll(foe =>
            {
                Vector3 delta = Flat(foe.Pos - origin);
                float along = Vector3.Dot(delta, direction);
                return along < 0f || along > length + foe.Radius ||
                    Mathf.Abs(Vector3.Dot(delta, across)) > RoadHalfWidth + foe.Radius;
            });
        }

        static void StompRoads(Blow b, bool first)
        {
            var rule = For(b.skill);
            float length = FrostRoadLength(b.skill);
            bool holdFast = Forks.Has("rimestomp.b.holdfast"), trail = Forks.Has("rimestomp.b.coldtrail");
            int spread = Forks.Has("rimestomp.b.threeroads") ? 1 : 0;
            var directions = new Vector3[spread * 2 + 1];
            var struck = new HashSet<Enemy>();
            var roadFreezes = new HashSet<Enemy>();
            var frozen = new List<Enemy>();
            var foes = new List<Enemy>();
            for (int i = -spread; i <= spread; i++)
            {
                Vector3 direction = ForkCombatLane2.Turn(b.aim, i * RoadSpread);
                directions[i + spread] = direction;
                RoadContacts(b.origin, direction, length, foes);
                Enemy nearest = null;
                float closest = float.PositiveInfinity;
                foreach (var foe in foes)
                {
                    if (struck.Add(foe)) Hit(b, foe, b.origin, b.power, true, stop: rule.staggerSeconds);
                    if (!foe.Alive || Special(foe) || roadFreezes.Contains(foe)) continue;
                    float along = Vector3.Dot(Flat(foe.Pos - b.origin), direction);
                    if (along >= closest) continue;
                    closest = along;
                    nearest = foe;
                }
                if (nearest) roadFreezes.Add(nearest);
            }
            foreach (var foe in struck)
            {
                if (!foe.Alive) continue;
                if (roadFreezes.Contains(foe)) TrackStompFreeze(foe, RoadFreeze, frozen);
                else if (!Special(foe)) foe.ApplyChill(rule.chillStacks);
                else if (holdFast) TrackStompFreeze(foe, HoldFastFreeze, frozen);
                else ChillBelowFreeze(foe, rule.stomp.eliteChill);
            }
            KnightFxFork.FrostRoadArt(b.origin, directions, length, trail ? ColdTrailSeconds : 0f, first);
#if GM_SANDBOX
            if (frozen.Count == 0 && b.previewAt is Vector3 roadAt)
                KnightFxWave2.PreviewStompHit(roadAt, b.aim);
#endif
            AutoPilotStep8Knight.StompFroze(frozen.Count);

            if (!trail) return;
            var chilled = new HashSet<Enemy>();
            for (int i = 1; i * ColdTrailInterval <= ColdTrailSeconds; i++)
                b.Later(i * ColdTrailInterval, () =>
                {
                    chilled.Clear();
                    foreach (var dir in directions)
                    {
                        RoadContacts(b.origin, dir, length, foes);
                        foreach (var foe in foes)
                            if (chilled.Add(foe)) foe.ApplyChill(ColdTrailChill);
                    }
                });
        }
    }
}
