using System.Linq;
using System.Collections.Generic;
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

        // ── 多选 ──
        // _selected 是"主选中"（属性面板显示它、最后点的那个）；_selection 是全部选中（含主选中）。
        private readonly List<OverlayElement> _selection = new List<OverlayElement>();
        private Point _dragStartVideo;                                   // 整组拖动：按下时的视频坐标
        private Dictionary<OverlayElement, Rectangle> _dragStartBounds;  // 整组拖动：每个元素按下时的矩形
        private bool _marquee;                                           // 正在空白处拉框选择
        private Point _marqueeStart;                                     // 框选起点（客户区坐标）
        private Point _marqueeEnd;
        private List<OverlayElement> _marqueeBase;                       // Ctrl 框选：开始时已有的选中

        /// <summary>开始拖动前触发（调用方据此记一次撤销快照）。</summary>
        public event EventHandler DragStarting;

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
                if (ReferenceEquals(_selected, value) && (_selection.Count <= 1)) return;

                _selected = value;
                _selection.Clear();
                if (value != null) _selection.Add(value);
                Invalidate();

                var handler = SelectedElementChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        /// <summary>全部选中的元素（含主选中），按选中先后排列。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IList<OverlayElement> SelectedElements
        {
            get { return _selection.AsReadOnly(); }
        }

        /// <summary>
        /// 整体替换选中集合（元素列表多选、Ctrl+A、撤销后恢复选中用）。
        /// <paramref name="primary"/> 为主选中，必须在集合里；传 null 时取集合最后一个。
        /// </summary>
        public void SetSelection(IEnumerable<OverlayElement> elements, OverlayElement primary)
        {
            var list = (elements ?? Enumerable.Empty<OverlayElement>())
                .Where(el => el != null && _composition != null && _composition.Elements.Contains(el))
                .Distinct().ToList();

            var newPrimary = primary != null && list.Contains(primary) ? primary : list.LastOrDefault();
            var changed = !ReferenceEquals(newPrimary, _selected) || !list.SequenceEqual(_selection);

            _selection.Clear();
            _selection.AddRange(list);
            _selected = newPrimary;
            Invalidate();

            if (changed)
            {
                var handler = SelectedElementChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        /// <summary>某元素在画面上的矩形（导出画面像素），对齐计算用。</summary>
        public Rectangle GetElementBounds(OverlayElement element)
        {
            return element == null ? Rectangle.Empty : GetBounds(element);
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

            DrawSelection(g, area);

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

            var additive = (ModifierKeys & (Keys.Control | Keys.Shift)) != 0;
            var toggle = (ModifierKeys & Keys.Control) != 0;

            int vx, vy;
            var inside = ToVideoCoordinates(e.Location, out vx, out vy);
            var hit = inside ? HitTest(vx, vy) : null;

            if (hit == null)
            {
                // 空白处：开始拉框。不按 Ctrl/Shift 时先清空选中。
                _dragging = false;
                _marquee = true;
                _marqueeStart = e.Location;
                _marqueeEnd = e.Location;
                _marqueeBase = additive ? _selection.ToList() : new List<OverlayElement>();
                if (!additive) SetSelection(null, null);
                Capture = true;
                return;
            }

            if (toggle && _selection.Contains(hit))
            {
                // Ctrl+点已选中的：移出选中，不拖动。
                var rest = _selection.Where(el => !ReferenceEquals(el, hit)).ToList();
                SetSelection(rest, ReferenceEquals(_selected, hit) ? rest.LastOrDefault() : _selected);
                return;
            }

            if (additive)
            {
                var list = _selection.ToList();
                list.Add(hit);
                SetSelection(list, hit);
            }
            else if (!_selection.Contains(hit))
            {
                SetSelection(new[] { hit }, hit);
            }
            else
            {
                // 点在已选中的组里：保持整组，只把主选中换成它，方便整组拖动。
                SetSelection(_selection.ToList(), hit);
            }

            var bounds = GetBounds(hit);
            _dragMouseOffset = new Point(vx - bounds.X, vy - bounds.Y);
            _dragStartVideo = new Point(vx, vy);
            _dragStartBounds = _selection.ToDictionary(el => el, el => GetBounds(el));
            _dragging = true;
            _dragMoved = false;
            Capture = true;
        }

        private bool _dragMoved;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_marquee)
            {
                _marqueeEnd = e.Location;
                UpdateMarqueeSelection();
                Invalidate();
                return;
            }

            int vx, vy;
            if (!ToVideoCoordinates(ClampToVideoArea(e.Location), out vx, out vy))
            {
                UpdateHoverCursor(false);
                return;
            }

            if (_dragging && _selected != null)
            {
                if (!_dragMoved)
                {
                    _dragMoved = true;
                    var starting = DragStarting;
                    if (starting != null) starting(this, EventArgs.Empty);   // 撤销快照：拖动前的状态
                }

                if (_selection.Count <= 1)
                {
                    // 单个元素：沿用原来的吸附逻辑（拖到哪边就自动换成哪边的锚点）。
                    var bounds = GetBounds(_selected);
                    OverlayGeometry.ApplyDrag(_selected, _videoWidth, _videoHeight,
                        bounds.Width, bounds.Height,
                        vx - _dragMouseOffset.X, vy - _dragMouseOffset.Y);
                }
                else
                {
                    // 整组拖动：所有选中元素平移同样的距离，各自保持原来的锚点，只重算边距。
                    // 平移量整体夹住，保证组里没有元素被推出画面（否则松手后会被各自夹回去，队形就乱了）。
                    var dx = vx - _dragStartVideo.X;
                    var dy = vy - _dragStartVideo.Y;
                    var all = _dragStartBounds.Values.ToList();
                    dx = Math.Max(dx, -all.Min(r => r.X));
                    dx = Math.Min(dx, all.Min(r => _videoWidth - r.Right));
                    dy = Math.Max(dy, -all.Min(r => r.Y));
                    dy = Math.Min(dy, all.Min(r => _videoHeight - r.Bottom));

                    foreach (var pair in _dragStartBounds)
                    {
                        var r = pair.Value;
                        OverlayAlignment.Place(pair.Key, new OverlayRect(r.X, r.Y, r.Width, r.Height),
                            r.X + dx, r.Y + dy, null, null, _videoWidth, _videoHeight);
                    }
                }

                Invalidate();
                return;
            }

            UpdateHoverCursor(HitTest(vx, vy) != null);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (_marquee)
            {
                _marquee = false;
                Capture = false;
                Invalidate();
                return;
            }

            if (!_dragging) return;

            _dragging = false;
            Capture = false;
            _dragStartBounds = null;

            if (!_dragMoved) return;   // 只是点了一下，没动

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

        /// <summary>框选：和拉出的矩形相交的可见元素都选中（Ctrl/Shift 框选在原有选中上追加）。</summary>
        private void UpdateMarqueeSelection()
        {
            if (_composition == null) return;

            var area = VideoArea;
            if (area.Width <= 0 || area.Height <= 0) return;

            var client = NormalizeRect(_marqueeStart, _marqueeEnd);
            var sx = _videoWidth / (double)area.Width;
            var sy = _videoHeight / (double)area.Height;
            var box = new Rectangle(
                (int)Math.Round((client.X - area.X) * sx), (int)Math.Round((client.Y - area.Y) * sy),
                (int)Math.Round(client.Width * sx), (int)Math.Round(client.Height * sy));

            var picked = _marqueeBase.ToList();
            foreach (var element in _composition.Elements)
            {
                if (element == null || !element.Visible || picked.Contains(element)) continue;
                if (box.IntersectsWith(GetBounds(element))) picked.Add(element);
            }

            SetSelection(picked, picked.LastOrDefault());
        }

        private static Rectangle NormalizeRect(Point a, Point b)
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }

        /// <summary>拖动时鼠标跑到画面外也要能继续拖（夹回画面边缘）。</summary>
        private Point ClampToVideoArea(Point p)
        {
            var area = VideoArea;
            if (!_dragging || area.Width <= 0) return p;
            return new Point(Math.Max(area.Left, Math.Min(area.Right - 1, p.X)),
                             Math.Max(area.Top, Math.Min(area.Bottom - 1, p.Y)));
        }

        /// <summary>多选时给每个选中元素画框：主选中实线粗框，其余虚线；框选时画选择框。</summary>
        private void DrawSelection(Graphics g, Rectangle area)
        {
            if (area.Width <= 0 || area.Height <= 0) return;

            var sx = area.Width / (double)_videoWidth;
            var sy = area.Height / (double)_videoHeight;

            if (_selection.Count > 1)
            {
                using (var primaryPen = new Pen(Color.FromArgb(255, 200, 0), 2f))
                using (var otherPen = new Pen(Color.FromArgb(255, 200, 0), 1f))
                {
                    otherPen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                    foreach (var element in _selection)
                    {
                        var r = GetBounds(element);
                        var rect = new Rectangle(area.X + (int)Math.Round(r.X * sx) - 2, area.Y + (int)Math.Round(r.Y * sy) - 2,
                            (int)Math.Round(r.Width * sx) + 3, (int)Math.Round(r.Height * sy) + 3);
                        g.DrawRectangle(ReferenceEquals(element, _selected) ? primaryPen : otherPen, rect);
                    }
                }
            }

            if (_marquee)
            {
                var box = NormalizeRect(_marqueeStart, _marqueeEnd);
                using (var fill = new SolidBrush(Color.FromArgb(40, 0, 170, 255)))
                using (var pen = new Pen(Color.FromArgb(0, 170, 255)))
                {
                    g.FillRectangle(fill, box);
                    g.DrawRectangle(pen, box);
                }
            }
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
