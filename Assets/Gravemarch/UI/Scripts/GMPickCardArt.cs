using Gravemarch.Core;
using UnityEngine;

/// Owned card art and one-shots shared between the level-up picker and field rewards.
public sealed class GMPickCardArt : ScriptableObject
{
    static GMPickCardArt loaded;
    internal static GMPickCardArt Load() => loaded ? loaded : loaded = Resources.Load<GMPickCardArt>("GMPickCardArt");

    public Sprite leather, goldFrame, diamond, diamondBack, vignette, banner, rune, sweep, grain, scratches;
    public Sprite edgeLight;
    public Sprite[] forkChains;
    public const string ForkChainOne = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Chain_04.png";
    public const string ForkChainTwo = "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_Greeble_Chain_01_Section.png";
    public const string ForkChainThree = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Chain_05.png";

    internal Sprite ForkChain(int index)
    {
        if (forkChains != null && index < forkChains.Length && forkChains[index]) return forkChains[index];
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(index == 1 ? ForkChainTwo : index == 2 ? ForkChainThree : ForkChainOne);
#else
        return null;
#endif
    }
    internal Sprite EdgeLight => edgeLight;
    public Material grainMultiply;
    public GameObject knightSparks;
    public AudioClip deal, rare, legendary, hover, impact, frost, hex, blood, bone, ember, returnWhoosh;

    static Texture2D fallbackLeather;
    Material leatherMultiply;

    internal Texture2D LeatherTexture
    {
        get
        {
#if UNITY_EDITOR
            var imported = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Gravemarch/UI/Art/Cards/GM_CardLeather.png");
            if (imported) return imported.texture;
#endif
            if (grain && grain.texture.width == 1024) return grain.texture;
            if (!fallbackLeather) fallbackLeather = CreateLeatherFallback();
            return fallbackLeather;
        }
    }

    internal Material LeatherMultiply
    {
        get
        {
            if (!leatherMultiply) leatherMultiply = new Material(grainMultiply) { hideFlags = HideFlags.HideAndDontSave };
            leatherMultiply.SetTexture("_Sprite", LeatherTexture);
            return leatherMultiply;
        }
    }

    public static Texture2D CreateLeatherFallback()
    {
        const int size = 1024;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float noise = .60f * Octave(x, y, 2, 11) + .27f * Octave(x, y, 4, 12) +
                    .09f * Octave(x, y, 8, 13) + .04f * Octave(x, y, 16, 14);
                byte grey = (byte)Mathf.RoundToInt(255 * Mathf.Lerp(.45f, .99f, noise));
                pixels[y * size + x] = new Color32(grey, grey, grey, 255);
            }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "GM_CardLeatherFallback", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;

        static float Octave(int x, int y, int cell, int seed)
        {
            int u = x / cell, v = y / cell, period = size / cell - 1;
            float s = Mathf.SmoothStep(0, 1, (x % cell) / (float)cell);
            float t = Mathf.SmoothStep(0, 1, (y % cell) / (float)cell);
            return Mathf.Lerp(Mathf.Lerp(Hash(u, v, seed), Hash((u + 1) & period, v, seed), s),
                Mathf.Lerp(Hash(u, (v + 1) & period, seed), Hash((u + 1) & period, (v + 1) & period, seed), s), t);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }
    }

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
        main.startColor = new ParticleSystem.MinMaxGradient(ink, Color.Lerp(ink, GMCard.CardInk.Parchment, .6f));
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
