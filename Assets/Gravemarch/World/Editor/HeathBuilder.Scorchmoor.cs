using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using static WorldKit;
using Object = UnityEngine.Object;

public static partial class HeathBuilder
{
    public const string ScorchmoorPath = SceneDir + "Battle_Scorchmoor.unity";
    const string Hell = R35FieldKit.DR + "Environments/SM_Env_Hell_";
    const string Particles = "Assets/Synty/PolygonParticleFX/Prefabs/";
    // Break the horizon into outcrops, leaving a notch north of the bone hands.
    static readonly Vector2[] ScoriaBeds = {
        new(-34, 57), new(30, 65), new(67, 18), new(55, -41),
        new(1, -64), new(-48, -55), new(-65, -5)
    };

    // Derive from the shipped Heath. In particular its two working gates and middle place slot
    // were added after the original terrain builder. Save the redress only at ScorchmoorPath.
    static void BuildScorchedHeath()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var field = scene.GetRootGameObjects().Select(g => g.GetComponent<BattleMarkers>()).Single(b => b);
        root = field.transform;
        root.name = "Battle_Scorchmoor";
        field.provinceId = "scorchmoor";
        field.provinceName = "Scorchmoor";
        tProps = root.Find("Props"); tBlock = root.Find("Blockers"); tDress = root.Find("Dressing");
        tBack = root.Find("Backdrop"); tLights = root.Find("Lights"); tSky = root.Find("Lighting"); tFx = root.Find("Fx");
        var oldTree = BoundsOf(tProps.Find("GallowsTree").gameObject);
        foreach (var g in scene.GetRootGameObjects().Where(g => g.name == "R35_Scenery"))
            Object.DestroyImmediate(g);
        Object.DestroyImmediate(root.Find("Shadows").gameObject);
        foreach (var group in new[] { tProps, tBack, tLights, tSky, tFx })
            foreach (var child in group.Cast<Transform>().ToArray())
                if (child.name != "SM_Prop_Wagon_01_Damaged_01") Object.DestroyImmediate(child.gameObject);

        rng = new System.Random(Seed); missing.Clear();
        PaintScorchmoor();
        ScorchedRises(oldTree);
        ScorchedWalls();
        BasaltSkyline();
        ScorchedNight();
        if (missing.Count != 0) throw new FileNotFoundException(string.Join(", ", missing));
        BakeScorchmoor(field);
        if (!EditorSceneManager.SaveScene(scene, ScorchmoorPath)) throw new IOException(ScorchmoorPath);
        AssetDatabase.SaveAssets();
        Debug.Log("[HeathBuilder] Built Scorchmoor and baked its arena navigation.");
    }

    static float Straw(float x, float z) => SS(.50f, .72f, Mathf.PerlinNoise(x * .112f + 41, z * .089f + 19));
    static void PaintScorchmoor()
    {
        var cracks = new R35FieldKit.FloorCracks();
        foreach (var rise in Rises)
        {
            float x = rise.c.x, z = rise.c.y;
            cracks.Trace(.32f, (x-4,z-2), (x-2,z-1.6f), (x-.7f,z+.1f), (x+1,z+.4f), (x+3.4f,z+2));
            cracks.Trace(.20f, (x-.7f,z+.1f), (x-.3f,z+2), (x+1.5f,z+3.3f));
        }
        // Paint directly onto the walk surface so these forks follow its slope at zero height.
        cracks.Trace(.34f, (-9,-29), (-6,-26), (-6.6f,-24.3f), (-3,-23), (-1,-20));
        cracks.Trace(.19f, (-6.6f,-24.3f), (-8,-23.8f), (-10,-21));
        cracks.Trace(.28f, (13,-20), (10,-16), (11,-14), (8,-12.5f), (6,-9));
        cracks.Trace(.31f, (-16,20), (-12,17), (-12.7f,15), (-8,13), (-6,10));

        var channels = new R35FieldKit.FloorCracks();
        foreach (var bed in ScoriaBeds)
        {
            var outward = bed.normalized;
            var along = new Vector2(outward.y, -outward.x);
            (float, float) Bank(float across, float inward)
            {
                var p = bed + along * across - outward * inward;
                return (p.x, p.y);
            }
            channels.Trace(2.4f, Bank(-19,13), Bank(-11,9), Bank(-5,10), Bank(2,5), Bank(11,7), Bank(20,3));
            channels.Trace(1.05f, Bank(-5,10), Bank(-3,6), Bank(-5,2), Bank(-3,-3));
        }

        // The Heath's existing mesh UVs span the same 200 m ground apron in both scenes.
        const int size = 2048;
        var pixels = new Color32[size * size];
        var heat = new Color32[pixels.Length];
        Color ash = Hex("201A16"), mud = Hex("4B3023"), rut = Hex("513021");
        Color cinder = Hex("31231B"), rust = Hex("553521");
        Color rim = Hex("BA3711"), core = Hex("FF8933");
        for (int v = 0; v < size; v++)
        for (int u = 0; u < size; u++)
        {
            float x = ((u + .5f) / size - .5f) * 200, z = ((v + .5f) / size - .5f) * 200;
            float grain = Mathf.PerlinNoise(x * 1.4f, z * 1.4f);
            float track = TrackD(x,z);
            var soil = Color.Lerp(ash, mud, Mathf.PerlinNoise(x * .16f + 2, z * .11f));
            soil = Color.Lerp(soil, Color.Lerp(cinder, rust, grain), Straw(x,z));
            soil = Color.Lerp(soil, rut, SS(1.75f,.15f,track) * (.4f + .5f * SS(.35f,.08f,Mathf.Abs(track-.92f))));
            pixels[v * size + u] = soil * (.80f + .34f * grain);
            float glow = Mathf.Max(cracks.Sample(x,z,grain), channels.Sample(x,z,grain));
            heat[v * size + u] = Color.Lerp(rim, core, glow * (.5f + .5f * grain)) * glow;
        }
        Texture2D Save(string name, Color32[] data)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(data); tex.Apply();
            return SaveTexture("Scorchmoor_" + name, tex);
        }
        var mat = Lit("Scorchmoor_Ground", Color.white, .03f, tex: Save("Soil", pixels));
        GroundDetail(mat, new Vector2(200f / 6, 200f / 6));
        mat.SetFloat("_DetailNormalMapScale", .45f);
        mat.SetFloat("_EnvironmentReflections", 0);
        mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        mat.SetFloat("_SpecularHighlights", 0);
        mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        R35FieldKit.SurfaceEmission(mat, Save("EmberSeams", heat), 2.8f);
        root.Find("GroundVisual").GetComponent<Renderer>().sharedMaterial = mat;
    }

    static GameObject ScorchProp(string path, Transform parent, Vector3 foot, float yaw, float height)
    {
        var go = Put(path, parent, foot, yaw);
        if (!go) throw new FileNotFoundException(path);
        FitHeight(go, height);
        return go;
    }

    // Fit a packed mesh at its authored yaw to a world-aligned footprint; sink its base into the rise.
    static GameObject FitScorch(string path, Transform parent, Vector3 foot, float yaw, Vector3 size, float pitch = 0)
    {
        var holder = Group(parent, Path.GetFileName(path));
        var go = Put(path, holder, Vector3.zero, yaw, tilt: pitch, pivot: true);
        if (!go) throw new FileNotFoundException(path);
        var b = BoundsOf(go);
        holder.localScale = new Vector3(size.x / Mathf.Max(.01f,b.size.x), size.y / Mathf.Max(.01f,b.size.y),
            size.z / Mathf.Max(.01f,b.size.z));
        b = BoundsOf(go);
        holder.position += foot - new Vector3(b.center.x, b.min.y, b.center.z);
        return holder.gameObject;
    }

    static void SolidFootprint(Transform blocker, Bounds b)
    {
        var capsule = blocker.GetComponent<CapsuleCollider>();
        if (capsule) Object.DestroyImmediate(capsule);
        var box = blocker.gameObject.AddComponent<BoxCollider>();
        box.center = blocker.InverseTransformPoint(b.center);
        box.size = b.size;
    }

    static void ScorchedRises(Bounds tree)
    {
        var c = On(Rises[0].c);
        float span = tree.size.x, height = tree.max.y - c.y;
        var hands = Group(tProps, "The bone hands");
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            var p = On(c.x + side * span * .29f, c.z + side * .65f) - Vector3.up * .32f;
            FitScorch(Hell + (i == 0 ? "Bone_Hand_L_01" : "Bone_Hand_R_01"), hands, p,
                180 + side * 16, new Vector3(span * .40f, height * (i == 0 ? .87f : 1f) + .32f, tree.size.z * .37f), -38);
        }
        FitScorch(Hell + "Circle_01", hands, c - Vector3.up * .15f, 18, new Vector3(5.5f,.5f,5.5f));
        // Reserve the central landmark island at the old tree. The hands never overhang a walk lane.
        SolidFootprint(tBlock.Find("B_GallowsTree"), BoundsOf(hands.gameObject));
        PointLight(tLights, "Coals in the carving", c + new Vector3(0,1.3f,-2), Torch, 10, 8);

        var posts = tBlock.Cast<Transform>().Where(t => t.name == "B_Gibbet" ||
            (t.name == "B_Cage" && t.position.x < 0)).OrderBy(t => t.position.z).ToArray();
        if (posts.Length != 4) throw new InvalidDataException("Expected four west-rise sockets.");
        var black = Lit("Scorchmoor_Obsidian", Hex("30241E"), .19f);
        var obelisks = new Bounds[4];
        for (int i = 0; i < posts.Length; i++)
        {
            var go = ScorchProp(Hell + $"Obelisk_{i+1:00}", tProps, posts[i].position, i*37, .72f+i*.08f);
            foreach (var mesh in go.GetComponentsInChildren<MeshRenderer>())
                mesh.sharedMaterials = mesh.sharedMaterials.Select(_ => black).ToArray();
            obelisks[i] = BoundsOf(go);
            SolidFootprint(posts[i], obelisks[i]);
        }
        for (int i = 0; i < 4; i += 2)
        {
            var a = obelisks[i]; var b = obelisks[i+1];
            // Low chain between each pair; both ends enter the stone.
            LinkObelisks(a.center - Vector3.up*(a.extents.y-.60f), b.center - Vector3.up*(b.extents.y-.60f));
        }

        var e = Rises[2].c;
        for (int i = 0; i < 14; i++)
        {
            float angle = i * 2 * Mathf.PI / 14;
            var p = On(e + new Vector2(Mathf.Sin(angle)*4.7f,Mathf.Cos(angle)*3.9f));
            ScorchProp(Hell + $"Spikes_{i%6+1:00}", tProps, p - Vector3.up*.08f, i*23, .63f + .23f*(i%2));
        }
        int brazier = 0;
        foreach (var post in tBlock.Cast<Transform>().Where(t => t.name == "B_GallowsPost" ||
                     (t.name == "B_Cage" && t.position.x > 0)))
        {
            var bowl = ScorchProp(R35FieldKit.DR + $"Props/SM_Prop_Hell_Brazier_{brazier++%2+1:00}",
                tProps, post.position, brazier*47, .83f);
            var b = BoundsOf(bowl);
            SolidFootprint(post,b);
            var fire = new Vector3(b.center.x,b.max.y-.15f,b.center.z);
            Put(R35FieldKit.DR+"FX/FX_Hell_Brazier_Fire_01", tFx, fire, 0, .34f, false, true);
            PointLight(tLights, "Brazier coals", fire + Vector3.up*.3f, Torch, 7, 5);
        }
        var cart = tProps.Find("SM_Prop_Wagon_01_Damaged_01").gameObject;
        FitHeight(cart,.83f);
        SolidFootprint(tBlock.Find("B_Cart"),BoundsOf(cart));
    }

    static void LinkObelisks(Vector3 a, Vector3 b)
    {
        var go = Put(Hell + "Chains_01", tProps, Vector3.zero);
        if (!go) throw new FileNotFoundException("Hell chains");
        var box = BoundsOf(go);
        Vector3 axis = box.size.y > box.size.x && box.size.y > box.size.z ? Vector3.up :
            box.size.z > box.size.x ? Vector3.forward : Vector3.right;
        var delta = b-a;
        float length = Vector3.Dot(box.size,axis);
        // Keep links thick enough to read at card size, stretch their long axis between sockets.
        float along = delta.magnitude/length;
        go.transform.localScale = Vector3.one * Mathf.Min(along,.25f) + axis * (along-Mathf.Min(along,.25f));
        go.transform.rotation = Quaternion.FromToRotation(axis,delta.normalized);
        go.transform.position += (a+b)*.5f - BoundsOf(go).center;
    }

    static void ScorchedWalls()
    {
        int trees = 0, segments = 0;
        var straw = Lit("Scorchmoor_StandingStraw", Hex("493321"), .05f);
        foreach (var t in tDress.Cast<Transform>().ToArray())
        {
            var p = t.position;
            if (t.name.Contains("Grass") || t.name.Contains("Bramble"))
            {
                if (Straw(p.x,p.z) > .52f && TrackD(p.x,p.z) > 1.75f)
                {
                    var g = ScorchProp(R35FieldKit.DR + "Generic/SM_Env_Grass_Tuft_02", tDress, On(p.x,p.z), R(0,360), R(.18f,.42f));
                    foreach (var mesh in g.GetComponentsInChildren<MeshRenderer>()) mesh.sharedMaterial = straw;
                }
                Object.DestroyImmediate(t.gameObject);
            }
            else if (t.name.StartsWith("SM_Env_Tree_Dead") && trees++ % 3 == 0)
                Put(Particles+"FX_Fire_Small_02",tFx,On(p.x,p.z)+Vector3.up*.35f,trees*31,.8f,false,true);
            else if (t.name.StartsWith("SM_Bld_Wall_Ruin") && ++segments % 7 == 0)
            {
                var old = BoundsOf(t.gameObject);
                string rock = segments%2==0 ? DFA + $"Environment/SM_Env_Basalt_{segments%5+1:00}" : Hell + $"Rock_{segments%8+1:00}";
                var foot = On(old.center.x,old.center.z) - Vector3.up*.15f;
                FitScorch(rock,tDress,foot,segments*37,new Vector3(old.size.x,1.1f,old.size.z));
                Object.DestroyImmediate(t.gameObject); // the low course still traces the barrier
            }
            else if (t.name.StartsWith("SM_Env_Rock") && BoundsOf(t.gameObject).size.y > .85f)
                FitHeight(t.gameObject,.85f);
        }
        // Re-enable individual casters on retained pieces: the original merged shadow also contained the gallows.
        foreach (var r in tDress.GetComponentsInChildren<MeshRenderer>())
            r.shadowCastingMode = r.bounds.size.y > .45f ? ShadowCastingMode.On : ShadowCastingMode.Off;
        // The large Heath rocks kept their original blocker sockets. Match the collider to the low burnt remnant.
        var rocks = tDress.Cast<Transform>().Where(t => t.name.StartsWith("SM_Env_Rock_")).ToArray();
        foreach (var blocker in tBlock.Cast<Transform>().Where(t => t.name == "B_Rock"))
        {
            var nearest = rocks.OrderBy(r => (BoundsOf(r.gameObject).center - blocker.position).sqrMagnitude).First();
            SolidFootprint(blocker, BoundsOf(nearest.gameObject));
        }
    }

    static void BasaltSkyline()
    {
        for (int i = 0; i < ScoriaBeds.Length; i++)
        {
            var bed = ScoriaBeds[i];
            var outward = bed.normalized;
            var along = new Vector2(outward.y, -outward.x);
            float yaw = R(0, 360), height = R(9, 18);
            FitScorch(DFA + $"Environment/SM_Env_Cliff_Basalt_{i%4+1:00}", tBack,
                On(bed) - Vector3.up*2, yaw, new Vector3(R(11,17), height, R(9,14)), R(18,34));
            FitScorch(DFA + $"Environment/SM_Env_Basalt_{i%5+1:00}", tBack,
                On(bed + along*5 - outward*2) - Vector3.up, yaw+67, new Vector3(10, height*.58f, 9), -24);
            FitScorch(Hell + $"Rock_{i%8+1:00}", tBack,
                On(bed - along*5 - outward*4) - Vector3.up*.7f, yaw-51, new Vector3(8, height*.32f, 7), 12);
            var vent = On(bed + along*2 - outward*5);
            PointLight(tLights, "Lava at the basalt foot", vent + Vector3.up, Hex("FF6325"), 15, 16, false);
        }
        for (int i=0; i<4; i++)
        {
            var p = new Vector2(-51 + i*31, 57 + (i%2)*9);
            ScorchProp(Hell + $"Floating_Rock_Chain_{i+1:00}",tBack, On(p)+Vector3.up*2, i*53, R(8,14));
        }
        ScorchProp(Hell+"Bone_Skull_01",tBack,On(9,65)-Vector3.up*5.7f,195,14);
        foreach (var rise in Rises)
            Put(Particles+"FX_Embers_01",tFx,On(rise.c)+Vector3.up*.4f,0,.8f,false,true);
    }

    static void ScorchedNight()
    {
        Light Direction(string name, string colour, float intensity, Vector3 rotation)
        {
            var t = Group(tSky,name);
            t.rotation = Quaternion.Euler(rotation);
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Directional; l.color = Hex(colour); l.intensity = intensity;
            return l;
        }
        var rim = Direction("Light through the smoke","FFAE73",1.12f,new Vector3(23,141,0));
        rim.shadows = LightShadows.Soft; rim.shadowStrength = .82f;
        Direction("Reflected lava","FF652D",.76f,new Vector3(-23,-24,0));
        RenderSettings.sun = rim;
        RenderSettings.skybox = WorldSky.BuildSmoke("Scorchmoor_Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("322924"); RenderSettings.ambientEquatorColor = Hex("523225");
        RenderSettings.ambientGroundColor = Hex("83381A"); RenderSettings.reflectionIntensity = .12f;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("4B2A20"); RenderSettings.fogStartDistance = 55; RenderSettings.fogEndDistance = 190;
        PostVolume(tSky,"Scorchmoor_Post",new Grade { exposure=-.10f, contrast=18, saturation=6,
            bloom=.28f, bloomThreshold=1.05f, vignette=.20f, vignetteColor=Hex("160D09") });
    }

    static void BakeScorchmoor(BattleMarkers field)
    {
        Physics.SyncTransforms();
        int blocked = NavMesh.GetAreaFromName("Not Walkable");
        var surface = root.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Volume;
        surface.center = Vector3.up * 3;
        surface.size = new Vector3(Half * 2, 20, Half * 2);
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.defaultArea = blocked;
        var ground = root.Find("Ground").gameObject.AddComponent<NavMeshModifier>();
        ground.overrideArea = true;
        ground.area = 0;
        // The inherited ground collider extends 10 m past the wall. Clip the four outside triangles.
        for (int i=1; i<8; i+=2)
        {
            var a=Ring[i]; var b=Ring[(i+1)%8];
            var mid=(a+b)*.5f;
            var outward=new Vector3(mid.x,0,mid.y).normalized;
            var corner = Group(tBlock, "Outside chamfer " + i);
            corner.SetPositionAndRotation(new Vector3(mid.x,3,mid.y)+outward*10, Quaternion.LookRotation(outward));
            var cut = corner.gameObject.AddComponent<NavMeshModifierVolume>();
            cut.center = Vector3.zero;
            cut.size = new Vector3(40,20,20);
            cut.area = blocked;
        }
        surface.BuildNavMesh();
        var data = surface.navMeshData;
        if (!data) throw new InvalidDataException("Scorchmoor navigation bake failed.");
        data.name = "Scorchmoor_NavMesh";
        var path = new NavMeshPath();
        foreach (var marker in field.startCorners.Concat(field.graveSpawns).Concat(field.edgeSpawns).Append(field.captainSpot))
        {
            if (!NavMesh.SamplePosition(marker.position,out var hit,1.5f,NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(field.heroStart.position,hit.position,NavMesh.AllAreas,path) ||
                path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidDataException("Unreachable Scorchmoor marker " + marker.name);
        }
        AssetDatabase.CreateAsset(data,GenDir+"Scorchmoor_NavMesh.asset");
    }
}
