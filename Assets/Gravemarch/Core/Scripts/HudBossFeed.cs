using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 40 (Core A seam): publishes GameState.HudBoss for the top HUD's boss bar: the one living captain, warden, lord
    /// or regent (champions are elite captains and stay out, as do banner-bearers). Keeps the same enemy while it lives;
    /// clears when none is left or no battle runs.
    public sealed class HudBossFeed : MonoBehaviour
    {
        Enemy current; int serial = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var go = new GameObject("HudBossFeed") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<HudBossFeed>();
        }

        internal static string Role(Enemy e)
        {
            var k = e ? e.kind : null;
            if (k == null) return null;
            if (k.behaviour == "regent") return "regent";
            if (k.behaviour == "lord") return "lord";
            if (Battle.I && e == Battle.I.Named) return "captain";
            if (MarchRun.Active) return null;
            if (k.warden) return "warden";
            if (k.captain && !k.elite) return "captain";
            return null;
        }

        static bool Live(Enemy e, int life) => e && e.serial == life && e.Alive && !e.inTell && Role(e) != null;

        void LateUpdate()
        {
            if (!Battle.I) { current = null; serial = -1; GameState.HudBoss = (null, null, -1f); return; }
            Battle.I.SampleLordProbeFrame();
            if (!Live(current, serial))
            {
                current = null; serial = -1;
                foreach (var e in Enemy.All)
                    if (e && e.Alive && !e.inTell && Role(e) != null) { current = e; serial = e.serial; break; }
            }
            GameState.HudBoss = current
                ? (Role(current), current.kind.name, current.maxHp > 0 ? Mathf.Clamp01(current.hp / current.maxHp) : 0f)
                : (null, null, -1f);
        }
    }
}
