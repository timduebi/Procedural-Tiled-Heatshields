using System;

namespace AblatorDecals
{
    // Visual tile surface temperature (pure math, tests/SelfCheck runs it outside the game).
    // C dT/dt = h f (Text - T) - eps sigma (T^4 - Tskin^4) - k (T - Tskin), integrated linearised-implicit (stable for any dt).
    public class TileGlow
    {
        public const double Sigma = 5.670374e-11; // kW/m2K4

        public double Emissivity = 0.85, HeatCapacity = 6, Conduction = 0.02; // -, kJ/m2K, kW/m2K

        // 1.13: tiles that lose heat follow four times as fast: only the thin glowing skin of a real tile cools, not its whole body.
        // With one heat capacity for both ways they glowed for a minute after the plasma was gone.
        public const double CoolShare = 0.25;

        public double T { get; private set; }

        public TileGlow(double skinTemp) { T = skinTemp; }

        // 1.7.4: directional heating acts on windward faces (fb); convective cooling in cold air acts across the boundary layer.
        public static double EffectiveFacing(double fb, double extTemp, double tileTemp) =>
            extTemp < tileTemp ? Math.Max(fb, 0.65) : fb;

        // 1.13: h of the whole tiled area: how much of it faces the flow (seen = sum of area x facing) times the h of the parts that are
        // heated (film = sum of area x facing x h, coeff = sum of area x facing x h x h). KSP gives a part behind another one h = 0, on a
        // long craft at a high angle of attack every second belly part; averaged in, large ships stayed dark while a shuttle glowed.
        public static double ShipFilm(double area, double seen, double film, double coeff) =>
            area > 0 && film > 0 ? coeff / film * seen / area : 0;

        // Temperature the tiles facing the flow show: 1.25 of the rise over the skin, faded in with hot air (720 to 900 K).
        public static double ShownTemp(double skin, double shown, double extTemp)
        {
            double u = Math.Max(0.0, Math.Min(1.0, (extTemp - 720.0) / 180.0));
            double baseT = Math.Min(skin, shown);
            return baseT + (shown - baseT) * (1.0 + 0.25 * u * u * (3.0 - 2.0 * u));
        }

        // 1.13: share of that glow on a face with s = n.v: every tile facing the flow alike, so the whole underside is equally bright however hot
        // it is, then a soft fade over the flanks to nothing on top. Up to 1.12 the temperature followed the angle everywhere: single tiles
        // and steps showed on round hulls, and with a hot craft the top glowed too.
        public static double FacingShare(double s)
        {
            double x = Math.Max(0, Math.Min(1, (s + 0.1) / 0.4));
            return x * x * (3 - 2 * x);
        }

        // h in kW/m2K, f = max(0, n.v) of the bin, returns the new temperature
        public double Step(double dt, double skinTemp, double extTemp, double h, double f)
        {
            if (dt <= 0) return T;
            double hf = Math.Max(0, h) * Math.Max(0, f);
            double t3 = T * T * T;
            double es = Emissivity * Sigma;
            double drive = hf * (extTemp - T) - es * (t3 * T - Math.Pow(skinTemp, 4)) - Conduction * (T - skinTemp);
            double dT = drive / ((drive < 0 ? CoolShare : 1) * HeatCapacity / dt + hf + 4 * es * t3 + Conduction);
            T = Math.Max(0, T + dT);
            return T;
        }
    }
}
