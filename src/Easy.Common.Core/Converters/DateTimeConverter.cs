using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Easy.Common.Core;

/// <summary>
/// JSON 时间格式化转换器
/// </summary>
/// <remarks>
/// 控制器中使用示例：
/// AddJsonOptions(options => {
///     options.JsonSerializerOptions.Converters.Add(new DateTimeConverter());
/// });
/// </remarks>
public class DateTimeConverter : JsonConverter<DateTime>
{
    /// <summary>
    /// 时间格式
    /// </summary>
    private const string Format = "yyyy-MM-dd HH:mm:ss";

    /// <summary>
    /// 读取 JSON 中的时间字符串并转换为 DateTime
    /// </summary>
    /// <param name="reader">JSON 读取器</param>
    /// <param name="typeToConvert">目标类型</param>
    /// <param name="options">序列化选项</param>
    /// <returns>解析得到的日期时间</returns>
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return default;
        }
        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result
            : DateTime.Parse(text, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// 将 DateTime 按固定格式写入 JSON
    /// </summary>
    /// <param name="writer">JSON 写入器</param>
    /// <param name="value">要写入的日期时间</param>
    /// <param name="options">序列化选项</param>
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
    }
}
