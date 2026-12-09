using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        const int FxFrameRate = 60;
        static readonly int[] ContactFrames = { 0, 3, 9, 18 };
        readonly List<string> fxShots = new(), zeroParticleFx = new();
        static bool RosterShots => Environment.GetCommandLineArgs().Contains("-rostershots");
        static readonly string[] SharedFxCases = { "gravecircle", "bulwark", "aegis" };
        internal bool CapturingFx { get; private set; }
        internal int? StartKnightLookIndex { get; private set; }

        void ReadKnightLook()
        {
            if (!Environment.GetCommandLineArgs().Contains("-knightlook")) return;
            if (!int.TryParse(Arg("-knightlook"), out int index) || index < 0 || index > KnightLooks.LastIndex)
                throw new ArgumentException("-knightlook requires 0 (Worn soldier), 1 (Knight), 2 (Dark knight), or 3 (Grave champion).");
            ReadKnightLook(index);
        }

        void ReadKnightLook(int index)
        {
            if (HeroKit.Current != HeroKit.Knight)
                throw new InvalidOperationException("-knightlook requires the Knight kit.");
            StartKnightLookIndex = index;
            Note($"Starting at look {index}: {KnightLooks.NameOf(index)} ({KnightLooks.WinsForIndex(index)} Lord wins)");
        }

        internal void SeedKnightLook(Campaign campaign)
        {
            if (StartKnightLookIndex is int index) campaign.SetAutotestKnightLook(index);
        }

        void ReadFxShots()
        {
            if (!Environment.GetCommandLineArgs().Contains("-fxshots")) return;
            string requested = Arg("-fxshots");
            if (string.IsNullOrWhiteSpace(requested) || requested.StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException("Supply -fxshots <comma-separated Knight skill IDs|all>.");

            var available = BuildData.Skills.Where(skill => skill.hero == HeroKit.Knight.id)
                .Select(skill => skill.id).Concat(new[] { "swing", "hit" }).Concat(SharedFxCases).Distinct().ToArray();
            string[] ids = requested.Trim().Equals("all", StringComparison.OrdinalIgnoreCase) ? available :
                requested.Split(',').Select(id => id.Trim().ToLowerInvariant() switch
                {
                    "grave_circle" => "gravecircle",
                    "crimson_aegis" => "aegis",
                    var key => key
                }).Distinct().ToArray();
            foreach (string id in ids)
                if (!available.Contains(id)) throw new ArgumentException($"Unknown Knight FX case '{id}'. Expected {string.Join(", ", available)}.");
            fxShots.AddRange(ids);
        }

        IEnumerator CaptureArmour()
        {
            float at = Time.time + 3f;
            float deadline = Time.realtimeSinceStartup + 20f;
            var hero = Hero.I;
            if (StartKnightLookIndex is int index && hero?.body?.KnightLookName != KnightLooks.NameOf(index))
                throw new InvalidOperationException($"Knight look {index} did not reach the battle hero.");
            while (Time.time < at && Time.realtimeSinceStartup < deadline)
            {
                if (GameState.Flow == FlowState.LevelUp) Pick();
                if (GameState.Flow != FlowState.Battle || !hero || hero.Dead) break;
                Drive(hero);
                FollowMarchAim(hero);
                yield return null;
            }
            if (!hero || hero.Dead || Time.time < at || GameState.Flow != FlowState.Battle)
                throw new InvalidOperationException("The first battle did not reach the 3 s armour capture.");

            yield return new WaitForEndOfFrame();
            using var capture = new CaptureTargets(this);
            capture.Game(capture.frame);
            capture.Write(capture.frame, "armour_game");
            var foreground = capture.Close(hero, null);
            if (foreground) Note($"Armour close camera avoided foreground renderer {foreground.name}");
            capture.Write(capture.close, "armour_close");
        }

        IEnumerator CaptureKnightEffects()
        {
            if (HeroKit.Current != HeroKit.Knight || HeroKit.OldKnight)
                throw new InvalidOperationException("-fxshots requires the current Knight kit.");
            var hero = Hero.I;
            var battle = Battle.I;
            var campaign = GM.I.campaign;
            Quaternion facing = hero.transform.rotation;
            Build originalBuild = Battle.Build;
            bool originalQuiet = Battle.Quiet, originalInvulnerable = Hero.ClipInvulnerable;
            bool originalAbilities = Abilities.On;
            float originalCaptureDelta = Time.captureDeltaTime, originalFixedDelta = Time.fixedDeltaTime;
            var randomState = UnityEngine.Random.state;
            CapturingFx = Battle.Quiet = Hero.ClipInvulnerable = true;
            Time.captureFramerate = FxFrameRate;
            Time.fixedDeltaTime = 1f / FxFrameRate;
            hero.intent.Clear();
            hero.queuedTechnique = null;
            try
            {
                using var capture = new CaptureTargets(this);
                foreach (string id in fxShots)
                {
                    int restUntil = Time.frameCount + FxFrameRate * 3;
                    while (hero.state != Hero.State.Free && Time.frameCount < restUntil) yield return null;
                    if (hero.state != Hero.State.Free) throw new InvalidOperationException($"The Knight did not recover before {id}.");

                    ClearCaptureFoes();
                    FxPool.StopAll();
                    ZoneFx.Clear();
                    Techniques.BattleStart();
                    Abilities.On = true;
                    UnityEngine.Random.InitState(Seed >= 0 ? Seed : 7);
                    campaign.build = Battle.Build = new Build();
                    var skill = BuildData.Skill(id) is SkillDef def ? new OwnedSkill { def = def } : null;
                    if (id == "cleave")
                    {
                        // Marshal's Cleave supplies the circular hit for this capture.
                        Battle.Build.attack = skill;
                        Forks.DebugTake(Battle.Build, id, ForkSide.A);
                    }
                    else if (skill != null) Battle.Build.skills.Add(skill);
                    Abilities.Reset();
                    if (id == "cleave") Abilities.PrimeAutotestCleave(skill);

                    var foes = PlaceCaptureFoes(hero, battle, facing, id);
                    for (int i = 0; i < 8; i++) yield return null; // let the spatial grid and normal follow camera settle
                    var ambient = new HashSet<ParticleSystem>(FindObjectsByType<ParticleSystem>());
                    yield return CaptureEffect(capture, hero, id, skill, foes, ambient);
                }
            }
            finally
            {
                FxPool.StopAll();
                ZoneFx.Clear();
                campaign.build = Battle.Build = originalBuild;
                Battle.Quiet = originalQuiet;
                Abilities.On = originalAbilities;
                Hero.ClipInvulnerable = originalInvulnerable;
                Time.captureDeltaTime = originalCaptureDelta;
                Time.fixedDeltaTime = originalFixedDelta;
                UnityEngine.Random.state = randomState;
                CapturingFx = false;
            }
        }

        IEnumerator CaptureRoster()
        {
            var battle = Battle.I;
            var hero = Hero.I;
            if (!battle || !hero || !Horde.I) throw new InvalidOperationException("Roster capture needs an active battle.");
            var kinds = battle.AutotestRoster().Where(kind => kind != null).Distinct().ToArray();
            if (kinds.Length == 0) throw new InvalidOperationException("The battle has an empty roster.");

            bool quiet = Battle.Quiet, invulnerable = Hero.ClipInvulnerable, abilities = Abilities.On;
            Battle.Quiet = Hero.ClipInvulnerable = true;
            Abilities.On = false;
            hero.intent.Clear();
            var camera = GM.I.cam;
            Vector3 home = hero.transform.position;
            Vector3 ahead = FlatCapture(camera.transform.forward).normalized;
            Vector3 position = home + ahead * 3f;
            if (battle.nav != null && !battle.nav.IsWalk(position))
            {
                if (battle.nav.Snap(position, 3f, out var snapped)) position = snapped;
                else position = home + ahead * 1.5f;
            }
            Vector3 outward = FlatCapture(camera.transform.position - position).normalized;
            if (outward.sqrMagnitude < .01f) outward = -ahead;

            try
            {
                ClearCaptureFoes();
                FxPool.StopAll();
                using var capture = new CaptureTargets(this);
                var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kind in kinds)
                {
                    var models = kind.models.Where(key => Library.GetModel(key)?.prefab).ToArray();
                    if (models.Length == 0)
                        models = (kind.fallback ?? Array.Empty<string>()).Where(key => Library.GetModel(key)?.prefab).Take(1).ToArray();
                    if (models.Length == 0) throw new InvalidOperationException($"Roster model missing for {kind.name}.");
                    foreach (var key in models)
                    {
                        string type = kind.id;
                        if (!used.Add(type))
                        {
                            type += "_" + key;
                            if (!used.Add(type)) continue;
                        }
                        var sample = kind.With(kind.id, kind.name, new[] { key }, kind.scale);
                        var foe = Horde.I.Spawn(sample, position, Quaternion.LookRotation(outward), false, 1f, 0f);
                        if (!foe) throw new InvalidOperationException($"Could not spawn {key} for roster capture.");
                        foe.held = foe.noXp = true;
                        foe.cooldownUntil = float.PositiveInfinity;
                        yield return new WaitForEndOfFrame();
                        string stem = "enemy_" + type;
                        void Frame(string cue)
                        {
                            capture.Roster(foe, outward);
                            capture.Write(capture.close, stem + "_" + cue);
                        }

                        foe.SetMat(0);
                        Frame("normal");
                        foe.SetMat(1);
                        foe.TellGlow(.6f);
                        Frame("tell");
                        foe.TellGlow(-1f);
                        foe.SetMat(2);
                        Frame("flash");
                        foe.SetMat(0, true);
                        foe.FrostAmount(1f);
                        Frame("frost");

                        foe.Die(foe.Pos + outward);
                        float deadline = Time.realtimeSinceStartup + 6f;
                        while (foe && foe.gameObject.activeInHierarchy && foe.timer > .58f && Time.realtimeSinceStartup < deadline)
                            yield return null;
                        yield return new WaitForEndOfFrame();
                        if (!foe || !foe.gameObject.activeInHierarchy || foe.timer > .58f)
                            throw new InvalidOperationException($"Roster fade window missed for {key}.");
                        Frame("fade");
                        ClearCaptureFoes();
                        FxPool.StopAll();
                        yield return null;
                    }
                }
            }
            finally
            {
                Battle.Quiet = quiet;
                Hero.ClipInvulnerable = invulnerable;
                Abilities.On = abilities;
            }
        }

        static void ClearCaptureFoes()
        {
            foreach (var foe in Enemy.All.ToArray())
            {
                if (!foe) continue;
                if (foe.Alive) Horde.I.Despawn(foe);
                else
                {
                    Enemy.All.Remove(foe);
                    Destroy(foe.gameObject);
                }
            }
        }

        static Enemy[] PlaceCaptureFoes(Hero hero, Battle battle, Quaternion facing, string id)
        {
            Vector3 home = battle.heroStart + Vector3.up * .05f;
            float distance = id == "headsmansleap" ? 5.2f : 1.65f;
            Vector2[] offsets = { new(0f, 0f), new(-.8f, .22f), new(.8f, .22f), new(0f, 1f) };
            Vector3[] positions = new Vector3[offsets.Length];
            var nav = battle.nav;
            for (int angle = 0; angle < 360; angle += 45)
            {
                var heading = Quaternion.Euler(0, angle, 0) * facing;
                for (int i = 0; i < offsets.Length; i++)
                    positions[i] = home + heading * new Vector3(offsets[i].x, 0f, distance + offsets[i].y);
                if (nav != null && positions.Any(p => !nav.IsWalk(p) || !nav.Clear(home, p))) continue;

                var controller = hero.GetComponent<CharacterController>();
                controller.enabled = false;
                hero.transform.SetPositionAndRotation(home, heading);
                controller.enabled = true;
                hero.intent.Clear();
                hero.intent.aim = hero.transform.forward;
                hero.hasAimPoint = false;
                GM.I.rig.SnapBehindTarget();
                var foes = new Enemy[positions.Length];
                for (int i = 0; i < foes.Length; i++)
                {
                    var p = positions[i];
                    // Dooming Blow's foes outlive the crit so the held doom strand can be checked.
                    var foe = Horde.I.Spawn(EnemyKind.Skeleton, p, Quaternion.LookRotation(FlatCapture(home - p)), false,
                        id == "doomingblow" ? 400f : 40f, 0f);
                    if (!foe) throw new InvalidOperationException($"Could not spawn skeleton {i + 1} for {id}.");
                    foe.noXp = true;
                    foe.speedAbs = .02f;
                    foe.cooldownUntil = float.PositiveInfinity;
                    foes[i] = foe;
                }
                if (id == "shatterblow") foes[0].ApplyChill(DomainRules.FreezeStacks);
                return foes;
            }
            throw new InvalidOperationException($"No clear staging area near the hero start for {id}.");
        }

        static Vector3 FlatCapture(Vector3 direction) => new Vector3(direction.x, 0f, direction.z);

        IEnumerator CaptureEffect(CaptureTargets capture, Hero hero, string id, OwnedSkill skill, Enemy[] foes,
            HashSet<ParticleSystem> ambient)
        {
            int priorSwings = Hero.SwingsN;
            float priorTechnique = hero.PreviousTechniqueHit;
            bool technique = Techniques.Owns(id);
            bool hitOnly = id == "hit";
            bool shared = SharedFxCases.Contains(id);
            if (!hero.StartAutotestFx(id, skill))
            {
                Debug.LogError($"[AutoPilot] {id} could not start in the capture setup.");
                yield break;
            }

            // End just after the authored tail. Doom has a persistent curse marker and Flurry has later cuts and bleed.
            int tail = Mathf.CeilToInt(FxFrameRate * (id switch
            {
                "doomingblow" => 8.15f,
                "rendingflurry" => 3.5f,
                "gravequake" => 1.55f,
                "rimestomp" => 1.6f,
                "hit" => .65f,
                "gravecircle" => 1.35f,
                _ => .95f
            }));
            int contact = -1, start = -1, peak = -1, peakFrame = -1, midFrame = -1;
            Enemy struck = null;
            string stem = "fx_" + (id switch { "gravecircle" => "grave_circle", "aegis" => "crimson_aegis", _ => id });
            var endOfFrame = new WaitForEndOfFrame();
            for (int frame = 0; frame <= (contact < 0 ? 2 * FxFrameRate : contact + tail); frame++)
            {
                if (id == "cleave") hero.UpdateKnightCleaveWindup();
                if (frame == FxFrameRate / 3 && (id is "bulwark" or "aegis"))
                {
                    Abilities.TestFire(hero, skill, hero.transform.forward);
                    if (id == "aegis") Abilities.aegisFill = 0f;
                    contact = frame;
                }
                yield return endOfFrame;
                // The held ward (Bulwark charge, filled Aegis) before the test fire spends it.
                if (frame == FxFrameRate / 3 - 1 && (id is "bulwark" or "aegis"))
                {
                    capture.Game(capture.mid);
                    capture.Write(capture.mid, stem + "_held");
                }
                struck ??= foes.FirstOrDefault(e => e && e.hp < e.maxHp);
                if (contact < 0 && (technique ? hero.PreviousTechniqueHit != priorTechnique :
                        id == "harvest" || (hitOnly || id == "gravecircle" ? struck != null :
                            !shared && Hero.SwingsN > priorSwings)))
                    contact = frame;

                if (start < 0 && (!hitOnly || contact >= 0))
                {
                    start = frame;
                    capture.Game(capture.frame);
                    capture.Write(capture.frame, stem + "_1");
                }
                // Brief proof frames: contact +0, +50, +150 and +300 ms at the battle camera.
                if (contact >= 0 && Array.IndexOf(ContactFrames, frame - contact) >= 0)
                {
                    capture.Game(capture.mid);
                    capture.Write(capture.mid, $"{stem}_c{Mathf.RoundToInt((frame - contact) * 1000f / FxFrameRate):000}");
                }
                if (start >= 0)
                {
                    int live = LiveParticles(ambient);
                    // A mesh trail or a flinch can be visible with zero particles. In that case use contact for the peak pose.
                    // Harvest's delayed droplets outnumber the slash. Sample the combined pose while the spin mesh is still visible.
                    bool peakWindow = id switch
                    {
                        "harvest" => frame <= contact + Mathf.RoundToInt(.24f * FxFrameRate),
                        "swing" => contact < 0 || frame <= contact + Mathf.RoundToInt(.12f * FxFrameRate),
                        _ => true
                    };
                    if (peakWindow && (live > peak || live == 0 && peak == 0 && frame == contact + (hitOnly ? 2 : 1)))
                    {
                        peak = live;
                        peakFrame = frame;
                        capture.Game(capture.peak);
                        if (!hitOnly) capture.Close(hero, null);
                    }
                    if (hitOnly && frame == contact + 3) capture.Close(hero, struck);
                    if (contact >= 0 && frame >= (peakFrame + contact + tail) / 2 && midFrame <= peakFrame)
                    {
                        capture.Game(capture.mid);
                        midFrame = frame;
                    }
                }
                if (contact >= 0 && frame == contact + tail)
                {
                    capture.Game(capture.frame);
                    capture.Write(capture.peak, stem + "_2");
                    capture.Write(capture.mid, stem + "_3");
                    capture.Write(capture.frame, stem + "_4");
                    capture.Write(capture.close, stem + "_close");
                    int hitFoes = foes.Count(foe => foe && foe.hp < foe.maxHp);
                    float dealt = foes.Where(foe => foe).Sum(foe => foe.maxHp - Mathf.Max(0f, foe.hp));
                    Note($"FX {id}: {peak} live particles at peak, {hitFoes}/{foes.Length} skeletons damaged, {dealt:0} damage dealt (start/peak/mid/end frames {start}/{peakFrame}/{midFrame}/{frame}, contact {contact}, {FxFrameRate} fps)");
                    if (peak == 0) zeroParticleFx.Add(id);
                    yield break;
                }
                yield return null;
            }
            Debug.LogError($"[AutoPilot] {id} did not reach contact.");
        }

        static int LiveParticles(HashSet<ParticleSystem> ambient)
        {
            int count = 0;
            foreach (var system in FindObjectsByType<ParticleSystem>())
                if (!ambient.Contains(system)) count += system.particleCount;
            return count;
        }

        sealed partial class CaptureTargets : IDisposable
        {
            static readonly float[] CloseAngles = { 50f, -50f, 80f, -80f, 25f, -25f, 0f };
            readonly AutoPilot owner;
            readonly Texture2D pixels = new(Screen.width, Screen.height, TextureFormat.RGB24, false);
            internal readonly RenderTexture frame = Target(), peak = Target(), mid = Target(), close = Target();

            internal CaptureTargets(AutoPilot owner) => this.owner = owner;
            static RenderTexture Target() => new(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);

            internal void Game(RenderTexture target)
            {
                if (!target.IsCreated() && !target.Create()) throw new IOException("Could not create the gameplay capture target.");
                ScreenCapture.CaptureScreenshotIntoRenderTexture(target);
            }

            internal Renderer Close(Hero hero, Enemy foe)
            {
                var cam = GM.I.cam;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = close };
                if (!cam || !RenderPipeline.SupportsRenderRequest(cam, request) || !close.IsCreated() && !close.Create())
                    throw new IOException("Could not create the close camera capture target.");

                var position = cam.transform.position;
                var rotation = cam.transform.rotation;
                float fieldOfView = cam.fieldOfView;
                Vector3 focus = hero.transform.position + Vector3.up * 1.05f;
                if (foe) focus = Vector3.Lerp(focus, foe.Pos + Vector3.up * 1.05f, .65f);
                float distance = foe ? 3.1f : 2.5f;
                var occluders = cam.GetComponent<CameraOccluders>();
                Renderer foreground = null;
                Vector3 outward = CloseDirection(hero, CloseAngles[0]);
                float clear = distance;
                if (occluders)
                {
                    // This sphere encloses the 54-degree close camera's near-plane corners.
                    float halfHeight = cam.nearClipPlane * Mathf.Tan(27f * Mathf.Deg2Rad);
                    float padding = new Vector3(halfHeight * cam.aspect, halfHeight, cam.nearClipPlane).magnitude;
                    clear = occluders.ClearShotDistance(focus, outward, distance, padding, out foreground);
                    for (int i = 1; i < CloseAngles.Length && clear < distance; i++)
                    {
                        var candidate = CloseDirection(hero, CloseAngles[i]);
                        float open = occluders.ClearShotDistance(focus, candidate, distance, padding, out _);
                        if (open <= clear) continue;
                        outward = candidate;
                        clear = open;
                    }
                }
                try
                {
                    cam.transform.SetPositionAndRotation(focus + outward * Mathf.Max(cam.nearClipPlane * 2f, clear),
                        Quaternion.LookRotation(-outward));
                    cam.fieldOfView = 54f;
                    RenderPipeline.SubmitRenderRequest(cam, request);
                }
                finally
                {
                    cam.fieldOfView = fieldOfView;
                    cam.transform.SetPositionAndRotation(position, rotation);
                }
                return foreground;
            }

            internal void Roster(Enemy foe, Vector3 outward)
            {
                var cam = GM.I.cam;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = close };
                if (!cam || !RenderPipeline.SupportsRenderRequest(cam, request) || !close.IsCreated() && !close.Create())
                    throw new IOException("Could not create the roster capture target.");
                var position = cam.transform.position;
                var rotation = cam.transform.rotation;
                float fieldOfView = cam.fieldOfView;
                float height = Mathf.Max(1f, foe.model.height * foe.kind.scale);
                bool down = foe.Dead;
                Vector3 focus = foe.Pos + Vector3.up * (down ? height * .14f : height * .48f) -
                    (down ? outward * height * .38f : Vector3.zero);
                Vector3 direction = (outward + Vector3.up * (down ? .72f : .26f)).normalized;
                try
                {
                    cam.transform.SetPositionAndRotation(focus + direction * height * 1.65f, Quaternion.LookRotation(-direction));
                    cam.fieldOfView = 42f;
                    RenderPipeline.SubmitRenderRequest(cam, request);
                }
                finally
                {
                    cam.fieldOfView = fieldOfView;
                    cam.transform.SetPositionAndRotation(position, rotation);
                }
            }

            static Vector3 CloseDirection(Hero hero, float angle) =>
                (Quaternion.Euler(0f, angle, 0f) * hero.transform.forward + Vector3.up * .18f).normalized;

            internal void MarchFoe(Enemy foe)
            {
                var cam = GM.I.cam;
                var focus = foe.Pos + Vector3.up * (foe.MarkerPoint.y - foe.Pos.y) * .44f;
                var outward = (Vector3.ProjectOnPlane(-cam.transform.forward, Vector3.up).normalized + Vector3.up * .52f).normalized;
                RenderMarchSubject(focus, outward, 8.5f, 60f);
            }

            internal void MarchWeapon(Hero hero)
            {
                var weapon = hero.body.Held;
                var chest = hero.transform.position + Vector3.up * 1.24f;
                var side = hero.transform.right;
                Vector3 weaponFocus;
                if (hero.body.StaffAnchor)
                    weaponFocus = hero.body.StaffTip;
                else
                {
                    if (!Gravemarch.FX.RuneBladeGlow.Blade.Measure(weapon, hero.body.rightHand.position, out var blade))
                        throw new InvalidOperationException("The rune capture could not measure the held weapon.");
                    var mount = weapon.transform;
                    weaponFocus = mount.TransformPoint(Vector3.Lerp(blade.pommel, blade.point, .64f));
                    var broadside = Vector3.ProjectOnPlane(mount.TransformDirection(blade.face), Vector3.up);
                    if (broadside.sqrMagnitude > .15f)
                    {
                        if (Vector3.Dot(broadside, side) < 0) broadside = -broadside;
                        side = (side + broadside.normalized).normalized;
                    }
                }
                var focus = Vector3.Lerp(chest, weaponFocus, .60f);
                var outward = (side + hero.transform.forward * .60f + Vector3.up * .16f).normalized;
                RenderMarchSubject(focus, outward, 2.55f, 49f, weapon: true);
            }

            void RenderMarchSubject(Vector3 focus, Vector3 outward, float distance, float fov, bool weapon = false)
            {
                var cam = GM.I.cam;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = close };
                if (!RenderPipeline.SupportsRenderRequest(cam, request) || !close.IsCreated() && !close.Create())
                    throw new IOException("Could not create the march capture target.");
                var position = cam.transform.position;
                var rotation = cam.transform.rotation;
                float fieldOfView = cam.fieldOfView;
                try
                {
                    if (cam.TryGetComponent<CameraOccluders>(out var occluders))
                    {
                        float open = occluders.ClearShotDistance(focus, outward, distance, .35f, out _);
                        if (weapon)
                        {
                            var preferred = outward;
                            foreach (float angle in CloseAngles)
                            {
                                if (open >= distance) break;
                                var candidate = Quaternion.AngleAxis(angle, Vector3.up) * preferred;
                                float clear = occluders.ClearShotDistance(focus, candidate, distance, .35f, out _);
                                if (clear <= open) continue;
                                outward = candidate;
                                open = clear;
                            }
                            distance = Mathf.Max(open, distance * .65f);
                        }
                        else if (open >= distance * .5f) distance = open;
                        else outward = (outward + Vector3.up * .95f).normalized;
                    }
                    cam.transform.SetPositionAndRotation(focus + outward * distance, Quaternion.LookRotation(-outward));
                    cam.fieldOfView = fov;
                    if (weapon) Gravemarch.FX.GMFxWeaponHook.FaceRuneGlow(cam);
                    RenderPipeline.SubmitRenderRequest(cam, request);
                }
                finally
                {
                    cam.fieldOfView = fieldOfView;
                    cam.transform.SetPositionAndRotation(position, rotation);
                    if (weapon) Gravemarch.FX.GMFxWeaponHook.FaceRuneGlow(cam);
                }
            }

            internal void Write(RenderTexture target, string name)
            {
                // The screen copy arrives top-down on D3D. The URP close camera renders into its target directly.
                ReadTarget(target, pixels, screen: target != close);
                File.WriteAllBytes(Path.Combine(owner.dir, name + ".png"), pixels.EncodeToPNG());
                owner.shots++;
                owner.Note($"shot {name}.png");
            }

            static void ReadTarget(RenderTexture target, Texture2D pixels, bool screen)
            {
                var previous = RenderTexture.active;
                try
                {
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    if (screen && SystemInfo.graphicsUVStartsAtTop) FlipScreenRows(pixels);
                }
                finally { RenderTexture.active = previous; }
            }

            static void FlipScreenRows(Texture2D pixels)
            {
                var data = pixels.GetRawTextureData<byte>();
                int stride = pixels.width * 3; // RGB24
                using var row = new NativeArray<byte>(stride, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                for (int y = 0; y < pixels.height / 2; y++)
                {
                    int bottom = y * stride, top = (pixels.height - 1 - y) * stride;
                    NativeArray<byte>.Copy(data, bottom, row, 0, stride);
                    NativeArray<byte>.Copy(data, top, data, bottom, stride);
                    NativeArray<byte>.Copy(row, 0, data, top, stride);
                }
            }

            public void Dispose()
            {
                foreach (var target in new[] { frame, peak, mid, close })
                {
                    target.Release();
                    Destroy(target);
                }
                Destroy(pixels);
            }
        }
    }

    public partial class Battle
    {
        internal IEnumerable<EnemyKind> AutotestRoster()
        {
            if (MarchRun.Active && (arena || regent))
            {
                if (marchKinds.Count == 0) PrepareMarchRoster();
                if (regent)
                    return marchKinds.Values.Append(kRegent).Where(kind => kind != null);

                var roles = new HashSet<MarchRole> { MarchRole.Basic };
                int pale = MarchRoster.Capture(false), host = MarchRoster.Capture(true);
                try
                {
                    foreach (var role in marchKinds.Keys)
                        if (MarchRoster.Met(Host, role)) roles.Add(role);
                    for (int wave = 1; wave <= WaveCount; wave++)
                        foreach (var role in MarchRoster.Opening(MarchRun.Stage + 1, wave, MarchRun.Current))
                        {
                            roles.Add(role);
                            MarchRoster.Meet(Host, role);
                        }
                }
                finally { MarchRoster.Restore(pale, host); }
                var roster = marchKinds.Where(pair => roles.Contains(pair.Key)).Select(pair => pair.Value);
                return lordDuel ? roster.Append(EnemyKind.LordFor(lordDomain, lordName)) : roster;
            }

            if (regent) return new[] { kHorde, kRunner, kArcher, aArmoured, kBearer, kRegent };
            if (arena) return Enumerable.Range(1, WaveCount).SelectMany(WaveDef).Select(group => group.k).Append(aBigBrute);

            return new[] { kHorde, kHeavy, kRunner, kArcher, kCaptain, kElite, kWarden, kChampion };
        }
    }

    public partial class Hero
    {
        internal bool StartAutotestFx(string id, OwnedSkill skill)
        {
            if (!AutoPilot.I) return false;
            if (!AutoPilot.I.CapturingFx || state != State.Free) return false;
            if (id is "bulwark" or "aegis")
            {
                if (id == "aegis") Abilities.FillAutotestAegis(this, skill);
                return skill != null;
            }
            if (id is "harvest" or "gravecircle")
            {
                if (skill == null) return false;
                Abilities.TestFire(this, skill, transform.forward);
                return true;
            }
            if (Techniques.Owns(id)) return TryCastTechnique(skill, false);
            aim = transform.forward;
            intent.attack = true;
            try { return TryStartAction(); }
            finally { intent.attack = false; }
        }
    }

    public static partial class Abilities
    {
        internal static void FillAutotestAegis(Hero hero, OwnedSkill skill)
        {
            if (skill != null) aegisFill = AegisCap(hero, skill) * .75f;
        }

        internal static void PrimeAutotestCleave(OwnedSkill skill)
        {
            if (AutoPilot.I && (AutoPilot.I.CapturingFx || AutoPilot.I.StagingStoreShot)) swings = SkillTracks.CleaveEvery(skill) - 1;
        }
    }
}
