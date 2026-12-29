using System.Globalization;

namespace Easy.Common.Core;

/// <summary>
/// 日期时间扩展方法
/// </summary>
public static class DateTimeExtensions
{
    /// <summary>
    /// 星期名称，索引与 DayOfWeek 枚举值对应
    /// </summary>
    private static readonly string[] WeekNames = { "周日", "周一", "周二", "周三", "周四", "周五", "周六" };

    #region 时间戳相关

    /// <summary>
    /// 获取当前的毫秒时间戳字符串
    /// </summary>
    /// <returns>13 位毫秒时间戳字符串</returns>
    public static string Msectime()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// 获取指定时间的毫秒时间戳字符串
    /// </summary>
    /// <param name="time">指定时间</param>
    /// <returns>13 位毫秒时间戳字符串</returns>
    public static string Msectime(DateTime time)
    {
        return new DateTimeOffset(time).ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// 获取当前 Unix 秒时间戳
    /// </summary>
    /// <returns>10 位秒时间戳</returns>
    public static long GetTimeStampByTotalSeconds()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary>
    /// 获取当前 Unix 毫秒时间戳
    /// </summary>
    /// <returns>13 位毫秒时间戳</returns>
    public static long GetTimeStampByTotalMilliseconds()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    /// <summary>
    /// 将指定时间转换为 Unix 秒时间戳
    /// </summary>
    /// <param name="time">指定时间</param>
    /// <returns>Unix 秒时间戳</returns>
    public static long ConvertDateTimeToInt(this DateTime time)
    {
        return new DateTimeOffset(time).ToUnixTimeSeconds();
    }

    #endregion 时间戳相关

    #region 剩余多久时间

    /// <summary>
    /// 计算距离指定时间还剩多久
    /// </summary>
    /// <param name="remainingTime">目标时间</param>
    /// <returns>中文文字描述，如“1天2小时3分4秒”</returns>
    public static string GetRemainingTime(DateTime remainingTime)
    {
        var timeSpan = remainingTime - DateTime.Now;
        var day = timeSpan.Days;
        var hours = timeSpan.Hours;
        var minute = timeSpan.Minutes;
        var seconds = timeSpan.Seconds;
        if (day > 0)
        {
            return $"{day}天{hours}小时{minute}分{seconds}秒";
        }
        if (hours > 0)
        {
            return $"{hours}小时{minute}分{seconds}秒";
        }
        return $"{minute}分{seconds}秒";
    }

    /// <summary>
    /// 计算指定时间距今的文字描述
    /// </summary>
    /// <param name="postTime">过去的时间</param>
    /// <returns>如“刚刚”“5分钟前”“昨天”等文字描述</returns>
    public static string TimeAgo(DateTime postTime)
    {
        var counttime = (long)(DateTimeOffset.Now - new DateTimeOffset(postTime)).TotalSeconds;

        if (counttime <= 60)
        {
            return "刚刚";
        }
        if (counttime <= 120)
        {
            return "1分钟前";
        }
        if (counttime <= 180)
        {
            return "2分钟前";
        }
        if (counttime < 3600)
        {
            return $"{counttime / 60}分钟前";
        }
        if (counttime < 3600 * 24)
        {
            return $"{counttime / 3600}小时前";
        }
        if (counttime < 3600 * 24 * 2)
        {
            return "昨天";
        }
        if (counttime < 3600 * 24 * 3)
        {
            return "前天";
        }
        if (counttime <= 3600 * 24 * 7)
        {
            return $"{counttime / (3600 * 24)}天前";
        }
        if (counttime <= 3600 * 24 * 30)
        {
            return $"{counttime / (3600 * 24 * 7)}周前";
        }
        if (counttime <= 3600 * 24 * 365)
        {
            return $"{counttime / (3600 * 24 * 30)}个月前";
        }
        return $"{counttime / (3600 * 24 * 365)}年前";
    }

    /// <summary>
    /// 获取距离指定时间的剩余时间各部分
    /// </summary>
    /// <param name="remainingTime">目标时间</param>
    /// <param name="day">剩余天数</param>
    /// <param name="hours">剩余小时数</param>
    /// <param name="minute">剩余分钟数</param>
    /// <param name="seconds">剩余秒数</param>
    public static void GetBackTime(DateTime remainingTime, out int day, out int hours, out int minute, out int seconds)
    {
        var timeSpan = remainingTime - DateTime.Now;
        day = timeSpan.Days;
        hours = timeSpan.Hours;
        minute = timeSpan.Minutes;
        seconds = timeSpan.Seconds;
    }

    #endregion 剩余多久时间

    #region 获取现在是星期几

    /// <summary>
    /// 获取当前是星期几
    /// </summary>
    /// <returns>如“周一”</returns>
    public static string GetWeek()
    {
        return GetWeek(DateTime.Now);
    }

    /// <summary>
    /// 获取指定时间是星期几
    /// </summary>
    /// <param name="dateTime">指定时间</param>
    /// <returns>如“周一”</returns>
    public static string GetWeek(DateTime dateTime)
    {
        return WeekNames[(int)dateTime.DayOfWeek];
    }

    #endregion 获取现在是星期几

    /// <summary>
    /// 获取两个时间间隔的总秒数
    /// </summary>
    /// <param name="startTime">开始时间</param>
    /// <param name="endTime">结束时间</param>
    /// <returns>时间间隔的总秒数</returns>
    public static double GetSeconds(DateTime startTime, DateTime endTime)
    {
        var timeSpan = endTime - startTime;
        return timeSpan.TotalSeconds;
    }
}
