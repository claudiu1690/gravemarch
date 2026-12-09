using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.FX;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Owns the equipped geometry and attached FX of one pooled body.
    public sealed class EnemyWeapons : MonoBehaviour
    {
        public const string WeaponName = "GM_Weapon";
        public const string ShieldPrefix = "GM_Extra_SM_Wep_Shield_";

        sealed class Slot
        {
            public readonly MeshFilter filter;
            public readonly MeshRenderer renderer;
            public readonly EnemyWeaponLibrary.Seat original;
            EnemyWeaponLibrary.Seat equipped;
            public EnemyWeaponLibrary.Seat Seat => equipped;

            public Slot(MeshRenderer renderer)
            {
                this.renderer = renderer;
                filter = renderer.GetComponent<MeshFilter>();
                var t = renderer.transform;
                original = equipped = new EnemyWeaponLibrary.Seat
                {
                    mesh = filter.sharedMesh, materials = renderer.sharedMaterials,
                    position = t.localPosition, rotation = t.localRotation, scale = t.localScale
                };
            }

            public void Equip(EnemyWeaponLibrary.Seat seat)
            {
                seat ??= original;
                if (seat == equipped) return;
                equipped = seat;
                var t = renderer.transform;
                t.SetLocalPositionAndRotation(seat.position, seat.rotation);
                t.localScale = seat.scale;
                filter.sharedMesh = seat.mesh;
                renderer.sharedMaterials = seat.materials;
                // Enemy caches these draws across lives. They are children of the source renderer.
                RefreshOverlay(t.Find("Weapon tell overlay"), seat.mesh);
                RefreshOverlay(t.Find("Frost overlay"), seat.mesh);
                RefreshOverlay(t.Find("Ash dissolve"), seat.mesh);
            }

            static void RefreshOverlay(Transform child, Mesh mesh)
            {
                if (!child || !child.TryGetComponent<MeshFilter>(out var filter)) return;
                filter.sharedMesh = mesh;
                if (!mesh || !child.TryGetComponent<MeshRenderer>(out var draw)) return;
                var material = draw.sharedMaterial;
                var layers = new Material[mesh.subMeshCount];
                Array.Fill(layers, material);
                draw.sharedMaterials = layers;
            }
        }

        Slot weapon, shield;
        EnemyWeaponLibrary.Body body;
        Transform weaponRoot, rightHand, leftHand, gripAxis;
        Renderer[] bow;
        Enemy amberTrimEnemy;
        readonly Dictionary<GameObject, GameObject> effects = new();
        GameObject effect;
        bool alternate;
        bool trimmedBow;

        public static Transform FindWeapon(GameObject root) => root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == WeaponName);

        public static Transform FindShield(GameObject root) => root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name.StartsWith(ShieldPrefix, StringComparison.Ordinal));

        public static MeshRenderer RigidRenderer(Transform root)
        {
            if (!root) return null;
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            return renderers.Length == 1 && renderers[0].TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh
                ? renderers[0] : null;
        }

        public static EnemyWeapons Install(GameObject root, Animator animator, EnemyWeaponLibrary.Body body)
        {
            var mount = FindWeapon(root);
            var hand = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (!mount && (!hand || body?.weapons?.Length is not > 0))
            {
                var bowMount = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Bow");
                if (!bowMount) return null;
                var archer = root.AddComponent<EnemyWeapons>();
                archer.bow = bowMount.GetComponentsInChildren<Renderer>(true);
                return archer;
            }
            var renderer = RigidRenderer(mount);
            if (!mount)
            {
                // An originally unarmed body gets one reusable renderer. Its original seat has an empty mesh.
                mount = new GameObject(WeaponName) { layer = hand.gameObject.layer }.transform;
                mount.SetParent(hand, false);
                mount.gameObject.AddComponent<MeshFilter>();
                renderer = mount.gameObject.AddComponent<MeshRenderer>();
            }
            var shieldRenderer = body?.shields?.Length > 0 ? RigidRenderer(FindShield(root)) : null;
            var bindings = root.AddComponent<EnemyWeapons>();
            bindings.body = body;
            bindings.weaponRoot = mount;
            bindings.rightHand = hand;
            bindings.leftHand = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            if (renderer) bindings.weapon = new Slot(renderer);
            if (shieldRenderer) bindings.shield = new Slot(shieldRenderer);
            bindings.enabled = false;
            return bindings;
        }

        static int Pick(uint serial, int count) => (int)(serial % (uint)(count + 1)) - 1;

        internal void Spawn(Enemy enemy, EnemyWeaponLibrary library, bool storm, Domain? field, bool demon)
        {
            uint serial = (uint)enemy.serial;
            Equip(Pick(serial, body?.weapons?.Length ?? 0), Pick(serial / 3, body?.shields?.Length ?? 0));
            RefreshGrip(enemy.grip2, enemy.anim.GetComponent<Animator>(), enemy.model.key);

            var kind = enemy.kind;
            if (kind.behaviour is "lord" or "regent" || kind.id == "oathbearer") return;
            bool special = kind.captain || kind.elite;
            if (library)
            {
                var source = special ? library.fire : demon || kind.id != "armoured" ? null : field switch
                {
                    Domain.Bone => library.bone,
                    Domain.Frost => library.frost,
                    _ => null,
                };
                if (source) AttachEffect(source, special ? .85f : .38f, source == library.frost, source == library.bone);
            }

            if (storm && !special && !kind.boss)
            {
                if (HasWeapon && GMFxDrive.AddStormTrim(enemy.weapon)) enemy.trimmed = true;
                if (bow != null) trimmedBow = GMFxDrive.AddStormTrim(bow);
            }
            // Horde installs rank trim on the first visible frame. Use its amber material for
            // these caster weapons so the violet elite overlay cannot recolour the shipped atlas.
            amberTrimEnemy = kind.elite && body?.weapons?.Length > 0 && HasWeapon ? enemy : null;
            enabled = amberTrimEnemy;
        }

        void LateUpdate()
        {
            if (!amberTrimEnemy || !amberTrimEnemy.rankTried) return;
            if (amberTrimEnemy.trimmed) GMFxDrive.AddWeaponTrim(amberTrimEnemy.weapon, "captain");
            amberTrimEnemy = null;
            enabled = false;
        }

        public void Equip(int weaponIndex, int shieldIndex)
        {
            alternate = weaponIndex >= 0 && weaponIndex < (body?.weapons?.Length ?? 0);
            weapon?.Equip(alternate ? body.weapons[weaponIndex] : null);
            shield?.Equip(shieldIndex >= 0 && shieldIndex < body.shields.Length ? body.shields[shieldIndex] : null);
        }

        public static bool TwoHanded(string key) => key == "V_H11" || VariantRoster.TwoHanded(key);
        public static R36AnimSet AnimationFor(EnemyKind kind, string key) => key switch
        {
            "V_H11" => EnemyKind.PaleWarden.AnimationFor(key), // the Legionary's two-handed sword uses the existing two-hand clips
            "V_H20" => EnemyKind.CinderCaptain.AnimationFor(key), // the named Slayer keeps its heavy one-hand motions
            _ => kind.AnimationFor(key),
        };

        public void RefreshGrip(TwoHandGrip grip, Animator animator, string key)
        {
            if (!grip || !rightHand || !leftHand || !TwoHanded(key)) return;
            grip.gap = key == "V_H11" ? .16f : VariantRoster.GripGap(key);
            if (!alternate || weapon == null || !weapon.filter.sharedMesh)
            {
                grip.Set(weaponRoot, rightHand, leftHand, animator);
                return;
            }

            // Some pack polearms are modelled on X or Z. Give the left-hand solve a shaft axis in the hand's frame.
            if (!gripAxis)
            {
                gripAxis = new GameObject("Weapon grip axis").transform;
                gripAxis.gameObject.layer = rightHand.gameObject.layer;
                gripAxis.SetParent(rightHand, false);
            }
            Vector3 head = HeadPoint(weapon.filter, rightHand.position, weapon.Seat, out var shaftDirection);
            var toHead = weapon.filter.transform.TransformVector(shaftDirection).normalized;
            var shaftGrip = weapon.Seat.headDirection.sqrMagnitude > 0f
                ? weapon.filter.transform.TransformPoint(weapon.Seat.grip)
                : Vector3.ProjectOnPlane(head - rightHand.position, toHead) + rightHand.position;
            gripAxis.SetPositionAndRotation(shaftGrip, Quaternion.FromToRotation(Vector3.up, toHead));
            grip.Set(gripAxis, rightHand, leftHand, animator);
            grip.SetSeat(Vector3.zero, Vector3.zero, grip.gap);
        }

        bool HasWeapon => weapon != null ? weapon.filter.sharedMesh != null : weaponRoot;

        static Vector3 HeadPoint(MeshFilter filter, Vector3 hand, EnemyWeaponLibrary.Seat seat, out Vector3 direction)
        {
            var bounds = filter.sharedMesh.bounds;
            if (seat != null && seat.headDirection.sqrMagnitude > 0f)
            {
                direction = seat.headDirection;
                var span = Vector3.Dot(bounds.center - seat.grip, direction) +
                    Vector3.Dot(bounds.extents, new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z)));
                return filter.transform.TransformPoint(seat.grip + direction * (.78f * span));
            }
            var size = bounds.size;
            int axis = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
            float grip = filter.transform.InverseTransformPoint(hand)[axis];
            float low = bounds.min[axis], high = bounds.max[axis];
            float tip = high - grip >= grip - low ? high : low;
            direction = Vector3.zero;
            direction[axis] = Mathf.Sign(tip - grip);
            var point = bounds.center;
            point[axis] = Mathf.Lerp(grip, tip, .78f);
            return filter.transform.TransformPoint(point);
        }

        public void AttachEffect(GameObject source, float scale, bool frost = false, bool bone = false)
        {
            HideEffect();
            if (!source || !HasWeapon || !rightHand) return;
            var filter = weapon?.filter ?? weaponRoot.GetComponentInChildren<MeshFilter>();
            if (!filter || !filter.sharedMesh) return;
            if (!effects.TryGetValue(source, out effect))
            {
                effect = Instantiate(source, weaponRoot, false);
                effect.SetActive(false);
                foreach (var light in effect.GetComponentsInChildren<Light>(true)) light.enabled = false;
                foreach (var ps in effect.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    main.loop = true;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.maxParticles = Mathf.Min(main.maxParticles, 20);
                    // This blue fire also ships as a large environmental emitter. Keep its weapon instance moving and small.
                    if (frost)
                    {
                        main.startLifetimeMultiplier = Mathf.Min(main.startLifetimeMultiplier, .8f);
                        var emission = ps.emission;
                        emission.rateOverTimeMultiplier = Mathf.Min(emission.rateOverTimeMultiplier, 14f);
                    }
                    if (bone)
                    {
                        // The falling-dust prefab is an environment emitter. Keep its dust on the weapon head.
                        main.startLifetimeMultiplier = Mathf.Min(main.startLifetimeMultiplier, .35f);
                        main.startSizeMultiplier *= .18f;
                        main.startSpeedMultiplier *= .2f;
                        var shape = ps.shape;
                        shape.scale *= .25f;
                        var emission = ps.emission;
                        emission.rateOverTimeMultiplier = Mathf.Min(emission.rateOverTimeMultiplier, 8f);
                    }
                }
                effects.Add(source, effect);
            }
            effect.transform.localPosition = weaponRoot.InverseTransformPoint(HeadPoint(filter, rightHand.position, weapon?.Seat, out _));
            Vector3 parentScale = weaponRoot.lossyScale;
            effect.transform.localScale = Vector3.Scale(source.transform.localScale * scale, new Vector3(
                1f / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
                1f / Mathf.Max(.001f, Mathf.Abs(parentScale.y)),
                1f / Mathf.Max(.001f, Mathf.Abs(parentScale.z))));
        }

        public void ShowEffect(bool show)
        {
            if (effect && effect.activeSelf != show) effect.SetActive(show);
        }

        internal void HideEffect()
        {
            ShowEffect(false);
            effect = null;
            amberTrimEnemy = null;
            enabled = false;
            if (trimmedBow) { GMFxDrive.RemoveWeaponTrim(bow); trimmedBow = false; }
        }
    }
}
