using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class HeroBody
    {
        readonly List<SkinnedMeshRenderer> knightParts = new();
        readonly List<(Material mat, Texture2D finish)> knightFinishes = new();
        readonly List<Object> knightSwordFinishes = new();
        GameObject knightSword;
        KnightLooks.Set knightLook;
        bool knightClosedHelm;

        internal bool ApplyKnightLook(KnightLooks catalogue, KnightLooks.Set set)
        {
            if (knightSword && knightLook == set) return true;
            if (!rightHand || !set.sword || !set.sword.GetComponentInChildren<MeshFilter>(true)) return false;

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
            FinishKnightSword(next, set);

            Material knight = null, sorcerer = null;
            knightClosedHelm = false;
            foreach (var part in set.parts)
            {
                var map = part.sorcerer ? set.sorcererMap : set.knightMap;
                if (!part.prefab || !map) continue;
                var mat = part.sorcerer ? sorcerer ??= KnightArmour(map, set) : knight ??= KnightArmour(map, set);
                var renderer = Bind(part.prefab, mat);
                if (!renderer) continue;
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

        Material KnightArmour(Texture2D source, KnightLooks.Set set)
        {
            var finish = GearLooks.FixedFinish(source, set.palette);
            var mat = new Material(Library.I.heroMaterial) { name = set.name + " armour" };
            Recolour(mat, finish);
            knightFinishes.Add((mat, finish));
            return mat;
        }

        void FinishKnightSword(GameObject weapon, KnightLooks.Set set)
        {
            var copies = new Dictionary<Material, Material>();
            foreach (var renderer in weapon.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (!source) continue;
                    if (!copies.TryGetValue(source, out var copy))
                    {
                        copy = new Material(source) { name = set.name + " sword" };
                        copies.Add(source, copy);
                        knightSwordFinishes.Add(copy);
                        const string albedo = "_Albedo_Map"; // The three Synty weapon packs' shader property.
                        if (copy.HasProperty(albedo) && copy.GetTexture(albedo) is Texture2D texture)
                        {
                            var finish = KnightSwordMap(texture, set);
                            copy.SetTexture(albedo, finish);
                            knightSwordFinishes.Add(finish);
                        }
                        if (copy.HasProperty("_Emission_Color")) copy.SetColor("_Emission_Color", Color.black);
                        if (copy.HasProperty("_EmissionColor")) copy.SetColor("_EmissionColor", Color.black);
                    }
                    materials[i] = copy;
                }
                renderer.sharedMaterials = materials;
            }
        }

        static Texture2D KnightSwordMap(Texture2D source, KnightLooks.Set set)
        {
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Texture2D result = null;
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, source.mipmapCount > 1)
                {
                    name = set.name + " sword finish", filterMode = source.filterMode, wrapMode = source.wrapMode,
                    anisoLevel = source.anisoLevel
                };
                result.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                var colours = result.GetPixels32();
                for (int i = 0; i < colours.Length; ++i)
                {
                    Color pixel = colours[i];
                    Color.RGBToHSV(pixel, out float hue, out float saturation, out _);
                    var tint = hue >= .045f && hue <= .17f && saturation > .26f ? set.swordTrim : set.bladeTint;
                    Color shade = tint * pixel.grayscale;
                    shade.a = pixel.a;
                    colours[i] = shade;
                }
                result.SetPixels32(colours);
                result.Apply(true, true);
                return result;
            }
            catch
            {
                if (result) Kill(result);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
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
            foreach (var (mat, finish) in knightFinishes)
            {
                if (mat.GetTexture("_BaseMap") is Texture2D texture && texture != finish) Kill(texture);
                Kill(mat);
                Kill(finish);
            }
            knightFinishes.Clear();
            foreach (var resource in knightSwordFinishes) Kill(resource);
            knightSwordFinishes.Clear();
        }

        void OnDestroy() => ClearKnightParts();
    }
}
