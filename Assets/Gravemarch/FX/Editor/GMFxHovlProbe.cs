using System.Text;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.FXEditor
{
    /// Round 30b: where Hovl's slash arcs actually sit relative to their prefab root (for re-centring). Writes docs/vfx_hovl_probe.txt.
    public static class GMFxHovlProbe
    {
        public static void Run()
        {
            var sb = new StringBuilder();
            foreach (var key in new[] { "regent_sweep", "regent_lunge", "swing_greatsword" })
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(GMFxKit.Root + "Sigil/FX_Sigil_" + key + ".prefab");
                if (!pf) { sb.AppendLine(key + " MISSING"); continue; }
                var go = Object.Instantiate(pf); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
                sb.AppendLine("== " + key);
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var r = ps.GetComponent<ParticleSystemRenderer>(); var m = ps.main; var sh = ps.shape;
                    sb.AppendLine($"  {Path(ps.transform, go.transform)} pos {ps.transform.position:F2} rot {ps.transform.rotation.eulerAngles:F0} lossy {ps.transform.lossyScale:F2} mode {r.renderMode} mesh {(r.mesh ? r.mesh.name + " " + r.mesh.bounds : "-")} align {r.alignment} space {m.simulationSpace} size3D {m.startSize3D} size {m.startSize.constant:F2}/{m.startSizeX.constant:F2},{m.startSizeY.constant:F2},{m.startSizeZ.constant:F2} rot3D {m.startRotation3D} rotXYZ {m.startRotationX.constant * Mathf.Rad2Deg:F0},{m.startRotationY.constant * Mathf.Rad2Deg:F0},{m.startRotationZ.constant * Mathf.Rad2Deg:F0} shape {(sh.enabled ? sh.shapeType + " r" + sh.radius.ToString("F2") + " pos" + sh.position + " rot" + sh.rotation : "off")} life {m.startLifetime.constant:F2} delay {m.startDelay.constant:F2}");
                    ps.Simulate(0.12f, false, true);
                    var arr = new ParticleSystem.Particle[ps.particleCount]; int n = ps.GetParticles(arr);
                    for (int i = 0; i < Mathf.Min(n, 3); i++)
                    {
                        var p = arr[i].position; if (m.simulationSpace == ParticleSystemSimulationSpace.Local) p = ps.transform.TransformPoint(p);
                        sb.AppendLine($"     p{i} world {p:F2} rot3 {arr[i].rotation3D:F0} size3 {arr[i].GetCurrentSize3D(ps):F2}");
                    }
                }
                Object.DestroyImmediate(go);
            }
            System.IO.File.WriteAllText("docs/vfx_hovl_probe.txt", sb.ToString());
            Debug.Log("[GMFxHovlProbe] done");
        }
        static string Path(Transform t, Transform root) { var s = t.name; while (t.parent && t != root) { t = t.parent; s = t.name + "/" + s; } return s; }
    }
}
