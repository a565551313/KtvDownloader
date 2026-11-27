using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using KtvDownloader.Models;

namespace KtvDownloader.Forms
{
    /// <summary>
    /// 剪辑窗口的导出：把当前叠加层配置烧进视频，输出到 <c>{下载目录}\OUT\{原文件名}</c>。
    /// <para>
    /// 剪辑是独立功能，和下载流程完全无关：原文件永远不动，只写 OUT 目录。
    /// 「导出当前」处理素材库里选中的那个；「批量导出」用<b>同一套配置</b>依次处理所有勾选的视频。
    /// </para>
    /// <para>
    /// 输出一律是 MP4（烧录必须重编码，TS 容器没有意义），所以 <c>.ts</c> 源会导出成同名 <c>.mp4</c>。
    /// 先写 <c>.exporting.mp4</c> 临时文件，成功后再换成正式文件名，失败或取消不会留下半截文件。
    /// </para>
    /// </summary>
    public sealed partial class ClipEditorForm
    {
        /// <summary>导出子目录名。</summary>
        public const string ExportFolderName = "OUT";

        private CancellationTokenSource _exportCts;

        private bool IsExporting
        {
            get { return _exportCts != null; }
        }

        /// <summary>导出目录：下载目录下的 OUT；没有下载目录时退回源文件所在目录下的 OUT。</summary>
        private string GetExportDirectory(string sourcePath)
        {
            var root = !string.IsNullOrWhiteSpace(_libraryDirectory) && Directory.Exists(_libraryDirectory)
                ? _libraryDirectory
                : Path.GetDirectoryName(sourcePath);
            return Path.Combine(root ?? string.Empty, ExportFolderName);
        }

        /// <summary>用原文件名（扩展名统一为 .mp4）。</summary>
        public static string BuildExportFileName(string sourcePath)
        {
            return Path.GetFileNameWithoutExtension(sourcePath) + ".mp4";
        }

        private void OnExportClick(object sender, EventArgs e)
        {
            if (IsExporting) { CancelExport(); return; }

            if (string.IsNullOrEmpty(_sampleSource) || !File.Exists(_sampleSource))
            {
                MessageBox.Show(this, "请先在左侧素材库选择一个视频。", "导出",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!CommitCurrentClip()) return;
            StartExport(new List<string> { _sampleSource }, _btnExport);
        }

        private void OnBatchExportClick(object sender, EventArgs e)
        {
            if (IsExporting) { CancelExport(); return; }

            var files = _lstLibrary.CheckedItems.Cast<ListViewItem>()
                .Select(item => item.Tag as string)
                .Where(path => !string.IsNullOrEmpty(path) && File.Exists(path))
                .ToList();

            if (files.Count == 0)
            {
                MessageBox.Show(this, "请先在左侧素材库勾选要批量导出的视频（列表前面的复选框）。", "批量导出",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            CommitCurrentClip();
            var customCount = files.Count(HasClipConfig);
            var answer = MessageBox.Show(this,
                string.Format("将导出 {0} 个视频到：{1}{2}{1}{1}其中 {3} 个用各自的单独配置，{4} 个用默认模板。{1}" +
                              "烧录需要整段重编码，每个视频可能要 1–3 分钟。开始吗？",
                    files.Count, Environment.NewLine, GetExportDirectory(files[0]), customCount, files.Count - customCount),
                "批量导出", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            StartExport(files, _btnBatchExport);
        }

        private bool ValidateBeforeExport()
        {
            if (_mediaService == null)
            {
                MessageBox.Show(this, "媒体服务不可用，无法导出。", "导出", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!_mediaService.IsFfmpegAvailable)
            {
                MessageBox.Show(this, "ffmpeg 不可用，无法导出。请在设置里指定 ffmpeg.exe 路径。", "导出",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        /// <summary>同名文件已存在时问一次：覆盖 / 跳过 / 取消。</summary>
        private bool ResolveConflicts(List<string> files, out bool overwrite)
        {
            overwrite = true;
            var existing = files.Count(f => File.Exists(Path.Combine(GetExportDirectory(f), BuildExportFileName(f))));
            if (existing == 0) return true;

            var answer = MessageBox.Show(this,
                string.Format("OUT 目录里已有 {0} 个同名文件。{1}{1}是 = 覆盖　否 = 跳过这些　取消 = 不导出",
                    existing, Environment.NewLine),
                "导出", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

            if (answer == DialogResult.Cancel) return false;
            overwrite = answer == DialogResult.Yes;
            return true;
        }

        private async void StartExport(List<string> files, Button trigger)
        {
            if (!ValidateBeforeExport()) return;

            bool overwrite;
            if (!ResolveConflicts(files, out overwrite)) return;

            // 导出时停止预览：播放器和 ffmpeg 同时读一个文件没问题，但 CPU 抢占会让预览卡顿。
            StopInlinePreview();

            // 每个视频按自己的配置导出：有 {视频}.clip.jsonl 用它，没有用默认模板。
            // 开始前一次性读好（快照），导出途中再编辑也不会影响这一批。
            var configs = new Dictionary<string, OverlayComposition>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in files)
            {
                bool isCustom;
                configs[f] = ResolveConfigForExport(f, out isCustom);
            }

            _exportCts = new CancellationTokenSource();
            var token = _exportCts.Token;
            var originalText = trigger.Text;
            SetExportUiBusy(true, trigger);

            int done = 0, skipped = 0, failed = 0;
            var failures = new List<string>();
            var warnings = new List<string>();

            try
            {
                for (var i = 0; i < files.Count; i++)
                {
                    token.ThrowIfCancellationRequested();

                    var source = files[i];
                    var name = Path.GetFileName(source);
                    var directory = GetExportDirectory(source);
                    var target = Path.Combine(directory, BuildExportFileName(source));

                    if (File.Exists(target) && !overwrite)
                    {
                        skipped++;
                        continue;
                    }

                    var snapshot = configs[source];
                    if (snapshot.GetRenderableElements().Count == 0 && snapshot.Aspect == OutputAspect.Original &&
                        snapshot.OutputShortSide == 0)
                    {
                        skipped++;
                        failures.Add(name + "：没有任何改动（无元素，比例/清晰度也是原样），已跳过");
                        continue;
                    }

                    Directory.CreateDirectory(directory);
                    var temp = target + ".exporting.mp4";
                    TryDeleteFile(temp);

                    var index = i;
                    var progress = new Progress<double>(percent =>
                    {
                        if (IsDisposed) return;
                        _lblSampleResult.ForeColor = Color.Gray;
                        _lblSampleResult.Text = string.Format("正在导出 {0}/{1}：{2}　{3:0}%",
                            index + 1, files.Count, name, percent);
                    });

                    try
                    {
                        var result = await _mediaService.BurnInAsync(
                            source, temp, snapshot, VocalOption.KeepBoth, 192,
                            (IProgress<double>)progress, 0, token).ConfigureAwait(true);

                        foreach (var w in result.Warnings)
                        {
                            if (_logger != null) _logger.Warn("导出 " + name + ": " + w);
                            if (warnings.Count < 3) warnings.Add(name + "：" + w);
                        }

                        if (!result.Success)
                        {
                            failed++;
                            failures.Add(name + "：" + (result.Error ?? "未知错误"));
                            TryDeleteFile(temp);
                            continue;
                        }

                        if (File.Exists(target)) File.Delete(target);
                        File.Move(temp, target);
                        done++;
                        if (_logger != null) _logger.Info("剪辑导出完成: " + target);
                    }
                    catch (OperationCanceledException)
                    {
                        TryDeleteFile(temp);
                        throw;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        failures.Add(name + "：" + ex.Message);
                        TryDeleteFile(temp);
                        if (_logger != null) _logger.Warn("剪辑导出失败 " + name + ": " + ex.Message);
                    }
                }

                ShowExportSummary(files.Count, done, skipped, failed, failures, warnings, false, files[0]);
            }
            catch (OperationCanceledException)
            {
                ShowExportSummary(files.Count, done, skipped, failed, failures, warnings, true, files[0]);
            }
            finally
            {
                if (_exportCts != null) { _exportCts.Dispose(); _exportCts = null; }
                if (!IsDisposed)
                {
                    trigger.Text = originalText;
                    SetExportUiBusy(false, trigger);
                    ReloadLibrary();
                }
            }
        }

        private void CancelExport()
        {
            try { if (_exportCts != null) _exportCts.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        private void SetExportUiBusy(bool busy, Button trigger)
        {
            if (IsDisposed) return;

            // 正在导出的那个按钮变成「取消」，其它会改动素材/配置的操作暂时禁用。
            trigger.Text = busy ? "取消导出" : trigger.Text;
            _btnExport.Enabled = !busy || trigger == _btnExport;
            _btnBatchExport.Enabled = !busy || trigger == _btnBatchExport;
            _btnSample.Enabled = !busy;
            _btnOk.Enabled = !busy && _editingClipPath != null;
            _btnSavePreset.Enabled = !busy;
            _btnLoadPreset.Enabled = !busy;
            _btnPreviewPlay.Enabled = !busy && _previewPlayer != null && _previewPlayer.IsAvailable;
            _lstLibrary.Enabled = !busy;
            _btnLibraryRefresh.Enabled = !busy;
        }

        private void ShowExportSummary(int total, int done, int skipped, int failed,
            List<string> failures, List<string> warnings, bool cancelled, string anySource)
        {
            if (IsDisposed) return;

            var directory = GetExportDirectory(anySource);
            var head = cancelled ? "导出已取消" : "导出完成";
            var line = string.Format("{0}：成功 {1}，跳过 {2}，失败 {3}（共 {4}）", head, done, skipped, failed, total);

            _lblSampleResult.ForeColor = failed > 0 || cancelled ? Color.DarkOrange : Color.ForestGreen;
            _lblSampleResult.Text = line + "　→ " + directory;

            if (total == 1 && failed == 0 && !cancelled && warnings.Count == 0) return;

            var message = line + Environment.NewLine + "输出目录：" + directory;
            if (failures.Count > 0)
                message += Environment.NewLine + Environment.NewLine + "失败：" + Environment.NewLine +
                           string.Join(Environment.NewLine, failures.Take(10));
            if (warnings.Count > 0)
                message += Environment.NewLine + Environment.NewLine + "注意：" + Environment.NewLine +
                           string.Join(Environment.NewLine, warnings);

            MessageBox.Show(this, message, "导出", MessageBoxButtons.OK,
                failed > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        private void TryDeleteFile(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { if (_logger != null) _logger.Warn("删除临时文件失败: " + path + " - " + ex.Message); }
        }
    }
}
