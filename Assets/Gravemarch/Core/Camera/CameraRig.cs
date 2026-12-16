using UnityEngine;

/// Third-person action camera: free orbit behind the hero, soft lock-on framing (hero + target),
/// collision, trauma shake, FOV kick and short zoom punches. Also does slow title/end orbits with blends.
/// Kept from the earlier prototype; adapted to Gravemarch Core 2026-11-17 (crowd count via CountEnemiesNear).
[DefaultExecutionOrder(100)] // Apply contact effects queued by Hero.LateUpdate before rendering.
public class CameraRig : MonoBehaviour
{
    public enum Mode { Follow, Orbit }

    public Transform target;            // the hero
    public Camera cam;
    public float distance = 5.2f;
    public float pivotHeight = 1.55f;
    public float shoulder = 0.35f;      // pivot shifted right of the hero
    public float minPitch = -25f, maxPitch = 60f;
    public static bool InvertY;
    public static bool ReduceMotion;    // accessibility: no shake, kicks or zoom punches
    /// Gravemarch Core sets this: number of living enemies within a radius of a point (drives the crowd pull-back).
    public static System.Func<Vector3, float, int> CountEnemiesNear;
    public static float ShakeScale = 1f;
    public static float Sensitivity = 1f;

    public Mode mode = Mode.Follow;
    public float yaw, pitch = 14f;
    public Transform lockTarget;        // set by combat when locked on
    float curDist;
    Vector3 pivot, pivotVel;
    float trauma, fovKick, fovKickVel, zoom, zoomVel;
    float baseFov = 55f;

    public Vector3 orbitCenter;
    public float orbitRadius = 14f, orbitHeight = 5f, orbitSpeed = 4f, orbitAngle, orbitLookHeight = 2f, orbitLookSide = 0f;

    Vector3 blendFromPos; Quaternion blendFromRot; float blendT = 1f, blendDur = 1f;

    public static CameraRig I { get; private set; }

    // round 9 (owner: "high camera default ... option to zoom in if they want to play 3rd person"):
    // zoom 1 = the high, fixed war-table camera (pitch 50, FOV 40, 16 m easing to 22 m in big crowds, 13.5 m in a lord duel),
    // zoom 0 = the third-person rig. The wheel moves between them smoothly; the level is remembered (PlayerPrefs).
    public float zoomTarget = 1f; float zoomSmooth = 1f;
    public float highPitch = 50f, highFov = 40f, highDistMin = 16f, highDistMax = 22f, duelDist = 13.5f, duelPitch = 44f;
    public float highYaw;
    public static bool Duel;
    public static readonly bool OldDuelCam = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-oldduelcam") >= 0;
    public static Transform DuelFoe;      // round 9c: the lord, so the duel frame holds both
    float highD = 16f, highCrowd, curFov = 60f; Vector3 highFocus, highFocusVel;
    const string ZoomPref = "gm_cam_zoom";

    /// Camera C (low chase) was chosen by the owner (7 Dec). The test cameras are removed.
    public static int Style => 2;
    const string FarZoomPref = "gm_cam_style_far";
    float far, farTarget;
    // C steadiness (4 Dec, owner: "too jiggly when fully zoomed out and you move the camera"): the 2.5 m look-ahead is
    // added after the smoothing and turns with the camera at once (before, the smoothed look point lagged the turn, so
    // the hero slid and snapped back), and C's turn itself is eased over ~0.07 s so mouse twitches don't shake the far view
    // 4 Dec, second pass: the first fix eased the turn with a one-step lag (LerpAngle, 0.07 s). A lag of that kind still
    // starts and stops the turn's speed in a single frame, and at C's 12 m orbit radius one frame of a mouse (or the
    // bot's 240 deg/s) turn starting is a 0.2 m kink in the camera's path; measured: camera jerk 99th 0.28 m. A
    // critically damped turn (SmoothDampAngle) ramps the turn's speed in and out instead. The hero stays centred,
    // since the camera still orbits the hero's own look point. -camcyaw T sets the time (-1 = the first fix's ease).
    // 4 Dec, owner played it: "camera C but with the snappy from camera A. camera C feels slow to move". So C turns
    // with the mouse at once, like A (no turn ease); the tighter look point stays. -camcyaw 0.2 brings back the ease.
    static readonly float CYawTime = ArgFloat("-camcyaw", 0f);
    // C only: the look point follows the hero a little tighter (0.12 s elsewhere) so the hero stays centred while the
    // turn is eased; -camcfocus T for tests
    static readonly float CFocusTime = ArgFloat("-camcfocus", 0.09f);
    static float ArgFloat(string name, float fallback)
    {
        var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
    }
    Vector3 highLead; float cYaw, cYawVel;
    float StylePitch => Style == 2 ? 37.5f : highPitch;
    float StyleFov => Style == 2 ? 58f : highFov;
    float StyleMin => Style == 1 ? 16f : Style == 2 ? 14f : highDistMin;
    float StyleMax => Style == 1 ? 28f : Style == 2 ? 18f : highDistMax;
    public bool IsHigh => zoomSmooth > 0.5f;
    /// Round 23 (owner: when fully zoomed out the mouse turns the camera the same way as in third person): the mouse turns
    /// the camera at every zoom and the cursor is locked, so aiming works as in third person. `-oldmouse` keeps round 22
    /// (from half zoom up the cursor aimed and the camera held its heading). GM (cursor lock) and Hero (aim) read this.
    public static readonly bool OldMouse = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-oldmouse") >= 0 || OldBlend;
    public bool CursorAims => OldMouse && IsHigh;
    public static readonly bool R23Tilt = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-r23tilt") >= 0;
    public float LastPitch { get; private set; }
    /// Clip capture and tests: set the zoom without touching the saved preference.
    public void SetZoom(float z, bool instant) { zoomTarget = Mathf.Clamp01(z); if (instant) zoomSmooth = zoomTarget; }
    public float Zoom01 => zoomSmooth;

    /// Round 21: -oldcam keeps the round-9 camera (two poses blended) for before / after tests.
    public static readonly bool OldBlend = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-oldcam") >= 0;

    /// Round 31 (owner note 9: "if i tilt the camera way up, i can see under the ground"). The tilt went to -25 degrees
    /// (looking up): third person sits 5.2-6.9 m behind a 1.55 m pivot, so at -25 the lens was 0.65-1.4 m below the hero's
    /// feet; and no battlefield or the map has a TerrainCollider (their ground is a mesh collider with no renderer, or a
    /// floor), so the collision ray never counted the ground. Now: the tilt stops at -10 (the lens stays about 0.4-0.65 m up
    /// on flat ground) and the camera is kept at least GroundClear above the ground under it (KeepAboveGround), on every
    /// field. -oldtilt keeps round 30 for the before / after test.
    public static readonly bool OldTilt = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-oldtilt") >= 0;
    public const float R31MinPitch = -10f, GroundClear = 0.5f;

    void Awake()
    {
        I = this;
        if (!OldTilt) minPitch = Mathf.Max(minPitch, R31MinPitch);
        zoomTarget = zoomSmooth = PlayerPrefs.GetFloat(ZoomPref, 1f);
        foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-thirdperson") zoomTarget = zoomSmooth = 0f;
        farTarget = far = PlayerPrefs.GetFloat(FarZoomPref, 0.5f);
        Probe.Init(this);
    }

    /// The ground point under the mouse cursor (or under the screen centre when the cursor is locked).
    public bool CursorGround(out Vector3 p)
    {
        p = default;
        if (!cam || !target) return false;
        var ray = cam.ScreenPointToRay(GameInput.Pointer);
        if (Physics.Raycast(ray, out var hit, 400f, 1 << 0, QueryTriggerInteraction.Ignore)) { p = hit.point; return true; }
        var plane = new Plane(Vector3.up, target.position);
        if (plane.Raycast(ray, out float d)) { p = ray.GetPoint(d); return true; }
        return false;
    }

    void UpdateZoom(float dt)
    {
        int s = GameInput.ZoomSteps;
        if (s != 0)
        {
            if (Style == 0) zoomTarget = Mathf.Clamp01(zoomTarget - s * 0.12f);
            else
            {
                // A and C: past the third-person blend the wheel keeps going and moves the war-table distance
                // (zooming out: first reach the war table, then push farther; zooming in: first come closer, then blend)
                for (int i = 0; i < Mathf.Abs(s); i++)
                {
                    bool outward = s < 0;
                    if (outward) { if (zoomTarget < 1f) zoomTarget = Mathf.Clamp01(zoomTarget + 0.12f); else farTarget = Mathf.Clamp01(farTarget + 0.125f); }
                    else { if (farTarget > 0f) farTarget = Mathf.Clamp01(farTarget - 0.125f); else zoomTarget = Mathf.Clamp01(zoomTarget - 0.12f); }
                }
                PlayerPrefs.SetFloat(FarZoomPref, farTarget);
            }
            PlayerPrefs.SetFloat(ZoomPref, zoomTarget);
        }
        far = Mathf.Lerp(far, farTarget, 1 - Mathf.Exp(-Mathf.Max(dt, 0.001f) * 6f));
        zoomSmooth = Mathf.Lerp(zoomSmooth, zoomTarget, 1 - Mathf.Exp(-Mathf.Max(dt, 0.001f) * 6f));
        if (Mathf.Abs(zoomSmooth - zoomTarget) < 0.002f) zoomSmooth = zoomTarget;
    }

    void HighPose(float dt, out Vector3 pos, out Quaternion rot)
    {
        int n = CountEnemiesNear != null ? CountEnemiesNear(target.position, 14f) : 0;
        highCrowd = Mathf.MoveTowards(highCrowd, Mathf.InverseLerp(12f, 60f, n), Mathf.Max(dt, 0.001f) / 2.5f);
        bool duelFrame = Duel && OldDuelCam;   // round 25: the duel no longer has its own framing (see below)
        float wantD = duelFrame ? duelDist
            : Style != 0 ? (Duel ? Mathf.Max(Mathf.Lerp(StyleMin, StyleMax, far), Mathf.Lerp(StyleMin, StyleMax, 0.75f)) : Mathf.Lerp(StyleMin, StyleMax, far))
            : Duel ? highDistMax : Mathf.Lerp(highDistMin, highDistMax, highCrowd);
        highD = Mathf.Lerp(highD, wantD, 1 - Mathf.Exp(-Mathf.Max(dt, 0.001f) * 1.2f));
        float p = Mathf.Lerp(StylePitch, duelPitch, duelFrame ? 1f : 0f);
        rot = Quaternion.Euler(p, highYaw, 0);
        Vector3 fwd = Quaternion.Euler(0, highYaw, 0) * Vector3.forward;
        // the hero sits a little above the screen centre: more room ahead of him than behind is not wanted here,
        // the horde comes from every side; the look point is 1.2 m toward the camera
        highLead = Style == 2 && !(Duel && OldDuelCam) ? fwd * 2.5f : Vector3.zero;
        Vector3 want = target.position + Vector3.up * 1.0f + (Style == 2 ? Vector3.zero : fwd * -1.2f);
        if (Duel)
        {
            // round 9c: the boss bar sits top centre and the HUD along the bottom: the hero in the lower middle (the look
            // point 2 m ahead of him), drawn a little toward the lord so both stay in frame
            // round 25 (owner: "during lord battle in that arena.. the camera is not free, looks like something keeps it
            // from moving free"): the mouse's turn was never blocked (measured: 100% of it arrives), but the duel framing
            // moved the camera on its own: the look point followed the lord every frame (up to 3 m) and the view was
            // closer and lower (13.5 m, 44 deg), so the picture kept sliding toward him while the player turned. Now the
            // duel camera is the normal one (the hero is the pivot, 50 deg), at the far end of the war-table distance
            // (22 m) so the duel ring fits; the lord's edge arrow covers him off screen. -oldduelcam keeps round 24.
            if (OldDuelCam)
            {
                want = target.position + Vector3.up * 1.0f + fwd * 2.0f;
                if (DuelFoe) { Vector3 f = DuelFoe.position - target.position; f.y = 0; want += Vector3.ClampMagnitude(f * 0.3f, 3f); }
            }
        }
        if (dt > 0) highFocus = Vector3.SmoothDamp(highFocus, want, ref highFocusVel, Style == 2 ? CFocusTime : 0.12f, Mathf.Infinity, dt);
        if ((highFocus - want).sqrMagnitude > 400f || highFocus == Vector3.zero) highFocus = want;   // was 5 m: the duel step glides now
        pos = highFocus + highLead - rot * Vector3.forward * highD;
    }
    void OnDestroy() { if (I == this) I = null; }

    void Start()
    {
        if (!cam) cam = GetComponentInChildren<Camera>();
        if (!cam) cam = GetComponent<Camera>();
        baseFov = cam.fieldOfView;
        if (target) SnapBehindTarget();
        curDist = distance;
    }

    internal enum ImpactWeight { Light, Medium, Heavy }

    // Impact tuning: peak screen displacement at 1080p and recovery in real seconds.
    internal static class ImpactTuning
    {
        internal readonly struct ShakeSize
        {
            internal readonly float Pixels, Seconds, Trauma, Noise;
            internal ShakeSize(float pixels, float seconds, float trauma, float noise)
            {
                Pixels = pixels;
                Seconds = seconds;
                Trauma = trauma;
                Noise = noise;
            }
        }
        internal static readonly ShakeSize Light = new(4f, .15f, .12f, .06f);
        internal static readonly ShakeSize Medium = new(10f, .25f, .30f, .125f);
        internal static readonly ShakeSize Heavy = new(24f, .40f, .60f, .16f);
        internal static ShakeSize Size(int level) => level == 3 ? Heavy : level == 2 ? Medium : Light;

        internal const float HeavyWindow = 1.5f, MediumWindow = .5f, LightWindow = .5f, HurtWindow = .6f;
        internal const float SkillTraumaLimit = .6f, HitStopWindow = .3f, MaxHitStop = .10f;

        internal readonly struct Skill
        {
            internal readonly ImpactWeight Weight;
            internal readonly float Strength, Hold, Punch, FovKick;
            internal readonly bool Slam;
            internal readonly int LevelOverride;

            internal Skill(ImpactWeight weight, float strength = 0f, float hold = 0f,
                float punch = 0f, bool slam = false, int levelOverride = 0, float fovKick = 0f)
            {
                Weight = weight;
                Strength = strength;
                Hold = hold;
                Punch = punch;
                Slam = slam;
                LevelOverride = levelOverride;
                FovKick = fovKick;
            }

            internal int Level => LevelOverride != 0 ? LevelOverride : Weight == ImpactWeight.Heavy ? 3 :
                Weight == ImpactWeight.Medium ? 2 : 0;
        }

        // Section A4. Variant levels and strengths are selected at the corresponding contact.
        internal static Skill For(string id) => id switch
        {
            // Knight
            "gravequake"    => new(ImpactWeight.Heavy,  1f,  .09f,  .4f, slam: true),
            "bonebreaker"   => new(ImpactWeight.Medium, .8f, .07f),
            "rimesweep"     => new(ImpactWeight.Light,       hold: .035f),
            "shatterblow"   => new(ImpactWeight.Medium, .9f, .10f, .4f),
            "rimestomp"     => new(ImpactWeight.Heavy, .85f, .06f,  .3f, slam: true, levelOverride: 2),
            "markingthrust" => new(ImpactWeight.Light,       hold: .05f),
            "headsmansleap" => new(ImpactWeight.Heavy,  .8f, .08f,  .5f, slam: true),
            "doomingblow"   => new(ImpactWeight.Medium, .6f, .09f),
            "rendingflurry" => new(ImpactWeight.Light,       hold: .04f),
            "warcry"        => new(ImpactWeight.Medium, .7f, fovKick: 2f),
            "harvest"       => new(ImpactWeight.Light,       hold: .03f),
            "bulwark"       => new(ImpactWeight.Medium, .7f),
            "aegis"         => new(ImpactWeight.Medium, .6f),
            "gravecircle"   => new(ImpactWeight.Light),
            // Sorcerer
            "bolt"         => new(ImpactWeight.Light, .55f, punch: .2f),
            "hoarfrost"    => new(ImpactWeight.Light),
            "glacierheart"  => new(ImpactWeight.Medium, .8f, .05f),
            "witchmark"    => new(ImpactWeight.Light),
            "witchfall"     => new(ImpactWeight.Heavy,  .8f, .08f, .4f, slam: true),
            "redtide"       => new(ImpactWeight.Heavy,  .8f, .07f, .4f, slam: true),
            "bloodstones"  => new(ImpactWeight.Light),
            "spikes"       => new(ImpactWeight.Light),
            "charnelskull" => new(ImpactWeight.Light, hold: .03f),
            "lance"        => new(ImpactWeight.Light),
            "glyph"        => new(ImpactWeight.Medium, .5f),
            "bloodray"     => new(ImpactWeight.Light),
            "shards"       => new(ImpactWeight.Light),
            _ => default
        };
    }

    Vector3 unshaken;
    Vector2 shakeKick;
    float shakeNoise, shakeDrain;
    readonly float[] nextSkillShake = new float[4];
    float nextHurtShake;
    static readonly bool LogShakes = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") >= 0;

    public void AddTrauma(float amount) => ApplyShake(3, transform.position, amount / ImpactTuning.Heavy.Trauma,
        Vector2.zero, allowStack: false, "Camera trauma", nameof(AddTrauma));

    public static void Shake(int level, Vector3 source, float range = 999f, float amount = 1f,
        [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
    {
        var rig = I;
        if (!rig || !rig.InShakeRange(source, range)) return;
        // Horde's existing Lord and Regent attack callers share this world-shake entry point.
        bool boss = caller == "LordStrike" || caller == "Strike" && IsRegentStrike(source);
        string skill = caller == "SigilResolve" ? "Lord's Sigil" : caller;
        rig.ApplyShake(level, source, amount, rig.SourceDirection(source),
            boss || caller == "SigilResolve", skill, caller);
    }

    static bool IsRegentStrike(Vector3 source)
    {
        var battle = Gravemarch.Core.Battle.I;
        var regent = battle ? battle.Regent : null;
        return regent && (source == regent.Pos || source == regent.slamAt);
    }

    internal static void ShakeSkill(string id, string name, Vector3 source, Vector3 direction = default,
        int? level = null, float? amount = null, bool punch = true,
        [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
    {
        var rig = I;
        if (!rig || !rig.InShakeRange(source, 40f)) return;
        var impact = ImpactTuning.For(id);
        int requested = level ?? impact.Level;
        if (requested == 0) return;
        int played = rig.BudgetedShake(requested, source, amount ?? impact.Strength,
            rig.ImpactDirection(source, direction, impact.Slam), name, caller);
        if (played == requested && punch && impact.Punch > 0 && (impact.Weight == ImpactWeight.Heavy || requested == 3))
            rig.Punch(impact.Punch);
        if (played > 0 && impact.FovKick > 0) rig.Kick(impact.FovKick);
    }

    internal static void ShakeAttack(int level, Vector3 source, float amount, Vector3 direction, bool slam = false,
        string skill = "Weapon Attack", float range = 20f,
        [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
    {
        var rig = I;
        if (!rig || !rig.InShakeRange(source, range)) return;
        rig.BudgetedShake(level, source, amount, rig.ImpactDirection(source, direction, slam), skill, caller);
    }

    internal static void ShakeHurt(Vector3 source,
        [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
    {
        var rig = I;
        if (!rig || !rig.InShakeRange(source, 30f) || Time.unscaledTime < rig.nextHurtShake) return;
        if (rig.ApplyShake(1, source, 1f, rig.SourceDirection(source), false, "Hero hit", caller))
            rig.nextHurtShake = Time.unscaledTime + ImpactTuning.HurtWindow;
    }

    int BudgetedShake(int level, Vector3 source, float strength, Vector2 direction, string skill, string caller)
    {
        float now = Time.unscaledTime;
        // An impact can fall back one level. A busy fallback window drops it.
        if (now < nextSkillShake[level])
        {
            level--;
            strength *= .5f;
        }
        if (level == 0 || now < nextSkillShake[level] ||
            !ApplyShake(level, source, strength, direction, false, skill, caller)) return 0;
        nextSkillShake[level] = now + (level == 3 ? ImpactTuning.HeavyWindow :
            level == 2 ? ImpactTuning.MediumWindow : ImpactTuning.LightWindow);
        return level;
    }

    bool InShakeRange(Vector3 source, float range) =>
        !ReduceMotion && ShakeScale > 0f && (!target || (source - target.position).sqrMagnitude <= range * range);

    Vector2 SourceDirection(Vector3 source)
    {
        Vector3 away = transform.position - source;
        away.y = 0;
        Vector2 direction = ProjectShake(away);
        return direction.sqrMagnitude > .0001f ? direction.normalized : Vector2.up;
    }

    Vector2 ImpactDirection(Vector3 source, Vector3 blow, bool slam)
    {
        // Moving the camera up moves the image down. A directed hit moves the image along the blow.
        if (slam) return Vector2.up;
        Vector2 direction = ProjectShake(-blow);
        return direction.sqrMagnitude > .0001f ? direction.normalized : SourceDirection(source);
    }

    Vector2 ProjectShake(Vector3 direction) =>
        new(Vector3.Dot(direction, transform.right), Vector3.Dot(direction, transform.up));

    bool ApplyShake(int level, Vector3 source, float strength, Vector2 direction, bool allowStack, string skill, string caller)
    {
        if (ReduceMotion || ShakeScale <= 0f || level <= 0 || strength <= 0f) return false;
        level = Mathf.Min(level, 3);
        var size = ImpactTuning.Size(level);
        float added = Mathf.Min(size.Trauma * strength, (allowStack ? 1f : ImpactTuning.SkillTraumaLimit) - trauma);
        if (added <= 0f) return false;
        float pixels = size.Pixels * added / size.Trauma;
        float noisePixels = pixels * size.Noise;
        shakeKick += direction * (pixels - noisePixels);
        shakeNoise += noisePixels;
        float remaining = shakeDrain > 0f ? trauma / shakeDrain : 0f;
        trauma += added;
        shakeDrain = trauma / Mathf.Max(size.Seconds, remaining);
        if (LogShakes)
            Debug.Log(System.FormattableString.Invariant($"[Shake] level={level} at=({source.x:0.00},{source.z:0.00}) t={Time.time:0.000} src={caller} skill={skill}"));
        return true;
    }

    public void Kick(float fov) { if (!ReduceMotion) fovKick += fov; }
    public void Punch(float metres)
    {
        if (ReduceMotion || zoom < -metres) return;
        zoom = -metres;
        zoomVel = 0f;
    }

    public void SetMode(Mode m, float blend)
    {
        blendFromPos = transform.position; blendFromRot = transform.rotation;
        blendT = blend <= 0 ? 1 : 0; blendDur = Mathf.Max(0.01f, blend);
        mode = m;
        if (m == Mode.Follow && target) pivot = target.position + Vector3.up * pivotHeight;
    }

    public void SnapBehindTarget()
    {
        if (!target) return;
        yaw = target.eulerAngles.y; pitch = 14f;
        highYaw = cYaw = yaw; cYawVel = 0f; highFocus = Vector3.zero;
        pivot = target.position + Vector3.up * pivotHeight;
        pivotVel = Vector3.zero;
        curDist = distance; camFrac = 1f;
        Probe.AfterSnap(this);
    }

    public Vector3 Forward { get { var f = transform.forward; f.y = 0; return f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized; } }
    public Vector3 Right { get { var r = transform.right; r.y = 0; return r.sqrMagnitude < 1e-4f ? Vector3.right : r.normalized; } }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        bool paused = Time.timeScale < 0.001f;
        Vector3 pos; Quaternion rot;
        float fov = baseFovTarget;
        if (mode == Mode.Follow && target)
        {
#if GM_SANDBOX
            var sandbox = Gravemarch.Core.SandboxArena.Current;
            if (sandbox && sandbox.KnightPathsInteractive)
                sandbox.FrameKnightPaths(this, out pos, out rot, out fov);
            else
#endif
            {
                if (!paused) { UpdateZoom(dt); Probe.Hold(this); }
                if (OldBlend)
                {
                    FollowPose(paused ? 0 : dt, out pos, out rot);
                    fov = baseFovTarget;
                    if (zoomSmooth > 0.001f)
                    {
                        HighPose(paused ? 0 : dt, out var hp, out var hr);
                        float k = Mathf.SmoothStep(0, 1, zoomSmooth);
                        pos = Vector3.Lerp(pos, hp, k); rot = Quaternion.Slerp(rot, hr, k);
                        fov = Mathf.Lerp(baseFovTarget, highFov, k);
                    }
                }
                else RigPose(paused ? 0 : dt, out pos, out rot, out fov);
            }
        }
        else OrbitPose(out pos, out rot);
        curFov = fov;

        if (blendT < 1f)
        {
            blendT = Mathf.Min(1, blendT + dt / blendDur);
            float k = Mathf.SmoothStep(0, 1, blendT);
            pos = Vector3.Lerp(blendFromPos, pos, k);
            rot = Quaternion.Slerp(blendFromRot, rot, k);
        }

        unshaken = pos;   // the camera test separates the rig's own motion from hit shake and kicks
        if (ReduceMotion)
        {
            trauma = shakeNoise = zoom = zoomVel = fovKick = fovKickVel = 0f;
            shakeKick = Vector2.zero;
        }
        else
        {
            if (!paused && mode == Mode.Follow && target)
                pos += rot * Vector3.back * Mathf.Max(zoom, MinCamDist - curDist);
            zoom = Mathf.SmoothDamp(zoom, 0f, ref zoomVel, .12f, Mathf.Infinity, dt);
            if (trauma > 0f)
            {
                if (!paused && ShakeScale > 0f && target)
                {
                    float depth = Vector3.Dot(target.position - pos, rot * Vector3.forward);
                    float metresPerPixel = 2f * Mathf.Max(MinCamDist, depth) *
                        Mathf.Tan(fov * .5f * Mathf.Deg2Rad) / 1080f;
                    float t = Time.unscaledTime * 26f;
                    var noise = new Vector2(Mathf.PerlinNoise(t, 0f) - .5f, Mathf.PerlinNoise(0f, t) - .5f) * 2f;
                    Vector2 offset = (shakeKick + noise * shakeNoise) * (metresPerPixel * ShakeScale);
                    pos += rot * new Vector3(offset.x, offset.y, 0f);
                }
                float nextTrauma = Mathf.Max(0f, trauma - shakeDrain * dt);
                float ratio = nextTrauma / trauma;
                shakeKick *= ratio * ratio;
                shakeNoise *= ratio * ratio;
                trauma = nextTrauma;
            }
        }
        if (mode == Mode.Follow && target && !OldTilt) pos = KeepAboveGround(pos, paused ? 0f : dt);
        transform.SetPositionAndRotation(pos, rot);

        fovKick = Mathf.SmoothDamp(fovKick, 0, ref fovKickVel, 0.18f, Mathf.Infinity, Mathf.Max(dt, 1e-5f));
        cam.fieldOfView = curFov + fovKick;
        if (mode == Mode.Follow && target && !paused) Probe.Frame(this, dt);
    }

    // ------------------------------------------------------------------ round 21: one camera across the whole zoom

    /// Round 21 (owner: "when you are in-between zooms, not 3rd person but not max up top, the camera does some weird stuff
    /// when moving left - right"). The round-9 rig computed two cameras, the third-person one and the war-table one, and
    /// blended their positions and rotations by the zoom. Between the two that went wrong three ways:
    ///  1. the third-person camera's wall collision (a 0.03 s snap in, a 26-degree lift) kept running at every zoom and
    ///     moved the blended camera by its share: brushing a prop, a wall or a slope while moving made the mid-zoom view jump;
    ///  2. the mouse turned only the third-person camera (the war-table one has a fixed heading), so turning swung the
    ///     blended camera round a point off the hero, and the hero slid across the screen;
    ///  3. crossing half zoom snapped the third-person heading to the war table's: a sudden half turn.
    /// Now there is one camera: its pitch, distance, look point and field of view are interpolated by the zoom, with one
    /// heading; the collision ray runs along the real camera line and fades out above 30% zoom (the occluders fade walls
    /// there, as they did in the war-table view). Unchanged: third person (zoom 0) and the war-table view (zoom 1).
    /// Changed: the war-table view keeps the heading you last turned to in third person (before: the battle's start heading).
    public const float CamRadius = 0.3f, MinCamDist = 1.2f;

    /// What the camera collides with (round 21): the camera-only wall boxes (CameraOccluders), the terrain, and visible
    /// geometry bigger than 9 m. Not World's invisible blockers (B_South, B_Tree_7 ...: they keep the hero in, they are not
    /// scenery; a first test pulled the mid-zoom camera to 1.4-5 m on them) and not set dressing up to 9 m, which the
    /// occluders fade instead (as they always did). Returns the nearest such hit along the ray.
    static readonly RaycastHit[] camHits = new RaycastHit[24];
    static readonly System.Collections.Generic.Dictionary<Collider, bool> solidCache = new();
    public static bool CamCast(Vector3 from, Vector3 dir, float len, out float dist, out Collider col)
    {
        dist = len; col = null;
        int n = Physics.SphereCastNonAlloc(from, CamRadius, dir, camHits, len, CameraMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = camHits[i]; var c = h.collider;
            if (!c || h.distance <= 0f || h.distance >= dist || !CamSolid(c)) continue;
            dist = h.distance; col = c;
        }
        return col != null;
    }
    static bool CamSolid(Collider c)
    {
        if (solidCache.TryGetValue(c, out var s)) return s;
        s = c.gameObject.layer == CameraOccluders.CameraWallLayer || c is TerrainCollider;
        if (!s) { var r = c.GetComponent<Renderer>(); if (r && r.enabled) { var b = r.bounds; s = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) > 9f || CameraOccluders.IsWallName(r.name); } }   // walls and gates with their own collider too
        if (solidCache.Count > 4000) solidCache.Clear();
        solidCache[c] = s; return s;
    }
    float camFrac = 1f;

    // ------------------------------------------------------------------ round 31: the camera never goes below the ground

    /// The ground's height under a point: the highest ground-like collider hit by a ray from 4 m above the point straight
    /// down (from 4 m, not from the sky, so an arch or a gibbet's beam overhead is never taken for the ground). Ground-like:
    /// a TerrainCollider, or any collider at least 12 m across both ways (the fields' ground meshes, the Keep's floors, the
    /// map's land), or one named as ground, floor, road, step, stair or dais. Never World's invisible blockers (B_*) or the
    /// camera-only wall boxes.
    static readonly RaycastHit[] groundHits = new RaycastHit[16];
    static readonly System.Collections.Generic.Dictionary<Collider, bool> groundCache = new();
    static readonly string[] groundWords = { "Ground", "Floor", "Terrain", "Road", "Step", "Stair", "Dais", "Land" };
    public static bool GroundBelow(Vector3 p, out float y)
    {
        y = float.NegativeInfinity; bool any = false;
        int n = Physics.RaycastNonAlloc(new Vector3(p.x, p.y + 4f, p.z), Vector3.down, groundHits, 400f, CameraMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = groundHits[i];
            if (!h.collider || !IsGround(h.collider) || h.point.y <= y) continue;
            y = h.point.y; any = true;
        }
        return any;
    }
    public static bool IsGround(Collider c)
    {
        if (groundCache.TryGetValue(c, out var g)) return g;
        g = c is TerrainCollider;
        if (!g && c.gameObject.layer != CameraOccluders.CameraWallLayer && !c.name.StartsWith("B_"))
        {
            var b = c.bounds;
            g = Mathf.Min(b.size.x, b.size.z) >= 12f;
            if (!g) foreach (var w in groundWords) if (c.name.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) { g = true; break; }
        }
        if (groundCache.Count > 4000) groundCache.Clear();
        groundCache[c] = g; return g;
    }
    /// Lifts the camera to at least GroundClear above the ground under it. The lift rises at once (the lens never dips into
    /// the ground for a frame) and eases back down over about 0.25 s (no snap where a step or a floor edge passes under).
    float groundLift;
    public float LastGroundClear { get; private set; } = 99f;
    Vector3 KeepAboveGround(Vector3 pos, float dt)
    {
        float want = 0f; bool has = GroundBelow(pos, out var gy);
        if (has) want = Mathf.Max(0f, gy + GroundClear - pos.y);
        if (want >= groundLift) groundLift = want;
        else if (dt > 0f) groundLift = Mathf.Lerp(groundLift, want, 1 - Mathf.Exp(-dt / 0.25f));
        pos.y += groundLift;
        LastGroundClear = has ? pos.y - gy : 99f;
        return pos;
    }

    /// Round 21 (owner: "Yes, Q/E turns it"): from half zoom up (where the mouse aims and cannot turn the camera), Q and E
    /// turn the camera round the hero: held, 90 degrees a second, easing in and out over about 0.2 s; a tap turns at least
    /// 15 degrees. The heading stays when zooming (one heading for the whole rig). Aiming follows: the cursor's ground
    /// point and the move keys are read through the camera as it is each frame.
    public const float TurnSpeed = 90f, TurnAccel = 450f, TapTurn = 15f;
    float turnVel, turnedThisPress, tapDir;
    void QETurn(float dt, bool on)
    {
        float input = on ? Mathf.Clamp(GameInput.CamTurn + Probe.Turn(dt), -1f, 1f) : 0f;
        if (input != 0f) { if (Mathf.Sign(input) != tapDir) turnedThisPress = 0f; tapDir = Mathf.Sign(input); }
        else if (tapDir != 0f && Mathf.Abs(turnedThisPress) >= TapTurn - Mathf.Abs(turnVel * turnVel / (2f * TurnAccel))) tapDir = 0f;   // a tap's minimum turn reached (counting the ease-out)
        float want = (input != 0f ? input : on ? tapDir : 0f) * TurnSpeed;
        turnVel = Mathf.MoveTowards(turnVel, want, TurnAccel * dt);
        float step = turnVel * dt;
        yaw += step; turnedThisPress += Mathf.Abs(step);
    }

    void RigPose(float dt, out Vector3 pos, out Quaternion rot, out float fov)
    {
        float z = zoomSmooth, k = Mathf.SmoothStep(0, 1, z);
        bool high = z > 0.5f;
        Vector2 look = high && OldMouse ? Vector2.zero : (GameInput.Look + Probe.Sweep(dt)) * Sensitivity;   // round 23: the mouse turns the camera at every zoom
        Vector3 tp = target.position;
        if (lockTarget && dt > 0 && !high)
        {
            Vector3 d = lockTarget.position - tp; d.y = 0;
            if (d.sqrMagnitude > 0.5f)
            {
                yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-dt * 7f * (1f - k)));   // the lock steers less the further out
                float wantPitch = Mathf.Lerp(18f, 10f, Mathf.InverseLerp(3f, 14f, d.magnitude));
                pitch = Mathf.Lerp(pitch, wantPitch, 1 - Mathf.Exp(-dt * 4f));
            }
            pitch += (InvertY ? 1 : -1) * look.y * 0.3f;
        }
        else
        {
            yaw += look.x * 1.5f;
            pitch += (InvertY ? 1 : -1) * look.y * 1.1f;
        }
        if (high && OldMouse) pitch = Mathf.MoveTowards(pitch, 14f, 60f * dt);   // round 22: third person waited at 14 degrees
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        if (dt > 0) QETurn(dt, z >= 0.5f);
        if (Style != 2 || CYawTime == 0f) { cYaw = yaw; cYawVel = 0f; }
        else if (dt > 0)
        {
            if (CYawTime < 0f) cYaw = Mathf.LerpAngle(cYaw, yaw, 1 - Mathf.Exp(-dt / 0.07f));   // 4 Dec first fix, for the A/B
            else cYaw = Mathf.SmoothDampAngle(cYaw, yaw, ref cYawVel, CYawTime, Mathf.Infinity, dt);
        }
        float useYaw = Style == 2 ? cYaw : yaw;
        highYaw = useYaw;

        // the third-person end: the shoulder pivot (eased) and its distance
        Quaternion yawRot = Quaternion.Euler(0, yaw, 0);
        Vector3 wantPivot = tp + Vector3.up * pivotHeight + yawRot * Vector3.right * shoulder;
        if (dt > 0)
        {
            pivot = Vector3.SmoothDamp(pivot, wantPivot, ref pivotVel, 0.07f, Mathf.Infinity, dt);
            Vector3 diff = pivot - wantPivot;
            if (diff.magnitude > 1.5f) pivot = wantPivot + diff.normalized * 1.5f;
        }
        crowd = Mathf.MoveTowards(crowd, CrowdTarget(), dt / 0.6f);
        float followDist = Mathf.Lerp(distance, BossArena ? 6.8f : 6.4f, crowd) + (lockTarget ? 0.5f : 0f);
        baseFovTarget = Mathf.Lerp(60f, 64f, crowd);
        // the war-table end (HighPose's look point and distance, on the same heading)
        HighPose(dt, out _, out _);

        // one camera
        float colW = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.6f, z));
        float highP = Style != 0 ? StylePitch : Mathf.Lerp(highPitch, duelPitch, Duel ? 1f : 0f);
        // round 23: the mouse's tilt (pitch away from the default 14) carries into the war-table view too, so the two ends
        // turn and tilt alike and every zoom step between is the same blend (no jump)
        // round 24 (owner: "the zoom out max.. is a bit lower right now?"): round 23 carried the mouse's tilt into the war-table
        // pitch, so any vertical mouse movement (and the tilt left over from third person) lowered the fully zoomed-out
        // view. The war-table end is round 22's again: pitch 50 (44 in a duel), 16-22 m, FOV 40; the mouse still turns it.
        // -r23tilt keeps round 23's carry-over for the before / after test.
        float highTilt = OldMouse || !R23Tilt ? highP : Mathf.Clamp(highP + (pitch - 14f), 25f, 80f);
        float camPitch = Mathf.Lerp(Mathf.Clamp(pitch + liftPitch * colW, minPitch, maxPitch), highTilt, k);
        LastPitch = camPitch;
        rot = Quaternion.Euler(camPitch, useYaw, 0);
        Vector3 focus = Vector3.Lerp(pivot, highFocus + highLead, k);
        Vector3 want = focus + rot * Vector3.back * Mathf.Lerp(followDist, highD, k);
        // collision from the hero's own centre: in a corner the old cast started at the shoulder pivot, already inside the
        // wall, and a sphere cast never sees a collider it starts in, so the camera went through Cold Harrow's corner walls
        Vector3 safe = tp + Vector3.up * pivotHeight;
        Vector3 ray = want - safe; float full = ray.magnitude;
        float frac = 1f;
        if (colW > 0.001f && full > MinCamDist && CamCast(safe, ray / full, full, out var hd, out var hc))
        {
            frac = Mathf.Clamp01(Mathf.Max(MinCamDist, hd - 0.25f) / full);
            Probe.Hit(hc, full * frac, full);
        }
        if (dt > 0) camFrac = frac < camFrac ? Mathf.Lerp(camFrac, frac, 1 - Mathf.Exp(-dt / 0.04f)) : Mathf.Lerp(camFrac, frac, 1 - Mathf.Exp(-dt / 0.35f));
        curDist = full * camFrac;
        // when walls press in, raise the camera rather than bury it (third person, as before)
        liftPitch = Mathf.MoveTowards(liftPitch, colW > 0.5f && curDist < 3.2f ? 26f : 0f, Mathf.Max(dt, 0.001f) * 60f);
        pos = safe + ray * Mathf.Lerp(1f, camFrac, colW);
        fov = Mathf.Lerp(baseFovTarget, StyleFov, k);
    }

    /// Round 21 tests (player builds; nothing happens without the flags):
    ///   -camzoom Z   hold the zoom at Z (0 third person .. 1 the war table) for the whole run
    ///   -camyaw D    turn the camera D degrees from the hero's start heading (a player who turned in third person)
    ///   -camsweep    move the "mouse" left and right all the time (the camera turns 40 degrees each way, 4 s a cycle)
    ///   -camlog F    write the steadiness of the picture every 10 s and at the end: how far the hero jumps on screen from
    ///                one frame to the next beyond the smooth motion around it (pixels at 1080p), and the camera's own jerk
    public static class Probe
    {
        static bool on; static float holdZoom = -1f, yawOff; static bool sweep; static string file;
        static float sweepT; static readonly bool sweepY = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camsweepy") >= 0;
        static Vector3 prevRel, prevRel2, prevCalm, prevCalm2, prevF, prevF2, prevO, prevO2; static float prevY, prevY2;
        static readonly System.Collections.Generic.List<float> focusJerk = new(), orbitJerk = new(), yawJerk = new(), evenJerk = new();
        static float prevDt; static Vector2 prevScr, prevScr2; static int n;
        static readonly System.Collections.Generic.List<float> scrJerk = new(), camJerk = new(), scrX = new(), calmJerk = new(), frameDt = new();
        static float nextWrite;
        static string Arg(string name) { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, name); return i >= 0 && i < a.Length - 1 ? a[i + 1] : null; }
        public static void Init(CameraRig r)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            if (float.TryParse(Arg("-camzoom") ?? "", System.Globalization.NumberStyles.Float, ci, out var z)) { holdZoom = Mathf.Clamp01(z); on = true; }
            if (float.TryParse(Arg("-camyaw") ?? "", System.Globalization.NumberStyles.Float, ci, out var y)) { yawOff = y; on = true; }
            sweep = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camsweep") >= 0; on |= sweep;
            file = Arg("-camlog"); on |= file != null;
        }
        ///   -camzoomramp  the zoom walks 0 -> 1 -> 0 over 20 s again and again (every step between, for jumps)
        static readonly bool ramp = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camzoomramp") >= 0;
        /// Round 31 tests (owner notes 9 and 14):
        ///   -camtilt       hold the tilt at its upper limit (the mouse pushed all the way) and turn 30 degrees a second
        ///   -camtree       Gallows Heath: the hero walks from 18 m south of the gallows tree to under its arms over 10 s
        ///                  (from 3 s after the start), the camera facing north, so the camera comes up to the tree
        ///   -camshots DIR  save shots at the seconds in -camshotat (default "4,7,10,13") after the start, with DIR/shots.txt:
        ///                  the camera's pitch, height over the ground under it, and the gallows tree's state
        static readonly bool tiltTest = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camtilt") >= 0;
        static readonly bool treeTest = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camtree") >= 0;
        static string shotDir; static float[] shotAt; static int shotNext;
        static Renderer treeR; static bool treeLooked;
        static float minClear = 999f; static int underFrames, clearFrames;
        static void TreeWalk(CameraRig r)
        {
            float t = Time.unscaledTime - snapAt - 3f, k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 10f));
            Vector2 p2 = Vector2.Lerp(new Vector2(0f, -18f), new Vector2(0f, 1.6f), k);
            float gy = GroundBelow(new Vector3(p2.x, 40f, p2.y), out var g) ? g : r.target.position.y;
            var cc = r.target.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            r.target.SetPositionAndRotation(new Vector3(p2.x, gy, p2.y), Quaternion.identity);
            if (cc) cc.enabled = true;
            r.yaw = 0f; r.highYaw = 0f;
        }
        static Renderer Tree()
        {
            if (treeLooked) return treeR; treeLooked = true;
            foreach (var x in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if ((x.name.Contains("Tree_Dead_03") || x.name.Contains("GallowsTree") || (x.transform.parent && x.transform.parent.name.Contains("GallowsTree"))) && x.bounds.size.y > 9f && new Vector2(x.bounds.center.x, x.bounds.center.z - 4f).magnitude < 8f) { treeR = x; break; }
            return treeR;
        }
        static void Shots(CameraRig r)
        {
            if (shotAt == null)
            {
                shotDir = Arg("-camshots") is string d ? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.Environment.CurrentDirectory, d)) : "";
                var ci = System.Globalization.CultureInfo.InvariantCulture; var l = new System.Collections.Generic.List<float>();
                foreach (var s in (Arg("-camshotat") ?? "4,7,10,13").Split(',')) if (float.TryParse(s, System.Globalization.NumberStyles.Float, ci, out var f)) l.Add(f);
                shotAt = l.ToArray(); if (shotDir.Length > 0) System.IO.Directory.CreateDirectory(shotDir);
            }
            if (shotDir.Length == 0 || snapAt <= 0f || shotNext >= shotAt.Length || Time.unscaledTime - snapAt < shotAt[shotNext]) return;
            float sec = shotAt[shotNext++];
            string name = $"shot_{sec:00.0}s.png".Replace(',', '.');
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shotDir, name));
            Vector3 c = r.transform.position; bool has = GroundBelow(c, out var gy);
            var tr = Tree(); string tree = tr ? $"; gallows tree: {CameraOccluders.StateOf(tr)}, camera {Vector3.Distance(c, tr.bounds.center):0.0} m from its centre, hero {new Vector2(r.target.position.x, r.target.position.z - 4f).magnitude:0.0} m from its trunk" : "";
            string line = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}: scene {1}, zoom {2:0.00}, pitch {3:0.0} (limit {4:0}), camera {5:0.00} m over the ground under it{6}, {7:0.00} m over the hero's feet{8}{9}",
                name, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, r.zoomSmooth, r.LastPitch, r.minPitch, has ? c.y - gy : float.NaN, has ? "" : " (no ground found)", c.y - r.target.position.y, OldTilt ? " [-oldtilt]" : "", tree + (CameraOccluders.OldFade ? " [-oldfade]" : ""));
            System.IO.File.AppendAllText(System.IO.Path.Combine(shotDir, "shots.txt"), line + "\n");
        }
        public static void Hold(CameraRig r)
        {
            if (treeTest && r.target && snapAt > 0f) TreeWalk(r);
            if (ramp && r.target) { on = true; float t = (Time.unscaledTime - snapAt) / 10f; r.SetZoom(Mathf.PingPong(t, 1f), true); return; }
            if (spin && r.target) { on = true; int step = Mathf.FloorToInt((Time.unscaledTime - snapAt) / 8f); r.SetZoom(SpinZooms[Mathf.Clamp(step, 0, 1000) % SpinZooms.Length], true); return; }
            if (holdZoom >= 0f) r.SetZoom(holdZoom, true);
        }
        ///   -camspin     round 26: the camera turns a full 360 degrees every 8 s, at zoom 0, 0.25, 0.5, 0.75, 1 in turn, and every
        ///                fourth frame the line from the hero's chest to the camera is checked against every visible piece
        static readonly bool spin = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camspin") >= 0;
        static readonly float[] SpinZooms = { 0f, 0.25f, 0.5f, 0.75f, 1f };
        static System.Collections.Generic.List<Renderer> spinRends;
        static readonly System.Collections.Generic.Dictionary<string, int> cutBy = new(), fadedBy = new();
        static int spinChecks, spinCut;
        static void SpinCheck(CameraRig r)
        {
            if (spinRends == null)
            {
                spinRends = new System.Collections.Generic.List<Renderer>();
                foreach (var x in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    int L = x.gameObject.layer; if (L == 2 || L == 5 || L == 8 || L == 9 || x.transform.IsChildOf(r.target)) continue;
                    var b = x.bounds; if (Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) > 60f || b.size.y < 0.3f) continue;
                    spinRends.Add(x);
                }
            }
            Vector3 a = r.target.position + Vector3.up * 1.2f, c = r.transform.position;
            var ray = new Ray(a, (c - a).normalized); float len = (c - a).magnitude;
            spinChecks++; bool any = false;
            foreach (var x in spinRends)
            {
                if (!x || !x.enabled) continue;
                var b = x.bounds; b.Expand(-0.05f);
                if (!b.IntersectRay(ray, out var d) || d > len - 0.3f) continue;
                if (b.Contains(a)) continue;   // the hero stands inside its box (a floor piece, a big wall's bounds round him)
                string k = $"{x.name} at ({b.center.x:0},{b.center.y:0},{b.center.z:0}) {b.size.y:0.0} m tall";
                bool faded = x.forceRenderingOff || x.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                var dict = faded ? fadedBy : cutBy; dict[k] = (dict.TryGetValue(k, out var v) ? v : 0) + 1;
                if (!faded) any = true;
            }
            if (any) spinCut++;
        }
        public static void AfterSnap(CameraRig r) { if (yawOff != 0f) { r.yaw += yawOff; if (!OldBlend) r.highYaw = r.yaw; } n = 0; snapAt = Time.unscaledTime; spinRends = null; }
        ///   -camturn     press Q / E in a fixed 8 s pattern: hold E 2.5 s, rest, tap Q, tap Q, hold Q 2 s, rest
        static readonly bool turnTest = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camturn") >= 0;
        static float turnT;
        public static float Turn(float dt)
        {
            if (!turnTest) return 0f;
            turnT += dt; float t = turnT % 8f;
            if (t < 2.5f) return 1f;
            if ((t >= 3.5f && t < 3.6f) || (t >= 4.3f && t < 4.4f)) return -1f;
            if (t >= 5f && t < 7f) return -1f;
            return 0f;
        }
        /// The synthetic mouse (look units, as GameInput.Look gives them).
        public static Vector2 Sweep(float dt)
        {
            if (tiltTest && dt > 0f) return new Vector2(30f * dt / 1.5f, 5f);   // round 31: tilt pushed to its limit every frame, turning slowly
            if (spin && dt > 0f) { var sp = new Vector2(45f * dt / 1.5f, 0f); askedYaw += sp.x * 1.5f; return sp; }
            if (!sweep || dt <= 0f) return Vector2.zero;
            sweepT += dt;
            // yaw += look.x * 1.5 per frame: a 40-degree swing each way over a 4 s cycle
            // round 24: the hand also drifts a little down and up (a real mouse never moves only sideways): -8 degrees of tilt over 6 s, back
            float vy = sweepY ? -8f * 2f * Mathf.PI / 12f * Mathf.Sin(sweepT * 2f * Mathf.PI / 12f) * dt / 1.1f : 0f;
            var sw = new Vector2(40f * 2f * Mathf.PI / 4f * Mathf.Cos(sweepT * 2f * Mathf.PI / 4f) * dt / 1.5f, -vy);
            askedYaw += sw.x * 1.5f;   // round 25: what the mouse asked for, to compare with what the camera did
            return sw;
        }
        ///   -camclip DIR  also save 300 frames (10 s at 30 fps) from 15 s after the battle starts, as DIR/f_0000.png ...
        static string clipDir; static float snapAt; static int clipFrame = -1;
        // round 25: -camclipduel starts the clip 2 s into the lord duel instead of at 0:15
        static readonly bool clipDuel = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-camclipduel") >= 0;
        static float duelSince = -1f, askedYaw, lastYaw = float.NaN;
        static double askD, gotD, askO, gotO; static int duelFrames; static int lostN, lostLock, lostSlow, lostBlend, lostMode, lostOff; static readonly int[] hD = new int[4], hO = new int[4]; static double duelSlide, duelScr; static int duelSlideN;
        public static void Frame(CameraRig r, float dt)
        {
            clipDir ??= Arg("-camclip") is string cd ? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.Environment.CurrentDirectory, cd)) : "";   // CaptureScreenshot needs a full path in a player
            if (Duel && duelSince < 0f) duelSince = Time.unscaledTime;
            // how much of the asked turn the camera made, in the duel and outside it
            float y = r.transform.eulerAngles.y;
            if (!float.IsNaN(lastYaw) && r.target) { float got = Mathf.Abs(Mathf.DeltaAngle(lastYaw, y)), ask = Mathf.Abs(askedYaw); if (ask > 0.2f) { int bin = got < ask * 0.6f ? 0 : got < ask * 0.95f ? 1 : got <= ask * 1.05f ? 2 : 3; (Duel ? hD : hO)[bin]++; }
                if (Duel) { askD += ask; gotD += got; duelFrames++; if (ask > 0.2f && got < ask * 0.6f) { lostN++; if (r.lockTarget) lostLock++; if (Time.timeScale < 0.99f) lostSlow++; if (r.blendT < 1f) lostBlend++; if (r.mode != Mode.Follow) lostMode++; if (!r.enabled) lostOff++; } } else { askO += ask; gotO += got; } }
            lastYaw = y; askedYaw = 0f;
            bool clipNow = clipDuel ? duelSince > 0f && Time.unscaledTime - duelSince >= 2f : Time.unscaledTime - snapAt >= 15f && snapAt > 0f;
            if (clipDir.Length > 0 && clipFrame < 300 && r.target && clipNow)
            {
                if (clipFrame < 0) { clipFrame = 0; System.IO.Directory.CreateDirectory(clipDir); Time.captureFramerate = 30; }
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(clipDir, $"f_{clipFrame:0000}.png"));
                if (++clipFrame >= 300) Time.captureFramerate = 0;
            }
            if (r.target) Shots(r);
            if (r.target && (tiltTest || treeTest || file != null) && snapAt > 0f && Time.unscaledTime - snapAt > 1f)
            {
                // round 31: how far the lens is over the ground under it, every frame (under 0 = below the ground)
                if (GroundBelow(r.transform.position, out var gy)) { float cl = r.transform.position.y - gy; minClear = Mathf.Min(minClear, cl); clearFrames++; if (cl < 0f) underFrames++; }
            }
            if (!on || !r.target || !r.cam) return;
            if (spin && Time.frameCount % 4 == 0) SpinCheck(r);
            Vector3 rel = r.transform.position - r.target.position;
            Vector3 calm = r.unshaken - r.target.position;
            Vector3 fo = r.highFocus - r.target.position, orb = r.unshaken - r.highFocus; float cy = r.cYaw;
            var sp = r.cam.WorldToViewportPoint(r.target.position + Vector3.up * 1.0f);
            Vector2 scr = new Vector2(sp.x * 1920f, sp.y * 1080f);
            if (n >= 2)
            {
                camJerk.Add((rel - 2f * prevRel + prevRel2).magnitude);
                calmJerk.Add((calm - 2f * prevCalm + prevCalm2).magnitude);
                focusJerk.Add((fo - 2f * prevF + prevF2).magnitude);
                orbitJerk.Add((orb - 2f * prevO + prevO2).magnitude);
                yawJerk.Add(Mathf.Abs(Mathf.DeltaAngle(prevY, cy) - Mathf.DeltaAngle(prevY2, prevY)));
                frameDt.Add(Time.unscaledDeltaTime);
                // the same jerk with uneven frames taken out: the change of velocity between frames, scaled to a 60 fps frame
                float dt1 = Mathf.Max(1e-4f, Time.unscaledDeltaTime), dt0 = Mathf.Max(1e-4f, prevDt);
                Vector3 accel = ((rel - prevRel) / dt1 - (prevRel - prevRel2) / dt0) * (2f / (dt0 + dt1));
                evenJerk.Add(accel.magnitude / (60f * 60f));
                scrJerk.Add((scr - 2f * prevScr + prevScr2).magnitude);
                scrX.Add(scr.x - 960f);
            }
            poseN++; poseH += rel.y; poseD += new Vector2(rel.x, rel.z).magnitude; poseP += r.LastPitch; poseF += r.cam.fieldOfView; poseMinP = Mathf.Min(poseMinP, r.LastPitch); poseMinH = Mathf.Min(poseMinH, rel.y);
            if (Duel && n >= 1) { duelSlide += (rel - prevRel).magnitude; duelSlideN++; duelScr += (scr - prevScr).magnitude; }
            prevRel2 = prevRel; prevRel = rel; prevCalm2 = prevCalm; prevCalm = calm; prevF2 = prevF; prevF = fo; prevO2 = prevO; prevO = orb; prevY2 = prevY; prevY = cy; prevDt = Time.unscaledDeltaTime; prevScr2 = prevScr; prevScr = scr; n++;
            if (file != null && Time.unscaledTime >= nextWrite) { nextWrite = Time.unscaledTime + 10f; Write(r); }
        }
        static void Write(CameraRig r)
        {
            if (scrJerk.Count == 0) return;
            float P(System.Collections.Generic.List<float> l, float q) { var a = l.ToArray(); System.Array.Sort(a); return a[Mathf.Clamp((int)(q * (a.Length - 1)), 0, a.Length - 1)]; }
            int pops = 0, pops2 = 0; foreach (var v in scrJerk) { if (v > 12f) pops++; if (v > 30f) pops2++; }
            int cpop = 0; foreach (var v in camJerk) if (v > 0.15f) cpop++;
            float mean = 0; foreach (var v in scrJerk) mean += v; mean /= scrJerk.Count;
            float sx = 0, sxx = 0; foreach (var v in scrX) { sx += v; sxx += v * v; }
            float sd = Mathf.Sqrt(Mathf.Max(0, sxx / scrX.Count - (sx / scrX.Count) * (sx / scrX.Count)));
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            string line = string.Format(ci, "{0} zoom {1:0.00} yaw+{2:0} sweep {3}: frames {4}; hero on screen: jerk mean {5:0.0} px, 99th {6:0.0}, max {7:0.0}, frames over 12 px {8}, over 30 px {9}; hero x off centre sd {10:0} px; camera jerk 99th {11:0.000} m, max {12:0.000}, frames over 0.15 m {13}",
                OldBlend ? "OLD" : "NEW", r.zoomSmooth, yawOff, sweep ? "on" : "off", scrJerk.Count, mean, P(scrJerk, 0.99f), P(scrJerk, 1f), pops, pops2, sd, P(camJerk, 0.99f), P(camJerk, 1f), cpop);
            int calmPop = 0; foreach (var v in calmJerk) if (v > 0.15f) calmPop++;
            line += string.Format(ci, " | without hit shake: camera jerk 99th {0:0.000} m, frames over 0.15 m {1}; frame time mean {2:0.0} ms, 99th {3:0.0} ms",
                P(calmJerk, 0.99f), calmPop, 1000f * System.Linq.Enumerable.Average(frameDt), 1000f * P(frameDt, 0.99f));
            line += string.Format(ci, " | parts (99th): look-point lag {0:0.000} m, orbit {1:0.000} m, turn {2:0.00} deg; camera jerk with even frames (per 60 fps frame) 99th {3:0.000} m",
                P(focusJerk, 0.99f), P(orbitJerk, 0.99f), P(yawJerk, 0.99f), P(evenJerk, 0.99f));
            if (duelSlideN > 0) line += string.Format(ci, " | in the duel the camera moved {0:0.000} m and the hero {1:0.00} px a frame against each other, on average", duelSlide / duelSlideN, duelScr / duelSlideN);
            if (askD + askO > 0) line += string.Format(ci, "\nturn: the mouse asked {0:0} deg in the duel and the camera turned {1:0} deg ({2:0}%), {3} duel frames; outside the duel asked {4:0}, turned {5:0} ({6:0}%)", askD, gotD, askD > 0 ? 100 * gotD / askD : 0, duelFrames, askO, gotO, askO > 0 ? 100 * gotO / askO : 0);
            line += $" | frames by turned/asked (<0.6, 0.6-0.95, 0.95-1.05, >1.05): duel {hD[0]}/{hD[1]}/{hD[2]}/{hD[3]}, outside {hO[0]}/{hO[1]}/{hO[2]}/{hO[3]}";
            if (lostN > 0) line += $" | duel frames that turned less than 60% of the ask: {lostN} (lock-on {lostLock}, slowed time {lostSlow}, blend {lostBlend}, other mode {lostMode}, rig off {lostOff})";
            if (poseN > 0) line += string.Format(ci, "\npose (camera vs the hero's feet, averages over the run): height {0:0.0} m (lowest {1:0.0}), ground distance {2:0.0} m, pitch {3:0.0} deg (lowest {4:0.0}), FOV {5:0.0}", poseH / poseN, poseMinH, poseD / poseN, poseP / poseN, poseMinP, poseF / poseN);
            if (clearFrames > 0) line += string.Format(ci, "\nground (round 31): lowest the camera came over the ground under it {0:0.00} m; frames below the ground {1} of {2}; tilt limit {3:0} deg{4}", minClear, underFrames, clearFrames, r.minPitch, OldTilt ? " [-oldtilt]" : "");
            if (spinChecks > 0)
            {
                string List(System.Collections.Generic.Dictionary<string, int> dct) { var l = new System.Collections.Generic.List<string>(); foreach (var kv in dct) l.Add($"{kv.Value} {kv.Key}"); l.Sort((x1, x2) => int.Parse(x2.Split(' ')[0]).CompareTo(int.Parse(x1.Split(' ')[0]))); return string.Join("; ", l.GetRange(0, Mathf.Min(15, l.Count))); }
                line += $" | 360 check: {spinChecks} checks, {spinCut} with a visible piece between camera and hero. Visible pieces in the way (checks): {List(cutBy)}. Pieces the occluders faded (checks): {List(fadedBy)}";
            }
            var top = new System.Collections.Generic.List<string>();
            foreach (var kv in hitBy) top.Add($"{kv.Value} {kv.Key}");
            top.Sort((a, b) => int.Parse(b.Split(' ')[0]).CompareTo(int.Parse(a.Split(' ')[0])));
            line += string.Format(ci, "\ncollision: frames pulled in {0} of {1} (camera at {2:0.0} m of {3:0.0} m on average when pulled); by: {4}", pulled, scrJerk.Count, pulled > 0 ? pulledSum / pulled : 0f, pulled > 0 ? fullSum / pulled : 0f, string.Join(", ", top.GetRange(0, Mathf.Min(8, top.Count))));
            try { System.IO.File.WriteAllText(file, line + "\n"); } catch { }
        }
        static int poseN; static float poseH, poseD, poseP, poseF, poseMinP = 999f, poseMinH = 999f;
        static readonly System.Collections.Generic.Dictionary<string, int> hitBy = new();
        static int pulled; static float pulledSum, fullSum;
        public static void Hit(Collider c, float at, float full)
        {
            if (!on || !c) return;
            pulled++; pulledSum += at; fullSum += full;
            string k = (c.transform.parent ? c.transform.parent.name + "/" : "") + c.name;
            hitBy[k] = (hitBy.TryGetValue(k, out var v) ? v : 0) + 1;
        }
    }

    void FollowPose(float dt, out Vector3 pos, out Quaternion rot)
    {
        Vector2 look = (GameInput.Look + Probe.Sweep(dt)) * Sensitivity;   // round 21: the -camsweep test input on the old rig too
        Vector3 tp = target.position;
        // in the high camera the third-person rig waits behind the hero at the war-table's heading, so zooming in never swings
        if (zoomSmooth > 0.5f) { yaw = highYaw; pitch = 14f; look = Vector2.zero; }
        if (lockTarget && dt > 0)
        {
            // frame hero and target: yaw toward the target, pitch slightly down, player look input nudges only
            Vector3 d = lockTarget.position - tp; d.y = 0;
            if (d.sqrMagnitude > 0.5f)
            {
                float wantYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                yaw = Mathf.LerpAngle(yaw, wantYaw, 1 - Mathf.Exp(-dt * 7f));
                float dist = d.magnitude;
                float wantPitch = Mathf.Lerp(18f, 10f, Mathf.InverseLerp(3f, 14f, dist));
                pitch = Mathf.Lerp(pitch, wantPitch, 1 - Mathf.Exp(-dt * 4f));
            }
            pitch += (InvertY ? 1 : -1) * look.y * 0.3f;
        }
        else
        {
            yaw += look.x * 1.5f;
            pitch += (InvertY ? 1 : -1) * look.y * 1.1f;
        }
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        rot = Quaternion.Euler(Mathf.Clamp(pitch + liftPitch, minPitch, maxPitch), yaw, 0);
        Vector3 wantPivot = tp + Vector3.up * pivotHeight + (rot * Vector3.right) * shoulder;
        if (dt > 0)
        {
            pivot = Vector3.SmoothDamp(pivot, wantPivot, ref pivotVel, 0.07f, Mathf.Infinity, dt);
            Vector3 diff = pivot - wantPivot;
            if (diff.magnitude > 1.5f) pivot = wantPivot + diff.normalized * 1.5f;
        }

        Vector3 back = rot * Vector3.back;
        crowd = Mathf.MoveTowards(crowd, CrowdTarget(), dt / 0.6f);
        float want = Mathf.Lerp(distance, BossArena ? 6.8f : 6.4f, crowd) + (lockTarget ? 0.5f : 0f);
        baseFovTarget = Mathf.Lerp(60f, 64f, crowd);
        float allowed = want;
        if (Physics.SphereCast(pivot, 0.45f, back, out var hit, want, CameraMask, QueryTriggerInteraction.Ignore))
            allowed = Mathf.Max(1.2f, hit.distance - 0.3f);   // round 9: 0.3 m clear of the wall (was 0.05: the lens sat on the bricks)
        // when walls press in, raise the camera rather than burying it
        liftPitch = Mathf.MoveTowards(liftPitch, allowed < 3.2f ? 26f : 0f, Mathf.Max(dt, 0.001f) * 60f);
        if (allowed < curDist) curDist = Mathf.Lerp(curDist, allowed, 1 - Mathf.Exp(-Mathf.Max(dt, 0.001f) / 0.03f));
        else curDist = Mathf.Lerp(curDist, allowed, 1 - Mathf.Exp(-dt / 0.35f));
        pos = pivot + back * curDist;
    }

    float crowd; float baseFovTarget = 60f; float liftPitch;
    public static bool BossArena;
    float CrowdTarget()
    {
        if (BossArena) return 1f;
        int n = CountEnemiesNear != null ? CountEnemiesNear(target.position, 12f) : 0;
        return n >= 4 ? 1f : 0f;
    }

    public static int CameraMask = ~((1 << 2) | (1 << 8) | (1 << 9));  // ignore raycast-ignore, characters (8), enemies (9)

    void OrbitPose(out Vector3 pos, out Quaternion rot)
    {
        orbitAngle += orbitSpeed * Time.unscaledDeltaTime;
        float a = orbitAngle * Mathf.Deg2Rad;
        pos = orbitCenter + new Vector3(Mathf.Sin(a) * orbitRadius, orbitHeight, Mathf.Cos(a) * orbitRadius);
        Vector3 look = orbitCenter + Vector3.up * orbitLookHeight;
        Vector3 right = Vector3.Cross(Vector3.up, (look - pos).normalized).normalized;
        rot = Quaternion.LookRotation(look + right * orbitLookSide - pos);
    }
}
