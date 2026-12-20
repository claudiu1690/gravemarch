// Owner: stream B (Deeds + Setups, round B3, 18 Dec). Dressing a setup's own look (SetupLooks): the Sorcerer's robe parts
// with their recoloured colour maps (a property block over the shipped Synty material, as the Knight looks do), and an
// optional static attachment (the Dungeon Realms bone shoulder) parented to a bone. The Knight's setup looks go through
// ApplyKnightLook unchanged (KnightLooks.Part.colourMapOverride already carries the maps).
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class HeroBody
    {
        readonly List<GameObject> setupProps = new();

        /// The setup look worn now ("rimebound", "bonereader/wings"), or null when the body wears a Lord look.
        internal string WornSetupLook { get; private set; }

        internal void MarkSetupLook(string id) => WornSetupLook = id;

        // Public views for the editor assembly (SetupLooksBuild renders): the runtime members above are internal.
        public string SetupLookWorn => WornSetupLook;
        public string StaffShownName => StaffName;
        public void SeatStaffAt(KnightLooks.Set set) => SeatStaff(set);

#if GM_SANDBOX
        /// Sandbox only: turns the static attachment about the bone's up axis (the showroom's review key).
        internal static float PropYawTune;
#endif

        /// The Sorcerer in a setup look: the look's parts on the Lord look's staff (staffIndex: its measured grip, so
        /// SorcererCombat seats the staff and the ray from the same Lord set as before).
        internal bool DressSorcererSetup(KnightLooks.Set set, int staffIndex, DomainRune head, DomainRune shaft, bool preview,
            SetupLooksCatalogue.Entry entry)
        {
            var cat = SorcererCatalogue.Current;
            if (!cat || set == null || !set.preset || !set.sword || cat.looks == null || staffIndex < 0 || staffIndex >= cat.looks.Length)
                return false;
            foreach (var part in set.parts)
                if (part == null || !part.prefab) return false;
            StaffLook = staffIndex;
            DressSorcererModel(cat, set, staffIndex, head, shaft, null, false, preview);
            TintSetupParts(set);
            WearSetupProps(entry);
            return true;
        }

        /// Each bound part takes its recoloured map (hair and beard keep their own material and colours).
        void TintSetupParts(KnightLooks.Set set)
        {
            var maps = new Dictionary<string, Texture2D>();
            foreach (var part in set.parts)
                if (part != null && part.prefab && part.colourMapOverride) maps[part.prefab.name] = part.colourMapOverride;
            if (maps.Count == 0) return;
            var block = new MaterialPropertyBlock();
            foreach (var renderer in knightParts)
            {
                if (!renderer || !maps.TryGetValue(renderer.gameObject.name, out var map)) continue;
                renderer.GetPropertyBlock(block);
                block.SetTexture("_ColorMap", map);
                renderer.SetPropertyBlock(block);
            }
        }

        /// The look's static attachment, if any, on its bone (kept by the bone through every swing and cast).
        internal void WearSetupProps(SetupLooksCatalogue.Entry entry)
        {
            ClearSetupProps();
            FoldBack(entry);
            if (entry == null || !entry.prop || !animator) return;
            var bone = animator.GetBoneTransform(entry.propBone);
            bool left = entry.propBone is HumanBodyBones.LeftShoulder or HumanBodyBones.LeftUpperArm;
            var joint = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            if (!bone) bone = joint;
            if (!bone || !joint) return;
            var root = transform;
            var prop = Instantiate(entry.prop, root, false);
            prop.name = entry.prop.name;
            foreach (var collider in prop.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                Kill(collider);
            }
            prop.transform.localScale = entry.prop.transform.localScale * Mathf.Max(.1f, entry.propScale);
            // Lift: x outward from the body, y up, z forward, in the hero's frame, from the shoulder joint.
            Vector3 outward = left ? -root.right : root.right;
            prop.transform.position = joint.position + outward * entry.propLift.x + root.up * entry.propLift.y + root.forward * entry.propLift.z;
            var euler = entry.propEuler;
#if GM_SANDBOX
            euler.y += PropYawTune;
#endif
            if (!left) euler = new Vector3(euler.x, -euler.y, -euler.z);
            prop.transform.rotation = root.rotation * Quaternion.Euler(euler);
            prop.transform.SetParent(bone, true);
            setupProps.Add(prop);
            SetLayer(gameObject.layer);
        }

        // The wing roots as bound (Ensure adds them on the first wing part), to put back when another look is dressed.
        readonly Dictionary<Transform, (Quaternion rotation, Vector3 scale)> foldedBack = new();
        static readonly (string bone, float side)[] WingRoots = { ("abac_dyn_01_l", -1f), ("abac_dyn_01_r", 1f) };

        /// Scales the wing roots and turns them back about the hero's up axis (left wing -fold, right wing +fold: the
        /// tips go behind the hero, never across the chest or the sword arm).
        void FoldBack(SetupLooksCatalogue.Entry entry)
        {
            if (entry == null || (Mathf.Abs(entry.backScale - 1f) < .001f && Mathf.Abs(entry.backFold) < .01f)) return;
            foreach (var (name, side) in WingRoots)
            {
                if (!bones.TryGetValue(name, out var bone) || !bone) continue;
                if (!foldedBack.ContainsKey(bone)) foldedBack[bone] = (bone.localRotation, bone.localScale);
                var (rotation, scale) = foldedBack[bone];
                bone.localRotation = rotation;
                bone.localScale = scale * Mathf.Max(.2f, entry.backScale);
                // The hero's up axis in the parent's (backAttach) frame, from the bind pose, so the fold does not depend on
                // the pose the hero is in when dressed. Positive turns clockwise seen from above: right wing back.
                if (BindUp(bone.parent) is Vector3 up)
                    bone.localRotation = Quaternion.AngleAxis(side * entry.backFold, up) * rotation;
            }
        }

        /// The character's up direction in that bone's own frame, from the bind pose of any part skinned to it.
        Vector3? BindUp(Transform bone)
        {
            if (!bone) return null;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = r.sharedMesh;
                var skin = r.bones;
                if (!mesh || skin == null) continue;
                var bind = mesh.bindposes;
                int at = -1, head = -1, pelvis = -1;
                for (int i = 0; i < skin.Length && i < bind.Length; i++)
                {
                    if (!skin[i]) continue;
                    if (skin[i] == bone) at = i;
                    else if (skin[i].name == "head") head = i;
                    else if (skin[i].name == "pelvis") pelvis = i;
                }
                if (at < 0) continue;
                // Up in mesh space: pelvis to head at bind (the part's own axes, whatever its import rotation).
                var meshUp = Vector3.up;
                if (head >= 0 && pelvis >= 0)
                {
                    var rise = (Vector3)bind[head].inverse.GetColumn(3) - (Vector3)bind[pelvis].inverse.GetColumn(3);
                    if (rise.sqrMagnitude > 1e-6f) meshUp = rise.normalized;
                }
                var up = bind[at].MultiplyVector(meshUp);
                if (up.sqrMagnitude > 1e-6f) return up.normalized;
            }
            // No part skinned to it: the hero's up as it stands now.
            var now = bone.InverseTransformDirection(transform.up);
            return now.sqrMagnitude > 1e-6f ? (Vector3?)now.normalized : null;
        }

        void UnfoldBack()
        {
            foreach (var pair in foldedBack)
                if (pair.Key)
                {
                    pair.Key.localRotation = pair.Value.rotation;
                    pair.Key.localScale = pair.Value.scale;
                }
            foldedBack.Clear();
        }

        void ClearSetupProps()
        {
            UnfoldBack();
            foreach (var prop in setupProps)
            {
                if (!prop) continue;
                prop.SetActive(false);
                Kill(prop);
            }
            setupProps.Clear();
        }
    }
}
