using System;
using System.IO;
using System.Collections;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Two frames from the live player camera, enabled by -fordpair -autotest directory.</summary>
[DefaultExecutionOrder(30000)]
public sealed class R36FordProof : MonoBehaviour
{
    string directory;
    int frame;
    float firstTime, previousZoom;
    bool prepared, pending, poseLocked;
    CameraRig rig;
    Camera live;
    Texture2D firstImage;
    Pose firstPose, returnPose;
    float firstFov, returnFov;
    Matrix4x4 firstProjection;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        var args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args,"-fordpair") < 0) return;
        int index = Array.IndexOf(args,"-autotest");
        if (index < 0 || index + 1 >= args.Length || args[index + 1].StartsWith("-"))
        {
            Debug.LogWarning("[R36Ford] -fordpair needs an -autotest output directory.");
            return;
        }
        string path = Path.GetFullPath(args[index + 1]);
        SceneManager.sceneLoaded += Attach;
        void Attach(Scene scene,LoadSceneMode mode)
        {
            if (scene.name != "Battle_RedwaterFord") return;
            var go = new GameObject("Ford player proof");
            SceneManager.MoveGameObjectToScene(go,scene);
            go.AddComponent<R36FordProof>().directory = path;
        }
    }

    void LateUpdate()
    {
        var battle = Battle.I;
        rig = CameraRig.I;
        if (pending || !battle || !rig || !rig.cam || !rig.target || battle.time < 18f) return;
        if (!prepared)
        {
            previousZoom = rig.zoomTarget;
            prepared = true;
            rig.SetZoom(1,true);
            var markers = FindFirstObjectByType<BattleMarkers>();
            var grid = NavGrid.I;
            if (markers && grid != null)
            {
                var blocked = markers.ambushSpawns.Where(t => !t || !grid.IsWalk(t.position))
                    .Select(t => t ? t.name : "missing").ToArray();
                var solids = GameObject.Find("GM_SolidProps");
                var names = solids ? solids.GetComponentsInChildren<CapsuleCollider>()
                    .Select(c => c.name + " " + c.bounds.center.ToString("F1")).ToArray() : Array.Empty<string>();
                Debug.Log($"[R36Ford] Live grid: {markers.ambushSpawns.Length - blocked.Length}/{markers.ambushSpawns.Length} ambush markers walkable; blocked [{string.Join(", ",blocked)}]; automatic blockers [{string.Join(", ",names)}].");
            }
        }
        if (battle.time < (frame == 0 ? 20f : firstTime + 0.5f)) return;
        live = rig.cam;
        if (frame == 0)
        {
            firstTime = battle.time;
            firstPose = new Pose(live.transform.position,live.transform.rotation);
            firstFov = live.fieldOfView;
            firstProjection = live.projectionMatrix;
        }
        else
        {
            returnPose = new Pose(live.transform.position,live.transform.rotation);
            returnFov = live.fieldOfView;
            poseLocked = true;
            live.transform.SetPositionAndRotation(firstPose.position,firstPose.rotation);
            live.fieldOfView = firstFov;
            live.projectionMatrix = firstProjection;
        }
        pending = true;
        StartCoroutine(Capture(battle.time));
    }

    IEnumerator Capture(float battleTime)
    {
        yield return new WaitForEndOfFrame();
        Texture2D image = null;
        try
        {
            image = ScreenCapture.CaptureScreenshotAsTexture();
            if (!image) throw new IOException("Screen capture returned no image.");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory,frame == 0 ? "36_ford_pair_a.png" : "36_ford_pair_b.png");
            File.WriteAllBytes(path,image.EncodeToPNG());
            Debug.Log($"[R36Ford] battle {battleTime:F3}s, position {live.transform.position:F4}, rotation {live.transform.rotation:F5}, FOV {live.fieldOfView:F3}: {path}");
            if (frame == 0)
            {
                firstImage = image;
                image = null;
            }
            else if (firstImage && firstImage.width == image.width && firstImage.height == image.height)
                Measure(firstImage.GetPixels32(),image.GetPixels32(),image.width,image.height,battleTime - firstTime);
            else
                Debug.LogWarning("[R36Ford] Missing first image or changed screen dimensions; cannot compare the pair.");
        }
        catch (Exception e) { Debug.LogException(e,this); }
        finally
        {
            if (image) Destroy(image);
            RestorePose();
            pending = false;
            if (++frame >= 2) enabled = false;
        }
    }

    // Normalized bounds of the fixed battle HUD in the player PNGs. GetPixels32
    // starts at the bottom left. World-space marks and combat effects are in the sample.
    static void Measure(Color32[] a,Color32[] b,int width,int height,float seconds)
    {
        var objective = new RectInt(0,Mathf.FloorToInt(height * 0.73f),Mathf.CeilToInt(width * 0.36f),height);
        int beltLeft = Mathf.FloorToInt(width * 0.15f);
        var belt = new RectInt(beltLeft,0,Mathf.CeilToInt(width * 0.90f) - beltLeft,Mathf.CeilToInt(height * 0.24f));
        long sum = 0;
        int count = 0, changed = 0;
        for (int y = 0; y < height; ++y)
            for (int x = 0; x < width; ++x)
            {
                var pixel = new Vector2Int(x,y);
                if (objective.Contains(pixel) || belt.Contains(pixel)) continue;
                int i = y * width + x;
                int difference = Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b);
                sum += difference;
                if (difference > 0) changed++;
                count++;
            }
        if (count > 0)
            Debug.Log($"[R36Ford] Fixed-pose player pair, {seconds:F3}s, frame excluding objective and belt: {count} pixels, mean absolute RGB difference {sum / (3.0 * count):F3}/255, {100.0 * changed / count:F2}% changed.");
    }

    void RestorePose()
    {
        if (!poseLocked || !live) return;
        live.transform.SetPositionAndRotation(returnPose.position,returnPose.rotation);
        live.fieldOfView = returnFov;
        live.ResetProjectionMatrix(); // CameraRig uses Unity's automatic perspective projection.
        poseLocked = false;
    }

    void OnDisable()
    {
        RestorePose();
        if (prepared && rig) rig.SetZoom(previousZoom,true);
        if (firstImage) Destroy(firstImage);
    }
}
