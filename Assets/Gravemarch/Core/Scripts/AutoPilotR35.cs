using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 35 (Core A) proof shots, test runs only (all off unless their flag is given):
    ///   -highshots     the game's high camera (HUD on) at 1:00, 2:00 and 3:00 of a battle once 25+ enemies are alive:
    ///                  35_high_<s>.png (scenery in play with a crowd).
    ///   -rankshots     the game camera, the first moments a captain / elite / boss (red rank) is within 22 m of the hero:
    ///                  35_rank_<n>.png, up to 4, 6 s apart (the Ford colour check: red only on the elites).
    ///   -looksshots    a close camera on the round 35 enemy looks in a real wave (Grave Guard, Grave Ranger, Cinder Legionary,
    ///                  Cinder Hurler, Tomb-bearer, Slag Golem): a shot on sight, one on its hit flash, one as it fades
    ///                  (35_look_<kind>_<n>_<a|flash|fade>.png), up to 3 per kind; the body's material probe is logged.
    ///   -spawnbig      at 0:12 of an Arena, one Arena big brute (Tomb-bearer for the Pale Court, Slag Golem for the Host) is
    ///                  spawned 9 m in front of the hero (the waves never schedule it): proof that the look spawns and fights.
    ///   -quitat <s>    (frame-rate runs) at <s> battle seconds the hero is made mortal and struck down, so the battle ends and
    ///                  report.txt is written (an untouchable -hordefill Arena would otherwise run all twenty waves).
    public partial class AutoPilot
    {
        static readonly string[] R35Args = Environment.GetCommandLineArgs();
        static readonly bool HighShots = R35Args.Contains("-highshots"), RankShots = R35Args.Contains("-rankshots"),
            LooksShots = R35Args.Contains("-looksshots"), SpawnBig = R35Args.Contains("-spawnbig"), OwnerLooks = R35Args.Contains("-ownerlooks");
        bool r36Started; int r36BreakShots, r36BreakWave = -1;
        static readonly string[] R35Looks = { "Grave Guard", "Grave Ranger", "Cinder Legionary", "Cinder Hurler", "Tomb-bearer", "Slag Golem" };
        readonly Dictionary<string, int> r35LookN = new();
        readonly HashSet<int> r35HighDone = new();
        float r35NextLook, r35NextRank; int r35RankN; bool r35BigDone, r35Busy, r35Quit;
        static readonly float QuitAt = Array.IndexOf(R35Args, "-quitat") is int qi && qi >= 0 && qi + 1 < R35Args.Length && float.TryParse(R35Args[qi + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var qv) ? qv : -1f;

        void R35Tick(Battle bt, Hero hero)
        {
            if (!bt || !hero) return;
            R36Tick(bt, hero);   // round 36: -lightshots (AutoPilotR36.cs)
            // round 36: every Arena run shoots the HUD in the first three breaks (the wave plate must agree with the countdown banner)
            if (bt.arena && GameState.ArenaBreak && GameState.ArenaWave >= 1 && GameState.ArenaBreakLeft < 2.5f && GameState.ArenaBreakLeft > 0.3f
                && GameState.Flow == FlowState.Battle && r36BreakShots < 3 && r36BreakWave != GameState.ArenaWave)
            { r36BreakWave = GameState.ArenaWave; r36BreakShots++; Shot($"36_arena_break_after_wave_{GameState.ArenaWave:00}"); }
            if (OwnerLooks) { if (!r36Started && bt.time >= 6f) { r36Started = true; StartCoroutine(R36OwnerLooks(bt, hero)); } return; }
            if (QuitAt > 0 && bt.time >= QuitAt && !hero.Dead)
            { Hero.ClipInvulnerable = false; if (!r35Quit) Note($"-quitat {QuitAt:0}: the hero is struck down at {bt.time:0} s ({(Horde.I ? Horde.I.Alive : 0)} alive)"); r35Quit = true; for (int k = 0; k < 40 && !hero.Dead; k++) hero.TakeHit(99999f, null); }
            if (r35Busy) return;
            if (HighShots && Horde.I != null && Horde.I.Alive >= 20 && Time.frameCount % 10 == 0)
            {
                // a crowd on screen: 20+ living enemies within 22 m of the hero
                int near = 0; Vector3 hp = hero.transform.position;
                foreach (var x in Enemy.All) if (x && !x.Dead && (x.Pos - hp).sqrMagnitude < 22f * 22f) near++;
                if (near >= 20)
                    foreach (int s in new[] { 60, 120, 180 })
                        if (bt.time >= s && bt.time < s + 60 && !r35HighDone.Contains(s)) { r35HighDone.Add(s); StartCoroutine(R35High(bt, $"35_high_{s:000}s")); return; }
            }
            if (RankShots && r35RankN < 4 && Time.time >= r35NextRank)
            {
                var e = Enemy.All.FirstOrDefault(x => x && !x.Dead && x.Rank > 0 && (x.Pos - hero.transform.position).sqrMagnitude < 22f * 22f);
                if (e) { r35NextRank = Time.time + 6f; r35RankN++; Shot($"35_rank_{r35RankN}"); Note($"rank shot {r35RankN}: {e.kind.name} (rank {e.Rank}) {Vector3.Distance(e.Pos, hero.transform.position):0} m from the hero at {bt.time:0} s"); return; }
            }
            if (SpawnBig && !r35BigDone && bt.arena && bt.time >= 12f)
            {
                r35BigDone = true;
                var kind = BattleArena_BigBrute(bt);
                Vector3 fwd = hero.transform.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
                Vector3 p = hero.transform.position + fwd * 9f;
                if (NavGrid.I != null && NavGrid.I.Snap(p, 8f, out var sp)) p = sp; p.y = Horde.GroundY(p, hero.transform.position.y);
                var big = Horde.I ? Horde.I.Spawn(kind, p, Quaternion.LookRotation(-fwd), true, 1f, 1f) : null;
                Note(big ? $"spawned {kind.name} (model {big.model?.key ?? "-"}, scale {kind.scale:0.00}) at {bt.time:0} s for the looks proof" : $"could not spawn {kind.name}");
                if (big) { r35LookN[kind.name] = 0; StartCoroutine(R35Close(big, "35_spawnbig_" + Slug(kind.name), 1.4f)); }
                return;
            }
            if (LooksShots && bt.time >= 6f && Time.time >= r35NextLook)
            {
                r35NextLook = Time.time + 3f;
                Enemy pick = null; int fewest = 99;
                foreach (var e in Enemy.All)
                {
                    if (!e || e.Dead || e.kind == null || !R35Looks.Contains(e.kind.name)) continue;
                    float reach = e.kind.name.Contains("Ranger") || e.kind.name.Contains("Hurler") ? 30f : 16f;   // the ranged kinds keep their distance
                    if ((e.Pos - hero.transform.position).sqrMagnitude > reach * reach) continue;
                    int n = r35LookN.TryGetValue(e.kind.name, out var v) ? v : 0;
                    if (n < 3 && n < fewest) { fewest = n; pick = e; }
                }
                if (pick) { int n = r35LookN[pick.kind.name] = fewest + 1; StartCoroutine(R35Close(pick, $"35_look_{Slug(pick.kind.name)}_{n}", 0f)); }
            }
        }

        static string Slug(string s) => s.ToLowerInvariant().Replace(' ', '_').Replace("-", "");

        /// The Arena's big brute look (BattleArena.ArenaBigBruteLook) with the Arena's own stats.
        static EnemyKind BattleArena_BigBrute(Battle bt)
        {
            var k = Battle.ArenaBigBruteLook(bt.Host, bt.kHeavy);
            k.hp = bt.kHeavy.hp * 7f; k.poise = 200f; k.captain = true; k.xp = 20;
            return k;
        }

        IEnumerator R35High(Battle bt, string name)
        {
            r35Busy = true;
            var rig = CameraRig.I;
            float keep = rig ? rig.zoomTarget : 1f;
            if (rig) rig.SetZoom(1f, true);
            yield return new WaitForSeconds(0.6f);
            while (Time.realtimeSinceStartup - lastShotAt < 0.2f) yield return null;
            Shot(name);
            Note($"{name}: high camera, {(Horde.I ? Horde.I.Alive : 0)} alive");
            yield return new WaitForEndOfFrame();
            yield return null;
            if (rig) rig.SetZoom(keep, true);
            r35Busy = false;
        }

        /// A close camera on one enemy: on sight, on its hit flash (up to 2.5 s), and as it fades after death (up to 4 s).
        IEnumerator R35Close(Enemy e, string name, float after)
        {
            r35Busy = true;
            if (after > 0) yield return new WaitForSeconds(after);
            var rig = CameraRig.I; var cam = GM.I ? GM.I.cam : Camera.main;
            if (!cam || !e) { r35Busy = false; yield break; }
            while (Time.realtimeSinceStartup - lastShotAt < 0.2f) yield return null;
            var keepPos = cam.transform.localPosition; var keepRot = cam.transform.localRotation; float keepFov = cam.fieldOfView;
            bool rigOn = rig && rig.enabled; if (rig) rig.enabled = false;
            var hud = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(cv => cv.enabled && cv.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            foreach (var cv in hud) cv.enabled = false;
            float h = e.model != null ? e.model.height * e.scaleMul : 2f;
            Vector3 side = Vector3.zero; Vector3 lastPos = e.Pos;
            void Aim()
            {
                if (e && !e.Dead) lastPos = e.Pos;
                Vector3 toHero = (Hero.I ? Hero.I.transform.position : lastPos + Vector3.back) - lastPos; toHero.y = 0;
                if (side == Vector3.zero) side = Quaternion.Euler(0, 40f, 0) * (toHero.sqrMagnitude > 0.01f ? toHero.normalized : Vector3.back);
                float d = Mathf.Max(3.6f, h * 2.1f);
                Vector3 cp = lastPos + side * d + Vector3.up * (h * 0.9f);
                cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(lastPos + Vector3.up * (h * 0.55f) - cp));
                cam.fieldOfView = 45f;
            }
            Aim(); yield return null; Aim();
            Shot(name + "_a"); Note($"{name}_a: {e.kind.name}, model {e.model?.key ?? "-"}, {e.MatProbe}");
            yield return new WaitForEndOfFrame();
            // the hit flash is flashUntil (0.06 s, material 2); matFlash is the death fade's flag (material 3)
            float until = Time.time + 3f;
            while (e && !e.Dead && e.flashUntil <= Time.time && Time.time < until) { Aim(); yield return null; }
            if (e && !e.Dead && e.flashUntil > Time.time) { Aim(); Shot(name + "_flash"); Note($"{name}_flash: {e.MatProbe}"); yield return new WaitForEndOfFrame(); }
            until = Time.time + 5f;
            while (e && !e.Dead && Time.time < until) { Aim(); yield return null; }
            if (e && e.Dead)
            {
                until = Time.time + 4f;
                while (e && !e.matFlash && Time.time < until) { Aim(); yield return null; }
                float t0 = Time.time;
                while (e && Time.time - t0 < 0.35f) { Aim(); yield return null; }
                if (e) { Aim(); Shot(name + "_fade"); Note($"{name}_fade: {e.MatProbe}"); yield return new WaitForEndOfFrame(); }
            }
            yield return null;
            foreach (var cv in hud) if (cv) cv.enabled = true;
            cam.fieldOfView = keepFov; cam.transform.localPosition = keepPos; cam.transform.localRotation = keepRot;
            if (rig) rig.enabled = rigOn;
            r35Busy = false;
        }

        /// Round 36 (owner note 11a), -ownerlooks: every round 35 look of the battle's faction, one at a time, spawned 3.2 m in
        /// front of the hero (who stands still and cannot be hurt), shot from its front three-quarter side when it winds up an
        /// attack (36_look_<kind>_a/_b.png, HUD off); then four of each in the crowd under the game's high camera
        /// (36_crowd_<faction>_a/_b.png). The game quits when done.
        IEnumerator R36OwnerLooks(Battle bt, Hero hero)
        {
            camPassActive = true; Hero.ClipInvulnerable = true;
            var looks = bt.Host
                ? new[] { Battle.ArenaArmouredLook(true), EnemyKind.CinderHurler, BattleArena_BigBrute(bt) }
                : new[] { Battle.ArenaArmouredLook(false), bt.kArcher, BattleArena_BigBrute(bt) };
            var rig = CameraRig.I; var cam = GM.I ? GM.I.cam : Camera.main;
            var hud = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(cv => cv.enabled && cv.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            Vector3 hp = hero.transform.position; Vector3 fwd = hero.transform.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Note($"owner looks ({bt.faction}): {string.Join(", ", looks.Select(k => k.name + " [" + string.Join("/", k.models) + "]"))}");
            var keepPos = cam.transform.localPosition; var keepRot = cam.transform.localRotation; float keepFov = cam.fieldOfView;
            foreach (var k in looks)
            {
                bool ranged = k == bt.kArcher || k == EnemyKind.CinderHurler || k.id == "archer";
                Vector3 p = hp + fwd * (ranged ? 9f : 3.2f);
                if (NavGrid.I != null && NavGrid.I.Snap(p, 4f, out var sp)) p = sp; p.y = Horde.GroundY(p, hp.y);
                var e = Horde.I.Spawn(k, p, Quaternion.LookRotation(-fwd), false, 60f, 0.01f);
                if (!e) { Note("could not spawn " + k.name); continue; }
                float until = Time.time + 6f;
                while (e && !e.Dead && Time.time < until && !(e.state == Enemy.State.Tell && e.timer >= e.hitTime * 0.65f)) yield return null;
                if (rig) rig.enabled = false; foreach (var cv in hud) if (cv) cv.enabled = false;
                float h = e.model != null ? e.model.height * e.scaleMul : 2f;
                for (int n = 0; n < 2; n++)
                {
                    Vector3 ep = e.Pos, toHero = hero.transform.position - ep; toHero.y = 0; toHero = toHero.sqrMagnitude > 0.01f ? toHero.normalized : -fwd;
                    // the enemy's front three-quarter: from its right, 65 degrees off the line to the hero, the hero at the frame's edge
                    Vector3 dir = Quaternion.Euler(0, 65f, 0) * toHero;
                    float d = Mathf.Max(3.3f, h * 1.75f);   // close: the body fills most of the frame height
                    Vector3 look = ranged ? ep + Vector3.up * h * 0.55f : Vector3.Lerp(ep + Vector3.up * h * 0.5f, hero.transform.position + Vector3.up * 1.0f, 0.18f);
                    Vector3 cp = ep + dir * d + Vector3.up * (h * 0.62f + 0.3f);
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(look - cp)); cam.fieldOfView = 42f;
                    yield return null;
                    string name = $"36_look_{Slug(k.name)}_{(n == 0 ? "a" : "b")}";
                    Shot(name); Note($"{name}: {k.name}, model {e.model?.key ?? "-"}, {e.MatProbe}, {Vector3.Distance(ep, hero.transform.position):0.0} m from the hero");
                    yield return new WaitForEndOfFrame();
                    yield return new WaitForSeconds(0.35f);
                }
                foreach (var cv in hud) if (cv) cv.enabled = true;
                cam.fieldOfView = keepFov; cam.transform.localPosition = keepPos; cam.transform.localRotation = keepRot;
                if (rig) rig.enabled = true;
                if (e && !e.Dead) e.Hurt(1e9f, hero.transform.position, false, 0f);
                yield return new WaitForSeconds(1.2f);
            }
            // the crowd: four of each look among the regular wave, under the game's own high camera
            int placed = 0;
            for (int i = 0; i < 12; i++)
            {
                var k = looks[i % looks.Length];
                float a = i * 30f * Mathf.Deg2Rad; Vector3 p = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (7f + (i % 3) * 2.5f);
                if (NavGrid.I != null && NavGrid.I.Snap(p, 5f, out var sp)) p = sp; p.y = Horde.GroundY(p, hp.y);
                if (Horde.I.Spawn(k, p, Quaternion.LookRotation(Flat(hp - p)), true, 60f, 0.01f)) placed++;
            }
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f * Mathf.Deg2Rad; Vector3 p = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 11f;
                if (NavGrid.I != null && NavGrid.I.Snap(p, 5f, out var sp)) p = sp; p.y = Horde.GroundY(p, hp.y);
                Horde.I.Spawn(bt.kHorde, p, Quaternion.LookRotation(Flat(hp - p)), true, 60f, 0.01f);
            }
            Note($"crowd: {placed} looks + 24 {bt.kHorde.name} around the hero, {Horde.I.Alive} alive");
            if (rig) rig.SetZoom(1f, true);
            foreach (var cv in hud) if (cv) cv.enabled = false;
            yield return new WaitForSeconds(2.6f);
            Shot($"36_crowd_{(bt.Host ? "cinder" : "pale")}_a"); yield return new WaitForEndOfFrame();
            yield return new WaitForSeconds(1.4f);
            Shot($"36_crowd_{(bt.Host ? "cinder" : "pale")}_b"); yield return new WaitForEndOfFrame();
            yield return new WaitForSeconds(1f);
            Note("owner looks done; quitting");
            Application.Quit(0);
        }
    }
}
