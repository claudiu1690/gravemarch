using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
#if GM_DEBUG
    /// Demon fields proof (2026-12-05), test runs only (-autotest): every battle logs its pacing on the field it was fought
    /// on: seconds with no enemy within 20 m of the hero ("idle"), the average and peak count within 20 m, the hero's share
    /// of time in briar (Thornwald) and the burning ring's kills and ticks (the Chained Ring). It also keeps
    /// <autotest>/near20.txt current (the count within 20 m, the scene, the battle clock) so an outside window capture can
    /// name its frames by the crowd on screen. Proof only.
    [DefaultExecutionOrder(30000)]
    public sealed class AutoPilotFieldPace : MonoBehaviour
    {
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        internal static string ProofFolder { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-autotest");
            if (i < 0 || i + 1 >= a.Length) return;
            ProofFolder = Path.GetFullPath(a[i + 1]);
            var go = new GameObject("Field pace (proof)");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoPilotFieldPace>().file = Path.Combine(ProofFolder, "near20.txt");
        }

        string file, sceneName;
        Battle battle;
        float next, idle, sampled, sumNear, briarT;
        int peak, samples;
        readonly List<Enemy> near = new();

        void Update()
        {
            var bt = Battle.I;
            if (bt != battle)
            {
                if (battle != null) Report();
                battle = bt; sceneName = SceneManager.GetActiveScene().name; idle = sampled = sumNear = briarT = 0; peak = samples = 0; next = 0;
            }
            if (bt && sceneName != SceneManager.GetActiveScene().name) sceneName = SceneManager.GetActiveScene().name;
            if (bt && bt.over && samples > 0) Report();   // the battle's own end (the scene may live on to the quit)
            if (!bt || bt.over || GameState.Flow != FlowState.Battle || !Hero.I || !Horde.I) return;
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            var hp = Hero.I.transform.position;
            near.Clear();
            Horde.I.Query(hp, 20f, near);
            int n = near.Count(e => e && e.Alive);
            samples++; sampled += 0.5f; sumNear += n; peak = Mathf.Max(peak, n);
            if (n == 0) idle += 0.5f;
            if (FloorZone.I && FloorZone.I.Briar(hp) > 0.5f) briarT += 0.5f;
            try { File.WriteAllText(file, $"{n} {SceneManager.GetActiveScene().name} {bt.time.ToString("0", CI)}"); } catch (IOException) { }
        }

        void OnDestroy() { if (battle != null) Report(); }

        void Report()
        {
            if (samples == 0) return;
            string scene = sceneName;
            Debug.Log(FormattableString.Invariant(
                $"[FieldPace] {scene}: sampled {sampled:0} s, idle (none within 20 m) {idle:0} s ({idle / Mathf.Max(1, sampled):P0}), within 20 m average {sumNear / samples:0.0}, peak {peak}; hero in briar {briarT / Mathf.Max(1, sampled):P0}; ring burns: kills {FloorZone.BurnKills}, ticks {FloorZone.BurnTicks}"));
            samples = 0;
        }
    }
#endif

    public partial class Battle
    {
        [Serializable]
        sealed class LordWindow
        {
            public string name, mode;
            public float spawnedAt, diedAt = -1f, heroDiedAt = -1f, seconds, heroLifeLost;
            public float averageFps, fullCrowdFps, fullCrowdSlowestPercentFps;
            public int aliveAtSpawn, aliveAtDeath = -1, courtAliveAtDeath, sigilCasts, frames, fullCrowdFrames;
        }

        internal readonly struct MarchTell
        {
            internal readonly string Source, Move;
            internal readonly int Attack;
            internal readonly float Seconds;
            internal readonly bool OnScreen;

            internal MarchTell(Enemy foe, bool onScreen)
            {
                Source = foe.kind.name;
                Move = foe.curAttack;
                Attack = foe.atkStarted;
                Seconds = foe.hitTime;
                OnScreen = onScreen;
            }
        }

        static readonly float[] LordShotTimes = { 5f, 15f, 30f, 45f, 60f };
        LordWindow lordWindow;
        List<float> fullCrowdFrameTimes;
        Dictionary<int, MarchTell> marchTells;
        MarchTell? projectileTell;
        int lordShotIndex, castsAtLordEntry;
        float frameTimeInLordWindow, damageAtLordEntry, marchHeroDiedAt = -1f;
        bool LordWindowOpen => lordWindow != null && lordWindow.diedAt < 0f && lordWindow.heroDiedAt < 0f;
        static bool MarchProbeRequested => AutoPilot.Requested() || ReviewFlags.ColdStart || ReviewFlags.MarchRetune ||
            ReviewFlags.PaceField != null || ReviewFlags.LordProof;

        void PrepareColdMarch()
        {
            if (!ReviewFlags.ColdStart || !Hero.I) return;
            entryLevel = 1;
            entryXp = pendingLevels = 0;
            levelUpAt = -1f;
            Build = new Build();
            Stats.Points = new Dictionary<Domain, int>();
            Hero.LordSigilOwned = false;
            Hero.I.ResetForBattle(1);
            if (GM.I) GM.I.UseColdMarchBuild(Build);
        }

        void BeginLordProbe(Enemy foe)
        {
            if (!MarchProbeRequested || lordWindow != null) return;
            lordWindow = new LordWindow
            {
                name = foe.kind.name, mode = lordDuel ? "duel" : "horde",
                spawnedAt = time, aliveAtSpawn = LiveMarchFoes(),
            };
            fullCrowdFrameTimes = new List<float>();
            marchTells = new Dictionary<int, MarchTell>();
            damageAtLordEntry = Hero.Dmg;
            castsAtLordEntry = Hero.SigilCasts;
        }

        static int LiveMarchFoes()
        {
            int alive = 0;
            foreach (var foe in Enemy.All)
                if (foe && foe.Alive) alive++;
            return alive;
        }

        void CompleteLordProbe(Enemy foe)
        {
            if (!LordWindowOpen || foe != lord) return;
            lordWindow.diedAt = time;
            lordWindow.aliveAtDeath = LiveMarchFoes();
            if (!lordDuel)
                foreach (var guard in namedMarchCourt)
                    if (guard.foe && guard.foe.Alive && guard.foe.serial == guard.serial) lordWindow.courtAliveAtDeath++;
            SetLordWindowTotals();
        }

        void SetLordWindowTotals()
        {
            float end = lordWindow.diedAt >= 0f ? lordWindow.diedAt : lordWindow.heroDiedAt >= 0f ? lordWindow.heroDiedAt : time;
            lordWindow.seconds = end - lordWindow.spawnedAt;
            lordWindow.heroLifeLost = Hero.Dmg - damageAtLordEntry;
            lordWindow.sigilCasts = Hero.SigilCasts - castsAtLordEntry;
            lordWindow.averageFps = frameTimeInLordWindow > 0f ? lordWindow.frames / frameTimeInLordWindow : 0f;
            if (fullCrowdFrameTimes.Count == 0) return;
            lordWindow.fullCrowdFrames = fullCrowdFrameTimes.Count;
            lordWindow.fullCrowdFps = fullCrowdFrameTimes.Count / fullCrowdFrameTimes.Sum();
            fullCrowdFrameTimes.Sort();
            int count = Mathf.CeilToInt(.01f * fullCrowdFrameTimes.Count);
            float slowest = 0f;
            for (int i = fullCrowdFrameTimes.Count - count; i < fullCrowdFrameTimes.Count; i++)
                slowest += fullCrowdFrameTimes[i];
            lordWindow.fullCrowdSlowestPercentFps = count / slowest;
        }

        void RecordMarchHeroDeath()
        {
            if (!MarchRun.Active || !MarchProbeRequested) return;
            marchHeroDiedAt = time;
            if (!LordWindowOpen) return;
            lordWindow.heroDiedAt = time;
            SetLordWindowTotals();
        }

        internal void SampleLordProbeFrame()
        {
            if (!LordWindowOpen || GameState.Flow != FlowState.Battle || Time.deltaTime <= 0f) return;
            lordWindow.frames++;
            frameTimeInLordWindow += Time.unscaledDeltaTime;
            int alive = 0;
            foreach (var foe in Enemy.All)
            {
                if (!foe || !foe.Alive) continue;
                alive++;
                if (foe.state == Enemy.State.Tell &&
                    (!marchTells.TryGetValue(foe.serial, out var tell) || tell.Attack != foe.atkStarted))
                {
                    Vector3? mark = foe.curAttack is "l_leap" or "e_slam" or "e_slam_elite" or "rune_ring" ? foe.slamAt : null;
                    RecordMarchTell(foe, mark);
                }
            }
            if (alive >= 80 && Time.unscaledDeltaTime > 0f) fullCrowdFrameTimes.Add(Time.unscaledDeltaTime);
            if (lordShotIndex < LordShotTimes.Length && time - lordWindow.spawnedAt >= LordShotTimes[lordShotIndex])
                LogLordFrame(LordShotTimes[lordShotIndex++]);
        }

        static bool InFrame(Camera camera, Vector3 pos)
        {
            if (!camera) return false;
            var vp = camera.WorldToViewportPoint(pos);
            return vp.z > 0f && vp.x is >= 0f and <= 1f && vp.y is >= 0f and <= 1f;
        }

        static Vector3 MarchHead(Enemy foe) => foe.headBone ? foe.headBone.position : foe.MarkerPoint - Vector3.up * (.35f * foe.scaleMul);

        internal void RecordMarchTell(Enemy foe, Vector3? mark = null)
        {
            if (!LordWindowOpen || !foe) return;
            var camera = GM.I ? GM.I.cam : null;
            bool visible = InFrame(camera, MarchHead(foe)) || InFrame(camera, foe.Pos) ||
                mark.HasValue && InFrame(camera, mark.Value);
            marchTells[foe.serial] = new MarchTell(foe, visible);
        }

        internal void RecordMarchHit(Enemy source, int projectileRank, float damage)
        {
            if (!LordWindowOpen || damage <= 0f) return;
            var evidence = source ? CaptureMarchTell(source) : projectileTell;
            string name = evidence?.Source ?? (source ? source.kind.name :
                Hero.HitTag ?? (projectileRank == 4 ? "rank 4 projectile or lane" : $"projectile rank {projectileRank}"));
            string metadata = evidence is MarchTell tell
                ? FormattableString.Invariant($"attack={tell.Move}, tell={tell.Seconds:F2}s, onscreen at tell={tell.OnScreen}")
                : "tell and visibility unavailable";
            Debug.Log(FormattableString.Invariant($"[LordHit] {time:F2}s source={name}, {metadata}, incoming={damage:F2}"));
        }

        internal MarchTell? CaptureMarchTell(Enemy source) =>
            LordWindowOpen && source && marchTells.TryGetValue(source.serial, out var tell) && tell.Attack == source.atkStarted
                ? tell : null;

        // A projectile reports the tell it was released from without becoming a melee attacker for wards and retaliation.
        internal void ApplyMarchProjectileHit(Hero hero, float damage, int rank, MarchTell? tell, Vector3? attackerAt = null, bool hazard = false)
        {
            var previous = projectileTell;
            projectileTell = tell;
            try { hero.TakeHit(damage, null, rank, attackerAt, hazard); }
            finally { projectileTell = previous; }
        }

        void LogLordFrame(float target)
        {
            if (!lord || !lord.Alive || !GM.I || !GM.I.cam) return;
            var camera = GM.I.cam;
            Vector3 head = MarchHead(lord);
            float lordHeight = head.y - lord.Pos.y, tallestHeight = 0f;
            int inFrame = 0;
            foreach (var foe in Enemy.All)
            {
                if (!foe || !foe.Alive || foe == lord) continue;
                var otherHead = MarchHead(foe);
                if (!InFrame(camera, otherHead) && !InFrame(camera, foe.Pos)) continue;
                inFrame++;
                tallestHeight = Mathf.Max(tallestHeight, otherHead.y - foe.Pos.y);
            }
            Debug.Log(FormattableString.Invariant($"[LordFrame] line={MarchRun.Current.Line} target={target:F0}s actual={time - lordWindow.spawnedAt:F2}s foesInFrame={inFrame} head={lordHeight:F2}m tallestOther={tallestHeight:F2}m headInFrame={InFrame(camera, head)} feetInFrame={InFrame(camera, lord.Pos)}"));
#if GM_DEBUG
            if (ReviewFlags.LordProof && AutoPilotFieldPace.ProofFolder is string folder)
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"lord-{MarchRun.Current.Line}-{lordWindow.mode}-{target:00}s.png"));
#endif
        }

        void LogMarchBattleProbe(bool won)
        {
            if (!MarchRun.Active || !MarchProbeRequested) return;
            var node = MarchRun.Current;
            if (lordWindow != null)
            {
                if (LordWindowOpen) SetLordWindowTotals();
                Debug.Log($"[LordWindow] line={node.Line} {JsonUtility.ToJson(lordWindow)}");
            }
            if (node.Line is < 2 or > 4) return;
            var field = SceneManager.GetActiveScene().name;
            int seed = ReviewFlags.DealSeed ?? (GM.I ? GM.I.campaign?.mapSeed ?? AutoPilot.Seed : AutoPilot.Seed);
            Debug.Log(FormattableString.Invariant($"[MarchPace] {field} line={node.Line} seed={seed} mode={(ReviewFlags.ColdStart ? "cold" : "carried")} values={(ReviewFlags.MarchRetune ? "candidate" : "baseline")} entryLevel={entryLevel} won={won} seconds={time:F2} heroDiedAt={marchHeroDiedAt:F2}"));
            foreach (var result in MarchWaveResults)
            {
                float farShare = result.spawns > 0 ? (float)result.farSpawns / result.spawns : 0f;
                Debug.Log(FormattableString.Invariant($"[MarchPaceWave] line={node.Line} farShare={farShare:F3} {JsonUtility.ToJson(result)}"));
            }
        }
    }

    public partial class GM
    {
        internal void UseColdMarchBuild(Build fresh)
        {
            campaign.CommitBattleCarry();
            campaign.build = fresh;
            campaign.BeginBattleCarry();
            PublishSkills();
        }
    }
}
