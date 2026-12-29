﻿using System.Collections.Concurrent;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Easy.Common.Core;

/// <summary>
/// 枚举扩展方法
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// 按枚举类型缓存反射元数据，避免每次调用重复查询成员和特性
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    private static class EnumCache<T> where T : Enum
    {
        /// <summary>
        /// 枚举的全部定义值
        /// </summary>
        public static readonly T[] Values;

        /// <summary>
        /// 已定义值的集合，用于 O(1) 判断枚举值是否有效
        /// </summary>
        public static readonly HashSet<T> DefinedSet;

        /// <summary>
        /// 枚举值到描述文本的映射
        /// </summary>
        public static readonly Dictionary<T, string> Descriptions;

        /// <summary>
        /// 枚举值到显示名称的映射
        /// </summary>
        public static readonly Dictionary<T, string> DisplayNames;

        /// <summary>
        /// 枚举值与描述组成的只读列表
        /// </summary>
        public static readonly (T Value, string Description)[] Items;

        /// <summary>
        /// 是否标记了 FlagsAttribute
        /// </summary>
        public static readonly bool IsFlags;

        /// <summary>
        /// Flags 组合值的描述缓存
        /// </summary>
        public static readonly ConcurrentDictionary<T, string> FlagsDescriptions = new();

        /// <summary>
        /// 初始化枚举元数据缓存
        /// </summary>
        static EnumCache()
        {
            var type = typeof(T);
            IsFlags = type.IsDefined(typeof(FlagsAttribute), false);
            Values = Enum.GetValues(type).Cast<T>().ToArray();
            DefinedSet = new HashSet<T>(Values);
            Descriptions = new Dictionary<T, string>(Values.Length);
            DisplayNames = new Dictionary<T, string>(Values.Length);
            Items = new (T Value, string Description)[Values.Length];

            for (var i = 0; i < Values.Length; i++)
            {
                var value = Values[i];
                var name = value.ToString();
                var field = type.GetField(name);
                var description = field?.GetCustomAttribute<DescriptionAttribute>(false)?.Description ?? name;
                var displayName = field?.GetCustomAttribute<DisplayAttribute>(false)?.Name;
                if (string.IsNullOrWhiteSpace(displayName))
                {
                    displayName = description;
                }
                Descriptions[value] = description;
                DisplayNames[value] = displayName;
                Items[i] = (value, description);
            }
        }

        /// <summary>
        /// 按位组合计算 Flags 枚举值的描述
        /// </summary>
        /// <param name="enumValue">Flags 枚举组合值</param>
        /// <returns>按位拼接后的描述文本</returns>
        public static string BuildFlagsDescription(T enumValue)
        {
            var descriptions = new List<string>();
            for (var i = 0; i < Values.Length; i++)
            {
                var item = Values[i];
                if (Convert.ToInt64(item) != 0 && enumValue.HasFlag(item))
                {
                    descriptions.Add(Descriptions[item]);
                }
            }
            return descriptions.Count > 0
                ? string.Join(",", descriptions)
                : enumValue.ToString();
        }
    }

    /// <summary>
    /// 获取枚举描述，优先取 DescriptionAttribute，未标记时返回枚举名称；标记 Flags 时按位组合描述
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="enumValue">枚举值</param>
    /// <returns>枚举描述文本</returns>
    public static string GetDescription<T>(this T enumValue) where T : Enum
    {
        if (EnumCache<T>.Descriptions.TryGetValue(enumValue, out var description))
        {
            return description;
        }
        if (EnumCache<T>.IsFlags)
        {
            return EnumCache<T>.FlagsDescriptions.GetOrAdd(enumValue, EnumCache<T>.BuildFlagsDescription);
        }
        return enumValue.ToString();
    }

    /// <summary>
    /// 获取枚举显示名称，优先取 DisplayAttribute.Name，其次 DescriptionAttribute，最后返回枚举名称
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="enumValue">枚举值</param>
    /// <returns>枚举显示名称</returns>
    public static string GetDisplayName<T>(this T enumValue) where T : Enum
    {
        return EnumCache<T>.DisplayNames.TryGetValue(enumValue, out var displayName)
            ? displayName
            : enumValue.ToString();
    }

    /// <summary>
    /// 判断枚举值是否在枚举定义范围内
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="enumValue">枚举值</param>
    /// <returns>已定义返回 true，否则返回 false</returns>
    public static bool IsDefined<T>(this T enumValue) where T : Enum
    {
        return EnumCache<T>.DefinedSet.Contains(enumValue);
    }

    /// <summary>
    /// 获取枚举的所有值，返回内部缓存的只读数组，调用方不要修改
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <returns>枚举值列表</returns>
    public static IReadOnlyList<T> GetEnumValues<T>() where T : Enum
    {
        return EnumCache<T>.Values;
    }

    /// <summary>
    /// 获取枚举的值与描述列表，返回内部缓存的数组，调用方不要修改
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <returns>每项包含枚举值和描述文本</returns>
    public static IReadOnlyList<(T Value, string Description)> GetEnumItems<T>() where T : Enum
    {
        return EnumCache<T>.Items;
    }

    /// <summary>
    /// 获取枚举的值与描述字典，每次返回新字典，调用方可安全修改
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <returns>以枚举值为键、描述为值的字典</returns>
    public static Dictionary<T, string> GetEnumDictionary<T>() where T : Enum
    {
        return new Dictionary<T, string>(EnumCache<T>.Descriptions);
    }

    /// <summary>
    /// 将枚举名称或数字字符串转换为枚举值，解析失败时返回默认值
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="value">枚举名称或数字字符串</param>
    /// <param name="defaultValue">解析失败时返回的默认值</param>
    /// <param name="ignoreCase">是否忽略大小写</param>
    /// <returns>解析得到的枚举值，失败时返回默认值</returns>
    public static T ToEnum<T>(this string value, T defaultValue = default, bool ignoreCase = true) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }
        return Enum.TryParse<T>(value.Trim(), ignoreCase, out var result) && EnumCache<T>.DefinedSet.Contains(result)
            ? result
            : defaultValue;
    }

    /// <summary>
    /// 将整数转换为枚举值，未定义时返回默认值
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="value">枚举数值</param>
    /// <param name="defaultValue">未定义时返回的默认值</param>
    /// <returns>对应的枚举值，未定义时返回默认值</returns>
    public static T ToEnum<T>(this int value, T defaultValue = default) where T : struct, Enum
    {
        var result = (T)Enum.ToObject(typeof(T), value);
        return EnumCache<T>.DefinedSet.Contains(result) ? result : defaultValue;
    }

    /// <summary>
    /// 尝试将枚举名称或数字字符串解析为枚举值
    /// </summary>
    /// <typeparam name="T">枚举类型</typeparam>
    /// <param name="value">枚举名称或数字字符串</param>
    /// <param name="result">解析成功时的枚举值，失败时为默认值</param>
    /// <param name="ignoreCase">是否忽略大小写</param>
    /// <returns>解析成功且值已定义时返回 true，否则返回 false</returns>
    public static bool TryToEnum<T>(this string value, out T result, bool ignoreCase = true) where T : struct, Enum
    {
        result = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }
        if (Enum.TryParse<T>(value.Trim(), ignoreCase, out var parsed) && EnumCache<T>.DefinedSet.Contains(parsed))
        {
            result = parsed;
            return true;
        }
        return false;
    }
}
