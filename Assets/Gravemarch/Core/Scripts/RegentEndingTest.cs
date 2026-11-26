#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    internal sealed class RegentEndingTest : MonoBehaviour
    {
        string shots;
        float interval;
        static float skipAt = -1f;
        static bool skipSent;
        readonly List<(string file, double clock)> frames = new();
        double deadline;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (Application.isEditor || !Environment.GetCommandLineArgs().Contains("-endingtest")) return;
            string variant=RegentEnding.Arg("-endingtest"), dir=RegentEnding.Arg("-savedir");
            if ((variant!="rain" && variant!="zoom") || string.IsNullOrWhiteSpace(dir))
            { Fail("Use -endingtest zoom|rain and an isolated -savedir."); return; }
            string test=Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
            string owner=Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if (test.StartsWith(owner,StringComparison.OrdinalIgnoreCase))
            { Fail("The ending test requires a save directory outside the live campaign folder."); return; }
            Directory.CreateDirectory(test);
            Campaign.SavePathOverride=Path.Combine(test,"gravemarch_save.json");
            Gear.SavePathOverride=Path.Combine(test,"gravemarch_gear.json");
            // Start with the normal starter gear even on a repeated capture in the same test directory.
            Gear.Unload(); Gear.NoPersist=true; Gear.EnsureLoaded(); Gear.NoPersist=false;
            var go=new GameObject("Regent capture");
            DontDestroyOnLoad(go);
            go.AddComponent<RegentEndingTest>();
        }

        static void Fail(string message)
        {
            Debug.LogError("[RegentEndingTest] "+message);
            Environment.Exit(2); // a malformed test must exit before Boot can access the live save
        }
        static float Number(string flag,float fallback)
        {
            return float.TryParse(RegentEnding.Arg(flag),NumberStyles.Float,CultureInfo.InvariantCulture,out float v) &&
                !float.IsNaN(v) && !float.IsInfinity(v) ? v : fallback;
        }
        internal static void ArmSkip() { skipAt=Number("-endingskip",-1f); skipSent=false; }

        internal static bool SkipPress(float elapsed)
        {
            if (skipSent || skipAt<0 || elapsed<skipAt) return false;
            skipSent=true;
            return true;
        }

        IEnumerator Start()
        {
            shots=RegentEnding.Arg("-endingshots");
            if (!string.IsNullOrWhiteSpace(shots))
            {
                shots=Path.GetFullPath(Path.Combine(Environment.CurrentDirectory,shots));
                Directory.CreateDirectory(shots);
                if (Directory.EnumerateFiles(shots,"f_*.png").Any())
                { Fail("Choose a fresh -endingshots folder so frames from different cuts cannot mix."); yield break; }
            }
            interval=Mathf.Max(0.016f,Number("-endinginterval",0.25f));
            Hero.ClipInvulnerable=true;
            deadline=RegentEnding.Now+180;
            yield return null;
            while (!GM.I || !GM.I.QuickReady || GameState.Flow!=FlowState.Title) { Watchdog(); yield return null; }
            GameRequests.StartNewGame();
            GameRequests.ConfirmHero(new HeroLook());
            while (!GM.I.QuickReady || GameState.Flow!=FlowState.ConquestMap) { Watchdog(); yield return null; }
            var boss=GM.I.campaign.provinces.Single(p => p.stronghold);
            GM.I.DevOpen(boss.id);
            GameRequests.SelectProvince(boss.id);
            GameRequests.AttackProvince(boss.id);
            while (GameState.Flow!=FlowState.Battle || !Battle.I || !Battle.I.EndingTestTarget) { Watchdog(); yield return null; }
            var battle=Battle.I;
            var target=battle.EndingTestTarget;
            var hero=Hero.I;
            // Give the normal follow camera a few seconds to compose the dais before the proof strike.
            var standing=target.position-Vector3.forward*3.7f;
            standing.y=Horde.GroundY(standing,target.position.y);
            var cc=hero.GetComponent<CharacterController>();
            cc.enabled=false; hero.transform.SetPositionAndRotation(standing,Quaternion.LookRotation(Vector3.forward)); cc.enabled=true;
            hero.autopilot=true; Hero.Manual=true; hero.intent.Clear(); hero.intent.aim=Vector3.forward;
            GM.I.rig.yaw=0; GM.I.rig.lockTarget=target;
            double strike=RegentEnding.Now+4.5, next=strike-1.0;
            bool hit=false;
            double resultAt=-1;
            var eof=new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                double now=RegentEnding.Now;
                if (shots!=null && (now>=next || (resultAt>=0 && now-resultAt>=2f)))
                {
                    string file="f_"+frames.Count.ToString("D4")+".png";
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(shots,file),frame.EncodeToPNG());
                    Destroy(frame);
                    frames.Add((file,now));
                    next+=interval;
                    if (next<now) next=now+interval;
                }
                if (!hit && now>=strike-0.28) hero.intent.attack=true;
                if (!hit && now>=strike) hit=battle.EndingTestStrike();
                if (hit && !RegentEnding.Active && GameState.Flow==FlowState.Result)
                {
                    if (resultAt<0) resultAt=now;
                    if (shots==null || now-resultAt>=2f) break;
                }
                Watchdog();
            }
            if (shots!=null) File.WriteAllLines(Path.Combine(shots,"frames.txt"),frames.Select(f =>
                f.file+" "+(f.clock-RegentEnding.KillClock).ToString("F4",CultureInfo.InvariantCulture)));
            string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var map=FindAnyObjectByType<ConquestMap>();
            var receipt=RegentEndingReceipt.Read();
            if (scene!=GM.I.mapScene || !map || !map.Stronghold || !map.Stronghold.Held || !boss.held || !boss.endClaimed ||
                !map.GetComponent<RegentEndingWeather>() || !Campaign.HasSave || !File.Exists(Gear.SavePath) ||
                receipt==null || !receipt.pending || receipt.offers.Count!=3 || GameState.SpoilsChoice.Count!=3 ||
                receipt.paid.Any(id=>Gear.Find(id)==null))
            { Fail("Campaign, map or three-piece boss reward did not settle."); yield break; }
            Debug.Log("[RegentEndingTest] Captured "+frames.Count+" frames. Keep held, boss paid, three choices on "+scene);
            Hero.ClipInvulnerable=false;
            if (shots!=null) Application.Quit(0);
        }
        void Watchdog() { if (RegentEnding.Now>deadline) Fail("Timed out in "+GameState.Flow); }
    }
}
#endif
