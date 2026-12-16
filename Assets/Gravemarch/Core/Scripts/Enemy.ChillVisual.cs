using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Enemy
    {
        const float PatchGrow = .25f, PatchErode = .4f;
        const float FreezeSnap = .12f, SkinThaw = .3f, FootingThaw = .2f;
        static readonly int FrostOpacity = Shader.PropertyToID("_Amount"), FrostWash = Shader.PropertyToID("_WashColor"),
            FrostCrust = Shader.PropertyToID("_CrustColor"), FrostShade = Shader.PropertyToID("_CrustShade"),
            FrostTop = Shader.PropertyToID("_TopAt"), FrostRim = Shader.PropertyToID("_RimColor"),
            FrostRimAt = Shader.PropertyToID("_RimAt"), FrostRimSoft = Shader.PropertyToID("_RimSoft");

        int patchCell;
        float patchYaw, patchFrom, patchTarget, patchChanged, nextBreath;
        float freezeStarted, freezeStamp, thawStarted, frozenFooting, frozenSkin, frozenRim;
        float lastFrostAmount = -1f, lastFrostRim = -1f;
        bool drawingFreeze, thawing;

        internal static int FreezeThreshold => Battle.Build != null && Battle.Build.Dominion(Domain.Frost, 3)
            ? DomainRules.DeepChill : DomainRules.FreezeStacks;

        void ResetChillVisual()
        {
            patchFrom = patchTarget = nextBreath = 0f;
            drawingFreeze = thawing = false;
            // Stable variation for each pooled life, independent of the gameplay RNG.
            uint variation = unchecked((uint)serial * 747796405u + 2891336453u);
            variation = unchecked((variation ^ (variation >> 16)) * 2246822519u);
            patchCell = (int)(variation >> 30);
            patchYaw = (variation & 65535) * (360f / 65536f);
        }

        internal void SetCombatMaterial(int look) => SetMat(look, curFrost);

        internal void DrawChill(Horde horde, float now, int freezeAt)
        {
            if (hidden) return;
            bool frozen = now < frozenUntil;
            if (frozen && (!drawingFreeze || freezeStamp != frozeAt))
            {
                drawingFreeze = true;
                thawing = false;
                freezeStamp = frozeAt;
                freezeStarted = now;
                patchFrom = patchTarget = nextBreath = 0f;
                horde.FreezeChips(Pos + Vector3.up * (.95f * scaleMul));
            }

            if (frozen)
            {
                float age = now - freezeStarted;
                frozenSkin = Mathf.Clamp01(age / FreezeSnap);
                frozenRim = Mathf.Lerp(1f, .65f, Mathf.Clamp01((age - FreezeSnap) / .1f));
                DrawFrozenSkin(frozenSkin, frozenRim);
                float growth = Mathf.Clamp01(age / .1f);
                // Brief overshoot within the rise, settling at full size after 0.1 s.
                frozenFooting = growth < .8f ? Mathf.Lerp(0f, 1.08f, growth / .8f)
                    : Mathf.Lerp(1.08f, 1f, (growth - .8f) / .2f);
                horde.IceFooting(Pos, patchYaw, BodyScale * frozenFooting);
                return;
            }

            if (drawingFreeze)
            {
                drawingFreeze = false;
                thawing = true;
                thawStarted = now;
            }
            if (thawing)
            {
                float age = now - thawStarted;
                DrawFrozenSkin(frozenSkin * Mathf.Clamp01(1f - age / SkinThaw), frozenRim);
                float footing = Mathf.Clamp01(1f - age / FootingThaw);
                if (footing > 0f)
                    horde.IceFooting(Pos - Vector3.up * (.18f * BodyScale * (1f - footing)),
                        patchYaw, BodyScale * frozenFooting * footing);
                thawing = age < SkinThaw;
            }

            DrawRime(horde, now, freezeAt);
        }

        void DrawFrozenSkin(float amount, float rim)
        {
            if (drawingFreeze || amount > 0f)
            {
                SetMat(curMat, true);
                FrostAmount(amount, rim);
            }
            else SetMat(curMat);
        }

        void DrawRime(Horde horde, float now, int freezeAt)
        {
            bool chilled = chill > 0 && now < chillUntil;
            if (!chilled && patchTarget == 0f && patchFrom == 0f) return;

            int missing = freezeAt - chill;
            float target = chilled ? (missing >= 3 ? .5f : missing == 2 ? .7f : .9f) : 0f;
            if (target != patchTarget)
            {
                patchFrom = PatchSide(now);
                patchTarget = target;
                patchChanged = now;
            }

            float erosion = chilled ? 1f : Mathf.Clamp01(1f - (now - patchChanged) / PatchErode);
            if (erosion > 0f)
                horde.RimePatch(patchCell, Pos, patchYaw, PatchSide(now) * BodyScale, erosion);
            else patchFrom = 0f;

            if (chilled && missing == 1 && (kind.captain || kind.elite || kind.boss))
            {
                if (now < nextBreath) return;
                nextBreath = now + .9f;
                horde.ColdBreath(headBone ? headBone.position : Pos + Vector3.up * (1.7f * scaleMul));
            }
            else nextBreath = 0f;
        }

        float PatchSide(float now) => patchTarget == 0f ? patchFrom
            : Mathf.Lerp(patchFrom, patchTarget, Mathf.Clamp01((now - patchChanged) / PatchGrow));

        internal void FrostAmount(float amount, float rim = .65f)
        {
            if (!curFrost || frostDraws == null || amount == lastFrostAmount && rim == lastFrostRim) return;
            lastFrostAmount = amount;
            lastFrostRim = rim;
            overlayBlock ??= new MaterialPropertyBlock();
            overlayBlock.Clear();
            overlayBlock.SetFloat(FrostOpacity, amount);
            overlayBlock.SetColor(FrostWash, new Color32(194, 230, 255, 66));
            overlayBlock.SetColor(FrostCrust, new Color32(228, 243, 255, 230));
            overlayBlock.SetColor(FrostShade, new Color32(156, 198, 235, 255));
            overlayBlock.SetFloat(FrostTop, .45f);
            overlayBlock.SetColor(FrostRim, new Color(194f / 255, 235f / 255, 1f, rim));
            overlayBlock.SetFloat(FrostRimAt, .55f);
            overlayBlock.SetFloat(FrostRimSoft, .22f);
            foreach (var draw in frostDraws)
                if (draw) draw.SetPropertyBlock(overlayBlock);
        }
    }
}
