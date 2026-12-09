using System;
using Gravemarch.Core;
using Gravemarch.FX;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GMRunesScreen
{
    // Let the reward screen use the same presentation stage without opening the rune inventory.
    internal sealed class RewardWeaponStage : IDisposable
    {
        readonly SwordView view;
        readonly Camera camera;

        internal RewardWeaponStage(RawImage image)
        {
            view = new SwordView();
            view.Attach(image);
            // UI fix 2 (2026-12-09)
            // Find this stage's camera by its private render target so the Runes tab keeps its framing.
            foreach (var candidate in Camera.allCameras)
                if (candidate.targetTexture == image.texture)
                {
                    camera = candidate;
                    break;
                }
        }

        internal void Show(HeroBody hero, bool staff, DomainRune first, DomainRune second, RuneBladeGlow.Change change, float seconds)
        {
            if (!hero.Held) return;
            // VFX redesign (2026-12-09)
            if (staff) view.ShowStaff(hero, first, second, change, seconds);
            else
            {
                view.Show(hero.Held, hero.rightHand.position);
                view.Set(first, second, change, seconds);
            }
        }

        internal bool Frame(Vector2 baySize, out Rect viewport)
        {
            viewport = default;
            if (!camera) return false;
            var bounds = new Bounds();
            bool foundMesh = false;
            // Use the visible weapon meshes so particle and glow bounds cannot change the zoom.
            foreach (var mesh in camera.transform.parent.GetComponentsInChildren<MeshRenderer>())
            {
                if (!mesh.enabled) continue;
                if (foundMesh) bounds.Encapsulate(mesh.bounds);
                else bounds = mesh.bounds;
                foundMesh = true;
            }
            if (!foundMesh || bounds.size.x <= 0) return false;

            const float weaponWidth = 900;
            const float verticalPadding = 12;
            float unitsPerPixel = Mathf.Max(bounds.size.x / weaponWidth, bounds.size.y / (baySize.y - verticalPadding));
            camera.aspect = baySize.x / baySize.y;
            camera.orthographicSize = .5f * baySize.y * unitsPerPixel;
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, camera.transform.position.z);
            Vector3 min = camera.WorldToViewportPoint(bounds.min);
            Vector3 max = camera.WorldToViewportPoint(bounds.max);
            // The staff image is mirrored, but the mesh has been centred on both axes.
            viewport = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        internal void Draw() => view.Draw();

        public void Dispose() => view.Dispose();
    }
}
