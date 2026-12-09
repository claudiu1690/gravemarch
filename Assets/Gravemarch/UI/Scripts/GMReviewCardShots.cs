#if GM_DEBUG
using System;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;

/// Review fixes, UI lane (2026-12-05): proof only. With -reviewcards <dir>, every level-up screen the bot sees is
/// captured once (frame + every card label to cards.txt), so the upgrade, passive and technique cards can be checked
/// for the new wording and for text overflow. Debug players only; nothing happens without the flag.
internal sealed class GMReviewCardShots : MonoBehaviour
{
    string dir;
    int shots;
    float since = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-reviewcards");
        if (at < 0 || at + 1 >= args.Length) return;
        var go = new GameObject("GMReviewCardShots");
        DontDestroyOnLoad(go);
        go.AddComponent<GMReviewCardShots>().dir = Directory.CreateDirectory(args[at + 1]).FullName;
    }

    void Update()
    {
        if (GameState.Flow != FlowState.LevelUp) { since = -1f; return; }
        if (since < 0f) { since = Time.realtimeSinceStartup; return; }
        if (since == float.MaxValue || Time.realtimeSinceStartup - since < .45f) return;
        since = float.MaxValue;   // one capture per screen
        var root = FindAnyObjectByType<GMUIRoot>();
        if (!root || !root.levelUp) return;
        shots++;
        string name = $"card_{shots:00}";
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
        var labels = root.levelUp.GetComponentsInChildren<TMP_Text>(false)
            .Where(t => !string.IsNullOrWhiteSpace(t.text))
            .Select(t => { t.ForceMeshUpdate(); return $"  [{t.name}] {t.text.Replace('\n', ' ')}" + (t.isTextOverflowing || t.isTextTruncated ? "   <<OVERFLOW>>" : ""); });
        File.AppendAllText(Path.Combine(dir, "cards.txt"), name + "\n" + string.Join("\n", labels) + "\n");
    }
}
#endif
