using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    // Geometry shared by the Cold Harrow gate camera and the playable spells.
    public static class SorcererProps
    {
        public const float GlacierDiameter = 2.4f;
        static Transform MeshPart(Transform parent, string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        internal static void Finish(SorcererCatalogue cat, MeshRenderer renderer, string key)
        {
            // The original Synty renderer owns its atlas, normals, cutout and shadow passes.
            if (!key.StartsWith("glyph.tree")) return;
            AddVeins(renderer,cat.VeinMaterial,"Violet veins");
        }

        static MeshRenderer AddVeins(MeshRenderer renderer, Material material, string label)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) return null;
            var veins = MeshPart(renderer.transform,label,filter.sharedMesh,material);
            var overlay = veins.GetComponent<MeshRenderer>();
            overlay.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetVector("_Range",new Vector4(filter.sharedMesh.bounds.min.y,
                1/Mathf.Max(.001f,filter.sharedMesh.bounds.size.y),0,0));
            overlay.SetPropertyBlock(block);
            return overlay;
        }

        public static Transform Icicle(Transform parent, SorcererCatalogue cat, int index, Vector3 direction, float length, float thickness = 1)
        {
            bool fallback = cat.useFallbackIce;
            var mesh = fallback ? cat.iceFallback : cat.iceSpikes[index % cat.iceSpikes.Length];
            Vector3 size = mesh.bounds.size;
            Vector3 axis = fallback || size.y >= Mathf.Max(size.x,size.z) ? Vector3.up : size.z > size.x ? Vector3.forward : Vector3.right;
            var mat = cat.GlacierFinish;
            var spike = MeshPart(parent, "Icicle " + index, mesh, mat);
            float span = Vector3.Dot(axis, size);
            spike.localRotation = Quaternion.FromToRotation(axis, direction);
            spike.localScale = Vector3.one * (length / span);
            if(fallback)
            {
                float width=Mathf.Max(size.x,size.z)*spike.localScale.x;
                float narrow=Mathf.Min(1,length*.48f/Mathf.Max(width,.001f));
                spike.localScale=Vector3.Scale(spike.localScale,new Vector3(narrow,1,narrow));
            }
            var thinAxis = axis == Vector3.right ? Vector3.forward : Vector3.right;
            spike.localScale = Vector3.Scale(spike.localScale, Vector3.one + thinAxis * (thickness - 1));
            spike.localPosition = -(spike.localRotation * Vector3.Scale(mesh.bounds.center - axis * span / 2, spike.localScale));
            if (!cat.glacierFinish) AddVeins(spike.GetComponent<MeshRenderer>(),cat.coldVeins,"Cold fissures");
            return spike;
        }

        // Local blade directions and lengths in metres. Close-set blades share a ridge
        // on one side, with isolated points and broken shorter faces on the reverse.
        static readonly Vector4[] Crust = {
            new(.91f,.38f,.06f,.81f), new(.71f,.64f,.24f,.72f), new(.83f,.18f,-.46f,.58f),
            new(-.90f,-.23f,.22f,.77f), new(-.76f,-.49f,.41f,.59f), new(-.58f,.70f,.38f,.65f),
            new(.18f,.89f,-.41f,.73f), new(-.48f,.26f,-.84f,.63f), new(-.24f,.08f,-.97f,.53f),
            new(.14f,-.91f,-.39f,.66f), new(.54f,-.45f,.71f,.55f), new(-.09f,.23f,.97f,.70f)
        };

        public static Transform Boulder(Transform root, SorcererCatalogue cat)
        {
            var roll = new GameObject("Rolling ice").transform;
            roll.SetParent(root,false);
            var mesh = cat.iceCore;
            var core = MeshPart(roll, "Ice core", mesh, cat.GlacierFinish);
            var size = mesh.bounds.size;
            core.localScale = new Vector3(.98f / size.x, 1.06f / size.y, .90f / size.z);
            core.localPosition = -Vector3.Scale(mesh.bounds.center, core.localScale);
            for (int i = 0; i < Crust.Length; i++)
            {
                var blade = Crust[i];
                var d = new Vector3(blade.x,blade.y,blade.z).normalized;
                var spike = Icicle(roll,cat,i,d,blade.w,.59f + .11f*(i%3));
                var twist = Quaternion.AngleAxis(i * 71f, d);
                spike.localRotation = twist * spike.localRotation;
                spike.localPosition = twist * spike.localPosition + d * (.17f + .03f * Mathf.Cos(i * 3f));
            }
            // The editor measures real vertices for each crust. The player needs no readable meshes.
            roll.localScale *= cat.useFallbackIce ? cat.fallbackIceScale : cat.primaryIceScale;
            return roll;
        }

        public const float SkullWidth = .8f;

        public static void Skull(Transform root, SorcererCatalogue cat)
        {
            var shell = root.GetComponentInChildren<MeshFilter>();
            shell.sharedMesh = cat.boneMesh;
            var renderer = shell.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = cat.boneSlots;
            renderer.renderingLayerMask |= BodyLight.BodiesLayer;
            float width = shell.sharedMesh.bounds.size.x * Mathf.Abs(shell.transform.lossyScale.x);
            root.localScale *= SkullWidth / Mathf.Max(.001f, width);
            foreach (var seat in cat.eyeSeats)
            {
                var socket = shell.transform.TransformPoint(seat);
                Dot("Socket shadow", socket, new Vector3(.144f,.089f,.036f), cat.socket);
                Dot("Corpse-light", socket + root.forward*(.020f * SkullWidth), Vector3.one*.043f, cat.eye);
            }

            void Dot(string name, Vector3 center, Vector3 metres, Material material)
            {
                var dot = MeshPart(root,name,cat.socketMesh,material);
                dot.GetComponent<MeshRenderer>().renderingLayerMask |= BodyLight.BodiesLayer;
                Vector3 size = Vector3.Scale(cat.socketMesh.bounds.size, dot.lossyScale);
                metres *= SkullWidth;
                dot.localScale = new Vector3(metres.x/size.x, metres.y/size.y, metres.z/size.z);
                dot.position += center - dot.TransformPoint(cat.socketMesh.bounds.center);
            }
        }

        public static GameObject Bramble(Vector3 position, Vector3 facing, float radius, bool tree, int seed, Transform stage=null)
        {
            var root = new GameObject(tree ? "Hanging Tree" : "Witherbriar");
            if(stage) root.transform.SetParent(stage,false);
            root.transform.SetPositionAndRotation(position, Face(facing));
            var rng = new System.Random(seed);
            float Between(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
            var pieces = Enumerable.Range(1,tree ? 1 : 7).Select(i => {
                string key = tree ? "glyph.tree" + rng.Next(1,5) : "glyph.briar" + i;
                var go = Play(key,position,Vector3.forward,0,root.transform);
                if (!go) throw new System.InvalidOperationException("Missing " + key);
                foreach(var lod in go.GetComponentsInChildren<LODGroup>()) lod.ForceLOD(0);
                var b = BoundsOf(go);
                float width=Mathf.Min(Mathf.Max(b.size.x,b.size.z),(b.size.x+b.size.z)*.707107f);
                return (go,b,ratio:width/b.size.y);
            }).OrderBy(piece => piece.ratio).ToArray();
            Vector2[] sites = { new(-.22f,-.12f), new(.21f,-.19f), new(.02f,.25f), new(-.66f,.44f),
                new(.63f,.50f),new(.39f,-.73f),new(-.53f,-.59f) };
            for(int i=0;i<pieces.Length;i++)
            {
                var (go,b,ratio) = pieces[i];
                float height = tree ? 4.5f : i<3 ? Between(2.4f,Mathf.Max(2.4f,Mathf.Min(2.8f,2.2f/ratio))) : Between(1.5f,2);
                var pivot = new GameObject("Stem " + i).transform;
                pivot.SetParent(root.transform,false);
                var offset = tree ? Vector3.zero : new Vector3(sites[i].x,0,sites[i].y)*radius;
                pivot.localPosition = offset;
                Vector3 lean = tree ? Vector3.right : Vector3.Cross(Vector3.up,offset.normalized);
                pivot.localRotation = Quaternion.AngleAxis(tree ? 6 : i<3 ? 0 : Between(10,20),lean);
                go.transform.SetParent(pivot,false);
                go.transform.localRotation = Quaternion.Euler(0,Between(0,360),0);
                go.transform.localScale *= height/b.size.y;
                go.transform.localPosition = Vector3.zero;
                // Thin fence-like thorn meshes can exceed the width cap side-on. Pick an uneven
                // eligible yaw for a centre stem after fitting the owned model to its real height.
                if (!tree && i<3)
                {
                    for(int trial=0;trial<36;trial++)
                    {
                        var extent=BoundsOf(go).size;
                        if(Mathf.Max(extent.x,extent.z)<=2.2f) break;
                        go.transform.Rotate(0,10,0,Space.Self);
                    }
                }
                var posed = BoundsOf(go);
                go.transform.position += new Vector3(pivot.position.x-posed.center.x, pivot.position.y-posed.min.y,pivot.position.z-posed.center.z);
            }
            return root;
        }

        public static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
            var b = rs[0].bounds;
            foreach(var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        public static void Tips(MeshRenderer[] renderers,MaterialPropertyBlock block,float glow,float flash)
        {
            foreach (var r in renderers)
            {
                if (r.sharedMaterial != SorcererCatalogue.Current.VeinMaterial) continue;
                r.GetPropertyBlock(block);
                block.SetFloat("_Glow",Mathf.Min(1,glow*(.65f+.35f*flash)));
                r.SetPropertyBlock(block);
            }
        }
    }
}
