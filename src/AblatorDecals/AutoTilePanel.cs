using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static AblatorDecals.UiSkin;
using static UnityEngine.TextAnchor;

namespace AblatorDecals
{
    public partial class DecalWindow
    {
        private BellyPlan plan;
        private int direction;
        private bool attaching;
        private string autoCount, autoApplyLabel, autoDefaultLine;
        private int included;
        private Part hoveredTarget;

        private void ClearAutoHover()
        {
            if (hoveredTarget == null) return;
            hoveredTarget.SetHighlightDefault();
            hoveredTarget = null;
        }

        private void ScanBelly(int mode)
        {
            if (attaching) return;
            ClearAutoHover();
            direction = mode;
            var shipParts = EditorLogic.fetch?.ship?.parts;
            plan = shipParts != null && shipParts.Count > 0 ? new BellyPlan(shipParts, mode) : null;
            if (plan != null && plan.Targets.Count > 0)
            {
                var hostParts = new List<Part>(plan.Targets.Count);
                foreach (var t in plan.Targets) hostParts.Add(t.Host);
                string[] labels = DisambiguateParts(hostParts, false);
                for (int i = 0; i < plan.Targets.Count; ++i) plan.Targets[i].Label = labels[i] + (plan.Targets[i].With > 0 ? " (+" + plan.Targets[i].With + ")" : "");
            }
            SetPopup(Popup.Auto);
            CountTargets();
        }

        private void CountTargets()
        {
            included = 0;
            if (plan != null)
                foreach (var t in plan.Targets) if (t.Include) ++included;
            int covered = plan?.Covered ?? 0;
            autoCount = T("ui_newShields") + ": " + included + "   \u00b7   " + T("ui_existing") + ": " + covered;
            autoApplyLabel = included > 0 ? T("ui_tileNow") + " (" + included + ")" : T("ui_tileNow");
            string defName = store?.Items.Find(p => p.Id == defaultId)?.Name ?? T("ui_factory");
            autoDefaultLine = T("ui_autoPreset") + " " + defName;
        }

        private void SetAllTargets(bool on)
        {
            if (plan == null) return;
            foreach (var t in plan.Targets) t.Include = on;
            CountTargets();
        }

        private void DrawAutoAction()
        {
            float y0 = H - Bottom;
            Box(new Rect(0, y0, W, Bottom), Black);
            Box(new Rect(0, y0, W, 1), Edge);
            bool noCraft = EditorLogic.fetch?.ship == null || EditorLogic.fetch.ship.parts.Count == 0;
            bool can = !noCraft && plan != null && plan.Available && included > 0 && !attaching && EditorLogic.SelectedPart == null;
            skin.Print(new Rect(15, y0 + 7, W - 214, 28), autoCount, skin.Bold, Paper);
            string fallbackHint = noCraft ? T("ui_noCraft")
                : plan == null ? T("ui_building") // 1.13: the first part was put down just now, the scan follows in the next Update
                : !plan.Available ? T("ui_lockedPart")
                : EditorLogic.SelectedPart != null ? T("ui_release")
                : plan.Targets.Count == 0 && plan.Covered > 0 ? T("ui_allCoveredHint")
                : included == 0 ? T("ui_pickOneHint")
                : T("ui_applyBelly");
            bool alert = Time.realtimeSinceStartup < noticeUntil;
            Dashes(new Rect(14, y0 + 41, W - 28, 1));
            skin.Print(new Rect(15, y0 + 43, W - 40, 31), alert ? notice : tip ?? fallbackHint, skin.Wrap, alert ? Active : Muted);
            if (Press(new Rect(W - 196, y0 + 6, 182, 30), autoApplyLabel, true, T("ui_applyBelly"), null, can, fallbackHint))
                StartCoroutine(AttachBelly());
            Box(new Rect(W - 17, H - 17, 13, 13), Dim, skin.Grip);
        }

        private void DrawAuto(ref float y)
        {
            if (attaching) { Callout(ref y, T("ui_building"), true); return; }
            if (EditorLogic.fetch?.ship == null || EditorLogic.fetch.ship.parts.Count == 0)
            {
                ClearAutoHover();
                Rect card = new Rect(1, y, bodyWidth - 2, 74);
                Frame(card, Card, Edge);
                Box(new Rect(card.x + 1, card.y + 1, 3, card.height - 2), Active);
                skin.Print(new Rect(16, y + 10, bodyWidth - 32, 24), T("ui_belly"), skin.Header, Paper);
                skin.Print(new Rect(16, y + 36, bodyWidth - 32, 30), T("ui_noCraft"), skin.Wrap, Muted);
                y += 82;
                return;
            }
            if (plan == null) { Callout(ref y, T("ui_building"), true); return; }

            Box(new Rect(2, y + 2, 24, 24), Active, skin.Plane);
            skin.Print(new Rect(34, y, bodyWidth - 36, 28), T("ui_belly"), skin.Header, Paper);
            y += 30;
            Note(ref y, T("ui_bellyIntro"));
            if (!plan.Available) { Callout(ref y, T("ui_lockedPart"), true); return; }
            if (EditorLogic.SelectedPart != null) { Callout(ref y, T("ui_release"), true); return; }

            skin.Print(new Rect(2, y, bodyWidth - 4, 15), T("ui_directionLabel"), skin.Micro, Muted);
            y += 17;
            Rect dirBar = new Rect(1, y, bodyWidth - 2, 30);
            Frame(dirBar, Black, Edge);
            float step = (dirBar.width - 2) / 3f;
            for (int i = 0; i < 3; ++i)
            {
                Rect seg = new Rect(dirBar.x + 1 + step * i, dirBar.y + 1, step - (i < 2 ? 1 : 0), dirBar.height - 2);
                bool act = i == direction;
                bool over = seg.Contains(Event.current.mousePosition);
                if (over) tip = T("ui_directionHint");
                Box(seg, act ? Active : over ? Over : Button);
                if (!act && over) Box(new Rect(seg.x, seg.y, seg.width, 2), Active);
                skin.Print(seg, T(i == 0 ? "ui_auto" : i == 1 ? "ui_floor" : "ui_flip"), act ? skin.Bold : skin.Body, act ? InkDark : Paper, MiddleCenter);
                if (GUI.Button(seg, GUIContent.none, GUIStyle.none)) { ScanBelly(i); return; }
            }
            y += 36;

            // Show which preset new shields will inherit so there are zero surprises.
            Rect info = new Rect(1, y, bodyWidth - 2, 26);
            Frame(info, Card, Button);
            skin.Print(new Rect(10, y, bodyWidth - 110, 26), autoDefaultLine, skin.SmallBody, Muted);
            if (Press(new Rect(bodyWidth - 96, y + 2, 92, 22), T("app_presets"), false, T("ui_presetsTabHint")))
            {
                SetPopup(Popup.None);
                tab = 4;
                return;
            }
            y += 33;

            if (plan.Targets.Count == 0)
            {
                ClearAutoHover();
                Callout(ref y, plan.Covered > 0 ? T("ui_allCovered") : T("ui_noTargets"), plan.Covered > 0);
                if (plan.Covered > 0 && craft.Count > 0)
                {
                    if (Press(new Rect(1, y, bodyWidth - 2, 32), T("ui_goEdit"), true, T("ui_editTabHint")))
                    {
                        SetPopup(Popup.None);
                        tab = section >= 0 ? section : 0;
                        return;
                    }
                    y += 38;
                }
                return;
            }

            // Target list header + quick All / None buttons
            skin.Print(new Rect(2, y + 2, bodyWidth - 134, 22), T("ui_targetsHeader"), skin.Micro, Muted);
            if (Press(new Rect(bodyWidth - 126, y, 60, 22), T("ui_selectAll"), false, null, null, included < plan.Targets.Count))
                SetAllTargets(true);
            if (Press(new Rect(bodyWidth - 62, y, 60, 22), T("ui_selectNone"), false, null, null, included > 0))
                SetAllTargets(false);
            y += 28;

            Part nextHover = null;
            foreach (BellyPlan.Target target in plan.Targets)
            {
                if (y > -32 && y < bodyHeight)
                {
                    var r = new Rect(1, y, bodyWidth - 2, 30);
                    bool over = r.Contains(Event.current.mousePosition);
                    if (over) { nextHover = target.Host; tip = target.Tip; }
                    Frame(r, over ? Over : target.Include ? Card : Panel, over ? Active : target.Include ? Edge : Button);
                    if (target.Include) Box(new Rect(r.x + 1, r.y + 1, 2, r.height - 2), Active);
                    Frame(new Rect(10, y + 6, 18, 18), target.Include ? Active : Black, target.Include ? Active : Edge);
                    if (target.Include) Box(new Rect(12, y + 8, 14, 14), InkDark, skin.Check);
                    skin.Print(new Rect(36, y, bodyWidth - 46, 30), target.Label, target.Include ? skin.Body : skin.SmallBody, target.Include ? Paper : Muted);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                    {
                        target.Include = !target.Include;
                        CountTargets();
                    }
                }
                y += 34;
            }
            if (nextHover != hoveredTarget)
            {
                ClearAutoHover();
                if (nextHover != null)
                {
                    hoveredTarget = nextHover;
                    hoveredTarget.SetHighlightType(Part.HighlightType.AlwaysOn);
                    hoveredTarget.SetHighlightColor(UiSkin.Active);
                    hoveredTarget.SetHighlight(true, false);
                }
            }
        }

        private IEnumerator AttachBelly()
        {
            if (attaching || plan == null || !plan.Available || included == 0 || EditorLogic.SelectedPart != null) yield break;
            ShipConstruct ship = EditorLogic.fetch.ship;
            attaching = true;
            BellyPlan belly = plan;
            ClearAutoHover();
            try
            {
                StartEdit();
                var added = plan.Attach(ship);
                if (added.Count == 0) { Backup(false); yield break; }
                // Wait for stock Part.Start (including B9 and the finish module) before
                // applying the default and saving the whole action as one undo step.
                yield return null;
                if (EditorLogic.fetch == null || EditorLogic.fetch.ship != ship) yield break;
                TilePreset preset = store.Items.Find(p => p.Id == defaultId);
                var done = new HashSet<Part>();
                foreach (Part part in added)
                {
                    if (part == null) continue;
                    bool mirror = part.symMethod == SymmetryMethod.Mirror && part.symmetryCounterparts.Exists(done.Contains);
                    var m = part.FindModuleImplementing<ModuleAblativeDecal>();
                    if (preset != null) m.ApplyOnAttach(preset, mirror, finishes);
                    belly.Fit(part);
                    done.Add(part);
                    GameEvents.onEditorPartEvent.Fire(ConstructionEventType.PartAttached, part);
                }
                Backup(true);
                if (show)
                {
                    tab = 0;
                    Select(added[0].FindModuleImplementing<ModuleAblativeDecal>());
                    Notify("ui_added");
                }
            }
            finally { attaching = startedEdit = false; plan = null; }
        }
    }
}
