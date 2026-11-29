using System;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMStep8Knight
    {
        // RunUnity exits before the launcher starts either Gate 0 player.
        public static void RenderGate0()
        {
            foreach (var row in Techniques.Clips.Where(row => BuildData.Skill(row.id) != null))
                foreach (var take in row.Candidates)
                    foreach (var key in new[] { take.key, take.then })
                        if (key != null && key != "BodySpin" && !Library.AnimClip(key))
                            throw new InvalidOperationException("Gate 0 missing registered clip " + key);
            if (!Library.AnimClip("k_sprint_F")) throw new InvalidOperationException("Missing sprint");
            Player();
            Debug.Log("[Gate0] player ready");
        }

        public static void Player() => GMCoreBuild.BuildExe(false, "Builds/Player_step8_knight/Gravemarch.exe");
    }
}
