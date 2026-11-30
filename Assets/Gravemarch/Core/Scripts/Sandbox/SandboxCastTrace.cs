using System.Diagnostics;

namespace Gravemarch.Core
{
    // Conditional calls (including argument evaluation) disappear from every normal player.
    internal static class SandboxCastTrace
    {
        [Conditional("GM_SANDBOX")]
        internal static void FxTiming(string id, string stage, string clip, float clipTime, float clipContact, float speed)
        {
#if GM_SANDBOX
            SandboxArena.Current?.RecordFxTiming(id, stage, clip, clipTime, clipContact, speed);
#endif
        }

        [Conditional("GM_SANDBOX")]
        internal static void Cast(string id)
        {
#if GM_SANDBOX
            SandboxArena.Current?.Record(id, null);
#endif
        }

        [Conditional("GM_SANDBOX")]
        internal static void Skip(string id, string reason, string dequeuedAt = null)
        {
#if GM_SANDBOX
            var arena = SandboxArena.Current;
            arena?.Record(id, reason);
            if (dequeuedAt != null && (id == "rendingflurry" || id == "bonebreaker"))
                arena?.LogEvent(id, "dequeue", dequeuedAt + " | " + reason);
#endif
        }
    }
}
