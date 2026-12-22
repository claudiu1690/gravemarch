using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    // Storm strikes fix (2026-12-09)
    [DefaultExecutionOrder(100)]
    public sealed class StormStrikes : MonoBehaviour
    {
        const float Radius = 3f, RadiusSquared = Radius * Radius, Warning = 1.2f;
        const float FirstWarning = 10f, HeroGap = 4f, StaggerTime = .6f;
        const float BoltLife = .36f, FlashLife = .15f, FlashIntensity = 12f;
        const string DamageSource = "Storm lightning";
        const string Hall = "Battle_PaleKeep";
        static readonly string[] Args = Environment.GetCommandLineArgs();
        static readonly Gradient BoltFade = new()
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .2f),
                new GradientAlphaKey(.55f, .78f), new GradientAlphaKey(0f, 1f) }
        };
        static readonly bool Shots = Has("-stormstrikeshots");
#if GM_SANDBOX
        static readonly bool Audition = Has("-stormstrikeaudition");
#else
        const bool Audition = false;
#endif
        static int captureSequence;

        [SerializeField] GameObject electricity, leader, boltA, boltB, boltC, steam;
        [SerializeField] Texture2D trail;
        [SerializeField] Shader trailShader;
        [SerializeField] AudioClip crackle;
        [SerializeField] AudioClip lightningBlast;

        readonly System.Random random = new();
        readonly List<Enemy> nearby = new(128);
        readonly Mark[] marks = new Mark[2];
        Battle battle;
        Camera camera;
        Material arcMaterial;
        float clock, next = FirstWarning, heroReady;
        bool aimAtHero, foeProof, heroProof;
        string captureDir;
        RuneCatalogue.Entry groundFx, leaderFx, boltFx, sparkFx, steamFx;

        sealed class Mark
        {
            public bool active, hero, warningShot;
            public int leaderFlashes, seed;
            public float start, redrawAt, afterAt, flashAt;
            public string capture;
            public Vector3 point;
            public ArcPatch patch;
            public Light flash;
            public AudioSource warningAudio, impactAudio;
            public ParticleSystem groundEmitter;
            public FxPool.RuneLease electricity, leader;
        }

        internal static void Begin(Battle battle)
        {
            var scene = SceneManager.GetActiveScene();
            if (Gear.EnemyTier != 2 && !Shots && !Audition) return;
            if (!battle.GetComponent<StormWeather>()) battle.gameObject.AddComponent<StormWeather>();
            if (scene.name == Hall) return;
            StormStrikes strikes = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out strikes)) break;
#if UNITY_EDITOR
            if (!strikes)
            {
                strikes = battle.gameObject.AddComponent<StormStrikes>();
                strikes.BindAssets();
            }
#endif
            if (!strikes)
            {
                Debug.LogError("[StormStrike] Missing effect references in " + scene.name);
                return;
            }
            strikes.StartBattle(battle);
        }

        void StartBattle(Battle owner)
        {
            battle = owner;
            camera = GM.I && GM.I.cam ? GM.I.cam : Camera.main;
            if (Shots)
            {
                captureDir = Argument("-autotest") ?? "autotest";
                Directory.CreateDirectory(captureDir);
            }
            string candidate = (Shots || Audition) ? Argument("-stormstrikebolt")?.ToLowerInvariant() : null;
            // C's branching sky-to-ground silhouette reads through the rain at game zoom.
            var (bolt, layer) = candidate switch
            {
                "a" => (boltA, "Strike"),
                "b" => (boltB, boltB.name),
                _ => (boltC, "LightingStrikeDelayedBillboard")
            };
            groundFx = Effect("ground", electricity, Warning, "Lightning");
            leaderFx = Effect("leader", leader, .08f, leader.name);
            boltFx = Effect("bolt." + bolt.name, bolt, BoltLife, layer);
            sparkFx = Effect("sparks", electricity, .8f, "ElectricSparks");
            steamFx = Effect("steam", steam, 2.3f, "Smoke");
            if (Shots || Audition) Debug.Log($"[StormStrike] bolt={bolt.name} life={BoltLife:F2}");

            arcMaterial = new Material(trailShader) { name = "Storm ground arcs" };
            arcMaterial.SetTexture("_MainTex", trail);
            arcMaterial.SetColor("_ColorEdge", new Color(.12f, .46f, 1.25f));
            arcMaterial.SetColor("_ColorMid", new Color(.38f, 1.15f, 2.05f));
            arcMaterial.SetColor("_ColorCore", new Color(1.7f, 2.35f, 3f));
            arcMaterial.SetFloat("_Cut", .02f);
            var bus = Resources.Load<GMSoundBank>("GMSoundBank")?.mixer?.FindMatchingGroups("Master/SFX");
            for (int i = 0; i < marks.Length; i++)
            {
                var patch = new ArcPatch(transform, arcMaterial);
                marks[i] = new Mark { patch = patch, flash = PointFlash() };
                if (Has("-nosound") || bus == null || bus.Length == 0) continue;
                var sound = new GameObject("Storm strike audio");
                sound.transform.SetParent(transform, false);
                marks[i].warningAudio = Voice(sound, bus[0]);
                marks[i].impactAudio = Voice(sound, bus[0]);
            }
            GameEvents.FlowChanged += OnFlow;
            GameEvents.RunEnded += OnRunEnded;
            enabled = true;
        }

        Light PointFlash()
        {
            var go = new GameObject("Storm impact flash");
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(.68f, .82f, 1f);
            light.range = 7f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.enabled = false;
            return light;
        }

        static AudioSource Voice(GameObject parent, UnityEngine.Audio.AudioMixerGroup bus)
        {
            var audio = parent.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.outputAudioMixerGroup = bus;
            audio.spatialBlend = .85f;
            audio.minDistance = 5f;
            audio.maxDistance = 45f;
            audio.dopplerLevel = 0f;
            return audio;
        }

        static RuneCatalogue.Entry Effect(string id, GameObject prefab, float life, string layer) =>
            new() { id = "storm." + id, effect = prefab, life = life, visibleLayers = new[] { layer } };

        // Emit before Unity's particle update so the contact frame includes the strike.
        void Update()
        {
            foreach (var mark in marks)
            {
                if (!mark.flash.enabled) continue;
                float fade = 1f - (Time.unscaledTime - mark.flashAt) / FlashLife;
                if (fade <= 0f) mark.flash.enabled = false;
                else mark.flash.intensity = FlashIntensity * fade * fade;
            }
            CaptureAftermath();
            if (!battle || battle.over || !Hero.I || Hero.I.Dead)
            {
                CancelWarnings();
                return;
            }
            if (!Fighting || Battle.Quiet && !Shots && !Audition)
            {
                CancelWarnings();
                return;
            }
            if (Time.timeScale == 0) return;
            clock += Time.deltaTime;
            var hero = Hero.I;
            if (marks[1].active && !HasCaptainOrLord()) Cancel(marks[1]);
            for (int i = 0; i < marks.Length; i++)
            {
                if (marks[i].active) Advance(marks[i], hero);
                if (!Fighting || battle.over || hero.Dead) break;
            }
            if (!Fighting || battle.over || hero.Dead) return;
            if (Audition && Keyboard.current?.f8Key.wasPressedThisFrame == true && !marks[0].active)
            {
                Vector3 heroAt = Ground(hero.transform.position);
                if (FindCluster(heroAt, out var point)) StartWarning(marks[0], point, false);
                else if (OnScreen(heroAt)) StartWarning(marks[0], heroAt, true);
                return;
            }
            if ((Audition && !Shots) || clock < next || marks[0].active || marks[1].active) return;
            Schedule(hero);
        }

        static bool Fighting => GameState.Flow == FlowState.Battle && !GameState.SigilChoiceOpen;
        bool CapturingPair => Shots && (!foeProof || !heroProof);

        void Schedule(Hero hero)
        {
            var heroAt = Ground(hero.transform.position);
            if (CapturingPair) aimAtHero = foeProof;
            if (!TryWarning(marks[0], heroAt))
            {
                next = clock + .2f;
                return;
            }
            if (!CapturingPair && HasCaptainOrLord() && !marks[1].active)
                TryWarning(marks[1], heroAt, marks[0].point);

            bool early = battle.depth <= 4;
            next = clock + (CapturingPair ? 4.5f :
                Mathf.Lerp(early ? 9f : 6f, early ? 14f : 10f, (float)random.NextDouble()));
        }

        bool TryWarning(Mark mark, Vector3 heroAt, Vector3? other = null)
        {
            Vector3 point = heroAt;
            if (aimAtHero)
            {
                if (!OnScreen(point) || other.HasValue && FlatDistance(point, other.Value) < RadiusSquared)
                    return false;
            }
            else if (!FindCluster(heroAt, out point, other))
            {
                if (other.HasValue || CapturingPair || !OnScreen(heroAt)) return false;
                StartWarning(mark, heroAt, true);
                return true;
            }
            StartWarning(mark, point, aimAtHero);
            aimAtHero = !aimAtHero;
            return true;
        }

        static bool Targetable(Enemy foe) => foe && foe.Alive && !foe.InTell && !foe.hidden;

        static bool HasCaptainOrLord()
        {
            foreach (var foe in Enemy.All)
                if (Targetable(foe) && (foe.kind.captain || foe.kind.behaviour == "lord")) return true;
            return false;
        }

        bool FindCluster(Vector3 heroAt, out Vector3 point, Vector3? other = null)
        {
            nearby.Clear();
            foreach (var foe in Enemy.All)
                if (Targetable(foe) && FlatDistance(foe.Pos, heroAt) <= 15f * 15f) nearby.Add(foe);

            point = default;
            int best = 0;
            foreach (var foe in nearby)
                ScoreCluster(foe.Pos, heroAt, other, ref best, ref point);
            // Sample between bodies as well. A patch can cover a knot that no single foe is standing at the centre of.
            if (nearby.Count > best && nearby.Count > 1)
                for (int x = -8; x <= 8; x++)
                    for (int z = -8; z <= 8; z++)
                        ScoreCluster(heroAt + new Vector3(x * 1.5f, 0, z * 1.5f), heroAt, other, ref best, ref point);
            return best > 0;
        }

        void ScoreCluster(Vector3 at, Vector3 heroAt, Vector3? other, ref int best, ref Vector3 point)
        {
            if (FlatDistance(at, heroAt) > 12f * 12f || other.HasValue && FlatDistance(at, other.Value) < RadiusSquared)
                return;
            int count = 0;
            foreach (var foe in nearby)
                if (FlatDistance(at, foe.Pos) <= RadiusSquared) count++;
            if (count <= best) return;
            at = Ground(at);
            if (!OnScreen(at)) return;
            best = count;
            point = at;
        }

        bool OnScreen(Vector3 point)
        {
            if (!camera || !InViewport(point)) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                if (!InViewport(point + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Radius)) return false;
            }
            return true;
        }

        bool InViewport(Vector3 position)
        {
            var p = camera.WorldToViewportPoint(position);
            return p.z > camera.nearClipPlane && p.x >= .01f && p.x <= .99f && p.y >= .01f && p.y <= .99f;
        }

        static float FlatDistance(Vector3 a, Vector3 b) =>
            (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z);

        static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 1.25f, Vector3.down, out var hit, 3.75f,
                Horde.GroundMask, QueryTriggerInteraction.Ignore) && hit.normal.y > .2f) p.y = hit.point.y;
            return p;
        }

        void StartWarning(Mark mark, Vector3 point, bool onHero)
        {
            mark.point = point;
            mark.hero = onHero;
            mark.start = mark.redrawAt = clock;
            mark.active = true;
            mark.leaderFlashes = 0;
            mark.warningShot = false;
            mark.seed = random.Next(1000);
            mark.patch.Show(point);
            mark.patch.Draw(point, mark.seed, 0f);
            mark.redrawAt += .075f;
            mark.electricity = FxPool.PlayRune(groundFx, point, Quaternion.Euler(90f, 0, 0), Vector3.one);
            mark.groundEmitter = ConfigureEmitter(mark.electricity, groundFx, ParticleSystemRenderSpace.Local);
            if (CapturingPair)
                mark.capture = $"storm_{++captureSequence:00}_{(onHero ? "hero" : "foes")}";
            if (mark.warningAudio)
            {
                mark.warningAudio.transform.position = point;
                mark.warningAudio.clip = crackle;
                mark.warningAudio.loop = true;
                mark.warningAudio.volume = .035f;
                mark.warningAudio.Play();
            }
            Log(mark, "warning", $"radius={Radius:F1} duration={Warning:F1}");
        }

        void Advance(Mark mark, Hero hero)
        {
            float age = clock - mark.start;
            if (age >= Warning)
            {
                Impact(mark, hero);
                return;
            }
            if (mark.warningAudio) mark.warningAudio.volume = Mathf.Lerp(.035f, .25f, age / Warning);
            if (clock >= mark.redrawAt)
            {
                mark.redrawAt = clock + .075f;
                mark.patch.Draw(mark.point, mark.seed, age);
                var system = mark.electricity.Object ? mark.groundEmitter : null;
                if (system)
                {
                    float a = age * 23f + mark.seed;
                    var offset = new Vector3(Mathf.Cos(a), Mathf.Sin(a), -.08f) * .8f;
                    system.Emit(new ParticleSystem.EmitParams
                    {
                        position = offset, startSize = .43f, startLifetime = .13f, rotation = a * Mathf.Rad2Deg
                    }, 1);
                }
            }
            if (mark.leaderFlashes < 2 && age >= (mark.leaderFlashes == 0 ? .72f : 1.01f))
            {
                mark.leaderFlashes++;
                mark.leader = EmitBolt(leaderFx, mark.point, .36f, .24f);
            }
            if (mark.capture != null && !mark.warningShot && age >= .6f)
            {
                mark.warningShot = true;
                Shot(mark, "warning");
            }
        }

        void Impact(Mark mark, Hero hero)
        {
            ClearWarning(mark);
            var point = mark.point;
            EmitBolt(boltFx, point, 2.5f, 1f);
            mark.flashAt = Time.unscaledTime;
            mark.flash.transform.position = point + Vector3.up * .9f;
            mark.flash.intensity = FlashIntensity;
            mark.flash.enabled = true;
            SteamAndSparks(point);
            CameraRig.Shake(2, point, 40f, .5f);
            if (mark.impactAudio)
            {
                mark.impactAudio.clip = lightningBlast;
                mark.impactAudio.time = 0f;
                mark.impactAudio.pitch = .97f + .03f * random.Next(3);
                mark.impactAudio.volume = .65f;
                mark.impactAudio.Play();
            }

            bool heroInPatch = FlatDistance(hero.transform.position, point) <= RadiusSquared;
            bool heroHit = heroInPatch && clock >= heroReady && !hero.Invulnerable && hero.Hp > 0;
            float heroDamage = 0f;
            if (heroHit)
            {
                // Rank zero uses the normal projectile-contact ward and rune hooks without the named-foe cap.
                heroReady = clock + HeroGap;
                float before = hero.Hp;
                string previous = Hero.HitTag;
                Hero.HitTag = DamageSource;
                try { hero.TakeHit(hero.HpMax * MarchWaves.StormStrikeShare, null, projectileRank: 0, attackerAt: point, hazard: true); }   // A4: never breaks a bone
                finally { Hero.HitTag = previous; }
                heroDamage = Mathf.Max(0, before - hero.Hp);
            }

            int hit = 0, killed = 0, namedHit = 0, staggered = 0;
            float foeDamage = 0, ordinary = 1.5f * battle.StormSoldierHealth;
            nearby.Clear();
            foreach (var foe in Enemy.All)
                if (Targetable(foe) && FlatDistance(foe.Pos, point) <= RadiusSquared) nearby.Add(foe);
            foreach (var foe in nearby)
            {
                if (battle.over) break;
                if (!foe || !foe.Alive) continue;
                var kind = foe.kind;
                bool named = foe == battle.Named || kind.captain || kind.boss || kind.behaviour == "lord" ||
                    kind == EnemyKind.Champion || kind == battle.kChampion || kind.id is "champion" or "tyrant";
                float oldHp = foe.hp, oldImmunity = foe.staggerFreeAt, oldTimer = foe.timer, oldPoise = foe.poiseDmg;
                var oldState = foe.state;
                foe.Hurt(named ? foe.maxHp * .05f : ordinary, point, named, 0f, source: DamageSource);
                float dealt = oldHp - foe.hp;
                if (dealt <= 0f) continue;
                hit++;
                foeDamage += dealt;
                if (!foe.Alive) killed++;
                if (!named) continue;
                namedHit++;
                bool brokePoise = Enemy.OldFlinch
                    ? (oldState != Enemy.State.Flinch || foe.timer > oldTimer || foe.poiseDmg < oldPoise)
                    : foe.staggerFreeAt > oldImmunity;
                if (foe.state != Enemy.State.Flinch || !brokePoise) continue;
                foe.timer = Mathf.Max(foe.timer, StaggerTime);
                foe.staggerUntil = Mathf.Max(foe.staggerUntil, Time.time + StaggerTime);
                if (!Enemy.OldFlinch) foe.staggerFreeAt = Time.time + StaggerTime + Enemy.StaggerImmune;
                staggered++;
            }

            Log(mark, "impact", $"warning={clock - mark.start:F3} foesHit={hit} namedHit={namedHit} staggered={staggered} " +
                $"killed={killed} foeDamage={foeDamage:F1} heroInPatch={heroInPatch} heroHit={heroHit} heroDamage={heroDamage:F1}");
            if (mark.capture != null)
            {
                if (mark.hero) heroProof = true;
                else foeProof = true;
                StartCoroutine(CaptureImpact(Path.Combine(captureDir, mark.capture + "_impact.png")));
                mark.afterAt = Time.unscaledTime + .52f;
            }
        }

        static ParticleSystem Emitter(FxPool.RuneLease lease, RuneCatalogue.Entry effect)
        {
            var go = lease.Object;
            if (!go) return null;
            var layer = effect.visibleLayers[0];
            if (go.name == layer) return go.GetComponent<ParticleSystem>();
            return go.transform.Find(layer)?.GetComponent<ParticleSystem>() ??
                Array.Find(go.GetComponentsInChildren<ParticleSystem>(), ps => ps.name == layer);
        }

        static ParticleSystem ConfigureEmitter(FxPool.RuneLease lease, RuneCatalogue.Entry effect, ParticleSystemRenderSpace alignment)
        {
            var ps = Emitter(lease, effect);
            if (!ps) return null;
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.simulationSpeed = 1f;
            main.startDelay = 0f;
            main.gravityModifier = 0f;
            main.startSpeed = 0f;
            main.startRotation = 0f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = alignment;
            renderer.pivot = Vector3.zero;
            ps.Play(false);
            return ps;
        }

        static FxPool.RuneLease EmitBolt(RuneCatalogue.Entry effect, Vector3 point, float width, float alpha)
        {
            const float height = 15f;
            var lease = FxPool.PlayRune(effect, point, Quaternion.identity, Vector3.one);
            var ps = ConfigureEmitter(lease, effect, ParticleSystemRenderSpace.Facing);
            if (!ps) return lease;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            renderer.maxParticleSize = 1f;
            var main = ps.main;
            main.startSize3D = true;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var sizing = ps.sizeOverLifetime;
            sizing.enabled = false;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = BoltFade;
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = ps.transform.InverseTransformPoint(point + Vector3.up * (height * .5f)),
                startSize3D = new Vector3(width, height, 1f),
                startLifetime = effect.life,
                startColor = new Color(1f, 1f, 1f, alpha)
            }, 1);
            return lease;
        }

        void SteamAndSparks(Vector3 point)
        {
            var sparks = FxPool.PlayRune(sparkFx, point + Vector3.up * .12f, Quaternion.identity, Vector3.one);
            var ps = ConfigureEmitter(sparks, sparkFx, ParticleSystemRenderSpace.View);
            if (ps)
                for (int i = 0; i < 18; i++)
                {
                    float angle = i * 2.4f, speed = 1.8f + i % 4 * .5f;
                    ps.Emit(new ParticleSystem.EmitParams
                    {
                        velocity = new Vector3(Mathf.Cos(angle) * speed, .12f + i % 3 * .13f, Mathf.Sin(angle) * speed),
                        startSize = .14f, startLifetime = .34f + i % 4 * .11f
                    }, 1);
                }
            var mist = FxPool.PlayRune(steamFx, point, Quaternion.identity, Vector3.one * .72f);
            ps = ConfigureEmitter(mist, steamFx, ParticleSystemRenderSpace.View);
            if (ps)
                for (int i = 0; i < 9; i++)
                {
                    float angle = i * 2.4f, spread = .25f + i % 4 * .22f;
                    var offset = new Vector3(Mathf.Cos(angle) * spread, .06f + i * .04f, Mathf.Sin(angle) * spread);
                    ps.Emit(new ParticleSystem.EmitParams
                    {
                    position = offset, velocity = offset * .25f + Vector3.up * .65f, startSize = .85f,
                    startLifetime = 1.4f + i * .1f, startColor = new Color(.8f, .9f, .96f, .6f)
                    }, 1);
                }
        }

        void Log(Mark mark, string phase, string details)
        {
            if (Shots || Audition)
                Debug.Log($"[StormStrike] {phase} t={battle.time:F3} target={(mark.hero ? "hero" : "foes")} " +
                    $"point=({mark.point.x:F2},{mark.point.y:F2},{mark.point.z:F2}) {details}");
        }

        void Shot(Mark mark, string phase) =>
            ScreenCapture.CaptureScreenshot(Path.Combine(captureDir, $"{mark.capture}_{phase}.png"));

        static IEnumerator CaptureImpact(string path)
        {
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(path, frame.EncodeToPNG()); }
            finally { Destroy(frame); }
        }

        void CaptureAftermath()
        {
            if (!Shots) return;
            foreach (var mark in marks)
                if (mark != null && mark.capture != null && mark.afterAt > 0 && Time.unscaledTime >= mark.afterAt)
                {
                    Shot(mark, "after");
                    mark.capture = null;
                    mark.afterAt = 0f;
                }
        }

        static void ClearWarning(Mark mark)
        {
            mark.active = false;
            mark.patch.Hide();
            mark.electricity.Stop();
            mark.groundEmitter = null;
            mark.leader.Stop();
            if (mark.warningAudio) mark.warningAudio.Stop();
        }

        void CancelWarnings()
        {
            foreach (var mark in marks)
                if (mark != null && mark.active) Cancel(mark);
        }

        void Cancel(Mark mark)
        {
            Log(mark, "cancel", "");
            ClearWarning(mark);
            mark.capture = null;
        }

        void OnFlow(FlowState flow)
        {
            if (flow != FlowState.Battle) CancelWarnings();
        }

        void OnRunEnded(RunResult _) => CancelWarnings();

        void OnDestroy()
        {
            GameEvents.FlowChanged -= OnFlow;
            GameEvents.RunEnded -= OnRunEnded;
            foreach (var mark in marks)
                if (mark != null) mark.patch.Dispose();
            if (arcMaterial) Destroy(arcMaterial);
        }

        static bool Has(string flag) => Array.IndexOf(Args, flag) >= 0;
        static string Argument(string flag)
        {
            int i = Array.IndexOf(Args, flag);
            return i >= 0 && i + 1 < Args.Length && !Args[i + 1].StartsWith("-", StringComparison.Ordinal)
                ? Args[i + 1] : null;
        }

        // Textured ribbons follow the floor. Every vertex stays within the damage radius.
        sealed class ArcPatch
        {
            const int Arcs = 20, LongArcs = 10, Points = 7;
            readonly GameObject go;
            readonly Mesh mesh;
            readonly Vector3[] vertices = new Vector3[Arcs * Points * 2];
            readonly Color32[] colors = new Color32[Arcs * Points * 2];

            public ArcPatch(Transform parent, Material material)
            {
                go = new GameObject("Crawling storm arcs");
                go.transform.SetParent(parent, false);
                mesh = new Mesh { name = "Storm arc ribbons" };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                var uv = new Vector2[vertices.Length];
                var triangles = new int[Arcs * (Points - 1) * 6];
                int triangle = 0;
                for (int arc = 0; arc < Arcs; arc++)
                for (int j = 0; j < Points; j++)
                {
                    int i = (arc * Points + j) * 2;
                    uv[i] = new Vector2(j / (float)(Points - 1), 0);
                    uv[i + 1] = new Vector2(uv[i].x, 1);
                    if (j == Points - 1) continue;
                    triangles[triangle++] = i; triangles[triangle++] = i + 1; triangles[triangle++] = i + 2;
                    triangles[triangle++] = i + 2; triangles[triangle++] = i + 1; triangles[triangle++] = i + 3;
                }
                mesh.vertices = vertices;
                mesh.uv = uv;
                mesh.triangles = triangles;
                Hide();
            }

            public void Show(Vector3 point) { go.transform.position = point; go.SetActive(true); }
            public void Hide() => go.SetActive(false);
            public void Dispose() => Destroy(mesh);

            public void Draw(Vector3 center, int seed, float age)
            {
                float charge = Mathf.Clamp01(age / Warning);
                float light = Mathf.Lerp(.70f, 1f, charge);
                for (int arc = 0; arc < Arcs; arc++)
                {
                    bool longArc = arc < LongArcs;
                    float angle = seed + arc * (longArc ? 2f * Mathf.PI / LongArcs : 2.4f)
                        + Mathf.Sin(age * 8f + arc) * .12f;
                    var outwards = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var across = new Vector3(-outwards.z, 0, outwards.x);
                    Vector3 start = longArc ? outwards * Radius : outwards * (1.8f + .2f * (arc % 4)) + across * .28f;
                    Vector3 end = longArc ? outwards * Mathf.Lerp(1.2f, .12f, charge) + across * ((arc % 3 - 1) * .37f) :
                        outwards * Mathf.Lerp(.92f, .30f, charge) - across * .78f;
                    for (int j = 0; j < Points; j++)
                    {
                        float t = j / (float)(Points - 1);
                        float bend = Mathf.Sin((age * 18f + arc * 1.7f) + j * 2.7f) * .33f * Mathf.Sin(t * Mathf.PI);
                        var p = Vector3.Lerp(start, end, t) + across * bend;
                        var width = across * Mathf.Lerp(.14f, longArc ? .25f : .19f, t);
                        int i = (arc * Points + j) * 2;
                        float y = Ground(center + p).y - center.y + .11f;
                        vertices[i] = Vector3.ClampMagnitude(p - width, Radius) + Vector3.up * y;
                        vertices[i + 1] = Vector3.ClampMagnitude(p + width, Radius) + Vector3.up * y;
                        byte alpha = (byte)(255f * light * (.86f + .14f * Mathf.Sin(age * 26f + arc + j)));
                        colors[i] = colors[i + 1] = new Color32(255, 255, 255, alpha);
                    }
                }
                mesh.vertices = vertices;
                mesh.colors32 = colors;
                mesh.RecalculateBounds();
            }
        }

#if UNITY_EDITOR
        const string Toolkit = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/";
        void BindAssets()
        {
            T Load<T>(string path) where T : UnityEngine.Object
            {
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (!asset) throw new InvalidOperationException("[StormStrike] Missing asset " + path);
                return asset;
            }
            electricity = Load<GameObject>(Toolkit + "Demo/Prefabs/Electricity.prefab");
            leader = Load<GameObject>("Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Lightning_01.prefab");
            boltA = Load<GameObject>(Toolkit + "Demo/Prefabs/Lightning Strike.prefab");
            boltB = Load<GameObject>("Assets/Synty/PolygonParticleFX/Prefabs/FX_LightningStrike_01.prefab");
            boltC = Load<GameObject>("Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/Prefabs/Spells/Human_Spell_LightningStrike.prefab");
            steam = Load<GameObject>(Toolkit + "Demo/Prefabs/Thick Smoke.prefab");
            trail = Load<Texture2D>(Toolkit + "Textures/Trails/TrailElectric.png");
            trailShader = Load<Shader>("Assets/Gravemarch/FX/Shaders/GMFxSprite.shader");
            crackle = Load<AudioClip>("Assets/Gravemarch/Audio/Clips/Ambience/fire_burning_flames_crackle_loop_02.wav");
            lightningBlast = Load<AudioClip>("Assets/Gravemarch/Audio/Clips/Skills/electric_lightning_blast_05.wav");
        }

        // Bind owned asset references on the build copy of the scene.
        public sealed class BuildEffects : UnityEditor.Build.IProcessSceneWithReport
        {
            public int callbackOrder => 2;
            public void OnProcessScene(Scene scene, UnityEditor.Build.Reporting.BuildReport report)
            {
                if (report == null || scene.name == Hall || !scene.name.StartsWith("Battle_", StringComparison.Ordinal)) return;
                var root = new GameObject("[Storm Strikes]");
                SceneManager.MoveGameObjectToScene(root, scene);
                var strikes = root.AddComponent<StormStrikes>();
                strikes.enabled = false;
                strikes.BindAssets();
            }
        }
#endif
    }

    public partial class Battle
    {
        // Match the ordinary spawn health even on Cinder fields or between groups.
        internal float StormSoldierHealth => EnemyKind.Skeleton.hp *
            (MarchRun.Active && marchStep != null ? marchStep.health * (1f + .08f * (Mathf.Max(1, wave) - 1)) * TierHp : HpMul());
    }
}
