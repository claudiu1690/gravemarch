using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Probe the visible meshes, without hitting the gameplay floor box, blockers or other props.
internal sealed class GroundSnap : IDisposable
{
    readonly List<MeshCollider> probes = new List<MeshCollider>();

    internal GroundSnap(params Transform[] surfaces)
    {
        try
        {
            foreach (var surface in surfaces)
            {
                var mesh = surface.GetComponent<MeshFilter>().sharedMesh;
                var go = new GameObject("Ground snap probe") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(surface, false);
                var probe = go.AddComponent<MeshCollider>();
                probes.Add(probe);
                probe.sharedMesh = mesh;
            }
            Physics.SyncTransforms();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal bool TryHeight(Vector3 point, out float height)
    {
        height = float.NegativeInfinity;
        var ray = new Ray(new Vector3(point.x, 200f, point.z), Vector3.down);
        foreach (var probe in probes)
            if (probe.Raycast(ray, out var hit, 400f))
                height = Mathf.Max(height, hit.point.y);
        return height > float.NegativeInfinity;
    }

    // Use the lowest of the supported samples so the downhill corners of a rigid base are buried too.
    internal bool TryHeight(Bounds footprint, out float height, float ceiling = float.PositiveInfinity)
    {
        if (!TryHeight(footprint.center, out height) || height > ceiling)
            return false;
        if (Mathf.Max(footprint.size.x, footprint.size.z) < 1.25f)
            return true;

        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var corner = footprint.center + new Vector3(x * footprint.extents.x, 0, z * footprint.extents.z);
                if (!TryHeight(corner, out float y) || y > ceiling)
                    return false;
                height = Mathf.Min(height, y);
            }
        return true;
    }

    internal bool TrySeat(GameObject prop, float sink, float ceiling = float.PositiveInfinity)
    {
        var bounds = WorldKit.BoundsOf(prop);
        if (!TryHeight(bounds, out float y, ceiling))
            return false;
        prop.transform.position += Vector3.up * (y - bounds.min.y - sink);
        return true;
    }

    public void Dispose()
    {
        foreach (var probe in probes)
            if (probe) Object.DestroyImmediate(probe.gameObject);
        probes.Clear();
    }
}
