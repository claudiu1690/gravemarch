using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class RuneHooks
    {
        internal const string StillWinter = "stillwinter", BreakingIce = "breakingice",
            FirstBlow = "firstblow", BlackDraught = "blackdraught", RedPact = "redpact",
            OpenWound = "openwound", MarrowCrown = "marrowcrown", Ossuary = "ossuary";

        const float StillDelay = .5f, StillGrowth = 2f, StillPulse = 1f;
        internal const float StillStart = 2.5f, StillEnd = 5f;
        const float RollReach = 1.4f, PactShare = .25f, WoundShare = .5f;
        // review R2 (2026-12-09): The flask opens a window for Curse on hit.
        const float DraughtSeconds = 6f, DraughtFadeSeconds = .35f;
        const float CrownReach = 3f, CrownRecovery = 1.5f, ShardSpeed = 30f;

        static readonly HashSet<string> shown = new();
        static readonly HashSet<int> rolledThrough = new();
        static readonly List<Enemy> nearby = new();
        static readonly Enemy[] winterBites = new Enemy[RuneEffects.WinterBiteLimit];
        static readonly List<Enemy> rollingFoes = new();
        static readonly List<Shard> shards = new();
        static float stillFor, nextFrost, nextCrown, draughtUntil, draughtFadeUntil;
        static bool iceRoll;
        static float CurseSeconds => ((Techniques.Rule)Techniques.Tracks["markingthrust"]).curseSeconds;

        struct Shard
        {
            public Enemy target;
            public int serial;
            public Vector3 start, position;
            public float damage, expires;
            public FxPool.RuneLease visual;
        }

        static RuneHooks()
        {
            Forks.BattleStarted += Reset;
            Forks.Rolled += Rolled;
            Forks.FlaskDrunk += FlaskDrunk;
            Setups.PenitentBigKill += FlaskDrunk;
            Forks.Ticked += Tick;
            XpShards.PickedUp += PickedUpXpShard;
            SorcererFx.Played += RuneEffects.BloodStaffBolt;
        }

        internal static void Subscribe() { }

        static bool Fighting(Hero hero) => hero && !hero.Dead && Battle.I && !Battle.I.over && Horde.I;

        static void Reset()
        {
            shown.Clear();
            rolledThrough.Clear();
            iceRoll = false;
            StopWinter();
            nextCrown = 0f;
            draughtUntil = draughtFadeUntil = 0f;
            foreach (var shard in shards) shard.visual.Stop();
            shards.Clear();
            RuneEffects.StopDrip();
            RuneEffects.StopStaffBolts();
        }

        static void Announce(string id, bool oncePerBattle = true)
        {
            if (!oncePerBattle || shown.Add(id))
                GameEvents.Banner?.Invoke(RuneBook.Find(id).ShortName.ToUpperInvariant(), "");
        }

        internal static void FoeHit(Enemy foe, float amount, string source)
        {
            if (amount <= 0f) return;
            if (AutoPilot.SorcererMarchRequested) AutoPilot.I?.RecordSorcererDamage(foe, source, amount);
            bool first = !foe.RuneFirstHit;
            foe.RuneFirstHit = true;
            var hero = Hero.I;
            if (!Fighting(hero)) return;
            bool firstBlow = first && RuneBook.Has(FirstBlow);
            // review R2 (2026-12-09): Weapon and skill damage both reach this hook through Enemy.Hurt.
            if (firstBlow || Time.time < draughtUntil) foe.ApplyCurse(CurseSeconds);
            if (firstBlow)
            {
                RuneEffects.FirstBlow(foe);
                Announce(FirstBlow);
            }
            // Both the ordinary Bleed and the Flurry Bleed tick paths deal damage without calling Hurt.
            if (hero.Hp < hero.HpMax * WoundShare && RuneBook.Has(OpenWound))
            {
                foe.ApplyBleed(.25f * Skills.Base(hero), 4f);
                Announce(OpenWound);
            }
        }

        internal static void ReportBleedDamage(Enemy foe, float damage)
        {
            if (AutoPilot.SorcererMarchRequested) AutoPilot.I?.RecordSorcererDamage(foe, "Bleed", damage);
            Battle.ReportDamage("Bleed", damage);
        }

        internal static void HeroHit(Hero hero, Enemy foe)
        {
            if (!Fighting(hero) || Time.time < nextCrown || !RuneBook.Has(MarrowCrown)) return;
            nextCrown = Time.time + CrownRecovery;
            Vector3 at = hero.transform.position;
            RuneEffects.MarrowCrown(at);
            Announce(MarrowCrown);
            float damage = Skills.Base(hero);
            Horde.I.Query(at, CrownReach, nearby);
            foreach (var target in nearby)
            {
                if (!target.Alive) continue;
                target.Hurt(damage, at, false, 0f, source: RuneBook.Find(MarrowCrown).ShortName);
                target.ApplyBrittle(4f);
            }
        }

        static void FlaskDrunk(Hero hero)
        {
            if (!Fighting(hero) || !RuneBook.Has(BlackDraught)) return;
            // review R2 (2026-12-09): Each drink refreshes the window and announces once.
            draughtUntil = Time.time + DraughtSeconds;
            RuneEffects.BlackDraught(hero);
            Announce(BlackDraught, oncePerBattle: false);
        }

        internal static float BlackDraughtGlow(Hero hero)
        {
            if (!hero || hero.Dead) return 0f;
            float remaining = Fighting(hero) ? draughtUntil - Time.time : draughtFadeUntil - Time.unscaledTime;
            return Mathf.Clamp01(remaining / DraughtFadeSeconds);
        }

        internal static void EndBlackDraught()
        {
            // review R2 (2026-12-09): End Curse on hit immediately and let the visible glow finish fading.
            float remaining = draughtUntil - Time.time;
            if (remaining <= 0f) return;
            draughtUntil = 0f;
            draughtFadeUntil = Time.unscaledTime + Mathf.Min(remaining, DraughtFadeSeconds);
        }

        internal static bool PactSlotted => RuneBook.Has(RedPact);
        internal static bool CanAffordPact(Hero hero) => hero.Hp > hero.HpMax * PactShare;

        internal static void SigilCast(Hero hero)
        {
            if (!PactSlotted) return;
            hero.sigilCd = 0f;
            hero.PactPaid = hero.HpMax * PactShare;
            float before = hero.Hp;
            hero.Hp -= hero.PactPaid;
            GameState.Hp = hero.Hp;
            Techniques.WarCryLifeLost(hero, before);
            Announce(RedPact);
        }

        internal static bool SigilCut(Hero hero)
        {
            if (hero.PactPaid <= 0f) return false;
            // This is a refund of the actual price, independent of healing modifiers and later max-life changes.
            hero.Hp = Mathf.Min(hero.HpMax, hero.Hp + hero.PactPaid);
            hero.PactPaid = 0f;
            GameState.Hp = hero.Hp;
            return true;
        }

        internal static void SigilRelease(Hero hero, Vector3 aim)
        {
            if (hero.PactPaid <= 0f) return;
            hero.PactPaid = 0f;
            RuneEffects.RedPact(hero.transform.position, aim);
        }

        static void Rolled(Hero hero, Vector3 direction)
        {
            iceRoll = Fighting(hero) && RuneBook.Has(BreakingIce);
            rolledThrough.Clear();
            StopWinter();
        }

        // Hero samples the movement inside Dodging, before its transition into normal movement.
        // Sweep the short motion segment so a slow frame can't skip a foe along the roll.
        internal static void RollMotion(Hero hero, Vector3 from)
        {
            if (!iceRoll || !Fighting(hero)) return;
            Vector3 to = hero.transform.position;
            Vector3 segment = to - from;
            segment.y = 0f;
            float lengthSq = segment.sqrMagnitude;
            Horde.I.Query((from + to) * .5f, RollReach + .5f * Mathf.Sqrt(lengthSq), rollingFoes);
            foreach (var foe in rollingFoes)
            {
                Vector3 offset = foe.Pos - from;
                offset.y = 0f;
                float along = lengthSq > 0f ? Mathf.Clamp01(Vector3.Dot(offset, segment) / lengthSq) : 0f;
                if (!foe.Alive || (offset - along * segment).sqrMagnitude > RollReach * RollReach ||
                    !rolledThrough.Add(foe.serial)) continue;
                if (foe.Frozen)
                {
                    foe.RuneThaw();
                    foe.Hurt(3f * Skills.Base(hero), from, false, 0f, source: RuneBook.Find(BreakingIce).ShortName);
                    RuneEffects.BreakingIce(foe.Pos);
                }
                else foe.ApplyChill(2);
                Announce(BreakingIce);
            }
        }

        internal static void Motion(Hero hero, bool moving)
        {
            bool fighting = Fighting(hero);
            if (moving || hero.RuneInMotion || !fighting) StopWinter();
            if (fighting && hero.Hp < hero.HpMax * WoundShare && RuneBook.Has(OpenWound)) RuneEffects.OpenWound(hero);
            else RuneEffects.StopDrip();
        }

        static void StopWinter()
        {
            stillFor = nextFrost = 0f;
            RuneEffects.StopWinter();
        }

        static void Tick(Hero hero, float dt)
        {
            if (!Fighting(hero))
            {
                RuneEffects.StopStaffBolts();
                return;
            }
            TickShards(dt);
            RuneEffects.TickStaffBolts();
            if (!RuneBook.Has(StillWinter) || hero.RuneInMotion)
            {
                StopWinter();
                return;
            }
            stillFor += dt;
            if (stillFor < StillDelay) return;
            float active = stillFor - StillDelay;
            float radius = Mathf.Lerp(StillStart, StillEnd, active / StillGrowth);
            Vector3 at = hero.transform.position;
            RuneEffects.StillWinter(at, radius);
            if (active < nextFrost) return;
            nextFrost += StillPulse;
            Horde.I.Query(at, radius, nearby);
            if (nearby.Count == 0) return;
            int eligible = 0;
            foreach (var foe in nearby)
            {
                bool wasFrozen = foe.Frozen;
                int stacks = foe.chill;
                float until = foe.chillUntil;
                foe.ApplyChill(1);
                if (wasFrozen || foe.Frozen || foe.chill == stacks && foe.chillUntil == until) continue;
                // Sample uniformly without allocating or changing the order of the gameplay pulse.
                int seat = eligible < winterBites.Length ? eligible : RuneEffects.StillWinterBiteSeat(eligible + 1);
                eligible++;
                if (seat < winterBites.Length) winterBites[seat] = foe;
            }
            RuneEffects.StillWinterSwell();
            for (int i = 0; i < Mathf.Min(eligible, winterBites.Length); i++)
            {
                RuneEffects.StillWinterBite(winterBites[i]);
                winterBites[i] = null;
            }
            Announce(StillWinter);
        }

        // Difficulty polish (2026-12-09)
        static void PickedUpXpShard(Hero hero)
        {
            if (!Fighting(hero) || !RuneBook.Has(Ossuary)) return;
            Vector3 origin = hero.transform.position;
            var target = Horde.I.Nearest(origin, DomainRules.ShardRange);
            if (!target) return;

            Vector3 from = origin + Vector3.up * .8f;
            Vector3 aim = target.Pos + Vector3.up * .8f - from;
            shards.Add(new Shard
            {
                target = target, serial = target.serial, start = from, position = from, damage = .6f * Skills.Base(hero),
                expires = Time.time + DomainRules.ShardRange / ShardSpeed + .12f,
                visual = RuneEffects.Ossuary(from, aim)
            });
            Announce(Ossuary);
        }

        static void TickShards(float dt)
        {
            for (int i = shards.Count - 1; i >= 0; i--)
            {
                var shard = shards[i];
                Vector3 target = shard.target ? shard.target.Pos + Vector3.up * .8f : shard.position;
                Vector3 aim = target - shard.position;
                bool expired = !shard.target || shard.target.serial != shard.serial || !shard.target.Alive || Time.time >= shard.expires;
                float travel = ShardSpeed * dt;
                if (!expired && aim.sqrMagnitude > travel * travel)
                {
                    shard.position = Vector3.MoveTowards(shard.position, target, travel);
                    if (shard.visual.Object)
                        shard.visual.Object.transform.SetPositionAndRotation(shard.position, Quaternion.LookRotation(aim));
                    shards[i] = shard;
                    continue;
                }
                shards.RemoveAt(i);
                shard.visual.Stop();
                if (!expired)
                    shard.target.Hurt(shard.damage, shard.start, false, 0f, source: RuneBook.Find(Ossuary).ShortName);
            }
        }
    }

    public partial class Hero
    {
        internal float PactPaid { get; set; }
        internal bool RuneInMotion => intent.move.sqrMagnitude > .0001f || state == State.Dodge || Stepping ||
            TechniqueCast && castSkill.def.id == "headsmansleap" && !fired;
    }

    public partial class Enemy
    {
        internal bool RuneFirstHit { get; set; }

        internal void RuneThaw()
        {
            frozenUntil = 0f;
            if (crust) { FxPool.Stop(crust, 0f); crust = null; }
        }
    }
}
