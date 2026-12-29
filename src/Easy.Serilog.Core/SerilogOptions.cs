using Serilog;

namespace Easy.Serilog.Core
{
    /// <summary>
    /// Serilog 配置选项（对应 appsettings.json 中的 "Serilog" 节）
    /// </summary>
    public class SerilogOptions
    {
        /// <summary>
        /// 配置文件中 Serilog 选项的节名称
        /// </summary>
        public const string Position = "Serilog";

        /// <summary>
        /// 最小日志记录级别（如 "Information"、"Warning"）
        /// </summary>
        public string MinimumLevel { get; set; } = "Information";

        /// <summary>
        /// 特定命名空间的日志记录级别覆盖
        /// <para>Key：命名空间，Value：日志级别名称</para>
        /// </summary>
        public Dictionary<string, string>? Override { get; set; }

        /// <summary>
        /// 文件日志记录选项
        /// </summary>
        public FileOptions? File { get; set; }

        /// <summary>
        /// 控制台日志记录选项
        /// </summary>
        public ConsoleOptions? Console { get; set; }
    }

    /// <summary>
    /// 文件日志记录选项
    /// </summary>
    public class FileOptions
    {
        /// <summary>
        /// 日志文件的相对路径（相对于应用程序根目录）
        /// </summary>
        public string Path { get; set; } = "logs";

        /// <summary>
        /// 日志文件的滚动间隔，默认按天滚动
        /// </summary>
        public RollingInterval RollingInterval { get; set; } = RollingInterval.Day;

        /// <summary>
        /// 输出模板，为 null 时使用 SerilogDefaults.DefaultOutputTemplate
        /// </summary>
        public string? OutputTemplate { get; set; }

        /// <summary>
        /// 保留的日志文件数量，为 null 时使用默认值 10
        /// </summary>
        public int? RetainedFileCountLimit { get; set; }

        /// <summary>
        /// 单个日志文件大小限制（字节），为 null 时使用默认值 10MB
        /// </summary>
        public long? FileSizeLimitBytes { get; set; }
    }

    /// <summary>
    /// 控制台日志记录选项
    /// </summary>
    public class ConsoleOptions
    {
        /// <summary>
        /// 是否启用控制台日志输出
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// 控制台最小日志记录级别（如 "Information"、"Warning"）
        /// </summary>
        public string MinLevel { get; set; } = "Information";

        /// <summary>
        /// 控制台日志输出模板，为 null 时使用 SerilogDefaults.DefaultOutputTemplate
        /// </summary>
        public string? Template { get; set; }
    }
}
