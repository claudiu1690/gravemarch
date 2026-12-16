using System;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMDomainWeaponAudit
    {
        public static void Run()
        {
            foreach (string hero in new[] { "knight", "sorcerer", null })
            {
                string prefix = hero switch
                {
                    "knight" => "Your sword hits ",
                    "sorcerer" => "Your Staff Bolts ",
                    _ => "Your weapon hits "
                };
                foreach (Domain domain in BuildData.Domains)
                {
                    string line = DomainRules.Effect(domain, 3, hero);
                    Debug.Log($"[DomainWeaponAudit] {hero ?? "no hero"} / {domain}: {line}");
                    if (!line.StartsWith(prefix, StringComparison.Ordinal))
                        throw new InvalidOperationException($"Wrong weapon description for {domain}: {line}");
                    foreach (string word in new[] { "pays", "Fork", "Line" })
                        if (line.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                            throw new InvalidOperationException($"Found '{word}' in {domain}: {line}");
                }
            }

            float mult = DomainRules.DamageMultiplier(brittle: true, cursed: true, boneBonus: true,
                hexBonus: true, brittleStat: 0f, curseStat: 0f);
            if (!(Mathf.Abs(mult - 1.75f) <= .001f))
                throw new InvalidOperationException($"Expected 1.75 for Curse and Brittle together, got {mult}.");
            Debug.Log($"[DomainWeaponAudit] Passed. Curse and Brittle multiplier = {mult}.");
        }
    }
}
