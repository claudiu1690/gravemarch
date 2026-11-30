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
        TechniqueBladeFx techniqueBladeFx;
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
        internal void HoldTechniqueContact(float seconds, IEnumerable<Enemy> foes)
        {
            anim.HitStop(seconds);
            foreach (var foe in foes) if (foe && foe.anim) foe.anim.HitStop(seconds);
        }

        internal readonly struct WeaponContact
        {
            internal readonly Vector3 head, hilt, travel;
            internal readonly bool valid;
            internal WeaponContact(Vector3 head, Vector3 hilt, Vector3 travel)
            { this.head = head; this.hilt = hilt; this.travel = travel; valid = true; }
        }

        internal void AtWeaponContact(Action<WeaponContact> effect)
        {
            techniqueBladeFx ??= new TechniqueBladeFx();
            techniqueBladeFx.Contact(effect);
        }

        internal void ShowTechniqueTrail(string id, float reach)
        {
            bool sweep = id == "rimesweep";
            var origin = transform.position;
            var direction = castAim;
            float bladeScale = sweep ? 1f : reach / Techniques.For(castSkill).reach;
            AtWeaponContact(pose =>
            {
                techniqueBladeFx.Trail("t_shatter_chop_primary",
                    sweep ? reach : 0f, sweep ? .30f : .35f, sweep ? .20f : .36f, true, bladeScale);
                KnightEffects.FrostSwing(pose, origin, direction, reach, sweep);
            });
        }

        internal void ShowCleaveTrail(string key, float reach)
            => AtWeaponContact(pose => techniqueBladeFx.Trail(key, reach, .23f, .20f, false));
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

        bool TryCastTechnique(OwnedSkill s, bool audition)
        {
            if (!Techniques.IsEquipped(s)) { SandboxCastTrace.Skip(s.def.id, "Skill no longer held", nameof(TryCastTechnique)); return false; }
            if (!audition && s.cd > 0) { SandboxCastTrace.Skip(s.def.id, "On cooldown", nameof(TryCastTechnique)); return false; }
            if (!Techniques.TryTake(s, out var take, casting: true) || !Techniques.Aim(this, s, out var dir, out var destination, casting: true))
                return false;
            bool great = Weapons.Current == WeaponType.Greatsword;
            leapStart = transform.position; leapEnd = destination;
            aim = castAim = dir; castSkill = s; castOpenHand = false;
            techniqueTake = take;
            var rule = Techniques.For(s);
            techniqueHoldUntil = 0;
            float delay = rule.plant > 0 ? rule.plant * .8f : s.def.id == "headsmansleap" ? rule.leap.travel : Mathf.Min(.48f, take.Contact(great) - take.from);
            if (!StartAttack(State.Cast, take.key, delay, contact: take.Contact(great), from: take.from))
            {
                techniqueTake = null;
                castSkill = null;
                return false;
            }
            techniqueBladeFx ??= new TechniqueBladeFx();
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
            const float Lookback = .18f;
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
            GameObject held;
            Vector3 hiltLocal, headLocal;
            float castStart, reach, trailStart, trailCast, fade, thickness, bladeScale;
            bool straight;
            Vector3 travel;

            internal void Begin(Hero hero)
            {
                FlushContacts();
                samples.Clear();
                travel = Vector3.zero;
                castStart = hero.atkStart;
                SetWeapon(hero);
                Sample(hero, Time.time);
            }

            internal void Contact(Action<WeaponContact> effect) => contacts.Add(effect);

            internal void Trail(string key, float radius, float seconds, float width, bool frost, float bladeScale = 1f)
            {
                if (samples.Count < 2 || !PrepareRenderer(key, frost)) return;
                reach = radius;
                this.bladeScale = bladeScale;
                trailStart = Time.time;
                trailCast = castStart;
                fade = seconds;
                thickness = width;
                trail.Clear();
                trail.AddRange(samples);
                var first = trail[0]; var last = trail[trail.Count - 1];
                var radial = last.outer - last.center; radial.y = 0f;
                var from = first.outer - first.center; from.y = 0f;
                straight = radius > 0f && Vector3.Angle(from, radial) < 8f &&
                    Mathf.Abs(Vector3.Dot(travel, radial.normalized)) > .85f;
                renderer.enabled = true;
                Draw(0f);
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

            internal void Tick(Hero hero)
            {
                if (hero.atkStart == castStart && (hero.TechniqueCast || hero.state == State.Attack) && hero.anim.InAction)
                    Sample(hero, Time.time);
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
                    pose = new WeaponContact(latest.outer, latest.inner, travel);
                }
                foreach (var effect in contacts) effect(pose);
                contacts.Clear();
            }

            void Sample(Hero hero, float time)
            {
                if (!held || !hero.body || held != hero.body.Held) return;
                var weapon = held.transform;
                var head = weapon.TransformPoint(headLocal);
                var hilt = weapon.TransformPoint(hiltLocal);
                if (samples.Count > 0)
                {
                    var last = samples[samples.Count - 1];
                    if (time <= last.time) return;
                    var delta = head - last.outer;
                    if (delta.sqrMagnitude > .000004f) travel = delta.normalized;
                }
                // Retain the visible swing through hit-stop and blend-out.
                while (samples.Count > 1 && samples[1].time < time - Lookback) samples.RemoveAt(0);
                var sample = (time, hero.transform.position, hilt, head);
                samples.Add(sample);
                if (renderer && renderer.enabled && trailCast == castStart && time <= trailStart + .12f)
                    trail.Add(sample);
            }

            bool PrepareRenderer(string key, bool frost)
            {
                var material = SwingMaterial(key);
                if (!material && frost) material = SwingMaterial("t_shatter_chop");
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
                if (frost)
                {
                    properties.SetColor(Core, new Color(.62f, 1.17f, 1.65f));
                    properties.SetColor(Mid, new Color(.16f, .47f, .78f));
                    properties.SetColor(Edge, new Color(.025f, .075f, .13f));
                }
                renderer.SetPropertyBlock(properties);
                return true;
            }

            static Material SwingMaterial(string key)
            {
                var prefab = Library.Fx(key);
                if (!prefab) return null;
                foreach (var part in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    var material = part.sharedMaterial;
                    if (material && material.shader && material.shader.name == "Gravemarch/FX/Swing") return material;
                }
                return null;
            }

            void Draw(float fade)
            {
                vertices.Clear(); uv.Clear(); colors.Clear(); triangles.Clear();
                float first = trail[0].time, span = trail[trail.Count - 1].time - first;
                var color = new Color(1f, 1f, fade * .85f, 1f - fade);
                for (int i = 0; i < trail.Count; i++)
                {
                    var sample = trail[i];
                    float age = (sample.time - first) / span;
                    var outer = sample.inner + (sample.outer - sample.inner) * bladeScale;
                    var inner = Vector3.MoveTowards(outer, sample.inner, thickness);
                    if (reach > 0)
                    {
                        var center = sample.center;
                        center.y = outer.y;
                        var radial = (outer - center).normalized;
                        outer = center + radial * reach;
                        inner = center + radial * Mathf.Max(.6f, reach - thickness);
                        if (straight)
                        {
                            var side = Vector3.Cross(Vector3.up, radial) * (thickness * .5f);
                            var middle = center + radial * Mathf.Lerp(.65f, reach, age);
                            outer = middle + side; inner = middle - side;
                        }
                    }
                    vertices.Add(inner); vertices.Add(outer);
                    uv.Add(new Vector2(age, .3f)); uv.Add(new Vector2(age, 1f));
                    colors.Add(color); colors.Add(color);
                    if (i == 0) continue;
                    int a = 2 * (i - 1);
                    triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 3);
                    triangles.Add(a); triangles.Add(a + 3); triangles.Add(a + 2);
                }
                mesh.Clear();
                mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
            }

            internal void Clear()
            {
                samples.Clear();
                trail.Clear();
                contacts.Clear();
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
            if (TechniqueCast && !fired)
            {
                castSkill.cd = 0;
                nextTechnique = 0f;
                SandboxCastTrace.Skip(castSkill.def.id, "Interrupted by " + reason, "RefundTechnique/before contact");
                AutoPilotStep8Knight.Refunded(this, castSkill, reason);
            }
            techniqueTake = null; queuedTechnique = null;
        }

        // The body stays hittable throughout. NavGrid handles static ground; the
        // capsule sweep also catches closed rune walls installed after the grid bake.
        internal bool LeapTarget(List<Enemy> near, Techniques.Rule rule, out Vector3 landing)
        {
            var from = transform.position;
            var direction = Flat(intent.move, transform.forward);
            landing = from;
            int best = 0;
            float nearSq = rule.leap.minimum * rule.leap.minimum, farSq = rule.trigger * rule.trigger;
            float facing = Mathf.Cos(rule.leap.halfAngle * Mathf.Deg2Rad);
            var grid = Battle.I.nav;
            if (grid == null) return false;
            leapCrowd.Clear();
            foreach (var e in near)
            {
                var d = e.Pos - from; d.y = 0;
                if (Techniques.Targetable(e) && d.sqrMagnitude >= nearSq &&
                    d.sqrMagnitude <= farSq && Vector3.Dot(direction, d.normalized) >= facing) leapCrowd.Add(e.Pos);
            }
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

        bool LeapClear(Vector3 from, Vector3 to, NavGrid grid)
        {
            Vector3 offset = to - RingCentre; offset.y = 0;
            if (RingActive && offset.magnitude > RingRadius - cc.radius) return false;
            if (!grid.IsWalk(to) || !grid.Clear(from, to)) return false;
            Vector3 delta = to - from;
            if (Physics.CapsuleCast(from + Vector3.up * .65f, from + Vector3.up * 1.6f,
                cc.radius, delta.normalized, delta.magnitude, Horde.GroundMask, QueryTriggerInteraction.Ignore)) return false;
            if (!Battle.I.march) return true;
            var route = Battle.I.route;
            for (int i = 0, steps = Mathf.CeilToInt(delta.magnitude / .5f); i <= steps; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)Mathf.Max(1, steps));
                bool onRoad = false;
                for (int j = 1; j < route.Length && !onRoad; j++)
                {
                    var a = route[j-1]; var ab = route[j] - a; ab.y = 0;
                    var ap = p - a; ap.y = 0;
                    var lateral = ap - ab * Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
                    onRoad = lateral.magnitude <= 5.5f - cc.radius;
                }
                if (!onRoad) return false;
            }
            return true;
        }

        bool AdvanceLeap(bool contact)
        {
            var grid = Battle.I.nav;
            if (grid == null || !LeapClear(transform.position, leapEnd, grid))
            {
                RefundTechnique("ground");
                ToFree(.1f);
                return false;
            }
            float k = contact ? 1f : Mathf.Clamp01((Time.time - atkStart) / Techniques.For(castSkill).leap.travel);
            var p = Vector3.Lerp(leapStart, leapEnd, Mathf.SmoothStep(0, 1, k));
            p.y = grid.Height(p, transform.position.y);
            cc.enabled = false; transform.position = p; cc.enabled = true; yVel = 0;
            if (contact) KnightEffects.LeapTrail(leapStart, p, castAim);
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
