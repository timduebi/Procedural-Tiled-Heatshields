using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// hash=1: one FNV-1a 64 over every bit of a build's output (all public fields of TileResult, PartTiles, Box, Foot ... and the
// outlines), to prove that a speed-up changed nothing. Floats count by their bits (-0 and NaN payloads too).
static class OutputHash
{
    static readonly Dictionary<Type, FieldInfo[]> fields = new Dictionary<Type, FieldInfo[]>();

    public static ulong Of(params object[] items)
    {
        ulong h = 14695981039346656037UL;
        foreach (object o in items) Add(ref h, o);
        return h;
    }

    static void Mix(ref ulong h, ulong v)
    {
        for (int i = 0; i < 8; i++) { h ^= v & 255; h = unchecked(h * 1099511628211UL); v >>= 8; }
    }

    static void Add(ref ulong h, object o)
    {
        switch (o)
        {
            case null: Mix(ref h, 0x6e756c6cUL); return;
            case float f: Mix(ref h, (uint)BitConverter.ToInt32(BitConverter.GetBytes(f), 0)); return;
            case double d: Mix(ref h, (ulong)BitConverter.DoubleToInt64Bits(d)); return;
            case int i: Mix(ref h, unchecked((ulong)i)); return;
            case bool b: Mix(ref h, b ? 1UL : 2UL); return;
            case string s: foreach (char c in s) Mix(ref h, c); return;
            case UnityEngine.Vector3 v: Add(ref h, v.x); Add(ref h, v.y); Add(ref h, v.z); return;
            case UnityEngine.Vector2 v: Add(ref h, v.x); Add(ref h, v.y); return;
            case IEnumerable e:
                int n = 0;
                foreach (object x in e) { Add(ref h, x); n++; }
                Mix(ref h, unchecked((ulong)n));
                return;
        }
        Type t = o.GetType();
        if (t.IsEnum) { Mix(ref h, unchecked((ulong)Convert.ToInt64(o))); return; }
        if (t.IsPrimitive) throw new NotSupportedException(t.FullName);
        if (!fields.TryGetValue(t, out FieldInfo[] fs))
            fields[t] = fs = t.GetFields(BindingFlags.Instance | BindingFlags.Public).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
        foreach (FieldInfo f in fs) Add(ref h, f.GetValue(o));
    }
}
