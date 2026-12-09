#if UNITY_EDITOR || GM_SANDBOX
using System;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed class PathsAudition : ScriptableObject
    {
        [Serializable]
        public sealed class Row
        {
            public string id, key, moment;
            public GameObject prefab;
            public string layersKept, scale, tint;
        }

        public Row[] rows;
    }
}
#endif
