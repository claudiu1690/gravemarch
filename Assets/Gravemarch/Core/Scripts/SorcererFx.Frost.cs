using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravemarch.Core
{
    internal static partial class SorcererFx
    {
        internal static GameObject PlayFrostHexPath(string key, Vector3 position, Vector3 aim, bool first,
            float life = 0f, Transform parent = null, float warmup = 0f, float multiplier = 1f) =>
            PlayPath(key, position, aim, first, life, parent, multiplier, warmup: warmup);

        static void BrightenFrostHexPath(GameObject effect)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in effect.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled) continue;
                var materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    var material = materials[slot];
                    if (!material || !material.shader) continue;
                    block.Clear();
                    var shader = material.shader;
                    for (int i = 0; i < shader.GetPropertyCount(); i++)
                    {
                        string name = shader.GetPropertyName(i);
                        var type = shader.GetPropertyType(i);
                        if (type != ShaderPropertyType.Color &&
                            !(type == ShaderPropertyType.Vector &&
                              (name.Contains("Color", StringComparison.OrdinalIgnoreCase) || name.Contains("Tint", StringComparison.OrdinalIgnoreCase))))
                            continue;
                        if (type == ShaderPropertyType.Color)
                        {
                            var colour = material.GetColor(name);
                            block.SetColor(name, new Color(colour.r * 1.6f, colour.g * 1.6f, colour.b * 1.6f, colour.a));
                        }
                        else
                        {
                            var colour = material.GetVector(name);
                            block.SetVector(name, new Vector4(colour.x * 1.6f, colour.y * 1.6f, colour.z * 1.6f, colour.w));
                        }
                    }
                    renderer.SetPropertyBlock(block, slot);
                }
            }
        }

        internal static void RimeGlacier(GameObject orb, float scale, bool first)
        {
            var roll = orb.transform.Find("Rolling ice");
            if (!roll) return;
            orb.transform.localScale = Vector3.one * scale;
            var cat = SorcererCatalogue.Current;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", first ? RGB(0xB9E0F2) : RGB(0x97CBE5));
            foreach (var renderer in roll.GetComponentsInChildren<MeshRenderer>())
                if (renderer.sharedMaterial == cat.GlacierFinish) renderer.SetPropertyBlock(tint);
        }

        internal static GameObject MakeGlacierPillar(Vector3 ground, Vector3 outward, int index, float height,
            float lean, bool crown, bool first)
        {
            var cat = SorcererCatalogue.Current;
            if (!cat || cat.iceSpikes == null || cat.iceSpikes.Length == 0) return null;
            var root = new GameObject(crown ? "Still Heart crown" : "Deep Winter trail spike");
            root.transform.position = ground;
            var direction = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, outward)) * Vector3.up;
            var blade = AddFrostBlade(root.transform, cat, index, Vector3.zero, direction,
                height / Mathf.Cos(lean * Mathf.Deg2Rad), crown ? .85f : .65f);
            var renderer = blade.GetComponent<MeshRenderer>();
            var tint = new MaterialPropertyBlock();
            var ice = RGB(crown ? 0x80BDD9u : 0xADD7EAu);
            tint.SetColor("_BaseColor", first ? Color.Lerp(ice, RGB(0xD4EEFA), .24f) : ice);
            renderer.SetPropertyBlock(tint);
            if (crown)
            {
                var tip = AddFrostBlade(root.transform, cat, index, direction * (height * .73f), direction, height * .32f, .58f);
                var tipRenderer = tip.GetComponent<MeshRenderer>();
                tint.SetColor("_BaseColor", RGB(0xC4E4F0));
                tipRenderer.SetPropertyBlock(tint);
            }
            if (first) root.transform.localScale *= 1.25f;
            Signal(crown ? "glacierheart.b.crown" : "glacierheart.a.trail", root);
            return root;
        }

        internal static GameObject PlayGlacierSteam(Vector3 position, Vector3 aim, Transform parent)
        {
            var steam = Play("glacierheart.steam", position, aim, parent: parent);
            if (!steam) return null;
            foreach (var renderer in steam.GetComponentsInChildren<ParticleSystemRenderer>())
            {
                var system = renderer.GetComponent<ParticleSystem>();
                var texture = SorcererCatalogue.Atlas(renderer.sharedMaterial);
                if (!texture || texture == Texture2D.whiteTexture || texture == Texture2D.blackTexture ||
                    texture == Texture2D.grayTexture || texture.name == "Default-Particle")
                {
                    renderer.enabled = false;
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
            return steam;
        }

        internal static void SustainFieldFlurry(GameObject effect)
        {
            foreach (var system in effect.GetComponentsInChildren<ParticleSystem>())
            {
                if (!system.GetComponent<ParticleSystemRenderer>().enabled) continue;
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.loop = true;
                system.Play(false);
            }
        }

        internal static GameObject MakeGlacierSpear(Vector3 start, Vector3 direction, int index, float length,
            Transform existing, bool withTrail, bool first)
        {
            var cat = SorcererCatalogue.Current;
            if (!cat && !existing) return null;
            var root = new GameObject("Glacier ice spear");
            root.transform.SetPositionAndRotation(start, Face(direction));
            if (existing)
            {
                existing.SetParent(root.transform, false);
                var mesh = existing.GetComponent<MeshFilter>().sharedMesh;
                var bounds = mesh.bounds;
                Vector3 axis = CrystalAxis(bounds);
                existing.localRotation = Quaternion.FromToRotation(axis, Vector3.forward);
                existing.localScale = Vector3.one * (length / Vector3.Dot(axis, bounds.size));
                existing.localPosition = -(existing.localRotation * Vector3.Scale(bounds.center, existing.localScale));
            }
            else AddFrostBlade(root.transform, cat, index, Vector3.zero, Vector3.forward, length, .7f);
            if (withTrail) PlayPath("glacierheart.dart.trail", start, direction, parent: root.transform);
            if (first)
            {
                root.transform.localScale *= 1.25f;
                BrightenFrostHexPath(root);
            }
            Signal("glacierheart.spear", root);
            return root;
        }

        internal sealed class FrostTile
        {
            internal GameObject crystal;
            internal Vector3 offset, seat;
            internal float born, yaw;
        }

        internal static FrostTile[] CreateFieldTiles(Vector3 origin, float radius, int count, List<Enemy> bodies)
        {
            var tiles = new FrostTile[count];
            for (int i = 0; i < count; i++)
            {
                float distance = i < 6 ? radius : radius * Mathf.Pow(UnityEngine.Random.value, 1.4f);
                var direction = Quaternion.Euler(0, i < 6 ? i * 60 : UnityEngine.Random.Range(0f, 360f), 0) * Vector3.forward;
                Vector3 offset = direction * distance;
                float gap = Clearance(offset);
                for (int side = -1; side <= 1 && gap < .32f; side += 2)
                {
                    var candidate = offset + Vector3.Cross(Vector3.up, direction) * (.48f * side);
                    candidate = i < 6 ? candidate.normalized * radius : Vector3.ClampMagnitude(candidate, radius);
                    float clearance = Clearance(candidate);
                    if (clearance > gap) { offset = candidate; gap = clearance; }
                }
                tiles[i] = new FrostTile { offset = offset, born = .22f * distance / radius, yaw = UnityEngine.Random.Range(0f, 360f) };
            }
            return tiles;

            float Clearance(Vector3 offset)
            {
                float closest = float.PositiveInfinity;
                foreach (var foe in bodies)
                {
                    var away = foe.Pos - origin - offset;
                    away.y = 0;
                    closest = Mathf.Min(closest, away.magnitude - foe.Radius);
                }
                return closest;
            }
        }

        internal static GameObject MakeFieldCrystal(Vector3 ground, float yaw)
        {
            var cat = SorcererCatalogue.Current;
            if (!cat || !cat.iceFinish || !cat.crustParticle) return null;
            var root = new GameObject("Hoarfrost ice crust");
            root.transform.SetPositionAndRotation(ground, Quaternion.Euler(0, yaw, 0));
            var cluster = new GameObject("crust");
            cluster.transform.SetParent(root.transform, false);
            var ps = cluster.AddComponent<ParticleSystem>();
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = main.playOnAwake = false;
            main.startSpeed = 0f;
            main.startLifetime = float.PositiveInfinity;
            main.startRotation3D = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 3;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = cat.crustParticle;
            renderer.sharedMaterial = cat.iceFinish;
            var bounds = cat.crustParticle.bounds;
            var original = CrystalAxis(bounds);
            float span = Vector3.Dot(original, bounds.size);
            ps.Play(false);
            for (int i = 0; i < 3; i++)
            {
                var axis = Quaternion.Euler(0, i * 120f, 0) * new Vector3(.82f, .57f, 0);
                var pose = Quaternion.FromToRotation(original, axis);
                float scale = (.5f - .07f * i) / span;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = axis * .1f - pose * ((bounds.center - original * span * .5f) * scale),
                    rotation3D = pose.eulerAngles,
                    startSize = scale
                }, 1);
            }
            RecordDetail("hoarfrost.crust/Dungeon Realms ground crystal", renderer);
            AddFrostDetail(cat, root.transform);
            Signal("hoarfrost.crust", root);
            return root;
        }

        internal static void GroundIceBurst(Vector3 point)
        {
            FrostChips(point + Vector3.up * .05f, 2.2f, .5f, 12, "glacierheart.ice");
        }

        internal static void FrostChips(Vector3 point, float reach, float life, int count, string key = "hoarfrost.tick", bool first = false)
        {
            var cat = SorcererCatalogue.Current;
            if (!cat || !cat.crustParticle || !cat.iceFinish) return;
            var root = new GameObject("Broken ice");
            root.transform.position = point;
            var ps = root.AddComponent<ParticleSystem>();
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = main.playOnAwake = false;
            main.startLifetime = life;
            main.startRotation3D = true;
            main.gravityModifier = .65f;
            main.maxParticles = count;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = cat.crustParticle;
            renderer.sharedMaterial = cat.iceFinish;
            float span = Vector3.Dot(CrystalAxis(cat.crustParticle.bounds), cat.crustParticle.bounds.size);
            ps.Play(false);
            for (int i = 0; i < count; i++)
            {
                var direction = Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    velocity = direction * (reach / life) + Vector3.up * (1f + .3f * (i % 3)),
                    rotation3D = Quaternion.FromToRotation(CrystalAxis(cat.crustParticle.bounds), direction).eulerAngles,
                    startSize = (.10f + .04f * (i % 3)) * (first ? 1.25f : 1f) / span
                }, 1);
            }
            RecordDetail(key + "/Dungeon Realms crystal chips", renderer);
            if (first) BrightenFrostHexPath(root);
            Signal(key, root);
            Object.Destroy(root, life);
        }

        static Vector3 CrystalAxis(Bounds bounds)
        {
            var size = bounds.size;
            return size.y >= Mathf.Max(size.x, size.z) ? Vector3.up : size.z > size.x ? Vector3.forward : Vector3.right;
        }

        static Transform AddFrostBlade(Transform parent, SorcererCatalogue cat, int index, Vector3 seat,
            Vector3 direction, float length, float thickness)
        {
            var mesh = cat.iceSpikes[index % cat.iceSpikes.Length];
            var axis = CrystalAxis(mesh.bounds);
            float span = Vector3.Dot(axis, mesh.bounds.size);
            var blade = new GameObject("Dungeon Realms ice blade").transform;
            blade.SetParent(parent, false);
            blade.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            blade.gameObject.AddComponent<MeshRenderer>().sharedMaterial = cat.GlacierFinish;
            blade.localRotation = Quaternion.FromToRotation(axis, direction);
            blade.localScale = (Vector3.one * thickness + axis * (1f - thickness)) * (length / span);
            blade.localPosition = seat - blade.localRotation * Vector3.Scale(mesh.bounds.center - axis * span * .5f, blade.localScale);
            return blade;
        }

        static void FinishFrost(string key, GameObject go, SorcererCatalogue cat, Renderer[] renderers, HashSet<string> played, string skill)
        {
            if (key == "glacierheart.orb")
            {
                var roll = SorcererProps.Boulder(go.transform, cat);
                string layer = key + "/0/" + renderers[0].name;
                played.Add(layer);
                SourceLayer?.Invoke(skill,layer,roll.GetChild(0).GetComponent<Renderer>());
            }
            if (key == "glacierheart.steam") ShedIce(go.transform, cat);
            if (key == "glacierheart.dart") SorcererProps.Icicle(go.transform, cat, 0, Vector3.forward, 1.12f, 1.35f);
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

        static void AddFrostDetail(SorcererCatalogue cat, Transform root)
        {
            Detail(root,cat.fieldIce,Vector3.up*.03f,new Vector2(.92f,.72f),30,true,root.eulerAngles.y,.76f);
        }

        static void FitFrost(string key, ParticleSystem ps, ParticleSystem.MainModule main)
        {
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
        }
    }
}
