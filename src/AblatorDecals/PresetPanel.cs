using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static AblatorDecals.UiSkin;
using static UnityEngine.TextAnchor;

namespace AblatorDecals
{
    public partial class DecalWindow
    {
        private PresetStore store;
        private TilePreset current, incoming;
        private TileGroup groups;
        private string defaultId = "", inputName = "", cachedDefaultId = null;
        private bool loadWarning;
        private readonly Dictionary<string, string> presetSummaryCache = new Dictionary<string, string>();
        private string defaultBanner;
        private bool IsNamePopup => popup == Popup.Save || popup == Popup.Rename || popup == Popup.Import;

        private void SetupPresets()
        {
            store = new PresetStore(Path.Combine(KSPUtil.ApplicationRootPath, "PluginData", "AblatorDecals"));
            BuiltIn("starship", "Hex", "Black");
            BuiltIn("shuttle", "Square", "Black");
            BuiltIn("shuttle_white", "Square", "White");
            BuiltIn("delta", "Hex", "Steel");
            current = store.Items[0];
            loadWarning = !store.Load();
            try
            {
                string[] s = store.ReadState().Split('|');
                if (s.Length == 7)
                {
                    if (TileOption.TryNumber(s[0], out float x) && TileOption.TryNumber(s[1], out float y)
                        && TileOption.TryNumber(s[2], out float w) && TileOption.TryNumber(s[3], out float h))
                    {
                        prefW = Mathf.Clamp(w, 480, 760);
                        prefH = Mathf.Clamp(h, 350, 840);
                        rect = new Rect(x, y, prefW, prefH);
                    }
                    if (int.TryParse(s[4], out int last)) tab = section = Mathf.Clamp(last, -1, 3);
                    highlight = s[5] != "0";
                    if (store.Items.Exists(p => p.Id == s[6])) defaultId = s[6];
                }
            }
            catch (Exception e) { StorageError(e); loadWarning = true; }
            RefreshPresetCache();
        }

        private void RefreshPresetCache()
        {
            cachedDefaultId = defaultId;
            presetSummaryCache.Clear();
            foreach (TilePreset p in store.Items) presetSummaryCache[p.Id] = BuildPresetSummary(p);
            string preferred = store.Items.Find(p => p.Id == defaultId)?.Name ?? T("ui_factory");
            defaultBanner = T("ui_defaultBanner") + " " + preferred;
        }

        private string BuildPresetSummary(TilePreset p)
        {
            var parts = new List<string>(5);
            if (p.Values.TryGetValue("pattern", out string pat))
                parts.Add(ChoiceName(TileOption.Find("pattern"), pat));
            if (p.Values.TryGetValue("finish", out string fin))
            {
                string label = ChoiceName(TileOption.Find("finish"), fin);
                parts.Add(MissingFinish(p) ? label + " (" + T("ui_missingFinish") + ")" : label);
            }
            if (p.Values.TryGetValue("tileSize", out string sz))
                parts.Add(TileOption.Number(TileOption.Read(sz) * 1000f) + " mm");
            if (!ModuleAblativeDecal.VisualOnly && p.Values.TryGetValue("thickness", out string thk))
                parts.Add(TileOption.Number(TileOption.Read(thk) * 1000f) + " mm");
            if (p.Values.TryGetValue("weathering", out string wth) && TileOption.Read(wth) > 0)
                parts.Add(T("weathering") + " " + wth + "%");
            TileGroup g = p.Groups;
            if ((g & TileGroup.Shape) != 0) parts.Add(T("ui_shape"));
            if ((g & TileGroup.Edge) != 0) parts.Add(T("ui_edge"));
            return parts.Count > 0 ? string.Join(" \u00b7 ", parts) : GroupLine(p);
        }

        private void BuiltIn(string name, string pattern, string finish)
        {
            if (Array.IndexOf(finishes, finish) < 0) return; // switched off in Textures.cfg (white by default)
            store.Items.Add(new TilePreset
            {
                Id = name, Name = T("preset_" + name), BuiltIn = true,
                Values = { { "pattern", pattern }, { "finish", finish }, { "tileSize", "0.1" }, { "thickness", "0.025" } }
            });
        }

        private void StorageError(Exception e)
        {
            Debug.LogWarning("[AblatorDecals] PluginData: " + e.Message);
            Notify("ui_io");
        }

        private bool WriteState()
        {
            try
            {
                store.WriteState(string.Join("|", TileOption.Number(rect.x), TileOption.Number(rect.y),
                    TileOption.Number(prefW), TileOption.Number(prefH), section.ToString(), highlight ? "1" : "0", defaultId));
                return true;
            }
            catch (Exception e) { StorageError(e); return false; }
        }

        private void Notify(string key)
        {
            notice = T(key);
            noticeUntil = Time.realtimeSinceStartup + 4;
        }

        private bool MissingFinish(TilePreset p) => p.Values.TryGetValue("finish", out string finish) &&
            Array.FindIndex(finishes, x => string.Equals(x, finish, StringComparison.OrdinalIgnoreCase)) < 0;

        private void ApplyPreset(TilePreset p)
        {
            bool changed = false;
            foreach (var m in selection) changed |= m.LoadTiles(p, Mirrored(m), finishes, StartEdit);
            Backup(changed);
            Notify(MissingFinish(p) ? "ui_skipped" : changed ? "ui_applied" : "ui_unchanged");
        }

        private TilePreset Capture()
        {
            var p = new TilePreset { Name = inputName.Trim() };
            foreach (TileOption option in TileOption.All)
                if ((groups & option.Group) != 0 && values.TryGetValue(option.Key, out string value) && value != null)
                    p.Values[option.Key] = value;
            return p;
        }

        private void CommitPreset()
        {
            try
            {
                if (popup == Popup.Delete)
                {
                    store.Delete(current);
                    if (current.Id == defaultId) { defaultId = ""; WriteState(); }
                    current = store.Items[0];
                }
                else
                {
                    var replace = popup == Popup.Rename || popup == Popup.Replace ? current : null;
                    string name = inputName.Trim();
                    if (!TilePreset.ValidName(name)) { Notify("ui_badName"); return; }
                    if (store.NameUsed(name, replace)) { Notify("ui_duplicate"); return; }
                    var p = popup == Popup.Import ? incoming : popup == Popup.Rename ? TilePreset.Decode(current.Encode()) : Capture();
                    if (p == null || p.Values.Count == 0) { Notify("ui_noCommon"); return; }
                    if (popup == Popup.Replace && ModuleAblativeDecal.VisualOnly) // it has no thickness and ablator to capture: the preset keeps its own
                        foreach (TileOption option in TileOption.All)
                            if (option.Group == TileGroup.Protection && current.Values.TryGetValue(option.Key, out string kept)) p.Values[option.Key] = kept;
                    p.Name = name;
                    store.Save(p, replace);
                    current = p;
                    Notify(MissingFinish(p) ? "ui_skipped" : "ui_saved");
                }
                RefreshPresetCache();
                SetPopup(Popup.None);
            }
            catch (Exception e) { StorageError(e); }
        }

        private void BeginPreset(Popup next)
        {
            if (next == Popup.Import)
            {
                incoming = TilePreset.Decode(GUIUtility.systemCopyBuffer);
                if (incoming == null) { Notify("ui_badImport"); return; }
            }
            inputName = next == Popup.Import ? incoming.Name : next == Popup.Save ? "" : current.Name;
            groups = next == Popup.Replace ? current.Groups : TileGroup.All;
            if (ModuleAblativeDecal.VisualOnly) groups &= ~TileGroup.Protection;
            SetPopup(next);
        }

        private string GroupLine(TilePreset p)
        {
            string line = "";
            TileGroup contained = p.Groups;
            for (int i = 0; i < 4; ++i)
                if (((int)contained & (1 << i)) != 0 && (i < 3 || !ModuleAblativeDecal.VisualOnly))
                    line += (line.Length == 0 ? "" : " \u00b7 ") + T(Tabs[i]);
            return line;
        }

        private void DrawPresets(ref float y)
        {
            if (cachedDefaultId != defaultId) RefreshPresetCache();
            bool valid = selection.Count > 0;
            float half = (bodyWidth - 8) / 2f;
            if (Press(new Rect(1, y, half, 32), T("ui_new"), true, T("ui_newHint"), null, valid, T("ui_needShield")))
                BeginPreset(Popup.Save);
            if (Press(new Rect(half + 7, y, half, 32), T("ui_import"), false, T("ui_importHint")))
                BeginPreset(Popup.Import);
            y += 39;

            // Explicit default indicator always visible above the cards.
            Rect defStrip = new Rect(1, y, bodyWidth - 2, 26);
            Frame(defStrip, Card, defaultId.Length > 0 ? ActiveDim : Button);
            skin.Print(new Rect(10, y, bodyWidth - 20, 26), defaultBanner, skin.Small, defaultId.Length > 0 ? Active : Muted);
            y += 33;

            for (int i = 0; i < store.Items.Count; ++i)
            {
                var p = store.Items[i];
                if (y > -60 && y < bodyHeight)
                {
                    bool isDefault = p.Id == defaultId;
                    Rect card = new Rect(1, y, bodyWidth - 2, 56);
                    Frame(card, Card, isDefault ? Active : Edge);
                    if (isDefault)
                    {
                        Box(new Rect(card.x + 1, card.y + 1, card.width - 2, card.height - 2), Tint);
                        Box(new Rect(card.x + 1, card.y + 1, 3, card.height - 2), Active);
                    }
                    // Framed pattern + finish preview box
                    Frame(new Rect(10, y + 7, 28, 42), Black, Button);
                    if (p.Values.TryGetValue("pattern", out string pattern)) skin.Swatch(new Rect(16, y + 11, 16, 16), pattern, isDefault ? Active : Paper);
                    if (p.Values.TryGetValue("finish", out string finish)) skin.Swatch(new Rect(17, y + 31, 14, 14), finish, Paper);

                    if (!presetSummaryCache.TryGetValue(p.Id, out string details))
                        presetSummaryCache[p.Id] = details = BuildPresetSummary(p);

                    float textRight = bodyWidth - 148;
                    float nameMaxW = textRight - 46;
                    if (isDefault)
                    {
                        float badgeW = 72;
                        float nameW = Mathf.Min(nameMaxW - badgeW - 6, skin.Measure(p.Name, skin.Bold) + 6);
                        skin.Print(new Rect(46, y + 6, nameW, 22), p.Name, skin.Bold, Active);
                        skin.Badge(new Rect(46 + nameW + 6, y + 8, badgeW, 18), T("ui_default").ToUpperInvariant(), Active, Active, InkDark);
                    }
                    else
                    {
                        skin.Print(new Rect(46, y + 6, nameMaxW, 22), p.Name, skin.Bold, Paper);
                    }
                    Rect infoArea = new Rect(46, y + 4, nameMaxW, 48);
                    if (infoArea.Contains(Event.current.mousePosition))
                        tip = p.Name + " \u2014 " + details;
                    skin.Print(new Rect(46, y + 29, nameMaxW, 20), details, skin.SmallBody, MissingFinish(p) ? Dim : Muted);

                    if (Press(new Rect(bodyWidth - 142, y + 11, 92, 34), T("ui_load"), false, T("ui_loadHint"), null, valid, T("ui_needShield")))
                        ApplyPreset(p);
                    if (Press(new Rect(bodyWidth - 45, y + 11, 36, 34), "\u00b7\u00b7\u00b7", false, T("ui_manage")))
                    {
                        current = p;
                        SetPopup(Popup.Manage);
                        return;
                    }
                }
                y += 62;
            }
        }

        private void DrawManage(ref float y)
        {
            if (Press(new Rect(1, y, 94, 28), "\u2190 " + T("ui_back"))) { SetPopup(Popup.None); return; }
            skin.Print(new Rect(104, y, bodyWidth - 106, 28), current.Name, skin.Header, Paper);
            y += 38;
            if (!presetSummaryCache.TryGetValue(current.Id, out string details))
                presetSummaryCache[current.Id] = details = BuildPresetSummary(current);
            Callout(ref y, T(current.BuiltIn ? "ui_stock" : "ui_personal") + " \u00b7 " + GroupLine(current) + "\n" + details, defaultId == current.Id);
            if (Press(new Rect(1, y, bodyWidth - 2, 32), T(defaultId == current.Id ? "ui_clearDefault" : "ui_setDefault"),
                defaultId == current.Id, T("ui_defaultHint")))
            {
                string old = defaultId;
                defaultId = defaultId == current.Id ? "" : current.Id;
                if (!WriteState()) defaultId = old;
                else
                {
                    RefreshPresetCache();
                    Notify(defaultId.Length > 0 ? "ui_defaultOn" : "ui_defaultOff");
                }
            }
            y += 38;
            if (Press(new Rect(1, y, bodyWidth - 2, 32), T("ui_copy"), false, T("ui_copyHint")))
            {
                GUIUtility.systemCopyBuffer = current.Encode();
                Notify("ui_copied");
            }
            y += 44;
            if (current.BuiltIn) return;
            float step = (bodyWidth - 8) / 3f;
            if (Press(new Rect(1, y, step, 32), T("ui_replace"), false, null, null, selection.Count > 0, T("ui_needShield"))) BeginPreset(Popup.Replace);
            if (Press(new Rect(step + 5, y, step, 32), T("ui_rename"))) BeginPreset(Popup.Rename);
            if (Press(new Rect(2 * step + 9, y, step, 32), T("ui_delete"))) BeginPreset(Popup.Delete);
            y += 40;
        }

        private void DrawPopup(ref float y)
        {
            string title = popup == Popup.Delete ? "ui_confirmDelete" : popup == Popup.Replace ? "ui_confirmReplace" :
                popup == Popup.Rename ? "ui_rename" : popup == Popup.Import ? "ui_import" : "ui_new";
            skin.Print(new Rect(1, y, bodyWidth - 2, 32), T(title), skin.Header, Paper);
            y += 38;
            if (IsNamePopup)
            {
                Rect input = new Rect(1, y, bodyWidth - 2, 34);
                inputRect = new Rect(rect.x + 14 + input.x, rect.y + Top + y, input.width, input.height);
                Frame(input, Black, typing ? Active : Edge);
                Rect field = new Rect(3, y + 2, bodyWidth - 6, 30);
                GUI.SetNextControlName("tileName");
                inputName = GUI.TextField(field, inputName, 48, skin.Input);
                if (focusName && Event.current.type == EventType.Repaint) { GUI.FocusControl("tileName"); focusName = false; }
                y += 40;
                Note(ref y, T("ui_nameHint"));
            }
            else
            {
                Callout(ref y, current.Name, true);
            }
            if (popup == Popup.Save || popup == Popup.Replace)
            {
                Note(ref y, T("ui_groupsHint"));
                int n = ModuleAblativeDecal.VisualOnly ? 3 : 4;
                float step = (bodyWidth - (n - 1) * 4 - 2) / n;
                for (int i = 0; i < n; i++)
                {
                    var group = (TileGroup)(1 << i);
                    if (Press(new Rect(1 + i * (step + 4), y, step, 32), T(Tabs[i]), (groups & group) != 0)) groups ^= group;
                }
                y += 44;
            }
            float half = (bodyWidth - 8) / 2f;
            if (Press(new Rect(1, y, half, 32), T("ui_cancel"))) SetPopup(Popup.None);
            else if (Press(new Rect(half + 7, y, half, 32), T(popup == Popup.Delete ? "ui_delete" : popup == Popup.Replace ? "ui_replace" : "ui_save"), true))
                CommitPreset();
            y += 38;
        }
    }
}
