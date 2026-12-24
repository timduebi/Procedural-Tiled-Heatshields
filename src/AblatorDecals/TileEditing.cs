using System;
using System.Reflection;
using UnityEngine;

namespace AblatorDecals
{
    public partial class ModuleAblativeDecal
    {
        // 1.13: keep the optional B9 swatches. Its two extra dialog buttons duplicate the selectors.
        private void ConfigureQuickMenu()
        {
            // UI_Control(scene = Editor) re-enables its field when KSP builds the controls,
            // even when the KSPField attribute said false. Hide after that initialization.
            // Tile size, thickness and RCC stay: the rows most often wanted without opening the window.
            foreach (string name in new[] { nameof(tileGap), nameof(patternAngle), nameof(tileLoss),
                nameof(weathering), nameof(cockpitShape), nameof(keepHatches), nameof(keepWindows), nameof(tileSolar),
                nameof(cockpitEdgeStyle), nameof(capacityPercent), nameof(tileShedding) })
                Fields[name].guiActiveEditor = false;
            foreach (PartModule m in part.Modules)
            {
                string id = SwitchId(m);
                if (id != "tilePattern" && id != "tileFinish") continue;
                BaseEvent more = m.Events["ShowSubtypesWindow"];
                if (more != null) more.guiActiveEditor = false;
            }
        }

        private static string SwitchId(PartModule m) => m.moduleName == "ModuleB9PartSwitch"
            ? m.GetType().GetField("moduleID")?.GetValue(m) as string : null;

        // SwitchSubtype broadcasts to all symmetry counterparts. Use B9's single-part
        // entry point so a user can paint just one side, even after saving and reloading.
        private bool SetAppearance(string key, string value)
        {
            string id = key == "pattern" ? "tilePattern" : "tileFinish";
            foreach (PartModule m in part.Modules)
            {
                if (SwitchId(m) != id) continue;
                MethodInfo change = m.GetType().GetMethod("UpdateFromSymmetry", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new[] { typeof(string) }, null);
                if (change == null || value == "Brick") return false;
                try { change.Invoke(m, new object[] { value }); }
                catch (TargetInvocationException e)
                {
                    Debug.LogWarning("[AblatorDecals] B9 " + id + ": " + e.InnerException?.Message);
                    return false;
                }
                return Same(EditorValue(key), value);
            }
            if (key == "pattern") pattern = value;
            else if (finishModule != null) finishModule.finish = value;
            else return false;
            if (decalRoot != null) SyncSettings();
            return true;
        }

        // PAW symmetry stays stock-like but no longer overwrites unrelated edits on the other side.
        private void CopyQuickEdit(string key)
        {
            if (key == nameof(finishUi)) key = "finish";
            if (key == null) return;
            foreach (Part p in part.symmetryCounterparts)
                p?.FindModuleImplementing<ModuleAblativeDecal>()?.EditTile(key, EditorValue(key));
        }

        internal bool Building => rebuildPending || rebuildNow || running || dirty;
        internal bool AreaOccupied => blocked;
        internal bool FixedCover => premadeShown;
        internal bool HasCover => part.parent != null && CoverPlanes(part.parent) != null;
        internal bool EdgeStyleAvailable => CoverOfParent()?.EdgeStyle == true;

        // Use the same wet cost as ShipConstruct.GetShipCosts.
        internal float ShieldCost => part.partInfo.cost + part.GetModuleCosts(part.partInfo.cost) +
            (ablator == null ? 0 : ablator.info.unitCost * (float)(ablator.amount - ablator.maxAmount));

        internal string EditorValue(string key)
        {
            switch (key)
            {
                case "pattern": return pattern;
                case "finish": return Finish;
                case "tileSize": return TileOption.Number(tileSize);
                case "patternAngle": return TileOption.Number(patternAngle);
                case "tileGap": return TileOption.Number(tileGap);
                case "tileLoss": return TileOption.Number(tileLoss);
                case "weathering": return TileOption.Number(weathering);
                case "hullForm": return hullForm;
                case "maxWrap": return TileOption.Number(maxWrap);
                case "coverHeight": return TileOption.Number(coverHeight);
                case "keepHatches": return keepHatches.ToString();
                case "keepWindows": return keepWindows.ToString();
                case "tileSolar": return tileSolar.ToString();
                case "cockpitShape": return cockpitShape.ToString();
                case "rccMode": return rccMode;
                case "cockpitEdgeStyle": return cockpitEdgeStyle.ToString();
                case "capacity": return TileOption.Number(capacityPercent);
                case "thickness": return TileOption.Number(thickness);
                case "tileShedding": return tileShedding.ToString();
                default: return null;
            }
        }

        internal string DefaultValue(TileOption option)
        {
            if (option.Key != "keepHatches") return option.Default;
            string host = part.parent?.partInfo?.name;
            return (!(Same(host, "mk3CrewCabin") || Same(host, "Large_Crewed_Lab") || Same(host, "Large.Crewed.Lab"))).ToString();
        }

        internal bool CanEdit(string key)
        {
            switch (key)
            {
                case "cockpitShape": return HasCover;
                case "cockpitEdgeStyle": return EdgeStyleAvailable;
                case "maxWrap": case "hullForm": case "rccMode": return CoverOfParent() == null;
                case "tileSize": case "patternAngle": case "tileGap": case "thickness":
                case "coverHeight": return !FixedSizes;
                case "shuffle": return Premade(CoverOfParent()) == null;
                default: return true;
            }
        }

        // One field at a time. Never call a PAW symmetry handler for a scoped change.
        internal bool EditTile(string key, string value, Action start = null)
        {
            if (!CanEdit(key) || (key != "shuffle" && EditorValue(key) == value)) return false;
            start?.Invoke();
            switch (key)
            {
                case "pattern": case "finish":
                    if (!SetAppearance(key, value)) return false;
                    break;
                case "tileSize": tileSize = TileOption.Read(value); break;
                case "patternAngle": patternAngle = TileOption.Read(value); break;
                case "tileGap": tileGap = TileOption.Read(value); break;
                case "tileLoss": tileLoss = TileOption.Read(value); break;
                case "weathering": weathering = TileOption.Read(value); ApplyChar(0f); return true;
                case "shuffle": seed = UnityEngine.Random.Range(0, 1000000); break;
                case "hullForm": SetHullForm(value); break;
                case "maxWrap": maxWrap = TileOption.Read(value); break;
                case "coverHeight": coverHeight = TileOption.Read(value); break;
                case "keepHatches": keepHatches = bool.Parse(value); keepHatchesInit = true; break;
                case "keepWindows": keepWindows = bool.Parse(value); keepWindowsInit = true; break;
                case "tileSolar": tileSolar = bool.Parse(value); break;
                case "cockpitShape": cockpitShape = bool.Parse(value); break;
                case "rccMode": SetRccMode(value); break;
                case "cockpitEdgeStyle": cockpitEdgeStyle = bool.Parse(value); break;
                case "capacity": SetCapacity(TileOption.Read(value)); return true;
                case "thickness": thickness = TileOption.Read(value); break;
                case "tileShedding": TileSheddingValue = bool.Parse(value); return true;
                default: return false;
            }
            rebuildPending = true;
            touched = this;
            return true;
        }

        internal bool LoadTiles(TilePreset preset, bool mirror, string[] finishes, Action start = null)
        {
            // These change which of the other options are effective.
            bool changed = false;
            foreach (string key in new[] { "cockpitShape", "tileLoss" })
                if (preset.Values.TryGetValue(key, out string value)) changed |= EditTile(key, value, start);
            foreach (TileOption option in TileOption.All)
            {
                string key = option.Key;
                if (!preset.Values.TryGetValue(key, out string value) || key == "cockpitShape" || key == "tileLoss") continue;
                if (VisualOnly && option.Group == TileGroup.Protection) continue;
                if (key == "finish")
                {
                    string enabled = Array.Find(finishes, f => Same(f, value));
                    if (enabled == null) continue;
                    value = enabled;
                }
                if (mirror && key == "patternAngle") value = TileOption.Number(-TileOption.Read(value));
                changed |= EditTile(key, value, start);
            }
            return changed;
        }

        internal void ApplyOnAttach(TilePreset preset, bool mirror, string[] finishes)
        {
            detached = false;
            InitParentDefaults();
            LoadTiles(preset, mirror, finishes);
        }
    }
}
