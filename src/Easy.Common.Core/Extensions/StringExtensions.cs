using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Easy.Common.Core;

/// <summary>
/// 字符串扩展方法
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// 当前系统是否为 Windows
    /// </summary>
    private static readonly bool _windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    /// <summary>
    /// 空白字符正则，预编译复用
    /// </summary>
    private static readonly Regex WhitespaceRegex = new(@"\s", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// 随机字符串字符集
    /// </summary>
    private static readonly char[] randomConstant =
    {
        '0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
        'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j', 'k', 'l', 'm', 'n', 'o', 'p', 'q', 'r', 's', 't', 'u', 'v', 'w', 'x', 'y', 'z',
        'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z'
    };

    /// <summary>
    /// 替换路径中的分隔符（Windows 使用反斜杠，其他系统使用正斜杠）
    /// </summary>
    /// <param name="path">路径字符串</param>
    /// <returns>替换分隔符后的路径字符串，输入为空时返回空字符串</returns>
    public static string ReplacePath(this string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return "";
        }
        return _windows ? path.Replace("/", "\\") : path.Replace("\\", "/");
    }

    /// <summary>
    /// 获取时间的 Unix 秒时间戳
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <returns>Unix 秒时间戳</returns>
    public static long GetTimeStamp(this DateTime dateTime)
    {
        return new DateTimeOffset(dateTime).ToUnixTimeSeconds();
    }

    /// <summary>
    /// 将 Unix 秒时间戳转换为本地日期时间
    /// </summary>
    /// <param name="timeStamp">Unix 秒时间戳，可为数字字符串</param>
    /// <returns>本地日期时间，空值或解析失败时返回 Unix 纪元对应的本地时间</returns>
    public static DateTime GetTimestampToDate(this object? timeStamp)
    {
        if (timeStamp != null
            && long.TryParse(timeStamp.ToString(), out var seconds))
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime;
        }
        return DateTimeOffset.FromUnixTimeSeconds(0).LocalDateTime;
    }

    /// <summary>
    /// 替换字符串中的空白字符
    /// </summary>
    /// <param name="input">输入字符串</param>
    /// <param name="replacement">替换字符</param>
    /// <returns>替换后的字符串，输入为空时原样返回</returns>
    public static string? ReplaceWhitespace(this string? input, string replacement = "")
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }
        return WhitespaceRegex.Replace(input, replacement);
    }

    /// <summary>
    /// 生成指定长度的随机字母数字字符串
    /// </summary>
    /// <param name="length">生成长度</param>
    /// <returns>随机字符串，长度小于等于 0 时返回空字符串</returns>
    public static string GenerateRandomNumber(this int length)
    {
        if (length <= 0)
        {
            return string.Empty;
        }
        var builder = new StringBuilder(length);
        for (var i = 0; i < length; i++)
        {
            builder.Append(randomConstant[Random.Shared.Next(randomConstant.Length)]);
        }
        return builder.ToString();
    }

    /// <summary>
    /// 对字符串做 URL 编码（UTF-8）
    /// </summary>
    /// <param name="str">待编码字符串</param>
    /// <returns>URL 编码后的字符串，输入为 null 时返回空字符串</returns>
    public static string UrlEncode(this string? str)
    {
        return str == null ? string.Empty : Uri.EscapeDataString(str);
    }

    /// <summary>
    /// 清除 HTML 中指定样式的属性或 CSS 声明
    /// </summary>
    /// <param name="content">HTML 内容</param>
    /// <param name="rule">要清除的样式名集合，如 margin、padding</param>
    /// <returns>清除后的 HTML 内容</returns>
    public static string ClearHtml(this string content, string[]? rule)
    {
        if (string.IsNullOrEmpty(content) || rule == null || rule.Length == 0)
        {
            return content;
        }
        foreach (var item in rule)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }
            var escaped = Regex.Escape(item.Trim());
            // 清除 item="value" 或 item='value'
            content = Regex.Replace(content, $@"\s+{escaped}\s*=\s*([""']).*?\1", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            // 清除 item=value
            content = Regex.Replace(content, $@"\s+{escaped}\s*=\s*[^\s>]+", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            // 清除 CSS 声明 item: 12px;
            content = Regex.Replace(content, $@"\b{escaped}\s*:\s*\d+(\.\d+)?(px)?\s*;?", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        return content;
    }

    /// <summary>
    /// 截掉字符串开头和结尾指定的字符（串）
    /// </summary>
    /// <param name="val">原字符串</param>
    /// <param name="str">要截掉的字符串</param>
    /// <param name="all">为 true 时重复截掉首尾所有匹配</param>
    /// <returns>截取后的字符串</returns>
    public static string GetCaptureInterceptedText(this string val, string str, bool all = false)
    {
        if (string.IsNullOrEmpty(val) || string.IsNullOrEmpty(str))
        {
            return val;
        }
        if (all)
        {
            while (val.StartsWith(str, StringComparison.Ordinal))
            {
                val = val[str.Length..];
            }
            while (val.EndsWith(str, StringComparison.Ordinal))
            {
                val = val[..^str.Length];
            }
            return val;
        }
        if (val.StartsWith(str, StringComparison.Ordinal))
        {
            val = val[str.Length..];
        }
        if (val.EndsWith(str, StringComparison.Ordinal) && val.Length >= str.Length)
        {
            val = val[..^str.Length];
        }
        return val;
    }

    /// <summary>
    /// 将逗号分隔的字符串转换为整数数组
    /// </summary>
    /// <param name="str">逗号分隔的字符串</param>
    /// <returns>整数数组，存在任意非法项时返回空数组</returns>
    public static int[] StringToIntArray(this string? str)
    {
        if (string.IsNullOrWhiteSpace(str))
        {
            return Array.Empty<int>();
        }
        var parts = str.TrimEnd(',').Split(',');
        var result = new int[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i].Trim(), out result[i]))
            {
                return Array.Empty<int>();
            }
        }
        return result;
    }

    /// <summary>
    /// 将逗号分隔的字符串转换为字符串数组
    /// </summary>
    /// <param name="str">逗号分隔的字符串</param>
    /// <returns>字符串数组，输入为空时返回空数组</returns>
    public static string[] StringToStringArray(this string? str)
    {
        if (string.IsNullOrEmpty(str))
        {
            return Array.Empty<string>();
        }
        return str.TrimEnd(',').Split(',');
    }

    /// <summary>
    /// 将字符串数组转换为整数数组
    /// </summary>
    /// <param name="str">字符串数组</param>
    /// <returns>整数数组，存在任意非法项时返回空数组</returns>
    public static int[] StringArrayToIntArray(this string[]? str)
    {
        if (str == null || str.Length == 0)
        {
            return Array.Empty<int>();
        }
        var result = new int[str.Length];
        for (var i = 0; i < str.Length; i++)
        {
            if (!int.TryParse(str[i]?.Trim(), out result[i]))
            {
                return Array.Empty<int>();
            }
        }
        return result;
    }

    /// <summary>
    /// 将逗号分隔的字符串转换为 Guid 数组
    /// </summary>
    /// <param name="str">逗号分隔的字符串</param>
    /// <returns>Guid 数组，存在任意非法项时返回空数组</returns>
    public static Guid[] StringToGuidArray(this string? str)
    {
        if (string.IsNullOrWhiteSpace(str))
        {
            return Array.Empty<Guid>();
        }
        var parts = str.TrimEnd(',').Split(',');
        var result = new Guid[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!Guid.TryParse(parts[i].Trim(), out result[i]))
            {
                return Array.Empty<Guid>();
            }
        }
        return result;
    }
}
