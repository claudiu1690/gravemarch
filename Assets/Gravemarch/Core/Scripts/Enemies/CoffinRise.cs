using System;
using UnityEngine;

namespace Gravemarch.Core
{
    /// P15 Coffin-bearer (brief B.2): on death, once the body has fallen, the coffin on its back bursts (wood splinters,
    /// a creak) and 4 Risen Soldiers rise round it through the Necromancer's own raise (Battle.Raise: e_rise and the grave
    /// burst; it keeps its body cap, so a full field can raise fewer). On the march Battle.Raise only queues summons into
    /// the next groups, so there the soldiers rise at the coffin through Horde.Spawn with the same tell (riseHereOnMarch).
    public sealed class CoffinRise : EnemyVariant
    {
        public int count = 4;
        public float radius = 2.2f;
        [Tooltip("Extra wait after the body lands.")] public float afterLanding = 0.15f;
        [Tooltip("On the march, Battle.Raise only queues summons into the next groups (away from the coffin). On: the soldiers rise here, at the coffin, through Horde.Spawn with the same rise tell.")]
        public bool riseHereOnMarch = true;
        public AudioClip sound; public GameObject splintersFx;
        public float volume = 1f;

        float raiseAt = -1f;
        Vector3 at;

        /// Tests: replaces Battle.Raise (point, count, radius).
        internal static Action<Vector3, int, float> RaiseOverride;
        public static int Raises, Raised;   // tests

        protected override void OnLife(float now) => raiseAt = -1f;

        /// The march path: the Necromancer's rise (e_rise, the grave burst, 0.8 s untargetable tell) at the coffin, at
        /// the bearer's own health and damage scaling.
        void RiseHere()
        {
            float hpMul = e.kind.hp > 0f ? e.maxHp / e.kind.hp : 1f;
            var kind = Battle.I.kHorde;
            for (int i = 0; i < count; i++)
            {
                float ang = i * 2f * Mathf.PI / count + UnityEngine.Random.value;
                Vector3 p = at + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * radius;
                p.y = Horde.GroundY(p, at.y);
                Vector3 look = (TryHero(out var h) ? h : at) - p; look.y = 0;
                Horde.NextTell = 0.8f;
                Horde.I.Spawn(kind, p, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity, true, hpMul, e.dmgMult);
            }
        }

        protected override void OnDeath(float now)
        {
            at = e.Pos;
            raiseAt = Mathf.Max(now + 0.3f, e.landsAt + afterLanding);
        }

        protected override void OnDeadTick(float dt, float now)
        {
            if (raiseAt < 0f || now < raiseAt) return;
            raiseAt = -1f;
            var a = VariantAssets.I;
            VariantFx.Play(splintersFx ? splintersFx : a ? a.coffinSplintersFx : null, at + Vector3.up * 0.6f, Quaternion.identity, 1.1f * Mathf.Max(1f, e.scaleMul), 2f);
            VariantFx.Sound(sound ? sound : a ? a.coffinOpenSound : null, at, volume, 0.85f);
            Raises++; Raised += count;
            if (RaiseOverride != null) RaiseOverride(at, count, radius);
            else if (Battle.I && !Battle.I.over)
            {
                if (riseHereOnMarch && MarchRun.Active && Horde.I) RiseHere();
                else Battle.I.Raise(at, count, radius);
            }
        }
    }
}
