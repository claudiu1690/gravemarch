using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Core
{
    internal static partial class SorcererFx
    {
        static void AddBoneDetail(string key, SorcererCatalogue cat, Transform root, float life)
        {
            Play("charnelskull.fragments",root.position,Vector3.up,.32f);
            Detail(root,cat.skullDebris,Vector3.zero,Vector2.one*(key=="charnelskull.bounce"?.7f:1.05f),Mathf.Min(.24f,life),rotation:39);
        }

        static void FinishBone(string key, GameObject go, SorcererCatalogue cat)
        {
            if (key == "charnelskull.skull") SorcererProps.Skull(go.transform, cat);
        }

        internal static void PlayBoneBase(string key, Vector3 at, Vector3 aim, float lifetime)
        {
            var effect = Play(key, at, aim, lifetime);
            if (!effect) return;
            // The Sigil carriers mix textured dust and cracks with textureless clod meshes.
            // The impact already has textured Synty debris and ivory bone geometry.
            foreach (var layer in effect.GetComponentsInChildren<ParticleSystemRenderer>())
                if (!SorcererCatalogue.Atlas(layer.sharedMaterial))
                {
                    layer.enabled = false;
                    var system = layer.GetComponent<ParticleSystem>();
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
        }

        internal static void SetSkullBiteLight(GameObject skull, float brightness)
        {
            var tint = new MaterialPropertyBlock();
            foreach (var renderer in skull.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name != "Corpse-light") continue;
                var material = renderer.sharedMaterial;
                tint.Clear();
                foreach (string key in PathColorProperties)
                {
                    if (!material.HasColor(key)) continue;
                    var value = material.GetColor(key);
                    var light = value * brightness;
                    light.a = value.a;
                    tint.SetColor(key, light);
                }
                renderer.SetPropertyBlock(tint);
            }
        }

        internal static GameObject PlayTwinSkull(Vector3 at, Vector3 facing, bool first)
        {
            var catalogue = SorcererCatalogue.Current;
            var skull = PlayPath("charnelskull.b.skull", at, facing, multiplier: SorcererProps.SkullWidth);
            if (!skull || !catalogue) return skull;
            var shell = skull.GetComponentInChildren<MeshFilter>();
            var surface = shell.GetComponent<MeshRenderer>();
            var materials = new Material[shell.sharedMesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = catalogue.boneFinish;
            surface.sharedMaterials = materials;
            surface.renderingLayerMask |= BodyLight.BodiesLayer;
            surface.enabled = true;
            foreach (Transform seat in skull.transform)
            {
                if (!seat.name.StartsWith("Eye seat", System.StringComparison.Ordinal)) continue;
                AddDot(seat, "Socket shadow", catalogue.socket, new Vector3(.144f, .089f, .036f),
                    Vector3.zero);
                AddDot(seat, "Corpse-light", catalogue.eye, Vector3.one * .043f, Vector3.forward * .020f);
            }
            return skull;

            void AddDot(Transform seat, string label, Material material, Vector3 metres, Vector3 offset)
            {
                var dot = new GameObject(label).transform;
                dot.SetParent(seat, false);
                var mesh = catalogue.socketMesh;
                var size = mesh.bounds.size;
                dot.localScale = new Vector3(metres.x / size.x, metres.y / size.y, metres.z / size.z);
                dot.localPosition = offset - Vector3.Scale(mesh.bounds.center, dot.localScale);
                dot.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = dot.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.renderingLayerMask |= BodyLight.BodiesLayer;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }
}
