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
        internal static bool HasRuneFire => glow && glow.Burning;
        internal static void FaceRuneGlow(Camera camera)
        {
            var body = Hero.I ? Hero.I.body : null;
            if (body && body.StaffAnchor && body.Held && body.Held.TryGetComponent<RuneBladeGlow>(out var staff))
                staff.Draw(camera);
            else if (glow) glow.Draw(camera);
        }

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
            // Setups (B1, 18 Dec): a Domain setup's ink wins over the weapon's Domain and the runes for the swing trail and
            // the slash; the runes keep the blade glow. The plain start keeps today's colours.
            var setup = SetupFx.Active;
            bool setupInk = SetupFx.InkFor(setup, out var ink);
            if (setupInk) dc = ink.body;
            // Use the clip's measured swing direction when there is one.
            int dir = c.dir != 0 ? c.dir : c.move == "light1" ? -1 : 1;
            bool baseCleave = CurrentKnight && c.shape == HitShape.Arc && t != SwingType.Mace &&
                Battle.Build?.attack.def.id == "cleave" && Forks.Side("cleave") == ForkSide.None &&
                KnightFx.IsOwned(KnightFxFork.CleaveBase);
            if (t == SwingType.Greatsword && Hero.I && c.hero == Hero.I.transform)
            {
                var hero = Hero.I;
                bool packSlash = baseCleave || CurrentKnight && KnightFx.IsOwned(KnightFx.WeaponSlash);
                if (baseCleave)
                    hero.AtWeaponContact(_ => KnightFxFork.BaseCleave(c, dir));
                else if (packSlash)
                    hero.AtWeaponContact(_ => GMFxBlade.PlayKnightSlash(hero, c, dir, setup));

                var hilt = RuneBook.Socketed(0);
                var tip = RuneBook.Socketed(1);
                bool runeTrail = false;
                if (setupInk)
                {
                    // The setup's ribbon follows the blade with or without runes (a Blood rune's burning blade has none).
                    f = Finish.Ancient;
                    runeTrail = glow && glow.StartTrail(ink);
                }
                else if (RuneWeaponRig.BloodCount(hilt, tip) == 0 && (hilt != null || tip != null))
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
            if (baseCleave)
            {
                KnightFxFork.BaseCleave(c, dir);
                return true;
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
                    // Seat the flash on the near side of the ribs so it is visible at contact. A Domain setup plays it
                    // in its own ink from its own pool (B1).
                    Vector3 direction = h.dir.sqrMagnitude > .001f ? h.dir : Vector3.forward;
                    SetupFx.HitInk(SetupFx.Active, out var variant, out var inked);
                    FxPool.PlayOwnedKnight(KnightFx.WeaponHit, h.at - direction * .22f,
                        Quaternion.LookRotation(-direction), Vector3.one * .36f, .20f, inked, variant);
                }
                return true;
            }
            GMFxSwing.Hit(t, FinishOf(h.rarity), SetupFx.HitHue(SetupFx.Active), h.at - Vector3.up * 1.05f, h.dir, h.crit);
            return true;
        }
    }

    // The Blood rune rig follows the fitted weapon, and the owned Pyre embers follow the chest.
    [DefaultExecutionOrder(440)]
    internal sealed class NamedEnrageBurn : MonoBehaviour
    {
        Enemy foe;
        int serial;
        Transform chest, weapon;
        GameObject embers;
        RuneBladeGlow.Blade blade;
        FxPool.RuneLease sheath;
        RuneWeaponRig rig;

        internal void Begin(Enemy foe)
        {
            this.foe = foe;
            serial = foe.serial;
            var animator = foe.anim ? foe.anim.GetComponent<Animator>() : null;
            if (animator && animator.isHuman)
                chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            var assets = VariantAssets.I;
            if (assets && assets.pyreEmbersFx)
            {
                embers = UnityEngine.Object.Instantiate(assets.pyreEmbersFx, foe.transform);
                embers.name = "Named enrage embers";
                embers.transform.localScale *= .38f;
                embers.transform.SetPositionAndRotation(ChestPosition, Quaternion.identity);
            }

            weapon = foe.WeaponT;
            if (!weapon) return;
            var hand = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : foe.strikeHand;
            if (!RuneBladeGlow.Blade.Measure(weapon.gameObject, hand ? hand.position : weapon.position, out blade)) return;
            sheath = FxPool.HoldRedesignedWeapon();
            if (sheath.Object) rig = sheath.Object.GetComponent<RuneWeaponRig>();
        }

        Vector3 ChestPosition => chest ? chest.position : Vector3.Lerp(foe.Pos, foe.MarkerPoint, .55f);

        void LateUpdate()
        {
            if (!foe || !foe.Alive || foe.serial != serial) { Stop(); return; }
            if (embers) embers.transform.SetPositionAndRotation(ChestPosition, Quaternion.identity);
            if (!weapon || !rig || !sheath.Object) return;
            var camera = GM.I && GM.I.cam ? GM.I.cam : Camera.main;
            var start = weapon.TransformPoint(Vector3.Lerp(blade.pommel, blade.point, .30f));
            var end = weapon.TransformPoint(blade.point);
            var face = camera ? (camera.transform.position - (start + end) * .5f).normalized : foe.transform.forward;
            float width = Mathf.Clamp(blade.width * weapon.TransformVector(Vector3.one).magnitude / Mathf.Sqrt(3f), .08f, .32f);
            rig.Draw(start, end, width, face, Vector3.up, weapon.gameObject.layer, Domain.Blood, null,
                false, false, false, 0f, 1f, RuneBladeGlow.Change.Preview, -1f, false);
        }

        internal void Stop()
        {
            enabled = false;
            Destroy(this);
        }

        void OnDisable()
        {
            sheath.Stop();
            if (!embers) return;
            embers.SetActive(false);
            Destroy(embers);
            embers = null;
        }
    }

    // VFX redesign (2026-12-09)
    [DefaultExecutionOrder(440)]
    sealed class RuneBladeGlow : MonoBehaviour
    {
        internal enum Change { Preview, SeatHilt, SeatTip, RemoveHilt, RemoveTip }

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

            internal static Blade FromStaffSockets(Transform staff, Transform shaft, Transform head) =>
                new(staff.InverseTransformPoint(shaft.position), staff.InverseTransformPoint(head.position),
                    Vector3.forward, staff.InverseTransformVector(Vector3.up * .065f).magnitude);
        }

        readonly MaterialPropertyBlock properties = new();
        FxPool.RuneLease sheath;
        RuneWeaponRig rig;
        GameObject weapon;
        Blade blade;
        bool measured, manual, staffModel, heldStaff, portraitStaff;
        DomainRune lastHilt, lastTip, displayHilt, displayTip;
        float draughtGlow, changedAt, seconds, flashAt = -1f;
        bool pendingPairFlash, burstShed;
        Change change;
        Camera portraitCamera;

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
            /// How far the ribbon reaches past the blade band (30% of the blade to the tip), as a share of the band:
            /// toward the hilt and past the tip. 0 for the runes; a setup's ink may widen it (B1).
            internal float reachIn, reachOut;
        }

        readonly Sample[] history = new Sample[48];
        readonly List<Ribbon> ribbons = new();
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<Color> colors = new();
        readonly List<int> triangles = new();
        int historyNext, historyCount;
        Material ribbonMaterial;

        internal bool Visible => sheath.Object && rig;
        internal bool Burning => Visible && RuneWeaponRig.BloodCount(displayHilt, displayTip) > 0;
        internal static bool BattleActive =>
            GameState.Flow is (FlowState.Battle or FlowState.LevelUp or FlowState.Paused) &&
            (!Battle.I || !Battle.I.over) && Hero.I && !Hero.I.Dead;

        internal void SetPreviewBlade(GameObject model, Blade shape)
        {
            manual = true;
            heldStaff = portraitStaff = staffModel = false;
            Bind(model, shape);
        }

        internal void SetPreviewStaff(GameObject model, Transform shaft, Transform head)
        {
            SetPreviewBlade(model, Blade.FromStaffSockets(model.transform, shaft, head));
            staffModel = true;
        }

        internal void SetHeldStaff(GameObject model, Transform shaft, Transform head, DomainRune shaftRune,
            DomainRune headRune, bool portrait)
        {
            SetPreviewStaff(model, shaft, head);
            heldStaff = true;
            portraitStaff = portrait;
            if (portrait) SetRunes(shaftRune, headRune, Change.Preview, 0);
            else FollowRunes(shaftRune, headRune);
        }

        void Bind(GameObject model, Blade shape)
        {
            if (weapon != model) Hide();
            weapon = model;
            blade = shape;
            measured = true;
        }

        internal void SetRunes(DomainRune hilt, DomainRune tip, Change effect, float duration)
        {
            if (hilt == lastHilt && tip == lastTip && change == effect && seconds == duration) return;
            displayHilt = effect == Change.RemoveHilt ? lastHilt : hilt;
            displayTip = effect == Change.RemoveTip ? lastTip : tip;
            lastHilt = hilt;
            lastTip = tip;
            change = effect;
            changedAt = Time.unscaledTime;
            seconds = duration;
            pendingPairFlash = hilt != null && tip != null && effect is (Change.SeatHilt or Change.SeatTip);
            flashAt = -1f;
            burstShed = false;
        }

        void FollowRunes(DomainRune hilt, DomainRune tip)
        {
            if (hilt == lastHilt && tip == lastTip) return;
            bool pair = hilt != null && tip != null && (lastHilt == null || lastTip == null);
            SetRunes(hilt, tip, pair ? lastHilt == null ? Change.SeatHilt : Change.SeatTip : Change.Preview,
                pair ? .24f : 0f);
        }

        internal void SetDraught(float strength) => draughtGlow = strength;

        void LateUpdate()
        {
            if (heldStaff)
            {
                if (portraitStaff)
                {
                    if (!portraitCamera) portraitCamera = GetComponentInParent<HeroPreview>()?.cam;
                    Draw(portraitCamera);
                }
                else if (BattleActive || GameState.Flow == FlowState.ConquestMap)
                    Draw(GM.I ? (GameState.Flow == FlowState.ConquestMap ? GM.I.RuneMapCamera : GM.I.cam) : Camera.main);
                else Hide();
                return;
            }
            if (manual) return;
            var hero = Hero.I;
            bool map = GameState.Flow == FlowState.ConquestMap;
            bool fighting = BattleActive;
            float draught = map ? 0f : RuneHooks.BlackDraughtGlow(hero);
            var body = map && GM.I ? GM.I.RuneMapBody : (fighting || draught > 0f) && hero ? hero.body : null;
            var model = body ? body.Held : null;
            bool bladeModel = model && body.WeaponOf != "staff";
            bool runeBlade = bladeModel && (map ? body.WeaponOf == "sword_G" : fighting && Weapons.Current == WeaponType.Greatsword);
            draughtGlow = bladeModel ? draught : 0f;
            if (weapon != model)
            {
                Hide();
                weapon = model;
                measured = bladeModel && Blade.Measure(model, body.rightHand ? body.rightHand.position : model.transform.position, out blade);
                historyCount = historyNext = 0;
                SetRunes(null, null, Change.Preview, 0f);
            }
            if (measured && (runeBlade || draughtGlow > 0f))
            {
                FollowRunes(runeBlade ? RuneBook.Socketed(0) : null, runeBlade ? RuneBook.Socketed(1) : null);
                Draw(GM.I ? map ? GM.I.RuneMapCamera : GM.I.cam : Camera.main);
                if (GameState.Flow == FlowState.Battle)
                {
                    history[historyNext] = new Sample { time = Time.time, hilt = BladeStart, tip = BladeTip };
                    historyNext = (historyNext + 1) % history.Length;
                    historyCount = Mathf.Min(historyCount + 1, history.Length);
                }
            }
            else Hide();
            foreach (var ribbon in ribbons) if (ribbon.renderer.enabled) DrawRibbon(ribbon);
        }

        Vector3 BladeStart => weapon.transform.TransformPoint(staffModel ? blade.pommel : Vector3.Lerp(blade.pommel, blade.point, .30f));
        Vector3 BladeTip => weapon.transform.TransformPoint(blade.point);

        internal void Draw(Camera camera, float? previewFaceZ = null)
        {
            if (!weapon || !measured || !isActiveAndEnabled) { Hide(); return; }
            float now = Time.unscaledTime;
            float progress = seconds <= 0f ? 1f : Mathf.Clamp01((now - changedAt) / seconds);
            if (progress >= 1f)
            {
                displayHilt = lastHilt;
                displayTip = lastTip;
                if (pendingPairFlash)
                {
                    pendingPairFlash = false;
                    flashAt = now;
                    burstShed = true;
                }
            }
            Domain? first = displayHilt?.Domain, second = displayTip?.Domain;
            if (!RuneWeaponRig.Supports(first)) first = null;
            if (!RuneWeaponRig.Supports(second)) second = null;
            if (first == null && second == null)
            {
                if (draughtGlow <= 0f) { Hide(); return; }
                first = Domain.Hex;
            }
            if (!sheath.Object)
            {
                sheath = FxPool.HoldRedesignedWeapon();
                if (!sheath.Object) return;
                rig = sheath.Object.GetComponent<RuneWeaponRig>();
            }

            var a = first == Domain.Frost && second == Domain.Frost && !staffModel
                ? weapon.transform.TransformPoint(Vector3.Lerp(blade.pommel, blade.point, .15f)) : BladeStart;
            var b = BladeTip;
            bool picture = previewFaceZ.HasValue;
            if (previewFaceZ is float z) a.z = b.z = z;
            var facing = camera ? camera.orthographic ? -camera.transform.forward :
                (camera.transform.position - (a + b) * .5f).normalized : Vector3.up;
            float width = staffModel ? .065f : Mathf.Clamp(blade.width *
                weapon.transform.TransformVector(Vector3.one).magnitude / Mathf.Sqrt(3f), .08f, .32f);
            float flash = flashAt >= 0f && now < flashAt + .35f ? (now - flashAt) / .35f : -1f;
            rig.Draw(a, b, width, facing, picture && camera ? camera.transform.up : Vector3.up, weapon.layer,
                first, second, staffModel, !heldStaff && manual || portraitStaff, picture, draughtGlow, progress, change, flash, burstShed);
            burstShed = false;
        }

        void Hide()
        {
            sheath.Stop();
            sheath = default;
            rig = null;
        }

        void OnDisable()
        {
            Hide();
            foreach (var ribbon in ribbons) if (ribbon.renderer) ribbon.renderer.enabled = false;
        }

        internal bool StartTrail(DomainRune inner, DomainRune outer)
        {
            var core = GMFxWeaponHook.RuneTint(inner.Domain).linear;
            var edge = GMFxWeaponHook.RuneTint(outer.Domain).linear;
            // In the existing swing shader _ColorCore is the leading outer rim.
            return StartTrail(Color.Lerp(edge, Color.white, .20f), core, core * .55f, .8f, 0f, 0f);
        }

        /// Setups (B1): the swing ribbon in a Domain setup's ink, drawn with or without runes. Frost's is wider (it
        /// reaches down the blade and a little past the tip) and softer.
        internal bool StartTrail(SetupFx.Ink ink)
        {
            var edge = ink.edge.linear;
            edge.a = .55f;   // as the rune ribbon's trailing edge
            return StartTrail(ink.rim.linear, ink.body.linear, edge, ink.alpha, ink.inner, ink.outer);
        }

        bool StartTrail(Color rim, Color body, Color edge, float alpha, float reachIn, float reachOut)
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
            properties.Clear();
            properties.SetColor("_ColorCore", rim);
            properties.SetColor("_ColorMid", body);
            properties.SetColor("_ColorEdge", edge);
            properties.SetFloat("_Alpha", alpha);
            properties.SetFloat("_ArcDeg", 360);
            properties.SetFloat("_Dir", 1);
            ribbon.renderer.SetPropertyBlock(properties);
            ribbon.at = Time.time;
            ribbon.reachIn = reachIn;
            ribbon.reachOut = reachOut;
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
                vertices.Add(Vector3.LerpUnclamped(sample.hilt, sample.tip, -ribbon.reachIn));
                vertices.Add(Vector3.LerpUnclamped(sample.hilt, sample.tip, 1f + ribbon.reachOut));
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
