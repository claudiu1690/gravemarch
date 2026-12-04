using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    // The viewer owns movement input. Hero.Update would also tick automatic skills and consume F.
    public partial class Hero
    {
        internal void WalkForLooks(CameraRig rig)
        {
            Vector2 stick = GameInput.Move;
            intent.move = Vector3.ClampMagnitude(rig.Right * stick.x + rig.Forward * stick.y, 1);
            aim = rig.Forward;
            if (state == State.Dodge) { stateT += Time.deltaTime; Dodging(Time.deltaTime); return; }
            if (GameInput.Down(Act.Dodge) && !(UnityEngine.InputSystem.Keyboard.current?.fKey.isPressed ?? false) && Time.time >= dodgeAgainAt)
            {
                Dodges = DodgesMax;
                StartDodge();
                return;
            }
            FreeMovement(Time.deltaTime);
        }
    }

    public sealed partial class BodyLight
    {
        internal void StartLooksRig(IEnumerable<Renderer> bodies)
        {
            enabled = false;
            Begin(null);
            foreach (var renderer in bodies)
            {
                renderer.renderingLayerMask |= BodiesLayer;
                Glow(renderer);
            }
            Aim();
        }
        internal void AimLooksRig() => Aim();
    }

    internal sealed class LooksActors
    {
        internal readonly Hero hero;
        internal readonly List<Enemy> skeletons = new();
        internal readonly List<Anim> idleGraphs = new();
        internal readonly List<AnimationClip> idleClips = new();
        internal readonly bool hasShader;
        readonly List<(Renderer renderer, Material[] before, Material[] after)> slots = new();
        readonly Dictionary<Texture, Material> byMap = new();
        readonly Dictionary<Material, Material> beforeCopies = new();

        internal LooksActors(LooksViewer viewer, Vector3 start, Quaternion rotation)
        {
            for (int i = 0; i < viewer.packMaterials.Length; i++)
                if (viewer.packColourMaps[i]) byMap.Add(viewer.packColourMaps[i], viewer.packMaterials[i]);
            hasShader = byMap.Count > 0 && byMap.Values.All(m => m.shader && m.shader.isSupported && m.HasProperty("_ColorMap"));

            var root = new GameObject("Knight") { layer = 8 };
            root.transform.SetPositionAndRotation(start + Vector3.up * .05f, rotation);
            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f; controller.radius = .4f; controller.center = Vector3.up * .92f;
            controller.stepOffset = .4f; controller.slopeLimit = 50;
            hero = root.AddComponent<Hero>();
            hero.enabled = false; hero.floorY = start.y;
            var body = HeroBody.Create(root.transform, new HeroLook());
            GM.DressBody(body);
            hero.Init(body);
            var cast = new (string key, float side, float depth)[] {
                ("FantasySkeletons_02", -.95f, 3.2f), ("SkeletonSpecies_01", 1.05f, 3.5f),
                ("SkeletonArcher", 2.45f, 5.2f), ("SkeletonSpecies_02", -2.35f, 5.3f),
                ("FantasySkeletons_04", -.55f, 6.7f), ("FantasySkeletons_05", 1.40f, 7.4f)
            };
            foreach (var item in cast)
            {
                var model = Library.GetModel(item.key);
                Vector3 p = start + rotation * new Vector3(item.side, 0, item.depth);
                p.y = Horde.GroundY(p, start.y);
                var go = UnityEngine.Object.Instantiate(model.prefab, p, Quaternion.LookRotation(KnightFx.Flat(start - p)));
                // A passive contact anchor for KnightFx.Hits. No Horde, registration, AI or damage resolver.
                var foe = go.GetComponent<Enemy>() ?? go.AddComponent<Enemy>();
                foe.enabled = false; foe.model = model;
                foe.kind = item.key == "SkeletonArcher" ? EnemyKind.SkeletonArcher : EnemyKind.Skeleton;
                go.transform.localScale = Vector3.one * foe.kind.scale;
                foreach (var child in go.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 9;
                skeletons.Add(foe);
                foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    var after = renderer.sharedMaterials;
                    var before = renderer.sharedMaterials;
                    for (int i = 0; i < after.Length; ++i)
                    {
                        var m = after[i];
                        if (!m) continue;
                        if (!model.normals.Contains(m))
                        {
                            if (m.HasProperty("_Albedo_Map") && renderer.GetComponentsInParent<Transform>(true).Any(t => t.name == "GM_Weapon"))
                            {
                                if (!beforeCopies.TryGetValue(m, out before[i]))
                                {
                                    var steel = new Material(viewer.legacyBody);
                                    steel.SetTexture("_BaseMap", m.GetTexture("_Albedo_Map"));
                                    steel.SetFloat("_Smoothness", .35f);
                                    beforeCopies[m] = before[i] = steel;
                                }
                            }
                            continue;
                        }
                        var map = m.GetTexture(m.HasProperty("_ColorMap") ? "_ColorMap" : "_BaseMap");
                        if (m.HasProperty("_ColorMap") && !beforeCopies.TryGetValue(m, out before[i]))
                        {
                            var copy = new Material(viewer.legacyBody);
                            copy.SetTexture("_BaseMap", map);
                            beforeCopies[m] = before[i] = copy;
                        }
                        if (!map || !byMap.TryGetValue(map, out after[i]))
                            throw new InvalidOperationException("No Sidekick material for " + item.key + " / " + m.name);
                    }
                    renderer.sharedMaterials = before;
                    Register(renderer, after);
                }
                var animator = go.GetComponentInChildren<Animator>(true);
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var graph = animator.GetComponent<Anim>() ?? animator.gameObject.AddComponent<Anim>();
                var moves = foe.kind.AnimationFor(item.key);
                var idle = Library.AnimClip(moves.legacy ? item.key == "SkeletonArcher" ? "b_idle" : "e_idle" : moves.idle);
                graph.Init(idle, Library.AnimClip(moves.walk), Library.AnimClip(moves.run),
                    moves.walkNatural, moves.runNatural, Array.Empty<AnimationClip>());
                if (!moves.legacy) graph.EnemyRates(moves, foe.kind.speed);
                foe.anim = graph; foe.moves = moves;
                idleGraphs.Add(graph); idleClips.Add(idle);
            }
        }

        void Register(Renderer renderer, Material[] after, bool needsSidekick = true)
        {
            var before = renderer.sharedMaterials;
            for (int i = 0; i < before.Length; i++)
            {
                var material = before[i];
                if (!material) continue;
                if (!beforeCopies.TryGetValue(material, out var copy))
                    beforeCopies[material] = copy = new Material(material);
                before[i] = copy;
            }
            renderer.sharedMaterials = before;
            slots.Add((renderer, before, needsSidekick && !hasShader ? before : after));
        }

        internal IEnumerable<Renderer> Renderers => hero.body.GetComponentsInChildren<Renderer>(true)
            .Concat(slots.Select(s => s.renderer));
        internal void Apply(bool after)
        {
            foreach (var slot in slots)
                if (slot.renderer) slot.renderer.sharedMaterials = after ? slot.after : slot.before;
        }

        internal void FreezeForShots()
        {
            for (int i = 0; i < idleGraphs.Count; i++)
                idleGraphs[i].SampleEnemyPose(0, idleClips[i], .31f + i * .13f);
            hero.body.anim.SampleEnemyPose(-1, Library.AnimClip("l_idle"), .41f);
        }
    }
}
