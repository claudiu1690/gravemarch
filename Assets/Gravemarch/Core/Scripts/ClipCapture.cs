using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Motion clips for the owner (round 5): `Gravemarch.exe -clips <dir> [-legacyanim]` plays scripted moves on
    /// Cold Harrow with no horde and writes PNG frame sequences at a fixed 30 fps into <dir>/<name>/f_0000.png
    /// (game camera, plus a closer side view for locomotion). -legacyanim records the round-4 Synty set as "_before".
    public class ClipCapture : MonoBehaviour
    {
        public static bool Active;
        string dir, suffix;
        readonly List<string> log = new();

        public static bool Requested() => Environment.GetCommandLineArgs().Any(a => a == "-clips");

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        void Awake()
        {
            Active = true;
            Hero.LegacyAnim = Environment.GetCommandLineArgs().Any(a => a == "-legacyanim");
            suffix = Hero.LegacyAnim ? "_before" : "_after";
            dir = Arg("-clips") ?? "clips";
            if (!Path.IsPathRooted(dir)) dir = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, dir));
            Directory.CreateDirectory(dir);
            Battle.Quiet = true;
            Hero.ClipInvulnerable = true;
            Hero.Manual = true;   // round 9: the scripted clips press the buttons themselves
        }

        void Start() { StartCoroutine(Run()); }

        IEnumerator WaitFlow(FlowState f) { float end = Time.realtimeSinceStartup + 60f; while (GameState.Flow != f && Time.realtimeSinceStartup < end) yield return null; }

        IEnumerator Run()
        {
            yield return WaitFlow(FlowState.Title);
            yield return new WaitForSecondsRealtime(1f);
            GameRequests.StartNewGame?.Invoke();
            yield return WaitFlow(FlowState.CreateHero);
            var look = GameState.HeroDraft; look.hair = 3; look.beard = 2; look.skinTone = 1; look.hairColour = 1;
            GameRequests.ConfirmHero?.Invoke(look);
            yield return WaitFlow(FlowState.ConquestMap);
            yield return new WaitForSecondsRealtime(1f);
            // round 18: -clipprovince <id> (opened for the clip if not attackable)
            string cprov = Arg("-clipprovince") ?? "cold_harrow";
            var cpv = GameState.Provinces.FirstOrDefault(p => p.id == cprov);
            if (cpv != null && !cpv.attackable) GM.I.DevOpen(cprov);
            GameRequests.AttackProvince?.Invoke(cprov);
            yield return WaitFlow(FlowState.Battle);
            yield return new WaitForSecondsRealtime(1.5f);
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;   // clean frames: no HUD
            var h = Hero.I; h.autopilot = true;
            var rig = CameraRig.I;
            Vector3 home = h.transform.position;
            Vector3 fwd = Flat(Battle.I ? Battle.I.centre - home : Vector3.forward);

            bool skillsOnly = Arg("-clipset") == "skills";
            bool comboOnly = Arg("-clipset") == "combo";   // round 5b: only the combo clips again
            // round 6: -clipset run (run_<variant>_<view>, with -runvariant) and -clipset enemy (wind-up, hit, frozen)
            bool runOnly = Arg("-clipset") == "run", enemyOnly = Arg("-clipset") == "enemy";
            if (runOnly)
                foreach (var view in new[] { "game", "side" })
                    yield return Clip($"run_{Hero.RunVariant}_{view}", 3.5f, view, t => Intent(fwd, fwd));
            if (enemyOnly) yield return EnemyFeedback(h, fwd);
            if (Arg("-clipset") == "cardaudit") { yield return CardAudit(h, fwd); Application.Quit(); yield break; }
            if (Arg("-clipset") == "grips") { yield return Grips(h, fwd); }
            if (Arg("-clipset") == "grips33") { yield return Grips33(h, fwd); Application.Quit(); yield break; }   // round 33
            if (Arg("-clipset") == "flow") { yield return Flow(h, fwd); Application.Quit(); yield break; }   // round 24
            if (Arg("-clipset") == "duel") { yield return Duel(h, fwd); Application.Quit(); yield break; }   // round 29
            if (Arg("-clipset") == "regentsword") { yield return RegentSword(h, fwd); Application.Quit(); yield break; }   // round 30
            if (Arg("-clipset") == "regentbody") { yield return RegentBody(h, fwd); Application.Quit(); yield break; }   // round 31
            if (Arg("-clipset") == "wallends") { yield return WallEnds(h); Application.Quit(); yield break; }   // round 25
            // round 7: a crowd fight with several Sigil spells
            bool crowd = Arg("-clipset") == "crowd";
            if (crowd) yield return CrowdSpells(h, fwd);
            // round 9: the wheel zoom from the high war-table camera down to third person, over a crowd
            // round 11: each always-on ability in a crowd, a full build, a flask refill (high camera, auto-aim)
            bool abilClip = Arg("-clipset") == "abilities";
            if (abilClip) yield return AbilityClips(h);
            bool zoomClip = Arg("-clipset") == "zoom";
            if (zoomClip && Horde.I)
            {
                Vector3 s0 = Battle.I.heroStart;
                for (int i = 0; i < 48; i++)
                {
                    float ang = i / 48f * Mathf.PI * 2f * 3f, rad = 3.5f + (i % 4) * 2.2f;
                    var sp = s0 + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * rad;
                    var e = Horde.I.Spawn(EnemyKind.Skeleton, sp, Quaternion.LookRotation(s0 - sp), false, 40f, 0f);
                    if (e) e.cooldownUntil = float.MaxValue;
                }
                if (rig) rig.SetZoom(1f, true);
                yield return Clip("camera_zoom", 6f, "game", t => { if (rig) rig.SetZoom(t < 1f ? 1f : Mathf.Max(0f, 1f - (t - 1f) / 3.5f), false); return Intent(Vector3.zero, fwd); });
                if (rig) rig.SetZoom(1f, true);
                Clear();
            }
            // round 15 (owner: "if i try to move while attacking i'm blocked"): run through a crowd with auto-attack on
            bool moveAtk = Arg("-clipset") == "moveattack";
            if (moveAtk && Horde.I)
            {
                Vector3 right0 = Vector3.Cross(Vector3.up, fwd);
                foreach (var view in new[] { "game", "side" })
                {
                    Vector3 s0 = Battle.I.heroStart;
                    for (int i = 0; i < 36; i++)
                    {
                        float ang = i / 36f * Mathf.PI * 2f * 3f, rad = 2.2f + (i % 4) * 1.6f;
                        var sp = s0 + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * rad;
                        var e = Horde.I.Spawn(EnemyKind.Skeleton, sp, Quaternion.LookRotation(s0 - sp), false, 60f, 0f);
                        if (e) e.cooldownUntil = float.MaxValue;
                    }
                    float r0 = Hero.RootedInStrike, m0 = Hero.MoveInputInStrike;
                    yield return Clip($"move_attack_{view}", 6f, view, t =>
                    {
                        if (t < 2.0f) return Intent(fwd, fwd);
                        if (t < 3.6f) return Intent(right0, fwd);
                        if (t < 4.6f) return Intent(-fwd, fwd);
                        return Intent(-right0, fwd);
                    });
                    log.Add($"move_attack_{view}: with move input during swings {Hero.MoveInputInStrike - m0:0.00} s, rooted {Hero.RootedInStrike - r0:0.00} s");
                    Clear();
                }
            }
            // round 17 (owner: "the roll animation doesn't work anymore"): swing on the run through dummies, roll mid-swing
            bool rollClip = Arg("-clipset") == "roll";
            if (rollClip && Horde.I)
            {
                // the foot rings (Bulwark, Grave Circle) show whether ground auras keep still while the hero turns (round 17)
                foreach (var id in new[] { "bulwark", "gravecircle" })
                {
                    var def = BuildData.Skill(id);
                    if (def != null && Battle.Build != null && Battle.Build.Owned(id) == null) Battle.Build.skills.Add(new OwnedSkill { def = def });
                }
                Vector3 right1 = Vector3.Cross(Vector3.up, fwd);
                foreach (var view in new[] { "game", "side" })
                {
                    Vector3 s0 = Battle.I.heroStart;
                    for (int i = 0; i < 24; i++)
                    {
                        float ang = i / 24f * Mathf.PI * 2f * 2f, rad = 2.4f + (i % 3) * 1.8f;
                        var sp = s0 + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * rad;
                        var e = Horde.I.Spawn(EnemyKind.Skeleton, sp, Quaternion.LookRotation(s0 - sp), false, 60f, 0f);
                        if (e) e.cooldownUntil = float.MaxValue;
                    }
                    yield return Clip($"roll_{view}", 5f, view, t =>
                    {
                        var it = Intent(t < 2.6f ? fwd : right0r(), fwd);
                        it.dodge = (t >= 1.3f && t < 1.35f) || (t >= 3.4f && t < 3.45f);
                        return it;
                    });
                    Clear();
                }
                Vector3 right0r() => right1;
            }
            // round 17 (owner: skeleton archers): four archers draw, loose and reload at a standing hero (invulnerable)
            bool archerClip = Arg("-clipset") == "archers";
            if (archerClip && Horde.I)
            {
                Vector3 s0 = Battle.I.heroStart, sd = Vector3.Cross(Vector3.up, fwd);
                Hero.ClipInvulnerable = true;
                foreach (var view in new[] { "game", "fixed" })
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 sp = s0 + fwd * (view == "fixed" ? 6.5f : 12f) + sd * ((i - 1.5f) * 2.2f); sp.y = Horde.GroundY(sp, s0.y);
                        Horde.I.Spawn(EnemyKind.SkeletonArcher, sp, Quaternion.LookRotation(-fwd), false, 60f, 0.05f);
                    }
                    yield return Clip($"archers_{view}", 6f, view, t => Intent(Vector3.zero, fwd));
                    Clear();
                }
                Hero.ClipInvulnerable = false;
            }
            // ---------------------------------------------------------------- round 18 clip sets
            // -clipset nav [-navoff]: twenty dead start on a 20 m ring round the hero (beyond the rails, inside the valley's
            // slopes and rocks on a march scene) and walk in. -navoff = the round-17 horde (straight steering, the field disc).
            bool navClip = Arg("-clipset") == "nav";
            if (navClip && Horde.I && Battle.I)
            {
                bool off = Environment.GetCommandLineArgs().Any(a => a == "-navoff");
                if (off) { Horde.I.nav = null; Horde.I.clampToDisc = true; }
                Horde.RiseStyle = 0;
                Vector3 s0 = Battle.I.heroStart;
                var rnd = new System.Random(7);
                for (int i = 0; i < 20; i++)
                {
                    float a = i / 20f * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.2f;
                    Vector3 p = s0 + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 20f;
                    if (!off && Horde.I.nav != null) { if (!Horde.I.nav.Snap(p, 6f, out p)) continue; }
                    else p.y = Horde.GroundY(p, s0.y);
                    var e = Horde.I.Spawn(EnemyKind.Skeleton, p, Quaternion.LookRotation(Flat(s0 - p)), false, 60f, 0f);
                    if (e) e.cooldownUntil = float.MaxValue;
                }
                string tag = off ? "before" : "after";
                yield return Clip($"nav_{Battle.I.provinceName.Replace(' ', '_')}_{tag}", 8f, "high", t => Intent(Vector3.zero, fwd));
                Clear();
            }
            // -clipset ranks: each rank of the attacked province's faction in a row, standing still, with the HUD and the rank
            // markers on; a game-camera view and a lower view. -clipfaction cinder|pale overrides the province's faction.
            bool ranksClip = Arg("-clipset") == "ranks";
            if (ranksClip && Horde.I && Battle.I)
            {
                string cf = Arg("-clipfaction"); if (cf != null) Battle.I.UseFaction(cf == "cinder" ? "Cinder Host" : "Pale Court");
                var b = Battle.I; Horde.RiseStyle = 0;
                var row = new List<EnemyKind> { b.kHorde, b.kRunner, b.kHeavy, b.kArcher, b.kArcher2, b.kCaptain, b.kElite, b.kWarden, b.kChampion };
                row.RemoveAll(k => k == null);
                Vector3 s0 = b.heroStart, sd = Vector3.Cross(Vector3.up, fwd);
                var placed = new List<(Enemy e, Vector3 p)>();
                // two rows: the specials in front (7 m), the horde kinds behind (10.5 m)
                int nFront = row.Count(k => k.captain || k.elite || k.warden || k.boss), iF = 0, iB = 0, nBack = row.Count - nFront;
                for (int i = 0; i < row.Count; i++)
                {
                    bool front = row[i].captain || row[i].elite || row[i].warden || row[i].boss;
                    Vector3 p = front ? s0 + fwd * 7f + sd * ((iF++ - (nFront - 1) * 0.5f) * 2.4f) : s0 + fwd * 10.5f + sd * ((iB++ - (nBack - 1) * 0.5f) * 1.7f);
                    p.y = Horde.GroundY(p, s0.y);
                    var e = Horde.I.Spawn(row[i], p, Quaternion.LookRotation(-fwd), false, 1000f, 0f);
                    if (e) { e.cooldownUntil = float.MaxValue; e.specialAt = e.special2At = e.slamNextAt = float.MaxValue; placed.Add((e, p)); }
                }
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = true;
                string fac = b.Host ? "cinder" : "pale";
                foreach (var view in new[] { "game", "lineup" })
                {
                    yield return Clip($"ranks_{fac}_{view}", 1.2f, view, t =>
                    {
                        foreach (var (e, p) in placed) if (e && e.Alive) { e.transform.position = p; e.transform.rotation = Quaternion.LookRotation(-fwd); e.cooldownUntil = float.MaxValue; }
                        return Intent(Vector3.zero, fwd);
                    });
                }
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
                log.Add($"ranks {fac}: " + string.Join(", ", placed.Select(x => $"{x.e.kind.name} ({x.e.model?.key}, scale {x.e.kind.scale})")));
                Clear();
            }
            // -clipset spawns: the spawn tells of both factions at 9-12 m in view (Pale Court: out of the ground; the Cinder
            // Host: out of a fire rift, then a file marching in), game camera.
            // -clipset rise: four Pale Court dead rise 7-9 m out (owner: "they raise completely still"), game camera and close
            bool riseClip = Arg("-clipset") == "rise";
            if (riseClip && Horde.I && Battle.I)
            {
                Vector3 s0 = Battle.I.heroStart, sd = Vector3.Cross(Vector3.up, fwd);
                Battle.I.UseFaction("Pale Court");
                foreach (var view in new[] { "game", "close" })
                {
                    bool fired = false;
                    yield return Clip($"rise_pale_{view}", 3.2f, view, t =>
                    {
                        if (!fired && t > 0.3f)
                        {
                            fired = true; Horde.NextTell = 0.8f;
                            for (int i = 0; i < 4; i++)
                            {
                                Vector3 p = s0 + fwd * (view == "close" ? 5.5f + (i % 2) * 1.2f : 8f + (i % 2) * 1.5f) + sd * ((i - 1.5f) * 2.0f); p.y = Horde.GroundY(p, s0.y);
                                var e = Horde.I.Spawn(EnemyKind.Skeleton, p, Quaternion.LookRotation(-fwd), true, 60f, 0f);
                                if (e) e.cooldownUntil = float.MaxValue;
                            }
                        }
                        foreach (var e in Enemy.All) if (e.Alive) e.cooldownUntil = float.MaxValue;
                        return Intent(Vector3.zero, fwd);
                    });
                    Clear();
                }
            }
            // -clipset kinds (lead: "untextured enemies"): every kind of one faction in two rows at the game camera, in four states:
            // normal, hit flash, frozen (Hoarfrost's crust), dying (the fade). -clipfaction pale|cinder.
            bool kindsClip = Arg("-clipset") == "kinds";
            if (kindsClip && Horde.I && Battle.I)
            {
                string cf = Arg("-clipfaction"); if (cf != null) Battle.I.UseFaction(cf == "cinder" ? "Cinder Host" : "Pale Court");
                var b = Battle.I; Horde.RiseStyle = 0; string fac = b.Host ? "cinder" : "pale";
                var row = new List<EnemyKind> { b.kHorde, b.kRunner, b.kHeavy, b.kArcher, b.kArcher2, b.kCaptain, b.kElite, b.kWarden, b.kChampion };
                if (!b.Host) row.Add(EnemyKind.Colossus);
                row.RemoveAll(k => k == null);
                // every model of the horde kind too (eight skeleton bodies, two thralls)
                var bodies = new List<(EnemyKind k, string model)>();
                foreach (var k in row) foreach (var m in k.models.Distinct()) if (Library.GetModel(m) != null) bodies.Add((k, m));
                Vector3 s0 = b.heroStart, sd = Vector3.Cross(Vector3.up, fwd);
                foreach (var state in new[] { "normal", "flash", "frozen", "dying" })
                {
                    var placed = new List<(Enemy e, Vector3 p)>();
                    int perRow = (bodies.Count + 1) / 2;
                    for (int i = 0; i < bodies.Count; i++)
                    {
                        int r = i / perRow, c = i % perRow;
                        Vector3 p = s0 + fwd * (7f + r * 3.2f) + sd * ((c - (perRow - 1) * 0.5f) * 1.9f); p.y = Horde.GroundY(p, s0.y);
                        var one = new EnemyKind { id = bodies[i].k.id, name = bodies[i].k.name, models = new[] { bodies[i].model }, scale = bodies[i].k.scale, elite = bodies[i].k.elite, captain = bodies[i].k.captain, boss = bodies[i].k.boss, warden = bodies[i].k.warden, behaviour = "melee", hp = 1000 };
                        var e = Horde.I.Spawn(one, p, Quaternion.LookRotation(-fwd), false, 1f, 0f);
                        if (e) { e.cooldownUntil = float.MaxValue; placed.Add((e, p)); }
                    }
                    bool done = false;
                    // round 21 (-kindszoom): close and low, three quarter from the side, to check every grip
                    bool zoomK = Environment.GetCommandLineArgs().Contains("-kindszoom");
                    if (zoomK && state != "normal") { foreach (var (e, _) in placed) if (e && Horde.I) Horde.I.Despawn(e); continue; }
                    yield return Clip($"kinds_{fac}_{state}{(zoomK ? "_close" : "")}", 1.0f, zoomK ? "kindsclose" : "kinds", t =>
                    {
                        foreach (var (e, p) in placed)
                        {
                            if (!e || !e.Alive) continue;
                            if (state != "dying") { e.transform.position = p; e.transform.rotation = Quaternion.LookRotation(-fwd); e.cooldownUntil = float.MaxValue; }
                            if (state == "flash") e.SetMat(2);
                            if (state == "frozen" && !e.Frozen) e.ApplyChill(10);
                        }
                        if (state == "dying" && !done && t > 0.1f) { done = true; foreach (var (e, _) in placed) if (e && e.Alive) e.Die(e.Pos - fwd); }
                        return Intent(Vector3.zero, fwd);
                    });
                    log.Add($"kinds {fac} {state}: " + string.Join(", ", placed.Select(x => x.e.model?.key)));
                    Clear(); yield return null;
                }
            }
            bool spawnClip = Arg("-clipset") == "spawns";
            if (spawnClip && Horde.I && Battle.I)
            {
                Vector3 s0 = Battle.I.heroStart, sd = Vector3.Cross(Vector3.up, fwd);
                foreach (var fac in new[] { "Pale Court", "Cinder Host" })
                {
                    Battle.I.UseFaction(fac); Horde.NextTell = 0.8f;
                    var b = Battle.I; bool fired = false;
                    yield return Clip($"spawns_{(b.Host ? "cinder" : "pale")}", 3.5f, "game", t =>
                    {
                        if (!fired && t > 0.4f)
                        {
                            fired = true;
                            for (int i = 0; i < 5; i++)
                            {
                                Vector3 p = s0 + fwd * (10f + (i % 2) * 1.5f) + sd * ((i - 2) * 2.6f); p.y = Horde.GroundY(p, s0.y);
                                var e = Horde.I.Spawn(i == 2 ? b.kCaptain : b.kHorde, p, Quaternion.LookRotation(-fwd), true, 60f, 0f);
                                if (e) e.cooldownUntil = float.MaxValue;
                            }
                        }
                        foreach (var e in Enemy.All) if (e.Alive && e.state == Enemy.State.Chase) e.cooldownUntil = float.MaxValue;
                        return Intent(Vector3.zero, fwd);
                    });
                    Clear();
                }
            }
            if (navClip || ranksClip || spawnClip || riseClip || kindsClip)
            {
                File.WriteAllLines(Path.Combine(dir, "clips_r18_" + Arg("-clipset") + "_" + (Arg("-clipprovince") ?? "cold_harrow") + ".txt"), log);
                Time.captureFramerate = 0; yield return new WaitForSecondsRealtime(0.5f); Application.Quit(); yield break;
            }
            // round 16 (World's horn fix): three horned Cinder Thralls: normal, hit flash, then the death fall and fade
            bool thralls = Arg("-clipset") == "thrallflash";
            if (thralls && Horde.I)
            {
                var tk = new EnemyKind { id = "thrall", name = "Cinder Thrall", models = new[] { "CH_Thrall_A" }, scale = EnemyKind.CinderThrall.scale };
                Vector3 s0 = Battle.I.heroStart, side0 = Vector3.Cross(Vector3.up, fwd);
                var ts = new List<Enemy>();
                for (int i = -1; i <= 1; i++)
                {
                    var e = Horde.I.Spawn(tk, s0 + fwd * 3.0f + side0 * (i * 1.3f), Quaternion.LookRotation(-fwd), false, 500f, 0f);
                    if (e) { e.cooldownUntil = float.MaxValue; ts.Add(e); }
                }
                bool killed = false;
                yield return Clip("thrall_horns", 5f, "fixed", t =>
                {
                    foreach (var e in ts)
                    {
                        if (!e || !e.Alive) continue;
                        e.vel = Vector3.zero;
                        e.SetMat(t > 1.0f && t < 1.7f ? 2 : 0);
                    }
                    if (!killed && t >= 2.0f) { killed = true; foreach (var e in ts) if (e && e.Alive) e.Die(e.Pos - fwd); }
                    return Intent(Vector3.zero, fwd);
                });
                Clear();
            }
            // round 8: Sundering Verdict (the evolved Cleave), forced
            bool verdict = Arg("-clipset") == "verdict";
            if (verdict)
            {
                Battle.Build.skills.Clear();
                Battle.Build.attack.evolved = true;
                Abilities.Reset();
                Dummies(h, fwd, 8, 4.5f);
                yield return Clip("skill_cleave_verdict", 3.2f, "game", t => { var it = Intent(Vector3.zero, fwd); it.attack = t > 0.3f; return it; });
                Clear(); Isolate(h);
            }
            if (runOnly || enemyOnly || crowd || verdict || zoomClip || abilClip || moveAtk || thralls || rollClip || archerClip) skillsOnly = true;
            // locomotion: game camera and side view
            foreach (var view in skillsOnly || comboOnly ? new string[0] : new[] { "game", "side" })
            {
                yield return Clip($"walk{suffix}_{view}", 3.5f, view, t => Intent(fwd * 0.32f, fwd));
                yield return Clip($"run{suffix}_{view}", 3.5f, view, t => Intent(fwd, fwd));
                yield return Clip($"dodge{suffix}_{view}", 3.0f, view, t => { var it = Intent(t < 0.6f ? fwd : Vector3.zero, fwd); it.dodge = t >= 0.6f && t < 0.65f; if (it.dodge) it.move = fwd; return it; });
            }
            // turning and strafing (game camera): run, turn right, strafe left with the aim held, back-pedal
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            if (!skillsOnly && !comboOnly) yield return Clip($"turn_strafe{suffix}_game", 4.0f, "game", t =>
            {
                h.faceAim = t >= 1.8f;
                if (t < 1.0f) return Intent(fwd, fwd);
                if (t < 1.8f) return Intent(right, right);
                if (t < 2.9f) return Intent(-right, fwd);
                return Intent(-fwd, fwd);
            });
            h.faceAim = false;

            // the combo with slashes, on three dummies
            foreach (var view in skillsOnly ? new string[0] : new[] { "game", "side" })
            {
                Dummies(h, fwd, 3, 2.4f);
                yield return Clip($"combo{suffix}_{view}", 4.0f, view, t =>
                {
                    var it = Intent(Vector3.zero, fwd);
                    it.attack = t > 0.2f && t < 2.6f && Time.frameCount % 6 == 0;
                    it.heavy = t > 2.9f && t < 3.0f;
                    return it;
                });
                Clear();
            }

            // each skill (after only)
            Isolate(h);
            if (!Hero.LegacyAnim && !comboOnly && !runOnly && !enemyOnly && !crowd && !verdict && !zoomClip && !abilClip && !moveAtk && !thralls && !rollClip && !archerClip)
                foreach (var def in BuildData.Skills)
                {
                    var b = Battle.Build; b.skills.Clear();
                    SetClipAbility(new OwnedSkill { def = def });
                    Dummies(h, fwd, 6, 5.5f);
                    yield return Clip($"skill_{def.id}", 3.2f, "game", t => {
                        var it = Intent(Vector3.zero, fwd);
                        if (def.id == "cleave") it.attack = t > 0.3f;
                        else it.skill[0] = t > 0.3f && t < 0.35f;
                        return it;
                    });
                    Clear(); Isolate(h);
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            File.WriteAllLines(Path.Combine(dir, "clips" + suffix + ".txt"), log);
            Time.captureFramerate = 0;
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();

            HeroIntent Intent(Vector3 move, Vector3 aim) { var it = h.intent; it.Clear(); it.move = move; it.aim = aim; return it; }
        }

        /// Round 6 (owner: "red weapon glow only"): soldiers and a captain winding up on the hero, then the Colossus and a
        /// necromancer, then the hit flash on dummies, then frozen dummies.
        IEnumerator EnemyFeedback(Hero h, Vector3 fwd)
        {
            var horde = Horde.I; if (!horde || !Battle.I) yield break;
            Vector3 start = Battle.I.heroStart, side = Vector3.Cross(Vector3.up, fwd);
            void Put(EnemyKind k, Vector3 offset, bool attack)
            {
                var e = horde.Spawn(k, start + fwd * offset.z + side * offset.x, Quaternion.LookRotation(-fwd), false, 40f, 0f);
                if (e) e.cooldownUntil = attack ? 0f : float.MaxValue;
            }
            Put(EnemyKind.Skeleton, new Vector3(-1.3f, 0, 2.1f), true); Put(EnemyKind.Skeleton, new Vector3(1.3f, 0, 2.1f), true);
            Put(EnemyKind.Skeleton, new Vector3(0f, 0, 2.4f), true); Put(EnemyKind.Captain, new Vector3(-2.6f, 0, 3.4f), true);
            yield return Clip("enemy_feedback_windup", 4.5f, "fixed", t => Intent(Vector3.zero, fwd));
            Clear();
            Put(EnemyKind.Colossus, new Vector3(0.5f, 0, 4.2f), true); Put(EnemyKind.Necromancer, new Vector3(-3.2f, 0, 5f), true);
            yield return Clip("enemy_feedback_windup_big", 5f, "fixed", t => Intent(Vector3.zero, fwd));
            Clear();
            for (int i = 0; i < 4; i++) Put(EnemyKind.Skeleton, new Vector3((i - 1.5f) * 1.2f, 0, 2.4f + (i % 2) * 0.8f), false);
            yield return Clip("enemy_feedback_hit", 3f, "fixed", t => { var it = Intent(Vector3.zero, fwd); it.attack = t > 0.2f && t < 2.4f && Time.frameCount % 6 == 0; return it; });
            Clear();
            for (int i = 0; i < 6; i++) Put(EnemyKind.Skeleton, new Vector3((i - 2.5f) * 1.2f, 0, 3.2f + (i % 2) * 0.9f), false);
            yield return Clip("enemy_feedback_frozen", 3.2f, "fixed", t =>
            {
                if (t > 0.3f && t < 0.34f || t > 2.0f && t < 2.04f) foreach (var e in Enemy.All.ToArray()) if (e.Alive) e.ApplyChill(10);
                if (t > 1.0f && t < 1.04f) foreach (var e in Enemy.All.ToArray()) if (e.Alive) e.ApplyChill(1);   // one chill stack: the slowed look
                return Intent(Vector3.zero, fwd);
            });
            Clear();
            HeroIntent Intent(Vector3 move, Vector3 aim) { var it = h.intent; it.Clear(); it.move = move; it.aim = aim; return it; }
        }

        static void SetClipAbility(OwnedSkill skill)
        {
            if (skill.def.id == "cleave") Battle.Build.attack = skill;
            else Battle.Build.skills.Add(skill);
        }

        IEnumerator AbilityClips(Hero h)
        {
            Hero.Manual = false; Hero.AutoAim = true;
            var rig = CameraRig.I; if (rig) rig.SetZoom(1f, true);
            Vector3 s0 = Battle.I.heroStart;
            void Crowd(int n, float hpMul)
            {
                for (int i = 0; i < n; i++)
                {
                    float ang = i / (float)n * Mathf.PI * 2f * 3f + UnityEngine.Random.value, rad = 5f + (i % 5) * 1.8f;
                    var sp = s0 + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * rad;
                    var e = Horde.I.Spawn(EnemyKind.Skeleton, sp, Quaternion.LookRotation(s0 - sp), false, hpMul, 1f);
                    if (e) e.cooldownUntil = Time.time + UnityEngine.Random.Range(0.3f, 2f);
                }
            }
            HeroIntent Circle(float t, bool heal)
            {
                var it = h.intent; it.Clear();
                float a = t * 0.9f; it.move = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)) * 0.8f; it.aim = it.move;
                if (heal) h.Heal(h.HpMax * 0.004f);
                return it;
            }
            string[] ids = { "cleave", "bulwark", "lance", "hoarfrost", "witchmark", "gravecircle", "harvest", "aegis", "spikes", "shards" };
            foreach (var id in ids)
            {
                var b = Battle.Build; b.skills.Clear();
                SetClipAbility(new OwnedSkill { def = BuildData.Skill(id), level = 3 });
                Abilities.Reset();
                Crowd(45, 2f);
                bool heal = id == "aegis";
                yield return Clip("ability_" + id, 5f, "game", t => Circle(t, heal));
                Clear(); Isolate(h);
                yield return new WaitForSecondsRealtime(0.3f);
            }
            // a full build at level 6 to 7
            {
                var b = Battle.Build; b.skills.Clear();
                foreach (var (id, lv) in new[] { ("cleave", 5), ("bulwark", 4), ("spikes", 4), ("shards", 4), ("lance", 3), ("hoarfrost", 3), ("witchmark", 3) })
                    SetClipAbility(new OwnedSkill { def = BuildData.Skill(id), level = lv });
                Abilities.Reset();
                Crowd(60, 3f);
                yield return Clip("ability_fullbuild", 8f, "game", t => Circle(t, false));
                Clear(); Isolate(h);
            }
            // a flask refill: one charge short, the HUD on
            {
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = true;
                var b = Battle.Build; b.skills.Clear(); b.attack = new OwnedSkill { def = BuildData.Skill("cleave"), level = 5 };
                Abilities.Reset();
                h.Flasks = 1; h.flaskFill = Hero.FlaskKills - 4f;
                Crowd(20, 0.3f);
                yield return Clip("flask_refill", 5f, "game", t => Circle(t, false));
                Clear(); Isolate(h);
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            }
        }

        IEnumerator CrowdSpells(Hero h, Vector3 fwd)
        {
            var horde = Horde.I; if (!horde || !Battle.I) yield break;
            var b = Battle.Build; b.skills.Clear();
            foreach (var id in new[] { "hoarfrost", "lance", "gravecircle", "witchmark", "shards", "bulwark" })
            {
                var def = BuildData.Skills.FirstOrDefault(d => d.id == id);
                if (def != null) b.skills.Add(new OwnedSkill { def = def });
            }
            Vector3 start = Battle.I.heroStart;
            for (int i = 0; i < 44; i++)
            {
                float ang = i / 44f * Mathf.PI * 2f * 3f, rad = 4.5f + (i % 4) * 1.6f;
                var p = start + fwd * 3f + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * rad;
                var e = horde.Spawn(EnemyKind.Skeleton, p, Quaternion.LookRotation(start - p), false, 6f, 0f);
                if (e) e.cooldownUntil = Time.time + UnityEngine.Random.Range(0.5f, 2f);
            }
            float[] at = { 0.4f, 1.5f, 2.6f, 3.7f, 4.8f, 5.9f, 7.0f };
            int[] slot = { 0, 1, 2, 3, 4, 5, 1 };
            yield return Clip("crowd_spells", 8.5f, "game", t =>
            {
                var it = h.intent; it.Clear(); it.aim = fwd;
                bool casting = false;
                // hold the skill button for 0.45 s (a one-frame press is lost while a sword swing is still running)
                for (int k = 0; k < at.Length; k++) if (t >= at[k] && t < at[k] + 0.45f) { it.skill[slot[k]] = true; casting = true; }
                it.attack = !casting && Time.frameCount % 7 == 0;
                return it;
            });
            foreach (var e in Enemy.All.ToArray()) if (e.Alive && Horde.I) Horde.I.Despawn(e);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 0.01f ? v.normalized : Vector3.forward; }

        /// Round 24 (owner: "2h sword animations are very jerky"): idle, run up to three standing dummies, the auto-attack
        /// combo standing, the combo while strafing, run off, idle; as in the game (auto-attack, move while swinging), in
        /// the high view (zoom 1) and close third person (zoom 0). Frames per view and a per-frame motion log (MotionLog).
        /// -flowzoom high|third limits the views; -weapon picks the moveset.
        /// Round 25 (owner: "that purple barricade is not wide enough.. i can go on the edge and it feels like an invisible
        /// wall"): at both ends of each rune wall the hero runs at the wall for 1.5 s (straight, then slanting outward), in close
        /// third person and the high view. Logged: where he stopped, against the curtain's span and the wall's plane.
        IEnumerator WallEnds(Hero h)
        {
            var b = Battle.I; if (!b || !b.march) { log.Add("wallends: not a March province"); yield break; }
            Hero.Manual = true; b.ClipMarch(); Battle.Quiet = true;
            var rig = CameraRig.I; var cc = h.GetComponent<CharacterController>();
            string prov = Arg("-clipprovince") ?? "?";
            var lines = new List<string>();
            for (int w = 0; w < 3; w++)
                for (int side = -1; side <= 1; side += 2)
                    foreach (var (view, zoom) in new[] { ("third", 0f), ("high", 1f) })
                    {
                        if (!b.WallEnd(w, side, out var at, out var f, out var half)) continue;
                        var wt = b.WallTransform(w);
                        Vector3 outward = wt.right * side;
                        cc.enabled = false; h.transform.SetPositionAndRotation(at, Quaternion.LookRotation(f)); cc.enabled = true;
                        if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); rig.SnapBehindTarget(); }
                        for (int i = 0; i < 45; i++)
                        {
                            var it = h.intent; it.Clear();
                            it.move = (i < 25 ? f : (f + outward * 0.8f).normalized); it.aim = it.move;
                            yield return null;
                        }
                        Vector3 lp = wt.InverseTransformPoint(h.transform.position);
                        var ct = b.CurtainTransform(w); Vector3 lc = ct ? ct.InverseTransformPoint(h.transform.position) : Vector3.zero;
                        string name = $"wall{w + 1}_{(side < 0 ? "left" : "right")}_{view}";
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{prov}_{name}.png"));
                        yield return null; yield return null;
                        lines.Add($"{prov} {name}: hero stopped {(-lp.z):0.00} m short of the wall's plane, {Mathf.Abs(lp.x):0.00} m from its middle (curtain half-span {half:0.00} m) -> {(Mathf.Abs(lp.x) <= half + 0.05f && lp.z < 0.4f ? "held by the curtain" : lp.z >= 0.4f ? "PASSED THE WALL" : "outside the curtain")}; hero at {h.transform.position}, block at {wt.position}, curtain at {(ct ? ct.position : Vector3.zero)}, hero in the curtain's space {lc}, standing on {(Physics.Raycast(h.transform.position + Vector3.up * 0.5f, Vector3.down, out var gh, 3f, Horde.GroundMask, QueryTriggerInteraction.Ignore) ? gh.collider.name + " (" + gh.collider.GetType().Name + ")" : "nothing")}, camera at {(GM.I && GM.I.cam ? GM.I.cam.transform.position : Vector3.zero)}");
                    }
            for (int w = 0; w < 3; w++) lines.Add($"{prov} wall {w + 1}: free {b.WallSpans[w].left:0.0} m left, {b.WallSpans[w].right:0.0} m right of the road's line");
            File.AppendAllLines(Path.Combine(dir, "wallends.txt"), lines);
        }

        static int ClipFps => int.TryParse(Arg("-clipfps"), out var v) && v >= 10 ? v : 30;
        static bool NoFrames => Environment.GetCommandLineArgs().Contains("-noframes");
        IEnumerator Flow(Hero h, Vector3 fwd)
        {
            Hero.Manual = false; Hero.AutoAim = false;
            var rig = CameraRig.I;
            var ml = h.GetComponent<MotionLog>() ?? h.gameObject.AddComponent<MotionLog>();
            string only = Arg("-flowzoom");
            string wname = (Arg("-weapon") ?? "sword").ToLowerInvariant();
            MotionLog.Begin(Path.Combine(dir, $"motion_{wname}.csv"));
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            foreach (var (view, zoom) in new[] { ("high", 1f), ("third", 0f) })
            {
                if (only != null && only != view) continue;
                Clear(); Isolate(h);
                var horde = Horde.I; Vector3 s0 = Battle.I.heroStart;
                for (int i = 0; i < 4; i++)
                {
                    var e = horde.Spawn(EnemyKind.Skeleton, s0 + fwd * (6.2f + (i % 2) * 1.0f) + side * ((i - 1.5f) * 1.2f), Quaternion.LookRotation(-fwd), false, 1e7f, 0f);
                    if (e) e.cooldownUntil = float.MaxValue;
                }
                if (rig) { rig.enabled = true; rig.SetZoom(zoom, true); }
                MotionLog.Tag = view;
                // 0-0.8 idle, 0.8-1.6 run in, 1.6-4.6 stand and swing, 4.6-6.6 strafe left/right while swinging,
                // 6.6-7.6 run back out, 7.6-8.6 idle
                yield return Clip($"flow_{wname}_{view}", 8.6f, "game", t =>
                {
                    var it = h.intent; it.Clear(); it.aim = fwd;
                    if (t >= 0.8f && t < 1.6f) it.move = fwd;
                    else if (t >= 4.6f && t < 5.6f) it.move = -side * 0.9f;
                    else if (t >= 5.6f && t < 6.6f) it.move = side * 0.9f;
                    else if (t >= 6.6f && t < 7.6f) { it.move = -fwd; it.aim = -fwd; }
                    return it;
                });
                MotionLog.Tag = "";
            }
            // the heavy (a player's press; the auto-attack never heavies): standing, twice, on the dummies
            if (only == null || only == "third")
            {
                Clear(); Isolate(h);
                var horde2 = Horde.I; Vector3 s1 = Battle.I.heroStart;
                for (int i = 0; i < 3; i++)
                {
                    var e = horde2.Spawn(EnemyKind.Skeleton, s1 + fwd * (2.2f + (i % 2) * 0.8f) + side * ((i - 1f) * 1.2f), Quaternion.LookRotation(-fwd), false, 1e7f, 0f);
                    if (e) e.cooldownUntil = float.MaxValue;
                }
                if (rig) { rig.enabled = true; rig.SetZoom(0f, true); }
                Hero.Manual = true; MotionLog.Tag = "heavy";
                yield return Clip($"flow_{wname}_heavy", 3.6f, "game", t =>
                {
                    var it = h.intent; it.Clear(); it.aim = fwd;
                    it.heavy = t > 0.3f && t < 0.34f || t > 2.0f && t < 2.04f;
                    return it;
                });
                Hero.Manual = false; MotionLog.Tag = "";
            }
            MotionLog.End();
            Clear();
        }

        void Dummies(Hero h, Vector3 fwd, int n, float dist)
        {
            var horde = Horde.I; if (!horde) return;
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = h.transform.position + fwd * (dist + (i % 2) * 1.2f) + side * ((i - (n - 1) * 0.5f) * 1.3f);
                var e = horde.Spawn(EnemyKind.Skeleton, p, Quaternion.LookRotation(-fwd), false, 40f, 0f);
                if (e) e.cooldownUntil = float.MaxValue;   // they stand and take it
            }
        }

        /// Ends everything a skill left running, so the next clip starts clean.
        /// Round 21 (owner: "verify if the skills really reflect what's on the cards.. when the upgrade says WIDER / LONGER"):
        /// each area skill fired at upgrade 0 and at its cap on its area track, on still dummies laid every 0.25 m along
        /// three lines (ahead, to the side, behind). Measured: the farthest dummy damaged on each line (the hit), how far
        /// the struck moved (the throw), and the size of the effect drawn (renderer bounds on the ground). Written next to
        /// what the card says. docs/shots/round21/card_audit.txt
        /// Round 22 (owner: "skeletons have the weapons backwards in their hands"): every melee body of both factions, three at
        /// a time, close and low from three quarters, first running (held in place while the horde drives their legs), then
        /// swinging their own attack. Frames: grips_<faction>_<group>_walk / _attack. Eyes and rank rings show as in battle.
        IEnumerator Grips(Hero h, Vector3 fwd)
        {
            var b = Battle.I; Vector3 s0 = b.heroStart, sd = Vector3.Cross(Vector3.up, fwd);
            HeroIntent Intent(Vector3 move, Vector3 aim) { var it = h.intent; it.Clear(); it.move = move; it.aim = aim; return it; }
            foreach (var fac in new[] { "pale", "cinder" })
            {
                b.UseFaction(fac == "cinder" ? "Cinder Host" : "Pale Court"); Horde.RiseStyle = 0;
                var row = new List<EnemyKind> { b.kHorde, b.kRunner, b.kHeavy, b.kArcher, b.kArcher2, b.kCaptain, b.kElite, b.kWarden, b.kChampion };
                row.RemoveAll(k => k == null);
                var bodies = new List<(EnemyKind k, string model)>();
                foreach (var k in row) foreach (var m in k.models.Distinct()) if (Library.GetModel(m) != null && !bodies.Any(x => x.model == m)) bodies.Add((k, m));
                if (fac == "pale") foreach (var m in new[] { "Lord", "LordHex", "LordBlood" }) if (Library.GetModel(m) != null) bodies.Add((EnemyKind.Lord, m));   // the three Lords (great swords)
                for (int g = 0; g < bodies.Count; g += 3)
                {
                    var placed = new List<(Enemy e, Vector3 p)>();
                    var grp = bodies.Skip(g).Take(3).ToList();
                    for (int i = 0; i < grp.Count; i++)
                    {
                        Vector3 p = s0 + fwd * 7f + sd * ((i - (grp.Count - 1) * 0.5f) * 2.3f); p.y = Horde.GroundY(p, s0.y);
                        var src = grp[i].k;
                        var one = new EnemyKind { id = src.id, name = src.name, models = new[] { grp[i].model }, scale = src.scale, elite = src.elite, captain = src.captain, boss = src.boss, warden = src.warden, behaviour = "melee", hp = 1000, attackClip = src.attackClip, tell = 0.7f, speed = src.speed, range = 1.6f, radius = src.radius };
                        var e = Horde.I.Spawn(one, p, Quaternion.LookRotation(-fwd), false, 1f, 0f);
                        if (e) { e.cooldownUntil = float.MaxValue; placed.Add((e, p)); }
                    }
                    yield return new WaitForSeconds(0.3f);
                    string tag = $"grips_{fac}_{g / 3}";
                    yield return Clip(tag + "_walk", 1.2f, "grips", t =>
                    {
                        foreach (var (e, p) in placed) if (e && e.Alive) { e.transform.position = p; e.transform.rotation = Quaternion.LookRotation(-fwd); }
                        return Intent(Vector3.zero, fwd);
                    });
                    bool started = false;
                    yield return Clip(tag + "_attack", 1.4f, "grips", t =>
                    {
                        if (!started) { started = true; foreach (var (e, _) in placed) if (e && e.Alive) Horde.I.StartAttack(e, e.kind.attackClip ?? "e_attack", 0.7f); }
                        foreach (var (e, p) in placed) if (e && e.Alive) { e.transform.position = p; e.transform.rotation = Quaternion.LookRotation(-fwd); }
                        return Intent(Vector3.zero, fwd);
                    });
                    log.Add($"{tag}: " + string.Join(", ", placed.Select(x => x.e ? x.e.model?.key : "?")));
                    Clear(); yield return null;
                }
            }
        }

        /// Round 33 (owner: the Warden's weapon on the back of his hand; swords with the edge sideways): every armed body of both
        /// factions (and the Lords and the Pale Regent) alone, 6 m ahead, framed on its weapon hand from the front-right and from
        /// its right side: a still at rest, then four stills through its attack (0.25 to 0.85 s). <dir>/grips33/<fac>_<model>_<pose>_<view>.png
        IEnumerator Grips33(Hero h, Vector3 fwd)
        {
            var b = Battle.I; Vector3 s0 = b.heroStart, sd = Vector3.Cross(Vector3.up, fwd);
            string od = Path.Combine(dir, "grips33"); Directory.CreateDirectory(od);
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var cam = GM.I.cam; var rig = CameraRig.I; if (rig) rig.enabled = false;
            foreach (var fac in new[] { "pale", "cinder" })
            {
                b.UseFaction(fac == "cinder" ? "Cinder Host" : "Pale Court"); Horde.RiseStyle = 0;
                var row = new List<EnemyKind> { b.kHorde, b.kRunner, b.kHeavy, b.kArcher, b.kArcher2, b.kCaptain, b.kElite, b.kWarden, b.kChampion };
                row.RemoveAll(k => k == null);
                var bodies = new List<(EnemyKind k, string model)>();
                foreach (var k in row) foreach (var m in k.models.Distinct()) if (Library.GetModel(m) != null && !bodies.Any(x => x.model == m)) bodies.Add((k, m));
                if (fac == "pale") foreach (var m in new[] { "Lord", "LordHex", "LordBlood", "PaleRegent" }) if (Library.GetModel(m) != null) bodies.Add((EnemyKind.Lord, m));
                foreach (var (src, model) in bodies)
                {
                    var mdl = Library.GetModel(model);
                    Vector3 p = s0 + fwd * 6f; p.y = Horde.GroundY(p, s0.y);
                    var one = new EnemyKind { id = src.id, name = src.name, models = new[] { model }, scale = src.scale, elite = src.elite, captain = src.captain, boss = src.boss, warden = src.warden, behaviour = "melee", hp = 1000, attackClip = src.attackClip, tell = 0.7f, speed = src.speed, range = 1.6f, radius = src.radius };
                    var e = Horde.I.Spawn(one, p, Quaternion.LookRotation(-fwd), false, 1f, 0f);
                    if (!e) continue;
                    e.cooldownUntil = float.MaxValue;
                    bool armed = e.GetComponentsInChildren<Transform>(true).Any(t => t.name == "GM_Weapon");
                    if (!armed) { log.Add($"grips33 {fac} {model}: no weapon"); Clear(); yield return null; continue; }
                    float sc = Mathf.Max(0.8f, (mdl?.height ?? 1.8f) * one.scale / 1.8f);
                    string tag = $"{fac}_{model}";
                    void Hold() { if (e) { e.transform.position = p; e.transform.rotation = Quaternion.LookRotation(-fwd); } }
                    var wpn = e.GetComponentsInChildren<Transform>(true).First(t => t.name == "GM_Weapon");
                    var anim = e.GetComponentInChildren<Animator>(); var handB = anim ? anim.GetBoneTransform(HumanBodyBones.RightHand) : null;
                    void Cam(string view)
                    {
                        // framed on the weapon hand (fist and weapon), about 2.4 m off: from the front-right, or from its right side (its right is -sd)
                        Vector3 look = handB ? handB.position : wpn.position;
                        Vector3 cp = view == "front" ? look - fwd * 2.2f * sc - sd * 1.0f * sc + Vector3.up * 0.5f * sc : look - sd * 2.4f * sc + Vector3.up * 0.4f * sc;
                        cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(look - cp)); cam.fieldOfView = 45f;
                    }
                    Time.captureFramerate = 30;
                    for (int i = 0; i < 12; i++) { Hold(); yield return null; }
                    foreach (var view in new[] { "front", "side" }) { Hold(); Cam(view); yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(od, $"{tag}_rest_{view}.png")); yield return null; }
                    foreach (var view in new[] { "front", "side" })
                    {
                        for (int i = 0; i < 20; i++) { Hold(); yield return null; }
                        if (e && e.Alive) Horde.I.StartAttack(e, e.kind.attackClip ?? "e_attack", 0.7f);
                        int f = 0;
                        foreach (int at in new[] { 9, 17, 23, 29 })
                        {
                            while (f < at) { Hold(); Cam(view); f++; yield return null; }
                            ScreenCapture.CaptureScreenshot(Path.Combine(od, $"{tag}_attack{at * 100 / 30:00}_{view}.png"));
                        }
                        for (int i = 0; i < 30; i++) { Hold(); yield return null; }
                    }
                    Time.captureFramerate = 0;
                    log.Add($"grips33 {fac} {model}: shots at rest and in the attack (0.3-1.0 s), front and side");
                    Clear(); yield return null;
                }
            }
            if (rig) rig.enabled = true;
        }

        IEnumerator CardAudit(Hero h, Vector3 fwd)
        {
            var lines = new List<string> { $"card audit {DateTime.Now:yyyy-MM-dd HH:mm}, Stats.Area {Stats.Area:0.00}, weapon {Hero.TypeName}",
                "skill | track level | card says | hit reach ahead / side / behind (m) | throw (m) | drawn radius (m) | verdict" };
            var b = Battle.Build;
            Hero.ClipInvulnerable = true; h.autopilot = true; Abilities.On = false;   // only TestFire fires
            foreach (var id in new[] { "cleave", "hoarfrost", "gravecircle", "harvest", "aegis", "bulwark", "spikes" })
            {
                var def = BuildData.Skill(id); if (def == null) { lines.Add(id + ": no such skill"); continue; }
                var tr = SkillTracks.Defs[id].tracks;
                int area = System.Array.FindIndex(tr, t => t.index == SkillTracks.Area);
                int cap = area >= 0 ? tr[area].cap : 0;
                foreach (int lv in new[] { 0, cap })
                {
                    Clear(); Isolate(h); yield return new WaitForSeconds(0.4f);
                    var s = new OwnedSkill { def = def }; s.up[SkillTracks.Area] = lv;
                    if (id == "cleave") s.up[SkillTracks.Extra] = 0;
                    b.skills.Clear();
                    SetClipAbility(s);
                    Vector3 o = h.transform.position; o.y = Horde.GroundY(o, o.y);
                    var side = Vector3.Cross(Vector3.up, fwd);
                    var dummies = new List<(Enemy e, int line, float d, Vector3 at)>();
                    var dirs = new[] { fwd, side, -fwd };
                    for (int li = 0; li < 3; li++)
                        for (float d = 1.0f; d <= 7.01f; d += 0.25f)
                        {
                            // stagger the bodies a little off the line so they do not shove each other
                            Vector3 pp = o + dirs[li] * d + Vector3.Cross(Vector3.up, dirs[li]) * ((Mathf.RoundToInt(d * 4) % 2) * 0.5f - 0.25f);
                            pp.y = Horde.GroundY(pp, o.y);
                            var e = Horde.I.Spawn(EnemyKind.Skeleton, pp, Quaternion.LookRotation(-dirs[li]), false, 400f, 0f);
                            if (e) { e.cooldownUntil = float.MaxValue; e.frozenUntil = Time.time + 999f; dummies.Add((e, li, d, pp)); }
                        }
                    h.transform.rotation = Quaternion.LookRotation(fwd);
                    yield return new WaitForSeconds(0.6f);
                    for (int i = 0; i < dummies.Count; i++) { var x = dummies[i]; if (x.e) dummies[i] = (x.e, x.line, x.d, x.e.Pos); }
                    var hp0 = dummies.Select(x => x.e ? x.e.hp : 0f).ToList();
                    int fx0 = FxPool.LiveCount;
                    Abilities.TestFire(h, s, fwd);
                    yield return new WaitForSeconds(0.35f);
                    float drawn = 0f;
                    foreach (var (k, go) in FxPool.LiveFrom(fx0))
                    {
                        if (!go || !go.activeInHierarchy) continue;
                        foreach (var r in go.GetComponentsInChildren<Renderer>())
                        {
                            if (!r.enabled) continue;
                            var bb = r.bounds; if (bb.size.sqrMagnitude < 1e-4f || bb.size.magnitude > 60f) continue;
                            Vector3 c = bb.center - o; c.y = 0;
                            drawn = Mathf.Max(drawn, c.magnitude + Mathf.Max(bb.extents.x, bb.extents.z));
                        }
                    }
                    yield return new WaitForSeconds(1.6f);   // zones tick; throws settle
                    var reach = new float[3]; float thrown = 0f; int nThrown = 0;
                    for (int i = 0; i < dummies.Count; i++)
                    {
                        var x = dummies[i]; if (!x.e) continue;
                        bool hit = !x.e.Alive || x.e.hp < hp0[i] - 0.01f;
                        if (hit) { reach[x.line] = Mathf.Max(reach[x.line], x.d); if (x.e.Alive) { var mv = x.e.Pos - x.at; mv.y = 0; thrown += mv.magnitude; nThrown++; } }
                    }
                    var rows = SkillTracks.Rows(s, h);
                    string card = string.Join(", ", rows.Where(r2 => r2.label == "Reach" || r2.label == "Radius" || r2.label == "Spike radius" || r2.label == "Arc" || r2.label == "Throws").Select(r2 => r2.label + " " + r2.now));
                    lines.Add($"{def.name} | {(area >= 0 ? tr[area].sub : "-")} {lv}/{cap} | {card} | {reach[0]:0.00} / {reach[1]:0.00} / {reach[2]:0.00} | {(nThrown > 0 ? thrown / nThrown : 0):0.00} | {drawn:0.0} |");
                }
            }
            Clear(); Isolate(h);
            var outDir = Path.GetFullPath("docs/shots/round21"); Directory.CreateDirectory(outDir);
            File.WriteAllLines(Path.Combine(outDir, "card_audit.txt"), lines);
            Debug.Log("[ClipCapture] card audit\n" + string.Join("\n", lines));
        }

        static void Isolate(Hero h) { ZoneFx.Clear(); Missile.Clear(); h.ClearWard(); FxPool.StopAll(); }

        void Clear() { foreach (var e in Enemy.All.ToArray()) if (e.Alive && Horde.I) Horde.I.Despawn(e); }

        /// Round 31 (owner notes 1/2: "the Regent doesn't have an arm when he walks"; "a glow on his body but not on his head"):
        /// -clipset regentbody. The whole Regent, front and side, in idle, walk (six phases, the two-hand grip on and off),
        /// sweep, cast, hit and death, with every part's renderer and both arms' bone lengths and scales logged.
        IEnumerator RegentBody(Hero h, Vector3 fwd)
        {
            var b = Battle.I; var log = new List<string>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var k = EnemyKind.Colossus.With("regent", "The Pale Regent", new[] { "PaleRegent" }, EnemyKind.Colossus.scale * 1.6f, new[] { "Colossus" });
            k.behaviour = "regent"; k.boss = true; k.xp = 0; k.attackClip = "l_sweep";
            Clear();
            Hero.ClipInvulnerable = true;
            var hcc = h.GetComponent<CharacterController>();
            void PutHero(Vector3 p) { hcc.enabled = false; p.y = Horde.GroundY(p, b.heroStart.y); h.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd)); hcc.enabled = true; }
            PutHero(b.heroStart);
            Vector3 sp = b.heroStart + fwd * 5f; sp.y = Horde.GroundY(sp, b.heroStart.y);
            var e = Horde.I.Spawn(k, sp, Quaternion.LookRotation(-fwd), false, 500f, 0.01f);
            if (!e) { File.WriteAllText(Path.Combine(dir, "regentbody.txt"), "no Regent body"); yield break; }
            e.held = true; e.specialAt = e.special2At = float.MaxValue;
            var an = e.GetComponentInChildren<Animator>(true);
            var grip = an ? an.GetComponent<TwoHandGrip>() : null;
            var sw = e.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
            if (sw) Gravemarch.FX.GMFxRegent.SwordFlame(sw, an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightHand) : null, true);
            foreach (var r in e.GetComponentsInChildren<Renderer>(true))
                log.Add($"renderer {r.GetType().Name} {r.name}: enabled {r.enabled}, active {r.gameObject.activeInHierarchy}, materials {string.Join(", ", r.sharedMaterials.Select(m => m ? m.name : "null"))}" + (r is SkinnedMeshRenderer sm ? $", bones {sm.bones.Length}, root {(sm.rootBone ? sm.rootBone.name : "-")}, offscreen {sm.updateWhenOffscreen}" : ""));
            var bones = new[] { HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };
            foreach (var hb in bones) { var t = an.GetBoneTransform(hb); log.Add($"bone {hb}: {(t ? t.name : "UNMAPPED")}"); }
            string Arms()
            {
                var sb = new System.Text.StringBuilder();
                foreach (var side in new[] { "L", "R" })
                {
                    var u = an.GetBoneTransform(side == "L" ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                    var l = an.GetBoneTransform(side == "L" ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                    var hd = an.GetBoneTransform(side == "L" ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                    if (!u || !l || !hd) { sb.Append($" {side}: missing"); continue; }
                    Vector3 loc = e.transform.InverseTransformPoint(hd.position);
                    sb.Append($" {side}: upper {(l.position - u.position).magnitude:0.00} m, fore {(hd.position - l.position).magnitude:0.00} m, scale {u.lossyScale.x:0.00}/{l.lossyScale.x:0.00}/{hd.lossyScale.x:0.00}, hand at ({loc.x:0.00}, {loc.y:0.00}, {loc.z:0.00})");
                }
                foreach (var r in e.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sb.Append($" | {r.name} {(r.enabled ? "on" : "OFF")} visible {r.isVisible}");
                return sb.ToString();
            }
            var cam = GM.I.cam; if (CameraRig.I) CameraRig.I.enabled = false;
            Time.captureFramerate = 30;
            // view: 0 front, 1 side (his right), 2 side (his left), 3 back; the whole body from 9.5 m
            void Place(int view)
            {
                Vector3 rf = Flat(e.transform.forward), rp = e.Pos;
                float yaw = view == 0 ? 15f : view == 1 ? 90f : view == 2 ? -90f : 180f;
                Vector3 cp = rp + Quaternion.Euler(0, yaw, 0) * rf * 9.5f + Vector3.up * 3.0f;
                cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(rp + Vector3.up * 2.3f - cp)); cam.fieldOfView = 42f;
            }
            IEnumerator Snap(string name, int view) { Place(view); yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png")); yield return null; log.Add($"{name}: state {e.state} {e.curAttack} t {e.timer:0.00}, grip {(grip ? grip.weight.ToString("0.0") : "-")};{Arms()}"); }
            for (int f = 0; f < 40; f++) { Place(0); yield return null; }
            yield return Snap("31_body_idle_front", 0); yield return Snap("31_body_idle_side", 1); yield return Snap("31_body_idle_side_l", 2); yield return Snap("31_body_idle_back", 3);
            // the walk: the hero 22 m off, the Regent walks to him; six phases a pass (front, both sides, then the grip off)
            for (int pass = 0; pass < 4; pass++)
            {
                int view = pass == 0 ? 0 : pass == 1 ? 1 : pass == 2 ? 2 : 1;
                bool gripOff = pass == 3;
                if (grip) grip.Hold(!gripOff);
                var ec = e.GetComponent<CharacterController>(); if (ec) ec.enabled = false;
                e.transform.SetPositionAndRotation(sp, Quaternion.LookRotation(-fwd)); if (ec) ec.enabled = true;
                PutHero(sp - fwd * 22f);
                e.held = false; e.cooldownUntil = float.MaxValue;
                for (int f = 0; f < 30; f++) { h.intent.Clear(); Place(view); yield return null; }
                for (int ph = 0; ph < 6; ph++)
                {
                    for (int f = 0; f < 4; f++) { h.intent.Clear(); Place(view); yield return null; }
                    yield return Snap($"31_body_walk_{(view == 0 ? "front" : view == 1 ? "side" : "side_l")}{(gripOff ? "_gripoff" : "")}_{ph}", view);
                }
                e.held = true;
            }
            if (grip) grip.Hold(true);
            // the sweep and the cast: the hero close again
            {
                var ec = e.GetComponent<CharacterController>(); if (ec) ec.enabled = false;
                e.transform.SetPositionAndRotation(sp, Quaternion.LookRotation(-fwd)); if (ec) ec.enabled = true;
                PutHero(b.heroStart);
            }
            e.held = false; e.cooldownUntil = 0f;
            for (int f = 0; f < 30 * 10; f++) { h.intent.Clear(); Place(1); if (e.state == Enemy.State.Tell && e.curAttack == "l_sweep" && e.timer >= e.hitTime * 0.7f) break; yield return null; }
            yield return Snap("31_body_sweep_side", 1);
            for (int f = 0; f < 40; f++) { Place(0); yield return null; }
            e.specialAt = Time.time; e.cooldownUntil = 0f;
            for (int f = 0; f < 30 * 8; f++) { h.intent.Clear(); Place(0); if (e.state == Enemy.State.Tell && e.curAttack == "rune_ring" && e.timer >= e.hitTime * 0.5f) break; yield return null; }
            yield return Snap("31_body_cast_front", 0); yield return Snap("31_body_cast_side", 1);
            e.specialAt = float.MaxValue;
            for (int f = 0; f < 50; f++) { Place(0); yield return null; }
            // a staggering hit (in place) and the death
            e.held = true;   // he stands (his own walk is not counted), so only the hit could move him
            Vector3 before = e.Pos;
            e.Hurt(1f, h.transform.position, true, 3f);
            for (int f = 0; f < 5; f++) { Place(1); yield return null; }
            yield return Snap("31_body_hit_side", 1);
            for (int f = 0; f < 20; f++) { Place(1); yield return null; }
            Vector3 mv = e.Pos - before; mv.y = 0;
            log.Add($"a staggering hit with knockback 3 moved him {mv.magnitude:0.00} m (bosses must not move); boss push total {Enemy.ImmovablePushed:0.00} m");
            e.Die(h.transform.position);
            for (int f = 0; f < 12; f++) { Place(0); yield return null; }
            yield return Snap("31_body_death_front", 0);
            for (int f = 0; f < 18; f++) { Place(0); yield return null; }
            yield return Snap("31_body_death_late", 0);
            Time.captureFramerate = 0;
            File.WriteAllLines(Path.Combine(dir, "regentbody.txt"), log);
            Clear();
        }

        /// Round 30 (brief r30_round section 2): -clipset regentsword. The Pale Regent with his greatsword (and VFX's flame), close
        /// third-person shots from two sides: standing (idle, the flame dim), mid-sweep, mid-lunge and mid-cast (bright).
        IEnumerator RegentSword(Hero h, Vector3 fwd)
        {
            var b = Battle.I; var log = new List<string>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var k = EnemyKind.Colossus.With("regent", "The Pale Regent", new[] { "PaleRegent" }, EnemyKind.Colossus.scale * 1.6f, new[] { "Colossus" });
            k.behaviour = "regent"; k.boss = true; k.xp = 0; k.attackClip = "l_sweep";
            Clear();
            var cc = h.GetComponent<CharacterController>(); cc.enabled = false; h.transform.SetPositionAndRotation(b.heroStart, Quaternion.LookRotation(fwd)); cc.enabled = true;
            Vector3 sp = b.heroStart + fwd * 4.2f; sp.y = Horde.GroundY(sp, b.heroStart.y);
            var e = Horde.I.Spawn(k, sp, Quaternion.LookRotation(-fwd), false, 500f, 0.01f);
            if (!e) { File.WriteAllText(Path.Combine(dir, "regentsword.txt"), "no Regent body"); yield break; }
            e.held = true; e.specialAt = e.special2At = float.MaxValue;
            var an = e.GetComponentInChildren<Animator>(true);
            var hand = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
            var sw = e.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
            var blade = sw ? Gravemarch.FX.GMFxRegent.SwordFlame(sw, hand, false) : null;
            var grip = an ? an.GetComponent<TwoHandGrip>() : null;
            log.Add($"model {e.model?.key ?? "?"}, sword {(sw ? sw.name : "MISSING")}, flame {(blade ? "on" : "missing")}, two-hand grip {(grip ? "on" : "MISSING")}");
            var cam = GM.I.cam; if (CameraRig.I) CameraRig.I.enabled = false;
            Time.captureFramerate = 30;
            int side = 0;
            void Place()
            {
                Vector3 rp = e.Pos, toHero = Flat(h.transform.position - rp);
                Vector3 off = Quaternion.Euler(0, side == 0 ? 65f : -65f, 0) * toHero;
                Vector3 cp = rp + off * 6.5f + Vector3.up * 3.0f;
                cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(rp + Vector3.up * 2.1f + toHero * 0.8f - cp)); cam.fieldOfView = 45f;
            }
            IEnumerator Snap(string name) { Place(); yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png")); yield return null; log.Add($"{name}: state {e.state} {e.curAttack} t {e.timer:0.00}/{e.hitTime:0.00}, grip error {TwoHandGrip.LastError * 100f:0.0} cm"); }
            // idle on the dais (dim), from both sides
            for (int f = 0; f < 45; f++) { Place(); yield return null; }
            yield return Snap("30_sword_idle_a"); side = 1; yield return Snap("30_sword_idle_b"); side = 0;
            {   // the whole body, from the front quarter, 11 m
                Vector3 rp = e.Pos, toHero = Flat(h.transform.position - rp), cp = rp + Quaternion.Euler(0, 30f, 0) * toHero * 11f + Vector3.up * 3.2f;
                cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(rp + Vector3.up * 2.4f - cp)); cam.fieldOfView = 45f;
                yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(dir, "30_regent_full_body.png")); yield return null;
            }
            // the sweep (bright): wait for his swing to reach 85% of its wind-up
            Gravemarch.FX.GMFxRegent.SwordBright(blade, true);
            e.held = false; e.cooldownUntil = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                bool got = false;
                for (int f = 0; f < 30 * 12 && !got; f++)
                {
                    h.intent.Clear(); h.intent.aim = Flat(e.Pos - h.transform.position);
                    Place();
                    if (e.state == Enemy.State.Tell && e.curAttack == "l_sweep" && e.timer >= e.hitTime * 0.85f) got = true;
                    yield return null;
                }
                side = pass; yield return Snap($"30_sword_mid_sweep_{(pass == 0 ? "a" : "b")}");
                for (int f = 0; f < 40; f++) { Place(); yield return null; }
            }
            // the lunge: from 7 m
            for (int pass = 0; pass < 2; pass++)
            {
                var ec = e.GetComponent<CharacterController>(); if (ec) ec.enabled = false;
                Vector3 lp = h.transform.position + fwd * 7f; lp.y = Horde.GroundY(lp, lp.y); e.transform.SetPositionAndRotation(lp, Quaternion.LookRotation(-fwd)); if (ec) ec.enabled = true;
                e.state = Enemy.State.Chase; e.anim.Stop(0.05f); e.cooldownUntil = 0f; e.special2At = Time.time;
                bool got = false;
                for (int f = 0; f < 30 * 8 && !got; f++)
                {
                    Place();
                    if (e.state == Enemy.State.Tell && e.curAttack == "l_leap" && e.timer >= e.hitTime * 0.6f) got = true;
                    yield return null;
                }
                side = pass; yield return Snap($"30_sword_mid_lunge_{(pass == 0 ? "a" : "b")}");
                e.special2At = float.MaxValue;
                for (int f = 0; f < 40; f++) { Place(); yield return null; }
            }
            // the rune ring's cast
            e.specialAt = Time.time; e.cooldownUntil = 0f;
            for (int f = 0; f < 30 * 8; f++)
            {
                Place();
                if (e.state == Enemy.State.Tell && e.curAttack == "rune_ring" && e.timer >= e.hitTime * 0.5f) break;
                yield return null;
            }
            side = 0; yield return Snap("30_sword_mid_cast");
            // round 30b: the swing's arc on his real blade, just after the hit frame (Regent, then a Lord)
            IEnumerator Arc(Enemy foe, string atk, string name, int sd)
            {
                foe.held = false; foe.specialAt = foe.special2At = float.MaxValue; foe.cooldownUntil = 0f;
                var ec = foe.GetComponent<CharacterController>(); if (ec) ec.enabled = false;
                Vector3 ap = h.transform.position + fwd * 3.6f; ap.y = Horde.GroundY(ap, ap.y); foe.transform.SetPositionAndRotation(ap, Quaternion.LookRotation(-fwd)); if (ec) ec.enabled = true;
                bool got = false; var keep = e; e = foe; side = sd;
                for (int f = 0; f < 30 * 14 && !got; f++)
                {
                    h.intent.Clear(); h.intent.aim = Flat(foe.Pos - h.transform.position);
                    Place();
                    if (foe.state == Enemy.State.Recover && (atk == null ? foe.curAttack == "l_cleave" || foe.curAttack == "l_sweep" : foe.curAttack == atk) && foe.timer >= 0.06f) got = true;
                    yield return null;
                }
                yield return Snap(name);
                log.Add($"{name}: {(got ? "after the hit frame" : "NO SWING SEEN")}, {foe.curAttack}");
                e = keep;
            }
            yield return Arc(e, "l_sweep", "30b_regent_sweep_arc", 0);
            Clear();
            var lk = EnemyKind.LordFor(Domain.Bone, "");
            var lord = Horde.I.Spawn(lk, sp, Quaternion.LookRotation(-fwd), false, 500f, 0.01f);
            if (lord) { yield return Arc(lord, null, "30b_lord_swing_arc_a", 0); yield return Arc(lord, null, "30b_lord_swing_arc_b", 1); }
            log.Add($"lord slashes {Horde.LordSlashes}, drawn on the blade {Horde.LordSlashesDrawn}");
            // round 30b: the Regent's Grave Spikes line on the Pale Keep (VFX's ivory spikes), 1.1 s after the call
            Clear();
            {
                Vector3 a0 = h.transform.position + fwd * 9f, a1 = h.transform.position - fwd * 2f; a0.y = Horde.GroundY(a0, a0.y);
                Gravemarch.FX.GMFxRegent.SpikeLine(a0, a1);
                for (int f = 0; f < 33; f++) yield return null;
                Vector3 sd2 = Vector3.Cross(Vector3.up, fwd), cp = h.transform.position + fwd * 4f + sd2 * 7f + Vector3.up * 3.5f;
                cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(h.transform.position + fwd * 4f - cp)); cam.fieldOfView = 50f;
                yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(dir, "30b_spike_line.png")); yield return null;
            }
            Time.captureFramerate = 0;
            File.WriteAllLines(Path.Combine(dir, "regentsword.txt"), log);
            Clear();
        }

        /// Round 29 (owner: "they can't hit me at all if they constantly take damage"): -clipset duel. The hero stands at his
        /// start and swings without stop (Marshal's Cleave owned, so its staggers come too) at one foe for 45 s: a Bone Captain,
        /// the Lord of Cold Harrow and the Pale Regent, each in turn. The foe has 200x health and almost no damage; the hero
        /// cannot die. Logs per foe how many attacks it started, how many reached their blow and how many hit the hero.
        /// -oldflinch runs round 28's hit rules (the "before"). Writes duel_before.txt / duel_after.txt and a shot at the first
        /// two blows that land on the hero.
        IEnumerator Duel(Hero h, Vector3 fwd)
        {
            string tag = Enemy.OldFlinch ? "before" : "after";
            var lines = new List<string> { $"duel test ({tag}: {(Enemy.OldFlinch ? "round 28's hit rules, -oldflinch" : "round 29's hit rules")}), 45 s per foe, the hero stands and swings, Marshal's Cleave owned" };
            var b = Battle.I;
            // the hero at a mid-battle level (-duellevel N, 12 by default): the damage that broke every blow in round 28
            int lv = int.TryParse(Arg("-duellevel") ?? "12", out var dl) ? dl : 12; if (Battle.Build != null) Battle.Build.level = Mathf.Max(1, lv);
            lines[0] += $", hero level {lv}";
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var foes = new (string id, EnemyKind k)[] { ("captain", b.kCaptain ?? EnemyKind.Captain), ("lord", EnemyKind.LordFor(Domain.Bone, "")), ("regent", EnemyKind.Colossus) };
            foreach (var (id, k) in foes)
            {
                Clear();
                for (int i = 0; i < 10; i++) yield return null;
                var cc = h.GetComponent<CharacterController>(); cc.enabled = false;
                h.transform.SetPositionAndRotation(b.heroStart, Quaternion.LookRotation(fwd)); cc.enabled = true;
                Vector3 sp = b.heroStart + fwd * Mathf.Max(2.2f, k.radius * k.scale + 1.6f); sp.y = Horde.GroundY(sp, b.heroStart.y);
                var e = Horde.I.Spawn(k, sp, Quaternion.LookRotation(-fwd), false, 200f, 0.02f);
                if (!e) { lines.Add($"{id}: no body"); continue; }
                e.cooldownUntil = Time.time + 0.5f;
                if (CameraRig.I) CameraRig.I.SnapBehindTarget();
                int st0 = Enemy.StaggersTaken, shotsTaken = 0, lastLanded = 0; float hp0 = e.hp;
                Time.captureFramerate = 30;
                int frames = 45 * 30;
                for (int f = 0; f < frames && e.Alive; f++)
                {
                    var it = h.intent; it.Clear(); it.aim = Flat(e.Pos - h.transform.position); it.attack = true;
                    // a still side camera on the pair (the game camera stays behind the hero and the big foes hide him)
                    var dcam = GM.I.cam; if (CameraRig.I) CameraRig.I.enabled = false;
                    Vector3 mid = (h.transform.position + e.Pos) * 0.5f, sd = Vector3.Cross(Vector3.up, fwd);
                    float back = 6.5f + k.scale * 2.5f; Vector3 dcp = mid + sd * back - fwd * 2.5f + Vector3.up * (2.2f + k.scale);
                    dcam.transform.SetPositionAndRotation(dcp, Quaternion.LookRotation(mid + Vector3.up * 1.3f - dcp));
                    if (e.atkLanded > lastLanded)
                    {
                        lastLanded = e.atkLanded;
                        if (shotsTaken < 2) { shotsTaken++; ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"duel_{tag}_{id}_landed_{shotsTaken}.png")); }
                    }
                    yield return null;
                }
                Time.captureFramerate = 0;
                h.intent.Clear();
                GM.I.cam.transform.localPosition = Vector3.zero; GM.I.cam.transform.localRotation = Quaternion.identity; if (CameraRig.I) CameraRig.I.enabled = true;
                lines.Add($"{tag} {id} ({k.name}): attacks started {e.atkStarted}, reached the blow {e.atkStruck}, landed on the hero {e.atkLanded}, wind-ups broken by hits {e.atkBroken}, explicit staggers {Enemy.StaggersTaken - st0}, damage taken from the hero {hp0 - e.hp:0}");
                Debug.Log("[Duel] " + lines[lines.Count - 1]);
            }
            Clear();
            File.WriteAllLines(Path.Combine(dir, $"duel_{tag}.txt"), lines);
        }

        /// Records `seconds` of play at a fixed 30 fps, driving the hero with `drive(t)` every frame.
        IEnumerator Clip(string name, float seconds, string view, Func<float, HeroIntent> drive)
        {
            var h = Hero.I; var rig = CameraRig.I; var cam = GM.I.cam;
            string outDir = Path.Combine(dir, name);
            Directory.CreateDirectory(outDir);
            // start each clip from rest, facing the field
            Vector3 fwd = Flat(Battle.I ? Battle.I.centre - Battle.I.heroStart : Vector3.forward);
            var cc = h.GetComponent<CharacterController>(); cc.enabled = false;
            h.transform.SetPositionAndRotation(Battle.I.heroStart, Quaternion.LookRotation(fwd)); cc.enabled = true;
            h.intent.Clear();
            if (rig) { rig.enabled = view == "game"; if (view == "game") { rig.SnapBehindTarget(); } }
            for (int i = 0; i < 8; i++) yield return null;   // settle into idle
            int fps = ClipFps;   // round 24: -clipfps (120 for the measured swing paths), -noframes skips the PNGs
            Time.captureFramerate = fps;
            int frames = Mathf.RoundToInt(seconds * fps);
            Vector3 sideDir = Vector3.Cross(Vector3.up, fwd);
            for (int f = 0; f < frames; f++)
            {
                drive(f / (float)fps);
                if (view == "fixed")
                {
                    // enemy feedback: a still camera behind and above the hero's start, looking at the enemies
                    Vector3 s0 = Battle.I.heroStart, cp = s0 - fwd * 4.6f + sideDir * 1.4f + Vector3.up * 2.7f;
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(s0 + fwd * 2.6f + Vector3.up * 0.9f - cp));
                }
                if (view == "high")
                {
                    // round 18: a still, wide, high camera over the hero's start (the nav clips)
                    Vector3 s0 = Battle.I.heroStart, cp = s0 - fwd * 13f + Vector3.up * 27f;
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(s0 + fwd * 3f - cp));
                }
                if (view == "close")
                {
                    // round 18b: low and close, the rising dead 5.5-7 m ahead
                    Vector3 s0 = Battle.I.heroStart, cp = s0 + fwd * 1.0f + Vector3.up * 1.6f;
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(s0 + fwd * 6.2f + Vector3.up * 0.7f - cp));
                }
                if (view == "grips")
                {
                    Vector3 s0 = Battle.I.heroStart, sd = Vector3.Cross(Vector3.up, fwd), cp = s0 + fwd * 3.3f + sd * 1.6f + Vector3.up * 1.6f;
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(s0 + fwd * 7f + Vector3.up * 1.0f - cp));
                    cam.fieldOfView = 50f;
                }
                if (view == "kindsclose")
                {
                    Vector3 s0 = Battle.I.heroStart, sd = Vector3.Cross(Vector3.up, fwd), cp = s0 + fwd * 2.2f + sd * 2.5f + Vector3.up * 2.6f;
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(s0 + fwd * 8.6f - cp));
                    cam.fieldOfView = 40f;
                }
                if (view == "kinds")
                {
                    // round 18: high and behind the hero, both rows of bodies 7-10 m ahead
                    Vector3 s0 = Battle.I.heroStart, cp = s0 - fwd * 4.5f + Vector3.up * 7.5f;
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(s0 + fwd * 8.5f - cp));
                }
                if (view == "lineup")
                {
                    // round 18: low behind the hero, the rank row 8.5 m ahead
                    Vector3 s0 = Battle.I.heroStart, cp = s0 - fwd * 3.2f + Vector3.up * 3.4f;
                    cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(s0 + fwd * 8.5f + Vector3.up * 1.3f - cp));
                }
                if (view == "side")
                {
                    Vector3 p = h.transform.position;
                    cam.transform.SetPositionAndRotation(p + sideDir * 4.2f + Vector3.up * 1.15f, Quaternion.LookRotation((p + Vector3.up * 0.95f) - (p + sideDir * 4.2f + Vector3.up * 1.15f)));
                }
                if (!NoFrames) ScreenCapture.CaptureScreenshot(Path.Combine(outDir, $"f_{f:0000}.png"));
                yield return null;
            }
            Time.captureFramerate = 0;
            h.intent.Clear();
            cam.transform.localPosition = Vector3.zero; cam.transform.localRotation = Quaternion.identity;
            if (rig) rig.enabled = true;
            log.Add($"{name}: {frames} frames at 30 fps, {view} camera");
            yield return null;
        }
    }
}
