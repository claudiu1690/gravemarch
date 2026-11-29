using System.Diagnostics;

namespace Gravemarch.Core
{
    // Conditional calls (including argument evaluation) disappear from every normal player.
    internal static class SandboxCastTrace
    {
        [Conditional("GM_SANDBOX")]
        internal static void Cast(string id)
        {
#if GM_SANDBOX
            SandboxArena.Current?.Record(id, null);
#endif
        }

        [Conditional("GM_SANDBOX")]
        internal static void Skip(string id, string reason)
        {
#if GM_SANDBOX
            SandboxArena.Current?.Record(id, reason);
#endif
        }
    }
}
