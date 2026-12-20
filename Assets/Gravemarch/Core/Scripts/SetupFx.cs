// Owner: stream B (Deeds + Setups). Seams made empty by stream A in round A2; B1 and B2 fill them, A3 and A4 call them.
// The setup colours the swing trail, the hit effect and the Staff Bolt core; runes keep the blade glow and the staff
// flame; the plain start keeps today's colours; Path A/B keep their own looks. Every method is safe to call with the
// plain start (it does nothing) and costs nothing until B fills it.
//
// B1 (18 Dec): the colour split and the hit effects, owned art only (no Synty smoke, no ground marks, no flat rings).
//   Trail: GMFxWeaponHook.OnSwing draws the blade ribbon (RuneBladeGlow.StartTrail) in the setup's ink, with or without
//     runes (a Blood rune's burning blade has no rune ribbon); the blade glow keeps the rune.
//   Knight slash and hit: the owned Hovl slash (KnightFx.WeaponSlash) and the owned Toolkit hit flash (KnightFx.WeaponHit)
//     play from their own pool per setup ink (FxPool variant), recoloured once per instance: the materials are copied
//     with the shader kept, every colour takes the setup's hue at its own brightness.
//   Staff Bolt: SorcererFx tints the bolt's base layers (comet, trail, hit, contact, cloud, burst) with BoltInks; Path
//     layers (bolt.a.*, bolt.b.*) keep the rune's colours; the staff flame keeps the rune; a Blood rune's drip stays (D3).
//   Hit effects (WeaponHit, A3 calls): Frost: ice chips off the foe (frost_hit, the Synty ice shards), small; Blood: a
//     short wine thread of drops from the foe to the hero (hit_axe_blood, wine-inked) and a small splat (burst_blood);
//     Hex: none on the hit itself, its look is the second stroke; Bone: none on the foe (the bones circle the hero, B2).
//   Second stroke (Hex, A3 calls): Knight: a soot-black copy of the Hovl slash, gilt sparks, at the swing's place;
//     Sorcerer: two soot crescents of the same slash crossing flat where the bolt struck (not Witchfall's strike).
//   Showroom: the sandbox sets Showroom to show any setup's looks (SandboxArena.SetupShowroom.cs).
// B2 (18 Dec): the Bone plates drawn as bones circling the hero (BonePlatesView: owned Synty bone meshes, warm ivory copy of
//   the Synty bone material, held by the view, never pooled); the Hex second stroke's soot body made darker and fuller.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravemarch.Core
{
    public static class SetupFx
    {
        // ---------------------------------------------------------------- which setup is drawn

        /// Sandbox showroom only: draw this setup's colours and hit effects whatever setup the battle began with. Looks
        /// only: the rules (Chill, heal, second stroke) still read Setups.ThisBattle. Null outside the showroom.
        internal static SetupDef Showroom;

        /// The setup whose looks are drawn now (the showroom's, else the one this battle began with).
        internal static SetupDef Active => Showroom ?? Setups.ThisBattle;

        static SetupDef Shown(SetupDef setup) => Showroom ?? setup;
        static bool Coloured(SetupDef setup) => setup != null && setup.HasDomain;

        // ---------------------------------------------------------------- the inks

        /// One setup's colours (sRGB). Ribbon: rim = the leading outer rim, body, edge = the trailing inner edge; alpha;
        /// inner / outer = how far past the blade band (30% of the blade to the tip) the ribbon reaches, as a share of
        /// the band. Frost is pale and soft but wide (never the Storm's thin blue-white edge on enemy weapons); Blood a dark
        /// wine (bright red means threat); Hex violet-black with a soot edge (never the curse mark's magenta, nor the
        /// elites' bright violet); Bone ivory.
        internal readonly struct Ink
        {
            internal readonly Color rim, body, edge, hit, boltBody, boltEdge, boltDeep;
            internal readonly float alpha, inner, outer;

            internal Ink(uint rim, uint body, uint edge, float alpha, float inner, float outer, uint hit,
                uint boltBody, uint boltEdge, uint boltDeep)
            {
                this.rim = Hex(rim); this.body = Hex(body); this.edge = Hex(edge); this.hit = Hex(hit);
                this.boltBody = Hex(boltBody); this.boltEdge = Hex(boltEdge); this.boltDeep = Hex(boltDeep);
                this.alpha = alpha; this.inner = inner; this.outer = outer;
            }
        }

        static Color Hex(uint n) => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255);

        //                                    rim       body      edge     alpha inner outer  hit       bolt body edge      deep
        static readonly Ink FrostInk = new(0xDCEBF5, 0x9EC3E2, 0x587C9A, .55f, .45f, .10f, 0xB9D6EE, 0x8DB9DC, 0xE6F2FA, 0x3C6488);
        static readonly Ink BloodInk = new(0x9A3442, 0x6B1424, 0x2C0810, .82f, 0f, 0f, 0x8E2636, 0x6E1A2A, 0xC98A94, 0x2E0812);
        static readonly Ink HexInk = new(0x7A5C96, 0x3B2050, 0x120A16, .80f, .05f, 0f, 0x7D62A0, 0x4E2E6A, 0xB9A6D0, 0x1A0F22);
        static readonly Ink BoneInk = new(0xF2EAD4, 0xD6C8A2, 0x7A6E55, .75f, 0f, 0f, 0xE5D8B3, 0xD8CDB4, 0xF4EAD2, 0x6B6255);
        static readonly Color Soot = Hex(0x1B1519), Gilt = Hex(0xB08C4E);

        static Ink InkOf(Domain domain) => domain switch
        {
            Domain.Frost => FrostInk, Domain.Blood => BloodInk, Domain.Hex => HexInk, _ => BoneInk
        };

        /// The setup's ink (false for the plain start, the rule setups and no setup: keep today's colours).
        internal static bool InkFor(SetupDef setup, out Ink ink)
        {
            setup = Shown(setup);
            bool coloured = Coloured(setup);
            ink = coloured ? InkOf(setup.Domain) : default;
            return coloured;
        }

        /// The swing trail's colour for this setup (GMFxWeaponHook.StartTrail; works with no rune ribbon). False = keep
        /// today's trail. B1.
        public static bool TrailColour(SetupDef setup, out Color colour)
        {
            bool coloured = InkFor(setup, out var ink);
            colour = coloured ? ink.body : default;
            return coloured;
        }

        /// The Staff Bolt core and burst ink for this setup (BoltCast). False = keep the rune's colour. B1.
        public static bool BoltInk(SetupDef setup, out Color colour)
        {
            bool coloured = InkFor(setup, out var ink);
            colour = coloured ? ink.boltBody : default;
            return coloured;
        }

        /// The Staff Bolt's three tones for this battle's setup (SorcererFx.Ink: body, pale edge, deep shade).
        internal static bool BoltInks(out Color body, out Color edge, out Color deep)
        {
            bool coloured = InkFor(Setups.ThisBattle, out var ink);
            body = ink.boltBody; edge = ink.boltEdge; deep = ink.boltDeep;
            return coloured;
        }

        /// The Staff Bolt layers the setup colours: the base bolt (comet, its trail, hit, contact, cloud, burst). The Path
        /// layers (bolt.a.*, bolt.b.*) keep their own looks and the rune's colours.
        internal static bool BoltLayer(string key) =>
            key != null && key.StartsWith("bolt.", StringComparison.Ordinal) &&
            !key.StartsWith("bolt.a.", StringComparison.Ordinal) && !key.StartsWith("bolt.b.", StringComparison.Ordinal);

        // ---------------------------------------------------------------- the Knight's owned slash and hit, recoloured

        static readonly Dictionary<string, Action<GameObject>> spawners = new();

        /// The owned Hovl weapon slash in the setup's ink: its own pool (variant) and the recolour on spawn. False = play
        /// today's steel slash.
        internal static bool SlashInk(SetupDef setup, out string variant, out Action<GameObject> onSpawn) =>
            OwnedInk(setup, "slash", out variant, out onSpawn);

        /// The owned hit flash in the setup's ink. False = play today's steel flash.
        internal static bool HitInk(SetupDef setup, out string variant, out Action<GameObject> onSpawn) =>
            OwnedInk(setup, "hit", out variant, out onSpawn);

        static bool OwnedInk(SetupDef setup, string part, out string variant, out Action<GameObject> onSpawn)
        {
            variant = null; onSpawn = null;
            setup = Shown(setup);
            if (!InkFor(setup, out var ink)) return false;
            variant = "setup." + setup.Domain + "." + part;
            if (!spawners.TryGetValue(variant, out onSpawn))
            {
                string look = variant;
                var recipe = new Recipe(ink.hit, Color.white, 1f);
                spawners[variant] = onSpawn = go => Recolour(go, look, _ => recipe);
            }
            return true;
        }

        /// The hue for the fallback (non-owned) hit marks: GMFxSwing.Hit. Gray (today) for the plain start.
        internal static Color HitHue(SetupDef setup) => InkFor(setup, out var ink) ? ink.hit : Color.gray;

        // ---------------------------------------------------------------- battle start

        /// Battle start (Setups.ThisBattle is set): warm the pools the setup's effects use. B1/B2.
        public static void Prewarm(SetupDef setup)
        {
            hitFrame = strokeFrame = -1;
            lastThread = -1f;
            // A new battle starts with no bones (A4 counts from 0); any ring left from the last one goes.
            BonePlatesView.ClearAll();
            if (!Coloured(setup)) return;
            if (setup.Domain == Domain.Bone) BonePlatesView.Prewarm();
            // frost_hit and burst_blood are already warmed by GM for every battle. hit_axe_blood is not warmed: FxPool
            // wine-inks it only when it makes one during play.
            if (setup.Domain == Domain.Blood) WarmThreads();
        }

        // ---------------------------------------------------------------- hit effects

        static int hitFrame = -1, hitsThisFrame, strokeFrame = -1, strokesThisFrame;
        const int HitMarksAFrame = 3, StrokesAFrame = 2;
        const float ThreadGap = .12f, ThreadSeconds = .22f, ThreadLinger = .25f;
        static float lastThread = -1f;

        static bool Budget(ref int frame, ref int count, int limit)
        {
            if (Time.frameCount != frame) { frame = Time.frameCount; count = 0; }
            return ++count <= limit;
        }

        /// One weapon blow of a Domain setup landed (Frost, Blood, Hex hit effect). A3 calls, B1 draws.
        /// point: where the blow landed on the foe (chest height); aim: from the hero toward the foe.
        public static void WeaponHit(SetupDef setup, Vector3 point, Vector3 aim, bool crit)
        {
            setup = Shown(setup);
            if (!Coloured(setup) || setup.Domain is not (Domain.Frost or Domain.Blood) ||
                !Budget(ref hitFrame, ref hitsThisFrame, HitMarksAFrame)) return;
            var away = Vector3.ProjectOnPlane(aim, Vector3.up);
            var facing = away.sqrMagnitude > .001f ? Quaternion.LookRotation(away.normalized) : Quaternion.identity;
            if (setup.Domain == Domain.Frost)
            {
                // Ice chips off the foe; the Chill look foes already wear does the rest. Small: the Frost Domain's shatter
                // (frost_hit at 1.2) stays the big one.
                PlayIfOwned("frost_hit", point, facing, crit ? .62f : .48f, .9f);
                return;
            }
            PlayIfOwned("burst_blood", point, facing, crit ? .42f : .32f, .9f);
            WineThread(point);
        }

        static void PlayIfOwned(string key, Vector3 at, Quaternion facing, float scale, float life, Transform follow = null)
        {
            if (!Library.Fx(key)) return;
            FxPool.Play(key, at, facing, scale, life, default, follow);
        }

        // ---------------------------------------------------------------- Blood: the wine thread

        /// A heal drawn from the foe: a short run of wine drops carried from the struck foe to the hero's chest (0.22 s),
        /// at most one every 0.12 s. Nothing goes toward a foe.
        static void WineThread(Vector3 from)
        {
            var hero = Hero.I;
            if (!hero || Time.time < lastThread + ThreadGap || !Library.Fx("hit_axe_blood")) return;
            var thread = TakeThread();
            if (!thread) return;
            lastThread = Time.time;
            thread.Begin(from, hero.transform, ThreadSeconds, ThreadLinger);
            var toward = Vector3.ProjectOnPlane(hero.transform.position - from, Vector3.up);
            FxPool.Play("hit_axe_blood", from,
                toward.sqrMagnitude > .001f ? Quaternion.LookRotation(toward.normalized) : Quaternion.identity,
                .45f, ThreadSeconds + ThreadLinger, default, thread.transform);
        }

        static readonly List<WineThreadMotion> threads = new();
        static Transform threadRoot;

        static void WarmThreads()
        {
            threads.RemoveAll(t => !t);
            for (int i = threads.Count; i < 4; i++) MakeThread();
        }

        static WineThreadMotion TakeThread()
        {
            threads.RemoveAll(t => !t);
            foreach (var t in threads) if (!t.gameObject.activeSelf) return t;
            return threads.Count < 8 ? MakeThread() : null;
        }

        static WineThreadMotion MakeThread()
        {
            if (!threadRoot)
            {
                threadRoot = new GameObject("[Setup wine threads]").transform;
                Object.DontDestroyOnLoad(threadRoot.gameObject);
            }
            var go = new GameObject("Wine thread");
            go.transform.SetParent(threadRoot, false);
            go.SetActive(false);
            var thread = go.AddComponent<WineThreadMotion>();
            threads.Add(thread);
            return thread;
        }

        // ---------------------------------------------------------------- Hex: the second stroke

        /// The Hex second stroke, 0.35 s after the crit, same place and shape. A3 calls, B1/B2 draw (its own look:
        /// not Witchfall's burst, inside the 6-a-frame weapon hit cap).
        /// Knight: origin = the swing's origin (the hero's feet when it began), aim = the swing's aim, reach and arc as
        /// the swing's (arc 0 = a thrust). Sorcerer: origin = where the bolt struck, reach = the burst's radius (2 m).
        public static void SecondStroke(SetupDef setup, Vector3 origin, Vector3 aim, float reach, float arc, bool sorcerer)
        {
            setup = Shown(setup);
            if (!Coloured(setup) || !KnightFx.IsOwned(KnightFx.WeaponSlash) ||
                !Budget(ref strokeFrame, ref strokesThisFrame, StrokesAFrame)) return;
            var flat = Vector3.ProjectOnPlane(aim, Vector3.up);
            flat = flat.sqrMagnitude > .001f ? flat.normalized : Vector3.forward;
            if (sorcerer)
            {
                // Two crescents crossing flat where the bolt struck: a dark cut through the spot, gilt sparks.
                float size = Mathf.Clamp(reach * .42f, .62f, 1.15f);
                var at = origin + Vector3.up * .45f;
                PlaySoot(at, Quaternion.LookRotation(Quaternion.AngleAxis(45f, Vector3.up) * flat, Vector3.up), size);
                PlaySoot(at, Quaternion.LookRotation(Quaternion.AngleAxis(-45f, Vector3.up) * flat, Vector3.down), size);
                return;
            }
            // The swing again, drawn dark, where it was cut: chest height above the swing's origin. A thrust stands the
            // crescent on its side along the aim.
            float scale = Mathf.Clamp(reach * .30f, .62f, .95f);
            var normal = arc > 1f ? Vector3.up : Vector3.Cross(Vector3.up, flat);
            var chest = origin + Vector3.up * 1.05f;
            PlaySoot(chest, Quaternion.LookRotation(flat, normal), scale);
            // B2: a full spin (the 360 finisher, a circle) is cut again all round: a second crescent behind.
            if (arc >= 300f) PlaySoot(chest, Quaternion.LookRotation(-flat, normal), scale);
        }

        const string SootLook = "setup.hex.second";
        static readonly Action<GameObject> sootSpawn = go => Recolour(go, SootLook, SootRecipe);

        static void PlaySoot(Vector3 at, Quaternion rotation, float scale) =>
            FxPool.PlayOwnedKnight(KnightFx.WeaponSlash, at, rotation, Vector3.one * scale, .42f, sootSpawn, SootLook);   // B2: .34 -> .42 s, long enough to read

        // The slash body (Hovl's premultiplied sword slash) goes soot-black: dark colours and dark particles darken what
        // is behind it. Its spark layer is additive, so it carries the dull gilt edge.
        // B2 polish: darker (emission .45 -> .22, particles .32 -> .2) and a fuller body (mask opacity x1.4: Hovl clamps
        // mask x opacity, so the inside is solid soot, not a grey smear), so it reads dark on a dark field and over snow.
        static Recipe? SootRecipe(Renderer layer) =>
            layer.name.IndexOf("Spark", StringComparison.OrdinalIgnoreCase) >= 0
                ? new Recipe(Gilt, Color.white, .8f)
                : new Recipe(Soot, new Color(.2f, .18f, .2f, 1f), .22f, 1.4f);

        // ---------------------------------------------------------------- Bone (B2)

        /// A bone joined the ring circling the hero (count = bones now, 1 to 4). A4 calls, B2 draws (BonePlatesView).
        public static void BoneGrown(Hero hero, int count) => BonePlatesView.Grown(hero, count);

        /// A foe's blow broke a bone (count = bones left); from = the attacker or projectile, for the break direction.
        /// A4 calls, B2 draws.
        public static void BoneBroken(Hero hero, int count, Vector3 from) => BonePlatesView.Broken(hero, count, from);

        /// The battle ended or the hero fell: clear the circling bones. A4 calls, B2 clears.
        public static void BonesCleared(Hero hero) => BonePlatesView.Cleared(hero);

        // ---------------------------------------------------------------- recolouring an owned effect

        internal readonly struct Recipe
        {
            internal readonly Color hue, particle;
            internal readonly float emission, opacity;
            internal Recipe(Color hue, Color particle, float emission, float opacity = 1f)
            {
                this.hue = hue; this.particle = particle; this.emission = emission; this.opacity = opacity;
            }
        }

        sealed class Inked : MonoBehaviour { }

        static readonly Dictionary<(Material, string), Material> copies = new();
        static readonly MaterialPropertyBlock block = new();
        static readonly int EmissionId = Shader.PropertyToID("_Emission"), OpacityId = Shader.PropertyToID("_Opacity");

        /// Recolours one pooled instance of an owned effect, once (its variant pool keeps the look). Each material is
        /// copied once per look and layer with its shader kept: every colour takes the hue at its own brightness, Hovl's
        /// desaturation is turned full on so the hue reads, and the emission is scaled. Particle start colours are
        /// multiplied by the recipe's particle colour. A layer the recipe skips (null) keeps its look.
        internal static void Recolour(GameObject go, string look, Func<Renderer, Recipe?> pick)
        {
            if (!go || go.TryGetComponent<Inked>(out _)) return;
            go.AddComponent<Inked>();
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                if (pick(renderer) is not Recipe recipe) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = Copy(materials[i], look + "/" + renderer.name, recipe);
                renderer.sharedMaterials = materials;
                // FxPool tunes the owned Hovl slash's emission in a property block (KnightFxLimits.TuneHovlSlash), which
                // wins over the material: scale it there too.
                if ((recipe.emission != 1f || recipe.opacity != 1f) && renderer.HasPropertyBlock())
                {
                    renderer.GetPropertyBlock(block);
                    bool tuned = false;
                    if (recipe.emission != 1f && block.HasFloat(EmissionId))
                    {
                        block.SetFloat(EmissionId, block.GetFloat(EmissionId) * recipe.emission);
                        tuned = true;
                    }
                    if (recipe.opacity != 1f && block.HasFloat(OpacityId))
                    {
                        block.SetFloat(OpacityId, block.GetFloat(OpacityId) * recipe.opacity);
                        tuned = true;
                    }
                    if (tuned) renderer.SetPropertyBlock(block);
                }
                if (recipe.particle != Color.white && renderer.TryGetComponent<ParticleSystem>(out var particles))
                {
                    var main = particles.main;
                    main.startColor = Times(main.startColor, recipe.particle);
                }
            }
        }

        static Material Copy(Material source, string look, Recipe recipe)
        {
            if (!source) return source;
            if (copies.TryGetValue((source, look), out var copy) && copy) return copy;
            copy = new Material(source) { name = source.name + " (" + look + ")", hideFlags = HideFlags.DontSave };
            var shader = copy.shader;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                if (shader.GetPropertyType(i) != ShaderPropertyType.Color) continue;
                string field = shader.GetPropertyName(i);
                var from = copy.GetColor(field);
                var tint = recipe.hue * Mathf.Max(.12f, from.maxColorComponent);
                tint.a = from.a;
                copy.SetColor(field, tint);
            }
            if (copy.HasFloat("_Desaturation")) copy.SetFloat("_Desaturation", 1f);
            if (copy.HasFloat("_Emission")) copy.SetFloat("_Emission", copy.GetFloat("_Emission") * recipe.emission);
            // Hovl's authored opacity (20) already saturates; only a tuned-down one (the property block) needs raising.
            if (recipe.opacity != 1f && copy.HasFloat("_Opacity") && copy.GetFloat("_Opacity") < 4f)
                copy.SetFloat("_Opacity", copy.GetFloat("_Opacity") * recipe.opacity);
            copy.DisableKeyword("_COLORRAMP_ON");
            copy.DisableKeyword("COLORRAMP_ON");
            copy.DisableKeyword("COLORRAMPGRAD_ON");
            copies[(source, look)] = copy;
            return copy;
        }

        static ParticleSystem.MinMaxGradient Times(ParticleSystem.MinMaxGradient source, Color by)
        {
            return source.mode switch
            {
                ParticleSystemGradientMode.Color => new ParticleSystem.MinMaxGradient(Keep(source.color)),
                ParticleSystemGradientMode.TwoColors => new ParticleSystem.MinMaxGradient(Keep(source.colorMin), Keep(source.colorMax)),
                ParticleSystemGradientMode.TwoGradients => new ParticleSystem.MinMaxGradient(Scale(source.gradientMin), Scale(source.gradientMax)),
                _ => new ParticleSystem.MinMaxGradient(Scale(source.gradient)) { mode = source.mode }
            };

            Color Keep(Color c)
            {
                var r = c * by;
                r.a = c.a;
                return r;
            }

            Gradient Scale(Gradient gradient)
            {
                if (gradient == null) return new Gradient();
                var keys = gradient.colorKeys;
                for (int i = 0; i < keys.Length; i++) keys[i].color = Keep(keys[i].color);
                var result = new Gradient { mode = gradient.mode, colorSpace = gradient.colorSpace };
                result.SetKeys(keys, gradient.alphaKeys);
                return result;
            }
        }
    }

    /// Carries the Blood setup's wine thread (an owned drop effect following it) from the struck foe to the hero's chest,
    /// then waits while the drops fade.
    sealed class WineThreadMotion : MonoBehaviour
    {
        Vector3 from;
        Transform to;
        float began, seconds, linger;

        internal void Begin(Vector3 from, Transform to, float seconds, float linger)
        {
            this.from = from;
            this.to = to;
            this.seconds = Mathf.Max(.05f, seconds);
            this.linger = linger;
            began = Time.time;
            transform.position = from;
            gameObject.SetActive(true);
        }

        void Update()
        {
            float age = Time.time - began;
            if (!to || age >= seconds + linger) { gameObject.SetActive(false); return; }
            float t = Mathf.Clamp01(age / seconds);
            transform.position = Vector3.Lerp(from, to.position + Vector3.up * 1.15f, t * t * (3f - 2f * t));
        }
    }
}
