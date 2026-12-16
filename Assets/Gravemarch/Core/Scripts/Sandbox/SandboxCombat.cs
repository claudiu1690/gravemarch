#if GM_SANDBOX
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    public partial class GM
    {
        void StartForkSandbox()
        {
            var args = Environment.GetCommandLineArgs();
            // 11 Dec owner rule: the sandbox opens straight on the work under review (Sorcerer Paths) unless another mode is named.
            string[] otherModes = { SandboxArena.RuneTestFlag, "-pathsaudition", "-sunderaudition", "-forkreview", "-forkplaytest" };
            bool namedOther = args.Any(a => otherModes.Any(m => string.Equals(a, m, StringComparison.OrdinalIgnoreCase)));
            if (args.Contains(SandboxArena.SorcererPathsFlag, StringComparer.OrdinalIgnoreCase) ||
                args.Contains("-sorcpaths", StringComparer.OrdinalIgnoreCase) || !namedOther)
            {
                StartSorcererPathsSandbox();
                return;
            }
            if (args.Contains(SandboxArena.RuneTestFlag, StringComparer.OrdinalIgnoreCase))
            {
                bool chill = args.Contains(SandboxArena.ChillTestFlag, StringComparer.OrdinalIgnoreCase);
                StartCoroutine(SandboxArena.RunRuneTestSteps(StartRuneTestSandbox(args), "starting the sandbox", chill));
                return;
            }

            string output = null;
            string playtestOutput = null;
            string pathsOutput = null;
            bool pathsAudition = false;
            bool playtesting = false;
            bool sunderingAudition = false;
            try
            {
                int paths = Array.IndexOf(args, "-pathsaudition");
                pathsAudition = paths >= 0;
                int audition = Array.IndexOf(args, "-sunderaudition");
                sunderingAudition = audition >= 0;
                int review = sunderingAudition ? audition : Array.IndexOf(args, "-forkreview");
                if (pathsAudition)
                {
                    pathsOutput = ForkCaptureOutput(paths);
                }
                else if (review >= 0)
                {
                    bool hasDirectory = review + 1 < args.Length && !string.IsNullOrWhiteSpace(args[review + 1]) &&
                        !args[review + 1].StartsWith("-", StringComparison.Ordinal);
                    if (!hasDirectory && !sunderingAudition)
                        throw new ArgumentException("Supply an output directory after -forkreview.");
                    output = hasDirectory ? Path.GetFullPath(args[review + 1]) :
                        Path.Combine(@"D:\Codex\outputs", DateTime.Today.ToString("yyyy-MM-dd",
                            System.Globalization.CultureInfo.InvariantCulture), "Gravemarch", "sunderaudition");
                    Directory.CreateDirectory(output);
                    Application.runInBackground = true;
                    Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
                }
                else
                {
                    int playtest = Array.IndexOf(args, "-forkplaytest");
                    playtesting = playtest >= 0;
                    if (playtesting) playtestOutput = ForkCaptureOutput(playtest);
                }

                var ui = GMUIRoot.Instance;
                if (!ui || !ui.levelUp) throw new InvalidOperationException("The Path sandbox needs the Boot UI.");
                const string field = "Battle_ColdHarrow";
                if (!Application.CanStreamedLevelBeLoaded(field))
                    throw new InvalidOperationException("The Path sandbox needs the Cold Harrow scene.");
                ui.enabled = false;
                // Hide the campaign screens while leaving the canvas and event system available.
                ui.Apply((FlowState)(-1));
                if (ui.banner) ui.banner.Hide();
                HeroKit.Configure(Array.Empty<string>());
                Hero.LegacyAnim = Hero.Manual = Hero.LordSigilOwned = false;
                Hero.AutoAim = true;
                Hero.RunVariant = "c";
                Abilities.On = true;
                campaign = new Campaign();
                Battle.Quiet = true;
                Hero.ClipInvulnerable = true;
                StartCoroutine(Load(field, () =>
                {
                    try
                    {
                        StartBattle();
                        battle.gameObject.AddComponent<SandboxArena>().BeginForkArena(battle, output, sunderingAudition,
                            playtestOutput, pathsOutput);
                    }
                    catch (Exception e) { ReportFailure(e); }
                }));

                string ForkCaptureOutput(int index)
                {
                    if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]) ||
                        args[index + 1].StartsWith("-", StringComparison.Ordinal))
                        throw new ArgumentException($"Supply an output directory after {args[index]}.");
                    string folder = Path.GetFullPath(args[index + 1]);
                    Directory.CreateDirectory(folder);
                    Application.runInBackground = true;
                    return folder;
                }
            }
            catch (Exception e) { ReportFailure(e); }

            void ReportFailure(Exception error)
            {
                if (pathsAudition) SandboxArena.ForkCaptureFailure(pathsOutput, "audition.log", error);
                else if (playtesting) SandboxArena.ForkCaptureFailure(playtestOutput, "forkplaytest.log", error);
                else SandboxArena.ForkReviewFailure(output, error, sunderingAudition);
            }
        }

        void StartSandbox()
        {
            PrepareTrainingSandbox();
            StartCoroutine(Load("Battle_ColdHarrow", StartSandboxBattle));
        }

        void StartSorcererPathsSandbox()
        {
            if (GMUIRoot.Instance) GMUIRoot.Instance.gameObject.SetActive(false);
            HeroKit.Configure(Array.Empty<string>());
            HeroKit.Set("sorcerer");
            Hero.LegacyAnim = Hero.Manual = false;
            Hero.AutoAim = true;
            Hero.RunVariant = "c";
            campaign = new Campaign();
            foreach (string id in SorcererCombat.PathSpellIds)
                if (id != campaign.build.attack.def.id)
                    campaign.build.skills.Add(new OwnedSkill { def = BuildData.Skill(id) });
            Battle.Quiet = true;
            Hero.ClipInvulnerable = true;
            StartCoroutine(Load("Battle_ColdHarrow", () =>
            {
                StartBattle();
                battle.gameObject.AddComponent<SandboxArena>().Begin(battle, sorcererPaths: true);
            }));
        }

        IEnumerator StartRuneTestSandbox(string[] args)
        {
            bool chill = args.Contains(SandboxArena.ChillTestFlag, StringComparer.OrdinalIgnoreCase);
            bool stillWinter = args.Contains("-stillwinter", StringComparer.OrdinalIgnoreCase);
            bool snow = args.Contains(chill ? "-chilltest-snow" : "-stillwinter-snow", StringComparer.OrdinalIgnoreCase);
            string scene = (chill || stillWinter) && snow
                ? SandboxArena.StillWinterSnowScene : "Battle_ColdHarrow";
            if (chill) Debug.Log($"[ChillTest] Starting Rime underfoot on {scene}.");
            else Debug.Log($"[RuneTest] Starting {(stillWinter ? "Still Winter audition" : "layout audit")} on {scene}.");
            if (!Application.CanStreamedLevelBeLoaded(scene))
                throw new InvalidOperationException($"Scene {scene} is missing from this sandbox player.");

            PrepareTrainingSandbox();
            var load = Load(scene, null);
            using var cleanup = load as IDisposable;
            while (load.MoveNext()) yield return load.Current;
            if (SceneManager.GetActiveScene().name != scene)
                throw new InvalidOperationException($"Could not load {scene}.");
            StartSandboxBattle();
        }

        void PrepareTrainingSandbox()
        {
            // Boot still provides the normal camera, audio and combat resources.
            // The arena supplies its own HUD and never opens the campaign screens.
            if (GMUIRoot.Instance) GMUIRoot.Instance.gameObject.SetActive(false);
            HeroKit.Configure(Array.Empty<string>());
            Hero.LegacyAnim = false;
            Hero.RunVariant = "c";
            campaign = new Campaign();
            campaign.build.level = 15;
            Forks.DebugTake(campaign.build, "cleave", ForkSide.A);
            campaign.build.attack.Relevel();
            foreach (var id in SandboxArena.Hotbar)
                AutoPilotStep8Knight.HoldForTest(campaign.build, id);
            EquipSandboxWeapon(Weapons.KnightGreatswordItem);
            Battle.Quiet = true;
            Hero.ClipInvulnerable = true;
        }

        void StartSandboxBattle()
        {
            StartBattle();
            battle.gameObject.AddComponent<SandboxArena>().Begin(battle);
        }

        internal void EquipSandboxWeapon(string id)
        {
            if (id != Weapons.KnightGreatswordItem)
                throw new ArgumentException("The Knight sandbox equips the greatsword.", nameof(id));
            if (battle && Hero.I) DressBody(Hero.I.body);
        }
    }

    public partial class Hero
    {
        OwnedSkill sandboxRequest, reportedWait;

        internal bool ForkPlayReady => state == State.Free && !Stepping && Time.time >= afterRoll &&
            queuedTechnique == null && !Abilities.ForkPlayHarvestPending;

        internal Vector3 ForkPlayAimPoint(Vector3 forward)
        {
            var from = transform.position;
            var point = from + forward * 5f;
            point.y = Horde.GroundY(point, from.y);
            return point;
        }

        Vector3 ForkPlayLeapPoint(Vector3 point, Vector3 forward)
        {
            var grid = Battle.I.nav;
            var from = transform.position;
            if (grid == null) return from;
            if (LeapClear(from, point, grid)) return point;
            foreach (float angle in new[] { 0f, -20f, 20f, -40f, 40f })
            {
                var heading = Quaternion.Euler(0f, angle, 0f) * forward;
                for (float distance = 5f; distance >= 1f; distance -= .5f)
                {
                    var candidate = from + heading * distance;
                    candidate.y = grid.Height(candidate, from.y);
                    if (LeapClear(from, candidate, grid)) return candidate;
                }
            }
            return from;
        }

        internal void SandboxFire(OwnedSkill skill)
        {
            string id = skill.def.id;
            if (Dead) { SandboxCastTrace.Skip(id, "Hero is down"); return; }
            if (id == "harvest")
            {
                Abilities.TestFire(this, skill, transform.forward);
                return;
            }
            if (queuedTechnique != null)
            {
                SandboxCastTrace.Skip(id, "Queued: " + queuedTechnique.def.name);
                return;
            }
            if (state == State.Dodge || Time.time < afterRoll || Stepping)
            {
                SandboxCastTrace.Skip(id, "Movement lock");
                return;
            }
            sandboxRequest = queuedTechnique = skill;
            // TryStartAction consumes the request in the normal free or animation cancel window.
        }

        internal void TraceQueueWait()
        {
            if (reportedWait == queuedTechnique) return;
            reportedWait = queuedTechnique;
            SandboxCastTrace.Skip(queuedTechnique.def.id, "Animation lock (queued)");
        }

        internal void SandboxStopAuto()
        {
            Techniques.ClearQueue();
            if (queuedTechnique == null || queuedTechnique == sandboxRequest) return;
            SandboxCastTrace.Skip(queuedTechnique.def.id, "Auto switched off", nameof(SandboxStopAuto));
            queuedTechnique = reportedWait = null;
        }

        internal void SandboxRevive()
        {
            Hp = HpMax;
            ToFree(.15f);
            Publish();
        }

        internal void ResetForkAudition()
        {
            if (SandboxArena.Current && SandboxArena.Current.KnightPathsInteractive && harvesting && body)
            {
                body.transform.localRotation = spinBase;
                spinT = -1f;
                harvesting = false;
                anim.ClearKnightPose();
            }
            ToFree(.08f);
            intent.Clear();
            ResetForBattle(Battle.Build.level);
        }
    }

    public static partial class Abilities
    {
        internal static bool ForkPlayHarvestPending => HarvestCast.pending?.Live == true;

        internal static void TickForkPlay(Hero hero, float dt)
        {
            // Advance effects started by F without running the automatic skill scanner.
            Forks.RaiseTicked(hero, dt);
            TickCircle(hero, Battle.Build);
            TickBulwark(hero, hero.transform.position);
            TickAegis(hero, hero.transform.position);
            hero.UpdateKnightCleaveWindup();
        }

        internal static void FireForkPlay(Hero hero, OwnedSkill skill)
        {
            Vector3 origin = hero.transform.position;
            switch (skill.def.id)
            {
                case "gravecircle":
                    circle?.EndSilent();
                    circle = null;
                    circlePulseAt = Time.time;
                    TickCircle(hero, Battle.Build);
                    break;
                case "bulwark":
                    bulwarkCharges = WardChargeLimit(skill);
                    TickBulwark(hero, origin);
                    SpendWard(hero, skill, origin);
                    bulwarkCharges = WardChargeLimit(skill);
                    TickBulwark(hero, origin);
                    break;
                case "aegis":
                    float cap = AegisCap(hero, skill);
                    float fill = SeepingShield(skill) ? cap * .6f : cap;
                    if (aegisFill <= 0f) GMAudio.Play("aegis.fill", origin);
                    aegisFill = fill;
                    FxPool.Stop(aegisFx, 0f);
                    aegisFx = null;
                    seepAt = Time.time;
                    TickAegis(hero, origin);
                    if (!SeepingShield(skill))
                    {
                        if (BloodDebt(skill)) OnHit(hero, cap);
                        else ResolveAegisBurst(hero, skill, cap);
                        aegisFill = fill;
                        TickAegis(hero, origin);
                    }
                    break;
                case "harvest":
                    TestFire(hero, skill, hero.transform.forward);
                    return; // SkillFired marks the spin after Blood Tide's wind-up.
            }
            SandboxArena.Current.ForkPlayContact(skill);
        }

        // A seep has no SkillFired event because applying its Bleed is part of the shield tick.
        internal static bool FireForkAudition(Hero hero, OwnedSkill skill)
        {
            var origin = hero.transform.position;
            if (skill.def.id == "bulwark")
            {
                bulwarkCharges = WardChargeLimit(skill);
                TickBulwark(hero, origin);
                OnHit(hero, 1f);
                TickBulwark(hero, origin);
                return false;
            }
            if (skill.def.id == "aegis")
            {
                float cap = AegisCap(hero, skill);
                if (SeepingShield(skill))
                {
                    if (aegisFill < cap * .5f) OnOverheal(hero, cap * .5f - aegisFill);
                    seepAt = Time.time;
                    TickAegis(hero, origin);
                    return true;
                }

                OnOverheal(hero, cap);
                if (BloodDebt(skill))
                {
                    TickAegis(hero, origin);
                    OnHit(hero, cap);
                    TickAegis(hero, origin);
                }
                return false;
            }

            TestFire(hero, skill, hero.transform.forward);
            return false;
        }
    }

    public partial class Battle
    {
        internal void PrepareSandbox()
        {
            GameState.ObjectiveText = "";
            nav?.TickFlow(Hero.I.transform.position);
        }

        internal void ResetForkAudition()
        {
            timers.Clear();
            share.Clear();
            ZoneFx.Clear();
            Missile.Clear();
            FxPool.StopAll();
        }

        internal float ForkAuditionDamage => share.Values.Sum();

        internal void ClearForkCrowd()
        {
            foreach (var foe in Enemy.All.ToArray())
            {
                if (!foe) continue;
                if (foe.Alive) horde.Despawn(foe);
                else foe.timer = 0f; // Return corpses on the horde's next tick.
            }
        }

        internal void FillForkCrowd(bool standing)
        {
            int target = standing ? 17 : 50;
            if (horde.Alive >= target) return;
            var hero = Hero.I.transform;
            var forward = CameraRig.I.Forward;
            var right = Vector3.Cross(Vector3.up, forward);
            var positions = Enemy.All.Where(e => e && e.Alive).Select(e => e.Pos).ToList();
            for (int i = 0; i < 144 && positions.Count < target; i++)
            {
                Vector3 offset;
                if (standing)
                {
                    int column = i % 7;
                    int lane = column % 2 == 0 ? (column + 1) / 2 : -(column + 1) / 2;
                    int row = i / 7;
                    float depth = 3.15f + row * 1.64f;
                    if (depth > 8.6f) break;
                    offset = forward * depth + right * (lane * 1.62f + (row % 2) * .46f);
                }
                else
                {
                    float radius = 3.2f + i % 12 * .68f;
                    offset = Quaternion.Euler(0, i * 137.5f, 0) * hero.forward * radius;
                }

                if (!SandboxSpot(hero.position + offset, out var point)) continue;
                var delta = Flat(point - hero.position);
                if (standing && (Vector3.Dot(delta, forward) < 3f || delta.sqrMagnitude > 81f)) continue;
                float spacing = standing ? 1.45f : .8f;
                if (positions.Exists(p => Flat(p - point).sqrMagnitude < spacing * spacing)) continue;
                var foe = horde.Spawn(kHorde, point, Look(point), false, HpMul(), DmgMul() * .08f);
                if (!foe) continue;
                foe.held = standing;
                positions.Add(foe.Pos);
            }
        }

        internal void ClearSandboxFoes()
        {
            ResetSandboxHorde();
            pendingCalls.Clear();
            captainSlain = true;
            sandboxCaptain = null;
            SandboxCaptainArrived = false;
            GameState.BossName = null;
            GameState.Boss01 = -1f;
            Array.Clear(captainGuardRank, 0, captainGuardRank.Length);
            sweeping = true;
            try { horde.KillAll(true); }
            finally { sweeping = false; }
        }

        bool SandboxSpot(Vector3 desired, out Vector3 spot)
        {
            spot = desired;
            if (nav == null) return false;
            return nav.Snap(desired, 2f, out spot) && nav.Reached(spot) && CaptainBodyFits(spot)
                && Flat(spot - Hero.I.transform.position).sqrMagnitude >= 1.5f * 1.5f;
        }

        internal int RespawnSandboxCrowd()
        {
            ClearSandboxFoes();
            var hero = Hero.I.transform;
            int count = 0;
            for (int i = 0; i < 80 && count < 20; i++)
            {
                // A forward group for the leap and a close ring for strikes.
                float angle = i < 6 ? -20f + i * 8f : (i - 6) * 137.5f;
                float distance = i < 6 ? 6f + i % 2 : 2f + (i % 5) * .65f;
                var offset = Quaternion.Euler(0, angle, 0) * hero.forward * distance;
                if (SandboxSpot(hero.position + offset, out var p) &&
                    horde.Spawn(kHorde, p, Look(p), false, HpMul(), DmgMul())) count++;
            }
            return count;
        }

        internal string SpawnSandboxCaptain()
        {
            if (sandboxCaptain && sandboxCaptain.Alive && !captainSlain) return "Captain already on the field";
            if (pendingCalls.Count > 0) return "Captain's last wave is still rising";
            var hero = Hero.I.transform;
            for (int i = 0; i < 16; i++)
            {
                var offset = Quaternion.Euler(0, i * 22.5f, 0) * hero.forward * 9f;
                if (!SandboxSpot(hero.position + offset, out captainArrival)) continue;
                if (LiveBodies() + 3 > crowdCap) return "Clear space for the captain and guards";
                ArriveSandboxCaptain();
                return "Captain and guards have arrived";
            }
            return "No clear ground for the captain";
        }

        void ArriveSandboxCaptain()
        {
            for (int slot = 0; slot < captainGuardRank.Length; slot++)
            {
                var oldGuard = captainGuardRank[slot];
                if (oldGuard && oldGuard.captainGuardSlot == slot + 1) oldGuard.captainGuardSlot = 0;
                captainGuardRank[slot] = null;
            }
            rallyMoveUntil = 0;
            callsQueued = 0;
            captainSlain = false;
            ArriveCaptain();
        }

        internal bool SandboxCaptainSummoning => sandboxCaptain && HoldingCaptainSummon(sandboxCaptain);
    }
}
#endif
