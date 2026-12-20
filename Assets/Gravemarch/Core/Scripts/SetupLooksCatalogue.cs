// Owner: stream B (Deeds + Setups, round B3, 18 Dec). The setups' own looks: a per-hero list keyed by setup id, never
// part of KnightLooks.sets or SorcererCatalogue.looks (those stay the Lord looks, clamped and saved as before).
// Built by SetupLooksBuild (editor) into the Boot scene, like KnightLooks. Each entry holds the parts, the Sidekick preset
// material (Synty shader kept) and the recoloured colour maps; the weapon and its grips are copied at dress time from the
// hero's own Lord look (SetupLooks.Compose), so swords and staves seat exactly as they do today.
using System;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed class SetupLooksCatalogue : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public string setupId;
            /// "" for the one look of a setup; the Bone-Reader has two to pick from ("wings", "shoulder").
            public string variant = "";
            public bool sorcerer;
            /// Parts, preset, maps, closed helm. Weapon fields are empty here (copied from the Lord look when worn).
            public KnightLooks.Set set;
            /// Optional static attachment (Dungeon Realms bone shoulder): parented to a bone with a measured offset.
            public GameObject prop;
            public HumanBodyBones propBone = HumanBodyBones.LeftShoulder;
            public Vector3 propLift, propEuler;
            public float propScale = 1f;
            /// Wing back pieces (Skeletons B04): the two wing roots (abac_dyn_01_l / _r) scaled and folded back about the
            /// hero's up axis, so the wings stay behind the shoulders through the 360-degree finisher and the staff throw.
            public float backScale = 1f, backFold;
        }

        public Entry[] entries = Array.Empty<Entry>();

        /// One circling bone of the Bone setups (BonePlatesView), from an owned Synty prop. The editor build measures it:
        /// align turns the mesh into the bone's own frame (X its length, Y across, Z toward the camera; for the skull,
        /// +Z its face and +Y up), centre and size are its bounds in that frame (mesh units).
        [Serializable]
        public sealed class BoneShape
        {
            public string name;
            public Mesh mesh;
            /// The prop's own Synty material (the view makes a warm ivory copy; the shader and texture kept).
            public Material material;
            public Quaternion align = Quaternion.identity;
            public Vector3 centre, size;
        }

        /// The four circling bones in plate order: long bone, ribcage, long bone, skull (SetupLooksBuild.BoneProps).
        public BoneShape[] bones = Array.Empty<BoneShape>();

        static SetupLooksCatalogue current;
        internal static SetupLooksCatalogue Current
        {
            get
            {
                if (!current) current = FindAnyObjectByType<SetupLooksCatalogue>();
                return current;
            }
        }

        void Awake() { if (!current) current = this; }
        void OnDestroy() { if (current == this) current = null; }

        internal Entry Find(string setupId, string variant)
        {
            if (string.IsNullOrEmpty(setupId) || entries == null) return null;
            Entry first = null;
            foreach (var entry in entries)
            {
                if (entry == null || entry.set == null || !string.Equals(entry.setupId, setupId, StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(entry.variant ?? "", variant ?? "", StringComparison.OrdinalIgnoreCase)) return entry;
                first ??= entry;
            }
            return first;
        }
    }
}
