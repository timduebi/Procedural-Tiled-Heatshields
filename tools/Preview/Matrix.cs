using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AblatorDecals;
using UnityEngine;

// Test matrix for the preview (docs: s/matrix/README.md). Three modes and one metric:
//   --batch <file>                       one case per line "<name>TAB<arg>TAB<arg>...": Main per case in one process (config and models
//                                        are read once), an exception ends only its case
//   --scene <gameData> <spec> <outDir> [keys]        any scene of parts instead of a vertical stack
//   --scene-craft <gameData> <spec|@file> <out.craft>    the same scene as a craft file for the game
// spec: items separated by ';' (first = root at 0,0,0; +Y nose, +Z belly):
//   <id> <part>
//   <id> <part> S <host> <host node> <own node>                  stacked on a node
//   <id> <part> A <host> <dir x,y,z> [<at x,y,z> [<twist deg>]]  surface attached where a ray from dir meets the host; at: fractions of
//                                                                the half size of the host's bounds
//   <id> <part> P <host> <x,y,z>                                 child of host at an offset, no contact (display stand)
// A decal lies in the hull face it hits with its local z towards the nose, as in the editor; on fuselages it is levelled to dir when the
// face leans less than 12 deg (add any 4th value after the twist to keep the face's lean: a decal attached off the middle).
// matrix=1 prints "  MX ..." (HoleScan) and adds the views "hole" (largest dark or bare spot) and "holeov"; holes=1 paints the joint
// sheet orange, so that a missing tile stands out.
static partial class Program
{
    static string loadedCache;

    static int Batch(string file)
    {
        foreach (string line in File.ReadAllLines(file))
        {
            string[] f = line.Split('\t');
            if (f.Length < 2) continue;
            Console.WriteLine($"### {f[0]}");
            accTiles.Clear();
            var w = System.Diagnostics.Stopwatch.StartNew();
            try { Main(f.Skip(1).ToArray()); }
            catch (Exception e) { Console.WriteLine($"  EXCEPTION {e.GetType().Name}: {e.Message.Replace('\n', ' ')} @ {string.Join(" < ", (e.StackTrace ?? "").Split('\n').Take(4).Select(l => l.Trim()))}"); }
            Console.WriteLine($"  total {w.ElapsedMilliseconds} ms");
            Console.Out.Flush();
        }
        return 0;
    }

    static int SceneCraftFile(string[] a)
    {
        gameData = a[1];
        overrides = a.Skip(4).Select(x => x.Split(new[] { '=' }, 2)).ToDictionary(x => x[0], x => x[1]);
        LoadConfigCache(overrides.TryGetValue("cache", out string c) ? c : Path.Combine(gameData, "ModuleManager.ConfigCache"));
        string spec = a[2].StartsWith("@") ? File.ReadAllText(a[2].Substring(1)) : a[2];
        string[] scenes = spec.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        File.WriteAllText(a[3], SceneCraft(scenes.Length > 1 ? Wall(scenes) : spec, Path.GetFileNameWithoutExtension(a[3])));
        return 0;
    }

    // Several scenes ("<name>TAB<spec>" per line) in one vessel: a wall of 16:9 pages that faces +Z, each scene hung on one small
    // carrier part; the first scene of a page (the widest left) sets its scale. Prints "PAGE x,y,z of the middle, w,h,depth: names".
    static string Wall(string[] scenes)
    {
        var cells = new List<(string name, string spec, Vector3 lo, Vector3 hi)>();
        foreach (string line in scenes)
        {
            string[] f = line.Split('\t');
            try
            {
                SceneCraft(f[1]);
                Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                foreach (CraftPart p in sceneParts.Where(p => Norm(p.Name) != "ablativeDecal"))
                    foreach (var (verts, _, _) in HullMeshes(p))
                        foreach (Vector3 q in verts) { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
                cells.Add((f[0], f[1], lo, hi));
            }
            catch (Exception e) { Console.WriteLine($"SKIPPED {f[0]}: {e.Message}"); }
        }
        cells = cells.OrderByDescending(c => Mathf.Max(c.hi.x - c.lo.x, 1.78f * (c.hi.y - c.lo.y))).ToList();
        var sb = new System.Text.StringBuilder("root strutCube");
        const float gap = 0.8f;
        float y0 = 3;
        for (int i = 0, id = 0; i < cells.Count;)
        {
            float w = Mathf.Max(2.7f * (cells[i].hi.x - cells[i].lo.x + gap), 1.78f * 2.1f * (cells[i].hi.y - cells[i].lo.y + gap)), h = w / 1.78f, x = 0, y = 0, row = 0, depth = 0, usedW = 0;
            var names = new List<string>();
            for (; i < cells.Count; i++)
            {
                Vector3 d = cells[i].hi - cells[i].lo;
                if (x > 0 && x + d.x > w) { x = 0; y += row + gap; row = 0; }
                if (y > 0 && y + d.y > h) break;
                Vector3 at = new Vector3(x - w / 2, y0 + h - y - d.y, 0) - new Vector3(cells[i].lo.x, cells[i].lo.y, cells[i].hi.z);
                string[] items = cells[i].spec.Split(';');
                for (int k = 0; k < items.Length; k++)
                {
                    string[] f = items[k].Split(' ');
                    f[0] = $"c{id}_{f[0]}";
                    if (k > 0) f[3] = $"c{id}_{f[3]}";
                    sb.Append(";" + string.Join(" ", f) + (k == 0 ? string.Format(CultureInfo.InvariantCulture, " P root {0:0.###},{1:0.###},{2:0.###}", at.x, at.y, at.z) : ""));
                }
                id++;
                names.Add(cells[i].name);
                x += d.x + gap;
                row = Mathf.Max(row, d.y);
                depth = Mathf.Max(depth, d.z);
                usedW = Mathf.Max(usedW, x - gap);
            }
            float usedH = y + row;
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "PAGE {0:0.##},{1:0.##},{2:0.##} {3:0.##},{4:0.##},{5:0.##} {6}", (usedW - w) / 2, y0 + h - usedH / 2, -depth / 2, usedW, usedH, depth, string.Join(" ", names)));
            y0 += h + 3;
        }
        return sb.ToString();
    }

    static List<CraftPart> sceneParts; // of the last SceneCraft

    static Quaternion Turn(Vector3 axis, float rad)
    {
        axis = axis.normalized * Mathf.Sin(rad / 2);
        return new Quaternion(axis.x, axis.y, axis.z, Mathf.Cos(rad / 2));
    }

    // node positions are times rescaleFactor and, on a few old parts (R8winglet, RCSBlock_v2: 0.1), scale
    static float NodeScale(Node cfg) => Flt(cfg.Get("rescaleFactor") ?? "1.25") * Flt(cfg.Get("scale") ?? "1");

    static (Vector3 p, Vector3 d) StackNode(string part, string node)
    {
        Node cfg = partConfigs[Norm(part)].part;
        string v = cfg.Get("node_stack_" + node);
        if (v == null) throw new Exception($"SETUP no node {node} on {part}");
        float[] q = v.Split(',').Select(Flt).ToArray();
        return (new Vector3(q[0], q[1], q[2]) * NodeScale(cfg), new Vector3(q[3], q[4], q[5]).normalized);
    }

    static string SceneCraft(string spec, string ship = "matrix")
    {
        string F(float a) => a.ToString("0.######", CultureInfo.InvariantCulture);
        string V(Vector3 a) => $"{F(a.x)},{F(a.y)},{F(a.z)}";
        string B(Vector3 a) => $"{F(a.x)}|{F(a.y)}|{F(a.z)}";
        var made = new Dictionary<string, CraftPart>();
        var order = new List<(string id, CraftPart p, string host, List<string> lines)>();
        foreach (string item in spec.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] f = item.Split(new[] { ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (f.Length < 2) continue;
            if (!partConfigs.TryGetValue(Norm(f[1]), out var pc)) throw new Exception("SETUP no part " + f[1]);
            string how = f.Length > 2 ? f[2] : "root";
            CraftPart host = f.Length > 3 ? made[f[3]] : null;
            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            var lines = new List<string>();
            string cid = $"{Norm(f[1])}_{4290000000u + (uint)order.Count}";
            if (how == "S")
            {
                var (hp, hd) = StackNode(host.Name, f[4]);
                var (op, od) = StackNode(f[1], f[5]);
                rot = Vector3.Dot(hd, od) > 0.5f ? host.Xform.Rot * Turn(Vector3.forward, Mathf.PI) : host.Xform.Rot; // nose to nose: turned about the belly axis
                pos = host.Xform.Apply(hp) - rot * op;
                lines.Add($"attN = {f[5]},{host.Id}_{B(op)}_{B(od)}_{B(op)}_{B(od)}");
                order.First(o => o.p == host).lines.Add($"attN = {f[4]},{cid}_{B(hp)}_{B(hd)}_{B(hp)}_{B(hd)}");
            }
            else if (how == "P") { pos = host.Xform.Pos + Vec(f[4]); lines.Add($"srfN = srfAttach,{host.Id},,0|0|0,0|1|0,0|0|0"); }
            else if (how == "A")
            {
                var hp = new List<Vector3>();
                var ht = new List<int>();
                Vector3 lo = Vector3.one * 1e9f, hi = -lo, dir = Vec(f[4]).normalized;
                foreach (var (verts, tris, _) in HullMeshes(host))
                {
                    int st = hp.Count;
                    hp.AddRange(verts);
                    ht.AddRange(tris.Select(i => i + st));
                    foreach (Vector3 q in verts) { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
                }
                if (ht.Count == 0) throw new Exception("SETUP no hull on " + host.Name);
                Vector3 c = (lo + hi) / 2 + Vector3.Scale((hi - lo) / 2, f.Length > 5 ? Vec(f[5]) : Vector3.zero);
                var idx = new SurfaceIndex(hp.ToArray(), ht.ToArray(), (lo + hi) / 2, 60, 0.25f, 0.05f);
                if (!idx.Raycast(c + dir * 30, -dir, 60, 0.1f, out SurfaceHit h))
                {
                    // past the hull (swept wing): the nearest face turned that way
                    float best = float.MaxValue;
                    Vector3 to = c;
                    for (int i = 0; i + 2 < ht.Count; i += 3)
                    {
                        Vector3 a = hp[ht[i]], b = hp[ht[i + 1]], d = hp[ht[i + 2]], n = Vector3.Cross(b - a, d - a), m = (a + b + d) / 3;
                        if (n.sqrMagnitude < 1e-8f || Vector3.Dot(n.normalized, dir) < 0.5f) continue;
                        Vector3 off = m - c;
                        off -= dir * Vector3.Dot(off, dir);
                        if (off.sqrMagnitude < best) { best = off.sqrMagnitude; to = m; }
                    }
                    if (best == float.MaxValue || !idx.Raycast(to + dir * 30, -dir, 60, 0.1f, out h)) throw new Exception($"SETUP {f[1]} finds no hull on {host.Name}");
                }
                bool deco = Norm(f[1]) == "ablativeDecal";
                Vector3 na = deco ? h.FaceN : h.N;
                // a decal on a fuselage aimed straight at it (no offset to the side): the facet beside the middle leans a few degrees, take the aim
                if (deco && f.Length <= 7 && partConfigs[Norm(host.Name)].part.Values.Any(v => v.Key.StartsWith("node_stack_")) && Vector3.Angle(na, dir) < 12) na = dir;
                float[] an = (pc.part.Get("node_attach") ?? "0,0,0,0,-1,0").Split(',').Select(Flt).ToArray();
                Vector3 nPos = new Vector3(an[0], an[1], an[2]) * NodeScale(pc.part), nDir = new Vector3(an[3], an[4], an[5]).normalized;
                // an elevon on a wing's front or back edge lies in the wing's plane with its hinge (+Y) along that edge (as in saved crafts),
                // although its node_attach looks along X like a wing's
                if (Mathf.Abs(dir.y) > 0.8f && nDir.x > 0.8f && pc.part.Nodes.Any(m => m.Name == "MODULE" && m.Get("name") == "ModuleControlSurface"))
                {
                    nDir = Vector3.up;
                    na = new Vector3(na.x, na.y, 0);
                    na = Vector3.Dot(na, dir) > 0.5f ? na.normalized : dir;
                }
                if (!deco) nDir = Inward(nDir); // study copy: as KSP attaches it (stock craft files)
                rot = FromTo(nDir, -na);
                // the part's own "forward" to the nose; on an edge that looks along the vessel axis (elevon on a trailing edge) its thickness to the belly
                var probe = new CraftPart(Node.Parse($"PART\n{{\npart = {f[1]}_0\npos = 0,0,0\nrot = 0,0,0,1\nattm = 1\n}}\n").Nodes[0]);
                bool edge = Mathf.Abs(na.y) > 0.8f;
                Vector3 fw = Mathf.Abs(nDir.y) > 0.8f || edge ? Vector3.forward : IntakeFrame(probe, out _, out Vector3 pf) && Mathf.Abs(Vector3.Dot(pf, nDir)) < 0.8f ? pf : Vector3.up;
                Vector3 want = edge ? Vector3.forward : Vector3.up, f1 = rot * fw;
                Vector3 fp = (f1 - na * Vector3.Dot(f1, na)).normalized, tp = (want - na * Vector3.Dot(want, na)).normalized;
                float th = Mathf.Atan2(Vector3.Dot(Vector3.Cross(fp, tp), na), Vector3.Dot(fp, tp)) + (f.Length > 6 ? Flt(f[6]) * Mathf.Deg2Rad : 0);
                rot = Turn(na, th) * rot;
                // the colliders of these wings end 0.1875 m inside the visible edge: in saved crafts (wingConnector2, structuralWing2, sweptWing2,
                // delta.small) whatever sits on an edge sits that much deeper
                bool inset = !deco && Mathf.Abs(dir.z) < 0.5f && System.Text.RegularExpressions.Regex.IsMatch(Norm(host.Name), "^(wingConnector|structuralWing|sweptWing|delta)");
                pos = h.P - rot * nPos - dir * (inset ? 0.1875f : 0);
                lines.Add($"srfN = srfAttach,{host.Id},,{B(nPos)},{B(nDir)},{B(nPos)}");
            }
            string extra = Norm(f[1]) == "ablativeDecal" ? DecalModule(host.Name) : "";
            Node pn = Node.Parse($"PART\n{{\npart = {cid}\npos = {V(pos)}\nrot = {F(rot.x)},{F(rot.y)},{F(rot.z)},{F(rot.w)}\nattm = {(how == "A" || how == "P" ? 1 : 0)}\n{extra}}}\n").Nodes[0];
            made[f[0]] = new CraftPart(pn);
            order.Add((f[0], made[f[0]], host == null ? null : f[3], lines));
        }
        var sb = new System.Text.StringBuilder();
        sb.Append($"ship = {ship}\nversion = 1.12.5\ndescription = AblatorDecals test matrix\ntype = VAB\nsize = 10,10,10\nsteamPublishedFileId = 0\npersistentId = 1\nrot = 0,0,0,0\nmissionFlag = Squad/Flags/default\nvesselType = Debris\n");
        sceneParts = order.Select(o => o.p).ToList();
        foreach (var (id, p, host, lines) in order)
        {
            CraftPart hp = host == null ? null : made[host];
            Vector3 rel = hp == null ? Vector3.zero : hp.Xform.InverseApply(p.Xform.Pos);
            Quaternion hq = hp == null ? Quaternion.identity : hp.Xform.Rot, rr = new Quaternion(-hq.x, -hq.y, -hq.z, hq.w) * p.Xform.Rot;
            string Q(Quaternion q) => $"{F(q.x)},{F(q.y)},{F(q.z)},{F(q.w)}";
            sb.Append($"PART\n{{\npart = {p.Id}\npartName = Part\npersistentId = {1000 + order.FindIndex(o => o.id == id)}\npos = {V(p.Xform.Pos)}\nattPos = 0,0,0\nattPos0 = {V(rel)}\nrot = {Q(p.Xform.Rot)}\nattRot = 0,0,0,1\nattRot0 = {Q(rr)}\n" +
                      $"mir = 1,1,1\nsymMethod = Radial\nautostrutMode = Off\nrigidAttachment = False\nistg = -1\nresPri = 0\ndstg = 0\nsidx = -1\nsqor = -1\nsepI = -1\nattm = {p.Node.Get("attm")}\nsameVesselCollision = False\nmodCost = 0\nmodMass = 0\nmodSize = 0,0,0\n");
            foreach (var o in order.Where(o => o.host == id)) sb.Append($"link = {o.p.Id}\n");
            foreach (string l in lines) sb.Append(l + "\n");
            if (Norm(p.Name) == "ablativeDecal") sb.Append(DecalModule(hp.Name));
            else if (BayClip(p.Name) is var (_, closed)) sb.Append($"MODULE\n{{\nname = ModuleAnimateGeneric\nisEnabled = True\nanimSwitch = False\nanimTime = {closed.ToString(CultureInfo.InvariantCulture)}\n}}\n");
            sb.Append("}\n");
        }
        return sb.ToString();
    }

    // the deploy clip of a cargo bay part and the clip time at which it is closed, null: no bay
    static (string clip, float closed)? BayClip(string partName)
    {
        if (!partConfigs.TryGetValue(Norm(partName), out var c)) return null;
        var mods = c.part.Nodes.Where(m => m.Name == "MODULE").ToList();
        Node bay = mods.Find(m => m.Get("name") == "ModuleCargoBay");
        if (bay == null || !int.TryParse(bay.Get("DeployModuleIndex"), out int i) || i < 0 || i >= mods.Count || !(mods[i].Get("animationName") is string clip)) return null;
        return (clip, bay.Get("closedPosition") is string cp ? Flt(cp) : 0);
    }

    static Dictionary<string, float> bayClips;

    // closedBays=1: bay doors closed, as the module builds them and as a craft is saved
    static void CloseBay(MuModel m)
    {
        bayClips = bayClips ?? partConfigs.Keys.Select(BayClip).Where(x => x != null).GroupBy(x => x.Value.clip).ToDictionary(g => g.Key, g => g.First().Value.closed);
        MuClip clip = m.Clips.Find(c => bayClips.ContainsKey(c.Name));
        if (clip == null) return;
        Xform[] w = m.Pose(clip.Name, bayClips[clip.Name]);
        foreach (MuMesh mesh in m.Meshes) mesh.Vertices = m.Posed(mesh, w);
        for (int i = 0; i < w.Length; i++) m.Transforms[i] = (m.Transforms[i].name, w[i]);
    }

    // a decal as freshly attached in the editor (field defaults of ModuleAblativeDecal, no joint gap, max wrap 100)
    static string DecalModule(string host) =>
        "MODULE\n{\nname = ModuleAblativeDecal\nisEnabled = True\npattern = Hex\ntileSize = 0.1\ntileGap = 0\nthickness = 0.025\nmaxWrap = 100\ncoverHeight = 100\ncarbonBorder = False\ncarbonBorderInit = True\nseed = 1\n}\n";

    // ModuleAblativeDecal.HeightCut: plane (decal space) that keeps the outer percent of the parent's fixed body along the decal normal
    static Vector4? HeightCut(List<Vector3> pos, List<int> tri, List<int> owner, Vector3 n, float percent, bool wing)
    {
        if (percent >= 99.95f) return null;
        float lo = float.MaxValue, hi = float.MinValue;
        for (int i = 0; i < tri.Count; i++)
        {
            if (owner[i / 3] != 0) continue; // body 0 = the parent without flaps, doors, gear and glued parts
            float d = Vector3.Dot(n, pos[tri[i]]);
            lo = Mathf.Min(lo, d);
            hi = Mathf.Max(hi, d);
        }
        if (lo >= hi) return null;
        var cut = new Vector4(-n.x, -n.y, -n.z, Mathf.Min(hi - Mathf.Clamp01(percent / 100f) * (hi - lo), -0.01f));
        return wing ? TileBuilder.WholeDeck(cut, pos, tri, t => owner[t] == 0, true) : cut;
    }

    // plane in decal space -> object space
    static Vector4 PlaneTo(Vector4 c, Xform decal, Xform obj)
    {
        Vector3 cn = new Vector3(c.x, c.y, c.z), on = obj.InverseApplyDir(decal.ApplyDir(cn)).normalized, op = obj.InverseApply(decal.Apply(-c.w * cn));
        return new Vector4(on.x, on.y, on.z, -Vector3.Dot(on, op));
    }

    class MxObject { public string Name; public Xform Frame; public TileResult R; public Vector3[] P; public int[] T, W; public int Tileable; public bool[] Inward; public TileSettings S; public Vector3 N; }
    static readonly List<MxObject> mxObjects = new List<MxObject>();
    static Vector3 mxHole, mxHoleN, mxOvHole, mxOvHoleN; // vessel space, N = zero: none
    static float mxHoleR, mxOvHoleR;

    // What a viewer sees at sample points of the hull that belongs under the cover (decal space): from outside down to the point,
    //   tile  = a tile, RCC or skin face lies above it, or one within 12 mm beside it (a joint)
    //   dark  = only the joint sheet: a hole in the tiles that "hull visible" and the coverages count as covered
    //   bare  = nothing: hull visible
    // "In" = tiles on all four sides within 0.3 m (a hole), "Rim" = at the end of the cover. The region is: max wrap (WrapMask), 2 cm inside
    // every cut plane, no keep-out, not hidden by other hull within 0.3 m, not on glued or moving objects (each scanned on its own).
    class Scan { public float Region, Dark, DarkRim, Bare, BareRim, R, RP; public Vector3 At, N; public string Kind = "-"; }
    static Scan HoleScan(Vector3[] p, int[] t, int[] w, Func<int, bool> mine, bool[] face, TileSettings s, List<(TileResult r, Func<Vector3, Vector3> map)> covers, Func<Vector3, Vector3, bool> hidden, float minStep = 0.012f)
    {
        var res = new Scan();
        var tp = new List<Vector3>(); var tt = new List<int>(); var jt = new List<int>();
        foreach (var (r, map) in covers)
            foreach (PartTiles pt in r.Parts)
            {
                int o = tp.Count;
                tp.AddRange(pt.Vertices.Select(map));
                foreach (int[] b in pt.BinTriangles) foreach (int i in b) tt.Add(i + o);
                if (pt.CarbonBinTriangles != null) foreach (int[] b in pt.CarbonBinTriangles) foreach (int i in b) tt.Add(i + o);
                if (pt.JointTriangles != null) foreach (int i in pt.JointTriangles) jt.Add(i + o);
            }
        float rad = Mathf.Max(p.Max(q => q.magnitude), tp.Count > 0 ? tp.Max(q => q.magnitude) : 0) + 1;
        var tiles = tt.Count > 0 ? new SurfaceIndex(tp.ToArray(), tt.ToArray(), Vector3.zero, rad, 0.06f, 0.02f) : null;
        var joints = jt.Count > 0 ? new SurfaceIndex(tp.ToArray(), jt.ToArray(), Vector3.zero, rad, 0.06f, 0.02f) : null;
        float total = 0;
        for (int i = 0; i + 2 < t.Length; i += 3) if (face[i / 3] && mine(w[i / 3])) total += 0.5f * Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]).magnitude;
        float step = Mathf.Clamp(Mathf.Sqrt(total / 60000f), minStep, 0.03f), up = s.Thickness + 0.1f;
        for (int i = 0; i + 2 < t.Length; i += 3)
        {
            if (!face[i / 3] || !mine(w[i / 3])) continue;
            Vector3 a = p[t[i]], b = p[t[i + 1]], c = p[t[i + 2]], n = Vector3.Cross(b - a, c - a);
            float area = 0.5f * n.magnitude;
            if (area < 1e-7f) continue;
            n.Normalize();
            // grid along the longest edge, so that slivers are sampled evenly too
            float ab = (b - a).sqrMagnitude, bc = (c - b).sqrMagnitude, ca = (a - c).sqrMagnitude;
            if (bc >= ab && bc >= ca) { Vector3 h = a; a = b; b = c; c = h; } else if (ca >= ab && ca >= bc) { Vector3 h = c; c = b; b = a; a = h; }
            float len = (b - a).magnitude, hgt = 2 * area / len;
            int rows = Mathf.Max(1, Mathf.RoundToInt(hgt / step));
            for (int y = 0; y < rows; y++)
            {
                float fy = (y + 0.5f) / rows;
                Vector3 l0 = Vector3.Lerp(a, c, fy), l1 = Vector3.Lerp(b, c, fy);
                float ll = (l1 - l0).magnitude;
                int cols = Mathf.Max(1, Mathf.RoundToInt(ll / step));
                float dA = ll * hgt / rows / cols;
                for (int x = 0; x < cols; x++)
                {
                    Vector3 q = Vector3.Lerp(l0, l1, (x + 0.5f) / cols);
                    if (tiles != null && tiles.Raycast(q + n * up, -n, up + 0.01f, -1.01f, out _, false)) { if (!Out(q, n) && !hidden(q, n)) res.Region += dA; continue; }
                    if (Out(q, n) || hidden(q, n)) continue;
                    res.Region += dA;
                    Vector3 mid = q + n * (s.SurfaceOffset + 0.5f * s.Thickness);
                    float r = 0.3f;
                    if (tiles != null && tiles.Closest(mid, r, n, -1.01f, out SurfaceHit near, false)) r = (near.P - mid).magnitude;
                    if (r < 0.012f) continue; // beside a tile: a joint, or an edge face just under the tile above it
                    bool dark = joints != null && joints.Raycast(q + n * up, -n, up + 0.01f, -1.01f, out _, false);
                    bool inside = Around(q, n);
                    if (dark) { if (inside) res.Dark += dA; else res.DarkRim += dA; }
                    else if (inside) res.Bare += dA; else res.BareRim += dA;
                    if (inside && r > res.R) { res.R = r; res.At = q; res.N = n; res.Kind = dark ? "dark" : "bare"; }
                }
            }
        }
        return res;

        bool Out(Vector3 q, Vector3 n)
        {
            if ((s.ClipPlanes != null && s.ClipPlanes.Length > 0) || (s.Regions != null && s.Regions.Length > 0)) // a cockpit mask: kept is the union of the planes' sides and the regions
                if (!(s.ClipPlanes ?? new Vector4[0]).Any(c => c.x * q.x + c.y * q.y + c.z * q.z + c.w < -0.02f) && !(s.Regions ?? new CoverRegion[0]).Any(g => InMask(g, q))) return true;
            if (s.CutPlanes != null)
                foreach (Vector4 cp in s.CutPlanes)
                    if (cp.x * q.x + cp.y * q.y + cp.z * q.z + cp.w > -0.02f) return true;
            for (int k = 0; s.KeepOut != null && k + 3 < s.KeepOut.Length; k += 4)
            {
                Vector3 d = q - s.KeepOut[k];
                bool all = true;
                for (int e = 1; e <= 3 && all; e++) all = Mathf.Abs(Vector3.Dot(d, s.KeepOut[k + e].normalized)) < s.KeepOut[k + e].magnitude + 0.02f;
                if (all) return true;
            }
            return false;
        }
        bool Around(Vector3 q, Vector3 n)
        {
            if (tiles == null) return false;
            Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(n, u);
            foreach (Vector3 d in new[] { u, -u, v, -v })
            {
                bool hit = false;
                for (float k = 0.02f; k <= 0.3f && !hit; k += 0.02f) hit = tiles.Raycast(q + d * k + n * up, -n, up + 0.05f, -1.01f, out _, false);
                if (!hit) return false;
            }
            return true;
        }
    }

    // tiles whose area another tile covers: points of a tile (centre, and 60 % towards each corner) inside the outline of a neighbour
    // turned the same way at the same height
    static int Overlaps(List<TileOutline> tiles, out Vector3 at)
    {
        at = Vector3.zero;
        var grid = new Dictionary<(int, int, int), List<int>>();
        const float C = 0.25f;
        (int, int, int) Key(Vector3 q) => (Mathf.FloorToInt(q.x / C), Mathf.FloorToInt(q.y / C), Mathf.FloorToInt(q.z / C));
        for (int i = 0; i < tiles.Count; i++) { var k = Key(tiles[i].Center); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i); }
        int count = 0;
        for (int i = 0; i < tiles.Count; i++)
        {
            TileOutline a = tiles[i];
            if (a.Outline == null || a.Outline.Length < 3) continue;
            Vector3 mid = a.Outline.Aggregate(Vector3.zero, (x, y) => x + y) / a.Outline.Length;
            var pts = new List<Vector3> { mid };
            pts.AddRange(a.Outline.Select(o => Vector3.Lerp(mid, o, 0.6f)));
            var k = Key(a.Center);
            bool hit = false;
            for (int dx = -1; dx <= 1 && !hit; dx++) for (int dy = -1; dy <= 1 && !hit; dy++) for (int dz = -1; dz <= 1 && !hit; dz++)
                if (grid.TryGetValue((k.Item1 + dx, k.Item2 + dy, k.Item3 + dz), out var l))
                    foreach (int j in l)
                    {
                        TileOutline b = tiles[j];
                        if (j == i || b.Outline == null || b.Outline.Length < 3 || b.Owner != a.Owner || Vector3.Dot(a.N, b.N) < 0.8f) continue;
                        if (pts.Any(q => Mathf.Abs(Vector3.Dot(q - b.Outline[0], b.N)) < 0.015f && InPoly(q, b.Outline, b.N))) { hit = true; if (count == 0) at = a.Center; break; }
                    }
            if (hit) count++;
        }
        return count;
    }

    // inside a mask region and more than 2 cm from its edge
    static bool InMask(CoverRegion g, Vector3 p)
    {
        if (g.Domain != null && g.Domain.Any(c => c.x * p.x + c.y * p.y + c.z * p.z + c.w > -0.02f)) return false;
        var q = new Vector2(Vector3.Dot(p - g.O, g.A), Vector3.Dot(p - g.O, g.B));
        bool inside = false;
        foreach (Vector2[] l in g.Loops)
            for (int i = 0, j = l.Length - 1; i < l.Length; j = i++)
            {
                Vector2 e = l[i] - l[j];
                float u = e.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector2.Dot(q - l[j], e) / e.sqrMagnitude) : 0;
                if ((l[j] + e * u - q).sqrMagnitude < 0.02f * 0.02f) return false;
                if (l[j].y > q.y != l[i].y > q.y && q.x < l[j].x + (q.y - l[j].y) * e.x / e.y) inside = !inside;
            }
        return inside;
    }

    static bool InPoly(Vector3 q, Vector3[] poly, Vector3 n)
    {
        Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(n, u);
        bool inside = false;
        float qx = Vector3.Dot(q, u), qy = Vector3.Dot(q, v);
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            float ax = Vector3.Dot(poly[i], u), ay = Vector3.Dot(poly[i], v), bx = Vector3.Dot(poly[j], u), by = Vector3.Dot(poly[j], v);
            if (ay > qy != by > qy && qx < (bx - ax) * (qy - ay) / (by - ay) + ax) inside = !inside;
        }
        return inside;
    }

    static void MatrixMetrics(CraftPart decal, TileSettings s, TileResult r, List<TileOutline> outlines, Vector3[] pos, int[] tri, int[] owner, List<int> bodyGroup, Vector3 n, bool cover, List<CraftPart> others)
    {
        string F(float a) => a.ToString("0.0", CultureInfo.InvariantCulture);
        string P(Vector3 a) => string.Format(CultureInfo.InvariantCulture, "{0:0.00},{1:0.00},{2:0.00}", a.x, a.y, a.z);
        mxHoleN = mxOvHoleN = Vector3.zero;
        mxHoleR = mxOvHoleR = 0;
        var hull = new SurfaceIndex(pos, tri, Vector3.zero, pos.Max(q => q.magnitude) + 1, 0.06f, 0.02f, owner);
        bool[] face = cover ? Enumerable.Repeat(true, tri.Length / 3).ToArray() : hull.WrapMask(n, s.MaxWrapDeg, 25, 20, s.WrapAxis(n));
        for (int i = 0; i < face.Length && s.CutPlanes != null; i++) // faces of a stack joint, hidden by the next part
        {
            Vector3 fn = Vector3.Cross(pos[tri[3 * i + 1]] - pos[tri[3 * i]], pos[tri[3 * i + 2]] - pos[tri[3 * i]]).normalized;
            if (s.CutPlanes.Any(c => c.x * fn.x + c.y * fn.y + c.z * fn.z > 0.8f)) face[i] = false;
        }
        var covers = new List<(TileResult, Func<Vector3, Vector3>)> { (r, q => q) };
        foreach (MxObject o in mxObjects) { Xform fr = o.Frame; covers.Add((o.R, q => decal.Xform.InverseApply(fr.Apply(q)))); }
        // the parts beside the cover (fuselage at the wing root, strake in front of the wing) hide hull too
        var rp = new List<Vector3>();
        var rt = new List<int>();
        foreach (CraftPart q in others)
            foreach (var (verts, tris, _) in HullMeshes(q)) { int st = rp.Count; rp.AddRange(verts.Select(decal.Xform.InverseApply)); rt.AddRange(tris.Select(i => i + st)); }
        SurfaceIndex rest = rt.Count == 0 ? null : new SurfaceIndex(rp.ToArray(), rt.ToArray(), Vector3.zero, pos.Max(q => q.magnitude) + 1, 0.1f, 0.03f);
        Func<Vector3, Vector3, bool> under = (q, nn) => rest != null && rest.Raycast(q + nn * 0.005f, nn, 0.3f, -1.01f, out _, false);
        Scan m = HoleScan(pos, tri, owner, o => bodyGroup[o] == -1, face, s, covers, (q, nn) => hull.Raycast(q + nn * 0.01f, nn, 0.3f, -1.01f, out _, false) || under(q, nn));
        if (m.Kind != "-") { mxHole = decal.Xform.Apply(m.At); mxHoleN = decal.Xform.ApplyDir(m.N); mxHoleR = m.R; }
        var ov = new Scan();
        string ovName = "-";
        foreach (MxObject o in mxObjects)
        {
            var oh = new SurfaceIndex(o.P, o.T, Vector3.zero, o.P.Max(q => q.magnitude) + 1, 0.05f, 0.02f, o.W);
            int obst = o.Inward.Length - 1; // the id behind the object's own bodies
            Vector3 olo = Vector3.one * 1e9f, ohi = -olo;
            for (int i = 0; i < o.Tileable; i++) { olo = Vector3.Min(olo, o.P[o.T[i]]); ohi = Vector3.Max(ohi, o.P[o.T[i]]); }
            float reach = Mathf.Max(0.5f, 1.1f * (ohi - olo).magnitude), wrap = o.S.GearSkin ? 95 : o.S.Skin && o.S.WrapOwner == null ? 180 : o.S.MaxWrapDeg;
            var of = new bool[o.T.Length / 3];
            for (int i = 0; i < o.Tileable / 3; i++)
            {
                Vector3 fn = Vector3.Cross(o.P[o.T[3 * i + 1]] - o.P[o.T[3 * i]], o.P[o.T[3 * i + 2]] - o.P[o.T[3 * i]]).normalized;
                of[i] = Vector3.Angle(fn, o.N) < wrap - 5 && !(o.S.CutPlanes ?? new Vector4[0]).Any(c => c.x * fn.x + c.y * fn.y + c.z * fn.z > 0.8f);
            }
            var oc = new List<(TileResult, Func<Vector3, Vector3>)> { (o.R, q => q), (r, q => o.Frame.InverseApply(decal.Xform.Apply(q))) };
            Scan k = HoleScan(o.P, o.T, o.W, id => id != obst, of, o.S, oc, (q, nn) => Hidden(oh, q, nn, reach, obst) || under(decal.Xform.InverseApply(o.Frame.Apply(q)), decal.Xform.InverseApplyDir(o.Frame.ApplyDir(nn))), 0.025f);
            ov.Region += k.Region; ov.Dark += k.Dark; ov.DarkRim += k.DarkRim; ov.Bare += k.Bare; ov.BareRim += k.BareRim;
            if (k.R > ov.R) { ov.R = k.R; ov.Kind = k.Kind; ovName = o.Name; mxOvHole = o.Frame.Apply(k.At); mxOvHoleN = o.Frame.ApplyDir(k.N); mxOvHoleR = k.R; }
        }
        int beyond = s.CutPlanes == null ? 0 : outlines.Count(o => s.CutPlanes.Any(c => c.x * o.Center.x + c.y * o.Center.y + c.z * o.Center.z + c.w > 0.01f));
        float rcc = r.Parts.Where(p => p.CarbonBinTriangles != null).Sum(p => p.CarbonBinTriangles.Sum(b => Enumerable.Range(0, b.Length / 3).Sum(i => 0.5f * Vector3.Cross(p.Vertices[b[3 * i + 1]] - p.Vertices[b[3 * i]], p.Vertices[b[3 * i + 2]] - p.Vertices[b[3 * i]]).magnitude)));
        int lap = Overlaps(outlines, out Vector3 lapAt);
        Console.WriteLine($"  MX region={m.Region.ToString("0.000", CultureInfo.InvariantCulture)} dark={F(m.Dark * 1e4f)} darkRim={F(m.DarkRim * 1e4f)} bare={F(m.Bare * 1e4f)} bareRim={F(m.BareRim * 1e4f)} hole={F(m.R * 1000)} kind={m.Kind} at={P(mxHoleN == Vector3.zero ? Vector3.zero : mxHole)} " +
                          $"ovTiles={mxObjects.Sum(o => o.R.TileCount)} ovRegion={ov.Region.ToString("0.000", CultureInfo.InvariantCulture)} ovDark={F((ov.Dark + ov.DarkRim) * 1e4f)} ovBare={F((ov.Bare + ov.BareRim) * 1e4f)} ovHole={F(ov.R * 1000)} ovName={ovName.Replace(' ', '_')} overlap={lap} overlapAt={P(decal.Xform.Apply(lapAt))} beyond={beyond} rcc={rcc.ToString("0.000", CultureInfo.InvariantCulture)}");
    }
}
