using UnityEngine;

namespace AblatorDecals
{
    // 1.12.2 reentry char curve (pure, SelfCheck): exactly 0 on faces that never faced the flow and on shields that never heated;
    // ~33 % lighter than 1.12.1 after one Kerbin reentry (u ~ 0.08), still saturating after 3+ reentries.
    public static class ReentryWeathering
    {
        public const float LeewardCutoff = 0.05f, FullWindward = 0.45f, StagnationBoost = 0.12f;
        public const float Gain = 3.4f, Exponent = 0.62f;      // 1.12.1: 5.2 / 0.50
        public const float OnsetLo = 0.006f, OnsetHi = 0.018f;
        // 1.13: what the tiles went through counts as well, not only the ablator used: a big light shield loses less than half a
        // percent in a reentry that made it glow, and looked like new afterwards
        public const float HeatLo = 600f, HeatHi = 1000f, HeatTime = 60f, HeatMax = 0.75f; // K, K, s, share

        // GLSL-style smoothstep returning [0, 1] over [e0, e1] (Unity's Mathf.SmoothStep interpolates outputs)
        public static float SmoothStep01(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        // root space, continuous in the normal: seamless across wing/fuselage joints; 0 from edge-on to leeward
        public static float DirectionFactor(Vector3 rootBinNormal, Vector3 rootFlow, bool isFlight)
        {
            if (!isFlight) return 1f;                              // editor weathering slider: all faces
            if (rootBinNormal.sqrMagnitude < 1e-12f || rootFlow.sqrMagnitude < 1e-12f) return 0f;
            float w = Vector3.Dot(rootBinNormal.normalized, -rootFlow.normalized);
            if (w <= LeewardCutoff) return 0f;
            return SmoothStep01(LeewardCutoff, FullWindward, w) * (1f + StagnationBoost * SmoothStep01(FullWindward, 1f, w));
        }

        // own ablator use vs the vessel's: a shield that lost none never got hot -> 0; from a quarter of the vessel level on it
        // follows the vessel level fully (heated neighbours stay seamless)
        public static float ExposureGate(float vesselUsed, float decalUsed) =>
            decalUsed <= 0f ? 0f : SmoothStep01(0f, Mathf.Max(0.25f * vesselUsed, 0.002f), decalUsed);

        // seconds of glowing in units of HeatTime; summed up per shield over all reentries
        public static float HeatStep(float tileTemp, float dt) => SmoothStep01(HeatLo, HeatHi, tileTemp) * dt / HeatTime;

        // one Kerbin reentry (a minute or two of glowing) about half, never quite black
        public static float HeatAmount(float heatSeen) => HeatMax * (1f - Mathf.Exp(-Mathf.Max(0f, heatSeen)));

        // tiles and RCC/carbon bins alike (the module scales the carbon tint/char as before)
        public static float ReentryAmount(float vesselUsed, float decalUsed, float dirFactor, float heatSeen) =>
            Mathf.Max(ReentryAmount(vesselUsed, decalUsed, dirFactor), HeatAmount(heatSeen) * Mathf.Clamp01(dirFactor));

        public static float ReentryAmount(float vesselUsed, float decalUsed, float dirFactor)
        {
            if (dirFactor <= 0f) return 0f;
            float uni = 0.95f * vesselUsed + 0.05f * decalUsed;   // 1.11.3 seam blend kept
            float u = uni * dirFactor * ExposureGate(vesselUsed, decalUsed);
            return SmoothStep01(OnsetLo, OnsetHi, u) * Mathf.Pow(Mathf.Clamp01(u * Gain), Exponent);
        }
    }
}
