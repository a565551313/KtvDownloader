using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using KtvDownloader.Infrastructure.Config;
using KtvDownloader.Models;

namespace KtvDownloader.Forms
{
    /// <summary>
    /// 剪辑窗口：模板（「叠加层」页最上面的「模板 [下拉] [保存模板]」）。
    /// <para>
    /// 模板 = 一整套剪辑配置（元素、比例、清晰度、编码参数），格式和 <c>overlay.jsonl</c> 一样。
    /// 下拉框里依次是：
    /// <list type="number">
    /// <item><b>🎬 视频名</b>：当前视频<b>已单独调整过</b>才有，代表它自己的配置（{视频}.clip.jsonl）。</item>
    /// <item><b>默认模板</b>：<c>%AppData%\KtvDownloader\overlay.jsonl</c>，没单独调过的视频都用它。</item>
    /// <item><b>命名模板</b>：<c>%AppData%\KtvDownloader\presets\{名称}.jsonl</c>。</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>选中一项 = 直接加载</b>（替换当前设置，Ctrl+Z 可撤销）；在框里打字只是改名，不加载。
    /// <b>保存模板</b>：名字没改 → 直接覆盖（默认模板例外，会确认一次，因为它影响所有"默认"视频）；
    /// 改了名字 → 新建；改成另一个已有模板的名字 → 确认后覆盖；当前是"🎬 视频名"时 → 以视频名新建模板。
    /// </para>
    /// <para>
    /// ⚠️ 模板是<b>复制</b>而不是关联：给视频选了某个模板后再改这个模板，已经用过它的视频不会跟着变。
    /// 只有没单独调整过的视频会跟着「默认模板」变。
    /// </para>
    /// </summary>
    public sealed partial class ClipEditorForm
    {
        private const string DefaultPresetName = "默认模板";

        /// <summary>下拉框里代表"当前视频自己的配置"那一项的前缀。模板名不能以它开头，免得和视频重名混淆。</summary>
        private const string VideoItemPrefix = "🎬 ";

        /// <summary>有改动还没存成模板时，名字后面的标记。</summary>
        private const string DirtyMark = " *";

        /// <summary>当前加载的是哪一项（下拉框里的原始名字，不含 * 标记）。</summary>
        private string _activeTemplateName;

        /// <summary>当前加载项的内容快照，用来判断要不要显示 *。</summary>
        private string _templateBaseline;

        private bool _templateSyncing;
        private ContextMenuStrip _templateMenu;

        private static string PresetDirectory
        {
            get { return Path.Combine(AppConfig.AppDataDirectory, "presets"); }
        }

        private static string PresetPath(string name)
        {
            return Path.Combine(PresetDirectory, name + ".jsonl");
        }

        private static List<string> ListNamedPresets()
        {
            try
            {
                if (!Directory.Exists(PresetDirectory)) return new List<string>();
                return Directory.EnumerateFiles(PresetDirectory, "*.jsonl")
                    .Select(Path.GetFileNameWithoutExtension)
                    .Where(n => !string.IsNullOrWhiteSpace(n) && n != DefaultPresetName)
                    .OrderBy(n => n, StringComparer.CurrentCulture)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        private static string SanitizePresetName(string name)
        {
            var text = (name ?? string.Empty).Trim();
            if (text.EndsWith(DirtyMark.Trim(), StringComparison.Ordinal)) text = text.Substring(0, text.Length - 1).Trim();
            if (text.StartsWith(VideoItemPrefix.Trim(), StringComparison.Ordinal)) text = text.Substring(VideoItemPrefix.Trim().Length).Trim();
            foreach (var ch in Path.GetInvalidFileNameChars()) text = text.Replace(ch, '_');
            return text.Length > 40 ? text.Substring(0, 40).Trim() : text;
        }

        private string VideoItemName
        {
            get
            {
                return _editingClipPath == null ? null
                    : VideoItemPrefix + Path.GetFileNameWithoutExtension(_editingClipPath);
            }
        }

        // ── 初始化 / 刷新 ─────────────────────────────────────────────

        private void InitializeTemplates()
        {
            _cboTemplate.SelectionChangeCommitted += OnTemplatePicked;

            _templateMenu = new ContextMenuStrip();
            var rename = new ToolStripMenuItem("重命名模板…", null, OnRenameTemplateClick);
            var delete = new ToolStripMenuItem("删除模板", null, OnDeleteTemplateClick);
            var open = new ToolStripMenuItem("打开模板文件夹", null, (s, e) =>
            {
                try
                {
                    Directory.CreateDirectory(PresetDirectory);
                    System.Diagnostics.Process.Start("explorer.exe", "\"" + PresetDirectory + "\"");
                }
                catch (Exception ex) { if (_logger != null) _logger.Warn("打开模板文件夹失败: " + ex.Message); }
            });
            _templateMenu.Items.AddRange(new ToolStripItem[] { rename, delete, new ToolStripSeparator(), open });
            _templateMenu.Opening += (s, e) =>
            {
                var named = IsNamedPreset(_activeTemplateName);
                rename.Enabled = named;
                delete.Enabled = named;
            };
            _cboTemplate.ContextMenuStrip = _templateMenu;

            _tipArrange.SetToolTip(_cboTemplate,
                "从列表选一项直接加载（Ctrl+Z 可撤销）。改名字后点「保存模板」= 新建模板。右键：重命名 / 删除。");
        }

        private bool IsNamedPreset(string name)
        {
            return !string.IsNullOrEmpty(name) && name != DefaultPresetName &&
                   !name.StartsWith(VideoItemPrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// 重建下拉列表，并把当前项设为 <paramref name="active"/>。
        /// 换视频、保存、删除、重命名之后都调用。
        /// </summary>
        private void RefreshTemplateList(string active)
        {
            if (_cboTemplate == null) return;

            _templateSyncing = true;
            try
            {
                _cboTemplate.BeginUpdate();
                _cboTemplate.Items.Clear();

                var video = VideoItemName;
                if (video != null && HasClipConfig(_editingClipPath)) _cboTemplate.Items.Add(video);
                _cboTemplate.Items.Add(DefaultPresetName);
                foreach (var name in ListNamedPresets()) _cboTemplate.Items.Add(name);
                _cboTemplate.EndUpdate();

                _activeTemplateName = active;
                _templateBaseline = OverlayStore.Serialize(_working);
                _cboTemplate.Text = active ?? string.Empty;
            }
            finally
            {
                _templateSyncing = false;
            }
        }

        /// <summary>
        /// 切换视频后：单独调整过的显示"🎬 视频名"，否则显示"默认模板"（它现在就是用默认模板）。
        /// </summary>
        private void SyncTemplateAfterClipLoad()
        {
            var active = _editingClipPath != null && HasClipConfig(_editingClipPath) ? VideoItemName : DefaultPresetName;
            RefreshTemplateList(active);
        }

        /// <summary>任何编辑之后调用：内容和加载时不同就在名字后面加 *。</summary>
        private void UpdateTemplateDirtyMark()
        {
            if (_cboTemplate == null || _templateSyncing || _activeTemplateName == null) return;

            // 用户正在框里改名字时不要去改他的文字。
            var typed = SanitizePresetName(_cboTemplate.Text);
            var activeClean = SanitizePresetName(_activeTemplateName);
            if (!string.Equals(typed, activeClean, StringComparison.Ordinal) && _cboTemplate.Focused) return;

            var dirty = !string.Equals(OverlayStore.Serialize(_working), _templateBaseline, StringComparison.Ordinal);
            var text = _activeTemplateName + (dirty ? DirtyMark : string.Empty);
            if (_cboTemplate.Text == text) return;

            _templateSyncing = true;
            try { _cboTemplate.Text = text; }
            finally { _templateSyncing = false; }
        }

        // ── 选中 = 加载 ───────────────────────────────────────────────

        private void OnTemplatePicked(object sender, EventArgs e)
        {
            if (_templateSyncing) return;

            var name = _cboTemplate.SelectedItem as string;
            if (string.IsNullOrEmpty(name)) return;

            OverlayComposition source;
            if (name == DefaultPresetName)
            {
                source = (_template ?? new OverlayComposition()).Clone();
            }
            else if (name.StartsWith(VideoItemPrefix, StringComparison.Ordinal))
            {
                source = _editingClipPath == null ? null : LoadClipConfig(_editingClipPath);
            }
            else
            {
                var path = PresetPath(name);
                source = File.Exists(path) ? new OverlayStore(path, _logger).Load() : null;
            }

            if (source == null)
            {
                ShowClipStatus("模板「" + name + "」读不到了，已刷新列表。");
                RefreshTemplateList(_activeTemplateName);
                return;
            }

            PushUndo(null);

            _working.ReplaceWith(source);
            _working.Enabled = true;

            _surface.SetSelection(null, null);
            RefreshAfterConfigSwap();
            UpdatePreviewOverlay();
            UpdateArrangeButtons();

            _activeTemplateName = name;
            _templateBaseline = OverlayStore.Serialize(_working);
            UpdateTemplateDirtyMark();

            ShowClipStatus(_editingClipPath == null
                ? "已加载「" + name + "」到默认模板（切走或点「保存模板」时生效）。Ctrl+Z 可撤销。"
                : "已加载「" + name + "」到当前视频；点「保存选中」或切换视频时保存。Ctrl+Z 可撤销。");
        }

        // ── 保存模板 ─────────────────────────────────────────────────

        private void OnSaveTemplateClick(object sender, EventArgs e)
        {
            var typedRaw = (_cboTemplate.Text ?? string.Empty).Trim();
            if (typedRaw.EndsWith(DirtyMark.Trim(), StringComparison.Ordinal))
                typedRaw = typedRaw.Substring(0, typedRaw.Length - 1).Trim();

            string target;
            var renamed = !string.Equals(typedRaw, _activeTemplateName, StringComparison.Ordinal);

            if (!renamed && _activeTemplateName != null && _activeTemplateName.StartsWith(VideoItemPrefix, StringComparison.Ordinal))
            {
                // 当前是"🎬 视频名"：以视频名新建一个模板。
                target = SanitizePresetName(_activeTemplateName);
            }
            else if (typedRaw == DefaultPresetName)
            {
                target = DefaultPresetName;
            }
            else
            {
                target = SanitizePresetName(typedRaw);
            }

            if (string.IsNullOrEmpty(target))
            {
                ShowClipStatus("请在「模板」框里输入模板名称。");
                _cboTemplate.Focus();
                return;
            }

            _working.Enabled = true;
            _working.Normalize();
            var snapshot = _working.Clone();

            if (target == DefaultPresetName)
            {
                // 唯一的例外：默认模板影响所有没单独调整过的视频，覆盖前确认一次。
                if (MessageBox.Show(this,
                        "覆盖「默认模板」？" + Environment.NewLine + "所有没单独调整过的视频都会改用这套设置。",
                        "保存模板", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

                _template = snapshot;
                _template.Enabled = true;
                if (_store != null && !_store.Save(_template))
                {
                    MessageBox.Show(this, "保存失败：" + _store.LastError, "保存模板", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                Saved = true;
                if (_editingClipPath == null) MarkEditBaseline();
                RefreshTemplateList(DefaultPresetName);
                ShowClipStatus("已保存到「默认模板」。");
                return;
            }

            var path = PresetPath(target);
            var isCurrent = !renamed && string.Equals(target, _activeTemplateName, StringComparison.Ordinal);
            if (File.Exists(path) && !isCurrent &&
                MessageBox.Show(this, "模板「" + target + "」已存在，覆盖吗？", "保存模板",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try { Directory.CreateDirectory(PresetDirectory); } catch { }

            var store = new OverlayStore(path, _logger);
            if (!store.Save(snapshot))
            {
                MessageBox.Show(this, "保存失败：" + store.LastError, "保存模板", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            RefreshTemplateList(target);
            ShowClipStatus(isCurrent ? "已保存模板「" + target + "」。" : "已新建模板「" + target + "」。");
        }

        // ── 右键：重命名 / 删除 ────────────────────────────────────────

        private void OnRenameTemplateClick(object sender, EventArgs e)
        {
            var oldName = _activeTemplateName;
            if (!IsNamedPreset(oldName)) return;

            var input = Prompt("重命名模板", "新名称：", oldName);
            if (input == null) return;

            var newName = SanitizePresetName(input);
            if (string.IsNullOrEmpty(newName) || newName == oldName) return;
            if (newName == DefaultPresetName)
            {
                ShowClipStatus("「默认模板」是保留名称。");
                return;
            }

            var from = PresetPath(oldName);
            var to = PresetPath(newName);
            if (File.Exists(to) &&
                MessageBox.Show(this, "模板「" + newName + "」已存在，覆盖吗？", "重命名模板",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                if (File.Exists(to)) File.Delete(to);
                File.Move(from, to);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "重命名失败：" + ex.Message, "重命名模板", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var baseline = _templateBaseline;
            RefreshTemplateList(newName);
            _templateBaseline = baseline;   // 只是改名，内容没变：保留原来的"是否有改动"判断
            UpdateTemplateDirtyMark();
            ShowClipStatus("已重命名为「" + newName + "」。");
        }

        private void OnDeleteTemplateClick(object sender, EventArgs e)
        {
            var name = _activeTemplateName;
            if (!IsNamedPreset(name)) return;

            if (MessageBox.Show(this, "删除模板「" + name + "」？" + Environment.NewLine +
                                      "已经用过它的视频不受影响（模板是复制过去的）。",
                    "删除模板", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try { File.Delete(PresetPath(name)); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "删除失败：" + ex.Message, "删除模板", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 画布上的内容不动，只是不再对应任何模板：回到当前视频 / 默认模板的名字。
            SyncTemplateAfterClipLoad();
            UpdateTemplateDirtyMark();
            ShowClipStatus("已删除模板「" + name + "」。");
        }

        private string Prompt(string title, string label, string value)
        {
            using (var dialog = new Form())
            {
                dialog.Text = title;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.MinimizeBox = false;
                dialog.MaximizeBox = false;
                dialog.ShowInTaskbar = false;
                dialog.ClientSize = new Size(340, 100);
                dialog.Font = Font;

                var caption = new Label { Text = label, AutoSize = true, Location = new Point(12, 12) };
                var box = new TextBox { Text = value ?? string.Empty, Location = new Point(12, 34), Size = new Size(316, 23) };
                var ok = new Button { Text = "确定", Location = new Point(166, 64), Size = new Size(78, 28), DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "取消", Location = new Point(250, 64), Size = new Size(78, 28), DialogResult = DialogResult.Cancel };
                dialog.Controls.AddRange(new Control[] { caption, box, ok, cancel });
                dialog.AcceptButton = ok;
                dialog.CancelButton = cancel;

                return dialog.ShowDialog(this) == DialogResult.OK ? box.Text : null;
            }
        }

        // ── 保存选中 ─────────────────────────────────────────────────

        private void OnSaveSelectedClick(object sender, EventArgs e)
        {
            if (_editingClipPath == null)
            {
                ShowClipStatus("还没选视频：请先在左侧素材库选一个视频；要存成模板请用「保存模板」。");
                return;
            }

            OnOkClick(sender, e);

            // 保存后这个视频就有了单独配置：下拉框里出现"🎬 视频名"并选中它。
            RefreshTemplateList(VideoItemName);
        }

        private void UpdateSaveButtons()
        {
            if (_btnOk == null) return;
            _btnOk.Enabled = _editingClipPath != null && !IsExporting;
        }
    }
}
