using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AblatorDecals
{
    [Flags]
    internal enum TileGroup { Look = 1, Shape = 2, Edge = 4, Protection = 8, All = 15 }

    // 1.13: one definition of the ranges for typed values, sliders, resets and preset files.
    // File values use the same units as the craft. Only the editor displays lengths in mm.
    internal sealed class TileOption
    {
        internal readonly string Key, Default, Unit;
        internal readonly TileGroup Group;
        internal readonly float Min, Max, Step, CoarseStep, Scale;
        internal readonly string[] Choices;
        internal bool Numeric => Step > 0;
        internal static readonly TileOption[] All =
        {
            new TileOption("pattern", TileGroup.Look, "Hex", "Square", "Brick"),
            new TileOption("finish", TileGroup.Look, "Black"),
            new TileOption("tileSize", TileGroup.Look, 100, 30, 500, 5, 25, "mm"),
            new TileOption("tileGap", TileGroup.Look, 0, 0, 20, .5f, 1, "mm"),
            new TileOption("patternAngle", TileGroup.Look, 0, -90, 90, 1, 15, "°"),
            new TileOption("weathering", TileGroup.Look, 0, 0, 100, 1, 5, "%"),
            new TileOption("tileLoss", TileGroup.Look, 0, 0, 20, 1, 1, "%"),
            new TileOption("cockpitShape", TileGroup.Shape, "True", "False"),
            new TileOption("hullForm", TileGroup.Shape, "Auto", "Cylinder", "Exact"),
            new TileOption("maxWrap", TileGroup.Shape, 100, 10, 180, 1, 10, "°"),
            new TileOption("coverHeight", TileGroup.Shape, 100, 1, 100, 1, 5, "%"),
            new TileOption("keepHatches", TileGroup.Shape, "True", "False"),
            new TileOption("keepWindows", TileGroup.Shape, "True", "False"),
            new TileOption("tileSolar", TileGroup.Shape, "True", "False"),
            new TileOption("rccMode", TileGroup.Edge, "Auto", "On", "Off"),
            new TileOption("cockpitEdgeStyle", TileGroup.Edge, "True", "False"),
            new TileOption("thickness", TileGroup.Protection, 25, 5, 300, 1, 25, "mm"),
            new TileOption("capacity", TileGroup.Protection, 100, 5, 100, 1, 5, "%"),
            new TileOption("tileShedding", TileGroup.Protection, "False", "True")
        };

        private TileOption(string key, TileGroup group, string first, params string[] others)
        {
            Key = key;
            Group = group;
            Default = first;
            Choices = new string[others.Length + 1];
            Choices[0] = first;
            others.CopyTo(Choices, 1);
        }

        private TileOption(string key, TileGroup group, float initial, float min, float max, float step, float coarseStep, string unit)
        {
            Key = key;
            Group = group;
            Unit = unit;
            Scale = unit == "mm" ? 1000 : 1;
            Min = min;
            Max = max;
            Step = step;
            CoarseStep = coarseStep;
            Default = Number(initial / Scale);
        }

        internal static TileOption Find(string key) => Array.Find(All, x => x.Key == key);
        internal static string Number(float f) => f.ToString("0.#####", CultureInfo.InvariantCulture);
        internal static float Read(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        internal static bool TryNumber(string text, out float value) =>
            float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);

        internal string Snap(float displayed, bool coarse = false)
        {
            float clamped = Math.Max(Min, Math.Min(Max, displayed));
            float snapped;
            if (coarse && CoarseStep > Step)
            {
                snapped = (float)Math.Round(clamped / CoarseStep, MidpointRounding.AwayFromZero) * CoarseStep;
                snapped = Math.Max(Min, Math.Min(Max, snapped));
            }
            else
            {
                snapped = Min + (float)Math.Round((clamped - Min) / Step, MidpointRounding.AwayFromZero) * Step;
                snapped = Math.Max(Min, Math.Min(Max, snapped));
            }
            if (Math.Abs(snapped) < 1e-6f) snapped = 0f;
            return Number(snapped / Scale);
        }

        internal string Validate(string value)
        {
            if (Numeric) return TryNumber(value, out float f) ? Snap(f * Scale) : null;
            if (Key == "finish") return TilePreset.ValidName(value) ? value : null; // optional texture packs
            return Array.Find(Choices, v => string.Equals(v, value, StringComparison.OrdinalIgnoreCase));
        }
    }

    internal sealed class TilePreset
    {
        internal string Id, Name;
        internal bool BuiltIn { get; set; }
        internal readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        internal TileGroup Groups
        {
            get
            {
                TileGroup result = 0;
                foreach (TileOption opt in TileOption.All)
                    if (Values.ContainsKey(opt.Key)) result |= opt.Group;
                return result;
            }
        }

        internal static bool ValidName(string s)
        {
            if (string.IsNullOrWhiteSpace(s) || s.Length > 48 || s != s.Trim() || s.EndsWith(".", StringComparison.Ordinal)) return false;
            foreach (char c in s)
                if (!char.IsLetterOrDigit(c) && " _-.()+&".IndexOf(c) < 0) return false;
            return true;
        }

        // Null denotes disagreement, including when an earlier pair was already mixed.
        internal static string Merge(string a, string b) => a == b ? a : null;

        internal string Encode()
        {
            var b = new StringBuilder("HEAT_TILE_PRESET\n{\n    version = 1\n    name = ").Append(Name).Append('\n');
            foreach (TileOption opt in TileOption.All)
                if (Values.TryGetValue(opt.Key, out string value))
                    b.Append("    ").Append(opt.Key).Append(" = ").Append(value).Append('\n');
            return b.Append("}\n").ToString();
        }

        // Read just the flat ConfigNode we write. Reject damaged nodes, duplicate keys and
        // trailing data before touching any shield. Never interpret a shared name as a path.
        internal static TilePreset Decode(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length > 16384) return null;
            string[] lines = text.Trim().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 6 || lines[0].Trim() != "HEAT_TILE_PRESET" || lines[1].Trim() != "{" || lines[lines.Length - 1].Trim() != "}") return null;
            var result = new TilePreset();
            bool version = false;
            for (int i = 2; i < lines.Length - 1; ++i)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal)) continue;
                int pos = line.IndexOf('=');
                if (pos <= 0) return null;
                string key = line.Substring(0, pos).Trim(), value = line.Substring(pos + 1).Trim();
                if (key == "version" && value == "1" && !version) version = true;
                else if (key == "name" && result.Name == null && ValidName(value)) result.Name = value;
                else
                {
                    string normalized = TileOption.Find(key)?.Validate(value);
                    if (normalized == null || result.Values.ContainsKey(key)) return null;
                    result.Values.Add(key, normalized);
                }
            }
            return version && result.Name != null && result.Values.Count > 0 ? result : null;
        }
    }

    internal sealed class PresetStore
    {
        private readonly string folder;
        internal PresetStore(string folder) { this.folder = folder; }
        internal readonly List<TilePreset> Items = new List<TilePreset>();
        internal bool NameUsed(string name, TilePreset except = null) =>
            Items.Exists(p => p != except && string.Equals(name, p.Name, StringComparison.OrdinalIgnoreCase));

        internal bool Load()
        {
            bool clean = true;
            Items.RemoveAll(p => !p.BuiltIn);
            if (!Directory.Exists(folder)) return true;
            try
            {
                foreach (string file in Directory.GetFiles(folder, "*.cfg"))
                {
                    try
                    {
                        var p = new FileInfo(file).Length <= 65536 ? TilePreset.Decode(File.ReadAllText(file)) : null;
                        if (p == null || NameUsed(p.Name)) { clean = false; continue; }
                        p.Id = Path.GetFileName(file);
                        Items.Add(p);
                    }
                    catch (IOException) { clean = false; }
                    catch (UnauthorizedAccessException) { clean = false; }
                }
            }
            catch (IOException) { clean = false; }
            catch (UnauthorizedAccessException) { clean = false; }
            return clean;
        }

        internal void Save(TilePreset p, TilePreset replace = null)
        {
            if (!TilePreset.ValidName(p.Name) || NameUsed(p.Name, replace) || replace?.BuiltIn == true || p.Values.Count == 0)
                throw new ArgumentException();
            p.Id = replace?.Id ?? Guid.NewGuid().ToString("N") + ".cfg";
            string encoded = p.Encode();
            if (TilePreset.Decode(encoded) == null) throw new ArgumentException();
            Write(p.Id, encoded);
            if (replace != null) Items[Items.IndexOf(replace)] = p;
            else Items.Add(p);
        }

        internal void Delete(TilePreset p)
        {
            if (p.BuiltIn || !Items.Contains(p)) throw new ArgumentException();
            File.Delete(Path.Combine(folder, p.Id));
            Items.Remove(p);
        }

        internal string ReadState()
        {
            string path = Path.Combine(folder, "window.state");
            return File.Exists(path) && new FileInfo(path).Length < 4096 ? File.ReadAllText(path) : "";
        }

        internal void WriteState(string value) => Write("window.state", value);

        private void Write(string file, string text)
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, file);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, text, new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
