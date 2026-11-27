using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using KtvDownloader.Controls;
using KtvDownloader.Infrastructure.Config;
using KtvDownloader.Infrastructure.Logging;
using KtvDownloader.Infrastructure.Media;
using KtvDownloader.Models;
using KtvDownloader.Services;
using KtvDownloader.Services.Interfaces;

namespace KtvDownloader.Forms
{
    /// <summary>
    /// 剪辑窗口：左侧素材库（已下载视频）、中间预览、右侧属性页。
    /// 目前提供叠加层（水印图片 / 文字卡片）编辑，后续简单剪辑功能也放在这里。
    /// <para>
    /// 界面布局由 <c>ClipEditorForm.Designer.cs</c> 初始化，可在 WinForms 设计器中调整。
    /// </para>
    /// <para>
    /// 编辑的是配置的<b>副本</b>（<see cref="OverlayComposition.Clone"/>）：
    /// 用户改到一半点"取消"，全局配置不该跟着变，正在跑的下载任务更不该受影响。
    /// </para>
    /// </summary>
    public sealed partial class ClipEditorForm : Form
    {
        private readonly OverlayComposition _working;
        private readonly OverlayStore _store;
        private readonly ILogger _logger;
        private readonly IMediaService _mediaService;
        private string _sampleSource;
        private readonly Func<double> _currentTimeProvider;

        private CancellationTokenSource _sampleCts;
        private VlcMediaPlayer _previewPlayer;
        private OverlayLayeredWindow _previewOverlay;
        private System.Windows.Forms.Timer _previewTimer;
        private bool _isSeekingPreview;
        private bool _previewHooksAttached;
        private bool _previewVideoSizeKnown;

        private bool _syncing;   // 防止"代码改控件"又触发"控件改代码"的死循环

        /// <summary>保存成功后置 true，调用方据此决定要不要刷新预览。</summary>
        public bool Saved { get; private set; }

        private bool _previewSessionActive;    // 是否有活动的预览会话
        private bool _isPausedForEdit;         // 是否为了编辑而暂停

        public ClipEditorForm()
        {
            _working = new OverlayComposition();
            InitializeComponent();
            _surface.Composition = _working;
            _surface.ShowAllWindows = true;
        }

        /// <param name="composition">当前配置（会被克隆，不直接改）。</param>
        /// <param name="store">保存目标。</param>
        /// <param name="mediaService">用于「试烧样片」；传 null 则该按钮不可用。</param>
        /// <param name="sampleSource">试烧用的视频文件；从预览窗口打开时就是正在播的那个。</param>
        /// <param name="currentTimeProvider">
        /// 取当前播放时刻（秒），供「标记为当前播放位置」用；传 null 则该按钮不可用。
        /// </param>
        public ClipEditorForm(
            OverlayComposition composition,
            OverlayStore store,
            ILogger logger,
            IMediaService mediaService = null,
            string sampleSource = null,
            Func<double> currentTimeProvider = null,
            string libraryDirectory = null)
        {
            _working = (composition ?? new OverlayComposition()).Clone();
            _working.Enabled = true;   // 剪辑独立后没有总开关，配置在剪辑窗口里永远生效
            _store = store;
            _logger = logger;
            _mediaService = mediaService;
            _sampleSource = sampleSource;
            _currentTimeProvider = currentTimeProvider;

            InitializeComponent();
            InitializeEditorControls();
            RefreshElementList();
            RefreshGlobalControls();
            UpdatePreviewSourceState();
            InitializeFrameControls();
            InitializePerClip();
            InitializeArrangeTools();
            InitializeTemplates();
            UpdateSaveButtons();
            SyncTemplateAfterClipLoad();
            InitializeLibrary(libraryDirectory);

            // 从预览窗口带着视频打开：直接编辑这个视频的配置。
            if (!string.IsNullOrEmpty(_sampleSource) && File.Exists(_sampleSource))
                LoadClipConfigIntoEditor(_sampleSource);

            // 从预览窗口打开时，用真实视频的分辨率当画布比例；否则按 720p。
            BeginProbeVideoSize();

            // 实测本机有哪些硬件编码器能用，把结论告诉用户。
            BeginEncoderProbe();
        }

        #region 界面构建

        private void InitializeEditorControls()
        {
            _surface.Composition = _working;
            _surface.VideoWidth = 1280;
            _surface.VideoHeight = 720;
            _surface.ShowAllWindows = true;

            _syncing = true;
            try
            {
                _cboEncoder.Items.AddRange(new object[]
                {
                    AutoEncoderLabel, "libx264", "h264_nvenc", "h264_qsv", "h264_amf"
                });
                _cboPreset.Items.AddRange(new object[]
                {
                    "ultrafast", "superfast", "veryfast", "faster", "fast", "medium", "slow", "slower", "veryslow"
                });
                foreach (OverlayAnchor anchor in Enum.GetValues(typeof(OverlayAnchor)))
                    _cboAnchor.Items.Add(OverlayElement.AnchorText(anchor));
                foreach (var preset in OverlayTextPresets.All)
                    _cboTextPreset.Items.Add(preset);
                FillInstalledFonts(_cboFontFamily);
            }
            finally
            {
                _syncing = false;
            }
        }

        /// <summary>
        /// 用本机已安装字体填充字体下拉框。按名字排序去重，常用的中文字体排前面。
        /// </summary>
        private static void FillInstalledFonts(ComboBox combo)
        {
            var names = new System.Collections.Generic.List<string>();
            try
            {
                using (var fonts = new System.Drawing.Text.InstalledFontCollection())
                {
                    foreach (var family in fonts.Families)
                    {
                        if (!string.IsNullOrEmpty(family.Name)) names.Add(family.Name);
                    }
                }
            }
            catch
            {
                // 枚举失败时至少给几个常见项。
            }

            if (names.Count == 0)
                names.AddRange(new[] { "微软雅黑", "黑体", "宋体", "Arial" });

            names.Sort(System.StringComparer.OrdinalIgnoreCase);

            // 常用中文字体提到最前面，方便选用。
            var preferred = new[] { "微软雅黑", "黑体", "宋体", "SimHei", "Microsoft YaHei", "SimSun" };
            foreach (var p in preferred)
            {
                var hit = names.Find(n => string.Equals(n, p, System.StringComparison.OrdinalIgnoreCase));
                if (hit != null && combo.Items.IndexOf(hit) < 0)
                {
                    combo.Items.Add(hit);
                    names.Remove(hit);
                }
            }

            foreach (var name in names)
            {
                if (combo.Items.IndexOf(name) < 0) combo.Items.Add(name);
            }
        }

        /// <summary>
        /// 尝试把下拉框选中项设为指定字体名，找不到返回 false（调用方用 Text 兜底）。
        /// </summary>
        private static bool SetComboValue(ComboBox combo, string value)
        {
            if (combo == null || string.IsNullOrEmpty(value)) return false;

            for (var i = 0; i < combo.Items.Count; i++)
            {
                if (string.Equals(combo.Items[i] as string, value, System.StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }

        #endregion

        #region 数据 ↔ 控件同步

        /// <summary>主选中元素（多选时属性面板显示的那个）。</summary>
        private OverlayElement CurrentElement
        {
            get
            {
                var primary = _surface.SelectedElement;
                if (primary != null && _working.Elements.Contains(primary)) return primary;

                var index = _lstElements.SelectedIndex;
                return index >= 0 && index < _working.Elements.Count ? _working.Elements[index] : null;
            }
        }

        private void RefreshElementList()
        {
            var keepIndex = _lstElements.SelectedIndex;

            _syncing = true;
            try
            {
                _lstElements.BeginUpdate();
                _lstElements.Items.Clear();

                foreach (var element in _working.Elements)
                {
                    var text = element == null ? "(空)" : element.Describe();
                    if (element != null && !element.Visible) text = "［已隐藏］" + text;
                    _lstElements.Items.Add(text);
                }

                _lstElements.EndUpdate();

                if (_working.Elements.Count > 0)
                {
                    _lstElements.SelectedIndex = keepIndex >= 0 && keepIndex < _working.Elements.Count
                        ? keepIndex
                        : 0;
                }
            }
            finally
            {
                _syncing = false;
            }

            // 列表重建后：画布还选着的元素（可能多个）重新高亮；画布没选中时跟列表焦点项。
            if (_surface.SelectedElements.Count > 0 && _surface.SelectedElements.All(el => _working.Elements.Contains(el)))
                SyncListFromSurface();
            else
                SyncSurfaceFromList();

            RefreshPropertyPanel();
        }

        private void RefreshGlobalControls()
        {
            _syncing = true;
            try
            {

                SelectOrAdd(_cboEncoder, EncoderToUi(_working.VideoEncoder));
                SelectOrAdd(_cboPreset, _working.VideoPreset);
                SetNumeric(_numCrf, _working.VideoCrf);

                var usableForSample = _mediaService != null &&
                                      !string.IsNullOrEmpty(_sampleSource) &&
                                      File.Exists(_sampleSource);

                _btnSample.Enabled = usableForSample;
                _btnMarkStart.Enabled = HasPlaybackClock;
                _btnMarkEnd.Enabled = HasPlaybackClock;

                if (!usableForSample)
                {
                    _lblSampleResult.Text = _mediaService == null || string.IsNullOrEmpty(_sampleSource)
                        ? "（先在左侧素材库选择一个视频）"
                        : "（样片源文件不存在）";
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        private void RefreshPropertyPanel()
        {
            var element = CurrentElement;

            _syncing = true;
            try
            {
                var has = element != null;

                _chkVisible.Enabled = has;
                _cboAnchor.Enabled = has;
                _numMarginX.Enabled = has;
                _numMarginY.Enabled = has;
                _chkTimeWindow.Enabled = has;
                _numStart.Enabled = has;
                _numEnd.Enabled = has;
                _btnDelete.Enabled = has;
                _btnUp.Enabled = has;
                _btnDown.Enabled = has;
                _btnMarkStart.Enabled = has && HasPlaybackClock;
                _btnMarkEnd.Enabled = has && HasPlaybackClock;

                _tabElementProps.Enabled = has;
                _pnlText.Enabled = has && element.Kind == OverlayElementKind.Text;
                _tabPageImage.Enabled = has && element.Kind == OverlayElementKind.Image;
                _pnlMask.Enabled = has && element.Kind == OverlayElementKind.Mask;

                if (!has)
                {
                    _lblElementSummary.Text = "还没有元素。点「加图片」放台标，「加文字」做片头，「加遮罩」做公告条 / 标题底板。";
                    return;
                }

                _lblElementSummary.Text = string.Format("{0}　·　{1}",
                    element.Kind == OverlayElementKind.Image ? "图片元素"
                        : element.Kind == OverlayElementKind.Mask ? "遮罩元素" : "文字元素",
                    OverlayElement.AnchorText(element.Anchor));

                _chkVisible.Checked = element.Visible;
                _cboAnchor.SelectedIndex = (int)element.Anchor;
                UpdateMarginLabels(element.Anchor);
                SetNumeric(_numMarginX, element.MarginX);
                SetNumeric(_numMarginY, element.MarginY);

                _chkTimeWindow.Checked = element.HasTimeWindow;
                SetNumericDecimal(_numStart, (decimal)element.StartSeconds);
                SetNumericDecimal(_numEnd, (decimal)element.EndSeconds);
                _chkRepeat.Checked = element.Repeat;
                SetNumericDecimal(_numRepeatInterval, (decimal)element.RepeatIntervalSeconds);
                SetNumericDecimal(_numRepeatStay, (decimal)element.RepeatStaySeconds);
                SetNumericDecimal(_numFadeIn, (decimal)element.FadeInSeconds);
                SetNumericDecimal(_numFadeOut, (decimal)element.FadeOutSeconds);
                UpdateTimeControlsEnabled();
                SelectPropertyPageFor(element);

                if (element.Kind == OverlayElementKind.Mask)
                {
                    FillMaskPanel(element);
                }
                else if (element.Kind == OverlayElementKind.Image)
                {
                    _txtImagePath.Text = element.ImagePath;
                    SetNumericDecimal(_numRelativeWidth, (decimal)(element.RelativeWidth * 100));
                    SetNumericDecimal(_numOpacity, (decimal)(element.Opacity * 100));
                }
                else
                {
                    _txtText.Text = element.Text;
                    if (!SetComboValue(_cboFontFamily, element.FontFamily))
                    _cboFontFamily.Text = element.FontFamily;
                    SetNumeric(_numFontSize, element.FontSizePx);
                    SetNumeric(_numBorderWidth, element.BorderWidthPx);
                    _chkShadow.Checked = element.Shadow;

                    _btnFillColor.BackColor = OverlayRenderer.ParseColor(element.FillColor, Color.DodgerBlue);
                    _btnFillColor.Text = element.FillColor;
                    _btnFillColor.ForeColor = ContrastText(_btnFillColor.BackColor);

                    _btnBorderColor.BackColor = OverlayRenderer.ParseColor(element.BorderColor, Color.White);
                    _btnBorderColor.Text = element.BorderColor;
                    _btnBorderColor.ForeColor = ContrastText(_btnBorderColor.BackColor);

                    _cboTextPreset.SelectedIndex = MatchPreset(element);
                }
            }
            finally
            {
                _syncing = false;
            }

            // 主选中不在当前多选里（比如列表单击）时才改画布选中，否则会把多选冲掉。
            if (element != null && !_surface.SelectedElements.Contains(element)) _surface.SelectedElement = element;
            ApplyMultiSelectionPanelState();
            _surface.Invalidate();
        }

        /// <summary>按时段 / 按间隔：没勾的那一组数值变灰，避免以为改了会生效。</summary>
        private void UpdateTimeControlsEnabled()
        {
            var on = _tabElementProps.Enabled;
            _numStart.Enabled = on && _chkTimeWindow.Checked;
            _numEnd.Enabled = on && _chkTimeWindow.Checked;
            _numRepeatInterval.Enabled = on && _chkRepeat.Checked;
            _numRepeatStay.Enabled = on && _chkRepeat.Checked;
        }

        /// <summary>选中元素时，「文本 / 图片 / 遮罩」页自动切到对应类型（位置 / 时间 / 动画页不动）。</summary>
        private void SelectPropertyPageFor(OverlayElement element)
        {
            if (element == null) return;
            var current = _tabElementProps.SelectedTab;
            var typePage = element.Kind == OverlayElementKind.Text ? _tabPageText
                : element.Kind == OverlayElementKind.Image ? _tabPageImage : _tabPageMask;
            if (current == _tabPageText || current == _tabPageImage || current == _tabPageMask)
                _tabElementProps.SelectedTab = typePage;
        }

        /// <summary>深/浅背景上自动选黑字或白字，否则蓝底黑字根本看不清。</summary>
        private static Color ContrastText(Color background)
        {
            var luminance = (0.299 * background.R + 0.587 * background.G + 0.114 * background.B) / 255.0;
            return luminance > 0.55 ? Color.Black : Color.White;
        }

        /// <summary>下拉框里代表「自动」的那一项文字。</summary>
        private const string AutoEncoderLabel = "自动（推荐）";

        /// <summary>配置值 → 下拉框显示文字。</summary>
        private static string EncoderToUi(string value)
        {
            return string.IsNullOrWhiteSpace(value) ||
                   string.Equals(value, OverlayComposition.AutoEncoder, StringComparison.OrdinalIgnoreCase)
                ? AutoEncoderLabel
                : value;
        }

        /// <summary>下拉框显示文字 → 配置值。</summary>
        private static string EncoderFromUi(string selected)
        {
            if (string.IsNullOrWhiteSpace(selected)) return OverlayComposition.AutoEncoder;

            return string.Equals(selected, AutoEncoderLabel, StringComparison.Ordinal)
                ? OverlayComposition.AutoEncoder
                : selected;
        }

        private static void SelectOrAdd(ComboBox combo, string value)
        {
            var index = combo.Items.IndexOf(value);
            if (index < 0 && !string.IsNullOrEmpty(value))
            {
                combo.Items.Add(value);
                index = combo.Items.Count - 1;
            }

            combo.SelectedIndex = index < 0 ? 0 : index;
        }

        /// <summary>
        /// 设 NumericUpDown 的值。
        /// <para>夹到区间内再赋：控件在区间外赋值会抛异常，而值可能来自用户手改的配置文件。</para>
        /// </summary>
        private static void SetNumeric(NumericUpDown numeric, int value)
        {
            SetNumericDecimal(numeric, value);
        }

        private static void SetNumericDecimal(NumericUpDown numeric, decimal value)
        {
            if (value < numeric.Minimum) value = numeric.Minimum;
            if (value > numeric.Maximum) value = numeric.Maximum;
            numeric.Value = value;
        }

        /// <summary>找出和当前元素样式一致的预设，找不到返回 -1。</summary>
        private static int MatchPreset(OverlayElement element)
        {
            var presets = OverlayTextPresets.All;
            for (var i = 0; i < presets.Count; i++)
            {
                var preset = presets[i];
                if (string.Equals(preset.FontFamily, element.FontFamily, StringComparison.Ordinal) &&
                    preset.FontSizePx == element.FontSizePx &&
                    string.Equals(preset.FillColor, element.FillColor, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(preset.BorderColor, element.BorderColor, StringComparison.OrdinalIgnoreCase) &&
                    preset.BorderWidthPx == element.BorderWidthPx &&
                    preset.Shadow == element.Shadow)
                {
                    return i;
                }
            }

            return -1;
        }

        #endregion

        #region 事件

        private void OnGlobalChanged(object sender, EventArgs e)
        {
            if (_syncing) return;

            _working.VideoEncoder = EncoderFromUi(_cboEncoder.SelectedItem as string);
            _working.VideoPreset = _cboPreset.SelectedItem as string ?? "veryfast";
            _working.VideoCrf = (int)_numCrf.Value;

            _surface.Invalidate();
            UpdatePreviewOverlay();
        }

        private void OnListSelectionChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            SyncSurfaceFromList();
            RefreshPropertyPanel();
        }

        private void OnSurfaceSelectionChanged(object sender, EventArgs e)
        {
            if (_syncing) return;

            // 画布上的选中（单选 / Ctrl 多选 / 框选）同步到元素列表的多选高亮。
            SyncListFromSurface();
            RefreshPropertyPanel();
        }

        /// <summary>画布上拖动结束：把新的锚点/边距同步回属性面板，并刷新列表描述。</summary>
        private bool HasPlaybackClock
        {
            get
            {
                // 修改：使用会话状态而不是 _playbackHost.Visible
                return (_previewPlayer != null && _previewPlayer.IsAvailable && _previewSessionActive) ||
                       _currentTimeProvider != null;
            }
        }

        private void OnSurfaceElementMoved(object sender, EventArgs e)
        {
            RefreshElementListText();
            RefreshPropertyPanel();
            UpdatePreviewOverlay();
        }

        private void OnShowAllWindowsChanged(object sender, EventArgs e)
        {
            _surface.ShowAllWindows = _chkShowAllWindows.Checked;
            _surface.Invalidate();
        }

        private void OnMarkStartClick(object sender, EventArgs e)
        {
            MarkCurrentTime(true);
        }

        private void OnMarkEndClick(object sender, EventArgs e)
        {
            MarkCurrentTime(false);
        }

        private void OnPickFillColorClick(object sender, EventArgs e)
        {
            PickColor(true);
        }

        private void OnPickBorderColorClick(object sender, EventArgs e)
        {
            PickColor(false);
        }

        private static bool IsHorizontalCenter(OverlayAnchor a)
        {
            return a == OverlayAnchor.TopCenter || a == OverlayAnchor.Center || a == OverlayAnchor.BottomCenter;
        }

        private static bool IsVerticalCenter(OverlayAnchor a)
        {
            return a == OverlayAnchor.MiddleLeft || a == OverlayAnchor.Center || a == OverlayAnchor.MiddleRight;
        }

        /// <summary>水平/垂直标签随锚点变化，告诉用户这个数现在代表什么。</summary>
        private void UpdateMarginLabels(OverlayAnchor anchor)
        {
            lblMarginTitle.Text = IsHorizontalCenter(anchor) ? "水平±" : "水平";
            lblPositionTitle.Text = IsVerticalCenter(anchor) ? "垂直±" : "垂直";
        }

        /// <summary>选择预设锚点时使用的边距（720p 基准像素），与新建元素的默认值一致。</summary>
        private const int DefaultAnchorMargin = 24;

        private void OnElementPropertyChanged(object sender, EventArgs e)
        {
            if (_syncing) return;

            if (ApplyBulkPropertyChange()) return;   // 多选：只改共有属性，应用到全部选中

            var element = CurrentElement;
            if (element == null) return;

            PushUndo(sender);

            element.Visible = _chkVisible.Checked;

            var anchorIndex = _cboAnchor.SelectedIndex;
            var anchorChanged = false;
            if (anchorIndex >= 0 && Enum.IsDefined(typeof(OverlayAnchor), anchorIndex) &&
                element.Anchor != (OverlayAnchor)anchorIndex)
            {
                element.Anchor = (OverlayAnchor)anchorIndex;
                anchorChanged = true;
            }

            if (anchorChanged)
            {
                // ⚠️ 边距是"相对当前锚点"的距离。拖动后边距记录的是拖到的位置
                // （比如靠右锚点下 MarginX = 900），切换到别的预设锚点时如果沿用这个值，
                // 元素会被推到离新锚点 900 像素的地方 —— 表现为"手动移动过之后预设位置全错"。
                // 所以用户主动选预设锚点时，边距恢复成默认值，元素准确落到预设位置。
                // 居中的方向归零（正好在中线上），靠边的方向用默认边距。
                element.MarginX = IsHorizontalCenter(element.Anchor) ? 0 : DefaultAnchorMargin;
                element.MarginY = IsVerticalCenter(element.Anchor) ? 0 : DefaultAnchorMargin;

                _syncing = true;
                try
                {
                    SetNumeric(_numMarginX, element.MarginX);
                    SetNumeric(_numMarginY, element.MarginY);
                }
                finally
                {
                    _syncing = false;
                }
            }
            else
            {
                element.MarginX = (int)_numMarginX.Value;
                element.MarginY = (int)_numMarginY.Value;
            }

            element.HasTimeWindow = _chkTimeWindow.Checked;
            element.StartSeconds = (double)_numStart.Value;
            element.EndSeconds = (double)_numEnd.Value;
            element.Repeat = _chkRepeat.Checked;
            element.RepeatIntervalSeconds = (double)_numRepeatInterval.Value;
            element.RepeatStaySeconds = (double)_numRepeatStay.Value;
            element.FadeInSeconds = (double)_numFadeIn.Value;
            element.FadeOutSeconds = (double)_numFadeOut.Value;
            UpdateTimeControlsEnabled();

            if (element.Kind == OverlayElementKind.Mask)
            {
                ReadMaskPanel(element);
            }
            else if (element.Kind == OverlayElementKind.Image)
            {
                element.RelativeWidth = (double)_numRelativeWidth.Value / 100.0;
                element.Opacity = (double)_numOpacity.Value / 100.0;
            }
            else
            {
                element.Text = _txtText.Text;
                element.FontFamily = _cboFontFamily.Text;
                element.FontSizePx = (int)_numFontSize.Value;
                element.BorderWidthPx = (int)_numBorderWidth.Value;
                element.Shadow = _chkShadow.Checked;
            }

            element.Normalize();

            RefreshElementListText();
            _surface.Invalidate();
            UpdatePreviewOverlay();
        }

        /// <summary>只刷新列表文字，不动选中项（刷新整个列表会把光标位置弄丢）。</summary>
        private void RefreshElementListText()
        {
            _syncing = true;
            try
            {
                for (var i = 0; i < _working.Elements.Count && i < _lstElements.Items.Count; i++)
                {
                    var element = _working.Elements[i];
                    if (element == null) continue;

                    var text = element.Describe();
                    if (!element.Visible) text = "［已隐藏］" + text;

                    // 图片文件不见了要当场告诉用户，别等下载完才发现水印没烧上。
                    // 这个磁盘检查放在 UI 层：Models 里的 IsRenderable 刻意不碰磁盘，
                    // 理由见 OverlayElement.IsRenderable 的注释。
                    if (element.Visible &&
                        element.Kind == OverlayElementKind.Image &&
                        !string.IsNullOrWhiteSpace(element.ImagePath) &&
                        !File.Exists(element.ImagePath))
                    {
                        text += "［图片缺失］";
                    }

                    _lstElements.Items[i] = text;
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnTextPresetChanged(object sender, EventArgs e)
        {
            if (_syncing) return;

            var preset = _cboTextPreset.SelectedItem as OverlayTextPreset;
            var element = CurrentElement;
            if (preset == null || element == null) return;

            PushUndo(null);
            preset.ApplyTo(element);
            RefreshPropertyPanel();
            _surface.Invalidate();
            UpdatePreviewOverlay();
        }

        private void OnAddImage(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "选择水印图片";
                dialog.Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*";

                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                var element = OverlayTextPresets.CreateImageElement(dialog.FileName);
                AddElement(element);

                // 换了图必须让渲染器的缓存失效，否则预览一直显示上一张。
                OverlayRenderer.InvalidateImage(dialog.FileName);
            }
        }

        private void OnAddText(object sender, EventArgs e)
        {
            AddElement(OverlayTextPresets.CreateTextElement("欢迎光临"));
        }

        private void AddElement(OverlayElement element)
        {
            PushUndo(null);
            _working.Elements.Add(element);
            RefreshElementList();
            _lstElements.SelectedIndex = _working.Elements.Count - 1;
            _surface.SelectedElement = element;
            _surface.Invalidate();
            UpdatePreviewOverlay();
        }

        private void OnDeleteElement(object sender, EventArgs e)
        {
            var targets = _surface.SelectedElements.ToList();
            if (targets.Count == 0)
            {
                var index = _lstElements.SelectedIndex;
                if (index < 0 || index >= _working.Elements.Count) return;
                targets.Add(_working.Elements[index]);
            }

            PushUndo(null);
            foreach (var target in targets) _working.Elements.Remove(target);

            _surface.SetSelection(null, null);
            RefreshElementList();
            _surface.Invalidate();
            UpdatePreviewOverlay();
        }

        private void OnMoveUp(object sender, EventArgs e)
        {
            MoveElement(-1);
        }

        private void OnMoveDown(object sender, EventArgs e)
        {
            MoveElement(1);
        }

        private void MoveElement(int delta)
        {
            var index = _working.Elements.IndexOf(CurrentElement);
            var target = index + delta;

            if (index < 0 || target < 0 || target >= _working.Elements.Count) return;

            PushUndo(null);

            var element = _working.Elements[index];
            _working.Elements[index] = _working.Elements[target];
            _working.Elements[target] = element;

            RefreshElementList();
            _lstElements.SelectedIndex = target;
            _surface.SelectedElement = element;
            _surface.Invalidate();
        }

        private void OnBrowseImage(object sender, EventArgs e)
        {
            var element = CurrentElement;
            if (element == null || element.Kind != OverlayElementKind.Image) return;

            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "选择水印图片";
                dialog.Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*";

                if (!string.IsNullOrEmpty(element.ImagePath) && File.Exists(element.ImagePath))
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(element.ImagePath);
                    dialog.FileName = Path.GetFileName(element.ImagePath);
                }

                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                element.ImagePath = dialog.FileName;
                element.Normalize();

                OverlayRenderer.InvalidateImage(dialog.FileName);

                RefreshPropertyPanel();
                RefreshElementListText();
                _surface.Invalidate();
            }
        }

        private void PickColor(bool fill)
        {
            var element = CurrentElement;
            if (element == null || element.Kind != OverlayElementKind.Text) return;

            using (var dialog = new ColorDialog())
            {
                dialog.FullOpen = true;
                dialog.Color = OverlayRenderer.ParseColor(
                    fill ? element.FillColor : element.BorderColor, Color.White);

                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                var html = string.Format("#{0:X2}{1:X2}{2:X2}",
                    dialog.Color.R, dialog.Color.G, dialog.Color.B);

                if (fill) element.FillColor = html;
                else element.BorderColor = html;

                element.Normalize();
                RefreshPropertyPanel();
                _surface.Invalidate();
            }
        }

        /// <summary>
        /// 把当前播放时刻填进起点/终点。
        /// <para>
        /// 比让用户手输秒数好用得多：播到片头该出现的地方点一下、该消失的地方再点一下就完事。
        /// </para>
        /// </summary>
        private void MarkCurrentTime(bool start)
        {
            var element = CurrentElement;
            if (element == null || !HasPlaybackClock) return;

            double seconds;
            try
            {
                // 修改：使用会话状态而不是 _playbackHost.Visible
                seconds = _previewPlayer != null && _previewPlayer.IsAvailable && _previewSessionActive
                    ? _previewPlayer.GetTime() / 1000.0
                    : _currentTimeProvider();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "取当前播放位置失败：" + ex.Message, "剪辑",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (seconds < 0) seconds = 0;

            PushUndo(null);

            // 自动打开时间窗口：用户点了"标记"，意图很明确就是要限定时间段，
            // 不该再要求他先去勾一个复选框。
            element.HasTimeWindow = true;

            if (start) element.StartSeconds = seconds;
            else element.EndSeconds = seconds;

            // 起止颠倒会自动纠正（Normalize 里做），但这里顺手把另一头推开一点，
            // 否则标完起点后终点还停在起点，窗口被强制拉成 0.5 秒，看着像没生效。
            if (start && element.EndSeconds <= element.StartSeconds)
                element.EndSeconds = element.StartSeconds + 5;

            element.Normalize();
            RefreshPropertyPanel();
            RefreshElementListText();
            _surface.Invalidate();
            UpdatePreviewOverlay();
        }

        private void OnOkClick(object sender, EventArgs e)
        {
            _working.Enabled = true;
            _working.Normalize();

            foreach (var element in _working.Elements)
            {
                if (element == null || !element.Visible) continue;

                var reason = element.GetSkipReason();

                // 配置本身是完整的，但图片文件读不到 —— 这条 IsRenderable/GetSkipReason
                // 刻意不管（Models 不碰磁盘，理由见 OverlayElement.IsRenderable），
                // 得在 UI 层补上。不提醒的话用户会拿到一个干干净净没水印的文件，
                // 完全不知道是图片路径的问题。
                if (reason == null &&
                    element.Kind == OverlayElementKind.Image &&
                    !string.IsNullOrWhiteSpace(element.ImagePath) &&
                    !File.Exists(element.ImagePath))
                {
                    reason = "的图片文件读不到: " + element.ImagePath;
                }

                if (reason == null) continue;

                MessageBox.Show(this,
                    string.Format("元素「{0}」{1}，导出时会被跳过。", element.Describe(), reason),
                    "剪辑", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // 选中了视频 → 存成它的单独配置；没选 → 存默认模板。失败时窗口保持打开以便重试。
            if (!CommitCurrentClip()) return;

            // 保存不关窗口：继续编辑别的视频。关窗用「关闭」按钮。
            Saved = Saved || _editingClipPath == null;
            ShowClipStatus(_editingClipPath == null
                ? "已保存默认模板。"
                : "已保存「" + Path.GetFileName(_editingClipPath) + "」的单独配置。");
        }

        #endregion

        #region 试烧样片

        /// <summary>
        /// 建议的样片时长：要能覆盖到最后一个时间窗口的结束点，否则用户设了"10–15 秒"
        /// 的片头、样片只烧前 5 秒，什么都看不到，会以为功能坏了。
        /// </summary>
        internal static int SuggestSampleSeconds(OverlayComposition composition)
        {
            if (composition == null) return 5;

            var maxEnd = 0.0;
            foreach (var element in composition.Elements)
            {
                if (element == null || !element.Visible) continue;
                if (element.HasTimeWindow && element.EndSeconds > maxEnd) maxEnd = element.EndSeconds;
            }

            var seconds = (int)Math.Ceiling(maxEnd + 1.0);
            return Math.Max(5, Math.Min(30, seconds));
        }

        private async void OnSampleClick(object sender, EventArgs e)
        {
            if (_mediaService == null || string.IsNullOrEmpty(_sampleSource) || !File.Exists(_sampleSource))
            {
                MessageBox.Show(this, "没有可用的样片源。请先在左侧素材库选择一个视频。",
                    "试烧样片", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!_mediaService.IsFfmpegAvailable)
            {
                MessageBox.Show(this, "ffmpeg 不可用，无法试烧。请在设置里指定 ffmpeg.exe 路径。",
                    "试烧样片", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_working.GetRenderableElements().Count == 0 && !FrameChanges)
            {
                MessageBox.Show(this, "没有可渲染的元素，比例 / 清晰度也没有改动。",
                    "试烧样片", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var seconds = SuggestSampleSeconds(_working);
            var output = Path.Combine(Path.GetTempPath(), "KtvDownloader-overlay-sample.mp4");

            _btnSample.Enabled = false;
            _lblSampleResult.Text = "正在烧录样片…";
            _lblSampleResult.ForeColor = Color.Gray;

            _sampleCts = new CancellationTokenSource();

            var progress = new Progress<double>(percent =>
            {
                // async void 恢复时窗口可能已关闭，控件已释放。
                if (IsDisposed || _lblSampleResult == null) return;
                _lblSampleResult.Text = string.Format("正在烧录样片… {0:0}%", percent);
            });

            try
            {
                var result = await _mediaService.BurnInAsync(
                    _sampleSource, output, _working, VocalOption.KeepBoth, 192,
                    (IProgress<double>)progress, seconds, _sampleCts.Token).ConfigureAwait(true);

                if (result.NothingToBurn)
                {
                    ShowSampleMessage("没有可渲染的元素：" + result.Error, Color.DarkOrange);
                    return;
                }

                if (!result.Success)
                {
                    ShowSampleMessage("烧录失败：" + result.Error, Color.Firebrick);
                    return;
                }

                foreach (var warning in result.Warnings)
                {
                    if (_logger != null) _logger.Warn("试烧样片: " + warning);
                }

                ShowSampleMessage(string.Format("样片已生成（前 {0} 秒），正在打开…{1}",
                    seconds,
                    result.Warnings.Count > 0 ? "　注意：" + result.Warnings[0] : string.Empty),
                    Color.ForestGreen);

                try
                {
                    Process.Start(output);
                }
                catch (Exception ex)
                {
                    ShowSampleMessage("样片已生成但打不开：" + output + "（" + ex.Message + "）", Color.DarkOrange);
                }
            }
            catch (OperationCanceledException)
            {
                ShowSampleMessage("已取消。", Color.Gray);
            }
            catch (Exception ex)
            {
                ShowSampleMessage("试烧异常：" + ex.Message, Color.Firebrick);
                if (_logger != null) _logger.Warn("试烧样片异常: " + ex.Message);
            }
            finally
            {
                // 关窗后 async void 仍会走到 finally，此时控件已释放，访问会抛 ObjectDisposedException。
                if (!IsDisposed && _btnSample != null)
                    _btnSample.Enabled = true;

                if (_sampleCts != null)
                {
                    _sampleCts.Dispose();
                    _sampleCts = null;
                }
            }
        }

        private void ShowSampleMessage(string message, Color color)
        {
            if (IsDisposed) return;

            _lblSampleResult.ForeColor = color;
            _lblSampleResult.Text = message;

            if (_logger != null) _logger.Info("试烧样片: " + message);
        }

        /// <summary>
        /// 探测样片源的真实分辨率，让画布比例和实际视频一致。
        /// <para>
        /// 拿不到就用 720p。画布比例只影响观感，坐标换算始终按元素里存的 720p 基准走，
        /// 所以探不到也不会把水印算歪。
        /// </para>
        /// </summary>
        private async void BeginProbeVideoSize()
        {
            if (_mediaService == null || string.IsNullOrEmpty(_sampleSource) || !File.Exists(_sampleSource))
                return;

            try
            {
                var probe = await _mediaService.ProbeAsync(_sampleSource).ConfigureAwait(true);
                if (IsDisposed || !probe.Usable || !probe.HasVideoSize) return;

                SetSourceSize(probe.DisplayWidth, probe.DisplayHeight, true);
            }
            catch (Exception ex)
            {
                if (_logger != null) _logger.Warn("探测样片分辨率失败: " + ex.Message);
            }
        }

        /// <summary>
        /// 实测本机可用的硬件编码器，把结论显示在编码器下拉框下面。
        /// <para>
        /// 必须在后台跑：一次实测要给每个候选编码器跑一遍 64x64 的微编码，
        /// 几百毫秒起步（nvenc 第一次初始化会话更慢），放在 UI 线程上
        /// 打开对话框就会明显卡一下。
        /// </para>
        /// <para>
        /// 结果只用于<b>告知</b>，不改用户的选择 —— 配置里存的是 <c>auto</c> 还是
        /// 某个具体编码器，由用户在下拉框里决定；这里只是把"auto 到底会挑中谁"
        /// 说出来，否则「自动」两个字对用户没有任何信息量。
        /// </para>
        /// </summary>
        private async void BeginEncoderProbe()
        {
            if (_lblEncoderHint == null) return;

            if (_mediaService == null)
            {
                _lblEncoderHint.Text = "（此入口没有媒体服务，无法实测；烧录时会自动实测）";
                _lblEncoderHint.ForeColor = Color.Gray;
                return;
            }

            _lblEncoderHint.Text = "正在实测本机可用的硬件编码器…";
            _lblEncoderHint.ForeColor = Color.Gray;

            try
            {
                var name = await _mediaService.SuggestVideoEncoderAsync().ConfigureAwait(true);

                if (IsDisposed || _lblEncoderHint == null) return;

                if (string.Equals(name, "libx264", StringComparison.OrdinalIgnoreCase))
                {
                    _lblEncoderHint.Text = "本机实测：没有可用的硬件编码器，「自动」会用 libx264（纯 CPU，最稳）";
                    _lblEncoderHint.ForeColor = Color.Gray;
                }
                else
                {
                    _lblEncoderHint.Text = "本机实测：「自动」会用 " + name + "（硬件加速，比 libx264 快 5–10 倍）";
                    _lblEncoderHint.ForeColor = Color.FromArgb(30, 110, 60);
                }
            }
            catch (Exception ex)
            {
                if (_logger != null) _logger.Warn("实测硬件编码器失败: " + ex.Message);

                if (!IsDisposed && _lblEncoderHint != null)
                {
                    _lblEncoderHint.Text = "本机编码器实测失败，「自动」会用 libx264";
                    _lblEncoderHint.ForeColor = Color.Gray;
                }
            }
        }

        #endregion

        private void UpdatePreviewSourceState()
        {
            if (_sampleSource != null && File.Exists(_sampleSource))
                _lblSampleResult.Text = "视频：" + Path.GetFileName(_sampleSource) + "；播放时可查看叠加效果。";
            else
                _lblSampleResult.Text = "从左侧素材库选择视频（双击直接播放）；停止后可回到画布拖动调整位置。";
        }

        private void OnPreviewPlayClick(object sender, EventArgs e)
        {
            if (_previewPlayer == null || !_previewPlayer.IsAvailable) return;

            // 判断是否在播放会话中（使用状态变量而不是 _playbackHost.Visible）
            if (_previewSessionActive)
            {
                var state = _previewPlayer.GetState();

                // ⚠️ 先看"是不是我们暂停的"，不要依赖 libVLC 的状态码：
                // set_pause 是异步的，刚点完暂停马上再点，状态可能还没变成 4（Paused），
                // 原来要求 state == 4 才 Resume，否则掉进下面的 else 调 StartInlinePreview —— 从头播放。
                if (_isPausedForEdit)
                {
                    _previewPlayer.Resume();
                    _btnPreviewPlay.Text = "暂停";
                    _lblSampleResult.Text = "正在播放；叠加层会随进度和时间段实时变化。";
                    SwitchToPlayMode();
                }
                else if (state == 3 || state == 2 || state == 1) // 正在播放 / 缓冲 / 打开中
                {
                    // 暂停播放
                    _previewPlayer.Pause();
                    _btnPreviewPlay.Text = "继续";
                    
                    // 切换到编辑模式
                    SwitchToEditModeOnPause();
                }
                else if (state == 4) // 被别处暂停（非编辑模式），直接继续
                {
                    _previewPlayer.Resume();
                    _btnPreviewPlay.Text = "暂停";
                }
                else
                {
                    // 只有真正结束 / 停止 / 出错（5、6、7）才从头播放。
                    StartInlinePreview();
                }
                return;
            }

            // 没有活动会话，开始新的预览
            if (string.IsNullOrEmpty(_sampleSource) || !File.Exists(_sampleSource))
            {
                _lblSampleResult.Text = "请先在左侧素材库选择一个视频。";
                if (_txtLibrarySearch != null) _lstLibrary.Focus();
                return;
            }

            StartInlinePreview();
        }

        private void StartInlinePreview()
        {
            if (_previewPlayer == null || !_previewPlayer.IsAvailable) return;
            if (string.IsNullOrEmpty(_sampleSource) || !File.Exists(_sampleSource))
            {
                _lblSampleResult.Text = "视频文件不存在，请重新选择。";
                return;
            }

            _previewVideoSizeKnown = false;
            _surface.Visible = false;
            _playbackHost.Visible = true;
            _playbackHost.BringToFront();
            _playbackHost.CreateControl();
            
            // 设置会话状态
            _previewSessionActive = true;
            _isPausedForEdit = false;

            if (!_previewPlayer.AttachToWindow(_playbackHost.Handle))
            {
                _playbackHost.Visible = false;
                _surface.Visible = true;
                _surface.BringToFront();
                _lblSampleResult.Text = "无法把视频画面绑定到预览区域。";
                return;
            }

            if (!_previewPlayer.Play(_sampleSource))
            {
                _playbackHost.Visible = false;
                _surface.Visible = true;
                _surface.BringToFront();
                _lblSampleResult.Text = "播放失败：无法打开所选视频文件。";
                return;
            }

            _btnPreviewPlay.Text = "暂停";
            LayoutPlaybackHost();
            ApplyPreviewCrop();
            _trackPreview.Enabled = true;
            _previewTimer.Start();
            _lblSampleResult.Text = "正在播放；叠加层会随进度和时间段实时变化。";
            UpdatePreviewOverlay();
            RefreshPropertyPanel();
        }

        /// <summary>
        /// 暂停时切换到编辑模式：显示设计画布并置于播放宿主之上，允许用户直接拖拽元素。
        /// </summary>
        private void SwitchToEditModeOnPause()
        {
            if (_previewPlayer == null || !_previewPlayer.IsAvailable) return;
            
            // 设置暂停编辑状态
            _isPausedForEdit = true;
            
            // 不隐藏播放宿主，只是把画布叠到上面
            _surface.Visible = true;
            _surface.BringToFront();
            
            // 设置画布的当前时间，以便正确显示时间窗口
            var currentTimeSeconds = _previewPlayer.GetTime() / 1000.0;
            _surface.PreviewTimeSeconds = currentTimeSeconds;
            _surface.ShowAllWindows = _chkShowAllWindows.Checked;
            
            // 清除旧背景图
            _surface.FrameBackground = null;
            
            // 尝试截取当前帧作为背景
            try
            {
                var snapshot = _previewPlayer.TakeSnapshot();
                if (snapshot != null)
                {
                    _surface.FrameBackground = snapshot;
                    // 设置背景绘制模式
                    _surface.FrameBackgroundCrop = _working.Aspect != Models.OutputAspect.Original && 
                                                  _working.Fit == Models.OutputFit.Crop;
                }
                else
                {
                    _lblSampleResult.Text = $"已暂停 ({currentTimeSeconds:F1}秒)；背景截图失败，但可以拖拽元素。";
                }
            }
            catch (Exception ex)
            {
                if (_logger != null) _logger.Warn("截图失败: " + ex.Message);
                _lblSampleResult.Text = $"已暂停 ({currentTimeSeconds:F1}秒)；背景截图失败，但可以拖拽元素。";
            }
            
            _surface.Invalidate();
            
            // 隐藏叠加层窗口（画布可见时不需要分层窗口）
            if (_previewOverlay != null && _previewOverlay.Visible)
            {
                _previewOverlay.Hide();
            }
            
            // 刷新属性面板
            RefreshPropertyPanel();
            
            // 更新标签显示（如果截图成功则用默认文本）
            if (_surface.FrameBackground != null)
            {
                _lblSampleResult.Text = $"已暂停 ({currentTimeSeconds:F1}秒)；可以直接在画面上拖拽元素、调整位置。";
            }
        }

        /// <summary>
        /// 从编辑模式切换回播放模式：隐藏画布，继续播放。
        /// </summary>
        private void SwitchToPlayMode()
        {
            if (_previewPlayer == null || !_previewPlayer.IsAvailable) return;
            
            // 清除暂停编辑状态
            _isPausedForEdit = false;
            
            // 隐藏画布，播放宿主已经在底层
            _surface.Visible = false;
            
            // 清除背景图
            _surface.FrameBackground = null;
            
            // 显示叠加层窗口
            UpdatePreviewOverlay();
            
            // 启动计时器（如果需要）
            if (_previewTimer != null && !_previewTimer.Enabled)
            {
                _previewTimer.Start();
            }
        }

        private void OnPreviewStopClick(object sender, EventArgs e)
        {
            StopInlinePreview();
        }

        private void StopInlinePreview()
        {
            if (_previewTimer != null) _previewTimer.Stop();
            if (_previewPlayer != null && _previewPlayer.IsAvailable) _previewPlayer.Stop();
            StopPreviewOverlay();

            _playbackHost.Visible = false;
            _surface.Visible = true;
            _surface.BringToFront();
            _btnPreviewPlay.Text = "播放";
            _trackPreview.Enabled = false;
            _trackPreview.Value = 0;
            _lblPreviewTime.Text = "00:00 / 00:00";
            
            // 重置会话状态并清除背景图
            _previewSessionActive = false;
            _isPausedForEdit = false;
            _surface.FrameBackground = null;
            
            if (!IsDisposed) UpdatePreviewSourceState();
            RefreshPropertyPanel();
        }

        private void OnPreviewSeekMouseDown(object sender, MouseEventArgs e)
        {
            _isSeekingPreview = true;
        }

        private void OnPreviewSeekMouseUp(object sender, MouseEventArgs e)
        {
            _isSeekingPreview = false;
            if (_previewPlayer == null || !_previewPlayer.IsAvailable) return;

            var length = _previewPlayer.GetLength();
            if (length <= 0) return;
            
            var newTime = length * _trackPreview.Value / _trackPreview.Maximum;
            _previewPlayer.SetTime(newTime);
            
            // 在编辑模式下，更新画布的预览时间并重新截图
            if (_isPausedForEdit)
            {
                _surface.PreviewTimeSeconds = newTime / 1000.0;
                
                // 等待libVLC帧更新后重新截图
                System.Threading.Tasks.Task.Delay(100).ContinueWith(t =>
                {
                    if (IsDisposed || !_isPausedForEdit) return;
                    
                    this.Invoke(new Action(() =>
                    {
                        try
                        {
                            var snapshot = _previewPlayer.TakeSnapshot();
                            if (snapshot != null)
                            {
                                _surface.FrameBackground = snapshot;
                                _surface.Invalidate();
                            }
                        }
                        catch (Exception ex)
                        {
                            if (_logger != null) _logger.Warn("seek后截图失败: " + ex.Message);
                        }
                    }));
                });
                
                _surface.Invalidate();
            }
            else
            {
                UpdatePreviewOverlay();
            }
        }

        private void OnPreviewSeekScroll(object sender, EventArgs e)
        {
            if (_previewPlayer == null || !_previewPlayer.IsAvailable) return;

            var length = _previewPlayer.GetLength();
            if (length <= 0) return;
            var position = length * _trackPreview.Value / _trackPreview.Maximum;
            _lblPreviewTime.Text = FormatPreviewTime(position) + " / " + FormatPreviewTime(length);
        }

        private void OnPreviewTimerTick(object sender, EventArgs e)
        {
            // 修改：使用会话状态而不是 _playbackHost.Visible
            if (_previewPlayer == null || !_previewPlayer.IsAvailable || !_previewSessionActive || _isPausedForEdit) return;

            int videoWidth, videoHeight;
            if (!_previewVideoSizeKnown && _previewPlayer.TryGetVideoSize(out videoWidth, out videoHeight))
            {
                SetSourceSize(videoWidth, videoHeight, false);
                _previewVideoSizeKnown = true;
            }

            var length = _previewPlayer.GetLength();
            var position = _previewPlayer.GetTime();
            if (length > 0)
            {
                if (!_isSeekingPreview)
                {
                    var value = (int)Math.Max(0, Math.Min(_trackPreview.Maximum,
                        position * _trackPreview.Maximum / length));
                    _trackPreview.Value = value;
                }
                _lblPreviewTime.Text = FormatPreviewTime(position) + " / " + FormatPreviewTime(length);
            }

            if (_previewPlayer.IsEnded())
            {
                StopInlinePreview();
                _lblSampleResult.Text = "播放结束；可重新播放或修改叠加层。";
                return;
            }

            UpdatePreviewOverlay();
        }

        private static string FormatPreviewTime(long milliseconds)
        {
            var time = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
            return string.Format("{0:00}:{1:00}", (int)time.TotalMinutes, time.Seconds);
        }

        private void UpdatePreviewOverlay()
        {
            // 修改：使用会话状态而不是 _playbackHost.Visible，但排除编辑暂停模式
            if (!_previewSessionActive || _isPausedForEdit || _previewPlayer == null || !_previewPlayer.IsAvailable) return;

            var renderableElements = _working.GetRenderableElements();
            var elementCount = renderableElements.Count;
            // 没有元素时也保留叠加层窗口：播放时视频范围描边仍要显示。
            if (elementCount == 0 && _surface.VideoBorderWidth <= 0)
            {
                if (_previewOverlay != null && !_previewOverlay.IsDisposed && _previewOverlay.Visible)
                    _previewOverlay.Hide();

                _lblSampleResult.Text = "还没有可预览元素；先添加文字或图片，再播放查看效果。";
                return;
            }

            if (_previewOverlay == null || _previewOverlay.IsDisposed)
            {
                _previewOverlay = new OverlayLayeredWindow
                {
                    Composition = _working,
                    VideoWidth = _surface.VideoWidth,
                    VideoHeight = _surface.VideoHeight,
                    IgnoreCompositionSwitches = true,
                    KeepAboveNativeVideo = true,
                    ShowVideoBorder = true
                };
                _previewOverlay.Show(this);
                AttachPreviewOverlayHooks();
            }

            _previewOverlay.VideoWidth = _surface.VideoWidth;
            _previewOverlay.VideoHeight = _surface.VideoHeight;
            // 播放时的描边与画布上的描边用同一组设置（在设计器里改 _surface 的「视频范围」属性即可）。
            _previewOverlay.VideoBorderColor = _surface.VideoBorderColor;
            _previewOverlay.VideoBorderWidth = _surface.VideoBorderWidth;
            _previewOverlay.VideoBorderDashed = _surface.VideoBorderDashed;
            var currentTimeSeconds = _previewPlayer.GetTime() / 1000.0;
            _previewOverlay.CurrentTimeSeconds = currentTimeSeconds;
            _previewOverlay.Redraw();
            RepositionPreviewOverlay();
            var activeElementCount = 0;
            foreach (var element in renderableElements)
            {
                if (OverlayGeometry.IsVisibleAt(element, currentTimeSeconds)) activeElementCount++;
            }

            if (!string.IsNullOrEmpty(_previewOverlay.LastRenderError))
                _lblSampleResult.Text = "叠加层显示失败：" + _previewOverlay.LastRenderError;
            else if (!_previewOverlay.Visible)
                _lblSampleResult.Text = "叠加层窗口未显示；请确认预览区域尺寸有效。";
            else if (elementCount == 0)
                _lblSampleResult.Text = "还没有可预览元素；先添加文字或图片，再播放查看效果。";
            else if (activeElementCount == 0)
                _lblSampleResult.Text = "当前播放位置没有处于显示时间段的元素（共 " + elementCount + " 个）。";
            else
                _lblSampleResult.Text = "叠加预览中（当前 " + activeElementCount + " 个元素，" +
                    _surface.VideoWidth + "×" + _surface.VideoHeight + "）。";
        }

        private void AttachPreviewOverlayHooks()
        {
            if (_previewHooksAttached) return;
            _playbackHost.SizeChanged += OnPreviewHostLayoutChanged;
            Move += OnPreviewHostLayoutChanged;
            Resize += OnPreviewHostLayoutChanged;
            _previewHooksAttached = true;
        }

        private void OnPreviewHostLayoutChanged(object sender, EventArgs e)
        {
            RepositionPreviewOverlay();
        }

        private void RepositionPreviewOverlay()
        {
            // 暂停编辑时叠加层由画布显示；窗口移动/缩放触发的重定位不能把分层窗口又弹出来。
            if (_isPausedForEdit)
            {
                if (_previewOverlay != null && !_previewOverlay.IsDisposed && _previewOverlay.Visible) _previewOverlay.Hide();
                return;
            }

            if (_previewOverlay == null || _previewOverlay.IsDisposed) return;
            if (WindowState == FormWindowState.Minimized || !Visible)
            {
                if (_previewOverlay.Visible) _previewOverlay.Hide();
                return;
            }
            _previewOverlay.Reposition(_playbackHost);
        }

        private void StopPreviewOverlay()
        {
            if (_previewHooksAttached)
            {
                _playbackHost.SizeChanged -= OnPreviewHostLayoutChanged;
                Move -= OnPreviewHostLayoutChanged;
                Resize -= OnPreviewHostLayoutChanged;
                _previewHooksAttached = false;
            }

            if (_previewOverlay == null) return;
            _previewOverlay.Shutdown();
            if (!_previewOverlay.IsDisposed) _previewOverlay.Dispose();
            _previewOverlay = null;
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);

            await VlcWarmup.WaitAsync(20000);
            if (IsDisposed) return;

            if (_logger == null)
            {
                _lblSampleResult.Text = "无法初始化预览播放器：日志服务不可用。";
                return;
            }

            _previewPlayer = new VlcMediaPlayer(_logger);
            if (!_previewPlayer.IsAvailable)
            {
                _lblSampleResult.Text = "视频预览不可用：" + _previewPlayer.ErrorMessage;
                _btnPreviewPlay.Enabled = false;
                _btnPreviewStop.Enabled = false;
                return;
            }

            _previewTimer = new System.Windows.Forms.Timer { Interval = 300 };
            _previewTimer.Tick += OnPreviewTimerTick;
            _btnPreviewPlay.Enabled = true;
            _btnPreviewStop.Enabled = true;
            UpdatePreviewSourceState();
            RefreshPropertyPanel();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (IsExporting)
            {
                var answer = MessageBox.Show(this, "正在导出，关闭窗口会取消剩余的导出。确定关闭吗？",
                    "剪辑", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes) { e.Cancel = true; return; }
                CancelExport();
            }

            // 自动保存：关窗前把当前视频的改动写下来（「取消」只放弃默认模板的改动）。
            if (_editingClipPath != null && DialogResult != DialogResult.OK) CommitCurrentClip();

            StopInlinePreview();
            if (_previewPlayer != null)
            {
                _previewPlayer.Dispose();
                _previewPlayer = null;
            }
            if (_previewTimer != null)
            {
                _previewTimer.Dispose();
                _previewTimer = null;
            }

            if (_sampleCts != null)
            {
                // 关窗时还在烧样片：先把 ffmpeg 停掉，否则它会继续跑并占着输出文件。
                try { _sampleCts.Cancel(); } catch (ObjectDisposedException) { }
                _sampleCts.Dispose();
                _sampleCts = null;
            }

            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_surface != null) _surface.Composition = null;
            }

            base.Dispose(disposing);
        }
    }
}
