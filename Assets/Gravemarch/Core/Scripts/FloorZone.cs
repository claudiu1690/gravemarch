using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Demon fields 2026-12-05 (docs/briefs/demon_fields_and_roster.md A.1, A.2): one data-driven floor rule per battle scene,
    /// baked by the scene's builder (ArenaThornwald, ArenaRing). Two modes:
    ///  Slow (Thornwald's briar): a painted grid of briar share; in briar every body moves at slowSpeed (0.6), the hero
    ///   too, and the hero's roll goes rollShare (half) as far. Brutes, giants and bosses ignore it. Frost's slow stacks on top
    ///   with a floor of 0.4, so nothing stops dead.
    ///  Burn (the Chained Ring): concentric bands (radius, width) light in turn from the outside in: warn, lit, dark. A lit
    ///   band burns every body on it each half second (hero 4% of full health unless rolling; basic demons die in about 2 s,
    ///   brutes, captains, elites and giants take a quarter; Lords and bosses none). The horde will not step onto a warning
    ///   or lit band (Horde treats it as blocked), so it bunches at the edge and floods in when the band goes dark. In a Lord
    ///   duel only the inner band runs. Later in the battle the gap between bands shortens.
    /// No component in the scene: every query returns "no effect".
    public sealed class FloorZone : MonoBehaviour
    {
        public enum Mode { Slow, Burn }
        public static FloorZone I;

        public Mode mode;
        [Header("Slow (painted briar grid, 0-255 = briar share)")]
        public Vector2 gridOrigin;
        public float gridCell = 1f;
        public int gridW, gridH;
        public byte[] grid;
        public float slowSpeed = 0.6f, rollShare = 0.5f, frostFloor = 0.4f;

        [Header("Burn (bands from the outside in)")]
        public Vector3 centre;
        public float[] radii = { 25f, 17f, 9f };
        public float bandWidth = 1.5f;
        public float warn = 1.5f, lit = 4f, gapStart = 11.5f, gapLate = 9.5f, lateAt = 300f;   // dark gap 6 s, 4 s late
        public float heroShare = 0.04f, tick = 0.5f, basicSeconds = 2f, bigShare = 0.25f;
        public Renderer[] bandGlow;              // one per band (radii order): its emission is driven
        public Light[] bandLights;                // band i owns lights [i * lightsPerBand, (i + 1) * lightsPerBand)
        public int lightsPerBand;
        public ParticleSystem[] bandSparks;      // optional: band i owns [i * sparksPerBand, (i + 1) * sparksPerBand); play while it warns or burns
        public int sparksPerBand = 1;
        public Color glowColour = new Color(0.85f, 0.75f, 0.25f);
        public float glowDark = 0.05f, glowWarn = 0.9f, glowLit = 3.2f, lightLit = 3f;

        float clock, nextTick, cycleT;
        int current;                             // band index (into radii) whose cycle is running
        readonly List<Enemy> near = new();
        MaterialPropertyBlock block;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        float[] state;                           // per band: 0 dark, 1 warning, 2 lit
        public static int BurnKills, BurnTicks;   // autotest counters

        void OnEnable() { I = this; state = new float[radii.Length]; clock = cycleT = 0; current = 0; BurnKills = BurnTicks = 0; Paint(); }
        void OnDisable() { if (I == this) I = null; }

        // ------------------------------------------------------------------ slow

        /// Briar share 0..1 at a point (nearest cell).
        public float Briar(Vector3 p)
        {
            if (mode != Mode.Slow || grid == null || grid.Length == 0 || Hero.RingActive) return 0f;   // a Lord duel keeps the briar out
            int x = Mathf.FloorToInt((p.x - gridOrigin.x) / gridCell), z = Mathf.FloorToInt((p.z - gridOrigin.y) / gridCell);
            if (x < 0 || z < 0 || x >= gridW || z >= gridH) return 0f;
            return grid[z * gridW + x] / 255f;
        }

        static bool Big(Enemy e) => e && e.kind != null && (e.kind.id is "brute" or "fiend" || e.Rank >= 3);

        /// An enemy's speed share from the floor (1 = none), before Frost.
        public static float EnemySpeed(Enemy e, Vector3 p)
        {
            var z = I;
            if (!z || z.mode != Mode.Slow || Big(e)) return 1f;
            return Mathf.Lerp(1f, z.slowSpeed, z.Briar(p));
        }

        /// Frost's slow and the floor's together, never below the floor (0.4).
        public static float Combine(float frostSlow, float floor)
        {
            if (floor >= 0.999f) return frostSlow;
            var z = I;
            return Mathf.Max(z ? z.frostFloor : 0.4f, frostSlow * floor);
        }

        public static float HeroSpeed(Vector3 p)
        {
            var z = I;
            return !z || z.mode != Mode.Slow ? 1f : Mathf.Lerp(1f, z.slowSpeed, z.Briar(p));
        }

        public static float RollShare(Vector3 p)
        {
            var z = I;
            return !z || z.mode != Mode.Slow ? 1f : Mathf.Lerp(1f, z.rollShare, z.Briar(p));
        }

        // ------------------------------------------------------------------ burn

        int Band(Vector3 p)
        {
            float r = new Vector2(p.x - centre.x, p.z - centre.z).magnitude;
            for (int i = 0; i < radii.Length; i++)
                if (Mathf.Abs(r - radii[i]) <= bandWidth * 0.5f) return i;
            return -1;
        }

        /// The horde will not step from off a warning or lit band onto it.
        public static bool Blocks(Vector3 from, Vector3 to)
        {
            var z = I;
            if (!z || z.mode != Mode.Burn) return false;
            int b = z.Band(to);
            return b >= 0 && z.state[b] > 0.5f && z.Band(from) != b;
        }

        public static bool Burning(Vector3 p)
        {
            var z = I;
            if (!z || z.mode != Mode.Burn) return false;
            int b = z.Band(p);
            return b >= 0 && z.state[b] > 1.5f;
        }

        void Update()
        {
            if (mode != Mode.Burn) return;
            bool live = GameState.Flow == FlowState.Battle && Battle.I && !Battle.I.over;
            if (!live) return;
            float dt = Time.deltaTime;
            clock += dt; cycleT += dt;
            bool duel = Hero.RingActive;
            int first = duel ? radii.Length - 1 : 0;   // the inner band only in a Lord duel
            if (current < first) { current = first; cycleT = 0; }
            float gap = Mathf.Lerp(gapStart, gapLate, Mathf.Clamp01(clock / Mathf.Max(1f, lateAt)));
            float period = Mathf.Max(warn + lit + 0.5f, gap);   // warn + lit + the dark gap before the next band
            if (cycleT >= period) { current = current + 1 >= radii.Length ? first : current + 1; cycleT -= period; }
            for (int i = 0; i < radii.Length; i++) state[i] = 0;
            state[current] = cycleT < warn ? 1 : cycleT < warn + lit ? 2 : 0;
            if (clock >= nextTick)
            {
                nextTick = clock + tick;
                BurnTick();
            }
            Paint();
        }

        void BurnTick()
        {
            bool any = false;
            for (int i = 0; i < radii.Length; i++) if (state[i] > 1.5f) any = true;
            if (!any) return;
            BurnTicks++;
            var h = Hero.I;
            if (h && !h.Dead && !h.Invulnerable && Burning(h.transform.position))
            {
                Hero.HitTag = "burning ring";
                h.TakeHit(h.HpMax * heroShare, null, hazard: true);   // A4: a hazard never breaks a bone
                Hero.HitTag = null;
            }
            if (!Horde.I) return;
            near.Clear();
            Horde.I.Query(centre, radii[0] + bandWidth, near);
            foreach (var e in near)
            {
                if (!e || !e.Alive || e.kind == null || e.Rank >= 3 || e.kind.behaviour is "lord" or "boss") continue;
                if (!Burning(e.Pos)) continue;
                bool big = e.kind.id is "brute" or "fiend" || e.Rank > 0;
                float share = tick / basicSeconds * (big ? bigShare : 1f);
                if (e.Hurt(e.maxHp * share + 0.01f, e.Pos + Vector3.down, false, 0f, false, "burning ring")) BurnKills++;
            }
        }

        void Paint()
        {
            if (mode != Mode.Burn) return;
            block ??= new MaterialPropertyBlock();
            float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 3f, 0.3f);
            for (int i = 0; i < radii.Length; i++)
            {
                float s = state == null ? 0 : state[i];
                float warmT = s > 1.5f ? 1f : s > 0.5f ? Mathf.Clamp01(cycleT / Mathf.Max(0.05f, warn)) : 0f;
                float k = s > 1.5f ? glowLit * flicker : s > 0.5f ? Mathf.Lerp(glowDark, glowWarn, warmT) * flicker : glowDark;
                if (bandGlow != null && i < bandGlow.Length && bandGlow[i])
                {
                    bandGlow[i].GetPropertyBlock(block);
                    block.SetColor(EmissionId, glowColour * k);
                    bandGlow[i].SetPropertyBlock(block);
                }
                if (bandLights != null)
                    for (int j = i * lightsPerBand; j < (i + 1) * lightsPerBand && j < bandLights.Length; j++)
                        if (bandLights[j]) { bandLights[j].enabled = s > 0.5f; bandLights[j].intensity = lightLit * (s > 1.5f ? flicker : warmT * 0.4f); }
                if (bandSparks != null)
                    for (int j = i * sparksPerBand; j < (i + 1) * sparksPerBand && j < bandSparks.Length; j++)
                    {
                        var ps = bandSparks[j];
                        if (!ps) continue;
                        if (s > 0.5f && !ps.isEmitting) ps.Play(true);
                        else if (s < 0.5f && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
            }
        }
    }
}
