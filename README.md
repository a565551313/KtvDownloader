# KtvDownloader

> 📘 **接手本项目请先读 [docs/技术交接文档.md](docs/技术交接文档.md)**
> —— 包含项目来源、6 组外部接口完整参数、踩坑记录、服务层 API 清单。

麦动 KTV 曲库下载器 —— 基于 .NET Framework 4.8 + WinForms 的桌面工具。
支持搜索歌曲、批量下载、音轨分离（原唱/伴奏）、试听预览、歌单与收藏。

> ⚠️ **使用前请读[「合法性与免责」](#合法性与免责)**。

## 环境要求

| 项 | 说明 |
|---|---|
| 操作系统 | Windows 10 / 11（**64 位**，工程锁定 x64） |
| .NET Framework | 运行需已安装 4.8 或兼容的后续版本；编译需 4.8 目标包 |
| Visual Studio | 2022 或更高，安装「.NET 桌面开发」与 .NET Framework 4.8 目标包；命令行也可使用相应 Build Tools |
| 曲库 `muse.db` | 约 983MB，程序内可一键从官方服务下载（约 418MB 压缩包） |
| `ffmpeg.exe` | 外部可选依赖，转码、音轨分离、剪辑探测与导出使用；安装方式见下文 |
| libVLC | 由 NuGet 自动还原（`VideoLAN.LibVLC.Windows`，约 198MB），预览播放用 |

磁盘空间：曲库更新时峰值需要约 **3GB** 空闲（下载包 + 解压出的曲库 + 旧曲库备份），
详见交接文档 §9.5。

## 快速开始

### 1. 打开工程

双击 `KtvDownloader.sln`，用 Visual Studio 打开。

### 2. 编译

```
生成 → 生成解决方案（Ctrl+Shift+B）
```

或用仓库自带的脚本（自动定位 MSBuild）：

```powershell
.\scripts\build.ps1                     # Release
.\scripts\build.ps1 -Configuration Debug
.\scripts\build.ps1 -Version 1.2.3      # 打指定版本号
.\scripts\build.ps1 -NoKill             # 保留正在运行的实例
.\scripts\run-tests.ps1                 # 构建 + 跑单元测试
```

当前构建脚本默认按进程名强制结束所有 `KtvDownloader` 实例，包括其他目录的版本；
构建前先保存剪辑并等待需要保留的下载完成。`-NoKill` 可跳过该步骤，若当前构建输出的 exe 仍被占用，
应先正常关闭对应实例。测试脚本目前没有 `-NoKill` 参数，会使用构建脚本的默认进程处理行为。

手工构建命令（在仓库根目录、已能调用 `msbuild` 的 PowerShell 中执行）：

```powershell
msbuild .\KtvDownloader.sln '-t:restore;build' '-p:Configuration=Release' '-p:Platform=Any CPU' -m
```

`'-t:restore;build'` 必须作为一个参数传入；引号保证 PowerShell 将分号交给 MSBuild，按顺序执行还原与构建。

输出：`src\KtvDownloader\bin\Release\net48\KtvDownloader.exe`

> **ffmpeg 是外部可选依赖，仓库未附带可执行文件，也未锁定其版本或体积。**
> 构建时仅在仓库根目录的 `tools\ffmpeg.exe` 存在时，将它复制到输出目录的 `tools\`；缺少该文件仍可编译。
> 运行时按「设置中的 ffmpeg 路径 → `{exe目录}\tools\ffmpeg.exe` → `{exe目录}\ffmpeg.exe` → 系统 PATH」查找。
> 找不到时，歌曲搜索、下载解密和 libVLC 预览仍可使用；下载会保留原始扩展名的解密文件，
> 转 MP4、导出 MP3/WAV、音轨分离、剪辑媒体探测、试烧样片和剪辑导出需要 ffmpeg。
> 使用剪辑文字功能时，所选 ffmpeg 构建还需包含 `drawtext` 滤镜；编码器可用性由程序实测。

### 3. 运行

首次运行会提示配置曲库路径（也可以直接让程序下载官方曲库）。之后可通过 `文件 → 设置` 调整。

配置项：

| 项 | 说明 |
|---|---|
| 曲库 | `muse.db` 的完整路径 |
| 下载目录 | 歌曲输出位置 |
| ffmpeg | `ffmpeg.exe` 路径，留空则自动查找（改完立即生效，不会打断正在下载的任务） |
| 同时下载数 | 1-8，默认 2（改完立即生效） |
| 默认清晰度 | 480 / 720 / 1080（源站多数只有 480p） |
| 音轨处理 | 保留双轨 / 仅原唱 / 仅伴奏 / 各一份 |
| 每页条数 | 10-500，默认 50 |
| 预览时长 | 0 = 完整下载，否则 10-600 秒，默认 60 |

`config.json` 里还可以直接改 `LogLevel`（`Debug` / `Info` / `Warn` / `Error`），
设成 `Warn` 能少写约七成日志行。

配置文件是**原子写入**的（`.tmp` + `File.Replace`），进程被强杀也不会把它留成 0 字节；
非法值会被 `AppConfig.Normalize()` 夹回合法范围。

### 4. 界面能做什么

- **搜索**：按歌名 / 按歌手，支持「歌名 歌手」组合写法（顺序写反也能纠正）。
  按歌手搜索同时扫**关联表**和**歌名**，所以「发如雪（Cover：周杰伦）」这类
  歌手字段标着「佚名」的翻唱版也能搜到 —— 一线歌手大多没有原唱授权，
  只查关联表的话搜「周杰伦」只能出 2 首
- **浏览**：榜单、新歌、分类（语种 / 标签）、收藏
- **预览**：双击结果即可试听，播放中可实时切换原唱 / 伴奏（libVLC，不转码，首屏接近 0 秒）。
  双音轨的歌切音轨，老式单音轨的歌切左右声道，界面自动判断
- **下载**：多选批量入队，每首歌独立进度；队列右键可取消、打开所在目录、收藏
- **收藏**：搜索结果或队列右键 →「添加收藏 / 取消收藏」，按歌号存本地，曲库更新后依然有效
- **曲库更新**：`曲库 → 检查更新` 查看版本，`曲库 → 更新曲库…` 执行下载更新，带进度与取消
- **叠加层**：`文件 → 剪辑`，往画面上叠台标图片、文字卡片或遮罩，
  可拖动定位、九宫格预设、指定出现/消失的时间段（例：`0:10` 出现、`0:15` 消失）。
  普通预览展示效果；点击「导出当前」或「批量导出」生成带叠加层的 MP4，写入下载目录的 `OUT` 子目录。

## 目录结构

```
KtvDownloader/
├── KtvDownloader.sln
├── .editorconfig                 # 代码规范（VS 自动应用）
├── .gitignore
├── README.md
├── docs/技术交接文档.md           # 交接文档（接口清单 / 17 个坑 / API 说明）
├── scripts/
│   ├── build.ps1                 # 构建（vswhere 定位 MSBuild + 处理坑13）
│   └── run-tests.ps1             # 构建 + 跑单元测试
├── .github/workflows/windows-ci.yml
├── src/KtvDownloader/
│   ├── KtvDownloader.csproj      # SDK-style, net48, x64
│   ├── Program.cs                # 入口 + 全局异常兜底（含未观察的 Task 异常）
│   ├── Properties/AssemblyInfo.cs # 只放 ComVisible / Guid / InternalsVisibleTo
│   ├── Forms/                    # 窗体（.cs + .Designer.cs 分离）
│   │   ├── MainForm.cs           # 主界面
│   │   ├── PreviewForm.cs        # 预览播放（libVLC）
│   │   ├── ClipEditorForm.cs     # 剪辑窗口（素材库 + 预览 + 叠加层）
│   │   ├── SettingsForm.cs / PlaylistForm.cs / CategoryForm.cs / DatabaseUpdateForm.cs
│   ├── Controls/                 # BrowseToolBar / PaginationBar / PaginationMath
│   │                             # OverlayRenderer / OverlayDesignSurface / OverlayLayeredWindow
│   ├── Models/                   # 纯数据模型（Song / DownloadTask / AppConfig ...）
│   ├── Services/
│   │   ├── Interfaces/           # 服务契约
│   │   ├── SongSearchService / PlaylistService        # 曲库检索
│   │   ├── SongUrlService                             # 取址协议
│   │   ├── DownloadService / DownloadQueue            # 下载与并发
│   │   ├── MediaService / FfmpegArguments             # ffmpeg 封装与参数拼装
│   │   ├── TsDecryptService                           # Thunder 解密
│   │   ├── PreviewService                             # 预览准备（不转码）
│   │   ├── DatabaseUpdateService                      # 曲库更新
│   │   ├── SearchQuery                                # 「歌名 歌手」解析
│   │   ├── SongFileNaming                             # 产物命名规则（写入与反查共用）
│   │   ├── VocalChannelRule                           # 单音轨卡拉OK左右声道规则（下载/预览共用）
│   │   ├── SingerNameLookup                           # 批量补歌手名
│   │   ├── OverlayGeometry / OverlayFilterBuilder     # 叠加层定位与滤镜图（预览/烧录共用）
│   │   ├── FfmpegFilterText / FfmpegProgressParser    # 滤镜转义 / -progress 解析
│   │   ├── OverlayAssetResolver / FontFileResolver    # 读图片尺寸 / 字体名→字体文件
│   │   └── OverlayTextPresets                         # KTV 文字样式预设
│   └── Infrastructure/
│       ├── Http/                 # CleanHttpClient（防风控裸 Socket）/ RetryPolicy / HttpResult
│       ├── Media/VlcMediaPlayer  # libVLC 封装
│       ├── Security/RsaPkcs1Encryptor
│       ├── Config/               # ConfigStore / MiniJson / ProtocolCredentials /
│       │                         # DatabasePathResolver / FavoriteStore / OverlayStore
│       ├── Logging/              # FileLogger（缓冲写 + 级别过滤）/ LogLevel
│       └── Extensions/CommonExtensions
├── tests/KtvDownloader.Tests/    # MSTest 单元测试
└── tools/                        # ffmpeg.exe 放这里（不在仓库中）
```

## 架构

```
Forms (UI)
    ↓ 只调用接口
Services (业务逻辑，不引用 WinForms)
    ↓
Infrastructure (HTTP / 媒体 / 配置 / 日志)
    ↑
Models (纯 POCO，无依赖)
```

**约束**：
- UI 层不写业务逻辑、不直接发 HTTP
- Service 层不引用 `System.Windows.Forms`
- 所有服务通过接口注入，便于测试
- 容易写错又难以发现的逻辑（ffmpeg 参数、文件命名、分页计算、JSON 解析）
  一律抽成**纯函数**放在独立类里，好让单元测试直接断言

## 关键技术要点

### 1. 防风控的 HTTP 通道

歌曲源只放行「干净」请求：**只带 `Host` 与 `Accept: */*`**。
一旦带上 `User-Agent` 等默认头，立即返回 403。

因此 `CleanHttpClient` 不用 `HttpClient`（无法完全去掉默认头），
而是手写 HTTP/1.1 报文，通过裸 Socket 发送：IPv4 / IPv6 有序尝试、
连接与读取共用同一个截止时间、取消时直接关 socket、读取出错时保留已收到的部分响应体。

### 2. 取址协议

```
GET {host}/i.php?appid=...&mac={MAC}_{SN}&sn={SN}&time={unix}&ver=4&vn=...&sign=MD5(整串+APP_KEY)
  → {"code":200,"token":"..."}

GET {host}/music/do.php?appid=...&device=...&ish265=0&ls=1&musicno={歌号}&resolution=720&sn=...&time=...&token=...&sign=MD5(整串+SDK_KEY)
  → {"code":200,"data":"http://.../7300654.ts?token=..."}
```

- 参数顺序固定，sign 是整串拼盐做 MD5
- 只试 `ls=1`
- 403 是限流而非 token 过期，等 3 秒同 token 重试

所有端点、appid / appkey / sdkkey、设备号、UA、RSA 公钥都集中在
`Infrastructure/Config/ProtocolCredentials.cs`，
可以用 `%AppData%\KtvDownloader\credentials.json` 覆盖（换源站或换设备号时不用改代码重新编译）。

### 3. TS 解密

源站下发的 `.ts` 是 Thunder 加密：
- 前 512 字节私有头，头[500..512] 是签名（`THUNDERCRYP3` / `HHCMUSECRYP1` / `HHCMUSECRYP2`）
- 密钥按 `头[53] & 0x0F` 从内置表取
- 分段 **AES-256**-ECB 解密（密钥表每项 64 个十六进制字符 = 32 字节）

**判定"是否加密"只看签名**，不看首字节是不是 `0x47`：
曲库里还有 1,157 首 `.mp3` 与 8,488 首 `.ls/.kls`，它们首字节当然不是 TS 同步字节，
一旦误判就会被送去解密、然后整首歌报"下载失败"。非 TS 内容一律原样透传。

### 4. 转 MP4 必须重编码音频

TS 内音轨是 **mp2**。直接 `-c copy` 塞进 MP4 会被标成 mp3，
多数播放器解不出 → **画面正常但没声音**。

正确做法：
```
-c:v copy -c:a aac -b:a 192k
```

### 5. 伴奏在原视频的第二条音轨里

曲库 `accomp` 字段只是**声道标记**，不是伴奏文件。
双音轨的歌曲，真正的伴奏在同一个 ts 的第 2 条音轨：
- 第 1 条音轨 = 原唱
- 第 2 条音轨 = 伴奏

用 `-map 0:a:0` / `-map 0:a:1` 分别提取。

**老式单音轨歌曲**靠左右声道区分，由 `accomp` 决定谁是原唱：

| accomp | 左声道 | 右声道 |
|---|---|---|
| `1`（及未标注的 `0`） | 原唱 | 伴奏 |
| `2` | 伴奏 | 原唱 |

这张表在代码里只有**一份**：`Services/VocalChannelRule.cs`。
下载（ffmpeg pan 滤镜）和预览（libVLC 声道切换）都问它，
避免两边各写一遍 `accomp == 2` 之后漂移，出现"预览里是原唱、下载下来变伴奏"。

拆分用 pan 滤镜，**两个输出声道都必须显式赋值**，否则没赋值的那一路 gain 为 0（静音）：

```
pan=stereo|c0=c1|c1=c1     # 取右声道，复制成双声道
```

### 6. 预览用 libVLC，不转码

libVLC 原生支持 MPEG-TS + mp2，解密后的 `.ts` 可以直接播，
首屏接近 0 秒；音轨切换是实时 API 调用，播放中就能切原唱/伴奏。

音轨 id **只能问 libVLC 要**（`libvlc_audio_get_track_description`），
不能用「当前 id + 序号」递推 —— TS 的音轨 PID 不保证连续（实测有 257/259 这种跳号），
猜出来的 id 会让切换静默失败。

**探测也不能只探一次。** libVLC 打开 TS 是异步的，要先解出 PAT/PMT 才知道有几条音轨；
固定延时（曾经用的是 800ms 一次性定时器）在慢机器上会拿到空链表，
把双音轨的歌误判成单音轨，下拉框直接灰掉。现在改成 300ms 轮询：
拿到 ≥2 条立刻收工；只有 1 条时要求"已开始播放"且连续 3 轮都如此才认定单音轨，
并改走 `libvlc_audio_set_channel` 切左右声道（这类歌切音轨没有意义，只有一条）。

预览片段会缓存复用，缓存目录有容量上限（512MB / 200 个文件），超出自动淘汰最久未用的。

### 7. 剪辑与叠加层：预览查看效果，导出生成成品

通过 `文件 → 剪辑` 打开编辑器，在左侧素材库选择已下载的视频，再添加图片、文字或遮罩，
调整位置、出现时间、画面比例与清晰度。普通播放预览和设计画布只展示效果；
「试烧样片」会另写一个临时样片，供确认真实编码效果。

**剪辑导出是独立流程。** 歌曲下载完成后保留下载选项决定的产物；
在剪辑窗口点击「导出当前」，或勾选素材后点击「批量导出」，才会调用 ffmpeg 烧录。
成品写入 **`{下载目录}\OUT\{源文件名（去扩展名）}.mp4`**；下载目录不存在时，退回源文件目录下的 `OUT`。
源视频保持原样，已有同名成品会提示覆盖、跳过或取消。

批量导出按素材逐个执行，每个视频优先读取同目录下的 `{视频名}.clip.jsonl`，
没有单独配置时使用默认模板。没有叠加元素、且比例和清晰度都保持原样的素材会跳过。
单个素材失败会记入导出汇总并继续处理后续素材；取消会停止后续导出，已经完成的成品保留。

**普通预览用 GDI+ 绘制叠加层**：通过 `UpdateLayeredWindow` 合成到视频上方
（`Controls/OverlayLayeredWindow.cs`）。libVLC 直接向原生 HWND 绘制视频，
普通 WinForms 透明控件的父背景模拟方式会露出黑色，因此编辑交互放在设计画布上。

**导出会整段重编码视频**：所有叠加元素合并到一次 ffmpeg 调用的 `-filter_complex` 中。
即使水印只出现 5 秒，整段视频仍需解码与重编码。探测识别为 AAC 的音频可直接拷贝，
其它音频转为 AAC；从原始 TS 导出时也遵循这条规则。耗时取决于片源、编码器和硬件。
批量导出由剪辑窗口串行执行，主界面的下载并发数控制下载队列。

**编码器默认「自动」**：按 `h264_nvenc` → `h264_qsv` → `h264_amf` → `h264_mf`
的顺序实测，第一个通过的就用，全都不通过才回落 `libx264`。
`ffmpeg -encoders` 列出某个编码器只说明编译时包含它；实际能否使用还取决于显卡与驱动。
显式选了 `libx264` 就保持软编；显式指定的硬件编码器实测不通过时，回落软编并记录警告。

坐标由 `Services/OverlayGeometry.cs` 统一计算，预览和导出共用。
像素尺寸以 **720p 为基准**保存，再按实际画面高度缩放。
文字写入 UTF-8 无 BOM、LF 换行的临时文件，由 `drawtext=textfile=` 读取，并设置 `expansion=none`，
保留 `:`、`'`、`%`、`\` 等正文字符。

预览使用 GDI+ 排版，成品使用 libfreetype，字距和描边可能有几像素差异。
可先生成「试烧样片」再批量导出。样片从视频开头生成，时长按可见元素的时间窗口结束点估算，
限制在 **5–30 秒**；30 秒之后才出现的效果需通过完整导出确认。

默认模板保存在 `%AppData%\KtvDownloader\overlay.jsonl`，单视频配置保存在视频旁的
`{视频名}.clip.jsonl`；两者均为一行一个对象的 JSONL，支持 `#` 注释。
「保存模板」创建的命名模板位于 `%AppData%\KtvDownloader\presets\{名称}.jsonl`；
应用模板会复制设置，之后修改模板不会追改已有单视频配置。
移动视频时一并携带对应的单视频配置即可保留剪辑设置。

## 测试

`tests/KtvDownloader.Tests/` 是 MSTest 工程，只测**纯逻辑**，不连曲库、不联网、不播放：

| 覆盖 | 钉住的是什么 |
|---|---|
| `FfmpegArgumentsTests` | pan 滤镜两个声道都赋值、音频必须转 AAC、0 音轨不映射、MSVCRT 引用规则 |
| `TsDecryptServiceTests` | 只按签名判加密（mp3 不误判）、密钥是 32 字节（AES-256）、分段规则 |
| `RetryPolicyTests` | HttpClient 超时要重试、用户取消不重试、退避封顶 |
| `DownloadQueueTests` | `ActiveTaskCount` 结束后归零、并发不超上限、并发数热调整不打断在跑的任务 |
| `MiniJsonTests` | `http:\/\/` 必须反转义、坏输入返回 null 而不抛 |
| `SongFileNamingTests` | 写入与反查共用同一套命名、能认出旧命名（不含歌号）的文件 |
| `ConfigStoreTests` | 往返一致、不留 `.tmp`、坏文件回落默认且记日志、非法值被夹回 |
| `FileLoggerTests` | 级别过滤、ERROR 立刻落盘、并发写不丢行 |
| `SearchQueryTests` | 「歌手 歌名」写反能纠正、候选去重（少查几次库） |
| `PaginationMathTests` | 总数未知时不让用户跳到编出来的页码 |
| `VocalChannelRuleTests` | 单音轨切声道时左右不能弄反、伴奏轨未知时的猜测要带提示 |
| `OverlayGeometryTests` | 预览与烧录算出同一套坐标、720p 基准缩放往返不漂、拖拽反解回锚点+边距、时间窗口是闭区间 |
| `OverlayFilterBuilderTests` | `enable` 必须带单引号、图片支链在前主干在后、文本走 `textfile` 不转义、构建器不许改传入的配置 |
| `OverlayPipelineTests` | 烧录命令行的音轨映射与 `-t` 位置、`out_time_ms` 其实是微秒、探测不到流信息绝不能当"没有音轨"、配置往返 |

跑测试：

```powershell
.\scripts\run-tests.ps1
.\scripts\run-tests.ps1 -Filter "FullyQualifiedName~FfmpegArguments"
```

> 测试宿主必须跑在 **x64**：被测工程锁定 x64（libVLC 只发布 x64 原生库），
> 32 位宿主加载会直接 `BadImageFormatException`。脚本与 CI 都已带上 `/Platform:x64`。

主工程通过 `Properties/AssemblyInfo.cs` 里的 `InternalsVisibleTo("KtvDownloader.Tests")`
开放了几处测试钩子（解密签名与密钥、预览缓存键、歌手名归一化、
`ffmpeg -i` 输出解析、样片时长建议），这样测试不必去连真曲库、真源站，
**也不必装 ffmpeg** —— 探测解析和滤镜图构建都是纯函数，喂字符串进去就能验。

## 持续集成

`.github/workflows/windows-ci.yml`：在 `windows-latest` 上 restore → msbuild → vstest，
上传构建产物与 `.trx` 测试结果。工程开了 `GenerateDocumentationFile`，
`<see cref="..."/>` 写错会以 CS1574 的形式在构建里暴露出来（CS1591 已屏蔽，避免噪音淹掉真问题）。

## 日志

位置：`%AppData%\KtvDownloader\logs\yyyyMMdd.log`，按天切分，保留 14 天。

写入是**缓冲**的（常驻 `StreamWriter`），刷盘时机：WARN/ERROR 立刻刷、
攒够 64 行、跨天、显式 `Flush()`、程序退出。级别由 `config.json` 的 `LogLevel` 控制。

启动日志里带版本号（来自 csproj 的 `<Version>`，CI 可用 `-p:Version=x.y.z` 覆盖），
拿到一份日志能分清是哪次构建。

## 配置文件

| 文件 | 位置 | 说明 |
|---|---|---|
| `config.json` | `%AppData%\KtvDownloader\` | 主配置，原子写入 |
| `favorites.txt` | `%AppData%\KtvDownloader\` | 收藏的歌号，一行一个 |
| `overlay.jsonl` | `%AppData%\KtvDownloader\` | 默认剪辑模板，JSONL 格式，原子写入；支持 `#` 注释 |
| `*.clip.jsonl` | 对应源视频所在目录 | 单视频剪辑配置，导出时优先于默认模板；与视频一起移动 |
| `credentials.json` | `%AppData%\KtvDownloader\` | 可选，覆盖端点/appid/设备号等（不存在则用内置默认值） |
| `preview-cache/` | `%AppData%\KtvDownloader\` | 预览片段缓存，自动淘汰 |

## 开发说明

### 调整界面布局

所有窗体都遵循 `*.cs` + `*.Designer.cs` 分离：
- 在 VS 中双击 `.cs` 文件打开设计器
- 拖拽控件后，布局代码自动写入 `Designer.cs`
- 业务逻辑写在 `.cs` 中，不会被设计器覆盖

### 添加新服务

1. 在 `Services/Interfaces/` 定义接口
2. 在 `Services/` 实现
3. 在 `MainForm.InitializeServices()` 里注入

> 注意 `MainForm` 里有三个不同的初始化入口，别用错：
> - `InitializeServices()` —— **只在启动时**完整构建；
> - `RebuildDatabaseServices()` —— 只换曲库相关的服务（曲库更新后、改了曲库路径时）；
> - `ApplyConfigurationChanges()` —— 保存设置后原地热调整（并发数、ffmpeg 路径、日志级别）。
>
> 保存设置时如果去调 `InitializeServices()`，会 Dispose 掉下载队列，
> 而队列的 Dispose 等于 `CancelAll()` —— 用户只是改了个下载目录，正在下的歌就全没了。

### 版本号

只在 `src/KtvDownloader/KtvDownloader.csproj` 的 `<Version>` 里维护一处。
`Properties/AssemblyInfo.cs` 里**不要**再写 `AssemblyVersion` 等特性
（工程开了 `GenerateAssemblyInfo`，两边都写会撞出 CS0579 编译不过）。

### 代码规范

工程根目录的 `.editorconfig` 会在 VS 中自动应用：
- 4 空格缩进
- 私有字段 `_camelCase`
- `using` 按系统优先排序
- 始终使用大括号

## 合法性与免责

本项目是**个人学习用途**的技术研究，用于理解 KTV 曲库同步协议与加密 TS 的封装格式。

- 曲库、歌曲音视频的版权归原作者与麦动（Muse）所有，本项目不分发任何受版权保护的内容；
- 程序内置的 appid / 密钥 / 设备号来自上游开源项目，仅用于与官方服务完成协议握手；
  如需替换，改 `%AppData%\KtvDownloader\credentials.json` 即可，不必改代码；
- 下载得到的文件请仅用于个人已获授权的场合，**不要**再分发、不要用于任何商业用途；
- 频繁请求可能触发源站风控甚至账号/设备封禁，请自行控制并发与频率；
- 使用本项目产生的一切后果由使用者自行承担。

如果你不是该曲库的合法使用方，请不要使用本项目。
