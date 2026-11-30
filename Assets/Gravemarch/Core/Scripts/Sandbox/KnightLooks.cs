using System;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Serialized into the arena scene by the Knight sandbox build.
    public sealed class KnightLooks : MonoBehaviour
    {
        public const float HeldLength = 1.60f;
        public Quaternion handRotation;
        public Set[] sets;

        [Serializable]
        public sealed class Set
        {
            public string name, finish;
            public Part[] parts;
            public bool closedHelm;
            public GearLooks.Palette palette;
            public Texture2D knightMap, sorcererMap;
            public string swordPath;
            public GameObject sword;
            public Vector3 rightPalm, leftPalm;
            public Quaternion swordRotation;
            public float rightGripY, leftGripY, bladeStartY;
            public Color bladeTint, swordTrim;
        }

        [Serializable]
        public sealed class Part
        {
            public string path;
            public GameObject prefab;
            public bool sorcerer;
        }
    }
}
