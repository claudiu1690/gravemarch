using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravemarch.Core
{
    /// Spawns Synty particle prefabs (POLYGON Particle FX, Dark Fortress, Dark Fantasy, Dungeon Realms) from a pool,
    /// optionally re-tinted to a Domain colour, and recycles them when they finish.
    public static class FxPool
    {
        internal class Live { public GameObject go; public string key, poolKey; public float until; public ParticleSystem[] ps; public bool waitForParticles, retired, held; }
        static readonly Dictionary<string, Stack<GameObject>> free = new();
        const int MarchIdleLimit = 640;
        static int idleCount;
        static readonly List<Live> live = new();
        /// Round 21 (card audit): the effects playing now, oldest first.
        public static IEnumerable<(string key, GameObject go)> LiveFrom(int i) { for (int k = Mathf.Max(0, i); k < live.Count; k++) yield return (live[k].key, live[k].go); }
        static Transform rootT, staging;
        public static int Budget = 220;   // round 9: a recede effect per skeleton (110+) at the duel   // round 7: held marks and crusts on many enemies at once
        public static int Instantiated;
        public static int LiveCount => live.Count;    // perf counter: new FX objects created (pool misses)     // live effects cap: readability and fps with 100+ enemies

        static Transform Root
        {
            get
            {
                if (!rootT) { var g = new GameObject("[FxPool]"); rootT = g.transform; }
                return rootT;
            }
        }

        /// Plays an effect at a point. `life` caps how long it lives; tint (if alpha > 0) recolours every particle system.
        /// Round 5: the hero's skill and status effects use the bought packs (Hovl Sword Slashes PRO, All In 1 Vfx Toolkit)
        /// where they read better; -legacyanim keeps the round-4 Synty set for comparison clips.
        // round 7: every spell key now resolves to the Sigil set (Assets/Gravemarch/FX/Sigil), so the round-5 pack remap is gone
        static readonly Dictionary<string, string> Remap = new();

        /// The pack effects are authored much larger than our Synty ones (first clips: the Holy Aura and Red Area filled
        /// the screen), so each gets a size factor on top of what the caller asks for.
        static readonly Dictionary<string, float> Size = new()
        {
            ["k_wave"] = 0.9f,
        };

        /// Round 5b: brightness and opacity factors per effect, applied once per pooled copy through a property block on the
        /// pack shaders' own floats (Hovl: _Emission, _Opacity; All In 1: _Alpha). The owner found the combo "a bit over the top".
        static readonly Dictionary<string, float> Dim = new() { ["k_slash"] = 0.9f, ["k_hit"] = 0.9f };
        static readonly string[] DimProps = { "_Emission", "_Opacity", "_Alpha" };

        // Cache only contact renderers when making a pooled instance. One floor query per impact.
        static readonly Dictionary<GameObject, List<Renderer>> contactMarks = new();
        static readonly int receiverTest = Shader.PropertyToID("_ReceiverTest"), contactPlane = Shader.PropertyToID("_ContactPlane");
        static MaterialPropertyBlock contactBlock;
        static void SeatMarks(GameObject go, List<Renderer> marks)
        {
            var p = go.transform.position;
            bool found = Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var hit, 12f,
                Horde.GroundMask, QueryTriggerInteraction.Ignore) && hit.normal.y > .1f;
            var n = found ? hit.normal : Vector3.up;
            var plane = new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, found ? hit.point : p));
            contactBlock ??= new MaterialPropertyBlock();
            foreach (var r in marks)
            {
                r.GetPropertyBlock(contactBlock);
                contactBlock.SetVector(contactPlane, plane);
                r.SetPropertyBlock(contactBlock);
            }
        }

        static void ApplyDim(GameObject go, float f)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (!m) continue;
                    r.GetPropertyBlock(mpb); bool any = false;
                    foreach (var p in DimProps)
                        if (m.HasProperty(p)) { mpb.SetFloat(p, (p == "_Emission" ? Mathf.Min(1f,m.GetFloat(p)) : m.GetFloat(p)) * f); any = true; }
                    if (any) r.SetPropertyBlock(mpb, i);
                }
            }
        }

        static readonly HashSet<string> KeepScale = new()
        {
            "zone_frost", "zone_frost_tick", "zone_frost_end", "zone_hex", "zone_hex_tick", "zone_hex_end",
            "burst", "burst_frost", "burst_hex", "burst_iron", "frozen_snap", "frozen_crust", "curse_mark",
            "crack", "fissure", "spark",   // round 8: authored for Core's own scales (Verdict 1.7, Muster 2.2; fissure radius / 4; spark 0.7)
            "harvest", "sword_thrust",     // round 15 (VFX): Red Harvest at radius / 4 at the feet; the combo thrust at 0.765
            "bone_burst",                  // round 21 (card audit): Grave Spikes' "Wider" widened the hit but not the burst (forced to scale 1)
        };

        /// Round 15 (VFX rank tiers): `_evo` when evolved, `_t3` at level 5, `_t2` at levels 3-4, else the base key; a tier
        /// with no prefab falls back to the next one down (evo -> level tier -> base).
        public static string FxKey(string baseKey, int level, bool evolved)
        {
            if (evolved && Library.Fx(baseKey + "_evo")) return baseKey + "_evo";
            string t = level >= 5 ? "_t3" : level >= 3 ? "_t2" : null;
            if (t != null && Library.Fx(baseKey + t)) return baseKey + t;
            if (t == "_t3" && Library.Fx(baseKey + "_t2")) return baseKey + "_t2";
            return baseKey;
        }

        /// A tier key's scale rule is its base key's.
        static string BaseOf(string key)
        {
            foreach (var sfx in new[] { "_evo", "_t3", "_t2" }) if (key.EndsWith(sfx)) return key.Substring(0, key.Length - sfx.Length);
            return key;
        }
        static readonly Dictionary<string, bool> sigil = new();
        internal const string RimeWake = "rime_wake";
        static bool muteFrostImpact;
        static readonly Dictionary<Material, Material> groundMaterials = new();
        static readonly int ColorCore = Shader.PropertyToID("_ColorCore"), ColorMid = Shader.PropertyToID("_ColorMid"),
            ColorEdge = Shader.PropertyToID("_ColorEdge"), Ink = Shader.PropertyToID("_Ink"), Dark = Shader.PropertyToID("_Dark");
        static readonly int ArcDegrees = Shader.PropertyToID("_ArcDeg"), SweepDirection = Shader.PropertyToID("_Dir");
        static readonly MaterialPropertyBlock palette = new();

        // The Knight supplies its own capped frost impacts.
        internal static void WithoutFrostImpact(Action hit)
        {
            bool previous = muteFrostImpact;
            muteFrostImpact = true;
            try { hit(); }
            finally { muteFrostImpact = previous; }
        }

        // Each variant has its own pool because it changes the authored particle modules.
        internal static GameObject PlayKnight(string key, string variant, Vector3 pos, Quaternion rot, Vector3 scale,
            float life, Action<ParticleSystem> configure, bool blood = false)
        {
            var prefab = Library.Fx(key);
            if (!prefab) return null;
            return PlayInstance("knight:" + key + ":" + variant, prefab, pos, rot, scale, life, default, null,
                configure, blood, key);
        }

        internal static GameObject PlayOwnedKnight(string key, Vector3 pos, Quaternion rot, Vector3 scale, float life,
            Action<GameObject> onSpawn, string variant = null)
        {
#if GM_SANDBOX
            if (key == KnightFxFork.Sundering && SandboxArena.Current &&
                SandboxArena.Current.SunderingAuditionSource is { } audition)
                return PlayInstance("knight:" + audition.key, audition.prefab, pos, rot, scale, life, default, null,
                    effectName: key, authored: true, prepareAuthored: SandboxArena.PrepareSunderingAuditionSection);
#endif
            var prefab = KnightFx.Resolve(key);
            if (!prefab) { AutoPilot.I?.MissingStoreEffect(key); return null; }
            string poolKey = variant == null ? "knight:" + key : "knight:" + key + ":" + variant;
            return PlayInstance(poolKey, prefab, pos, rot, scale, life, default, null,
                effectName: key, authored: true, onSpawn: onSpawn);
        }

        internal readonly struct RuneLease
        {
            readonly Live entry;
            internal RuneLease(Live entry) => this.entry = entry;
            internal GameObject Object => entry != null && !entry.retired ? entry.go : null;

            internal void Stop()
            {
                if (!Object) return;
                int index = live.IndexOf(entry);
                if (index >= 0) Recycle(index);
            }
        }

        internal static RuneLease PlayRune(RuneCatalogue.Entry style, Vector3 pos, Quaternion rot, Vector3 scale,
            Transform follow = null)
        {
            if (style == null || !style.effect) return default;
            string key = "rune." + style.id;
            // review R2 (2026-12-09): Keep the hand flash at its authored world size across weapon rigs.
            if (follow && !Mathf.Approximately(follow.lossyScale.x, 0f)) scale /= follow.lossyScale.x;
            PlayInstance(key, style.effect, pos, rot, scale, style.life, default, follow, effectName: key,
                authored: true, prepareAuthored: style.Prepare);
            var entry = live[^1];
            entry.waitForParticles = false;
            return new RuneLease(entry);
        }

        // VFX redesign (2026-12-09)
        internal const string RedesignResources = "VfxRedesign/";

        static bool RedesignedSigil(string key) =>
            key is "lord_bone" or "lord_blood" or "lord_hex" or "lord_frost" or "blood_return" or "verdict_gravelight";

        internal static GameObject PlayRedesignedSigil(string key, Vector3 at, Transform follow = null,
            Transform destination = null, float scale = 1f)
        {
            var prefab = RedesignPrefab(key);
            if (!prefab) { AutoPilot.I?.MissingStoreEffect(key); return null; }
            var go = PlayInstance(key, prefab, at, Quaternion.identity, Vector3.one * scale,
                prefab.GetComponent<Gravemarch.FX.VfxRedesignSequence>().lifetime, default, null, redesign: true);
            go.GetComponent<Gravemarch.FX.VfxRedesignSequence>().Begin(at, follow, destination);
            return go;
        }

        internal static void HandOffVerdictMark(Enemy foe)
        {
            const string key = "verdict_curse_mark";
            var prefab = RedesignPrefab(key);
            if (!prefab) { AutoPilot.I?.MissingStoreEffect(key); return; }
            if (foe.mark)
            {
                if (foe.mark.name == prefab.name) return;
                Stop(foe.mark, 0f);
            }
            float size = (foe.model?.height ?? 1.9f) * foe.kind.scale / 1.9f;
            foe.mark = PlayInstance(key, prefab, foe.Pos, Quaternion.identity, Vector3.one * size,
                30f, default, foe.transform, authored: true);
        }

        static readonly Dictionary<string, GameObject> redesignPrefabs = new();
        static GameObject RedesignPrefab(string key)
        {
            if (!redesignPrefabs.TryGetValue(key, out var prefab))
                redesignPrefabs.Add(key, prefab = Resources.Load<GameObject>(RedesignResources + key));
            return prefab;
        }

        /// Deeds + Setups A4 (Second Ward fix): keeps a playing effect out of the budget's eviction (a held lease, as the rune
        /// weapon). FxPool.Stop and its own life still end it. Persistent effects held by the hero (the Second Ward plates)
        /// used to vanish in a 100-foe fight when the budget recycled the oldest entry.
        internal static void Hold(GameObject go)
        {
            if (!go) return;
            foreach (var l in live)
                if (l.go == go && !l.retired) l.held = true;
        }

        internal static RuneLease HoldRedesignedWeapon()
        {
            const string key = "rune_weapon";
            var prefab = RedesignPrefab(key);
            if (!prefab) { AutoPilot.I?.MissingStoreEffect(key); return default; }
            PlayInstance(key, prefab, Vector3.zero, Quaternion.identity, Vector3.one, float.PositiveInfinity,
                default, null, redesign: true);
            var entry = live[^1];
            entry.held = true;
            return new RuneLease(entry);
        }

        // Render an identical simulation frame without the live effects. Do not deactivate the emitters or advance their clocks.
        internal static void CaptureWithoutEffects(Action capture)
        {
            var renderers = new List<Renderer>();
            var lights = new List<Light>();
            try
            {
                foreach (var effect in live)
                {
                    if (!effect.go) continue;
                    foreach (var renderer in effect.go.GetComponentsInChildren<Renderer>())
                    {
                        if (!renderer.enabled || renderer.forceRenderingOff) continue;
                        renderers.Add(renderer);
                        renderer.forceRenderingOff = true;
                    }
                    foreach (var light in effect.go.GetComponentsInChildren<Light>())
                    {
                        if (!light.enabled) continue;
                        lights.Add(light);
                        light.enabled = false;
                    }
                }
                Gravemarch.FX.GMFxBlade.HideTrails(renderers);
                Gravemarch.FX.GMFxWeaponHook.HideTrails(renderers);
                capture();
            }
            finally
            {
                foreach (var renderer in renderers) if (renderer) renderer.forceRenderingOff = false;
                foreach (var light in lights) if (light) light.enabled = true;
            }
        }

        // Frost/curse status logic still runs. Contact visuals come from the casting kit.
        static bool muteKnightImpact;
        internal static bool KnightImpactMuted => muteKnightImpact || Skills.WeaponBlow && Abilities.SandboxCleaveNext;
        internal static KnightImpactScope SuppressKnightImpact(bool suppress = true) => new(muteKnightImpact,suppress);
        internal readonly struct KnightImpactScope : IDisposable
        {
            readonly bool previous;
            internal KnightImpactScope(bool previous, bool suppress)
            {
                this.previous = previous;
                muteKnightImpact = previous || suppress;
            }
            public void Dispose() => muteKnightImpact = previous;
        }

        internal static void KeepKnightLayers(ParticleSystem p, bool keep)
        {
            var emission = p.emission;
            emission.enabled = keep;
            p.GetComponent<ParticleSystemRenderer>().enabled = keep;
        }

        internal static void KnightParticle(ParticleSystem p, float life, float size = 0f)
        {
            var main = p.main;
            main.loop = false;
            main.startDelay = 0f;
            main.startLifetime = life;
            if (size > 0f)
            {
                main.startSize3D = false;
                main.startSize = size;
                var growth = p.sizeOverLifetime;
                growth.enabled = false;
            }
        }

        internal static void KnightBurst(ParticleSystem p, short count = 1)
        {
            var emission = p.emission;
            emission.rateOverTime = 0;
            emission.rateOverDistance = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        }

        internal static void KnightFade(ParticleSystem p, float opacity, float hold, float tail = 0f)
        {
            var main = p.main;
            main.startColor = Color.white;
            var fade = p.colorOverLifetime;
            fade.enabled = true;
            // Sigil uses red for the sweep head and blue for the tail. Keep the head at the full arc on contact.
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(1f, 1f, 0f), 0f),
                new GradientColorKey(new Color(1f, 1f, tail), 1f) },
                new[] { new GradientAlphaKey(opacity, 0f), new GradientAlphaKey(opacity, hold), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        internal static void PlayKnightArc(string profile, Vector3 at, Quaternion rotation, float radius, float angle,
            float direction, float life, Color core, Color mid, Color edge, Material material = null, string source = "swing_greatsword")
        {
            // The authored Flurry callbacks supply both cut visuals.
            if (profile == "flurry-contact") return;
            var go = PlayKnight(source, profile, at, rotation, Vector3.one * radius, life, p =>
            {
                KnightParticle(p, life, 1f);
                KnightBurst(p);
                KnightFade(p, 1f, .38f, .75f);
                if (material) p.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            });
            if (!go) return;
            var renderer = go.GetComponentInChildren<ParticleSystemRenderer>();
            KnightInk(renderer, core, mid, edge);
            palette.SetFloat(ArcDegrees, angle);
            palette.SetFloat(SweepDirection, direction);
            renderer.SetPropertyBlock(palette);
        }

        internal static void KnightGround(ParticleSystem p)
        {
            var renderer = p.GetComponent<ParticleSystemRenderer>();
            SeatMaterial(renderer, renderer.sharedMaterial);
        }

        // Original wards use a rune texture on their moving bands. Preserve the authored
        // motion and shader, and replace only the forbidden artwork on a pooled material.
        static readonly Dictionary<(Material,Texture), Material> wardMaterials = new();
        static void WardMask(Renderer layer, string key)
        {
            if (key is not ("aegis.shell" or "aegis.break") && !key.StartsWith("ward_iron", StringComparison.Ordinal)) return;
            var mat = layer.sharedMaterial;
            var image = mat && mat.shader.name.StartsWith("Gravemarch/FX/", StringComparison.Ordinal) &&
                mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            if (!image || image.name.IndexOf("rune",StringComparison.OrdinalIgnoreCase) < 0) return;
            var mask = KnightFx.WardMask(layer.name == "ground" || IsGroundLayer(layer));
            if (!mask) return;
            if (!wardMaterials.TryGetValue((mat,mask),out var copy))
            {
                copy = new Material(mat);
                copy.SetTexture("_MainTex",mask);
                wardMaterials[(mat,mask)] = copy;
            }
            layer.sharedMaterial = copy;
        }

        static void SeatMaterial(Renderer renderer, Material source)
        {
            if (!source || !source.HasProperty(receiverTest)) return;
            if (!groundMaterials.TryGetValue(source, out var sheet))
            {
                sheet = new Material(source);
                sheet.SetFloat(receiverTest, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                groundMaterials.Add(source, sheet);
            }
            renderer.sharedMaterial = sheet;
        }

        internal static void KnightInk(Renderer renderer, Color core, Color mid, Color edge)
        {
            var material = renderer.sharedMaterial;
            if (!material) return;
            renderer.GetPropertyBlock(palette);
            Set(ColorCore, core); Set(ColorMid, mid); Set(ColorEdge, edge);
            Set(Ink, mid); Set(Dark, edge);
            renderer.SetPropertyBlock(palette);
            void Set(int property, Color color)
            {
                if (material.HasProperty(property)) palette.SetColor(property, color);
            }
        }

        static void WineInk(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (r.enabled) WineInk(r, new Color(.60f, .09f, .15f));
        }

        internal static void WineInk(Renderer renderer, Color peak)
        {
            KnightInk(renderer,peak,new Color(.30f,.026f,.058f) * Mathf.Min(1,peak.r/.60f),
                new Color(.05f,.008f,.018f) * Mathf.Min(1,peak.r/.60f));
        }

        // Check the resolved material too, since many FX keys have a tier or a Step 8 copy.
        internal static bool DisallowedGroundLayer(string key, Renderer layer)
        {
            if (key == "glyph_set")
                return layer.name != "FX_Portal_Dots_01" && layer.name != "FX_Electricity_01";
            if (key == "glyph_go")
                return layer.name != "core" && layer.name != "spokes";
            if (key == "curse_mark") return true;
            if ((key is "crack" or "crack_evo") && layer.name == "pulse") return true;

            // Path copies have an explicit renderer allow-list and per-layer texture validation.
            if (KnightFx.Source(key)?.path.StartsWith("Assets/Gravemarch/FX/Knight/PathRebuild/", StringComparison.Ordinal) == true)
                return false;

            foreach (var material in layer.sharedMaterials)
            {
                if (!material) continue;
                var texture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                if (KnightFx.IsOwned(key))
                    foreach (string property in material.GetTexturePropertyNames())
                    {
                        var image = material.GetTexture(property);
                        if (!image) continue;
                        var name = image.name;
                        if (name.Equals("T_Crack", StringComparison.OrdinalIgnoreCase) ||
                            name.IndexOf("Arrow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("Chevron", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("Rune", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("Glyph", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("RitualCircle", StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;
                    }
                if (texture && (texture.name is "T_Crack" or "T_RuneRing" or "PolygonParticles_RitualCircle_01" or "Runes_01"))
                    return true;
                if (material.name.Contains("_Ground_") &&
                    (material.name.Contains("_Triangle_") || material.name.Contains("_Box_"))) return true;
            }
            return false;
        }

        internal static bool IsGroundLayer(Renderer layer)
        {
            var material = layer.sharedMaterial;
            return material && (material.HasProperty(receiverTest) && material.GetFloat(receiverTest) == 4f ||
                material.name.Contains("_Ground") || layer.name == "FX_GroundCrack_01");
        }

        public static bool IsSigil(string key, GameObject prefab)
        {
            if (!sigil.TryGetValue(key, out var v)) sigil[key] = v = prefab && prefab.name.StartsWith("FX_Sigil_");
            return v;
        }

        /// Clip capture: stop every live effect at once (so one skill's ward or zone never shows in the next clip).
        public static void StopAll() { for (int i = live.Count - 1; i >= 0; i--) Recycle(i); }

        public static GameObject Play(string key, Vector3 pos, Quaternion rot, float scale = 1f, float life = 2.5f, Color tint = default, Transform follow = null)
            => Play(key, pos, rot, scale, life, tint, follow, scaleSigil: false);

        internal static GameObject Play(string key, Vector3 pos, Quaternion rot, float scale, float life, Color tint, Transform follow, bool scaleSigil, bool knightPart = false)
        {
            if (RedesignedSigil(key)) return PlayRedesignedSigil(key, pos, follow, scale: scale);
            if (muteKnightImpact && (key is "hit_puff" or "hit_spark" or "hit_gs_push" or "hit_spark_lordly" or "k_hit" or
                "frost_hit" or "frozen_snap" or "frozen_crust" or "curse_mark" or "bleed_drip")) return null;
            // The weapon's own hit resolves immediately before OnSwing recognizes a Cleave proc.
            if ((key is "hit_puff" or "hit_spark" or "hit_spark_lordly" or "hit_gs_push" or "k_hit") &&
                Skills.WeaponBlow && Abilities.SandboxCleaveNext) return null;
            if (muteFrostImpact && (key is "frost_hit" or "frozen_snap" or "frozen_crust")) return null;
            if (!Hero.LegacyAnim && Remap.TryGetValue(key, out var nk) && Library.Fx(nk)) key = nk;
            if (key == "k_wave") tint = default;
            if (Size.TryGetValue(key, out var sz)) scale *= sz;
            var prefab = Library.Fx(key);
            if (!prefab) { AutoPilot.I?.MissingStoreEffect(key); return null; }
            // Sigil prefabs: particle colour is shader data, so never tint; authored at scale 1 except zones (radius / 4),
            // bursts and the per-enemy marks, crusts and freeze rings (sized by the caller)
            if (IsSigil(key, prefab)) { tint = default; if (!scaleSigil && !KeepScale.Contains(key) && !KeepScale.Contains(BaseOf(key))) scale = 1f; }
            bool authored = knightPart || HeroKit.Current == HeroKit.Knight && KnightLibraryEffect(key);
            return authored
                ? PlayInstance("knight:part:" + key, prefab, pos, rot, Vector3.one * scale, life, default, follow,
                    effectName: key, authored: true)
                : PlayInstance(key, prefab, pos, rot, Vector3.one * scale, life, tint, follow);
        }

        static bool KnightLibraryEffect(string key)
            => key is "k_slash" or "k_hit" or "k_wave" or "swing_greatsword" or "gs_dust_wave" or
                "hit_spark" or "hit_gs_push" or "burst_iron" ||
                key.StartsWith("ward_iron", StringComparison.Ordinal) || key.StartsWith("zone_hex", StringComparison.Ordinal);

        internal static GameObject PlayKnightPart(string key, Vector3 pos, Quaternion rot, float scale, float life)
            => Play(key,pos,rot,scale,life,default,null,scaleSigil:true,knightPart:true);

        static GameObject PlayInstance(string key, GameObject prefab, Vector3 pos, Quaternion rot, Vector3 scale,
            float life, Color tint, Transform follow, Action<ParticleSystem> configure = null,
            bool blood = false, string effectName = null, bool authored = false, Action<GameObject> onSpawn = null,
            Action<GameObject> prepareAuthored = null, bool redesign = false)
        {
            if (key is "knight:part:hit_spark" or "knight:part:hit_gs_push" or "knight:" + KnightFx.WeaponHit)
            {
                int visible = 0, oldest = -1;
                for (int i = 0; i < live.Count; i++)
                {
                    var item = live[i];
                    if (item.poolKey != key || !item.go || !item.go.activeInHierarchy) continue;
                    if (oldest < 0) oldest = i;
                    if (++visible < 10) continue;
                    if (key != "knight:" + KnightFx.WeaponHit) return null;
                    // Keep the new contact flash when the budget is full of older tails.
                    Recycle(oldest);
                    break;
                }
            }
            if (live.Count >= Budget)
            {
                int oldest = live.FindIndex(item => !item.held);
                if (oldest >= 0) Recycle(oldest);
            }
            GameObject go = null;
            if (free.TryGetValue(key, out var st))
                while (st.Count > 0 && !go) { go = st.Pop(); idleCount--; }
            if (!go)
            {
                go = Make(key, prefab, configure, effectName, authored, prepareAuthored, redesign);
                if (blood || (key is "hit_axe_blood" or "bleed_drip")) WineInk(go);
            }
            // round 17 (owner: "the skills / auras at the feet should not rotate along with the character"): a followed effect
            // is no longer parented; FxFollow moves it to the target's position after every Update, keeping its own rotation
            go.transform.SetParent(Root, false);
            var ff = go.GetComponent<FxFollow>();
            if (follow)
            {
                if (!ff) ff = go.AddComponent<FxFollow>();
                ff.target = follow; ff.enabled = true;
                go.transform.SetPositionAndRotation(follow.position, rot);
                scale *= follow.lossyScale.x;   // as before, when the effect inherited the target's scale
            }
            else { if (ff) { ff.target = null; ff.enabled = false; } go.transform.SetPositionAndRotation(pos, rot); }
            go.transform.localScale = authored ? Vector3.Scale(prefab.transform.localScale, scale) : scale;
            if (onSpawn != null)
            {
                if (!go.TryGetComponent<KnightFxMotion>(out _)) go.AddComponent<KnightFxMotion>();
                onSpawn(go);
            }
            if (contactMarks.TryGetValue(go, out var marks)) SeatMarks(go, marks);
            go.SetActive(true);
            var ps = go.GetComponentsInChildren<ParticleSystem>(true);
            if (authored) PlayAuthored(ps);
            else if (!redesign) foreach (var p in ps)
            {
                if (tint.a > 0)
                {
                    var m = p.main;
                    m.startColor = new ParticleSystem.MinMaxGradient(new Color(tint.r, tint.g, tint.b, 1f));
                }
                p.Clear(true);
                p.Play(true);
            }
            live.Add(new Live { go = go, key = effectName ?? key, poolKey = key, until = Time.time + life,
                ps = ps, waitForParticles = authored });
            if (go.TryGetComponent<KnightFxMotion>(out var motion)) motion.UpdateArt();
#if GM_SANDBOX
            SandboxArena.Current?.RecordFxPrefab(effectName ?? key, key, prefab, go);
#endif
            return go;
        }

        static void PlayAuthored(ParticleSystem[] systems)
        {
            // Clear previous particles and trails before replay. Sub-emitters are
            // driven by the source systems' authored events.
            var subEmitters = new HashSet<ParticleSystem>();
            foreach (var system in systems)
            {
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var sub = system.subEmitters;
                if (!sub.enabled) continue;
                for (int i = 0; i < sub.subEmittersCount; i++) subEmitters.Add(sub.GetSubEmitterSystem(i));
            }
            foreach (var system in systems)
                if (system.gameObject.activeInHierarchy && !subEmitters.Contains(system) &&
                    (system.emission.enabled || system.subEmitters.enabled)) system.Play(false);
        }

        public static GameObject Play(string key, Vector3 pos, float scale = 1f, float life = 2.5f) => Play(key, pos, Quaternion.identity, scale, life);

        static GameObject Make(string key, GameObject prefab, Action<ParticleSystem> configure = null, string effectName = null,
            bool authored = false, Action<GameObject> prepareAuthored = null, bool redesign = false)
        {
            string role = effectName ?? key;
            Instantiated++;
            // built under an inactive holder so no pack script wakes up before it is stripped
            if (!staging) { var st = new GameObject("[FxStaging]"); st.SetActive(false); staging = st.transform; }
            var go = Object.Instantiate(prefab, staging);
            go.name = authored || redesign ? prefab.name : effectName ?? key;
            if (redesign)
            {
                go.SetActive(false);
                go.transform.SetParent(Root, false);
                return go;
            }
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var m = p.main;
                m.playOnAwake = false;
                m.stopAction = ParticleSystemStopAction.None;
                if (authored) m.loop = false;
                // Harvest's blood billboards use Shape scaling in the pack. Apply
                // the instance scale to the entire burst, including particle size.
                if (!authored || role == KnightFx.Harvest + ".foe") m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                configure?.Invoke(p);
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                WardMask(r, role);
                if (role == "ray_blood" && r.name == "Held beam")
                {
                    var beam = r.sharedMaterial;
                    if (beam && beam.HasProperty("_Color"))
                    {
                        var block = new MaterialPropertyBlock();
                        r.GetPropertyBlock(block);
                        var wine = new Color(.52f, .015f, .03f);
                        block.SetColor("_Color", wine);
                        foreach (var field in new[] { "_ShapeColor", "_Shape2Color", "_Shape3Color" })
                            if (beam.HasProperty(field))
                            {
                                Color authoredTint = beam.GetColor(field);
                                var neutral = Color.white * authoredTint.maxColorComponent;
                                neutral.a = authoredTint.a;
                                block.SetColor(field, neutral);
                            }
                        r.SetPropertyBlock(block);
                    }
                }
                if (authored) KnightFxLimits.TuneHovlSlash(role, r);
                if (!DisallowedGroundLayer(effectName ?? key, r)) continue;
                if (!authored && r.TryGetComponent<ParticleSystem>(out var p)) KeepKnightLayers(p, false);
                else r.enabled = false;
            }
            foreach (var l in go.GetComponentsInChildren<Light>(true))
            {
                if (authored) l.shadows = LightShadows.None;
                else l.enabled = false;
            }
            foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
            // the packs' demo scripts move, collide, destroy or shake the camera (All In 1's "No AllIn1Shaker found" errors in
            // round 5); the pool, the missiles and our camera own all of that, so every script on a pooled effect is removed
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            // Grave Circle's curse marks on enemies and its mastery pulse are Hex violet; the Knight wears brass (owner,
            // 2026-12-04). Pools are cleared on every scene change, so the hero cannot change under a pooled copy.
            if (prepareAuthored != null) prepareAuthored(go);
            else if (role.StartsWith("zone_hex", StringComparison.Ordinal) ||
                HeroKit.Current == HeroKit.Knight && role is "curse_mark" or "burst_hex")
                KnightFxLimits.TintGraveCircle(go);
            else if (authored && KnightFxFork.Owns(role)) KnightFxFork.Shape(role, go);
            else if (authored && KnightFxWave2.Owns(role)) KnightFxWave2.Shape(role, go);
            else if (authored) KnightFxLimits.Tint(role, go);
            else if (role is "gate_open" or "bone_chips" or "bone_burst_t3")
                KnightFxFork.ShapeRestoredSkillAlternates4(role, go);
            if (!authored && !Hero.LegacyAnim && Dim.TryGetValue(role, out var dim)) ApplyDim(go, dim);
            foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var m = r.sharedMaterial;
                if (!m || !m.HasProperty(receiverTest) || m.GetFloat(receiverTest) != 4f) continue;
                if (!contactMarks.TryGetValue(go, out var marks)) contactMarks.Add(go, marks = new List<Renderer>());
                marks.Add(r);
            }
            go.SetActive(false);
            go.transform.SetParent(Root, false);
            return go;
        }

        /// Creates n idle copies of an effect up front so the first uses in a fight cost nothing.
        public static void Prewarm(string key, int n)
        {
            if (key == "lord_bone_cast") return;
            bool redesigned = RedesignedSigil(key);
            var prefab = redesigned ? RedesignPrefab(key) : Library.Fx(key);
            if (!prefab) return;
            bool authored = HeroKit.Current == HeroKit.Knight && KnightLibraryEffect(key);
            string poolKey = authored ? "knight:part:" + key : key;
            if (!free.TryGetValue(poolKey, out var st)) free[poolKey] = st = new Stack<GameObject>();
            while (st.Count < n && (!MarchRun.Active || idleCount < MarchIdleLimit))
            {
                var go = Make(poolKey, prefab, effectName: key, authored: authored, redesign: redesigned);
                go.SetActive(false);
                st.Push(go);
                idleCount++;
            }
        }

        /// Stops an effect early (zones, wards): it fades out naturally, then recycles.
        public static void Stop(GameObject go, float linger = 1f)
        {
            if (!go) return;
            foreach (var l in live)
                if (l.go == go)
                {
                    foreach (var p in l.ps) if (p) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    l.waitForParticles = false;
                    l.until = Mathf.Min(l.until, Time.time + linger);
                }
        }

        public static void Tick()
        {
            for (int i = live.Count - 1; i >= 0; i--)
                if (!live[i].go || Time.time >= live[i].until && Finished(live[i])) Recycle(i);
        }

        static bool Finished(Live effect)
        {
            if (effect.waitForParticles)
                foreach (var system in effect.ps)
                    if (system && system.gameObject.activeInHierarchy && system.IsAlive(false)) return false;
            return true;
        }

        static void Recycle(int i)
        {
            var l = live[i]; live.RemoveAt(i);
            l.retired = true;
            if (!l.go) return;
            l.go.SetActive(false);
            if (MarchRun.Active && idleCount >= MarchIdleLimit)
            {
                contactMarks.Remove(l.go);
                Object.Destroy(l.go);
                return;
            }
            var ff = l.go.GetComponent<FxFollow>(); if (ff) { ff.target = null; ff.enabled = false; }
            l.go.transform.SetParent(Root, false);
            if (!free.TryGetValue(l.poolKey, out var st)) free[l.poolKey] = st = new Stack<GameObject>();
            st.Push(l.go);
            idleCount++;
        }

        /// Scene change: drop everything (the pool root is not persistent).
        public static void Clear()
        {
            foreach (var l in live)
            {
                l.retired = true;
                if (l.go) Object.Destroy(l.go);
            }
            live.Clear();
            foreach (var st in free.Values) foreach (var g in st) if (g) Object.Destroy(g);
            free.Clear();
            idleCount = 0;
            contactMarks.Clear();
            foreach (var material in groundMaterials.Values) Object.Destroy(material);
            groundMaterials.Clear();
            foreach (var material in wardMaterials.Values) Object.Destroy(material);
            wardMaterials.Clear();
        }
    }

    /// Round 17: keeps a pooled effect on its target's position (not its rotation), after the target has moved this frame.
    public class FxFollow : MonoBehaviour
    {
        public Transform target;
        void LateUpdate()
        {
            if (!target || !target.gameObject.activeInHierarchy) return;
            transform.position = target.position;
        }
    }
}
