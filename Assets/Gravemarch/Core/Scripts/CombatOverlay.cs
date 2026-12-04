using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Core
{
    // One shared additive material. Single-submesh bodies use a temporary trailing slot.
    // Unity draws surplus slots on the last submesh only, so a multi-submesh skin needs a second draw per submesh.
    [DisallowMultipleComponent]
    public sealed class CombatOverlay : MonoBehaviour
    {
        SkinnedMeshRenderer body, multi;
        Material[] previous, appended;
        int offset;
        static MaterialPropertyBlock block;
        static readonly int Map = Shader.PropertyToID("_CombatMap"), Tint = Shader.PropertyToID("_CombatColor");
        static readonly int Rim = Shader.PropertyToID("_CombatRim");

        internal static CombatOverlay For(SkinnedMeshRenderer renderer) =>
            renderer.TryGetComponent<CombatOverlay>(out var overlay) ? overlay : renderer.gameObject.AddComponent<CombatOverlay>();

        internal void Begin(SkinnedMeshRenderer renderer, Material[] visible)
        {
            body = renderer;
            int count = body.sharedMesh.subMeshCount;
            if (count == 1)
            {
                previous = visible;
                offset = visible.Length;
                if (appended == null || appended.Length != offset + 1) appended = new Material[offset + 1];
                Array.Copy(visible, appended, offset);
                appended[offset] = Library.I.combatOverlay;
                body.sharedMaterials = appended;
                return;
            }

            if (!multi)
            {
                var go = new GameObject("Combat overlay") { layer = body.gameObject.layer };
                go.transform.SetParent(body.transform, false);
                multi = go.AddComponent<SkinnedMeshRenderer>();
                multi.sharedMesh = body.sharedMesh;
                multi.bones = body.bones;
                multi.rootBone = body.rootBone;
                multi.localBounds = body.localBounds;
                multi.quality = body.quality;
                multi.shadowCastingMode = ShadowCastingMode.Off;
                multi.receiveShadows = false;
                var layers = new Material[count];
                Array.Fill(layers, Library.I.combatOverlay);
                multi.sharedMaterials = layers;
            }
            multi.gameObject.layer = body.gameObject.layer;
            for (int i = 0; i < body.sharedMesh.blendShapeCount; ++i)
                multi.SetBlendShapeWeight(i, body.GetBlendShapeWeight(i));
            multi.gameObject.SetActive(true);
            multi.enabled = body.enabled;
        }

        internal void Paint(int submesh, Texture map, Color color, float rim = 0f)
        {
            block ??= new MaterialPropertyBlock();
            block.SetTexture(Map, map ? map : Texture2D.whiteTexture);
            // The state materials store HDR emission. Preserve its linear intensity, including values above one.
            block.SetVector(Tint, color);
            block.SetFloat(Rim, rim);
            if (previous != null) body.SetPropertyBlock(block, offset);
            else multi.SetPropertyBlock(block, submesh);
        }

        internal void SetVisible(bool visible)
        {
            if (multi) multi.enabled = visible;
        }

        internal void Stop()
        {
            if (previous != null)
            {
                body.SetPropertyBlock(null, offset);
                body.sharedMaterials = previous;
                previous = null;
            }
            if (multi && multi.gameObject.activeSelf)
            {
                for (int k = 0; k < multi.sharedMesh.subMeshCount; ++k) multi.SetPropertyBlock(null, k);
                multi.gameObject.SetActive(false);
            }
        }
    }
}
