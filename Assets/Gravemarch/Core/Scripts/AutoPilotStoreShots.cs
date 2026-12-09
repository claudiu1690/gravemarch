using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        internal static readonly bool StoreShotsRequested = Environment.GetCommandLineArgs().Contains("-storeshots");
        StoreShotSpec storeShot;
        SortedSet<string> missingStoreEffects;
        bool storeWaitingForCrowd, storeHoldingCrowd;
        Vector3? storeAim;
        Vector3 storeFormationOrigin;
        Dictionary<Enemy, Vector3> storeFormation;
        internal bool StagingStoreShot => storeShot != null;
        internal string StoreShotForks => storeShot?.forks;
        internal static bool StoreHeroPassive => StoreShotsRequested && I && I.storeShot?.heroPassive == true;
        internal static bool StoreHeroWaiting => StoreHeroPassive && I.storeWaitingForCrowd;
        internal static bool StoreEnemiesUnkillable => StoreShotsRequested && I && I.storeShot?.enemiesUnkillable == true;
        internal static bool StoreHoldingCrowd => StoreShotsRequested && I && I.storeHoldingCrowd;
        internal static Vector3? StoreAimDirection => StoreShotsRequested && I ? I.storeAim : null;
        internal static bool StoreFormationActive => StoreShotsRequested && I && I.storeFormation != null;
        internal static bool StoreKeepsEnemy(Enemy enemy) =>
            StoreFormationActive ? I.storeFormation.ContainsKey(enemy) :
            StoreHoldingCrowd && !enemy.hidden && I.StoreCrowdNear(enemy.Pos) &&
            CountStoreEnemies(Hero.I, I.storeShot.Radius) <= I.storeShot.minEnemiesInRadius.count;

        internal static void KeepStoreEnemyInRadius(Enemy enemy, Vector3 before)
        {
            if (!enemy.hidden && !I.StoreCrowdNear(enemy.Pos) && I.StoreCrowdNear(before) &&
                CountStoreEnemies(Hero.I, I.storeShot.Radius) < I.storeShot.minEnemiesInRadius.count)
                enemy.transform.position = before;
        }

        bool StoreCrowdNear(Vector3 at) => Hero.I &&
            (at - Hero.I.transform.position).sqrMagnitude <= storeShot.Radius * storeShot.Radius;

        internal void MissingStoreEffect(string key) => missingStoreEffects?.Add(key);

        IEnumerator RunStoreShots()
        {
            string specPath = Arg("-storeshots");
            if (string.IsNullOrWhiteSpace(specPath)) throw new ArgumentException("Supply -storeshots <spec.json>.");
            var specs = StoreShotSpec.Read(specPath);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var spec in specs)
            {
                spec.hero = (spec.hero ?? Arg("-hero") ?? "knight").ToLowerInvariant();
                spec.knightLook ??= ArgInt("-knightlook", 0);
                spec.weapon = (spec.weapon ?? Arg("-weapon") ?? "greatsword").ToLowerInvariant();
                spec.province ??= Arg("-autotestProvince") ?? "cold_harrow";
                spec.seed ??= ArgInt("-seed", 7);
                spec.startLevel ??= ArgInt("-startlevel", 1);
                spec.forks ??= Arg("-forks") ?? "";
                spec.skills ??= Array.Empty<string>();
                if (spec.cast == null)
                {
                    string technique = Arg("-technique");
                    spec.cast = technique == null ? Array.Empty<StoreShotSpec.Cast>() :
                        new[] { new StoreShotSpec.Cast { skill = technique } };
                    if (technique != null) spec.skills = spec.skills.Append(technique).ToArray();
                }
                spec.Validate();
                if (!names.Add(spec.name)) throw new ArgumentException("Duplicate shot name: " + spec.name);
                for (int i = 0; i < spec.CaptureTimes.Length; i++)
                    foreach (var view in spec.Views)
                    {
                        string file = view.FileName(spec.MomentName(i));
                        if (!files.Add(file)) throw new ArgumentException("Duplicate store-shot filename: " + file);
                    }
            }

            if (specs.Any(spec => spec.Views.Any(view => view.ScreenHud)) && (Screen.width != 1920 || Screen.height != 1080))
                Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            string receipt = Path.Combine(dir, "shots.log");
            File.WriteAllText(receipt, "");
            yield return null; // GM.Start must begin the title load before checking the initial flow.
            yield return WaitFlow(FlowState.Title);
            RequireFlow(FlowState.Title);
            var oldWeapon = Weapons.Override;
            int oldRate = Time.captureFramerate;
            Time.captureFramerate = 60;
            try
            {
                foreach (var spec in specs)
                {
                    for (int i = 0; i < spec.CaptureTimes.Length; i++)
                    {
                        storeShot = spec;
                        yield return RunWithReport(StageStoreShot(receipt, spec, i), quitOnFailure: false);
                        if (GM.I.LoadingScene) throw new InvalidOperationException("The store-shot battle scene is still loading.");
                        if (GM.QuickPlayActive) GM.I.FinishStoreBattle();
                        storeShot = null;
                        yield return WaitFlow(FlowState.Title);
                        RequireFlow(FlowState.Title);
                    }
                }
            }
            finally
            {
                storeShot = null;
                Weapons.Override = oldWeapon;
                Time.captureFramerate = oldRate;
            }
            FinishPlayerTest();
        }

        IEnumerator StageStoreShot(string receipt, StoreShotSpec spec, int index)
        {
            string moment = spec.MomentName(index);
            float captureAfter = spec.CaptureTimes[index], started = Time.realtimeSinceStartup;
            int stagedEnemies = 0;
            var notices = new List<string>();
            var frames = new Dictionary<string, string>();
            storeWaitingForCrowd = true;
            try
            {
                HeroKit.Set(spec.hero);
                ReadKnightLook(spec.knightLook.Value);
                Seed = spec.seed.Value;
                rng = new System.Random(Seed);
                if (!Enum.TryParse<WeaponType>(spec.weapon, true, out var weapon) ||
                    weapon is not (WeaponType.Sword or WeaponType.Axe or WeaponType.Mace or WeaponType.Greatsword) ||
                    !string.Equals(spec.weapon, weapon.ToString(), StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Unknown Knight weapon: " + spec.weapon);
                Weapons.Override = weapon;
                GM.I.StartStoreBattle(spec);
                yield return WaitFlow(FlowState.Battle, 90f);
                RequireFlow(FlowState.Battle);
                var hero = Hero.I;
                var battle = Battle.I;
                if (!hero || !battle || hero.body.KnightLookName != KnightLooks.NameOf(spec.knightLook.Value))
                    throw new InvalidOperationException("The selected Knight look did not reach the battlefield.");

                KeepStoreBattleRunning();
                float begin = battle.time;
                float deadline = Time.realtimeSinceStartup + 60f;
                int wanted = spec.minEnemiesInRadius?.count ?? 0;
                while (true)
                {
                    stagedEnemies = CountStoreEnemies(hero, spec.Radius);
                    bool timeReady = battle.time >= begin + spec.waitSeconds;
                    if (timeReady)
                    {
                        if (stagedEnemies >= wanted) break;
                        if (Time.realtimeSinceStartup >= deadline)
                        {
                            notices.Add($"timeout waiting for crowd ({stagedEnemies}/{wanted})");
                            throw new InvalidOperationException(notices[notices.Count - 1]);
                        }
                    }
                    KeepStoreBattleRunning();
                    yield return null;
                }
                storeWaitingForCrowd = false;
                storeHoldingCrowd = wanted > 0 && spec.formation == null;
                if (spec.heroPassive) hero.ReleaseStoreIdle();
                SetStoreFacing(hero, spec);
                if (spec.formation != null) stagedEnemies = StageStoreFormation(hero, battle, spec);
                if (spec.clearCorpses && spec.cast.Length == 0) ClearStoreDebris();
                missingStoreEffects = new SortedSet<string>(StringComparer.Ordinal);
                Hero.StoreSwing swing = default;
                foreach (var cast in spec.cast)
                {
                    yield return WaitStoreSeconds(cast.delay);
                    string id = cast.skill.Trim().ToLowerInvariant();
                    var skill = Battle.Build.Owned(id);
                    if (skill == null)
                    {
                        notices.Add("missing effect " + id + " (skill not held)");
                        continue;
                    }

                    bool action = Techniques.Owns(id) || id == "cleave";
                    if (action)
                    {
                        float freeBy = Time.time + 3f;
                        while (!hero.StoreCanStartAction && Time.time < freeBy)
                        {
                            KeepStoreBattleRunning();
                            yield return null;
                        }
                    }

                    if (storeAim.HasValue) FaceStoreHero(hero, spec);
                    if (spec.formation != null) StageStoreFormation(hero, battle, spec);
                    if (spec.clearCorpses) ClearStoreDebris();
                    int swings = Hero.SwingsN;
                    Battle.Build.lastSkillId = null;
                    if (!hero.StartStoreCast(id, skill, out string reason))
                    {
                        notices.Add("missing effect " + id + " (" + reason + ")");
                        continue;
                    }

                    // Await an animated cast's real contact before timing the next delay or the still.
                    float contactBy = Time.time + 3f;
                    bool Resolved() => id == "cleave" ? Hero.SwingsN != swings : Battle.Build.lastSkillId == id;
                    while (!Resolved() && Time.time < contactBy)
                    {
                        KeepStoreBattleRunning();
                        yield return null;
                        if (action && hero.state == Hero.State.Free && !Resolved()) break;
                    }
                    if (!Resolved()) notices.Add("missing effect " + id + " (no contact/effect fired, hero state " + hero.state + ")");
                    else if (skill.def.form == Form.Strike || id == "cleave") swing = hero.StoreContactPose(id);
                }

                if (spec.heroAnim == "attack" && !swing.Clip)
                {
                    if (storeAim.HasValue) FaceStoreHero(hero, spec);
                    if (hero.StartStoreCast("cleave", Battle.Build.attack, out string reason, primeCleave: false))
                    {
                        if (spec.cast.Length > 0) swing = hero.StoreContactPose("cleave");
                    }
                    else notices.Add("attack pose could not start (" + reason + ")");
                }
                yield return WaitStoreSeconds(captureAfter);
                FaceStoreHero(hero, spec);
                if (spec.formation != null) StageStoreFormation(hero, battle, spec);
                KeepStoreBattleRunning();
                yield return CaptureStoreFrames(spec, moment, hero, swing, frames, notices);
            }
            finally
            {
                storeWaitingForCrowd = storeHoldingCrowd = false;
                storeAim = null;
                storeFormation = null;
                if (Hero.I) Hero.I.ClearStorePose();
                if (missingStoreEffects is { Count: > 0 })
                    notices.Add("missing effect assets " + string.Join(", ", missingStoreEffects));
                missingStoreEffects = null;
                if (frames.Count != spec.Views.Length)
                {
                    if (spec.formation == null && stagedEnemies >= (spec.minEnemiesInRadius?.count ?? 0) && Hero.I &&
                        spec.minEnemiesInRadius is { count: > 0 } minimum)
                    {
                        int count = CountStoreEnemies(Hero.I, spec.Radius);
                        if (count < minimum.count) notices.Add($"crowd dropped below minimum ({count}/{minimum.count})");
                    }
                    notices.Add("capture failed");
                }
                string entry = FormattableString.Invariant(
                    $"args={spec.ToLog()} moment={moment} captureAfter={captureAfter:0.###} stagedEnemies={stagedEnemies} radius={spec.Radius:0.##} elapsedSeconds={Time.realtimeSinceStartup - started:0.000}");
                string status = notices.Count == 0 ? "ok" : string.Join(" | ", notices).Replace('\r', ' ').Replace('\n', ' ');
                foreach (var view in spec.Views)
                {
                    string file = view.FileName(moment) + ".png";
                    string detail = frames.TryGetValue(file, out var frame) ? frame : "written=false";
                    File.AppendAllText(receipt, $"{entry} file={file} {detail} status={status}{Environment.NewLine}");
                }
                Note($"Store shot {moment}: {status}");
            }
        }

        static void ClearStoreDebris()
        {
            Horde.I.ClearStoreCorpses();
            Gravemarch.FX.GMFxLoot.Clear();
            foreach (var (key, go) in FxPool.LiveFrom(0))
                if (key == "chest" || key.StartsWith("chest_", StringComparison.Ordinal) ||
                    key.StartsWith("loot_", StringComparison.Ordinal) || key.StartsWith("lord_sigil_", StringComparison.Ordinal))
                    FxPool.Stop(go, 0f);
            FxPool.Tick();
        }

        IEnumerator WaitStoreSeconds(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                KeepStoreBattleRunning();
                yield return null;
            }
        }

        void KeepStoreBattleRunning()
        {
            if (GameState.SigilChoiceOpen) GameRequests.ResolveSigilChoice?.Invoke(true);
            if (GameState.Flow == FlowState.LevelUp) Pick();
            if (GameState.Flow is not (FlowState.Battle or FlowState.LevelUp) || !Battle.I || Battle.I.over)
                throw new InvalidOperationException("The battle ended before the store shot could be staged.");
            CheckStoreCrowd();
        }

        void CheckStoreCrowd()
        {
            if (storeHoldingCrowd && Hero.I)
            {
                int count = CountStoreEnemies(Hero.I, storeShot.Radius);
                if (count < storeShot.minEnemiesInRadius.count)
                    throw new InvalidOperationException($"Store-shot crowd dropped below its minimum ({count}/{storeShot.minEnemiesInRadius.count}).");
            }
        }

        static int CountStoreEnemies(Hero hero, float radius)
        {
            int count = 0;
            Vector3 at = hero.transform.position;
            float radiusSquared = radius * radius;
            foreach (var enemy in Enemy.All)
                if (enemy && enemy.Alive && !enemy.hidden && (enemy.Pos - at).sqrMagnitude <= radiusSquared)
                    count++;
            return count;
        }

        void SetStoreFacing(Hero hero, StoreShotSpec spec)
        {
            FaceStoreHero(hero, spec);
            if (spec.aim == null && spec.formation == null) return;
            storeAim = hero.transform.forward;
            if (spec.aim is { } aim)
            {
                // A relative view uses the hero's pre-aim heading here and the resolved heading when rendered.
                Vector3 away = -StoreViewOffset(spec, spec.Views[0], hero, GM.I.cam.transform.position);
                away.y = 0f;
                if (away.sqrMagnitude > .0001f) storeAim = away.normalized;
                storeAim = Quaternion.Euler(0f, aim.yawOffset, 0f) * storeAim.Value;
            }
            FaceStoreHero(hero, spec);
            if (spec.aim != null && Vector3.Dot(storeAim.Value,
                StoreViewOffset(spec, spec.Views[0], hero, GM.I.cam.transform.position)) > 0f)
                throw new InvalidOperationException("The resolved aim points toward the first camera. Check yawOffset and the camera offset.");
        }

        void FaceStoreHero(Hero hero, StoreShotSpec spec)
        {
            if (storeAim is Vector3 direction)
            {
                hero.transform.rotation = Quaternion.LookRotation(direction);
                return;
            }
            float? yaw = spec.heroFacing;
            if (yaw == null && !spec.cameraRelative && spec.cameras == null && spec.camera == "free" && spec.yaw.HasValue)
                yaw = Mathf.Atan2(spec.offset.x, spec.offset.z) * Mathf.Rad2Deg + spec.yaw.Value;
            if (yaw.HasValue) hero.transform.rotation = Quaternion.Euler(0f, yaw.Value, 0f);
        }

        int StageStoreFormation(Hero hero, Battle battle, StoreShotSpec spec)
        {
            Vector3 origin = hero.transform.position;
            Vector3 gameEye = GM.I.cam.transform.position;
            var cameraOffsets = spec.Views.Select(view => StoreViewOffset(spec, view, hero, gameEye)).ToArray();
            var horde = Horde.I;
            if (storeFormation != null && origin.x == storeFormationOrigin.x && origin.z == storeFormationOrigin.z &&
                storeFormation.Values.All(IsPastHero))
            {
                SyncStoreFormation(horde);
                horde.RebuildGrid();
                return storeFormation.Count;
            }

            var arc = spec.formation;
            var living = Enemy.All.Where(e => e && e.Alive)
                .OrderBy(e => e.state == Enemy.State.Rising)
                .ThenBy(e => (e.Pos - origin).sqrMagnitude).ThenBy(e => e.serial)
                .Take(arc.count).ToList();
            while (living.Count < arc.count)
            {
                var enemy = battle.SpawnStoreFormationEnemy(origin);
                if (!enemy) throw new InvalidOperationException("Could not spawn the battlefield's horde enemy for the store formation.");
                living.Add(enemy);
            }

            var placements = new Dictionary<Enemy, Vector3>();
            var random = new System.Random(spec.seed.Value);
            Vector3 forward = storeAim.Value;
            float halfArc = arc.arcDegrees * .5f;
            float arcLimit = Mathf.Cos(halfArc * Mathf.Deg2Rad);
            foreach (var enemy in living.OrderByDescending(e => e.Radius).ThenBy(e => e.serial))
            {
                // Give each body a sector to start with, then search the full arc if terrain crowds that sector.
                for (int attempt = 0; attempt < 160; attempt++)
                {
                    float fraction = (float)random.NextDouble();
                    if (attempt < 12) fraction = (placements.Count + fraction) / arc.count;
                    float angle = Mathf.Lerp(-halfArc, halfArc, fraction);
                    float distance = Mathf.Lerp(arc.minDist, arc.maxDist, (float)random.NextDouble());
                    Vector3 candidate = origin + Quaternion.Euler(0f, angle, 0f) * forward * distance;
                    if (!TryStoreGround(horde, enemy.Radius, ref candidate)) continue;
                    Vector3 delta = candidate - origin;
                    delta.y = 0f;
                    float radius = delta.magnitude;
                    if (radius < Mathf.Max(arc.minDist, enemy.Radius + Hero.ContactRadius) || radius > arc.maxDist ||
                        Vector3.Dot(delta / radius, forward) < arcLimit || !IsPastHero(candidate))
                        continue;
                    if (placements.Any(slot =>
                    {
                        Vector3 spacing = slot.Value - candidate;
                        spacing.y = 0f;
                        float clearance = slot.Key.Radius + enemy.Radius + .15f;
                        return spacing.sqrMagnitude < clearance * clearance;
                    })) continue;
                    placements.Add(enemy, candidate);
                    break;
                }
                if (!placements.ContainsKey(enemy))
                    throw new InvalidOperationException($"Store formation fits only {placements.Count}/{arc.count} enemies on walkable ground in the requested arc.");
            }

            var previous = storeFormation;
            storeFormationOrigin = origin;
            storeFormation = placements;
            SyncStoreFormation(horde);
            foreach (var enemy in placements.Keys)
            {
                if (previous?.ContainsKey(enemy) == true) continue;
                enemy.ReleaseToken();
                enemy.SetHidden(false);
                enemy.inTell = false;
                if (enemy.aimFx) { FxPool.Stop(enemy.aimFx, 0f); enemy.aimFx = null; }
                enemy.TellGlow(-1f);
                PoseStoreEnemy(enemy, (float)random.NextDouble());
            }
            // Rising bodies become targetable after their staged pose has been applied.
            horde.RebuildGrid();
            return placements.Count;

            bool IsPastHero(Vector3 point)
            {
                Vector3 delta = point - origin;
                delta.y = 0f;
                return cameraOffsets.All(offset => Vector3.Dot(delta, offset) <= 0f);
            }
        }

        static void PoseStoreEnemy(Enemy enemy, float walkPhase)
        {
            var clip = enemy.anim.Current;
            float time = enemy.anim.Time;
            if (enemy.state is not (Enemy.State.Tell or Enemy.State.Recover) || !clip)
            {
                enemy.state = Enemy.State.Chase;
                clip = Library.AnimClip(enemy.moves.walk ?? "e_walk") ?? Library.AnimClip("e_walk");
                if (!clip) return;
                time = clip.length * walkPhase;
            }
            var animator = enemy.anim.GetComponent<Animator>();
            var culling = animator.cullingMode;
            try
            {
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                enemy.anim.SetStorePose(clip, Mathf.Clamp(time, 0f, Mathf.Max(0f, clip.length - .001f)));
            }
            finally { animator.cullingMode = culling; }
        }

        static bool TryStoreGround(Horde horde, float radius, ref Vector3 point)
        {
            if (horde.nav != null && !horde.nav.Snap(point, .75f, out point)) return false;
            if (horde.nav == null || horde.clampToDisc)
            {
                var fromCentre = point - horde.centre;
                fromCentre.y = 0f;
                if (fromCentre.magnitude + radius > horde.radius) return false;
            }
            float rise = horde.nav != null ? .6f : 4f;
            if (!Physics.Raycast(point + Vector3.up * rise, Vector3.down, out var hit, 2f * rise,
                Horde.GroundMask, QueryTriggerInteraction.Ignore) || hit.normal.y < .65f) return false;
            point = hit.point;
            Vector3 feet = point + Vector3.up * (radius + .2f);
            return !Physics.CheckCapsule(feet, feet + Vector3.up * .7f, radius, Horde.GroundMask, QueryTriggerInteraction.Ignore);
        }

        internal static void SyncStoreFormation(Horde horde)
        {
            if (!StoreFormationActive) return;
            for (int i = Enemy.All.Count - 1; i >= 0; i--)
            {
                var enemy = Enemy.All[i];
                if (!enemy || !enemy.Alive) continue;
                if (!I.storeFormation.TryGetValue(enemy, out Vector3 point))
                {
                    horde.Despawn(enemy); // Return surplus bodies to the pool without a kill or death effect.
                    continue;
                }
                Vector3 toHero = I.storeFormationOrigin - point;
                toHero.y = 0f;
                enemy.transform.SetPositionAndRotation(point, Quaternion.LookRotation(toHero));
                enemy.groundY = point.y;
            }
        }

        internal void DressStoreShotWeapon(HeroBody body)
        {
            if (!StagingStoreShot || Weapons.Current == WeaponType.Greatsword) return;
            string look = Weapons.Current switch { WeaponType.Axe => "axe_A", WeaponType.Mace => "mace_A", _ => "sword_A" };
            if (!body.ApplyWeapon(look, -1)) throw new InvalidOperationException("Missing store-shot weapon look " + look);
        }
    }

    public partial class Battle
    {
        internal Enemy SpawnStoreFormationEnemy(Vector3 at) =>
            horde.Spawn(kHorde, at, Quaternion.identity, rise: false, HpMul(), DmgMul(), prewarned: true);
    }

    public partial class GM
    {
        internal void StartStoreBattle(StoreShotSpec spec)
        {
            string key = spec.province.Replace("_", "").Replace("-", "").Replace(" ", "");
            var field = MarchDeal.Provinces.FirstOrDefault(p =>
                string.Equals(p.Scene, spec.province, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.Name.Replace(" ", ""), key, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.Scene.Substring("Battle_".Length), key, StringComparison.OrdinalIgnoreCase));
            if (!QuickReady || field.Scene == null || !Application.CanStreamedLevelBeLoaded(field.Scene))
                throw new ArgumentException("Battlefield unavailable for store shots: " + spec.province);

            var scratch = new Campaign { look = new HeroLook(), mapSeed = spec.seed.Value };
            AutoPilot.I.SeedKnightLook(scratch);
            foreach (string id in spec.skills)
            {
                var skill = BuildData.Skill(id?.Trim().ToLowerInvariant());
                if (!HeroKit.CanDeal(skill)) throw new ArgumentException("Unknown Knight skill: " + id);
                AutoPilotStep8Knight.HoldForTest(scratch.build, skill.id);
            }
            BeginQuickPlay(scratch, spec.seed.Value, spec.startLevel.Value);
            scratch.build.level = spec.startLevel.Value;
            StartQuickBattle(field.Preview(1, spec.seed.Value));
        }

        internal void FinishStoreBattle() => EndQuickPlay(true);
    }

    public partial class Hero
    {
        internal readonly struct StoreSwing
        {
            internal readonly AnimationClip Clip;
            internal readonly float Seconds;
            internal StoreSwing(AnimationClip clip, float seconds)
            {
                Clip = clip;
                Seconds = seconds;
            }
        }
        bool storePose;
        internal bool StoreCanStartAction => state == State.Free && !Stepping;

        internal void ReleaseStoreIdle()
        {
            intent.Clear();
            intent.aim = transform.forward;
            hasAimPoint = false;
        }

        internal bool StoreLeapTarget(OwnedSkill skill, Vector3 direction, out Vector3 landing)
        {
            Vector3 origin = transform.position;
            landing = origin;
            var grid = Battle.I.nav;
            if (grid == null) return false;
            float minimum = Techniques.For(skill).leap.minimum;
            float maximum = Techniques.LeapFar(skill);
            int steps = Mathf.Max(1, Mathf.CeilToInt((maximum - minimum) / .25f));
            for (int i = 0; i <= steps; i++)
            {
                var point = origin + direction * Mathf.Lerp(maximum, minimum, i / (float)steps);
                point.y = grid.Height(point, point.y);
                if (!LeapClear(origin, point, grid)) continue;
                landing = point;
                return true;
            }
            return false;
        }

        internal bool StartStoreCast(string id, OwnedSkill skill, out string reason, bool primeCleave = true)
        {
            reason = null;
            if (!AutoPilot.StoreShotsRequested || !AutoPilot.I || !AutoPilot.I.StagingStoreShot)
            {
                reason = "store-shot staging is inactive";
                return false;
            }
            bool technique = Techniques.Owns(id);
            if ((technique || id == "cleave") && !StoreCanStartAction)
            {
                reason = Stepping ? "hero is sigil-stepping" : "hero is " + state;
                return false;
            }
            ReleaseStoreIdle();
            if (technique)
            {
                if (!TryCastTechnique(skill, audition: false, storeCast: true, out reason)) return false;
                intent.aim = castAim;
                return true;
            }
            if (id is "bulwark" or "aegis" or "harvest" or "gravecircle")
            {
                Abilities.TestFire(this, skill, transform.forward);
                return true;
            }
            if (id != "cleave")
            {
                reason = "no Knight store-cast handler";
                return false;
            }
            aim = transform.forward;
            if (primeCleave) Abilities.PrimeAutotestCleave(skill);
            intent.attack = true;
            try
            {
                if (TryStartAction() && state == State.Attack) return true;
                reason = "weapon swing could not start for " + Weapons.Current;
                return false;
            }
            finally { intent.attack = false; }
        }

        internal StoreSwing StoreContactPose(string id) => id == "harvest"
            ? new StoreSwing(Library.AnimClip("w_gs_turn"), HarvestPoseTime)
            : new StoreSwing(curClip?.clip, curHitAt);

        internal void PoseStoreSwing(StoreSwing swing)
        {
            storePose = true;
            anim.SetStorePose(swing.Clip, swing.Seconds);
        }

        internal void ClearStorePose()
        {
            if (!storePose) return;
            storePose = false;
            anim.ClearKnightPose();
        }

        internal (string clip, float normalized) StoreAnimation() => anim.StoreAnimation();
        internal IEnumerable<string> StoreBladeEffects()
        {
            if (techniqueBladeFx?.StoreLiveTrail is string technique) yield return technique;
            if (harvestBladeFx?.StoreLiveTrail is string harvest) yield return harvest;
        }

        internal void PoseStoreIdle()
        {
            storePose = true;
            ToFree(0f);
            anim.SetStorePose(null, 0f);
        }
    }
}
