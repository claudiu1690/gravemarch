using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Techniques
    {
        const float DeepMarkPin = 1.2f, OpenGuardSeconds = 12f;
        const float BlackLaneWidth = 1.2f, BlackLaneSeconds = 4f, BlackLaneTick = .25f, LongLaneReach = 1.5f;
        const float ChokingSlow = .35f, ChokingSeconds = .5f, SmoulderTickPower = .125f;
        const float LongLeapFar = 18f, LongLeapCooldown = .6f, CleanCutCooldown = .5f;
        const float DreadRadius = 4f, DreadStagger = .8f, CraterThrow = 3f;
        const int LeapAgainHits = 5;
        internal const float LeapProtectionTail = .5f;

        const float WideDoomRadius = 6f, DoomWeightStagger = .5f;
        const float SentenceStep = .08f, SentenceMax = .8f, SentenceBeat = 1f, DueHeal = .06f;
        const int SentenceColumnLimit = 5, DoomSpreadVisualLimit = 5;
        const float DoomSpreadLaunchHeight = 1.86f, DoomSpreadReceiveHeight = .39f, DoomSpreadRise = .84f;

        internal const float ReapingArc = 120f;
        internal const int ReapingTargets = 5, KillCountLimit = 3;
        const float LastCutThrow = 2.4f, BloodTrailReach = 4f, HamstringSlow = .3f;
        const float QuickenedSpeed = 1.2f, QuickenedSeconds = 4f, ReapingHoldSlack = .05f;
        const float ThrowFlinchSeconds = .32f, KnockImpulseSeconds = .18f;

        static readonly Dictionary<Enemy, float> thrustMarks = new();
        static readonly List<SpreadingDoom> doomChains = new();
        static readonly Dictionary<Enemy, List<FlurryBleed>> flurryBleeds = new();
        static readonly List<Enemy> expiredHexMarks = new();
        static DeathSentence sentence;
        static ReapingFlurry reaping;
        static float nextMarkCleanup;

        static class HexBloodForkEvents
        {
            static HexBloodForkEvents()
            {
                Forks.Killed += HexBloodKilled;
                Forks.Ticked += TickHexBlood;
                Forks.BattleStarted += ResetHexBlood;
            }

            internal static void Subscribe() { }
        }

        static void ResetHexBlood()
        {
            thrustMarks.Clear();
            doomChains.Clear();
            flurryBleeds.Clear();
            if (sentence != null) KnightFxFork.DoomColumnEnd3(sentence);
            sentence = null;
            reaping = null;
            nextMarkCleanup = 0f;
        }

        static void HexBloodKilled(Enemy foe)
        {
            if (thrustMarks.Remove(foe, out float until) && Time.time < until && foe.Cursed &&
                Forks.Has("markingthrust.a.surekill"))
            {
                var thrust = Battle.Build.Owned("markingthrust");
                if (Forks.A(thrust)) thrust.cd = 0f;
            }
            if (reaping != null && reaping.Live && reaping.bonus < KillCountLimit && Forks.Has("rendingflurry.b.killcount"))
                reaping.bonus++;
            PassFlurryBleed(foe);
        }

        static void TickHexBlood(Hero hero, float dt)
        {
            if (reaping != null && !reaping.Live) reaping = null;
            if (Time.time >= nextMarkCleanup)
            {
                nextMarkCleanup = Time.time + 1f;
                ExpireHexMarks(thrustMarks);
                for (int i = doomChains.Count - 1; i >= 0; i--)
                {
                    var chain = doomChains[i];
                    ExpireHexMarks(chain.marks);
                    if (chain.marks.Count == 0) doomChains.RemoveAt(i);
                }
            }

            var active = sentence;
            if (active == null) return;
            if (!active.foe || !active.foe.Alive || Time.time >= active.until && !Forks.Has("doomingblow.b.noreprieve"))
            {
                EndSentence();
                return;
            }
            if (Time.time < active.nextBeat) return;

            if (Forks.Has("doomingblow.b.noreprieve"))
            {
                active.foe.ApplyCurse(active.curse);
                active.until = Time.time + active.curse;
            }
            float elapsed = Time.time - active.started;
            active.nextBeat = active.started + (Mathf.Floor(elapsed / SentenceBeat) + 1f) * SentenceBeat;
            float bonus = Mathf.Min(SentenceMax, Mathf.Floor(elapsed / SentenceBeat) * SentenceStep);
            Forks.Expose(active.foe, "deathsentence", 1f + bonus, Mathf.Min(active.until - Time.time, active.nextBeat - Time.time + .25f), false);
            int visible = Mathf.Min(SentenceColumnLimit, 1 + Mathf.FloorToInt(elapsed / (2f * SentenceBeat)));
            while (active.strands < visible)
            {
                KnightFxFork.DoomColumn3(active.foe, active, active.strands, active.first);
                active.strands++;
            }
        }

        static void ExpireHexMarks(Dictionary<Enemy, float> marks)
        {
            foreach (var mark in marks)
                if (!mark.Key || !mark.Key.Alive || Time.time >= mark.Value) expiredHexMarks.Add(mark.Key);
            foreach (var foe in expiredHexMarks) marks.Remove(foe);
            expiredHexMarks.Clear();
        }

        internal static float ThrustReach(OwnedSkill skill) =>
            Reach(skill) * (Forks.B(skill) && skill.side.Contains("markingthrust.b.longlane") ? LongLaneReach : 1f);

        static void Thrust(Blow b)
        {
            HexBloodForkEvents.Subscribe();
            var skill = b.skill;
            Sound(skill.def.id, b.origin, "witchmark");
            bool first = KnightFxFork.BeginCast3(b.hero, skill, b.origin);
            var rule = For(skill);
            b.reach = ThrustReach(skill) * Stats.Area;
            bool blackLane = Forks.B(skill);
            if (Forks.A(skill))
                b.hero.AtWeaponContact(pose =>
                {
                    if (!b.hero.TryKnightBlade(out _, out var tip))
                    {
                        if (!pose.valid) return;
                        tip = pose.head;
                    }
                    Vector3 forward = Flat(b.hero.transform.forward).normalized;
                    float front = Vector3.Dot(tip - b.hero.transform.position, forward);
                    KnightFx.MarkingTip(tip + forward * Mathf.Max(0f, .48f - front), forward);
                });
            var list = Contacts(b.origin + b.aim * (.5f * b.reach), .5f * b.reach + 1f, b.aim);
            list.Sort((a, c) => Vector3.Dot(a.Pos - c.Pos, b.aim).CompareTo(0f));
            var right = Vector3.Cross(Vector3.up, b.aim);
            var visualHits = new List<Enemy>();
            foreach (var foe in list)
            {
                var d = Flat(foe.Pos - b.origin);
                float along = Vector3.Dot(d, b.aim);
                if (along < 0f || along > b.reach + foe.Radius ||
                    Mathf.Abs(Vector3.Dot(right, d)) > rule.lineWidth * .5f + foe.Radius) continue;
                bool deep = visualHits.Count == 0 && Forks.A(skill);
                float curse = rule.curseSeconds * (deep ? rule.deepMark.curse : 1f);
                bool pin = deep && Forks.Has("markingthrust.a.pinned");
                if (deep && Targetable(foe) && Forks.Has("markingthrust.a.surekill")) thrustMarks[foe] = Time.time + curse;
                if (!Hit(b, foe, b.origin, b.power * (deep ? rule.deepMark.damage : 1f), stagger: pin,
                    knock: rule.knock, curse: curse, stop: pin ? DeepMarkPin : 0f)) continue;
                if (deep)
                {
                    if (pin && foe.state == Enemy.State.Flinch && foe.staggerUntil == Time.time + DeepMarkPin)
                        foe.timer = Mathf.Max(foe.timer, DeepMarkPin);
                    KnightFxFork.ThrustStar3(foe.MarkerPoint, first);
                    if (foe.Alive && Forks.Has("markingthrust.a.openguard"))
                        Forks.CritMark(foe, "openguard", OpenGuardSeconds, "cleave");
                }
                visualHits.Add(foe);
            }
            b.Hold(firstOnly: true);
            if (!Forks.A(skill))
            {
                b.hero.AtWeaponContact(pose =>
                {
                    if (!b.hero.TryKnightBlade(out _, out var start))
                        start = pose.valid ? pose.head : b.origin + b.aim * .72f + Vector3.up;
                    float front = Vector3.Dot(start - b.hero.transform.position, b.aim);
                    start += b.aim * Mathf.Max(0f, .68f - front);
                    if (blackLane) KnightFxFork.ThrustStreak3(start, b.aim);
                    else KnightFxFork.BaseThrust3(start, b.aim);
                });
            }
            KnightFx.Hits(KnightFx.Thrust, visualHits, b.origin, b.aim);
#if GM_SANDBOX
            if (visualHits.Count == 0 && b.previewAt is Vector3 thrustAt && Forks.A(skill))
                KnightFxFork.ThrustStar3(thrustAt + Vector3.up * 1.15f, first);
#endif

            if (!blackLane) return;
            KnightFxFork.BlackLane3(b.origin, b.aim, b.reach);
            b.hero.StartCoroutine(TickBlackLane(b, right, rule.curseSeconds));
        }

        static IEnumerator TickBlackLane(Blow b, Vector3 right, float curse)
        {
            var foes = new List<Enemy>();
            float halfWidth = BlackLaneWidth * .5f;
            float started = Time.time;
            int ticks = Mathf.RoundToInt(BlackLaneSeconds / BlackLaneTick);
            for (int tick = 1; tick <= ticks; tick++)
            {
                float at = started + tick * BlackLaneTick;
                while (Time.time < at && b.Live) yield return null;
                if (!b.Live || !Horde.I || !Forks.B(b.skill)) yield break;

                bool slow = Forks.Has("markingthrust.b.chokingsoot");
                bool burn = tick % 2 == 0 && Forks.Has("markingthrust.b.smoulder");
                foes.Clear();
                foreach (var foe in Enemy.All)
                {
                    if (!foe.Alive) continue;
                    Vector3 delta = Flat(foe.Pos - b.origin);
                    float along = Vector3.Dot(delta, b.aim);
                    if (along < 0f || along > b.reach || Mathf.Abs(Vector3.Dot(delta, right)) > halfWidth) continue;
                    foes.Add(foe);
                }
                foreach (var foe in foes)
                {
                    if (!foe.Alive) continue;
                    bool newlyCursed = !foe.Cursed;
                    using (FxPool.SuppressKnightImpact()) foe.ApplyCurse(curse);
                    if (newlyCursed && foe.Cursed)
                        FxPool.PlayOwnedKnight("markingthrust.foe", foe.MarkerPoint, Quaternion.LookRotation(b.aim),
                            Vector3.one * .60f, .20f, null);
                    if (slow) foe.ApplySlow(ChokingSlow, ChokingSeconds);
                }
                if (!burn) continue;
                using var impact = FxPool.SuppressKnightImpact();
                b.hero.AutomaticTechnique(() =>
                {
                    foreach (var foe in foes)
                        if (Targetable(foe)) Skills.HitOne(foe, b.origin, b.power * SmoulderTickPower, b.skill, false, 0f, 0f, 0, 0f);
                });
            }
        }

        internal static float LeapFar(OwnedSkill skill) => Forks.B(skill) ? LongLeapFar : ((Rule)Tracks["headsmansleap"]).trigger;
        internal static float LeapCooldown(OwnedSkill skill) => (Every(skill) ?? 0f) * (Forks.B(skill) ? LongLeapCooldown : 1f);
        internal static bool CaptainOrLord(Enemy foe) => foe.kind.captain || foe.kind.boss;

        static void Landing(Blow b)
        {
            Sound("headsmansleap.land", b.origin, "hit.heavy");
            bool a = Forks.A(b.skill), longLeap = Forks.B(b.skill);
            if (!longLeap) KnightFxFork.BeginCast3(b.hero, b.skill, b.origin);
            var rule = For(b.skill);
            float knock = longLeap && Forks.Has("headsmansleap.b.crater") ? CraterThrow : rule.knock;
            var visualHits = new List<Enemy>();
            bool killed = false;
            foreach (var foe in Contacts(b.origin, b.reach, b.aim))
            {
                float power = b.power * (a && foe.Cursed ? rule.leap.cursedMultiplier : 1f);
                if (!Hit(b, foe, b.origin, power, true, knock, curse: rule.curseSeconds, stop: rule.staggerSeconds)) continue;
                visualHits.Add(foe);
                killed |= !foe.Alive;
            }
            b.hero.AtWeaponContact(pose =>
            {
                Vector3 landing = Hero.KnightPlant(pose, b.origin, b.aim);
                ShakeContact(b.skill, landing, amount: a || longLeap ? 1f : null);
                b.Hold();
                if (a || longLeap) KnightFxFork.LeapImpact3(b.hero.transform.position, landing, b.aim, longLeap);
                else KnightFx.LeapLanding(landing, b.aim, b.reach);
                if (!longLeap) KnightFx.Hits(KnightFx.Leap, visualHits, landing, b.aim);
#if GM_SANDBOX
                if (!a && !longLeap && visualHits.Count == 0 && b.previewAt.HasValue)
                    KnightFx.PreviewHit(KnightFx.Leap, b.origin, b.aim);
#endif
            });

            if (longLeap && visualHits.Count >= LeapAgainHits && Forks.Has("headsmansleap.b.leapagain"))
                b.skill.cd = 0f;
            if (!a || !killed) return;
            if (Forks.Has("headsmansleap.a.cleancut"))
            {
                float elapsed = b.skill.lastCdTotal - b.skill.cd;
                b.skill.lastCdTotal *= CleanCutCooldown;
                b.skill.cd = Mathf.Max(0f, b.skill.lastCdTotal - elapsed);
            }
            if (Forks.Has("headsmansleap.a.dread"))
                foreach (var foe in Contacts(b.origin, DreadRadius, b.aim))
                {
                    if (CaptainOrLord(foe) || Flat(foe.Pos - b.origin).sqrMagnitude > DreadRadius * DreadRadius) continue;
                    if (visualHits.Contains(foe) && foe.state == Enemy.State.Flinch &&
                        foe.staggerUntil == Time.time + rule.staggerSeconds)
                    {
                        foe.timer = DreadStagger;
                        foe.staggerUntil = Time.time + DreadStagger;
                        foe.StartCoroutine(EndStagger(foe, foe.staggerUntil));
                    }
                    else foe.Stagger(DreadStagger);
                }
        }

        sealed class ReapingFlurry
        {
            internal Blow blow;
            internal bool first;
            internal float castStart;
            internal int cuts, bonus;
            internal bool Live => blow.Live && blow.hero.KnightCastStart == castStart && blow.hero.state == Hero.State.Cast;
        }

        static void Flurry(Blow b)
        {
            HexBloodForkEvents.Subscribe();
            var s = b.skill;
            var rule = For(s);
            Sound(s.def.id, b.origin, "harvest");
            bool first = KnightFxFork.BeginCast3(b.hero, s, b.origin);
            var sweep = Forks.B(s) ? new ReapingFlurry { blow = b, first = first, castStart = b.hero.KnightCastStart, cuts = Cuts(s) } : null;
            if (sweep != null) reaping = sweep;
            b.hero.ShowFlurryTrail(b.reach, index =>
            {
                if (!b.Live) return;
                using var impact = FxPool.SuppressKnightImpact();
                int lastContact = b.hero.CurrentTake.more.Length;
                if (sweep != null)
                {
                    b.hero.AutomaticTechnique(() => ReapingContact(sweep, index, index == lastContact));
                    return;
                }

                if (Forks.A(s)) KnightFxFork.DeepCut3(b.hero, b.origin, b.aim, index, first);
                else b.hero.ShowKnightFlurryFx(b.hero.KnightCastStart, index);
                int cuts = Cuts(s);
                b.hero.AutomaticTechnique(() =>
                {
                    bool final = index >= lastContact && index + 1 >= cuts;
                    if (final) b.TrackHold();
                    Cut(b, b.aim, index, rule.angle, rule.limit, first, visualContact: true);
                    if (final) b.Hold();
                });
                if (index != lastContact) return;
                for (int i = index + 1; i < cuts; i++)
                {
                    int bonus = i;
                    b.Later((i - index) * rule.flurry.interval,
                        () =>
                        {
                            bool final = bonus == cuts - 1;
                            if (final) b.TrackHold();
                            Cut(b, b.aim, bonus, rule.angle, rule.limit, first, visualContact: false);
                            if (final) b.Hold();
                        });
                }
                b.hero.HoldTechnique((cuts - index - 1) * rule.flurry.interval);
            });
        }

        static void ReapingContact(ReapingFlurry sweep, int index, bool followUp)
        {
            if (!sweep.Live)
            {
                if (reaping == sweep) reaping = null;
                return;
            }
            var b = sweep.blow;
            var centre = b.hero.transform.position;
            Vector3 aim = Quaternion.AngleAxis(index * (360f / sweep.cuts), Vector3.up) * b.aim;
            KnightFxFork.ReapingCut3(centre, aim, sweep.first);
            if (index + 1 >= sweep.cuts + sweep.bonus) b.TrackHold();
            var struck = Cut(b, aim, index, ReapingArc, ReapingTargets, first: false, visualContact: true);
            if (index + 1 >= sweep.cuts + sweep.bonus)
            {
                b.Hold();
                if (reaping == sweep) reaping = null;
                if (Forks.Has("rendingflurry.b.lastcut"))
                {
                    foreach (var foe in struck)
                    {
                        if (!foe.Alive || foe.Immovable) continue;
                        if (foe.state != Enemy.State.Flinch) foe.Stagger(ThrowFlinchSeconds);
                        if (foe.state != Enemy.State.Flinch) continue;
                        Vector3 away = Flat(foe.Pos - centre);
                        foe.knock = (away.sqrMagnitude > .01f ? away.normalized : aim) * (LastCutThrow / KnockImpulseSeconds);
                    }
                }
                if (Forks.Has("rendingflurry.b.quickened")) Forks.Fury("quickened", QuickenedSpeed, QuickenedSeconds);
                return;
            }
            if (!followUp) return;

            float interval = For(b.skill).flurry.interval;
            b.hero.HoldTechnique(interval + ReapingHoldSlack);
            b.Later(interval, () => ReapingContact(sweep, index + 1, followUp: true));
        }

        static List<Enemy> Cut(Blow b, Vector3 aim, int index, float arc, int limit, bool first, bool visualContact)
        {
            var p = b.hero.transform.position;
            var visualHits = new List<Enemy>();
            var rule = For(b.skill);
            bool deep = Forks.A(b.skill);
            bool open = deep && Forks.Has("rendingflurry.a.openartery");
            var contacts = Contacts(p, b.reach, aim, arc, limit, rule.meleePadding);
            foreach (var foe in contacts)
            {
                if (!Targetable(foe)) continue;
                if (deep) KnightFxFork.FlurrySpatter3(foe.MarkerPoint, aim, first);
                if (open && (foe.Bleeding || flurryBleeds.ContainsKey(foe))) RipOpen(b, foe);
                if (visualContact) visualHits.Add(foe);
                if (!foe.Alive)
                {
                    b.Count(foe);
                    continue;
                }
                float hp = foe.hp;
                if (!Hit(b, foe, p, b.power) || !foe.Alive || hp <= foe.hp) continue;
                float seconds = deep ? rule.flurry.masteryDuration : rule.flurry.duration;
                ApplyFlurryBleed(b, foe, (hp - foe.hp) * rule.flurry.bleed / rule.flurry.duration, Time.time + seconds);
            }
            if (visualContact && Forks.Side(b.skill) == ForkSide.None)
                KnightFx.Hits(KnightFx.Flurry, visualHits, p, aim, index,
                    alreadyShown: b.flurryVisualFoes ??= new HashSet<Enemy>(), repeat: true);
#if GM_SANDBOX
            if (contacts.Count == 0 && b.previewAt is Vector3 flurryAt)
            {
                if (deep) KnightFxFork.FlurrySpatter3(flurryAt + Vector3.up * 1.15f, aim, first);
                else if (visualContact && !Forks.B(b.skill)) KnightFx.PreviewHit(KnightFx.Flurry, flurryAt, aim, index);
            }
#endif
            return visualHits;
        }

        sealed class FlurryBleed
        {
            internal Blow blow;
            internal float dps, until;
        }

        static void ApplyFlurryBleed(Blow b, Enemy foe, float dps, float until)
        {
            if (!flurryBleeds.TryGetValue(foe, out var wounds)) flurryBleeds[foe] = wounds = new List<FlurryBleed>();
            var wound = new FlurryBleed { blow = b, dps = dps, until = until };
            wounds.Add(wound);
            float seconds = until - Time.time;
            if (!foe.Bleeding || foe.bleedDps == 0f) foe.ApplyBleed(0f, seconds);
            if (Forks.A(b.skill) && Forks.Has("rendingflurry.a.hamstring")) foe.ApplySlow(HamstringSlow, seconds);
            foe.StartCoroutine(CutBleed(foe, wound, wounds));
        }

        static IEnumerator CutBleed(Enemy foe, FlurryBleed wound, List<FlurryBleed> wounds)
        {
            var b = wound.blow;
            while (wound.until > Time.time && b.Live && foe.Alive)
            {
                yield return null;
                if (!b.Live || !foe.Alive || !wounds.Contains(wound)) break;
                if (!foe.Bleeding && wound.until > Time.time) foe.ApplyBleed(0f, wound.until - Time.time);
                float dt = Mathf.Clamp(wound.until - (Time.time - Time.deltaTime), 0f, Time.deltaTime);
                if (dt > 0f) DealFlurryBleed(b, foe, dt * wound.dps);
            }
            wounds.Remove(wound);
            if (wounds.Count == 0 && flurryBleeds.TryGetValue(foe, out var current) && current == wounds)
                flurryBleeds.Remove(foe);
        }

        static void RipOpen(Blow b, Enemy foe)
        {
            float damage = foe.Bleeding ? foe.bleedDps * (foe.bleedUntil - Time.time) : 0f;
            foe.bleedDps = foe.bleedUntil = 0f;
            if (flurryBleeds.Remove(foe, out var wounds))
            {
                foreach (var wound in wounds) damage += wound.dps * Mathf.Max(0f, wound.until - Time.time);
                wounds.Clear();
            }
            if (damage > 0f) DealFlurryBleed(b, foe, damage);
        }

        static void DealFlurryBleed(Blow b, Enemy foe, float damage)
        {
            if (foe.StoreBlocksDamage(damage)) return;
            foe.SubtractHealth(damage);
            Battle.ReportDamage(b.skill.def.name, damage);
            if (Battle.Build.Dominion(Domain.Blood, 3))
            {
                b.hero.Heal(damage * DomainRules.BleedHeal);
                Battle.Build.LogBonus(Domain.Blood, 3, "healing from Bleed");
            }
            if (foe.hp > 0f) return;
            Enemy.BleedKills++;
            foe.Die(foe.Pos - foe.transform.forward);
        }

        static void PassFlurryBleed(Enemy foe)
        {
            if (!flurryBleeds.Remove(foe, out var wounds) ||
                !Forks.Has("rendingflurry.a.bloodtrail") || !Horde.I) return;
            Enemy nearest = null;
            float nearestSq = BloodTrailReach * BloodTrailReach;
            foreach (var other in Enemy.All)
            {
                if (!other.Alive || other == foe) continue;
                float dist = Flat(other.Pos - foe.Pos).sqrMagnitude;
                if (dist > nearestSq) continue;
                nearest = other;
                nearestSq = dist;
            }
            if (!nearest) return;
            foreach (var wound in wounds)
                if (wound.blow.Live && wound.until > Time.time)
                    ApplyFlurryBleed(wound.blow, nearest, wound.dps, wound.until);
        }

        sealed class SpreadingDoom
        {
            internal readonly Dictionary<Enemy, float> marks = new();
            internal readonly HashSet<int> seen = new();
            internal bool first;
        }

        sealed class DeathSentence
        {
            internal Enemy foe;
            internal float started, until, nextBeat, curse;
            internal int strands;
            internal bool first;
        }

        static void Doom(Blow b)
        {
            HexBloodForkEvents.Subscribe();
            var s = b.skill;
            var rule = For(s);
            var target = aimedFoe && Targetable(aimedFoe) && Flat(aimedFoe.Pos - b.origin).magnitude <= b.reach + 1f ? aimedFoe : null;
            if (!target)
                foreach (var foe in Contacts(b.origin, b.reach, b.aim))
                    if (!target || Special(foe) && !Special(target) || Special(foe) == Special(target) && foe.hp > target.hp) target = foe;
            aimedFoe = null;
            Sound(s.def.id, b.origin, "hit.heavy");
            if (!target)
            {
#if GM_SANDBOX
                if (b.previewAt is Vector3 doomAt)
                {
                    bool previewFirst = KnightFxFork.BeginCast3(b.hero, s, b.origin);
                    var side = Forks.Side(s);
                    KnightFxFork.PreviewDoom3(doomAt, b.aim, side, previewFirst);
                    if (side == ForkSide.A)
                        b.Later(.18f, () => KnightFxFork.DoomSpread3(doomAt + Vector3.up * DoomSpreadLaunchHeight,
                            doomAt + Vector3.up * (DoomSpreadLaunchHeight + DoomSpreadRise), previewFirst));
                    else if (side == ForkSide.B)
                        b.Later(.24f, () => KnightFxFork.DoomExecution3(doomAt, previewFirst));
                }
#endif
                return;
            }

            bool first = KnightFxFork.BeginCast3(b.hero, s, b.origin);
            float curse = DoomCurse(s);
            bool spreading = Forks.A(s);
            bool deathSentence = Forks.B(s);
            if (spreading)
            {
                var chain = new SpreadingDoom { first = first };
                chain.seen.Add(target.serial);
                chain.marks[target] = Time.time + curse;
                doomChains.Add(chain);
            }
            else if (deathSentence)
            {
                if (sentence?.foe == target) KnightFxFork.DoomColumnEnd3(sentence);
                else EndSentence();
                sentence = new DeathSentence
                {
                    foe = target, started = Time.time, until = Time.time + curse, nextBeat = Time.time + SentenceBeat,
                    curse = curse, first = first
                };
            }

            bool lord = target.kind.boss;
            Forks.CritMark(target, "doomingblow", float.PositiveInfinity, s.def.id);
            try
            {
                if (!Hit(b, target, b.origin, b.power, !lord,
                    stop: lord ? 0f : rule.staggerSeconds, curse: curse)) return;
            }
            finally { Forks.CritMark(target, "doomingblow", 0f, s.def.id); }
            ShakeContact(s, target.Pos, b.aim);
            b.Hold();
            if (!deathSentence) KnightFxFork.DoomBaseImpact3(b.hero, target, first);
            else if (target.Alive) KnightFxFork.DoomExecution3(target.Pos, first);
            if (target.Alive)
            {
                if (spreading || deathSentence)
                    KnightFxFork.DoomColumn3(target, deathSentence ? sentence : null, 0, first,
                        deathSentence ? float.PositiveInfinity : curse);
                else KnightFxFork.DoomBaseColumn3(target, curse, first);
                if (deathSentence && sentence != null)
                {
                    Forks.Expose(target, "deathsentence", 1f, 0f, false);
                    sentence.strands = 1;
                }
            }
            AutoPilotStep8Knight.DoomHit(Special(target));
        }

        static void EndSentence(bool detonated = false)
        {
            if (sentence == null) return;
            Forks.Expose(sentence.foe, "deathsentence", 1f, 0f, false);
            KnightFxFork.DoomColumnEnd3(sentence, detonated ? 0f : .6f);
            sentence = null;
        }

        static void SpreadDoom(Enemy foe, Rule rule, SpreadingDoom chain)
        {
            Vector3 from = foe.Pos + Vector3.up * DoomSpreadLaunchHeight;
            KnightFxFork.DoomSpread3(from, from + Vector3.up * DoomSpreadRise, chain.first);
            float radius = Forks.Has("doomingblow.a.widedoom") ? WideDoomRadius : rule.doom.spreadRadius;
            bool chained = Forks.Has("doomingblow.a.unending");
            bool weight = Forks.Has("doomingblow.a.doomsweight");
            int n = 0;
            foreach (var other in Contacts(foe.Pos, radius, Vector3.forward))
            {
                if (!chain.seen.Add(other.serial)) continue;
                using (FxPool.SuppressKnightImpact()) other.ApplyCurse(rule.doom.spreadCurse);
                if (weight && !CaptainOrLord(other)) other.Stagger(DoomWeightStagger);
                if (chained) chain.marks[other] = Time.time + rule.doom.spreadCurse;
                if (n < DoomSpreadVisualLimit)
                {
                    Vector3 to = other.MarkerPoint + Vector3.up * DoomSpreadReceiveHeight;
                    KnightFxFork.DoomSpread3(from, to, chain.first);
                    KnightFxFork.DoomColumn3(other, null, 0, chain.first, rule.doom.spreadCurse);
                }
                n++;
            }
            chain.first = false;
            AutoPilotStep8Knight.DoomSpread(n);
        }

        static void OnKillDoom(Enemy foe)
        {
            var doom = Battle.Build.Owned("doomingblow");
            if (Forks.B(doom) && sentence?.foe == foe)
            {
                bool active = Time.time < sentence.until || Forks.Has("doomingblow.b.noreprieve");
                if (active) KnightFxFork.DoomExecution3(foe.Pos, sentence.first);
                EndSentence(detonated: active);
                if (active && Forks.Has("doomingblow.b.next")) doom.cd = 0f;
                if (active && Hero.I && Forks.Has("doomingblow.b.headsmansdue")) Hero.I.Heal(Hero.I.HpMax * DueHeal);
            }
            if (!Forks.A(doom) || !foe.Cursed) return;
            for (int i = doomChains.Count - 1; i >= 0; i--)
            {
                var chain = doomChains[i];
                if (chain.marks.Remove(foe, out float until) && Time.time < until) SpreadDoom(foe, For(doom), chain);
                if (chain.marks.Count == 0) doomChains.RemoveAt(i);
            }
        }
    }
}
