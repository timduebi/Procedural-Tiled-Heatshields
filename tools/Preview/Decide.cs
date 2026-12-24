using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using AblatorDecals;
using UnityEngine;

static partial class Program // 1.13: what "Auto" decides on every part (--decide)
{
    static PartTraits TraitsOf(Node part)
    {
        var mods = part.Nodes.Where(m => m.Name == "MODULE").Select(m => m.Get("name") ?? "").ToList();
        bool control = mods.Any(m => m == "ModuleControlSurface" || m == "ModuleAeroSurface" || m == "FARControllableSurface");
        return new PartTraits // as PartPredictor.Traits
        {
            IsLifting = control || mods.Any(m => m == "ModuleLiftingSurface" || m == "FARWingAerodynamicModel" || m == "WingProcedural"),
            IsControlSurface = control,
            IsCommand = mods.Contains("ModuleCommand"), IsCargoBay = mods.Contains("ModuleCargoBay"), IsIntake = mods.Contains("ModuleResourceIntake"),
            Tank = !mods.Any(m => m.StartsWith("ModuleEngines")) && part.Nodes.Any(m => m.Name == "RESOURCE" && m.Get("name") != "ElectricCharge"),
            IsDocking = mods.Contains("ModuleDockingNode"), Moves = mods.Any(PartPredictor.Moving),
            IsAeroCategory = (part.Get("category") ?? "").Trim().Equals("Aero", StringComparison.OrdinalIgnoreCase),
            Crew = int.TryParse(part.Get("CrewCapacity"), out int c) ? c : 0,
            StackNodes = part.Values.Count(kv => kv.Key.StartsWith("node_stack_")),
        };
    }

    static (Vector3[] pos, int[] tri, int[] owner) Hull(CraftPart cp) // owner 1: flaps and doors
    {
        var pos = new List<Vector3>();
        var tri = new List<int>();
        var owner = new List<int>();
        foreach (var (verts, tris, flap) in HullMeshes(cp))
        {
            tri.AddRange(tris.Select(i => i + pos.Count));
            pos.AddRange(verts);
            owner.AddRange(Enumerable.Repeat(flap == null ? 0 : 1, tris.Length / 3));
        }
        return (pos.ToArray(), tri.ToArray(), owner.ToArray());
    }

    static int Decide(string gd, string outFile, string beforeFile)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        gameData = gd;
        overrides = new Dictionary<string, string>();
        LoadConfigCache(Path.Combine(gd, "ModuleManager.ConfigCache"));
        var before = new Dictionary<string, string[]>();
        if (beforeFile != null)
            foreach (string l in File.ReadLines(beforeFile)) { string[] f = l.Split('\t'); if (f.Length >= 5) before[f[0] + "/" + f[1]] = f; }
        var tsv = new List<string>();
        var rows = new List<(int rank, string line)>();
        var ms = new List<double>();
        int changed = 0, barrels = 0, wings = 0;
        foreach (var kv in partConfigs.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
        {
            Node part = kv.Value.part;
            Node pv = part.Nodes.FirstOrDefault(m => m.Name == "MODULE" && m.Get("name") == "ModulePartVariants");
            // only variants that swap meshes
            var variants = pv == null ? new List<string>() : pv.Nodes.Where(m => m.Name == "VARIANT" && m.Nodes.Any(g => g.Name == "GAMEOBJECTS")).Select(m => m.Get("name")).ToList();
            if (variants.Count == 0) variants.Add(null);
            foreach (string variant in variants)
            {
                string name = part.Get("name"), mod = kv.Value.dir.Split('/')[0];
                var (pos, tri, owner) = Hull(new CraftPart(Node.Parse($"PART\n{{\npart = {name}_1\npos = 0,0,0\nrot = 0,0,0,1\nattm = 0\n{(variant != null ? "moduleVariantName = " + variant + "\n" : "")}}}\n").Nodes[0]));
                if (tri.Length == 0) continue;
                PartTraits t = TraitsOf(part);
                var watch = Stopwatch.StartNew();
                HullShape h = PartPredictor.Shape(pos, tri, owner, Vector3.up, Vector3.zero, owner.Any(o => o != 0) || t.Moves);
                ms.Add(watch.Elapsed.TotalMilliseconds);
                bool rcc = PartPredictor.PredictCarbonBorder(t, pos, tri, owner);
                PartPredictor.Plate(pos, tri, owner, out float ratio, out float share);
                tsv.Add($"{name}\t{variant}\t{mod}\t{h.Barrel}\t{rcc}");
                string was = "-", wasRcc = "-";
                if (before.TryGetValue(name + "/" + variant, out string[] b)) { was = b[3] == "True" ? "cylinder" : "exact"; wasRcc = b[4] == "True" ? "on" : "off"; }
                string now = h.Barrel ? "cylinder" : "exact", nowRcc = rcc ? "on" : "off";
                bool formNew = was != "-" && was != now, rccNew = wasRcc != "-" && wasRcc != nowRcc;
                if (formNew || rccNew) changed++;
                if (h.Barrel) barrels++;
                if (rcc) wings++;
                rows.Add((rccNew ? 0 : formNew ? 1 : 2, $"| {name} | {variant} | {mod} | {was} | {(formNew ? $"**{now}**" : now)} | {h.Why} | {(h.Barrel ? "" : h.Round ? "yes" : "no")} | {wasRcc} | {(rccNew ? $"**{nowRcc}**" : nowRcc)} | " +
                    (h.Skin == null ? $" | {h.Length:F2} | | | | | | | " : $"{h.Radius:F2} | {h.Length:F2} | {100 * h.Around:F0} | {100 * h.Lobes:F1} | {100 * h.Recessed:F0} | {h.Bulge:F0} | {100 * h.Straight:F0} | {h.Narrow:F2} | ") +
                    (t.IsLifting ? $"{ratio:F2} | {share:F2} |" : " | |")));
            }
        }
        ms.Sort();
        var md = new List<string>
        {
            $"{rows.Count} parts and variants with their own mesh: {barrels} smooth cylinder, {wings} with RCC, {changed} decided differently than before (listed first).",
            $"Detection of the hull form: median {ms[ms.Count / 2]:F1} ms, 95 % under {ms[(int)(0.95 * ms.Count)]:F1} ms, longest {ms[ms.Count - 1]:F1} ms.", "",
            "\"why\": first rule against the cylinder. \"by hand\": may the player still choose the cylinder? around: skin with hull behind it; lobes: strongest wave of the outline in % of the radius;",
            "recessed: share of the wall under the skin; bulge: width of what stands out; straight: share of the length with the main radius; narrow: narrowest / main radius; thick, face: plate test of lifting parts.", "",
            "| part | variant | mod | form before | form now | why | by hand | RCC before | RCC now | r m | length m | around % | lobes % | recessed % | bulge ° | straight % | narrow | thick | face |",
            "|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|",
        };
        md.AddRange(rows.OrderBy(r => r.rank).Select(r => r.line)); // stable: by name within
        File.WriteAllLines(outFile, md);
        File.WriteAllLines(Path.ChangeExtension(outFile, ".tsv"), tsv); // "before" for the next comparison
        Console.WriteLine(string.Join("\n", md.Take(2)));
        return 0;
    }
}
