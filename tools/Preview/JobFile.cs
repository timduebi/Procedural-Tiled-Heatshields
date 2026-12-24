// job=<file>: builds a decal from what the game handed to TileBuilder (hull and settings, written as "name<TAB>value" lines by the test driver's
// JOBDUMP) in place of what this tool reads from the part files: the exact input of a fault seen in the game, without starting it.
// jobs=<folder of <craft id>-<part>.job>: only lists what the game sets differently from this tool. 1.13: TileSettings.Wing was set here and in the
// checks but not by the module; every wing looked right in the preview and had holes along its edges in the game.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AblatorDecals;
using UnityEngine;

static class JobFile
{
    static object Read(string s, Type t)
    {
        if (s == "null") return null;
        float F(string x) => float.Parse(x, CultureInfo.InvariantCulture);
        t = Nullable.GetUnderlyingType(t) ?? t;
        if (t == typeof(float)) return F(s);
        if (t == typeof(int)) return int.Parse(s);
        if (t == typeof(bool)) return s == "1";
        if (t.IsEnum) return Enum.Parse(t, s);
        float[] v = t == typeof(Vector3) || t == typeof(Vector4) ? s.Split(' ').Select(F).ToArray() : null;
        if (t == typeof(Vector3)) return new Vector3(v[0], v[1], v[2]);
        if (t == typeof(Vector4)) return new Vector4(v[0], v[1], v[2], v[3]);
        if (t.IsArray)
        {
            Type e = t.GetElementType();
            string[] items = s == "-" ? new string[0] : s.Split(e.IsArray ? '|' : ';');
            Array a = Array.CreateInstance(e, items.Length);
            for (int i = 0; i < items.Length; i++) a.SetValue(Read(items[i], e), i);
            return a;
        }
        if (typeof(IDictionary).IsAssignableFrom(t))
        {
            var d = (IDictionary)Activator.CreateInstance(t);
            Type[] kv = t.GetGenericArguments();
            foreach (string item in s.Split(new[] { '#' }, StringSplitOptions.RemoveEmptyEntries)) { int eq = item.IndexOf('='); d[Read(item.Substring(0, eq), kv[0])] = Read(item.Substring(eq + 1), kv[1]); }
            return d;
        }
        throw new NotSupportedException(t.Name);
    }

    // empty: the same but for rounding; of arrays only the length and the extent count (the order of parts and faces differs)
    static string Diff(object a, object b)
    {
        if (a == null || b == null || a is Array x && b is Array y && x.Length != y.Length) return a == b ? "" : $"{Short(a)} | game {Short(b)}";
        float[] p = Numbers(a), q = Numbers(b);
        if (p.Length != q.Length) return $"{Short(a)} | game {Short(b)}";
        for (int i = 0; i < p.Length; i++) if (Math.Abs(p[i] - q[i]) > 2e-3f * Math.Max(1, Math.Abs(p[i]))) return $"{Short(a)} {string.Join(" ", p)} | game {string.Join(" ", q)}";
        return "";
    }
    static string Short(object o) => o == null ? "none" : o is Array a ? a.GetType().GetElementType().Name + "[" + a.Length + "]" : o.ToString();
    static float[] Numbers(object o)
    {
        if (o is Vector3 v) return new[] { v.x, v.y, v.z };
        if (o is Vector4 w) return new[] { w.x, w.y, w.z, w.w };
        if (o is float f) return new[] { f };
        if (o is bool || o is int || o is Enum) return new[] { (float)Convert.ToInt32(o) };
        if (!(o is Array all) || all.Length == 0) return new float[0];
        float[][] e = all.Cast<object>().Select(k => Numbers(k)).ToArray();
        return e.Any(k => k.Length != e[0].Length) ? new[] { (float)e.Length } : Enumerable.Range(0, e[0].Length).SelectMany(i => new[] { e.Min(k => k[i]), e.Max(k => k[i]) }).ToArray();
    }

    public static void Compare(string dir, string decalId, string part, TileSettings s, Vector3 n, Vector3 u, Vector3 v, Vector3[] pos, int[] tri, int[] owner)
    {
        string file = Directory.GetFiles(dir, decalId.Substring(decalId.LastIndexOf('_') + 1) + "-*.job").FirstOrDefault();
        if (file == null) { Console.WriteLine($"jobs {part}: no file"); return; }
        var game = new TileSettings();
        Vector3 gn = n, gu = u, gv = v; Vector3[] gp = pos; int[] gt = tri, go = owner;
        Load(file, game, ref gn, ref gu, ref gv, ref gp, ref gt, ref go);
        void Tell(string name, object a, object b) { string d = Diff(a, b); if (d != "") Console.WriteLine($"jobs {part} {name}: {d}"); }
        foreach (var f in typeof(TileSettings).GetFields().Where(f => f.FieldType != typeof(CoverRegion[]) && f.FieldType != typeof(RingLayout))) Tell(f.Name, f.GetValue(s), f.GetValue(game));
        Tell("N", n, gn); Tell("U", u, gu); Tell("V", v, gv);
        Tell("hull points", pos, gp); Tell("hull faces", tri.Length / 3, gt.Length / 3); Tell("hull bodies", owner, go);
    }

    public static SurfaceIndex Load(string file, TileSettings s, ref Vector3 n, ref Vector3 u, ref Vector3 v, ref Vector3[] pos, ref int[] tri, ref int[] owner)
    {
        Dictionary<string, string> all = File.ReadLines(file).Select(l => l.Split('\t')).Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1]);
        T Get<T>(string k) => (T)Read(all[k], typeof(T));
        foreach (var f in typeof(TileSettings).GetFields())
            if (all.TryGetValue(f.Name, out string text) && f.FieldType != typeof(CoverRegion[]) && f.FieldType != typeof(RingLayout)) f.SetValue(s, Read(text, f.FieldType));
            else if (text != "null") Console.WriteLine($"  job: {f.Name} is not in the file, kept"); // a type the driver does not write
        n = Get<Vector3>("job.N"); u = Get<Vector3>("job.U"); v = Get<Vector3>("job.V");
        pos = Get<Vector3[]>("surface.Pos"); tri = Get<int[]>("surface.Tri"); owner = Get<int[]>("surface.Owner");
        return new SurfaceIndex(pos, tri, Vector3.zero, Get<float>("job.Reach"), Get<float>("job.Cell"), Get<float>("job.Smooth"), owner);
    }
}
