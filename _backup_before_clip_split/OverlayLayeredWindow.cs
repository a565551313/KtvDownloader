using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KtvDownloader.Models;
using KtvDownloader.Services;

namespace KtvDownloader.Controls
{
    /// <summary>
    /// 盖在视频画面上的叠加层窗口。<b>只负责显示，不接收鼠标。</b>
    /// <para>
    /// <b>为什么不能用普通的透明控件：</b>
    /// WinForms 的 <c>BackColor = Color.Transparent</c> 是靠"让父控件先画背景"模拟的，
    /// 而视频是 libVLC 直接往原生 HWND 上画的，不经过 <c>panelVideo</c> 的 Paint。
    /// 把透明控件放进 panelVideo，透明区域露出来的是黑色背景而不是画面；
    /// 放在 panelVideo 外面当兄弟控件，同样只会露出窗体背景。
    /// 要真按像素透明地叠在一个原生视频窗口上，只有 <c>WS_EX_LAYERED</c> +
    /// <c>UpdateLayeredWindow</c> 这一条路 —— 它把一张 32 位 ARGB 位图直接交给 DWM 合成。
    /// </para>
    /// <para>
    /// <b>为什么加 <c>WS_EX_TRANSPARENT</c> 让它对鼠标透明：</b>
    /// 播放时用户要点视频区域（以及以后可能加的手势），叠加层不能把点击吃掉。
    /// 拖拽调整位置在编辑器的设计画布上做（<see cref="OverlayDesignSurface"/>），
    /// 那边是普通控件，交互可靠得多。
    /// </para>
    /// <para>
    /// 渲染走 <see cref="OverlayRenderer"/>，和编辑器画布、ffmpeg 成品共用同一套几何计算。
    /// </para>
    /// </summary>
    public sealed class OverlayLayeredWindow : Form
    {
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private const int ULW_ALPHA = 0x00000002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;

        private OverlayComposition _composition;
        private int _videoWidth;
        private int _videoHeight;
        private double _currentTimeSeconds;
        private int _consecutiveRenderFailures;

        /// <summary>最近一次重定位或分层提交失败的原因。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string LastRenderError { get; private set; }

        /// <summary>编辑器预览时忽略配置的总开关和预览开关，只按元素本身渲染。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IgnoreCompositionSwitches { get; set; }

        /// <summary>是否强制置于原生视频窗口上方；编辑器失焦时应隐藏该窗口。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool KeepAboveNativeVideo { get; set; }

        /// <summary>
        /// 是否在画面外圈画视频范围描边（只用于剪辑窗口的预览，永远不会烧进视频）。
        /// 描边宽度为 0 时不画。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ShowVideoBorder { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color VideoBorderColor { get; set; } = Color.FromArgb(0, 170, 255);

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int VideoBorderWidth { get; set; } = 2;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool VideoBorderDashed { get; set; }

        /// <summary>要显示的叠加配置。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public OverlayComposition Composition
        {
            get { return _composition; }
            set { _composition = value; Redraw(); }
        }

        /// <summary>视频宽（像素）。由播放器或探测结果提供。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int VideoWidth
        {
            get { return _videoWidth; }
            set { _videoWidth = value; }
        }

        /// <summary>视频高（像素）。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int VideoHeight
        {
            get { return _videoHeight; }
            set { _videoHeight = value; }
        }

        /// <summary>当前播放时刻（秒），用于时间窗口过滤。播放进度定时器每跳一次就设一次。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double CurrentTimeSeconds
        {
            get { return _currentTimeSeconds; }
            set
            {
                if (Math.Abs(_currentTimeSeconds - value) < 0.01) return;

                _currentTimeSeconds = value;
                Redraw();
            }
        }

        public OverlayLayeredWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            ControlBox = false;
            MaximizeBox = false;
            MinimizeBox = false;
            Text = string.Empty;
            Size = new Size(1, 1);
        }

        /// <summary>
        /// 加上分层 + 鼠标穿透 + 不出现在任务栏/Alt-Tab 里。
        /// <para><c>WS_EX_NOACTIVATE</c> 很关键：不然点视频区域会激活这个窗口，
        /// 预览窗体反而失焦，快捷键全失灵。</para>
        /// </summary>
        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return parameters;
            }
        }

        /// <summary>分层窗口自己不需要任何背景绘制，全部由 UpdateLayeredWindow 提交。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        /// <summary>
        /// 贴到宿主控件（<c>panelVideo</c>）上，并且只覆盖画面真正显示的那块区域（去掉黑边）。
        /// <para>
        /// 必须去黑边：libVLC 默认等比缩放居中，上下或左右会有黑边。
        /// 直接把窗口铺满 panelVideo 的话，叠加层会按 panelVideo 的宽高比排版，
        /// 和视频画面差一截 —— 表现为水印"漂"在错误的位置。
        /// </para>
        /// </summary>
        /// <param name="host">承载视频的控件。</param>
        public void Reposition(Control host)
        {
            if (host == null || host.IsDisposed || !host.IsHandleCreated) return;

            try
            {
                var clientSize = host.ClientSize;
                if (clientSize.Width <= 0 || clientSize.Height <= 0 || _videoWidth <= 0 || _videoHeight <= 0)
                {
                    if (Visible) Hide();
                    return;
                }

                var fit = OverlayRenderer.FitRect(_videoWidth, _videoHeight, clientSize.Width, clientSize.Height);
                if (fit.Width <= 0 || fit.Height <= 0)
                {
                    if (Visible) Hide();
                    return;
                }

                var screenOrigin = host.PointToScreen(fit.Location);

                Bounds = new Rectangle(screenOrigin, fit.Size);

                if (!Visible) Show();
                if (KeepAboveNativeVideo)
                {
                    TopMost = true;
                }
                if (KeepAboveNativeVideo && !SetWindowPos(Handle, HWND_TOPMOST,
                    screenOrigin.X, screenOrigin.Y, fit.Width, fit.Height,
                    SWP_NOACTIVATE | SWP_SHOWWINDOW))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "无法将叠加层置于原生视频窗口上方。");
                }
                Redraw();
            }
            catch (Exception ex)
            {
                LastRenderError = ex.Message;
            }
        }

        /// <summary>
        /// 重画并提交给 DWM。
        /// <para>
        /// 每次只画一张和显示区域等大的位图，成本很低（几个元素而已）。
        /// 进度定时器每 300ms 才跳一次，不会造成压力。
        /// </para>
        /// </summary>
        public void Redraw()
        {
            if (!IsHandleCreated) return;

            var width = Width;
            var height = Height;
            if (_composition == null ||
                (!IgnoreCompositionSwitches && (!_composition.Enabled || !_composition.ShowInPreview)))
            {
                // 开关被关掉时要把上一帧清空，否则旧内容会一直残留在画面上。
                ClearLayer(width, height);
                return;
            }

            if (width <= 0 || height <= 0 || _videoWidth <= 0 || _videoHeight <= 0) return;

            try
            {
                LastRenderError = null;
                // 必须是 32bpp **预乘** Alpha：UpdateLayeredWindow 的 AC_SRC_ALPHA 就按预乘解释，
                // 用 Format32bppArgb 的话半透明边缘会出现黑边或者亮边。
                using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
                {
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.FromArgb(0, 0, 0, 0));
                        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                        graphics.ScaleTransform(width / (float)_videoWidth, height / (float)_videoHeight);
                        graphics.SetClip(new Rectangle(0, 0, _videoWidth, _videoHeight));

                        OverlayRenderer.Render(graphics, _composition, _videoWidth, _videoHeight,
                            _currentTimeSeconds, null, false, IgnoreCompositionSwitches);

                        // 描边按窗口像素画（窗口正好覆盖视频画面区域），不受视频坐标缩放影响。
                        if (ShowVideoBorder && VideoBorderWidth > 0)
                        {
                            graphics.ResetTransform();
                            graphics.ResetClip();
                            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                            using (var pen = new Pen(VideoBorderColor, VideoBorderWidth))
                            {
                                pen.Alignment = System.Drawing.Drawing2D.PenAlignment.Inset;
                                if (VideoBorderDashed) pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                                graphics.DrawRectangle(pen, 0, 0, width - 1, height - 1);
                            }
                        }
                    }

                    SubmitLayer(bitmap);
                }

                _consecutiveRenderFailures = 0;
            }
            catch (Exception ex)
            {
                // ⚠️ 以前这里会置一个永久的 _renderFailed 标记：只要失败一次（例如窗口正在
                // 移动/缩放、显示器切换、播放器刚绑定句柄时 UpdateLayeredWindow 偶发失败），
                // 之后所有 Redraw 直接 return，叠加层在本次播放里就再也不出现了。
                // 现在改成只记录错误，下一拍（进度定时器 300ms 一次）自动重试。
                _consecutiveRenderFailures++;
                LastRenderError = ex.Message;
            }
        }

        private void ClearLayer(int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            try
            {
                using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
                {
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.FromArgb(0, 0, 0, 0));
                    }
                    SubmitLayer(bitmap);
                }
            }
            catch (Exception ex)
            {
                LastRenderError = ex.Message;
            }
        }

        private void SubmitLayer(Bitmap bitmap)
        {
            var position = new NativePoint { X = Left, Y = Top };
            var size = new NativeSize { CX = bitmap.Width, CY = bitmap.Height };
            var sourceOrigin = new NativePoint { X = 0, Y = 0 };

            var blend = new BlendFunction
            {
                BlendOp = AC_SRC_OVER,
                BlendFlags = 0,
                SourceConstantAlpha = 255,     // 逐像素 alpha，不再整体调透明度
                AlphaFormat = AC_SRC_ALPHA
            };

            // ⚠️ 不能用 Graphics.FromImage(bitmap).GetHdc()：
            // GDI+ 给出的 HDC 背后是一张临时 DIB，Alpha 通道不会带过去（全是 0），
            // UpdateLayeredWindow(ULW_ALPHA) 按逐像素 alpha 合成 → 整个窗口完全透明，
            // 表现为"编辑画布上能看到元素，一播放视频叠加层就消失"。
            // 正确做法：GetHbitmap 导出带 alpha 的 32 位 DIB，选进内存 DC 再提交。
            var screenDc = GetDC(IntPtr.Zero);
            var memoryDc = IntPtr.Zero;
            var hBitmap = IntPtr.Zero;
            var oldBitmap = IntPtr.Zero;
            try
            {
                memoryDc = CreateCompatibleDC(screenDc);
                hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
                oldBitmap = SelectObject(memoryDc, hBitmap);

                if (!UpdateLayeredWindow(Handle, screenDc, ref position, ref size,
                    memoryDc, ref sourceOrigin, 0, ref blend, ULW_ALPHA))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows 无法提交叠加层透明位图。");
                }
            }
            finally
            {
                if (memoryDc != IntPtr.Zero)
                {
                    if (oldBitmap != IntPtr.Zero) SelectObject(memoryDc, oldBitmap);
                    DeleteDC(memoryDc);
                }
                if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        /// <summary>彻底关掉。调用方（PreviewForm）在关窗时必须调，否则这个窗口会留在屏幕上。</summary>
        public void Shutdown()
        {
            try
            {
                if (Visible) Hide();
                if (IsHandleCreated) Close();
            }
            catch (Exception)
            {
                // 关闭阶段的异常不值得往上抛。
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize
        {
            public int CX;
            public int CY;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool SetWindowPos(
            IntPtr hwnd,
            IntPtr hwndInsertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool UpdateLayeredWindow(
            IntPtr hwnd,
            IntPtr hdcDst,
            ref NativePoint pptDst,
            ref NativeSize psize,
            IntPtr hdcSrc,
            ref NativePoint pprSrc,
            int crKey,
            ref BlendFunction pblend,
            int dwFlags);
    }
}
