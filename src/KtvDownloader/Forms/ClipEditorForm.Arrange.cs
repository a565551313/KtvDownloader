using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using KtvDownloader.Infrastructure.Config;
using KtvDownloader.Models;
using KtvDownloader.Services;

namespace KtvDownloader.Forms
{
    /// <summary>
    /// 剪辑窗口：多选、对齐 / 分布、撤销 / 重做、多选批量改属性。
    /// <para>
    /// <b>撤销的做法：</b>每次修改前把整套配置序列化成文本（<see cref="OverlayStore.Serialize"/>，
    /// 和存盘格式一样）压栈，撤销就是反序列化回来。配置最多 20 个元素，一条快照几 KB，
    /// 比给每种操作各写一个"反操作"可靠得多 —— 不会出现某个操作忘了写撤销的情况。
    /// 换视频（载入另一套配置）时清空历史：撤销不能跨视频。
    /// </para>
    /// <para>
    /// 连续改同一个数值框（比如按住上下箭头调边距）会触发很多次修改，
    /// 0.8 秒内同一个控件的连续修改只记一条快照，撤销一次就回到改之前。
    /// </para>
    /// </summary>
    public sealed partial class ClipEditorForm
    {
        private const int MaxUndo = 100;

        private readonly List<string> _undoStack = new List<string>();
        private readonly List<string> _redoStack = new List<string>();
        private bool _restoringHistory;
        private object _lastUndoSource;
        private DateTime _lastUndoTime;

        private void InitializeArrangeTools()
        {
            _cboAlignTarget.Items.Clear();
            _cboAlignTarget.Items.AddRange(new object[] { "选中元素", "画面" });
            _cboAlignTarget.SelectedIndex = 0;

            _surface.DragStarting += (s, e) => PushUndo(null);
            KeyPreview = true;

            var menu = new ContextMenuStrip();
            menu.Items.Add("左对齐", null, (s, e) => Arrange(AlignMode.Left));
            menu.Items.Add("右对齐", null, (s, e) => Arrange(AlignMode.Right));
            menu.Items.Add("顶对齐", null, (s, e) => Arrange(AlignMode.Top));
            menu.Items.Add("底对齐", null, (s, e) => Arrange(AlignMode.Bottom));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("水平平均分布", null, (s, e) => Arrange(AlignMode.DistributeHorizontal));
            menu.Items.Add("垂直平均分布", null, (s, e) => Arrange(AlignMode.DistributeVertical));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("全选\tCtrl+A", null, (s, e) => SelectAllElements());
            menu.Items.Add("删除选中\tDel", null, (s, e) => OnDeleteElement(this, EventArgs.Empty));
            menu.Opening += (s, e) =>
            {
                var count = _surface.SelectedElements.Count;
                for (var i = 0; i < 4; i++) menu.Items[i].Enabled = CanAlign(count);
                menu.Items[5].Enabled = CanDistribute(count);
                menu.Items[6].Enabled = CanDistribute(count);
                menu.Items[9].Enabled = count > 0;
            };
            _surface.ContextMenuStrip = menu;

            UpdateArrangeButtons();
        }

        // ── 选中同步 ──────────────────────────────────────────────────

        /// <summary>当前选中的全部元素（来自画布，画布与列表保持一致）。</summary>
        private IList<OverlayElement> SelectedElementsAll
        {
            get { return _surface.SelectedElements; }
        }

        /// <summary>画布选中变化 → 同步元素列表的多选高亮。</summary>
        private void SyncListFromSurface()
        {
            _syncing = true;
            try
            {
                _lstElements.BeginUpdate();
                _lstElements.ClearSelected();
                foreach (var element in _surface.SelectedElements)
                {
                    var index = _working.Elements.IndexOf(element);
                    if (index >= 0) _lstElements.SetSelected(index, true);
                }

                // 主选中设为焦点项，属性面板以它为准。
                var primary = _surface.SelectedElement;
                if (primary != null)
                {
                    var pi = _working.Elements.IndexOf(primary);
                    if (pi >= 0) _lstElements.SetSelected(pi, true);
                }
                _lstElements.EndUpdate();
            }
            finally
            {
                _syncing = false;
            }

            UpdateArrangeButtons();
        }

        /// <summary>元素列表多选变化 → 同步到画布。</summary>
        private void SyncSurfaceFromList()
        {
            var picked = _lstElements.SelectedIndices.Cast<int>()
                .Where(i => i >= 0 && i < _working.Elements.Count)
                .Select(i => _working.Elements[i])
                .ToList();

            var focused = _lstElements.SelectedIndex >= 0 && _lstElements.SelectedIndex < _working.Elements.Count
                ? _working.Elements[_lstElements.SelectedIndex]
                : null;
            var primary = _surface.SelectedElement != null && picked.Contains(_surface.SelectedElement)
                ? _surface.SelectedElement
                : focused;

            _syncing = true;
            try { _surface.SetSelection(picked, primary); }
            finally { _syncing = false; }

            UpdateArrangeButtons();
        }

        private void SelectAllElements()
        {
            var all = _working.Elements.Where(el => el != null && el.Visible).ToList();
            _surface.SetSelection(all, _surface.SelectedElement ?? all.LastOrDefault());
        }

        private static bool CanAlign(int count) { return count >= 1; }

        private bool CanDistribute(int count)
        {
            return AlignToFrame ? count >= 1 : count >= 3;
        }

        private bool AlignToFrame
        {
            get { return _cboAlignTarget != null && _cboAlignTarget.SelectedIndex == 1; }
        }

        private void UpdateArrangeButtons()
        {
            if (_btnAlignLeft == null) return;

            var count = _surface.SelectedElements.Count;
            // 对齐到"选中元素"至少 2 个才有意义；对齐到"画面"1 个就行。
            var align = AlignToFrame ? count >= 1 : count >= 2;
            _btnAlignLeft.Enabled = align;
            _btnAlignRight.Enabled = align;
            _btnAlignTop.Enabled = align;
            _btnAlignBottom.Enabled = align;
            _btnDistributeH.Enabled = CanDistribute(count);
            _btnDistributeV.Enabled = CanDistribute(count);
            _btnUndo.Enabled = _undoStack.Count > 0;
            _btnRedo.Enabled = _redoStack.Count > 0;
            _lblSelectionCount.Text = count > 1 ? "已选 " + count + " 个" : string.Empty;
        }

        // ── 对齐 / 分布 ───────────────────────────────────────────────

        private void OnAlignLeftClick(object sender, EventArgs e) { Arrange(AlignMode.Left); }
        private void OnAlignRightClick(object sender, EventArgs e) { Arrange(AlignMode.Right); }
        private void OnAlignTopClick(object sender, EventArgs e) { Arrange(AlignMode.Top); }
        private void OnAlignBottomClick(object sender, EventArgs e) { Arrange(AlignMode.Bottom); }
        private void OnDistributeHClick(object sender, EventArgs e) { Arrange(AlignMode.DistributeHorizontal); }
        private void OnDistributeVClick(object sender, EventArgs e) { Arrange(AlignMode.DistributeVertical); }
        private void OnAlignTargetChanged(object sender, EventArgs e) { UpdateArrangeButtons(); }

        private void Arrange(AlignMode mode)
        {
            var elements = _surface.SelectedElements.Where(el => el != null && el.Visible).ToList();
            if (elements.Count == 0) return;

            var isDistribute = mode == AlignMode.DistributeHorizontal || mode == AlignMode.DistributeVertical;
            if (isDistribute && !CanDistribute(elements.Count))
            {
                ShowClipStatus("平均分布至少要选 3 个元素（或把「对齐到」改成画面）。");
                return;
            }
            if (!isDistribute && !AlignToFrame && elements.Count < 2)
            {
                ShowClipStatus("对齐至少要选 2 个元素；只选 1 个时可以把「对齐到」改成画面。");
                return;
            }

            PushUndo(null);

            var frameW = _surface.VideoWidth;
            var frameH = _surface.VideoHeight;
            var rects = elements.Select(el =>
            {
                var r = _surface.GetElementBounds(el);
                return new OverlayRect(r.X, r.Y, r.Width, r.Height);
            }).ToList();

            var targets = OverlayAlignment.Compute(rects, mode, AlignToFrame, frameW, frameH);

            int? hEdge, vEdge;
            OverlayAlignment.EdgesFor(mode, out hEdge, out vEdge);

            for (var i = 0; i < elements.Count; i++)
            {
                OverlayAlignment.Place(elements[i], rects[i], targets[i].X, targets[i].Y, hEdge, vEdge, frameW, frameH);
            }

            AfterBulkEdit();
            ShowClipStatus(DescribeArrange(mode, elements.Count));
        }

        private string DescribeArrange(AlignMode mode, int count)
        {
            string name;
            switch (mode)
            {
                case AlignMode.Left: name = "左对齐"; break;
                case AlignMode.Right: name = "右对齐"; break;
                case AlignMode.Top: name = "顶对齐"; break;
                case AlignMode.Bottom: name = "底对齐"; break;
                case AlignMode.DistributeHorizontal: name = "水平平均分布"; break;
                default: name = "垂直平均分布"; break;
            }
            return string.Format("已{0} {1} 个元素（对齐到{2}）。Ctrl+Z 撤销。", name, count, AlignToFrame ? "画面" : "选中元素");
        }

        /// <summary>批量修改后统一刷新：列表文字、属性面板、画布、播放叠加层。</summary>
        private void AfterBulkEdit()
        {
            RefreshElementListText();
            RefreshPropertyPanel();
            _surface.Invalidate();
            UpdatePreviewOverlay();
            UpdateArrangeButtons();
        }

        // ── 多选批量改属性 ─────────────────────────────────────────────

        /// <summary>
        /// 多选时，属性面板只开放共有的几项：是否显示、显示时间段、不透明度（图片/遮罩）。
        /// 改动应用到所有选中元素；值不一致的项显示主选中的值。
        /// </summary>
        private bool IsMultiSelection
        {
            get { return _surface.SelectedElements.Count > 1; }
        }

        /// <summary>RefreshPropertyPanel 之后调用：多选时禁用不能批量改的控件。</summary>
        private void ApplyMultiSelectionPanelState()
        {
            if (!IsMultiSelection) return;

            var items = _surface.SelectedElements;
            _lblElementSummary.Text = string.Format("已选 {0} 个元素：可批量改「显示 / 时间 / 动画 / 不透明度」，位置用上方的对齐按钮。",
                items.Count);

            _cboAnchor.Enabled = false;
            _numMarginX.Enabled = false;
            _numMarginY.Enabled = false;
            _btnUp.Enabled = false;
            _btnDown.Enabled = false;

            // 不透明度：选中的全是图片/遮罩才开放（文字没有不透明度）。
            var allOpacity = items.All(el => el.Kind == OverlayElementKind.Image || el.Kind == OverlayElementKind.Mask);
            _pnlText.Enabled = false;
            _tabPageImage.Enabled = false;
            _pnlMask.Enabled = false;

            if (allOpacity)
            {
                // 借用遮罩页的不透明度框做批量输入；宽高、颜色不开放。
                _pnlMask.Enabled = true;
                _tabElementProps.SelectedTab = _tabPageMask;
                _numMaskWidth.Enabled = false;
                _numMaskHeight.Enabled = false;
                _btnMaskColor.Enabled = false;
                _numMaskOpacity.Enabled = true;
            }
        }

        /// <summary>多选时属性面板改动 → 应用到所有选中元素（只处理共有属性）。返回 true 表示已处理。</summary>
        private bool ApplyBulkPropertyChange()
        {
            if (!IsMultiSelection) return false;

            PushUndo(ActiveControl);

            foreach (var element in _surface.SelectedElements)
            {
                element.Visible = _chkVisible.Checked;
                element.HasTimeWindow = _chkTimeWindow.Checked;
                element.StartSeconds = (double)_numStart.Value;
                element.EndSeconds = (double)_numEnd.Value;
                element.Repeat = _chkRepeat.Checked;
                element.RepeatIntervalSeconds = (double)_numRepeatInterval.Value;
                element.RepeatStaySeconds = (double)_numRepeatStay.Value;
                element.FadeInSeconds = (double)_numFadeIn.Value;
                element.FadeOutSeconds = (double)_numFadeOut.Value;
                if (_pnlMask.Enabled && _numMaskOpacity.Enabled &&
                    (element.Kind == OverlayElementKind.Image || element.Kind == OverlayElementKind.Mask))
                {
                    element.Opacity = (double)_numMaskOpacity.Value / 100.0;
                }
                element.Normalize();
            }

            RefreshElementListText();
            _surface.Invalidate();
            UpdatePreviewOverlay();
            return true;
        }

        // ── 撤销 / 重做 ───────────────────────────────────────────────

        /// <summary>
        /// 修改前调用：记一条快照。<paramref name="source"/> 是触发修改的控件，
        /// 同一个控件 0.8 秒内的连续修改合并成一条（按住箭头调数值不会刷满撤销栈）。
        /// </summary>
        private void PushUndo(object source)
        {
            if (_restoringHistory) return;

            var now = DateTime.UtcNow;
            if (source != null && ReferenceEquals(source, _lastUndoSource) &&
                (now - _lastUndoTime).TotalMilliseconds < 800 && _undoStack.Count > 0)
            {
                _lastUndoTime = now;
                return;
            }

            _lastUndoSource = source;
            _lastUndoTime = now;

            var snapshot = OverlayStore.Serialize(_working);
            if (_undoStack.Count > 0 && _undoStack[_undoStack.Count - 1] == snapshot) return;

            _undoStack.Add(snapshot);
            if (_undoStack.Count > MaxUndo) _undoStack.RemoveAt(0);
            _redoStack.Clear();
            UpdateArrangeButtons();
            if (IsHandleCreated) BeginInvoke(new Action(UpdateTemplateDirtyMark));   // 修改发生在 PushUndo 之后，下一拍再比对
        }

        /// <summary>换了视频 / 载入另一套配置：撤销历史作废。</summary>
        private void ResetUndoHistory()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            _lastUndoSource = null;
            UpdateArrangeButtons();
        }

        private void OnUndoClick(object sender, EventArgs e) { Undo(); }
        private void OnRedoClick(object sender, EventArgs e) { Redo(); }

        private void Undo()
        {
            if (_undoStack.Count == 0) return;
            var current = OverlayStore.Serialize(_working);
            var previous = _undoStack[_undoStack.Count - 1];
            _undoStack.RemoveAt(_undoStack.Count - 1);
            _redoStack.Add(current);
            RestoreSnapshot(previous);
            ShowClipStatus("已撤销。");
        }

        private void Redo()
        {
            if (_redoStack.Count == 0) return;
            var current = OverlayStore.Serialize(_working);
            var next = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);
            _undoStack.Add(current);
            RestoreSnapshot(next);
            ShowClipStatus("已重做。");
        }

        /// <summary>把快照恢复进 _working（原地替换，保持对象引用不变），并尽量保住选中的元素序号。</summary>
        private void RestoreSnapshot(string snapshot)
        {
            var selectedIndices = _surface.SelectedElements.Select(el => _working.Elements.IndexOf(el)).Where(i => i >= 0).ToList();
            var primaryIndex = _working.Elements.IndexOf(_surface.SelectedElement);

            _restoringHistory = true;
            try
            {
                var restored = OverlayStore.Deserialize(snapshot);
                _working.ReplaceWith(restored);
                _working.Enabled = true;

                RefreshAfterConfigSwap();

                var reselect = selectedIndices.Where(i => i < _working.Elements.Count).Select(i => _working.Elements[i]).ToList();
                var primary = primaryIndex >= 0 && primaryIndex < _working.Elements.Count ? _working.Elements[primaryIndex] : null;
                _surface.SetSelection(reselect, primary);
                SyncListFromSurface();
                RefreshPropertyPanel();
                ApplyMultiSelectionPanelState();
            }
            finally
            {
                _restoringHistory = false;
                _lastUndoSource = null;
            }

            UpdatePreviewOverlay();
            UpdateArrangeButtons();
            UpdateTemplateDirtyMark();
        }

        // ── 快捷键 ────────────────────────────────────────────────────

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // 在文本框里打字时，Ctrl+Z / Ctrl+A / Del 交给文本框自己处理。
            var typing = ActiveControl is TextBoxBase ||
                         (ActiveControl is ComboBox && ((ComboBox)ActiveControl).DropDownStyle != ComboBoxStyle.DropDownList) ||
                         ActiveControl is NumericUpDown || (ActiveControl != null && ActiveControl.Parent is NumericUpDown);

            if (!typing)
            {
                switch (keyData)
                {
                    case Keys.Control | Keys.Z: Undo(); return true;
                    case Keys.Control | Keys.Y:
                    case Keys.Control | Keys.Shift | Keys.Z: Redo(); return true;
                    case Keys.Control | Keys.A: SelectAllElements(); return true;
                    case Keys.Delete:
                        if (_surface.SelectedElements.Count > 0) { OnDeleteElement(this, EventArgs.Empty); return true; }
                        break;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
