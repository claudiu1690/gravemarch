using System.Collections.Generic;
using UnityEngine;

/// The Muster Hall scene's marks (built by GMMusterHallBuild: the armoury of the approved still v6_dir1_D). Index 0 = the
/// Knight-Marshal (left), 1 = the Sorcerer (right). The heroes never move and the camera holds one wide framing (owner,
/// 2026-12-05: no zoom toward the chosen hero). Choosing a hero glides the key spotlight to him, lifts his own light rig
/// to full and lets the other's fall to `otherLight` (his own static key comes up so he stays readable). Apply(t) sets
/// all of it for t in 0..1 (0 = the Knight-Marshal chosen, 1 = the Sorcerer).
public class GMMusterHallStage : MonoBehaviour
{
    public Transform[] spot = new Transform[2];          // where each hero stands, all the time
    public Transform[] cameraPose = new Transform[2];    // the one fixed camera (both entries are the same pose)
    public Transform[] spotPose = new Transform[2];      // the gliding key spotlight's pose for each chosen hero
    public Light spotlight;
    public GameObject[] lit = new GameObject[2];         // a hero's own rim and face key: full when chosen, otherLight when not
    public GameObject[] shade = new GameObject[2];       // his own key at otherLight strength while the other is chosen
    public Light[] brazier = new Light[2];               // the fire beside each hero (hearth / wall bowl), swells on a choice
    public Transform[] flareAt = new Transform[2];
    public GameObject flare;                             // owned ParticleFX spark burst played on the chosen side
    public float fieldOfView = 34f;
    public float otherLight = .85f;
    public GameObject handFire;                          // inactive template: the Sorcerer's hand fire, world-sized
    public Vector3 handFireAnchor;                       // its root, in the Sorcerer's left-hand bone space (built pose)
    public ParticleSystem[] fires = new ParticleSystem[0];   // the room's fires, seeded at build time
    public float fireWarm = 2.6f;

    readonly Dictionary<Light, float> baseIntensity = new();
    readonly float[] pulse = new float[2];

    internal static GMMusterHallStage Current => FindAnyObjectByType<GMMusterHallStage>();

    void Awake()
    {
        Record();
        // The room's fires start from their fixed seeds, already burning, so every visit looks the same.
        foreach (var ps in fires)
        {
            if (!ps) continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Simulate(fireWarm, true, true);
            ps.Play(true);
        }
    }

    void Record()
    {
        if (baseIntensity.Count > 0) return;
        foreach (var l in GetComponentsInChildren<Light>(true)) baseIntensity[l] = l.intensity;
        foreach (var l in brazier) if (l) baseIntensity[l] = l.intensity;
    }

    float Base(Light l) => baseIntensity.TryGetValue(l, out float b) ? b : l.intensity;

    void Scale(GameObject group, float amount)
    {
        if (!group) return;
        group.SetActive(amount > .001f);
        foreach (var l in group.GetComponentsInChildren<Light>(true)) l.intensity = Base(l) * amount;
    }

    internal void Apply(float t)
    {
        Record();
        t = Mathf.Clamp01(t);
        if (spotlight && spotPose[0] && spotPose[1])
        {
            spotlight.transform.SetPositionAndRotation(Vector3.Lerp(spotPose[0].position, spotPose[1].position, t),
                Quaternion.Slerp(spotPose[0].rotation, spotPose[1].rotation, t));
            // A little dimmer mid-glide, so the move reads as one light travelling.
            spotlight.intensity = Base(spotlight) * (1f - .15f * Mathf.Sin(t * Mathf.PI));
        }
        for (int i = 0; i < 2; i++)
        {
            float on = Mathf.SmoothStep(0, 1, i == 0 ? 1f - t : t);
            Scale(lit[i], Mathf.Lerp(otherLight, 1f, on));
            Scale(shade[i], 1f - on);
        }
    }

    /// The choice's mark: the fire beside the chosen hero flares (a spark burst and a short swell of its light).
    internal void Flare(int hero)
    {
        pulse[hero] = 1f;
        if (flare && flareAt[hero])
        {
            var fx = Instantiate(flare, flareAt[hero].position, Quaternion.identity);
            fx.transform.localScale *= .4f;
            // Ember sparks: the burst's own start colour is warmed (its shipped material is kept).
            foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .62f, .26f, 1f), new Color(1f, .42f, .12f, 1f));
            }
            Destroy(fx, 3f);
        }
    }

    /// The Sorcerer's hand fire (hall only): a copy of the template on his left-hand bone, started from its seeds.
    internal GameObject AttachHandFire(Transform leftHand)
    {
        if (!handFire || !leftHand) return null;
        var fx = Instantiate(handFire, leftHand, false);
        fx.name = "Hand fire";
        fx.SetActive(true);
        HoldHandFire(fx.transform, leftHand);
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(false))
        {
            if (ps.transform.parent && ps.transform.parent.GetComponentInParent<ParticleSystem>()) continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Simulate(fireWarm, true, true);
            ps.Play(true);
        }
        return fx;
    }

    /// Every frame after the idle: the fire follows the hand but stays upright and at its built world size.
    internal void HoldHandFire(Transform fx, Transform leftHand)
    {
        if (!fx || !leftHand) return;
        var s = leftHand.lossyScale;
        fx.localScale = new Vector3(1f / Mathf.Max(1e-4f, Mathf.Abs(s.x)), 1f / Mathf.Max(1e-4f, Mathf.Abs(s.y)), 1f / Mathf.Max(1e-4f, Mathf.Abs(s.z)));
        fx.SetPositionAndRotation(leftHand.TransformPoint(handFireAnchor), Quaternion.identity);
    }

    void Update()
    {
        for (int i = 0; i < 2; i++)
        {
            if (!brazier[i]) continue;
            pulse[i] = Mathf.MoveTowards(pulse[i], 0, Time.unscaledDeltaTime * 1.6f);
            brazier[i].intensity = Base(brazier[i]) * (1f + .7f * pulse[i] * pulse[i]);
        }
    }
}
