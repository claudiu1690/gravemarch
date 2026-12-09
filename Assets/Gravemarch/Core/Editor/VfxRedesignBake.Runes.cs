using Gravemarch.FX;
using UnityEngine;
using UnityEngine.Rendering;
using RuneArt = Gravemarch.FX.RuneWeaponRig.Art;

namespace Gravemarch.CoreEditor
{
    // VFX redesign (2026-12-09)
    public static partial class VfxRedesignBake
    {
        static void BakeRunes()
        {
            var materials = new Material[(int)RuneArt.Count];
            void Set(RuneArt kind, Material material) => materials[(int)kind] = material;

            var ember = Copy("RuneBlade_Ember", "EmberSparks", m =>
            {
                Blend(m, true);
                m.shaderKeywords = global::System.Array.Empty<string>();
            });
            Set(RuneArt.Ember, ember);
            Set(RuneArt.Ash, Copy("RuneBlade_Ash", "Ash", m => Blend(m, false)));
            Set(RuneArt.Mote, Save(new Material(ember), "RuneBlade_Mote"));
            // Iteration 2 (2026-12-09): every sheath gets a soft cross-blade profile (Gradient10 mask) so
            // nothing ends in a hard edge; the flame body is one continuous band (FlameTrail2).
            Set(RuneArt.Flame, Flame("Flame", "FlameTrail2", new Color(.38f, .02f, .01f),
                new Color(.9f, .09f, .03f), new Color(1.45f, .42f, .18f), 1.6f));
            Set(RuneArt.Lick, Flame("FlameLick", "FlameTrail5", new Color(.38f, .02f, .01f),
                new Color(.9f, .09f, .03f), new Color(1.45f, .42f, .18f), 1.2f));
            Set(RuneArt.Pyre, Flame("Pyre", "FlameTrail2", new Color(.38f, .02f, .01f),
                new Color(.9f, .09f, .03f), Ink(0xF4F1E6) * 1.5f, 1.6f));
            Set(RuneArt.Witchfire, Flame("Witchfire", "FlameTrail2", Ink(0x3A1A5E), Ink(0x9A2E4A), Ink(0xE8743A), 1.6f));
            Set(RuneArt.FlameCard, Copy("RuneBlade_FlameCard", "FireReal", m =>
            {
                Blend(m, true);
                m.SetTexture("_MainTex", Texture("Shapes/Fire21"));
                m.DisableKeyword("ALPHAFADE_ON");
                m.EnableKeyword("PREMULTIPLYCOLOR_ON");
                Grade(m, new Color(.38f, .02f, .01f), new Color(.9f, .09f, .03f), new Color(1.45f, .42f, .18f));
            }));

            var pale = AllInOne();
            Blend(pale, true);
            pale.EnableKeyword("PREMULTIPLYCOLOR_ON");
            pale.SetTexture("_MainTex", Texture("Trails/GlowTrail"));
            pale.EnableKeyword("SHAPE1DISTORT_ON");
            pale.SetTexture("_ShapeDistortTex", Texture("Trails/SmokeTrail7"));
            pale.SetFloat("_ShapeDistortAmount", .18f);
            pale.SetFloat("_ShapeDistortXSpeed", .25f);
            pale.SetFloat("_ShapeDistortYSpeed", .04f);
            Grade(pale, Ink(0xC9D3D6), Ink(0xE6EAE6), Ink(0xF4F1E6) * 1.15f);
            Profile(pale, 2.2f);
            pale = Save(pale, "RuneBlade_Pale");
            Set(RuneArt.Pale, pale);
            var cold = new Material(pale);
            Grade(cold, Ink(0x74BFF4), Ink(0xD6ECFA), Ink(0xF4F1E6) * 1.3f);
            Set(RuneArt.PaleCold, Save(cold, "RuneBlade_PaleCold"));
            Set(RuneArt.Mist, Tinted("Mist", "Trails/SmokeTrail9", Ink(0xDDE3E0), true, 1.4f));
            Set(RuneArt.Shadow, Tinted("HexShadow", "Trails/SmokeTrail12", Ink(0x1A0F2B), false, 1.2f));
            var witchlight = AllInOne();
            Blend(witchlight, true);
            witchlight.EnableKeyword("PREMULTIPLYCOLOR_ON");
            witchlight.SetTexture("_MainTex", Texture("Trails/FlameTrail5"));
            witchlight.EnableKeyword("SHAPE1DISTORT_ON");
            witchlight.SetTexture("_ShapeDistortTex", Texture("Trails/SmokeTrail7"));
            witchlight.SetFloat("_ShapeDistortAmount", .30f);
            witchlight.SetFloat("_ShapeDistortXSpeed", .3f);
            Grade(witchlight, Ink(0x4A2A5E), Ink(0x8454CF) * 1.2f, Ink(0xC9B0F5) * 1.4f);
            Profile(witchlight, 1.4f);
            Set(RuneArt.Witchlight, Save(witchlight, "RuneBlade_HexLight"));
            var rime = AllInOne();
            Blend(rime, true);
            rime.EnableKeyword("PREMULTIPLYCOLOR_ON");
            rime.SetTexture("_MainTex", Texture("Trails/EnergyTrail5"));
            Grade(rime, Ink(0x2E6FA8) * 1.2f, Ink(0x74BFF4) * 1.4f, Ink(0xE8F6FF) * 1.6f);
            Profile(rime, 1.3f);
            Set(RuneArt.Rime, Save(rime, "RuneBlade_Rime"));
            Set(RuneArt.Seat, Sprite("RuneBlade_Seat", "Shapes/Glow3", additive: true));
            Set(RuneArt.Vapour, Sprite("RuneBlade_Vapour", "Shapes/Smoke4", additive: true));
            Set(RuneArt.Glint, Sprite("RuneBlade_Glint", "Shapes/Glitter", additive: true));
            Set(RuneArt.Snow, Copy("RuneBlade_Snow", "SnowFlakes", m => Blend(m, false)));

            var skull = AllInOne();
            Blend(skull, false);
            skull.SetTexture("_MainTex", Load<Texture>("Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Greeble_Skull_04.png"));
            Erode(skull);
            skull.EnableKeyword("GLOW_ON");
            // Iteration 2: the souls read through brightness and contrast, never size.
            skull.SetColor("_Color", new Color(1.25f, 1.27f, 1.25f, 1f));
            skull.SetFloat("_Glow", .45f);
            skull.SetColor("_GlowColor", Ink(0xE8EEF0));
            skull.SetFloat("_GlowGlobal", 1.15f);
            Set(RuneArt.Skull, Save(skull, "RuneBlade_Skull"));
            var trail = Copy("RuneBlade_SoulTail", "GhostTrail", m =>
            {
                Blend(m, true);
                m.DisableKeyword("ALPHACUTOFF_ON");
                m.DisableKeyword("COLORRAMP_ON");
            });
            Set(RuneArt.SoulTail, trail);
            Set(RuneArt.VioletTail, Save(new Material(trail), "RuneBlade_VioletTail"));
            var glyph = AllInOne();
            Blend(glyph, true);
            glyph.SetTexture("_MainTex", Load<Texture>(Fx + "Textures/T_Runes.asset"));
            glyph.SetTextureScale("_MainTex", new Vector2(.25f, 1f));
            glyph.SetTextureOffset("_MainTex", new Vector2(.5f, 0));
            Set(RuneArt.Glyph, Save(glyph, "RuneBlade_Glyph"));

            var picture = new Material[materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                var source = materials[i];
                var copy = new Material(source);
                // Preserve the silhouette alpha in the RawImage target. RGB still
                // uses each layer's usual blend, including the dark Hex core.
                copy.SetFloat("_ColorMask", (float)(ColorWriteMask.Red | ColorWriteMask.Green | ColorWriteMask.Blue));
                // Rune window (it7): additive frost vanishes on bright steel, so the window rime is
                // alpha-blended deep ice that tints the steel.
                if (i == (int)RuneArt.Rime)
                {
                    Blend(copy, false);
                    copy.EnableKeyword("PREMULTIPLYCOLOR_ON");
                    Grade(copy, Ink(0x1E4F80), Ink(0x4A9BD8), Ink(0xCFE9FA));
                }
                picture[i] = Save(copy, source.name + "_Picture");
            }

            var ribbon = BakeRibbon();
            var quad = Load<Mesh>(Fx + "Meshes/M_Quad.asset");
            Prefab("rune_weapon", "Rune weapon effects", root =>
            {
                var rig = root.AddComponent<RuneWeaponRig>();
                rig.battleMaterials = materials;
                rig.pictureMaterials = picture;
                rig.sheaths = new MeshFilter[2];
                rig.strips = new MeshRenderer[2];
                rig.seats = new MeshRenderer[2];
                rig.particles = new ParticleSystem[3];
                for (int i = 0; i < 2; i++)
                {
                    rig.strips[i] = MeshLayer(root, "Sheath " + i, ribbon, materials[(int)RuneArt.Pale], out rig.sheaths[i]);
                    rig.strips[i].sortingOrder = i;
                    rig.seats[i] = MeshLayer(root, "Socket glow " + i, quad, materials[(int)RuneArt.Seat], out _);
                    rig.seats[i].sortingOrder = 2;
                }
                for (int i = 0; i < rig.particles.Length; i++)
                {
                    var ps = rig.particles[i] = System(root, "Shed " + i, ember, 50, Fixed(1), Fixed(.03f));
                    ps.GetComponent<ParticleSystemRenderer>().maxParticleSize = .25f;
                    var main = ps.main;
                    main.loop = true;
                    var shape = ps.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.SingleSidedEdge;
                    Trail(ps, trail, .45f, .5f, Ink(0xD9E4E6));
                    var trails = ps.trails;
                    trails.sizeAffectsWidth = true;
                    trails.enabled = false;
                }
                var light = new GameObject("Blood heat");
                light.transform.SetParent(root.transform, false);
                rig.heat = light.AddComponent<Light>();
                rig.heat.type = LightType.Point;
                rig.heat.shadows = LightShadows.None;
                rig.heat.range = 2.2f;
                rig.heat.color = Ink(0xFF8A2A);
                rig.heat.enabled = false;
            });
        }

        // A soft falloff across the strip: v = 0..1 maps through Gradient10 (0 at the edges, 1 on the
        // blade line). Higher power = tighter to the steel.
        static void Profile(Material material, float power)
        {
            material.EnableKeyword("MASK_ON");
            material.SetTexture("_MaskTex", Texture("Greyscale Gradients/Gradient10"));
            material.SetTextureScale("_MaskTex", Vector2.one);
            material.SetFloat("_MaskPow", power);
        }

        static Material Flame(string name, string texture, Color dark, Color mid, Color high, float power)
        {
            return Copy("RuneBlade_" + name, "FireTrail", material =>
            {
                material.shaderKeywords = global::System.Array.Empty<string>();
                Blend(material, true);
                material.EnableKeyword("PREMULTIPLYCOLOR_ON");
                material.EnableKeyword("SHAPE1DISTORT_ON");
                material.EnableKeyword("DISTORT_ON");
                material.SetTexture("_MainTex", Texture("Trails/" + texture));
                material.SetTextureScale("_MainTex", Vector2.one);
                material.SetFloat("_ShapeDistortAmount", .24f);
                material.SetFloat("_ShapeDistortXSpeed", .4f);
                material.SetFloat("_DistortAmount", .24f);
                material.SetFloat("_DistortTexXSpeed", -.63f);
                material.SetFloat("_DistortTexYSpeed", .29f);
                Grade(material, dark, mid, high);
                Profile(material, power);
            });
        }

        static Material Tinted(string name, string image, Color ink, bool additive, float power)
        {
            var material = AllInOne();
            Blend(material, additive);
            material.SetTexture("_MainTex", Texture(image));
            material.SetColor("_Color", ink);
            // Alpha comes from the texture's own brightness (computed before the tint), so a dark tint
            // still shows.
            material.EnableKeyword("PREMULTIPLYCOLOR_ON");
            Profile(material, power);
            return Save(material, "RuneBlade_" + name);
        }

        static MeshRenderer MeshLayer(GameObject root, string name, Mesh mesh, Material material, out MeshFilter filter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.enabled = false;
            return renderer;
        }

        static Mesh BakeRibbon()
        {
            int segments = RuneWeaponRig.Segments;
            var positions = new Vector3[RuneWeaponRig.StripVertices * 2];
            var uv = new Vector2[positions.Length];
            var indices = new int[segments * 12];
            for (int slot = 0; slot < 2; slot++)
                for (int i = 0; i <= segments; i++)
                {
                    int vertex = slot * RuneWeaponRig.StripVertices + i * 2;
                    float t = i / (float)segments;
                    positions[vertex] = new Vector3(t, -.5f, 0);
                    positions[vertex + 1] = new Vector3(t, .5f, 0);
                    uv[vertex] = new Vector2(t, 0);
                    uv[vertex + 1] = new Vector2(t, 1);
                    if (i == segments) continue;
                    int triangle = (slot * segments + i) * 6;
                    indices[triangle] = vertex;
                    indices[triangle + 1] = vertex + 1;
                    indices[triangle + 2] = vertex + 3;
                    indices[triangle + 3] = vertex;
                    indices[triangle + 4] = vertex + 3;
                    indices[triangle + 5] = vertex + 2;
                }
            var mesh = new Mesh { name = "Rune Blade Ribbon", vertices = positions, uv = uv, triangles = indices };
            mesh.RecalculateBounds();
            return Write(mesh, Root + "Meshes/RuneBladeRibbon.asset");
        }
    }
}
