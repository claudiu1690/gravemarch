using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static class R40Edges
    {
        public const string Root = "R40_Edge";
        // Harrowmark Fields35 plus the Regent override. Ford was replaced by Gate.
        public static readonly string[] Fields = { "PaleKeep", "ColdHarrow", "GallowsHeath", "RedwaterGate",
            "Blackfen", "Cinderwick", "CinderSeat", "KeepTerrace", "Rimewatch", "VesperAbbey" };
        const string Fantasy = WorldKit.DFA + "Environment/SM_Env_";
        const string Fortress = WorldKit.DFO + "Environment/SM_Env_";
        const string Rubble = WorldKit.DFO + "Buildings/SM_Bld_Wall_Rubble_Flat_01";
        const string Ruin = WorldKit.DFA + "Building/SM_Bld_Wall_Ruin_01";
        const string Grave = WorldKit.SWP + "SM_Prop_Tombstone_04";
        const string Cliff = Fantasy + "Cliff_Basalt_01";
        const string Boulder = Fantasy + "Rock_03";
        const string Stones = Fantasy + "Rocks_Small_02";
        const string Tree = WorldKit.SWE + "SM_Env_Tree_Dead_02";

        // A landmark, companion and low ground piece for each landscape.
        static string[] Palette(string field) => field switch
        {
            "PaleKeep" => new[] { Rubble, Fortress + "Rubble_Brick_02", Cliff },
            "KeepTerrace" => new[] { Rubble, WorldKit.DFO + "Props/SM_Prop_Grave_01", Cliff },
            "ColdHarrow" => new[] { Fantasy + "Rock_Cliff_03", Tree, Stones },
            "GallowsHeath" => new[] { Tree, Ruin, Boulder },
            "RedwaterGate" => new[] { Rubble, Fortress + "Tree_Dead_02", Fortress + "Rubble_Brick_02" },
            "Blackfen" => new[] { Tree, Fantasy + "Basalt_04", Stones },
            "Cinderwick" => new[] { Ruin, Fortress + "Tree_Dead_02", WorldKit.DFA + "Props/SM_Prop_Rubble_Pile_Burnt_02" },
            "CinderSeat" => new[] { Cliff, Fantasy + "Basalt_04", Fortress + "Rubble_Brick_02" },
            "Rimewatch" => new[] { Fantasy + "Rock_Cliff_03", Fantasy + "Basalt_04", Stones },
            "VesperAbbey" => new[] { Tree, Grave, Boulder },
            _ => throw new ArgumentException(field)
        };

        public static string ScenePath(string field) => WorldKit.SceneDir + "Battle_" + field + ".unity";

        [MenuItem("Gravemarch/Round 40/Build battle edges")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Use edit mode with clean scenes.");
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string field in Fields)
                {
                    var scene = EditorSceneManager.OpenScene(ScenePath(field), OpenSceneMode.Single);
                    var markers = scene.GetRootGameObjects().Select(o => o.GetComponent<BattleMarkers>()).Single(m => m);
                    float radius = markers.radius;
                    Vector2 halfExtents = markers.halfExtents;
                    var site = Rebuild(scene,field,markers);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
                    // Generated meshes/materials are local objects in the scene. Verify the disk round trip.
                    var saved = EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
                    Validate(saved);
                    Debug.Log($"[Edges] built {field} radius={radius:F1} halfExtents={halfExtents:F1} skirt={site.width:F0}x{site.length:F0}m {site.Band} props={site.placed}");
                }
            }
            finally
            {
                if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        static Site Rebuild(Scene scene,string field,BattleMarkers markers)
        {
            var old = scene.GetRootGameObjects().SingleOrDefault(o => o.name==Root);
            if (old) Object.DestroyImmediate(old);
            var renderers = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MeshRenderer>())
                .Where(r => r.enabled && r.shadowCastingMode!=ShadowCastingMode.ShadowsOnly).ToArray();
            var site = new Site(field,markers,renderers,new GameObject(Root).transform);
            using (var terrain = new TerrainSurface(field,renderers))
            {
                site.Ground(terrain);
                site.Dress(terrain);
            }
            foreach (var r in renderers.Where(r => r.bounds.size.y>8 &&
                (field=="PaleKeep" || r.name.IndexOf("Tower",StringComparison.OrdinalIgnoreCase)>=0)))
                Debug.Log($"[Edges] tall {field} {r.name} centre={r.bounds.center:F1} height={r.bounds.size.y:F1} top={r.bounds.max.y:F1}");
            return site;
        }

        internal static void VerifyRepeat(Scene scene,string field,BattleMarkers markers)
        {
            string[] Rows()
            {
                var root=scene.GetRootGameObjects().Single(o => o.name==Root);
                return root.GetComponentsInChildren<MeshFilter>().Select(f =>
                {
                    var t=f.transform;
                    return FormattableString.Invariant($"{t.name} {f.sharedMesh.name} {f.sharedMesh.vertexCount} {t.localPosition:F3} {t.localRotation:F3} {t.localScale:F3} {string.Join("|",f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name))}");
                }).ToArray();
            }
            Validate(scene);
            var expected=Rows();
            // The two scene-local surfaces are regenerated. Compare their geometry as well as prop poses.
            Mesh Surface(string name) => scene.GetRootGameObjects().Single(o => o.name==Root).transform.Find(name).GetComponent<MeshFilter>().sharedMesh;
            var surfaces=new[]{"Skirt","Distance shade"}.Select(n =>
            {
                var mesh=Surface(n);
                return (name:n,vertices:mesh.vertices,triangles:mesh.triangles,uv:mesh.uv,colours:mesh.colors32);
            }).ToArray();
            Rebuild(scene,field,markers);
            Validate(scene);
            if (!expected.SequenceEqual(Rows())) throw new InvalidDataException("Repeat edge dressing differs: "+field);
            foreach (var before in surfaces)
            {
                var mesh=Surface(before.name);
                if (!before.vertices.SequenceEqual(mesh.vertices) || !before.triangles.SequenceEqual(mesh.triangles) ||
                    !before.uv.SequenceEqual(mesh.uv) || !before.colours.SequenceEqual(mesh.colors32))
                    throw new InvalidDataException($"Repeat {before.name} differs: {field}");
            }
            Debug.Log($"[Edges] repeat {field} meshes={expected.Length} PASS");
        }

        internal static void Validate(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(o => o.name == Root);
            var meshes = root.GetComponentsInChildren<MeshFilter>();
            if (!root.transform.Find("Skirt") || !root.transform.Find("Distance shade") || meshes.Length < 5 ||
                root.GetComponentInChildren<Collider>() || meshes.Any(f => !f.sharedMesh || f.sharedMesh.vertexCount == 0 ||
                    f.gameObject.layer != 2 || !f.TryGetComponent<MeshRenderer>(out var r) || !r.sharedMaterial ||
                    r.sharedMaterials.Any(m => !m || !m.shader || m.shader.name == "Hidden/InternalErrorShader") ||
                    r.shadowCastingMode != ShadowCastingMode.Off))
                throw new InvalidDataException("Incomplete render-only edge in " + scene.path);
        }

        static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);
        static Vector3 At(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        // The March marker centre is the destination. Trace both authored rails to the two cap
        // lines, preserving the bends along the road instead of outlining the destination arena.
        static Vector2[] Outline(BattleMarkers m)
        {
            if (m.kind != "March")
            {
                // Hold collision follows the cut-corner court. The marker radius describes spawning.
                Vector2 h = m.halfExtents, c = XZ(m.centre);
                float cut = h.x > 25 ? 8f : 5f;
                return new[] { new Vector2(-h.x+cut,-h.y), new Vector2(h.x-cut,-h.y),
                    new Vector2(h.x,-h.y+cut), new Vector2(h.x,h.y-cut), new Vector2(h.x-cut,h.y),
                    new Vector2(-h.x+cut,h.y), new Vector2(-h.x,h.y-cut), new Vector2(-h.x,-h.y+cut) }
                    .Select(p => c+p).ToArray();
            }
            var boxes = m.GetComponentsInChildren<BoxCollider>();
            var rails = boxes.Where(b => b.name.StartsWith("B_Rail", StringComparison.Ordinal)).ToArray();
            var south = boxes.Single(b => b.name == "B_Cap_South");
            var north = boxes.Single(b => b.name == "B_Cap_North");
            var left = new List<Vector2>();
            var right = new List<Vector2>();
            foreach (var b in rails)
            {
                var mid = XZ(b.transform.TransformPoint(b.center));
                var nearest = m.route.Where(t => t).OrderBy(t => Mathf.Abs(t.position.z-mid.y)).First();
                var bank = mid.x < nearest.position.x ? left : right;
                bank.Add(mid);
                foreach (int sign in new[] {-1,1})
                    bank.Add(XZ(b.transform.TransformPoint(b.center + Vector3.forward*(sign*b.size.z*.5f))));
            }
            foreach (var cap in new[] { south, north })
            {
                left.Add(new Vector2(cap.bounds.min.x,cap.bounds.center.z));
                right.Add(new Vector2(cap.bounds.max.x,cap.bounds.center.z));
            }
            return left.Distinct().OrderBy(p => p.y).Concat(right.Distinct().OrderByDescending(p => p.y)).ToArray();
        }

        // Probe the visual mesh, since the March collision slab is flat even in a ditch or on a hill.
        // Only temporary collider copies are cooked. They are removed before the scene is saved.
        sealed class TerrainSurface : IDisposable
        {
            readonly List<MeshCollider> surfaces = new();
            readonly Dictionary<MeshRenderer,MeshCollider> backingMeshes = new();
            readonly Bounds extent;
            readonly bool hall;
            public readonly Material material;
            public readonly Vector2 materialMetres;
            public readonly float floor;
            public TerrainSurface(string field, MeshRenderer[] renderers)
            {
                string ground = field switch { "KeepTerrace" => "BaileyGround", "PaleKeep" => "Paving",
                    "CinderSeat" => "Furnace yard", _ => "GroundVisual" };
                var tiles = renderers.Where(r => r.name == ground).OrderBy(r => r.bounds.center.x)
                    .ThenBy(r => r.bounds.center.z).ToArray();
                if (tiles.Length == 0) throw new InvalidDataException(field + " missing " + ground);
                extent = tiles[0].bounds;
                foreach (var tile in tiles) extent.Encapsulate(tile.bounds);
                hall = field == "PaleKeep";
                material = tiles[0].sharedMaterial;
                materialMetres = XZ(tiles[0].bounds.size);
                if (!material) throw new InvalidDataException(field + " missing exterior ground material");
                floor = (field == "PaleKeep" || field == "KeepTerrace" ? -12f :
                    Mathf.Min(0, tiles.Min(r => r.bounds.min.y))) - .12f;
                try
                {
                    foreach (var tile in tiles)
                    {
                        var go = new GameObject("R40 height probe") { hideFlags = HideFlags.HideAndDontSave };
                        go.transform.SetParent(tile.transform, false);
                        var c = go.AddComponent<MeshCollider>();
                        surfaces.Add(c);
                        c.sharedMesh = tile.GetComponent<MeshFilter>().sharedMesh;
                    }
                    Physics.SyncTransforms();
                }
                catch { Dispose(); throw; }
            }
            public void Dispose()
            {
                foreach (var c in surfaces.Concat(backingMeshes.Values)) if (c) Object.DestroyImmediate(c.gameObject);
            }

            // Probe the visible surface, including broad cliffs and distant hills whose centres
            // lie outside the sightline. Never count empty space inside a renderer's bounding box.
            public bool BackingHit(MeshRenderer r,Vector2 p,out Vector3 point)
            {
                point=default;
                var b=r.bounds;
                if (p.x<b.min.x || p.x>b.max.x || p.y<b.min.z || p.y>b.max.z) return false;
                if (!backingMeshes.TryGetValue(r,out var collider))
                {
                    var probe=new GameObject("R40 backing probe"){hideFlags=HideFlags.HideAndDontSave};
                    probe.transform.SetParent(r.transform,false);
                    collider=probe.AddComponent<MeshCollider>();
                    backingMeshes.Add(r,collider);
                    collider.sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
                    Physics.SyncTransforms();
                }
                if (!collider.Raycast(new Ray(At(p,b.max.y+1),Vector3.down),out var hit,b.size.y+2)) return false;
                point=hit.point;
                return true;
            }
            // Keep depressions and the bailey clear. At the end of a painted landscape, trace its
            // actual rim height and carry that contour downhill over the next 26 m.
            public float JoinRim(Vector2 p,float bed)
            {
                if (hall) return bed;
                float inset = Mathf.Min(p.x-extent.min.x,extent.max.x-p.x,p.y-extent.min.z,extent.max.z-p.y);
                if (inset >= 9f || inset <= -26f) return bed;
                var rim = new Vector2(Mathf.Clamp(p.x,extent.min.x+.06f,extent.max.x-.06f),
                    Mathf.Clamp(p.y,extent.min.z+.06f,extent.max.z-.06f));
                float mix = 1f-Mathf.SmoothStep(0,1,inset < 0 ? -inset/26 : inset/9);
                return Mathf.Lerp(bed,Height(rim,floor)-.16f,mix);
            }
            public float Height(Vector2 p, float skirt)
            {
                var ray = new Ray(At(p, 200f), Vector3.down);
                foreach (var c in surfaces)
                    if (c.bounds.IntersectRay(ray) && c.Raycast(ray, out var hit, 400f))
                        return Mathf.Max(skirt, hit.point.y);
                return skirt;
            }
        }

        sealed class Site
        {
            readonly string field;
            readonly Transform root;
            readonly Vector2[] boundary;
            readonly Vector2 min, max;
            readonly bool round;
            readonly Vector2 centre;
            readonly float walkRadius;
            public string Band => round ? $"band={walkRadius:F0}-{walkRadius+30:F0}m skirtRadius={width*.5f:F0}m" : "band=42m";
            readonly MeshRenderer[] authored;
            readonly System.Random rng;
            public float width => max.x - min.x;
            public float length => max.y - min.y;
            public int placed;
            float RandomRange(float a, float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());

            public Site(string field, BattleMarkers m, MeshRenderer[] authored, Transform root)
            {
                this.field = field; this.root = root; this.authored = authored;
                centre = XZ(m.centre);
                walkRadius = m.radius;
                round = m.gameObject.scene.GetRootGameObjects().Any(o => o.name == R40Grow.Root);
                boundary = Outline(m);
                var padding = Vector2.one * 130f;
                min = round ? centre - Vector2.one*(walkRadius+100f) : boundary.Aggregate(Vector2.Min) - padding;
                max = round ? centre + Vector2.one*(walkRadius+100f) : boundary.Aggregate(Vector2.Max) + padding;
                rng = new System.Random(4031 + Array.IndexOf(Fields,field));
            }

            float Distance(Vector2 p)
            {
                if (round) return Vector2.Distance(p,centre)-walkRadius;
                bool inside = false;
                float sq = float.PositiveInfinity;
                for (int i = 0, j = boundary.Length-1; i < boundary.Length; j = i++)
                {
                    Vector2 a = boundary[j], b = boundary[i], ab = b-a;
                    if ((a.y > p.y) != (b.y > p.y) && p.x < a.x + (p.y-a.y)*ab.x/ab.y) inside = !inside;
                    float t = Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(.00001f,ab.sqrMagnitude));
                    sq = Mathf.Min(sq,(p-(a+ab*t)).sqrMagnitude);
                }
                return (inside ? -1f : 1f)*Mathf.Sqrt(sq);
            }

            float SkirtY(TerrainSurface s, Vector2 p, float d)
            {
                float relief = Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,52,d));
                float bed = s.floor + relief*(.8f + 3.2f*Mathf.PerlinNoise(p.x*.048f+43,p.y*.048f+18));
                return s.JoinRim(p,bed);
            }

            public void Ground(TerrainSurface s)
            {
                // A single ground draw under the whole footprint. Sample a quiet patch of the field UV
                // instead of reproducing its roads, compass or throne beneath the outer landscape.
                int nx = Mathf.CeilToInt(width/3f), nz = Mathf.CeilToInt(length/3f);
                var v = new Vector3[(nx+1)*(nz+1)]; var shade = new Vector3[v.Length];
                var uv = new Vector2[v.Length]; var colours = new Color32[v.Length];
                var faces = new List<int>(); var outer = new List<int>();
                for (int z=0; z<=nz; z++)
                for (int x=0; x<=nx; x++)
                {
                    int i = z*(nx+1)+x;
                    var p = new Vector2(Mathf.Lerp(min.x,max.x,(float)x/nx),Mathf.Lerp(min.y,max.y,(float)z/nz));
                    if (round)
                    {
                        // Concentric square rings mapped to a disk. The outer vertices are all 150 m out.
                        var offset = p-centre;
                        p = centre + offset.normalized*Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y));
                    }
                    float d = Distance(p), y = SkirtY(s,p,d);
                    v[i] = At(p,y);
                    uv[i] = field == "KeepTerrace" ? p*.125f : new Vector2(
                        .09f + .13f*Mathf.PingPong(p.x/(.13f*s.materialMetres.x),1),
                        .16f + .32f*Mathf.PingPong(p.y/(.32f*s.materialMetres.y),1));
                    shade[i] = At(p,s.Height(p,y)+.11f);
                    colours[i] = new Color(.055f,.042f,.077f,.80f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(42,88,d)));
                    if (x == 0 || z == 0) continue;
                    int a = i-nx-2, b = i-nx-1, c = i-1;
                    int[] quad = {a,c,b,b,c,i};
                    faces.AddRange(quad);
                    if (colours[a].a+colours[b].a+colours[c].a+colours[i].a > 0) outer.AddRange(quad);
                }
                Mesh Surface(string name,Vector3[] vertices,List<int> triangles)
                {
                    var mesh = new Mesh {name = name, vertices = vertices, uv = uv};
                    mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateTangents();
                    return mesh;
                }
                Draw("Skirt",Surface("R40 skirt",v,faces),new[] {s.material});
                var fade = Surface("R40 falloff",shade,outer);
                fade.colors32 = colours;
                var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "R40 distance shade" };
                mat.SetFloat("_Surface",1); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite",0); mat.SetOverrideTag("RenderType","Transparent"); mat.renderQueue = 3000;
                Draw("Distance shade",fade,new[] {mat});
            }

            MeshRenderer Draw(string name,Mesh mesh,Material[] materials)
            {
                var go = new GameObject(name) {layer = 2}; // Ignore Raycast: no navigation, source or camera walls
                go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = materials; r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
                return r;
            }

            public void Dress(TerrainSurface s)
            {
                var tint = WorldKit.Hex(field switch
                {
                    "PaleKeep" or "KeepTerrace" => "ABA1C2",
                    "ColdHarrow" or "Blackfen" => "92B4AD",
                    "GallowsHeath" => "B9A480",
                    "RedwaterGate" => "AB9D88",
                    "Cinderwick" or "CinderSeat" => "BC9677",
                    "Rimewatch" => "99AECB",
                    _ => "ABA0BB"
                });
                var finishes = new Dictionary<Material,Material>();
                Material Recede(Material source)
                {
                    if (finishes.TryGetValue(source,out var finish)) return finish;
                    finish = new Material(source) { name = "R40 " + field + " " + source.name };
                    foreach (var property in new[] { "_BaseColor","_Color" })
                        if (source.HasProperty(property)) finish.SetColor(property,source.GetColor(property)*tint);
                    finish.DisableKeyword("_EMISSION");
                    finishes.Add(source,finish);
                    return finish;
                }
                var art = Palette(field).Select(path =>
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path+".prefab");
                    if (!prefab) throw new FileNotFoundException("Missing owned POLYGON model",path);
                    var f = prefab.GetComponentsInChildren<MeshFilter>().First(m => m.sharedMesh && m.GetComponent<MeshRenderer>());
                    var local = authored.FirstOrDefault(r => r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh == f.sharedMesh);
                    return (filter:f, mats:(local ? local : f.GetComponent<MeshRenderer>()).sharedMaterials.Select(Recede).ToArray());
                }).ToArray();
                var obstacles = authored.Select(r => r.bounds).Where(b => b.size.y > .65f &&
                    b.size.x < 50 && b.size.z < 50).ToList();
                bool plateau = field == "PaleKeep" || field == "KeepTerrace";
                MeshRenderer Place(int slot,Vector2 p,float size,float yaw,bool cliff = false)
                {
                    float d = Distance(p);
                    if (d < 4f) return null;
                    var model = art[slot];
                    var r = Draw(cliff ? "Escarpment" : "Outfield",model.filter.sharedMesh,model.mats);
                    var t = r.transform;
                    t.rotation = Quaternion.Euler(0,yaw,0)*model.filter.transform.rotation;
                    t.localScale = model.filter.transform.lossyScale;
                    var b = r.bounds.size;
                    // Preserve stock proportions for dressing. Shelf faces have a specified vertical drop.
                    float k = size/Mathf.Max(b.x,Mathf.Max(b.y,b.z));
                    t.localScale *= k;
                    if (cliff)
                    {
                        var sc = t.localScale; sc.y *= 11.4f/Mathf.Max(.01f,r.bounds.size.y); t.localScale = sc;
                    }
                    b = r.bounds.size;
                    float y = s.Height(p,SkirtY(s,p,d));
                    if (cliff) y = field == "PaleKeep" ? s.floor : -7.65f;
                    t.position += At(p,y - (cliff ? .12f : b.y*.09f)) -
                        new Vector3(r.bounds.center.x,r.bounds.min.y,r.bounds.center.z);
                    bool acrossStairs = cliff && (Mathf.Abs(r.bounds.center.x)-r.bounds.extents.x < 6f ||
                        Mathf.Abs(r.bounds.center.z)-r.bounds.extents.z < 6f);
                    float footprint = new Vector2(b.x,b.z).magnitude*.5f;
                    if (acrossStairs || Distance(XZ(r.bounds.center)) < footprint+.75f ||
                        (round && Distance(XZ(r.bounds.center))+footprint > 30f) ||
                        (!cliff && obstacles.Any(bounds => bounds.Intersects(r.bounds))))
                    { Object.DestroyImmediate(t.gameObject); return null; }
                    obstacles.Add(r.bounds); placed++;
                    return r;
                }

                // A lower broken scarp outside the terrace and behind its stair landings. Leave the
                // axes of all four processional stairs open so their descent is visible through the wards.
                if (plateau)
                    for (int side=0; side<4; side++)
                    for (int k=-3; k<=3; k++)
                    {
                        if (k == 0) continue;
                        var p = Quaternion.Euler(0,90*side,0)*new Vector3(k*8f+Mathf.Sign(k)*4f,0,field=="PaleKeep" ? 39f : 36f);
                        Place(2,XZ(p),RandomRange(10,14),90*side+RandomRange(-14,14),true);
                    }

                // Jittered groups leave breathing room between distinct ruins, copses and talus fans.
                for (float z=min.y+58; z<max.y-58; z+=11)
                for (float x=min.x+58; x<max.x-58; x+=11)
                {
                    var p = new Vector2(x+RandomRange(-4,4),z+RandomRange(-4,4));
                    float d = Distance(p);
                    if (d < 5 || d > (round ? 30 : 70) || (d > 44 && rng.Next(3) != 0)) continue;
                    float angle = RandomRange(0,360);
                    var along = new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));
                    Place(rng.Next(4)==0 ? 1 : 0,p,RandomRange(3.6f,7.4f),angle);
                    Place(1,p+along*3.7f,RandomRange(1.7f,3.8f),angle+RandomRange(12,76));
                    Place(2,p-along*3.1f,RandomRange(1.6f,3.4f),RandomRange(0,360));
                }

                if (!round) return;
                var backdrop = authored.Where(r => r.name!="GroundVisual" && r.bounds.size.y>.75f &&
                        r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && r.sharedMaterial && r.sharedMaterial.renderQueue<3000)
                    .Concat(root.GetComponentsInChildren<MeshRenderer>().Where(r => r.name=="Outfield")).ToList();
                foreach (var r in authored.Where(r => r.bounds.size.x<100 && r.bounds.size.z<100))
                {
                    Vector2 off = XZ(r.bounds.center)-centre;
                    var half = XZ(r.bounds.extents);
                    var abs = new Vector2(Mathf.Abs(off.x),Mathf.Abs(off.y));
                    if (Vector2.Max(Vector2.zero,abs-half).magnitude>walkRadius+15 || (abs+half).magnitude<walkRadius-15) continue;
                    var basePoint=XZ(r.bounds.center);
                    float height=r.bounds.max.y-s.Height(basePoint,SkirtY(s,basePoint,Distance(basePoint)));
                    if (height<=8) continue; // includes short battlements mounted on tall walls
                    Vector2 forward=off.normalized, side=new Vector2(-forward.y,forward.x);
                    float requiredDepth=Mathf.Max(off.magnitude+4,walkRadius+14);
                    var lod=r.GetComponentInParent<LODGroup>();
                    Vector3 support=default;
                    bool Behind(MeshRenderer other)
                    {
                        if (other==r) return false;
                        var b=other.bounds;
                        var v=XZ(b.center)-centre;
                        float depth=Vector2.Dot(v,forward), lateral=Vector2.Dot(v,side);
                        float Span(Vector2 axis) => Mathf.Abs(axis.x)*b.extents.x+Mathf.Abs(axis.y)*b.extents.z;
                        float start=Mathf.Max(requiredDepth,depth-Span(forward)), end=Mathf.Min(width*.5f-3,depth+Span(forward));
                        float left=Mathf.Max(-9,lateral-Span(side)), right=Mathf.Min(9,lateral+Span(side));
                        if (start>=end || left>=right || (lod && other.GetComponentInParent<LODGroup>()==lod)) return false;
                        bool Hit(float along,float across)
                        {
                            var p=centre+forward*along+side*across;
                            if (Vector2.Distance(p,centre)>=width*.5f-3 || !s.BackingHit(other,p,out var hit)) return false;
                            if (hit.y<s.Height(p,SkirtY(s,p,Distance(p)))+.75f) return false;
                            support=hit;
                            return true;
                        }
                        if (Hit(Mathf.Clamp(depth,start,end),Mathf.Clamp(lateral,left,right))) return true;
                        int rows=Mathf.CeilToInt((end-start)/1.5f), cols=Mathf.CeilToInt((right-left)/1.5f);
                        for (int i=0;i<rows;i++)
                        for (int j=0;j<cols;j++)
                            if (Hit(Mathf.Lerp(start,end,(i+.5f)/rows),Mathf.Lerp(left,right,(j+.5f)/cols))) return true;
                        return false;
                    }
                    var back = backdrop.FirstOrDefault(Behind);
                    if (!back)
                    {
                        // Only search sites that can meet the required depth. A broad landmark
                        // can leave a narrow pocket for a smaller tree or ruin at the outer edge.
                        foreach (float size in new[]{4.8f,3.4f,2.4f})
                        {
                            for (float depth=walkRadius+29; !back && depth>=requiredDepth; depth-=1f)
                            foreach (float lateral in new[]{0f,-3,3,-6,6,-8,8})
                            {
                                var p=centre+forward*depth+side*lateral;
                                var candidate=Place(size>4 ? 0 : 1,p,size,RandomRange(0,360));
                                if (!candidate) continue;
                                backdrop.Add(candidate);
                                if (Behind(candidate)) { back=candidate; break; }
                            }
                            if (back) break;
                        }
                    }
                    if (!back) throw new InvalidDataException($"Missing outward dressing for {field}/{r.name} at {r.bounds.center}, required depth {requiredDepth:F1}m");
                    Debug.Log($"[Fields] backed {field} {r.name} topAboveGround={height:F1}m at={r.bounds.center:F1} behind={back.name} hit={support:F2}");
                }
            }
        }
    }
}
