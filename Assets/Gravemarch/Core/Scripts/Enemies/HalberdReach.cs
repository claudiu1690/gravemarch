using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// P11 Halberd guard, H10 Halberd legionary (brief B.2, B.3): reach 2.6 m and a slower wind-up, so it strikes from
    /// behind the front rank. Horde's chase stops a body at about 0.85 x its reach and swings at its reach, so a longer
    /// `range` is all the AI needs. Each life the body gets a copy of its kind with range = reach / body scale and tell x
    /// tellScale (cached per kind and scale; the shared roster kind is never changed). Feedback: a deep slow whoosh as
    /// the wind-up starts and a dirt kick where the blade lands, at full reach.
    /// If Lane A sets range and tell in the roster data instead, untick applyStats; the feedback stays.
    public sealed class HalberdReach : EnemyVariant
    {
        [Tooltip("Reach in metres (EnemyKind.range x body scale).")] public float reach = 2.6f;
        [Tooltip("Wind-up (tell) multiplier: slower than a Guard's.")] public float tellScale = 1.35f;
        public bool applyStats = true;
        [Tooltip("Replay this polearm clip over the kind's attack (only if the body's own animation row has none).")] public bool overrideAttackClip;
        [Tooltip("Hit frame as a share of the polearm clip.")] public float contactShare = 0.45f;
        public AudioClip sound; public GameObject tipFx; public AnimationClip attackClip;
        public float volume = 0.8f;

        static readonly Dictionary<(EnemyKind, int), EnemyKind> derived = new();
        int started, struck;

        public static float LastReach, LastTell;   // tests

        protected override void OnLife(float now)
        {
            started = e.atkStarted; struck = e.atkStruck;
            if (!applyStats) return;
            var k = e.kind;
            float s = Mathf.Max(0.05f, e.scaleMul);
            var key = (k, Mathf.RoundToInt(s * 100f));
            if (!derived.TryGetValue(key, out var d))
            {
                d = k.With(k.id, k.name, k.models, k.scale, k.fallback);
                d.range = reach / s;
                d.tell = k.tell * tellScale;
                derived[key] = d;
            }
            e.kind = d;
            LastReach = d.range * e.scaleMul; LastTell = d.tell;
        }

        protected override void OnTick(float dt, float now)
        {
            var a = VariantAssets.I;
            if (e.atkStarted != started)
            {
                started = e.atkStarted;
                if (e.state == Enemy.State.Tell && e.curAttack == e.kind.attackClip)
                {
                    var clip = attackClip ? attackClip : a ? a.polearmAttackClip : null;
                    if (overrideAttackClip && clip && e.anim)
                    {
                        R36AnimSet.Windup(clip.length * contactShare, e.hitTime, out var start, out var rate);
                        e.anim.Play(clip, 0.1f, rate, start);
                    }
                    VariantFx.Sound(sound ? sound : a ? a.halberdSound : null, e.Pos, volume, 0.9f);
                }
            }
            if (e.atkStruck != struck)
            {
                struck = e.atkStruck;
                Vector3 tip = e.Pos + e.transform.forward * (e.kind.range * e.scaleMul);
                VariantFx.Play(tipFx ? tipFx : a ? a.halberdTipFx : null, tip + Vector3.up * 0.05f, Quaternion.LookRotation(e.transform.forward), 0.7f, 1.2f);
            }
        }
    }
}
