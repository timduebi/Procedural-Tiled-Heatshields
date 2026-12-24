using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AblatorDecals
{
    public struct SurfaceHit
    {
        public Vector3 P;     // point on the mesh
        public Vector3 N;     // smoothed normal (small details like ribs averaged out)
        public Vector3 FaceN; // actual normal of the triangle that was hit
        public int Owner;     // which source mesh/part the triangle came from
        public int Triangle;  // index of the hit triangle
    }

    // Triangle soup with a spatial hash for closest-point and short raycast queries.
    // Normals are smoothed over SmoothRadius so tiles ride over ribs and panel lines instead of stopping at them.
    // Only managed Unity math is used so tests/SelfCheck can run it outside the game.
    public class SurfaceIndex
    {
        private readonly Vector3[] pos, faceN;
        private readonly float[] faceArea;
        private readonly int[] tri, owners;
        private readonly float cell;
        private CellMap grid; // Grid()
        private readonly int[] seen;
        private readonly bool[] indexed;
        private readonly Vector3 centre;
        private readonly float radius;
        private int query;

        public float SmoothRadius { get; }
        public int TriangleCount { get; private set; }
        public int CellCount => Grid().Cells; // index size (DESIGN-v8 B4)
        public int TriangleSlots => faceN.Length;
        public bool HasOwners { get; private set; } // more than one owner id among the indexed triangles

        // Indexed, non-degenerate triangle t: corners, face normal, owner.
        public bool Triangle(int t, out Vector3 a, out Vector3 b, out Vector3 c, out Vector3 n, out int owner)
        {
            a = pos[tri[3 * t]]; b = pos[tri[3 * t + 1]]; c = pos[tri[3 * t + 2]];
            n = faceN[t];
            owner = owners != null ? owners[t] : 0;
            return indexed[t];
        }

        // Indexes only triangles whose bounds touch the sphere (center, radius).
        // triangleOwners (optional): owner id per triangle, reported back in SurfaceHit.Owner.
        public SurfaceIndex(Vector3[] positions, int[] triangles, Vector3 center, float radius, float cellSize, float smoothRadius,
            int[] triangleOwners = null)
        {
            pos = positions;
            tri = triangles;
            owners = triangleOwners;
            centre = center;
            this.radius = radius;
            cell = cellSize;
            SmoothRadius = smoothRadius;
            int count = triangles.Length / 3;
            faceN = new Vector3[count];
            faceArea = new float[count];
            seen = new int[count];
            indexed = new bool[count];

            for (int t = 0; t < count; t++)
            {
                Vector3 a = pos[tri[3 * t]], b = pos[tri[3 * t + 1]], c = pos[tri[3 * t + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a); // Unity front face = clockwise = this direction
                float len = n.magnitude;
                if (len < 1e-9f) continue;
                faceN[t] = n / len;
                faceArea[t] = len * 0.5f;

                Box(t, out Vector3 lo, out Vector3 hi);
                if (lo.x > hi.x || lo.y > hi.y || lo.z > hi.z) continue;

                TriangleCount++;
                indexed[t] = true;
                if (owners != null && owners[t] != owners[0]) HasOwners = true;
            }
        }

        // a triangle's bounds inside those of the sphere
        private void Box(int t, out Vector3 lo, out Vector3 hi)
        {
            Vector3 a = pos[tri[3 * t]], b = pos[tri[3 * t + 1]], c = pos[tri[3 * t + 2]];
            lo = Vector3.Max(Vector3.Min(Vector3.Min(a, b), c), centre - Vector3.one * radius);
            hi = Vector3.Min(Vector3.Max(Vector3.Max(a, b), c), centre + Vector3.one * radius);
        }

        // The triangles by cells, made at the first query: the index of the whole hull usually gets none before SplitAtWrap makes the next.
        private CellMap Grid()
        {
            if (grid != null) return grid;
            CellMap g = null;
            int n = 0;
            for (int pass = 0; pass < 2; pass++) // counted first: the entries of a big tank take tens of MB, growing would double that
            {
                if (pass == 1) g = new CellMap(n);
                for (int t = 0; t < indexed.Length; t++)
                {
                    if (!indexed[t]) continue;
                    Box(t, out Vector3 lo, out Vector3 hi);
                    Cell(lo, out int x0, out int y0, out int z0);
                    Cell(hi, out int x1, out int y1, out int z1);
                    if (pass == 0) n += (x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1);
                    else
                        for (int x = x0; x <= x1; x++)
                        for (int y = y0; y <= y1; y++)
                        for (int z = z0; z <= z1; z++)
                            g.Add(Key(x, y, z), t);
                }
            }
            return grid = g;
        }

        private int[] buf = new int[256];

        // Normal at p averaged over the triangles within SmoothRadius, weighted by (capped) area and closeness.
        // Point based, so it behaves the same on coarse and fine meshes. Weighted by how much a triangle faces the same
        // way as the hit one: both flanks of a rib count, faces at right angles hardly (the hidden end caps of stacked
        // tanks would bend the normal at every joint and stop the flood there), the far side of a thin wing not at all.
        private Vector3 SmoothAt(Vector3 p, int hitTriangle) => SmoothAt(p, faceN[hitTriangle], SmoothRadius, 0.05f);

        // Here and below Vector3.Dot and the like are written out: Mono calls the operators instead of inlining them, and the queries live
        // on them. The casts keep every rounding where the operators have it (Mono computes in double in between): same result to the bit.

        // the mean normal of the faces within r of p that face like refN (dot >= minFacing)
        public Vector3 SmoothAt(Vector3 p, Vector3 refN, float r, float minFacing)
        {
            Vector3 sum = Vector3.zero;
            float r2 = r * r, maxWeight = Mathf.PI * r2;
            int n = Gather(p - Vector3.one * r, p + Vector3.one * r);
            for (int i = 0; i < n; i++)
            {
                int t = buf[i];
                ref Vector3 fn = ref faceN[t];
                float facing = (float)(fn.x * refN.x + fn.y * refN.y + fn.z * refN.z);
                if (facing < minFacing) continue;
                ref Vector3 a = ref pos[tri[3 * t]];
                float dp = (float)((float)(p.x - a.x) * fn.x + (float)(p.y - a.y) * fn.y + (float)(p.z - a.z) * fn.z); // plane distance: cheap reject
                if (dp * dp >= r2) continue;
                Vector3 q = ClosestPointOnTriangle(p, a, pos[tri[3 * t + 1]], pos[tri[3 * t + 2]], out _, out _, out _);
                float d2 = (q - p).sqrMagnitude;
                if (d2 < r2) sum += faceN[t] * (Mathf.Min(faceArea[t], maxWeight) * (1 - Mathf.Sqrt(d2) / r) * facing);
            }
            return sum.sqrMagnitude > 1e-12f ? sum.normalized : refN;
        }

        public struct ShellTri
        {
            public int Index, Owner;
            public Vector3 A, B, C, NA, NB, NC;   // corners and welded vertex normals
            public bool OpenAB, OpenBC, OpenCA;    // edge not shared with another shell triangle
            public Vector2 UA, UB, UC; public bool HasUv; // own UVs (1.6 filler pieces), else the cap's plain ones
        }

        // Hull too curved both ways for rigid tiles (tip of a pointed nose, DESIGN-v8 B1): triangles at a vertex around which
        // the angle deficit (2 pi - sum of corner angles, i.e. the Gaussian curvature) within radius adds up to minDeficit.
        // A sphere of radius r gives pi radius^2 / r^2. Also rims bent tighter than that (vertex normals within turnRadius
        // turning beyond acos(maxTurnCos)). Vertices welded by position (1 mm); rim vertices of an open mesh
        // (small angle sum, normals all one way) don't count. accept(triangle slot, its corners) filters the result.
        public List<ShellTri> CurvedShell(float radius, float minDeficit, float turnRadius, float maxTurnCos, Func<int, Vector3, Vector3, Vector3, bool> accept)
        {
            var at = new Dictionary<long, int>();
            var p = new List<Vector3>();
            var angle = new List<float>();
            var nsum = new List<Vector3>();
            var corner = new int[tri.Length];
            for (int t = 0; t < faceN.Length; t++)
            {
                if (faceArea[t] <= 0) continue;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = pos[tri[3 * t + k]], b = pos[tri[3 * t + (k + 1) % 3]], c = pos[tri[3 * t + (k + 2) % 3]];
                    long key = Key(Mathf.RoundToInt(a.x * 1000), Mathf.RoundToInt(a.y * 1000), Mathf.RoundToInt(a.z * 1000));
                    if (!at.TryGetValue(key, out int i)) { at[key] = i = p.Count; p.Add(a); angle.Add(0); nsum.Add(Vector3.zero); }
                    float w = Vector3.Angle(b - a, c - a) * Mathf.Deg2Rad;
                    angle[i] += w;
                    nsum[i] += faceN[t] * w;
                    corner[3 * t + k] = i;
                }
            }
            var deficit = new float[p.Count];
            var norm = new Vector3[p.Count];
            float cs = Math.Max(Math.Max(radius, turnRadius), 1e-3f);
            var vgrid = new Dictionary<long, List<int>>(p.Count);
            for (int i = 0; i < p.Count; i++)
            {
                if (!(angle[i] < 4.5f && nsum[i].magnitude > 0.85f * angle[i])) deficit[i] = 2 * Mathf.PI - angle[i];
                norm[i] = nsum[i].normalized;
                long key = Key(Mathf.FloorToInt(p[i].x / cs), Mathf.FloorToInt(p[i].y / cs), Mathf.FloorToInt(p[i].z / cs));
                if (!vgrid.TryGetValue(key, out List<int> bucket)) vgrid[key] = bucket = new List<int>(4);
                bucket.Add(i);
            }
            var curved = new bool[p.Count];
            var turned = new bool[p.Count];
            var gaussPts = new List<Vector3>();
            float r2 = radius * radius, t2 = turnRadius * turnRadius;
            for (int i = 0; i < p.Count; i++)
            {
                float sum = 0;
                Vector3 pi = p[i];
                Vector3 ni = norm[i];
                int cx = Mathf.FloorToInt(pi.x / cs), cy = Mathf.FloorToInt(pi.y / cs), cz = Mathf.FloorToInt(pi.z / cs);
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (!vgrid.TryGetValue(Key(cx + dx, cy + dy, cz + dz), out List<int> bucket)) continue;
                    for (int b = 0; b < bucket.Count; b++)
                    {
                        int j = bucket[b];
                        float d2 = (p[j] - pi).sqrMagnitude;
                        if (d2 <= r2) sum += deficit[j];
                        if (d2 <= t2 && Vector3.Dot(ni, norm[j]) < maxTurnCos) turned[i] = true;
                    }
                }
                if (sum >= minDeficit) { curved[i] = true; gaussPts.Add(pi); }
            }
            // Only let 1D normal-turn extend a true doubly-curved (Gaussian) tip, never grab long 1D creases/chines/belly edges.
            if (gaussPts.Count > 0)
            {
                float near2 = 4 * r2;
                for (int i = 0; i < p.Count; i++)
                {
                    if (curved[i] || !turned[i]) continue;
                    Vector3 pi = p[i];
                    for (int g = 0; g < gaussPts.Count; g++)
                        if ((gaussPts[g] - pi).sqrMagnitude <= near2) { curved[i] = true; break; }
                }
            }
            var list = new List<ShellTri>();
            var edges = new Dictionary<long, int>();
            for (int t = 0; t < faceN.Length; t++)
            {
                if (faceArea[t] <= 0) continue;
                int i0 = corner[3 * t], i1 = corner[3 * t + 1], i2 = corner[3 * t + 2];
                if (!curved[i0] && !curved[i1] && !curved[i2]) continue;
                if (!accept(t, p[i0], p[i1], p[i2])) continue;
                list.Add(new ShellTri { Index = t, Owner = owners != null ? owners[t] : 0, A = p[i0], B = p[i1], C = p[i2],
                    NA = norm[i0], NB = norm[i1], NC = norm[i2] });
                foreach (long e in new[] { EdgeKey(i0, i1), EdgeKey(i1, i2), EdgeKey(i2, i0) })
                    edges[e] = edges.TryGetValue(e, out int n) ? n + 1 : 1;
            }
            for (int k = 0; k < list.Count; k++)
            {
                ShellTri st = list[k];
                int t = st.Index, i0 = corner[3 * t], i1 = corner[3 * t + 1], i2 = corner[3 * t + 2];
                st.OpenAB = edges[EdgeKey(i0, i1)] == 1;
                st.OpenBC = edges[EdgeKey(i1, i2)] == 1;
                st.OpenCA = edges[EdgeKey(i2, i0)] == 1;
                list[k] = st;
            }
            return list;
        }

        // DESIGN-v10 G1/G2: per triangle slot, whether it lies within the wrap limit around n (by its face normal, so the limit is a
        // line on the hull, the same for every pattern and tile size). Faces are grouped into patches joined across edges bent
        // less than creaseDeg (vertices welded at 1 mm). A patch reaching past the limit by at most snapDeg is taken whole, one
        // starting past the limit minus snapDeg (and past half of it) is left whole (the nearer of the two wins): the cover ends exactly on the crease
        // (Mk3 chine) instead of a facet or two beside it. Any other patch is cut face by face where its normal crosses the limit.
        public bool[] WrapMask(Vector3 n, float maxWrapDeg, float creaseDeg, float snapDeg, Vector3 axis = default)
        {
            int count = faceN.Length;
            var angle = new float[count];
            n = Around(n, axis);
            for (int t = 0; t < count; t++)
                angle[t] = faceArea[t] > 0 ? Mathf.Acos(Mathf.Clamp(Vector3.Dot(Around(faceN[t], axis), n), -1f, 1f)) * Mathf.Rad2Deg : 0;
            int[] root = Patches(creaseDeg, false, axis);
            int Find(int x) => root[x];
            var lo = new Dictionary<int, float>();
            var hi = new Dictionary<int, float>();
            for (int t = 0; t < count; t++)
            {
                if (!indexed[t]) continue;
                int r = Find(t);
                lo[r] = lo.TryGetValue(r, out float l) ? Math.Min(l, angle[t]) : angle[t];
                hi[r] = hi.TryGetValue(r, out float h) ? Math.Max(h, angle[t]) : angle[t];
            }
            var mask = new bool[count];
            for (int t = 0; t < count; t++)
            {
                if (!indexed[t]) continue;
                int r = Find(t);
                float l = lo[r], h = hi[r];
                bool snapOut = l > Math.Max(maxWrapDeg - snapDeg, 0.5f * maxWrapDeg), snapIn = h <= maxWrapDeg + snapDeg;
                if (h <= maxWrapDeg) mask[t] = true;
                else if (l > maxWrapDeg) mask[t] = false;
                else if (snapOut && (!snapIn || maxWrapDeg - l <= h - maxWrapDeg)) mask[t] = false;
                else mask[t] = snapIn || angle[t] <= maxWrapDeg;
            }
            return mask;
        }

        // 1.13: the way a face looks round the part's axis: on a cone the wrap limit runs straight to its tip, in line with the tank behind it.
        // By the bare normal it wandered up (or down) with the slope and zigzagged over the last facets. A face that looks along the axis keeps its own.
        private static Vector3 Around(Vector3 n, Vector3 axis)
        {
            Vector3 r = n - axis * Vector3.Dot(n, axis);
            return r.sqrMagnitude > 0.04f * n.sqrMagnitude ? r.normalized : n.normalized;
        }

        // 1.13: WrapMask with a smooth limit. On a patch cut face by face the cover ended on whole hull triangles: long spikes where
        // the two triangles of a mesh quad lie on either side of the limit (round nose cones), stairs of hull facets elsewhere.
        // Here the limit is the line where the vertex normals (weighted by area and corner angle, so a flat wall keeps its own; not
        // across creases, so a Mk2 chine stays the border) cross it, and the triangles on that line are split there. cut: slots of
        // the patches it runs through or that were taken whole beyond it (their limit is final). Returns this when no triangle was split.
        public SurfaceIndex SplitAtWrap(Vector3 n, float maxWrapDeg, float creaseDeg, float snapDeg, out bool[] mask, out bool[] cut, Vector3 axis = default)
        {
            n = Around(n, axis);
            mask = WrapMask(n, maxWrapDeg, creaseDeg, snapDeg, axis);
            cut = new bool[mask.Length];
            int count = faceN.Length;
            int[] root = Patches(creaseDeg, false, axis);
            Vector3[] around = Array.ConvertAll(faceN, q => Around(q, axis));
            float cosWrap = Mathf.Cos(maxWrapDeg * Mathf.Deg2Rad);
            var state = new Dictionary<int, int>(); // per patch, bits: 1 some faces in, 2 some out, 4 some in beyond the limit (taken whole)
            for (int t = 0; t < count; t++)
                if (indexed[t]) state[root[t]] = (state.TryGetValue(root[t], out int st) ? st : 0) | (!mask[t] ? 2 : Vector3.Dot(around[t], n) < cosWrap ? 5 : 1);
            for (int t = 0; t < count; t++) cut[t] = indexed[t] && state[root[t]] >= 3;
            var at = new Dictionary<(int, long), List<(int t, float w)>>();
            float cosCrease = Mathf.Cos(creaseDeg * Mathf.Deg2Rad);
            (int, long) Vertex(int t, int k)
            {
                Vector3 p = pos[tri[3 * t + k]];
                return (root[t], Key(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000)));
            }
            for (int t = 0; t < count; t++)
            {
                if (!indexed[t] || state[root[t]] != 3) continue;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = pos[tri[3 * t + k]], b = pos[tri[3 * t + (k + 1) % 3]], c = pos[tri[3 * t + (k + 2) % 3]];
                    var key = Vertex(t, k);
                    if (!at.TryGetValue(key, out var list)) at[key] = list = new List<(int, float)>(6);
                    list.Add((t, faceArea[t] * Vector3.Angle(b - a, c - a)));
                }
            }
            if (at.Count == 0) return this;
            List<Vector3> newPos = null;
            var newTri = new List<int>(tri);
            var newOwner = owners != null ? new List<int>(owners) : null;
            var newMask = new List<bool>(mask);
            var newCut = new List<bool>(cut);
            var over = new float[3];
            var side = new[] { new List<Vector3>(4), new List<Vector3>(4) }; // the triangle's part within the limit, the part beyond
            void Add(List<Vector3> poly, Vector3 q) { if (!poly.Exists(o => (o - q).sqrMagnitude < 1e-8f)) poly.Add(q); }
            for (int t = 0; t < count; t++)
            {
                if (!indexed[t] || state[root[t]] != 3) continue;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (var (o, w) in at[Vertex(t, k)]) if (Vector3.Dot(around[o], around[t]) >= cosCrease) sum += around[o] * w;
                    over[k] = Vector3.Angle(sum, n) - maxWrapDeg;
                }
                side[0].Clear(); side[1].Clear();
                for (int k = 0; k < 3; k++)
                {
                    int k1 = (k + 1) % 3;
                    Vector3 a = pos[tri[3 * t + k]], b = pos[tri[3 * t + k1]];
                    Add(side[over[k] <= 0 ? 0 : 1], a);
                    if (over[k] <= 0 == over[k1] <= 0) continue;
                    float f = over[k] / (over[k] - over[k1]), eps = Math.Min(0.1f, 0.01f / (b - a).magnitude);
                    // no slivers: a crossing within 1 cm of a corner (a tenth of a short edge: the narrow facets near a tip, spikes again)
                    // is that corner; both triangles at the edge see it alike
                    Vector3 q = f < eps ? a : 1 - f < eps ? b : a + (b - a) * f;
                    Add(side[0], q); Add(side[1], q);
                }
                bool whole = side[0].Count < 3 || side[1].Count < 3;
                newMask[t] = side[0].Count >= 3;
                if (whole) continue;
                if (newPos == null) newPos = new List<Vector3>(pos);
                bool first = true;
                for (int i = 0; i < 2; i++)
                    for (int j = 1; j + 1 < side[i].Count; j++, first = false)
                    {
                        int v = newPos.Count, slot = t;
                        newPos.Add(side[i][0]); newPos.Add(side[i][j]); newPos.Add(side[i][j + 1]);
                        if (first) { newTri[3 * t] = v; newTri[3 * t + 1] = v + 1; newTri[3 * t + 2] = v + 2; }
                        else
                        {
                            slot = newMask.Count;
                            newTri.Add(v); newTri.Add(v + 1); newTri.Add(v + 2);
                            newOwner?.Add(owners[t]);
                            newMask.Add(false); newCut.Add(true);
                        }
                        newMask[slot] = i == 0;
                    }
            }
            mask = newMask.ToArray();
            cut = newCut.ToArray();
            return newPos == null ? this : new SurfaceIndex(newPos.ToArray(), newTri.ToArray(), centre, radius, cell, SmoothRadius, newOwner?.ToArray());
        }

        // Face pieces: per triangle slot the id of its patch (the smallest slot in it), triangles joined across edges bent less
        // than creaseDeg (vertices welded at 1 mm; with an axis: round it), with byOwner only of the same owner. Unindexed slots are their own patch.
        public int[] Patches(float creaseDeg, bool byOwner, Vector3 axis = default)
        {
            int count = faceN.Length;
            var parent = new int[count];
            for (int t = 0; t < count; t++) parent[t] = t;
            int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
            void Join(int a, int b) { a = Find(a); b = Find(b); if (a < b) parent[b] = a; else if (b < a) parent[a] = b; }
            var weld = new Dictionary<long, int>();
            int Vert(Vector3 p)
            {
                long key = Key(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
                if (!weld.TryGetValue(key, out int i)) weld[key] = i = weld.Count;
                return i;
            }
            float cosCrease = Mathf.Cos(creaseDeg * Mathf.Deg2Rad);
            var edges = new Dictionary<long, int>();
            for (int t = 0; t < count; t++)
            {
                if (!indexed[t]) continue;
                int a = Vert(pos[tri[3 * t]]), b = Vert(pos[tri[3 * t + 1]]), c = Vert(pos[tri[3 * t + 2]]);
                foreach (long e in new[] { EdgeKey(a, b), EdgeKey(b, c), EdgeKey(c, a) })
                {
                    if (!edges.TryGetValue(e, out int o)) { edges[e] = t; continue; }
                    if (Vector3.Dot(Around(faceN[o], axis), Around(faceN[t], axis)) >= cosCrease && (!byOwner || owners == null || owners[o] == owners[t])) Join(o, t);
                }
            }
            for (int t = 0; t < count; t++) parent[t] = Find(t);
            return parent;
        }

        private static long EdgeKey(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

        // 1.8: smooth revolution hull (see BuildSmoothHull). Pos/Tri/Owner: the whole soup with targetOwner's side replaced;
        // ProtrusionPos/Tri: targetOwner triangles standing out of the envelope (pipes, ladders, brackets), for a visual skin.
        public sealed class SmoothHullResult
        {
            public Vector3[] Pos; public int[] Tri; public int[] Owner;
            public Vector3[] ProtrusionPos; public int[] ProtrusionTri;
            public float[] SliceY, Radius; // envelope profile (along axis from center), for tests and the preview
        }

        // 1.8: axisymmetric envelope of targetOwner's side faces (tanks, station modules): per 8 cm slice the median radius over 36
        // sectors, grooves closed, ridges (stiffening rings) ramped at <= 19 deg, revolved with 64 segments. Null when the part is
        // not round (Mk2/Mk3, boxes, wings, hubs) unless force, or too small. Other owners are copied verbatim; flat target faces
        // (stack caps, docking faces) are dropped.
        public static SmoothHullResult BuildSmoothHull(Vector3[] pos, int[] tri, int[] owner, int targetOwner, Vector3 axis, Vector3 center, bool force = false)
        {
            if (pos == null || tri == null || axis.sqrMagnitude < 1e-8f) return null;
            axis = axis.normalized;
            Vector3 e1 = Vector3.Cross(axis, Math.Abs(axis.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 e2 = Vector3.Cross(axis, e1);
            int count = tri.Length / 3;
            int Own(int t) => owner != null && t < owner.Length ? owner[t] : 0;
            float Y(Vector3 p) => Vector3.Dot(p - center, axis);
            float R(Vector3 p) { Vector3 d = p - center; float x = Vector3.Dot(d, e1), z = Vector3.Dot(d, e2); return Mathf.Sqrt(x * x + z * z); }

            var side = new List<int>();
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int t = 0; t < count; t++)
            {
                if (Own(t) != targetOwner) continue;
                Vector3 a = pos[tri[3 * t]], b = pos[tri[3 * t + 1]], c = pos[tri[3 * t + 2]];
                Vector3 fn = Vector3.Cross(b - a, c - a);
                float len = fn.magnitude;
                if (len < 1e-12f || Math.Abs(Vector3.Dot(fn / len, axis)) > 0.92f) continue;
                side.Add(t);
                yMin = Math.Min(yMin, Math.Min(Y(a), Math.Min(Y(b), Y(c))));
                yMax = Math.Max(yMax, Math.Max(Y(a), Math.Max(Y(b), Y(c))));
            }
            if (side.Count == 0 || yMax - yMin < 0.10f) return null; // 1.9: thin rings (docking ports, decouplers, heat shield rims) too

            int ny = Mathf.Clamp(Mathf.CeilToInt((yMax - yMin) / 0.08f) + 1, 4, 160);
            const int sectors = 36;
            float s0 = yMin + 0.002f, s1 = yMax - 0.002f, ds = (s1 - s0) / (ny - 1);
            var sliceY = new float[ny];
            for (int i = 0; i < ny; i++) sliceY[i] = s0 + i * ds;
            var secMax = new float[ny, sectors];
            void Sample(float[,] max, int i, Vector3 p)
            {
                Vector3 d = p - center;
                float x = Vector3.Dot(d, e1), z = Vector3.Dot(d, e2), r = Mathf.Sqrt(x * x + z * z);
                if (r < 1e-6f) return;
                int sec = Math.Min(sectors - 1, Math.Max(0, (int)((Math.Atan2(z, x) + Math.PI) / (2 * Math.PI) * sectors)));
                max[i, sec] = Math.Max(max[i, sec], r);
            }
            var corner = new Vector3[3];
            var cy = new float[3];
            void Cut(float[,] max, int i, float y) // the triangle in corner / cy at height y
            {
                Vector3 p0 = default, p1 = default;
                int found = 0;
                for (int k = 0; k < 3 && found < 2; k++)
                {
                    int k2 = (k + 1) % 3;
                    float ya = cy[k], yb = cy[k2];
                    if ((ya - y) * (yb - y) > 0 || ya == yb) continue;
                    Vector3 q = Vector3.Lerp(corner[k], corner[k2], (y - ya) / (yb - ya));
                    if (found == 0) p0 = q; else p1 = q;
                    found++;
                }
                if (found == 0) return;
                if (found == 1) p1 = p0;
                Sample(max, i, p0); Sample(max, i, 0.5f * (p0 + p1)); Sample(max, i, p1);
            }
            void Load(int t) { for (int k = 0; k < 3; k++) { corner[k] = pos[tri[3 * t + k]]; cy[k] = Y(corner[k]); } }
            foreach (int t in side)
            {
                Load(t);
                float lo = Math.Min(cy[0], Math.Min(cy[1], cy[2])), hi = Math.Max(cy[0], Math.Max(cy[1], cy[2]));
                int i0 = Math.Max(0, Mathf.CeilToInt((lo - s0) / ds)), i1 = Math.Min(ny - 1, Mathf.FloorToInt((hi - s0) / ds));
                for (int i = i0; i <= i1; i++) Cut(secMax, i, sliceY[i]);
            }

            // per slice: radius quantiles over the populated sectors (>= 24 of 36 for a usable slice)
            var populated = new bool[ny];
            var rawR = new float[ny];
            int populatedSlices = 0, roundSlices = 0, strictSlices = 0;
            var radii = new List<float>(sectors);
            for (int i = 0; i < ny; i++)
            {
                radii.Clear();
                for (int k = 0; k < sectors; k++) if (secMax[i, k] > 0) radii.Add(secMax[i, k]);
                if (radii.Count < 24) continue;
                populated[i] = true;
                populatedSlices++;
                radii.Sort();
                float Q(float f) => radii[Mathf.Clamp(Mathf.RoundToInt(f * (radii.Count - 1)), 0, radii.Count - 1)];
                float r05 = Q(0.05f), r10 = Q(0.10f), r20 = Q(0.2f), r25 = Q(0.25f), r50 = Q(0.5f), r75 = Q(0.75f), r80 = Q(0.8f);
                rawR[i] = r50;
                // r05/r10 reject flat-bellied hulls (e.g. Mk3: flat bottom sits ~13% inside the top radius), while
                // external pipes/ladders only push high quantiles outward and leave low quantiles at the cylinder radius.
                bool strict = r50 >= 0.15f && r05 >= r50 * 0.955f && r10 >= r50 * 0.965f &&
                              (r75 - r25) / r50 <= 0.045f && (r80 - r20) / r50 <= 0.065f;
                // 1.9: recessed windows / raised frames (station labs) only move a few sectors; the middle half stays round
                bool loose = r50 >= 0.15f && r25 >= r50 * 0.955f && (r75 - r25) / r50 <= 0.045f;
                if (strict) strictSlices++;
                if (strict || loose) roundSlices++;
            }
            if (populatedSlices < 0.70f * ny) return null;
            // Mk3-like flat bellies run the whole length; a round part has some strictly round slices (ends, rings)
            if (!force && (roundSlices < 0.70f * populatedSlices || strictSlices < Math.Max(1, 0.15f * populatedSlices))) return null;
            // 1.13: the skin ends where the wall ends. Pumps above an engine shroud, brackets below an engine plate or the bells under a
            // booster are no wall: it ran on round them as a collar in the air. End found to 5 mm between the last wall slice and the next.
            float WallEnd(float wall, float none)
            {
                for (int step = 0; step < 4; step++)
                {
                    float y = 0.5f * (wall + none);
                    var one = new float[1, sectors];
                    foreach (int t in side) { Load(t); Cut(one, 0, y); }
                    int filled = 0;
                    foreach (float r in one) if (r > 0) filled++;
                    if (filled < 24) none = y; else wall = y;
                }
                return wall;
            }
            int first = Array.IndexOf(populated, true), last = Array.LastIndexOf(populated, true);
            if (first > 0) yMin = WallEnd(sliceY[first], sliceY[first - 1]);
            if (last < ny - 1) yMax = WallEnd(sliceY[last], sliceY[last + 1]);
            if (yMax - yMin < 0.10f || last - first < 3) return null;
            ny = last - first + 1;
            sliceY = sliceY.Skip(first).Take(ny).ToArray();
            rawR = rawR.Skip(first).Take(ny).ToArray();
            populated = populated.Skip(first).Take(ny).ToArray();
            // gaps: linear between populated neighbours
            for (int i = 0; i < ny; i++)
            {
                if (populated[i]) continue;
                int a = i - 1, b = i + 1;
                while (!populated[a]) a--;
                while (!populated[b]) b++;
                rawR[i] = Mathf.Lerp(rawR[a], rawR[b], (float)(i - a) / (b - a));
            }
            // 1.10: end flanges / bumper rings (ReStock crewCabin, Large_Crewed_Lab: 1.25 m wall, 1.32 m rings in the outer ~10 cm)
            // would flare the envelope like a trumpet: in the outer 15 cm collar the radius follows the wall's trend from just inside
            bool clampLo = ClampEndCollar(rawR, sliceY, yMin, yMax, ny, true), clampHi = ClampEndCollar(rawR, sliceY, yMin, yMax, ny, false);
            float maxR = 0;
            for (int i = 0; i < ny; i++) maxR = Math.Max(maxR, rawR[i]);
            if (maxR < 0.15f) return null;

            // profile: closing bridges grooves narrower than ~16 cm, then a <= 19 deg ramp (0.35) either side of every ridge
            float dy = (yMax - yMin) / (ny - 1);
            int w = Math.Max(1, Mathf.RoundToInt(0.08f / dy));
            var dil = new float[ny];
            var closedR = new float[ny];
            for (int i = 0; i < ny; i++)
            {
                float m = 0;
                for (int j = Math.Max(0, i - w); j <= Math.Min(ny - 1, i + w); j++) m = Math.Max(m, rawR[j]);
                dil[i] = m;
            }
            for (int i = 0; i < ny; i++)
            {
                float m = float.MaxValue;
                for (int j = Math.Max(0, i - w); j <= Math.Min(ny - 1, i + w); j++) m = Math.Min(m, dil[j]);
                closedR[i] = m;
            }
            int kr = Math.Max(2, Mathf.RoundToInt(0.20f / dy));
            var envR = (float[])closedR.Clone();
            for (int i = 0; i < ny; i++)
            {
                if (!(closedR[i] > closedR[Math.Max(0, i - kr)] + 0.003f && closedR[i] > closedR[Math.Min(ny - 1, i + kr)] + 0.003f)) continue;
                for (int j = 0; j < ny; j++) envR[j] = Math.Max(envR[j], closedR[i] - Math.Abs(sliceY[j] - sliceY[i]) * 0.35f);
            }
            for (int i = 0; i < ny; i++) envR[i] = Math.Max(envR[i], rawR[i]);

            // revolution mesh, ring i at yMin..yMax
            const int seg = 64;
            var outPos = new List<Vector3>(ny * seg + pos.Length);
            var outTri = new List<int>();
            var outOwner = new List<int>();
            var ringY = new float[ny];
            for (int i = 0; i < ny; i++) ringY[i] = i == 0 ? yMin : i == ny - 1 ? yMax : sliceY[i];
            var dirs = new Vector3[seg];
            for (int j = 0; j < seg; j++)
            {
                float ang = 2 * Mathf.PI * j / seg;
                dirs[j] = e1 * Mathf.Cos(ang) + e2 * Mathf.Sin(ang);
            }
            for (int i = 0; i < ny; i++)
                for (int j = 0; j < seg; j++) outPos.Add(center + axis * ringY[i] + dirs[j] * envR[i]);
            // winding picked once on the widest ring: front faces (Unity: Cross(b - a, c - a)) point radially out
            int wi = 0;
            for (int i = 1; i < ny - 1; i++) if (envR[i] > envR[wi]) wi = i;
            if (wi >= ny - 1) wi = ny - 2;
            Vector3 ta = outPos[wi * seg], tb = outPos[wi * seg + 1], tc = outPos[(wi + 1) * seg + 1];
            bool flip = Vector3.Dot(Vector3.Cross(tb - ta, tc - ta), dirs[0] + dirs[1]) <= 0;
            for (int i = 0; i + 1 < ny; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = i * seg + j, b = i * seg + (j + 1) % seg, c = (i + 1) * seg + (j + 1) % seg, d = (i + 1) * seg + j;
                    if (flip) outTri.AddRange(new[] { a, c, b, a, d, c });
                    else outTri.AddRange(new[] { a, b, c, a, c, d });
                    outOwner.Add(targetOwner); outOwner.Add(targetOwner);
                }

            float Env(float y)
            {
                float f = (y - ringY[0]) / Math.Max(dy, 1e-6f);
                if (f <= 0) return envR[0];
                if (f >= ny - 1) return envR[ny - 1];
                int i = (int)f;
                return Mathf.Lerp(envR[i], envR[i + 1], f - i);
            }
            int baseIndex = outPos.Count;
            outPos.AddRange(pos); // ponytail: whole source array appended, unused corners just sit there
            var protPos = new List<Vector3>();
            var protTri = new List<int>();
            for (int t = 0; t < count; t++)
            {
                int ia = tri[3 * t], ib = tri[3 * t + 1], ic = tri[3 * t + 2];
                Vector3 a = pos[ia], b = pos[ib], c = pos[ic];
                if (Own(t) != targetOwner)
                {
                    outTri.Add(baseIndex + ia); outTri.Add(baseIndex + ib); outTri.Add(baseIndex + ic);
                    outOwner.Add(Own(t));
                    continue;
                }
                Vector3 m = (a + b + c) / 3;
                Vector3 fa = Vector3.Cross(b - a, c - a);
                float ym = Y(m);
                // 1.9: axial faces at the ends (stack caps, docking faces, end flanges) get neither hull nor protrusion skin
                if (fa.sqrMagnitude > 1e-24f && Math.Abs(Vector3.Dot(fa.normalized, axis)) > 0.85f && (ym < yMin + 0.02f || ym > yMax - 0.02f)) continue;
                // 1.10: the clamped end flange itself (bumper / handrail ring) gets no protrusion skin either
                if ((clampLo && ym < yMin + EndCollar) || (clampHi && ym > yMax - EndCollar)) continue;
                float ex = Math.Max(R(a) - Env(Y(a)), Math.Max(R(b) - Env(Y(b)), R(c) - Env(Y(c))));
                // 1.13: by its highest corner alone: the lower halves of a bracket's side faces have their centre inside the envelope
                // and stayed bare (white corners beside the skin)
                if (ex > 0.015f)
                {
                    int p0 = protPos.Count;
                    protPos.Add(a); protPos.Add(b); protPos.Add(c);
                    protTri.Add(p0); protTri.Add(p0 + 1); protTri.Add(p0 + 2);
                    continue;
                }
                // 1.9: flat stack caps and ring flanks are never tiled: only the revolved wall (domes are part of it)
            }
            return new SmoothHullResult
            {
                Pos = outPos.ToArray(), Tri = outTri.ToArray(), Owner = outOwner.ToArray(),
                ProtrusionPos = protPos.ToArray(), ProtrusionTri = protTri.ToArray(),
                SliceY = ringY, Radius = envR
            };
        }

        private const float EndCollar = 0.15f;

        // 1.10: clamps rawR in the outer EndCollar of one end to the wall's linear trend from two bands just inside it
        // (0.14..0.245 and 0.245..0.35 m from the end) where it jumps out by more than 1.5 cm. Domes (radius falls) and
        // cones (trend followed) stay as they are. True when something was clamped.
        internal static bool ClampEndCollar(float[] rawR, float[] sliceY, float yMin, float yMax, int ny, bool lo)
        {
            if (yMax - yMin < 0.60f || ny < 8) return false;
            float Dist(int i) => lo ? sliceY[i] - yMin : yMax - sliceY[i];
            float Band(float d0, float d1, out float dc)
            {
                var v = new List<float>();
                float ds = 0;
                for (int i = 0; i < ny; i++) { float d = Dist(i); if (d >= d0 && d <= d1) { v.Add(rawR[i]); ds += d; } }
                dc = v.Count > 0 ? ds / v.Count : 0;
                if (v.Count == 0) return float.NaN;
                v.Sort();
                return v[v.Count / 2];
            }
            float r1 = Band(0.14f, 0.245f, out float d1), r2 = Band(0.245f, 0.35f, out float d2);
            if (float.IsNaN(r1)) return false;
            float slope = float.IsNaN(r2) || d2 - d1 < 1e-3f ? 0 : (r1 - r2) / (d2 - d1); // radius gain per metre towards the end
            bool any = false;
            for (int i = 0; i < ny; i++)
            {
                float d = Dist(i);
                if (d >= EndCollar) continue;
                float pred = r1 + slope * (d1 - d);
                if (rawR[i] > pred + 0.015f) { rawR[i] = pred; any = true; }
            }
            return any;
        }

        // Smoothed normal for a hit made with smooth = false.
        public Vector3 Smooth(SurfaceHit h) => SmoothAt(h.P, h.Triangle);

        // Closest surface point within radius of q, ignoring triangles facing away from refNormal by more than acos(minDot).
        // skip: one triangle slot left out; smooth = false leaves N = FaceN (no smoothing query, for pure presence probes).
        public bool Closest(Vector3 q, float radius, Vector3 refNormal, float minDot, out SurfaceHit hit, bool smooth = true, int skip = -1)
        {
            SurfaceHit best = default;
            float bestD = radius * radius;
            int bestT = -1;
            int n = Gather(q - Vector3.one * radius, q + Vector3.one * radius);
            for (int i = 0; i < n; i++)
            {
                int t = buf[i];
                ref Vector3 fn = ref faceN[t];
                if (t == skip || (float)(fn.x * refNormal.x + fn.y * refNormal.y + fn.z * refNormal.z) < minDot) continue;
                Vector3 p = ClosestPointOnTriangle(q, pos[tri[3 * t]], pos[tri[3 * t + 1]], pos[tri[3 * t + 2]], out _, out _, out _);
                float d = (p - q).sqrMagnitude;
                if (d > bestD) continue;
                bestD = d;
                bestT = t;
                best.P = p;
            }
            if (bestT >= 0) Finish(ref best, bestT, smooth);
            hit = best;
            return bestT >= 0;
        }

        private void Finish(ref SurfaceHit h, int t, bool smooth)
        {
            h.FaceN = faceN[t];
            h.N = smooth ? SmoothAt(h.P, t) : faceN[t];
            h.Owner = owners != null ? owners[t] : 0;
            h.Triangle = t;
        }

        // First hit along a short ray, only triangles whose front faces the ray origin (dot(faceN, -dir) >= minDot).
        // smooth = false leaves N = FaceN (call Smooth later if needed) and saves the smoothing query.
        public bool Raycast(Vector3 origin, Vector3 dir, float maxDist, float minDot, out SurfaceHit hit, bool smooth = true)
        {
            SurfaceHit best = default;
            float bestDist = maxDist;
            int bestT = -1;
            // long rays (overlay: across a cargo bay) in pieces of 4 cells, nearest first: the box around a long diagonal ray
            // holds far too many cells. The first piece with a hit inside it has the nearest hit.
            float piece = Math.Max(4 * cell, 1e-3f);
            Vector3 back = -dir;
            for (float t0 = 0; t0 < maxDist && bestT < 0; t0 += piece)
            {
                float t1 = Math.Min(maxDist, t0 + piece);
                Vector3 a = origin + dir * t0, end = origin + dir * t1;
                int n = Gather(Vector3.Min(a, end), Vector3.Max(a, end));
                for (int i = 0; i < n; i++)
                {
                    int t = buf[i];
                    ref Vector3 fn = ref faceN[t];
                    if ((float)(fn.x * back.x + fn.y * back.y + fn.z * back.z) < minDot) continue;
                    if (!RayTriangle(origin, dir, pos[tri[3 * t]], pos[tri[3 * t + 1]], pos[tri[3 * t + 2]], out float rt, out _, out _)) continue;
                    if (rt > bestDist || rt > t1 + 1e-5f) continue; // beyond this piece: found again (or nearer) in a later one
                    bestDist = rt;
                    bestT = t;
                    best.P = origin + dir * rt;
                }
            }
            if (bestT >= 0) Finish(ref best, bestT, smooth);
            hit = best;
            return bestT >= 0;
        }

        // Distinct triangles of all grid cells touching the box, into buf; returns the count. No allocations.
        private int Gather(Vector3 lo, Vector3 hi)
        {
            query++;
            int n = 0;
            CellMap grid = Grid();
            CellMap.Entry[] entries = grid.Entries;
            Cell(lo, out int x0, out int y0, out int z0);
            Cell(hi, out int x1, out int y1, out int z1);
            for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            for (int z = z0; z <= z1; z++)
            {
                for (int e = grid.First(Key(x, y, z)); e != 0; e = entries[e].Next)
                {
                    int t = entries[e].Value;
                    if (seen[t] == query) continue;
                    seen[t] = query;
                    if (n == buf.Length) Array.Resize(ref buf, n * 2);
                    buf[n++] = t;
                }
            }
            return n;
        }

        private void Cell(Vector3 p, out int x, out int y, out int z)
        {
            x = Mathf.FloorToInt(p.x / cell);
            y = Mathf.FloorToInt(p.y / cell);
            z = Mathf.FloorToInt(p.z / cell);
        }

        private static long Key(int x, int y, int z) => CellMap.Key(x, y, z);

        // 1.12.3: an object on the hull side turned away from the decal (airbrake on a wing's top while the belly is covered) stays
        // bare: the cover a few cm away through a thin wing "reached" it, and its 150 deg skin put tile scraps on its rim and nose.
        // The side is the normal of the hull face nearest the attach node, within 25 cm of it. All in the object's space: n = decal
        // normal, at = attach node.
        // 1.13: a flap on the trailing edge is no such object, though its node may lie nearest the upper bevel: it reaches as far to
        // the decal side as away from it, and no hull is in front of it there. One rule for module and preview.
        public static bool OnFarSide(Vector3[] pos, int[] tri, int[] owner, bool[] obstacle, Vector3 at, Vector3 n)
        {
            float best = 0.25f * 0.25f, near = 0, far = 0;
            Vector3 attachOut = Vector3.zero;
            for (int k = 0; k < owner.Length; k++)
            {
                Vector3 a = pos[tri[3 * k]], b = pos[tri[3 * k + 1]], c = pos[tri[3 * k + 2]];
                if (!obstacle[owner[k]])
                {
                    float da = Vector3.Dot(a - at, n), db = Vector3.Dot(b - at, n), dc = Vector3.Dot(c - at, n);
                    near = Mathf.Max(near, Mathf.Max(da, Mathf.Max(db, dc)));
                    far = Mathf.Max(far, -Mathf.Min(da, Mathf.Min(db, dc)));
                    continue;
                }
                float d2 = (ClosestPointOnTriangle(at, a, b, c, out _, out _, out _) - at).sqrMagnitude;
                Vector3 fn = Vector3.Cross(b - a, c - a);
                if (d2 < best && fn.sqrMagnitude > 1e-12f) { best = d2; attachOut = fn.normalized; }
            }
            if (Vector3.Dot(attachOut, n) >= -0.3f) return false;
            if (near < 0.5f * far) return true;
            float seen = 0, hidden = 0;
            for (int k = 0; k < owner.Length; k++)
            {
                if (obstacle[owner[k]]) continue;
                Vector3 a = pos[tri[3 * k]], b = pos[tri[3 * k + 1]], c = pos[tri[3 * k + 2]];
                float area = Vector3.Dot(Vector3.Cross(b - a, c - a), n);
                if (area <= 0) continue;
                bool hit = false;
                for (int h = 0; h < owner.Length && !hit; h++)
                    hit = obstacle[owner[h]] && RayTriangle((a + b + c) / 3, n, pos[tri[3 * h]], pos[tri[3 * h + 1]], pos[tri[3 * h + 2]], out float t, out _, out _) && t > 0;
                if (hit) hidden += area; else seen += area;
            }
            return hidden > seen;
        }

        // Möller-Trumbore; u, v are the barycentric weights of b and c.
        public static bool RayTriangle(in Vector3 o, in Vector3 d, in Vector3 a, in Vector3 b, in Vector3 c, out float t, out float u, out float v)
        {
            t = u = v = 0;
            float e1x = (float)(b.x - a.x), e1y = (float)(b.y - a.y), e1z = (float)(b.z - a.z);
            float e2x = (float)(c.x - a.x), e2y = (float)(c.y - a.y), e2z = (float)(c.z - a.z);
            float px = (float)(d.y * e2z - d.z * e2y), py = (float)(d.z * e2x - d.x * e2z), pz = (float)(d.x * e2y - d.y * e2x); // d x e2
            float det = (float)(e1x * px + e1y * py + e1z * pz);
            if (det < 1e-12f && det > -1e-12f) return false;
            float inv = 1 / det;
            float sx = (float)(o.x - a.x), sy = (float)(o.y - a.y), sz = (float)(o.z - a.z);
            u = (float)(sx * px + sy * py + sz * pz) * inv;
            if (u < 0 || u > 1) return false;
            float qx = (float)(sy * e1z - sz * e1y), qy = (float)(sz * e1x - sx * e1z), qz = (float)(sx * e1y - sy * e1x); // s x e1
            v = (float)(d.x * qx + d.y * qy + d.z * qz) * inv;
            if (v < 0 || u + v > 1) return false;
            t = (float)(e2x * qx + e2y * qy + e2z * qz) * inv;
            return t >= 0;
        }

        // Ericson, Real-Time Collision Detection 5.1.5; u, v, w are the barycentric weights of a, b, c.
        public static Vector3 ClosestPointOnTriangle(in Vector3 p, in Vector3 a, in Vector3 b, in Vector3 c, out float u, out float v, out float w)
        {
            Vector3 ab, ac, q;
            ab.x = (float)(b.x - a.x); ab.y = (float)(b.y - a.y); ab.z = (float)(b.z - a.z);
            ac.x = (float)(c.x - a.x); ac.y = (float)(c.y - a.y); ac.z = (float)(c.z - a.z);
            q.x = (float)(p.x - a.x); q.y = (float)(p.y - a.y); q.z = (float)(p.z - a.z);
            float d1 = (float)(ab.x * q.x + ab.y * q.y + ab.z * q.z), d2 = (float)(ac.x * q.x + ac.y * q.y + ac.z * q.z);
            if (d1 <= 0 && d2 <= 0) { u = 1; v = 0; w = 0; return a; }

            q.x = (float)(p.x - b.x); q.y = (float)(p.y - b.y); q.z = (float)(p.z - b.z);
            float d3 = (float)(ab.x * q.x + ab.y * q.y + ab.z * q.z), d4 = (float)(ac.x * q.x + ac.y * q.y + ac.z * q.z);
            if (d3 >= 0 && d4 <= d3) { u = 0; v = 1; w = 0; return b; }

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0)
            {
                float t = d1 / (d1 - d3);
                u = 1 - t; v = t; w = 0;
                return a + ab * t;
            }

            q.x = (float)(p.x - c.x); q.y = (float)(p.y - c.y); q.z = (float)(p.z - c.z);
            float d5 = (float)(ab.x * q.x + ab.y * q.y + ab.z * q.z), d6 = (float)(ac.x * q.x + ac.y * q.y + ac.z * q.z);
            if (d6 >= 0 && d5 <= d6) { u = 0; v = 0; w = 1; return c; }

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0)
            {
                float t = d2 / (d2 - d6);
                u = 1 - t; v = 0; w = t;
                return a + ac * t;
            }

            float va = d3 * d6 - d5 * d4;
            if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0)
            {
                float t = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                u = 0; v = 1 - t; w = t;
                return b + (c - b) * t;
            }

            float denom = 1 / (va + vb + vc);
            v = vb * denom;
            w = vc * denom;
            u = 1 - v - w;
            return a + ab * v + ac * w;
        }
    }
}
