using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public static partial class Abilities
    {
        const float HarvestPullRadius = 7f, HarvestPullStop = 1.6f, HarvestPullSeconds = .2f;
        const float HarvestBleed = .35f, RedWakeBleed = .2f, HarvestBleedSeconds = 3f;
        const float HarvestSpinHealCap = .12f, HarvestKnock = 1f;
        const float SecondTurnDelay = .35f, SecondTurnPower = .6f;
        const int HarvestBladeCount = 6, WideHarvestBladeCount = 12;
        const float HarvestBladeReach = 8f, HarvestBladeSpeed = 16f, HarvestBladeRadius = .8f;
        const float HarvestBladePower = .4f, HarvestBladeHeal = .004f, HarvestBladeHealCap = .06f;

        sealed class HarvestCast
        {
            internal static HarvestCast pending;

            static HarvestCast() => Forks.BattleStarted += () => pending = null;

            internal readonly Battle battle = Battle.I;
            internal Hero hero;
            internal OwnedSkill skill;
            internal float power, bladeHeal;
            internal bool first, bloodTide, glut, second, redWake, blades, homecoming, bladeFeast, wideCast;
            internal bool Live => ForkCombatLane2.Live(battle, hero, skill);
        }

        sealed class HarvestBlade
        {
            internal Vector3 position, direction;
            internal readonly HashSet<int> hits = new();
            internal KnightFxFork.HarvestBladeArt art;
        }

        static void HarvestKill(Hero h, Enemy e)
        {
            var s = S("harvest");
            if (s == null) return;
#if GM_SANDBOX
            // TestFire supplies a null victim to trigger the same spin for the F8 audition.
            if (e && !MarchRun.Active && !SandboxArena.Auto && HarvestCast.pending?.Live != true) return;
#endif
            harvestKills++;
            if (harvestKills < SkillTracks.HarvestNeed(s))
                SandboxCastTrace.Skip("harvest", "Building kill count");
            else
                TryHarvest(h, s);
        }

        static void TryHarvest(Hero h, OwnedSkill s)
        {
            int need = SkillTracks.HarvestNeed(s);
            if (harvestKills < need || HarvestCast.pending?.Live == true) return;
            harvestKills -= need;
            bool bloodTide = Forks.A(s);
            var cast = new HarvestCast
            {
                hero = h, skill = s, power = Power(s, h), first = Forks.FirstCast(s),
                bloodTide = bloodTide,
                glut = bloodTide && Forks.Has("harvest.a.glut"),
                second = bloodTide && Forks.Has("harvest.a.secondturn"),
                redWake = bloodTide && Forks.Has("harvest.a.redwake"),
                blades = Forks.B(s),
                homecoming = Forks.Has("harvest.b.homecoming"),
                bladeFeast = Forks.Has("harvest.b.bladefeast"),
                wideCast = Forks.Has("harvest.b.widecast")
            };
            HarvestCast.pending = cast;
            if (bloodTide) h.StartCoroutine(HarvestPull(cast));
            else HarvestContact(cast);
        }

        static IEnumerator HarvestPull(HarvestCast cast)
        {
            var h = cast.hero;
            Vector3 origin = h.transform.position;
            var nearby = new List<Enemy>();
            var pulled = new List<(Enemy foe, int life)>();
            Horde.I.Query(origin, HarvestPullRadius, nearby);
            foreach (var foe in nearby)
            {
                if (!foe || !foe.Alive || foe.kind.boss ||
                    Flat(foe.Pos - origin).sqrMagnitude <= HarvestPullStop * HarvestPullStop) continue;
                pulled.Add((foe, foe.serial));
                if (cast.redWake) foe.ApplyBleed(cast.power * RedWakeBleed / HarvestBleedSeconds, HarvestBleedSeconds);
            }
            IEnumerable<Vector3> sources = pulled.Count == 0 ? System.Array.Empty<Vector3>() : PullSources();
#if GM_SANDBOX
            if (pulled.Count == 0 && SandboxArena.Current &&
                SandboxArena.Current.TryForkPlayAim(cast.skill, out _, out var point))
                sources = new[] { point };
#endif
            KnightFxFork.HarvestDrag(origin, HarvestPullStop, HarvestPullSeconds, sources, cast.first);

            IEnumerable<Vector3> PullSources()
            {
                foreach (var (foe, _) in pulled) yield return foe.Pos;
            }

            float elapsed = 0f;
            while (cast.Live && elapsed < HarvestPullSeconds)
            {
                yield return null;
                if (!cast.Live) yield break;
                float fraction = Mathf.Clamp01(Time.deltaTime / (HarvestPullSeconds - elapsed));
                elapsed += Time.deltaTime;
                foreach (var (foe, life) in pulled)
                {
                    if (!foe || !foe.Alive || foe.serial != life) continue;
                    foe.transform.position += PullToward(foe.Pos, h.transform.position, HarvestPullStop, fraction);
                }
            }
            if (cast.Live) HarvestContact(cast);
        }

        internal static Vector3 PullToward(Vector3 from, Vector3 to, float stop, float fraction)
        {
            Vector3 toward = Flat(to - from);
            float distance = toward.magnitude;
            return distance > stop ? toward / distance * ((distance - stop) * fraction) : Vector3.zero;
        }

        static void HarvestContact(HarvestCast cast)
        {
            Fired("harvest", cast.power);
            if (cast.first) Forks.FirstCastLight(cast.hero, cast.skill);
            Forks.SideSound(cast.skill, cast.hero.transform.position);
            HarvestSpin(cast, false);
            if (cast.second)
                Battle.After(SecondTurnDelay, () =>
                {
                    if (!cast.Live) return;
                    HarvestSpin(cast, true);
                    FinishHarvest(cast);
                });
            else FinishHarvest(cast);
        }

        static void FinishHarvest(HarvestCast cast)
        {
            HarvestCast.pending = null;
            // Death callbacks count kills during a spin. Start any newly earned spin
            // after its current hit list and animation contact have finished.
            if (harvestKills >= SkillTracks.HarvestNeed(cast.skill))
                Battle.After(0f, () => { if (cast.Live) TryHarvest(cast.hero, cast.skill); });
        }

        static void HarvestSpin(HarvestCast cast, bool second)
        {
            var h = cast.hero;
            var s = cast.skill;
            Vector3 p = h.transform.position, aim = h.transform.forward;
            float power = cast.power * (second ? SecondTurnPower : 1f);
            var foes = new List<Enemy>();
            var struck = new List<Enemy>();
            var held = new List<Enemy>();
            Horde.I.Query(p, SkillTracks.Radius(s) * Stats.Area, foes);
            ForkCombatLane2.AttributedHit(h, () =>
            {
                foreach (var foe in foes)
                {
                    if (!foe || !foe.Alive) continue;
                    float hp = foe.hp;
                    if (Skills.HitOne(foe, p, power, s, false, HarvestKnock, cast.power * HarvestBleed, 0, 0f) && cast.glut)
                        harvestKills++;
                    struck.Add(foe);
                    if (foe.hp < hp) held.Add(foe);
                }
            });
            h.HarvestForkSpin(cast.second && !second ? SecondTurnDelay : 0f);
            h.HoldTechniqueContact(CameraRig.ImpactTuning.For(s.def.id).Hold, held);
            if (h.TryKnightBlade(out _, out var tip) && Flat(tip - p).sqrMagnitude > .04f)
                aim = Flat(tip - p).normalized;
            h.Heal(h.HpMax * Mathf.Min(HarvestSpinHealCap, SkillTracks.HarvestHeal(s) * struck.Count));
            if (cast.blades) KnightFxFork.HarvestBladeSpin(h, p, aim, cast.first);
            else
            {
                if (cast.bloodTide) KnightFxFork.HarvestTideSpin(p, aim, cast.first);
                else KnightFx.HarvestSpin(h, p, aim);
                KnightFx.Hits(KnightFx.Harvest, struck, p, aim);
#if GM_SANDBOX
                if (struck.Count == 0 && SandboxArena.Current &&
                    SandboxArena.Current.TryForkPlayAim(s, out var direction, out var point))
                    KnightFx.PreviewHit(KnightFx.Harvest, point, direction);
#endif
            }
            if (cast.blades)
                h.AtWeaponContact(_ => { if (cast.Live) h.StartCoroutine(FlyHarvestBlades(cast, p)); });
#if GM_SANDBOX
            SandboxArena.Current?.RecordAbilityFx("harvest", h);
#endif
        }

        static IEnumerator FlyHarvestBlades(HarvestCast cast, Vector3 origin)
        {
            int count = cast.wideCast ? WideHarvestBladeCount : HarvestBladeCount;
            float yaw = Random.Range(0f, 360f);
#if GM_SANDBOX
            if (SandboxArena.Current && SandboxArena.Current.TryForkPlayAim(cast.skill, out var castDirection, out _))
                yaw = Vector3.SignedAngle(Vector3.forward, castDirection, Vector3.up);
#endif
            var blades = new HarvestBlade[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = ForkCombatLane2.Turn(Vector3.forward, yaw + i * 360f / count);
                blades[i] = new HarvestBlade
                {
                    position = origin, direction = dir,
                    art = KnightFxFork.FlyingHarvestBlade(origin, dir, cast.first)
                };
            }

            var candidates = new List<Enemy>();
            float traveled = 0f;
            while (cast.Live && traveled < HarvestBladeReach)
            {
                yield return null;
                if (!cast.Live) break;
                if (Time.deltaTime <= 0f) continue;
                float step = Mathf.Min(HarvestBladeReach - traveled, HarvestBladeSpeed * Time.deltaTime);
                traveled += step;
                foreach (var blade in blades)
                    MoveHarvestBlade(cast, blade, blade.position + blade.direction * step, candidates);
            }

            foreach (var blade in blades)
                blade.art.Stop(blade.position, blade.direction, spark: cast.Live && traveled >= HarvestBladeReach);

            if (cast.homecoming && cast.Live)
            {
                foreach (var blade in blades) blade.hits.Clear();
                int returning = blades.Length;
                while (cast.Live && returning > 0)
                {
                    yield return null;
                    if (!cast.Live) break;
                    if (Time.deltaTime <= 0f) continue;
                    Vector3 home = cast.hero.transform.position;
                    foreach (var blade in blades)
                    {
                        if (blade.direction == Vector3.zero) continue;
                        Vector3 destination = new Vector3(home.x, blade.position.y, home.z);
                        Vector3 next = Vector3.MoveTowards(blade.position, destination, HarvestBladeSpeed * Time.deltaTime);
                        Vector3 direction = Flat(destination - blade.position);
                        if (direction.sqrMagnitude > .0001f) blade.direction = direction.normalized;
                        MoveHarvestBlade(cast, blade, next, candidates);
                        if (next != destination) continue;
                        blade.direction = Vector3.zero;
                        returning--;
                    }
                }
            }
        }

        static void MoveHarvestBlade(HarvestCast cast, HarvestBlade blade, Vector3 next, List<Enemy> candidates)
        {
            ForkCombatLane2.Segment(blade.position, next, HarvestBladeRadius, candidates);
            using var impact = FxPool.SuppressKnightImpact();
            foreach (var foe in candidates)
            {
                if (!foe.Alive || !blade.hits.Add(foe.serial)) continue;
                float hp = foe.hp;
                Skills.HitOne(foe, blade.position, cast.power * HarvestBladePower, cast.skill,
                    false, 0f, cast.power * HarvestBleed, 0, 0f);
                if (!cast.bladeFeast || foe.hp >= hp) continue;
                float heal = Mathf.Min(HarvestBladeHeal, HarvestBladeHealCap - cast.bladeHeal);
                if (heal <= 0f) continue;
                cast.bladeHeal += heal;
                cast.hero.Heal(cast.hero.HpMax * heal);
            }
            blade.position = next;
            blade.art.Move(next, blade.direction);
        }
    }

    public partial class Hero
    {
        internal void HarvestForkSpin(float duration)
        {
            if (harvesting && body)
            {
                body.transform.localRotation = spinBase;
                spinT = -1f;
            }
            KnightHarvestSpin();
            if (duration > 0f && harvesting) spinDur = duration;
        }
    }
}
