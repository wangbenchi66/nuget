using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;

namespace Easy.Common.Core;

/// <summary>
/// 字典工具类
/// </summary>
public static class DictionaryExtensions
{
    /// <summary>
    /// 类型到可读属性的缓存，避免重复反射
    /// </summary>
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _readablePropertyCache = new();

    /// <summary>
    /// 将对象转换为字典，只包含公开的可读实例属性（忽略索引器）
    /// </summary>
    /// <param name="value">要转换的对象</param>
    /// <returns>属性名到属性值的字典</returns>
    public static IDictionary<string, object> ToDictionary(this object value)
    {
        if (value == null)
        {
            throw new ArgumentNullException(nameof(value), "要转换的对象不能为空。");
        }

        var properties = GetReadableProperties(value.GetType());
        var result = new Dictionary<string, object>(properties.Length);
        foreach (var property in properties)
        {
            result[property.Name] = property.GetValue(value)!;
        }
        return result;
    }

    /// <summary>
    /// 将字典转换为实体对象
    /// </summary>
    /// <typeparam name="T">目标实体类型</typeparam>
    /// <param name="dict">字典数据</param>
    /// <returns>转换后的实体对象</returns>
    public static T DicToEntity<T>(this IDictionary<string, object> dict) where T : new()
    {
        var obj = new T();
        if (dict == null || dict.Count == 0)
        {
            return obj;
        }

        var type = typeof(T);
        foreach (var item in dict)
        {
            var prop = type.GetProperty(item.Key, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null || !prop.CanWrite || prop.GetIndexParameters().Length > 0)
            {
                continue;
            }

            var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            var converted = ConvertValue(item.Value, targetType);
            if (converted == null && prop.PropertyType.IsValueType && Nullable.GetUnderlyingType(prop.PropertyType) == null)
            {
                continue;
            }
            prop.SetValue(obj, converted);
        }
        return obj;
    }

    /// <summary>
    /// 将字典集合转换为实体集合
    /// </summary>
    /// <typeparam name="T">目标实体类型</typeparam>
    /// <param name="dictList">字典集合</param>
    /// <returns>转换后的实体列表</returns>
    public static List<T> DicToEntityList<T>(this IEnumerable<IDictionary<string, object>> dictList) where T : new()
    {
        var list = new List<T>();
        if (dictList == null)
        {
            return list;
        }
        foreach (var dict in dictList)
        {
            list.Add(dict.DicToEntity<T>());
        }
        return list;
    }

    /// <summary>
    /// 获取类型的所有公开可读实例属性（不含索引器）
    /// </summary>
    /// <param name="type">目标类型</param>
    /// <returns>可读属性数组</returns>
    private static PropertyInfo[] GetReadableProperties(Type type)
    {
        return _readablePropertyCache.GetOrAdd(type, t => t
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .ToArray());
    }

    /// <summary>
    /// 将值转换为目标类型
    /// </summary>
    /// <param name="value">原始值</param>
    /// <param name="targetType">目标类型</param>
    /// <returns>转换后的值，原始值为空时返回 null</returns>
    private static object? ConvertValue(object? value, Type targetType)
    {
        if (value == null || value == DBNull.Value)
        {
            return null;
        }
        if (targetType.IsInstanceOfType(value))
        {
            return value;
        }
        if (targetType == typeof(string))
        {
            return value.ToString();
        }
        if (targetType.IsEnum)
        {
            return Enum.Parse(targetType, value.ToString()!.Trim(), true);
        }
        if (targetType == typeof(Guid))
        {
            return value is Guid guid ? guid : Guid.Parse(value.ToString()!);
        }
        if (targetType == typeof(DateTime))
        {
            return value is DateTime time
                ? time
                : DateTime.Parse(value.ToString()!, CultureInfo.InvariantCulture);
        }
        return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
    }
}
