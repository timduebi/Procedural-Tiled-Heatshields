using System;
using System.Collections.Generic;
using System.IO;
using KSP.Localization;
using KSP.UI.Screens;
using UnityEngine;

namespace AblatorDecals
{
    // 1.13: only the toolbar and editor event subscriptions stay alive while closed.
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public partial class DecalWindow : MonoBehaviour
    {
        private const string L = "#LOC_AblatorDecals_";
        private const string Lock = "AblatorDecalsWindow";
        private static DecalWindow instance;
        private ApplicationLauncherButton button;
        private Texture2D appIcon;
        private string[] finishes;
        private readonly Dictionary<string, string> labels = new Dictionary<string, string>();
        private readonly List<ModuleAblativeDecal> craft = new List<ModuleAblativeDecal>();
        private readonly List<ModuleAblativeDecal> selection = new List<ModuleAblativeDecal>();
        private readonly Dictionary<string, string> values = new Dictionary<string, string>();
        private readonly Dictionary<string, string> numbers = new Dictionary<string, string>();
        private readonly HashSet<string> editable = new HashSet<string>();
        private readonly string[] totals = new string[5];
        private readonly string[] scopes = new string[4];
        private readonly string[] scopeShort = new string[4];
        private readonly string[] scopeBadges = new string[4];
        private readonly int[] scopeCounts = new int[4];
        private readonly string[] sectionSummaries = new string[4];
        private readonly HashSet<uint> customIds = new HashSet<uint>();
        private string customPickerLabel, customPickerTip;
        private string[] hosts;
        private readonly string[] resolution = new string[2];
        private string hint, state, stateTip, notice, title;
        private float noticeUntil, nextCheck;
        private bool highlight = true, show, dirty, building, blocked, fixedCover, anyCockpit, anyStyle, anyCoverActive;
        private int focus, scope, tab;
        private uint selectedId, selectedPersistent;
        private Part fresh;
        private ModuleAblativeDecal hovered;
        private ControlTypes locked;
        private Rect rect = new Rect(284, 60, 516, 640);
        private float prefW = 516, prefH = 640;
        private float scale = 1;
        private TileOption dragging;
        private string pending, preview;
        private bool dragChanged;
        private float nextPreview;

        private string T(string key)
        {
            if (!labels.TryGetValue(key, out string text)) labels[key] = text = Localizer.Format(L + key);
            return text;
        }

        private void Start()
        {
            instance = this;
            finishes = ModuleAblativeDecal.EnabledFinishes();
            title = string.Join(" ", T("app_title").ToUpperInvariant().ToCharArray());
            SetupPanel();
            SetupPresets();
            // 1.13: KSP Community Fixes changes undo to take a snapshot BEFORE each edit.
            // Check applied patches, since users can disable BetterEditorUndoRedo independently.
            Type cf = Type.GetType("KSPCommunityFixes.KSPCommunityFixes, KSPCommunityFixes");
            Type undo = cf?.Assembly.GetType("KSPCommunityFixes.QoL.BetterEditorUndoRedo");
            undoBefore = undo != null && cf.GetField("patchInstances")?.GetValue(null) is System.Collections.IDictionary patches
                && patches.Contains(undo);
            GameEvents.onGUIApplicationLauncherReady.Add(AddButton);
            GameEvents.onEditorPartEvent.Add(PartEvent);
            GameEvents.onEditorShipModified.Add(Modified);
            GameEvents.onEditorUndo.Add(Restored);
            GameEvents.onEditorRedo.Add(Restored);
            GameEvents.onPartActionUIShown.Add(PartMenu);
            GameEvents.onHideUI.Add(Hide);
            GameEvents.onGameSceneLoadRequested.Add(Leaving);
            if (ApplicationLauncher.Ready) AddButton();
            enabled = false;
        }

        private void AddButton()
        {
            if (button != null || ApplicationLauncher.Instance == null) return;
            if (appIcon == null) appIcon = UiSkin.MakeToolbarIcon();
            button = ApplicationLauncher.Instance.AddModApplication(Open, Close, null, null, null, null,
                ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH, appIcon);
        }

        private void OnDestroy()
        {
            GameEvents.onGUIApplicationLauncherReady.Remove(AddButton);
            GameEvents.onEditorPartEvent.Remove(PartEvent);
            GameEvents.onEditorShipModified.Remove(Modified);
            GameEvents.onEditorUndo.Remove(Restored);
            GameEvents.onEditorRedo.Remove(Restored);
            GameEvents.onPartActionUIShown.Remove(PartMenu);
            GameEvents.onHideUI.Remove(Hide);
            GameEvents.onGameSceneLoadRequested.Remove(Leaving);
            Close();
            if (instance == this) instance = null;
            if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button);
            if (appIcon != null) { UnityEngine.Object.Destroy(appIcon); appIcon = null; }
            skin?.Dispose();
        }

        private void Modified(ShipConstruct ship) { dirty = true; }
        private void Restored(ShipConstruct ship)
        {
            fresh = null;
            startedEdit = dragChanged = false;
            preview = pending = null;
            dragging = null;
            editing = null;
            ClearAutoHover();
            popup = Popup.None;
            dirty = true;
        }

        private void PartEvent(ConstructionEventType type, Part part)
        {
            // Only a new part from the catalogue qualifies. Picking up a decal, copying a
            // subtree, opening a craft and undoing an edit must keep all saved settings.
            if (type == ConstructionEventType.PartCreated)
                fresh = part != null && part.parent == null && part.FindModuleImplementing<ModuleAblativeDecal>() != null ? part : null;
            if (type == ConstructionEventType.PartPicked || type == ConstructionEventType.PartCopied ||
                type == ConstructionEventType.PartDeleted || type == ConstructionEventType.PartDropped) fresh = null;
            if (type != ConstructionEventType.PartAttached || fresh == null || part != fresh) return;
            fresh = null;
            TilePreset p = store.Items.Find(x => x.Id == defaultId);
            if (p == null || part.parent == null) return;
            part.FindModuleImplementing<ModuleAblativeDecal>()?.ApplyOnAttach(p, false, finishes);
            foreach (Part other in part.symmetryCounterparts)
                other?.FindModuleImplementing<ModuleAblativeDecal>()?.ApplyOnAttach(p, part.symMethod == SymmetryMethod.Mirror, finishes);
            // EditorLogic saves the placement just before PartAttached. Replace that
            // snapshot, otherwise redo would attach a shield without the preset.
            if (!undoBefore && ShipConstruction.backups.Count > 0) EditorLogic.fetch.ResetBackup();
        }

        internal static void ShowShield(ModuleAblativeDecal m)
        {
            if (instance == null) return;
            instance.button?.SetTrue(false);
            if (!instance.show) instance.Open();
            instance.Select(m);
        }

        private void PartMenu(UIPartActionWindow window, Part p)
        {
            if (!show || p == null || popup != Popup.None || dragging != null) return;
            ModuleAblativeDecal m = p.FindModuleImplementing<ModuleAblativeDecal>();
            if (m != null && (selection.Count == 0 || m.part.craftID != selectedId)) Select(m);
        }

        private void Select(ModuleAblativeDecal m)
        {
            FinishDrag();
            ClearAutoHover();
            selectedId = m.part.craftID;
            selectedPersistent = m.part.persistentId;
            scope = 0;
            if (tab == 4) tab = section;
            popup = Popup.None;
            editing = null;
            scroll = 0;
            RefreshCraft();
        }

        private void Open()
        {
            show = enabled = true;
            useGUILayout = false;
            scope = 0;
            RefreshCraft();
            if (craft.Count == 0) ScanBelly(0);
            if (loadWarning) Notify("ui_badFiles");
        }

        private void Leaving(GameScenes scene) => Close();
        private void Hide() { button?.SetFalse(false); Close(); }

        private void Close()
        {
            if (show)
            {
                FinishDrag();
                ClearAutoHover();
                WriteState();
                SetHighlight(false);
            }
            popup = Popup.None;
            editing = null;
            typing = moving = resizing = false;
            show = enabled = false;
            SetLock(ControlTypes.None);
        }

        private void SetLock(ControlTypes want)
        {
            if (locked == want) return;
            if (locked != ControlTypes.None) InputLockManager.RemoveControlLock(Lock);
            locked = want;
            if (want != ControlTypes.None) InputLockManager.SetControlLock(want, Lock);
        }

        private void OnDisable() => SetLock(ControlTypes.None);

        private void UpdateLock()
        {
            Vector3 mouse = Input.mousePosition;
            bool over = rect.Contains(new Vector2(mouse.x / scale, (Screen.height - mouse.y) / scale));
            ControlTypes want = over || moving || resizing || dragging != null
                ? ControlTypes.EDITOR_LOCK & ~ControlTypes.EDITOR_UNDO_REDO : ControlTypes.None;
            if (typing) want |= ControlTypes.KEYBOARDINPUT | ControlTypes.EDITOR_LOCK;
            if (attaching) want |= ControlTypes.EDITOR_LOCK;
            if (popup != Popup.None || editing != null) want |= ControlTypes.PAUSE;
            SetLock(want);
        }

        private void Update()
        {
            UpdateLock();
            if (dragging != null)
            {
                if (!Input.GetMouseButton(0)) FinishDrag();
                else if (pending != preview && Time.realtimeSinceStartup >= nextPreview) Preview();
            }
            if (!Input.GetMouseButton(0)) moving = resizing = false;
            if (dirty && dragging == null) RefreshCraft();
            else if (Time.realtimeSinceStartup >= nextCheck) RefreshValues();
        }

        // 1.13: distinguish duplicate part titles by left/right and front-to-back index.
        private string[] DisambiguateParts(List<Part> parts, bool prefixIndex)
        {
            int n = parts.Count;
            var result = new string[n];
            var baseNames = new string[n];
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < n; ++i)
            {
                Part p = parts[i];
                string name = p?.partInfo?.title ?? p?.name ?? "?";
                baseNames[i] = name;
                counts[name] = counts.TryGetValue(name, out int c) ? c + 1 : 1;
            }
            Part root = EditorLogic.RootPart;
            Transform rt = root != null ? root.transform : null;
            var sides = new int[n]; // -1 left, 0 center, +1 right
            var fores = new float[n];
            for (int i = 0; i < n; ++i)
            {
                if (parts[i] == null || counts[baseNames[i]] <= 1) continue;
                Vector3 rel = rt != null ? rt.InverseTransformPoint(parts[i].transform.position) : parts[i].transform.position;
                sides[i] = rel.x < -0.15f ? -1 : rel.x > 0.15f ? 1 : 0;
                fores[i] = rel.y;
            }
            var grouped = new Dictionary<(string, int), List<int>>();
            for (int i = 0; i < n; ++i)
            {
                if (counts[baseNames[i]] <= 1) continue;
                var key = (baseNames[i], sides[i]);
                if (!grouped.TryGetValue(key, out List<int> list)) grouped[key] = list = new List<int>();
                list.Add(i);
            }
            var rank = new int[n];
            var groupSize = new int[n];
            foreach (var list in grouped.Values)
            {
                list.Sort((a, b) => fores[b].CompareTo(fores[a]));
                for (int k = 0; k < list.Count; ++k)
                {
                    rank[list[k]] = k + 1;
                    groupSize[list[k]] = list.Count;
                }
            }
            string leftWord = T("ui_sideLeft");
            string rightWord = T("ui_sideRight");
            for (int i = 0; i < n; ++i)
            {
                string label = baseNames[i];
                if (counts[label] > 1)
                {
                    string tag = sides[i] < 0 ? leftWord : sides[i] > 0 ? rightWord : "";
                    if (groupSize[i] > 1) tag = tag.Length > 0 ? tag + " #" + rank[i] : "#" + rank[i];
                    if (tag.Length > 0) label += "  (" + tag + ")";
                }
                result[i] = prefixIndex ? (i + 1).ToString("00") + "  " + label : label;
            }
            return result;
        }

        private void RefreshCraft()
        {
            SetHighlight(false);
            ClearAutoHover();
            craft.Clear();
            if (EditorLogic.fetch?.ship?.parts != null)
                foreach (Part p in EditorLogic.fetch.ship.parts)
                {
                    if (p == null || p.parent == null) continue;
                    var m = p.FindModuleImplementing<ModuleAblativeDecal>();
                    if (m != null) craft.Add(m);
                }
            var hostParts = new List<Part>(craft.Count);
            for (int i = 0; i < craft.Count; ++i) hostParts.Add(craft[i].part.parent);
            hosts = DisambiguateParts(hostParts, true);
            int index = selectedPersistent == 0 ? -1 : craft.FindIndex(m => m.part.persistentId == selectedPersistent);
            if (index < 0) index = craft.FindIndex(m => m.part.craftID == selectedId);
            if (index < 0) { index = Math.Min(focus, Math.Max(0, craft.Count - 1)); scope = 0; }
            focus = index;
            dirty = false;
            SelectScope(scope);
            if (popup == Popup.Auto && !attaching) ScanBelly(direction);
        }

        private void SetHighlight(bool on)
        {
            if (hovered != null) hovered.HighlightSelection = false;
            hovered = null;
            foreach (var m in selection) if (m != null) m.HighlightSelection = on;
        }

        private void ToggleCustom(ModuleAblativeDecal m)
        {
            if (m == null || craft.Count == 0) return;
            if (scope != 4)
            {
                customIds.Clear();
                foreach (var s in selection) if (s != null) customIds.Add(s.part.craftID);
            }
            uint id = m.part.craftID;
            if (customIds.Contains(id))
            {
                if (customIds.Count > 1) customIds.Remove(id);
            }
            else customIds.Add(id);
            SelectScope(4);
        }

        private void SelectScope(int index)
        {
            SetHighlight(false);
            selection.Clear();
            scope = index;
            int symCount = 0, typeCount = 0;
            if (craft.Count != 0)
            {
                if (index == 4)
                {
                    foreach (var m in craft)
                        if (customIds.Contains(m.part.craftID)) selection.Add(m);
                    if (selection.Count == 0)
                    {
                        scope = index = 0;
                        customIds.Clear();
                    }
                    else
                    {
                        int firstIdx = craft.IndexOf(selection[0]);
                        if (firstIdx >= 0) focus = firstIdx;
                    }
                }
                else customIds.Clear();
                var main = craft[focus];
                selectedId = main.part.craftID;
                selectedPersistent = main.part.persistentId;
                if (index != 4) selection.Add(main);
                foreach (var m in craft)
                {
                    bool isSym = m == main || main.part.symmetryCounterparts.Contains(m.part);
                    bool isType = m == main || main.part.parent.partInfo.name == m.part.parent.partInfo.name;
                    if (isSym) ++symCount;
                    if (isType) ++typeCount;
                    if (index != 4 && m != main && (index == 3 || index == 1 && isSym || index == 2 && isType)) selection.Add(m);
                }
            }
            SetHighlight(highlight);
            scopeCounts[0] = craft.Count == 0 ? 0 : 1;
            scopeCounts[1] = symCount;
            scopeCounts[2] = typeCount;
            scopeCounts[3] = craft.Count;
            scopes[0] = T("ui_one");
            scopes[1] = T("ui_symmetry");
            scopes[2] = T("ui_type");
            scopes[3] = T("ui_all");
            scopeShort[0] = T("ui_oneShort");
            scopeShort[1] = T("ui_symmetry") + " (" + symCount + ")";
            scopeShort[2] = T("ui_type") + " (" + typeCount + ")";
            scopeShort[3] = T("ui_all") + " (" + craft.Count + ")";
            string oneUnit = T("ui_shieldUnit");
            string manyUnit = T("ui_shieldsUnit");
            for (int i = 0; i < 4; ++i)
                scopeBadges[i] = scopeCounts[i] + " " + (scopeCounts[i] == 1 ? oneUnit : manyUnit);
            if (scope == 4)
            {
                scopeLabel = T("ui_customShort") + " (" + selection.Count + ")";
                customPickerLabel = selection.Count + " " + (selection.Count == 1 ? oneUnit : manyUnit) + " " + T("ui_chosen");
                var names = new List<string>(Math.Min(selection.Count, 4));
                for (int i = 0; i < craft.Count && names.Count < 4; ++i)
                    if (selection.Contains(craft[i])) names.Add(hosts[i]);
                customPickerTip = string.Join(", ", names) + (selection.Count > 4 ? " ..." : "");
            }
            else
            {
                scopeLabel = scopeShort[scope];
                customPickerLabel = null;
                customPickerTip = null;
            }
            RefreshValues();
        }

        private bool Mirrored(ModuleAblativeDecal m) => scope == 1 && m != selection[0] && selection[0].part.symMethod == SymmetryMethod.Mirror;

        private void RefreshValues()
        {
            nextCheck = Time.realtimeSinceStartup + (building ? .2f : 1f);
            values.Clear();
            editable.Clear();
            double area = 0, mass = 0, total = 0, cost = 0;
            int count = 0;
            blocked = fixedCover = building = anyCockpit = anyStyle = anyCoverActive = false;
            foreach (var m in craft)
            {
                if (m == null || m.part == null) { dirty = true; return; }
                building |= m.Building;
                if (!ModuleAblativeDecal.VisualOnly) total += m.ProjectedKg(m.capacityPercent);
            }
            foreach (var m in selection)
            {
                area += m.coveredArea;
                count += m.tileCount;
                if (!ModuleAblativeDecal.VisualOnly) { mass += m.ProjectedKg(m.capacityPercent); cost += m.ShieldCost; }
                blocked |= m.AreaOccupied;
                fixedCover |= m.FixedCover;
                anyCockpit |= m.HasCover;
                anyStyle |= m.EdgeStyleAvailable;
                anyCoverActive |= m.HasCover && m.cockpitShape;
                foreach (TileOption option in TileOption.All)
                {
                    string key = option.Key;
                    if (!m.CanEdit(key)) continue;
                    string value = m.EditorValue(key);
                    if (key == "patternAngle" && Mirrored(m)) value = TileOption.Number(-m.patternAngle);
                    values[key] = editable.Add(key) ? value : TilePreset.Merge(values[key], value);
                }
                if (m.CanEdit("shuffle")) editable.Add("shuffle");
            }
            foreach (TileOption o in TileOption.All)
                if (o.Numeric && values.TryGetValue(o.Key, out string number) && number != null)
                    numbers[o.Key] = TileOption.Number(TileOption.Read(number) * o.Scale);
            resolution[0] = ResolveHint(true);
            resolution[1] = ResolveHint(false);
            BuildSectionSummaries();
            totals[0] = area.ToString("0.0") + " m\u00b2";
            totals[1] = count.ToString();
            totals[2] = mass.ToString("0.0") + " kg";
            totals[3] = total.ToString("0.0") + " kg";
            totals[4] = cost.ToString("0");
            string statusKey = blocked ? "ui_blocked" : building ? "ui_building" : selection.Count == 0 ? "ui_empty" : "ui_ready";
            state = selection.Count + " / " + craft.Count + "  \u00b7  " + T(statusKey);
            stateTip = selection.Count + " / " + craft.Count + " " + T("ui_shieldsUnit") + " \u2014 " + T(statusKey);
            hint = craft.Count == 0 ? T("ui_attach")
                : blocked ? T("occupied")
                : fixedCover && !editable.Contains("tileSize") ? T("premade")
                : T("ui_selectHint");
            if (ModuleAblativeDecal.VisualOnly && section == 3) section = 0;
            if (ModuleAblativeDecal.VisualOnly && tab == 3) tab = 0;
        }

        private string FormatSummaryChoice(string key)
        {
            if (!editable.Contains(key)) return null;
            values.TryGetValue(key, out string v);
            if (v == null) return T("ui_mixed");
            return choiceNames.TryGetValue((key, v), out string label) ? label : ChoiceName(TileOption.Find(key), v);
        }

        private string FormatSummaryNum(string key)
        {
            if (!editable.Contains(key)) return null;
            if (!values.TryGetValue(key, out string v) || v == null) return T("ui_mixed");
            var o = TileOption.Find(key);
            return numbers[key] + (o.Unit == "\u00b0" ? "\u00b0" : " " + o.Unit);
        }

        private void BuildSectionSummaries()
        {
            // Section 0: pattern · finish · tileSize
            string pat = FormatSummaryChoice("pattern");
            string fin = FormatSummaryChoice("finish");
            string sz = FormatSummaryNum("tileSize") ?? (fixedCover ? T("ui_fixed") : null);
            sectionSummaries[0] = JoinParts(pat, fin, sz);
            // Section 1: hullForm or cover · maxWrap · coverHeight
            if (anyCoverActive && !editable.Contains("maxWrap"))
                sectionSummaries[1] = T("cockpitShape_on");
            else
                sectionSummaries[1] = JoinParts(FormatSummaryChoice("hullForm"), FormatSummaryNum("maxWrap"), FormatSummaryNum("coverHeight"));
            // Section 2: rccMode or cockpitEdgeStyle
            if (anyStyle && !editable.Contains("rccMode"))
                sectionSummaries[2] = FormatSummaryChoice("cockpitEdgeStyle");
            else if (editable.Contains("rccMode"))
                sectionSummaries[2] = FormatSummaryChoice("rccMode");
            else
                sectionSummaries[2] = T("ui_fixed");
            // Section 3: thickness · capacity
            string thk = FormatSummaryNum("thickness") ?? (fixedCover ? T("ui_fixed") : null);
            string cap = FormatSummaryNum("capacity");
            sectionSummaries[3] = JoinParts(thk, cap);
        }

        private static string JoinParts(string a, string b, string c = null)
        {
            string s = a ?? "";
            if (!string.IsNullOrEmpty(b)) s = s.Length > 0 ? s + " \u00b7 " + b : b;
            if (!string.IsNullOrEmpty(c)) s = s.Length > 0 ? s + " \u00b7 " + c : c;
            return s;
        }

        private string ResolveHint(bool hull)
        {
            string common = null;
            foreach (var m in selection)
            {
                string line;
                if (m.HasCover && m.cockpitShape) line = T("ui_coverHint");
                else if (!hull && !m.RccHasEffect) line = T("ui_noEdge");
                else
                {
                    string result = hull ? T(m.HullFormResolved ? "hullForm_cylinder" : "hullForm_exact")
                        : T(m.RccResolved ? "rccMode_on" : "rccMode_off");
                    string reason = hull ? m.HullFormHint : m.RccHint;
                    line = T("ui_activeResult") + " " + result + (string.IsNullOrWhiteSpace(reason) ? "" : " \u2014 " + reason);
                }
                if (common != null && common != line) return T("ui_mixedHint");
                common = line;
            }
            return common ?? "";
        }

        private bool undoBefore, startedEdit;

        private void StartEdit()
        {
            if (startedEdit) return;
            startedEdit = true;
            if (undoBefore) EditorLogic.fetch.SetBackup();
        }

        private void Backup(bool changed)
        {
            startedEdit = false;
            if (!changed) return;
            if (undoBefore) GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
            else EditorLogic.fetch.SetBackup();
            RefreshValues();
        }

        private bool Change(string key, string value)
        {
            bool changed = false;
            foreach (var m in selection)
            {
                string actual = key == "patternAngle" && Mirrored(m) ? TileOption.Number(-TileOption.Read(value)) : value;
                changed |= m.EditTile(key, actual, StartEdit);
            }
            return changed;
        }

        private void ResetGroup(TileGroup group, string only = null)
        {
            bool changed = false;
            foreach (var m in selection)
            {
                var defaults = new TilePreset();
                foreach (TileOption o in TileOption.All)
                    if (o.Group == group && (only == null || o.Key == only)) defaults.Values[o.Key] = m.DefaultValue(o);
                changed |= m.LoadTiles(defaults, Mirrored(m), finishes, StartEdit);
            }
            Backup(changed);
        }

        private void Preview()
        {
            if (pending == null) return;
            preview = pending;
            dragChanged |= Change(dragging.Key, preview);
            nextPreview = Time.realtimeSinceStartup + .18f;
            RefreshValues();
        }

        private void FinishDrag()
        {
            if (dragging == null) return;
            if (pending != preview) Preview();
            dragging = null;
            pending = preview = null;
            Backup(dragChanged);
            dragChanged = false;
        }
    }
}
