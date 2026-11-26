using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 23 (spec r23_step5 sections 0 and 2): the March's pursuers. One colour, EnrageColour, means "this gives nothing".
    ///   Mark(e)    : from the pursuer's spawn, a faint ground wisp in EnrageColour (30%) at its feet.
    ///   Enrage(e)  : at 6:00, the full look: the weapon glows in EnrageColour, a rim of it lights the body, the wisp is stronger.
    ///   Unmark(e)  : on death or despawn (pooled enemies), takes everything off.
    /// Core calls these three; a small driver keeps the overlays on (Enemy.SetMat replaces body materials on flash, tell and
    /// frost, so the rim is re-applied when it goes missing). Red stays the captain's and elite's warning: the enrage look is a
    /// cold fresnel rim and a steady weapon glow, never the red wind-up glint.
    public static class GMFxPursuit
    {
        /// The candidates of spec section 0. The owner picked B, witchfire magenta (2026-11-22).
        public static readonly Color Teal = new(0.05f, 1.0f, 0.72f), Magenta = new(1.0f, 0.15f, 0.62f), Sulphur = new(1.0f, 0.92f, 0.15f);
        /// THE enrage colour (the lead: one constant). Set before the battle; changing it re-tints the shared materials.
        public static Color EnrageColour { get => colour; set { colour = value; tinted = false; } }
        static Color colour = Magenta;   // owner pick, 2026-11-22: B witchfire magenta
        public const float Hdr = 2.5f;
        /// Round 24 (owner note 4: "i couldn't tell the mobs that don't give xp"): a follower's strength before 6:00, between the old
        /// faint wisp (0.3) and enraged (1.0): the ring and pool at 0.65 and a soft body rim (no weapon glow, which stays enraged-only).
        public const float FollowerK = 0.65f;

        // ------------------------------------------------------------------ materials (built at runtime from the Trim shader, per colour)

        static readonly Dictionary<Color, (Material weapon, Material rim)> mats = new();
        static bool tinted;
        static readonly Dictionary<Color, Material> softs = new();
        public static Material SoftRim(Color c) { Materials(c); return softs[c]; }

        /// The weapon glow and the body rim for a colour (shared by every enemy with that colour).
        public static (Material weapon, Material rim) Materials(Color c)
        {
            if (mats.TryGetValue(c, out var m) && m.weapon) return m;
            var sh = Shader.Find("Gravemarch/FX/Trim");
            var w = new Material(sh) { name = "Enrage_Weapon" };
            w.SetColor("_Color", (c * Hdr).linear); w.SetFloat("_Power", 1.4f); w.SetFloat("_Intensity", 1.6f); w.SetFloat("_Pulse", 0.25f); w.SetFloat("_PulseSpeed", 0.9f);
            var r = new Material(sh) { name = "Enrage_Rim" };
            r.SetColor("_Color", (c * Hdr).linear); r.SetFloat("_Power", 3.2f); r.SetFloat("_Intensity", 0.75f); r.SetFloat("_Pulse", 0.15f); r.SetFloat("_PulseSpeed", 0.5f);
            var soft = new Material(sh) { name = "Enrage_RimSoft" };
            soft.SetColor("_Color", (c * Hdr).linear); soft.SetFloat("_Power", 3.6f); soft.SetFloat("_Intensity", 0.3f); soft.SetFloat("_Pulse", 0f); soft.SetFloat("_PulseSpeed", 0f);
            mats[c] = (w, r); softs[c] = soft;
            return (w, r);
        }

        // ------------------------------------------------------------------ the pursuers

        class Mark_ { public Enemy e; public GameObject wisp; public bool enraged; public Color c; public float wispK; }
        static readonly Dictionary<Enemy, Mark_> marked = new();
        static MaterialPropertyBlock mpb;
        static readonly int IdEdge = Shader.PropertyToID("_ColorEdge"), IdMid = Shader.PropertyToID("_ColorMid"), IdCore = Shader.PropertyToID("_ColorCore");

        /// Editor/sheet use: mark with a given colour instead of EnrageColour.
        public static void Mark(Enemy e) => Mark(e, colour);
        public static void Mark(Enemy e, Color c)
        {
            if (!e || marked.ContainsKey(e)) return;
            EnsureDriver();
            var m = new Mark_ { e = e, c = c, wispK = FollowerK };
            m.wisp = FxPool.Play("pursuit_wisp", e.Pos, Quaternion.identity, 1f, 3600f, default, e.transform);
            Tint(m.wisp, c, FollowerK);
            marked[e] = m;
            Apply(m);   // round 24: the soft body rim from the start
        }

        public static void Enrage(Enemy e) => Enrage(e, colour);
        public static void Enrage(Enemy e, Color c)
        {
            if (!e) return;
            if (!marked.TryGetValue(e, out var m)) { Mark(e, c); m = marked[e]; }
            m.enraged = true; m.c = c; m.wispK = 1f;
            if (m.wisp) FxPool.Stop(m.wisp, 0f);
            m.wisp = FxPool.Play("pursuit_wisp_enraged", e.Pos, Quaternion.identity, 1f, 3600f, default, e.transform);
            Tint(m.wisp, c, 1f);
            Apply(m);
        }

        /// Enrages every marked pursuer (Core's 6:00 call can be this one line).
        public static void EnrageAll() { foreach (var e in new List<Enemy>(marked.Keys)) Enrage(e, marked[e].c); }

        public static void Unmark(Enemy e)
        {
            if (!e || !marked.TryGetValue(e, out var m)) return;
            if (m.wisp) FxPool.Stop(m.wisp, 0f);
            Strip(e);
            marked.Remove(e);
        }

        public static bool IsMarked(Enemy e) => e && marked.ContainsKey(e);

        static void Tint(GameObject go, Color c, float k)
        {
            if (!go) return;
            mpb ??= new MaterialPropertyBlock();
            Color cl = c.linear;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("fin_")) continue;
                mpb.Clear();
                mpb.SetColor(IdEdge, cl * 0.25f * k); mpb.SetColor(IdMid, cl * 1.1f * k); mpb.SetColor(IdCore, Color.Lerp(cl, Color.white, 0.35f) * 1.6f * k);
                r.SetPropertyBlock(mpb);
            }
        }

        static bool Has(Renderer r, Material m) { foreach (var x in r.sharedMaterials) if (x == m) return true; return false; }
        static void Append(Renderer r, Material m)
        {
            if (!r || Has(r, m)) return;
            var a = r.sharedMaterials; var b = new Material[a.Length + 1]; a.CopyTo(b, 0); b[a.Length] = m; r.sharedMaterials = b;
        }
        static void Remove(Renderer r)
        {
            if (!r) return;
            var a = r.sharedMaterials; int keep = 0;
            foreach (var x in a) if (!x || !x.name.StartsWith("Enrage_")) keep++;
            if (keep == a.Length) return;
            var b = new Material[keep]; int k = 0; foreach (var x in a) if (!x || !x.name.StartsWith("Enrage_")) b[k++] = x;
            r.sharedMaterials = b;
        }

        static void Apply(Mark_ m)
        {
            var (w, rim) = Materials(m.c); var soft = softs[m.c];
            if (m.enraged)
            {
                if (m.e.weapon != null) foreach (var r in m.e.weapon) Append(r, w);
                if (m.e.rends != null) foreach (var r in m.e.rends) { RemoveOne(r, soft); Append(r, rim); }
            }
            else if (m.e.rends != null) foreach (var r in m.e.rends) Append(r, soft);
        }
        static void RemoveOne(Renderer r, Material m)
        {
            if (!r || !Has(r, m)) return;
            var a = r.sharedMaterials; var b = new List<Material>(a); b.Remove(m); r.sharedMaterials = b.ToArray();
        }
        static void Strip(Enemy e)
        {
            if (e.weapon != null) foreach (var r in e.weapon) Remove(r);
            if (e.rends != null) foreach (var r in e.rends) Remove(r);
        }

        // ------------------------------------------------------------------ the driver (keeps the overlays on; drops the dead)

        static GameObject driver;
        static void EnsureDriver() { if (driver) return; driver = new GameObject("[GMFxPursuit]"); driver.AddComponent<GMFxPursuitDriver>(); }
        static int frame;

        internal static void Tick()
        {
            if (++frame % 6 != 0 || marked.Count == 0) return;
            List<Enemy> gone = null;
            foreach (var kv in marked)
            {
                var e = kv.Key;
                if (!e || !e.Alive || !e.gameObject.activeInHierarchy) { (gone ??= new()).Add(e); continue; }
                Apply(kv.Value);   // Enemy.SetMat may have replaced the body materials (flash, tell, frost)
            }
            if (gone != null) foreach (var e in gone) { var m = marked[e]; if (m.wisp) FxPool.Stop(m.wisp, 0f); if (e) Strip(e); marked.Remove(e); }
        }

        internal static void Clear() { marked.Clear(); }
    }

    public class GMFxPursuitDriver : MonoBehaviour
    {
        void LateUpdate() => GMFxPursuit.Tick();
        void OnDestroy() => GMFxPursuit.Clear();
    }
}
