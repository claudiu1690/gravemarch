using System;
using System.Collections;
using System.Collections.Generic;
#if GM_SANDBOX
using System.IO;
using System.Text;
#endif
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class KnightFx
    {
        internal const string Rime = "rimesweep", Shatter = "shatterblow", Thrust = "markingthrust",
            Leap = "headsmansleap", Flurry = "rendingflurry", Bone = "bonebreaker", Quake = "gravequake",
            Harvest = "harvest", Cleave = "cleave", Doom = "doomingblow";
        internal const string WeaponSlash = "weapon.slash", WeaponHit = "weapon.hit";

        static readonly Dictionary<string, KnightFxSources.Source> sources = new(StringComparer.Ordinal);
        static KnightFxSources catalogue;
        static readonly System.Random artRandom = new();

        internal static float RandomRange(float min, float max) => Mathf.Lerp(min, max, (float)artRandom.NextDouble());

        internal static bool Begin(bool writeReport = false)
        {
            catalogue = UnityEngine.Object.FindAnyObjectByType<KnightFxSources>();
            sources.Clear();
            var errors = new List<string>();
            if (!catalogue || !catalogue.wardBand || !catalogue.wardRing || (catalogue.sources?.Length ?? 0) < 42)
                errors.Add("The Knight effect catalogue is incomplete.");
            if (catalogue && catalogue.sources != null)
                foreach (var source in catalogue.sources)
                    if (source == null || !source.prefab || string.IsNullOrEmpty(source.guid) ||
                        string.IsNullOrEmpty(source.key) || !sources.TryAdd(source.key, source))
                        errors.Add("Invalid or repeated effect key " + source?.key);

#if UNITY_EDITOR || GM_DEBUG || DEVELOPMENT_BUILD || GM_SANDBOX
            IEnumerable<KnightFxSources.Source> auditSources = sources.Values;
            if (writeReport && SorcererCatalogue.Current)
                auditSources = auditSources.Concat(SorcererCatalogue.Current.effects).Concat(SorcererCatalogue.Current.geometry);
            var duplicates = auditSources.GroupBy(source => source.guid)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key + " " + string.Join(", ", group.Select(source => source.key)))
                .OrderBy(line => line, StringComparer.Ordinal).ToArray();
            if (duplicates.Length > 0) errors.Add("Duplicate prefab GUIDs: " + string.Join("; ", duplicates));

#if GM_SANDBOX
            if (writeReport)
            {
                var report = new StringBuilder("effect\tguid\tprefab\n");
                foreach (var source in auditSources.OrderBy(source => source.key, StringComparer.Ordinal))
                    report.AppendLine($"{source.key}\t{source.guid}\t{source.path}");
                report.AppendLine("DUPLICATES: " + (duplicates.Length == 0 ? "none" : string.Join("; ", duplicates)));
                try
                {
                    Directory.CreateDirectory(SandboxArena.SaveFolder);
                    File.WriteAllText(Path.Combine(SandboxArena.SaveFolder, "fxtest_unique.txt"), report.ToString());
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    errors.Add("Could not write fxtest_unique.txt: " + error.Message);
                }
            }
#endif
#endif
            foreach (string error in errors) Debug.LogError("[Knight FX] " + error);
            return errors.Count == 0;
        }

        internal static GameObject Resolve(string key) => sources.TryGetValue(key, out var source) ? source.prefab : null;
        internal static KnightFxSources.Source Source(string key) => sources.TryGetValue(key, out var source) ? source : null;
        internal static bool IsOwned(string key) => sources.ContainsKey(key);

        internal static Texture WardMask(bool floor)
        {
            if (!catalogue) catalogue = UnityEngine.Object.FindAnyObjectByType<KnightFxSources>();
            return catalogue ? (floor ? catalogue.wardRing : catalogue.wardBand) : null;
        }

        internal static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
        static Vector3 Direction(Vector3 v, Vector3 fallback) => v.sqrMagnitude > .0001f ? v.normalized : fallback;
        static Quaternion Face(Vector3 aim) => Quaternion.LookRotation(aim);
        static Vector3 Ground(Vector3 at)
        {
            at.y = Horde.GroundY(at, at.y) + .025f;
            return at;
        }

        static GameObject Play(string key, Vector3 at, Quaternion facing, float scale, float life,
            Action<KnightFxMotion> onSpawn = null)
            => Play(key, at, facing, Vector3.one * scale, life, onSpawn);

        static GameObject Play(string key, Vector3 at, Quaternion facing, Vector3 scale, float life,
            Action<KnightFxMotion> onSpawn = null)
        {
            var source = Source(key);
            if (source == null) return null;
#if GM_LOOKS
            if (LooksEffects.Current && LooksEffects.Current.RawReference)
                return LooksEffects.Current.SpawnOwned(source, at, facing, scale, life, onSpawn);
#endif
            return FxPool.PlayOwnedKnight(key, at, facing, scale, life, onSpawn == null ? null : go =>
            {
                var motion = go.GetComponent<KnightFxMotion>();
                motion.Begin();
                onSpawn(motion);
            });
        }

        // The existing contact callback still reports timing. The wind-up owns the two prefab instances.
        internal static void FlurryCut(Hero hero, float cast, float contact, float reach,
            List<(float time, Vector3 center, Vector3 inner, Vector3 outer)> samples)
            => hero.ShowKnightFlurryFx(cast, contact == hero.TechniqueContactTime ? 0 : 1);

        internal static float Lead(string skill) => skill switch
        {
            Rime or Cleave => .12f, Shatter => .10f, Thrust => .03f, Flurry => .08f,
            // Dooming Blow's stroke only rides the greatsword slam; a one-handed pommel jab has none.
            Doom => Weapons.Current == WeaponType.Greatsword ? .09f : 0f, _ => 0f
        };

        internal static GameObject Swing(Hero hero, string skill, Vector3 aim, int cut)
        {
            if (skill == Thrust && Forks.Side(Thrust) != ForkSide.A || skill == Doom && Forks.Side(Doom) == ForkSide.B)
                return null;
            if (skill == Flurry
#if GM_LOOKS
                && !(LooksEffects.Current && LooksEffects.Current.RawReference)
#endif
                )
                return KnightFxFork.FlurrySwing3(hero, aim, cut, Forks.Side(Flurry) == ForkSide.None);

            var at = hero.transform.position;
            var rot = Face(aim);
            string role = skill is Shatter or Doom ? ".blade" : ".primary";
            var scale = skill switch
            {
                Rime => Vector3.one * 1.2f,
                Thrust => new Vector3(1, 1, 1.3f),
                Flurry => new Vector3(.98f, .52f, .98f),
                Doom => Vector3.one * .6f,
                _ => Vector3.one
            };
            float life = skill switch
            {
                Rime => .34f, Shatter => .18f, Doom => .16f, Thrust => .20f, Flurry => KnightFxFork.FlurryCutLife3, _ => .30f
            };
            return Play(skill + role, at, rot, scale, life, motion => motion.OnBlade(hero, skill, aim, cut));
        }

        internal static void RimeWake(Vector3 at, Vector3 aim, float reach, float angle, float seconds)
        {
            Play(Rime + ".ground", Ground(at), Face(aim), new Vector3(reach, .35f, reach), .50f);
        }

        internal static void ShatterGround(Vector3 at, Vector3 aim)
            => Play(Shatter + ".primary", Ground(at), Face(aim), .5f, .60f);

        internal static void ShatterBurst(Vector3 at, Vector3 aim)
            => Later(.04f, () => Play(Shatter + ".frozen", at, Face(aim), 1f, .70f));

        internal static void MarkingTip(Vector3 at, Vector3 aim)
            => Play(Thrust + ".tip", at, Face(aim), .65f, .20f);

        internal static void LeapLanding(Vector3 at, Vector3 aim, float radius = 3f)
        {
            at = Ground(at);
            Play(Leap + ".primary", at, Face(aim), 1.4f, .45f);
            // The ground skirt is optional. The retained radial spikes already give the landing its full silhouette.
        }

        internal static void Boot(Vector3 at, Vector3 aim)
        {
            Play(Bone + ".primary", Ground(at + aim * .60f), Face(aim), new Vector3(.8f, .30f, .8f), .60f,
                motion => motion.Slide(aim * 1.60f, .20f));
            Play(Bone + ".boot", at, Face(aim), 1f, .30f);
        }

        internal static void QuakePlant(Vector3 at, Quaternion yaw)
        {
            at = Ground(at);
            Play(Quake + ".ground", at, yaw, new Vector3(1.3f, 1f, 1.3f), 1.48f);
        }

        internal static void QuakeSpikes(Vector3 at, Vector3 hero, Quaternion yaw, IReadOnlyList<Enemy> foes, bool after)
        {
            int count = after ? 3 : 5;
            var spots = new List<(Vector3 point, Vector3 outward, float radius)>(count);
            for (int i = 0; i < count; i++)
            {
                var outward = yaw * Quaternion.Euler(0, i * 360f / count + RandomRange(-20f, 20f), 0) * Vector3.forward;
                float radius = RandomRange(1.8f, 3.2f);
                Vector3 point = at + outward * radius;
                var near = foes.Where(e => e && e.Alive && Flat(e.Pos - hero).sqrMagnitude >= .64f)
                    .OrderBy(e => Flat(e.Pos - point).sqrMagnitude).FirstOrDefault();
                if (near && Flat(near.Pos - point).sqrMagnitude <= .36f) point = near.Pos;
                if (Flat(point - hero).sqrMagnitude < .64f) point = at + outward * 3.2f;
                spots.Add((Ground(point), outward, radius));
            }
            int index = 0;
            foreach (var spot in spots.OrderBy(item => item.radius))
            {
                float delay = Mathf.Lerp(.09f, .17f, index++ / (float)(count - 1));
                var rotation = Face(spot.outward) * Quaternion.Euler(12, 0, 0);
                Later(delay, () => Play(Quake + ".spikes", spot.point, rotation, 1f, 1f - delay));
            }
        }

        internal static void HarvestSpin(Hero hero, Vector3 at, Vector3 aim)
            => Play(Harvest + ".primary", at + Vector3.up * 1.1f, Face(aim), 1.30f, .50f,
                motion => motion.OnBlade(hero, Harvest, aim, 0));

        internal static void CleaveGround(Vector3 centre, Vector3 aim, float reach)
        {
            Play(Cleave + ".ground", Ground(centre), Face(aim), new Vector3(reach, .35f, reach), .30f);
        }

        internal static GameObject AegisShell(Vector3 at, Transform target)
        {
            var ward = Play("aegis.shell", at, Quaternion.identity, 1f, 30f);
            if (ward)
            {
                var follow = ward.GetComponent<FxFollow>() ?? ward.AddComponent<FxFollow>();
                follow.target = target;
                follow.enabled = true;
            }
            return ward;
        }

        internal static void AegisBreak(Vector3 at, float radius)
            => Play("aegis.break", at, Quaternion.identity, radius / 1.5f, .30f);

        internal static void Hits(string skill, IEnumerable<Enemy> hit, Vector3 origin, Vector3 aim, int cut = 0,
            HashSet<Enemy> alreadyShown = null, float sweep = 1f, bool repeat = false)
        {
            int cap = skill switch
            {
                Harvest => 8,
                Thrust when Forks.Side(Thrust) != ForkSide.A => int.MaxValue,
                _ => 10
            };
            bool baseThrust = skill == Thrust && Forks.Side(Thrust) == ForkSide.None;
            int shown = 0;
            var nearest = hit.Where(e => e).Distinct().OrderBy(e => Flat(e.Pos - origin).sqrMagnitude).ToArray();
            foreach (var e in nearest)
            {
                if (shown >= cap) break;
                if (alreadyShown != null)
                {
                    bool known = alreadyShown.Contains(e);
                    if ((known && !repeat) || (!known && alreadyShown.Count >= cap)) continue;
                    alreadyShown.Add(e);
                }
                shown++;
                var at = e.Pos;
                Vector3 outward = Direction(Flat(at - origin), aim);
                float angle = Vector3.SignedAngle(aim, outward, Vector3.up);
                float delay = skill switch
                {
                    Rime => .060f * Mathf.InverseLerp(-100f, 100f, angle * sweep),
                    Thrust => .025f * Mathf.Max(0, Vector3.Dot(at - origin, aim)),
                    Leap => .030f,
                    Harvest => Hero.KnightHarvestDuration * (Mathf.Repeat(angle, 360f) / 360f),
                    _ => 0f
                };
                Vector3 direction = skill is Rime or Leap ? outward : aim;
                if (skill == Bone) direction = Direction(Flat(e.knock), outward);
                if (skill == Quake) at = Ground(at);
                else at += Vector3.up * (skill == Bone ? .72f : .85f);
                if (skill == Thrust) at = e.MarkerPoint;
                Later(delay, () => HitArt(skill, at, direction, cut, baseThrust));
            }
        }

        static void HitArt(string skill, Vector3 at, Vector3 aim, int cut, bool baseThrust = false)
        {
            var facing = Face(aim);
            if (skill == Flurry) facing *= Quaternion.Euler(0, 0, cut == 0 ? 25f : -25f);
            var (scale, life) = skill switch
            {
                Rime => (1f, .55f), Shatter => (.50f, .16f), Thrust => (1f, .50f), Leap => (.60f, .20f),
                Flurry => (.70f, .20f), Bone => (1.3f, .60f), Quake => (1f, .40f), Harvest => (.28f, .35f),
                _ => (1.5f, .20f)
            };
            Play(skill + ".foe", at, facing, baseThrust ? scale * 1.20f : scale, life);
        }

        static void Later(float delay, Action play)
        {
            if (delay <= 0) { play(); return; }
#if GM_LOOKS
            if (LooksEffects.Current) { LooksEffects.Current.Schedule(delay, play); return; }
#endif
            Battle.After(delay, () => { if (Battle.I && !Battle.I.over) play(); });
        }

#if GM_SANDBOX
        internal static void PreviewHit(string skill, Vector3 at, Vector3 aim, int cut = 0)
            => HitArt(skill, at + Vector3.up * (skill == Thrust ? 1.15f : .85f), aim, cut);
#endif
    }

    public partial class Hero
    {
        float knightCleaveStart = float.NegativeInfinity;
        float knightFlurryStart = float.NegativeInfinity;
        int knightFlurryCount;

        internal float KnightCastStart => atkStart;

        internal void WindUpKnightFx(string skill)
        {
            if (KnightFx.Lead(skill) > 0)
                StartCoroutine(WatchKnightFx(skill, atkStart));
        }

        IEnumerator WatchKnightFx(string skill, float cast)
        {
            int index = 0;
            while (TechniqueCast && atkStart == cast && !Dead && castSkill.def.id == skill)
            {
                float marker = index == 0 ? curHitAt : techniqueTake.more[index - 1];
                if (marker - anim.Time <= KnightFx.Lead(skill) * Mathf.Max(.1f, anim.Speed))
                {
                    if (skill != KnightFx.Flurry)
                    {
                        KnightFx.Swing(this, skill, castAim, 0);
                        yield break;
                    }
                    ShowKnightFlurryFx(cast, index++);
                    if (index > techniqueTake.more.Length) yield break;
                }
                yield return null;
            }
        }

        internal void ShowKnightFlurryFx(float cast, int index)
        {
            if (Forks.B(castSkill)) return;
            if (knightFlurryStart != cast)
            {
                knightFlurryStart = cast;
                knightFlurryCount = 0;
            }
            if (index < knightFlurryCount) return;
            knightFlurryCount = index + 1;
            KnightFx.Swing(this, KnightFx.Flurry, castAim, index);
        }

        internal void UpdateKnightCleaveWindup()
        {
            if (Abilities.SandboxCleaveNext && !fired && (curHitAt - anim.Time) <= KnightFx.Lead(KnightFx.Cleave) * anim.Speed)
                ShowKnightCleaveFx(transform.position, aim, 0, 0);
        }

        internal void ShowKnightCleaveFx(Vector3 origin, Vector3 direction, float reach, float angle)
        {
            if (knightCleaveStart == atkStart) return;
            knightCleaveStart = atkStart;
            KnightFx.Swing(this, KnightFx.Cleave, direction, 0);
        }

        internal float KnightSweepDirection => techniqueBladeFx?.SwingDirection() ?? 1f;

        internal Vector3 KnightBoot(Vector3 origin, Vector3 direction)
        {
            var animator = body ? body.animator : null;
            if (!animator || !animator.isHuman) return origin + direction * .85f + Vector3.up * .20f;
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (!right && !left) return origin + direction * .85f + Vector3.up * .20f;
            if (!right) return left.position;
            if (!left) return right.position;
            return Vector3.Dot(right.position - left.position, direction + Vector3.up * .5f) > 0f
                ? right.position : left.position;
        }

        internal static Vector3 KnightPlant(WeaponContact pose, Vector3 origin, Vector3 direction)
            => pose.valid && Vector3.Dot(pose.head - origin, direction) >= .8f ? pose.head : origin + direction * 1.2f;
    }
}
