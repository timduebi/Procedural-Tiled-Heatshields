using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AblatorDecals
{
    public struct PartTraits
    {
        public bool IsLifting, IsControlSurface, IsCommand, IsCargoBay, IsIntake, IsDocking, IsAeroCategory, Moves;
        public bool Tank;           // holds a resource that weighs something, no engine
        public int Crew, StackNodes;
        // 1.13: a ball or capsule tank hung on a hull (Stratus-V, xenon, Dumpling, Baguette, radial ore): curved too tightly both ways
        // for stiff tiles, so it gets the closed skin of landing gear, as real craft put a blanket over such a hump
        public bool RoundTank => Tank && StackNodes == 0 && Crew == 0 && !IsLifting && !IsIntake && !IsCommand && !IsDocking;
    }

    // 1.13: the hull seen along and around its axis (PartPredictor.Shape), measured, never by name
    public sealed class HullShape
    {
        public bool Round;           // a revolved skin fits: "Smooth cylinder" can be chosen by hand
        public bool Barrel;          // it is also the better choice: "Auto"
        public string Why = "";      // why not Barrel: open | small | outline | tapered | recessed | bulge | moving
        public Vector3 Center;       // on the hull's own axis (part origin, or the fitted centre of an off-axis model)
        public float Radius, Length; // m, median radius of the skin
        public float Around;         // share of the skin with hull anywhere behind it
        public float Lobes;          // strongest 2..12-fold wave of the outline seen along the axis (worse half), share of Radius
        public float Recessed;       // share of the wall deeper than 3 % (min. 1.5 cm) under the skin
        public float Bulge;          // degrees round the axis: widest thing standing more than 4 cm out, on half the length or more
        public float Straight;       // share of the length within 3 % of Radius
        public float Narrow;         // narrowest radius / Radius: domed or pointed ends
        public SurfaceIndex.SmoothHullResult Skin;
    }

    // 1.12.2: defaults a decal predicts on a new parent. 1.13: these are what "Auto" means, decided again whenever the hull changes
    public static class PartPredictor
    {
        // the player's choices, as saved with the craft
        public const string Auto = "Auto", Cylinder = "Cylinder", Exact = "Exact", On = "On", Off = "Off";
        public static readonly string[] HullForms = { Auto, Cylinder, Exact }, RccModes = { Auto, On, Off };

        // the saved text as one of the choices; null: missing or unreadable
        public static string Option(string saved, string[] options) => Array.Find(options, o => string.Equals(o, saved?.Trim(), StringComparison.OrdinalIgnoreCase));

        // A craft from before 1.13 stores only on / off. Same as Auto's answer: Auto. Different: it can only be the player's choice (the
        // wing rule is unchanged for these parts), so it stays, with a hint. Nothing stored (before 1.12.1) or unreadable: Auto.
        public static string RccMode(string saved, bool stored, bool on, bool auto) =>
            Option(saved, RccModes) ?? (stored && on != auto ? on ? On : Off : Auto);

        // Limits from side-by-side renderings of the stock, ReStock and mod parts (tools/Preview --decide lists every part)
        public const float MinAround = 0.8f, MaxLobes = 0.011f, MaxLobesMetres = 0.01f, MaxRecessed = 0.3f, MaxBulge = 40f, MinStraight = 0.55f, MinNarrow = 0.8f;

        // Smooth cylinder or exact mesh? The revolved skin (SurfaceIndex.BuildSmoothHull, the very one the tiles would lie on) is
        // compared with a depth map of the hull: outermost radius on 5 cm rows x 3 deg, sliced exactly (long wall faces have
        // vertices only at their ends). Moving parts (owner != 0) do not count. Worker thread, 1..15 ms.
        public static HullShape Shape(Vector3[] pos, int[] tri, int[] owner, Vector3 axis, Vector3 center, bool moving = false)
        {
            HullShape h = Measure(pos, tri, owner, axis.normalized, center);
            if (!h.Round && FitCenter(pos, tri, owner, axis.normalized, center, out Vector3 own))
            {
                HullShape o = Measure(pos, tri, owner, axis.normalized, own);
                if (o.Round) h = o;
            }
            if (moving && h.Barrel) { h.Barrel = false; h.Why = "moving"; } // flaps, doors, centrifuges, inflatables: tiles follow the real mesh
            return h;
        }

        // 1.13: a RoundTank's struts, bands and screw lid stay bare: of the triangles from `from` on only the body is left (the welded
        // piece with the largest volume). The struts hid parts of the ball from its skin and tore the pattern.
        // Gives the middle of the body: it hangs beside its part origin.
        public static Vector3 DropStruts(List<Vector3> pos, List<int> tri, List<int> owner, int from)
        {
            var ids = new Dictionary<(int, int, int), int>();
            var up = new List<int>();
            int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            int Weld(Vector3 p)
            {
                var key = (Mathf.RoundToInt(p.x * 5000f), Mathf.RoundToInt(p.y * 5000f), Mathf.RoundToInt(p.z * 5000f));
                if (!ids.TryGetValue(key, out int id)) { ids[key] = id = up.Count; up.Add(id); }
                return id;
            }
            var piece = new List<int>();
            for (int i = from; i + 2 < tri.Count; i += 3)
            {
                int a = Root(Weld(pos[tri[i]])), b = Root(Weld(pos[tri[i + 1]])), c = Root(Weld(pos[tri[i + 2]]));
                up[Root(b)] = Root(a); up[Root(c)] = Root(a);
                piece.Add(a);
            }
            if (piece.Count == 0) return Vector3.zero;
            var volume = new Dictionary<int, float>();
            for (int k = 0; k < piece.Count; k++)
            {
                int r = piece[k] = Root(piece[k]), i = from + 3 * k;
                Vector3 o = pos[tri[from]];
                volume[r] = (volume.TryGetValue(r, out float v) ? v : 0f) + Vector3.Dot(pos[tri[i]] - o, Vector3.Cross(pos[tri[i + 1]] - o, pos[tri[i + 2]] - o));
            }
            int body = volume.OrderByDescending(v => Mathf.Abs(v.Value)).First().Key;
            var box = new Bounds(pos[tri[from + 3 * piece.IndexOf(body)]], Vector3.zero);
            for (int k = piece.Count - 1; k >= 0; k--)
            {
                int i = from + 3 * k;
                if (piece[k] == body) for (int j = 0; j < 3; j++) box.Encapsulate(pos[tri[i + j]]);
                else { tri.RemoveRange(i, 3); owner.RemoveAt(i / 3); }
            }
            return box.center;
        }

        private static HullShape Measure(Vector3[] pos, int[] tri, int[] owner, Vector3 axis, Vector3 center)
        {
            const int na = 120;
            var h = new HullShape { Center = center };
            Vector3 e1 = Vector3.Cross(axis, Mathf.Abs(axis.x) < 0.9f ? Vector3.right : Vector3.up).normalized, e2 = Vector3.Cross(axis, e1);
            var side = new List<int>();
            float lo = float.MaxValue, hi = float.MinValue, far = 0f;
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                if (owner != null && i / 3 < owner.Length && owner[i / 3] != 0) continue;
                Vector3 n = Vector3.Cross(pos[tri[i + 1]] - pos[tri[i]], pos[tri[i + 2]] - pos[tri[i]]);
                if (n.sqrMagnitude < 1e-24f || Mathf.Abs(Vector3.Dot(n.normalized, axis)) > 0.92f) continue; // stack caps, as BuildSmoothHull
                side.Add(i);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 d = pos[tri[i + k]] - center;
                    float y = Vector3.Dot(d, axis);
                    lo = Mathf.Min(lo, y);
                    hi = Mathf.Max(hi, y);
                    far = Mathf.Max(far, (d - y * axis).magnitude);
                }
            }
            h.Length = side.Count > 0 ? hi - lo : 0f;
            h.Skin = SurfaceIndex.BuildSmoothHull(pos, tri, owner, 0, axis, center, true);
            if (h.Skin == null) { h.Why = h.Length < 0.10f || far < 0.15f ? "small" : "open"; return h; }
            lo = h.Skin.SliceY[0];
            h.Length = h.Skin.SliceY[h.Skin.SliceY.Length - 1] - lo;

            int ny = Mathf.Clamp(Mathf.CeilToInt(h.Length / 0.05f), 12, 100);
            float ds = h.Length / ny, step = 2f * Mathf.PI / na;
            var r = new float[ny, na];
            var q = new Vector3[3]; // (x, height, z) around the axis
            foreach (int i in side)
            {
                for (int k = 0; k < 3; k++) { Vector3 d = pos[tri[i + k]] - center; q[k] = new Vector3(Vector3.Dot(d, e1), Vector3.Dot(d, axis), Vector3.Dot(d, e2)); }
                int i0 = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(q[0].y, Mathf.Min(q[1].y, q[2].y)) - lo) / ds - 0.5f));
                int i1 = Mathf.Min(ny - 1, Mathf.FloorToInt((Mathf.Max(q[0].y, Mathf.Max(q[1].y, q[2].y)) - lo) / ds - 0.5f));
                for (int row = i0; row <= i1; row++)
                {
                    float y = lo + (row + 0.5f) * ds;
                    Vector3 s0 = default, s1 = default;
                    int found = 0;
                    for (int k = 0; k < 3 && found < 2; k++)
                    {
                        Vector3 a = q[k], b = q[(k + 1) % 3];
                        if ((a.y - y) * (b.y - y) > 0 || a.y == b.y) continue;
                        Vector3 p = a + (b - a) * ((y - a.y) / (b.y - a.y));
                        if (found++ == 0) s0 = p; else s1 = p;
                    }
                    if (found < 2) continue;
                    float a0 = Mathf.Atan2(s0.z, s0.x), da = Mathf.Atan2(s1.z, s1.x) - a0;
                    if (da > Mathf.PI) da -= 2f * Mathf.PI;
                    if (da < -Mathf.PI) da += 2f * Mathf.PI;
                    Vector3 e = s1 - s0;
                    for (int j = Mathf.CeilToInt(Mathf.Min(a0, a0 + da) / step); j * step <= Mathf.Max(a0, a0 + da); j++)
                    {
                        float x = Mathf.Cos(j * step), z = Mathf.Sin(j * step), den = x * e.z - z * e.x;
                        float hit = Mathf.Abs(den) < 1e-6f ? Mathf.Max(s0.magnitude, s1.magnitude) : (s0.x * e.z - s0.z * e.x) / den;
                        int az = (j % na + na) % na;
                        if (hit > r[row, az]) r[row, az] = hit;
                    }
                }
            }

            var env = new float[ny];
            for (int row = 0, k = 0; row < ny; row++)
            {
                float y = lo + (row + 0.5f) * ds;
                while (k + 2 < h.Skin.SliceY.Length && h.Skin.SliceY[k + 1] < y) k++;
                env[row] = Mathf.Lerp(h.Skin.Radius[k], h.Skin.Radius[k + 1], (y - h.Skin.SliceY[k]) / Mathf.Max(1e-5f, h.Skin.SliceY[k + 1] - h.Skin.SliceY[k]));
            }
            var sorted = (float[])env.Clone();
            Array.Sort(sorted);
            h.Radius = sorted[ny / 2];
            h.Narrow = sorted[0] / h.Radius;

            // corrugations and gaps between ribs up to 16 cm are wall (closing around the axis)
            int w = Mathf.Clamp(Mathf.RoundToInt(0.08f / h.Radius / step), 0, 10);
            float[,] wall = Spread(Spread(r, w, 1f), w, -1f);
            int cells = 0, recessed = 0, straight = 0;
            float tol = Mathf.Max(0.015f, 0.03f * h.Radius);
            var runs = new int[ny];
            for (int row = 0; row < ny; row++)
            {
                if (Mathf.Abs(env[row] - h.Radius) <= 0.03f * h.Radius) straight++;
                for (int j = 0; j < na; j++)
                {
                    if (wall[row, j] <= 0f) continue;
                    cells++;
                    if (wall[row, j] < env[row] - tol) recessed++;
                }
                for (int j = 0, run = 0; j < 2 * na; j++) // twice round: a run over the seam
                {
                    run = wall[row, j % na] > env[row] + 0.04f ? run + 1 : 0;
                    runs[row] = Mathf.Max(runs[row], Mathf.Min(run, na));
                }
            }
            Array.Sort(runs);
            h.Around = (float)cells / (ny * na);
            h.Recessed = (float)recessed / Mathf.Max(1, cells);
            h.Straight = (float)straight / ny;
            h.Bulge = runs[ny / 2] * 360f / na;
            // The outline of either half (an adapter is round at one end only): windows and bays hide behind the hull in front of
            // them, and what stands out gets its own skin, so it counts no more than the skin's own tolerance
            var outline = new float[na];
            var column = new List<float>(ny);
            for (int half = 0; half < 2; half++)
            {
                for (int j = 0; j < na; j++)
                {
                    column.Clear();
                    for (int row = half * ny / 2; row < (half + 1) * ny / 2; row++)
                        if (wall[row, j] > 0f) column.Add(Mathf.Clamp(wall[row, j] / env[row] - 1f, -0.05f, 0.015f / env[row]));
                    column.Sort();
                    outline[j] = column.Count > 0 ? column[(int)(0.85f * (column.Count - 1))] : 0f;
                }
                for (int k = 2; k <= 12; k++)
                {
                    float re = 0f, im = 0f;
                    for (int j = 0; j < na; j++) { re += outline[j] * Mathf.Cos(k * j * step); im += outline[j] * Mathf.Sin(k * j * step); }
                    h.Lobes = Mathf.Max(h.Lobes, 2f * Mathf.Sqrt(re * re + im * im) / na);
                }
            }

            if (h.Around < MinAround) h.Why = "open";
            else if (h.Lobes > MaxLobes && h.Lobes * h.Radius > MaxLobesMetres) h.Why = "outline"; // oval, box, octagon, Mk2 / Mk3
            else h.Round = true;
            if (!h.Round) return h;
            // cones, adapters, domed tanks; pipes above an engine shroud (a narrow end on < 10 % of the length) do not make it one
            if (h.Straight < MinStraight || h.Narrow < MinNarrow && h.Straight < 0.9f) h.Why = "tapered";
            else if (h.Recessed > MaxRecessed) h.Why = "recessed";
            else if (h.Bulge > MaxBulge) h.Why = "bulge"; // cockpit or intake fairing: wide enough for tiles of its own
            else h.Barrel = true;
            return h;
        }

        // running maximum (sign 1) or minimum (sign -1) over +-w azimuth steps
        private static float[,] Spread(float[,] m, int w, float sign)
        {
            int ny = m.GetLength(0), na = m.GetLength(1);
            var o = new float[ny, na];
            for (int i = 0; i < ny; i++)
                for (int j = 0; j < na; j++)
                {
                    float best = m[i, j];
                    for (int k = -w; k <= w; k++) best = sign * Mathf.Max(sign * best, sign * m[i, (j + k + na) % na]);
                    o[i, j] = best;
                }
            return o;
        }

        // Circle through the outline of a model that sits beside its part origin (radially attached barrels): outermost corner per
        // 5 deg around the middle of the bounding box, three fits, each without what lies more than 3 % off the last one (pipes).
        private static bool FitCenter(Vector3[] pos, int[] tri, int[] owner, Vector3 axis, Vector3 center, out Vector3 fitted)
        {
            fitted = center;
            Vector3 e1 = Vector3.Cross(axis, Mathf.Abs(axis.x) < 0.9f ? Vector3.right : Vector3.up).normalized, e2 = Vector3.Cross(axis, e1);
            var pts = new List<Vector2>();
            Vector2 lo = Vector2.one * float.MaxValue, hi = -lo;
            for (int i = 0; i < tri.Length; i++)
            {
                if (owner != null && i / 3 < owner.Length && owner[i / 3] != 0) continue;
                Vector3 d = pos[tri[i]] - center;
                var p = new Vector2(Vector3.Dot(d, e1), Vector3.Dot(d, e2));
                pts.Add(p);
                lo = Vector2.Min(lo, p);
                hi = Vector2.Max(hi, p);
            }
            Vector2 c = (lo + hi) / 2f;
            if (pts.Count == 0 || c.magnitude < 0.01f) return false;
            var rim = new Vector2[72];
            var used = new bool[72];
            foreach (Vector2 p in pts)
            {
                Vector2 d = p - c;
                int k = (int)((Mathf.Atan2(d.y, d.x) + Mathf.PI) / (2f * Mathf.PI) * 72f) % 72;
                if (!used[k] || d.sqrMagnitude > (rim[k] - c).sqrMagnitude) rim[k] = p;
                used[k] = true;
            }
            float radius = 0f;
            for (int pass = 0; pass < 3; pass++)
            {
                // least squares x^2 + y^2 = 2 a x + 2 b y + k around the last centre
                float n = 0, sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0, sz = 0, sxz = 0, syz = 0;
                for (int k = 0; k < 72; k++)
                {
                    Vector2 d = rim[k] - c;
                    if (!used[k] || pass > 0 && Mathf.Abs(d.magnitude - radius) > 0.03f * radius) continue;
                    float z = d.sqrMagnitude;
                    n++; sx += d.x; sy += d.y; sxx += d.x * d.x; syy += d.y * d.y; sxy += d.x * d.y; sz += z; sxz += d.x * z; syz += d.y * z;
                }
                if (n < 12) return false;
                float cxx = sxx - sx * sx / n, cyy = syy - sy * sy / n, cxy = sxy - sx * sy / n, cxz = sxz - sx * sz / n, cyz = syz - sy * sz / n;
                float det = cxx * cyy - cxy * cxy;
                if (Mathf.Abs(det) < 1e-9f) return false;
                var m = new Vector2((cxz * cyy - cyz * cxy) / det, (cyz * cxx - cxz * cxy) / det) / 2f;
                radius = Mathf.Sqrt(Mathf.Max(0f, (sz - 2f * m.x * sx - 2f * m.y * sy) / n + m.sqrMagnitude));
                c += m;
            }
            fitted = center + c.x * e1 + c.y * e2;
            return true;
        }

        // RCC border: wings, fins and strakes only (user's decision, 1.12.2), 1.13: by module and shape, not by name. A lifting part
        // without a rudder, crew, cockpit, intake, bay or port that is a thin plate; Mk2 / Mk3 bodies and heat shields lift too, but are thick.
        public static bool MayHaveWingEdge(PartTraits t) =>
            t.IsLifting && !t.IsControlSurface && !t.IsCommand && !t.IsCargoBay && !t.IsIntake && !t.IsDocking && t.Crew == 0 && (t.IsAeroCategory || t.StackNodes == 0);
        public static bool PredictCarbonBorder(PartTraits t, Vector3[] pos, int[] tri, int[] owner) => MayHaveWingEdge(t) && IsPlate(pos, tri, owner);

        // Stock wings: ratio <= 0.23, share >= 0.71; Mk2 bodies >= 0.31, heat shields share <= 0.60
        public const float MaxPlateRatio = 0.27f, MinPlateShare = 0.65f;
        public static bool IsPlate(Vector3[] pos, int[] tri, int[] owner)
        {
            Plate(pos, tri, owner, out float ratio, out float share);
            return ratio <= MaxPlateRatio && share >= MinPlateShare;
        }

        // ratio: thickness across the main face / side of a square with that face's area; share: how much of the surface faces that way
        public static void Plate(Vector3[] pos, int[] tri, int[] owner, out float ratio, out float share)
        {
            ratio = float.MaxValue;
            share = 0f;
            if (pos == null || tri == null) return;
            float xx = 0, yy = 0, zz = 0, xy = 0, xz = 0, yz = 0, area = 0;
            bool Own(int i) => owner == null || i / 3 >= owner.Length || owner[i / 3] == 0;
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                Vector3 n = Vector3.Cross(pos[tri[i + 1]] - pos[tri[i]], pos[tri[i + 2]] - pos[tri[i]]);
                float a = 0.5f * n.magnitude;
                if (a < 1e-9f || !Own(i)) continue;
                n = n.normalized;
                xx += a * n.x * n.x; yy += a * n.y * n.y; zz += a * n.z * n.z; xy += a * n.x * n.y; xz += a * n.x * n.z; yz += a * n.y * n.z;
                area += a;
            }
            if (area <= 0f) return;
            // main normal: the direction most of the surface faces (power iteration on the area-weighted normal tensor)
            Vector3 e = xx >= yy && xx >= zz ? Vector3.right : yy >= zz ? Vector3.up : Vector3.forward;
            for (int k = 0; k < 30; k++)
                e = new Vector3(xx * e.x + xy * e.y + xz * e.z, xy * e.x + yy * e.y + yz * e.z, xz * e.x + yz * e.y + zz * e.z).normalized;
            share = (e.x * (xx * e.x + xy * e.y + xz * e.z) + e.y * (xy * e.x + yy * e.y + yz * e.z) + e.z * (xz * e.x + yz * e.y + zz * e.z)) / area;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < tri.Length; i++)
            {
                if (!Own(i)) continue;
                float d = Vector3.Dot(pos[tri[i]], e);
                lo = Mathf.Min(lo, d);
                hi = Mathf.Max(hi, d);
            }
            ratio = (hi - lo) / Mathf.Sqrt(area / 2f);
        }

        // the hull itself turns, slides or unfolds (centrifuges, inflatable habitats, robotic hinges, pistons and rotors)
        public static bool Moving(string module) => module.Contains("Centrifuge") || module.Contains("DeployableHabitat") || module.StartsWith("ModuleRobotic");

#if !ABLATORDECALS_PURE
        public static PartTraits Traits(Part p)
        {
            var t = new PartTraits();
            if (p == null || p.partInfo == null) return t;
            t.Crew = p.CrewCapacity;
            t.IsAeroCategory = p.partInfo.category == PartCategories.Aero;
            t.StackNodes = p.attachNodes.Count(nd => nd.nodeType == AttachNode.NodeType.Stack);
            t.IsCargoBay = CargoBay(p, out _, out _);
            t.Tank = p.Resources.Any(r => r.info.density > 0f) && p.FindModuleImplementing<ModuleEngines>() == null;
            foreach (PartModule m in p.Modules)
            {
                if (IsWing(m)) t.IsLifting = true;
                if (IsControlSurface(m)) t.IsControlSurface = true; // also ModuleAeroSurface (airbrakes), tail fins with rudders
                if (m is ModuleCommand) t.IsCommand = true;
                if (m is ModuleResourceIntake) t.IsIntake = true;
                if (m is ModuleDockingNode) t.IsDocking = true;
                string mn = m.moduleName ?? "";
                if (Moving(mn)) t.Moves = true;
            }
            return t;
        }

        // 1.13: the stock modules or their FAR replacements (FAR removes ModuleLiftingSurface / ModuleControlSurface and
        // FARControllableSurface derives from FARWingAerodynamicModel). A control surface counts as a wing, as in stock.
        public static bool IsWing(PartModule m) => m is ModuleLiftingSurface || m.moduleName == "FARWingAerodynamicModel" ||
            m.moduleName == "FARControllableSurface" || m.moduleName == "WingProcedural";
        public static bool IsControlSurface(PartModule m) => m is ModuleControlSurface || m.moduleName == "FARControllableSurface";
        public static bool IsWing(Part p) => p != null && p.Modules.Cast<PartModule>().Any(IsWing);
        public static bool IsControlSurface(Part p) => p != null && p.Modules.Cast<PartModule>().Any(IsControlSurface);

        // 1.13: a cargo / service bay's deploy module index and closed position, from ModuleCargoBay or (FAR removes that
        // module) from the copy Patches/FAR.cfg leaves on the part. False: not a bay.
        public static bool CargoBay(Part p, out int deployModule, out float closedAt)
        {
            deployModule = -1;
            closedAt = 0;
            if (p == null) return false;
            ModuleCargoBay bay = p.FindModuleImplementing<ModuleCargoBay>();
            if (bay != null)
            {
                deployModule = bay.DeployModuleIndex;
                closedAt = bay.closedPosition;
                return true;
            }
            ConfigNode cfg = p.partInfo?.partConfig;
            if (cfg == null || !int.TryParse(cfg.GetValue("ablatorBayModule"), out deployModule)) return false;
            float.TryParse(cfg.GetValue("ablatorBayClosed"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out closedAt);
            return true;
        }

#endif
    }
}
