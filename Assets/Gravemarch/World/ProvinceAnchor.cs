using UnityEngine;

/// What a province's site gives the player while the province is held. Matches the strings in ProvinceView.site.
public enum ProvinceSite { Forge, Crypt, Shrine, Armoury, Muster, Keep }

/// Gravemarch World: one province on the conquest-map diorama. It sits on the province's banner anchor, so
/// transform.position is ProvinceView.mapPosition. World authors the data; Core reads it and calls SetOwner.
[DisallowMultipleComponent]
public class ProvinceAnchor : MonoBehaviour
{
    [Header("Identity")]
    public string id;                       // stable key, e.g. "cold_harrow"
    public string displayName;              // e.g. "Cold Harrow"
    public Domain domain;                   // the Domain this province grants a rank in while held
    public string faction = "Pale Court";   // who holds it before the player takes it
    public ProvinceSite site;
    public string[] neighbours = new string[0];   // ids of adjacent provinces
    public bool isStronghold;               // the faction's seat: the last battle of the region
    public bool isStart;                    // the player's foothold: held from the first turn
    public string battleScene;              // scene name to load for the battle, e.g. "Battle_ColdHarrow"
    public string battle = "Hold";          // (lead, additive 2026-11-17) "March" or "Hold"; Core copies it to ProvinceView.battle

    // (World, additive 2026-11-18) the wide map: what kind of province this is and which two Domains it can pay in.
    public string kind = "Treasure";        // "Home", "Lord", "Treasure", "Elite" or "Boss" (matches ProvinceView.kind)
    public Domain pointsA, pointsB;         // the two Domains this province pays out in (Core rolls the amounts)
    public string lordName = "";            // left empty by World: Core assigns lords

    [Header("Banner (set by the builder)")]
    public GameObject oursVisual;           // the player's banner cloth
    public GameObject theirsVisual;         // the faction's banner cloth
    public Renderer[] tinted;               // the ground seal under the banner: its material is swapped
    public Material oursMaterial, theirsMaterial;
    public Light glow;                      // small light at the banner
    public Color oursGlow = new Color(1f, 0.56f, 0.18f), theirsGlow = new Color(0.3f, 1f, 0.55f);
    public Renderer[] territory;            // the province's whole ground, draped on the map: tinted ember when ours
    public Material oursTerritory, theirsTerritory;
    public GameObject[] oursOnly;           // shown only while we hold it: planted standards, a campfire
    public GameObject[] theirsOnly;         // shown only while the faction holds it: spiked heads, a wightfire
    public float oursGlowIntensity, theirsGlowIntensity;   // 0 = leave the light's intensity alone
    public GameObject selectedVisual;       // ring shown while the province is selected (off by default)
    public Transform cameraFocus;           // optional: where a close-up camera should look

    [SerializeField] bool held;
    public bool Held => held;
    public string SiteName => site.ToString();
    public Vector3 MapPosition => transform.position;

    /// Shows the province as ours (true) or the faction's (false): swaps the banner cloth, the seal, the glow, the
    /// tint of the whole territory (ember for ours) and the planted standards / spiked heads round the banner.
    public void SetOwner(bool isHeld)
    {
        held = isHeld;
        if (oursVisual) oursVisual.SetActive(isHeld);
        if (theirsVisual) theirsVisual.SetActive(!isHeld);
        var m = isHeld ? oursMaterial : theirsMaterial;
        if (m != null && tinted != null) foreach (var r in tinted) if (r) r.sharedMaterial = m;
        if (glow)
        {
            glow.color = isHeld ? oursGlow : theirsGlow;
            float gi = isHeld ? oursGlowIntensity : theirsGlowIntensity; if (gi > 0f) glow.intensity = gi;
        }
        var tm = isHeld ? oursTerritory : theirsTerritory;
        if (tm != null && territory != null) foreach (var r in territory) if (r) r.sharedMaterial = tm;
        if (oursOnly != null) foreach (var g in oursOnly) if (g) g.SetActive(isHeld);
        if (theirsOnly != null) foreach (var g in theirsOnly) if (g) g.SetActive(!isHeld);
    }

    public void SetSelected(bool on) { if (selectedVisual) selectedVisual.SetActive(on); }

    /// Fills the shared contract view from this anchor (Core decides attackable).
    public ProvinceView ToView(bool attackable = false) => new ProvinceView
    {
        id = id, name = displayName, domain = domain, faction = faction, site = SiteName,
        held = held, attackable = attackable, isStronghold = isStronghold, mapPosition = transform.position,
        kind = kind, pointsA = pointsA, pointsB = pointsB, lordName = lordName, battle = battle,
    };

    // Existing Harrowmark scenes carry the former province name in their serialized anchor.
    void Awake()
    {
        if (id == "redwater" && displayName == "Redwater Ford") displayName = "Redwater Gate";
    }

    void OnDrawGizmos()
    {
        Gizmos.color = held ? oursGlow : theirsGlow;
        Gizmos.DrawWireSphere(transform.position, 0.6f);
    }
}
