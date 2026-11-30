#if GM_SANDBOX
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        const string ShieldResource = "KnightSandboxShield";
        MeshFilter shield;
        MeshRenderer shieldRenderer;
        bool shieldRequested = true, shieldUnavailable;
        bool ShieldVisible => shield && shieldRenderer && shieldRenderer.enabled && shield.gameObject.activeInHierarchy;

        void UpdateShield(Hero hero)
        {
            bool show = shieldRequested && Weapons.Current == WeaponType.Sword && hero.body && hero.body.Held;
            if (show && (!shield || !shield.transform.IsChildOf(hero.body.transform)) && !shieldUnavailable)
            {
                var animator = hero.body.animator;
                if (!animator || !animator.isHuman) return;
                var forearm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                if (!forearm) return;
                var prefab = Resources.Load<GameObject>(ShieldResource);
                if (!prefab || !prefab.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh || !prefab.GetComponent<MeshRenderer>())
                {
                    shieldUnavailable = true;
                    Debug.LogError("Knight sandbox shield: missing shield mesh or renderer resource.");
                    return;
                }

                // Like the sword grip, this is a rigid socket on the animated Sidekick rig.
                // Lowerarm_l has -X toward the wrist and the elbow armour socket on +Y.
                if (shield) Destroy(shield.gameObject);
                var instance = Instantiate(prefab, forearm, false);
                instance.name = "Knight Shield";
                instance.layer = hero.body.gameObject.layer;
                instance.transform.localPosition = new Vector3(-.18f, .105f, .006f);
                instance.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 1f, .15f), Vector3.right);
                instance.transform.localScale = Vector3.one * .64f; // 0.65 m tall on the Sidekick rig
                shield = instance.GetComponent<MeshFilter>();
                shieldRenderer = instance.GetComponent<MeshRenderer>();
            }
            if (shield && shield.gameObject.activeSelf != show) shield.gameObject.SetActive(show);
        }
    }
}
#endif
