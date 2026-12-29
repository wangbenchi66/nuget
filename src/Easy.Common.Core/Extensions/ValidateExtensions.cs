using System.Globalization;
using System.Text.RegularExpressions;

namespace Easy.Common.Core;

/// <summary>
/// 字符串与对象合法性校验扩展方法
/// </summary>
public static class ValidateExtensions
{
    /// <summary>
    /// 中国大陆手机号正则，预编译复用
    /// </summary>
    private static readonly Regex MobileRegex = new(@"^1[3-9]\d{9}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// 邮箱正则，预编译复用
    /// </summary>
    private static readonly Regex EmailRegex = new(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// 带 @ 前缀的域名邮箱正则，预编译复用
    /// </summary>
    private static readonly Regex DoEmailRegex = new(@"^@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.)|(([\w-]+\.)+))([a-zA-Z]{2,4}|[0-9]{1,3})(\]?)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// 普通数字正则（支持正负号和小数点），预编译复用
    /// </summary>
    private static readonly Regex NumberRegex = new(@"^[+-]?(\d+\.?\d*|\.\d+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// 判断字符串是否为合法手机号码
    /// </summary>
    /// <param name="mobilePhoneNumber">手机号字符串</param>
    /// <returns>是合法手机号返回 true，否则返回 false</returns>
    public static bool IsMobile(this string? mobilePhoneNumber)
    {
        if (string.IsNullOrWhiteSpace(mobilePhoneNumber))
        {
            return false;
        }
        return MobileRegex.IsMatch(mobilePhoneNumber.Trim());
    }

    /// <summary>
    /// 检测字符串是否符合邮箱格式
    /// </summary>
    /// <param name="strEmail">要判断的邮箱字符串</param>
    /// <returns>符合格式返回 true，否则返回 false</returns>
    public static bool IsValidEmail(this string? strEmail)
    {
        if (string.IsNullOrWhiteSpace(strEmail))
        {
            return false;
        }
        return EmailRegex.IsMatch(strEmail.Trim());
    }

    /// <summary>
    /// 检测字符串是否符合带 @ 前缀的域名邮箱格式
    /// </summary>
    /// <param name="strEmail">要判断的字符串</param>
    /// <returns>符合格式返回 true，否则返回 false</returns>
    public static bool IsValidDoEmail(this string? strEmail)
    {
        if (string.IsNullOrWhiteSpace(strEmail))
        {
            return false;
        }
        return DoEmailRegex.IsMatch(strEmail.Trim());
    }

    /// <summary>
    /// 检测字符串是否是正确的 HTTP/HTTPS 地址
    /// </summary>
    /// <param name="strUrl">要验证的地址</param>
    /// <returns>是合法地址返回 true，否则返回 false</returns>
    public static bool IsUrl(this string? strUrl)
    {
        if (string.IsNullOrWhiteSpace(strUrl))
        {
            return false;
        }
        return Uri.TryCreate(strUrl.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>
    /// 判断字符串是否为 Guid
    /// </summary>
    /// <param name="guid">字符串</param>
    /// <returns>是合法 Guid 返回 true，否则返回 false</returns>
    public static bool IsGuid(this string? guid)
    {
        return Guid.TryParse(guid, out _);
    }

    /// <summary>
    /// 尝试将字符串转换为 Guid
    /// </summary>
    /// <param name="guid">字符串</param>
    /// <param name="outId">转换成功时输出的 Guid，失败时为 Guid.Empty</param>
    /// <returns>转换成功返回 true，否则返回 false</returns>
    public static bool GetGuid(this string? guid, out Guid outId)
    {
        return Guid.TryParse(guid, out outId);
    }

    /// <summary>
    /// 判断对象是否为整数，是则输出整数值
    /// </summary>
    /// <param name="obj">对象</param>
    /// <param name="number">转换成功时输出的整数值，失败时为 0</param>
    /// <returns>能转换为整数返回 true，否则返回 false</returns>
    public static bool IsInt(this object? obj, out int number)
    {
        if (obj is int intValue)
        {
            number = intValue;
            return true;
        }
        if (obj == null)
        {
            number = 0;
            return false;
        }
        return int.TryParse(obj.ToString(), out number);
    }

    /// <summary>
    /// 判断对象是否为整数
    /// </summary>
    /// <param name="obj">对象</param>
    /// <returns>能转换为整数返回 true，否则返回 false</returns>
    public static bool IsInt(this object? obj)
    {
        return obj.IsInt(out _);
    }

    /// <summary>
    /// 判断对象是否为日期
    /// </summary>
    /// <param name="str">对象</param>
    /// <returns>能转换为日期返回 true，否则返回 false</returns>
    public static bool IsDate(this object? str)
    {
        return str.IsDate(out _);
    }

    /// <summary>
    /// 判断对象是否为日期，并输出日期
    /// </summary>
    /// <param name="str">对象</param>
    /// <param name="dateTime">转换成功时输出的日期，失败时为默认值</param>
    /// <returns>能转换为日期返回 true，否则返回 false</returns>
    public static bool IsDate(this object? str, out DateTime dateTime)
    {
        if (str is DateTime value)
        {
            dateTime = value;
            return true;
        }
        if (str == null)
        {
            dateTime = default;
            return false;
        }
        var text = str as string ?? str.ToString();
        if (string.IsNullOrWhiteSpace(text))
        {
            dateTime = default;
            return false;
        }
        return DateTime.TryParse(text, out dateTime);
    }

    /// <summary>
    /// 判断字符串是否为合法数字
    /// </summary>
    /// <param name="str">字符串</param>
    /// <returns>是合法数字返回 true，否则返回 false</returns>
    public static bool IsNumber(this string? str)
    {
        if (string.IsNullOrWhiteSpace(str))
        {
            return false;
        }
        return NumberRegex.IsMatch(str.Trim());
    }

    /// <summary>
    /// 按格式字符串判断字符串是否为合法数字，格式字符串形如“精度,小数位数”，为空时只做普通数字校验
    /// </summary>
    /// <param name="str">字符串</param>
    /// <param name="formatString">格式字符串，如“10,2”表示最多 10 位整数、2 位小数</param>
    /// <returns>是合法数字返回 true，否则返回 false</returns>
    public static bool IsNumber(this string? str, string? formatString)
    {
        if (string.IsNullOrWhiteSpace(formatString))
        {
            return str.IsNumber();
        }
        var parts = formatString.Split(',');
        if (parts.Length != 2
            || !int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var precision)
            || !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var scale))
        {
            return str.IsNumber();
        }
        return str.IsNumber(precision, scale);
    }

    /// <summary>
    /// 判断字符串是否为合法数字（指定整数位数和小数位数）
    /// </summary>
    /// <param name="str">字符串</param>
    /// <param name="precision">整数位数</param>
    /// <param name="scale">小数位数</param>
    /// <returns>是合法数字返回 true，否则返回 false</returns>
    public static bool IsNumber(this string? str, int precision, int scale)
    {
        if (string.IsNullOrEmpty(str) || precision <= 0 || scale < 0)
        {
            return false;
        }
        var pattern = scale > 0
            ? $@"^(\d{{1,{precision}}}(\.\d{{1,{scale}}})?)$"
            : $@"^\d{{1,{precision}}}$";
        return Regex.IsMatch(str, pattern, RegexOptions.CultureInvariant);
    }
}
