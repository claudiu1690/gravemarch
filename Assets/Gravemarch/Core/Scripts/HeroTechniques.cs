// Owner: Knight lane.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Hero
    {
        internal OwnedSkill queuedTechnique;
        float nextTechnique, scanTechnique, afterRoll;
        Techniques.Take techniqueTake;
        TechniqueBladeFx techniqueBladeFx, harvestBladeFx;
        int nextFlurryTrace;
        Action<int> flurryCut;
        float flurryVisualReach;
        Vector3 leapStart, leapEnd;
        internal bool ScanTechniqueDue => Time.time >= scanTechnique;
        internal bool CanQueueTechnique =>
#if GM_SANDBOX
            sandboxRequest == null &&
#endif
            Time.time >= nextTechnique && Time.time >= afterRoll && state != State.Dodge && !Stepping && !Dead;
        internal void ScannedTechniques() => scanTechnique = Time.time + .10f;
        internal float SwingReachForTrigger
        {
            get
            {
                bool swinging = state == State.Attack || state == State.Heavy;
                if (!UseTypes) return Stats.SwingReach(swinging && combo == 3, state == State.Heavy) * Stats.Area;
                if (swinging && curMove != null) return TypedSwingReach(curMove, curClip) * Stats.Area;
                var opening = Weapons.Kind.combo[0];
                return TypedSwingReach(opening, Library.Clip(opening.clip) ?? Library.Clip(ComboKeys[0])) * Stats.Area;
            }
        }
        bool TechniqueCast => state == State.Cast && techniqueTake != null && castSkill != null && Techniques.Owns(castSkill.def.id);
        internal float TechniqueClipTime => anim.Time;
        internal string TechniqueClipKey => curClip.key;
        internal float TechniqueContactTime => curHitAt;
        float nextTechniqueHitStop, contactCast = float.NegativeInfinity, contactAt, contactSeconds, contactSpeed, contactElapsed;

        internal void HoldTechniqueContact(float seconds, IEnumerable<Enemy> foes, bool holdHero = true)
        {
            if (CameraRig.ReduceMotion || Dead || seconds <= 0f || Time.unscaledTime < nextTechniqueHitStop) return;
            seconds = Mathf.Min(seconds, CameraRig.ImpactTuning.MaxHitStop);
            bool held = false;
            foreach (var foe in foes)
            {
                if (!foe || !foe.anim) continue;
                foe.anim.HoldContactPose(seconds, actionOnly: false);
                held = true;
            }
            if (!held) return;
            nextTechniqueHitStop = Time.unscaledTime + CameraRig.ImpactTuning.HitStopWindow;
            if (!holdHero || !anim || state == State.Dodge) return;
            if (TechniqueCast)
            {
                contactElapsed = contactCast == atkStart ? ContactMovementTime(0f) : 0f;
                contactCast = atkStart;
                contactAt = Time.unscaledTime;
                contactSeconds = seconds;
                contactSpeed = anim.Speed;
            }
            anim.HoldContactPose(seconds, actionOnly: true);
        }

        // Movement exits use the action time that would have elapsed without the visual hold.
        float ContactMovementTime(float clipTime) => contactCast == atkStart && TechniqueCast && !CameraRig.ReduceMotion
            ? clipTime + contactElapsed + Mathf.Min(Time.unscaledTime - contactAt, contactSeconds) * contactSpeed
            : clipTime;

        internal readonly struct WeaponContact
        {
            internal readonly Vector3 head;
            internal readonly bool valid;
            internal WeaponContact(Vector3 head) { this.head = head; valid = true; }
        }

        internal void AtWeaponContact(Action<WeaponContact> effect)
        {
            techniqueBladeFx ??= new TechniqueBladeFx();
            techniqueBladeFx.Contact(effect);
        }

        enum TrailInk { Steel, Frost, Wine }

        const string FrostTrailSource = "t_shatter_chop_primary";
        const string BladeTrailSource = "swing_sword";

        internal void ShowFrostTrail(float reach)
            => AtWeaponContact(_ => techniqueBladeFx.Trail(FrostTrailSource, reach, .40f, .86f, TrailInk.Frost, fullBlade: true));

        internal void ShowRimeSweep(Vector3 origin, Vector3 aim, float reach, float angle)
            => AtWeaponContact(pose => KnightEffects.RimeSweep(origin, aim, reach, angle,
                pose.valid ? Mathf.Clamp(pose.head.y - origin.y, .75f, 1.35f) : 1.05f, techniqueBladeFx.SwingDirection()));

        internal void ShowThrustTrail(Vector3 origin, Vector3 aim, float reach, float width)
            => AtWeaponContact(pose =>
            {
                float height = pose.valid ? Mathf.Clamp(pose.head.y - origin.y, .6f, 1.3f) : 1f;
                KnightEffects.ImpactLine("marking-thrust", origin + Vector3.up * height, aim, reach, width, KnightEffects.Hex);
                if (pose.valid) KnightEffects.CurseHit(pose.head, .21f);
            });

        internal void ShowFlurryTrail(float visualReach, Action<int> cut)
        {
            flurryCut = cut;
            flurryVisualReach = visualReach;
            FlurryContact(0, curHitAt, anim.Time);
        }

        void FlurryContact(int index, float sourceContact, float observed)
        {
            nextFlurryTrace = index + 1;
            string clip = TechniqueClipKey;
            float speed = anim.Speed;
            if (index > 0)
                SandboxCastTrace.FxTiming("rendingflurry", "contact", clip, observed, sourceContact, speed);
            flurryCut(index);
            if (index == techniqueTake.more.Length)
            {
                flurryCut = null;
                firedAt = Time.time;
                postSpeed = 1.3f; // Ease into recovery once both authored cuts have landed.
            }
            AtWeaponContact(_ =>
            {
                techniqueBladeFx.KnightCut(this, sourceContact, flurryVisualReach);
                SandboxCastTrace.FxTiming("rendingflurry", "effect_spawn", clip, anim.Time, sourceContact, speed);
            });
        }

        bool FlurryCast => TechniqueCast && castSkill.def.id == "rendingflurry";

        internal bool TryFlurryBladeTime(float cast, out float time)
        {
            time = anim.Time;
            return atkStart == cast && FlurryCast && anim.InAction;
        }

        void AdvanceFlurryContacts()
        {
            if (!FlurryCast || !anim.InAction) return;
            float time = anim.Time;
            if (!fired && time >= curHitAt) ResolveActionContact(time);
            var contacts = techniqueTake.more;
            while (fired && nextFlurryTrace > 0 && nextFlurryTrace <= contacts.Length &&
                time >= contacts[nextFlurryTrace - 1])
                FlurryContact(nextFlurryTrace, contacts[nextFlurryTrace - 1], time);
        }

        TwoHandGrip sandboxGrip;
        bool flurryPose;

        void PoseFirstFlurryCut()
        {
            if (harvesting) { flurryPose = false; return; }
            float time = anim.Time;
            float offset = time - curHitAt;
            if (!FlurryCast || offset < -.17f || offset >= .21f)
            {
                if (flurryPose) anim.ClearKnightPose(evaluate: true);
                flurryPose = false;
                return;
            }

            // The authored first marker is still in the coil. Reverse the live slash above the hips
            // across that marker, then blend back into the clip's second swing without moving its clock.
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.17f, -.077f, offset)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.089f, .21f, offset)));
            float strike = techniqueTake.more[0];
            float poseTime = strike + (offset < 0f ?
                Mathf.Lerp(.080f, 0f, Mathf.InverseLerp(-.077f, 0f, offset)) :
                Mathf.Lerp(0f, -.084f, Mathf.InverseLerp(0f, .089f, offset)));
            anim.SetKnightPose(anim.Current, poseTime, weight, evaluate: true);
            var spine = body && body.animator && body.animator.isHuman ? body.animator.GetBoneTransform(HumanBodyBones.Spine) : null;
            if (spine) spine.rotation = Quaternion.AngleAxis(-37f * weight, Vector3.up) * spine.rotation;
            flurryPose = true;
        }

        internal bool TryKnightBlade(out Vector3 grip, out Vector3 tip)
        {
            grip = tip = default;
            if (!body || !body.Held || !body.rightHand) return false;
            if (!sandboxGrip) sandboxGrip = body.GetComponent<TwoHandGrip>();
            if (!sandboxGrip) return false;
            grip = body.rightHand.position;
            tip = sandboxGrip.BladeTip;
            return (tip - grip).sqrMagnitude > .01f;
        }

        void GuideGreatsword()
        {
            if (harvesting)
            {
                if (TryKnightBlade(out var palm, out _))
                {
                    var radial = Vector3.ProjectOnPlane(palm - transform.position, Vector3.up);
                    var outward = radial.sqrMagnitude > .09f ? radial.normalized : body.transform.forward;
                    sandboxGrip.AimBlade(outward, 1f);
                }
                return;
            }
            if (!anim.InAction || !body) return;
            if (!sandboxGrip) sandboxGrip = body.GetComponent<TwoHandGrip>();
            if (!sandboxGrip) return;
            if (state == State.Dodge)
            {
                // An unarmed roll can sweep a long blade under the floor. Tuck it outboard
                // as the right wrist drops, with the off hand following the same hilt.
                float clearance = sandboxGrip.BladeTip.y - transform.position.y;
                float tuck = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 0f, clearance));
                sandboxGrip.AimBlade((transform.right + Vector3.up * .18f).normalized, tuck);
                return;
            }
            if (!TechniqueCast || castSkill.def.id != "markingthrust") return;
            float offset = anim.Time - curHitAt;
            const float approach = -.11f, follow = .15f;
            if (offset <= approach || offset >= follow) return;
            float strength = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(approach, -.018f, offset)) *
                Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.033f, follow, offset));
            sandboxGrip.AimBlade(castAim, strength);
        }

        void TickBladeEffects()
        {
            if (storePose) return;
            PoseFirstFlurryCut();
            GuideGreatsword();
            // Evaluate against the pose Unity just produced, before sampling or drawing either cut.
            AdvanceFlurryContacts();
            techniqueBladeFx?.Tick(this);
#if GM_SANDBOX
            SandboxArena.Current?.RecordKnightBladeFrame(this, FlurryCast, harvesting);
#endif
            harvestBladeFx?.Tick(this, harvest: true);
        }

        internal void ShowCleaveTrail(string key, Vector3 origin, Vector3 aim, float reach, float angle)
            => AtWeaponContact(_ =>
            {
                FxPool.PlayKnightArc("cleave-contact", origin + Vector3.up * 1.02f, Quaternion.LookRotation(aim), reach,
                    angle, techniqueBladeFx.SwingDirection(), .22f,
                    new Color(1.45f, 1.45f, 1.33f), new Color(.55f, .62f, .62f), new Color(.05f, .06f, .07f), source: key);
                techniqueBladeFx.Trail(key, reach, .26f, .48f, TrailInk.Steel);
            });

        internal void ShowHarvestTrail(float reach)
        {
            harvestBladeFx ??= new TechniqueBladeFx();
            harvestBladeFx.Begin(this, reach);
        }

        void ClearBladeEffects()
        {
            techniqueBladeFx?.Clear();
            harvestBladeFx?.Clear();
            flurryCut = null;
        }

        internal float PreviousTechniqueHit { get; private set; } = float.NegativeInfinity;
        internal void TechniqueLanded()
        {
            PreviousTechniqueHit = Time.time;
            nextTechnique = Time.time + 1.2f;
        }

        bool TryStartTechnique()
        {
            var s = queuedTechnique;
            if (s == null) return false;
            bool audition = false;
#if GM_SANDBOX
            audition = s == sandboxRequest;
#endif
            if ((!audition && Time.time < nextTechnique) || Time.time < afterRoll || state == State.Dodge) return false;
            queuedTechnique = null;
#if GM_SANDBOX
            sandboxRequest = null;
            reportedWait = null;
#endif
            if (!Horde.I) { SandboxCastTrace.Skip(s.def.id, "No foes available", nameof(TryStartTechnique)); return false; }
            bool auto = AutomaticSkillTick;
            AutomaticSkillTick = true;
            try
            {
                if (TryCastTechnique(s, audition)) return true;
                if (audition || Battle.Build == null) return false;
                // Targets can change between the scan and this animation window.
                Techniques.Scan(this, except: s);
                while ((s = Techniques.TakeOldestReady()) != null)
                    if (TryCastTechnique(s, false)) return true;
                return false;
            }
            finally { AutomaticSkillTick = auto; }
        }

        bool TryCastTechnique(OwnedSkill s, bool audition) => TryCastTechnique(s, audition, storeCast: false, out _);

        bool TryCastTechnique(OwnedSkill s, bool audition, bool storeCast, out string reason)
        {
            reason = null;
            if (!Techniques.IsEquipped(s))
            {
                reason = "skill is no longer equipped or the Knight technique lane is disabled";
                SandboxCastTrace.Skip(s.def.id, "Skill no longer held", nameof(TryCastTechnique));
                return false;
            }
            if (!audition && !storeCast && s.cd > 0)
            {
                reason = "skill is on cooldown";
                SandboxCastTrace.Skip(s.def.id, "On cooldown", nameof(TryCastTechnique));
                return false;
            }
            if (!Techniques.TryTake(s, out var take, casting: true))
            {
                reason = $"weapon {Weapons.Current} has no clip for this skill in GMCoreLibrary";
                return false;
            }
            if (storeCast && !Horde.I)
            {
                reason = "battle horde is unavailable";
                return false;
            }
            Vector3 dir, destination;
#if GM_SANDBOX
            if (audition && SandboxArena.Current &&
                SandboxArena.Current.TryForkPlayAim(s, out dir, out destination))
            {
                if (s.def.id == "headsmansleap")
                {
                    destination = ForkPlayLeapPoint(destination, dir);
                    dir = Flat(destination - transform.position, dir);
                }
            }
            else
#endif
            if (!Techniques.Aim(this, s, out dir, out destination, casting: true, storeCast: storeCast))
            {
                reason = s.def.id == "headsmansleap" ? "no clear landing ahead" : "no eligible target in reach";
                return false;
            }
            leapStart = transform.position; leapEnd = destination;
            aim = castAim = dir; castSkill = s; castOpenHand = false;
            techniqueTake = take;
            var rule = Techniques.For(s);
            techniqueHoldUntil = 0;
            float delay = rule.plant > 0 ? rule.plant * .8f : s.def.id == "headsmansleap" ? rule.leap.travel : Mathf.Min(.48f, take.hit - take.from);
            if (take.more.Length > 0) delay = take.hit - take.from; // 1x over both authored cuts.
            if (!StartAttack(State.Cast, take.key, delay, contact: take.hit, from: take.from))
            {
                techniqueTake = null;
                castSkill = null;
                reason = "could not play clip " + take.key;
                return false;
            }
            if (storeCast && s.cd > 0f)
                Debug.Log($"[StoreShots] {s.def.id} started with {s.cd:0.00}s of cooldown remaining.");
            techniqueBladeFx ??= new TechniqueBladeFx();
            nextFlurryTrace = 0;
            techniqueBladeFx.Begin(this);
            SandboxCastTrace.FxTiming(s.def.id, "cast_start", take.key, anim.Time, curHitAt, preSpeed);
            Techniques.CastStarted(s);
            s.cd = s.lastCdTotal = SkillTracks.Every(s);
            nextTechnique = Time.time + 1.2f;
            if (s.def.id == "headsmansleap")
                Techniques.Sound(s.def.id, leapStart, "swing");
            AutoPilotStep8Knight.CastStarted(this, s);
            return true;
        }

        // As with the greatsword's regular trail, the strip is built from the held mesh's
        // path. The clip clock bounds the samples, so trim, playback speed and hit-stop
        // affect the weapon and the leading edge together.
        sealed class TechniqueBladeFx
        {
            const float Lookback = .24f;
            static readonly int Arc = Shader.PropertyToID("_ArcDeg"), Direction = Shader.PropertyToID("_Dir"),
                Inner = Shader.PropertyToID("_Inner"), Core = Shader.PropertyToID("_ColorCore"),
                Mid = Shader.PropertyToID("_ColorMid"), Edge = Shader.PropertyToID("_ColorEdge");
            readonly List<(float time, Vector3 center, Vector3 inner, Vector3 outer)> samples = new();
            readonly List<(float time, Vector3 center, Vector3 inner, Vector3 outer)> trail = new();
            readonly List<Action<WeaponContact>> contacts = new();
            readonly MaterialPropertyBlock properties = new();
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly List<Color> colors = new();
            readonly List<int> triangles = new();
            Mesh mesh;
            MeshRenderer renderer;
            string trailKey;
            internal string StoreLiveTrail => renderer && renderer.enabled ? trailKey : null;
            GameObject held;
            Vector3 hiltLocal, headLocal;
            float castStart, reach, trailStart, trailCast, trailContactTime, fade, thickness, harvestReach, reachScale;
            bool harvestPending, fullBlade;

            internal void Begin(Hero hero, float spinReach = 0f)
            {
                FlushContacts();
                samples.Clear();
                castStart = hero.atkStart;
                harvestReach = spinReach;
                harvestPending = spinReach > 0f;
                SetWeapon(hero);
                if (harvestPending) Sample(hero, 0f, harvest: true);
            }

            internal void Contact(Action<WeaponContact> effect) => contacts.Add(effect);

            internal void KnightCut(Hero hero, float contact, float visualReach) => KnightFx.FlurryCut(hero, castStart, contact, visualReach, samples);

            internal bool Trail(string key, float radius, float seconds, float width, TrailInk ink, bool fullBlade = false)
            {
                if (samples.Count < 2 || !PrepareRenderer(key, ink, out var source)) return false;
            trailKey = key;
                reach = radius;
                this.fullBlade = fullBlade;
                trailStart = Time.time;
                trailCast = castStart;
                fade = seconds;
                thickness = width;
                trail.Clear();
                trail.AddRange(samples);
                trailContactTime = trail[trail.Count - 1].time;
                reachScale = 1f;
                if (!fullBlade) FitReach();
                renderer.enabled = true;
                Draw(0f);
#if GM_SANDBOX
                SandboxArena.Current?.RecordFxTrace(key, source, renderer.sharedMaterial);
#endif
                return true;
            }

            void SetWeapon(Hero hero)
            {
                var weapon = hero.body ? hero.body.Held : null;
                if (weapon == held) return;
                held = null;
                if (!weapon || !hero.body.rightHand) return;
                var root = weapon.transform;
                Bounds bounds = default;
                bool found = false;
                foreach (var part in weapon.GetComponentsInChildren<MeshFilter>())
                {
                    if (!part.sharedMesh) continue;
                    var local = root.worldToLocalMatrix * part.transform.localToWorldMatrix;
                    var box = part.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = new((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                        var p = local.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, corner));
                        if (found) bounds.Encapsulate(p);
                        else { bounds = new Bounds(p, Vector3.zero); found = true; }
                    }
                }
                if (!found) return;
                var size = bounds.size;
                int axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
                var a = bounds.center; var b = a;
                a[axis] = bounds.min[axis]; b[axis] = bounds.max[axis];
                var hand = root.InverseTransformPoint(hero.body.rightHand.position);
                bool aNear = (a - hand).sqrMagnitude < (b - hand).sqrMagnitude;
                hiltLocal = aNear ? a : b;
                headLocal = aNear ? b : a;
                held = weapon;
            }

            internal void Tick(Hero hero, bool harvest = false)
            {
                if (harvest)
                {
                    if (hero.spinT >= 0f) Sample(hero, hero.spinT, harvest: true);
                    if (harvestPending && samples.Count >= 2)
                    {
                        Trail("swing_greatsword", harvestReach, .45f, .63f, TrailInk.Wine);
                        harvestPending = false;
                    }
                }
                else if (hero.atkStart == castStart && (hero.TechniqueCast || hero.state == State.Attack) && hero.anim.InAction)
                    Sample(hero, hero.anim.Time, harvest: false);

                if (renderer && renderer.enabled)
                {
                    float age = (Time.time - trailStart) / fade;
                    if (age >= 1f) renderer.enabled = false;
                    else Draw(age);
                }
                FlushContacts();
            }

            void FlushContacts()
            {
                if (contacts.Count == 0) return;
                WeaponContact pose = default;
                if (samples.Count > 0)
                {
                    var latest = samples[samples.Count - 1];
                    pose = new WeaponContact(latest.outer);
                }
                foreach (var effect in contacts) effect(pose);
                contacts.Clear();
            }

            void Sample(Hero hero, float time, bool harvest)
            {
                if (!held || !hero.body || held != hero.body.Held) return;
                var weapon = held.transform;
                var head = weapon.TransformPoint(headLocal);
                var hilt = weapon.TransformPoint(hiltLocal);
                if (hero.FlurryCast && hero.TryKnightBlade(out var grip, out var tip))
                {
                    hilt = grip;
                    head = tip;
                }
                if (samples.Count > 0)
                {
                    var last = samples[samples.Count - 1];
                    if (time <= last.time) return;
                    if ((head - last.outer).sqrMagnitude <= .000004f) return;
                }
                // The spin and each clip keep only the preceding part of this swing.
                float lookback = harvest ? .14f : Lookback;
                while (samples.Count > 2 && samples[0].time < time - lookback) samples.RemoveAt(0);
                var sample = (time, center: hero.transform.position, inner: hilt, outer: head);
                samples.Add(sample);
                if (renderer && renderer.enabled && trailCast == castStart &&
                    time > trail[trail.Count - 1].time && (harvest || time <= trailContactTime + .095f))
                {
                    if (harvest)
                        while (trail.Count > 1 && trail[0].time < time - lookback) trail.RemoveAt(0);
                    trail.Add(sample);
                    if (harvest) FitReach();
                }
            }

            bool PrepareRenderer(string key, TrailInk ink, out GameObject source)
            {
                source = Library.Fx(key);
                var material = SwingMaterial(source);
                if (!material && key != BladeTrailSource)
                {
                    source = Library.Fx(BladeTrailSource);
                    material = SwingMaterial(source);
                }
                if (!material) return false;
                if (!renderer)
                {
                    var go = new GameObject("Technique Blade Trail");
                    mesh = new Mesh { name = "Technique Blade Trail" };
                    mesh.MarkDynamic();
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    renderer = go.AddComponent<MeshRenderer>();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                renderer.sharedMaterial = material;
                properties.Clear();
                properties.SetFloat(Arc, 360f);
                properties.SetFloat(Direction, 1f); // UV.x is sample order, so either swing direction advances forward in the shader.
                properties.SetFloat(Inner, .44f);
                if (ink == TrailInk.Frost)
                {
                    properties.SetColor(Core, fullBlade ? new Color(1.25f, 2.45f, 3.2f) : new Color(.62f, 1.17f, 1.65f));
                    properties.SetColor(Mid, fullBlade ? new Color(.26f, .82f, 1.4f) : new Color(.16f, .47f, .78f));
                    properties.SetColor(Edge, new Color(.025f, .075f, .13f));
                }
                if (ink == TrailInk.Wine)
                {
                    properties.SetColor(Core, new Color(1.55f, .27f, .40f));
                    properties.SetColor(Mid, new Color(.78f, .073f, .16f));
                    properties.SetColor(Edge, new Color(.045f, .006f, .016f));
                }
                renderer.SetPropertyBlock(properties);
                return true;
            }

            static Material SwingMaterial(GameObject prefab)
            {
                if (!prefab) return null;
                foreach (var part in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    var material = part.sharedMaterial;
                    if (material && material.shader && material.shader.name == "Gravemarch/FX/Swing") return material;
                }
                return null;
            }

            void Draw(float age)
            {
                vertices.Clear(); uv.Clear(); colors.Clear(); triangles.Clear();
                float first = trail[0].time, span = trail[trail.Count - 1].time - first;
                var color = new Color(1f, 1f, 0f, 1f - age);
                for (int i = 0; i < trail.Count; i++)
                {
                    var sample = trail[i];
                    var head = fullBlade ? sample.outer : HeadWithinReach(sample.center, sample.outer);
                    var blade = (sample.inner - sample.outer).normalized;
                    var tangent = trail[Mathf.Min(i + 1, trail.Count - 1)].outer - trail[Mathf.Max(0, i - 1)].outer;
                    // On a straight thrust the weapon axis and path can coincide. Give the strip width across the path.
                    if (Mathf.Abs(Vector3.Dot(blade, tangent.normalized)) > .94f)
                    {
                        var across = Vector3.Cross(Vector3.up, tangent);
                        blade = across.sqrMagnitude > .000004f ? across.normalized : Vector3.right;
                    }
                    float width = fullBlade ? Vector3.Distance(sample.inner, sample.outer) * thickness : thickness;
                    AddStripPair(head + blade * width, head, (sample.time - first) / span, color, i > 0);
                }

                mesh.Clear();
                mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
            }

            internal float SwingDirection()
            {
                float turn = 0f;
                for (int i = 1; i < samples.Count; i++)
                {
                    var a = samples[i - 1];
                    var b = samples[i];
                    turn += Vector3.Cross(a.outer - a.center, b.outer - b.center).y;
                }
                return turn < 0f ? -1f : 1f;
            }

            void FitReach()
            {
                float furthest = 0f;
                foreach (var sample in trail)
                {
                    var offset = sample.outer - sample.center;
                    offset.y = 0f;
                    furthest = Mathf.Max(furthest, offset.sqrMagnitude);
                }
                if (furthest > .01f) reachScale = reach / Mathf.Sqrt(furthest);
            }

            Vector3 HeadWithinReach(Vector3 center, Vector3 head)
            {
                var offset = head - center;
                offset.y = 0f;
                var capped = center + Vector3.ClampMagnitude(offset * reachScale, reach);
                capped.y = head.y;
                return capped;
            }

            void AddStripPair(Vector3 inner, Vector3 outer, float along, Color color, bool join)
            {
                vertices.Add(inner); vertices.Add(outer);
                uv.Add(new Vector2(along, .3f)); uv.Add(new Vector2(along, 1f));
                colors.Add(color); colors.Add(color);
                if (!join) return;
                int a = vertices.Count - 4;
                triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 3);
                triangles.Add(a); triangles.Add(a + 3); triangles.Add(a + 2);
            }

            internal void Clear()
            {
                samples.Clear();
                trail.Clear();
                contacts.Clear();
                harvestPending = false;
                if (renderer) renderer.enabled = false;
            }

            internal void Dispose()
            {
                if (renderer) UnityEngine.Object.Destroy(renderer.gameObject);
                if (mesh) UnityEngine.Object.Destroy(mesh);
            }
        }

        void RefundTechnique(string reason)
        {
#if GM_SANDBOX
            if (queuedTechnique != null) SandboxCastTrace.Skip(queuedTechnique.def.id, "Interrupted by " + reason, "RefundTechnique/queued");
            sandboxRequest = null;
            reportedWait = null;
#endif
            flurryCut = null;
            if (TechniqueCast && !fired)
            {
                castSkill.cd = 0;
                nextTechnique = 0f;
                SandboxCastTrace.Skip(castSkill.def.id, "Interrupted by " + reason, "RefundTechnique/before contact");
                AutoPilotStep8Knight.Refunded(this, castSkill, reason);
            }
            techniqueTake = null; queuedTechnique = null;
        }

        internal bool LeapTarget(List<Enemy> near, Techniques.Rule rule, out Vector3 landing)
        {
            var from = transform.position;
            var direction = Flat(intent.move, transform.forward);
            landing = from;
            int best = 0;
            var skill = Battle.Build?.Owned("headsmansleap");
            float far = Techniques.LeapFar(skill);
            float nearSq = rule.leap.minimum * rule.leap.minimum, farSq = far * far;
            float facing = Mathf.Cos(rule.leap.halfAngle * Mathf.Deg2Rad);
            var grid = Battle.I.nav;
            if (grid == null) return false;
            bool chooseHead = Forks.A(skill) && Forks.Has("headsmansleap.a.chosenhead");
            Enemy chosen = null;
            Vector3 chosenPoint = from;
            leapCrowd.Clear();
            foreach (var e in near)
            {
                var d = e.Pos - from; d.y = 0;
                if (!Techniques.Targetable(e) || d.sqrMagnitude < nearSq ||
                    d.sqrMagnitude > farSq || Vector3.Dot(direction, d.normalized) < facing) continue;
                var point = e.Pos;
                leapCrowd.Add(point);
                if (!chooseHead || !e.Cursed) continue;
                bool priority = Techniques.CaptainOrLord(e);
                bool chosenPriority = chosen && Techniques.CaptainOrLord(chosen);
                if (chosen && (!priority && chosenPriority || priority == chosenPriority && e.hp <= chosen.hp)) continue;
                if (!LegalLanding(ref point)) continue;
                chosen = e;
                chosenPoint = point;
            }
            if (chosen) { landing = chosenPoint; return true; }
            foreach (var centre in leapCrowd)
            {
                Vector3 sum = Vector3.zero; int n = 0;
                foreach (var other in leapCrowd)
                    if ((other - centre).sqrMagnitude <= rule.reach * rule.reach) { sum += other; n++; }
                if (n <= best) continue;
                var point = sum / n;
                // A group's midpoint may be obstructed even when its anchor is reachable.
                if (!LegalLanding(ref point))
                {
                    point = centre;
                    if (n == 1 || !LegalLanding(ref point)) continue;
                }
                best = n; landing = point;
            }
            return best > 0;

            bool LegalLanding(ref Vector3 point)
            {
                if (grid.IsWalk(point)) point.y = grid.Height(point, from.y);
                else if (!grid.Snap(point, 1f, out point)) return false;
                var delta = point - from; delta.y = 0;
                return delta.sqrMagnitude >= nearSq && delta.sqrMagnitude <= farSq &&
                    Vector3.Dot(direction, delta.normalized) >= facing && LeapClear(from, point, grid);
            }
        }
        readonly List<Vector3> leapCrowd = new();
        float forkLeapStart = float.NegativeInfinity;

        bool LeapClear(Vector3 from, Vector3 to, NavGrid grid)
        {
            Vector3 offset = to - RingCentre; offset.y = 0;
            if (RingActive && offset.magnitude > RingRadius - cc.radius) return false;
            if (!grid.IsWalk(to) || !grid.Clear(from, to)) return false;
            Vector3 delta = to - from;
            if (Physics.CapsuleCast(from + Vector3.up * .65f, from + Vector3.up * 1.6f,
                cc.radius, delta.normalized, delta.magnitude, Horde.GroundMask, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }
        bool AdvanceLeap(bool contact)
        {
            var grid = Battle.I.nav;
            bool canLand = grid != null && LeapClear(transform.position, leapEnd, grid);
#if GM_SANDBOX
            // If terrain blocks every forward landing, show the strike at the hero's feet.
            if (SandboxArena.Current && SandboxArena.Current.TryForkPlayAim(castSkill, out _, out _) &&
                (transform.position - leapEnd).sqrMagnitude < .01f) canLand = true;
#endif
            if (!canLand)
            {
                RefundTechnique("ground");
                ToFree(.1f);
                return false;
            }
            float travel = Techniques.For(castSkill).leap.travel;
            bool longLeap = Forks.B(castSkill);
            bool protectedLeap = longLeap && Forks.Has("headsmansleap.b.untouchable");
            if (longLeap && forkLeapStart != atkStart)
            {
                forkLeapStart = atkStart;
                float cooldown = Techniques.LeapCooldown(castSkill);
                castSkill.cd = Mathf.Max(0f, castSkill.cd - (castSkill.lastCdTotal - cooldown));
                castSkill.lastCdTotal = cooldown;
                if (protectedLeap) Forks.Untouchable("leap", travel + Techniques.LeapProtectionTail);
            }
            float k = contact ? 1f : Mathf.Clamp01((Time.time - atkStart) / travel);
            var p = Vector3.Lerp(leapStart, leapEnd, Mathf.SmoothStep(0, 1, k));
            if (grid != null) p.y = grid.Height(p, transform.position.y);
            cc.enabled = false; transform.position = p; cc.enabled = true; yVel = 0;
            if (contact)
            {
                if (longLeap)
                {
                    KnightFxFork.BeginCast3(this, castSkill, p);
                    if (protectedLeap) Forks.Untouchable("leap", Techniques.LeapProtectionTail);
                }
                else KnightEffects.LeapTrail(leapStart, p, castAim);
            }
            return true;
        }

        bool PlantingCast => castSkill != null && Techniques.Owns(castSkill.def.id) && Techniques.For(castSkill).plant > 0;
        bool TechniquePlanted => TechniqueCast && PlantingCast && stateT < Techniques.For(castSkill).plant;
        bool HoldTechniquePose => TechniqueCast && (TechniquePlanted || fired && Time.time < techniqueHoldUntil);
        float techniqueHoldUntil;
        internal void HoldTechnique(float seconds) => techniqueHoldUntil = Time.time + seconds;
        internal Techniques.Take CurrentTake => techniqueTake;
        internal float TechniqueSpeedAfter => postSpeed;
        internal float TechniqueFrameStep => Time.deltaTime * preSpeed;

        void FollowFlurry()
        {
            if (!TechniqueCast || !fired || techniqueTake.then == null) return;
            var clip = Library.AnimClip(techniqueTake.then);
            if (anim.Current != clip) anim.Play(clip, .06f, 1f, Mathf.Max(0, techniqueTake.thenHit - Techniques.For(castSkill).flurry.interval));
        }

        internal void AutomaticTechnique(System.Action work)
        {
            bool save = AutomaticSkillTick;
            AutomaticSkillTick = true;
            try { work(); }
            finally { AutomaticSkillTick = save; }
        }

        internal void GateStance() { stanceOf = null; ApplyStance(); }
        internal void GateSpinTick(float dt) => TickBodySpin(dt);
    }
}
