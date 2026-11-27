using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using KtvDownloader.Models;
using KtvDownloader.Services;

namespace KtvDownloader.Forms
{
    /// <summary>
    /// 设置窗体。修改曲库路径、下载目录、ffmpeg 路径与默认选项。
    /// </summary>
    public partial class SettingsForm : Form
    {
        /// <summary>
        /// 执行清理。由主窗体提供：重置曲库前它要先关掉搜索服务的数据库连接，
        /// 清理后还要重新加载设置/收藏等。参数为要清理的项目，返回结果摘要。
        /// 为 null 时清理功能不可用。
        /// </summary>
        public Func<IList<CleanupItem>, CleanupResult> CleanupHandler { get; set; }

        /// <summary>本次在设置窗口里做过清理（主窗体据此刷新）。</summary>
        public bool CleanedUp { get; private set; }

        private Dictionary<CheckBox, CleanupItem> _cleanupBoxes;
        private bool _cleanupSyncing;

        /// <summary>编辑中的配置副本，点「确定」后才写回。</summary>
        private readonly AppConfig _draft;

        public SettingsForm(AppConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            InitializeComponent();

            // 深拷贝，避免用户点「取消」时污染原配置。
            _draft = new AppConfig
            {
                DatabasePath = config.DatabasePath,
                OutputDirectory = config.OutputDirectory,
                FfmpegPath = config.FfmpegPath,
                MaxConcurrency = config.MaxConcurrency,
                PreviewDurationSeconds = config.PreviewDurationSeconds
            };

            LoadValues();
            InitializeCleanup();
        }

        /// <summary>把编辑后的值写回调用方传入的配置对象。</summary>
        public void ApplyTo(AppConfig target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));

            target.DatabasePath = _draft.DatabasePath;
            target.OutputDirectory = _draft.OutputDirectory;
            target.FfmpegPath = _draft.FfmpegPath;
            target.MaxConcurrency = _draft.MaxConcurrency;
            target.PreviewDurationSeconds = _draft.PreviewDurationSeconds;
        }

        private void LoadValues()
        {
            txtDatabasePath.Text = _draft.DatabasePath ?? string.Empty;
            txtOutputDirectory.Text = _draft.OutputDirectory ?? string.Empty;
            txtFfmpegPath.Text = _draft.FfmpegPath ?? string.Empty;

            numConcurrency.Value = Clamp(_draft.MaxConcurrency, 1, 8);

            cboPreviewDuration.Items.Clear();
            cboPreviewDuration.Items.Add("30 秒（最快）");
            cboPreviewDuration.Items.Add("60 秒（推荐）");
            cboPreviewDuration.Items.Add("120 秒");
            cboPreviewDuration.Items.Add("180 秒");
            cboPreviewDuration.Items.Add("完整播放（需下载整首）");

            var index = 1;
            switch (_draft.PreviewDurationSeconds)
            {
                case 30: index = 0; break;
                case 60: index = 1; break;
                case 120: index = 2; break;
                case 180: index = 3; break;
                case 0: index = 4; break;
                default: index = 1; break;
            }
            cboPreviewDuration.SelectedIndex = index;
        }

        private static decimal Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private void OnBrowseDatabaseClick(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "选择曲库文件";
                dialog.Filter = "SQLite 数据库 (*.db)|*.db|所有文件 (*.*)|*.*";
                dialog.CheckFileExists = true;

                var current = txtDatabasePath.Text;
                if (!string.IsNullOrWhiteSpace(current))
                {
                    var dir = Path.GetDirectoryName(current);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) dialog.InitialDirectory = dir;
                }

                if (dialog.ShowDialog(this) == DialogResult.OK) txtDatabasePath.Text = dialog.FileName;
            }
        }

        private void OnBrowseOutputClick(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择下载目录";
                dialog.ShowNewFolderButton = true;

                var current = txtOutputDirectory.Text;
                if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
                    dialog.SelectedPath = current;

                if (dialog.ShowDialog(this) == DialogResult.OK) txtOutputDirectory.Text = dialog.SelectedPath;
            }
        }

        private void OnBrowseFfmpegClick(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 ffmpeg.exe";
                dialog.Filter = "可执行文件 (*.exe)|*.exe|所有文件 (*.*)|*.*";
                dialog.CheckFileExists = true;

                var current = txtFfmpegPath.Text;
                if (!string.IsNullOrWhiteSpace(current))
                {
                    var dir = Path.GetDirectoryName(current);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) dialog.InitialDirectory = dir;
                }

                if (dialog.ShowDialog(this) == DialogResult.OK) txtFfmpegPath.Text = dialog.FileName;
            }
        }

        private void OnOkClick(object sender, EventArgs e)
        {
            var databasePath = txtDatabasePath.Text.Trim();
            if (databasePath.Length > 0 && !File.Exists(databasePath))
            {
                MessageBox.Show("曲库文件不存在：" + Environment.NewLine + databasePath,
                    "设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtDatabasePath.Focus();
                return;
            }

            var ffmpegPath = txtFfmpegPath.Text.Trim();
            if (ffmpegPath.Length > 0 && !File.Exists(ffmpegPath))
            {
                MessageBox.Show("ffmpeg 文件不存在：" + Environment.NewLine + ffmpegPath,
                    "设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtFfmpegPath.Focus();
                return;
            }

            _draft.DatabasePath = databasePath;
            _draft.OutputDirectory = txtOutputDirectory.Text.Trim();
            _draft.FfmpegPath = ffmpegPath;
            _draft.MaxConcurrency = (int)numConcurrency.Value;

            switch (cboPreviewDuration.SelectedIndex)
            {
                case 0: _draft.PreviewDurationSeconds = 30; break;
                case 2: _draft.PreviewDurationSeconds = 120; break;
                case 3: _draft.PreviewDurationSeconds = 180; break;
                case 4: _draft.PreviewDurationSeconds = 0; break;
                default: _draft.PreviewDurationSeconds = 60; break;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
            // ── 清理 ─────────────────────────────────────────────────────

        private void InitializeCleanup()
        {
            _cleanupBoxes = new Dictionary<CheckBox, CleanupItem>
            {
                { chkCleanPreviewCache, CleanupItem.PreviewCache },
                { chkCleanLogs, CleanupItem.Logs },
                { chkCleanTempFiles, CleanupItem.TempFiles },
                { chkCleanExportOutput, CleanupItem.ExportOutput },
                { chkCleanClipConfigs, CleanupItem.ClipConfigs },
                { chkCleanDownloads, CleanupItem.Downloads },
                { chkCleanFavorites, CleanupItem.Favorites },
                { chkCleanDatabase, CleanupItem.Database },
                { chkCleanSettings, CleanupItem.Settings }
            };

            RefreshCleanupSizes();
        }

        /// <summary>每一项后面显示占用空间，方便判断要不要清。</summary>
        private void RefreshCleanupSizes()
        {
            var output = txtOutputDirectory.Text.Trim();
            var database = txtDatabasePath.Text.Trim();

            foreach (var pair in _cleanupBoxes)
            {
                long size = 0;
                try { size = CleanupService.Measure(pair.Value, output, database); } catch { }
                pair.Key.Text = CleanupService.GetTitle(pair.Value) + "  " + CleanupService.FormatSize(size);
            }
        }

        private void OnCleanAllChanged(object sender, EventArgs e)
        {
            if (_cleanupSyncing || _cleanupBoxes == null) return;

            _cleanupSyncing = true;
            try
            {
                foreach (var box in _cleanupBoxes.Keys) box.Checked = chkCleanAll.Checked;
            }
            finally
            {
                _cleanupSyncing = false;
            }

            UpdateCleanupButton();
        }

        private void OnCleanItemChanged(object sender, EventArgs e)
        {
            if (_cleanupSyncing || _cleanupBoxes == null) return;

            _cleanupSyncing = true;
            try
            {
                chkCleanAll.Checked = _cleanupBoxes.Keys.All(box => box.Checked);
            }
            finally
            {
                _cleanupSyncing = false;
            }

            UpdateCleanupButton();
        }

        private void UpdateCleanupButton()
        {
            btnCleanup.Enabled = CleanupHandler != null && _cleanupBoxes.Keys.Any(box => box.Checked);
        }

        private void OnCleanupClick(object sender, EventArgs e)
        {
            if (CleanupHandler == null) return;

            var items = _cleanupBoxes.Where(pair => pair.Key.Checked).Select(pair => pair.Value).ToList();
            if (items.Count == 0) return;

            var dangerous = items.Contains(CleanupItem.Downloads) || items.Contains(CleanupItem.Database) ||
                            items.Contains(CleanupItem.ExportOutput);
            var message = "将删除：" + Environment.NewLine + Environment.NewLine +
                          string.Join(Environment.NewLine, items.Select(i => "· " + CleanupService.GetTitle(i)).ToArray()) +
                          Environment.NewLine + Environment.NewLine +
                          (dangerous ? "⚠ 其中包含已下载的歌曲 / 导出文件 / 曲库，删除后无法恢复。" + Environment.NewLine : string.Empty) +
                          "确定清理吗？";

            if (MessageBox.Show(this, message, "清理", MessageBoxButtons.YesNo,
                    dangerous ? MessageBoxIcon.Warning : MessageBoxIcon.Question) != DialogResult.Yes) return;

            CleanupResult result;
            Cursor = Cursors.WaitCursor;
            try
            {
                result = CleanupHandler(items);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "清理失败：" + ex.Message, "清理", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            CleanedUp = true;

            // 曲库被重置：路径框跟着清空，免得点「确定」时校验说文件不存在。
            if (items.Contains(CleanupItem.Database) && !File.Exists(txtDatabasePath.Text.Trim()))
                txtDatabasePath.Text = string.Empty;

            _cleanupSyncing = true;
            try
            {
                chkCleanAll.Checked = false;
                foreach (var box in _cleanupBoxes.Keys) box.Checked = false;
            }
            finally
            {
                _cleanupSyncing = false;
            }

            UpdateCleanupButton();
            RefreshCleanupSizes();

            MessageBox.Show(this, result == null ? "清理完成。" : result.Summary(), "清理",
                MessageBoxButtons.OK, result != null && result.Errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
    }
}
