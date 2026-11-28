#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Watch = System.Diagnostics.Stopwatch;

namespace Gravemarch.Core
{
    public sealed partial class AutoPilotR40Edges
    {
        bool fieldsSurvey;
        BattleMarkers layout;
        Rect[] outline;
        float measuredDistance;
        static float Gap(Vector3 a,Vector3 b) => new Vector2(a.x-b.x,a.z-b.z).magnitude;
        static Vector3 Bearing(float angle) => Quaternion.Euler(0,angle,0)*Vector3.forward;
        static void FieldLog(FormattableString line) => Debug.Log("[Fields] "+line.ToString(CI));

        IEnumerator SurveyFields(BattleMarkers marks)
        {
            Require(field=="ColdHarrow" || field=="GallowsHeath","unknown Purge field");
            Require((GameObject.Find("/R40_Grow")!=null)==after && marks.radius==(after?50:33) &&
                marks.halfExtents==Vector2.one*(after?52:35),"wrong field geometry in "+phase+" player");
            Require(Mathf.Abs(rig.highDistMax-22)<.01f,"22 m zoom unavailable");
            var cells = Enumerable.Range(0,nav.w*nav.h).Where(nav.IsWalk).Select(nav.Centre).ToArray();
            float area = cells.Length*NavGrid.Cell*NavGrid.Cell;
            var starts = marks.startCorners; var slots = marks.placeSlots;
            Require(starts.Length==3 && slots.Length==8 && marks.gateA && marks.gateB,"missing layout markers");
            float minGap = slots.SelectMany((a,i) => slots.Skip(i+1).Select(b => Gap(a.position,b.position))).Min();
            float far = cells.Max(c => Gap(c,marks.centre));
            FieldLog($"area {field} phase={phase} walkable={area:F0}m2 furthest={far:F2}m minSlotGap={minGap:F2}m");
            if (after)
            {
                Require(area>=6300 && area<=7700 && far<=50.1f && minGap>=25,"area, reach or spacing out of range");
                foreach (var t in slots.Concat(starts).Concat(marks.edgeSpawns).Concat(new[]{marks.gateA,marks.gateB}))
                    Require(nav.IsWalk(t.position),"unreachable "+t.name);
                Require(marks.edgeSpawns.Length==10 && marks.holdGateA && marks.holdGateB &&
                    marks.gateA==marks.holdGateA.inside && marks.gateB==marks.holdGateB.inside,"gate/edge marker references changed");
            }

            stage = "southwest start";
            var start = starts[0];
            Require(start.name.EndsWith("_SW",StringComparison.Ordinal) && Battle.I.startCorner==0 &&
                Gap(hero.transform.position,start.position)<1,"-startcorner 0 did not spawn at southwest marker");
            string baseline = Path.GetFullPath(Arg("-fieldreference") ?? throw new ArgumentException("-fieldreference"));
            string logRoot = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory,"Logs","r40_purge_fields"))+Path.DirectorySeparatorChar;
            Require(baseline.StartsWith(logRoot,StringComparison.OrdinalIgnoreCase),"start receipt outside lane Logs");
            string[] reference = after ? File.ReadAllLines(baseline) : null;
            if (after) Require(reference.Length==7 && reference[0]==field && reference[1]==start.name,"wrong start receipt");
            float yaw = after ? float.Parse(reference[2],CI) : start.eulerAngles.y;
            yield return SetView(start.position,yaw);
            Vector3 relative = cam.transform.position-hero.transform.position;
            if (after)
            {
                var expected = new Vector3(float.Parse(reference[3],CI),float.Parse(reference[4],CI),float.Parse(reference[5],CI));
                Require(Vector3.Distance(relative,expected)<.15f &&
                    Mathf.Abs(Mathf.DeltaAngle(cam.transform.eulerAngles.x,float.Parse(reference[6],CI)))<.2f,"mismatched start camera");
            }
            else
                File.WriteAllLines(baseline,new[]{field,start.name,yaw.ToString("R",CI),relative.x.ToString("R",CI),
                    relative.y.ToString("R",CI),relative.z.ToString("R",CI),cam.transform.eulerAngles.x.ToString("R",CI)});
            FieldLog($"start {field} phase={phase} marker={start.name} feet={hero.transform.position:F2} yaw={yaw:F2} cameraOffset={relative:F3}");
            yield return TimeStartCorner();
            yield return SaveFieldShot("start_SW");

            if (after)
            {
                // Select a flooded, capsule-clear edge station nearest each radial target. A hole
                // beside a grave cannot stand in for the perimeter. Each shot looks out of the field.
                for (int i=0; i<8; i++)
                {
                    stage = "perimeter "+Points[i];
                    var anchor = marks.centre+Bearing(i*45)*marks.radius;
                    var station = cells.Where(p => Gap(p,marks.centre)>=marks.radius-2.5f &&
                        AtPlayerEdge(marks,p,i)).OrderBy(p => Gap(p,anchor)).First();
                    Require(Gap(anchor,station)<6,"edge station drift at "+Points[i]);
                    yield return SetView(station,i*45);
                    yield return Capture(Points[i],22,measuredDistance);
                }
                for (int i=0; i<6; i++)
                {
                    stage = "ring "+(i+1);
                    float angle = (field=="ColdHarrow" ? 26 : 17)+i*60;
                    var anchor = marks.centre+Bearing(angle)*(i%2==0 ? 38 : 44);
                    var station = cells.Where(p => Gap(p,marks.centre)>33 && Gap(p,marks.centre)<50)
                        .OrderBy(p => Gap(p,anchor)).First();
                    Require(Gap(anchor,station)<4,"missing ring station");
                    yield return SetView(station,angle+(i%2==0 ? 120 : -108));
                    FieldLog($"ring {field} point={i+1} feet={hero.transform.position:F2} radius={Gap(hero.transform.position,marks.centre):F2}m");
                    yield return SaveFieldShot("ring_"+(i+1).ToString("00"));
                }
                yield return LayoutShot(marks,cells);
            }
            FieldLog($"survey {field} phase={phase} {(failed ? "FAIL" : "PASS")}");
            finished = true;
            Application.Quit(failed ? 1 : 0);
        }

        IEnumerator SetView(Vector3 p,float yaw)
        {
            hero.intent.Clear();
            cc.enabled=false;
            hero.transform.SetPositionAndRotation(p+Vector3.up*.08f,Quaternion.Euler(0,yaw,0));
            cc.enabled=true; Physics.SyncTransforms(); cc.Move(Vector3.down*.25f);
            rig.SnapBehindTarget(); rig.SetZoom(1,true); rig.highDistMin=rig.highDistMax=22f;
            double until=Time.realtimeSinceStartupAsDouble+4.4;
            do { rig.yaw=yaw; rig.pitch=14; yield return null; } while (Time.realtimeSinceStartupAsDouble<until);
            Vector3 focus=hero.transform.position+Vector3.up-Bearing(yaw)*1.2f;
            measuredDistance=Vector3.Distance(cam.transform.position,focus);
            Require(Mathf.Abs(measuredDistance-22)<.15f && Mathf.Abs(Mathf.DeltaAngle(cam.transform.eulerAngles.y,yaw))<.5f &&
                Mathf.Abs(cam.fieldOfView-40)<.2f && Vector3.Distance(hero.transform.position,p)<.6f,"camera/capsule drift at "+stage);
        }

        IEnumerator TimeStartCorner()
        {
            var samples = new double[360];
            yield return null;
            long previous=Watch.GetTimestamp();
            for (int i=0;i<samples.Length;i++)
            {
                yield return null;
                long now=Watch.GetTimestamp(); samples[i]=(now-previous)*1000d/Watch.Frequency; previous=now;
            }
            Array.Sort(samples);
            FieldLog($"time {field} phase={phase} frames={samples.Length} mean={samples.Average():F3} p50={samples[179]:F3} p95={samples[341]:F3} ms");
        }

        IEnumerator SaveFieldShot(string name)
        {
            yield return endFrame;
            var texture=ScreenCapture.CaptureScreenshotAsTexture();
            Require(texture && texture.width==1920 && texture.height==1080,"invalid "+name+" capture");
            try { File.WriteAllBytes(Path.Combine(dir,name+".png"),texture.EncodeToPNG()); }
            finally { Destroy(texture); }
        }

        IEnumerator LayoutShot(BattleMarkers marks,Vector3[] cells)
        {
            stage="layout";
            rig.enabled=false;
            var position=cam.transform.position; var rotation=cam.transform.rotation;
            bool fog=RenderSettings.fog; bool ortho=cam.orthographic; float size=cam.orthographicSize;
            try
            {
                RenderSettings.fog=false;
                cam.orthographic=true; cam.orthographicSize=marks.radius+9;
                cam.transform.SetPositionAndRotation(marks.centre+Vector3.up*93,Quaternion.Euler(90,0,0));
                // Project the actual flood boundary, including cover holes, onto the north-up field.
                float px=Screen.height/(2*cam.orthographicSize)*NavGrid.Cell;
                var lines=new List<Rect>();
                foreach (var c in cells)
                {
                    var s=cam.WorldToScreenPoint(c);
                    float left=s.x-px*.5f, top=Screen.height-s.y-px*.5f;
                    if (!nav.IsWalk(c+Vector3.left*NavGrid.Cell)) lines.Add(new Rect(left,top,2,px+1));
                    if (!nav.IsWalk(c+Vector3.right*NavGrid.Cell)) lines.Add(new Rect(left+px-1,top,2,px+1));
                    if (!nav.IsWalk(c+Vector3.forward*NavGrid.Cell)) lines.Add(new Rect(left,top,px+1,2));
                    if (!nav.IsWalk(c+Vector3.back*NavGrid.Cell)) lines.Add(new Rect(left,top+px-1,px+1,2));
                }
                outline=lines.ToArray(); layout=marks;
                yield return null;
                yield return SaveFieldShot("layout");
            }
            finally
            {
                layout=null; outline=null; cam.orthographic=ortho; cam.orthographicSize=size; RenderSettings.fog=fog;
                cam.transform.SetPositionAndRotation(position,rotation); rig.enabled=true;
            }
        }

        void OnGUI()
        {
            if (!layout || Event.current.type!=EventType.Repaint) return;
            Color previous=GUI.color;
            var label=new GUIStyle(GUI.skin.label){fontSize=19,fontStyle=FontStyle.Bold};
            var line=new Color(.38f,.94f,.86f);
            var gold=new Color(1f,.85f,.52f); var blue=new Color(.5f,.76f,1f);
            void Text(Rect at,string words,Color ink)
            {
                GUI.color=Color.white; label.normal.textColor=Color.black;
                GUI.Label(new Rect(at.x+2,at.y+2,at.width,at.height),words,label);
                label.normal.textColor=ink; GUI.Label(at,words,label);
            }
            void Pin(Transform mark,string words,Color ink)
            {
                Vector3 s=cam.WorldToScreenPoint(mark.position);
                float x=s.x,y=Screen.height-s.y;
                GUI.color=Color.black; GUI.DrawTexture(new Rect(x-7,y-7,14,14),Texture2D.whiteTexture);
                GUI.color=ink; GUI.DrawTexture(new Rect(x-4,y-4,8,8),Texture2D.whiteTexture);
                Text(new Rect(x+10,y-15,150,32),words,ink);
            }
            GUI.color=line;
            foreach (var r in outline) GUI.DrawTexture(r,Texture2D.whiteTexture);
            Text(new Rect(35,30,450,34),layout.provinceName+"   /   North up",Color.white);
            Text(new Rect(35,70,450,34),"Walkable ground   "+nav.Walkable+" m²",line);
            Text(new Rect(35,106,440,34),"S1–S8   Place slots",gold);
            Text(new Rect(35,142,440,34),"A / B   Gates",blue);
            Text(new Rect(35,178,440,34),"SW / SE / N   Starts",Color.white);
            for (int i=0;i<layout.placeSlots.Length;i++) Pin(layout.placeSlots[i],"S"+(i+1),gold);
            Pin(layout.gateA,"A",blue); Pin(layout.gateB,"B",blue);
            foreach (var t in layout.startCorners) Pin(t,t.name.Replace("StartCorner_",""),Color.white);
            GUI.color=previous;
        }
    }
}
#endif
