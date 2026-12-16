using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    // The Resources asset is the player and editor selection for all eight rune icons and effects.
    public sealed class RuneCatalogue : ScriptableObject
    {
        internal enum Pigment { Authored, SootMark, SootWave, WineThread, WineDrops }

        [Serializable]
        internal sealed class Entry
        {
            public string id;
            public Sprite icon;
            public GameObject effect;
            public Vector3 scale = Vector3.one;
            public float life = 1f;
            public bool loop;
            public string[] visibleLayers;
            public Pigment pigment;

            static readonly Color Soot = new(.035f, .021f, .012f);
            static readonly Color Brass = new(.59f, .28f, .065f);
            static readonly Color Wine = new(.27f, .019f, .047f);

            internal void Prepare(GameObject instance)
            {
                foreach (var light in instance.GetComponentsInChildren<Light>(true)) light.enabled = false;
                var block = new MaterialPropertyBlock();
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    if (visibleLayers?.Length > 0 && Array.IndexOf(visibleLayers, renderer.name) < 0)
                    {
                        renderer.enabled = false;
                        continue;
                    }
                    var material = renderer.sharedMaterial;
                    if (!material || pigment == Pigment.Authored) continue;
                    block.Clear();
                    renderer.GetPropertyBlock(block);
                    switch (pigment)
                    {
                        case Pigment.SootMark:
                            Color ink = renderer.name.Contains("Smoke", StringComparison.Ordinal) ? Soot : Brass;
                            block.SetColor("_TintColor", ink);
                            block.SetColor("_Color", ink);
                            break;
                        case Pigment.SootWave:
                            block.SetColor("_ColorCore", Brass * .42f);
                            block.SetColor("_ColorMid", Soot * 1.5f);
                            block.SetColor("_ColorEdge", Soot * .65f);
                            break;
                        case Pigment.WineThread:
                            block.SetColor("_Color", Wine);
                            foreach (string field in new[] { "_ShapeColor", "_Shape2Color", "_Shape3Color" })
                                if (material.HasProperty(field))
                                {
                                    Color old = material.GetColor(field);
                                    Color neutral = Color.white * old.maxColorComponent;
                                    neutral.a = old.a;
                                    block.SetColor(field, neutral);
                                }
                            break;
                        case Pigment.WineDrops:
                            block.SetColor("_ColorCore", Wine);
                            block.SetColor("_ColorMid", Wine * .48f);
                            block.SetColor("_ColorEdge", Wine * .15f);
                            break;
                    }
                    renderer.SetPropertyBlock(block);
                }

                foreach (var particles in instance.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = particles.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.loop = loop;
                    if (pigment == Pigment.WineDrops) main.simulationSpace = ParticleSystemSimulationSpace.World;
                    var lights = particles.lights;
                    lights.enabled = false;
                }
            }
        }

        [SerializeField] Entry[] runes;
        static Dictionary<string, Entry> byId;

        internal static Entry Find(string id)
        {
            if (byId == null)
            {
                var catalogue = Resources.Load<RuneCatalogue>("RuneCatalogue");
                byId = new Dictionary<string, Entry>(StringComparer.Ordinal);
                if (catalogue && catalogue.runes != null)
                    foreach (var entry in catalogue.runes) byId.Add(entry.id, entry);
            }
            return byId.TryGetValue(id, out var style) ? style : null;
        }

        internal static Color StoneInk(Domain domain) => domain switch
        {
            Domain.Frost => new Color32(143, 215, 255, 255),
            Domain.Hex => new Color32(177, 141, 247, 255),   // 2026-12-10 owner: Hex runes are violet (was brass)
            Domain.Blood => new Color32(117, 41, 58, 255),
            Domain.Bone => new Color32(242, 230, 196, 255),
            _ => Color.white
        };
    }
}
