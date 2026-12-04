using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.FX
{
    /// Round 20: subscribes the weapon-type effects (GMFxSwing) to Core's hooks (Core/Scripts/Weapons.cs, WeaponFx.Swing and
    /// WeaponFx.Hit) at start-up, so Core needs no call of its own. -oldweapons (Core's round-19 mode) and -noweaponfx leave
    /// the hooks empty, so Core plays its fallback.
    public static class GMFxWeaponHook
    {
        static RuneBladeGlow glow;
        internal static void HideTrails(List<Renderer> hidden)
        {
            if (glow) glow.HideTrails(hidden);
        }
        internal static bool HasRuneGlow => glow && glow.Visible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-noweaponfx" || a == "-oldweapons") return;
            WeaponFx.Swing = OnSwing;
            WeaponFx.Hit = OnHit;
            var driver = new GameObject("[Rune Blade Glow]");
            Object.DontDestroyOnLoad(driver);
            glow = driver.AddComponent<RuneBladeGlow>();
            GMFxBlade.Start();   // round 24: samples the hero's weapon from his first frame (greatsword path, mace ground contact)
        }

        static SwingType Type(WeaponType t) => t switch { WeaponType.Axe => SwingType.Axe, WeaponType.Mace => SwingType.Mace, WeaponType.Greatsword => SwingType.Greatsword, _ => SwingType.Sword };
        static SwingMove Move(string m) => m switch { "finisher" => SwingMove.Finisher, "heavy" => SwingMove.Heavy, "cleave" => SwingMove.Cleave, _ => SwingMove.Light };
        /// -1 (the plain start sword) draws as Tempered steel; 0 Worn, 1 Tempered, 2 Lordly, 3 Ancient.
        public static Finish FinishOf(int rarity) => rarity <= -1 ? Finish.Tempered : (Finish)Mathf.Clamp(rarity, 0, 3);
        /// The Ancient trail colours: the Domain cloth colours, muted (brief r19 section 5); Hex is violet-black, not the elites' violet.
        public static Color DomainTrail(Domain? d)
        {
            string h = d switch { Domain.Frost => "8FB8D8", Domain.Blood => "8A2228", Domain.Hex => "4A2A5E", Domain.Bone => "D8CBA4", Domain.Iron => "6F8FB0", Domain.Ash => "8A7466", _ => "9AA3AE" };
            ColorUtility.TryParseHtmlString("#" + h, out var c); return c;
        }

        static bool OnSwing(SwingCall c)
        {
            var t = Type(c.type); var m = Move(c.move); var f = FinishOf(c.rarity); var dc = DomainTrail(c.domain);
            // Use the clip's measured swing direction when there is one.
            int dir = c.dir != 0 ? c.dir : c.move == "light1" ? -1 : 1;
            if (t == SwingType.Greatsword && Hero.I && c.hero == Hero.I.transform)
            {
                var hero = Hero.I;
                bool packSlash = CurrentKnight && KnightFx.IsOwned(KnightFx.WeaponSlash);
                if (packSlash)
                    hero.AtWeaponContact(_ => GMFxBlade.PlayKnightSlash(hero, c, dir));

                var hilt = RuneBook.Socketed(0);
                var tip = RuneBook.Socketed(1);
                bool runeTrail = false;
                if (hilt != null || tip != null)
                {
                    dc = RuneTint((hilt ?? tip).Domain);
                    f = Finish.Ancient;
                    runeTrail = glow && glow.StartTrail(hilt ?? tip, tip ?? hilt);
                }
                if (packSlash || runeTrail)
                {
                    if (m == SwingMove.Heavy)
                    {
                        var aim = Vector3.ProjectOnPlane(c.aim, Vector3.up);
                        var wave = FxPool.Play("gs_dust_wave", c.origin,
                            Quaternion.LookRotation(aim.sqrMagnitude > .001f ? aim : Vector3.forward), 1f, 1.4f);
                        if (wave) wave.transform.localScale = Vector3.one * c.reach;
                    }
                    return true;
                }
            }
            if (t == SwingType.Mace)
            {
                if (m == SwingMove.Cleave) { GMFxSwing.Ring(f, dc, c.ringAt == Vector3.zero ? c.origin : c.ringAt, c.ring > 0 ? c.ring : c.reach); return true; }
                // round 24 (owner note 8): a ring blow draws its crack where and when the head reaches the ground (GMFxBlade);
                // light blows have no ground effect
                if (c.ring > 0 && c.hero) { GMFxBlade.WatchMaceImpact(c.hero, f, dc, c.ring, c.ringAt); return true; }
                GMFxSwing.Swing(t, m, f, dc, c.origin, c.aim, c.reach, c.arc, dir, c.roll, c.ring > 0 ? c.ringAt : (Vector3?)null, c.hero);
                if (c.ring > 0) GMFxSwing.Ring(f, dc, c.ringAt, c.ring);
                return true;
            }
            GMFxSwing.Swing(t, m, f, dc, c.origin, c.aim, c.reach, c.shape == HitShape.Line ? 0f : c.arc, dir, c.roll, null, c.hero);
            return true;
        }

        internal static Color RuneTint(Domain domain)
        {
            if (domain == Domain.Blood) return new Color32(101, 37, 62, 255);
            if (domain == Domain.Hex) return new Color32(132, 84, 207, 255);
            if (domain == Domain.Frost) return new Color32(116, 191, 244, 255);
            if (domain == Domain.Bone) return new Color32(229, 216, 179, 255);
            return DomainTrail(domain);
        }

        static int hitsThisFrame, frame = -1;
        static bool CurrentKnight => HeroKit.Current == HeroKit.Knight && !HeroKit.OldKnight;

        static bool OnHit(HitCall h)
        {
            if (Time.frameCount != frame) { frame = Time.frameCount; hitsThisFrame = 0; }
            if (++hitsThisFrame > 6) return true;   // budget: at most 6 marks per swing (the nearest come first from Core)
            var t = Type(h.type);
            if (t == SwingType.Greatsword && h.skeleton && CurrentKnight && KnightFx.IsOwned(KnightFx.WeaponHit))
            {
                if (!FxPool.KnightImpactMuted)
                {
                    // Seat the flash on the near side of the ribs so it is visible at contact.
                    Vector3 direction = h.dir.sqrMagnitude > .001f ? h.dir : Vector3.forward;
                    FxPool.PlayOwnedKnight(KnightFx.WeaponHit, h.at - direction * .22f,
                        Quaternion.LookRotation(-direction), Vector3.one * .36f, .20f, null);
                }
                return true;
            }
            GMFxSwing.Hit(t, FinishOf(h.rarity), Color.gray, h.at - Vector3.up * 1.05f, h.dir, h.crit);
            return true;
        }
    }

    /// The same bands and materials are used on the held sword and on the menu's isolated sword.
    [DefaultExecutionOrder(440)]
    sealed class RuneBladeGlow : MonoBehaviour
    {
        internal enum Change { Preview, SeatHilt, SeatTip, RemoveHilt, RemoveTip, Swap }

        internal readonly struct Blade
        {
            internal readonly Vector3 pommel, point, face;
            internal readonly float width;

            Blade(Vector3 pommel, Vector3 point, Vector3 face, float width)
            {
                this.pommel = pommel;
                this.point = point;
                this.face = face;
                this.width = width;
            }

            internal static bool Measure(GameObject weapon, Vector3 grip, out Blade blade)
            {
                blade = default;
                float longest = 0;
                foreach (var part in weapon.GetComponentsInChildren<MeshFilter>())
                {
                    if (!part.sharedMesh) continue;
                    var bounds = part.sharedMesh.bounds;
                    var size = bounds.size;
                    int length = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
                    var range = Vector3.zero;
                    range[length] = bounds.extents[length];
                    var a = part.transform.TransformPoint(bounds.center - range);
                    var b = part.transform.TransformPoint(bounds.center + range);
                    var distance = Vector3.Distance(a, b);
                    if (distance <= longest) continue;
                    longest = distance;
                    if ((b - grip).sqrMagnitude < (a - grip).sqrMagnitude) (a, b) = (b, a);
                    int first = (length + 1) % 3, second = (length + 2) % 3;
                    int thin = size[first] < size[second] ? first : second;
                    var normal = Vector3.zero;
                    normal[thin] = 1;
                    var across = Vector3.zero;
                    int wide = thin == first ? second : first;
                    across[wide] = bounds.extents[wide] * 2;
                    blade = new Blade(weapon.transform.InverseTransformPoint(a), weapon.transform.InverseTransformPoint(b),
                        weapon.transform.InverseTransformDirection(part.transform.TransformDirection(normal)),
                        weapon.transform.InverseTransformVector(part.transform.TransformVector(across)).magnitude);
                }
                return longest > 0;
            }
        }

        readonly struct LightBand
        {
            internal readonly Color color, core;
            internal readonly float width, alpha, motes;

            internal LightBand(DomainRune rune, float strength = 1)
            {
                color = rune == null ? Color.clear : GMFxWeaponHook.RuneTint(rune.Domain).linear;
                core = rune?.Domain == Domain.Blood ? Color.Lerp(color, new Color(.68f, .29f, .20f).linear, .32f) :
                    Color.Lerp(color, Color.white, .23f);
                width = rune == null ? 0f : rune.Grade == RuneGrade.Lesser ? .30f : .95f;
                alpha = rune == null ? 0f : (.27f + .06f * (int)rune.Grade) * strength;
                motes = rune?.Grade == RuneGrade.Grand ? 1 : 0;
            }

            LightBand(Color color, Color core, float width, float alpha, float motes)
            {
                this.color = color; this.core = core; this.width = width; this.alpha = alpha; this.motes = motes;
            }

            internal static LightBand Mix(LightBand a, LightBand b, float t)
            {
                var lit = a.alpha == 0 ? b : a;
                var end = b.alpha == 0 ? a : b;
                return new LightBand(Color.Lerp(lit.color, end.color, t), Color.Lerp(lit.core, end.core, t),
                    Mathf.Lerp(lit.width, end.width, t), Mathf.Lerp(a.alpha, b.alpha, t), Mathf.Lerp(a.motes, b.motes, t));
            }
        }

        readonly LineRenderer[] bands = new LineRenderer[2];
        readonly ParticleSystem[] motes = new ParticleSystem[2];
        readonly ParticleSystemRenderer[] moteRenderers = new ParticleSystemRenderer[2];
        readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[8];
        readonly MaterialPropertyBlock properties = new();
        Material glowMaterial;
        GameObject weapon;
        Blade blade;
        bool measured, manual;
        DomainRune lastHilt, lastTip;
        LightBand fromHilt, fromTip, toHilt, toTip;
        Change change;
        float changedAt, seconds;
        static Material maskMaterial;

        struct Sample
        {
            internal float time;
            internal Vector3 hilt, tip;
        }

        sealed class Ribbon
        {
            internal Mesh mesh;
            internal MeshRenderer renderer;
            internal float at;
        }

        readonly Sample[] history = new Sample[48];
        readonly List<Ribbon> ribbons = new();
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<Color> colors = new();
        readonly List<int> triangles = new();
        int historyNext, historyCount;
        Material ribbonMaterial;

        internal bool Visible => bands[0] && (bands[0].enabled || bands[1].enabled);

        internal void SetPreviewBlade(GameObject model, Blade shape)
        {
            manual = true;
            weapon = model;
            blade = shape;
            measured = true;
        }

        internal void SetRunes(DomainRune hilt, DomainRune tip, Change effect, float duration)
        {
            if (hilt == lastHilt && tip == lastTip && change == effect && seconds == duration) return;
            float progress = Progress;
            fromHilt = LightBand.Mix(fromHilt, toHilt, progress);
            fromTip = LightBand.Mix(fromTip, toTip, progress);
            lastHilt = hilt;
            lastTip = tip;
            var stronger = hilt == null || tip != null && tip.Points > hilt.Points ? tip : hilt;
            bool mixed = hilt != null && tip != null && tip.Domain != hilt.Domain;
            toHilt = new LightBand(mixed ? hilt : stronger, !mixed && hilt != null && tip != null ? 1.22f : 1);
            toTip = mixed ? new LightBand(tip) : toHilt;
            change = effect;
            changedAt = Time.unscaledTime;
            seconds = duration;
        }

        float Progress => seconds <= 0 ? 1 : Mathf.Clamp01((Time.unscaledTime - changedAt) / seconds);

        void LateUpdate()
        {
            if (manual) return;
            var hero = Hero.I;
            var body = GameState.Flow == FlowState.ConquestMap && GM.I ? GM.I.RuneMapBody : hero ? hero.body : null;
            var model = body ? body.Held : null;
            bool usable = model && (GameState.Flow == FlowState.ConquestMap ? body.WeaponOf == "sword_G" :
                Weapons.Current == WeaponType.Greatsword);
#if GM_SANDBOX
            if (body && body.WeaponOf == "staff") usable=false;
#endif
            if (weapon != model)
            {
                weapon = model;
                measured = model && Blade.Measure(model, body.rightHand ? body.rightHand.position : model.transform.position, out blade);
                historyCount = historyNext = 0;
            }
            if (usable && measured)
            {
                SetRunes(RuneBook.Socketed(0), RuneBook.Socketed(1), Change.Preview, 0);
                Draw(GM.I ? GameState.Flow == FlowState.ConquestMap ? GM.I.RuneMapCamera : GM.I.cam : Camera.main);
                if (GameState.Flow == FlowState.Battle)
                {
                    history[historyNext] = new Sample { time = Time.time, hilt = BladeStart, tip = BladeTip };
                    historyNext = (historyNext + 1) % history.Length;
                    historyCount = Mathf.Min(historyCount + 1, history.Length);
                }
            }
            else Hide();
            foreach (var ribbon in ribbons) if (ribbon.renderer.enabled)
            {
                DrawRibbon(ribbon);
            }
        }

        Vector3 BladeStart => weapon.transform.TransformPoint(Vector3.Lerp(blade.pommel, blade.point, .30f));
        Vector3 BladeTip => weapon.transform.TransformPoint(blade.point);

        internal void Draw(Camera camera)
        {
            if (!weapon || !measured || !EnsureBands()) { Hide(); return; }
            var a = BladeStart;
            var b = BladeTip;
            var facing = camera ? camera.orthographic ? -camera.transform.forward :
                (camera.transform.position - (a + b) * .5f).normalized : Vector3.up;
            float width = Mathf.Clamp(blade.width * weapon.transform.TransformVector(Vector3.one).magnitude / Mathf.Sqrt(3f), .08f, .32f);
            a += facing * width * .18f;
            b += facing * width * .18f;
            float t = Progress;
            if (change == Change.Swap && t < 1)
            {
                float moved = Mathf.SmoothStep(0, .38f, t);
                DrawBand(0, LightBand.Mix(fromTip, toHilt, t), a, b, .38f - moved, 1 - moved, width, facing);
                DrawBand(1, LightBand.Mix(fromHilt, toTip, t), a, b, moved, .62f + moved, width, facing);
                return;
            }
            DrawHalf(0, fromHilt, toHilt, t, a, b, width, facing);
            DrawHalf(1, fromTip, toTip, t, a, b, width, facing);
        }

        void DrawHalf(int index, LightBand before, LightBand after, float t, Vector3 a, Vector3 b, float width, Vector3 facing)
        {
            const float middle = .5f, blend = .12f;
            float start = index == 0 ? 0 : middle - blend;
            float end = index == 0 ? middle + blend : 1;
            bool seat = index == 0 ? change == Change.SeatHilt : change == Change.SeatTip;
            bool remove = index == 0 ? change == Change.RemoveHilt : change == Change.RemoveTip;
            if (t < 1 && (seat || remove))
            {
                float seam = Mathf.Lerp(start, end, seat ? t : 1 - t);
                DrawBand(index, seat ? after : before, a, b, start, seam, width, facing);
                return;
            }
            DrawBand(index, LightBand.Mix(before, after, t), a, b, start, end, width, facing);
        }

        void DrawBand(int index, LightBand light, Vector3 a, Vector3 b, float start, float end, float width, Vector3 facing)
        {
            var band = bands[index];
            band.gameObject.layer = weapon.layer;
            band.enabled = light.alpha > .002f && end - start > .003f;
            if (!band.enabled) { if (motes[index]) motes[index].Clear(); return; }
            properties.Clear();
            properties.SetColor("_ColorEdge", light.color * .54f);
            properties.SetColor("_ColorMid", light.color);
            properties.SetColor("_ColorCore", light.core);
            properties.SetFloat("_Alpha", light.alpha);
            properties.SetFloat("_Opaque", .28f);
            properties.SetFloat("_Soft", .58f);
            band.SetPropertyBlock(properties);
            band.widthMultiplier = width * light.width;
            var across = Vector3.Cross((b - a).normalized, facing) * width * (1f - light.width) * .34f;
            for (int i = 0; i < 5; i++) band.SetPosition(i, Vector3.Lerp(a, b, Mathf.Lerp(start, end, i / 4f)) + across);
            DrawMotes(index, light, Vector3.Lerp(a, b, start), Vector3.Lerp(a, b, end), width, across.normalized, facing);
        }

        void DrawMotes(int index, LightBand light, Vector3 a, Vector3 b, float width, Vector3 across, Vector3 facing)
        {
            if (light.motes <= .01f) { if (motes[index]) motes[index].Clear(); return; }
            if (!motes[index])
            {
                var go = new GameObject("Grand rune motes") { layer = weapon.layer };
                go.transform.SetParent(transform, false);
                var system = motes[index] = go.AddComponent<ParticleSystem>();
                var main = system.main;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = particles.Length;
                var emission = system.emission;
                emission.enabled = false;
                var renderer = moteRenderers[index] = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = glowMaterial;
            }
            moteRenderers[index].gameObject.layer = weapon.layer;
            properties.Clear();
            properties.SetColor("_ColorCore", light.core);
            properties.SetColor("_ColorMid", light.color);
            properties.SetColor("_ColorEdge", light.color * .55f);
            properties.SetFloat("_Alpha", .58f);
            properties.SetFloat("_Soft", .78f);
            moteRenderers[index].SetPropertyBlock(properties);
            if (across == Vector3.zero) across = Vector3.Cross((b - a).normalized, facing);
            for (int i = 0; i < particles.Length; i++)
            {
                float age = Mathf.Repeat(Time.unscaledTime * .46f + i * .619f + index * .13f, 1);
                var color = Color.white;
                color.a = Mathf.Sin(age * Mathf.PI) * light.motes * .8f;
                particles[i].position = Vector3.Lerp(a, b, Mathf.Repeat(i * .381966f + .1f, 1)) +
                    across * width * age * (i % 2 == 0 ? 1 : -1) + facing * width * .17f;
                particles[i].startColor = color;
                particles[i].startSize = width * Mathf.Lerp(.10f, .21f, age);
                particles[i].remainingLifetime = particles[i].startLifetime = 1;
            }
            motes[index].SetParticles(particles, particles.Length);
        }

        bool EnsureBands()
        {
            if (glowMaterial) return true;
            if (!maskMaterial)
            {
                var source = Library.Fx("chest_open");
                var flash = source ? source.transform.Find("fin_flash") : null;
                var renderer = flash ? flash.GetComponent<ParticleSystemRenderer>() : null;
                if (renderer) maskMaterial = renderer.sharedMaterial;
            }
            if (!maskMaterial) return false;
            glowMaterial = maskMaterial;
            for (int i = 0; i < bands.Length; i++)
            {
                var go = new GameObject(i == 0 ? "Hilt glow" : "Tip glow") { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                var band = bands[i] = go.AddComponent<LineRenderer>();
                band.enabled = false;
                band.sharedMaterial = glowMaterial;
                band.positionCount = 5;
                band.useWorldSpace = true;
                band.shadowCastingMode = ShadowCastingMode.Off;
                band.receiveShadows = false;
                band.lightProbeUsage = LightProbeUsage.Off;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    i == 0 ? new[] { new GradientAlphaKey(.8f, 0), new GradientAlphaKey(1, .60f), new GradientAlphaKey(0, 1) } :
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .40f), new GradientAlphaKey(.8f, 1) });
                band.colorGradient = gradient;
            }
            return true;
        }

        void Hide()
        {
            foreach (var band in bands) if (band) band.enabled = false;
            foreach (var system in motes) if (system) system.Clear();
        }

        internal bool StartTrail(DomainRune inner, DomainRune outer)
        {
            if (historyCount < 3) return false;
            if (!ribbonMaterial)
            {
                var asset = Library.Fx("swing_greatsword");
                var renderer = asset ? asset.GetComponentInChildren<ParticleSystemRenderer>(true) : null;
                if (renderer) ribbonMaterial = renderer.sharedMaterial;
            }
            if (!ribbonMaterial) return false;
            var ribbon = ribbons.Find(r => !r.renderer.enabled);
            if (ribbon == null)
            {
                var go = new GameObject("Rune swing ribbon");
                go.transform.SetParent(transform, false);
                var mesh = new Mesh { name = "Rune swing ribbon" };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = ribbonMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                ribbon = new Ribbon { mesh = mesh, renderer = renderer };
                ribbons.Add(ribbon);
            }
            var core = GMFxWeaponHook.RuneTint(inner.Domain).linear;
            var edge = GMFxWeaponHook.RuneTint(outer.Domain).linear;
            properties.Clear();
            // In the existing swing shader _ColorCore is the leading outer rim.
            properties.SetColor("_ColorCore", Color.Lerp(edge, Color.white, .20f));
            properties.SetColor("_ColorMid", core);
            properties.SetColor("_ColorEdge", core * .55f);
            properties.SetFloat("_Alpha", Mathf.Min(.8f, .70f + .05f * Mathf.Max(inner.Points, outer.Points)));
            properties.SetFloat("_ArcDeg", 360);
            properties.SetFloat("_Dir", 1);
            ribbon.renderer.SetPropertyBlock(properties);
            ribbon.at = Time.time;
            ribbon.mesh.Clear();
            ribbon.renderer.forceRenderingOff = false;
            ribbon.renderer.enabled = true;
            DrawRibbon(ribbon);
            return true;
        }

        internal void HideTrails(List<Renderer> hidden)
        {
            foreach (var ribbon in ribbons)
                if (ribbon.renderer.enabled && !ribbon.renderer.forceRenderingOff)
                { hidden.Add(ribbon.renderer); ribbon.renderer.forceRenderingOff = true; }
        }

        void DrawRibbon(Ribbon ribbon)
        {
            float fade = Mathf.Clamp01((Time.time - ribbon.at - GMFxBlade.After) / GMFxBlade.FadeTime);
            if (fade >= 1 || !weapon || historyCount < 3 || GameState.Flow is not (FlowState.Battle or FlowState.Paused))
            {
                ribbon.renderer.enabled = false;
                return;
            }
            vertices.Clear(); uv.Clear(); colors.Clear(); triangles.Clear();
            float from = ribbon.at - GMFxBlade.Before;
            float to = Mathf.Min(Time.time, ribbon.at + GMFxBlade.After);
            for (int i = historyCount; i > 0; i--)
            {
                var sample = history[(historyNext - i + history.Length) % history.Length];
                if (sample.time < from || sample.time > to) continue;
                int index = vertices.Count;
                float u = Mathf.InverseLerp(from, to, sample.time);
                vertices.Add(sample.hilt); vertices.Add(sample.tip);
                uv.Add(new Vector2(u, .3f)); uv.Add(new Vector2(u, 1));
                var color = new Color(1, 1, fade * .9f, 1 - fade);
                colors.Add(color); colors.Add(color);
                if (index == 0) continue;
                triangles.Add(index - 2); triangles.Add(index - 1); triangles.Add(index + 1);
                triangles.Add(index - 2); triangles.Add(index + 1); triangles.Add(index);
            }
            // Keep the last complete trail when its samples age out of the ring buffer.
            if (triangles.Count == 0) return;
            ribbon.mesh.Clear();
            ribbon.mesh.SetVertices(vertices);
            ribbon.mesh.SetUVs(0, uv);
            ribbon.mesh.SetColors(colors);
            ribbon.mesh.SetTriangles(triangles, 0);
        }

        void OnDestroy()
        {
            foreach (var ribbon in ribbons) if (ribbon.mesh) Destroy(ribbon.mesh);
        }
    }
}
