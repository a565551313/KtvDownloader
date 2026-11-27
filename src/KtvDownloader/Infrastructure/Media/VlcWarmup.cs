using System;
using System.Threading;
using System.Threading.Tasks;
using KtvDownloader.Infrastructure.Logging;

namespace KtvDownloader.Infrastructure.Media
{
    /// <summary>
    /// libVLC 预热器。
    /// <para>
    /// 为什么要预热：实测首次 <c>libvlc_new()</c> 要扫描加载几百个插件，
    /// 耗时约 <b>17 秒</b>；第二次只要 8ms。若等到用户点"预览"才在 UI 线程做，
    /// 窗口会"未响应"十几秒。所以在程序启动后立刻放到后台线程预热，
    /// 用户点预览时初始化的已完成，vout 就绪后马上能播。
    /// </para>
    /// </summary>
    public static class VlcWarmup
    {
        private static readonly object Sync = new object();
        private static Task _warmupTask;
        private static ILogger _logger;

        /// <summary>
        /// 在后台线程启动预热。可重复调用，只启动一次。
        /// </summary>
        public static void Begin(ILogger logger)
        {
            if (logger == null) return;

            lock (Sync)
            {
                _logger = logger;
                if (_warmupTask != null) return;

                _warmupTask = Task.Run(() =>
                {
                    try
                    {
                        var started = DateTime.UtcNow;
                        logger.Info("VLC 预热开始（后台线程）");

                        // 建一个最小实例并立刻释放：目的只是让 libvlc 加载插件、
                        // 完成 DLL 初始化，后续真正播放时就快了。
                        using (var warm = new VlcMediaPlayer(logger))
                        {
                            logger.Info("VLC 预热完成，耗时 " +
                                        (long)(DateTime.UtcNow - started).TotalMilliseconds + " ms" +
                                        (warm.IsAvailable ? "" : "（不可用：" + warm.ErrorMessage + "）"));
                        }

                        // 主动刷盘：FileLogger 默认缓冲 INFO，不 flush 的话这条日志
                        // 要等攒够 64 行或退出才写盘，用户/排障时看不到预热结论。
                        var fileLogger = logger as Logging.FileLogger;
                        if (fileLogger != null) fileLogger.Flush();
                    }
                    catch (Exception ex)
                    {
                        logger.Warn("VLC 预热失败（不影响后续按需初始化）: " + ex.Message);
                    }
                });
            }
        }

        /// <summary>
        /// 等待预热完成的异步版本。不阻塞调用线程（UI 线程用这个）。
        /// </summary>
        public static async Task WaitAsync(int timeoutMs = 20000)
        {
            Task task;
            lock (Sync)
            {
                task = _warmupTask;
            }

            if (task == null) return;

            try
            {
                var timeout = Task.Delay(timeoutMs);
                var completed = await Task.WhenAny(task, timeout).ConfigureAwait(true);
                if (completed != task && _logger != null)
                    _logger.Warn("VLC 预热超时 " + timeoutMs + " ms，继续打开预览");
            }
            catch
            {
                // 预热内部已 catch，这里保险。
            }
        }

        /// <summary>
        /// 等待预热完成。调用方在打开预览窗口前等一下，避免和预热抢初始化。
        /// 有超时保护，预热卡住也不会拖死 UI。
        /// </summary>
        public static void Wait(int timeoutMs = 20000)
        {
            Task task;
            lock (Sync)
            {
                task = _warmupTask;
            }

            if (task == null) return;   // 没预热过，调用方自己初始化。

            try
            {
                if (!task.Wait(timeoutMs) && _logger != null)
                    _logger.Warn("VLC 预热超时 " + timeoutMs + " ms，继续打开预览");
            }
            catch (AggregateException)
            {
                // 预热内部已 catch，这里只是保险。
            }
        }
    }
}
