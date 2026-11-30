#if GM_SANDBOX
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    // Per-instance geometry and material ownership for the pooled Knight effects.
    [DefaultExecutionOrder(100)]
    internal sealed class KnightFxMotion : MonoBehaviour
    {
        static readonly int Alpha = Shader.PropertyToID("_Alpha");
        static Texture2D bandMask;
        readonly List<Material> materials = new();
        readonly MaterialPropertyBlock properties = new();
        Mesh mesh;
        TrailRenderer leap;
        Transform hips;
        Hero hero;
        float landedAt;
        Mesh contactMesh;
        MeshRenderer contactRenderer;
        Material flareInk, residueInk;
        Light flash;
        float started, flashPower;
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<Color> colors = new();
        readonly List<int> triangles = new();
        readonly List<int> residueTriangles = new();
        readonly List<(Vector3 grip, Vector3 tip)> blade = new();
        readonly List<(Vector3 grip, Vector3 tip)> bladeCurve = new();
        Hero bladeOwner;
        float strokeCast, strokeEnd, strokeSampled, strokeReach, strokeFloor;
        float waveStartRadius, waveReach;
        bool whirlwind;

        internal Mesh Mesh
        {
            get
            {
                if (!mesh)
                {
                    mesh = new Mesh { name = "Knight effect strip" };
                    mesh.MarkDynamic();
                }
                return mesh;
            }
        }

        internal void Own(Material material) => materials.Add(material);

        internal void FollowLeap(Hero knight, TrailRenderer trail)
        {
            hero = knight;
            leap = trail;
            hips = hero.body && hero.body.animator && hero.body.animator.isHuman ?
                hero.body.animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            landedAt = -1f;
            leap.Clear();
            leap.GetPropertyBlock(properties);
            properties.SetFloat(Alpha, 1f);
            leap.SetPropertyBlock(properties);
            AddLeapPoint();
        }

        void AddLeapPoint()
        {
            Vector3 at = hero.transform.position;
            at.y = hips ? hips.position.y : at.y + .85f;
            if (leap.positionCount == 0 || (at - leap.GetPosition(leap.positionCount - 1)).sqrMagnitude > .0004f)
                leap.AddPosition(at);
        }

        internal void EndLeap()
        {
            if (landedAt >= 0f) return;
            if (hero) AddLeapPoint();
            landedAt = Time.time;
            FxPool.Stop(gameObject, .16f);
        }

        internal void Contact(Shader shader, Color core, Color rim, string layer, MeshRenderer existing)
        {
            if (!contactRenderer)
            {
                Texture venom = null;
                if (existing)
                {
                    contactRenderer = existing;
                    venom = existing.sharedMaterial.GetTexture("_Shape2Tex");
                }
                else
                {
                    var go = new GameObject(layer);
                    go.transform.SetParent(transform, false);
                    go.layer = gameObject.layer;
                    go.AddComponent<MeshFilter>();
                    contactRenderer = go.AddComponent<MeshRenderer>();
                }
                contactMesh = new Mesh { name = layer }; contactMesh.MarkDynamic();
                contactRenderer.GetComponent<MeshFilter>().sharedMesh = contactMesh;
                contactRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                contactRenderer.receiveShadows = false;
                flareInk = BandInk(shader, existing ? "Slash Venom (Knight)" : layer, venom);
                residueInk = BandInk(shader, layer + " residue", venom);
                contactRenderer.sharedMaterials = new[] { flareInk, residueInk };
            }
            flareInk.SetColor("_ColorCore", core);
            flareInk.SetColor("_ColorMid", rim);
            flareInk.SetColor("_ColorEdge", rim * .32f);
            residueInk.SetColor("_ColorCore", rim * .45f);
            residueInk.SetColor("_ColorMid", rim * .32f);
            residueInk.SetColor("_ColorEdge", rim * .09f);
            flareInk.SetFloat(Alpha, 1f);
            residueInk.SetFloat(Alpha, 1f);
            started = Time.time;
            strokeReach = 0f;
            ClearBands();
            contactMesh.Clear();
        }

        Material BandInk(Shader shader, string label, Texture venom)
        {
            if (!bandMask)
            {
                const int size = 128;
                bandMask = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
                {
                    name = "Knight impact mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float along = x / (float)(size - 1), across = Mathf.Abs(2f * y / (size - 1) - 1f);
                    float noise = Mathf.Sin(along * 97f) * Mathf.Sin(along * 41f - across * 8f);
                    float wing = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.30f, .98f, across + noise * .045f));
                    float needle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.085f, .28f, across));
                    byte mask = (byte)(255f * (wing * .48f + needle * .48f));
                    pixels[y * size + x] = new Color32(mask, mask, mask, 255);
                }
                bandMask.SetPixels32(pixels);
                bandMask.Apply(false, true);
            }
            var material = new Material(shader) { name = label, mainTexture = bandMask };
            material.SetFloat("_Cut", .02f);
            material.SetFloat("_Soft", .19f);
            material.SetFloat("_MidAt", .20f);
            material.SetFloat("_CoreAt", .56f);
            material.SetFloat("_BandSoft", .38f);
            material.SetFloat("_Opaque", 0f);
            if (venom)
            {
                material.SetTexture("_NoiseTex", venom);
                material.SetFloat("_NoiseAmt", .19f);
            }
            Own(material);
            return material;
        }

        internal void Flash(Vector3 local, Color color, float range, float intensity)
        {
            if (!flash)
            {
                var go = new GameObject("Knight impact light");
                go.transform.SetParent(transform, false);
                flash = go.AddComponent<Light>();
                flash.type = LightType.Point;
                flash.shadows = LightShadows.None;
                flash.renderMode = LightRenderMode.ForcePixel;
            }
            flash.transform.localPosition = local;
            flash.color = color;
            flash.range = range;
            flash.intensity = flashPower = intensity;
            flash.enabled = true;
        }

        void ClearBands()
        {
            vertices.Clear();
            uv.Clear();
            colors.Clear();
            triangles.Clear();
            residueTriangles.Clear();
        }

        void Pair(Vector3 a, Vector3 b, float along, float strength, bool residue, bool connect)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b);
            uv.Add(new Vector2(along, 0f)); uv.Add(new Vector2(along, 1f));
            var color = new Color(1f, 1f, 0f, Mathf.Clamp01(strength));
            colors.Add(color); colors.Add(color);
            if (!connect) return;
            var indices = residue ? residueTriangles : triangles;
            indices.Add(i - 2); indices.Add(i - 1); indices.Add(i);
            indices.Add(i); indices.Add(i - 1); indices.Add(i + 1);
        }

        internal void Arc(float inner, float outer, float degrees, float height, float strength, float seed,
            bool residue = false, float phase = 0f)
        {
            int count = Mathf.CeilToInt(degrees / 5f);
            for (int i = 0; i <= count; i++)
            {
                float progress = i / (float)count;
                float radians = (phase + (progress - .5f) * degrees) * Mathf.Deg2Rad;
                var axis = new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
                float endFade = degrees >= 360f ? 1f : Mathf.SmoothStep(.12f, 1f, Mathf.Sin(progress * Mathf.PI) * 3f);
                float wobble = Mathf.Sin(radians * 11f + seed * 12f) * .065f;
                Pair(axis * (inner + wobble) + Vector3.up * height, axis * outer + Vector3.up * height, progress,
                    strength * endFade, residue, i > 0);
            }
        }

        internal void Lane(float near, float far, float width, float height, float strength, bool residue = false)
        {
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f;
                float half = width * Mathf.SmoothStep(.66f, 1f, Mathf.Sin(t * Mathf.PI) * 4f) * .5f;
                float z = Mathf.Lerp(near, far, t);
                float ease = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) * 8f);
                Pair(new Vector3(-half, height, z), new Vector3(half, height, z), t,
                    strength * ease, residue, i > 0);
            }
        }

        internal void DrawBands()
        {
            contactMesh.Clear();
            contactMesh.SetVertices(vertices);
            contactMesh.SetUVs(0, uv);
            contactMesh.SetColors(colors);
            contactMesh.subMeshCount = 2;
            contactMesh.SetTriangles(triangles, 0);
            contactMesh.SetTriangles(residueTriangles, 1);
        }

        internal void Cut(Hero knight, float cast, float contact, float reach, float floor,
            IReadOnlyList<(float time, Vector3 center, Vector3 inner, Vector3 outer)> samples)
        {
            bladeOwner = knight;
            strokeCast = cast;
            strokeEnd = contact + .075f;
            strokeReach = reach;
            strokeFloor = floor;
            strokeSampled = float.NegativeInfinity;
            blade.Clear();
            for (int i = 0; i < samples.Count; i++)
            {
                var sample = samples[i];
                if (sample.time < contact - .080f && i < samples.Count - 2) continue;
                blade.Add((sample.inner, sample.outer));
                strokeSampled = sample.time;
            }
            DrawBlade();
        }

        internal void Spin(Hero knight, float reach, float floor)
        {
            bladeOwner = knight;
            whirlwind = true;
            waveReach = reach;
            waveStartRadius = reach;
            strokeFloor = floor;
            residueInk.SetColor("_ColorCore", new Color(3.0f, .27f, .34f));
            residueInk.SetColor("_ColorMid", new Color(.56f, .027f, .086f));
            residueInk.SetColor("_ColorEdge", new Color(.11f, .004f, .024f));
            blade.Clear();
            if (knight.TryKnightBlade(out var grip, out var tip))
            {
                blade.Add((grip, tip));
                waveStartRadius = Mathf.Min(reach, Vector3.ProjectOnPlane(tip - knight.transform.position, Vector3.up).magnitude);
            }
            DrawBlade();
        }

        void DrawBlade()
        {
            if (blade.Count < 2 && !whirlwind) return;
            bladeCurve.Clear();
            if (blade.Count >= 2) bladeCurve.Add(blade[0]);
            for (int i = 1; i < blade.Count; i++)
            {
                var a = blade[Mathf.Max(0, i - 2)];
                var b = blade[i - 1];
                var c = blade[i];
                var d = blade[Mathf.Min(blade.Count - 1, i + 1)];
                // Interpolate between measured frames without moving the recorded grip or tip points.
                bladeCurve.Add(((b.grip + c.grip) * .5f + (b.grip + c.grip - a.grip - d.grip) * .0625f,
                    (b.tip + c.tip) * .5f + (b.tip + c.tip - a.tip - d.tip) * .0625f));
                bladeCurve.Add(c);
            }
            ClearBands();
            for (int i = 0; i < bladeCurve.Count; i++)
            {
                var (grip, tip) = bladeCurve[i];
                var back = (grip - tip).normalized;
                var tangent = bladeCurve[Mathf.Min(i + 1, bladeCurve.Count - 1)].tip - bladeCurve[Mathf.Max(0, i - 1)].tip;
                // A nearly end-on blade still has a narrow visible edge.
                if (Mathf.Abs(Vector3.Dot(back, tangent.normalized)) > .9f)
                    back = Vector3.Cross(Vector3.up, tangent).normalized;
                float t = i / (float)(bladeCurve.Count - 1);
                float taper = Mathf.SmoothStep(.30f, 1f, Mathf.Sin(Mathf.PI * t) * 4f);
                float width = whirlwind ? .91f : 1.12f * taper;
                var edge = transform.InverseTransformPoint(tip);
                var inner = transform.InverseTransformPoint(tip + back * width);
                Pair(inner, edge, t, Mathf.Lerp(.56f, 1f, t), false, i > 0);
            }
            if (whirlwind)
                DrawHarvestWave();
            else
            {
                // Wine spray splashes in the direction of the moving tip, out to the skill's live reach.
                GroundStroke(residue: false);
                GroundStroke(residue: true);
            }
            DrawBands();

            void GroundStroke(bool residue)
            {
                for (int i = 0; i < bladeCurve.Count; i++)
                {
                    var tip = transform.InverseTransformPoint(bladeCurve[i].tip);
                    var direction = new Vector3(tip.x, 0f, tip.z).normalized;
                    float t = i / (float)(bladeCurve.Count - 1);
                    var at = Vector3.up * (strokeFloor - (residue ? .025f : 0f));
                    float strength = Mathf.SmoothStep(.12f, .87f, Mathf.Sin(Mathf.PI * t) * 2f);
                    Pair(at + direction * .86f, at + direction * strokeReach, t, strength, residue, i > 0);
                }
            }
        }

        void DrawHarvestWave()
        {
            // The leading edge leaves the real tip circle and spreads over the hit area around the cast point.
            float progress = Mathf.Clamp01((Time.time - started) / .18f);
            float spread = 1f - (1f - progress) * (1f - progress);
            float front = Mathf.Lerp(waveStartRadius, waveReach, spread);
            float width = Mathf.Lerp(.24f, front * .64f, spread);
            Arc(front - width, front, 360f, strokeFloor + .085f, 1f, .61f, residue: true);
            float wakeFront = front - width * .52f;
            Arc(wakeFront - width * .68f, wakeFront, 360f, strokeFloor + .065f, .65f, .94f, residue: true);
            Arc(front - .48f * spread, front, 360f, strokeFloor + .11f, .65f * spread, .37f, residue: true);
        }

        void LateUpdate()
        {
            if (leap)
            {
                if (landedAt < 0f)
                {
                    if (hero && hero.KnightLeapAirborne) AddLeapPoint();
                    else EndLeap();
                }
                float alpha = landedAt < 0f ? 1f : 1f - Mathf.Clamp01((Time.time - landedAt) / .16f);
                leap.GetPropertyBlock(properties);
                properties.SetFloat(Alpha, alpha);
                leap.SetPropertyBlock(properties);
            }
            if (contactRenderer)
            {
                float age = Time.time - started;
                float hold = whirlwind ? Hero.KnightHarvestDuration : strokeReach > 0f ? .18f : .27f;
                float end = whirlwind ? .83f : strokeReach > 0f ? .37f : .48f;
                flareInk.SetFloat(Alpha, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hold, end, age)));
                residueInk.SetFloat(Alpha, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, 1.08f, age)));
                if (flash && flash.enabled)
                {
                    flash.intensity = flashPower * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.07f, .14f, age)));
                    if (age >= .14f) flash.enabled = false;
                }
            }
            if (bladeOwner)
            {
                bool reading = whirlwind ? bladeOwner.AnimTestSpinTime >= 0f :
                    bladeOwner.TryFlurryBladeTime(strokeCast, out float time) && time <= strokeEnd && time > strokeSampled;
                if (!reading)
                {
                    if (whirlwind || !bladeOwner.TryFlurryBladeTime(strokeCast, out float close) || close > strokeEnd)
                        bladeOwner = null;
                    return;
                }
                if (bladeOwner.TryKnightBlade(out var grip, out var tip) &&
                    (blade.Count == 0 || (tip - blade[blade.Count - 1].tip).sqrMagnitude > .000004f))
                {
                    if (!whirlwind) bladeOwner.TryFlurryBladeTime(strokeCast, out strokeSampled);
                    blade.Add((grip, tip));
                    DrawBlade();
                }
                else if (whirlwind)
                    DrawBlade();
            }
        }

        void OnDisable()
        {
            if (leap) leap.Clear();
            leap = null;
            hero = null;
            hips = null;
            bladeOwner = null;
            whirlwind = false;
            if (flash) flash.enabled = false;
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (contactMesh) Destroy(contactMesh);
            foreach (var material in materials)
                if (material) Destroy(material);
        }

        // The outer vertices follow the current skill reach.
        internal static void FillStrip(Mesh target, float radius, float angle, float width, float direction,
            bool overhead = false)
        {
            int steps = Mathf.Max(3, Mathf.CeilToInt(angle / 5f));
            var vertices = new Vector3[(steps + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[steps * 6];
            float inner = Mathf.Max(.02f, radius - width);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float rad = (t - .5f) * angle * Mathf.Deg2Rad * direction;
                Vector3 outward = new(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                int index = i * 2;
                if (overhead)
                {
                    float turn = Mathf.Lerp(88f, 0f, t) * Mathf.Deg2Rad;
                    outward = new Vector3(0f, Mathf.Sin(turn), Mathf.Cos(turn));
                    vertices[index] = new Vector3(0f, outward.y * (2f - width), outward.z * inner);
                    vertices[index + 1] = new Vector3(0f, outward.y * 2f, outward.z * radius);
                }
                else
                {
                    vertices[index] = outward * inner;
                    vertices[index + 1] = outward * radius;
                }
                uv[index] = new Vector2(t, 0f);
                uv[index + 1] = new Vector2(t, 1f);
                if (i == steps) continue;
                int next = i * 6;
                triangles[next] = index;
                triangles[next + 1] = index + 1;
                triangles[next + 2] = index + 3;
                triangles[next + 3] = index;
                triangles[next + 4] = index + 3;
                triangles[next + 5] = index + 2;
            }
            target.Clear();
            target.vertices = vertices;
            target.uv = uv;
            target.triangles = triangles;
        }
    }
}
#endif
