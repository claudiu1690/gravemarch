using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 26 (the Arena, brief r26_arena "VFX"):
    ///   WaveCue(stairTop, intoField): the wave-start cue where a wave comes up (cold ivory, not red; 1.6 s).
    ///   Mark(curse): the small mark for an active Wager curse, a Sprite for UI to place near the HUD. One plain look for all
    ///   five: a dark disc, a thin cold-violet curse ring and the curse's ivory glyph. Accepts the id or the curse's text.
    public static class GMFxArena
    {
        /// Core A: at the start of each wave, once per stair the wave comes up (on the top step, +Z = into the terrace).
        public static GameObject WaveCue(Vector3 stairTop, Vector3 intoField)
        {
            intoField.y = 0; if (intoField.sqrMagnitude < 1e-4f) intoField = Vector3.forward;
            return FxPool.Play("arena_wave_cue", stairTop, Quaternion.LookRotation(intoField.normalized), 1f, 2f);
        }

        /// The five curse ids (spec section 3, in table order).
        public static readonly string[] Ids = { "faster", "harder", "heal", "elite", "cards" };

        static GMFxWagerMarks lib;
        /// The mark for a curse: its id ("faster", "harder", "heal", "elite", "cards") or the curse's own text. Null if unknown.
        public static Sprite Mark(string curse)
        {
            if (string.IsNullOrEmpty(curse)) return null;
            if (!lib) lib = Resources.Load<GMFxWagerMarks>("GMFxWagerMarks");
            if (!lib) return null;
            string id = IdOf(curse);
            int i = System.Array.IndexOf(Ids, id);
            return i >= 0 && i < lib.marks.Length ? lib.marks[i] : null;
        }

        /// Maps the curse's text (the table's sentences) to its id; ids pass through.
        public static string IdOf(string curse)
        {
            string c = curse.ToLowerInvariant();
            if (System.Array.IndexOf(Ids, c) >= 0) return c;
            if (c.Contains("move faster")) return "faster";
            if (c.Contains("hit harder")) return "harder";
            if (c.Contains("heal half")) return "heal";
            if (c.Contains("more elite")) return "elite";
            if (c.Contains("card")) return "cards";
            return "";
        }
    }
}
