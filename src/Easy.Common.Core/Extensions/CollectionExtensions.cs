namespace Easy.Common.Core;

/// <summary>
/// 集合扩展方法
/// </summary>
public static class CollectionExtensions
{
    /// <summary>
    /// 返回随机排序后的新列表（Fisher-Yates 洗牌算法，不修改原列表）
    /// </summary>
    /// <typeparam name="T">元素类型</typeparam>
    /// <param name="list">原列表</param>
    /// <returns>随机排序后的新列表</returns>
    public static List<T> RandomSortList<T>(this List<T>? list)
    {
        if (list == null || list.Count == 0)
        {
            return new List<T>();
        }
        var result = new List<T>(list);
        for (var i = result.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }
        return result;
    }
}
