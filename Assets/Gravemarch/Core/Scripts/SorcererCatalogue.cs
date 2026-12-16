using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    internal sealed class SorcererMaterialInstances : MonoBehaviour
    {
        readonly List<Material> copies = new();
        internal void Keep(Material material) => copies.Add(material);
        internal Material Copy(Material source)
        {
            var copy = new Material(source);
            copies.Add(copy);
            return copy;
        }
        void OnDestroy()
        {
            foreach (var copy in copies)
                if (Application.isPlaying) Destroy(copy); else DestroyImmediate(copy);
        }
    }

    public sealed class SorcererCatalogue : MonoBehaviour
    {
        [System.Serializable]
        public sealed class ParticleMeshes
        {
            public string key;
            public int renderer;
            public Mesh[] meshes;
        }
        public ParticleMeshes[] particleMeshes = System.Array.Empty<ParticleMeshes>();
        readonly Dictionary<string,List<ParticleMeshes>> particleMeshesByKey = new();
        internal void BindParticleMeshes(string key,GameObject instance)
        {
            if (!particleMeshesByKey.TryGetValue(key,out var bindings)) return;
            var renderers = instance.GetComponentsInChildren<ParticleSystemRenderer>(true);
            foreach (var binding in bindings) renderers[binding.renderer].SetMeshes(binding.meshes);
        }

        public KnightFxSources.Source[] effects = System.Array.Empty<KnightFxSources.Source>();
        public KnightFxSources.Source[] geometry = System.Array.Empty<KnightFxSources.Source>();
        public KnightLooks.Set[] looks;
        public Mesh spike;
        public Material spikeFinish;

        public static Transform AddSpike(Transform parent, Mesh mesh, Material finish, float height)
        {
            var tooth = new GameObject(mesh.name);
            tooth.transform.SetParent(parent, false);
            tooth.AddComponent<MeshFilter>().sharedMesh = mesh;
            tooth.AddComponent<MeshRenderer>().sharedMaterial = finish;
            // The tusk has a buried root. The mesh origin is the soil line.
            tooth.transform.localScale = Vector3.one * (height / mesh.bounds.max.y);
            return tooth.transform;
        }

        public AnimationClip[] rayStrafe;
        public string rayHold = "s_c_ray_a";
        public HumanBodyBones[] gripBones;
        public Quaternion[] gripRotations;
        public bool useFallbackIce, thinWitherSmoke;
        public Mesh boneMesh;
        public Vector3[] eyeSeats;
        public Material boneFinish, socket, eye;
        public Material[] boneSlots;
        Material veinMaterial;
        internal Material VeinMaterial => veinMaterial ? veinMaterial : veinMaterial = new Material(veins);
        public Shader staffGemShader;
        public Mesh socketMesh;
        Transform staging;
        internal Transform Staging
        {
            get
            {
                if (!staging)
                {
                    staging = new GameObject("Inactive Sorcerer FX staging").transform;
                    staging.SetParent(transform,false);
                    staging.gameObject.SetActive(false);
                }
                return staging;
            }
        }
        public Material rayBand;
        public Shader veins, lookProbe;
        public Material iceFinish, coldVeins;
        public Material glacierFinish;
        internal Material GlacierFinish => glacierFinish ? glacierFinish : iceFinish;
        public Mesh crustParticle;
        public Texture2D rayBody, rayCore;
        public Mesh[] iceSpikes, coreFragments;
        public Mesh iceCore, iceFallback, bloodstoneChips;
        public float primaryIceScale = 1, fallbackIceScale = 1;
        public Vector3 primaryIceChord, fallbackIceChord;
        public static Texture Atlas(Material mat)
        {
            if (mat) foreach (var key in new[] { "_ColorMap", "_MainTexture", "_Albedo", "_Albedo_Map", "_BaseMap", "_MainTex", "_Texture", "_BaseColorMap" })
                if (mat.HasProperty(key) && mat.GetTexture(key) is Texture texture) return texture;
            return null;
        }
        public GameObject[] staffSurvey;
        public Vector3[] headSeats;
        public bool[] hasHeadGem;
        [System.Serializable]
        public struct StaffGrip
        {
            public Vector3 grip, head, foot;
        }
        public StaffGrip[] staffGrips;
        public Sprite[] cardIcons;

        public Mesh crossQuad;
        internal readonly Dictionary<string, KnightFxSources.Source> byKey = new();
        internal static SorcererCatalogue Current { get; private set; }

        public Material bloodCrystal, boltCrystal;
        public Material boltLight, frostSplinters, fieldIce, rootScars,
            stoneTrail, raySpray, tideSpray, boneFurrow, marrowWake, skullDebris, strikeBranch;
        readonly List<ParticleSystem> lowDust = new();
        internal void TrackFloorDust(ParticleSystem system) => lowDust.Add(system);

        readonly ParticleSystem.Particle[] floorDust = new ParticleSystem.Particle[12];
        void SeatLowDust(ParticleSystem ps)
        {
            // These are centred billboards in world simulation space. Account for the
            // corners, particle rotation and the source scale when limiting the top edge.
            int count = ps.GetParticles(floorDust);
            var scale = ps.transform.lossyScale;
            float radiusScale = .5f*Mathf.Max(1f,Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z));
            for (int i=0;i<count;i++)
            {
                var p = floorDust[i].position;
                if (!Physics.Raycast(p+Vector3.up*4,Vector3.down,out var hit,12,Horde.GroundMask,QueryTriggerInteraction.Ignore))
                { floorDust[i].remainingLifetime = 0; continue; }
                float radius = floorDust[i].GetCurrentSize3D(ps).magnitude*radiusScale;
                p.y = Mathf.Min(p.y,hit.point.y+.5f-radius);
                floorDust[i].position = p;
            }
            if (count>0) ps.SetParticles(floorDust,count);
        }

        void LateUpdate()
        {
#if GM_SANDBOX
            SandboxArena.Current?.DriveSorcerer();
#endif
            // Sparse mesh and trail bounds contain mostly empty space. The
            // capture enforces actual pixel cover; only dust needs runtime seating.
            for (int i = lowDust.Count - 1; i >= 0; i--)
            {
                if (lowDust[i]) SeatLowDust(lowDust[i]);
                else lowDust.RemoveAt(i);
            }
        }

        internal static bool AreaSkill(string id) =>
            id is "hoarfrost" or "glacierheart" or "glyph" or "witchfall" or "redtide" or "spikes";

        void Awake()
        {
            Current = this;
            IndexSources();
#if GM_SANDBOX
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += TrainingLoaded;
#endif
        }
#if GM_SANDBOX
        void TrainingLoaded(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode) =>
            GM.I?.EnterSorcererTraining(scene);
#endif

        void IndexSources()
        {
            particleMeshesByKey.Clear();
            foreach (var binding in particleMeshes)
            {
                if (!particleMeshesByKey.TryGetValue(binding.key,out var group))
                    particleMeshesByKey.Add(binding.key,group = new List<ParticleMeshes>());
                group.Add(binding);
            }
            byKey.Clear();
            foreach (var source in effects) byKey.Add(source.key,source);
        }
#if UNITY_EDITOR
        public void PreviewSources() { Current=this; IndexSources(); }
        public GameObject PreviewEffect(string key,Vector3 position,Vector3 facing,Transform parent) =>
            SorcererFx.Play(key,position,facing,parent:parent);
#endif
        void OnDestroy()
        {
#if GM_SANDBOX
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= TrainingLoaded;
#endif
            if (Current == this) Current = null;
            if (veinMaterial) Release(veinMaterial);
            static void Release(Material mat) { if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat); }
        }
    }
}
