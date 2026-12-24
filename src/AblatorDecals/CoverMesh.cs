using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace AblatorDecals
{
    // DESIGN-v11 (1.5): pre-made cockpit covers. A TileResult in the cockpit's PART space as a small binary file
    // (GameData/AblatorDecals/Covers/<part>_<Hex|Square>.bin, made by tools/Preview --bake-cover). The module loads it instead of
    // building tiles for that cockpit; Transform puts it into decal space. Pure managed code (SelfCheck reads it too).
    // 1.13, version 4: packed to about a sixth: positions to 0.01 mm, normals to 0.05 deg, texture coordinates to 1/65535, all of them as
    // differences to the vertex before, then deflated. Versions 1-3 (plain floats) still load.
    public static class CoverMesh
    {
        private const int Magic = 0x56434441; // "ADCV"
        private const int Version = 4;

        public static void Write(Stream s, TileResult r)
        {
            var head = new BinaryWriter(s);
            head.Write(Magic); head.Write(Version);
            head.Flush();
            using (var packed = new DeflateStream(s, CompressionLevel.Optimal, true))
            using (var w = new BinaryWriter(packed)) Body(w, r);
        }

        private static void Body(BinaryWriter w, TileResult r)
        {
            w.Write(r.TileCount); w.Write(r.PartialCount); w.Write(r.CoveredArea);
            Vector3[] spots = r.HullPoints ?? new Vector3[0];
            w.Write(spots.Length);
            foreach (Vector3 q in spots) V3(w, q);
            w.Write(r.Parts.Length);
            foreach (PartTiles p in r.Parts)
            {
                w.Write(p.Vertices.Length);
                for (int k = 0; k < 3; k++) Column(w, Array.ConvertAll(p.Vertices, v => v[k]), 1e-5f);
                Vector2[] normals = Array.ConvertAll(p.Normals, Flat);
                for (int k = 0; k < 2; k++) Column(w, Array.ConvertAll(normals, v => v[k]), 1f / 2048);
                for (int k = 0; k < 2; k++) Column(w, Array.ConvertAll(p.Uvs, v => v[k]), 1f / 65535);
                w.Write(p.BinTriangles.Length);
                for (int b = 0; b < p.BinTriangles.Length; b++) { Ints(w, p.BinTriangles[b]); V3(w, p.BinNormals[b]); w.Write(p.BinAreas[b]); }
                Ints(w, p.JointTriangles);
                Ints(w, p.BackTriangles);
                int cBins = p.CarbonBinTriangles != null ? p.CarbonBinTriangles.Length : 0;
                w.Write(cBins);
                for (int b = 0; b < cBins; b++) { Ints(w, p.CarbonBinTriangles[b]); V3(w, p.CarbonBinNormals[b]); w.Write(p.CarbonBinAreas[b]); }
                w.Write(p.TileAreaVectors.Length);
                foreach (Vector3 a in p.TileAreaVectors) V3(w, a);
                w.Write(p.CoveredArea);
            }
            w.Write(r.Colliders.Length);
            foreach (TileBuilder.Box b in r.Colliders)
            {
                V3(w, b.Center); V3(w, b.Forward); V3(w, b.Up); V3(w, b.Size);
                w.Write(b.Owner);
                int hn = b.Hull != null ? b.Hull.Length : 0;
                w.Write(hn);
                for (int i = 0; i < hn; i++) V3(w, b.Hull[i]);
            }
            w.Flush();
        }

        public static TileResult Read(byte[] data)
        {
            using (var ms = new MemoryStream(data))
            using (var rd = new BinaryReader(ms))
            {
                if (rd.ReadInt32() != Magic) throw new InvalidDataException("not an AblatorDecals cover file");
                int ver = rd.ReadInt32();
                if (ver < 1 || ver > Version) throw new InvalidDataException($"unsupported AblatorDecals cover version {ver}");
                if (ver < 4) return Body(rd, ver);
                using (var plain = new MemoryStream())
                {
                    using (var packed = new DeflateStream(ms, CompressionMode.Decompress, true)) packed.CopyTo(plain);
                    plain.Position = 0;
                    using (var body = new BinaryReader(plain)) return Body(body, ver);
                }
            }
        }

        private static TileResult Body(BinaryReader rd, int ver)
        {
            var r = new TileResult { OnSurface = true, TileCount = rd.ReadInt32(), PartialCount = rd.ReadInt32(), CoveredArea = rd.ReadSingle() };
            if (ver >= 4)
            {
                r.HullPoints = new Vector3[rd.ReadInt32()];
                for (int i = 0; i < r.HullPoints.Length; i++) r.HullPoints[i] = V3(rd);
            }
            r.Parts = new PartTiles[rd.ReadInt32()];
            for (int k = 0; k < r.Parts.Length; k++)
            {
                var p = new PartTiles { Owner = 0 };
                int n = rd.ReadInt32();
                p.Vertices = new Vector3[n]; p.Normals = new Vector3[n]; p.Uvs = new Vector2[n];
                if (ver >= 4)
                {
                    float[] x = Column(rd, n), y = Column(rd, n), z = Column(rd, n), nx = Column(rd, n), ny = Column(rd, n), u = Column(rd, n), v = Column(rd, n);
                    for (int i = 0; i < n; i++) { p.Vertices[i] = new Vector3(x[i], y[i], z[i]); p.Normals[i] = Round(nx[i], ny[i]); p.Uvs[i] = new Vector2(u[i], v[i]); }
                }
                else for (int i = 0; i < n; i++) { p.Vertices[i] = V3(rd); p.Normals[i] = V3(rd); p.Uvs[i] = new Vector2(rd.ReadSingle(), rd.ReadSingle()); }
                int bins = rd.ReadInt32();
                p.BinTriangles = new int[bins][]; p.BinNormals = new Vector3[bins]; p.BinAreas = new float[bins];
                for (int b = 0; b < bins; b++) { p.BinTriangles[b] = Ints(rd, ver); p.BinNormals[b] = V3(rd); p.BinAreas[b] = rd.ReadSingle(); }
                p.JointTriangles = Ints(rd, ver);
                p.BackTriangles = Ints(rd, ver);
                if (ver >= 2)
                {
                    int cBins = rd.ReadInt32();
                    p.CarbonBinTriangles = new int[cBins][]; p.CarbonBinNormals = new Vector3[cBins]; p.CarbonBinAreas = new float[cBins];
                    for (int b = 0; b < cBins; b++) { p.CarbonBinTriangles[b] = Ints(rd, ver); p.CarbonBinNormals[b] = V3(rd); p.CarbonBinAreas[b] = rd.ReadSingle(); }
                }
                p.TileAreaVectors = new Vector3[rd.ReadInt32()];
                for (int i = 0; i < p.TileAreaVectors.Length; i++) p.TileAreaVectors[i] = V3(rd);
                p.CoveredArea = rd.ReadSingle();
                r.Parts[k] = p;
            }
            r.Colliders = new TileBuilder.Box[rd.ReadInt32()];
            for (int i = 0; i < r.Colliders.Length; i++)
            {
                var b = new TileBuilder.Box { Center = V3(rd), Forward = V3(rd), Up = V3(rd), Size = V3(rd) };
                if (ver >= 3)
                {
                    b.Owner = rd.ReadInt32();
                    int hn = rd.ReadInt32();
                    if (hn > 0)
                    {
                        b.Hull = new Vector3[hn];
                        for (int j = 0; j < hn; j++) b.Hull[j] = V3(rd);
                    }
                }
                r.Colliders[i] = b;
            }
            return r;
        }

        // 1.13: made on this hull (both in the same space): nearly all spots of it that the file remembers lie on it, to 4 mm. Another
        // model of the part (a mod's, ReStock's instead of Squad's, a variant) has its hull elsewhere: then the cover is built.
        public static bool Fits(TileResult c, SurfaceIndex hull)
        {
            if (c.HullPoints == null || c.HullPoints.Length == 0) return true;
            int on = 0;
            foreach (Vector3 q in c.HullPoints) if (hull.Closest(q, 0.004f, Vector3.zero, -1.01f, out _, false)) on++;
            return on >= 0.9f * c.HullPoints.Length;
        }

        // a copy of a cover (part space) in another space (m: part -> decal, rigid); all tiles on owner 0 (the cockpit).
        // Uvs, BinTriangles, BinAreas, CarbonBinTriangles, CarbonBinAreas, JointTriangles, and BackTriangles are shared read-only with the cached TileResult.
        public static TileResult Transform(TileResult c, Matrix4x4 m)
        {
            var r = new TileResult { OnSurface = true, TileCount = c.TileCount, PartialCount = c.PartialCount, CoveredArea = c.CoveredArea, Parts = new PartTiles[c.Parts.Length],
                HullPoints = c.HullPoints != null ? Array.ConvertAll(c.HullPoints, v => m.MultiplyPoint3x4(v)) : null };
            for (int k = 0; k < c.Parts.Length; k++)
            {
                PartTiles p = c.Parts[k];
                r.Parts[k] = new PartTiles
                {
                    Owner = 0, Uvs = p.Uvs, BinTriangles = p.BinTriangles, BinAreas = p.BinAreas, JointTriangles = p.JointTriangles,
                    BackTriangles = p.BackTriangles, CoveredArea = p.CoveredArea,
                    CarbonBinTriangles = p.CarbonBinTriangles ?? new int[0][],
                    CarbonBinAreas = p.CarbonBinAreas ?? new float[0],
                    CarbonBinNormals = p.CarbonBinNormals != null ? Array.ConvertAll(p.CarbonBinNormals, v => m.MultiplyVector(v).normalized) : new Vector3[0],
                    Vertices = Array.ConvertAll(p.Vertices, v => m.MultiplyPoint3x4(v)),
                    Normals = Array.ConvertAll(p.Normals, v => m.MultiplyVector(v).normalized),
                    BinNormals = Array.ConvertAll(p.BinNormals, v => m.MultiplyVector(v).normalized),
                    TileAreaVectors = Array.ConvertAll(p.TileAreaVectors, v => m.MultiplyVector(v))
                };
            }
            r.Colliders = Array.ConvertAll(c.Colliders, b => new TileBuilder.Box
            {
                Center = m.MultiplyPoint3x4(b.Center),
                Forward = m.MultiplyVector(b.Forward).normalized,
                Up = m.MultiplyVector(b.Up).normalized,
                Size = b.Size,
                Owner = b.Owner,
                Hull = b.Hull != null ? Array.ConvertAll(b.Hull, v => m.MultiplyPoint3x4(v)) : null
            });
            return r;
        }

        private static void V3(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        private static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        // vertex numbers as differences to the one before, 7 bits a byte, the sign in the lowest bit
        private static void Ints(BinaryWriter w, int[] a)
        {
            w.Write(a.Length);
            for (int i = 0, was = 0; i < a.Length; was = a[i++])
            {
                int d = a[i] - was;
                uint u = (uint)(d << 1 ^ d >> 31);
                for (; u >= 128; u >>= 7) w.Write((byte)(u | 128));
                w.Write((byte)u);
            }
        }

        private static int[] Ints(BinaryReader r, int ver)
        {
            var a = new int[r.ReadInt32()];
            if (ver < 4) { for (int i = 0; i < a.Length; i++) a[i] = r.ReadInt32(); return a; }
            for (int i = 0, was = 0; i < a.Length; i++)
            {
                uint u = 0;
                byte b;
                int shift = 0;
                do { b = r.ReadByte(); u |= (uint)(b & 127) << shift; shift += 7; } while (b >= 128);
                a[i] = was += (int)(u >> 1) ^ -(int)(u & 1);
            }
            return a;
        }

        // one number of every vertex: the step, then the differences in steps, their three bytes apart (they deflate far better so)
        private static void Column(BinaryWriter w, float[] a, float step)
        {
            w.Write(step);
            int n = a.Length;
            var d = new byte[3 * n];
            for (int i = 0, was = 0; i < n; i++)
            {
                int q = (int)Math.Round(a[i] / (double)step), diff = q - was;
                diff = diff << 1 ^ diff >> 31;
                d[i] = (byte)diff; d[n + i] = (byte)(diff >> 8); d[2 * n + i] = (byte)(diff >> 16);
                was = q;
            }
            w.Write(d);
        }

        private static float[] Column(BinaryReader r, int n)
        {
            double step = r.ReadSingle();
            byte[] d = r.ReadBytes(3 * n);
            var a = new float[n];
            for (int i = 0, was = 0; i < n; i++)
            {
                int diff = d[i] | d[n + i] << 8 | d[2 * n + i] << 16;
                was += diff >> 1 ^ -(diff & 1);
                a[i] = (float)(was * step);
            }
            return a;
        }

        // direction <-> two numbers from -1 to 1 (octahedron)
        private static Vector2 Flat(Vector3 n)
        {
            float sum = Math.Abs(n.x) + Math.Abs(n.y) + Math.Abs(n.z);
            if (sum < 1e-6f) return Vector2.zero;
            n /= sum;
            if (n.z >= 0) return new Vector2(n.x, n.y);
            float x = (1 - Math.Abs(n.y)) * (n.x < 0 ? -1 : 1), y = (1 - Math.Abs(n.x)) * (n.y < 0 ? -1 : 1);
            const float rim = 1 - 0.5f / 2048; // 1.13: on the rim x and -x mean the same normal: always the positive one, else a file read and written again differs
            return new Vector2(Math.Abs(y) >= rim ? Math.Abs(x) : x, Math.Abs(x) >= rim ? Math.Abs(y) : y);
        }

        private static Vector3 Round(float x, float y)
        {
            float z = 1 - Math.Abs(x) - Math.Abs(y);
            return (z >= 0 ? new Vector3(x, y, z) : new Vector3((1 - Math.Abs(y)) * (x < 0 ? -1 : 1), (1 - Math.Abs(x)) * (y < 0 ? -1 : 1), z)).normalized;
        }
    }
}
