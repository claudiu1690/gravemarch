using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Generated from the built enemy rigs. The meshes and materials reference the original pack assets.
    public sealed class EnemyWeaponLibrary : ScriptableObject
    {
        [Serializable] public sealed class Seat
        {
            public string name;
            public Mesh mesh;
            public Material[] materials;
            public Vector3 position, scale;
            public Quaternion rotation;
            public Vector3 grip, headDirection;
        }

        [Serializable] public sealed class Body
        {
            public string key;
            public Seat[] weapons, shields;
        }

        public const string ResourceName = "GMEnemyWeapons";
        public GameObject fire, bone, frost, rain, splash, lightning;
        public Body[] bodies;

        static EnemyWeaponLibrary instance;
        static bool loaded;
        Dictionary<string, Body> byKey;

        internal static EnemyWeaponLibrary Shared
        {
            get
            {
                if (!loaded) { instance = Resources.Load<EnemyWeaponLibrary>(ResourceName); loaded = true; }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { instance = null; loaded = false; }

        public Body Find(string key)
        {
            if (byKey == null)
            {
                byKey = new Dictionary<string, Body>();
                foreach (var body in bodies ?? Array.Empty<Body>()) byKey.Add(body.key, body);
            }
            return byKey.TryGetValue(key, out var found) ? found : null;
        }

        public void SetBodies(Body[] value) { bodies = value; byKey = null; }
    }
}
