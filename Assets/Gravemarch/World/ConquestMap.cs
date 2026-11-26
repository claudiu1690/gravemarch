using System.Collections.Generic;
using UnityEngine;

/// Gravemarch World: sits on the root of a Conquest_<Region> scene and lists its provinces. A convenience for Core;
/// the provinces can also be found with FindObjectsByType<ProvinceAnchor>().
public class ConquestMap : MonoBehaviour
{
    public string regionName;
    public string faction = "Pale Court";
    public Camera conquestCamera;                 // the fixed high camera, named "ConquestCamera"
    public ProvinceAnchor[] provinces = new ProvinceAnchor[0];

    public static void UpdateDomains(ProvinceAnchor p)
    {
        (p.pointsA, p.pointsB) = ProvinceDomains.Migrate(p.id, p.domain, p.pointsB);
        p.domain = p.pointsA;
    }

    void Awake() { foreach (var p in provinces) if (p) UpdateDomains(p); }

    public ProvinceAnchor Find(string id)
    {
        foreach (var p in provinces) if (p && p.id == id) return p;
        return null;
    }

    public ProvinceAnchor StartProvince { get { foreach (var p in provinces) if (p && p.isStart) return p; return null; } }
    public ProvinceAnchor Stronghold { get { foreach (var p in provinces) if (p && p.isStronghold) return p; return null; } }

    /// A province can be attacked when it is not held and touches a held one.
    public bool IsAttackable(ProvinceAnchor p)
    {
        if (!p || p.Held) return false;
        foreach (var n in p.neighbours) { var q = Find(n); if (q && q.Held) return true; }
        return false;
    }

    /// Contract views for GameState.Provinces, in authoring order.
    public List<ProvinceView> ToViews()
    {
        var list = new List<ProvinceView>();
        foreach (var p in provinces) if (p) list.Add(p.ToView(IsAttackable(p)));
        return list;
    }

    /// Start-of-campaign state: only the start province is held.
    public void ResetOwnership() { foreach (var p in provinces) if (p) p.SetOwner(p.isStart); }
}
