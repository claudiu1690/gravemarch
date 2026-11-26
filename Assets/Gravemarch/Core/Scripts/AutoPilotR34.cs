using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 34 (Core A): the camera pass for the Fixes lane (big set pieces between the camera and the hero).
    ///   -campass        at 0:03 the bot stops, the hero is made untouchable and is walked (teleported a little each frame)
    ///                   away from each big statue / tower / gate / gallows on the field, so the game camera passes through
    ///                   it: once in third person and once high. Every frame the piece's state (fade %, drawn or not, the
    ///                   lens's distance to it) is logged to campass.txt; a "pop" is a jump of 35%+ opacity in one frame.
    ///                   Shots: 34_cam_<n>_<piece>_<third|high>_<a: piece between, b: lens closest, c: through>.png.
    ///                   The game quits when the pass is done.
    public partial class AutoPilot
    {
        public static readonly bool CamPass = Environment.GetCommandLineArgs().Contains("-campass");
        bool camPassStarted, camPassActive;
        readonly StringBuilder camLog = new();

        ///   -hordefill N    (sound proof) from 0:15 the field is topped up to N living enemies (the faction's horde kind,
        ///                   every fourth a heavy), 14-26 m round the hero; the hero is made untouchable so the run lasts
        int hordeFill = -1; float hordeFillAt; int hordeFilled, hordePeak;
        void HordeFillTick(Battle bt, Hero hero)
        {
            if (hordeFill < 0) { hordeFill = int.TryParse(Arg("-hordefill") ?? "", out var n) ? n : 0; if (hordeFill > 0) { Hero.ClipInvulnerable = true; Note($"horde fill to {hordeFill} alive from 0:15; the hero is untouchable (sound test)"); } }
            if (hordeFill <= 0 || bt.time < 15f || Time.time < hordeFillAt || Horde.I == null || bt.time > bt.duration) return;
            hordeFillAt = Time.time + 0.25f;
            int alive = Horde.I.Alive; hordePeak = Mathf.Max(hordePeak, alive);
            var nav = NavGrid.I; Vector3 hp = hero.transform.position;
            for (int i = 0; i < 10 && alive < hordeFill; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                Vector3 p = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * UnityEngine.Random.Range(14f, 26f);
                if (nav != null && nav.Snap(p, 6f, out var sp)) p = sp; p.y = Horde.GroundY(p, hp.y);
                var kind = (hordeFilled % 4 == 3 && bt.kHeavy != null) ? bt.kHeavy : bt.kHorde;
                if (Horde.I.Spawn(kind, p, Quaternion.LookRotation(Flat(hp - p)), true, 1f, 1f)) { hordeFilled++; alive++; }
            }
            if (Time.frameCount % 600 == 0) Note($"horde fill: {Horde.I.Alive} alive at {bt.time:0} s, {hordeFilled} added so far, peak {hordePeak}");
        }

        void R34Tick(Battle bt, Hero hero)
        {
            R35Tick(bt, hero);   // round 35: -highshots / -rankshots / -looksshots / -spawnbig (AutoPilotR35.cs)
            HordeFillTick(bt, hero);
            if (!CamPass || camPassStarted || !bt || !hero || bt.time < 3f) return;
            camPassStarted = camPassActive = true;
            StartCoroutine(CamPassRun(bt, hero));
        }

        static readonly string[] landmarkWords = { "Statue", "Tower", "Gate", "Gallows", "Obelisk", "Church", "Bell_Large", "Pillar_05" };

        List<Renderer> Landmarks(Battle bt, Hero hero)
        {
            var all = new List<Renderer>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                if (r.transform.IsChildOf(hero.transform)) continue;
                string n = r.name;
                bool named = landmarkWords.Any(w => n.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
                if (n.IndexOf("Fence", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                var b = r.bounds;
                if (b.size.y < 2.5f || Mathf.Max(b.size.x, b.size.z) > 30f) continue;
                float far = Flat2(b.center - hero.transform.position).magnitude;
                if (far > 70f) continue;
                // any other tall piece (5 m+: towers, ruins, trees by another name) counts too when it is near the field
                if (!named && (b.size.y < 5f || far > 40f || n.StartsWith("Terrain") || n.IndexOf("Cliff", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Mountain", StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                all.Add(r);
            }
            // biggest first; one per spot (5 m apart), at most 5
            var pick = new List<Renderer>();
            foreach (var r in all.OrderByDescending(r => landmarkWords.Any(w => r.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) ? 1 : 0).ThenByDescending(r => r.bounds.size.y * Mathf.Max(r.bounds.size.x, r.bounds.size.z)))
            {
                if (pick.Any(p => Flat2(p.bounds.center - r.bounds.center).magnitude < 5f)) continue;
                pick.Add(r);
                if (pick.Count >= 6) break;
            }
            return pick;
        }

        static float FadePct(Renderer r)
        {
            if (!r) return -1f;
            if (!r.enabled || r.forceRenderingOff || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) return 0f;
            string s = CameraOccluders.StateOf(r);
            if (s.StartsWith("faded to "))
            {
                int pc = s.IndexOf('%');
                if (pc > 9 && float.TryParse(s.Substring(9, pc - 9), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) return v / 100f;
            }
            return 1f;
        }

        void PlaceHero(Hero hero, Vector3 p)
        {
            if (CameraRig.GroundBelow(new Vector3(p.x, p.y + 15f, p.z), out float y)) p.y = y;
            var cc = hero.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            hero.transform.position = p;
            if (cc) cc.enabled = true;
        }

        IEnumerator CamPassRun(Battle bt, Hero hero)
        {
            Hero.ClipInvulnerable = true;
            var rig = CameraRig.I; var cam = GM.I ? GM.I.cam : Camera.main;
            var marks = Landmarks(bt, hero);
            camLog.AppendLine($"camera pass on {bt.provinceName} ({UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}), {Screen.width}x{Screen.height}: {marks.Count} pieces");
            foreach (var m in marks) camLog.AppendLine($"  {m.name} at {m.bounds.center:F1}, size {m.bounds.size:F1}, {CameraOccluders.StateOf(m)}, set piece {CameraOccluders.IsSetPiece(m)}");
            int idx = 0, popsAll = 0;
            foreach (var L in marks)
            {
                idx++;
                string tag = new string(L.name.Where(char.IsLetterOrDigit).ToArray());
                if (tag.Length > 24) tag = tag.Substring(0, 24);
                Vector3 c = L.bounds.center;
                Vector3 F = Flat(bt.centre - c);
                float R = Mathf.Max(L.bounds.extents.x, L.bounds.extents.z);
                foreach (bool high in new[] { false, true })
                {
                    string mode = high ? "high" : "third";
                    if (rig) rig.SetZoom(high ? 1f : 0f, true);
                    float yawDeg = Mathf.Atan2(F.x, F.z) * Mathf.Rad2Deg;
                    float s0 = R + 0.8f, s1 = R + (high ? 18f : 8f);
                    // settle at the start: the piece between the camera and the hero
                    for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime)
                    {
                        PlaceHero(hero, c + F * s0);
                        if (rig) { rig.lockTarget = null; rig.yaw = yawDeg; rig.highYaw = yawDeg; }
                        hero.transform.rotation = Quaternion.LookRotation(F);
                        yield return null;
                    }
                    Shot($"34_cam_{idx}_{tag}_{mode}_a");
                    camLog.Append(FadedNear(cam));
                    camLog.AppendLine($"[{idx} {L.name} {mode}] start: hero {s0:0.0} m out, lens {LensClear(cam, L):0.00} m from the piece's box, {FadeLine(L)}");
                    yield return null; yield return null;
                    float s = s0, prevA = FadePct(L), minClear = 99f; int pops = 0; bool shotB = false; float bestClearAt = s0;
                    var trace = new StringBuilder();
                    int frame = 0;
                    while (s < s1)
                    {
                        s += 1.5f * Time.deltaTime;
                        PlaceHero(hero, c + F * s);
                        if (rig) { rig.lockTarget = null; rig.yaw = yawDeg; rig.highYaw = yawDeg; }
                        hero.transform.rotation = Quaternion.LookRotation(F);
                        yield return new WaitForEndOfFrame();
                        float a = FadePct(L), clear = LensClear(cam, L);
                        if (Mathf.Abs(a - prevA) >= 0.35f) { pops++; trace.AppendLine($"    POP frame {frame}: {prevA:0.00} -> {a:0.00}, lens {clear:0.00} m"); }
                        if (clear < minClear) { minClear = clear; bestClearAt = s; }
                        if (frame % 10 == 0) trace.AppendLine($"    f{frame,4} hero {s:0.0} m, lens {clear,5:0.00} m from box, inside {L.bounds.Contains(cam.transform.position)}, drawn {a:0.00}, cam {cam.transform.position:F1}");
                        prevA = a; frame++;
                        if (!shotB && clear <= 0.05f) { shotB = true; Shot($"34_cam_{idx}_{tag}_{mode}_b"); trace.Append(FadedNear(cam)); }
                        yield return null;
                    }
                    if (!shotB)
                    {
                        // never touched: go back to the closest point and shoot there
                        for (int k = 0; k < 30; k++) { PlaceHero(hero, c + F * bestClearAt); if (rig) { rig.lockTarget = null; rig.yaw = yawDeg; rig.highYaw = yawDeg; } yield return null; }
                        Shot($"34_cam_{idx}_{tag}_{mode}_b");
                    }
                    for (int k = 0; k < 30; k++) { PlaceHero(hero, c + F * s1); if (rig) { rig.lockTarget = null; rig.yaw = yawDeg; rig.highYaw = yawDeg; } yield return null; }
                    Shot($"34_cam_{idx}_{tag}_{mode}_c");
                    popsAll += pops;
                    camLog.AppendLine($"[{idx} {L.name} {mode}] swept {s0:0.0} -> {s1:0.0} m over {frame} frames: closest lens {minClear:0.00} m (hero {bestClearAt:0.0} m out), opacity jumps of 35%+ in one frame: {pops}");
                    camLog.Append(trace);
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            camLog.AppendLine($"camera pass done: {marks.Count} pieces x 2 views, pops {popsAll}");
            if (rig) rig.SetZoom(0f, true);
            File.WriteAllText(Path.Combine(dir, "campass.txt"), camLog.ToString());
            Note("camera pass done; quitting");
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        /// Every renderer the occluder has faded or switched off within 12 m of the lens, with its material's shader and
        /// texture slots (to find what draws as a bright ghost).
        string FadedNear(Camera cam)
        {
            var sb = new StringBuilder();
            if (!cam) return "";
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r || !(r is MeshRenderer)) continue;
                string st = CameraOccluders.StateOf(r);
                if (st == "shown") continue;
                float d = Mathf.Sqrt(r.bounds.SqrDistance(cam.transform.position));
                if (d > 12f) continue;
                var m = r.sharedMaterial;
                string tex = m ? string.Join(",", m.GetTexturePropertyNames().Where(n => m.GetTexture(n)).Take(6)) : "-";
                sb.AppendLine($"      near lens {d:0.0} m: {r.name} size {r.bounds.size:F1} | {st} | mat {(m ? m.name + " / " + m.shader.name : "-")} | tex {tex}");
            }
            return sb.ToString();
        }

        static float LensClear(Camera cam, Renderer L) => cam && L ? Mathf.Sqrt(L.bounds.SqrDistance(cam.transform.position)) : -1f;
        static string FadeLine(Renderer L) => $"{CameraOccluders.StateOf(L)}, forceOff {L.forceRenderingOff}";
    }
}
