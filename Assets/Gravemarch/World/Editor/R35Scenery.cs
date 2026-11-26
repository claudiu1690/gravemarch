using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R35Scenery
    {
        const string Folder = WorldKit.GenDir + "R35Scenery/";
        const string Root = "R35_Scenery";
        const string Log = "[R35Scenery] ";
        enum Field { ColdHarrow, GallowsHeath, VesperAbbey, Blackfen, Cinderwick, Rimewatch, PaleKeep, KeepTerrace, Title_WightGate }

        // Original authored rig. Angles are pitch/yaw, colours are sRGB, fog distances are metres.
        // Field       key (hex, intensity, angle)     secondary lights (hex/intensity)     trilight sky/equator/ground   linear fog         profile
        // Cold/Title  A99BFF 1.45 40/150             3DFF8A/.42 C8527A/.24               29217B/153D56/261236         122C54 55..300     ColdHarrow
        // Heath       FFBC78 2.30 13/95              6A5AE0/.42                         384390/935D2E/34202B         A0663E 95..330     GallowsHeath
        // Vesper      FFB05A 1.35 16/118             7A58F0/.50 E06A8A/.18              3F318D/62325B/251633         40245A 50..270     Vesper
        // Fen         9FC0FF 1.40 40/150             B45CFF/.20 C8527A/.24              202C70/125543/1E2030         14304E 50..280     Blackfen
        // Cinder      FF9468 1.15 38/150             FF5A1F/.50 5A4AE0/.42              331D4B/552216/220D1A         3C1614 45..230     Cinderwick
        // Rime        A8DCFF 1.55 42/150             36E0C0/.28 D06A6A/.20              233D8D/164B60/222345         183A62 50..270     Rimewatch
        // Both keeps  B8AEFF 1.75 42/152             3DFF8A/.42 C8527A/.26              20195F/102F43/1E0E2A         122C54 60..320     KeepTerrace
        // Original profiles remain at Generated/<profile>_PostProfile.asset, including all override values.
        // Original named point lights: field, RGB, range, intensity, suffix after Light_. Title omits Blood_W/E and Wight_FarTower.
        // ColdHarrow    12C46B    22    30   Wight_GateFace
        // ColdHarrow    36E0C0    24    28   Marsh_Glow
        // ColdHarrow    3DFF8A    10    16   Wight_N5, Wight_N6
        // ColdHarrow    3DFF8A    11    20   Wight_N3, Wight_N4
        // ColdHarrow    3DFF8A    12    16   Wight_Water
        // ColdHarrow    3DFF8A    16    40   Wight_N1, Wight_N2
        // ColdHarrow    3DFF8A    18    46   Wight_GateThroat
        // ColdHarrow    3DFF8A    26    60   Wight_FarTower
        // ColdHarrow    3DFF8A   8.5    13   Wight_Grave_1, Wight_Grave_2, Wight_Grave_3, Wight_Grave_4, Wight_Grave_5, Wight_Grave_6
        // ColdHarrow    3DFF8A     9    14   Wight_Marsh
        // ColdHarrow    B45CFF    11    22   Hex_Circle
        // ColdHarrow    B45CFF    15    34   Hex_Chapel
        // ColdHarrow    B45CFF     9     9   Hex_ChapelSpill
        // ColdHarrow    D11F3A     8    12   Blood_E, Blood_W
        // ColdHarrow    FF5A1F    20    40   Torch_Campfire
        // ColdHarrow    FF8A2B    10    16   Torch_S5, Torch_S6
        // ColdHarrow    FF8A2B    11    20   Torch_S3, Torch_S4
        // ColdHarrow    FF8A2B    13    26   Torch_S1, Torch_S2
        // ColdHarrow    FF8A2B    18    34   Torch_Camp_E, Torch_Camp_W
        // ColdHarrow    FF8A2B     7     9   Torch_LychLamp
        // ColdHarrow    FF8A2B     9    15   Torch_Lych
        // GallowsHeath  3DFF8A     6     2   Grave
        // GallowsHeath  FF8A2B    12   4.5   Lantern_Gallows, Lantern_Gibbet, Lantern_Tree
        // VesperAbbey   3DFF8A     8    11   Wight_Grave
        // VesperAbbey   3DFF8A   8.5    13   Wight_Ambush
        // VesperAbbey   B45CFF    12    34   Abbey_Glass
        // VesperAbbey   B45CFF    26    24   Dusk_Glow
        // VesperAbbey   B45CFF     8     8   Abbey_Spill
        // VesperAbbey   B45CFF     9    12   Saint
        // VesperAbbey   FF8A2B    13    24   Landing_E, Landing_W
        // VesperAbbey   FF9A4A    26    24   Dusk_Glow
        // VesperAbbey   FFC24A    12    20   Abbey_Step
        // VesperAbbey   FFC24A    13    26   Wayshrine
        // VesperAbbey   FFC24A    14    34   Candles
        // VesperAbbey   FFC24A    24    80   Abbey_Door
        // VesperAbbey   FFC24A     9    10   Grave_Candle
        // VesperAbbey   FFC24A     9    12   Saint
        // VesperAbbey   FFC24A     9    14   Candle_Rack
        // Blackfen      36E0C0    24    26   Marsh_Glow
        // Blackfen      3DFF8A    10    16   Hamlet_Well
        // Blackfen      3DFF8A     8    11   Wight_Grave
        // Blackfen      3DFF8A   8.5    13   Wight_Ambush
        // Blackfen      B45CFF    12    20   Hex_Basalt
        // Blackfen      B45CFF    12    22   Hex_Circle
        // Blackfen      B45CFF    14    30   Shrine_E, Shrine_W
        // Blackfen      B45CFF    22    60   Hex_ShrineHeart
        // Blackfen      B45CFF     8    12   Effigy
        // Blackfen      D11F3A     9    16   Blood_Crystal
        // Blackfen      FF5A1F    11    16   Hamlet_Hearth
        // Blackfen      FF8A2B    13    24   Landing_E, Landing_W
        // Blackfen      FF8A2B    14    34   Lantern
        // Cinderwick    FF5A1F    14    34   Street
        // Cinderwick    FF5A1F    15    34   Market
        // Cinderwick    FF5A1F    20    46   House_Fire
        // Cinderwick    FF5A1F    24    40   Far_Fire
        // Cinderwick    FF5A1F    30    70   Stack
        // Cinderwick    FF7329     8    11   Wight_Grave
        // Cinderwick    FF7329   8.5    13   Wight_Ambush
        // Cinderwick    FF8A2B    13    24   Landing_E, Landing_W
        // Cinderwick    FF8A2B    16    40   Pyre
        // Cinderwick    FF8A2B    20    46   House_Fire
        // Cinderwick    FF8A2B    26    90   Furnace
        // Rimewatch     36C8E0    26    30   Ice_Glow
        // Rimewatch     3DFF8A    13    24   Ledge
        // Rimewatch     3DFF8A    15    34   Tower_E, Tower_W
        // Rimewatch     3DFF8A     8    11   Wight_Grave
        // Rimewatch     3DFF8A   8.5    13   Wight_Ambush
        // Rimewatch     7A6CFF    26    30   Ice_Glow
        // Rimewatch     7FD4FF    16    30   Frost_Door
        // Rimewatch     7FD4FF    34    80   Frost_Crown
        // Rimewatch     FF5A1F    10    16   Camp_Embers
        // Rimewatch     FF8A2B    13    24   Landing_E, Landing_W
        // Rimewatch     FF8A2B    15    40   Pass
        // PaleKeep      3DFF8A    18     2   Wall
        // PaleKeep      3DFF8A     7   2.8   Grave
        // PaleKeep      3DFF8A     9   2.6   Throne
        // PaleKeep      FF8A2B    10   2.3   Bowl
        // PaleKeep      FF8A2B     9   2.4   Landing_0, Landing_2, Landing_6
        // KeepTerrace   3DFF8A    18     2   Wall
        // KeepTerrace   3DFF8A     7   2.8   Grave
        // KeepTerrace   FF8A2B    10   2.3   Bowl
        // KeepTerrace   FF8A2B     9   2.4   Landing_0, Landing_2, Landing_4, Landing_6
        // Profile baseline (EV/saturation): Cold & Title .20/12, Heath .30/16, Vesper/Fen/Cinder .25/12,
        // Rime .05/16, both keeps .22/14. All Neutral, contrast 22, threshold 1, bloom .70 (Heath .75), vignette .30.
        // Key shadow strength .78, Heath .75. Rim/fill pitch/yaw: Cold, Fen, Rime, keeps, Title 14/180 and 32/8;
        // Cinder 12/180 and 40/20; Vesper 50/-70 and 32/8; Heath's single fill 35/250.
        // Motes originally enabled, mesh mode, min/max screen fractions 0/.5. Flame shapes, alpha curves and
        // material bindings originate in the owned source FX prefabs, followed by the builder's TintParticles call.
        // Material variants encode original asset GUID in their filename. Original ground, sky and Synty materials remain in place.
        sealed class Look
        {
            public string key, rim, fill, sky, middle, ground, fog;
            public float power, pitch, yaw, rimPower, fillPower, near, far, exposure, temperature, saturation;
            public Look(string k, float p, float tilt, float azimuth, string r, float rp, string f, float fp,
                        string a, string e, string g, string haze, float start, float end, float ev, float wb, float sat)
            {
                key = k; power = p; pitch = tilt; yaw = azimuth; rim = r; rimPower = rp; fill = f; fillPower = fp;
                sky = a; middle = e; ground = g; fog = haze; near = start; far = end; exposure = ev; temperature = wb; saturation = sat;
            }
        }

        public static void ApplyAll() => ApplyFields((Field[])Enum.GetValues(typeof(Field)), false, true, true);

        static void ApplyFields(Field[] fields,bool existingBaseOnly,bool final,bool matchGraves=false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run in edit mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("An open scene has unsaved edits. Use a clean batch session.");
            if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                AssetDatabase.CreateFolder(WorldKit.GenDir.TrimEnd('/'), "R35Scenery");
            var errors = new List<string>();
            foreach (var f in fields)
            {
                try { Apply(f,existingBaseOnly,final,matchGraves); }
                catch (Exception e)
                {
                    errors.Add(f.ToString());
                    Debug.LogError(Log + f + " was not committed by the pass: " + e);
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                }
            }
            if (errors.Count > 0) throw new InvalidOperationException(Log + "Failed scenes: " + string.Join(", ", errors));
        }

        static void ApplyBase() => ApplyFields((Field[])Enum.GetValues(typeof(Field)),false,false);
        public static void ApplyAndRenderPass1() { ApplyBase(); R35SceneryShots.RenderPass1(); }
        public static void ApplyAndRenderPass2() { ApplyBase(); R35SceneryShots.RenderPass2(); }
        public static void ApplyAndRenderPass3() { ApplyBase(); R35SceneryShots.RenderPass3(); }
        public static void ApplyAndRenderPass4() { ApplyBase(); R35SceneryShots.RenderPass4(); }
        public static void ApplyAndRenderPass5() { ApplyBase(); R35SceneryShots.RenderPass5(); }
        public static void ApplyAndRenderPass6() { ApplyFields(FinalFields,true,true); R35SceneryShots.RenderPass6(); }
        public static void ApplyAndRenderPass7() { ApplyAll(); R35SceneryShots.RenderPass7(); }
        public static void ApplyPass7AndLanePlayer() { ApplyAndRenderPass7(); R35SceneryShots.LanePlayer(); }
        public static void ApplyPass8AndLanePlayer()
        {
            ApplyAll();
            R35SceneryShots.RenderPass8();
            R35SceneryShots.LanePlayer();
        }
        public static void RestorePass5OnFinalFields() => ApplyFields(FinalFields,true,false);

        sealed class Site
        {
            public Field field;
            public GameObject original;
            public Transform dress;
            public readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
            public bool Terrace => field == Field.KeepTerrace || field == Field.PaleKeep;
            public bool Cemetery => field == Field.ColdHarrow || field == Field.Title_WightGate;
            public bool March => !Terrace && !Cemetery && field!=Field.GallowsHeath;
            Road road;
            public Vector2[] Stops => original.GetComponent<BattleMarkers>().route.Select(t=>new Vector2(t.position.x,t.position.z)).ToArray();
            public Road Road => road ?? (road=new Road(Stops));
            public bool Outside(float x,float z)
            {
                if(March) return Road.Edge(x,z)>13.5f; // Distance starts at the 5.5 m road edge. Rails start 18 m from its axis.
                if(Terrace) return Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))>24 && Mathf.Min(Mathf.Abs(x),Mathf.Abs(z))>5.6f;
                return Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))>36.8f;
            }
            public string GroundKey => Terrace ? "KeepTerrace_Paving" : Cemetery ? "ColdHarrow_Ground" :
                field == Field.VesperAbbey ? "Vesper_Ground" : field + "_Ground";
        }

        static void Apply(Field f,bool existingBaseOnly,bool final,bool matchGraves)
        {
            string name = f == Field.Title_WightGate ? f.ToString() : "Battle_" + f;
            var scene = EditorSceneManager.OpenScene(WorldKit.SceneDir + name + ".unity", OpenSceneMode.Single);
            if (f==Field.ColdHarrow && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null && !scene.GetRootGameObjects().Any(o=>o.name==Root))
            {
                try { R35SceneryShots.ProbeColdBaseline(); }
                catch (Exception e) { Debug.LogWarning(Log+"Cold baseline diagnostic unavailable: "+e); }
                finally
                {
                    // Discard the entire probe scene, including simulated particles and every transient camera override.
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                    scene=EditorSceneManager.OpenScene(WorldKit.SceneDir+name+".unity",OpenSceneMode.Single);
                }
            }
            var roots = scene.GetRootGameObjects();
            var original = roots.Single(o => o.name == name);
            var previous = roots.SingleOrDefault(o => o.name == Root);
            if(existingBaseOnly && previous)
            {
                // Final corrections only change existing renderer bindings and light colours.
                // Preserve the approved objects and every material also used by another field.
                RefineFinalField(new Site { field=f, original=original, dress=previous.transform },final,matchGraves);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("SaveScene failed for "+scene.path);
                Debug.Log(Log+name+(final ? " saved with final colour corrections." : " restored to the pass 5 colour settings."));
                return;
            }
            if (previous)
            {
                // Fail closed if something outside this tool has been parented into the replaceable group.
                if (previous.GetComponentsInChildren<Transform>(true).Any(t=>t!=previous.transform && !t.name.StartsWith("R35_Dress_",StringComparison.Ordinal)))
                    throw new InvalidOperationException("Unexpected object under "+Root);
                foreach (var c in previous.GetComponentsInChildren<Component>(true))
                    if (!(c is Transform || c is MeshFilter || c is MeshRenderer || c is ParticleSystem || c is ParticleSystemRenderer ||
                          c is Light point && point.name=="R35_Dress_Lamplight" && point.type==LightType.Point && point.shadows==LightShadows.None ||
                          c is UniversalAdditionalLightData && c.name=="R35_Dress_Lamplight" && c.GetComponent<Light>()))
                        throw new InvalidOperationException("Unexpected component under " + Root);
                Object.DestroyImmediate(previous);
            }
            var site = new Site { field = f, original = original, dress = new GameObject(Root).transform };
            switch (f)
            {
                case Field.ColdHarrow: ApplyColdHarrow(site); break;
                case Field.GallowsHeath: ApplyGallowsHeath(site); break;
                case Field.VesperAbbey: ApplyVesperAbbey(site); break;
                case Field.Blackfen: ApplyBlackfen(site); break;
                case Field.Cinderwick: ApplyCinderwick(site); break;
                case Field.Rimewatch: ApplyRimewatch(site); break;
                case Field.PaleKeep: ApplyPaleKeep(site); break;
                case Field.KeepTerrace: ApplyKeepTerrace(site); break;
                case Field.Title_WightGate: ApplyTitleWightGate(site); break;
            }
            if (f==Field.Rimewatch) NameRimewatchBackdrop(site);
            Dress(site);
            ValidateDressing(site);
            if(final && FinalFields.Contains(f)) RefineFinalField(site,true,matchGraves);
            else if(f==Field.ColdHarrow) SetGravePoolVisible(site.original,true);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("SaveScene failed for " + scene.path);
            Debug.Log(Log + name + " saved. " + site.dress.GetComponentsInChildren<MeshRenderer>().Length + " dressing renderers, " +
                      site.dress.GetComponentsInChildren<ParticleSystem>().Length + " local particle systems, " +
                      site.dress.GetComponentsInChildren<Light>().Length + " added unshadowed points.");
        }

        static void NameRimewatchBackdrop(Site site)
        {
            // The dead trunk and the basalt behind the north cap have asymmetric Solidify
            // probes. Keep the basalt as the sole blocker regardless of enumeration order.
            const string authored="SM_Env_Tree_Dead_04", safe="R35_Dress_NorthSnag";
            var position=new Vector3(11.96842f,7.58102f,226.30376f);
            var surround=site.original.transform.Find("Surround");
            var trunk=surround.GetComponentsInChildren<MeshRenderer>(true).Single(r=>
                r.transform.parent==surround && (r.name==authored || r.name==safe) &&
                (r.transform.localPosition-position).sqrMagnitude<.0001f);
            if (!site.Outside(trunk.transform.position.x,trunk.transform.position.z) ||
                trunk.transform.childCount!=0 || trunk.GetComponents<Component>().Any(c=>
                    !(c is Transform || c is MeshFilter || c is MeshRenderer)))
                throw new InvalidOperationException("Unexpected components or location on the Rimewatch north backdrop.");
            if (trunk.name==safe) return;
            trunk.gameObject.name=safe;
            Changed(trunk.gameObject);
        }

        // The sky, bounce and raking key are independent illuminants. Leave white balance,
        // the global filter and the tonal wheels neutral so the actors keep their local colour.
        static void ApplyColdHarrow(Site s) => Finish(s, new Look("94CCD6",1.59f,39,145,"91A5ED",.38f,"F1BF77",.15f,"374D82","18554E","222443","24485E",48,230,-.08f,0,21));
        static void ApplyGallowsHeath(Site s) => Finish(s, new Look("FFDC9C",1.86f,16,103,"799FE3",.70f,"CFA871",0,"415799","49664C","3D2920","AA8149",66,255,-.20f,0,16));
        static void ApplyVesperAbbey(Site s) => Finish(s, new Look("B9C6DF",1.56f,29,118,"938FD6",.37f,"F2C282",.25f,"42578B","345D40","292841","484D79",53,235,.10f,0,20));
        static void ApplyBlackfen(Site s) => Finish(s, new Look("98CACE",1.40f,38,148,"83A1D5",.32f,"F0BB80",.21f,"304D79","20614D","1B2B3B","24595A",36,192,.03f,0,21));
        static void ApplyCinderwick(Site s) => Finish(s, new Look("B8C4DE",1.20f,37,147,"EEAA57",.29f,"8098CF",.23f,"364781","654620","291F30","986830",46,185,-.07f,0,22));
        static void ApplyRimewatch(Site s) => Finish(s, new Look("A3CDE9",1.66f,40,148,"78C9D3",.32f,"EDBF88",.20f,"384F8B","285A6B","232D4E","446C95",49,227,.12f,0,20));
        static void ApplyPaleKeep(Site s) => Finish(s, new Look("ADB8DC",1.75f,41,146,"83BBD7",.39f,"F1BD7A",.27f,"454C89","344863","2C274B","3A4673",55,239,.18f,0,21));
        static void ApplyKeepTerrace(Site s) => Finish(s, new Look("ADC9D4",1.75f,35,122,"8F9ACF",.37f,"E4B777",.30f,"384E81","345E4B","3B3021","365666",49,225,.16f,0,22));
        static void ApplyTitleWightGate(Site s) => Finish(s, new Look("B2CBE5",1.76f,36,148,"7CA8C7",.32f,"F3BE83",.31f,"405288","2D5845","352B37","324462",43,216,.18f,0,18));

        static Color H(string hex) => WorldKit.Hex(hex);
        static bool Has(string text, string token) => text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        static void Changed(Object o)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
            EditorUtility.SetDirty(o);
        }

        static void Finish(Site s, Look l)
        {
            var rig = s.original.transform.Find("Lighting");
            if (!rig || !RenderSettings.sun) throw new InvalidOperationException("Missing authored lighting rig");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = H(l.sky); RenderSettings.ambientEquatorColor = H(l.middle); RenderSettings.ambientGroundColor = H(l.ground);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = H(l.fog); RenderSettings.fogStartDistance = l.near; RenderSettings.fogEndDistance = l.far;
            foreach (var lamp in rig.GetComponentsInChildren<Light>(true))
            {
                if (lamp.type == LightType.Directional)
                {
                    bool key = lamp == RenderSettings.sun;
                    bool fill = lamp.name == "EmberFill" || lamp.name == "NightFill";
                    lamp.intensity = key ? l.power : fill ? l.fillPower : l.rimPower;
                    lamp.color = H(key ? l.key : fill ? l.fill : l.rim);
                    lamp.transform.rotation = Quaternion.Euler(key ? l.pitch : fill ? 34 : 23, key ? l.yaw : fill ? 8 : 220, 0);
                    if (key) lamp.shadowStrength = s.field == Field.GallowsHeath ? .78f : .80f;
                    Changed(lamp.transform); Changed(lamp);
                }
            }
            foreach (var lamp in s.original.transform.Find("Lights").GetComponentsInChildren<Light>(true))
            {
                if (lamp.type != LightType.Point || !lamp.name.StartsWith("Light_", StringComparison.Ordinal)) continue;
                string n = lamp.name;
                bool ghost = Has(n,"Grave") && !Has(n,"Candle") || Has(n,"Wight") && !Has(n,"Wight_N") ||
                             Has(n,"Blood") || Has(n,"Hex") || Has(n,"Effigy") || Has(n,"Marsh") || Has(n,"Well") ||
                             Has(n,"Ice_") || Has(n,"Frost") || Has(n,"Wall") || Has(n,"Glass") || Has(n,"Spill");
                bool major = Has(n,"Throat") || Has(n,"Face") || Has(n,"FarTower") || Has(n,"Furnace") || Has(n,"Stack") ||
                             Has(n,"ShrineHeart") || Has(n,"Abbey_Door") || Has(n,"Crown");
                bool grave = Has(n,"Ambush") || Has(n,"Grave") && !Has(n,"Candle");
                bool terrace = s.Terrace;
                lamp.color = H(ghost ? (s.field == Field.Cinderwick ? "EC9E41" : s.field == Field.Rimewatch ? "63B7DE" : "598793")
                                     : major || Has(n,"Pyre") ? "FFAE52" : "FFCB85");
                lamp.range = grave ? 4.5f : major ? 15 : terrace ? 7.8f : ghost ? 6.5f : 8.6f;
                lamp.intensity = grave ? (terrace ? 1.2f : 3.2f) : major ? (ghost ? 10 : 36) :
                    ghost ? (terrace ? 2 : 5) : terrace ? 10 : 16;
                // The title gate and burning-town practicals already have the approved balance.
                bool soften=!ghost && s.field!=Field.Cinderwick && s.field!=Field.Title_WightGate;
                if(soften)
                {
                    lamp.color=H(major || Has(n,"Pyre") ? "FFC176" : "FFCE89");
                    lamp.range=major ? 17 : 11;
                    lamp.intensity=major ? 30 : terrace ? 8.5f : 13;
                }
                if(s.Cemetery && (n=="Light_Wight_GateFace" || n=="Light_Wight_GateThroat"))
                {
                    bool facade=n=="Light_Wight_GateFace";
                    lamp.color=H(facade ? "4CA67C" : "53B987");
                    lamp.range=facade ? 13 : 6.8f; lamp.intensity=facade ? 16 : 11;
                }
                if (s.field==Field.GallowsHeath && n=="Light_Lantern_Tree")
                { lamp.color=H("FFD697"); lamp.range=10.5f; lamp.intensity=13; }
                if (s.field==Field.Blackfen && (n=="Light_Hex_ShrineHeart" || n=="Light_Hex_Circle"))
                { lamp.color=H("48B289"); lamp.range=8; lamp.intensity=10; }
                if (s.field==Field.PaleKeep && n=="Light_Throne")
                { lamp.color=H("FFCE89"); lamp.range=15; lamp.intensity=27; }
                if ((s.Terrace && n=="Light_Bowl") || (s.March && (n=="Light_Landing_E" || n=="Light_Landing_W")) ||
                    (s.Cemetery && n.StartsWith("Light_Wight_N",StringComparison.Ordinal)))
                {
                    lamp.color=H(soften ? "FFCD88" : "FFD08C");
                    lamp.intensity=soften ? (s.Terrace ? 16 : 17) : 22;
                    lamp.range=soften ? (s.Terrace ? 12.5f : 11) : 9;
                }
                Changed(lamp);
            }
            var volume = rig.GetComponentsInChildren<Volume>(true).Single(v => v.name == "PostFX");
            volume.sharedProfile = Profile(s,l); Changed(volume);
            Surfaces(s);
        }

        static T Effect<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet<T>(out var effect))
            {
                effect = p.Add<T>(true); effect.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(effect, p);
            }
            effect.active = true; EditorUtility.SetDirty(effect);
            return effect;
        }

        static VolumeProfile Profile(Site s, Look l)
        {
            string path = Folder + "R35_" + s.field + "_Post.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p,path); }
            Effect<Tonemapping>(p).mode.Override(TonemappingMode.Neutral);
            var grade = Effect<ColorAdjustments>(p);
            grade.postExposure.Override(l.exposure); grade.contrast.Override(s.Terrace ? 15 : 16);
            grade.saturation.Override(l.saturation); grade.colorFilter.Override(Color.white);
            var balance=Effect<WhiteBalance>(p);
            balance.temperature.Override(l.temperature); balance.tint.Override(0);
            var smh = Effect<ShadowsMidtonesHighlights>(p);
            var neutral=new Vector4(1,1,1,0);
            smh.shadows.Override(neutral); smh.midtones.Override(neutral); smh.highlights.Override(neutral);
            var split = Effect<SplitToning>(p);
            split.shadows.Override(Color.gray); split.highlights.Override(Color.gray); split.balance.Override(0);
            var bloom = Effect<Bloom>(p); bloom.threshold.Override(1.30f); bloom.intensity.Override(s.Cemetery ? .21f : .27f);
            bloom.scatter.Override(.48f); bloom.clamp.Override(5); bloom.tint.Override(Color.white);
            var vignette = Effect<Vignette>(p); vignette.intensity.Override(.18f); vignette.smoothness.Override(.48f);
            EditorUtility.SetDirty(p); AssetDatabase.SaveAssetIfDirty(p); return p;
        }
    }
}

