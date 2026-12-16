using Gravemarch.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.FX
{
    // VFX redesign (2026-12-09)
    public sealed partial class RuneWeaponRig : MonoBehaviour
    {
        public enum Art
        {
            Flame, Lick, Pyre, Witchfire, Pale, PaleCold, Mist, Rime, Shadow, Witchlight, Seat,
            Ember, Ash, FlameCard, Skull, SoulTail, VioletTail, Mote, Vapour, Glint, Snow, Glyph, Count
        }

        public const int Segments = 12;
        public const int StripVertices = (Segments + 1) * 2;
        public Material[] battleMaterials, pictureMaterials;
        public MeshFilter[] sheaths;
        public MeshRenderer[] strips, seats;
        public ParticleSystem[] particles;
        public Light heat;

        readonly Mesh[] meshes = new Mesh[2];
        readonly Vector3[] points = new Vector3[StripVertices * 2];
        readonly Vector2[] uv = new Vector2[StripVertices * 2];
        readonly Color[] colours = new Color[StripVertices * 2];
        MaterialPropertyBlock block;   // fix: created lazily, Unity forbids it in a field initializer
        Domain? hilt, tip;
        bool configured, picture, staff, preview, doubling, hasHex;
        int blood;
        bool heatAvailable;
        float previous, nextLargeSkull;
        Vector3 lastMiddle;

        readonly struct Strip
        {
            internal readonly Art art;
            internal readonly float width, alpha, speed, lift, tongue;
            internal readonly Color colour;

            internal Strip(Art art, float width, float alpha, float speed, Color colour, float lift = 0f, float tongue = 0f)
            {
                this.art = art;
                this.width = width;
                this.alpha = alpha;
                this.speed = speed;
                this.colour = colour;
                this.lift = lift;
                this.tongue = tongue;
            }
        }

        static Color Ink(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
        static Color RuneInk(Domain domain) => domain switch
        {
            Domain.Bone => Ink(0xF4F1E6),
            Domain.Blood => Ink(0xD4281A),
            _ => GMFxWeaponHook.RuneTint(domain)
        };

        internal static bool Supports(Domain? domain) => domain is Domain.Blood or Domain.Bone or Domain.Frost or Domain.Hex;
        internal static int BloodCount(DomainRune first, DomainRune second) =>
            (first?.Domain == Domain.Blood ? 1 : 0) + (second?.Domain == Domain.Blood ? 1 : 0);

        Material MaterialFor(Art art) => (picture ? pictureMaterials : battleMaterials)[(int)art];

        internal void Draw(Vector3 a, Vector3 b, float width, Vector3 facing, Vector3 up, int layer,
            Domain? first, Domain? second, bool onStaff, bool inPreview, bool inPicture,
            float draught, float progress, RuneBladeGlow.Change change, float flash, bool burst)
        {
            float now = inPreview ? Time.unscaledTime : Time.time;
            var middle = (a + b) * .5f;
            bool newLook = !configured || hilt != first || tip != second || staff != onStaff ||
                picture != inPicture || preview != inPreview || gameObject.layer != layer;
            if (newLook) Configure(first, second, onStaff, inPreview, inPicture, layer, now, middle);
            float dt = Mathf.Clamp(now - previous, 0f, .10f);
            float distance = dt > 0f ? Mathf.Min(.9f, Vector3.Distance(lastMiddle, middle)) : 0f;
            previous = now;
            lastMiddle = middle;
            transform.position = middle;

            DrawSheaths(a, b, width, facing, up, now, draught, progress, change, flash);
            DrawSeat(0, first, Vector3.Lerp(a, b, .15f), width, facing, up);
            DrawSeat(1, second, Vector3.Lerp(a, b, .85f), width, facing, up);
            DrawShed(a, b, width, facing, up, dt, distance, now, draught, burst);

            heat.enabled = heatAvailable && blood > 0 && !preview;
            if (heat.enabled)
            {
                float variation = staff ? .04f * Mathf.Sin(now * Mathf.PI * 2f) : .15f * Mathf.Sin(now * 18f * Mathf.PI);
                heat.intensity = (blood == 2 ? 1.2f : .8f) * (1f + variation);
            }
        }

        void Configure(Domain? first, Domain? second, bool onStaff, bool inPreview, bool inPicture, int layer,
            float now, Vector3 middle)
        {
            hilt = first;
            tip = second;
            staff = onStaff;
            preview = inPreview;
            picture = inPicture;
            doubling = first.HasValue && first == second;
            hasHex = first == Domain.Hex || second == Domain.Hex;
            blood = (first == Domain.Blood ? 1 : 0) + (second == Domain.Blood ? 1 : 0);
            if (!configured)
            {
                previous = now;
                lastMiddle = middle;
                nextLargeSkull = now + 4f;
            }
            else if (first != Domain.Bone || !doubling) nextLargeSkull = now + 4f;
            configured = true;
            gameObject.layer = layer;
            foreach (var filter in sheaths) filter.gameObject.layer = layer;
            foreach (var seat in seats) seat.gameObject.layer = layer;
            foreach (var ps in particles) ps.gameObject.layer = layer;
            heat.gameObject.layer = layer;
            heat.cullingMask = (1 << layer) | 1;
            heatAvailable = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp &&
                urp.additionalLightsRenderingMode != LightRenderingMode.Disabled && urp.maxAdditionalLightsCount > 0;
            ConfigureShed();
        }

        Strip Primary(Domain domain, bool stronger, float draught, float now) => domain switch
        {
            // Rune window (2026-12-09 red pass): on bright steel additive red washes to salmon, so the window flame is narrower, fainter and deeper red.
            Domain.Blood => new(Art.Flame, (stronger ? 3.24f : 2.4f) * (picture ? .8f : 1f), picture ? .55f : .9f, 1.1f,
                picture ? new Color(1f, .28f, .2f, 1f) : Color.white, 0, stronger ? .18f : .10f),
            // Rune window (2026-12-09 it7): bone thinner and fainter so the steel reads through it;
            // frost wider and solid so the rime shows on bright steel.
            Domain.Bone => new(Art.Pale, (stronger ? 2.1f : 1.8f) * (picture ? .65f : 1f),
                (stronger ? .62f : .52f) * (picture ? .42f : 1f) * (.9f + (staff ? .035f : .1f) * Mathf.Sin(now * Mathf.PI)), .25f, Color.white),
            Domain.Frost => new(Art.Rime, picture ? (stronger ? 2.8f : 2.4f) : stronger ? 2.0f : 1.7f,
                picture ? 1f : stronger ? 1f : .85f, .15f, Color.white),
            _ => HexLight(stronger, draught)
        };

        static Strip HexLight(bool stronger, float draught, float alpha = .8f) => new(Art.Witchlight,
            (stronger ? 2.8f : 2.2f) * Mathf.Lerp(1f, 1.3f, draught), Mathf.Lerp(alpha, 1f, draught), .45f, Color.white);
        static Strip Shadow(bool stronger) => new(Art.Shadow, 2f, stronger ? .8f : .65f, .30f, Color.white);

        void DrawSheaths(Vector3 a, Vector3 b, float width, Vector3 facing, Vector3 up, float now,
            float draught, float progress, RuneBladeGlow.Change change, float flash)
        {
            var lower = hilt ?? tip ?? Domain.Hex;
            var upper = tip ?? hilt ?? Domain.Hex;
            bool mixed = lower != upper;
            if (staff)
            {
                if (mixed)
                {
                    DrawStrip(0, Primary(lower, false, draught, now), a, b, width, facing, up, now, flash,
                        progress, change, 0);
                    DrawStrip(1, Primary(upper, false, draught, now), b, b + up * .50f, width, facing, up, now, flash,
                        progress, change, 1, fixedWidth: .26f);
                    return;
                }
                // A wrap and a crown with the same material can share a mesh.
                int main = lower == Domain.Hex ? 1 : 0;
                DrawStrip(main, Primary(lower, doubling, draught, now), a, b, width, facing, up, now, flash,
                    progress, change, main, crown: true);
                DrawStrip(1 - main, Accent(lower, draught), a, b, width, facing, up, now, flash,
                    progress, change, 1 - main);
                return;
            }

            bool movingSeat = progress < 1f && change != RuneBladeGlow.Change.Preview;
            if (movingSeat && hilt.HasValue && tip.HasValue)
            {
                DrawStrip(0, Primary(lower, doubling, draught, now), a, b, width, facing, up, now, flash,
                    progress, change, 0, seam: -1);
                DrawStrip(1, Primary(upper, doubling, draught, now), a, b, width, facing, up, now, flash,
                    progress, change, 1, seam: 1);
                return;
            }

            Strip first, second = default;
            int split = 0;
            if (!mixed)
            {
                first = lower == Domain.Hex ? Shadow(doubling) : Primary(lower, doubling, draught, now);
                second = lower == Domain.Hex ? HexLight(doubling, draught) : Accent(lower, draught);
            }
            else if (Owns(Domain.Blood, Domain.Bone))
            {
                first = new Strip(Art.Pale, picture ? 1.5f : 2.2f, picture ? .2f : .4f, .25f, Color.white);
                second = new Strip(Art.Pyre, 2.4f, .90f, 1.1f, Color.white, 0, .10f);
            }
            else if (Owns(Domain.Blood, Domain.Frost))
            {
                first = Primary(lower, false, draught, now);
                second = Primary(upper, false, draught, now);
                if (lower == Domain.Blood) first = Quenched(first);
                else second = Quenched(second);
                split = 1;
            }
            else if (Owns(Domain.Bone, Domain.Frost))
            {
                first = new Strip(Art.PaleCold, picture ? 1.4f : 2.0f, picture ? .40f : .62f, .25f, Color.white);
                second = default;
            }
            else if (Owns(Domain.Blood, Domain.Hex))
            {
                first = Shadow(false);
                second = new Strip(Art.Witchfire, 2.4f, .9f, .8f, Color.white, 0, .10f);
            }
            else if (Owns(Domain.Bone, Domain.Hex))
            {
                first = Primary(Domain.Bone, false, draught, now);
                second = HexLight(false, draught, .5f);
            }
            else
            {
                first = Shadow(false);
                second = Primary(Domain.Frost, false, draught, now);
            }

            DrawStrip(0, first, a, b, width, facing, up, now, flash, progress, change, 0, seam: -split);
            DrawStrip(1, second, a, b, width, facing, up, now, flash, progress, change, 1, seam: split);
        }

        Strip Accent(Domain domain, float draught) => domain switch
        {
            // Double Blood: a little wider and taller than single Blood, never a big card.
            Domain.Blood => new(Art.Lick, doubling ? 4.0f : 3.4f, (doubling ? .40f : .32f) * (picture ? .55f : 1f), 1.7f,
                picture ? new Color(1f, .28f, .2f, 1f) : Color.white, doubling ? .32f : .50f),
            Domain.Bone => new(Art.Mist, picture ? 1.6f : 2.4f, picture ? .08f : .22f, .40f, Color.white),
            Domain.Hex => Shadow(doubling),
            Domain.Frost => new(Art.Mist, doubling ? 3f : 2.4f, picture ? (doubling ? .60f : .50f) : doubling ? .45f : .32f, .10f,
                new Color(.72f, .88f, 1f, 1f)),
            _ when draught > 0f => HexLight(false, draught, draught * .8f),
            _ => default
        };

        static Strip Quenched(Strip strip) => new(strip.art, strip.width * .8f, strip.alpha, strip.speed, strip.colour);
        bool Owns(Domain a, Domain b) => hilt == a && tip == b || hilt == b && tip == a;

        void DrawStrip(int index, Strip strip, Vector3 a, Vector3 b, float width, Vector3 facing, Vector3 up, float now,
            float flash, float progress, RuneBladeGlow.Change change, int socket, float fixedWidth = 0f, int seam = 0,
            bool crown = false)
        {
            var renderer = strips[index];
            renderer.enabled = strip.alpha > .001f;
            if (!renderer.enabled) return;
            if (!meshes[index])
            {
                var mesh = meshes[index] = Instantiate(sheaths[index].sharedMesh);
                mesh.MarkDynamic();
                sheaths[index].sharedMesh = mesh;
            }
            var target = meshes[index];
            renderer.sharedMaterial = MaterialFor(strip.art);
            float w = fixedWidth > 0 ? fixedWidth : strip.width * width;
            if (staff) w = Mathf.Min(.32f, Mathf.Max(w, .18f));
            if (!staff && strip.art is (Art.Flame or Art.Pyre or Art.Witchfire) &&
                !Owns(Domain.Blood, Domain.Frost)) w = Mathf.Max(.20f, w);
            WritePart(0, a, b, w, fixedWidth > 0f, seam);
            if (crown) WritePart(StripVertices, b, b + up * (doubling ? .70f : .50f), doubling ? .32f : .26f, true, 0);
            else for (int i = StripVertices; i < points.Length; i++) points[i] = points[0];
            target.vertices = points;
            target.uv = uv;
            target.colors = colours;
            target.RecalculateBounds();

            void WritePart(int offset, Vector3 start, Vector3 end, float breadth, bool upright, int segment)
            {
                var length = end - start;
                Vector3 cross = Vector3.Cross(length.normalized, facing);
                if (cross.sqrMagnitude < .0001f) cross = Vector3.Cross(length.normalized, up);
                if (cross.sqrMagnitude < .0001f) cross = Vector3.Cross(length.normalized, Vector3.right);
                cross.Normalize();
                float tongue = upright || staff ? 0f : strip.tongue;
                float first = segment > 0 ? .35f : 0f;
                float last = segment < 0 ? .65f : 1f + tongue;
                float phase = Mathf.Repeat(now * strip.speed * (staff ? .4f : 1f), 1f);
                float tiles = strip.art is Art.Lick ? 1.2f : 1f;
                bool innerSeat = change is RuneBladeGlow.Change.SeatHilt or RuneBladeGlow.Change.RemoveHilt;
                bool removing = change is RuneBladeGlow.Change.RemoveHilt or RuneBladeGlow.Change.RemoveTip;
                bool animate = change != RuneBladeGlow.Change.Preview &&
                    (segment == 0 && (!staff || hilt == null || tip == null) || socket == (innerSeat ? 0 : 1));
                for (int i = 0; i <= Segments; i++)
                {
                    float t = Mathf.Lerp(first, last, i / (float)Segments);
                    var centre = start + t * length + up * (strip.lift * width) + facing * (.010f + index * .005f);
                    float taper = tongue <= 0f ? Mathf.Lerp(1f, upright ? .06f : .75f, t) :
                        t <= 1f ? Mathf.Lerp(1f, .6f, t) : .6f * (1f - (t - 1f) / tongue);
                    Vector3 edge = cross * (breadth * (picture ? .22f : .5f) * taper);
                    float blend = segment == 0 ? 1f : segment < 0 ? Mathf.InverseLerp(.65f, .35f, t) : Mathf.InverseLerp(.35f, .65f, t);
                    if (animate && progress < 1f)
                    {
                        float position = Mathf.InverseLerp(first, last, t);
                        float distance = innerSeat ? position : 1f - position;
                        float edgeAt = removing ? 1f - progress : progress;
                        blend *= Mathf.Clamp01((edgeAt - distance) * 10f);
                    }
                    // Soft ends: the sheath grows out of the guard and thins into air at the tip.
                    float along = Mathf.InverseLerp(first, last, t);
                    blend *= Mathf.SmoothStep(0f, 1f, along / .10f) * Mathf.SmoothStep(0f, 1f, (1f - along) / .14f);
                    float sweep = flash < 0f ? 1f : 1f + (staff ? .06f : .80f) * Mathf.Clamp01(1f - Mathf.Abs(t - flash) * 4f);
                    var colour = strip.colour;
                    colour.a = Mathf.Clamp01(strip.alpha * blend * sweep);
                    colour.r *= sweep; colour.g *= sweep; colour.b *= sweep;
                    if (doubling && strip.art == Art.Flame) colour *= new Color(1.25f, 1.25f, 1.25f, 1f);
                    if (picture) colour *= new Color(.55f, .55f, .55f, .28f);
                    int vertex = offset + i * 2;
                    points[vertex] = centre - edge - transform.position;
                    points[vertex + 1] = centre + edge - transform.position;
                    uv[vertex] = new Vector2(t * tiles - phase, 0f);
                    uv[vertex + 1] = new Vector2(t * tiles - phase, 1f);
                    colours[vertex] = colours[vertex + 1] = colour;
                }
            }
        }

        void DrawSeat(int index, Domain? rune, Vector3 position, float width, Vector3 facing, Vector3 up)
        {
            var renderer = seats[index];
            renderer.enabled = rune.HasValue;
            if (rune is not Domain domain) return;
            renderer.sharedMaterial = MaterialFor(Art.Seat);
            renderer.transform.SetPositionAndRotation(position + facing * (width * .20f + .025f),
                Quaternion.LookRotation(facing, up));
            renderer.transform.localScale = Vector3.one * (width * (picture ? .55f : 1.5f));
            block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetColor("_Color", RuneInk(domain));
            block.SetFloat("_Alpha", picture ? .08f : .3f);
            renderer.SetPropertyBlock(block);
        }

        void OnDisable()
        {
            configured = false;
            heat.enabled = false;
            foreach (var ps in particles) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) if (mesh) Destroy(mesh);
        }
    }
}
