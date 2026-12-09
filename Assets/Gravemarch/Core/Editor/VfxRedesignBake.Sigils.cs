using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Beat = Gravemarch.FX.VfxRedesignSequence.Beat;
using Motion = Gravemarch.FX.VfxRedesignSequence.Motion;
using Range = UnityEngine.Vector2;

namespace Gravemarch.CoreEditor
{
    // VFX redesign (2026-12-09)
    public static partial class VfxRedesignBake
    {
        // Iteration 2 (2026-12-09): materials authored fresh on the AllIn1Vfx shader so no pack colour
        // ramp (the teal tornado) or flat fill survives; alpha always comes from a texture.
        static Material Fresh(string name, string image, bool additive, Color tint, float alpha = 1f)
        {
            var material = AllInOne();
            Blend(material, additive);
            material.EnableKeyword("PREMULTIPLYCOLOR_ON");
            material.SetTexture("_MainTex", Texture(image));
            material.SetColor("_Color", tint);
            material.SetFloat("_Alpha", alpha);
            return Save(material, name);
        }

        static Material SyntyCopy(Material source, string name, Color tint)
        {
            // A copy keeps the Synty shader and texture; only the tint is cooled so bone reads pale.
            var copy = new Material(source);
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", tint);
            if (copy.HasProperty("_Color")) copy.SetColor("_Color", tint);
            copy.enableInstancing = true;
            return Save(copy, name);
        }

        static void BakeBone()
        {
            var bones = new[] { "SM_Prop_Bone_01", "SM_Prop_Bone_02", "SM_Prop_Bone_03", "SM_Env_Bones_Ribs_01" }
                .Select(FortressMesh).ToArray();
            var skulls = new[] { "SM_Prop_Skull_01", "SM_Prop_Skull_02", "SM_Env_Bones_Skull_01" }
                .Select(FortressMesh).ToArray();
            var bone = SyntyCopy(FortressMaterial("SM_Prop_Bone_01"), "BoneStorm_Bone", new Color(1.0f, 1.25f, 1.75f, 1f));
            var skull = SyntyCopy(FortressMaterial("SM_Prop_Skull_01"), "BoneStorm_Skull", new Color(1.0f, 1.2f, 1.6f, 1f));
            var chip = Load<Mesh>(Fx + "Meshes/M_BoneChip.asset");
            var chips = new[] { Normalize(chip, "BoneChip", Quaternion.identity, false),
                Normalize(Load<Mesh>(Fx + "Meshes/M_Shard.asset"), "Shard", Quaternion.identity, false) };
            var ivory = Load<Material>(Fx + "Materials/RegentBone_SpikeIvory.mat");
            var crack = Stain("BoneStorm_Crack", "Shapes/GroundCrack10", 0xA09888, 0x5A544A, 0x2A2620, .35f, .2f);
            var scour = Stain("BoneStorm_Scour", "Shapes/Smoke7", 0xE8E4DC, 0xC8C0B0, 0xA89E8C, .9f, .6f);
            var funnel = Normalize(Load<Mesh>(Art + "Meshes/Tornado1.mesh"), "TornadoUpright",
                Quaternion.Euler(-90, 0, 0), true);
            var gale = Fresh("BoneStorm_Gale", "Trails/SmokeTrail7", false, Ink(0xE4DED0));
            gale.EnableKeyword("TEXTURESCROLL_ON");
            gale.SetFloat("_TextureScrollXSpeed", .9f);
            gale.SetFloat("_TextureScrollYSpeed", 0f);
            gale.SetTextureScale("_MainTex", new Vector2(2f, 1f));
            var dust = Fresh("BoneStorm_Dust", "Shapes/Smoke17_1", false, Color.white);
            Erode(dust);
            var grit = Copy("BoneStorm_Grit", "RandomBrokenPieces", m => m.DisableKeyword("GLOW_ON"));
            var streak = Copy("BoneStorm_Streak", "GhostTrail2", m =>
            {
                Blend(m, true);
                m.DisableKeyword("COLORRAMP_ON");
                m.DisableKeyword("ALPHACUTOFF_ON");
            });

            Sequence("lord_bone", 2.6f, Layers);
            IEnumerable<Beat> Layers(GameObject root)
            {
                yield return Decal(root, "crack", crack, 0, 2.6f, .05f, 1.9f, .4f, .85f, 2.6f);
                yield return Decal(root, "scour", scour, .1f, 9.4f, 1.2f, 1.1f, .6f, .45f, 2f);
                var eruption = System(root, "eruption", bone, 40, new Range(.7f, .9f), new Range(.25f, .5f));
                Meshes(eruption, bones);
                Drag(eruption, 1.6f, 0);
                Spin(eruption, 360, 900);
                Size(eruption, Curve(K(0, 0), K(.06f, 1), K(.81f, 1), K(1, 0)));
                yield return At(eruption, 40, 0, Motion.Ballistic, new Range(.6f, 1.6f), default, new Range(1, 2), new Range(5, 8));
                yield return Funnel("eye", 0, 2, 1.3f, 1.3f, 3.4f, .30f, 500);
                yield return Dust("eye_dust", 0, 16, 1.4f, .2f, new Range(1.0f, 1.6f), new Range(.7f, 1f), 1.8f, 0, .32f);

                float[] delays = { .10f, .45f, .80f, 1.15f }, starts = { 1.2f, 3, 5, 7 };
                float[] spins = { 3.6f, -2.6f, 2, -1.6f }, lives = { 1.9f, 1.55f, 1.2f, .9f };
                float[] opacity = { .34f, .31f, .28f, .26f };
                for (int i = 0; i < 4; i++)
                {
                    float delay = delays[i], radius = 3 + i * 2;
                    var fragments = Orbit("bones", bones, bone, 32 + 12 * i, new Range(.26f, .55f),
                        new Range(.3f, 2.4f), 500, 1100, 1f, 1f);
                    Trail(fragments.system, streak, .16f, .07f, Ink(0xE9E4D4));
                    yield return fragments;
                    yield return Orbit("skulls", skulls, skull, 4 + 2 * i, new Range(.30f, .38f),
                        new Range(.8f, 2), 200, 400, 1f, 1f);
                    yield return Orbit("splinters", chips, ivory, 50 + 20 * i, new Range(.06f, .14f),
                        new Range(0, 2.6f), 500, 1100, .8f, 1.2f);
                    yield return Funnel("gale_" + i, delay, lives[i], starts[i], radius, 2.8f, opacity[i], Mathf.Sign(spins[i]) * 300);
                    // The storm's body: dust whipped round with the bones, so the ring reads from the battle camera.
                    var wall = System(root, "wall_" + i, dust, 22 + 8 * i, new Range(lives[i] * .8f, lives[i]), new Range(1.4f, 2.3f));
                    Sheet(wall);
                    ErosionStream(wall, .75f);
                    Size(wall, Curve(K(0, .6f), K(.3f, 1f), K(1, 1.3f)));
                    float dense = i == 0 ? .22f : .42f;
                    Colour(wall, Ink(0xD9D2C2), Ink(0x9A917F), A(0, 0), A(.15f, dense), A(.6f, dense * .7f), A(1, 0));
                    var swirl = At(wall, 22 + 8 * i, delay, Motion.Orbit, Fixed(starts[i]), new Range(.4f, 1.6f));
                    swirl.endRadius = radius;
                    swirl.spin = spins[i] * .8f;
                    yield return swirl;
                    yield return Dust("slam_" + i, delay + .25f, 24 + 8 * i, radius, .3f,
                        new Range(1.2f, 2.0f), new Range(.6f, .9f), 2f, .6f, .55f);
                    var flakes = System(root, "grit_" + i, grit, 30 + 10 * i, new Range(.5f, .8f), new Range(.04f, .08f));
                    Drag(flakes, 2, 0);
                    Colour(flakes, Ink(0xE0D9C6), Ink(0xD8D0BA), A(0, .9f), A(.65f, .8f), A(1, 0));
                    yield return At(flakes, 30 + 10 * i, delay + .25f, Motion.Ballistic, Fixed(radius),
                        Fixed(.3f), new Range(1, 3), new Range(2, 4));

                    Beat Orbit(string name, Mesh[] mesh, Material material, int count, Range size, Range height,
                        float minSpin, float maxSpin, float lifeFactor, float spinFactor)
                    {
                        float life = lives[i] * lifeFactor;
                        var ps = System(root, name + "_" + i, material, count, new Range(life, life + .15f), size);
                        Meshes(ps, mesh);
                        Spin(ps, minSpin, maxSpin);
                        Size(ps, Curve(K(0, 1), K(1 - .2f / life, 1), K(1, 0)));
                        var beat = At(ps, count, delay, Motion.Orbit, Fixed(starts[i]), height);
                        beat.endRadius = radius;
                        beat.spin = spins[i] * spinFactor;
                        return beat;
                    }
                }
                var clatter = System(root, "clatter", ivory, 40, Fixed(.5f), new Range(.06f, .14f));
                Meshes(clatter, chips[0]);
                Drag(clatter, 2.5f, 0);
                var collision = clatter.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.collidesWith = Gravemarch.Core.Horde.GroundMask;
                collision.quality = ParticleSystemCollisionQuality.Low;
                collision.bounce = .30f;
                collision.dampen = .45f;
                Size(clatter, Curve(K(0, 1), K(.75f, 1), K(1, 0)));
                yield return At(clatter, 40, 1.9f, Motion.Ballistic, new Range(0, 9), new Range(1.2f, 2.2f), default, Fixed(-1f));

                Beat Dust(string name, float delay, int count, float radius, float height, Range size, Range life,
                    float speed, float lift, float alpha)
                {
                    var ps = System(root, name, dust, count, life, size);
                    Drag(ps, 0, 1.5f);
                    Sheet(ps);
                    ErosionStream(ps, .7f);
                    Size(ps, Curve(K(0, 1), K(1, 1.5f)));
                    Colour(ps, Ink(0xCFC8B6), Ink(0x8A826F), A(0, alpha), A(.30f, alpha * .75f), A(1, 0));
                    return At(ps, count, delay, Motion.Ballistic, Fixed(radius), Fixed(height), Fixed(speed), Fixed(lift));
                }

                Beat Funnel(string name, float delay, float life, float start, float radius, float height, float alpha, float spin)
                {
                    var ps = System(root, name, gale, 1, Fixed(life), Fixed(1));
                    Meshes(ps, funnel);
                    var expand = Curve(K(0, start / radius), K(.25f / life, 1), K(1, 1));
                    SizeAxes(ps, new Vector3(radius, height, radius), expand, One(), expand);
                    Colour(ps, Color.white, Color.white, A(0, 0), A(.1f / life, alpha),
                        A(1 - .35f / life, alpha), A(1, 0));
                    var rotate = ps.rotationOverLifetime;
                    rotate.enabled = rotate.separateAxes = true;
                    rotate.y = spin * Mathf.Deg2Rad;
                    var beat = At(ps, 1, delay);
                    beat.yaw = true;
                    return beat;
                }
            }
        }

        static void BakeBlood()
        {
            // Deep blood red only: no wine, no pink.
            var shadow = Ink(0x2A0404); var body = Ink(0x6E0A0A); var highlight = Ink(0xA01414);
            var pool = Stain("RedTide_Pool", "Shapes/Splash26", 0xB03030, 0x6A0A0A, 0x380404, .45f, .3f);
            var drops = Stain("RedTide_Splats", "Shapes/Splash5", 0xB03030, 0x6A0A0A, 0x380404, .35f, .2f);
            var drops2 = Stain("RedTide_Splats2", "Shapes/Splash20", 0xB03030, 0x6A0A0A, 0x380404, .35f, .2f);
            var spout = Fresh("RedTide_Spout", "Shapes/Splash7", false, Color.white);
            Erode(spout);
            var spoutCore = Fresh("RedTide_SpoutCore", "Shapes/Splash5", false, Color.white);
            Erode(spoutCore);
            var spray = Fresh("RedTide_Drops", "Shapes/Splash7", false, Color.white);
            var drop = Fresh("RedTide_Return", "Shapes/Drop", false, Color.white);
            var mist = Fresh("RedTide_Mist", "Shapes/Smoke13", false, Color.white);
            Erode(mist);

            Sequence("lord_blood", 3.0f, Layers);
            IEnumerable<Beat> Layers(GameObject root)
            {
                yield return Decal(root, "well", pool, 0, 3.0f, .08f, 1.6f, .6f, .9f, 2.2f);
                // rt2: the flood stain rolls out from the well to the 7 m edge under the geysers.
                yield return Decal(root, "flood", pool, .06f, 7.2f, .32f, 1.3f, .8f, 1f, 2.4f);

                // rt3: the tide fills the whole 7 m disc with low, churning blood haze (like the frost fog).
                var sea = System(root, "sea", mist, 110, new Range(.9f, 1.2f), new Range(1.8f, 2.9f));
                Sheet(sea);
                ErosionStream(sea, .70f);
                Size(sea, Curve(K(0, .5f), K(.3f, 1f), K(1, 1.25f)));
                Colour(sea, Ink(0x7A0A0A), Ink(0x2A0303), A(0, 0), A(.12f, .85f), A(.6f, .7f), A(1, 0));
                yield return At(sea, 110, .06f, Motion.Static, new Range(.4f, 6.9f), new Range(.05f, .35f));
                // rt1 (2026-12-09): three rings of tall geysers roll the tide out to the 7 m edge.
                yield return Jets("geysers", spout, true, 1.3f, 4.2f, highlight, 12, 2.4f, 0f);
                yield return Jets("geysers_core", spoutCore, false, .6f, 3.2f, highlight, 12, 2.4f, 0f);
                yield return Jets("geysers_mid", spout, true, 1.2f, 3.4f, body, 16, 4.6f, .07f);
                yield return Jets("geysers_rim", spout, true, 1.1f, 2.6f, body, 20, 6.6f, .14f);

                // Each geyser is a column of thrown blood, not one sprite.
                var column = System(root, "columns", drop, 240, new Range(.50f, .75f), new Range(.04f, .08f));
                Stretch(column, 3f);
                Drag(column, 2.2f, 0);
                Colour(column, highlight, body, A(0, 1f), A(.8f, .9f), A(1, 0));
                var rise = At(column, 240, .02f, Motion.Ballistic, Fixed(2.4f), new Range(.1f, .5f),
                    new Range(.2f, 1.2f), new Range(6f, 8.5f));
                rise.spread = .12f;
                yield return rise;

                var thrown = System(root, "spray", spray, 300, new Range(.40f, .60f), new Range(.04f, .09f));
                Sheet(thrown);
                Stretch(thrown, 1.8f);
                Drag(thrown, 3f, 3.2f);
                Colour(thrown, Ink(0x4A0606), shadow, A(0, .8f), A(.85f, .6f), A(1, 0));
                yield return At(thrown, 300, .15f, Motion.Ballistic, Fixed(2.4f), new Range(1.2f, 2.6f),
                    new Range(13, 22), new Range(1, 3));

                var haze = System(root, "mist", mist, 26, new Range(.8f, 1.1f), new Range(1.2f, 2.0f));
                Sheet(haze);
                ErosionStream(haze, .7f);
                Drag(haze, 0, 2f);
                Size(haze, Curve(K(0, .6f), K(1, 1.4f)));
                Colour(haze, Ink(0x5A0808), Ink(0x240303), A(0, .55f), A(.4f, .4f), A(1, 0));
                yield return At(haze, 26, .14f, Motion.Ballistic, new Range(1.5f, 3f), new Range(.4f, 1.4f),
                    new Range(3f, 5f), new Range(.2f, .6f));

                // The tide itself: a low wall of blood haze thrown out to the 7 m edge.
                var tide = System(root, "tide", mist, 90, new Range(.8f, 1.1f), new Range(1.6f, 2.6f));
                Sheet(tide);
                ErosionStream(tide, .72f);
                Size(tide, Curve(K(0, .7f), K(1, 1.5f)));
                Colour(tide, Ink(0x8E1010), Ink(0x3A0505), A(0, .9f), A(.45f, .75f), A(1, 0));
                var wave = At(tide, 90, .05f, Motion.Front, Fixed(1.6f), new Range(.2f, .8f));
                wave.endRadius = 6.8f;
                yield return wave;

                for (int i = 0; i < 2; i++)
                {
                    var splat = Decal(root, "splats_" + i, i == 0 ? drops : drops2, .28f + i * .02f,
                        i == 0 ? 1.1f : .8f, .05f, 1.8f, .6f, .85f, .3f, 16);
                    splat.spread = .22f;
                    splat.splashSizeVariation = .35f;
                    splat.inner = 3.0f;
                    splat.outer = 6.9f;
                    yield return splat;
                }

                Beat Jets(string name, Material material, bool sheet, float width, float height, Color tint,
                    int count, float radius, float delay)
                {
                    var ps = System(root, name, material, count, Fixed(.80f), Fixed(1));
                    var r = ps.GetComponent<ParticleSystemRenderer>();
                    r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                    if (sheet) Sheet(ps);
                    ErosionStream(ps, .68f);
                    SizeAxes(ps, new Vector3(width, height, 1), One(),
                        Curve(K(0, .02f), K(.28f, 1), K(.48f, 1), K(1, 0)), One());
                    Colour(ps, tint, shadow, A(0, .7f), A(.2f, 1f), A(.70f, .9f), A(1, 0));
                    var beat = At(ps, count, delay, Motion.Spout, annulus: new Range(radius - .5f, radius + .5f), height: Fixed(.03f));
                    beat.even = true;
                    return beat;
                }
            }

            Sequence("blood_return", 1.5f, root =>
            {
                var ps = System(root, "return", drop, 28, Fixed(.82f), Fixed(.09f));
                Stretch(ps, 3.2f);
                Colour(ps, highlight, body, A(0, .9f), A(.8f, .9f), A(1, 0));
                var inward = At(ps, 28, .20f, Motion.Inward, new Range(3, 6), new Range(.8f, 1.4f), Fixed(9));
                inward.spread = .5f;
                return new[] { inward };
            });
        }

        static ParticleSystemRenderer Layer(string prefabPath, string name)
        {
            var layer = Load<GameObject>(prefabPath).GetComponentsInChildren<ParticleSystemRenderer>(true)
                .FirstOrDefault(r => r.name == name);
            return layer ? layer : throw new InvalidOperationException("VFX redesign layer missing: " + name + " in " + prefabPath);
        }

        static void BakeHex()
        {
            const string spell = Art + "Demo/Prefabs/Magic Explosive Spell.prefab";
            const string fire = Art + "Demo/Prefabs/Blue Fire.prefab";
            var violet = Ink(0x8454CF);
            var drawLines = Copy("Verdict_DrawLines", "AbosrbMagicChargeUpLines", m => Blend(m, true));
            var drawPieces = Copy("Verdict_DrawPieces", "AbsorbMagicPieces", m => Blend(m, true));
            var drawStreaks = Copy("Verdict_DrawStreaks", "AbsorbMagicStreaks", m => Blend(m, true));
            // The dome: a murky dark shell (swirled noise, alpha from the texture) with a violet rim light.
            var domeBody = Fresh("Verdict_Dark", "Noise/Noise10", false, Ink(0x0E0716));
            domeBody.EnableKeyword("TEXTURESCROLL_ON");
            domeBody.SetFloat("_TextureScrollXSpeed", .25f);
            domeBody.SetFloat("_TextureScrollYSpeed", -.15f);
            domeBody.SetTextureScale("_MainTex", new Vector2(3f, 2f));
            domeBody.EnableKeyword("RIM_ON");
            domeBody.SetColor("_RimColor", Ink(0x6A40B0) * .9f);
            domeBody.SetFloat("_RimBias", 0f);
            domeBody.SetFloat("_RimScale", 1f);
            domeBody.SetFloat("_RimPower", 5f);
            domeBody.SetFloat("_RimIntensity", 1f);
            domeBody.SetFloat("_RimAddAmount", 1f);
            domeBody.SetFloat("_CullingOption", (float)UnityEngine.Rendering.CullMode.Back);
            var gloom = Fresh("Verdict_Gloom", "Shapes/Smoke17_1", false, Color.white);
            Erode(gloom);
            var ground = GroundMaterial("Verdict_Ground", "Shapes/Magic13", 0x020103, 0x0A0612, 0x24143E, .7f, .35f);
            var shade = Stain("Verdict_Shade", "Shapes/Smoke7", 0x8A8098, 0x55486A, 0x2E2440, .9f, .5f);
            var dome = Normalize(Load<Mesh>(Art + "Meshes/SemiSphere.mesh"), "VerdictDome", Quaternion.identity, true);

            Layer(spell, "AbosrbMagicChargeUpLines");
            Layer(spell, "AbosrbMagicPieces");

            Sequence("lord_hex", 2.2f, Layers);
            IEnumerable<Beat> Layers(GameObject root)
            {
                yield return Pull("AbosrbMagicChargeUpLines", drawLines, 20, .09f, 2f);
                yield return Pull("AbosrbMagicPieces", drawPieces, 26, .08f, 1.4f);
                yield return Pull("streaks", drawStreaks, 12, .07f, 3f);

                var ps = System(root, "dome", domeBody, 1, Fixed(1.1f), Fixed(1));
                Meshes(ps, dome);
                var grow = Curve(K(0, .125f), K(.25f / 1.1f, 1), K(1, 1));
                SizeAxes(ps, new Vector3(8, 3.6f, 8), grow, grow, grow);
                Colour(ps, Color.white, Color.white, A(0, .5f), A(.22f, .9f), A(.6f, .75f), A(1, 0));
                yield return At(ps, 1, .15f);

                yield return Decal(root, "shade", shade, .15f, 9.6f, .25f, 1.1f, .6f, .9f, 1);
                yield return Decal(root, "ground", ground, .15f, 8.2f, .25f, .6f, .5f, .4f, 1);

                // The dome's edge lands as a low wall of dark smoke at 8 m, then thins inward.
                var edge = System(root, "edge", gloom, 56, new Range(1.0f, 1.4f), new Range(1.8f, 2.8f));
                Sheet(edge);
                ErosionStream(edge, .75f);
                Drag(edge, 0, 1.6f);
                Size(edge, Curve(K(0, .5f), K(.3f, 1f), K(1, 1.3f)));
                Colour(edge, Ink(0x1E1230), Ink(0x0A0510), A(0, 0), A(.15f, .75f), A(.55f, .5f), A(1, 0));
                yield return At(edge, 56, .36f, Motion.Ballistic, new Range(7.4f, 8.3f), new Range(.2f, .8f),
                    new Range(-1.2f, .4f), new Range(.2f, .6f));
                var inner = System(root, "gloom", gloom, 30, new Range(.9f, 1.2f), new Range(1.6f, 2.6f));
                Sheet(inner);
                ErosionStream(inner, .75f);
                Colour(inner, Ink(0x1A0F2B), Ink(0x0A0510), A(0, 0), A(.2f, .38f), A(1, 0));
                yield return At(inner, 30, .25f, Motion.Ballistic, new Range(1.5f, 7f), new Range(.1f, .5f),
                    new Range(.2f, .8f), new Range(.1f, .4f));

                Beat Pull(string name, Material material, int count, float size, float stretch)
                {
                    var pull = System(root, name, material, count, Fixed(.15f), Fixed(size));
                    Stretch(pull, stretch);
                    Colour(pull, violet, Ink(0x2A163F), A(0, .84f), A(.72f, .95f), A(1, 0));
                    return At(pull, count, 0, Motion.Inward, new Range(4.5f, 5f), new Range(.3f, 2.2f), Fixed(34f));
                }
            }

            var curseDrips = Layer(Fx + "Brushwork/FX_Brushwork_curse_mark.prefab", "drips");
            Prefab("verdict_curse_mark", "Verdict curse mark", root =>
            {
                var drips = UnityEngine.Object.Instantiate(curseDrips, root.transform, false);
                drips.gameObject.name = "curse drips";
                var ps = drips.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 10f;
                main.startDelay = .75f;
                var emission = ps.emission;
                emission.rateOverTime = 3.5f;
                main.maxParticles = 4;
            });

            // A tongue of grave-light on each cursed foe: violet, about the foe's height.
            var flames = new[] { "BackgroundFire", "FireSparks", "Glow" }.Select(name =>
            {
                var source = Layer(fire, name);
                var material = new Material(source.sharedMaterial);
                Blend(material, true);
                material.DisableKeyword("ALPHAFADE_ON");
                material.DisableKeyword("FADE_ON");
                material.DisableKeyword("COLORRAMP_ON");
                material.EnableKeyword("PREMULTIPLYCOLOR_ON");
                Grade(material, Ink(0x3A1F70), Ink(0x8454CF) * 1.3f, Ink(0xD8C8FF) * 1.4f);
                return (name, material: Save(material, "Verdict_" + name));
            }).ToArray();
            Sequence("verdict_gravelight", .9f, root => flames.Select((layer, i) =>
            {
                int count = i == 1 ? 9 : i == 0 ? 2 : 1;
                var ps = System(root, layer.name, layer.material, count, Fixed(i == 1 ? .55f : .85f),
                    Fixed(i == 0 ? .7f : i == 1 ? .045f : .5f));
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                if (i != 1)
                    SizeAxes(ps, i == 0 ? new Vector3(.55f, 1.25f, 1) : new Vector3(.6f, .8f, 1), One(),
                        Curve(K(0, .12f), K(.15f, 1), K(.6f, .85f), K(1, .1f)), One());
                Colour(ps, Color.white, Color.white, A(0, .1f), A(.2f, i == 2 ? .5f : 1f), A(.6f, .65f), A(1, 0));
                return At(ps, count, .05f, Motion.Ballistic, new Range(0, .08f), Fixed(i == 0 ? .55f : .25f),
                    new Range(0, .16f), Fixed(i == 1 ? 1.1f : 0));
            }));
        }

        static void BakeFrost()
        {
            var fog = Fresh("Breath_Fog", "Shapes/Smoke13", false, Color.white);
            Erode(fog);
            var rime = GroundMaterial("Breath_Rime", "Shapes/GroundCrack5", 0x8DB6D2, 0xBFDDF0, 0xEEF8FF, .45f, .35f);
            var hoar = GroundMaterial("Breath_Hoar", "Shapes/Smoke7", 0x7FA2BA, 0xA6BECE, 0xC6D3DB, .95f, .55f);
            var glitter = Sprite("Breath_Glint", "Shapes/Glitter", additive: true);
            var source = Layer(Blizzard, "FX_Blizzard_Snow_01");
            Sequence("lord_frost", 3.42f, Layers);
            IEnumerable<Beat> Layers(GameObject root)
            {
                for (int i = 0; i < 3; i++)
                {
                    float delay = .10f + i * .30f, radius = 4f + 2 * i, inner = i == 0 ? 1f : radius - 2f;
                    int count = 34 + 12 * i;
                    var front = System(root, "front_" + i, fog, count, new Range(.80f, 1.0f), new Range(1.3f, 2.1f));
                    Sheet(front);
                    ErosionStream(front, .72f);
                    Size(front, Curve(K(0, 1), K(1, 1.7f)));
                    Colour(front, Ink(0xF0F8FF), Ink(0xB4D8F2), A(0, .6f), A(.40f, .5f), A(1, 0));
                    var gust = At(front, count, delay, Motion.Front, Fixed(1), new Range(.25f, .7f));
                    gust.endRadius = radius;
                    yield return gust;

                    var snow = System(root, "snow_" + i, source.sharedMaterial, 90, Fixed(radius / 15f), new Range(.035f, .06f));
                    var original = source.GetComponent<ParticleSystem>();
                    var originalSheet = original.textureSheetAnimation;
                    if (originalSheet.enabled && originalSheet.mode == ParticleSystemAnimationMode.Grid)
                        Sheet(snow, originalSheet.numTilesX, originalSheet.numTilesY);
                    var snowMain = snow.main;
                    snowMain.startColor = original.main.startColor;
                    yield return At(snow, 90, delay, Motion.Ballistic, default, new Range(.3f, 1.2f), new Range(14, 20));
                    yield return Decal(root, "hoar_" + i, hoar, delay, radius + .4f, .28f, 2.6f - delay, .80f, .32f, i == 0 ? 0f : inner);
                    yield return Decal(root, "rime_" + i, rime, delay + .05f, radius, .28f, 2.6f - delay, .80f, .55f, i == 0 ? 0f : inner);

                    int sparkCount = 16 + i * 8;
                    var glint = System(root, "glint_" + i, glitter, sparkCount, Fixed(.3f), new Range(.16f, .30f));
                    Colour(glint, Color.white, Color.white, A(0, 0), A(.25f, 1f), A(1, 0));
                    yield return At(glint, sparkCount, delay + .24f, annulus: new Range(inner, radius), height: Fixed(.08f));
                }
            }
        }
    }
}
