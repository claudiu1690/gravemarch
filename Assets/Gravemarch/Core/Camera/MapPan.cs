using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    /// Round 15 (owner: "the map needs to be able to be moved with click and drag"): grab-and-drag panning and wheel zoom on
    /// the conquest map, clamped so the view's centre stays over the provinces. A press only becomes a drag after the
    /// pointer moves 8 px, so clicks on province tags still select; a press that turned into a drag never selects.
    /// A drag may start on the map or on a province tag, never on other UI (the province panel, buttons).
    [DefaultExecutionOrder(-200)]
    public class MapPan : MonoBehaviour
    {
        public static MapPan I;
        public Camera cam;
        Vector3 basePos; Quaternion baseRot; float planeY; Vector2 boundsMin, boundsMax; bool ready;
        float zoom = 1f, zoomGoal = 1f;           // 1 = the authored view, smaller = closer
        Vector3 pan;                              // xz offset of the view
        bool pressed, dragging; Vector2 pressAt; Vector3 grab; int dragEndFrame = -10;
        const float DragPx = 8f, MinZoom = 0.5f;

        // test drive (autotest clip): a virtual pointer
        bool demo; Vector2 demoPointer; bool demoDown;

        /// True while a drag is under way or has just ended: the province click that ends a drag must not select.
        public static bool SwallowClick => I && I.isActiveAndEnabled && (I.dragging || Time.frameCount - I.dragEndFrame <= 2);

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        /// The authored map view and the provinces' positions (for the clamp).
        public void Begin(Camera c, Vector3 pos, Quaternion rot, IList<Vector3> provinces)
        {
            cam = c; basePos = pos; baseRot = rot;
            float y = 0; boundsMin = new Vector2(float.MaxValue, float.MaxValue); boundsMax = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in provinces) { y += p.y; boundsMin = Vector2.Min(boundsMin, new Vector2(p.x, p.z)); boundsMax = Vector2.Max(boundsMax, new Vector2(p.x, p.z)); }
            planeY = provinces.Count > 0 ? y / provinces.Count : 0f;
            if (provinces.Count == 0) { boundsMin = new Vector2(-20, -20); boundsMax = new Vector2(20, 20); }
            var m = (boundsMax - boundsMin) * 0.08f; boundsMin -= m; boundsMax += m;
            pan = Vector3.zero; zoom = zoomGoal = 1f; pressed = dragging = false;
            ready = true; enabled = true;
            Apply();
        }

        public void End() { ready = false; pressed = dragging = false; enabled = false; }

        Vector2 Pointer => demo ? demoPointer : Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        bool Down => demo ? demoDown : Mouse.current != null && Mouse.current.leftButton.isPressed;

        void Update()
        {
            if (!ready || !cam || GameState.Flow != FlowState.ConquestMap) { pressed = dragging = false; return; }
            bool down = Down; Vector2 ptr = Pointer;
            if (down && !pressed)
            {
                pressed = true; dragging = false; pressAt = ptr;
                if (!demo && OverBlockingUI(ptr)) pressed = false;   // the province panel and buttons keep their clicks
                else if (!Ground(ptr, out grab)) pressed = false;
            }
            else if (down && pressed)
            {
                if (!dragging && (ptr - pressAt).magnitude > DragPx) dragging = true;
                if (dragging && Ground(ptr, out var now)) { Vector3 d = grab - now; d.y = 0; pan += d; Clamp(); Apply(); }
            }
            else if (!down && pressed)
            {
                if (dragging) dragEndFrame = Time.frameCount;
                pressed = dragging = false;
            }
            // wheel zoom (towards the authored view's centre line), smooth
            if (!demo && Mouse.current != null && !OverBlockingUI(ptr))
            {
                float sy = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(sy) > 0.01f) zoomGoal = Mathf.Clamp(zoomGoal * (sy > 0 ? 0.88f : 1f / 0.88f), MinZoom, 1f);
            }
            if (Mathf.Abs(zoom - zoomGoal) > 0.0005f)
            {
                // keep the ground point under the cursor where it is while zooming
                bool had = Ground(ptr, out var before);
                zoom = Mathf.MoveTowards(zoom, zoomGoal, Time.deltaTime * 2.5f);
                Apply();
                if (had && Ground(ptr, out var after)) { var d = before - after; d.y = 0; pan += d; }
                Clamp(); Apply();
            }
        }

        bool Ground(Vector2 screen, out Vector3 p)
        {
            var r = cam.ScreenPointToRay(screen);
            var pl = new Plane(Vector3.up, new Vector3(0, planeY, 0));
            if (pl.Raycast(r, out float t) && t < 5000f) { p = r.GetPoint(t); return true; }
            p = default; return false;
        }

        /// The view's centre (the ground point at the middle of the screen) stays inside the provinces' bounds.
        void Clamp()
        {
            Vector3 fwd = baseRot * Vector3.forward;
            Vector3 camPos = Eye();   // the centre of view at the current zoom
            float denom = fwd.y; if (Mathf.Abs(denom) < 1e-3f) return;
            float t = (planeY - camPos.y) / denom; Vector3 c = camPos + fwd * t;
            float cx = Mathf.Clamp(c.x, boundsMin.x, boundsMax.x), cz = Mathf.Clamp(c.z, boundsMin.y, boundsMax.y);
            pan.x += cx - c.x; pan.z += cz - c.z;
        }

        Vector3 Eye()
        {
            // zoom moves the eye along its view line towards the ground point it looks at
            Vector3 fwd = baseRot * Vector3.forward;
            Vector3 eye = basePos + pan;
            if (Mathf.Abs(fwd.y) < 1e-3f) return eye;
            float t = (planeY - eye.y) / fwd.y;
            return eye + fwd * t * (1f - zoom);
        }

        /// Round 31 (owner note 9, "the conquest map too"): the map's eye never sinks below MapClear over the land under it
        /// (a hill or a mountain under a zoomed-in view). The map has no tilt; this only guards the zoom and the pan.
        public const float MapClear = 1.5f;
        public static float LastClear { get; private set; } = 99f;
        void Apply()
        {
            Vector3 eye = Eye();
            if (!CameraRig.OldTilt && CameraRig.GroundBelow(eye, out float gy)) { if (eye.y < gy + MapClear) eye.y = gy + MapClear; LastClear = eye.y - gy; }
            transform.SetPositionAndRotation(eye, baseRot);
        }

        static readonly List<RaycastResult> hits = new();
        static bool OverBlockingUI(Vector2 screen)
        {
            var es = EventSystem.current; if (!es) return false;
            hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screen }, hits);
            foreach (var h in hits)
            {
                if (!h.gameObject) continue;
                // a province tag is part of the map: dragging from it pans
                for (var t = h.gameObject.transform; t; t = t.parent)
                    foreach (var c in t.GetComponents<MonoBehaviour>()) if (c && c.GetType().Name == "GMProvinceTag") goto next;
                return true;
                next:;
            }
            return false;
        }

        // ------------------------------------------------------------------ autotest: a scripted drag and zoom

        internal void FrameProvinceForProof(Vector3 province)
        {
            if (!ready || !cam || !AutoPilot.I) return;
            zoom = zoomGoal = .72f;
            Apply();
            if (!Ground(cam.pixelRect.center, out var centre)) return;
            pan.x += province.x - centre.x;
            pan.z += province.z - centre.z;
            Clamp(); Apply();
        }

        public System.Collections.IEnumerator Demo(Vector2 from, Vector2 to, float seconds, float zoomTo)
        {
            demo = true; demoPointer = from; demoDown = false;
            yield return null;
            demoDown = true; yield return null;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / seconds);
                demoPointer = Vector2.Lerp(from, to, k);
                yield return null;
            }
            demoPointer = to; yield return null;
            demoDown = false; yield return null;
            zoomGoal = Mathf.Clamp(zoomTo, MinZoom, 1f);
            float waited = 0f;
            while (waited < 1.6f) { waited += Time.deltaTime; yield return null; }
            demo = false;
            Debug.Log($"[MapPan] after the test drag and zoom ({zoom:0.00}): the eye is {LastClear:0.00} m over the land under it");
        }
    }
}
