using System;
using System.IO;
using UnityEngine;

namespace Gravemarch.Core
{
    // round 36 (owner note 3): -rolltrace <csv path> samples the hero after movement and animation.
    [DefaultExecutionOrder(1001)]
    public class RollTrace : MonoBehaviour
    {
        StreamWriter writer;
        Hero previousHero;
        Vector3 previousPosition;
        int rows;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-rolltrace");
            if (i < 0 || i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal)) return;
            var go = new GameObject("[RollTrace]");
            DontDestroyOnLoad(go);
            var trace = go.AddComponent<RollTrace>();
            try
            {
                string path = Path.GetFullPath(args[i + 1]);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                trace.writer = new StreamWriter(path, false);
                trace.writer.WriteLine("frame,t,state,speed,x,z,move,invulnerable");
            }
            catch (Exception e)
            {
                Debug.LogError("[RollTrace] Cannot open CSV: " + e.Message);
                Destroy(go);
            }
        }

        void LateUpdate()
        {
            if (writer == null) return;
            var hero = Hero.I;
            if (!hero) { previousHero = null; return; }
            Vector3 position = hero.transform.position;
            Vector3 delta = position - previousPosition;
            delta.y = 0f;
            float dt = Time.deltaTime;
            float speed = previousHero == hero && dt > 0f ? delta.magnitude / dt : 0f;
            previousHero = hero;
            previousPosition = position;
            if (dt <= 0f) return;
            try
            {
                writer.WriteLine(FormattableString.Invariant($"{Time.frameCount},{Time.time:F5},{hero.state},{speed:F5},{position.x:F5},{position.z:F5},{hero.intent.move.magnitude:F5},{(hero.Invulnerable ? 1 : 0)}"));
                if (++rows % 60 == 0) writer.Flush();
            }
            catch (IOException e)
            {
                Debug.LogError("[RollTrace] Cannot write CSV: " + e.Message);
                Close();
            }
        }

        void OnApplicationQuit() => Close();
        void OnDestroy() => Close();
        void Close()
        {
            try { writer?.Dispose(); }
            catch (IOException e) { Debug.LogError("[RollTrace] Cannot close CSV: " + e.Message); }
            writer = null;
        }
    }
}
