using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    // One camera, one unscaled clock per scene, one settlement callback. The persistent frame covers activation.
    public sealed class RegentEnding : MonoBehaviour
    {
        static RegentEnding instance;
        static RegentEndingKit prepared;
        public static bool Active => instance && !instance.resultShown;
        public static float BattleGain => Active ? 1f - Ease(0f, 0.72f, instance.elapsed) : 1f;
        internal static double KillClock { get; private set; }
        /// Round 35 (Core A, -endingvideo): the shot's clock. Real time normally; the video capture swaps in a frame clock
        /// (frames / 30) so the timeline, the log and the sound cues follow the captured frames instead of the slow capture.
        internal static Func<double> ClockOverride;
        internal static float Dt => ClockOverride != null && Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        internal static double Now => ClockOverride != null ? ClockOverride() : Time.realtimeSinceStartupAsDouble;
        internal static void MarkImpact(RegentEndingSound impactSound)
        {
            KillClock=Now;
            impactSound?.Play("bell");
        }
        internal static string Arg(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,flag);
            return i>=0 && i+1<args.Length && !args[i+1].StartsWith("-") ? args[i+1] : null;
        }

        internal static void Prewarm() { if (!prepared) prepared = Resources.Load<RegentEndingKit>("RegentEndingKit"); }
        static float Ease(float a,float b,float t) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));
        const float RainHold=2.20f;
        const float RainMapSeconds=7.80f;
        const float RainMapBeatSeconds=8.80f; // original map choreography, before the shortened withdrawal
        static float ShotStep(float t) => t < 0.25f ? Mathf.Min(Dt,0.085f) : Dt;

        internal static float Burst(float t)
        {
            // 58, 50 and 56 ms, with darkness between return strokes. The first stroke has an immediate attack.
            if (t<0 || t>=.286f) return 0;
            if (t<.058f) return 1f-Ease(.017f,.058f,t);
            if (t>=.108f && t<.158f) return .84f*(1f-Ease(.121f,.158f,t));
            if (t>=.230f) return .66f*(1f-Ease(.246f,.286f,t));
            return 0;
        }

        static float Glow(float age,float duration) =>
            Ease(0,duration*.21f,age)*(1f-Ease(duration*.21f,duration,age));

        GM gm;
        Enemy regent;
        Camera cam;
        Action loadMap, showResult;
        RegentEndingLook look;
        RegentEndingSound sound;
        RegentEndingWeather front;
        // Round 35 Core A: the war table's candles lit the frame edges during the pull-back. Their colour (not intensity:
        // FireFlicker owns that) is dimmed during the map shot and restored before the result.
        readonly System.Collections.Generic.List<(Light lamp,Color color)> candles=new();
        void Candles(float k) { foreach (var c in candles) if (c.lamp) c.lamp.color=c.color*k; }
        ProvinceAnchor keep;
        Vector3 startEye, closeEye, farEye, focus, restEye, mapAnchor, nearOffset, farOffset;
        Quaternion startRot, closeRot, farRot, restRot;
        float startFov, elapsed;
        bool rain, skipped, mapReady, handingOff, resultShown, oldInvulnerability;
        StreamWriter log;

        double sequenceStart;
        internal static void Play(GM owner, Enemy subject, RegentEndingSound impactSound, bool hadPicks, Action load, Action finish)
        {
            var go = new GameObject("The Pale Keep");
            DontDestroyOnLoad(go);
            var e=go.AddComponent<RegentEnding>();
            instance=e;
            e.gm=owner; e.cam=owner.cam; e.regent=subject;
            e.sequenceStart=hadPicks ? Now : KillClock; // time spent choosing the final cards leaves the fall and skip window intact
            e.loadMap=load; e.showResult=finish;
            string variant=Arg("-regentending");
#if GM_DEBUG
            variant ??= Arg("-endingtest");
            RegentEndingTest.ArmSkip();
#endif
            if (variant != "rain" && variant != "zoom") variant=PlayerPrefs.GetString("gm.regentEnding","rain"); // owner's pick 2026-11-26: rain
            e.rain=variant=="rain";
            e.sound=impactSound ?? new RegentEndingSound(go.transform);
            e.sound.Attach(go.transform);
            e.OpenLog();
            e.Begin();
        }

        void Begin()
        {
            LogAt(KillClock,"impact / "+(rain ? "rain" : "zoom"));
            if (!sound.LogImpactBell()) sound.Play("bell");
            Log("ownership, gear and ending receipt saved");
            oldInvulnerability=Hero.ClipInvulnerable;
            Hero.ClipInvulnerable=true;
            if (Hero.I)
            {
                Hero.I.enabled=false;
                if (rain && Hero.I.body && Hero.I.body.anim && Hero.I.body.anim.Ready)
                {
                    Hero.I.intent.Clear();
                    var anim=Hero.I.body.anim;
                    anim.Move(0f);
                    anim.Stop(.14f);
                    anim.SetSplit(0f);
                }
            }
            gm.rig.enabled=false;
            var occ=cam.GetComponent<CameraOccluders>(); if (occ) { occ.enabled=false; Destroy(occ); }
            GameInput.Locked=true;
            startEye=cam.transform.position; startRot=cam.transform.rotation; startFov=cam.fieldOfView;
            focus=regent.Pos + Vector3.up*1.2f;
            regent.timer=30f; // retain the falling body while its visible geometry sheds, before Horde can pool it
            closeEye=startEye+Vector3.up*.28f+(rain ? Vector3.zero : (focus-startEye)*.085f);
            closeRot=Quaternion.LookRotation(focus-closeEye);
            farEye=focus + new Vector3(-2.4f,43f,-14f);
            farRot=Quaternion.LookRotation(focus+Vector3.forward*1.6f-farEye);
            Prewarm();
            if (prepared) look=new RegentEndingLook(transform,cam,prepared);
            else { Debug.LogError("[RegentEnding] Missing kit. Run RegentEndingSetup.Install."); skipped=true; }
            var old=FindAnyObjectByType<GMAudio>();
            if (old) foreach (var s in old.GetComponentsInChildren<AudioSource>()) if (s.isPlaying) SoundLog("battle fade from",s);
            Log(rain ? "court falls / hold battle framing and HUD" : "court falls");
            StartCoroutine(Sequence());
        }

        void Update()
        {
            if (instance != this || resultShown) return;
            elapsed=(float)(Now-sequenceStart);
            bool pressed=false;
            if (Keyboard.current != null)
                foreach (var key in Keyboard.current.allKeys) if (key.wasPressedThisFrame) { pressed=true; break; }
            var m=Mouse.current;
            if (m!=null) pressed |= m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame ||
                m.middleButton.wasPressedThisFrame || m.backButton.wasPressedThisFrame || m.forwardButton.wasPressedThisFrame;
#if GM_DEBUG
            pressed |= RegentEndingTest.SkipPress(elapsed);
#endif
            float unlock=rain ? 3.5f : 2f;
            if (pressed && elapsed>=unlock && !skipped && !handingOff) { skipped=true; Log("skip accepted"); }
            else if (pressed && elapsed<unlock) Log("press ignored before skip unlock");
            sound?.Tick();
        }

        IEnumerator Sequence()
        {
            if (rain)
            {
                Time.timeScale=1f;
                if (!skipped)
                {
                    look.PrepareDust();
                    Vector3 feet=regent.Pos, scale=regent.transform.localScale;
                    Quaternion upright=regent.transform.rotation;
                    Log("Regent collapses / combat camera holds");
                    bool down=false;
                    while (true)
                    {
                        float age=(float)(Now-sequenceStart);
                        if (age>=.22f)
                        {
                            sound.Play("rumble",.45f,boostDb:7f);
                            sound.Level("rumble",Mathf.Lerp(.45f,1f,Ease(.73f,1.8f,age)));
                        }
                        if (age>=1.05f)
                        {
                            sound.StartFlightWind();
                            sound.FlightWind(.34f*Ease(1.05f,1.85f,age),.06f);
                        }
                        if (!down)
                        {
                            // Pivot the entire defeated hierarchy at its feet. This also carries rigid armour and capes.
                            float fall=Ease(0f,.69f,age);
                            regent.transform.SetPositionAndRotation(feet-Vector3.up*(.19f*fall),
                                upright*Quaternion.Euler(-51f*fall,0,0));
                            regent.transform.localScale=Vector3.Scale(scale,new Vector3(1f,1f-.58f*fall,1f));
                            look.Shed(regent,Ease(.13f,.96f,age),shortPlume:true);
                            if (age>=.96f)
                            {
                                down=true;
                                Log("Regent down / stillness");
                            }
                        }
                        if (age>=RainHold) break;
                        yield return null;
                    }
                }
            }
            look?.TakeOver();
            look?.DressBattle(rain,focus);
            if (!rain) look?.PrepareDust();
            Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
            Log("cinematic begins / HUD closed");
            // Battle cues below are relative to camera takeover. The receipt and impact clock are already live.
            float lift=rain ? 1.05f : 1.5f;
            float coverAt=rain ? 2.46f : lift+2f, cut=rain ? 3.40f : lift+3.05f;
            float stoneAt=rain ? .18f : cut-1.05f;
            bool dust=false, crane=false, veil=false, drops=false, yardFlash=false, cloudFlash=false;
            double yardStroke=double.NegativeInfinity;
            for (float t=0; t<cut && !skipped; t+=ShotStep(t))
            {
                if (!rain) Time.timeScale=Mathf.Lerp(0.055f,1f,Ease(0.12f,1.13f,t));
                if (t>=0.22f) sound.Play("rumble");
                if (rain)
                    sound.FlightWind(Mathf.Lerp(.34f,1f,Ease(0,coverAt,t)),.06f+.62f*Ease(0,cut,t));
                else if (t>=1.14f)
                {
                    sound.Play("wind",.19f);
                    sound.Level("wind",.19f+.81f*Ease(1.14f,2.94f,t));
                }
                if (t>=stoneAt) sound.Play("stone",0f,boostDb:rain ? 11f : 0f);
                sound.Level("stone",Ease(stoneAt,stoneAt+1.3f,t));
                if (!rain)
                {
                    float shedding=Ease(.88f,2.48f,t);
                    if (!dust && shedding>0) { dust=true; Log("bone dust turns north / dais dims"); }
                    look.Shed(regent,shedding);
                }
                float water=rain ? 1.12f*Ease(.18f,1.57f,t) : 0f;
                if (!drops && water>0) { drops=true; Log("rain reaches courtyard"); }
                look.Rain(water);
                if (rain && !yardFlash && t>=.96f)
                {
                    yardFlash=true; yardStroke=Now;
                    Log("sheet lightning on courtyard stone");
                }
                float yardAge=(float)(Now-yardStroke);
                float yard=Burst(yardAge);
                if (yardFlash && yardAge>=.27f) sound.Play("far");
                look.Light(rain ? Ease(.16f,1.55f,t) : Ease(lift,cut,t)*.6f,yard);
                if (rain) look.Courtyard(water,Ease(.10f,1.63f,t),yard,t);
                float gather=Ease(0,1.45f,t), pull=Ease(lift,cut+0.32f,t);
                if (!crane && pull>0) { crane=true; Log("crane leaves the field"); }
                Vector3 eye=Vector3.Lerp(Vector3.Lerp(startEye,closeEye,gather),farEye,pull);
                Quaternion rot=Quaternion.Slerp(Quaternion.Slerp(startRot,closeRot,gather),farRot,pull);
                if (rain)
                {
                    // Stay on the combat camera's side of the pillars and window. Once the lift begins,
                    // travel straight up through the open roof, with a short acceleration into a 30 m/s climb.
                    float gatherRain=Ease(0f,lift,t);
                    float climb=Mathf.Max(0f,t-lift);
                    float rise=30f*(climb-(1f-Mathf.Exp(-4.5f*climb))/4.5f);
                    eye=Vector3.Lerp(startEye,closeEye,gatherRain)+Vector3.up*rise;
                    rot=Quaternion.Slerp(startRot,Quaternion.LookRotation(focus-eye),gatherRain);
                }
                cam.transform.SetPositionAndRotation(eye,rot);
                cam.fieldOfView=rain ? startFov+6f*Ease(lift,coverAt,t) :
                    Mathf.Lerp(startFov,startFov*.94f,gather)+pull*3f;
                if (!veil && t>=coverAt) { veil=true; Log("enter cloud"); }
                float innerAt=rain ? coverAt+.85f : cut-.50f;
                float inside=Burst(t-innerAt);
                if (!cloudFlash && t>=innerAt) { cloudFlash=true; inside=1; Log("light inside passing cloud"); }
                look.CloudLight(inside,rain ? 0f : Ease(lift+.28f,coverAt+.10f,t));
                if (t>=cut-.20f) sound.Play("cloud",boostDb:rain ? 4f : 0f);
                look.Frame(Ease(coverAt,cut,t));
                yield return null;
            }

            Time.timeScale=1f;
            double opaqueAt=Now;
            look?.Frame(1f);
            // Request at the end of the first opaque frame, once the battle has actually been drawn.
            yield return new WaitForEndOfFrame();
            look?.LeaveBattle();
            Log("map requested under full cover");
            loadMap();
            while (!mapReady) { look?.Frame(1f); yield return null; }
            for (int i=0;i<2;i++) { look?.Frame(1f); yield return null; }
            Log("map settled under moving cloud");
            double leadAt=Math.Max(Now,opaqueAt+.37);
            while (!skipped && Now<leadAt)
            { look?.Frame(1f); yield return null; }
            float mapDuration=rain ? RainMapSeconds : 14f;
            const float strike=7.48f; // positions on the 14-second map choreography
            if (!skipped)
            {
                sound.Play("break");
                // The six-second rain phrase ebbs under the bolt and returns as the Court gate burns.
                sound.Play("score",rain ? .05f : .55f);
                sound.Play("wind",0f);
                sound.Play("stone",0f);
                sound.Play("rain",0f,boostDb:rain ? 6f : 0f);
                double prelapAt=Now, openAt=prelapAt+.30;
                while (!skipped && Now<openAt)
                {
                    if (rain) sound.Level("score",.05f+.50f*Ease(0f,.28f,(float)(Now-prelapAt)));
                    look.Frame(1f); yield return null;
                }
            }
            bool captured=false, flash=false, cleared=false, settled=false, greenOut=false, north=false, titled=false;
            bool inner=false, secondInner=false, lastInner=false, lit=false, withdrawing=false;
            double mapStroke=double.NegativeInfinity;
            if (!skipped) Log("cloud opens above Keep / map shot begins");
            for (float mapTime=0; mapTime<mapDuration && !skipped; mapTime+=ShotStep(mapTime))
            {
                // Preserve the reveal, bolt and gate exposure. Take one second out of the retreat.
                float t=rain ? (mapTime+(RainMapBeatSeconds-RainMapSeconds)*Ease(5.65f,RainMapSeconds,mapTime))
                    *(14f/RainMapBeatSeconds) : mapTime;
                float retreat=1f-Ease(8.85f,13.70f,t);
                float peak=Mathf.Lerp(rain ? .27f : .055f,1f,Ease(.70f,8.85f,t))*retreat;
                // Interpolate depth and subject position in the image separately. Depth has a single continuous pull.
                float travel=Ease(rain ? -2.35f : -.16f,13.80f,t), aim=Ease(2.0f,13.80f,t);
                float depth=Mathf.Lerp(nearOffset.z,farOffset.z,travel);
                var bearing=Vector3.Lerp(nearOffset/nearOffset.z,farOffset/farOffset.z,aim);
                float pitch=3.5f*Mathf.Sin(travel*Mathf.PI);
                if (rain) pitch+=7f*(1f-Ease(0f,5.8f,t));
                var rot=restRot*Quaternion.Euler(pitch,0,0);
                cam.transform.SetPositionAndRotation(mapAnchor-rot*(bearing*depth),rot);

                if (!flash && t>=strike)
                {
                    flash=true; mapStroke=Now;
                    Log("forked strike / three surface-light pulses");
                }
                float strikeAge=(float)(Now-mapStroke);
                float blink=Burst(strikeAge);
                float window=flash ? Ease(.29f,.55f,strikeAge)*(1f-Ease(2.05f,2.72f,strikeAge)) : 0;
                float innerGlow=.56f*Glow(t-3.22f,.52f)+.72f*Glow(t-5.40f,.60f)+.46f*Glow(t-9.20f,.55f);
                if (!inner && t>=3.22f) { inner=true; Log("distant light in the upper shelf"); }
                if (!secondInner && t>=5.40f) { secondInner=true; Log("light travels through the lower shelf"); }
                if (!lastInner && t>=9.20f) { lastInner=true; Log("last internal glow over the north"); }
                if (!lit && window>0f) { lit=true; Log("Court light burns inside the gate"); }
                if (!withdrawing && t>=8.85f) { withdrawing=true; Log("front withdraws"); }
                front?.Compose(peak,1f-Ease(10.25f,13.55f,t),innerGlow+.67f*blink,window,blink);
                if (front) look.MapFrame(front,window);
                look.CloudLight(0);
                look.Light(peak,blink);
                look.Rain((rain ? .49f : .13f)*retreat+peak*.57f);
                float standardAt=rain ? 1.24f : 1.29f;
                float titleStart=rain ? 1.47f : 1.50f, titleEnd=rain ? 3.85f : 4.80f;
                float titleIn=Ease(titleStart,titleStart+(rain ? .54f : .75f),mapTime);
                float cover=rain ? 1f-Mathf.Clamp01(mapTime/.66f) : 1f-Ease(0f,.68f,mapTime);
                look.Frame(cover,titleIn*(1f-Ease(titleEnd-(rain ? .54f : .79f),titleEnd,mapTime)),Ease(titleStart,titleStart+1.68f,mapTime));
                if (!captured && mapTime>=standardAt)
                {
                    captured=true; if (keep) keep.SetOwner(true);
                    Log("standard changes in the clear");
                }
                if (!titled && mapTime>=titleStart) { titled=true; Log("banner: The Pale Keep has fallen"); }
                if (!cleared && mapTime>=titleEnd) { cleared=true; Log("banner clear"); }
                if (flash && strikeAge>=.15f) sound.Play("near");
                if (!greenOut && flash && strikeAge>=2.72f) { greenOut=true; Log("Court window fades"); }
                if (!settled && t>=13.8f) { settled=true; Log("map camera settled"); }
                if (!north && t>=13.7f) { north=true; Log("northern bank holds"); }
                sound.Level("score",(.55f+.45f*Ease(0,.6f,t))*(1f-Ease(11.7f,14f,t)));
                if (rain)
                {
                    // Break into open air at the same instant the last shoulders pass the lens.
                    sound.FlightWind(Mathf.Lerp(1f,.22f,Ease(.30f,2.05f,mapTime))+.10f*Ease(10.15f,13.9f,t),
                        .68f+.32f*Ease(0,.66f,mapTime));
                    sound.Level("rain",Ease(0,3.7f,t)*Mathf.Lerp(.50f,.68f,Ease(9.65f,13.8f,t)));
                }
                else
                {
                    sound.Level("wind",1f-Ease(10.15f,13.9f,t));
                    sound.Level("rain",Ease(0,3.7f,t)*(1f-Ease(9.65f,13.8f,t)));
                }
                sound.Level("stone",(1f-Ease(0,4.9f,t))*.94f);
                sound.Level("near",1f-Ease(12.1f,13.92f,t));
                Candles(Mathf.Lerp(.2f,1f,Ease(12.3f,13.8f,t)));
                yield return null;
            }
            handingOff=true;
            // A skip press cannot also activate an underlying result control in the same input frame.
            if (skipped)
            {
                sound.BeginFade();
                look?.Light(0f);
                if (look!=null && front) look.MapFrame(front,0);
                float cover=look?.Cover ?? 1f;
                for (float t=0; t<0.16f; t+=Dt)
                {
                    float fade=Ease(0f,0.16f,t);
                    sound.Fade(1f-fade);
                    look?.Frame(Mathf.Lerp(cover,1f,fade));
                    yield return null;
                }
                sound.Fade(0f);
                look?.Frame(1f);
            }
            if (keep) keep.SetOwner(true);
            Candles(1f);
            cam.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            front?.Settle();
            yield return null;
            // Rain and wind continue through the menu animation and overlap the normal map mix.
            if (!rain) sound.StopAll();
            else if (skipped) sound.Play("rain",0f,boostDb:6f);
            var menus=look?.RevealMapMenus();
            if (menus)
            {
                Log("map menus slide in");
                menus.BeginEndingSlide();
                for (float t=0; t<GMMapScreen.EndingSlideSeconds; t+=Dt)
                {
                    if (rain && skipped)
                    {
                        float open=Ease(0,.22f,t);
                        sound.Level("rain",.68f*open);
                        sound.FlightWind(.32f*open,1f);
                    }
                    menus.PositionEndingSlide(t);
                    look.Frame(skipped ? 1f-Ease(0f,.16f,t) : 0f);
                    yield return null;
                }
                menus.EndEndingSlide();
            }
            look?.Close();
            Hero.ClipInvulnerable=oldInvulnerability;
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            Log("northern band retained / result and gear choice on the map");
            showResult();
            resultShown=true; // the ordinary audio pool can now accept map loops and UI sounds
            const float crossfade=1.25f;
            GMAudio.ResumeRegentMapMix(crossfade);
            Log("conquest music and ambience resume / ending weather crossfades");
            sound.BeginFade();
            for (float t=0; t<crossfade && instance==this; t+=Dt)
            {
                sound.Fade(1f-Ease(0,crossfade,t));
                yield return null;
            }
            sound.StopAll();
            Log("map audio handoff complete");
            if (instance==this) instance=null;
            log?.Dispose(); log=null;
            Destroy(gameObject);
        }

        internal static void MapReady(ConquestMap map)
        {
            var e=instance;
            e.restEye=e.cam.transform.position; e.restRot=e.cam.transform.rotation;
            e.keep=map ? map.Stronghold : null;
            Vector3 mapStart=e.keep ? e.keep.MapPosition + new Vector3(0,1.72f,1.16f) - e.cam.transform.forward * 22.5f : e.restEye;
            if (map) e.front=RegentEndingWeather.LeaveBand(map);
            if (e.rain && e.front) e.front.UseCourtWindow();
            e.mapAnchor=e.front ? e.front.Window : mapStart+e.cam.transform.forward*22.5f;
            var inv=Quaternion.Inverse(e.restRot);
            e.nearOffset=inv*(e.mapAnchor-mapStart);
            e.farOffset=inv*(e.mapAnchor-e.restEye);
            e.candles.Clear();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name=="Light_Candle") e.candles.Add((l,l.color));
            if (!e.skipped) e.Candles(.2f);
            if (e.keep && !e.skipped) e.keep.SetOwner(false); // visual only, campaign ownership has already been saved
            e.look?.MuteSceneUI();
            e.look?.RememberLight();
            e.mapReady=true;
            e.Log("authored map pose acquired / eye "+e.restEye+" / fov "+e.cam.fieldOfView);
        }

        void OpenLog()
        {
            try
            {
                string dir=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Campaign.SavePath)),"ending");
                Directory.CreateDirectory(dir);
                log=new StreamWriter(Path.Combine(dir,"ending_log.txt"),false) { AutoFlush=true };
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { Debug.LogWarning("[RegentEnding] " + ex.Message); }
        }
        void Log(string line)
        {
            LogAt(Now, line);
#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
            GMUIAuditRunner.EndingCue?.Invoke(line);
#endif
        }
        void LogAt(double clock,string line) => log?.WriteLine((clock-KillClock).ToString("F3",CultureInfo.InvariantCulture)+"  "+line);
        internal static void SoundLog(string action,AudioSource s,float target=-1f,double clock=-1)
        {
            if (!instance || !s || !s.clip) return;
            instance.LogAt(clock>=0 ? clock : Now,FormattableString.Invariant($"{action}  {s.clip.name}  volume={s.volume:F4}")+
                (target>=0f ? FormattableString.Invariant($"  target={target:F4}") : ""));
        }
        void OnApplicationQuit() { if (instance==this) { sound?.StopAll(); Log("application quit / receipt retained"); } }
        void OnDestroy() { Candles(1f); if (instance==this) instance=null; log?.Dispose(); }
    }
}
