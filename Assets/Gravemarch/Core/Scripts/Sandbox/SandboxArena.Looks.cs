#if GM_SANDBOX
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        KnightLooks knightLooks;
        WeaponType? previousWeaponOverride;
        int lookIndex = -1;
        bool knightLookMode;

        string LookLabel => lookIndex >= 0 ? $"Look: {lookIndex + 1} {knightLooks.sets[lookIndex].name}" : "Look unavailable";

        bool StartKnightLookMode()
        {
            knightLookMode = true;
            previousWeaponOverride = Weapons.Override;
            knightLooks = FindAnyObjectByType<KnightLooks>();
            if (!knightLooks || knightLooks.sets == null || knightLooks.sets.Length != 4)
            {
                knightLooks = null;
                status = "Knight looks missing. Use Build Knight Sandbox.";
                Debug.LogError(status);
                return false;
            }
            Weapons.Override = WeaponType.Greatsword;
            return true;
        }

        bool ShowKnightLook(int index)
        {
            var set = knightLooks.sets[index];
            if (!Hero.I.body.ApplyKnightLook(knightLooks, set))
            {
                status = "Greatsword unavailable for " + set.name;
                Debug.LogError(status + " (" + set.swordPath + ")");
                return false;
            }
            lookIndex = index;
            status = "";
            return true;
        }

        static void CloseKnightLeftHand(Hero hero)
        {
            if (hero.state is Hero.State.Free or Hero.State.Attack or Hero.State.Heavy &&
                hero.body && hero.body.animator.TryGetComponent<HandGrip>(out var hand))
                hand.left = 1f;
        }
    }
}
#endif
