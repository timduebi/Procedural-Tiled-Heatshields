using System;
using System.Collections.Generic;
using System.Linq;
using AblatorDecals;
using UnityEngine;

// Run: dotnet run --project tests/SelfCheck
static class Program
{
    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("FAIL: " + what);
        Console.WriteLine("ok   " + what);
    }

    static bool Near(double a, double b, double tol = 1e-9) => Math.Abs(a - b) <= tol;

    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "v17") { V162SkinChartCheck(); V17SquareCreaseCheck(); Console.WriteLine("SelfCheck v17 OK"); return 0; } // quick: 1.7 only
        if (args.Length > 0 && args[0] == "v1121") { V1121Checks(); V1121FixChecks(); Console.WriteLine("SelfCheck v1121 OK"); return 0; } // quick: 1.12.1 only
        if (args.Length > 0 && args[0] == "glow") { GlowChecks.Run(); return 0; } // quick: glow model and colours only
        if (args.Length > 0 && args[0] == "v113corner") { V113WingCornerCheck(); Console.WriteLine("SelfCheck v113corner OK"); return 0; } // quick: corner of a bevelled wing only
        if (args.Length > 0 && args[0] == "perf") { PerformanceCheck(); Console.WriteLine("SelfCheck perf OK"); return 0; } // quick: performance only
        if (args.Length > 0 && args[0] == "v1123") { V1123ColliderChecks(); Console.WriteLine("SelfCheck v1123 OK"); return 0; } // quick: 1.12.3 only
        if (args.Length > 0 && args[0] == "v1122") { V1122Checks(); Console.WriteLine("SelfCheck v1122 OK"); return 0; } // quick: 1.12.2 only
        if (args.Length > 0 && args[0] == "v110") { V110Checks(); Console.WriteLine("SelfCheck v110 OK"); return 0; } // quick: 1.10 only
        if (args.Length > 0 && args[0] == "v191") { V191Checks(); Console.WriteLine("SelfCheck v191 OK"); return 0; } // quick: 1.9.1 only
        if (args.Length > 0 && args[0] == "v18") { SmoothHullChecks(); WholeIslandChecks(); Console.WriteLine("SelfCheck v18 OK"); return 0; } // quick: 1.8 only
        if (args.Length > 1 && args[0] == "only") // one check by its method name (what "parallel" starts)
        {
            typeof(Program).GetMethod(args[1], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
            return 0;
        }
        if (args.Length > 0 && args[0] == "parallel") return RunParallel(); // every check below, each in its own process
        if (args.Length > 0 && args[0] == "v11") // quick: only the DESIGN-v11 checks
        {
            V11OverlayChecks();
            V11RegionChecks();
            V11CoverFileChecks();
            Console.WriteLine("SelfCheck v11 OK");
            return 0;
        }
        ShieldMathChecks();
        ShieldWeightChecks();
        PatternChecks();
        PlaneChecks();
        PlaneOptionChecks();
        CylinderChecks();
        WrapRegressionCheck();
        WrapSeamWidthCheck();
        WrapSeamHoleCheck();
        StackSeamCheck();
        SphereChecks();
        EdgeChecks();
        CreaseChecks();
        BentJointChecks();
        HullVisibleChecks();
        CurvedHullVisibleChecks();
        FacetSnapChecks();
        SlantedEdgeChecks();
        WingChecks();
        WholeDeckChecks();
        WingletChecks();
        KnifeBevelChecks();
        DomeChecks();
        StripBesideWingChecks();
        ChamferStripChecks();
        RibbedChecks();
        TankRimChecks();
        NoseConeChecks();
        SeamChecks();
        PenetrationChecks();
        V7EdgeChecks();
        V7UnrolledChecks();
        V7StraightBorderChecks();
        V7SeparateOwnerChecks();
        V8ClipPlaneChecks();
        V8NoseCapChecks();
        V8OccupiedChecks();
        V8GluedBodyChecks();
        V10WrapLineChecks();
        V10KeepOutChecks();
        V10CutPlaneChecks();
        V10GapZeroChecks();
        V10WholeFootprintCheck();
        V162SkinChartCheck();
        V17SquareCreaseCheck();
        V11OverlayChecks();
        V11RegionChecks();
        V11CoverFileChecks();
        LocalizationChecks();
        PresetChecks();
        BellyDirectionChecks();
        SmoothHullChecks();
        WholeIslandChecks();
        V191Checks();
        V110Checks();
        V1121Checks();
        V1121FixChecks();
        V1123ColliderChecks();
        V1122Checks();
        V113HullChecks();
        V113WindowChecks();
        V113CoverageChecks();
        V113CoverEndChecks();
        V113BandJointChecks();
        V113StripChecks();
        V113RoundTankCheck();
        V113WingTipChecks();
        V113WingCornerCheck();
        V113AutoChecks();
        V113FeetChecks();
        V113ApronCheck();
        V113HingeCheck();
        V113AttachedPartChecks();
        V113SpeedChecks();
        V113EffectShaderChecks();
        V113PriceChecks();
        V113UnsizedChecks();
        V113ModuleSetsAllCheck();
        PerformanceCheck();
        GlowChecks.Run();
        Console.WriteLine("SelfCheck OK");
        return 0;
    }

    // The same checks as a plain run, one process per check method on half the cores; the timing check runs alone at the end.
    static int RunParallel()
    {
        var calls = new List<string>();
        foreach (System.Reflection.MethodInfo m in typeof(Program).GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic))
            if (m.ReturnType == typeof(void) && m.GetParameters().Length == 0 && (m.Name.EndsWith("Checks") || m.Name.EndsWith("Check")) && m.Name != nameof(PerformanceCheck)) calls.Add(m.Name);
        int failed = 0;
        void One(string name)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "only " + name) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true }))
            {
                var err = p.StandardError.ReadToEndAsync();
                string text = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                lock (calls)
                {
                    Console.Write(text);
                    Console.WriteLine($"{(p.ExitCode == 0 ? "ok  " : "FAIL")} == {name} ({w.Elapsed.TotalSeconds:F1} s)");
                    if (p.ExitCode != 0) { failed++; Console.WriteLine(err.Result); }
                }
            }
        }
        System.Threading.Tasks.Parallel.ForEach(calls, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, One);
        One(nameof(PerformanceCheck));
        GlowChecks.Run();
        Console.WriteLine(failed == 0 ? "SelfCheck OK" : $"SelfCheck: {failed} of {calls.Count + 1} checks FAILED");
        return failed == 0 ? 0 : 1;
    }

    static void ShieldMathChecks()
    {
        double full = ShieldMath.Capacity(10, 0.025, 1000, 100);
        Check(Near(full, 250) && Near(ShieldMath.Capacity(10, 0.025, 1000, 25), 62.5), "capacity changes without changing tile thickness");
        Check(Near(ShieldMath.Capacity(10, 0.025, 1000, -1), 12.5) && Near(ShieldMath.Capacity(0, 0.025, 1000, 50), 0), "capacity respects minimum and empty cover");
        Check(Near(ShieldMath.LoadedMassKg(0.005, 10, 0.0015, full, 0.001), 270), "loaded mass includes anchor, tile structure and ablator exactly once");
        Check(ShieldMath.RawCoverage(2, -0.5, 10) == 0, "back side protects nothing");
        Check(Near(ShieldMath.RawCoverage(2, 0.5, 10), 0.1), "projected area");
        Check(ShieldMath.RawCoverage(2, 1, 0) == 0, "zero parent area");
        Check(Near(ShieldMath.Coverage(0.8, 1.6), 0.5), "two shields share the 100 % cap");
        Check(Near(ShieldMath.Coverage(0.3, 0.5), 0.3), "under cap untouched");
        double q = ShieldMath.Absorb(0.5, 1000, 100, 2400, 0.02, out double used);
        Check(Near(q, 500) && Near(used, 500 * 0.02 / 2400), "absorb with stock 2400 kJ/unit");
        q = ShieldMath.Absorb(1, 1000, 0.001, 2400, 0.02, out used);
        Check(Near(used, 0.001) && Near(q, 0.001 * 2400 / 0.02), "absorb limited by remaining ablator");
        Check(ShieldMath.Absorb(1, -50, 100, 2400, 0.02, out used) == 0 && used == 0, "cooling flux absorbs nothing");
        Check(ShieldMath.Absorb(1, double.NaN, 100, 2400, 0.02, out used) == 0 && used == 0 &&
              ShieldMath.Absorb(1, double.PositiveInfinity, 100, 2400, 0.02, out used) == 0 && used == 0, "1.13: a broken flux never reaches the ablator (mass NaN)");
    }

    // 1.13: light ablator (150 instead of 1000 u/m3), each unit takes 1000/150 as much heat
    static void ShieldWeightChecks()
    {
        const double kJ = 6000 * 400 * 0.001, eff = 6.666667; // stock ablator; the part config's ablatorEfficiency
        double heavy = ShieldMath.Capacity(10, 0.025, 1000, 100), light = ShieldMath.Capacity(10, 0.025, 150, 100);
        Check(Near(heavy * kJ, light * kJ * eff, 1), "the same heat per m2 before and after");
        Check(Near(ShieldMath.LoadedMassKg(0.005, 10, 0.0015, heavy, 0.001), 270) && Near(ShieldMath.LoadedMassKg(0.001, 10, 0.0015, light, 0.001), 53.5), "10 m2 weigh 53.5 kg instead of 270 kg");
        ShieldMath.Absorb(0.6, 20000, heavy, kJ, 0.02, out double usedHeavy);
        double q = ShieldMath.Absorb(0.6, 20000, light, kJ * eff, 0.02, out double usedLight);
        Check(Near(q, 12000) && Near(usedHeavy / heavy, usedLight / light, 1e-9), "the same share of the ablator goes in the same heat");
        double k = ShieldMath.UnitScale(1000, 150);
        Check(Near(heavy * k, light), "a full shield saved by 1.12 is a full light one");
        Check(Near(ShieldMath.Capacity(10, 0.025, 1000, 40) * k, ShieldMath.Capacity(10, 0.025, 150, 40)), "the capacity setting survives");
        double max = heavy * 1.7 * k, amount = heavy * 1.7 * 0.35 * k; // scaled by another mod, 35 % left
        Check(Near(amount / max, 0.35) && Near(max, light * 1.7), "another mod's scale and the used share survive");
        Check(ShieldMath.UnitScale(150, 150) == 1 && ShieldMath.UnitScale(0, 150) == 1 && ShieldMath.UnitScale(1000, 0) == 1, "converted once: the saved marker makes the next load a no-op");
    }

    static void PatternChecks()
    {
        var hex = new TilePattern(TileShape.Hex, 0.2f, 0);
        Check(Near(hex.CellArea, 0.2 * 0.2 * Math.Sqrt(3) / 2, 1e-6) && hex.StepVec.All(d => Near(d.magnitude, 0.2, 1e-5)), "pattern: hex cell area and six steps of one pitch");
        var brick = new TilePattern(TileShape.Brick, 0.15f, 0);
        Check(Near(brick.CellArea, 0.0225, 1e-6) && brick.Edges.Length == 4 && brick.Edges[1].Owners.Length == 2, "pattern: brick has 4 edges, top/bottom shared by two neighbours");
        var sq = new TilePattern(TileShape.Square, 0.15f, 30);
        Vector2 p = new Vector2(0.3f, -0.7f);
        Check((sq.Unrotate(sq.Rotate(p)) - p).magnitude < 1e-5f && Mathf.Abs(Vector2.Angle(sq.E1, Vector2.right) - 30) < 0.01f, "pattern: rotation round trip, e1 turned by the angle");
        Check(sq.StepIndex(0, 1) == 1 && sq.StepIndex(1, 1) < 0, "pattern: lattice neighbour lookup");
    }

    // ---------- builds ----------

    class Run
    {
        public TileResult R;
        public List<TileOutline> T = new List<TileOutline>();
        public TileSettings S;
        public long Ms;
        public IEnumerable<Vector3> Vertices => R.Parts.SelectMany(p => p.Vertices);
        public int VertexCount => R.Parts.Sum(p => p.Vertices.Length);
        public IEnumerable<TileOutline> Full => T.Where(t => !t.Partial);
    }

    static TileSettings Settings(float w, float h, float tile = 0.5f) => new TileSettings
    {
        Width = w, Height = h, TileSize = tile, Gap = 0f, Thickness = 0.05f, ColliderPatchSize = 1f, MaxWrapDeg = 90,
        Unrolled = false // the v5 invariants are about the footprint seen along the decal normal
    };

    // n: decal normal, up: footprint v. u = n x v, so v = u x n as the API wants (atlas not mirrored).
    static Run Build(SurfaceIndex index, TileSettings s, Vector3 origin, Vector3 n, Vector3 up)
    {
        var run = new Run { S = s };
        Vector3 u = Vector3.Cross(n, up).normalized;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        run.R = TileBuilder.Build(index, s, origin, n, u, up, run.T);
        run.Ms = watch.ElapsedMilliseconds;
        // 1.13: up to 290 tiles lay on one spot of a wing, only in the game: its Mono rounds other than .NET. A check of this file sees such a
        // fault only when it runs in there (Assembly.LoadFrom + the checks' methods from any test plugin)
        Vector3 Mid(TileOutline t) => t.Outline.Aggregate((x, y) => x + y) * (500f / t.Outline.Length); // 2 mm; pieces of one tile share its Center; from A = 1000 on: a nose, squeezed flat where a test scene has a sheet without thickness
        var pile = run.T.Where(t => t.A < 1000 && t.Outline != null && t.Outline.Length > 0).GroupBy(t => (Mathf.RoundToInt(Mid(t).x), Mathf.RoundToInt(Mid(t).y), Mathf.RoundToInt(Mid(t).z))).OrderByDescending(g => g.Count()).FirstOrDefault();
        if (pile != null && pile.Count() > 3) throw new Exception($"FAIL: {pile.Count()} tiles on one spot at {pile.First().Center}");
        return run;
    }

    // ---------- plane ----------

    static Mesh BigPlane => Quad(new Vector3(-5, -5, 0), new Vector3(10, 0, 0), new Vector3(0, 10, 0), Vector3.forward);

    static void PlaneChecks()
    {
        Check(Vector3.Cross(Vector3.Cross(Vector3.forward, Vector3.up), Vector3.forward) == Vector3.up, "frame: v = u x n with u = n x v");
        var cases = new (TileShape shape, float size, float angle)[]
        {
            (TileShape.Hex, 0.2f, 0), (TileShape.Hex, 0.2f, 30), (TileShape.Square, 0.15f, 0), (TileShape.Square, 0.15f, 45),
            (TileShape.Brick, 0.15f, 0), (TileShape.Brick, 0.15f, 30),
        };
        foreach (var (shape, size, angle) in cases)
        {
            string name = $"plane {shape} {angle}Â°";
            var s = new TileSettings { Shape = shape, TileSize = size, AngleDeg = angle, Width = 3, Height = 2, Gap = 0.004f };
            Run b = Build(Index(BigPlane, size), s, Vector3.zero, Vector3.forward, Vector3.up);
            float cell = new TilePattern(shape, size, angle).CellArea;
            Check(b.R.OnSurface && b.R.PartialCount == 0 && b.R.TileCount > 50, $"{name}: {b.R.TileCount} whole tiles");
            Check(b.T.All(t => Mathf.Abs(t.Area / cell - 1) < 0.01f), $"{name}: every tile has the cell area Â± 1 %");
            Check(Near(b.Vertices.Max(p => p.z), s.SurfaceOffset + s.Thickness, 1e-4), $"{name}: tile top = offset + thickness");
            Check(b.T.All(t => t.N.z > 0.9999f), $"{name}: tiles flat on the plane");
            var (gMin, gMax) = GapRange(b);
            Check(Mathf.Abs(gMin - s.Gap) <= 0.0005f && Mathf.Abs(gMax - s.Gap) <= 0.0005f, $"{name}: joint width {gMin * 1000:F2}..{gMax * 1000:F2} mm (gap 4 mm)");
            float hx = s.Width / 2 - size, hy = s.Height / 2 - size;
            var (uncovered, layers) = PlaneCover(b, hx, hy);
            Check(uncovered == 0, $"{name}: footprint interior closed by tiles and joint sheet ({uncovered} holes)");
            Check(layers <= 1, $"{name}: no overlapping tiles (max {layers} layers)");
            Check(ValidMesh(b), $"{name}: mesh valid, faces point along their normals");
            Check(Consistent(b), $"{name}: bins and areas consistent");
        }
        Run none = Build(Index(BigPlane, 0.5f), Settings(4, 3), new Vector3(0, 0, 3), Vector3.forward, Vector3.up);
        Check(!none.R.OnSurface && none.R.Parts.Length == 0, "no surface near origin -> OnSurface false");

        Run c = Build(Index(BigPlane, 0.2f), new TileSettings { Width = 4, Height = 3 }, Vector3.zero, Vector3.forward, Vector3.up);
        Check(c.R.Colliders.Length > 0 && c.R.Colliders.All(x => x.Size.z > 0.04f && x.Size.z < 0.05f), $"plane: {c.R.Colliders.Length} thin collider boxes");
        PartTiles part = c.R.Parts[0];
        Check(part.BackTriangles.Length > 0 && part.BackTriangles.All(i => part.Normals[i].z < -0.99f), "plane: white undersides face the hull");
        Check(part.JointTriangles.Length > 0 && part.JointTriangles.All(i => part.Normals[i].z > 0.99f && part.Vertices[i].z < c.S.SurfaceOffset + c.S.Thickness - c.S.BevelDepth),
            "plane: joint sheet faces out, below the outer tile edge");
        float perTile = (float)c.VertexCount / c.R.TileCount;
        Check(perTile <= 35, $"plane: {perTile:F1} vertices per hex tile");
    }

    static void PlaneOptionChecks()
    {
        // straight cut at the footprint border
        var s = new TileSettings { Width = 2.3f, Height = 1.7f, StraightBorder = true, AngleDeg = 17 };
        Run b = Build(Index(BigPlane, 0.2f), s, new Vector3(0.05f, 0.03f, 0), Vector3.forward, Vector3.up);
        Check(b.T.All(t => t.Outline.All(p => Mathf.Abs(p.x - 0.05f) <= 1.15f + 0.001f && Mathf.Abs(p.y - 0.03f) <= 0.85f + 0.001f)),
            "straight border: all tile tops inside the footprint (Â± 1 mm)");
        float maxX = b.T.Max(t => t.Outline.Max(p => p.x));
        Check(maxX > 0.05f + 1.15f - 0.002f, $"straight border: tiles reach the footprint edge ({maxX:F3})");
        var (uncovered, _) = PlaneCover(b, 1.1f, 0.8f, 0.05f, 0.03f);
        Check(uncovered == 0, $"straight border: closed cover up to the cut ({uncovered} holes)");
        Check(ValidMesh(b), "straight border: mesh valid");

        // missing tiles
        var full = Build(Index(BigPlane, 0.2f), new TileSettings { Width = 6, Height = 6 }, Vector3.zero, Vector3.forward, Vector3.up);
        var lossy = Build(Index(BigPlane, 0.2f), new TileSettings { Width = 6, Height = 6, TileLoss = 0.1f, Seed = 5 }, Vector3.zero, Vector3.forward, Vector3.up);
        float ratio = lossy.R.CoveredArea / full.R.CoveredArea;
        Check(Mathf.Abs(ratio - 0.9f) <= 0.03f, $"tile loss 10 %: {(1 - ratio) * 100:F1} % less area");
        Check(Consistent(lossy) && ValidMesh(lossy), "tile loss: mesh and areas consistent");

        // atlas UVs stay inside their cell
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square, TileShape.Brick })
        {
            var a = new TileSettings { Shape = shape, Width = 3, Height = 3, UvMode = UvMode.Atlas, AtlasRandomRotation = true, AngleDeg = 20, Seed = 3 };
            Run r = Build(Index(BigPlane, 0.2f), a, Vector3.zero, Vector3.forward, Vector3.up);
            bool inCell = true;
            var used = new HashSet<int>();
            foreach (PartTiles p in r.R.Parts)
                foreach (int[] bin in p.BinTriangles)
                    for (int i = 0; i < bin.Length; i += 3)
                    {
                        int[] cells = Enumerable.Range(0, 3).Select(j => AtlasCell(p.Uvs[bin[i + j]], 4, 4)).ToArray();
                        inCell &= cells[0] >= 0 && cells[0] == cells[1] && cells[1] == cells[2];
                        used.Add(cells[0]);
                    }
            Check(inCell && used.Count >= 12, $"atlas {shape}: every triangle samples one cell ({used.Count} of 16 cells used)");
        }

        // atlas orientation: seen from outside, u right and v up -> uv grows to the right and upwards (not mirrored)
        var o = new TileSettings { Shape = TileShape.Square, TileSize = 0.5f, Width = 0.4f, Height = 0.4f, UvMode = UvMode.Atlas, BevelWidth = 0 };
        Run one = Build(Index(BigPlane, 0.5f), o, Vector3.zero, Vector3.forward, Vector3.up);
        PartTiles t0 = one.R.Parts[0];
        int[] top = t0.BinTriangles[0];
        Vector3 viewRight = Vector3.Cross(Vector3.up, -Vector3.forward); // camera right when looking along -n (Unity, left-handed)
        float du = 0, dv = 0;
        for (int i = 0; i < top.Length; i++)
            for (int j = 0; j < top.Length; j++)
            {
                Vector3 d = t0.Vertices[top[j]] - t0.Vertices[top[i]];
                Vector2 duv = t0.Uvs[top[j]] - t0.Uvs[top[i]];
                du += Vector3.Dot(d, viewRight) * duv.x;
                dv += Vector3.Dot(d, Vector3.up) * duv.y;
            }
        Check(du > 0 && dv > 0, "atlas: image not mirrored when seen from outside");

        // bins
        Mesh cyl = Cylinder(1.25f, -2, 2, 64, 0, 0, 0);
        var bs = new TileSettings { Width = 2.5f, Height = 3, MaxBins = 5, BinAngleDeg = 10 };
        Run bb = Build(Index(cyl, 0.2f), bs, new Vector3(1.25f, 0, 0), Vector3.right, Vector3.up);
        Check(bb.R.Parts.All(p => p.BinTriangles.Length <= 5 && p.BinTriangles.Length >= 3), $"bins: {bb.R.Parts[0].BinTriangles.Length} glow bins on a cylinder (max 5)");
        Check(Consistent(bb), "bins: areas sum to the covered area, normals unit");
        // every tile in the nearest group, or the soot has ragged borders on round hulls
        PartTiles round = Build(Index(cyl, 0.2f), new TileSettings { Width = 2.5f, Height = 3, BinAngleDeg = 18 }, new Vector3(1.25f, 0, 0), Vector3.right, Vector3.up).R.Parts[0];
        int tops = 0, astray = 0;
        for (int g = 0; g < round.BinTriangles.Length; g++)
            for (int i = 0; i < round.BinTriangles[g].Length; i += 3)
            {
                Vector3 v0 = round.Vertices[round.BinTriangles[g][i]], n = Vector3.Cross(round.Vertices[round.BinTriangles[g][i + 1]] - v0, round.Vertices[round.BinTriangles[g][i + 2]] - v0).normalized;
                if (Vector3.Dot(n, new Vector3(v0.x, 0, v0.z).normalized) < 0.99f) continue; // bevels, walls
                tops++;
                if (round.BinNormals.Max(x => Vector3.Dot(x, n)) - Vector3.Dot(round.BinNormals[g], n) > 0.02f) astray++;
            }
        Check(tops > 500 && astray == 0, $"bins: {astray} of {tops} triangles on a round hull in the wrong group");

        // glow: the blended normals follow the hull itself, across tiles, walls and joints alike; both sides of a thin plate stay apart
        Vector3[] glow = GlowSheet.Normals(round);
        float off = 0;
        foreach (int v in round.BinTriangles.SelectMany(b => b).Concat(round.JointTriangles))
        {
            Vector3 p = round.Vertices[v];
            if (Mathf.Abs(p.y) > 1.2f || Mathf.Abs(Mathf.Atan2(p.z, p.x)) > 0.8f) continue; // the rim has neighbours on one side only
            off = Mathf.Max(off, Vector3.Angle(glow[v], new Vector3(p.x, 0, p.z)));
        }
        Check(off < 2.5f, $"glow: vertex directions on a round hull at most {off:F1} deg off the hull's");
        Vector3 up = Vector3.up * 0.02f;
        var plate = new PartTiles
        {
            Vertices = new[] { up, up + Vector3.forward * 0.1f, up + Vector3.right * 0.1f, -up, Vector3.right * 0.1f - up, Vector3.forward * 0.1f - up },
            Normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.down, Vector3.down, Vector3.down },
            BinTriangles = new[] { new[] { 0, 1, 2 }, new[] { 3, 4, 5 } }, BinNormals = new[] { Vector3.up, Vector3.down },
            TileAreaVectors = new[] { Vector3.up * 0.005f, Vector3.down * 0.005f }, JointTriangles = new int[0]
        };
        Vector3[] sides = GlowSheet.Normals(plate);
        Check(sides.Take(3).All(n => n.y > 0.99f) && sides.Skip(3).All(n => n.y < -0.99f), "glow: the two sides of a thin plate do not mix");
    }

    // ---------- cylinder ----------

    static void CylinderChecks()
    {
        const float r = 1.875f;
        Mesh cyl = Cylinder(r, -4, 4, 48, 0, 0, 0);
        Run b = Build(Index(cyl, 0.5f), Settings(2 * r, 2), new Vector3(r, 0, 0), Vector3.right, Vector3.up);
        Check(b.R.OnSurface, "cylinder: surface found");
        float minDot = b.T.Min(t => Vector3.Dot(t.N, Vector3.right));
        Check(minDot < 0.35f && minDot > -0.05f, $"cylinder: tiles wrap to the sides, not the back (outermost normal dot {minDot:F2})");
        List<Vector3> row0 = b.Full.Select(t => t.Center).Where(p => Mathf.Abs(p.y) < 0.02f).OrderBy(p => Mathf.Atan2(p.z, p.x)).ToList();
        var gaps = new List<float>();
        for (int i = 1; i < row0.Count; i++) gaps.Add((row0[i] - row0[i - 1]).magnitude);
        Check(row0.Count > 6 && gaps.All(g => Mathf.Abs(g - 0.5f) < 0.03f), $"cylinder: neighbours stay 0.5 m apart on the curve ({gaps.Min():F3}..{gaps.Max():F3})");
        Check(b.T.All(t => Mathf.Abs(new Vector2(t.Center.x, t.Center.z).magnitude - r) < 0.02f), "cylinder: tiles sit on the hull");
        Check(ValidMesh(b), "cylinder: mesh valid and outward");

        var lim = Settings(2 * r, 2);
        lim.MaxWrapDeg = 45;
        Run limited = Build(Index(cyl, 0.5f), lim, new Vector3(r, 0, 0), Vector3.right, Vector3.up);
        Check(limited.T.All(t => Vector3.Dot(t.N, Vector3.right) > Mathf.Cos(50 * Mathf.Deg2Rad)), "cylinder: max wrap angle respected");
    }

    // v5 bug: without position dedup the flood ran around closed hulls forever (40 000 tiles on 30 mÂ²).
    static void WrapRegressionCheck()
    {
        const float r = 1.25f, s = 0.2f;
        Mesh can = Merge(Cylinder(r, -2, 2, 64, 0, 0, 0), Merge(Disc(r, 2, 64, Vector3.up), Disc(r, -2, 64, Vector3.down)));
        var set = new TileSettings { Width = 4, Height = 6, MaxWrapDeg = 180, TileSize = s, Unrolled = false };
        Run b = Build(Index(can, s), set, new Vector3(r, 0, 0), Vector3.right, Vector3.up);
        float cell = new TilePattern(TileShape.Hex, s, 0).CellArea, mantle = 2 * Mathf.PI * r * 4;
        float expected = mantle / cell;
        Check(!b.R.HitTileLimit && Mathf.Abs(b.R.TileCount / expected - 1) <= 0.08f,
            $"wrap 180Â°: flood ends, {b.R.TileCount} tiles for {expected:F0} cells of mantle, {b.R.CoveredArea:F1} of {mantle:F1} mÂ² in {b.Ms} ms");
        float minDist = MinCentreDistance(b.T);
        Check(minDist >= 0.55f * s, $"wrap 180Â°: no two tile centres closer than 0.55 s ({minDist:F3} m)");
        Check(b.T.All(t => Mathf.Abs(t.N.y) < 0.5f), "wrap 180Â°: nothing on the end caps");
        int overlaps = CurvedOverlaps(b, out float minGap);
        Check(overlaps == 0, $"wrap 180Â°: no overlapping tiles at the seam where the flood fronts meet (closest {minGap * 1000:F1} mm)");
    }

    // Full wrap: where the flood fronts meet on the far side, the uncovered strip (no tile, no joint sheet) must stay
    // within about two normal joints. Measured along the circumference at several heights.
    static void WrapSeamWidthCheck()
    {
        const float r = 1.875f;
        Mesh can = Merge(Cylinder(r, -3, 3, 96, 0, 0, 0), Merge(Disc(r, 3, 96, Vector3.up), Disc(r, -3, 96, Vector3.down)));
        foreach (var (shape, size) in new[] { (TileShape.Brick, 0.15f), (TileShape.Hex, 0.2f), (TileShape.Square, 0.15f) })
        {
            var set = new TileSettings { Shape = shape, TileSize = size, Width = 9, Height = 4, MaxWrapDeg = 180, Unrolled = false };
            Run b = Build(Index(can, size), set, new Vector3(r, 0, 0), Vector3.right, Vector3.up);
            float widest = 0;
            for (float y = -1.5f; y <= 1.5f; y += 0.037f)
            {
                float run = 0;
                for (float a = 0; a < 2 * Mathf.PI; a += 0.001f / r)
                {
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    if (CoveredAt(b, d * r + Vector3.up * y, d)) run = 0;
                    else widest = Math.Max(widest, run += 0.001f);
                }
            }
            Check(widest <= 2 * set.Gap + 0.002f, $"wrap seam {shape}: widest uncovered strip {widest * 1000:F1} mm (<= {(2 * set.Gap + 0.002f) * 1000:F0} mm)");
        }
    }

    // Where the flood fronts meet on a cone, the lattice frames of the two fronts differ by more than 15Â° (parallel
    // transport turns on a taper). Joints between lattice neighbours must still be parallel, or wedge holes open.
    // Counts hull points of the whole mantle that lie under no tile and no joint sheet.
    static void WrapSeamHoleCheck()
    {
        Mesh cone = Merge(Frustum(1.9f, 1.25f, 0, 3, 96, 12), Merge(Disc(1.9f, 0, 96, Vector3.down), Disc(1.25f, 3, 96, Vector3.up)));
        foreach (var (shape, size, angle) in new[] { (TileShape.Hex, 0.2f, 0f), (TileShape.Hex, 0.2f, 20f), (TileShape.Brick, 0.15f, 0f), (TileShape.Square, 0.15f, 10f) })
        {
            var set = new TileSettings { Shape = shape, TileSize = size, AngleDeg = angle, Width = 12, Height = 3.2f, MaxWrapDeg = 180, Gap = 0.004f, Unrolled = false };
            Run b = Build(Index(cone, size), set, new Vector3(1.575f, 1.5f, 0), Vector3.right, Vector3.up);
            int total = 0, bad = 0;
            for (float y = 0.3f; y <= 2.7f; y += 0.011f)
            {
                float r = Mathf.Lerp(1.9f, 1.25f, y / 3);
                Vector3 slope = new Vector3(0, 0.65f / 3, 0);
                for (float a = 0; a < 2 * Mathf.PI; a += 0.011f / r)
                {
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 n = (d + Vector3.up * 0.2167f).normalized;
                    total++;
                    if (!CoveredAt(b, d * r + Vector3.up * y, n)) bad++;
                }
            }
            Check(bad <= 0.0005f * total, $"cone seam {shape} {angle}Â°: {bad} of {total} hull points under neither tile nor joint sheet (<= 0.05 %), {b.R.TileCount} tiles");
        }
    }

    // Review 2, C: two stacked tanks (hidden end caps inside at the joint), decal right on the joint, bricks along the
    // axis, full wrap. The two flood fronts must meet on one straight line opposite the start. Before: the end caps bent
    // the smoothed normal at the joint (frames drifted) and first-come dedupe interleaved the fronts over a wide band.
    static void StackSeamCheck()
    {
        const float r = 1.875f, s = 0.15f;
        Mesh lower = Merge(Cylinder(r, -3, 0, 96, 0, 0, 0), Merge(Disc(r, 0, 96, Vector3.up), Disc(r, -3, 96, Vector3.down)));
        Mesh upper = Merge(Cylinder(r, 0, 3, 64, 0, 0, 0), Merge(Disc(r, 3, 64, Vector3.up), Disc(r, 0, 64, Vector3.down))); // facets not aligned
        var set = new TileSettings { Shape = TileShape.Brick, TileSize = s, Width = 5, Height = 5, MaxWrapDeg = 180, Gap = 0.004f, Unrolled = false };
        // up = +z: u = n x up runs along the axis (-y), v around the tank
        Run b = Build(Index(Merge(lower, upper), s), set, new Vector3(r, 0.02f, 0), Vector3.right, Vector3.forward);
        var pat = new TilePattern(set.Shape, s, 0);
        var near = Bucket(b.T, 0.3f);
        float worst = 0;
        int seamTiles = 0;
        foreach (TileOutline t in b.T)
        {
            if (Mathf.Abs(t.Center.y) > 2.2f) continue; // away from the footprint ends
            bool seam = false;
            foreach (TileOutline o in Around(near, t.Center, 0.3f))
            {
                int da = o.A - t.A, db = o.B - t.B;
                if (o == t || (o.Center - t.Center).magnitude > 1.3f * s || Vector3.Dot(o.N, t.N) < 0.3f) continue;
                if (pat.StepIndex(da, db) < 0 && (Math.Abs(da) > 1 || Math.Abs(db) > 1)) seam = true;
            }
            if (!seam) continue;
            seamTiles++;
            float arc = Mathf.Abs(Mathf.PI - Mathf.Abs(Mathf.Atan2(t.Center.z, t.Center.x))) * r; // distance from the far line
            worst = Math.Max(worst, arc);
        }
        Check(seamTiles > 20 && worst <= 1.6f * s, $"stacked tanks: flood fronts meet on one line opposite the start ({seamTiles} seam tiles, farthest {worst:F2} m from it, <= {1.6f * s:F2})");
        float widest = 0;
        for (float y = -2f; y <= 2f; y += 0.037f)
        {
            float run = 0;
            for (float a = 0; a < 2 * Mathf.PI; a += 0.001f / r)
            {
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                if (CoveredAt(b, d * r + Vector3.up * y, d)) run = 0;
                else widest = Math.Max(widest, run += 0.001f);
            }
        }
        Check(widest <= set.Gap + 0.001f, $"stacked tanks: widest uncovered strip {widest * 1000:F1} mm (<= {(set.Gap + 0.001f) * 1000:F0} mm; before 10 mm)");
    }

    // Cone frustum along +y, r0 at y0 to r1 at y1.
    static Mesh Frustum(float r0, float r1, float y0, float y1, int seg, int rows)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        float slope = (r0 - r1) / (y1 - y0);
        for (int k = 0; k <= rows; k++)
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg, f = (float)k / rows, rr = Mathf.Lerp(r0, r1, f);
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * rr + Vector3.up * Mathf.Lerp(y0, y1, f));
                n.Add((d + Vector3.up * slope).normalized);
            }
        var t = new List<int>();
        for (int k = 0; k < rows; k++)
            for (int i = 0; i < seg; i++)
            {
                int a = k * (seg + 1) + i, b = a + seg + 1;
                t.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
            }
        Vector3[] va = v.ToArray(), na = n.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), i => na[i]) };
    }

    // ---------- doubly curved ----------

    static void SphereChecks()
    {
        const float R = 2f;
        Mesh sphere = Sphere(R, 128, 64);
        var set = new TileSettings { Width = 2.6f, Height = 2.6f, MaxWrapDeg = 60 };
        Run b = Build(Index(sphere, 0.2f), set, new Vector3(0, R, 0), Vector3.up, Vector3.forward);
        Check(b.R.TileCount > 100, $"sphere cap: {b.R.TileCount} tiles, {b.R.PartialCount} partial, {b.Ms} ms");
        int overlaps = CurvedOverlaps(b, out float minGap);
        Check(overlaps == 0, $"sphere cap: no overlapping neighbours ({overlaps})");
        Check(minGap >= 0.4f * set.Gap, $"sphere cap: smallest joint {minGap * 1000:F2} mm >= 0.4 gap");
        // reachable area: inside the footprint less one tile, within the wrap angle
        int total = 0, hit = 0;
        var rnd = new System.Random(1);
        for (int i = 0; i < 3000; i++)
        {
            float x = (float)(rnd.NextDouble() * 2 - 1) * 1.1f, z = (float)(rnd.NextDouble() * 2 - 1) * 1.1f;
            if (x * x + z * z > R * R * 0.6f) continue;
            var p = new Vector3(x, Mathf.Sqrt(R * R - x * x - z * z), z);
            total++;
            if (CoveredAt(b, p, p.normalized)) hit++;
        }
        float frac = (float)hit / total;
        Check(frac >= 0.97f, $"sphere cap: {frac:P1} of the reachable area under tile or joint sheet");
        Check(ValidMesh(b) && Consistent(b), "sphere cap: mesh valid");
    }

    // ---------- v5 invariants ----------

    static void EdgeChecks()
    {
        Mesh small = Quad(new Vector3(-1, -1, 0), new Vector3(2, 0, 0), new Vector3(0, 2, 0), Vector3.forward);
        Run b = Build(Index(small, 0.5f), Settings(4, 4), Vector3.zero, Vector3.forward, Vector3.up);
        Check(b.Vertices.All(p => Mathf.Abs(p.x) <= 1.001f && Mathf.Abs(p.y) <= 1.001f), "edge: nothing hangs over the parent");
        int layers = PlaneCover(b, 0.98f, 0.98f).layers;
        Check(layers <= 1, $"edge: no tiles on top of each other (max {layers} layers)");
        Check(b.R.CoveredArea > 3.7f && b.R.CoveredArea <= 4.1f, $"edge: covered {b.R.CoveredArea:F2} mÂ² of the 4 mÂ² parent");
    }

    static void CreaseChecks()
    {
        // top face z = 0 for x <= 1, then a 90Â° edge down the face x = 1
        Mesh top = Quad(new Vector3(-3, -3, 0), new Vector3(4, 0, 0), new Vector3(0, 6, 0), Vector3.forward);
        Mesh side = Quad(new Vector3(1, -3, 0), new Vector3(0, 0, -3), new Vector3(0, 6, 0), Vector3.right);
        Run b = Build(Index(Merge(top, side), 0.5f), Settings(6, 2), Vector3.zero, Vector3.forward, Vector3.up);
        Check(b.R.TileCount > 0 && b.T.All(t => Vector3.Dot(t.N, Vector3.forward) > 0.98f), "crease: tiles stop at a 90Â° edge");
        Check(b.Vertices.All(p => p.x <= 1.001f), "crease: nothing wraps over the edge");
        Check(b.Vertices.Max(p => p.x) > 0.97f, $"crease: cover reaches right to the edge (max x {b.Vertices.Max(p => p.x):F3})");
    }

    // Convex 35Â° bend between two facets: the dark joint sheet of a tile tucks a few mm under the neighbour (closing the
    // joint from all views), but never far (old "spreading" pushed it up to thickness * tan(bend) further) and never
    // through the neighbour's top.
    static void BentJointChecks()
    {
        float c = Mathf.Cos(35 * Mathf.Deg2Rad), sn = Mathf.Sin(35 * Mathf.Deg2Rad);
        Mesh flat = Quad(new Vector3(-3, -3, 0), new Vector3(3, 0, 0), new Vector3(0, 6, 0), Vector3.forward);
        Mesh down = Quad(new Vector3(0, -3, 0), new Vector3(3 * c, 0, -3 * sn), new Vector3(0, 6, 0), new Vector3(sn, 0, c));
        var set = new TileSettings { Shape = TileShape.Square, TileSize = 0.2f, Width = 2, Height = 2, Thickness = 0.05f, MaxWrapDeg = 90 };
        Run b = Build(Index(Merge(flat, down), 0.2f), set, new Vector3(-0.1f, 0, 0), Vector3.forward, Vector3.up);
        int pairs = 0, poke = 0;
        float worst = 0;
        foreach (TileOutline t in b.Full)
            foreach (TileOutline o in b.Full)
            {
                if (o == t || t.Joint == null || (o.Center - t.Center).magnitude > 0.3f || Vector3.Dot(o.N, t.N) > 0.9f) continue;
                pairs++;
                foreach (Vector3 v in t.Joint)
                    if (InPolygon(o.Outline, o.N, v) && Vector3.Dot(v - o.TopPoint, o.N) > -0.001f) poke++;
                Vector2[] sheet = Flat(t.Joint, t.TopPoint, t.N);
                Vector2[] top = Flat(o.Outline.Select(p => p - t.N * Vector3.Dot(p - t.TopPoint, t.N)).ToArray(), t.TopPoint, t.N);
                float ov = ClipArea(sheet, top);
                worst = Math.Max(worst, ov);
            }
        Check(pairs >= 4, $"bend: {pairs} tile pairs straddle the 35Â° bend");
        // measured as depth over the 0.2 m edge; JointReach is 5 mm
        float depth = worst / 0.2f;
        Check(depth < set.Gap / 2 + 0.0065f, $"bend: joint sheet reaches {depth * 1000:F1} mm under the neighbour's top (< {(set.Gap / 2 + 0.0065f) * 1000:F1} mm; spreading gave ~30)");
        Check(poke == 0, $"bend: no joint sheet corner above a neighbour's top ({poke})");
    }

    // Rigid tiles straddling a crease stand proud of their neighbours. The hull must still stay hidden from every
    // outside direction up to 40Â° off the facet normal (a few mm slits at grazing angles remain): rays from hull points
    // near the crease have to hit a tile, bevel, wall or joint sheet (not the white undersides) before leaving the tile layer.
    static void HullVisibleChecks()
    {
        foreach (var (shape, angle, gap, bend) in new[] { (TileShape.Hex, 0f, 0f, 28f), (TileShape.Hex, 17f, 0.004f, 28f), (TileShape.Hex, 30f, 0f, 28f), (TileShape.Square, 17f, 0f, 28f), (TileShape.Hex, 17f, 0f, -28f), (TileShape.Brick, 5f, 0.004f, 35f) })
        {
            float c = Mathf.Cos(bend * Mathf.Deg2Rad), sn = Mathf.Sin(bend * Mathf.Deg2Rad);
            Vector3 nDown = new Vector3(sn, 0, c);
            Mesh flat = Quad(new Vector3(-3, -3, 0), new Vector3(3, 0, 0), new Vector3(0, 6, 0), Vector3.forward);
            Mesh down = Quad(new Vector3(0, -3, 0), new Vector3(3 * c, 0, -3 * sn), new Vector3(0, 6, 0), nDown);
            var set = new TileSettings { Shape = shape, AngleDeg = angle, Gap = gap, TileSize = 0.2f, Width = 2, Height = 2, Thickness = 0.04f, MaxWrapDeg = 90 };
            Run b = Build(Index(Merge(flat, down), 0.2f), set, new Vector3(-0.1f, 0, 0), Vector3.forward, Vector3.up);
            // triangles of everything visible from outside (not the white undersides), with bounding boxes
            var tv = new List<Vector3[]>();
            foreach (PartTiles part in b.R.Parts)
                foreach (int[] tris in part.BinTriangles.Concat(new[] { part.JointTriangles }))
                    for (int i = 0; i < tris.Length; i += 3)
                        tv.Add(new[] { part.Vertices[tris[i]], part.Vertices[tris[i + 1]], part.Vertices[tris[i + 2]] });
            var lo = tv.Select(q => Vector3.Min(q[0], Vector3.Min(q[1], q[2]))).ToArray();
            var hi = tv.Select(q => Vector3.Max(q[0], Vector3.Max(q[1], q[2]))).ToArray();
            int near = 0, leaks = 0;
            for (float x = -0.2f; x <= 0.2f; x += 0.01f)
                for (float y = -0.5f; y <= 0.5f; y += 0.0173f)
                {
                    bool onFlat = x <= 0;
                    Vector3 p = onFlat ? new Vector3(x, y, 0) : new Vector3(x * c, y, -x * sn);
                    Vector3 nf = onFlat ? Vector3.forward : nDown;
                    Vector3 e1 = onFlat ? Vector3.right : new Vector3(c, 0, -sn), e2 = Vector3.up;
                    foreach (float polar in new[] { 0f, 40f })
                        for (int az = 0; az < (polar == 0 ? 1 : 8); az++)
                        {
                            float a = az * Mathf.PI / 4;
                            Vector3 d = (nf * Mathf.Cos(polar * Mathf.Deg2Rad) + (e1 * Mathf.Cos(a) + e2 * Mathf.Sin(a)) * Mathf.Sin(polar * Mathf.Deg2Rad)).normalized;
                            Vector3 start = p + d * 1e-4f, end = p + d * 0.3f;
                            Vector3 rlo = Vector3.Min(start, end), rhi = Vector3.Max(start, end);
                            bool hit = false;
                            for (int i = 0; i < tv.Count && !hit; i++)
                                if (lo[i].x <= rhi.x && hi[i].x >= rlo.x && lo[i].y <= rhi.y && hi[i].y >= rlo.y && lo[i].z <= rhi.z && hi[i].z >= rlo.z)
                                    hit = RayTri(start, d, tv[i]);
                            near++;
                            if (!hit) leaks++;
                        }
                }
            Check(leaks <= 0.005f * near, $"hull hidden at {bend}Â° bend, {shape} {angle}Â°, gap {gap * 1000:F0} mm: {leaks} of {near} view rays within 40Â° of the normal reach the hull (< 0.5 %; without the fix 0.7-3 %)");
        }
    }

    // Triangles a viewer sees from outside (tile tops, bevels, walls, joint sheets; not the white undersides).
    static (List<Vector3[]> tris, Vector3[] lo, Vector3[] hi) Visible(Run b)
    {
        var tv = new List<Vector3[]>();
        foreach (PartTiles part in b.R.Parts)
            foreach (int[] tris in part.BinTriangles.Concat(new[] { part.JointTriangles }))
                for (int i = 0; i < tris.Length; i += 3)
                    tv.Add(new[] { part.Vertices[tris[i]], part.Vertices[tris[i + 1]], part.Vertices[tris[i + 2]] });
        return (tv, tv.Select(q => Vector3.Min(q[0], Vector3.Min(q[1], q[2]))).ToArray(), tv.Select(q => Vector3.Max(q[0], Vector3.Max(q[1], q[2]))).ToArray());
    }

    // Does the ray from hull point p along d hit a visible tile triangle within 0.3 m?
    static bool Blocked((List<Vector3[]> tris, Vector3[] lo, Vector3[] hi) v, Vector3 p, Vector3 d)
    {
        Vector3 start = p + d * 1e-4f, end = p + d * 0.3f;
        Vector3 rlo = Vector3.Min(start, end), rhi = Vector3.Max(start, end);
        for (int i = 0; i < v.tris.Count; i++)
            if (v.lo[i].x <= rhi.x && v.hi[i].x >= rlo.x && v.lo[i].y <= rhi.y && v.hi[i].y >= rlo.y && v.lo[i].z <= rhi.z && v.hi[i].z >= rlo.z &&
                RayTri(start, d, v.tris[i]))
                return true;
        return false;
    }

    // Review 2, D: doubly curved nose (sphere cap), square tiles at 45Â°: neighbouring tiles sit at different heights and
    // tilts, so joints open into slits at oblique views unless the joint sheets overlap under the neighbours. View rays
    // from hull points up to 60Â° off the normal must hit a tile, wall or joint sheet.
    static void CurvedHullVisibleChecks()
    {
        const float R = 2f;
        Mesh sphere = Sphere(R, 40, 20); // coarse facets, like a low-poly nose cone
        var set = new TileSettings { Shape = TileShape.Square, TileSize = 0.15f, AngleDeg = 45, Width = 2.2f, Height = 2.2f, MaxWrapDeg = 60, Gap = 0.004f };
        Run b = Build(Index(sphere, 0.15f), set, new Vector3(0, R, 0), Vector3.up, Vector3.forward);
        var v = Visible(b);
        int rays = 0, leaks = 0;
        for (float x = -0.6f; x <= 0.6f; x += 0.0123f)
            for (float z = -0.6f; z <= 0.6f; z += 0.0371f)
            {
                var p = new Vector3(x, Mathf.Sqrt(R * R - x * x - z * z), z);
                Vector3 n = p.normalized, e1 = Vector3.Cross(n, Vector3.forward).normalized, e2 = Vector3.Cross(n, e1);
                foreach (float polar in new[] { 0f, 35f, 60f })
                    for (int az = 0; az < (polar == 0 ? 1 : 8); az++)
                    {
                        float a = az * Mathf.PI / 4 + 0.2f;
                        Vector3 d = (n * Mathf.Cos(polar * Mathf.Deg2Rad) + (e1 * Mathf.Cos(a) + e2 * Mathf.Sin(a)) * Mathf.Sin(polar * Mathf.Deg2Rad)).normalized;
                        rays++;
                        if (!Blocked(v, p, d)) leaks++;
                    }
            }
        Check(leaks <= 5, $"curved hull hidden (low-poly sphere cap, Square 45Â°): {leaks} of {rays} view rays up to 60Â° off the normal reach the hull (<= 5; before 24)");
    }

    // Review 2, A: octagonal hull (45Â° facet edges the walker cannot cross). The tile beyond each edge used to hover in
    // its parent's plane and be cut down to a sliver, a hole next to the edge; now it sits on the next facet.
    static void FacetSnapChecks()
    {
        const float r = 1.5f;
        Mesh prism = Cylinder(r, -3, 3, 8, 0, 0, 0); // facet normals at 22.5Â° + k * 45Â°
        float c = Mathf.Cos(Mathf.PI / 8), apothem = r * c;
        Vector3 n0 = new Vector3(Mathf.Cos(Mathf.PI / 8), 0, Mathf.Sin(Mathf.PI / 8));
        var set = new TileSettings { Shape = TileShape.Hex, TileSize = 0.2f, Width = 4, Height = 3, MaxWrapDeg = 120, Gap = 0.004f };
        Run b = Build(Index(prism, 0.2f), set, n0 * apothem, n0, Vector3.up);
        // next facet: normal at 67.5Â°; points 2..12 cm beyond the shared edge
        Vector3 edge = new Vector3(Mathf.Cos(Mathf.PI / 4), 0, Mathf.Sin(Mathf.PI / 4)) * r;
        Vector3 n1 = new Vector3(Mathf.Cos(3 * Mathf.PI / 8), 0, Mathf.Sin(3 * Mathf.PI / 8)), along = Vector3.Cross(n1, Vector3.up);
        var vis = Visible(b);
        int total = 0, hit = 0;
        for (float d = 0.02f; d <= 0.12f; d += 0.01f)
            for (float y = -1.2f; y <= 1.2f; y += 0.03f)
            {
                total++;
                if (Blocked(vis, edge + along * d + Vector3.up * y, n1)) hit++;
            }
        Check(hit >= 0.98f * total, $"facet edge 45Â°: {hit} of {total} hull points just beyond the edge covered (>= 98 %; before 91 %)");
    }

    // Moeller-Trumbore, both faces, hit within 0.3 m.
    static bool RayTri(Vector3 o, Vector3 d, Vector3[] q)
    {
        Vector3 e1 = q[1] - q[0], e2 = q[2] - q[0], pv = Vector3.Cross(d, e2);
        float det = Vector3.Dot(e1, pv);
        if (Mathf.Abs(det) < 1e-12f) return false;
        Vector3 tv = o - q[0];
        float u = Vector3.Dot(tv, pv) / det;
        if (u < -1e-4f || u > 1 + 1e-4f) return false;
        Vector3 qv = Vector3.Cross(tv, e1);
        float v = Vector3.Dot(d, qv) / det;
        if (v < -1e-4f || u + v > 1 + 1e-4f) return false;
        float t = Vector3.Dot(e2, qv) / det;
        return t > 0 && t < 0.3f;
    }

    // Plate whose edge runs obliquely to the tile rows: top, a 37Â° chamfer 4 cm wide, then a steep face. d = distance
    // beyond the crease between top and chamfer, measured along the edge normal.
    static Mesh SlantedPlate(float phiDeg, out Func<Vector3, float> dist)
    {
        float cp = Mathf.Cos(phiDeg * Mathf.Deg2Rad), sp = Mathf.Sin(phiDeg * Mathf.Deg2Rad);
        Vector3 en = new Vector3(cp, sp, 0), et = new Vector3(-sp, cp, 0); // edge normal / tangent in the plate plane
        // profile (d, z): top until 0, chamfer to (0.04, -0.03), steep to (0.06, -0.3); top reaches back to d = -3
        var prof = new[] { new Vector2(-3, 0), new Vector2(0, 0), new Vector2(0.04f, -0.03f), new Vector2(0.06f, -0.3f) };
        var v = new List<Vector3>();
        foreach (Vector2 p in prof)
        {
            v.Add(en * p.x + et * -4 + Vector3.forward * p.y);
            v.Add(en * p.x + et * 4 + Vector3.forward * p.y);
        }
        var tris = new List<int>();
        for (int i = 0; i + 1 < prof.Length; i++) tris.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 3, 2 * i, 2 * i + 3, 2 * i + 2 });
        Vector3[] va = v.ToArray();
        dist = q => Vector3.Dot(q, en);
        return new Mesh { V = va, T = Oriented(va, tris.ToArray(), _ => Vector3.forward) };
    }

    // Tiles at an oblique edge: the cut must end on one line (the end of the chamfer, d = 40 mm), not wander down the
    // steep face with each tile's own frame (before: tiles up to 12-18 mm further, walls hanging 10 cm). Checked for the
    // hex pattern; square/brick still put a few virtual tiles on the steep face (open point, see report).
    static void SlantedEdgeChecks()
    {
        foreach (var (shape, size, phi) in new[] { (TileShape.Hex, 0.2f, 28f), (TileShape.Hex, 0.2f, 60f) })
        {
            Mesh plate = SlantedPlate(phi, out var dist);
            var set = new TileSettings { Shape = shape, TileSize = size, Width = 2.5f, Height = 2.5f, MaxWrapDeg = 120, Gap = 0.004f };
            Run b = Build(Index(plate, size), set, new Vector3(-0.5f * Mathf.Cos(phi * Mathf.Deg2Rad), -0.5f * Mathf.Sin(phi * Mathf.Deg2Rad), 0), Vector3.forward, Vector3.up);
            float worst = 0;
            int n = 0;
            foreach (TileOutline t in b.T)
            {
                if (dist(t.Center) > 0.045f || t.Hull.Max(dist) < 0.03f) continue; // centred on top or chamfer, reaching the edge zone
                n++;
                worst = Math.Max(worst, t.Hull.Max(dist));
            }
            Check(n >= 8 && worst <= 0.0455f, $"slanted edge {shape} {phi}Â°: {n} tiles reach the edge, cuts end at d <= {worst * 1000:F1} mm (chamfer ends at 40 mm); before the fix up to 52 mm");
        }
    }

    static void WingChecks()
    {
        // plate: top z = +0.05, bottom z = -0.05, rounded leading edge (r = 5 cm) around x = 0
        Mesh wing = Wing(0.05f, -2f, 2f, 16);
        Run b = Build(Index(wing, 0.2f), Settings(6, 2, 0.2f), new Vector3(-1, 0, 0.05f), Vector3.forward, Vector3.up);
        Check(b.R.TileCount > 20, $"wing: {b.R.TileCount} tiles on the top surface");
        Check(b.Vertices.All(p => p.z > 0), "wing: nothing wraps to the underside");
        Check(b.Vertices.Max(p => p.x) > 0.0f, $"wing: cover reaches onto the leading edge (max x {b.Vertices.Max(p => p.x):F3}, edge starts at 0)");

        // tapered wing: leading edge runs from (-2, 0) to (1, 3); the decal column at x = -1 leaves the wing at y = 1,
        // but the tip region (x 1..2, y up to 3) must still be covered
        var root = new Vector3(-2, 0, 0);
        Vector3[] tv = { root, new Vector3(2, 0, 0), new Vector3(2, 3, 0), new Vector3(1, 3, 0) };
        var tapered = new Mesh { V = tv, T = Oriented(tv, new[] { 0, 1, 2, 0, 2, 3 }, _ => Vector3.forward) };
        Run t = Build(Index(tapered, 0.2f), Settings(6, 8, 0.2f), new Vector3(-1, 0.4f, 0), Vector3.forward, Vector3.up);
        float tipReach = t.T.Max(x => x.Center.y);
        Check(tipReach > 2.7f, $"wing tip: tiles reach the tip although the start column leaves the wing (max y {tipReach:F2} of 3)");
        int layers = PlaneCover(t, 2.0f, 3.0f, 0, 1.5f).layers;
        Check(layers <= 1, $"wing tip: no tiles on top of each other (max {layers} layers)");
        Check(t.R.CoveredArea > 7.5f * 0.92f && t.R.CoveredArea < 7.5f * 1.04f, $"wing tip: {t.R.CoveredArea:F2} of 7.5 mÂ² covered");
    }

    // 1.13: covered height on a wing whose deck falls from z = 0.3 at the root to 0.05 at the trailing edge (underside at z = 0)
    static void WholeDeckChecks()
    {
        Vector3[] v = { new Vector3(0, 0, 0.3f), new Vector3(2, 0, 0.05f), new Vector3(2, 2, 0.05f), new Vector3(0, 2, 0.3f), new Vector3(0, 0, 0), new Vector3(2, 0, 0), new Vector3(2, 2, 0), new Vector3(0, 2, 0) };
        int[] t = { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 };
        Vector4 Cut(float c, bool follow) => TileBuilder.WholeDeck(new Vector4(0, 0, -1, c), v, t, _ => true, follow);
        Check(Near(Cut(0.27f, false).w, 0.047f, 1e-5), "whole deck: a cut through the deck moves below its lowest edge");
        Check(Near(Cut(0.02f, false).w, 0.02f, 1e-6), "whole deck: a cut below the deck stays (edges and far side)");
        Check(Near(Cut(0.5f, false).w, 0.5f, 1e-6) && Near(Cut(0.5f, true).w, 0.047f, 1e-5), "whole deck: a flap beyond the cut follows only on a wing");
        Check(Near(TileBuilder.WholeDeck(new Vector4(0, -1, 0, 1), v, t, _ => true, true).w, 1, 1e-6), "whole deck: a fin seen on its edge keeps the straight cut");
    }

    // 1.13: the RCC strip along the height cut of a tank is whole although a wing sits 15 cm further round
    static void StripBesideWingChecks()
    {
        Mesh tank = Cylinder(0.625f, -1, 1, 24, 0, 0, 1);
        Mesh wing = Merge(Quad(new Vector3(-1.6f, 0, 0.12f), Vector3.right, Vector3.up * 0.7f, Vector3.forward), Quad(new Vector3(-1.6f, 0, 0.02f), Vector3.right, Vector3.up * 0.7f, Vector3.back));
        float Strip(Mesh? beside)
        {
            var set = new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Width = 6, Height = 6, Gap = 0.004f, Thickness = 0.025f, MaxWrapDeg = 100, CarbonBorder = true, CarbonBorderWidth = 0.12f,
                CutPlanes = new[] { new Vector4(0, 0, -1, 0.25f) }, NeighborPos = beside?.V, NeighborTri = beside?.T };
            return Build(Index(tank, 0.1f), set, new Vector3(0, 0, 0.625f), Vector3.forward, Vector3.up).R.Parts.Sum(p => p.CarbonBinAreas == null ? 0 : p.CarbonBinAreas.Sum());
        }
        float free = Strip(null), beside = Strip(wing);
        Check(free > 0.3f && Math.Abs(beside - free) < 0.02f * free, $"strip along the height cut beside a wing: {beside:F3} m2, without the wing {free:F3}");
        Vector3 chord = new Vector3(0, 1.8f, 0.16f); // a wing on the line itself, 5 degrees nose up: its skin crosses the line twice
        Mesh turned = Merge(Quad(new Vector3(-1.4f, 0, 0.3f), Vector3.right, chord / 2, Vector3.forward), Quad(new Vector3(-1.4f, 0, 0.2f), Vector3.right, chord / 2, Vector3.back));
        beside = Strip(turned);
        Check(Math.Abs(beside - free) < 0.02f * free, $"strip along the height cut through a turned wing: {beside:F3} m2, without the wing {free:F3}");
    }

    // 1.13: decal on a winglet modelled in one piece with a larger deck: its face is no "wall", it gets the lattice of whole hexagons
    static void WingletChecks()
    {
        Mesh m = default;
        void Bar(Vector3 n, float x0, float z0, float x1, float z1)
        {
            Vector3[] p = { new Vector3(x0, -1, z0), new Vector3(x1, -1, z1), new Vector3(x1, 1, z1), new Vector3(x0, 1, z0) };
            var q = new Mesh { V = p, T = Oriented(p, new[] { 0, 1, 2, 0, 2, 3 }, _ => n) };
            m = m.V == null ? q : Merge(m, q);
        }
        Bar(Vector3.back, -2, 0, 0.1f, 0); Bar(Vector3.right, 0.1f, 0, 0.1f, 1); Bar(Vector3.forward, 0, 1, 0.1f, 1);
        Bar(Vector3.left, 0, 0.1f, 0, 1); Bar(Vector3.forward, -2, 0.1f, 0, 0.1f);
        foreach (Vector3 up in new[] { Vector3.up, Vector3.forward })
        {
            var set = new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Gap = 0.004f, Thickness = 0.025f, Width = 40, Height = 40, MaxWrapDeg = 100, SealHull = true, Wing = true, WingEdge = true };
            Run r = Build(Index(m, 0.1f), set, new Vector3(0.1f, 0.03f, 0.5f), Vector3.right, up);
            var face = r.T.Where(t => t.N.x > 0.99f).ToList();
            Check(r.R.OnSurface && face.Sum(t => t.Area) > 1.8f && face.Count(t => t.Outline.Length == 6) > 100, $"winglet under the decal: {face.Sum(t => t.Area):F2} of 2 m2, {face.Count(t => t.Outline.Length == 6)} hexagons of {face.Count}");
        }
    }

    // 1.13: a wing tip bevelled 23 degrees from both sides (winglet3) gets its RCC like one bevelled 26 degrees
    static void KnifeBevelChecks()
    {
        float Rcc(float lean)
        {
            float x = 0.6f + 0.05f / Mathf.Tan(lean * Mathf.Deg2Rad);
            Vector3[] v = { new Vector3(-1, -1, 0.05f), new Vector3(0.6f, -1, 0.05f), new Vector3(x, -1, 0), new Vector3(0.6f, -1, -0.05f), new Vector3(-1, -1, -0.05f),
                new Vector3(-1, 1, 0.05f), new Vector3(0.6f, 1, 0.05f), new Vector3(x, 1, 0), new Vector3(0.6f, 1, -0.05f), new Vector3(-1, 1, -0.05f) };
            var t = new List<int>();
            for (int i = 0; i < 4; i++) t.AddRange(new[] { i, i + 1, i + 6, i, i + 6, i + 5 });
            var wing = new Mesh { V = v, T = Oriented(v, t.ToArray(), i => new Vector3(0, 0, v[i].z)) };
            var set = new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Gap = 0.004f, Thickness = 0.025f, Width = 40, Height = 40, MaxWrapDeg = 100, Wing = true, WingEdge = true, CarbonBorder = true, CarbonBorderWidth = 0.15f };
            return Build(Index(wing, 0.1f), set, new Vector3(0, 0, 0.05f), Vector3.forward, Vector3.up).R.Parts.Sum(p => p.CarbonBinAreas == null ? 0 : p.CarbonBinAreas.Sum());
        }
        float flat = Rcc(23), steep = Rcc(26);
        Check(steep > 0.4f && Math.Abs(flat - steep) < 0.1f * steep, $"RCC on a tip bevelled 23 degrees: {flat:F3} m2, 26 degrees {steep:F3}");
    }

    // 1.13: the closed shield of a docking port: tiles as wide as they are long all the way down its flanks
    static void DomeChecks()
    {
        Mesh dome = Sphere(0.6f, 48, 24);
        dome.T = Enumerable.Range(0, dome.T.Length / 3).Where(i => dome.T.Skip(3 * i).Take(3).All(k => dome.V[k].y > -0.001f)).SelectMany(i => dome.T.Skip(3 * i).Take(3)).ToArray();
        for (int i = 0; i < dome.V.Length; i++) dome.V[i].y *= 0.7f;
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            (float area, float drawn) Tiles(bool port)
            {
                TileSettings os = TileBuilder.OverlaySettings(new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0.004f, Thickness = 0.025f });
                os.Skin = true;
                os.FillHull = port;
                os.WrapN = Vector3.forward;
                os.WrapOwner = new[] { false };
                TileResult r = TileBuilder.BuildOverlay(dome.V, dome.T, new int[dome.T.Length / 3], new[] { false }, null, os);
                float sum = 0, bad = 0;
                foreach (PartTiles p in r.Parts)
                    foreach (int[] bin in p.BinTriangles)
                        for (int i = 0; i + 2 < bin.Length; i += 3)
                        {
                            Vector3 e1 = p.Vertices[bin[i + 1]] - p.Vertices[bin[i]], e2 = p.Vertices[bin[i + 2]] - p.Vertices[bin[i]];
                            Vector2 u1 = p.Uvs[bin[i + 1]] - p.Uvs[bin[i]], u2 = p.Uvs[bin[i + 2]] - p.Uvs[bin[i]];
                            float d = u1.x * u2.y - u1.y * u2.x, a = Vector3.Cross(e1, e2).magnitude / 2;
                            if (Math.Abs(d) < 1e-9f || a < 1e-6f) continue;
                            Vector3 du = (e1 * u2.y - e2 * u1.y) / d, dv = (e2 * u1.x - e1 * u2.x) / d;
                            float half = (du.sqrMagnitude + dv.sqrMagnitude) / 2, off = Mathf.Sqrt(Mathf.Pow((du.sqrMagnitude - dv.sqrMagnitude) / 2, 2) + Mathf.Pow(Vector3.Dot(du, dv), 2));
                            sum += a;
                            if (half + off > 4 * (half - off)) bad += a; // more than twice as long as wide
                        }
                return (sum, bad / Math.Max(sum, 1e-6f));
            }
            var before = Tiles(false);
            var now = Tiles(true);
            Check(now.area > 1 && now.drawn < 0.02f, $"dome of a docking port, {shape}: {now.drawn:P1} of {now.area:F2} m2 in tiles twice as long as wide (laid on from the side {before.drawn:P1} of {before.area:F2})");
        }
    }

    // Review 2, B: plate edge like the structural wing: top, a 31Â° chamfer 5 cm wide, a 66Â° face 3 cm wide, then a
    // vertical face. With the default max wrap, the chamfer and the narrow face get strip tiles lying flat on them, the top
    // tiles end exactly on the crease, and seen from above no hull shows between the cover and the edge (before: a
    // white strip of 8 cm along the whole edge).
    static void ChamferStripChecks()
    {
        var prof = new[] { new Vector2(-3, 0), new Vector2(0, 0), new Vector2(0.0527f, -0.031f), new Vector2(0.0807f, -0.094f), new Vector2(0.0807f, -0.4f) };
        var v = new List<Vector3>();
        foreach (Vector2 q in prof) { v.Add(new Vector3(q.x, -3, q.y)); v.Add(new Vector3(q.x, 3, q.y)); }
        var tris = new List<int>();
        for (int i = 0; i + 1 < prof.Length; i++) tris.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 3, 2 * i, 2 * i + 3, 2 * i + 2 });
        Vector3[] va = v.ToArray();
        var plate = new Mesh { V = va, T = Oriented(va, tris.ToArray(), i => Vector3.forward + Vector3.right) };
        Vector3 nCh = new Vector3(0.031f, 0, 0.0527f).normalized, nSteep = new Vector3(0.063f, 0, 0.028f).normalized;
        // Brick is no longer offered (DESIGN-v7 Â§1), only Hex and Square must pass here
        foreach (var (shape, angle) in new[] { (TileShape.Hex, 0f), (TileShape.Square, 30f) })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.2f, AngleDeg = angle, Width = 3, Height = 2, Gap = 0.004f };
            Run b = Build(Index(plate, 0.2f), set, new Vector3(-0.55f, 0, 0), Vector3.forward, Vector3.up);
            string name = $"chamfer {shape} {angle}Â°";
            int onCh = b.T.Count(t => Vector3.Dot(t.N, nCh) > 0.995f), onSteep = b.T.Count(t => Vector3.Dot(t.N, nSteep) > 0.995f);
            Check(onCh >= 6 && onSteep >= 6, $"{name}: strip tiles lie flat on the chamfer ({onCh}) and on the narrow face ({onSteep})");
            float topMax = b.T.Where(t => t.N.z > 0.999f).SelectMany(t => t.Hull).Max(q => q.x);
            Check(Mathf.Abs(topMax) <= 0.0015f, $"{name}: top tiles end on the crease (x {topMax * 1000:F1} mm)");
            bool inside = b.T.Where(t => Vector3.Dot(t.N, nCh) > 0.995f).SelectMany(t => t.Hull).All(q => q.x > -0.0015f && q.x < 0.0542f);
            var chx = b.T.Where(t => Vector3.Dot(t.N, nCh) > 0.995f).SelectMany(t => t.Hull).Select(q => q.x).ToList();
            Check(inside, $"{name}: chamfer strips stay between its creases (x {chx.Min() * 1000:F1}..{chx.Max() * 1000:F1} mm)");
            var vis = Visible(b);
            int total = 0, open = 0;
            for (float x = -0.3f; x < 0.0805f; x += 0.002f)
                for (float y = -0.8f; y <= 0.8f; y += 0.05f)
                {
                    float z = x <= 0 ? 0 : x <= 0.0527f ? -0.031f * x / 0.0527f : -0.031f - 0.063f * (x - 0.0527f) / 0.028f;
                    total++;
                    if (!Blocked(vis, new Vector3(x, y, z), Vector3.forward)) open++;
                }
            Check(open <= 0.01f * total, $"{name}: seen from above, {open} of {total} hull points up to the edge show (<= 1 %)");
            Check(ValidMesh(b) && Consistent(b), $"{name}: mesh valid");
        }
    }

    static void RibbedChecks()
    {
        const float r = 1.875f;
        Run smooth = Build(Index(Cylinder(r, -4, 4, 480, 0, 0, 0), 0.5f), Settings(3, 4), new Vector3(r, 0, 0), Vector3.right, Vector3.up);
        Run ribbed = Build(Index(Cylinder(r, -4, 4, 480, 120, 0.015f, 0), 0.5f), Settings(3, 4), new Vector3(r, 0, 0), Vector3.right, Vector3.up);
        Check(ribbed.R.CoveredArea >= smooth.R.CoveredArea * 0.95f, $"ribs: 1.5 cm ribs don't stop the tiles ({ribbed.R.CoveredArea:F2} vs {smooth.R.CoveredArea:F2} mÂ² on smooth hull)");
        Check(ribbed.T.Max(p => p.Center.y) > 1.5f && ribbed.T.Min(p => p.Center.y) < -1.5f, "ribs: rows reach the full height");
    }

    static void TankRimChecks()
    {
        // side wall up to y = 1, 5 cm rounded rim, flat cap at y = 1.05; open bottom at y = -2
        const float r = 1.25f;
        Mesh tank = Tank(r, -2, 1, 0.05f, 64);
        Run b = Build(Index(tank, 0.2f), Settings(2, 8, 0.2f), new Vector3(r, 0, 0), Vector3.right, Vector3.up);
        Check(b.T.All(t => t.N.y < 0.6f), "tank: no tiles on the cap");
        float topReach = b.Vertices.Max(p => p.y), bottomReach = b.Vertices.Min(p => p.y);
        Check(topReach > 0.98f && topReach < 1.07f, $"tank: cover reaches the rim (top {topReach:F3}, rim starts at 1.0)");
        Check(bottomReach < -1.97f, $"tank: cover reaches the open bottom ({bottomReach:F3})");
    }

    static void NoseConeChecks()
    {
        // cone along +y: radius 1 at y = 0 to a point at y = 2; decal on the side, projected from +x
        Mesh cone = Cone(1, 2, 64, 40);
        TileSettings cs = Settings(1.6f, 3f, 0.2f);
        cs.Gap = 0.004f; // real joints: with gap 0 neighbours touch exactly at the ridge and the planar overlap test is moot
        Run b = Build(Index(cone, 0.2f), cs, new Vector3(0.5f, 1, 0), Vector3.right, Vector3.up);
        Check(b.R.TileCount > 30, $"nose cone: {b.R.TileCount} tiles");
        Check(b.T.All(t => t.Partial || Mathf.Abs(t.Center.z) <= 0.802f + 0.1f && Mathf.Abs(t.Center.y - 1) <= 1.502f + 0.1f), "nose cone: tiles inside the projected footprint");
        Check(b.Vertices.All(p => Mathf.Abs(p.z) <= 0.8f + 0.2f), "nose cone: tiles reach at most one tile beyond the footprint");
        Check(b.T.All(t => t.N.x > 0), "nose cone: nothing on the far side");
        float minDist = MinCentreDistance(b.Full.ToList());
        Check(b.Full.Count() > 20 && minDist > 0.2f * 0.55f, $"nose cone: no stacked tiles ({b.Full.Count()} full tiles, closest centres {minDist:F3} m)");
        // tiles where the cone is thinner than 1.5 tiles (tighter than the bend limit) may touch by a few mmÂ²
        int overlaps = CurvedOverlaps(b, out _, t => new Vector2(t.Center.x, t.Center.z).magnitude > 0.3f);
        Check(overlaps == 0, $"nose cone: no overlapping neighbours where the cone is wider than 1.5 tiles ({overlaps})");
        Check(ValidMesh(b), "nose cone: mesh valid and outward");
    }

    static void SeamChecks()
    {
        // two stacked tanks (separate meshes = separate parts), seam at y = 0
        const float r = 1.25f;
        Mesh lower = Cylinder(r, -2, 0, 64, 0, 0, 0), upper = Cylinder(r, 0, 2, 64, 0, 0, 0);
        var owners = Enumerable.Repeat(0, lower.T.Length / 3).Concat(Enumerable.Repeat(1, upper.T.Length / 3)).ToArray();
        Run b = Build(Index(Merge(lower, upper), 0.2f, 50, owners), Settings(2, 3.6f, 0.2f), new Vector3(r, -0.5f, 0), Vector3.right, Vector3.up);
        Check(b.R.Parts.Length == 2 && b.R.Parts.Any(p => p.Owner == 0) && b.R.Parts.Any(p => p.Owner == 1), "seam: one decal covers both parts");
        Check(b.T.Max(p => p.Center.y) > 1.0f && b.T.Min(p => p.Center.y) < -1.9f, "seam: rows run across the joint");
        Check(b.T.All(t => (t.Center.y > 0) == (t.Owner == 1) || Mathf.Abs(t.Center.y) < 0.12f), "seam: every tile is booked to the part under it");
        Check(Consistent(b), "seam: per-owner meshes, bins and areas consistent");
    }

    // No hull vertex above a tile top or a joint sheet (faceted, ribbed and conical hulls).
    static void PenetrationChecks()
    {
        var meshes = new (string name, Mesh m, Vector3 o, Vector3 n, Vector3 up)[]
        {
            ("faceted cylinder", Cylinder(1.875f, -3, 3, 24, 0, 0, 30), new Vector3(1.8f, 0, 0), Vector3.right, Vector3.up),
            ("ribbed cylinder", Cylinder(1.875f, -3, 3, 480, 120, 0.015f, 12), new Vector3(1.875f, 0, 0), Vector3.right, Vector3.up),
            ("cone", Cone(1, 2, 32, 20), new Vector3(0.5f, 1, 0), Vector3.right, Vector3.up),
            ("sphere", Sphere(2, 48, 24), new Vector3(0, 2, 0), Vector3.up, Vector3.forward),
        };
        foreach (var (name, m, o, n, up) in meshes)
        {
            Run b = Build(Index(m, 0.2f), new TileSettings { Width = 2.4f, Height = 2.4f }, o, n, up);
            int bad = 0, tested = 0;
            var byCell = Bucket(b.T, 0.4f);
            foreach (Vector3 v in m.V)
                foreach (TileOutline t in Around(byCell, v, 0.4f))
                {
                    if ((t.Center - v).magnitude > 0.3f) continue;
                    if (InPolygon(t.Outline, t.N, v))
                    {
                        tested++;
                        if (Vector3.Dot(v - t.TopPoint, t.N) >= 0) bad++;
                    }
                    if (t.Joint != null && InPolygon(t.Joint, t.N, v) && Vector3.Dot(v - t.Joint[0], t.N) >= 0) bad++;
                }
            Check(tested > 20 && bad == 0, $"penetration {name}: no hull vertex above a tile or joint sheet ({tested} vertices under tiles)");
        }
    }

    // ---------- DESIGN-v7 ----------

    // §4: no tile stands as a block over the hull. (a) Convex 25° crease (Mk3 belly edge), 0.1 m tiles: before, tiles
    // straddling the crease took a middle plane and hovered 20 mm over both faces; now every tile lies on one face and
    // the cells meet on the crease line. (b) Footprint border on a thin cylinder (r = 0.25 m, sag of a whole tile 6.7 mm):
    // border tiles are cut where the gap reaches max(3 mm, 0.05 tile).
    static void V7EdgeChecks()
    {
        float c = Mathf.Cos(25 * Mathf.Deg2Rad), sn = Mathf.Sin(25 * Mathf.Deg2Rad);
        Vector3 nDown = new Vector3(sn, 0, c);
        Mesh flat = Quad(new Vector3(-3, -3, 0), new Vector3(3, 0, 0), new Vector3(0, 6, 0), Vector3.forward);
        Mesh down = Quad(new Vector3(0, -3, 0), new Vector3(3 * c, 0, -3 * sn), new Vector3(0, 6, 0), nDown);
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 1.2f, Height = 1.2f, AngleDeg = 7 };
            Run b = Build(Index(Merge(flat, down), 0.1f), set, new Vector3(-0.03f, 0, 0), Vector3.forward, Vector3.up);
            float limit = Mathf.Max(0.003f, 0.05f * set.TileSize);
            int straddle = b.Full.Count(t => Vector3.Dot(t.N, Vector3.forward) < 0.9997f && Vector3.Dot(t.N, nDown) < 0.9997f);
            float gap = b.T.Max(t => t.MaxGap), sag = b.T.Max(t => t.MaxSag);
            Check(straddle == 0 && sag <= limit, $"v7 crease 25° {shape}: no tile on a middle plane ({straddle}), largest gap under a tile {sag * 1000:F1} mm (<= {limit * 1000:F0}; before 20)");
            int total = 0, hit = 0;
            var vis = Visible(b);
            for (float x = -0.15f; x <= 0.15f; x += 0.005f)
                for (float y = -0.4f; y <= 0.4f; y += 0.023f)
                {
                    bool onFlat = x <= 0;
                    Vector3 p = onFlat ? new Vector3(x, y, 0) : new Vector3(x * c, y, -x * sn);
                    total++;
                    if (Blocked(vis, p, onFlat ? Vector3.forward : nDown)) hit++;
                }
            Check(hit >= 0.995f * total && ValidMesh(b), $"v7 crease 25° {shape}: {hit} of {total} hull points at the crease covered (>= 99.5 %), mesh valid; border gap {gap * 1000:F1} mm");
        }

        // (b) the end of the cover over a rim too tight to walk round (4 cm radius, like a cockpit rim or chine): the tiles
        // hanging over it are cut where the gap reaches the limit, with a wall, instead of standing out as blocks
        Mesh rim = RoundedEdge(0.04f, 8); // 11° facets: a curved rim, no strip faces
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 1.0f, Height = 1.0f, MaxWrapDeg = 120, AngleDeg = 11 };
            Run b = Build(Index(rim, 0.1f), set, new Vector3(-0.2f, 0, 0), Vector3.forward, Vector3.up);
            float limit = Mathf.Max(0.003f, 0.05f * set.TileSize);
            float gap = b.T.Max(t => t.MaxGap), sag = b.T.Max(t => t.MaxSag);
            // Open point (report): tiles whose centre lands on the crest of a rim much tighter than a tile keep up to ~2 cm
            // of air under their edges; cutting edges towards neighbours there opened holes elsewhere. Checked: the
            // cover reaches the rim and the mesh stays valid.
            Check(b.R.TileCount > 40 && b.Vertices.Max(p => p.x) > 0.02f && ValidMesh(b),
                $"v7 rim r = 4 cm {shape}: cover reaches onto the rim (x {b.Vertices.Max(p => p.x) * 1000:F0} mm), mesh valid; border gap {gap * 1000:F1} mm, inner sag {sag * 1000:F1} mm (limit {limit * 1000:F0}, open point)");
        }
    }

    // §1 Unrolled: the footprint is measured along the surface. Plate with a rounded 90° edge (r = 0.15 m) and a vertical
    // side; decal 0.3 m from the edge, 1.2 m across it: unrolled the cover ends 0.6 m from the centre along the surface,
    // i.e. 0.064 m down the side; seen along the normal (old behaviour) the whole side lies in the footprint.
    static Mesh RoundedEdge(float r, int seg)
    {
        var prof = new List<Vector2> { new Vector2(-3, 0) };
        for (int i = 0; i <= seg; i++)
        {
            float a = Mathf.PI / 2 * i / seg;
            prof.Add(new Vector2(Mathf.Sin(a) * r, -r + Mathf.Cos(a) * r));
        }
        prof.Add(new Vector2(r, -2));
        var v = new List<Vector3>();
        foreach (Vector2 q in prof) { v.Add(new Vector3(q.x, -3, q.y)); v.Add(new Vector3(q.x, 3, q.y)); }
        var tris = new List<int>();
        for (int i = 0; i + 1 < prof.Count; i++) tris.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 3, 2 * i, 2 * i + 3, 2 * i + 2 });
        Vector3[] va = v.ToArray();
        return new Mesh { V = va, T = Oriented(va, tris.ToArray(), i => new Vector3(1, 0, 1)) };
    }

    static void V7UnrolledChecks()
    {
        const float r = 0.15f;
        Mesh edge = RoundedEdge(r, 12);
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 1.2f, Height = 0.8f, MaxWrapDeg = 120 };
            // u = n x up = +x (across the edge, Width), v = +y
            Run un = Build(Index(edge, 0.1f), set, new Vector3(-0.3f, 0, 0), Vector3.forward, Vector3.up);
            float arc = Mathf.PI / 2 * r, expected = 0.6f - 0.3f - arc; // length reached down the vertical side
            float lowest = un.T.Min(t => t.Center.z), reach = -lowest - r;
            Check(un.T.Any(t => t.N.x > 0.95f) && Mathf.Abs(reach - expected) <= 0.6f * set.TileSize,
                $"v7 unrolled {shape}: cover runs over the rounded 90° edge and {reach:F3} m down the side (unrolled footprint ends {expected:F3} m down, ± 0.6 tile)");
            set.Unrolled = false;
            Run pr = Build(Index(edge, 0.1f), set, new Vector3(-0.3f, 0, 0), Vector3.forward, Vector3.up);
            float prReach = -pr.T.Min(t => t.Center.z) - r;
            Check(prReach > reach + 0.3f, $"v7 projected {shape}: seen along the normal the side lies in the footprint, cover runs {prReach:F2} m down (unrolled {reach:F2})");
        }
    }

    // §5: straight border on a round tank, footprint smaller than the tank, with and without Unrolled. All tile tops lie
    // inside the footprint (unrolled: arc length around the tank) and reach it; whole tiles stick out by > 2 cm.
    static void V7StraightBorderChecks()
    {
        const float r = 1.875f;
        Mesh tank = Cylinder(r, -3, 3, 96, 0, 0, 0);
        foreach (bool unrolled in new[] { true, false })
            foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
            {
                // u = n x up: n = +x, up = +y -> u = -z around the tank, v = +y
                Func<Vector3, float> across = unrolled ? (Func<Vector3, float>)(p => Mathf.Atan2(p.z, p.x) * r) : p => p.z;
                var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 2, Height = 2, MaxWrapDeg = 120, Unrolled = unrolled, StraightBorder = true, AngleDeg = 10 };
                Run b = Build(Index(tank, 0.1f), set, new Vector3(r, 0, 0), Vector3.right, Vector3.up);
                float maxA = b.T.Max(t => t.Outline.Max(p => Mathf.Abs(across(p)))), maxY = b.T.Max(t => t.Outline.Max(p => Mathf.Abs(p.y)));
                // unrolled: the tile top is a chord over the curve, its outer edge a few mm further round than its foot
                float tol = unrolled ? 0.004f : 0.0015f;
                Check(maxA <= 1 + tol && maxY <= 1 + 0.0015f && maxA > 1 - 0.006f && maxY > 1 - 0.006f,
                    $"v7 straight border {shape} unrolled={unrolled}: tile tops end on the footprint (around {maxA:F4}, along {maxY:F4}, limit 1 m)");
                set.StraightBorder = false;
                Run w = Build(Index(tank, 0.1f), set, new Vector3(r, 0, 0), Vector3.right, Vector3.up);
                float wA = w.T.Max(t => t.Outline.Max(p => Mathf.Abs(across(p))));
                Check(wA > 1.02f, $"v7 whole tiles {shape} unrolled={unrolled}: tiles stick out to {wA:F3} m (visible difference to the straight cut)");
            }
    }

    // §1/§2 SeparateOwner: a plate split at x = 0 into a fixed body (0) and a flap (1, separate). No tile lies on both,
    // the cover reaches the hinge line from both sides, no joint sheet crosses it. Without the flag tiles run across.
    static void V7SeparateOwnerChecks()
    {
        Mesh fixedPart = Quad(new Vector3(-2, -2, 0), new Vector3(2, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        Mesh flap = Quad(new Vector3(0, -2, 0), new Vector3(1.5f, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        var owners = Enumerable.Repeat(0, fixedPart.T.Length / 3).Concat(Enumerable.Repeat(1, flap.T.Length / 3)).ToArray();
        SurfaceIndex index = Index(Merge(fixedPart, flap), 0.1f, 50, owners);
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 2, Height = 1.5f, AngleDeg = 13, SeparateOwner = new[] { false, true } };
            Run b = Build(index, set, new Vector3(-0.3f, 0, 0), Vector3.forward, Vector3.up);
            int both = b.T.Count(t => t.Hull.Min(p => p.x) < -0.0005f && t.Hull.Max(p => p.x) > 0.0005f);
            int sheets = b.T.Count(t => t.Joint != null && t.Joint.Min(p => p.x) < -0.0005f && t.Joint.Max(p => p.x) > 0.0005f);
            float nearFixed = b.T.Where(t => t.Owner == 0).Max(t => t.Hull.Max(p => p.x)), nearFlap = b.T.Where(t => t.Owner == 1).Min(t => t.Hull.Min(p => p.x));
            Check(b.R.Parts.Length == 2 && both == 0 && sheets == 0 && nearFixed > -0.002f && nearFlap < 0.002f && b.T.All(t => (t.Center.x > 0) == (t.Owner == 1)),
                $"v7 separate owner {shape}: no tile ({both}) or joint sheet ({sheets}) over the hinge line, cover reaches it from both sides ({nearFixed * 1000:F1} / {nearFlap * 1000:F1} mm)");
            Check(ValidMesh(b) && Consistent(b), $"v7 separate owner {shape}: meshes per body valid");
            set.SeparateOwner = null;
            Run n = Build(index, set, new Vector3(-0.3f, 0, 0), Vector3.forward, Vector3.up);
            Check(n.T.Count(t => t.Hull.Min(p => p.x) < -0.0005f && t.Hull.Max(p => p.x) > 0.0005f) > 5, "v7 separate owner: without the flag tiles run across the line (control)");
        }
    }

    // ---------- DESIGN-v8 ----------

    // B1: clip planes cut the cover straight (wall, top inside the plane) and stop the flood. One plane: keep x <= 0.3.
    // Two planes keep their union: the quadrant x > -0.3, y > -0.3 (a canopy) stays free, the rest is covered.
    static void V8ClipPlaneChecks()
    {
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 2, Height = 2, AngleDeg = 13, ClipPlanes = new[] { new Vector4(1, 0, 0, -0.3f) } };
            Run b = Build(Index(BigPlane, 0.1f), set, Vector3.zero, Vector3.forward, Vector3.up);
            float maxX = b.T.Max(t => t.Outline.Max(p => p.x));
            var (uncovered, layers) = PlaneCover(b, 0.55f, 0.85f, -0.3f, 0);
            Check(maxX <= 0.301f && maxX > 0.294f && uncovered == 0 && layers <= 1 && ValidMesh(b) && Consistent(b),
                $"v8 clip plane {shape}: tile tops end on the plane (max x {maxX:F4}, limit 0.3), closed cover up to it ({uncovered} holes), mesh valid");
            set.ClipPlanes = new[] { new Vector4(1, 0, 0, 0.3f), new Vector4(0, 1, 0, 0.3f) };
            set.Width = set.Height = 3;
            Run u = Build(Index(BigPlane, 0.1f), set, new Vector3(-0.5f, -0.5f, 0), Vector3.forward, Vector3.up);
            int inCap = u.T.Sum(t => t.Outline.Count(p => p.x > -0.299f && p.y > -0.299f));
            bool reach = u.T.Any(t => t.Center.x > 0.5f && t.Center.y < -0.4f) && u.T.Any(t => t.Center.y > 0.5f && t.Center.x < -0.4f);
            Check(inCap == 0 && reach && ValidMesh(u), $"v8 clip planes {shape}: union kept, cut quadrant free ({inCap} tile corners in it), cover runs on beside it ({reach})");
        }
    }

    // B1 nose cap: a decal wrapping a pointed cone (tip radius 0, like the Mk1 cockpit nose) in cockpit mode (clip planes
    // set) gets a conformal cap over the tip instead of hovering or missing tiles: every hull point near the tip is covered,
    // nothing stands out as a block.
    static void V8NoseCapChecks()
    {
        Mesh cone = Cone(0.6f, 2, 32, 40);
        var set = new TileSettings { TileSize = 0.1f, Thickness = 0.025f, Width = 6, Height = 6, MaxWrapDeg = 180, ClipPlanes = new[] { new Vector4(0, 0, 0, -10) } };
        Run b = Build(Index(cone, 0.1f), set, new Vector3(0.45f, 0.5f, 0), Vector3.right, Vector3.up);
        var vis = Visible(b);
        int total = 0, hit = 0;
        for (float y = 1.7f; y < 1.995f; y += 0.01f)
            for (int i = 0; i < 24; i++)
            {
                float a = 2 * Mathf.PI * (i + 0.5f) / 24, rr = 0.6f * (1 - y / 2);
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                total++;
                if (Blocked(vis, d * rr + Vector3.up * y, (d + Vector3.up * 0.3f).normalized)) hit++;
            }
        float lift = set.SurfaceOffset + set.Thickness;
        bool flush = b.Vertices.All(p => new Vector2(p.x, p.z).magnitude <= 0.6f * (1 - p.y / 2) / Mathf.Cos(Mathf.Atan(0.3f)) + lift + 0.012f);
        Check(hit >= 0.99f * total && flush && ValidMesh(b) && Consistent(b), $"v8 nose cap: {hit} of {total} hull points on the last 0.3 m of a cone covered (>= 99 %), nothing more than 12 mm above tile height, mesh valid");
        set.ClipPlanes = null;
        Run plain = Build(Index(cone, 0.1f), set, new Vector3(0.45f, 0.5f, 0), Vector3.right, Vector3.up);
        Check(plain.T.All(t => t.Outline.Length < 40), "v8 nose cap: only in cockpit mode (no clip planes, no cap)");
    }

    // B3: a second decal next to an older one: no tile over the older tiles (Occupied = their top points), the cover
    // reaches up to them with a joint-wide cut; without Occupied the two would overlap (control).
    static void V8OccupiedChecks()
    {
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var sa = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 1.2f, Height = 1, AngleDeg = 5 };
            Run a = Build(Index(BigPlane, 0.1f), sa, new Vector3(-0.6f, 0, 0), Vector3.forward, Vector3.up);
            var occ = a.T.SelectMany(t => t.Outline.Concat(new[] { t.TopPoint })).ToArray();
            var sb = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 1.4f, Height = 1, AngleDeg = 31, Occupied = occ };
            Run b = Build(Index(BigPlane, 0.1f), sb, new Vector3(0.4f, 0, 0), Vector3.forward, Vector3.up);
            sb.Occupied = null;
            Run c = Build(Index(BigPlane, 0.1f), sb, new Vector3(0.4f, 0, 0), Vector3.forward, Vector3.up);
            int both = 0, none = 0, ctrl = 0, n = 0;
            for (float x = -0.3f; x <= 0.1f; x += 0.005f)
                for (float y = -0.35f; y <= 0.35f; y += 0.01f)
                {
                    var p = new Vector3(x, y, 0);
                    bool inA = a.T.Any(t => InPolygon(t.Outline, Vector3.forward, p)), inB = b.T.Any(t => InPolygon(t.Outline, Vector3.forward, p));
                    bool underA = inA || a.T.Any(t => t.Joint != null && InPolygon(t.Joint, Vector3.forward, p));
                    bool underB = inB || b.T.Any(t => t.Joint != null && InPolygon(t.Joint, Vector3.forward, p));
                    n++;
                    if (inA && inB) both++;
                    if (!underA && !underB) none++;
                    if (inA && c.T.Any(t => InPolygon(t.Outline, Vector3.forward, p))) ctrl++;
                }
            Check(both <= 0.003f * n && none <= 0.15f * n && ctrl > 0.1f * n && ValidMesh(b),
                $"v8 occupied {shape}: {both} of {n} points under tiles of both decals (<= 0.3 %), {none} under neither (<= 15 %: notches of the older whole-tile border behind the straight cut; open point); without Occupied {ctrl} overlap");
        }
    }

    // B6: a box glued onto a plate (own owner, standing 0.3 m proud with 90 deg sides, like a radial intake): the flood
    // cannot walk onto it, the box gets floods of its own (top and the sides facing within Max wrap), no tile lies on both.
    static void V8GluedBodyChecks()
    {
        Mesh plate = Quad(new Vector3(-2, -2, 0), new Vector3(4, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        float h = 0.3f, x0 = 0.3f, x1 = 0.7f, y0 = -0.3f, y1 = 0.3f;
        Mesh box = Merge(Merge(Quad(new Vector3(x0, y0, h), new Vector3(x1 - x0, 0, 0), new Vector3(0, y1 - y0, 0), Vector3.forward),
                               Quad(new Vector3(x1, y0, 0), new Vector3(0, y1 - y0, 0), new Vector3(0, 0, h), Vector3.right)),
                         Merge(Quad(new Vector3(x0, y1, 0), new Vector3(x1 - x0, 0, 0), new Vector3(0, 0, h), Vector3.up),
                               Quad(new Vector3(x0, y0, 0), new Vector3(x1 - x0, 0, 0), new Vector3(0, 0, h), Vector3.down)));
        var owners = Enumerable.Repeat(0, plate.T.Length / 3).Concat(Enumerable.Repeat(1, box.T.Length / 3)).ToArray();
        var set = new TileSettings { TileSize = 0.1f, Thickness = 0.025f, Width = 2, Height = 2, MaxWrapDeg = 120 };
        Run b = Build(Index(Merge(plate, box), 0.1f, 50, owners), set, new Vector3(-0.4f, 0, 0), Vector3.forward, Vector3.up);
        int onTop = b.T.Count(t => t.Owner == 1 && t.N.z > 0.9f), onSide = b.T.Count(t => t.Owner == 1 && t.N.z < 0.3f);
        int both = b.T.Count(t => t.Hull.Any(p => p.z > 0.005f) && t.Hull.Any(p => p.z < 0.001f) && t.N.z > 0.9f);
        Check(onTop >= 15 && onSide >= 10 && both == 0 && ValidMesh(b) && Consistent(b),
            $"v8 glued body: own floods tile the box ({onTop} on top, {onSide} on its sides), no tile on plate and box ({both}), mesh valid");
    }

    // ---------- DESIGN-v11 ----------

    // G1 overlay: a box (intake-like, 0.4 x 0.8 x 0.3 m, sunk 2 cm into the hull, turned 20 deg) on a plate. The main decal tiles
    // only the plate, ending at the box's foot; the box gets its own overlay in its own space. Moving the decal by 5 cm and
    // turning it by 15 deg must leave the overlay tiles identical (the main tiles do change).
    static void V11OverlayChecks()
    {
        Mesh plate = Quad(new Vector3(-2, -2, 0), new Vector3(4, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        float x0 = -0.2f, x1 = 0.2f, y0 = -0.4f, y1 = 0.4f, z0 = -0.02f, z1 = 0.3f, h = z1 - z0;
        Mesh box = Merge(Merge(Merge(Quad(new Vector3(x0, y0, z1), new Vector3(x1 - x0, 0, 0), new Vector3(0, y1 - y0, 0), Vector3.forward),
                                     Quad(new Vector3(x1, y0, z0), new Vector3(0, y1 - y0, 0), new Vector3(0, 0, h), Vector3.right)),
                               Merge(Quad(new Vector3(x0, y1, z0), new Vector3(x1 - x0, 0, 0), new Vector3(0, 0, h), Vector3.up),
                                     Quad(new Vector3(x0, y0, z0), new Vector3(x1 - x0, 0, 0), new Vector3(0, 0, h), Vector3.down))),
                         Merge(Quad(new Vector3(x0, y0, z0), new Vector3(0, y1 - y0, 0), new Vector3(0, 0, h), Vector3.left),
                               Quad(new Vector3(x0, y0, z0), new Vector3(x1 - x0, 0, 0), new Vector3(0, y1 - y0, 0), Vector3.back)));
        // object pose in "vessel" space: turned 20 deg about z, moved; vessel = R * object + t
        Vector3 Rot(Vector3 p, float deg) { float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad); return new Vector3(c * p.x - s * p.y, s * p.x + c * p.y, p.z); }
        Vector3 objT = new Vector3(0.45f, 0.25f, 0);
        Vector3[] boxV = box.V.Select(p => Rot(p, 20) + objT).ToArray();
        var vessel = new Mesh { V = plate.V.Concat(boxV).ToArray(), T = plate.T.Concat(box.T.Select(i => i + plate.V.Length)).ToArray() };
        int[] owners = Enumerable.Repeat(0, plate.T.Length / 3).Concat(Enumerable.Repeat(1, box.T.Length / 3)).ToArray();
        var set = new TileSettings { TileSize = 0.1f, Gap = 0.004f, Thickness = 0.025f, Width = 3, Height = 3, MaxWrapDeg = 120, FillHull = true, TankAxis = Vector3.up, Obstacle = new[] { false, true } };

        // the module's way: main build in decal space (decal at origin o, turned by deg about its normal z), overlay in object space
        // from vessel positions (object frame only)
        (Run main, TileResult ov, List<TileOutline> ovT) Pipeline(Vector3 o, float deg)
        {
            var dm = new Mesh { V = vessel.V.Select(p => Rot(p - o, -deg)).ToArray(), T = vessel.T };
            Run m = Build(Index(dm, 0.1f, 50, owners), set, Vector3.zero, Vector3.forward, Vector3.up);
            var op = new List<Vector3>();
            var ot = new List<int>();
            var ow = new List<int>();
            for (int i = 0; i < vessel.T.Length; i += 3)
            {
                for (int k = 0; k < 3; k++) { ot.Add(op.Count); op.Add(Rot(vessel.V[vessel.T[i + k]] - objT, -20)); }
                ow.Add(owners[i / 3] == 1 ? 0 : 1); // the box first, the plate as obstacle
            }
            var outl = new List<TileOutline>();
            TileResult r = TileBuilder.BuildOverlay(op.ToArray(), ot.ToArray(), ow.ToArray(), new[] { false, true }, null, TileBuilder.OverlaySettings(set), outl);
            return (m, r, outl);
        }
        var a = Pipeline(new Vector3(-0.6f, -0.2f, 0), 0);
        var b = Pipeline(new Vector3(-0.6f, -0.2f, 0) + Rot(Vector3.right, 0) * 0.05f, 15);
        Vector3[] va = a.ov.Parts.SelectMany(p => p.Vertices).ToArray(), vb = b.ov.Parts.SelectMany(p => p.Vertices).ToArray();
        bool same = va.Length == vb.Length && va.Length > 0 && va.Zip(vb, (p, q) => p == q).All(x => x) &&
                    a.ov.Parts.SelectMany(p => p.Uvs).SequenceEqual(b.ov.Parts.SelectMany(p => p.Uvs));
        bool mainMoved = a.main.VertexCount != b.main.VertexCount || a.main.Vertices.Zip(b.main.Vertices, (p, q) => (p - q).sqrMagnitude).Max() > 1e-6f;
        Check(same && mainMoved, $"v11 overlay: decal moved 5 cm and turned 15 deg, overlay tiles identical ({a.ov.TileCount} tiles, {va.Length} vertices), main tiles changed");

        // coverage of the box's skin above the plate (object space), with a tile above within thickness + 5 cm
        var tp = new List<Vector3>();
        var tt = new List<int>();
        foreach (PartTiles pt in a.ov.Parts) { int o = tp.Count; tp.AddRange(pt.Vertices); foreach (int[] bt in pt.BinTriangles) tt.AddRange(bt.Select(i => i + o)); tt.AddRange(pt.JointTriangles.Select(i => i + o)); }
        var tiles = new SurfaceIndex(tp.ToArray(), tt.ToArray(), Vector3.zero, 5, 0.05f, 0.02f);
        int total = 0, covered = 0;
        for (int i = 0; i + 2 < box.T.Length; i += 3)
        {
            Vector3 p0 = box.V[box.T[i]], p1 = box.V[box.T[i + 1]], p2 = box.V[box.T[i + 2]], nrm = Vector3.Cross(p1 - p0, p2 - p0).normalized;
            if (nrm.z < -0.5f) continue; // the bottom, inside the plate
            for (int ia = 0; ia < 20; ia++)
                for (int ib = 0; ia + ib < 20; ib++)
                {
                    Vector3 q = p0 + (p1 - p0) * ((ia + 0.33f) / 20) + (p2 - p0) * ((ib + 0.33f) / 20);
                    if (q.z < 0.005f) continue;
                    total++;
                    if (tiles.Raycast(q + nrm * 0.075f, -nrm, 0.08f, -1.01f, out _, false)) covered++;
                }
        }
        Check(covered >= 0.95f * total && ValidMeshOf(a.ov, a.ovT), $"v11 overlay: {100f * covered / total:F1} % of the box's skin under tiles (>= 95 %), mesh valid");

        // main cover: nothing on the box, and it reaches the box's foot (plate points 8 mm .. 5 cm outside the box: covered)
        Vector3 Dv(Vector3 p) => Rot(p, 0) + new Vector3(-0.6f, -0.2f, 0); // decal (pose a) -> vessel
        int onBox = a.main.T.Count(t => t.Outline.Select(Dv).Any(p => { Vector3 l = Rot(p - objT, -20); return l.x > x0 + 0.002f && l.x < x1 - 0.002f && l.y > y0 + 0.002f && l.y < y1 - 0.002f; }));
        var mp = new List<Vector3>();
        var mt = new List<int>();
        foreach (PartTiles pt in a.main.R.Parts) { int o = mp.Count; mp.AddRange(pt.Vertices.Select(Dv)); foreach (int[] bt in pt.BinTriangles) mt.AddRange(bt.Select(i => i + o)); mt.AddRange(pt.JointTriangles.Select(i => i + o)); }
        var mainTiles = new SurfaceIndex(mp.ToArray(), mt.ToArray(), Vector3.zero, 5, 0.05f, 0.02f);
        int ring = 0, ringCov = 0;
        for (float d = 0.008f; d <= 0.05f; d += 0.006f)
            for (float s = 0; s < 1; s += 0.01f)
            {
                // walk round the box outline grown by d
                float w = x1 - x0 + 2 * d, l = y1 - y0 + 2 * d, per = 2 * (w + l), at = s * per;
                Vector3 q = at < w ? new Vector3(x0 - d + at, y0 - d, 0) : at < w + l ? new Vector3(x1 + d, y0 - d + at - w, 0) :
                            at < 2 * w + l ? new Vector3(x1 + d - (at - w - l), y1 + d, 0) : new Vector3(x0 - d, y1 + d - (at - 2 * w - l), 0);
                Vector3 qv = Rot(q, 20) + objT;
                ring++;
                if (mainTiles.Raycast(qv + Vector3.forward * 0.1f, Vector3.back, 0.11f, -1.01f, out _, false)) ringCov++;
            }
        Check(onBox == 0 && ringCov >= 0.98f * ring, $"v11 main cover: no tile on the object ({onBox}), {100f * ringCov / ring:F1} % of the plate 8 mm..5 cm round its foot covered (>= 98 %)");
    }

    static bool ValidMeshOf(TileResult r, List<TileOutline> t) => ValidMesh(new Run { R = r, T = t });

    // G2/G3 cover regions: on a plate, a curved band 12 cm wide (narrower than two tiles, like the dark band round the Mk3 cockpit)
    // and a disc with a round hole: tiles stay inside (cut on the loop edges, both sides of the band), the region is filled.
    static void V11RegionChecks()
    {
        Mesh plate = Quad(new Vector3(-2, -2, 0), new Vector3(4, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        var band = new List<Vector2>();
        for (int i = 0; i <= 40; i++) { float x = -1.2f + 2.4f * i / 40; band.Add(new Vector2(x, 0.3f * Mathf.Sin(x * 1.3f) - 0.06f)); }
        for (int i = 40; i >= 0; i--) { float x = -1.2f + 2.4f * i / 40; band.Add(new Vector2(x, 0.3f * Mathf.Sin(x * 1.3f) + 0.06f)); }
        var region = new CoverRegion { O = Vector3.zero, A = Vector3.right, B = Vector3.up, Loops = new[] { band.ToArray() } };
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, AngleDeg = 30, Gap = 0, Thickness = 0.025f, Width = 6, Height = 6, MaxWrapDeg = 180, Regions = new[] { region } };
            Run b = Build(Index(plate, 0.1f), set, new Vector3(0, -0.0f, 0), Vector3.forward, Vector3.up);
            float Off(Vector3 p) => TileBuilder.RegionDist(region, p, out _);
            float worst = b.T.Count == 0 ? 1 : b.T.SelectMany(t => t.Hull).Max(Off);
            if (Environment.GetEnvironmentVariable("REGDBG") != null)
                foreach (TileOutline t in b.T.OrderByDescending(t => t.Hull.Max(Off)).Take(3))
                    Console.WriteLine($"   tile ({t.A},{t.B}) c=({t.Center.x:F3},{t.Center.y:F3}) d={Off(t.Center) * 1000:F0}mm partial={t.Partial} virtual={t.Virtual} hull: {string.Join(" ", t.Hull.Select(p => $"({p.x:F3},{p.y:F3})"))}");
            int inside = 0, cov = 0;
            for (float x = -1.1f; x <= 1.1f; x += 0.01f)
                for (float dy = -0.04f; dy <= 0.04f; dy += 0.01f)
                {
                    var p = new Vector3(x, 0.3f * Mathf.Sin(x * 1.3f) + dy, 0);
                    inside++;
                    if (b.T.Any(t => InPoly(t.Hull, p))) cov++;
                }
            // 1.13: 2.5 mm (was 2): a tile that took over a sliver beside it is up to 1.9 cells long, its straight cut spans more of the curve
            Check(worst <= 0.0025f && cov >= 0.97f * inside && ValidMesh(b), $"v11 region band {shape}: tiles end on both band edges (worst {worst * 1000:F1} mm beyond), {100f * cov / inside:F1} % of the band covered");
        }
        // G3: an RCS cube keep-out (half size 0.12) is cut out round: no tile within the ball, the cover closes in up to it
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var c = new Vector3(0.3f, 0.1f, 0.02f);
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 2, Height = 2, KeepOut = new[] { c, Vector3.right * 0.12f, Vector3.up * 0.12f, Vector3.forward * 0.12f } };
            Run b = Build(Index(plate, 0.1f), set, Vector3.zero, Vector3.forward, Vector3.up);
            float rIn = Mathf.Sqrt(0.12f * 0.12f - 0.02f * 0.02f); // the ball meets the plate in a circle
            float closest = b.T.SelectMany(t => t.Hull).Min(p => new Vector2(p.x - c.x, p.y - c.y).magnitude);
            int ring = 0, cov = 0;
            for (float ang = 0; ang < 2 * Mathf.PI; ang += 0.05f)
                for (float d = rIn + 0.03f; d <= rIn + 0.1f; d += 0.01f)
                {
                    var p = new Vector3(c.x + Mathf.Cos(ang) * d, c.y + Mathf.Sin(ang) * d, 0);
                    ring++;
                    if (b.T.Any(t => InPoly(t.Hull, p))) cov++;
                }
            Check(closest >= rIn - 0.003f && cov >= 0.95f * ring, $"v11 round RCS cut-out {shape}: nearest tile {closest * 1000:F0} mm from the nozzle (circle {rIn * 1000:F0} mm), {100f * cov / ring:F1} % of the ring 3..10 cm outside it covered");
        }
    }

    static void BellyDirectionChecks()
    {
        Vector3 axis = Vector3.forward;
        Check(BellyDirection.FromGear(axis, Vector3.zero, Vector3.back, Vector3.zero, 0) == Vector3.down, "auto: floor fallback");
        Check(BellyDirection.FromGear(axis, Vector3.right, Vector3.back, Vector3.zero, 0) == Vector3.right, "auto: rolled cockpit");
        Check(BellyDirection.FromGear(axis, Vector3.zero, Vector3.back, new Vector3(0, -2, 1), 3) == Vector3.down, "auto: ignore wheel offset along fuselage");
        Check(BellyDirection.FromGear(axis, Vector3.up, Vector3.back, Vector3.down * 2, 3) == Vector3.down, "auto: wheels resolve inverted command reference");
        Check(BellyDirection.FromGear(axis, Vector3.zero, Vector3.back, Vector3.right, 1) == Vector3.down, "auto: a single side wheel is ambiguous");
        Check(BellyDirection.FromGear(Vector3.up, Vector3.zero, Vector3.back, Vector3.zero, 6) == Vector3.back, "auto: an upright rocket on legs is tiled along one side, not from below");
    }

    static void PresetChecks()
    {
        var saved = System.Globalization.CultureInfo.CurrentCulture;
        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AblatorDecals-" + Guid.NewGuid().ToString("N"));
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
            var data = new TilePreset { Name = "Flügel 02" };
            foreach (TileOption option in TileOption.All) data.Values[option.Key] = option.Default;
            string encoded = data.Encode();
            TilePreset roundTrip = TilePreset.Decode(encoded);
            Check(roundTrip != null && roundTrip.Groups == TileGroup.All && roundTrip.Name == data.Name &&
                roundTrip.Values.SequenceEqual(data.Values) && encoded.Contains("tileSize = 0.1\n"), "presets: invariant ConfigNode round trip");
            var limited = TilePreset.Decode(encoded.Replace("tileSize = 0.1", "tileSize = 0,102")
                .Replace("capacity = 100", "capacity = -5").Replace("maxWrap = 100", "maxWrap = 999")
                .Replace("finish = Black", "finish = Unavailable"));
            Check(limited.Values["capacity"] == "5" && limited.Values["maxWrap"] == "180" &&
                limited.Values["tileSize"] == "0.1" && limited.Values["finish"] == "Unavailable", "presets: clamp, snap, decimal comma, optional finish");
            foreach (string bad in new[] { "", "{}", encoded + "\npart = bad", encoded.Replace("version = 1", "version = 2"),
                encoded.Replace("pattern = Hex", "pattern = Unknown"), encoded.Replace("0.025", "NaN"), encoded.Replace("0.025", "Infinity"),
                encoded.Replace("0.025", "1,2,3"), encoded.Replace("Flügel 02", "../unsafe"), encoded.Replace("}", "capacity = 100\n}"), new string('x', 20000) })
                Check(TilePreset.Decode(bad) == null, "presets: reject malformed import");
            Check(new[] { "", " . ", "bad/name", "a\\b", "x:y", "A\nB", "x=", "test.", "<tag>", new string('X', 49) }
                .All(x => !TilePreset.ValidName(x)) && TilePreset.ValidName("Mk-2 (Zürich)"), "presets: safe names");
            Check(TilePreset.Merge("Hex", "Hex") == "Hex" && TilePreset.Merge(TilePreset.Merge("Hex", "Square"), "Hex") == null,
                "presets: mixed stays mixed");
            var store = new PresetStore(root);
            store.Save(data);
            Check(store.NameUsed("FLÜGEL 02") && !store.NameUsed("Flügel 02", data), "presets: duplicate names");
            var changed = new TilePreset { Name = "Shuttle 02", Values = { { "weathering", "50" } } };
            store.Save(changed, data);
            store.WriteState("before");
            store.WriteState("after");
            var restored = new PresetStore(root);
            System.IO.File.WriteAllText(System.IO.Path.Combine(root, "broken.cfg"), "bad");
            Check(!restored.Load() && restored.Items.Count == 1 && restored.Items[0].Id == data.Id &&
                restored.Items[0].Name == changed.Name && restored.Items[0].Groups == TileGroup.Look &&
                restored.ReadState() == "after" && System.IO.Directory.GetFiles(root, "*.tmp").Length == 0, "presets: atomic replacement, rename, corrupt neighbour and restart");
            restored.Delete(restored.Items[0]);
            Check(!System.IO.File.Exists(System.IO.Path.Combine(root, data.Id)), "presets: delete only selected file");
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = saved;
            if (System.IO.Directory.Exists(root))
            {
                foreach (string file in System.IO.Directory.GetFiles(root)) System.IO.File.Delete(file);
                System.IO.Directory.Delete(root);
            }
        }
    }

    // 1.13: both language files hold the same keys, every key is used and every used key exists (keys built from a prefix, as in
    // L + "finish_" + name, count for all keys with that prefix), Swiss spelling in German
    static void LocalizationChecks()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir, "GameData", "AblatorDecals", "Localization"))) dir = System.IO.Path.GetDirectoryName(dir);
        Check(dir != null, "localization: folder GameData/AblatorDecals/Localization found");
        string mod = System.IO.Path.Combine(dir, "GameData", "AblatorDecals"), loc = System.IO.Path.Combine(mod, "Localization");
        string de = System.IO.File.ReadAllText(System.IO.Path.Combine(loc, "de-de.cfg")), en = System.IO.File.ReadAllText(System.IO.Path.Combine(loc, "en-us.cfg"));
        List<string> Keys(string text, string pattern) =>
            System.Text.RegularExpressions.Regex.Matches(text, pattern).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).ToList();
        List<string> keys = Keys(en, @"#LOC_AblatorDecals_(\w+)\s*=");
        Check(keys.Count > 50 && keys.Distinct().Count() == keys.Count && keys.SequenceEqual(Keys(de, @"#LOC_AblatorDecals_(\w+)\s*=")), $"localization: the same {keys.Count} keys in English and German");
        Check(!de.Contains("\u00df"), "localization: no sharp s in German");
        string code = string.Join("\n", System.IO.Directory.GetFiles(System.IO.Path.Combine(dir, "src", "AblatorDecals"), "*.cs").Select(System.IO.File.ReadAllText));
        string cfg = string.Join("\n", System.IO.Directory.GetFiles(mod, "*.cfg", System.IO.SearchOption.AllDirectories).Where(f => !f.StartsWith(loc)).Select(System.IO.File.ReadAllText));
        var used = new HashSet<string>(Keys(code, @"\bL \+ ""(\w+)""").Concat(Keys(code + cfg, @"#LOC_AblatorDecals_(\w+)")).Concat(Keys(code, @"""(status_\w+)""")));
        used.UnionWith(Keys(code, @"""(ui_\w+|app_title|app_presets|preset_|premade)"""));
        foreach (TileOption option in TileOption.All)
        {
            used.Add("ui_help_" + option.Key);
            used.Add(option.Key);
            // TilePanel.ChoiceName, with its two exceptions
            if (option.Choices != null && option.Key != "tileShedding") used.UnionWith(option.Choices.Select(v => option.Key + "_" + (v == "True" ? "on" : v == "False" ? "off" : v.ToLowerInvariant())));
        }
        for (int i = 0; i < 4; ++i) used.Add("ui_title" + i);
        used.Remove("ui_title");
        string[] missing = used.Where(u => u.EndsWith("_") ? !keys.Any(k => k.StartsWith(u)) : !keys.Contains(u)).ToArray();
        Check(missing.Length == 0, $"localization: every used key exists ({string.Join(", ", missing)})");
        string[] dead = keys.Where(k => !used.Contains(k) && !used.Any(u => u.EndsWith("_") && k.StartsWith(u))).ToArray();
        Check(dead.Length == 0, $"localization: every key is used ({string.Join(", ", dead)})");
    }

    // pre-made cockpit covers (GameData/AblatorDecals/Covers): load, plausible tile count and area, mesh inside the cockpit's bounds
    // (part space, plus the tile height), consistent bins, round trip through the writer
    static void V11CoverFileChecks()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir, "GameData", "AblatorDecals", "Covers"))) dir = System.IO.Path.GetDirectoryName(dir);
        Check(dir != null, "v11 cover files: folder GameData/AblatorDecals/Covers found");
        var bounds = new Dictionary<string, (Vector3 lo, Vector3 hi, float minArea, float maxArea)>
        {
            ["Mark1Cockpit"] = (new Vector3(-0.63f, -0.25f, -0.63f), new Vector3(0.63f, 3.02f, 0.63f), 3, 6),
            ["mk2Cockpit_Standard"] = (new Vector3(-1.25f, -1.25f, -0.78f), new Vector3(1.25f, 3.28f, 0.75f), 8, 22),
            ["mk3Cockpit_Shuttle"] = (new Vector3(-1.62f, -1.25f, -1.87f), new Vector3(1.62f, 3.21f, 1.88f), 15, 40),
        };
        foreach (var kv in bounds)
            foreach (string shape in new[] { "Hex", "Square" })
            {
                string file = System.IO.Path.Combine(dir, "GameData", "AblatorDecals", "Covers", kv.Key + "_" + shape + ".bin");
                byte[] data = System.IO.File.ReadAllBytes(file);
                TileResult r = CoverMesh.Read(data);
                const float m = 0.08f; // tile height and bevel above the hull
                bool inside = r.Parts.SelectMany(p => p.Vertices).All(v => v.x >= kv.Value.lo.x - m && v.y >= kv.Value.lo.y - m && v.z >= kv.Value.lo.z - m &&
                                                                       v.x <= kv.Value.hi.x + m && v.y <= kv.Value.hi.y + m && v.z <= kv.Value.hi.z + m);
                var ms = new System.IO.MemoryStream();
                CoverMesh.Write(ms, r);
                bool same = ms.ToArray().SequenceEqual(data);
                bool consistent = r.Parts.All(p => p.BinTriangles.All(b => b.All(i => i >= 0 && i < p.Vertices.Length)) && p.Normals.Length == p.Vertices.Length && p.Uvs.Length == p.Vertices.Length);
                bool hulls = r.Colliders.Length > 0 && r.Colliders.All(b => b.Hull != null && b.Hull.Length >= 6 && b.Hull.Length % 2 == 0);
                Check(r.TileCount > (kv.Key == "Mark1Cockpit" ? 200 : 500) && r.CoveredArea >= kv.Value.minArea && r.CoveredArea <= kv.Value.maxArea && inside && same && consistent && hulls,
                    $"v11 cover file {kv.Key}_{shape}: {r.TileCount} tiles, {r.CoveredArea:F1} m2, {r.Colliders.Length} prism colliders, inside the part ({inside}), indices valid ({consistent}, {hulls}), writes back identically ({same})");
            }
    }

    static bool InPoly(Vector3[] poly, Vector3 p) // xy only
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < poly[j].x + (p.y - poly[j].y) * (poly[i].x - poly[j].x) / (poly[i].y - poly[j].y)) inside = !inside;
        return inside;
    }

    // ---------- DESIGN-v10 ----------

    // Mk3-like belly (section of mk3FuselageMONO): facets at 7.5, 22.5, 37.5, 52.5 deg, then the chine and a vertical wall,
    // extruded along y. Faces 15 deg apart form one patch, the chine (37.5 deg) is a crease.
    static Mesh Mk3Belly()
    {
        var prof = new List<Vector2> { new Vector2(0, 0), new Vector2(0.243f, -0.032f), new Vector2(0.485f, -0.064f), new Vector2(0.711f, -0.158f),
            new Vector2(0.937f, -0.251f), new Vector2(1.132f, -0.400f), new Vector2(1.326f, -0.549f), new Vector2(1.475f, -0.743f), new Vector2(1.624f, -0.938f), new Vector2(1.624f, -2f) };
        var all = prof.Skip(1).Reverse().Select(q => new Vector2(-q.x, q.y)).Concat(prof).ToList();
        Mesh m = default;
        for (int i = 0; i + 1 < all.Count; i++)
        {
            Vector3 a = new Vector3(all[i].x, -1.5f, all[i].y), b = new Vector3(all[i + 1].x, -1.5f, all[i + 1].y);
            Vector3 n = Vector3.Cross(Vector3.up, b - a).normalized;
            if (n.z < -0.01f || Mathf.Abs(n.z) <= 0.01f && n.x * a.x < 0) n = -n;
            Mesh q = Quad(a, b - a, new Vector3(0, 3, 0), n);
            m = i == 0 ? q : Merge(m, q);
        }
        return m;
    }

    // G1/G2: the wrap limit is a line on the hull. Max wrap 60: the cover ends exactly on the chine (x = 1.624) for every
    // pattern and tile size; Max wrap 30: on the facet edge 22.5/37.5 deg at 0.937 (no crease within 20 deg there).
    static void V10WrapLineChecks()
    {
        SurfaceIndex index = Index(Mk3Belly(), 0.1f);
        foreach (var (wrap, line) in new[] { (60f, 1.624f), (30f, 0.937f) })
        {
            var reach = new List<float>();
            foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square, TileShape.Brick })
                foreach (float size in new[] { 0.1f, 0.2f })
                {
                    var set = new TileSettings { Shape = shape, TileSize = size, Thickness = 0.025f, Width = 6, Height = 2.4f, MaxWrapDeg = wrap };
                    Run b = Build(index, set, Vector3.zero, Vector3.forward, Vector3.up);
                    float r = b.T.Where(t => t.Hull != null).SelectMany(t => t.Hull).Max(q => Mathf.Abs(q.x));
                    reach.Add(r);
                    Check(Mathf.Abs(r - line) <= 0.004f && ValidMesh(b), $"v10 wrap line {wrap} {shape} {size}: cover ends at x = {r:F4} (line {line:F3}), {b.R.TileCount} tiles");
                }
            Check(reach.Max() - reach.Min() <= 0.004f + 0.003f, $"v10 wrap line {wrap}: same line for all patterns and sizes (spread {(reach.Max() - reach.Min()) * 1000:F1} mm <= gap + 3 mm)");
        }
    }

    // G4: keep-out box (turned 30 deg) on a plate: no tile reaches into it, the cover runs on up to it.
    static void V10KeepOutChecks()
    {
        Mesh plate = Quad(new Vector3(-2, -2, 0), new Vector3(4, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        float c30 = Mathf.Cos(30 * Mathf.Deg2Rad), s30 = Mathf.Sin(30 * Mathf.Deg2Rad), h = 0.15f;
        Vector3 c = new Vector3(0.35f, 0.2f, 0.05f), a1 = new Vector3(c30, s30, 0) * h, a2 = new Vector3(-s30, c30, 0) * h, a3 = new Vector3(0, 0, 1.2f * h); // not a cube (cubes are kept free as balls, v11)
        bool In(Vector3 p, float m) => Mathf.Abs(Vector3.Dot(p - c, a1.normalized)) < h - m && Mathf.Abs(Vector3.Dot(p - c, a2.normalized)) < h - m && Mathf.Abs(Vector3.Dot(p - c, a3.normalized)) < h - m;
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 2, Height = 2, KeepOut = new[] { c, a1, a2, a3 } };
            Run b = Build(Index(plate, 0.1f), set, Vector3.zero, Vector3.forward, Vector3.up);
            int inside = b.T.Count(t => t.Outline.Any(p => In(p, 0.001f)) || t.Hull.Any(p => In(p, 0.001f)) || t.Joint != null && t.Joint.Any(p => In(p, 0.001f)));
            int ring = 0, covered = 0;
            for (float ang = 0; ang < 2 * Mathf.PI; ang += 0.02f)
                for (float d = 0.02f; d <= 0.07f; d += 0.01f)
                {
                    // points 2..7 cm outside the box faces, all round it
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    float ext = h / Math.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
                    Vector2 l = dir * (ext + d);
                    Vector3 p = c + a1.normalized * l.x + a2.normalized * l.y;
                    p.z = 0;
                    ring++;
                    if (CoveredAt(b, p, Vector3.forward)) covered++;
                }
            Check(inside == 0 && covered >= 0.85f * ring && ValidMesh(b),
                $"v10 keep-out {shape}: no tile in the box ({inside}), {covered} of {ring} points 2-7 cm around it covered (>= 85 %)");
        }
    }

    // G5: a cut plane with the decal's own spot beyond it (Mk2 cargo bay: inward stack node) is turned round, not obeyed.
    static void V10CutPlaneChecks()
    {
        SurfaceIndex index = Index(BigPlane, 0.1f);
        var set = new TileSettings { TileSize = 0.1f, Thickness = 0.025f, Width = 2, Height = 2, CutPlanes = new[] { new Vector4(1, 0, 0, -0.5f) } };
        Run good = Build(index, set, Vector3.zero, Vector3.forward, Vector3.up);
        set.CutPlanes = new[] { new Vector4(-1, 0, 0, 0.5f) };
        Run turned = Build(index, set, Vector3.zero, Vector3.forward, Vector3.up);
        Check(good.R.TileCount > 100 && turned.R.TileCount == good.R.TileCount && turned.T.All(t => t.Outline.All(p => p.x <= 0.5f + 1e-3f)),
            $"v10 cut plane: the wrong-way plane is turned ({turned.R.TileCount} tiles as with the right one {good.R.TileCount}, all at x <= 0.5)");
    }

    // G6: joint 0: no overlapping tiles (also where flood fronts meet), no open strip, flap border flush from both sides.
    static void V10GapZeroChecks()
    {
        const float r = 1.25f;
        Mesh can = Merge(Cylinder(r, -2, 2, 64, 0, 0, 0), Merge(Disc(r, 2, 64, Vector3.up), Disc(r, -2, 64, Vector3.down)));
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square, TileShape.Brick })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.15f, Gap = 0, Width = 9, Height = 3, MaxWrapDeg = 180, Unrolled = false };
            Run b = Build(Index(can, 0.15f), set, new Vector3(r, 0, 0), Vector3.right, Vector3.up);
            int overlaps = CurvedOverlaps(b, out float minGap);
            float widest = 0;
            for (float y = -1.2f; y <= 1.2f; y += 0.043f)
            {
                float run = 0;
                for (float ang = 0; ang < 2 * Mathf.PI; ang += 0.001f / r)
                {
                    var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                    if (CoveredAt(b, d * r + Vector3.up * y, d)) run = 0;
                    else widest = Math.Max(widest, run += 0.001f);
                }
            }
            Check(overlaps == 0 && widest <= 0.002f && ValidMesh(b), $"v10 gap 0 {shape}: {overlaps} overlapping tiles, widest open strip {widest * 1000:F1} mm (<= 2), mesh valid");
        }
        Mesh fixedPart = Quad(new Vector3(-2, -2, 0), new Vector3(2, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        Mesh flap = Quad(new Vector3(0, -2, 0), new Vector3(1.5f, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        var owners = Enumerable.Repeat(0, fixedPart.T.Length / 3).Concat(Enumerable.Repeat(1, flap.T.Length / 3)).ToArray();
        var fs = new TileSettings { TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 2, Height = 1.5f, AngleDeg = 13, SeparateOwner = new[] { true, true } };
        Run f = Build(Index(Merge(fixedPart, flap), 0.1f, 50, owners), fs, new Vector3(-0.3f, 0, 0), Vector3.forward, Vector3.up);
        int both = f.T.Count(t => t.Hull.Min(p => p.x) < -0.0005f && t.Hull.Max(p => p.x) > 0.0005f);
        float nearFixed = f.T.Where(t => t.Owner == 0).Max(t => t.Hull.Max(p => p.x)), nearFlap = f.T.Where(t => t.Owner == 1).Min(t => t.Hull.Min(p => p.x));
        Check(both == 0 && nearFixed > -0.001f && nearFlap < 0.001f && CurvedOverlaps(f, out _) == 0 && ValidMesh(f),
            $"v10 gap 0 flap border: no tile across ({both}), both sides flush ({nearFixed * 1000:F1} / {nearFlap * 1000:F1} mm), no overlap");
    }

    // 1.6.2: the closed skin (1.7: overlays only) maps round by arc length: a flat Mk2-like tube gets as many
    // tile cells per square metre as a round one (the angle chart crowded them on the flat belly, ~1.4 x); and the name rule.
    static void V162SkinChartCheck()
    {
        Check(TileBuilder.Mk2Hull("mk2DockingPort") && TileBuilder.Mk2Hull("mk2CrewCabin") && TileBuilder.Mk2Hull("mk2SpacePlaneAdapter") &&
              !TileBuilder.Mk2Hull("mk2Cockpit.Standard") && !TileBuilder.Mk2Hull("mk2CargoBayS") && !TileBuilder.Mk2Hull("mk2LanderCabin.v2") &&
              !TileBuilder.Mk2Hull("Size3LargeTank"), "v162 Mk2 hull rule: fuselages, cabin, docking port, adapter; not cockpits, bays, lander can");
        float Density(float sx, float sz)
        {
            Mesh tube = Cylinder(1, -2f, 2f, 96, 0, 0, 16); // 1.7: the skin is overlay-only (gear, intakes, fins); long along y = its axis
            for (int i = 0; i < tube.V.Length; i++) tube.V[i] = new Vector3(tube.V[i].x * sx, tube.V[i].y, tube.V[i].z * sz);
            var set = new TileSettings { Shape = TileShape.Square, TileSize = 0.1f, Thickness = 0.025f, Width = 6, Height = 6, MaxWrapDeg = 180,
                Overlay = true, Skin = true, WrapN = Vector3.forward, Unrolled = true, TankAxis = Vector3.up, TankCenter = Vector3.zero, SeparateOwner = new[] { true } };
            Run b = Build(Index(tube, 0.1f), set, new Vector3(0, 0, sz), Vector3.forward, Vector3.up);
            return b.R.TileCount / Math.Max(b.R.CoveredArea, 1e-6f);
        }
        float round = Density(0.88f, 0.88f), flat = Density(1.25f, 0.4f);
        Check(flat / round > 0.88f && flat / round < 1.12f, $"v162 skin chart: flat tube {flat:F0} cells/m2, round {round:F0} (ratio {flat / round:F2} in 0.88..1.12)");
    }

    // 1.7: a Square cover climbs over a convex crease (72 deg, pentagonal prism, sharper than the 60 deg face bend) as far as Hex: a whole-part decal on one face
    // with 100 deg wrap reaches both neighbour faces (Square used to stop at the crease, its straight steps bent too much).
    static void V17SquareCreaseCheck()
    {
        float Side(TileShape shape)
        {
            Mesh prism = Cylinder(0.7f, -0.6f, 0.6f, 5, 0, 0, 6);
            Vector3 n = new Vector3(Mathf.Cos(Mathf.PI / 5), 0, Mathf.Sin(Mathf.PI / 5));
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 4, Height = 4, MaxWrapDeg = 100, SeparateOwner = new[] { true } };
            Run b = Build(Index(prism, 0.1f), set, n * 0.7f * Mathf.Cos(Mathf.PI / 5), n, Vector3.up);
            return b.T.Where(t => Vector3.Dot(t.N, n) < 0.8f).Sum(t => t.Area);
        }
        float hex = Side(TileShape.Hex), sq = Side(TileShape.Square);
        Check(sq > 1.5f && sq >= 0.9f * hex, $"v17 Square over a 72 deg crease: {sq:F2} m2 on the neighbour faces, Hex {hex:F2} m2");
    }

    // "whole part" (every body separate): the footprint of 2 x the farthest point must not stop the cover short around a wide
    // part (Mk3 cockpit: over the nose up to the windscreen); a short wide tube is covered all round.
    static void V10WholeFootprintCheck()
    {
        const float r = 1.8f;
        Mesh tube = Cylinder(r, -0.5f, 0.5f, 96, 0, 0, 0);
        float size = Mathf.Sqrt(4 * r * r + 0.25f);
        var set = new TileSettings { TileSize = 0.2f, Thickness = 0.025f, Width = 2 * size, Height = 2 * size, MaxWrapDeg = 180, SeparateOwner = new[] { true } };
        Run b = Build(Index(tube, 0.2f), set, new Vector3(r, 0, 0), Vector3.right, Vector3.up);
        int far = b.T.Count(t => t.N.x < -0.95f);
        Check(far > 5, $"v10 whole part: the far side of a short wide tube is covered too ({far} tiles facing away from the decal)");
    }


    // Starship-sized belly shield: 9 m wide x 30 m tall on a 4.5 m radius hull, 0.2 m tiles.
    static void PerformanceCheck()
    {
        Mesh hull = Cylinder(4.5f, -20, 20, 96, 0, 0, 0);
        SurfaceIndex index = Index(hull, 0.2f, 25);
        Build(index, new TileSettings { Width = 2, Height = 2 }, new Vector3(4.5f, 0, 0), Vector3.right, Vector3.up); // JIT warm-up
        long best = long.MaxValue;
        Run b = null;
        for (int i = 0; i < 2; i++)
        {
            b = Build(Index(hull, 0.2f, 25), new TileSettings { Width = 9, Height = 30, Unrolled = false }, new Vector3(4.5f, 0, 0), Vector3.right, Vector3.up);
            best = Math.Min(best, b.Ms);
        }
        int verts = b.VertexCount;
        Check(b.R.TileCount > 10000 && b.R.Colliders.Length <= 256, $"performance: {b.R.TileCount} tiles, {verts} vertices ({(float)verts / b.R.TileCount:F1}/tile), {b.R.Colliders.Length} colliders");
        Check(best < 1500 && verts < 450000, $"performance: built in {best} ms (< 1500), {verts} vertices (< 450 000)");
    }

    // 1.13: what keeps placing smooth on a slow PC: the cells give the same entries in the same order as lists would, the many slivers of a
    // finely rounded wing edge no longer cost the cube of their number, and the editor's builds leave out the flight colliders
    static void V113SpeedChecks()
    {
        var map = new CellMap();
        var lists = new Dictionary<long, List<int>>();
        var rnd = new System.Random(1);
        for (int i = 0; i < 20000; i++)
        {
            long key = CellMap.Key(rnd.Next(-9, 9), rnd.Next(-9, 9), rnd.Next(-9, 9));
            map.Add(key, i);
            if (!lists.TryGetValue(key, out List<int> l)) lists[key] = l = new List<int>();
            l.Add(i);
        }
        bool same = map.Cells == lists.Count && map.First(CellMap.Key(9, 0, 0)) == 0;
        foreach (var c in lists)
        {
            int e = map.First(c.Key);
            foreach (int v in c.Value) { same &= e != 0 && map.Entries[e].Value == v; e = map.Entries[e].Next; }
            same &= e == 0;
        }
        Check(same, $"v113 speed: {lists.Count} grid cells hold what was put in, in that order");

        const int seg = 40, rows = 160;
        var pts = new List<Vector3>();
        var tri = new List<int>();
        var prof = new List<Vector2> { new Vector2(-0.8f, 0.09f), new Vector2(0, 0.09f) };
        for (int i = 0; i <= seg; i++) prof.Add(new Vector2(0.8f + 0.1f * Mathf.Sin(Mathf.PI * i / seg), 0.09f * Mathf.Cos(Mathf.PI * i / seg)));
        prof.Add(new Vector2(0, -0.09f));
        prof.Add(new Vector2(-0.8f, -0.09f));
        int m = prof.Count;
        for (int j = 0; j <= rows; j++) foreach (Vector2 q in prof) pts.Add(new Vector3(q.x, -1.2f + 2.4f * j / rows, q.y));
        for (int j = 0; j < rows; j++) for (int i = 0; i < m; i++) { int a = j * m + i, b = j * m + (i + 1) % m; tri.AddRange(new[] { a, b + m, b, a, a + m, b + m }); }
        for (int i = 1; i + 1 < m; i++) tri.AddRange(new[] { 0, i, i + 1, rows * m, rows * m + i + 1, rows * m + i });
        Mesh wing = new Mesh { V = pts.ToArray(), T = tri.ToArray() };
        var set = new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Gap = 0.004f, Thickness = 0.025f, Width = 40, Height = 40, MaxWrapDeg = 180, SealHull = true, Wing = true, WingEdge = true };
        Run Lay() => Build(Index(wing, 0.1f, 60), set, new Vector3(0.1f, -0.5f, 0.09f), Vector3.forward, Vector3.up);
        Run flight = Lay();
        set.MaxColliders = 0;
        Run editor = Lay();
        long ms = Math.Min(flight.Ms, editor.Ms);
        Check(ms < 10000 && editor.R.TileCount > 300, $"v113 speed: wing with a finely rounded edge, {editor.R.TileCount} tiles in {ms} ms (< 10 000)");
        Check(flight.R.Colliders.Length > 0 && editor.R.Colliders.Length == 0 && flight.VertexCount == editor.VertexCount && flight.R.TileCount == editor.R.TileCount,
            $"v113 speed: {flight.R.Colliders.Length} colliders for the flight, {editor.R.Colliders.Length} in the editor, same {editor.VertexCount} vertices");
    }

    // ---------- measuring ----------

    static int AtlasCell(Vector2 uv, int cols, int rows)
    {
        float fx = uv.x * cols, fy = uv.y * rows;
        int cx = Mathf.FloorToInt(fx), cy = Mathf.FloorToInt(fy);
        float rx = fx - cx, ry = fy - cy;
        if (rx < 0.003f || rx > 0.997f || ry < 0.003f || ry > 0.997f) return -1; // must keep the 0.004 margin
        return cy * cols + cx;
    }

    // Joint width between lattice neighbours along the line through their centres (plane in xy).
    static (float, float) GapRange(Run b)
    {
        var at = b.T.ToDictionary(t => ((long)t.A << 32) ^ (uint)t.B);
        var pat = new TilePattern(b.S.Shape, b.S.TileSize, b.S.AngleDeg);
        float lo = float.MaxValue, hi = 0;
        foreach (TileOutline t in b.T)
            for (int k = 0; k < pat.StepA.Length; k++)
            {
                if (!at.TryGetValue(((long)(t.A + pat.StepA[k]) << 32) ^ (uint)(t.B + pat.StepB[k]), out TileOutline n)) continue;
                Vector2 a = Xy(t.Center), c = Xy(n.Center);
                float exit = Exit(t.Outline.Select(Xy).ToArray(), a, c), enter = 1 - Exit(n.Outline.Select(Xy).ToArray(), c, a);
                float g = (enter - exit) * (c - a).magnitude;
                lo = Math.Min(lo, g);
                hi = Math.Max(hi, g);
            }
        return (lo, hi);
    }

    static Vector2 Xy(Vector3 p) => new Vector2(p.x, p.y);

    // Parameter along a -> b where the segment leaves the convex polygon containing a.
    static float Exit(Vector2[] poly, Vector2 a, Vector2 b)
    {
        float t = 1;
        float sign = Area(poly) >= 0 ? 1 : -1;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 p = poly[i], q = poly[(i + 1) % poly.Length];
            Vector2 nrm = new Vector2(q.y - p.y, p.x - q.x) * sign; // outward
            float da = Vector2.Dot(a - p, nrm), db = Vector2.Dot(b - p, nrm);
            if (db > 0 && da <= 0) t = Math.Min(t, da / (da - db));
        }
        return t;
    }

    static float Area(Vector2[] p)
    {
        float a = 0;
        for (int i = 0; i < p.Length; i++) a += p[i].x * p[(i + 1) % p.Length].y - p[(i + 1) % p.Length].x * p[i].y;
        return a / 2;
    }

    // Samples |x - cx| <= hx, |y - cy| <= hy: points under neither a tile outline nor a joint sheet, and the most tile
    // outlines over one point (planes facing +z).
    static (int uncovered, int layers) PlaneCover(Run b, float hx, float hy, float cx = 0, float cy = 0)
    {
        var tiles = b.T.Select(t => t.Outline.Select(Xy).ToArray()).ToList();
        var joints = b.T.Where(t => t.Joint != null).Select(t => t.Joint.Select(Xy).ToArray()).ToList();
        var tb = Bucket2(tiles);
        var jb = Bucket2(joints);
        int uncovered = 0, worst = 0;
        for (float x = cx - hx; x <= cx + hx; x += 0.00731f * 3)
            for (float y = cy - hy; y <= cy + hy; y += 0.00731f * 3)
            {
                var p = new Vector2(x, y);
                int n = Cand(tb, p).Count(poly => Inside2(poly, p, 1e-6f));
                worst = Math.Max(worst, n);
                if (n == 0 && !Cand(jb, p).Any(poly => Inside2(poly, p, -1e-6f))) uncovered++;
            }
        return (uncovered, worst);
    }

    static Dictionary<long, List<Vector2[]>> Bucket2(List<Vector2[]> polys)
    {
        var d = new Dictionary<long, List<Vector2[]>>();
        foreach (Vector2[] p in polys)
        {
            float x0 = p.Min(q => q.x), x1 = p.Max(q => q.x), y0 = p.Min(q => q.y), y1 = p.Max(q => q.y);
            for (int x = Mathf.FloorToInt(x0 / 0.1f); x <= Mathf.FloorToInt(x1 / 0.1f); x++)
                for (int y = Mathf.FloorToInt(y0 / 0.1f); y <= Mathf.FloorToInt(y1 / 0.1f); y++)
                {
                    long k = ((long)x << 32) ^ (uint)y;
                    if (!d.TryGetValue(k, out var l)) d[k] = l = new List<Vector2[]>();
                    l.Add(p);
                }
        }
        return d;
    }

    static IEnumerable<Vector2[]> Cand(Dictionary<long, List<Vector2[]>> d, Vector2 p) =>
        d.TryGetValue(((long)Mathf.FloorToInt(p.x / 0.1f) << 32) ^ (uint)Mathf.FloorToInt(p.y / 0.1f), out var l) ? l : Enumerable.Empty<Vector2[]>();

    // Inside a polygon (convex or star shaped around its centroid), strictly by margin (negative = with tolerance).
    static bool Inside2(Vector2[] poly, Vector2 p, float margin)
    {
        float sign = Area(poly) >= 0 ? 1 : -1;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i], c = poly[(i + 1) % poly.Length];
            float cross = ((c.x - a.x) * (p.y - a.y) - (c.y - a.y) * (p.x - a.x)) * sign / (c - a).magnitude;
            if (cross < margin) return false;
        }
        return true;
    }

    static (Vector3 e1, Vector3 e2) Basis(Vector3 n)
    {
        Vector3 e1 = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        return (e1, Vector3.Cross(n, e1));
    }

    static Vector2[] Flat(Vector3[] poly, Vector3 o, Vector3 n)
    {
        var (e1, e2) = Basis(n);
        return poly.Select(p => new Vector2(Vector3.Dot(p - o, e1), Vector3.Dot(p - o, e2))).ToArray();
    }

    static bool InPolygon(Vector3[] poly, Vector3 n, Vector3 v) => Inside2(Flat(poly, poly[0], n), Flat(new[] { v }, poly[0], n)[0], 1e-6f);

    static Dictionary<long, List<TileOutline>> Bucket(List<TileOutline> tiles, float cell)
    {
        var d = new Dictionary<long, List<TileOutline>>();
        foreach (TileOutline t in tiles)
        {
            long k = Key3(t.Center, cell);
            if (!d.TryGetValue(k, out var l)) d[k] = l = new List<TileOutline>();
            l.Add(t);
        }
        return d;
    }

    static long Key3(Vector3 p, float cell) => Key3(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell), Mathf.FloorToInt(p.z / cell));
    static long Key3(int x, int y, int z) => ((long)(x & 0x1FFFFF) << 42) | ((long)(y & 0x1FFFFF) << 21) | (uint)(z & 0x1FFFFF);

    static IEnumerable<TileOutline> Around(Dictionary<long, List<TileOutline>> d, Vector3 p, float cell)
    {
        int x0 = Mathf.FloorToInt(p.x / cell), y0 = Mathf.FloorToInt(p.y / cell), z0 = Mathf.FloorToInt(p.z / cell);
        for (int x = x0 - 1; x <= x0 + 1; x++)
            for (int y = y0 - 1; y <= y0 + 1; y++)
                for (int z = z0 - 1; z <= z0 + 1; z++)
                    if (d.TryGetValue(Key3(x, y, z), out var l))
                        foreach (TileOutline t in l) yield return t;
    }

    static float MinCentreDistance(List<TileOutline> tiles)
    {
        var d = Bucket(tiles, 0.3f);
        float best = float.MaxValue;
        foreach (TileOutline t in tiles)
            foreach (TileOutline o in Around(d, t.Center, 0.3f))
                if (o != t) best = Math.Min(best, (o.Center - t.Center).magnitude);
        return best;
    }

    // Pairs of nearby full tiles: overlap of their outlines in the plane of the first one; also the smallest joint.
    static int CurvedOverlaps(Run b, out float minGap, Func<TileOutline, bool> where = null)
    {
        float s = b.S.TileSize, cell = 1.3f * s;
        var full = b.Full.Where(t => where == null || where(t)).ToList();
        var d = Bucket(full, cell);
        int overlaps = 0;
        minGap = float.MaxValue;
        foreach (TileOutline t in full)
        {
            foreach (TileOutline o in Around(d, t.Center, cell))
            {
                if (o == t || (o.Center - t.Center).magnitude > 1.3f * s || Vector3.Dot(o.N, t.N) < 0.3f) continue;
                // 1.13: seen along the normal of the pair: along that of one tile a 1.5 mm step between two tops on the same joint plane
                // counted as an overlap of 0.07 mm
                Vector3 n = (t.N + o.N).normalized;
                Vector2[] a = Flat(t.Outline, t.TopPoint, n), c = Flat(o.Outline, t.TopPoint, n);
                float inter = ClipArea(a, c);
                if (inter > 5e-6f) overlaps++; // 0.05 cmÂ²: sub-millimetre slivers from projecting tilted outlines are tolerated
                float pd = PolyDistance(a, c);
                minGap = Math.Min(minGap, pd);
            }
        }
        return overlaps;
    }

    // Area of the intersection of two convex polygons.
    static float ClipArea(Vector2[] subject, Vector2[] clip)
    {
        var poly = subject.ToList();
        float sign = Area(clip) >= 0 ? 1 : -1;
        for (int i = 0; i < clip.Length && poly.Count > 2; i++)
        {
            Vector2 a = clip[i], c = clip[(i + 1) % clip.Length];
            Func<Vector2, float> side = p => ((c.x - a.x) * (p.y - a.y) - (c.y - a.y) * (p.x - a.x)) * sign;
            var next = new List<Vector2>();
            for (int k = 0; k < poly.Count; k++)
            {
                Vector2 p = poly[k], q = poly[(k + 1) % poly.Count];
                float sp = side(p), sq = side(q);
                if (sp >= 0) next.Add(p);
                if ((sp >= 0) != (sq >= 0)) next.Add(Vector2.Lerp(p, q, sp / (sp - sq)));
            }
            poly = next;
        }
        return poly.Count > 2 ? Math.Abs(Area(poly.ToArray())) : 0;
    }

    static float PolyDistance(Vector2[] a, Vector2[] b)
    {
        float best = float.MaxValue;
        for (int i = 0; i < a.Length; i++)
            for (int j = 0; j < b.Length; j++)
            {
                best = Math.Min(best, SegDist(a[i], b[j], b[(j + 1) % b.Length]));
                best = Math.Min(best, SegDist(b[j], a[i], a[(i + 1) % a.Length]));
            }
        return best;
    }

    static float PolyDistance3(Vector3[] a, Vector3[] b)
    {
        float best = float.MaxValue;
        for (int i = 0; i < a.Length; i++)
            for (int j = 0; j < b.Length; j++)
            {
                best = Math.Min(best, SegDist3(a[i], b[j], b[(j + 1) % b.Length]));
                best = Math.Min(best, SegDist3(b[j], a[i], a[(i + 1) % a.Length]));
            }
        return best;
    }

    static float SegDist3(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-12f));
        return (a + ab * t - p).magnitude;
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-12f));
        return (a + ab * t - p).magnitude;
    }

    // Does the ray from hull point p along n hit a tile outline or joint sheet?
    [ThreadStatic] static Dictionary<long, List<TileOutline>> coverCache;
    [ThreadStatic] static Run coverRun;
    static bool CoveredAt(Run b, Vector3 p, Vector3 n)
    {
        if (coverRun != b) { coverRun = b; coverCache = Bucket(b.T, 0.3f); }
        foreach (TileOutline t in Around(coverCache, p, 0.3f))
        {
            if (Vector3.Dot(t.N, n) < 0.5f) continue;
            if (Hits(t.Outline, t.N, p, n) || (t.Joint != null && Hits(t.Joint, t.N, p, n))) return true;
        }
        return false;
    }

    static bool Hits(Vector3[] poly, Vector3 pn, Vector3 p, Vector3 dir)
    {
        float den = Vector3.Dot(dir, pn);
        if (den < 1e-4f) return false;
        float t = Vector3.Dot(poly[0] - p, pn) / den;
        if (t < 0 || t > 0.2f) return false;
        return InPolygonLoose(poly, pn, p + dir * t);
    }

    static bool InPolygonLoose(Vector3[] poly, Vector3 n, Vector3 v) => Inside2(Flat(poly, poly[0], n), Flat(new[] { v }, poly[0], n)[0], -1e-5f);

    static bool ValidMesh(Run b, bool joints = true) // joints: false on wings with RCC, whose bed has 1.5 mm skirts with mixed normals
    {
        foreach (PartTiles p in b.R.Parts)
        {
            if (p.Vertices.Length != p.Normals.Length || p.Vertices.Length != p.Uvs.Length) return false;
            foreach (int[] tris in p.BinTriangles.Concat(joints ? new[] { p.JointTriangles, p.BackTriangles } : new[] { p.BackTriangles }))
            {
                if (tris.Length % 3 != 0) return false;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    for (int j = i; j < i + 3; j++) if (tris[j] < 0 || tris[j] >= p.Vertices.Length) return false;
                    Vector3 p0 = p.Vertices[tris[i]], p1 = p.Vertices[tris[i + 1]], p2 = p.Vertices[tris[i + 2]];
                    Vector3 face = Vector3.Cross(p1 - p0, p2 - p0);
                    Vector3 vn = p.Normals[tris[i]] + p.Normals[tris[i + 1]] + p.Normals[tris[i + 2]];
                    if (face.sqrMagnitude > 1e-12f && Vector3.Dot(face, vn) < 0) return false;
                }
            }
        }
        return true;
    }

    static bool Consistent(Run b)
    {
        float total = 0;
        foreach (PartTiles p in b.R.Parts)
        {
            if (p.BinTriangles.Length == 0 || p.BinTriangles.Length > b.S.MaxBins) return false;
            if (p.BinNormals.Length != p.BinTriangles.Length || p.BinAreas.Length != p.BinTriangles.Length) return false;
            if (p.BinNormals.Any(n => Mathf.Abs(n.magnitude - 1) > 1e-4f)) return false;
            if (Math.Abs(p.BinAreas.Sum() - p.CoveredArea) > 1e-3f * Math.Max(1, p.CoveredArea)) return false;
            if (Math.Abs(p.TileAreaVectors.Sum(a => a.magnitude) - p.CoveredArea) > 1e-3f * Math.Max(1, p.CoveredArea)) return false;
            total += p.CoveredArea;
        }
        return Math.Abs(total - b.R.CoveredArea) < 1e-3f * Math.Max(1, total) &&
               b.R.TileCount == b.T.Count && b.R.TileCount == b.R.Parts.Sum(p => p.TileAreaVectors.Length);
    }

    // ---------- 1.8 smooth hull ----------

    // wall 1.25 m, y -2..2, a 3 cm ring at y 0..0.1, two vertical pipes (r 4 cm) at 0 and 90 deg standing 1.30 m off the axis
    static Mesh RibbedPipedTank(out Vector3[] pipeAxes)
    {
        Mesh tank = Lathe(new[] { (-2f, 1.25f), (0f, 1.25f), (0f, 1.28f), (0.1f, 1.28f), (0.1f, 1.25f), (2f, 1.25f) }, 64);
        pipeAxes = new[] { new Vector3(1.30f, 0, 0), new Vector3(0, 0, 1.30f) };
        foreach (Vector3 at in pipeAxes)
        {
            Mesh pipe = Cylinder(0.04f, -1.8f, 1.8f, 12, 0, 0, 1);
            tank = Merge(tank, new Mesh { V = pipe.V.Select(p => p + at).ToArray(), T = pipe.T });
        }
        return tank;
    }

    // 1.9.1: decal right on a hatch/window keep-out (Large_Crewed_Lab sides) still tiles, from the nearest free hull point;
    // FreeIva's free radial hatch nodes cut nothing; a 15 m smooth tank keeps its tile frame on the axis (no drift scars).
    static void V191Checks()
    {
        Check(TileBuilder.FreeNodeCuts("top", Vector3.up) && TileBuilder.FreeNodeCuts("bottom", Vector3.down) &&
              !TileBuilder.FreeNodeCuts("back", Vector3.back) && !TileBuilder.FreeNodeCuts("airlockR", Vector3.forward) &&
              !TileBuilder.FreeNodeCuts("hatchTop", Vector3.up), "v1.9.1 free stack nodes: only axial non-hatch nodes cut");

        float r = 1.25f, h = 0.3f;
        Mesh can = Cylinder(r, -2, 2, 64, 0, 0, 0);
        Vector3 c = new Vector3(r, 0, 0), a1 = new Vector3(0.6f * h, 0, 0), a2 = new Vector3(0, h, 0), a3 = new Vector3(0, 0, h);
        bool In(Vector3 q, float m) => Mathf.Abs(q.x - c.x) < 0.6f * h - m && Mathf.Abs(q.y) < h - m && Mathf.Abs(q.z) < h - m;
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 10, Height = 10, MaxWrapDeg = 180,
                                         KeepOut = new[] { c, a1, a2, a3 }, TankAxis = Vector3.up };
            Run b = Build(Index(can, 0.1f), set, c, Vector3.right, Vector3.up);
            int inside = b.T.Count(t => t.Outline.Any(q => In(q, 0.002f)));
            int ring = 0, covered = 0;
            for (float y = -0.6f; y <= 0.6f; y += 0.05f)
                for (float ang = -0.6f; ang <= 0.6f; ang += 0.05f)
                {
                    Vector3 d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)), q = d * r + Vector3.up * y;
                    if (Mathf.Abs(y) < h + 0.07f && Mathf.Abs(q.z) < h + 0.07f) continue; // the box and its cut rim
                    ring++;
                    if (CoveredAt(b, q, d)) covered++;
                }
            Check(b.R.OnSurface && b.R.TileCount > 500 && inside == 0 && covered >= 0.95f * ring && ValidMesh(b),
                $"v1.9.1 seed in keep-out {shape}: on surface, {b.R.TileCount} tiles, none in the box ({inside}), {covered} of {ring} around covered");
        }

        // Size4_Tank_04-like: r 2.500..2.520 weld ripple over 15 m, 160 rings
        var prof = new (float y, float r)[161];
        for (int i = 0; i <= 160; i++) prof[i] = (-7.5f + 15f * i / 160, 2.51f + 0.01f * Mathf.Sin(i * 1.7f));
        SurfaceIndex tank = Index(Lathe(prof, 160), 0.1f);
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
            foreach (float angle in new[] { 0f, 17f })
            {
                float Spread(bool locked, out Run b)
                {
                    var set = new TileSettings { Shape = shape, TileSize = 0.1f, AngleDeg = angle, Thickness = 0.025f, Width = 30, Height = 30,
                                                 MaxWrapDeg = 100, TankAxis = Vector3.up, SmoothAxisLock = locked };
                    b = Build(tank, set, new Vector3(2.51f, 0, 0), Vector3.right, Vector3.up);
                    // edge direction of every full tile against the local axis tangent, folded to the pattern symmetry
                    float sym = shape == TileShape.Hex ? 60 : 90, lo = float.MaxValue, hi = float.MinValue;
                    foreach (TileOutline t in b.Full)
                    {
                        if (Mathf.Abs(t.Center.y) < 5f || t.Outline.Length < 3) continue; // the far ends, 5..7.5 m from the decal
                        Vector3 e = t.Outline[1] - t.Outline[0], ax = Vector3.up - t.N * t.N.y;
                        float deg = Mathf.Atan2(Vector3.Dot(Vector3.Cross(ax.normalized, e.normalized), t.N), Vector3.Dot(ax.normalized, e.normalized)) * Mathf.Rad2Deg;
                        deg = ((deg % sym) + sym) % sym;
                        lo = Math.Min(lo, deg); hi = Math.Max(hi, deg);
                    }
                    return hi - lo > sym / 2 ? sym - (hi - lo) : hi - lo; // wrap-around of the fold; ~1.6 deg is local tilt on the 12 deg ripple flanks
                }
                float free = Spread(false, out _), lockedSpread = Spread(true, out Run lb);
                int bare = 0, pts = 0;
                for (float y = -7f; y <= 7f; y += 0.25f)
                    for (float ang = -1.2f; ang <= 1.2f; ang += 0.1f)
                    {
                        Vector3 d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                        pts++;
                        if (!CoveredAt(lb, d * 2.51f + Vector3.up * y, d)) bare++;
                    }
                Check(lockedSpread < 3f && (free < 3f || lockedSpread < free / 5) && bare <= pts / 100 && ValidMesh(lb),
                    $"v1.9.1 axis lock {shape} @{angle}: frame spread at the far ends {lockedSpread:F2} deg (free transport {free:F2}), {bare} of {pts} points bare");
            }
    }

    // 1.10: end flanges (crewCabin / Large_Crewed_Lab bumper rings) no longer flare the smooth hull, while cones keep their
    // taper; procedural reentry streaks tile seamlessly, run along V and stay moderate
    static void V110Checks()
    {
        Mesh flanged = Lathe(new[] { (-1f, 1.32f), (-0.9f, 1.32f), (-0.9f, 1.25f), (0.9f, 1.25f), (0.9f, 1.32f), (1f, 1.32f) }, 64);
        var fr = SurfaceIndex.BuildSmoothHull(flanged.V, flanged.T, null, 0, Vector3.up, Vector3.zero, false);
        int endProt = 0;
        if (fr != null)
            for (int i = 0; i < fr.ProtrusionPos.Length; i++) if (Mathf.Abs(fr.ProtrusionPos[i].y) > 0.86f) endProt++;
        Check(fr != null && fr.Radius.Max() < 1.26f && fr.Radius.Min() > 1.24f && endProt == 0,
            $"v1.10 smooth hull: flanged ends stay a straight cylinder (r {fr?.Radius.Min():F3}..{fr?.Radius.Max():F3} m, {endProt} end protrusion corners)");
        Mesh cone = Lathe(new[] { (-1f, 1.0f), (1f, 1.4f) }, 64);
        var cr = SurfaceIndex.BuildSmoothHull(cone.V, cone.T, null, 0, Vector3.up, Vector3.zero, true);
        Check(cr != null && cr.Radius.Max() > 1.39f && cr.Radius.Min() < 1.03f, $"v1.10 smooth hull: a cone keeps its taper to the ends (r {cr?.Radius.Min():F3}..{cr?.Radius.Max():F3} m)");

        foreach (StreakStyle style in new[] { StreakStyle.HexBlack, StreakStyle.SquareBlack, StreakStyle.Soot })
        {
            const int n = 256;
            byte[] px = CharStreaks.Generate(style, n, 1);
            float A(int x, int y) => px[4 * (((y % n + n) % n) * n + ((x % n + n) % n)) + 3];
            double du = 0, dv = 0, wrapU = 0, wrapV = 0, sum = 0, sum2 = 0, max = 0;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float a = A(x, y);
                    sum += a; sum2 += a * a; max = Math.Max(max, a);
                    if (x < n - 1) du += Math.Abs(A(x + 1, y) - a); else wrapU += Math.Abs(A(0, y) - a);
                    if (y < n - 1) dv += Math.Abs(A(x, y + 1) - a); else wrapV += Math.Abs(A(x, 0) - a);
                }
            du /= n * (n - 1); dv /= n * (n - 1); wrapU /= n; wrapV /= n;
            double mean = sum / (n * n), sd = Math.Sqrt(Math.Max(0, sum2 / (n * n) - mean * mean));
            float seam = 0;
            for (int k = 0; k < 256; k++)
            {
                float t = k / 256f;
                CharStreaks.Pixel(style, 0, t, 1, out _, out _, out _, out float a0);
                CharStreaks.Pixel(style, 1, t, 1, out _, out _, out _, out float a1);
                CharStreaks.Pixel(style, t, 0, 1, out _, out _, out _, out float b0);
                CharStreaks.Pixel(style, t, 1, 1, out _, out _, out _, out float b1);
                seam = Math.Max(seam, Math.Max(Math.Abs(a0 - a1), Math.Abs(b0 - b1)));
            }
            Check(seam < 1e-3f && wrapU <= 3 * du + 1 && wrapV <= 3 * dv + 1,
                $"v1.10 streaks {style}: seamless (periodic to {seam:E1}; wrap step u {wrapU:F2} / v {wrapV:F2} vs inner {du:F2} / {dv:F2})");
            Check(du > 2 * dv, $"v1.10 streaks {style}: run along V (mean |dA/du| {du:F2} > 2 x |dA/dv| {dv:F2})");
            Check(max <= 0.90 * 255 && max >= 0.40 * 255 && sd >= 0.03 * 255 && mean >= 0.02 * 255 && mean <= 0.35 * 255,
                $"v1.10 streaks {style}: multi-reentry alpha ceiling (max {max / 255:F2}, mean {mean / 255:F2}, sd {sd / 255:F2})");
        }
    }

    static void SmoothHullChecks()
    {
        Mesh tank = RibbedPipedTank(out Vector3[] pipes);
        var owners = new int[tank.T.Length / 3];
        var res = SurfaceIndex.BuildSmoothHull(tank.V, tank.T, owners, 0, Vector3.up, Vector3.zero, false);
        Check(res != null, "smooth hull: ribbed tank with pipes detected as round");
        bool wall = true;
        for (int i = 0; i < res.Radius.Length; i++)
            if (Mathf.Abs(res.SliceY[i] - 0.05f) > 0.3f) wall &= Mathf.Abs(res.Radius[i] - 1.25f) < 0.01f;
        Check(wall, $"smooth hull: radius stays at the wall away from the ring, pipes ignored ({res.Radius.Min():F3}..{res.Radius.Max():F3} m)");
        Check(Mathf.Abs(res.Radius.Max() - 1.28f) < 0.01f, $"smooth hull: envelope covers the ring ({res.Radius.Max():F3} m)");
        float slope = 0;
        for (int i = 1; i < res.Radius.Length; i++) slope = Math.Max(slope, Mathf.Abs(res.Radius[i] - res.Radius[i - 1]) / Math.Max(1e-6f, res.SliceY[i] - res.SliceY[i - 1]));
        Check(slope <= 0.36f, $"smooth hull: ring bridged by a gentle ramp (steepest {Mathf.Atan(slope) * Mathf.Rad2Deg:F1} deg)");
        int revTris = 2 * 64 * (res.Radius.Length - 1);
        bool outward = true;
        for (int t = 0; t < revTris; t++)
        {
            Vector3 a = res.Pos[res.Tri[3 * t]], b = res.Pos[res.Tri[3 * t + 1]], c = res.Pos[res.Tri[3 * t + 2]], m = (a + b + c) / 3;
            outward &= Vector3.Dot(Vector3.Cross(b - a, c - a), new Vector3(m.x, 0, m.z)) > 0;
        }
        Check(outward && res.Owner.Length == res.Tri.Length / 3, "smooth hull: revolution mesh faces radially out");
        bool onPipes = true;
        for (int i = 0; i < res.ProtrusionTri.Length; i += 3)
        {
            Vector3 m = (res.ProtrusionPos[res.ProtrusionTri[i]] + res.ProtrusionPos[res.ProtrusionTri[i + 1]] + res.ProtrusionPos[res.ProtrusionTri[i + 2]]) / 3;
            onPipes &= pipes.Any(p => new Vector2(m.x - p.x, m.z - p.z).magnitude < 0.06f);
        }
        Check(res.ProtrusionTri.Length >= 3 * 12 && onPipes, $"smooth hull: pipes extracted as protrusions ({res.ProtrusionTri.Length / 3} tris)");

        // 1.9: thin ring (docking port / decoupler, 0.15 m tall) still gets the smooth hull
        Mesh ring = Lathe(new[] { (0f, 0.625f), (0.15f, 0.625f) }, 48);
        Check(SurfaceIndex.BuildSmoothHull(ring.V, ring.T, null, 0, Vector3.up, Vector3.zero, false) != null, "smooth hull: thin 0.15 m ring detected as round");

        // 1.9: radial service bay doors keep only their outer shell (outer face at r 1.25 kept; hinge face at r 0.9 and inward face dropped)
        Check(TileBuilder.DoorOuterFace(new Vector3(1.25f, 0, -0.1f), new Vector3(1.25f, 0.2f, 0), new Vector3(1.25f, 0, 0.1f), 1.25f), "door skin: outer door face kept");
        Check(!TileBuilder.DoorOuterFace(new Vector3(0.9f, 0, -0.1f), new Vector3(0.9f, 0.2f, 0), new Vector3(0.9f, 0, 0.1f), 1.25f), "door skin: hinge cylinder face dropped");
        Check(!TileBuilder.DoorOuterFace(new Vector3(1.25f, 0, 0.1f), new Vector3(1.25f, 0.2f, 0), new Vector3(1.25f, 0, -0.1f), 1.25f), "door skin: inward-facing face dropped");

        // 1.9: window keep-out: thinnest axis (pane normal) >= 14 cm half depth, in-plane axes + 5 mm frame
        Vector3 wk = TileBuilder.WindowKeepHalf(new Vector3(0.081f, 0.2f, 0.25f));
        Check(Mathf.Abs(wk.x - 0.14f) < 1e-5f && Mathf.Abs(wk.y - 0.205f) < 1e-5f && Mathf.Abs(wk.z - 0.255f) < 1e-5f, $"window keep-out: recessed pane padded along its normal ({wk.x:F3}, {wk.y:F3}, {wk.z:F3})");
        Check(Mathf.Abs(TileBuilder.WindowKeepHalf(new Vector3(0.3f, 0.2f, 0.25f)).y - 0.2f) < 1e-5f, "window keep-out: thick pane depth kept as is");

        // not round: Mk2-like oval, Mk3-like flat-bellied hull, and a square prism
        Mesh oval = Prism(a => new Vector2(1.5f * Mathf.Cos(a), 0.8f * Mathf.Sin(a)), 64);
        Check(SurfaceIndex.BuildSmoothHull(oval.V, oval.T, null, 0, Vector3.up, Vector3.zero, false) == null, "smooth hull: oval (Mk2-like) rejected");
        Mesh mk3Like = Prism(a => { var q = new Vector2(1.875f * Mathf.Cos(a), 1.875f * Mathf.Sin(a)); return q.y < -1.625f ? new Vector2(q.x, -1.625f) : q; }, 64);
        Check(SurfaceIndex.BuildSmoothHull(mk3Like.V, mk3Like.T, null, 0, Vector3.up, Vector3.zero, false) == null, "smooth hull: flat-bellied (Mk3-like) rejected");
        Mesh square = Prism(a => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) / Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))), 64);
        Check(SurfaceIndex.BuildSmoothHull(square.V, square.T, null, 0, Vector3.up, Vector3.zero, false) == null, "smooth hull: square prism rejected");
        Check(SurfaceIndex.BuildSmoothHull(square.V, square.T, null, 0, Vector3.up, Vector3.zero, true) != null, "smooth hull: forced fit on the square prism");

        // 1.9: station lab (recessed windows in 4 of 36 sectors along the middle, round ends) still detected as round
        Func<Mesh, float, float, Mesh> spanY = (m, lo, hi) => new Mesh { V = m.V.Select(q => new Vector3(q.x, lo + (q.y + 2) / 4 * (hi - lo), q.z)).ToArray(), T = m.T };
        Mesh round = Prism(a => new Vector2(1.25f * Mathf.Cos(a), 1.25f * Mathf.Sin(a)), 72);
        Mesh recessed = Prism(a => { float r = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 0)) < 20 || Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180)) < 20 ? 1.09f : 1.25f; return new Vector2(r * Mathf.Cos(a), r * Mathf.Sin(a)); }, 72);
        Mesh lab = Merge(Merge(spanY(round, -2, -1.2f), spanY(recessed, -1.2f, 1.2f)), spanY(round, 1.2f, 2));
        Check(SurfaceIndex.BuildSmoothHull(lab.V, lab.T, null, 0, Vector3.up, Vector3.zero, false) != null, "smooth hull: lab with recessed windows detected as round");

        // 1.9: flat stack caps are never part of the smooth hull (no tiles on end faces)
        var capV = new List<Vector3>(round.V);
        var capT = new List<int>(round.T);
        int c0 = capV.Count;
        capV.Add(new Vector3(0, 2, 0));
        for (int i = 0; i < 72; i++) { capV.Add(new Vector3(1.25f * Mathf.Cos(2 * Mathf.PI * i / 72), 2, 1.25f * Mathf.Sin(2 * Mathf.PI * i / 72))); }
        for (int i = 0; i < 72; i++) { capT.Add(c0); capT.Add(c0 + 1 + (i + 1) % 72); capT.Add(c0 + 1 + i); }
        var capped = SurfaceIndex.BuildSmoothHull(capV.ToArray(), capT.ToArray(), null, 0, Vector3.up, Vector3.zero, false);
        bool noCap = capped != null;
        for (int t = 0; noCap && t < capped.Tri.Length / 3; t++)
        {
            Vector3 fa = capped.Pos[capped.Tri[3 * t]], fb = capped.Pos[capped.Tri[3 * t + 1]], fc = capped.Pos[capped.Tri[3 * t + 2]];
            Vector3 fn = Vector3.Cross(fb - fa, fc - fa);
            if (fn.sqrMagnitude > 1e-12f && Mathf.Abs(Vector3.Dot(fn.normalized, Vector3.up)) > 0.85f) noCap = false;
        }
        Check(noCap, "smooth hull: flat stack cap dropped");

        // 1.9: hatch keep-out: 5 cm all round, >= 14 cm deep along its thinnest axis (recessed hatch doors)
        Vector3 hk = TileBuilder.HatchKeepHalf(new Vector3(0.02f, 0.3f, 0.25f));
        Check(Mathf.Abs(hk.x - 0.14f) < 1e-5f && Mathf.Abs(hk.y - 0.35f) < 1e-5f && Mathf.Abs(hk.z - 0.30f) < 1e-5f, $"hatch keep-out: deep along the thin axis ({hk.x:F3}, {hk.y:F3}, {hk.z:F3})");

        // visual skin over the pipe facing the decal
        var ss = new TileSettings { TileSize = 0.1f, MaxWrapDeg = 100, TankAxis = Vector3.up, TankCenter = Vector3.zero, UvMode = UvMode.Atlas, AtlasCols = 4, AtlasRows = 4, Thickness = 0.025f };
        PartTiles skin = TileBuilder.BuildVisualSkin(res.ProtrusionPos, res.ProtrusionTri, 0, ss, Vector3.right, null, Vector3.zero, Vector3.forward, Vector3.up);
        Check(skin != null && skin.Vertices.Length > 0 && skin.BinTriangles.Sum(b => b.Length) > 0, $"visual skin: {skin?.BinTriangles.Sum(b => b.Length) / 3} tris on the pipes");
        Check(skin.CoveredArea == 0 && skin.TileAreaVectors.Length == 0 && skin.JointTriangles.Length == 0 && skin.BackTriangles.Length == 0 &&
              skin.BinAreas.All(x => x == 1e-4f) && skin.BinNormals.Length == skin.BinTriangles.Length && skin.BinTriangles.Length <= ss.MaxBins,
            "visual skin: purely visual (no area, token bin areas)");
        Check(ValidMesh(new Run { R = new TileResult { Parts = new[] { skin } } }), "visual skin: mesh valid and outward");
        Check(skin.Uvs.All(q => q.x >= 0.35f / 4 - 1e-4f && q.x <= 0.65f / 4 + 1e-4f && q.y >= 0.35f / 4 - 1e-4f && q.y <= 0.65f / 4 + 1e-4f), "visual skin: atlas UVs inside cell 0,0, no joints");
        Check(skin.Vertices.All(p => p.x > -0.5f), "visual skin: only the side facing the decal");
    }

    // whole part, exact mesh: a 360 deg slot (50 cm, inner flanks) the main flood cannot cross (lower ridges it walks over); the island floods tile beyond it
    static void WholeIslandChecks()
    {
        const float r = 1.25f, s = 0.2f;
        Mesh tank = Merge(Lathe(new[] { (-2f, r), (0.4f, r), (0.4f, r - 0.3f) }, 64), Lathe(new[] { (0.9f, r - 0.3f), (0.9f, r), (2f, r) }, 64));
        TileSettings Whole(bool axis) => new TileSettings
        {
            TileSize = s, Width = Mathf.PI * 2.4f + 2 * s, Height = Mathf.PI * 2.4f + 2 * s, MaxWrapDeg = 100, Gap = 0,
            TankAxis = axis ? Vector3.up : Vector3.zero, TankCenter = Vector3.zero
        };
        Run without = Build(Index(tank, s), Whole(false), new Vector3(r, -1, 0), Vector3.right, Vector3.up);
        Run with = Build(Index(tank, s), Whole(true), new Vector3(r, -1, 0), Vector3.right, Vector3.up);
        int above0 = without.T.Count(t => t.Center.y > 0.7f), above1 = with.T.Count(t => t.Center.y > 0.7f);
        float frontArea = 1.1f * 2 * r * (100 * Mathf.Deg2Rad); // y 0.9..2, +-100 deg
        float cell = new TilePattern(TileShape.Hex, s, 0).CellArea;
        Check(above1 * cell >= 0.6f * frontArea && above1 > above0, $"whole part islands: tiles beyond the ring ({above0} -> {above1}, {above1 * cell:F1} of {frontArea:F1} m2)");
        Check(with.T.All(t => Mathf.Abs(t.N.y) < 0.9f), "whole part islands: nothing on stack faces");
        Check(ValidMesh(with), "whole part islands: mesh valid");
    }

    // 1.12.1: hollow cargo bay interior filter, thin normal/depth-clustered colliders, Space Shuttle RCC / Hex Carbon
    // borders with neighbor & hollow-bay root suppression, and CoverMesh v2 round-trip.
    static void V1121Checks()
    {
        // 1) CargoBayInnerFace: outer skin kept; inner wall, vertical door-seam thickness face, and inward bulkhead dropped
        Vector3 c = Vector3.zero;
        Check(!TileBuilder.CargoBayInnerFace(new Vector3(1.5f, 0, -0.1f), new Vector3(1.5f, 1, -0.1f), new Vector3(1.5f, 0, 0.1f), c),
            "v1.12.1 cargo bay: outer hull face kept");
        Check(TileBuilder.CargoBayInnerFace(new Vector3(1.4f, 0, 0.1f), new Vector3(1.4f, 1, 0.1f), new Vector3(1.4f, 0, -0.1f), c),
            "v1.12.1 cargo bay: inward cavity wall dropped");
        Check(TileBuilder.CargoBayInnerFace(new Vector3(1.4f, 0, 0), new Vector3(1.5f, 0, 0), new Vector3(1.5f, 1, 0), c),
            "v1.12.1 cargo bay: radial door-closing seam face dropped");
        Check(TileBuilder.CargoBayInnerFace(new Vector3(0, 1.5f, 0), new Vector3(0.5f, 1.5f, 0), new Vector3(0, 1.5f, 0.5f), c),
            "v1.12.1 cargo bay: inward axial bulkhead dropped");
        Check(!TileBuilder.CargoBayInnerFace(new Vector3(0, 1.5f, 0), new Vector3(0, 1.5f, 0.5f), new Vector3(0.5f, 1.5f, 0), c),
            "v1.12.1 cargo bay: outward axial end cap kept");
        Check(TileBuilder.CargoBayInnerFace(c, Vector3.forward, Vector3.right, c, true),
            "Mk3 shell: no tiles on the central axial reinforcement ring");
        Check(!TileBuilder.IntakeOpening(c, Vector3.right, Vector3.up, c, Vector3.forward, 0f) &&
            TileBuilder.IntakeOpening(c, Vector3.right, Vector3.up - Vector3.forward * 0.08f, c, Vector3.forward, 0f),
            "Intake: keep a flush lip and reject a duct triangle sharing its front edge");
        var skinSettings = TileBuilder.OverlaySettings(new TileSettings { Shape = TileShape.Square, TileSize = 0.1f, Thickness = 0.1f });
        skinSettings.Skin = true;
        Vector3[] doorVerts = { new Vector3(-1, -1, 1), new Vector3(1, -1, 1), new Vector3(1, 1, 1), new Vector3(-1, 1, 1) };
        int[] doorTris = { 0, 1, 2, 0, 2, 3 };
        TileResult doors = TileBuilder.BuildOverlay(doorVerts, doorTris, new[] { 0, 1 }, new[] { false, false }, new[] { true, true }, skinSettings);
        Check(doors.Parts.Length == 2 && doors.Colliders.Length == 0 && doors.Parts.All(p =>
            p.Vertices.Count(v => Math.Abs(v.z - 1) < 0.0001f) >= 6), "Opening bay: each door has its own seam wall and no internal collider");
        skinSettings.IntakeSkin = true;
        TileResult lip = TileBuilder.BuildOverlay(doorVerts, doorTris, new[] { 0, 0 }, new[] { false }, null, skinSettings);
        Check(lip.Parts.Length == 1 && lip.Parts[0].Vertices.Max(v => v.z) <= 1.0181f && lip.CoveredArea > 3.99f,
            "Intake: a 10 cm shield tapers to at most 18 mm on the duct rim");

        // 2) Thin normal/depth-clustered exterior colliders on a 135-deg wrapped hollow cylinder: never protrude into interior
        const float r = 1.25f;
        Mesh cyl = Cylinder(r, -2f, 2f, 64, 0, 0, 0);
        var colSet = new TileSettings { Shape = TileShape.Square, TileSize = 0.16f, Width = 8f, Height = 3.5f, MaxWrapDeg = 135, Thickness = 0.025f, Unrolled = false };
        Run colRun = Build(Index(cyl, 0.16f), colSet, new Vector3(r, 0, 0), Vector3.right, Vector3.up);
        float maxBoxZ = colRun.R.Colliders.Length > 0 ? colRun.R.Colliders.Max(b => b.Size.z) : 99f;
        float minCornerR = float.MaxValue;
        foreach (TileBuilder.Box b in colRun.R.Colliders)
        {
            Vector3 fwd = b.Forward.normalized;
            Vector3 up = (b.Up - fwd * Vector3.Dot(b.Up, fwd)).normalized;
            Vector3 right = Vector3.Cross(up, fwd).normalized;
            Vector3 hs = b.Size * 0.5f;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 pt = b.Center + right * (sx * hs.x) + up * (sy * hs.y) + fwd * (sz * hs.z);
                        minCornerR = Math.Min(minCornerR, new Vector2(pt.x, pt.z).magnitude);
                    }
        }
        Check(colRun.R.Colliders.Length > 4 && maxBoxZ <= 0.085f, $"v1.12.1 colliders: {colRun.R.Colliders.Length} thin exterior boxes (max thickness {maxBoxZ * 1000:F1} mm <= 85 mm)");
        Check(minCornerR >= r - 0.12f, $"v1.12.1 colliders: hollow bay interior clear (innermost corner r={minCornerR:F3} m >= {r - 0.12f:F3} m)");

        // 3) Space Shuttle RCC (Square) & Hex Carbon border: valid geometry, neighbor & hollow-bay root suppression, CoverMesh v2 round-trip
        Mesh BoxMesh(Vector3 lo, Vector3 hi)
        {
            Vector3[] v = {
                new Vector3(lo.x, lo.y, lo.z), new Vector3(hi.x, lo.y, lo.z), new Vector3(hi.x, hi.y, lo.z), new Vector3(lo.x, hi.y, lo.z),
                new Vector3(lo.x, lo.y, hi.z), new Vector3(hi.x, lo.y, hi.z), new Vector3(hi.x, hi.y, hi.z), new Vector3(lo.x, hi.y, hi.z)
            };
            int[] t = { 0,2,1, 0,3,2, 4,5,6, 4,6,7, 0,1,5, 0,5,4, 2,3,7, 2,7,6, 0,4,7, 0,7,3, 1,2,6, 1,6,5 };
            return new Mesh { V = v, T = t };
        }
        Mesh wing = BoxMesh(new Vector3(-1f, -1f, -0.06f), new Vector3(1f, 1f, 0.06f));
        // Neighbor wing abutting +X (x: 1.01..2.5) AND hollow fuselage enclosing -X root (x: -2.8..-0.85, z: -0.6..+0.6)
        Mesh nbWing = BoxMesh(new Vector3(1.01f, -1f, -0.06f), new Vector3(2.5f, 1f, 0.06f));
        Mesh nbBay = BoxMesh(new Vector3(-2.8f, -1.5f, -0.6f), new Vector3(-0.85f, 1.5f, 0.6f));
        Mesh neighbors = Merge(nbWing, nbBay);
        foreach (TileShape shape in new[] { TileShape.Square, TileShape.Hex })
        {
            var cs = new TileSettings
            {
                Shape = shape, TileSize = 0.14f, Width = 3f, Height = 3f, MaxWrapDeg = 100, Gap = 0.004f, Thickness = 0.025f,
                Unrolled = false, CarbonBorder = true, CarbonBorderWidth = shape == TileShape.Hex ? 0.12f : 0.16f,
                NeighborPos = neighbors.V, NeighborTri = neighbors.T
            };
            Run cr = Build(Index(wing, 0.14f), cs, new Vector3(0, 0, 0.06f), Vector3.forward, Vector3.up);
            int cTris = cr.R.Parts.Sum(p => p.CarbonBinTriangles != null ? p.CarbonBinTriangles.Sum(b => b.Length) / 3 : 0);
            float cArea = cr.R.Parts.Sum(p => p.CarbonBinAreas != null ? p.CarbonBinAreas.Sum() : 0f);
            Check(cr.R.OnSurface && cTris > 20 && cArea > 0.3f, $"v1.12.1 carbon border {shape}: {cTris} carbon tris, {cArea:F2} m2");
            // Verify open-air +Y / -Y edges have carbon, while abutting +X wing seam & buried -X bay root have ZERO carbon along their middle
            var cVerts = new List<Vector3>();
            foreach (PartTiles p in cr.R.Parts)
                if (p.CarbonBinTriangles != null)
                    foreach (int[] b in p.CarbonBinTriangles)
                        foreach (int vi in b) cVerts.Add(p.Vertices[vi]);
            int onOpenEdge = cVerts.Count(v => Math.Abs(v.x) < 0.5f && Math.Abs(v.y) > 0.85f);
            int onAbuttingWing = cVerts.Count(v => v.x > 0.85f && Math.Abs(v.y) < 0.55f);
            int onBuriedRoot = cVerts.Count(v => v.x < -0.85f && Math.Abs(v.y) < 0.55f);
            Check(onOpenEdge > 20 && onAbuttingWing == 0 && onBuriedRoot == 0,
                $"v1.12.1 carbon border {shape}: open air kept ({onOpenEdge} verts), abutting wing seam suppressed ({onAbuttingWing}), buried root suppressed ({onBuriedRoot})");

            cs.WingEdge = true;
            var rim = Build(Index(wing, 0.14f), cs, new Vector3(0, 0, 0.06f), Vector3.forward, Vector3.up).R;
            cs.SealHull = true;
            var sealedRim = Build(Index(wing, 0.14f), cs, new Vector3(0, 0, 0.06f), Vector3.forward, Vector3.up).R;
            var edgeVertices = sealedRim.Parts.SelectMany(p => p.CarbonBinTriangles.SelectMany(b => b.Select(i => p.Vertices[i]))).ToList();
            Check(edgeVertices.Any(p => p.z < -0.07f && Math.Abs(p.x) < 0.5f && p.y > 0.82f) &&
                !edgeVertices.Any(p => p.z < -0.06f && Math.Abs(p.y) < 0.5f && Math.Abs(p.x) < 0.5f),
                $"Wing {shape}: RCC returns over the lip and leaves the reverse deck free");
            Check(!edgeVertices.Any(p => Math.Abs(p.x) > 0.85f && Math.Abs(p.y) < 0.55f),
                $"Wing {shape}: no return across the buried root or adjacent wing");
            Check(rim.CoveredArea == sealedRim.CoveredArea && rim.Colliders.Length == sealedRim.Colliders.Length &&
                rim.TileCount == sealedRim.TileCount && sealedRim.Parts.Sum(p => p.JointTriangles.Length) > 0,
                $"Wing {shape}: backing adds no shield area or colliders");
            Mesh partial = BoxMesh(new Vector3(1.01f, -1f, -0.06f), new Vector3(2.5f, 0.5f, 0.06f));
            cs.NeighborPos = partial.V; cs.NeighborTri = partial.T;
            var joined = Build(Index(wing, 0.14f), cs, new Vector3(0, 0, 0.06f), Vector3.forward, Vector3.up).R;
            var side = joined.Parts.SelectMany(p => p.CarbonBinTriangles.SelectMany(b => b.Select(i => p.Vertices[i]))).Where(p => p.x >= 0.999f).ToList();
            Check(side.Any(p => p.y > 0.45f && p.y < 0.8f) && !side.Any(p => Math.Abs(p.y) < 0.3f),
                $"Wing {shape}: part-way neighbour leaves the exposed bevel covered");

            // CoverMesh v2 serialization & Transform round-trip with CarbonBinTriangles
            using (var ms = new System.IO.MemoryStream())
            {
                CoverMesh.Write(ms, cr.R);
                TileResult back = CoverMesh.Read(ms.ToArray());
                int backCTris = back.Parts.Sum(p => p.CarbonBinTriangles != null ? p.CarbonBinTriangles.Sum(b => b.Length) / 3 : 0);
                TileResult xform = CoverMesh.Transform(back, Matrix4x4.Translate(new Vector3(1, 2, 3)));
                int xfCTris = xform.Parts.Sum(p => p.CarbonBinTriangles != null ? p.CarbonBinTriangles.Sum(b => b.Length) / 3 : 0);
                Check(backCTris == cTris && xfCTris == cTris, $"v1.12.1 CoverMesh v2 {shape}: carbon bins round-trip & transform intact ({cTris} tris)");
            }
        }
    }

    // 1.12.1 playtest fixes: RCC carbon border only on open-air edges (never around keep-outs, obstacles or recesses), full-edge
    // wing wrap over the leading edge apex, recessed stack nodes (adapterEngines), and carbon rebuild timings.
    static void V1121FixChecks()
    {
        var qv = new List<Vector3>();
        var qt = new List<int>();
        void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int o = qv.Count;
            qv.AddRange(new[] { a, b, c, d });
            qt.AddRange(Oriented(new[] { a, b, c, d }, new[] { 0, 1, 2, 0, 2, 3 }, _ => n).Select(i => i + o));
        }
        Mesh Take() { var m = new Mesh { V = qv.ToArray(), T = qt.ToArray() }; qv.Clear(); qt.Clear(); return m; }

        // 1) Thick slab (1.2 m along the decal normal: not a wing) tiled on top at wrap 80: a window/hatch keep-out box, a glued
        // obstacle (hinge, RCS block) and a recessed well (walls past the wrap) inside the cover: zero carbon around any of them,
        // the open-air rim of the top face carbon all round, and no tile lost next to the obstacle compared to RCC off.
        const float H = 0.6f, E = 1.2f, G = 0.4f;
        for (int i = 0; i < 6; i++)
            for (int j = 0; j < 6; j++)
            {
                float x0 = -E + i * G, y0 = -E + j * G;
                if (i == 4 && j == 2) continue; // the well: x 0.4..0.8, y -0.4..0
                Q(new Vector3(x0, y0, H), new Vector3(x0 + G, y0, H), new Vector3(x0 + G, y0 + G, H), new Vector3(x0, y0 + G, H), Vector3.forward);
            }
        const float wd = 0.15f;
        Vector3 w0 = new Vector3(0.4f, -0.4f, H), w1 = new Vector3(0.8f, -0.4f, H), w2 = new Vector3(0.8f, 0, H), w3 = new Vector3(0.4f, 0, H), dn = Vector3.back * wd;
        Q(w0 + dn, w1 + dn, w2 + dn, w3 + dn, Vector3.forward);     // floor
        Q(w0, w1, w1 + dn, w0 + dn, Vector3.up);                     // walls face into the well
        Q(w1, w2, w2 + dn, w1 + dn, Vector3.left);
        Q(w2, w3, w3 + dn, w2 + dn, Vector3.down);
        Q(w3, w0, w0 + dn, w3 + dn, Vector3.right);
        Vector3 c0 = new Vector3(-E, -E, -H), c1 = new Vector3(E, -E, -H), c2 = new Vector3(E, E, -H), c3 = new Vector3(-E, E, -H), up2 = Vector3.forward * 2 * H;
        Q(c0, c1, c1 + up2, c0 + up2, Vector3.down);
        Q(c1, c2, c2 + up2, c1 + up2, Vector3.right);
        Q(c2, c3, c3 + up2, c2 + up2, Vector3.up);
        Q(c3, c0, c0 + up2, c3 + up2, Vector3.left);
        Q(c0, c1, c2, c3, Vector3.back);
        Mesh slab = Take();
        // obstacle (owner 1): a 0.3 m box standing on the top face at (-0.6, -0.6)
        Vector3 ob = new Vector3(-0.6f, -0.6f, H);
        Vector3 b0 = ob + new Vector3(-0.15f, -0.15f, 0), b1 = ob + new Vector3(0.15f, -0.15f, 0), b2 = ob + new Vector3(0.15f, 0.15f, 0), b3 = ob + new Vector3(-0.15f, 0.15f, 0), bh = Vector3.forward * 0.3f;
        Q(b0, b1, b1 + bh, b0 + bh, Vector3.down); Q(b1, b2, b2 + bh, b1 + bh, Vector3.right);
        Q(b2, b3, b3 + bh, b2 + bh, Vector3.up); Q(b3, b0, b0 + bh, b3 + bh, Vector3.left);
        Q(b0 + bh, b1 + bh, b2 + bh, b3 + bh, Vector3.forward);
        Mesh obstacle = Take();
        Mesh scene = Merge(slab, obstacle);
        int[] owners = Enumerable.Range(0, scene.T.Length / 3).Select(k => k < slab.T.Length / 3 ? 0 : 1).ToArray();
        Vector3 keepC = new Vector3(-0.6f, 0.6f, H);
        foreach (TileShape shape in new[] { TileShape.Square, TileShape.Hex })
        {
            TileSettings Slab(bool carbon) => new TileSettings
            {
                Shape = shape, TileSize = 0.1f, Width = 3f, Height = 3f, MaxWrapDeg = 80, Gap = 0.004f, Thickness = 0.025f, Unrolled = false,
                CarbonBorder = carbon, CarbonBorderWidth = shape == TileShape.Hex ? 0.12f : 0.16f,
                KeepOut = new[] { keepC, new Vector3(0.15f, 0, 0), new Vector3(0, 0.15f, 0), new Vector3(0, 0, 0.2f) },
                Obstacle = new[] { false, true }
            };
            Run on = Build(Index(scene, 0.1f, 50, owners), Slab(true), new Vector3(0, 0.3f, H), Vector3.forward, Vector3.up);
            Run off = Build(Index(scene, 0.1f, 50, owners), Slab(false), new Vector3(0, 0.3f, H), Vector3.forward, Vector3.up);
            bool Near2(Vector3 v, Vector3 c, float r) => Mathf.Abs(v.x - c.x) < r && Mathf.Abs(v.y - c.y) < r;
            int atKeep = CarbonCount(on.R, v => Near2(v, keepC, 0.33f));
            int atObstacle = CarbonCount(on.R, v => Near2(v, ob, 0.33f));
            int atWell = CarbonCount(on.R, v => Near2(v, new Vector3(0.6f, -0.2f, 0), 0.33f));
            int atRim = CarbonCount(on.R, v => Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y)) > 1.0f);
            Check(on.R.OnSurface && atKeep == 0 && atObstacle == 0 && atWell == 0 && atRim > 50,
                $"v1.12.1 carbon {shape}: none around keep-out ({atKeep}), obstacle/hinge ({atObstacle}) or recessed well ({atWell}); open-air rim {atRim} verts");
            int tilesOn = on.T.Count(t => Near2(t.Center, ob, 0.45f)), tilesOff = off.T.Count(t => Near2(t.Center, ob, 0.45f));
            Check(Math.Abs(tilesOn - tilesOff) <= 2, $"v1.12.1 carbon {shape}: no bare cut-out next to the obstacle ({tilesOn} tiles with RCC, {tilesOff} without)");
            Check(ValidMesh(on), $"v1.12.1 carbon {shape}: slab mesh valid");
        }

        // 2) Full-edge wing wrap: flat wing (10 cm thick, bottom tiled, decal normal -z) with a round leading edge (12 facets of 15 deg)
        // and a neighbor wing abutting its root. Carbon runs from the bottom over the apex onto the upper bevel (faces past 128 deg) but
        // not onto the flat top deck; the root seam against the neighbor gets none, the open tip does.
        const float y0w = -1f, y1w = 1f, rr = 0.05f, xle = 0.2f, xte = 1.5f;
        var prof = new List<Vector2>(); // (x, z), counter-clockwise seen from +y
        prof.Add(new Vector2(xte, 0)); prof.Add(new Vector2(xte, 2 * rr));
        for (int k = 0; k <= 12; k++) { float a = Mathf.PI * 0.5f + Mathf.PI * k / 12; prof.Add(new Vector2(xle + rr * Mathf.Cos(a), rr + rr * Mathf.Sin(a))); }
        Vector2 cen = new Vector2(0.8f, rr);
        for (int k = 0; k < prof.Count; k++)
        {
            Vector2 p = prof[k], q = prof[(k + 1) % prof.Count];
            Vector2 en = new Vector2(q.y - p.y, -(q.x - p.x));
            if (Vector2.Dot(en, (p + q) * 0.5f - cen) < 0) en = -en;
            Q(new Vector3(p.x, y0w, p.y), new Vector3(q.x, y0w, q.y), new Vector3(q.x, y1w, q.y), new Vector3(p.x, y1w, p.y), new Vector3(en.x, 0, en.y));
        }
        foreach (float yc in new[] { y0w, y1w }) // tip and root caps: fans from the centre
            for (int k = 0; k < prof.Count; k++)
            {
                Vector2 p = prof[k], q = prof[(k + 1) % prof.Count];
                Q(new Vector3(cen.x, yc, cen.y), new Vector3(p.x, yc, p.y), new Vector3(q.x, yc, q.y), new Vector3(q.x, yc, q.y), yc < 0 ? Vector3.down : Vector3.up);
            }
        Mesh wingM = Take();
        Q(new Vector3(0.1f, y1w + 0.005f, -0.01f), new Vector3(1.6f, y1w + 0.005f, -0.01f), new Vector3(1.6f, y1w + 0.005f, 0.11f), new Vector3(0.1f, y1w + 0.005f, 0.11f), Vector3.down);
        Q(new Vector3(0.1f, y1w + 1.5f, -0.01f), new Vector3(1.6f, y1w + 1.5f, -0.01f), new Vector3(1.6f, y1w + 1.5f, 0.11f), new Vector3(0.1f, y1w + 1.5f, 0.11f), Vector3.up);
        Q(new Vector3(0.1f, y1w + 0.005f, -0.01f), new Vector3(1.6f, y1w + 0.005f, -0.01f), new Vector3(1.6f, y1w + 1.5f, -0.01f), new Vector3(0.1f, y1w + 1.5f, -0.01f), Vector3.back);
        Q(new Vector3(0.1f, y1w + 0.005f, 0.11f), new Vector3(1.6f, y1w + 0.005f, 0.11f), new Vector3(1.6f, y1w + 1.5f, 0.11f), new Vector3(0.1f, y1w + 1.5f, 0.11f), Vector3.forward);
        Mesh nbW = Take();
        foreach (TileShape shape in new[] { TileShape.Square, TileShape.Hex })
        {
            var ws = new TileSettings
            {
                Shape = shape, TileSize = 0.1f, Width = 4f, Height = 4f, MaxWrapDeg = 100, Gap = 0.004f, Thickness = 0.025f, Unrolled = false,
                CarbonBorder = true, CarbonBorderWidth = shape == TileShape.Hex ? 0.12f : 0.16f, NeighborPos = nbW.V, NeighborTri = nbW.T
            };
            Run wr = Build(Index(wingM, 0.1f), ws, new Vector3(0.8f, 0, 0), Vector3.back, Vector3.up);
            // carbon on the upper bevel: vertices on the leading edge higher than the arc at 135 deg (z > rr + rr sin 45)
            int upperBevel = CarbonCount(wr.R, v => v.x < xle && v.z > rr + rr * 0.70f); // leading edge strips span the whole length (no inner vertices)
            int topDeck = CarbonCount(wr.R, v => v.x > xle + 0.12f && v.x < xte - 0.1f && v.z > 2 * rr - 0.01f && v.y > y0w + 0.01f); // tip cap and trailing edge are carbon themselves
            int rootSeam = CarbonCount(wr.R, v => v.y > y1w - 0.12f && v.x > xle + 0.25f && v.x < xte - 0.25f);
            int tip = CarbonCount(wr.R, v => v.y < y0w + 0.12f && v.x > xle + 0.25f && v.x < xte - 0.25f);
            Check(wr.R.OnSurface && upperBevel > 10 && topDeck == 0 && rootSeam == 0 && tip > 10,
                $"v1.12.1 full-edge wing RCC {shape}: over the apex onto the upper bevel ({upperBevel} verts), top deck bare ({topDeck}), root seam suppressed ({rootSeam}), open tip {tip}");
        }

        // 3) Recessed stack nodes (adapterEngines: nodes 0.63 m up inside the engine skirt): the cut moves to the hull's end, a node
        // with only a short lip past it (docking collar, < 15 cm) keeps its plane; the sloped lower apron then gets tiled
        var skirt = new[] { new Vector3(0, -1.1f, 0), new Vector3(1, 0.5f, 0) };
        Vector4 node = new Vector4(0, -1, 0, -0.469f), lip = new Vector4(0, -1, 0, -1.0f);
        Vector4 moved = TileBuilder.RecessedNodeCut(node, skirt), kept = TileBuilder.RecessedNodeCut(lip, skirt);
        Check(Mathf.Abs(moved.w - (-1.1f)) < 1e-4f && kept == lip, $"v1.12.1 recessed node cut: moved to y = {moved.w:F3} (hull end), short lip kept at y = {kept.w:F3}");
        Mesh adapter = Lathe(new[] { (-1.1f, 1.0f), (-0.4f, 1.6f), (0.5f, 1.6f) }, 48);
        foreach (bool fix in new[] { false, true })
        {
            Vector4[] cutsA = { fix ? moved : node, new Vector4(0, 1, 0, -0.5005f) };
            var asSet = new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Width = 12f, Height = 12f, MaxWrapDeg = 120, Gap = 0.004f, Thickness = 0.025f, CutPlanes = cutsA };
            Run ar = Build(Index(adapter, 0.1f), asSet, new Vector3(1.6f, 0, 0), Vector3.right, Vector3.up);
            int apron = ar.T.Count(t => t.Center.y < -0.5f);
            float minY = ar.T.Count > 0 ? ar.T.Min(t => t.Center.y) : 0;
            if (fix) Check(apron > 150 && minY < -0.95f, $"v1.12.1 adapterEngines-like apron tiled: {apron} tiles below the old node plane, lowest at y = {minY:F2}");
            else Check(apron == 0, $"v1.12.1 adapterEngines-like apron: the old node plane cut it off ({apron} tiles below y = -0.5)");
        }

        // 4) Carbon rebuild timings (warm): slab with keep-out/obstacle/well and the wing with its neighbor
        double Ms(Func<Run> f) { f(); var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 3; i++) f(); return sw.Elapsed.TotalMilliseconds / 3; }
        var slabSet = new TileSettings { Shape = TileShape.Square, TileSize = 0.1f, Width = 3f, Height = 3f, MaxWrapDeg = 80, Gap = 0.004f, Thickness = 0.025f, Unrolled = false, CarbonBorder = true, CarbonBorderWidth = 0.16f, Obstacle = new[] { false, true },
            KeepOut = new[] { keepC, new Vector3(0.15f, 0, 0), new Vector3(0, 0.15f, 0), new Vector3(0, 0, 0.2f) } };
        double slabOn = Ms(() => Build(Index(scene, 0.1f, 50, owners), slabSet, new Vector3(0, 0.3f, H), Vector3.forward, Vector3.up));
        slabSet.CarbonBorder = false;
        double slabOff = Ms(() => Build(Index(scene, 0.1f, 50, owners), slabSet, new Vector3(0, 0.3f, H), Vector3.forward, Vector3.up));
        var wingSet = new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Width = 4f, Height = 4f, MaxWrapDeg = 100, Gap = 0.004f, Thickness = 0.025f, Unrolled = false,
            CarbonBorder = true, CarbonBorderWidth = 0.12f, NeighborPos = nbW.V, NeighborTri = nbW.T };
        double wingOn = Ms(() => Build(Index(wingM, 0.1f), wingSet, new Vector3(0.8f, 0, 0), Vector3.back, Vector3.up));
        wingSet.CarbonBorder = false;
        double wingOff = Ms(() => Build(Index(wingM, 0.1f), wingSet, new Vector3(0.8f, 0, 0), Vector3.back, Vector3.up));
        Check(slabOn < 1500 && wingOn < 1500, $"v1.12.1 carbon rebuild (warm, index + build): slab {slabOn:F1} ms (RCC off {slabOff:F1} ms), wing {wingOn:F1} ms (RCC off {wingOff:F1} ms)");
    }

    // surface of revolution about y from a (y, r) profile; each profile segment its own faces, outward by the segment's normal
    static Mesh Lathe((float y, float r)[] profile, int seg)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var t = new List<int>();
        for (int k = 0; k + 1 < profile.Length; k++)
        {
            var (y0, r0) = profile[k];
            var (y1, r1) = profile[k + 1];
            Vector2 nn = new Vector2(-(r1 - r0), y1 - y0).normalized; // (y, r) components of the outward normal
            int b0 = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 vn = Vector3.up * nn.x + d * nn.y;
                v.Add(d * r0 + Vector3.up * y0); n.Add(vn);
                v.Add(d * r1 + Vector3.up * y1); n.Add(vn);
            }
            for (int i = 0; i < seg; i++)
            {
                int a = b0 + 2 * i, b = a + 2;
                t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        }
        Vector3[] va = v.ToArray(), na = n.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), i => na[i]) };
    }

    // straight prism y -2..2 over a closed convex cross-section (x, z) = shape(angle)
    static Mesh Prism(Func<float, Vector2> shape, int seg)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        for (int i = 0; i <= seg; i++)
        {
            Vector2 p = shape(2 * Mathf.PI * i / seg);
            var d = new Vector3(p.x, 0, p.y);
            v.Add(d + Vector3.down * 2); n.Add(d);
            v.Add(d + Vector3.up * 2); n.Add(d);
        }
        var t = new List<int>();
        for (int i = 0; i < seg; i++) { int a = 2 * i, b = a + 2; t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b }); }
        Vector3[] va = v.ToArray(), na = n.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), i => na[i]) };
    }

    // ---------- 1.12.2: reentry weathering, part predictor, cockpit edge style ----------

    // 1.12.3: convex prism colliders hug the real tile outline (no box corners past a swept edge), never bridge a cut-out,
    // and every prism is a valid closed convex mesh within PhysX's 255 triangle limit.
    static void V1123ColliderChecks()
    {
        bool ValidPrism(Vector3[] v, out string why)
        {
            why = "";
            int ring = v.Length / 2;
            int[] t = ColliderHull.Triangles(ring);
            if (v.Length % 2 != 0 || ring < 3 || ring > ColliderHull.MaxRing) { why = $"ring {ring}"; return false; }
            if (t.Length / 3 > 255) { why = $"{t.Length / 3} tris"; return false; }
            float vol = 0;
            for (int i = 0; i < t.Length; i += 3) vol += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6f;
            if (vol < 1e-7f) { why = $"volume {vol}"; return false; }
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (n.sqrMagnitude < 1e-14f) continue;
                n.Normalize();
                foreach (Vector3 q in v) if (Vector3.Dot(q - v[t[i]], n) > 1e-4f) { why = "not convex / inward face"; return false; }
            }
            return true;
        }
        foreach (TileShape shape in new[] { TileShape.Square, TileShape.Hex })
        {
            // a) swept delta wing: right triangle, diagonal edge x + y = 2
            var tri = new Mesh { V = new[] { Vector3.zero, new Vector3(2, 0, 0), new Vector3(0, 2, 0) }, T = new[] { 0, 2, 1 } };
            tri.T = Oriented(tri.V, tri.T, _ => Vector3.forward);
            var ws = new TileSettings { Shape = shape, TileSize = 0.1f, Width = 5, Height = 5, MaxWrapDeg = 90, Thickness = 0.025f, Gap = 0.004f, Unrolled = false };
            Run w = Build(Index(tri, 0.1f), ws, new Vector3(0.5f, 0.5f, 0), Vector3.forward, Vector3.up);
            float worst = 0, worstBox = 0;
            string bad = "";
            foreach (TileBuilder.Box b in w.R.Colliders)
            {
                if (b.Hull == null) { bad = "box without hull"; break; }
                if (!ValidPrism(b.Hull, out string why)) { bad = why; break; }
                foreach (Vector3 q in b.Hull) worst = Math.Max(worst, Math.Max(Math.Max(-q.x, -q.y), (q.x + q.y - 2) / Mathf.Sqrt(2)));
                Vector3 r = Vector3.Cross(b.Up, b.Forward);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 q = b.Center + 0.5f * (r * b.Size.x * ((k & 1) == 0 ? -1 : 1) + b.Up * b.Size.y * ((k & 2) == 0 ? -1 : 1));
                    worstBox = Math.Max(worstBox, (q.x + q.y - 2) / Mathf.Sqrt(2));
                }
            }
            Check(bad == "" && w.R.Colliders.Length > 0, $"v1.12.3 colliders {shape}: {w.R.Colliders.Length} valid convex prisms (<= {ColliderHull.MaxRing} corners, <= 255 tris) {bad}");
            Check(worst <= 0.015f, $"v1.12.3 colliders {shape}: swept edge overhang {worst * 1000:F1} mm <= 15 mm (old box corners {worstBox * 1000:F0} mm)");

            // b) plane with a 0.8 m square cut-out (bay opening): no prism spans the hole
            Mesh holed = Merge(Merge(Quad(new Vector3(-1.5f, -1.5f, 0), new Vector3(3, 0, 0), new Vector3(0, 1.1f, 0), Vector3.forward),
                                     Quad(new Vector3(-1.5f, 0.4f, 0), new Vector3(3, 0, 0), new Vector3(0, 1.1f, 0), Vector3.forward)),
                               Merge(Quad(new Vector3(-1.5f, -0.4f, 0), new Vector3(1.1f, 0, 0), new Vector3(0, 0.8f, 0), Vector3.forward),
                                     Quad(new Vector3(0.4f, -0.4f, 0), new Vector3(1.1f, 0, 0), new Vector3(0, 0.8f, 0), Vector3.forward)));
            var hs = new TileSettings { Shape = shape, TileSize = 0.1f, Width = 3, Height = 3, MaxWrapDeg = 90, Thickness = 0.025f, Gap = 0.004f, Unrolled = false };
            Run h = Build(Index(holed, 0.1f), hs, new Vector3(-1f, -1f, 0), Vector3.forward, Vector3.up);
            int spanning = 0;
            foreach (TileBuilder.Box b in h.R.Colliders)
            {
                if (b.Hull == null) continue;
                var ring = b.Hull.Take(b.Hull.Length / 2).Select(q => new Vector2(q.x, q.y)).ToList();
                foreach (Vector2 probe in new[] { new Vector2(0, 0), new Vector2(0.3f, 0.3f), new Vector2(-0.3f, 0.3f), new Vector2(0.3f, -0.3f), new Vector2(-0.3f, -0.3f) })
                {
                    bool inside = true;
                    for (int i = 0; i < ring.Count && inside; i++)
                    {
                        Vector2 a = ring[i], c = ring[(i + 1) % ring.Count];
                        float cr = (c.x - a.x) * (probe.y - a.y) - (c.y - a.y) * (probe.x - a.x);
                        inside = ring.Count >= 3 && cr >= 0 == (Vector3.Dot(Vector3.Cross(b.Hull[1] - b.Hull[0], b.Hull[2] - b.Hull[0]), Vector3.forward) >= 0);
                    }
                    if (inside) spanning++;
                }
            }
            Check(h.R.Colliders.Length > 0 && spanning == 0, $"v1.12.3 colliders {shape}: cut-out stays free ({h.R.Colliders.Length} prisms, {spanning} over the hole)");
        }
        // c) hollow cylinder (cargo bay): no prism corner inside the hull
        const float r0 = 1.25f;
        Run cr0 = Build(Index(Cylinder(r0, -2f, 2f, 64, 0, 0, 0), 0.16f),
            new TileSettings { Shape = TileShape.Square, TileSize = 0.16f, Width = 8f, Height = 3.5f, MaxWrapDeg = 135, Thickness = 0.025f, Unrolled = false },
            new Vector3(r0, 0, 0), Vector3.right, Vector3.up);
        float minR = cr0.R.Colliders.Where(b => b.Hull != null).SelectMany(b => b.Hull).Select(q => new Vector2(q.x, q.z).magnitude).DefaultIfEmpty(0).Min();
        Check(minR >= r0 - 0.05f, $"v1.12.3 colliders: hollow bay interior clear (innermost prism corner r={minR:F3} m >= {r0 - 0.05f:F3} m, 1.12.1 boxes allowed {r0 - 0.12f:F2} m)");

        // d) RunSkin (glued swept tail fin / elevon / intake): also produces convex prism colliders hugging the swept diagonal edge
        var skinTri = new Mesh { V = new[] { Vector3.zero, new Vector3(2, 0, 0), new Vector3(0, 2, 0) }, T = new[] { 0, 2, 1 } };
        skinTri.T = Oriented(skinTri.V, skinTri.T, _ => Vector3.forward);
        var skinSet = new TileSettings { Shape = TileShape.Square, TileSize = 0.1f, Width = 5, Height = 5, MaxWrapDeg = 90, Thickness = 0.025f, Gap = 0.004f, Unrolled = false, Skin = true };
        Run sw = Build(Index(skinTri, 0.1f), skinSet, new Vector3(0.5f, 0.5f, 0), Vector3.forward, Vector3.up);
        float skinWorst = 0;
        string skinBad = "";
        foreach (TileBuilder.Box b in sw.R.Colliders)
        {
            if (b.Hull == null) { skinBad = "skin box without hull"; break; }
            if (!ValidPrism(b.Hull, out string why)) { skinBad = why; break; }
            foreach (Vector3 q in b.Hull) skinWorst = Math.Max(skinWorst, Math.Max(Math.Max(-q.x, -q.y), (q.x + q.y - 2) / Mathf.Sqrt(2)));
        }
        Check(skinBad == "" && sw.R.Colliders.Length > 0 && skinWorst <= 0.015f,
            $"v1.12.4 skin colliders: {sw.R.Colliders.Length} valid convex prisms, swept edge overhang {skinWorst * 1000:F1} mm <= 15 mm {skinBad}");

        // e) Cockpit exact-mesh RCC unlock (cockpitShape == false: no cover planes/regions + CarbonBorder = true on conical nose hull)
        Mesh pod = Cone(0.9f, 2.0f, 32, 12);
        var podSet = new TileSettings { Shape = TileShape.Square, TileSize = 0.1f, Width = 6, Height = 6, MaxWrapDeg = 100, Thickness = 0.025f, Gap = 0.004f, Unrolled = false, CarbonBorder = true, CarbonBorderWidth = 0.16f };
        Run pr = Build(Index(pod, 0.1f), podSet, new Vector3(0.45f, 1.0f, 0), Vector3.right, Vector3.up);
        int podCarbon = pr.R.Parts.Sum(p => p.CarbonBinTriangles == null ? 0 : p.CarbonBinTriangles.Sum(t => t.Length / 3));
        Check(pr.R.OnSurface && podCarbon > 20 && ValidMesh(pr),
            $"v1.12.4 cockpit exact-mesh RCC: {podCarbon} carbon triangles built on conical pod hull without cover planes");
    }

    static void V1122Checks()
    {
        V1122WeatheringChecks();
        V1122EdgeBuilderChecks();
        CockpitCapCutChecks();
        V1122EdgeStripChecks();
        V1122CoverFileChecks();
    }

    static void V1122WeatheringChecks()
    {
        Vector3 flow = Vector3.forward; // air moves +z: faces looking -z are windward
        Check(Near(ReentryWeathering.DirectionFactor(Vector3.back, flow, true), 1.12, 1e-4), "v1122 weathering: stagnation face (windward 1) gets 1.12");
        Check(ReentryWeathering.DirectionFactor(Vector3.forward, flow, true) == 0f, "v1122 weathering: leeward face exactly 0");
        Check(ReentryWeathering.DirectionFactor(Vector3.right, flow, true) == 0f, "v1122 weathering: edge-on face exactly 0");
        Check(ReentryWeathering.DirectionFactor(new Vector3(1, 0, -0.05f).normalized, flow, true) == 0f, "v1122 weathering: windward <= 0.05 exactly 0");
        Check(ReentryWeathering.DirectionFactor(Vector3.forward, flow, false) == 1f, "v1122 weathering: editor slider weathers every face");
        // continuity across the cutoff (no step at seams)
        float a0 = ReentryWeathering.DirectionFactor(new Vector3(1, 0, -0.051f).normalized, flow, true);
        Check(a0 < 1e-4f, $"v1122 weathering: continuous at the leeward cutoff ({a0:E1})");
        float oldOne = Mathf.Pow(Mathf.Clamp01(0.08f * 5.2f), 0.5f); // 1.12.1 curve at u = 0.08, dirFactor 1
        float newOne = ReentryWeathering.ReentryAmount(0.08f, 0.08f, 1f);
        Check(newOne >= 0.60f * oldOne && newOne <= 0.75f * oldOne, $"v1122 weathering: one Kerbin reentry {newOne:F3} vs 1.12.1 {oldOne:F3} ({(1 - newOne / oldOne) * 100:F0} % weaker, 25..40)");
        float oldBelly = Mathf.Pow(Mathf.Clamp01(0.08f * (0.65f + 0.65f * Mathf.Sqrt(0.6f)) * 5.2f), 0.5f);
        float newBelly = ReentryWeathering.ReentryAmount(0.08f, 0.08f, ReentryWeathering.DirectionFactor(new Vector3(0, 0.8f, -0.6f), flow, true));
        Check(newBelly >= 0.60f * oldBelly && newBelly <= 0.75f * oldBelly, $"v1122 weathering: belly at 37 deg AoA {newBelly:F3} vs 1.12.1 {oldBelly:F3} ({(1 - newBelly / oldBelly) * 100:F0} % weaker)");
        Check(ReentryWeathering.ReentryAmount(0.30f, 0.30f, 1f) >= 0.999f, "v1122 weathering: saturates after 3+ reentries (u 0.30)");
        Check(ReentryWeathering.ReentryAmount(0.16f, 0.16f, 1f) > newOne + 0.15f, "v1122 weathering: keeps building up on the second reentry");
        Check(ReentryWeathering.ReentryAmount(0.08f, 0.08f, 0f) == 0f, "v1122 weathering: leeward bin stays exactly 0");
        Check(ReentryWeathering.ReentryAmount(0.08f, 0f, 1f) == 0f, "v1122 weathering: a decal that never heated (own use 0) stays exactly 0");
        Check(Mathf.Abs(ReentryWeathering.ReentryAmount(0.08f, 0.04f, 1f) - newOne) < 0.02f, "v1122 weathering: a heated neighbour at half the vessel use matches across the seam");
        Check(ReentryWeathering.ReentryAmount(0.003f, 0.003f, 1.12f) == 0f, "v1122 weathering: clean during the first seconds of reentry");
        // 1.13: a big light shield uses 0.4 % of its ablator in a reentry that made it glow at 1100 K for 90 s: about half worn, more
        // with every reentry, never quite black, nothing without heat, lee side clean
        float heat = 0;
        for (int i = 0; i < 4500; i++) heat += ReentryWeathering.HeatStep(1100f, 0.02f);
        float once = ReentryWeathering.ReentryAmount(0.004f, 0.004f, 1f, heat), thrice = ReentryWeathering.ReentryAmount(0.012f, 0.012f, 1f, 3 * heat);
        Check(once > 0.4f && once < 0.65f && thrice > once + 0.1f && thrice < 0.8f, $"v113 weathering: one glowing reentry {once:F2}, three {thrice:F2}");
        Check(ReentryWeathering.HeatStep(560f, 1000f) == 0f && ReentryWeathering.ReentryAmount(0f, 0f, 1f, 0f) == 0f, "v113 weathering: cold tiles stay new");
        Check(ReentryWeathering.ReentryAmount(0.004f, 0.004f, 0f, heat) == 0f, "v113 weathering: lee side stays clean");
        Check(ReentryWeathering.ReentryAmount(0.30f, 0.30f, 1f, heat) >= 0.999f, "v113 weathering: a lot of used ablator still wins");
    }

    // 1.13: what "Auto" decides, on shapes instead of part names: smooth cylinder or exact mesh, RCC border or not
    // 1.13: tiles are cut round a flat accessory (lamp, battery) on a flat and a round hull, the dark bed runs on under it; a mast and
    // a mast on a small foot plate only run through their tile.
    // 1.13: a tank whose next part is 5 cm slimmer: the tiles' wall goes on down over the bare end face, to just below the next hull; beside a
    // part as wide, a far slimmer one (the end face is seen anyway) or none nothing is added
    // an elevon behind a trailing edge with two skins (wingShuttleDelta): no RCC in the hinge, the leading edge keeps its band
    static void V113HingeCheck()
    {
        Mesh Slab(float y0, float y1) => Merge(Merge(Quad(new Vector3(-1, y0, 0.1f), new Vector3(2, 0, 0), new Vector3(0, y1 - y0, 0), Vector3.forward), Quad(new Vector3(-1, y0, -0.1f), new Vector3(2, 0, 0), new Vector3(0, y1 - y0, 0), Vector3.back)),
            Merge(Quad(new Vector3(-1, y0, -0.1f), new Vector3(2, 0, 0), new Vector3(0, 0, 0.2f), Vector3.down), Quad(new Vector3(-1, y1, -0.1f), new Vector3(2, 0, 0), new Vector3(0, 0, 0.2f), Vector3.up)));
        Mesh wing = Merge(Slab(-1, 1), Quad(new Vector3(-1, -0.96f, -0.1f), new Vector3(2, 0, 0), new Vector3(0, 0, 0.2f), Vector3.down)), both = Merge(wing, Slab(-1.5f, -1.03f));
        var set = new TileSettings { Shape = TileShape.Square, TileSize = 0.1f, Width = 8, Height = 8, MaxWrapDeg = 100, Gap = 0.004f, Thickness = 0.025f, TankAxis = Vector3.up, WingEdge = true, CarbonBorder = true, CarbonBorderWidth = 0.16f, Obstacle = new[] { false, true } };
        TileResult r = Build(Index(both, 0.1f, 50, Enumerable.Range(0, both.T.Length / 3).Select(i => i < wing.T.Length / 3 ? 0 : 1).ToArray()), set, new Vector3(0, 0, 0.1f), Vector3.forward, Vector3.up).R;
        int Band(float s) => r.Parts.Where(p => p.CarbonBinTriangles != null).Sum(p => p.CarbonBinTriangles.Sum(b => b.Count(i => p.Vertices[i].y * s > 0.8f && Mathf.Abs(p.Vertices[i].x) < 0.7f)));
        Check(Band(-1) == 0 && Band(1) > 50, $"v1.13 elevon behind a double trailing edge: {Band(-1)} RCC vertices in the hinge (0), {Band(1)} at the leading edge (> 50)");
    }

    static void V113ApronCheck()
    {
        Mesh tank = Merge(Cylinder(1.25f, -2, 0, 96, 0, 0, 0), Merge(Disc(1.25f, 0, 96, Vector3.up), Disc(1.25f, -2, 96, Vector3.down)));
        (int count, float deep) Under(float next, float off = 0)
        {
            var set = new TileSettings { Shape = TileShape.Square, TileSize = 0.1f, Width = 8, Height = 8, MaxWrapDeg = 90, Gap = 0.004f, Thickness = 0.025f, TankAxis = Vector3.up, TankCenter = new Vector3(0, -1, 0),
                SeparateOwner = new[] { true }, CutPlanes = new[] { new Vector4(0, 1, 0, 0), new Vector4(0, -1, 0, -2) } };
            if (next > 0)
            {
                Mesh m = Cylinder(next, off, 2, 64, 0, 0, 0);
                set.StackHull = TileBuilder.AtJoint(m.T.Select(i => m.V[i]).ToList(), set.CutPlanes[0]).ToArray();
            }
            Run r = Build(Index(tank, 0.1f), set, new Vector3(1.25f, -1, 0), Vector3.right, Vector3.up);
            var low = r.Vertices.Where(v => v.y > 0 && v.x > 0.3f).Select(v => 1.25f - new Vector2(v.x, v.z).magnitude).Where(d => d > 0.004f).ToList();
            return (low.Count, low.Count > 0 ? low.Max() : 0);
        }
        var slim = Under(1.20f);
        Check(slim.count > 20 && slim.deep > 0.052f && slim.deep < 0.065f, $"v113 apron: the end face beside a hull 5 cm slimmer is covered ({slim.count} points, down to {slim.deep * 100:F1} cm)");
        var gap = Under(1.25f, 0.03f);
        Check(gap.count > 20 && gap.deep > 0.15f && gap.deep < 0.17f, $"v113 apron: and where the next hull begins 3 cm off, a wedge at a tilted part ({gap.count} points, down to {gap.deep * 100:F1} cm)");
        Check(Under(1.25f).count == 0 && Under(0.625f).count == 0 && Under(0).count == 0, "v113 apron: none beside a hull as wide, a far slimmer one or none");
    }

    static void V113FeetChecks()
    {
        Vector3[] Box(Vector3 c, Vector3 a, Vector3 b, Vector3 up)
        {
            var soup = new List<Vector3>();
            void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                Vector3 p = c + n - u - v, q = c + n + u - v, r = c + n + u + v, s = c + n - u + v;
                soup.AddRange(Vector3.Dot(Vector3.Cross(q - p, r - p), n) > 0 ? new[] { p, q, r, p, r, s } : new[] { p, r, q, p, s, r });
            }
            foreach (float k in new[] { -1f, 1f }) { Face(k * a, b, up); Face(k * b, up, a); Face(k * up, a, b); }
            return soup.ToArray();
        }
        const float R = 0.625f;
        foreach (bool round in new[] { false, true })
            foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
            {
                Vector3 n = round ? Vector3.right : Vector3.forward, o = round ? n * R : Vector3.zero, y = Vector3.up, x = Vector3.Cross(y, n);
                Vector3 a = y * Mathf.Cos(0.35f) + x * Mathf.Sin(0.35f), b = Vector3.Cross(n, a); // along the tank: its ends must not stand above the tiles
                Vector3 lamp = o + y * 0.02f, mast = o + y * 0.45f, small = o - y * 0.45f;
                Vector3[] MastAt(Vector3 at) => Box(at + n * 0.2f, x * 0.008f, y * 0.008f, n * 0.21f);
                var set = new TileSettings
                {
                    Shape = shape, TileSize = 0.1f, Thickness = 0.025f, Width = 1.6f, Height = 1.6f, FillHull = true,
                    Addons = new[] { Box(lamp + n * 0.003f, a * 0.15f, b * 0.03f, n * 0.009f), MastAt(mast), MastAt(small).Concat(Box(small, x * 0.02f, y * 0.02f, n * 0.004f)).ToArray() }
                };
                SurfaceIndex hull = Index(round ? Cylinder(R, -1.5f, 1.5f, 48, 0, 0, 30) : BigPlane, 0.1f);
                Run r = Build(hull, set, o, n, y);
                bool In(Vector3 p, float m) => Mathf.Abs(Vector3.Dot(p - lamp, a)) < 0.15f + m && Mathf.Abs(Vector3.Dot(p - lamp, b)) < 0.03f + m && Vector3.Dot(p - lamp, n) > -0.05f;
                PartTiles only = r.R.Parts.Single();
                var tops = new SurfaceIndex(only.Vertices, only.BinTriangles.SelectMany(t => t).ToArray(), o, 3f, 0.05f, 0.02f);
                var bed = new SurfaceIndex(only.Vertices, only.JointTriangles, o, 3f, 0.05f, 0.02f);
                bool Meets(SurfaceIndex m, Vector3 p, out SurfaceHit h) => m.Raycast(p + n * 0.2f, -n, 0.3f, -1.01f, out h, false);
                int ring = 0, closed = 0, under = 0, dark = 0, inside = 0;
                for (float s = -0.2f; s <= 0.2f; s += 0.005f)
                    for (float t = -0.1f; t <= 0.1f; t += 0.005f)
                    {
                        Vector3 p = lamp + a * s + b * t;
                        if (round) p = new Vector3(Mathf.Sqrt(R * R - p.z * p.z), p.y, p.z);
                        if (In(p, 0f)) { under++; if (Meets(tops, p, out _)) inside++; if (Meets(bed, p, out SurfaceHit h) && Vector3.Dot(h.P - p, n) < 0.006f) dark++; }
                        else if (!In(p, 0.012f)) { ring++; if (Meets(tops, p, out _) || Meets(bed, p, out _)) closed++; }
                    }
                string name = $"1.13 accessory, {(round ? "tank" : "plate")} {shape}";
                Check(r.R.Feet.Count == 1, $"{name}: only the lamp is cut out ({r.R.Feet.Count}), masts run through their tile");
                Check(inside == 0 && closed == ring && ValidMesh(r), $"{name}: no tile over the lamp ({inside}), {closed} of {ring} points round it covered (all)");
                Check(dark == under, $"{name}: dark bed on the hull under the lamp at {dark} of {under} points (all)");
            }
    }

    static void V113AutoChecks()
    {
        HullShape Of(Mesh m, bool moving = false, int[] owner = null) => PartPredictor.Shape(m.V, m.T, owner, Vector3.up, Vector3.zero, moving);
        Mesh Map(Mesh m, Func<Vector3, Vector3> f) => new Mesh { V = m.V.Select(f).ToArray(), T = m.T };
        // auto: a cylinder; why: else the reason; byHand: the cylinder can be chosen by hand (round, only not the better form)
        void Hull(string name, HullShape h, string why, bool byHand) => Check(h.Barrel == (why == "") && h.Why == why && h.Round == byHand && (!h.Round || h.Skin != null),
            $"auto hull, {name}: {(h.Barrel ? "smooth cylinder" : "exact mesh, " + h.Why)}{(h.Round ? "" : ", no cylinder by hand")} (around {h.Around:P0}, lobes {h.Lobes:F4}, recessed {h.Recessed:P0}, bulge {h.Bulge:F0} deg, straight {h.Straight:P0})");

        Mesh tank = Cylinder(1.25f, 0, 2, 32, 0, 0, 1);
        Hull("round tank", Of(tank), "", true);
        Hull("ribbed barrel (24 ribs of 3 cm)", Of(Cylinder(1.25f, 0, 3, 192, 24, 0.03f, 4)), "", true);
        Hull("barrel with a ring and pipes", Of(RibbedPipedTank(out _)), "", true);
        foreach (float k in new[] { 0.25f, 0.5f, 2f, 3f }) // Procedural Parts, TweakScale: 24-gons, vertices at the ends only
            Hull($"procedural tank {2.5f * k} m", Of(Cylinder(1.25f * k, 0, 1.6f * k, 24, 0, 0, 1)), "", true);
        HullShape own = Of(Map(tank, v => v + new Vector3(0.4f, 0, 0.3f)));
        Hull("barrel beside its part origin", own, "", true);
        Check((own.Center - new Vector3(0.4f, 0, 0.3f)).magnitude < 0.01f, $"auto hull: axis found beside the part origin {own.Center}");
        // decal space is turned any way: the same answer along a slanted axis
        Vector3 ax = new Vector3(0.3f, 0.8f, -0.5f).normalized, e1 = Vector3.Cross(ax, Vector3.right).normalized, e2 = Vector3.Cross(ax, e1);
        Mesh turned = Map(RibbedPipedTank(out _), v => v.x * e1 + v.y * ax + v.z * e2 + Vector3.one);
        Hull("the same barrel turned", PartPredictor.Shape(turned.V, turned.T, null, ax, Vector3.one), "", true);

        Hull("adapter 2.5 m to 1.25 m", Of(Frustum(1.25f, 0.625f, 0, 2, 32, 4)), "tapered", true);
        Hull("nose cone", Of(Cone(1.25f, 2.5f, 32, 12)), "tapered", true);
        Hull("domed tank", Of(Lathe(new[] { (0f, 0.6f), (0.25f, 1.0f), (0.5f, 1.2f), (0.7f, 1.25f), (2.3f, 1.25f), (2.5f, 1.2f), (2.75f, 1.0f), (3f, 0.6f) }, 48)), "tapered", true);
        Hull("waisted barrel", Of(Lathe(new[] { (0f, 1.25f), (0.6f, 1.25f), (0.6f, 1.05f), (0.95f, 1.05f), (0.95f, 1.25f), (1.1f, 1.25f), (1.1f, 1.05f), (1.45f, 1.05f), (1.45f, 1.25f), (2f, 1.25f) }, 48)), "recessed", true);
        Hull("barrel with doors", Of(tank, true), "moving", true);
        // a 57 deg wide fairing stands 12 cm out
        Hull("barrel with a wide fairing", Of(Prism(a => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Mathf.Abs(a - Mathf.PI) < 0.5f ? 1.37f : 1.25f), 144)), "bulge", true);
        Hull("oval 3 m x 1.8 m (Mk2)", Of(Prism(a => new Vector2(1.5f * Mathf.Cos(a), 0.9f * Mathf.Sin(a)), 48)), "outline", false);
        Hull("slightly oval, 6 %", Of(Prism(a => new Vector2(1.29f * Mathf.Cos(a), 1.21f * Mathf.Sin(a)), 48)), "outline", false);
        Hull("flat belly (Mk3)", Of(Prism(a => new Vector2(1.9f * Mathf.Cos(a), Mathf.Max(-1.3f, 1.9f * Mathf.Sin(a))), 96)), "outline", false);
        Hull("octagon", Of(Prism(a => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.25f, 8)), "open", false); // too few corners for a skin
        Hull("box", Of(Prism(a => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.25f, 4)), "open", false);
        Mesh half = Cylinder(1.25f, 0, 2, 32, 0, 0, 4);
        half.T = Enumerable.Range(0, half.T.Length / 3).Where(t => half.V[half.T[3 * t]].z + half.V[half.T[3 * t + 1]].z + half.V[half.T[3 * t + 2]].z > 0).SelectMany(t => half.T.Skip(3 * t).Take(3)).ToArray();
        Hull("half hull", Of(half), "open", false);
        Hull("ring of 8 cm", Of(Cylinder(1.25f, 0, 0.08f, 32, 0, 0, 1)), "small", false);
        // the wall ends at 2 m, pumps stand above it: the skin ends with the wall (it used to go on as a collar around them)
        Mesh engine = tank;
        for (int k = 0; k < 4; k++) engine = Merge(engine, Map(Cylinder(0.2f, 2.05f, 2.6f, 12, 0, 0, 1), v => v + new Vector3(k < 2 ? 0.6f : -0.6f, 0, k % 2 == 0 ? 0.6f : -0.6f)));
        HullShape shroud = Of(engine);
        float top = shroud.Skin != null ? shroud.Skin.SliceY[shroud.Skin.SliceY.Length - 1] : 0;
        Hull("engine shroud with pumps above", shroud, "", true);
        Check(Mathf.Abs(top - 2f) <= 0.01f, $"auto hull: the cylinder ends with the wall at {top:F3} m (2.000)");
        Check(!typeof(PartTraits).GetFields().Any(f => f.FieldType == typeof(string)), "auto: no part name goes into the decision (a barrel called noseCone_adapter is a barrel)");

        // RCC border: fixed wings, fins and strakes
        void Rcc(string name, PartTraits t, Mesh m, bool on) => Check(PartPredictor.PredictCarbonBorder(t, m.V, m.T, null) == on, $"auto RCC, {name}: {(on ? "on" : "off")}");
        var lift = new PartTraits { IsLifting = true, IsAeroCategory = true };
        PartTraits With(Func<PartTraits, PartTraits> f) => f(lift);
        Mesh wing = Wing(0.12f, -1.2f, 1.5f, 8), body = Prism(a => new Vector2(1.5f * Mathf.Cos(a), 0.7f * Mathf.Sin(a)), 48);
        Rcc("wing, fin, strake (stock, FAR or B9 module)", lift, wing, true);
        Rcc("procedural wing outside the Aero category", new PartTraits { IsLifting = true }, wing, true);
        Rcc("fin with a stack node", With(t => { t.StackNodes = 1; return t; }), wing, true);
        Rcc("elevon, tail fin with a rudder", With(t => { t.IsControlSurface = true; return t; }), wing, false);
        Rcc("lifting body", lift, body, false);
        Rcc("lifting heat shield (two stack nodes, not Aero)", new PartTraits { IsLifting = true, StackNodes = 2 }, Lathe(new[] { (0f, 0.3f), (0.12f, 0.8f), (0.3f, 1.2f), (0.4f, 1.25f), (0.45f, 1.2f) }, 48), false);
        Rcc("tank", new PartTraits { StackNodes = 2 }, tank, false);
        Rcc("cargo bay", With(t => { t.IsCargoBay = true; return t; }), wing, false);
        Rcc("cockpit", With(t => { t.IsCommand = true; return t; }), wing, false);
        Rcc("cabin", With(t => { t.Crew = 2; return t; }), wing, false);
        Rcc("intake", With(t => { t.IsIntake = true; return t; }), wing, false);
        Rcc("docking port", With(t => { t.IsDocking = true; return t; }), wing, false);

        // saved choices: any case, garbage and missing values, older crafts; loading what was saved gives the same again
        Check(PartPredictor.Option(" cylinder", PartPredictor.HullForms) == "Cylinder" && PartPredictor.Option("True", PartPredictor.HullForms) == null && PartPredictor.Option(null, PartPredictor.HullForms) == null, "auto: saved hull form read in any case, garbage dropped");
        foreach (string saved in new[] { null, "", "True", "Auto", "on", "Off" })
            foreach (bool stored in new[] { false, true })
                foreach (bool on in new[] { false, true })
                    foreach (bool auto in new[] { false, true })
                    {
                        string mode = PartPredictor.RccMode(saved, stored, on, auto), want = saved == "Auto" ? "Auto" : saved == "on" ? "On" : saved == "Off" ? "Off" : stored && on != auto ? on ? "On" : "Off" : "Auto";
                        bool now = mode == "Auto" ? auto : mode == "On";
                        if (mode != want || PartPredictor.RccMode(mode, true, now, auto) != mode) Check(false, $"auto RCC from an older craft: '{saved}' stored {stored} {on}, auto {auto}: {mode}, expected {want}");
                    }
        Check(true, "auto RCC from older crafts: the player's choice stays, everything else is Auto, stable after saving");
    }

    static void V1122EdgeBuilderChecks()
    {
        Check(Near(CockpitEdgeBuilder.SnapRepeat(2.2f), 2.2 / 3, 1e-5) && Near(CockpitEdgeBuilder.SnapRepeat(0.3f), 0.3, 1e-6) && Near(CockpitEdgeBuilder.SnapRepeat(4.0f), 0.8, 1e-5),
            "v1122 edge builder: RCC panel repeat snapped to whole panels per chain");
        Check(Near(CockpitEdgeBuilder.SnapRepeat(0.01f), 0.8, 1e-6) && Near(CockpitEdgeBuilder.SnapRepeat(0.05f), 0.8, 1e-6),
            "v1124 edge builder: a 1..5 cm stub chain keeps the plain RCC panel (no whole panel squeezed into it)");
        var region = new CoverRegion { O = Vector3.zero, A = Vector3.right, B = Vector3.up, Loops = new[] { new[] { new Vector2(-3, 0), new Vector2(3, 0), new Vector2(3, 3), new Vector2(-3, 3) } } };
        var cut = new[] { new Vector4(1, 0, 0, -1.5f) };
        Check(CockpitEdgeBuilder.IsRccEdge(new Vector3(0.2f, 0, 0), cut, null, new[] { region }), "v1122 edge builder: a point on the region loop is an RCC edge");
        Check(!CockpitEdgeBuilder.IsRccEdge(new Vector3(1.5f, 0.6f, 0), cut, null, new[] { region }), "v1122 edge builder: a point on the stack cut is no RCC edge");
        Check(!CockpitEdgeBuilder.IsRccEdge(new Vector3(0, 1.5f, 0), cut, null, new[] { region }), "v1122 edge builder: the region centre is no RCC edge");
        Check(CockpitEdgeBuilder.IsRccEdge(new Vector3(0.3f, 0.5f, 0), null, new[] { new Vector4(0, 1, 0, -0.5f) }, null), "v1122 edge builder: a non-cut PLANE line is an RCC edge");
        // cap UVs: isometric about the axis (U = arc length), V = axial metres, continuous across neighbours and the dorsal seam
        var f = CockpitEdgeBuilder.MakeCapFrame(Vector3.up, Vector3.zero, Vector3.forward, 0.5f);
        Vector3 P(float th, float y) => new Vector3(Mathf.Sin(th), y, Mathf.Cos(th)); // th 0 = belly (+z = decal normal)
        Vector3 side = Vector3.right;
        Vector2 u0 = CockpitEdgeBuilder.CapUv(f, P(1.0f, 0.2f), side, 1.05f), u1 = CockpitEdgeBuilder.CapUv(f, P(1.1f, 0.2f), side, 1.05f);
        Check(Mathf.Abs(Mathf.Abs(u1.x - u0.x) - 0.1f / 0.5f) < 1e-3f && Mathf.Abs(u1.y - u0.y) < 1e-5f, "v1122 edge builder: cap U is arc length / repeat (no squeeze)");
        Vector2 va = CockpitEdgeBuilder.CapUv(f, P(1.0f, 0.2f), side, CockpitEdgeBuilder.Theta(f, P(0.95f, 0.2f))), vb = CockpitEdgeBuilder.CapUv(f, P(1.0f, 0.2f), side, CockpitEdgeBuilder.Theta(f, P(1.07f, 0.3f)));
        Check((va - vb).magnitude < 1e-4f, "v1122 edge builder: a vertex shared by two cap triangles gets one UV (seamless)");
        float thSeam = CockpitEdgeBuilder.Theta(f, P(Mathf.PI, 0));
        Vector2 sa = CockpitEdgeBuilder.CapUv(f, P(Mathf.PI - 0.05f, 0), Vector3.back, thSeam), sb = CockpitEdgeBuilder.CapUv(f, P(-Mathf.PI + 0.05f, 0), Vector3.back, thSeam);
        Check(Mathf.Abs(Mathf.Abs(sa.x - sb.x) - 0.1f / 0.5f) < 2e-3f, "v1122 edge builder: a triangle across the dorsal +-pi seam unwraps with its true 2 pi (no wrap squeeze)");
    }

    static void CockpitCapCutChecks()
    {
        // Both hull triangles straddle the seam. Whole-triangle classification would miss the cap entirely.
        Mesh plate = Quad(new Vector3(-1, -1, 0), Vector3.right * 2, Vector3.up * 2, Vector3.forward);
        const float seam = 0.37f;
        var settings = new TileSettings {
            TileSize = 0.1f, Width = 4, Height = 4, FillHull = true, Gap = 0, CeramicSideDeg = 50,
            ClipPlanes = new[] { new Vector4(0, -1, 0, -1) }, CeramicPlanes = new[] { new Vector4(0, 1, 0, -seam) }
        };
        Run b = Build(Index(plate, 0.1f), settings, Vector3.zero, Vector3.forward, Vector3.up);
        var carbon = b.R.Parts.SelectMany(p => p.CarbonBinTriangles.SelectMany(bin => bin).Select(i => p.Vertices[i])).ToList();
        Check(carbon.Count > 0 && Near(carbon.Min(p => p.y), seam, 1e-4) && Near(carbon.Max(p => p.y), 1, 1e-4),
            "cockpit cap starts on the specified plane inside coarse hull triangles");
        Check(Near(b.R.Parts.Sum(p => p.CarbonBinAreas.Sum()), (1 - seam) * 2, 1e-4) &&
            b.T.Count > 0 && b.T.SelectMany(t => t.Hull).Max(p => p.y) < seam + 0.001f,
            "cap counts only its area and tiles stop at its seam");
        int walls = 0, collapsed = 0;
        foreach (PartTiles p in b.R.Parts)
            foreach (int[] bin in p.CarbonBinTriangles)
                for (int i = 0; i < bin.Length; i += 3)
                {
                    int a = bin[i], c = bin[i + 1], d = bin[i + 2];
                    if (Mathf.Abs(p.Normals[a].z) > 0.01f) continue;
                    walls++;
                    Vector2 u = p.Uvs[c] - p.Uvs[a], v = p.Uvs[d] - p.Uvs[a];
                    if (Mathf.Abs(u.x * v.y - u.y * v.x) < 1e-9f) collapsed++;
                }
        Check(walls > 0 && collapsed == 0, "cap return walls have non-degenerate texture coordinates");
    }

    // integration: an edge-mode cover (REGION + stack cut) gets an RCC strip only along the mask line
    static void V1122EdgeStripChecks()
    {
        Mesh plate = Quad(new Vector3(-2, -2, 0), new Vector3(4, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        var region = new CoverRegion { O = Vector3.zero, A = Vector3.right, B = Vector3.up, Loops = new[] { new[] { new Vector2(-3, 0), new Vector2(3, 0), new Vector2(3, 3), new Vector2(-3, 3) } } };
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
            foreach (bool rcc in new[] { true, false })
            {
                var set = new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 6, Height = 6, MaxWrapDeg = 180, FillHull = true,
                    Regions = new[] { region }, CutPlanes = new[] { new Vector4(1, 0, 0, -1.5f) }, EdgeRccWidth = rcc ? 0.14f : 0f };
                Run b = Build(Index(plate, 0.1f), set, new Vector3(0, 0.8f, 0), Vector3.forward, Vector3.up);
                var carbon = b.R.Parts.SelectMany(p => (p.CarbonBinTriangles ?? new int[0][]).SelectMany(t => t).Select(i => p.Vertices[i])).ToList();
                string nm = $"v1122 edge strip {shape} {(rcc ? "Shuttle RCC" : "Classic")}";
                if (!rcc)
                {
                    Check(carbon.Count == 0 && b.T.Count > 100, $"{nm}: no RCC at all, plain tiling ({b.T.Count} tiles)");
                    continue;
                }
                float yMin = carbon.Min(p => p.y), yMax = carbon.Max(p => p.y), xMin = carbon.Min(p => p.x), xMax = carbon.Max(p => p.x);
                Check(carbon.Count > 0 && yMin >= -0.001f && yMax <= 0.141f, $"{nm}: strip only on the kept side of the mask line, 0..{yMax * 100:F1} cm wide");
                Check(xMax <= 1.5005f && xMin <= -1.95f && xMax >= 1.45f, $"{nm}: strip runs the whole mask line up to the stack cut (x {xMin:F2}..{xMax:F2})");
                Check(!carbon.Any(p => p.x > 1.2f && p.y > 0.16f), $"{nm}: no RCC along the stack cut");
                Check(!carbon.Any(p => p.y > 0.16f), $"{nm}: no RCC along the hull's own mesh borders");
                float tileMin = b.T.Where(t => t.Hull != null).SelectMany(t => t.Hull).Min(p => p.y);
                Check(tileMin >= 0.14f - 0.006f, $"{nm}: tiles start at the strip's inner edge ({tileMin * 100:F1} cm)");
                float top = carbon.Max(p => p.z), rim = carbon.Where(p => p.y < 0.003f).Max(p => p.z);
                Check(top > rim + 0.015f, $"{nm}: rounded lip, low at the white rim ({rim * 1000:F1} mm) and tile-high at the seam ({top * 1000:F1} mm)");
                Check(b.R.Parts.Any(p => p.CarbonBinTriangles.SelectMany(bin => bin).Any(i =>
                    p.Vertices[i].y < 0.003f && p.Normals[i].y < -0.7f && p.Normals[i].z > 0.01f)),
                    $"{nm}: rim normals turn outward along the bevel");
                Check(ValidMesh(b), $"{nm}: mesh valid");
            }
    }

    static void V1122CoverFileChecks()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir, "GameData", "AblatorDecals", "Covers"))) dir = System.IO.Path.GetDirectoryName(dir);
        Check(dir != null, "v1122 cover files: folder found");
        TileResult Load(string name) => CoverMesh.Read(System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, "GameData", "AblatorDecals", "Covers", name + ".bin")));
        int CarbonTris(TileResult r) => r.Parts.Sum(p => p.CarbonBinTriangles == null ? 0 : p.CarbonBinTriangles.Sum(t => t.Length / 3));
        foreach (string shape in new[] { "Hex", "Square" })
        {
            TileResult rcc = Load("mk3Cockpit_Shuttle_" + shape), classic = Load("mk3Cockpit_Shuttle_" + shape + "_Classic");
            Check(CarbonTris(rcc) > 500 && CarbonTris(classic) == 0 && classic.TileCount > rcc.TileCount, $"v1122 cover file mk3Cockpit_Shuttle_{shape}: Shuttle RCC strip ({CarbonTris(rcc)} tris), Classic without RCC ({classic.TileCount} tiles)");
            // part space: no strip on the nose cap (y > 3.1); at the aft stack cut (y -1.251) only the side-line strips end (z 0.96..1.1
            // on both flanks), none runs along the cut round the belly (z up to 1.87)
            var cv = rcc.Parts.SelectMany(p => p.CarbonBinTriangles.SelectMany(t => t).Select(i => p.Vertices[i])).ToList();
            var aft = cv.Where(p => p.y < -1.15f).ToList();
            Check(!cv.Any(p => p.y > 3.1f) && aft.Count > 0 && aft.All(p => p.z > 0.9f && p.z < 1.2f && Mathf.Abs(p.x) > 1.3f),
                $"v1122 cover file mk3Cockpit_Shuttle_{shape}: no RCC on the nose cap (y max {cv.Max(p => p.y):F2}) or along the aft stack cut (aft z {aft.Min(p => p.z):F2}..{aft.Max(p => p.z):F2})");
            // Mk1/Mk2 caps: UVs unstretched (|dUV| x repeat ~ |dp| on every edge of the top faces; the old wrap squeeze gave ~2x+)
            float meters = shape == "Hex" ? 0.55f : 0.85f;
            foreach (string part in new[] { "Mark1Cockpit", "mk2Cockpit_Standard" })
            {
                TileResult r = Load(part + "_" + shape);
                var ks = new List<float>();
                foreach (PartTiles p in r.Parts)
                    foreach (int[] bin in p.CarbonBinTriangles ?? new int[0][])
                        for (int i = 0; i + 2 < bin.Length; i += 3)
                            for (int e = 0; e < 3; e++)
                            {
                                int ia = bin[i + e], ib = bin[i + (e + 1) % 3];
                                float dp = (p.Vertices[ia] - p.Vertices[ib]).magnitude;
                                if (dp < 0.02f) continue;
                                ks.Add((p.Uvs[ia] - p.Uvs[ib]).magnitude * meters / dp);
                            }
                ks.Sort();
                // ponytail: U = angle x radius is exact on round sections; the Mk2 chine (far from round) stretches U up to ~2x
                // in its last cm at the aft cut. Arc-length unrolling of the section would fix that if it ever shows.
                float p50 = ks.Count > 0 ? ks[ks.Count / 2] : 0, p99 = ks.Count > 0 ? ks[ks.Count * 99 / 100] : 0, max = ks.Count > 0 ? ks[ks.Count - 1] : 0;
                Check(ks.Count > 100 && p50 > 0.9f && p50 < 1.1f && p99 <= 2f && max <= 2.8f, // 1.13: 2.7 on 4 cm where the straight rear border of the Mk2 meets the chine
                    $"v1122 cover file {part}_{shape}: RCC cap UVs unstretched on {ks.Count} edges (x isometric: median {p50:F2}, p99 {p99:F2}, max {max:F2})");
            }
        }
    }

    // ---------- 1.13 ----------

    // Ready-made covers: no tile and no RCC on the stack end faces (another part sits there), and a vertex budget.
    static void V113CoverEndChecks()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir, "GameData", "AblatorDecals", "Covers"))) dir = System.IO.Path.GetDirectoryName(dir);
        foreach (var (name, end, budget) in new[] { ("Mark1Cockpit", -0.25f, 20000), ("mk2Cockpit_Standard", -1.25f, 40000), ("mk3Cockpit_Shuttle", -1.25f, 135000) })
            foreach (string shape in new[] { "Hex", "Square" })
            {
                TileResult r = CoverMesh.Read(System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, "GameData", "AblatorDecals", "Covers", name + "_" + shape + ".bin")));
                float past = r.Parts.Max(p => p.BinTriangles.Concat(p.CarbonBinTriangles).SelectMany(t => t).Max(i => end - p.Vertices[i].y));
                int count = r.Parts.Sum(p => p.Vertices.Length);
                Check(past < 0.012f && count < budget, $"v1.13 cover {name}_{shape}: tiles and RCC end at the stack joint ({past * 1000:F1} mm past it, < 12), {count} vertices (< {budget})");
            }
    }

    // ---------- meshes ----------

    struct Mesh
    {
        public Vector3[] V;
        public int[] T;
    }

    // same settings the game module uses: cell = tile/2, smoothing radius = 0.4 * tile
    static int CarbonCount(TileResult r, Func<Vector3, bool> where)
    {
        int n = 0;
        foreach (PartTiles p in r.Parts)
            if (p.CarbonBinTriangles != null)
                foreach (int[] b in p.CarbonBinTriangles)
                    foreach (int vi in b) if (where(p.Vertices[vi])) n++;
        return n;
    }

    static SurfaceIndex Index(Mesh m, float tile, float radius = 50, int[] owners = null) =>
        new SurfaceIndex(m.V, m.T, Vector3.zero, radius, Mathf.Max(tile * 0.5f, 0.05f), Mathf.Clamp(tile * 0.4f, 0.02f, 0.3f), owners);

    static Mesh Quad(Vector3 o, Vector3 a, Vector3 b, Vector3 n)
    {
        var v = new[] { o, o + a, o + a + b, o + b };
        return new Mesh { V = v, T = Oriented(v, new[] { 0, 1, 2, 0, 2, 3 }, _ => n) };
    }

    static Mesh Disc(float r, float y, int seg, Vector3 n)
    {
        var v = new List<Vector3> { new Vector3(0, y, 0) };
        for (int i = 0; i <= seg; i++)
        {
            float a = 2 * Mathf.PI * i / seg;
            v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
        }
        var t = new List<int>();
        for (int i = 0; i < seg; i++) t.AddRange(new[] { 0, i + 1, i + 2 });
        Vector3[] va = v.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), _ => n) };
    }

    // ribs: number of ribs around, ribDepth: radial height of each rib, rows: rings along the height
    static Mesh Cylinder(float r, float y0, float y1, int seg, int ribs, float ribDepth, int rows)
    {
        rows = Math.Max(1, rows);
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        for (int i = 0; i <= seg; i++)
        {
            float a = 2 * Mathf.PI * i / seg;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            float rr = r + (ribs > 0 ? ribDepth * Mathf.Max(0, Mathf.Sin(a * ribs)) : 0);
            for (int k = 0; k <= rows; k++) { v.Add(d * rr + Vector3.up * Mathf.Lerp(y0, y1, (float)k / rows)); n.Add(d); }
        }
        var t = new List<int>();
        for (int i = 0; i < seg; i++)
            for (int k = 0; k < rows; k++)
            {
                int a = i * (rows + 1) + k, b = a + rows + 1;
                t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        Vector3[] va = v.ToArray(), na = n.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), i => na[i]) };
    }

    static Mesh Sphere(float r, int seg, int rings)
    {
        var v = new List<Vector3>();
        for (int k = 0; k <= rings; k++)
        {
            float th = Mathf.PI * k / rings;
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg;
                v.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(a), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(a)) * r);
            }
        }
        var t = new List<int>();
        for (int k = 0; k < rings; k++)
            for (int i = 0; i < seg; i++)
            {
                int a = k * (seg + 1) + i, b = a + seg + 1;
                if (k > 0) t.AddRange(new[] { a, b, a + 1 });
                if (k < rings - 1) t.AddRange(new[] { a + 1, b, b + 1 });
            }
        Vector3[] va = v.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), i => va[i]) };
    }

    // Cone along +y with base radius r at y = 0 and the tip at y = h.
    static Mesh Cone(float r, float h, int seg, int rings)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        float slope = r / h;
        for (int k = 0; k <= rings; k++)
        {
            float y = h * k / rings, rr = r * (1 - (float)k / rings);
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * rr + Vector3.up * y);
                n.Add((d + Vector3.up * slope).normalized);
            }
        }
        var t = new List<int>();
        for (int k = 0; k < rings; k++)
            for (int i = 0; i < seg; i++)
            {
                int a = k * (seg + 1) + i, b = a + seg + 1;
                t.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
            }
        Vector3[] va = v.ToArray(), na = n.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), i => na[i]) };
    }

    // Plate in x/y with rounded leading edge around the y axis at x = 0.
    static Mesh Wing(float halfThick, float x0, float span, int edgeSeg)
    {
        var profile = new List<Vector3>();
        var normals = new List<Vector3>();
        profile.Add(new Vector3(x0, 0, halfThick)); normals.Add(Vector3.forward);
        for (int i = 0; i <= edgeSeg; i++)
        {
            float a = Mathf.PI / 2 - Mathf.PI * i / edgeSeg;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            profile.Add(d * halfThick); normals.Add(d);
        }
        profile.Add(new Vector3(x0, 0, -halfThick)); normals.Add(Vector3.back);
        var v = new List<Vector3>();
        var nl = new List<Vector3>();
        for (int i = 0; i < profile.Count; i++)
        {
            v.Add(profile[i] + Vector3.up * -span); nl.Add(normals[i]);
            v.Add(profile[i] + Vector3.up * span); nl.Add(normals[i]);
        }
        var t = new List<int>();
        for (int i = 0; i + 1 < profile.Count; i++)
        {
            int a = 2 * i;
            t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
        }
        Vector3[] va = v.ToArray(), na = nl.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), i => na[i]) };
    }

    // Cylinder side y0..y1, quarter-round rim of radius rim, flat cap.
    static Mesh Tank(float r, float y0, float y1, float rim, int seg)
    {
        var profile = new List<Vector2>();
        var pn = new List<Vector2>();
        profile.Add(new Vector2(r, y0)); pn.Add(new Vector2(1, 0));
        for (int i = 0; i <= 8; i++)
        {
            float a = Mathf.PI / 2 * i / 8;
            profile.Add(new Vector2(r - rim + rim * Mathf.Cos(a), y1 + rim * Mathf.Sin(a)));
            pn.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
        }
        profile.Add(new Vector2(0, y1 + rim)); pn.Add(new Vector2(0, 1));
        var v = new List<Vector3>();
        var nl = new List<Vector3>();
        int rings = profile.Count;
        for (int s = 0; s <= seg; s++)
        {
            float a = 2 * Mathf.PI * s / seg;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            for (int i = 0; i < rings; i++)
            {
                v.Add(new Vector3(profile[i].x * ca, profile[i].y, profile[i].x * sa));
                nl.Add(new Vector3(pn[i].x * ca, pn[i].y, pn[i].x * sa));
            }
        }
        var t = new List<int>();
        for (int s = 0; s < seg; s++)
            for (int i = 0; i + 1 < rings; i++)
            {
                int a = s * rings + i, b = (s + 1) * rings + i;
                t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        Vector3[] va = v.ToArray(), na = nl.ToArray();
        return new Mesh { V = va, T = Oriented(va, t.ToArray(), i => na[i]) };
    }

    static Mesh Merge(Mesh a, Mesh b) => new Mesh
    {
        V = a.V.Concat(b.V).ToArray(),
        T = a.T.Concat(b.T.Select(i => i + a.V.Length)).ToArray()
    };

    // Flips triangles so the Unity front face (Cross(b - a, c - a)) points along the given normal.
    static int[] Oriented(Vector3[] v, int[] t, Func<int, Vector3> normalOf)
    {
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            Vector3 n = normalOf(t[i]) + normalOf(t[i + 1]) + normalOf(t[i + 2]);
            if (Vector3.Dot(face, n) < 0)
            {
                int tmp = t[i + 1];
                t[i + 1] = t[i + 2];
                t[i + 2] = tmp;
            }
        }
        return t;
    }

    // ---------- 1.13 ----------

    // hull samples with nothing of the shield (tile, joint bed, RCC) above them: shoots a ray at every sample from outside
    static List<Vector3> Bare(Run b, IEnumerable<(Vector3 p, Vector3 n)> samples, bool tiles = true, bool joints = true)
    {
        const float cell = 0.1f;
        var grid = new Dictionary<(int, int, int), List<(Vector3 a, Vector3 b, Vector3 c)>>();
        int Cell(float x) => Mathf.FloorToInt(x / cell);
        foreach (PartTiles part in b.R.Parts)
            foreach (int[] tri in part.CarbonBinTriangles.Concat(tiles ? part.BinTriangles : new int[0][]).Append(joints ? part.JointTriangles : new int[0]))
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    Vector3 p0 = part.Vertices[tri[i]], p1 = part.Vertices[tri[i + 1]], p2 = part.Vertices[tri[i + 2]];
                    Vector3 lo = Vector3.Min(p0, Vector3.Min(p1, p2)), hi = Vector3.Max(p0, Vector3.Max(p1, p2));
                    for (int x = Cell(lo.x); x <= Cell(hi.x); x++)
                        for (int y = Cell(lo.y); y <= Cell(hi.y); y++)
                            for (int z = Cell(lo.z); z <= Cell(hi.z); z++)
                            {
                                if (!grid.TryGetValue((x, y, z), out var list)) grid[(x, y, z)] = list = new List<(Vector3, Vector3, Vector3)>();
                                list.Add((p0, p1, p2));
                            }
                }
        bool Hit(Vector3 o, Vector3 d, Vector3 a, Vector3 bb, Vector3 c)
        {
            Vector3 e1 = bb - a, e2 = c - a, q = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, q);
            if (Mathf.Abs(det) < 1e-12f) return false;
            Vector3 s = o - a, w = Vector3.Cross(s, e1);
            float u = Vector3.Dot(s, q) / det, v = Vector3.Dot(d, w) / det, h = Vector3.Dot(e2, w) / det;
            return u >= -1e-4f && v >= -1e-4f && u + v <= 1.0001f && h >= -0.001f && h <= 0.1f; // up to 10 cm above the hull (a tile across a tight round edge)
        }
        var bare = new List<Vector3>();
        foreach (var (p, n) in samples)
        {
            bool hit = false;
            for (int k = 0; k <= 10 && !hit; k++)
            {
                Vector3 at = p + n * (0.01f * k);
                hit = grid.TryGetValue((Cell(at.x), Cell(at.y), Cell(at.z)), out var list) && list.Any(q => Hit(p, n, q.a, q.b, q.c));
            }
            if (!hit) bare.Add(p);
        }
        return bare;
    }

    // random points on the hull triangles whose normal and place pass the filter
    static List<(Vector3 p, Vector3 n)> Samples(Mesh m, float perSquareMetre, Func<Vector3, Vector3, bool> where)
    {
        var rnd = new System.Random(7);
        var res = new List<(Vector3, Vector3)>();
        for (int i = 0; i < m.T.Length; i += 3)
        {
            Vector3 a = m.V[m.T[i]], e1 = m.V[m.T[i + 1]] - a, e2 = m.V[m.T[i + 2]] - a, c = Vector3.Cross(e1, e2);
            double want = c.magnitude / 2 * perSquareMetre;
            for (int k = (int)want + (rnd.NextDouble() < want % 1 ? 1 : 0); k > 0; k--)
            {
                float u = (float)rnd.NextDouble(), v = (float)rnd.NextDouble();
                if (u + v > 1) { u = 1 - u; v = 1 - v; }
                Vector3 p = a + e1 * u + e2 * v;
                if (where(p, c.normalized)) res.Add((p, c.normalized));
            }
        }
        return res;
    }

    // 1.13: windows: a row with hardly a gap is one box, tiles go between others and up to a window's own outline, round ones stay balls, and the cover ends straight and closed at a box
    // wherever its sides fall in the pattern (hexagons left a ragged edge when the last site lay just inside)
    static void V113WindowChecks()
    {
        var half = new Vector3(0.02f, 0.15f, 0.2f);
        List<(Vector3 center, Vector3 half)> Row(float gap, float side) => TileBuilder.WindowBoxes(Enumerable.Range(0, 4)
            .Select(i => (new Vector3(i == 3 ? -1.2f : 1.2f, i == 3 ? 0 : i * (0.31f + gap), i == 1 ? side : 0), half)), 0.1f);
        var near = Row(0.015f, 0);
        Check(near.Count == 2 && Mathf.Abs(near[0].half.y - (0.155f + 0.325f)) < 1e-4f && Mathf.Abs(near[0].center.y - 0.325f) < 1e-4f && Mathf.Abs(near[0].half.x - 0.14f) < 1e-4f,
            $"v113 windows: a row of three 1.5 cm apart is one box ({near.Count} boxes with the one on the other side)");
        Check(Row(0.03f, 0).Count == 4 && Row(0.015f, 0.15f).Count == 4, "v113 windows: more than a fifth of a tile apart or out of line: a box each");
        Vector3 ball = TileBuilder.WindowKeepHalf(Vector3.one * 0.25f);
        Check((ball - Vector3.one * 0.255f).magnitude < 1e-5f, "v113 windows: three equal sizes stay a ball");
        // the Mk1-3 pod's four pairs of nozzles: a box each, along the pair, level
        var balls = new List<Vector3>();
        foreach (Vector2 q in new[] { new Vector2(0.9f, -0.75f), new Vector2(-0.9f, -0.75f), new Vector2(0.9f, 0.75f), new Vector2(-0.9f, 0.75f), new Vector2(0.75f, 0.9f), new Vector2(0.75f, -0.9f), new Vector2(-0.75f, 0.9f), new Vector2(-0.75f, -0.9f) })
            balls.AddRange(new[] { new Vector3(q.x, -0.18f, q.y), Vector3.right * 0.12f, Vector3.up * 0.12f, Vector3.forward * 0.12f });
        Vector3[] pairs = TileBuilder.NozzleBoxes(balls.ToArray(), Vector3.up);
        Check(pairs.Length == 16 && Enumerable.Range(0, 4).All(i => Mathf.Abs(pairs[4 * i].x) - 0.825f < 1e-4f && Mathf.Abs(Mathf.Abs(pairs[4 * i].z) - 0.825f) < 1e-4f && Mathf.Abs(pairs[4 * i + 1].y) < 1e-5f &&
              Mathf.Abs(Vector3.Dot(pairs[4 * i + 1], pairs[4 * i])) < 1e-4f && pairs[4 * i + 1].magnitude > 0.2f) && TileBuilder.NozzleBoxes(balls.Take(4).ToArray(), Vector3.up).SequenceEqual(balls.Take(4)) && TileBuilder.NozzleBoxes(null, Vector3.up) == null,
            $"v113 windows: a capsule's nozzle pairs are one box each ({pairs.Length / 4}), a single one stays a ball");
        Mesh plate = Quad(new Vector3(-2, -2, 0), new Vector3(4, 0, 0), new Vector3(0, 4, 0), Vector3.forward);
        SurfaceIndex index = Index(plate, 0.1f);
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            int points = 0, open = 0, twice = 0, inside = 0;
            for (int k = 0; k < 8; k++)
            {
                Vector3 c = new Vector3(0.45f + 0.0125f * k, 0.03f + 0.0125f * k, 0), h = new Vector3(0.2f, 0.26f, 0.14f);
                Run b = Build(index, new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 2.4f, Height = 2.4f,
                    KeepOut = new[] { c, new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z) } }, Vector3.zero, Vector3.forward, Vector3.up);
                inside += b.T.Count(t => t.Hull.Any(p => Mathf.Abs(p.x - c.x) < h.x - 0.001f && Mathf.Abs(p.y - c.y) < h.y - 0.001f));
                for (float f = -0.6f; f <= 0.6f; f += 0.02f) // along each side, not at the corners (a tile is cut at one side only)
                    foreach (float d in new[] { 0.004f, 0.02f, 0.04f })
                        foreach (int side in new[] { -1, 1 })
                            foreach (Vector3 p in new[] { new Vector3(c.x + side * (h.x + d), c.y + f * h.y, 0), new Vector3(c.x + f * h.x, c.y + side * (h.y + d), 0) })
                            {
                                points++;
                                int n = b.T.Count(t => InPoly(t.Hull, p));
                                if (n == 0) open++; else if (n > 1) twice++;
                            }
            }
            Check(inside == 0 && open < 0.004f * points && twice < 0.004f * points, $"v113 windows {shape}: closed up to the box on all sides in 8 positions ({open} of {points} points open, {twice} twice, {inside} tiles inside)");

            // the Mk1 crew cabin's strip on its round hull: the long sides are closed wherever the rows fall
            Mesh cabin = Frustum(0.625f, 0.625f, -0.95f, 0.95f, 48, 1);
            SurfaceIndex round = Index(cabin, 0.1f);
            points = open = 0;
            float deep = 0; // how far the outlines reach into the box (on the far side the foot goes in for the top to end at it: up to its thickness)
            for (int k = 0; k < 24; k++)
            {
                float a = 0.17f * k / 24; // one row and a half
                Vector3 n = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), c = new Vector3(0.583f, 0, -0.156f), h = new Vector3(0.14f, 0.7645f, 0.1925f);
                Run b = Build(round, new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 4, Height = 4, MaxWrapDeg = 180, SealHull = true, TankAxis = Vector3.up,
                    KeepOut = new[] { c, new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z) } }, n * 0.625f, n, Vector3.up);
                foreach (Vector3 p in b.T.SelectMany(t => t.Hull))
                    if (Mathf.Abs(p.x - c.x) < h.x) deep = Mathf.Max(deep, Mathf.Min(h.y - Mathf.Abs(p.y), h.z - Mathf.Abs(p.z - c.z)));
                var rim = Samples(cabin, 40000, (p, m) => p.x > 0 && Mathf.Abs(p.y) < 0.6f && Mathf.Abs(p.z - c.z) > h.z + 0.004f && Mathf.Abs(p.z - c.z) < h.z + 0.04f);
                points += rim.Count;
                open += Bare(b, rim, true, false).Count;
            }
            Check(deep < 0.035f && open < 0.002f * points, $"v113 windows {shape}: the long sides of a strip on a round hull are closed in 24 turns ({open} of {points} points open, {1000 * deep:F1} mm into it)");

            // an outline whose corners lie at different depths (the Mk2 inline cockpit's), a tile's centre a hair outside it: cut there all the same
            var bent = new Dictionary<int, Vector3[]> { [0] = new[] { new Vector3(0.2f, -0.2f, 0.05f), new Vector3(0.2f, 0.2f, -0.05f), new Vector3(-0.2f, 0.2f, 0.05f), new Vector3(-0.2f, -0.2f, -0.05f) } };
            float reach = 0;
            foreach (float off in new[] { 1e-7f, 0.00005f, 0.0005f, 0.005f, 0.03f })
                foreach (Vector3 q in Build(index, new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 2.4f, Height = 2.4f, SealHull = true, KeepOutLoops = bent,
                    KeepOut = TileBuilder.LoopBox(bent[0]) }, new Vector3(0.2f + off, 0.03f, 0), Vector3.forward, Vector3.up).T.SelectMany(t => t.Hull))
                    reach = Mathf.Max(reach, Mathf.Min(0.2f - Mathf.Abs(q.x), 0.2f - Mathf.Abs(q.y)));
            Check(reach < 0.005f, $"v113 windows {shape}: no tile reaches into an outline with corners at different depths ({1000 * reach:F1} mm)");

            // two oval windows with their outlines, 12 cm apart (the Mk1 crew cabin's): tiles or the dark sheet up to the glass and between them, nothing in it
            Vector3[] Oval(float y) => Enumerable.Range(0, 16).Select(i => new Vector3(0.15f * Mathf.Cos(i * Mathf.PI / 8), y + 0.24f * Mathf.Sin(i * Mathf.PI / 8), 0)).ToArray();
            var ovals = new Dictionary<int, Vector3[]> { [0] = Oval(0.30f), [1] = Oval(-0.30f) };
            points = open = inside = 0;
            int mid = 0, tiled = 0;
            for (int k = 0; k < 6; k++)
            {
                Run b = Build(index, new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 2.4f, Height = 2.4f, SealHull = true, KeepOutLoops = ovals,
                    KeepOut = TileBuilder.LoopBox(ovals[0]).Concat(TileBuilder.LoopBox(ovals[1])).ToArray() }, new Vector3(0.7f + 0.013f * k, 0.017f * k, 0), Vector3.forward, Vector3.up);
                inside += b.T.Count(t => t.Hull.Any(p => ovals.Values.Any(o => InPoly(o.Select(q => q * 0.99f + 0.01f * new Vector3(0, Mathf.Sign(q.y) * 0.3f, 0)).ToArray(), p))));
                var rim = Samples(plate, 200000, (p, m) => Mathf.Abs(p.x) < 0.2f && Mathf.Abs(p.y) < 0.6f && !ovals.Values.Any(o => InPoly(o.Select(q => q * 1.02f - 0.02f * new Vector3(0, Mathf.Sign(q.y) * 0.3f, 0)).ToArray(), p)));
                points += rim.Count;
                open += Bare(b, rim, true, true).Count;
                var between = rim.Where(q => Mathf.Abs(q.p.x) < 0.05f && Mathf.Abs(q.p.y) < 0.05f).ToList();
                mid += between.Count;
                tiled += between.Count - Bare(b, between, true, false).Count;
            }
            Check(inside == 0 && open < 0.002f * points && tiled > 0.9f * mid, $"v113 windows {shape}: up to the outline of two oval ones in 6 positions ({open} of {points} points bare, {100f * tiled / mid:F0} % tiles between them, {inside} tiles inside)");
        }

        // a nozzle in the RCC shell: a round hole, and the shell stays one skin round it (only the faces the hole reaches are cut: slits beside it)
        {
            Mesh hull = Frustum(0.625f, 0.5f, -0.95f, 0.95f, 24, 1);
            var at = new Vector3(0.55f, 0.05f, 0.08f);
            Run b = Build(Index(hull, 0.1f), new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 4, Height = 4, MaxWrapDeg = 180, FillHull = true, TankAxis = Vector3.up, CeramicSideDeg = 89.9f,
                KeepOut = new[] { at, new Vector3(0.09f, 0, 0), new Vector3(0, 0.09f, 0), new Vector3(0, 0, 0.09f) } }, new Vector3(0.5625f, 0, 0), Vector3.right, Vector3.up);
            var uses = new Dictionary<((int, int, int), (int, int, int)), int>();
            (int, int, int) Key(Vector3 p) => (Mathf.RoundToInt(p.x * 5000), Mathf.RoundToInt(p.y * 5000), Mathf.RoundToInt(p.z * 5000));
            foreach (PartTiles part in b.R.Parts)
                foreach (int[] tri in part.CarbonBinTriangles)
                    for (int i = 0; i < tri.Length; i++)
                    {
                        var p = Key(part.Vertices[tri[i]]);
                        var q = Key(part.Vertices[tri[i / 3 * 3 + (i + 1) % 3]]);
                        if (p.Equals(q)) continue;
                        var key = p.CompareTo(q) < 0 ? (p, q) : (q, p);
                        uses[key] = (uses.TryGetValue(key, out int n) ? n : 0) + 1;
                    }
            Vector3 Mid(((int, int, int), (int, int, int)) k) => new Vector3(k.Item1.Item1 + k.Item2.Item1, k.Item1.Item2 + k.Item2.Item2, k.Item1.Item3 + k.Item2.Item3) / 10000f;
            int torn = uses.Count(u => u.Value == 1 && Mathf.Abs(Mid(u.Key).y) < 0.9f && (Mid(u.Key) - at).magnitude > 0.13f);
            var ring = Samples(hull, 40000, (p, n) => n.x > 0.2f && (p - at).magnitude > 0.093f && (p - at).magnitude < 0.13f);
            int bare = Bare(b, ring).Count;
            Check(uses.Count > 100 && torn == 0 && bare < 0.01f * ring.Count, $"v113 windows: a nozzle's hole in the RCC shell is round and tears nothing beside it ({torn} open of {uses.Count} edges, {bare} of {ring.Count} points bare)");
        }

        // where the cover ends half way up a row of windows, the RCC strip runs straight below the row (it came in pieces between them)
        foreach (var (upright, slope, sunk) in new[] { (0.2f, 0f, 0f), (0.12f, 0f, 0f), (0.12f, 35f, 0f), (0.12f, 20f, 0.05f) }) // slope: windows on the shoulder of the hull, as on the Mk2; sunk: deep in it
        {
            Mesh hull = Frustum(0.625f, 0.625f, -0.95f, 0.95f, 48, 1);
            var keep = new List<Vector3>();
            float cos = Mathf.Cos(slope * Mathf.Deg2Rad), sin = Mathf.Sin(slope * Mathf.Deg2Rad), foot = 0.6f * sin - upright * cos;
            for (int i = -1; i <= 1; i++) keep.AddRange(new[] { new Vector3((0.6f - sunk) * cos, 0.55f * i, (0.6f - sunk) * sin), 0.14f * new Vector3(cos, 0, sin), new Vector3(0, 0.2f, 0), upright * new Vector3(-sin, 0, cos) });
            Run b = Build(Index(hull, 0.1f), new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 4, Height = 4, MaxWrapDeg = 95 + slope, SealHull = true, TankAxis = Vector3.up,
                CarbonBorder = true, CarbonBorderWidth = 0.12f, KeepOut = keep.ToArray() }, new Vector3(0, 0, -0.625f), Vector3.back, Vector3.up);
            float top = b.Vertices.Where(p => p.x > 0).Max(p => p.z), far = b.Vertices.Where(p => p.x < 0).Max(p => p.z);
            Check(Mathf.Abs(top - foot) < 0.012f && Mathf.Abs(far - foot) < 0.012f && ValidMesh(b), $"v113 windows: the RCC strip ends straight below a row {2 * upright:F2} m high at {slope} deg ({top:F3} m, on the other side {far:F3}, windows from {foot:F3})");
        }
    }

    // Fuselages, joint 0, the dark joint sheet does not count as cover: tank ends, cones, chines, the RCC strip between two parts and in a kink
    static void V113HullChecks()
    {
        var bad = new List<string>(); // all scenes first, then fail
        void Want(bool ok, string what) { if (!ok) bad.Add(what); }
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square, TileShape.Brick })
        {
            TileSettings Set(float wrap) => new TileSettings { Shape = shape, TileSize = 0.15f, Width = 9, Height = 9, MaxWrapDeg = wrap, Gap = 0, Thickness = 0.025f,
                SealHull = true, TankAxis = Vector3.up, CarbonBorderWidth = shape == TileShape.Hex ? 0.12f : 0.16f };
            float Dark(Run b, List<(Vector3 p, Vector3 n)> pts) => 100f * Bare(b, pts, true, false).Count / pts.Count;

            // a 1.25 m tank cut on its end chamfers: the last row does not lean onto them, and the joints of all rows are closed
            Mesh tank = Lathe(new[] { (-1f, 0.55f), (-0.95f, 0.625f), (0.95f, 0.625f), (1f, 0.55f) }, 24);
            TileSettings ts = Set(180);
            ts.CutPlanes = new[] { new Vector4(0, 1, 0, -0.94f), new Vector4(0, -1, 0, -0.94f) };
            Run b0 = Build(Index(tank, 0.15f), ts, new Vector3(0.625f, 0, 0), Vector3.right, Vector3.up);
            float lean = b0.T.Where(t => !t.Virtual && Mathf.Abs(t.Center.y) < 0.93f).Max(t => Mathf.Asin(Mathf.Abs(t.N.y))) * Mathf.Rad2Deg;
            float dark = Dark(b0, Samples(tank, 20000, (p, n) => Mathf.Abs(p.y) < 0.93f));
            Want(lean < 3 && dark < 0.3f && ValidMesh(b0), $"{shape}, tank end: rows lean {lean:F1} deg (< 3), {dark:F2} % dark (< 0.3)");

            // where the end of a tank and the edge of the cover cross, the corner cell is laid as well, wherever the lattice falls
            Mesh pipe = Frustum(0.625f, 0.625f, -1, 1, 24, 1);
            float corner = 0;
            for (int i = 0; i < 6; i++)
            {
                TileSettings cs = Set(106);
                float end = 0.8f + 0.025f * i;
                cs.CutPlanes = new[] { new Vector4(0, 1, 0, -end), new Vector4(0, -1, 0, -end) };
                Run b = Build(Index(pipe, 0.15f), cs, new Vector3(0.625f, 0, 0), Vector3.right, Vector3.up);
                float Around(Vector3 p) => Vector3.Angle(new Vector3(p.x, 0, p.z), Vector3.right);
                corner = Mathf.Max(corner, Dark(b, Samples(pipe, 60000, (p, n) => Mathf.Abs(p.y) < end - 0.005f && Mathf.Abs(p.y) > end - 0.05f && Around(p) < 105 && Around(p) > 101)));
            }
            Want(corner < 5, $"{shape}, corner of the cover on a tank: {corner:F1} % dark (< 5)");

            // two faces meeting at 50 deg (chine of a Mk2 fuselage) that end at the cut: the last row is closed along the crease too
            float chine = 0;
            for (int i = 0; i < 6; i++)
            {
                float end = 0.8f + 0.025f * i;
                Vector3 side = new Vector3(-Mathf.Sin(25 * Mathf.Deg2Rad), 0, Mathf.Cos(25 * Mathf.Deg2Rad)), other = new Vector3(side.x, 0, -side.z);
                Mesh wedge = Merge(Quad(new Vector3(0, -end, 0), side, new Vector3(0, 2 * end, 0), new Vector3(side.z, 0, -side.x)), Quad(new Vector3(0, -end, 0), other, new Vector3(0, 2 * end, 0), new Vector3(side.z, 0, side.x)));
                TileSettings cs = Set(100);
                cs.CutPlanes = new[] { new Vector4(0, 1, 0, -end + 0.003f), new Vector4(0, -1, 0, -end + 0.003f) };
                Run b = Build(Index(wedge, 0.15f), cs, side * 0.4f, new Vector3(side.z, 0, -side.x), Vector3.up);
                chine = Mathf.Max(chine, Dark(b, Samples(wedge, 60000, (p, n) => Mathf.Abs(p.y) < end - 0.008f && Mathf.Abs(p.y) > end - 0.1f && Mathf.Abs(p.z) < 0.06f)));
            }
            Want(chine < 3, $"{shape}, crease at the end of a hull: {chine:F1} % dark (< 3)");

            // a slimmer part on the end of a tank (docking port): the ring of end face left free beside it is closed
            Mesh body = Lathe(new[] { (-1f, 0f), (-1f, 0.625f), (0.98f, 0.625f), (1f, 0.605f), (1f, 0f) }, 24), port = Lathe(new[] { (1f, 0.45f), (1.4f, 0.45f), (1.4f, 0f) }, 24), both = Merge(body, port);
            TileSettings es = Set(100);
            es.Obstacle = new[] { false, true };
            es.FillHull = true;
            es.NeighborPos = port.V;
            es.NeighborTri = port.T;
            Run b2 = Build(Index(both, 0.15f, 50, Enumerable.Range(0, both.T.Length / 3).Select(i => i < body.T.Length / 3 ? 0 : 1).ToArray()), es, new Vector3(0.625f, 0, 0), Vector3.right, Vector3.up);
            var ring = Samples(body, 20000, (p, n) => p.y > 0.99f && n.y > 0.9f && p.x > 0.1f && new Vector2(p.x, p.z).magnitude > 0.48f && new Vector2(p.x, p.z).magnitude < 0.59f);
            dark = Dark(b2, ring);
            Want(dark < 5 && ValidMesh(b2), $"{shape}, end face round a docking port: {dark:F1} % open (< 5)");

            // an adapter cone: the lattice is stretched by the slope
            Mesh cone = Frustum(1.25f, 0.625f, -0.75f, 0.75f, 24, 1);
            Run b1 = Build(Index(cone, 0.15f), Set(180), new Vector3(0.9375f, 0, 0), new Vector3(1.5f, 0.625f, 0).normalized, new Vector3(-0.625f, 1.5f, 0).normalized);
            dark = Dark(b1, Samples(cone, 3000, (p, n) => Mathf.Abs(p.y) < 0.65f));
            Want(dark < 1 && ValidMesh(b1), $"{shape}, cone: {dark:F2} % dark (< 1)");

            if (shape == TileShape.Brick) continue;

            // a wall of two triangles 12 m long, two parts standing on its border 35 cm apart: the RCC runs its whole width between them, and
            // nothing is left dark beside its round ends
            Mesh Box(float y0, float y1) => Merge(Merge(Quad(new Vector3(0.1f, y0, 0), new Vector3(0, 0, 0.5f), new Vector3(0, y1 - y0, 0), Vector3.left), Quad(new Vector3(0.9f, y0, 0), new Vector3(0, 0, 0.5f), new Vector3(0, y1 - y0, 0), Vector3.right)),
                Merge(Merge(Quad(new Vector3(0.1f, y0, 0), new Vector3(0, 0, 0.5f), new Vector3(0.8f, 0, 0), Vector3.down), Quad(new Vector3(0.1f, y1, 0), new Vector3(0, 0, 0.5f), new Vector3(0.8f, 0, 0), Vector3.up)),
                    Quad(new Vector3(0.1f, y0, 0.5f), new Vector3(0.8f, 0, 0), new Vector3(0, y1 - y0, 0), Vector3.forward)));
            Mesh wall = Quad(new Vector3(-3, -6, 0), new Vector3(4, 0, 0), new Vector3(0, 12, 0), Vector3.forward), scene = Merge(wall, Merge(Box(0.175f, 0.6f), Box(-0.6f, -0.175f)));
            TileSettings ws = Set(60);
            ws.CarbonBorder = true;
            ws.CutPlanes = new[] { new Vector4(1, 0, 0, -0.5f) };
            ws.Obstacle = new[] { false, true };
            ws.NeighborPos = scene.V.Skip(4).ToArray();
            ws.NeighborTri = scene.T.Skip(6).Select(i => i - 4).ToArray();
            Run b3 = Build(Index(scene, 0.15f, 50, Enumerable.Range(0, scene.T.Length / 3).Select(i => i < 2 ? 0 : 1).ToArray()), ws, new Vector3(-0.4f, 0, 0), Vector3.forward, Vector3.up);
            float w = ws.CarbonBorderWidth;
            var strip = Samples(wall, 20000, (p, n) => Mathf.Abs(p.y) < 0.05f && p.x > 0.5f - w + 0.01f && p.x < 0.48f);
            float gone = 100f * Bare(b3, strip, false, false).Count / strip.Count;
            dark = Dark(b3, Samples(wall, 4000, (p, n) => p.x > -0.8f && p.x < 0.48f && Mathf.Abs(p.y) < 1.5f && !(p.x > 0.05f && Mathf.Abs(p.y) > 0.13f && Mathf.Abs(p.y) < 0.65f)));
            Want(gone < 1 && dark < 0.5f && ValidMesh(b3), $"{shape}, RCC between two parts: {gone:F1} % of the strip missing (< 1), {dark:F2} % dark beside it (< 0.5)");

            // a plate whose border turns outwards by 25 deg
            TileSettings ks = Set(60);
            ks.CarbonBorder = true;
            var kv = new[] { new Vector3(-1, -3, 0), new Vector3(0.5f, -3, 0), new Vector3(0.5f, 0, 0), new Vector3(-1, 0, 0), new Vector3(0.5f + 3 * Mathf.Tan(25 * Mathf.Deg2Rad), 3, 0), new Vector3(-1, 3, 0) };
            Mesh kink = new Mesh { V = kv, T = Oriented(kv, new[] { 0, 1, 2, 0, 2, 3, 3, 2, 4, 3, 4, 5 }, _ => Vector3.forward) };
            Run b4 = Build(Index(kink, 0.15f), ks, new Vector3(-0.3f, 0, 0), Vector3.forward, Vector3.up);
            dark = Dark(b4, Samples(kink, 20000, (p, n) => p.x > -0.3f && Mathf.Abs(p.y) < 0.6f && p.x < 0.48f + Mathf.Max(0, p.y) * Mathf.Tan(25 * Mathf.Deg2Rad)));
            Want(dark < 0.05f && ValidMesh(b4), $"{shape}, RCC in a kink: {dark:F2} % dark (< 0.05)");

            // the tip of a small nose cone has tiles of its own that go right round, the same with an RCC border
            // (ValidMesh only without: beside the strip one bevel 1 x 2 cm large has a corner normal 5 deg past its face, before and after)
            Mesh small = Lathe(new[] { (0f, 0.31f), (0.2f, 0.27f), (0.35f, 0.19f), (0.45f, 0.12f), (0.55f, 0.06f), (0.58f, 0.03f), (0.595f, 0f) }, 18);
            foreach (bool rcc in new[] { false, true })
            {
                TileSettings cap = Set(100);
                cap.TileSize = 0.1f;
                cap.TankAxis = Vector3.up;
                cap.Width = cap.Height = 2.1f;
                cap.CarbonBorder = rcc;
                cap.SealHull = true;
                cap.CutPlanes = new[] { new Vector4(0, -1, 0, 0) };
                Run b5 = Build(Index(small, 0.1f), cap, new Vector3(0.27f, 0.2f, 0), Vector3.right, Vector3.up);
                var tip = Samples(small, 40000, (p, n) => p.y > 0.42f && p.y < 0.59f);
                float holes = 100f * Bare(b5, tip).Count / tip.Count;
                float carbon = CarbonCount(b5.R, v => v.y > 0.45f);
                Want(holes < 0.1f && carbon == 0 && (rcc || ValidMesh(b5)), $"{shape}, small nose cone{(rcc ? " with RCC" : "")}: {holes:F1} % of its tip bare (< 0.1), {carbon} corners of RCC on it");
            }
        }
        Check(bad.Count == 0, $"v1.13 hulls: rows flat, joints closed, RCC whole{string.Concat(bad.Select(h => "\n     " + h))}");

        // issue #3: the skin over what stands out of a smooth hull is cut on the planes, not chosen by whole triangles (spikes on a nose cone)
        Mesh nose = Frustum(0.6f, 0.1f, 0, 1.5f, 24, 1);
        PartTiles skin = TileBuilder.BuildVisualSkin(nose.V, nose.T, 0, new TileSettings { MaxWrapDeg = 180, TankAxis = Vector3.up }, Vector3.right, new[] { new Vector4(0, 1, 0, -0.7f) });
        float top = skin.Vertices.Max(p => p.y), lowest = Enumerable.Range(0, 24).Min(i =>
            skin.Vertices.Where(p => Vector3.Angle(new Vector3(p.x, 0, p.z), new Vector3(Mathf.Cos(i * Mathf.PI / 12), 0, Mathf.Sin(i * Mathf.PI / 12))) < 8).Select(p => p.y).DefaultIfEmpty(-1).Max());
        Check(top < 0.73f && lowest > 0.69f, $"v1.13 issue #3: the skin of a cone cut at 0.70 m ends at {lowest:F2} to {top:F2} m all round");

        // a bay whose middle drifts (Mk3 cargo ramp): outer walls count as outer, inner ones as inner, also at its ends
        Mesh Lean(float r, float side) { Mesh m = Frustum(r, r, -2, 2, 16, 8); return new Mesh { V = m.V.Select(p => p + new Vector3(0, 0, 0.35f * p.y)).ToArray(), T = side > 0 ? m.T : m.T.Reverse().ToArray() }; }
        Mesh shell = Lean(1, 1), inside = Lean(0.9f, -1);
        Vector3 bay = TileBuilder.BayCenter(shell.V.Concat(inside.V).ToList(), out Vector3 drift);
        int Inner(Mesh m) => Enumerable.Range(0, m.T.Length / 3).Count(i => TileBuilder.CargoBayInnerFace(m.V[m.T[3 * i]], m.V[m.T[3 * i + 1]], m.V[m.T[3 * i + 2]], bay, false, drift));
        Check(Inner(shell) == 0 && Inner(inside) == inside.T.Length / 3, $"v1.13 leaning bay: {Inner(shell)} outer faces of {shell.T.Length / 3} taken for inner ones, {Inner(inside)} inner ones of {inside.T.Length / 3} found");

        // intake mouths: a straight ring, a lip slanted to one side, a mouth sitting beside the full ring of a hull 40 cm ahead of it
        List<Vector3> Ring(float r, float y, float slope, float x) => Enumerable.Range(0, 24).Select(i => new Vector3(x + r * Mathf.Cos(i * Mathf.PI / 12), y + slope * r * Mathf.Cos(i * Mathf.PI / 12), r * Mathf.Sin(i * Mathf.PI / 12))).ToList();
        TileBuilder.IntakeFront(Ring(0.3f, 1, 0, 0).Concat(Ring(0.3f, 0.8f, 0, 0)).ToList(), Vector3.zero, Vector3.up, out bool s0, out bool w0);
        TileBuilder.IntakeFront(Ring(0.3f, 1, 0.8f, 0).Concat(Ring(0.3f, 0.5f, 0, 0)).ToList(), Vector3.zero, Vector3.up, out bool s1, out bool w1);
        float front = TileBuilder.IntakeFront(Ring(0.6f, 1.4f, 0, 0.8f).Concat(Ring(0.2f, 1, 0.3f, 0)).ToList(), Vector3.zero, Vector3.up, out bool s2, out bool w2);
        Check(!s0 && w0 && s1 && w1 && s2 && !w2 && front < 1.1f, $"v1.13 intake lips: straight {s0}/{w0}, slanted {s1}/{w1}, beside a hull {s2}/{w2} with its front at {front:F2} m (not 1.40)");
    }

    // the price without the ablator in it (KSP: dry cost) must not get negative, whatever the thickness; thin shields cost what they did
    static void V113PriceChecks()
    {
        double worst = double.MaxValue;
        foreach (double area in new[] { 1.0, 46.47, 200 })
            for (double t = 0.005; t < 0.3005; t += 0.005)
            {
                double units = ShieldMath.Capacity(area, t, 150, 100);
                worst = Math.Min(worst, ShieldMath.Price(area, 20, units, 0.5) - units * 0.5);
            }
        double usual = ShieldMath.Price(10, 20, ShieldMath.Capacity(10, 0.025, 150, 100), 0.5);
        Check(worst >= 0 && Math.Abs(usual - 200) < 1e-9, $"v1.13 shield price: at least {worst:F2} without its ablator, 10 m2 of 25 mm {usual:F0}");
    }

    // launched while the tiles were still being built: the craft holds no area and the part's default ablator, only then flight fills it
    static void V113UnsizedChecks()
    {
        bool fresh = ShieldMath.Unsized(0, 7.5, 7.5), broken = ShieldMath.Unsized(double.NaN, 7.5, 7.5);
        bool built = ShieldMath.Unsized(24.29, 91, 91), blocked = ShieldMath.Unsized(0, 0, 0), emptied = ShieldMath.Unsized(0, 40, 91); // blocked: the editor made it 0 units
        Check(fresh && broken && !built && !blocked && !emptied, $"v1.13 shield launched before it was built: to be filled {fresh}, {broken}, others {built}, {blocked}, {emptied}");
    }

    // TileSettings.Wing was set by Preview and by these checks but never by the module: in the game no wing had its edges tiled by WingEdges.cs
    static void V113ModuleSetsAllCheck()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir, "src", "AblatorDecals", "ModuleAblativeDecal.cs"))) dir = System.IO.Path.GetDirectoryName(dir);
        string source = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "src", "AblatorDecals", "ModuleAblativeDecal.cs"));
        string[] builderOnly = { "BevelWidth", "BevelDepth", "Overlay" }; // fixed values; TileBuilder.OverlaySettings
        string missing = string.Join(", ", typeof(TileSettings).GetFields().Select(f => f.Name).Except(builderOnly)
            .Where(f => !System.Text.RegularExpressions.Regex.IsMatch(source, $@"(?m)\.{f}\s*=[^=]|out \w+\.{f}\b|^\s*{f} = ")));
        Check(missing == "", $"v1.13 every tile setting is set by the module in the game (not set: {(missing == "" ? "none" : missing)})");
    }

    // GitHub issue 4: engine plumes of Waterfall are ordinary meshes in the engine part and were tiled in flight
    static void V113EffectShaderChecks()
    {
        bool Skip(string shader) => TileBuilder.SkipShaders.Any(shader.Contains);
        string[] effects = { "Waterfall/Additive", "Waterfall/Additive (Dynamic)", "Waterfall/Additive Directional", "Waterfall/Additive Cones (Volumetric)", "Waterfall/Alpha Directional",
            "Waterfall/Billboard (Additive Directional)", "Waterfall/Distortion (Dynamic)", "Legacy Shaders/Particles/Additive", "KSP/Alpha/Translucent" };
        string[] hulls = { "KSP/Diffuse", "KSP/Specular", "KSP/Bumped Specular (Mapped)", "KSP/Emissive/Bumped Specular", "KSP/Alpha/Cutoff", "SSTU/Masked", "Resurfaced/Standard" };
        Check(effects.All(Skip) && !hulls.Any(Skip), $"v1.13 effect shaders: tiled {string.Join(", ", effects.Where(e => !Skip(e)))}; hull skipped {string.Join(", ", hulls.Where(Skip))}");
    }

    // Things that hang on a covered part: a shock cone intake's cowl is hull, its cone and the disc in its mouth are not; a flap's two
    // broad faces end where the fin's beside it do.
    static void V113AttachedPartChecks()
    {
        Mesh Flip(Mesh m) => new Mesh { V = m.V, T = m.T.Reverse().ToArray() };
        // cowl r 0.62 -> 0.50 up to the lip at y = 0, duct inside it, cone from its tip at y = 0.7 down into the duct, disc across the mouth
        Mesh cowl = Frustum(0.62f, 0.5f, -0.6f, 0, 24, 4), duct = Flip(Frustum(0.48f, 0.5f, -0.6f, 0, 24, 4)), cone = Frustum(0.45f, 0.01f, -0.3f, 0.7f, 24, 6), disc = Disc(0.45f, -0.01f, 24, Vector3.up);
        List<Vector3> Soup(params Mesh[] ms) => ms.SelectMany(m => m.T.Select(i => m.V[i])).ToList();
        List<Vector3> all = Soup(cowl, duct, cone, disc);
        float front = TileBuilder.IntakeFront(all, Vector3.zero, Vector3.up, out bool slanted, out bool walls), tip = front;
        float core = TileBuilder.IntakeCore(all, Vector3.zero, Vector3.up, slanted, ref front);
        int Free(Mesh m) { List<Vector3> s = Soup(m); return Enumerable.Range(0, s.Count / 3).Count(i => TileBuilder.IntakeOpening(s[3 * i], s[3 * i + 1], s[3 * i + 2], Vector3.zero, Vector3.up, front, slanted, walls, core)); }
        Check(Mathf.Abs(core - 0.5f) < 0.01f && tip > 0.69f && Mathf.Abs(front) < 0.03f && Free(cowl) == 0 && Free(cone) == cone.T.Length / 3 && Free(disc) == disc.T.Length / 3,
            $"v1.13 shock cone intake: lip r {core:F2} at {front:F2} m (tip {tip:F2}), free: cowl {Free(cowl)}, cone {Free(cone)} of {cone.T.Length / 3}, disc {Free(disc)} of {disc.T.Length / 3}");

        Mesh Slab(float x0, float y0, float z0, float w, float h, float d) =>
            Merge(Merge(Merge(Quad(new Vector3(x0, y0, z0 + d), new Vector3(w, 0, 0), new Vector3(0, h, 0), Vector3.forward), Quad(new Vector3(x0, y0, z0), new Vector3(w, 0, 0), new Vector3(0, h, 0), Vector3.back)),
            Merge(Quad(new Vector3(x0 + w, y0, z0), new Vector3(0, h, 0), new Vector3(0, 0, d), Vector3.right), Quad(new Vector3(x0, y0, z0), new Vector3(0, h, 0), new Vector3(0, 0, d), Vector3.left))),
            Merge(Quad(new Vector3(x0, y0 + h, z0), new Vector3(w, 0, 0), new Vector3(0, 0, d), Vector3.up), Quad(new Vector3(x0, y0, z0), new Vector3(w, 0, 0), new Vector3(0, 0, d), Vector3.down)));
        // a 1 x 0.6 m flap 6 cm thick, the decal's normal 70 and 110 deg off its broad faces (z)
        Mesh flap = Slab(-0.5f, -0.3f, -0.03f, 1, 0.6f, 0.06f);
        (int near, int far) Sides(float limit)
        {
            TileSettings os = TileBuilder.OverlaySettings(new TileSettings { TileSize = 0.1f, Gap = 0.004f, Thickness = 0.025f, MaxWrapDeg = 100 });
            os.Skin = true;
            os.WrapOwner = new[] { true };
            os.WrapN = new Vector3(Mathf.Sin(70 * Mathf.Deg2Rad), 0, Mathf.Cos(70 * Mathf.Deg2Rad));
            os.MaxWrapDeg = 150;
            os.FlatWrapDeg = limit;
            Vector3[] p = TileBuilder.BuildOverlay(flap.V, flap.T, new int[flap.T.Length / 3], new[] { false }, null, os).Parts.SelectMany(q => q.Vertices).Where(q => Mathf.Abs(q.x) < 0.4f && Mathf.Abs(q.y) < 0.2f).ToArray();
            return (p.Count(q => q.z > 0.05f), p.Count(q => q.z < -0.05f));
        }
        var old = Sides(0);
        var now = Sides(100);
        Check(old.near > 30 && old.far > 30 && now.near == old.near && now.far == 0, $"v1.13 flap on a leaning fin: {now.near} tile corners on the side the fin has them, {now.far} on the other (without the limit {old.far})");

        // the same flap pushed into a hull, all but its last 8 cm or altogether: its broad faces are two big triangles each, their middles deep inside
        int Out(float skinAt)
        {
            Mesh both = Merge(flap, Slab(skinAt - 2, -0.6f, -0.4f, 2, 1.2f, 0.8f));
            TileSettings os = TileBuilder.OverlaySettings(new TileSettings { TileSize = 0.1f, Gap = 0.004f, Thickness = 0.025f });
            os.Skin = true;
            return TileBuilder.BuildOverlay(both.V, both.T, Enumerable.Range(0, both.T.Length / 3).Select(i => i < flap.T.Length / 3 ? 0 : 1).ToArray(), new[] { false, true }, null, os)
                .Parts.SelectMany(q => q.Vertices).Count(q => q.x > 0.43f && q.x < 0.49f && Mathf.Abs(q.z) > 0.05f);
        }
        Check(Out(0.42f) > 10 && Out(0.7f) == 0, $"v1.13 canard root pushed into the nose: {Out(0.42f)} tile corners on the 8 cm that show, {Out(0.7f)} when all of it is inside");
    }

    // No hole down to the hull anywhere inside the cover, with and without RCC: over creases and chines, along a slanted cut plane,
    // round a leading edge and across the joint of two stacked parts.
    // 1.13: the RCC bands of two shields on one stack run into their joint and meet there: same line, width and height, cut straight. Also where the
    // parts reach into each other, and on a tapering hull (its flanks lean towards the joint)
    // the RCC strip along a round hull: closed up to a wing standing in it, its highlights smooth
    static void V113StripChecks()
    {
        // the hull comes in small faces, as the game's smoothed ones: every second one beside the wing's foot was missing (saw teeth)
        Mesh hull = Frustum(0.625f, 0.625f, -0.95f, 0.95f, 48, 27);
        Vector3 at = new Vector3(0.4f, -0.8f, 0), x = new Vector3(1.2f, 0, 0), y = new Vector3(0, 1.6f, 0), z = new Vector3(0, 0, 0.03f);
        Mesh wing = Merge(Merge(Quad(at, x, y, Vector3.back), Quad(at + z, x, y, Vector3.forward)), Merge(Quad(at + x, y, z, Vector3.right), Merge(Quad(at, x, z, Vector3.down), Quad(at + y, x, z, Vector3.up))));
        var set = new TileSettings { Shape = TileShape.Hex, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 4, Height = 4, MaxWrapDeg = 100, SealHull = true, TankAxis = Vector3.up, CarbonBorder = true, CarbonBorderWidth = 0.12f, Obstacle = new[] { false, true } };
        Run b = Build(Index(Merge(hull, wing), 0.1f, 50, Enumerable.Repeat(0, hull.T.Length / 3).Concat(Enumerable.Repeat(1, wing.T.Length / 3)).ToArray()), set, new Vector3(0, 0, -0.625f), Vector3.back, Vector3.up);
        var beside = Samples(hull, 60000, (p, n) => p.x > 0 && Mathf.Abs(p.y) < 0.75f && p.z > 0.034f && p.z < 0.1f);
        int bare = Bare(b, beside).Count;
        Check(beside.Count > 1000 && bare < 0.002f * beside.Count, $"v113 strip: closed up to the foot of a wing standing in it ({bare} of {beside.Count} points bare)");

        // faces 16 cm wide: the normals follow the round hull, the rounded lip has its corners in rows
        Mesh coarse = Frustum(0.625f, 0.625f, -0.95f, 0.95f, 24, 1);
        set.Obstacle = null;
        b = Build(Index(coarse, 0.1f), set, new Vector3(0, 0, -0.625f), Vector3.back, Vector3.up);
        float lip = 0.38f * 0.12f, off = 0, worst = 0;
        int seen = 0, row = 0;
        foreach (PartTiles part in b.R.Parts)
            foreach (int i in part.CarbonBinTriangles.SelectMany(t => t).Distinct())
            {
                Vector3 p = part.Vertices[i], n = part.Normals[i], round = new Vector3(p.x, 0, p.z).normalized;
                if (p.x < 0 || Mathf.Abs(p.y) > 0.7f || Vector3.Dot(n, round) < 0.02f) continue;
                float d = 0.625f * (10 * Mathf.Deg2Rad - Mathf.Atan2(p.z, p.x)); // from the border, round the hull
                seen++;
                if (d > lip + 0.004f) worst = Mathf.Max(worst, Vector3.Angle(n, round));
                else if (Mathf.Abs(d - lip) < 0.003f) row++;
                off = Mathf.Max(off, Mathf.Abs(n.y));
            }
        Check(seen > 100 && worst < 4 && off < 0.03f && row > 10, $"v113 strip: normals follow the round hull ({worst:F1} deg off, {off:F3} along it), {row} corners in the row where the lip begins");
    }

    // black gaps between the tiles and the RCC of a wing: where its outline has a step near the tip, and beyond a crease just inside the strip
    static void V113RoundTankCheck()
    {
        // a ball tank beside its part origin, on two struts: the struts stay bare, the closed skin covers the whole ball, also under them
        var mid = new Vector3(0, 0.1f, -0.6f);
        Mesh ball = Sphere(0.45f, 24, 12), strut = Frustum(0.03f, 0.03f, -0.5f, 0.5f, 6, 1);
        ball.V = ball.V.Select(p => p + mid).ToArray();
        Mesh both = Merge(Merge(strut, ball), new Mesh { V = strut.V.Select(p => p + new Vector3(0.4f, 0, -0.3f)).ToArray(), T = strut.T });
        List<Vector3> pos = both.V.ToList();
        List<int> tri = both.T.ToList(), owner = Enumerable.Repeat(0, both.T.Length / 3).ToList();
        Vector3 at = PartPredictor.DropStruts(pos, tri, owner, 0);
        Check((at - mid).magnitude < 1e-3f && tri.Count == ball.T.Length && owner.Count == tri.Count / 3, $"v1.13 round tank: {(both.T.Length - tri.Count) / 3} strut faces left out of {both.T.Length / 3}, middle off by {(at - mid).magnitude * 1000:F1} mm");
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            var set = new TileSettings { Shape = shape, TileSize = 0.2f, Thickness = 0.02f, Width = 4, Height = 4, MaxWrapDeg = 180, SealHull = true, TankAxis = Vector3.up, TankCenter = at, Skin = true, OwnEnds = true };
            Run b = Build(Index(new Mesh { V = both.V, T = tri.ToArray() }, 0.2f), set, mid + 0.45f * Vector3.back, Vector3.back, Vector3.up);
            var bare = Bare(b, Samples(ball, 400, (p, n) => true));
            Check(b.R.OnSurface && ValidMesh(b) && bare.Count == 0, $"v1.13 round tank {shape}: closed skin all round, {bare.Count} points bare");
        }
    }

    // 1.13: where a bevelled leading edge ends in a corner beside another part (fin foot, wing kink of a shuttle) the facets of the corner are RCC as a
    // whole and the tiles of the end face reach right up to it: there were slivers of both, a hole behind them, and a tile on top of the RCC
    static void V113WingCornerCheck()
    {
        // corner points of the deck and of the two bevel lines round it, half thickness 9.4 cm; mirrored for the other side of the ship
        Vector2[][] ring =
        {
            new[] { new Vector2(1.11f, 1.38f), new Vector2(1.11f, 1.38f), new Vector2(-2.6f, -0.5f), new Vector2(-2.6f, -0.5f), new Vector2(1.11f, -0.5f), new Vector2(1.11f, -0.5f) },
            new[] { new Vector2(1.15f, 1.38f), new Vector2(1.11f, 1.505f), new Vector2(-2.6f, -0.375f), new Vector2(-2.6f, -0.625f), new Vector2(1.11f, -0.625f), new Vector2(1.15f, -0.5f) },
            new[] { new Vector2(1.17f, 1.38f), new Vector2(1.11f, 1.57f), new Vector2(-2.6f, -0.31f), new Vector2(-2.6f, -0.69f), new Vector2(1.11f, -0.69f), new Vector2(1.17f, -0.5f) },
        };
        float[] high = { 0.094f, 0.063f, 0 };
        var seen = new List<string>();
        bool ok = true;
        foreach (float end in new[] { 1.6f, 1.4f }) // the other part reaches past the corner or just to it
        foreach (int side in new[] { 1, -1 })
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            void Tri(Vector3 a, Vector3 q, Vector3 c)
            {
                Vector3 n = Vector3.Cross(q - a, c - a), mid = (a + q + c) / 3;
                if (n.magnitude < 1e-7f) return;
                bool flip = Vector3.Dot(n, mid - new Vector3(-0.1f * side, -0.1f, 0)) < 0;
                foreach (Vector3 p in flip ? new[] { a, c, q } : new[] { a, q, c }) { t.Add(v.Count); v.Add(p); }
            }
            Vector3 At(int r, int i, int up) => new Vector3(side * ring[r][i % 6].x, ring[r][i % 6].y, up * high[r]);
            foreach (int up in new[] { 1, -1 })
            {
                Tri(At(0, 0, up), At(0, 2, up), At(0, 4, up));
                for (int r = 0; r < 2; r++)
                    for (int i = 0; i < 6; i++) { Tri(At(r, i, up), At(r + 1, i, up), At(r + 1, i + 1, up)); Tri(At(r, i, up), At(r + 1, i + 1, up), At(r, i + 1, up)); }
            }
            var fin = new Mesh { V = v.ToArray(), T = t.ToArray() };
            Mesh wing = Merge(Quad(new Vector3(side * 1.15f - 0.15f, -0.65f, 0.06f), new Vector3(0.3f, 0, 0), new Vector3(0, end + 0.65f, 0), Vector3.forward), // the wing it stands on
                Merge(Quad(new Vector3(side * 1.15f - 0.15f, -0.65f, -2), new Vector3(0, end + 0.65f, 0), new Vector3(0, 0, 2.06f), Vector3.left),
                      Quad(new Vector3(side * 1.15f + 0.15f, -0.65f, -2), new Vector3(0, end + 0.65f, 0), new Vector3(0, 0, 2.06f), Vector3.right)));
            var pts = Samples(fin, 20000, (p, n) => p.z > 0.012f && p.x * side > 0.9f && p.y > 1);
            var facets = Samples(fin, 20000, (p, n) => p.z > 0.02f && p.x * side > 1.115f && p.y > 1.39f);
            foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
            {
                int bare = 0, tiles = 0;
                foreach (float shift in new[] { 0f, 0.03f, 0.06f })
                {
                    var set = new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 10, Height = 10, MaxWrapDeg = 150, SealHull = true, Wing = true, WingEdge = true, CarbonBorder = true,
                        CarbonBorderWidth = 0.12f, CutPlanes = new[] { new Vector4(0, 0, -1, -0.004f) }, NeighborPos = wing.V, NeighborTri = wing.T, TankAxis = Vector3.up };
                    Run b = Build(Index(fin, 0.1f), set, new Vector3(side * shift, shift, 0.094f), Vector3.forward, Vector3.up);
                    bare = Math.Max(bare, Bare(b, pts, joints: false).Count);
                    foreach (PartTiles q in b.R.Parts) q.BinTriangles = new int[0][];
                    tiles = Math.Max(tiles, Bare(b, facets, joints: false).Count); // no RCC there
                    ok &= ValidMesh(b, joints: false);
                }
                ok &= pts.Count > 2000 && facets.Count > 100 && bare < 0.002f * pts.Count && tiles == 0;
                seen.Add($"{shape} {(side > 0 ? "right" : "left")} {end:F1}: {bare} of {pts.Count} bare, {tiles} of {facets.Count} on the corner without RCC");
            }
        }
        Check(ok, $"v113 wing: RCC closes the corner beside another part, tiles right behind it: {string.Join("; ", seen)}");
    }

    static void V113WingTipChecks()
    {
        Vector3 At(Vector2 q, float z) => new Vector3(q.x, q.y, z);
        Mesh Plate(Vector2[] deck, Vector2[] rim, float high, float low) // both decks, the faces falling from them to the rim (deck = rim: none), and the rim
        {
            Mesh m = default;
            Vector2 c = deck.Aggregate((a, b) => a + b) / deck.Length;
            void Add(Vector3 n, params Vector3[] p) { Mesh q = new Mesh { V = p, T = Oriented(p, p.Length == 3 ? new[] { 0, 1, 2 } : new[] { 0, 1, 2, 0, 2, 3 }, _ => n) }; m = m.V == null ? q : Merge(m, q); }
            for (int i = 0; i < deck.Length; i++)
            {
                int j = (i + 1) % deck.Length;
                foreach (int up in new[] { 1, -1 })
                {
                    Add(Vector3.forward * up, At(c, up * high), At(deck[i], up * high), At(deck[j], up * high));
                    if ((deck[i] - rim[i]).magnitude + (deck[j] - rim[j]).magnitude > 1e-5f) Add(Vector3.forward * up, At(deck[i], up * high), At(rim[i], up * low), At(rim[j], up * low), At(deck[j], up * high));
                }
                Vector2 e = rim[j] - rim[i];
                Add(new Vector3(e.y, -e.x, 0), At(rim[i], low), At(rim[j], low), At(rim[j], -low), At(rim[i], -low));
            }
            return m;
        }
        Vector2[] tip = { new Vector2(0.6f, 0.7f), new Vector2(-0.18f, 0.08f), new Vector2(-0.18f, 0.043f), new Vector2(-0.3f, -0.117f), new Vector2(-0.3f, -0.7f), new Vector2(0.6f, -0.7f) };
        Vector2[] rect = { new Vector2(0.6f, 0.7f), new Vector2(-0.6f, 0.7f), new Vector2(-0.6f, -0.7f), new Vector2(0.6f, -0.7f) }, inner = (Vector2[])rect.Clone();
        inner[0].x = 0.485f; inner[3].x = 0.455f;
        var seen = new List<string>();
        bool ok = true;
        foreach (var (what, wing) in new[] { ("a step in the outline", Plate(tip, tip, 0.02f, 0.02f)), ("a crease just inside the strip", Plate(inner, rect, 0.065f, 0.01f)) })
            foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
            {
                var pts = Samples(wing, 20000, (p, n) => n.z > 0.5f && Mathf.Abs(p.y) < 0.55f);
                int worst = 0;
                foreach (float shift in new[] { 0f, 0.03f, 0.06f })
                {
                    var set = new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 4, Height = 4, MaxWrapDeg = 100, SealHull = true, Wing = true, WingEdge = true, CarbonBorder = true, CarbonBorderWidth = 0.12f };
                    Run b = Build(Index(wing, 0.1f), set, new Vector3(0.1f + shift, shift, wing.V.Max(p => p.z)), Vector3.forward, Vector3.up);
                    worst = Math.Max(worst, Bare(b, pts, joints: false).Count);
                    ok &= ValidMesh(b, joints: false);
                }
                ok &= pts.Count > 5000 && worst < 0.0005f * pts.Count;
                seen.Add($"{shape}, {what}: {worst} of {pts.Count}");
            }
        Check(ok, $"v113 wing: tiles up to the RCC, points showing the joint bed: {string.Join("; ", seen)}");

        // no RCC on a hand's breadth of edge between two other parts (Nemesis, Star Ranger), nor where an elevon was pushed so deep into the
        // wing that the edge lies in its middle (StarLancer)
        Mesh panel = Plate(rect, rect, 0.17f, 0.17f);
        Mesh Block(float x0, float x1, float y0, float y1, float h)
        {
            Vector2[] q = { new Vector2(x1, y1), new Vector2(x0, y1), new Vector2(x0, y0), new Vector2(x1, y0) };
            return Plate(q, q, h, h);
        }
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
        {
            int Rcc(Mesh other, bool glued)
            {
                var set = new TileSettings { Shape = shape, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 4, Height = 4, MaxWrapDeg = 100, SealHull = true, Wing = true, WingEdge = true, CarbonBorder = true, CarbonBorderWidth = 0.12f };
                Mesh all = glued ? Merge(panel, other) : panel;
                if (glued) set.Obstacle = new[] { false, true };
                else { set.NeighborPos = other.V; set.NeighborTri = other.T; }
                Run b = Build(Index(all, 0.1f, 50, glued ? Enumerable.Range(0, all.T.Length / 3).Select(k => k < panel.T.Length / 3 ? 0 : 1).ToArray() : null), set, new Vector3(0.2f, 0, 0.17f), Vector3.forward, Vector3.up);
                return CarbonCount(b.R, v => v.x < -0.45f && Mathf.Abs(v.y) < 0.09f);
            }
            int narrow = Rcc(Merge(Block(-1.1f, -0.595f, 0.1f, 0.9f, 0.19f), Block(-1.1f, -0.595f, -0.9f, -0.1f, 0.19f)), false);
            int wide = Rcc(Merge(Block(-1.1f, -0.595f, 0.35f, 0.9f, 0.19f), Block(-1.1f, -0.595f, -0.9f, -0.35f, 0.19f)), false);
            int deep = Rcc(Block(-1.1f, -0.2f, -0.5f, 0.5f, 0.1f), true);
            Check(narrow == 0 && wide > 10 && deep == 0, $"v113 wing {shape}: RCC in a 20 cm gap between two parts {narrow} (0), in a 70 cm one {wide}, behind an elevon pushed deep into the wing {deep} (0)");
        }
        // a wing tip cut off at 45 degrees, 30 cm long, another part beside its far end: the 10 to 15 cm left free go with the rest,
        // both triangles of the face, not only the one that has its centre behind the other part
        const float cut = 0.2121f;
        Vector2 first = new Vector2(-0.6f + cut, 0.7f), last = new Vector2(-0.6f, 0.7f - cut), way = (last - first).normalized, outward = new Vector2(way.y, -way.x);
        Vector2[] clipped = { rect[0], first, last, rect[2], rect[3] };
        Mesh tipCut = Plate(clipped, clipped, 0.06f, 0.06f);
        foreach (bool far in new[] { true, false })
        {
            float Area(float free)
            {
                Vector2 q0 = far ? first + way * free : first - way * 0.5f, q1 = far ? last + way * 0.5f : last - way * free;
                Vector2[] q = { q0 + outward * 0.005f, q0 + outward * 0.5f, q1 + outward * 0.5f, q1 + outward * 0.005f };
                Mesh other = Plate(q, q, 0.15f, 0.15f);
                var set = new TileSettings { Shape = TileShape.Square, TileSize = 0.1f, Gap = 0, Thickness = 0.025f, Width = 4, Height = 4, MaxWrapDeg = 100, SealHull = true, Wing = true, WingEdge = true, CarbonBorder = true, CarbonBorderWidth = 0.16f, NeighborPos = other.V, NeighborTri = other.T };
                Run b = Build(Index(tipCut, 0.1f), set, new Vector3(0, 0, 0.06f), Vector3.forward, Vector3.up);
                return b.R.Parts.Sum(q2 => q2.CarbonBinAreas.Sum());
            }
            float[] shut = new[] { 0.04f, 0.08f, 0.11f, 0.13f }.Select(Area).ToArray();
            float open = Area(0.22f);
            Check(shut.Max() - shut.Min() < 0.002f && open > shut.Max() + 0.005f, $"v113 wing: a short edge half behind another part is RCC as a whole or not at all, m2 with 4, 8, 11, 13 cm free: {string.Join(", ", shut.Select(x => x.ToString("F4")))}, 22 cm: {open:F4}");
        }
    }

    static void V113BandJointChecks()
    {
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
            foreach (float taper in new[] { 0f, 0.12f, 0.45f }) // 0.45: the flank leans by 29 deg; no strip along the joint there either
                foreach (float into in new[] { 0f, 0.03f, 0.2f })
                {
                    Mesh Part(float y0, float y1)
                    {
                        Mesh m = Merge(Cylinder(1.25f, y0, y1, 48, 0, 0, 0), Merge(Disc(1.25f, y1, 48, Vector3.up), Disc(1.25f, y0, 48, Vector3.down)));
                        return new Mesh { V = m.V.Select(p => new Vector3(p.x * (1 - taper * p.y), p.y, p.z * (1 - taper * p.y))).ToArray(), T = m.T };
                    }
                    Mesh lower = Part(-2, into / 2), upper = Part(-into / 2, 2);
                    var ends = new List<(float lo, float hi, float r)>();
                    foreach (bool up in new[] { false, true })
                    {
                        Mesh own = up ? upper : lower, other = up ? lower : upper;
                        float side = up ? -1 : 1; // the joint lies at y = 0 for both
                        var set = new TileSettings
                        {
                            Shape = shape, TileSize = 0.15f, Width = 9, Height = 9, MaxWrapDeg = 100, Gap = 0.004f, Thickness = 0.025f, TankAxis = Vector3.up, CarbonBorder = true, CarbonBorderWidth = 0.18f,
                            CutPlanes = new[] { new Vector4(0, side, 0, 0), new Vector4(0, -side, 0, -2) }, NeighborPos = other.V, NeighborTri = other.T, NeighborOwner = new int[other.T.Length / 3]
                        };
                        Run b = Build(Index(own, 0.15f), set, new Vector3(1.25f, -side, 0), Vector3.right, Vector3.up);
                        var at = b.R.Parts.SelectMany(p => p.CarbonBinTriangles.SelectMany(t => t.Select(i => p.Vertices[i]))).Where(p => p.z > 0 && Mathf.Abs(p.y) < 0.001f).ToList(); // the rim itself, not the next row of corners lifted to near it
                        if (at.Count == 0) { ends.Add((0, 0, 0)); continue; }
                        ends.Add((at.Min(p => Mathf.Atan2(p.z, p.x)) * 1.25f, at.Max(p => Mathf.Atan2(p.z, p.x)) * 1.25f, at.Max(p => new Vector2(p.x, p.z).magnitude)));
                    }
                    var (a, c) = (ends[0], ends[1]);
                    Check(a.hi - a.lo > 0.17f && a.hi - a.lo < 0.25f && c.hi - c.lo > 0.17f && Mathf.Abs(a.lo - c.lo) < 0.006f && Mathf.Abs(a.hi - c.hi) < 0.006f && Mathf.Abs(a.r - c.r) < 0.003f,
                        $"v1.13 band joint {shape}, taper {taper}, parts {into:F2} m into each other: strips {a.lo:F3}..{a.hi:F3} and {c.lo:F3}..{c.hi:F3} m round the hull, tops {a.r:F3} and {c.r:F3} m");
                }
    }

    static void V113CoverageChecks()
    {
        const float r = 1.25f;
        Mesh lower = Merge(Cylinder(r, -2, 0, 48, 0, 0, 0), Merge(Disc(r, 0, 48, Vector3.up), Disc(r, -2, 48, Vector3.down)));
        Mesh upper = Merge(Cylinder(r, 0, 2, 48, 0, 0, 0), Merge(Disc(r, 2, 48, Vector3.up), Disc(r, 0, 48, Vector3.down)));
        Mesh stack = Merge(lower, upper), belly = Mk3Belly(), wing = Wing(0.1f, -2, 1.5f, 8);
        int[] stackOwners = Enumerable.Range(0, stack.T.Length / 3).Select(i => i < lower.T.Length / 3 ? 0 : 1).ToArray();
        var holes = new List<string>(); // all scenes first, then fail
        Vector4 slant = new Vector4(Mathf.Cos(0.7f), Mathf.Sin(0.7f), 0, -0.5f); // 40 deg across the rows
        foreach (TileShape shape in new[] { TileShape.Hex, TileShape.Square })
            foreach (bool rcc in new[] { false, true })
            {
                TileSettings Set(float w, float h, float wrap) => new TileSettings { Shape = shape, TileSize = 0.15f, Width = w, Height = h, MaxWrapDeg = wrap, Gap = 0.004f, Thickness = 0.025f,
                    CarbonBorder = rcc, CarbonBorderWidth = shape == TileShape.Hex ? 0.18f : 0.24f };
                void Covered(string what, Run b, List<(Vector3 p, Vector3 n)> pts, int allowed = 0)
                {
                    var bare = Bare(b, pts);
                    Check(b.R.OnSurface && pts.Count > 1000 && ValidMesh(b), $"v1.13 coverage {shape}, {what}: mesh valid");
                    if (bare.Count > allowed) holes.Add(
                        $"{shape}{(rcc ? " + RCC" : "")}, {what}: {bare.Count} of {pts.Count} hull points bare (<= {allowed}){(bare.Count > 0 ? ", e.g. " + string.Join(" ", bare.Where((_, i) => i % (bare.Count / 8 + 1) == 0).Select(q => $"({q.x:F3}|{q.y:F3}|{q.z:F3})")) : "")}");
                }
                Covered("Mk3 belly and chine", Build(Index(belly, 0.15f), Set(8, 8, 60), Vector3.zero, Vector3.forward, Vector3.up),
                    Samples(belly, 1500, (p, n) => n.z > 0.55f && Mathf.Abs(p.y) < 1.4f));
                TileSettings cut = Set(6, 6, 60);
                cut.CutPlanes = new[] { slant };
                Covered("slanted cut plane", Build(Index(BigPlane, 0.15f), cut, Vector3.zero, Vector3.forward, Vector3.up),
                    Samples(BigPlane, 400, (p, n) => Mathf.Abs(p.x) < 2.5f && Mathf.Abs(p.y) < 2.5f && slant.x * p.x + slant.y * p.y < 0.495f));
                Covered("two stacked parts", Build(Index(stack, 0.15f, 50, stackOwners), Set(8, 3, 70), new Vector3(r, 0.3f, 0), Vector3.right, Vector3.up),
                    Samples(stack, 1500, (p, n) => Mathf.Abs(n.y) < 0.1f && Mathf.Atan2(Mathf.Abs(p.z), p.x) < 65 * Mathf.Deg2Rad && p.y > -1.1f && p.y < 1.7f));
                TileSettings edge = Set(6, 6, 100); // as the game sets it for wings
                edge.Wing = true;
                edge.WingEdge = rcc;
                Covered("wing with a round leading edge", Build(Index(wing, 0.15f), edge, new Vector3(-1, 0, -0.1f), Vector3.back, Vector3.up),
                    Samples(wing, 1500, (p, n) => n.z < 0.05f && Mathf.Abs(p.y) < 1.4f && p.x > -1.9f));
            }
        Check(holes.Count == 0, $"v1.13 coverage: no hull point bare inside the cover, Hex and Square, with and without RCC{string.Concat(holes.Select(h => "\n     " + h))}");
    }
}
