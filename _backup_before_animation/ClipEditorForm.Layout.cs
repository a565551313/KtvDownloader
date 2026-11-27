using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace KtvDownloader.Forms
{
    /// <summary>
    /// 剪辑窗口的素材库逻辑（控件本身在 Designer.cs 里，可在设计器中调整）。
    /// <para>
    /// 布局：左 = 素材库（已下载视频），中 = 预览画面 + 播放条，右 = 属性页（叠加层 / 导出），
    /// 底 = 总开关 + 操作按钮。全部用 Dock / TableLayoutPanel，窗口可缩放、不会错位。
    /// </para>
    /// <para>
    /// 设计器里摆好的控件（Designer.cs）全部保留、事件不变，这里只是把它们
    /// <b>重新挂到新的容器上</b>。以后要加「剪辑」功能，往 <see cref="_tabs"/> 里加一页即可。
    /// </para>
    /// </summary>
    public sealed partial class ClipEditorForm
    {
        private static readonly string[] LibraryExtensions = { ".mp4", ".ts" };

        private string _libraryDirectory;
        private List<FileInfo> _libraryFiles = new List<FileInfo>();
        private bool _librarySyncing;

        #region 素材库

        /// <summary>
        /// 初始化素材库。目录优先用调用方传入的下载目录；没传就用当前样片所在目录。
        /// </summary>
        private void InitializeLibrary(string libraryDirectory)
        {
            SetCue(_txtLibrarySearch, "搜索歌名 / 歌手…");
            _libraryDirectory = !string.IsNullOrWhiteSpace(libraryDirectory)
                ? libraryDirectory
                : (!string.IsNullOrEmpty(_sampleSource) ? Path.GetDirectoryName(_sampleSource) : null);

            ReloadLibrary();
        }

        private void ReloadLibrary()
        {
            _libraryFiles = new List<FileInfo>();

            try
            {
                if (!string.IsNullOrWhiteSpace(_libraryDirectory) && Directory.Exists(_libraryDirectory))
                {
                    _libraryFiles = new DirectoryInfo(_libraryDirectory)
                        .EnumerateFiles("*", SearchOption.TopDirectoryOnly)
                        .Where(IsLibraryVideo)
                        .OrderByDescending(f => f.LastWriteTimeUtc)
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                if (_logger != null) _logger.Warn("读取素材库失败: " + ex.Message);
            }

            RenderLibraryList();
        }

        /// <summary>只列 mp4 / ts；下载过程中的中间文件（.decrypted.ts / .tmp / .part）不列。</summary>
        private static bool IsLibraryVideo(FileInfo file)
        {
            var name = file.Name;
            if (name.EndsWith(".decrypted.ts", StringComparison.OrdinalIgnoreCase)) return false;
            if (name.IndexOf(".tmp", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (name.IndexOf(".part", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return LibraryExtensions.Contains(file.Extension, StringComparer.OrdinalIgnoreCase);
        }

        private void RenderLibraryList()
        {
            if (_lstLibrary == null) return;

            var keyword = (_txtLibrarySearch.Text ?? string.Empty).Trim();
            var visible = keyword.Length == 0
                ? _libraryFiles
                : _libraryFiles.Where(f => f.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            _librarySyncing = true;
            _lstLibrary.BeginUpdate();
            try
            {
                _lstLibrary.Items.Clear();
                foreach (var file in visible)
                {
                    var item = new ListViewItem(Path.GetFileNameWithoutExtension(file.Name)) { Tag = file.FullName };
                    item.SubItems.Add(FormatSize(file.Length));
                    item.SubItems.Add(HasClipConfig(file.FullName) ? "已调整" : "默认");
                    item.ToolTipText = file.FullName + "\n" + file.LastWriteTime.ToString("yyyy-MM-dd HH:mm");
                    if (string.Equals(file.FullName, _sampleSource, StringComparison.OrdinalIgnoreCase))
                        item.Selected = true;
                    _lstLibrary.Items.Add(item);
                }
            }
            finally
            {
                _lstLibrary.EndUpdate();
                _librarySyncing = false;
            }

            FitLibraryColumns();

            if (string.IsNullOrWhiteSpace(_libraryDirectory) || !Directory.Exists(_libraryDirectory))
                _lblLibraryCount.Text = "下载目录不存在";
            else if (keyword.Length > 0)
                _lblLibraryCount.Text = string.Format("{0} / {1} 个", visible.Count, _libraryFiles.Count);
            else
                _lblLibraryCount.Text = string.Format("共 {0} 个视频", _libraryFiles.Count);
        }

        private void FitLibraryColumns()
        {
            if (_lstLibrary == null || _lstLibrary.Columns.Count < 2) return;
            var others = 0;
            for (var i = 1; i < _lstLibrary.Columns.Count; i++) others += _lstLibrary.Columns[i].Width;
            var width = _lstLibrary.ClientSize.Width - others - 4;
            if (width > 60) _lstLibrary.Columns[0].Width = width;
        }

        private void OnLibrarySearchChanged(object sender, EventArgs e)
        {
            RenderLibraryList();
        }

        private void OnLibraryRefreshClick(object sender, EventArgs e)
        {
            ReloadLibrary();
        }

        private void OnLibraryResize(object sender, EventArgs e)
        {
            FitLibraryColumns();
        }

        private void OnLibrarySelectionChanged(object sender, EventArgs e)
        {
            if (_librarySyncing || _lstLibrary.SelectedItems.Count == 0) return;
            LoadLibraryVideo(_lstLibrary.SelectedItems[0].Tag as string, false);
        }

        private void OnLibraryItemActivate(object sender, EventArgs e)
        {
            if (_lstLibrary.SelectedItems.Count == 0) return;
            LoadLibraryVideo(_lstLibrary.SelectedItems[0].Tag as string, true);
        }

        /// <summary>选中 = 换成这个视频（停止当前播放、按新视频比例重排画布）；双击 = 换完直接播放。</summary>
        private void LoadLibraryVideo(string path, bool autoPlay)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (!File.Exists(path))
            {
                _lblSampleResult.Text = "文件已不存在，已刷新素材库。";
                ReloadLibrary();
                return;
            }

            var changed = !string.Equals(path, _sampleSource, StringComparison.OrdinalIgnoreCase);
            if (changed)
            {
                StopInlinePreview();

                // 自动保存：离开前把当前视频的改动写进它的单独配置（或默认模板）。
                CommitCurrentClip();

                _sampleSource = path;
                LoadClipConfigIntoEditor(path);
                _sourceSizeFromProbe = false;   // 换了素材，以新视频的探测结果为准
                // 清除背景图
                if (_surface != null)
                {
                    _surface.FrameBackground = null;
                }
                UpdatePreviewSourceState();
                RefreshGlobalControls();
                BeginProbeVideoSize();
            }

            if (autoPlay && (changed || !_previewSessionActive) && _previewPlayer != null && _previewPlayer.IsAvailable)
                StartInlinePreview();
        }

        private static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024 * 1024) return (bytes / 1024d / 1024 / 1024).ToString("0.0") + " GB";
            if (bytes >= 1024L * 1024) return (bytes / 1024d / 1024).ToString("0.0") + " MB";
            return Math.Max(1, bytes / 1024) + " KB";
        }

        private const int EM_SETCUEBANNER = 0x1501;

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private static void SetCue(TextBox box, string cue)
        {
            if (box.IsHandleCreated) SendMessage(box.Handle, EM_SETCUEBANNER, (IntPtr)1, cue);
            else box.HandleCreated += (s, e) => SendMessage(box.Handle, EM_SETCUEBANNER, (IntPtr)1, cue);
        }

        #endregion
    }
}
