using System;

namespace AblatorDecals
{
    // Pure math, no Unity/KSP types, so tests/ShieldMathCheck can run it outside the game.
    public static class ShieldMath
    {
        // 1.13: KSP takes the resources out of a part's price: a shield thicker than about 0.27 m had a negative price once its ablator was used
        public static double Price(double area, double costPerArea, double maxAblator, double ablatorCost) =>
            Math.Max(area * costPerArea, maxAblator * ablatorCost);

        // 1.13: launched before its first build in the editor was done: no area yet and the part's default ablator (7.5 units, whatever the size).
        // Not full: emptied by hand, then taken off and put back
        public static bool Unsized(double savedArea, double units, double maxUnits) => !(savedArea > 0) && maxUnits > 0 && units > maxUnits - 1e-6;

        // Capacity, not initial depletion. A lighter shield starts fresh and repairs to its chosen capacity.
        public static double Capacity(double area, double thickness, double unitsPerCubicMeter, double percent) =>
            Math.Max(0, area) * Math.Max(0, thickness) * Math.Max(0, unitsPerCubicMeter) *
            (Math.Max(5, Math.Min(100, percent)) / 100);

        // 1.13: units saved with another ablator density (1000 u/m3 up to 1.12) in units of the current one: the same share of the
        // shield. Factor for amount and maxAmount, so a capacity setting or another mod's edit of the resource survives.
        public static double UnitScale(double savedPerCubicMeter, double unitsPerCubicMeter) =>
            savedPerCubicMeter > 0 && unitsPerCubicMeter > 0 ? unitsPerCubicMeter / savedPerCubicMeter : 1;

        public static double LoadedMassKg(double baseTonnes, double area, double tonnesPerArea, double units, double tonnesPerUnit) =>
            (baseTonnes + area * tonnesPerArea + units * tonnesPerUnit) * 1000;

        // Share of the parent's frontal area this shield covers, before the per-parent 100 % cap.
        public static double RawCoverage(double shieldArea, double facing, double parentExposedArea)
        {
            if (parentExposedArea <= 0) return 0;
            return shieldArea * Math.Max(0, facing) / parentExposedArea;
        }

        // Scales this shield down so all shields on one parent sum to at most 100 %.
        public static double Coverage(double raw, double rawSumOnParent)
        {
            if (rawSumOnParent <= 0) return 0;
            return raw * Math.Min(1, 1 / rawSumOnParent);
        }

        // Returns the absorbed flux in kW; unitsUsed is the ablator burned this tick.
        public static double Absorb(double coverage, double convectionFluxKW, double ablatorUnits,
            double kJPerUnit, double dt, out double unitsUsed)
        {
            unitsUsed = 0;
            double q = coverage * Math.Max(0, convectionFluxKW);
            // 1.13: "not greater" also catches NaN (a broken flux from another mod would make the ablator, so the vessel's mass, NaN)
            if (!(q > 0) || double.IsInfinity(q) || !(ablatorUnits > 0) || !(kJPerUnit > 0) || !(dt > 0)) return 0;
            unitsUsed = q * dt / kJPerUnit;
            if (unitsUsed > ablatorUnits)
            {
                unitsUsed = ablatorUnits;
                q = unitsUsed * kJPerUnit / dt;
            }
            return q;
        }
    }
}
