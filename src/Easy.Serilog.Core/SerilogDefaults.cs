using System.Collections.Immutable;
using System.Reflection;
using System.Text.RegularExpressions;
using Serilog;
using Serilog.Events;

namespace Easy.Serilog.Core
{
    /// <summary>
    /// Serilog 默认值与常量集中管理
    /// </summary>
    public static class SerilogDefaults
    {
        #region 正则表达式

        /// <summary>
        /// 用于移除项目名称中特殊符号的正则（编译后缓存，避免重复创建）
        /// </summary>
        private static readonly Regex SpecialCharRegex = new("[^a-zA-Z0-9]", RegexOptions.Compiled);

        #endregion 正则表达式

        #region 默认路径

        /// <summary>
        /// 默认日志文件路径：/home/logger/{小写项目名}/
        /// </summary>
        public static string DefaultFilePath => Path.Combine("/", "home", "logger", GetProjectNameToLower());

        /// <summary>
        /// 获取项目名称（小写，移除所有特殊符号）
        /// </summary>
        /// <returns>处理后的项目名称</returns>
        public static string GetProjectNameToLower()
        {
            var projectName = GetProjectName();
            return SpecialCharRegex.Replace(projectName, "").ToLower();
        }

        /// <summary>
        /// 获取入口程序集名称
        /// </summary>
        /// <returns>程序集名称，获取失败时返回 "UnknownProject"</returns>
        private static string GetProjectName()
        {
            var projectName = Assembly.GetEntryAssembly()?.GetName().Name;
            return string.IsNullOrWhiteSpace(projectName) ? "UnknownProject" : projectName;
        }

        #endregion 默认路径

        #region 默认日志模板

        /// <summary>
        /// 默认输出模板：时间 | 级别 | [来源] 消息
        /// </summary>
        public const string DefaultOutputTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss} |{Level:u}| [{SourceContext:l}] {Message:lj}{NewLine}{Exception}";

        /// <summary>
        /// 默认请求日志模板
        /// </summary>
        public const string DefaultRequestLogTemplate =
            "HTTP {RequestMethod} {RequestPath} 状态码 {StatusCode} 耗时 {Elapsed:0.0000} ms";

        #endregion 默认日志模板

        #region 默认日志级别

        /// <summary>
        /// 所有日志级别（用于按级别分文件写入）
        /// </summary>
        public static readonly LogEventLevel[] AllLevels =
        {
            LogEventLevel.Verbose,
            LogEventLevel.Debug,
            LogEventLevel.Information,
            LogEventLevel.Warning,
            LogEventLevel.Error,
            LogEventLevel.Fatal
        };

        /// <summary>
        /// 默认全局最小日志级别
        /// </summary>
        public const LogEventLevel DefaultMinimumLevel = LogEventLevel.Information;

        #endregion 默认日志级别

        #region 默认文件配置

        /// <summary>
        /// 默认日志文件保留天数
        /// </summary>
        public const int DefaultRetainedFileCountLimit = 10;

        /// <summary>
        /// 默认日志文件大小限制（10MB）
        /// </summary>
        public const long DefaultFileSizeLimitBytes = 10 * 1024 * 1024;

        #endregion 默认文件配置

        #region 忽略日志源管理（线程安全）

        /// <summary>
        /// 用于原子替换忽略源数组的锁对象
        /// </summary>
        private static readonly object _ignoredSourcesLock = new();

        /// <summary>
        /// 默认忽略的框架日志源
        /// </summary>
        private static ImmutableArray<string> _defaultIgnoredSources = ImmutableArray.Create(
            "Microsoft.AspNetCore.Hosting.Diagnostics",
            "Microsoft.AspNetCore.Routing.EndpointMiddleware",
            "Microsoft.AspNetCore.StaticFiles.StaticFileMiddleware",
            "Serilog.AspNetCore.RequestLoggingMiddleware",
            "Microsoft.AspNetCore.DataProtection",
            "Microsoft.AspNetCore.Cors",
            "Microsoft.AspNetCore.Mvc",
            "Microsoft.AspNetCore.ResponseCaching"
        );

        /// <summary>
        /// 获取当前默认忽略的日志源列表
        /// </summary>
        public static ImmutableArray<string> DefaultIgnoredSources => _defaultIgnoredSources;

        /// <summary>
        /// 追加需要忽略的日志源（线程安全，需在 AddSerilogHost 之前调用）
        /// </summary>
        /// <param name="sources">要追加的日志源命名空间</param>
        public static void AddDefaultIgnoredSources(params string[] sources)
        {
            var validSources = sources.Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
            if (validSources.Length == 0)
                return;

            lock (_ignoredSourcesLock)
            {
                _defaultIgnoredSources = _defaultIgnoredSources.AddRange(validSources);
            }
        }

        #endregion 忽略日志源管理（线程安全）

        #region 全局配置快照（供 EasyLogger 复用）

        /// <summary>
        /// 当前运行期配置快照
        /// </summary>
        private static volatile SerilogRuntimeConfig? _runtimeConfig;

        /// <summary>
        /// 获取当前运行期配置快照，未初始化时抛出异常
        /// </summary>
        /// <exception cref="InvalidOperationException">未调用 AddSerilogHost 初始化时抛出</exception>
        internal static SerilogRuntimeConfig RuntimeConfig =>
            _runtimeConfig ?? throw new InvalidOperationException("请先调用 AddSerilogHost 初始化日志配置后再使用 EasyLogger.Create");

        /// <summary>
        /// 是否已完成初始化
        /// </summary>
        internal static bool IsInitialized => _runtimeConfig != null;

        /// <summary>
        /// 更新运行期配置快照并清空 EasyLogger 缓存
        /// </summary>
        /// <param name="config">新的运行期配置</param>
        internal static void SetRuntimeConfig(SerilogRuntimeConfig config)
        {
            _runtimeConfig = config;
            EasyLogger.ResetCache();
        }

        #endregion 全局配置快照（供 EasyLogger 复用）
    }
}
