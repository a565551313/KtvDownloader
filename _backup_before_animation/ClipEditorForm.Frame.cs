using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using KtvDownloader.Controls;
using KtvDownloader.Models;
using KtvDownloader.Services;

namespace KtvDownloader.Forms
{
    /// <summary>
    /// 剪辑窗口：导出画面（比例 / 适配方式 / 清晰度）与遮罩元素。
    /// <para>
    /// <b>画布 = 导出后的画面。</b>源视频尺寸经 <see cref="OverlayComposition.ResolveOutputSize"/>
    /// 换算成导出尺寸，设计画布、播放预览上的叠加层、ffmpeg 导出三处都按这个尺寸摆元素，
    /// 所以设了 9:16 + 加黑边，画布看到的就是导出成品的样子。
    /// </para>
    /// <para>
    /// 播放预览时把播放区（<c>_playbackHost</c>）按导出比例摆在画面区中间：
    /// 加黑边 = libVLC 在这个框里等比显示源视频，自然留出黑边；
    /// 居中裁切 = 再让 libVLC 按目标比例裁切，画面铺满。都只影响显示，不改文件。
    /// </para>
    /// </summary>
    public sealed partial class ClipEditorForm
    {
        private int _sourceWidth = 1280;
        private int _sourceHeight = 720;
        private bool _sourceSizeFromProbe;

        private static readonly string[] AspectLabels = { "原比例", "4:3", "3:4", "16:9", "9:16" };
        private static readonly string[] FitLabels = { "加黑边（完整保留画面）", "居中裁切（画面铺满）" };
        private static readonly string[] ResolutionLabels = { "原清晰度", "480p", "720p", "1080p" };
        private static readonly int[] ResolutionValues = { 0, 480, 720, 1080 };

        private void InitializeFrameControls()
        {
            _syncing = true;
            try
            {
                _cboAspect.Items.Clear();
                _cboAspect.Items.AddRange(AspectLabels);
                _cboFit.Items.Clear();
                _cboFit.Items.AddRange(FitLabels);
                _cboResolution.Items.Clear();
                _cboResolution.Items.AddRange(ResolutionLabels);

                _cboAspect.SelectedIndex = (int)_working.Aspect;
                _cboFit.SelectedIndex = (int)_working.Fit;
                _cboResolution.SelectedIndex = Math.Max(0, Array.IndexOf(ResolutionValues, _working.OutputShortSide));
            }
            finally
            {
                _syncing = false;
            }

            _pnlStage.Resize += (s, e) => LayoutPlaybackHost();
            ApplyFrame();
        }

        /// <summary>源视频显示尺寸变了（换素材、探测到真实分辨率）。</summary>
        private void SetSourceSize(int width, int height, bool fromProbe)
        {
            if (width <= 0 || height <= 0) return;
            if (!fromProbe && _sourceSizeFromProbe) return;   // 探测结果（已按 SAR 换算）优先于 VLC 报的存储尺寸

            if (fromProbe) _sourceSizeFromProbe = true;
            _sourceWidth = width;
            _sourceHeight = height;
            ApplyFrame();
        }

        private void OnFrameSettingChanged(object sender, EventArgs e)
        {
            if (_syncing) return;

            if (_cboAspect.SelectedIndex >= 0) _working.Aspect = (OutputAspect)_cboAspect.SelectedIndex;
            if (_cboFit.SelectedIndex >= 0) _working.Fit = (OutputFit)_cboFit.SelectedIndex;
            if (_cboResolution.SelectedIndex >= 0) _working.OutputShortSide = ResolutionValues[_cboResolution.SelectedIndex];
            _working.Normalize();

            ApplyFrame();
        }

        /// <summary>按当前设置算导出尺寸，刷新画布、播放区、裁切与叠加层。</summary>
        private void ApplyFrame()
        {
            int w, h;
            _working.ResolveOutputSize(_sourceWidth, _sourceHeight, out w, out h);

            _surface.VideoWidth = w;
            _surface.VideoHeight = h;
            _cboFit.Enabled = _working.Aspect != OutputAspect.Original;

            // 暂停截图背景：按源视频显示比例摆放（不是截图位图的存储比例），适配方式与导出一致。
            _surface.FrameSourceAspect = _sourceHeight > 0 ? (double)_sourceWidth / _sourceHeight : 0;
            _surface.FrameBackgroundCrop = _working.Aspect != OutputAspect.Original &&
                                           _working.Fit == OutputFit.Crop;

            _lblFrameInfo.Text = string.Format(CultureInfo.InvariantCulture,
                "源 {0}×{1} → 导出 {2}×{3}", _sourceWidth, _sourceHeight, w, h);

            LayoutPlaybackHost();
            ApplyPreviewCrop();
            _surface.Invalidate();
            UpdatePreviewOverlay();
        }

        /// <summary>播放区按导出比例居中摆放在画面区里。</summary>
        private void LayoutPlaybackHost()
        {
            if (_pnlStage == null || _playbackHost == null) return;

            var area = OverlayRenderer.FitRect(_surface.VideoWidth, _surface.VideoHeight,
                _pnlStage.ClientSize.Width, _pnlStage.ClientSize.Height);
            if (area.Width <= 0 || area.Height <= 0) return;

            _playbackHost.Dock = DockStyle.None;
            _playbackHost.Bounds = area;
        }

        private void ApplyPreviewCrop()
        {
            if (_previewPlayer == null || !_previewPlayer.IsAvailable) return;

            var crop = _working.Aspect != OutputAspect.Original && _working.Fit == OutputFit.Crop;
            _previewPlayer.SetCropGeometry(crop
                ? _surface.VideoWidth.ToString(CultureInfo.InvariantCulture) + ":" +
                  _surface.VideoHeight.ToString(CultureInfo.InvariantCulture)
                : null);
        }

        /// <summary>导出时画面是否有变化（只改比例/清晰度、没有元素也可以导出）。</summary>
        private bool FrameChanges
        {
            get { return _working.ChangesFrame(_sourceWidth, _sourceHeight); }
        }

        // ── 遮罩 ───────────────────────────────────────────────────

        private void OnAddMask(object sender, EventArgs e)
        {
            // AddElement 里会记撤销快照。
            AddElement(new OverlayElement
            {
                Kind = OverlayElementKind.Mask,
                Anchor = OverlayAnchor.TopCenter,
                MarginX = 0,
                MarginY = 0,
                MaskWidth = 1.0,
                MaskHeight = 0.12,
                MaskColor = "#000000",
                Opacity = 0.6
            });
        }

        private void OnPickMaskColorClick(object sender, EventArgs e)
        {
            var element = CurrentElement;
            if (element == null || element.Kind != OverlayElementKind.Mask) return;

            using (var dialog = new ColorDialog())
            {
                dialog.FullOpen = true;
                dialog.Color = OverlayRenderer.ParseColor(element.MaskColor, Color.Black);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                PushUndo(null);
                element.MaskColor = string.Format("#{0:X2}{1:X2}{2:X2}", dialog.Color.R, dialog.Color.G, dialog.Color.B);
                element.Normalize();
            }

            RefreshPropertyPanel();
            RefreshElementListText();
            _surface.Invalidate();
            UpdatePreviewOverlay();
        }

        private void FillMaskPanel(OverlayElement element)
        {
            SetNumericDecimal(_numMaskWidth, (decimal)Math.Round(element.MaskWidth * 100, 1));
            SetNumericDecimal(_numMaskHeight, (decimal)Math.Round(element.MaskHeight * 100, 1));
            SetNumericDecimal(_numMaskOpacity, (decimal)Math.Round(element.Opacity * 100));
            _btnMaskColor.BackColor = OverlayRenderer.ParseColor(element.MaskColor, Color.Black);
            _btnMaskColor.Text = element.MaskColor;
            _btnMaskColor.ForeColor = ContrastText(_btnMaskColor.BackColor);
        }

        private void ReadMaskPanel(OverlayElement element)
        {
            element.MaskWidth = (double)_numMaskWidth.Value / 100.0;
            element.MaskHeight = (double)_numMaskHeight.Value / 100.0;
            element.Opacity = (double)_numMaskOpacity.Value / 100.0;
        }
    }
}
