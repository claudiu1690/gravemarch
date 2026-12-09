using UnityEngine;

namespace Gravemarch.Core
{
    /// H12 Ring sentinel (brief B.3, Hex fields): stands still as a statue at its spawn (pose frozen, does not turn) until
    /// the hero comes within wakeRadius or hits it; then stone chips and dust burst off it, a stone grind sounds, and it
    /// attacks as a Gargoyle. How: Enemy.held (Horde: a held body in Chase only faces the hero) plus its rotation pinned.
    public sealed class SentinelWake : EnemyVariant
    {
        public float wakeRadius = 10f;
        [Tooltip("Seconds after waking before its first swing.")] public float firstSwingDelay = 0.5f;
        public AudioClip sound; public GameObject shardsFx, dustFx;
        public float volume = 0.9f;

        bool asleep, heldByUs, posed;
        float hpAtSleep;
        Quaternion rest;

        public bool Asleep => asleep;
        public static int Wakes; public static float LastWakeDistance; public static string LastWakeCause;   // tests

        protected override void OnLife(float now)
        {
            asleep = true; posed = false; hpAtSleep = e.hp;
            if (!e.held) { e.held = true; heldByUs = true; }
        }

        protected override void OnTick(float dt, float now)
        {
            if (!asleep) return;
            if (e.state == Enemy.State.Chase && !posed)
            {
                // The statue pose: the idle's first frame, held.
                posed = true; rest = e.transform.rotation;
                var idle = e.moves != null ? Library.AnimClip(e.moves.idle) : null;
                if (idle && e.anim) e.anim.Play(idle, 0.2f, 0f, 0f, true);
            }
            float d = TryHero(out var h) ? Flat(h, e.Pos) : float.MaxValue;
            if (d <= wakeRadius) Wake(now, d, "near");
            else if (e.hp < hpAtSleep - 0.001f || e.state == Enemy.State.Flinch) Wake(now, d, "hit");
        }

        void LateUpdate() { if (asleep && posed && e && e.Alive) e.transform.rotation = rest; }

        protected override void OnDeath(float now) { asleep = false; if (heldByUs && e) e.held = false; heldByUs = false; }

        void Wake(float now, float dist, string cause)
        {
            asleep = false;
            if (heldByUs) e.held = false;
            heldByUs = false;
            Wakes++; LastWakeDistance = dist; LastWakeCause = cause;
            if (e.anim && e.state == Enemy.State.Chase)
            {
                if (e.moves != null && e.moves.spawn != null) e.PlayGesture(e.moves.spawn); else e.anim.Stop(0.2f);
            }
            e.cooldownUntil = Mathf.Max(e.cooldownUntil, now + firstSwingDelay);
            var a = VariantAssets.I;
            float sz = Mathf.Max(0.8f, e.scaleMul);
            VariantFx.Play(shardsFx ? shardsFx : a ? a.sentinelShardsFx : null, e.Pos + Vector3.up * (1.1f * e.scaleMul), Quaternion.identity, 0.7f * sz, 2f);
            float dustHeight = dustFx ? .05f : .65f * e.scaleMul;
            VariantFx.Play(dustFx ? dustFx : a ? a.sentinelDustFx : null, e.Pos + Vector3.up * dustHeight, Quaternion.identity, 0.8f * sz, 2.5f);
            VariantFx.Sound(sound ? sound : a ? a.sentinelWakeSound : null, e.Pos, volume, 1.05f);
        }
    }
}
