namespace KtvDownloader.Forms
{
    partial class SettingsForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        private void InitializeComponent()
        {
            this.grpPaths = new System.Windows.Forms.GroupBox();
            this.btnBrowseFfmpeg = new System.Windows.Forms.Button();
            this.txtFfmpegPath = new System.Windows.Forms.TextBox();
            this.lblFfmpeg = new System.Windows.Forms.Label();
            this.btnBrowseOutput = new System.Windows.Forms.Button();
            this.txtOutputDirectory = new System.Windows.Forms.TextBox();
            this.lblOutput = new System.Windows.Forms.Label();
            this.btnBrowseDatabase = new System.Windows.Forms.Button();
            this.txtDatabasePath = new System.Windows.Forms.TextBox();
            this.lblDatabase = new System.Windows.Forms.Label();
            this.grpDefaults = new System.Windows.Forms.GroupBox();
            this.numConcurrency = new System.Windows.Forms.NumericUpDown();
            this.lblConcurrency = new System.Windows.Forms.Label();
            this.cboPreviewDuration = new System.Windows.Forms.ComboBox();
            this.lblPreviewDuration = new System.Windows.Forms.Label();
            this.chkCleanPreviewCache = new System.Windows.Forms.CheckBox();
            this.chkCleanLogs = new System.Windows.Forms.CheckBox();
            this.chkCleanTempFiles = new System.Windows.Forms.CheckBox();
            this.chkCleanExportOutput = new System.Windows.Forms.CheckBox();
            this.chkCleanClipConfigs = new System.Windows.Forms.CheckBox();
            this.chkCleanDownloads = new System.Windows.Forms.CheckBox();
            this.chkCleanFavorites = new System.Windows.Forms.CheckBox();
            this.chkCleanDatabase = new System.Windows.Forms.CheckBox();
            this.chkCleanSettings = new System.Windows.Forms.CheckBox();
            this.chkCleanAll = new System.Windows.Forms.CheckBox();
            this.grpCleanup = new System.Windows.Forms.GroupBox();
            this.btnCleanup = new System.Windows.Forms.Button();
            this.lblCleanupHint = new System.Windows.Forms.Label();
            this.panelButtons = new System.Windows.Forms.Panel();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnOk = new System.Windows.Forms.Button();
            this.grpPaths.SuspendLayout();
            this.grpDefaults.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numConcurrency)).BeginInit();
            this.grpCleanup.SuspendLayout();
            this.panelButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // grpPaths
            // 
            this.grpPaths.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpPaths.Controls.Add(this.btnBrowseFfmpeg);
            this.grpPaths.Controls.Add(this.txtFfmpegPath);
            this.grpPaths.Controls.Add(this.lblFfmpeg);
            this.grpPaths.Controls.Add(this.btnBrowseOutput);
            this.grpPaths.Controls.Add(this.txtOutputDirectory);
            this.grpPaths.Controls.Add(this.lblOutput);
            this.grpPaths.Controls.Add(this.btnBrowseDatabase);
            this.grpPaths.Controls.Add(this.txtDatabasePath);
            this.grpPaths.Controls.Add(this.lblDatabase);
            this.grpPaths.Location = new System.Drawing.Point(12, 12);
            this.grpPaths.Name = "grpPaths";
            this.grpPaths.Size = new System.Drawing.Size(660, 130);
            this.grpPaths.TabIndex = 0;
            this.grpPaths.TabStop = false;
            this.grpPaths.Text = "路径";
            // 
            // btnBrowseFfmpeg
            // 
            this.btnBrowseFfmpeg.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnBrowseFfmpeg.Location = new System.Drawing.Point(566, 92);
            this.btnBrowseFfmpeg.Name = "btnBrowseFfmpeg";
            this.btnBrowseFfmpeg.Size = new System.Drawing.Size(80, 25);
            this.btnBrowseFfmpeg.TabIndex = 8;
            this.btnBrowseFfmpeg.Text = "浏览...";
            this.btnBrowseFfmpeg.UseVisualStyleBackColor = true;
            this.btnBrowseFfmpeg.Click += new System.EventHandler(this.OnBrowseFfmpegClick);
            // 
            // txtFfmpegPath
            // 
            this.txtFfmpegPath.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtFfmpegPath.Location = new System.Drawing.Point(96, 92);
            this.txtFfmpegPath.Name = "txtFfmpegPath";
            this.txtFfmpegPath.Size = new System.Drawing.Size(460, 24);
            this.txtFfmpegPath.TabIndex = 7;
            // 
            // lblFfmpeg
            // 
            this.lblFfmpeg.AutoSize = true;
            this.lblFfmpeg.Location = new System.Drawing.Point(16, 96);
            this.lblFfmpeg.Name = "lblFfmpeg";
            this.lblFfmpeg.Size = new System.Drawing.Size(56, 16);
            this.lblFfmpeg.TabIndex = 6;
            this.lblFfmpeg.Text = "ffmpeg：";
            // 
            // btnBrowseOutput
            // 
            this.btnBrowseOutput.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnBrowseOutput.Location = new System.Drawing.Point(566, 58);
            this.btnBrowseOutput.Name = "btnBrowseOutput";
            this.btnBrowseOutput.Size = new System.Drawing.Size(80, 25);
            this.btnBrowseOutput.TabIndex = 5;
            this.btnBrowseOutput.Text = "浏览...";
            this.btnBrowseOutput.UseVisualStyleBackColor = true;
            this.btnBrowseOutput.Click += new System.EventHandler(this.OnBrowseOutputClick);
            // 
            // txtOutputDirectory
            // 
            this.txtOutputDirectory.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtOutputDirectory.Location = new System.Drawing.Point(96, 58);
            this.txtOutputDirectory.Name = "txtOutputDirectory";
            this.txtOutputDirectory.Size = new System.Drawing.Size(460, 24);
            this.txtOutputDirectory.TabIndex = 4;
            // 
            // lblOutput
            // 
            this.lblOutput.AutoSize = true;
            this.lblOutput.Location = new System.Drawing.Point(16, 62);
            this.lblOutput.Name = "lblOutput";
            this.lblOutput.Size = new System.Drawing.Size(72, 16);
            this.lblOutput.TabIndex = 3;
            this.lblOutput.Text = "下载目录：";
            // 
            // btnBrowseDatabase
            // 
            this.btnBrowseDatabase.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnBrowseDatabase.Location = new System.Drawing.Point(566, 24);
            this.btnBrowseDatabase.Name = "btnBrowseDatabase";
            this.btnBrowseDatabase.Size = new System.Drawing.Size(80, 25);
            this.btnBrowseDatabase.TabIndex = 2;
            this.btnBrowseDatabase.Text = "浏览...";
            this.btnBrowseDatabase.UseVisualStyleBackColor = true;
            this.btnBrowseDatabase.Click += new System.EventHandler(this.OnBrowseDatabaseClick);
            // 
            // txtDatabasePath
            // 
            this.txtDatabasePath.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtDatabasePath.Location = new System.Drawing.Point(96, 24);
            this.txtDatabasePath.Name = "txtDatabasePath";
            this.txtDatabasePath.Size = new System.Drawing.Size(460, 24);
            this.txtDatabasePath.TabIndex = 1;
            // 
            // lblDatabase
            // 
            this.lblDatabase.AutoSize = true;
            this.lblDatabase.Location = new System.Drawing.Point(16, 28);
            this.lblDatabase.Name = "lblDatabase";
            this.lblDatabase.Size = new System.Drawing.Size(56, 16);
            this.lblDatabase.TabIndex = 0;
            this.lblDatabase.Text = "曲库：";
            // 
            // grpDefaults
            // 
            this.grpDefaults.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpDefaults.Controls.Add(this.cboPreviewDuration);
            this.grpDefaults.Controls.Add(this.lblPreviewDuration);
            this.grpDefaults.Controls.Add(this.numConcurrency);
            this.grpDefaults.Controls.Add(this.lblConcurrency);
            this.grpDefaults.Location = new System.Drawing.Point(12, 150);
            this.grpDefaults.Name = "grpDefaults";
            this.grpDefaults.Size = new System.Drawing.Size(660, 70);
            this.grpDefaults.TabIndex = 1;
            this.grpDefaults.TabStop = false;
            this.grpDefaults.Text = "默认选项（清晰度、音轨、转换格式、每页条数在主界面设置）";
            // 
            // numConcurrency
            // 
            this.numConcurrency.Location = new System.Drawing.Point(132, 26);
            this.numConcurrency.Maximum = new decimal(new int[] { 8, 0, 0, 0});
            this.numConcurrency.Minimum = new decimal(new int[] { 1, 0, 0, 0});
            this.numConcurrency.Name = "numConcurrency";
            this.numConcurrency.Size = new System.Drawing.Size(90, 24);
            this.numConcurrency.TabIndex = 6;
            this.numConcurrency.Value = new decimal(new int[] { 2, 0, 0, 0});
            // 
            // lblConcurrency
            // 
            this.lblConcurrency.AutoSize = true;
            this.lblConcurrency.Location = new System.Drawing.Point(16, 30);
            this.lblConcurrency.Name = "lblConcurrency";
            this.lblConcurrency.Size = new System.Drawing.Size(96, 16);
            this.lblConcurrency.TabIndex = 5;
            this.lblConcurrency.Text = "同时下载数：";
            // 
            // cboPreviewDuration
            // 
            this.cboPreviewDuration.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPreviewDuration.FormattingEnabled = true;
            this.cboPreviewDuration.Location = new System.Drawing.Point(374, 26);
            this.cboPreviewDuration.Name = "cboPreviewDuration";
            this.cboPreviewDuration.Size = new System.Drawing.Size(180, 24);
            this.cboPreviewDuration.TabIndex = 10;
            // 
            // lblPreviewDuration
            // 
            this.lblPreviewDuration.AutoSize = true;
            this.lblPreviewDuration.Location = new System.Drawing.Point(274, 30);
            this.lblPreviewDuration.Name = "lblPreviewDuration";
            this.lblPreviewDuration.Size = new System.Drawing.Size(72, 16);
            this.lblPreviewDuration.TabIndex = 9;
            this.lblPreviewDuration.Text = "预览时长：";
            // 
            // grpCleanup
            // 
            this.grpCleanup.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpCleanup.Controls.Add(this.chkCleanAll);
            this.grpCleanup.Controls.Add(this.chkCleanPreviewCache);
            this.grpCleanup.Controls.Add(this.chkCleanLogs);
            this.grpCleanup.Controls.Add(this.chkCleanTempFiles);
            this.grpCleanup.Controls.Add(this.chkCleanExportOutput);
            this.grpCleanup.Controls.Add(this.chkCleanClipConfigs);
            this.grpCleanup.Controls.Add(this.chkCleanDownloads);
            this.grpCleanup.Controls.Add(this.chkCleanFavorites);
            this.grpCleanup.Controls.Add(this.chkCleanDatabase);
            this.grpCleanup.Controls.Add(this.chkCleanSettings);
            this.grpCleanup.Controls.Add(this.btnCleanup);
            this.grpCleanup.Controls.Add(this.lblCleanupHint);
            this.grpCleanup.Location = new System.Drawing.Point(12, 228);
            this.grpCleanup.Name = "grpCleanup";
            this.grpCleanup.Size = new System.Drawing.Size(660, 196);
            this.grpCleanup.TabStop = false;
            this.grpCleanup.Text = "清理（删除程序产生的文件）";
            // 
            // chkCleanAll
            // 
            this.chkCleanAll.AutoSize = true;
            this.chkCleanAll.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this.chkCleanAll.Location = new System.Drawing.Point(16, 24);
            this.chkCleanAll.Name = "chkCleanAll";
            this.chkCleanAll.Text = "全选";
            this.chkCleanAll.UseVisualStyleBackColor = true;
            this.chkCleanAll.CheckedChanged += new System.EventHandler(this.OnCleanAllChanged);
            // 
            // chkCleanPreviewCache
            // 
            this.chkCleanPreviewCache.AutoSize = true;
            this.chkCleanPreviewCache.Location = new System.Drawing.Point(16, 52);
            this.chkCleanPreviewCache.Name = "chkCleanPreviewCache";
            this.chkCleanPreviewCache.Text = "-";
            this.chkCleanPreviewCache.UseVisualStyleBackColor = true;
            this.chkCleanPreviewCache.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // chkCleanLogs
            // 
            this.chkCleanLogs.AutoSize = true;
            this.chkCleanLogs.Location = new System.Drawing.Point(228, 52);
            this.chkCleanLogs.Name = "chkCleanLogs";
            this.chkCleanLogs.Text = "-";
            this.chkCleanLogs.UseVisualStyleBackColor = true;
            this.chkCleanLogs.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // chkCleanTempFiles
            // 
            this.chkCleanTempFiles.AutoSize = true;
            this.chkCleanTempFiles.Location = new System.Drawing.Point(440, 52);
            this.chkCleanTempFiles.Name = "chkCleanTempFiles";
            this.chkCleanTempFiles.Text = "-";
            this.chkCleanTempFiles.UseVisualStyleBackColor = true;
            this.chkCleanTempFiles.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // chkCleanExportOutput
            // 
            this.chkCleanExportOutput.AutoSize = true;
            this.chkCleanExportOutput.Location = new System.Drawing.Point(16, 80);
            this.chkCleanExportOutput.Name = "chkCleanExportOutput";
            this.chkCleanExportOutput.Text = "-";
            this.chkCleanExportOutput.UseVisualStyleBackColor = true;
            this.chkCleanExportOutput.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // chkCleanClipConfigs
            // 
            this.chkCleanClipConfigs.AutoSize = true;
            this.chkCleanClipConfigs.Location = new System.Drawing.Point(228, 80);
            this.chkCleanClipConfigs.Name = "chkCleanClipConfigs";
            this.chkCleanClipConfigs.Text = "-";
            this.chkCleanClipConfigs.UseVisualStyleBackColor = true;
            this.chkCleanClipConfigs.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // chkCleanDownloads
            // 
            this.chkCleanDownloads.AutoSize = true;
            this.chkCleanDownloads.Location = new System.Drawing.Point(440, 80);
            this.chkCleanDownloads.Name = "chkCleanDownloads";
            this.chkCleanDownloads.Text = "-";
            this.chkCleanDownloads.UseVisualStyleBackColor = true;
            this.chkCleanDownloads.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // chkCleanFavorites
            // 
            this.chkCleanFavorites.AutoSize = true;
            this.chkCleanFavorites.Location = new System.Drawing.Point(16, 108);
            this.chkCleanFavorites.Name = "chkCleanFavorites";
            this.chkCleanFavorites.Text = "-";
            this.chkCleanFavorites.UseVisualStyleBackColor = true;
            this.chkCleanFavorites.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // chkCleanDatabase
            // 
            this.chkCleanDatabase.AutoSize = true;
            this.chkCleanDatabase.Location = new System.Drawing.Point(228, 108);
            this.chkCleanDatabase.Name = "chkCleanDatabase";
            this.chkCleanDatabase.Text = "-";
            this.chkCleanDatabase.UseVisualStyleBackColor = true;
            this.chkCleanDatabase.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // chkCleanSettings
            // 
            this.chkCleanSettings.AutoSize = true;
            this.chkCleanSettings.Location = new System.Drawing.Point(440, 108);
            this.chkCleanSettings.Name = "chkCleanSettings";
            this.chkCleanSettings.Text = "-";
            this.chkCleanSettings.UseVisualStyleBackColor = true;
            this.chkCleanSettings.CheckedChanged += new System.EventHandler(this.OnCleanItemChanged);
            // 
            // lblCleanupHint
            // 
            this.lblCleanupHint.ForeColor = System.Drawing.Color.Gray;
            this.lblCleanupHint.Location = new System.Drawing.Point(16, 140);
            this.lblCleanupHint.Name = "lblCleanupHint";
            this.lblCleanupHint.Size = new System.Drawing.Size(500, 44);
            this.lblCleanupHint.Text = "勾选要清理的项目。「曲库重置」后需重新下载曲库；「已下载的歌曲」会删除下载目录里的视频/音频。";
            // 
            // btnCleanup
            // 
            this.btnCleanup.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnCleanup.Enabled = false;
            this.btnCleanup.Location = new System.Drawing.Point(542, 146);
            this.btnCleanup.Name = "btnCleanup";
            this.btnCleanup.Size = new System.Drawing.Size(104, 30);
            this.btnCleanup.Text = "清理选中项";
            this.btnCleanup.UseVisualStyleBackColor = true;
            this.btnCleanup.Click += new System.EventHandler(this.OnCleanupClick);
            // 
            // panelButtons
            // 
            this.panelButtons.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelButtons.Controls.Add(this.btnCancel);
            this.panelButtons.Controls.Add(this.btnOk);
            this.panelButtons.Location = new System.Drawing.Point(12, 432);
            this.panelButtons.Name = "panelButtons";
            this.panelButtons.Size = new System.Drawing.Size(660, 44);
            this.panelButtons.TabIndex = 2;
            // 
            // btnCancel
            // 
            this.btnCancel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Location = new System.Drawing.Point(566, 8);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(88, 28);
            this.btnCancel.TabIndex = 1;
            this.btnCancel.Text = "取消";
            this.btnCancel.UseVisualStyleBackColor = true;
            // 
            // btnOk
            // 
            this.btnOk.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnOk.Location = new System.Drawing.Point(470, 8);
            this.btnOk.Name = "btnOk";
            this.btnOk.Size = new System.Drawing.Size(88, 28);
            this.btnOk.TabIndex = 0;
            this.btnOk.Text = "确定";
            this.btnOk.UseVisualStyleBackColor = true;
            this.btnOk.Click += new System.EventHandler(this.OnOkClick);
            // 
            // SettingsForm
            // 
            this.AcceptButton = this.btnOk;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(684, 485);
            this.Controls.Add(this.panelButtons);
            this.Controls.Add(this.grpCleanup);
            this.Controls.Add(this.grpDefaults);
            this.Controls.Add(this.grpPaths);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SettingsForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "设置";
            this.grpPaths.ResumeLayout(false);
            this.grpPaths.PerformLayout();
            this.grpDefaults.ResumeLayout(false);
            this.grpDefaults.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numConcurrency)).EndInit();
            this.grpCleanup.ResumeLayout(false);
            this.grpCleanup.PerformLayout();
            this.panelButtons.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.GroupBox grpPaths;
        private System.Windows.Forms.Button btnBrowseFfmpeg;
        private System.Windows.Forms.TextBox txtFfmpegPath;
        private System.Windows.Forms.Label lblFfmpeg;
        private System.Windows.Forms.Button btnBrowseOutput;
        private System.Windows.Forms.TextBox txtOutputDirectory;
        private System.Windows.Forms.Label lblOutput;
        private System.Windows.Forms.Button btnBrowseDatabase;
        private System.Windows.Forms.TextBox txtDatabasePath;
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.GroupBox grpDefaults;
        private System.Windows.Forms.NumericUpDown numConcurrency;
        private System.Windows.Forms.Label lblConcurrency;
        private System.Windows.Forms.ComboBox cboPreviewDuration;
        private System.Windows.Forms.Label lblPreviewDuration;
        private System.Windows.Forms.CheckBox chkCleanPreviewCache;
        private System.Windows.Forms.CheckBox chkCleanLogs;
        private System.Windows.Forms.CheckBox chkCleanTempFiles;
        private System.Windows.Forms.CheckBox chkCleanExportOutput;
        private System.Windows.Forms.CheckBox chkCleanClipConfigs;
        private System.Windows.Forms.CheckBox chkCleanDownloads;
        private System.Windows.Forms.CheckBox chkCleanFavorites;
        private System.Windows.Forms.CheckBox chkCleanDatabase;
        private System.Windows.Forms.CheckBox chkCleanSettings;
        private System.Windows.Forms.GroupBox grpCleanup;
        private System.Windows.Forms.CheckBox chkCleanAll;
        private System.Windows.Forms.Button btnCleanup;
        private System.Windows.Forms.Label lblCleanupHint;
        private System.Windows.Forms.Panel panelButtons;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnOk;
    }
}
