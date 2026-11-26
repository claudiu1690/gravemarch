using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using D = System.Drawing;
using Object = UnityEngine.Object;

public static class R36Regent
{
    const string World = "Assets/Gravemarch/World/";
    const string Art = World + "Generated/R36Regent/";
    const string Body = World + "Enemies/PaleRegentKnight.prefab";
    const string Wrapper = Art + "GM_PaleRegent.prefab";
    const string Key = "PaleRegent", Old = "PaleRegentColossus";
    const string Knights = "Assets/Synty/SidekickCharacters/Characters/FantasyKnights/FantasyKnights_03/";
    enum Back { Auto, A, B, D }
    const Back CapeChoice = Back.A; // round 36 pass 4 (dispatcher): A, the outfit's own skinned half-cloak (held at the clasps in every view). Auto measures both capes, D keeps the exposed back plate.
    const string Alternate = "Assets/Synty/SidekickCharacters/Characters/FantasyKnights/FantasyKnights_02/FantasyKnights_02.prefab";
    const string Sword = "Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Sword_01.prefab";
    const string Fang = "Assets/Synty/PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_Priest_Fangs_01.prefab";
    const string SpikeName = "RegentPauldronFang";
    const float MinSpikeGap = .010f;
    const string Shots = "docs/shots/round36/regent";
    const string ExeDir = "Builds/Player_r36_regent";
    const string BladeMat = GMCoreBuild.Root + "Generated/Materials/enemy_weapon_regent.mat";
    const string LibPath = GMCoreBuild.Root + "Resources/GMCoreLibrary.asset";
    const float StartScale = 1.85f, CrownHeight = 3.20f, Reach = 2.7f;
    static float RootScale => Battle.RegentCombatScale;
    static readonly Color32 Soot = new(28,26,32,255), Gunmetal = new(58,56,66,255), Bronze = new(107,82,48,255),
        Velvet = new(30,20,48,255), Binding = new(58,36,86,255), Leather = new(42,30,28,255), Mail = new(36,32,42,255),
        AgedBone = new(94,84,68,255);

    static T Need<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ??
        throw new FileNotFoundException("R36 Regent requires " + path);
    static Animator Rig(GameObject go)
    {
        var a = go.GetComponentInChildren<Animator>(true);
        if (!a || !a.avatar || !a.avatar.isValid || !a.isHuman) throw new InvalidDataException("Missing humanoid on " + go.name);
        a.enabled = true; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.applyRootMotion = false;
        return a;
    }
    static T Store<T>(T src, string file) where T : Object
    {
        string path = Art + file + (src is Material ? ".mat" : ".asset");
        src.name = file;
        var old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!old) { AssetDatabase.CreateAsset(src, path); return src; }
        EditorUtility.CopySerialized(src, old); Object.DestroyImmediate(src); EditorUtility.SetDirty(old);
        AssetDatabase.SaveAssetIfDirty(old); return old;
    }
    static GameObject Save(GameObject go, string path)
    {
        var pf = PrefabUtility.SaveAsPrefabAsset(go, path, out bool ok);
        if (!ok || !pf) throw new IOException("Could not save " + path);
        return pf;
    }
    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int split = path.LastIndexOf('/'); Folder(path.Substring(0,split));
        AssetDatabase.CreateFolder(path.Substring(0,split), path.Substring(split+1));
    }
    static Library.ClipEntry Clip(Library lib, string key) =>
        lib.clips.FirstOrDefault(c => c.key == key && c.clip) ?? throw new InvalidDataException("Missing clip " + key);
    static void Pose(Animator a, Library.ClipEntry clip, float seconds)
    {
        var g = PlayableGraph.Create("Regent proof");
        try
        {
            g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var p = AnimationClipPlayable.Create(g, clip.clip);
            AnimationPlayableOutput.Create(g, "pose", a).SetSourcePlayable(p);
            g.Play(); g.Evaluate(0); p.SetTime(seconds); g.Evaluate(0);
        }
        finally { g.Destroy(); }
    }
    // round 36 (owner note 10): evaluate the mesh in world metres, including the encounter root,
    // the visual rig scale and each attachment's own bind pose. Render the native skins themselves.
    static Vector3[] WorldSkin(SkinnedMeshRenderer r)
    {
        var mesh=r.sharedMesh; var v=mesh.vertices;
        for (int s=0;s<mesh.blendShapeCount;s++)
        {
            float weight=r.GetBlendShapeWeight(s);
            if (Mathf.Approximately(weight,0)) continue;
            int frames=mesh.GetBlendShapeFrameCount(s), hi=0;
            if (frames==0) continue;
            while (hi+1<frames && weight>mesh.GetBlendShapeFrameWeight(s,hi)) hi++;
            float loWeight=hi>0 ? mesh.GetBlendShapeFrameWeight(s,hi-1) : 0;
            float hiWeight=mesh.GetBlendShapeFrameWeight(s,hi);
            float blend=hiWeight!=loWeight ? (weight-loWeight)/(hiWeight-loWeight) : 1f;
            var delta=new Vector3[v.Length];
            void Frame(int index,float amount)
            {
                mesh.GetBlendShapeFrameVertices(s,index,delta,null,null);
                for (int i=0;i<v.Length;i++) v[i]+=delta[i]*amount;
            }
            if (hi>0) Frame(hi-1,1f-blend);
            Frame(hi,blend);
        }
        var bind=mesh.bindposes; var bones=r.bones;
        var toWorld=r.transform.localToWorldMatrix;
        if (bind.Length==0) return v.Select(toWorld.MultiplyPoint3x4).ToArray();
        var matrices=new Matrix4x4[bind.Length];
        for (int i=0;i<bind.Length;i++)
            matrices[i]=i<bones.Length && bones[i] ? bones[i].localToWorldMatrix*bind[i] : toWorld;
        var counts=mesh.GetBonesPerVertex(); var weights=mesh.GetAllBoneWeights();
        for (int i=0, j=0;i<v.Length;i++)
        {
            var p=v[i]; var world=Vector3.zero; int count=counts.Length>0 ? counts[i] : 0;
            for (int k=0;k<count;k++,j++)
            {
                var w=weights[j]; world+=matrices[w.boneIndex].MultiplyPoint3x4(p)*w.weight;
            }
            v[i]=count>0 ? world : toWorld.MultiplyPoint3x4(p);
        }
        return v;
    }
    static Bounds BoundsOf(IEnumerable<Vector3> points)
    {
        using var e = points.GetEnumerator();
        if (!e.MoveNext()) throw new InvalidDataException("Empty Regent proof mesh");
        var b = new Bounds(e.Current, Vector3.zero); while (e.MoveNext()) b.Encapsulate(e.Current); return b;
    }
    static IEnumerable<Vector3> DrawnSkin(SkinnedMeshRenderer skin)
    {
        var points=WorldSkin(skin);
        return skin.sharedMesh.triangles.Distinct().Select(i=>points[i]);
    }
    static Bounds SkinBounds(GameObject go) => BoundsOf(go.GetComponentsInChildren<SkinnedMeshRenderer>()
        .Where(r => r.enabled && r.sharedMesh).SelectMany(DrawnSkin));
    static Vector3 Arms(Animator a) => (a.GetBoneTransform(HumanBodyBones.LeftUpperArm).position +
        a.GetBoneTransform(HumanBodyBones.RightUpperArm).position) * 0.5f;
    static float Shoulder(GameObject go) => Arms(Rig(go)).y - go.transform.position.y;
    static float Crown(GameObject go) => SkinBounds(go).max.y-go.transform.position.y;

    // round 36 (owner note 10): replace all 256 cells, including the face below the visor.
    // 8,8 and 8,9 are the outfit's original dark and light metal facets from helm to sabatons.
    static Color32 Swatch(int x, int y)
    {
        if (x == 8 && (y == 6 || y == 10) || x == 10 && y == 4) return Bronze;
        if (x == 8 && y == 9) return Gunmetal;
        if (x == 8 && y == 8 || x == 5 && y == 10 || y == 15 && (x == 1 || x == 2)) return Soot;
        if (x == 0 && y == 8) return Binding;
        if ((x == 7 || x == 0) && (y == 9 || y == 10)) return Velvet;
        if (x == 10 && (y == 5 || y == 6) || y == 14 && x > 0 && x < 5) return Leather;
        if (x == 14 && y == 14) return AgedBone; // unused native cell, reserved for the shoulder fangs
        return Mail;
    }
    static Color32 Finish(Color32 swatch)
    {
        // URP metal workflow reads metallic from red and smoothness from alpha, both linear.
        if (swatch.Equals(Soot) || swatch.Equals(Gunmetal)) return new Color32(153,0,0,168);
        if (swatch.Equals(Bronze)) return new Color32(158,0,0,128);
        if (swatch.Equals(Mail)) return new Color32(84,0,0,94);
        return new Color32(0,0,0,51);
    }
    static string AuditOutfit(GameObject go,Material plate)
    {
        var colour=(Texture2D)plate.GetTexture("_BaseMap"); var finish=(Texture2D)plate.GetTexture("_MetallicGlossMap");
        var pixels=colour.GetPixels32(); var gloss=finish.GetPixels32();
        if (colour.width!=32 || colour.height!=32 || finish.width!=32 || finish.height!=32)
            throw new InvalidDataException("Blackened King atlas dimensions changed");
        for (int i=0;i<pixels.Length;i++)
        {
            int x=i%32/2,y=i/32/2; var expected=Swatch(x,y);
            if (!pixels[i].Equals(expected) || !gloss[i].Equals(Finish(expected)))
                throw new InvalidDataException($"Run R36Regent.Build: Blackened King palette/finish differs in cell {x},{y}");
        }
        var mesh=Outfit(Need<GameObject>(Knights+"FantasyKnights_03.prefab")).sharedMesh; var uv=mesh.uv;
        int cells=mesh.triangles.Select(i=>new Vector2Int(Mathf.FloorToInt(uv[i].x*16),Mathf.FloorToInt(uv[i].y*16))).Distinct().Count();
        var spikes=Spikes(go);
        if (spikes.Length==0 || spikes.Any(r=>r.sharedMaterial!=plate))
            throw new InvalidDataException("Missing fitted pauldron fangs or their body material. Run R36Regent.Build.");
        return $"Verified all 256 palette and finish cells; {cells} sampled by the native outfit. Plate #1C1A20/#3A3842, metallic .60, smoothness .66, normal self-light 0. Bronze #6B5230/.50, cloth #1E1430/#3A2456. Equipped #5E5444 points from {Fang}: {string.Join(", ",spikes.Select(r=>r.name))}.";
    }
    static Texture2D Map(string name, int w, int h, Func<int,int,Color32> cell, bool linear = false)
    {
        var t = new Texture2D(w,h,TextureFormat.RGBA32,false,linear) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w*h];
        for (int y=0;y<h;y++) for (int x=0;x<w;x++) px[y*w+x] = cell(x,y);
        t.SetPixels32(px); t.Apply(); return Store(t,name);
    }
    static void Materials(Library.Model m, Library.Model old, string label, Texture2D map, Texture2D finish = null)
    {
        Material Variant(Material source, string state)
        {
            if (!source) throw new InvalidDataException("Missing Colossus " + state + " material");
            var mat = new Material(source);
            mat.SetTexture("_BaseMap", map);
            mat.SetTexture("_MainTex",map);
            mat.SetColor("_BaseColor",Color.white);
            // Ordinary plate has zero self-light. Only a hit lifts its textured facets.
            float lift=label=="Visor" ? 2.8f :   /* round 36 Core A (lead): was 2, the slit now reads at the normal camera distance */ state=="flash" ? (label=="Cape" ? .18f : .75f) : 0f;
            mat.SetTexture("_EmissionMap",map); mat.SetColor("_EmissionColor",Color.white*lift);
            if (lift>0) mat.EnableKeyword("_EMISSION"); else mat.DisableKeyword("_EMISSION");
            mat.SetFloat("_Smoothness", finish ? 1f : label == "Cape" ? 0.2f : 0.35f);
            if (finish)
            {
                mat.SetFloat("_WorkflowMode",1); mat.SetFloat("_Metallic",1);
                mat.SetFloat("_SmoothnessTextureChannel",0); mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                mat.SetTexture("_MetallicGlossMap",finish); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (label=="Cape")
            {
                // Keep the violet-black cloth matte through a hit and the transparent death pass.
                mat.SetFloat("_Cull",(float)CullMode.Off);
                mat.SetFloat("_SpecularHighlights",0); mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                mat.SetFloat("_EnvironmentReflections",0); mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            }
            return Store(mat,label+"_"+state);
        }
        m.normals.Add(Variant(old.normal,"normal")); m.tells.Add(Variant(old.tell,"tell"));
        m.flashes.Add(Variant(old.flash,"flash")); m.frosts.Add(Variant(old.frost,"frost")); m.fades.Add(Variant(old.fade,"fade"));
    }
    static Library.Model OutfitMaterials(Library.Model old)
    {
        var m = new Library.Model { key = Key };
        var original = Need<Texture2D>(Knights+"Textures/T_FantasyKnights_03ColorMap.png");
        if (original.width!=32 || original.height!=32) throw new InvalidDataException("Changed Knight 03 palette layout");
        var plate = Map("Knight03_Colour",original.width,original.height,(x,y)=>Swatch(x/2,y/2));
        var gloss = Map("Knight03_Finish",32,32,(x,y)=>Finish(Swatch(x/2,y/2)),true);
        Materials(m,old,"Plate",plate,gloss);
        Materials(m,old,"Cape",Map("Cape_Cloth",128,128,(x,y)=> y < 2 || x < 2 || x >= 126 ? Binding : Velvet));
        Materials(m,old,"Visor",Map("Visor_Glints",2,2,(x,y)=>Battle.RegentViolet));
        var blade=new Material(Need<Material>(BladeMat));
        if (!blade.GetTexture("_EmissionMap")) throw new InvalidDataException("Missing Regent sword edge mask");
        blade.SetColor("_EmissionColor",Battle.RegentEdgeLight); blade.EnableKeyword("_EMISSION");
        Store(blade,"BlackenedKing_Blade");
        m.normal=m.normals[0]; m.tell=m.tells[0]; m.flash=m.flashes[0]; m.frost=m.frosts[0]; m.fade=m.fades[0];
        return m;
    }

    // Compare owns its temporary meshes. Only Build passes null to publish them as assets.
    static Mesh WorkingMesh(Mesh mesh,string name,List<Object> temporary)
    {
        if (temporary==null) return Store(mesh,name);
        mesh.name=name; temporary.Add(mesh); return mesh;
    }
    static void Skin(Animator a, Mesh mesh, string name, Material mat, Transform[] bones, BoneWeight[] weights,
        List<Object> temporary)
    {
        var node = new GameObject(name); node.transform.SetParent(a.transform,false);
        mesh.bindposes = bones.Select(b=>b.worldToLocalMatrix * node.transform.localToWorldMatrix).ToArray();
        mesh.boneWeights = weights; mesh.RecalculateBounds();
        var r = node.AddComponent<SkinnedMeshRenderer>(); r.bones = bones; r.rootBone = bones[0];
        r.sharedMesh = WorkingMesh(mesh,name,temporary); r.sharedMaterial = mat;
        var toBone = r.sharedMesh.bindposes[0];
        var bounds = BoundsOf(r.sharedMesh.vertices.Select(toBone.MultiplyPoint3x4));
        bounds.Expand(0.5f); r.localBounds=bounds;
    }
    static readonly Back[] Candidates={Back.A,Back.B,Back.D};
    static string BackLabel(Back back) => back switch {
        Back.A=>"A  ·  Knight 03",Back.B=>"B  ·  Knight 02",Back.D=>"D  ·  Back plate",_=>"Auto" };

    // Upper and lower outlines of the authored cloth in bind-space XY. In a closed, thick
    // mesh the stitched lip has no open boundary. Its upper outline includes the dip between clasps.
    static (float low,float high) ClothOutline(float x,Vector3[] v,int[] tri)
    {
        float low=float.PositiveInfinity,high=float.NegativeInfinity;
        for (int i=0;i<tri.Length;i+=3)
            for (int k=0;k<3;k++)
            {
                var a=v[tri[i+k]]; var b=v[tri[i+(k+1)%3]];
                if (x<Mathf.Min(a.x,b.x) || x>Mathf.Max(a.x,b.x)) continue;
                if (a.x==b.x) { low=Mathf.Min(low,Mathf.Min(a.y,b.y)); high=Mathf.Max(high,Mathf.Max(a.y,b.y)); continue; }
                float y=Mathf.Lerp(a.y,b.y,(x-a.x)/(b.x-a.x));
                low=Mathf.Min(low,y); high=Mathf.Max(high,y);
            }
        return (low,high);
    }

    static SkinnedMeshRenderer Outfit(GameObject go) => go.GetComponentsInChildren<SkinnedMeshRenderer>(true)
        .Single(r=>r.enabled && r.name!="RegentCape" && r.name!="RegentVisor" && !r.name.StartsWith("RegentPauldron",StringComparison.Ordinal));
    static SkinnedMeshRenderer[] Spikes(GameObject go) => go.GetComponentsInChildren<SkinnedMeshRenderer>()
        .Where(r=>r.name.StartsWith(SpikeName,StringComparison.Ordinal)).ToArray();

    static void AttachBack(GameObject go,Back back,Material mat,List<Object> temporary)
    {
        if (back==Back.D) return;
        var stock=Outfit(go); var targetRig=Rig(go).transform;
        var donor=Need<GameObject>(back==Back.A ? Knights+"FantasyKnights_03.prefab" : Alternate);
        var source=Outfit(donor); var donorRig=donor.GetComponentInChildren<Animator>(true).transform;
        var input=source.sharedMesh; var sourceUV=input.uv;
        // UV cells used exclusively by the two fabric layers of each 24ABAC part. The
        // stock Knight 03 clasps remain in the body mesh on all three variants.
        bool Fabric(int i)
        {
            int x=Mathf.FloorToInt(sourceUV[i].x*16),y=Mathf.FloorToInt(sourceUV[i].y*16);
            return back==Back.A ? x==7 && (y==9 || y==10) : (x==7 || x==10) && y==10;
        }
        var fabric=new List<int>(); var all=input.triangles;
        for (int i=0;i<all.Length;i+=3)
        {
            if (!Fabric(all[i])) continue;
            if (!Fabric(all[i+1]) || !Fabric(all[i+2])) throw new InvalidDataException("Mixed material triangle in "+back);
            fabric.Add(all[i]); fabric.Add(all[i+1]); fabric.Add(all[i+2]);
        }
        if (fabric.Count==0 || (back==Back.A && fabric.Count!=666*3)) throw new InvalidDataException("Changed authored back part "+back);
        var used=fabric.Distinct().ToArray();
        var remap=used.Select((id,i)=>(id,i)).ToDictionary(t=>t.id,t=>t.i);
        var tri=fabric.Select(id=>remap[id]).ToArray(); var original=input.vertices; var normals=input.normals;
        var v=used.Select(id=>original[id]).ToArray(); var n=used.Select(id=>normals[id]).ToArray();
        var bound=BoundsOf(v); var outline=v.Select(p=>p.x).Distinct().ToDictionary(x=>x,x=>ClothOutline(x,v,tri));
        var uv=new Vector2[v.Length]; var seam=new Vector2[v.Length]; var weights=new BoneWeight[v.Length];
        var plate=stock.sharedMesh; var plateV=plate.vertices; var plateW=plate.boneWeights; var donorW=input.boneWeights;
        var armour=plate.triangles.Distinct().Where(i=>plateV[i].z<-.045f && plateV[i].y>1.18f && plateV[i].y<1.49f).ToArray();
        if (armour.Length==0) throw new InvalidDataException("Missing back plate and shoulder clasps");

        // The merged outfits express vertices in the same Sidekick bind space. Compact the
        // two source palettes without conflating per-part bind matrices for the same bone.
        var bs=new List<Transform>(); var bind=new List<Matrix4x4>(); var palette=new Dictionary<(bool,int),int>();
        var donorBones=source.bones; var targetBones=stock.bones;
        var donorBind=input.bindposes; var plateBind=plate.bindposes;
        var accessoryBones=new Dictionary<Transform,Transform>();
        Transform TargetBone(Transform t)
        {
            // Knight 02's mantle has longer auxiliary bones and an extra joint on each tail.
            // Carry its own branch from the common chest, including the donor socket's rest pose.
            if (back==Back.B && (t.name=="backAttach" || t.name.StartsWith("abac_dyn_",StringComparison.Ordinal)))
            {
                if (accessoryBones.TryGetValue(t,out var existing)) return existing;
                var parent=TargetBone(t.parent);
                var mount=new GameObject(t.name=="backAttach" ? "RegentCapeB_Mount" : t.name).transform;
                mount.SetParent(parent,false); mount.localPosition=t.localPosition;
                mount.localRotation=t.localRotation; mount.localScale=t.localScale;
                accessoryBones.Add(t,mount); return mount;
            }
            string path=AnimationUtility.CalculateTransformPath(t,donorRig);
            var target=path.Length==0 ? targetRig : targetRig.Find(path);
            if (!target) throw new InvalidDataException("Missing native cape bone "+path);
            return target;
        }
        int Bone(bool plateBone,int index)
        {
            if (palette.TryGetValue((plateBone,index),out int slot)) return slot;
            var t=plateBone ? targetBones[index] : TargetBone(donorBones[index]);
            slot=bs.Count; palette.Add((plateBone,index),slot);
            bs.Add(t); bind.Add(plateBone ? plateBind[index] : donorBind[index]); return slot;
        }
        var stitches=new Dictionary<Vector3,Vector3>(); int hem=0;
        for (int i=0;i<v.Length;i++)
        {
            var p=v[i]; var (low,high)=outline[p.x];
            // Mark the whole authored collar in the upper 16 cm of the part, including both
            // faces of the rolled lip. UV2 retains its identity throughout retargeting.
            bool collar=p.y>=bound.max.y-.16f && high-p.y<=.012f;
            seam[i]=new Vector2(collar ? 1 : 0,Mathf.InverseLerp(bound.min.y,bound.max.y,p.y));
            uv[i]=new Vector2(Mathf.InverseLerp(bound.min.x,bound.max.x,p.x),Mathf.InverseLerp(low,high,p.y));
            var w=donorW[used[i]];
            if (collar)
            {
                int nearest=armour[0]; float best=float.PositiveInfinity;
                foreach (int j in armour)
                {
                    float sq=(p-plateV[j]).sqrMagnitude;
                    if (sq<best) { best=sq; nearest=j; }
                }
                // Stitch to a real drawn armour vertex and use its exact skin influences.
                // Retain up to 3 mm of thickness to keep adjacent folds from collapsing.
                v[i]=plateV[nearest]+Vector3.ClampMagnitude(p-plateV[nearest],.003f);
                w=plateW[nearest]; stitches[p]=v[i]-p;
            }
            w.boneIndex0=Bone(collar,w.boneIndex0);
            if (w.weight1>0) w.boneIndex1=Bone(collar,w.boneIndex1); else w.boneIndex1=0;
            if (w.weight2>0) w.boneIndex2=Bone(collar,w.boneIndex2); else w.boneIndex2=0;
            if (w.weight3>0) w.boneIndex3=Bone(collar,w.boneIndex3); else w.boneIndex3=0;
            weights[i]=w;
            if (p.y<v[hem].y) hem=i;
        }
        if (stitches.Count<3) throw new InvalidDataException("Missing authored collar on "+back);
        // Ease the small seam correction into the adjacent fold. This keeps a pulled
        // corner from forming a spike while the fabric below still uses its native bones.
        const float seamBand=.08f;
        for (int i=0;i<v.Length;i++)
        {
            if (seam[i].x>.5f || v[i].y<bound.max.y-.16f-seamBand) continue;
            float nearest=seamBand*seamBand; var shift=Vector3.zero;
            foreach (var pin in stitches)
            {
                float sq=(v[i]-pin.Key).sqrMagnitude;
                if (sq>=nearest) continue;
                nearest=sq; shift=pin.Value;
            }
            v[i]+=shift*(1f-Mathf.SmoothStep(0,1,Mathf.Sqrt(nearest)/seamBand));
        }
        var mesh=new Mesh { vertices=v,triangles=tri,normals=n,uv=uv,uv2=seam,bindposes=bind.ToArray(),boneWeights=weights };
        mesh.RecalculateBounds();
        var node=new GameObject("RegentCape"); node.transform.SetParent(stock.transform,false);
        var skin=node.AddComponent<SkinnedMeshRenderer>(); skin.bones=bs.ToArray(); skin.rootBone=stock.rootBone;
        skin.sharedMesh=WorkingMesh(mesh,"RegentCape_"+back,temporary); skin.sharedMaterial=mat;
        skin.quality=stock.quality; skin.localBounds=stock.localBounds; skin.updateWhenOffscreen=stock.updateWhenOffscreen;
        var emitter=new GameObject("RegentHem").transform; int h=weights[hem].boneIndex0;
        emitter.SetParent(bs[h],false); emitter.localPosition=bind[h].MultiplyPoint3x4(v[hem]);
    }

    static void DressVisor(Animator a, SkinnedMeshRenderer body, Material mat,List<Object> temporary)
    {
        // Raycast against only the posed outfit. Seat each pin of light on the front of the visor at its actual eye.
        var probe=new GameObject("visor fit"); var shell=new Mesh();
        try
        {
            var surface=WorldSkin(body);
            shell.vertices=surface; shell.triangles=body.sharedMesh.triangles; shell.RecalculateBounds();
            // A head socket lets the real player report the crown at the exact captured animation frame.
            var crown=new GameObject("RegentCrownTip").transform;
            crown.SetParent(a.GetBoneTransform(HumanBodyBones.Head),false);
            crown.position=surface.Aggregate((best,p)=>p.y>best.y ? p : best);
            var mc=probe.AddComponent<MeshCollider>(); mc.sharedMesh=shell;
            var points=new List<Vector3>(); var tri=new List<int>();
            foreach(var eye in new[]{"eye_l","eye_r"})
            {
                var socket=a.GetComponentsInChildren<Transform>().Single(b=>b.name==eye);
                var ray=new Ray(socket.position+a.transform.forward,-a.transform.forward);
                if (!mc.Raycast(ray,out var hit,2f)) throw new InvalidDataException("Could not seat visor light at "+eye);
                var p=a.transform.InverseTransformPoint(hit.point)+Vector3.forward*0.004f;
                int i=points.Count;
                points.Add(p+Vector3.left*0.015f); points.Add(p+Vector3.up*0.008f);
                points.Add(p+Vector3.right*0.015f); points.Add(p+Vector3.down*0.008f);
                tri.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
            }
            var m=new Mesh { vertices=points.ToArray(),triangles=tri.ToArray(),uv=new Vector2[points.Count] };
            m.RecalculateNormals();
            Skin(a,m,"RegentVisor",mat,new[]{a.GetBoneTransform(HumanBodyBones.Head)},
                Enumerable.Repeat(new BoneWeight{weight0=1},points.Count).ToArray(),temporary);
        }
        finally { Object.DestroyImmediate(probe); Object.DestroyImmediate(shell); }
    }

    static void ReplaceBackCloth(SkinnedMeshRenderer stock,List<Object> temporary)
    {
        // round 36 (owner note 10): Knight 03 already includes SK_FANT_KNGT_11_24ABAC_HU01.
        // Its two blue swatches belong solely to the old drape. The gold clasps use a third swatch.
        var input=stock.sharedMesh;
        if (input.subMeshCount!=1) throw new InvalidDataException("Changed Knight 03 outfit submeshes");
        var fabric=input.uv.Select(uv=>Mathf.FloorToInt(uv.x*16)==7 && Mathf.FloorToInt(uv.y*16) is 9 or 10).ToArray();
        var tri=input.triangles; var kept=new List<int>(tri.Length);
        for(int i=0;i<tri.Length;i+=3)
        {
            bool cloth=fabric[tri[i]];
            if (fabric[tri[i+1]]!=cloth || fabric[tri[i+2]]!=cloth) throw new InvalidDataException("Unexpected Knight 03 back cloth UV seam");
            if (!cloth) { kept.Add(tri[i]); kept.Add(tri[i+1]); kept.Add(tri[i+2]); }
        }
        if (kept.Count==tri.Length) throw new InvalidDataException("Missing Knight 03 stock back cloth");
        var outfit=Object.Instantiate(input);
        outfit.SetTriangles(kept,0,false);
        stock.sharedMesh=WorkingMesh(outfit,"Knight03_Outfit",temporary);
    }

    static void DressPauldrons(Animator a,SkinnedMeshRenderer stock,Material plate,List<Object> temporary)
    {
        // round 36 (owner note 10): the Dark Fantasy attachment has two disconnected downward fangs.
        // Keep one complete authored tooth and splay it away from the helm at each seat.
        var prop=Need<GameObject>(Fang); var mf=prop.GetComponentsInChildren<MeshFilter>().Single();
        var source=mf.sharedMesh; var toProp=prop.transform.worldToLocalMatrix*mf.transform.localToWorldMatrix;
        var all=source.vertices.Select(toProp.MultiplyPoint3x4).ToArray(); float mid=BoundsOf(all).center.x;
        var indices=source.triangles; var ids=new List<int>();
        for (int i=0;i<indices.Length;i+=3)
        {
            bool keep=all[indices[i]].x>mid;
            if (keep!=(all[indices[i+1]].x>mid) || keep!=(all[indices[i+2]].x>mid))
                throw new InvalidDataException("Unexpected bridge between the two native fangs");
            if (keep) { ids.Add(indices[i]); ids.Add(indices[i+1]); ids.Add(indices[i+2]); }
        }
        if (ids.Count==0 || ids.Count==indices.Length)
            throw new InvalidDataException("Changed paired fang topology in "+Fang);
        var used=ids.Distinct().ToArray();
        var map=used.Select((id,i)=>(id,i)).ToDictionary(p=>p.id,p=>p.i);
        var tri=ids.Select(i=>map[i]).ToArray();
        var original=used.Select(i=>all[i]).ToArray(); var size=BoundsOf(original);
        var normals=source.normals; var normalMatrix=toProp.inverse.transpose;
        var n=used.Select(i=>normalMatrix.MultiplyVector(normals[i]).normalized).ToArray();
        var basePoint=BoundsOf(original.Where(p=>p.y>=size.max.y-.15f*size.size.y)).center;
        var armour=WorldSkin(stock).Select(a.transform.InverseTransformPoint).ToArray();
        var weights=stock.sharedMesh.boneWeights; var bones=stock.bones;
        var drawn=stock.sharedMesh.triangles.Distinct().ToArray();
        foreach (var side in new[]{"l","r"})
        {
            var mount=Named(a.gameObject,"shoulderAttach_"+side);
            var shell=drawn.Where(i=>bones[weights[i].boneIndex0]==mount && weights[i].weight0>.99f)
                .Select(i=>armour[i]).Distinct().ToArray();
            var b=BoundsOf(shell); float outward=Mathf.Sign(b.center.x);
            var seats=new List<Vector3>();
            // Two outer points and a shorter rear seat available if a point meets the hand or sword.
            foreach (var (lateral,fore,length) in new[]{(.73f,-.20f,.100f),(.55f,.48f,.085f),(.44f,-.72f,.077f)})
            {
                var target=b.center+Vector3.Scale(b.extents,new Vector3(lateral*outward,.68f,fore));
                var seat=shell.Where(p=>seats.All(prior=>(p-prior).sqrMagnitude>.052f*.052f))
                    .OrderBy(p=>(p-target).sqrMagnitude).First();
                seats.Add(seat);
                var axis=new Vector3(.80f*outward,1f,fore*.8f).normalized;
                var rotate=Quaternion.FromToRotation(Vector3.down,axis);
                var fit=Matrix4x4.TRS(seat-axis*.014f,rotate,new Vector3(.69f,1,.69f)*(length/size.size.y));
                var v=original.Select(p=>fit.MultiplyPoint3x4(p-basePoint)).ToArray();
                var mesh=new Mesh { vertices=v,triangles=tri,normals=n.Select(fit.inverse.transpose.MultiplyVector).Select(p=>p.normalized).ToArray(),
                    uv=Enumerable.Repeat(new Vector2(14.5f/16,14.5f/16),v.Length).ToArray() };
                Skin(a,mesh,SpikeName+"_"+side+"_"+seats.Count,plate,new[]{mount},
                    Enumerable.Repeat(new BoneWeight{weight0=1},v.Length).ToArray(),temporary);
            }
        }
    }

    static GameObject BareBody(Material plate,Material visor,List<Object> temporary)
    {
        var body=Object.Instantiate(Need<GameObject>(Knights+"FantasyKnights_03.prefab"));
        try
        {
            body.name="PaleRegentKnight"; var a=Rig(body); a.runtimeAnimatorController=null;
            var stock=Outfit(body); stock.sharedMaterial=plate;
            ReplaceBackCloth(stock,temporary);
            DressVisor(a,stock,visor,temporary);
            return body;
        }
        catch { Object.DestroyImmediate(body); throw; }
    }

    static IEnumerable<Vector3> BladePoints(Transform w) => w.GetComponentsInChildren<MeshFilter>()
        .SelectMany(m=>m.sharedMesh.vertices.Select(m.transform.TransformPoint));
    static float BladeReach(Transform w, Vector3 fist) => BladePoints(w).Max(p=>Vector3.Distance(p,fist));
    static (Vector3 tip,Vector3 edge) BladeAxes(Transform w)
    {
        var v=BladePoints(w).Select(w.InverseTransformPoint).ToArray();
        var tip=v.OrderByDescending(p=>Mathf.Abs(p.y)).First();
        var blade=BoundsOf(v.Where(p=>p.y/tip.y>0.45f));
        return (tip,blade.size.x>blade.size.z ? Vector3.right : Vector3.forward);
    }
    static float SweepRoll(GameObject probe,Library.ClipEntry sweep)
    {
        var w=Named(probe,"GM_Weapon"); var a=Rig(probe); var (tip,edge)=BladeAxes(w);
        float frame=1f/Mathf.Max(1,sweep.clip.frameRate);
        Pose(a,sweep,Mathf.Max(0,sweep.hit-frame)); var before=w.TransformPoint(tip);
        Pose(a,sweep,Mathf.Min(sweep.clip.length,sweep.hit+frame)); var after=w.TransformPoint(tip);
        Pose(a,sweep,sweep.hit);
        var travel=Vector3.ProjectOnPlane(after-before,w.up);
        if (travel.sqrMagnitude<0.000001f) throw new InvalidDataException("Insufficient transverse blade travel at l_sweep contact");
        // Either cutting edge can lead. The smallest roll around the shaft keeps both hand positions.
        float roll=Vector3.SignedAngle(w.TransformDirection(edge),travel,w.up);
        return Mathf.Repeat(roll+90f,180f)-90f;
    }
    static void FitBlade(Animator a,float visualScale,Material mat)
    {
        var sword=Need<GameObject>(Sword);
        GMCoreBuild.SeatEnemySword(a,sword,out var seat,out var rotation,out string info);
        GMCoreBuild.EnemyGrip(a,out var fist,out _);
        var hand=a.GetBoneTransform(HumanBodyBones.RightHand);
        var w=Object.Instantiate(sword,hand,false).transform; w.name="GM_Weapon";
        w.localPosition=seat; w.localRotation=rotation;
        float factor=Reach/(visualScale*BladeReach(w,hand.TransformPoint(fist)));
        w.localScale*=factor; w.localPosition=fist+factor*(seat-fist);
        var grip=new GameObject("RegentGrip").transform; grip.SetParent(hand,false); grip.localPosition=fist;
        if (!mat.GetTexture("_EmissionMap")) throw new InvalidDataException("Missing Regent blade edge mask");
        foreach(var mr in w.GetComponentsInChildren<MeshRenderer>()) mr.sharedMaterials=Enumerable.Repeat(mat,mr.sharedMaterials.Length).ToArray();
        foreach(var c in w.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        Debug.Log($"[R36Regent] {info}; grip-centred sword scale {factor:F4}");
    }

    static GameObject WrapKnight(Library lib,GameObject source,out float yaw,Material previewBlade=null)
    {
        var root=new GameObject("GM_PaleRegent");
        try
        {
            var marker=new GameObject(Battle.RegentKnightMarker).transform; marker.SetParent(root.transform,false);
            var body=Object.Instantiate(source,marker,false); body.name="model";
            var a=Rig(body); var idle=Clip(lib,"l_idle"); var probe=Object.Instantiate(root); float scale;
            try
            {
                yaw=-GMCoreBuild.MeasureYaw(Rig(probe),probe.transform,Clip(lib,"e_walk").clip);
                probe.transform.localScale=Vector3.one*RootScale;
                probe.transform.Find(Battle.RegentKnightMarker).localScale=Vector3.one*(StartScale/RootScale);
                Pose(Rig(probe),idle,idle.clip.length*0.32f);
                scale=StartScale*CrownHeight/Crown(probe);
                if (!(scale>0 && scale<5)) throw new InvalidDataException("Invalid crown calibration "+scale);
            }
            finally { Object.DestroyImmediate(probe); }
            FitBlade(a,scale,previewBlade ? previewBlade : Need<Material>(Art+"BlackenedKing_Blade.mat"));
            body.transform.localRotation=Quaternion.Euler(0,yaw,0);
            marker.localScale=Vector3.one*(scale/RootScale);
            var swing=Object.Instantiate(root);
            try { Named(root,"GM_Weapon").Rotate(Vector3.up,SweepRoll(swing,Clip(lib,"l_sweep")),Space.Self); }
            finally { Object.DestroyImmediate(swing); }
            return root;
        }
        catch { Object.DestroyImmediate(root); throw; }
    }

    static void BuildKnight(Library lib,Library.Model m,Library.Model old)
    {
        var body=BareBody(m.normal,m.normals[2],null);
        GameObject root=null,probe=null,oldProbe=null;
        var fittings=new List<Object>();
        try
        {
            DressPauldrons(Rig(body),Outfit(body),m.normal,fittings);
            root=WrapKnight(lib,body,out m.yawFix);
            var report=new List<string>();
            var blocked=ShoulderClearance(root,lib,report,false);
            var equipped=new List<string>();
            foreach (var side in new[]{"l","r"})
            {
                var sideName=SpikeName+"_"+side+"_";
                foreach (var spike in Spikes(body).Where(r=>r.name.StartsWith(sideName,StringComparison.Ordinal)).OrderBy(r=>r.name))
                {
                    if (blocked.Contains(spike.name) || equipped.Count(s=>s.StartsWith(sideName,StringComparison.Ordinal))==2)
                    { Object.DestroyImmediate(spike.gameObject); continue; }
                    spike.sharedMesh=Store(Object.Instantiate(spike.sharedMesh),spike.name);
                    equipped.Add(spike.name);
                }
            }
            report.Add("Equipped pauldron points: "+string.Join(", ",equipped));
            var selected=ChooseBack(lib,root,m.normals[1],report);
            Debug.Log("[R36Regent] "+string.Join("\n",report));
            if (equipped.Count==0) throw new InvalidDataException("No fang cleared both guard silhouettes and the sword in all three attacks. See the seat measurements above.");
            AttachBack(body,selected,m.normals[1],null);
            Save(body,Body);
            // Use the same published source for the Library wrapper and the calibrated sword seat.
            Object.DestroyImmediate(root); root=WrapKnight(lib,Need<GameObject>(Body),out m.yawFix);
            var idle=Clip(lib,"l_idle"); probe=Object.Instantiate(root); oldProbe=Object.Instantiate(old.prefab);
            foreach (var go in new[]{oldProbe,probe})
            {
                go.transform.localScale=Vector3.one*RootScale; Pose(Rig(go),idle,idle.clip.length*.32f);
            }
            float crown=Crown(probe),tip=BladeReach(Named(probe,"GM_Weapon"),Named(probe,"RegentGrip").position);
            string measured=$"old crown/top {Crown(oldProbe):F3} m, shoulder {Shoulder(oldProbe):F3} m; knight crown {crown:F3} m, shoulder {Shoulder(probe):F3} m, grip to tip {tip:F3} m";
            if (Mathf.Abs(crown-CrownHeight)>.025f || Mathf.Abs(tip-Reach)>.025f) throw new InvalidDataException(measured);
            Debug.Log("[R36Regent] "+measured);
            m.height=SkinBounds(root).size.y; m.prefab=Save(root,Wrapper);
            m.smrSet=m.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r=>m.normals.IndexOf(r.sharedMaterial)).ToArray();
            var slots=Enumerable.Repeat(0,1+equipped.Count).Concat(selected==Back.D ? new[]{2} : new[]{1,2});
            if (!m.smrSet.OrderBy(i=>i).SequenceEqual(slots))
                throw new InvalidDataException("Missing material state set for "+selected);
            Debug.Log("[R36Regent] "+AuditOutfit(m.prefab,m.normal));
        }
        finally
        {
            if (probe) Object.DestroyImmediate(probe); if (oldProbe) Object.DestroyImmediate(oldProbe);
            if (root) Object.DestroyImmediate(root); Object.DestroyImmediate(body);
            foreach (var mesh in fittings) Object.DestroyImmediate(mesh);
        }
    }

    public static void Build()
    {
        var lib=Need<Library>(LibPath);
        var current=lib.models.SingleOrDefault(x=>x.key==Key);
        bool stock=current?.prefab && !current.prefab.transform.Find(Battle.RegentKnightMarker);
        var old=stock ? current : lib.models.SingleOrDefault(x=>x.key==Old);
        if (old==null || !old.prefab || old.prefab.transform.Find(Battle.RegentKnightMarker))
            throw new InvalidDataException("Missing dressed round-35 Regent for measurement and fallback");
        Folder(Art.TrimEnd('/'));
        var m=OutfitMaterials(old); BuildKnight(lib,m,old);
        // BuildModel hard-codes Core/Generated asset paths. Derive its state sets and reuse its seat and yaw
        // in this lane instead. The original Core prefab and its materials stay the Colossus fallback.
        Replace(lib,m);
        if (stock) { old.key=Old; Replace(lib,old); }
        EditorUtility.SetDirty(lib); AssetDatabase.SaveAssetIfDirty(lib);
        typeof(Library).GetField("modelMap",BindingFlags.Instance|BindingFlags.NonPublic)?.SetValue(lib,null);
    }
    static void Replace(Library lib,Library.Model m)
    {
        int i=lib.models.FindIndex(x=>x.key==m.key);
        if (i<0) lib.models.Add(m); else lib.models[i]=m;
    }
    public static void Player()
    {
        Build(); Directory.CreateDirectory(ExeDir); GMCoreBuild.BuildExe(false,ExeDir+"/Gravemarch.exe");
    }

    static Transform Named(GameObject root,string name) => root.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
    static readonly string[] Order = { "Hero",Old,Key,"PaleWarden","PaleChampion","Lord" };
    static readonly string[] FigureNames = { "Hero","Old Regent","Blackened King","Warden","Champion","Lord" };
    static readonly string[] StateNames = { "Normal","Tell","Flash","Frost","Fade","Enraged" };
    static float Size(string id) => id switch {
        Old or Key => RootScale, "PaleWarden" => EnemyKind.PaleWarden.scale,
        "PaleChampion" => EnemyKind.Champion.scale, "Lord" => EnemyKind.Lord.scale, _ => 1f };
    static GameObject Figure(Library lib,string id,Transform row)
    {
        if (id!="Hero")
        {
            var model=lib.models.Single(m=>m.key==id);
            var go=Object.Instantiate(model.prefab,row,false);
            // Use the same normal slots and renderer order as Enemy.Setup. Keep the attached weapons' own materials.
            int bodyIndex=0;
            foreach(var skin in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool prop=false;
                for (var t=skin.transform;t && t!=go.transform;t=t.parent)
                    if (t.name.StartsWith("GM_Weapon") || t.name.StartsWith("GM_Bow") || t.name.StartsWith("GM_Extra")) { prop=true; break; }
                if (prop) continue;
                skin.sharedMaterials=Enumerable.Repeat(model.Pick(0,bodyIndex++),skin.sharedMaterials.Length).ToArray();
                skin.updateWhenOffscreen=true;
            }
            return go;
        }
        var root=new GameObject("Hero"); root.transform.SetParent(row,false);
        var h=HeroBody.Create(root.transform,new HeroLook());
        foreach(var slot in new[]{ HeroBody.Look.Helm,HeroBody.Look.Armour,HeroBody.Look.Gloves,HeroBody.Look.Boots })
            if (!h.ApplyGear(slot,slot.ToString().ToLowerInvariant()+"_C",GearLooks.Lordly,Domain.Frost))
                throw new InvalidDataException("Missing hero comparison gear "+slot);
        return root;
    }
    static void GripProof(GameObject go,Animator a)
    {
        var g=a.gameObject.AddComponent<TwoHandGrip>();
        g.gap=0.22f; g.Set(Named(go,"GM_Weapon"),a.GetBoneTransform(HumanBodyBones.RightHand),
            a.GetBoneTransform(HumanBodyBones.LeftHand),a); g.weight=1;
        typeof(TwoHandGrip).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(g,null);
        Object.DestroyImmediate(g);
    }
    static void Measure(GameObject go,string id,Bounds b,List<string> report)
    {
        string line=$"{id}: world body height {b.size.y:F3} m, crown/top {b.max.y-go.transform.position.y:F3} m above root, shoulder {Shoulder(go):F3} m above root, sole {b.min.y-go.transform.position.y:F3} m.";
        if (id==Key || id==Old)
        {
            var w=Named(go,"GM_Weapon"); Vector3 grip;
            if (id==Key) grip=Named(go,"RegentGrip").position;
            else
            {
                var a=Rig(go); GMCoreBuild.EnemyGrip(a,out var seat,out _);
                grip=a.GetBoneTransform(HumanBodyBones.RightHand).TransformPoint(seat);
            }
            line+=$" Grip to tip {BladeReach(w,grip):F3} m. TwoHandGrip residual {TwoHandGrip.LastError:F3} m.";
            if (id==Key)
            {
                if (Mathf.Abs(BladeReach(w,grip)-Reach)>0.025f) throw new InvalidDataException(line);
                line+=$" Visual scale {go.transform.Find(Battle.RegentKnightMarker).lossyScale.y:F4}.";
            }
        }
        report.Add(line);
    }

    static SkinnedMeshRenderer Cloth(GameObject go) => go.GetComponentsInChildren<SkinnedMeshRenderer>()
        .SingleOrDefault(r=>r.name=="RegentCape");

    static string WalkKey() => EnemyKind.Colossus.With("regent","The Pale Regent",new[]{Key},RootScale).walkClip;
    static float PoseBack(GameObject go,Library.ClipEntry clip,float fraction)
    {
        float t=clip.key=="l_sweep" ? clip.hit : clip.clip.length*fraction;
        if (t<0) throw new InvalidDataException("Missing contact in "+clip.key);
        var a=Rig(go); Pose(a,clip,t);
        if (clip.key=="l_idle" || clip.key=="l_sweep") GripProof(go,a);
        return t;
    }

    // Maximum of the exact nearest *drawn body vertex* distances, in world metres. Use
    // the same tagged lip at every pose. Hidden stock drape vertices cannot count as armour.
    static float CollarGap(SkinnedMeshRenderer cape,Vector3[] points,SkinnedMeshRenderer stock)
    {
        var armour=DrawnSkin(stock).ToArray(); var seam=cape.sharedMesh.uv2;
        if (seam.Length!=points.Length || !seam.Any(p=>p.x>.5f)) throw new InvalidDataException("Missing measured collar");
        float worst=0f;
        for (int i=0;i<points.Length;i++)
        {
            if (seam[i].x<.5f) continue;
            float nearest=float.PositiveInfinity;
            foreach (var p in armour) nearest=Mathf.Min(nearest,(p-points[i]).sqrMagnitude);
            worst=Mathf.Max(worst,nearest);
        }
        return Mathf.Sqrt(worst);
    }

    static Back ChooseBack(Library lib,GameObject template,Material mat,List<string> report,bool compare=false)
    {
        var selected=CapeChoice;
        if (!compare && selected!=Back.Auto) { report.Add("Explicit back-piece choice "+selected); return selected; }
        var walk=WalkKey(); Back best=Back.D; float bestGap=float.PositiveInfinity;
        foreach (var back in Candidates)
        {
            if (back==Back.D)
            {
                report.Add("D  Back plate and rear tabard. Guard, sweep, mid-walk and mid-fall: collar gap and cloth clearance N/A. No hem emitter.");
                continue;
            }
            var meshCopies=new List<Object>(); var go=Object.Instantiate(template);
            try
            {
                AttachBack(go,back,mat,meshCopies); go.transform.localScale=Vector3.one*RootScale;
                var cape=Cloth(go); var stock=Outfit(go); var a=Rig(go);
                float maxGap=0f, minY=float.PositiveInfinity;
                foreach (var (key,fraction,label) in new[]{("l_idle",.32f,"guard"),("l_sweep",0f,"sweep contact"),
                    (walk,.5f,"mid-walk"),("e_death_b",.5f,"mid-fall backward"),("e_death_f",.5f,"mid-fall forward")})
                {
                    var clip=Clip(lib,key); float t=PoseBack(go,clip,fraction); var p=WorldSkin(cape);
                    float gap=CollarGap(cape,p,stock),y=BoundsOf(p).min.y-go.transform.position.y;
                    report.Add($"{back}  {label}  {key} @ {t:F3} s  max collar gap {gap:F4} m  lowest cloth {y:F4} m");
                    maxGap=Mathf.Max(maxGap,gap); minY=Mathf.Min(minY,y);
                }
                // The middle frame alone can miss the trailing hem crossing the floor. Include
                // the full equipped walk, sweep and both directional falls, including held ends.
                foreach (var key in new[]{walk,"l_sweep","e_death_b","e_death_f"})
                {
                    var c=Clip(lib,key); int count=Mathf.Max(1,Mathf.CeilToInt(c.clip.length*c.clip.frameRate));
                    float floor=float.PositiveInfinity,phase=0;
                    for (int i=0;i<=count;i++)
                    {
                        float t=c.clip.length*i/count; Pose(a,c,t);
                        float y=BoundsOf(WorldSkin(cape)).min.y-go.transform.position.y;
                        if (y<floor) { floor=y; phase=t; }
                    }
                    minY=Mathf.Min(minY,floor);
                    report.Add($"{back}  {key}  minimum ground clearance {floor:F4} m at {phase:F3} s across {count+1} samples");
                }
                bool pass=maxGap<.03f && minY>=0f;
                report.Add($"{back}  {(pass ? "PASS" : "FAIL")}  worst gap {maxGap:F4} m  lowest cloth {minY:F4} m");
                // Within 1 mm prefer the outfit's own cloth over the donor.
                if (pass && maxGap<bestGap-.001f) { best=back; bestGap=maxGap; }
            }
            finally { Object.DestroyImmediate(go); foreach (var mesh in meshCopies) Object.DestroyImmediate(mesh); }
        }
        var choice=selected==Back.Auto ? best : selected;
        report.Add($"Measured recommendation {best}. Builder switch {CapeChoice}. Selected {choice}.");
        return choice;
    }

    static void MeasureCape(GameObject go,string pose,List<string> report)
    {
        var skin=Cloth(go);
        if (!skin) { report.Add("D in "+pose+": back plate and tabard, no collar or hem."); return; }
        var vs=WorldSkin(skin); var marks=skin.sharedMesh.uv2; var a=Rig(go);
        if (marks.Length!=vs.Length || !marks.Any(m=>m.x>.5f))
        {
            report.Add($"Legacy cape in {pose}. Lowest hem {BoundsOf(vs).min.y-go.transform.position.y:F3} m. Pass 4 collar markers require R36Regent.Build.");
            return;
        }
        string Section(bool collar,HumanBodyBones left,HumanBodyBones right)
        {
            var l=a.GetBoneTransform(left).position; var r=a.GetBoneTransform(right).position;
            var mid=(l+r)*.5f; var side=(r-l).normalized;
            var section=vs.Where((v,i)=>collar ? marks[i].x>.5f : marks[i].y<=.15f).ToArray();
            var anatomy=section.Select(v=>Vector3.Dot(v-mid,side)).ToArray(); var rear=BoundsOf(section);
            return $"rear offset {rear.center.x-mid.x:F3} m, width {rear.size.x:F3} m, anatomical offset {(anatomy.Min()+anatomy.Max())*.5f:F3} m";
        }
        var bounds=BoundsOf(vs);
        report.Add($"Cape in {pose}. Lowest hem {bounds.min.y-go.transform.position.y:F3} m. Max collar gap {CollarGap(skin,vs,Outfit(go)):F4} m. "+
            $"Collar ({Section(true,HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm)}). Hem ({Section(false,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg)}).");
    }

    static void WalkClearance(GameObject go,Library lib,List<string> report)
    {
        var probe=Object.Instantiate(go);
        try
        {
            var kind=EnemyKind.Colossus.With("regent","The Pale Regent",new[]{Key},RootScale);
            var walk=Clip(lib,kind.walkClip); var a=Rig(probe);
            var cape=Named(probe,"RegentCape").GetComponent<SkinnedMeshRenderer>();
            float min=float.PositiveInfinity, phase=0;
            for(int i=0;i<24;i++)
            {
                float t=i/24f; Pose(a,walk,t*walk.clip.length);
                float y=BoundsOf(WorldSkin(cape)).min.y-probe.transform.position.y;
                if (y<min) { min=y; phase=t; }
            }
            report.Add($"Cape in {walk.key}. Minimum hem clearance across 24 walk samples {min:F3} m at {phase:P0} of the cycle.");
            if (min<=0) report.Add("CHECK: cape intersects the floor during the walk.");
        }
        finally { Object.DestroyImmediate(probe); }
    }

    // round 36 (owner note 10): boxes only cull distant triangles. The reported gap
    // is between the two drawn surfaces, including the weapon's pommel and crossguard.
    readonly struct Face
    {
        public readonly Vector3 a,b,c,normal;
        public readonly Bounds bounds;
        public Face(Vector3 a,Vector3 b,Vector3 c)
        {
            this.a=a; this.b=b; this.c=c; normal=Vector3.Cross(b-a,c-a);
            var box=new Bounds(); box.SetMinMax(Vector3.Min(a,Vector3.Min(b,c)),Vector3.Max(a,Vector3.Max(b,c)));
            bounds=box;
        }
        bool InsideProjection(Vector3 p) => normal.sqrMagnitude>1e-16f &&
            Vector3.Dot(normal,Vector3.Cross(b-a,p-a))>=0 && Vector3.Dot(normal,Vector3.Cross(c-b,p-b))>=0 &&
            Vector3.Dot(normal,Vector3.Cross(a-c,p-c))>=0;
        public bool CrossedBy(Vector3 s,Vector3 t)
        {
            float ds=Vector3.Dot(s-a,normal),dt=Vector3.Dot(t-a,normal);
            return ds*dt<=0 && ds!=dt && InsideProjection(Vector3.LerpUnclamped(s,t,ds/(ds-dt)));
        }
        public float PointSq(Vector3 p)
        {
            if (!InsideProjection(p)) return Mathf.Min(PointEdgeSq(p,a,b),Mathf.Min(PointEdgeSq(p,b,c),PointEdgeSq(p,c,a)));
            float plane=Vector3.Dot(p-a,normal);
            return plane*plane/normal.sqrMagnitude;
        }
    }
    static float PointEdgeSq(Vector3 p,Vector3 a,Vector3 b)
    {
        var d=b-a;
        return (p-a-d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(1e-20f,d.sqrMagnitude))).sqrMagnitude;
    }
    static float EdgeEdgeSq(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        var u=b-a; var v=d-c; var r=a-c; float uu=u.sqrMagnitude,vv=v.sqrMagnitude;
        if (uu<1e-14f) return PointEdgeSq(a,c,d);
        if (vv<1e-14f) return PointEdgeSq(c,a,b);
        float uv=Vector3.Dot(u,v),ur=Vector3.Dot(u,r),vr=Vector3.Dot(v,r),det=uu*vv-uv*uv;
        float s=det>1e-7f*uu*vv ? Mathf.Clamp01((uv*vr-vv*ur)/det) : 0;
        float t=Mathf.Clamp01((uv*s+vr)/vv);
        s=Mathf.Clamp01((uv*t-ur)/uu);
        return (r+s*u-t*v).sqrMagnitude;
    }
    static float FaceGapSq(in Face x,in Face y)
    {
        if (x.CrossedBy(y.a,y.b) || x.CrossedBy(y.b,y.c) || x.CrossedBy(y.c,y.a) ||
            y.CrossedBy(x.a,x.b) || y.CrossedBy(x.b,x.c) || y.CrossedBy(x.c,x.a)) return 0;
        float vx=Mathf.Min(x.PointSq(y.a),Mathf.Min(x.PointSq(y.b),x.PointSq(y.c)));
        float vy=Mathf.Min(y.PointSq(x.a),Mathf.Min(y.PointSq(x.b),y.PointSq(x.c)));
        float Across(Vector3 a,Vector3 b,Face f) => Mathf.Min(EdgeEdgeSq(a,b,f.a,f.b),
            Mathf.Min(EdgeEdgeSq(a,b,f.b,f.c),EdgeEdgeSq(a,b,f.c,f.a)));
        return Mathf.Min(Mathf.Min(vx,vy),Mathf.Min(Across(x.a,x.b,y),Mathf.Min(Across(x.b,x.c,y),Across(x.c,x.a,y))));
    }
    static float BoxGapSq(Bounds a,Bounds b)
    {
        var gap=Vector3.Max(Vector3.zero,Vector3.Max(a.min-b.max,b.min-a.max));
        return gap.sqrMagnitude;
    }
    static void CheckHelmOutline(GameObject probe,Animator a,SkinnedMeshRenderer[] spikes,HashSet<string> excluded,List<string> report)
    {
        var stock=Outfit(probe); var onHead=HeadVertices(stock,a.GetBoneTransform(HumanBodyBones.Head));
        var world=WorldSkin(stock); var ids=stock.sharedMesh.triangles;
        foreach (var (view,pitch,yaw) in new[]{("front",4f,0f),("high",57f,18f)})
        {
            var rotation=Quaternion.Inverse(Quaternion.Euler(pitch,180,0))*Quaternion.Euler(0,yaw,0);
            Vector3 Project(Vector3 p) { var v=rotation*p; v.z=0; return v; }
            var v=world.Select(Project).ToArray(); var helm=new List<Face>();
            for (int i=0;i<ids.Length;i+=3)
                if (onHead[ids[i]] && onHead[ids[i+1]] && onHead[ids[i+2]])
                    helm.Add(new Face(v[ids[i]],v[ids[i+1]],v[ids[i+2]]));
            if (helm.Count==0) throw new InvalidDataException("Missing helmet silhouette in "+view);
            foreach (var spike in spikes)
            {
                var p=WorldSkin(spike).Select(Project).ToArray(); var tri=spike.sharedMesh.triangles;
                float gap=float.PositiveInfinity;
                for (int i=0;i<tri.Length && gap>0;i+=3)
                {
                    var tooth=new Face(p[tri[i]],p[tri[i+1]],p[tri[i+2]]);
                    foreach (var face in helm)
                        if (BoxGapSq(face.bounds,tooth.bounds)<gap) gap=Mathf.Min(gap,FaceGapSq(face,tooth));
                }
                report.Add($"Guard {view}, {spike.name} to projected helm outline {Mathf.Sqrt(gap):F4} m.");
                if (gap<1e-8f) excluded.Add(spike.name);
            }
        }
    }
    sealed class RigidSurface
    {
        public readonly Transform joint;
        public readonly Face[] faces;
        public Bounds bounds;
        readonly Vector3[] local,world;
        readonly int[] ids;
        public RigidSurface(Transform joint,Mesh mesh,Matrix4x4 bind)
        {
            this.joint=joint; local=mesh.vertices.Select(bind.MultiplyPoint3x4).ToArray();
            world=new Vector3[local.Length]; ids=mesh.triangles; faces=new Face[ids.Length/3];
        }
        public void Sample()
        {
            var matrix=joint.localToWorldMatrix;
            for (int i=0;i<local.Length;i++) world[i]=matrix.MultiplyPoint3x4(local[i]);
            for (int i=0;i<faces.Length;i++) faces[i]=new Face(world[ids[3*i]],world[ids[3*i+1]],world[ids[3*i+2]]);
            var box=faces[0].bounds;
            for (int i=1;i<faces.Length;i++) box.Encapsulate(faces[i].bounds);
            bounds=box;
        }
        public float GapSq(RigidSurface sword,float best)
        {
            if (BoxGapSq(bounds,sword.bounds)>=best) return best;
            foreach (ref readonly var blade in sword.faces.AsSpan())
            {
                if (BoxGapSq(bounds,blade.bounds)>=best) continue;
                foreach (ref readonly var tooth in faces.AsSpan())
                {
                    if (BoxGapSq(tooth.bounds,blade.bounds)>=best) continue;
                    best=Mathf.Min(best,FaceGapSq(tooth,blade));
                    if (best<=0) return 0;
                }
            }
            return best;
        }
    }
    static HashSet<string> ShoulderClearance(GameObject go,Library lib,List<string> report,bool published)
    {
        var failed=new HashSet<string>(); var probe=Object.Instantiate(go);
        try
        {
            probe.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            probe.transform.localScale=Vector3.one*RootScale;
            var a=Rig(probe); var w=Named(probe,"GM_Weapon");
            var swords=w.GetComponentsInChildren<MeshFilter>().Select(m=>new RigidSurface(m.transform,m.sharedMesh,Matrix4x4.identity)).ToArray();
            var spikes=Spikes(probe);
            var teeth=spikes.Select(r=>new RigidSurface(r.rootBone,r.sharedMesh,r.sharedMesh.bindposes[0])).ToArray();
            if (swords.Length==0 || teeth.Length==0) throw new InvalidDataException("Missing weapon or pauldron points");
            var grip=a.gameObject.AddComponent<TwoHandGrip>(); grip.gap=.22f;
            grip.Set(w,a.GetBoneTransform(HumanBodyBones.RightHand),a.GetBoneTransform(HumanBodyBones.LeftHand),a); grip.weight=1;
            var solve=(Action)typeof(TwoHandGrip).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).CreateDelegate(typeof(Action),grip);
            var guard=Clip(lib,"l_idle"); Pose(a,guard,guard.clip.length*.32f); solve();
            CheckHelmOutline(probe,a,spikes,failed,report);
            foreach (string key in new[]{"l_sweep","l_leap","l_cleave"})
            {
                var clip=Clip(lib,key);
                var best=Enumerable.Repeat(float.PositiveInfinity,teeth.Length).ToArray();
                var when=new float[teeth.Length]; int samples=0;
                var graph=PlayableGraph.Create("Pauldron clearance "+key);
                try
                {
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var p=AnimationClipPlayable.Create(graph,clip.clip); p.SetSpeed(0);
                    AnimationPlayableOutput.Create(graph,"pose",a).SetSourcePlayable(p); graph.Play(); graph.Evaluate(0);
                    bool Sample(float t,bool findNear=false)
                    {
                        p.SetTime(t); graph.Evaluate(0); solve(); samples++;
                        foreach (var sword in swords) sword.Sample();
                        bool near=false;
                        for (int j=0;j<teeth.Length;j++)
                        {
                            if (best[j]==0) continue;
                            teeth[j].Sample(); float gap=findNear ? Mathf.Max(best[j],.08f*.08f) : best[j];
                            foreach (var sword in swords) gap=teeth[j].GapSq(sword,gap);
                            if (gap<best[j]) { best[j]=gap; when[j]=t; }
                            near|=gap<.08f*.08f;
                        }
                        return near;
                    }
                    // Cover every authored frame and both endpoints. Refine both sides of
                    // every close pass, including a second local minimum elsewhere in a clip.
                    int subframes=Mathf.Max(4,Mathf.CeilToInt(240f/clip.clip.frameRate));
                    float step=1f/(clip.clip.frameRate*subframes);
                    int count=Mathf.CeilToInt(clip.clip.length/step);
                    var refine=new SortedSet<int>();
                    for (int i=0;i<=count;i++)
                    {
                        if (!Sample(Mathf.Min(i*step,clip.clip.length),true)) continue;
                        if (i>0) refine.Add(i-1);
                        if (i<count) refine.Add(i);
                    }
                    if (clip.hit>=0 && clip.hit<=clip.clip.length) Sample(clip.hit);
                    foreach (float nearest in when)
                    {
                        int interval=Mathf.FloorToInt(nearest/step);
                        if (interval>0) refine.Add(interval-1);
                        if (interval<count) refine.Add(interval);
                    }
                    foreach (int interval in refine)
                        for (int j=1;j<8;j++) Sample(Mathf.Min((interval+j/8f)*step,clip.clip.length));
                }
                finally { graph.Destroy(); }
                int closest=Array.IndexOf(best,best.Min());
                report.Add($"{key} full sword to pauldron points: minimum {Mathf.Sqrt(best[closest]):F5} m at {when[closest]:F5} s ({spikes[closest].name}, {samples} post-grip poses).");
                for (int j=0;j<teeth.Length;j++)
                {
                    string entry=$"{key} {spikes[j].name}: {Mathf.Sqrt(best[j]):F5} m at {when[j]:F5} s";
                    report.Add("  "+entry);
                    if (best[j]>=MinSpikeGap*MinSpikeGap) continue;
                    failed.Add(spikes[j].name);
                    if (published) report.Add("CHECK: equipped point below 0.010 m. "+entry);
                }
            }
            return failed;
        }
        finally { Object.DestroyImmediate(probe); }
    }

    static IEnumerable<Vector3> VisiblePoints(GameObject go)
    {
        foreach(var r in go.GetComponentsInChildren<Renderer>().Where(r=>r.enabled))
        {
            if (r is SkinnedMeshRenderer skin)
                foreach(var p in DrawnSkin(skin)) yield return p;
            else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
                foreach(var p in mf.sharedMesh.vertices) yield return r.transform.TransformPoint(p);
        }
    }

    // The winner of the nearest-vertex check must actually belong to the head or a head attachment.
    // A crouching retargeted rig does not have a fixed world-space search radius.
    static bool[] HeadVertices(SkinnedMeshRenderer skin,Transform head)
    {
        var mesh=skin.sharedMesh; var selected=new bool[mesh.vertexCount];
        var onHead=skin.bones.Select(b=>b && (b==head || b.IsChildOf(head))).ToArray();
        var counts=mesh.GetBonesPerVertex(); var weights=mesh.GetAllBoneWeights();
        for (int i=0,j=0;i<counts.Length;i++)
        {
            float headWeight=0;
            for (int k=0;k<counts[i];k++,j++)
            {
                var w=weights[j]; if (onHead[w.boneIndex]) headWeight+=w.weight;
            }
            selected[i]=headWeight>=0.5f;
        }
        return selected;
    }
    static IEnumerable<Vector3> HeadPoints(SkinnedMeshRenderer skin,Transform head)
    {
        var selected=HeadVertices(skin,head);
        return WorldSkin(skin).Where((p,i)=>selected[i]);
    }
    static D.Bitmap RenderPanel(Camera cam,List<(string text,Vector3 at)> labels)
    {
        const int width=3200,height=960;
        var prev=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var sheet=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            cam.targetTexture=rt;
            // Warm the actual row at its capture resolution before readback, including the first editor frame.
            cam.Render(); cam.Render(); cam.Render(); RenderTexture.active=rt;
            sheet.ReadPixels(new Rect(0,0,width,height),0,0); sheet.Apply();
            using var bytes=new MemoryStream(sheet.EncodeToPNG());
            using var shot=D.Image.FromStream(bytes);
            using var labeled=new D.Bitmap(width,height+54);
            using var g=D.Graphics.FromImage(labeled);
            g.Clear(D.Color.FromArgb(55,42,34)); g.DrawImageUnscaled(shot,0,0);
            using var font=new D.Font("Segoe UI",24,D.FontStyle.Regular,D.GraphicsUnit.Pixel);
            using var format=new D.StringFormat { Alignment=D.StringAlignment.Center,LineAlignment=D.StringAlignment.Center };
            g.TextRenderingHint=D.Text.TextRenderingHint.AntiAliasGridFit;
            foreach(var label in labels)
            {
                float half=g.MeasureString(label.text,font).Width*0.5f+4;
                float x=Mathf.Clamp(cam.WorldToViewportPoint(label.at).x*width,half,width-half);
                g.DrawString(label.text,font,D.Brushes.White,new D.PointF(x,height+27),format);
            }
            g.Flush();
            return (D.Bitmap)labeled.Clone();
        }
        finally { cam.targetTexture=null; RenderTexture.active=prev; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(sheet); }
    }
    static void MaterialPose(GameObject go,Library lib,int pose,List<Object> temp)
    {
        var m=lib.models.Single(x=>x.key==Key); var skins=go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for(int i=0;i<skins.Length;i++)
        {
            var mat=m.Pick(pose==2 ? 2 : pose==4 ? 3 : 0,i);
            if (pose==4)
            {
                mat=new Material(mat); temp.Add(mat);
                var color=mat.GetColor("_BaseColor"); color.a=0.38f; mat.SetColor("_BaseColor",color);
            }
            if (pose==5 && skins[i].name=="RegentVisor")
            {
                mat=new Material(mat); temp.Add(mat);
                mat.SetTexture("_BaseMap",Texture2D.whiteTexture); mat.SetTexture("_EmissionMap",Texture2D.whiteTexture);
                mat.SetColor("_BaseColor",Battle.RegentMagenta); mat.SetColor("_EmissionColor",Battle.RegentMagenta*2);
            }
            skins[i].sharedMaterial=mat;
            if (pose==3)
            {
                if (!lib.frostSkin) throw new InvalidDataException("Missing runtime FrostSkin overlay");
                skins[i].sharedMaterials=new[]{mat,lib.frostSkin};
                var block=new MaterialPropertyBlock(); block.SetFloat("_Amount",1f);
                Battle.RegentFrost(block,skins[i].name=="RegentCape");
                skins[i].SetPropertyBlock(block,1);
            }
        }
        foreach(var edge in Named(go,"GM_Weapon").GetComponentsInChildren<MeshRenderer>())
        {
            if (pose==4) edge.enabled=false;
            if (pose!=1 && pose!=5) continue;
            var bright=new Material(edge.sharedMaterial); temp.Add(bright);
            bright.SetColor("_EmissionColor",(pose==5 ? Battle.RegentMagenta : bright.GetColor("_EmissionColor"))*2.2f);
            edge.sharedMaterial=bright;
        }
    }
    static D.Bitmap Sheet(Library lib,Camera cam,Material ink,string label,float pitch,float yaw,string attack,bool black,List<string> report)
    {
        var temp=new List<Object>(); var row=new GameObject(label+" lineup");
        try
        {
            float next=0f;
            var labels=new List<(string text,Vector3 at)>();
            var points=new List<Vector3>();
            var ordinaryDraw=new MaterialPropertyBlock();
            ordinaryDraw.SetFloat("_R36Proof",1f);
            bool states=label=="material_states";
            for(int i=0;i<(states ? StateNames.Length : Order.Length);i++)
            {
                string id=states ? Key : Order[i];
                var go=Figure(lib,id,row.transform);
                go.transform.position=Vector3.zero; go.transform.localScale=Vector3.one*Size(id); var a=Rig(go);
                bool regent=id==Key || id==Old;
                string key=regent && attack!=null ? attack : regent || id=="Lord" ? "l_idle" : id=="Hero" ? "k_idle" : "e_idle";
                var c=Clip(lib,key); float t=regent && attack!=null ? c.hit : c.clip.length*0.32f;
                if (t<0) throw new InvalidDataException("Missing measured contact in "+key);
                Pose(a,c,t);
                if (regent) GripProof(go,a);
                var body=SkinBounds(go);
                if (label=="front") Measure(go,id,body,report);
                if (id==Key && label=="front")
                {
                    MeasureCape(go,"guard",report);
                    if (Cloth(go)) WalkClearance(go,lib,report);
                    foreach (var group in Spikes(go).GroupBy(r=>r.rootBone.name))
                    {
                        var pointsOnShoulder=group.SelectMany(DrawnSkin).ToArray();
                        report.Add($"{group.Key}: {group.Count()} fitted points, combined vertical span {BoundsOf(pointsOnShoulder).size.y:F3} m in guard.");
                    }
                }
                if (id==Key && label=="sweep_back") MeasureCape(go,"sweep contact",report);
                if (regent && attack!=null && label!="sweep_back")
                {
                    report.Add($"{id} {key} sampled at {t:F3} s; two-hand residual {TwoHandGrip.LastError:F3} m.");
                    if (key=="l_sweep")
                    {
                        var probe=Object.Instantiate(go);
                        try { report.Add($"  Transverse tip travel is {Mathf.Abs(SweepRoll(probe,c)):F1} degrees from the cutting edge (0 = edge first)."); }
                        finally { Object.DestroyImmediate(probe); }
                        if (id==Key && label=="sweep_hit" && Spikes(go).Length>0) ShoulderClearance(go,lib,report,true);
                    }
                    if (id==Key)
                    {
                        var w=Named(go,"GM_Weapon"); var tip=w.TransformPoint(BladeAxes(w).tip);
                        var guard=Vector3.Lerp(Named(go,"RegentGrip").position,tip,0.15f);
                        var shaft=tip-guard;
                        float Distance(Vector3 p) => Vector3.Distance(p,guard+shaft*Mathf.Clamp01(Vector3.Dot(p-guard,shaft)/shaft.sqrMagnitude));
                        var helmet=a.GetBoneTransform(HumanBodyBones.Head);
                        var stock=Outfit(go);
                        float? headGap=HeadPoints(stock,helmet).Select(p=>(float?)Distance(p)).Min();
                        var cape=Cloth(go);
                        float? capeGap=cape ? WorldSkin(cape).Min(p=>Distance(p)) : null;
                        string Gap(float? value) => value.HasValue ? $"{value:F3} m" : "no matching vertices";
                        var grip=Named(go,"RegentGrip").position; var local=w.InverseTransformPoint(grip);
                        float gripError=Vector3.Distance(grip,w.TransformPoint(new Vector3(0,local.y,0)));
                        report.Add($"  Fist centre to handle axis {gripError:F3} m. Nearest posed vertex to guard-tip centreline: head {Gap(headGap)}, cape {(cape ? Gap(capeGap) : "N/A (D)")}.");
                    }
                }
                if (states) MaterialPose(go,lib,i,temp);
                go.transform.rotation=Quaternion.Euler(0,yaw,0);
                var vs=VisiblePoints(go).ToArray();
                var b=BoundsOf(vs);
                foreach(var r in go.GetComponentsInChildren<Renderer>().Where(r=>r.enabled))
                {
                    // Property blocks on preview meshes use the ordinary draw path during manual batch camera renders.
                    // Character skins keep their bones and their native material/UV bindings.
                    if (r is MeshRenderer) r.SetPropertyBlock(ordinaryDraw);
                    if (r is SkinnedMeshRenderer skin) { skin.updateWhenOffscreen=true; skin.forceMatrixRecalculationPerRender=true; }
                    if (black) r.sharedMaterials=Enumerable.Repeat(ink,r.sharedMaterials.Length).ToArray();
                }
                // Camera looks toward -Z: world -X goes to the right on the proof sheet.
                // All rigs share the same floor at root Y=0, including during an airborne animation.
                go.transform.position=new Vector3(-next-b.max.x,0,0); next+=b.size.x+0.55f;
                var anchor=go.transform.TransformDirection(body.center)+go.transform.position;
                labels.Add(($"{(states ? StateNames[i] : FigureNames[i])}   {body.size.y:F2} m",anchor));
                var shift=go.transform.position;
                foreach(var v in vs) points.Add(v+shift);
            }
            FrameRow(cam,pitch,points);
            return RenderPanel(cam,labels);
        }
        finally { Object.DestroyImmediate(row); foreach(var obj in temp) Object.DestroyImmediate(obj); }
    }

    static void FrameRow(Camera cam,float pitch,List<Vector3> points)
    {
        cam.transform.rotation=Quaternion.Euler(pitch,180,0);
        var view=Quaternion.Inverse(cam.transform.rotation);
        var frame=BoundsOf(points.Select(v=>view*v));
        cam.orthographicSize=Mathf.Max(frame.extents.y,frame.extents.x/cam.aspect)*1.10f+.08f;
        cam.transform.position=cam.transform.rotation*frame.center-cam.transform.forward*25f;
    }

    static void CompareViews(Library lib,Camera cam,string dir,List<string> report)
    {
        var temporary=new List<Object>(); var row=new GameObject("Cape comparison");
        GameObject body=null,template=null;
        try
        {
            // Borrow already generated palette materials read-only. Body, socket, drape, sword
            // and sampled rigs remain scene instances, even when Generate restored the old entry.
            var mat=Need<Material>(Art+"Cape_normal.mat");
            body=BareBody(Need<Material>(Art+"Plate_normal.mat"),Need<Material>(Art+"Visor_normal.mat"),temporary);
            var equipped=Spikes(lib.models.Single(m=>m.key==Key).prefab).Select(r=>r.name).ToHashSet();
            if (equipped.Count>0)
            {
                DressPauldrons(Rig(body),Outfit(body),Outfit(body).sharedMaterial,temporary);
                foreach (var r in Spikes(body)) if (!equipped.Contains(r.name)) Object.DestroyImmediate(r.gameObject);
            }
            var blade=AssetDatabase.LoadAssetAtPath<Material>(Art+"BlackenedKing_Blade.mat");
            template=WrapKnight(lib,body,out _,blade ? blade : Need<Material>(BladeMat));
            report.Add("A: Knight 03 original 666 fabric triangles. B: Knight 02 back cloak and mantle. Both retain their native drape weights below the fitted collar. D: Knight 03 back plate, clasps and tabard.");
            report.Add("C omitted after the detached Dark Lord cape in pass 3. Left to right in every view: A, B, D.");
            report.Add("Distances are world metres from the tagged, fitted upper rim to the nearest drawn armour/clasp vertex. Pass requires <0.030 m in every listed pose and no sampled floor penetration. Within 1 mm, prefer the original outfit.");
            ChooseBack(lib,template,mat,report,true);
            var figures=new List<GameObject>(); var block=new MaterialPropertyBlock(); block.SetFloat("_R36Proof",1);
            foreach (var back in Candidates)
            {
                var go=Object.Instantiate(template,row.transform,false); figures.Add(go);
                AttachBack(go,back,mat,temporary); go.transform.localScale=Vector3.one*RootScale;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                { r.updateWhenOffscreen=true; r.forceMatrixRecalculationPerRender=true; }
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(block);
            }
            template.SetActive(false); body.SetActive(false);
            var failures=new List<string>();
            void View(string name,float pitch,float yaw,string key,float fraction)
            {
                try
                {
                    var labels=new List<(string text,Vector3 at)>(); var points=new List<Vector3>(); float next=0;
                    var clip=Clip(lib,key);
                    for (int i=0;i<figures.Count;i++)
                    {
                        var go=figures[i];
                        go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                        PoseBack(go,clip,fraction); go.transform.rotation=Quaternion.Euler(0,yaw,0);
                        var centre=SkinBounds(go).center; var vs=VisiblePoints(go).ToArray(); var bounds=BoundsOf(vs);
                        var shift=Vector3.left*(next+bounds.max.x);
                        go.transform.position=shift; next+=bounds.size.x+.90f;
                        labels.Add((BackLabel(Candidates[i]),centre+shift)); points.AddRange(vs.Select(p=>p+shift));
                    }
                    FrameRow(cam,pitch,points);
                    using var panel=RenderPanel(cam,labels);
                    panel.Save(Path.Combine(dir,"compare_"+name+".png"),D.Imaging.ImageFormat.Png);
                    report.Add("Wrote compare_"+name+".png");
                }
                catch (Exception ex) { failures.Add(name); report.Add($"FAILED compare_{name}: {ex}"); }
            }
            View("front",4,0,"l_idle",.32f); View("side",4,90,"l_idle",.32f); View("back",8,180,"l_idle",.32f);
            View("high",57,18,"l_idle",.32f); View("sweep_front",25,24,"l_sweep",0); View("sweep_back",8,180,"l_sweep",0);
            View("walk_side",4,90,WalkKey(),.5f); View("death_side",4,90,"e_death_b",.5f);
            if (failures.Count>0) throw new InvalidDataException("Failed comparison views: "+string.Join(", ",failures));
        }
        finally
        {
            Object.DestroyImmediate(row);
            if (template) Object.DestroyImmediate(template); if (body) Object.DestroyImmediate(body);
            foreach (var mesh in temporary) Object.DestroyImmediate(mesh);
        }
    }

    public static void CapeCompare() => LineupAt(4,true);
    public static void LineupPass1() => LineupAt(1);
    public static void LineupPass2() => LineupAt(2);
    public static void LineupPass3() => LineupAt(3);
    public static void LineupPass4() => LineupAt(4);
    public static void LineupPass5() => LineupAt(5);
    public static void LineupPass6() => LineupAt(6);
    public static void Lineup() => LineupAt(int.TryParse(Environment.GetEnvironmentVariable("GM_REGENT_PASS"),out int n) && n>0 ? n : 1);
    static void LineupAt(int n,bool comparison=false)
    {
        var lib=Need<Library>(LibPath);
        if (!comparison && !lib.models.Single(m=>m.key==Key).prefab.transform.Find(Battle.RegentKnightMarker))
            throw new InvalidDataException("Run R36Regent.Build after the last GMCoreBuild.Generate");
        string dir=Path.Combine(Shots,"pass"+n); Directory.CreateDirectory(dir);
        var report=new List<string> { "Left to right: hero (Lordly Frost C gear), Colossus Regent, Blackened King, Warden, Champion, Lord.",
            "Labels give the posed body's sole-to-top height in world metres, excluding weapons. The common floor is root Y=0. Both Regents use l_idle at 32% for the crown and shoulder measurements. High camera is 57 degrees.",
            "Material states, front above and rear below. Normal, blade tell, hit flash, full FrostSkin, 38% opacity death fade, final enrage. Frost uses the player's material blocks." };
        if (n>=5 && !comparison)
        {
            var model=lib.models.Single(m=>m.key==Key);
            report.Add(AuditOutfit(model.prefab,model.normal));
            var cloth=Cloth(model.prefab);
            report.Add("Equipped "+(cloth ? cloth.sharedMesh.name : "D: exposed back plate")+".");
        }
        if (n==4 && !comparison)
        {
            var cape=Cloth(lib.models.Single(m=>m.key==Key).prefab);
            if (cape && cape.sharedMesh.name!="RegentCape_A" && cape.sharedMesh.name!="RegentCape_B")
                throw new InvalidDataException("Run R36Regent.Build to equip a pass 4 back piece before LineupPass4.");
            report.Add("Equipped "+(cape ? cape.sharedMesh.name : "D: exposed back plate and rear tabard")+".");
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        bool asyncShaders=ShaderUtil.allowAsyncCompilation, loadAll=Texture.streamingTextureForceLoadAll;
        Material ink=null, floor=null; var failures=new List<string>();
        try
        {
            ShaderUtil.allowAsyncCompilation=false; Texture.streamingTextureForceLoadAll=true;
            RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=new Color(0.64f,0.60f,0.56f); RenderSettings.fog=false;
            // A fresh unsaved scene has no battlefield lights, post processing or dressing.
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube); ground.name="Proof floor";
            ground.transform.localPosition=new Vector3(-10,-0.07f,0);
            ground.transform.localScale=new Vector3(80,0.1f,60);
            floor=new Material(Shader.Find("Universal Render Pipeline/Unlit")); floor.SetColor("_BaseColor",new Color(0.36f,0.27f,0.21f));
            ground.GetComponent<Renderer>().sharedMaterial=floor;
            Light ProofLight(Vector3 angle,float intensity,Color colour)
            {
                var l=new GameObject("Proof light").AddComponent<Light>(); l.type=LightType.Directional;
                l.transform.rotation=Quaternion.Euler(angle); l.color=colour; l.intensity=intensity; return l;
            }
            var keyLight=ProofLight(new Vector3(40,151,0),1.7f,new Color(1f,.92f,.81f));
            var fillLight=ProofLight(new Vector3(28,-40,0),.85f,new Color(.88f,.92f,1f));
            var cam=new GameObject("Lineup").AddComponent<Camera>(); cam.enabled=false; cam.orthographic=true; cam.aspect=3200f/960;
            cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(0.24f,0.18f,0.16f);
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing=false;
            if (comparison)
            {
                report.Clear();
                try { CompareViews(lib,cam,dir,report); }
                catch (Exception ex) { report.Add("Comparison error: "+ex); throw; }
                Debug.Log("[R36Regent] "+string.Join("\n",report));
                return;
            }
            ink=new Material(Shader.Find("Universal Render Pipeline/Unlit")); ink.SetColor("_BaseColor",Color.black);
            void Snap(string name,float pitch,float yaw,string attack=null,bool black=false)
            {
                try
                {
                    string file=Path.Combine(dir,name+".png");
                    using var front=Sheet(lib,cam,ink,name,pitch,yaw,attack,black,report);
                    if (name=="material_states")
                    {
                        using var back=Sheet(lib,cam,ink,name,8,180,attack,black,report);
                        using var both=new D.Bitmap(front.Width,front.Height+back.Height);
                        using (var g=D.Graphics.FromImage(both))
                        {
                            g.DrawImageUnscaled(front,0,0); g.DrawImageUnscaled(back,0,front.Height);
                        }
                        both.Save(file,D.Imaging.ImageFormat.Png);
                    }
                    else front.Save(file,D.Imaging.ImageFormat.Png);
                    report.Add("Wrote "+name+".png");
                }
                catch (Exception ex)
                {
                    failures.Add(name); report.Add($"FAILED {name}.png — {ex}"); Debug.LogWarning($"[R36Regent] {name}: {ex}");
                }
            }
            Snap("front",4,0); Snap("side",4,88); Snap("back",8,180); Snap("high",57,18);
            Snap("sweep_hit",25,24,"l_sweep"); Snap("sweep_back",8,180,"l_sweep");
            Snap("leap_hit",25,24,"l_leap"); Snap("material_states",18,32);
            if (n>=5)
            {
                floor.shader=Shader.Find("Universal Render Pipeline/Lit");
                floor.SetColor("_BaseColor",new Color32(58,36,54,255)); floor.SetFloat("_Smoothness",.18f);
                RenderSettings.ambientLight=new Color(.22f,.18f,.29f);
                keyLight.transform.rotation=Quaternion.Euler(46,148,0);
                keyLight.color=new Color(.58f,.70f,1f); keyLight.intensity=1.5f;
                fillLight.transform.rotation=Quaternion.Euler(22,-96,0);
                fillLight.color=new Color(1f,.52f,.28f); fillLight.intensity=.88f;
                report.Add("high_keep: 57-degree camera, #3A2436 lit floor, cool moon key and low warm brazier fill.");
                Snap("high_keep",57,18);
            }
            ground.SetActive(false); cam.backgroundColor=new Color(0.85f,0.74f,0.60f);
            Snap("high_silhouette",57,18,black:true); Snap("front_silhouette",4,0,black:true);
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation=asyncShaders; Texture.streamingTextureForceLoadAll=loadAll;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if (ink) Object.DestroyImmediate(ink); if (floor) Object.DestroyImmediate(floor);
            File.WriteAllLines(Path.Combine(dir,comparison ? "compare.txt" : "measurements.txt"),report);
        }
        Debug.Log("[R36Regent] "+string.Join("\n",report));
        if (n==3)
        {
            const string state="docs/regent_state_r36.md", begin="<!-- pass3-fit -->", end="<!-- /pass3-fit -->";
            var doc=File.ReadAllText(state); int from=doc.IndexOf(begin,StringComparison.Ordinal);
            int to=doc.IndexOf(end,StringComparison.Ordinal);
            if (from<0 || to<from+begin.Length) throw new InvalidDataException("Missing pass 3 fit section in "+state);
            var measured=report.Where(s=>s.StartsWith(Key+":") || s.StartsWith(Old+":") || s.StartsWith("Cape in ") || s.StartsWith("CHECK:"));
            string result=string.Join("\n",measured.Select(s=>"- "+s));
            if (failures.Count>0) result+="\n- Failed sheets: "+string.Join(", ",failures)+". See measurements.txt.";
            File.WriteAllText(state,doc.Substring(0,from+begin.Length)+"\n\n"+result+"\n\n"+doc.Substring(to));
        }
        if (failures.Count>0) throw new InvalidDataException("Finished the lineup with failed sheets: "+string.Join(", ",failures)+". See "+dir+"/measurements.txt");
        if (report.Any(s=>s.StartsWith("CHECK:"))) throw new InvalidDataException("Finished the lineup with a clearance check to review. See "+dir+"/measurements.txt");
    }
}
