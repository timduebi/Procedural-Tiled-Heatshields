using System;
using UnityEngine;
using static AblatorDecals.UiSkin;
using static UnityEngine.TextAnchor;

namespace AblatorDecals
{
    public partial class DecalWindow
    {
        private enum Popup { None, Shields, Scope, Save, Rename, Replace, Delete, Import, Manage, Auto }
        private static readonly string[] Tabs = { "ui_look", "ui_shape", "ui_edge", "ui_protection", "app_presets" };
        private static readonly string[] Summary = { "ui_area", "tileCount", "ui_selected", "ui_total", "ui_cost" };
        private static readonly string[] ScopeTips = { "ui_oneHint", "ui_symmetryHint", "ui_typeHint", "ui_allHint" };
        private static readonly string[] Patterns = { "Hex", "Square" };
        private UiSkin skin;
        private Popup popup;
        private float scroll, bodyWidth, bodyHeight, contentHeight;
        private bool moving, resizing, typing, focusName, clearFocus;
        private Vector2 origin;
        private string tip, typed;
        private TileOption editing;
        private Rect inputRect;
        private float W => rect.width;
        private float H => rect.height;
        private const float Row = 34;
        private bool dense => H < 470;
        private float Top => popup == Popup.Auto || selection.Count == 0 ? 74 : dense ? 116 : 128;
        private float Bottom => popup == Popup.Auto ? 76 : dense ? 74 : 80;
        private int section;
        private readonly string[] sectionTitles = new string[4];
        private readonly string[] modeLabels = new string[3];
        private readonly System.Collections.Generic.Dictionary<string, string> helpText = new System.Collections.Generic.Dictionary<string, string>();
        private readonly System.Collections.Generic.Dictionary<(string, string), string> choiceNames = new System.Collections.Generic.Dictionary<(string, string), string>();
        private string scopeLabel;

        private bool IsPresetPopup => popup == Popup.Save || popup == Popup.Rename || popup == Popup.Replace
            || popup == Popup.Delete || popup == Popup.Import || popup == Popup.Manage;

        private void SetupPanel()
        {
            modeLabels[0] = T("ui_autoTile");
            modeLabels[1] = T("ui_edit");
            modeLabels[2] = T("app_presets");
            for (int i = 0; i < 4; ++i) sectionTitles[i] = T("ui_title" + i);
            foreach (TileOption o in TileOption.All)
            {
                helpText[o.Key] = T("ui_help_" + o.Key);
                if (o.Numeric) continue;
                foreach (string choice in o.Key == "finish" ? finishes : o.Choices)
                    choiceNames[(o.Key, choice)] = ChoiceName(o, choice);
            }
        }

        private void OnGUI()
        {
            if (!show) return;
            Event e = Event.current;
            if (e.type == EventType.Layout) return;
            if (skin == null) skin = new UiSkin();
            scale = Mathf.Clamp(GameSettings.UI_SCALE, .8f, 2f);
            var old = GUI.matrix;
            var oldColor = GUI.color;
            var oldSel = GUI.skin.settings.selectionColor;
            var oldCur = GUI.skin.settings.cursorColor;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.color = Color.white;
            GUI.skin.settings.selectionColor = Selection;
            GUI.skin.settings.cursorColor = Active;
            try
            {
                Position(e);
                if (clearFocus) { GUI.FocusControl(null); clearFocus = false; }
                HandleInput(e);
                Box(new Rect(rect.x - 4, rect.y - 3, W + 8, H + 9), new Color(0, 0, 0, .48f));
                GUI.BeginGroup(rect);
                try
                {
                    tip = null;
                    Box(new Rect(0, 0, W, H), Panel);
                    DrawTop();
                    DrawBody();
                    DrawSummary();
                    Border(new Rect(0, 0, W, H), Edge);
                    Corners(new Rect(0, 0, W, H), 10, Active);
                    if (e.type == EventType.MouseDown && new Rect(0, 0, W, H).Contains(e.mousePosition)) e.Use();
                }
                finally { GUI.EndGroup(); }
                typing = show && (editing != null || GUI.GetNameOfFocusedControl() == "tileName" && IsNamePopup);
                if (show) UpdateLock();
            }
            finally
            {
                GUI.skin.settings.selectionColor = oldSel;
                GUI.skin.settings.cursorColor = oldCur;
                GUI.matrix = old;
                GUI.color = oldColor;
            }
        }

        private void Position(Event e)
        {
            Vector2 mouse = e.mousePosition;
            if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(mouse))
            {
                if (mouse.x > rect.xMax - 22 && mouse.y > rect.yMax - 22)
                {
                    resizing = true;
                    origin = new Vector2(rect.xMax, rect.yMax) - mouse;
                    e.Use();
                }
                else if (mouse.y < rect.y + 38 && mouse.x < rect.xMax - 40)
                {
                    moving = true;
                    origin = rect.position - mouse;
                    e.Use();
                }
            }
            if (e.type == EventType.MouseDrag && (moving || resizing))
            {
                if (moving) rect.position = mouse + origin;
                else
                {
                    rect.size = mouse + origin - rect.position;
                    prefW = Mathf.Clamp(rect.width, 480, 760);
                    prefH = Mathf.Clamp(rect.height, 350, 840);
                }
                e.Use();
            }
            if (e.type == EventType.MouseUp) { moving = resizing = false; FinishDrag(); }
            float w = Screen.width / scale, h = Screen.height / scale;
            float targetW = resizing ? rect.width : prefW;
            float targetH = resizing ? rect.height : prefH;
            rect.width = Mathf.Clamp(targetW, 480, Mathf.Min(760, w - 4));
            rect.height = Mathf.Clamp(targetH, 350, Mathf.Min(840, h - 4));
            rect.x = Mathf.Clamp(rect.x, 2, Mathf.Max(2, w - W - 2));
            rect.y = Mathf.Clamp(rect.y, 2, Mathf.Max(2, h - H - 2));
        }

        private void CommitNumber()
        {
            if (TileOption.TryNumber(typed, out float v)) Backup(Change(editing.Key, editing.Snap(v)));
            else Notify("ui_invalid");
            editing = null;
        }

        private void HandleInput(Event e)
        {
            bool key = e.type == EventType.KeyDown;
            bool escape = key && e.keyCode == KeyCode.Escape;
            bool enter = key && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (editing != null && (escape || enter || e.rawType == EventType.MouseDown && !inputRect.Contains(e.mousePosition)))
            {
                if (!escape) CommitNumber();
                editing = null;
                GUI.FocusControl(null);
                if (key) e.Use();
            }
            else if (enter && IsNamePopup && typing)
            {
                CommitPreset();
                e.Use();
            }
            else if (escape && popup != Popup.None) { SetPopup(Popup.None); e.Use(); }
            else if (typing && e.rawType == EventType.MouseDown && !inputRect.Contains(e.mousePosition)) GUI.FocusControl(null);
        }

        private void SetPopup(Popup next)
        {
            if (popup == Popup.Shields) SetHighlight(highlight);
            if (popup == Popup.Auto && next != Popup.Auto) ClearAutoHover();
            popup = next;
            scroll = 0;
            editing = null;
            typing = false;
            focusName = IsNamePopup;
            clearFocus = true;
        }

        private bool Press(Rect r, string text, bool active = false, string help = null, string icon = null, bool available = true, string disabledHelp = null)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) tip = !available && disabledHelp != null ? disabledHelp : help;
            if (active && available) Box(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), Glow);
            Color fill = !available ? Card : active ? Active : hover ? Over : Button;
            Color border = !available ? Button : active ? Active : hover ? ActiveDim : Edge;
            Frame(r, fill, border);
            if (available && !active && hover) Box(new Rect(r.x + 1, r.y + 1, 2, r.height - 2), Active);
            Color ink = !available ? Dim : active ? InkDark : Paper;
            Rect label = new Rect(r.x + 5, r.y, r.width - 10, r.height);
            if (icon != null)
            {
                skin.Swatch(new Rect(r.x + (text.Length == 0 ? (r.width - 14) / 2 : 8), r.center.y - 7, 14, 14), icon, ink);
                label.xMin += 19;
            }
            skin.Print(label, text, active ? skin.Bold : skin.Body, ink, MiddleCenter);
            return available && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private void DrawTop()
        {
            // KSP 2 style telemetry header bar.
            Box(new Rect(0, 0, W, 38), Black);
            Box(new Rect(0, 37, W, 1), Edge);
            Box(new Rect(12, 11, 14, 14), Active, skin.Hex);
            Box(new Rect(23, 6, 13, 13), Paper, skin.Hex);
            Box(new Rect(23, 19, 13, 13), Muted, skin.Hex);
            float titleW = Mathf.Min(W - 230, skin.Measure(title, skin.Title) + 4);
            skin.Print(new Rect(44, 0, titleW, 38), title, skin.Title, Paper);
            float statusW = Mathf.Min(185, skin.Measure(state, skin.Small) + 22);
            float dashStart = 44 + titleW + 8;
            float dashEnd = W - 40 - statusW - 8;
            Dashes(new Rect(dashStart, 19, dashEnd - dashStart, 1));

            Rect statusRect = new Rect(W - 40 - statusW, 0, statusW, 38);
            if (statusRect.Contains(Event.current.mousePosition)) tip = stateTip;
            Box(new Rect(statusRect.x + 4, 16, 6, 6), selection.Count > 0 ? Active : Dim);
            skin.Print(new Rect(statusRect.x + 14, 0, statusW - 18, 38), state, skin.Small, selection.Count > 0 ? Active : Muted, MiddleRight);

            var close = new Rect(W - 36, 4, 30, 30);
            bool hot = close.Contains(Event.current.mousePosition);
            if (hot) { Frame(close, Button, ActiveDim); tip = T("ui_close"); }
            Box(new Rect(close.x + 7, close.y + 7, 16, 16), hot ? Active : Muted, skin.Cross);
            if (GUI.Button(close, GUIContent.none, GUIStyle.none)) Hide();

            // Primary task tabs: Auto-tile | Edit | Presets
            Box(new Rect(0, 38, W, 36), Card);
            Box(new Rect(0, 73, W, 1), Edge);
            float step = (W - 24) / 3f;
            int mode = popup == Popup.Auto ? 0 : (tab == 4 || IsPresetPopup) ? 2 : 1;
            for (int i = 0; i < 3; ++i)
            {
                Rect r = new Rect(12 + step * i, 38, step - 2, 35);
                bool current = mode == i;
                bool over = r.Contains(Event.current.mousePosition);
                if (current)
                {
                    Box(r, Panel);
                    Box(new Rect(r.x, 71, r.width, 2), Active);
                }
                else if (over) Box(r, Button);
                Color ink = current ? Active : over ? Paper : Muted;
                skin.Print(r, modeLabels[i], current ? skin.Bold : skin.Body, ink, MiddleCenter);
                if (over) tip = i == 0 ? T("ui_autoHint") : i == 1 ? T("ui_editTabHint") : T("ui_presetsTabHint");
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !attaching)
                {
                    if (i == 0) ScanBelly(0);
                    else { SetPopup(Popup.None); tab = i == 2 ? 4 : section; }
                }
            }
            if (popup == Popup.Auto || selection.Count == 0) return;

            // Context bar: answers "which shield?" and "which shields change?" at a glance.
            float barH = Top - 74;
            Box(new Rect(0, 74, W, barH), Card);
            Box(new Rect(0, Top - 1, W, 1), Edge);
            float ctrlY = dense ? 79 : 92;
            float scopeW = Mathf.Clamp(W * 0.34f, 158, 200);
            float eyeW = 36;
            float pickerW = W - 24 - scopeW - eyeW - 12;

            if (!dense)
            {
                skin.Print(new Rect(14, 77, pickerW, 14), T("ui_labelShield"), skin.Micro, Muted);
                skin.Print(new Rect(12 + pickerW + 8, 77, scopeW, 14), T("ui_labelScope"), skin.Micro, Muted);
                skin.Print(new Rect(W - 12 - eyeW, 77, eyeW, 14), T("ui_labelMark"), skin.Micro, Muted, MiddleCenter);
            }

            Rect picker = new Rect(12, ctrlY, pickerW, 31);
            bool pickerOpen = popup == Popup.Shields;
            bool customMulti = scope == 4 && selection.Count > 1;
            if (Press(picker, "", pickerOpen, customMulti ? customPickerTip : T("ui_pickerHint")))
                SetPopup(pickerOpen ? Popup.None : Popup.Shields);
            Color primary = pickerOpen ? InkDark : customMulti ? Active : Paper;
            if (!customMulti && focus >= 0 && focus < craft.Count && craft[focus] != null)
                skin.Swatch(new Rect(picker.x + 8, picker.center.y - 6, 12, 12), craft[focus].pattern, primary);
            else if (customMulti)
                Box(new Rect(picker.x + 8, picker.center.y - 6, 12, 12), primary, skin.Check);
            skin.Print(new Rect(picker.x + 26, picker.y, picker.width - 48, 31), customMulti ? customPickerLabel : hosts[focus], skin.Bold, primary);
            Box(new Rect(picker.xMax - 20, picker.center.y - 6, 12, 12), primary, skin.Down);

            Rect targets = new Rect(12 + pickerW + 6, ctrlY, scopeW, 31);
            bool scopeOpen = popup == Popup.Scope;
            bool multiScope = scope > 0;
            bool scopeHover = targets.Contains(Event.current.mousePosition);
            if (scopeHover) tip = scope == 4 ? T("ui_customHint") : T(ScopeTips[scope]);
            Frame(targets, scopeOpen ? Active : scopeHover ? Over : multiScope ? Card : Button,
                scopeOpen || multiScope ? Active : scopeHover ? ActiveDim : Edge);
            if (multiScope && !scopeOpen) Box(new Rect(targets.x + 1, targets.y + 1, targets.width - 2, targets.height - 2), Tint);
            Color inkScope = scopeOpen ? InkDark : multiScope ? Active : Paper;
            skin.Print(new Rect(targets.x + 8, targets.y, targets.width - 28, 31), scopeLabel, multiScope || scopeOpen ? skin.Bold : skin.Body, inkScope, MiddleCenter);
            Box(new Rect(targets.xMax - 19, targets.center.y - 6, 12, 12), inkScope, skin.Down);
            if (GUI.Button(targets, GUIContent.none, GUIStyle.none))
                SetPopup(scopeOpen ? Popup.None : Popup.Scope);

            Rect eye = new Rect(W - 12 - eyeW, ctrlY, eyeW, 31);
            bool eyeHover = eye.Contains(Event.current.mousePosition);
            if (eyeHover) tip = T("ui_highlightHint");
            Frame(eye, highlight ? Card : eyeHover ? Over : Button, highlight ? Active : eyeHover ? ActiveDim : Edge);
            if (highlight) Box(new Rect(eye.x + 1, eye.y + 1, eye.width - 2, eye.height - 2), Tint);
            Box(new Rect(eye.center.x - 10, eye.center.y - 10, 20, 20), highlight ? Active : Muted, skin.Eye);
            if (GUI.Button(eye, GUIContent.none, GUIStyle.none)) SetHighlight(highlight = !highlight);
        }

        private void DrawScope(ref float y)
        {
            if (Press(new Rect(1, y, 86, 28), "\u2190 " + T("ui_back"))) { SetPopup(Popup.None); return; }
            skin.Print(new Rect(96, y, bodyWidth - 98, 28), T("ui_scope"), skin.Header, Paper);
            y += 38;
            for (int i = 0; i < 4; ++i)
            {
                bool active = scope == i;
                bool redundant = (i == 1 || i == 2) && scopeCounts[i] <= 1 && !active;
                var r = new Rect(1, y, bodyWidth - 2, 56);
                bool hover = r.Contains(Event.current.mousePosition);
                if (redundant && hover) tip = T(i == 1 ? "ui_noSymmetry" : "ui_noSameType");
                else if (hover) tip = T(ScopeTips[i]);
                Frame(r, active ? Card : hover && !redundant ? Over : Button, active ? Active : hover && !redundant ? ActiveDim : Edge);
                if (active)
                {
                    Box(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Tint);
                    Box(new Rect(r.x + 1, r.y + 1, 3, r.height - 2), Active);
                }
                else if (hover && !redundant) Box(new Rect(r.x + 1, r.y + 1, 2, r.height - 2), Active);
                string sub = redundant ? T(i == 1 ? "ui_noSymmetry" : "ui_noSameType") : T(ScopeTips[i]);
                skin.Print(new Rect(14, y + 6, bodyWidth - 118, 22), scopes[i], skin.Bold, redundant ? Dim : active ? Active : Paper);
                skin.Print(new Rect(14, y + 28, bodyWidth - 118, 22), sub, skin.SmallBody, redundant ? Dim : Muted);
                Rect badge = new Rect(bodyWidth - 98, y + 16, 86, 24);
                skin.Badge(badge, scopeBadges[i], active ? Active : Black, active ? Active : Edge, active ? InkDark : redundant ? Dim : Paper);
                if (!redundant && GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    SelectScope(i);
                    SetPopup(Popup.None);
                    break;
                }
                y += 62;
            }
            // 5th option: arbitrary multi-selection via shield list checkboxes
            if (craft.Count > 1)
            {
                bool active = scope == 4;
                var r = new Rect(1, y, bodyWidth - 2, 56);
                bool hover = r.Contains(Event.current.mousePosition);
                if (hover) tip = T("ui_customHint");
                Frame(r, active ? Card : hover ? Over : Button, active ? Active : hover ? ActiveDim : Edge);
                if (active)
                {
                    Box(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Tint);
                    Box(new Rect(r.x + 1, r.y + 1, 3, r.height - 2), Active);
                }
                else if (hover) Box(new Rect(r.x + 1, r.y + 1, 2, r.height - 2), Active);
                skin.Print(new Rect(14, y + 6, bodyWidth - 118, 22), T("ui_customPick"), skin.Bold, active ? Active : Paper);
                skin.Print(new Rect(14, y + 28, bodyWidth - 118, 22), T("ui_customHint"), skin.SmallBody, Muted);
                Rect badge = new Rect(bodyWidth - 98, y + 16, 86, 24);
                string badgeText = active
                    ? selection.Count + " " + (selection.Count == 1 ? T("ui_shieldUnit") : T("ui_shieldsUnit"))
                    : T("ui_openList");
                skin.Badge(badge, badgeText, active ? Active : Black, active ? Active : Edge, active ? InkDark : Paper);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) SetPopup(Popup.Shields);
                y += 62;
            }
        }

        private void DrawBody()
        {
            Rect viewport = new Rect(14, Top, W - 28, H - Top - Bottom);
            bodyHeight = viewport.height;
            bodyWidth = viewport.width - 12;
            Event e = Event.current;
            float range = Mathf.Max(0, contentHeight - bodyHeight);
            if (viewport.Contains(e.mousePosition) && e.type == EventType.ScrollWheel)
            {
                if (editing != null) { CommitNumber(); GUI.FocusControl(null); }
                scroll += e.delta.y * 18;
                e.Use();
            }
            if (range > 2)
            {
                Rect rail = new Rect(W - 18, Top + 6, 7, bodyHeight - 12);
                float thumb = Mathf.Max(26, rail.height * bodyHeight / contentHeight);
                if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && rail.Contains(e.mousePosition))
                {
                    scroll = range * (e.mousePosition.y - rail.y - thumb / 2) / (rail.height - thumb);
                    e.Use();
                }
                Box(rail, Black);
                Box(new Rect(rail.x + 1, rail.y + Mathf.Clamp01(scroll / range) * (rail.height - thumb), 5, thumb), Edge);
            }
            scroll = Mathf.Clamp(scroll, 0, range);
            GUI.BeginGroup(viewport);
            try
            {
                float y = 8 - scroll;
                if (popup == Popup.Auto) DrawAuto(ref y);
                else if (popup == Popup.Shields) DrawShields(ref y);
                else if (popup == Popup.Scope) DrawScope(ref y);
                else if (popup == Popup.Manage) DrawManage(ref y);
                else if (popup != Popup.None) DrawPopup(ref y);
                else if (tab == 4) DrawPresets(ref y);
                else if (selection.Count == 0) DrawEmptyEdit(ref y);
                else DrawSections(ref y);
                contentHeight = y + scroll + 8;
            }
            finally { GUI.EndGroup(); }
        }

        private void DrawEmptyEdit(ref float y)
        {
            Rect card = new Rect(1, y, bodyWidth - 2, 126);
            Frame(card, Card, Edge);
            Box(new Rect(card.x + 1, card.y + 1, 3, card.height - 2), Active);
            skin.Print(new Rect(16, y + 12, bodyWidth - 32, 24), T("ui_noShieldsTitle"), skin.Header, Paper);
            skin.Print(new Rect(16, y + 38, bodyWidth - 32, 40), T("ui_attach"), skin.Wrap, Muted);
            if (Press(new Rect(16, y + 82, bodyWidth - 34, 32), T("ui_goAuto"), true, T("ui_autoHint"))) ScanBelly(0);
            y += 136;
        }

        private void DrawShields(ref float y)
        {
            bool multi = selection.Count > 1;
            string backLbl = multi ? T("ui_done") + " (" + selection.Count + ")" : "\u2190 " + T("ui_back");
            if (Press(new Rect(1, y, multi ? 112 : 86, 28), backLbl, multi)) { SetPopup(Popup.None); return; }
            float titleX = multi ? 120 : 96;
            skin.Print(new Rect(titleX, y, bodyWidth - titleX - 122, 28), T("ui_pickShield"), skin.Header, Paper);
            if (craft.Count > 1)
            {
                if (Press(new Rect(bodyWidth - 118, y + 3, 56, 22), T("ui_selectAll"), false, T("ui_allHint"), null, selection.Count < craft.Count))
                    SelectScope(3);
                if (Press(new Rect(bodyWidth - 58, y + 3, 56, 22), T("ui_onlyOne"), false, T("ui_oneHint"), null, selection.Count > 1))
                    SelectScope(0);
            }
            y += 32;
            skin.Print(new Rect(2, y, bodyWidth - 4, 18), T("ui_multiSelectHint"), skin.SmallBody, Muted);
            y += 22;
            ModuleAblativeDecal nextHover = null;
            for (int i = 0; i < craft.Count; ++i, y += 35)
            {
                if (y < -34 || y > bodyHeight) continue;
                var m = craft[i];
                if (m == null) continue;
                Rect r = new Rect(1, y, bodyWidth - 2, 31);
                Rect chk = new Rect(r.x, r.y, 32, r.height);
                bool chosen = selection.Contains(m);
                bool over = r.Contains(Event.current.mousePosition);
                if (over) { nextHover = m; tip = hosts[i]; }
                Frame(r, chosen ? Card : over ? Over : Button, chosen ? Active : over ? ActiveDim : Edge);
                if (chosen)
                {
                    Box(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Tint);
                    Box(new Rect(r.x + 1, r.y + 1, 3, r.height - 2), Active);
                }
                else if (over) Box(new Rect(r.x + 1, r.y + 1, 2, r.height - 2), Active);
                Frame(new Rect(10, y + 7, 17, 17), chosen ? Active : Black, chosen ? Active : Edge);
                if (chosen) Box(new Rect(12, y + 9, 13, 13), InkDark, skin.Check);
                skin.Swatch(new Rect(34, y + 9, 13, 13), m.pattern, chosen ? Active : Paper);
                skin.Print(new Rect(54, y, bodyWidth - 122, 31), hosts[i], chosen ? skin.Bold : skin.Body, chosen ? Active : Paper);
                skin.Print(new Rect(bodyWidth - 66, y, 56, 31), m.coveredArea.ToString("0.0") + " m\u00b2", skin.Small, Muted, MiddleRight);
                if (GUI.Button(chk, GUIContent.none, GUIStyle.none))
                {
                    ToggleCustom(m);
                    return;
                }
                if (GUI.Button(new Rect(chk.xMax, r.y, r.width - chk.width, r.height), GUIContent.none, GUIStyle.none))
                {
                    if (Event.current.control || Event.current.command) ToggleCustom(m);
                    else Select(m);
                    return;
                }
            }
            if (nextHover != hovered)
            {
                if (nextHover != null)
                {
                    foreach (var m in selection) if (m != null) m.HighlightSelection = false;
                    if (hovered != null) hovered.HighlightSelection = false;
                    hovered = nextHover;
                    hovered.HighlightSelection = true;
                }
                else SetHighlight(highlight);
            }
        }

        private void Callout(ref float y, string line, bool accent = false)
        {
            if (string.IsNullOrEmpty(line)) return;
            float textW = bodyWidth - 22;
            float h = Mathf.Max(24, skin.WrapHeight(line, skin.Wrap, textW) + 8);
            Rect r = new Rect(1, y, bodyWidth - 2, h);
            Frame(r, Card, accent ? ActiveDim : Button);
            Box(new Rect(r.x + 1, r.y + 1, 2, r.height - 2), accent ? Active : Edge);
            skin.Print(new Rect(r.x + 10, r.y + 3, textW, h - 6), line, skin.Wrap, accent ? Paper : Muted);
            y += h + 5;
        }

        private void Note(ref float y, string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            float h = Mathf.Max(24, skin.WrapHeight(line, skin.Wrap, bodyWidth - 6) + 6);
            skin.Print(new Rect(2, y, bodyWidth - 6, h), line, skin.Wrap, Muted);
            y += h + 4;
        }

        private void DrawSections(ref float y)
        {
            for (int i = 0; i < 4; i++)
            {
                if (i == 3 && ModuleAblativeDecal.VisualOnly) continue;
                bool open = i == tab;
                Rect head = new Rect(0, y, bodyWidth, 32);
                bool overHead = head.Contains(Event.current.mousePosition);
                Frame(head, open ? Card : overHead ? Button : Panel, open ? Edge : Button);
                if (open) Box(new Rect(head.x + 1, head.y + 1, 3, head.height - 2), Active);
                Box(new Rect(10, y + 10, 12, 12), open ? Active : Muted, open ? skin.Down : skin.Right);
                skin.Print(new Rect(28, y, 168, 32), sectionTitles[i], skin.Bold, open ? Active : Paper);
                if (open)
                {
                    var reset = new Rect(bodyWidth - 114, y + 4, 108, 24);
                    bool overReset = reset.Contains(Event.current.mousePosition);
                    if (overReset) tip = T("ui_resetGroupHint");
                    Frame(reset, overReset ? Over : Button, overReset ? ActiveDim : Edge);
                    skin.Print(reset, T("ui_resetGroup"), skin.Small, overReset ? Paper : Muted, MiddleCenter);
                    if (GUI.Button(reset, GUIContent.none, GUIStyle.none)) { ResetGroup((TileGroup)(1 << i)); return; }
                    head.width -= 120;
                }
                else
                {
                    skin.Print(new Rect(200, y, bodyWidth - 210, 32), sectionSummaries[i], skin.SmallBody, Muted, MiddleRight);
                }
                if (GUI.Button(head, GUIContent.none, GUIStyle.none))
                {
                    section = tab = open ? -1 : i;
                    scroll = dense && !open ? i * 36 : 0;
                    return;
                }
                y += 36;
                if (!open) continue;

                if (i == 0 && fixedCover && !editable.Contains("tileSize")) Callout(ref y, T("ui_lockedCoverLook"), true);
                if (i == 1 && anyCoverActive && !editable.Contains("hullForm")) Callout(ref y, T("ui_lockedCoverShape"), true);
                if (i == 2 && anyCoverActive && !anyStyle && !editable.Contains("rccMode")) Callout(ref y, T("ui_coverHint"), true);
                if (i == 3 && fixedCover && !editable.Contains("thickness")) Callout(ref y, T("ui_lockedCoverProtect"), true);

                foreach (TileOption o in TileOption.All)
                {
                    if ((int)o.Group != (1 << i) || o.Key == "cockpitShape" && !anyCockpit || o.Key == "cockpitEdgeStyle" && !anyStyle) continue;
                    if (y > -Row && y < bodyHeight) DrawSetting(o, y);
                    y += Row;
                    if (o.Key == "hullForm" && editable.Contains("hullForm") && !string.IsNullOrEmpty(resolution[0])) Callout(ref y, resolution[0], false);
                    if (o.Key == "rccMode" && editable.Contains("rccMode") && !string.IsNullOrEmpty(resolution[1])) Callout(ref y, resolution[1], false);
                }
                if (i == 0)
                {
                    bool canShuffle = editable.Contains("shuffle");
                    skin.Print(new Rect(2, y, 138, 30), T("ui_variation"), skin.Body, canShuffle ? Paper : Dim);
                    if (Press(new Rect(144, y + 1, bodyWidth - 174, 28), T("shuffle"), false, T("ui_shuffleHint"), null, canShuffle, T("ui_locked")))
                        Backup(Change("shuffle", null));
                    y += 34;
                }
                if (i == 2 && !anyStyle) Note(ref y, T("ui_edgeHelp"));
                if (i == 3) Note(ref y, T("ui_protectHelp"));
                y += 6;
            }
        }

        private void DrawSetting(TileOption o, float y)
        {
            bool can = editable.Contains(o.Key);
            values.TryGetValue(o.Key, out string value);
            bool mixed = can && value == null;
            string help = helpText[o.Key];
            if (new Rect(0, y, bodyWidth, 33).Contains(Event.current.mousePosition)) tip = can ? help : T("ui_locked");
            skin.Print(new Rect(2, y, 138, 32), T(o.Key), skin.Body, can ? Paper : Dim);
            Rect r = new Rect(144, y + 2, bodyWidth - 174, 28);
            if (o.Numeric) DrawSlider(o, r, can, value);
            else
            {
                string[] options = o.Key == "finish" ? finishes : o.Key == "pattern" ? Patterns : o.Choices;
                bool legacy = can && !mixed && Array.IndexOf(options, value) < 0;
                if (mixed || legacy)
                {
                    skin.Badge(new Rect(r.x, r.y + 3, 66, 22), mixed ? T("ui_mixed") : ChoiceName(o, value), Card, Active, Active);
                    r.xMin += 70;
                }
                Frame(r, Black, can ? Edge : Button);
                float innerW = r.width - 2;
                float step = innerW / options.Length;
                for (int i = 0; i < options.Length; ++i)
                {
                    string v = options[i];
                    string icon = o.Key == "pattern" || o.Key == "finish" ? v : null;
                    string label = choiceNames[(o.Key, v)];
                    Rect seg = new Rect(r.x + 1 + i * step, r.y + 1, step - (i + 1 < options.Length ? 1 : 0), r.height - 2);
                    bool act = can && value == v;
                    bool over = seg.Contains(Event.current.mousePosition);
                    if (over) tip = can ? help : T("ui_locked");
                    Box(seg, !can ? Card : act ? Active : over ? Over : Button);
                    if (can && !act && over) Box(new Rect(seg.x, seg.y, seg.width, 2), Active);
                    Color ink = !can ? Dim : act ? InkDark : Paper;
                    Rect lbl = new Rect(seg.x + 4, seg.y, seg.width - 8, seg.height);
                    if (icon != null)
                    {
                        bool iconOnly = seg.width < 68;
                        skin.Swatch(new Rect(seg.x + (iconOnly ? (seg.width - 13) / 2 : 6), seg.center.y - 6.5f, 13, 13), icon, ink);
                        if (!iconOnly) lbl.xMin += 18;
                        else label = "";
                    }
                    skin.Print(lbl, label, act ? skin.Bold : skin.Body, ink, MiddleCenter);
                    if (can && GUI.Button(seg, GUIContent.none, GUIStyle.none)) Backup(Change(o.Key, v));
                }
            }
            Rect reset = new Rect(bodyWidth - 26, y + 2, 26, 28);
            bool overReset = reset.Contains(Event.current.mousePosition);
            if (overReset) tip = can ? T("ui_reset") : T("ui_locked");
            Box(new Rect(reset.x + 4, y + 7, 18, 18), can && overReset ? Active : can ? Muted : Edge, skin.Reset);
            if (can && GUI.Button(reset, GUIContent.none, GUIStyle.none)) ResetGroup(o.Group, o.Key);
        }

        private string ChoiceName(TileOption option, string value)
        {
            if (option.Key == "finish" && value == "Ceramic") return T("ui_ceramic");
            if (option.Key == "tileShedding") return T(value == "True" ? "ui_on" : "ui_off");
            string suffix = value == "True" ? "on" : value == "False" ? "off" : value.ToLowerInvariant();
            string result = T(option.Key + "_" + suffix);
            return result.StartsWith("#", StringComparison.Ordinal) ? value : result;
        }

        private void DrawSlider(TileOption o, Rect r, bool can, string value)
        {
            Event e = Event.current;
            var number = new Rect(r.xMax - 92, r.y, 92, r.height);
            r.width -= 100;
            if (can && e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                dragging = o;
                nextPreview = Time.realtimeSinceStartup + .12f;
            }
            if (dragging == o && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown))
            {
                bool fine = e.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                pending = o.Snap(Mathf.Lerp(o.Min, o.Max, (e.mousePosition.x - r.x - 4) / (r.width - 8)), !fine);
                e.Use();
            }
            if (dragging == o) value = pending;
            float v = value == null ? 0 : TileOption.Read(value) * o.Scale;
            float offset = Mathf.InverseLerp(o.Min, o.Max, v) * (r.width - 8);
            Frame(new Rect(r.x, r.y + 9, r.width, 10), Black, can ? Edge : Button);
            Box(new Rect(r.x + 1, r.y + 10, r.width - 2, 8), can ? Button : Card);
            bool bipolar = o.Min < 0f && o.Max > 0f;
            float zero = bipolar ? Mathf.InverseLerp(o.Min, o.Max, 0f) * (r.width - 8) + 4f : 0f;
            if (value != null && can)
            {
                if (bipolar)
                {
                    float pos = offset + 4f;
                    if (Mathf.Abs(pos - zero) > 1f)
                        Box(new Rect(r.x + Mathf.Min(zero, pos), r.y + 10, Mathf.Abs(pos - zero), 8), Active);
                }
                else if (offset > 0.5f)
                    Box(new Rect(r.x + 1, r.y + 10, offset + 3, 8), Active);
            }
            if (can)
            {
                float firstTick = (float)Math.Floor(o.Min / o.CoarseStep) * o.CoarseStep + o.CoarseStep;
                for (float tick = firstTick; tick < o.Max - o.CoarseStep * 0.25f; tick += o.CoarseStep)
                {
                    float tx = Mathf.InverseLerp(o.Min, o.Max, tick) * (r.width - 8) + 3f;
                    if (tx > 2f && tx < r.width - 4f) Box(new Rect(r.x + tx, r.y + 10, 2, 8), Black);
                }
                if (bipolar) Box(new Rect(r.x + zero - 0.5f, r.y + 7, 1, 14), Edge);
            }
            if (value != null && can)
            {
                Frame(new Rect(r.x + offset - 1, r.y + 4, 10, 20), Paper, Black);
                Box(new Rect(r.x + offset + 3, r.y + 9, 2, 10), InkDark);
            }
            bool overNum = number.Contains(e.mousePosition);
            Frame(number, Black, editing == o ? Active : can && overNum ? ActiveDim : can ? Edge : Button);
            if (can && e.type == EventType.MouseDown && overNum)
            {
                editing = o;
                typed = value == null ? "" : TileOption.Number(v);
            }
            if (editing == o)
            {
                inputRect = new Rect(rect.x + 14 + number.x, rect.y + Top + number.y, number.width, number.height);
                GUI.SetNextControlName("tileValue");
                typed = GUI.TextField(new Rect(number.x + 1, number.y, 60, number.height), typed, 12, skin.Input);
                GUI.FocusControl("tileValue");
            }
            else if (value == null)
                skin.Print(number, can ? T("ui_mixed") : T("ui_fixed"), skin.Small, can ? Active : Dim, MiddleCenter);
            else
                skin.Print(new Rect(number.x + 4, number.y, 52, number.height), dragging == o ? TileOption.Number(v) : numbers[o.Key], skin.Bold, Paper, MiddleRight);
            if (editing == o || value != null)
                skin.Print(new Rect(number.xMax - 33, number.y, 29, number.height), o.Unit, skin.SmallBody, Muted, MiddleLeft);
        }

        private void DrawSummary()
        {
            if (popup == Popup.Auto)
            {
                DrawAutoAction();
                return;
            }
            float y0 = H - Bottom;
            Box(new Rect(0, y0, W, Bottom), Black);
            Box(new Rect(0, y0, W, 1), Edge);
            bool visual = ModuleAblativeDecal.VisualOnly;
            float step = (W - 28) / (visual ? 3 : 5);
            float lblY = y0 + (dense ? 3 : 5);
            float valY = y0 + (dense ? 18 : 21);
            for (int i = 0; i < (visual ? 2 : 5); ++i)
            {
                float x = 15 + i * step;
                skin.Print(new Rect(x, lblY, step - 6, 16), T(Summary[i]), skin.Micro, Muted);
                skin.Print(new Rect(x, valY, step - 6, 20), totals[i], skin.Bold, Paper);
            }
            if (visual)
                skin.Badge(new Rect(W - step - 8, y0 + 10, step - 6, 24), T("ui_visual").ToUpperInvariant(), Card, Active, Active);
            bool alert = Time.realtimeSinceStartup < noticeUntil;
            float dashY = y0 + (dense ? 41 : 45);
            Dashes(new Rect(14, dashY, W - 28, 1));
            skin.Print(new Rect(15, dashY + 2, W - 40, Bottom - (dashY - y0) - 3), alert ? notice : tip ?? hint, skin.Wrap,
                alert || (tip == null && (blocked || (fixedCover && !editable.Contains("tileSize")))) ? Active : Muted);
            Box(new Rect(W - 17, H - 17, 13, 13), Dim, skin.Grip);
        }
    }
}
