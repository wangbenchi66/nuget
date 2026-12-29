using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace Easy.Common.Core;

/// <summary>
/// 通用扩展方法类，用于数据类型转换
/// </summary>
public static class DataConversionExtensions
{
    #region 对象类型转换为基本数据类型

    /// <summary>
    /// 将对象转换为整数类型（默认返回 0）
    /// </summary>
    /// <param name="thisValue">要转换的对象</param>
    /// <param name="defaultValue">转换失败时返回的默认值</param>
    /// <returns>转换后的整数值</returns>
    public static int ToInt(this object? thisValue, int defaultValue = 0)
    {
        if (thisValue == null || thisValue == DBNull.Value)
        {
            return defaultValue;
        }
        if (thisValue is int intValue)
        {
            return intValue;
        }
        if (thisValue is Enum)
        {
            return Convert.ToInt32(thisValue);
        }
        // 支持浮点类型直接截断为整数，避免有小数时走字符串解析失败
        if (thisValue is double d)
        {
            return (int)d;
        }
        if (thisValue is float f)
        {
            return (int)f;
        }
        if (thisValue is decimal m)
        {
            return (int)m;
        }
        if (thisValue is long l)
        {
            return checked((int)l);
        }
        return int.TryParse(thisValue.ToString()?.Trim(), out var result) ? result : defaultValue;
    }

    /// <summary>
    /// 将对象转换为长整型（默认返回 0）
    /// </summary>
    /// <param name="thisValue">要转换的对象</param>
    /// <param name="defaultValue">转换失败时返回的默认值</param>
    /// <returns>转换后的长整型值</returns>
    public static long ToLong(this object? thisValue, long defaultValue = 0)
    {
        if (thisValue == null || thisValue == DBNull.Value)
        {
            return defaultValue;
        }
        if (thisValue is long longValue)
        {
            return longValue;
        }
        if (thisValue is int intValue)
        {
            return intValue;
        }
        if (thisValue is Enum)
        {
            return Convert.ToInt64(thisValue);
        }
        if (thisValue is double d)
        {
            return (long)d;
        }
        if (thisValue is float f)
        {
            return (long)f;
        }
        if (thisValue is decimal m)
        {
            return (long)m;
        }
        return long.TryParse(thisValue.ToString()?.Trim(), out var result) ? result : defaultValue;
    }

    /// <summary>
    /// 将对象转换为双精度浮点类型（默认返回 0.0）
    /// </summary>
    /// <param name="thisValue">要转换的对象</param>
    /// <param name="defaultValue">转换失败时返回的默认值</param>
    /// <returns>转换后的双精度浮点值</returns>
    public static double ToDouble(this object? thisValue, double defaultValue = 0.0)
    {
        if (thisValue == null || thisValue == DBNull.Value)
        {
            return defaultValue;
        }
        if (thisValue is double d)
        {
            return d;
        }
        if (thisValue is float f)
        {
            return f;
        }
        if (thisValue is decimal m)
        {
            return (double)m;
        }
        if (thisValue is int intValue)
        {
            return intValue;
        }
        if (thisValue is long longValue)
        {
            return longValue;
        }
        return double.TryParse(thisValue.ToString()?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : defaultValue;
    }

    /// <summary>
    /// 将对象转换为字符串类型（默认返回空字符串）
    /// </summary>
    /// <param name="thisValue">要转换的对象</param>
    /// <param name="defaultValue">对象为空或内容全为空白时返回的默认值</param>
    /// <returns>转换后的字符串</returns>
    public static string ToStringValue(this object? thisValue, string defaultValue = "")
    {
        if (thisValue == null || thisValue == DBNull.Value)
        {
            return defaultValue;
        }
        var value = thisValue.ToString()?.Trim();
        return string.IsNullOrEmpty(value) ? defaultValue : value;
    }

    /// <summary>
    /// 将对象转换为 Decimal 类型（默认返回 0）
    /// </summary>
    /// <param name="thisValue">要转换的对象</param>
    /// <param name="defaultValue">转换失败时返回的默认值</param>
    /// <returns>转换后的 Decimal 值</returns>
    public static decimal ToDecimal(this object? thisValue, decimal defaultValue = 0)
    {
        if (thisValue == null || thisValue == DBNull.Value)
        {
            return defaultValue;
        }
        if (thisValue is decimal m)
        {
            return m;
        }
        if (thisValue is int intValue)
        {
            return intValue;
        }
        if (thisValue is long longValue)
        {
            return longValue;
        }
        if (thisValue is float f)
        {
            return (decimal)f;
        }
        if (thisValue is double d)
        {
            return (decimal)d;
        }
        return decimal.TryParse(thisValue.ToString()?.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)
            ? result
            : defaultValue;
    }

    /// <summary>
    /// 将对象转换为日期类型（默认返回 DateTime.MinValue）
    /// </summary>
    /// <param name="thisValue">要转换的对象</param>
    /// <param name="defaultValue">转换失败时返回的默认值</param>
    /// <returns>转换后的日期值</returns>
    public static DateTime ToDate(this object? thisValue, DateTime defaultValue = default)
    {
        if (thisValue == null || thisValue == DBNull.Value)
        {
            return defaultValue;
        }
        if (thisValue is DateTime dt)
        {
            return dt;
        }
        if (thisValue is DateTimeOffset dto)
        {
            return dto.DateTime;
        }
        return DateTime.TryParse(thisValue.ToString()?.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result
            : defaultValue;
    }

    /// <summary>
    /// 将对象转换为布尔类型（默认返回 false）
    /// </summary>
    /// <param name="thisValue">要转换的对象</param>
    /// <param name="defaultValue">转换失败时返回的默认值</param>
    /// <returns>转换后的布尔值</returns>
    public static bool ToBool(this object? thisValue, bool defaultValue = false)
    {
        if (thisValue == null || thisValue == DBNull.Value)
        {
            return defaultValue;
        }
        if (thisValue is bool b)
        {
            return b;
        }
        if (thisValue is int intValue)
        {
            return intValue != 0;
        }
        var str = thisValue.ToString()?.Trim();
        if (bool.TryParse(str, out var result))
        {
            return result;
        }
        if (str == "1")
        {
            return true;
        }
        if (str == "0")
        {
            return false;
        }
        return defaultValue;
    }

    /// <summary>
    /// 获取对象的动态值：能解析为十进制数时返回 decimal，否则返回字符串
    /// </summary>
    /// <param name="obj">要转换的对象</param>
    /// <returns>十进制数值或字符串，对象为空时返回 null</returns>
    public static dynamic? GetDynamic(this object? obj)
    {
        if (obj == null || obj == DBNull.Value)
        {
            return null;
        }
        var str = obj.ToString();
        if (decimal.TryParse(str, NumberStyles.Number, CultureInfo.InvariantCulture, out var dec))
        {
            return dec;
        }
        return str;
    }

    #endregion 对象类型转换为基本数据类型

    #region 字典与实体对象转换

    /// <summary>
    /// 将字典转换为指定类型的实体对象
    /// </summary>
    /// <typeparam name="T">目标实体类型</typeparam>
    /// <param name="dic">包含数据的字典</param>
    /// <returns>转换后的实体对象</returns>
    public static T ToEntity<T>(this Dictionary<string, object> dic)
    {
        var model = Activator.CreateInstance<T>();
        if (dic == null || dic.Count == 0)
        {
            return model;
        }

        foreach (var property in ObjectPropertyCache<T>.WritableProperties)
        {
            if (!dic.TryGetValue(property.Name, out var value) || value == null)
            {
                continue;
            }

            var converted = ConvertObject(value, property.PropertyType);
            if (converted == null && property.PropertyType.IsValueType && Nullable.GetUnderlyingType(property.PropertyType) == null)
            {
                continue;
            }
            property.SetValue(model, converted);
        }
        return model;
    }

    /// <summary>
    /// 将字典列表转换为指定类型的实体对象列表
    /// </summary>
    /// <typeparam name="T">目标实体类型</typeparam>
    /// <param name="dicList">包含数据的字典列表</param>
    /// <returns>转换后的实体对象列表</returns>
    public static List<T> ToList<T>(this List<Dictionary<string, object>> dicList)
    {
        if (dicList == null)
        {
            return new List<T>();
        }
        var result = new List<T>(dicList.Count);
        foreach (var dic in dicList)
        {
            result.Add(dic.ToEntity<T>());
        }
        return result;
    }

    /// <summary>
    /// 将字典列表转换为指定类型的实体对象枚举
    /// </summary>
    /// <typeparam name="T">目标实体类型</typeparam>
    /// <param name="dicList">包含数据的字典列表</param>
    /// <returns>转换后的实体对象枚举</returns>
    public static IEnumerable<T> ToIEnumerable<T>(this List<Dictionary<string, object>> dicList)
    {
        if (dicList == null)
        {
            yield break;
        }
        foreach (var dic in dicList)
        {
            yield return dic.ToEntity<T>();
        }
    }

    #endregion 字典与实体对象转换

    #region 类型转换

    /// <summary>
    /// 将字符串转换为指定类型，转换失败时返回 null
    /// </summary>
    /// <param name="value">要转换的字符串</param>
    /// <param name="conversionType">目标类型</param>
    /// <returns>转换后的对象，空字符串或转换失败时返回 null</returns>
    public static object? ToType(this string? value, Type conversionType)
    {
        if (conversionType == null)
        {
            throw new ArgumentNullException(nameof(conversionType), "目标类型不能为空。");
        }

        var underlyingType = Nullable.GetUnderlyingType(conversionType);
        if (underlyingType != null)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }
            conversionType = underlyingType;
        }

        if (value == null)
        {
            return null;
        }
        if (conversionType == typeof(string))
        {
            return value;
        }

        var trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (conversionType.IsEnum)
        {
            try
            {
                return Enum.Parse(conversionType, trimmed, true);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        if (conversionType == typeof(bool))
        {
            if (bool.TryParse(trimmed, out var boolValue))
            {
                return boolValue;
            }
            if (trimmed == "1")
            {
                return true;
            }
            if (trimmed == "0")
            {
                return false;
            }
            return null;
        }
        if (conversionType == typeof(Guid))
        {
            return Guid.TryParse(trimmed, out var guidValue) ? guidValue : null;
        }
        if (conversionType == typeof(DateTime))
        {
            return DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateValue)
                ? dateValue
                : null;
        }
        if (conversionType == typeof(TimeSpan))
        {
            return TimeSpan.TryParse(trimmed, CultureInfo.InvariantCulture, out var timeSpanValue) ? timeSpanValue : null;
        }
        if (conversionType == typeof(char))
        {
            return trimmed.Length == 1 ? trimmed[0] : null;
        }
        if (conversionType == typeof(sbyte))
        {
            return sbyte.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(byte))
        {
            return byte.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(short))
        {
            return short.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(ushort))
        {
            return ushort.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(int))
        {
            return int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(uint))
        {
            return uint.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(long))
        {
            return long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(ulong))
        {
            return ulong.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(float))
        {
            return float.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(double))
        {
            return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (conversionType == typeof(decimal))
        {
            return decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;
        }

        try
        {
            var converter = TypeDescriptor.GetConverter(conversionType);
            return converter.CanConvertFrom(typeof(string))
                ? converter.ConvertFromInvariantString(trimmed)
                : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    #endregion 类型转换

    #region 字符串转换为基本数据类型

    /// <summary>
    /// 将字符串转换为指定的值类型（如 SByte、Byte、Int16、Int32 等），转换失败返回 null
    /// </summary>
    /// <typeparam name="T">目标值类型</typeparam>
    /// <param name="value">字符串</param>
    /// <returns>转换后的值，失败时返回 null</returns>
    public static T? ToValue<T>(this string? value) where T : struct
    {
        var converted = value.ToType(typeof(T));
        return converted is T result ? result : null;
    }

    #endregion 字符串转换为基本数据类型

    /// <summary>
    /// 按目标类型缓存实体的可写属性，避免每条记录重复反射
    /// </summary>
    /// <typeparam name="T">实体类型</typeparam>
    private static class ObjectPropertyCache<T>
    {
        /// <summary>
        /// 实体的公开可写实例属性（不含索引器）
        /// </summary>
        public static readonly PropertyInfo[] WritableProperties = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0)
            .ToArray();
    }

    /// <summary>
    /// 将字典中的原始值转换为属性目标类型
    /// </summary>
    /// <param name="value">原始值</param>
    /// <param name="targetType">属性目标类型（可能为可空类型）</param>
    /// <returns>转换后的值，转换失败时返回 null</returns>
    private static object? ConvertObject(object? value, Type targetType)
    {
        if (value == null || value == DBNull.Value)
        {
            return null;
        }
        if (targetType.IsInstanceOfType(value))
        {
            return value;
        }
        var underlyingType = Nullable.GetUnderlyingType(targetType);
        if (underlyingType != null)
        {
            targetType = underlyingType;
        }
        if (value is string str)
        {
            return str.ToType(targetType);
        }
        if (targetType == typeof(string))
        {
            return value.ToString();
        }
        if (targetType.IsEnum)
        {
            return Enum.TryParse(targetType, value.ToString()?.Trim(), true, out var enumValue) ? enumValue : null;
        }
        if (targetType == typeof(Guid))
        {
            return value is Guid guid ? guid : Guid.TryParse(value.ToString(), out var parsed) ? parsed : null;
        }
        try
        {
            return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
