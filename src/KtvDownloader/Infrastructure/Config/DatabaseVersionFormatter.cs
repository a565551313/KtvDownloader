using System;
using System.Globalization;

namespace KtvDownloader.Infrastructure.Config
{
    /// <summary>
    /// 曲库版本号显示格式化。
    /// <para>
    /// 服务端版本字段优先取 date（毫秒时间戳），原始值被写入 db_version.txt，
    /// 直接显示就是 1795047075411 这类数字。这里只在显示层转成 yyyy-MM-dd，
    /// 不改动存储与 HasUpdate 的原始数据比较。
    /// </para>
    /// </summary>
    public static class DatabaseVersionFormatter
    {
        private static readonly DateTime UnixEpoch =
            new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly string[] DateFormats =
        {
            "yyyyMMdd", "yyyy-MM-dd", "yyyy/MM/dd"
        };

        /// <summary>把原始版本字符串转成日期文本（yyyy-MM-dd）；无法识别的保持原样。</summary>
        public static string ToDateText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "未知";

            var s = raw.Trim();
            long value;

            // 13 位毫秒时间戳（服务端 date 字段）。
            if (s.Length == 13 && long.TryParse(s, NumberStyles.None,
                    CultureInfo.InvariantCulture, out value))
            {
                try
                {
                    return UnixEpoch.AddMilliseconds(value)
                        .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                catch (ArgumentOutOfRangeException) { }
            }

            // 10 位秒级时间戳（兼容历史/其它接口）。
            if (s.Length == 10 && long.TryParse(s, NumberStyles.None,
                    CultureInfo.InvariantCulture, out value))
            {
                try
                {
                    return UnixEpoch.AddSeconds(value)
                        .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                catch (ArgumentOutOfRangeException) { }
            }

            DateTime dt;
            if (DateTime.TryParseExact(s, DateFormats, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out dt))
            {
                return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            // 6 位 yyMMdd（服务端 day 字段，如 261119）。
            if (s.Length == 6 && DateTime.TryParseExact(s, "yyMMdd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            {
                return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            // 纯计数（如 db_vc=10100）等非法日期值原样返回，便于诊断。
            return s;
        }
    }
}
