using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AblatorDecals
{
    // 1.13: the edge of a wing (chamfers, rounded nose, tip, root). Its faces are too narrow for the lattice, and strips measured by rays
    // tore at every corner and slanted end. Here they are tiled from the hull's own triangles: the crease to the broad face is divided
    // evenly, planes across it cut the edge into slices, and each slice is laid with flat tiles, one per face or group of faces that is
    // flat within the gap limit. So every tile ends exactly on a crease, a corner, a cut or the wrap limit.
    public partial class TileBuilder
    {
        private bool[] hullEdge;    // per hull triangle: a face of the edge, no lattice there (null: not a wing)
        // the same triangles again, and those split off at the pointed ends of the broad hull (SplitTips) behind them:
        private bool[] edgeTri;
        private int[] edgeLink;     // three per triangle: the one across its side k, k + 1 (-1: none within the cover)
        private int[] deckOf;       // the piece of broad hull (its number) it belongs to or is tiled from
        private int[] triBody, triFrom; // body, hull triangle it is a part of
        private Vector3[] triCorner, triN;
        private readonly List<(Vector4 plane, HashSet<int> tris)> tips = new List<(Vector4, HashSet<int>)>(); // pointed ends: hull triangles, > 0 beyond the cut
        private List<List<(Vector3 p, int beyond)>>[] bare; // per edge triangle: what no slice has taken yet, convex pieces
        private readonly List<LaidTile> laid = new List<LaidTile>();
        private readonly List<(Vector3 a, Vector3 b, LaidTile l, int k)> creases = new List<(Vector3, Vector3, LaidTile, int)>(); // crease to the broad hull under side k of an edge tile
        private readonly List<(List<int> sides, bool closed, bool own)> creaseRims = new List<(List<int>, bool, bool)>(); // creases round the broad hull: sides of its triangles, in order; own: the edge is tiled from there
        private const int Open = -1, Side = -2; // what lies beyond a side of an EdgePiece, else the triangle there
        private const float RimInset = 0.0005f;

        private class EdgePiece // part of one hull triangle inside a slice
        {
            public int Tri;
            public List<(Vector3 p, int beyond)> Poly;
            public float Area;
        }

        private class EdgeGroup // pieces under one tile
        {
            public readonly List<EdgePiece> Pieces = new List<EdgePiece>();
            public Vector3 Sum;      // area vector
            public float Area;
            public int Order;        // place in the slice
            public Vector3 N => Sum.normalized;
        }

        private class LaidTile // edge tile and how far each of its sides moves out in the end
        {
            public Tile T;
            public float[] Shift;
            public bool[] Met; // Shift known from the very tile beyond
            public void Meet(int k, float w)
            {
                Shift[k] = Met[k] ? Math.Max(Shift[k], w) : w;
                Met[k] = true;
            }
        }

        private bool OnEdge(SurfaceHit h) => hullEdge != null && (hullEdge[h.Triangle] || tips.Exists(t => t.tris.Contains(h.Triangle) && PlaneDistance(t.plane, h.P) > 0));
        private static long PointKey(Vector3 p) => HashKey(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
        private static int Next(int x) => x / 3 * 3 + (x + 1) % 3; // corner after corner x of the same triangle
        private float SideLength(int x) => (triCorner[Next(x)] - triCorner[x]).magnitude;

        // ---------- which faces ----------

        private void FindEdges()
        {
            if (!S.Wing || HasClip) return;
            int count = wrapIn.Length;
            triCorner = new Vector3[3 * count];
            triN = new Vector3[count];
            triFrom = new int[count];
            triBody = new int[count];
            int[] body = triBody;
            for (int k = 0; k < count; k++)
            {
                triFrom[k] = k;
                body[k] = wrapIn[k] && surface.Triangle(k, out triCorner[3 * k], out triCorner[3 * k + 1], out triCorner[3 * k + 2], out triN[k], out int o) && !Inner(k) ? o : -9;
            }
            LinkSides();

            // flat faces; the two halves of a slightly twisted long quad are one (shuttle strake)
            int[] face = Pieces(x =>
            {
                float dot = Vector3.Dot(triN[x / 3], triN[edgeLink[x]]), len = SideLength(x) + 1e-4f;
                bool Longest(int k) => len > SideLength(3 * k) && len > SideLength(3 * k + 1) && len > SideLength(3 * k + 2);
                return dot > 0.9976f || dot > 0.978f && Longest(x / 3) && Longest(edgeLink[x]);
            });
            var faces = new Dictionary<int, List<int>>();
            for (int k = 0; k < count; k++)
            {
                if (body[k] == -9) continue;
                if (!faces.TryGetValue(face[k], out List<int> l)) faces[face[k]] = l = new List<int>();
                l.Add(k);
            }
            // the lattice takes the faces at least 2.2 tiles wide (but no walls: the one behind the built-in rudder of the shuttle's fin is as wide,
            // and lattice cells hanging over its edge left holes along the hinge), those over 0.9 tile next to them without a crease, and any that hardly
            // bends away from one of them
            var broad = new HashSet<int>();
            var width = new Dictionary<int, float>();
            foreach (var f in faces) if ((width[f.Key] = FaceWidth(f.Key, f.Value, face)) >= 2.2f * s) broad.Add(f.Key);
            if (broad.Count > 1)
            {
                Vector3 deckN = triN[broad.OrderByDescending(f => faces[f].Sum(k => Vector3.Cross(triCorner[3 * k + 1] - triCorner[3 * k], triCorner[3 * k + 2] - triCorner[3 * k]).magnitude)).First()];
                broad.RemoveWhere(f => Math.Abs(Vector3.Dot(triN[f], deckN)) < 0.6f && Vector3.Dot(triN[f], decalN) <= 0.7f); // not the face the decal sits on (a winglet)
            }
            if (broad.Count == 0) // a narrow root beside a moving surface (canards): its widest face on the decal's side
            {
                int widest = -1;
                foreach (var f in faces)
                    if (Vector3.Dot(triN[f.Value[0]], decalN) > 0.7f && (widest < 0 || width[f.Key] > width[widest])) widest = f.Key;
                if (widest >= 0) broad.Add(widest);
            }
            var lattice = new HashSet<int>(broad);
            for (bool more = true; more;)
            {
                more = false;
                foreach (var f in faces)
                {
                    if (lattice.Contains(f.Key)) continue;
                    foreach (int k in f.Value)
                        for (int x = 3 * k; x < 3 * k + 3 && !lattice.Contains(f.Key); x++)
                        {
                            int j = edgeLink[x];
                            if (j < 0 || !lattice.Contains(face[j])) continue;
                            float dot = Vector3.Dot(triN[k], triN[j]);
                            if (width[f.Key] >= 0.9f * s && dot >= cosCrease || broad.Contains(face[j]) && dot >= 0.985f) { lattice.Add(f.Key); more = true; }
                        }
                }
            }
            if (lattice.Count == 0) return;
            // each edge face belongs to the broad hull the fewest folds away, the decal's side first
            int[] deck = Pieces(x => lattice.Contains(face[x / 3]) && lattice.Contains(face[edgeLink[x]]) && Vector3.Dot(triN[x / 3], triN[edgeLink[x]]) >= cosCrease);
            deckOf = new int[count];
            var reach = new List<int>();
            for (int k = 0; k < count; k++)
            {
                deckOf[k] = body[k] != -9 && lattice.Contains(face[k]) ? deck[k] : -1;
                if (deckOf[k] >= 0) reach.Add(k);
            }
            reach.Sort((p, q) => Vector3.Dot(triN[q], decalN).CompareTo(Vector3.Dot(triN[p], decalN)));
            edgeTri = new bool[count];
            while (reach.Count > 0)
            {
                var fold = new List<int>(); // reached over a fold: next round
                for (int i = 0; i < reach.Count; i++)
                    for (int x = 3 * reach[i]; x < 3 * reach[i] + 3; x++)
                    {
                        int j = edgeLink[x];
                        if (j < 0 || deckOf[j] >= 0) continue;
                        deckOf[j] = deckOf[reach[i]];
                        edgeTri[j] = true;
                        foreach (int k in faces[face[j]])
                            if (deckOf[k] < 0) { deckOf[k] = deckOf[j]; edgeTri[k] = true; fold.Add(k); }
                        fold.Add(j);
                    }
                reach = fold;
            }
            hullEdge = edgeTri;
            FindRims();
            SplitTips();
        }

        // 1.13: a wall inside the wing, between two bodies it is made of (R8 winglet): towards both decks one sees faces from their inside. Tiles
        // on it looked out of the deck as ledges, and cut the lattice there.
        private bool Inner(int k)
        {
            Vector3 c = (triCorner[3 * k] + triCorner[3 * k + 1] + triCorner[3 * k + 2]) / 3;
            for (int x = 3 * k; x < 3 * k + 3; x++)
                foreach (int side in new[] { 1, -1 })
                {
                    Vector3 d = triN[k] * 0.5f + decalN * (0.866f * side);
                    if (!surface.Raycast(Vector3.Lerp(triCorner[x], c, 0.3f) + triN[k] * 0.001f, d, 5f, -1.01f, out SurfaceHit h, false) || Vector3.Dot(h.FaceN, d) <= 0) return false;
                }
            return true;
        }

        private void LinkSides()
        {
            var sides = new Dictionary<(long, long), List<int>>();
            for (int x = 0; x < triCorner.Length; x++)
            {
                if (triBody[x / 3] == -9) continue;
                var key = SideKey(x);
                if (key.Item1 == key.Item2) continue;
                if (!sides.TryGetValue(key, out List<int> l)) sides[key] = l = new List<int>(2);
                l.Add(x);
            }
            // 1.13: a sliver that only closes the mesh (0.3 mm wide on the R8 winglet) has a normal by chance: a crease across the flat deck, with a
            // black wedge beside it. It goes with the two faces along its long sides that fit each other best (inner walls may end there too).
            bool Sliver(int k, out int x) // x: its short side
            {
                x = 3 * k;
                for (int y = x + 1; y < 3 * k + 3; y++) if (SideLength(y) < SideLength(x)) x = y;
                return Vector3.Cross(triCorner[Next(x)] - triCorner[x], triCorner[Next(Next(x))] - triCorner[x]).magnitude < 0.0015f * SideLength(Next(x));
            }
            for (int k = 0; k < triBody.Length; k++)
            {
                if (triBody[k] == -9 || !Sliver(k, out int x)) continue;
                float best = 0;
                if (sides.TryGetValue(SideKey(Next(x)), out List<int> l1) && sides.TryGetValue(SideKey(Next(Next(x))), out List<int> l2))
                    foreach (int p in l1)
                        foreach (int q in l2)
                            if (p / 3 != k && q / 3 != k && triBody[p / 3] == triBody[k] && triBody[q / 3] == triBody[k] && !Sliver(p / 3, out _) && !Sliver(q / 3, out _) &&
                                Vector3.Dot(triN[p / 3], triN[q / 3]) is float dot && dot > best) { best = dot; triN[k] = triN[p / 3]; }
            }
            edgeLink = new int[triCorner.Length];
            for (int x = 0; x < edgeLink.Length; x++) edgeLink[x] = Open;
            foreach (List<int> l in sides.Values)
                foreach (int x in l)
                {
                    float best = -2;
                    foreach (int y in l)
                    {
                        float dot = Vector3.Dot(triN[x / 3], triN[y / 3]);
                        if (y / 3 != x / 3 && triBody[y / 3] == triBody[x / 3] && dot > best) { best = dot; edgeLink[x] = y / 3; }
                    }
                }
        }

        private (long, long) SideKey(int x)
        {
            long p = PointKey(triCorner[x]), q = PointKey(triCorner[Next(x)]);
            return p < q ? (p, q) : (q, p);
        }

        // Pieces of the hull joined over the sides for which join says so; per triangle the number of its piece.
        private int[] Pieces(Func<int, bool> join)
        {
            var set = new int[edgeLink.Length / 3];
            for (int k = 0; k < set.Length; k++) set[k] = k;
            int Find(int k) { while (set[k] != k) k = set[k] = set[set[k]]; return k; }
            for (int x = 0; x < edgeLink.Length; x++)
                if (edgeLink[x] >= 0 && join(x)) set[Find(x / 3)] = Find(edgeLink[x]);
            for (int k = 0; k < set.Length; k++) set[k] = Find(k);
            return set;
        }

        // Width of a flat face: twice the largest distance of a point on it from its border, measured up to 2.2 tiles.
        private float FaceWidth(int key, List<int> tris, int[] face)
        {
            float enough = 1.1f * s, room = 0;
            var rim = new List<int>();
            foreach (int k in tris) for (int x = 3 * k; x < 3 * k + 3; x++) if (edgeLink[x] < 0 || face[edgeLink[x]] != key) rim.Add(x);
            foreach (int k in tris)
            {
                int x = 3 * k;
                for (int y = x + 1; y < 3 * k + 3; y++) if (SideLength(y) > SideLength(x)) x = y;
                int m = Mathf.Clamp(Mathf.CeilToInt(SideLength(x) / (0.25f * s)), 4, 200);
                for (int i = 1; i < m && room < enough; i++)
                    foreach (float v in new[] { 0, 0.12f, 0.33f })
                    {
                        Vector3 q = Vector3.Lerp(Vector3.Lerp(triCorner[x], triCorner[Next(x)], (float)i / m), triCorner[Next(Next(x))], v);
                        float d = enough;
                        for (int r = 0; r < rim.Count && d > room; r++) d = Math.Min(d, SegmentDistance(q, triCorner[rim[r]], triCorner[Next(rim[r])]));
                        room = Math.Max(room, d);
                    }
            }
            return 2 * room;
        }

        private static float SegmentDistance(Vector3 q, Vector3 a, Vector3 b)
        {
            Vector3 e = b - a;
            return (a + e * Mathf.Clamp01(Vector3.Dot(q - a, e) / Math.Max(e.sqrMagnitude, 1e-12f)) - q).magnitude;
        }

        // ---------- slices ----------

        private void FindRims()
        {
            creaseRims.Clear();
            var starts = new Dictionary<long, List<int>>();
            var ends = new HashSet<long>();
            var free = new HashSet<int>();
            bool Own(int x) => deckOf[x / 3] == deckOf[edgeLink[x]];
            for (int x = 0; x < edgeLink.Length; x++)
            {
                int j = edgeLink[x];
                if (j < 0 || !edgeTri[j] || edgeTri[x / 3] || triBody[x / 3] == -9) continue;
                free.Add(x);
                long key = PointKey(triCorner[x]);
                if (!starts.TryGetValue(key, out List<int> l)) starts[key] = l = new List<int>(1);
                l.Add(x);
                ends.Add(PointKey(triCorner[Next(x)]));
            }
            var order = new List<int>(free);
            order.Sort((p, q) => ends.Contains(PointKey(triCorner[p])).CompareTo(ends.Contains(PointKey(triCorner[q])))); // open ends first
            foreach (int first in order)
            {
                if (!free.Remove(first)) continue;
                var chain = new List<int> { first };
                while (starts.TryGetValue(PointKey(triCorner[Next(chain[chain.Count - 1])]), out List<int> l))
                {
                    int next = l.FindIndex(y => free.Contains(y) && deckOf[y / 3] == deckOf[first / 3] && Own(y) == Own(first));
                    if (next < 0) break;
                    chain.Add(l[next]);
                    free.Remove(l[next]);
                }
                creaseRims.Add((chain, PointKey(triCorner[Next(chain[chain.Count - 1])]) == PointKey(triCorner[first]), Own(first)));
            }
        }

        private Vector3 SideDir(int x) => (triCorner[Next(x)] - triCorner[x]).normalized;

        // Straight or gently bent parts of a crease between its corners. A short one between two corners belongs to the corner: not in main.
        private List<CreaseRun> Runs(List<int> chain, bool closed, out List<CreaseRun> main)
        {
            var runs = new List<CreaseRun>();
            CreaseRun run = null;
            for (int i = 0; i < chain.Count; i++)
            {
                if (run == null || Vector3.Dot(SideDir(chain[i]), SideDir(chain[i - 1])) < 0.906f) runs.Add(run = new CreaseRun());
                run.Sides.Add(chain[i]);
                run.Length += SideLength(chain[i]);
            }
            if (closed && runs.Count > 1 && Vector3.Dot(SideDir(chain[0]), SideDir(chain[chain.Count - 1])) >= 0.906f)
            {
                runs[0].Sides.InsertRange(0, run.Sides);
                runs[0].Length += run.Length;
                runs.RemoveAt(runs.Count - 1);
            }
            main = runs.FindAll(r => r.Length >= 0.5f * s);
            if (main.Count == 0) main = runs;
            return runs;
        }

        // Pointed ends of the broad hull (nose of a strake, tip of a delta wing): from where it gets narrower than 0.7 tile on it is tiled
        // with the edge. A lattice cell got there only by luck, and left a splinter or a hole.
        private void SplitTips()
        {
            float wide = 0.7f * s;
            var cutAt = new List<(Vector4 plane, int side)>();
            foreach (var (chain, closed, own) in creaseRims)
            {
                if (!own) continue;
                Runs(chain, closed, out List<CreaseRun> main);
                for (int i = 0; i < main.Count; i++)
                {
                    int j = (i + 1) % main.Count;
                    if (j == i || j == 0 && !closed) continue;
                    List<int> to = main[i].Sides, from = main[j].Sides;
                    int last = to[to.Count - 1], next = from[0];
                    Vector3 d1 = SideDir(last), d2 = SideDir(next), ahead = (d1 - d2).normalized;
                    if (Vector3.Dot(d1, d2) > -0.5f || Vector3.Dot(Vector3.Cross(d1, d2), triN[last / 3] + triN[next / 3]) <= 0.1f) continue; // blunt, or a notch or slit (hinge gap)
                    float tip = Math.Max(Vector3.Dot(triCorner[Next(last)], ahead), Vector3.Dot(triCorner[next], ahead)), depth = 0;
                    // where the crease passes at this depth behind the tip
                    bool At(List<int> run, float at, out Vector3 p)
                    {
                        foreach (int x in run)
                        {
                            float a = Vector3.Dot(triCorner[x], ahead) - at, b = Vector3.Dot(triCorner[Next(x)], ahead) - at;
                            p = Vector3.Lerp(triCorner[x], triCorner[Next(x)], a / (a - b));
                            if (a <= 0 != b <= 0) return true;
                        }
                        p = default;
                        return false;
                    }
                    // (two points side by side: down to where the crease turns back between them)
                    float end = tip - Math.Max(Vector3.Dot(triCorner[to[0]], ahead), Vector3.Dot(triCorner[Next(from[from.Count - 1])], ahead)) - 0.002f, width = 0;
                    while (depth < end && width < wide)
                    {
                        depth = Math.Min(depth + 0.1f * s, end);
                        if (At(to, tip - depth, out Vector3 p1) && At(from, tip - depth, out Vector3 p2)) width = (p1 - p2).magnitude;
                    }
                    if (depth > 0.3f * s) cutAt.Add((new Vector4(ahead.x, ahead.y, ahead.z, depth - tip), last));
                }
            }
            foreach (var (plane, side) in cutAt)
            {
                // the broad hull beyond the plane, from the tip on
                var tip = new HashSet<int> { side / 3 };
                var todo = new Queue<int>(tip);
                var across = new Dictionary<(long, long), Vector3>();
                while (todo.Count > 0)
                {
                    int k = todo.Dequeue();
                    for (int x = 3 * k; x < 3 * k + 3; x++)
                    {
                        float a = PlaneDistance(plane, triCorner[x]), b = PlaneDistance(plane, triCorner[Next(x)]);
                        if (Math.Max(a, b) < 0.001f) continue;
                        if (Math.Min(a, b) < -0.001f) across[SideKey(x)] = Vector3.Lerp(triCorner[x], triCorner[Next(x)], a / (a - b));
                        int j = edgeLink[x];
                        if (j >= 0 && !edgeTri[j] && deckOf[j] == deckOf[k] && tip.Add(j)) todo.Enqueue(j);
                    }
                }
                foreach (var at in across)
                    for (int k = 0, n = edgeTri.Length; k < n; k++)
                        for (int x = 3 * k; x < 3 * k + 3; x++)
                        {
                            if (triBody[k] == -9 || SideKey(x) != at.Key) continue;
                            if (SplitTriangle(x, at.Value) is int part && tip.Contains(k)) tip.Add(part);
                            break;
                        }
                var from = new HashSet<int>();
                foreach (int k in tip)
                {
                    from.Add(triFrom[k]);
                    if (PlaneDistance(plane, (triCorner[3 * k] + triCorner[3 * k + 1] + triCorner[3 * k + 2]) / 3) > 0) edgeTri[k] = true;
                }
                tips.Add((plane, from));
                LinkSides();
            }
            if (cutAt.Count > 0) FindRims();
        }

        // Triangle split in two from a point on its side x to the corner opposite; the number of the new one.
        private int SplitTriangle(int x, Vector3 p)
        {
            int k = x / 3, n = edgeTri.Length;
            if (n == hullEdge.Length) edgeTri = (bool[])edgeTri.Clone();
            Array.Resize(ref triCorner, 3 * n + 3);
            Array.Resize(ref triN, n + 1);
            Array.Resize(ref triBody, n + 1);
            Array.Resize(ref triFrom, n + 1);
            Array.Resize(ref deckOf, n + 1);
            Array.Resize(ref edgeTri, n + 1);
            triN[n] = triN[k]; triBody[n] = triBody[k]; triFrom[n] = triFrom[k]; deckOf[n] = deckOf[k]; edgeTri[n] = edgeTri[k];
            triCorner[3 * n] = p;
            triCorner[3 * n + 1] = triCorner[Next(x)];
            triCorner[3 * n + 2] = triCorner[Next(Next(x))];
            triCorner[Next(x)] = p;
            return n;
        }

        // The lattice cell of t less what lies beyond the creases: cut along the very line (rays found it only within some mm, and askew).
        private void CutAtRims(Tile t)
        {
            float reach = 2 * s;
            t.AtRim = false;
            int deck = surface.Closest(t.W.P, 0.01f, t.W.N, 0f, out SurfaceHit on) && !hullEdge[on.Triangle] ? deckOf[on.Triangle] : -1;
            bool Close(int x)
            {
                if (deck >= 0 && deckOf[x / 3] != deck) return false;
                Vector3 m = (triCorner[x] + triCorner[Next(x)]) / 2;
                float r = reach + SideLength(x) / 2;
                return (m - t.C).sqrMagnitude < r * r && Vector3.Dot(triN[x / 3], t.N) > 0.5f && SegmentDistance(t.C, triCorner[x], triCorner[Next(x)]) < reach;
            }
            foreach (var (sides, closed, _) in creaseRims)
            {
                int n = sides.Count, begin = 0;
                if (closed) while (begin < n && Close(sides[begin])) begin++; // start a lap outside the reach
                if (begin == n) begin = 0;
                for (int i = 0; i < n; i++)
                {
                    if (!Close(sides[(begin + i) % n])) continue;
                    var line = new List<Vector2> { To2(t, triCorner[sides[(begin + i) % n]]) };
                    int first = i;
                    for (; i < n && Close(sides[(begin + i) % n]); i++) line.Add(To2(t, triCorner[Next(sides[(begin + i) % n])]));
                    // where the crease ends at the end of the hull the cut runs on
                    void RunOn(int end, int before)
                    {
                        Vector2 d = (line[end] - line[before]).normalized;
                        if (d != Vector2.zero && !Drop(t, line[end] + d * 0.005f, out _)) line[end] += d * reach;
                    }
                    if (!closed && first == 0) RunOn(0, 1);
                    if (!closed && i == n) RunOn(line.Count - 1, line.Count - 2);
                    if (Vector3.Dot(Vector3.Cross(t.U, t.V), t.N) < 0) line.Reverse(); // the hull on the left
                    // half a mm inside, so that the rays down from the outline meet the broad hull; made up for in EdgeTiles
                    var inside = new List<Vector2>();
                    for (int k = 0; k < line.Count; k++)
                    {
                        Vector2 d1 = (line[Math.Max(k, 1)] - line[Math.Max(k, 1) - 1]).normalized, d2 = (line[Math.Min(k + 1, line.Count - 1)] - line[Math.Min(k + 1, line.Count - 1) - 1]).normalized;
                        inside.Add(line[k] + new Vector2(-d1.y - d2.y, d1.x + d2.x) * (RimInset / Math.Max(1 + Vector2.Dot(d1, d2), 0.3f)));
                    }
                    CutAlong(t, inside);
                }
            }
        }

        // Outline of t (counterclockwise) cut along a line crossing it, kept to the left of it.
        private static void CutAlong(Tile t, List<Vector2> line)
        {
            float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
            var path = new List<Vector2>(); // the line since it came in
            int inAt = -1;
            float inPart = 0;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                if (inAt >= 0) path.Add(line[i]);
                float done = -1;
                while (true)
                {
                    // the next crossing on this stretch: in while outside, out while inside
                    Vector2 a = line[i], d = line[i + 1] - a;
                    int m = t.O.Length, at = -1;
                    float when = 1, part = 0;
                    for (int k = 0; k < m; k++)
                    {
                        Vector2 p = t.O[k], e = t.O[(k + 1) % m] - p;
                        float det = Cross(e, d);
                        if (inAt < 0 ? det <= 1e-9f : det >= -1e-9f) continue;
                        float x = Cross(e, p - a) / det, y = Cross(d, p - a) / det;
                        if (x > done && x >= 0 && x < when && y >= 0 && y <= 1) { when = x; part = y; at = k; }
                    }
                    if (at < 0) break;
                    done = when + 1e-6f;
                    path.Add(a + d * when);
                    if (inAt < 0) { inAt = at; inPart = part; continue; }
                    var o = new List<Vector2>(path);
                    var tags = new List<int>();
                    foreach (Vector2 _ in path) tags.Add(TagCut);
                    tags[tags.Count - 1] = t.Tags[at];
                    if (at != inAt || inPart < part)
                        for (int k = (at + 1) % m; ; k = (k + 1) % m)
                        {
                            o.Add(t.O[k]);
                            tags.Add(t.Tags[k]);
                            if (k == inAt) break;
                        }
                    path.Clear();
                    inAt = -1;
                    for (int k = o.Count - 1; k >= 0 && o.Count > 3; k--)
                        if ((o[(k + 1) % o.Count] - o[k]).sqrMagnitude < 1e-8f) { o.RemoveAt(k); tags.RemoveAt(k); }
                    t.O = o.ToArray();
                    t.Tags = tags.ToArray();
                    t.AtRim = true;
                }
            }
        }

        private class CreaseRun // straight or gently bent part of a crease between two corners
        {
            public List<int> Sides = new List<int>(); // sides of the broad hull's triangles, in order
            public float Length;
        }

        private void EdgeTiles()
        {
            if (edgeTri == null) return;
            bare = new List<List<(Vector3 p, int beyond)>>[edgeTri.Length];
            for (int k = 0; k < bare.Length; k++)
            {
                if (!edgeTri[k]) continue;
                var poly = new List<(Vector3 p, int beyond)>();
                for (int x = 3 * k; x < 3 * k + 3; x++) poly.Add((triCorner[x], edgeLink[x]));
                if (cuts != null) foreach (Vector4 c in cuts) poly = Keep(poly, c, Open);
                bare[k] = new List<List<(Vector3 p, int beyond)>> { poly };
            }
            foreach (var (sides, closed, own) in creaseRims) if (own) Crease(sides, closed);
            // what no slice reached
            for (int k = 0; k < bare.Length; k++)
            {
                if (bare[k] == null || bare[k].Count == 0) continue;
                int x = 3 * k;
                for (int y = x + 1; y < 3 * k + 3; y++) if (SideLength(y) > SideLength(x)) x = y;
                LayTiles(Slice(new List<int> { k }, deckOf[k], null, null), (triCorner[Next(x)] - triCorner[x]).normalized);
            }
            // tiles meet with their tops: neighbours in a slice and of the next one, on a bent crease or round a corner
            foreach (LaidTile l in laid)
                for (int k = 0; k < l.Shift.Length; k++)
                {
                    Tile t = l.T;
                    if (t.Tags[k] == TagCut) continue;
                    Vector3 mid = To3(t, (t.O[k] + t.O[(k + 1) % l.Shift.Length]) / 2);
                    foreach (Tile o in Near(mid, hashCell))
                    {
                        if (o == t || !o.Strip) continue;
                        for (int j = 0; j < o.O.Length; j++)
                            if (o.Tags[j] != TagCut && SegmentDistance(mid, To3(o, o.O[j]), To3(o, o.O[(j + 1) % o.O.Length])) < 0.004f) l.Meet(k, Meet(t, k, o.TileN, o));
                    }
                }
            // and those of the broad hull with the edge tiles beyond the crease
            foreach (Tile t in tiles)
            {
                if (!t.Drawn || t.Strip) continue;
                int m = t.O.Length;
                float[] w = null;
                for (int k = 0; k < m; k++)
                {
                    if (t.Tags[k] != TagCut) continue;
                    Vector3 a = t.SegHull[k][0], b = t.SegHull[(k + 1) % m][0], mid = (a + b) / 2;
                    foreach (var c in creases)
                    {
                        Vector3 mc = (c.a + c.b) / 2;
                        if ((mid - mc).sqrMagnitude > 4 * s * s) continue;
                        bool under = SegmentDistance(mid, c.a, c.b) < 0.004f;
                        if (!under && SegmentDistance(mc, a, b) > 0.004f || Mathf.Abs(Vector3.Dot((b - a).normalized, (c.b - c.a).normalized)) < 0.95f) continue;
                        c.l.Meet(c.k, Meet(c.l.T, c.k, t.TileN, t));
                        if (!under) continue;
                        w ??= new float[m];
                        w[k] = Meet(t, k, c.l.T.TileN, c.l.T) + RimInset;
                        t.StripCut = t.StripCut ?? new bool[m];
                        t.StripCut[k] = true;
                    }
                }
                if (w == null) continue;
                t.O = Shift(t.O, k => w[k]);
                Resample(t);
            }
            foreach (LaidTile l in laid)
            {
                l.T.O = Shift(l.T.O, k => l.Shift[k]);
                Resample(l.T);
            }
        }

        // How far side k of a tile moves out past a crease so that its top meets the one beyond (back from it in a hollow), less half a joint.
        // o: the tile there, if known: over a bend it lies higher than the hull's own angle says.
        private float Meet(Tile t, int k, Vector3 beyond, Tile o = null)
        {
            Vector2 a = t.O[k], b = t.O[(k + 1) % t.O.Length], e = (b - a).normalized * (Shoelace(t.O) >= 0 ? 1 : -1), mid = (a + b) / 2;
            float bend = Mathf.Acos(Mathf.Clamp(Vector3.Dot(t.TileN, beyond), -1, 1));
            float w = Mathf.Sign(Vector3.Dot(beyond, t.U * e.y - t.V * e.x)) * (S.SurfaceOffset + S.Thickness) * Mathf.Tan(Mathf.Min(bend / 2, 0.87f));
            if (o != null && bend > 0.09f)
            {
                float Above(Vector2 q) => Vector3.Dot(OnPlane(t, q, t.Htop) - o.C, beyond) - o.Htop;
                float here = Above(mid), slope = (Above(mid + new Vector2(e.y, -e.x) * 0.01f) - here) / 0.01f;
                w = Mathf.Clamp(-here / slope, w - 0.004f, w + 0.008f);
            }
            return w - S.Gap / 2;
        }

        private void Crease(List<int> chain, bool closed)
        {
            List<CreaseRun> runs = Runs(chain, closed, out List<CreaseRun> main);
            int deck = deckOf[chain[0] / 3];
            var from = new Vector4?[main.Count];
            var to = new Vector4?[main.Count];
            Vector4 Across(Vector3 d, Vector3 p) => new Vector4(d.x, d.y, d.z, -Vector3.Dot(d, p));
            // the cut at a pointed end: everything ahead of it in slices square to the nose
            Vector4? Tip(CreaseRun r)
            {
                int x = r.Sides[0], k = edgeLink[x];
                foreach (var (plane, tris) in tips)
                    if (tris.Contains(triFrom[k]) && Mathf.Abs(PlaneDistance(plane, triCorner[x])) < 0.002f && Mathf.Abs(PlaneDistance(plane, triCorner[Next(x)])) < 0.002f) return plane;
                return null;
            }
            for (int i = 0; i < main.Count; i++)
            {
                if (!(Tip(main[i]) is Vector4 plane)) continue;
                List<int> seeds = main[i].Sides.ConvertAll(x => edgeLink[x]);
                float far = 0;
                List<EdgePiece> nose = Slice(seeds, deck, plane, null, false);
                foreach (EdgePiece q in nose) foreach (var (p, _) in q.Poly) far = Math.Max(far, PlaneDistance(plane, p));
                seeds = nose.ConvertAll(q => q.Tri);
                int parts = Math.Max(1, Mathf.RoundToInt(far / s));
                Vector4 lo = plane;
                for (int c = 0; c < parts; c++)
                {
                    Vector4 hi = plane;
                    hi.w -= far * (c + 1) / parts;
                    LayTiles(Slice(seeds, deck, lo, c == parts - 1 ? (Vector4?)null : hi), SideDir(main[i].Sides[0]));
                    lo = hi;
                }
                if (i > 0 || closed) to[(i + main.Count - 1) % main.Count] = plane;
                if (i < main.Count - 1 || closed) from[(i + 1) % main.Count] = -plane;
                from[i] = to[i] = plane; // laid
            }
            for (int i = 0; i < main.Count; i++)
            {
                int j = (i + 1) % main.Count;
                if (j == 0 && !closed || closed && runs.Count == 1 || to[i] != null || from[j] != null) continue;
                var between = new List<int>();
                for (int r = (runs.IndexOf(main[i]) + 1) % runs.Count; runs[r] != main[j]; r = (r + 1) % runs.Count) between.AddRange(runs[r].Sides);
                int last = main[i].Sides[main[i].Sides.Count - 1], next = main[j].Sides[0];
                Vector3 p1 = triCorner[Next(last)], p2 = triCorner[next], d1 = SideDir(last), d2 = SideDir(next), up = triN[last / 3] + triN[next / 3];
                if (Vector3.Dot(Vector3.Cross(d1, d2), up) > 0)
                {
                    // the edge faces round the corner: between the ends of both runs
                    var seeds = between.ConvertAll(x => edgeLink[x]);
                    var keys = new HashSet<long> { PointKey(p1), PointKey(p2) };
                    for (int x = 0; x < triCorner.Length; x++) if (edgeTri[x / 3] && deckOf[x / 3] == deck && keys.Contains(PointKey(triCorner[x]))) seeds.Add(x / 3);
                    // (a tip square to the crease lies in the plane itself: it goes with the corner)
                    Vector4 end = Across(d1, p1 - d1 * 0.0003f), start = Across(d2, p2 + d2 * 0.0003f);
                    float area = 0;
                    foreach (EdgePiece q in Slice(seeds, deck, end, start, false)) area += q.Area;
                    if (between.Count > 0 || area > 0.15f * pat.CellArea)
                    {
                        to[i] = end;
                        from[j] = start;
                        LayTiles(Slice(seeds, deck, end, start), (d1 + d2).normalized);
                        continue;
                    }
                }
                Vector3 mid = (d1 + d2).normalized;
                to[i] = from[j] = Across(mid == Vector3.zero ? d1 : mid, (p1 + p2) / 2);
            }
            for (int i = 0; i < main.Count; i++)
            {
                List<int> sides = main[i].Sides;
                if (Tip(main[i]) != null) continue;
                float length = main[i].Length;
                int n = Math.Max(1, Mathf.RoundToInt(length / s));
                Vector3 At(float d)
                {
                    foreach (int x in sides)
                    {
                        float l = SideLength(x);
                        if (d <= l || x == sides[sides.Count - 1]) return Vector3.LerpUnclamped(triCorner[x], triCorner[Next(x)], d / l);
                        d -= l;
                    }
                    return default;
                }
                Vector4 Cut(int c)
                {
                    float d = length * c / n, h = 0.25f * length / n;
                    return Across((At(Math.Min(d + h, length)) - At(Math.Max(d - h, 0))).normalized, At(d));
                }
                if (closed && runs.Count == 1) from[i] = to[i] = Cut(0);
                for (int c = 0; c < n; c++)
                {
                    float a = length * c / n, b = length * (c + 1) / n, d = 0;
                    var under = new List<int>();
                    foreach (int x in sides)
                    {
                        if (d < b - 1e-4f && d + SideLength(x) > a + 1e-4f) under.Add(x);
                        d += SideLength(x);
                    }
                    LayTiles(Slice(under.ConvertAll(x => edgeLink[x]), deck, c == 0 ? from[i] : Cut(c), c == n - 1 ? to[i] : Cut(c + 1)), (At(b) - At(a)).normalized);
                }
            }
        }



        // The bare edge faces between two planes (kept: beyond lo, before hi), from the seeds on as far as they hang together. take: they
        // are bare no longer.
        private List<EdgePiece> Slice(List<int> seeds, int deck, Vector4? lo, Vector4? hi, bool take = true)
        {
            var pieces = new List<EdgePiece>();
            var seen = new HashSet<int>(seeds);
            var todo = new Queue<int>(seen);
            var planes = new List<Vector4>();
            if (lo is Vector4 l) planes.Add(-l);
            if (hi is Vector4 h) planes.Add(h);
            while (todo.Count > 0)
            {
                int k = todo.Dequeue();
                var rest = new List<List<(Vector3 p, int beyond)>>();
                foreach (var whole in bare[k])
                {
                    var poly = whole;
                    foreach (Vector4 plane in planes)
                    {
                        var off = Keep(poly, -plane, Side);
                        if (PolyArea(off) > 1e-7f) rest.Add(off);
                        poly = Keep(poly, plane, Side);
                    }
                    for (int i = 0; i < poly.Count; i++)
                    {
                        int j = poly[i].beyond;
                        if (j >= 0 && edgeTri[j] && deckOf[j] == deck && (poly[(i + 1) % poly.Count].p - poly[i].p).sqrMagnitude > 2.5e-7f && seen.Add(j)) todo.Enqueue(j);
                    }
                    var piece = new EdgePiece { Tri = k, Poly = poly, Area = PolyArea(poly) };
                    if (piece.Area > 1e-7f) pieces.Add(piece);
                }
                if (take) bare[k] = rest;
            }
            return pieces;
        }

        // Convex polygon cut by a plane, kept where dot(xyz, p) + w <= 0; beyond: what lies past the new side.
        private static List<(Vector3 p, int beyond)> Keep(List<(Vector3 p, int beyond)> poly, Vector4 plane, int beyond)
        {
            var r = new List<(Vector3, int)>(poly.Count + 1);
            for (int i = 0; i < poly.Count; i++)
            {
                Vector3 a = poly[i].p, b = poly[(i + 1) % poly.Count].p;
                float da = PlaneDistance(plane, a), db = PlaneDistance(plane, b);
                if (da <= 0) r.Add((a, poly[i].beyond));
                if (da <= 0 == db <= 0) continue;
                Vector3 q = a + (b - a) * (da / (da - db));
                r.Add((q, da <= 0 ? beyond : poly[i].beyond));
            }
            return r;
        }

        private static float PolyArea(List<(Vector3 p, int beyond)> poly)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 1; i + 1 < poly.Count; i++) sum += Vector3.Cross(poly[i].p - poly[0].p, poly[i + 1].p - poly[0].p);
            return 0.5f * sum.magnitude;
        }

        // ---------- tiles of one slice ----------

        private void LayTiles(List<EdgePiece> pieces, Vector3 along)
        {
            var groups = new List<EdgeGroup>();
            foreach (EdgePiece q in pieces)
            {
                var g = new EdgeGroup { Sum = triN[q.Tri] * q.Area, Area = q.Area };
                g.Pieces.Add(q);
                groups.Add(g);
            }
            // the pairs that fit under one tile, the best one first (least off, then in the order of the groups); after a union only
            // those of the united group are looked at anew
            var fits = new List<(EdgeGroup g, EdgeGroup h, float off)>();
            for (int i = 0; i < groups.Count; i++)
            {
                groups[i].Order = i;
                for (int j = i + 1; j < groups.Count; j++)
                    if (Joined(groups[i], groups[j], along, out float off)) fits.Add((groups[i], groups[j], off));
            }
            while (true)
            {
                float best = float.MaxValue;
                EdgeGroup ga = null, gb = null;
                foreach (var (g, h, off) in fits)
                    if (off < best || ga != null && off == best && (g.Order < ga.Order || g == ga && h.Order < gb.Order)) { best = off; ga = g; gb = h; }
                if (ga == null) break;
                ga.Pieces.AddRange(gb.Pieces);
                ga.Sum += gb.Sum;
                ga.Area += gb.Area;
                groups.Remove(gb);
                fits.RemoveAll(f => f.g == ga || f.h == ga || f.g == gb || f.h == gb);
                foreach (EdgeGroup o in groups)
                {
                    if (o == ga) continue;
                    EdgeGroup g = o.Order < ga.Order ? o : ga, h = g == o ? ga : o;
                    if (Joined(g, h, along, out float off)) fits.Add((g, h, off));
                }
            }
            var plane = new Dictionary<int, EdgeGroup>();
            foreach (EdgeGroup g in groups) foreach (EdgePiece q in g.Pieces) plane[q.Tri] = g;
            foreach (EdgeGroup g in groups)
            {
                // a wide face in rows and columns of about a tile
                Vector3 n = g.N, u = Tangent(along, n);
                if (u == Vector3.zero) u = Tangent(decalU, n);
                Vector3 v = Vector3.Cross(n, u);
                Range(g, u, out float u0, out float u1);
                Range(g, v, out float v0, out float v1);
                int cols = Math.Max(1, Mathf.CeilToInt((u1 - u0) / (1.5f * s))), rows = Math.Max(1, Mathf.CeilToInt((v1 - v0) / (1.25f * s)));
                for (int c = 0; c < cols; c++)
                    for (int r = 0; r < rows; r++)
                    {
                        var part = new List<EdgePiece>();
                        foreach (EdgePiece q in g.Pieces)
                        {
                            var poly = q.Poly;
                            Vector4 At(Vector3 d, float w) => new Vector4(d.x, d.y, d.z, -w);
                            if (c > 0) poly = Keep(poly, -At(u, Mathf.Lerp(u0, u1, (float)c / cols)), Side);
                            if (c < cols - 1) poly = Keep(poly, At(u, Mathf.Lerp(u0, u1, (c + 1f) / cols)), Side);
                            if (r > 0) poly = Keep(poly, -At(v, Mathf.Lerp(v0, v1, (float)r / rows)), Side);
                            if (r < rows - 1) poly = Keep(poly, At(v, Mathf.Lerp(v0, v1, (r + 1f) / rows)), Side);
                            if (poly.Count >= 3) part.Add(new EdgePiece { Tri = q.Tri, Poly = poly, Area = PolyArea(poly) });
                        }
                        EdgeTile(part, n, u, g, plane);
                    }
            }
        }

        private static void Range(EdgeGroup g, Vector3 d, out float lo, out float hi)
        {
            lo = float.MaxValue; hi = float.MinValue;
            foreach (EdgePiece q in g.Pieces)
                foreach (var (p, _) in q.Poly) { float x = Vector3.Dot(p, d); lo = Math.Min(lo, x); hi = Math.Max(hi, x); }
        }

        // Do two neighbouring groups fit under one flat tile? off: how far the hull leaves its plane.
        private bool Joined(EdgeGroup g, EdgeGroup h, Vector3 along, out float off)
        {
            off = 0;
            if (!g.Pieces.Exists(q => q.Poly.Exists(e => e.beyond >= 0 && h.Pieces.Exists(o => o.Tri == e.beyond)))) return false;
            var both = new EdgeGroup { Sum = g.Sum + h.Sum, Area = g.Area + h.Area };
            both.Pieces.AddRange(g.Pieces);
            both.Pieces.AddRange(h.Pieces);
            Vector3 n = both.N;
            Range(both, n, out float lo, out float hi);
            off = hi - lo;
            if (off < 0.001f) return true;
            Vector3 u = Tangent(along, n), v = Vector3.Cross(n, u);
            Range(both, u, out float u0, out float u1);
            Range(both, v, out float v0, out float v1);
            if (Math.Max(u1 - u0, v1 - v0) > 1.25f * s) return false;
            // a sliver rather a little proud than a tile of its own
            bool sliver = Math.Min(g.Area, h.Area) < 0.25f * pat.CellArea;
            if (off > gapLimit * (sliver ? 1.6f : 1)) return false;
            List<Vector2> hull = Hull(both.Pieces, n, u, v);
            return Math.Abs(Shoelace(hull.ToArray())) < 1.05f * both.Sum.magnitude + 1e-5f;
        }

        private static List<Vector2> Hull(List<EdgePiece> pieces, Vector3 n, Vector3 u, Vector3 v)
        {
            var pts = new List<Vector2>();
            foreach (EdgePiece q in pieces)
                foreach (var (p, _) in q.Poly)
                {
                    var p2 = new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v));
                    if (!pts.Exists(o => (o - p2).sqrMagnitude < 1e-8f)) pts.Add(p2);
                }
            // askew: the points of a side across the slice tie along u, and rounding would mix up their order
            pts.Sort((a, b) => (0.872f * a.x + 0.489f * a.y).CompareTo(0.872f * b.x + 0.489f * b.y));
            var hull = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                foreach (Vector2 p in pts)
                {
                    bool between = false; // on a side already (0.1 mm)
                    while (hull.Count >= start + 2 && !between)
                    {
                        Vector2 a = hull[hull.Count - 2], b = hull[hull.Count - 1], e = p - a;
                        float left = ((b.x - a.x) * e.y - (b.y - a.y) * e.x) / e.magnitude;
                        if (left > 1e-4f) break;
                        between = left > -1e-4f && Vector2.Dot(b - a, e) > e.sqrMagnitude;
                        if (!between) hull.RemoveAt(hull.Count - 1);
                    }
                    if (!between) hull.Add(p);
                }
                hull.RemoveAt(hull.Count - 1);
                pts.Reverse();
            }
            return hull;
        }

        private void EdgeTile(List<EdgePiece> pieces, Vector3 n, Vector3 u, EdgeGroup g, Dictionary<int, EdgeGroup> plane)
        {
            // a tile that ran on over the RCC facets of a corner lay on top of them
            if (carbonBorderActive && carbonSteepTris != null) pieces.RemoveAll(q => carbonSteepTris.Contains(triFrom[q.Tri]) && !bevelCuts.ContainsKey(triFrom[q.Tri]));
            if (pieces.Count == 0) return;
            Vector3 v = Vector3.Cross(u, n) * vSign, c = Vector3.zero;
            float area = 0, lift = float.MinValue;
            foreach (EdgePiece q in pieces)
            {
                Vector3 m = Vector3.zero;
                foreach (var (p, _) in q.Poly) { m += p; lift = Math.Max(lift, Vector3.Dot(p, n)); }
                c += m / q.Poly.Count * q.Area;
                area += q.Area;
            }
            if (area < MinPiece * pat.CellArea) return;
            c /= area;
            Vector2 c2 = new Vector2(Vector3.Dot(c, u), Vector3.Dot(c, v));
            List<Vector2> hull = Hull(pieces, n, u, v).ConvertAll(p => p - c2);
            for (int k = hull.Count - 1; k >= 0 && hull.Count > 3; k--) if ((hull[(k + 1) % hull.Count] - hull[k]).sqrMagnitude < 1e-6f) hull.RemoveAt(k);
            int count = hull.Count;
            if (count < 3) return;
            var t = new Tile
            {
                A = 100000 + laid.Count / 500, B = 100000 + laid.Count % 500, Virtual = true, Strip = true, State = 2, C = c, N = n, F = n, TileN = n, U = u, V = v, Hit = c,
                W = new Walker { P = c, N = n, U = u, F = n }, Halves = new List<Half>(), EdgeOwners = new List<Tile>[pat.Edges.Length], Area = area,
                Htop = lift - Vector3.Dot(c, n) + S.SurfaceOffset + S.Thickness, O = hull.ToArray(), Seg2 = new Vector2[count][], SegHull = new Vector3[count][], Tags = new int[count],
                MidArea = area
            };
            t.Body = t.Owner = triBody[pieces[0].Tri];
            t.Lost = S.TileLoss > 0 && Hash(t.A, t.B, S.Seed * 31 + 7) % 10000 < S.TileLoss * 10000;
            // hidden for good: inside an object, under the RCC, in a keep-out, on an older tile
            bool Hidden(Vector3 p, int tri) => UnderObstacle(p, triN[tri]) || InKeepOut(p) || Taken(p, triN[tri]) || carbonBorderActive && InCarbonBorder(p, triFrom[tri], triN[tri]);
            if (pieces.TrueForAll(q => q.Poly.TrueForAll(e => Hidden(Vector3.Lerp(e.p, c, 0.1f), q.Tri))) && Hidden(c, pieces[0].Tri)) return;
            var l = new LaidTile { T = t, Shift = new float[count], Met = new bool[count] };
            for (int k = 0; k < count; k++)
            {
                // what lies beyond this side of the outline
                Vector2 a = hull[k], b = hull[(k + 1) % count], e = (b - a).normalized;
                float len = (b - a).magnitude;
                var beyond = new Dictionary<int, float>();
                foreach (EdgePiece q in pieces)
                    for (int i = 0; i < q.Poly.Count; i++)
                    {
                        Vector2 p0 = To2(t, q.Poly[i].p) - a, p1 = To2(t, q.Poly[(i + 1) % q.Poly.Count].p) - a;
                        if (Math.Abs(p0.x * e.y - p0.y * e.x) > 0.0007f || Math.Abs(p1.x * e.y - p1.y * e.x) > 0.0007f) continue;
                        float x0 = Vector2.Dot(p0, e), x1 = Vector2.Dot(p1, e), over = Math.Min(Math.Max(x0, x1), len) - Math.Max(Math.Min(x0, x1), 0);
                        if (over > 0) beyond[q.Poly[i].beyond] = (beyond.TryGetValue(q.Poly[i].beyond, out float had) ? had : 0) + over;
                    }
                int best = Open;
                float most = 0;
                foreach (var o in beyond) if (o.Value > most && !(o.Key >= 0 && plane.TryGetValue(o.Key, out EdgeGroup own) && own == g)) { most = o.Value; best = o.Key; }
                t.Tags[k] = best == Side ? TagStripSide : best == Open ? TagCut : TagStrip;
                l.Shift[k] = best == Side ? -S.Gap / 2 : 0;
                if (best >= 0) l.Shift[k] = Meet(t, k, plane.TryGetValue(best, out EdgeGroup o) ? o.N : triN[best]);
                Vector3 at = To3(t, a);
                t.SegHull[k] = new[] { surface.Raycast(at + n * 0.03f, -n, 0.06f, 0.17f, out SurfaceHit h, false) && !Obstacle(h.Owner) ? h.P : at + n * (t.Htop - S.SurfaceOffset - S.Thickness) };
                t.Seg2[k] = new[] { a };
            }
            foreach (EdgePiece q in pieces)
                for (int i = 0; i < q.Poly.Count; i++)
                {
                    int j = q.Poly[i].beyond;
                    if (j < 0 || edgeTri[j]) continue;
                    Vector3 a = q.Poly[i].p, b = q.Poly[(i + 1) % q.Poly.Count].p;
                    int side = 0;
                    float close = float.MaxValue;
                    for (int k = 0; k < count; k++)
                    {
                        float d = SegmentDistance((a + b) / 2, To3(t, hull[k]), To3(t, hull[(k + 1) % count]));
                        if (d < close) { close = d; side = k; }
                    }
                    creases.Add((a, b, l, side));
                }
            laid.Add(l);
            tiles.Add(t);
            AddToHash(t);
        }
    }
}
