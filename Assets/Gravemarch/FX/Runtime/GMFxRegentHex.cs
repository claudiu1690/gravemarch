using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 30 (brief r30_round sections 2 and 3): the Pale Regent's Hex and Bone sword and his spells. Tells are Hex violet
    /// or bone ivory, never red, never the enrage magenta. Core A rules the timing and damage; these are the looks.
    public static partial class GMFxRegent
    {
        // ------------------------------------------------------------------ the sword

        /// A violet flame along the blade with ivory bone dust drifting off it. `sword` is the fitted sword's transform
        /// (the blade is found from its meshes: the longest axis; the hilt is the end nearer `hand`, or nearer the sword's
        /// pivot when no hand is given). Call once after fitting the sword; bright = duels and the final fight, dim = warded
        /// on the dais. Switch with SwordBright. Destroying the sword destroys the flame.
        public static GMFxRegentBlade SwordFlame(Transform sword, Transform hand = null, bool bright = false)
        {
            if (!sword) return null;
            var old = sword.GetComponentInChildren<GMFxRegentBlade>(true); if (old) { old.Bright = bright; return old; }
            var pf = Library.Fx("regent_blade"); if (!pf) return null;
            var go = Object.Instantiate(pf);
            go.name = "[RegentBladeFx]";
            var b = go.AddComponent<GMFxRegentBlade>();
            b.Fit(sword, hand);
            b.Bright = bright;
            return b;
        }

        public static void SwordBright(GMFxRegentBlade blade, bool bright) { if (blade) blade.Bright = bright; }

        // ------------------------------------------------------------------ Bone: Grave Spikes line

        /// A 12 m line of bone spikes from `from` toward `towards` (1.4 m wide): a violet tell runs along the line for 1.0 s,
        /// then the spikes erupt. Apply the damage SpikesStrikeAt after this call.
        public static void SpikeLine(Vector3 from, Vector3 towards)
        {
            FxPool.Play("regent_spikes", from, Quaternion.LookRotation(Flat(towards - from)), 1f, 2.8f);
            Cast?.Invoke("spikes");
        }
        /// Round 30b: fired when a spell's look starts ("spikes"), for the proof harness.
        public static event System.Action<string> Cast;
        public const float SpikesStrikeAt = 1.0f, SpikesLength = 12f, SpikesWidth = 1.4f;

        // ------------------------------------------------------------------ Bone: Marrow volley

        /// The 0.6 s wind-up: bone light gathers at his casting hand (or at chest height in front of him when hand is null)
        /// and an ivory fan is drawn on the ground toward `aim` (7 spokes, 50 degrees, 10 m). Fire the shards at MarrowWindup.
        public static void MarrowTell(Enemy regent, Vector3 aim, Transform hand = null)
        {
            if (!regent) return; var f = Flat(aim);
            FxPool.Play("regent_marrow_tell", regent.Pos, Quaternion.LookRotation(f), 1f, 1.0f);
            var at = hand ? hand.position : regent.Pos + Vector3.up * 1.7f + f * 0.6f;
            FxPool.Play("regent_marrow_hand", at, Quaternion.LookRotation(f), 1f, 0.9f, default, hand);
        }
        public const float MarrowWindup = 0.6f;
        /// The shards themselves are the hero's Marrow Shards missile and hit (play them as Skills does, ivory, no tint needed).
        public const string MarrowShardKey = "missile_bone", MarrowHitKey = "bone_hit";

        // ------------------------------------------------------------------ Hex: Witchmark

        /// The slow violet bolt (+Z forward, with a violet ring on the ground under it). Core moves the returned object like a
        /// missile and calls FxPool.Stop(bolt, 0f) when it hits or expires, then WitchboltHit at the hit point.
        public static GameObject Witchbolt(Vector3 from, Vector3 dir) => FxPool.Play("regent_witchbolt", from, Quaternion.LookRotation(Flat(dir)), 1f, 12f);
        public static void WitchboltHit(Vector3 at) => FxPool.Play("curse_hit", at, Quaternion.identity, 1f, 1.2f);

        /// Hexed (5 s, the hero takes 20% more damage): a violet sigil over the hero's head and a thin violet ring at his feet,
        /// following him. Ends by itself after `seconds`; Unhex ends it early.
        public static GameObject Hexed(Transform hero, float seconds = 5f)
            => hero ? FxPool.Play("regent_hexed", hero.position, Quaternion.identity, 1f, seconds, default, hero) : null;
        public static void Unhex(GameObject mark) { if (mark) FxPool.Stop(mark, 0.3f); }

        // ------------------------------------------------------------------ Hex: Grave Circle

        /// A 5 m radius violet circle at `centre` (under the hero): 1.2 s tell (the rim draws, the inside brightens), then
        /// 4 s of damage inside (Core ticks it from CircleStrikeAt to CircleStrikeAt + CircleLasts), then it fades.
        public static GameObject GraveCircle(Vector3 centre) => FxPool.Play("regent_circle", centre, Quaternion.identity, 1f, CircleStrikeAt + CircleLasts + 0.6f);
        public const float CircleStrikeAt = 1.2f, CircleLasts = 4f, CircleRadius = 5f;
    }

    /// The flame on the Regent's blade: parented to the sword, laid along the blade, dim or bright.
    public class GMFxRegentBlade : MonoBehaviour
    {
        ParticleSystem[] systems; float[] baseRate; Color[] baseCol;
        bool bright = true, fitted;

        public bool Bright { get => bright; set { bright = value; Apply(); } }

        public void Fit(Transform sword, Transform hand)
        {
            // the blade (shared with the swing ribbon, which starts sampling the sword now)
            if (!GMFxBossBlade.Measure(sword, hand, out var hilt, out var tip)) { hilt = Vector3.zero; tip = new Vector3(0, 1.4f, 0); }
            GMFxBossBlade.Follow(sword, hand);
            // the grip and guard are about the first quarter of a greatsword
            Vector3 bladeStart = Vector3.Lerp(hilt, tip, 0.24f);
            // lengths in world metres (the sword is scaled for his body)
            float len = Vector3.Distance(sword.TransformPoint(bladeStart), sword.TransformPoint(tip));
            transform.SetParent(sword, false);
            transform.localPosition = (bladeStart + tip) * 0.5f;
            transform.localRotation = Quaternion.LookRotation(tip - bladeStart, Mathf.Abs(Vector3.Dot((tip - bladeStart).normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up);
            var ls = sword.lossyScale; transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, ls.x), 1f / Mathf.Max(1e-4f, ls.y), 1f / Mathf.Max(1e-4f, ls.z));
            systems = GetComponentsInChildren<ParticleSystem>(true);
            baseRate = new float[systems.Length]; baseCol = new Color[systems.Length];
            for (int i = 0; i < systems.Length; i++)
            {
                var p = systems[i];
                var sh = p.shape; if (sh.enabled && sh.shapeType == ParticleSystemShapeType.SingleSidedEdge) sh.radius = len * 0.5f;
                var m = p.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                baseRate[i] = p.emission.rateOverTime.constant; baseCol[i] = Color.white;
                p.Play(true);
            }
            fitted = true; Apply();
        }

        void Apply()
        {
            if (!fitted) return;
            // dim (warded on the dais): fewer flames, lower and fainter; the data colour's G is brightness, A opacity
            float rate = bright ? 1f : 0.35f; var col = bright ? Color.white : new Color(1f, 0.6f, 1f, 0.6f);
            for (int i = 0; i < systems.Length; i++)
            {
                var p = systems[i]; if (!p) continue;
                var e = p.emission; e.rateOverTime = baseRate[i] * rate;
                var m = p.main; m.startColor = col;
            }
        }
    }
}
