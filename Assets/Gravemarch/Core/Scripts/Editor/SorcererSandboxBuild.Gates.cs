using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using Drawing=System.Drawing;
using Object=UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public sealed partial class SorcererSandboxBuild
    {
        static string MainParticleTextureSlot(Material material)
        {
            if (!material || !material.shader) return null;
            var shader = material.shader;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
                if (shader.GetPropertyType(i) == ShaderPropertyType.Texture &&
                    (shader.GetPropertyFlags(i) & ShaderPropertyFlags.MainTexture) != 0)
                    return shader.GetPropertyName(i);
            return PathTextureSlots.FirstOrDefault(material.HasTexture);
        }

        static void ValidateParticleTextures(IEnumerable<KnightFxSources.Source> sources)
        {
            var errors = new List<string>();
            var masks = new Dictionary<Texture, (bool alpha, bool redMask, bool rgbMask, bool rgbVariation)>();
            foreach (var source in sources)
            {
                var prefab = source.prefab;
                string path = AssetDatabase.GetAssetPath(prefab);
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    if (!renderer.enabled || !ActiveInPrefab(renderer.transform, prefab.transform)) continue;
                    if (renderer is ParticleSystemRenderer particle)
                    {
                        if (particle.renderMode != ParticleSystemRenderMode.None)
                            Check(particle.sharedMaterial, "particle", HasVolumetricParticleMeshes(particle));
                        if (particle.GetComponent<ParticleSystem>().trails.enabled)
                            Check(particle.trailMaterial, "particle trail");
                    }
                    else if (renderer is TrailRenderer or LineRenderer)
                    {
                        var materials = renderer.sharedMaterials;
                        if (materials.Length == 0) Check(null, "ribbon");
                        for (int i = 0; i < materials.Length; i++) Check(materials[i], $"ribbon slot {i}");
                    }

                    void Check(Material material, string layer, bool volumetric = false)
                    {
                        string property = MainParticleTextureSlot(material);
                        var texture = property == null ? null : material.GetTexture(property);
                        if (IsParticleTexture(texture))
                        {
                            if (volumetric) return;
                            var mask = Inspect(texture);
                            // These shaders use the red channel or RGB to cut their silhouette,
                            // even when the file stores an opaque alpha channel.
                            bool redMask = material.shader.name is "Gravemarch/FX/Sprite" or "Gravemarch/FX/Ground";
                            bool toolkit = material.HasFloat("_ShapeAlphaWeight");
                            bool additive = material.HasFloat("_DstBlend") && material.GetFloat("_DstBlend") == (float)BlendMode.One ||
                                toolkit && material.HasFloat("_DstMode") && material.GetFloat("_DstMode") == (float)BlendMode.One;
                            bool premultiplied = toolkit && material.IsKeywordEnabled("PREMULTIPLYCOLOR_ON");
                            // Polar UVs remap the quad border into the texture interior.
                            bool polarMask = premultiplied && material.IsKeywordEnabled("POLARUV_ON") && mask.rgbVariation;
                            bool separateMask = toolkit && material.IsKeywordEnabled("MASK_ON") && material.HasTexture("_MaskTex");
                            if (mask.alpha || redMask && mask.redMask || (additive || premultiplied) && mask.rgbMask || polarMask)
                                return;
                            if (separateMask)
                            {
                                var coverage = material.GetTexture("_MaskTex");
                                if (IsParticleTexture(coverage))
                                {
                                    var cutout = Inspect(coverage);
                                    if (cutout.alpha || cutout.redMask) return;
                                }
                            }
                        }
                        string rendererPath = AnimationUtility.CalculateTransformPath(renderer.transform, prefab.transform);
                        string name = material ? $"{material.name} ({material.shader?.name})" : "no material";
                        string binding = texture ? texture.name : "unbound";
                        errors.Add($"{path} [{source.key}] / {prefab.name}/{rendererPath} " +
                            $"({layer}, {name}, {property ?? "no main texture property"}: {binding})");
                    }

                    (bool alpha, bool redMask, bool rgbMask, bool rgbVariation) Inspect(Texture texture)
                    {
                        if (!masks.TryGetValue(texture, out var mask)) masks[texture] = mask = ReadParticleMask(texture);
                        return mask;
                    }
                }
            }
            if (errors.Count != 0)
                throw new BuildFailedException("Sorcerer FX needs a bound, non-default main texture and a non-opaque silhouette on each flat particle or ribbon layer.\n" +
                    string.Join("\n", errors));
        }

        static bool HasVolumetricParticleMeshes(ParticleSystemRenderer renderer)
        {
            if (renderer.renderMode != ParticleSystemRenderMode.Mesh || renderer.meshCount == 0) return false;
            var meshes = new Mesh[renderer.meshCount];
            renderer.GetMeshes(meshes);
            return meshes.All(mesh =>
            {
                if (!mesh) return false;
                var size = mesh.bounds.size;
                return Mathf.Min(size.x, size.y, size.z) > .001f * Mathf.Max(size.x, size.y, size.z);
            });
        }

        static (bool alpha, bool redMask, bool rgbMask, bool rgbVariation) ReadParticleMask(Texture texture)
        {
            string path = AssetDatabase.GetAssetPath(texture);
            Color32[] pixels;
            int width = texture.width, height = texture.height;
            if (texture is Texture2D image && image.isReadable)
                pixels = image.GetPixels32();
            else if (Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase))
                pixels = ReadPathSurface(path, out width, out height);
            else
            {
                var copy = ReadTexture(texture);
                try { pixels = copy.GetPixels32(); }
                finally { Object.DestroyImmediate(copy); }
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            bool grayscaleAlpha = importer && importer.alphaSource == TextureImporterAlphaSource.FromGrayScale;
            bool useAlpha = !importer || importer.alphaSource != TextureImporterAlphaSource.None;
            bool alpha = false, redEnds = true, redSides = true, rgbEnds = true, rgbSides = true;
            bool visibleRed = false, visibleRgb = false;
            int darkPixels = 0;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var pixel = pixels[x + y * width];
                    byte rgb = Math.Max(pixel.r, Math.Max(pixel.g, pixel.b));
                    alpha |= useAlpha && (grayscaleAlpha ? rgb : pixel.a) < 250;
                    visibleRed |= pixel.r > 32;
                    visibleRgb |= rgb > 32;
                    if (rgb < 16) darkPixels++;
                    if (y == 0 || y == height - 1)
                    {
                        redEnds &= pixel.r < 16;
                        rgbEnds &= rgb < 16;
                    }
                    if (x == 0 || x == width - 1)
                    {
                        redSides &= pixel.r < 16;
                        rgbSides &= rgb < 16;
                    }
                }
            return (alpha, (redEnds || redSides) && visibleRed, (rgbEnds || rgbSides) && visibleRgb,
                visibleRgb && darkPixels > pixels.Length / 20);
        }

        static bool ActiveInPrefab(Transform child, Transform root)
        {
            for (var node = child; node != root; node = node.parent)
                if (!node.gameObject.activeSelf) return false;
            return true;
        }

        static bool IsParticleTexture(Texture texture)
        {
            if (!texture || texture.width <= 1 && texture.height <= 1 || texture == Texture2D.whiteTexture ||
                texture == Texture2D.blackTexture || texture == Texture2D.grayTexture || texture.name == "Default-Particle")
                return false;
            string path = AssetDatabase.GetAssetPath(texture);
            return !path.StartsWith("Resources/unity_builtin_extra", StringComparison.OrdinalIgnoreCase) &&
                !path.StartsWith("Library/unity default resources", StringComparison.OrdinalIgnoreCase);
        }

        static void Gate(Action<Transform,Camera,SorcererCatalogue> render)
        {
            WithField((stage,camera)=>{
                var cat=stage.gameObject.AddComponent<SorcererCatalogue>();
                InstallArt(cat,new Dictionary<string,string>());
                cat.PreviewSources();
                render(stage,camera,cat);
            });
        }
        static void Views(Camera camera,Transform stage,Vector3 center,string stem)
        {
            BattleView(camera,stage,center);
            Capture(camera,stem+"_22m",1920,1080);
            camera.transform.position=center-camera.transform.forward*12;
            Capture(camera,stem+"_12m",1920,1080);
        }
        static GameObject Witness(Transform stage,Vector3 offset,int index,bool hood=false)
        {
            var model=Library.GetModel("SkeletonSpecies_0"+(1+index%5));
            var go=Object.Instantiate(model.prefab,stage,false);
            go.transform.localPosition=offset;
            go.transform.localRotation=Quaternion.Euler(0,147+index*17+model.yawFix,0);
            var anim=go.GetComponentInChildren<Animator>(true);
            var clip=Library.AnimClip("e_idle");
            if(clip && anim) clip.SampleAnimation(anim.gameObject,clip.length*((index%7)/8f));
            if(hood)
            {
                var head=go.GetComponentsInChildren<Transform>().First(t=>t.name=="head");
                var hoodArt=Load<GameObject>("Assets/Synty/PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_Skeleton_Ranger_Hood_01.prefab");
                var item=Object.Instantiate(hoodArt,head,false);
                var b=SorcererProps.BoundsOf(item);
                item.transform.localScale*=.45f/b.size.y;
                b=SorcererProps.BoundsOf(item);item.transform.position+=head.position+Vector3.up*.10f-b.center;
            }
            return go;
        }
        static HeroBody Wizard(Transform stage,SorcererCatalogue cat)
        {
            var hero=HeroBody.Create(stage,new HeroLook {masculine01=1,hair=1},withSword:false);
            Library.AnimClip("s_idle_cast").SampleAnimation(hero.animator.gameObject,.2f);
            hero.DressWizardOption(cat,cat.looks[0]);
            return hero;
        }

        [MenuItem("Gravemarch/Sorcerer/Render Palette Options")]
        public static void RenderPaletteOptions()
        {
            Gate((stage,camera,cat)=>{
                var witnesses = new GameObject("Palette witnesses");
                witnesses.transform.SetParent(stage, false);
                Witness(witnesses.transform, new Vector3(-2,0,.7f), 0);
                Witness(witnesses.transform, new Vector3(1.9f,0,.4f), 1);
                Witness(witnesses.transform, new Vector3(2.8f,0,1.3f), 2, true);
                var fronts = new List<(string,string)>();
                var battles = new List<(string,string)>();
                for(int i=0;i<4;i++)
                {
                    cat.looks[0].preset=RobePreset(i);

                    var hero=Wizard(stage,cat);
                    string stem="palette_"+(i+1);
                    witnesses.SetActive(false);
                    FrontView(camera,hero,stage);Capture(camera,stem+"_front",720,864);
                    witnesses.SetActive(true);
                    var center = stage.position + Vector3.up;
                    BattleView(camera,stage,center);
                    camera.transform.position = center-camera.transform.forward*12;
                    camera.fieldOfView = 27;
                    Capture(camera,stem+"_battle",1920,1080);
                    fronts.Add((stem+"_front",$"{i+1}. {PaletteNames[i]}   Front three-quarter"));
                    battles.Add((stem+"_battle",PaletteNames[i]+"   Cold Harrow, 12 m"));
                    Object.DestroyImmediate(hero.gameObject);
                }
                Sheet("palette_sheet", fronts.Concat(battles).ToList(), 4, portraitRow: true);
            });
        }

        [MenuItem("Gravemarch/Sorcerer/Render Glyph Gate")]
        public static void RenderGlyphGate()
        {
            Gate((stage,camera,cat)=>{
                for(int i=0;i<35;i++) Witness(stage,new Vector3(i%7*.74f-2.2f,0,i/7*.82f-1.6f),i);
                foreach(bool tree in new[]{false,true})
                {
                    var p=stage.position;
                    var root=SorcererProps.Bramble(p,stage.forward,3,tree,571,stage);
                    var stems=root.transform.Cast<Transform>().ToArray();
                    var bases=stems.Select(t=>t.position).ToArray();
                    for(int i=0;i<stems.Length;i++) stems[i].position-=Vector3.up*(SorcererProps.BoundsOf(stems[i].gameObject).size.y-(tree?.5f:.35f));
                    string stem=tree?"glyph_b":"glyph_a";
                    var smoke=cat.PreviewEffect("glyph.smoke",p,stage.forward,stage);
                    Simulate(smoke,.38f);
                    Views(camera,stage,p+Vector3.up,stem+"_armed");
                    if(smoke) Object.DestroyImmediate(smoke);
                    for(int i=0;i<stems.Length;i++) stems[i].position=bases[i];
                    Simulate(cat.PreviewEffect("glyph.ash",p+Vector3.up*(tree?3.5f:2),stage.forward,root.transform),.8f);
                    Simulate(cat.PreviewEffect("glyph.wither",p,stage.forward,root.transform),.8f);
                    foreach(var stemRoot in stems)
                        Simulate(cat.PreviewEffect("glyph.earth",stemRoot.position,stage.forward,root.transform),.15f);
                    var measured=stems.Select(t=>SorcererProps.BoundsOf(t.gameObject).size).ToArray();
                    Debug.Log("[GlyphGate] "+stem+" sizes m "+string.Join(", ",measured.Select(v=>v.ToString("F2"))));
                    Views(camera,stage,p+Vector3.up,stem+"_sprung");
                    if(!tree && measured.Take(3).Any(v=>Mathf.Max(v.x,v.z)>2.205f))
                        Debug.LogWarning("[GlyphGate] A centre briar exceeds the 2.2 m width cap (lead reviews the shots)");
                    Object.DestroyImmediate(root);
                }
            });
        }
        static void Simulate(GameObject fx,float age)
        {
            if(fx) foreach(var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(age,false,true,true);
        }

        [MenuItem("Gravemarch/Sorcerer/Render Glacier Gate")]
        public static void RenderGlacierGate()
        {
            Gate((stage,camera,cat)=>{
                Witness(stage,Vector3.right*1.6f,0);
                foreach(bool fallback in new[]{false,true})
                {
                    cat.useFallbackIce=fallback;
                    var p=stage.position+Vector3.up*(SorcererProps.GlacierDiameter*.5f);
                    var orb=cat.PreviewEffect("glacierheart.orb",p,stage.forward,stage);
                    for(int i=0;i<3;i++)
                    {
                        orb.transform.Find("Rolling ice").localRotation=Quaternion.Euler(i*37,0,15);
                        Debug.Log("[GlacierGate] rotated bounds m "+SorcererProps.BoundsOf(orb).size.ToString("F2"));
                        Views(camera,stage,p,"glacier_"+(fallback?"b":"a")+"_"+i);
                    }
                    Object.DestroyImmediate(orb);
                }
            });
        }

        [MenuItem("Gravemarch/Sorcerer/Render Red Tide Gate")]
        public static void RenderRedTideGate()
        {
            Gate((stage,camera,cat)=>{
                Vector3 p=stage.position;
                var foe=Witness(stage,Vector3.zero,0);
                var skid=cat.PreviewEffect("redtide.skid",p,stage.forward,foe.transform);
                var systems=skid.GetComponentsInChildren<ParticleSystem>();
                var mesh=new Mesh();float widest=0;
                try
                {
                    BattleView(camera,stage,p+Vector3.up);
                    for(int i=0;i<=18;i++)
                    {
                        foe.transform.position=p+stage.forward*(4*(1-Mathf.Pow(1-i/18f,3)));
                        float min=float.PositiveInfinity,max=float.NegativeInfinity;
                        foreach(var ps in systems)
                        {
                            ps.Simulate(1f/60,false,i==0,false);
                            var renderer=ps.GetComponent<ParticleSystemRenderer>();
                            if(!renderer || !renderer.enabled || ps.particleCount==0) continue;
                            renderer.BakeMesh(mesh,camera,ParticleSystemBakeMeshOptions.BakePosition |
                                ParticleSystemBakeMeshOptions.BakeRotationAndScale);
                            foreach(var v in mesh.vertices)
                            {
                                float x=Vector3.Dot(v,stage.right); min=Mathf.Min(x,min); max=Mathf.Max(x,max);
                            }
                        }
                        if(min<=max) widest=Mathf.Max(widest,max-min);
                        if(i==9) Views(camera,stage,foe.transform.position,"redtide_skid");
                    }
                    Debug.Log($"[TideGate] widest skid {widest:F3} m");
                    if(widest<=0 || widest>.5f) throw new BuildFailedException("Expected a visible skid no wider than 0.5 m");
                }
                finally { Object.DestroyImmediate(mesh); }
            });
        }

        [MenuItem("Gravemarch/Sorcerer/Render Skull Gate")]
        public static void RenderSkullGate()
        {
            Gate((stage,camera,cat)=>{
                Witness(stage,Vector3.right*1.15f,0);
                for(int i=1;i<=3;i++)
                {
                    PrepareBone(cat,i);
                    Vector3 p=stage.position+Vector3.up*1.55f;
                    var skull=cat.PreviewEffect("charnelskull.skull",p,-stage.forward,stage);
                    for(int pose=0;pose<3;pose++)
                    {
                        skull.transform.rotation=stage.rotation*Quaternion.Euler(0,180+pose*35,pose*20);
                        Views(camera,stage,p,$"skull_{i}_{pose}");
                    }
                    Object.DestroyImmediate(skull);
                }
            });
        }

        [MenuItem("Gravemarch/Sorcerer/Render Blood Ray Gate")]
        public static void RenderBloodRayGate()
        {
            Gate((stage,camera,cat)=>{
                var hero=Wizard(stage,cat);
                var set=cat.looks[0];
                var tiles=new List<(string,string)>();
                var eligible=new Dictionary<string,bool>{{"a",true},{"b",true},{"c",true}};
                foreach(string pick in new[]{"a","b","c"})
                foreach(string pose in new[]{"in","hold","turn45"})
                {
                    var clip=Library.AnimClip(pose=="in"?"s_c_ray_in":"s_c_ray_"+pick);
                    clip.SampleAnimation(hero.animator.gameObject,clip.length*(pose=="in"?.55f:pick=="c"?.99f:.5f));
                    var aim=Quaternion.AngleAxis(pose=="turn45"?45:0,Vector3.up)*stage.forward;
                    hero.SeatRay(set,cat,aim,.3f,pose=="in"?Mathf.SmoothStep(0,1,.55f):1);
                    var head=hero.RayHead; var foot=hero.RayFoot;
                    var axis=(head-foot).normalized;
                    float Gap(Vector3 palm)=>Vector3.Distance(palm,foot+axis*Mathf.Clamp(Vector3.Dot(palm-foot,axis),0,(head-foot).magnitude));
                    var left=hero.animator.GetBoneTransform(HumanBodyBones.LeftHand).TransformPoint(set.leftPalm);
                    var right=hero.animator.GetBoneTransform(HumanBodyBones.RightHand).TransformPoint(set.rightPalm);
                    string label=$"{pick.ToUpperInvariant()} {pose}   palms {100*Gap(left):F1}/{100*Gap(right):F1} cm   axis {Vector3.Angle(axis,aim):F1} deg";
                    if(pose!="in") eligible[pick] &= Gap(left)<=.03f && Gap(right)<=.03f && Vector3.Angle(axis,aim)<=10f;
                    Debug.Log("[RayGate] "+label);
                    string stem="ray_"+pick+"_"+pose;
                    Views(camera,stage,stage.position+Vector3.up,stem);
                    foreach(int distance in new[]{22,12}) tiles.Add((stem+"_"+distance+"m",label+"  "+distance+" m"));
                }
                Sheet("ray_hold_sheet",tiles,3);
                string choice=new[]{"a","b","c"}.FirstOrDefault(k=>eligible[k]) ?? "c";
                File.WriteAllText(Path.Combine(Options,"ray_hold_pick.txt"),choice.ToUpperInvariant());
                Debug.Log("[RayGate] Geometric pick "+choice+"; inspect arm/robe/beard clearance on the sheet.");
            });
        }

        static void Sheet(string file,List<(string stem,string label)> tiles,int columns,bool portraitRow=false)
        {
            const int w=480,h=300;
            int firstRowHeight = portraitRow ? 612 : h;
            using var bitmap=new Drawing.Bitmap(columns*w,firstRowHeight+((tiles.Count-1)/columns)*h);
            using var g=Drawing.Graphics.FromImage(bitmap);
            using var font=new Drawing.Font("Segoe UI",15,Drawing.GraphicsUnit.Pixel);
            g.Clear(Drawing.Color.FromArgb(25,23,32));
            for(int i=0;i<tiles.Count;i++)
            {
                var (stem,label)=tiles[i];
                using var image=Drawing.Image.FromFile(Path.Combine(Options,stem+".png"));
                int row = i / columns;
                int height = row == 0 ? firstRowHeight : h;
                float scale = portraitRow ? Math.Min((w-8f)/image.Width,(height-38f)/image.Height) :
                    Math.Min((float)w/image.Width,(height-32f)/image.Height);
                float width=image.Width*scale;
                int x=i%columns*w,y=row==0 ? 0 : firstRowHeight+(row-1)*h;
                g.DrawImage(image,x+(w-width)/2,y,width,image.Height*scale);
                g.DrawString(label,font,Drawing.Brushes.Wheat,x+6,y+height-(portraitRow ? 29 : 26));
            }
            bitmap.Save(Path.Combine(Options,file+".png"),Drawing.Imaging.ImageFormat.Png);
        }
    }
}
