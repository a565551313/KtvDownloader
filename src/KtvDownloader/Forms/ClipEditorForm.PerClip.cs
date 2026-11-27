using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using KtvDownloader.Infrastructure.Config;
using KtvDownloader.Models;

namespace KtvDownloader.Forms
{
    /// <summary>
    /// 每个视频单独的剪辑配置。
    /// <para>
    /// <b>两层配置：</b>
    /// <list type="bullet">
    /// <item><b>默认模板</b>：<c>%AppData%\KtvDownloader\overlay.jsonl</c>（原来那一套），没单独调过的视频用它。</item>
    /// <item><b>单独配置</b>：和视频放在同一目录，<c>{视频名}.clip.jsonl</c>（例：<c>晴天 [123].mp4</c> →
    ///       <c>晴天 [123].clip.jsonl</c>）。移动视频时把这个文件一起带走即可，格式和模板完全一样，可以用记事本改。</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>自动保存：</b>选中一个视频后，界面编辑的就是它的配置（没单独配置时先拿模板当起点）。
    /// 切换到别的视频、导出、关窗、点「保存」之前，只要内容和起点不一样，就写成这个视频的单独配置；
    /// 没改过就不写，所以"点一下看看"不会凭空生成文件。
    /// </para>
    /// <para>
    /// 没选视频时编辑的是默认模板本身。
    /// </para>
    /// </summary>
    public sealed partial class ClipEditorForm
    {
        /// <summary>单独配置文件的后缀。</summary>
        public const string ClipConfigSuffix = ".clip.jsonl";

        /// <summary>默认模板（内存中的权威副本）。</summary>
        private OverlayComposition _template;

        /// <summary>当前编辑对象载入时的序列化文本，用来判断有没有改过。</summary>
        private string _editBaseline;

        /// <summary>当前编辑的是不是某个视频的单独配置（false = 正在编辑默认模板）。</summary>
        private string _editingClipPath;

        private ContextMenuStrip _libraryMenu;

        public static string GetClipConfigPath(string videoPath)
        {
            if (string.IsNullOrEmpty(videoPath)) return null;
            var directory = Path.GetDirectoryName(videoPath) ?? string.Empty;
            return Path.Combine(directory, Path.GetFileNameWithoutExtension(videoPath) + ClipConfigSuffix);
        }

        private static bool HasClipConfig(string videoPath)
        {
            var path = GetClipConfigPath(videoPath);
            return path != null && File.Exists(path);
        }

        /// <summary>读视频的单独配置；没有返回 null。</summary>
        private OverlayComposition LoadClipConfig(string videoPath)
        {
            var path = GetClipConfigPath(videoPath);
            if (path == null || !File.Exists(path)) return null;

            var store = new OverlayStore(path, _logger);
            var composition = store.Load();
            composition.Enabled = true;
            return composition;
        }

        /// <summary>导出某个视频要用的配置：有单独配置用单独的，否则用默认模板。</summary>
        private OverlayComposition ResolveConfigForExport(string videoPath, out bool isCustom)
        {
            var custom = LoadClipConfig(videoPath);
            isCustom = custom != null;
            var result = (custom ?? _template ?? new OverlayComposition()).Clone();
            result.Enabled = true;
            result.Normalize();
            return result;
        }

        // ── 初始化 ─────────────────────────────────────────────────

        private void InitializePerClip()
        {
            _template = _working.Clone();
            _template.Enabled = true;
            _editingClipPath = null;
            MarkEditBaseline();

            _libraryMenu = new ContextMenuStrip();
            var reset = new ToolStripMenuItem("恢复默认（删除单独配置）", null, OnLibraryResetClick);
            var asTemplate = new ToolStripMenuItem("把当前设置设为默认模板", null, OnLibrarySetTemplateClick);
            var copyTo = new ToolStripMenuItem("把当前设置复制到勾选的视频", null, OnLibraryCopyToCheckedClick);
            var openFolder = new ToolStripMenuItem("打开所在文件夹", null, OnLibraryOpenFolderClick);
            _libraryMenu.Items.AddRange(new ToolStripItem[] { reset, asTemplate, copyTo, new ToolStripSeparator(), openFolder });
            _libraryMenu.Opening += (s, e) =>
            {
                var path = SelectedLibraryPath;
                reset.Enabled = path != null && HasClipConfig(path);
                copyTo.Enabled = _lstLibrary.CheckedItems.Count > 0;
                openFolder.Enabled = path != null;
                if (path == null && _lstLibrary.CheckedItems.Count == 0) e.Cancel = true;
            };
            _lstLibrary.ContextMenuStrip = _libraryMenu;
        }

        private string SelectedLibraryPath
        {
            get { return _lstLibrary.SelectedItems.Count > 0 ? _lstLibrary.SelectedItems[0].Tag as string : null; }
        }

        private void MarkEditBaseline()
        {
            _editBaseline = OverlayStore.Serialize(_working);
        }

        private bool IsEditDirty
        {
            get { return !string.Equals(_editBaseline, OverlayStore.Serialize(_working), StringComparison.Ordinal); }
        }

        // ── 切换 / 自动保存 ─────────────────────────────────────────

        /// <summary>把选中视频的配置（或模板）装进编辑器。</summary>
        private void LoadClipConfigIntoEditor(string videoPath)
        {
            var custom = LoadClipConfig(videoPath);
            var source = custom ?? _template ?? new OverlayComposition();

            _working.ReplaceWith(source);
            _working.Enabled = true;
            _editingClipPath = videoPath;
            MarkEditBaseline();
            ResetUndoHistory();

            _surface.SetSelection(null, null);
            RefreshAfterConfigSwap();
            UpdateSaveButtons();
            SyncTemplateAfterClipLoad();
            ShowClipStatus(custom != null
                ? "已载入这个视频的单独配置；改动会自动保存。"
                : "这个视频还没单独调整，当前显示的是默认模板；一改就会自动存成它的单独配置。");
        }

        /// <summary>
        /// 自动保存当前编辑对象。返回 false 表示写失败（已提示）。
        /// <para>选中了视频 → 有改动才写 <c>{视频}.clip.jsonl</c>；没选视频 → 写默认模板。</para>
        /// </summary>
        private bool CommitCurrentClip()
        {
            _working.Enabled = true;
            _working.Normalize();

            if (!IsEditDirty) return true;

            if (_editingClipPath == null)
            {
                _template = _working.Clone();
                if (_store != null && !_store.Save(_template))
                {
                    MessageBox.Show(this, "默认模板保存失败：" + _store.LastError, "剪辑",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }

                Saved = true;
                MarkEditBaseline();
                return true;
            }

            var path = GetClipConfigPath(_editingClipPath);
            var store = new OverlayStore(path, _logger);
            if (!store.Save(_working))
            {
                MessageBox.Show(this, "这个视频的单独配置保存失败：" + store.LastError + Environment.NewLine + path,
                    "剪辑", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (_logger != null) _logger.Info("剪辑单独配置已保存: " + path);
            MarkEditBaseline();
            UpdateLibraryStatus(_editingClipPath);
            return true;
        }

        /// <summary>配置被整体替换后，刷新界面上所有跟配置有关的东西。</summary>
        private void RefreshAfterConfigSwap()
        {
            _surface.SelectedElement = null;
            RefreshElementList();
            RefreshGlobalControls();
            RefreshPropertyPanel();

            _syncing = true;
            try
            {
                _cboAspect.SelectedIndex = (int)_working.Aspect;
                _cboFit.SelectedIndex = (int)_working.Fit;
                _cboResolution.SelectedIndex = Math.Max(0, Array.IndexOf(ResolutionValues, _working.OutputShortSide));
            }
            finally
            {
                _syncing = false;
            }

            ApplyFrame();
        }

        private void UpdateLibraryStatus(string videoPath)
        {
            foreach (ListViewItem item in _lstLibrary.Items)
            {
                if (!string.Equals(item.Tag as string, videoPath, StringComparison.OrdinalIgnoreCase)) continue;
                if (item.SubItems.Count > 2) item.SubItems[2].Text = HasClipConfig(videoPath) ? "已调整" : "默认";
            }
        }

        private void ShowClipStatus(string message)
        {
            if (IsDisposed) return;
            _lblSampleResult.ForeColor = System.Drawing.Color.Gray;
            _lblSampleResult.Text = message;
        }

        // ── 右键菜单 ───────────────────────────────────────────────

        private void OnLibraryResetClick(object sender, EventArgs e)
        {
            var path = SelectedLibraryPath;
            if (path == null) return;
            var config = GetClipConfigPath(path);
            if (!File.Exists(config)) return;

            var answer = MessageBox.Show(this,
                "删除「" + Path.GetFileName(path) + "」的单独配置，改回使用默认模板？",
                "恢复默认", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            try { File.Delete(config); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "删除失败：" + ex.Message, "恢复默认", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            UpdateLibraryStatus(path);
            if (string.Equals(path, _editingClipPath, StringComparison.OrdinalIgnoreCase))
            {
                _working.ReplaceWith(_template);
                _working.Enabled = true;
                MarkEditBaseline();
                RefreshAfterConfigSwap();
            }

            if (string.Equals(path, _editingClipPath, StringComparison.OrdinalIgnoreCase)) SyncTemplateAfterClipLoad();
            ShowClipStatus("已恢复默认：「" + Path.GetFileName(path) + "」现在使用默认模板。");
        }

        private void OnLibrarySetTemplateClick(object sender, EventArgs e)
        {
            var answer = MessageBox.Show(this,
                "把当前编辑的设置（元素、比例、清晰度、编码参数）设为默认模板？" + Environment.NewLine +
                "所有没单独调整过的视频都会改用它。",
                "设为默认模板", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            _working.Normalize();
            _template = _working.Clone();
            _template.Enabled = true;

            if (_store != null && !_store.Save(_template))
            {
                MessageBox.Show(this, "默认模板保存失败：" + _store.LastError, "剪辑", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Saved = true;
            ShowClipStatus("已设为默认模板。");
        }

        private void OnLibraryCopyToCheckedClick(object sender, EventArgs e)
        {
            var targets = _lstLibrary.CheckedItems.Cast<ListViewItem>()
                .Select(i => i.Tag as string)
                .Where(p => !string.IsNullOrEmpty(p) &&
                            !string.Equals(p, _editingClipPath, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (targets.Count == 0) return;

            var overwrite = targets.Count(HasClipConfig);
            var answer = MessageBox.Show(this,
                string.Format("把当前设置复制到 {0} 个勾选的视频？{1}", targets.Count,
                    overwrite > 0 ? Environment.NewLine + "其中 " + overwrite + " 个已有单独配置，会被覆盖。" : string.Empty),
                "复制设置", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            _working.Normalize();
            var failed = new List<string>();
            foreach (var target in targets)
            {
                var store = new OverlayStore(GetClipConfigPath(target), _logger);
                if (!store.Save(_working.Clone())) failed.Add(Path.GetFileName(target) + "：" + store.LastError);
                UpdateLibraryStatus(target);
            }

            if (failed.Count > 0)
                MessageBox.Show(this, "部分复制失败：" + Environment.NewLine + string.Join(Environment.NewLine, failed),
                    "复制设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else
                ShowClipStatus("已复制到 " + targets.Count + " 个视频。");
        }

        private void OnLibraryOpenFolderClick(object sender, EventArgs e)
        {
            var path = SelectedLibraryPath;
            if (path == null || !File.Exists(path)) return;
            try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\""); }
            catch (Exception ex) { if (_logger != null) _logger.Warn("打开文件夹失败: " + ex.Message); }
        }
    }
}
