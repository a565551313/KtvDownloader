using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using KtvDownloader.Models;
using KtvDownloader.Services;

namespace KtvDownloader.Controls
{
    /// <summary>
    /// 叠加层的设计画布：黑底代表视频画面，上面按真实比例画出各元素，可以直接拖动。
    /// <para>
    /// <b>为什么编辑放在这里、而不是盖在正在播放的视频上：</b>
    /// WinForms 的 <c>BackColor = Color.Transparent</c> 是靠"让父控件先画背景"模拟的，
    /// 而视频是 libVLC 直接往原生 HWND 上画的、根本不经过 <c>panelVideo</c> 的 Paint ——
    /// 把透明控件塞进 panelVideo，透明区域露出来的会是黑底而不是画面。
    /// 真要按像素透明地叠在视频上只能用 <c>UpdateLayeredWindow</c>（见
    /// <see cref="OverlayLayeredWindow"/>），而那玩意儿吃不了鼠标拖拽的交互。
    /// 所以分工是：<b>这里负责编辑（可拖、可点、绝对可靠），视频上那层只负责显示效果。</b>
    /// </para>
    /// <para>
    /// 两边共用 <see cref="OverlayRenderer"/>，所以画出来是一样的。
    /// </para>
    /// </summary>
    public sealed class OverlayDesignSurface : Control
    {
        private OverlayComposition _composition;
        private OverlayElement _selected;

        private int _videoWidth = 1280;
        private int _videoHeight = 720;

        private bool _dragging;
        private bool _hovering;
        private Point _dragMouseOffset;      // 按下时鼠标相对元素左上角的偏移（视频像素）

        /// <summary>拖动结束后触发，调用方在这里保存配置 / 同步属性面板。</summary>
        public event EventHandler ElementMoved;

        /// <summary>选中元素变化时触发。</summary>
        public event EventHandler SelectedElementChanged;

        public OverlayDesignSurface()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);

            BackColor = Color.FromArgb(30, 30, 34);
            DoubleBuffered = true;
            TabStop = true;
        }

        /// <summary>要显示与编辑的配置。设 null 时画布清空。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public OverlayComposition Composition
        {
            get { return _composition; }
            set
            {
                _composition = value;
                Invalidate();
            }
        }

        /// <summary>当前选中的元素。必须是 <see cref="Composition"/> 里的同一个实例。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public OverlayElement SelectedElement
        {
            get { return _selected; }
            set
            {
                if (ReferenceEquals(_selected, value)) return;

                _selected = value;
                Invalidate();

                var handler = SelectedElementChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        /// <summary>视频宽（像素）。只影响画布的纵横比和坐标换算。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int VideoWidth
        {
            get { return _videoWidth; }
            set { _videoWidth = value > 0 ? value : 1280; Invalidate(); }
        }

        /// <summary>视频高（像素）。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int VideoHeight
        {
            get { return _videoHeight; }
            set { _videoHeight = value > 0 ? value : 720; Invalidate(); }
        }

        private Image _frameBackground;
        private bool _frameBackgroundCrop;

        /// <summary>
        /// 帧背景图像（用于暂停编辑时显示当前帧）。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image FrameBackground
        {
            get { return _frameBackground; }
            set
            {
                if (_frameBackground != null && _frameBackground != value)
                {
                    _frameBackground.Dispose();
                }
                _frameBackground = value;
                Invalidate();
            }
        }

        /// <summary>
        /// 帧背景是否按裁切模式绘制（true=居中裁切，false=加黑边）。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool FrameBackgroundCrop
        {
            get { return _frameBackgroundCrop; }
            set { _frameBackgroundCrop = value; Invalidate(); }
        }

        /// <summary>
        /// 用于时间窗口过滤的当前时刻（秒）。
        /// <para>
        /// 编辑时建议配合 <see cref="ShowAllWindows"/> 使用：光按时间过滤的话，
        /// 用户刚打开编辑器、播放头还在 0 秒，设了"10–15 秒"的片头就完全看不见，
        /// 会以为功能坏了。
        /// </para>
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double PreviewTimeSeconds { get; set; }

        /// <summary>true 时忽略时间窗口，所有元素都画出来（编辑态）。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ShowAllWindows { get; set; }

        /// <summary>画布上代表视频画面的那块区域（客户区坐标）。</summary>
        public Rectangle VideoArea => OverlayRenderer.FitRect(_videoWidth, _videoHeight, ClientSize.Width, ClientSize.Height);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var g = e.Graphics;
            var area = VideoArea;

            using (var background = new SolidBrush(Color.Black))
            {
                g.FillRectangle(background, area);
            }

            // 绘制帧背景（如果有）
            if (_frameBackground != null && area.Width > 0 && area.Height > 0)
            {
                DrawFrameBackground(g, area);
            }

            if (_composition == null || area.Width <= 0 || area.Height <= 0) return;

            // 把"视频像素坐标系"映射到画布上那块区域，之后的绘制全部用视频像素，
            // 于是渲染器不需要知道画布有多大 —— 和 ffmpeg 那边用的是同一套数字。
            var state = g.Save();
            g.TranslateTransform(area.X, area.Y);
            g.ScaleTransform(area.Width / (float)_videoWidth, area.Height / (float)_videoHeight);
            g.SetClip(new Rectangle(0, 0, _videoWidth, _videoHeight));

            OverlayRenderer.Render(g, _composition, _videoWidth, _videoHeight,
                PreviewTimeSeconds, _selected, ShowAllWindows);

            g.Restore(state);

            DrawVideoBorder(g, area);
        }

        /// <summary>
        /// 绘制帧背景图像。
        /// </summary>
        private double _frameSourceAspect;

        /// <summary>源视频的显示宽高比（已按 SAR 换算）。0 = 用截图位图自身比例。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double FrameSourceAspect
        {
            get { return _frameSourceAspect; }
            set { _frameSourceAspect = value; Invalidate(); }
        }

        private void DrawFrameBackground(Graphics g, Rectangle area)
        {
            if (_frameBackground == null || area.Width <= 0 || area.Height <= 0) return;

            // ⚠️ 不能用截图位图自己的宽高比：libVLC 截图是"存储像素"（如 720×480），
            // 而画面实际按 SAR 显示成 16:9（854×480）。按 3:2 去等比缩放就会两边莫名多出黑边。
            // 所以按源视频的"显示比例"摆放，截图拉伸填进去 —— 和播放时看到的画面完全一致。
            var aspect = _frameSourceAspect > 0
                ? _frameSourceAspect
                : _frameBackground.Width / (double)Math.Max(1, _frameBackground.Height);
            if (aspect <= 0) return;

            const int unit = 10000;
            var bgWidth = (int)Math.Round(unit * aspect);
            var bgHeight = unit;

            // 计算背景图像的绘制区域
            Rectangle destRect;
            if (_frameBackgroundCrop)
            {
                // 居中裁切模式：等比放大铺满，超出部分裁掉
                var scale = Math.Max(area.Width / (float)bgWidth, area.Height / (float)bgHeight);
                var scaledWidth = (int)(bgWidth * scale);
                var scaledHeight = (int)(bgHeight * scale);
                destRect = new Rectangle(
                    area.X - (scaledWidth - area.Width) / 2,
                    area.Y - (scaledHeight - area.Height) / 2,
                    scaledWidth,
                    scaledHeight);
            }
            else
            {
                // 加黑边模式：等比缩小居中
                var scale = Math.Min(area.Width / (float)bgWidth, area.Height / (float)bgHeight);
                var scaledWidth = (int)(bgWidth * scale);
                var scaledHeight = (int)(bgHeight * scale);
                destRect = new Rectangle(
                    area.X + (area.Width - scaledWidth) / 2,
                    area.Y + (area.Height - scaledHeight) / 2,
                    scaledWidth,
                    scaledHeight);
            }

            // 保存图形状态并设置裁切区域
            var state = g.Save();
            g.SetClip(area);
            
            // 绘制背景图像
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
            g.DrawImage(_frameBackground, destRect);
            
            g.Restore(state);
        }

        /// <summary>
        /// 视频范围描边：让用户看清"视频到哪儿为止"，叠加层出界时一眼就能发现。
        /// <para>描边画在画面<b>内侧</b>（PenAlignment.Inset），不会被控件边缘裁掉，也不改变画面坐标。</para>
        /// </summary>
        private void DrawVideoBorder(Graphics g, Rectangle area)
        {
            if (area.Width <= 0 || area.Height <= 0) return;

            if (_videoBorderWidth > 0)
            {
                using (var pen = new Pen(_videoBorderColor, _videoBorderWidth))
                {
                    pen.Alignment = System.Drawing.Drawing2D.PenAlignment.Inset;
                    if (_videoBorderDashed) pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                    g.DrawRectangle(pen, area.X, area.Y, area.Width - 1, area.Height - 1);
                }
            }

            if (_showVideoSizeLabel)
            {
                var text = _videoWidth + " × " + _videoHeight;
                using (var font = new Font("Microsoft YaHei UI", 8F))
                using (var back = new SolidBrush(Color.FromArgb(160, 0, 0, 0)))
                using (var fore = new SolidBrush(_videoBorderColor))
                {
                    var size = g.MeasureString(text, font);
                    var box = new RectangleF(area.X + _videoBorderWidth + 4, area.Y + _videoBorderWidth + 4,
                        size.Width + 6, size.Height + 2);
                    g.FillRectangle(back, box);
                    g.DrawString(text, font, fore, box.X + 3, box.Y + 1);
                }
            }
        }

        private Color _videoBorderColor = Color.FromArgb(0, 170, 255);
        private int _videoBorderWidth = 2;
        private bool _videoBorderDashed;
        private bool _showVideoSizeLabel = true;

        /// <summary>视频范围描边颜色。</summary>
        [Category("视频范围")]
        [Description("视频画面范围描边的颜色。")]
        [DefaultValue(typeof(Color), "0, 170, 255")]
        public Color VideoBorderColor
        {
            get { return _videoBorderColor; }
            set { _videoBorderColor = value; Invalidate(); }
        }

        /// <summary>视频范围描边宽度（像素），0 = 不描边。</summary>
        [Category("视频范围")]
        [Description("视频画面范围描边的宽度（像素），0 表示不描边。")]
        [DefaultValue(2)]
        public int VideoBorderWidth
        {
            get { return _videoBorderWidth; }
            set { _videoBorderWidth = Math.Max(0, Math.Min(10, value)); Invalidate(); }
        }

        /// <summary>是否用虚线描边。</summary>
        [Category("视频范围")]
        [Description("是否用虚线描边。")]
        [DefaultValue(false)]
        public bool VideoBorderDashed
        {
            get { return _videoBorderDashed; }
            set { _videoBorderDashed = value; Invalidate(); }
        }

        /// <summary>是否在左上角显示视频分辨率。</summary>
        [Category("视频范围")]
        [Description("是否在画面左上角显示视频分辨率（如 1280 × 720）。")]
        [DefaultValue(true)]
        public bool ShowVideoSizeLabel
        {
            get { return _showVideoSizeLabel; }
            set { _showVideoSizeLabel = value; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();

            if (e.Button != MouseButtons.Left || _composition == null) return;

            int vx, vy;
            if (!ToVideoCoordinates(e.Location, out vx, out vy)) return;

            var hit = HitTest(vx, vy);
            SelectedElement = hit;

            if (hit == null)
            {
                _dragging = false;
                return;
            }

            var bounds = GetBounds(hit);
            _dragMouseOffset = new Point(vx - bounds.X, vy - bounds.Y);
            _dragging = true;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            int vx, vy;
            if (!ToVideoCoordinates(e.Location, out vx, out vy))
            {
                UpdateHoverCursor(false);
                return;
            }

            if (_dragging && _selected != null)
            {
                // 拖拽反解回锚点 + 边距（模型里没有"绝对坐标"这个字段，
                // 存锚点是为了换分辨率/换片源时不用重调）。
                var bounds = GetBounds(_selected);
                OverlayGeometry.ApplyDrag(_selected, _videoWidth, _videoHeight,
                    bounds.Width, bounds.Height,
                    vx - _dragMouseOffset.X, vy - _dragMouseOffset.Y);

                Invalidate();
                return;
            }

            UpdateHoverCursor(HitTest(vx, vy) != null);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (!_dragging) return;

            _dragging = false;
            Capture = false;

            var handler = ElementMoved;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        /// <summary>客户区坐标 → 视频像素坐标。落在画面外时返回 false。</summary>
        public bool ToVideoCoordinates(Point clientPoint, out int videoX, out int videoY)
        {
            videoX = 0;
            videoY = 0;

            var area = VideoArea;
            if (area.Width <= 0 || area.Height <= 0) return false;
            if (!area.Contains(clientPoint)) return false;

            videoX = (int)Math.Round((clientPoint.X - area.X) * (double)_videoWidth / area.Width);
            videoY = (int)Math.Round((clientPoint.Y - area.Y) * (double)_videoHeight / area.Height);
            return true;
        }

        /// <summary>命中测试。倒序遍历：列表后面的元素画在上面，也该先被点中。</summary>
        public OverlayElement HitTest(int videoX, int videoY)
        {
            if (_composition == null) return null;

            var elements = _composition.Elements;
            for (var i = elements.Count - 1; i >= 0; i--)
            {
                var element = elements[i];
                if (element == null || !element.Visible) continue;

                var bounds = GetBounds(element);
                if (bounds.Contains(videoX, videoY)) return element;
            }

            return null;
        }

        private Rectangle GetBounds(OverlayElement element)
        {
            // 命中测试需要一个 Graphics 来量文字。CreateGraphics 拿的是屏幕 DC，
            // 量出来的尺寸和 OnPaint 里的一致（同一个 DPI），够用了。
            using (var g = CreateGraphics())
            {
                return OverlayRenderer.GetElementBounds(g, element, _videoWidth, _videoHeight);
            }
        }

        private void UpdateHoverCursor(bool overElement)
        {
            if (overElement == _hovering) return;

            _hovering = overElement;
            Cursor = overElement ? Cursors.SizeAll : Cursors.Default;
        }

        /// <summary>
        /// 清理资源。
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && _frameBackground != null)
            {
                _frameBackground.Dispose();
                _frameBackground = null;
            }
            base.Dispose(disposing);
        }
    }
}
