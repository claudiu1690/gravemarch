using System;
using UnityEngine;

namespace Gravemarch.Core
{
    // Serialized into the build copy of Cold Harrow. The player resolves the same
    // references that the sandbox build loaded from the owned prefab assets.
    public sealed class KnightFxSources : MonoBehaviour
    {
        [Serializable]
        public sealed class Source
        {
            public string key, path;
            public GameObject prefab;
        }

        public Source[] sources;
        public Shader spriteShader, fractureShader;
        public Mesh fractureVolume;
    }
}
