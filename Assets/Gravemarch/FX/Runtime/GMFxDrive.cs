using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 18: the per-frame inputs of the two library effects that Core drives. FxPool strips every script from a pooled
    /// effect, so the drive is a static call on the GameObject that FxPool.Play returned. Both calls are cheap (no allocation)
    /// and safe on a null or recycled object.
    public static class GMFxDrive
    {
        /// archer_aim (Pale Court) / archer_aim_cinder (Cinder Host): call every frame of the draw, with the bow point, the
        /// target point and the draw progress (0 = the draw starts, 1 = release). Stop the effect with linger 0 at release.
        /// The line runs from `from` to 0.35 m short of `to`, so it never stabs into the target's body.
        public static void Aim(GameObject fx, Vector3 from, Vector3 to, float draw01)
        {
            if (!fx) return;
            var lr = fx.GetComponent<LineRenderer>(); if (!lr) return;
            Vector3 d = to - from; float len = d.magnitude;
            if (len < 0.6f) { lr.enabled = false; return; }
            lr.enabled = true;
            fx.transform.SetPositionAndRotation(from, Quaternion.LookRotation(d / len));
            lr.SetPosition(0, Vector3.zero);
            lr.SetPosition(1, new Vector3(0f, 0f, len - 0.35f));
            var c = new Color(1f, 1f, 1f, Mathf.Clamp01(draw01));
            lr.startColor = c; lr.endColor = c;
        }

        // ------------------------------------------------------------------ emissive trims on specials (brief D)

        const string TrimShader = "Gravemarch/FX/Trim";
        static Material stormTrim;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStormTrim()
        {
            if (stormTrim) Object.Destroy(stormTrim);
            stormTrim = null;
        }

        /// The weapon-edge overlay for a rank ("captain", "elite", "warden", "champion"): the material of the library prefab
        /// trim_weapon_<rank> (kept in the FX library so GMFxWarmup warms its shader). Null if the library lacks it.
        public static Material TrimMaterial(string rank)
        {
            var pf = Core.Library.Fx("trim_weapon_" + rank);
            var r = pf ? pf.GetComponentInChildren<Renderer>(true) : null;
            return r ? r.sharedMaterial : null;
        }

        /// Appends the rank's weapon-edge overlay as an extra material slot on each weapon renderer (once; calling again
        /// replaces the rank). The weapon's own materials stay first, so the tell glow's property block still works.
        public static void AddWeaponTrim(Renderer[] weapon, string rank)
        {
            AddWeaponTrim(weapon, TrimMaterial(rank));
        }

        internal static bool AddStormTrim(Renderer[] weapon)
        {
            if (!stormTrim)
            {
                var source = TrimMaterial("captain");
                if (!source) return false;
                stormTrim = new Material(source) { name = "Storm weapon edge", hideFlags = HideFlags.HideAndDontSave };
                stormTrim.SetColor("_Color", new Color32(191, 230, 255, 255));
                stormTrim.SetFloat("_Intensity", .85f);
                stormTrim.SetFloat("_Pulse", .08f);
            }
            return AddWeaponTrim(weapon, stormTrim);
        }

        static bool AddWeaponTrim(Renderer[] weapon, Material trim)
        {
            if (!trim || weapon == null || weapon.Length == 0) return false;
            RemoveWeaponTrim(weapon);
            foreach (var r in weapon)
            {
                if (!r) continue;
                var mats = r.sharedMaterials;
                var arr = new Material[mats.Length + 1]; mats.CopyTo(arr, 0); arr[mats.Length] = trim;
                r.sharedMaterials = arr;
            }
            return true;
        }

        /// Takes any trim overlay off again (a pooled enemy reused as a non-special, or on despawn).
        public static void RemoveWeaponTrim(Renderer[] weapon)
        {
            if (weapon == null) return;
            foreach (var r in weapon)
            {
                if (!r) continue;
                var mats = r.sharedMaterials; int keep = 0;
                foreach (var m in mats) if (!m || m.shader.name != TrimShader) keep++;
                if (keep == mats.Length) continue;
                var arr = new Material[keep]; int k = 0;
                foreach (var m in mats) if (!m || m.shader.name != TrimShader) arr[k++] = m;
                r.sharedMaterials = arr;
            }
        }

        /// trim_eyes_pale / trim_eyes_cinder: places the two eye glints in front of the head bone; call every frame after
        /// animation. `facing` = the enemy's facing, `scale` = its scale; `up`, `fwd` = the eye point from the head bone in
        /// metres at scale 1 (the defaults fit most round-18 specials; per-body values in docs/vfx_state_r18.md).
        public static void Eyes(GameObject fx, Transform head, Vector3 facing, float scale, float up = 0.09f, float fwd = 0.14f)
        {
            if (!fx || !head) return;
            facing.y = 0; if (facing.sqrMagnitude < 1e-4f) facing = Vector3.forward; facing.Normalize();
            fx.transform.SetPositionAndRotation(head.position + Vector3.up * (up * scale) + facing * (fwd * scale), Quaternion.LookRotation(facing));
            fx.transform.localScale = Vector3.one * scale;
        }

        static readonly ParticleSystem.Particle[] buf = new ParticleSystem.Particle[4];

        /// shrine_circle: how full the progress ring is (kills / need, 0 to 1), filling clockwise from the effect's +Z.
        /// Call it whenever the count changes and once a frame for the first few frames after FxPool.Play (the ring's particle
        /// is born on the first simulated frame; until then the call does nothing and the ring shows empty).
        public static void ShrineFill(GameObject fx, float fill01)
        {
            if (!fx) return;
            var t = fx.transform.Find("fill"); if (!t) return;
            var ps = t.GetComponent<ParticleSystem>(); if (!ps) return;
            // particle colours reach the shader converted to linear, so the wipe value is written gamma-encoded
            byte b = (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(Mathf.Clamp01(fill01)) * 255f);
            int n = ps.GetParticles(buf);
            for (int i = 0; i < n; i++) buf[i].startColor = new Color32(255, 255, b, 255);
            if (n > 0) ps.SetParticles(buf, n);
        }
    }
}
