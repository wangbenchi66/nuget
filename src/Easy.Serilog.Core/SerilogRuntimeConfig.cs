using Serilog;
using Serilog.Events;

namespace Easy.Serilog.Core
{
    /// <summary>
    /// Serilog 运行期配置，供 EasyLogger 创建独立日志记录器复用
    /// </summary>
    internal sealed class SerilogRuntimeConfig
    {
        /// <summary>
        /// 日志文件目录（已带目录分隔符）
        /// </summary>
        public string FilePath { get; init; } = string.Empty;

        /// <summary>
        /// 输出模板
        /// </summary>
        public string OutputTemplate { get; init; } = string.Empty;

        /// <summary>
        /// 全局最小日志级别
        /// </summary>
        public LogEventLevel MinimumLevel { get; init; }

        /// <summary>
        /// 控制台最小日志级别，null 表示不输出到控制台
        /// </summary>
        public LogEventLevel? ConsoleMinimumLevel { get; init; }

        /// <summary>
        /// 日志文件滚动间隔
        /// </summary>
        public RollingInterval RollingInterval { get; init; } = RollingInterval.Day;

        /// <summary>
        /// 保留的日志文件数量
        /// </summary>
        public int RetainedFileCountLimit { get; init; } = SerilogDefaults.DefaultRetainedFileCountLimit;

        /// <summary>
        /// 单个日志文件大小限制（字节）
        /// </summary>
        public long FileSizeLimitBytes { get; init; } = SerilogDefaults.DefaultFileSizeLimitBytes;

        /// <summary>
        /// 是否过滤健康检查请求日志
        /// </summary>
        public bool FilterHealthCheck { get; init; }

        /// <summary>
        /// 健康检查路径前缀，null 表示使用默认前缀
        /// </summary>
        public string[]? HealthCheckPrefixes { get; init; }

        /// <summary>
        /// 是否启用内置按级别分文件写入
        /// </summary>
        public bool EnableFileLogging { get; init; } = true;

        /// <summary>
        /// 是否启用 Enrich.FromLogContext()
        /// </summary>
        public bool EnableLogContextEnrich { get; init; } = true;

        /// <summary>
        /// 需要忽略的日志源命名空间
        /// </summary>
        public string[] IgnoredSources { get; init; } = Array.Empty<string>();

        /// <summary>
        /// 按命名空间覆盖的日志级别
        /// </summary>
        public Dictionary<string, LogEventLevel>? LevelOverrides { get; init; }
    }
}
