using System;
using System.Collections.Generic;
using UnityEngine;

namespace AblatorDecals
{
    // 1.13: the glow lies on the tiles as one more submesh (tile bins + joints) with a brightness per vertex, so it fades smoothly from the
    // belly to the dark top. One colour per tile group, as before, showed ragged steps on round hulls, however fine the groups were.
    internal static class GlowSheet
    {
        // The direction the shield faces at every vertex, blended over the neighbouring tiles so that neither single tiles nor their
        // walls and bevels show: the tile tops' area vectors on a grid of 1.5 tiles, weighted by distance.
        public static Vector3[] Normals(PartTiles t)
        {
            if (t.TileAreaVectors.Length == 0) return t.Normals; // smooth skin over a hull's small parts
            var own = new Vector3[t.Vertices.Length]; // the tile group's direction, for joints their own
            Array.Copy(t.Normals, own, own.Length);
            for (int b = 0; b < t.BinTriangles.Length; b++)
                foreach (int v in t.BinTriangles[b]) own[v] = t.BinNormals[b];

            float sum = 0, squares = 0;
            foreach (Vector3 a in t.TileAreaVectors) { sum += a.magnitude; squares += a.sqrMagnitude; }
            float cell = 1.5f * Mathf.Sqrt(Mathf.Max(squares / Mathf.Max(sum, 1e-9f), 1e-4f));
            // per grid point one sum for each side of a thin wing or sharp edge
            var grid = new Dictionary<(int, int, int), List<Vector3>>();
            for (int b = 0; b < t.BinTriangles.Length; b++)
            {
                int[] tri = t.BinTriangles[b];
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    Vector3 p0 = t.Vertices[tri[i]], p1 = t.Vertices[tri[i + 1]], p2 = t.Vertices[tri[i + 2]];
                    Vector3 area = Vector3.Cross(p1 - p0, p2 - p0);
                    if (Vector3.Dot(area, t.BinNormals[b]) < 0.6f * area.magnitude) continue; // walls
                    Vector3 p = (p0 + p1 + p2) / (3 * cell);
                    int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
                    for (int c = 0; c < 8; c++)
                    {
                        var at = (x + (c & 1), y + (c >> 1 & 1), z + (c >> 2));
                        if (!grid.TryGetValue(at, out List<Vector3> sides)) grid[at] = sides = new List<Vector3>(1);
                        Vector3 part = area * Weight(p, at);
                        int side = 0;
                        while (side < sides.Count && Vector3.Dot(sides[side], area) <= 0.5f * sides[side].magnitude * area.magnitude) side++;
                        if (side == sides.Count) sides.Add(part); else sides[side] += part;
                    }
                }
            }

            var near = new List<Vector3>[8];
            (int, int, int) last = (int.MinValue, 0, 0);
            var smooth = new Vector3[own.Length];
            for (int v = 0; v < own.Length; v++)
            {
                Vector3 p = t.Vertices[v] / cell, n = Vector3.zero;
                var low = (x: Mathf.FloorToInt(p.x), y: Mathf.FloorToInt(p.y), z: Mathf.FloorToInt(p.z));
                if (!low.Equals(last)) // a tile's vertices follow each other
                {
                    last = low;
                    for (int c = 0; c < 8; c++) grid.TryGetValue((low.x + (c & 1), low.y + (c >> 1 & 1), low.z + (c >> 2)), out near[c]);
                }
                for (int c = 0; c < 8; c++)
                {
                    if (near[c] == null) continue;
                    float w = Weight(p, (low.x + (c & 1), low.y + (c >> 1 & 1), low.z + (c >> 2)));
                    foreach (Vector3 s in near[c]) if (Vector3.Dot(s, own[v]) > 0.3f * s.magnitude) n += s * w;
                }
                smooth[v] = n.sqrMagnitude > 1e-20f ? n.normalized : own[v];
            }
            return smooth;
        }

        private static float Weight(Vector3 p, (int x, int y, int z) at) =>
            Mathf.Max(0, 1 - Mathf.Abs(p.x - at.x)) * Mathf.Max(0, 1 - Mathf.Abs(p.y - at.y)) * Mathf.Max(0, 1 - Mathf.Abs(p.z - at.z));
    }
}
