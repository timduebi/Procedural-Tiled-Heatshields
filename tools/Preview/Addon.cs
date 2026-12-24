using System;
using System.Collections.Generic;
using System.Linq;
using AblatorDecals;
using UnityEngine;

// Study view (addon=1): surface-attached parts in light blue, and what the main cover's tiles do to them.
//   pose=<part>@<clip>@<0..1>;...      animation clip of an add-on sampled at that time
//   turn=<part>@<transform>@<deg>[@x|y|z];...  a transform of an add-on turned about its own axis (default x)
static partial class Program
{
    // KSP's srfAttach node direction: along x or y it points into the parent, along z out of it (measured on the stock craft files)
    static Vector3 Inward(Vector3 d) => Mathf.Abs(d.z) > Mathf.Abs(d.x) && Mathf.Abs(d.z) > Mathf.Abs(d.y) ? -d : d;

    static bool IsAddon(CraftPart p, CraftPart decal) => p != decal.Parent && !p.Stack && p.Name != "ablativeDecal";

    // as the module's IsAccessory
    static bool IsAccessory(CraftPart p) => !p.Stack && !IsWing(p) && p.Name != "ablativeDecal" && !p.Children.Any(k => k.Name == "ablativeDecal") &&
        partConfigs.TryGetValue(Norm(p.Name), out var cfg) && cfg.part.Get("module") != "CompoundPart" && cfg.part.Get("module") != "StrutConnector" && cfg.part.Get("module") != "FuelLine" &&
        !cfg.part.Nodes.Any(m => m.Name == "MODULE" && ((m.Get("name") ?? "").StartsWith("FlagDecal") || (m.Get("name") ?? "").StartsWith("ModuleConformal")));

    // as the module's Outward: away from the hull a surface-attached part sits on
    static Vector3 Outward(CraftPart p)
    {
        Node cfg = partConfigs[Norm(p.Name)].part;
        float[] an = (cfg.Get("node_attach") ?? "0,0,0,0,-1,0").Split(',').Select(Flt).ToArray();
        Vector3 lo = Vector3.one * 1e9f, hi = -lo, dir = p.Xform.ApplyDir(new Vector3(an[3], an[4], an[5])).normalized;
        foreach (var (a, b, c) in AddonTris(p)) foreach (Vector3 q in new[] { a, b, c }) { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
        return Vector3.Dot((lo + hi) / 2 - p.Xform.Apply(new Vector3(an[0], an[1], an[2]) * NodeScale(cfg)), dir) > 0 ? dir : -dir;
    }

    static List<(Vector3 a, Vector3 b, Vector3 c)> AddonTris(CraftPart p)
    {
        var list = new List<(Vector3, Vector3, Vector3)>();
        var poses = Str("", "pose").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('@')).Where(x => Norm(x[0]) == Norm(p.Name)).ToList();
        var turns = Str("", "turn").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('@')).Where(x => Norm(x[0]) == Norm(p.Name)).ToList();
        HashSet<string> off = partConfigs.TryGetValue(Norm(p.Name), out var cfg) ? VariantOff(p, cfg.part) : new HashSet<string>();
        foreach (var (mu, w) in PartModels(p))
        {
            Xform[] pose = poses.Count > 0 ? mu.Pose(poses[0][1], Flt(poses[0][2])) : null;
            foreach (MuMesh m in mu.Meshes)
            {
                if (!m.HasRenderer || m.Vertices == null || string.Equals(m.Name, "flare", StringComparison.OrdinalIgnoreCase)) continue;
                if (off.Count > 0 && (off.Contains(m.Name) || m.Path != null && m.Path.Any(off.Contains))) continue;
                Vector3[] v = (pose != null || m.Skinned ? mu.Posed(m, pose ?? mu.Pose(null, 0)) : m.Vertices).Select(q => w.Apply(q)).ToArray();
                foreach (string[] t in turns)
                {
                    if (m.Path == null || !m.Path.Contains(t[1])) continue;
                    var tr = mu.Transforms.Find(x => x.name == t[1]);
                    Xform x = w.Then(tr.world);
                    Vector3 axis = x.ApplyDir(t.Length > 3 && t[3] == "y" ? Vector3.up : t.Length > 3 && t[3] == "z" ? Vector3.forward : Vector3.right).normalized;
                    Vector3 o = x.Apply(Vector3.zero);
                    Quaternion q = Turn(axis, Flt(t[2]) * Mathf.Deg2Rad);
                    v = v.Select(z => o + q * (z - o)).ToArray();
                }
                for (int s = 0; s < m.Submeshes.Count; s++)
                {
                    int mat = s < m.MaterialIds.Length ? m.MaterialIds[s] : -1;
                    if (mat >= 0 && mat < mu.Shaders.Count && SkipShaders.Any(mu.Shaders[mat].Contains)) continue;
                    int[] ix = m.Submeshes[s];
                    for (int i = 0; i + 2 < ix.Length; i += 3) list.Add((v[ix[i]], v[ix[i + 1]], v[ix[i + 2]]));
                }
            }
        }
        return list;
    }

    static SurfaceIndex Index(List<(Vector3 a, Vector3 b, Vector3 c)> t)
    {
        var pos = new List<Vector3>();
        var tri = new List<int>();
        Vector3 lo = Vector3.one * 1e9f, hi = -lo;
        foreach (var (a, b, c) in t)
        {
            foreach (Vector3 q in new[] { a, b, c }) { tri.Add(pos.Count); pos.Add(q); lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
        }
        return pos.Count == 0 ? null : new SurfaceIndex(pos.ToArray(), tri.ToArray(), (lo + hi) / 2, (hi - lo).magnitude / 2 + 1, 0.06f, 0.02f);
    }

    static void AddonScene(List<Tri> scene, int mainEnd, List<CraftPart> parts, CraftPart decal)
    {
        var tiles = new List<(Vector3 a, Vector3 b, Vector3 c)>();
        for (int i = 0; i < mainEnd; i++)
            if (scene[i].Kind == 1 || scene[i].Kind == 7 || scene[i].Kind == 8) tiles.Add((scene[i].A, scene[i].B, scene[i].C));
        SurfaceIndex ti = Index(tiles);
        foreach (CraftPart p in parts.Where(q => IsAddon(q, decal)))
        {
            var t = AddonTris(p);
            foreach (var (a, b, c) in t) scene.Add(new Tri { A = a, B = b, C = c, Kind = 10 });
            SurfaceIndex pi = Index(t);
            if (pi == null || ti == null) { Console.WriteLine($"  addon {p.Name}: tris={t.Count} no tiles"); continue; }
            Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            foreach (var (a, b, c) in t) { lo = Vector3.Min(lo, Vector3.Min(a, Vector3.Min(b, c))); hi = Vector3.Max(hi, Vector3.Max(a, Vector3.Max(b, c))); }
            // the add-on's outward direction: against its attach node
            float[] an = (partConfigs[Norm(p.Name)].part.Get("node_attach") ?? "0,0,0,0,-1,0").Split(',').Select(Flt).ToArray();
            Vector3 outw = -p.Xform.ApplyDir(Inward(new Vector3(an[3], an[4], an[5]))).normalized;
            bool Hit(SurfaceIndex ix, Vector3 o, Vector3 d, float len) => len > 1e-5f && ix.Raycast(o, d / d.magnitude, len, -1.01f, out SurfaceHit _, false);
            Vector3 at0 = p.Xform.Apply(new Vector3(an[0], an[1], an[2]) * NodeScale(partConfigs[Norm(p.Name)].part));
            float inMin = 1e9f, outMax = -1e9f;
            foreach (var (a, b, c) in t)
                foreach (Vector3 q in new[] { a, b, c }) { float h = Vector3.Dot(q - at0, outw); inMin = Mathf.Min(inMin, h); outMax = Mathf.Max(outMax, h); }
            float crossArea = 0, hidden = 0; int cross = 0;
            foreach (var (a, b, c) in tiles)
            {
                Vector3 tl = Vector3.Min(a, Vector3.Min(b, c)), th = Vector3.Max(a, Vector3.Max(b, c));
                if (tl.x > hi.x || tl.y > hi.y || tl.z > hi.z || th.x < lo.x || th.y < lo.y || th.z < lo.z) continue;
                float area = 0.5f * Vector3.Cross(b - a, c - a).magnitude;
                if (Hit(pi, a, b - a, (b - a).magnitude) || Hit(pi, b, c - b, (c - b).magnitude) || Hit(pi, c, a - c, (a - c).magnitude)) { cross++; crossArea += area; }
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, outw) > 0.5f && Hit(pi, (a + b + c) / 3 + n * 0.001f, n, 1f)) hidden += area;
            }
            // share of the add-on's outward facing surface that has tiles over it (buried up to 8 cm deep)
            float face = 0, buried = 0;
            foreach (var (a, b, c) in t)
            {
                Vector3 cr = Vector3.Cross(b - a, c - a);
                if (cr.sqrMagnitude < 1e-12f || Vector3.Dot(cr.normalized, outw) < 0.5f) continue;
                for (int i = 0; i < 6; i++)
                    for (int j = 0; i + j < 6; j++)
                    {
                        Vector3 q = a + (b - a) * ((i + 0.33f) / 6f) + (c - a) * ((j + 0.33f) / 6f);
                        float w = cr.magnitude;
                        face += w;
                        if (Hit(ti, q + outw * 0.001f, outw, 0.08f)) buried += w;
                    }
            }
            Console.WriteLine($"  addon {p.Name}: tris={t.Count} crossingTileTris={cross} ({crossArea * 1e4f:F0} cm2) tilesUnderAddon={hidden * 1e4f:F0} cm2 addonBuried={(face > 0 ? 100 * buried / face : 0):F0}% height={inMin:F3}..{outMax:F3} box=({hi.x - lo.x:F2},{hi.y - lo.y:F2},{hi.z - lo.z:F2})");
        }
    }
}
