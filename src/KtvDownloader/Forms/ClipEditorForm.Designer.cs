using System.Drawing;
using System.Windows.Forms;
using KtvDownloader.Controls;

namespace KtvDownloader.Forms
{
    partial class ClipEditorForm
    {
        private OverlayDesignSurface _surface;
        private System.Windows.Forms.Label lblFadeInTitle;
        private System.Windows.Forms.NumericUpDown _numFadeIn;
        private System.Windows.Forms.Label lblFadeInUnit;
        private System.Windows.Forms.Label lblFadeOutTitle;
        private System.Windows.Forms.NumericUpDown _numFadeOut;
        private System.Windows.Forms.Label lblFadeOutUnit;
        private System.Windows.Forms.Label lblAnimationHint;
        private Label lblTemplateTitle;
        private ComboBox _cboTemplate;
        private Button _btnSaveTemplate;
        private Button _btnUndo;
        private Button _btnRedo;
        private Button _btnAlignLeft;
        private Button _btnAlignRight;
        private Button _btnAlignTop;
        private Button _btnAlignBottom;
        private Button _btnDistributeH;
        private Button _btnDistributeV;
        private Panel _pnlArrange;
        private Label lblAlignTarget;
        private ComboBox _cboAlignTarget;
        private Label _lblSelectionCount;
        private ToolTip _tipArrange;
        private Button _btnAddMask;
        private Label lblAspectTitle;
        private ComboBox _cboAspect;
        private Label lblFitTitle;
        private ComboBox _cboFit;
        private Label lblResolutionTitle;
        private ComboBox _cboResolution;
        private Label _lblFrameInfo;
        private Label lblFrameSection;
        private Label lblEncodeSection;
        private Button _btnExport;
        private Button _btnBatchExport;
        private Label _lblExportHint;
        private Panel _pnlLibrary;
        private Label lblLibraryTitle;
        private TextBox _txtLibrarySearch;
        private ListView _lstLibrary;
        private ColumnHeader _colLibraryName;
        private ColumnHeader _colLibrarySize;
        private ColumnHeader _colLibraryStatus;
        private Label _lblLibraryCount;
        private Button _btnLibraryRefresh;
        private Panel _pnlPreview;
        private Panel _pnlStage;
        private TabControl _tabs;
        private TabPage _tabOverlay;
        private TabPage _tabExport;
        private Label lblExportTitle;
        private Panel _pnlBottom;
        private Panel _playbackHost;
        private Button _btnPreviewPlay;
        private Button _btnPreviewStop;
        private TrackBar _trackPreview;
        private Label _lblPreviewTime;
        private CheckBox _chkShowAllWindows;
        private ComboBox _cboEncoder;
        private Label _lblEncoderHint;
        private ComboBox _cboPreset;
        private NumericUpDown _numCrf;
        private Button _btnSample;
        private Label _lblSampleResult;
        private ListBox _lstElements;
        private Button _btnAddImage;
        private Button _btnAddText;
        private Button _btnDelete;
        private Button _btnUp;
        private Button _btnDown;
        private Label _lblElementSummary;
        private Button _btnOk;
        private Button _btnCancel;
        private Label lblEncoderTitle;
        private Label lblPresetTitle;
        private Label lblCrfTitle;
        private Label lblCrfHint;
        private Label lblElementsTitle;

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this._playbackHost = new System.Windows.Forms.Panel();
            this._btnPreviewPlay = new System.Windows.Forms.Button();
            this._btnPreviewStop = new System.Windows.Forms.Button();
            this._trackPreview = new System.Windows.Forms.TrackBar();
            this._lblPreviewTime = new System.Windows.Forms.Label();
            this._chkShowAllWindows = new System.Windows.Forms.CheckBox();
            this.lblEncoderTitle = new System.Windows.Forms.Label();
            this._cboEncoder = new System.Windows.Forms.ComboBox();
            this.lblPresetTitle = new System.Windows.Forms.Label();
            this._cboPreset = new System.Windows.Forms.ComboBox();
            this.lblCrfTitle = new System.Windows.Forms.Label();
            this._numCrf = new System.Windows.Forms.NumericUpDown();
            this.lblCrfHint = new System.Windows.Forms.Label();
            this._btnSample = new System.Windows.Forms.Button();
            this._lblSampleResult = new System.Windows.Forms.Label();
            this._lblEncoderHint = new System.Windows.Forms.Label();
            this.lblElementsTitle = new System.Windows.Forms.Label();
            this._lstElements = new System.Windows.Forms.ListBox();
            this._btnAddImage = new System.Windows.Forms.Button();
            this._btnAddText = new System.Windows.Forms.Button();
            this._btnDelete = new System.Windows.Forms.Button();
            this._btnUp = new System.Windows.Forms.Button();
            this._btnDown = new System.Windows.Forms.Button();
            this._lblElementSummary = new System.Windows.Forms.Label();
            this._btnOk = new System.Windows.Forms.Button();
            this._btnCancel = new System.Windows.Forms.Button();
            this.lblTemplateTitle = new System.Windows.Forms.Label();
            this._cboTemplate = new System.Windows.Forms.ComboBox();
            this._btnSaveTemplate = new System.Windows.Forms.Button();
            this._btnUndo = new System.Windows.Forms.Button();
            this._btnRedo = new System.Windows.Forms.Button();
            this._btnAlignLeft = new System.Windows.Forms.Button();
            this._btnAlignRight = new System.Windows.Forms.Button();
            this._btnAlignTop = new System.Windows.Forms.Button();
            this._btnAlignBottom = new System.Windows.Forms.Button();
            this._btnDistributeH = new System.Windows.Forms.Button();
            this._btnDistributeV = new System.Windows.Forms.Button();
            this._pnlArrange = new System.Windows.Forms.Panel();
            this.lblAlignTarget = new System.Windows.Forms.Label();
            this._cboAlignTarget = new System.Windows.Forms.ComboBox();
            this._lblSelectionCount = new System.Windows.Forms.Label();
            this._tipArrange = new System.Windows.Forms.ToolTip(this.components);
            this._btnAddMask = new System.Windows.Forms.Button();
            this.lblAspectTitle = new System.Windows.Forms.Label();
            this._cboAspect = new System.Windows.Forms.ComboBox();
            this.lblFitTitle = new System.Windows.Forms.Label();
            this._cboFit = new System.Windows.Forms.ComboBox();
            this.lblResolutionTitle = new System.Windows.Forms.Label();
            this._cboResolution = new System.Windows.Forms.ComboBox();
            this._lblFrameInfo = new System.Windows.Forms.Label();
            this.lblFrameSection = new System.Windows.Forms.Label();
            this.lblEncodeSection = new System.Windows.Forms.Label();
            this._btnExport = new System.Windows.Forms.Button();
            this._btnBatchExport = new System.Windows.Forms.Button();
            this._lblExportHint = new System.Windows.Forms.Label();
            this._pnlLibrary = new System.Windows.Forms.Panel();
            this.lblLibraryTitle = new System.Windows.Forms.Label();
            this._txtLibrarySearch = new System.Windows.Forms.TextBox();
            this._lstLibrary = new System.Windows.Forms.ListView();
            this._colLibraryName = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this._colLibrarySize = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this._colLibraryStatus = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this._lblLibraryCount = new System.Windows.Forms.Label();
            this._btnLibraryRefresh = new System.Windows.Forms.Button();
            this._pnlPreview = new System.Windows.Forms.Panel();
            this._pnlStage = new System.Windows.Forms.Panel();
            this._tabs = new System.Windows.Forms.TabControl();
            this._tabOverlay = new System.Windows.Forms.TabPage();
            this._tabExport = new System.Windows.Forms.TabPage();
            this.lblExportTitle = new System.Windows.Forms.Label();
            this._pnlBottom = new System.Windows.Forms.Panel();
            this._tabElementProps = new System.Windows.Forms.TabControl();
            this._tabPagePosition = new System.Windows.Forms.TabPage();
            this._tabPageTime = new System.Windows.Forms.TabPage();
            this._chkVisible = new System.Windows.Forms.CheckBox();
            this.lblAnchorTitle = new System.Windows.Forms.Label();
            this._cboAnchor = new System.Windows.Forms.ComboBox();
            this.lblMarginTitle = new System.Windows.Forms.Label();
            this._numMarginX = new System.Windows.Forms.NumericUpDown();
            this.lblPositionTitle = new System.Windows.Forms.Label();
            this._numMarginY = new System.Windows.Forms.NumericUpDown();
            this.lblTimeFrom = new System.Windows.Forms.Label();
            this.lblSecTime = new System.Windows.Forms.Label();
            this._chkTimeWindow = new System.Windows.Forms.CheckBox();
            this._numStart = new System.Windows.Forms.NumericUpDown();
            this.lblTimeTo = new System.Windows.Forms.Label();
            this._numEnd = new System.Windows.Forms.NumericUpDown();
            this._btnMarkStart = new System.Windows.Forms.Button();
            this._btnMarkEnd = new System.Windows.Forms.Button();
            this._tabPageText = new System.Windows.Forms.TabPage();
            this._tabPageImage = new System.Windows.Forms.TabPage();
            this.lblImagePathTitle = new System.Windows.Forms.Label();
            this._txtImagePath = new System.Windows.Forms.TextBox();
            this._btnBrowseImage = new System.Windows.Forms.Button();
            this.lblImageWidthTitle = new System.Windows.Forms.Label();
            this._numRelativeWidth = new System.Windows.Forms.NumericUpDown();
            this.lblImageOpacityTitle = new System.Windows.Forms.Label();
            this._numOpacity = new System.Windows.Forms.NumericUpDown();
            this.lblImageHint = new System.Windows.Forms.Label();
            this._surface = new KtvDownloader.Controls.OverlayDesignSurface();
            this.lblFadeInTitle = new System.Windows.Forms.Label();
            this._numFadeIn = new System.Windows.Forms.NumericUpDown();
            this.lblFadeInUnit = new System.Windows.Forms.Label();
            this.lblFadeOutTitle = new System.Windows.Forms.Label();
            this._numFadeOut = new System.Windows.Forms.NumericUpDown();
            this.lblFadeOutUnit = new System.Windows.Forms.Label();
            this.lblAnimationHint = new System.Windows.Forms.Label();
            this._colLibraryName = new System.Windows.Forms.ColumnHeader();
            this._colLibrarySize = new System.Windows.Forms.ColumnHeader();
            this._colLibraryStatus = new System.Windows.Forms.ColumnHeader();
            this._pnlText = new System.Windows.Forms.Panel();
            this.lblTextPresetTitle = new System.Windows.Forms.Label();
            this._cboTextPreset = new System.Windows.Forms.ComboBox();
            this.lblTextTitle = new System.Windows.Forms.Label();
            this._txtText = new System.Windows.Forms.TextBox();
            this.lblFontTitle = new System.Windows.Forms.Label();
            this._cboFontFamily = new System.Windows.Forms.ComboBox();
            this.lblFontSizeTitle = new System.Windows.Forms.Label();
            this._numFontSize = new System.Windows.Forms.NumericUpDown();
            this.lblFontHint = new System.Windows.Forms.Label();
            this._btnFillColor = new System.Windows.Forms.Button();
            this._btnBorderColor = new System.Windows.Forms.Button();
            this.lblBorderWidthTitle = new System.Windows.Forms.Label();
            this._numBorderWidth = new System.Windows.Forms.NumericUpDown();
            this._chkShadow = new System.Windows.Forms.CheckBox();
            this._tabPageMask = new System.Windows.Forms.TabPage();
            this._pnlMask = new System.Windows.Forms.Panel();
            this.lblMaskWidthTitle = new System.Windows.Forms.Label();
            this._numMaskWidth = new System.Windows.Forms.NumericUpDown();
            this.lblMaskHeightTitle = new System.Windows.Forms.Label();
            this._numMaskHeight = new System.Windows.Forms.NumericUpDown();
            this.lblMaskOpacityTitle = new System.Windows.Forms.Label();
            this._numMaskOpacity = new System.Windows.Forms.NumericUpDown();
            this.lblMaskColorTitle = new System.Windows.Forms.Label();
            this._btnMaskColor = new System.Windows.Forms.Button();
            this.lblMaskHint = new System.Windows.Forms.Label();
            this._chkRepeat = new System.Windows.Forms.CheckBox();
            this.lblRepeatEvery = new System.Windows.Forms.Label();
            this._numRepeatInterval = new System.Windows.Forms.NumericUpDown();
            this.lblRepeatStay = new System.Windows.Forms.Label();
            this._numRepeatStay = new System.Windows.Forms.NumericUpDown();
            this._tabPageAnimation = new System.Windows.Forms.TabPage();
            ((System.ComponentModel.ISupportInitialize)(this._trackPreview)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numCrf)).BeginInit();
            this._pnlArrange.SuspendLayout();
            this._pnlLibrary.SuspendLayout();
            this._pnlPreview.SuspendLayout();
            this._pnlStage.SuspendLayout();
            this._tabs.SuspendLayout();
            this._tabOverlay.SuspendLayout();
            this._tabExport.SuspendLayout();
            this._pnlBottom.SuspendLayout();
            this._tabElementProps.SuspendLayout();
            this._tabPagePosition.SuspendLayout();
            this._tabPageTime.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numMarginX)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numMarginY)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numStart)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numEnd)).BeginInit();
            this._tabPageText.SuspendLayout();
            this._tabPageImage.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numRelativeWidth)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numOpacity)).BeginInit();
            this._pnlText.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numFontSize)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numBorderWidth)).BeginInit();
            this._tabPageMask.SuspendLayout();
            this._pnlMask.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numMaskWidth)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numMaskHeight)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numMaskOpacity)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numRepeatInterval)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numRepeatStay)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numFadeIn)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._numFadeOut)).BeginInit();
            this.SuspendLayout();
            // 
            // _playbackHost
            // 
            this._playbackHost.BackColor = System.Drawing.Color.Black;
            this._playbackHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._playbackHost.Location = new System.Drawing.Point(0, 0);
            this._playbackHost.Name = "_playbackHost";
            this._playbackHost.Size = new System.Drawing.Size(568, 528);
            this._playbackHost.TabIndex = 0;
            this._playbackHost.Visible = false;
            // 
            // _btnPreviewPlay
            // 
            this._btnPreviewPlay.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this._btnPreviewPlay.Enabled = false;
            this._btnPreviewPlay.Location = new System.Drawing.Point(6, 604);
            this._btnPreviewPlay.Name = "_btnPreviewPlay";
            this._btnPreviewPlay.Size = new System.Drawing.Size(72, 26);
            this._btnPreviewPlay.TabIndex = 1;
            this._btnPreviewPlay.Text = "播放";
            this._btnPreviewPlay.UseVisualStyleBackColor = true;
            this._btnPreviewPlay.Click += new System.EventHandler(this.OnPreviewPlayClick);
            // 
            // _btnPreviewStop
            // 
            this._btnPreviewStop.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this._btnPreviewStop.Enabled = false;
            this._btnPreviewStop.Location = new System.Drawing.Point(84, 604);
            this._btnPreviewStop.Name = "_btnPreviewStop";
            this._btnPreviewStop.Size = new System.Drawing.Size(50, 26);
            this._btnPreviewStop.TabIndex = 2;
            this._btnPreviewStop.Text = "停止";
            this._btnPreviewStop.UseVisualStyleBackColor = true;
            this._btnPreviewStop.Click += new System.EventHandler(this.OnPreviewStopClick);
            // 
            // _trackPreview
            // 
            this._trackPreview.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this._trackPreview.AutoSize = false;
            this._trackPreview.Enabled = false;
            this._trackPreview.Location = new System.Drawing.Point(140, 600);
            this._trackPreview.Maximum = 1000;
            this._trackPreview.Name = "_trackPreview";
            this._trackPreview.Size = new System.Drawing.Size(340, 30);
            this._trackPreview.TabIndex = 1;
            this._trackPreview.TickStyle = System.Windows.Forms.TickStyle.None;
            this._trackPreview.Scroll += new System.EventHandler(this.OnPreviewSeekScroll);
            this._trackPreview.MouseDown += new System.Windows.Forms.MouseEventHandler(this.OnPreviewSeekMouseDown);
            this._trackPreview.MouseUp += new System.Windows.Forms.MouseEventHandler(this.OnPreviewSeekMouseUp);
            // 
            // _lblPreviewTime
            // 
            this._lblPreviewTime.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this._lblPreviewTime.Location = new System.Drawing.Point(484, 606);
            this._lblPreviewTime.Name = "_lblPreviewTime";
            this._lblPreviewTime.Size = new System.Drawing.Size(90, 20);
            this._lblPreviewTime.TabIndex = 4;
            this._lblPreviewTime.Text = "00:00 / 00:00";
            this._lblPreviewTime.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // _chkShowAllWindows
            // 
            this._chkShowAllWindows.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this._chkShowAllWindows.Checked = true;
            this._chkShowAllWindows.CheckState = System.Windows.Forms.CheckState.Checked;
            this._chkShowAllWindows.Location = new System.Drawing.Point(6, 576);
            this._chkShowAllWindows.Name = "_chkShowAllWindows";
            this._chkShowAllWindows.Size = new System.Drawing.Size(152, 22);
            this._chkShowAllWindows.TabIndex = 9;
            this._chkShowAllWindows.Text = "画布显示全部时间段";
            this._chkShowAllWindows.CheckedChanged += new System.EventHandler(this.OnShowAllWindowsChanged);
            // 
            // lblEncoderTitle
            // 
            this.lblEncoderTitle.Location = new System.Drawing.Point(8, 214);
            this.lblEncoderTitle.Name = "lblEncoderTitle";
            this.lblEncoderTitle.Size = new System.Drawing.Size(76, 20);
            this.lblEncoderTitle.TabIndex = 10;
            this.lblEncoderTitle.Text = "视频编码器";
            // 
            // _cboEncoder
            // 
            this._cboEncoder.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cboEncoder.Location = new System.Drawing.Point(90, 210);
            this._cboEncoder.Name = "_cboEncoder";
            this._cboEncoder.Size = new System.Drawing.Size(200, 25);
            this._cboEncoder.TabIndex = 1;
            this._cboEncoder.SelectedIndexChanged += new System.EventHandler(this.OnGlobalChanged);
            // 
            // lblPresetTitle
            // 
            this.lblPresetTitle.Location = new System.Drawing.Point(8, 248);
            this.lblPresetTitle.Name = "lblPresetTitle";
            this.lblPresetTitle.Size = new System.Drawing.Size(50, 20);
            this.lblPresetTitle.TabIndex = 11;
            this.lblPresetTitle.Text = "速度档";
            // 
            // _cboPreset
            // 
            this._cboPreset.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cboPreset.Location = new System.Drawing.Point(90, 244);
            this._cboPreset.Name = "_cboPreset";
            this._cboPreset.Size = new System.Drawing.Size(120, 25);
            this._cboPreset.TabIndex = 2;
            this._cboPreset.SelectedIndexChanged += new System.EventHandler(this.OnGlobalChanged);
            // 
            // lblCrfTitle
            // 
            this.lblCrfTitle.Location = new System.Drawing.Point(8, 282);
            this.lblCrfTitle.Name = "lblCrfTitle";
            this.lblCrfTitle.Size = new System.Drawing.Size(62, 20);
            this.lblCrfTitle.TabIndex = 12;
            this.lblCrfTitle.Text = "质量 CRF";
            // 
            // _numCrf
            // 
            this._numCrf.Location = new System.Drawing.Point(90, 278);
            this._numCrf.Maximum = new decimal(new int[] {
            51,
            0,
            0,
            0});
            this._numCrf.Name = "_numCrf";
            this._numCrf.Size = new System.Drawing.Size(60, 23);
            this._numCrf.TabIndex = 3;
            this._numCrf.ValueChanged += new System.EventHandler(this.OnGlobalChanged);
            // 
            // lblCrfHint
            // 
            this.lblCrfHint.Location = new System.Drawing.Point(8, 310);
            this.lblCrfHint.Name = "lblCrfHint";
            this.lblCrfHint.Size = new System.Drawing.Size(350, 40);
            this.lblCrfHint.TabIndex = 13;
            this.lblCrfHint.Text = "（CRF 越小画质越好、文件越大；20 在 KTV 场景肉眼无损）";
            // 
            // _btnSample
            // 
            this._btnSample.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._btnSample.Location = new System.Drawing.Point(984, 11);
            this._btnSample.Name = "_btnSample";
            this._btnSample.Size = new System.Drawing.Size(110, 26);
            this._btnSample.TabIndex = 14;
            this._btnSample.Text = "试烧样片…";
            this._btnSample.UseVisualStyleBackColor = true;
            this._btnSample.Click += new System.EventHandler(this.OnSampleClick);
            // 
            // _lblSampleResult
            // 
            this._lblSampleResult.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this._lblSampleResult.ForeColor = System.Drawing.Color.Gray;
            this._lblSampleResult.Location = new System.Drawing.Point(6, 640);
            this._lblSampleResult.Name = "_lblSampleResult";
            this._lblSampleResult.Size = new System.Drawing.Size(568, 20);
            this._lblSampleResult.TabIndex = 15;
            // 
            // _lblEncoderHint
            // 
            this._lblEncoderHint.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this._lblEncoderHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(110)))), ((int)(((byte)(60)))));
            this._lblEncoderHint.Location = new System.Drawing.Point(6, 662);
            this._lblEncoderHint.Name = "_lblEncoderHint";
            this._lblEncoderHint.Size = new System.Drawing.Size(568, 20);
            this._lblEncoderHint.TabIndex = 17;
            // 
            // lblElementsTitle
            // 
            this.lblElementsTitle.Location = new System.Drawing.Point(8, 44);
            this.lblElementsTitle.Name = "lblElementsTitle";
            this.lblElementsTitle.Size = new System.Drawing.Size(350, 20);
            this.lblElementsTitle.TabIndex = 19;
            this.lblElementsTitle.Text = "元素（后面的盖在前面的上面）";
            // 
            // _lstElements
            // 
            this._lstElements.HorizontalScrollbar = true;
            this._lstElements.IntegralHeight = false;
            this._lstElements.ItemHeight = 17;
            this._lstElements.Location = new System.Drawing.Point(8, 66);
            this._lstElements.Name = "_lstElements";
            this._lstElements.SelectionMode = System.Windows.Forms.SelectionMode.MultiExtended;
            this._lstElements.Size = new System.Drawing.Size(350, 110);
            this._lstElements.TabIndex = 4;
            this._lstElements.SelectedIndexChanged += new System.EventHandler(this.OnListSelectionChanged);
            // 
            // _btnAddImage
            // 
            this._btnAddImage.Location = new System.Drawing.Point(8, 182);
            this._btnAddImage.Name = "_btnAddImage";
            this._btnAddImage.Size = new System.Drawing.Size(56, 26);
            this._btnAddImage.TabIndex = 20;
            this._btnAddImage.Text = "加图片";
            this._btnAddImage.UseVisualStyleBackColor = true;
            this._btnAddImage.Click += new System.EventHandler(this.OnAddImage);
            // 
            // _btnAddText
            // 
            this._btnAddText.Location = new System.Drawing.Point(66, 182);
            this._btnAddText.Name = "_btnAddText";
            this._btnAddText.Size = new System.Drawing.Size(56, 26);
            this._btnAddText.TabIndex = 21;
            this._btnAddText.Text = "加文字";
            this._btnAddText.UseVisualStyleBackColor = true;
            this._btnAddText.Click += new System.EventHandler(this.OnAddText);
            // 
            // _btnDelete
            // 
            this._btnDelete.Location = new System.Drawing.Point(182, 182);
            this._btnDelete.Name = "_btnDelete";
            this._btnDelete.Size = new System.Drawing.Size(52, 26);
            this._btnDelete.TabIndex = 22;
            this._btnDelete.Text = "删除";
            this._btnDelete.UseVisualStyleBackColor = true;
            this._btnDelete.Click += new System.EventHandler(this.OnDeleteElement);
            // 
            // _btnUp
            // 
            this._btnUp.Location = new System.Drawing.Point(238, 182);
            this._btnUp.Name = "_btnUp";
            this._btnUp.Size = new System.Drawing.Size(56, 26);
            this._btnUp.TabIndex = 23;
            this._btnUp.Text = "上移";
            this._btnUp.UseVisualStyleBackColor = true;
            this._btnUp.Click += new System.EventHandler(this.OnMoveUp);
            // 
            // _btnDown
            // 
            this._btnDown.Location = new System.Drawing.Point(296, 182);
            this._btnDown.Name = "_btnDown";
            this._btnDown.Size = new System.Drawing.Size(56, 26);
            this._btnDown.TabIndex = 24;
            this._btnDown.Text = "下移";
            this._btnDown.UseVisualStyleBackColor = true;
            this._btnDown.Click += new System.EventHandler(this.OnMoveDown);
            // 
            // _lblElementSummary
            // 
            this._lblElementSummary.ForeColor = System.Drawing.Color.DimGray;
            this._lblElementSummary.Location = new System.Drawing.Point(8, 214);
            this._lblElementSummary.Name = "_lblElementSummary";
            this._lblElementSummary.Size = new System.Drawing.Size(350, 20);
            this._lblElementSummary.TabIndex = 25;
            // 
            // _btnOk
            // 
            this._btnOk.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._btnOk.Location = new System.Drawing.Point(1100, 11);
            this._btnOk.Name = "_btnOk";
            this._btnOk.Size = new System.Drawing.Size(90, 26);
            this._btnOk.TabIndex = 37;
            this._btnOk.Text = "保存选中";
            this._btnOk.UseVisualStyleBackColor = true;
            this._btnOk.Click += new System.EventHandler(this.OnSaveSelectedClick);
            // 
            // _btnCancel
            // 
            this._btnCancel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this._btnCancel.Location = new System.Drawing.Point(1186, 11);
            this._btnCancel.Name = "_btnCancel";
            this._btnCancel.Size = new System.Drawing.Size(80, 26);
            this._btnCancel.TabIndex = 38;
            this._btnCancel.Text = "关闭";
            this._btnCancel.UseVisualStyleBackColor = true;
            // 
            // lblTemplateTitle
            // 
            this.lblTemplateTitle.AutoSize = true;
            this.lblTemplateTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblTemplateTitle.Location = new System.Drawing.Point(8, 12);
            this.lblTemplateTitle.Name = "lblTemplateTitle";
            this.lblTemplateTitle.Size = new System.Drawing.Size(32, 17);
            this.lblTemplateTitle.TabIndex = 0;
            this.lblTemplateTitle.Text = "模板";
            // 
            // _cboTemplate
            // 
            this._cboTemplate.Location = new System.Drawing.Point(48, 8);
            this._cboTemplate.MaxLength = 40;
            this._cboTemplate.Name = "_cboTemplate";
            this._cboTemplate.Size = new System.Drawing.Size(228, 25);
            this._cboTemplate.TabIndex = 1;
            // 
            // _btnSaveTemplate
            // 
            this._btnSaveTemplate.Location = new System.Drawing.Point(282, 7);
            this._btnSaveTemplate.Name = "_btnSaveTemplate";
            this._btnSaveTemplate.Size = new System.Drawing.Size(76, 26);
            this._btnSaveTemplate.TabIndex = 2;
            this._btnSaveTemplate.Text = "保存模板";
            this._btnSaveTemplate.UseVisualStyleBackColor = true;
            this._btnSaveTemplate.Click += new System.EventHandler(this.OnSaveTemplateClick);
            // 
            // _btnUndo
            // 
            this._btnUndo.Enabled = false;
            this._btnUndo.Location = new System.Drawing.Point(0, 3);
            this._btnUndo.Name = "_btnUndo";
            this._btnUndo.Size = new System.Drawing.Size(40, 26);
            this._btnUndo.TabIndex = 0;
            this._btnUndo.Text = "撤销";
            this._btnUndo.UseVisualStyleBackColor = true;
            this._btnUndo.Click += new System.EventHandler(this.OnUndoClick);
            // 
            // _btnRedo
            // 
            this._btnRedo.Enabled = false;
            this._btnRedo.Location = new System.Drawing.Point(42, 3);
            this._btnRedo.Name = "_btnRedo";
            this._btnRedo.Size = new System.Drawing.Size(40, 26);
            this._btnRedo.TabIndex = 1;
            this._btnRedo.Text = "重做";
            this._btnRedo.UseVisualStyleBackColor = true;
            this._btnRedo.Click += new System.EventHandler(this.OnRedoClick);
            // 
            // _btnAlignLeft
            // 
            this._btnAlignLeft.Enabled = false;
            this._btnAlignLeft.Location = new System.Drawing.Point(90, 3);
            this._btnAlignLeft.Name = "_btnAlignLeft";
            this._btnAlignLeft.Size = new System.Drawing.Size(56, 26);
            this._btnAlignLeft.TabIndex = 2;
            this._btnAlignLeft.Text = "左对齐";
            this._btnAlignLeft.UseVisualStyleBackColor = true;
            this._btnAlignLeft.Click += new System.EventHandler(this.OnAlignLeftClick);
            // 
            // _btnAlignRight
            // 
            this._btnAlignRight.Enabled = false;
            this._btnAlignRight.Location = new System.Drawing.Point(148, 3);
            this._btnAlignRight.Name = "_btnAlignRight";
            this._btnAlignRight.Size = new System.Drawing.Size(56, 26);
            this._btnAlignRight.TabIndex = 3;
            this._btnAlignRight.Text = "右对齐";
            this._btnAlignRight.UseVisualStyleBackColor = true;
            this._btnAlignRight.Click += new System.EventHandler(this.OnAlignRightClick);
            // 
            // _btnAlignTop
            // 
            this._btnAlignTop.Enabled = false;
            this._btnAlignTop.Location = new System.Drawing.Point(206, 3);
            this._btnAlignTop.Name = "_btnAlignTop";
            this._btnAlignTop.Size = new System.Drawing.Size(56, 26);
            this._btnAlignTop.TabIndex = 4;
            this._btnAlignTop.Text = "顶对齐";
            this._btnAlignTop.UseVisualStyleBackColor = true;
            this._btnAlignTop.Click += new System.EventHandler(this.OnAlignTopClick);
            // 
            // _btnAlignBottom
            // 
            this._btnAlignBottom.Enabled = false;
            this._btnAlignBottom.Location = new System.Drawing.Point(264, 3);
            this._btnAlignBottom.Name = "_btnAlignBottom";
            this._btnAlignBottom.Size = new System.Drawing.Size(56, 26);
            this._btnAlignBottom.TabIndex = 5;
            this._btnAlignBottom.Text = "底对齐";
            this._btnAlignBottom.UseVisualStyleBackColor = true;
            this._btnAlignBottom.Click += new System.EventHandler(this.OnAlignBottomClick);
            // 
            // _btnDistributeH
            // 
            this._btnDistributeH.Enabled = false;
            this._btnDistributeH.Location = new System.Drawing.Point(328, 3);
            this._btnDistributeH.Name = "_btnDistributeH";
            this._btnDistributeH.Size = new System.Drawing.Size(64, 26);
            this._btnDistributeH.TabIndex = 6;
            this._btnDistributeH.Text = "水平分布";
            this._btnDistributeH.UseVisualStyleBackColor = true;
            this._btnDistributeH.Click += new System.EventHandler(this.OnDistributeHClick);
            // 
            // _btnDistributeV
            // 
            this._btnDistributeV.Enabled = false;
            this._btnDistributeV.Location = new System.Drawing.Point(394, 3);
            this._btnDistributeV.Name = "_btnDistributeV";
            this._btnDistributeV.Size = new System.Drawing.Size(64, 26);
            this._btnDistributeV.TabIndex = 7;
            this._btnDistributeV.Text = "垂直分布";
            this._btnDistributeV.UseVisualStyleBackColor = true;
            this._btnDistributeV.Click += new System.EventHandler(this.OnDistributeVClick);
            // 
            // _pnlArrange
            // 
            this._pnlArrange.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this._pnlArrange.Controls.Add(this._btnUndo);
            this._pnlArrange.Controls.Add(this._btnRedo);
            this._pnlArrange.Controls.Add(this._btnAlignLeft);
            this._pnlArrange.Controls.Add(this._btnAlignRight);
            this._pnlArrange.Controls.Add(this._btnAlignTop);
            this._pnlArrange.Controls.Add(this._btnAlignBottom);
            this._pnlArrange.Controls.Add(this._btnDistributeH);
            this._pnlArrange.Controls.Add(this._btnDistributeV);
            this._pnlArrange.Controls.Add(this.lblAlignTarget);
            this._pnlArrange.Controls.Add(this._cboAlignTarget);
            this._pnlArrange.Controls.Add(this._lblSelectionCount);
            this._pnlArrange.Location = new System.Drawing.Point(6, 6);
            this._pnlArrange.Name = "_pnlArrange";
            this._pnlArrange.Size = new System.Drawing.Size(568, 32);
            this._pnlArrange.TabIndex = 0;
            // 
            // lblAlignTarget
            // 
            this.lblAlignTarget.AutoSize = true;
            this.lblAlignTarget.Location = new System.Drawing.Point(466, 8);
            this.lblAlignTarget.Name = "lblAlignTarget";
            this.lblAlignTarget.Size = new System.Drawing.Size(44, 17);
            this.lblAlignTarget.TabIndex = 8;
            this.lblAlignTarget.Text = "对齐到";
            // 
            // _cboAlignTarget
            // 
            this._cboAlignTarget.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cboAlignTarget.Location = new System.Drawing.Point(508, 4);
            this._cboAlignTarget.Name = "_cboAlignTarget";
            this._cboAlignTarget.Size = new System.Drawing.Size(84, 25);
            this._cboAlignTarget.TabIndex = 9;
            this._cboAlignTarget.SelectedIndexChanged += new System.EventHandler(this.OnAlignTargetChanged);
            // 
            // _lblSelectionCount
            // 
            this._lblSelectionCount.AutoSize = true;
            this._lblSelectionCount.ForeColor = System.Drawing.Color.DarkOrange;
            this._lblSelectionCount.Location = new System.Drawing.Point(596, 8);
            this._lblSelectionCount.Name = "_lblSelectionCount";
            this._lblSelectionCount.Size = new System.Drawing.Size(0, 17);
            this._lblSelectionCount.TabIndex = 10;
            // 
            // _btnAddMask
            // 
            this._btnAddMask.Location = new System.Drawing.Point(124, 182);
            this._btnAddMask.Name = "_btnAddMask";
            this._btnAddMask.Size = new System.Drawing.Size(56, 26);
            this._btnAddMask.TabIndex = 38;
            this._btnAddMask.Text = "加遮罩";
            this._btnAddMask.UseVisualStyleBackColor = true;
            this._btnAddMask.Click += new System.EventHandler(this.OnAddMask);
            // 
            // lblAspectTitle
            // 
            this.lblAspectTitle.AutoSize = true;
            this.lblAspectTitle.Location = new System.Drawing.Point(8, 64);
            this.lblAspectTitle.Name = "lblAspectTitle";
            this.lblAspectTitle.Size = new System.Drawing.Size(56, 17);
            this.lblAspectTitle.TabIndex = 2;
            this.lblAspectTitle.Text = "画面比例";
            // 
            // _cboAspect
            // 
            this._cboAspect.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cboAspect.Location = new System.Drawing.Point(90, 60);
            this._cboAspect.Name = "_cboAspect";
            this._cboAspect.Size = new System.Drawing.Size(200, 25);
            this._cboAspect.TabIndex = 3;
            this._cboAspect.SelectedIndexChanged += new System.EventHandler(this.OnFrameSettingChanged);
            // 
            // lblFitTitle
            // 
            this.lblFitTitle.AutoSize = true;
            this.lblFitTitle.Location = new System.Drawing.Point(8, 98);
            this.lblFitTitle.Name = "lblFitTitle";
            this.lblFitTitle.Size = new System.Drawing.Size(68, 17);
            this.lblFitTitle.TabIndex = 4;
            this.lblFitTitle.Text = "比例不一致";
            // 
            // _cboFit
            // 
            this._cboFit.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cboFit.Location = new System.Drawing.Point(90, 94);
            this._cboFit.Name = "_cboFit";
            this._cboFit.Size = new System.Drawing.Size(200, 25);
            this._cboFit.TabIndex = 5;
            this._cboFit.SelectedIndexChanged += new System.EventHandler(this.OnFrameSettingChanged);
            // 
            // lblResolutionTitle
            // 
            this.lblResolutionTitle.AutoSize = true;
            this.lblResolutionTitle.Location = new System.Drawing.Point(8, 132);
            this.lblResolutionTitle.Name = "lblResolutionTitle";
            this.lblResolutionTitle.Size = new System.Drawing.Size(44, 17);
            this.lblResolutionTitle.TabIndex = 6;
            this.lblResolutionTitle.Text = "清晰度";
            // 
            // _cboResolution
            // 
            this._cboResolution.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cboResolution.Location = new System.Drawing.Point(90, 128);
            this._cboResolution.Name = "_cboResolution";
            this._cboResolution.Size = new System.Drawing.Size(120, 25);
            this._cboResolution.TabIndex = 7;
            this._cboResolution.SelectedIndexChanged += new System.EventHandler(this.OnFrameSettingChanged);
            // 
            // _lblFrameInfo
            // 
            this._lblFrameInfo.AutoSize = true;
            this._lblFrameInfo.ForeColor = System.Drawing.Color.Gray;
            this._lblFrameInfo.Location = new System.Drawing.Point(8, 160);
            this._lblFrameInfo.Name = "_lblFrameInfo";
            this._lblFrameInfo.Size = new System.Drawing.Size(82, 17);
            this._lblFrameInfo.TabIndex = 8;
            this._lblFrameInfo.Text = "源 - → 导出 -";
            // 
            // lblFrameSection
            // 
            this.lblFrameSection.AutoSize = true;
            this.lblFrameSection.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblFrameSection.Location = new System.Drawing.Point(8, 36);
            this.lblFrameSection.Name = "lblFrameSection";
            this.lblFrameSection.Size = new System.Drawing.Size(32, 17);
            this.lblFrameSection.TabIndex = 1;
            this.lblFrameSection.Text = "画面";
            // 
            // lblEncodeSection
            // 
            this.lblEncodeSection.AutoSize = true;
            this.lblEncodeSection.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblEncodeSection.Location = new System.Drawing.Point(8, 188);
            this.lblEncodeSection.Name = "lblEncodeSection";
            this.lblEncodeSection.Size = new System.Drawing.Size(32, 17);
            this.lblEncodeSection.TabIndex = 9;
            this.lblEncodeSection.Text = "编码";
            // 
            // _btnExport
            // 
            this._btnExport.Location = new System.Drawing.Point(12, 11);
            this._btnExport.Name = "_btnExport";
            this._btnExport.Size = new System.Drawing.Size(100, 26);
            this._btnExport.TabIndex = 39;
            this._btnExport.Text = "导出当前";
            this._btnExport.UseVisualStyleBackColor = true;
            this._btnExport.Click += new System.EventHandler(this.OnExportClick);
            // 
            // _btnBatchExport
            // 
            this._btnBatchExport.Location = new System.Drawing.Point(118, 11);
            this._btnBatchExport.Name = "_btnBatchExport";
            this._btnBatchExport.Size = new System.Drawing.Size(100, 26);
            this._btnBatchExport.TabIndex = 40;
            this._btnBatchExport.Text = "批量导出";
            this._btnBatchExport.UseVisualStyleBackColor = true;
            this._btnBatchExport.Click += new System.EventHandler(this.OnBatchExportClick);
            // 
            // _lblExportHint
            // 
            this._lblExportHint.AutoSize = true;
            this._lblExportHint.ForeColor = System.Drawing.Color.DimGray;
            this._lblExportHint.Location = new System.Drawing.Point(228, 16);
            this._lblExportHint.Name = "_lblExportHint";
            this._lblExportHint.Size = new System.Drawing.Size(391, 17);
            this._lblExportHint.TabIndex = 41;
            this._lblExportHint.Text = "导出到 下载目录\\OUT（原文件名）；批量导出处理素材库里勾选的视频";
            // 
            // _pnlLibrary
            // 
            this._pnlLibrary.Controls.Add(this.lblLibraryTitle);
            this._pnlLibrary.Controls.Add(this._txtLibrarySearch);
            this._pnlLibrary.Controls.Add(this._lstLibrary);
            this._pnlLibrary.Controls.Add(this._lblLibraryCount);
            this._pnlLibrary.Controls.Add(this._btnLibraryRefresh);
            this._pnlLibrary.Dock = System.Windows.Forms.DockStyle.Left;
            this._pnlLibrary.Location = new System.Drawing.Point(0, 0);
            this._pnlLibrary.Name = "_pnlLibrary";
            this._pnlLibrary.Size = new System.Drawing.Size(320, 712);
            this._pnlLibrary.TabIndex = 2;
            // 
            // lblLibraryTitle
            // 
            this.lblLibraryTitle.AutoSize = true;
            this.lblLibraryTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblLibraryTitle.Location = new System.Drawing.Point(10, 10);
            this.lblLibraryTitle.Name = "lblLibraryTitle";
            this.lblLibraryTitle.Size = new System.Drawing.Size(128, 17);
            this.lblLibraryTitle.TabIndex = 0;
            this.lblLibraryTitle.Text = "素材库（已下载视频）";
            // 
            // _txtLibrarySearch
            // 
            this._txtLibrarySearch.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this._txtLibrarySearch.Location = new System.Drawing.Point(10, 34);
            this._txtLibrarySearch.Name = "_txtLibrarySearch";
            this._txtLibrarySearch.Size = new System.Drawing.Size(300, 23);
            this._txtLibrarySearch.TabIndex = 1;
            this._txtLibrarySearch.TextChanged += new System.EventHandler(this.OnLibrarySearchChanged);
            // 
            // _lstLibrary
            // 
            this._lstLibrary.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this._lstLibrary.CheckBoxes = true;
            this._lstLibrary.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this._colLibraryName,
            this._colLibrarySize,
            this._colLibraryStatus});
            this._lstLibrary.FullRowSelect = true;
            this._lstLibrary.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            this._lstLibrary.HideSelection = false;
            this._lstLibrary.Location = new System.Drawing.Point(10, 64);
            this._lstLibrary.MultiSelect = false;
            this._lstLibrary.Name = "_lstLibrary";
            this._lstLibrary.ShowItemToolTips = true;
            this._lstLibrary.Size = new System.Drawing.Size(300, 604);
            this._lstLibrary.TabIndex = 2;
            this._lstLibrary.UseCompatibleStateImageBehavior = false;
            this._lstLibrary.View = System.Windows.Forms.View.Details;
            this._lstLibrary.ItemActivate += new System.EventHandler(this.OnLibraryItemActivate);
            this._lstLibrary.SelectedIndexChanged += new System.EventHandler(this.OnLibrarySelectionChanged);
            this._lstLibrary.Resize += new System.EventHandler(this.OnLibraryResize);
            // 
            // _colLibraryName
            // 
            this._colLibraryName.Text = "视频";
            this._colLibraryName.Width = 160;
            // 
            // _colLibrarySize
            // 
            this._colLibrarySize.Text = "大小";
            this._colLibrarySize.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this._colLibrarySize.Width = 70;
            // 
            // _colLibraryStatus
            // 
            this._colLibraryStatus.Text = "状态";
            // 
            // _lblLibraryCount
            // 
            this._lblLibraryCount.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this._lblLibraryCount.AutoSize = true;
            this._lblLibraryCount.ForeColor = System.Drawing.Color.DimGray;
            this._lblLibraryCount.Location = new System.Drawing.Point(10, 682);
            this._lblLibraryCount.Name = "_lblLibraryCount";
            this._lblLibraryCount.Size = new System.Drawing.Size(71, 17);
            this._lblLibraryCount.TabIndex = 3;
            this._lblLibraryCount.Text = "共 0 个视频";
            // 
            // _btnLibraryRefresh
            // 
            this._btnLibraryRefresh.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this._btnLibraryRefresh.Location = new System.Drawing.Point(246, 676);
            this._btnLibraryRefresh.Name = "_btnLibraryRefresh";
            this._btnLibraryRefresh.Size = new System.Drawing.Size(64, 26);
            this._btnLibraryRefresh.TabIndex = 4;
            this._btnLibraryRefresh.Text = "刷新";
            this._btnLibraryRefresh.UseVisualStyleBackColor = true;
            this._btnLibraryRefresh.Click += new System.EventHandler(this.OnLibraryRefreshClick);
            // 
            // _pnlPreview
            // 
            this._pnlPreview.Controls.Add(this._pnlArrange);
            this._pnlPreview.Controls.Add(this._pnlStage);
            this._pnlPreview.Controls.Add(this._chkShowAllWindows);
            this._pnlPreview.Controls.Add(this._btnPreviewPlay);
            this._pnlPreview.Controls.Add(this._btnPreviewStop);
            this._pnlPreview.Controls.Add(this._trackPreview);
            this._pnlPreview.Controls.Add(this._lblPreviewTime);
            this._pnlPreview.Controls.Add(this._lblSampleResult);
            this._pnlPreview.Controls.Add(this._lblEncoderHint);
            this._pnlPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this._pnlPreview.Location = new System.Drawing.Point(320, 0);
            this._pnlPreview.Name = "_pnlPreview";
            this._pnlPreview.Size = new System.Drawing.Size(580, 712);
            this._pnlPreview.TabIndex = 0;
            // 
            // _pnlStage
            // 
            this._pnlStage.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this._pnlStage.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(30)))), ((int)(((byte)(34)))));
            this._pnlStage.Controls.Add(this._playbackHost);
            this._pnlStage.Controls.Add(this._surface);
            this._pnlStage.Location = new System.Drawing.Point(6, 42);
            this._pnlStage.Name = "_pnlStage";
            this._pnlStage.Size = new System.Drawing.Size(568, 528);
            this._pnlStage.TabIndex = 1;
            // 
            // _tabs
            // 
            this._tabs.Controls.Add(this._tabOverlay);
            this._tabs.Controls.Add(this._tabExport);
            this._tabs.Dock = System.Windows.Forms.DockStyle.Right;
            this._tabs.Location = new System.Drawing.Point(900, 0);
            this._tabs.Name = "_tabs";
            this._tabs.SelectedIndex = 0;
            this._tabs.Size = new System.Drawing.Size(380, 712);
            this._tabs.TabIndex = 1;
            // 
            // _tabOverlay
            // 
            this._tabOverlay.AutoScroll = true;
            this._tabOverlay.Controls.Add(this._tabElementProps);
            this._tabOverlay.Controls.Add(this.lblTemplateTitle);
            this._tabOverlay.Controls.Add(this._cboTemplate);
            this._tabOverlay.Controls.Add(this._btnSaveTemplate);
            this._tabOverlay.Controls.Add(this.lblElementsTitle);
            this._tabOverlay.Controls.Add(this._lstElements);
            this._tabOverlay.Controls.Add(this._btnAddImage);
            this._tabOverlay.Controls.Add(this._btnAddText);
            this._tabOverlay.Controls.Add(this._btnDelete);
            this._tabOverlay.Controls.Add(this._btnUp);
            this._tabOverlay.Controls.Add(this._btnDown);
            this._tabOverlay.Controls.Add(this._lblElementSummary);
            this._tabOverlay.Controls.Add(this._btnAddMask);
            this._tabOverlay.Location = new System.Drawing.Point(4, 26);
            this._tabOverlay.Name = "_tabOverlay";
            this._tabOverlay.Padding = new System.Windows.Forms.Padding(3);
            this._tabOverlay.Size = new System.Drawing.Size(372, 682);
            this._tabOverlay.TabIndex = 0;
            this._tabOverlay.Text = "叠加层";
            this._tabOverlay.UseVisualStyleBackColor = true;
            // 
            // _tabExport
            // 
            this._tabExport.Controls.Add(this.lblExportTitle);
            this._tabExport.Controls.Add(this.lblFrameSection);
            this._tabExport.Controls.Add(this.lblAspectTitle);
            this._tabExport.Controls.Add(this._cboAspect);
            this._tabExport.Controls.Add(this.lblFitTitle);
            this._tabExport.Controls.Add(this._cboFit);
            this._tabExport.Controls.Add(this.lblResolutionTitle);
            this._tabExport.Controls.Add(this._cboResolution);
            this._tabExport.Controls.Add(this._lblFrameInfo);
            this._tabExport.Controls.Add(this.lblEncodeSection);
            this._tabExport.Controls.Add(this.lblEncoderTitle);
            this._tabExport.Controls.Add(this._cboEncoder);
            this._tabExport.Controls.Add(this.lblPresetTitle);
            this._tabExport.Controls.Add(this._cboPreset);
            this._tabExport.Controls.Add(this.lblCrfTitle);
            this._tabExport.Controls.Add(this._numCrf);
            this._tabExport.Controls.Add(this.lblCrfHint);
            this._tabExport.Location = new System.Drawing.Point(4, 26);
            this._tabExport.Name = "_tabExport";
            this._tabExport.Padding = new System.Windows.Forms.Padding(3);
            this._tabExport.Size = new System.Drawing.Size(372, 682);
            this._tabExport.TabIndex = 1;
            this._tabExport.Text = "导出";
            this._tabExport.UseVisualStyleBackColor = true;
            // 
            // lblExportTitle
            // 
            this.lblExportTitle.AutoSize = true;
            this.lblExportTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblExportTitle.Location = new System.Drawing.Point(8, 8);
            this.lblExportTitle.Name = "lblExportTitle";
            this.lblExportTitle.Size = new System.Drawing.Size(272, 17);
            this.lblExportTitle.TabIndex = 0;
            this.lblExportTitle.Text = "导出设置（与剪辑配置一起保存，批量导出共用）";
            // 
            // _pnlBottom
            // 
            this._pnlBottom.Controls.Add(this._btnSample);
            this._pnlBottom.Controls.Add(this._btnOk);
            this._pnlBottom.Controls.Add(this._btnCancel);
            this._pnlBottom.Controls.Add(this._btnExport);
            this._pnlBottom.Controls.Add(this._btnBatchExport);
            this._pnlBottom.Controls.Add(this._lblExportHint);
            this._pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._pnlBottom.Location = new System.Drawing.Point(0, 712);
            this._pnlBottom.Name = "_pnlBottom";
            this._pnlBottom.Size = new System.Drawing.Size(1280, 48);
            this._pnlBottom.TabIndex = 3;
            // 
            // _tabElementProps
            // 
            this._tabElementProps.Controls.Add(this._tabPagePosition);
            this._tabElementProps.Controls.Add(this._tabPageTime);
            this._tabElementProps.Controls.Add(this._tabPageText);
            this._tabElementProps.Controls.Add(this._tabPageImage);
            this._tabElementProps.Controls.Add(this._tabPageMask);
            this._tabElementProps.Controls.Add(this._tabPageAnimation);
            this._tabElementProps.Location = new System.Drawing.Point(8, 238);
            this._tabElementProps.Name = "_tabElementProps";
            this._tabElementProps.SelectedIndex = 0;
            this._tabElementProps.Size = new System.Drawing.Size(361, 305);
            this._tabElementProps.TabIndex = 39;
            // 
            // _tabPagePosition
            // 
            this._tabPagePosition.Controls.Add(this._chkVisible);
            this._tabPagePosition.Controls.Add(this.lblAnchorTitle);
            this._tabPagePosition.Controls.Add(this._cboAnchor);
            this._tabPagePosition.Controls.Add(this.lblMarginTitle);
            this._tabPagePosition.Controls.Add(this._numMarginX);
            this._tabPagePosition.Controls.Add(this.lblPositionTitle);
            this._tabPagePosition.Controls.Add(this._numMarginY);
            this._tabPagePosition.Location = new System.Drawing.Point(4, 26);
            this._tabPagePosition.Name = "_tabPagePosition";
            this._tabPagePosition.Padding = new System.Windows.Forms.Padding(3);
            this._tabPagePosition.Size = new System.Drawing.Size(353, 275);
            this._tabPagePosition.TabIndex = 0;
            this._tabPagePosition.Text = "位置";
            this._tabPagePosition.UseVisualStyleBackColor = true;
            // 
            // _tabPageTime
            // 
            this._tabPageTime.Controls.Add(this._numEnd);
            this._tabPageTime.Controls.Add(this._numRepeatStay);
            this._tabPageTime.Controls.Add(this.lblRepeatStay);
            this._tabPageTime.Controls.Add(this._numRepeatInterval);
            this._tabPageTime.Controls.Add(this.lblRepeatEvery);
            this._tabPageTime.Controls.Add(this._chkRepeat);
            this._tabPageTime.Controls.Add(this._btnMarkStart);
            this._tabPageTime.Controls.Add(this._btnMarkEnd);
            this._tabPageTime.Controls.Add(this.lblTimeFrom);
            this._tabPageTime.Controls.Add(this.lblSecTime);
            this._tabPageTime.Controls.Add(this._chkTimeWindow);
            this._tabPageTime.Controls.Add(this._numStart);
            this._tabPageTime.Controls.Add(this.lblTimeTo);
            this._tabPageTime.Location = new System.Drawing.Point(4, 26);
            this._tabPageTime.Name = "_tabPageTime";
            this._tabPageTime.Padding = new System.Windows.Forms.Padding(3);
            this._tabPageTime.Size = new System.Drawing.Size(353, 275);
            this._tabPageTime.TabIndex = 1;
            this._tabPageTime.Text = "时间";
            this._tabPageTime.UseVisualStyleBackColor = true;
            // 
            // _chkVisible
            // 
            this._chkVisible.Location = new System.Drawing.Point(9, 10);
            this._chkVisible.Name = "_chkVisible";
            this._chkVisible.Size = new System.Drawing.Size(130, 22);
            this._chkVisible.TabIndex = 34;
            this._chkVisible.Text = "显示这个元素";
            // 
            // lblAnchorTitle
            // 
            this.lblAnchorTitle.Location = new System.Drawing.Point(7, 42);
            this.lblAnchorTitle.Name = "lblAnchorTitle";
            this.lblAnchorTitle.Size = new System.Drawing.Size(34, 20);
            this.lblAnchorTitle.TabIndex = 35;
            this.lblAnchorTitle.Text = "锚点";
            // 
            // _cboAnchor
            // 
            this._cboAnchor.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cboAnchor.Location = new System.Drawing.Point(47, 38);
            this._cboAnchor.Name = "_cboAnchor";
            this._cboAnchor.Size = new System.Drawing.Size(90, 25);
            this._cboAnchor.TabIndex = 30;
            // 
            // lblMarginTitle
            // 
            this.lblMarginTitle.Location = new System.Drawing.Point(152, 41);
            this.lblMarginTitle.Name = "lblMarginTitle";
            this.lblMarginTitle.Size = new System.Drawing.Size(38, 20);
            this.lblMarginTitle.TabIndex = 36;
            this.lblMarginTitle.Text = "水平";
            // 
            // _numMarginX
            // 
            this._numMarginX.Location = new System.Drawing.Point(190, 37);
            this._numMarginX.Maximum = new decimal(new int[] {
            2000,
            0,
            0,
            0});
            this._numMarginX.Minimum = new decimal(new int[] {
            2000,
            0,
            0,
            -2147483648});
            this._numMarginX.Name = "_numMarginX";
            this._numMarginX.Size = new System.Drawing.Size(46, 23);
            this._numMarginX.TabIndex = 31;
            // 
            // lblPositionTitle
            // 
            this.lblPositionTitle.Location = new System.Drawing.Point(246, 41);
            this.lblPositionTitle.Name = "lblPositionTitle";
            this.lblPositionTitle.Size = new System.Drawing.Size(38, 20);
            this.lblPositionTitle.TabIndex = 37;
            this.lblPositionTitle.Text = "垂直";
            // 
            // _numMarginY
            // 
            this._numMarginY.Location = new System.Drawing.Point(284, 37);
            this._numMarginY.Maximum = new decimal(new int[] {
            2000,
            0,
            0,
            0});
            this._numMarginY.Minimum = new decimal(new int[] {
            2000,
            0,
            0,
            -2147483648});
            this._numMarginY.Name = "_numMarginY";
            this._numMarginY.Size = new System.Drawing.Size(46, 23);
            this._numMarginY.TabIndex = 32;
            // 
            // lblTimeFrom
            // 
            this.lblTimeFrom.Location = new System.Drawing.Point(108, 38);
            this.lblTimeFrom.Name = "lblTimeFrom";
            this.lblTimeFrom.Size = new System.Drawing.Size(40, 20);
            this.lblTimeFrom.TabIndex = 37;
            this.lblTimeFrom.Text = "开始";
            // 
            // lblSecTime
            // 
            this.lblSecTime.AutoSize = true;
            this.lblSecTime.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblSecTime.Location = new System.Drawing.Point(8, 14);
            this.lblSecTime.Name = "lblSecTime";
            this.lblSecTime.Size = new System.Drawing.Size(68, 17);
            this.lblSecTime.TabIndex = 35;
            this.lblSecTime.Text = "显示时间段";
            // 
            // _chkTimeWindow
            // 
            this._chkTimeWindow.Location = new System.Drawing.Point(8, 38);
            this._chkTimeWindow.Name = "_chkTimeWindow";
            this._chkTimeWindow.Size = new System.Drawing.Size(71, 22);
            this._chkTimeWindow.TabIndex = 36;
            this._chkTimeWindow.Text = "按时段";
            // 
            // _numStart
            // 
            this._numStart.DecimalPlaces = 1;
            this._numStart.Increment = new decimal(new int[] {
            5,
            0,
            0,
            65536});
            this._numStart.Location = new System.Drawing.Point(151, 35);
            this._numStart.Maximum = new decimal(new int[] {
            36000,
            0,
            0,
            0});
            this._numStart.Name = "_numStart";
            this._numStart.Size = new System.Drawing.Size(62, 23);
            this._numStart.TabIndex = 33;
            // 
            // lblTimeTo
            // 
            this.lblTimeTo.Location = new System.Drawing.Point(218, 38);
            this.lblTimeTo.Name = "lblTimeTo";
            this.lblTimeTo.Size = new System.Drawing.Size(46, 20);
            this.lblTimeTo.TabIndex = 38;
            this.lblTimeTo.Text = "结束";
            // 
            // _numEnd
            // 
            this._numEnd.DecimalPlaces = 1;
            this._numEnd.Increment = new decimal(new int[] {
            5,
            0,
            0,
            65536});
            this._numEnd.Location = new System.Drawing.Point(256, 35);
            this._numEnd.Maximum = new decimal(new int[] {
            36000,
            0,
            0,
            0});
            this._numEnd.Name = "_numEnd";
            this._numEnd.Size = new System.Drawing.Size(62, 23);
            this._numEnd.TabIndex = 34;
            // 
            // _btnMarkStart
            // 
            this._btnMarkStart.Location = new System.Drawing.Point(6, 66);
            this._btnMarkStart.Name = "_btnMarkStart";
            this._btnMarkStart.Size = new System.Drawing.Size(136, 26);
            this._btnMarkStart.TabIndex = 39;
            this._btnMarkStart.Text = "起点=当前播放位置";
            this._btnMarkStart.UseVisualStyleBackColor = true;
            // 
            // _btnMarkEnd
            // 
            this._btnMarkEnd.Location = new System.Drawing.Point(151, 66);
            this._btnMarkEnd.Name = "_btnMarkEnd";
            this._btnMarkEnd.Size = new System.Drawing.Size(136, 26);
            this._btnMarkEnd.TabIndex = 40;
            this._btnMarkEnd.Text = "终点=当前播放位置";
            this._btnMarkEnd.UseVisualStyleBackColor = true;
            // 
            // _tabPageText
            // 
            this._tabPageText.Controls.Add(this._pnlText);
            this._tabPageText.Location = new System.Drawing.Point(4, 26);
            this._tabPageText.Name = "_tabPageText";
            this._tabPageText.Size = new System.Drawing.Size(353, 275);
            this._tabPageText.TabIndex = 2;
            this._tabPageText.Text = "文本";
            this._tabPageText.UseVisualStyleBackColor = true;
            // 
            // _tabPageImage
            // 
            this._tabPageImage.Controls.Add(this.lblImageHint);
            this._tabPageImage.Controls.Add(this.lblImagePathTitle);
            this._tabPageImage.Controls.Add(this._txtImagePath);
            this._tabPageImage.Controls.Add(this._btnBrowseImage);
            this._tabPageImage.Controls.Add(this.lblImageWidthTitle);
            this._tabPageImage.Controls.Add(this._numRelativeWidth);
            this._tabPageImage.Controls.Add(this.lblImageOpacityTitle);
            this._tabPageImage.Controls.Add(this._numOpacity);
            this._tabPageImage.Location = new System.Drawing.Point(4, 26);
            this._tabPageImage.Name = "_tabPageImage";
            this._tabPageImage.Size = new System.Drawing.Size(353, 275);
            this._tabPageImage.TabIndex = 3;
            this._tabPageImage.Text = "图片";
            this._tabPageImage.UseVisualStyleBackColor = true;
            // 
            // lblImagePathTitle
            // 
            this.lblImagePathTitle.Location = new System.Drawing.Point(8, 16);
            this.lblImagePathTitle.Name = "lblImagePathTitle";
            this.lblImagePathTitle.Size = new System.Drawing.Size(34, 20);
            this.lblImagePathTitle.TabIndex = 7;
            this.lblImagePathTitle.Text = "图片";
            // 
            // _txtImagePath
            // 
            this._txtImagePath.Location = new System.Drawing.Point(44, 12);
            this._txtImagePath.Name = "_txtImagePath";
            this._txtImagePath.ReadOnly = true;
            this._txtImagePath.Size = new System.Drawing.Size(188, 23);
            this._txtImagePath.TabIndex = 8;
            // 
            // _btnBrowseImage
            // 
            this._btnBrowseImage.Location = new System.Drawing.Point(252, 9);
            this._btnBrowseImage.Name = "_btnBrowseImage";
            this._btnBrowseImage.Size = new System.Drawing.Size(76, 26);
            this._btnBrowseImage.TabIndex = 9;
            this._btnBrowseImage.Text = "浏览…";
            this._btnBrowseImage.UseVisualStyleBackColor = true;
            // 
            // lblImageWidthTitle
            // 
            this.lblImageWidthTitle.Location = new System.Drawing.Point(8, 52);
            this.lblImageWidthTitle.Name = "lblImageWidthTitle";
            this.lblImageWidthTitle.Size = new System.Drawing.Size(76, 20);
            this.lblImageWidthTitle.TabIndex = 10;
            this.lblImageWidthTitle.Text = "宽度占画面";
            // 
            // _numRelativeWidth
            // 
            this._numRelativeWidth.Location = new System.Drawing.Point(88, 48);
            this._numRelativeWidth.Maximum = new decimal(new int[] {
            80,
            0,
            0,
            0});
            this._numRelativeWidth.Minimum = new decimal(new int[] {
            2,
            0,
            0,
            0});
            this._numRelativeWidth.Name = "_numRelativeWidth";
            this._numRelativeWidth.Size = new System.Drawing.Size(56, 23);
            this._numRelativeWidth.TabIndex = 11;
            this._numRelativeWidth.Value = new decimal(new int[] {
            2,
            0,
            0,
            0});
            // 
            // lblImageOpacityTitle
            // 
            this.lblImageOpacityTitle.Location = new System.Drawing.Point(148, 52);
            this.lblImageOpacityTitle.Name = "lblImageOpacityTitle";
            this.lblImageOpacityTitle.Size = new System.Drawing.Size(84, 20);
            this.lblImageOpacityTitle.TabIndex = 12;
            this.lblImageOpacityTitle.Text = "%　不透明度";
            // 
            // _numOpacity
            // 
            this._numOpacity.Increment = new decimal(new int[] {
            5,
            0,
            0,
            0});
            this._numOpacity.Location = new System.Drawing.Point(234, 48);
            this._numOpacity.Minimum = new decimal(new int[] {
            5,
            0,
            0,
            0});
            this._numOpacity.Name = "_numOpacity";
            this._numOpacity.Size = new System.Drawing.Size(56, 23);
            this._numOpacity.TabIndex = 13;
            this._numOpacity.Value = new decimal(new int[] {
            5,
            0,
            0,
            0});
            // 
            // lblImageHint
            // 
            this.lblImageHint.ForeColor = System.Drawing.Color.Gray;
            this.lblImageHint.Location = new System.Drawing.Point(4, 146);
            this.lblImageHint.Name = "lblImageHint";
            this.lblImageHint.Size = new System.Drawing.Size(348, 20);
            this.lblImageHint.TabIndex = 14;
            this.lblImageHint.Text = "建议用透明 PNG。相对宽度按画面宽算，换分辨率不用重调。";
            // 
            // _surface
            // 
            this._surface.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(30)))), ((int)(((byte)(34)))));
            this._surface.Dock = System.Windows.Forms.DockStyle.Fill;
            this._surface.Location = new System.Drawing.Point(0, 0);
            this._surface.Name = "_surface";
            this._surface.Size = new System.Drawing.Size(568, 528);
            this._surface.TabIndex = 0;
            this._surface.ElementMoved += new System.EventHandler(this.OnSurfaceElementMoved);
            this._surface.SelectedElementChanged += new System.EventHandler(this.OnSurfaceSelectionChanged);
            // 
            // _pnlText
            // 
            this._pnlText.Controls.Add(this.lblTextPresetTitle);
            this._pnlText.Controls.Add(this._cboTextPreset);
            this._pnlText.Controls.Add(this.lblTextTitle);
            this._pnlText.Controls.Add(this._txtText);
            this._pnlText.Controls.Add(this.lblFontTitle);
            this._pnlText.Controls.Add(this._cboFontFamily);
            this._pnlText.Controls.Add(this.lblFontSizeTitle);
            this._pnlText.Controls.Add(this._numFontSize);
            this._pnlText.Controls.Add(this.lblFontHint);
            this._pnlText.Controls.Add(this._btnFillColor);
            this._pnlText.Controls.Add(this._btnBorderColor);
            this._pnlText.Controls.Add(this.lblBorderWidthTitle);
            this._pnlText.Controls.Add(this._numBorderWidth);
            this._pnlText.Controls.Add(this._chkShadow);
            this._pnlText.Location = new System.Drawing.Point(4, 3);
            this._pnlText.Name = "_pnlText";
            this._pnlText.Size = new System.Drawing.Size(350, 269);
            this._pnlText.TabIndex = 37;
            // 
            // lblTextPresetTitle
            // 
            this.lblTextPresetTitle.Location = new System.Drawing.Point(14, 17);
            this.lblTextPresetTitle.Name = "lblTextPresetTitle";
            this.lblTextPresetTitle.Size = new System.Drawing.Size(62, 20);
            this.lblTextPresetTitle.TabIndex = 0;
            this.lblTextPresetTitle.Text = "样式";
            // 
            // _cboTextPreset
            // 
            this._cboTextPreset.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cboTextPreset.Location = new System.Drawing.Point(50, 12);
            this._cboTextPreset.Name = "_cboTextPreset";
            this._cboTextPreset.Size = new System.Drawing.Size(200, 25);
            this._cboTextPreset.TabIndex = 1;
            // 
            // lblTextTitle
            // 
            this.lblTextTitle.Location = new System.Drawing.Point(14, 47);
            this.lblTextTitle.Name = "lblTextTitle";
            this.lblTextTitle.Size = new System.Drawing.Size(34, 20);
            this.lblTextTitle.TabIndex = 2;
            this.lblTextTitle.Text = "文字";
            // 
            // _txtText
            // 
            this._txtText.AcceptsReturn = true;
            this._txtText.Location = new System.Drawing.Point(50, 43);
            this._txtText.Multiline = true;
            this._txtText.Name = "_txtText";
            this._txtText.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this._txtText.Size = new System.Drawing.Size(286, 66);
            this._txtText.TabIndex = 3;
            // 
            // lblFontTitle
            // 
            this.lblFontTitle.Location = new System.Drawing.Point(14, 119);
            this.lblFontTitle.Name = "lblFontTitle";
            this.lblFontTitle.Size = new System.Drawing.Size(34, 20);
            this.lblFontTitle.TabIndex = 4;
            this.lblFontTitle.Text = "字体";
            // 
            // _cboFontFamily
            // 
            this._cboFontFamily.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this._cboFontFamily.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this._cboFontFamily.Location = new System.Drawing.Point(50, 115);
            this._cboFontFamily.Name = "_cboFontFamily";
            this._cboFontFamily.Size = new System.Drawing.Size(182, 25);
            this._cboFontFamily.TabIndex = 5;
            // 
            // lblFontSizeTitle
            // 
            this.lblFontSizeTitle.Location = new System.Drawing.Point(244, 119);
            this.lblFontSizeTitle.Name = "lblFontSizeTitle";
            this.lblFontSizeTitle.Size = new System.Drawing.Size(34, 20);
            this.lblFontSizeTitle.TabIndex = 6;
            this.lblFontSizeTitle.Text = "字号";
            // 
            // _numFontSize
            // 
            this._numFontSize.Location = new System.Drawing.Point(280, 115);
            this._numFontSize.Maximum = new decimal(new int[] {
            400,
            0,
            0,
            0});
            this._numFontSize.Minimum = new decimal(new int[] {
            8,
            0,
            0,
            0});
            this._numFontSize.Name = "_numFontSize";
            this._numFontSize.Size = new System.Drawing.Size(56, 23);
            this._numFontSize.TabIndex = 7;
            this._numFontSize.Value = new decimal(new int[] {
            8,
            0,
            0,
            0});
            // 
            // lblFontHint
            // 
            this.lblFontHint.ForeColor = System.Drawing.Color.Gray;
            this.lblFontHint.Location = new System.Drawing.Point(342, 108);
            this.lblFontHint.Name = "lblFontHint";
            this.lblFontHint.Size = new System.Drawing.Size(100, 20);
            this.lblFontHint.TabIndex = 8;
            this.lblFontHint.Text = "（像素，720p 基准）";
            // 
            // _btnFillColor
            // 
            this._btnFillColor.Location = new System.Drawing.Point(14, 147);
            this._btnFillColor.Name = "_btnFillColor";
            this._btnFillColor.Size = new System.Drawing.Size(76, 26);
            this._btnFillColor.TabIndex = 9;
            this._btnFillColor.Text = "填充色";
            this._btnFillColor.UseVisualStyleBackColor = true;
            // 
            // _btnBorderColor
            // 
            this._btnBorderColor.Location = new System.Drawing.Point(96, 147);
            this._btnBorderColor.Name = "_btnBorderColor";
            this._btnBorderColor.Size = new System.Drawing.Size(76, 26);
            this._btnBorderColor.TabIndex = 10;
            this._btnBorderColor.Text = "描边色";
            this._btnBorderColor.UseVisualStyleBackColor = true;
            // 
            // lblBorderWidthTitle
            // 
            this.lblBorderWidthTitle.Location = new System.Drawing.Point(182, 151);
            this.lblBorderWidthTitle.Name = "lblBorderWidthTitle";
            this.lblBorderWidthTitle.Size = new System.Drawing.Size(50, 20);
            this.lblBorderWidthTitle.TabIndex = 11;
            this.lblBorderWidthTitle.Text = "描边宽";
            // 
            // _numBorderWidth
            // 
            this._numBorderWidth.Location = new System.Drawing.Point(234, 147);
            this._numBorderWidth.Maximum = new decimal(new int[] {
            40,
            0,
            0,
            0});
            this._numBorderWidth.Name = "_numBorderWidth";
            this._numBorderWidth.Size = new System.Drawing.Size(50, 23);
            this._numBorderWidth.TabIndex = 12;
            // 
            // _chkShadow
            // 
            this._chkShadow.Location = new System.Drawing.Point(294, 149);
            this._chkShadow.Name = "_chkShadow";
            this._chkShadow.Size = new System.Drawing.Size(60, 22);
            this._chkShadow.TabIndex = 13;
            this._chkShadow.Text = "投影";
            // 
            // _tabPageMask
            // 
            this._tabPageMask.Controls.Add(this._pnlMask);
            this._tabPageMask.Location = new System.Drawing.Point(4, 26);
            this._tabPageMask.Name = "_tabPageMask";
            this._tabPageMask.Size = new System.Drawing.Size(353, 275);
            this._tabPageMask.TabIndex = 4;
            this._tabPageMask.Text = "遮罩";
            this._tabPageMask.UseVisualStyleBackColor = true;
            // 
            // _pnlMask
            // 
            this._pnlMask.Controls.Add(this.lblMaskWidthTitle);
            this._pnlMask.Controls.Add(this._numMaskWidth);
            this._pnlMask.Controls.Add(this.lblMaskHeightTitle);
            this._pnlMask.Controls.Add(this._numMaskHeight);
            this._pnlMask.Controls.Add(this.lblMaskOpacityTitle);
            this._pnlMask.Controls.Add(this._numMaskOpacity);
            this._pnlMask.Controls.Add(this.lblMaskColorTitle);
            this._pnlMask.Controls.Add(this._btnMaskColor);
            this._pnlMask.Controls.Add(this.lblMaskHint);
            this._pnlMask.Location = new System.Drawing.Point(7, 13);
            this._pnlMask.Name = "_pnlMask";
            this._pnlMask.Size = new System.Drawing.Size(329, 130);
            this._pnlMask.TabIndex = 38;
            // 
            // lblMaskWidthTitle
            // 
            this.lblMaskWidthTitle.AutoSize = true;
            this.lblMaskWidthTitle.Location = new System.Drawing.Point(0, 6);
            this.lblMaskWidthTitle.Name = "lblMaskWidthTitle";
            this.lblMaskWidthTitle.Size = new System.Drawing.Size(83, 17);
            this.lblMaskWidthTitle.TabIndex = 0;
            this.lblMaskWidthTitle.Text = "宽（% 画面）";
            // 
            // _numMaskWidth
            // 
            this._numMaskWidth.DecimalPlaces = 1;
            this._numMaskWidth.Location = new System.Drawing.Point(86, 2);
            this._numMaskWidth.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this._numMaskWidth.Name = "_numMaskWidth";
            this._numMaskWidth.Size = new System.Drawing.Size(64, 23);
            this._numMaskWidth.TabIndex = 1;
            this._numMaskWidth.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            // 
            // lblMaskHeightTitle
            // 
            this.lblMaskHeightTitle.AutoSize = true;
            this.lblMaskHeightTitle.Location = new System.Drawing.Point(170, 6);
            this.lblMaskHeightTitle.Name = "lblMaskHeightTitle";
            this.lblMaskHeightTitle.Size = new System.Drawing.Size(83, 17);
            this.lblMaskHeightTitle.TabIndex = 2;
            this.lblMaskHeightTitle.Text = "高（% 画面）";
            // 
            // _numMaskHeight
            // 
            this._numMaskHeight.DecimalPlaces = 1;
            this._numMaskHeight.Location = new System.Drawing.Point(256, 2);
            this._numMaskHeight.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this._numMaskHeight.Name = "_numMaskHeight";
            this._numMaskHeight.Size = new System.Drawing.Size(64, 23);
            this._numMaskHeight.TabIndex = 3;
            this._numMaskHeight.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            // 
            // lblMaskOpacityTitle
            // 
            this.lblMaskOpacityTitle.AutoSize = true;
            this.lblMaskOpacityTitle.Location = new System.Drawing.Point(0, 40);
            this.lblMaskOpacityTitle.Name = "lblMaskOpacityTitle";
            this.lblMaskOpacityTitle.Size = new System.Drawing.Size(71, 17);
            this.lblMaskOpacityTitle.TabIndex = 4;
            this.lblMaskOpacityTitle.Text = "不透明度 %";
            // 
            // _numMaskOpacity
            // 
            this._numMaskOpacity.Increment = new decimal(new int[] {
            5,
            0,
            0,
            0});
            this._numMaskOpacity.Location = new System.Drawing.Point(86, 36);
            this._numMaskOpacity.Minimum = new decimal(new int[] {
            5,
            0,
            0,
            0});
            this._numMaskOpacity.Name = "_numMaskOpacity";
            this._numMaskOpacity.Size = new System.Drawing.Size(64, 23);
            this._numMaskOpacity.TabIndex = 5;
            this._numMaskOpacity.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            // 
            // lblMaskColorTitle
            // 
            this.lblMaskColorTitle.AutoSize = true;
            this.lblMaskColorTitle.Location = new System.Drawing.Point(170, 40);
            this.lblMaskColorTitle.Name = "lblMaskColorTitle";
            this.lblMaskColorTitle.Size = new System.Drawing.Size(32, 17);
            this.lblMaskColorTitle.TabIndex = 6;
            this.lblMaskColorTitle.Text = "颜色";
            // 
            // _btnMaskColor
            // 
            this._btnMaskColor.Location = new System.Drawing.Point(206, 35);
            this._btnMaskColor.Name = "_btnMaskColor";
            this._btnMaskColor.Size = new System.Drawing.Size(114, 26);
            this._btnMaskColor.TabIndex = 7;
            this._btnMaskColor.Text = "#000000";
            this._btnMaskColor.UseVisualStyleBackColor = false;
            // 
            // lblMaskHint
            // 
            this.lblMaskHint.ForeColor = System.Drawing.Color.Gray;
            this.lblMaskHint.Location = new System.Drawing.Point(0, 72);
            this.lblMaskHint.Name = "lblMaskHint";
            this.lblMaskHint.Size = new System.Drawing.Size(348, 50);
            this.lblMaskHint.TabIndex = 8;
            this.lblMaskHint.Text = "遮罩可以加多块；列表里排在后面的盖在前面上面。\r\n先加遮罩、再加文字（上移/下移调整顺序），就能做公告条、标题牌。";
            // 
            // _chkRepeat
            // 
            this._chkRepeat.Location = new System.Drawing.Point(6, 107);
            this._chkRepeat.Name = "_chkRepeat";
            this._chkRepeat.Size = new System.Drawing.Size(71, 22);
            this._chkRepeat.TabIndex = 41;
            this._chkRepeat.Text = "按间隔";
            // 
            // lblRepeatEvery
            // 
            this.lblRepeatEvery.Location = new System.Drawing.Point(108, 109);
            this.lblRepeatEvery.Name = "lblRepeatEvery";
            this.lblRepeatEvery.Size = new System.Drawing.Size(40, 20);
            this.lblRepeatEvery.TabIndex = 42;
            this.lblRepeatEvery.Text = "每隔";
            // 
            // _numRepeatInterval
            // 
            this._numRepeatInterval.DecimalPlaces = 1;
            this._numRepeatInterval.Increment = new decimal(new int[] {
            5,
            0,
            0,
            65536});
            this._numRepeatInterval.Location = new System.Drawing.Point(151, 106);
            this._numRepeatInterval.Maximum = new decimal(new int[] {
            36000,
            0,
            0,
            0});
            this._numRepeatInterval.Name = "_numRepeatInterval";
            this._numRepeatInterval.Size = new System.Drawing.Size(62, 23);
            this._numRepeatInterval.TabIndex = 43;
            // 
            // lblRepeatStay
            // 
            this.lblRepeatStay.Location = new System.Drawing.Point(219, 108);
            this.lblRepeatStay.Name = "lblRepeatStay";
            this.lblRepeatStay.Size = new System.Drawing.Size(40, 20);
            this.lblRepeatStay.TabIndex = 44;
            this.lblRepeatStay.Text = "停留";
            // 
            // _numRepeatStay
            // 
            this._numRepeatStay.DecimalPlaces = 1;
            this._numRepeatStay.Increment = new decimal(new int[] {
            5,
            0,
            0,
            65536});
            this._numRepeatStay.Location = new System.Drawing.Point(256, 105);
            this._numRepeatStay.Maximum = new decimal(new int[] {
            36000,
            0,
            0,
            0});
            this._numRepeatStay.Name = "_numRepeatStay";
            this._numRepeatStay.Size = new System.Drawing.Size(62, 23);
            this._numRepeatStay.TabIndex = 45;
            // 
            // _tabPageAnimation
            // 
            this._tabPageAnimation.Location = new System.Drawing.Point(4, 26);
            this._tabPageAnimation.Name = "_tabPageAnimation";
            this._tabPageAnimation.Size = new System.Drawing.Size(353, 275);
            this._tabPageAnimation.TabIndex = 5;
            this._tabPageAnimation.Text = "动画";
            this._tabPageAnimation.UseVisualStyleBackColor = true;
            // 
            // lblFadeInTitle
            // 
            this.lblFadeInTitle.AutoSize = true;
            this.lblFadeInTitle.Location = new System.Drawing.Point(8, 18);
            this.lblFadeInTitle.Name = "lblFadeInTitle";
            this.lblFadeInTitle.Text = "渐显";
            // 
            // _numFadeIn
            // 
            this._numFadeIn.DecimalPlaces = 1;
            this._numFadeIn.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
            this._numFadeIn.Location = new System.Drawing.Point(48, 14);
            this._numFadeIn.Maximum = new decimal(new int[] { 30, 0, 0, 0 });
            this._numFadeIn.Name = "_numFadeIn";
            this._numFadeIn.Size = new System.Drawing.Size(62, 23);
            // 
            // lblFadeInUnit
            // 
            this.lblFadeInUnit.AutoSize = true;
            this.lblFadeInUnit.ForeColor = System.Drawing.Color.Gray;
            this.lblFadeInUnit.Location = new System.Drawing.Point(116, 18);
            this.lblFadeInUnit.Name = "lblFadeInUnit";
            this.lblFadeInUnit.Text = "秒（0 = 不渐显）";
            // 
            // lblFadeOutTitle
            // 
            this.lblFadeOutTitle.AutoSize = true;
            this.lblFadeOutTitle.Location = new System.Drawing.Point(8, 52);
            this.lblFadeOutTitle.Name = "lblFadeOutTitle";
            this.lblFadeOutTitle.Text = "渐隐";
            // 
            // _numFadeOut
            // 
            this._numFadeOut.DecimalPlaces = 1;
            this._numFadeOut.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
            this._numFadeOut.Location = new System.Drawing.Point(48, 48);
            this._numFadeOut.Maximum = new decimal(new int[] { 30, 0, 0, 0 });
            this._numFadeOut.Name = "_numFadeOut";
            this._numFadeOut.Size = new System.Drawing.Size(62, 23);
            // 
            // lblFadeOutUnit
            // 
            this.lblFadeOutUnit.AutoSize = true;
            this.lblFadeOutUnit.ForeColor = System.Drawing.Color.Gray;
            this.lblFadeOutUnit.Location = new System.Drawing.Point(116, 52);
            this.lblFadeOutUnit.Name = "lblFadeOutUnit";
            this.lblFadeOutUnit.Text = "秒（0 = 不渐隐）";
            // 
            // lblAnimationHint
            // 
            this.lblAnimationHint.AutoSize = false;
            this.lblAnimationHint.Size = new System.Drawing.Size(336, 48);
            this.lblAnimationHint.ForeColor = System.Drawing.Color.Gray;
            this.lblAnimationHint.Location = new System.Drawing.Point(8, 88);
            this.lblAnimationHint.Name = "lblAnimationHint";
            this.lblAnimationHint.Text = "每次出现都渐显、消失前渐隐，按时段 / 按间隔都生效；全程显示的元素只在开头渐显。";
            this._tabPageAnimation.Controls.Add(this.lblFadeInTitle);
            this._tabPageAnimation.Controls.Add(this._numFadeIn);
            this._tabPageAnimation.Controls.Add(this.lblFadeInUnit);
            this._tabPageAnimation.Controls.Add(this.lblFadeOutTitle);
            this._tabPageAnimation.Controls.Add(this._numFadeOut);
            this._tabPageAnimation.Controls.Add(this.lblFadeOutUnit);
            this._tabPageAnimation.Controls.Add(this.lblAnimationHint);
            this._btnBorderColor.Click += new System.EventHandler(this.OnPickBorderColorClick);
            this._btnBrowseImage.Click += new System.EventHandler(this.OnBrowseImage);
            this._btnFillColor.Click += new System.EventHandler(this.OnPickFillColorClick);
            this._btnMarkEnd.Click += new System.EventHandler(this.OnMarkEndClick);
            this._btnMarkStart.Click += new System.EventHandler(this.OnMarkStartClick);
            this._btnMaskColor.Click += new System.EventHandler(this.OnPickMaskColorClick);
            this._cboAnchor.SelectedIndexChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._cboFontFamily.SelectedIndexChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._cboFontFamily.TextChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._cboTextPreset.SelectedIndexChanged += new System.EventHandler(this.OnTextPresetChanged);
            this._chkShadow.CheckedChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._chkTimeWindow.CheckedChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._chkVisible.CheckedChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numBorderWidth.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numEnd.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numFontSize.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numMarginX.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numMarginY.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numMaskHeight.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numMaskOpacity.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numMaskWidth.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numOpacity.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numRelativeWidth.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numStart.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._txtText.TextChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._chkRepeat.CheckedChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numRepeatInterval.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numRepeatStay.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numFadeIn.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            this._numFadeOut.ValueChanged += new System.EventHandler(this.OnElementPropertyChanged);
            // 
            // ClipEditorForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this._btnCancel;
            this.ClientSize = new System.Drawing.Size(1280, 760);
            this.Controls.Add(this._pnlPreview);
            this.Controls.Add(this._tabs);
            this.Controls.Add(this._pnlLibrary);
            this.Controls.Add(this._pnlBottom);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.MinimumSize = new System.Drawing.Size(1100, 680);
            this.Name = "ClipEditorForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "剪辑";
            ((System.ComponentModel.ISupportInitialize)(this._trackPreview)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numCrf)).EndInit();
            this._pnlArrange.ResumeLayout(false);
            this._pnlArrange.PerformLayout();
            this._pnlLibrary.ResumeLayout(false);
            this._pnlLibrary.PerformLayout();
            this._pnlPreview.ResumeLayout(false);
            this._pnlStage.ResumeLayout(false);
            this._tabs.ResumeLayout(false);
            this._tabOverlay.ResumeLayout(false);
            this._tabOverlay.PerformLayout();
            this._tabExport.ResumeLayout(false);
            this._tabExport.PerformLayout();
            this._pnlBottom.ResumeLayout(false);
            this._pnlBottom.PerformLayout();
            this._tabElementProps.ResumeLayout(false);
            this._tabPagePosition.ResumeLayout(false);
            this._tabPageTime.ResumeLayout(false);
            this._tabPageTime.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numMarginX)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numMarginY)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numStart)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numEnd)).EndInit();
            this._tabPageText.ResumeLayout(false);
            this._tabPageImage.ResumeLayout(false);
            this._tabPageImage.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numRelativeWidth)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numOpacity)).EndInit();
            this._pnlText.ResumeLayout(false);
            this._pnlText.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numFontSize)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numBorderWidth)).EndInit();
            this._tabPageMask.ResumeLayout(false);
            this._pnlMask.ResumeLayout(false);
            this._pnlMask.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this._numMaskWidth)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numMaskHeight)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numMaskOpacity)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numRepeatInterval)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numRepeatStay)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numFadeIn)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._numFadeOut)).EndInit();
            this.ResumeLayout(false);

        }

        private System.ComponentModel.IContainer components;
        private TabControl _tabElementProps;
        private TabPage _tabPagePosition;
        private TabPage _tabPageTime;
        private CheckBox _chkVisible;
        private Label lblAnchorTitle;
        private ComboBox _cboAnchor;
        private Label lblMarginTitle;
        private NumericUpDown _numMarginX;
        private Label lblPositionTitle;
        private NumericUpDown _numMarginY;
        private Button _btnMarkStart;
        private Button _btnMarkEnd;
        private Label lblTimeFrom;
        private Label lblSecTime;
        private CheckBox _chkTimeWindow;
        private NumericUpDown _numStart;
        private Label lblTimeTo;
        private NumericUpDown _numEnd;
        private TabPage _tabPageText;
        private TabPage _tabPageImage;
        private Label lblImagePathTitle;
        private TextBox _txtImagePath;
        private Button _btnBrowseImage;
        private Label lblImageWidthTitle;
        private NumericUpDown _numRelativeWidth;
        private Label lblImageOpacityTitle;
        private NumericUpDown _numOpacity;
        private Label lblImageHint;
        private Panel _pnlText;
        private Label lblTextPresetTitle;
        private ComboBox _cboTextPreset;
        private Label lblTextTitle;
        private TextBox _txtText;
        private Label lblFontTitle;
        private ComboBox _cboFontFamily;
        private Label lblFontSizeTitle;
        private NumericUpDown _numFontSize;
        private Label lblFontHint;
        private Button _btnFillColor;
        private Button _btnBorderColor;
        private Label lblBorderWidthTitle;
        private NumericUpDown _numBorderWidth;
        private CheckBox _chkShadow;
        private TabPage _tabPageMask;
        private Panel _pnlMask;
        private Label lblMaskWidthTitle;
        private NumericUpDown _numMaskWidth;
        private Label lblMaskHeightTitle;
        private NumericUpDown _numMaskHeight;
        private Label lblMaskOpacityTitle;
        private NumericUpDown _numMaskOpacity;
        private Label lblMaskColorTitle;
        private Button _btnMaskColor;
        private Label lblMaskHint;
        private Label lblRepeatStay;
        private NumericUpDown _numRepeatInterval;
        private Label lblRepeatEvery;
        private CheckBox _chkRepeat;
        private NumericUpDown _numRepeatStay;
        private TabPage _tabPageAnimation;
    }
}
