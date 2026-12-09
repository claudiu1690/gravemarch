using UnityEngine;

namespace Gravemarch.Core
{
    /// Lane B (enemy variants, 2026-12-05): the owned sounds, effects and clips the six variant behaviours use. One asset,
    /// Resources/EnemyVariantAssets, filled by GMVariantsLaneB.BuildAssets. Each behaviour has its own effect and sound
    /// (none is shared with a hero skill or with another variant). Any component field left empty falls back to this.
    public sealed class VariantAssets : ScriptableObject
    {
        [Header("ShieldBlock")] public AudioClip shieldBlockSound; public GameObject shieldBlockFx; public AnimationClip shieldBlockClip;
        [Header("HalberdReach")] public AudioClip halberdSound; public GameObject halberdTipFx; public AnimationClip polearmAttackClip;
        [Header("SentinelWake")] public AudioClip sentinelWakeSound; public GameObject sentinelShardsFx, sentinelDustFx;
        [Header("CoffinRise")] public AudioClip coffinOpenSound; public GameObject coffinSplintersFx;
        [Header("BellToll")] public AudioClip bellTollSound; public GameObject bellDustFx, hasteTrailFx;
        [Header("PyreFire")] public AudioClip pyreIgniteSound; public GameObject pyreFireFx, pyreEmbersFx;

        static VariantAssets cached;
        public static VariantAssets I => cached ? cached : (cached = Resources.Load<VariantAssets>("EnemyVariantAssets"));
    }
}
