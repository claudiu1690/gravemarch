using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class HeroBody
    {
        readonly List<SkinnedMeshRenderer> knightParts = new();
        static readonly string[] KnightColourInputs = { "_ColorMap", "_MetallicMap", "_SmoothnessMap", "_EmissionMap" };
        GameObject knightSword;
        KnightLooks.Set knightLook;
        bool knightClosedHelm;
        internal string KnightLookName => knightLook?.name;

        internal bool ApplyKnightLook(KnightLooks catalogue, KnightLooks.Set set)
        {
            if (knightSword && knightLook == set) return true;
            if (!rightHand || !set.preset || !set.sword || !set.sword.GetComponentInChildren<MeshFilter>(true)) return false;

            var next = Instantiate(set.sword, rightHand, false);
            next.name = "Sword";
            var mount = next.transform;
            mount.localRotation = catalogue.handRotation * set.swordRotation;
            float sourceLength = HeldBounds(next).size.y * mount.lossyScale.y;
            if (sourceLength <= .05f)
            {
                next.SetActive(false);
                Kill(next);
                return false;
            }
            mount.localScale *= KnightLooks.HeldLength / sourceLength;
            mount.position = rightHand.TransformPoint(set.rightPalm) - mount.TransformVector(Vector3.up * set.rightGripY);
            foreach (var collider in next.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                Kill(collider);
            }

            if (sword)
            {
                sword.SetActive(false);
                Kill(sword);
            }
            ClearKnightParts();
            foreach (var slot in new List<Look>(looks.Keys)) ClearGear(slot);
            foreach (var slot in new List<Slot>(equipped.Keys)) Unequip(slot);

            sword = knightSword = next;
            knightLook = set;
            // Both the approved look and the fallback use the greatsword stance.
            weaponId = "sword_G";
            var colours = new MaterialPropertyBlock();
            foreach (var input in KnightColourInputs)
            {
                if (!set.preset.HasProperty(input)) continue;
                var map = set.preset.GetTexture(input);
                if (map) colours.SetTexture(input, map);
            }

            knightClosedHelm = false;
            foreach (var part in set.parts)
            {
                if (!part.prefab) continue;
                var renderer = Bind(part.prefab, null);
                if (!renderer) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (!materials[i] || materials[i].shader != set.preset.shader)
                        materials[i] = set.preset; // Modular FBXs can import with Unity's default material.
                renderer.sharedMaterials = materials;
                if (part.colourMapOverride) colours.SetTexture("_ColorMap", part.colourMapOverride);
                renderer.SetPropertyBlock(colours);
                if (part.colourMapOverride) colours.SetTexture("_ColorMap", set.knightMap);
                knightParts.Add(renderer);
                if (set.closedHelm && Code(part.prefab.name) == "AHED") knightClosedHelm = true;
            }
            RefreshVisibility();
            ApplyShape();
            SetLayer(gameObject.layer);
            ApplyKnightSeat();
            return true;
        }

        void ApplyKnightSeat()
        {
            if (!TryGetComponent<TwoHandGrip>(out var grip)) grip = gameObject.AddComponent<TwoHandGrip>();
            var mount = sword.transform;
            grip.Set(mount, rightHand, leftHand, animator);
            var seat = Vector3.up * knightLook.rightGripY;
            float separation = mount.TransformVector(Vector3.up * (knightLook.rightGripY - knightLook.leftGripY)).magnitude;
            grip.SetSeat(seat, knightLook.leftPalm, separation);
        }

        void ClearKnightParts()
        {
            foreach (var part in knightParts)
            {
                if (!part) continue;
                part.enabled = false;
                Kill(part.gameObject);
            }
            knightParts.Clear();
            // B3: a setup look's attachment goes with its parts; the next dress marks its own look.
            ClearSetupProps();
            WornSetupLook = null;
        }

        void OnDestroy() => ClearKnightParts();
    }
}
