# Generates authentic Space Shuttle RCC (RccSquare) and modern stealth C-SiC Carbon-Composite (RccHex) border textures:
# Albedo (*.png), PBR Metallic-Smoothness (*_MET.png: R=Metallic, A=Smoothness),
# tangent-space Normal maps (*_NRM.png: KSP auto-converts *_NRM to DXT5nm), and Reentry Emission (RccGlow.png).
# UV convention: u runs along the open-air border edge (wraps seamlessly), v=0 is the outer leading edge, v=1 meets the tiles.
param([string]$OutDir)
if (-not $OutDir) { $OutDir = Join-Path $PSScriptRoot '..\GameData\AblatorDecals\Textures' }
if (-not (Test-Path $OutDir)) { New-Item -ItemType Directory -Force $OutDir | Out-Null }
$OutDir = (Resolve-Path $OutDir).Path

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class RccMaps
{
    static double Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0;
        }
    }

    static double NoiseU(double u, double v, int pu, double sv, int seed)
    {
        double x = u * pu, y = v * sv;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        fx = fx * fx * (3.0 - 2.0 * fx);
        fy = fy * fy * (3.0 - 2.0 * fy);
        int mx0 = ((x0 % pu) + pu) % pu, mx1 = (mx0 + 1) % pu;
        double a = Hash(mx0, y0, seed), b = Hash(mx1, y0, seed);
        double c = Hash(mx0, y0 + 1, seed), d = Hash(mx1, y0 + 1, seed);
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
    }

    static double FbmU(double u, double v, int pu, double sv, int seed)
    {
        return 0.50 * NoiseU(u, v, pu, sv, seed)
             + 0.27 * NoiseU(u, v, pu * 2, sv * 2.0, seed + 17)
             + 0.14 * NoiseU(u, v, pu * 4, sv * 4.0, seed + 37)
             + 0.09 * NoiseU(u, v, pu * 8, sv * 8.0, seed + 71);
    }

    // Subtle cellular micro-craze network (real SiC-coated Shuttle RCC develops fine glassy thermal crazing)
    static double CrazeU(double u, double v, int pu, double sv, int seed)
    {
        double x = u * pu, y = v * sv;
        int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
        double d1 = 1e9, d2 = 1e9;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int gx = cx + dx, gy = cy + dy;
                int mx = ((gx % pu) + pu) % pu;
                double px = gx + 0.15 + 0.70 * Hash(mx, gy, seed);
                double py = gy + 0.15 + 0.70 * Hash(mx, gy, seed + 97);
                double dist = Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                if (dist < d1) { d2 = d1; d1 = dist; }
                else if (dist < d2) { d2 = dist; }
            }
        return d2 - d1; // small near cell ridge -> craze vein
    }

    static double Clamp01(double x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
    static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
    static double Smooth(double e0, double e1, double x)
    {
        double t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3.0 - 2.0 * t);
    }
    static byte ToByte(double v) { return (byte)Math.Max(0, Math.Min(255, v * 255.0 + 0.5)); }

    static void SaveRgba(string path, int w, int h, byte[] bgra)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    static void HeightToNormal(double[] h, int w, int ht, double strengthX, double strengthY, string outPath)
    {
        byte[] bgra = new byte[w * ht * 4];
        for (int y = 0; y < ht; y++)
        {
            int ym = Math.Max(0, y - 1);
            int yp = Math.Min(ht - 1, y + 1);
            for (int x = 0; x < w; x++)
            {
                int xm = (x - 1 + w) % w;
                int xp = (x + 1) % w;
                double dx = (h[y * w + xp] - h[y * w + xm]) * 0.5 * strengthX;
                double dy = (h[yp * w + x] - h[ym * w + x]) * 0.5 * strengthY;
                double nx = -dx, ny = dy, nz = 1.0;
                double len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                nx /= len; ny /= len; nz /= len;
                int idx = (y * w + x) * 4;
                bgra[idx + 0] = ToByte(nz * 0.5 + 0.5);
                bgra[idx + 1] = ToByte(ny * 0.5 + 0.5);
                bgra[idx + 2] = ToByte(nx * 0.5 + 0.5);
                bgra[idx + 3] = 255;
            }
        }
        SaveRgba(outPath, w, ht, bgra);
    }

    // Authentic NASA Space Shuttle Reinforced Carbon-Carbon (RCC) for Square/Brick tiles:
    // Deep smoked charcoal-graphite panels (rich warm-ash SiC oxidation patina, subtle mineral crazing,
    // refined narrow T-seal expansion joints, subtle thermal gradient from nose stagnation rim to carrier lip).
    public static void MakeShuttleRcc(string outDir)
    {
        const int W = 1024, H = 256;
        const int Panels = 3;
        byte[] alb = new byte[W * H * 4];
        byte[] met = new byte[W * H * 4];
        double[] h = new double[W * H];

        double[] panelTone = { -0.016, 0.015, -0.005 };
        double[] panelWarm = { 0.009, -0.005, 0.004 };

        for (int py = 0; py < H; py++)
        {
            double v = 1.0 - (py + 0.5) / H; // 0 = outer leading edge, 1 = inner tile seam
            for (int px = 0; px < W; px++)
            {
                double u = (px + 0.5) / W;
                double pu = u * Panels;
                int pIdx = ((int)Math.Floor(pu)) % Panels;
                double lu = pu - Math.Floor(pu);

                // Physical meters: uRepeat = 1.60 m (0.533 m/panel), borderWidth = 0.16 m
                double dJointM = Math.Min(lu, 1.0 - lu) * (1.60 / Panels);
                // Refined Shuttle T-seal: crisp 2.5 mm center expansion slot + subtle 14 mm beveled graphite T-seal strip
                double tCenter = 1.0 - Smooth(0.0010, 0.0032, dJointM);
                double tCap = Smooth(0.0028, 0.0055, dJointM) * (1.0 - Smooth(0.0135, 0.0165, dJointM));
                double tEdge = Smooth(0.0135, 0.0155, dJointM) * (1.0 - Smooth(0.0160, 0.0185, dJointM));

                // Subtle carrier-panel step line at v = 0.85 (no cartoonish bolts, just a sleek machined bevel seam)
                double dCarrierM = Math.Abs(v - 0.85) * 0.16;
                double carrierSeam = 1.0 - Smooth(0.0008, 0.0022, dCarrierM);
                double inCarrier = Smooth(0.845, 0.865, v);
                // Crisp dark bevel transition meeting the black HRSI tiles
                double tileLip = Smooth(0.955, 0.995, v);
                // Leading-edge stagnation patina band (slight silvery-warm SiC heat oxidation near v = 0..0.32)
                double noseZone = 1.0 - Smooth(0.0, 0.34, v);

                // Organic SiC ceramic-carbon patina: macro oxidation clouds + fine mineral speckle + micro-crazing
                double cloud = FbmU(u, v, 15, 2.0, 101);
                double patina = FbmU(u + 0.17 * pIdx, v * 1.15, 36, 4.5, 211);
                double microGrain = NoiseU(u, v, 240, 32.0, 307);
                double crazeDist = CrazeU(u, v, 36, 5.0, 409);
                double crazeLine = 1.0 - Smooth(0.015, 0.055, crazeDist);

                // Deep authentic NASA Space Shuttle charcoal-graphite (~0.21..0.28, rich contrast against ~0.09 jet-black tiles!)
                double baseL = 0.225 + panelTone[pIdx];
                baseL += (cloud - 0.5) * 0.075 + (patina - 0.5) * 0.045 + (microGrain - 0.5) * 0.022;
                // Subtle silvery-warm SiC frost along stagnation ridge + very fine thermal micro-crazing
                baseL += noseZone * (0.028 + (patina - 0.45) * 0.045);
                baseL -= crazeLine * 0.008;
                // T-seal cap slightly darker dense carbon; carrier band steps darker toward the black HRSI tiles
                baseL = Lerp(baseL, baseL * 0.86, tCap * 0.75);
                baseL = Lerp(baseL, baseL * 0.80, inCarrier * 0.85);

                double grooveAmt = Clamp01(tCenter * 0.85 + tEdge * 0.45 + carrierSeam * 0.55 + tileLip * 0.55);
                baseL *= (1.0 - 0.65 * grooveAmt);

                // Subtle warm brownish-charcoal Shuttle RCC cast (never blue-silver concrete!)
                double warm = panelWarm[pIdx] + (cloud - 0.5) * 0.018 + noseZone * 0.012;
                double rCol = Clamp01(baseL + warm * 0.95);
                double gCol = Clamp01(baseL + warm * 0.30);
                double bCol = Clamp01(baseL - warm * 0.55);

                double hVal = 0.55
                    + 0.07 * tCap
                    - 0.28 * tCenter
                    - 0.14 * tEdge
                    - 0.18 * carrierSeam
                    - 0.16 * tileLip
                    - 0.010 * crazeLine
                    + (cloud - 0.5) * 0.022
                    + (microGrain - 0.5) * 0.016;
                h[py * W + px] = hVal;

                // Satin-matte SiC graphite PBR (metallic 0.16..0.24, smoothness 0.38..0.54)
                double metallic = Clamp01((0.18 + 0.05 * tCap + 0.04 * (patina - 0.5)) * (1.0 - 0.70 * grooveAmt));
                double smooth = Clamp01((0.44 + 0.12 * (cloud - 0.5) + 0.06 * tCap - 0.03 * crazeLine) * (1.0 - 0.60 * grooveAmt));

                int idx = (py * W + px) * 4;
                alb[idx + 0] = ToByte(bCol);
                alb[idx + 1] = ToByte(gCol);
                alb[idx + 2] = ToByte(rCol);
                alb[idx + 3] = 255;

                byte mb = ToByte(metallic);
                met[idx + 0] = mb;
                met[idx + 1] = mb;
                met[idx + 2] = mb;
                met[idx + 3] = ToByte(smooth);
            }
        }

        SaveRgba(System.IO.Path.Combine(outDir, "RccSquare.png"), W, H, alb);
        SaveRgba(System.IO.Path.Combine(outDir, "RccSquare_MET.png"), W, H, met);
        HeightToNormal(h, W, H, 9.0, 12.0, System.IO.Path.Combine(outDir, "RccSquare_NRM.png"));
    }

    // Modern Stealth Aerospace Carbon-Composite Trim for Hex tiles:
    // Deep smoked gunmetal-anthracite with ultra-fine real 2x2 diagonal twill carbon fiber (never coarse checkerboard!),
    // sleek angled 60-deg chamfered expansion joints, subtle heat-tempered leading-edge titanium-carbon sheen.
    public static void MakeHexCarbon(string outDir)
    {
        const int W = 1024, H = 256;
        const int Segs = 4;
        byte[] alb = new byte[W * H * 4];
        byte[] met = new byte[W * H * 4];
        double[] h = new double[W * H];

        double[] segTone = { -0.012, 0.011, -0.004, 0.008 };

        for (int py = 0; py < H; py++)
        {
            double v = 1.0 - (py + 0.5) / H;
            for (int px = 0; px < W; px++)
            {
                double u = (px + 0.5) / W;

                // Sleek angled 60-deg interlocking expansion seam (uRepeat = 1.20 m, 4 segs => 0.30 m/seg, borderWidth = 0.12 m)
                double su = (u * Segs + v * 0.23);
                int sIdx = (((int)Math.Floor(su)) % Segs + Segs) % Segs;
                double lu = su - Math.Floor(su);
                double dSeamM = Math.Min(lu, 1.0 - lu) * (1.20 / Segs);

                double seamGroove = 1.0 - Smooth(0.0009, 0.0030, dSeamM);
                double seamChamfer = Smooth(0.0026, 0.0052, dSeamM) * (1.0 - Smooth(0.0052, 0.0095, dSeamM));

                // Subtle beveled inner trim flange at v = 0.88..1.0 framing the hex tiles
                double dCollarM = Math.Abs(v - 0.88) * 0.12;
                double collarLine = 1.0 - Smooth(0.0007, 0.0020, dCollarM);
                double inCollar = Smooth(0.875, 0.895, v);
                double tileBevel = Smooth(0.955, 0.995, v);

                // Ultra-fine real woven 2x2 diagonal twill carbon fiber (384 x 38 tows on 1.20 m x 0.12 m => ~3 mm tows!)
                double tx = u * 384.0;
                double ty = v * 38.0;
                int ix = (int)Math.Floor(tx), iy = (int)Math.Floor(ty);
                double fx = tx - ix, fy = ty - iy;
                bool warp = (((ix + iy) % 4) + 4) % 4 < 2;
                double tow = warp
                    ? Math.Sin(fx * Math.PI) * (0.80 + 0.20 * Math.Sin(fy * Math.PI))
                    : Math.Sin(fy * Math.PI) * (0.80 + 0.20 * Math.Sin(fx * Math.PI));
                // Subtle, silky woven-carbon directional contrast (refined, not loud checkers)
                double weaveShade = (warp ? 0.024 : -0.016) * tow;
                double weaveHeight = 0.045 * tow;

                double macro = FbmU(u, v, 20, 2.2, 419);
                double noseEdge = 1.0 - Smooth(0.0, 0.28, v);

                // Deep stealth obsidian-gunmetal carbon (~0.16..0.22 — noticeably darker and sleeker than Shuttle RCC)
                double baseL = 0.180 + segTone[sIdx] + (macro - 0.5) * 0.042 + weaveShade * (1.0 - 0.70 * inCollar);
                baseL = Lerp(baseL, baseL * 0.84, inCollar * 0.75);
                baseL += seamChamfer * 0.022 + noseEdge * 0.016;

                double grooveAmt = Clamp01(seamGroove * 0.85 + collarLine * 0.60 + tileBevel * 0.55);
                baseL *= (1.0 - 0.68 * grooveAmt);

                // Cool dark titanium-carbon cast with faint warm bronze heat-temper sheen along the leading apex
                double rCol = Clamp01(baseL - 0.005 + noseEdge * 0.016);
                double gCol = Clamp01(baseL + 0.001 + noseEdge * 0.006);
                double bCol = Clamp01(baseL + 0.014 - noseEdge * 0.005);

                double hVal = 0.55
                    + weaveHeight * (1.0 - 0.70 * inCollar)
                    + 0.05 * seamChamfer
                    - 0.28 * seamGroove
                    - 0.18 * collarLine
                    - 0.16 * tileBevel;
                h[py * W + px] = hVal;

                // Satin anisotropic-feel woven carbon composite PBR (metallic 0.24..0.36, smoothness 0.50..0.68)
                double metallic = Clamp01((0.26 + (warp ? 0.08 : -0.03) * tow + 0.04 * inCollar) * (1.0 - 0.75 * grooveAmt));
                double smooth = Clamp01((0.54 + (warp ? 0.14 : -0.06) * tow + 0.05 * (macro - 0.5)) * (1.0 - 0.60 * grooveAmt));

                int idx = (py * W + px) * 4;
                alb[idx + 0] = ToByte(bCol);
                alb[idx + 1] = ToByte(gCol);
                alb[idx + 2] = ToByte(rCol);
                alb[idx + 3] = 255;

                byte mb = ToByte(metallic);
                met[idx + 0] = mb;
                met[idx + 1] = mb;
                met[idx + 2] = mb;
                met[idx + 3] = ToByte(smooth);
            }
        }

        SaveRgba(System.IO.Path.Combine(outDir, "RccHex.png"), W, H, alb);
        SaveRgba(System.IO.Path.Combine(outDir, "RccHex_MET.png"), W, H, met);
        HeightToNormal(h, W, H, 9.0, 12.0, System.IO.Path.Combine(outDir, "RccHex_NRM.png"));
    }

    // Reentry Glow Emission Map for RCC borders:
    // Hottest bright stagnation glow along the leading edge (v=0..0.45), cooling gently toward the tile seam (v=1).
    public static void MakeRccGlow(string outDir)
    {
        const int Size = 256;
        byte[] bgra = new byte[Size * Size * 4];
        for (int py = 0; py < Size; py++)
        {
            double v = 1.0 - (py + 0.5) / Size;
            for (int px = 0; px < Size; px++)
            {
                double u = (px + 0.5) / Size;
                double pu = u * 3.0;
                double lu = pu - Math.Floor(pu);
                double dJoint = Math.Min(lu, 1.0 - lu);
                double jointCool = 1.0 - 0.35 * (1.0 - Smooth(0.005, 0.025, dJoint));
                double heat = Lerp(1.00, 0.72, Smooth(0.05, 0.92, v)) * jointCool;
                double n = FbmU(u, v, 6, 4.0, 509);
                heat = Clamp01(heat + (n - 0.5) * 0.08);
                double r = Clamp01(heat * 1.05);
                double g = Clamp01(Math.Pow(heat, 1.6) * 0.62); // 1.13: orange to peach like the tiles, was golden yellow
                double b = Clamp01(Math.Pow(heat, 2.2) * 0.42);
                int idx = (py * Size + px) * 4;
                bgra[idx + 0] = ToByte(b);
                bgra[idx + 1] = ToByte(g);
                bgra[idx + 2] = ToByte(r);
                bgra[idx + 3] = 255;
            }
        }
        SaveRgba(System.IO.Path.Combine(outDir, "RccGlow.png"), Size, Size, bgra);
    }

    // Fully periodic 2D noise (tiles seamlessly in BOTH U and V) for 1:1 isotropic cockpit RCC nosecaps & chines
    static double NoiseUV(double u, double v, int pu, int pv, int seed)
    {
        double x = u * pu, y = v * pv;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        fx = fx * fx * (3.0 - 2.0 * fx);
        fy = fy * fy * (3.0 - 2.0 * fy);
        int mx0 = ((x0 % pu) + pu) % pu, mx1 = (mx0 + 1) % pu;
        int my0 = ((y0 % pv) + pv) % pv, my1 = (my0 + 1) % pv;
        double a = Hash(mx0, my0, seed), b = Hash(mx1, my0, seed);
        double c = Hash(mx0, my1, seed), d = Hash(mx1, my1, seed);
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
    }

    static double FbmUV(double u, double v, int p, int seed)
    {
        return 0.50 * NoiseUV(u, v, p, p, seed)
             + 0.27 * NoiseUV(u, v, p * 2, p * 2, seed + 17)
             + 0.14 * NoiseUV(u, v, p * 4, p * 4, seed + 37)
             + 0.09 * NoiseUV(u, v, p * 8, p * 8, seed + 71);
    }

    static double CrazeUV(double u, double v, int p, int seed)
    {
        double x = u * p, y = v * p;
        int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
        double d1 = 1e9, d2 = 1e9;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int gx = cx + dx, gy = cy + dy;
                int mx = ((gx % p) + p) % p, my = ((gy % p) + p) % p;
                double px = gx + 0.15 + 0.70 * Hash(mx, my, seed);
                double py = gy + 0.15 + 0.70 * Hash(mx, my, seed + 97);
                double dist = Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                if (dist < d1) { d2 = d1; d1 = dist; }
                else if (dist < d2) { d2 = dist; }
            }
        return d2 - d1;
    }

    static void HeightToNormalWrap(double[] h, int w, int ht, double strength, string outPath)
    {
        byte[] bgra = new byte[w * ht * 4];
        for (int y = 0; y < ht; y++)
        {
            int ym = (y - 1 + ht) % ht, yp = (y + 1) % ht;
            for (int x = 0; x < w; x++)
            {
                int xm = (x - 1 + w) % w, xp = (x + 1) % w;
                double dx = (h[y * w + xp] - h[y * w + xm]) * 0.5 * strength;
                double dy = (h[yp * w + x] - h[ym * w + x]) * 0.5 * strength;
                double nx = -dx, ny = dy, nz = 1.0;
                double len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                nx /= len; ny /= len; nz /= len;
                int idx = (y * w + x) * 4;
                bgra[idx + 0] = ToByte(nz * 0.5 + 0.5);
                bgra[idx + 1] = ToByte(ny * 0.5 + 0.5);
                bgra[idx + 2] = ToByte(nx * 0.5 + 0.5);
                bgra[idx + 3] = 255;
            }
        }
        SaveRgba(outPath, w, ht, bgra);
    }

    // 1:1 seamless isotropic Space Shuttle RCC nosecap & chine texture (512x512, matches RccSquare color & PBR)
    public static void MakeCockpitCapSquare(string outDir)
    {
        const int S = 512;
        byte[] alb = new byte[S * S * 4];
        byte[] met = new byte[S * S * 4];
        double[] h = new double[S * S];
        for (int py = 0; py < S; py++)
        {
            double v = (py + 0.5) / S;
            for (int px = 0; px < S; px++)
            {
                double u = (px + 0.5) / S;
                double cloud = FbmUV(u, v, 6, 101);
                double patina = FbmUV(u, v, 14, 211);
                double micro = NoiseUV(u, v, 96, 96, 307);
                double crazeDist = CrazeUV(u, v, 18, 409);
                double craze = 1.0 - Smooth(0.015, 0.055, crazeDist);

                double baseL = 0.228 + (cloud - 0.5) * 0.068 + (patina - 0.5) * 0.040 + (micro - 0.5) * 0.020 - craze * 0.008;
                double warm = 0.004 + (cloud - 0.5) * 0.018;
                double rCol = Clamp01(baseL + warm * 0.95);
                double gCol = Clamp01(baseL + warm * 0.30);
                double bCol = Clamp01(baseL - warm * 0.55);

                h[py * S + px] = 0.55 - 0.010 * craze + (cloud - 0.5) * 0.022 + (micro - 0.5) * 0.016;
                double metallic = Clamp01(0.18 + 0.04 * (patina - 0.5));
                double smooth = Clamp01(0.44 + 0.12 * (cloud - 0.5) - 0.03 * craze);

                int idx = (py * S + px) * 4;
                alb[idx + 0] = ToByte(bCol); alb[idx + 1] = ToByte(gCol); alb[idx + 2] = ToByte(rCol); alb[idx + 3] = 255;
                byte mb = ToByte(metallic);
                met[idx + 0] = mb; met[idx + 1] = mb; met[idx + 2] = mb; met[idx + 3] = ToByte(smooth);
            }
        }
        SaveRgba(System.IO.Path.Combine(outDir, "RccCapSquare.png"), S, S, alb);
        SaveRgba(System.IO.Path.Combine(outDir, "RccCapSquare_MET.png"), S, S, met);
        HeightToNormalWrap(h, S, S, 10.0, System.IO.Path.Combine(outDir, "RccCapSquare_NRM.png"));
    }

    // 1:1 seamless isotropic Stealth 2x2 Diagonal Twill Carbon nosecap & chine texture (512x512, matches RccHex color & PBR)
    public static void MakeCockpitCapHex(string outDir)
    {
        const int S = 512;
        byte[] alb = new byte[S * S * 4];
        byte[] met = new byte[S * S * 4];
        double[] h = new double[S * S];
        for (int py = 0; py < S; py++)
        {
            double v = (py + 0.5) / S;
            for (int px = 0; px < S; px++)
            {
                double u = (px + 0.5) / S;
                // 128 x 128 square tows on 0.55 m x 0.55 m => ~4.3 mm true isotropic 2x2 diagonal twill carbon weave
                double tx = u * 128.0, ty = v * 128.0;
                int ix = (int)Math.Floor(tx), iy = (int)Math.Floor(ty);
                double fx = tx - ix, fy = ty - iy;
                bool warp = (((ix + iy) % 4) + 4) % 4 < 2;
                double tow = warp
                    ? Math.Sin(fx * Math.PI) * (0.80 + 0.20 * Math.Sin(fy * Math.PI))
                    : Math.Sin(fy * Math.PI) * (0.80 + 0.20 * Math.Sin(fx * Math.PI));
                double weaveShade = (warp ? 0.022 : -0.015) * tow;
                double macro = FbmUV(u, v, 8, 419);

                double baseL = 0.182 + (macro - 0.5) * 0.038 + weaveShade;
                double rCol = Clamp01(baseL - 0.004);
                double gCol = Clamp01(baseL + 0.001);
                double bCol = Clamp01(baseL + 0.013);

                h[py * S + px] = 0.55 + 0.042 * tow + (macro - 0.5) * 0.012;
                double metallic = Clamp01(0.26 + (warp ? 0.08 : -0.03) * tow);
                double smooth = Clamp01(0.54 + (warp ? 0.14 : -0.06) * tow + 0.05 * (macro - 0.5));

                int idx = (py * S + px) * 4;
                alb[idx + 0] = ToByte(bCol); alb[idx + 1] = ToByte(gCol); alb[idx + 2] = ToByte(rCol); alb[idx + 3] = 255;
                byte mb = ToByte(metallic);
                met[idx + 0] = mb; met[idx + 1] = mb; met[idx + 2] = mb; met[idx + 3] = ToByte(smooth);
            }
        }
        SaveRgba(System.IO.Path.Combine(outDir, "RccCapHex.png"), S, S, alb);
        SaveRgba(System.IO.Path.Combine(outDir, "RccCapHex_MET.png"), S, S, met);
        HeightToNormalWrap(h, S, S, 10.0, System.IO.Path.Combine(outDir, "RccCapHex_NRM.png"));
    }
}
'@

[RccMaps]::MakeShuttleRcc($OutDir)
[RccMaps]::MakeHexCarbon($OutDir)
[RccMaps]::MakeRccGlow($OutDir)
[RccMaps]::MakeCockpitCapSquare($OutDir)
[RccMaps]::MakeCockpitCapHex($OutDir)
Write-Host "Generated refined RCC + Cockpit Cap PBR textures in $OutDir"
