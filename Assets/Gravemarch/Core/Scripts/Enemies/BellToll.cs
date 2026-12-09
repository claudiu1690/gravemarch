using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// P14 Bell-bearer (brief B.2): each slam tolls the bell on its back (a deep bell, a dust burst shaken off the ground):
    /// Risen Soldiers within `radius` move speedBonus faster for `seconds` (a dust trail at their feet while it lasts).
    /// A slam is any blow it lands (Enemy.atkStruck rises). The haste sets Enemy.speedAbs (Horde's absolute chase
    /// speed) to 1.2 x what the body would walk at, then puts the old value back; a new toll refreshes it.
    public sealed class BellToll : EnemyVariant
    {
        public float radius = 10f, speedBonus = 0.2f, seconds = 3f;
        [Tooltip("EnemyKind ids that count as Risen Soldiers.")] public string[] soldierIds = { "skeleton" };
        [Tooltip("Dust trails shown per toll (the haste itself has no cap).")] public int maxTrails = 10;
        public AudioClip sound; public GameObject dustFx, trailFx;
        public float volume = 1f, pitch = 0.7f;

        int struck;
        static readonly List<Haste> hasted = new();
        static bool hooked;
        public static int Tolls, LastHasted; public static float LastMultiplier;   // tests

        struct Haste { public Enemy e; public int serial; public float until, oldAbs; public GameObject trail; }

        protected override void OnLife(float now) => struck = e.atkStruck;

        protected override void OnTick(float dt, float now)
        {
            if (e.atkStruck == struck) return;
            struck = e.atkStruck;
            Toll(now);
        }

        internal void Toll(float now)
        {
            Tolls++;
            Hook();
            var a = VariantAssets.I;
            VariantFx.Play(dustFx ? dustFx : a ? a.bellDustFx : null, e.Pos + Vector3.up * 0.05f, Quaternion.identity, 1.2f * Mathf.Max(1f, e.scaleMul), 2.5f);
            VariantFx.Sound(sound ? sound : a ? a.bellTollSound : null, e.Pos, volume, pitch);
            int n = 0, trails = 0;
            foreach (var o in Enemy.All)
            {
                if (!o || o == e || !o.Alive || o.kind == null || System.Array.IndexOf(soldierIds, o.kind.id) < 0) continue;
                if (Flat(o.Pos, e.Pos) > radius) continue;
                n++;
                int i = hasted.FindIndex(x => x.e == o && x.serial == o.serial);
                if (i >= 0) { var h = hasted[i]; h.until = now + seconds; hasted[i] = h; continue; }
                float baseSpeed = o.speedAbs > 0f ? o.speedAbs : o.kind.speed * Horde.SpeedMul;
                var rec = new Haste { e = o, serial = o.serial, until = now + seconds, oldAbs = o.speedAbs };
                o.speedAbs = baseSpeed * (1f + speedBonus);
                LastMultiplier = o.speedAbs / baseSpeed;
                if (trails++ < maxTrails)
                    rec.trail = VariantFx.Play(trailFx ? trailFx : a ? a.hasteTrailFx : null, o.Pos + Vector3.up * 0.1f, o.transform.rotation, 0.6f, seconds, o.transform);
                hasted.Add(rec);
            }
            LastHasted = n;
        }

        static void Hook()
        {
            if (hooked) return;
            hooked = true;
            VariantTicker.Ensure();
            VariantTicker.Ticks += TickHaste;
        }

        /// Ends each haste on time (or when the body dies or is reused).
        internal static void TickHaste(float dt, float now)
        {
            for (int i = hasted.Count - 1; i >= 0; i--)
            {
                var h = hasted[i];
                bool same = h.e && h.e.serial == h.serial;
                if (same && h.e.Alive && now < h.until) continue;
                if (same) h.e.speedAbs = h.oldAbs;
                hasted.RemoveAt(i);
            }
        }

        public static int Active => hasted.Count;
        internal static void ResetForTests() { hasted.Clear(); }
    }
}
