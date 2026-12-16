using System;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Catalogue packaged into the build copy of Boot or the sandbox arena.
    public sealed class KnightLooks : MonoBehaviour
    {
        public const float HeldLength = 1.60f;
        static readonly int[] LordWinMilestones = { 1, 8, 20 };
        internal static int LastIndex => LordWinMilestones.Length;
        internal static int WinsForIndex(int index) => index == 0 ? 0 : LordWinMilestones[index - 1];

        internal static int UnlockedIndex(int wins)
        {
            int index = 0;
            while (index < LordWinMilestones.Length && wins >= LordWinMilestones[index]) index++;
            return index;
        }
        static KnightLooks Current => FindAnyObjectByType<KnightLooks>();

        Set LookAt(int index) => sets != null && index >= 0 && index < sets.Length ? sets[index] : null;

        internal static string NameOf(int index)
        {
            var catalogue = Current;
            return (catalogue ? catalogue.LookAt(index)?.name : null) ?? "Knight";
        }

        internal static string NameOf(int index, bool sorcerer) => sorcerer
            ? SorcererCatalogue.Current.looks[index].name : NameOf(index);

        internal static bool Dress(HeroBody body, int index)
        {
            var catalogue = Current;
            return catalogue && catalogue.LookAt(index) is Set set && body.ApplyKnightLook(catalogue, set);
        }

        public Quaternion handRotation;
        public Set[] sets;

        [Serializable]
        public sealed class Set
        {
            public string name, finish;
            public Part[] parts;
            public bool closedHelm;
            public int colourSet;
            public Texture2D knightMap, sorcererMap;
            public Material preset;
            /// Sorcerer looks only: the shipped Sidekick material for the beard / hair parts (FCHR, HAIR, brows), so the
            /// charcoal robe preset does not grey his white beard. Null = the parts take `preset` like the rest.
            public Material hairPreset;
            public string swordPath;
            public GameObject sword;
            public Vector3 rightPalm, leftPalm;
            public Quaternion swordRotation;
            public float rightGripY, leftGripY, bladeStartY;
        }

        [Serializable]
        public sealed class Part
        {
            public string path;
            public GameObject prefab;
            public bool sorcerer;
            [NonSerialized] public int colourSetOverride;
            public Texture2D colourMapOverride;
        }
    }
}
