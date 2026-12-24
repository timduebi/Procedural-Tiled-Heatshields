using System;
using System.IO;
using System.Linq;
using AblatorDecals;

// Tile glow model: equilibrium, stability, cooling, no flow.
static class GlowChecks
{
    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("FAIL: " + what);
        Console.WriteLine("ok   " + what);
    }

    // 1.13: the glow follows photos of glowing Starship tiles (dark red, orange red, peach at the very top) and never turns lemon
    // yellow. The screen shows ramp x emission texture (measured in game).
    static void GlowColour()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "GameData", "AblatorDecals", "Parts", "ablativeDecal.cfg"))) dir = Path.GetDirectoryName(dir);
        string root = Path.Combine(dir, "GameData", "AblatorDecals");
        double[] Numbers(string s) => s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        string line = File.ReadLines(Path.Combine(root, "Parts", "ablativeDecal.cfg")).First(l => l.TrimStart().StartsWith("glowRamp"));
        double[][] ramp = line.Split('=')[1].Split(';').Select(Numbers).ToArray();
        string module = File.ReadAllText(Path.Combine(dir, "src", "AblatorDecals", "ModuleAblativeDecal.cs"));
        Check(module.Contains("\"" + line.Split('=')[1].Trim() + "\""), "glow ramp: part config and module default are the same");
        foreach (string file in new[] { "glowFlatColor", "RccGlow" })
        {
            var tex = new System.Collections.Generic.List<double[]>();
            if (file == "glowFlatColor") // the tiles
                tex.Add(Numbers(System.Text.RegularExpressions.Regex.Match(module, @"glowFlatColor = new Vector3\(([^)]*)\)").Groups[1].Value.Replace("f", "").Replace(",", " ")));
            else using (var bmp = new System.Drawing.Bitmap(Path.Combine(root, "Textures", file + ".png")))
                for (int y = 3; y < bmp.Height; y += 17)
                    for (int x = 3; x < bmp.Width; x += 17) { var p = bmp.GetPixel(x, y); tex.Add(new[] { p.R / 255.0, p.G / 255.0, p.B / 255.0 }); }
            double yellow = 0, lemon = 1, last = 0;
            bool rising = true;
            for (double k = 760; k <= 2100; k += 20)
            {
                int i = 1;
                while (i < ramp.Length - 1 && k > ramp[i][0]) i++;
                double f = Math.Min(1, (k - ramp[i - 1][0]) / (ramp[i][0] - ramp[i - 1][0]));
                f = f * f * (3 - 2 * f);
                double Mix(int c) => ramp[i - 1][c] + (ramp[i][c] - ramp[i - 1][c]) * f;
                double sum = 0;
                foreach (double[] t in tex)
                {
                    double S(int c) => Math.Min(1, Mix(c + 1) * Mix(4) * t[c]);
                    double r = S(0), g = S(1), b = S(2);
                    yellow = Math.Max(yellow, g / r);
                    if (g > 0.6) lemon = Math.Min(lemon, b / g); // a bright core is peach (blue follows green), not lemon
                    sum += r + g + b;
                }
                rising &= sum >= last - 1e-6;
                last = sum;
            }
            Check(yellow < 0.9 && lemon > 0.4 && lemon <= 1 && rising, $"glow colour {file}: greenest {yellow:F2} of red (< 0.90), bright cores peach, not lemon (blue {lemon:F2} of green, > 0.40; 1.12 had 0.35), brighter with every kelvin");
        }
    }

    public static void Run()
    {
        // equilibrium under constant flow (dt = 0.02 s and a coarse 0.5 s)
        foreach (double dt in new[] { 0.02, 0.5 })
        {
            var g = new TileGlow(1500);
            for (int i = 0; i < (int)(600 / dt); i++) g.Step(dt, 1500, 6000, 0.05, 1);
            Check(g.T > 1650 && g.T < 1850, $"glow equilibrium dt={dt}: T={g.T:F0} K in 1650..1850");
        }

        // stability: huge flow and large steps never overshoot the driving temperature or go NaN
        var s = new TileGlow(300);
        double max = 0;
        for (int i = 0; i < 400; i++) { s.Step(0.5, 300, 6000, 5, 1); max = Math.Max(max, s.T); if (double.IsNaN(s.T)) break; }
        Check(!double.IsNaN(max) && max <= 6000 + 1e-6, $"glow stable at dt = 0.5 s (max {max:F0} K)");

        // cooling back to the skin temperature without flow
        var c = new TileGlow(1700);
        for (int i = 0; i < 4000; i++) c.Step(0.5, 400, 6000, 0.05, 0);
        Check(Math.Abs(c.T - 400) < 5, $"glow cools to skin temperature: T={c.T:F1} K");

        // f = 0 keeps the skin temperature
        var z = new TileGlow(900);
        for (int i = 0; i < 200; i++) z.Step(0.5, 900, 6000, 0.05, 0);
        Check(Math.Abs(z.T - 900) < 1e-6, "glow with f = 0 stays at skin temperature");

        // 1.7.4: pitching up in cool air after reentry never spikes display temp
        Check(Math.Abs(TileGlow.ShownTemp(650, 520, 320) - 520) < 1e-6 && Math.Abs(TileGlow.ShownTemp(600, 900, 720) - 900) < 1e-9 && Math.Abs(TileGlow.ShownTemp(1000, 1400, 2200) - 1500) < 1e-6,
            "glow: cool air shows the tiles' own temperature (no red flash), hot air 1.25 of the rise over the skin");
        Check(new[] { 0.3, 0.6, 1 }.All(f => TileGlow.FacingShare(f) == 1) && new[] { -0.1, -0.5, -1 }.All(f => TileGlow.FacingShare(f) == 0) && Math.Abs(TileGlow.FacingShare(0.1) - 0.5) < 1e-9,
            "glow: the whole underside alike, half on the flanks, none on top");
        Check(TileGlow.EffectiveFacing(0.0, 310, 850) >= 0.65 && TileGlow.EffectiveFacing(0.0, 2000, 850) == 0.0,
            "glow effective facing: cools in level flight, heats only windward");

        // the h of the craft: 10 m2 of belly at facing 0.6; all parts heated alike = the plain average, half of them in KSP's shadow = the same
        Check(Math.Abs(TileGlow.ShipFilm(20, 6, 6 * 0.16, 6 * 0.16 * 0.16) - 6 * 0.16 / 20) < 1e-12, "glow: parts heated alike give the plain average of h");
        Check(Math.Abs(TileGlow.ShipFilm(20, 6, 3 * 0.16, 3 * 0.16 * 0.16) - 6 * 0.16 / 20) < 1e-12 && TileGlow.ShipFilm(20, 6, 0, 0) == 0 && TileGlow.ShipFilm(0, 0, 0, 0) == 0,
            "glow: parts KSP counts as shaded do not cool the belly, no heating gives 0");
        // 1.9: fast post-reentry cool-down (module defaults: heat capacity 10, conduction 0.08, emissivity 0.95) in 250 K air
        // under a dense-air film (h = 0.5 kW/m2K): 1300 K below 720 K (no glow) within 15 s; the 1.8 defaults took > 30 s
        double CoolTime(double cap, double cond)
        {
            var g = new TileGlow(1300) { Emissivity = 0.95, HeatCapacity = cap, Conduction = cond };
            double t = 0;
            while (g.T > 720 && t < 120) { g.Step(0.02, 250, 250, 0.5, 1); t += 0.02; }
            return t;
        }
        double fast = CoolTime(10, 0.08);
        GlowColour();
        Check(fast < 8, $"glow post-reentry cool-down 1300 -> 720 K in air: {fast:F1} s");

        // 1.13: without air (a jump out of the atmosphere) and with the big steps of a time warp the glow is gone as soon
        foreach (double dt in new[] { 0.02, 0.2, 2, 20 })
        {
            var g = new TileGlow(1130) { Emissivity = 0.95, HeatCapacity = 10, Conduction = 0.08 };
            double t = 0;
            while (g.T > 720 && t < 200) { g.Step(dt, 250, 4, 0, 1); t += dt; }
            Check(t <= 12 + 2 * dt && g.T >= 250, $"glow in vacuum 1130 -> 720 K at {dt} s steps: {t:F1} s ({g.T:F0} K left)");
        }

        // warming up is as slow as it was: 1.13 only lets the tiles cool faster
        var up = new TileGlow(300) { Emissivity = 0.95, HeatCapacity = 10, Conduction = 0.08 };
        double tu = 0;
        while (up.T < 720 && tu < 200) { up.Step(0.02, 300, 6000, 0.03, 1); tu += 0.02; }
        Check(tu > 20 && tu < 60, $"glow warms up slowly: 300 -> 720 K in {tu:F0} s");
    }
}
