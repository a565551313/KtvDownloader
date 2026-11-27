using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KtvDownloader.Infrastructure.Config;
using KtvDownloader.Models;

namespace KtvDownloader.Services
{
    /// <summary>可清理的项目。设置窗口「清理」里每个勾选框对应一项。</summary>
    public enum CleanupItem
    {
        /// <summary>预览缓存：%AppData%\KtvDownloader\preview-cache。</summary>
        PreviewCache,

        /// <summary>日志：%AppData%\KtvDownloader\logs。</summary>
        Logs,

        /// <summary>临时文件：系统临时目录里的试烧样片、暂停截图、文字临时文件。</summary>
        TempFiles,

        /// <summary>剪辑导出：下载目录\OUT。</summary>
        ExportOutput,

        /// <summary>单独剪辑配置：下载目录里的 *.clip.jsonl。</summary>
        ClipConfigs,

        /// <summary>已下载的歌曲：下载目录第一层的 mp4/ts/mp3/wav 与下载中途的残留。</summary>
        Downloads,

        /// <summary>收藏：favorites.txt。</summary>
        Favorites,

        /// <summary>曲库重置：muse.db 及其版本号、更新残留。删除后需重新下载曲库。</summary>
        Database,

        /// <summary>设置与剪辑模板：config.json、overlay.jsonl、credentials.json。</summary>
        Settings
    }

    /// <summary>清理结果：删了多少文件、腾出多少空间、哪些没删掉。</summary>
    public sealed class CleanupResult
    {
        public int Files { get; set; }
        public long Bytes { get; set; }
        public List<string> Errors { get; private set; }

        public CleanupResult()
        {
            Errors = new List<string>();
        }

        public void Merge(CleanupResult other)
        {
            if (other == null) return;
            Files += other.Files;
            Bytes += other.Bytes;
            Errors.AddRange(other.Errors);
        }

        public string Summary()
        {
            var text = string.Format("已删除 {0} 个文件，释放 {1}。", Files, CleanupService.FormatSize(Bytes));
            if (Errors.Count > 0)
            {
                text += Environment.NewLine + Environment.NewLine + "以下文件没删掉（可能正在使用）：" +
                        Environment.NewLine + string.Join(Environment.NewLine, Errors.Take(10).ToArray());
                if (Errors.Count > 10) text += Environment.NewLine + "……共 " + Errors.Count + " 个";
            }
            return text;
        }
    }

    /// <summary>
    /// 找出并删除程序产生的文件。<b>只做文件操作</b>：不碰界面、不关数据库连接 ——
    /// 重置曲库前调用方（MainForm）要先关掉搜索服务的连接，否则 muse.db 删不掉。
    /// </summary>
    public static class CleanupService
    {
        private static readonly string[] DownloadExtensions = { ".mp4", ".ts", ".mp3", ".wav", ".ls", ".kls" };

        /// <summary>界面显示用的名称。</summary>
        public static string GetTitle(CleanupItem item)
        {
            switch (item)
            {
                case CleanupItem.PreviewCache: return "预览缓存";
                case CleanupItem.Logs: return "日志";
                case CleanupItem.TempFiles: return "临时文件（试烧样片、截图）";
                case CleanupItem.ExportOutput: return "剪辑导出（下载目录\\OUT）";
                case CleanupItem.ClipConfigs: return "单独剪辑配置（*.clip.jsonl）";
                case CleanupItem.Downloads: return "已下载的歌曲";
                case CleanupItem.Favorites: return "收藏";
                case CleanupItem.Database: return "曲库重置（删除 muse.db，需重新下载）";
                case CleanupItem.Settings: return "设置与剪辑模板（恢复默认）";
                default: return item.ToString();
            }
        }

        /// <summary>这一项要删的文件（只列出存在的）。</summary>
        public static List<string> CollectFiles(CleanupItem item, string outputDirectory, string databasePath)
        {
            var files = new List<string>();
            try
            {
                var appData = AppConfig.AppDataDirectory;
                switch (item)
                {
                    case CleanupItem.PreviewCache:
                        AddTree(files, Path.Combine(appData, "preview-cache"));
                        break;

                    case CleanupItem.Logs:
                        AddTree(files, AppConfig.LogDirectory);
                        break;

                    case CleanupItem.TempFiles:
                        var temp = Path.GetTempPath();
                        AddPattern(files, temp, "KtvDownloader-*");
                        AddPattern(files, temp, "ktv-overlay-*");
                        foreach (var dir in SafeDirectories(temp, "KtvDownloader-*")) AddTree(files, dir);
                        break;

                    case CleanupItem.ExportOutput:
                        if (!string.IsNullOrWhiteSpace(outputDirectory))
                            AddTree(files, Path.Combine(outputDirectory, "OUT"));
                        break;

                    case CleanupItem.ClipConfigs:
                        AddPattern(files, outputDirectory, "*.clip.jsonl");
                        break;

                    case CleanupItem.Downloads:
                        if (!string.IsNullOrWhiteSpace(outputDirectory) && Directory.Exists(outputDirectory))
                        {
                            files.AddRange(Directory.EnumerateFiles(outputDirectory, "*", SearchOption.TopDirectoryOnly)
                                .Where(f => DownloadExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase) ||
                                            f.EndsWith(".part", StringComparison.OrdinalIgnoreCase) ||
                                            f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)));
                        }
                        break;

                    case CleanupItem.Favorites:
                        AddFile(files, Path.Combine(appData, "favorites.txt"));
                        break;

                    case CleanupItem.Database:
                        var targets = new List<string>();
                        if (!string.IsNullOrWhiteSpace(databasePath)) targets.Add(databasePath);
                        targets.Add(Path.Combine(appData, DatabasePathResolver.DefaultFileName));
                        foreach (var db in targets.Distinct(StringComparer.OrdinalIgnoreCase))
                        {
                            var dir = Path.GetDirectoryName(db);
                            var name = Path.GetFileName(db);
                            AddPattern(files, dir, name + "*");            // muse.db、muse.db.download、muse.db-journal、备份
                            AddFile(files, Path.Combine(dir ?? string.Empty, "db_version.txt"));
                        }
                        break;

                    case CleanupItem.Settings:
                        AddFile(files, AppConfig.ConfigFilePath);
                        AddFile(files, Path.Combine(appData, "overlay.jsonl"));
                        AddFile(files, Path.Combine(appData, "credentials.json"));
                        AddPattern(files, appData, "*.tmp");
                        break;
                }
            }
            catch
            {
                // 目录没权限之类：这一项当作没东西可删。
            }

            return files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>这一项占用的空间（字节）。</summary>
        public static long Measure(CleanupItem item, string outputDirectory, string databasePath)
        {
            long total = 0;
            foreach (var file in CollectFiles(item, outputDirectory, databasePath))
            {
                try { total += new FileInfo(file).Length; } catch { }
            }
            return total;
        }

        /// <summary>删除选中的各项。清空后的空目录（预览缓存、日志、OUT）一并删掉。</summary>
        public static CleanupResult Execute(IEnumerable<CleanupItem> items, string outputDirectory, string databasePath)
        {
            var result = new CleanupResult();
            foreach (var item in items.Distinct())
            {
                result.Merge(DeleteFiles(CollectFiles(item, outputDirectory, databasePath)));

                switch (item)
                {
                    case CleanupItem.PreviewCache:
                        RemoveEmptyDirectories(Path.Combine(AppConfig.AppDataDirectory, "preview-cache"));
                        break;
                    case CleanupItem.ExportOutput:
                        if (!string.IsNullOrWhiteSpace(outputDirectory))
                            RemoveEmptyDirectories(Path.Combine(outputDirectory, "OUT"));
                        break;
                    case CleanupItem.TempFiles:
                        foreach (var dir in SafeDirectories(Path.GetTempPath(), "KtvDownloader-*")) RemoveEmptyDirectories(dir);
                        break;
                }
            }
            return result;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024 * 1024) return (bytes / 1024d / 1024 / 1024).ToString("0.0") + " GB";
            if (bytes >= 1024L * 1024) return (bytes / 1024d / 1024).ToString("0.0") + " MB";
            if (bytes <= 0) return "0 KB";
            return Math.Max(1, bytes / 1024) + " KB";
        }

        // ── 工具 ─────────────────────────────────────────────────────

        private static CleanupResult DeleteFiles(IEnumerable<string> paths)
        {
            var result = new CleanupResult();
            foreach (var path in paths)
            {
                try
                {
                    var info = new FileInfo(path);
                    if (!info.Exists) continue;
                    var length = info.Length;
                    if (info.IsReadOnly) info.IsReadOnly = false;
                    info.Delete();
                    result.Files++;
                    result.Bytes += length;
                }
                catch (Exception ex)
                {
                    result.Errors.Add(Path.GetFileName(path) + "：" + ex.Message);
                }
            }
            return result;
        }

        private static void RemoveEmptyDirectories(string root)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) return;
            try
            {
                foreach (var dir in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)
                             .OrderByDescending(d => d.Length).ToList())
                {
                    try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); } catch { }
                }
                if (!Directory.EnumerateFileSystemEntries(root).Any()) Directory.Delete(root);
            }
            catch { }
        }

        private static void AddTree(List<string> files, string directory)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return;
            files.AddRange(Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories));
        }

        private static void AddPattern(List<string> files, string directory, string pattern)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return;
            files.AddRange(Directory.EnumerateFiles(directory, pattern, SearchOption.TopDirectoryOnly));
        }

        private static void AddFile(List<string> files, string path)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path)) files.Add(path);
        }

        private static IEnumerable<string> SafeDirectories(string root, string pattern)
        {
            try { return Directory.EnumerateDirectories(root, pattern, SearchOption.TopDirectoryOnly).ToList(); }
            catch { return Enumerable.Empty<string>(); }
        }
    }
}
