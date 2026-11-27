using System;
using System.Collections.Generic;
using System.Linq;
using KtvDownloader.Models;

namespace KtvDownloader.Services
{
    /// <summary>对齐 / 分布方式。</summary>
    public enum AlignMode
    {
        Left,
        Right,
        Top,
        Bottom,
        DistributeHorizontal,
        DistributeVertical
    }

    /// <summary>
    /// 多选元素的对齐与平均分布。<b>纯函数</b>：输入各元素当前在画面上的矩形，
    /// 输出每个元素应该移到的新位置；不碰界面，单元测试可以直接断言。
    /// <para>
    /// <b>为什么对齐后要改锚点：</b>文字的真实宽度只有导出时 ffmpeg（freetype）才知道，
    /// 和预览 GDI+ 量出来的差几个像素。右对齐后锚点改成"靠右"，导出算的是"离右边多远"，
    /// 几行宽度不同的文字导出后右边依然齐；若只存一个算好的左上角坐标，右边会参差。
    /// 所以：左/右对齐改水平锚点，顶/底对齐改垂直锚点，另一方向保持原样；分布不改锚点。
    /// </para>
    /// </summary>
    public static class OverlayAlignment
    {
        /// <summary>
        /// 计算对齐/分布后每个元素的新左上角。
        /// </summary>
        /// <param name="rects">选中元素当前的矩形（顺序与返回值一一对应）。</param>
        /// <param name="mode">对齐方式。</param>
        /// <param name="toFrame">true = 对齐到画面边缘；false = 对齐到选中元素的外接范围。</param>
        /// <param name="frameWidth">画面宽（导出画面像素）。</param>
        /// <param name="frameHeight">画面高。</param>
        public static IList<OverlayRect> Compute(IList<OverlayRect> rects, AlignMode mode, bool toFrame,
            int frameWidth, int frameHeight)
        {
            var result = rects.ToList();
            if (rects.Count == 0) return result;

            var left = toFrame ? 0 : rects.Min(r => r.X);
            var top = toFrame ? 0 : rects.Min(r => r.Y);
            var right = toFrame ? frameWidth : rects.Max(r => r.X + r.Width);
            var bottom = toFrame ? frameHeight : rects.Max(r => r.Y + r.Height);

            switch (mode)
            {
                case AlignMode.Left:
                    for (var i = 0; i < result.Count; i++) result[i] = Move(result[i], left, result[i].Y);
                    break;

                case AlignMode.Right:
                    for (var i = 0; i < result.Count; i++) result[i] = Move(result[i], right - result[i].Width, result[i].Y);
                    break;

                case AlignMode.Top:
                    for (var i = 0; i < result.Count; i++) result[i] = Move(result[i], result[i].X, top);
                    break;

                case AlignMode.Bottom:
                    for (var i = 0; i < result.Count; i++) result[i] = Move(result[i], result[i].X, bottom - result[i].Height);
                    break;

                case AlignMode.DistributeHorizontal:
                    Distribute(result, true, toFrame, left, right);
                    break;

                case AlignMode.DistributeVertical:
                    Distribute(result, false, toFrame, top, bottom);
                    break;
            }

            return result;
        }

        /// <summary>
        /// 平均分布：相邻元素之间的<b>空隙</b>相等（PowerPoint 的做法，大小不一也均匀）。
        /// 对齐到选中范围时两端元素不动；对齐到画面时两端贴住画面边缘，空隙在画面里均分。
        /// </summary>
        private static void Distribute(List<OverlayRect> rects, bool horizontal, bool toFrame, int start, int end)
        {
            var order = Enumerable.Range(0, rects.Count)
                .OrderBy(i => horizontal ? rects[i].X : rects[i].Y)
                .ThenBy(i => i)
                .ToList();

            var minCount = toFrame ? 1 : 3;
            if (order.Count < minCount) return;

            long total = order.Sum(i => (long)(horizontal ? rects[i].Width : rects[i].Height));
            var span = end - start;
            double gap;
            double cursor;

            if (!toFrame)
            {
                // 两端不动：第一个的起点、最后一个的终点固定，中间的空隙均分。
                var first = rects[order[0]];
                var last = rects[order[order.Count - 1]];
                start = horizontal ? first.X : first.Y;
                end = horizontal ? last.X + last.Width : last.Y + last.Height;
                span = end - start;
                gap = (span - total) / (double)(order.Count - 1);
                cursor = start;
            }
            else
            {
                // 对齐到画面：首尾和画面边缘之间也算一个空隙。
                gap = (span - total) / (double)(order.Count + 1);
                cursor = start + gap;
            }

            foreach (var index in order)
            {
                var r = rects[index];
                var position = (int)Math.Round(cursor);
                rects[index] = horizontal ? Move(r, position, r.Y) : Move(r, r.X, position);
                cursor += (horizontal ? r.Width : r.Height) + gap;
            }
        }

        /// <summary>
        /// 把元素放到画面上的指定左上角，反解回"锚点 + 边距"写进元素。
        /// <para>
        /// <paramref name="horizontalEdge"/> / <paramref name="verticalEdge"/>：
        /// -1 = 改成靠左/靠上，1 = 改成靠右/靠下，null = 保持该方向原来的锚点，只重算边距。
        /// 居中方向上的边距是"偏离中线的偏移"（见 <see cref="OverlayGeometry.ResolveRect"/>）。
        /// </para>
        /// </summary>
        public static void Place(OverlayElement element, OverlayRect current, int newX, int newY,
            int? horizontalEdge, int? verticalEdge, int frameWidth, int frameHeight)
        {
            if (element == null) return;

            var vw = frameWidth > 0 ? frameWidth : 1280;
            var vh = frameHeight > 0 ? frameHeight : 720;

            var h = horizontalEdge ?? HorizontalOf(element.Anchor);
            var v = verticalEdge ?? VerticalOf(element.Anchor);
            element.Anchor = Compose(v, h);

            var w = current.Width;
            var hh = current.Height;

            if (h < 0) element.MarginX = Math.Max(0, OverlayGeometry.UnscaleFromVideo(newX, vh));
            else if (h > 0) element.MarginX = Math.Max(0, OverlayGeometry.UnscaleFromVideo(vw - w - newX, vh));
            else element.MarginX = OverlayGeometry.UnscaleFromVideo(newX - (vw - w) / 2, vh);

            if (v < 0) element.MarginY = Math.Max(0, OverlayGeometry.UnscaleFromVideo(newY, vh));
            else if (v > 0) element.MarginY = Math.Max(0, OverlayGeometry.UnscaleFromVideo(vh - hh - newY, vh));
            else element.MarginY = OverlayGeometry.UnscaleFromVideo(newY - (vh - hh) / 2, vh);

            element.Normalize();
        }

        /// <summary>对齐方式对应要改的锚点方向：(水平, 垂直)，null = 不改。</summary>
        public static void EdgesFor(AlignMode mode, out int? horizontal, out int? vertical)
        {
            horizontal = null;
            vertical = null;
            switch (mode)
            {
                case AlignMode.Left: horizontal = -1; break;
                case AlignMode.Right: horizontal = 1; break;
                case AlignMode.Top: vertical = -1; break;
                case AlignMode.Bottom: vertical = 1; break;
            }
        }

        public static int HorizontalOf(OverlayAnchor anchor)
        {
            switch (anchor)
            {
                case OverlayAnchor.TopLeft:
                case OverlayAnchor.MiddleLeft:
                case OverlayAnchor.BottomLeft: return -1;
                case OverlayAnchor.TopRight:
                case OverlayAnchor.MiddleRight:
                case OverlayAnchor.BottomRight: return 1;
                default: return 0;
            }
        }

        public static int VerticalOf(OverlayAnchor anchor)
        {
            switch (anchor)
            {
                case OverlayAnchor.TopLeft:
                case OverlayAnchor.TopCenter:
                case OverlayAnchor.TopRight: return -1;
                case OverlayAnchor.BottomLeft:
                case OverlayAnchor.BottomCenter:
                case OverlayAnchor.BottomRight: return 1;
                default: return 0;
            }
        }

        private static OverlayAnchor Compose(int vertical, int horizontal)
        {
            if (vertical < 0) return horizontal < 0 ? OverlayAnchor.TopLeft : horizontal > 0 ? OverlayAnchor.TopRight : OverlayAnchor.TopCenter;
            if (vertical > 0) return horizontal < 0 ? OverlayAnchor.BottomLeft : horizontal > 0 ? OverlayAnchor.BottomRight : OverlayAnchor.BottomCenter;
            return horizontal < 0 ? OverlayAnchor.MiddleLeft : horizontal > 0 ? OverlayAnchor.MiddleRight : OverlayAnchor.Center;
        }

        private static OverlayRect Move(OverlayRect r, int x, int y)
        {
            return new OverlayRect(x, y, r.Width, r.Height);
        }
    }
}
