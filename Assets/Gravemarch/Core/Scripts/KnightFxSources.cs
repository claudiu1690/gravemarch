using System;
using UnityEngine;

namespace Gravemarch.Core
{
    // Serialized into the build copy of Boot or the sandbox arena.
    public sealed class KnightFxSources : MonoBehaviour
    {
        [Serializable]
        public sealed class Source
        {
            public string key, path, guid;
            public GameObject prefab;
            public string[] excludedLayers;   // Optional cuts from the owned Sorcerer prefab
            public float scaleCap = 1;   // Sorcerer kit only
        }

        public Source[] sources;
        public Texture wardBand, wardRing;
    }
}
