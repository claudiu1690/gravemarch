// MarchFields.jpg, 808 x 352 per cell, left to right from the TOP:
// Cold Harrow | Keep Terrace ; Gallows Heath | Pale Keep ; Cinder Seat | Scorchmoor.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static class MarchCardArt
    {
        const int W = 808, H = 352;
        const string Atlas = "Assets/Gravemarch/UI/Resources/MarchFields.jpg";
        const string Candidates = "docs/shots/march-cards/candidates";

        readonly struct Angle
        {
            readonly Vector3 eye, subject;
            readonly float fov;
            internal Angle(Vector3 eye, Vector3 subject, float fov)
            {
                this.eye = eye; this.subject = subject; this.fov = fov;
            }
            internal void Frame(Camera cam, DepthOfField depth)
            {
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(subject-eye));
                cam.fieldOfView = fov;
                float focus = Vector3.Distance(eye,subject);
                depth.gaussianStart.Override(focus + 6f);
                depth.gaussianEnd.Override(focus + 65f);
            }
        }

        static Angle View(float x, float y, float z, float tx, float ty, float tz, float fov)
            => new Angle(new Vector3(x,y,z),new Vector3(tx,ty,tz),fov);

        static readonly (string field, Angle a, Angle b)[] Fields =
        {
            // Gatehouse seen across the western marsh, then obliquely from the eastern causeway.
            ("ColdHarrow", View(-20,3.8f,-5, 2,7,37,43), View(14,3.2f,9, -3,7,37,52)),
            // Northern keep towers beyond the bailey, then the curtain in profile from the east.
            ("KeepTerrace", View(-15,3.2f,10, 4,12,57,44), View(16,3.6f,-14, -21,10,42,45)),
            // Rust-grass edge and the tree crown, then west across the rise into the dusk.
            ("GallowsHeath", View(-14,2.1f,-25, 2,5.6f,6,46), View(23,2.7f,9, -2,5.8f,3,51)),
            // The hall has its own skyline: clerestory, Great Window and empty throne.
            ("PaleKeep", View(-8,2.1f,-10, 1,5,27,42), View(8,2.8f,7, -1,5.8f,28,52)),
            // Look along the slag race toward the furnace wheel, then across the north bridge to the seat.
            ("CinderSeat", View(-18,2.8f,15, -26,7.8f,49,47), View(20,3.3f,23, -2,6,54,46)),
            // Burnt cart track to the bone hands and buried skull; reverse diagonal through the obelisks.
            ("Scorchmoor", View(9,2.4f,-26, -1,5.7f,7,44), View(-24,2.9f,-17, 0,5.4f,5,50))
        };

        [MenuItem("Gravemarch/March/Render scenery cards")]
        public static void Render()
        {
            MarchFieldCapture.InEditorScenes(CaptureCandidates);
            WriteAtlas();
        }

        static string CandidatePath(string field,string pick) => Path.Combine(Candidates,field+"_"+pick+".png");

        static void CaptureCandidates()
        {
            Directory.CreateDirectory(Candidates);
            foreach (var (field,a,b) in Fields)
            {
                var scene = EditorSceneManager.OpenScene(WorldKit.SceneDir+"Battle_"+field+".unity");
                SceneryOnly(scene);
                var cam = MarchFieldCapture.CaptureCamera(W,H);
                var volume = cam.gameObject.AddComponent<Volume>();
                volume.isGlobal = true; volume.priority = 100;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                volume.sharedProfile = profile;
                var vignette = profile.Add<Vignette>();
                vignette.intensity.Override(.19f);
                vignette.smoothness.Override(.58f);
                var depth = profile.Add<DepthOfField>();
                depth.mode.Override(DepthOfFieldMode.Gaussian);
                depth.gaussianMaxRadius.Override(.55f);
                // Preserve the field's fog hue and grading; bring haze forward for the edge-on lens.
                if (RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear)
                {
                    RenderSettings.fogStartDistance = Mathf.Min(RenderSettings.fogStartDistance,35f);
                    RenderSettings.fogEndDistance = Mathf.Min(RenderSettings.fogEndDistance,180f);
                }
                try
                {
                    WorldKit.SimulateParticles(3.5f);
                    Write(a,"a");
                    Write(b,"b");
                }
                finally
                {
                    volume.sharedProfile = null;
                    Object.DestroyImmediate(vignette);
                    Object.DestroyImmediate(depth);
                    Object.DestroyImmediate(profile);
                }

                void Write(Angle angle,string pick)
                {
                    angle.Frame(cam,depth);
                    var image = MarchFieldCapture.Capture(cam,W,H);
                    try
                    {
                        File.WriteAllBytes(CandidatePath(field,pick),image.EncodeToPNG());
                    }
                    finally { Object.DestroyImmediate(image); }
                }
            }
        }

        static void WriteAtlas()
        {
            string staging = Atlas + ".tmp~";
            var atlas = new Texture2D(W*2,H*3,TextureFormat.RGBA32,false);
            try
            {
                for (int i=0; i<Fields.Length; i++)
                {
                    string path = CandidatePath(Fields[i].field,"a");
                    var cell = new Texture2D(2,2,TextureFormat.RGBA32,false);
                    try
                    {
                        if (!cell.LoadImage(File.ReadAllBytes(path)) || cell.width != W || cell.height != H)
                            throw new InvalidDataException($"Expected an {W} x {H} PNG at {path}.");
                        atlas.SetPixels32((i%2)*W,(2-i/2)*H,W,H,cell.GetPixels32());
                    }
                    finally { Object.DestroyImmediate(cell); }
                }
                atlas.Apply();
                File.WriteAllBytes(staging,atlas.EncodeToJPG(95));
                if (File.Exists(Atlas)) File.Replace(staging,Atlas,null);
                else File.Move(staging,Atlas);
                AssetDatabase.ImportAsset(Atlas,ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                Debug.Log("[MarchCardArt] Wrote twelve candidates and six scenery cells to "+Atlas);
            }
            finally
            {
                Object.DestroyImmediate(atlas);
                if (File.Exists(staging)) File.Delete(staging);
            }
        }

        static void SceneryOnly(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "Markers" || n == "Blockers" || n == "Parapet" || n == "WardLine" ||
                    n == "WardShimmer" || n.StartsWith("Ward_") || n.StartsWith("B_") ||
                    n.StartsWith("Spawn_") || n.StartsWith("PlaceSlot_") ||
                    n.StartsWith("GravePool") || n == "GraveFlame" || n == "Light_Grave" ||
                    n.StartsWith("DryStone_") || n.StartsWith("SM_Bld_Wall_Ruin_") && t.parent && t.parent.name == "Dressing" ||
                    n.StartsWith("SM_Prop_Gallows_01_Body_") || n.StartsWith("SM_Prop_Body_") ||
                    n.StartsWith("SM_Prop_Corpse_") || n.StartsWith("Debug") || t.CompareTag("EditorOnly") ||
                    t.GetComponent<Canvas>() || t.GetComponent<TextMesh>() ||
                    t.GetComponent<TMPro.TMP_Text>() || t.GetComponent<Gravemarch.Core.Enemy>() || t.GetComponent<Gravemarch.Core.Hero>())
                    t.gameObject.SetActive(false);
            }
        }

    }
}
