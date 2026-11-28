using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static class R40Grow
    {
        public const string Root = "R40_Grow";
        public static readonly string[] Fields = { "ColdHarrow", "GallowsHeath" };
        const float Radius = 50f;
        const int Sides = 48;
        const string Archive = "Authored poses";
        const string Fantasy = WorldKit.DFA;
        const string Bone = Fantasy + "Props/SM_Prop_Bone_Pile_02";
        const string Grave = Fantasy + "Props/SM_Prop_Tomb_Stone_04";
        const string Rock = Fantasy + "Environment/SM_Env_Rock_03";
        const string Wall = Fantasy + "Building/SM_Bld_Wall_Ruin_04";
        const string Tree = WorldKit.SWE + "SM_Env_Tree_Dead_02";

        static Vector3 Direction(float angle) => Quaternion.Euler(0,angle,0)*Vector3.forward;
        static Vector2 XZ(Vector3 point) => new Vector2(point.x,point.z);
        static float Separation(Vector3 a, Vector3 b) => Vector2.Distance(XZ(a),XZ(b));
        static void Check(bool ok, string why) { if (!ok) throw new InvalidDataException(why); }

        [MenuItem("Gravemarch/Round 40/Grow Purge fields")]
        public static void Build() => Run(true);
        internal static void RestoreSmallFields() => Run(false);
        public static void VerifyRepeat() => Run(true,true);

        static void Run(bool grow,bool verifyRepeat=false)
        {
            Check(!EditorApplication.isPlayingOrWillChangePlaymode &&
                !Enumerable.Range(0,SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty),
                "Field growth needs clean scenes in edit mode.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string field in Fields)
                {
                    var scene = EditorSceneManager.OpenScene(R40Edges.ScenePath(field),OpenSceneMode.Single);
                    var roots = scene.GetRootGameObjects();
                    var m = roots.Select(o => o.GetComponent<BattleMarkers>()).Single(b => b);
                    var old = roots.SingleOrDefault(o => o.name == Root);
                    bool wasGrown = old;
                    if (verifyRepeat) Check(old && Application.isBatchMode,"VerifyRepeat requires the saved grown scene in a batch editor.");
                    var expected=verifyRepeat ? LayoutRows(m,old.transform) : null;
                    if (old) Restore(m,old);
                    Check(m.radius == 33 && m.halfExtents == new Vector2(35,35), "Unexpected source dimensions " + field);
                    if (!grow && !wasGrown) continue;
                    if (grow) new Field(field,m,verifyRepeat ? "Logs/r40_purge_fields/repeat" : "Logs/r40_purge_fields").Build();
                    if (verifyRepeat)
                    {
                        var rebuilt=scene.GetRootGameObjects().Single(o => o.name==Root);
                        Check(expected.SequenceEqual(LayoutRows(m,rebuilt.transform)),"Repeat layout differs: "+field);
                        R40Edges.VerifyRepeat(scene,field,m);
                        EditorSceneManager.OpenScene(scene.path,OpenSceneMode.Single); // discard the in-memory rehearsal
                        Debug.Log($"[Fields] repeat {field} objects={expected.Length} PASS");
                        continue;
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
                    scene = EditorSceneManager.OpenScene(scene.path,OpenSceneMode.Single);
                    var saved = scene.GetRootGameObjects().Select(o => o.GetComponent<BattleMarkers>()).Single(b => b);
                    Check(saved.radius == (grow ? Radius : 33) && saved.halfExtents == Vector2.one*(grow ? 52 : 35) &&
                        scene.GetRootGameObjects().Count(o => o.name == Root) == (grow ? 1 : 0), "Field did not round-trip: "+field);
                    if (grow) ValidateMarkers(saved);
                    Debug.Log($"[Fields] saved {field} radius={saved.radius} halfExtents={saved.halfExtents}");
                }
            }
            finally
            {
                if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }

        // Compare object identity within the hierarchy, active state, pose, collider footprint and
        // visible geometry after a real save/reload. Generated Unity file IDs may be reallocated.
        static string[] LayoutRows(BattleMarkers m,Transform root)
        {
            var scenery=m.gameObject.scene.GetRootGameObjects().Where(o => o==m.gameObject || o.name=="R35_Scenery" || o==root.gameObject);
            var archive=root.Find(Archive);
            return scenery.SelectMany(o => o.GetComponentsInChildren<Transform>(true)).Where(t => !t.IsChildOf(archive))
                .Select(t =>
                {
                    var f=t.GetComponent<MeshFilter>(); var c=t.GetComponent<Collider>();
                    return FormattableString.Invariant($"{Field.Address(t)} {t.gameObject.activeSelf} {t.localPosition:F3} {t.localRotation:F3} {t.localScale:F3} {(f && f.sharedMesh ? f.sharedMesh.vertexCount : -1)} {(c ? c.bounds.size.ToString("F2") : "-")}");
                }).OrderBy(s => s,StringComparer.Ordinal).ToArray();
        }

        // Local poses refer to the authored objects by persistent scene ID, including duplicate
        // names. The EditorOnly archive travels with the scene, so another copy can rebuild it.
        static void Restore(BattleMarkers m, GameObject root)
        {
            var archive = root.transform.Find(Archive);
            Check(archive && archive.CompareTag("EditorOnly") && archive.childCount > 0, "Missing authored field poses");
            foreach (Transform pose in archive)
            {
                Check(GlobalObjectId.TryParse(pose.name.Substring(1),out var id), "Invalid field pose "+pose.name);
                var t = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Transform;
                Check(t && t.gameObject.scene == m.gameObject.scene && !t.IsChildOf(root.transform), "Unresolved field pose "+id);
                t.SetLocalPositionAndRotation(pose.localPosition,pose.localRotation);
                t.localScale = pose.localScale;
                t.gameObject.SetActive(pose.name[0] == '+');
            }
            Object.DestroyImmediate(root);
            m.radius = 33; m.halfExtents = Vector2.one*35;
            Physics.SyncTransforms();
        }

        static void ValidateMarkers(BattleMarkers m)
        {
            Check(m.startCorners.Length == 3 && m.edgeSpawns.Length == 10 && m.placeSlots.Length == 8 &&
                m.placeSlots.Contains(m.placeMiddle) && m.gateA == m.holdGateA.inside && m.gateB == m.holdGateB.inside,
                "Incomplete Purge markers");
            for (int i=0; i<8; i++)
            for (int j=0; j<i; j++)
                Check(Separation(m.placeSlots[i].position,m.placeSlots[j].position) >= 25, "Place slots overlap");
            foreach (var gate in new[]{m.holdGateA,m.holdGateB})
                Check(gate.block && (gate.lift || gate.hinges.Length == 2) &&
                    Mathf.Abs(Separation(gate.transform.position,m.centre)-m.radius)<.1f, "Gate assembly off edge");
        }

        sealed class Field
        {
            readonly BattleMarkers m;
            readonly string field, recordDir;
            readonly bool heath;
            readonly Transform root, archive;
            readonly Collider ground;
            readonly HashSet<Transform> remembered = new();
            readonly List<Vector3> cover = new();
            readonly Dictionary<Mesh, Material[]> fieldMaterials = new();
            readonly Dictionary<Material, Material> accents = new();
            // WorldKit baked opaque meshes into shadow-only batches. Match their source vertices
            // in field space so retiring a wall or moving a gate also updates its cast shadow.
            readonly Dictionary<Vector3Int,int> shadowOwners = new();
            readonly List<(Transform anchor, Matrix4x4 from)> movedShadows = new();

            public Field(string field, BattleMarkers markers,string recordDir)
            {
                this.field = field; m = markers; heath = field == "GallowsHeath";
                this.recordDir=recordDir;
                ground = m.transform.Find("Ground").GetComponent<Collider>();
                foreach (var f in m.GetComponentsInChildren<MeshFilter>())
                    if (f.sharedMesh && !fieldMaterials.ContainsKey(f.sharedMesh) && f.TryGetComponent<MeshRenderer>(out var r) &&
                        r.enabled && r.shadowCastingMode!=ShadowCastingMode.ShadowsOnly && r.sharedMaterials.All(mat => mat))
                        fieldMaterials.Add(f.sharedMesh,r.sharedMaterials);
                root = new GameObject(Root).transform;
                archive = WorldKit.Group(root,Archive);
                archive.tag = "EditorOnly";
            }

            void Remember(Transform t)
            {
                if (!remembered.Add(t)) return;
                var id = GlobalObjectId.GetGlobalObjectIdSlow(t);
                Check(id.targetObjectId != 0,"Expected a saved scene object: "+t.name);
                var pose = WorldKit.Group(archive,(t.gameObject.activeSelf ? "+" : "-")+id);
                pose.SetLocalPositionAndRotation(t.localPosition,t.localRotation);
                pose.localScale = t.localScale;
            }

            void Retire(Transform t)
            {
                Remember(t);
                IndexShadow(t,0);
                Debug.Log($"[Fields] thin {field} {Address(t)} at={t.position:F2}");
                t.gameObject.SetActive(false);
            }

            static Vector3Int VertexKey(Vector3 v) => Vector3Int.RoundToInt(v*100f);

            void IndexShadow(Transform branch,int owner)
            {
                foreach (var f in branch.GetComponentsInChildren<MeshFilter>())
                {
                    if (!f.sharedMesh || !f.TryGetComponent<MeshRenderer>(out var r) || r.shadowCastingMode!=ShadowCastingMode.Off) continue;
                    var toField=m.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
                    foreach (var vertex in f.sharedMesh.vertices)
                        shadowOwners[VertexKey(toField.MultiplyPoint3x4(vertex))]=owner;
                }
            }

            void TrackGateShadow(Transform t)
            {
                movedShadows.Add((t,t.worldToLocalMatrix));
                IndexShadow(t,movedShadows.Count);
            }

            void UpdateShadowBatches()
            {
                foreach (var source in m.transform.Find("Shadows").GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=source.sharedMesh;
                    var v=mesh.vertices;
                    var owners=new int[v.Length];
                    var toField=m.transform.worldToLocalMatrix*source.transform.localToWorldMatrix;
                    for (int i=0;i<v.Length;i++)
                        if (!shadowOwners.TryGetValue(VertexKey(toField.MultiplyPoint3x4(v[i])),out owners[i])) owners[i]=-1;
                    if (owners.All(i => i<0)) continue;
                    // The source batches were combined without welding separate objects.
                    var indices=mesh.triangles; var kept=new List<int>(indices.Length);
                    for (int i=0;i<indices.Length;i+=3)
                    {
                        if (owners[indices[i]]==0 && owners[indices[i+1]]==0 && owners[indices[i+2]]==0) continue;
                        kept.Add(indices[i]); kept.Add(indices[i+1]); kept.Add(indices[i+2]);
                    }
                    for (int i=0;i<v.Length;i++)
                    {
                        if (owners[i]<=0) continue;
                        var move=movedShadows[owners[i]-1];
                        var delta=source.transform.worldToLocalMatrix*move.anchor.localToWorldMatrix*move.from*source.transform.localToWorldMatrix;
                        v[i]=delta.MultiplyPoint3x4(v[i]);
                    }
                    if (kept.Count>0)
                    {
                        var replacement=Object.Instantiate(source.gameObject,root,true);
                        var edited=Object.Instantiate(mesh);
                        edited.name=field+" grown "+mesh.name; edited.vertices=v; edited.triangles=kept.ToArray(); edited.RecalculateBounds();
                        replacement.GetComponent<MeshFilter>().sharedMesh=edited;
                    }
                    Remember(source.transform); source.gameObject.SetActive(false);
                }
            }

            internal static string Address(Transform t) => t.parent ? Address(t.parent)+"/"+t.name+"["+t.GetSiblingIndex()+"]" : t.name;

            void Inventory()
            {
                var lines = new List<string>{"path\tmesh\tcentreXYZ\tsizeXYZ\tnear_m\tfar_m"};
                foreach (var r in m.gameObject.scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MeshRenderer>())
                    .Where(r => r.enabled && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly))
                {
                    var b = r.bounds;
                    var d = XZ(b.center-m.centre); d = new Vector2(Mathf.Abs(d.x),Mathf.Abs(d.y));
                    var e = XZ(b.extents);
                    float near = Vector2.Max(Vector2.zero,d-e).magnitude, far = (d+e).magnitude;
                    if (far < 33 || near > Radius) continue;
                    var filter = r.GetComponent<MeshFilter>();
                    string mesh = filter && filter.sharedMesh ? filter.sharedMesh.name : r.name;
                    lines.Add(FormattableString.Invariant($"{Address(r.transform)}\t{mesh}\t{b.center:F2}\t{b.size:F2}\t{near:F2}\t{far:F2}"));
                }
                lines.Sort(1,lines.Count-1,StringComparer.Ordinal);
                Check(lines.Count>1,"Empty rim inventory: "+field);
                Directory.CreateDirectory(recordDir);
                string file = Path.Combine(recordDir,field+"_rim.tsv");
                File.WriteAllLines(file,lines);
                Debug.Log($"[Fields] inventoried {field} renderers={lines.Count-1} file={file}");
            }

            Vector3 Floor(Vector3 p)
            {
                var ray = new Ray(new Vector3(p.x,60,p.z),Vector3.down);
                Check(ground.Raycast(ray,out var hit,120),"Missing authored ground at "+p);
                return hit.point;
            }

            public void Build()
            {
                Inventory();
                // Carry the painted ground, collider, assembled masonry, caster batches, pools,
                // lights and cover together. Heights stay authored and both ground contours match.
                Check(m.transform.position == Vector3.zero && m.transform.localScale == Vector3.one,"Unexpected field basis");
                foreach (var t in m.gameObject.scene.GetRootGameObjects().Where(o => o == m.gameObject || o.name == "R35_Scenery").Select(o => o.transform))
                {
                    Remember(t);
                    t.localScale = new Vector3(Radius/35f,1,Radius/35f);
                }
                m.radius = Radius; m.halfExtents = Vector2.one*52;
                Physics.SyncTransforms();

                var blockers = m.transform.Find("Blockers");
                string[] coldWalls = {"B_North","B_NE","B_East","B_SE","B_South","B_SW","B_West","B_NW"};
                var oldWalls = blockers.Cast<Transform>().Where(t => heath ? t.name.StartsWith("B_Edge_",StringComparison.Ordinal) :
                    coldWalls.Contains(t.name)).ToArray();
                Check(oldWalls.Length == 8,"Expected eight old perimeter boxes in "+field);
                var thin=oldWalls.Select(t => (piece:t,why:"superseded edge collider")).ToList();
                if (heath)
                {
                    // Retain short dry-stone ruins outside the round walk, with breaks between them.
                    int section = 0;
                    foreach (Transform t in m.transform.Find("Dressing"))
                        if (t.name.StartsWith("DryStone_") || (t.name.StartsWith("SM_Bld_Wall_Ruin_") && section++ % 4 != 0))
                            thin.Add((t,t.name.StartsWith("DryStone_") ? "old continuous base" : "break old wall run"));
                }
                else
                {
                    // Open the scrub at the marsh approach. Trunk colliders, masonry and effigies stay paired.
                    int tuft = 0;
                    foreach (Transform t in m.transform.Find("Swamp"))
                    {
                        float d = Separation(t.position,m.centre);
                        if (d>=35 && d<=50 && (t.name.Contains("Reeds") || t.name.Contains("Toetoe")) && tuft++%3 == 1)
                            thin.Add((t,"open marsh approach"));
                    }
                }
                // Includes non-rendering barriers and any vegetation brought into the annulus by growth.
                var plan=thin.Select(item => FormattableString.Invariant(
                    $"{Address(item.piece)}\t{m.transform.InverseTransformPoint(item.piece.position):F2}\t{item.piece.position:F2}\t{item.why}"));
                File.WriteAllLines(Path.Combine(recordDir,field+"_thin.tsv"),new[]{"path\tauthoredXYZ\tgrownXYZ\treason"}.Concat(plan));
                foreach (var item in thin) Retire(item.piece);
                MoveGate(m.holdGateA); MoveGate(m.holdGateB);
                UpdateShadowBatches();
                Remember(m.gate); m.gate.SetPositionAndRotation(m.gateB.position,m.gateB.rotation);
                Perimeter();
                Garden();
                Physics.SyncTransforms();
                var before = m.gameObject.scene.GetRootGameObjects();
                try
                {
                    // Same extra rock/tree capsules as Battle.Begin. These belong only to this edition of the grid.
                    NavGrid.Solidify();
                    var nav = NavGrid.Build(m.placeMiddle.position,Radius);
                    var cells = Enumerable.Range(0,nav.w*nav.h).Where(nav.IsWalk).Select(nav.Centre).ToArray();
                    Check(cells.Length >= 6300 && cells.Length <= 7700 && cells.All(p => Separation(p,m.centre)<=Radius+.1f),
                        field+" flooded walkable m2="+cells.Length+"; check perimeter and ground");
                    PlaceMarkers(nav,cells);
                    ValidateMarkers(m);
                    Debug.Log($"[Fields] layout {field} walkable={cells.Length}m2 slots=8 corners=3 gates=2 mouths={m.edgeSpawns.Length} cover={cover.Count}");
                }
                finally
                {
                    foreach (var go in m.gameObject.scene.GetRootGameObjects().Except(before).Where(o => o.name == "GM_SolidProps"))
                        Object.DestroyImmediate(go);
                }
            }

            void MoveGate(HoldGate gate)
            {
                var t = gate.transform;
                Vector3 outward = t.position-m.centre; outward.y = 0; outward.Normalize();
                if (heath)
                {
                    // Intersect the painted S-shaped cart track with the circle in its authored UV space.
                    float low=0, high=35, sign=Mathf.Sign(outward.z);
                    for (int i=0;i<18;i++)
                    {
                        float z=sign*(low+high)*.5f;
                        float x=-.6f*z+7*Mathf.Sin(z*.09f)-6;
                        outward=m.transform.TransformPoint(new Vector3(x,0,z))-m.centre;
                        if (outward.magnitude>Radius) high=Mathf.Abs(z); else low=Mathf.Abs(z);
                    }
                    outward.Normalize();
                }
                var at = Floor(m.centre+outward*Radius);
                var delta = at-t.position;
                // Cold Harrow's lifting leaf belongs to the Wight Gate mesh in Architecture.
                if (gate.lift && !gate.lift.IsChildOf(t))
                {
                    Transform wall = gate.lift;
                    while (wall.parent && wall.parent.name != "Architecture") wall = wall.parent;
                    Check(wall.name=="SM_Bld_Wall_L_Gate_02","Unexpected detached Wight Gate");
                    Remember(wall); TrackGateShadow(wall); wall.position += delta;
                }
                Remember(t); TrackGateShadow(t); t.position = at;
                if (heath) t.rotation = Quaternion.LookRotation(outward);
                Remember(gate.inside); Remember(gate.outside);
                gate.inside.SetPositionAndRotation(Floor(at-outward*2.2f),Quaternion.LookRotation(-outward));
                gate.outside.SetPositionAndRotation(Floor(at+outward*8),gate.inside.rotation);
            }

            void Perimeter()
            {
                var rim = WorldKit.Group(root,"Boundary");
                for (int i=0; i<Sides; i++)
                {
                    var a = Floor(m.centre+Direction(360f*i/Sides)*Radius);
                    var b = Floor(m.centre+Direction(360f*(i+1)/Sides)*Radius);
                    var p = Floor((a+b)*.5f);
                    Vector3 along = b-a; along.y = 0;
                    var segment = WorldKit.Group(rim,"Bank "+i);
                    segment.SetPositionAndRotation(p,Quaternion.LookRotation(along));
                    var barrier = segment.gameObject.AddComponent<BoxCollider>();
                    barrier.center = Vector3.up*2.5f;
                    barrier.size = new Vector3(.65f,7f,along.magnitude+.45f);
                    // Clip the masonry to the actual doorposts rather than dropping an entire
                    // 6.5 m chord on each side of a narrow gate. The continuous ward stays behind it.
                    float length=along.magnitude, left=length, right=length;
                    var tangent=along.normalized;
                    foreach (var gate in new[]{m.holdGateA,m.holdGateB})
                    {
                        var box=(BoxCollider)gate.block;
                        var centre=box.transform.TransformPoint(box.center);
                        float at=Vector3.Dot(centre-a,tangent);
                        float half=Mathf.Abs(Vector3.Dot(tangent,box.transform.TransformVector(Vector3.right*box.size.x*.5f)))+
                            Mathf.Abs(Vector3.Dot(tangent,box.transform.TransformVector(Vector3.forward*box.size.z*.5f)))+.3f;
                        if (at+half<0 || at-half>length || Separation(centre,a+tangent*at)>2) continue;
                        left=Mathf.Clamp(at-half,0,length); right=Mathf.Clamp(at+half,0,length);
                    }
                    void Stone(float from,float to)
                    {
                        if (to-from<.4f) return;
                        var foot=Floor(a+tangent*((from+to)*.5f));
                        var go=Art(heath ? Wall : Fantasy+"Building/SM_Bld_Wall_Ruin_05",segment,foot,0,1);
                        var bounds=WorldKit.BoundsOf(go);
                        bool longZ=bounds.size.z>bounds.size.x;
                        go.transform.rotation=Quaternion.LookRotation(along)*Quaternion.Euler(0,(longZ ? 0 : 90)+(i%2)*180,0);
                        float span=to-from+.22f;
                        go.transform.localScale=new Vector3((longZ ? 1.25f : span)/bounds.size.x,
                            (heath ? 1.18f : 1.42f)/bounds.size.y,(longZ ? span : 1.25f)/bounds.size.z);
                        Seat(go,foot-Vector3.up*.18f);
                    }
                    Stone(0,left); Stone(right,length);
                }
            }

            static void Seat(GameObject go,Vector3 p)
            {
                var b = WorldKit.BoundsOf(go);
                go.transform.position += p-new Vector3(b.center.x,b.min.y,b.center.z);
            }

            GameObject Art(string path,Transform parent,Vector3 p,float yaw,float scale)
            {
                var go = WorldKit.Put(path,parent,p,yaw,scale);
                Check(go,"Missing owned field art: "+path);
                Material Tint(Material source)
                {
                    Check(source && source.shader && source.shader.name!="Hidden/InternalErrorShader","Invalid field material for "+path);
                    if (accents.TryGetValue(source,out var cached)) return cached;
                    var finish = new Material(source) {name=field+" "+source.name};
                    string key = finish.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                    if (finish.HasProperty(key)) finish.SetColor(key,source.GetColor(key)*WorldKit.Hex(heath ? "D5BF93" : "ACCDC0"));
                    accents.Add(source,finish);
                    return finish;
                }
                foreach (var f in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!f.sharedMesh || !f.TryGetComponent<MeshRenderer>(out var r)) continue;
                    r.sharedMaterials = fieldMaterials.TryGetValue(f.sharedMesh,out var local) ? local : r.sharedMaterials.Select(Tint).ToArray();
                }
                return go;
            }

            void Garden()
            {
                // Broken burial rows in the Harrow; coppices and cairns along the heath track.
                var plots = WorldKit.Group(root,heath ? "Heath cairns" : "Outer burial plots");
                var obstacles=m.gameObject.scene.GetRootGameObjects().Where(o => o==m.gameObject || o.name=="R35_Scenery")
                    .SelectMany(o => o.GetComponentsInChildren<MeshRenderer>())
                    .Where(r => r.enabled && r.shadowCastingMode!=ShadowCastingMode.ShadowsOnly)
                    .Select(r => r.bounds).Where(b => b.size.y>.85f && b.size.x<75 && b.size.z<75).ToArray();
                bool Open(Vector3 p,float gap) => obstacles.All(b => b.min.y>p.y+2 || b.max.y<p.y+.4f ||
                    Separation(b.ClosestPoint(p),p)>gap);
                float[] bearings = heath ? new[]{22f,72,121,169,219,266,311} : new[]{27f,69,114,153,213,256,307};
                for (int i=0; i<bearings.Length; i++)
                {
                    var sites=from offset in new[]{0f,-4,4,-8,8,-12,12,-16,16}
                              from radius in new[]{i%2==0 ? 40.5f : 44.5f,38f,42f,46f,36f}
                              let d=Direction(bearings[i]+offset)
                              let lateral=Vector3.Cross(Vector3.up,d)
                              let at=Floor(m.centre+d*radius)
                              where Open(at,2.8f) && Open(at+lateral*3.1f,1) && Open(at-lateral*2.8f,1) &&
                                  cover.All(q => Separation(q,at)>9)
                              select (at,d,lateral);
                    using var candidates=sites.GetEnumerator();
                    if (!candidates.MoveNext()) continue; // Leave an already dressed sector open for combat.
                    var (p,outwards,along)=candidates.Current;
                    var group = WorldKit.Group(plots,"Plot "+(i+1));
                    float yaw = bearings[i]+(heath ? 34 : -18);
                    string prop = i%3==0 ? Tree : i%3==1 ? Wall : Rock;
                    var go = Art(prop,group,Floor(p),0,1);
                    var size = WorldKit.BoundsOf(go).size;
                    float limit = prop==Tree ? 6.5f : prop==Wall ? 5.2f : 3.8f;
                    float scale=limit/Mathf.Max(size.x,size.y,size.z);
                    go.transform.localScale *= scale;
                    go.transform.rotation=Quaternion.Euler(0,yaw,0);
                    Seat(go,Floor(p)-Vector3.up*.09f);
                    var b = WorldKit.BoundsOf(go);
                    // The wall/rock volume actually interrupts a pull. A trunk blocks only at its base.
                    var block = WorldKit.Group(group,"Cover");
                    block.position = new Vector3(b.center.x,b.min.y,b.center.z);
                    if (prop==Tree)
                    {
                        var trunk = block.gameObject.AddComponent<CapsuleCollider>();
                        trunk.radius=.38f; trunk.height=b.size.y; trunk.center=Vector3.up*b.extents.y;
                    }
                    else
                    {
                        block.rotation=Quaternion.Euler(0,yaw,0);
                        var box = block.gameObject.AddComponent<BoxCollider>();
                        box.size=Vector3.Scale(size*scale,new Vector3(.8f,.85f,.8f));
                        box.center = Vector3.up*box.size.y*.5f;
                    }
                    cover.Add(p);
                    Art(heath ? WorldKit.DFO+"Props/SM_Prop_Grave_01" : Grave,group,Floor(p+along*3.1f),yaw+12,.90f);
                    Art(Bone,group,Floor(p+along*2.7f-outwards*1.4f),yaw-42,.85f);
                    Art(heath ? WorldKit.SWE+"SM_Env_Bush_Bramble_01" : Fantasy+"Props/SM_Prop_Tomb_Stone_Basic_01",
                        group,Floor(p-along*2.8f),yaw+16,.75f);
                }
                Check(cover.Count>=3,"Too little open ground for the ring cover on "+field);
            }

            void PlaceMarkers(NavGrid nav,Vector3[] cells)
            {
                var reserved = new List<Vector3> {m.gateA.position,m.gateB.position};
                bool Clear(Vector3 p) => !Physics.CheckCapsule(p+Vector3.up*1.2f,p+Vector3.up*1.9f,1.05f,
                    Horde.GroundMask,QueryTriggerInteraction.Ignore);
                // Choose actual flooded ground near the design anchor, with stable ties and room for the capsule.
                Vector3 Pick(Vector3 anchor,float reach,Func<Vector3,bool> accept) =>
                    cells.Where(p => Separation(p,anchor)<=reach && accept(p)).OrderBy(p => (XZ(p)-XZ(anchor)).sqrMagnitude)
                        .ThenBy(p => p.z).ThenBy(p => p.x).First(p => Clear(p));
                void Move(Transform t,Vector3 p,bool faceIn)
                {
                    Remember(t); t.position = p;
                    if (faceIn) { var d = m.centre-p; d.y=0; t.rotation=Quaternion.LookRotation(d); }
                }
                foreach (var t in m.startCorners)
                {
                    var d = t.position-m.centre; d.y=0;
                    var p = Pick(m.centre+d.normalized*43,6,c => reserved.All(q => Separation(c,q)>=6));
                    Move(t,p,true); reserved.Add(p);
                }
                Move(m.heroStart,m.startCorners[0].position,true);
                foreach (var t in m.edgeSpawns)
                {
                    var d = t.position-m.centre; d.y=0;
                    var p = Pick(m.centre+d.normalized*46.5f,4,c => Separation(c,m.centre)>=44);
                    Move(t,p,true);
                }
                var places = new List<Vector3>();
                foreach (var t in m.placeSlots.OrderBy(t => t==m.placeMiddle ? 0 : 1))
                {
                    var anchor = places.Count == 0 ? t.position :
                        m.centre+Direction((heath ? 5 : 15)+(places.Count-1)*360f/7)*39.5f;
                    var p = Pick(anchor,8,c => reserved.All(q => Separation(c,q)>=7) &&
                        cover.All(q => Separation(c,q)>=4.5f) && places.All(q => Separation(c,q)>=25));
                    Move(t,p,false); places.Add(p);
                }
                foreach (var t in m.startCorners.Concat(m.edgeSpawns).Concat(m.placeSlots).Concat(new[]{m.gateA,m.gateB}))
                    Check(nav.IsWalk(t.position),"Unreachable field marker: "+t.name+" "+t.position);
            }
        }
    }
}
