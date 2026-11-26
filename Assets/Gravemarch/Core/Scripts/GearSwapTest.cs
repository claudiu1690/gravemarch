using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 22 test (Core B; owner: "why can't I change gear during battle?"). `-gearswap <dir>` with an autotest: at 0:30
    /// of battle 1, while the hero is mid-swing, it pauses through GameRequests.Pause, equips a greatsword and a helm through
    /// GameRequests.Equip (the requests the pause Armoury sends), resumes, and writes before / paused / after shots, a 6 s clip
    /// (frames) and a report of the hero's numbers before and after. Nothing happens without the flag.
    public class GearSwapTest : MonoBehaviour
    {
        string dir; bool done, armoury; readonly System.Text.StringBuilder log = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-gearswap");
            int j = Array.IndexOf(a, "-armouryshots"); bool shots = j >= 0 && j < a.Length - 1;
            if (shots) i = j;
            if (i < 0 || i >= a.Length - 1) return;
            var go = new GameObject("[GearSwapTest]"); DontDestroyOnLoad(go);
            var t = go.AddComponent<GearSwapTest>(); t.armoury = shots;
            t.dir = Path.IsPathRooted(a[i + 1]) ? a[i + 1] : Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, a[i + 1]));
            Directory.CreateDirectory(t.dir);
        }

        void Update()
        {
            if (done || !Battle.I || !Hero.I || GameState.Flow != FlowState.Battle) return;
            if (Battle.I.time < (armoury ? 12f : 30f) || (!armoury && Hero.I.state != Hero.State.Attack)) return;   // mid-combo, on purpose
            done = true; StartCoroutine(armoury ? Armoury() : Run());
        }

        /// Round 24 (-armouryshots <dir>): the pause Armoury with every item that has a picture, each chosen in turn, as the
        /// player sees it (the owner's note: chest and hood pictures showed the body under them).
        IEnumerator Armoury()
        {
            var ids = new[] { "witch_hunters_hood", "hexed_brigandine", "leech_knights_cuirass", "tithe_circlet", "rimewatch_hauberk", "crown_pale_warden", "bonewardens_mail", "ossuary_helm", "colossus_heart", "rimewatch_helm", "gallowgate_plate", "frostbitten_grips" };
            for (int n = 0; n < ids.Length; n++) Gear.Add(Gear.NewPiece(ids[n], n % 4, "test"), false);
            GameRequests.Pause?.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            var root = FindAnyObjectByType<GMUIRoot>(FindObjectsInactive.Include);
            if (root) root.OpenArmoury(false);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("armoury_grid.png");
            var arm = FindAnyObjectByType<GMArmoury>(FindObjectsInactive.Include);
            for (int n = 0; arm && n < ids.Length; n++)
            {
                arm.HarnessSelectStash(n);
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Shot($"armoury_{n:00}_{ids[n]}.png");
            }
            if (root) root.CloseOverlays();
            GameRequests.Resume?.Invoke();
            Debug.Log("[GearSwapTest] armoury shots done");
        }

        string Numbers()
        {
            var k = Weapons.Kind; var m = k.combo[0];
            return $"weapon {Weapons.Current} ({Gear.Worn(GearSlot.Weapon)?.id}), helm {Gear.Worn(GearSlot.Helm)?.id ?? "none"}; light swing foes {Weapons.Foes(m)}, reach {Weapons.Reach(m):0.0} m; " +
                   $"life {Hero.I.Hp:0}/{Hero.I.HpMax:0}; damage x{Stats.Damage:0.00}; Domain points {string.Join(" ", Stats.Points)}; hero state {Hero.I.state}; " +
                   $"in hand {(Hero.I.body ? Hero.I.body.Held : null)}; look weapon {(Hero.I.body ? Hero.I.body.WeaponOf : "")}, helm {(Hero.I.body && Hero.I.body.LookOf(HeroBody.Look.Helm) != null ? "on" : "off")}";
        }

        IEnumerator Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, name)); yield return null; yield return null; }

        /// A still of the hero from the front-left at 3.2 m (the rig held for that frame), with the HUD as it is.
        IEnumerator Look(string name)
        {
            var rig = CameraRig.I; var h = Hero.I; if (!rig || !h || !rig.cam) yield break;
            rig.enabled = false;
            Vector3 c = h.transform.position + Vector3.up * 1.1f;
            Vector3 from = c + Quaternion.Euler(0, -35f, 0) * h.transform.forward * 3.2f + Vector3.up * 0.6f;
            rig.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
            rig.cam.fieldOfView = 50f;
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name));
            yield return null; yield return null;
            rig.enabled = true;
        }

        IEnumerator Run()
        {
            var gs = Gear.NewPiece("executioners_greatsword", 2, "test"); Gear.Add(gs, false);
            var helm = Gear.NewPiece("gallowgate_greathelm", 2, "test"); Gear.Add(helm, false);
            log.AppendLine($"battle time {Battle.I.time:0.0} s");
            log.AppendLine("BEFORE  " + Numbers());
            yield return Shot("1_before_mid_swing.png");
            yield return Look("1b_before_look.png");
            GameRequests.Pause?.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            log.AppendLine($"paused: flow {GameState.Flow}, GearLocked {GameState.GearLocked}");
            yield return Shot("2_paused.png");
            GameRequests.Equip?.Invoke(gs.uid);
            GameRequests.Equip?.Invoke(helm.uid);
            yield return new WaitForSecondsRealtime(0.3f);
            log.AppendLine("PAUSED, AFTER EQUIP  " + Numbers());
            yield return Shot("3_paused_after_equip.png");
            GameRequests.Resume?.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            log.AppendLine($"resumed: flow {GameState.Flow}");
            log.AppendLine("AFTER   " + Numbers());
            yield return Shot("4_resumed.png");
            yield return Look("4b_after_look.png");
            // 6 s of the new moveset
            Directory.CreateDirectory(Path.Combine(dir, "clip"));
            Time.captureFramerate = 30;
            int swings0 = Hero.TypeSwings;
            for (int f = 0; f < 180; f++) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, "clip", $"f_{f:0000}.png")); yield return null; }
            Time.captureFramerate = 0;
            log.AppendLine($"6 s later: {Numbers()}; typed swings in those 6 s {Hero.TypeSwings - swings0}");
            File.WriteAllText(Path.Combine(dir, "gearswap_report.txt"), log.ToString());
            Debug.Log("[GearSwapTest]\n" + log);
        }
    }
}
