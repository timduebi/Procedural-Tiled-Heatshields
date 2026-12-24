using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AblatorDecals
{
    // 1.13: pointed ends of whole parts (nose cones, tail connectors), laid as on the real ones. A flooded lattice runs out of girth there and its rigid
    // tiles stood off the hull like splinters. Hexagons as on Starship: a small dome of them on the tip, then bands with a number of tiles of their own,
    // cut straight at the seam between two bands. Squares as on the X-37B: an octagon, eight trapezoids round it, then staggered rings. All of it goes
    // right round whatever the wrap; the flooded cover is cut straight across behind it like at a stack joint, and an RCC border ends there.
    public partial class TileBuilder
    {
        private sealed class Nose
        {
            public Vector4 Plane;          // the seam to the flooded cover, looking at the tip
            public Vector3 Axis, Center;   // Center: middle of the seam
            public int Owner;
            public Vector3[,] P, N;        // the hull: rows from the tip down, columns once round
            public float[] Way, R;         // per row: way from the tip along the hull, radius
            public List<float> Seams;      // ways down to the seams between bands or rings; the last one is Plane

            // the hull at a turn (0..1, 0 = the decal's side) and a way from the tip
            public Vector3 At(float turn, float way, out Vector3 n)
            {
                int i = 0, rows = Way.Length, cols = P.GetLength(1);
                while (i < rows - 2 && Way[i + 1] < way) i++;
                float v = (way - Way[i]) / Math.Max(Way[i + 1] - Way[i], 1e-6f), u = Mathf.Repeat(turn, 1) * cols;
                int j = Math.Min((int)u, cols - 1), k = (j + 1) % cols;
                u -= j;
                Vector3 Mix(Vector3[,] a) => Vector3.LerpUnclamped(Vector3.Lerp(a[i, j], a[i, k], u), Vector3.Lerp(a[i + 1, j], a[i + 1, k], u), v);
                n = Mix(N).normalized;
                return Mix(P);
            }

            // ... and above it. At the end of the nose (from half a tile, reach, before it on) the tops reach on to those of the flooded tiles, see PlaneHalf.
            public Vector3 On(float turn, float way, float h, float reach, out Vector3 n)
            {
                Vector3 p = At(turn, way, out n);
                float near = Mathf.Clamp01(1 - (Seams[Seams.Count - 1] - way) / reach), slope = Vector3.Dot(n, Axis);
                return p + n * h + Vector3.ProjectOnPlane(-Axis, n).normalized * (near * h * Mathf.Clamp((slope - 0.5f) / Mathf.Sqrt(1.0001f - slope * slope), 0, 2));
            }

            public float Radius(float way)
            {
                int i = 0;
                while (i < Way.Length - 2 && Way[i + 1] < way) i++;
                return Mathf.Lerp(R[i], R[i + 1], (way - Way[i]) / Math.Max(Way[i + 1] - Way[i], 1e-6f));
            }
        }

        private readonly List<Nose> noses = new List<Nose>();
        private bool OnNose(Vector3 p, float reach = 0) => noses.Exists(q => PlaneDistance(q.Plane, p) > reach);

        // A blunt end (more than 2.1 tiles in radius one tile behind its front: spheres, capsules, tanks) takes flooded tiles.
        private void FindNoses(int owner)
        {
            if (S.Overlay || S.Wing || HasClip || S.CeramicSideDeg > 0 || S.LimitedTank || rings || S.TankAxis.sqrMagnitude < 0.5f) return;
            var hull = new List<(Vector3 a, Vector3 b, Vector3 c, bool wrap)>();
            for (int k = 0; k < surface.TriangleSlots; k++)
                if (surface.Triangle(k, out Vector3 a, out Vector3 b, out Vector3 c, out _, out int o) && o == owner) hull.Add((a, b, c, wrapIn[k]));
            foreach (Vector3 ax in new[] { S.TankAxis.normalized, -S.TankAxis.normalized })
            {
                float Along(Vector3 p) => Vector3.Dot(p, ax);
                float end = hull.Max(t => Math.Max(Along(t.a), Math.Max(Along(t.b), Along(t.c)))), length = end - hull.Min(t => Math.Min(Along(t.a), Math.Min(Along(t.b), Along(t.c))));
                if (length < 2 * s || cuts != null && Array.Exists(cuts, c => Math.Abs(Vector3.Dot(c, ax)) > 0.5f && Math.Abs(PlaneDistance(c, origin + ax * (end - Along(origin)))) < 2 * s)) continue; // a part is stacked there
                Vector3 u = Tangent(decalN, ax), w = Vector3.Cross(ax, u);
                // the hull's outline at a depth: its middle, and how far it reaches from there each way
                const int cols = 72, rows = 48;
                float Outline(float z, out Vector3 center, float[] reach = null)
                {
                    Vector2 lo = Vector2.one * float.MaxValue, hi = -lo;
                    var line = new List<(Vector2 a, Vector2 b)>();
                    foreach (var (a, b, c, _) in hull)
                    {
                        float da = Along(a) - end + z, db = Along(b) - end + z, dc = Along(c) - end + z;
                        if (da > 0 == db > 0 && db > 0 == dc > 0) continue;
                        Vector2 Cross(Vector3 p, Vector3 q, float dp, float dq) { Vector3 x = Vector3.Lerp(p, q, dp / (dp - dq)); return new Vector2(Vector3.Dot(x, u), Vector3.Dot(x, w)); }
                        var ends = new List<Vector2>();
                        if (da > 0 != db > 0) ends.Add(Cross(a, b, da, db));
                        if (db > 0 != dc > 0) ends.Add(Cross(b, c, db, dc));
                        if (dc > 0 != da > 0) ends.Add(Cross(c, a, dc, da));
                        line.Add((ends[0], ends[1]));
                        foreach (Vector2 q in ends) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
                    }
                    Vector2 mid = line.Count == 0 ? Vector2.zero : (lo + hi) / 2;
                    center = ax * (end - z) + u * mid.x + w * mid.y;
                    if (line.Count == 0) return 0;
                    for (int j = 0; reach != null && j < cols; j++)
                    {
                        float turn = 2 * Mathf.PI * j / cols;
                        var d = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                        foreach (var (a, b) in line) // the outermost: a hollow cone has a lining
                        {
                            Vector2 p = a - mid, e = b - a;
                            float den = d.x * e.y - d.y * e.x, t = (p.x * d.y - p.y * d.x) / den;
                            if (Math.Abs(den) > 1e-9f && t > -1e-3f && t < 1.001f) reach[j] = Math.Max(reach[j], (p.x * e.y - p.y * e.x) / den);
                        }
                    }
                    return Mathf.Sqrt(line.Max(q => Math.Max((q.a - mid).sqrMagnitude, (q.b - mid).sqrMagnitude)));
                }
                float front = Outline(s, out _);
                if (front > 2.1f * s || front == 0) continue;

                var nose = new Nose { Axis = ax, Owner = owner, P = new Vector3[rows, cols], N = new Vector3[rows, cols], Way = new float[rows], R = new float[rows], Seams = new List<float>() };
                float deepest = Math.Min(9 * s, 0.6f * length);
                var depth = new float[rows];
                for (int i = 1; i < rows; i++)
                {
                    var reach = new float[cols];
                    depth[i] = deepest * i * i / ((rows - 1) * (rows - 1));
                    Outline(depth[i], out Vector3 at, reach);
                    for (int j = 0; j < cols; j++) nose.P[i, j] = at + (u * Mathf.Cos(2 * Mathf.PI * j / cols) + w * Mathf.Sin(2 * Mathf.PI * j / cols)) * reach[j];
                    nose.R[i] = reach.Average();
                    if (i == 1) for (int j = 0; j < cols; j++) nose.P[0, j] = at + ax * depth[1];
                    float way = 0;
                    for (int j = 0; j < cols; j++) way += (nose.P[i, j] - nose.P[i - 1, j]).magnitude / cols;
                    nose.Way[i] = nose.Way[i - 1] + way;
                }
                for (int i = 0; i < rows; i++)
                    for (int j = 0; j < cols; j++)
                    {
                        Vector3 across = nose.P[i, (j + 1) % cols] - nose.P[i, (j + cols - 1) % cols], down = nose.P[Math.Min(i + 1, rows - 1), j] - nose.P[Math.Max(i - 1, 0), j], n = Vector3.Cross(across, down);
                        if (i == 0) n = ax;
                        else if (Vector3.Dot(n, nose.P[i, j] - (ax * (end - 2 * deepest) + nose.P[0, 0] - ax * Along(nose.P[0, 0]))) < 0) n = -n;
                        nose.N[i, j] = n.normalized;
                    }

                bool hex = S.Shape == TileShape.Hex;
                float last = nose.Way[rows - 1], seam = 1.5f * s;
                // the dome: as many rings of hexagons as lie on the round tip
                for (int ring = 3; hex && ring > 0; ring--) if (nose.Radius(seam = (0.866f * ring + 0.2f) * s) > 0.75f * seam) break;
                nose.Seams.Add(seam);
                // bands and rings, until the girth is enough for the flooded lattice
                for (int more = 0; more < 6 && (more == 0 || nose.Radius(seam) < 1.9f * s); more++)
                {
                    float high = s;
                    if (hex) // another row as long as its tiles get no wider than 1.1 cells
                        for (int row = 2; row == 2 || nose.Radius(seam + 0.8f * s * row) * 0.82f / nose.Radius(seam) < 1.1f && row < 5 && seam + 0.8f * s * row <= last; row++) high = 0.8f * s * row;
                    if (seam + high > last) break;
                    nose.Seams.Add(seam += high);
                }
                if (seam > last) continue;
                int below = 1;
                while (below < rows - 1 && nose.Way[below] < seam) below++;
                float z = Mathf.Lerp(depth[below - 1], depth[below], (seam - nose.Way[below - 1]) / (nose.Way[below] - nose.Way[below - 1])), r = Outline(z, out nose.Center);
                nose.Plane = new Vector4(ax.x, ax.y, ax.z, z - end);
                if (!hull.Exists(t => t.wrap && (PlaneDistance(nose.Plane, t.a) > 0 || PlaneDistance(nose.Plane, t.b) > 0 || PlaneDistance(nose.Plane, t.c) > 0))) continue; // on the far side of the cover
                // a nose is round its middle; many faces that would run right by it are struts or pipes (radial xenon tank)
                float all = 0, past = 0;
                foreach (var (a, b, c, _) in hull)
                {
                    Vector3 mid = (a + b + c) / 3, an = Vector3.Cross(b - a, c - a);
                    if (PlaneDistance(nose.Plane, mid) <= 0 || an.sqrMagnitude < 1e-12f || Enclosed(mid, an.normalized)) continue;
                    all += an.magnitude;
                    if (Math.Abs(Vector3.Dot(an.normalized, mid - nose.Center)) < 0.4f * Math.Min(r, z)) past += an.magnitude;
                }
                if (past > 0.1f * all) continue;
                cuts = (cuts ?? new Vector4[0]).Append(nose.Plane).ToArray();
                noses.Add(nose);
            }
        }

        private void EmitNoses(Dictionary<int, Acc> accs, List<int> order, TileResult result, List<TileOutline> outlines)
        {
            foreach (Nose o in noses)
            {
                if (S.Occupied != null && Array.Exists(S.Occupied, q => PlaneDistance(o.Plane, q) > 0)) continue; // an older shield on the part has built its own
                if (!accs.TryGetValue(o.Owner, out Acc acc)) { accs[o.Owner] = acc = new Acc(); order.Add(o.Owner); }
                bool hex = S.Shape == TileShape.Hex;
                int id = 1000; // the cell of the picture atlas
                Vector2 Round(float turn, float way) => new Vector2(Mathf.Cos(2 * Mathf.PI * turn), Mathf.Sin(2 * Mathf.PI * turn)) * way;
                void Plate(Vector2[] line, Vector2 middle, bool dome) => EmitPlate(o, line, middle, dome, id++, acc, result, outlines);
                float top = 0;
                for (int k = 0; k < o.Seams.Count; top = o.Seams[k++])
                {
                    float seam = o.Seams[k];
                    if (top == 0 && hex)
                    {
                        // hexagons round the one on the tip, cut off at the seam
                        for (int a = -4; a <= 4; a++)
                            for (int b = -4; b <= 4; b++)
                            {
                                var c = new Vector2(a * s + b * s / 2, b * s * 0.8660254f);
                                if (c.magnitude > seam + 0.6f * s) continue;
                                List<Vector2> cell = Enumerable.Range(0, 6).Select(i => c + Round((i + 0.5f) / 6, 0.57735f * s)).ToList();
                                for (int i = 0; i < 48 && cell.Count > 2; i++) cell = Below(cell, Round(i / 48f, 1), seam);
                                if (cell.Count > 2 && Math.Abs(Shoelace(cell.ToArray())) > 0.2f * s * s) Plate(cell.ToArray(), c, true);
                            }
                        continue;
                    }
                    if (top == 0)
                    {
                        const float inner = 0.55f;
                        Plate(Enumerable.Range(0, 8).Select(i => Round((i + 0.5f) / 8, inner * s)).ToArray(), Vector2.zero, true);
                        for (int i = 0; i < 8; i++)
                        {
                            // along the octagon's straight side
                            float m = i / 8f, l = m - 0.0625f, h = m + 0.0625f;
                            List<Vector2> line = Enumerable.Range(-2, 5).Select(q => new Vector2(m + q / 32f, inner * s * 0.92388f / Mathf.Cos(q * Mathf.PI / 16))).ToList();
                            line.AddRange(new[] { new Vector2(h, seam), new Vector2(l, seam) });
                            Plate(line.ToArray(), new Vector2(m, (inner * s + seam) / 2), false);
                        }
                        continue;
                    }
                    float mid = (top + seam) / 2;
                    int count = Math.Max(6, Mathf.RoundToInt(2 * Mathf.PI * (hex ? o.Radius(top) / 0.82f : o.Radius(mid)) / s)), many = hex ? Mathf.RoundToInt((seam - top) / (0.8f * s)) : 1;
                    float point = hex ? 0.1443f * s : 0, high = (seam - top) / many;
                    for (int row = 0; row < many; row++)
                        for (int i = 0; i < count; i++)
                        {
                            // points up and down between the neighbours', but straight at the seams
                            float turn = (i + ((hex ? row : k) % 2) * 0.5f) / count, half = 0.5f / count, y0 = top + row * high, y1 = y0 + high, up = row == 0 ? 0 : point, down = row == many - 1 ? 0 : point;
                            var line = new List<Vector2> { new Vector2(turn - half, y0 + up), new Vector2(turn, y0 - up), new Vector2(turn + half, y0 + up), new Vector2(turn + half, y1 - down), new Vector2(turn, y1 + down), new Vector2(turn - half, y1 - down) };
                            if (down == 0) line.RemoveAt(4);
                            if (up == 0) line.RemoveAt(1);
                            Plate(line.ToArray(), new Vector2(turn, (y0 + y1) / 2 + (down - up) / 2), false);
                        }
                }
            }
        }

        private static List<Vector2> Below(List<Vector2> cell, Vector2 n, float h)
        {
            var kept = new List<Vector2>();
            for (int i = 0; i < cell.Count; i++)
            {
                Vector2 p = cell[i], q = cell[(i + 1) % cell.Count];
                float dp = Vector2.Dot(p, n) - h, dq = Vector2.Dot(q, n) - h;
                if (dp <= 0) kept.Add(p);
                if (dp < 0 != dq < 0 && dp != dq) kept.Add(Vector2.Lerp(p, q, dp / (dp - dq)));
            }
            return kept;
        }

        // One tile of a nose. line: its cell, as (turn, way from the tip), on the dome in m straight out from the tip; middle: where the middle of the
        // tile's picture lies. Its top follows the hull, joints and bevel are those of the flat tiles.
        private void EmitPlate(Nose o, Vector2[] line, Vector2 middle, bool dome, int id, Acc acc, TileResult result, List<TileOutline> outlines)
        {
            float last = o.Seams[o.Seams.Count - 1], girth = dome ? 1 : 2 * Mathf.PI * Math.Max(o.Radius(middle.y), 0.1f * s);
            Vector3 On(Vector2 q, float h, out Vector3 n)
            {
                q = dome ? q + middle : new Vector2(q.x / girth + middle.x, q.y + middle.y);
                return o.On(dome ? Mathf.Atan2(q.y, q.x) / (2 * Mathf.PI) : q.x, dome ? q.magnitude : q.y, h, 0.5f * s, out n);
            }
            var cell = new List<Vector2>(); // in m about the middle, long sides in short pieces
            var seam = new List<bool>();    // the piece from this corner on lies at the seam to the flooded cover
            for (int k = 0; k < line.Length; k++)
            {
                Vector2 Flat(Vector2 x) => new Vector2((x.x - middle.x) * girth, x.y - middle.y);
                Vector2 a = Flat(line[k]), b = Flat(line[(k + 1) % line.Length]);
                // at most 10 deg round the nose each, and as many as the tile across the joint takes: 28 mm above a thin tip the two drew apart
                Vector2 p = line[k], q = line[(k + 1) % line.Length];
                float round = dome ? Vector2.Angle(p, q) : 360 * Math.Abs(q.x - p.x);
                float length = dome ? (q - p).magnitude : new Vector2((q.x - p.x) * 2 * Mathf.PI * o.Radius((p.y + q.y) / 2), q.y - p.y).magnitude;
                int parts = Math.Max(1, Mathf.CeilToInt(Math.Max(length / (0.3f * s), round / 10) - 0.01f));
                for (int i = 0; i < parts; i++)
                {
                    cell.Add(Vector2.Lerp(a, b, (float)i / parts));
                    seam.Add(dome ? line[k].magnitude > 0.99f * last && line[(k + 1) % line.Length].magnitude > 0.99f * last : line[k].y > last - 1e-4f && line[(k + 1) % line.Length].y > last - 1e-4f);
                }
            }
            Vector2[] edge = cell.ToArray();
            int m = edge.Length;
            Vector2 c = Centroid(edge);
            Vector3 hit = On(c, 0, out Vector3 up);
            if (InKeepOut(hit) || UnderObstacle(hit, up) || Array.Exists(cuts, q => q != o.Plane && PlaneDistance(q, hit) > 0)) return;
            float high = S.SurfaceOffset + S.Thickness, side = high - S.BevelDepth, area = Math.Abs(Shoelace(edge)) / 2, size = 1;
            var t = new Tile { A = id, B = o.Seams.Count };
            foreach (TilePattern.Edge e in pat.Edges) foreach (Vector2 q in edge) size = Math.Max(size, Vector2.Dot(Picture(q), e.Normal) / e.H);
            t.Size = size;
            Vector2 Picture(Vector2 q) => pat.Rotate(new Vector2(dome ? q.x : -q.x, -q.y)); // turns run to the left as seen from outside
            Vector2[] rim = Inset(edge, S.Gap / 2, out Vector2[] dirs), flat = Inset(edge, S.Gap / 2 + S.BevelWidth, out _);
            List<int> tris = acc.Bins[Bin(acc.Bins, acc.BinSum, acc.BinArea, up, area, Mathf.Cos(S.BinAngleDeg * Mathf.Deg2Rad), Math.Max(1, S.MaxBins))];
            int Ring(Func<int, Vector2> at, float h, Func<int, Vector3, Vector3> turned = null)
            {
                int first = acc.V.Count;
                for (int k = 0; k < m; k++)
                {
                    Vector3 p = On(at(k), h, out Vector3 n);
                    Add(acc, p, turned == null ? n : turned(k, n), Uv(t, Picture(at(k))));
                }
                return first;
            }
            void Strip(List<int> to, int outer, int inner, Func<int, Vector3> way, Func<int, bool> only = null)
            {
                for (int k = 0; k < m; k++)
                {
                    if (only != null && !only(k)) continue;
                    int k1 = (k + 1) % m;
                    Tri(acc, to, inner + k, inner + k1, outer + k1, way(k));
                    Tri(acc, to, inner + k, outer + k1, outer + k, way(k));
                }
            }
            Vector3 Out(int k, Vector3 n) => Vector3.ProjectOnPlane(On(edge[k], 0, out _) - On(edge[k] + dirs[k] * 0.002f, 0, out _), n).normalized;
            int brim = Ring(k => flat[k], high), half = Ring(k => Vector2.Lerp(c, flat[k], 0.5f), high), rimAt = Ring(k => rim[k], side, (k, n) => (n + Out(k, n)).normalized);
            int center = Add(acc, On(c, high, out _), up, Uv(t, Picture(c)));
            Strip(tris, brim, half, k => up);
            for (int k = 0; k < m; k++) Tri(acc, tris, center, half + k, half + (k + 1) % m, up);
            Strip(tris, rimAt, brim, k => up);
            // the floor of the joints, 2 mm below the tiles' edges and on to the edge of the next tile, whose sides are split elsewhere; at the end of the
            // nose a wall down to the hull
            Vector2[] past = Inset(edge, -S.Gap / 2, out _);
            Strip(acc.Joint, Ring(k => seam[k] || seam[(k + m - 1) % m] ? edge[k] : past[k], side - 0.002f), Ring(k => flat[k], side - 0.002f), k => up);
            int wall = Ring(k => rim[k], side, Out), foot = Ring(k => rim[k], S.SurfaceOffset, Out);
            Strip(tris, wall, foot, k => Out(k, up), k => seam[k]);
            acc.AreaVecs.Add(up * area);
            acc.Covered += area;
            result.CoveredArea += area;
            result.TileCount++;
            outlines?.Add(new TileOutline
            {
                A = t.A, B = t.B, Owner = o.Owner, Virtual = true, Center = hit, N = up, TopPoint = hit + up * high, Area = area,
                Outline = Enumerable.Range(rimAt, m).Select(i => acc.V[i]).ToArray(), Hull = rim.Select(q => On(q, 0, out _)).ToArray()
            });
        }
    }
}
