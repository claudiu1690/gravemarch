using System.Collections.Generic;
using System.Reflection;

/// Gravemarch UI (round 26, brief r26_arena, spec section 3): the Arena's state for the HUD and the pickers.
/// Core A publishes the fields on GameState (ArenaWave, ArenaWaves, ArenaBreak, ArenaBreakLeft, ArenaQueuedPicks,
/// ArenaWagers). They are read by name so the UI builds before and after they land; a missing field reads as "none".
public static class GMArena
{
    public static bool IsArena => GameState.BattleKind == "Arena";
    public static int Wave => Get("ArenaWave", 0);
    public static int Waves { get { int n = Get("ArenaWaves", 0); return n > 0 ? n : 20; } }
    public static bool Break => Get("ArenaBreak", false);
    public static float BreakLeft => Get("ArenaBreakLeft", 0f);
    /// Pickers still to come after the one on screen (0 on the last one).
    public static int QueuedPicks => Get("ArenaQueuedPicks", 0);
    public static List<string> Wagers
    {
        get
        {
            var l = new List<string>();
            if (Field("ArenaWagers")?.GetValue(null) is System.Collections.IEnumerable e) foreach (var o in e) if (o != null) l.Add(o.ToString());
            return l;
        }
    }

    /// Round 27: the Pale Regent's banners (GameState.RegentBanners, RegentBannersBroken; 0 banners outside his battle).
    public static int RegentBanners => Get("RegentBanners", 0);
    public static int RegentBannersBroken => Get("RegentBannersBroken", 0);

    /// Round 30: the Pale Keep's banner-bearers and the Hexed status (Core A; read by name until they land).
    public static bool BearerAlive => Get("BearerAlive", false);
    public static UnityEngine.Vector3 BearerPos { get { var v = Field("BearerPos")?.GetValue(null); return v is UnityEngine.Vector3 p ? p : UnityEngine.Vector3.zero; } }
    public static float NextBearerIn => Get("NextBearerIn", 0f);
    public static bool Hexed => Get("Hexed", false);
    public static float HexedLeft => Get("HexedLeft", 0f);

    /// "1 more card", "2 more cards"; "" when none are queued.
    public static string MoreCards(int n) => n <= 0 ? "" : n == 1 ? "1 more card" : n + " more cards";

    static readonly Dictionary<string, FieldInfo> cache = new();
    static FieldInfo Field(string name)
    {
        if (!cache.TryGetValue(name, out var f)) cache[name] = f = typeof(GameState).GetField(name, BindingFlags.Public | BindingFlags.Static);
        return f;
    }
    static T Get<T>(string name, T fallback)
    {
        var v = Field(name)?.GetValue(null);
        if (v == null) return fallback;
        try { return (T)System.Convert.ChangeType(v, typeof(T)); } catch { return fallback; }
    }
}
