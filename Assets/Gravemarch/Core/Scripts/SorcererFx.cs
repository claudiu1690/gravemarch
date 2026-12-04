using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gravemarch.Core
{
    internal static class SorcererFx
    {
        internal readonly struct Ink
        {
            public readonly Color body, edge, deep;
            public Ink(Color b, Color e, Color d) { body = b; edge = e; deep = d; }
            public Ink(uint b, uint e, uint d) { body = RGB(b); edge = RGB(e); deep = RGB(d); }
        }
        internal static Color RGB(uint n) => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255);
        static readonly Ink Spell = new(0x7B4FD6, 0xD9CCFF, 0x2E1A5C);
        static readonly Ink Ice = new(0x4A90C4, 0xCFEFFF, 0x1E4E7A);
        static readonly Ink Blood = new(0x8A2A40, 0xF0D9DE, 0x4A1022);
        internal static Ink Palette(DomainRune rune) => rune?.Domain switch
        {
            Domain.Frost => Ice, Domain.Blood => Blood,
            Domain.Bone => new(0xD8CDB4, 0xF4EAD2, 0x6B6255),
            _ => Spell
        };
        static readonly List<(string skill, Vector3 contact, float until)> flashes = new();
        static readonly HashSet<string> cutsLogged = new();
        static readonly Dictionary<string, ParticleSystem> mistBySkill = new();
        static readonly HashSet<string> castMist = new();
        internal static void BeginCast(string skill) { castMist.Remove(skill); }
        internal static event Action<string,string,Renderer> SourceLayer;
        static readonly Dictionary<string, HashSet<string>> shown = new();
        static readonly Dictionary<string, int> failures = new();
        internal static event Action<string, GameObject> Played;
        internal static void Signal(string key, GameObject go) => Played?.Invoke(key, go);
        internal static void Reset() { shown.Clear(); failures.Clear(); castMist.Clear(); mistBySkill.Clear(); cutsLogged.Clear(); flashes.Clear(); }
        internal static (int layers, int missing) Counts(string skill) =>
            (shown.TryGetValue(skill, out var set) ? set.Count : 0, failures.TryGetValue(skill, out int n) ? n : 0);
        internal static Quaternion Face(Vector3 aim) => aim.sqrMagnitude > .00001f ? Quaternion.LookRotation(aim) : Quaternion.identity;
        internal static GameObject Play(string key, Vector3 pos, Vector3 aim, float life = 0, Transform parent = null,
            float multiplier = 1, DomainRune head = null, DomainRune shaft = null)
        {
            var cat = SorcererCatalogue.Current;
            string skill = key.Substring(0, key.IndexOf('.'));
            if (!cat || !cat.byKey.TryGetValue(key, out var source) || !source.prefab)
            {
                failures.TryGetValue(skill, out int n); failures[skill] = n + 1;
                Debug.LogError("[SorcFx] Missing " + key); return null;
            }
            // Stage inactive so demo scripts, audio and play-on-awake cannot run on instantiation.
            var go = Object.Instantiate(source.prefab, cat.Staging);
            go.name = source.prefab.name;
            go.SetActive(false);
            cat.BindParticleMeshes(key,go);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Face(aim));
            go.transform.localScale = source.prefab.transform.localScale * (source.scaleCap * multiplier);
            if (key == "glacierheart.orb") go.transform.localScale = Vector3.one;
            foreach (var script in go.GetComponentsInChildren<MonoBehaviour>(true)) if (script) Object.DestroyImmediate(script);
            foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (var flare in go.GetComponentsInChildren<LensFlare>(true)) flare.enabled = false;
            foreach (var audio in go.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
            foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var animator in go.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            var systems = go.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var ps in systems)
            {
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.prewarm = main.playOnAwake = false;
                if (skill != "staff") main.loop = false; // equipped socket glows persist between casts
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                main.stopAction = ParticleSystemStopAction.None;
                // Align these secondary layers to the actual skill event. The demo
                // pull's one-second delay otherwise outlives its half-second carrier.
                if (key=="redtide.pull" && ps.name=="FX_PowerDraw_Electricity_01" ||
                    key=="spikes.row" && ps.name=="crumbs")
                    main.startDelay = key=="redtide.pull" ? .08f : .15f;
                var emission = ps.emission;
                // Moving trails author their spacing per metre. Removing that channel
                // leaves little or nothing to emit on short projectile flights.
                if (key is not ("bolt.tail" or "lance.spear" or "lance.evolved" or "shards.wakechips" or "witchmark.wake" or "charnelskull.trail" or "glacierheart.dart"))
                    emission.rateOverDistance = 0;
                var lights = ps.lights;
                lights.enabled = false;
            }

            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (!shown.TryGetValue(skill, out var played)) shown[skill] = played = new();

            flashes.RemoveAll(f => f.until <= Time.time);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                string layer = key + "/" + i + "/" + r.name;
                SourceLayer?.Invoke(skill,layer,null);
                var ps = r.GetComponent<ParticleSystem>();
                bool active = true;
                for (var t = r.transform; t != go.transform; t = t.parent)
                    if (!t.gameObject.activeSelf) { active = false; break; }
                if (!active || !r.enabled) continue;
                bool mist = IsMist(key, r.name);
                bool flash = IsFlash(key, r);
                bool low = mist && (key == "redtide.skid" || key == "spikes.row");
                string reason = CutReason(source, r);
                bool extraMist = mist && (Application.isPlaying && castMist.Contains(skill) ||
                    mistBySkill.TryGetValue(skill,out var previous) && previous &&
                    (previous.IsAlive(false) || previous.transform.IsChildOf(go.transform)));
                if (reason == null && mist && extraMist) reason = "one mist emitter per cast";
                if (reason == null && flash && key != "bloodray.beam" &&
                    flashes.Exists(f => f.skill == skill && (f.contact-pos).sqrMagnitude < .04f))
                    reason = "one contact flash";
                if (reason != null)
                {
                    r.enabled = false;
                    if (ps)
                    {
                        var emission = ps.emission; emission.enabled = false;
                        var children = ps.subEmitters; children.enabled = false;
                    }
                    if (cutsLogged.Add(layer + reason)) Debug.Log($"[SorcLayerCut] {key}/{r.name} ({reason})");
                    continue;
                }
                if (key == "bloodray.beam" && r.name == "ChargingParticles")
                {
                    r.transform.SetParent(go.transform, false);
                    r.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    r.transform.localScale = Vector3.one;
                }
                if (r is TrailRenderer trail && (key == "bolt.tail" || key == "glacierheart.dart"))
                {
                    trail.transform.SetParent(go.transform, false);
                    trail.transform.localPosition = key == "bolt.tail" ? Vector3.back * .22f : Vector3.zero;
                    trail.time = Mathf.Min(trail.time, key == "bolt.tail" ? .18f : .15f);
                    bool back = r.name == "ProjGlowTrail" || r.name == "TrailBack";
                    float width = key == "bolt.tail" ? (back ? .25f : .15f) : (back ? .30f : .17f);
                    if (key == "bolt.tail")
                    {
                        trail.transform.localPosition += Vector3.right * (back ? 0f : .05f);
                        trail.alignment = LineAlignment.View;
                        trail.emitting = true;
                    }
                    trail.widthMultiplier = Mathf.Min(trail.widthMultiplier,width);
                    trail.Clear();
                }
                if (key == "lance.streak" && r is TrailRenderer frost)
                {
                    frost.time = Mathf.Min(.16f,frost.time);
                    frost.widthMultiplier = Mathf.Min(.24f,frost.widthMultiplier);
                    frost.alignment = LineAlignment.View;
                    frost.Clear();
                }
                if (key == "glacierheart.orb") { r.enabled = false; continue; } // fitted below from this mesh
                if (ps && key == "bolt.tail" && mist)
                    ps.transform.localPosition = Vector3.back*.22f;
                if (ps && key == "bolt.dart" && r.name == "core" && r is ParticleSystemRenderer dart)
                {
                    dart.renderMode = ParticleSystemRenderMode.Mesh;
                    dart.mesh = cat.crossQuad;
                    dart.alignment = ParticleSystemRenderSpace.Local;
                    var main = ps.main;
                    main.startSize3D = true;
                    // The crossed carrier is one metre end to end before scaling.
                    main.startSizeX = main.startSizeY = .16f;
                    main.startSizeZ = .78f;
                }
                if (ps && (low || mist && (key == "charnelskull.trail" || key == "glacierheart.steam")))
                {
                    var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
                }
                bool prop = key.StartsWith("glyph.tree") || key.StartsWith("glyph.briar") || key == "charnelskull.skull";
                if (prop) SorcererProps.Finish(cat, (MeshRenderer)r, key);
                else
                {
                    var rune = r.name == "ProjGlowTrail" ? shaft ?? head : head ?? shaft;
                    Ink ink = skill switch {
                        "lance" or "glacierheart" or "hoarfrost" or "shards" => Ice,
                        "bloodray" or "redtide" or "bloodstones" => Blood,
                        "bolt" when key=="bolt.dart" => Spell,
                        "bolt" or "staff" => Palette(rune), _ => Spell
                    };
                    bool homemade = source.path.StartsWith("Assets/Gravemarch/",StringComparison.Ordinal);
                    Tune(r, ps, ink, skill is "charnelskull" or "spikes", mist, low, flash, homemade, go,key);
                    if (key == "bloodstones.drip" && r.name == "drops")
                    {
                        var pigment = new MaterialPropertyBlock();
                        r.GetPropertyBlock(pigment,0);
                        pigment.SetVector("_ColorMid",Blood.body.linear);
                        pigment.SetVector("_ColorCore",Blood.body.linear);
                        pigment.SetVector("_ColorEdge",Blood.deep.linear);
                        r.SetPropertyBlock(pigment,0);
                    }
                    if (key == "bolt.dart" && r.name == "core")
                    {
                        // This Sigil mask was painted with a nearly black centre.
                        var block = new MaterialPropertyBlock();
                        r.GetPropertyBlock(block,0);
                        block.SetColor("_ColorCore",ink.body == Blood.body ? ink.body : ink.edge);
                        r.SetPropertyBlock(block,0);
                    }
                    if (ps) FitToSkill(key, ps, r as ParticleSystemRenderer);
                    if (ps && key == "glyph.wither" && cat.thinWitherSmoke)
                    {
                        var emission = ps.emission;
                        emission.rateOverTimeMultiplier *= .5f;
                    }
                }
                if (key == "bloodstones.stone" && r.name == "shields")
                {
                    var gem = new GameObject("Orbit blood crystal").transform;
                    gem.SetParent(go.transform,false);
                    gem.localRotation = Quaternion.Euler(12,30,8);
                    gem.gameObject.AddComponent<MeshFilter>().sharedMesh = cat.socketMesh;
                    var surface = gem.gameObject.AddComponent<MeshRenderer>();
                    surface.sharedMaterial = cat.bloodCrystal;
                    // This project mesh is two units across each axis. Keep the stone
                    // broad in depth too, so it reads head-on through the whole orbit.
                    gem.localScale = new Vector3(.24f,.28f,.22f) / go.transform.lossyScale.x;
                    r.enabled = false;
                    r = surface;
                }
                if (low && ps && Application.isPlaying) cat.TrackFloorDust(ps);
                SourceLayer?.Invoke(skill,layer,r);
                if (mist && ps)
                {
                    mistBySkill[skill] = ps;
                    if (Application.isPlaying) castMist.Add(skill);
                }
                if (flash) flashes.Add((skill,pos,Time.time+.12f));
                played.Add(layer);
            }
            go.SetActive(true);
            PlayAuthored(systems);
            if (key is "witchmark.dart" or "witchmark.chip" or "witchmark.wake")
            {
                var ps = go.GetComponent<ParticleSystem>();
                ps.Play(false);
                ps.Emit(1);
                if (key == "witchmark.dart")
                {
                    // Two sizes of the pack's soft glow mask give a dense centre and a halo.
                    ps.Emit(new ParticleSystem.EmitParams { startSize = .82f,
                        startColor = Color.Lerp(Spell.body,Spell.edge,.45f) },1);
                }
            }
            if (key == "witchfall.strike")
            {
                // Start the two authored t=0 bolts now. Legacy prefabs can import
                // their old burst probability as zero. Preserve the burst count.
                var strike=go.GetComponent<ParticleSystem>();
                if (strike && strike.emission.burstCount > 0)
                {
                    strike.Simulate(1f/120,false,true,false);
                    if (strike.particleCount==0) strike.Emit(Mathf.RoundToInt(strike.emission.GetBurst(0).count.Evaluate(0)));
                    strike.Play(false);
                }
            }
            if (life > 0) Object.Destroy(go, life);
            if (key == "glacierheart.orb")
            {
                var roll = SorcererProps.Boulder(go.transform, cat);
                string layer = key + "/0/" + renderers[0].name;
                played.Add(layer);
                SourceLayer?.Invoke(skill,layer,roll.GetChild(0).GetComponent<Renderer>());
            }
            if (key == "glacierheart.steam") ShedIce(go.transform, cat);
            if (key == "glacierheart.dart") SorcererProps.Icicle(go.transform, cat, 0, Vector3.forward, 1.12f, 1.35f);
            if (key == "charnelskull.skull") SorcererProps.Skull(go.transform, cat);
            AddDetail(cat,key,go,life,head,shaft);
            Played?.Invoke(key, go);
            return go;
        }

        // A single stationary card samples an original mask inside the existing
        // footprint. A card travelling with a projectile stays in local space.
        internal static Renderer Detail(Transform parent, Material material, Vector3 local, Vector2 size,
            float seconds, bool ground=false, float rotation=0, float opacity=1)
        {
            var layer=new GameObject(material.name).transform;
            layer.SetParent(parent,false);
            layer.localPosition=local;
            var ps=layer.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.loop=false; main.playOnAwake=false; main.startSpeed=0;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            main.startLifetime=seconds; main.startSize3D=true;
            main.startSizeX=size.x; main.startSizeY=size.y; main.startSizeZ=1;
            main.startColor=new Color(1,1,1,opacity);
            main.startRotation=rotation*Mathf.Deg2Rad;
            var shape=ps.shape; shape.enabled=false;
            var emission=ps.emission; emission.enabled=false;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ground ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial=material;
            if (seconds<2)
            {
                var over=ps.colorOverLifetime;
                over.enabled=true;
                var fade=new Gradient();
                fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.9f,.35f),new GradientAlphaKey(0,1)});
                over.color=fade;
            }
            ps.Play(false);
            ps.Emit(1);
            return renderer;
        }

        internal static void RecordDetail(string key,Renderer renderer)
        {
            string skill=key.Split('.')[0];
            SourceLayer?.Invoke(skill,key,renderer);
            if (shown.TryGetValue(skill,out var layers)) layers.Add(key);
        }

        static void AddDetail(SorcererCatalogue cat,string key,GameObject go,float life,DomainRune head,DomainRune shaft)
        {
            var root=go.transform;
            switch (key)
            {
                case "bolt.dart":
                    var point = new GameObject("Violet bolt").transform;
                    point.SetParent(root,false);
                    point.localScale = new Vector3(.10f,.10f,.39f);
                    point.gameObject.AddComponent<MeshFilter>().sharedMesh = cat.socketMesh;
                    var facet = point.gameObject.AddComponent<MeshRenderer>();
                    facet.sharedMaterial = cat.boltCrystal;
                    RecordDetail("bolt.dart/facet",facet);
                    break;
                case "bolt.hit":
                    var lamp=Detail(root,cat.boltLight,Vector3.zero,Vector2.one*.65f,.12f,opacity:.38f);
                    var ink=Palette(head??shaft);
                    var tint=new MaterialPropertyBlock();
                    tint.SetColor("_ColorMid",ink.body);
                    tint.SetColor("_ColorCore",ink.body==Blood.body?ink.body:ink.edge);
                    tint.SetColor("_ColorEdge",ink.deep);
                    lamp.SetPropertyBlock(tint);
                    Play("bolt.contact",root.position,root.forward,.28f,head:head,shaft:shaft);
                    break;
                case "witchmark.dart":
                    var orbit = new GameObject("Seeker orbit").transform;
                    orbit.SetParent(root,false);
                    orbit.localRotation = Quaternion.Euler(28,0,0);
                    for (int i=0;i<3;i++)
                    {
                        float angle=i*2*Mathf.PI/3;
                        var seat = new Vector3(.54f*Mathf.Cos(angle),.47f*Mathf.Sin(angle),-.08f);
                        Play("witchmark.chip",orbit.TransformPoint(seat),root.forward,parent:orbit);
                    }
                    Play("witchmark.wake",root.position-root.forward*.18f,root.forward,parent:root);
                    break;
                case "lance.spear":
                case "lance.evolved":
                    Play("lance.streak",root.position,root.forward,parent:root);
                    Play("lance.fracture",root.position,-root.forward,parent:root);
                    break;
                case "shards.hit":
                    Play("shards.splinters",root.position,-root.forward,.32f);
                    break;
                case "lance.hit":
                    Play("lance.fracture",root.position,-root.forward,.28f);
                    Detail(root,cat.frostSplinters,Vector3.zero,new Vector2(1.05f,.9f),.24f,rotation:32);
                    break;
                case "hoarfrost.crust":
                    Detail(root,cat.fieldIce,Vector3.up*.03f,new Vector2(.92f,.72f),30,true,root.eulerAngles.y,.76f);
                    break;
                case "bloodstones.cut":
                    var slash = Detail(root,cat.stoneTrail,Vector3.zero,new Vector2(1.15f,.32f),
                        .18f,true,root.eulerAngles.y);
                    RecordDetail(key+"/cut",slash);
                    break;
                case "shards.needle":
                    Play("shards.wakechips",root.position,-root.forward,parent:root);
                    // Each individual trail ends along the distance already flown by the needle.
                    var trail=new GameObject("Marrow wake").transform;
                    trail.SetParent(root,false);
                    var wake=trail.gameObject.AddComponent<TrailRenderer>();
                    wake.sharedMaterial=cat.marrowWake;
                    wake.time=.12f; wake.minVertexDistance=.05f;
                    wake.startWidth=.20f; wake.endWidth=.025f;
                    wake.autodestruct=false;
                    break;
                case "charnelskull.break":
                case "charnelskull.bounce":
                    Play("charnelskull.fragments",root.position,Vector3.up,.32f);
                    Detail(root,cat.skullDebris,Vector3.zero,Vector2.one*(key=="charnelskull.bounce"?.7f:1.05f),Mathf.Min(.24f,life),rotation:39);
                    break;
                case "bloodray.splat":
                case "redtide.splat":
                    // These Synty demo splats bind Unity's built-in particle material.
                    // Give their contact a separate original droplet sheet if unavailable.
                    var spray=go.GetComponentInChildren<ParticleSystemRenderer>();
                    if (spray && !spray.enabled)
                    {
                        var finish=key=="bloodray.splat" ? cat.raySpray : cat.tideSpray;
                        var drops=Detail(root,finish,Vector3.zero,Vector2.one*.72f,.24f,rotation:root.eulerAngles.y);
                        RecordDetail(key+"/droplets",drops);
                    }
                    break;
            }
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

        static ParticleSystem.MinMaxGradient Map(ParticleSystem.MinMaxGradient value, Func<Color,Color> shift)
        {
            Gradient MapGradient(Gradient source)
            {
                var keys = source.colorKeys;
                for (int i = 0; i < keys.Length; i++) keys[i].color = shift(keys[i].color);
                var result = new Gradient { mode = source.mode, colorSpace = source.colorSpace };
                var alpha = source.alphaKeys;
                for (int i = 0; i < alpha.Length; i++)
                    alpha[i].alpha = shift(new Color(1,1,1,alpha[i].alpha)).a;
                result.SetKeys(keys, alpha);
                return result;
            }
            switch (value.mode)
            {
                case ParticleSystemGradientMode.Color: value.color = shift(value.color); break;
                case ParticleSystemGradientMode.TwoColors: value.colorMin = shift(value.colorMin); value.colorMax = shift(value.colorMax); break;
                case ParticleSystemGradientMode.TwoGradients:
                    value.gradientMin = MapGradient(value.gradientMin); value.gradientMax = MapGradient(value.gradientMax); break;
                default: value.gradient = MapGradient(value.gradient); break;
            }
            return value;
        }

        static void ShedIce(Transform trail, SorcererCatalogue cat)
        {
            var chips = new GameObject("Shedding ice").transform;
            chips.SetParent(trail, false);
            chips.position += Vector3.up * .32f;
            var ps = chips.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f,.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.25f,.8f);
            main.gravityModifier = .65f;
            main.startRotation3D = true;
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0, 2*Mathf.PI);
            var mesh = cat.crustParticle;
            float span = Mathf.Max(mesh.bounds.size.x, Mathf.Max(mesh.bounds.size.y, mesh.bounds.size.z));
            main.startSize = new ParticleSystem.MinMaxCurve(.09f/span,.18f/span);
            main.maxParticles = 12;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .4f;
            var emission = ps.emission;
            emission.rateOverTime = 18;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.sharedMaterial = cat.iceFinish;
            ps.Play(false);
        }

        // Spatial ceilings from the approved spell. Preserve the variation of each
        // source curve even when the demo prefab was authored for a much larger stage.
        static void FitToSkill(string key, ParticleSystem ps, ParticleSystemRenderer r)
        {
            var main = ps.main;
            // The one-shot body belongs to its moving or growing carrier.
            // Detached chips keep the simulation space stored in the prefab.
            if (key == "bolt.dart" || key == "hoarfrost.crust" ||
                key == "lance.spear" && ps.name == "spear")
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            if (key is "witchmark.dart" or "witchmark.chip" or "witchmark.wake")
            {
                // Emit once at the seat. The impact and debris prefabs otherwise
                // shrink, scatter and fade their particles during the approach.
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startSpeed = 0;
                main.gravityModifier = 0;
                main.maxParticles = key == "witchmark.dart" ? 2 : 1;
                main.startLifetime = key == "witchmark.wake" ? 2f : float.PositiveInfinity;
                main.startDelay = 0;
                main.startSize3D = false;
                main.startSize = 1.5f;
                main.startColor = Spell.body;
                var emission = ps.emission; emission.enabled = false;
                var growth = ps.sizeOverLifetime; growth.enabled = false;
                var colour = ps.colorOverLifetime; colour.enabled = false;
                var noise = ps.noise; noise.enabled = false;
                var collision = ps.collision; collision.enabled = false;
                var shape = ps.shape; shape.enabled = false;
                var velocity = ps.velocityOverLifetime; velocity.enabled = false;
                var events = ps.subEmitters; events.enabled = false;
                if (key == "witchmark.chip" && r && r.mesh)
                {
                    var span = r.mesh.bounds.size;
                    main.startSize = .24f / Mathf.Max(.001f,Mathf.Max(span.x,Mathf.Max(span.y,span.z)));
                    main.startColor = Spell.edge;
                    var rotation = ps.rotationOverLifetime; rotation.enabled = false;
                }
                if (key == "witchmark.wake")
                {
                    var trails = ps.trails;
                    trails.worldSpace = true;
                    trails.minVertexDistance = .04f;
                    trails.sizeAffectsWidth = trails.sizeAffectsLifetime = false;
                    trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,.15f,1,.015f));
                    trails.lifetime = .045f;
                    trails.inheritParticleColor = true;
                    trails.colorOverTrail = trails.colorOverLifetime = Color.white;
                }
            }
            if (key == "witchmark.hit" && ps.name == "splat")
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startLifetime = float.PositiveInfinity;
                main.startSize = 1.25f; // 0.44 m on the hit prefab's 0.35 scale
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var growth = ps.sizeOverLifetime; growth.enabled = false;
                var fade = ps.colorOverLifetime; fade.enabled = false;
            }
            if (key == "lance.fracture")
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var shape = ps.shape; shape.enabled = false;
                main.startLifetime = Cap(main.startLifetime,.28f);
                main.startSpeed = Cap(main.startSpeed,2);
                CapSize(main,.42f);
                main.maxParticles = Mathf.Min(main.maxParticles,12);
            }
            if (key == "shards.wakechips" && r && r.mesh)
            {
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = Cap(main.startLifetime,.22f);
                main.startSpeed = Cap(main.startSpeed,1.3f);
                CapSize(main,.19f / Mathf.Max(.001f,r.mesh.bounds.size.magnitude));
            }
            if (key == "glyph.ash")
            {
                // Return the demo's 8 m wide leaf box to the branches that shed it.
                var shape = ps.shape;
                shape.position = Vector3.zero;
                shape.scale = new Vector3(1.6f,.35f,1.6f);
                main.startLifetime = Cap(main.startLifetime,.85f);
                CapSize(main,.45f);
            }
            if (key == "hoarfrost.flurry")
            {
                // The pack's snowfall normally spawns over the entire scene.
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.rotation = new Vector3(90,0,0);
                shape.radius = 1;
                shape.scale = Vector3.one;
                shape.position = Vector3.zero;
                main.startLifetime = Cap(main.startLifetime,.6f);
                main.startSpeed = Cap(main.startSpeed,.4f);
                main.maxParticles = Mathf.Min(main.maxParticles,72);
                CapSize(main,.10f);
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            if (key is "bolt.contact" or "glyph.splinters" or "spikes.debris" or "shards.splinters" or
                "charnelskull.fragments" or "redtide.drops" or "witchfall.fork")
            {
                main.startLifetime = Cap(main.startLifetime,.36f);
                main.startSpeed = Cap(main.startSpeed,4f);
                if (key == "spikes.debris") CapSize(main,.34f);
                if (key == "witchfall.fork") CapSize(main,.9f);
            }
            if (key == "witchfall.strike" && ps.name == "FX_LightningStrike_01" && r)
            {
                r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                r.pivot = new Vector3(0,.5f,0);
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            float size = key switch
            {
                "redtide.splash" when ps.name == "SplashStreak" => .54f,
                "redtide.splash" when ps.name == "Drops" => .16f,
                "redtide.skid" => .30f, "charnelskull.trail" => .29f, "staff.motes" => .018f,
                "bloodray.splat" or "redtide.splat" or "bloodstones.cut" => .20f,
                _ => 0
            };
            if (size > 0) CapSize(main, size);
            if (key == "redtide.splash")
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                if (ps.name == "Drops") main.startSpeed = Cap(main.startSpeed,4);
                if (ps.name is "MainSplash" or "Splash" or "DarkBackWater")
                {
                    // A low tangential sheet, carried by TidePlume. Keep the pack
                    // flipbook, custom data streams and material on each renderer.
                    bool backing = ps.name == "DarkBackWater";
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.startSize3D = true;
                    main.startSizeX = ps.name == "Splash" ? .74f : 1f;
                    main.startSizeY = backing ? .82f : ps.name == "Splash" ? .52f : .93f;
                    main.startSizeZ = 1;
                    main.startRotation3D = false;
                    main.startRotation = main.startSpeed = main.startDelay = 0;
                    main.startLifetime = .32f;
                    main.startColor = backing ? Blood.deep : Blood.body;
                    var shape = ps.shape; shape.enabled = false;
                    var growth = ps.sizeOverLifetime; growth.enabled = false;
                    var fade = ps.colorOverLifetime; fade.enabled = true;
                    var gradient = new Gradient();
                    gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                        new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.63f),new GradientAlphaKey(0,1)});
                    fade.color = gradient;
                    var emission = ps.emission;
                    emission.rateOverTime = 0;
                    emission.SetBursts(new[]{new ParticleSystem.Burst(0,1)});
                    r.renderMode = backing ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
                    r.alignment = ParticleSystemRenderSpace.Local;
                    r.pivot = backing ? Vector3.zero : Vector3.up*.25f;
                }
            }
            if (key == "bloodray.splat" || key == "redtide.splat" || key == "bloodstones.cut")
            {
                main.startSpeed = Cap(main.startSpeed,2.4f);
                main.startLifetime = Cap(main.startLifetime,.30f);
                if (r && r.renderMode == ParticleSystemRenderMode.Mesh && r.mesh)
                {
                    var bounds = r.mesh.bounds.size;
                    CapSize(main,.19f / Mathf.Max(.001f,Mathf.Max(bounds.x,bounds.y,bounds.z)));
                }
            }
            if (key == "staff.motes") main.maxParticles = Mathf.Min(main.maxParticles,8);
        }

        static void CapSize(ParticleSystem.MainModule main,float limit)
        {
            if (main.startSize3D)
            {
                main.startSizeX = Cap(main.startSizeX,limit);
                main.startSizeY = Cap(main.startSizeY,limit);
                main.startSizeZ = Cap(main.startSizeZ,limit);
            }
            else main.startSize = Cap(main.startSize,limit);
        }
        static bool Has(string value, string part) => value.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        static bool Forbidden(string n) => Has(n,"arrow") || Has(n,"chevron") || Has(n,"rune") ||
            Has(n,"glyph") || Has(n,"ritual") || Has(n,"rainbow") || Has(n,"star") && !Has(n,"start");
        static string CutReason(KnightFxSources.Source source, Renderer r)
        {
            // BlueBeam's demo strip and our procedural BloodRay ribbon must never
            // occupy the same surface. Keep the pack material on the disabled strip.
            if (source.key == "bloodray.beam" && r.name == "BlueBeam") return "home-made Blood Ray ribbon";
            if (!source.path.StartsWith("Assets/Gravemarch/", StringComparison.Ordinal))
            {
                // These three demo roots refer to the Unity default particle material.
                // Keep a native URP binding if the pack acquires one in a later sync.
                if (source.key is "bloodray.splat" or "redtide.splat" or "bloodstones.cut")
                {
                    var primary=r.sharedMaterial;
                    if (!primary || !primary.shader || primary.GetTag("RenderPipeline",false,"")!="UniversalPipeline")
                        return "built-in splat has no native URP material";
                }
                foreach (var m in r.sharedMaterials)
                    if (m && (!m.shader || m.shader.name.StartsWith("Particles/",StringComparison.Ordinal) ||
                        m.shader.name.StartsWith("Legacy Shaders/",StringComparison.Ordinal) ||
                        m.shader.name.StartsWith("Mobile/Particles/",StringComparison.Ordinal) ||
                        m.shader.name == "Standard" || m.shader.name == "Hidden/InternalErrorShader"))
                        return "unconverted source material " + m.name;
            }
            if (source.excludedLayers != null && Array.IndexOf(source.excludedLayers, r.name) >= 0) return "kit exclusion";
            if (FxPool.DisallowedGroundLayer(source.key, r) || Forbidden(r.name)) return "owner shape";
            bool ground = Has(r.name,"ground") || FxPool.IsGroundLayer(r);
            bool Rejected(string name) => Forbidden(name) || ground && (Has(name,"ring") || Has(name,"circle") || Has(name,"triangle"));
            foreach (var mat in r.sharedMaterials)
            {
                if (!mat) continue;
                if (Rejected(mat.name)) return "owner material " + mat.name;
                foreach (var slot in mat.GetTexturePropertyNames())
                {
                    var image = mat.GetTexture(slot);
                    if (image && (Rejected(image.name) || image.name == "T_Crack")) return "owner mask " + image.name;
                }
            }
            return null;
        }
        static bool IsMist(string key, string name) => Has(name,"smoke") || Has(name,"mist") || Has(name,"dust") ||
            Has(name,"fog") || Has(name,"steam") || Has(name,"puff") || key == "glyph.smoke";
        static bool IsFlash(string key, Renderer r) => !key.StartsWith("staff.") && key != "witchmark.dart" && r is ParticleSystemRenderer p &&
            p.renderMode != ParticleSystemRenderMode.Mesh && (Has(r.name,"flash") || Has(r.name,"glow") ||
            Has(r.name,"flare") || r.name == "ChargingParticles" || r.name == "core" &&
            (key.EndsWith(".hit") || key.EndsWith(".burst") || key.EndsWith(".cast")));

        static float Peak(ParticleSystem.MinMaxCurve curve)
        {
            if (curve.mode == ParticleSystemCurveMode.Constant) return curve.constant;
            if (curve.mode == ParticleSystemCurveMode.TwoConstants) return Mathf.Max(curve.constantMin, curve.constantMax);
            // A Hermite segment lies inside the hull of its Bezier controls.
            // This also bounds narrow peaks between keys without resampling the curve.
            float Bound(AnimationCurve graph)
            {
                if (graph == null) return 0;
                var keys = graph.keys;
                float high = 0, m = curve.curveMultiplier;
                for (int i=0;i<keys.Length;i++)
                {
                    var k = keys[i];
                    high = Mathf.Max(high,k.value*m);
                    if (i+1>=keys.Length) continue;
                    var next = keys[i+1];
                    float dt = next.time-k.time;
                    if (float.IsInfinity(k.outTangent) || float.IsInfinity(next.inTangent)) continue;
                    float outWeight = (k.weightedMode & WeightedMode.Out)!=0 ? k.outWeight : 1f/3;
                    float inWeight = (next.weightedMode & WeightedMode.In)!=0 ? next.inWeight : 1f/3;
                    high = Mathf.Max(high,(k.value+k.outTangent*dt*outWeight)*m,
                        (next.value-next.inTangent*dt*inWeight)*m);
                }
                return high;
            }
            return curve.mode == ParticleSystemCurveMode.TwoCurves ? Mathf.Max(Bound(curve.curveMin),Bound(curve.curveMax)) :
                Bound(curve.curve);
        }
        static ParticleSystem.MinMaxCurve Cap(ParticleSystem.MinMaxCurve curve, float max)
        {
            float peak = Peak(curve);
            if (peak <= max) return curve;
            if (curve.mode == ParticleSystemCurveMode.Constant) curve.constant = max;
            else if (curve.mode == ParticleSystemCurveMode.TwoConstants)
            {
                curve.constantMin *= max / peak;
                curve.constantMax *= max / peak;
            }
            else curve.curveMultiplier *= max / peak;
            return curve;
        }
        // A coloured pack tint can filter out a violet or wine particle completely.
        // Shift only its native tint on an instance; retain all maps, passes and keywords.
        static void NativeTint(Renderer renderer, GameObject root, Ink ink, string key)
        {
            var slots = renderer.sharedMaterials;
            bool changed = false;
            for (int i=0; i<slots.Length; i++)
            {
                var source=slots[i];
                if (!source) continue;
                string field = source.HasProperty("_BaseColor") ? "_BaseColor" :
                    source.HasProperty("_TintColor") ? "_TintColor" : "_Color";
                if (!source.HasProperty(field)) continue;
                var colour=source.GetColor(field);
                Color.RGBToHSV(colour,out _,out float saturation,out _);
                bool CapFloat(string property)
                {
                    int index=source.shader.FindPropertyIndex(property);
                    return index>=0 && source.shader.GetPropertyType(index) is
                        (UnityEngine.Rendering.ShaderPropertyType.Float or UnityEngine.Rendering.ShaderPropertyType.Range)
                        && source.GetFloat(property)>1;
                }
                bool capGlow=CapFloat("_Glow");
                bool capEmission=CapFloat("_Emission");
                bool propShader = source.HasProperty("_Albedo_Map") && source.HasProperty("_BaseColor");
                bool blood = ink.body == Blood.body;
                bool tintedGlow = source.HasProperty("_GlowColor") && source.IsKeywordEnabled("GLOW_ON");
                if (!propShader && !blood && !tintedGlow && saturation < .08f && colour.maxColorComponent<=1 && !capGlow && !capEmission) continue;
                var instances = root.GetComponent<SorcererMaterialInstances>();
                if (!instances) instances = root.AddComponent<SorcererMaterialInstances>();
                var copy = instances.Copy(source);
                // Generic Basic has no vertex-colour input. Give its lit chips the
                // pigment here. Alpha-blended blood keeps a dark native multiplier.
                float value=Mathf.Min(1,colour.maxColorComponent);
                var multiplier = propShader ? ink.body : blood && key != "redtide.splash" ? new Color(.57f,.44f,.38f) : Color.white;
                var native = multiplier * value;
                if (key == "witchmark.chip") native = Color.Lerp(Spell.body,Spell.edge,.35f);
                native.a = colour.a;
                copy.SetColor(field,native);
                if (tintedGlow) copy.SetColor("_GlowColor",blood ? ink.deep : ink.body);
                if (propShader && copy.HasProperty("_Emission_Color"))
                    copy.SetColor("_Emission_Color",ink.body * Mathf.Min(1,source.GetColor("_Emission_Color").maxColorComponent));
                if (capGlow) copy.SetFloat("_Glow",1);
                if (capEmission) copy.SetFloat("_Emission",1);
                slots[i]=copy;
                changed=true;
            }
            if (changed) renderer.sharedMaterials=slots;
        }

        static void Tune(Renderer r, ParticleSystem ps, Ink ink, bool bone, bool mist, bool low, bool flash, bool homemade, GameObject root, string key)
        {
            var mat = r.sharedMaterial;
            bool data = homemade && mat && (mat.HasProperty("_ColorMid") || mat.HasProperty("_Ink"));
            bool spark = Has(r.name,"spark");
            bool core = Has(r.name,"core") || Has(r.name,"beam") || Has(r.name,"lightning");
            Color Shift(Color c, Color pigment)
            {
                float v = c.maxColorComponent;
                if (v <= 0) return c;
                var mixed = Color.Lerp(Color.white, c/v, .18f) * pigment;
                // Wine keeps the pigment value. Normalising a broad blood facet to
                // the source white value turns it rose under the battle grade.
                var result = bone ? c : ink.body == Blood.body ? mixed * Mathf.Min(1,v) :
                    mixed * (v / Mathf.Max(.001f, mixed.maxColorComponent));
                if (mist && result.maxColorComponent > .75f) result *= .75f / result.maxColorComponent;
                result.a = c.a;
                return result;
            }
            Color Layer(Color c) => Shift(c, mist ? ink.deep : (spark || core) && ink.body != Blood.body ? ink.edge : ink.body);
            if (!homemade && !bone)
                NativeTint(r,root,ink,key);
            var mats = homemade ? r.sharedMaterials : Array.Empty<Material>();
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < mats.Length; i++)
            {
                mat = mats[i];
                if (!mat) continue;
                r.GetPropertyBlock(block, i);
                for (int j = 0; j < mat.shader.GetPropertyCount(); j++)
                {
                    string field = mat.shader.GetPropertyName(j);
                    var type = mat.shader.GetPropertyType(j);
                    if ((type == UnityEngine.Rendering.ShaderPropertyType.Float || type == UnityEngine.Rendering.ShaderPropertyType.Range)
                        && (Has(field,"emission") || field is "_Glow" or "_GlowIntensity") && mat.GetFloat(field) > 1) block.SetFloat(field, 1);
                    if (type != UnityEngine.Rendering.ShaderPropertyType.Color) continue;
                    Color c = mat.GetColor(field);
                    Color.RGBToHSV(c, out _, out float sat, out _);
                    if (data || sat > .08f || mist)
                    {
                        var pigment = Has(field,"core") || Has(field,"light") || Has(field,"rim") ? ink.edge :
                            Has(field,"dark") || Has(field,"edge") ? ink.deep : ink.body;
                        if (ink.body == Blood.body && pigment == ink.edge) pigment = ink.body;
                        if (data && !bone && !mist)
                        {
                            float alpha = c.a;
                            // The mask's vertex colour is an erosion/brightness control.
                            // Apply the hue to the palette and keep relative authored values here.
                            float value=Mathf.Min(1,c.maxColorComponent);
                            c = ink.body==Blood.body ? pigment*value :
                                pigment*(value/Mathf.Max(.001f,pigment.maxColorComponent));
                            c.a = alpha;
                        }
                        else c = Layer(c);
                    }
                    if ((Has(field,"emission") || Has(field,"glow")) && c.maxColorComponent > 1)
                    { float alpha = c.a; c /= c.maxColorComponent; c.a = alpha; }
                    block.SetColor(field, c);
                }
                r.SetPropertyBlock(block,i);
            }
            if (r is TrailRenderer trail && !bone)
                trail.colorGradient = Map(new ParticleSystem.MinMaxGradient(trail.colorGradient),Layer).gradient;
            if (!ps) return;
            var main = ps.main;
            var over = ps.colorOverLifetime;
            if (!data && !bone)
            {
                Color Value(Color c) => new Color(c.maxColorComponent,c.maxColorComponent,c.maxColorComponent,c.a);
                if (over.enabled)
                {
                    over.color = Map(over.color,Layer);
                    if (!bone) main.startColor = Map(main.startColor,Value);
                }
                else main.startColor = Map(main.startColor,Layer);
                var speed = ps.colorBySpeed;
                if (speed.enabled && !bone) speed.color = Map(speed.color,Value);
                var trails = ps.trails;
                if (trails.enabled)
                {
                    // Inherited particle colour already carries the pigment.
                    trails.colorOverTrail = Map(trails.colorOverTrail, trails.inheritParticleColor ? Value : Layer);
                    trails.colorOverLifetime = Map(trails.colorOverLifetime,Value);
                }
            }
            // The object expiry limits display time. Shortening every particle lifetime
            // also rushes its authored size and colour curves through their fade.
            if (!mist && !flash) return;
            // The two low dust sources are confined to the actual floor in LateUpdate.
            // Every other cloud, including steam seated below the orb, can cross a body.
            main.startLifetime = Cap(main.startLifetime, low ? .60f : mist ? .30f : .12f);
            main.maxParticles = Mathf.Min(main.maxParticles, low ? 12 : mist ? 6 : 1);
            var size = ps.sizeOverLifetime;
            float growth = !size.enabled ? 1 : size.separateAxes ?
                Mathf.Max(Peak(size.x), Mathf.Max(Peak(size.y), Peak(size.z))) : Peak(size.size);
            var bySpeed = ps.sizeBySpeed;
            if (bySpeed.enabled) growth *= bySpeed.separateAxes ?
                Mathf.Max(Peak(bySpeed.x), Mathf.Max(Peak(bySpeed.y), Peak(bySpeed.z))) : Peak(bySpeed.size);
            var scale = r.transform.lossyScale;
            float limit = (low ? 1.6f : mist ? .9f : 1.2f) / Mathf.Max(1, growth * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            CapSize(main,limit);
            main.startColor = Map(main.startColor,c => { c.a = Mathf.Min(c.a, low ? .45f : mist ? .22f : .6f); return c; });
            if (mist)
            {
                // Fade the lifetime alpha without repainting the authored RGB keys.
                // Keep RGB shader data and sample both ends of a random gradient independently.
                Gradient Fade(float random)
                {
                    var original = over.enabled ? over.color : new ParticleSystem.MinMaxGradient(Color.white);
                    var alpha = new GradientAlphaKey[8];
                    float fadeAt = low ? .5f : .4f;
                    float[] times = { 0, .1f, .25f, fadeAt, .6f, .75f, .9f, 1 };
                    for (int j = 0; j < times.Length; j++)
                    {
                        float a = original.Evaluate(times[j],random).a*(1-Mathf.InverseLerp(fadeAt,1,times[j]));
                        alpha[j] = new GradientAlphaKey(j>3 ? Mathf.Min(alpha[j-1].alpha,a) : a,times[j]);
                    }
                    var curve = random == 0 ? original.gradientMin : original.gradientMax;
                    var rgb = original.mode is ParticleSystemGradientMode.Gradient or ParticleSystemGradientMode.RandomColor ?
                        original.gradient : original.mode == ParticleSystemGradientMode.TwoGradients ? curve : null;
                    var result = new Gradient();
                    if (rgb != null) { result.mode = rgb.mode; result.colorSpace = rgb.colorSpace; }
                    var colour = original.Evaluate(0,random);
                    result.SetKeys(rgb != null ? rgb.colorKeys : new[] {
                        new GradientColorKey(colour,0), new GradientColorKey(colour,1) }, alpha);
                    return result;
                }
                var fade = new ParticleSystem.MinMaxGradient(Fade(0),Fade(1));
                over.enabled = true; over.color = fade;
            }
        }
    }
}
