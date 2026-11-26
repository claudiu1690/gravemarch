using UnityEngine;

/// Gravemarch World: gentle flicker for a torch, brazier or wightfire light. Cheap: one noise sample per frame.
[RequireComponent(typeof(Light))]
public class FireFlicker : MonoBehaviour
{
    public float amount = 0.18f;   // share of the base intensity
    public float speed = 7f;
    Light lamp; float baseIntensity, seed;

    void Awake() { lamp = GetComponent<Light>(); baseIntensity = lamp.intensity; seed = (transform.position.x * 3.1f + transform.position.z * 7.7f) % 100f; }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f;
        lamp.intensity = baseIntensity * (1f + n * 2f * amount);
    }
}
