#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        IEnumerator SorcererTest(bool looks)
        {
            float previous = Time.captureDeltaTime;
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            Hero.ClipInvulnerable = true; Caster.autopilot = true; Caster.intent.Clear();
            int exit = 0;
            try
            {
                yield return RunTrial(SorcTrials(looks, CaptureFailed), error => { Debug.LogException(error); exit = 1; });
            }
            finally
            {
                if (picker) CloseHeroPicker();
                Time.captureDeltaTime = previous;
            }
            Application.Quit(exit);

            void CaptureFailed(string name, Exception error)
            {
                Debug.LogWarning($"[SorcCapture] {name}: {error.Message}");
                exit = 1;
            }
        }

        // Drive nested enumerators here so exceptions after a yield reach the owning trial.
        static IEnumerator RunTrial(IEnumerator trial, Action<Exception> failed)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(trial);
            try
            {
                while (stack.Count > 0)
                {
                    object wait = null;
                    try
                    {
                        var next = stack.Peek();
                        if (!next.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                        wait = next.Current;
                        if (wait is IEnumerator child) { stack.Push(child); continue; }
                    }
                    catch (Exception error) { failed(error); break; }
                    yield return wait;
                }
            }
            finally
            {
                while (stack.Count > 0)
                {
                    try { (stack.Pop() as IDisposable)?.Dispose(); }
                    catch (Exception error) { failed(error); }
                }
            }
        }

        IEnumerator SorcTrials(bool looks, Action<string, Exception> captureFailed)
        {
            if (!SorcererCatalogue.Current || !KnightFx.Begin(writeReport:true))
                throw new InvalidOperationException("Combined sandbox FX source audit failed");
            string folder = Path.Combine(ProjectFolder, "docs", "shots", "sorc");
            void Attempt(string name, Action action)
            {
                try { action(); }
                catch (Exception error) when (looks) { captureFailed(name, error); }
            }
            IEnumerator Step(string name, IEnumerator work) =>
                looks ? RunTrial(work, error => captureFailed(name, error)) : work;

            Attempt(folder, () => Directory.CreateDirectory(folder));
            yield return Step("1920x1080 setup", SorcResolution(1920, 1080));
            CameraCapture buffers = null;
            if (looks) Attempt("capture target", () => buffers = new CameraCapture(1920, 1080));
            using var capture = buffers;
            var camera = CameraRig.I ? CameraRig.I.cam : null;
            if (looks && CameraRig.I) CameraRig.I.SetZoom(1f, true);
            Camera close = null;
            var writtenSkills = new List<string>();
            void Frame(Camera view, string name) =>
                Attempt(name, () => capture.Write(view, Path.Combine(folder, name)));
            var end = new WaitForEndOfFrame();
            // Glacier is sampled throughout its drift. Ray signals during the hold.
            var shots = new (string layer, float age)[] {
                ("bolt.dart", 0), ("lance.spear", .10f), ("hoarfrost.crust", .75f),
                ("glacierheart.orb", 0), ("witchmark.dart", .14f), ("glyph.sprung", .34f),
                ("witchfall.strike", 0), ("bloodray.midHold", 0), ("redtide.splash", .16f),
                ("bloodstones.stone", .32f), ("spikes.front", .25f), ("shards.needle", 0),
                ("charnelskull.skull", 0)
            };
            var startingPosition = Origin;
            int failures = 0;
            for (int i = 0; i < SpellIds.Length; i++)
                yield return Step(SpellIds[i], Skill(i));

            IEnumerator Skill(int i)
            {
                string id = SpellIds[i];
                if (looks) PlaceProofHero(startingPosition);
                yield return Populate(id);
                // The ordinary Count card makes the fan visible in a single frame.
                var skill = byId[id].skill;
                int[] savedUp = skill.up;
                try
                {
                    if (looks && id is ("shards" or "glacierheart"))
                    {
                        skill.up = savedUp == null ? new int[SkillTracks.Extra + 1] : (int[])savedUp.Clone();
                        skill.up[SkillTracks.Count] = Mathf.Max(2, skill.up[SkillTracks.Count]);
                    }
                    yield return Step(id + " frame", CastAndFrame(i, $"skill_{i:00}_{id}", true));
                    if (looks && id=="glyph")
                    {
                        yield return new WaitForSeconds(3.6f);
                        yield return Populate(id);
                        hangingTree=false;
                        try { yield return Step("Witherbriar",CastAndFrame(i,"glyph_a_sprung",false)); }
                        finally { hangingTree=true; }
                    }
                }
                finally { skill.up = savedUp; }
                yield return new WaitForSeconds(id == "glacierheart" ? 3.2f : id == "hoarfrost" ? 4.2f : id == "bloodray" ? 1.8f : 1.1f);
                var (layers, missing) = SorcererFx.Counts(id);
                Debug.Log($"[SorcFx] {byId[id].name} layers={layers} missing={missing}");
                if (layers == 0 || missing != 0) failures++;
                if (id == "bloodstones") { stonesActive = false; yield return end; }
            }

            IEnumerator CastAndFrame(int i, string stem, bool pair)
            {
                if (!looks)
                {
                    yield return CastShots(i,stem,pair);
                    yield break;
                }
                string id = SpellIds[i];
                using var pass = new SorcererLookPass(camera,id,Path.Combine(folder,stem+"_peak22m"));
                float start = Time.time;
                bool shotsDone = false;
                SorcererTarget += pass.SetTarget;
                var sampler = StartCoroutine(RunTrial(SampleCast(),error => captureFailed(id+" coverage",error)));
                try
                {
                    yield return RunTrial(CastShots(i,stem,pair),error => captureFailed(stem,error));
                    shotsDone = true;
                    yield return sampler;
                    pass.Report(byId[id].name);
                }
                finally { StopCoroutine(sampler); SorcererTarget -= pass.SetTarget; }

                IEnumerator SampleCast()
                {
                    // Fixed gameplay lens and pitch. Follow the hero from 22 metres for the whole cast.
                    // Short casts need every simulated frame to catch the burst and first contact.
                    while (!pass.Started && Time.time-start<5) yield return end;
                    float began = Time.time;
                    while ((!shotsDone || pass.Alive) && Time.time-began<12)
                    {
                        pass.Sample(Origin + Vector3.up);
                        if (id=="witchmark" && shotsDone) break; // flight, impact and attached brand have been sampled
                        if (id=="bloodstones" && Time.time-began>=2.1f) break; // a complete standing orbit
                        yield return end;
                        if (id is "glyph" or "hoarfrost" or "glacierheart" or "bloodstones" or "bloodray") yield return end;
                    }
                }
            }

            IEnumerator CastShots(int i, string stem, bool pair)
            {
                string id = SpellIds[i];
                var row = byId[id];
                int before = row.casts;
                var (layer, age) = shots[i];
                float born = -1, travelForFrame = 0;
                bool armedWritten = false;
                GameObject lead = null, orb = null, patch = null, bounce = null, brand = null;
                var beforeTide = new Dictionary<Enemy,Vector3>();
                bool tideComposition = false;
                Vector3 tideCenter = Origin;
                Quaternion tideView = camera ? camera.transform.rotation : Quaternion.identity;
                float tideFov = camera ? camera.fieldOfView : 40;
                string concept = hangingTree ? "b" : "a";
                void Pair(string name,Vector3 at,float border)
                {
                    foreach(int distance in new[]{22,12})
                    {
                        string path = Path.Combine(folder,$"{name}_{distance}m.png");
                        if (id=="redtide") TideFrame(path,distance);
                        else WriteSkillFrame(capture,camera,path,new List<Vector3>{at},border,distance);
                    }
                }
                void TideFrame(string path, float distance)
                {
                    var position = camera.transform.position;
                    var rotation = camera.transform.rotation;
                    float fov = camera.fieldOfView;
                    try
                    {
                        // Keep the hero and the right-hand crest in the same fixed composition
                        // through the push. Fitting the far edge of every sector widened the lens.
                        Vector3 focus = tideCenter + Vector3.up + tideView * Vector3.right * 1.4f;
                        camera.transform.SetPositionAndRotation(focus - tideView * Vector3.forward * distance, tideView);
                        camera.fieldOfView = tideFov;
                        capture.Write(camera,path);
                    }
                    finally { camera.transform.SetPositionAndRotation(position,rotation); camera.fieldOfView=fov; }
                }
                int CountAt(Vector3 p,float radius) => Enemy.All.Count(e=>Valid(e) && Horizontal(e.Pos-p).magnitude<=radius);
                Vector3 launch = default;
                float orbBorn = 0;
                ParticleSystem wake = null;
                var parts = new List<GameObject>();
                var darts = new List<(GameObject fx, Vector3 start)>();
                void Observe(string key, GameObject go)
                {
                    if (key == "glacierheart.orb") { orb = go; orbBorn = Time.time; }
                    if (key == "glacierheart.wake") wake = go.GetComponent<ParticleSystem>();
                    if (looks && id == "glacierheart" && key == "glacierheart.dart") darts.Add((go,go.transform.position));
                    if (key == "charnelskull.bounce" && !bounce) bounce = go;
                    if (id == "witchmark" && key == "witchmark.hit") brand = go;
                    if (looks && id=="glyph" && key=="glyph.armed" && !armedWritten)
                    {
                        patch=go;
                        Attempt("armed "+concept,()=>{
                            Debug.Log($"[SorcCrowd] Glyph {concept} living={GlyphWitnesses()}");
                            Pair("glyph_"+concept+"_armed",go.transform.position,Reach(row.skill));
                            armedWritten=true;
                        });
                    }
                    if(looks && id=="redtide" && key=="redtide.before" && beforeTide.Count==0)
                    {
                        tideCenter = Origin;
                        foreach(var e in Nearby(tideCenter,Reach(row.skill))) beforeTide[e]=e.Pos;
                        int bodies=beforeTide.Keys.Count(e=>!e.Unflinching);
                        bool captain=beforeTide.Keys.Any(e=>e.kind.captain);
                        bool lord=beforeTide.Keys.Any(e=>e.kind==EnemyKind.Lord);
                        tideComposition=bodies>=Battle.SorcProofMinimum && captain && lord;
                        Debug.Log($"[SorcCrowd] Red Tide horde={bodies} captain={captain} lord={lord}");
                        Attempt("redtide before", () => Pair("redtide_before",tideCenter,1.3f));
                    }
                    if (key != layer || row.casts == before) return;
                    parts.Add(go);
                    if (born >= 0) return;
                    born = Time.time; lead = go; launch = go.transform.position;
                    if (looks && id is ("bolt" or "shards"))
                    {
                        float gap = Enemy.All.Where(Valid).Select(e => Horizontal(e.Pos - launch).magnitude - e.Radius - .18f)
                            .DefaultIfEmpty(6).Min();
                        travelForFrame = Mathf.Clamp(.65f * gap, .40f, 3.8f);
                    }
                }
                IEnumerator GlacierFrame(float timeout)
                {
                    while (!orb && Time.time < timeout) yield return end;
                    if (!orb) throw new InvalidOperationException("Glacier Heart never released");
                    float duration = 3 + .5f * Up(row.skill,SkillTracks.Extra);
                    var roll = orb.transform.Find("Rolling ice");
                    var cat = SorcererCatalogue.Current;
                    var material = roll.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial;
                    float diameter = roll.TransformVector(cat.useFallbackIce ? cat.fallbackIceChord : cat.primaryIceChord).magnitude;
                    var blades = roll.GetComponentsInChildren<MeshRenderer>();
                    float skeletonHeight = Enemy.All.Where(e => Valid(e) && e.model != null)
                        .Select(e => e.model.height*e.scaleMul).DefaultIfEmpty(1.9f).Max();
                    var emitters = orb.GetComponentsInChildren<ParticleSystem>();
                    var best = (crowd: false, darts: 0, taller: false, separation: 0);
                    int bestCrowd = 0, mist = 0, chips = 0, crust = 0;
                    float bestAge = 0, bestHeight = 0;
                    string path = Path.Combine(folder, stem + ".png");
                    while (orb && Time.time-orbBorn <= duration*.78f)
                    {
                        yield return end;
                        if (!orb || Time.time-orbBorn < duration*.40f) continue;
                        darts.RemoveAll(d => !d.fx);
                        if (darts.Count == 0) continue;
                        int crowd = CountAt(orb.transform.position,3.5f);
                        // Prefer a qualifying crowd, then the peak number of live darts.
                        // Break ties after the projectiles have visibly cleared their launch seats.
                        float height = blades.Max(r => r.bounds.max.y) - GroundAt(orb.transform.position).y;
                        int separation = Mathf.FloorToInt(4*darts.Average(d => Vector3.Distance(d.start,d.fx.transform.position)));
                        var score = (crowd >= Battle.SorcProofMinimum, darts.Count, height > skeletonHeight, separation);
                        if (score.CompareTo(best) <= 0) continue;
                        var framePoints = darts.Select(d => d.fx.transform.position).ToList();
                        framePoints.Add(orb.transform.position);
                        framePoints.Add(GroundAt(orb.transform.position - orb.transform.forward*3));
                        WriteSkillFrame(capture,camera,path,framePoints,1.4f,22);
                        WriteSkillFrame(capture,camera,Path.Combine(folder,stem+"_close.png"),framePoints,1.4f,12);
                        best = score; bestCrowd = crowd; bestAge = Time.time-orbBorn; bestHeight = height;
                        mist = emitters.Where(ps => ps.name == "Smoke").Sum(ps => ps.particleCount);
                        chips = emitters.Where(ps => ps.name == "Shedding ice").Sum(ps => ps.particleCount);
                        crust = wake ? wake.particleCount : 0;
                    }
                    if (best.darts == 0) throw new InvalidOperationException("No darts in flight during mid-drift");
                    writtenSkills.Add(path);
                    Debug.Log($"[SorcCrowd] glacierheart living={bestCrowd}");
                    Debug.Log($"[GlacierProof] drift={bestAge:F2}s diameter={diameter:F2}m top={bestHeight:F2}m skeleton={skeletonHeight:F2}m darts={best.darts} material={material.name} mist={mist} chips={chips} crust={crust}");
                    if (!best.crowd || !best.taller)
                        Debug.Log($"[GlacierProof] advisory crowd={bestCrowd} taller={best.taller}");
                    if (Mathf.Abs(diameter-SorcererProps.GlacierDiameter)>.05f ||
                        best.darts < 2+Up(row.skill,SkillTracks.Count) || material!=cat.iceFinish || mist==0 || chips==0 || crust==0)
                        captureFailed("Glacier Heart mid-drift", new InvalidOperationException("See [GlacierProof] and the paired frames"));
                }
                void CheckSkull(Camera view)
                {
                    var cat = SorcererCatalogue.Current;
                    var shell = lead.GetComponentInChildren<MeshFilter>();
                    var material = shell.GetComponent<MeshRenderer>().sharedMaterial;
                    float width = shell.transform.TransformVector(Vector3.right*shell.sharedMesh.bounds.size.x).magnitude;
                    bool textured = material == cat.boneFinish && shell.GetComponent<MeshRenderer>().sharedMaterials.SequenceEqual(cat.boneSlots) &&
                        SorcererCatalogue.Atlas(material) && shell.sharedMesh == cat.boneMesh;
                    int eyes = capture.VisibleSkullEyes(view,lead,cat.eye);
                    Debug.Log($"[SkullProof] width={width:F3}m material={material.name} texturedLit={textured} tealEyes12m={eyes}/2");
                    if (eyes != 2) Debug.Log($"[SkullProof] advisory tealEyes12m={eyes}/2");
                    if (!textured || Mathf.Abs(width-SorcererProps.SkullWidth)>.01f)
                        captureFailed("Charnel Skull at 12 m", new InvalidOperationException("See [SkullProof] and the close frame"));
                }
                int GlyphWitnesses()
                {
                    float radius = Reach(row.skill);
                    int inside = Enemy.All.Count(e => Valid(e) && Horizontal(e.Pos - patch.transform.position).sqrMagnitude <= radius * radius);
                    if (inside < Battle.SorcProofMinimum) captureFailed("Glyph crowd", new InvalidOperationException($"Only {inside} living foes inside the glyph"));
                    return inside;
                }

                SorcererFx.Played += Observe;
                try
                {
                    if (!CastSpell(row.skill)) throw new InvalidOperationException("Cast rejected: " + id);
                    float until = Time.time + 5;
                    if (looks && id=="glacierheart")
                    {
                        yield return GlacierFrame(until);
                        yield break;
                    }
                    if (looks && id=="redtide")
                    {
                        while(born<0 && Time.time<until) yield return end;
                        if(born<0) throw new InvalidOperationException("Red Tide never released");
                        for(int frame=0;frame<=30;frame++)
                        {
                            if(frame%2==0)
                                TideFrame(Path.Combine(folder,$"redtide_motion_{frame/2:00}.png"),12);
                            string moment=frame==0?"push":frame==9?"150ms":frame==30?"500ms":null;
                            if(moment!=null) Pair("redtide_"+moment,Origin,1.3f);
                            if(frame==9)
                            {
                                TideFrame(Path.Combine(folder,stem+".png"),22);
                                TideFrame(Path.Combine(folder,stem+"_close.png"),12);
                                Debug.Log($"[TideCamera] close=12m motion=12m fov={tideFov:F1} age={Time.time-born:F3}s");
                                writtenSkills.Add(Path.Combine(folder,stem+".png"));
                            }
                            if(frame<30) yield return end;
                        }
                        var lines=new List<string>{"serial\tkind\tstart_radius_m\ttravel_m\tend_radius_m\texpected_m"};
                        bool pass=tideComposition;
                        foreach(var witness in beforeTide)
                        {
                            var e=witness.Key;
                            if (!e || !e.Alive) { pass=false; continue; }
                            float start=Horizontal(witness.Value-tideCenter).magnitude;
                            float travel=Horizontal(e.Pos-witness.Value).magnitude, finish=Horizontal(e.Pos-tideCenter).magnitude;
                            float wanted=Mathf.Clamp(Reach(row.skill)+2.5f-start,2.5f,5.5f)*(e.Immovable?0:e.Unflinching?.35f:1);
                            var line=FormattableString.Invariant($"{e.serial}\t{e.kind.id}\t{start:F3}\t{travel:F3}\t{finish:F3}\t{wanted:F3}");
                            lines.Add(line); Debug.Log("[TideProof] "+line);
                            pass &= Mathf.Abs(travel-wanted)<(e.Immovable?.005f:.12f) && (e.Unflinching || finish>=6.5f);
                        }
                        File.WriteAllLines(Path.Combine(folder,"redtide_distances.tsv"),lines);
                        if(!pass || Enemy.ImmovablePushed!=0) captureFailed("Red Tide proof", new InvalidOperationException("See witness counts and redtide_distances.tsv"));
                        yield break;
                    }
                    bool flight = id is "bolt" or "shards";
                    do
                    {
                        yield return end;
                        if (flight && looks)
                        {
                            lead = parts.FirstOrDefault(go => go && (go.transform.position - launch).sqrMagnitude >= travelForFrame * travelForFrame &&
                                (id != "bolt" || HasCaptureLayers(id,go)));
                            if (lead) break;
                            continue;
                        }
                        if (looks && id == "charnelskull" && (!lead || lead.transform.position.y < launch.y + .9f ||
                            Horizontal(lead.transform.position-launch).sqrMagnitude<2.25f)) continue;
                        if (born >= 0 && Time.time >= born + age &&
                            (!looks || HasCaptureLayers(id,lead))) break;
                    } while (Time.time < until);
                    if (before == row.casts) throw new InvalidOperationException("No release: " + id);
                    if (!looks) yield break;
                    if (!lead || born < 0 || !HasCaptureLayers(id,lead))
                        throw new InvalidOperationException("No live " + layer + " with its pictured layers at capture time");
                    if (id == "glyph" && (!patch || !armedWritten))
                        throw new InvalidOperationException("Main layer expired before " + layer);
                    var points = parts.Where(go => go).Select(go => go.transform.position).ToList();
                    Vector3 at = lead.transform.position;
                    if (id == "bloodstones")
                    {
                        float radius = Reach(row.skill);
                        int expected = 3 + Up(row.skill,SkillTracks.Count);
                        if (points.Count != expected || parts.Any(go => !go ||
                            !go.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled && r.name == "Orbit blood crystal") ||
                            Mathf.Abs(Horizontal(go.transform.position-Origin).magnitude-radius) > .05f))
                            throw new InvalidOperationException("Bloodstone orbit is missing a crystal at its damage radius");
                        Debug.Log($"[BloodstonesProof] crystals={points.Count} radius={radius:F2}m");
                        points = new List<Vector3>{Origin+Vector3.up};
                    }
                    if (id == "glyph")
                    {
                        GlyphWitnesses();
                        Pair("glyph_"+concept+"_sprung",patch.transform.position,Reach(row.skill));
                        points.Add(patch.transform.position);
                    }
                    if(id is "charnelskull" or "bloodray")
                    {
                        Vector3 focus=id=="bloodray" ? at+lead.transform.forward*5 : at;
                        int count=id=="bloodray" ? Enemy.All.Count(e=>{
                            if(!Valid(e)) return false;
                            var delta=Horizontal(e.Pos-at); float along=Vector3.Dot(delta,lead.transform.forward);
                            return along>=0 && along<=10 && (delta-lead.transform.forward*along).magnitude<=Reach(row.skill)*.5f+e.Radius;
                        }) : CountAt(focus,5);
                        Debug.Log($"[SorcCrowd] {id} living={count}");
                        if(count<Battle.SorcProofMinimum) captureFailed(id+" crowd", new InvalidOperationException("Only "+count+" living"));
                    }
                    if (id == "bolt")
                    {
                        points.Add(launch);
                    }
                    if (id == "bloodray")
                    {
                        var ribbon = lead.GetComponent<LineRenderer>();
                        var flare = lead.GetComponentsInChildren<ParticleSystem>().First(ps => ps.name=="ChargingParticles");
                        bool solid = lead.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled);
                        var material = ribbon.sharedMaterial;
                        var bodyMask = material.mainTexture;
                        var coreMask = material.GetTexture("_RayCoreTex");
                        Debug.Log($"[BloodRayProof] mid-hold width={ribbon.startWidth:F2}m body={bodyMask?.name} core={coreMask?.name} flare={flare.particleCount} solid={solid}");
                        if (solid || !ribbon.enabled || !bodyMask || !coreMask || bodyMask != SorcererCatalogue.Current.rayBody ||
                            coreMask != SorcererCatalogue.Current.rayCore || flare.particleCount==0 ||
                            Mathf.Abs(ribbon.startWidth-RayRibbonWidth) > .01f || Mathf.Abs(ribbon.endWidth-RayRibbonWidth) > .01f)
                            captureFailed("Blood Ray mid-hold", new InvalidOperationException("See [BloodRayProof] and the paired frames"));
                        points.Add(ribbon.transform.TransformPoint(ribbon.GetPosition(1)));
                    }
                    if (id == "spikes")
                    {
                        foreach (var spikeRow in parts.Where(go => go))
                        {
                            var teeth = spikeRow.GetComponentsInChildren<MeshFilter>()
                                .Where(filter => filter.sharedMesh == SorcererCatalogue.Current.spike).ToArray();
                            if (teeth.Length != 7) throw new InvalidOperationException($"Expected seven raised tusks, saw {teeth.Length}");
                            foreach (var tooth in teeth)
                                points.Add(tooth.transform.TransformPoint(tooth.sharedMesh.bounds.max));
                        }
                    }
                    if (id == "witchfall") points.Add(at + Vector3.up * 12);
                    float border = id == "hoarfrost" ? 1.1f : id == "glyph" ? Reach(row.skill) : 1f;
                    if (id=="glyph" && !pair) yield break;
                    string path = Path.Combine(folder, stem + ".png");
                    void CheckRay(Camera view, int distance)
                    {
                        if (!capture.MeasureBloodRay(view, lead.GetComponent<LineRenderer>(), distance))
                            Debug.Log($"[BloodRayProof] advisory at {distance} m; see the width and colour measurements");
                    }
                    WriteSkillFrame(capture, camera, path, points, border, 22,
                        afterWrite: id=="bloodray" ? view => CheckRay(view,22) : null);
                    if (pair)
                    {
                        string closePath=Path.Combine(folder,stem+"_close.png");
                        if (id=="witchfall")
                        {
                            // Frame the point of contact at the same 12 m as the other close
                            // shots. The distant tip of the column must not widen this lens.
                            var previous=camera.transform.position;
                            var focus=at+Vector3.up*1.35f;
                            try
                            {
                                camera.transform.position=focus-camera.transform.forward*12f;
                                capture.Write(camera,closePath);
                                Debug.Log($"[WitchfallProof] range={Vector3.Distance(camera.transform.position,focus):F2}m fov={camera.fieldOfView:F1} age={Time.time-born:F3}s");
                            }
                            finally { camera.transform.position=previous; }
                        }
                        else WriteSkillFrame(capture,camera,closePath,points,border,12,
                            includeHero:id!="charnelskull",
                            afterWrite:id=="bloodray" ? view=>CheckRay(view,12) : id=="charnelskull" ? CheckSkull : null);
                        writtenSkills.Add(path);
                    }
                    if (id == "charnelskull")
                    {
                        while (!bounce && lead && Time.time < until) yield return end;
                        if (!bounce || !lead) throw new InvalidOperationException("No live skull at the first bounce");
                        WriteSkillFrame(capture, camera, Path.Combine(folder, "charnelskull_bounce.png"),
                            new List<Vector3> { lead.transform.position, bounce.transform.position }, .7f, 12, includeHero: true);
                    }
                    if (id == "witchmark")
                    {
                        while (!brand && Time.time < until) yield return end;
                        if (!brand || !brand.GetComponentInParent<Enemy>())
                            throw new InvalidOperationException("Witchmark did not attach its curse mark to the victim");
                        yield return end;
                        Pair("witchmark_curse",brand.transform.position,.6f);
                    }
                    if (id == "bloodstones")
                    {
                        yield return new WaitForSeconds(.25f);
                        WriteSkillFrame(capture,camera,Path.Combine(folder,"bloodstones_orbit_12m.png"),
                            new List<Vector3>{Origin+Vector3.up},1,12);
                    }
                }
                finally { SorcererFx.Played -= Observe; }
            }
            if (looks) PlaceProofHero(startingPosition);
            Attempt("current_casts.tsv", () => File.WriteAllLines(Path.Combine(folder, "current_casts.tsv"),
                new[] { "skill\tclip\trelease_source_s\tpose_at_release_s" }.Concat(castAudit)));
            if (failures != 0)
            {
                var error = new InvalidOperationException(failures + " incomplete Sorcerer effects");
                if (!looks) throw error;
                captureFailed("spell checks", error);
            }
            if (!looks) yield break;

            for (int n = 0; n < 3; n++)
                yield return Step($"bolt_{n}_runes.png", BoltRunes(n));
            yield return Step("bolt_mastery_impact.png", BoltImpact());
            foreach (var domain in new[] { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone })
                yield return Step("bolt_crowd_" + domain + ".png", BoltColourProof(capture, camera, folder, domain));

            foreach (bool grey in new[] { true, false })
            {
                string name = grey ? "peaks_greyscale.png" : "peaks_with_knight_references.png";
                Attempt(name, () => WriteComparisonSheet(writtenSkills, grey, Path.Combine(folder, name)));
            }

            Attempt("clear proof crowd", battle.ClearSandboxFoes);
            yield return Step("clear fallen crowd", WaitForFallen());
            var foreground = new List<Renderer>();
            try
            {
                Attempt("staff camera", () =>
                {
                    close = new GameObject("Staff proof camera").AddComponent<Camera>();
                    close.CopyFrom(camera); close.enabled = false;
                    close.transform.position = Origin + Caster.transform.rotation * new Vector3(1.7f, 1.65f, 3.8f);
                    close.transform.LookAt(Origin + Vector3.up); close.fieldOfView = 35;
                });
                yield return Step("staff survey", StaffSurvey());
                yield return Step("cast clips", ClipPoses());
                Attempt("reset staff pose", () => Caster.body.anim.Stop(.15f));
                yield return new WaitForSeconds(.25f);
                Attempt("clear portrait foreground", () => HideLookForeground(close, foreground));
                for (int look = 0; look < 4; look++)
                    yield return Step($"look_{look + 1}", Look(look));
            }
            finally
            {
                foreach (var renderer in foreground) if (renderer) renderer.forceRenderingOff = false;
                if (close) Destroy(close.gameObject);
            }
            yield return Step("runes_1920x1080.png", Runes());
            yield return Step("hero_pick_1920x1080.png", HeroPick(1920, 1080));
            yield return Step("hero_pick_1280x720.png", HeroPick(1280, 720));

            IEnumerator BoltRunes(int n)
            {
                SetSocket(0, n == 0 ? null : RuneBook.Find("frost:grand"), false);
                SetSocket(1, n == 2 ? RuneBook.Find("hex:greater") : null);
                yield return Populate("bolt");
                yield return CastAndFrame(0, $"bolt_{n}_runes", false);
                yield return new WaitForSeconds(.75f);
            }

            IEnumerator BoltImpact()
            {
                GameObject hit = null, burst = null;
                void Observe(string key, GameObject go)
                {
                    if (key == "bolt.hit") hit = go;
                    if (key == "bolt.burst") burst = go;
                }
                SorcererFx.Played += Observe;
                try
                {
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        yield return Populate("bolt");
                        if (!CastSpell(Battle.Build.attack)) throw new InvalidOperationException("Bolt mastery cast rejected");
                        float until = Time.time + 1.4f;
                        while (!burst && Time.time < until) yield return end;
                        if (!burst) continue;
                        yield return new WaitForSeconds(.05f);
                        yield return end;
                        if (!hit || !burst) throw new InvalidOperationException("Bolt impact expired");
                        WriteSkillFrame(capture, camera, Path.Combine(folder, "bolt_mastery_impact.png"),
                            new List<Vector3> { hit.transform.position, burst.transform.position }, 1.2f, 12);
                        yield return new WaitForSeconds(.3f);
                        yield break;
                    }
                    throw new InvalidOperationException("No Bursting Bolt impact in three casts");
                }
                finally { SorcererFx.Played -= Observe; }
            }

            IEnumerator StaffSurvey()
            {
                SetSocket(0, null, false); SetSocket(1, null, false);
                var survey = SorcererCatalogue.Current.staffSurvey;
                for (int n = 0; n < survey.Length; n++)
                {
                    string stem = $"gate_staff_{n + 1:00}";
                    yield return Step(stem, Pose(stem, () => Caster.body.DressSorcerer(0, null, null, survey[n])));
                }
            }

            IEnumerator ClipPoses()
            {
                ShowSorcLook(0);
                foreach (var key in castKeys.Where(k => k != null && k.StartsWith("s_c_", StringComparison.Ordinal)))
                    yield return Step(key, Pose(key, () =>
                    {
                        var take = Library.Clip(key);
                        Caster.body.anim.Play(take.clip, 0, 0, take.hit, true);
                        Caster.body.anim.SetSplit(1, true);
                    }));
            }

            IEnumerator Pose(string stem, Action prepare)
            {
                prepare();
                yield return end;
                Frame(camera, stem + "_battle.png");
                WriteSkillFrame(capture, camera, Path.Combine(folder, stem + "_close.png"),
                    new List<Vector3> { Caster.body.StaffTip, Caster.body.StaffFoot }, .45f, 12, includeHero: true);
            }

            IEnumerator Look(int look)
            {
                SetSocket(0, null, false); SetSocket(1, null, false); ShowSorcLook(look);
                yield return end;
                Frame(camera, $"look_{look + 1}_battle.png");
                Frame(close, $"look_{look + 1}.png");
                for (int h = -1; h < RuneBook.Catalog.Count; h++)
                {
                    string name = $"look_{look + 1}_head_{h + 1:00}.png";
                    yield return Step(name, HeadSheet(h, name));
                }
            }

            IEnumerator HeadSheet(int head, string name)
            {
                SetSocket(0, head < 0 ? null : RuneBook.Catalog[head], false);
                using var sheet = new StaffSheet();
                for (int shaft = -1; shaft < RuneBook.Catalog.Count; shaft++)
                {
                    SetSocket(1, shaft < 0 ? null : RuneBook.Catalog[shaft], false);
                    RefreshStaff();
                    yield return end;
                    sheet.Add(close, shaft + 1);
                }
                sheet.Write(Path.Combine(folder, name));
            }

            IEnumerator Runes()
            {
                yield return SorcResolution(1920, 1080);
                try
                {
                    if (!OpenSandboxRunes()) throw new InvalidOperationException("Could not open Sorcerer RUNES.");
                    yield return end; yield return end;
                    CameraCapture.WriteOverlay(Path.Combine(folder, "runes_1920x1080.png"));
                }
                finally { CloseSandboxRunes(); }
            }

            IEnumerator HeroPick(int width, int height)
            {
                yield return SorcResolution(width, height);
                try
                {
                    OpenHeroPicker();
                    yield return end; yield return end;
                    picker.VerifyTextFit();
                    CameraCapture.WriteOverlay(Path.Combine(folder, $"hero_pick_{width}x{height}.png"));
                }
                finally { CloseHeroPicker(); }
            }

            IEnumerator Populate(string id)
            {
                bool lane = id is "bolt" or "lance" or "shards" or "glacierheart" or "witchmark" or "charnelskull" or "bloodray" or "glyph";
                var bearing = camera ? Horizontal(camera.transform.right + camera.transform.forward * .45f).normalized : Forward;
                if (looks && id is ("glyph" or "glacierheart" or "bloodray" or "redtide" or "charnelskull"))
                {
                    battle.ClearSandboxFoes();
                    yield return WaitForFallen();
                    if(id=="glyph") battle.SpawnGlyphCrowd(Origin + bearing*6,Reach(byId[id].skill));
                    else battle.SpawnSpellCrowd(id,Origin,bearing,Reach(byId[id].skill));
                }
                else if (looks && id == "bloodstones")
                    battle.RespawnSorcererWitnesses(bearing,20,Reach(byId[id].skill));
                else battle.RespawnSorcererWitnesses(lane ? bearing : (Vector3?)null,20);
                var foes = Enemy.All.Where(e => e && e.Alive).ToArray();
                foreach (var e in foes) { e.held = true; e.hp = e.maxHp = Mathf.Max(500, e.maxHp); }
                if (looks && id is ("glyph" or "charnelskull")) yield return WaitForFallen();
                float until = Time.time + 4f;
                do { yield return null; }
                while (Time.time < until && foes.Any(e => e && e.Alive && e.state == Enemy.State.Rising));
                if (!Enemy.All.Any(Valid) && looks)
                    captureFailed(id+" crowd", new InvalidOperationException("The proof crowd has no targetable foe"));
            }
        }

        internal static void PlaceProofHero(Vector3 position)
        {
            var hero = Hero.I;
            var controller = hero.GetComponent<CharacterController>();
            bool enabled = controller && controller.enabled;
            if (enabled) controller.enabled = false;
            hero.transform.position = position;
            if (enabled) controller.enabled = true;
            Physics.SyncTransforms();
        }

        static bool HasCaptureLayers(string id, GameObject go)
        {
            if (!go) return false;
            if (id is not ("bolt" or "lance" or "hoarfrost" or "witchmark" or "witchfall")) return true;
            var systems = go.GetComponentsInChildren<ParticleSystem>();
            bool Live(string name) => systems.Any(ps => ps.name == name && ps.particleCount > 0 &&
                ps.TryGetComponent<ParticleSystemRenderer>(out var r) && r.enabled && !r.forceRenderingOff);
            return id switch
            {
                "bolt" => Live("core") && go.transform.Find("Violet bolt") && HasBoltStrands(go),
                "lance" => Live("spear") && Live("chips") && Live("ImpactSparks") &&
                    go.GetComponentsInChildren<TrailRenderer>().Any(trail => trail.enabled && trail.positionCount >= 2),
                "hoarfrost" => Live("crust"),
                "witchmark" => go.GetComponent<ParticleSystem>().particleCount == 2 && Live("ImpactGlow") &&
                    Live("FX_Magic_Missile_01") && systems.Count(ps => ps.name == "FX_ShardIce_Debris_End_01" &&
                    ps.particleCount > 0 && ps.GetComponent<ParticleSystemRenderer>().enabled) == 3,
                _ => go.TryGetComponent<ParticleSystem>(out var strike) && strike.particleCount>0 &&
                    go.GetComponent<ParticleSystemRenderer>().enabled
            };
        }

        static bool HasBoltStrands(GameObject bolt) => bolt.GetComponentsInChildren<TrailRenderer>()
            .Count(t => t.enabled && t.positionCount >= 2 && (t.name == "ProjGlowTrail" || t.name == "ProjTrail2")) == 2;

        static IEnumerator WaitForFallen()
        {
            float until = Time.time + 12;
            while (Enemy.All.Any(e => e && !e.Alive))
            {
                if (Time.time >= until) throw new InvalidOperationException("Fallen crowd still on the field");
                yield return null;
            }
        }

        void HideLookForeground(Camera view, List<Renderer> hidden)
        {
            // Only the near section of the portrait frustum can block the outfit.
            float far = view.farClipPlane;
            view.farClipPlane = view.WorldToViewportPoint(Origin + Vector3.up).z - .35f;
            var planes = GeometryUtility.CalculateFrustumPlanes(view);
            view.farClipPlane = far;
            foreach (var r in FindObjectsByType<Renderer>())
            {
                if (!r.enabled || r.forceRenderingOff || r.transform.IsChildOf(Caster.transform) ||
                    r.bounds.max.y < Origin.y + .15f || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                hidden.Add(r);
                r.forceRenderingOff = true;
            }
        }

        static void WriteSkillFrame(CameraCapture capture, Camera camera, string path, List<Vector3> points, float border, float distance, bool includeHero = false, Action<Camera> afterWrite = null)
        {
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) bounds.Encapsulate(point);
            Vector3 center = bounds.center;
            if (includeHero)
            {
                var feet = Hero.I.transform.position;
                center = (center + feet + Vector3.up) * .5f;
                points = new List<Vector3>(points) { feet, feet + Vector3.up * 2 };
            }
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            float fov = camera.fieldOfView;
            try
            {
                camera.transform.position = center - camera.transform.forward * distance;
                float slope = Mathf.Tan(fov * Mathf.Deg2Rad * .5f);
                foreach (var point in points)
                {
                    var local = camera.transform.InverseTransformPoint(point);
                    slope = Mathf.Max(slope, 1.08f * Mathf.Max(Mathf.Abs(local.y) + border,
                        (Mathf.Abs(local.x) + border) / camera.aspect) / Mathf.Max(.1f, local.z - border));
                }
                camera.fieldOfView = 2 * Mathf.Atan(slope) * Mathf.Rad2Deg;
                capture.Write(camera, path);
                afterWrite?.Invoke(camera);
            }
            finally { camera.fieldOfView = fov; camera.transform.SetPositionAndRotation(position, rotation); }
        }

        IEnumerator BoltColourProof(CameraCapture capture, Camera camera, string folder, Domain domain)
        {
            var bearing = Horizontal(camera.transform.right + camera.transform.forward * .45f).normalized;
            battle.RespawnSorcererWitnesses(bearing);
            var (elite, enraged) = battle.SpawnColourWitnesses(bearing);
            var rune = RuneBook.Find(domain.ToString().ToLowerInvariant() + ":grand");
            SetSocket(0, rune, false); SetSocket(1, null);
            yield return new WaitForSeconds(.8f);
            var p = Head;
            var skill = Battle.Build.attack;
            var left = Horizontal(elite.Pos - p).normalized;
            var right = Horizontal(enraged.Pos - p).normalized;
            float sweep = Vector3.SignedAngle(left, right, Vector3.up);
            var points = new List<Vector3> { p, elite.Pos + Vector3.up, enraged.Pos + Vector3.up };
            float travel = Mathf.Max(Horizontal(elite.Pos-p).magnitude, Horizontal(enraged.Pos-p).magnitude);
            for (int i = 0; i < 20; i++)
            {
                float angle = sweep * i / 19f + Mathf.Sign(sweep) * Mathf.Lerp(-12, 12, i / 19f);
                Vector3 aim = Yaw(left, angle);
                points.Add(p + aim * travel);
                StartCoroutine(Projectile(skill, p, aim, 8, false, false, .01f, rune));
            }
            yield return new WaitForSeconds(Mathf.Clamp(travel / 22, .18f, .5f));
            yield return new WaitForEndOfFrame();
            WriteSkillFrame(capture, camera, Path.Combine(folder, "bolt_crowd_" + domain + ".png"), points, 1.25f, 22);
        }

        static void WriteComparisonSheet(List<string> skills, bool grey, string path)
        {
            if (skills.Count != SpellIds.Length) throw new IOException("Missing skill captures from this run.");
            var files = new List<string>(skills);
            if (!grey)
            {
                string reference = Path.Combine(ProjectFolder, "docs", "fx_preview");
                var knight = new[] { "cleave", "rimesweep", "shatterblow", "markingthrust", "headsmansleap", "rendingflurry", "bonebreaker", "gravequake", "harvest" };
                if (!knight.All(id => File.Exists(Path.Combine(reference, "current_" + id + ".png"))))
                    reference = Path.Combine(ProjectFolder, "Temp", "saves_sorc", "KnightReferences", "fxtest");
                files.AddRange(knight.Select(id => Path.Combine(reference, "current_" + id + ".png")));
            }
            int columns = grey ? 4 : 6, rows = 4;
            int w = 1920 / columns, h = 1080 / rows;
            var sheet = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var tile = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var source = new Texture2D(2, 2);
            try
            {
                for (int i = 0; i < files.Count; i++)
                {
                    if (!source.LoadImage(File.ReadAllBytes(files[i]))) throw new IOException(files[i]);
                    Graphics.Blit(source, tile);
                    RenderTexture.active = tile;
                    sheet.ReadPixels(new Rect(0, 0, w, h), i % columns * w, (rows - 1 - i / columns) * h, false);
                }
                if (grey)
                {
                    var pixels = sheet.GetPixels32();
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        var c = pixels[i]; byte value = (byte)((213 * c.r + 715 * c.g + 72 * c.b) / 1000);
                        pixels[i] = new Color32(value, value, value, 255);
                    }
                    sheet.SetPixels32(pixels);
                }
                File.WriteAllBytes(path, sheet.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(tile); Destroy(source); Destroy(sheet); }
        }

        static IEnumerator SorcResolution(int width, int height)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            var end = new WaitForEndOfFrame();
            double limit = Time.realtimeSinceStartupAsDouble + 12;
            do
            {
                yield return end;
                if (Time.realtimeSinceStartupAsDouble > limit) throw new IOException($"Could not set {width}x{height}");
            } while (Screen.width != width || Screen.height != height);
            yield return end;
        }

        sealed class StaffSheet : IDisposable
        {
            const int Width = 384, Height = 360;
            readonly RenderTexture tile = new(Width, Height, 24, RenderTextureFormat.ARGB32);
            readonly Texture2D sheet = new(1920, 1080, TextureFormat.RGB24, false);
            internal void Add(Camera camera, int i)
            {
                var old = camera.targetTexture;
                var active = RenderTexture.active;
                try
                {
                    camera.targetTexture = tile;
                    CameraCapture.RenderTo(camera, tile);
                    RenderTexture.active = tile;
                    sheet.ReadPixels(new Rect(0, 0, Width, Height), i % 5 * Width, (2 - i / 5) * Height, false);
                }
                finally { camera.targetTexture = old; RenderTexture.active = active; }
            }
            internal void Write(string path) => File.WriteAllBytes(path, sheet.EncodeToPNG());
            public void Dispose() { tile.Release(); Destroy(tile); Destroy(sheet); }
        }
    }
    public partial class Battle
    {
        internal const int SorcProofMinimum = 24;

        internal void SpawnGlyphCrowd(Vector3 wanted, float radius)
        {
            // Search nearby walkable ground for a disc that can hold the proof formation; keep the best attempt.
            List<Vector3> best = null;
            var hero = Hero.I.transform.position;
            var bearing = Flat(wanted-hero);
            for (int attempt = 0; attempt < 25; attempt++)
            {
                float distance = attempt==0 ? bearing.magnitude : 4 + attempt%5;
                Vector3 center = hero + Quaternion.Euler(0, attempt*47, 0)*bearing.normalized*distance;
                // DensestCluster targets the mean of a 3 m cell. Centre the formation on one.
                center.x = (Mathf.Floor(center.x / 3f) + .5f) * 3f;
                center.z = (Mathf.Floor(center.z / 3f) + .5f) * 3f;
                var spots = new List<Vector3>();
                // Three hexagonal rings give 37 distinct places with clearance between skeletons.
                float spacing = radius * .31f;
                for (int r = -3; r <= 3; r++)
                for (int q = Mathf.Max(-3, -r - 3); q <= Mathf.Min(3, -r + 3); q++)
                {
                    var offset = new Vector3(q + .5f * r, 0, .8660254f * r) * spacing;
                    var desired = center + offset;
                    if (SandboxSpot(desired, out var spot) && Flat(spot - desired).sqrMagnitude < .36f)
                        spots.Add(spot);
                }
                if (best == null || spots.Count > best.Count) best = spots;
                if (spots.Count >= 34) break;
            }
            if (best != null)
                foreach (var pos in best) SpawnProofFoe(kHorde, pos);
        }

        void SpawnProofFoe(EnemyKind kind, Vector3 pos)
        {
            var foe = horde.Spawn(kind, pos, Look(pos), false, HpMul(), DmgMul());
            if (!foe) return;
            foe.held = foe.sorcProofStation = true;
            foe.hp = foe.maxHp = Mathf.Max(500, foe.maxHp);
        }

        internal int RespawnSorcererWitnesses(Vector3? proofLane = null, int limit = 20, float orbitRadius = 0)
        {
            ClearSandboxFoes();
            var hero = Hero.I.transform;
            int count = 0;
            for (int i = 0; i < 80 && count < limit; i++)
            {
                // A forward group for the leap and a close ring for strikes.
                float angle = i < 6 ? -20f + i * 8f : (i - 6) * 137.5f;
                float distance = i < 6 ? 6f + i % 2 : 2f + (i % 5) * .65f;
                var offset = Quaternion.Euler(0, angle, 0) * hero.forward * distance;
                if (proofLane.HasValue)
                {
                    // Hold an open runway for flight captures and a packed group for impacts.
                    var direction = proofLane.Value;
                    offset = direction * (6.6f + (i / 5 % 4) * .95f) +
                        Vector3.Cross(Vector3.up, direction) * (i % 5 - 2) * 1.05f;
                    // One contact on the orbit, with the remaining bodies behind it.
                    if (i == 0 && orbitRadius > 0) offset = direction * orbitRadius;
                }
                if (SandboxSpot(hero.position + offset, out var p) &&
                    horde.Spawn(kHorde, p, Look(p), false, HpMul(), DmgMul())) count++;
            }
            return count;
        }

        internal void SpawnSpellCrowd(string id,Vector3 origin,Vector3 bearing,float reach)
        {
            bool tide = id=="redtide";
            var best = new List<(EnemyKind kind, Vector3 at)>();
            Vector3 bestCenter = origin;
            int bestScore = -1;
            for (int attempt=0; attempt<120; attempt++)
            {
                var probe = origin;
                if (attempt>=8)
                    probe += Quaternion.Euler(0,attempt*137.5f,0)*bearing*(2+attempt*.24f);
                if (!ProofSpot(probe, out var center)) continue;
                var forward = Quaternion.Euler(0,attempt*45,0)*bearing;
                if (id=="glacierheart")
                {
                    float yaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
                    forward=Quaternion.Euler(0,45*Mathf.Floor(yaw/45)+22.5f,0)*Vector3.forward;
                }
                var side = Vector3.Cross(Vector3.up,forward);
                var spots = new List<(EnemyKind kind, Vector3 at)>();
                if (tide)
                {
                    // Reserve real, reachable positions for both ranks before filling the horde.
                    foreach (var kind in new[]{ kCaptain, EnemyKind.Lord })
                        for (int n=0;n<48;n++)
                        {
                            var dir=Quaternion.Euler(0, (kind==kCaptain?0:85)+n*137.5f,0)*forward;
                            if (Add(kind,center+dir*(reach*(.52f+.12f*(n%3))))) break;
                        }
                }
                for (int i=0;i<(tide ? 192 : 48);i++)
                {
                    Vector3 at;
                    if (tide)
                    {
                        var dir=Quaternion.Euler(0,i*137.5f,0)*forward;
                        at=center+dir*Mathf.Lerp(1.25f,reach-.35f,Mathf.Sqrt((i%37)/36f));
                    }
                    else if (id=="bloodray")
                    {
                        // The nearest body establishes aim. Keep the remaining ranks on that line.
                        at=center+forward*(i==0?2.45f:3.1f+(i-1)/3*.34f)+side*(i==0?0:((i-1)%3-1)*.34f);
                    }
                    else
                    {
                        // Flank the flight line so the camera can see the boulder between skeletons.
                        float lateral = (i%2==0?-1:1)*(.99f+(i/2%3)*.42f);
                        if (id=="glacierheart") lateral += Mathf.Sign(lateral)*.6f;
                        at=center+forward*(3.9f+(i/6)*.46f)+side*lateral;
                    }
                    if (id=="glacierheart" && CameraRig.I && CameraRig.I.cam)
                    {
                        var view=CameraRig.I.cam.transform;
                        var offset=at-(center+forward*4.65f);
                        if (Vector3.Dot(offset,view.forward)<.35f && Mathf.Abs(Vector3.Dot(offset,view.right))<1.1f)
                            continue;
                    }
                    Add(kHorde,at);
                }
                int ranks=spots.Count(slot=>slot.kind!=kHorde);
                int hordeCount=spots.Count-ranks;
                if (id=="bloodray" && spots.Count>0)
                {
                    // The real cast turns towards its nearest living foe. A blocked front
                    // slot can change that bearing, even when most of the layout fits.
                    var nearest=spots.OrderBy(slot=>Flat(slot.at-center).sqrMagnitude).First();
                    var aim=Flat(nearest.at-center).normalized;
                    hordeCount=spots.Count(slot=>{
                        var delta=Flat(slot.at-center);
                        float along=Vector3.Dot(delta,aim);
                        return along>=1 && along<=10 && (delta-aim*along).magnitude<=reach*.5f+slot.kind.radius-.15f;
                    });
                }
                // Prefer a complete witness set, then preserve both ranks in a partial formation.
                int score=(hordeCount>=SorcProofMinimum && (!tide || ranks==2)?200:0) + ranks*49 + hordeCount;
                if (score>bestScore) { bestScore=score; best=spots; bestCenter=center; }
                if (hordeCount>=36 && (!tide || ranks==2)) break;

                bool Add(EnemyKind kind,Vector3 wanted)
                {
                    if (!ProofSpot(wanted,out var pos)) return false;
                    foreach (var other in spots)
                    {
                        float gap=tide ? (kind.radius+other.kind.radius)*.86f : .22f;
                        if (Flat(other.at-pos).sqrMagnitude<gap*gap) return false;
                    }
                    if (tide && kind!=EnemyKind.Lord)
                    {
                        var delta=Flat(pos-center);
                        float travel=Mathf.Clamp(reach+2.5f-delta.magnitude,2.5f,5.5f)*(kind==kCaptain?.35f:1);
                        for (int step=1;step<=Mathf.CeilToInt(travel/.12f);step++)
                            if (!ProofSpot(pos+delta.normalized*Mathf.Min(travel,step*.12f),out _)) return false;
                    }
                    spots.Add((kind,pos));
                    return true;
                }
            }
            SandboxArena.PlaceProofHero(bestCenter);
            foreach (var slot in best) SpawnProofFoe(slot.kind,slot.at);
            Debug.Log($"[SorcCrowd] staged {id} witnesses={best.Count} center={bestCenter}");

            bool ProofSpot(Vector3 desired,out Vector3 spot)
            {
                spot=desired;
                return nav!=null && nav.IsWalk(desired) && nav.Snap(desired,.2f,out spot) &&
                    nav.Reached(spot) && nav.IsWalk(spot + Vector3.right * .45f) && nav.IsWalk(spot - Vector3.right * .45f) &&
                    nav.IsWalk(spot + Vector3.forward * .45f) && nav.IsWalk(spot - Vector3.forward * .45f);
            }
        }

        internal (Enemy elite, Enemy enraged) SpawnColourWitnesses(Vector3 bearing)
        {
            var hero = Hero.I.transform;
            Enemy elite = null, enraged = null;
            for (int i = 0; i < 2; i++)
            {
                var wanted = hero.position + bearing * (5 + i * 1.2f) + Vector3.Cross(Vector3.up, bearing) * (i == 0 ? -1.1f : 1.1f);
                var kind = i == 0 ? kElite : kHorde;
                if (!FindWitnessSpot(wanted, kind.radius, out var pos))
                    throw new InvalidOperationException("No clear ground near the " + (i == 0 ? "elite" : "enraged") + " witness position");
                var foe = horde.Spawn(kind, pos, Look(pos), false, HpMul(), DmgMul());
                if (!foe) throw new InvalidOperationException("Could not spawn colour witness");
                foe.held = true;
                if (i == 0) elite = foe;
                else { enraged = foe; foe.enraged = true; Gravemarch.FX.GMFxPursuit.Enrage(foe); }
            }
            return (elite, enraged);
        }

        bool FindWitnessSpot(Vector3 wanted, float radius, out Vector3 pos)
        {
            for (int ring = 0; ring <= 5; ring++)
            {
                int samples = Mathf.Max(1, 8 * ring);
                for (int i = 0; i < samples; i++)
                {
                    var offset = Quaternion.Euler(0, i * 360f / samples, 0) * Vector3.forward * ring;
                    if (!SandboxSpot(wanted + offset, out pos)) continue;
                    bool occupied = false;
                    foreach (var foe in Enemy.All)
                    {
                        if (!foe || !foe.Alive) continue;
                        float clearance = radius + foe.Radius;
                        if (Flat(pos - foe.Pos).sqrMagnitude >= clearance * clearance) continue;
                        occupied = true;
                        break;
                    }
                    if (!occupied) return true;
                }
            }
            pos = default;
            return false;
        }
    }
}
#endif
