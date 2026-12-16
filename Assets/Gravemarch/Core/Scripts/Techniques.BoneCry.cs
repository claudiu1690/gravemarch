using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Techniques
    {
        const float ThreeAtOnceArc = 100f;
        const int ThreeAtOnceLimit = 6;
        const float BowlingReach = .9f, BowlingPower = .5f, BowlingStagger = .4f;
        const int SprayCount = 7;
        const float SprayArc = 70f, SprayReach = 5f, SprayReachPerCard = 1f, SpraySpeed = 25f, SprayPower = .35f;
        const float SprayVisualHeight = 1.88f, SprayVisualReach = 3.8f;
        const float QuickFootPerFoe = .3f;
        const int QuickFootFoeLimit = 10;
        const float ThirdShockDelay = .8f, ThirdShockRadius = 2f, ThirdShockPower = .4f, GatheringDistance = 2f;
        const float ShockTurn = 36f, LongStaggerSeconds = 1f;
        const int GardenSpikes = 5;
        const float GardenSeconds = 4f, DeepRootsSeconds = 8f, GardenHoldAfter = .22f;
        const float GardenTouch = .7f, GardenPower = .3f, GardenInterval = .5f, ImpaledPower = 1.5f;
        const float CollapseRadius = 1.5f, CollapsePower = .5f, CollapseStagger = .5f;
        const float CommandingRoarCooldown = 9f;
        const float RoarKnock = 2.6f, RoarStagger = .6f, RoarStaggerPerCard = .15f, RoarReachPerCard = .5f;
        const float BrokenRanksPower = .3f, BrokenRanksSeconds = 3f, LastStandThreshold = 1f / 3f;
        const float KnockSeconds = .18f; // Enemy.Flinch converts throw to initial velocity with this divisor.

        static OwnedSkill secondWindCry;
        static float secondWindReach, previousLifeShare;
        static bool lifeShareKnown;
        static readonly List<BoneGarden> gardens = new();
        static readonly Dictionary<int, float> gardenHitAt = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterBoneCry()
        {
            Forks.BattleStarted -= ResetBoneCry;
            Forks.Ticked -= TickBoneCry;
            Forks.BattleStarted += ResetBoneCry;
            Forks.Ticked += TickBoneCry;
        }

        static void ResetBoneCry()
        {
            secondWindCry = null;
            lifeShareKnown = false;
            foreach (var garden in gardens)
                foreach (var spike in garden.spikes) FxPool.Stop(spike.visual, 0f);
            gardens.Clear();
            gardenHitAt.Clear();
        }

        internal static float BoneSprayReach(OwnedSkill s) =>
            SprayReach * (s.side.Contains("bonebreaker.b.longspray") ? 2f : 1f) + SprayReachPerCard * Up(s, SkillTracks.Extra);

        static bool ThreeAtOnce(OwnedSkill s) => Forks.A(s) && s.side.Contains("bonebreaker.a.threeatonce");
        internal static float BonebreakerArc(OwnedSkill s) => ThreeAtOnce(s) ? ThreeAtOnceArc : For(s).angle;
        internal static int BonebreakerTargets(OwnedSkill s) => ThreeAtOnce(s) ? ThreeAtOnceLimit : For(s).limit;

        static void Kick(Blow b)
        {
            var s = b.skill;
            var rule = For(s);
            bool spray = Forks.B(s), scatter = Forks.A(s);
            bool bowling = scatter && Forks.Has("bonebreaker.a.bowling");
            bool cleanBreak = scatter && Forks.Has("bonebreaker.a.cleanbreak");
            Sound(s.def.id, b.origin, "hit.heavy");
            bool first = KnightFxFork.BeginCast4(b.hero, s, b.origin);
            b.hero.AtWeaponContact(_ =>
            {
                var boot = b.hero.KnightBoot(b.origin, b.aim);
                KnightFxFork.BoneBoot4(boot, b.aim, spray, scatter);
            });

            var foes = Contacts(b.origin, b.reach, b.aim, BonebreakerArc(s), meleePadding: rule.meleePadding);
            Skills.PreferContact(foes, foes.Find(Special));
            int limit = BonebreakerTargets(s);
            if (foes.Count > limit) foes.RemoveRange(limit, foes.Count - limit);

            var visualHits = new List<Enemy>(foes.Count);
            Enemy source = null;
            bool sourceWasBrittle = false;
            float knock = spray ? 0f : Knock(s);
            foreach (var e in foes)
            {
                Vector3 start = e.Pos;
                bool wasBrittle = e.Brittle;
                float flinchAt = e.flinchFreeAt, staggerAt = e.staggerFreeAt;
                var state = e.state;
                if (!Hit(b, e, b.origin, b.power, true, knock)) continue;
                if (!source) { source = e; sourceWasBrittle = wasBrittle; }
                e.ApplyBrittle(rule.brittleSeconds);
                visualHits.Add(e);
                if (cleanBreak && !e.Alive) s.cd = 0f;
                if (scatter && Thrown(e) && (state != Enemy.State.Flinch ||
                    flinchAt != e.flinchFreeAt || staggerAt != e.staggerFreeAt || Enemy.OldFlinch))
                    e.StartCoroutine(ScatterAtRest(b, e, start, bowling, first));
            }
            if (b.DamagedFoes) ShakeContact(s, b.origin, b.aim);
            b.Hold();
            if (!spray) KnightFxFork.BoneHits4(visualHits, b.origin, b.aim);
            if (spray && source) LaunchSpray(b, source, sourceWasBrittle, first);
#if GM_SANDBOX
            if (visualHits.Count == 0 && b.previewAt is Vector3 kickAt)
            {
                if (spray) LaunchSpray(b, null, false, first);
                else
                {
                    FxPool.PlayOwnedKnight("bonebreaker.foe", kickAt + Vector3.up * .72f,
                        Quaternion.LookRotation(b.aim), Vector3.one * 1.18f, .65f, null);
                    if (scatter) b.Later(.18f, () => KnightFxFork.KickLand4(kickAt, first));
                }
            }
#endif
        }

        static bool Thrown(Enemy e) => e.Alive && !e.Immovable && e.state == Enemy.State.Flinch && e.knock.sqrMagnitude > .0001f;

        static IEnumerator ScatterAtRest(Blow b, Enemy e, Vector3 start, bool bowling, bool first)
        {
            Vector3 prev = start;
            var hit = bowling ? new HashSet<int>() : null;
            var close = bowling ? new List<Enemy>() : null;
            do
            {
                yield return null;
                if (!b.Live || !e.Alive || !Horde.I) yield break;
                if (Time.deltaTime <= 0f) continue;
                var at = e.Pos;
                if (bowling && (at - prev).sqrMagnitude > .00001f)
                {
                    Vector3 middle = (at + prev) * .5f;
                    Horde.I.Query(middle, BowlingReach + (at - prev).magnitude * .5f, close);
                    Vector3 from = prev;
                    b.hero.AutomaticTechnique(() =>
                    {
                        foreach (var other in close)
                        {
                            if (other == e || !Targetable(other) ||
                                SegmentDistanceSquared(other.Pos, from, at) > BowlingReach * BowlingReach || !hit.Add(other.serial)) continue;
                            var state = other.state;
                            float flinchAt = other.flinchFreeAt, staggerAt = other.staggerFreeAt;
                            if (Hit(b, other, at, b.power * BowlingPower, stagger: true))
                                SetAcceptedStaggerDuration(other, state, flinchAt, staggerAt, BowlingStagger);
                        }
                    });
                }
                prev = at;
            } while (Thrown(e));

            if ((e.Pos - start).sqrMagnitude < .01f) yield break;
            KnightFxFork.KickLand4(e.Pos, first);
            var rule = For(b.skill);
            foreach (var other in Contacts(e.Pos, rule.kick.scatterRadius, b.aim)) other.ApplyBrittle(rule.brittleSeconds);
        }

        static float SegmentDistanceSquared(Vector3 point, Vector3 start, Vector3 end)
        {
            var path = Flat(end - start);
            var delta = Flat(point - start);
            float along = path.sqrMagnitude > .000001f ? Mathf.Clamp01(Vector3.Dot(delta, path) / path.sqrMagnitude) : 0f;
            return (delta - path * along).sqrMagnitude;
        }

        sealed class BoneShard
        {
            internal Vector3 direction;
            internal bool stopped;
            internal readonly HashSet<int> hit = new();
        }

        static void LaunchSpray(Blow b, Enemy source, bool alreadyBrittle, bool first)
        {
            bool pierce = Forks.Has("bonebreaker.b.longspray");
            bool burst = alreadyBrittle && Forks.Has("bonebreaker.b.brittleburst");
            float range = BoneSprayReach(b.skill);
            Vector3 direction, start;
#if GM_SANDBOX
            if (!source && b.previewAt is Vector3 point)
            {
                direction = b.aim;
                start = point;
            }
            else
#endif
            {
                direction = Flat(source.Pos - b.origin);
                direction = direction.sqrMagnitude > .0001f ? direction.normalized : b.aim;
                start = source.Pos + direction * (source.Radius + .05f);
            }
            var shards = new BoneShard[burst ? SprayCount * 2 : SprayCount];
            for (int i = 0; i < shards.Length; i++)
            {
                float angle = Mathf.Lerp(-SprayArc * .5f, SprayArc * .5f, i / (float)(shards.Length - 1));
                var outward = Quaternion.Euler(0f, angle, 0f) * direction;
                shards[i] = new BoneShard { direction = outward };
                // Splinters fly above the struck ranks while the damage traces stay at ground level.
                float lift = Mathf.Lerp(.11f, .29f, 1f - Mathf.Abs(angle) / (SprayArc * .5f));
                KnightFxFork.BoneNeedle4(start + Vector3.up * SprayVisualHeight, (outward + Vector3.up * lift).normalized,
                    range * (SprayVisualReach / SprayReach), first);
            }
            if (source) b.hero.StartCoroutine(FlySpray(b, source.serial, start, range, shards, pierce));
        }

        static IEnumerator FlySpray(Blow b, int sourceId, Vector3 start, float range, BoneShard[] shards, bool pierce)
        {
            var candidates = new List<Enemy>();
            var contacts = new List<(Enemy foe, float at)>();
            var shortenedBy = new HashSet<int>();
            bool quickFoot = Forks.Has("bonebreaker.b.quickfoot");
            float brittle = For(b.skill).brittleSeconds;
            float distance = 0f;
            int flying = shards.Length;
            while (distance < range && flying > 0)
            {
                yield return null;
                if (!b.Live || !Horde.I) break;
                if (Time.deltaTime <= 0f) continue;
                float next = Mathf.Min(range, distance + Time.deltaTime * SpraySpeed);
                Horde.I.Query(start, next, candidates);
                using var impact = FxPool.SuppressKnightImpact();
                b.hero.AutomaticTechnique(() =>
                {
                    foreach (var shard in shards)
                    {
                        if (shard.stopped) continue;
                        contacts.Clear();
                        foreach (var e in candidates)
                        {
                            if (!Targetable(e) || e.serial == sourceId || shard.hit.Contains(e.serial)) continue;
                            Vector3 delta = Flat(e.Pos - start);
                            float along = Vector3.Dot(delta, shard.direction);
                            float acrossSq = (delta - shard.direction * along).sqrMagnitude;
                            float radiusSq = e.Radius * e.Radius;
                            if (acrossSq >= radiusSq) continue;
                            float halfChord = Mathf.Sqrt(radiusSq - acrossSq);
                            float entry = Mathf.Max(distance, along - halfChord);
                            if (entry <= next && along + halfChord >= distance) contacts.Add((e, entry));
                        }
                        contacts.Sort((left, right) => left.at.CompareTo(right.at));
                        foreach (var (e, _) in contacts)
                        {
                            if (!Hit(b, e, start, b.power * SprayPower)) continue;
                            shard.hit.Add(e.serial);
                            e.ApplyBrittle(brittle);
                            if (quickFoot && shortenedBy.Count < QuickFootFoeLimit && shortenedBy.Add(e.serial))
                                b.skill.cd = Mathf.Max(0f, b.skill.cd - QuickFootPerFoe);
                            if (pierce) continue;
                            shard.stopped = true;
                            flying--;
                            break;
                        }
                    }
                });
                distance = next;
            }
        }

        static void QuakeCast(Blow b)
        {
#if GM_SANDBOX
            if (b.previewAt is Vector3 preview) b.origin = preview;
#endif
            var s = b.skill;
            var rule = For(s);
            bool garden = Forks.B(s), aftershock = Forks.A(s);
            bool third = aftershock && Forks.Has("gravequake.a.thirdshock");
            bool gather = aftershock && Forks.Has("gravequake.a.gathering");
            float stagger = aftershock && Forks.Has("gravequake.a.longstagger") ? LongStaggerSeconds : rule.staggerSeconds;
            Sound(s.def.id, b.origin, "shards");
            bool first = KnightFxFork.BeginCast4(b.hero, s, b.origin, playSideSound: !garden);
            if (garden) Forks.FirstCastSound(s, b.origin);
            var initial = QuakeHit(b, b.reach, 1f, stagger, false);
            if (!garden) KnightFxFork.QuakeHits4(initial, b.origin, b.aim);
            b.hero.AtWeaponContact(pose =>
            {
                b.quakeAt = Hero.KnightPlant(pose, b.origin, b.aim);
#if GM_SANDBOX
                if (b.previewAt.HasValue) b.quakeAt = b.previewAt.Value;
#endif
                ShakeContact(s, b.quakeAt);
                b.Hold();
                b.quakeYaw = Quaternion.Euler(0f, KnightFx.RandomRange(0f, 360f), 0f);
                if (garden)
                {
                    KnightFxFork.FurtherQuake4(b.quakeAt, b.quakeYaw, 1f);
                    PlantGarden(b, first);
                }
                else
                {
                    KnightFxFork.QuakePlant4(b.quakeAt, b.quakeYaw);
                    KnightFxFork.QuakeFringe4(b.quakeAt, b.hero.transform.position, b.quakeYaw, initial, false);
                }
            });
            if (!aftershock) return;
            b.Later(rule.aftershock.delay, () => QuakeEcho(b, rule.aftershock.radius, rule.aftershock.power, stagger, gather && !third, 1));
            if (third) b.Later(ThirdShockDelay, () => QuakeEcho(b, ThirdShockRadius, ThirdShockPower, stagger, gather, 2));
        }

        static void QuakeEcho(Blow b, float radius, float power, float stagger, bool gather, int echo)
        {
            Sound("gravequake.after", b.origin, "shards.hit");
            var affected = QuakeHit(b, b.reach * radius, power, stagger, gather);
            ShakeContact(b.skill, b.quakeAt, level: 2, amount: .6f, punch: false);
            var yaw = b.quakeYaw * Quaternion.Euler(0f, ShockTurn * echo, 0f);
            KnightFxFork.FurtherQuake4(b.quakeAt, yaw, radius);
            KnightFxFork.QuakeFringe4(b.quakeAt, b.hero.transform.position, yaw, affected, true);
        }

        static List<Enemy> QuakeHit(Blow b, float radius, float power, float stagger, bool gather)
        {
            var affected = Contacts(b.origin, radius, b.aim);
            var heroPos = b.hero.transform.position;
            float brittle = For(b.skill).brittleSeconds;
            foreach (var e in affected)
            {
                if (gather && !e.Immovable)
                {
                    Vector3 away = Flat(e.Pos - heroPos);
                    if (away.sqrMagnitude > GatheringDistance * GatheringDistance)
                    {
                        var at = heroPos + away.normalized * GatheringDistance;
                        at.y = Horde.GroundY(at, e.Pos.y);
                        e.transform.position = at;
                    }
                }
                var state = e.state;
                float flinchAt = e.flinchFreeAt, staggerAt = e.staggerFreeAt;
                Hit(b, e, b.origin, b.power * power, stagger: true);
                SetAcceptedStaggerDuration(e, state, flinchAt, staggerAt, stagger);
                e.ApplyBrittle(brittle);
            }
            return affected;
        }

        internal static void SetAcceptedStaggerDuration(Enemy e, Enemy.State state, float flinchAt, float staggerAt, float seconds)
        {
            if (e.state != Enemy.State.Flinch ||
                state == Enemy.State.Flinch && flinchAt == e.flinchFreeAt && staggerAt == e.staggerFreeAt) return;
            e.timer = seconds;
            e.staggerUntil = Time.time + seconds;
        }

        sealed class BoneGarden
        {
            internal Blow blow;
            internal float until, holdAt;
            internal bool held, first, impaled, collapse;
            internal readonly (Vector3 point, GameObject visual)[] spikes = new (Vector3, GameObject)[GardenSpikes];
            internal readonly List<Enemy> nearby = new();
            internal readonly Dictionary<int, int> impaledSpikes = new();
        }

        static void PlantGarden(Blow b, bool first)
        {
            if (!b.Live) return;
            float duration = Forks.Has("gravequake.b.deeproots") ? DeepRootsSeconds : GardenSeconds;
            var garden = new BoneGarden
            {
                blow = b, first = first, until = Time.time + duration, holdAt = Time.time + GardenHoldAfter,
                impaled = Forks.Has("gravequake.b.impaled"), collapse = Forks.Has("gravequake.b.collapse"),
            };
            for (int i = 0; i < garden.spikes.Length; i++)
            {
                var outward = b.quakeYaw * Quaternion.Euler(0f, i * 360f / GardenSpikes + KnightFx.RandomRange(-20f, 20f), 0f) * Vector3.forward;
                garden.spikes[i] = KnightFxFork.GardenSpike4(b.quakeAt, outward, KnightFx.RandomRange(1.8f, 3.2f), duration, first);
            }
            gardens.Add(garden);
        }

        static void TickGardens(float now)
        {
            for (int i = gardens.Count - 1; i >= 0; i--)
            {
                var garden = gardens[i];
                var b = garden.blow;
                if (!b.Live || now >= garden.until)
                {
                    gardens.RemoveAt(i);
                    if (!b.Live)
                    {
                        foreach (var spike in garden.spikes) FxPool.Stop(spike.visual, 0f);
                        continue;
                    }
                    b.hero.AutomaticTechnique(() => CollapseGarden(garden));
                    continue;
                }
                if (!garden.held && now >= garden.holdAt)
                {
                    garden.held = true;
                    foreach (var spike in garden.spikes) KnightFxFork.HoldGardenSpike4(spike.visual);
                }
                Horde.I.Query(b.quakeAt, 3.2f + GardenTouch, garden.nearby);
                b.hero.AutomaticTechnique(() => HurtGarden(garden, now));
            }
            if (gardens.Count == 0) gardenHitAt.Clear();
        }

        static void HurtGarden(BoneGarden garden, float now)
        {
            var b = garden.blow;
            float brittle = For(b.skill).brittleSeconds;
            using var impact = FxPool.SuppressKnightImpact();
            foreach (var e in garden.nearby)
            {
                if (!Targetable(e)) continue;
                bool touching = false;
                for (int i = 0; i < garden.spikes.Length && e.Alive; i++)
                {
                    var at = garden.spikes[i].point;
                    if (Flat(e.Pos - at).sqrMagnitude > GardenTouch * GardenTouch) continue;
                    touching = true;
                    if (!garden.impaled || !Thrown(e)) continue;
                    int bit = 1 << i;
                    garden.impaledSpikes.TryGetValue(e.serial, out int seen);
                    if ((seen & bit) != 0) continue;
                    garden.impaledSpikes[e.serial] = seen | bit;
                    Hit(b, e, at, b.power * ImpaledPower);
                }
                if (!touching || !e.Alive || gardenHitAt.TryGetValue(e.serial, out float ready) && ready > now) continue;
                gardenHitAt[e.serial] = now + GardenInterval;
                Hit(b, e, e.Pos, b.power * GardenPower);
                e.ApplyBrittle(brittle);
            }
        }

        static void CollapseGarden(BoneGarden garden)
        {
            var b = garden.blow;
            GMAudio.Play("gravequake.b", b.quakeAt);
            using var impact = FxPool.SuppressKnightImpact();
            foreach (var (at, visual) in garden.spikes)
            {
                KnightFxFork.GardenFall4(at, visual, garden.first);
                if (!garden.collapse) continue;
                Horde.I.Query(at, CollapseRadius, garden.nearby);
                foreach (var e in garden.nearby)
                {
                    var state = e.state;
                    float flinchAt = e.flinchFreeAt, staggerAt = e.staggerFreeAt;
                    if (Hit(b, e, at, b.power * CollapsePower, stagger: true))
                        SetAcceptedStaggerDuration(e, state, flinchAt, staggerAt, CollapseStagger);
                }
            }
        }

        internal static float CommandingRoarReach(OwnedSkill s) => For(s).reach + RoarReachPerCard * Up(s, SkillTracks.Extra);
        internal static float CommandingRoarStagger(OwnedSkill s) => RoarStagger + RoarStaggerPerCard * Up(s, SkillTracks.Area);
        internal static float CommandingRoarEvery(OwnedSkill s) => CommandingRoarCooldown *
            (1f - .1f * Up(s, SkillTracks.Speed)) * (1f - .05f * Stats.Pass("quickhands"));

        static void Cry(Blow b)
        {
            var s = b.skill;
            var rule = For(s);
            Sound(s.def.id, b.origin, "harvest");
            ShakeContact(s, b.origin);
            bool first = KnightFxFork.BeginCast4(b.hero, s, b.origin);
            if (Forks.B(s))
            {
                float total = CommandingRoarEvery(s);
                if (s.lastCdTotal > total)
                {
                    s.cd = Mathf.Max(0f, s.cd - (s.lastCdTotal - total));
                    s.lastCdTotal = total;
                }
                cryUntil = cryBonus = cryBoost = 0f;
                secondWindCry = null;
                Roar(b, first);
            }
            else
            {
                StaggerCry(b.hero, b.origin, b.aim, b.reach, rule.staggerSeconds, b, first);
                if (Forks.A(s)) KnightFxFork.BloodlustBreath4(b.hero, true, first);
#if GM_SANDBOX
                if (Forks.A(s) && b.previewAt.HasValue && Horde.I.Alive == 0)
                    b.Later(.24f, () => KnightFxFork.BloodlustBreath4(b.hero, false));
#endif
                cryUntil = Time.time + CrySeconds(s);
                cryBonus = 0f;
                cryBoost = CryBoost(s);
                secondWindCry = s;
                secondWindReach = b.reach;
            }
            AutoPilotStep8Knight.CryFired();
        }

        static void StaggerCry(Hero hero, Vector3 at, Vector3 aim, float reach, float stagger, Blow b = null, bool first = false)
        {
            var staggered = new List<Enemy>();
            foreach (var e in Contacts(at, reach, aim))
            {
                if (Special(e)) continue;
                e.Stagger(stagger);
                staggered.Add(e);
                b?.Count(e);
            }
            KnightFxWave2.CryAt(hero, reach, staggered, first);
#if GM_SANDBOX
            if (staggered.Count == 0 && b?.previewAt is Vector3 cryAt)
                b.Later(.20f, () => KnightFxWave2.PreviewCryHit(cryAt, aim));
#endif
        }

        static void Roar(Blow b, bool first)
        {
            float reach = CommandingRoarReach(b.skill) * Stats.Area;
            float duration = CommandingRoarStagger(b.skill);
            bool bleed = Forks.Has("warcry.b.brokenranks"), shaken = Forks.Has("warcry.b.shaken");
            var forward = Flat(b.hero.transform.forward).normalized;
            float bleedDps = bleed ? Skills.Base(b.hero) * BrokenRanksPower : 0f;
            KnightFxFork.CommandingRoar4(b.hero, b.origin, reach, first);
#if GM_SANDBOX
            bool lifted = false;
#endif
            foreach (var e in Contacts(b.origin, reach, b.aim))
            {
                if (Special(e) || e.Immovable) continue;
                var prior = e.state;
                float flinchAt = e.flinchFreeAt;
                e.Stagger(duration);
                if (e.state != Enemy.State.Flinch ||
                    prior == Enemy.State.Flinch && flinchAt == e.flinchFreeAt && !Enemy.OldFlinch) continue;
                Vector3 away = Flat(e.Pos - b.origin);
                away = away.sqrMagnitude > .0001f ? away.normalized : b.aim;
                e.knock = away * (RoarKnock / KnockSeconds);
                if (bleed) e.ApplyBleed(bleedDps, BrokenRanksSeconds);
                if (shaken) Forks.Expose(e, "shaken", 1.3f, 3f, true);
                if (Vector3.Dot(away, forward) > .52f) KnightFxFork.RoarDust4(e.Pos, away, first);
#if GM_SANDBOX
                lifted = true;
#endif
                b.Count(e);
            }
#if GM_SANDBOX
            if (!lifted && b.previewAt is Vector3 roarAt) KnightFxFork.RoarDust4(roarAt, b.aim, first);
#endif
        }

        static void OnKillCry(Enemy e)
        {
            var cry = Battle.Build.Owned("warcry");
            if (!Forks.A(cry) || !CryActive) return;
            if (Hero.I) KnightFxFork.BloodlustBreath4(Hero.I, false);
            var r = For(cry);
            float add = Mathf.Min(r.cry.perKill, r.cry.maxExtra - cryBonus);
            if (add <= 0f) return;
            cryBonus += add;
            cryUntil += add;
        }

        static void TickBoneCry(Hero h, float dt)
        {
            if (HeroKit.Current != HeroKit.Knight || HeroKit.OldKnight) return;
            if (gardens.Count > 0) TickGardens(Time.time);
            var cry = Battle.Build.Owned("warcry");
            if (Forks.B(cry) && cryUntil > 0f)
            {
                cryUntil = cryBonus = cryBoost = 0f;
                secondWindCry = null;
            }
            if (Forks.A(cry) && CryActive)
            {
                if (Forks.Has("warcry.a.charge")) Forks.Haste("charge", 1.2f, .25f);
                if (Forks.Has("warcry.a.bloodup")) Forks.Quicken("bloodup", 1.3f, .25f);
            }
            if (secondWindCry != null && Time.time >= cryUntil)
            {
                bool repeat = cry == secondWindCry && Forks.A(cry) && Forks.Has("warcry.a.secondwind");
                secondWindCry = null;
                if (repeat)
                {
                    var at = h.transform.position;
                    Sound(cry.def.id, at, "harvest");
                    Forks.SideSound(cry, at);
                    StaggerCry(h, at, h.transform.forward, secondWindReach, For(cry).staggerSeconds);
                    KnightFxFork.BloodlustBreath4(h, false);
                }
            }

            float share = h.Hp / h.HpMax;
            bool crossed = lifeShareKnown && previousLifeShare >= LastStandThreshold && share < LastStandThreshold;
            previousLifeShare = share;
            lifeShareKnown = true;
            if (crossed) TryLastStand(h, cry);
        }

        internal static void WarCryLifeLost(Hero h, float previousHp)
        {
            if (HeroKit.Current != HeroKit.Knight || HeroKit.OldKnight || !Abilities.On || !Battle.I || Battle.I.over || !Horde.I) return;
            float share = h.Hp / h.HpMax;
            previousLifeShare = share;
            lifeShareKnown = true;
            if (previousHp >= h.HpMax * LastStandThreshold && share < LastStandThreshold)
                TryLastStand(h, Battle.Build?.Owned("warcry"));
        }

        static void TryLastStand(Hero h, OwnedSkill cry)
        {
            if (h.Hp > 0f && Forks.B(cry) && Forks.Has("warcry.b.laststand")) LastStand(h, cry);
        }

        static void LastStand(Hero h, OwnedSkill cry)
        {
            var at = h.transform.position;
            var b = new Blow(h, cry, at, h.transform.forward);
            cry.cd = cry.lastCdTotal = CommandingRoarEvery(cry);
            Battle.Build.lastSkillId = cry.def.id;
            Battle.Build.lastSkillDamage = b.power;
            SandboxCastTrace.Cast(cry.def.id);
            AutoPilotStep8Knight.BeforeHit(h, cry);
            h.AutomaticTechnique(() => Cry(b));
            AutoPilotStep8Knight.AfterHit(h, cry, b.foes?.Count ?? 0);
        }
    }
}
