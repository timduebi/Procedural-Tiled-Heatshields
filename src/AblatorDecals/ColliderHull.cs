using System;
using System.Collections.Generic;
using UnityEngine;

namespace AblatorDecals
{
    // 1.12.3: contour-hugging convex prism colliders. A patch of tiles (one body, one normal cluster) becomes the 2D convex hull of
    // its real tile outlines in the patch plane, extruded across the tile thickness, instead of an axis-aligned box whose corners
    // stuck out past swept wing and fin edges. Concave patches (an L around a cut-out, a bay opening) are split until each piece
    // wastes little area, so a hull never bridges a gap. Pure math (no Unity runtime): built on the worker thread, tested in SelfCheck.
    public static class ColliderHull
    {
        public const int MaxRing = 24;           // ring vertices: prism of 48 points, 92 triangles (PhysX convex limit 255)
        public const float MinThick = 0.002f;    // PhysX rejects flat convex meshes

        // Convex hull (Andrew's monotone chain), counter-clockwise, no collinear points.
        public static List<Vector2> Hull(List<Vector2> pts)
        {
            var p = new List<Vector2>(pts);
            p.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var h = new List<Vector2>(2 * p.Count);
            for (int pass = 0; pass < 2; pass++)
            {
                int start = h.Count;
                for (int i = 0; i < p.Count; i++)
                {
                    Vector2 q = pass == 0 ? p[i] : p[p.Count - 1 - i];
                    while (h.Count >= start + 2 && Cross(h[h.Count - 2], h[h.Count - 1], q) <= 1e-9f) h.RemoveAt(h.Count - 1);
                    h.Add(q);
                }
                h.RemoveAt(h.Count - 1); // the last point starts the other chain
            }
            return h;
        }

        // Drops the ring vertex whose removal loses the least area until at most max remain. Removing a vertex of a convex ring
        // only shrinks it, so the collider stays inside the tiles (never grows a corner past an edge).
        public static void Simplify(List<Vector2> ring, int max)
        {
            while (ring.Count > Math.Max(3, max))
            {
                int best = 0;
                float bestLoss = float.MaxValue;
                for (int i = 0; i < ring.Count; i++)
                {
                    float loss = Math.Abs(Cross(ring[(i + ring.Count - 1) % ring.Count], ring[i], ring[(i + 1) % ring.Count]));
                    if (loss < bestLoss) { bestLoss = loss; best = i; }
                }
                ring.RemoveAt(best);
            }
        }

        public static float Area(List<Vector2> ring)
        {
            float a = 0;
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 p = ring[i], q = ring[(i + 1) % ring.Count];
                a += p.x * q.y - q.x * p.y;
            }
            return Math.Abs(a) * 0.5f;
        }

        // Prism points: the ring at depth lo, then the same ring at hi, in the frame (right, up, n) about o.
        public static Vector3[] Prism(List<Vector2> ring, Vector3 o, Vector3 right, Vector3 up, Vector3 n, float lo, float hi)
        {
            if (hi - lo < MinThick) { float mid = (lo + hi) * 0.5f; lo = mid - MinThick * 0.5f; hi = mid + MinThick * 0.5f; }
            var v = new Vector3[2 * ring.Count];
            for (int i = 0; i < ring.Count; i++)
            {
                Vector3 p = o + right * ring[i].x + up * ring[i].y;
                v[i] = p + n * lo;
                v[i + ring.Count] = p + n * hi;
            }
            return v;
        }

        // Outward triangles of a prism from Prism, ring counter-clockwise in (right, up) with n = right x up; front face normal
        // = Cross(b - a, c - a) as Unity's RecalculateNormals.
        public static int[] Triangles(int ring)
        {
            var t = new List<int>(3 * (4 * ring - 4));
            for (int i = 1; i + 1 < ring; i++)
            {
                t.Add(0); t.Add(i + 1); t.Add(i);                      // bottom, faces -n
                t.Add(ring); t.Add(ring + i); t.Add(ring + i + 1);     // top, faces +n
            }
            for (int i = 0; i < ring; i++)
            {
                int j = (i + 1) % ring;
                t.Add(i); t.Add(j); t.Add(ring + i);
                t.Add(j); t.Add(ring + j); t.Add(ring + i);
            }
            return t.ToArray();
        }

        // A patch of footprints (each: points of one tile in decal space) in one plane frame (x = dot(p, right), y = dot(p, up)).
        // A piece whose hull holds a sample point no tile covers (covered: the cover's own tiles near the patch, any patch, so the
        // lattice zigzag between patches does not count) is cut in two at the median of its longer extent, recursively, so no hull
        // spans a gap beyond the cover's edge, a cut-out or a bay opening. spacing: sample grid step. Item index lists, one per piece.
        public static List<List<int>> Split(List<Vector3[]> items, Vector3 right, Vector3 up, Func<Vector2, bool> covered, float spacing)
        {
            var result = new List<List<int>>();
            var all = new List<int>(items.Count);
            var flatItems = new Vector2[items.Count][];
            var centre = new Vector2[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                all.Add(i);
                Vector3[] src = items[i];
                var fp = new Vector2[src.Length];
                Vector2 c = Vector2.zero;
                for (int k = 0; k < src.Length; k++)
                {
                    var q = new Vector2(Vector3.Dot(src[k], right), Vector3.Dot(src[k], up));
                    fp[k] = q;
                    c += q;
                }
                flatItems[i] = fp;
                centre[i] = src.Length > 0 ? c / src.Length : Vector2.zero;
            }
            var stack = new Stack<List<int>>();
            stack.Push(all);
            var pts = new List<Vector2>();
            while (stack.Count > 0)
            {
                List<int> piece = stack.Pop();
                if (piece.Count <= 1) { if (piece.Count == 1) result.Add(piece); continue; }
                pts.Clear();
                foreach (int i in piece) pts.AddRange(flatItems[i]);
                List<Vector2> hull = Hull(pts);
                if (hull.Count < 3 || Covered(hull, covered, spacing)) { result.Add(piece); continue; }
                Vector2 lo = Vector2.one * float.MaxValue, hi = Vector2.one * float.MinValue;
                foreach (int i in piece) { lo = Vector2.Min(lo, centre[i]); hi = Vector2.Max(hi, centre[i]); }
                bool alongX = hi.x - lo.x >= hi.y - lo.y;
                piece.Sort((a, b) => (alongX ? centre[a].x : centre[a].y).CompareTo(alongX ? centre[b].x : centre[b].y));
                int half = piece.Count / 2;
                stack.Push(piece.GetRange(0, half));
                stack.Push(piece.GetRange(half, piece.Count - half));
            }
            return result;
        }

        // every grid sample inside the (convex, counter-clockwise) hull is covered; at most ~400 samples (the step grows with the hull)
        private static bool Covered(List<Vector2> hull, Func<Vector2, bool> covered, float spacing)
        {
            Vector2 lo = hull[0], hi = hull[0];
            foreach (Vector2 p in hull) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            float h = Math.Max(spacing, Mathf.Sqrt(Math.Max(Area(hull), 1e-8f) / 400f));
            for (float y = lo.y + 0.5f * h; y < hi.y; y += h)
                for (float x = lo.x + 0.5f * h; x < hi.x; x += h)
                {
                    var q = new Vector2(x, y);
                    bool inside = true;
                    for (int i = 0; i < hull.Count && inside; i++) inside = Cross(hull[i], hull[(i + 1) % hull.Count], q) >= 0;
                    if (inside && !covered(q)) return false;
                }
            return true;
        }

        // distance from q to a convex polygon (counter-clockwise), 0 inside
        public static float Distance(List<Vector2> poly, Vector2 q)
        {
            bool inside = poly.Count >= 3;
            float best = float.MaxValue;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count], ab = b - a;
                if (Cross(a, b, q) < 0) inside = false;
                float t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0;
                best = Math.Min(best, (a + ab * t - q).sqrMagnitude);
            }
            return inside ? 0 : Mathf.Sqrt(best);
        }

        private static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);

#if !ABLATORDECALS_PURE
        // The prism as a convex MeshCollider mesh in the collider object's local space (decalToLocal: decal space -> local).
        // The caller owns the mesh and destroys it with the collider.
        public static Mesh ToMesh(Vector3[] prism, Matrix4x4 decalToLocal)
        {
            var v = new Vector3[prism.Length];
            for (int i = 0; i < v.Length; i++) v[i] = decalToLocal.MultiplyPoint3x4(prism[i]);
            var m = new Mesh { name = "AblativeDecalColliderHull", vertices = v, triangles = Triangles(prism.Length / 2) };
            m.RecalculateBounds();
            return m;
        }
#endif
    }
}
