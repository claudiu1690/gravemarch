using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    // Conservative pre-render budget. A renderer is charged for its projected bounding
    // rectangle, including empty texels. The capture test measures the actual graded pixels.
    internal static class KnightFxCover
    {
        const float ProtectedFraction = .70f, BodyLuminanceChange = .25f, BodyGrace = .10f;
        struct Body
        {
            public Enemy enemy;
            public Rect rect;
            public float charged;
        }
        static readonly List<Body> bodies = new();
        static readonly Dictionary<string,Vector2> used = new();
        static readonly Dictionary<Enemy,(int lastFrame,float since)> exposure = new();
        internal static void Clear() { exposure.Clear(); bodies.Clear(); used.Clear(); frame = -1; }
        static int frame = -1;
        static Camera cam;
        static Rect hero;

        static Rect Project(Bounds bounds)
        {
            Vector3 min = bounds.min, max = bounds.max;
            float left = 1, right = 0, bottom = 1, top = 0;
            for (int i = 0; i < 8; ++i)
            {
                var point = cam.WorldToViewportPoint(new Vector3((i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,(i & 4) == 0 ? min.z : max.z));
                if (point.z < cam.nearClipPlane) continue;
                left = Mathf.Min(left,point.x); right = Mathf.Max(right,point.x);
                bottom = Mathf.Min(bottom,point.y); top = Mathf.Max(top,point.y);
            }
            return Rect.MinMaxRect(Mathf.Clamp01(left),Mathf.Clamp01(bottom),Mathf.Clamp01(right),Mathf.Clamp01(top));
        }

        static float Area(Rect r) => Mathf.Max(0,r.width)*Mathf.Max(0,r.height);
        static float Overlap(Rect a, Rect b) =>
            Mathf.Max(0,Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin)) *
            Mathf.Max(0,Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin));

        static void NewFrame(Transform owner)
        {
            foreach (var body in bodies)
                if (body.charged <= Area(body.rect)*(1-ProtectedFraction)) exposure.Remove(body.enemy);
            frame = Time.frameCount;
            cam = GM.I && GM.I.cam ? GM.I.cam : Camera.main;
            used.Clear(); bodies.Clear(); hero = default;
            if (!cam) return;
            if (owner) hero = Project(new Bounds(owner.position + Vector3.up*.90f,new Vector3(.75f,1.8f,.55f)));
            IReadOnlyList<Enemy> subjects = Enemy.All;
#if GM_LOOKS
            if (LooksEffects.Current) subjects = LooksEffects.Current.Subjects;
#endif
            foreach (var e in subjects)
            {
                if (!e || !e.Alive || e.kind == null) continue;
                var feet = e.Pos;
                float height = Mathf.Max(.4f,e.MarkerPoint.y - feet.y - .2f);
                float width = Mathf.Max(.25f,e.Radius * 1.5f);
                var rect = Project(new Bounds(feet+Vector3.up*(height*.5f),new Vector3(width,height,width)));
                if (Area(rect) > 0) bodies.Add(new Body { rect = rect, enemy = e });
            }
        }

        internal static bool Allow(string group,string key,KnightFxLimits.Cover limit, Renderer renderer,
            bool floor,bool blade,float alpha,float age,Transform owner)
        {
            if (Time.frameCount != frame) NewFrame(owner);
            if (!cam) return true;
            if (key == "gravequake.ground" && renderer.name == "FX_GroundCrack_01") return true;
            var rect = Project(renderer.bounds);
            float area = Area(rect);
            if (area <= 0) return true;
            if (blade && age > BodyGrace && Overlap(rect,hero) > 0) return false;
            bool standing = key.StartsWith("ward_iron") && key != "ward_iron_end" ||
                key == "aegis.shell" || group == "gravecircle" && !key.EndsWith("_tick");
            used.TryGetValue(group,out var spent);
            if (key == "warcry.ring" && renderer.name == "pulse")
            {
                // A ring charges its band, including empty corners in the projection.
                float radius = Mathf.Max(.001f,renderer.bounds.extents.x);
                float inside = Mathf.Clamp01(1f - .35f/radius);
                area *= 1f - inside*inside;
            }
            float solid = alpha > .5f && !floor ? area : 0;
            float solidLimit = key == "rendingflurry.primary" && age > .20f ? .03f : limit.solid;
            float touchedLimit = key == "shatterblow.frozen" ? Mathf.Min(.06f,limit.touched) : limit.touched;
            float scale = age > limit.peakTime && !standing ? .50f : 1f;
            if (area > touchedLimit * scale || spent.x + area > limit.touched * scale ||
                spent.y + solid > Mathf.Min(solidLimit,limit.solid * scale)) return false;
            if (!floor && alpha >= BodyLuminanceChange)
            {
                // Charge all simultaneous effects together, including separate contacts.
                for (int i = 0; i < bodies.Count; ++i)
                {
                    var b = bodies[i];
                    float overlap = Overlap(rect,b.rect);
                    if (overlap <= 0 || b.charged + overlap <= Area(b.rect)*(1-ProtectedFraction)) continue;
                    if (exposure.TryGetValue(b.enemy,out var seen) && seen.lastFrame >= frame-1 &&
                        Time.time-seen.since >= BodyGrace) return false;
                }
                for (int i = 0; i < bodies.Count; ++i)
                {
                    var b = bodies[i];
                    b.charged += Overlap(rect,b.rect);
                    if (b.charged > Area(b.rect)*(1-ProtectedFraction))
                    {
                        bool continued = exposure.TryGetValue(b.enemy,out var seen) && seen.lastFrame >= frame-1;
                        exposure[b.enemy] = (frame,continued ? seen.since : Time.time);
                    }
                    bodies[i] = b;
                }
            }
            used[group] = spent + new Vector2(area,solid);
            return true;
        }
    }
}
