using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Gravemarch.Core.SorcererFx;

namespace Gravemarch.Core
{
    public partial class HeroBody
    {
        Transform staffAnchor, shaftAnchor;
        Vector3 staffFootLocal, staffSeat;
        GameObject staffGlow, rimGlow, shaftStone, motes, headMotes;
        DomainRune headRune, shaftRune;
        readonly List<Material> staffMaterials = new();
        Coroutine pulse;
        internal Transform StaffAnchor => staffAnchor;
        internal Vector3 StaffTip => staffAnchor ? staffAnchor.position : rightHand.position;
        internal Vector3 StaffFoot => sword ? sword.transform.TransformPoint(staffFootLocal) : transform.position;
        internal int StaffLook { get; private set; }
        internal string StaffName { get; private set; }

        internal void DressSorcerer(int index, DomainRune head, DomainRune shaft, GameObject auditionStaff = null)
        {
            StaffLook = index;
            var cat = SorcererCatalogue.Current;
            DressSorcererModel(cat, cat.looks[index], index, head, shaft, auditionStaff, false);
        }

#if UNITY_EDITOR
        public Vector3 RayHead => StaffTip;
        public Vector3 RayFoot => StaffFoot;
        public void DressGateKnight(KnightLooks art) => ApplyKnightLook(art,art.sets[0]);
        public void DressWizardOption(SorcererCatalogue art, KnightLooks.Set option)
        {
            DressSorcererModel(art, option, 0, null, null, null, true);
        }
#endif

        void DressSorcererModel(SorcererCatalogue cat, KnightLooks.Set set, int index, DomainRune head,
            DomainRune shaft, GameObject auditionStaff, bool option)
        {
            if (pulse != null) StopCoroutine(pulse);
            if (sword) { sword.SetActive(false); Kill(sword); }
            ClearKnightParts();
            staffMaterials.Clear();
            knightSword = null; knightLook = null; knightClosedHelm = false;
            foreach (var slot in new List<Look>(looks.Keys)) ClearGear(slot);
            foreach (var slot in new List<Slot>(equipped.Keys)) Unequip(slot);
            var cloth = set.preset;
            foreach (var part in set.parts)
            {
                bool portraitHair = option && (Code(part.prefab.name) is "FCHR" or "HAIR");
                var bound = Bind(part.prefab, portraitHair ? bodyMat : cloth);
                if (bound) knightParts.Add(bound);
            }
            RefreshVisibility(); ApplyShape();
            sword = Instantiate(auditionStaff ? auditionStaff : set.sword, rightHand, false);
            sword.name = set.name + " staff"; StaffName = set.name; weaponId = "staff";
            if (TryGetComponent<TwoHandGrip>(out var two)) two.enabled = false;
            foreach (var c in sword.GetComponentsInChildren<Collider>()) c.enabled = false;
            var b = HeldBounds(sword);
            staffFootLocal = new Vector3(b.center.x, b.min.y, b.center.z);
            staffSeat = Vector3.Lerp(staffFootLocal, new Vector3(b.center.x, b.max.y, b.center.z), .4f);
            var headPoint = !auditionStaff && cat.hasHeadGem[index] ? cat.headSeats[index] :
                new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, .91f), b.center.z);
            staffAnchor = Anchor("Head socket", headPoint);
            shaftAnchor = Anchor("Shaft socket", staffAnchor.localPosition - Vector3.up * (.25f / sword.transform.lossyScale.y));
            var instances=sword.AddComponent<SorcererMaterialInstances>();
            foreach (var renderer in sword.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = renderer.sharedMaterials;
                var gems = new Material[mats.Length];
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                var gemLayer = new GameObject("Head gem facets");
                gemLayer.transform.SetParent(renderer.transform, false);
                gemLayer.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var gemRenderer = gemLayer.AddComponent<MeshRenderer>();
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (!src || !SorcererCatalogue.Atlas(src)) continue;
                    var gem = new Material(cat.staffGemShader) { name = src.name + " socket overlay" };
                    gem.SetTexture("_MainTex", SorcererCatalogue.Atlas(src));
                    gem.SetFloat("_GemMask",1);
                    gems[i] = gem;
                    staffMaterials.Add(gem);
                    instances.Keep(gem);
                }
                gemRenderer.sharedMaterials = gems;
                gemRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            SeatStaff(set);
            if (option)
            {
                foreach (var mat in staffMaterials)
                {
                    mat.SetColor("_Gem", RGB(0x1F6F60));
                    mat.SetColor("_Edge", RGB(0x1F6F60));
                }
                return;
            }
            shaftStone = new GameObject("Shaft rune stone");
            shaftStone.transform.SetParent(shaftAnchor,false);
            shaftStone.AddComponent<MeshFilter>().sharedMesh = cat.socketMesh;
            shaftStone.transform.localScale = Vector3.one * (.03f / Mathf.Abs(shaftAnchor.lossyScale.x));
            var stoneMat = new Material(cat.staffGemShader);
            stoneMat.SetFloat("_GemOnly",1);
            instances.Keep(stoneMat);
            shaftStone.AddComponent<MeshRenderer>().sharedMaterial = stoneMat;
            if (!auditionStaff && !cat.hasHeadGem[index])
            {
                var top = Instantiate(shaftStone, staffAnchor, false);
                top.transform.localPosition = Vector3.zero;
                var topMat = new Material(stoneMat);
                staffMaterials.Add(topMat); instances.Keep(topMat);
                foreach (var r in top.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = topMat;
            }
            staffGlow = rimGlow = motes = headMotes = null;
            SetStaffRunes(head, shaft);
            SetLayer(gameObject.layer);

            Transform Anchor(string label, Vector3 position)
            {
                var t = new GameObject(label).transform;
                t.SetParent(sword.transform, false); t.localPosition = position; return t;
            }
        }

        public void SeatRay(KnightLooks.Set set,SorcererCatalogue art,Vector3 aim,float seconds,float weight=1)
        {
            if (!sword || aim.sqrMagnitude < .01f) return;
            aim.Normalize();
            if(weight<1) SeatStaff(set);
            var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            float yaw=Vector3.SignedAngle(transform.forward,aim,Vector3.up);
            spine.rotation=Quaternion.AngleAxis(Mathf.Clamp(yaw,-50,50)*weight,Vector3.up)*spine.rotation;
            spine.Rotate(transform.right,weight*(-3+.5f*Mathf.Sin(seconds*24*Mathf.PI)),Space.World);
            for(int i=0;i<art.gripBones.Length;i++)
            {
                var finger=animator.GetBoneTransform(art.gripBones[i]);
                finger.localRotation=Quaternion.Slerp(finger.localRotation,art.gripRotations[i],weight);
            }
            var mount=sword.transform;
            // Seat the actual head socket (also on crooked wood) on the beam line.
            var correction=Quaternion.FromToRotation(StaffTip-mount.TransformPoint(staffSeat),aim);
            mount.rotation=Quaternion.Slerp(Quaternion.identity,correction,weight)*mount.rotation;
            var grip = rightHand.TransformPoint(set.rightPalm);
            mount.position+=grip-mount.TransformPoint(staffSeat);
            var palm = leftHand.TransformPoint(set.leftPalm);
            // The off hand grips the forward part of the pole. Keep its authored hand rotation.
            float gap=Mathf.Clamp(Vector3.Dot(palm-grip,aim),.18f,.48f);
            var target=grip+aim*gap-leftHand.TransformVector(set.leftPalm);
            var wrist=leftHand.rotation;
            SolveStaffArm(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm),
                animator.GetBoneTransform(HumanBodyBones.LeftLowerArm),leftHand,Vector3.Lerp(leftHand.position,target,weight),transform.up,transform.right);
            leftHand.rotation=wrist;
        }
        static void SolveStaffArm(Transform upper,Transform lower,Transform left,Vector3 t,Vector3 up,Vector3 right)
        {
            Vector3 a = upper.position, b = lower.position, c = left.position;
            float lab = (b - a).magnitude, lbc = (c - b).magnitude;
            Vector3 at = t - a; float lat = Mathf.Clamp(at.magnitude, 0.02f, lab + lbc - 0.002f);
            Vector3 dir = at.sqrMagnitude > 1e-6f ? at.normalized : (c - a).normalized;
            Vector3 bp = b - a;
            Vector3 perp = bp - dir * Vector3.Dot(bp, dir);
            if (perp.sqrMagnitude < 1e-6f)
            {
                perp = Vector3.Cross(dir, up);
                if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(dir, right);
            }
            perp.Normalize();
            float x = (lab * lab - lbc * lbc + lat * lat) / (2f * lat);
            float h = Mathf.Sqrt(Mathf.Max(0f, lab * lab - x * x));
            Vector3 elbow = a + dir * x + perp * h;
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(left.position - lower.position, t - lower.position) * lower.rotation;
        }

        internal void SeatStaff(KnightLooks.Set set)
        {
            if (!staffAnchor || !sword) return;
            Vector3 up = (Vector3.up + transform.right * .20f).normalized;
            var mount = sword.transform;
            mount.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, up), up);
            var palm = rightHand.TransformPoint(set.rightPalm);
            mount.position += palm - mount.TransformPoint(staffSeat);
            float floor = transform.position.y + .035f;
            if (StaffFoot.y < floor)
            {
                mount.position += up * Mathf.Min(.10f, (floor - StaffFoot.y) / up.y);
                var below = StaffFoot - palm;
                if (StaffFoot.y < floor && below.sqrMagnitude > .0001f)
                {
                    float angle = Mathf.Acos(Mathf.Clamp01((palm.y - floor) / below.magnitude)) * Mathf.Rad2Deg - Vector3.Angle(-below, Vector3.up);
                    mount.RotateAround(palm, transform.right, Mathf.Max(0, angle));
                }
            }
        }

        internal void SetStaffRunes(DomainRune head, DomainRune shaft)
        {
            headRune = head; shaftRune = shaft;
            if (!staffAnchor) return;
            if (pulse != null) { StopCoroutine(pulse); pulse = null; }
            foreach (var old in new[] { staffGlow, rimGlow, motes, headMotes }) if (old) { old.SetActive(false); Kill(old); }
            var ink = Palette(head);
            foreach (var mat in staffMaterials)
            {
                mat.SetColor("_Gem", head != null ? ink.body : RGB(0x1F6F60));
                mat.SetColor("_Edge", head != null ? ink.body : RGB(0x1F6F60));

            }
            shaftStone.SetActive(shaft != null);
            if (shaft != null)
            {
                var stone = shaftStone.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                var colour = Palette(shaft).body * (shaft.Grade == RuneGrade.Lesser ? .55f : 1);
                stone.SetColor("_Gem", colour);
                stone.SetColor("_Edge", colour);

            }
            float size = head == null ? .6f : .6f + .2f * (int)head.Grade;
            rimGlow = head != null && shaft != null ? StaffFx("staff.glow", staffAnchor, size * 1.08f, shaft) : null;
            staffGlow = StaffFx("staff.glow", staffAnchor, size, head);
            if (staffGlow) staffGlow.SetActive(head != null);
            var motecolor = shaft ?? head;
            motes = shaft?.Grade == RuneGrade.Grand ? StaffFx("staff.motes", shaftAnchor, .6f, motecolor) : null;
            headMotes = head?.Grade == RuneGrade.Grand ? StaffFx("staff.motes", staffAnchor, .6f, motecolor) : null;
        }

        GameObject StaffFx(string key, Transform anchor, float scale, DomainRune rune)
        {
            var go = Play(key, anchor.position, transform.forward, 0, anchor, scale, rune);
            if (go) foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
            return go;
        }

        internal static void AnimateStaffPreview(GameObject model)
        {
            if (!model) return;
            foreach (var particles in model.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particles.main;
                main.useUnscaledTime = true;
            }
        }

        internal void PulseStaff()
        {
            if (!staffGlow) return;
            if (pulse != null) StopCoroutine(pulse);
            pulse = StartCoroutine(Pulse());
        }
        IEnumerator Pulse()
        {
            staffGlow.SetActive(true);
            foreach (var ps in staffGlow.GetComponentsInChildren<ParticleSystem>())
                if (!ps.isPlaying) ps.Play(false);
            float rest = headRune == null ? .6f : .6f + .2f * (int)headRune.Grade;
            staffGlow.transform.localScale = Vector3.one * 1.6f;
            if (rimGlow) rimGlow.transform.localScale = Vector3.one * 1.67f;
            yield return new WaitForSeconds(.08f);
            staffGlow.transform.localScale = Vector3.one * rest;
            if (rimGlow) rimGlow.transform.localScale = Vector3.one * (rest * 1.08f);
            staffGlow.SetActive(headRune != null); pulse = null;
        }
    }
}
