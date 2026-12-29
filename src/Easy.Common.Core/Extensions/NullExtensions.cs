using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace Easy.Common.Core;

/// <summary>
/// 空值判断扩展方法
/// </summary>
public static class NullExtensions
{
    /// <summary>
    /// 类型到可读属性的缓存，避免深度判空时重复反射
    /// </summary>
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _readablePropertyCache = new();

    /// <summary>
    /// 判断字符串是否非空（非 null、非空白）
    /// </summary>
    /// <param name="str">待判断字符串</param>
    /// <returns>非空返回 true，否则返回 false</returns>
    public static bool IsNotNull(this string? str)
    {
        return !IsNull(str);
    }

    /// <summary>
    /// 判断泛型集合是否非空
    /// </summary>
    /// <typeparam name="T">元素类型</typeparam>
    /// <param name="source">泛型集合</param>
    /// <returns>非空返回 true，否则返回 false</returns>
    public static bool IsNotNull<T>(this IEnumerable<T>? source)
    {
        return !IsNull(source);
    }

    /// <summary>
    /// 检查对象是否为非空
    /// </summary>
    /// <param name="obj">待判断对象</param>
    /// <returns>非空返回 true，否则返回 false</returns>
    public static bool IsNotNull(this object? obj)
    {
        return !IsNull(obj);
    }

    /// <summary>
    /// 判断多个对象是否全部非空
    /// </summary>
    /// <param name="objs">待判断对象集合</param>
    /// <returns>全部非空返回 true，否则返回 false</returns>
    public static bool AreAllNotNull(params object?[] objs)
    {
        return !AreAllNull(objs);
    }

    /// <summary>
    /// 深度检查对象属性是否非空
    /// </summary>
    /// <param name="obj">待判断对象</param>
    /// <returns>存在任意非空属性返回 true，否则返回 false</returns>
    public static bool DeepIsNotNull(this object? obj)
    {
        return !DeepIsNull(obj);
    }

    /// <summary>
    /// 判断字符串是否为 null 或空白
    /// </summary>
    /// <param name="str">待判断字符串</param>
    /// <returns>为空返回 true，否则返回 false</returns>
    public static bool IsNull(this string? str)
    {
        return string.IsNullOrWhiteSpace(str);
    }

    /// <summary>
    /// 判断泛型集合是否为 null 或空
    /// </summary>
    /// <typeparam name="T">元素类型</typeparam>
    /// <param name="source">泛型集合</param>
    /// <returns>为 null 或空返回 true，否则返回 false</returns>
    public static bool IsNull<T>(this IEnumerable<T>? source)
    {
        if (source == null)
        {
            return true;
        }
        if (source is ICollection<T> collection)
        {
            return collection.Count == 0;
        }
        using var enumerator = source.GetEnumerator();
        return !enumerator.MoveNext();
    }

    /// <summary>
    /// 检查对象是否为 null 或空（字符串、集合、Guid.Empty、DateTime.MinValue 视为空；普通对象不反射属性）
    /// </summary>
    /// <param name="obj">待判断对象</param>
    /// <returns>为空返回 true，否则返回 false</returns>
    public static bool IsNull(this object? obj)
    {
        if (obj == null)
        {
            return true;
        }
        if (obj is string str)
        {
            return string.IsNullOrWhiteSpace(str);
        }
        if (obj is IEnumerable enumerable)
        {
            return !HasAnyElement(enumerable);
        }
        if (obj is Guid guid)
        {
            return guid == Guid.Empty;
        }
        if (obj is DateTime dateTime)
        {
            return dateTime == DateTime.MinValue;
        }
        // 其他值类型和普通引用类型默认非空
        return false;
    }

    /// <summary>
    /// 判断多个对象是否全部为 null 或空
    /// </summary>
    /// <param name="objs">待判断对象集合</param>
    /// <returns>全部为空返回 true，否则返回 false</returns>
    public static bool AreAllNull(params object?[] objs)
    {
        if (objs == null || objs.Length == 0)
        {
            return true;
        }
        foreach (var obj in objs)
        {
            if (!IsNull(obj))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 深度检查对象属性是否全为空：所有公开可读实例属性均为 null 时视为空
    /// </summary>
    /// <param name="obj">待判断对象</param>
    /// <returns>对象为空或所有属性均为空时返回 true，否则返回 false</returns>
    public static bool DeepIsNull(this object? obj)
    {
        if (obj == null)
        {
            return true;
        }
        var properties = _readablePropertyCache.GetOrAdd(obj.GetType(), t => t
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .ToArray());
        if (properties.Length == 0)
        {
            return true;
        }
        foreach (var property in properties)
        {
            if (property.GetValue(obj) != null)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 判断非泛型可枚举对象是否包含任意元素
    /// </summary>
    /// <param name="enumerable">可枚举对象</param>
    /// <returns>包含元素返回 true，否则返回 false</returns>
    private static bool HasAnyElement(IEnumerable enumerable)
    {
        var enumerator = enumerable.GetEnumerator();
        try
        {
            return enumerator.MoveNext();
        }
        finally
        {
            if (enumerator is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}
