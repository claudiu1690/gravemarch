using UnityEngine;

namespace Gravemarch.Core
{
    // The source prefab owns the geometry and particle paths. This component owns
    // the corrections which require a live pose or elapsed cast time.
    internal sealed class KnightFxMotion : MonoBehaviour
    {
        Hero blade;
        string skill;
        Vector3 aim, start, scale, slide;
        float began, slideTime;
        int cut, flurryPass;
        Transform markTarget, eye;
        Vector3 markOffset, eyeSeat;

        internal void Begin()
        {
            began = Time.time;
            start = transform.position;
            blade = null;
            slideTime = 0;
            if (eye) eye.localPosition = eyeSeat;
            eye = null;
            markTarget = null;
        }

        internal void OnBlade(Hero hero, string id, Vector3 direction, int strike, int flurryPass = -1)
        {
            blade = hero;
            skill = id;
            aim = direction;
            cut = strike;
            this.flurryPass = flurryPass;
            // Preserve the prefab scale relative to the pool when parenting to the hero.
            var worldScale = transform.lossyScale;
            transform.SetParent(hero.transform, true);
            var parentScale = hero.transform.lossyScale;
            scale = new Vector3(worldScale.x / parentScale.x, worldScale.y / parentScale.y, worldScale.z / parentScale.z);
            if (skill == KnightFx.Harvest && hero.TryKnightBlade(out _, out var tip))
            {
                var radial = KnightFx.Flat(tip - hero.transform.position);
                if (radial.sqrMagnitude > .04f) aim = radial.normalized;
            }
            if (skill == KnightFx.Rime && hero.KnightSweepDirection < 0f)
                transform.localScale = new Vector3(-scale.x, scale.y, scale.z);
            Pose(0);
        }

        internal static void SlideObject(GameObject go, Vector3 distance, float seconds)
        {
            var motion = go.GetComponent<KnightFxMotion>() ?? go.AddComponent<KnightFxMotion>();
            motion.Begin();
            motion.Slide(distance, seconds);
        }

        internal void Slide(Vector3 distance, float seconds)
        {
            slide = distance;
            slideTime = seconds;
        }

        void Pose(float age)
        {
            if (!blade) return;
            Vector3 centre = blade.transform.position;
            var facing = Quaternion.LookRotation(aim);
            float height = skill switch
            {
                KnightFx.Rime => 1.0f, KnightFx.Cleave => 1.3f, KnightFx.Harvest => 1.1f,
                KnightFx.Flurry => 1.16f, _ => 1.0f
            };
            Vector3 at = centre + Vector3.up * height;
            if (skill == KnightFx.Thrust && blade.TryKnightBlade(out var grip, out var tip))
            {
                var line = tip - grip;
                if (Vector3.Dot(line.normalized, aim) > .50f) facing = Quaternion.LookRotation(line);
                float front = Vector3.Dot(grip - centre, aim);
                at = grip + aim * Mathf.Max(0f, .29f - front);
                transform.localScale = new Vector3(scale.x, scale.y,
                    scale.z * Mathf.Lerp(.60f, 1f, Mathf.Clamp01(age / .03f)));
            }
            if (skill == KnightFx.Shatter || skill == KnightFx.Doom) facing *= Quaternion.Euler(0f, -90f, 0f);
            if (skill == KnightFx.Flurry)
            {
                float side = cut == 0 ? 1f : -1f;
                if (flurryPass >= 0)
                {
                    float passAge = age - KnightFxFork.FlurryPassDelay3 * flurryPass;
                    float sweep = Mathf.SmoothStep(-21f, 26f, passAge / .18f);
                    facing *= Quaternion.Euler(-15f, side * (sweep + (flurryPass - 1) * 41f),
                        side * (7f + flurryPass * 9f));
                    at.y = centre.y + 1.56f + flurryPass * .19f;
                }
                else
                {
                    float sweep = Mathf.SmoothStep(-16f, 16f, age / KnightFxFork.FlurryCutLife3);
                    facing *= Quaternion.Euler(-10f, side * sweep, side * 9f);
                }
                if (cut > 0) transform.localScale = new Vector3(-scale.x, scale.y, scale.z);
            }
            if (skill == KnightFx.Harvest)
                facing *= Quaternion.Euler(0f, -90f, 180f); // authored roll; swept forward from the blade's initial azimuth
            transform.SetPositionAndRotation(at, facing);
        }

        void LateUpdate() => UpdateArt();

        // Also applied on the spawn frame.
        internal void UpdateArt()
        {
            float age = Mathf.Max(0f, Time.time - began);
            if (blade) Pose(age);
            if (eye && markTarget) eye.position = markTarget.position + markOffset;

            if (slideTime > 0)
                transform.position = start + slide * Mathf.Clamp01(age / slideTime);
        }

        internal void Mark(Transform target, Vector3 mark)
        {
            markTarget = target;
            markOffset = target ? mark - target.position : Vector3.zero;
            eye = transform.Find("eye");
            if (!eye) return;
            eyeSeat = eye.localPosition;
            eye.position = mark;
        }
    }
}
