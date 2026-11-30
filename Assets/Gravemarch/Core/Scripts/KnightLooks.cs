using System;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Catalogue packaged into the build copy of Boot or the sandbox arena.
    public sealed class KnightLooks : MonoBehaviour
    {
        public const float HeldLength = 1.60f;
        static readonly int[] LordWinMilestones = { 1, 3, 5 };
        internal static int LastIndex => LordWinMilestones.Length;

        internal static int UnlockedIndex(int wins)
        {
            int index = 0;
            while (index < LordWinMilestones.Length && wins >= LordWinMilestones[index]) index++;
            return index;
        }
        static KnightLooks Current => FindAnyObjectByType<KnightLooks>();

        internal static string NameOf(int index)
        {
            var catalogue = Current;
            return catalogue && catalogue.sets != null && index < catalogue.sets.Length
                ? catalogue.sets[index].name
                : "Knight";
        }

        internal static bool Dress(HeroBody body, int index)
        {
            var catalogue = Current;
            return catalogue && catalogue.sets != null && index < catalogue.sets.Length &&
                body.ApplyKnightLook(catalogue, catalogue.sets[index]);
        }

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
