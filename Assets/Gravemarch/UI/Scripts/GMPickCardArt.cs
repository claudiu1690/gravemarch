using Gravemarch.Core;
using UnityEngine;

/// Owned card art and one-shots shared between the level-up picker and field rewards.
public sealed class GMPickCardArt : ScriptableObject
{
    static GMPickCardArt loaded;
    internal static GMPickCardArt Load() => loaded ? loaded : loaded = Resources.Load<GMPickCardArt>("GMPickCardArt");

    public Sprite leather, goldFrame, diamond, diamondBack, vignette, banner, rune, sweep, grain, scratches;
    public Material grainMultiply;
    public Texture2D spark, dust;
    public GameObject knightSparks;
    public AudioClip deal, rare, legendary, hover, impact, frost, hex, blood, bone, ember, returnWhoosh;

    internal static void SparkKnight(Color ink, bool legendary = false)
    {
        var hero = Hero.I;
        var art = Load();
        var source = art && art.knightSparks ? art.knightSparks.GetComponent<ParticleSystem>() : null;
        if (!hero || !source) return;
        var sparks = Instantiate(source, hero.transform.position + Vector3.up * .85f, Quaternion.identity, hero.transform);
        sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sparks.main;
        main.useUnscaledTime = true;
        main.loop = false;
        main.duration = .25f;
        main.simulationSpeed = 1f;
        main.prewarm = false;
        main.startDelay = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSize = new ParticleSystem.MinMaxCurve(.025f, .05f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.7f, 3.4f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(.23f, .48f);
        main.startColor = new ParticleSystem.MinMaxGradient(ink, Color.Lerp(ink, GMMenuStyle.Parchment, .6f));
        main.gravityModifier = .32f;
        main.stopAction = ParticleSystemStopAction.None;
        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.rotation = new Vector3(-90, 0, 0);
        shape.radius = .20f;
        shape.angle = 24;
        var noise = sparks.noise;
        noise.enabled = false;
        var speedLimit = sparks.limitVelocityOverLifetime;
        speedLimit.enabled = false;
        var color = sparks.colorOverLifetime;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[]
        {
            new GradientAlphaKey(1, 0), new GradientAlphaKey(.85f, .35f), new GradientAlphaKey(0, 1)
        });
        color.color = fade;
        var emission = sparks.emission;
        emission.enabled = false;
        sparks.Play(false);
        sparks.Emit(legendary ? 48 : 24);
        sparks.gameObject.AddComponent<GMPickWorldLifetime>();
    }

    internal AudioClip Accent(Domain? domain) => domain switch
    {
        Domain.Frost => frost,
        Domain.Hex => hex,
        Domain.Blood => blood,
        Domain.Bone => bone,
        _ => ember
    };
}

internal sealed class GMPickWorldLifetime : MonoBehaviour
{
    float remaining = .8f;

    void Update()
    {
        remaining -= Time.unscaledDeltaTime;
        if (remaining <= 0f) Destroy(gameObject);
    }
}
