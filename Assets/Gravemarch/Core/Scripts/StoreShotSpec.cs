using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;

namespace Gravemarch.Core
{
    internal sealed class StoreShotSpec
    {
        public StoreShotSpec() { }

        // Fields mirror the JSON spec. Camera coordinates use world axes by default.
        public sealed class Point
        {
            public float x, y, z;
            internal Vector3 Value => new(x, y, z);
            internal bool Finite => float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z);
        }

        public sealed class Crowd
        {
            public int count;
            public float radius;
        }

        public sealed class Cast
        {
            public string skill;
            public float delay;
        }

        public sealed class LineOfSight
        {
            public float radius;
            public float? nearClear;
        }

        public sealed class Formation
        {
            public int count;
            public float arcDegrees, minDist, maxDist;
            public string facing = "hero";
        }

        public sealed class Aim
        {
            public string mode;
            public float yawOffset;
        }

        public sealed class FillLight
        {
            public float intensity, range;
            public string color;
            public Point offset;
        }

        public sealed class CameraSpec
        {
            public string name, mode;
            public Point offset, lookAt;
            public float? fov, yaw;
            public int? width, height, supersample;
        }

        internal sealed class View
        {
            internal string Suffix, Mode;
            internal Point Offset, LookAt;
            internal float? Fov, Yaw;
            internal int Width, Height, Supersample;
            internal bool ScreenHud;
            internal string FileName(string moment) => Suffix == null ? moment : moment + "_" + Suffix;
        }

        public string name, hero, weapon, province, forks, heroAnim;
        public int? knightLook, seed, startLevel;
        public string[] skills = Array.Empty<string>();
        public float waitSeconds;
        public Crowd minEnemiesInRadius;
        public Cast[] cast;
        public JsonElement? captureAfter;
        public float? heroFacing, yaw;
        public bool heroPassive, enemiesUnkillable, clearCorpses, cameraRelative;
        public LineOfSight clearLineOfSight;
        public Formation formation;
        public Aim aim;
        public FillLight fillLight;
        public float nearClear;
        public string camera = "game";
        public CameraSpec[] cameras;
        public Point offset = new() { x = 4f, y = 2f, z = -5f };
        public Point lookAt = new() { y = 1f };
        public float fov = 48f;
        public bool hud;
        public int width, height, supersample = 1;

        static readonly JsonSerializerOptions Json = new() { IncludeFields = true };
        internal string ToLog() => JsonSerializer.Serialize(this, Json);
        internal float Radius => minEnemiesInRadius?.radius ?? 10f;
        internal float NearClear => clearLineOfSight?.nearClear ?? nearClear;
        internal float[] CaptureTimes { get; private set; }
        internal View[] Views { get; private set; }
        internal Color FillColor { get; private set; }
        internal string MomentName(int index) => captureAfter?.ValueKind == JsonValueKind.Array ? name + "_t" + index : name;

        internal static StoreShotSpec[] Read(string path)
        {
            using var json = JsonDocument.Parse(File.ReadAllText(path));
            var list = json.RootElement.ValueKind == JsonValueKind.Array ? json.RootElement : json.RootElement.GetProperty("shots");
            var shots = list.Deserialize<StoreShotSpec[]>(Json);
            if (shots == null || shots.Length == 0 || shots.Any(shot => shot == null))
                throw new ArgumentException("The store spec needs at least one shot.");
            return shots;
        }

        internal void Validate()
        {
            if (!SafeName(name)) throw new ArgumentException("Use letters, digits, underscores or hyphens in the shot name.");
            if (hero != "knight" || knightLook is < 0 || knightLook > KnightLooks.LastIndex || seed < 0 || startLevel is < 1 or > 97)
                throw new ArgumentException(name + ": expected Knight, look 0-3, a nonnegative seed and level 1-97.");
            if (heroAnim is not (null or "idle" or "attack"))
                throw new ArgumentException(name + ": expected optional heroAnim idle/attack.");
            if (!float.IsFinite(yaw ?? 0f) || !float.IsFinite(heroFacing ?? 0f))
                throw new ArgumentException(name + ": hero facing must be finite.");
            if (aim is { } direction && (direction.mode != "awayFromCamera" || !float.IsFinite(direction.yawOffset)))
                throw new ArgumentException(name + ": aim needs mode awayFromCamera and finite yawOffset.");
            if (formation is { } arc && (arc.count < 0 || !float.IsFinite(arc.arcDegrees) || arc.arcDegrees is <= 0f or > 360f ||
                !Nonnegative(arc.minDist) || !float.IsFinite(arc.maxDist) || arc.maxDist <= 0f || arc.maxDist < arc.minDist ||
                arc.facing != "hero"))
                throw new ArgumentException(name + ": formation needs a nonnegative count, an arc in (0, 360], ordered distances and facing hero.");
            if (fillLight is { } light)
            {
                if (!Nonnegative(light.intensity) || !float.IsFinite(light.range) || light.range <= 0f || light.offset?.Finite != true ||
                    light.color?.Length != 7 || light.color[0] != '#' || !ColorUtility.TryParseHtmlString(light.color, out Color color))
                    throw new ArgumentException(name + ": fillLight needs nonnegative intensity, positive range, color #RRGGBB and finite offset.");
                FillColor = color;
            }
            if (!Nonnegative(nearClear) || !Nonnegative(NearClear) ||
                (clearLineOfSight is { } sight && !Nonnegative(sight.radius)))
                throw new ArgumentException(name + ": invalid line of sight or near-clear distance.");
            CaptureTimes = captureAfter switch
            {
                null => new[] { cast.Length > 0 || heroAnim == "attack" ? .32f : 0f },
                { ValueKind: JsonValueKind.Number } time => new[] { ReadTime(time) },
                { ValueKind: JsonValueKind.Array } times => times.EnumerateArray().Select(ReadTime).ToArray(),
                _ => Array.Empty<float>()
            };
            if (!Nonnegative(waitSeconds) || CaptureTimes.Length == 0 || CaptureTimes.Any(t => !Nonnegative(t)) ||
                (minEnemiesInRadius is { } crowd && (crowd.count < 0 || !float.IsFinite(crowd.radius) || crowd.radius <= 0f)) ||
                cast.Any(c => c == null || string.IsNullOrWhiteSpace(c.skill) || !Nonnegative(c.delay)))
                throw new ArgumentException(name + ": invalid wait, crowd, or cast settings.");
            if (cameras != null && (cameras.Length == 0 || cameras.Any(c => c == null || !SafeName(c.name))))
                throw new ArgumentException(name + ": cameras needs at least one named view with a safe suffix.");
            Views = cameras == null ? new[] { ResolveView(null) } : cameras.Select(ResolveView).ToArray();
            foreach (var view in Views)
            {
                string label = view.FileName(name);
                if (view.Mode is not ("game" or "free") || !float.IsFinite(view.Yaw ?? 0f))
                    throw new ArgumentException(label + ": expected camera mode game/free and finite yaw.");
                if (view.Mode == "free" && (view.Offset?.Finite != true || view.LookAt?.Finite != true ||
                    (view.LookAt.Value - view.Offset.Value).sqrMagnitude < .0001f))
                    throw new ArgumentException(label + ": free camera needs distinct offset and lookAt.");
                if (view.Fov is float degrees && (!float.IsFinite(degrees) || degrees is < 1f or > 179f))
                    throw new ArgumentException(label + ": camera FOV must be in 1-179 degrees.");
                if (view.Width <= 0 || view.Height <= 0 || view.Supersample is < 1 or > 4 ||
                    (!view.ScreenHud && (view.Width > SystemInfo.maxTextureSize / view.Supersample ||
                        view.Height > SystemInfo.maxTextureSize / view.Supersample)))
                    throw new ArgumentException(label + ": invalid dimensions or supersample for this GPU.");
            }
        }

        View ResolveView(CameraSpec view)
        {
            int w = view?.width ?? width, h = view?.height ?? height, scale = view?.supersample ?? supersample;
            string mode = view?.mode ?? camera;
            return new View
            {
                Suffix = view?.name,
                Mode = mode,
                Offset = view?.offset ?? offset,
                LookAt = view?.lookAt ?? lookAt,
                Fov = mode == "free" ? view?.fov ?? fov : view?.fov,
                Yaw = view?.yaw,
                Width = w,
                Height = h,
                Supersample = scale,
                ScreenHud = view == null && hud && w == 1920 && h == 1080
            };
        }

        static bool SafeName(string value) =>
            !string.IsNullOrWhiteSpace(value) && value.All(c => char.IsLetterOrDigit(c) || c is '_' or '-') &&
            !System.Text.RegularExpressions.Regex.IsMatch(value, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static float ReadTime(JsonElement value) =>
            value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out float time) ? time : float.NaN;
        static bool Nonnegative(float seconds) => float.IsFinite(seconds) && seconds >= 0f;
    }
}
