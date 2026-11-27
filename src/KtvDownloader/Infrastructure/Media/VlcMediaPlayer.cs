using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using KtvDownloader.Infrastructure.Logging;

namespace KtvDownloader.Infrastructure.Media
{
    /// <summary>
    /// libVLC 封装。直接播放 MPEG-TS（含 mp2 音轨），无需转码。
    /// <para>
    /// 为什么换掉 WebBrowser：IE 内核只认 MP4(H.264+AAC)，
    /// 播放 KTV 的加密 TS 必须先下载再转码，首屏要 3 秒以上。
    /// libVLC 原生支持 MPEG-TS/mp2，解密后可直接播放，
    /// 首屏接近 0 秒，而且能实时切换音轨（原唱/伴奏）。
    /// </para>
    /// <para>
    /// 注意：本项目不直接 P/Invoke libvlc，而是通过 libvlc.dll 的 C API 最小封装。
    /// 若 libvlc 不可用，调用方应降级到 ffmpeg 转码方案。
    /// </para>
    /// </summary>
    public sealed class VlcMediaPlayer : IDisposable
    {
        private readonly ILogger _logger;
        private IntPtr _libvlc;
        private IntPtr _player;
        private IntPtr _media;
        private bool _disposed;

        /// <summary>libVLC 是否可用（DLL 能找到且初始化成功）。</summary>
        public bool IsAvailable { get; private set; }

        /// <summary>初始化失败的原因。</summary>
        public string ErrorMessage { get; private set; }

        public VlcMediaPlayer(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            Initialize();
        }

        private void Initialize()
        {
            try
            {
                var libPath = ResolveLibVlcPath();
                if (libPath == null)
                {
                    ErrorMessage = "未找到 libvlc.dll";
                    _logger.Warn("VLC: " + ErrorMessage);
                    return;
                }

                // 把 libvlc 所在目录加入 DLL 搜索路径，让它能找到插件目录。
                var directory = Path.GetDirectoryName(libPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    SetDllDirectory(directory);
                    Environment.SetEnvironmentVariable("VLC_PLUGIN_PATH",
                        Path.Combine(directory, "plugins"));
                }

                _libvlc = LibVlcNative.libvlc_new(0, new string[0]);
                if (_libvlc == IntPtr.Zero)
                {
                    ErrorMessage = "libvlc_new 返回空，可能是插件缺失";
                    _logger.Warn("VLC: " + ErrorMessage);
                    return;
                }

                _player = LibVlcNative.libvlc_media_player_new(_libvlc);
                if (_player == IntPtr.Zero)
                {
                    ErrorMessage = "创建 media player 失败";
                    return;
                }

                IsAvailable = true;
                _logger.Info("VLC 初始化成功: " + libPath);
            }
            catch (DllNotFoundException ex)
            {
                ErrorMessage = "libvlc.dll 未找到: " + ex.Message;
                _logger.Warn("VLC: " + ErrorMessage);
            }
            catch (Exception ex)
            {
                ErrorMessage = "VLC 初始化异常: " + ex.Message;
                _logger.Error("VLC 初始化失败", ex);
            }
        }

        /// <summary>
        /// 在程序目录下寻找 libvlc.dll（NuGet 包会放到 libvlc\win-x64 下）。
        /// </summary>
        private static string ResolveLibVlcPath()
        {
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var candidates = new[]
            {
                Path.Combine(baseDirectory, "libvlc", "win-x64", "libvlc.dll"),
                Path.Combine(baseDirectory, "libvlc", "win-x86", "libvlc.dll"),
                Path.Combine(baseDirectory, "libvlc.dll"),
                Path.Combine(baseDirectory, "tools", "vlc", "libvlc.dll")
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate)) return Path.GetFullPath(candidate);
            }

            return null;
        }

        /// <summary>
        /// 把播放器渲染到指定窗口句柄。
        /// </summary>
        public bool AttachToWindow(IntPtr windowHandle)
        {
            if (!IsAvailable || _player == IntPtr.Zero) return false;

            try
            {
                LibVlcNative.libvlc_media_player_set_hwnd(_player, windowHandle);
                return true;
            }
            catch (Exception ex)
            {
                _logger.Warn("VLC 绑定窗口失败: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 播放本地文件或网络地址。支持 .ts / .mp4 / .mp3。
        /// </summary>
        public bool Play(string source)
        {
            if (!IsAvailable || _player == IntPtr.Zero) return false;
            if (string.IsNullOrWhiteSpace(source)) return false;

            try
            {
                ReleaseMedia();

                // 网络地址直接用，本地文件需转成 file:// URI。
                var uri = source;
                if (!source.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    if (!File.Exists(source)) return false;
                    uri = new Uri(source).AbsoluteUri;
                }

                _media = LibVlcNative.libvlc_media_new_location(_libvlc, uri);
                if (_media == IntPtr.Zero) return false;

                LibVlcNative.libvlc_media_player_set_media(_player, _media);
                var result = LibVlcNative.libvlc_media_player_play(_player);

                _logger.Info("VLC 播放: " + uri);
                return result == 0;
            }
            catch (Exception ex)
            {
                _logger.Error("VLC 播放失败", ex);
                return false;
            }
        }

        public void Pause()
        {
            if (!IsAvailable) return;
            try { LibVlcNative.libvlc_media_player_set_pause(_player, 1); } catch { }
        }

        public void Resume()
        {
            if (!IsAvailable) return;
            try { LibVlcNative.libvlc_media_player_set_pause(_player, 0); } catch { }
        }

        public void Stop()
        {
            if (!IsAvailable) return;
            try
            {
                LibVlcNative.libvlc_media_player_stop(_player);
                ReleaseMedia();
            }
            catch { }
        }

        public void SetVolume(int volume)
        {
            if (!IsAvailable) return;
            try
            {
                LibVlcNative.libvlc_audio_set_volume(_player,
                    Math.Max(0, Math.Min(200, volume)));
            }
            catch { }
        }

        /// <summary>
        /// 音轨数量。
        /// </summary>
        public int GetTrackCount()
        {
            if (!IsAvailable || _player == IntPtr.Zero) return 0;

            try
            {
                return LibVlcNative.libvlc_audio_get_track_count(_player);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 当前音轨 ID。
        /// </summary>
        public int GetCurrentTrack()
        {
            if (!IsAvailable) return -1;
            try { return LibVlcNative.libvlc_audio_get_track(_player); } catch { return -1; }
        }

        /// <summary>
        /// 设置音轨。实时生效，无需重新加载文件 —— 这正是安卓端的行为。
        /// </summary>
        /// <param name="track">音轨 ID。-1 表示禁用音频。</param>
        public bool SetAudioTrack(int track)
        {
            if (!IsAvailable) return false;

            try
            {
                var result = LibVlcNative.libvlc_audio_set_track(_player, track);
                if (result == 0)
                {
                    _logger.Info("VLC 切换音轨: " + track);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.Warn("VLC 切换音轨失败: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 取 libVLC 报告的音轨描述列表（id + 名称），按 libVLC 给出的顺序。
        /// <para>
        /// 列表里 id 为 -1 的那一条是 libVLC 的「禁用音频」，不是音轨，这里原样返回，
        /// 由调用方决定是否过滤（<see cref="GetAudioTrackIds"/> 会过滤）。
        /// </para>
        /// </summary>
        public IList<VlcTrackDescription> GetAudioTrackDescriptions()
        {
            var result = new List<VlcTrackDescription>();
            if (!IsAvailable || _player == IntPtr.Zero) return result;

            // libvlc_track_description_t { int i_id; char *psz_name; struct *p_next; }
            var head = IntPtr.Zero;
            try
            {
                head = LibVlcNative.libvlc_audio_get_track_description(_player);

                var node = head;
                var guard = 0;
                while (node != IntPtr.Zero && guard++ < 64)
                {
                    var id = Marshal.ReadInt32(node, 0);
                    var namePtr = Marshal.ReadIntPtr(node, IntPtr.Size);
                    var name = namePtr == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(namePtr);

                    result.Add(new VlcTrackDescription(id, name));

                    node = Marshal.ReadIntPtr(node, IntPtr.Size * 2);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("VLC 读取音轨描述失败: " + ex.Message);
            }
            finally
            {
                // 链表是 libVLC 分配的原生内存，必须由它自己释放，否则每次枚举都漏一块。
                if (head != IntPtr.Zero)
                {
                    try { LibVlcNative.libvlc_track_description_list_release(head); } catch { }
                }
            }

            return result;
        }

        /// <summary>
        /// 取所有可用音轨的 ID 列表（用于在原唱/伴奏之间切换）。
        /// <para>
        /// ⚠️ 不要再用「当前 ID + 序号」递推。
        /// KTV 的 TS 音轨 PID 并不保证连续（实测存在 257/259 这种跳号，
        /// 中间那条被解码器自己占掉了），递推出来的第二个 ID 指向一个不存在的音轨，
        /// <c>libvlc_audio_set_track</c> 返回 0（失败），表现就是"伴奏切不过去、一直放原唱"。
        /// 正确做法是向 libVLC 要真实的 track description 链表。
        /// </para>
        /// <para>
        /// 另：<c>libvlc_audio_get_track_id</c> 在 libvlc 3.x 里根本不存在
        /// （属于早已废弃的 libvlc 0.9 API），之前那条 P/Invoke 一旦被真调用
        /// 就是 <see cref="EntryPointNotFoundException"/>。
        /// </para>
        /// </summary>
        public int[] GetAudioTrackIds()
        {
            var descriptions = GetAudioTrackDescriptions();

            var ids = new List<int>(descriptions.Count);
            foreach (var description in descriptions)
            {
                // -1 = 「禁用音频」，不是音轨。
                if (description.Id >= 0) ids.Add(description.Id);
            }

            if (ids.Count > 0) return ids.ToArray();

            // 兜底：媒体刚打开、还没进入 Playing 状态时描述链表可能为空。
            // 至少返回当前音轨，别让调用方以为"这文件没有音轨"。
            var current = GetCurrentTrack();
            return current >= 0 ? new[] { current } : new int[0];
        }

        /// <summary>
        /// 当前声道模式（libVLC 的 <c>libvlc_audio_channel_t</c>）。失败返回 -1。
        /// </summary>
        public int GetAudioChannel()
        {
            if (!IsAvailable || _player == IntPtr.Zero) return -1;
            try { return LibVlcNative.libvlc_audio_get_channel(_player); }
            catch (Exception ex)
            {
                _logger.Warn("VLC 读取声道模式失败: " + ex.Message);
                return -1;
            }
        }

        /// <summary>
        /// 设置声道模式：只放左声道 / 只放右声道 / 立体声。
        /// <para>
        /// 这是**老式单音轨卡拉OK**唯一的原唱/伴奏切换手段：
        /// 那类文件整首只有一条音轨，原唱和伴奏分别压在左右声道里
        /// （docs §7.5），<see cref="SetAudioTrack"/> 对它完全无效 ——
        /// 因为压根没有第二条音轨可切。
        /// </para>
        /// <para>
        /// 取值见 <see cref="KtvDownloader.Services.VocalChannelRule"/>：1=立体声、3=只左、4=只右。
        /// </para>
        /// </summary>
        public bool SetAudioChannel(int channel)
        {
            if (!IsAvailable || _player == IntPtr.Zero) return false;

            try
            {
                var result = LibVlcNative.libvlc_audio_set_channel(_player, channel);
                if (result == 0)
                {
                    _logger.Info("VLC 切换声道: " + channel);
                    return true;
                }

                _logger.Warn("VLC 切换声道失败，返回 " + result);
                return false;
            }
            catch (Exception ex)
            {
                _logger.Warn("VLC 切换声道异常: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 视频的真实像素尺寸。取不到时返回 false。
        /// <para>
        /// 叠加层要靠它对齐画面：libVLC 默认等比缩放并居中，四周会有黑边，
        /// 不知道视频尺寸就算不出画面真正落在 panelVideo 的哪一块，
        /// 叠加层会画到黑边上、或者整体偏移。
        /// </para>
        /// <para>
        /// ⚠️ 和音轨探测是同一类问题：libVLC 解 TS 是异步的，
        /// 刚开始播放时这里经常返回失败。调用方要能容忍"暂时拿不到"，
        /// 下一跳再问一次，不要拿到 false 就永久放弃。
        /// </para>
        /// </summary>
        public bool TryGetVideoSize(out int width, out int height)
        {
            width = 0;
            height = 0;

            if (!IsAvailable || _player == IntPtr.Zero) return false;

            try
            {
                uint w, h;
                // 第一个参数是视频输出序号，绝大多数情况只有 0。
                if (LibVlcNative.libvlc_video_get_size(_player, 0, out w, out h) != 0) return false;

                if (w == 0 || h == 0) return false;

                width = (int)w;
                height = (int)h;
                return true;
            }
            catch (Exception ex)
            {
                _logger.Warn("VLC 读取视频尺寸失败: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 按比例居中裁切画面（剪辑窗口「居中裁切」预览用），null = 不裁切。
        /// 只影响显示，不改文件。
        /// </summary>
        public void SetCropGeometry(string ratio)
        {
            if (!IsAvailable || _player == IntPtr.Zero) return;
            try { LibVlcNative.libvlc_video_set_crop_geometry(_player, string.IsNullOrEmpty(ratio) ? null : ratio); }
            catch (Exception ex) { _logger.Warn("VLC 设置裁切失败: " + ex.Message); }
        }

        /// <summary>
        /// 截取当前视频帧并保存到临时文件，返回Bitmap对象
        /// </summary>
        public System.Drawing.Bitmap TakeSnapshot()
        {
            if (!IsAvailable || _player == IntPtr.Zero)
            {
                _logger?.Warn("VLC截图失败：播放器不可用");
                return null;
            }

            var tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".png");
            try
            {
                // 调用libVLC截图函数，宽高传0表示原始尺寸
                int result = LibVlcNative.libvlc_video_take_snapshot(_player, 0, tempFile, 0, 0);
                if (result != 0)
                {
                    _logger?.Warn($"VLC截图失败：libvlc_video_take_snapshot返回{result}");
                    return null;
                }

                // 等待文件生成（libVLC截图是异步的）
                for (int i = 0; i < 20; i++) // 最多等待2秒
                {
                    if (File.Exists(tempFile))
                    {
                        // 确保文件可读
                        try
                        {
                            using (var fs = new FileStream(tempFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                            using (var ms = new MemoryStream())
                            {
                                fs.CopyTo(ms);
                                ms.Seek(0, SeekOrigin.Begin);
                                var bitmap = new System.Drawing.Bitmap(ms);
                                
                                // 删除临时文件
                                try { File.Delete(tempFile); } catch { }
                                
                                return bitmap;
                            }
                        }
                        catch (IOException)
                        {
                            // 文件可能还在写入中，稍等再试
                            System.Threading.Thread.Sleep(100);
                        }
                    }
                    else
                    {
                        System.Threading.Thread.Sleep(100);
                    }
                }

                _logger?.Warn("VLC截图失败：等待超时，文件未生成");
                return null;
            }
            catch (Exception ex)
            {
                _logger?.Warn("VLC截图异常: " + ex.Message);
                // 清理临时文件
                try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
                return null;
            }
        }

        /// <summary>媒体总时长（毫秒）。未加载或未知时返回 0。</summary>
        public long GetLength()
        {
            if (!IsAvailable) return 0;
            try { return LibVlcNative.libvlc_media_player_get_length(_player); } catch { return 0; }
        }

        /// <summary>跳转到指定位置（毫秒）。</summary>
        public bool SetTime(long milliseconds)
        {
            if (!IsAvailable) return false;
            try
            {
                LibVlcNative.libvlc_media_player_set_time(_player, Math.Max(0, milliseconds));
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>当前播放位置百分比（0.0-1.0）。</summary>
        public float GetPosition()
        {
            if (!IsAvailable) return 0f;
            try { return LibVlcNative.libvlc_media_player_get_position(_player); } catch { return 0f; }
        }

        /// <summary>按百分比定位（0.0-1.0）。</summary>
        public bool SetPosition(float position)
        {
            if (!IsAvailable) return false;
            try
            {
                var clamped = Math.Max(0f, Math.Min(1f, position));
                LibVlcNative.libvlc_media_player_set_position(_player, clamped);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>播放状态码。libvlc_NothingSpecial=0, Opening=1, Buffering=2, Playing=3, Paused=4, Stopped=5, Ended=6, Error=7。</summary>
        public int GetState()
        {
            if (!IsAvailable) return 0;
            try { return LibVlcNative.libvlc_media_player_get_state(_player); } catch { return 0; }
        }

        /// <summary>是否为「正在播放」状态。</summary>
        public bool IsActivelyPlaying()
        {
            return GetState() == 3;
        }

        /// <summary>媒体是否已播放结束。</summary>
        public bool IsEnded()
        {
            return GetState() == 6;
        }

        public long GetTime()
        {
            if (!IsAvailable) return 0;
            try { return LibVlcNative.libvlc_media_player_get_time(_player); } catch { return 0; }
        }

        public bool IsPlaying()
        {
            if (!IsAvailable) return false;
            try { return LibVlcNative.libvlc_media_player_is_playing(_player) != 0; } catch { return false; }
        }

        private void ReleaseMedia()
        {
            if (_media != IntPtr.Zero)
            {
                try { LibVlcNative.libvlc_media_release(_media); } catch { }
                _media = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            try
            {
                if (_player != IntPtr.Zero)
                {
                    LibVlcNative.libvlc_media_player_stop(_player);
                    LibVlcNative.libvlc_media_player_release(_player);
                    _player = IntPtr.Zero;
                }

                ReleaseMedia();

                if (_libvlc != IntPtr.Zero)
                {
                    LibVlcNative.libvlc_release(_libvlc);
                    _libvlc = IntPtr.Zero;
                }
            }
            catch
            {
                // 释放失败不影响退出。
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetDllDirectory(string lpPathName);
    }

    /// <summary>
    /// libVLC 报告的一条音轨信息。
    /// <para>
    /// <c>Id</c> 就是 <see cref="VlcMediaPlayer.SetAudioTrack"/> 需要的那个 id
    /// （TS 场景下即 PID，可能是 257/259 这种不连续的值）；<c>-1</c> 表示「禁用音频」。
    /// </para>
    /// </summary>
    public sealed class VlcTrackDescription
    {
        public VlcTrackDescription(int id, string name)
        {
            Id = id;
            Name = name ?? string.Empty;
        }

        /// <summary>libVLC 内部音轨 id（TS 场景下即 PID）。</summary>
        public int Id { get; private set; }

        /// <summary>libVLC 给出的显示名，可能为空串。</summary>
        public string Name { get; private set; }

        public override string ToString()
        {
            return Id.ToString() + (Name.Length > 0 ? ":" + Name : string.Empty);
        }
    }

    /// <summary>
    /// libvlc.dll 的最小 P/Invoke 声明。
    /// 只声明播放与音轨切换需要的那几个函数。
    /// </summary>
    internal static class LibVlcNative
    {
        private const string DllName = "libvlc.dll";

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr libvlc_new(int argc, string[] argv);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_release(IntPtr instance);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr libvlc_media_player_new(IntPtr instance);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_player_release(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr libvlc_media_new_location(IntPtr instance,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string path);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_release(IntPtr media);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_player_set_media(IntPtr player, IntPtr media);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_media_player_play(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_player_pause(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_player_set_pause(IntPtr player, int doPause);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_player_stop(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_player_set_hwnd(IntPtr player, IntPtr drawable);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_audio_set_volume(IntPtr player, int volume);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_audio_get_track_count(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_audio_get_track(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_audio_set_track(IntPtr player, int track);

        /// <summary>
        /// 返回音轨描述链表（<c>libvlc_track_description_t*</c>）。
        /// 调用方**必须**用 <see cref="libvlc_track_description_list_release"/> 释放。
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr libvlc_audio_get_track_description(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_track_description_list_release(IntPtr description);

        /// <summary>当前声道模式（libvlc_audio_channel_t）。</summary>
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_audio_get_channel(IntPtr player);

        /// <summary>设置声道模式；0 成功，负数失败。</summary>
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_audio_set_channel(IntPtr player, int channel);

        /// <summary>按比例裁切显示（如 "9:16"），传 null 取消裁切。</summary>
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_video_set_crop_geometry(
            IntPtr player, [MarshalAs(UnmanagedType.LPStr)] string geometry);

        /// <summary>取视频像素尺寸；0 成功，-1 失败（还没解出视频流时会失败）。</summary>
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_video_get_size(
            IntPtr player, uint num, out uint width, out uint height);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern long libvlc_media_player_get_length(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_player_set_time(IntPtr player, long time);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern float libvlc_media_player_get_position(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void libvlc_media_player_set_position(IntPtr player, float position);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_media_player_get_state(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern long libvlc_media_player_get_time(IntPtr player);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int libvlc_media_player_is_playing(IntPtr player);

        /// <summary>
        /// 截取当前视频帧并保存到文件
        /// </summary>
        /// <param name="player">媒体播放器指针</param>
        /// <param name="num">视频输出编号（通常为0）</param>
        /// <param name="path">输出文件路径</param>
        /// <param name="width">宽度（0表示原始尺寸）</param>
        /// <param name="height">高度（0表示原始尺寸）</param>
        /// <returns>0表示成功，非0表示失败</returns>
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        public static extern int libvlc_video_take_snapshot(IntPtr player, uint num, 
            [MarshalAs(UnmanagedType.LPStr)] string path, uint width, uint height);
    }
}
