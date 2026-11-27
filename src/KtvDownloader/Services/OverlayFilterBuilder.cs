using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using KtvDownloader.Models;

namespace KtvDownloader.Services
{
    /// <summary>
    /// 一个待写入的文本文件（<c>drawtext</c> 用 <c>textfile=</c> 读它，避免多层转义）。
    /// </summary>
    public sealed class OverlayTextFile
    {
        /// <summary>目标路径。</summary>
        public string Path { get; set; }

        /// <summary>文件内容。<b>必须以 UTF-8 无 BOM 写入，换行必须是 LF</b>，见 <see cref="OverlayFilterBuilder"/>。</summary>
        public string Content { get; set; }
    }

    /// <summary>
    /// 构建滤镜图所需的外部资源。抽成接口是为了让 <see cref="OverlayFilterBuilder"/>
    /// 保持纯函数 —— 不读图、不扫字体目录、不写临时文件，全部由调用方提供，于是可以单元测试。
    /// </summary>
    public interface IOverlayAssetResolver
    {
        /// <summary>取图片的自然像素尺寸。失败返回 false（调用方会跳过该元素）。</summary>
        bool TryGetImageSize(string imagePath, out int width, out int height);

        /// <summary>字体名 → 字体文件路径。失败返回 false。</summary>
        bool TryResolveFont(string family, out string filePath, out string warning);

        /// <summary>为一段文本分配一个临时文件路径（只分配，不写入）。</summary>
        string AllocateTextFilePath();
    }

    /// <summary>
    /// 一次烧录的完整渲染计划。<see cref="OverlayFilterBuilder"/> 的产物，
    /// <c>MediaService</c> 照着它拼命令行、写临时文件、收尾清理。
    /// </summary>
    public sealed class OverlayRenderPlan
    {
        /// <summary>
        /// <c>-filter_complex</c> 的完整值（未加外层双引号）。
        /// <see cref="IsEmpty"/> 为 true 时是 null。
        /// </summary>
        public string FilterComplex { get; set; }

        /// <summary>
        /// 需要按顺序追加到命令行的图片输入（主视频之后）。
        /// 第 i 个对应滤镜图里的输入流 <c>[i+1:v]</c>。
        /// </summary>
        public List<string> ImageInputs { get; private set; }

        /// <summary>需要写入的文本文件。ffmpeg 跑完后由调用方删除。</summary>
        public List<OverlayTextFile> TextFiles { get; private set; }

        /// <summary>非致命提示（字体兜底、.ttc 风险等），应记日志并在界面上告知用户。</summary>
        public List<string> Warnings { get; private set; }

        /// <summary>
        /// 是否需要在滤镜主干前插入 scale+setsar=1，把非方形像素视频归一化到显示空间。
        /// 源带 SAR（如 32:27）时为 true，避免成品里的文字/图片被横向拉伸。
        /// </summary>
        public bool NormalizeToSquarePixels { get; set; }

        /// <summary>归一化目标宽（显示像素）。仅当 <see cref="NormalizeToSquarePixels"/> 为 true 时有效。</summary>
        public int NormalizeWidth { get; set; }

        /// <summary>归一化目标高（显示像素）。</summary>
        public int NormalizeHeight { get; set; }

        /// <summary>
        /// 滤镜图最终输出的流标签（形如 <c>v3</c>，不含方括号），调用方用它做 <c>-map</c>。
        /// <para>
        /// 由 <see cref="OverlayFilterBuilder.Build"/> 直接填好。别靠反查 FilterComplex 字符串去猜 ——
        /// 两处各数一遍迟早对不上。
        /// </para>
        /// </summary>
        public string OutputLabel { get; internal set; }

        /// <summary>没有任何可渲染元素 —— 调用方应走普通转码路径，别加 filter_complex。</summary>
        public bool IsEmpty { get; private set; }

        public OverlayRenderPlan()
        {
            ImageInputs = new List<string>();
            TextFiles = new List<OverlayTextFile>();
            Warnings = new List<string>();
            IsEmpty = true;
        }

        internal void MarkNonEmpty()
        {
            IsEmpty = false;
        }
    }

    /// <summary>
    /// 把 <see cref="OverlayComposition"/> 编译成 ffmpeg 的 <c>-filter_complex</c> 图。<b>纯函数</b>。
    /// <para>
    /// <b>为什么所有叠加必须合并进一次 ffmpeg 调用：</b>
    /// 分几趟做等于把视频重编码几遍，时间按倍数涨，画质还要多损失几代。
    /// 所以这里产出的是一张完整的图：图片元素的 <c>scale</c> 支链 + 主干上的
    /// <c>overlay</c>/<c>drawtext</c> 串成一条链，一次跑完。
    /// </para>
    /// <para>
    /// 渲染顺序 = 元素列表顺序，后面的盖在前面的上面。
    /// </para>
    /// <para>
    /// <b>已知的一致性边界</b>：图片元素的坐标是完全确定的（两边都用
    /// <see cref="OverlayGeometry"/> 算出同样的像素值）；文本元素的定位交给 ffmpeg 的
    /// <c>main_w/main_h/w/h</c> 表达式，因为文字渲染后的实际宽高只有 libfreetype 在运行时才知道，
    /// GDI+ 量出来的和它不会完全相等。锚点语义一致，但像素级会有几个字的偏差。
    /// 界面上要用「试烧样片」让用户自己确认，别承诺像素级所见即所得。
    /// </para>
    /// </summary>
    public static class OverlayFilterBuilder
    {
        /// <summary>
        /// 遮罩 / 图片渐变的透明度级数。drawbox 的颜色和 overlay 都不能按时间写表达式，
        /// 所以按透明度切成 N 档，每档一个节点、用 enable 只在对应时间段生效。10 档肉眼已经很平滑。
        /// 文字用 drawtext 自带的 alpha 表达式，是连续的。
        /// </summary>
        private const int FadeSteps = 10;

        /// <summary>多行文本的行距（720p 基准像素）。ffmpeg 默认 0，多行会挤在一起。</summary>
        private const int LineSpacingAt720p = 6;

        /// <summary>投影偏移（720p 基准像素）。</summary>
        private const int ShadowOffsetAt720p = 2;

        /// <summary>投影颜色的不透明度。</summary>
        private const double ShadowOpacity = 0.5;

        /// <summary>
        /// 构建渲染计划。
        /// </summary>
        /// <param name="composition">叠加配置。null 或未启用时返回空计划。</param>
        /// <param name="videoWidth">正片视频宽（像素）。</param>
        /// <param name="videoHeight">正片视频高（像素），用于把 720p 基准尺寸换算过来。</param>
        /// <param name="assets">外部资源提供者。</param>
        public static OverlayRenderPlan Build(
            OverlayComposition composition,
            int videoWidth,
            int videoHeight,
            IOverlayAssetResolver assets,
            int sarWidth = 1,
            int sarHeight = 1,
            string frameFilter = null)
        {
            var plan = new OverlayRenderPlan();

            // 非方形像素：记录归一化目标（显示尺寸），并在滤镜主干前插 scale+setsar=1。
            // videoWidth/Height 此时应已是显示尺寸，SAR≠1 时把视频缩放到该尺寸并置方形像素。
            if (sarWidth > 0 && sarHeight > 0 && sarWidth != sarHeight)
            {
                plan.NormalizeToSquarePixels = true;
                plan.NormalizeWidth = videoWidth;
                plan.NormalizeHeight = videoHeight;
            }

            if (composition == null || !composition.Enabled || assets == null) return plan;

            var elements = composition.GetRenderableElements();
            if (elements.Count == 0 && string.IsNullOrEmpty(frameFilter)) return plan;

            // ── 第一趟：给图片元素分配输入序号，算好尺寸与坐标，生成 scale 支链 ──
            //
            // 输入 0 永远是正片，图片从输入 1 开始按列表顺序排。
            // 支链要先全部声明，后面的主干才能引用它们的标签。
            //
            // ⚠️ 读不到尺寸的元素记进 skipped，**不许改 element.Visible** ——
            // 那是调用方传进来的配置对象，改了就等于这个"纯函数"偷偷污染了全局状态：
            // 用户下次打开编辑器会发现元素莫名其妙被关掉了。
            var branches = new StringBuilder();
            var skipped = new HashSet<OverlayElement>();
            var imageLabels = new Dictionary<OverlayElement, string>();
            var imageRects = new Dictionary<OverlayElement, OverlayRect>();

            foreach (var element in elements)
            {
                if (element.Kind != OverlayElementKind.Image) continue;

                int naturalWidth, naturalHeight;
                if (!assets.TryGetImageSize(element.ImagePath, out naturalWidth, out naturalHeight))
                {
                    plan.Warnings.Add("读不到图片尺寸，已跳过: " + element.ImagePath);
                    skipped.Add(element);
                    continue;
                }

                var ordinal = plan.ImageInputs.Count + 1;
                plan.ImageInputs.Add(element.ImagePath);

                int width, height;
                OverlayGeometry.ResolveImageSize(naturalWidth, naturalHeight,
                    element.RelativeWidth, videoWidth, out width, out height);

                var label = "ov" + ordinal.ToString(CultureInfo.InvariantCulture);

                branches
                    .Append('[').Append(ordinal.ToString(CultureInfo.InvariantCulture)).Append(":v]")
                    .Append("scale=").Append(FfmpegFilterText.Option("w", width))
                    .Append(':').Append(FfmpegFilterText.Option("h", height))
                    .Append(":flags=lanczos");

                // 不透明度 < 1 时才加 colorchannelmixer：aa 是 alpha 通道的乘数。
                // 完全不透明时少一个滤镜节点，省一点编码时间。
                if (element.Opacity < 0.999)
                {
                    branches
                        .Append(",format=rgba,colorchannelmixer=")
                        .Append(FfmpegFilterText.Option("aa", element.Opacity));
                }

                if (OverlayGeometry.BuildAlphaExpression(element) != null)
                {
                    // 渐变：复制成 N 份，每份不同透明度，主干里按时间轮流叠哪一份。
                    branches.Append(",format=rgba,split=").Append(FadeSteps.ToString(CultureInfo.InvariantCulture));
                    for (var s = 1; s <= FadeSteps; s++) branches.Append('[').Append(label).Append("s").Append(s.ToString(CultureInfo.InvariantCulture)).Append(']');
                    branches.Append(';');
                    for (var s = 1; s <= FadeSteps; s++)
                    {
                        branches.Append('[').Append(label).Append("s").Append(s.ToString(CultureInfo.InvariantCulture)).Append("]colorchannelmixer=")
                                .Append(FfmpegFilterText.Option("aa", (double)s / FadeSteps))
                                .Append('[').Append(label).Append("f").Append(s.ToString(CultureInfo.InvariantCulture)).Append("];");
                    }
                }
                else
                {
                    branches.Append('[').Append(label).Append("];");
                }
                imageLabels[element] = label;

                // 坐标是确定的（图片尺寸、视频尺寸都已知），在这里一次算完。
                // 预览端调的是同一个 OverlayGeometry.ResolveImageRect，两边不会漂。
                imageRects[element] = OverlayGeometry.ResolveImageRect(
                    element, naturalWidth, naturalHeight, videoWidth, videoHeight);
            }

            // ── 第二趟：按列表顺序把 overlay / drawtext 串成主干 ──
            var chain = new StringBuilder();
            var current = "0:v";     // 当前视频流标签（第一个节点直接引用主输入）
            var step = 0;

            // 非方形像素（如 720x480 + SAR 32:27）必须先归一化到显示像素，
            // 否则叠加内容在 coded 网格里画成方的，播放器按 SAR 横向放大后变成拉伸的。
            // 归一化后所有 drawtext/overlay 坐标都在方形像素空间，成品不变形。
            if (!string.IsNullOrEmpty(frameFilter))
            {
                // 改比例 / 改清晰度：先把画面变成导出尺寸（setsar=1 顺带处理了非方形像素），
                // 之后所有叠加坐标都在导出画面上算 —— 和剪辑窗口的画布是同一个尺寸。
                chain.Append("[0:v]").Append(frameFilter).Append("[vbase]");
                current = "vbase";
            }
            else if (plan.NormalizeToSquarePixels && plan.NormalizeWidth > 0 && plan.NormalizeHeight > 0)
            {
                // 注意结尾不能带 ';'：下面的元素循环里 if (chain.Length>0) 会自动补分号，
                // 这里再加就会出现 ";;" 空滤镜，ffmpeg 报 "No such filter: ''"。
                chain.Append("[0:v]scale=")
                     .Append(plan.NormalizeWidth.ToString(CultureInfo.InvariantCulture))
                     .Append(':')
                     .Append(plan.NormalizeHeight.ToString(CultureInfo.InvariantCulture))
                     .Append(":flags=lanczos,setsar=1[vbase]");
                current = "vbase";
            }

            foreach (var element in elements)
            {
                if (skipped.Contains(element)) continue;

                var next = "v" + step.ToString(CultureInfo.InvariantCulture);
                string node;

                if (element.Kind == OverlayElementKind.Mask)
                {
                    node = OverlayGeometry.BuildAlphaExpression(element) != null
                        ? BuildSteppedNodes(current, next, element, (input, output, enable, level) =>
                            BuildDrawboxNode(input, output, element, videoWidth, videoHeight, level, enable))
                        : BuildDrawboxNode(current, next, element, videoWidth, videoHeight);
                }
                else if (element.Kind == OverlayElementKind.Image)
                {
                    string label;
                    OverlayRect rect;
                    if (!imageLabels.TryGetValue(element, out label)) continue;
                    if (!imageRects.TryGetValue(element, out rect)) continue;

                    node = OverlayGeometry.BuildAlphaExpression(element) != null
                        ? BuildSteppedNodes(current, next, element, (input, output, enable, level) =>
                            BuildOverlayNode(input, label + "f" + ((int)Math.Round(level * FadeSteps)).ToString(CultureInfo.InvariantCulture),
                                output, rect, element, enable))
                        : BuildOverlayNode(current, label, next, rect, element);
                }
                else
                {
                    node = BuildDrawtextNode(current, next, element, videoHeight, assets, plan);
                    if (node == null) continue;   // 字体解析失败，警告已记进 plan
                }

                if (chain.Length > 0) chain.Append(';');

                chain.Append(node);
                current = next;
                step++;
            }

            if (step == 0 && !string.IsNullOrEmpty(frameFilter))
            {
                // 没有元素但要改比例/清晰度：只输出画面变换节点，照样是一个有效的滤镜图。
                plan.ImageInputs.Clear();
                plan.TextFiles.Clear();
                plan.FilterComplex = chain.ToString();
                plan.OutputLabel = current;
                plan.MarkNonEmpty();
                return plan;
            }

            if (step == 0)
            {
                // 所有元素都被跳过了：清空图片输入，让调用方走普通转码路径。
                // 否则会留下一堆 -i 却没有任何滤镜引用它们，ffmpeg 直接报错退出。
                // 归一化节点也要清掉——它的输出标签 [vbase] 此时没人消费。
                chain.Clear();
                plan.ImageInputs.Clear();
                plan.TextFiles.Clear();
                return plan;
            }

            // 支链在前、主干在后。第一趟里每条支链已自带结尾的 ';'。
            var graph = new StringBuilder();
            graph.Append(branches).Append(chain);

            plan.FilterComplex = graph.ToString();
            plan.OutputLabel = current;
            plan.MarkNonEmpty();
            return plan;
        }

        /// <summary>遮罩 → drawbox（t=fill 实心填充，颜色@不透明度）。</summary>
        private static string BuildDrawboxNode(
            string inputLabel, string outputLabel, OverlayElement element, int videoWidth, int videoHeight,
            double level = 1.0, string enableOverride = null)
        {
            var rect = OverlayGeometry.ResolveMaskRect(element, videoWidth, videoHeight);
            var color = FfmpegFilterText.Color(element.MaskColor, "#000000") + "@" +
                        (element.Opacity * level).ToString("0.###", CultureInfo.InvariantCulture);

            var options = new List<string>
            {
                FfmpegFilterText.Option("x", rect.X),
                FfmpegFilterText.Option("y", rect.Y),
                FfmpegFilterText.Option("w", rect.Width),
                FfmpegFilterText.Option("h", rect.Height),
                FfmpegFilterText.Option("color", color),
                "t=fill"
            };

            var enable = enableOverride ?? OverlayGeometry.BuildEnableExpression(element);
            if (enable != null) options.Add(FfmpegFilterText.QuotedOption("enable", enable));

            return "[" + inputLabel + "]drawbox=" + string.Join(":", options.ToArray()) + "[" + outputLabel + "]";
        }

        /// <summary>
        /// 渐变：生成 N 个串起来的节点，第 i 个只在"透明度落在第 i 档"的时间里生效。
        /// <paramref name="makeNode"/>(输入标签, 输出标签, enable 表达式, 这一档的透明度 0~1)。
        /// </summary>
        private static string BuildSteppedNodes(string inputLabel, string outputLabel, OverlayElement element,
            Func<string, string, string, double, string> makeNode)
        {
            var alpha = OverlayGeometry.BuildAlphaExpression(element);
            var baseEnable = OverlayGeometry.BuildEnableExpression(element);
            var inv = CultureInfo.InvariantCulture;
            var nodes = new List<string>();
            var current = inputLabel;

            for (var s = 1; s <= FadeSteps; s++)
            {
                var lo = (s - 1) / (double)FadeSteps;
                var hi = s / (double)FadeSteps;
                var level = string.Format(inv, "gt({0},{1:0.###})*lte({0},{2:0.###})", alpha, lo, s == FadeSteps ? 1.0001 : hi);
                var enable = baseEnable == null ? level : "(" + baseEnable + ")*" + level;
                var output = s == FadeSteps ? outputLabel : outputLabel + "_" + s.ToString(inv);
                nodes.Add(makeNode(current, output, enable, hi));
                current = output;
            }

            return string.Join(";", nodes.ToArray());
        }

        /// <summary>
        /// 生成"源画面 → 导出画面"的滤镜（缩放 + 加黑边或裁切 + setsar=1）。画面不变时返回 null。
        /// </summary>
        /// <param name="displayWidth">源显示宽（已按 SAR 换算）。</param>
        /// <param name="displayHeight">源显示高。</param>
        public static string BuildFrameFilter(OverlayComposition composition, int displayWidth, int displayHeight,
            out int outputWidth, out int outputHeight)
        {
            outputWidth = displayWidth;
            outputHeight = displayHeight;
            if (composition == null || displayWidth <= 0 || displayHeight <= 0) return null;

            composition.ResolveOutputSize(displayWidth, displayHeight, out outputWidth, out outputHeight);
            if (!composition.ChangesFrame(displayWidth, displayHeight)) return null;

            var w = outputWidth.ToString(CultureInfo.InvariantCulture);
            var h = outputHeight.ToString(CultureInfo.InvariantCulture);

            if (composition.Fit == OutputFit.Crop)
            {
                // 等比放大到能盖满目标，再居中裁掉多余部分。
                return "scale=" + w + ":" + h + ":force_original_aspect_ratio=increase:flags=lanczos," +
                       "crop=" + w + ":" + h + ",setsar=1";
            }

            // 等比缩小到能放进目标，再居中补黑边。
            return "scale=" + w + ":" + h + ":force_original_aspect_ratio=decrease:flags=lanczos," +
                   "pad=" + w + ":" + h + ":(ow-iw)/2:(oh-ih)/2:color=black,setsar=1";
        }

        private static string BuildOverlayNode(
            string inputLabel, string overlayLabel, string outputLabel, OverlayRect rect, OverlayElement element,
            string enableOverride = null)
        {
            var builder = new StringBuilder();

            builder.Append('[').Append(inputLabel).Append(']');
            builder.Append('[').Append(overlayLabel).Append(']');
            builder.Append("overlay=")
                   .Append(FfmpegFilterText.Option("x", rect.X))
                   .Append(':').Append(FfmpegFilterText.Option("y", rect.Y));

            // 图片输入只有一帧，必须让 overlay 重复最后一帧，水印才会全程显示。
            // 注意：eof_action=pass 的语义是「副输入结束后透传主输入、不再叠加」，
            // 并且 ffmpeg framesync 会强制 repeatlast=0 —— 结果是水印只显示一帧就消失。
            // 因此全程水印用 repeat（等价于 overlay 默认的 repeatlast=1）；
            // 有时间窗口的元素靠下面的 enable 表达式控制，不需要动 eof_action。
            builder.Append(":eof_action=repeat");

            var enable = enableOverride ?? OverlayGeometry.BuildEnableExpression(element);
            if (enable != null)
            {
                // ⚠️ 单引号不能省：between(t,0,5) 里的逗号会被 filtergraph 当成滤镜分隔符。
                builder.Append(':').Append(FfmpegFilterText.QuotedOption("enable", enable));
            }

            builder.Append('[').Append(outputLabel).Append(']');
            return builder.ToString();
        }

        private static string BuildDrawtextNode(
            string inputLabel,
            string outputLabel,
            OverlayElement element,
            int videoHeight,
            IOverlayAssetResolver assets,
            OverlayRenderPlan plan)
        {
            string fontFile;
            string warning;
            if (!assets.TryResolveFont(element.FontFamily, out fontFile, out warning))
            {
                plan.Warnings.Add(string.Format("找不到字体「{0}」，已跳过这段文字", element.FontFamily));
                return null;
            }

            if (!string.IsNullOrEmpty(warning) && !plan.Warnings.Contains(warning))
                plan.Warnings.Add(warning);

            // 文本内联进 text= 参数（不再用 textfile=）：
            // 实测本机 ffmpeg 4.2.2 构建有缺陷——单独给 textfile= 会报
            // "Both text and text file provided. Please provide only one"，
            // 导致所有文字叠加试烧必失败。改用 text= 内联，
            // QuoteFilterValue 用单引号包裹并正确转义单引号/冒号/逗号等所有特殊字符，
            // expansion=none 关掉 %{...} 变量展开。
            // 临时文件机制（AllocateTextFilePath）保留备用，当前 drawtext 不使用。
            var fontSize = OverlayGeometry.ScaleForVideo(element.FontSizePx, videoHeight);

            var builder = new StringBuilder();
            builder.Append('[').Append(inputLabel).Append(']');
            builder.Append("drawtext=");

            var options = new List<string>
            {
                FfmpegFilterText.QuotedOption("fontfile", FfmpegFilterText.ToFilterPath(fontFile)),
                FfmpegFilterText.QuotedOption("text", NormalizeNewLines(element.Text)),
                "expansion=none",
                FfmpegFilterText.Option("fontsize", fontSize),
                FfmpegFilterText.Option("fontcolor", FfmpegFilterText.Color(element.FillColor))
            };

            if (element.BorderWidthPx > 0)
            {
                // ffmpeg 的 borderw 是**只向外**扩。GDI+ 预览那边用
                // pen.Width = 2 * borderw 画路径来对齐这个语义
                // （见 Controls/OverlayRenderer.cs，docs §7.6 的一致性边界表）。
                options.Add(FfmpegFilterText.Option("borderw",
                    OverlayGeometry.ScaleForVideo(element.BorderWidthPx, videoHeight)));
                options.Add(FfmpegFilterText.Option("bordercolor",
                    FfmpegFilterText.Color(element.BorderColor)));
            }

            if (element.Shadow)
            {
                var offset = OverlayGeometry.ScaleForVideo(ShadowOffsetAt720p, videoHeight);
                // 颜色后接 @不透明度，是 ffmpeg 颜色规范的一部分。
                options.Add("shadowcolor=0x000000@" +
                            ShadowOpacity.ToString("0.##", CultureInfo.InvariantCulture));
                options.Add(FfmpegFilterText.Option("shadowx", offset));
                options.Add(FfmpegFilterText.Option("shadowy", offset));
            }

            options.Add(FfmpegFilterText.Option("line_spacing",
                OverlayGeometry.ScaleForVideo(LineSpacingAt720p, videoHeight)));

            // 文本的渲染后宽高只有 freetype 知道，所以定位必须用表达式而不是具体数字。
            options.Add(FfmpegFilterText.Option("x", OverlayGeometry.BuildTextPositionExpression(
                element.Anchor, element.MarginX, videoHeight, true)));
            options.Add(FfmpegFilterText.Option("y", OverlayGeometry.BuildTextPositionExpression(
                element.Anchor, element.MarginY, videoHeight, false)));

            var enable = OverlayGeometry.BuildEnableExpression(element);
            if (enable != null)
                options.Add(FfmpegFilterText.QuotedOption("enable", enable));

            // 渐显 / 渐隐：drawtext 的 alpha 支持时间表达式，文字是连续渐变的。
            var alpha = OverlayGeometry.BuildAlphaExpression(element);
            if (alpha != null)
                options.Add(FfmpegFilterText.QuotedOption("alpha", alpha));

            builder.Append(string.Join(":", options.ToArray()));
            builder.Append('[').Append(outputLabel).Append(']');
            return builder.ToString();
        }

        /// <summary>
        /// 换行统一成 LF。
        /// <para>
        /// ⚠️ 不是洁癖：Windows 的多行 TextBox 给的是 <c>\r\n</c>，
        /// 而 drawtext 会把 <c>\r</c> 当成一个普通字符去渲染 ——
        /// 每行末尾多出一个方框（豆腐块）。这个 bug 只有看成品才发现。
        /// </para>
        /// </summary>
        public static string NormalizeNewLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            return text.Replace("\r\n", "\n").Replace('\r', '\n');
        }
    }
}
