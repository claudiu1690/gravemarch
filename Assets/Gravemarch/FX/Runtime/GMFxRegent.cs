using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 27: the Pale Regent and his Oath-bearers (spec r27_round3_spec section 3). Wards grave green; round 30 made his
    /// swings and the rune ring Hex violet (his sword flame and spells are in GMFxRegentHex.cs). Core A calls these.
    public static partial class GMFxRegent
    {
        /// A warded Oath-bearer (or the Regent on his dais: regent = true): the ward ring follows the body. Returns the handle.
        public static GameObject Ward(Enemy e, bool regent = false)
            => e ? FxPool.Play(regent ? "regent_ward" : "oath_ward", e.Pos, Quaternion.identity, 1f, 3600f, default, e.transform) : null;

        /// The ward ends (0:45, 2:30, 4:15; the bell): stops the ward and plays the unward moment at the feet.
        public static void Unward(GameObject ward, Vector3 feet)
        {
            if (ward) FxPool.Stop(ward, 0f);
            FxPool.Play("oath_unward", feet, Quaternion.identity, 1f, 1.6f);
        }

        /// Round 30b: fired by Sweep and Lunge ("sweep" / "lunge"), for the proof harness.
        public static event System.Action<string> Swung;
        static readonly Color SwEdge = new(0.10f, 0.07f, 0.30f), SwMid = new(0.42f, 0.38f, 1f), SwCore = new(0.82f, 0.82f, 1f);

        /// The sword SwordFlame was fitted to (Core's GM_Weapon), when the caller does not pass one.
        static Transform SwordOf(Enemy e) { var b = e ? e.GetComponentInChildren<GMFxRegentBlade>(true) : null; return b ? b.transform.parent : null; }

        /// His sweep, at the swing's hit frame. Round 30b: drawn along the blade's real path (GMFxBossBlade) from 0.4 s before
        /// to 0.15 s after; sword defaults to the one SwordFlame is on. Without a sampled sword: the re-centred Hovl arc at his
        /// chest height (scaled by his size).
        public static void Sweep(Enemy regent, Transform sword = null, float roll = -20f)
        {
            if (!regent) return;
            sword = sword ? sword : SwordOf(regent);
            if (sword) GMFxBossBlade.Follow(sword);
            if (!GMFxBossBlade.Slash(sword, SwEdge, SwMid, SwCore))
            {
                var f = Flat(regent.transform.forward); float k = regent.transform.lossyScale.y;
                FxPool.Play("regent_sweep", regent.Pos + Vector3.up * 1.3f * k, Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, roll), 1f, 1.2f);
            }
            Swung?.Invoke("sweep");
        }
        /// Old call shape (round 27) kept: Sweep(regent, roll).
        public static void Sweep(Enemy regent, float roll) => Sweep(regent, null, roll);

        /// His 8 m lunge, as he starts it, along `dir`. Round 30b: the thrust starts at the blade's mid-point (its height and
        /// place now), and the ribbon follows the blade; without a sampled sword, from his chest height (scaled by his size).
        public static void Lunge(Enemy regent, Vector3 dir, Transform sword = null)
        {
            if (!regent) return; var f = Flat(dir.sqrMagnitude > 0.01f ? dir : regent.transform.forward);
            sword = sword ? sword : SwordOf(regent);
            if (sword) GMFxBossBlade.Follow(sword);
            Vector3 at = regent.Pos + Vector3.up * 1.1f * regent.transform.lossyScale.y;
            if (GMFxBossBlade.Blade(sword, out var mid, out _, out _)) { at = mid; at.y = Mathf.Max(at.y, regent.Pos.y + 0.4f); }
            FxPool.Play("regent_lunge", at, Quaternion.LookRotation(f), 1f, 1.2f);
            GMFxBossBlade.Slash(sword, SwEdge, SwMid, SwCore);
            Swung?.Invoke("lunge");
        }

        /// The 6 m ring of grave runes: the tell plays 1.2 s, the strike lands at 1.2 s: apply the damage 1.2 s after this call.
        public static void Runes(Vector3 centre) => FxPool.Play("regent_runes", centre, Quaternion.identity, 1f, 2.6f);
        public const float RunesStrikeAt = 1.2f;

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }
    }
}
