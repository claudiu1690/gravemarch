#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        static readonly string[] ReviewSides = { "base", "A", "B" };
        const int ReviewWidth = 1920, ReviewHeight = 1080;
        const int ReviewStills = 3;
        // Use the live Camera C rig at its chase framing, inside the gameplay zoom range.
        const float ReviewChaseZoom = .4f;
        const float CryFirstKillAt = .24f, CrySecondKillAt = .95f, CryBreathStillDelay = .10f;
        const string SunderingAuditLog = "sunder_audition.log";
        const float SunderingFollowThrough = .46f; // The 6 m wave has just reached the far end of the lane.
        internal KnightFxSources.Source SunderingAuditionSource { get; private set; }
        readonly List<(ForkArtLane2 art, int version, double spawned, float life, Vector3 position)> sunderingSections = new();
        Vector3 forkReviewMove;
        internal bool DemonstratingSecondWard => reviewCast is { skill: "bulwark", side: ForkSide.A };

        readonly struct ForkReviewCue
        {
            internal readonly string key;
            internal readonly float action, followThrough;
            internal readonly int occurrence;

            internal ForkReviewCue(string key, float action, float followThrough, int occurrence = 1)
            {
                this.key = key;
                this.action = action;
                this.followThrough = followThrough;
                this.occurrence = occurrence;
            }

            internal float Offset(int still) => still == 0 ? 0f : still == 1 ? action : followThrough;
        }

        static ForkReviewCue ReviewCue(string skill, ForkSide side) => (skill, side) switch
        {
            // Some sides reuse a base asset. Observe the specific play within the cast:
            // Avalanche's follow-up spray, Bloodlust's kill breath, and the second Quake crack.
            ("cleave", ForkSide.A) => new("cleave.primary", .08f, .19f),
            ("cleave", ForkSide.B) => new(KnightFxFork.Sundering, .13f, .31f),
            ("harvest", ForkSide.A) => new("harvest.a.drag", .13f, .26f),
            ("harvest", ForkSide.B) => new("harvest.b.blade", .23f, .66f),
            ("rimesweep", ForkSide.A) => new("rimesweep.ground", .12f, .55f),
            ("rimesweep", ForkSide.B) => new("rimesweep.b.trail", .16f, .35f),
            ("shatterblow", ForkSide.A) => new("shatterblow.a.snap", .08f, .19f),
            ("shatterblow", ForkSide.B) => new("shatterblow.b.spray", .12f, .29f, occurrence: 2),
            ("rimestomp", ForkSide.A) => new("rimestomp.a.pillar", .14f, .32f),
            ("rimestomp", ForkSide.B) => new("rimestomp.b.road", .30f, 1.17f),
            ("markingthrust", ForkSide.A) => new("markingthrust.a.star", .08f, .22f),
            ("markingthrust", ForkSide.B) => new("markingthrust.b.soot", .17f, 2.5f),
            ("headsmansleap", ForkSide.A) => new("headsmansleap.a.cut", .24f, .59f),
            ("headsmansleap", ForkSide.B) => new("headsmansleap.b.dust", .18f, .43f),
            ("doomingblow", ForkSide.A) => new("doomingblow.spread", .13f, .38f),
            ("doomingblow", ForkSide.B) => new("doomingblow.b.cut", .13f, .28f, occurrence: 2),
            ("rendingflurry", ForkSide.A) => new("rendingflurry.a.spatter", .11f, .46f),
            ("rendingflurry", ForkSide.B) => new("rendingflurry.b.cut", .10f, .48f),
            ("gravecircle", ForkSide.A) => new("gravecircle.a.pulse", .15f, .44f),
            ("gravecircle", ForkSide.B) => new("gravecircle.b.rim", .30f, .90f),
            ("warcry", ForkSide.A) => new("warcry.a.flame", CryFirstKillAt + CryBreathStillDelay,
                CrySecondKillAt + CryBreathStillDelay, occurrence: 2),
            ("warcry", ForkSide.B) => new("warcry.b.streaks", .13f, .29f),
            ("warcry", ForkSide.None) => new(null, .24f, .43f),
            ("bonebreaker", ForkSide.A) => new("bonebreaker.a.land", .13f, .32f),
            ("bonebreaker", ForkSide.B) => new("bonebreaker.b.needles", .12f, .28f),
            ("gravequake", ForkSide.A) => new("gravequake.ground", .14f, .32f, occurrence: 2),
            ("gravequake", ForkSide.B) => new("gravequake.b.spikes", .36f, .88f),
            ("bulwark", ForkSide.A) => new("bulwark.a.plate", .30f, .52f),
            ("bulwark", ForkSide.B) => new("bulwark.b.shock", .13f, .33f),
            ("aegis", ForkSide.A) => new("aegis.a.seep", .11f, .29f),
            ("aegis", ForkSide.B) => new("aegis.b.thickshell", .16f, .48f),
            (_, ForkSide.None) => new(null, .11f, .26f),
            _ => throw new InvalidOperationException($"Missing fork review cue for {skill} {side}.")
        };

        sealed class ForkReviewCast
        {
            internal readonly string skill, stem;
            internal readonly ForkSide side;
            internal readonly ForkReviewCue cue;
            internal readonly double started = Time.timeAsDouble;
            internal double contact = double.NaN;
            internal double abilityAt = double.NaN, flashAt = double.NaN;
            internal int hits, frames, crowd, requests, weaponContacts, setupKills;
            internal double frameTotal, frameMax;
            internal string skip;
            int inspected, matching;
            internal readonly List<(string key, double time)> effects = new();
            readonly int weaponLimit;

            internal ForkReviewCast(string skill, ForkSide side, int crowd, int weaponLimit = 9)
            {
                this.skill = skill;
                this.side = side;
                this.crowd = crowd;
                this.weaponLimit = weaponLimit;
                stem = skill + "_" + ReviewSides[(int)side];
                cue = ReviewCue(skill, side);
            }

            internal void Contact(string id)
            {
                if (skill == "cleave" && id == "weapon")
                {
                    weaponContacts++;
                    if (side != ForkSide.None || weaponContacts < 3) return;
                }
                else if (id != skill) return;
                if (!double.IsNaN(abilityAt)) return;
                abilityAt = Time.timeAsDouble;
                if (side == ForkSide.None) contact = abilityAt;
            }

            internal bool WantsWeapon =>
                skill == "cleave" && requests > 0 && double.IsNaN(contact) && weaponContacts < weaponLimit;

            internal void ObserveEffects()
            {
                if (side == ForkSide.None || !double.IsNaN(contact)) return;
                while (inspected < effects.Count)
                {
                    var (key, time) = effects[inspected++];
                    if (key != cue.key || ++matching != cue.occurrence) continue;
                    contact = time;
                    return;
                }
            }

            internal void Request()
            {
                requests++;
                abilityAt = double.NaN;
                setupKills = 0;
                inspected = effects.Count;
                matching = 0;
            }

            internal void Frame(double milliseconds)
            {
                frames++;
                frameTotal += milliseconds;
                frameMax = Math.Max(frameMax, milliseconds);
            }

            internal bool Passed(int shots) =>
                shots == ReviewStills && (side == ForkSide.None || !double.IsNaN(flashAt)) &&
                (skill != "doomingblow" || side != ForkSide.B || effects.Count(fx => fx.key == cue.key) >= 1) &&
                (skill != "warcry" || side != ForkSide.A ||
                    setupKills >= 2 && effects.Count(fx => fx.key == cue.key && fx.time > abilityAt) >= 2);

            internal void Write(StreamWriter log, float damage, int shots)
            {
                string result = Passed(shots) ? "PASS" : "FAIL";
                log.WriteLine(FormattableString.Invariant(
                    $"{stem} result={result} hits={hits} damage={damage:F2} crowd={crowd} requests={requests} weapon_contacts={weaponContacts} setup_kills={setupKills} frames={frames} mean_frame_ms={frameTotal / Math.Max(1, frames):F2} max_frame_ms={frameMax:F2} stills={shots + (shots > 0 ? 1 : 0)}"));
                if (side != ForkSide.None)
                {
                    string fired = double.IsNaN(contact) ? "missing" : FormattableString.Invariant($"{(contact - started) * 1000:F1}");
                    string flash = double.IsNaN(flashAt) ? "missing" : FormattableString.Invariant($"{(flashAt - started) * 1000:F1}");
                    log.WriteLine($"  side_fx={cue.key} fired_at_ms={fired} first_flash_at_ms={flash}");
                }
                if (double.IsNaN(contact) && skip != null) log.WriteLine("  last cast skip: " + skip);
                foreach (var (key, time) in effects)
                    log.WriteLine(double.IsNaN(contact)
                        ? FormattableString.Invariant($"  fx {key} cast_ms={(time - started) * 1000:F1} contact_ms=n/a")
                        : FormattableString.Invariant($"  fx {key} contact_ms={(time - contact) * 1000:+0.0;-0.0;0.0}"));
                if (effects.Count == 0) log.WriteLine("  fx none");
            }
        }

        internal static void ForkReviewFailure(string output, Exception error, bool sunderingAudition)
        {
            Debug.LogException(error);
            if (output != null)
            {
                try
                {
                    string name = sunderingAudition ? SunderingAuditLog : "forkreview.log";
                    File.AppendAllText(Path.Combine(output, name), "\nFAILED " + error + "\n");
                }
                catch (Exception writeError) when (writeError is IOException or UnauthorizedAccessException)
                { Debug.LogException(writeError); }
            }
            Application.Quit(2);
        }

        IEnumerator RunForkReview(bool sunderingAudition)
        {
            using var steps = sunderingAudition ? SunderingAuditionSteps() : ForkReviewSteps();
            int exit;
            while (true)
            {
                object step;
                try
                {
                    if (!steps.MoveNext()) { exit = reviewFailures == 0 ? 0 : 1; break; }
                    step = steps.Current;
                }
                catch (Exception e)
                {
                    ForkReviewFailure(forkReviewOutput, e, sunderingAudition);
                    yield break;
                }
                yield return step;
            }
            Application.Quit(exit);
        }

        int reviewFailures;

        IEnumerator<object> SunderingAuditionSteps()
        {
            var rig = CameraRig.I;
            var hero = Hero.I;
            var start = hero.transform.position;
            var facing = hero.transform.rotation;
            var oldZoom = rig.zoomTarget;
            var oldShoulder = rig.shoulder;
            var oldCaptureDelta = Time.captureDeltaTime;
            var input = EventSystem.current;
            var endOfFrame = new WaitForEndOfFrame();
            using var log = new StreamWriter(Path.Combine(forkReviewOutput, SunderingAuditLog)) { AutoFlush = true };
            using var capture = new CameraCapture(ReviewWidth, ReviewHeight);
            log.WriteLine("Sundering Blow | Camera C | 2=effect in action, 3=follow-through");
            GameEvents.SkillFired += ReviewAbilityContact;
            if (input) input.enabled = false;
            try
            {
                Time.captureFramerate = 60;
                rig.SetZoom(ReviewChaseZoom, instant: true);
                rig.shoulder = 0f;
                using (var resolution = WaitForReviewResolution())
                    while (resolution.MoveNext()) yield return resolution.Current;

                for (int candidate = 1; candidate <= 4; candidate++)
                {
                    string stem = $"sunder_{candidate}";
                    var source = KnightFx.Source($"sunder_audition_{candidate}");
                    if (source == null || !source.prefab)
                        throw new InvalidOperationException($"Missing Knight sandbox prefab for {stem}.");
                    log.WriteLine($"{stem} {source.path}");

                    battle.ClearForkCrowd();
                    SetForkLoadout("cleave", ForkSide.B);
                    hero.ResetFxTestPosition(start, facing);
                    battle.PrepareSandbox();
                    UnityEngine.Random.InitState(712);
                    int crowd = battle.SpawnForkReviewHorde("cleave", ForkSide.B);
                    rig.SnapBehindTarget();
                    for (int frame = 0; frame < 42; frame++) yield return null;

                    SunderingAuditionSource = source;
                    sunderingSections.Clear();
                    var cast = reviewCast = new ForkReviewCast("cleave", ForkSide.B, crowd, weaponLimit: 3);
                    cast.Request();
                    int shot = 2;
                    int visibleStills = 0;
                    double deadline = Time.timeAsDouble + 8d;
                    while (Time.timeAsDouble < deadline)
                    {
                        Abilities.Tick(hero, Time.deltaTime);
                        yield return endOfFrame;
                        cast.ObserveEffects();
                        double age = Time.timeAsDouble - cast.contact;
                        float offset = shot == 2 ? cast.cue.action : SunderingFollowThrough;
                        if (shot <= 3 && age >= offset - .0001f)
                        {
                            capture.Write(rig.cam, ReviewPath(stem, shot));
                            log.WriteLine(FormattableString.Invariant($"  {stem}_{shot}.png wave_ms={age * 1000:F1}"));
                            if (LogSunderingStill(log, capture, rig.cam) > 0) visibleStills++;
                            shot++;
                        }
                        if (shot == 4 && !sunderingSections[0].art.SunderingRolling) break;
                        yield return null;
                    }

                    int sections = sunderingSections.Count;
                    int plannedSections = sections == 0 ? 0 : sunderingSections[0].art.SunderingSectionCount;
                    bool passed = shot == 4 && cast.weaponContacts == 3 && sections == plannedSections && visibleStills > 0;
                    if (!passed) reviewFailures++;
                    log.WriteLine($"  result={(passed ? "PASS" : "FAIL")} swings={cast.weaponContacts} sections={sections}/{plannedSections} visible_stills={visibleStills}/2 foes={crowd}");
                    reviewCast = null;
                    SunderingAuditionSource = null;
                }
                log.WriteLine($"Audition complete | failed candidates={reviewFailures}");
            }
            finally
            {
                reviewCast = null;
                SunderingAuditionSource = null;
                sunderingSections.Clear();
                FxPool.StopAll();
                GameEvents.SkillFired -= ReviewAbilityContact;
                if (input) input.enabled = true;
                rig.SetZoom(oldZoom, instant: true);
                rig.shoulder = oldShoulder;
                Time.captureDeltaTime = oldCaptureDelta;
            }
        }

        internal void RecordSunderingSection(ForkArtLane2 art, float life)
        {
            if (SunderingAuditionSource != null)
                sunderingSections.Add((art, art.Version, Time.timeAsDouble, life, art.transform.position));
        }

        int LogSunderingStill(StreamWriter log, CameraCapture capture, Camera camera)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            var visibleLayers = new List<Renderer>();
            var layerSections = new List<int>();
            log.WriteLine($"    camera={camera.name} culling_mask=0x{camera.cullingMask:X8}");
            var roll = sunderingSections[0].art;
            for (int i = 0; i < roll.SunderingSectionCount; i++)
            {
                if (i >= sunderingSections.Count)
                {
                    log.WriteLine($"    section={i + 1} pending");
                    continue;
                }
                var (art, version, spawned, life, position) = sunderingSections[i];
                bool active = art && art.Version == version && art.gameObject.activeInHierarchy;
                if (active) position = art.transform.position;
                bool foundGround = Physics.Raycast(position + Vector3.up * 4f, Vector3.down, out var hit, 12f,
                    Horde.GroundMask, QueryTriggerInteraction.Ignore);
                string ground = foundGround ? FormattableString.Invariant($"{hit.point.y:F3}") : "no hit";
                string scale = active ? art.transform.lossyScale.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) : "n/a";
                log.WriteLine(FormattableString.Invariant(
                    $"    section={i + 1} active={active} position={position:F3} ground_y={ground} lossy_scale={scale} age_ms={(Time.timeAsDouble - spawned) * 1000:F1} pool_min_life_ms={life * 1000:F1}"));
                if (!active) continue;
                foreach (var renderer in art.GetComponentsInChildren<Renderer>(true))
                {
                    Bounds bounds = renderer.bounds;
                    int layer = renderer.gameObject.layer;
                    bool inMask = (camera.cullingMask & (1 << layer)) != 0;
                    bool inFrustum = GeometryUtility.TestPlanesAABB(planes, bounds);
                    bool eligible = renderer.enabled && !renderer.forceRenderingOff && renderer.gameObject.activeInHierarchy && inMask && inFrustum;
                    if (eligible)
                    {
                        visibleLayers.Add(renderer);
                        layerSections.Add(i + 1);
                    }
                    log.WriteLine(FormattableString.Invariant(
                        $"      renderer={renderer.name} bounds_min={bounds.min:F3} bounds_max={bounds.max:F3} enabled={renderer.enabled} forced_off={renderer.forceRenderingOff} layer={layer} camera_mask={inMask} camera_frustum={inFrustum} camera_eligible={eligible} unity_visible={renderer.isVisible}"));
                }
                foreach (var particles in art.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = particles.main;
                    int count = particles.particleCount;
                    float longestLife = 0f, longestRemaining = 0f;
                    if (count > 0)
                    {
                        var live = new ParticleSystem.Particle[count];
                        int read = particles.GetParticles(live);
                        for (int p = 0; p < read; p++)
                        {
                            longestLife = Mathf.Max(longestLife, live[p].startLifetime);
                            longestRemaining = Mathf.Max(longestRemaining, live[p].remainingLifetime);
                        }
                    }
                    log.WriteLine(FormattableString.Invariant(
                        $"      system={particles.name} live={count} playing={particles.isPlaying} emission_enabled={particles.emission.enabled} sim={main.simulationSpace} time_ms={particles.time * 1000:F1} duration_ms={main.duration * 1000:F1} max_particle_life_ms={longestLife * 1000:F1} max_remaining_ms={longestRemaining * 1000:F1}"));
                }
            }
            var pixels = capture.MeasureLayerPixels(camera, visibleLayers);
            for (int i = 0; i < visibleLayers.Count; i++)
            {
                var layer = visibleLayers[i];
                log.WriteLine($"    section={layerSections[i]} renderer={layer.name} camera_pixels_rgb_delta_gt_12={pixels[layer]}");
            }
            return pixels.Values.Sum();
        }

        // Fit each authored layer to a 3–4 m front, with the crest or airborne pieces below 1 m.
        internal static void PrepareSunderingAuditionSection(GameObject instance)
        {
            if (instance.name == ForkArtLane2.SunderingShardPrefab)
            {
                ForkArtLane2.For(instance).PrepareSundering();
                return;
            }
            foreach (var particles in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                var emission = particles.emission;
                var subEmitters = particles.subEmitters;
                subEmitters.enabled = false;
                switch (particles.name)
                {
                    case "Borders":
                        FitSunderingCrest(particles);
                        break;
                    case "Sparks":
                        SetSunderingBurst(particles, 13, .31f, .25f, -42f, 3.2f, .10f);
                        break;
                    case "FX_Grenade_Explosive_Debris_01":
                        var rock = particles.GetComponent<ParticleSystemRenderer>();
                        SetSunderingBurst(particles, 16, .43f, .14f, -66f, 3.8f, .31f / rock.mesh.bounds.size.magnitude);
                        TintSunderingLayer(rock, "_BaseColor", new Color(.78f, .66f, .48f));
                        break;
                    case "FX_Grenade_Explosive_Ember_01":
                        SetSunderingBurst(particles, 12, .31f, .20f, -52f, 3.4f, .09f);
                        break;
                    case "FX_Wind_Hard_01":
                        SetSunderingBurst(particles, 14, .36f, .25f, -25f, 4.5f, .32f);
                        var trails = particles.trails;
                        trails.lifetime = .65f;
                        break;
                    default:
                        // Skip flat flashes, rings and smoke clouds while keeping their authored materials in place.
                        emission.enabled = false;
                        particles.GetComponent<ParticleSystemRenderer>().enabled = false;
                        break;
                }
            }
            foreach (var light in instance.GetComponentsInChildren<Light>(true)) light.enabled = false;
        }

        static void SetSunderingBurst(ParticleSystem particles, short count, float life, float height, float pitch,
            float speed, float size)
        {
            var main = particles.main;
            main.startDelay = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .8f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .65f, speed);
            main.startSize3D = false;
            main.startSize = new ParticleSystem.MinMaxCurve(size * .65f, size);
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            particles.transform.localPosition = Vector3.zero;
            particles.transform.localRotation = Quaternion.identity;
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.2f, .12f, .20f);
            shape.position = Vector3.up * height;
            shape.rotation = new Vector3(pitch, 0f, 0f);
            var emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        }

        static void FitSunderingCrest(ParticleSystem particles)
        {
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            var bounds = renderer.mesh.bounds;
            SetSunderingBurst(particles, 1, .34f, 0f, 0f, 0f, 1f);
            var shape = particles.shape;
            shape.enabled = false;
            var main = particles.main;
            main.startSize3D = true;
            float heightScale = .77f / bounds.size.y;
            main.startSizeX = 3.55f / bounds.size.x;
            main.startSizeY = heightScale;
            main.startSizeZ = .82f / bounds.size.z;
            main.startRotation3D = false;
            main.startRotation = 0f;
            particles.transform.localPosition = Vector3.up * (.03f - bounds.min.y * heightScale);
            TintSunderingLayer(renderer, "_Color", new Color(2.2f, 2.8f, 3.2f));
        }

        static void TintSunderingLayer(Renderer renderer, string property, Color tint)
        {
            var material = renderer.sharedMaterial;
            if (!material || !material.HasProperty(property)) return;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            var authored = material.GetColor(property);
            tint.a = 1f;
            block.SetColor(property, authored * tint);
            renderer.SetPropertyBlock(block);
        }

        static IEnumerator<object> WaitForReviewResolution()
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 5d;
            while (Screen.width != ReviewWidth || Screen.height != ReviewHeight)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline)
                    throw new InvalidOperationException($"The Path review needs a 1920x1080 frame. Got {Screen.width}x{Screen.height}.");
                yield return null;
            }
        }

        IEnumerator<object> ForkReviewSteps()
        {
            var endOfFrame = new WaitForEndOfFrame();
            var root = ForkUI;
            var rig = CameraRig.I;
            var camera = rig.cam;
            var hero = Hero.I;
            Vector3 start = hero.transform.position;
            Quaternion facing = hero.transform.rotation;
            var oldZoom = rig.zoomTarget;
            var oldShoulder = rig.shoulder;
            var oldCaptureDelta = Time.captureDeltaTime;
            using var log = new StreamWriter(Path.Combine(forkReviewOutput, "forkreview.log")) { AutoFlush = true };
            using var capture = new CameraCapture(ReviewWidth, ReviewHeight);
            log.WriteLine($"Knight Path review | camera C style {CameraRig.Style} | chase zoom {ReviewChaseZoom:F2}");
            log.WriteLine("1=contact, 2=effect in action, 3=follow-through, 4=close at contact. Off-contact flashes get a separate firstcast still.");
            log.WriteLine("Side-only loadouts except Flying Blades, which also takes Homecoming for the return still.");
            log.WriteLine("Damage includes Bleed; Bleed ticks do not count as direct hits. Frame times exclude screenshot encoding.");
            GameEvents.SkillFired += ReviewAbilityContact;
            GameEvents.DamageNumber += ReviewHit;
            Forks.FirstCastLit += ReviewFirstCast;
            var input = EventSystem.current;
            if (input) input.enabled = false;
            try
            {
                Time.captureFramerate = 60;
                rig.SetZoom(ReviewChaseZoom, instant: true);
                rig.shoulder = 0f;
                using (var resolution = WaitForReviewResolution())
                    while (resolution.MoveNext()) yield return resolution.Current;

                foreach (var fork in KnightSandboxPaths)
                {
                    var completed = new int[ReviewSides.Length];
                    for (int row = 0; row < ReviewSides.Length; row++)
                    {
                        var side = (ForkSide)row;
                        string skillId = fork.skill;
                        battle.ClearForkCrowd();
                        SetForkLoadout("cleave", ForkSide.None);
                        hero.ResetFxTestPosition(start, facing);
                        battle.PrepareSandbox();
                        UnityEngine.Random.InitState(712);
                        int crowd = battle.SpawnForkReviewHorde(skillId, side);
                        if (crowd < 50) log.WriteLine($"{skillId}_{ReviewSides[row]} warning: spawned {crowd}/50 foes");
                        rig.SnapBehindTarget();
                        // Let the enemies approach under their normal AI. Leap keeps a running start.
                        int approachFrames = skillId == "headsmansleap" ? 12 : 42;
                        for (int i = 0; i < approachFrames; i++) yield return null;

                        bool homecoming = skillId == "harvest" && side == ForkSide.B;
                        bool deathSentence = skillId == "doomingblow" && side == ForkSide.B;
                        SetForkLoadout(skillId, side, homecoming ? new[] { "homecoming" } : Array.Empty<string>());
                        var skill = Battle.Build.Owned(skillId);
                        var cast = reviewCast = new ForkReviewCast(skillId, side, crowd);
                        double deadline = Time.timeAsDouble + 8d;
                        double frameStart = double.NaN;
                        double nextRequest = Time.timeAsDouble;
                        int shot = 0;
                        bool demonstrated = false, flashWritten = false;
                        while (Time.timeAsDouble < deadline)
                        {
                            double now = Time.timeAsDouble;
                            if (now >= nextRequest && hero.state == Hero.State.Free &&
                                (!deathSentence || double.IsNaN(cast.flashAt)) &&
                                double.IsNaN(cast.contact) && (cast.requests == 0 || Techniques.Owns(skillId)))
                            {
                                StartReviewCast(hero, skill, cast);
                                nextRequest = now + 1.75d;
                                demonstrated = false;
                            }
                            // Review inputs are scripted with auto-fire off. Keep passive timers and
                            // Forks.Ticked alive so the planted circle and Death Sentence can progress.
                            Abilities.Tick(hero, Time.deltaTime);
                            if (!demonstrated && (!DemonstratingSecondWard || shot > 0))
                                demonstrated = DriveReviewCondition(hero, cast, now);
                            yield return endOfFrame;
                            if (!double.IsNaN(frameStart))
                                cast.Frame((Time.realtimeSinceStartupAsDouble - frameStart) * 1000d);
                            cast.ObserveEffects();
                            double ago = Time.timeAsDouble - cast.contact;
                            bool takingShot = shot < ReviewStills && ago >= cast.cue.Offset(shot) - .0001f;
                            if (takingShot && DemonstratingSecondWard && shot == 0)
                                takingShot = Abilities.SecondWardSeated(hero, skill);
                            if (!flashWritten && !double.IsNaN(cast.flashAt))
                            {
                                if (!takingShot)
                                    capture.Write(camera, Path.Combine(forkReviewOutput, cast.stem + "_firstcast.png"));
                                log.WriteLine($"  first_flash_frame={cast.stem}_{(takingShot ? (shot + 1).ToString() : "firstcast")}.png");
                                flashWritten = true;
                            }
                            if (takingShot)
                            {
                                capture.Write(camera, ReviewPath(cast.stem, shot + 1));
                                log.WriteLine(FormattableString.Invariant(
                                    $"  frame {cast.stem}_{shot + 1}.png contact_ms={ago * 1000:F1}"));
                                if (shot == 0)
                                {
                                    float fov = camera.fieldOfView;
                                    try
                                    {
                                        camera.fieldOfView = fov * .70f;
                                        capture.Write(camera, ReviewPath(cast.stem, 4));
                                    }
                                    finally { camera.fieldOfView = fov; }
                                }
                                shot++;
                            }
                            if (shot == ReviewStills && (side == ForkSide.None || flashWritten)) break;
                            frameStart = Time.realtimeSinceStartupAsDouble;
                            yield return null;
                        }
                        forkReviewMove = Vector3.zero;
                        reviewCast = null;
                        completed[row] = shot;
                        if (skillId == "headsmansleap")
                            log.WriteLine(FormattableString.Invariant($"  leap_travel_m={Vector3.Distance(start, hero.transform.position):F2}"));
                        cast.Write(log, battle.ForkAuditionDamage, shot);
                        if (!cast.Passed(shot)) reviewFailures++;
                        yield return null;
                    }

                    var sheet = BuildForkSheet(root, fork, completed, out var thumbnails);
                    try
                    {
                        yield return endOfFrame;
                        ClipCapture.WriteStill(Path.Combine(forkReviewOutput, "sheet_" + fork.skill + ".png"));
                    }
                    finally
                    {
                        sheet.gameObject.SetActive(false);
                        Destroy(sheet.gameObject);
                        foreach (var texture in thumbnails) Destroy(texture);
                    }
                    yield return null;
                }

                battle.ClearForkCrowd();
                SetForkLoadout("cleave", ForkSide.None);
                rig.SnapBehindTarget();
                Time.captureDeltaTime = 0f;
                for (int line = 1; line <= 3; line++)
                {
                    forkLine = line;
                    ShowForkHand("cleave");
                    yield return new WaitForSecondsRealtime(.9f);
                    yield return endOfFrame;
                    if (root.levelUp.cards.Length < 3 || !root.levelUp.cards[2].isActiveAndEnabled ||
                        !root.levelUp.cards[2].IsLanded)
                        throw new InvalidOperationException($"Path hand line {line} did not show a third card.");
                    string name = "forkhand_line" + line;
                    ClipCapture.WriteStill(Path.Combine(forkReviewOutput, name + ".png"));

                    var card = root.levelUp.cards[0];
                    var pointer = new PointerEventData(input)
                    {
                        position = RectTransformUtility.WorldToScreenPoint(root.canvas.worldCamera, card.transform.position),
                        pointerEnter = card.gameObject
                    };
                    ExecuteEvents.Execute(card.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                    yield return new WaitForSecondsRealtime(.2f);
                    yield return endOfFrame;
                    if (!card.CardHovered)
                        throw new InvalidOperationException($"Path hand line {line} did not receive hover.");
                    ClipCapture.WriteStill(Path.Combine(forkReviewOutput, name + "_hover.png"));
                    log.WriteLine($"  {name} PASS third card and hover");
                    ExecuteEvents.Execute(card.gameObject, pointer, ExecuteEvents.pointerExitHandler);
                    GameRequests.ChooseCard?.Invoke(-1);
                    yield return null;
                }

                log.WriteLine($"Review complete | failed rows={reviewFailures}");
            }
            finally
            {
                reviewCast = null;
                forkReviewMove = Vector3.zero;
                GameEvents.SkillFired -= ReviewAbilityContact;
                GameEvents.DamageNumber -= ReviewHit;
                Forks.FirstCastLit -= ReviewFirstCast;
                if (input) input.enabled = true;
                rig.SetZoom(oldZoom, instant: true);
                rig.shoulder = oldShoulder;
                Time.captureDeltaTime = oldCaptureDelta;
            }
        }

        void StartReviewCast(Hero hero, OwnedSkill skill, ForkReviewCast cast)
        {
            cast.Request();
            switch (cast.skill)
            {
                case "cleave":
                case "gravecircle":
                    // The input driver chains weapon swings. The ability tick handles circles.
                    break;
                case "shatterblow":
                    if (cast.side != ForkSide.A)
                        foreach (var foe in Enemy.All)
                            if (foe && Techniques.Targetable(foe) && (foe.Pos - hero.transform.position).sqrMagnitude <= 16f)
                                FxPool.WithoutFrostImpact(() => foe.ApplyChill(DomainRules.FreezeStacks));
                    FireForkSkill(hero, cast.skill);
                    break;
                case "headsmansleap" when cast.side == ForkSide.A:
                    foreach (var foe in Enemy.All)
                        if (foe && Techniques.Targetable(foe)) foe.ApplyCurse(6f);
                    FireForkSkill(hero, cast.skill);
                    break;
                case "bulwark" when cast.side != ForkSide.None:
                    Abilities.ChargeReviewWard(hero, skill);
                    if (cast.side == ForkSide.B) hero.RollForForkReview();
                    break;
                case "aegis" when cast.side == ForkSide.B:
                    Abilities.FillReviewAegis(hero, skill);
                    break;
                default:
                    FireForkSkill(hero, cast.skill);
                    break;
            }
        }

        bool DriveReviewCondition(Hero hero, ForkReviewCast cast, double now)
        {
            var origin = hero.transform.position;
            switch (cast.skill, cast.side)
            {
                case ("doomingblow", ForkSide.B):
                    // Give the doom mark time to add its second glyph before the detonation.
                    if (!(now - cast.flashAt >= 2.2d)) return false;
                    var doomed = Techniques.ForkReviewDoomedFoe;
                    if (!doomed || !doomed.Alive) return false;
                    doomed.Die(origin);
                    cast.setupKills++;
                    return true;
                case ("doomingblow", ForkSide.A):
                case ("warcry", ForkSide.A):
                    bool doom = cast.skill == "doomingblow";
                    double killAt = doom ? .22d : cast.setupKills == 0 ? CryFirstKillAt : CrySecondKillAt;
                    if (!(now - cast.abilityAt >= killAt) || (!doom && !Techniques.CryActive)) return false;
                    var victim = Enemy.All.Where(e => e && Techniques.Targetable(e) && (!doom || e.Cursed))
                        .OrderBy(e => (e.Pos - origin).sqrMagnitude).FirstOrDefault();
                    if (!victim) return false;
                    // The real death callback exercises the mark/cry without adding fixture damage to the tally.
                    victim.Die(origin);
                    cast.setupKills++;
                    return doom || cast.setupKills >= 2;
                case ("gravecircle", ForkSide.B):
                    if (!(now - cast.contact >= cast.cue.action)) return false;
                    forkReviewMove = -CameraRig.I.Forward;
                    return true;
                case ("bulwark", ForkSide.A):
                    if (!(now - cast.contact >= .25d)) return false;
                    if (double.IsNaN(cast.flashAt))
                    {
                        var attacker = Enemy.All.Where(e => e && e.Alive)
                            .OrderBy(e => (e.Pos - origin).sqrMagnitude).FirstOrDefault();
                        Abilities.OnHit(hero, 1f, attacker ? attacker.Pos : null);
                    }
                    return true;
                case ("aegis", ForkSide.B):
                    if (!(now - cast.contact >= .28d)) return false;
                    if (Abilities.aegisFill > 0) Abilities.OnHit(hero, Abilities.aegisFill);
                    return true;
                default:
                    return true;
            }
        }

        void ReviewAbilityContact(string id) => reviewCast?.Contact(id);

        void ReviewFirstCast(OwnedSkill skill)
        {
            if (reviewCast != null && skill.def.id == reviewCast.skill && double.IsNaN(reviewCast.flashAt))
                reviewCast.flashAt = Time.timeAsDouble;
        }

        void ReviewHit(Vector3 point, float damage, bool critical)
        {
            if (reviewCast == null || damage <= 0f) return;
            reviewCast.hits++;
            // Base Grave Circle and Planted Circle deal their first contact on the zone's first damage tick.
            if (reviewCast.skill == "gravecircle") reviewCast.Contact("gravecircle");
        }

        string ReviewPath(string stem, int shot) => Path.Combine(forkReviewOutput, $"{stem}_{shot}.png");

        RectTransform BuildForkSheet(GMUIRoot root, ForkDef fork, int[] completed, out List<Texture2D> thumbnails)
        {
            const float width = 548, height = width * 9f / 16f;
            const float firstX = 230, stride = width + 10;
            var style = new GMMenuStyle(root);
            var sheet = GMMenuStyle.Reference(root.canvas.transform, "Fork review contact sheet");
            sheet.localScale = Vector3.one * GMMenuStyle.Scale(root.canvas);
            style.DressedWindow(sheet, "Sheet background", new Vector2(1920, 1080));
            string skillName = BuildData.Skill(fork.skill).name;
            style.Label(sheet, skillName, 24, 8, 540, 56, 38);
            thumbnails = new List<Texture2D>();
            string[] headings = { "Contact", "Effect in action", "Follow-through" };
            for (int column = 0; column < headings.Length; column++)
                style.Label(sheet, headings[column], firstX + column * stride, 42, width, 38, 28, center: true);
            for (int row = 0; row < ReviewSides.Length; row++)
            {
                float y = 85 + row * 325;
                string cardName = row == 0 ? skillName : row == 1 ? fork.a.name : fork.b.name;
                style.Label(sheet, ForkSideLabels[row] + ":\n" + cardName, 24, y, 194, height, 28, center: true);
                string stem = fork.skill + "_" + ReviewSides[row];
                for (int column = 0; column < ReviewStills; column++)
                {
                    float x = firstX + column * stride;
                    if (column >= completed[row])
                    {
                        style.Label(sheet, "Cast unavailable", x, y, width, height, 27, center: true);
                        continue;
                    }
                    var thumbnail = new Texture2D(2, 2);
                    thumbnails.Add(thumbnail);
                    string path = ReviewPath(stem, column + 1);
                    if (!thumbnail.LoadImage(File.ReadAllBytes(path), markNonReadable: true))
                        throw new IOException("Could not read " + path);
                    var image = GMMenuStyle.Node(sheet, stem, x, y, width, height).gameObject.AddComponent<RawImage>();
                    image.texture = thumbnail;
                    image.raycastTarget = false;
                }
            }
            return sheet;
        }
    }

    public partial class Battle
    {
        internal int SpawnForkReviewHorde(string skill, ForkSide side)
        {
            const int target = 50;
            var hero = Hero.I.transform;
            var occupied = new List<Vector3>(target);
            var positions = new System.Random(712);
            float Between(float low, float high) => Mathf.Lerp(low, high, (float)positions.NextDouble());

            if (skill == "doomingblow")
                for (int attempt = 0; attempt < 16; attempt++)
                {
                    var offset = Quaternion.Euler(0, Between(-28f, 28f), 0) * hero.forward * Between(2.5f, 3.4f);
                    if (!SandboxSpot(hero.position + offset, out var point)) continue;
                    var captain = horde.Spawn(kCaptain, point, Look(point), false, HpMul(), DmgMul() * .08f);
                    if (!captain) continue;
                    occupied.Add(captain.Pos);
                    break;
                }

            // These auditions need living targets after the first hit. Only the
            // preview bodies get extra life, with the same setup across rows.
            bool durable = skill is "doomingblow" or "bonebreaker" or "shatterblow" or "rimestomp" or "harvest";
            float hp = HpMul() * (durable ? 5f : 1f);
            bool leap = skill == "headsmansleap";
            bool longLeap = leap && side == ForkSide.B;
            for (int i = 0; i < 240 && occupied.Count < target; i++)
            {
                // Most foes approach through the visible half of the field.
                // Long Leap's densest reachable group sits on the camera's forward axis.
                bool leadPack = leap && occupied.Count < (longLeap ? 28 : 12) && i < (longLeap ? 144 : 90);
                bool fill = i >= 144;
                float sector = leadPack ? (longLeap ? 27f : 50f) : fill ? 180f : 137f;
                float angle = Between(-sector, sector);
                if (leap && !longLeap && !leadPack && Mathf.Abs(angle) < 70f)
                    angle = Mathf.Sign(angle) * (70f + Mathf.Abs(angle) * .85f);
                float radius = leadPack
                    ? longLeap ? Between(6.5f, 10.5f) : Between(5f, 8f)
                    : Between(2.4f, fill ? 14f : 10.5f);
                var offset = Quaternion.Euler(0, angle, 0) * hero.forward * radius;
                if (!SandboxSpot(hero.position + offset, out var point) ||
                    occupied.Exists(p => (p - point).sqrMagnitude < .85f * .85f)) continue;
                if (leadPack && !Hero.I.CanReachForkReviewLeap(point, nav)) continue;
                var foe = horde.Spawn(kHorde, point, Look(point), false, hp, DmgMul() * .08f);
                if (foe) occupied.Add(foe.Pos);
            }
            return occupied.Count;
        }
    }

    public static partial class Abilities
    {
        internal static void ChargeReviewWard(Hero hero, OwnedSkill skill)
        {
            bulwarkCharges = WardChargeLimit(skill);
            TickBulwark(hero, hero.transform.position);
        }

        internal static bool SecondWardSeated(Hero hero, OwnedSkill skill)
        {
            int count = WardChargeLimit(skill);
            if (bulwarkCharges != count) return false;
            for (int i = 0; i < count; i++)
                if (!secondWardPlates[i] || !secondWardPlates[i].HeldBy(hero) || !secondWardPlates[i].Seated)
                    return false;
            return true;
        }

        internal static void FillReviewAegis(Hero hero, OwnedSkill skill) =>
            OnOverheal(hero, AegisCap(hero, skill));
    }

    public static partial class Techniques
    {
        internal static Enemy ForkReviewDoomedFoe => sentence?.foe;
    }

    public partial class Hero
    {
        internal void RollForForkReview() => StartDodge();
        internal bool CanChainForkReviewSwing => state == State.Free || state == State.Attack && fired;
        internal bool CanReachForkReviewLeap(Vector3 point, NavGrid grid) => LeapClear(transform.position, point, grid);
    }
}
#endif
